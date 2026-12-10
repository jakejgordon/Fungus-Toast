# 0015: Nullable reference types are opt-in per file in Unity scripts

- **Status:** Accepted (backfilled 2026-12-09)

## Context

`FungusToast.Core` enables nullable reference types project-wide. Unity generates `Assembly-CSharp.csproj` without a nullable context, and that file must not be edited because Unity rewrites it.

Evidence: commit `1b3b9613` (2026-09-20) found that `MusicTrack.cs` and `MusicTrackCatalog.cs` used `?` on reference types without `#nullable enable`, so every annotation raised CS8632 in the Unity compile. It added the directive and recorded the rule, with the no-new-warnings bar for Unity compile validation, in the repository instructions; the rule is an AGENTS.md hard rule.

## Decision

- A Unity script that uses `?` on a reference type, `null!` or the `!` operator starts with `#nullable enable` as its first line.
- A file without the directive gets no annotations unless the directive is added in the same change.
- Core never carries the directive; it is already on.

## Consequences

- Unity compile health can hold to "no new warnings": CS8632 from a touched file is a defect.
- Nullable coverage in Unity grows file by file as files are touched.
