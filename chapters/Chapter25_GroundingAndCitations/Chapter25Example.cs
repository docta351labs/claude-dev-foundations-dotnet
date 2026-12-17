using System.Text.RegularExpressions;
using Anthropic.Models.Messages;
using ClaudeCert.Core.Abstractions;
using ClaudeCert.Core.Configuration;
using ClaudeCert.Core.Helpers;
using ClaudeCert.Core.Models;

namespace ClaudeCert.Chapters.Chapter25;

public sealed record ExtractedCitation(
    string CitedText,
    string LocationKind,
    int SourceIndex,
    long StartIndex,
    long EndIndex
);

public sealed record GroundedFieldParseResult(
    bool Valid,
    IReadOnlyDictionary<string, string> Fields,
    IReadOnlyList<string> Errors
);

/// <summary>
/// Capítulo 25: Grounding and Source Citation
/// Demuestra:
/// 1) Respuesta grounded = restringida a documentos aportados + trazable + permiso explícito de declinar ('No consta en las fuentes').
/// 2) Uso real del SDK con DocumentBlockParam (PlainTextSource / ContentBlockSource + CitationsConfigParam { Enabled = true } + Context).
/// 3) Reglas críticas de API:
///    - Citations + output_config.format son INCOMPATIBLES (devuelve HTTP 400).
///    - Pedir JSON por texto silenciosamente omite citas -> usa formato 'campo: valor' una línea por campo y valida cada campo + >=1 cita.
///    - No se pueden citar imágenes; el campo 'title' no es citable (los metadatos citables van en 'context').
///    - SearchResultBlockParam en tool_result no puede mezclarse con otros bloques; búsqueda vacía devuelve texto "No results found." (no error).
///    - cited_text NO cuenta como tokens de salida ni de entrada en turnos posteriores.
/// </summary>
public sealed class Chapter25Example : IChapterExample
{
    private readonly AnthropicClientFactory _clientFactory;

    public Chapter25Example(AnthropicClientFactory clientFactory)
    {
        _clientFactory = clientFactory;
    }

    public ChapterMetadata Metadata { get; } = new(
        Number: 25,
        FolderName: "Chapter25_GroundingAndCitations",
        Title: "Grounding and Source Citation",
        SpanishTitle: "Grounding, Citaciones Nativo API (DocumentBlockParam) y Workaround Structured",
        DomainNumber: 6,
        DomainName: "Prompt and Context Engineering",
        DomainWeightPercent: 15,
        ExamSkills: ["6.4 Grounding and Source Citation"],
        Summary: "Una respuesta grounded se restringe a los documentos aportados, permite declinar explícitamente si falta evidencia y adjunta citas trazables. En la API de Anthropic, Citations y OutputConfig.Format son incompatibles (HTTP 400) y pedir JSON por prosa apaga las citas; para ambos a la vez usa formato línea a línea ('campo: valor') o dos llamadas separadas.",
        KeyTakeaways: [
            "Citations activado en DocumentBlockParam (Citations = new CitationsConfigParam { Enabled = true }) es todo-o-nada por petición; no cita imágenes ni el campo Title (pon metadatos citables en Context).",
            "Chunking según origen: PDF=páginas 1-indexed [start, end), PlainText=caracteres 0-indexed [start, end), CustomContent=sin chunking automático (bloques 0-indexed).",
            "Citations + output_config.format devuelve HTTP 400; además pedir JSON en el prompt silencia las citas. Alternativa en una llamada: salida 'campo: valor' + parser que exige cita.",
            "cited_text de las citas devueltas NO cuenta para output_tokens ni para input_tokens en turnos futuros.",
            "search_result en tool_result no puede mezclarse con bloques de otro tipo; una búsqueda sin resultados debe devolver texto plano 'No results found.' sin IsError=true."
        ],
        ExamTraps: [
            new(
                "El equipo activa DocumentBlockParam con Citations.Enabled=true y en la misma llamada envía OutputConfig.Format = JsonOutputFormat.",
                "Separar en dos llamadas o usar formato estructurado por líneas ('campo: valor') con parser determinista: Citations + output_config.format devuelve HTTP 400.",
                "Intentar combinar JSON Schema estructurado nativo y citas nativas en la misma petición Messages."
            ),
            new(
                "El código guarda la fecha y autor únicamente en DocumentBlockParam.Title esperando que Claude pueda citar esos metadatos.",
                "Colocar los metadatos citables en DocumentBlockParam.Context o en el cuerpo del documento; Title no es citable.",
                "Asumir que Title entra en los spans citables de la API."
            )
        ],
        DefaultPrompt: "¿Cuál es el periodo de aviso de retiro de modelos y qué devuelve la combinación de Citations con OutputConfig?",
        SuggestedOptions: new Dictionary<string, string>
        {
            ["sourceMode"] = "plain_text"
        }
    );

