# Chapter 13: The Loop, the Harness, and What You Stop Owning

- **Domain 1 — Agents and Workflows (17%)** · Skill `1.2 Agent SDK Construction and Hooks`

## Key Concepts
1. **The 5-step loop**: send history + tools → if no `tool_use`, finish → execute tools → return all tool results → check `MaxTurns` and `MaxBudgetUsd`.
2. **Result Subtypes**: `success`, `error_max_turns`, `error_max_budget_usd`, `error_during_execution`. Cost and usage arrive in **all** outcomes (including failures).
3. **Managed Agents vs. SDK**: *Managed Agents* stores stateful sessions on Anthropic servers (currently **not** covered by Zero Data Retention or HIPAA BAA).
4. **Hooks**: run in your own process (**0 tokens**). `PreToolUse` can deny before execution (`deny > defer > ask > allow`); `PostToolUse` only audits or transforms already-produced results.

## What `Chapter13Example.cs` Does
- Implements a complete agent loop over `AnthropicClient` with `MaxTurns`, `MaxBudgetUsd`, `AgentResultSubtype`, and a `PreToolUse` hook blocking `restart_service`.
