using Anthropic.Models.Messages;
using ClaudeCert.Core.Abstractions;
using ClaudeCert.Core.Configuration;
using ClaudeCert.Core.Helpers;
using ClaudeCert.Core.Models;

namespace ClaudeCert.Chapters.Chapter11;

public sealed record CapabilityRequirement(
    bool MustReachLiveAuthenticatedSystem,
    bool IsGenericAnthropicCapability,
    bool NeedsLocalGovernanceOrAudit,
    int ConsumerCount,
    bool IndependentReleaseSchedule
);

public sealed record SkillDescriptor(
    string Name,
    string Description,
    string Body,
    IReadOnlyList<string> ReferencedMcpTools
);

/// <summary>
/// Capítulo 11: Four Mechanisms, Decided by What Must Execute
/// Demuestra:
/// 1) La pregunta de ejecución (¿accede a sistema vivo autenticado o es conocimiento/procedimiento?).
/// 2) El conteo de consumidores (1 app -> Custom Tool; varias apps -> MCP Server; genérico -> Built-in; procedimiento -> Skill).
/// 3) Carga progresiva de Skills (~100 tokens de descripción siempre; cuerpo <5k tokens solo cuando coincide).
/// 4) Validación de portabilidad de Skills (sin rutas absolutas, dependencias declaradas, herramientas MCP con prefijo ServerName:tool_name).
/// </summary>
public sealed class Chapter11Example : IChapterExample
{
    private readonly AnthropicClientFactory _clientFactory;

    public Chapter11Example(AnthropicClientFactory clientFactory)
    {
        _clientFactory = clientFactory;
    }

    public ChapterMetadata Metadata { get; } = new(
        Number: 11,
        FolderName: "Chapter11_CapabilityMechanisms",
        Title: "Four Mechanisms, Decided by What Must Execute",
        SpanishTitle: "Selección de Mecanismo: Skill, Built-in Tool, Custom Tool o Servidor MCP",
        DomainNumber: 8,
        DomainName: "Tools and MCP",
        DomainWeightPercent: 10,
        ExamSkills: ["8.3 Capability Mechanism Selection"],
        Summary: "Ningún mecanismo gana siempre: decide la capacidad mediante dos preguntas. Primera (Ejecución): ¿accede a un sistema con estado vivo y autenticación, o es un procedimiento escrito? Segunda (Consumidores): ¿lo usa una aplicación o varias con releases independientes? Los Skills ahorran contexto cargando solo nombre+descripción al inicio y el cuerpo bajo demanda.",
        KeyTakeaways: [
            "Procedimiento, plantilla o checklist sin llamada a sistema externo vivo -> Skill (directorio con SKILL.md). Un script dentro de un Skill en la API corre en sandbox sin red.",
            "Capacidad genérica de Anthropic (web_search, web_fetch, code_execution) -> Built-in tool, salvo que necesites auditoría/aprobación propia en el dispatcher (en cuyo caso pierdes control en server tools).",
            "1 aplicación con contrato conocido -> Custom tool en proceso. Varios equipos/apps con ciclos propios -> Servidor MCP.",
            "Skill vs always-on CLAUDE.md: un Skill cuesta ~100 tokens hasta que hace match su descripción; en CLAUDE.md se paga en todas las peticiones aunque no aplique.",
            "Portabilidad ('author's-machine assumption'): usa rutas relativas con '/', declara paquetes/variables en el cuerpo, usa ServerName:tool_name para MCP, y recuerda que los subagentes NO heredan Skills del padre."
        ],
        ExamTraps: [
            new("Un procedimiento interno con plantillas y checklist sin llamadas externas", "Empaquetarlo como Skill (cargado bajo demanda por su descripción)", "Montar un servidor MCP o inyectarlo siempre en CLAUDE.md"),
            new("Una sola aplicación necesita una operación privada con contrato conocido", "Definir un Custom Tool dentro de esa aplicación", "Desplegar un servidor MCP separado con sobrecarga de red"),
            new("Varios equipos sin código compartido necesitan el mismo sistema vivo", "Un servidor MCP mantenido de forma independiente", "Copiar el código en cada repo o forzar una librería compartida que obliga a todos a actualizar"),
            new("Un paquete funciona en la máquina del autor e instala bien en todas, pero falla al ejecutarse", "Eliminar rutas absolutas, declarar variables/dependencias y usar ServerName:tool_name", "Asumir que una instalación limpia prueba que funciona")
        ],
        DefaultPrompt: "Prepara el cierre mensual de conciliación financiera siguiendo la plantilla oficial del equipo.",
        SuggestedOptions: new Dictionary<string, string>
        {
            ["mustExecuteLive"] = "false",
            ["consumers"] = "1"
        }
    );

