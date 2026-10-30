# 0003: The Core DLL is checked into the Unity project

- **Status:** Accepted (backfilled 2026-10-29 from `BUILD_INSTRUCTIONS.md`)
- **Details:** [BUILD_INSTRUCTIONS.md](../../FungusToast.Core/docs/BUILD_INSTRUCTIONS.md)

## Context

Unity consumes Core as a precompiled plugin rather than as source. Unity-only build environments (Unity Cloud Build, the GitHub macOS workflow) open the project without running `dotnet build` first.

## Decision

- `FungusToast.Unity/Assets/Plugins/FungusToast.Core.dll` and its PDB are tracked in git.
- On Windows, building `FungusToast.Core` runs `PostBuild_CopyAndTouch.bat`, which copies the DLL into the plugin folder and touches a file to force a Unity recompile. On other platforms run `FungusToast.Core/copy_to_unity.sh`.
- A Core source change is committed together with its refreshed DLL.
- `FungusToast.Core/bin/Debug/netstandard2.1/FungusToast.Core.dll` is also tracked as the canonical binary that simulation replay and parity checks compare against.

## Consequences

- Cloud and CI Unity builds are self-contained.
- Every local Core build rewrites the tracked binaries even when no source changed. Agents that build only to test must restore them with `git checkout --` before committing (AGENTS.md hard rules).
