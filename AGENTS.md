# Fungus Toast agent instructions

Shared instructions for every coding agent in this repository (Claude Code, Codex, GitHub Copilot, and others), per [ADR 0006](docs/decisions/0006-agent-instructions.md). `CLAUDE.md` imports this file and adds a short Claude-only section (skills, rules by file, hooks; [ADR 0016](docs/decisions/0016-claude-code-setup.md)), and `.github/copilot-instructions.md` only points here, so the shared rules live in one place. For human dev-environment setup (build prerequisites, testing, git workflow), see [CONTRIBUTORS.md](CONTRIBUTORS.md).

## Where the rules live

- **Code-structure decisions:** [`docs/decisions/`](docs/decisions/README.md). The ADRs record how the code is organized and why. Read the index before adding a project, moving a layer boundary, or changing how Unity, Core, saves, tests or releases work. A new structural decision gets a new ADR in the same change.
- **Documentation map:** [`FungusToast.Core/docs/README.md`](FungusToast.Core/docs/README.md) lists every doc. Task entry docs are listed under [Task entry docs](#task-entry-docs) below.
- **Active issue tracker:** [`UX-Playtest-2026-09-17/observations.md`](UX-Playtest-2026-09-17/observations.md) for the campaign UX remediation (see [Campaign UX remediation](#campaign-ux-remediation)).
- **Handoff and progress:** [`docs/WORKLOG.md`](docs/WORKLOG.md) is the running handoff log. It records what was done and verified, not design truth.
- **Driving the Unity Editor:** [`docs/UNITY_AGENT_TESTING.md`](docs/UNITY_AGENT_TESTING.md) covers the Unity CLI and MCP server: opening the project, play-mode smoke tests, captures, console checks, and the pitfalls that can damage saves or the asset tree.
- **Releases:** follow [BUILD_INSTRUCTIONS.md](FungusToast.Core/docs/BUILD_INSTRUCTIONS.md#local-itchio-release-flow) and draft the post with [ITCH_RELEASE_DEVLOG.md](FungusToast.Core/docs/ITCH_RELEASE_DEVLOG.md). Always ask Jake which version level to bump, and never push to itch.io without his explicit yes in the conversation.

If a task is unclear: match it to a task entry doc below, open the doc whose title names that domain, and fall back to the documentation map.

## Task entry docs

- **Build and validation basics, local itch.io release:** [BUILD_INSTRUCTIONS.md](FungusToast.Core/docs/BUILD_INSTRUCTIONS.md)
- **Player-facing devlogs, public positioning and voice (tagline, beta status, free, tone):** [ITCH_RELEASE_DEVLOG.md](FungusToast.Core/docs/ITCH_RELEASE_DEVLOG.md)
- **Unit tests and canonical test commands:** [TESTING_HELPER.md](FungusToast.Core/docs/TESTING_HELPER.md)
- **Unity Editor automation (CLI, MCP, play-mode smoke tests):** [UNITY_AGENT_TESTING.md](docs/UNITY_AGENT_TESTING.md)
- **Simulation workflows, reproducibility, fairness testing, balance runs:** [SIMULATION_HELPER.md](FungusToast.Core/docs/SIMULATION_HELPER.md) (final balance and campaign calls must be artifact-backed, not console-only)
- **Board background authoring and irregular silhouette baking:** [NEW_BACKGROUND_HELPER.md](FungusToast.Core/docs/NEW_BACKGROUND_HELPER.md)
- **AI strategy authoring and roster metadata:** [AI_STRATEGY_AUTHORING.md](FungusToast.Core/docs/AI_STRATEGY_AUTHORING.md)
- **AI architecture and balance overhaul initiative:** [AI_ARCHITECTURE_BALANCE_OVERHAUL.md](FungusToast.Core/docs/AI_ARCHITECTURE_BALANCE_OVERHAUL.md)
- **Mutation authoring:** [NEW_MUTATION_HELPER.md](FungusToast.Core/docs/NEW_MUTATION_HELPER.md)
- **Mycovariant authoring:** [MYCOVARIANT_HELPER.md](FungusToast.Core/docs/MYCOVARIANT_HELPER.md)
- **Adaptation authoring:** [ADAPTATION_HELPER.md](FungusToast.Core/docs/ADAPTATION_HELPER.md)
- **Campaign systems and progression:** [CAMPAIGN_HELPER.md](FungusToast.Core/docs/CAMPAIGN_HELPER.md)
- **Save/resume compatibility and migrations:** [SAVE_COMPATIBILITY.md](FungusToast.Core/docs/SAVE_COMPATIBILITY.md)
- **Campaign AI curation policy:** [CAMPAIGN_AI_CURATION.md](docs/CAMPAIGN_AI_CURATION.md)
- **Moldiness meta-progression:** [MOLDINESS_HELPER.md](docs/MOLDINESS_HELPER.md)
- **Dominance diagnosis:** [DOMINANCE_DIAGNOSIS_WORKFLOW.md](FungusToast.Core/docs/DOMINANCE_DIAGNOSIS_WORKFLOW.md)
- **Gameplay balance levers and canonical constants:** [GAME_BALANCE_CONSTANTS.md](FungusToast.Core/docs/GAME_BALANCE_CONSTANTS.md)
- **Sound design, storage, triggers:** [SOUNDS.md](FungusToast.Core/docs/SOUNDS.md)
- **Mold icon art generation:** [MOLD_ICON_HELPER.md](FungusToast.Core/docs/MOLD_ICON_HELPER.md)
- **Unity UI architecture and service patterns:** [UI_ARCHITECTURE_HELPER.md](FungusToast.Core/docs/UI_ARCHITECTURE_HELPER.md)
- **Unity code-first migration policy:** [UNITY_CODE_FIRST_MIGRATION.md](FungusToast.Core/docs/UNITY_CODE_FIRST_MIGRATION.md); inventory and order in [UNITY_CODE_FIRST_MIGRATION_PLAN.md](FungusToast.Core/docs/UNITY_CODE_FIRST_MIGRATION_PLAN.md)
- **Tooltips, onboarding, inspection tooltips:** [TOOLTIP_GUIDE.md](docs/ui/TOOLTIP_GUIDE.md)
- **Git worktree and branch workflow:** [GIT_WORKTREE_WORKFLOW.md](docs/GIT_WORKTREE_WORKFLOW.md)
- **Unity scene/prefab staging, churn guard, conflicts:** [UNITY_CONCURRENT_WORKFLOW.md](docs/UNITY_CONCURRENT_WORKFLOW.md)
- **Unity UI style rules:** [UI_STYLE_GUIDE.md](FungusToast.Core/docs/UI_STYLE_GUIDE.md)
- **Technical architecture:** [ARCHITECTURE_OVERVIEW.md](FungusToast.Core/docs/ARCHITECTURE_OVERVIEW.md)
- **Canonical gameplay terminology and state verbs:** [GAMEPLAY_TERMINOLOGY.md](FungusToast.Core/docs/GAMEPLAY_TERMINOLOGY.md)
- **Simulation export analytics:** [FungusToast.Analytics/README.md](FungusToast.Analytics/README.md)
- **Unity-front-end-only overview:** [project-overview.instructions.md](FungusToast.Unity/.github/instructions/project-overview.instructions.md)

## Repository overview

Fungus Toast is a 2D turn-based strategy roguelite where each player is a mold colony competing for the largest share of a slice of toast. It is a free beta on itch.io for Windows and macOS.

- **FungusToast.Core:** deterministic game rules, mutations, AI, simulation-facing logic (Unity-free, netstandard2.1)
- **FungusToast.Simulation:** console runner for many-game simulations and balance validation
- **FungusToast.Unity:** Unity front end (Unity version in `FungusToast.Unity/ProjectSettings/ProjectVersion.txt`), presentation, UI, interaction flow
- **FungusToast.Analytics:** offline analysis tooling for simulation exports

## Hard rules

- Keep gameplay logic deterministic and Unity-free inside `FungusToast.Core` ([ADR 0002](docs/decisions/0002-deterministic-unity-free-core.md)).
- When Core changes, rebuild it and commit the refreshed `FungusToast.Unity/Assets/Plugins/FungusToast.Core.dll` with the source change ([ADR 0003](docs/decisions/0003-core-dll-checked-into-unity.md)). A Core build on Windows copies the DLL automatically; if you built only to test and changed no Core source, restore the DLL, PDB and `FungusToast.Core/bin/Debug/netstandard2.1/FungusToast.Core.dll` with `git checkout --` so no binary churn is committed.
- Do not edit Unity-generated project files such as `Assembly-CSharp.csproj`, `Assembly-CSharp-Editor.csproj`, or `FungusToast.Unity.csproj`.
- Do not upgrade the Unity Editor or move to a new patch version without asking Jake.
- No magic constants for tunable gameplay or UI values. Use the appropriate constants file ([ADR 0005](docs/decisions/0005-no-magic-constants.md)).
- Nullable reference types are per-file in `FungusToast.Unity`. `FungusToast.Core` has `<Nullable>enable</Nullable>` project-wide, but Unity generates `Assembly-CSharp.csproj` without it and that file must not be edited, so a Unity script that uses `?` on a reference type, `null!`, or `!` null-forgiving must start with `#nullable enable` (first line, before the usings) or every annotation raises CS8632. Match the file you are in: add the directive when you introduce the first annotation to a file, and do not add annotations to a file that has no directive without also adding it. In Core, never add the directive; it is already on.
- Prefer minimal, scoped changes over opportunistic refactors. **One sanctioned exception:** when touching a `FungusToast.Unity` area, migrate the Inspector-authored wiring you are already editing there to code, per [UNITY_CODE_FIRST_MIGRATION.md](FungusToast.Core/docs/UNITY_CODE_FIRST_MIGRATION.md) ([ADR 0004](docs/decisions/0004-code-first-unity-wiring.md)). Stay inside that doc's scope.
- When touching Unity UI, follow [UI_ARCHITECTURE_HELPER.md](FungusToast.Core/docs/UI_ARCHITECTURE_HELPER.md). For visuals, layout, buttons, or contrast, use [UI_STYLE_GUIDE.md](FungusToast.Core/docs/UI_STYLE_GUIDE.md) button roles, readability and spacing rules instead of ad hoc styling.
- Never set a text label directly on a raw `Accent.*` or `State.*` fill. Those tokens are mid-tones: they fail light text outright and clear dark text only barely. Use `UIStyleTokens.Badge` (accent blended into the dark surface, accent border, `Text.Primary` label) per `UI_STYLE_GUIDE.md` section 5.12, floor chip labels at 14px, and compute the contrast ratio in **every** state of a stateful control.
- Changes to serialized save models, persisted IDs or enums, or restore flow must follow [SAVE_COMPATIBILITY.md](FungusToast.Core/docs/SAVE_COMPATIBILITY.md) ([ADR 0008](docs/decisions/0008-scoped-saves-and-compatibility.md)).
- Every mutation and non-Bait Mycovariant carries a content profile, per [AI_CONTENT_TAGS.md](FungusToast.Core/docs/second-level/AI_CONTENT_TAGS.md). Tag new content, retag redesigned content, and regenerate the generated catalogs (`MUTATION_CATALOG.md`, `MYCOVARIANT_CATALOG.md`, `CONTENT_TAG_INDEX.md`) with `FUNGUS_UPDATE_CONTENT_CATALOG=1 dotnet test FungusToast.Core.Tests --filter ContentProfiles` in the same change; never edit those catalogs by hand. Every coverage candidate needs a recorded decision per [AI_COVERAGE_DECISIONS.md](FungusToast.Core/docs/second-level/AI_COVERAGE_DECISIONS.md); the same test run prints ready-to-paste records.
- Never commit scratch or debug output anywhere tracked. Put it in the repo-root `TEMP/` folder, which is gitignored.
- Never use `git add -A` or `git add .`; stage files by explicit path. For any Unity scene or prefab change, follow [UNITY_CONCURRENT_WORKFLOW.md](docs/UNITY_CONCURRENT_WORKFLOW.md), including its rules for unintended diffs, minimal YAML edits, churn-guard verification, and merge conflicts.
- Prefer writing code over editing `SampleScene.unity` (or any `.prefab`). When a change needs a value or wiring that currently lives in the scene as a `[SerializeField]`, move it into code and drop the serialized field, rather than editing the YAML value. A serialized value in the scene overrides the C# default, so changing only the default silently does nothing. Edit the scene file directly only when no code-side change can achieve the result.
- When adding docs, link them into the hierarchy (see [New documentation](#new-documentation)).

## Build and validation

Canonical CLI builds and tests:

```bash
dotnet build FungusToast.Core/FungusToast.Core.csproj
dotnet build FungusToast.Simulation/FungusToast.Simulation.csproj
dotnet test FungusToast.sln
```

See [BUILD_INSTRUCTIONS.md](FungusToast.Core/docs/BUILD_INSTRUCTIONS.md) for platform notes and [ADR 0007](docs/decisions/0007-testing-and-validation.md) for what each layer of validation proves.

### Unity compile validation

The Unity Editor is the authoritative compile surface for Unity-side code. Compile health means **no errors and no new warnings**: after the Editor recompiles, nothing from the files you touched may appear in the warning filter. The known pre-existing warnings are the CS0649 set on `UI_ModeSelectPanelController`; anything else is yours.

Preferred check: with the Editor open, run `unity recompile` and read `unity command console --level warning` ([UNITY_AGENT_TESTING.md](docs/UNITY_AGENT_TESTING.md)). Without the Editor, the offline check is a temp copy of `Assembly-CSharp.csproj` (output paths redirected under `Temp/`, new `.cs` files added by hand since Unity only regenerates the list on refresh) built with VS 2022 `MSBuild.exe <temp>.csproj -restore -p:Configuration=Debug -clp:WarningsOnly`, filtering the output for the touched files, then deleting the temp csproj and its `Temp/` output. Never commit the temp csproj.

### Quick validation checklist

Choose the smallest checklist that matches the change:

- **Core-only gameplay change:** build Core, build Simulation, run tests, run a smoke simulation if gameplay behavior changed.
- **Simulation tooling or CLI change:** build Core and Simulation, run a smoke simulation, confirm expected output and help behavior.
- **Balance or campaign validation change:** build Core and Simulation, run the intended harness, and read the exported artifacts before making a tuning or balance call.
- **Unity-facing change:** build Core (and Simulation if shared behavior changed), confirm Unity compile health, and verify the affected UI or flow in Play Mode with a capture ([UNITY_AGENT_TESTING.md](docs/UNITY_AGENT_TESTING.md)).

## Working rules

- Prefer `FungusToast.Core` for rules, data models, and deterministic mechanics; use `FungusToast.Unity` only for views, controllers, interaction flow, and presentation.
- Reuse the patterns in `ARCHITECTURE_OVERVIEW.md` and `UI_ARCHITECTURE_HELPER.md` instead of inventing new ones.
- Write new `FungusToast.Unity` code code-first (built and wired in C#, no serialized cross-references).
- Report only what you actually ran. Record verification evidence (commands, results, dates) in the tracker or worklog entry for the work.
- Surface conflicts with a documented decision instead of silently changing it. Reversing an ADR needs a new ADR that supersedes it.

## Documentation ownership

When several docs seem relevant, use this precedence:

1. **This file:** top-level router and hard repo rules.
2. **ADRs in `docs/decisions/`:** why the code is shaped the way it is.
3. **Specific helper and workflow docs:** authoritative task instructions.
4. **`FungusToast.Core/docs/README.md`:** complete documentation map.
5. **Tracking docs** such as `docs/WORKLOG.md`: current handoff, not canonical design truth.

Strategy:

- Keep canonical knowledge in normal Markdown docs that humans and every tool can read.
- Use skills only for repeatable execution workflows. The originals live in `.claude/skills/`; `.agents/skills/` holds copies for Codex and other tools, written by `py -3 scripts/sync_skills.py` (CI fails when they differ). Edit only the original, then run the script ([ADR 0016](docs/decisions/0016-claude-code-setup.md)).
- Do not migrate architecture, terminology, or design docs into skills.

## New documentation

Before creating a `.md` file, decide whether an existing doc should be updated instead. A new doc must be linked from this file (task entry docs only) or from another indexed doc such as `FungusToast.Core/docs/README.md`. CI checks that relative links resolve; run `python scripts/check_markdown_links.py` locally.

## Git

- Remote: `https://github.com/jakejgordon/Fungus-Toast.git`. Do not claim work is uploaded until a push succeeds.
- Use a focused task branch, ideally in its own worktree per [GIT_WORKTREE_WORKFLOW.md](docs/GIT_WORKTREE_WORKFLOW.md). One session owns a given checkout and its Unity Editor at a time; never switch another session's checkout or stage its work.
- Commit each verified slice with a clear message, staging files by explicit path.
- Merge verified work into `main` often, at least at the end of each slice, then run the checks for the change on `main` and push it (Jake, 2026-12-10). Keep feature branches short-lived: merge them rather than letting them pile up. [GIT_WORKTREE_WORKFLOW.md](docs/GIT_WORKTREE_WORKFLOW.md#merge-to-main) has the steps.
- Do not open a pull request unless Jake asks for one.

## Campaign UX remediation

- Use `UX-Playtest-2026-09-17/observations.md` as the canonical issue log for the campaign UX remediation effort.
- When working on an observation, update that file with its status, implementation notes, and verification evidence.
- Follow the completion and cleanup instructions in that file. When the remediation effort is complete, remove this entire section from `AGENTS.md` as part of the same change that deletes the issue log.
