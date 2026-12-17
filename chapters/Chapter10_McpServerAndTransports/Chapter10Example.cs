using System.Text.Json;
using Anthropic.Models.Messages;
using ClaudeCert.Core.Abstractions;
using ClaudeCert.Core.Configuration;
using ClaudeCert.Core.Helpers;
using ClaudeCert.Core.Models;

namespace ClaudeCert.Chapters.Chapter10;

public sealed record McpServerSpec(
    string Name,
    int ConsumerCount,
    bool RunsAsLocalChildProcess,
    bool HasMixedPrivilegeCallers,
    string ExpectedAudience
);

/// <summary>
/// Capítulo 10: One Server, Many Clients, Transport by Locality
/// Demuestra:
/// 1) Frontera de reutilización (reuse boundary): >1 consumidor + interfaz independiente -> servidor MCP.
/// 2) Las 3 primitivas MCP por quién inicia: Tool (modelo), Resource (host por URI), Prompt (persona).
/// 3) Transporte por localidad: subproceso local -> stdio; despliegue compartido -> Streamable HTTP; en-proceso -> SDK MCP.
/// 4) Frontera de confianza (trust boundary): validar audiencia del token (no reenviar tokens ajenos), granularidad estrecha, sin stack traces.
/// </summary>
public sealed class Chapter10Example : IChapterExample
{
    private readonly AnthropicClientFactory _clientFactory;

    public Chapter10Example(AnthropicClientFactory clientFactory)
    {
        _clientFactory = clientFactory;
    }

    public ChapterMetadata Metadata { get; } = new(
        Number: 10,
        FolderName: "Chapter10_McpServerAndTransports",
        Title: "One Server, Many Clients, Transport by Locality",
        SpanishTitle: "Servidores MCP: Primitivas, Transporte por Localidad y Frontera de Confianza",
        DomainNumber: 8,
        DomainName: "Tools and MCP",
        DomainWeightPercent: 10,
        ExamSkills: ["8.2 MCP Server Development and Integration"],
        Summary: "Un servidor MCP se justifica cuando hay múltiples consumidores o un ciclo de release independiente. Separa sus 3 primitivas por quién inicia: Tool (el modelo), Resource (la app host por URI), Prompt (el usuario). El transporte lo decide dónde corre (stdio local vs Streamable HTTP remoto) y el alcance (.mcp.json vs ~/.claude.json) quién lo carga.",
        KeyTakeaways: [
            "Datos conocidos de antemano que deben estar al inicio del turno van como Resource (application-driven), no como Tool (evita un round-trip).",
            "Localidad decide transporte: proceso hijo local -> stdio (JSON-RPC por línea; logs a stderr, nunca a stdout); servidor compartido -> Streamable HTTP.",
            "Una entrada con 'url' sin 'type' en .mcp.json falla porque Claude Code la asume stdio; especifica type: 'http' (o 'streamable-http'), 'sse' o 'ws'.",
            "Alcances: .mcp.json en raíz del repo = equipo entero (pide aprobación la 1ª vez); ~/.claude.json = local/user privado. El alcance es fijo al añadirse y gana el de mayor precedencia sin fusionar campos.",
            "Un servidor compartido es una frontera de confianza: valida audiencia del token (prohibido aceptar tokens no emitidos para él), expón operaciones concretas (no SQL genérico) y oculta trazas internas."
        ],
        ExamTraps: [
            new("Un servidor corre como proceso hijo local en la máquina del desarrollador", "Usar transporte stdio", "Abrir un puerto HTTP local o soportar ambos sin motivo"),
            new("Un servidor atiende estaciones de trabajo locales y también una app web compartida", "Elegir transporte por despliegue: stdio en local y Streamable HTTP en remoto", "Imponer un único transporte en ambos o un subproceso por usuario en la nube"),
            new("Un equipo completo necesita el mismo servidor MCP al clonar el repositorio", "Configurarlo en .mcp.json en la raíz del proyecto bajo control de versiones", "Documentar pasos manuales en un README o usar alcance user"),
            new("Contratistas externos y empleados internos llaman al mismo servidor MCP", "Autenticar/autorizar en el servidor validando audiencia y acotar herramientas por operación", "Aceptar el ID declarado por el cliente o exponer una herramienta de consulta arbitraria")
        ],
        DefaultPrompt: "Analiza este esquema de base de datos suministrado como MCP Resource y propón qué consultas acotadas debería exponer el servidor.",
        SuggestedOptions: new Dictionary<string, string>
        {
            ["deployment"] = "shared-remote",
            ["callerTokenAudience"] = "mcp://analytics-server"
        }
    );

