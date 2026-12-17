# Chapter 10: One Server, Many Clients, Transport by Locality

- **Domain 8 — Tools and MCP (10%)** · Skill `8.2 MCP Server Development and Integration`

## Key Concepts
1. **Reuse boundary**: build an MCP server when there are **multiple consumers** or an **interface that evolves independently**.
2. **Three primitives by initiator**:
   - **Tool**: model-controlled.
   - **Resource**: host-application-driven (URI loaded at turn start).
   - **Prompt**: explicitly selected by the **user**.
3. **Transport by locality**: local subprocess → `stdio`; shared service → `Streamable HTTP` (when `url` is present, `type` is required in `.mcp.json`).
4. **Scopes**: `.mcp.json` at repo root (shared via git, prompts for initial approval); `~/.claude.json` (`local`/`user`, private). Fields do not merge across scopes.
5. **Trust boundary**: validate token audience on the server, scope tools narrowly per operation, and never expose stack traces.

## What `Chapter10Example.cs` Does
- Evaluates transport by locality (`ChooseTransport`) and token audience (`ValidateServerToken`).
- Injects a schema as an MCP Resource (avoiding an extra tool call) and registers a narrow tool on `AnthropicClient`.
- Includes `sample.mcp.json` with `stdio` and `http` examples.
