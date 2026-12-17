using System.Net;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;
using ClaudeCert.Core.Abstractions;
using ClaudeCert.Core.Configuration;
using ClaudeCert.Core.Helpers;
using ClaudeCert.Core.Models;

namespace ClaudeCert.Chapters.Chapter02;

public enum FailureSeam { Integration, Transport, Output }

public sealed record SeamDiagnosis(
    FailureSeam Seam,
    int? StatusCode,
    bool ShouldRetry,
    string RecommendedAction
);

/// <summary>
/// Capítulo 2: Four Parts to Every Call, and Three Places It Breaks
/// Demuestra:
/// 1) Las 4 partes de toda llamada (dirección, headers auth+version+content-type, body JSON, response).
/// 2) Configuración de MaxRetries en el SDK oficial (.WithOptions(o => o with { MaxRetries = ... })).
/// 3) Clasificación de errores por costura (Integration vs Transport vs Output) incluyendo 409 y 429 spend-cap sin Retry-After.
/// 4) Captura de excepciones tipadas del SDK oficial (most specific first) y logging de RequestID.
/// 5) Manejo de HTTP 200 con stop_reason = refusal mediante fallback a otro modelo.
/// </summary>
public sealed class Chapter02Example : IChapterExample
{
    private readonly AnthropicClientFactory _clientFactory;

    public Chapter02Example(AnthropicClientFactory clientFactory)
    {
        _clientFactory = clientFactory;
    }

    public ChapterMetadata Metadata { get; } = new(
        Number: 2,
        FolderName: "Chapter02_FourPartsAndThreeSeams",
        Title: "Four Parts to Every Call, and Three Places It Breaks",
        SpanishTitle: "Las 4 Partes de la Llamada, Reintentos del SDK y 3 Costuras de Fallo",
        DomainNumber: 2,
        DomainName: "Applications and Integration",
        DomainWeightPercent: 20,
        ExamSkills: ["2.4 Integration Resilience"],
        Summary: "Toda llamada tiene Address, Headers (x-api-key + anthropic-version + content-type), Body y Response. El SDK oficial envía cabeceras, reintenta por defecto 2 veces con backoff exponencial (errores de conexión, 408, 409, 429, 5xx) y expone MaxRetries y RequestID. Los fallos caen en 3 costuras: Integration (4xx deterministas), Transport (transitorios) y Output (HTTP 200 con stop_reason=refusal o contenido inválido).",
        KeyTakeaways: [
            "Usa el SDK oficial en lugar de HttpClient manual o wrappers de otros proveedores.",
            "El SDK ya reintenta 2 veces por defecto (connection, 408, 409, 429, >=500) y se ajusta con MaxRetries (0 lo desactiva). Nunca envuelvas el SDK en otro bucle de reintentos sin desactivar el interno.",
            "409 Conflict sí se reintenta por defecto (otro escritor puede liberar el estado). Un 429 por límite de gasto (spend cap) NO trae Retry-After y no es transitorio.",
            "HTTP 200 no garantiza éxito: una denegación (stop_reason=refusal) llega como 200 y se resuelve reintentando en otro modelo de Claude.",
            "Captura las excepciones tipadas del SDK (de la más específica a la general) y registra siempre RequestID."
        ],
        ExamTraps: [
            new("Un compañero pregunta si debe escribir su propia lógica de reintentos para 429/500", "Explicar que el SDK tiene política por defecto (2 reintentos) configurable vía MaxRetries", "Decir que no existe o que no se puede cambiar"),
            new("Un error 400 o 413 (>32MB) falla en cada intento", "Costura Integration: corregir el body/credencial/tamaño", "Añadir backoff exponencial"),
            new("Un pipeline falla aguas abajo aunque la API devolvió HTTP 200", "Costura Output: leer stop_reason (ej. refusal o max_tokens) y validar cuerpo", "Asumir que HTTP 200 equivale a contenido utilizable"),
            new("429 sin cabecera Retry-After por límite de gasto mensual", "Detener bucle y alertar facturación/cuota; no reintentar indefinidamente", "Tratar todo 429 como throttling transitorio")
        ],
        DefaultPrompt: "Explica en 2 frases cómo gestiona el SDK oficial de Anthropic los reintentos y qué hacer ante stop_reason=refusal.",
        SuggestedOptions: new Dictionary<string, string>
        {
            ["maxRetries"] = "1",
            ["simulateCode"] = "429-spendcap"
        }
    );

