using System.Runtime.CompilerServices;
using System.Text;
using Anthropic.Models.Messages;
using Anthropic.Models.Messages.Batches;
using ClaudeCert.Core.Abstractions;
using ClaudeCert.Core.Configuration;
using ClaudeCert.Core.Helpers;
using ClaudeCert.Core.Models;

namespace ClaudeCert.Chapters.Chapter03;

/// <summary>
/// Capítulo 3: Messages, Streaming, Batches: Who Is Waiting Decides
/// Demuestra:
/// 1) API stateless (historial completo en cada petición + system message tardío para conservar caché).
/// 2) Streaming SSE real con client.Messages.CreateStreaming (IStreamingChapterExample) leyendo stop_reason en message_delta.
/// 3) Enrutamiento de los 7 valores de stop_reason en 4 obligaciones.
/// 4) Construcción de Message Batches API (50% descuento, custom_id para unir resultados desordenados).
/// </summary>
public sealed class Chapter03Example : IStreamingChapterExample
{
    private readonly AnthropicClientFactory _clientFactory;

    public Chapter03Example(AnthropicClientFactory clientFactory)
    {
        _clientFactory = clientFactory;
    }

    public ChapterMetadata Metadata { get; } = new(
        Number: 3,
        FolderName: "Chapter03_MessagesStreamingBatches",
        Title: "Messages, Streaming, Batches: Who Is Waiting Decides",
        SpanishTitle: "Messages API, Streaming SSE y Message Batches (Quién Espera Decide)",
        DomainNumber: 2,
        DomainName: "Applications and Integration",
        DomainWeightPercent: 20,
        ExamSkills: ["2.1 Messages API Mechanics"],
        Summary: "Quien espera decide el endpoint: humano mirando pantalla -> Streaming SSE; servicio esperando retorno -> Messages síncrono; miles de ítems sin reloj individual -> Message Batches API (50% descuento, expiración 24h, correlación por custom_id). Todo call es stateless y cada respuesta obliga a leer stop_reason antes de consumir el contenido.",
        KeyTakeaways: [
            "Messages API es stateless: envías el historial completo en cada turno. En modelos nuevos, un mensaje con role='system' tras un turno user añade reglas sin invalidar el prefijo cacheado.",
            "7 valores de stop_reason -> 4 obligaciones: nada (end_turn, stop_sequence), continuar (tool_use con tool_result blocks únicamente, pause_turn reenviando la respuesta tal cual), truncado (max_tokens, model_context_window_exceeded), o enrutar (refusal).",
            "Streaming NO reduce el tiempo total de generación ni el costo en tokens: solo reduce el tiempo hasta el primer token visible y evita timeouts HTTP con max_tokens grandes.",
            "En Streaming, stop_reason llega null en message_start y se rellena en message_delta; los errores (overloaded_error) pueden llegar dentro del stream tras un HTTP 200.",
            "Batches API cuesta 50% menos, devuelve JSONL desordenado correlacionado por custom_id, y rechaza stream=true y fast mode. Los errores/cancelados/expirados no se facturan."
        ],
        ExamTraps: [
            new("Un trabajo nocturno de 30.000 documentos hace llamadas secuenciales o busca ahorrar 50%", "Message Batches API correlacionando resultados con custom_id", "Bucle síncrono/async normal o usar streaming para 'acelerar'"),
            new("Un consumidor de streaming lee stop_reason en message_start", "Leer stop_reason en message_delta y vigilar eventos de error tras el HTTP 200", "Asumir que HTTP 200 inicial implica stream sin errores"),
            new("Se envía resultado de herramienta como texto en un mensaje user normal o en turno assistant", "Enviar un nuevo turno user con SOLO bloques tool_result emparejados por tool_use_id", "Escribirlo en prosa o en el turno assistant"),
            new("Un lote (batch) devuelve resultados en orden distinto al enviado", "Unir por custom_id (hasta 64 caracteres), nunca por posición", "Usar índice del array de salida")
        ],
        DefaultPrompt: "Explica paso a paso por qué 'quien espera' determina si usar Messages síncrono, Streaming SSE o Batches API.",
        SupportsStreaming: true,
        SuggestedOptions: new Dictionary<string, string>
        {
            ["waitingParty"] = "human-watching"
        }
    );

