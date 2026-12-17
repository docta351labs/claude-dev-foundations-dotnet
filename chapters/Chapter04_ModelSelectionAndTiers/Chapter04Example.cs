using Anthropic.Models.Messages;
using ClaudeCert.Core.Abstractions;
using ClaudeCert.Core.Configuration;
using ClaudeCert.Core.Helpers;
using ClaudeCert.Core.Models;

namespace ClaudeCert.Chapters.Chapter04;

public sealed record TierBenchmarkResult(
    string ModelId,
    string TierLabel,
    bool PassedCheck,
    int TurnsUsed,
    long LatencyMs,
    decimal CostPerCompletedTaskUsd,
    string RawAnswer
);

/// <summary>
/// Capítulo 4: A Model Choice Is Three Numbers You Were Not Given
/// Demuestra:
/// 1) El "triple no declarado": barra de calidad, techo de latencia y costo por tarea completada.
/// 2) Comparación empírica entre niveles (Fast/Haiku vs Default/Sonnet) sobre casos reales incluyendo casos difíciles.
/// 3) Regresión caso-por-caso (no por promedio): un cambio de modelo puede arreglar un grupo y romper otro.
/// </summary>
public sealed class Chapter04Example : IChapterExample
{
    private readonly AnthropicClientFactory _clientFactory;

    public Chapter04Example(AnthropicClientFactory clientFactory)
    {
        _clientFactory = clientFactory;
    }

    public ChapterMetadata Metadata { get; } = new(
        Number: 4,
        FolderName: "Chapter04_ModelSelectionAndTiers",
        Title: "A Model Choice Is Three Numbers You Were Not Given",
        SpanishTitle: "Selección de Modelo, Costo por Tarea y Planificación de Releases",
        DomainNumber: 5,
        DomainName: "Model Selection and Optimization",
        DomainWeightPercent: 12,
        ExamSkills: ["5.2 Model Tier Selection and Release Planning"],
        Summary: "Elegir un modelo sin tres números (barra de calidad, techo de latencia y costo por tarea) es una pregunta mal especificada. Compara siempre por costo por tarea completada (incluyendo el 10% más difícil y reintentos), nunca solo por precio por token. Un ID sin fecha desde 4.6 es un snapshot fijo, no un puntero al más nuevo.",
        KeyTakeaways: [
            "Obtén el triple no declarado (calidad mínima, latencia máxima, presupuesto por unidad de trabajo) antes de elegir nivel.",
            "Un modelo más capaz puede ser MÁS barato por tarea si termina en menos turnos o evita fallos caros en el 10% más complejo.",
            "Si la latencia es el problema y la calidad importa, baja effort, usa streaming o fast mode (2.5x velocidad, doble tarifa); bajar de nivel de modelo cambia la calidad de salida.",
            "IDs de modelo desde 4.6 (sin fecha) apuntan a un snapshot fijo. La infraestructura alrededor sí cambia y los modelos se retiran con al menos 60 días de aviso.",
            "Al migrar de versión de modelo, evalúa caso por caso contra una suite previa: un promedio estable oculta regresiones en subgrupos."
        ],
        ExamTraps: [
            new("Un ticket pide 'el mejor modelo' sin cifras de calidad, latencia ni costo", "Obtener los tres objetivos antes de preseleccionar modelos", "Elegir el modelo más caro por defecto o citar un leaderboard público"),
            new("El gasto es alto pero la calidad actual funciona", "Medir costo por tarea completada valorando el 10% más difícil", "Comparar solo el precio por token en el caso típico"),
            new("La latencia es alta pero la calidad es justa", "Reducir effort, habilitar streaming o usar fast mode", "Bajar al tier Haiku sin evaluar el impacto en calidad"),
            new("Migrar a un modelo nuevo cambiando solo el string del ID", "Re-evaluar settings (p.ej. temperature/prefill dan 400 en Opus 4.7+), prompts y conteos", "Asumir compatibilidad drop-in porque el shape del request coincide")
        ],
        DefaultPrompt: "Resuelve esta regla fiscal compleja: si el pedido es de España (ES), neto=1000, descuento=10% aplicado antes de IVA 21%, ¿cuál es el total exacto en EUR? Responde SOLO el número con 2 decimales.",
        SuggestedOptions: new Dictionary<string, string>
        {
            ["expected"] = "1089.00"
        }
    );

