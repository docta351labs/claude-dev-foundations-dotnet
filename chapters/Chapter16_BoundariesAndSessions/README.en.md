# Chapter 16: The Five Boundaries Your Application Crosses (`2.2`)

- **Domain 2**: Applications and Integration (`20%`)
- **Skill**: `2.2 Application Boundary and Surface Behavior`

## What the Code Demonstrates (`Chapter16Example.cs`)
1. **Interface context**:
   - Bare `Messages` API: loads no `CLAUDE.md`, no session memory, and no default tools.
   - Agent SDK: adds a minimal core toolset and managed session state.
   - CLI `-p`: loads full environment and project configuration.
2. **Inbound/outbound content boundary and PHI in schemas**:
   - `AuditOutboundBoundary` ensures **no PII/PHI appears in JSON Schema property names, enums, or regex patterns**, nor in metadata like `filename`, because schemas compile and cache separately without PHI/HIPAA coverage.
3. **Session hygiene**:
   - `--continue` (by recency) vs. `--resume <id>` (by ID) vs. `--fork` (branches without mutating the original).
   - **Exam golden rule**: resuming restores **content**, **NOT posture** (`plan`, `bypassPermissions`, etc. must be passed again explicitly).
   - **Three doors to a new conversation**: Clock (TTL), Event (new case/ticket), and Intent (task change).
