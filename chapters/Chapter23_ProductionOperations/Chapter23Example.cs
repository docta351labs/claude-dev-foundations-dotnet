using Anthropic.Models.Messages;
using ClaudeCert.Core.Abstractions;
using ClaudeCert.Core.Configuration;
using ClaudeCert.Core.Helpers;
using ClaudeCert.Core.Models;

namespace ClaudeCert.Chapters.Chapter23;

public sealed record OperationalTelemetrySnapshot(
    long TotalCalls,
    long HttpFailures,
    long RefusalsAtHttp200,
    double P95LatencyMs,
    decimal EstimatedTelemetryCostUsd,
    decimal ProviderBilledUsd,
    int DaysUntilModelRetirement
);

/// <summary>
/// Capítulo 23: Running It After It Ships (Operaciones en Producción)
/// Demuestra:
/// 1) Producción es una fase permanente abierta: puertas reales capaces de decir "No" al despliegue.
/// 2) Telemetría desde el día 1: costo aproximado contrastado contra factura del proveedor, latencia, fallos HTTP Y tracking SEPARADO de refusals (HTTP 200).
/// 3) Calendario de retiro de modelos: aviso mínimo de 60 días (Bedrock/Vertex tienen calendarios propios).
/// 4) Bucle de aprendizaje a requisitos verificables (no folklore) y relojes de retención (6 años por defecto en Activity Feed/transcripts locales incluso tras decomisar).
/// </summary>
public sealed class Chapter23Example : IChapterExample
{
    private readonly AnthropicClientFactory _clientFactory;

    public Chapter23Example(AnthropicClientFactory clientFactory)
    {
        _clientFactory = clientFactory;
    }

    public ChapterMetadata Metadata { get; } = new(
        Number: 23,
        FolderName: "Chapter23_ProductionOperations",
        Title: "Running It After It Ships",
        SpanishTitle: "Operación en Producción: Telemetría Día 1, Refusals y Retiros",
        DomainNumber: 2,
        DomainName: "Applications and Integration",
        DomainWeightPercent: 20,
        ExamSkills: ["2.3 Configuration and SDLC Integration (supporting)"],
        Summary: "El lanzamiento no es el final: es una fase continua con gates reales capaces de decir 'No'. Requiere telemetría desde el día 1 (contraste de coste estimado frente a factura, latencia, fallos HTTP y refusals medidos aparte porque devuelven HTTP 200), vigilancia de retiros a 60 días y retención de auditoría que sobrevive al decomiso.",
        KeyTakeaways: [
            "Separa siempre el conteo de 'refusal' (HTTP 200 con stop_reason=refusal) del conteo de errores HTTP 4xx/5xx; si no, las caídas de utilidad quedan invisibles.",
            "Contrasta el coste estimado en tiempo real por tokens contra la facturación real del proveedor (cache/batches/overhead).",
            "Planifica migraciones ante avisos de retiro (60 días en Anthropic API; AWS Bedrock y GCP Vertex manejan calendarios separados).",
            "Convierte incidentes de producción en nuevos casos de evaluación y requisitos explícitos (no en folklore verbal).",
            "Los plazos de retención legal (p. ej. 6 años por defecto en logs/Activity Feed locales) siguen corriendo tras apagar el servicio."
        ],
        ExamTraps: [
            new(
                "El dashboard de producción solo alerta sobre HTTP 500/429 y muestra 99.9% de éxito mientras el 18% de usuarios recibe stop_reason=refusal.",
                "Instrumentar una métrica separada para stop_reason=refusal y anomalías de stop_reason aunque la respuesta HTTP sea 200.",
                "Confiar solo en códigos de estado HTTP para medir fallos funcionales o de seguridad."
            ),
            new(
                "Se supone que una fecha de retiro de modelo en Anthropic API coincide automáticamente con AWS Bedrock o Google Vertex AI.",
                "Verificar el calendario de cada proveedor/superficie por separado y mantener estrategia de migración probada.",
                "Asumir fechas idénticas de deprecation entre API directa, Bedrock y Vertex."
            )
        ],
        DefaultPrompt: "Evalúa la salud operativa de este servicio en producción y decide si el gate permite promocionar el cambio.",
        SuggestedOptions: new Dictionary<string, string>
        {
            ["refusalRatePercent"] = "6.5"
        }
    );

