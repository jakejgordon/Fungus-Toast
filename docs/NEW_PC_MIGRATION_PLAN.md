# Fungus Toast: migrating development to the new PC

_Prepared 2026-12-09 from a read-only inspection of `C:\Users\jakej\FungusToast` on the current (MSI) PC. No secret values were read, copied or recorded here, only where they live and what they are called._

## TL;DR

- **There are no SSH deploy keys in this setup.** The repo remote is HTTPS (`https://github.com/jakejgordon/Fungus-Toast.git`), so GitHub auth is your Git Credential Manager sign-in, not a key file.
- **The only real deploy credential on this PC is the itch.io butler credential** (from `butler login`, or a `BUTLER_API_KEY` environment variable). Don't copy it: log in fresh on the new PC, then revoke the old one.
- **CI secrets (`UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`) live in GitHub**, and the Unity Cloud Build env vars live in Unity Cloud. Neither needs moving.
- **Some work exists only on this PC**: one unpushed commit, several local-only branch names, and five worktrees that may hold uncommitted changes. Push those before you wipe anything (step 1).
- Everything else is reinstall + clone + a couple of gitignored config files.

---

## 1. Before you leave the old PC: rescue local-only work

> **Status 2026-12-09: done.** Every worktree was checked; nothing local-only is left that isn't on GitHub.
>
> - `claude/relaxed-pare-6e9fef` (commit `0e6ae7a`) is pushed to `origin/claude/relaxed-pare-6e9fef`.
> - `agents/fix-scrunched-buttons-and-rewards-ui` had uncommitted edits to `UI_EndGamePanel.cs` (hide the Inspect Board toggle on campaign reward screens, wider dock buttons, no-wrap button labels). They are committed as WIP `7fada4c` and pushed to `origin/agents/fix-scrunched-buttons-and-rewards-ui`. Unverified in Unity, and the branch is based on May 2026 main, so expect to rebase or reapply it.
> - The other three worktrees (`awesome-kepler-f88f08`, `null-reference-warnings-3e59f9`, `fix-tooltip-positioning`) were clean, and their HEADs are already in `origin/main`.
> - Local-only branch names that weren't pushed (their commits are all on GitHub already): `claude/butler-itch-publish-prompt-0e2caf`, `claude/font-contrast-selected-options-649d7a`, `claude/gifted-bardeen-ef4d52`, `claude/next-3-upgrades-0ade10`, `claude/null-reference-warnings-3e59f9`, `fix/tooltip-positioning`. Nothing is lost if they're never recreated.
>
> The table below is the original pre-migration inventory.

| Item | State today | Action |
|---|---|---|
| Branch `claude/relaxed-pare-6e9fef` | **1 unpushed commit** (`0e6ae7a` "Refresh the stale candidate genome example…"), checked out in `.claude/worktrees/gifted-bardeen-ef4d52` | `git push -u origin claude/relaxed-pare-6e9fef`, or delete it if you no longer want it |
| Local branches with no upstream: `agents/fix-scrunched-buttons-and-rewards-ui`, `claude/butler-itch-publish-prompt-0e2caf`, `claude/font-contrast-selected-options-649d7a`, `claude/gifted-bardeen-ef4d52`, `claude/next-3-upgrades-0ade10`, `claude/null-reference-warnings-3e59f9` | Their commits already exist on GitHub under other refs, but these branch names don't | Push the ones you still care about; delete the rest |
| `fix/tooltip-positioning` | 889 commits behind `main`, worktree at `C:\Users\jakej\FungusToast.worktrees\fix-tooltip-positioning` | Probably stale; delete unless it has uncommitted work |
| Worktrees: `C:\Users\jakej\FungusToast.worktrees\*` (2) and `FungusToast\.claude\worktrees\*` (3) | I couldn't check these for uncommitted changes from here | In each: `git status`. Commit and push anything you want, then `git worktree prune` |
| `main` | In sync with `origin/main` at `21fb1d8` | Nothing to do |

Quick check from the repo root (PowerShell):

```powershell
git log --branches --not --remotes --oneline   # anything listed is unpushed
git worktree list
git stash list                                  # currently empty
```

## 2. Install tools on the new PC

