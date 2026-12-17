using Anthropic.Models.Messages;
using ClaudeCert.Core.Abstractions;
using ClaudeCert.Core.Configuration;
using ClaudeCert.Core.Helpers;
using ClaudeCert.Core.Models;

namespace ClaudeCert.Chapters.Chapter08;

public sealed record CostProjectionReport(
    long RequestsPerMonth,
    long InputTokensPerRequest,
    long OutputTokensPerRequest,
    double CacheReadRatio,
    decimal MonthlyWithoutCacheUsd,
    decimal MonthlyWith5mCacheUsd,
    decimal SavingsPercent
);

/// <summary>
/// Capítulo 8: Cost Follows What You Resend, Not What You Ask
/// Demuestra:
/// 1) Costo arrastrado (carried cost): crece cuadráticamente O(N^2) con el número de turnos.
/// 2) Proyección pre-lanzamiento con 5 cantidades + client.Messages.CountTokens (gratis).
/// 3) Prompt Caching con CacheControlEphemeral sobre un prefijo estable (&gt;1024 tokens):
///    orden tools -> system -> messages, sin marcas de tiempo móviles delante del breakpoint.
/// 4) Dos llamadas consecutivas en vivo para verificar CacheCreationInputTokens -> CacheReadInputTokens (0.1x).
/// </summary>
public sealed class Chapter08Example : IChapterExample
{
    private readonly AnthropicClientFactory _clientFactory;

    public Chapter08Example(AnthropicClientFactory clientFactory)
    {
        _clientFactory = clientFactory;
    }

    public ChapterMetadata Metadata { get; } = new(
        Number: 8,
        FolderName: "Chapter08_CostAndPromptCaching",
        Title: "Cost Follows What You Resend, Not What You Ask",
        SpanishTitle: "Economía de Tokens, Atribución y Prompt Caching",
        DomainNumber: 5,
        DomainName: "Model Selection and Optimization",
        DomainWeightPercent: 12,
        ExamSkills: ["5.3 Cost Diagnosis and Optimization"],
        Summary: "En conversaciones largas el costo crece con el cuadrado del número de turnos porque reenvías toda la historia. El output cuesta ~5x el input. Usa CountTokens para proyectar antes de lanzar, atribuye tokens por funcionalidad antes de optimizar, y coloca hasta 4 breakpoints de caché (CacheControlEphemeral) sin contenido dinámico delante del prefijo.",
        KeyTakeaways: [
            "4 tarifas: input (1x), output (~5x), cache write 5m (1.25x) / 1h (2x), cache read (0.1x). Los multiplicadores se acumulan con Batches (0.5x).",
            "Orden de prefijo en caché: tools -> system -> messages. Un cambio en un nivel invalida ese nivel y todos los posteriores.",
            "Nunca pongas timestamps, IDs de petición ni líneas de estado delante del breakpoint: convierte cada petición en cache write (más caro que sin caché).",
            "Un prompt bajo el mínimo cacheable del modelo se procesa SIN error y con ambos contadores (creation y read) a 0.",
            "Cuando una conversación supera 20 bloques desde la última escritura, la ventana de lookback (20 bloques) pierde el breakpoint: añade un segundo breakpoint más cerca del final creciente desde el inicio."
        ],
        ExamTraps: [
            new("El caché está activo pero cache_read_input_tokens siempre es 0", "Buscar un byte móvil delante del breakpoint o verificar el mínimo de tokens", "Añadir más breakpoints o subir el TTL a 1 hora"),
            new("La tasa de acierto de caché decae cuando las conversaciones superan 20 turnos", "Añadir un segundo breakpoint más cerca del extremo creciente desde el inicio", "Aumentar el TTL o re-marcar el mismo bloque inicial"),
            new("No se sabe qué funcionalidad dispara la factura", "Instrumentar tokens_in, tokens_out y feature antes de optimizar (deduplicando tool calls paralelas)", "Aplicar un recorte uniforme o bajar de modelo en todo el tráfico"),
            new("Bajar max_tokens para ahorrar dinero", "Usar un presupuesto visible para el modelo (task budget), no max_tokens", "Reducir max_tokens (solo trunca, descarta y factura igual)")
        ],
        DefaultPrompt: "Resume en 2 frases la regla de oro del capítulo 8 sobre la colocación de breakpoints de caché.",
        SuggestedOptions: new Dictionary<string, string>
        {
            ["cacheTtl"] = "5m"
        }
    );

