**Español** · [English](README.en.md)

# ClaudeCert-Dev — Laboratorio CCDV-F en C# (.NET 8 + SDK oficial de Anthropic) + React

Workspace de estudio práctico para la certificación **Claude Certified Developer – Foundations (CCDV-F)** basado en los **25 capítulos** y **8 dominios** del temario oficial (actualizado al 7 de diciembre de 2026).

Cada capítulo dispone de su propia carpeta bajo [`chapters/`](chapters/) con:
- Ejemplo ejecutable en **C# (.NET 8)** usando el **SDK oficial `Anthropic` (`13.22.0`)**.
- Guía de estudio en español (`README.md`) con puntos de examen y trampas habituales.
- Archivos auxiliares cuando aplica (`sample.mcp.json`, `sample-skill/SKILL.md`, `sample-settings.json`, `sample-CLAUDE.md`, `prompt-registry.json`, `sample-plugin/.claude-plugin/plugin.json`).

---

## Arquitectura del proyecto

| Componente | Ruta | Responsabilidad |
|---|---|---|
| **Backend Core** | [`backend/ClaudeCert.Core`](backend/ClaudeCert.Core/) | Configuración segura de API Key, fábrica de `AnthropicClient`, modelos comunes, estimación de costes y helpers de extracción. |
| **Catálogo de Capítulos** | [`backend/ClaudeCert.Chapters`](backend/ClaudeCert.Chapters/) | Compila los 25 capítulos de [`chapters/`](chapters/) y expone [`ChapterRegistry.cs`](backend/ClaudeCert.Chapters/ChapterRegistry.cs). |
| **Web API ASP.NET Core 8** | [`backend/ClaudeCert.Api`](backend/ClaudeCert.Api/) | Endpoints `/api/health`, `/api/chapters`, `/api/chapters/{n}`, `/api/chapters/{n}/run` y `/api/chapters/3/stream` (SSE). |
| **Tests xUnit** | [`backend/ClaudeCert.Tests`](backend/ClaudeCert.Tests/) | Verifica los 25 capítulos en modo Dry-Run (sin clave), suma de pesos al 100% y lógica determinista de examen. |
| **Frontend React 18 + Vite 5 + TS** | [`frontend/`](frontend/) | Navegador por los 8 dominios, visor de código C#/Markdown/JSON y ejecutor interactivo (Live o Dry-Run + SSE). |

---

## Configuración segura de la API Key de Anthropic

La API Key **nunca** se guarda en `appsettings.json`, **nunca** se incluye en el frontend JavaScript ni se envía al navegador, y **nunca** se sube a Git (protegido por [`.gitignore`](.gitignore)):

1. **Opción 1 — Archivo local `.env` (ignorado por Git)**:
   Edita el archivo `.env` en la raíz del proyecto (ya excluido en [`.gitignore`](.gitignore)) y sustituye el marcador por tu clave real:
   ```dotenv
   ANTHROPIC_API_KEY=sk-ant-api03-TU_CLAVE
   ```
   El backend carga `.env` automáticamente al arrancar mediante `DotEnvLoader.LoadFromHierarchy()`, sin exponerlo al navegador.
2. **Opción 2 — .NET User Secrets**:
   ```powershell
   dotnet user-secrets set "Anthropic:ApiKey" "sk-ant-api03-TU_CLAVE" --project backend/ClaudeCert.Api/ClaudeCert.Api.csproj
   ```
3. **Opción 3 — Variable de entorno del sistema**:
   ```powershell
   $env:ANTHROPIC_API_KEY = "sk-ant-api03-TU_CLAVE"
   ```
4. **Comprobación sin exposición**:
   `GET /api/health` solo devuelve `{ isConfigured, source, redactedHint }` (ej. `sk-ant-...a1b2`).
5. **Modo Dry-Run (sin coste ni clave)**:
   Los 25 capítulos pueden ejecutarse con `dryRun: true` tanto desde la UI React como desde la API para estudiar la lógica, los esquemas y las defensas sin realizar llamadas facturables.

---

## Arranque rápido

### 1. Compilar y ejecutar tests .NET
```powershell
dotnet restore ClaudeCertDev.sln
dotnet build ClaudeCertDev.sln --no-restore
dotnet test ClaudeCertDev.sln --no-restore
```

### 2. Iniciar el backend ASP.NET Core 8 (`http://localhost:5050`)
```powershell
dotnet run --project backend/ClaudeCert.Api/ClaudeCert.Api.csproj
```

### 3. Iniciar el frontend React (`http://localhost:5173`)
```powershell
Set-Location frontend
npm install
npm run dev
```

