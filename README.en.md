[Español](README.md) · **English**

# ClaudeCert-Dev — CCDV-F Lab in C# (.NET 8 + Official Anthropic SDK) + React

Hands-on study workspace for the **Claude Certified Developer – Foundations (CCDV-F)** certification covering all **25 chapters** and **8 exam domains** (updated effective December 7, 2026).

Each chapter has its own folder under [`chapters/`](chapters/) containing:
- An executable **C# (.NET 8)** example using the **official `Anthropic` (`13.22.0`) SDK**.
- Bilingual study guides (`README.md` in Spanish and `README.en.md` in English) highlighting exam concepts and common traps.
- Supporting files where relevant (`sample.mcp.json`, `sample-skill/SKILL.md`, `sample-settings.json`, `sample-CLAUDE.md`, `prompt-registry.json`, `sample-plugin/.claude-plugin/plugin.json`).

---

## Project Architecture

| Component | Path | Responsibility |
|---|---|---|
| **Backend Core** | [`backend/ClaudeCert.Core`](backend/ClaudeCert.Core/) | Secure API key resolution, `AnthropicClient` factory, shared models, cost estimation, and response extractors. |
| **Chapter Catalog** | [`backend/ClaudeCert.Chapters`](backend/ClaudeCert.Chapters/) | Compiles all 25 chapters from [`chapters/`](chapters/) and exposes [`ChapterRegistry.cs`](backend/ClaudeCert.Chapters/ChapterRegistry.cs). |
| **ASP.NET Core 8 Web API** | [`backend/ClaudeCert.Api`](backend/ClaudeCert.Api/) | Exposes `/api/health`, `/api/chapters`, `/api/chapters/{n}`, `/api/chapters/{n}/run`, and `/api/chapters/3/stream` (SSE). |
| **xUnit Tests** | [`backend/ClaudeCert.Tests`](backend/ClaudeCert.Tests/) | Verifies all 25 chapters in Dry-Run mode (without requiring a live key), 100% domain weight sum, and exam logic. |
| **React 18 + Vite 5 + TS Frontend** | [`frontend/`](frontend/) | 8-domain sidebar, C#/Markdown/JSON file viewer, `ES/EN` toggle, and interactive runner (Live or Dry-Run + SSE). |

---

## Secure Anthropic API Key Setup

The API key is **never** stored in `appsettings.json`, **never** bundled into frontend JavaScript or sent to the browser, and **never** committed to Git (excluded by [`.gitignore`](.gitignore)):

1. **Option 1 — Local `.env` file (Git-ignored)**:
   Edit `.env` in the repository root (already excluded by [`.gitignore`](.gitignore)) and replace the placeholder with your real key:
   ```dotenv
   ANTHROPIC_API_KEY=sk-ant-api03-YOUR_KEY
   ```
   The backend automatically loads `.env` at startup via `DotEnvLoader.LoadFromHierarchy()`, without exposing it to the browser.
2. **Option 2 — .NET User Secrets**:
   ```powershell
   dotnet user-secrets set "Anthropic:ApiKey" "sk-ant-api03-YOUR_KEY" --project backend/ClaudeCert.Api/ClaudeCert.Api.csproj
   ```
3. **Option 3 — OS Environment Variable**:
   ```powershell
   $env:ANTHROPIC_API_KEY = "sk-ant-api03-YOUR_KEY"
   ```
4. **Safe Status Check**:
   `GET /api/health` only returns `{ isConfigured, source, redactedHint }` (e.g., `sk-ant-...a1b2`).
5. **Dry-Run Mode (zero cost, no API key required)**:
   Every chapter can run with `dryRun: true` from both the React UI and the API to inspect logic, schemas, and guardrails offline.

---

## Quickstart

### 1. Build and run .NET tests
```powershell
dotnet restore ClaudeCertDev.sln
dotnet build ClaudeCertDev.sln --no-restore
dotnet test ClaudeCertDev.sln --no-restore
```

### 2. Start the ASP.NET Core 8 backend (`http://localhost:5050`)
```powershell
dotnet run --project backend/ClaudeCert.Api/ClaudeCert.Api.csproj
```

### 3. Start the React frontend (`http://localhost:5173`)
```powershell
Set-Location frontend
npm install
npm run dev
```

### 4. Practice exam (`http://localhost:5173/exam.html`)
A standalone page with 70 questions in Spanish and English: split by domain according to the official weights, 120 minutes, and questions with one or two answers. On submission it shows the score, the results by domain, and an explanation for every question. It only needs the frontend: no backend and no API key.

