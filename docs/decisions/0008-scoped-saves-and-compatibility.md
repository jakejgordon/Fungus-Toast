# 0008: Scoped saves and save compatibility

- **Status:** Accepted (backfilled 2026-10-29 from `SAVE_COMPATIBILITY.md` and `GameManager.ScopedStorage`)
- **Details:** [SAVE_COMPATIBILITY.md](../../FungusToast.Core/docs/SAVE_COMPATIBILITY.md)

## Context

Players keep campaign and solo saves across releases, and the developer plays the same game in the Editor and in local builds on the same machine.

## Decision

- Saves are Unity JSON files under `Application.persistentDataPath` (`%USERPROFILE%\AppData\LocalLow\jakejgordon\Fungus Toast` on Windows).
- Release (non-debug, non-Editor) builds use the `production/` subfolder; the Editor and debug builds use the root folder. `ScopedStorage` in `GameManager.cs` decides the scope.
- Changes to save models, persisted IDs or enums, or restore flow follow `SAVE_COMPATIBILITY.md`, including migration where needed.

## Consequences

- Development play never touches a player-style production save.
- Editor play **does** overwrite the developer's own root `solo_save.json` and `campaign_save.json`. Automated play-mode tests must back them up first and restore them afterward (see `UNITY_AGENT_TESTING.md`).
