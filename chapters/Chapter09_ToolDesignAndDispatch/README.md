# Capítulo 9: The Description Is the Input, Not the Documentation

- **Dominio 8 — Tools and MCP (10%)** · Skill `8.1 Tool Design and Response Shaping`

## Conceptos clave
1. **La descripción decide qué herramienta se elige**: incluye operación, cuándo usarla, qué devuelve y una **cláusula de frontera** nombrando qué herramienta atiende los casos excluidos.
2. **El esquema decide qué argumentos llegan**: marca `required` solo lo indispensable; usa `enum`, `Strict = true` y `InputExamples`.
3. **Valida en el dispatcher** sobre el JSON parseado (nunca por comparación de strings serializados).
4. **Errores accionables**: devuelve `IsError = true` explicando qué faltó o qué formato esperaba; jamás devuelvas placeholders ni éxitos vacíos.
5. **Escala**: consolida operaciones sobre un mismo recurso con un parámetro `action`; carga herramientas bajo demanda si superas ~20.

## Qué hace `Chapter09Example.cs`
- Registra `crm_search_customers` y `crm_search_orders` con `Strict = true`, `ToolChoice` y cláusulas de frontera mutuas.
- Ejecuta el ciclo completo `tool_use` → validación en `DispatchToolSafely` → `ToolResultBlockParam` con `IsError` accionable.
