using System.Text.RegularExpressions;
using Anthropic.Models.Messages;
using ClaudeCert.Core.Abstractions;
using ClaudeCert.Core.Configuration;
using ClaudeCert.Core.Helpers;
using ClaudeCert.Core.Models;

namespace ClaudeCert.Chapters.Chapter24;

public sealed record SkillValidationReport(
    bool IsPortablePackageValid,
    IReadOnlyList<string> FrontmatterKeys,
    IReadOnlyList<string> NonPortableKeys,
    bool VisibleToModelInvocation,
    bool VisibleToSlashMenu
);

/// <summary>
/// Capítulo 24: Extending Claude Code (Rules, Skills, Subagents, Hooks, Plugins)
/// Demuestra:
/// 1) 4 mecanismos (Rules .claude/rules/*.md, Skill .claude/skills/<name>/SKILL.md, Subagent .claude/agents/*.md, Hook) + 1 contenedor (Plugin .claude-plugin/plugin.json).
/// 2) Dos interruptores independientes de Skill:
///    - disable-model-invocation: true -> oculta la descripción del contexto y bloquea precarga en subagentes (ideal para efectos secundarios).
///    - user-invocable: false -> mantiene descripción en contexto para el modelo, oculta de '/' (ideal para conocimiento de fondo).
/// 3) allowed-tools solo concede permiso por UN turno y NO restringe (disallowed-tools restringe).
/// 4) Empaquetado portable (claude.ai / Skills API / package_skill.py): SOLO admite 6 campos frontmatter
///    (name, description, license, compatibility, metadata, allowed-tools) y falla con error si hay extras como context: fork o disable-model-invocation.
/// </summary>
public sealed class Chapter24Example : IChapterExample
{
    private readonly AnthropicClientFactory _clientFactory;

    private static readonly HashSet<string> PortableAllowedFrontmatter = new(StringComparer.Ordinal)
    {
        "name",
        "description",
        "license",
        "compatibility",
        "metadata",
        "allowed-tools"
    };

    public Chapter24Example(AnthropicClientFactory clientFactory)
    {
        _clientFactory = clientFactory;
    }

    public ChapterMetadata Metadata { get; } = new(
        Number: 24,
        FolderName: "Chapter24_ClaudeCodeExtensions",
        Title: "Extending Claude Code",
        SpanishTitle: "Extensiones de Claude Code: Rules, Skills, Subagents, Hooks y Plugins",
        DomainNumber: 3,
        DomainName: "Claude Code",
        DomainWeightPercent: 8,
        ExamSkills: ["3.2 Claude Code Customization and Extension"],
        Summary: "Claude Code ofrece 4 mecanismos (Rules, Skills, Subagents, Hooks) y 1 contenedor distribuible (Plugin en .claude-plugin/plugin.json). Las Skills tienen dos interruptores independientes (disable-model-invocation vs user-invocable), allowed-tools solo pre-aprueba un turno sin restringir, y el empaquetado portable rechaza campos exclusivos de Claude Code fuera de la lista permitida de 6 claves.",
        KeyTakeaways: [
            "4 mecanismos: Rules (.claude/rules/*.md), Skills (.claude/skills/<name>/SKILL.md), Subagents (.claude/agents/*.md), Hooks (exit 2 bloquea PreToolUse; once: true solo en Skills).",
            "disable-model-invocation: true retira la descripción del contexto y prohíbe precarga en subagentes (para acciones con efectos secundarios).",
            "user-invocable: false oculta la skill del menú '/' del usuario pero deja que el modelo la cargue automáticamente como contexto de fondo.",
            "allowed-tools concede permiso para UN solo turno y NO restringe el resto de herramientas; para prohibir usa disallowed-tools.",
            "Portable packaging (Skills API / claude.ai / package_skill.py) solo acepta exactamente 6 claves frontmatter: name, description, license, compatibility, metadata, allowed-tools."
        ],
        ExamTraps: [
            new(
                "Para impedir que una skill use Bash o WebFetch, el autor pone 'allowed-tools: Read, Grep' en el frontmatter.",
                "Usar disallowed-tools para restringir o permisos deny: allowed-tools solo pre-aprueba esas tools durante un turno y no bloquea otras.",
                "Confundir allowed-tools con una lista blanca restrictiva permanente."
            ),
            new(
                "Un equipo sube a claude.ai / Skills API un SKILL.md que contiene 'context: fork' y 'disable-model-invocation: true'.",
                "Eliminar las claves no portables para el paquete API/claude.ai: solo se admiten las 6 claves estándar (name, description, license, compatibility, metadata, allowed-tools).",
                "Pensar que los campos específicos de Claude Code simplemente se ignoran en empaquetado portable; en realidad lanzan error duro."
            )
        ],
        DefaultPrompt: "Valida el archivo sample-skill/SKILL.md de este capítulo frente a las reglas de Claude Code y de portabilidad del Skills API.",
        SuggestedOptions: new Dictionary<string, string>
        {
            ["targetSurface"] = "portable_api"
        }
    );

