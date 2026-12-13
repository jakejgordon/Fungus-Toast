# Unity agent testing

How a coding agent opens, inspects, plays and checks `FungusToast.Unity` without a person at the keyboard. This is layer 4 of [ADR 0007](decisions/0007-testing-and-validation.md). Linked from [AGENTS.md](../AGENTS.md). Everything here was verified on Jake's MSI workstation on 2026-10-29 with Unity 6000.5.1f1 and Unity CLI 1.0.0-beta.13. On Jake-PC on 2026-12-09 the `unity` MCP server from `.mcp.json` answered `editor_status` from a running 6000.6.8f1 Editor with Unity CLI 1.3.0; the rest of this guide was not re-run there.

## How it works

The project already includes `com.unity.pipeline` (in `Packages/manifest.json`). When the Editor is open, that package runs a local bridge server. The Unity CLI at `%LOCALAPPDATA%\Unity\bin\unity.exe` talks to it in two equivalent ways:

- **CLI:** `unity command <tool> [--param value] --result-only` from any shell. No configuration needed. This is the simplest route for Claude Code and scripts.
- **MCP server:** `unity mcp --project-path FungusToast.Unity` exposes the same tools to an MCP client. The repository configures it for Claude Code in [`.mcp.json`](../.mcp.json) and for Codex in [`.codex/config.toml`](../.codex/config.toml). The project path is relative, so in a worktree the server talks to that worktree's Editor. Claude Code asks once before enabling a project MCP server.

Both need an open Editor on the checkout. Batch-mode commands (`unity test`, `unity build`, `scripts/publish_itch_release.ps1`) need the opposite: no Editor open on that project.

## One-minute smoke test

```powershell
.\scripts\seed_unity_library.ps1   # fresh worktree only: copies another checkout's Library so the open skips most of the import
unity open FungusToast.Unity        # from the repository root
.\scripts\unity_smoke.ps1
```

[`scripts/unity_smoke.ps1`](../scripts/unity_smoke.ps1) backs up the development saves, mutes the Editor until Play Mode ends, enters Play Mode, captures the main menu, presses **Custom Game**, **Next** (setup) and **Start Game** (mold choice), captures after each press and once the board has settled, writes `console.json`, exits Play Mode, and restores the saves. Output goes to `TEMP/unity-smoke/<timestamp>/`. It exits 1 on any console error or a missing button. Pass `-Clicks` to walk a different path, for example `-Clicks 'Campaign'`.

Read the captures; a passing exit code only proves nothing threw.

## Useful commands

Set `UNITY_PROJECT_PATH` to the project folder (or pass `--project-path`) and `UNITY_NO_BANNER=1`.

