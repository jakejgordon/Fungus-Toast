---
paths:
  - "FungusToast.Core/Config/**"
  - "FungusToast.Core/AI/**"
  - "FungusToast.Simulation/**"
  - "scripts/run_campaign_balance.py"
---

# Balance, AI and simulation (ADR 0005, 0009)

- Balance numbers live in the constants files; see [GAME_BALANCE_CONSTANTS.md](../../FungusToast.Core/docs/GAME_BALANCE_CONSTANTS.md).
- A balance, AI or campaign difficulty call rests on exported simulation artifacts you have read, not console output. Use the `validate-campaign-balance`, `diagnose-dominance` or `author-ai-strategy` skill that matches the task.
- Put scratch output in the repo-root `TEMP/` folder, never anywhere tracked.
