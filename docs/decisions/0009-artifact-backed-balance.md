# 0009: Balance calls rest on exported simulation artifacts

- **Status:** Accepted (backfilled 2026-10-29 from `SIMULATION_HELPER.md` and the repository rules)
- **Details:** [SIMULATION_HELPER.md](../../FungusToast.Core/docs/SIMULATION_HELPER.md), [DOMINANCE_DIAGNOSIS_WORKFLOW.md](../../FungusToast.Core/docs/DOMINANCE_DIAGNOSIS_WORKFLOW.md), [AI_ARCHITECTURE_BALANCE_OVERHAUL.md](../../FungusToast.Core/docs/AI_ARCHITECTURE_BALANCE_OVERHAUL.md)

## Context

Game outcomes are probabilistic. Console summaries from a single run have misled balance decisions before.

## Decision

- Final balance, AI roster and campaign calls are made from exported simulation artifacts that were read, not from console output.
- Runs are reproducible: seeds, binary identity and conditions are recorded, and replay checks confirm results where the helper docs require it.
- Scratch outputs go in the gitignored `TEMP/` folder; durable conclusions go in the relevant doc.

## Consequences

- Balance work is slower but auditable, and a later session can replay any recorded result.
