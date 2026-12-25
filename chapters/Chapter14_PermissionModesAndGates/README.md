# Capítulo 14: Modos de permiso y dónde colocar la puerta humana

- **Dominio 3 — Claude Code (8%)** · Skill `3.1 Claude Code Operation`

## Conceptos clave
1. **6 Modos**: `default` (Manual), `acceptEdits`, `plan`, `auto`, `dontAsk` (ideal en `-p`), `bypassPermissions` (solo contenedores).
2. **Precedencia de 5 capas**: `Managed` > `CLI flags` > `.claude/settings.local.json` > `.claude/settings.json` > `~/.claude/settings.json`. Las listas (`allow`) se fusionan y **deny gana siempre**.
3. **5 Superficies**: CLI, Desktop local e IDE leen el stack local; **Web/Cloud** no lee `~/.claude/settings.json` ni plugins locales; móvil es solo cliente remoto.
4. **`-p` desatendido**: usa `--output-format json` + `--json-schema`, modo `dontAsk` y `--bare` para evitar dependencias locales.
5. **Puerta humana según reversibilidad**: sin puerta si basta diff/checkpoint; pausa + `deny` si requiere acción compensatoria; humano obligatorio si es irreversible.

## Qué hace `Chapter14Example.cs`
- Implementa `EvaluateToolPermission` fusionando capas de configuración y garantizando que `deny` venza siempre a `allow`.
- Muestra `sample-settings.json` y `sample-CLAUDE.md` con las buenas prácticas de alcance.
