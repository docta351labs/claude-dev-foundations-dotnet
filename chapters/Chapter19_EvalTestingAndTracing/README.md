# Capítulo 19: Evaluación, Testing, Diagnóstico y Trazas (`4.1`, `4.2`)

- **Dominio 4**: Evaluation, Testing, and Debugging (`10%`)
- **Skills**: `4.1 Evaluation Design` y `4.2 Failure-Mode Diagnosis`

## Qué demuestra el código (`Chapter19Example.cs`)
1. **Aislamiento de origen con spans estructurales**: `claude_code.interaction -> llm_request -> tool -> hook`. Se inspecciona entrada y salida crudas del modelo antes de asumir un problema del LLM.
2. **Los 6 modos de fallo**: `Hallucination`, `Refusal`, `UnderActing`, `ContextLoss`, `FormatDrift` e `InconsistentOutput`.
3. **Evaluación híbrida SMART**:
   - Checks deterministas (`EvaluateDeterministicGoldenChecks`) con reglas **auto-fail**.
   - **LLM-as-judge** con `ThinkingConfigEnabled` y `OutputConfig` estructurado, calibrado contra etiquetas humanas y segmentado por categoría.
4. **Regla de retriabilidad**: *"¿Cambiar el reloj cambia el resultado?"* Un HTTP `429` por spend-cap no es transitorio y no debe reintentarse en bucle.
