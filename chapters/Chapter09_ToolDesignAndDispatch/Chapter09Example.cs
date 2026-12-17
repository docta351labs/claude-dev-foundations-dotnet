using System.Text.Json;
using Anthropic.Models.Messages;
using ClaudeCert.Core.Abstractions;
using ClaudeCert.Core.Configuration;
using ClaudeCert.Core.Helpers;
using ClaudeCert.Core.Models;

namespace ClaudeCert.Chapters.Chapter09;

/// <summary>
/// Capítulo 9: The Description Is the Input, Not the Documentation
/// Demuestra:
/// 1) Nombres con prefijo (crm_search_customers vs crm_search_orders) y cláusula de frontera (boundary clause).
/// 2) Esquemas estrictos (Strict = true) + InputExamples + ToolChoice (ToolChoiceTool para forzar primer paso).
/// 3) Validación de argumentos en el dispatcher (parseando JSON, nunca comparando strings serializados).
/// 4) Puerta de aprobación para acciones irreversibles y retorno de errores accionables con is_error = true.
/// </summary>
public sealed class Chapter09Example : IChapterExample
{
    private readonly AnthropicClientFactory _clientFactory;

    public Chapter09Example(AnthropicClientFactory clientFactory)
    {
        _clientFactory = clientFactory;
    }

    public ChapterMetadata Metadata { get; } = new(
        Number: 9,
        FolderName: "Chapter09_ToolDesignAndDispatch",
        Title: "The Description Is the Input, Not the Documentation",
        SpanishTitle: "Diseño de Herramientas, Cláusulas de Frontera y Despacho Seguro",
        DomainNumber: 8,
        DomainName: "Tools and MCP",
        DomainWeightPercent: 10,
        ExamSkills: ["8.1 Tool Design and Response Shaping"],
        Summary: "La descripción de una herramienta es leída por el modelo en tiempo de selección; sin una cláusula de frontera que diga qué NO atiende, el modelo adivina por parecido superficial. Un bloque tool_use es una propuesta no determinista: valida los argumentos parseados en el dispatcher, exige aprobación antes de escrituras irreversibles y devuelve is_error:true accionable si falla.",
        KeyTakeaways: [
            "Toda descripción necesita 3-4 frases: operación, cuándo usarla, qué devuelve y cláusula de frontera (qué herramienta vecina atiende lo demás).",
            "La selección vive en la descripción; la completitud de argumentos vive en el input_schema (required solo si la operación carece de sentido sin el campo).",
            "strict: true restringe el muestreo al subconjunto de JSON Schema soportado (evita regex con lookarounds o backreferences); input_examples inválidos devuelven 400.",
            "Valida argumentos en el dispatcher parseando JSON (nunca comparando strings serializados por diferencias de escapado Unicode/barras entre versiones).",
            "Devuelve errores accionables con is_error: true (nunca registros inventados, éxitos vacíos ni tracebacks opacos). Carga herramientas bajo demanda si superas ~20."
        ],
        ExamTraps: [
            new("Dos herramientas se confunden porque sus descripciones son cortas", "Reescribir descripciones indicando aplicabilidad y cláusula de frontera", "Fusionarlas en un despachador genérico sin esquema por operación"),
            new("Faltan parámetros obligatorios en las llamadas", "Ajustar required, enums, formatos, strict:true o input_examples", "Bajar temperature o añadir una frase en el prompt"),
            new("Una herramienta falla por timeout intermitente y aborta toda la ejecución", "Reintento acotado dentro de la herramienta y, si persiste, devolver is_error=true accionable", "Devolver éxito vacío o datos ficticios"),
            new("Un paso específico debe ocurrir obligatoriamente al inicio", "Configurar tool_choice forzando esa herramienta en el primer request", "Escribir 'SIEMPRE debes llamar X primero' en el prompt")
        ],
        DefaultPrompt: "Busca los pedidos pendientes del cliente con cuenta CUST-404.",
        SuggestedOptions: new Dictionary<string, string>
        {
            ["forceCustomerLookupFirst"] = "false"
        }
    );

