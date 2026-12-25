# Capítulo 18: Configuración, versiones e integración con el SDLC (`2.3`)

- **Dominio 2**: Applications and Integration (`20%`)
- **Skill**: `2.3 Configuration and SDLC Integration`

## Qué demuestra el código (`Chapter18Example.cs` + `prompt-registry.json`)
1. **Modelos pineados + rollback**: registra el modelo canónico pineado (`claude-haiku-4-5-20251001`) y un modelo de rollback explícito (`claude-sonnet-4-6`). Desde Claude 4.6, los IDs sin fecha son snapshots fijos.
2. **Impacto multi-consumidor**: antes de cambiar un prompt compartido (`support-triage`), enumera todos sus consumidores (`web-portal`, `email-worker`, `batch-nightly`).
3. **Configuración por alcance**:
   - Compartida en Git: `CLAUDE.md`, `.claude/settings.json`, `.mcp.json`
   - Local del desarrollador: `CLAUDE.local.md`, `.claude/settings.local.json`, `~/.claude.json`
   - Corporativa: `managed-settings.json`
   - Etiquetas de plugins: `{plugin-name}--v{version}` en `plugin.json`.
4. **Regla de upgrade**: restaura primero la medibilidad (evals/métricas operativas) antes de cambiar de versión o modelo.
