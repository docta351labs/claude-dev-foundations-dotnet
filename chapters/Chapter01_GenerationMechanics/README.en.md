# Chapter 1: What This Exam Tests That an Interview Does Not

- **Domain 5 — Model Selection and Optimization (12%)** · Skill `5.1 Generation Mechanics and Model Options`

## Key Concepts
1. **One token (~3.5 English characters)** measures billed input, generated output, and hidden reasoning (`thinking`) tokens.
2. **Non-deterministic sampling**: two identical calls can return different wording even with `temperature = 0`. This is not a bug; applications absorb it by validating outputs and retrying when the contract fails.
3. **Capacity vs. Selection**: `temperature` selects tokens; the context window defines how much fits (subject to progressive degradation known as *context rot*).
4. **Independent dials**: `Model` (capability), `Thinking` / `Adaptive Thinking` (reasoning), `Effort` (reasoning depth with no beta header), and `Fast Mode` (tokens/sec speed at a premium rate). Toggling `thinking` across requests invalidates *prompt caching*.
5. **Zero-shot, One-shot, Multi-shot**: if you already have labeled examples of the expected format, including them in the prompt is the fastest and cheapest solution before custom training or extra infrastructure.

## What `Chapter01Example.cs` Does
- Builds a `MessageCreateParams` request using the official `Anthropic` SDK with `OutputConfig { Effort = ... }` and `multi-shot` examples in `System`.
- Sends the **same request twice** (`CreateWithRequestIdAsync`) to compare whether responses match byte-for-byte and validates them with `ValidateClassificationJson` in the application layer.
