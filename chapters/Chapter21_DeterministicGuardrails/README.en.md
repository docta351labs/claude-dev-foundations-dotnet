# Chapter 21: Deterministic Guardrails and Least Privilege (`7.2`)

- **Domain 7**: Security and Safety (`8%`)
- **Skill**: `7.2 Deterministic Guardrails and Least Privilege`

## What the Code Demonstrates (`Chapter21Example.cs`)
1. **Point of Refusal**: deterministic validation (`EvaluatePreToolUseRefundGate`) that blocks before an effect lands without needing LLM cooperation.
2. **Three independent layers**:
   - Inbound screening (`InboundScreen`).
   - Hard action limit (`PreToolUse`, enforced even under `bypassPermissions` because hooks only tighten security).
   - Post-effect audit and output screening (`PostToolUse` / `Stop` hook inspecting working-tree diffs).
3. **Permission precedence**: `managed-settings` cannot be overridden locally; `deny` always beats `allow` with no carve-outs; denying a bare tool name without a pattern removes it from context.
