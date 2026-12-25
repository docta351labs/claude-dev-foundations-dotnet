# Capítulo 13: El bucle, el harness y lo que deja de ser responsabilidad tuya

- **Dominio 1 — Agents and Workflows (17%)** · Skill `1.2 Agent SDK Construction and Hooks`

## Conceptos clave
1. **El bucle de 5 pasos**: enviar historial+tools → si no hay `tool_use`, terminar → ejecutar herramientas → devolver todos los resultados → comprobar `MaxTurns` y `MaxBudgetUsd`.
2. **Result Subtypes**: `success`, `error_max_turns`, `error_max_budget_usd`, `error_during_execution`. El costo y uso llegan en **todos** (incluidos los fallos).
3. **Managed Agents vs SDK**: *Managed Agents* guarda sesiones con estado en servidores de Anthropic (actualmente **no** cubierto por Zero Data Retention ni HIPAA BAA).
4. **Hooks**: se ejecutan en tu proceso (**0 tokens**). `PreToolUse` puede denegar antes de ejecutar (`deny > defer > ask > allow`); `PostToolUse` solo audita o transforma resultados ya obtenidos.

## Qué hace `Chapter13Example.cs`
- Implementa un bucle agéntico completo sobre `AnthropicClient` con `MaxTurns`, `MaxBudgetUsd`, `AgentResultSubtype`, y un `PreToolUse` hook que bloquea `restart_service`.