| Tool | Version / notes | Why |
|---|---|---|
| Git for Windows | Current, with Git Credential Manager (default) | Repo; HTTPS auth via browser sign-in |
| Unity Hub | Current | Editor and license management |
| **Unity Editor 6000.6.8f1** (revision `237b6593792b`) | Install exactly this. The project moved from 6000.5.1f1 to 6000.6.8f1 on 2026-12-09 to match Scrapvolution. Modules: **Windows Build Support (Mono)**. Optional: Mac Build Support (Mono) | `ProjectVersion.txt`; the publish script and the SmartMerge config both look for `C:\Program Files\Unity\Hub\Editor\6000.6.8f1\` |
| Unity CLI (`unity.exe`) | Comes with the `com.unity.pipeline` package flow; ends up at `%LOCALAPPDATA%\Unity\bin\unity.exe` | Used by `.mcp.json` / `.codex/config.toml` for the Unity MCP bridge and `scripts/unity_smoke.ps1` (see `docs/UNITY_AGENT_TESTING.md`) |
| .NET 8 SDK | Builds `net8.0` and `netstandard2.1` projects | Core, Simulation, tests |
| PowerShell 7 (`pwsh`) | | `tools/git/setup.ps1`, release and smoke scripts |
| Python 3.12 | Old PC: 3.12.1 at `%LOCALAPPDATA%\Programs\Python\Python312` | Tools in `scripts/`, `tools/`, and `FungusToast.Analytics` |
| butler (itch.io) | Latest; on `PATH`, or set `BUTLER_PATH` | Windows itch.io publishing |
| IDE | Visual Studio 2022 / Rider / VS Code (the project has both IDE packages) | |
| Claude Code / Codex | Optional | The repo has `.mcp.json`, `.codex/config.toml`, `.agents/skills/` |

## 3. Clone and set up the repo

```powershell
cd C:\Users\<you>
git clone https://github.com/jakejgordon/Fungus-Toast.git FungusToast
cd FungusToast
pwsh tools/git/setup.ps1            # hooks path, rerere, Unity SmartMerge driver (run after Unity is installed)
pwsh scripts/link-claude-skills.ps1 # mirrors .agents/skills into .claude/skills (gitignored)
dotnet restore FungusToast.sln      # required: the publish script builds with --no-restore
py -3.12 -m venv .venv
.\.venv\Scripts\pip install -r FungusToast.Analytics/requirements.txt
```

Then open `FungusToast.Unity` in Unity Hub with 6000.6.8f1. The first import rebuilds `Library/`, so don't copy `Library/` from the old PC.

**If your Windows username on the new PC isn't `jakej`:** the paths are portable except `.mcp.json` and `.codex/config.toml`, which hard-code `C:\Users\jakej\AppData\Local\Unity\bin\unity.exe`. Update those (and commit, or keep a local override).

## 4. Secrets and credentials checklist

The rule: **regenerate on the new PC and revoke on the old one.** Only copy a file when it holds no secrets.

| # | Credential | Where it lives today | Used by | New PC action | Old PC / cleanup |
|---|---|---|---|---|---|
| 1 | **itch.io butler login** | `butler login` stores it under `%APPDATA%\itch\` (butler creds), and/or a `BUTLER_API_KEY` **User or Machine environment variable**. The script checks both. | `scripts/publish_itch_release.ps1` | Run `butler login` (opens browser) **or** create a new API key at itch.io → Settings → API keys and set it as a User env var `BUTLER_API_KEY`. Don't copy the old one. | Revoke the old PC's key at itch.io → Settings → API keys. Run `butler logout` on the old PC and remove its `BUTLER_API_KEY` env var. |
| 2 | **GitHub auth** | Git Credential Manager (Windows Credential Manager) for `github.com`. No SSH keys are used by this repo. | clone/push | Sign in on the first `git push` (browser flow). If you use `gh` CLI, `gh auth login`. | Remove the `git:https://github.com` entry from Windows Credential Manager. Review github.com → Settings → Applications / Personal access tokens / SSH keys and delete anything that belongs only to the old PC. |
| 3 | **Unity account + license** | Unity Hub sign-in; Personal license activation on this machine | Editor, batch builds | Sign in to Unity Hub and activate Personal | Unity Hub → Preferences → Licenses → **Return license** on the old PC so the seat is freed |
| 4 | GitHub Actions secrets `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD` | GitHub repo → Settings → Secrets and variables → Actions | `.github/workflows/build-macos.yml` (GameCI) | **Nothing to move.** | Only rotate `UNITY_PASSWORD` if you change your Unity password |
| 5 | Unity Cloud Build env vars (`BUTLER_API_KEY`, `ITCH_TARGET`, optional `BUTLER_PATH`) | Unity Cloud dashboard for the project | `FungusToast.Unity/ci/deploy-itch.sh` (macOS path) | **Nothing to move.** | If its `BUTLER_API_KEY` is the same key the old PC used, item 1's revocation breaks it. Give Cloud Build its own key first. |
| 6 | `OPENAI_API_KEY` (optional) | Env var, only if you set one up for the `gpt-image` icon path in `FungusToast.Core/docs/MOLD_ICON_HELPER.md` | Icon generation | Create a new key if you need it | Revoke the old key in the OpenAI dashboard and remove the env var |
| 7 | Unity Cloud project link (`cloudProjectId`, `organizationId`) | Committed in `ProjectSettings.asset` | Unity services | Nothing to move; it follows the repo once you sign in to Hub | |

