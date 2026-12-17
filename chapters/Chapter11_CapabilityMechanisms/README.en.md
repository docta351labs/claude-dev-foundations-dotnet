# Chapter 11: Four Mechanisms, Decided by What Must Execute

- **Domain 8 — Tools and MCP (10%)** · Skill `8.3 Capability Mechanism Selection`

## Key Concepts
1. **The execution question**: does it need to reach a live stateful/authenticated system, or is it a procedure/template?
2. **The consumer count**:
   - Procedure with no external system → **Skill** (`SKILL.md`).
   - Generic capability with no custom audit trail → **Built-in tool**.
   - Single application with its own contract → **Custom tool**.
   - Multiple applications/teams with their own lifecycle → **MCP server**.
3. **Progressive loading**: a Skill only consumes ~100 tokens for its description upfront; its body (`<5k` tokens) enters context only when triggered.
4. **Portability**: never hardcode author-specific absolute paths, declare variables/dependencies, use forward slashes `/`, and qualify MCP tools as `ServerName:tool_name`.

## What `Chapter11Example.cs` Does
- Implements `SelectMechanism` from the chapter's two decision questions and `AuditSkillPortability` to validate portability rules.
- Demonstrates conditional loading of `sample-skill/SKILL.md` when calling `AnthropicClient`.