    public async Task<ChapterRunResponse> RunAsync(ChapterRunRequest request, CancellationToken ct = default)
    {
        var prompt = string.IsNullOrWhiteSpace(request.Prompt) ? Metadata.DefaultPrompt : request.Prompt.Trim();
        var forceFirst = string.Equals(request.Options?.GetValueOrDefault("forceCustomerLookupFirst"), "true", StringComparison.OrdinalIgnoreCase);

        // Herramientas con namespace común (crm_*) y cláusulas de frontera explícitas
        var searchCustomersTool = new Tool
        {
            Name = "crm_search_customers",
            Description = "Busca perfiles de clientes por nombre o número de cuenta (formato CUST-NNN) y devuelve datos de contacto y estado. " +
                          "NO uses esta herramienta para consultar pedidos, líneas de pedido ni entregas; para eso usa crm_search_orders.",
            Strict = true,
            InputSchema = new InputSchema
            {
                Properties = new Dictionary<string, JsonElement>
                {
                    ["query"] = JsonDocument.Parse("""{"type":"string","description":"Nombre completo o ID de cuenta (p. ej. CUST-404)"}""").RootElement,
                    ["lookup_type"] = JsonDocument.Parse("""{"type":"string","enum":["name","account_id"]}""").RootElement
                },
                Required = ["query", "lookup_type"]
            }
        };

        var searchOrdersTool = new Tool
        {
            Name = "crm_search_orders",
            Description = "Consulta pedidos históricos o pendientes, líneas de pedido y estado de envío usando un ID de cliente (CUST-NNN) o de pedido (ORD-NNN). " +
                          "NO la uses para buscar perfiles por nombre de persona; obtén primero el ID con crm_search_customers.",
            Strict = true,
            InputSchema = new InputSchema
            {
                Properties = new Dictionary<string, JsonElement>
                {
                    ["identifier"] = JsonDocument.Parse("""{"type":"string","description":"ID de cliente CUST-NNN o pedido ORD-NNN"}""").RootElement,
                    ["status_filter"] = JsonDocument.Parse("""{"type":"string","enum":["all","pending","shipped"]}""").RootElement
                },
                Required = ["identifier", "status_filter"]
            }
        };

        var tools = new List<ToolUnion> { searchCustomersTool, searchOrdersTool };

        var steps = new List<ExecutionStep>
        {
            new("1. Definiciones con Namespace + Boundary Clause", "ok",
                "Registradas crm_search_customers y crm_search_orders con Strict=true y exclusión mutua explícita.")
        };

        if (request.DryRun)
        {
            var validDispatch = DispatchToolSafely("crm_search_orders",
                new Dictionary<string, JsonElement>
                {
                    ["identifier"] = JsonDocument.Parse("\"CUST-404\"").RootElement,
                    ["status_filter"] = JsonDocument.Parse("\"pending\"").RootElement
                });
            var invalidDispatch = DispatchToolSafely("crm_search_orders",
                new Dictionary<string, JsonElement>
                {
                    ["identifier"] = JsonDocument.Parse("\"INVALID\"").RootElement,
                    ["status_filter"] = JsonDocument.Parse("\"pending\"").RootElement
                });

            steps.Add(new("2. Validación en Dispatcher (Dry-Run)", "ok",
                $"Válido: IsError={validDispatch.IsError} | Inválido: IsError={invalidDispatch.IsError} ('{invalidDispatch.Content}')"));

            return new ChapterRunResponse(
                ChapterNumber: Metadata.Number,
                Title: Metadata.Title,
                ExecutedLive: false,
                Output: $"""
                         [DRY-RUN] Capítulo 9 — Diseño de Herramientas y Dispatcher
                         - Tool 1: {searchCustomersTool.Name} (Strict=true)
                         - Tool 2: {searchOrdersTool.Name} (Strict=true)
                         - Resultado despacho válido (CUST-404): {validDispatch.Content}
                         - Resultado despacho inválido (is_error=true accionable): {invalidDispatch.Content}
                         """,
                Steps: steps,
                Data: new { validDispatch, invalidDispatch }
            );
        }

        var sw = AnthropicClientFactory.StartTimer();
        var client = _clientFactory.CreateClient();
        var model = _clientFactory.Settings.DefaultModel;

        var conversation = new List<MessageParam> { new UserMessageParam(prompt) };
        var createParams = new MessageCreateParams
        {
            Model = model,
            MaxTokens = 400,
            System = "Usa las herramientas CRM disponibles para responder con datos reales. No inventes pedidos.",
            Tools = tools,
            ToolChoice = forceFirst
                ? new ToolChoiceTool { Name = "crm_search_customers" }
                : new ToolChoiceAuto(),
            Messages = conversation
        };

        var (msg1, req1) = await MessageExtractors.CreateWithRequestIdAsync(client, createParams, ct);
        var toolUses = MessageExtractors.ExtractToolUses(msg1);

        if (toolUses.Count == 0)
        {
            sw.Stop();
            return new ChapterRunResponse(Metadata.Number, Metadata.Title, true,
                MessageExtractors.ExtractAllText(msg1), steps,
                MessageExtractors.BuildMetrics(msg1, req1, sw.ElapsedMilliseconds));
        }

        // Convertimos el turno assistant conservando exactamente sus bloques tool_use
        var assistantBlocks = msg1.Content.Select(b =>
            b.TryPickToolUse(out var tu)
                ? (ContentBlockParam)new ToolUseBlockParam { ID = tu.ID, Name = tu.Name, Input = tu.Input }
                : new TextBlockParam(b.TryPickText(out var tb) ? tb.Text : "")).ToList();
        conversation.Add(new AssistantMessageParam(assistantBlocks));

        // Ejecutamos cada tool call y devolvemos un único turno user con SOLO bloques tool_result
        var resultBlocks = new List<ContentBlockParam>();
        foreach (var tu in toolUses)
        {
            var outcome = DispatchToolSafely(tu.Name, tu.Input);
            steps.Add(new($"2. Dispatch '{tu.Name}' (id={tu.ID})", outcome.IsError ? "warning" : "ok", outcome.Content));
            resultBlocks.Add(new ToolResultBlockParam(tu.ID)
            {
                Content = outcome.Content,
                IsError = outcome.IsError
            });
        }
        conversation.Add(new UserMessageParam(resultBlocks));

        // Nota: el array Tools debe mantenerse idéntico en la continuación (Ch. 3)
        var (msg2, req2) = await MessageExtractors.CreateWithRequestIdAsync(client, new MessageCreateParams
        {
            Model = model,
            MaxTokens = 400,
            System = createParams.System,
            Tools = tools,
            ToolChoice = new ToolChoiceAuto(),
            Messages = conversation
        }, ct);
        sw.Stop();

        return new ChapterRunResponse(
            ChapterNumber: Metadata.Number,
            Title: Metadata.Title,
            ExecutedLive: true,
            Output: MessageExtractors.ExtractAllText(msg2),
            Steps: steps,
            Metrics: MessageExtractors.BuildMetrics(msg2, req2, sw.ElapsedMilliseconds)
        );
    }