The question bank is in [`frontend/src/exam/questions/`](frontend/src/exam/questions/). Correct options are always written first; the UI shuffles them on each attempt.

---

## Index of All 25 Chapters & 8 Exam Domains

| Ch. | Folder | Title | Domain (Weight) | Exam Skills |
|---:|---|---|---|---|
| 1 | `Chapter01_GenerationMechanics` | What This Exam Tests That an Interview Does Not | D5 Model Selection & Opt. (12%) | `5.1` |
| 2 | `Chapter02_FourPartsAndThreeSeams` | Four Parts to Every Call, and Three Places It Breaks | D2 Applications & Int. (20%) | `2.4` |
| 3 | `Chapter03_MessagesStreamingBatches` | Messages, Streaming, Batches: Who Is Waiting Decides | D2 Applications & Int. (20%) | `2.1`, `5.2` (supporting) |
| 4 | `Chapter04_ModelSelectionAndTiers` | A Model Choice Is Three Numbers You Were Not Given | D5 Model Selection & Opt. (12%) | `5.2` |
| 5 | `Chapter05_InstructionPlacement` | Instruction Placement Is a Trust Decision | D6 Prompt & Context Eng. (15%) | `6.2` |
| 6 | `Chapter06_StructuredOutputAndVerification` | Schema-Valid Is Not the Same as Correct | D6 Prompt & Context Eng. (15%) | `6.3` |
| 7 | `Chapter07_ContextBudgetManagement` | The Window Is a Budget, and Everything Competes | D6 Prompt & Context Eng. (15%) | `6.1` |
| 8 | `Chapter08_CostAndPromptCaching` | Cost Follows What You Resend, Not What You Ask | D5 Model Selection & Opt. (12%) | `5.3` |
| 9 | `Chapter09_ToolDesignAndDispatch` | Designing Tools That Claude Can Actually Use | D8 Tools & MCP (10%) | `8.1` |
| 10 | `Chapter10_McpServerAndTransports` | Connecting External Capabilities Through MCP | D8 Tools & MCP (10%) | `8.2` |
| 11 | `Chapter11_CapabilityMechanisms` | Capability Mechanisms: Tools, Prompts, Resources, Skills | D8 Tools & MCP (10%) | `8.2` |
| 12 | `Chapter12_WorkflowsVsAgents` | Workflows vs. Agents: Choosing the Right Architecture | D1 Agents & Workflows (17%) | `1.1`, `1.2` |
| 13 | `Chapter13_AgentLoopAndHooks` | Agent Loops, Subagents, and Hooks | D1 Agents & Workflows (17%) | `1.2`, `1.3` |
| 14 | `Chapter14_PermissionModesAndGates` | Permission Modes, Gates, and CLAUDE.md | D3 Claude Code (8%) | `3.1` |
| 15 | `Chapter15_RequirementsAndConstraints` | The Constraints Nobody States Decide the Design | D1 Agents & Workflows (17%) | `1.1` (supporting) |
| 16 | `Chapter16_BoundariesAndSessions` | The Five Boundaries Your Application Crosses | D2 Applications & Int. (20%) | `2.2` |
| 17 | `Chapter17_EngineeringFoundations` | Building on a Model-Shaped Dependency | D2 Applications & Int. (20%) | `2.3`, `2.4` (supporting) |
| 18 | `Chapter18_ConfigurationAndVersioning` | Configuration, Versions, and SDLC Integration | D2 Applications & Int. (20%) | `2.3` |
| 19 | `Chapter19_EvalTestingAndTracing` | Evaluation, Testing, and Tracing | D4 Eval, Testing & Debug (10%) | `4.1`, `4.2` |
| 20 | `Chapter20_PromptInjectionDefense` | Prompt Injection and Jailbreak Defense | D7 Security & Safety (8%) | `7.1` |
| 21 | `Chapter21_DeterministicGuardrails` | Deterministic Guardrails and Least Privilege | D7 Security & Safety (8%) | `7.2` |
| 22 | `Chapter22_CredentialSecurity` | API Key and Credential Handling | D7 Security & Safety (8%) | `7.3` |
| 23 | `Chapter23_ProductionOperations` | Running It After It Ships | D2 Applications & Int. (20%) | `2.3` (supporting) |
| 24 | `Chapter24_ClaudeCodeExtensions` | Extending Claude Code | D3 Claude Code (8%) | `3.2` |
| 25 | `Chapter25_GroundingAndCitations` | Grounding and Source Citation | D6 Prompt & Context Eng. (15%) | `6.4` |
