using Anthropic.Models.Messages;
using ClaudeCert.Core.Abstractions;
using ClaudeCert.Core.Configuration;
using ClaudeCert.Core.Helpers;
using ClaudeCert.Core.Models;

namespace ClaudeCert.Chapters.Chapter07;

public sealed record SimulatedTurn(string Role, string ToolName, string Content, int EstimatedTokens);

/// <summary>
/// Capítulo 7: The Window Is a Budget, and Everything Competes
/// Demuestra:
/// 1) Medición del presupuesto de ventana sin ejecutar inferencia mediante client.Messages.CountTokens.
/// 2) Bloat (tamaño -> costo/400) vs Drift (atención -> el modelo ignora reglas tempranas o elige mal herramientas).
/// 3) Palanca 1: Clearing de resultados antiguos con placeholders, keep=N y exclude_tools.
/// 4) Palanca 2: Compaction (resumen) protegiendo las restricciones críticas fuera de la región compactada (en System).
/// 5) Palanca 3: Aislamiento en subagentes (el padre solo recibe el resumen final, no los tool_results intermedios).
/// </summary>
public sealed class Chapter07Example : IChapterExample
{
    private readonly AnthropicClientFactory _clientFactory;

    public Chapter07Example(AnthropicClientFactory clientFactory)
    {
        _clientFactory = clientFactory;
    }

    public ChapterMetadata Metadata { get; } = new(
        Number: 7,
        FolderName: "Chapter07_ContextBudgetManagement",
        Title: "The Window Is a Budget, and Everything Competes",
        SpanishTitle: "Gestión del Presupuesto de Contexto: Clearing, Compaction y Aislamiento",
        DomainNumber: 6,
        DomainName: "Prompt and Context Engineering",
        DomainWeightPercent: 15,
        ExamSkills: ["6.1 Context Management for Long-Running Sessions"],
        Summary: "Todo compite por un único presupuesto de atención (system, herramientas, historial, tool_results, salida y thinking). El bloat se ve en el gasto o en un 400; el drift ocurre en silencio cuando el contexto gastado ahoga las reglas. Usa CountTokens para medir, clearing para borrar resultados viejos, compaction para resumir manteniendo reglas en System, y subagentes para aislar lecturas grandes.",
        KeyTakeaways: [
            "El prompt caching cambia el precio de los tokens, NO el espacio que ocupan en la ventana.",
            "Una ventana más grande no cura el drift: conserva cada distracción con todo detalle.",
            "Clearing elimina tool_results antiguos dejando un placeholder (para que Claude sepa que existieron), respetando keep, clear_at_least y exclude_tools; invalida caché desde el punto limpiado.",
            "Compaction resume al pasar el umbral (default 150k, mínimo 50k). Como resumir es con pérdida, toda regla crítica debe vivir en System o reinyectarse fuera del historial compactable.",
            "Los subagentes ejecutan en su propia ventana aislada: solo su mensaje final vuelve al padre (pero no heredan historial si no pasan explícitamente por el prompt de lanzamiento)."
        ],
        ExamTraps: [
            new("Un agente elige mal herramientas tras 15 llamadas aunque hay espacio en la ventana", "Limpiar spent context o compactar protegiendo el estado/reglas actuales", "Ampliar la ventana del modelo o reescribir las descripciones"),
            new("Una restricción se olvida después de varias compactaciones", "Mover la restricción fuera de la región compactable (a System o registro reinyectado)", "Subir el umbral de compactación o repetir 'recuerda esta regla' en el chat"),
            new("Un paso de análisis debe revisar decenas de archivos sin contaminar el hilo principal", "Aislar la exploración en un subagente pasándole explícitamente rutas y criterios en su prompt", "Pasar todo el historial o leer todo en el contexto principal"),
            new("Se asume que un segundo paso ve lo que halló el primero automáticamente", "Pasar explícitamente los hallazgos en el prompt del siguiente paso", "Asumir contexto compartido entre agentes separados")
        ],
        DefaultPrompt: "¿Por qué degradan las decisiones de un agente tras 20 tool calls aunque no supere el límite de 200k tokens?",
        SuggestedOptions: new Dictionary<string, string>
        {
            ["keepRecentToolResults"] = "2",
            ["excludeTool"] = "compliance_policy_lookup"
        }
    );

