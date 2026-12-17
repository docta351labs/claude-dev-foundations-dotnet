using Anthropic.Models.Messages;
using ClaudeCert.Core.Abstractions;
using ClaudeCert.Core.Configuration;
using ClaudeCert.Core.Helpers;
using ClaudeCert.Core.Models;

namespace ClaudeCert.Chapters.Chapter17;

public sealed record IdempotentRequestEnvelope(
    string CorrelationId,
    string IdempotencyKey,
    string PromptVersion,
    string SchemaVersion,
    string TargetModel
);

/// <summary>
/// Capítulo 17: Building on a Model-Shaped Dependency
/// Demuestra:
/// 1) Las 5 propiedades de un modelo como dependencia: no determinista, facturado por llamada, retiro programado, fallos con HTTP 200 y comportamiento en prosa.
/// 2) Switch abierto sobre enums (ramas conocidas + rama default explícita, NUNCA exhaustivo ni matching por texto de error).
/// 3) Concurrencia acotada con SemaphoreSlim + correlationId + idempotencyKey.
/// 4) Control de versiones de prompts/modelos/esquemas/evals y puertas CI (never exact-match, never auto-remediation).
/// </summary>
public sealed class Chapter17Example : IChapterExample
{
    private readonly AnthropicClientFactory _clientFactory;

    public Chapter17Example(AnthropicClientFactory clientFactory)
    {
        _clientFactory = clientFactory;
    }

    public ChapterMetadata Metadata { get; } = new(
        Number: 17,
        FolderName: "Chapter17_EngineeringFoundations",
        Title: "Building on a Model-Shaped Dependency",
        SpanishTitle: "Ingeniería sobre una Dependencia Probabilística (SDK, CI y Concurrencia)",
        DomainNumber: 2,
        DomainName: "Applications and Integration",
        DomainWeightPercent: 20,
        ExamSkills: [
            "2.3 Configuration and SDLC Integration (supporting)",
            "2.4 Error Handling, Retries, and Rate Limits (supporting)"
        ],
        Summary: "Un LLM no es un microservicio determinista: es no determinista, cuesta dinero en cada llamada, tiene calendario de retiro del fabricante, puede fallar devolviendo HTTP 200 (refusal/max_tokens) y se configura en prosa. Exige switch abiertos, concurrencia acotada (SemaphoreSlim), claves de correlación/idempotencia, versionado conjunto y gates de CI basados en evaluación puntuada.",
        KeyTakeaways: [
            "Las 5 propiedades: no determinista, cobrado por llamada, fechas de retiro (retirement), fallos en HTTP 200 y comportamiento especificado en prosa.",
            "Usa siempre un switch abierto sobre enums como StopReason (trata los conocidos y ten una rama default segura), nunca switches cerrados que rompan al añadir valores nuevos.",
            "No hagas parsing frágil de mensajes de error en texto libre; usa los tipos de excepción y códigos del SDK.",
            "Acota el paralelismo con SemaphoreSlim y acompaña cada petición con correlationId e idempotencyKey.",
            "En CI: compara por rúbricas/evals puntuados, contratos de esquema y regresiones de tokens; NUNCA asserts de coincidencia exacta de texto ni auto-remediación en caliente."
        ],
        ExamTraps: [
            new(
                "Un test de CI falla porque la redacción de Claude cambió ligeramente aunque cumple la rúbrica y el esquema.",
                "Usar tests de contrato de esquema + evals puntuados (score threshold) y comprobar regresiones de tokens, nunca exact string equality.",
                "Escribir assert.Equal(expectedText, responseText) sobre salidas de un modelo generativo."
            ),
            new(
                "El proveedor añade un nuevo valor de stop_reason en la API y el backend lanza SwitchExpressionException.",
                "Mantener un brazo default (_) en todo switch sobre enums de API (open enum switching).",
                "Tratar stop_reason o content block types como conjuntos cerrados sin brazo por defecto."
            )
        ],
        DefaultPrompt: "Ejecuta 2 tareas acotadas en paralelo con SemaphoreSlim, correlationId e idempotencyKey, y clasifica StopReason con switch abierto.",
        SuggestedOptions: new Dictionary<string, string>
        {
            ["maxConcurrency"] = "2",
            ["simulatedStopReason"] = "model_context_window_exceeded"
        }
    );

