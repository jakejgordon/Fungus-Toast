# 0006: One shared agent instruction file

- **Status:** Accepted; amended by [ADR 0016](0016-claude-code-setup.md) (skill originals move to `.claude/skills/`, and `CLAUDE.md` gains a Claude-only section)
- **Date:** 2026-10-29

## Context

The repository rules lived in `.github/copilot-instructions.md`, while `AGENTS.md` held only the UX tracker note and there was no `CLAUDE.md`. Claude Code reads `CLAUDE.md` (not `AGENTS.md` or the Copilot file), so Claude sessions started without the hard rules. Codex reads `AGENTS.md`. Several agents work in this repository.

## Decision

- `AGENTS.md` is the single shared instruction file: router, hard rules, validation checklist, and pointers to ADRs, the documentation map, the issue tracker, the worklog and the Unity testing guide.
- `CLAUDE.md` contains only `@AGENTS.md`, which Claude Code expands as an import.
- `.github/copilot-instructions.md` is a short pointer to `AGENTS.md`.
- Canonical skills stay under `.agents/skills/`; `.claude/skills/` remains a generated, gitignored mirror.

## Consequences

- Every agent reads the same rules, and they cannot drift between files.
- New rules are added to `AGENTS.md` only.
