# Chapter 8: Cost Follows What You Resend, Not What You Ask

- **Domain 5 — Model Selection and Optimization (12%)** · Skill `5.3 Cost Diagnosis and Optimization`

## Key Concepts
1. **Carried Cost**: over an $N$-turn conversation, cost scales quadratically because every turn resends the entire conversation history.
2. **Four rates**: input (`1x`), output (`~5x`), cache write (`1.25x` 5m / `2x` 1h), cache read (`0.1x`). These stack with the 50% Batches discount.
3. **Prefix order**: `tools` → `system` → `messages`. Changing any block invalidates the cache from that point onward.
4. **Breakpoint rules**: maximum 4 breakpoints per request, 20-block *lookback* window, and per-model minimum token thresholds (if below threshold, both cache counters report `0` with no error).
5. **Attribution before optimization**: deduplicate parallel calls with the same ID and inspect per-model breakdowns in subagent trees.

## What `Chapter08Example.cs` Does
- Projects monthly cost upfront using the chapter's 5 input quantities.
- Places `CacheControlEphemeral` at the end of the stable `System` prefix (keeping the variable timestamp in the `user` turn) and executes 2 consecutive calls to observe `CacheCreationInputTokens` followed by `CacheReadInputTokens`.
