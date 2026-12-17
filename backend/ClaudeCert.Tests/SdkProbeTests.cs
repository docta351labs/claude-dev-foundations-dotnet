using System.Reflection;
using System.Text;
using Anthropic;
using Xunit;
using Xunit.Abstractions;

namespace ClaudeCert.Tests;

public class SdkProbeTests(ITestOutputHelper output)
{
    [Fact]
    public void DumpKeySdkTypes()
    {
        var asm = typeof(AnthropicClient).Assembly;
        var sb = new StringBuilder();

        string[] targetNames =
        [
            "Anthropic.AnthropicClient",
            "Anthropic.Core.ClientOptions",
            "Anthropic.Models.Messages.MessageCreateParams",
            "Anthropic.Models.Messages.MessageParam",
            "Anthropic.Models.Messages.Role",
            "Anthropic.Models.Messages.Message",
            "Anthropic.Models.Messages.StopReason",
            "Anthropic.Models.Messages.Usage",
            "Anthropic.Models.Messages.ContentBlock",
            "Anthropic.Models.Messages.ContentBlockParam",
            "Anthropic.Models.Messages.TextBlock",
            "Anthropic.Models.Messages.TextBlockParam",
            "Anthropic.Models.Messages.ToolUseBlock",
            "Anthropic.Models.Messages.ToolResultBlockParam",
            "Anthropic.Models.Messages.DocumentBlockParam",
            "Anthropic.Models.Messages.PlainTextSource",
            "Anthropic.Models.Messages.ContentBlockSource",
            "Anthropic.Models.Messages.CitationsConfigParam",
            "Anthropic.Models.Messages.TextCitation",
            "Anthropic.Models.Messages.Tool",
            "Anthropic.Models.Messages.InputSchema",
            "Anthropic.Models.Messages.ToolUnion",
            "Anthropic.Models.Messages.ToolChoice",
            "Anthropic.Models.Messages.ToolChoiceTool",
            "Anthropic.Models.Messages.OutputConfig",
            "Anthropic.Models.Messages.JsonOutputFormat",
            "Anthropic.Models.Messages.CacheControlEphemeral",
            "Anthropic.Models.Messages.Ttl",
            "Anthropic.Models.Messages.RawMessageStreamEvent",
            "Anthropic.Models.Messages.RawContentBlockDeltaEvent",
            "Anthropic.Models.Messages.ContentBlockDeltaEventDelta",
            "Anthropic.Models.Messages.TextDelta",
            "Anthropic.Models.Messages.RawMessageDeltaEvent",
            "Anthropic.Models.Messages.MessageCountTokensParams",
            "Anthropic.Models.Messages.Batches.BatchCreateParams",
            "Anthropic.Models.Messages.Batches.Request",
            "Anthropic.Models.Messages.Batches.Params",
            "Anthropic.Models.Messages.SearchResultBlockParam",
            "Anthropic.Models.Messages.Effort",
            "Anthropic.Models.Messages.Model"
        ];

        sb.AppendLine("=== ALL EXCEPTION TYPES IN Anthropic.Exceptions ===");
        foreach (var t in asm.GetExportedTypes().Where(t => t.Namespace == "Anthropic.Exceptions").OrderBy(t => t.Name))
        {
            sb.AppendLine($"  {t.FullName} : {t.BaseType?.Name}");
            foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                sb.AppendLine($"    P {p.Name}: {FormatType(p.PropertyType)}");
        }

        foreach (var name in targetNames)
        {
            var t = asm.GetType(name);
            if (t == null)
            {
                sb.AppendLine($"MISSING: {name}");
                continue;
            }
            sb.AppendLine($"=== {t.FullName} (IsEnum={t.IsEnum}, Base={t.BaseType?.Name}) ===");
            if (t.IsEnum)
            {
                sb.AppendLine("  Values: " + string.Join(", ", Enum.GetNames(t)));
            }
            else
            {
                foreach (var c in t.GetConstructors(BindingFlags.Public | BindingFlags.Instance))
                {
                    var ps = string.Join(", ", c.GetParameters().Select(x => $"{FormatType(x.ParameterType)} {x.Name}"));
                    sb.AppendLine($"  ctor({ps})");
                }
                foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                {
                    sb.AppendLine($"  P {p.Name}: {FormatType(p.PropertyType)} (canWrite={p.CanWrite})");
                }
                foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                             .Where(m => !m.IsSpecialName && (m.Name.StartsWith("TryPick") || m.Name.StartsWith("Switch") || m.Name.StartsWith("Match") || m.Name == "Create" || m.Name == "CreateStreaming" || m.Name.StartsWith("op_Implicit"))))
                {
                    var ps = string.Join(", ", m.GetParameters().Select(x => $"{FormatType(x.ParameterType)} {x.Name}"));
                    sb.AppendLine($"  M {m.Name}({ps}) -> {FormatType(m.ReturnType)}");
                }
                foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                             .Where(m => m.Name == "op_Implicit"))
                {
                    var ps = string.Join(", ", m.GetParameters().Select(x => $"{FormatType(x.ParameterType)} {x.Name}"));
                    sb.AppendLine($"  S {m.Name}({ps}) -> {FormatType(m.ReturnType)}");
                }
            }
        }

        var outPath = @"C:\Users\Usuario\.gemini\antigravity\brain\db3d829a-98d9-45b3-834a-cefd6858ca76\scratch\sdk_api.txt";
        Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);
        File.WriteAllText(outPath, sb.ToString());
        output.WriteLine($"Wrote {sb.Length} chars to {outPath}");
    }

    private static string FormatType(Type t)
    {
        if (!t.IsGenericType) return t.Name;
        var baseName = t.Name[..t.Name.IndexOf('`')];
        return $"{baseName}<{string.Join(", ", t.GetGenericArguments().Select(FormatType))}>";
    }
}