    public async Task<ChapterRunResponse> RunAsync(ChapterRunRequest request, CancellationToken ct = default)
    {
        var prompt = string.IsNullOrWhiteSpace(request.Prompt) ? Metadata.DefaultPrompt : request.Prompt.Trim();
        var expected = request.Options?.GetValueOrDefault("expected") ?? "1089.00";

        var unstatedTriple = new
        {
            QualityBar = "Exactitud >= 95% en cálculos fiscales (verificable por código)",
            LatencyCeilingMs = 3000,
            BudgetPerTaskUsd = 0.005m
        };

        var steps = new List<ExecutionStep>
        {
            new("1. Fijar el Triple No Declarado", "ok",
                $"Calidad='{unstatedTriple.QualityBar}', Latencia<={unstatedTriple.LatencyCeilingMs}ms, Costo<=${unstatedTriple.BudgetPerTaskUsd}/tarea.")
        };

        if (request.DryRun)
        {
            var simResults = new[]
            {
                new TierBenchmarkResult(_clientFactory.Settings.FastModel, "Fast Tier (Haiku)", false, 2, 420, 0.0011m, "1089.90 (falló descuento pre-IVA -> requirió reintento)"),
                new TierBenchmarkResult(_clientFactory.Settings.DefaultModel, "Mid Tier (Sonnet)", true, 1, 980, 0.00085m, "1089.00")
            };

            // Regresión caso a caso (promedio igual ocultando cambio de comportamiento)
            var caseDiff = ComparePerCaseRegression(
                baseline: new Dictionary<string, bool> { ["ES-VAT"] = true, ["DE-VAT"] = false },
                candidate: new Dictionary<string, bool> { ["ES-VAT"] = false, ["DE-VAT"] = true });

            steps.Add(new("2. Comparativa costo por tarea + regresión caso-a-caso", "ok",
                $"Mean baseline={caseDiff.BaselineMean:P0} == Mean candidate={caseDiff.CandidateMean:P0}, pero hubo {caseDiff.Regressions.Count} regresión oculta."));

            return new ChapterRunResponse(
                ChapterNumber: Metadata.Number,
                Title: Metadata.Title,
                ExecutedLive: false,
                Output: $"""
                         [DRY-RUN] Capítulo 4 — Selección de Modelo basada en el Triple
                         - Fast Tier ({simResults[0].ModelId}): Passed={simResults[0].PassedCheck}, Costo c/ reintento=${simResults[0].CostPerCompletedTaskUsd}
                         - Mid Tier ({simResults[1].ModelId}): Passed={simResults[1].PassedCheck}, Costo 1 turno=${simResults[1].CostPerCompletedTaskUsd}

                         Nota de release: promedio baseline={caseDiff.BaselineMean:P0} vs candidato={caseDiff.CandidateMean:P0},
                         pero el caso '{string.Join(", ", caseDiff.Regressions)}' regresionó aunque el promedio quedó igual!
                         """,
                Steps: steps,
                Data: new { unstatedTriple, simResults, caseDiff }
            );
        }

        var client = _clientFactory.CreateClient();
        var candidates = new[]
        {
            (_clientFactory.Settings.FastModel, "Fast Tier (Haiku)"),
            (_clientFactory.Settings.DefaultModel, "Balanced Tier (Sonnet)")
        };

        var results = new List<TierBenchmarkResult>();
        long totalIn = 0, totalOut = 0, totalLatency = 0;

        foreach (var (modelId, label) in candidates)
        {
            var sw = AnthropicClientFactory.StartTimer();
            var (msg, _) = await MessageExtractors.CreateWithRequestIdAsync(client, new MessageCreateParams
            {
                Model = modelId,
                MaxTokens = 128,
                System = "Calcula exactamente lo pedido y devuelve solo el número solicitado sin texto adicional.",
                Messages = [new UserMessageParam(prompt)]
            }, ct);
            sw.Stop();

            var raw = MessageExtractors.ExtractAllText(msg).Trim();
            var passed = raw.Contains(expected, StringComparison.OrdinalIgnoreCase);
            var cost = AnthropicClientFactory.EstimateCostUsd(modelId, msg.Usage.InputTokens, msg.Usage.OutputTokens);
            // Si falla la verificación, simulamos el costo real de 1 reintento en producción
            var effectiveCost = passed ? cost : cost * 2m;

            results.Add(new TierBenchmarkResult(modelId, label, passed, passed ? 1 : 2, sw.ElapsedMilliseconds, effectiveCost, raw));
            totalIn += msg.Usage.InputTokens;
            totalOut += msg.Usage.OutputTokens;
            totalLatency += sw.ElapsedMilliseconds;
        }

        steps.Add(new("2. Evaluación comparativa en vivo", "ok",
            string.Join(" | ", results.Select(r => $"{r.TierLabel}: Pass={r.PassedCheck}, {r.LatencyMs}ms, ${r.CostPerCompletedTaskUsd}"))));

        var winner = results.FirstOrDefault(r => r.PassedCheck && r.LatencyMs <= unstatedTriple.LatencyCeilingMs)
                     ?? results.OrderByDescending(r => r.PassedCheck).ThenBy(r => r.CostPerCompletedTaskUsd).First();

        return new ChapterRunResponse(
            ChapterNumber: Metadata.Number,
            Title: Metadata.Title,
            ExecutedLive: true,
            Output: $"""
                     Comparativa en vivo (esperado: {expected}):
                     {string.Join("\n", results.Select(r => $"- {r.TierLabel} ({r.ModelId}): Respuesta='{r.RawAnswer}' | Pass={r.PassedCheck} | {r.LatencyMs}ms | Costo efectivo=${r.CostPerCompletedTaskUsd}"))}

                     Ganador según el triple: {winner.TierLabel} ({winner.ModelId})
                     """,
            Steps: steps,
            Metrics: new UsageMetrics(
                winner.ModelId, totalIn, totalOut, 0, 0, "end_turn", "multi-tier-eval", totalLatency,
                results.Sum(r => r.CostPerCompletedTaskUsd)),
            Data: new { unstatedTriple, results, winner }
        );
    }

    public static (double BaselineMean, double CandidateMean, IReadOnlyList<string> Regressions, IReadOnlyList<string> Improvements)
        ComparePerCaseRegression(IReadOnlyDictionary<string, bool> baseline, IReadOnlyDictionary<string, bool> candidate)
    {
        var regressions = new List<string>();
        var improvements = new List<string>();

        foreach (var (key, basePass) in baseline)
        {
            if (candidate.TryGetValue(key, out var candPass))
            {
                if (basePass && !candPass) regressions.Add(key);
                else if (!basePass && candPass) improvements.Add(key);
            }
        }

        var bMean = baseline.Values.Count(v => v) / (double)baseline.Count;
        var cMean = candidate.Values.Count(v => v) / (double)candidate.Count;
        return (bMean, cMean, regressions, improvements);
    }
}
