# Launch readiness audit

Audit of what stands between the current beta (1.37.0) and a formal launch. Written 2026-10-29 by Claude from the checks listed under [What was verified](#what-was-verified). This is a tracking doc: update each item's status as it is resolved, and delete the doc once the launch ships, keeping any lasting decisions as ADRs in [docs/decisions/](decisions/README.md).

## Verdict

The game is in good technical shape. It builds cleanly, all 1,073 rule and simulation tests pass, the Windows release build succeeds with no compiler warnings, and the shipped player starts and plays without errors. Nothing found is a crash or data-loss blocker.

What stands between it and a launch is mostly product work: the campaign onboarding issues still open in the UX tracker, the beta positioning everywhere, a few missing player-facing basics (display settings, crash visibility), and confirming rights and disclosures for the art. The exact list depends on where "formal launch" happens (see [Open question](#open-question-for-jake)).

## What was verified

| Check | Result |
| --- | --- |
| `dotnet build FungusToast.sln` | Succeeded, 0 warnings, 0 errors |
| `dotnet test FungusToast.sln` | Core 776/776, Simulation 297/297 passed |
| Windows release build (`publish_itch_release.ps1 -BuildOnly`, Unity 6000.5.1f1 batch mode) | `Build Finished, Result: Success`, 0 `warning CS` / `error CS` lines in the Unity log |
| Launch the built player windowed | Main menu renders (Custom Game, Campaign, Settings, Credits, Send Feedback, Quit, BETA BUILD badge, 1.37.0). Game Setup opens. Player log: no exceptions; six missing-script warnings |
| Editor play-mode smoke (`scripts/unity_smoke.ps1`) | Menu, setup, mold choice and an 8-player 160x160 game all load; 0 console errors or warnings |
| Unity compile in the Editor (`unity recompile`) | Up to date, 0 errors, 0 warnings |

Not verified: a full game to the end screen, a full campaign run, the macOS build (the GitHub workflow was not run), performance late in a large 8-player game, and behavior on other resolutions and aspect ratios.

## Must fix before launch

1. **Close out the campaign UX remediation.** [observations.md](../UX-Playtest-2026-09-17/observations.md) has 24 observations: 5 Fixed, 2 Rejected, 1 Partially rejected (011), 1 Deferred (003, HUD hierarchy), 13 In progress (004-006, 008-010, 016-018, 020, 021, 023, 024), and 2 not yet triaged (007, 022). Several are first-session problems (core loop not stated in place, purchase affordance, results screen, carry-over and Game 2 continuity). Many have code landed with "pending the maintainer's in-editor pass", so the fastest path is a verification pass that moves finished items to Fixed, then a decision on each remaining one: fix, defer with rationale, or reject.
2. **Decide and update the launch positioning.** The game calls itself a beta in the menu badge, in `ITCH_RELEASE_DEVLOG.md` ("Call it that. Never demo, Early Access, or alpha"), and on the store page. Launch means a version (1.0.0 or keep counting), removing or replacing the BETA BUILD badge, rewriting the itch page and positioning rules, and a launch devlog.
3. **Confirm rights and disclosures for every asset.** Credits name Matthew (artwork) and Chris Howard (music). Mold icons are AI-generated per `MOLD_ICON_HELPER.md`; the source of the sound effects and the toast and plate photographs is not recorded in the repo. Confirm licenses for each, record them (a credits or third-party notices file), and add AI-generated-content disclosure where the storefront requires it (Steam requires one; itch.io has an AI-generated tag).
4. **Play one complete campaign and one complete custom game on the release build.** No full-length run was done in this audit. The automated smoke test now makes the opening cheap to recheck, but the end screen, campaign progression and save resume need a human (or a longer scripted) pass on the actual build.

## Should fix

5. **Display settings.** Settings has audio, tutorial reset and campaign data only. There is no fullscreen or resolution control (the code never sets `Screen.fullScreenMode` or a resolution); players rely on window resizing and Alt+Enter. Add a fullscreen toggle at minimum.
6. **Crash and error visibility.** Nothing captures player exceptions; Send Feedback opens a Google Form. Consider adding the path to `Player.log` (`%USERPROFILE%\AppData\LocalLow\jakejgordon\Fungus Toast\Player.log`) to the feedback flow or the itch page, or an opt-in error report.
7. **Startup warnings.** Six "referenced script is missing" warnings come from dead main-menu objects in `SampleScene.unity` ([ADR 0004](decisions/0004-code-first-unity-wiring.md)). Harmless, but the Phase D cleanup in `FUTURE_IMPROVEMENTS.md` removes them and the dead YAML.
8. **macOS build.** Run the `Build macOS release` workflow for the launch version and test the app on a Mac, including Gatekeeper behavior for an unsigned or un-notarized app.
9. **Unity-side automated tests.** The project has no Unity Test Framework tests. Extending `scripts/unity_smoke.ps1` to play a short game to the end screen (or adding a PlayMode test that does) would catch front-end regressions before each release.
10. **Small visual issue:** on the Choose a Mold screen the selected tile's label ("Selected • Mycelavis") wraps tightly inside the tile.

## Nice to have

- Windows code signing to avoid SmartScreen warnings on first launch.
- Performance check late in a 160x160, 8-player game on a lower-end machine.
- Repository hygiene: `UpgradeLog.htm` is tracked at the root, `tmp_core_corecompile_diag.log` sits untracked at the root, and there are four stale `.claude/worktrees` checkouts plus two sibling worktrees.

## Open question for Jake

Where is the formal launch: a 1.0 on itch.io (where it already lives), or a new storefront such as Steam? Steam adds a store page, capsule art, trailer, Steamworks build upload, AI-content disclosure, a review wait and a likely price decision (the positioning doc says the game stays free), so it changes the list above considerably.