    public async Task<ChapterRunResponse> RunAsync(ChapterRunRequest request, CancellationToken ct = default)
    {
        var prompt = string.IsNullOrWhiteSpace(request.Prompt) ? Metadata.DefaultPrompt : request.Prompt.Trim();
        var targetSurface = request.Options?.GetValueOrDefault("targetSurface") ?? "portable_api";

        var skillMarkdown = LoadSampleSkill();
        var report = ValidateSkillFrontmatter(skillMarkdown);

        var steps = new List<ExecutionStep>
        {
            new("1. Leer sample-skill/SKILL.md y plugin.json", "ok",
                $"Claves detectadas: [{string.Join(", ", report.FrontmatterKeys)}]."),
            new("2. Validar portabilidad (6 claves permitidas)", report.IsPortablePackageValid ? "ok" : "warn",
                report.IsPortablePackageValid
                    ? "Válido tanto en Claude Code como en paquete portable (Skills API / package_skill.py)."
                    : $"ERROR en empaquetado portable '{targetSurface}': claves no permitidas [{string.Join(", ", report.NonPortableKeys)}]."),
            new("3. Interruptores de invocación", "ok",
                $"VisibleParaModelo={report.VisibleToModelInvocation} | VisibleEnBarraSlash={report.VisibleToSlashMenu}")
        };

        if (request.DryRun)
        {
            var output = $"""
                [DRY-RUN Capítulo 24 - Extensiones de Claude Code]
                Claves frontmatter: {string.Join(", ", report.FrontmatterKeys)}
                ¿Válido para empaquetado portable (6 claves)? {report.IsPortablePackageValid}
                Regla clave:
                - disable-model-invocation: true -> fuera de contexto y subagents (efectos secundarios).
                - user-invocable: false -> fuera de '/', en contexto del modelo (referencia pasiva).
                - allowed-tools -> pre-aprobación de 1 turno, NO restringe (usar disallowed-tools).
                - Plugin en .claude-plugin/plugin.json con scopes user / project / local (habilitar en settings != instalar).
                """;

            return new ChapterRunResponse(
                ChapterNumber: Metadata.Number,
                Title: Metadata.SpanishTitle,
                ExecutedLive: false,
                Output: output,
                Steps: steps,
                Data: new { report, targetSurface }
            );
        }

        var client = _clientFactory.CreateClient();
        var model = _clientFactory.Settings.FastModel;
        var timer = AnthropicClientFactory.StartTimer();

        var parameters = new MessageCreateParams
        {
            Model = model,
            MaxTokens = 300,
            System = "Eres experto en Claude Code. Resume en español los hallazgos de este SKILL.md y plugin.json con foco en examen.",
            Messages =
            [
                new UserMessageParam(
                    $"{prompt}\n\nSuperficie objetivo={targetSurface}\n" +
                    $"Claves={string.Join(", ", report.FrontmatterKeys)}, PortableValid={report.IsPortablePackageValid}, " +
                    $"NoPortables=[{string.Join(", ", report.NonPortableKeys)}].")
            ]
        };

        var (msg, requestId) = await MessageExtractors.CreateWithRequestIdAsync(client, parameters, ct);
        timer.Stop();

        var metrics = MessageExtractors.BuildMetrics(msg, requestId, timer.ElapsedMilliseconds);
        steps.Add(new("4. Diagnóstico completado vía SDK", "ok", $"Tokens salida: {metrics.OutputTokens}."));

        return new ChapterRunResponse(
            ChapterNumber: Metadata.Number,
            Title: Metadata.SpanishTitle,
            ExecutedLive: true,
            Output: MessageExtractors.ExtractAllText(msg),
            Steps: steps,
            Metrics: metrics,
            Data: new { report, targetSurface }
        );
    }

    public static SkillValidationReport ValidateSkillFrontmatter(string markdown)
    {
        var match = Regex.Match(markdown, @"\A---\s*\r?\n(?<fm>[\s\S]*?)\r?\n---");
        var keys = new List<string>();
        var disableModel = false;
        var userInvocable = true;

        if (match.Success)
        {
            foreach (var rawLine in match.Groups["fm"].Value.Split('\n'))
            {
                if (rawLine.Length > 0 && char.IsWhiteSpace(rawLine[0])) continue;
                var line = rawLine.Trim();
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#')) continue;
                var idx = line.IndexOf(':');
                if (idx <= 0) continue;

                var key = line[..idx].Trim();
                var value = line[(idx + 1)..].Trim();
                keys.Add(key);

                if (key == "disable-model-invocation" && value.Equals("true", StringComparison.OrdinalIgnoreCase))
                    disableModel = true;
                if (key == "user-invocable" && value.Equals("false", StringComparison.OrdinalIgnoreCase))
                    userInvocable = false;
            }
        }

        var nonPortable = keys.Where(k => !PortableAllowedFrontmatter.Contains(k)).ToList();
        return new SkillValidationReport(
            IsPortablePackageValid: nonPortable.Count == 0,
            FrontmatterKeys: keys,
            NonPortableKeys: nonPortable,
            VisibleToModelInvocation: !disableModel,
            VisibleToSlashMenu: userInvocable
        );
    }

    private static string LoadSampleSkill()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "chapters", "Chapter24_ClaudeCodeExtensions", "sample-skill", "SKILL.md");
        if (File.Exists(path)) return File.ReadAllText(path);

        return """
            ---
            name: portable-audit-helper
            description: Audita políticas internas siguiendo la estructura portable de 6 campos.
            license: MIT
            compatibility: claude-code, claude.ai, skills-api
            allowed-tools: Read, Grep
            ---
            # Portable Audit Helper
            Usa Read y Grep para revisar políticas antes de sugerir cambios.
            """;
    }
}
