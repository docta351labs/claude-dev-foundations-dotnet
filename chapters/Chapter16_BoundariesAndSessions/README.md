# Capítulo 16: Las cinco fronteras que cruza tu aplicación (`2.2`)

- **Dominio 2**: Applications and Integration (`20%`)
- **Skill**: `2.2 Application Boundary and Surface Behavior`

## Qué demuestra el código (`Chapter16Example.cs`)
1. **Contexto de interfaz**:
   - API `Messages` desnuda: no carga `CLAUDE.md`, ni memoria de sesión, ni herramientas por defecto.
   - Agent SDK: aporta un núcleo mínimo de herramientas y gestión de sesión controlada.
   - CLI `-p`: carga configuración completa del entorno/proyecto.
2. **Frontera de contenido (entrada/salida) y PHI en esquemas**:
   - `AuditOutboundBoundary` comprueba que **no haya PII/PHI en nombres de propiedades, enums o patrones regex del JSON Schema**, ni en metadatos como el nombre de archivo (`filename`), ya que los esquemas se compilan/cachean aparte sin cobertura PHI/HIPAA.
3. **Higiene de sesión**:
   - `--continue` (por recencia) vs `--resume <id>` (por ID) vs `--fork` (ramifica sin alterar el original).
   - **Regla de oro del examen**: reanudar restaura el **contenido**, **NO la postura** (`plan`, `bypassPermissions`, etc. deben re-pasarse explícitamente).
   - **Las 3 puertas a una conversación nueva**: Reloj (TTL), Evento (nuevo caso/ticket) e Intención (cambio de tarea).
