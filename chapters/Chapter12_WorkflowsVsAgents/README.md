# Capítulo 12: Si conoces los pasos, una cadena; si no, un agente

- **Dominio 1 — Agents and Workflows (17%)** · Skills `1.1 Architecture and Runtime Selection`, `1.3 Agent Pattern Diagnosis`

## Conceptos clave
1. **Test de Enumeración**: si puedes escribir el orden de pasos antes de ver el input → **Workflow** en código; si el paso siguiente depende del hallazgo anterior → **Agente** con techos explícitos.
2. **Decisión por ruta**: una misma app combina cadena fija para el flujo rutinario y paso agéntico solo en las excepciones.
3. **5 formas de Workflow**: *Chaining*, *Routing*, *Parallelisation* (sectioning/voting), *Orchestrator-Workers* y *Evaluator-Optimizer*.
4. **Coordinador y Handoffs**: presupuesto por subagente, validación de esquema antes de pasar al siguiente paso, evidencia estructurada (`path`, `symbol`, `lineRange`, `snippet`) y estado explícito de finalización.
5. **Economía**: un agente cuesta ~4x un chat; un sistema multiagente ~15x (solo rentable en exploración paralela independiente).

## Qué hace `Chapter12Example.cs`
- Ejecuta una cadena de 2 pasos (*Prompt Chaining*) controlada explícitamente en C# con `AnthropicClient` y demuestra un registro de handoff estructurado.