### Not secret, but gitignored: copy these by hand

| File / folder | Contents | Action |
|---|---|---|
| `scripts/itch-release.local.json` | `itchTarget`, `channel`, `buildOutputPath` only. **No credentials.** | Copy as-is, or recreate it from `scripts/itch-release.example.json` |
| `.claude/settings.local.json` | Your Claude Code permission allowlist | Copy if you want the same permissions |
| `.vscode/settings.json`, `.vscode/tasks.json` | Editor settings and tasks | Copy if you use VS Code |
| `FungusToast.Unity/UserSettings/` | Editor layout and prefs | Optional |
| `TEMP/`, `Builds/devlog-1.37.0.md` | Scratch work, devlog drafts, bakeoff results | Copy anything you want to keep (USB or cloud drive) |
| `%USERPROFILE%\AppData\LocalLow\jakejgordon\Fungus Toast\` | Dev save games (the smoke script backs these up and restores them) | Copy if you want your test saves |

Don't copy: `Library/`, `obj/`, `bin/` (except the tracked Core DLL, which comes with the clone), `.venv/`, `Logs/`, `Builds/local`, `Builds/itch` (all regenerated).

## 5. Verify on the new PC

1. `dotnet build FungusToast.sln`, then `dotnet test FungusToast.Core.Tests` and `dotnet test FungusToast.Simulation.Tests`.
2. Open the project in Unity 6000.6.8f1. Expect a clean import and no compile errors. Play a quick custom game.
3. With the Editor open: `pwsh scripts/unity_smoke.ps1` (checks the Unity CLI/MCP bridge and the menu-to-game path).
4. Close Unity, then run `pwsh scripts/publish_itch_release.ps1 -BuildOnly`. This should produce `Builds/itch/windows/FungusToast.exe`. Launch it.
5. Run `pwsh scripts/publish_itch_release.ps1 -PublishOnly -DryRun`. This exercises butler auth and the itch target **without uploading** (it still requires `version.txt` > `last-deployed-version.txt`, so do this when the next version bump happens, or skip and just run `butler status <itchTarget>` to confirm auth).
6. Make a trivial commit on a scratch branch, push it, then delete it. That confirms GitHub auth and the pre-commit hook.
7. Optional: trigger **Build macOS release** in GitHub Actions to confirm the CI secrets still work (they don't depend on your PC).

Nothing gets pushed to itch.io for real without your explicit go-ahead for that release (ADR 0010).

## 6. Decommission the old PC

Do this only after step 5 passes on the new PC:

1. Confirm step 1 is done (no unpushed commits, worktrees clean or pruned).
2. itch.io: revoke the old API key; `butler logout`; delete the `BUTLER_API_KEY` env var.
3. GitHub: remove the credential from Windows Credential Manager, and remove any SSH keys or PATs that were only for that PC.
4. Unity Hub: return the license, then sign out.
5. OpenAI (if used): revoke the old key.
6. Sign out of Claude / Codex desktop apps on the old PC, and remove the old device's folder approvals in the Claude app if you no longer want it reachable.
7. Then delete or wipe `C:\Users\jakej\FungusToast` and the `FungusToast.worktrees` folder.

## Things I couldn't see from the repo folder (check these yourself)

- Whether a `BUTLER_API_KEY` env var exists. Check without printing it: `[bool][Environment]::GetEnvironmentVariable('BUTLER_API_KEY','User')`
- Whether `~\.ssh` holds keys you use for GitHub or anything else
- Uncommitted changes inside the five worktrees
- Untracked files under `art-source/` (only 15 files there are tracked); source art like `.psd`/`.kra` may exist only locally
