# Capítulo 22: Seguridad de Claves API y Credenciales (`7.3`)

- **Dominio 7**: Security and Safety (`8%`)
- **Skill**: `7.3 API Key and Credential Handling`

## Qué demuestra el código (`Chapter22Example.cs`)
1. **Protección de la API Key en esta aplicación**:
   - Lectura exclusiva en el servidor .NET (`User Secrets` / `ANTHROPIC_API_KEY`), nunca en `appsettings.json` ni en el navegador.
   - `GetSecurityStatus()` devuelve únicamente un hint redactado (`sk-ant-...xxxx`).
2. **Copy Set (Count, Reach, Life)**:
   - Un secreto subido a Git sigue comprometido aunque se elimine en otro commit -> revocar y rotar.
3. **Verificación offline de tokens de sesión firmados**:
   - `VerifySignedSessionTokenOffline` valida algoritmo esperado (`HS256`), firma constante en tiempo (`FixedTimeEquals`) y claim `aud`, recordando que **identidad != autorización**.
4. **Aislamiento de subprocesos y Admin keys**:
   - `CLAUDE_CODE_SUBPROCESS_ENV_SCRUB=1` protege el entorno de subprocesos; las Admin keys de Console no tienen scopes granulares y los scopes se fijan al crearse.
