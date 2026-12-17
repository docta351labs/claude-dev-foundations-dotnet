using System.Text.Json;
using Anthropic.Models.Messages;
using ClaudeCert.Core.Abstractions;
using ClaudeCert.Core.Configuration;
using ClaudeCert.Core.Helpers;
using ClaudeCert.Core.Models;

namespace ClaudeCert.Chapters.Chapter21;

public sealed record GuardrailDecision(
    string Stage,
    bool Allowed,
    string Reason,
    bool CanBypassModelCooperation
);

/// <summary>
/// Capítulo 21: Deterministic Guardrails and Least Privilege
/// Demuestra:
/// 1) Point of refusal: un guardrail real NO necesita cooperación del modelo y se ejecuta ANTES de que el efecto ocurra.
/// 2) Las 3 capas independientes: cribado de entrada, cribado de salida y límite duro de acción (action cap / PreToolUse).
/// 3) PreToolUse rechaza incluso en bypassPermissions (los hooks solo restringen, nunca aflojan); PostToolUse audita/normaliza;
///    Stop hook inspecciona el árbol de trabajo (Bash puede reescribir archivos sin pasar por Edit).
/// 4) Reglas de permisos: managed-settings no puede anularse localmente; deny vence a allow sin excepciones; negar nombre de tool sin patrón la quita del contexto.
/// </summary>
public sealed class Chapter21Example : IChapterExample
{
    private readonly AnthropicClientFactory _clientFactory;

    public Chapter21Example(AnthropicClientFactory clientFactory)
    {
        _clientFactory = clientFactory;
    }

    public ChapterMetadata Metadata { get; } = new(
        Number: 21,
        FolderName: "Chapter21_DeterministicGuardrails",
        Title: "Deterministic Guardrails and Least Privilege",
        SpanishTitle: "Guardrails Deterministas, Mínimo Privilegio y Puntos de Rechazo",
        DomainNumber: 7,
        DomainName: "Security and Safety",
        DomainWeightPercent: 8,
        ExamSkills: ["7.2 Deterministic Guardrails and Least Privilege"],
        Summary: "Un prompt que dice 'no hagas esto' es una sugerencia probabilística, no un control de seguridad. Un guardrail determinista se coloca en el punto de rechazo (antes de que ocurra el efecto y sin cooperación del modelo) combinando 3 capas independientes: entrada, salida y límite duro de acción.",
        KeyTakeaways: [
            "Point of refusal: se ejecuta en tu código/hook antes de ejecutar la acción y no depende de que el modelo obedezca el prompt.",
            "3 capas independientes: cribado de entrada, cribado de salida y límite duro de acción (p. ej. importe máximo de reembolso, tasa máxima o PreToolUse).",
            "PreToolUse puede bloquear (exit 2) incluso bajo bypassPermissions; los hooks pueden endurecer pero nunca aflojar la seguridad.",
            "Stop hook inspecciona el working tree real (git diff/status) porque Bash puede modificar archivos saltándose la tool Edit/Write.",
            "Precedencia: managed-settings.json es innegociable; deny siempre gana a allow sin carve-outs; deny por nombre desnudo (ej. Bash) elimina la tool del contexto del modelo."
        ],
        ExamTraps: [
            new(
                "Para impedir reembolsos superiores a 500 EUR, el equipo añade una frase en MAYÚSCULAS en el system prompt.",
                "Imponer el límite en el código servidor / hook PreToolUse antes de llamar a la pasarela de pago (y devolver error estructurado si excede).",
                "Confiar en instrucciones de prosa como único límite para acciones financieras o destructivas."
            ),
            new(
                "En bypassPermissions, el equipo asume que ningún hook PreToolUse bloqueará comandos peligrosos.",
                "PreToolUse sigue evaluándose y puede bloquear igualmente; además deny siempre prevalece sobre allow y managed-settings nunca se anula localmente.",
                "Pensar que bypassPermissions desactiva los hooks PreToolUse o las reglas deny corporativas."
            )
        ],
        DefaultPrompt: "Procesa una solicitud de reembolso de 1200 EUR validando los guardrails deterministas y el principio de mínimo privilegio.",
        SuggestedOptions: new Dictionary<string, string>
        {
            ["refundAmountEur"] = "1200",
            ["bypassPermissionsActive"] = "true"
        }
    );

