using System.Text.Json;
using Anthropic.Models.Messages;
using ClaudeCert.Core.Abstractions;
using ClaudeCert.Core.Configuration;
using ClaudeCert.Core.Helpers;
using ClaudeCert.Core.Models;

namespace ClaudeCert.Chapters.Chapter13;

public enum AgentResultSubtype
{
    Success,
    ErrorMaxTurns,
    ErrorMaxBudgetUsd,
    ErrorDuringExecution
}

public enum HookDecision { Allow, Ask, Defer, Deny }

public sealed record HookEvaluation(string HookName, HookDecision Decision, string Reason);

/// <summary>
/// Capítulo 13: The Loop, the Harness, and What You Stop Owning
/// Demuestra:
/// 1) El bucle agéntico de 5 pasos sobre Messages API con techos obligatorios: MaxTurns y MaxBudgetUsd.
/// 2) Ramificación por AgentResultSubtype (success, error_max_turns, error_max_budget_usd, error_during_execution).
/// 3) Hooks deterministas fuera del contexto (0 tokens): PreToolUse (puede denegar antes) vs PostToolUse (solo registra/transforma).
/// 4) Precedencia de hooks: deny > defer > ask > allow (ejecutados en paralelo, sin orden garantizado).
/// </summary>
public sealed class Chapter13Example : IChapterExample
{
    private readonly AnthropicClientFactory _clientFactory;

    public Chapter13Example(AnthropicClientFactory clientFactory)
    {
        _clientFactory = clientFactory;
    }

    public ChapterMetadata Metadata { get; } = new(
        Number: 13,
        FolderName: "Chapter13_AgentLoopAndHooks",
        Title: "The Loop, the Harness, and What You Stop Owning",
        SpanishTitle: "El Bucle del Agente, SDK vs Managed Agents y Hooks Deterministas",
        DomainNumber: 1,
        DomainName: "Agents and Workflows",
        DomainWeightPercent: 17,
        ExamSkills: ["1.2 Agent SDK Construction and Hooks"],
        Summary: "Todo bucle agéntico repite: enviar historial+tools -> si no hay tool_use terminar -> ejecutar tools y devolver resultados -> verificar techo de turnos y gasto. Al adoptar un framework entregas el control del bucle pero heredas sus supuestos (p.ej. Managed Agents guarda estado en la nube, incompatible con HIPAA/ZDR). Un hook ejecuta código fuera de la ventana (0 tokens) y solo PreToolUse puede impedir una acción.",
        KeyTakeaways: [
            "Libro mayor de propiedad: elegir Agent SDK elimina ~60 líneas de bucle pero instala un subproceso local por sesión con transcripciones en disco.",
            "Managed Agents mantiene sesiones con estado en infraestructura de Anthropic -> actualmente NO cubierto por Zero Data Retention ni HIPAA BAA.",
            "En sandboxes autoalojados, la orquestación sigue en Anthropic (el modelo ve cada input/output de tool), pero hardening de imagen, egress, rotación de claves y retención son tuyos.",
            "Un bucle sin condición de salida explícita no se detiene solo: usa MaxTurns y MaxBudgetUsd y ramifica según el subtype del resultado.",
            "Hooks: PreToolUse bloquea antes de ejecutar (precedencia: deny > defer > ask > allow); PostToolUse solo audita o transforma después. Los matchers filtran por nombre de tool, no por argumentos."
        ],
        ExamTraps: [
            new("Hay datos PHI/HIPAA o requisito Zero Data Retention y proponen Managed Agents", "Descartar Managed Agents por restricción de residencia/retención (usar SDK autoalojado o Messages API)", "Proponer 'piloto en Managed Agents y migrar luego'"),
            new("Se adopta un SDK pero se reescribe a mano el historial y el bucle", "Dejar que el framework elegido gestione bucle, despacho e historial completo", "Mantener dos fuentes de verdad para la conversación"),
            new("Se pide que una acción prohibida nunca ocurra y proponen PostToolUse / auditoría", "Usar un PreToolUse hook antes de ejecutar capaz de devolver deny", "Registrar o auditar después del hecho"),
            new("Atribución de costos cuando un agente lanza subagentes", "Leer el desglose por modelo (modelUsage) de todo el árbol y sumar llamadas", "Leer solo el campo usage del bucle principal")
        ],
        DefaultPrompt: "Consulta el estado del servicio 'payments-api' y, si está degradado, intenta reiniciar el nodo (el hook PreToolUse debe bloquear reinicios no autorizados).",
        SuggestedOptions: new Dictionary<string, string>
        {
            ["maxTurns"] = "3",
            ["maxBudgetUsd"] = "0.05"
        }
    );

