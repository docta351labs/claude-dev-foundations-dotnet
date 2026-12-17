using Anthropic.Models.Messages;
using ClaudeCert.Core.Abstractions;
using ClaudeCert.Core.Configuration;
using ClaudeCert.Core.Helpers;
using ClaudeCert.Core.Models;

namespace ClaudeCert.Chapters.Chapter15;

public sealed record PlatformCandidate(
    string Name,
    bool SupportsHipaaBaa,
    bool SupportsZeroDataRetention,
    bool SupportsEuWorkspaceResidency,
    int ExpectedLatencyMs,
    decimal MonthlyInfraCostUsd
);

/// <summary>
/// Capítulo 15: The Constraints Nobody States Decide the Design
/// Demuestra:
/// 1) Standing constraints (multi-tenancy, auditoría, invalidación) y requisitos funcionales comprobables (pass/fail).
/// 2) Filtro de admisibilidad por reglas duras (HIPAA, ZDR, residencia): NUNCA se ponderan frente a velocidad o costo.
/// 3) Independencia entre dónde corre la inferencia (inference_geo por llamada/workspace, 1.1x en US) y dónde se almacena (workspace geo fijo al crear).
/// 4) Registro ADR documentando comportamientos, restricciones y la fuente/propietario de cada restricción.
/// </summary>
public sealed class Chapter15Example : IChapterExample
{
    private readonly AnthropicClientFactory _clientFactory;

    public Chapter15Example(AnthropicClientFactory clientFactory)
    {
        _clientFactory = clientFactory;
    }

    public ChapterMetadata Metadata { get; } = new(
        Number: 15,
        FolderName: "Chapter15_RequirementsAndConstraints",
        Title: "The Constraints Nobody States Decide the Design",
        SpanishTitle: "Requisitos Verificables y Restricciones Duras de Despliegue",
        DomainNumber: 1,
        DomainName: "Agents and Workflows",
        DomainWeightPercent: 17,
        ExamSkills: ["1.1 Architecture and Runtime Selection (supporting)"],
        Summary: "Un objetivo vago ('que sea rápido y seguro') no es un requisito porque nadie puede suspenderlo. Las restricciones de infraestructura (latencia en usuario, pico de volumen, jurisdicción/regulación, identidad/auditoría) se obtienen preguntando antes de diseñar. Una regla de residencia o HIPAA elimina candidatos antes de comparar costo o velocidad.",
        KeyTakeaways: [
            "Prueba de requisito funcional: ¿qué observación demostraría que se rompió? Si no hay ninguna, es una preferencia.",
            "Una regla de residencia, retención (ZDR) o cumplimiento (HIPAA) es un filtro binario de admisibilidad, nunca una variable a equilibrar frente a latencia o facilidad.",
            "Dónde corre la inferencia (inference_geo: 'us'/'global', 1.1x en US desde 4.6) es independiente de la geografía del workspace (fija al crear, no cambiable luego).",
            "HIPAA readiness exige BAA firmado y es permanente en la organización; características no cubiertas fallan con 400 (no degradan silenciosamente).",
            "En Bedrock y Google Cloud, el proveedor cloud es el procesador de datos y rigen sus políticas de retención."
        ],
        ExamTraps: [
            new("Un requisito regulatorio o de residencia compite contra una fecha límite o plataforma más rápida", "Tratar la regulación como filtro que elimina opciones no conformes antes de comparar", "Ponderar regulación vs velocidad o proponer 'desplegar primero y migrar luego'"),
            new("Se añade caché a un módulo de autorización multi-tenant para mejorar latencia", "Elicitar invariantes de aislamiento por tenant, invalidación y auditoría antes de diseñar", "Iterar o lanzar detrás de feature flag (un fallo de tenencia es silencioso y raro)"),
            new("Un objetivo dice 'respuestas precisas y seguras'", "Convertirlo en criterios observables con umbral (p.ej. <0.1% falsos positivos en 10k pruebas)", "Aceptar el objetivo vago y pasar directamente a elegir modelo"),
            new("Documentar solo la decisión técnica sin nombrar de dónde salió cada restricción", "Registrar comportamientos, restricciones y la fuente/propietario que impuso cada una", "Justificar la plataforma por familiaridad del equipo")
        ],
        DefaultPrompt: "Convierte este objetivo de negocio en 3 requisitos funcionales verificables (pass/fail) y un ADR breve: 'Queremos aprobar facturas de proveedores más rápido sin que cumplimiento revise todo'.",
        SuggestedOptions: new Dictionary<string, string>
        {
            ["requireHipaa"] = "true",
            ["requireZdr"] = "false"
        }
    );