    public async Task<ChapterRunResponse> RunAsync(ChapterRunRequest request, CancellationToken ct = default)
    {
        var prompt = string.IsNullOrWhiteSpace(request.Prompt) ? Metadata.DefaultPrompt : request.Prompt.Trim();
        var ttlOption = request.Options?.GetValueOrDefault("cacheTtl") ?? "5m";
        var ttl = ttlOption == "1h" ? Ttl.Ttl1h : Ttl.Ttl5m;

        // Prefijo estable >1024 tokens (para superar el umbral mínimo de cacheo) SIN datos variables delante
        var stableKnowledgeBase = BuildLargeStableManual();
        var projection = ProjectMonthlyCost(_clientFactory.Settings.DefaultModel, 50_000, 2_500, 300, 0.85);

        var steps = new List<ExecutionStep>
        {
            new("1. Proyección pre-lanzamiento (5 cantidades)", "ok",
                $"50k req/mes -> Sin caché=${projection.MonthlyWithoutCacheUsd}, Con caché 5m=${projection.MonthlyWith5mCacheUsd} (ahorro {projection.SavingsPercent}%)."),
            new("2. Orden del prefijo y ubicación de datos dinámicos", "ok",
                $"CacheControlEphemeral(Ttl={ttlOption}) en el bloque final del System estable; timestamp dinámico colocado en el turno User posterior.")
        };

        if (request.DryRun)
        {
            return new ChapterRunResponse(
                ChapterNumber: Metadata.Number,
                Title: Metadata.Title,
                ExecutedLive: false,
                Output: $"""
                         [DRY-RUN] Capítulo 8 — Costo y Prompt Caching
                         Proyección mensual (50.000 peticiones, 2.500 tok entrada, 300 tok salida, 85% acierto caché):
                         - Sin caché: ${projection.MonthlyWithoutCacheUsd:N2}
                         - Con caché ({ttlOption}): ${projection.MonthlyWith5mCacheUsd:N2} (Ahorro: {projection.SavingsPercent}%)

                         Demostración de prefijo estable (~{Math.Ceiling(stableKnowledgeBase.Length / 3.5)} tokens est.):
                         - [CORRECTO] System[0] = Manual estable + CacheControlEphemeral(Ttl={ttlOption})
                         - [CORRECTO] User[0]   = Timestamp de petición ({DateTimeOffset.UtcNow:O}) + '{prompt}'
                         - [ANTI-PATRÓN evitado] Poner el timestamp al inicio del System invalidaría el 100% de las lecturas.
                         """,
                Steps: steps,
                Data: new { projection, ttl = ttlOption }
            );
        }

        var sw = AnthropicClientFactory.StartTimer();
        var client = _clientFactory.CreateClient();
        var model = _clientFactory.Settings.DefaultModel;

        var cachedSystemBlocks = new List<TextBlockParam>
        {
            new(stableKnowledgeBase)
            {
                CacheControl = new CacheControlEphemeral { Ttl = ttl }
            }
        };

        // Turno 1: debe escribir en caché (CacheCreationInputTokens > 0)
        var (msg1, req1) = await MessageExtractors.CreateWithRequestIdAsync(client, new MessageCreateParams
        {
            Model = model,
            MaxTokens = 200,
            System = cachedSystemBlocks,
            Messages = [new UserMessageParam($"[RequestTime={DateTimeOffset.UtcNow:O}] {prompt}")]
        }, ct);

        // Turno 2 inmediato con prefijo idéntico y timestamp distinto DESPUÉS del breakpoint: debe leer de caché (0.1x)
        var (msg2, req2) = await MessageExtractors.CreateWithRequestIdAsync(client, new MessageCreateParams
        {
            Model = model,
            MaxTokens = 200,
            System = cachedSystemBlocks,
            Messages = [new UserMessageParam($"[RequestTime={DateTimeOffset.UtcNow.AddSeconds(1):O}] Responde en 1 frase: ¿qué se ahorra con Prompt Caching?")]
        }, ct);
        sw.Stop();

        var c1Create = msg1.Usage.CacheCreationInputTokens ?? 0;
        var c1Read = msg1.Usage.CacheReadInputTokens ?? 0;
        var c2Create = msg2.Usage.CacheCreationInputTokens ?? 0;
        var c2Read = msg2.Usage.CacheReadInputTokens ?? 0;

        steps.Add(new("3. Llamada 1 (Cache Write)", "ok", $"Req={req1} | CacheCreation={c1Create}, CacheRead={c1Read}, Input={msg1.Usage.InputTokens}"));
        steps.Add(new("4. Llamada 2 (Cache Read 0.1x)", c2Read > 0 ? "ok" : "warning",
            $"Req={req2} | CacheCreation={c2Create}, CacheRead={c2Read}, Input={msg2.Usage.InputTokens}"));

        var totalCost = AnthropicClientFactory.EstimateCostUsd(model, msg1.Usage.InputTokens, msg1.Usage.OutputTokens, c1Create, c1Read)
                      + AnthropicClientFactory.EstimateCostUsd(model, msg2.Usage.InputTokens, msg2.Usage.OutputTokens, c2Create, c2Read);

        return new ChapterRunResponse(
            ChapterNumber: Metadata.Number,
            Title: Metadata.Title,
            ExecutedLive: true,
            Output: $"""
                     Llamada 1 -> CacheWrite={c1Create} tokens, CacheRead={c1Read} tokens
                     Respuesta 1: {MessageExtractors.ExtractAllText(msg1)}

                     Llamada 2 -> CacheWrite={c2Create} tokens, CacheRead={c2Read} tokens (facturado al 0.1x)
                     Respuesta 2: {MessageExtractors.ExtractAllText(msg2)}
                     """,
            Steps: steps,
            Metrics: new UsageMetrics(
                model,
                msg1.Usage.InputTokens + msg2.Usage.InputTokens,
                msg1.Usage.OutputTokens + msg2.Usage.OutputTokens,
                c1Create + c2Create,
                c1Read + c2Read,
                MessageExtractors.ExtractStopReason(msg2),
                $"{req1} -> {req2}",
                sw.ElapsedMilliseconds,
                totalCost),
            Data: new { projection, call1 = new { c1Create, c1Read }, call2 = new { c2Create, c2Read } }
        );
    }