| Goal | Command |
| --- | --- |
| Is the Editor connected and idle? | `unity command editor_status` |
| Compile and report errors and warnings | `unity recompile --json` (add `--strict` to fail on warnings) |
| Read the console | `unity command console --level warning --tail 50` |
| Clear the console before a check | `unity command clear_console` |
| Enter and leave Play Mode | `unity command editor_play`, `unity command editor_stop` (audio stays muted, see [Pitfalls](#pitfalls)) |
| Capture the Game view | `unity command capture_game_view` (returns `base64`; decode it yourself) |
| Run C# in the Editor or the playing game | `unity command eval_file --file <path.cs>` |
| Scene hierarchy | `unity command get_scene_hierarchy` |
| List every tool | `unity command --detail compact` or `unity list` |
| Unity tests | `unity command list_tests` / `run_tests` (Editor open) or `unity test FungusToast.Unity --mode EditMode` (Editor closed). The project has no Unity tests yet. |

To press a button, find its visible label and invoke it; this is what the smoke script writes to `FungusToast.Unity/Temp/agent/click.cs`:

```csharp
foreach (var t in UnityEngine.Object.FindObjectsByType<TMPro.TMP_Text>(UnityEngine.FindObjectsSortMode.None)) {
    if (t.text != null && t.text.Trim() == "Start Game" && t.isActiveAndEnabled) {
        var b = t.GetComponentInParent<UnityEngine.UI.Button>();
        if (b != null && b.interactable) { b.onClick.Invoke(); return "clicked"; }
    }
}
return "not found";
```

## Pitfalls

- **Agent Play Mode is silent by default; keep it that way.** The game's sound plays on Jake's speakers. [`AgentPlayModeAudio`](../FungusToast.Unity/Assets/Editor/AgentPlayModeAudio.cs) mutes the Editor (the Game view's Mute Audio switch) whenever Play Mode starts while the Editor is in the background, which is how a CLI or MCP `editor_play` starts it, and restores the previous state when Play Mode ends. Pressing Play in a focused Editor is untouched, and nothing ships in builds. To cover the case where the Editor happens to be focused, run `return AgentPlayModeAudio.MuteUntilPlayModeEnds();` through `eval_file` right before `editor_play`, as the smoke script does. Jake can turn the automatic mute off from **Fungus Toast > Mute Background Play Mode**. Never unmute the Editor yourself.
- **Play Mode overwrites the developer's saves.** The Editor uses the root save folder (`%USERPROFILE%\AppData\LocalLow\jakejgordon\Fungus Toast\solo_save.json`, `campaign_save.json`); release builds use `production/` ([ADR 0008](decisions/0008-scoped-saves-and-compatibility.md)). Starting a game in the Editor replaced Jake's `solo_save.json` during the first test. Back up the `*.json` files before playing and restore them after, as the smoke script does. A local debug or release build launched from `TEMP/` shares the same folders.
- **`capture_game_view --save_path` writes under `Assets/`.** Any path, even an absolute one inside the project, is saved relative to `Assets/`, which creates an untracked asset and `.meta`. Use the inline `base64` result instead, and delete any `Assets/Temp` folder a mistaken call creates.
- **Windows PowerShell mangles quoted arguments** to native programs, so `unity command eval --code "..."` with string literals fails to parse. Write the code to a file and use `eval_file`.
- **Paths for `eval_file` and captures must be inside the project root.** Use `FungusToast.Unity/Temp/agent/` (Unity's own `Temp/` is ignored and cleared on Editor restart).
- **During a domain reload the bridge answers with an error envelope.** Poll `editor_status` until `playMode` is what you expect and `compiling` and `domainReloadInProgress` are false before the next step.
- **Known startup warnings:** six "The referenced script on this Behaviour (Game Object '<null>') is missing!" lines come from dead main-menu subtrees in `SampleScene.unity` ([ADR 0004](decisions/0004-code-first-unity-wiring.md)). They appear in player logs, not as Editor console warnings during the smoke test.
- **Never take Jake's screen while he is using the PC.** A visible Editor, `editor_focus`, or Play Mode in a focused Editor pulls focus from whatever he is doing (on 2026-12-13 it interrupted a game). Prefer batch mode (`-batchmode -nographics`, `unity test`, the release script's `-BuildOnly`) and headless .NET work (Core builds, tests, simulations), and open or drive an Editor only when the task needs one and Jake has not said he is busy on the PC. If he has, wait until he says he is done.
- **Other Unity projects share this PC.** Scrapvolution runs headless Unity sims and passes on Jake-PC at the same time, under `C:\Users\jakej\Scrapvolution` and `C:\Users\jakej\ScrapvolutionWork`. Before starting an Editor, build or batch run, wait only for `Unity.exe` processes whose `-projectPath` is this checkout's own `FungusToast.Unity` (not the `unity.exe mcp` bridge or Unity Hub helpers); never wait for, close or touch another project's Unity processes. Do not start new Unity work while free physical memory is under 8 GB: `[math]::Round((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory / 1MB, 1)` prints it in GB. The release script's Editor guard already follows the first rule.
- **Seed a fresh worktree's Library first.** Its first Unity start otherwise imports everything; run `.\scripts\seed_unity_library.ps1` ([GIT_WORKTREE_WORKFLOW.md](GIT_WORKTREE_WORKFLOW.md#seed-the-unity-library-in-a-new-worktree)).
- **One owner per Editor.** Only one session drives a given checkout's Editor at a time. Close it with `unity close FungusToast.Unity` when finished so batch builds can run.
- **The CLI may report an update.** Ask Jake before running `unity self-update`.
- **Building Core rewrites tracked binaries.** `dotnet build` (and the release script) refresh the Core DLL, PDB and `bin/Debug` copy even when no source changed. Restore them with `git checkout --` if you did not change Core ([ADR 0003](decisions/0003-core-dll-checked-into-unity.md)).

## Windows player check

```powershell
.\scripts\publish_itch_release.ps1 -BuildOnly -BuildOutputPath TEMP/build/windows
```

Close the Editor first. The build takes a few minutes and writes `TEMP/build/unity-release.log`. Launch the player windowed with `-screen-fullscreen 0 -screen-width 1600 -screen-height 900 -logFile <path>` and scan the log for exceptions.
