# Fungus Toast Documentation Map

This file is the complete documentation index for the repository.

Use `AGENTS.md` as the top-level router.
Use this file for the full hierarchy, secondary references, and discoverability for docs that are not linked directly from the root router.

## 1. Core Entry Docs

These are the main task-entry documents and are also referenced from `AGENTS.md`.

- `BUILD_INSTRUCTIONS.md` — canonical CLI build commands and platform notes
- `ITCH_RELEASE_DEVLOG.md` — player-facing itch.io release-post workflow and template, plus public positioning and outward voice rules
- `TESTING_HELPER.md` — unit test stack, testing conventions, and canonical test commands
- `SIMULATION_HELPER.md` — simulation workflows, reproducibility, fairness testing, and output conventions
- `NEW_BACKGROUND_HELPER.md` — board background authoring, contour-to-square baking, and irregular silhouette workflow
- `AI_STRATEGY_AUTHORING.md` — AI roster organization, metadata, and strategy authoring patterns
- `AI_ARCHITECTURE_BALANCE_OVERHAUL.md` — active multi-phase AI architecture, experiment, measurement, and roster-overhaul plan
- `NEW_MUTATION_HELPER.md` — mutation authoring workflow
- `MYCOVARIANT_HELPER.md` — entry point for all Mycovariant work
- `ADAPTATION_HELPER.md` — entry point for all Adaptation work
- `CAMPAIGN_HELPER.md` — campaign systems and progression context
- `SAVE_COMPATIBILITY.md` — canonical save/resume compatibility, breaking-change risk, and migration guidance
- `DOMINANCE_DIAGNOSIS_WORKFLOW.md` — controlled analysis workflow for explaining dominance
- `GAME_BALANCE_CONSTANTS.md` — canonical gameplay balance levers and tuning guidance
- `SOUNDS.md` — sound trigger planning, storage conventions, and audio implementation guidance
- `MOLD_ICON_HELPER.md` — board mold icon generation, naming, review, and iteration workflow
- `UI_ARCHITECTURE_HELPER.md` — Unity UI architecture, service extraction, tooltips, and pooling
- `UNITY_CODE_FIRST_MIGRATION.md` — policy for migrating Unity Inspector wiring to code, its scope, and the opportunistic-refactor rule
- `UNITY_CODE_FIRST_MIGRATION_PLAN.md` — inventory, phase ordering, and decision log for applying that policy beyond the main menu
- `UI_STYLE_GUIDE.md` — UI semantic styling rules
- `ARCHITECTURE_OVERVIEW.md` — technical architecture, layer ownership, and runtime patterns
- `GAMEPLAY_TERMINOLOGY.md` — canonical gameplay verbs and domain terminology

## 2. second-level / Supporting Docs

These are intentionally second-hop documents: they are discovered from entry docs rather than from the root router.

### Adaptations
- `second-level/ADAPTATION_TECHNICAL_FLOW.md` — runtime and persistence wiring details

### Mycovariants
- `second-level/MYCOVARIANT_AUTHORING_STYLE.md` — concise mechanics/copy style rules
- `second-level/CONTENT_COPY_CHECKLIST.md` — shared pre-PR checklist for all Mutation, Mycovariant, and Adaptation copy
- `second-level/MYCOVARIANT_TECHNICAL_FLOW.md` — end-to-end technical implementation flow
- `second-level/MYCOVARIANT_PR_CHECKLIST.md` — pre-review completion checklist

### Mutations
- `second-level/MUTATION_PREREQUISITE_GUIDELINES.md` — mutation-category philosophy and prerequisite design rules
- `second-level/SUBSTRATE_ECOLOGY_ROSTER.md` — proposed sixth-category roster, existing-mutation move audit, and whole-tree expansion candidates
- `second-level/SIMULATION_TRACKING_IMPLEMENTATION.md` — simulation-export wiring, observer extensions, and tracking-context implementation map

### AI
- `second-level/AI_COVERAGE_DECISIONS.md` — coverage review: which strategy/content matches need a decision, the decision record, and how to resolve missing, stale, or orphaned decisions
- `second-level/AI_CONTENT_TAGS.md` — content tag vocabulary (capabilities, board conditions, needs/uses/creates/removes/amplifies), coverage-review matching rules, and how to tag or extend
- `second-level/AI_OVERHAUL_PHASE_0_1_AUDIT.md` — completed AI-overhaul vocabulary, roster/name migration inventory, decision-surface audit, reproducibility gaps, risks, and Phase 2 slice order
- `second-level/AI_P3_5_REFERENCE_BASELINE_V1.md` — locked, artifact-backed first AI reference corpus and analysis-version report
- `second-level/AI_P3_5_REFERENCE_BASELINE_V2.md` — corrected post-review reference corpus with version, checksum, replay, and evidence-limit records
- `second-level/AI_P3_5_REFERENCE_BASELINE_V3.md` — post-Phase-5 reference corpus with mandatory mold-matched AI starting Adaptations
- `second-level/AI_PHASE4_ARCHITECTURE_DECISION.md` — preregistered bake-off evidence and decision to retain the revised parameterized AI design
- `second-level/AI_P7_REFERENCE_BANDS_V1.md` — frozen solo-panel contextual performance bands
- `second-level/AI_P8_ROSTER_BEHAVIOR_V1.md` — provenance-stamped observed build comparison for the Proven roster
- `second-level/AI_P8_TARGET_MATRIX_PROPOSAL_V1.md` — proposed solo roster shape and evidence gates for Phase 8 actions
- `second-level/AI_P8_CANDIDATE_SEARCH_PROTOCOL_V1.md` — proposed evidence-bound search lanes for the P8 Hard and Elite gaps