    public async Task<ChapterRunResponse> RunAsync(ChapterRunRequest request, CancellationToken ct = default)
    {
        var prompt = string.IsNullOrWhiteSpace(request.Prompt) ? Metadata.DefaultPrompt : request.Prompt.Trim();
        var waitingParty = request.Options?.GetValueOrDefault("waitingParty") ?? "human-watching";

        // Demostración de obligación según stop_reason
        var obligations = new[]
        {
            DescribeStopReasonObligation(StopReason.EndTurn),
            DescribeStopReasonObligation(StopReason.StopSequence),
            DescribeStopReasonObligation(StopReason.ToolUse),
            DescribeStopReasonObligation(StopReason.PauseTurn),
            DescribeStopReasonObligation(StopReason.MaxTokens),
            DescribeStopReasonObligation(StopReason.ModelContextWindowExceeded),
            DescribeStopReasonObligation(StopReason.Refusal)
        };

        // Demostración de construcción de BatchCreateParams + correlación desordenada por custom_id
        var batchPreview = BuildSampleBatchParams(_clientFactory.Settings.FastModel, prompt);
        var outOfOrderJoin = CorrelateOutOfOrderBatchResults(
            submittedIds: ["invoice-101", "invoice-102", "invoice-103"],
            returnedResults:
            [
                ("invoice-103", "succeeded", "OK"),
                ("invoice-101", "errored", "No facturado"),
                ("invoice-102", "succeeded", "OK")
            ]);

        var steps = new List<ExecutionStep>
        {
            new("1. Selección por Waiting Party", "ok",
                $"WaitingParty='{waitingParty}' -> {SelectEndpointByWaitingParty(waitingParty)}"),
            new("2. Tabla stop_reason -> Obligaciones", "ok",
                "Mapeados los 7 valores documentados de stop_reason a sus 4 obligaciones."),
            new("3. Batch API + correlación por custom_id", "ok",
                $"Preparado BatchCreateParams con {batchPreview.Requests.Count} ítems; correlación por custom_id verificada (errored no se factura).")
        };

        if (request.DryRun)
        {
            return new ChapterRunResponse(
                ChapterNumber: Metadata.Number,
                Title: Metadata.Title,
                ExecutedLive: false,
                Output: $"""
                         [DRY-RUN] Capítulo 3 — Waiting Party: {waitingParty}
                         Decisión de arquitectura: {SelectEndpointByWaitingParty(waitingParty)}

                         Obligaciones por stop_reason:
                         {string.Join("\n", obligations.Select(o => $"- {o}"))}

                         Correlación de Batch desordenado por custom_id:
                         {string.Join("\n", outOfOrderJoin)}
                         """,
                Steps: steps,
                Data: new { waitingParty, obligations, outOfOrderJoin }
            );
        }

        // Ejecución live stateless multi-turno + mensaje system tardío
        var sw = AnthropicClientFactory.StartTimer();
        var client = _clientFactory.CreateClient();
        var model = _clientFactory.Settings.DefaultModel;

        var parameters = new MessageCreateParams
        {
            Model = model,
            MaxTokens = 512,
            System = "Eres un arquitecto de soluciones Claude. Responde con claridad y concisión en español.",
            Messages =
            [
                new UserMessageParam("Contexto previo: estamos diseñando una arquitectura de mensajería."),
                new AssistantMessageParam("Entendido. ¿Qué patrón de entrega necesitas evaluar?"),
                new UserMessageParam(prompt),
                // En modelos actuales un SystemMessageParam después de un turno user añade instrucción tardía sin romper prefijo previo
                new SystemMessageParam("Termina con una tabla breve de 3 filas comparando Síncrono, Streaming y Batches.")
            ]
        };

        var sb = new StringBuilder();
        string? stopReason = null;
        long inputTokens = 0;
        long outputTokens = 0;

        await foreach (var evt in client.Messages.CreateStreaming(parameters, ct))
        {
            if (evt.TryPickStart(out var start))
            {
                inputTokens = start.Message.Usage.InputTokens;
            }
            else if (evt.TryPickContentBlockDelta(out var blockDelta) && blockDelta.Delta.TryPickText(out var textDelta))
            {
                sb.Append(textDelta.Text);
            }
            else if (evt.TryPickDelta(out var msgDelta))
            {
                stopReason = msgDelta.Delta.StopReason?.ToString();
                outputTokens = msgDelta.Usage.OutputTokens;
            }
        }

        sw.Stop();
        steps.Add(new("4. Streaming SSE ejecutado en vivo", "ok",
            $"stop_reason recibido en message_delta: {stopReason ?? "end_turn"}. Tokens in={inputTokens}, out={outputTokens}."));

        return new ChapterRunResponse(
            ChapterNumber: Metadata.Number,
            Title: Metadata.Title,
            ExecutedLive: true,
            Output: sb.ToString(),
            Steps: steps,
            Metrics: new UsageMetrics(
                Model: model,
                InputTokens: inputTokens,
                OutputTokens: outputTokens,
                CacheCreationInputTokens: 0,
                CacheReadInputTokens: 0,
                StopReason: stopReason ?? "end_turn",
                RequestId: "streamed-sse",
                LatencyMs: sw.ElapsedMilliseconds,
                EstimatedCostUsd: AnthropicClientFactory.EstimateCostUsd(model, inputTokens, outputTokens)),
            Data: new { obligations, outOfOrderJoin }
        );
    }