    public async Task<ChapterRunResponse> RunAsync(ChapterRunRequest request, CancellationToken ct = default)
    {
        var prompt = string.IsNullOrWhiteSpace(request.Prompt) ? Metadata.DefaultPrompt : request.Prompt.Trim();
        var keepRecent = int.TryParse(request.Options?.GetValueOrDefault("keepRecentToolResults"), out var k) ? k : 2;
        var excludedTool = request.Options?.GetValueOrDefault("excludeTool") ?? "compliance_policy_lookup";

        // Regla crítica fuera de la zona compactable (Top-level System)
        const string standingSystemRule = "REGLA INVARIANTE: Nunca apruebes transferencias > $10,000 sin doble firma (se mantiene fuera de la región compactable).";

        var history = new List<SimulatedTurn>
        {
            new("tool_result", "compliance_policy_lookup", "Política vigente: doble firma obligatoria sobre $10,000.", 180),
            new("tool_result", "search_logs", new string('A', 3500), 1000),
            new("tool_result", "read_large_file", new string('B', 4200), 1200),
            new("tool_result", "get_account_balance", "Balance actual: $14,500 USD.", 120),
            new("tool_result", "get_exchange_rate", "EUR/USD = 1.085.", 90)
        };

        var beforeTokens = history.Sum(h => h.EstimatedTokens);
        var clearedHistory = ClearOldToolResults(history, keepRecent, new HashSet<string> { excludedTool });
        var afterTokens = clearedHistory.Sum(h => h.EstimatedTokens);

        var steps = new List<ExecutionStep>
        {
            new("1. Diagnóstico de Spent Context", "ok",
                $"Antes de limpiar: {beforeTokens} tokens estimados en tool_results ({history.Count} bloques)."),
            new("2. Context Clearing (exclude_tools + keep)", "ok",
                $"Protegido '{excludedTool}' y últimos {keepRecent} resultados. Reducido a {afterTokens} tokens (ahorro: {beforeTokens - afterTokens} tokens) dejando placeholders.")
        };

        if (request.DryRun)
        {
            return new ChapterRunResponse(
                ChapterNumber: Metadata.Number,
                Title: Metadata.Title,
                ExecutedLive: false,
                Output: $"""
                         [DRY-RUN] Capítulo 7 — Presupuesto de Ventana
                         Regla protegida en System: {standingSystemRule}

                         Historial tras Context Clearing (keep={keepRecent}, exclude='{excludedTool}'):
                         {string.Join("\n", clearedHistory.Select(t => $"- [{t.ToolName}] ({t.EstimatedTokens} tok): {(t.Content.Length > 90 ? t.Content[..90] + "..." : t.Content)}"))}

                         Nota: En ejecución en vivo, este capítulo invoca client.Messages.CountTokens() gratuitamente antes de enviar inferencia.
                         """,
                Steps: steps,
                Data: new { beforeTokens, afterTokens, clearedHistory }
            );
        }

        var sw = AnthropicClientFactory.StartTimer();
        var client = _clientFactory.CreateClient();
        var model = _clientFactory.Settings.DefaultModel;

        // Medición real y gratuita de tokens sin inferencia usando client.Messages.CountTokens
        var countBefore = await client.Messages.CountTokens(new MessageCountTokensParams
        {
            Model = model,
            System = standingSystemRule,
            Messages = history.Select(h => (MessageParam)new UserMessageParam($"[{h.ToolName}] {h.Content}")).Append(new UserMessageParam(prompt)).ToList()
        }, ct);

        var compactedMessages = clearedHistory
            .Select(h => (MessageParam)new UserMessageParam($"[{h.ToolName}] {h.Content}"))
            .Append(new UserMessageParam(prompt))
            .ToList();

        var countAfter = await client.Messages.CountTokens(new MessageCountTokensParams
        {
            Model = model,
            System = standingSystemRule,
            Messages = compactedMessages
        }, ct);

        steps.Add(new("3. client.Messages.CountTokens (sin coste de inferencia)", "ok",
            $"Medido en API: antes={countBefore.InputTokens} tokens -> después={countAfter.InputTokens} tokens."));

        var (message, requestId) = await MessageExtractors.CreateWithRequestIdAsync(client, new MessageCreateParams
        {
            Model = model,
            MaxTokens = 350,
            System = standingSystemRule,
            Messages = compactedMessages
        }, ct);

        sw.Stop();
        steps.Add(new("4. Inferencia tras curación de contexto", "ok", $"RequestID={requestId}, StopReason={MessageExtractors.ExtractStopReason(message)}"));

        return new ChapterRunResponse(
            ChapterNumber: Metadata.Number,
            Title: Metadata.Title,
            ExecutedLive: true,
            Output: MessageExtractors.ExtractAllText(message),
            Steps: steps,
            Metrics: MessageExtractors.BuildMetrics(message, requestId, sw.ElapsedMilliseconds),
            Data: new { countBefore = countBefore.InputTokens, countAfter = countAfter.InputTokens }
        );
    }

    public static IReadOnlyList<SimulatedTurn> ClearOldToolResults(
        IReadOnlyList<SimulatedTurn> turns,
        int keepRecent,
        ISet<string> excludeTools)
    {
        var result = new List<SimulatedTurn>(turns.Count);
        int cutoff = Math.Max(0, turns.Count - keepRecent);

        for (int i = 0; i < turns.Count; i++)
        {
            var t = turns[i];
            if (i < cutoff && !excludeTools.Contains(t.ToolName))
            {
                var placeholder = $"[Resultado anterior de '{t.ToolName}' limpiado para ahorrar contexto]";
                result.Add(t with { Content = placeholder, EstimatedTokens = 15 });
            }
            else
            {
                result.Add(t);
            }
        }
        return result;
    }
}
