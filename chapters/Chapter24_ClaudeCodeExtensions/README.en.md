# Chapter 24: Extending Claude Code (`3.2`)

- **Domain 3**: Claude Code (`8%`)
- **Skill**: `3.2 Claude Code Customization and Extension`

## What the Code Demonstrates (`Chapter24Example.cs` + `sample-skill/SKILL.md` + `sample-plugin/.claude-plugin/plugin.json`)
1. **4 mechanisms + 1 container**: `Rules`, `Skills`, `Subagents`, and `Hooks`, distributable as a `Plugin`.
2. **Independent Skill toggles**:
   - `disable-model-invocation: true` (removes description from context and blocks subagent preloading).
   - `user-invocable: false` (hides from the `/` menu while keeping it available to the model as background context).
3. **`allowed-tools` vs. `disallowed-tools`**: `allowed-tools` only pre-approves for **one turn** and does not restrict other tools.
4. **Strict portability (6 fields)**: `ValidateSkillFrontmatter` ensures only `name`, `description`, `license`, `compatibility`, `metadata`, and `allowed-tools` appear before uploading to `claude.ai` or the Skills API.
