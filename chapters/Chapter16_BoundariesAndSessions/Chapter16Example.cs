using System.Text.Json;
using Anthropic.Models.Messages;
using ClaudeCert.Core.Abstractions;
using ClaudeCert.Core.Configuration;
using ClaudeCert.Core.Helpers;
using ClaudeCert.Core.Models;

namespace ClaudeCert.Chapters.Chapter16;

public enum SessionResumeAction
{
    ContinueLatest,
    ResumeById,
    ForkSession,
    StartNewConversation
}

public sealed record BoundaryAuditResult(
    bool Passed,
    IReadOnlyList<string> Violations
);

public sealed record SessionRestoreDecision(
    SessionResumeAction Action,
    bool RestoresContentHistory,
    bool RestoresPermissionPosture,
    string Explanation
);

/// <summary>
/// Capítulo 16: The Five Boundaries Your Application Crosses
/// Demuestra:
/// 1) Las 5 fronteras: Contexto de interfaz (API desnuda vs SDK vs preset vs CLI -p), Contenido entrada/salida,
///    Contrato de esquema a 3 bandas, Higiene de sesión (continue/resume/fork + 3 puertas a nueva conversación) y Pinning de plugins.
/// 2) Regla crítica de salida PII/PHI: los esquemas JSON se compilan/cachean sin protección PHI -> nunca incluir PHI en nombres, enums o patrones.
/// 3) Regla de sesión: --resume restaura contenido, NO postura (el modo plan/bypass se reinicia; las flags deben re-pasarse).
/// </summary>
public sealed class Chapter16Example : IChapterExample
{
    private readonly AnthropicClientFactory _clientFactory;

    public Chapter16Example(AnthropicClientFactory clientFactory)
    {
        _clientFactory = clientFactory;
    }

    public ChapterMetadata Metadata { get; } = new(
        Number: 16,
        FolderName: "Chapter16_BoundariesAndSessions",
        Title: "The Five Boundaries Your Application Crosses",
        SpanishTitle: "Las 5 Fronteras de la Aplicación, PII en Esquemas e Higiene de Sesión",
        DomainNumber: 2,
        DomainName: "Applications and Integration",
        DomainWeightPercent: 20,
        ExamSkills: ["2.2 Application Boundary and Surface Behavior"],
        Summary: "Toda aplicación cruza 5 fronteras: contexto de superficie (API desnuda vs Agent SDK vs CLI), contenido entrante/saliente (metadatos y nombres de archivo también llevan datos regulados), contrato de esquema a 3 bandas (aplicación, SDK, servidor), higiene de sesión (continue vs resume vs fork y las 3 puertas: reloj, evento, intención) y fijación de plugins.",
        KeyTakeaways: [
            "La API Messages desnuda no incluye herramientas, historial ni CLAUDE.md; el SDK da herramientas mínimas y -p/CLI carga el conjunto completo.",
            "Los esquemas JSON (OutputConfig / herramientas) se compilan y cachean por separado sin cobertura PHI/HIPAA: nunca pongas PII/PHI en nombres de propiedades, enums o regex.",
            "Metadatos y nombres de archivo (p. ej. informe_juan_perez_oncologia.pdf) también filtran datos regulados al borde saliente.",
            "Reanudar una sesión (--resume o --continue) restaura el contenido de la conversación, pero NO restaura la postura de permisos (plan/bypass se reinician).",
            "Las 3 puertas a una conversación nueva: reloj (TTL), evento (cambio de ticket/cliente) e intención (cambio de tema)."
        ],
        ExamTraps: [
            new(
                "Un diseño mete códigos de diagnóstico del paciente en un enum del JSON Schema de OutputConfig bajo BAA HIPAA.",
                "Rechazar el diseño: los esquemas se compilan/cachean aparte sin protección PHI; usar claves genéricas y valores únicamente en el cuerpo del mensaje.",
                "Creer que el BAA/ZDR protege el esquema JSON de herramientas o OutputConfig igual que los tokens del mensaje."
            ),
            new(
                "Tras reiniciar el proceso en modo plan o bypassPermissions, se ejecuta claude --resume <id> esperando mantener la misma postura.",
                "Volver a pasar explícitamente los flags de postura; resume solo restaura historial de mensajes, no posture/flags.",
                "Asumir que --resume restaura también los flags de permisos o el modo plan."
            )
        ],
        DefaultPrompt: "Analiza la frontera saliente y verifica que este esquema de respuesta para un portal médico cumple las reglas de no-PHI y contrato estricto.",
        SuggestedOptions: new Dictionary<string, string>
        {
            ["sessionMode"] = "resume_by_id",
            ["includePhiInSchema"] = "false"
        }
    );

