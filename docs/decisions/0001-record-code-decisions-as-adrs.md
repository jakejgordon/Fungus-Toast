# 0001: Record code decisions as ADRs

- **Status:** Accepted
- **Date:** 2026-10-29

## Context

Fungus Toast's structural rules were spread across a long router file and many helper docs. Agents starting cold could find the rules, but not why they exist, and there was no single place to see which decisions were settled. Jake's other project, Scrapvolution, keeps these as numbered architecture decision records, and he asked for the same here.

## Decision

- Code-structure decisions live as numbered ADRs in `docs/decisions/`, indexed by [README.md](README.md).
- An ADR records context, the decision, and its consequences. Detailed procedures stay in the helper docs the ADR links.
- A structural change (new project or layer boundary, persistence format, test or release approach, agent workflow) comes with a new ADR in the same change.
- Settled decisions are reversed only by a superseding ADR.

## Consequences

- `AGENTS.md` links the index, so every agent sees settled decisions within two hops.
- Rules that already existed were backfilled as ADRs 0002-0010 without changing behavior.
