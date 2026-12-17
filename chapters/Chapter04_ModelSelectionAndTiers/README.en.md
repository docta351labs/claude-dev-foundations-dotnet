# Chapter 4: A Model Choice Is Three Numbers You Were Not Given

- **Domain 5 — Model Selection and Optimization (12%)** · Skill `5.2 Model Tier Selection and Release Planning`

## Key Concepts
1. **The unstated triple**: minimum quality bar, latency ceiling, and budget per unit of work. Without all three, any tier choice is arbitrary.
2. **Price per completed task**: a stronger model often uses fewer turns and fails less on the hardest 10%, making it cheaper overall than a lower tier with retries.
3. **Isolate latency**: lower `effort`, `streaming`, or `fast mode` cut latency without stepping down intelligence tier.
4. **Fixed IDs and migration**: since the 4.6 generation, dateless IDs are fixed *snapshots*; model upgrades require a **case-by-case** regression suite (not just averages) and checks for API changes (`400` on `temperature`/prefill in Opus 4.7+, 60-day retirement notices).

## What `Chapter04Example.cs` Does
- Runs the same verifiable task against `FastModel` and `DefaultModel`, computes effective cost including retries, and picks the winner against the triple.
- Includes `ComparePerCaseRegression` to catch individual regressions hidden behind identical overall averages.