    public async IAsyncEnumerable<StreamChunkEvent> RunStreamingAsync(
        ChapterRunRequest request,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        var prompt = string.IsNullOrWhiteSpace(request.Prompt) ? Metadata.DefaultPrompt : request.Prompt.Trim();

        if (request.DryRun)
        {
            var fakeTokens = new[]
            {
                "[DRY-RUN SSE] ",
                "1) Humano mirando cursor -> Streaming SSE (primer token <1s). ",
                "2) Servicio bloqueado esperando JSON -> POST /v1/messages síncrono. ",
                "3) 40.000 ítems nocturnos -> Message Batches API (50% dto., correlación por custom_id). "
            };
            yield return new StreamChunkEvent("message_start", Detail: "stop_reason es null en message_start");
            foreach (var chunk in fakeTokens)
            {
                await Task.Delay(120, ct);
                yield return new StreamChunkEvent("content_block_delta", TextDelta: chunk);
            }
            yield return new StreamChunkEvent("message_delta", StopReason: "end_turn",
                Metrics: new UsageMetrics(_clientFactory.Settings.DefaultModel, 48, 42, 0, 0, "end_turn", "dry-run-sse", 480, 0m));
            yield return new StreamChunkEvent("message_stop");
            yield break;
        }

        var sw = AnthropicClientFactory.StartTimer();
        var client = _clientFactory.CreateClient();
        var model = _clientFactory.Settings.DefaultModel;

        var parameters = new MessageCreateParams
        {
            Model = model,
            MaxTokens = 512,
            System = "Eres un instructor de la certificación Claude Certified Developer. Responde en español de forma clara.",
            Messages = [new UserMessageParam(prompt)]
        };

        long inputTokens = 0;
        long outputTokens = 0;
        string? stopReason = null;

        await foreach (var evt in client.Messages.CreateStreaming(parameters, ct))
        {
            if (evt.TryPickStart(out var start))
            {
                inputTokens = start.Message.Usage.InputTokens;
                yield return new StreamChunkEvent("message_start", Detail: $"Message ID={start.Message.ID}, stop_reason=null");
            }
            else if (evt.TryPickContentBlockDelta(out var blockDelta) && blockDelta.Delta.TryPickText(out var textDelta))
            {
                yield return new StreamChunkEvent("content_block_delta", TextDelta: textDelta.Text);
            }
            else if (evt.TryPickDelta(out var msgDelta))
            {
                stopReason = msgDelta.Delta.StopReason?.ToString();
                outputTokens = msgDelta.Usage.OutputTokens;
                sw.Stop();
                yield return new StreamChunkEvent("message_delta", StopReason: stopReason,
                    Metrics: new UsageMetrics(
                        model, inputTokens, outputTokens, 0, 0,
                        stopReason ?? "end_turn", "streamed-sse", sw.ElapsedMilliseconds,
                        AnthropicClientFactory.EstimateCostUsd(model, inputTokens, outputTokens)));
            }
            else if (evt.TryPickStop(out _))
            {
                yield return new StreamChunkEvent("message_stop");
            }
        }
    }

