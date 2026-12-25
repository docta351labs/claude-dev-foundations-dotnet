# Capítulo 20: Defensa contra prompt injection y jailbreaks (`7.1`)

- **Dominio 7**: Security and Safety (`8%`)
- **Skill**: `7.1 Prompt Injection and Jailbreak Defense`

## Qué demuestra el código (`Chapter20Example.cs`)
1. **Jailbreak vs Prompt Injection**:
   - **Jailbreak**: el usuario es el atacante -> cribado de entrada + throttling/ban.
   - **Prompt Injection**: el usuario es la víctima y el atacante reside en un documento o `tool_result`.
2. **Defensa por capas**:
   - Clasificador ligero (`Haiku` + `OutputConfig`) para inspeccionar texto no confiable.
   - Datos externos envueltos en JSON dentro de `tool_result` **sin colocar instrucciones propias del sistema en `tool_result`**.
   - Validación de tenant/autorización **siempre en servidor** (`CheckServerSideTenantAuthorization`) y redacción de secretos antes de loguear.
