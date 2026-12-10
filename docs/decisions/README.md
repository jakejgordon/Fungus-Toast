# Code decision records

Code-structure decisions for Fungus Toast, recorded as ADRs (see [ADR 0001](0001-record-code-decisions-as-adrs.md)). [AGENTS.md](../../AGENTS.md) points here.

ADRs 0001-0010 were backfilled on 2026-10-29 from rules that were already settled and enforced in the repository docs (`.github/copilot-instructions.md`, `ARCHITECTURE_OVERVIEW.md`, `BUILD_INSTRUCTIONS.md`, `SAVE_COMPATIBILITY.md`, `UNITY_CODE_FIRST_MIGRATION.md`, and the simulation helpers). They record those decisions in one place; they do not change behavior. Each one links the helper doc that holds the detailed procedure. ADRs 0011-0015 were backfilled on 2026-12-09 the same way, each citing the commits and docs it rests on.

| ADR | Decision | Status |
| --- | --- | --- |
| [0001](0001-record-code-decisions-as-adrs.md) | Record code decisions as ADRs | Accepted |
| [0002](0002-deterministic-unity-free-core.md) | Game rules live in a deterministic, Unity-free Core | Accepted (backfilled) |
| [0003](0003-core-dll-checked-into-unity.md) | The Core DLL is checked into the Unity project | Accepted (backfilled) |
| [0004](0004-code-first-unity-wiring.md) | Unity wiring moves from the Inspector to code | Accepted (backfilled); migration in progress |
| [0005](0005-no-magic-constants.md) | Tunable values live in constants files | Accepted (backfilled) |
| [0006](0006-agent-instructions.md) | One shared agent instruction file | Accepted 2026-10-29; amended by 0016 |
| [0007](0007-testing-and-validation.md) | Testing and validation layers | Accepted 2026-10-29 |
| [0008](0008-scoped-saves-and-compatibility.md) | Scoped saves and save compatibility | Accepted (backfilled) |
| [0009](0009-artifact-backed-balance.md) | Balance calls rest on exported simulation artifacts | Accepted (backfilled) |
| [0010](0010-release-pipeline.md) | Release pipeline: local Windows build, butler, semantic versions, tags | Accepted (backfilled) |
| [0011](0011-content-profiles-and-generated-catalogs.md) | Content carries AI profiles, and the content catalogs are generated | Accepted (backfilled) |
| [0012](0012-ui-style-tokens-and-contrast.md) | UI colors come from style tokens, and labels never sit on raw accents | Accepted (backfilled) |
| [0013](0013-unity-scene-merge-and-worktrees.md) | Unity scenes merge semantically, cosmetic churn is filtered, tasks run in worktrees | Accepted (backfilled) |
| [0014](0014-pinned-unity-editor-version.md) | The Unity Editor version is pinned and changes only at Jake's request | Accepted (backfilled) |
| [0015](0015-per-file-nullable-in-unity.md) | Nullable reference types are opt-in per file in Unity scripts | Accepted (backfilled) |
| [0016](0016-claude-code-setup.md) | Claude Code setup: tracked skills, a Claude-only section, rules by file, hooks | Accepted 2026-12-09 |

## Other decision records

Some areas keep their own decision logs. They stay where they are; a new ADR should link them rather than copy them.

- [AI_PHASE4_ARCHITECTURE_DECISION.md](../../FungusToast.Core/docs/second-level/AI_PHASE4_ARCHITECTURE_DECISION.md): retain the revised parameterized AI design.
- [AI_COVERAGE_DECISIONS.md](../../FungusToast.Core/docs/second-level/AI_COVERAGE_DECISIONS.md): per-content AI coverage decisions.
- [UNITY_CODE_FIRST_MIGRATION_PLAN.md](../../FungusToast.Core/docs/UNITY_CODE_FIRST_MIGRATION_PLAN.md): code-first migration decision log.
- [MYCELIAL_LAB_PENDING_DECISIONS.md](../MYCELIAL_LAB_PENDING_DECISIONS.md): open design questions for the Mycelial Lab.
- [UX-Playtest-2026-09-17/observations.md](../../UX-Playtest-2026-09-17/observations.md): per-observation fix, defer and reject decisions for the campaign UX remediation.

## Writing a new ADR

Copy the shape of an existing ADR: number, title, status, date, context, decision, consequences. Use the next free number, add a row to the table above, and link the ADR from any helper doc it governs. To reverse a decision, write a new ADR that supersedes the old one and update the old one's status; do not rewrite history.