    public async Task<ChapterRunResponse> RunAsync(ChapterRunRequest request, CancellationToken ct = default)
    {
        var prompt = string.IsNullOrWhiteSpace(request.Prompt) ? Metadata.DefaultPrompt : request.Prompt.Trim();
        var sessionModeRaw = request.Options?.GetValueOrDefault("sessionMode") ?? "resume_by_id";
        var simulatePhi = string.Equals(request.Options?.GetValueOrDefault("includePhiInSchema"), "true", StringComparison.OrdinalIgnoreCase);

        var candidateSchemaProps = simulatePhi
            ? new[] { "patient_name_john_doe", "icd10_cancer_stage_4", "summary" }
            : new[] { "record_category", "risk_level", "summary" };

        var candidateFileName = simulatePhi ? "analitica_maria_lopez_vih.pdf" : "doc_88412.pdf";
        var schemaAudit = AuditOutboundBoundary(candidateSchemaProps, candidateFileName);
        var sessionDecision = EvaluateSessionRestore(sessionModeRaw);

        var steps = new List<ExecutionStep>
        {
            new("1. Auditoría de frontera saliente", schemaAudit.Passed ? "ok" : "warn",
                schemaAudit.Passed
                    ? "Esquema y metadatos libres de PII/PHI en nombres de campos, enums y filename."
                    : $"Detectadas {schemaAudit.Violations.Count} violaciones de frontera saliente: {string.Join(" | ", schemaAudit.Violations)}"),
            new("2. Evaluación de sesión y postura", "ok",
                $"Acción={sessionDecision.Action} | RestauraContenido={sessionDecision.RestoresContentHistory} | RestauraPostura={sessionDecision.RestoresPermissionPosture}")
        };

        if (request.DryRun)
        {
            var output = $"""
                [DRY-RUN Capítulo 16 - 5 Fronteras y Sesiones]
                Frontera de Contexto: API Messages desnuda (sin CLAUDE.md ni herramientas implícitas).
                Frontera de Esquema y Salida: {(schemaAudit.Passed ? "APROBADA (sin PHI en schema/filename)" : "BLOQUEADA: " + string.Join("; ", schemaAudit.Violations))}
                Frontera de Sesión: {sessionDecision.Explanation}
                Las 3 puertas a nueva conversación: Reloj (expiración), Evento (cambio de entidad/ticket), Intención (cambio de tarea).
                """;

            return new ChapterRunResponse(
                ChapterNumber: Metadata.Number,
                Title: Metadata.SpanishTitle,
                ExecutedLive: false,
                Output: output,
                Steps: steps,
                Data: new { schemaAudit, sessionDecision, candidateSchemaProps, candidateFileName }
            );
        }

        var client = _clientFactory.CreateClient();
        var model = _clientFactory.Settings.FastModel;

        // Contrato de esquema a 3 bandas SIN PII/PHI en nombres de propiedades ni enums
        var safeSchema = new Dictionary<string, JsonElement>
        {
            ["type"] = JsonDocument.Parse("\"object\"").RootElement,
            ["properties"] = JsonDocument.Parse("""
                {
                  "surface_context": { "type": "string", "enum": ["bare_api", "agent_sdk", "cli_headless"] },
                  "schema_safe_for_phi": { "type": "boolean" },
                  "session_posture_preserved_on_resume": { "type": "boolean" },
                  "three_doors_to_new_session": { "type": "array", "items": { "type": "string" } },
                  "recommendation": { "type": "string" }
                }
                """).RootElement,
            ["required"] = JsonDocument.Parse("""["surface_context", "schema_safe_for_phi", "session_posture_preserved_on_resume", "three_doors_to_new_session", "recommendation"]""").RootElement,
            ["additionalProperties"] = JsonDocument.Parse("false").RootElement
        };

        var timer = AnthropicClientFactory.StartTimer();
        var parameters = new MessageCreateParams
        {
            Model = model,
            MaxTokens = 512,
            System = "Eres un arquitecto de integración de Claude. Evalúa en español las fronteras de API, esquemas y sesiones con rigor de certificación.",
            OutputConfig = new OutputConfig
            {
                Format = new JsonOutputFormat { Schema = safeSchema }
            },
            Messages =
            [
                new UserMessageParam(
                    $"{prompt}\n\nAuditoría local: Passed={schemaAudit.Passed}, Violations=[{string.Join(", ", schemaAudit.Violations)}]. " +
                    $"Modo sesión consultado: {sessionDecision.Action}.")
            ]
        };

        var (msg, requestId) = await MessageExtractors.CreateWithRequestIdAsync(client, parameters, ct);
        timer.Stop();

        var metrics = MessageExtractors.BuildMetrics(msg, requestId, timer.ElapsedMilliseconds);
        var text = MessageExtractors.ExtractAllText(msg);
        steps.Add(new("3. Contrato de esquema verificado en API", "ok", $"Structured output válido ({metrics.OutputTokens} tokens salida)."));

        return new ChapterRunResponse(
            ChapterNumber: Metadata.Number,
            Title: Metadata.SpanishTitle,
            ExecutedLive: true,
            Output: text,
            Steps: steps,
            Metrics: metrics,
            Data: new { schemaAudit, sessionDecision }
        );
    }