    public async Task<ChapterRunResponse> RunAsync(ChapterRunRequest request, CancellationToken ct = default)
    {
        var prompt = string.IsNullOrWhiteSpace(request.Prompt) ? Metadata.DefaultPrompt : request.Prompt.Trim();
        var requireHipaa = string.Equals(request.Options?.GetValueOrDefault("requireHipaa"), "true", StringComparison.OrdinalIgnoreCase);
        var requireZdr = string.Equals(request.Options?.GetValueOrDefault("requireZdr"), "true", StringComparison.OrdinalIgnoreCase);

        var candidates = new[]
        {
            new PlatformCandidate("Managed Agents Cloud", SupportsHipaaBaa: false, SupportsZeroDataRetention: false, SupportsEuWorkspaceResidency: false, ExpectedLatencyMs: 650, MonthlyInfraCostUsd: 120m),
            new PlatformCandidate("First-Party Messages API (HIPAA Org)", SupportsHipaaBaa: true, SupportsZeroDataRetention: true, SupportsEuWorkspaceResidency: true, ExpectedLatencyMs: 820, MonthlyInfraCostUsd: 150m),
            new PlatformCandidate("Amazon Bedrock (AWS BAA)", SupportsHipaaBaa: true, SupportsZeroDataRetention: true, SupportsEuWorkspaceResidency: true, ExpectedLatencyMs: 900, MonthlyInfraCostUsd: 210m)
        };

        var admissible = FilterByHardConstraints(candidates, requireHipaa, requireZdr).OrderBy(c => c.ExpectedLatencyMs).ToList();

        var steps = new List<ExecutionStep>
        {
            new("1. Filtro de Restricciones Duras", "ok",
                $"HIPAA={requireHipaa}, ZDR={requireZdr} -> Admisibles: {string.Join(", ", admissible.Select(a => a.Name))} (Managed Agents descartado por hecho regulatorio, no por preferencia)."),
            new("2. Ranking entre supervivientes", "ok",
                $"Ganador por latencia entre opciones conformes: {admissible.FirstOrDefault()?.Name ?? "Ninguno"}.")
        };

        if (request.DryRun)
        {
            return new ChapterRunResponse(
                ChapterNumber: Metadata.Number,
                Title: Metadata.Title,
                ExecutedLive: false,
                Output: $"""
                         [DRY-RUN] Capítulo 15 — Filtro de Restricciones y Requisitos Verificables
                         Candidatos evaluados (HIPAA={requireHipaa}, ZDR={requireZdr}):
                         {string.Join("\n", candidates.Select(c => $"- {c.Name}: Admisible={admissible.Contains(c)} | Latencia={c.ExpectedLatencyMs}ms | Costo=${c.MonthlyInfraCostUsd}"))}

                         Regla del examen: Una restricción regulatoria nunca compite dentro de una matriz de pesos; elimina candidatos antes de comparar latencia o precio.
                         """,
                Steps: steps,
                Data: new { candidates, admissible }
            );
        }

        var sw = AnthropicClientFactory.StartTimer();
        var client = _clientFactory.CreateClient();
        var model = _clientFactory.Settings.DefaultModel;

        var (msg, reqId) = await MessageExtractors.CreateWithRequestIdAsync(client, new MessageCreateParams
        {
            Model = model,
            MaxTokens = 400,
            System = "Eres un arquitecto de requisitos. Transforma objetivos vagos en requisitos pass/fail medibles y añade la fuente de cada restricción (Legal, Seguridad, Operaciones).",
            Messages = [new UserMessageParam(prompt)]
        }, ct);
        sw.Stop();

        return new ChapterRunResponse(
            ChapterNumber: Metadata.Number,
            Title: Metadata.Title,
            ExecutedLive: true,
            Output: MessageExtractors.ExtractAllText(msg),
            Steps: steps,
            Metrics: MessageExtractors.BuildMetrics(msg, reqId, sw.ElapsedMilliseconds),
            Data: new { admissible }
        );
    }

    public static IReadOnlyList<PlatformCandidate> FilterByHardConstraints(
        IEnumerable<PlatformCandidate> candidates,
        bool requireHipaa,
        bool requireZdr)
    {
        return candidates
            .Where(c => (!requireHipaa || c.SupportsHipaaBaa) && (!requireZdr || c.SupportsZeroDataRetention))
            .ToList();
    }
}
