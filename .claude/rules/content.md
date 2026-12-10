---
paths:
  - "FungusToast.Core/Mutations/**"
  - "FungusToast.Core/Mycovariants/**"
  - "FungusToast.Core/Campaign/Adaptation*.cs"
  - "FungusToast.Core/ContentProfiles/**"
---

# Mutations, Mycovariants and Adaptations (ADR 0011)

You are editing game content. Use the matching skill even if the task began as something else: `create-mutation`, `create-mycovariant` or `create-adaptation`.

- Every mutation and non-Bait Mycovariant carries a content profile; tag new content and retag redesigned content ([AI_CONTENT_TAGS.md](../../FungusToast.Core/docs/second-level/AI_CONTENT_TAGS.md)).
- Regenerate the catalogs with `FUNGUS_UPDATE_CONTENT_CATALOG=1 dotnet test FungusToast.Core.Tests --filter ContentProfiles`; never edit them by hand (a hook blocks it).
- Every coverage candidate needs a recorded decision ([AI_COVERAGE_DECISIONS.md](../../FungusToast.Core/docs/second-level/AI_COVERAGE_DECISIONS.md)); the same test run prints ready-to-paste records.
- Player-facing names and copy follow [GAMEPLAY_TERMINOLOGY.md](../../FungusToast.Core/docs/GAMEPLAY_TERMINOLOGY.md).
