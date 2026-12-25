# Capítulo 8: El costo depende de lo que reenvías, no de lo que preguntas

- **Dominio 5 — Model Selection and Optimization (12%)** · Skill `5.3 Cost Diagnosis and Optimization`

## Conceptos clave
1. **Carried Cost**: en una conversación de $N$ turnos, el costo escala cuadráticamente porque cada turno reenvía todo el historial.
2. **Cuatro tarifas**: input (`1x`), output (`~5x`), cache write (`1.25x` 5m / `2x` 1h), cache read (`0.1x`). Se acumulan con el 50% de Batches.
3. **Orden del prefijo**: `tools` → `system` → `messages`. Cambiar cualquier bloque invalida desde ese punto en adelante.
4. **Reglas de Breakpoint**: máximo 4 breakpoints por petición, ventana *lookback* de 20 bloques, mínimo de tokens por modelo (si no llega, ambos contadores marcan `0` sin error).
5. **Atribución antes de optimización**: deduplica llamadas paralelas con el mismo ID y lee el desglose por modelo en árboles con subagentes.

## Qué hace `Chapter08Example.cs`
- Proyecta el costo mensual antes de lanzar usando las 5 cantidades del capítulo.
- Coloca `CacheControlEphemeral` al final del `System` estable (dejando el timestamp variable en el turno `user`) y ejecuta 2 llamadas consecutivas para observar `CacheCreationInputTokens` seguido de `CacheReadInputTokens`.
