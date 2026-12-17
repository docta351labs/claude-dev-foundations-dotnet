using System.Text.Json;
using Anthropic.Exceptions;
using ClaudeCert.Chapters;
using ClaudeCert.Core.Abstractions;
using ClaudeCert.Core.Configuration;
using ClaudeCert.Core.Models;

// Carga variables locales desde .env (ignorado por Git) sin sobrescribir variables ya definidas en el entorno.
DotEnvLoader.LoadFromHierarchy();

var builder = WebApplication.CreateBuilder(args);

// Configuración segura de credenciales:
// ASP.NET Core carga appsettings.json (sin secreto), User Secrets (en Development), variables de entorno y .env local (ANTHROPIC_API_KEY).
builder.Services.Configure<AnthropicSettings>(builder.Configuration.GetSection("Anthropic"));
builder.Services.AddSingleton<AnthropicClientFactory>();
builder.Services.AddAllChapters();

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendDev", policy =>
    {
        policy.WithOrigins("http://localhost:5173", "http://127.0.0.1:5173")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();
app.UseCors("FrontendDev");

var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);

// GET /api/health -> Nunca devuelve la API Key en claro; solo fuente y hint redactado.
app.MapGet("/api/health", (AnthropicClientFactory factory, ChapterRegistry registry) =>
{
    var security = factory.GetSecurityStatus();
    return Results.Ok(new
    {
        status = "ok",
        chaptersLoaded = registry.GetAllMetadata().Count,
        apiKey = security
    });
});

// GET /api/chapters -> Lista los 25 capítulos + resumen por los 8 dominios del examen
app.MapGet("/api/chapters", (ChapterRegistry registry) =>
{
    return Results.Ok(new
    {
        domains = registry.GetDomainSummaries(),
        chapters = registry.GetAllMetadata()
    });
});

// GET /api/chapters/{number} -> Metadatos detallados + archivos C#, README.md y JSON/SKILL.md del capítulo
app.MapGet("/api/chapters/{number:int}", (int number, ChapterRegistry registry) =>
{
    var chapter = registry.GetChapter(number);
    if (chapter is null)
    {
        return Results.NotFound(new { error = $"Capítulo {number} no encontrado." });
    }

    var files = registry.GetChapterFiles(number);
    return Results.Ok(new ChapterDetailResponse(chapter.Metadata, files));
});

// POST /api/chapters/{number}/run -> Ejecuta el ejemplo del capítulo en modo Live o Dry-Run
app.MapPost("/api/chapters/{number:int}/run", async (
    int number,
    ChapterRunRequest? request,
    ChapterRegistry registry,
    CancellationToken ct) =>
{
    var chapter = registry.GetChapter(number);
    if (chapter is null)
    {
        return Results.NotFound(new { error = $"Capítulo {number} no encontrado." });
    }

    try
    {
        var response = await chapter.RunAsync(request ?? new ChapterRunRequest(), ct);
        return Results.Ok(response);
    }
    catch (ApiKeyNotConfiguredException ex)
    {
        return Results.BadRequest(new
        {
            error = ex.Message,
            code = "API_KEY_NOT_CONFIGURED",
            dryRunHint = "Activa dryRun=true para ejecutar sin API key o configura User Secrets / ANTHROPIC_API_KEY."
        });
    }
    catch (AnthropicApiException ex)
    {
        return Results.Json(new
        {
            error = $"Error de Anthropic API ({(int)ex.StatusCode}): {ex.Message}",
            statusCode = (int)ex.StatusCode,
            requestId = ex.RequestID
        }, statusCode: (int)ex.StatusCode >= 400 ? (int)ex.StatusCode : 502);
    }
});

// POST /api/chapters/3/stream -> Streaming SSE token-a-token para Capítulo 3 (o modo Dry-Run simulado)
app.MapPost("/api/chapters/{number:int}/stream", async (
    int number,
    ChapterRunRequest? request,
    ChapterRegistry registry,
    HttpContext httpContext,
    CancellationToken ct) =>
{
    var chapter = registry.GetChapter(number);
    if (chapter is null)
    {
        httpContext.Response.StatusCode = 404;
        await httpContext.Response.WriteAsJsonAsync(new { error = $"Capítulo {number} no encontrado." }, ct);
        return;
    }

    if (chapter is not IStreamingChapterExample streamingChapter)
    {
        httpContext.Response.StatusCode = 400;
        await httpContext.Response.WriteAsJsonAsync(new { error = $"El capítulo {number} no soporta streaming SSE." }, ct);
        return;
    }

    httpContext.Response.Headers.ContentType = "text/event-stream; charset=utf-8";
    httpContext.Response.Headers.CacheControl = "no-cache";

    try
    {
        await foreach (var chunk in streamingChapter.RunStreamingAsync(request ?? new ChapterRunRequest(), ct))
        {
            var payload = JsonSerializer.Serialize(chunk, jsonOptions);
            await httpContext.Response.WriteAsync($"data: {payload}\n\n", ct);
            await httpContext.Response.Body.FlushAsync(ct);
        }
    }
    catch (ApiKeyNotConfiguredException ex)
    {
        var errPayload = JsonSerializer.Serialize(new StreamChunkEvent("error", Detail: ex.Message), jsonOptions);
        await httpContext.Response.WriteAsync($"data: {errPayload}\n\n", ct);
        await httpContext.Response.Body.FlushAsync(ct);
    }
    catch (AnthropicApiException ex)
    {
        var errPayload = JsonSerializer.Serialize(new StreamChunkEvent("error", Detail: $"HTTP {(int)ex.StatusCode} ({ex.RequestID}): {ex.Message}"), jsonOptions);
        await httpContext.Response.WriteAsync($"data: {errPayload}\n\n", ct);
        await httpContext.Response.Body.FlushAsync(ct);
    }
});

app.Run();

public partial class Program;
