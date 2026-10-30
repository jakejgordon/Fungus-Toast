# 0010: Release pipeline

- **Status:** Accepted (backfilled 2026-10-29 from `BUILD_INSTRUCTIONS.md` and `ITCH_RELEASE_DEVLOG.md`)
- **Details:** [BUILD_INSTRUCTIONS.md](../../FungusToast.Core/docs/BUILD_INSTRUCTIONS.md), [ITCH_RELEASE_DEVLOG.md](../../FungusToast.Core/docs/ITCH_RELEASE_DEVLOG.md)

## Context

Fungus Toast ships as a free beta on itch.io for Windows and macOS. Jake publishes Windows builds from his own machine.

## Decision

- Windows: `scripts/publish_itch_release.ps1` builds Core and Simulation, builds the player in Unity batch mode (`ReleaseBuildAutomation.BuildWindowsRelease`), and pushes with butler `--userversion`.
- macOS: the `Build macOS release` GitHub workflow (GameCI) or Unity Cloud Build with `FungusToast.Unity/ci/deploy-itch.sh`.
- Versions are `Major.Minor.BugFix` in `FungusToast.Unity/version.txt`. The requester chooses the bump level every time. `last-deployed-version.txt` blocks duplicate or older Windows releases.
- Every public release gets an annotated tag `v<version>`, which is the baseline for the next devlog.
- Nothing is pushed to itch.io without Jake's explicit approval for that release.

## Consequences

- Releases are repeatable from one script; the devlog workflow has a deterministic baseline.
