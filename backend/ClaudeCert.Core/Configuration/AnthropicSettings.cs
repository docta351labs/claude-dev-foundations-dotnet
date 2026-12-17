namespace ClaudeCert.Core.Configuration;

/// <summary>
/// Non-secret configuration for the Anthropic SDK.
/// Never store real API keys in appsettings.json; use .NET User Secrets or ANTHROPIC_API_KEY.
/// </summary>
public sealed class AnthropicSettings
{
    public const string SectionName = "Anthropic";

    /// <summary>
    /// Resolved at runtime from User Secrets ("Anthropic:ApiKey") or environment variable ("ANTHROPIC_API_KEY").
    /// </summary>
    public string? ApiKey { get; set; }

    /// <summary>
    /// Canonical pinned default model identifier (never use moving convenience aliases in production).
    /// </summary>
    public string DefaultModel { get; set; } = "claude-sonnet-4-6";

    /// <summary>
    /// Canonical pinned fast/lightweight model identifier for classification, routing, and screening.
    /// </summary>
    public string FastModel { get; set; } = "claude-haiku-4-5-20251001";

    /// <summary>
    /// Canonical fallback model identifier used when a primary model returns stop_reason = refusal.
    /// </summary>
    public string FallbackModel { get; set; } = "claude-sonnet-4-6";

    /// <summary>
    /// Default SDK retry count for transient failures (connection errors, 408, 409, 429, 5xx).
    /// </summary>
    public int MaxRetries { get; set; } = 2;

    /// <summary>
    /// HTTP request timeout in seconds.
    /// </summary>
    public int TimeoutSeconds { get; set; } = 60;
}
