# Capítulo 10: Un servidor, muchos clientes y el transporte según la localidad

- **Dominio 8 — Tools and MCP (10%)** · Skill `8.2 MCP Server Development and Integration`

## Conceptos clave
1. **Frontera de reutilización**: crea un servidor MCP cuando hay **varios consumidores** o una **interfaz que cambia de forma independiente**.
2. **Tres primitivas por quien inicia**:
   - **Tool**: controlado por el **modelo**.
   - **Resource**: dirigido por la **aplicación host** (URI cargado al inicio del turno).
   - **Prompt**: seleccionado explícitamente por el **usuario**.
3. **Transporte por localidad**: subproceso local → `stdio`; servicio compartido → `Streamable HTTP` (si hay `url`, `type` es obligatorio en `.mcp.json`).
4. **Alcances**: `.mcp.json` en raíz (compartido en git, pide aprobación inicial); `~/.claude.json` (`local`/`user`, privado). No se fusionan campos entre alcances.
5. **Frontera de confianza**: valida la audiencia del token en el servidor, acota herramientas por operación y nunca devuelvas stack traces.

## Qué hace `Chapter10Example.cs`
- Evalúa transporte por localidad (`ChooseTransport`) y audiencia de token (`ValidateServerToken`).
- Inyecta un esquema como MCP Resource (evitando un tool call extra) y registra una herramienta estrecha en `AnthropicClient`.
- Incluye `sample.mcp.json` con ejemplos `stdio` y `http`.
