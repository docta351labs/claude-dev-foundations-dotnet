# Capítulo 11: Cuatro mecanismos, según lo que deba ejecutarse

- **Dominio 8 — Tools and MCP (10%)** · Skill `8.3 Capability Mechanism Selection`

## Conceptos clave
1. **La pregunta de ejecución**: ¿necesita llegar a un sistema vivo con estado/autenticación, o es un procedimiento/plantilla?
2. **El conteo de consumidores**:
   - Procedimiento sin sistema externo → **Skill** (`SKILL.md`).
   - Capacidad genérica sin auditoría propia → **Built-in tool**.
   - 1 aplicación con contrato propio → **Custom tool**.
   - Varias aplicaciones/equipos con ciclo propio → **Servidor MCP**.
3. **Carga progresiva**: un Skill solo ocupa ~100 tokens de descripción al inicio; el cuerpo (`<5k` tokens) entra al contexto únicamente cuando coincide.
4. **Portabilidad**: nunca pongas rutas absolutas del autor, declara variables/dependencias, usa `/` y cualifica herramientas MCP como `ServerName:tool_name`.

## Qué hace `Chapter11Example.cs`
- Implementa `SelectMechanism` según las dos preguntas del capítulo y `AuditSkillPortability` para validar portabilidad.
- Demuestra la carga condicional del cuerpo de `sample-skill/SKILL.md` al llamar a `AnthropicClient`.
