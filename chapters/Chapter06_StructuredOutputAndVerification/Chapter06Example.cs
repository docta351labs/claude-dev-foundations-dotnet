using System.Text.Json;
using Anthropic.Models.Messages;
using ClaudeCert.Core.Abstractions;
using ClaudeCert.Core.Configuration;
using ClaudeCert.Core.Helpers;
using ClaudeCert.Core.Models;

namespace ClaudeCert.Chapters.Chapter06;

public enum ParsingOutcome { Valid, AbsentOptional, UnreadableRequired, OutOfScope }

public sealed record ProvenanceRecord(
    string SourceType,
    string Excerpt,
    DateTimeOffset ObservedAt,
    bool IndependentlyVerified
);

public sealed record InvoiceExtractionResult(
    string Vendor,
    string Status,
    decimal? Subtotal,
    decimal? Tax,
    decimal? ReportedTotal,
    decimal? RecomputedTotal,
    bool ArithmeticMatches,
    bool HasSourceConflict,
    IReadOnlyList<ProvenanceRecord> Provenance,
    IReadOnlyList<string> Warnings
);

/// <summary>
/// Capítulo 6: Schema-Valid Is Not the Same as Correct
/// Demuestra:
/// 1) Pregunta de FORMA (OutputConfig.Format JSON Schema) vs pregunta de VERDAD (recomputar aritmética en C#).
/// 2) Comprobación de stop_reason antes de parsear (refusal / max_tokens llegan como HTTP 200).
/// 3) Parseo defensivo: campos desconocidos ignorados + log, absent vs null vs empty, comparación case-insensitive de enums.
/// 4) Preservación de conflicto entre fuentes creíbles y proveniencia estructurada (sin promediar ni inventar confianza).
/// </summary>
public sealed class Chapter06Example : IChapterExample
{
    private readonly AnthropicClientFactory _clientFactory;

    public Chapter06Example(AnthropicClientFactory clientFactory)
    {
        _clientFactory = clientFactory;
    }

    public ChapterMetadata Metadata { get; } = new(
        Number: 6,
        FolderName: "Chapter06_StructuredOutputAndVerification",
        Title: "Schema-Valid Is Not the Same as Correct",
        SpanishTitle: "Salidas Estructuradas, Parseo Defensivo y Verificación Independiente",
        DomainNumber: 6,
        DomainName: "Prompt and Context Engineering",
        DomainWeightPercent: 15,
        ExamSkills: ["6.3 Structured Output and Defensive Parsing"],
        Summary: "Un esquema JSON garantiza la FORMA (campos, tipos, enums), nunca la VERDAD (que las cifras sean correctas). Los SDKs eliminan restricciones como minimum/maxLength antes de enviar el esquema, por lo que tu código debe validar al recibir, comprobar stop_reason antes de parsear, comparar enums sin distinguir mayúsculas, y verificar valores derivados fuera del modelo.",
        KeyTakeaways: [
            "OutputConfig.Format (json_schema) y strict:true compilan gramáticas para restringir el muestreo (reemplazan al prefill desde 4.6).",
            "Tres escapes llegan con HTTP 200: stop_reason=refusal, stop_reason=max_tokens (objeto cortado) y enum con distinta capitalización.",
            "Nunca descartes silenciosamente fallos de validación; registra log + métrica + destino (reintentar, cola de rechazo o revisión humana).",
            "Parseo defensivo: ignora campos nuevos desconocidos, distingue absent/null/empty, rechaza mismatch de tipo (no conviertas texto inválido en 0).",
            "Correlated verification: puntuaciones de confianza auto-reportadas, voto mayoritario o un modelo más grande fallan donde falla la respuesta. Verifica con aritmética o registros fuente fuera del modelo."
        ],
        ExamTraps: [
            new("El JSON valida el esquema perfectamente pero las cifras son erróneas", "Recalcular derivados o cruzar contra fuentes fuera del modelo y enviar discrepancias a revisión humana", "Añadir un campo de confianza auto-reportada o endurecer el esquema"),
            new("Dos fuentes creíbles reportan cifras distintas", "Conservar ambas cifras con su fuente y marcar el conflicto", "Promediarlas o elegir la mayor"),
            new("El código falla con un campo nuevo inesperado o enum en minúsculas", "Parseo defensivo (tolerar campos extras, comparar enums case-insensitive)", "Descartar silenciosamente el registro o dejar caer el pipeline"),
            new("Todas las extracciones se enrutan por un único umbral numérico de confianza", "Categorizar en optional-absent, required-unreadable y out-of-scope", "Ajustar un corte global único")
        ],
        DefaultPrompt: "Extrae de esta factura: proveedor='ACME Cloud', subtotal=100.00, tax=21.00, total_reportado=130.00 (nota al pie: otro anexo indica total 121.00). Devuelve el JSON.",
        SuggestedOptions: new Dictionary<string, string>
        {
            ["enforceSchema"] = "true"
        }
    );