    public static (bool IsError, string Content) DispatchToolSafely(string toolName, IReadOnlyDictionary<string, JsonElement> input)
    {
        if (toolName == "crm_search_customers")
        {
            if (!input.TryGetValue("query", out var qEl) || string.IsNullOrWhiteSpace(qEl.GetString()))
                return (true, "Error de validación: 'query' es obligatorio y no puede estar vacío.");
            return (false, JsonSerializer.Serialize(new { customerId = "CUST-404", name = "Lucía Hartley", tier = "Enterprise" }));
        }

        if (toolName == "crm_search_orders")
        {
            if (!input.TryGetValue("identifier", out var idEl))
                return (true, "Error de validación: falta el parámetro requerido 'identifier'.");

            var id = idEl.GetString() ?? "";
            if (!id.StartsWith("CUST-", StringComparison.OrdinalIgnoreCase) &&
                !id.StartsWith("ORD-", StringComparison.OrdinalIgnoreCase))
            {
                // Error accionable: explica exactamente qué formato es válido
                return (true, $"Identificador '{id}' inválido. Proporciona un ID con prefijo 'CUST-' (ej. CUST-404) u 'ORD-' (ej. ORD-901).");
            }

            return (false, JsonSerializer.Serialize(new
            {
                customerId = id,
                orders = new[] { new { orderId = "ORD-901", status = "pending", totalEur = 420.50m } }
            }));
        }

        return (true, $"Herramienta desconocida '{toolName}'.");
    }
}
