# Chapter 12: Known Steps Take a Chain; Unknown Ones an Agent

- **Domain 1 — Agents and Workflows (17%)** · Skills `1.1 Architecture and Runtime Selection`, `1.3 Agent Pattern Diagnosis`

## Key Concepts
1. **Enumeration Test**: if you can write down the step order before seeing the input → **Workflow** in code; if the next step depends on the previous finding → **Agent** with explicit ceilings.
2. **Per-path routing**: one application combines a fixed chain for routine paths and an agentic step only for exceptions.
3. **5 Workflow shapes**: *Chaining*, *Routing*, *Parallelisation* (sectioning/voting), *Orchestrator-Workers*, and *Evaluator-Optimizer*.
4. **Coordinator and Handoffs**: per-subagent budget, schema validation before advancing, structured evidence (`path`, `symbol`, `lineRange`, `snippet`), and explicit completion state.
5. **Economics**: an agent costs ~4x a chat; a multi-agent system ~15x (worthwhile only for independent parallel exploration).

## What `Chapter12Example.cs` Does
- Executes an explicit 2-step *Prompt Chaining* workflow in C# via `AnthropicClient` and demonstrates a structured handoff record.