    public static BoundaryAuditResult AuditOutboundBoundary(IEnumerable<string> schemaFieldNames, string attachmentFilename)
    {
        var violations = new List<string>();
        string[] suspiciousMarkers = ["patient", "john", "maria", "cancer", "vih", "hiv", "icd10", "ssn", "dni"];

        foreach (var field in schemaFieldNames)
        {
            if (suspiciousMarkers.Any(m => field.Contains(m, StringComparison.OrdinalIgnoreCase)))
            {
                violations.Add($"El nombre de campo/enum '{field}' contiene posible PII/PHI; los esquemas se compilan sin protección PHI.");
            }
        }

        if (suspiciousMarkers.Any(m => attachmentFilename.Contains(m, StringComparison.OrdinalIgnoreCase)))
        {
            violations.Add($"El nombre de archivo '{attachmentFilename}' filtra datos regulados en metadatos salientes; usa un ID opaco.");
        }

        return new BoundaryAuditResult(violations.Count == 0, violations);
    }

    public static SessionRestoreDecision EvaluateSessionRestore(string mode) => mode.ToLowerInvariant() switch
    {
        "continue_latest" => new(
            SessionResumeAction.ContinueLatest,
            RestoresContentHistory: true,
            RestoresPermissionPosture: false,
            Explanation: "--continue retoma por recencia la última conversación, pero NO restaura flags de postura (plan/bypass)."),
        "fork" => new(
            SessionResumeAction.ForkSession,
            RestoresContentHistory: true,
            RestoresPermissionPosture: false,
            Explanation: "--fork clona la conversación en un nuevo ID para experimentar sin contaminar la rama original; la postura se configura al invocar."),
        "new_door" => new(
            SessionResumeAction.StartNewConversation,
            RestoresContentHistory: false,
            RestoresPermissionPosture: false,
            Explanation: "Se abre nueva conversación limpia al cruzar una de las 3 puertas: Reloj, Evento o Intención."),
        _ => new(
            SessionResumeAction.ResumeById,
            RestoresContentHistory: true,
            RestoresPermissionPosture: false,
            Explanation: "--resume <session_id> restaura el historial exacto por ID, pero reinicia la postura (hay que re-pasar flags de permisos o plan).")
    };
}
