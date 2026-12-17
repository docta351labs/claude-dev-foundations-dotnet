# Chapter 5: Instruction Placement Is a Trust Decision

- **Domain 6 — Prompt and Context Engineering (15%)** · Skill `6.2 Prompt Revision`

## Key Concepts
1. **Placement Sort**: place each text block based on **duration** (always vs. single request) and **authorship** (you vs. user vs. third party).
2. **Three destinations**:
   - `System`: persistent rules, output contract, untrusted-data policy, and `<examples>`.
   - `User turn`: user-supplied documents wrapped in `<document><source><document_content>` placed above the prompt.
   - `tool_result`: third-party content **serialized as JSON** (never in `System`, and never put your own instructions inside `tool_result`).
3. **Verifiable rules**: phrase rules positively with motivation/reasons, avoid aggressive all-caps, and avoid assistant-turn *prefill* (`400` error on 4.6+).

## What `Chapter05Example.cs` Does
- Strictly separates rules into `System`, the contract inside `<document>` at the top of the `user` turn, and a third-party email containing an injection payload serialized via `JsonSerializer` inside `ToolResultBlockParam`.