### Content catalogs (generated — do not edit by hand)
- `MUTATION_CATALOG.md` — every mutation with its tags, prerequisites, unlocks, and player-facing strategy usage
- `MYCOVARIANT_CATALOG.md` — every Mycovariant with its tags, availability, and player-facing strategy usage
- `CONTENT_TAG_INDEX.md` — every content tag with the mutations and Mycovariants that carry it
- `CONTENT_COVERAGE_REPORT.md` — every strategy/content candidate match with its score, reasons, and recorded decision
- Regenerate with `FUNGUS_UPDATE_CONTENT_CATALOG=1 dotnet test FungusToast.Core.Tests --filter ContentProfiles`; `ContentCatalogTests` fails while they are stale

### Shared naming
- `second-level/MUTATION_MYCOVARIANT_ADAPTATION_NAMING.md` — naming constraints shared across content systems
- `second-level/UNIT_ASSET_NAMING_CONVENTIONS.md` — naming rules for new Unity source assets such as sprites, icons, and audio files

## 3. Specialized / Secondary References

These are useful for narrower tasks and should remain discoverable here even when not listed in the root router.

- `../../docs/decisions/README.md` — code decision records (ADRs): why the code is shaped the way it is
- `../../docs/UNITY_AGENT_TESTING.md` — driving the Unity Editor from an agent: Unity CLI and MCP server, play-mode smoke test, captures, pitfalls
- `../../docs/GIT_WORKTREE_WORKFLOW.md` — repo-specific Git worktree and branch workflow for isolated bug-fix or feature checkouts
- `../../docs/ui/TOOLTIP_GUIDE.md` — taxonomy for onboarding tooltips, hover tooltips, cell/board inspection tooltips, and related guidance surfaces
- `../../docs/CAMPAIGN_AI_CURATION.md` — durable campaign-AI curation policy and current keep/review guidance for campaign-safe molds
- `second-level/ANIMATION_HELPER.md` — gameplay animation trigger/timing guidance
- `second-level/PLAYER_ACTIVITY_LOG_HELPER.md` — player activity log semantics and aggregation
- `second-level/FUTURE_IMPROVEMENTS.md` — backlog / longer-horizon ideas
- `second-level/UI_POLISH_TASKLIST.md` — UI polish tracker
- `BUILD_INSTRUCTIONS.md` local itch.io release section — Windows-first Unity + Butler release workflow

## 4. Tracking / Operational Docs

These are not canonical design docs, but they are useful for active work.

- `../../docs/WORKLOG.md` — current thread, handoff, progress, and next steps
- `../../docs/NEW_PC_MIGRATION_PLAN.md` — moving development to a new PC: tools, clone and setup, credentials to regenerate and revoke, verification
- `../../docs/LAUNCH_READINESS.md` — launch readiness audit (2026-10-29): what stands between the beta and a formal launch

## 5. Docs vs Instructions vs Skills

Use these roles to keep AI-facing guidance maintainable across Claude Code, Codex, GitHub Copilot, and normal human reading:

- **Markdown docs (`*.md`)** are the canonical source of truth for architecture, terminology, authoring workflows, validation rules, and design intent.
- **Repository instructions** such as `AGENTS.md` are the thin top-level router plus repo-wide guardrails.
- **Path-scoped instructions** should carry subproject or file-pattern rules when behavior differs by area of the repo.
- **Skills** should exist only for repeatable agent workflows where an explicit operating procedure improves execution consistency.

Prefer normal docs over skills when the content is primarily shared reference material.
Prefer skills over normal docs when the content is primarily "do these steps in this order" and is likely to be invoked repeatedly by an agent.
Avoid duplicating the same canonical guidance in both places; skills should point back to the canonical helper docs instead of replacing them.

### Skill source of truth and Codex copies

`.claude/skills/<name>/SKILL.md` is the single canonical, git-tracked source for every skill ([ADR 0016](../../docs/decisions/0016-claude-code-setup.md)). Because it is tracked, Claude Code finds the skills in every clone and worktree without a setup step.

Codex and other tools that read the shared Agent Skills layout read `.agents/skills/`. Those are copies written by:

```bash
py -3 scripts/sync_skills.py          # write the copies
py -3 scripts/sync_skills.py --check  # fail when a copy is missing or stale (CI runs this)
```

The copy drops frontmatter keys only Claude Code understands (such as `disable-model-invocation`). Each copy's `agents/` subfolder (Codex display metadata such as `agents/openai.yaml`) has no original and is left alone. Never edit a copy; Claude Code's guard hook blocks it.

Claude-only additions sit beside the skills: path-scoped rules in `.claude/rules/` load when a matching file is opened, and `.claude/settings.json` runs the guard and stop-check hooks in `tools/claude/`.

## 6. Documentation Hierarchy Rules

- Every important doc should be discoverable from somewhere in the hierarchy.
- The root router (`AGENTS.md`) should list only first-hop entry docs.
- Docs not listed at the root must be linked from a more general doc such as this one or from their parent helper.
- Before adding a new doc, decide whether an existing doc should be expanded instead.
