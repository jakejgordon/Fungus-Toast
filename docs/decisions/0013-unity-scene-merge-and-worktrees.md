# 0013: Unity scenes merge semantically, cosmetic churn is filtered, and tasks run in worktrees

- **Status:** Accepted (backfilled 2026-12-09)
- **Details:** [UNITY_CONCURRENT_WORKFLOW.md](../UNITY_CONCURRENT_WORKFLOW.md), [GIT_WORKTREE_WORKFLOW.md](../GIT_WORKTREE_WORKFLOW.md)

## Context

Several agents and Jake work at once, often with a Unity Editor open. `SampleScene.unity` picked up cosmetic diffs on every save, and line-based merges of scene YAML conflicted constantly.

Evidence: commit `2bbe8eab` (2026-05-25, "git worktree instructions") set the sibling `..\FungusToast.worktrees\<task>` pattern. Commit `e89d4b81` (2026-08-29) added the Unity SmartMerge driver in `.gitattributes`, `tools/git/setup.(ps1|sh)`, the pre-commit hook and `scene_churn_guard.py`; `8f25d681` (2026-08-30) narrowed what counts as cosmetic, and `031d9630` (2026-08-30) documented the safeguards. Commit `abc107f0` (2026-09-16) added the rule to prefer code over editing `SampleScene.unity`.

## Decision

- `*.unity`, `*.prefab` and `*.asset` merge through UnityYAMLMerge; `tools/git/setup.ps1` (or `.sh`) wires the driver, `core.hooksPath` and `rerere` once per clone.
- The pre-commit hook reverts a staged scene whose whole diff is cosmetic.
- Each task runs on its own branch, ideally in its own sibling worktree; one session owns a checkout and its Editor at a time. Jake playtests from a separate worktree he moves himself.
- Scene and prefab YAML is edited only when no code change can do it ([ADR 0004](0004-code-first-unity-wiring.md)).

## Consequences

- Pulling while an Editor is open is safe once auto-refresh is off.
- The churn guard needs a working Python. On Windows the hook now tries the `py` launcher first, because `python` can be the Microsoft Store stub, which made the guard skip silently on Jake-PC (found 2026-12-09).
