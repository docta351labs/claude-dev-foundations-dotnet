using System.Text.Json;
using Anthropic.Models.Messages;
using ClaudeCert.Core.Abstractions;
using ClaudeCert.Core.Configuration;
using ClaudeCert.Core.Helpers;
using ClaudeCert.Core.Models;

namespace ClaudeCert.Chapters.Chapter01;

/// <summary>
/// Capítulo 1: What This Exam Tests That an Interview Does Not
/// Demuestra:
/// 1) Variabilidad por muestreo entre dos ejecuciones idénticas (sin determinismo absoluto)
///    y tolerancia en la aplicación (validación + reintento).
/// 2) Comparación Zero-shot vs Multi-shot (ejemplos en el prompt para adherencia de formato).
/// 3) Conteo de tokens en input, output y reasoning (effort).
/// </summary>
public sealed class Chapter01Example : IChapterExample
{
    private readonly AnthropicClientFactory _clientFactory;

    public Chapter01Example(AnthropicClientFactory clientFactory)
    {
        _clientFactory = clientFactory;
    }

    public ChapterMetadata Metadata { get; } = new(
        Number: 1,
        FolderName: "Chapter01_GenerationMechanics",
        Title: "What This Exam Tests That an Interview Does Not",
        SpanishTitle: "Mecánica de Generación, Tokens, Ventana y Opciones de Modelo",
        DomainNumber: 5,
        DomainName: "Model Selection and Optimization",
        DomainWeightPercent: 12,
        ExamSkills: ["5.1 Generation Mechanics and Model Options"],
        Summary: "Un token (~3.5 caracteres en inglés) es la unidad de facturación, de ventana de contexto y de gasto en razonamiento. Cada token se muestrea, por lo que dos llamadas idénticas pueden variar en redacción incluso con temperature=0; el sistema debe validar/reintentar, no tratarlo como bug. Model, Thinking y Effort son tres controles independientes.",
        KeyTakeaways: [
            "Dos llamadas idénticas pueden devolver respuestas distintas incluso con temperature=0: la aplicación absorbe esto con validación y reintentos.",
            "Temperature selecciona tokens (no amplía capacidad); Context Window retiene material (no controla redacción). El deterioro al llenarse es 'context rot'.",
            "Model (nivel de capacidad), Thinking / Adaptive Thinking (razonamiento previo) y Effort (cuántos tokens de razonamiento) son independientes.",
            "Cambiar thinking por petición invalida el prompt caching sobre prefijos estables.",
            "Cuando ya existen ejemplos etiquetados, multi-shot en el prompt es el mecanismo más barato y directo (no entrenar un modelo)."
        ],
        ExamTraps: [
            new("Dos peticiones idénticas devuelven texto diferente", "Nombrar el muestreo (sampling) y aplicar validación/reintentos en la app", "Abrir bug de construcción de petición o culpar al balanceador"),
            new("Un documento largo no cabe en el contexto", "Ajustar capacidad (dividir con estado explícito o usar ventana adecuada)", "Subir temperature o aumentar max_tokens"),
            new("Ya existen 5 ejemplos etiquetados del formato exacto deseado", "Incluirlos como ejemplos multi-shot en el prompt", "Entrenar un modelo custom o guardarlos en una BD que el modelo no lee"),
            new("Se activa thinking solo en algunas peticiones sobre un prefijo cacheado", "Mantener configuración uniforme o separar prefijos para no invalidar caché", "Asumir que thinking no afecta la clave de caché")
        ],
        DefaultPrompt: "Clasifica este ticket: 'El cobro #9921 aparece duplicado en mi factura de diciembre'. Devuelve etiqueta y prioridad.",
        SuggestedOptions: new Dictionary<string, string>
        {
            ["mode"] = "multi-shot",
            ["effort"] = "low"
        }
    );

