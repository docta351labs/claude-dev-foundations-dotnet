# Capítulo 7: La ventana es un presupuesto y todo compite por él

- **Dominio 6 — Prompt and Context Engineering (15%)** · Skill `6.1 Context Management for Long-Running Sessions`

## Conceptos clave
1. **Un solo presupuesto de atención**: `System`, definiciones de herramientas, historial, imágenes, PDFs, `tool_results` y salida compiten entre sí.
2. **Bloat vs Drift**: el *bloat* dispara costos o devuelve `400`; el *drift* degrada decisiones en silencio sin error. Ampliar la ventana no cura el *drift*.
3. **Tres palancas**:
   - **Context Clearing**: elimina `tool_results` antiguos dejando un *placeholder* (protegido por `keep` y `exclude_tools`).
   - **Compaction**: resume el historial antiguo; requiere paso extra de muestreo y es con pérdida → mantén reglas críticas en `System`.
   - **Aislamiento en Subagentes**: el trabajo exploratorio queda en el contexto del hijo y solo vuelve su mensaje final.

## Qué hace `Chapter07Example.cs`
- Limpia `spent context` preservando `exclude_tools` y los últimos `N` resultados.
- Mide la reducción exacta de tokens de entrada sin coste de inferencia usando `client.Messages.CountTokens(...)`.
