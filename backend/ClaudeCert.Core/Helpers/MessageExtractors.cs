using System.Text;
using System.Text.Json;
using Anthropic;
using Anthropic.Models.Messages;
using ClaudeCert.Core.Configuration;
using ClaudeCert.Core.Models;

namespace ClaudeCert.Core.Helpers;

public static class MessageExtractors
{
    /// <summary>
    /// Executes client.Messages.Create via WithRawResponse so both the typed Message
    /// and the HTTP request-id header are captured (per Chapter 2 best practices).
    /// </summary>
    public static async Task<(Message Message, string? RequestId)> CreateWithRequestIdAsync(
        IAnthropicClient client,
        MessageCreateParams parameters,
        CancellationToken ct = default)
    {
        using var raw = await client.WithRawResponse.Messages.Create(parameters, ct);
        var requestId = raw.RequestID;
        var message = await raw.Deserialize(ct);
        return (message, requestId);
    }

    public static string ExtractAllText(Message message)
    {
        var sb = new StringBuilder();
        foreach (var block in message.Content)
        {
            if (block.TryPickText(out var textBlock))
            {
                if (sb.Length > 0) sb.AppendLine();
                sb.Append(textBlock.Text);
            }
        }
        return sb.ToString();
    }

    public static IReadOnlyList<ToolUseBlock> ExtractToolUses(Message message)
    {
        var list = new List<ToolUseBlock>();
        foreach (var block in message.Content)
        {
            if (block.TryPickToolUse(out var toolUse))
            {
                list.Add(toolUse);
            }
        }
        return list;
    }

    public static string ExtractStopReason(Message message)
    {
        if (message.StopReason is null) return "unknown";
        return message.StopReason.ToString() ?? "unknown";
    }

    public static bool IsRefusal(Message message)
    {
        return message.StopReason == StopReason.Refusal ||
               string.Equals(ExtractStopReason(message), "refusal", StringComparison.OrdinalIgnoreCase);
    }

    public static UsageMetrics BuildMetrics(
        Message message,
        string? requestId,
        long latencyMs,
        bool isBatch = false)
    {
        var model = message.Model.ToString() ?? "unknown";
        var input = message.Usage.InputTokens;
        var output = message.Usage.OutputTokens;
        var cacheCreate = message.Usage.CacheCreationInputTokens ?? 0;
        var cacheRead = message.Usage.CacheReadInputTokens ?? 0;

        return new UsageMetrics(
            Model: model,
            InputTokens: input,
            OutputTokens: output,
            CacheCreationInputTokens: cacheCreate,
            CacheReadInputTokens: cacheRead,
            StopReason: ExtractStopReason(message),
            RequestId: requestId,
            LatencyMs: latencyMs,
            EstimatedCostUsd: AnthropicClientFactory.EstimateCostUsd(
                model, input, output, cacheCreate, cacheRead, isBatch)
        );
    }

    public static string JsonInputToString(IReadOnlyDictionary<string, JsonElement> input)
    {
        return JsonSerializer.Serialize(input, new JsonSerializerOptions { WriteIndented = true });
    }
}
