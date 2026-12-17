# Capítulo 4: A Model Choice Is Three Numbers You Were Not Given

- **Dominio 5 — Model Selection and Optimization (12%)** · Skill `5.2 Model Tier Selection and Release Planning`

## Conceptos clave
1. **El triple no declarado**: calidad mínima, techo de latencia y presupuesto por unidad de trabajo. Sin los tres, cualquier nivel es arbitrario.
2. **Precio por tarea completada**: un modelo más potente suele consumir menos turnos y fallar menos en el 10% más difícil, resultando más barato que un tier inferior con reintentos.
3. **Aislar latencia**: `effort` bajo, `streaming` o `fast mode` reducen latencia sin bajar de nivel intelectual.
4. **IDs fijos y migración**: desde la generación 4.6 los IDs sin fecha son *snapshots* fijos; las migraciones requieren suite de regresión **caso por caso** (no solo promedios) y atención a cambios de API (`400` en `temperature`/prefill en Opus 4.7+, retiros a los 60 días).

## Qué hace `Chapter04Example.cs`
- Ejecuta el mismo problema verificable contra `FastModel` y `DefaultModel`, calcula el costo efectivo incluyendo reintentos y evalúa el ganador frente al triple.
- Incluye `ComparePerCaseRegression` para detectar regresiones individuales ocultas tras un promedio idéntico.
