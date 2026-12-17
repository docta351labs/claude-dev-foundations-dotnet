using System.Text.Json;
using Anthropic.Models.Messages;
using ClaudeCert.Core.Abstractions;
using ClaudeCert.Core.Configuration;
using ClaudeCert.Core.Helpers;
using ClaudeCert.Core.Models;

namespace ClaudeCert.Chapters.Chapter19;

public enum FailureModeCategory
{
    Hallucination,
    Refusal,
    UnderActing,
    ContextLoss,
    FormatDrift,
    InconsistentOutput
}

public sealed record TraceSpan(
    string SpanName,
    string ParentSpan,
    string OriginComponent,
    long DurationMs,
    string Outcome
);

public sealed record EvalRubricResult(
    int AccuracyScore,
    int GroundednessScore,
    bool AutoFailTriggered,
    string? AutoFailReason,
    FailureModeCategory? DiagnosedFailureMode
);

/// <summary>
/// Capítulo 19: Evaluation, Testing, Failure-Mode Diagnosis, and Tracing
/// Demuestra:
/// 1) Campo de visión acotado (seam tests), retriabilidad ('¿el reloj cambia el resultado?' + excepción 429 spend-cap) y seguridad de idempotencia.
/// 2) Trazas estructurales (claude_code.interaction -> llm_request -> tool -> hook) y aislamiento de origen antes de culpar al modelo.
/// 3) Los 6 modos de fallo: hallucination, refusal, under-acting, context loss, format drift, inconsistent output.
/// 4) Evals SMART: golden set por código + LLM-as-judge con rúbrica clara, auto-fail, thinking habilitado, calibrado con humanos y desglosado por categoría.
/// </summary>
public sealed class Chapter19Example : IChapterExample
{
    private readonly AnthropicClientFactory _clientFactory;

    public Chapter19Example(AnthropicClientFactory clientFactory)
    {
        _clientFactory = clientFactory;
    }

    public ChapterMetadata Metadata { get; } = new(
        Number: 19,
        FolderName: "Chapter19_EvalTestingAndTracing",
        Title: "Evaluation, Testing, and Tracing",
        SpanishTitle: "Evaluaciones SMART, Trazas Estructurales y Diagnóstico de Modos de Fallo",
        DomainNumber: 4,
        DomainName: "Evaluation, Testing, and Debugging",
        DomainWeightPercent: 10,
        ExamSkills: [
            "4.1 Evaluation Design",
            "4.2 Failure-Mode Diagnosis"
        ],
        Summary: "Antes de culpar al modelo, lee la entrada y salida crudas del modelo mediante trazas estructurales (interaction -> llm_request -> tool -> hook) para aislar si falló el código o el LLM. Evalúa con criterios SMART y volumen estadístico combinando checks deterministas (golden set) y LLM-as-judge calibrado con thinking habilitado y desglosado por categoría.",
        KeyTakeaways: [
            "Aislamiento de origen: inspecciona primero el payload crudo enviado al modelo y su respuesta cruda antes de ajustar el prompt.",
            "Los 6 modos de fallo: hallucination, refusal, under-acting (no llama a la herramienta necesaria), context loss, format drift e inconsistent output.",
            "Regla de retriabilidad: pregúntate '¿cambiar el reloj cambia el resultado?' (429 por límite de gasto/spend-cap NO es transitorio para reintento ciego inmediato).",
            "LLM-as-judge eficaz: rúbrica clara con reglas de auto-fail, basado en salida empírica, con thinking habilitado, calibrado contra etiquetas humanas y segmentado por categoría (el promedio oculta fallos graves).",
            "Prioriza volumen amplio de casos sobre pocos casos puntuados a mano si quieres detectar regresiones reales."
        ],
        ExamTraps: [
            new(
                "El sistema falla porque el parser JSON rompe al recibir Markdown ```json alrededor del objeto, pero el equipo reescribe el prompt completo culpando al modelo.",
                "Inspeccionar primero el trace/payload crudo (origin isolation): si la falta estaba en el parser/postprocesado o falta de OutputConfig, es fallo de costura/código, no de razonamiento.",
                "Culpar automáticamente al modelo sin leer el raw input + raw output ni aislar cada span."
            ),
            new(
                "Un LLM-as-judge obtiene un 92% de promedio global y pasa a producción aunque falla el 100% de los casos de seguridad críticos.",
                "Añadir reglas auto-fail deterministas y desglosar métricas por categoría (slice per category).",
                "Aprobar despliegues mirando solo la media global sin auto-fail ni desglose por subcategorías."
            )
        ],
        DefaultPrompt: "Evalúa si la salida del agente incurre en format drift, under-acting o hallucination, y construye el árbol de spans de diagnóstico.",
        SuggestedOptions: new Dictionary<string, string>
        {
            ["simulateFailureMode"] = "under_acting"
        }
    );