    public static CostProjectionReport ProjectMonthlyCost(
        string model,
        long requestsPerMonth,
        long inputTokensPerRequest,
        long outputTokensPerRequest,
        double cacheReadRatio)
    {
        var (inRate, outRate) = AnthropicClientFactory.GetPerMillionRates(model);
        var noCache = requestsPerMonth * ((inputTokensPerRequest / 1_000_000m) * inRate + (outputTokensPerRequest / 1_000_000m) * outRate);

        var cachedIn = (long)(inputTokensPerRequest * cacheReadRatio);
        var uncachedIn = inputTokensPerRequest - cachedIn;
        var writeFraction = 0.05m; // ~5% de peticiones escriben la entrada en caché (TTL 5m)
        var withCache = requestsPerMonth * (
            (uncachedIn / 1_000_000m) * inRate +
            (cachedIn / 1_000_000m) * (inRate * (0.10m * (1 - writeFraction) + 1.25m * writeFraction)) +
            (outputTokensPerRequest / 1_000_000m) * outRate);

        var savings = noCache > 0 ? Math.Round((1 - (withCache / noCache)) * 100m, 1) : 0m;
        return new CostProjectionReport(requestsPerMonth, inputTokensPerRequest, outputTokensPerRequest, cacheReadRatio,
            Math.Round(noCache, 2), Math.Round(withCache, 2), savings);
    }

    private static string BuildLargeStableManual()
    {
        // > 1,500 tokens estables (~6,000 caracteres) para superar el umbral mínimo de cacheo en cualquier modelo Claude
        var section = string.Join("\n", Enumerable.Range(1, 55).Select(i =>
            $"Artículo {i:D2}: En arquitecturas empresariales con Claude, los prefijos estáticos compuestos por definiciones de herramientas, políticas de seguridad, " +
            "contratos de esquema JSON y manuales de referencia deben ordenarse de menor a mayor frecuencia de cambio para preservar el caché de prefijos en múltiples turnos."));
        return "MANUAL DE REFERENCIA ESTABLE PARA CACHÉ DE PREFIJOS:\n" + section;
    }
}