    public static string SelectEndpointByWaitingParty(string waitingParty) => waitingParty switch
    {
        "human-watching" => "POST /v1/messages con stream=true (SSE) -> progreso visible < 1s",
        "caller-blocked" => "POST /v1/messages síncrono -> objeto completo parseable",
        "concurrent-worker" => "Múltiples POST /v1/messages concurrentes con SemaphoreSlim (velocidad conversacional)",
        "overnight-batch" => "POST /v1/messages/batches -> 50% descuento, ventana hasta 24h, join por custom_id",
        _ => "POST /v1/messages"
    };

    public static string DescribeStopReasonObligation(StopReason reason) => reason switch
    {
        StopReason.EndTurn or StopReason.StopSequence => $"{reason}: Turno completo -> consumir contenido (y revisar stop_sequence).",
        StopReason.ToolUse => $"{reason}: Esperando tu ejecución -> enviar turno user con SOLO bloques tool_result + tool_use_id.",
        StopReason.PauseTurn => $"{reason}: Bucle de servidor alcanzó límite -> reenviar la respuesta intacta para reanudar.",
        StopReason.MaxTokens or StopReason.ModelContextWindowExceeded => $"{reason}: Salida truncada -> marcar incompleta o continuar deliberadamente.",
        StopReason.Refusal => $"{reason}: Llega con HTTP 200 -> reintentar la petición en otro modelo Claude; revisar stop_details.",
        _ => $"{reason}: Rama por defecto segura (política de versionado abierto)."
    };

    public static BatchCreateParams BuildSampleBatchParams(string model, string basePrompt)
    {
        return new BatchCreateParams
        {
            Requests =
            [
                new Request
                {
                    CustomID = "invoice-101",
                    Params = new Params
                    {
                        Model = model,
                        MaxTokens = 200,
                        Messages = [new UserMessageParam($"Resume ítem 101: {basePrompt}")]
                    }
                },
                new Request
                {
                    CustomID = "invoice-102",
                    Params = new Params
                    {
                        Model = model,
                        MaxTokens = 200,
                        Messages = [new UserMessageParam($"Resume ítem 102: {basePrompt}")]
                    }
                }
            ]
        };
    }

    public static IReadOnlyList<string> CorrelateOutOfOrderBatchResults(
        IReadOnlyList<string> submittedIds,
        IReadOnlyList<(string CustomId, string ResultType, string Payload)> returnedResults)
    {
        var byId = returnedResults.ToDictionary(r => r.CustomId, r => r);
        return submittedIds.Select(id =>
        {
            if (!byId.TryGetValue(id, out var res)) return $"{id}: pending/missing";
            var billed = res.ResultType == "succeeded" ? "Facturado al 50%" : "NO facturado ($0)";
            return $"{id} -> {res.ResultType} ({billed}): {res.Payload}";
        }).ToList();
    }
}