    public async Task<ChapterRunResponse> RunAsync(ChapterRunRequest request, CancellationToken ct = default)
    {
        var prompt = string.IsNullOrWhiteSpace(request.Prompt) ? Metadata.DefaultPrompt : request.Prompt.Trim();
        var sourceMode = request.Options?.GetValueOrDefault("sourceMode") ?? "plain_text";

        const string policySourceText =
            "Política de Retiro de Modelos: Anthropic proporciona un aviso mínimo de 60 días antes de retirar un modelo de producción. " +
            "Las plataformas Bedrock y GCP Vertex gestionan calendarios independientes. " +
            "Regla de API: combinar Citations habilitadas con output_config.format devuelve HTTP 400 Bad Request.";

        var steps = new List<ExecutionStep>
        {
            new("1. Preparar DocumentBlockParam con Citations habilitadas", "ok",
                $"Modo={sourceMode} | Metadatos citables colocados en Context (Title no es citable)."),
            new("2. Formato compatible con citas (sin output_config.format)", "ok",
                "Solicitando salida línea a línea 'campo: valor' en lugar de JSON para preservar TextCitation en la respuesta.")
        };

        if (request.DryRun)
        {
            const string sampleLines =
                "aviso_retiro: 60 días mínimo en Anthropic API; Bedrock y Vertex tienen calendarios propios.\n" +
                "incompatibilidad_api: Citations + output_config.format devuelve HTTP 400.";

            var parsed = ParseKeyValueLinesWithCitationCheck(sampleLines, requiredFields: ["aviso_retiro", "incompatibilidad_api"], citationCount: 2);
            var simulatedCitations = new[]
            {
                new ExtractedCitation("aviso mínimo de 60 días", "char_location", 0, 56, 79),
                new ExtractedCitation("devuelve HTTP 400 Bad Request", "char_location", 0, 214, 243)
            };

            var output = $"""
                [DRY-RUN Capítulo 25 - Grounding y Citations]
                Respuesta línea a línea verificada (Valid={parsed.Valid}):
                {sampleLines}

                Citas simuladas (char_location 0-indexed [start, end)):
                - [{simulatedCitations[0].StartIndex}..{simulatedCitations[0].EndIndex}] "{simulatedCitations[0].CitedText}"
                - [{simulatedCitations[1].StartIndex}..{simulatedCitations[1].EndIndex}] "{simulatedCitations[1].CitedText}"
                Nota de facturación: cited_text NO consume output_tokens ni input_tokens de turnos siguientes.
                """;

            return new ChapterRunResponse(
                ChapterNumber: Metadata.Number,
                Title: Metadata.SpanishTitle,
                ExecutedLive: false,
                Output: output,
                Steps: steps,
                Data: new { parsed, simulatedCitations, sourceMode }
            );
        }

        var client = _clientFactory.CreateClient();
        var model = _clientFactory.Settings.FastModel;
        var timer = AnthropicClientFactory.StartTimer();

        DocumentBlockParam docBlock = sourceMode.Equals("content_block", StringComparison.OrdinalIgnoreCase)
            ? new DocumentBlockParam(new ContentBlockSource(new List<MessageContentBlockSourceContent>
            {
                new TextBlockParam("Anthropic proporciona un aviso mínimo de 60 días antes de retirar un modelo."),
                new TextBlockParam("Combinar Citations con output_config.format devuelve HTTP 400 Bad Request.")
            }))
            {
                Title = "Política Operativa CCDV-F",
                Context = "Documento oficial de referencia actualizado el 7 de diciembre de 2026.",
                Citations = new CitationsConfigParam { Enabled = true }
            }
            : new DocumentBlockParam(new PlainTextSource(policySourceText))
            {
                Title = "Política Operativa CCDV-F",
                Context = "Documento oficial de referencia actualizado el 7 de diciembre de 2026.",
                Citations = new CitationsConfigParam { Enabled = true }
            };

        // NUNCA añadir OutputConfig.Format aquí: causaría HTTP 400 con Citations habilitadas
        var userBlocks = new List<ContentBlockParam>
        {
            docBlock,
            new TextBlockParam(prompt)
        };

        var parameters = new MessageCreateParams
        {
            Model = model,
            MaxTokens = 450,
            System = "Responde SOLO usando el documento adjunto. Si no aparece la respuesta en el documento, responde exactamente 'No consta en las fuentes'. " +
                     "Devuelve la respuesta en dos líneas con formato exacto:\n" +
                     "aviso_retiro: <respuesta>\n" +
                     "incompatibilidad_api: <respuesta>\n" +
                     "No devuelvas JSON para no desactivar las citas.",
            Messages =
            [
                new UserMessageParam(userBlocks)
            ]
        };

        var (msg, requestId) = await MessageExtractors.CreateWithRequestIdAsync(client, parameters, ct);
        timer.Stop();

        var citations = ExtractCitations(msg);
        var fullText = MessageExtractors.ExtractAllText(msg);
        var parseCheck = ParseKeyValueLinesWithCitationCheck(fullText, ["aviso_retiro", "incompatibilidad_api"], citations.Count);

        var metrics = MessageExtractors.BuildMetrics(msg, requestId, timer.ElapsedMilliseconds);
        steps.Add(new("3. Citas nativas extraídas y verificadas", parseCheck.Valid ? "ok" : "warn",
            $"Citas={citations.Count} | ParseValid={parseCheck.Valid}"));

        var formattedOutput = citations.Count > 0
            ? $"{fullText}\n\n--- Citas trazables ({citations.Count}) ---\n" +
              string.Join("\n", citations.Select(c => $"- [{c.LocationKind} doc={c.SourceIndex} {c.StartIndex}..{c.EndIndex}] \"{c.CitedText}\""))
            : fullText;

        return new ChapterRunResponse(
            ChapterNumber: Metadata.Number,
            Title: Metadata.SpanishTitle,
            ExecutedLive: true,
            Output: formattedOutput,
            Steps: steps,
            Metrics: metrics,
            Data: new { parseCheck, citations, sourceMode }
        );
    }

