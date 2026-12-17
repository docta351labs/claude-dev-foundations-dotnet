# Capítulo 24: Extensiones de Claude Code (`3.2`)

- **Dominio 3**: Claude Code (`8%`)
- **Skill**: `3.2 Claude Code Customization and Extension`

## Qué demuestra el código (`Chapter24Example.cs` + `sample-skill/SKILL.md` + `sample-plugin/.claude-plugin/plugin.json`)
1. **4 mecanismos + 1 contenedor**: `Rules`, `Skills`, `Subagents`, `Hooks`, empaquetables como `Plugin`.
2. **Interruptores independientes de Skill**:
   - `disable-model-invocation: true` (oculta del contexto y evita precarga en subagentes).
   - `user-invocable: false` (oculta del menú `/`, visible para el modelo como contexto).
3. **`allowed-tools` vs `disallowed-tools`**: `allowed-tools` solo pre-aprueba por **un turno** y no restringe el resto.
4. **Portabilidad estricta (6 claves)**: `ValidateSkillFrontmatter` verifica que solo estén `name`, `description`, `license`, `compatibility`, `metadata`, `allowed-tools` antes de subir a `claude.ai` o Skills API.
