using System.Text.Json;
using Anthropic.Models.Messages;
using ClaudeCert.Core.Abstractions;
using ClaudeCert.Core.Configuration;
using ClaudeCert.Core.Helpers;
using ClaudeCert.Core.Models;

namespace ClaudeCert.Chapters.Chapter18;

public sealed record PromptRegistryEntry(
    string PromptId,
    string ActiveVersion,
    string PinnedModelId,
    string RollbackModelId,
    IReadOnlyList<string> Consumers,
    IReadOnlyDictionary<string, string> EnvironmentOverrides
);

/// <summary>
/// Capítulo 18: Configuration, Versions, and SDLC Integration
/// Demuestra:
/// 1) Registro explícito de versiones de prompts, modelos canónicos pineados y modelo previo de rollback.
/// 2) Evaluación de impacto multi-consumidor antes de desplegar un cambio compartido de prompt.
/// 3) Jerarquía de alcance de configuración (CLAUDE.md vs CLAUDE.local.md, settings.json vs settings.local.json, .mcp.json vs ~/.claude.json, managed-settings.json).
/// 4) Restaurar observabilidad/medición ANTES de migrar modelo o versión de plugin ({plugin-name}--v{version}).
/// </summary>
public sealed class Chapter18Example : IChapterExample
{
    private readonly AnthropicClientFactory _clientFactory;

    public Chapter18Example(AnthropicClientFactory clientFactory)
    {
        _clientFactory = clientFactory;
    }

    public ChapterMetadata Metadata { get; } = new(
        Number: 18,
        FolderName: "Chapter18_ConfigurationAndVersioning",
        Title: "Configuration, Versions, and SDLC Integration",
        SpanishTitle: "Registro de Prompts, Modelos Pineados y Configuración por Entorno",
        DomainNumber: 2,
        DomainName: "Applications and Integration",
        DomainWeightPercent: 20,
        ExamSkills: ["2.3 Configuration and SDLC Integration"],
        Summary: "Evita la ventana sin atribución ('nadie sabe si cambió el prompt o el modelo'): pinea IDs canónicos de modelo manteniendo el ID anterior para rollback, versiona prompts con nombre e inventario de consumidores, separa archivos compartidos (CLAUDE.md, settings.json, .mcp.json) de archivos locales y aplica overrides por entorno declarativos.",
        KeyTakeaways: [
            "Pinea siempre un ID canónico explícito de modelo (desde 4.6 los IDs sin fecha son snapshots fijos) y conserva el ID anterior listo para rollback inmediato.",
            "Antes de cambiar un prompt compartido, revisa todos sus consumidores registrados y ejecuta la suite de evaluación multi-consumidor.",
            "Alcance de archivos: compartidos en Git (CLAUDE.md, .claude/settings.json, .mcp.json) vs locales no versionados (CLAUDE.local.md, settings.local.json, ~/.claude.json) vs impuestos por organización (managed-settings.json).",
            "Los plugins en plugin.json fijan rangos semver y etiquetas {plugin-name}--v{version} para evitar actualizaciones silenciosas.",
            "Nunca actualices de modelo a ciegas ('restore measurability before upgrading'): confirma primero que tus métricas y evals funcionan."
        ],
        ExamTraps: [
            new(
                "Un equipo usa un alias móvil sin versión y cambia el system prompt directamente en la consola web de producción.",
                "Versionar el prompt en Git junto con un ID canónico pineado y una entrada de rollback explícita para eliminar la ventana no atribuible.",
                "Editar prompts en vivo o depender de alias mutables sin registro de versión ni consumidores."
            ),
            new(
                "Un desarrollador pone sus credenciales personales de MCP o preferencias locales en .mcp.json o settings.json compartido.",
                "Usar settings.local.json / CLAUDE.local.md / ~/.claude.json para ajustes individuales y .mcp.json/.claude/settings.json solo para configuración de equipo.",
                "Mezclar configuración personal en los archivos versionados en Git."
            )
        ],
        DefaultPrompt: "Evalúa si es seguro promocionar el prompt 'support-triage' a la versión v2.1 dado el registro de consumidores y configuración por entorno.",
        SuggestedOptions: new Dictionary<string, string>
        {
            ["targetEnv"] = "staging",
            ["measurabilityRestored"] = "true"
        }
    );

