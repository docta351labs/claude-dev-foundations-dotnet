using System.Text.Json;
using Anthropic.Models.Messages;
using ClaudeCert.Core.Abstractions;
using ClaudeCert.Core.Configuration;
using ClaudeCert.Core.Helpers;
using ClaudeCert.Core.Models;

namespace ClaudeCert.Chapters.Chapter12;

public sealed record HandoffEvidence(
    string FilePath,
    string Symbol,
    string LineRange,
    string Snippet,
    string Status
);

/// <summary>
/// Capítulo 12: Known Steps Take a Chain; Unknown Ones an Agent
/// Demuestra:
/// 1) El Test de Enumeración aplicado POR RUTA (no a todo el sistema):
///    - Ruta rutinaria conocida -> Prompt Chain en código (barato, reproducible, inspeccionable).
///    - Ruta anómala desconocida -> Paso adaptativo/agente acotado.
/// 2) 5 formas de Workflow (Chaining, Routing, Parallelisation, Orchestrator-Workers, Evaluator-Optimizer).
/// 3) Gobierno del Coordinador en Handoffs: presupuesto por subagente, validación de esquema antes de pasar,
///    evidencia estructurada (path, symbol, lineRange, snippet) y señal explícita de completitud.
/// </summary>
public sealed class Chapter12Example : IChapterExample
{
    private readonly AnthropicClientFactory _clientFactory;

    public Chapter12Example(AnthropicClientFactory clientFactory)
    {
        _clientFactory = clientFactory;
    }

    public ChapterMetadata Metadata { get; } = new(
        Number: 12,
        FolderName: "Chapter12_WorkflowsVsAgents",
        Title: "Known Steps Take a Chain; Unknown Ones an Agent",
        SpanishTitle: "Workflows vs Agentes: Test de Enumeración y Contratos de Handoff",
        DomainNumber: 1,
        DomainName: "Agents and Workflows",
        DomainWeightPercent: 17,
        ExamSkills: ["1.1 Architecture and Runtime Selection", "1.3 Agent Pattern Diagnosis"],
        Summary: "Si puedes escribir la secuencia de pasos antes de que llegue el input (Test de Enumeración), el código controla el flujo (Workflow); si el paso N+1 depende de lo descubierto en el paso N, usa un Agente acotado. Aplica el test por ruta (un sistema puede combinar cadena para el 90% rutinario y agente solo donde bifurca). Un sistema multiagente cuesta ~15x un chat.",
        KeyTakeaways: [
            "5 patrones de workflow según lo desconocido al inicio: Chaining (orden fijo), Routing (categorías conocidas), Parallelisation (partes independientes o votación), Orchestrator-Workers (subtareas dependen del input), Evaluator-Optimizer (criterios escritos + mejora medible).",
            "Un subagente sin fork arranca vacío: solo recibe el string del prompt que lo lanza y devuelve su mensaje final. No hereda Skills ni historial del padre.",
            "El coordinador posee el presupuesto por subagente, la validación de esquema entre etapas y el contrato de evidencia (path, symbol, lineRange, snippet) en el punto de observación.",
            "Multiagente (~15x tokens) solo se amortiza en exploración paralela genuinamente independiente (múltiples fuentes o >1 ventana); paralelizar una cadena dependiente multiplica el costo sin reducir latencia.",
            "La memoria entre sesiones se decide en diseño: en-conversación (muere al cerrar), almacenamiento externo (latencia de lectura, auditabilidad), resumida o sin estado."
        ],
        ExamTraps: [
            new("Los pasos son fijos, repetibles y ya los hacía un humano en el mismo orden", "Prompt Chaining controlado por código", "Usar un agente autónomo que gasta llamadas decidiendo el orden ya sabido"),
            new("Un flujo tiene 90% de casos rutinarios y 10% de excepciones impredecibles", "Secuencia fija en código para la mayoría + paso adaptativo solo en la bifurcación", "Imponer un único patrón (todo agente o todo cadena) a todo el producto"),
            new("Hallazgos de subagentes llegan a síntesis sin referencia de archivo o mal atribuidos", "Registro estructurado (path, symbol, lineRange, snippet) escrito donde se observó", "Concatenar transcripciones o pedir a la síntesis que reconstruya archivos"),
            new("Se lanza fan-out en paralelo sobre pasos dependientes para mejorar latencia", "Mantener ejecución secuencial o agente único (no son independientes)", "Añadir más workers paralelos")
        ],
        DefaultPrompt: "Factura #F-2026-88: Proveedor=CloudCore, Total=1500 EUR, IVA=21%, IBAN=ES9121000418450200051332.",
        SuggestedOptions: new Dictionary<string, string>
        {
            ["routeMode"] = "routine-chain"
        }
    );

