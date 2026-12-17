# Chapter 20: Prompt Injection and Jailbreak Defense (`7.1`)

- **Domain 7**: Security and Safety (`8%`)
- **Skill**: `7.1 Prompt Injection and Jailbreak Defense`

## What the Code Demonstrates (`Chapter20Example.cs`)
1. **Jailbreak vs. Prompt Injection**:
   - **Jailbreak**: the user is the attacker -> inbound screening + throttling/ban.
   - **Prompt Injection**: the user is the victim and the attacker resides inside a retrieved document or `tool_result`.
2. **Defense in depth**:
   - Lightweight classifier (`Haiku` + `OutputConfig`) to screen untrusted text.
   - External data wrapped in JSON inside `tool_result` **without placing your own system instructions inside `tool_result`**.
   - Tenant/authorization validation **always enforced server-side** (`CheckServerSideTenantAuthorization`), plus secret redaction before logging.
