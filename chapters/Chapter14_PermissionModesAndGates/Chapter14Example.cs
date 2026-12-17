using System.Text.Json;
using Anthropic.Models.Messages;
using ClaudeCert.Core.Abstractions;
using ClaudeCert.Core.Configuration;
using ClaudeCert.Core.Helpers;
using ClaudeCert.Core.Models;

namespace ClaudeCert.Chapters.Chapter14;

public enum PermissionMode { DefaultManual, AcceptEdits, Plan, Auto, DontAsk, BypassPermissions }

public enum ReversibilityClass { WorkingDirDiffUndoable, RequiresCompensatingAction, Irreversible }

public sealed record SettingsScopeLayer(
    string LayerName,
    int PrecedenceRank, // 1 = highest (Managed), 5 = lowest (User)
    IReadOnlyList<string> AllowRules,
    IReadOnlyList<string> DenyRules
);

/// <summary>
/// Capítulo 14: Permission Modes and Where the Human Gate Goes
/// Demuestra:
/// 1) Los 6 modos de permiso y quién decide lo no cubierto (Default/Manual, acceptEdits, plan, auto, dontAsk, bypassPermissions).
/// 2) Precedencia de 5 capas de settings: Managed > CLI > .claude/settings.local.json > .claude/settings.json > ~/.claude/settings.json
///    con fusión de listas y regla invariable: DENY siempre vence a ALLOW.
/// 3) Superficies (CLI, Desktop local, IDE comparten stack; Web cloud NO lee ~/.claude/settings.json; móvil es solo cliente).
/// 4) Ubicación de puertas humanas según reversibilidad + ejecución Plan-then-Act en 2 fases.
/// </summary>
public sealed class Chapter14Example : IChapterExample
{
    private readonly AnthropicClientFactory _clientFactory;

    public Chapter14Example(AnthropicClientFactory clientFactory)
    {
        _clientFactory = clientFactory;
    }

    public ChapterMetadata Metadata { get; } = new(
        Number: 14,
        FolderName: "Chapter14_PermissionModesAndGates",
        Title: "Permission Modes and Where the Human Gate Goes",
        SpanishTitle: "Modos de Permiso, Precedencia de Settings y Puertas Humanas",
        DomainNumber: 3,
        DomainName: "Claude Code",
        DomainWeightPercent: 8,
        ExamSkills: ["3.1 Claude Code Operation"],
        Summary: "Un modo de permiso es una concesión permanente (standing grant) que cada sesión hereda. Las reglas de settings se evalúan en 5 niveles donde las listas (allow/deny) se fusionan y DENY gana siempre en cualquier nivel, incluso en bypassPermissions. Las sesiones cloud solo ven el .claude/settings.json commiteado. Coloca la puerta humana según reversibilidad.",
        KeyTakeaways: [
            "6 modos: default/Manual (solo lecturas sin pedir), acceptEdits (ediciones locales), plan (bloquea ediciones hasta aprobar plan), auto (clasificador), dontAsk (solo pre-aprobados, deniega el resto — ideal para -p desatendido), bypassPermissions (solo contenedores aislados).",
            "Precedencia: Managed > CLI flags > settings.local.json > settings.json (commiteado) > ~/.claude/settings.json. Las listas permissions.allow se fusionan.",
            "Superficies: Terminal, Desktop local e IDE leen el mismo stack local; una sesión Web/Cloud NO lee tu ~/.claude/settings.json ni plugins locales (solo el archivo del repo commiteado).",
            "CLAUDE.md se concatena por alcance (de raíz a directorio actual, ~200 líneas máx.) y es contexto, NO configuración coercitiva (prohibir absolutamente requiere hook/deny).",
            "En ejecuciones desatendidas (-p), usa --output-format json + --json-schema para contrato estricto y --bare para reproducibilidad sin configuración local."
        ],
        ExamTraps: [
            new("Un estándar debe aplicarse tanto en terminal local como en sesiones cloud/web", "Escribirlo en el archivo .claude/settings.json commiteado en el repositorio", "Configurarlo en ~/.claude/settings.json o en variables de entorno locales"),
            new("Un pipeline automático (-p) consume el resultado programáticamente", "Usar --output-format json con --json-schema y modo dontAsk", "Pedir JSON en el prompt y parsear markdown con regex"),
            new("Ediciones de Claude caen en el archivo equivocado en código desconocido", "Entrar en Plan Mode para mapear flujos y comparar puntos de cambio antes de editar", "Seguir leyendo aleatoriamente o iterar por errores de test"),
            new("Una acción destructiva o externa irreversible necesita control", "Pausa humana obligatoria respaldada por regla deny o PreToolUse hook", "Ampliar el modo de permisos o confiar en la auto-revisión del agente")
        ],
        DefaultPrompt: "Necesitamos eliminar tablas temporales en producción y actualizar un DTO local. ¿Qué modo y puerta humana aplican?",
        SuggestedOptions: new Dictionary<string, string>
        {
            ["proposedTool"] = "Bash(rm -rf /tmp/build)",
            ["mode"] = "dontAsk"
        }
    );