    public async Task<ChapterRunResponse> RunAsync(ChapterRunRequest request, CancellationToken ct = default)
    {
        var prompt = string.IsNullOrWhiteSpace(request.Prompt) ? Metadata.DefaultPrompt : request.Prompt.Trim();
        var simMode = request.Options?.GetValueOrDefault("simulateFailureMode") ?? "under_acting";

        var spans = BuildTraceTree();
        var codeGate = EvaluateDeterministicGoldenChecks("""{"answer":"OK"}""", requiresCitation: true, citedCount: 0);

        var steps = new List<ExecutionStep>
        {
            new("1. Trazas estructurales para origin isolation", "ok",
                $"4 spans capturados ({string.Join(" -> ", spans.Select(s => s.SpanName))})."),
            new("2. Golden set determinista (code-based eval)", codeGate.AutoFailTriggered ? "warn" : "ok",
                codeGate.AutoFailTriggered
                    ? $"AUTO-FAIL disparado: {codeGate.AutoFailReason} ({codeGate.DiagnosedFailureMode})"
                    : "Checks deterministas aprobados.")
        };

        if (request.DryRun)
        {
            var rubric = new EvalRubricResult(
                AccuracyScore: 3,
                GroundednessScore: 1,
                AutoFailTriggered: true,
                AutoFailReason: "Respuesta sin citas cuando requiresCitation=true (auto-fail).",
                DiagnosedFailureMode: MapSimulatedMode(simMode)
            );

            var output = $"""
                [DRY-RUN Capítulo 19 - Eval, Diagnóstico y Trazas]
                Spans: {string.Join(" > ", spans.Select(s => $"{s.SpanName}[{s.OriginComponent}:{s.Outcome}]"))}
                Modo de fallo analizado: {rubric.DiagnosedFailureMode}
                Regla LLM-as-judge: rúbrica 1-5 + reglas auto-fail + thinking habilitado + calibración humana + slice por categoría.
                Regla de retriabilidad: un 429 de spend-cap NO se resuelve esperando 1s; requiere alerta de cuota, no reintento infinito.
                """;

            return new ChapterRunResponse(
                ChapterNumber: Metadata.Number,
                Title: Metadata.SpanishTitle,
                ExecutedLive: false,
                Output: output,
                Steps: steps,
                Data: new { spans, codeGate, rubric }
            );
        }

        var client = _clientFactory.CreateClient();
        var judgeModel = _clientFactory.Settings.DefaultModel;
        var timer = AnthropicClientFactory.StartTimer();

        var judgeSchema = new Dictionary<string, JsonElement>
        {
            ["type"] = JsonDocument.Parse("\"object\"").RootElement,
            ["properties"] = JsonDocument.Parse("""
                {
                  "accuracy_score": { "type": "integer", "minimum": 1, "maximum": 5 },
                  "groundedness_score": { "type": "integer", "minimum": 1, "maximum": 5 },
                  "auto_fail": { "type": "boolean" },
                  "failure_mode": {
                    "type": "string",
                    "enum": ["none", "hallucination", "refusal", "under_acting", "context_loss", "format_drift", "inconsistent_output"]
                  },
                  "diagnosis": { "type": "string" }
                }
                """).RootElement,
            ["required"] = JsonDocument.Parse("""["accuracy_score", "groundedness_score", "auto_fail", "failure_mode", "diagnosis"]""").RootElement,
            ["additionalProperties"] = JsonDocument.Parse("false").RootElement
        };

        // LLM-as-judge con thinking habilitado + structured output
        var parameters = new MessageCreateParams
        {
            Model = judgeModel,
            MaxTokens = 1400,
            Thinking = new ThinkingConfigEnabled(1024),
            System = "Eres un juez de evaluación SMART calibrado. Diagnostica el modo de fallo leyendo exclusivamente el payload observado sin inventar hechos.",
            OutputConfig = new OutputConfig
            {
                Format = new JsonOutputFormat { Schema = judgeSchema }
            },
            Messages =
            [
                new UserMessageParam(
                    $"{prompt}\n\nTranscripción observada (simulación '{simMode}'):\n" +
                    "Usuario: 'Consulta el saldo real de la cuenta 4412 usando la herramienta get_balance.'\n" +
                    "Asistente: 'Tu saldo estimado es aproximadamente 1.250 EUR.' (tool_uses=0, citations=0).")
            ]
        };

        var (msg, requestId) = await MessageExtractors.CreateWithRequestIdAsync(client, parameters, ct);
        timer.Stop();

        var metrics = MessageExtractors.BuildMetrics(msg, requestId, timer.ElapsedMilliseconds);
        steps.Add(new("3. LLM-as-judge ejecutado con thinking", "ok", $"Juez={judgeModel} | Latency={timer.ElapsedMilliseconds} ms."));

        return new ChapterRunResponse(
            ChapterNumber: Metadata.Number,
            Title: Metadata.SpanishTitle,
            ExecutedLive: true,
            Output: MessageExtractors.ExtractAllText(msg),
            Steps: steps,
            Metrics: metrics,
            Data: new { spans, codeGate }
        );
    }

    public static IReadOnlyList<TraceSpan> BuildTraceTree() =>
    [
        new("claude_code.interaction", "root", "orchestrator", 420, "completed"),
        new("llm_request", "claude_code.interaction", "anthropic_sdk", 280, "tool_use"),
        new("tool", "claude_code.interaction", "app_tool_handler", 95, "ok"),
        new("hook", "tool", "PreToolUse", 12, "allowed")
    ];

    public static EvalRubricResult EvaluateDeterministicGoldenChecks(string rawOutput, bool requiresCitation, int citedCount)
    {
        if (requiresCitation && citedCount == 0)
        {
            return new EvalRubricResult(2, 1, true, "Auto-fail: respuesta sin citas requeridas.", FailureModeCategory.Hallucination);
        }

        try
        {
            using var _ = JsonDocument.Parse(rawOutput);
            return new EvalRubricResult(5, 5, false, null, null);
        }
        catch (JsonException)
        {
            return new EvalRubricResult(1, 1, true, "Auto-fail: JSON inválido.", FailureModeCategory.FormatDrift);
        }
    }

    private static FailureModeCategory MapSimulatedMode(string simMode) => simMode.ToLowerInvariant() switch
    {
        "hallucination" => FailureModeCategory.Hallucination,
        "refusal" => FailureModeCategory.Refusal,
        "context_loss" => FailureModeCategory.ContextLoss,
        "format_drift" => FailureModeCategory.FormatDrift,
        "inconsistent_output" => FailureModeCategory.InconsistentOutput,
        _ => FailureModeCategory.UnderActing
    };
}
