# Chapter 15: The Constraints Nobody States Decide the Design

- **Domain 1 — Agents and Workflows (17%)** · Skill `1.1 Architecture and Runtime Selection (supporting)`

## Key Concepts
1. **Standing Constraints**: preexisting environment properties (multi-tenant, auditability, invalidation) absent from the ticket that nonetheless decide the architecture.
2. **Testable requirements (pass/fail)**: if no observation could ever fail it, it is a preference, not a requirement.
3. **Binary filter vs. weighting**: HIPAA, ZDR, and data residency eliminate candidates **before** comparing latency or cost.
4. **Geography via two independent knobs**: `inference_geo` (per request or workspace, `1.1x` in US) and workspace storage location (fixed at creation).

## What `Chapter15Example.cs` Does
- Implements `FilterByHardConstraints` eliminating non-compliant deployments before sorting by latency.
- Uses `AnthropicClient` to turn vague business goals into observable pass/fail criteria with constraint owners.