    public async Task<ChapterRunResponse> RunAsync(ChapterRunRequest request, CancellationToken ct = default)
    {
        var prompt = string.IsNullOrWhiteSpace(request.Prompt) ? Metadata.DefaultPrompt : request.Prompt.Trim();
        var deployment = request.Options?.GetValueOrDefault("deployment") ?? "shared-remote";
        var tokenAud = request.Options?.GetValueOrDefault("callerTokenAudience") ?? "mcp://analytics-server";

        var spec = new McpServerSpec(
            Name: "analytics-mcp",
            ConsumerCount: 4,
            RunsAsLocalChildProcess: deployment == "local-workstation",
            HasMixedPrivilegeCallers: true,
            ExpectedAudience: "mcp://analytics-server");

        var transport = ChooseTransport(spec);
        var authOk = ValidateServerToken(tokenAud, spec.ExpectedAudience);

        // Primitiva MCP Resource: la app host resuelve el URI ANTES de llamar a Claude (sin desperdiciar un tool call)
        const string hostFetchedResource = """
            {"uri":"db://analytics/schema/orders","tables":["orders(id, customer_id, status, total_eur)","customers(id, segment)"]}
            """;

        var steps = new List<ExecutionStep>
        {
            new("1. Reuse Boundary & Transporte por Localidad", "ok",
                $"Consumers={spec.ConsumerCount}, LocalChild={spec.RunsAsLocalChildProcess} -> Transporte={transport}"),
            new("2. Trust Boundary (Validación de Audiencia)", authOk ? "ok" : "error",
                authOk
                    ? $"Token aceptado: audiencia '{tokenAud}' coincide con '{spec.ExpectedAudience}'."
                    : $"Token RECHAZADO: audiencia '{tokenAud}' != '{spec.ExpectedAudience}' (nunca reenviar tokens ajenos)."),
            new("3. MCP Resource (Application-driven)", "ok",
                "Esquema db://analytics/schema/orders inyectado por el host al inicio del turno sin gastar round-trip de Tool.")
        };

        if (request.DryRun || !authOk)
        {
            return new ChapterRunResponse(
                ChapterNumber: Metadata.Number,
                Title: Metadata.Title,
                ExecutedLive: false,
                Output: $"""
                         [DRY-RUN] Capítulo 10 — Arquitectura MCP
                         - Transporte recomendado: {transport}
                         - Validación token en servidor: {(authOk ? "AUTORIZADO" : "DENEGADO (401/403 - token con audiencia errónea)")}
                         - Resource inyectado por Host: {hostFetchedResource.Trim()}
                         - Configuración compartida de equipo: ver archivo chapters/Chapter10_McpServerAndTransports/sample.mcp.json
                         """,
                Steps: steps,
                Data: new { spec, transport, authOk, hostFetchedResource }
            );
        }

        var sw = AnthropicClientFactory.StartTimer();
        var client = _clientFactory.CreateClient();
        var model = _clientFactory.Settings.DefaultModel;

        // Herramienta MCP estrecha (nunca un run_arbitrary_sql genérico)
        var narrowTool = new Tool
        {
            Name = "analytics_get_daily_order_totals",
            Description = "Devuelve totales agregados de pedidos por día y segmento. No acepta SQL libre.",
            Strict = true,
            InputSchema = new InputSchema
            {
                Properties = new Dictionary<string, JsonElement>
                {
                    ["date"] = JsonDocument.Parse("""{"type":"string","description":"Fecha YYYY-MM-DD"}""").RootElement
                },
                Required = ["date"]
            }
        };

        var (msg, reqId) = await MessageExtractors.CreateWithRequestIdAsync(client, new MessageCreateParams
        {
            Model = model,
            MaxTokens = 300,
            System = "Eres arquitecto MCP. Explica qué primitivas y herramientas acotadas usar según el Resource adjunto.",
            Tools = [narrowTool],
            Messages =
            [
                new UserMessageParam($"<mcp_resource>{hostFetchedResource}</mcp_resource>\n{prompt}")
            ]
        }, ct);
        sw.Stop();

        return new ChapterRunResponse(
            ChapterNumber: Metadata.Number,
            Title: Metadata.Title,
            ExecutedLive: true,
            Output: MessageExtractors.ExtractAllText(msg),
            Steps: steps,
            Metrics: MessageExtractors.BuildMetrics(msg, reqId, sw.ElapsedMilliseconds),
            Data: new { transport, authOk }
        );
    }

    public static string ChooseTransport(McpServerSpec spec)
    {
        if (spec.ConsumerCount <= 1) return "In-process / Custom Tool (sin sobrecarga de servidor MCP)";
        return spec.RunsAsLocalChildProcess
            ? "stdio (proceso hijo local, JSON-RPC en stdin/stdout, logs a stderr)"
            : "Streamable HTTP (endpoint único POST+GET, type='http' en .mcp.json)";
    }

    public static bool ValidateServerToken(string? presentedAudience, string expectedAudience) =>
        string.Equals(presentedAudience, expectedAudience, StringComparison.Ordinal);
}
