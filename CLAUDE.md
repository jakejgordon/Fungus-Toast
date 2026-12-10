@AGENTS.md

## For Claude only

Everything above is shared with every agent. This section adds what only Claude Code has ([ADR 0016](docs/decisions/0016-claude-code-setup.md)).

- **Skills:** the originals live in `.claude/skills/` and are tracked, so every clone and worktree has them; `py -3 scripts/sync_skills.py` writes the copies Codex reads in `.agents/skills/`. Edit only the original, then run the script. Pick the skill that matches the task before starting. `release` starts only when Jake asks for a release by name.
- **Rules that load by file:** `.claude/rules/` adds the Core, content, balance, Unity script, scene and save rules as soon as you open a matching file, even when the task began as something else.
- **Hooks** (`.claude/settings.json`, scripts in `tools/claude/`): a guard blocks hand edits to Unity-generated project files, the generated content catalogs and the `.agents/skills/` copies, and blocks `git add -A`, `git add .` and `git commit -a`. A stop hook runs the quick checks for the files your branch changed (skill copies, markdown links, Core DLL refreshed with Core source, content catalogs regenerated) and will not let a turn end while one fails; fix it, or say in the report why it still fails. Never disable or work around a hook; if one blocks something legitimate, say so and ask. The hooks run through `py -3`, because `python` on Jake's PC is the Microsoft Store stub.
- **Unity Editor:** use the `unity` MCP server from `.mcp.json` (or the `unity` CLI) per [UNITY_AGENT_TESTING.md](docs/UNITY_AGENT_TESTING.md). It finds the Editor by the relative project path, so in a worktree it talks to that worktree's Editor. Before entering or leaving Play Mode, check `editor_status`: another session or Jake may be playtesting in that Editor.
- **Reporting from a project thread:** answers go through the thread's tools, never as plain text in the transcript. Open with the result or the ask in plain language, at most three numbered questions with a recommendation each. Report only what you ran, with evidence.
- **Memory:** project rules belong in this repository, not in Claude's memory. Memory keeps preferences about how Jake likes to work, pointers, and state that is not in the repository yet; move a rule into the matching doc or skill when you find one there.
