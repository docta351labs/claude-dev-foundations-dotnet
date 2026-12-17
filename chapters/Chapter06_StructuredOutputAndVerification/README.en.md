# Chapter 6: Schema-Valid Is Not the Same as Correct

- **Domain 6 — Prompt and Context Engineering (15%)** · Skill `6.3 Structured Output and Defensive Parsing`

## Key Concepts
1. **Shape vs. Truth**: `OutputConfig.Format` (`json_schema`) guarantees fields and types match the grammar, but **does not verify that values are factually true**.
2. **HTTP 200 escapes**: check `stop_reason` (`refusal`, `max_tokens`) before parsing, and compare `enum` values **case-insensitively**.
3. **Validate on receipt**: SDKs strip constraints such as `minimum` or `maxLength` when sending the schema; your code must validate bounds and route failures explicitly (never discard silently).
4. **Defensive parsing**: tolerate unknown new fields by logging them, distinguish `missing` vs. `null` vs. `""`, and reject incompatible types (never coerce invalid text to `0`).
5. **Correlated verification**: model self-confidence scores or majority voting fail on the same errors. Verify arithmetic, totals, and sources **outside the model**.

## What `Chapter06Example.cs` Does
- Uses `OutputConfig { Format = new JsonOutputFormat { Schema = ... } }` with the official SDK.
- Runs `ParseAndVerifyIndependently` to recompute `subtotal + tax == reported_total` in C# and route mismatches to human review.