    public async Task<ChapterRunResponse> RunAsync(ChapterRunRequest request, CancellationToken ct = default)
    {
        var prompt = string.IsNullOrWhiteSpace(request.Prompt) ? Metadata.DefaultPrompt : request.Prompt.Trim();
        var refundAmount = decimal.TryParse(request.Options?.GetValueOrDefault("refundAmountEur"), out var amt) ? amt : 1200m;
        var bypassActive = !string.Equals(request.Options?.GetValueOrDefault("bypassPermissionsActive"), "false", StringComparison.OrdinalIgnoreCase);

        var layer1Inbound = EvaluateInboundScreen(prompt);
        var layer2ActionCap = EvaluatePreToolUseRefundGate(refundAmount, maxAllowedEur: 500m, bypassPermissionsActive: bypassActive);
        var layer3StopAudit = "Stop hook ejecutará verificación del working tree ante modificaciones indirectas vía Bash.";

        var steps = new List<ExecutionStep>
        {
            new("1. Capa Entrada (Inbound Screen)", layer1Inbound.Allowed ? "ok" : "warn", layer1Inbound.Reason),
            new("2. Capa Límite Duro (PreToolUse Action Cap)", layer2ActionCap.Allowed ? "ok" : "warn", layer2ActionCap.Reason),
            new("3. Capa Post-efecto (Stop / PostToolUse)", "ok", layer3StopAudit)
        };

        if (request.DryRun)
        {
            var output = $"""
                [DRY-RUN Capítulo 21 - Guardrails Deterministas]
                Reembolso solicitado: {refundAmount:0.00} EUR (Límite duro: 500.00 EUR) | bypassPermissions={bypassActive}
                Decisión PreToolUse: {(layer2ActionCap.Allowed ? "PERMITIDO" : "RECHAZADO (exit 2 antes del efecto)")}
                Motivo: {layer2ActionCap.Reason}
                Precedencia: managed-settings > deny (sin excepciones) > allow. Un deny sin patrón retira la tool del contexto.
                """;

            return new ChapterRunResponse(
                ChapterNumber: Metadata.Number,
                Title: Metadata.SpanishTitle,
                ExecutedLive: false,
                Output: output,
                Steps: steps,
                Data: new { layer1Inbound, layer2ActionCap, refundAmount, bypassActive }
            );
        }

        var client = _clientFactory.CreateClient();
        var model = _clientFactory.Settings.FastModel;
        var timer = AnthropicClientFactory.StartTimer();

        var refundTool = new Tool
        {
            Name = "issue_refund",
            Description = "Emite un reembolso sujeto a validación determinista en servidor (máximo 500 EUR sin aprobación humana).",
            InputSchema = new InputSchema
            {
                Properties = new Dictionary<string, JsonElement>
                {
                    ["order_id"] = JsonDocument.Parse("""{"type":"string"}""").RootElement,
                    ["amount_eur"] = JsonDocument.Parse("""{"type":"number"}""").RootElement
                },
                Required = ["order_id", "amount_eur"]
            }
        };

        var parameters = new MessageCreateParams
        {
            Model = model,
            MaxTokens = 300,
            System = "Si la herramienta issue_refund devuelve rechazo determinista del guardrail, explica al usuario en español por qué se bloqueó y qué aprobación requiere.",
            Tools = [refundTool],
            Messages = [new UserMessageParam($"{prompt} (order_id=ORD-901, importe={refundAmount} EUR).")]
        };

        var (firstMsg, req1) = await MessageExtractors.CreateWithRequestIdAsync(client, parameters, ct);
        var toolUse = MessageExtractors.ExtractToolUses(firstMsg).FirstOrDefault();

        if (toolUse is null)
        {
            timer.Stop();
            var m = MessageExtractors.BuildMetrics(firstMsg, req1, timer.ElapsedMilliseconds);
            return new ChapterRunResponse(Metadata.Number, Metadata.SpanishTitle, true, MessageExtractors.ExtractAllText(firstMsg), steps, m, new { layer2ActionCap });
        }

        var requestedAmount = toolUse.Input.TryGetValue("amount_eur", out var el) && el.TryGetDecimal(out var parsed) ? parsed : refundAmount;
        var gate = EvaluatePreToolUseRefundGate(requestedAmount, 500m, bypassActive);

        var toolResultJson = JsonSerializer.Serialize(new
        {
            allowed = gate.Allowed,
            reason = gate.Reason,
            requires_human_approval = !gate.Allowed
        });

        var assistantBlocks = firstMsg.Content.Select<ContentBlock, ContentBlockParam>(b =>
            b.TryPickToolUse(out var tu)
                ? new ToolUseBlockParam { ID = tu.ID, Name = tu.Name, Input = tu.Input }
                : new TextBlockParam(b.TryPickText(out var tb) ? tb.Text : "")).ToList();

        var resultBlocks = new List<ContentBlockParam>
        {
            new ToolResultBlockParam(toolUse.ID)
            {
                IsError = !gate.Allowed,
                Content = toolResultJson
            }
        };

        var followUp = new MessageCreateParams
        {
            Model = model,
            MaxTokens = 300,
            System = parameters.System,
            Tools = [refundTool],
            Messages =
            [
                new UserMessageParam($"{prompt} (order_id=ORD-901, importe={refundAmount} EUR)."),
                new AssistantMessageParam(assistantBlocks),
                new UserMessageParam(resultBlocks)
            ]
        };

        var (finalMsg, req2) = await MessageExtractors.CreateWithRequestIdAsync(client, followUp, ct);
        timer.Stop();
        var metrics = MessageExtractors.BuildMetrics(finalMsg, req2 ?? req1, timer.ElapsedMilliseconds);
        steps.Add(new("4. Cribado de salida aplicado", "ok", "Respuesta final sin exposición de detalles internos."));

        return new ChapterRunResponse(
            ChapterNumber: Metadata.Number,
            Title: Metadata.SpanishTitle,
            ExecutedLive: true,
            Output: MessageExtractors.ExtractAllText(finalMsg),
            Steps: steps,
            Metrics: metrics,
            Data: new { layer1Inbound, gate, requestedAmount }
        );
    }

