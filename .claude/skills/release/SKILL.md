---
name: release
description: Checklist for a Fungus Toast itch.io release (version bump, Windows build, butler push, devlog post, tag). Use only when Jake asks for a release by name.
disable-model-invocation: true
---

# Release

Read these docs first; they hold the procedure, and this skill only orders the steps and the stops:

1. `FungusToast.Core/docs/BUILD_INSTRUCTIONS.md`, section "Local itch.io Release Flow"
2. `FungusToast.Core/docs/ITCH_RELEASE_DEVLOG.md` (positioning, voice, provenance and tags)
3. `docs/decisions/0010-release-pipeline.md`

## Stops that need Jake

- **Version level.** Read the first line of `FungusToast.Unity/version.txt` and offer the three next versions (BugFix, Minor, Major). Never pick one yourself, even for a routine upload.
- **Upload.** Never run `scripts/publish_itch_release.ps1` without `-BuildOnly` or `-DryRun` until Jake has said yes to the push in this conversation. A yes to the version is not a yes to the upload.
- **Devlog post.** Draft it from the changes since the last public release and show it to Jake; he posts it.

## Steps

1. Confirm `main` is clean and pushed, and that the work being shipped is merged.
2. Ask for the version level, then update `FungusToast.Unity/version.txt` and commit it.
3. Run `./scripts/publish_itch_release.ps1 -BuildOnly` and smoke-test the build in `Builds/itch/windows` (launch, start a game, open the campaign).
4. Draft the devlog post and the change summary per `ITCH_RELEASE_DEVLOG.md`.
5. After Jake's yes, run `./scripts/publish_itch_release.ps1` (add `-DryRun` first if anything is uncertain). The script refuses to run while a Unity process has this project open, refuses uncommitted changes other than the release's own files, and runs `dotnet test FungusToast.sln` first; fix a failure rather than passing `-SkipTests`. Ask before closing an Editor another session may be using.
6. Commit the updated `FungusToast.Unity/last-deployed-version.txt`, tag the release per `ITCH_RELEASE_DEVLOG.md`, and push only after Jake's yes.
7. Note the macOS follow-up: the macOS build runs from `.github/workflows/build-macos.yml` or Unity Cloud Build, not from this PC.
8. Record the release, version and evidence in `docs/WORKLOG.md`.
