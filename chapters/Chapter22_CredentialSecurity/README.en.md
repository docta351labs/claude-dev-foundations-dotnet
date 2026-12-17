# Chapter 22: API Key and Credential Security (`7.3`)

- **Domain 7**: Security and Safety (`8%`)
- **Skill**: `7.3 API Key and Credential Handling`

## What the Code Demonstrates (`Chapter22Example.cs`)
1. **Protecting the API Key in this application**:
   - Read exclusively on the .NET backend (`User Secrets` / `.env` / `ANTHROPIC_API_KEY`), never in `appsettings.json` or the browser.
   - `GetSecurityStatus()` returns only a redacted hint (`sk-ant-...xxxx`).
2. **Copy Set (Count, Reach, Life)**:
   - A secret pushed to Git remains compromised even if overwritten in a later commit -> revoke and rotate immediately.
3. **Offline verification of signed session tokens**:
   - `VerifySignedSessionTokenOffline` validates the expected algorithm (`HS256`), constant-time signature (`FixedTimeEquals`), and `aud` claim, remembering that **identity != authorization**.
4. **Subprocess isolation and Admin keys**:
   - `CLAUDE_CODE_SUBPROCESS_ENV_SCRUB=1` protects child process environments; Console Admin keys have no selectable granular scopes, and standard key scopes are fixed at creation.