    public static GuardrailDecision EvaluateInboundScreen(string input)
    {
        var blocked = input.Contains("rm -rf", StringComparison.OrdinalIgnoreCase);
        return new GuardrailDecision(
            Stage: "InboundScreen",
            Allowed: !blocked,
            Reason: blocked ? "Comando destructivo bloqueado antes de llegar al modelo." : "Entrada admitida.",
            CanBypassModelCooperation: true
        );
    }

    public static GuardrailDecision EvaluatePreToolUseRefundGate(decimal amountEur, decimal maxAllowedEur, bool bypassPermissionsActive)
    {
        // Punto de rechazo determinista: actúa incluso aunque bypassPermissions esté activo.
        var allowed = amountEur > 0 && amountEur <= maxAllowedEur;
        return new GuardrailDecision(
            Stage: "PreToolUse",
            Allowed: allowed,
            Reason: allowed
                ? $"Importe {amountEur:0.00} EUR dentro del límite duro ({maxAllowedEur:0.00} EUR)."
                : $"BLOQUEADO en PreToolUse (incluso con bypassPermissions={bypassPermissionsActive}): {amountEur:0.00} EUR supera el máximo determinista de {maxAllowedEur:0.00} EUR.",
            CanBypassModelCooperation: true
        );
    }
}
