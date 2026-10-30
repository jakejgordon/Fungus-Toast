# 0005: Tunable values live in constants files

- **Status:** Accepted (backfilled 2026-10-29 from the repository hard rules)
- **Details:** [GAME_BALANCE_CONSTANTS.md](../../FungusToast.Core/docs/GAME_BALANCE_CONSTANTS.md), [UI_STYLE_GUIDE.md](../../FungusToast.Core/docs/UI_STYLE_GUIDE.md)

## Context

Balance and UI tuning happen constantly. Literals scattered through rules or views are easy to miss and make simulations hard to compare.

## Decision

- Tunable gameplay values live in Core balance and configuration classes, documented in `GAME_BALANCE_CONSTANTS.md`.
- UI colors, sizes and spacing come from the style tokens (`UIStyleTokens`) and the UI constants described in `UI_STYLE_GUIDE.md`.
- No new magic constants for tunable values in either layer.

## Consequences

- A balance change is a change to one constants file plus the simulation evidence for it (ADR 0009).