    public async Task<ChapterRunResponse> RunAsync(ChapterRunRequest request, CancellationToken ct = default)
    {
        var prompt = string.IsNullOrWhiteSpace(request.Prompt) ? Metadata.DefaultPrompt : request.Prompt.Trim();
        var maxConcurrency = int.TryParse(request.Options?.GetValueOrDefault("maxConcurrency"), out var mc) && mc is >= 1 and <= 5 ? mc : 2;
        var simulatedStop = request.Options?.GetValueOrDefault("simulatedStopReason") ?? "model_context_window_exceeded";

        var openSwitchResult = HandleStopReasonOpenSwitch(simulatedStop);
        var steps = new List<ExecutionStep>
        {
            new("1. Switch abierto de StopReason", "ok", openSwitchResult),
            new("2. Envoltura de trazabilidad e idempotencia", "ok",
                "Generando CorrelationId, IdempotencyKey y SemaphoreSlim acotado a " + maxConcurrency + " slots.")
        };

        var items = new[] { "Contrato-A", "Contrato-B" };

        if (request.DryRun)
        {
            var envelopes = items.Select((item, idx) => new IdempotentRequestEnvelope(
                CorrelationId: $"corr-{Guid.NewGuid():N}"[..16],
                IdempotencyKey: $"idem-ch17-{idx + 1}-v1",
                PromptVersion: "prompt@1.4.0",
                SchemaVersion: "schema@2.0.0",
                TargetModel: _clientFactory.Settings.FastModel
            )).ToList();

            var output = $"""
                [DRY-RUN Capítulo 17 - Dependencia Probabilística]
                Switch abierto sobre '{simulatedStop}': {openSwitchResult}
                Concurrencia acotada: max {maxConcurrency} peticiones simultáneas vía SemaphoreSlim.
                Versionado conjunto en Git: prompt + modelo + esquema + suite eval (commits de refactor separados de commits de comportamiento).
                Claves generadas: {string.Join(", ", envelopes.Select(e => $"{e.CorrelationId}/{e.IdempotencyKey}"))}
                """;

            return new ChapterRunResponse(
                ChapterNumber: Metadata.Number,
                Title: Metadata.SpanishTitle,
                ExecutedLive: false,
                Output: output,
                Steps: steps,
                Data: new { envelopes, openSwitchResult, maxConcurrency }
            );
        }

        var client = _clientFactory.CreateClient();
        var model = _clientFactory.Settings.FastModel;
        using var gate = new SemaphoreSlim(maxConcurrency, maxConcurrency);
        var timer = AnthropicClientFactory.StartTimer();

        var tasks = items.Select(async (item, index) =>
        {
            await gate.WaitAsync(ct);
            try
            {
                var correlationId = $"corr-ch17-{index + 1}";
                var parameters = new MessageCreateParams
                {
                    Model = model,
                    MaxTokens = 160,
                    System = "Responde en una frase breve con buenas prácticas de ingeniería de producción para modelos Claude.",
                    Metadata = new Metadata { UserID = correlationId },
                    Messages = [new UserMessageParam($"{prompt} (Elemento: {item})")]
                };

                var (msg, reqId) = await MessageExtractors.CreateWithRequestIdAsync(client, parameters, ct);
                var stopReason = MessageExtractors.ExtractStopReason(msg);
                return new
                {
                    Item = item,
                    CorrelationId = correlationId,
                    RequestId = reqId,
                    StopReasonHandled = HandleStopReasonOpenSwitch(stopReason),
                    Metrics = MessageExtractors.BuildMetrics(msg, reqId, 0),
                    Text = MessageExtractors.ExtractAllText(msg)
                };
            }
            finally
            {
                gate.Release();
            }
        });

        var results = await Task.WhenAll(tasks);
        timer.Stop();

        var totalInput = results.Sum(r => r.Metrics.InputTokens);
        var totalOutput = results.Sum(r => r.Metrics.OutputTokens);
        var combinedMetrics = new UsageMetrics(
            Model: model,
            InputTokens: totalInput,
            OutputTokens: totalOutput,
            CacheCreationInputTokens: 0,
            CacheReadInputTokens: 0,
            StopReason: string.Join(",", results.Select(r => r.StopReasonHandled)),
            RequestId: string.Join(",", results.Select(r => r.RequestId ?? "n/a")),
            LatencyMs: timer.ElapsedMilliseconds,
            EstimatedCostUsd: AnthropicClientFactory.EstimateCostUsd(model, totalInput, totalOutput)
        );

        steps.Add(new("3. Fan-out acotado completado", "ok", $"{results.Length} llamadas completadas con SemaphoreSlim en {timer.ElapsedMilliseconds} ms."));

        var outputText = string.Join("\n\n", results.Select(r => $"[{r.Item} | {r.CorrelationId} | req={r.RequestId}]\n{r.Text}\nManejo StopReason: {r.StopReasonHandled}"));

        return new ChapterRunResponse(
            ChapterNumber: Metadata.Number,
            Title: Metadata.SpanishTitle,
            ExecutedLive: true,
            Output: outputText,
            Steps: steps,
            Metrics: combinedMetrics,
            Data: results
        );
    }

    /// <summary>
    /// Demuestra switch abierto: conoce los valores esperados pero nunca falla si aparece un enum nuevo del servidor.
    /// </summary>
    public static string HandleStopReasonOpenSwitch(string stopReason) => stopReason switch
    {
        "end_turn" => "Completado con normalidad (end_turn).",
        "tool_use" => "Modelo solicitó herramienta (continuar loop agéntico).",
        "max_tokens" => "Truncado por límite de salida (revisar presupuesto o continuar).",
        "refusal" => "HTTP 200 con rechazo de seguridad (registrar en métrica separada).",
        "pause_turn" => "Turno pausado por herramienta de servidor (reanudar turno).",
        _ => $"Valor futuro/desconocido '{stopReason}': degradar de forma segura sin lanzar excepción."
    };
}
