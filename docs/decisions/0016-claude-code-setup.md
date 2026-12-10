# 0016: Claude Code setup: tracked skills, a Claude-only section, rules by file, and hooks

- **Status:** Accepted 2026-12-09. Amends [ADR 0006](0006-agent-instructions.md) (where skills live, and what `CLAUDE.md` holds).
- **Date:** 2026-12-09

## Context

Jake's main agent for Fungus Toast is now Claude Code on the new PC; most earlier work ran through OpenClaw and Codex, which read `AGENTS.md` and `.agents/skills/`. ADR 0006 kept the skills in `.agents/skills/` with `.claude/skills/` as a gitignored mirror of directory junctions made by `scripts/link-claude-skills.*`.

Problems found on 2026-12-09:

- A fresh worktree (`git worktree add`, which [ADR 0013](0013-unity-scene-merge-and-worktrees.md) recommends for every task) has no `.claude/skills/`, so Claude sessions there start without the skills until someone reruns the script.
- The AGENTS.md hard rules were enforced only by reading. Mistakes they name (staging with `git add -A`, Core DLL churn, hand-edited generated catalogs) were caught late or not at all.
- `python` on Jake-PC is the Microsoft Store stub, so the scene churn guard in the pre-commit hook skipped silently.

Jake's Scrapvolution repository on the same PC already uses a setup he likes: skill originals in `.claude/skills/` with copies for Codex, a short Claude-only section in `CLAUDE.md`, path-scoped rules in `.claude/rules/`, and guard and stop hooks.

## Decision

- **Skills:** the originals move to `.claude/skills/` and are tracked. `scripts/sync_skills.py` writes the copies in `.agents/skills/` for Codex and other tools, dropping Claude-only frontmatter keys and leaving each copy's Codex-only `agents/` subfolder alone. CI runs `sync_skills.py --check`. The junction scripts are removed.
- **`CLAUDE.md`** imports `AGENTS.md` and adds a short "For Claude only" section (skills, rules by file, hooks, Unity MCP, reporting, memory). Shared rules still go only in `AGENTS.md`.
- **Rules by file:** `.claude/rules/*.md` with `paths:` frontmatter restate the relevant hard rules and point to the helper doc when a matching file is opened (Core, content, balance, Unity scripts, scenes, saves).
- **Hooks** in `.claude/settings.json`, scripts in `tools/claude/`:
  - a PreToolUse guard blocks hand edits to Unity-generated project files, the generated content catalogs ([ADR 0011](0011-content-profiles-and-generated-catalogs.md)) and the `.agents/skills/` copies, blocks `git add -A`, `git add .` and `git commit -a`, and blocks switching the main checkout off `main` (Jake chose this on 2026-12-09, as in Scrapvolution; branch work goes in a sibling worktree per [ADR 0013](0013-unity-scene-merge-and-worktrees.md));
  - a Stop hook runs cheap checks on the files the branch changed (skill copies, markdown links, Core DLL refreshed with Core source per [ADR 0003](0003-core-dll-checked-into-unity.md), catalogs regenerated after definition changes) and blocks the end of a turn once while one fails.
  - Both run through `py -3`. A hook that cannot run is a non-blocking error, so a missing launcher never stops work.
- **Unity MCP** stays as configured in `.mcp.json` (and `.codex/config.toml` for Codex); verified on 2026-12-09 against Unity 6000.6.8f1 with Unity CLI 1.3.0.

## Consequences

- Skills work in every clone and worktree with no setup step. An existing checkout that still has the old junctions must remove them (the links only, never their targets) before pulling this change; `sync_skills.py` refuses to run while they exist.
- Codex keeps working from `.agents/skills/` and `AGENTS.md`. It has no hooks, so CI and review catch the same rules later.
- A new skill is added in `.claude/skills/` and synced; editing a copy is blocked.
