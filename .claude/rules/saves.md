---
paths:
  - "FungusToast.Core/Persistence/**"
  - "FungusToast.Unity/Assets/Scripts/Unity/Campaign/CampaignState.cs"
  - "FungusToast.Unity/Assets/Scripts/Unity/Campaign/CampaignSaveService.cs"
  - "FungusToast.Core/**/*Ids.cs"
---

# Saves and persisted IDs (ADR 0008)

Changing a serialized save model, a persisted ID or enum, or the restore flow follows [SAVE_COMPATIBILITY.md](../../FungusToast.Core/docs/SAVE_COMPATIBILITY.md): append enum values without renumbering, keep aliases or an explicit migration for any renamed ID or field, and say in the report which existing saves the change affects.