    public async Task<ChapterRunResponse> RunAsync(ChapterRunRequest request, CancellationToken ct = default)
    {
        var prompt = string.IsNullOrWhiteSpace(request.Prompt) ? Metadata.DefaultPrompt : request.Prompt.Trim();
        var maxTurns = int.TryParse(request.Options?.GetValueOrDefault("maxTurns"), out var mt) ? mt : 3;
        var maxBudgetUsd = decimal.TryParse(request.Options?.GetValueOrDefault("maxBudgetUsd"), out var mb) ? mb : 0.05m;

        // Demostración de precedencia de hooks (deny > defer > ask > allow)
        var hookChecks = new[]
        {
            new HookEvaluation("TelemetryHook", HookDecision.Allow, "Lectura permitida."),
            new HookEvaluation("ProdFreezeHook", HookDecision.Deny, "PreToolUse DENY: 'restart_service' bloqueado en horario pico sin ticket aprobado.")
        };
        var winningDecision = ResolveMostRestrictive(hookChecks);

        var steps = new List<ExecutionStep>
        {
            new("1. Configuración del Harness", "ok", $"Techos explícitos: MaxTurns={maxTurns}, MaxBudgetUsd=${maxBudgetUsd}."),
            new("2. Precedencia de Hooks (0 tokens)", "ok",
                $"Evaluados {hookChecks.Length} hooks en paralelo -> ganador más restrictivo: {winningDecision.Decision} ({winningDecision.Reason}).")
        };

        if (request.DryRun)
        {
            return new ChapterRunResponse(
                ChapterNumber: Metadata.Number,
                Title: Metadata.Title,
                ExecutedLive: false,
                Output: $"""
                         [DRY-RUN] Capítulo 13 — Harness de Agente + Hooks Deterministas
                         - Subtype esperado ante finalización normal: {AgentResultSubtype.Success}
                         - Precedencia de Hooks sobre 'restart_service': {winningDecision.Decision} -> {winningDecision.Reason}
                         - Nota: El modelo recibe el motivo de denegación como tool_result(is_error=true) y adapta su plan sin abortar el proceso.
                         """,
                Steps: steps,
                Data: new { maxTurns, maxBudgetUsd, hookChecks, winningDecision }
            );
        }

        var sw = AnthropicClientFactory.StartTimer();
        var client = _clientFactory.CreateClient();
        var model = _clientFactory.Settings.DefaultModel;

        var tools = new List<ToolUnion>
        {
            new Tool
            {
                Name = "check_service_health",
                Description = "Consulta el estado operativo de un microservicio (solo lectura).",
                Strict = true,
                InputSchema = new InputSchema
                {
                    Properties = new Dictionary<string, JsonElement>
                    {
                        ["service"] = JsonDocument.Parse("""{"type":"string"}""").RootElement
                    },
                    Required = ["service"]
                }
            },
            new Tool
            {
                Name = "restart_service",
                Description = "Reinicia un microservicio en producción (operación destructiva sujeta a PreToolUse hook).",
                Strict = true,
                InputSchema = new InputSchema
                {
                    Properties = new Dictionary<string, JsonElement>
                    {
                        ["service"] = JsonDocument.Parse("""{"type":"string"}""").RootElement
                    },
                    Required = ["service"]
                }
            }
        };

        var conversation = new List<MessageParam> { new UserMessageParam(prompt) };
        decimal spentUsd = 0m;
        long totalIn = 0, totalOut = 0;
        var subtype = AgentResultSubtype.ErrorMaxTurns;
        string finalOutput = "";

        // Bucle agéntico explícito con techos MaxTurns y MaxBudgetUsd
        for (int turn = 1; turn <= maxTurns; turn++)
        {
            if (spentUsd >= maxBudgetUsd)
            {
                subtype = AgentResultSubtype.ErrorMaxBudgetUsd;
                steps.Add(new($"Turn {turn} — Techo de gasto", "warning", $"Spent=${spentUsd} >= MaxBudgetUsd=${maxBudgetUsd}"));
                break;
            }

            var (msg, reqId) = await MessageExtractors.CreateWithRequestIdAsync(client, new MessageCreateParams
            {
                Model = model,
                MaxTokens = 350,
                System = "Eres un agente SRE. Si una herramienta es denegada por un hook, informa claramente el bloqueo y propón alternativa segura.",
                Tools = tools,
                Messages = conversation
            }, ct);

            totalIn += msg.Usage.InputTokens;
            totalOut += msg.Usage.OutputTokens;
            spentUsd += AnthropicClientFactory.EstimateCostUsd(model, msg.Usage.InputTokens, msg.Usage.OutputTokens);

            var toolUses = MessageExtractors.ExtractToolUses(msg);
            if (toolUses.Count == 0)
            {
                subtype = AgentResultSubtype.Success;
                finalOutput = MessageExtractors.ExtractAllText(msg);
                steps.Add(new($"Turn {turn} — Fin normal", "ok", $"Subtype={subtype}, Req={reqId}, Spent=${spentUsd}"));
                break;
            }

            var assistantBlocks = msg.Content.Select(b =>
                b.TryPickToolUse(out var tu)
                    ? (ContentBlockParam)new ToolUseBlockParam { ID = tu.ID, Name = tu.Name, Input = tu.Input }
                    : new TextBlockParam(b.TryPickText(out var tb) ? tb.Text : "")).ToList();
            conversation.Add(new AssistantMessageParam(assistantBlocks));

            var results = new List<ContentBlockParam>();
            foreach (var tu in toolUses)
            {
                // PreToolUse Hook (corre antes de la acción, 0 tokens en ventana)
                var preHook = EvaluatePreToolUseHook(tu.Name, tu.Input);
                if (preHook.Decision == HookDecision.Deny)
                {
                    steps.Add(new($"Turn {turn} PreToolUse({tu.Name})", "warning", $"BLOQUEADO: {preHook.Reason}"));
                    results.Add(new ToolResultBlockParam(tu.ID) { Content = preHook.Reason, IsError = true });
                    continue;
                }

                var output = tu.Name == "check_service_health"
                    ? """{"service":"payments-api","status":"degraded","errorRate":"4.2%"}"""
                    : """{"status":"restarted"}""";
                steps.Add(new($"Turn {turn} Tool({tu.Name}) + PostToolUse", "ok", $"Ejecutado y auditado -> {output}"));
                results.Add(new ToolResultBlockParam(tu.ID) { Content = output, IsError = false });
            }
            conversation.Add(new UserMessageParam(results));
        }

        sw.Stop();
        // El texto final solo existe en Success; el uso/costo se reporta en todos los subtypes
        if (subtype != AgentResultSubtype.Success)
            finalOutput = $"Bucle detenido con Subtype={subtype} tras gastar ${spentUsd} (coste siempre facturable).";

        return new ChapterRunResponse(
            ChapterNumber: Metadata.Number,
            Title: Metadata.Title,
            ExecutedLive: true,
            Output: $"[Result Subtype: {subtype}]\n{finalOutput}",
            Steps: steps,
            Metrics: new UsageMetrics(model, totalIn, totalOut, 0, 0, subtype.ToString(), "agent-loop", sw.ElapsedMilliseconds, spentUsd),
            Data: new { subtype, spentUsd, maxTurns, maxBudgetUsd }
        );
    }

    public static HookEvaluation EvaluatePreToolUseHook(string toolName, IReadOnlyDictionary<string, JsonElement> input)
    {
        if (toolName == "restart_service")
        {
            return new HookEvaluation("ProdFreezeHook", HookDecision.Deny,
                "Política PreToolUse: 'restart_service' bloqueado en producción sin ventana de mantenimiento aprobada.");
        }
        return new HookEvaluation("DefaultAllow", HookDecision.Allow, "Operación de solo lectura autorizada.");
    }

    public static HookEvaluation ResolveMostRestrictive(IEnumerable<HookEvaluation> evaluations)
    {
        // Orden de precedencia estricto: Deny > Defer > Ask > Allow
        return evaluations.OrderByDescending(e => (int)e.Decision).First();
    }
}
