# Estándares del Proyecto (ejemplo CLAUDE.md < 200 líneas)

- Ejecuta `dotnet test` antes de dar por completado cualquier cambio en `backend/`.
- Las reglas específicas de dominio viven en `.claude/rules/*.md` con glob `paths:`.
- Nota importante: `CLAUDE.md` es **contexto**, nunca configuración coercitiva; las prohibiciones absolutas viven en `settings.json` (`deny`) o en hooks `PreToolUse`.
