# Chapter 25: Grounding and Source Citation (`6.4`)

- **Domain 6**: Prompt and Context Engineering (`15%`)
- **Skill**: `6.4 Grounding and Source Citation`

## What the Code Demonstrates (`Chapter25Example.cs`)
1. **Full grounding**: explicitly restricted to supplied documents + explicit permission to decline (*"Not stated in the sources"*) + verifiable citations.
2. **Native SDK with `DocumentBlockParam`**:
   - `PlainTextSource` (0-indexed character spans `[start, end)`) and `ContentBlockSource` (0-indexed content blocks).
   - `Citations = new CitationsConfigParam { Enabled = true }` with citable metadata placed in `Context` (`Title` is not citable).
3. **Citations + JSON Schema incompatibility**:
   - Sending `Citations` + `OutputConfig.Format` returns **HTTP 400**.
   - Asking for JSON in prose silently disables citations; the single-call workaround uses line-by-line `field: value` output validated alongside citation count (`ParseKeyValueLinesWithCitationCheck`).
4. **Search results in tools and billing**:
   - `SearchResultBlockParam` in `tool_result` cannot be mixed with other block types; empty searches should return `"No results found."` plain text with `IsError = false`.
   - `cited_text` does not count toward `output_tokens` or subsequent turns' `input_tokens`.