    public async Task<ChapterRunResponse> RunAsync(ChapterRunRequest request, CancellationToken ct = default)
    {
        var prompt = string.IsNullOrWhiteSpace(request.Prompt) ? Metadata.DefaultPrompt : request.Prompt.Trim();
        var routeMode = request.Options?.GetValueOrDefault("routeMode") ?? "routine-chain";

        // Test de Enumeración por ruta
        bool stepsKnownInAdvance = routeMode != "malformed-exception";
        var architectureChosen = stepsKnownInAdvance
            ? "Workflow (Prompt Chain en código: Extraer -> Validar -> Contabilizar)"
            : "Híbrido (Cadena detecta anomalía -> delega a Subagente diagnóstico con presupuesto acotado)";

        var handoffRecord = new HandoffEvidence(
            FilePath: "invoices/F-2026-88.json",
            Symbol: "InvoiceValidator.CheckTotal",
            LineRange: "L14-L28",
            Snippet: "Total=1500 EUR matches Base(1239.67)+IVA(260.33)",
            Status: "COMPLETED"
        );

        var steps = new List<ExecutionStep>
        {
            new("1. Test de Enumeración por ruta", "ok", $"¿Pasos conocidos antes del input? {stepsKnownInAdvance} -> {architectureChosen}"),
            new("2. Contrato de Handoff estructurado", "ok",
                $"Evidencia en origen: {handoffRecord.FilePath}:{handoffRecord.LineRange} ({handoffRecord.Symbol}) | Status explícito={handoffRecord.Status}")
        };

        if (request.DryRun)
        {
            return new ChapterRunResponse(
                ChapterNumber: Metadata.Number,
                Title: Metadata.Title,
                ExecutedLive: false,
                Output: $"""
                         [DRY-RUN] Capítulo 12 — Workflows vs Agentes
                         - Decisión por ruta: {architectureChosen}
                         - Registro de handoff (nunca concatenación de texto):
                           {JsonSerializer.Serialize(handoffRecord, new JsonSerializerOptions { WriteIndented = true })}
                         - Nota de costos: Chat (1x) < Agente (~4x) < Multiagente (~15x).
                         """,
                Steps: steps,
                Data: new { architectureChosen, handoffRecord }
            );
        }

        var sw = AnthropicClientFactory.StartTimer();
        var client = _clientFactory.CreateClient();
        var model = _clientFactory.Settings.FastModel;

        // Paso 1 de la cadena (controlado por código C#)
        var (step1Msg, req1) = await MessageExtractors.CreateWithRequestIdAsync(client, new MessageCreateParams
        {
            Model = model,
            MaxTokens = 150,
            System = "Paso 1 (Extractor): extrae Proveedor, Total y Moneda en una línea JSON.",
            Messages = [new UserMessageParam(prompt)]
        }, ct);
        var extracted = MessageExtractors.ExtractAllText(step1Msg);
        steps.Add(new("3. Chain Paso 1 (Extractor)", "ok", $"Req={req1} -> {extracted}"));

        // Paso 2 de la cadena (consume salida validada del Paso 1; código controla la transición)
        var (step2Msg, req2) = await MessageExtractors.CreateWithRequestIdAsync(client, new MessageCreateParams
        {
            Model = model,
            MaxTokens = 180,
            System = "Paso 2 (Clasificador contable): asigna cuenta contable y explica en 1 frase si requiere revisión.",
            Messages = [new UserMessageParam($"Datos validados del Paso 1: {extracted}")]
        }, ct);
        sw.Stop();
        var classified = MessageExtractors.ExtractAllText(step2Msg);
        steps.Add(new("4. Chain Paso 2 (Clasificador)", "ok", $"Req={req2} -> completado con control de flujo en código."));

        var totalIn = step1Msg.Usage.InputTokens + step2Msg.Usage.InputTokens;
        var totalOut = step1Msg.Usage.OutputTokens + step2Msg.Usage.OutputTokens;

        return new ChapterRunResponse(
            ChapterNumber: Metadata.Number,
            Title: Metadata.Title,
            ExecutedLive: true,
            Output: $"Paso 1 (Extracción):\n{extracted}\n\nPaso 2 (Clasificación):\n{classified}",
            Steps: steps,
            Metrics: new UsageMetrics(model, totalIn, totalOut, 0, 0, "end_turn", $"{req1} -> {req2}",
                sw.ElapsedMilliseconds, AnthropicClientFactory.EstimateCostUsd(model, totalIn, totalOut)),
            Data: new { architectureChosen, handoffRecord }
        );
    }
}
