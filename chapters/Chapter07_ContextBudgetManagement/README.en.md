# Chapter 7: The Window Is a Budget, and Everything Competes

- **Domain 6 — Prompt and Context Engineering (15%)** · Skill `6.1 Context Management for Long-Running Sessions`

## Key Concepts
1. **One attention budget**: `System`, tool definitions, conversation history, images, PDFs, `tool_results`, and output all compete for the same budget.
2. **Bloat vs. Drift**: *bloat* spikes costs or triggers `400`; *drift* silently degrades decisions without any error. Widening the window does not fix *drift*.
3. **Three levers**:
   - **Context Clearing**: strips old `tool_results` leaving a *placeholder* (guarded by `keep` and `exclude_tools`).
   - **Compaction**: summarizes older history; requires an extra sampling pass and is lossy → keep critical rules in `System`.
   - **Subagent Isolation**: exploratory work stays inside the child agent's context and only its final answer returns.

## What `Chapter07Example.cs` Does
- Clears *spent context* while preserving `exclude_tools` and the latest `N` results.
- Measures exact input token savings at zero inference cost using `client.Messages.CountTokens(...)`.
