# Chapter 9: The Description Is the Input, Not the Documentation

- **Domain 8 — Tools and MCP (10%)** · Skill `8.1 Tool Design and Response Shaping`

## Key Concepts
1. **The description chooses the tool**: include the operation, when to use it, what it returns, and a **boundary clause** naming which other tool handles excluded cases.
2. **The schema chooses the arguments**: mark only essential fields as `required`; use `enum`, `Strict = true`, and `InputExamples`.
3. **Validate in the dispatcher** against parsed JSON (never by comparing serialized strings).
4. **Actionable errors**: return `IsError = true` explaining what was missing or what format was expected; never return placeholder data or silent empty successes.
5. **Scale**: consolidate operations on the same resource behind an `action` parameter; defer/load tool definitions on demand once past ~20 tools.

## What `Chapter09Example.cs` Does
- Registers `crm_search_customers` and `crm_search_orders` with `Strict = true`, `ToolChoice`, and mutual boundary clauses.
- Executes the full `tool_use` → validation in `DispatchToolSafely` → `ToolResultBlockParam` loop with actionable `IsError`.
