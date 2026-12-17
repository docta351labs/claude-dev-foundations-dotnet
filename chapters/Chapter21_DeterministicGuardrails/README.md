# Capítulo 21: Guardrails Deterministas y Mínimo Privilegio (`7.2`)

- **Dominio 7**: Security and Safety (`8%`)
- **Skill**: `7.2 Deterministic Guardrails and Least Privilege`

## Qué demuestra el código (`Chapter21Example.cs`)
1. **Point of Refusal**: validación determinista (`EvaluatePreToolUseRefundGate`) que bloquea antes del efecto sin requerir cooperación del LLM.
2. **Las 3 capas independientes**:
   - Cribado de entrada (`InboundScreen`).
   - Límite duro de acción (`PreToolUse`, activo incluso en `bypassPermissions` porque los hooks solo restringen).
   - Auditoría post-efecto y cribado de salida (`PostToolUse` / `Stop` hook revisando cambios en working tree).
3. **Precedencia de permisos**: `managed-settings` no se puede anular localmente; `deny` gana siempre a `allow` sin carve-outs; un `deny` por nombre de herramienta sin patrón la saca del contexto.
