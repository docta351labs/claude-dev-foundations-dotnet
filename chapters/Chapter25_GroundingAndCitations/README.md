# Capítulo 25: Grounding y citación de fuentes (`6.4`)

- **Dominio 6**: Prompt and Context Engineering (`15%`)
- **Skill**: `6.4 Grounding and Source Citation`

## Qué demuestra el código (`Chapter25Example.cs`)
1. **Grounding completo**: restricción explícita a documentos enviados + permiso explícito de declinar (*"No consta en las fuentes"*) + citas verificables.
2. **SDK nativo con `DocumentBlockParam`**:
   - `PlainTextSource` (índices de carácter 0-based `[start, end)`) y `ContentBlockSource` (bloques 0-based).
   - `Citations = new CitationsConfigParam { Enabled = true }` y metadatos citables en `Context` (`Title` no es citable).
3. **Incompatibilidad Citations + JSON Schema**:
   - Enviar `Citations` + `OutputConfig.Format` provoca **HTTP 400**.
   - Pedir JSON en prosa apaga las citas; la solución en 1 llamada es formato `campo: valor` línea a línea validado junto al conteo de citas (`ParseKeyValueLinesWithCitationCheck`).
4. **Search results en herramientas y costes**:
   - `SearchResultBlockParam` en `tool_result` no se mezcla con otros tipos; búsqueda vacía devuelve `"No results found."` en texto plano sin error.
   - `cited_text` no consume `output_tokens` ni `input_tokens` en turnos futuros.