    public async Task<ChapterRunResponse> RunAsync(ChapterRunRequest request, CancellationToken ct = default)
    {
        var prompt = string.IsNullOrWhiteSpace(request.Prompt) ? Metadata.DefaultPrompt : request.Prompt.Trim();
        var maxRetries = int.TryParse(request.Options?.GetValueOrDefault("maxRetries"), out var parsed) ? parsed : 1;
        var simCode = request.Options?.GetValueOrDefault("simulateCode") ?? "429-spendcap";

        var matrix = new[]
        {
            ClassifyFailure(400, hasRetryAfter: false, stopReason: null),
            ClassifyFailure(401, hasRetryAfter: false, stopReason: null),
            ClassifyFailure(409, hasRetryAfter: false, stopReason: null),
            ClassifyFailure(413, hasRetryAfter: false, stopReason: null),
            ClassifyFailure(429, hasRetryAfter: true, stopReason: null),
            ClassifyFailure(429, hasRetryAfter: false, stopReason: null),
            ClassifyFailure(529, hasRetryAfter: true, stopReason: null),
            ClassifyFailure(200, hasRetryAfter: false, stopReason: "refusal")
        };

        var steps = new List<ExecutionStep>
        {
            new("1. Clasificación de 11 códigos y 3 costuras", "ok",
                $"Evaluados {matrix.Length} escenarios clave incluyendo 409 (reintentable), 429 con/sin Retry-After y 200 refusal.")
        };

        if (request.DryRun)
        {
            var selected = simCode switch
            {
                "400" => ClassifyFailure(400, false, null),
                "409" => ClassifyFailure(409, false, null),
                "529" => ClassifyFailure(529, true, null),
                "refusal" => ClassifyFailure(200, false, "refusal"),
                _ => ClassifyFailure(429, false, null)
            };
            steps.Add(new("2. Diagnóstico de costura (Dry-Run)", "ok",
                $"Escenario '{simCode}': Seam={selected.Seam}, ShouldRetry={selected.ShouldRetry} -> {selected.RecommendedAction}"));

            return new ChapterRunResponse(
                ChapterNumber: Metadata.Number,
                Title: Metadata.Title,
                ExecutedLive: false,
                Output: $"""
                         [DRY-RUN] Diagnóstico de Costuras (MaxRetries configurado = {maxRetries})
                         Escenario seleccionado ({simCode}):
                         - Costura: {selected.Seam}
                         - ¿Reintentar?: {selected.ShouldRetry}
                         - Acción recomendada: {selected.RecommendedAction}

                         Resumen de la matriz de errores:
                         {string.Join("\n", matrix.Select(m => $"- HTTP {m.StatusCode} -> {m.Seam} | Retry={m.ShouldRetry} | {m.RecommendedAction}"))}
                         """,
                Steps: steps,
                Data: new { maxRetries, selected, matrix }
            );
        }

        var sw = AnthropicClientFactory.StartTimer();
        var baseClient = _clientFactory.CreateClient();
        // Uso idiomático del SDK oficial: .WithOptions() reutiliza el pool HTTP cambiando MaxRetries por llamada
        var configuredClient = baseClient.WithOptions(opts => opts with { MaxRetries = maxRetries });

        var parameters = new MessageCreateParams
        {
            Model = _clientFactory.Settings.DefaultModel,
            MaxTokens = 300,
            Messages = [new UserMessageParam(prompt)]
        };

        try
        {
            var (message, requestId) = await MessageExtractors.CreateWithRequestIdAsync(configuredClient, parameters, ct);

            // Costura 3 (Output): HTTP 200 puede ser stop_reason = refusal
            if (MessageExtractors.IsRefusal(message))
            {
                steps.Add(new("2. Costura Output detectada (refusal)", "warning",
                    $"HTTP 200 con stop_reason=refusal (req={requestId}). Reintentando en modelo fallback {_clientFactory.Settings.FallbackModel}."));

                var fallbackParams = new MessageCreateParams
                {
                    Model = _clientFactory.Settings.FallbackModel,
                    MaxTokens = 300,
                    Messages = parameters.Messages
                };
                (message, requestId) = await MessageExtractors.CreateWithRequestIdAsync(configuredClient, fallbackParams, ct);
            }

            sw.Stop();
            steps.Add(new("2. Llamada completada con WithOptions(MaxRetries)", "ok",
                $"MaxRetries={maxRetries}, RequestID={requestId}, StopReason={MessageExtractors.ExtractStopReason(message)}"));

            return new ChapterRunResponse(
                ChapterNumber: Metadata.Number,
                Title: Metadata.Title,
                ExecutedLive: true,
                Output: MessageExtractors.ExtractAllText(message),
                Steps: steps,
                Metrics: MessageExtractors.BuildMetrics(message, requestId, sw.ElapsedMilliseconds),
                Data: new { maxRetries, matrix }
            );
        }
        // Captura de excepciones tipadas del SDK oficial: de la más específica a la más general
        catch (AnthropicRateLimitException ex)
        {
            sw.Stop();
            steps.Add(new("2. AnthropicRateLimitException (429)", "error", $"RequestID={ex.RequestID}, Status={ex.StatusCode}"));
            return new ChapterRunResponse(Metadata.Number, Metadata.Title, true,
                $"Rate limit / Spend cap (429). RequestID={ex.RequestID}. Error={ex.ApiMessage}", steps, Data: matrix);
        }
        catch (AnthropicBadRequestException ex)
        {
            sw.Stop();
            steps.Add(new("2. AnthropicBadRequestException (400)", "error", $"Integration seam: RequestID={ex.RequestID}"));
            return new ChapterRunResponse(Metadata.Number, Metadata.Title, true,
                $"Error de integración 400 (no reintentar). RequestID={ex.RequestID}. {ex.ApiMessage}", steps, Data: matrix);
        }
        catch (AnthropicUnauthorizedException ex)
        {
            sw.Stop();
            steps.Add(new("2. AnthropicUnauthorizedException (401)", "error", $"Credencial inválida: RequestID={ex.RequestID}"));
            return new ChapterRunResponse(Metadata.Number, Metadata.Title, true,
                $"Error 401 de autenticación. RequestID={ex.RequestID}.", steps, Data: matrix);
        }
        catch (AnthropicOverloadedException ex)
        {
            sw.Stop();
            steps.Add(new("2. AnthropicOverloadedException (529)", "error", $"Transport seam: RequestID={ex.RequestID}"));
            return new ChapterRunResponse(Metadata.Number, Metadata.Title, true,
                $"Servicio sobrecargado (529). RequestID={ex.RequestID}.", steps, Data: matrix);
        }
        catch (AnthropicApiException ex)
        {
            sw.Stop();
            var diagnosis = ClassifyFailure((int)ex.StatusCode, hasRetryAfter: false, stopReason: null);
            steps.Add(new("2. AnthropicApiException genérica", "error",
                $"HTTP {(int)ex.StatusCode}, RequestID={ex.RequestID}, Seam={diagnosis.Seam}"));
            return new ChapterRunResponse(Metadata.Number, Metadata.Title, true,
                $"Fallo API ({(int)ex.StatusCode}, {diagnosis.Seam}): {ex.Message} [RequestID={ex.RequestID}]", steps, Data: diagnosis);
        }
    }

