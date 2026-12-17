using System.Collections.Concurrent;

namespace ClaudeCert.Core.Configuration;

/// <summary>
/// Loads local .env configuration files safely into process environment variables
/// without ever overriding explicit OS/process environment variables by default.
/// </summary>
public static class DotEnvLoader
{
    private static readonly ConcurrentDictionary<string, byte> LoadedKeys = new(StringComparer.OrdinalIgnoreCase);

    public static bool WasLoadedFromDotEnv(string key)
        => !string.IsNullOrWhiteSpace(key) && LoadedKeys.ContainsKey(key);

    public static void ResetTrackingForTests(string key)
        => LoadedKeys.TryRemove(key, out _);

    public static IReadOnlyDictionary<string, string> Parse(string content)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(content))
        {
            return result;
        }

        foreach (var rawLine in content.Split('\n'))
        {
            var line = rawLine.Trim();
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
            {
                continue;
            }

            if (line.StartsWith("export ", StringComparison.Ordinal) ||
                line.StartsWith("export\t", StringComparison.Ordinal))
            {
                line = line["export".Length..].TrimStart();
            }

            var eqIdx = line.IndexOf('=');
            if (eqIdx <= 0)
            {
                continue;
            }

            var key = line[..eqIdx].Trim();
            if (string.IsNullOrWhiteSpace(key))
            {
                continue;
            }

            var rawValue = line[(eqIdx + 1)..].Trim();
            string value;

            if (rawValue.Length >= 2 &&
                ((rawValue.StartsWith('"') && rawValue.EndsWith('"')) ||
                 (rawValue.StartsWith('\'') && rawValue.EndsWith('\''))))
            {
                value = rawValue[1..^1];
            }
            else
            {
                var commentIdx = rawValue.IndexOf(" #", StringComparison.Ordinal);
                var tabCommentIdx = rawValue.IndexOf("\t#", StringComparison.Ordinal);
                var cutIdx = (commentIdx, tabCommentIdx) switch
                {
                    ( >= 0, >= 0) => Math.Min(commentIdx, tabCommentIdx),
                    ( >= 0, < 0) => commentIdx,
                    ( < 0, >= 0) => tabCommentIdx,
                    _ => -1
                };
                value = cutIdx >= 0 ? rawValue[..cutIdx].TrimEnd() : rawValue;
            }

            result[key] = value;
        }

        return result;
    }

    public static int LoadFile(string filePath, bool overwriteExisting = false)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            return 0;
        }

        var entries = Parse(File.ReadAllText(filePath));
        var applied = 0;

        foreach (var (key, value) in entries)
        {
            var existing = Environment.GetEnvironmentVariable(key);
            if (overwriteExisting || string.IsNullOrWhiteSpace(existing))
            {
                Environment.SetEnvironmentVariable(key, value);
                LoadedKeys[key] = 0;
                applied++;
            }
        }

        return applied;
    }

    public static string? LoadFromHierarchy(params string[]? startingDirectories)
    {
        var seeds = startingDirectories is { Length: > 0 }
            ? startingDirectories
            : [Directory.GetCurrentDirectory(), AppContext.BaseDirectory];

        foreach (var seed in seeds)
        {
            if (string.IsNullOrWhiteSpace(seed)) continue;

            var dir = new DirectoryInfo(seed);
            while (dir is not null)
            {
                var candidate = Path.Combine(dir.FullName, ".env");
                if (File.Exists(candidate))
                {
                    LoadFile(candidate);
                    return candidate;
                }
                dir = dir.Parent;
            }
        }

        return null;
    }
}