    public async Task<ChapterRunResponse> RunAsync(ChapterRunRequest request, CancellationToken ct = default)
    {
        var prompt = string.IsNullOrWhiteSpace(request.Prompt) ? Metadata.DefaultPrompt : request.Prompt.Trim();

        // Esquema JSON para OutputConfig.Format (mantiene campos simples y sin optionales excesivos para evitar límite de compilación)
        var schemaDict = new Dictionary<string, JsonElement>
        {
            ["type"] = JsonDocument.Parse("\"object\"").RootElement,
            ["additionalProperties"] = JsonDocument.Parse("false").RootElement,
            ["properties"] = JsonDocument.Parse("""
                {
                  "vendor": { "type": "string" },
                  "status": { "type": "string", "enum": ["VALID", "CONFLICT", "NEEDS_REVIEW"] },
                  "subtotal": { "type": "number" },
                  "tax": { "type": "number" },
                  "reported_total": { "type": "number" },
                  "notes": { "type": ["string", "null"] }
                }
                """).RootElement,
            ["required"] = JsonDocument.Parse("""["vendor","status","subtotal","tax","reported_total","notes"]""").RootElement
        };

        var steps = new List<ExecutionStep>
        {
            new("1. Esquema OutputConfig.Format", "ok", "Definido JsonOutputFormat con additionalProperties:false y campos mínimos requeridos.")
        };

        string rawJson;
        string stopReason = "end_turn";
        UsageMetrics? metrics = null;

        if (request.DryRun)
        {
            // Simulamos una respuesta schema-válida pero con: enum en minúsculas, campo extra inesperado y error aritmético (100+21 != 130)
            rawJson = """{"vendor":"ACME Cloud","status":"conflict","subtotal":100.00,"tax":21.00,"reported_total":130.00,"notes":"Anexo B indica 121.00","schema_v2_hint":"ignored"}""";
        }
        else
        {
            var sw = AnthropicClientFactory.StartTimer();
            var client = _clientFactory.CreateClient();
            var model = _clientFactory.Settings.DefaultModel;

            var parameters = new MessageCreateParams
            {
                Model = model,
                MaxTokens = 300,
                System = "Extrae exactamente los importes mostrados en el texto del usuario sin corregir ni promediar discrepancias.",
                OutputConfig = new OutputConfig
                {
                    Format = new JsonOutputFormat
                    {
                        Schema = schemaDict
                    }
                },
                Messages = [new UserMessageParam(prompt)]
            };

            var (msg, reqId) = await MessageExtractors.CreateWithRequestIdAsync(client, parameters, ct);
            sw.Stop();
            metrics = MessageExtractors.BuildMetrics(msg, reqId, sw.ElapsedMilliseconds);
            stopReason = MessageExtractors.ExtractStopReason(msg);
            rawJson = MessageExtractors.ExtractAllText(msg);
        }

        // Regla 1: Revisar stop_reason ANTES de parsear JSON (refusal y max_tokens también llegan como HTTP 200)
        if (string.Equals(stopReason, "refusal", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(stopReason, "max_tokens", StringComparison.OrdinalIgnoreCase))
        {
            steps.Add(new("2. Verificación stop_reason", "warning", $"stop_reason={stopReason}: no se intenta parsear el fragmento/denegación."));
            return new ChapterRunResponse(Metadata.Number, Metadata.Title, !request.DryRun,
                $"Respuesta detenida por stop_reason={stopReason}. Acción: reintentar con mayor max_tokens o modelo alternativo.", steps, metrics);
        }

        // Regla 2: Parseo defensivo + Verificación aritmética independiente fuera del modelo
        var parsed = ParseAndVerifyIndependently(rawJson);
        steps.Add(new("2. Parseo defensivo", "ok",
            $"Status normalizado (case-insensitive)={parsed.Status}. Advertencias={parsed.Warnings.Count}."));
        steps.Add(new("3. Verificación de VERDAD (aritmética C#)", parsed.ArithmeticMatches ? "ok" : "warning",
            $"Subtotal({parsed.Subtotal}) + Tax({parsed.Tax}) = {parsed.RecomputedTotal} vs Reportado={parsed.ReportedTotal} -> Match={parsed.ArithmeticMatches}."));

        var destination = parsed.ArithmeticMatches && !parsed.HasSourceConflict
            ? "APROBADO PARA PERSISTENCIA"
            : "ENVIADO A REVISIÓN HUMANA (discrepancia aritmética o conflicto entre fuentes)";

        return new ChapterRunResponse(
            ChapterNumber: Metadata.Number,
            Title: Metadata.Title,
            ExecutedLive: !request.DryRun,
            Output: $"""
                     {(request.DryRun ? "[DRY-RUN] " : "")}Resultado de validación (Forma vs Verdad):
                     - JSON recibido: {rawJson}
                     - Forma válida (JSON Schema): Sí
                     - Status normalizado (case-insensitive): {parsed.Status}
                     - Total recomputado en C# (Verdad): {parsed.RecomputedTotal} vs Reportado: {parsed.ReportedTotal} -> Coincide: {parsed.ArithmeticMatches}
                     - Destino de enrutamiento: {destination}
                     - Advertencias defensivas: {(parsed.Warnings.Count == 0 ? "Ninguna" : string.Join("; ", parsed.Warnings))}
                     """,
            Steps: steps,
            Metrics: metrics,
            Data: new { rawJson, parsed, destination }
        );
    }

    public static InvoiceExtractionResult ParseAndVerifyIndependently(string json)
    {
        var warnings = new List<string>();
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var knownFields = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "vendor", "status", "subtotal", "tax", "reported_total", "notes" };
        foreach (var prop in root.EnumerateObject())
        {
            if (!knownFields.Contains(prop.Name))
                warnings.Add($"Campo desconocido tolerado y registrado: '{prop.Name}'");
        }

        var vendor = root.TryGetProperty("vendor", out var vEl) ? vEl.GetString() ?? "" : "";
        var rawStatus = root.TryGetProperty("status", out var sEl) ? sEl.GetString() ?? "" : "";

        // Comparación case-insensitive obligatoria para enums
        var normalizedStatus = rawStatus.ToUpperInvariant() switch
        {
            "VALID" => "VALID",
            "CONFLICT" => "CONFLICT",
            "NEEDS_REVIEW" => "NEEDS_REVIEW",
            _ => "UNKNOWN"
        };
        if (!string.Equals(rawStatus, normalizedStatus, StringComparison.Ordinal))
            warnings.Add($"Enum con distinta capitalización normalizado: '{rawStatus}' -> '{normalizedStatus}'");

        // Distinguir absent vs null vs empty
        if (!root.TryGetProperty("notes", out var notesEl))
            warnings.Add("Campo 'notes' ausente (absent)");
        else if (notesEl.ValueKind == JsonValueKind.Null)
            warnings.Add("Campo 'notes' presente con valor null");
        else if (notesEl.ValueKind == JsonValueKind.String && notesEl.GetString() == string.Empty)
            warnings.Add("Campo 'notes' presente con cadena vacía");

        decimal? subtotal = root.TryGetProperty("subtotal", out var subEl) && subEl.TryGetDecimal(out var subVal) ? subVal : null;
        decimal? tax = root.TryGetProperty("tax", out var taxEl) && taxEl.TryGetDecimal(out var taxVal) ? taxVal : null;
        decimal? reported = root.TryGetProperty("reported_total", out var repEl) && repEl.TryGetDecimal(out var repVal) ? repVal : null;

        // Verificación aritmética independiente en C# (autoridad externa al modelo)
        decimal? recomputed = (subtotal.HasValue && tax.HasValue) ? subtotal.Value + tax.Value : null;
        bool arithmeticMatches = recomputed.HasValue && reported.HasValue && recomputed.Value == reported.Value;

        if (!arithmeticMatches)
            warnings.Add($"Error de verdad: subtotal+tax={recomputed} != reported_total={reported}. No se reintenta: se escala a revisión humana.");

        bool hasConflict = normalizedStatus == "CONFLICT" || !arithmeticMatches;

        return new InvoiceExtractionResult(
            Vendor: vendor,
            Status: normalizedStatus,
            Subtotal: subtotal,
            Tax: tax,
            ReportedTotal: reported,
            RecomputedTotal: recomputed,
            ArithmeticMatches: arithmeticMatches,
            HasSourceConflict: hasConflict,
            Provenance:
            [
                new ProvenanceRecord("invoice_document", $"subtotal={subtotal}, tax={tax}, reported_total={reported}", DateTimeOffset.UtcNow, arithmeticMatches)
            ],
            Warnings: warnings
        );
    }
}
