# Capítulo 17: Construir sobre una dependencia con forma de modelo (`2.3`, `2.4` apoyo)

- **Dominio 2**: Applications and Integration (`20%`)
- **Soporte para Skills**: `2.3` y `2.4`

## Qué demuestra el código (`Chapter17Example.cs`)
1. **Las 5 propiedades de un LLM como dependencia**:
   - No determinista, cobrado por llamada, sujeto a retiro del proveedor, capaz de fallar devolviendo HTTP 200 (`refusal`, `max_tokens`), y gobernado por prosa.
2. **Switch abierto sobre enums**:
   - `HandleStopReasonOpenSwitch` trata explícitamente los valores conocidos y usa un brazo `_` seguro ante valores nuevos del servidor (como `model_context_window_exceeded`).
3. **Concurrencia acotada y trazabilidad**:
   - Fan-out limitado con `SemaphoreSlim`, enviando `Metadata.UserId` / `correlationId` e `idempotencyKey`.
4. **Higiene SDLC y CI**:
   - Versionar juntos prompt + modelo + esquema + evals; separar commits de refactor de commits de cambio de comportamiento; en CI usar **evals puntuados + contratos de esquema + umbrales de tokens**, nunca exact-match de texto ni auto-remediación automática.
