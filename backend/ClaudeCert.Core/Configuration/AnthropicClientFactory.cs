using System.Diagnostics;
using Anthropic;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace ClaudeCert.Core.Configuration;

public sealed record ApiKeyStatus(
    bool IsConfigured,
    string Source,
    string? RedactedHint,
    string DefaultModel,
    string FastModel,
    string FallbackModel,
    int MaxRetries
);

public sealed class ApiKeyNotConfiguredException : InvalidOperationException
{
    public ApiKeyNotConfiguredException()
        : base("No se encontró ninguna clave API de Anthropic configurada. Añádela en el archivo '.env' de la raíz (ignorado por Git), con 'dotnet user-secrets set \"Anthropic:ApiKey\" \"sk-ant-...\" --project backend/ClaudeCert.Api/ClaudeCert.Api.csproj' o mediante la variable de entorno ANTHROPIC_API_KEY, o ejecuta en modo Dry-Run.")
    {
    }
}

/// <summary>
/// Centralizes secure API key resolution, client creation, redaction, and cost estimation.
/// </summary>
public sealed class AnthropicClientFactory
{
    private readonly IConfiguration _configuration;
    private readonly IOptionsMonitor<AnthropicSettings> _settingsMonitor;

    public AnthropicClientFactory(
        IConfiguration configuration,
        IOptionsMonitor<AnthropicSettings> settingsMonitor)
    {
        _configuration = configuration;
        _settingsMonitor = settingsMonitor;
    }

    public AnthropicSettings Settings => _settingsMonitor.CurrentValue;

    public (string? Key, string Source) ResolveApiKeyWithSource()
    {
        var fromConfig = _configuration["Anthropic:ApiKey"];
        if (!string.IsNullOrWhiteSpace(fromConfig) && !IsPlaceholder(fromConfig))
        {
            return (fromConfig.Trim(), "IConfiguration (User Secrets / Environment)");
        }

        var fromEnv = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
        if (!string.IsNullOrWhiteSpace(fromEnv) && !IsPlaceholder(fromEnv))
        {
            var source = DotEnvLoader.WasLoadedFromDotEnv("ANTHROPIC_API_KEY")
                ? ".env file (ANTHROPIC_API_KEY)"
                : "Environment Variable (ANTHROPIC_API_KEY)";
            return (fromEnv.Trim(), source);
        }

        return (null, "Not Configured");
    }

    public ApiKeyStatus GetSecurityStatus()
    {
        var (key, source) = ResolveApiKeyWithSource();
        var s = Settings;
        return new ApiKeyStatus(
            IsConfigured: key is not null,
            Source: source,
            RedactedHint: key is null ? null : RedactKey(key),
            DefaultModel: s.DefaultModel,
            FastModel: s.FastModel,
            FallbackModel: s.FallbackModel,
            MaxRetries: s.MaxRetries
        );
    }

    public AnthropicClient CreateClient(int? maxRetriesOverride = null, int? timeoutSecondsOverride = null)
    {
        var (key, _) = ResolveApiKeyWithSource();
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ApiKeyNotConfiguredException();
        }

        var s = Settings;
        return new AnthropicClient
        {
            ApiKey = key,
            MaxRetries = maxRetriesOverride ?? s.MaxRetries,
            Timeout = TimeSpan.FromSeconds(timeoutSecondsOverride ?? s.TimeoutSeconds)
        };
    }

    public static string RedactKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return "<empty>";
        if (key.Length <= 12) return new string('*', key.Length);
        return $"{key[..7]}...{key[^4..]}";
    }

    private static bool IsPlaceholder(string value) =>
        value.Contains("REPLACE_ME", StringComparison.OrdinalIgnoreCase) ||
        value.Contains("YOUR_API_KEY", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Estimates call cost in USD using the chapter 4 &amp; 8 rate multipliers:
    /// input = 1x, output = 5x input, 5m cache write = 1.25x, cache read = 0.1x, batch = 0.5x all tokens.
    /// </summary>
    public static decimal EstimateCostUsd(
        string model,
        long inputTokens,
        long outputTokens,
        long cacheCreationTokens = 0,
        long cacheReadTokens = 0,
        bool isBatch = false)
    {
        var (inputPerMillion, outputPerMillion) = GetPerMillionRates(model);
        var baseInputUsd = (inputTokens / 1_000_000m) * inputPerMillion;
        var outputUsd = (outputTokens / 1_000_000m) * outputPerMillion;
        var cacheWriteUsd = (cacheCreationTokens / 1_000_000m) * (inputPerMillion * 1.25m);
        var cacheReadUsd = (cacheReadTokens / 1_000_000m) * (inputPerMillion * 0.10m);

        var total = baseInputUsd + outputUsd + cacheWriteUsd + cacheReadUsd;
        if (isBatch) total *= 0.50m;
        return Math.Round(total, 6);
    }

    public static (decimal InputPerMillion, decimal OutputPerMillion) GetPerMillionRates(string model)
    {
        var normalized = model.ToLowerInvariant();
        if (normalized.Contains("haiku")) return (1.00m, 5.00m);
        if (normalized.Contains("opus")) return (5.00m, 25.00m);
        if (normalized.Contains("fable") || normalized.Contains("mythos")) return (10.00m, 50.00m);
        // Sonnet tier default ($2/$10 or $3/$15 depending on generation; aligned with Ch. 4 table)
        return (2.00m, 10.00m);
    }

    public static Stopwatch StartTimer() => Stopwatch.StartNew();
}
