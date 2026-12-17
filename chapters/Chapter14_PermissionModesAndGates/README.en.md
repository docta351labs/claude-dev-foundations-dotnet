# Chapter 14: Permission Modes and Where the Human Gate Goes

- **Domain 3 — Claude Code (8%)** · Skill `3.1 Claude Code Operation`

## Key Concepts
1. **6 Modes**: `default` (Manual), `acceptEdits`, `plan`, `auto`, `dontAsk` (ideal for `-p`), `bypassPermissions` (containers only).
2. **5-layer precedence**: `Managed` > `CLI flags` > `.claude/settings.local.json` > `.claude/settings.json` > `~/.claude/settings.json`. `allow` lists merge, and **deny always wins**.
3. **5 Surfaces**: CLI, local Desktop, and IDE read the local stack; **Web/Cloud** does not read `~/.claude/settings.json` or local plugins; mobile is a remote client only.
4. **Unattended `-p`**: combine `--output-format json` + `--json-schema`, `dontAsk` mode, and `--bare` to avoid local environment dependencies.
5. **Human gate by reversibility**: no gate when a diff/checkpoint suffices; pause + `deny` when compensating action is needed; mandatory human approval when irreversible.

## What `Chapter14Example.cs` Does
- Implements `EvaluateToolPermission` merging config layers and enforcing that `deny` always beats `allow`.
- Includes `sample-settings.json` and `sample-CLAUDE.md` demonstrating scoping best practices.