    public async Task<ChapterRunResponse> RunAsync(ChapterRunRequest request, CancellationToken ct = default)
    {
        var prompt = string.IsNullOrWhiteSpace(request.Prompt) ? Metadata.DefaultPrompt : request.Prompt.Trim();
        var mode = request.Options?.GetValueOrDefault("mode") ?? "multi-shot";
        var effortValue = (request.Options?.GetValueOrDefault("effort") ?? "low").ToLowerInvariant();
        var effort = effortValue switch
        {
            "medium" => Effort.Medium,
            "high" => Effort.High,
            _ => Effort.Low
        };

        // Multi-shot vs Zero-shot: los ejemplos etiquetados van directo en el prompt
        var systemInstruction = mode == "zero-shot"
            ? "Clasifica el ticket del usuario en una sola línea JSON con las claves: category, priority."
            : """
              Clasifica el ticket del usuario devolviendo EXCLUSIVAMENTE una línea JSON válida con las claves: category, priority.
              Valores permitidos -> category: [BILLING, ACCESS, BUG, OTHER]; priority: [P1, P2, P3].

              <examples>
              <example>
              Input: No puedo iniciar sesión tras cambiar mi contraseña.
              Output: {"category":"ACCESS","priority":"P2"}
              </example>
              <example>
              Input: La API devuelve 500 en producción para todos los clientes.
              Output: {"category":"BUG","priority":"P1"}
              </example>
              </examples>
              """;

        var steps = new List<ExecutionStep>
        {
            new("1. Diseño del prompt", "ok", $"Modo seleccionado: {mode}. (~{Math.Ceiling(systemInstruction.Length / 3.5)} tokens estimados en system a 3.5 chars/token)."),
            new("2. Diales independientes", "ok", $"Model={_clientFactory.Settings.DefaultModel}, Effort={effortValue}, MaxTokens=256 (capacidad != muestreo).")
        };

        if (request.DryRun)
        {
            var simulatedA = """{"category":"BILLING","priority":"P2"}""";
            var simulatedB = """{"category": "BILLING", "priority": "P2"}""";
            var validA = ValidateClassificationJson(simulatedA);
            var validB = ValidateClassificationJson(simulatedB);

            steps.Add(new("3. Tolerancia a variación de muestreo", "ok",
                $"Run A valid={validA}, Run B valid={validB}. Aunque los espacios varían por sampling, el validador de la app absorbe la diferencia."));

            return new ChapterRunResponse(
                ChapterNumber: Metadata.Number,
                Title: Metadata.Title,
                ExecutedLive: false,
                Output: $"""
                         [DRY-RUN] Simulación Capítulo 1 ({mode}, effort={effortValue})
                         System Prompt (~{Math.Ceiling(systemInstruction.Length / 3.5)} tokens est.):
                         {systemInstruction}

                         Demostración de variabilidad (mismo request, dos muestreos):
                         - Ejecución 1: {simulatedA} -> Válido: {validA}
                         - Ejecución 2: {simulatedB} -> Válido: {validB}
                         Conclusión: la aplicación valida el contrato JSON en lugar de esperar determinismo byte-a-byte.
                         """,
                Steps: steps,
                Data: new { mode, effort = effortValue, run1 = simulatedA, run2 = simulatedB, valid1 = validA, valid2 = validB }
            );
        }

        var sw = AnthropicClientFactory.StartTimer();
        var client = _clientFactory.CreateClient();
        var model = _clientFactory.Settings.DefaultModel;

        var parameters = new MessageCreateParams
        {
            Model = model,
            MaxTokens = 256,
            System = systemInstruction,
            OutputConfig = new OutputConfig { Effort = effort },
            Messages = [new UserMessageParam(prompt)]
        };

        // Ejecutamos dos veces la MISMA petición para ilustrar muestreo y validación aplicativa
        var (msg1, reqId1) = await MessageExtractors.CreateWithRequestIdAsync(client, parameters, ct);
        var (msg2, reqId2) = await MessageExtractors.CreateWithRequestIdAsync(client, parameters, ct);
        sw.Stop();

        var text1 = MessageExtractors.ExtractAllText(msg1).Trim();
        var text2 = MessageExtractors.ExtractAllText(msg2).Trim();
        var ok1 = ValidateClassificationJson(text1);
        var ok2 = ValidateClassificationJson(text2);

        steps.Add(new("3. Llamada doble idéntica al SDK oficial", "ok",
            $"Run 1 (req={reqId1}): valid={ok1} | Run 2 (req={reqId2}): valid={ok2} | Byte-equal={text1 == text2}"));

        var combinedMetrics = new UsageMetrics(
            Model: model,
            InputTokens: msg1.Usage.InputTokens + msg2.Usage.InputTokens,
            OutputTokens: msg1.Usage.OutputTokens + msg2.Usage.OutputTokens,
            CacheCreationInputTokens: 0,
            CacheReadInputTokens: 0,
            StopReason: MessageExtractors.ExtractStopReason(msg1),
            RequestId: $"{reqId1} / {reqId2}",
            LatencyMs: sw.ElapsedMilliseconds,
            EstimatedCostUsd: AnthropicClientFactory.EstimateCostUsd(
                model,
                msg1.Usage.InputTokens + msg2.Usage.InputTokens,
                msg1.Usage.OutputTokens + msg2.Usage.OutputTokens)
        );

        var output = $"""
                     Ejecución 1 (RequestId={reqId1}, ValidJson={ok1}):
                     {text1}

                     Ejecución 2 (RequestId={reqId2}, ValidJson={ok2}):
                     {text2}

                     ¿Fueron idénticas byte a byte? {text1 == text2}
                     Ambas pasan el validador de esquema de la aplicación: {ok1 && ok2}
                     """;

        return new ChapterRunResponse(
            ChapterNumber: Metadata.Number,
            Title: Metadata.Title,
            ExecutedLive: true,
            Output: output,
            Steps: steps,
            Metrics: combinedMetrics,
            Data: new { mode, effort = effortValue, byteIdentical = text1 == text2, valid1 = ok1, valid2 = ok2 }
        );
    }

    public static bool ValidateClassificationJson(string raw)
    {
        try
        {
            var trimmed = raw.Trim();
            if (trimmed.StartsWith("```"))
            {
                var firstNewline = trimmed.IndexOf('\n');
                var lastFence = trimmed.LastIndexOf("```", StringComparison.Ordinal);
                if (firstNewline > 0 && lastFence > firstNewline)
                    trimmed = trimmed[(firstNewline + 1)..lastFence].Trim();
            }

            using var doc = JsonDocument.Parse(trimmed);
            var root = doc.RootElement;
            return root.TryGetProperty("category", out var cat) && !string.IsNullOrWhiteSpace(cat.GetString()) &&
                   root.TryGetProperty("priority", out var pri) && !string.IsNullOrWhiteSpace(pri.GetString());
        }
        catch
        {
            return false;
        }
    }
}