    public static SeamDiagnosis ClassifyFailure(int statusCode, bool hasRetryAfter, string? stopReason)
    {
        if (statusCode == 200 && string.Equals(stopReason, "refusal", StringComparison.OrdinalIgnoreCase))
        {
            return new SeamDiagnosis(FailureSeam.Output, 200, false,
                "HTTP 200 con stop_reason=refusal: no es fallo de red; reenviar a un modelo alternativo.");
        }

        return statusCode switch
        {
            409 => new SeamDiagnosis(FailureSeam.Transport, 409, true,
                "409 conflict_error: excepción en 4xx; el SDK lo reintenta porque el conflicto concurrente puede liberarse."),
            400 or 401 or 402 or 403 or 404 or 413 => new SeamDiagnosis(FailureSeam.Integration, statusCode, false,
                $"HTTP {statusCode} determinista: corregir payload, credencial, permisos o tamaño (<32MB). Backoff empeora el fallo."),
            429 when !hasRetryAfter => new SeamDiagnosis(FailureSeam.Integration, 429, false,
                "429 sin Retry-After (posible spend-cap): no reintentar en bucle infinito; revisar límite de gasto/facturación."),
            408 or 429 or >= 500 => new SeamDiagnosis(FailureSeam.Transport, statusCode, true,
                $"HTTP {statusCode} transitorio: usar reintentos acotados con backoff exponencial respetando Retry-After."),
            _ => new SeamDiagnosis(FailureSeam.Output, statusCode, false,
                "Inspeccionar el cuerpo y stop_reason antes de pasar la respuesta aguas abajo.")
        };
    }
}
