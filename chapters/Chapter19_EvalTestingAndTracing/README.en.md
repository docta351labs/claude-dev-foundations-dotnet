# Chapter 19: Evaluation, Testing, Diagnosis, and Tracing (`4.1`, `4.2`)

- **Domain 4**: Evaluation, Testing, and Debugging (`10%`)
- **Skills**: `4.1 Evaluation Design` and `4.2 Failure-Mode Diagnosis`

## What the Code Demonstrates (`Chapter19Example.cs`)
1. **Origin isolation via structural spans**: `claude_code.interaction -> llm_request -> tool -> hook`. Inspect the model's raw input and raw output before blaming the LLM.
2. **Six failure modes**: `Hallucination`, `Refusal`, `UnderActing`, `ContextLoss`, `FormatDrift`, and `InconsistentOutput`.
3. **Hybrid SMART evaluation**:
   - Deterministic checks (`EvaluateDeterministicGoldenChecks`) with **auto-fail** rules.
   - **LLM-as-judge** with `ThinkingConfigEnabled` and structured `OutputConfig`, calibrated against human labels and sliced by category.
4. **Retriability rule**: *"Does changing the clock change the outcome?"* An HTTP `429` caused by a spend cap is not transient and must not be blindly retried in a loop.