### 4. Simulacro de examen (`http://localhost:5173/exam.html`)
Página independiente con 70 preguntas en español e inglés: reparto por dominio según los pesos oficiales, 120 minutos y preguntas de una o dos respuestas. Al entregar muestra la puntuación, el resultado por dominio y la explicación de cada pregunta. Solo necesita el frontend: ni backend ni API Key.

El banco está en [`frontend/src/exam/questions/`](frontend/src/exam/questions/). Las opciones correctas se escriben siempre primero; la UI las baraja en cada intento.

---

## Índice de los 25 capítulos y 8 dominios

| Cap. | Carpeta | Título | Dominio (Peso) | Skills cubiertas |
|---:|---|---|---|---|
| 1 | `Chapter01_GenerationMechanics` | Mecánica de Generación | D5 Model Selection & Opt. (12%) | `5.1` |
| 2 | `Chapter02_FourPartsAndThreeSeams` | Cuatro Partes y Tres Costuras | D2 Applications & Int. (20%) | `2.1` |
| 3 | `Chapter03_MessagesStreamingBatches` | Mensajes, Streaming SSE y Batches | D2 Applications & Int. (20%) | `2.1`, `5.2` (apoyo) |
| 4 | `Chapter04_ModelSelectionAndTiers` | Selección de Modelos y Esfuerzo | D5 Model Selection & Opt. (12%) | `5.1`, `5.2` |
| 5 | `Chapter05_InstructionPlacement` | Posición de Instrucciones en Contexto | D6 Prompt & Context Eng. (15%) | `6.1` |
| 6 | `Chapter06_StructuredOutputAndVerification` | Salida Estructurada y Verificación | D6 Prompt & Context Eng. (15%) | `6.2` |
| 7 | `Chapter07_ContextBudgetManagement` | Presupuesto de Contexto y Degradación | D6 Prompt & Context Eng. (15%) | `6.3` |
| 8 | `Chapter08_CostAndPromptCaching` | Reducción de Costes y Prompt Caching | D5 Model Selection & Opt. (12%) | `5.2` |
| 9 | `Chapter09_ToolDesignAndDispatch` | Diseño de Herramientas y Dispatcher | D8 Tools & MCP (10%) | `8.1` |
| 10 | `Chapter10_McpServerAndTransports` | Servidores MCP y Transportes | D8 Tools & MCP (10%) | `8.2` |
| 11 | `Chapter11_CapabilityMechanisms` | Mecanismos de Capacidad vs Skills | D8 Tools & MCP (10%) | `8.2` |
| 12 | `Chapter12_WorkflowsVsAgents` | Workflows vs Agentes | D1 Agents & Workflows (17%) | `1.1`, `1.2` |
| 13 | `Chapter13_AgentLoopAndHooks` | Bucle Agéntico, Subagentes y Hooks | D1 Agents & Workflows (17%) | `1.2`, `1.3` |
| 14 | `Chapter14_PermissionModesAndGates` | Modos de Permisos y Puertas | D3 Claude Code (8%) | `3.1` |
| 15 | `Chapter15_RequirementsAndConstraints` | Requisitos Verificables y Restricciones | D1 Agents & Workflows (17%) | `1.1` (apoyo) |
| 16 | `Chapter16_BoundariesAndSessions` | Las 5 Fronteras e Higiene de Sesión | D2 Applications & Int. (20%) | `2.2` |
| 17 | `Chapter17_EngineeringFoundations` | Ingeniería sobre Dependencia LLM | D2 Applications & Int. (20%) | `2.3`, `2.4` (apoyo) |
| 18 | `Chapter18_ConfigurationAndVersioning` | Configuración, Versiones y SDLC | D2 Applications & Int. (20%) | `2.3` |
| 19 | `Chapter19_EvalTestingAndTracing` | Evaluaciones SMART, Trazas y Fallos | D4 Eval, Testing & Debug (10%) | `4.1`, `4.2` |
| 20 | `Chapter20_PromptInjectionDefense` | Defensa contra Prompt Injection | D7 Security & Safety (8%) | `7.1` |
| 21 | `Chapter21_DeterministicGuardrails` | Guardrails Deterministas y Privilegio | D7 Security & Safety (8%) | `7.2` |
| 22 | `Chapter22_CredentialSecurity` | Seguridad de Claves API y Tokens | D7 Security & Safety (8%) | `7.3` |
| 23 | `Chapter23_ProductionOperations` | Operación en Producción y Retiros | D2 Applications & Int. (20%) | `2.3` (apoyo) |
| 24 | `Chapter24_ClaudeCodeExtensions` | Extensiones Claude Code y Portabilidad | D3 Claude Code (8%) | `3.2` |
| 25 | `Chapter25_GroundingAndCitations` | Grounding y Citaciones Nativo API | D6 Prompt & Context Eng. (15%) | `6.4` |