    public async Task<ChapterRunResponse> RunAsync(ChapterRunRequest request, CancellationToken ct = default)
    {
        var prompt = string.IsNullOrWhiteSpace(request.Prompt) ? Metadata.DefaultPrompt : request.Prompt.Trim();
        var targetEnv = request.Options?.GetValueOrDefault("targetEnv") ?? "staging";
        var measurabilityOk = !string.Equals(request.Options?.GetValueOrDefault("measurabilityRestored"), "false", StringComparison.OrdinalIgnoreCase);

        var registry = LoadPromptRegistry();
        var primary = registry[0];

        var canUpgrade = measurabilityOk && primary.EnvironmentOverrides.ContainsKey(targetEnv);
        var steps = new List<ExecutionStep>
        {
            new("1. Leer registro de prompts y rollback", "ok",
                $"Prompt={primary.PromptId}@{primary.ActiveVersion} | Modelo={primary.PinnedModelId} | Rollback={primary.RollbackModelId}"),
            new("2. Análisis de impacto multi-consumidor", "ok",
                $"Consumidores afectados ({primary.Consumers.Count}): {string.Join(", ", primary.Consumers)}"),
            new("3. Gate de medibilidad previa al upgrade", canUpgrade ? "ok" : "warn",
                canUpgrade
                    ? $"Medibilidad verificada para '{targetEnv}' con override '{primary.EnvironmentOverrides[targetEnv]}'."
                    : "BLOQUEADO: restaura primero la medibilidad/evals antes de migrar versión o modelo.")
        };

        if (request.DryRun || !canUpgrade)
        {
            var output = $"""
                [DRY-RUN Capítulo 18 - Configuración y SDLC]
                Registro activo: {primary.PromptId} v{primary.ActiveVersion}
                Modelo pineado: {primary.PinnedModelId} (Rollback listo: {primary.RollbackModelId})
                Consumidores que deben aprobar evals antes del rollout: {string.Join(", ", primary.Consumers)}
                Entorno destino: {targetEnv} | Gate permitido: {canUpgrade}
                Jerarquía de archivos: shared (CLAUDE.md / settings.json / .mcp.json) < local (CLAUDE.local.md / settings.local.json) < managed-settings.json.
                """;

            return new ChapterRunResponse(
                ChapterNumber: Metadata.Number,
                Title: Metadata.SpanishTitle,
                ExecutedLive: false,
                Output: output,
                Steps: steps,
                Data: new { primary, targetEnv, canUpgrade }
            );
        }

        var client = _clientFactory.CreateClient();
        var model = primary.PinnedModelId;
        var timer = AnthropicClientFactory.StartTimer();

        var parameters = new MessageCreateParams
        {
            Model = model,
            MaxTokens = 320,
            System = "Eres ingeniero de release para aplicaciones con Claude. Responde en español evaluando riesgo multi-consumidor, rollback y configuración por entorno.",
            Messages =
            [
                new UserMessageParam(
                    $"{prompt}\n\nRegistro cargado: Prompt={primary.PromptId}@{primary.ActiveVersion}, Modelo={primary.PinnedModelId}, " +
                    $"Rollback={primary.RollbackModelId}, Consumidores=[{string.Join(", ", primary.Consumers)}], Entorno={targetEnv}.")
            ]
        };

        var (msg, requestId) = await MessageExtractors.CreateWithRequestIdAsync(client, parameters, ct);
        timer.Stop();

        var metrics = MessageExtractors.BuildMetrics(msg, requestId, timer.ElapsedMilliseconds);
        steps.Add(new("4. Evaluación ejecutada con modelo pineado", "ok", $"Modelo={model}, {metrics.OutputTokens} tokens."));

        return new ChapterRunResponse(
            ChapterNumber: Metadata.Number,
            Title: Metadata.SpanishTitle,
            ExecutedLive: true,
            Output: MessageExtractors.ExtractAllText(msg),
            Steps: steps,
            Metrics: metrics,
            Data: new { primary, targetEnv, canUpgrade }
        );
    }

    public static IReadOnlyList<PromptRegistryEntry> LoadPromptRegistry()
    {
        var filePath = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "chapters", "Chapter18_ConfigurationAndVersioning", "prompt-registry.json");
        if (!File.Exists(filePath))
        {
            return
            [
                new PromptRegistryEntry(
                    PromptId: "support-triage",
                    ActiveVersion: "2.0.0",
                    PinnedModelId: "claude-haiku-4-5-20251001",
                    RollbackModelId: "claude-sonnet-4-6",
                    Consumers: ["web-portal", "email-worker", "batch-nightly"],
                    EnvironmentOverrides: new Dictionary<string, string>
                    {
                        ["dev"] = "effort=low,dryRunPreferred=true",
                        ["staging"] = "effort=medium,evalGateRequired=true",
                        ["prod"] = "effort=medium,pinStrict=true"
                    })
            ];
        }

        var json = File.ReadAllText(filePath);
        return JsonSerializer.Deserialize<List<PromptRegistryEntry>>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        }) ?? [];
    }
}
