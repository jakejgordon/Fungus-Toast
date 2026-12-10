# 0014: The Unity Editor version is pinned and changes only at Jake's request

- **Status:** Accepted (backfilled 2026-12-09)
- **Details:** `FungusToast.Unity/ProjectSettings/ProjectVersion.txt`, [BUILD_INSTRUCTIONS.md](../../FungusToast.Core/docs/BUILD_INSTRUCTIONS.md)

## Context

An Editor upgrade rewrites packages, settings and asset metadata across the project, and every build path (the local release script, the GitHub macOS workflow, Unity Cloud Build) has to move with it.

Evidence: `ProjectVersion.txt` has changed only in deliberate upgrade commits: `dd1e9e62` (2026-03-10), `1de88f70` (2026-03-24, Unity 6.4), `fa2507d3` (2026-06-27, 6000.5) and `1d8d20a4` (2026-12-09, 6000.6.8f1, "at Jake's request" to match Scrapvolution on the new PC), with Unity's own follow-up output committed separately in `d01bd328`. The AGENTS.md hard rule "Do not upgrade the Unity Editor or move to a new patch version without asking Jake" has stood since 2026-10-29. The macOS workflow reads the version from `ProjectVersion.txt`.

## Decision

- `ProjectVersion.txt` is the single source of the Editor version; docs and tools refer to it rather than repeating the number where they can.
- An agent never upgrades the Editor, or accepts a patch bump offered by Unity Hub, without Jake's yes.
- An upgrade is its own change: the upgrade import and Unity's generated output, verified for compile health, with no unrelated work.

## Consequences

- After an upgrade, the macOS workflow and Unity Cloud Build need their own check on the new version.
- Opening the project in a different installed Editor is a mistake to back out, not a change to commit.