    public async Task<ChapterRunResponse> RunAsync(ChapterRunRequest request, CancellationToken ct = default)
    {
        var prompt = string.IsNullOrWhiteSpace(request.Prompt) ? Metadata.DefaultPrompt : request.Prompt.Trim();
        var refusalPct = double.TryParse(request.Options?.GetValueOrDefault("refusalRatePercent"), System.Globalization.CultureInfo.InvariantCulture, out var rp) ? rp : 6.5;

        var totalCalls = 1000L;
        var refusals = (long)Math.Round(totalCalls * (refusalPct / 100.0));
        var snapshot = new OperationalTelemetrySnapshot(
            TotalCalls: totalCalls,
            HttpFailures: 3,
            RefusalsAtHttp200: refusals,
            P95LatencyMs: 1420,
            EstimatedTelemetryCostUsd: 18.40m,
            ProviderBilledUsd: 18.95m,
            DaysUntilModelRetirement: 45
        );

        var gatePass = snapshot.RefusalsAtHttp200 <= 20 && snapshot.DaysUntilModelRetirement > 60;
        var steps = new List<ExecutionStep>
        {
            new("1. Telemetría Día 1 (incluyendo refusals HTTP 200)", snapshot.RefusalsAtHttp200 > 20 ? "warn" : "ok",
                $"HTTP fails={snapshot.HttpFailures}/1000 | Refusals(HTTP 200)={snapshot.RefusalsAtHttp200}/1000 ({refusalPct}%)."),
            new("2. Contraste coste telemetría vs factura", "ok",
                $"Estimado=${snapshot.EstimatedTelemetryCostUsd:0.00} vs Facturado=${snapshot.ProviderBilledUsd:0.00}."),
            new("3. Gate de promoción y calendario de retiro", gatePass ? "ok" : "warn",
                gatePass
                    ? "Gate aprobado."
                    : $"GATE DICE NO: refusals={refusalPct}% o retiro en {snapshot.DaysUntilModelRetirement} días (<60 días sin migración).")
        };

        if (request.DryRun)
        {
            var output = $"""
                [DRY-RUN Capítulo 23 - Operaciones en Producción]
                Decisión de Release Gate: {(gatePass ? "APROBADO" : "BLOQUEADO (el gate puede decir NO)")}
                Por qué: stop_reason='refusal' devuelve HTTP 200 y debe monitorearse aparte de errores HTTP.
                Retiro de modelo restante: {snapshot.DaysUntilModelRetirement} días (aviso estándar 60 días; Bedrock/GCP tienen calendarios independientes).
                Retención post-decomiso: las trazas/Activity Feed locales conservan relojes de retención (6 años por defecto) tras dar de baja el servicio.
                """;

            return new ChapterRunResponse(
                ChapterNumber: Metadata.Number,
                Title: Metadata.SpanishTitle,
                ExecutedLive: false,
                Output: output,
                Steps: steps,
                Data: new { snapshot, gatePass }
            );
        }

        var client = _clientFactory.CreateClient();
        var model = _clientFactory.Settings.FastModel;
        var timer = AnthropicClientFactory.StartTimer();

        var parameters = new MessageCreateParams
        {
            Model = model,
            MaxTokens = 280,
            System = "Eres SRE de plataformas LLM. Analiza la telemetría operativa en español destacando refusals HTTP 200, retiros de modelos y acciones inmediatas.",
            Messages =
            [
                new UserMessageParam(
                    $"{prompt}\n\nSnapshot: Total={snapshot.TotalCalls}, HttpFailures={snapshot.HttpFailures}, " +
                    $"RefusalsAtHttp200={snapshot.RefusalsAtHttp200}, P95={snapshot.P95LatencyMs}ms, DaysUntilRetirement={snapshot.DaysUntilModelRetirement}, GatePass={gatePass}.")
            ]
        };

        var (msg, requestId) = await MessageExtractors.CreateWithRequestIdAsync(client, parameters, ct);
        timer.Stop();

        var metrics = MessageExtractors.BuildMetrics(msg, requestId, timer.ElapsedMilliseconds);
        steps.Add(new("4. Informe SRE generado con SDK", "ok", $"Completado en {timer.ElapsedMilliseconds} ms."));

        return new ChapterRunResponse(
            ChapterNumber: Metadata.Number,
            Title: Metadata.SpanishTitle,
            ExecutedLive: true,
            Output: MessageExtractors.ExtractAllText(msg),
            Steps: steps,
            Metrics: metrics,
            Data: new { snapshot, gatePass }
        );
    }
}
