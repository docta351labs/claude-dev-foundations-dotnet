---
name: portable-audit-helper
description: Audita políticas internas siguiendo la estructura portable de 6 campos.
license: MIT
compatibility: claude-code, claude.ai, skills-api
metadata:
  owner: platform-security
allowed-tools: Read, Grep
---

# Portable Audit Helper

1. Usa solo las 6 claves estándar (`name`, `description`, `license`, `compatibility`, `metadata`, `allowed-tools`) si empaquetas con `package_skill.py` o Skills API.
2. Recuerda: `allowed-tools` concede permiso para un turno sin prohibir el resto; usa `disallowed-tools` cuando necesites restringir.
