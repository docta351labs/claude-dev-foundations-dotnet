# Chapter 17: Building on a Model-Shaped Dependency (`2.3`, `2.4` supporting)

- **Domain 2**: Applications and Integration (`20%`)
- **Supporting Skills**: `2.3` and `2.4`

## What the Code Demonstrates (`Chapter17Example.cs`)
1. **Five properties of an LLM as a dependency**:
   - Non-deterministic, billed per call, provider retirement schedule, capable of failing on HTTP 200 (`refusal`, `max_tokens`), and specified in prose.
2. **Open enum switching**:
   - `HandleStopReasonOpenSwitch` handles known values explicitly and includes a safe `_` fallback arm for future server enum values (such as `model_context_window_exceeded`).
3. **Bounded concurrency and traceability**:
   - Fan-out bounded via `SemaphoreSlim`, passing `Metadata.UserID` / `correlationId` and `idempotencyKey`.
4. **SDLC and CI hygiene**:
   - Version prompt + model + schema + evals together; separate refactor commits from behavior-change commits; use **scored evals + schema contract checks + token regression gates** in CI—never exact string matching or automated live prompt rewriting.
