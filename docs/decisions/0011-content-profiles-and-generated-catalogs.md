# 0011: Content carries AI profiles, and the content catalogs are generated

- **Status:** Accepted (backfilled 2026-12-09; approved by Jake 2026-10-04 per `AI_CONTENT_TAGS.md`)
- **Details:** [AI_CONTENT_TAGS.md](../../FungusToast.Core/docs/second-level/AI_CONTENT_TAGS.md), [AI_COVERAGE_DECISIONS.md](../../FungusToast.Core/docs/second-level/AI_COVERAGE_DECISIONS.md)

## Context

AI strategies are authored by hand, so a new or redesigned mutation or Mycovariant could ship without any strategy that knows how to use it. The coverage review needed a machine-readable description of what each piece of content does on the board.

Evidence: commit `9e6e8c9c` (2026-10-04, "tag every mutation and mycovariant with content profiles") added the tag vocabulary, profiles on all 42 mutations and every non-Bait Mycovariant, and `ContentCatalogTests` that generate and guard the catalogs. Commit `0317f44e` (2026-10-05) made every coverage candidate need a recorded decision, and `d90c0854` (2026-10-07) calibrated the scoring and recorded the first decisions. `AI_CONTENT_TAGS.md` records the approval as "Approved 2026-10-04 (Jake)", and the rule has been an AGENTS.md hard rule since.

## Decision

- Every mutation and non-Bait Mycovariant carries a `ContentProfile` in its definition (`FungusToast.Core/ContentProfiles/`). Bait Mycovariants stay untagged.
- `MUTATION_CATALOG.md`, `MYCOVARIANT_CATALOG.md`, `CONTENT_TAG_INDEX.md` and `CONTENT_COVERAGE_REPORT.md` in `FungusToast.Core/docs/` are generated from the definitions with `FUNGUS_UPDATE_CONTENT_CATALOG=1 dotnet test FungusToast.Core.Tests --filter ContentProfiles` and are never edited by hand.
- Every coverage candidate has a recorded `CoverageDecision`; the tests fail on missing, stale, orphaned or malformed records.

## Consequences

- Content changes carry a small extra step: retag, regenerate, record decisions. The tests catch a missed step.
- The catalogs are a trustworthy reading surface for people and agents because they cannot drift from the code.
- Claude Code's guard hook blocks hand edits to the catalogs, and its stop hook flags definition changes with no regenerated catalog ([ADR 0016](0016-claude-code-setup.md)).