    public async Task<ChapterRunResponse> RunAsync(ChapterRunRequest request, CancellationToken ct = default)
    {
        var prompt = string.IsNullOrWhiteSpace(request.Prompt) ? Metadata.DefaultPrompt : request.Prompt.Trim();
        var mustExecute = string.Equals(request.Options?.GetValueOrDefault("mustExecuteLive"), "true", StringComparison.OrdinalIgnoreCase);
        var consumers = int.TryParse(request.Options?.GetValueOrDefault("consumers"), out var c) ? c : 1;

        var req = new CapabilityRequirement(
            MustReachLiveAuthenticatedSystem: mustExecute,
            IsGenericAnthropicCapability: false,
            NeedsLocalGovernanceOrAudit: true,
            ConsumerCount: consumers,
            IndependentReleaseSchedule: consumers > 1);

        var selectedMechanism = SelectMechanism(req);

        // Catálogo con carga progresiva: solo ~100 tokens de descripción en System al inicio
        var skill = new SkillDescriptor(
            Name: "month-end-reconciliation",
            Description: "Usa este Skill cuando el usuario pida preparar o revisar un cierre mensual de conciliación financiera.",
            Body: """
                  # Procedimiento de Cierre Mensual
                  1. Sección I: Resumen ejecutivo de saldos.
                  2. Sección II: Partidas abiertas > 30 días usando `erp-mcp:list_open_items`.
                  3. Sección III: Checklist de aprobación (usar rutas relativas `./templates/checklist.md`).
                  """,
            ReferencedMcpTools: ["erp-mcp:list_open_items"]
        );

        bool skillMatched = prompt.Contains("conciliación", StringComparison.OrdinalIgnoreCase) ||
                            prompt.Contains("cierre", StringComparison.OrdinalIgnoreCase) ||
                            prompt.Contains("reconciliation", StringComparison.OrdinalIgnoreCase);

        var portabilityIssues = AuditSkillPortability(skill);

        var steps = new List<ExecutionStep>
        {
            new("1. Matriz Ejecución + Consumidores", "ok", $"MustExecute={mustExecute}, Consumers={consumers} -> Mecanismo={selectedMechanism}"),
            new("2. Progressive Disclosure del Skill", "ok",
                skillMatched
                    ? $"Descripción coincidió: cargado SKILL.md completo ({skill.Body.Length} chars) solo para esta petición."
                    : "No coincidió: solo ~100 tokens de descripción en System; cuerpo NO cargado."),
            new("3. Auditoría de portabilidad", portabilityIssues.Count == 0 ? "ok" : "warning",
                portabilityIssues.Count == 0 ? "Skill portable (rutas relativas, prefijo MCP completo)." : string.Join("; ", portabilityIssues))
        };

        if (request.DryRun)
        {
            return new ChapterRunResponse(
                ChapterNumber: Metadata.Number,
                Title: Metadata.Title,
                ExecutedLive: false,
                Output: $"""
                         [DRY-RUN] Capítulo 11 — Selección de Mecanismo y Carga Progresiva
                         - Mecanismo elegido: {selectedMechanism}
                         - Skill '{skill.Name}' cargado bajo demanda: {skillMatched}
                         - Referencia MCP cualificada: {string.Join(", ", skill.ReferencedMcpTools)}
                         - Artefacto de ejemplo: chapters/Chapter11_CapabilityMechanisms/sample-skill/SKILL.md
                         """,
                Steps: steps,
                Data: new { req, selectedMechanism, skillMatched, portabilityIssues }
            );
        }

        var sw = AnthropicClientFactory.StartTimer();
        var client = _clientFactory.CreateClient();
        var model = _clientFactory.Settings.DefaultModel;

        // Si el Skill hace match, adjuntamos su cuerpo bajo demanda; si no, solo los ~100 tokens de descripción
        var systemText = skillMatched
            ? $"Skill activo ({skill.Name}):\n{skill.Body}"
            : $"Skills disponibles (solo metadata): {skill.Name} - {skill.Description}";

        var (msg, reqId) = await MessageExtractors.CreateWithRequestIdAsync(client, new MessageCreateParams
        {
            Model = model,
            MaxTokens = 350,
            System = systemText,
            Messages = [new UserMessageParam(prompt)]
        }, ct);
        sw.Stop();

        return new ChapterRunResponse(
            ChapterNumber: Metadata.Number,
            Title: Metadata.Title,
            ExecutedLive: true,
            Output: MessageExtractors.ExtractAllText(msg),
            Steps: steps,
            Metrics: MessageExtractors.BuildMetrics(msg, reqId, sw.ElapsedMilliseconds),
            Data: new { selectedMechanism, skillMatched }
        );
    }

    public static string SelectMechanism(CapabilityRequirement req)
    {
        if (!req.MustReachLiveAuthenticatedSystem)
            return "Skill (conocimiento/procedimiento reutilizable, carga progresiva)";
        if (req.IsGenericAnthropicCapability && !req.NeedsLocalGovernanceOrAudit)
            return "Built-in Tool (ejecutado o esquematizado por Anthropic)";
        if (req.ConsumerCount <= 1 && !req.IndependentReleaseSchedule)
            return "Custom Tool (definido en la propia aplicación, sin servidor separado)";
        return "MCP Server (sistema vivo compartido por varios consumidores con releases propios)";
    }

    public static IReadOnlyList<string> AuditSkillPortability(SkillDescriptor skill)
    {
        var issues = new List<string>();
        if (skill.Body.Contains("C:\\", StringComparison.OrdinalIgnoreCase) || skill.Body.Contains("/Users/", StringComparison.OrdinalIgnoreCase))
            issues.Add("Contiene ruta absoluta dependiente de la máquina del autor.");
        foreach (var toolRef in skill.ReferencedMcpTools)
        {
            if (!toolRef.Contains(':'))
                issues.Add($"Herramienta MCP '{toolRef}' sin prefijo 'ServerName:tool_name'.");
        }
        return issues;
    }
}