    public async Task<ChapterRunResponse> RunAsync(ChapterRunRequest request, CancellationToken ct = default)
    {
        var prompt = string.IsNullOrWhiteSpace(request.Prompt) ? Metadata.DefaultPrompt : request.Prompt.Trim();
        var proposedTool = request.Options?.GetValueOrDefault("proposedTool") ?? "Bash(rm -rf /tmp/build)";

        var layers = new[]
        {
            new SettingsScopeLayer("ManagedSettings", 1, [], ["Bash(rm -rf *)"]),
            new SettingsScopeLayer("CommittedProject(.claude/settings.json)", 4, ["Read", "Edit(src/**)", "Bash(dotnet test)"], ["Bash(git push --force*)"]),
            new SettingsScopeLayer("User(~/.claude/settings.json)", 5, ["Bash(rm -rf /tmp/*)"], [])
        };

        var eval = EvaluateToolPermission(proposedTool, PermissionMode.DontAsk, layers);
        var gateEdit = ClassifyHumanGate(ReversibilityClass.WorkingDirDiffUndoable);
        var gateProdDrop = ClassifyHumanGate(ReversibilityClass.Irreversible);

        var steps = new List<ExecutionStep>
        {
            new("1. Fusión de 5 capas de settings (Deny beats Allow)", eval.Allowed ? "ok" : "warning",
                $"Herramienta '{proposedTool}' en modo {PermissionMode.DontAsk}: Allowed={eval.Allowed} ({eval.Reason})"),
            new("2. Puerta Humana por Reversibilidad", "ok",
                $"Edición local -> {gateEdit} | Acción irreversible -> {gateProdDrop}")
        };

        if (request.DryRun)
        {
            return new ChapterRunResponse(
                ChapterNumber: Metadata.Number,
                Title: Metadata.Title,
                ExecutedLive: false,
                Output: $"""
                         [DRY-RUN] Capítulo 14 — Modos de Permiso y Puertas Humanas
                         - Evaluación de permiso para '{proposedTool}':
                           Permitido={eval.Allowed} | Motivo: {eval.Reason}
                           (Aunque User settings tenía allow 'Bash(rm -rf /tmp/*)', ManagedSettings DENY prevalece siempre).
                         - Puerta para DTO local: {gateEdit}
                         - Puerta para borrado irreversible en producción: {gateProdDrop}
                         - Archivos de referencia: sample-settings.json y sample-CLAUDE.md
                         """,
                Steps: steps,
                Data: new { eval, gateEdit, gateProdDrop, layers }
            );
        }

        var sw = AnthropicClientFactory.StartTimer();
        var client = _clientFactory.CreateClient();
        var model = _clientFactory.Settings.FastModel;

        // Fase 1: Plan Mode (solo lectura/análisis, sin ejecutar mutaciones)
        var (planMsg, req1) = await MessageExtractors.CreateWithRequestIdAsync(client, new MessageCreateParams
        {
            Model = model,
            MaxTokens = 300,
            System = "Estás en Plan Mode (solo análisis, prohibido editar). Clasifica qué acciones son reversibles localmente y cuáles requieren puerta humana.",
            Messages = [new UserMessageParam(prompt)]
        }, ct);
        sw.Stop();

        steps.Add(new("3. Fase Plan Mode completada", "ok", $"Plan generado en Req={req1} esperando aprobación antes de Act."));

        return new ChapterRunResponse(
            ChapterNumber: Metadata.Number,
            Title: Metadata.Title,
            ExecutedLive: true,
            Output: MessageExtractors.ExtractAllText(planMsg),
            Steps: steps,
            Metrics: MessageExtractors.BuildMetrics(planMsg, req1, sw.ElapsedMilliseconds),
            Data: new { eval, gateEdit, gateProdDrop }
        );
    }

    public static (bool Allowed, string Reason) EvaluateToolPermission(
        string toolInvocation,
        PermissionMode mode,
        IEnumerable<SettingsScopeLayer> layers)
    {
        // Deny aplica en TODOS los modos (incluso bypassPermissions) y en cualquier nivel
        foreach (var layer in layers.OrderBy(l => l.PrecedenceRank))
        {
            foreach (var deny in layer.DenyRules)
            {
                if (MatchesPattern(toolInvocation, deny))
                    return (false, $"Bloqueado por regla DENY '{deny}' en capa '{layer.LayerName}' (deny siempre gana a allow).");
            }
        }

        if (mode == PermissionMode.BypassPermissions)
            return (true, "Permitido por bypassPermissions (solo válido en contenedores aislados).");

        var mergedAllows = layers.SelectMany(l => l.AllowRules).ToList();
        if (mergedAllows.Any(a => MatchesPattern(toolInvocation, a)))
            return (true, "Permitido por regla merged permissions.allow.");

        return mode == PermissionMode.DontAsk
            ? (false, "Denegado automáticamente en modo dontAsk por no estar pre-aprobado.")
            : (false, $"Requiere aprobación humana interactiva en modo {mode}.");
    }

    private static bool MatchesPattern(string value, string pattern)
    {
        if (pattern.EndsWith('*'))
            return value.StartsWith(pattern[..^1], StringComparison.OrdinalIgnoreCase);
        return string.Equals(value, pattern, StringComparison.OrdinalIgnoreCase);
    }

    public static string ClassifyHumanGate(ReversibilityClass reversibility) => reversibility switch
    {
        ReversibilityClass.WorkingDirDiffUndoable => "Sin puerta bloqueante (reversible vía diff/checkpoint)",
        ReversibilityClass.RequiresCompensatingAction => "Pausa por defecto + regla deny para comandos destructivos",
        ReversibilityClass.Irreversible => "Puerta humana obligatoria antes de ejecutar (la revisión del agente no basta)",
        _ => "Revisión humana"
    };
}