    public static IReadOnlyList<ExtractedCitation> ExtractCitations(Message message)
    {
        var list = new List<ExtractedCitation>();
        foreach (var block in message.Content)
        {
            if (!block.TryPickText(out var textBlock) || textBlock.Citations is null)
                continue;

            foreach (var citation in textBlock.Citations)
            {
                if (citation.TryPickCitationCharLocation(out var ch))
                {
                    list.Add(new(ch.CitedText, "char_location", (int)ch.DocumentIndex, ch.StartCharIndex, ch.EndCharIndex));
                }
                else if (citation.TryPickCitationContentBlockLocation(out var cb))
                {
                    list.Add(new(cb.CitedText, "content_block_location", (int)cb.DocumentIndex, cb.StartBlockIndex, cb.EndBlockIndex));
                }
                else if (citation.TryPickCitationPageLocation(out var pg))
                {
                    list.Add(new(pg.CitedText, "page_location", (int)pg.DocumentIndex, pg.StartPageNumber, pg.EndPageNumber));
                }
                else if (citation.TryPickCitationsSearchResultLocation(out var sr))
                {
                    list.Add(new(sr.CitedText, "search_result_location", (int)sr.SearchResultIndex, sr.StartBlockIndex, sr.EndBlockIndex));
                }
            }
        }
        return list;
    }

    public static GroundedFieldParseResult ParseKeyValueLinesWithCitationCheck(
        string responseText,
        IEnumerable<string> requiredFields,
        int citationCount)
    {
        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var errors = new List<string>();

        foreach (var rawLine in responseText.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var m = Regex.Match(rawLine, @"^(?<k>[a-zA-Z0-9_]+)\s*:\s*(?<v>.+)$");
            if (m.Success)
            {
                fields[m.Groups["k"].Value] = m.Groups["v"].Value.Trim();
            }
        }

        foreach (var req in requiredFields)
        {
            if (!fields.TryGetValue(req, out var val) || string.IsNullOrWhiteSpace(val))
            {
                errors.Add($"Falta el campo requerido '{req}'.");
            }
        }

        if (citationCount < 1)
        {
            errors.Add("Se requiere al menos 1 cita trazable.");
        }

        return new GroundedFieldParseResult(errors.Count == 0, fields, errors);
    }
}
