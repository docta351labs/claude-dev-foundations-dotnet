# Capítulo 5: Dónde colocas una instrucción es una decisión de confianza

- **Dominio 6 — Prompt and Context Engineering (15%)** · Skill `6.2 Prompt Revision`

## Conceptos clave
1. **Placement Sort**: ubica cada texto según **duración** (siempre vs una petición) y **autoría** (tú vs usuario vs tercero).
2. **Tres destinos**:
   - `System`: reglas persistentes, contrato de salida, política de datos no fiables y `<examples>`.
   - `User turn`: documentos adjuntos del usuario delimitados en `<document><source><document_content>` arriba del prompt.
   - `tool_result`: contenido de terceros **serializado en JSON** (nunca en `System` ni tus propias instrucciones dentro de `tool_result`).
3. **Reglas verificables**: redactar en positivo, con razón/motivación, sin mayúsculas agresivas y sin *prefill* del último turno (error `400` en 4.6+).

## Qué hace `Chapter05Example.cs`
- Separa estrictamente las reglas en `System`, el contrato en `<document>` al inicio del turno `user`, y un correo de tercero con inyección serializado con `JsonSerializer` dentro de `ToolResultBlockParam`.
