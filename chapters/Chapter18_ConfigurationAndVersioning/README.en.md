# Chapter 18: Configuration, Versions, and SDLC Integration (`2.3`)

- **Domain 2**: Applications and Integration (`20%`)
- **Skill**: `2.3 Configuration and SDLC Integration`

## What the Code Demonstrates (`Chapter18Example.cs` + `prompt-registry.json`)
1. **Pinned models + rollback**: tracks the pinned canonical model ID (`claude-haiku-4-5-20251001`) alongside an explicit rollback model (`claude-sonnet-4-6`). Since Claude 4.6, dateless IDs are fixed snapshots.
2. **Multi-consumer impact**: before modifying a shared prompt (`support-triage`), enumerates all downstream consumers (`web-portal`, `email-worker`, `batch-nightly`).
3. **Configuration scopes**:
   - Shared in Git: `CLAUDE.md`, `.claude/settings.json`, `.mcp.json`
   - Developer-local: `CLAUDE.local.md`, `.claude/settings.local.json`, `~/.claude.json`
   - Enterprise-enforced: `managed-settings.json`
   - Plugin tags: `{plugin-name}--v{version}` in `plugin.json`.
4. **Upgrade rule**: restore measurability (evals and operational metrics) before changing prompt version or model.
