# Fungus-Toast Worklog

## Release script safeguards from Scrapvolution — 2026-12-13

- `scripts/publish_itch_release.ps1` now, on a publishing run (not `-BuildOnly` or `-PublishOnly`), refuses uncommitted changes other than the release's own files and runs `dotnet test FungusToast.sln` before building (`-SkipTests` to skip). Checked the guard function against real checkouts: it refused a modified script and an untracked file and passed the clean main checkout; the Core DLL/PDB churn a build writes is allowed.
- The test gate found `main` red: `Campaign_preset_strategies_measure_inside_their_intended_band` failed because `CMP_Bloom_CreepingRegression_Elite` now measures inside its band (after 2cfe8b0c). Removed it from the acknowledged list; `dotnet test FungusToast.sln` passes, 802 + 313.

## Practices taken from Scrapvolution — 2026-12-13

Compared tooling with Scrapvolution (`C:\Users\jakej\Scrapvolution`) and took three things:

- `scripts/seed_unity_library.ps1` copies another checkout's Unity Library into a fresh worktree, leaving out lock files and Bee build graphs (Scrapvolution's C810 lesson); `open_unity_project.ps1` runs it. Measured with `-batchmode -nographics -quit`, three Scrapvolution sims running: seeded 51 s (copy 8 s), unseeded 112 s; both exited 0.
- `docs/UNITY_AGENT_TESTING.md` pitfalls: don't take Jake's screen while he uses the PC (moved here from Claude's memory); share the PC with Scrapvolution's Unity jobs (wait only for this project's Unity, 8 GB free-memory floor), using the text Scrapvolution wrote for us.
- `CLAUDE.md`: Scrapvolution's C696 advice on threads and credits (one job per thread, hand off through this worklog instead of parking).
- Told Scrapvolution what we do better in its `docs/plans/notes-from-fungus-toast.md`.
- Found, not fixed: every fresh worktree's first Unity open deletes `Assets/Scripts/Unity/ForceRecompile.cs.meta` (the `.cs` is gitignored, the `.meta` is tracked), and Unity logs "YAML Parsing error" for about 20 `Assets/Tiles/Mold/*_64x64.asset.meta` files from 8a719dc0.
- Suggested for the release script, not changed here: refuse to build from a dirty checkout and run the tests first, as Scrapvolution's does.

## itch.io release 1.38.0 — 2026-12-13

- Shipped 1.38.0 (Minor: new icons, text rewrite, Moldiness consolation, campaign retune, large-monitor layout since v1.37.0) to `jakejgordon2/fungus-toast:windows-stable`. Butler: 61.10 MiB patch, build #2699623; `butler status` shows it live as 1.38.0. Release commit 5128ccf1, tag `v1.38.0`, both pushed.
- `scripts/publish_itch_release.ps1` guard fixes (6a5ac267, 309e868f): the Unity CLI MCP server and Unity jobs on other projects (Scrapvolution sims) no longer block the build; an Editor or batch process on this project still does. Checked against the live processes: clear for this project, blocked for a Scrapvolution sim project.
- Not done: no manual smoke launch of the built exe before upload (it would take window focus). macOS build not run (GitHub workflow or Unity Cloud Build). Devlog draft in `TEMP/devlog-1.38.0.md`, for Jake to post.
- Known: `PostBuild_CopyAndTouch.bat` always copies from `bin\Debug`, so a Release-config Core build would copy a stale DLL. The release script builds Debug, so this release is unaffected.

## Full-screen layout fixes on the ultrawide — 2026-12-13

Found in a standalone build of main run full screen at 3440x1440, and fixed:

- **Mutation tree off-centre.** When the inspector fits beside the tree, it now stays docked on the tree's left and the
  workspace starts one inspector width in, so the inspector and tree sit together in the middle of the panel
  (`UI_MutationManager.ConfigureMutationScrollViewRect`, `PositionMutationInspector`).
- **"MUTATION" touching its arrow.** The highlighted phase label is scaled up around its centre; it is now inset by that
  growth so the text stays inside its own rect (`UI_PhaseProgressTracker.InsetForScale`).
- **Mold tooltip covering tiles.** `TooltipTrigger.SetPlacementAnchor` lets a tooltip be placed around another rect; the
  mold tiles use the whole grid, so the tooltip opens beside it.
- **Campaign screen with no panel.** Before the first run the intro and buttons now sit in a titled "Campaign" card, and
  Back is as wide as Start New Campaign.

Verified: Editor recompile with no errors or warnings; a headless release build of the branch run full screen at
3440x1440 with the game muted, checking the campaign screen, mold picker tooltip, board phase tracker and mutation tree
(inspector 495-862 and tree 890-2108 of 2576 display px, centred). The save the run created was removed afterwards.

## Ellipsis font warnings and the Mutation Points header — 2026-12-13

Cause of the "character used for Ellipsis is not available in font asset [LiberationSans SDF]" warnings: TMP (com.unity.ugui
2.6) looks the ellipsis glyph up with the label's base style and never retries the regular face, and LiberationSans SDF has
no bold or italic typeface, so every bold or italic label set to Ellipsis warned and fell back to Truncate. New
`TMPOverflowUtility.SetEllipsisWhereSupported` picks Ellipsis only where TMP can draw it; the six code sites that set
Ellipsis use it, and the shared styling that turns labels bold (`UIStyleTokens` ApplyText, SetButtonLabelColor, dropdown
labels) re-checks it. A temporary log-handler probe named each label: dev-testing and board-size dropdown captions and the
mutation inspector's "Leads to" chips. The game has one font (LiberationSans); the Mutation Points header looked mismatched
because it was 30px regular next to 18px bold header buttons; it is now 24px bold, set in code.
Verified in a muted, unfocused Play Mode run (custom game, mutation tree open): 0 ellipsis warnings (was 14), header
capture at 3440x1440 in `TEMP/font-fix/after/` of the ux-ultrawide worktree. Dropdown captions and chips still truncate
without an ellipsis, as they did before (TMP's fallback).

## Large-monitor UI polish: docked logs, player table, mutation tree — 2026-12-12

Audit at 3440x1440 (Jake's 34" ultrawide), 1920x1080 and 3840x2160. Changes (Unity UI only, code-first):
the activity and global logs dock into the empty bottom of each sidebar when it has at least 240 units free
(open by default, Show/Hide in place) and fall back to the pop-out otherwise (1080p with 8 players); sidebar
width capped at 520 units; player names sit beside the icon in a flexible column at 16px (were 10px under it,
truncated); stat columns narrowed and centred under their headers; YOU chip uses the Badge tokens and sits
under the rank chip; round/occupancy/draft labels in Text.Secondary with bold values; inactive phase steps at
full alpha (0.52 measured about 2.8:1); mutation tree centred with no dead strip when the panel is wide enough,
category headers one shared size (16-26px), Directional Tendrils title readable, flat PanelPrimary fills where
a grey placeholder sprite darkened panels to near black (tree panel, sidebars, inspector Leads-to chips).
Verified: `unity recompile` 0 errors / 0 warnings; Play Mode captures at all three resolutions in
`TEMP/ux-ultrawide/after/` of the worktree (before set in `before/`). The 14 LiberationSans ellipsis warnings
predate this change. Not verified in a standalone full-screen build; the Game view rendered at native 3440x1440.

## Player-facing text audit for mutations, mycovariants and adaptations — 2026-12-12

Branch `ux/text-audit`. Dumped every resolved Name/Description/FlavorText (TEMP/dump) and checked each against the
processors and constants; rewrote 79 strings for concision (effect first, numbers concrete, canonical verbs, no
bread-specific words). Accuracy fixes: Putrefactive Rejuvenation max bonus said "doubled", code is x3 (radius 9);
Hypersystemic Regeneration's 16% Resistant chance is per level; Chemotactic Beacon carried its "Buffed by" line twice;
Catabolic Rebirth's aging applies to any toxin; Putrefactive Resilience is 3 percentage points; Aegis Hyphae grammar.
Report with the full before/after table: `TEMP/text-audit/REPORT.md` (untracked). `dotnet build` Core and Simulation
clean; `dotnet test FungusToast.sln`: Simulation 313 passed, Core 801 of 802, the one failure
(`Campaign_preset_strategies_measure_inside_their_intended_band`) also fails on clean main. Content catalogs
regenerated; Core DLL committed. No Unity files touched; no Editor run.

## Mutation balance sweep after the Anabolic nerfs and engine fixes — 2026-12-11

10,080 games on main cee3670c (84 seeds x 4/6/8 players x Testing + Proven x 20 games; `TEMP/mutbal/run10k.sh`,
artifacts `SimulationParquet/mut10k_s*`, analysis `TEMP/mutbal/analyze10k.py`). Anabolic-first AIs fell from
53-66% to 45-52% win rate; VerdantReclaimer 65%; max-economy AIs rose (EconomyAtAllCosts 58%, HyperEconomyRamp
49%). Controlled rush tests on the same build (unmerged `exp/mutation-rush-tests`, 300 games per lineup): rushing
Compaction Pressure to 5 (+0.46 share vs a Creeping-Mold-first base), Adaptive Expression (+0.43) and Anabolic
Inversion (+0.40) are level, so no single mutation is an outlier now and no further nerf was made. Compaction
Pressure level 1 alone (-0.05) and Aerated Frontier 10 alone (-0.15) carry no value. Report:
https://claude.ai/artifact/PHLztHSfwZ1VufH9MazyRB

## Stages 9-11 harder: stronger lineups and an AI center shift — 2026-12-11

Jake asked for smarter AIs or AI starts closer to the center. Baseline on `1e167d05` reproduced Stages 9-11
30.5/21/37%. Lever A: two 400-game tournaments (proxy plus six AIs drawn from 16 and 14 candidates, Stage 9
and 10 boards, seeds 777/778) found only VerdantReclaimer, AI13 and AI12 out-winning the proxy. Lever B: new
`CampaignAiBalance.StageAiStartingSporeCenterShiftByLevelIndex` (AIs only; Unity `GameManager` and harness);
alone at 6/12/18 tiles it gave Stage 9 27.5/21/29%, Stage 10 18.5/28/23%, Stage 11 17/23/20.5% (noisy). With
the stronger lineups the 12-tile shift lowered all three on the same seed, so both ship: lineups in
CAMPAIGN_HELPER.md and CAMPAIGN_AI_CURATION.md, shift 12 from Stage 9. 100-game confirmation (seed 20260327,
read with `analyze_balance.py`): Stages 5-11 72.5/54/44/31.5/19/10/9%; holdout seed 20261211 for Stages
9-11: 14/15/11%. `dotnet test FungusToast.sln`: Simulation 313 passed; Core 801 of 802, the one failure
(`Campaign_preset_strategies_measure_inside_their_intended_band`, "acknowledged mismatches are resolved")
also fails on a clean `1e167d05` checkout. Unity 6000.6.8f1 recompile 0 errors 0 warnings. The muted Play
Mode smoke test in a fresh worktree Editor reached the main menu with no console errors, but its Custom
Game and Campaign presses did not open the next screen, so no Stage 9 start was checked in Play Mode.
`run_campaign_balance.py` needs PyYAML (installed into the repo-root `.venv`).

## Tougher Stage 9-10 opponents after the engine fixes — 2026-12-11

Jake approved tougher Stage 9-10 opponents. On `cee3670c` the 100-game baseline was Stages 5-11
72/54/58/49/56/43/46%. Changes: AI bonus table 0,0,0,0,0,3,5,6,6; Stage 8 pool, Stage 9 and Stage 10
lineups strengthened (details in CAMPAIGN_HELPER.md). 100-game confirmation (seed 20260327, read with
`analyze_balance.py`): Stages 5-11 72.5/54/44/31.5/30.5/21/37%. Stages 6-8 inside band, Stage 5 2.5 points
over, Stage 9 5.5 over, Stage 10 11 over; Stage 11 now easier than Stage 10. Tests: Core 801, Simulation 313.

## Engine review fixes — 2026-12-11

From the December engine review ([report](https://claude.ai/artifact/AiMSmMCukesHPsdeWVqKmP)), approved by
Jake. Putrefactive Mycotoxin killed every adjacent enemy on every decay roll since `3bd35eaf` (July 2025)
and rarely named a killer; it now draws its own roll against 1.6% per level and assigns the killer from that
roll. `TurnEngine.RunGrowthPhase` returns failed growths, so simulations (and Unity fast-forward) feed Mycotoxin
Tracer its failure bonus, which was always zero there. Determinism: Unity growth and Mycovariant effects use
the seeded gameplay stream, `Player` lost its static unseeded `Random`, the board enumerates cells in tile id
order, and snapshots keep `ControlledTileIds` order. `GameRulesEventSubscriber` holds boards weakly (the
simulator never unsubscribed), and toxin conversion no longer raises `CellReclaimed`. Regression tests in
`FungusToast.Core.Tests/Review/EngineReviewRegressionTests.cs`. `dotnet test FungusToast.sln`: Core 801,
Simulation 313, 0 failed; 5-game 8-player smoke sim ran; Unity 6000.6.8f1 recompile 0 errors 0 warnings, Play
Mode smoke played round 1 into round 2 (only the Editor's own search-index error and the known font warnings).
Fungicide and Mycotoxin Tracer strength changed, so their balance numbers from before this entry are stale.

## Stages 5-8 after the Anabolic payout cap — 2026-12-11

On `efe9f883`, 100 games, seed 20260327, read with `analyze_balance.py`: Stages 5-8 69.5/43/44/31%, all
inside band. No tuning change. Stages 6 and 7 are now about equally hard (within noise).

## Anabolic Inversion payout capped at 2 MP — 2026-12-11

After the first nerf, a controlled "rush" tournament (one MinorEconomy BalancedControl base vs 30 test-only
variants that each rush one mutation first; 1,500 games in an unmerged `exp/mutation-rush-tests` worktree)
still had the Anabolic chain on top: rushing Anabolic Inversion, Latent Polymorphism or Hyperadaptive Drift
(all of which require Anabolic 3) beat the base by +1.0 to +1.3 board share. Single-lever tests on an
8-player economy lineup (seeds 21-23, 300 games each): Latent Polymorphism interest cap 5 -> 3 changed
nothing (the cap rarely binds); `AnabolicInversionMaxMutationPointsPerRound` 4 -> 2 cut the three chain
rushers from 21-26% to 14-17% win rate while the base was unchanged. Applied the cap of 2; the technical
description now reads the cap from the constant (it said "1-5" while the cap was 4). `dotnet test
FungusToast.sln`: Core 795, Simulation 313, 0 failed.

## Stages re-measured after the Anabolic Inversion nerf — 2026-12-11

On `bf3d11ac`, 100 games, seed 20260327, read with `analyze_balance.py`: Stages 5-10 65.5/60/37/30/43/48.5%
(were 70/62/43.5/24/43/45%). Only Stage 6 left its band, so its AI bonus went from +2 to +3
(`CampaignAiBalance` = 0,0,0,0,0,3,3,4,5); rerun: 38% (35-55). Stages 9-10 still easier than Stage 8;
their opponents wait on Jake.

## Anabolic Inversion nerfed to a true catch-up mutation — 2026-12-11

A 3,000-game mutation sweep (Testing + Proven, 4/6/8 players, 25 seeds; scripts in `TEMP/mutbal/`) put
every Anabolic-first AI at the top (53-73% win rate vs a 17% fair share). Jake approved a nerf.
`Player.RollAnabolicInversionBonus` now returns 0 at or above the average colony size (the description
already said "when you trail"), and `AnabolicInversionGapBonusPerLevel` drops from 0.30 to 0.15.
Fixed 8-player Testing lineup, seed 777, 100 games: `TST_BalancedControl_AnabolicFirst` 63% on main;
rule only 56%; rule + 0.15 36% (Autolytic Reclaimer 36%); rule + 0.10 39%; rule + 0.05 42%; mutation
zeroed 13%, which confirms the payout was the driver. Proven lineup, seed 4242: VerdantReclaimer 59%
-> 48% (share 1.79 -> 1.63), AnabolicFirst 28% -> 23%. `dotnet test FungusToast.sln`: Core 795,
Simulation 313, 0 failed. Campaign stages fielding Anabolic AIs need re-measuring by the campaign retune.

## Agent Play Mode is silent by default — 2026-12-11

Jake asked for agent development without sound. `FungusToast.Unity/Assets/Editor/AgentPlayModeAudio.cs`
mutes the Editor (`EditorUtility.audioMasterMute`, the Game view's Mute Audio switch) when Play Mode starts
with the Editor in the background, which is how CLI or MCP `editor_play` starts it, and restores the prior
state on exit. Agents also call `AgentPlayModeAudio.MuteUntilPlayModeEnds()` before `editor_play`, as
`scripts/unity_smoke.ps1` now does. Menu toggle: **Fungus Toast > Mute Background Play Mode**. Note that
`audioMasterMute` is a machine-wide Unity preference (`AudioMasterMute_h3604209190` in the registry) that
each Editor reads at startup. Verified in a 6000.6.8f1 Editor on the worktree: compile clean; unfocused
`editor_play` muted and `editor_stop` restored unmuted; with the auto-mute off, the explicit call muted
and restored; a muted baseline stayed muted after play.

## AI stage-bonus starting Adaptations from Stage 6 — 2026-12-11

Jake chose more AI starting Adaptations over more AIs. New Core table
`CampaignAiBalance.StageBonusStartingAdaptationsByLevelIndex` = 0,0,0,0,0,2,3,4,5 (last entry carries
forward), added to the start-difficulty quota in `AIStartingAdaptationResolver`. Unity's PlayerInitializer
passes it by level index; the harness's `CampaignEncounterSetupProvider` now resolves each AI's whole
loadout with the strategy's suggested sets, as the game does (identical to before when the bonus is 0).

Screens (50 games): table +1..+4 gave Stages 6-10 66/50/42/50/42%; +2..+5 gave 54/44/28/38/58%; +6/+8
on Stages 9-10 gave 56/30%, so Stage 9 does not respond steadily. 100-game confirmation (seed 20260327,
read with `analyze_balance.py`): Stages 3-11 98.5/76/70/62/43.5/24/43/45/40% (Stages 3-5 unchanged).
Stages 7-8 in band, 6 slightly above, 9-10 above and easier than 8: they need lineup work.
Unity: compiled with no errors or warnings; a resumed Stage 6 run gave each of the 5 AIs its mold
Adaptation plus 2. Saves and editor prefs restored after.

## Stages 3-7 retuned after the starting-position fix — 2026-12-11

Jake approved retuning against the post-fix numbers (62 / 92 / 86 / 84 / 77% for Stages 3-7). Fifteen
50-game screens, then 100-game confirmation on seed 20260327 read with `analyze_balance.py`
(`campaign_balance_lvl02..08_*_g100_seed20260327`): Stage 3 98.5%, Stage 4 76%, Stage 5 70% (all inside
band), Stage 6 70% (35-55), Stage 7 62.5% (25-45), Stage 8 58% (15-35), Stage 9 74% (10-25). Pools are
listed in `docs/CAMPAIGN_AI_CURATION.md`; only opponent identities changed, not counts. Stage 6-9 still
need a bigger lever; waiting on Jake. The starting-position catalog's favor ranks were measured with the
old opponents and were not regenerated. `dotnet test FungusToast.sln`: Core 792, Simulation 313, 0 failed
(after dropping `TST_AI10_CreepingRegression` from the acknowledged band mismatches, since no preset
fields it now).

## Campaign starts fixed; starting-position catalog regenerated — 2026-12-10

Branch `fix/campaign-start-placement`, approved by Jake. `StartingSporeUtility`'s fallback ranked tiles
by distance from other spores first, so a start failing the 3-tile edge rule sent the first spore to the
board center and later ones to the rim. It now picks the nearest tile to the intended start that keeps
the edge rule and a minimum spacing (`GameBalance.MinimumStartingSporeSpacingLayoutFraction` of the
layout's closest pair), and a preferred start consumes its nearest layout slot.

`scripts/generate_campaign_starting_position_metadata.py` mirrors that fallback, pins simulated starts
to the catalog positions, ranks positions by where the proxy actually started (it grouped by lineup
slot while spores were shuffled, so ranks were noise), and reads parquet in-process. Run it with
`--max-workers 1`: concurrent simulator processes collide on the timestamped output log. Stages 1-3
starts moved inward; every stage's Training window changed.

New baseline (100 games, seed 20260327): Stages 1-7 = 100, 92, 62, 92, 86, 84, 77% (table in
[CAMPAIGN_HELPER.md](../FungusToast.Core/docs/CAMPAIGN_HELPER.md#safe-proxy-validation-targets)).
Stage 3 is now below its band and Stages 4-7 above; retune handed to the UX thread.

Verified 2026-12-10: `dotnet test FungusToast.sln` (Core 792, Simulation 313, 0 failed); Core and Python
placements match on the Stage 1-3 masks; worktree Editor compiled with 0 errors and 0 warnings; Play
Mode started a Training campaign with the human at the catalog's (5, 5) and the AI at (2, 5) (only
console error: the Editor's own search indexer).

## Simulator runs games in parallel — 2026-12-10

Branch `sim/parallel-games`, from the simulation audit. `MatchupRunner` takes `maxParallelGames`
(CLI `--parallel <n>`, default 1); workers claim game indices in order and only the unbroken prefix of
finished games is kept, so a budget or user stop still exports games 0..k. `run_campaign_balance.py`
passes every core by default.

Verified 2026-12-10: `dotnet test FungusToast.sln` (Core 791, Simulation 313, 0 failed). 48-game harness
runs at Stage 3 and Stage 6 with `--parallel 1` and `--parallel 24` gave identical `players.parquet`,
and at Stage 6 every exported parquet file was identical apart from runtime fields. Wall time for 48
games, including the build: Stage 3 21 s to 5 s, Stage 6 20 s to 10 s.

## Campaign encounter rules moved into Core — 2026-12-10

Branch `refactor/campaign-encounter-core`, the first slice of the audit's Core refactor. The pooled AI
lineup and the human's starting position were written once in Unity and again in the simulator's
campaign setup. They now live in `FungusToast.Core/Campaign/CampaignEncounterRules.cs`, which
`CampaignController.BuildResolvedAiStrategyNames`, `GameManager.GetCampaignPreferredStartingPositions`
and `CampaignEncounterSetupProvider` all call. No behavior change.

Verified 2026-12-10: `dotnet test FungusToast.sln` (Core 791, Simulation 310, 0 failed); a 10-game
Stage 3 harness run gives identical `players.parquet` starts, winners and cell counts before and after;
`tools/validate_campaign_variants.py` passes; the worktree Editor compiled with 0 errors and 0 warnings;
Play Mode started a new Training campaign to Stage 1 round 1 (only console error: the Editor's own
search indexer). That capture also shows the Stage 1 start bug: the human starts at the board center.

## Campaign harness simulates real runs; extra draft fixed — 2026-12-10

Branch `audit/simulation-engine`, from the simulation audit Jake approved. The campaign harness used
one fixed lineup, seat, start, mold and Adaptation set per stage on an unmasked board, so its numbers
measured one seat, not the stage. `scripts/run_campaign_balance.py` now writes a campaign encounter
file and the baked mask, and `--campaign-encounter` (`CampaignEncounterSetupProvider`) resolves each
game the way Unity does for a Training start: pooled lineup from the run seed, catalog or authored
human start with the edge rule, random proxy mold with AIs on the rest, X drafted Adaptations on stage
index X, introductory rot, central rot and allowed nutrient patch types. Details in
[SIMULATION_HELPER.md](../FungusToast.Core/docs/SIMULATION_HELPER.md#campaign-balance-harness-note).

`GameSimulator` also ran one Mycovariant draft too many in games that ended on a draft round (13% of
a Stage 3 sample). It now checks the endgame countdown before the draft, as Unity's
`OnRoundComplete` does. This affects every draft-enabled simulation.

Honest baseline, 100 games per stage, seed 20260327, read from `players.parquet`: Stage 1 100%,
Stage 2 100%, Stage 3 98%, Stage 4 80%, Stage 5 59% (all inside their bands), Stage 6 81% (band
35-55%), Stage 7 79% (band 25-45%). The old harness had Stage 4 at 100% and Stage 5 at 86%; Stages 4-5
are not too easy, Stages 6-7 are. Table in
[CAMPAIGN_HELPER.md](../FungusToast.Core/docs/CAMPAIGN_HELPER.md#safe-proxy-validation-targets).

Found, not fixed (waiting on Jake): the starting-position catalog predates the 3-tile edge rule, so on
Stages 1-3 the real game moves the human to the board center and pushes the AIs to the rim.

Verified 2026-12-10: `dotnet test FungusToast.sln` (Core 784, Simulation 310, 0 failed); the new
draft-timing test fails against the old order; `tools/validate_campaign_variants.py` passes; a
4-game Rotten Heart run completes with central rot.

## Stages 2-3 retuned; deferred reward text fixed — 2026-12-10

Jake approved slight tuning. The Medium Beacon AIs were the Stage 3 wall: 50-game screens put the
safe proxy at 60% with InfiltrationSurge, 49% with ToxicTurtle, and 40-54% when a Beacon replaced one
Stage 4 opponent. Beacon-free Stage 3 pairs screened at 96-100%. New pools: Campaign1 =
InfiltrationSurge_Easy + ResilientMycelium; Campaign2 draws 2 of ResilientMycelium, GrowthTempo_Medium,
InfiltrationSurge_Easy. Stage 4 (Campaign3, the Easy start) left alone at 100%, above its 70-90% band.

100-game confirmation, read with `analyze_balance.py` (`campaign_balance_lvl0{1,2}_*_g100_seed*`):
Stage 2 98% (seed 20260327, vs ResilientMycelium), 96% (20261210 and 20261211, vs InfiltrationSurge);
Stage 3 95% (20260327, GrowthTempo + InfiltrationSurge), 99% (20261210, ResilientMycelium +
InfiltrationSurge), 91% (20261211, GrowthTempo + ResilientMycelium), 93% (20261212). All inside 90-100%.

The deferred Moldiness reward screen now says "It carries into all future campaign runs." instead of
promising an adaptation draft when none follows (after a loss), and its info line says "Earn Moldiness
in campaign games". Verified 2026-12-10 in Play Mode with a loss from 5/6 Moldiness; worktree Editor
compiled with no errors or warnings. Saves and editor prefs restored after.

## Replay feedback: loss consolation, income readout, opponent names — 2026-12-10

Branch `feat/replay-feedback`, from Jake's answers to the playtest suggestions. A lost stage now pays
half its clear Moldiness, rounded down (Core `MoldinessProgression.GetConsolationForLostLevel` and
`AwardForLevelLoss`, applied in `CampaignController.OnGameFinished`; no save schema change). A threshold
crossed by a loss is claimed through the existing pending-reward flow from the main menu. The points
counter shows "+N per round" (base income only; chance-based bonuses left out). The scoreboard, results,
draft banner, draft log, winner log line and cell tooltip show the AI's roster name through
`PlayerInspectorContent.GetDisplayName`; `Player.PlayerName` and saves are unchanged.

Campaign harness (safe proxy, 100 games, seeds 20260327 and 20261210), artifacts read with
`analyze_balance.py`: Stage 1 100%; Stage 2 46% vs GrowthTempo, 96% vs InfiltrationSurge; Stage 3 74.5%
and 73% (target 90-100%); Stage 4 100% (target 70-90%); Stage 5 86% (target 50-70%). No tuning changed;
waiting on Jake.

Verified 2026-12-10: `dotnet test FungusToast.sln` (Core 784, Simulation 297, 0 failed); worktree Editor
compiled with no errors or warnings; Play Mode showed "Toxic Turtle" on the scoreboard and results,
"Mutation Points: 5 +5 per round", a forced Stage 3 loss showing "+1 Moldiness" at 1/6 and saving
progress 1, and a loss from 5/6 showing "New reward unlocked!", then "Campaign (Pending Reward)" on the
main menu, and the claimed reward saved (unlock level 1). Saves and editor prefs restored after.
Known nit: that deferred reward screen still says the reward comes "before the normal adaptation draft".

## Claude Code setup on Jake-PC (ADR 0016) — 2026-12-09

Branch `claude/claude-code-setup`. Skill originals moved to tracked `.claude/skills/` (plus a new
`release` skill); `scripts/sync_skills.py` writes the Codex copies in `.agents/skills/`, and CI runs
`--check`. `CLAUDE.md` gained a Claude-only section; `.claude/rules/` adds path-scoped rules;
`.claude/settings.json` runs `tools/claude/guard.py` (PreToolUse) and `tools/claude/stop_check.py` (Stop).
The pre-commit churn guard now tries `py -3` first. Retroactive ADRs 0011-0015 cite their commits.

Verified 2026-12-09: guard blocks `git add -A`, `git -C x add .`, `git commit -am`, `$(git add -A)`,
edits to Unity-generated csproj, generated catalogs and `.agents/skills` copies, and lets explicit
paths, `echo git add -A`, `--amend` and `agents/openai.yaml` through. Stop hook passes on this branch
and blocks a Core source change with no refreshed DLL. `sync_skills.py --check`: 8 skills in sync.
`check_markdown_links.py`: 117 files, no broken links. Unity MCP `editor_status` answered from the
main-folder Editor on 6000.6.8f1 (Unity CLI 1.3.0). Not run: Codex reading the copies, macOS hooks.
Follow-up the same day: the guard also keeps the main checkout on `main` (tested: `checkout -b` and
`-C <main> switch -c` blocked; `checkout main`, `checkout -- <file>` and branching in a worktree allowed).

## Generated replay repaired; 20-pair calibration fully replay-verified — 2026-10-11

Jake approved 40-minute repair/calibration chunk at 22:02 EDT. Source fix
1ea347b1 pushed: publish --candidate-catalog before replay validation/lookup,
without changing ReplayRunner's strict checks. Three new routing tests pass;
full Simulation 297/297 and Core 776/776 pass, zero-warning builds. Built proof
binaries at the committed repair; canonical/Unity DLL and PDB hashes match.
No Core gameplay, balance constants, live roster or v2 candidate changes.

Fresh three-game 40x40 CLI proof strictly replays outcome 02212960d38316ee...
Old binary identity, altered strategy ID and altered definition fingerprint remain
rejected in negative probes; original manifests untouched. Routing bug resolved.

Both preregistered original calibration arms 20/20 complete: same candidate
437618fecf39, seeds 2026101101–2026101120, 120x120, rotate, fixed MaxEconomy,
no nutrients/drafts/starting Adaptations, 900s/arm. Runtime 444.628s/463.024s.
All hashes/sidecars, code identities, conditions (only target name differs),
40 actual starting player records/slots/loadouts, opponent and Core parity pass.

Canonical diagnostic result: normalized-share delta -0.05574, 95% CI
[-0.20704,+0.09556]; wins 30% -> 25%, difference -5pp (CI -27.37..+17.37pp).
Living cells 3636.55 -> 3347.30; rank 1.70 -> 1.75. Frozen regression-stop
upper<-0.05 does NOT trigger; no benefit/non-inferiority/promotion verdict.
This is one bare-board AI matchup, not campaign/proxy difficulty validation.
Filament acquired12/20, triggered11/20, first rounds19–35; 3775 triggers,
7678 bonus cells,3775 sacrifices,3903 net immediate cells; max game817 (20.9%).
Payoff does not equal surviving/incremental strength; exposure remains patchy.
Affordable-unspent phase flags parent11/treatment3, not runner exceptions.

FULL CALIBRATION REPLAY PARITY COMPLETE. Jake authorized continuation until done
at00:48 EDT2026-10-11. Resumed only outstanding verification of existing originals
with same catalog/binaries and --no-build. Both20/20 strict replays pass, exact
outcomes67e7d8c2ca425557...control and5783557b0896694f...treatment. All sidecars/
output hashes, binaries/assembly version, IDs/definitions, deep conditions/seeds,
actual starts/loadouts and Core parity pass. All gameplay columns of all five
Parquet datasets match exactly; only experimentID/timestamp/runtime differ.
Original manifests untouched; no new measurement, pooling or rebuild. Replay wall
times115.415s/114.932s. Source commit1ea347b1 vsreplayHEAD7d5a1bb6 is a recorded
doc/artifact-only metadata difference; actual executable identities remain fixed.
No strict guard relaxed or commit-label override used. No simulations remain live.
Existing canonical estimates preserved, no repeated analysis sample or verdict.
Repair/calibration-verification lane complete; current candidate remains Testing-
only, benefit unproved. Comparison50/Holdout100 remain unrun and separate work;
no live promotion. AddForEvaluation scientific evidence remains open.

Artifacts filament_putrid_early_cal_{control,treatment}_20261010; exact protocol,
state, commands, result, CSV traces and canonical tables:
TEMP/filament-calibration-20261010/{analysis,treatment-analysis}/.
Full details: AI_STRATEGY_AUTHORING.md, Filament calibration investigation.


## Earlier Filament smoke2 complete — exposure gate passed — 2026-10-10

Jake approved the 15-minute replacement smoke chunk at 21:29 EDT. Used the same
v2 candidate 437618fecf39 with fresh seeds 2026101041–2026101045, five pairs,
120x120, rotating slots, fixed TST_BalancedControl_MaxEconomy opponent, no
nutrients/drafts/starting Adaptations, 300-second per-arm caps. No partial reuse.
Catalog regeneration is byte-identical to the saved proposal; retained tested
binaries via --no-build. Runner gates treatment on complete/hash-verified control.
Both arms 5/5 complete; all sidecars/output hashes, binary identities, deep input
controls, seeds, all ten actual starts/loadouts/slots and opponent definition match.
Two candidate contract tests pass again; no source/balance/live-roster changes.

Filament acquired and triggered in 4/5 treatment games (control 0/5), passing the
preregistered >=3/5 joint-exposure gate. Final levels 0/5/4/2/2; first acquisition
rounds absent/18/31/35/33. Totals: 610 triggers, 1,281 bonus cells, 610 source
sacrifices, 671 net immediate cells. Not incremental strategy benefit or final
surviving territory: game2 supplies 629/671 net (93.7%); three acquisitions late.
Runtime control 26.886s/treatment 26.518s. No strength, difficulty or promotion call.

Artifacts: filament_putrid_early_smoke2_{control,treatment}_20261010.
Protocol/commands/run-state/CSV traces/result: TEMP/filament-early-smoke2-20261010/.
Strict treatment replay attempted once, BLOCKED by Unknown strategy set: Generated.
Program's replay branch runs before catalog publication; no replay parity claim.
Fix separately and preserve strict binary/strategy validation. Rebuild changes
binary identity, so proof artifacts must be generated under the corrected build.

NEXT: replay-routing repair, then the earned 20-pair calibration on unused seeds
2026101101–2026101120. Proposed conservative runtime 900s/arm from earlier observed
40.895s max/game plus headroom; keep controls and -0.05 regression-stop rule.
Requires a longer approved chunk (suggest 40 minutes including repair/analysis).
Longer chunk approved at22:02; superseded by the newer calibration handoff above.
Canonical findings/table: AI_STRATEGY_AUTHORING.md, Filament investigation.


## Earlier Filament priority approved — runtime integrity stop — 2026-10-10

Jake approved Filament immediately after Putrid's Tendril backbone, ahead of late
recovery/cascade. Added bounded v2 plan: four Tendril2 goals,Induction2,Filament5,
then unchanged Catabolic Rebirth/Rejuvenation/Cascade goals. Candidate437618fecf39
changes only ordered goals; no live roster,Core behavior or draft/start changes.
Two candidate contract tests pass; full Simulation294/294 passes. Core source
unchanged; rebuild/plugin DLL/PDB hashes synchronized, tracked artifacts refreshed.

Preregistered smoke1: five pairs,120x120,rotate,seeds2026101021–2026101025,fixed
MaxEconomy opponent,no nutrients/drafts/starting Adaptations,120s/arm. Control
reached4/5 before cap (130.868s measured total,32.717s/game); sidecar/output hashes
pass. EXCLUDED integrity-only: no exposure/performance inference. Stopped the
unmatched treatment and verified no owned simulation remains. Do not count the
incomplete control as a candidate win/loss or carry partial rows into a replacement.

Replacement smoke2 was approved at21:29 and completed; see the newer exposure
gate entry above. It used fresh seeds2026101041–2026101045, same controls/gate,
300s/arm based only on timing, with no partial reuse. Conditional20-pair
calibration is unrun; its old240s/arm allowance must be rebudgeted from observed throughput before dispatch.
Exposure gate remains purchase+triggers in at least3/5 games. Generated strict
replay remains separately blocked; no replay/promotion/benefit claim.
Protocol/characterization/integrity-stop JSON: TEMP/filament-early-20261010/.
Canonical plan/profile/protocol: AI_STRATEGY_AUTHORING.md, Filament investigation.


## Filament strategy-fit audit and first reachability stop — 2026-10-10

Jake approved starting growth-AI Filament/Ecology work and asked to identify
likely beneficiaries first. Reviewed coverage decisions, current rules/goal
spines, deterministic Proven/Campaign reports and 2026-08-30 detour evidence.
Putrid Tendrils is the clearest direct Tendril family; Rebirth Furnace/Verdant
Reclaimer are recovery-led follow-ons. Wildfire/Overextender have Easy/Training
role constraints. Coverage scores are compatibility, not measured benefit.

Added one bounded Generated-only plan and regression test: preserve Campaign
Putrid Tendrils' complete eight-goal spine, then append Filament5. Candidate
candidate.cmp-growth-putridtendrils-medium.a4a89329d81f passes static/characterization.
Preregistered reachability smoke: two five-game arms,120x120,rotating slots,
seeds2026101001–2026101005,fixed MaxEconomy opponent,no nutrients/Mycovariants/
starting Adaptations. Both5/5complete; output hashes/sidecars,matching binaries
and all10actualstarts/loadouts verified. Treatment buys CreepingMold3 in5/5
(rounds30–32), but Filament0/5 and zero triggers/bonus cells. Later-goal prerequisites
can consume points before earlier goals finish; this is not a pure mechanic
contrast. Stop the appended proposal: no calibration/comparison/holdout or benefit
claim. Artifacts: filament_putrid_reach_smoke_{control,treatment}_20261010.
Audit/protocol/result: TEMP/filament-fit-20261010/.
Strict treatment replay is BLOCKED: CLI exits1 with "Unknown strategy set: Generated"
despite supplied candidate catalog. No replay parity claim; separate tooling follow-up
recorded. The complete hashed original artifacts still establish zero purchase/trigger.

No live strategy,balance constant,Core rule or coverage disposition changes.
Core776/776 and Simulation293/293 pass. Canonical/plugin binaries refreshed from
unchanged Core source and hashes equal. Fit/cost/profile details are in
AI_STRATEGY_AUTHORING.md under Filament Overdrive fit investigation.

Earlier-priority decision approved by Jake at12:00 on2026-10-10; see the newer
runtime-stop entry above. AddForEvaluation stays open; the no-detour live Campaign
test remains intact.


## Rotten Heart replacement 100-game confirmation — 2026-10-10

Jake requested100games after the Creeping Necro substitution. Used the canonical
campaign harness (level7/rotten-heart/games100/seed20261008, budget240s), with a
TEMP wrapper retaining --no-build and a unique experiment label to avoid overwriting
the prior same-seed artifact. No harness/source edits. Exact previous Core/Simulation
DLL SHA256s verified before execution and in output; same seeds20261015–20261114,
lineup/slots except Necrotoxin→CreepingNecro, real Kaiser mask, central rot, nutrients,
drafts, proxy Adaptations1–6 plus mold baseline and original human-start pool.
Deep causal condition comparison proves only explicit opponent name changed.
100/100complete,700playerrows, allgames1145rot, output hashes + sidecar verified.

Artifact: rotten_heart_creeping_necro_g100_seed20261008, under
FungusToast.Simulation/bin/Debug/net8.0/SimulationParquet/.
Safeproxy34/100wins(34%), no sharedwins: inside Campaign7 target15–35%,1ppbelow
upper bound. Previous matched-seed rot lineup45%: observed delta−11pp;20kseed-paired
bootstrap95%CI−24..+2pp, not a statistically decisive improvement. Proxy absolute
bootstrap95%CI25–44%; one fixed seed-resolved pool lineup, not all pool combinations.
CreepingNecro39wins, FortifyMimic17, Pressure6, ReclaimShell2, Scavenger2, Wildfire0.
Proxy avg483.91living/400.14dead/83toxins, rank2.62. Point target fit confirmed for
this context, near easy upper edge; no further automatic balancing performed.
Canonical CSV: TEMP/rotten-heart-creeping-g100-analysis/post_simulation_player_summary.csv.
Comparison/result JSON: TEMP/rotten-heart-creeping-g100-result.json; reproducible
TEMP/analyze_rotten_heart_creeping_g100.py. Recorded outcome:
21f1eb2f68bc1a89c883d3535d321a1631c4c51c44d617fd396808c93ac8e5e6.
Full100game strict replay verified matching outcome; all replay output hashes and manifest sidecar pass. No C# or DLL changes.


## Rotten Heart opponent substitution — 2026-10-09

Jake approved replacing center-hampered Necrotoxin Gauntlet with a different Medium
opponent only for the rot variant. Rotten Heart's eight-entry pool substitutes
CMP_Bloom_CreepingNecro_Medium one-for-one, preserving order, six-opponent count,
resources, preset/variant IDs and all other entries. Original Country Slice pool
and global strategy definitions are untouched. Existing saved resolved lineups are
retained; fresh encounters resolve the revised pool. No save migration or reroll.

Creeping Necro is authored Medium and measured Campaign-panel Normal with sufficient
evidence (145games/1.212 normalized share), zero default start edge offset. Initially
considered Anabolic Regression but rejected its measured Elite record before editing.
Creeping Necro retains growth/death-rebirth theme without center-start dependence.
Variant/harness contracts pass: exact one-entry replacement, uniqueness, measured
band and zero-offset default. Two-game rot and clear startup smokes use existing
binaries and seeds20261015–20261016, prior proxy/other opponents, resources/drafts,
and real Kaiser mask. Replacement starts (30,76)/(59,76), baseline Adaptation22,
match both arms; all14 player starts match. Rot count1145/game; output hashes and
manifest sidecars pass. Four games are startup proof, not difficulty acceptance.
Smoke IDs: creeping_necro_rot_swap_rot_g2_seed20261009 and clear counterpart;
actual seeds are in manifests, not inferred from those experiment labels.
Rot-arm strict replay and output/manifest hashes passed. No C# or DLL content changes.

Jake manual gate: pull/reimport; start fresh level8/index7 Rotten Heart and check
Creeping Necro eligible, Necrotoxin excluded. Original Country Slice retains
Necrotoxin. Existing checkpoints intentionally retain their saved opponents.


## Rotten Heart matched no-rot control — 2026-10-09

Jake requested an identical100game simulation with rot removed. Used the previous
recorded Simulation/Core DLLs directly, without rebuilding or changing source;
SHA256 f01e258ebc1917f5f423c56982da6216c5d304eaf59abfa9c8c06092b9642f4e /
e8f2827c90d2b1792ab15a7c41c6ec236849a13cbefba6a7084eed13443eb3ab match.
Exact game seeds20261015–20261114, lineup/slots, Kaiser mask, nutrients/drafts,
Adaptations and preferred-start pools retained. Manifest condition deep comparison
proves only centralRotEnabled changed; all output hashes and sidecars verified.
No-rot artifact: rotten_heart_no_rot_matched_g100_seed20261008;100/100complete.

Safeproxy wincredit31.5%(31solo+1sharedwin), versus45%rot: rot-minus-no-rot+13.5pp.
Campaign7/level8 target15–35%: no-rot is inside, rot is10ppabove upper bound.
Seed-matched results:14proxywinsboth,31rot-only,18no-rot-only,37neither;
exactMcNemar(binary winning status)p=.08543 => suggestive, not definitive across
seeds/lineups. Fractional-credit paired bootstrap20kresamples/seed20261009
95%CI+0.5..+27pp; methods differ because one proxy win is shared.
No-rot proxy avg529.61living/520.73dead/119.73toxins, rank3.29; withrot rank2.54.

Important interpretation:100/700actualstartrows differ, all NecrotoxinGauntlet.
Its no-rot start(45or44,61) falls inside the rot island; terrain-first placement
relocates it to perimeter locations in the rot encounter. The proxy and allfive
other opponents have identical actualstarts. Necrotoxin wincredit0→15%withoutrot.
This isolates the central-rot campaign feature, including automatic start fallback,
not a pure midgame obstruction effect at identical spore positions. Fixed-position
isolation would require a separately controlled pair of new arms, not merely calling
this comparison identical positions. No balance/AI/gameplay changes made.

Canonical summary: TEMP/rotten-heart-no-rot-analysis/post_simulation_player_summary.csv.
Matched analysis: TEMP/rotten-heart-matched-comparison.json and analyze_rotten_heart_matched.py.
All run folders under FungusToast.Simulation/bin/Debug/net8.0/SimulationParquet/.
Full no-rot100game strict replay verified outcome39c1489d16b29b5840dd1113b3b7ce3bc7984c842df66103cc9047c2d02c6b72; replay output hashes and manifest checksum pass.


## Rotten Heart proxy difficulty probe — 2026-10-08

Jake requested simulation difficulty of the level8 alternate. Added replayable
--central-rot plumbing using Core CentralRotLayout, optional default-omitted causal
input and mutual-exclusion/dimension validation. Campaign harness now accepts an
explicit authored --variant and parses progression structurally, fixing nested
variant GUIDs overwriting the original top-level preset. Rotten Heart probe derives
the real Kaiser outline mask, uses original Training human-start window and retains
strategy offsets/perks, nutrients and normal drafts. No gameplay or AI retuning.

100-game artifact: campaign_balance_lvl07_Campaign7_RottenHeart_g100_seed20261008.
Harness seed20261008, simulator base20261015, fixed slots, one seed-resolved six-AI
pool lineup. Proxy canonical additional Adaptations1–6 plus mold baseline20;
normal Training-start AI mold baselines, no extra difficulty Adaptations. This is
an established proxy stand-in, not all player-earned loadouts or pooled lineups.
Input real mask5726playable and1145rot verified in all100games. All output hashes
and resolved-manifest sidecar verified; Core/Simulation build0warnings/errors,
Simulation292/292tests and variant/harness identity contracts passed.

Artifact-derived safeproxy45/100wins(45%), Wilson95%CI35.6–54.8%; level8/Campaign7
intended target15–35% =>10ppabove upper bound, easier-than-target in this context.
Proxy average506.91living,513.69dead,104.28toxins,6.53rotdeaths, rank2.54.
Other wins: Scavenger31, FortifyMimic21, Pressure2, ReclaimShell1,
WildfireBloom0, NecrotoxinGauntlet0. No conclusion about the causal effect of rot
versus original: no matched original arm; no automatic tuning authorized.
Analysis CSV: TEMP/rotten-heart-analysis/post_simulation_player_summary.csv.
Run folders under FungusToast.Simulation/bin/Debug/net8.0/SimulationParquet/.
Source artifact stamps257696c3 and exact binaries; run used uncommitted simulation support;
the later support commit does not relabel the recorded provenance.
Full strict100game replay passed; matching outcome90bb5e2050d5b22f30839ce6b59467bb4e4379274b3f659060ae30540dc0d2c3. Replay output hashes verified.


## Level-8 Kaiser bun alternate — 2026-10-08

Jake confirmed the alternate belongs to level 8 (Country Slice/index7), the existing
90x90 Kaiser bun. Rotten Heart uses the same six-opponent pool and nutrient settings,
with equal selection alongside the unchanged original. Stable variant/preset IDs
country-original/Campaign7 and rotten-heart/Campaign7_RottenHeart preserve legacy
encounters and prevent reload rerolls. No stages renumbered; no new assets/art/coachmarks,
scenes/prefabs, Windows development or installation.

Core builds a deterministic organic central island before spores/resources: 1,145 of
5,726 actual playable tiles (19.9965%), lobed/jagged contour, bounds x25–66/y26–66.
Rot is a single connected interior component; the outside stays connected under both
orthogonal and diagonal movement. Original human-start difficulty metadata is reused;
strategy offsets and Centripetal remain active. Real placement tests cover all128
mixed Centripetal loadouts and cycle all7 original human-start candidates. Nutrient
startup/checkpoint roundtrip is tested separately. Existing decay/ability rules apply.

Portable validation: asset-derived geometry and variant/picker/save-source contracts;
Core/Simulation builds (0 errors/warnings), Core776/776 and Simulation290/290. These are not Unity C# compilation/rendering
or difficulty calibration. Canonical Core/plugin artifacts refreshed and hashes checked.

Jake manual gate: pull/refresh, check no errors/new warnings; in development testing
choose level8/index7, Campaign Level Option Rotten Heart, start fresh. Inspect jagged
organic island at normal zoom, routes around all sides, spore/resources clearance and
title. Compare Country Slice original; check legacy original and new alternate
checkpoint resume preserve identity/rot without rerolls. Playtest pacing/rot pressure
with actual accumulated Adaptations. No difficulty target-band acceptance claimed.


## Stage-12 alternate encounters and quarantine passage — 2026-10-08

Approved scope: original versus quarantine 50/50 at stage 12; ~15% colonizable pocket, one 1–2-cell zigzag through thick rot, entrance toward middle, remote seeding shortcut optional. On the existing elongated 120x120 hotdog, the curated pocket is the far-right cap/end (not a literal square-board corner). No stages renumbered, AI roster changes, new artwork, scenes/prefabs, Windows development or installations.

Implemented complete per-stage variant bundles (identity/title/preset/rot/nutrients), deterministic run-seed selection and persisted variant/preset identity. Old Campaign11 saves stay original; checkpoint restore retains actual mask/cells/RNG and skips fresh placement/coaching. Pools require unique stable variant/preset IDs; unknown/inconsistent active identities fail rather than reroll. A testing-only forced variant ID supports reproducible fresh testing-level starts, never normal selection or resume.

Final geometry: 5,011 playable tiles; pocket 761 (15.19%); rot 998 (19.92%); corridor 141. Thin edge seals broaden into a thick central bulge. Mouth (60,60), exit (94,60), shortest route 74 orthogonal / 64 diagonal steps. Throat/interior cuts disconnect pocket under both neighbor models; no diagonal bypass or 3x3 corridor widening. Human at (47,76), mouth distance16 versus closest AI11. All base starts outside hazard/pocket/passage; edge offsets overridden intentionally. Centripetal is preserved and all128 loadout combinations exercise real shared placement; raw clearance/separation10/16 and effective5/10 are explicit distinct guarantees, checked after placement. Nutrient seeds and cluster frontiers exclude the corridor. Separate round-one coaching owns the introductory slot; explicit reset cancellation prevents orphaned cards.

Validation: Core767/767 and Simulation290/290 tests passed; Core/Simulation builds0 errors/warnings. Static authoring/save/startup checks passed;768 source-derived coaching cases passed; existing rot surface22,528 seam/601 temporal-reference checks unchanged. Canonical/plugin DLL hashes matched after final copy. These checks do not compile Unity C# or exercise its JSON/coroutine/rendering runtime.

Artifact-backed final population smoke: quarantine_corridor_final_g3_seed20261008 (three matched-seed seven-player games, real mask, no starting nutrients, default drafts/starting Adaptations). Pocket living entry rounds19/15/18, half fungal occupancy26/25/26; final occupancy731/711/700 of761 (92–96%), living356/394/335; recorded turns30/29/30. Nutrient-enabled one-game integration quarantine_corridor_nutrients_g1_seed20261009 reached757/761 occupied and392 living. All output hashes verified. Strict final three-game replay succeeded with outcome fingerprint549f3c66f110f04dd32128adcdf1af7bc179153d73446a16fb8909ce57f78624. Artifacts are under FungusToast.Simulation/bin/Debug/net8.0/SimulationParquet/<id>/, population evidence hashed as quarantine_population.json. Earlier uniform-belt pilot is superseded, not final evidence.

Difficulty remains UNCALIBRATED: safe proxy0/3 wins (0%) in this tiny final smoke; the canonical late-campaign policy has no settled stage-12 target band, so no target-band acceptance can be claimed. Proxy lacks a real run's accumulated Adaptations. Do not equate occupied (including dead/toxin) with living territory or infer balance/fun from these samples. No roster/decay lever was retuned.

Read-only review found replay rejecting empty offset dictionaries, implicit card-disposal cleanup and untested modifier-shifted starts. Addressed with nonempty-control guards + successful strict replay, explicit host Cancel on resets, and all128 real-placement cases + runtime validation. Actual medium fallback routing remains manual; unsupported mask fails explicitly. Supporting source/authoring tests are scripts/inspect_quarantine_layout.py, tools/validate_campaign_variants.py and tools/validate_rot_coaching.py; canonical design/save/testing docs updated in Core/docs and docs/ui/TOOLTIP_GUIDE.md.

Jake Editor gate: pull/refresh Core plugin, check no errors/new warnings. In testing mode choose zero-based level11 and testingForcedCampaignVariantId=rot-quarantine, then start fresh; compare flatbread-original separately. Verify actual hotdog/cap geometry, clear zigzag at normal zoom, both title/AI/resource configurations, round-one card drag/dismiss/hold/round advance/menu/restart cleanup. Test new quarantine save/resume retains mask/positions/RNG/identity and old original checkpoint stays original. Disable testing/clear override to check normal selection; menu/resume cannot reroll. Playtest corridor pacing, resistance/decay pressure and Surgical Inoculation/Necrosporulation/Adaptation remote access with real accumulated campaign loadouts. Manual compile/visual/fun/JSON gates remain open.

## First rot-stage round-one coaching — 2026-10-07

Jake approved the repaired rot appearance/motion, then requested round-one coaching on the first campaign stage with rot. Reused the existing RotIntro catalog/card instead of adding a duplicate. Trigger now explicitly requires round 1, a new human campaign game, actual rot, and the first enabled authored progression stage (currently stage 5/Cheddar Edge). Round-one mutation controls initialize before the card shows; rot reserves the intro slot so welcome, Spend Points, and camera coaching defer. The card cancels on leaving round 1/board, fast-forward, or game end; reset paths clear the pending guard. Existing once-per-profile seen key is preserved and recorded only on explicit dismissal.

Validation: 384 source-derived trigger combinations and lifecycle/sequencing contracts passed via tools/validate_rot_coaching.py. Core build/plugin sync and scoped diff checks performed before push. This is not Unity C# compilation or actual coroutine/UI evidence. No Core rules, scenes, prefabs, progression asset, rot art/animation, or unrelated local mold Tile metadata changed.

Jake manual gate: reset onboarding tooltips if already seen, start new stage 5, verify round-one/title timing, draggable/dismissible guidance and subsequent coachmarks; advance the round with the card open, restore a checkpoint, test non-intro stages/fast-forward, and return to menu without leftovers. Canonical details: docs/ui/TOOLTIP_GUIDE.md.

## Rot idle motion follow-up — 2026-10-07

Jake likes the connected surface but reports no visible pulse/drift in Unity. Source at 34638080 used shader-global scaled `_Time.y`, ±2.5% brightness/9s, and 0.018-cell drift/23s: at 32px/cell the peak horizontal motion was only about 0.19px/s. The precise runtime cause (faint motion versus frozen shader time) is not proven; no Editor playback trace is available.

Patched presentation only: `_RotVisualTime` comes explicitly from `Time.unscaledTime` every LateUpdate/Refresh before the clean-mesh return; pulse is ±5.5%/6s and per-axis drift 0.04 cells/12s. The silhouette, original art, neighbor masks, mesh rebuild policy, and gameplay rules remain unchanged. The clock does not follow pause-menu or Time Lapse gameplay scaling.

Validation: CPU reference passed 22,528 edge comparisons plus 601 temporal samples, 11.0% peak-to-peak brightness swing, and 1.87px texture travel over 3s at 32px/cell; source assertions cover both shader clock consumers and clock update placement. This is not actual Unity C#/shader compilation or playback evidence. Core build passed with 0 errors/warnings; refreshed canonical/plugin artifacts, and scoped diff checks passed.

Pending Jake: refresh/recompile, restart Play if an old runtime material is retained, and watch stage-5 rot for 12 seconds with the Editor unpaused; check idle rounds, pause menu and Time Lapse. If it still looks static, inspect the runtime Rot surface material’s `_RotVisualTime` in Inspector Debug mode (should increase) and report Console shader/fallback errors. Do not call the runtime animation bug confirmed fixed until Jake verifies movement.

## Organic connected rot surface — 2026-10-06

Jake approved replacing square rot tiles with connected, irregular patches plus subtle pulse/drift. Added a code-created mesh and Resource shader using the existing five PNGs unchanged. Board-space texture mixing eliminates per-cell texture rims; exposed edges are feathered/noisy and convex corners rounded, with diagonal-neighbor endpoint distances preserving continuity at concave bends/holes. GPU-only animation is ±2.5% brightness over 9 seconds and 0.018-cell drift on a 23-second base cycle; silhouette and Core occupancy/rules stay fixed. Static Tile fallback logs missing/unsupported shader. Mesh rebuilds only when dirty, clears on game reset/disable, and releases owned runtime assets on destruction.

Validation: Core build passed, 0 errors/warnings; refreshed and hash-matched canonical/plugin DLLs against synchronized source. Artifact-only conflicts with concurrent e269a3eb were resolved by rebuilding merged Core source (no source conflicts). CPU-reference harness passed 22,528 shared-edge alpha comparisons plus isolated/interior coverage and bounded-motion checks; it is NOT Unity C#/shader compile evidence. No scenes/prefabs/importers/PNG edits. Unrelated local mold Tile metadata churn remains untouched.

Pending Jake: pull and refresh Unity; no shader/C# errors or new warnings; stage-5 patch appearance at normal/magnified zoom, subtle animation, overlay sorting/hover, unchanged hazard footprint, checkpoint resume, and rot-free game transitions. See CAMPAIGN_HELPER.md for tunables and reference-test command. Unity validation remains manual.

## Rot final art wiring — 2026-10-06

Reviewed Jake’s five 512x512 rot sprites at full size and downsampled to 64px: cohesive wet/pitted olive-brown decay, with darker and crusted variants. Connected-patch seam visibility still needs in-game review. Runtime now loads five Resources Tile assets referencing the canonical Sprites/Tiles/Rot/rot_{01..05}.png sub-sprites directly; original PNGs and source GUID/sub-sprite IDs are preserved. Import scale corrected to 512 PPU, centered Full Rect, bilinear/uncompressed. Earlier placeholder PNGs remain but are no longer loaded.

Validation: all five source/reference pairs, Tile GUID format, importer settings, and scoped diffs checked locally. No Core rules, scenes, or prefab wiring changed. Jake: refresh assets, confirm no missing rot Tile/sprite errors or compile warnings, and preview campaign level 5 for tile scale, positioning, seams, and readability. Unity runtime verification remains manual.

## Rot introduction — 2026-10-06

Implemented static ownerless rot for player-facing campaign level 5 (Cheddar Edge, Campaign4/index4), enabled through the optional LevelSpec flag. A connected irregular edge-to-middle patch protects starting spores, blocks occupation, and adds a non-stacking +5 percentage points orthogonal Decay penalty. Resistant/last-cell protection, ownerless death attribution, endgame occupancy, additive save/resume, five replaceable placeholder sprites, hover inspection, and an introductory coachmark are included. Spreading and clearing remain deferred.

Validation: initial Core/Simulation builds passed without warnings (780/286 tests); rebased over origin/main d80fd861, preserved newer hover fixes, and rebuilt merged Core binaries to resolve artifact-only conflicts. Merged suites passed 793 Core and 286 Simulation tests; an additional placement fixture now exercises all five generated Campaign4 start candidates with fine-grained vertical shifts. Three 40x40 Testing-control smoke games with --introductory-rot and no starting nutrients completed with zero invariant mismatches and recorded Rot deaths. Artifact: FungusToast.Simulation/bin/Debug/net8.0/SimulationParquet/rot-intro-smoke-20261006 (ignored local evidence). Merged three-game evidence and strict replay also passed at rot-intro-merged-20261006 / rot-intro-merged-replay-20261006 (outcome hash da527fb9da0eecfaf0613beb82ac145d5c677a3857e564a31715763dce7ba5bf). This is behavior evidence, not campaign balance calibration. Final fine-grained placement refinement passed the full suites: **794 Core / 286 Simulation tests**, including all five generated Campaign4 start candidates. Refreshed canonical Core DLL and Unity plugin from this merged source.

Geometry caveat: the current 40x40 board uses an outline-derived mask without a baked mask, while generated Campaign4 start metadata describes a different baked cracker shape. Source inspection cannot verify the resolved runtime mask/spore layout; confirm the tongue actually reaches the middle and routes stay open in Editor.

Pending Jake: Unity refresh/compile (no new warnings), level4/5 rollout boundary, patch appearance and routes, intro dismissal, hover/adjacent-cell copy, static behavior, new/legacy checkpoint resume, and switching modes with no stale visuals. Replace Resources/Rot/rot_patch_{1..5}_64x64.png in place, preserving .meta files; maintain pixel/unit scaling for one-tile sprites. Rules and art handoff are documented in CAMPAIGN_HELPER.md, SAVE_COMPATIBILITY.md, GAMEPLAY_TERMINOLOGY.md, SIMULATION_HELPER.md, and TOOLTIP_GUIDE.md.

## Current Status

The Substrate Ecology build is complete. Its implemented roster is Aerated
Frontier, Crustward Tropism, Compaction Pressure, Detrital Enzymes, Toxin
Margin, Necrophytic Bloom, and Toxinborne Seeding.

All previously listed Ecology balance probes and follow-up implementation tasks
are considered complete. The current Aerated Frontier calibration uses
`AeratedFrontierMinimumEligibleGrowthCycleAge = 5`.
Manual Unity Editor validation of the Substrate Ecology mutation tree,
inspector, dependency routes, and visual flows at supported resolutions is
complete.

## TODO — Record Moldiness Reward Claim Sound

Claiming a moldiness reward (the "Claim Moldiness Reward" button on the campaign
end panel) plays a placeholder clip, copied from
`sfx_ui_adaptation_draft_pick_confirm_01`. Record the real one and overwrite
this file in place, keeping the name; `GameManager` loads it from `Resources`,
so no code, scene, or Inspector change is needed:

- `FungusToast.Unity/Assets/Resources/Audio/SFX/sfx_ui_moldiness_reward_claim_01.wav`.
  About 0.4-0.8s. It usually plays over music shortly after the toast
  crumble and "Level Up!" sounds, so it should feel like the payoff of that
  sequence without repeating the level-up pluck. Idea: a warm, satisfied
  "pocketing" sound, such as a soft squelchy pop or a spore puff settling,
  topped with a short bright chime.

Match the other effects: 44.1kHz, 16-bit, mono WAV (record at 48kHz if easier;
it just needs resampling). The level is `MoldinessRewardClaimVolume` in
`GameManager.cs`.

## TODO — Bring Filament Overdrive and Substrate Ecology into growth AI builds

From Jake's first coverage-report spot check (2026-10-07). Filament Overdrive is
the newest growth mutation, and Substrate Ecology the newest category. Most AI
strategies predate both and were never updated. The coverage review now records
AddForEvaluation decisions for Filament Overdrive in Overextender (all four
Training variants), Putrid Tendrils (Campaign and Proven), Rebirth Furnace
(Campaign and Proven), Verdant Reclaimer (Campaign and Proven), and Wildfire
Bloom. Their follow-up is this task.

- **Prerequisites shape the cost.** Filament Overdrive needs Creeping Mold 3,
  Autolytic Surge 1, and Aerated Frontier 5. Adding it pulls a surge and the
  root of Substrate Ecology into each build.
- **Revisit, don't ignore, the 2026-08-30 call.** c9af39d kept Putrid
  Tendrils, Wildfire Bloom, and Gravebloom (campaign) off Filament Overdrive as
  an "unprofitable detour". It is pinned by
  Campaign_strategies_do_not_take_an_unprofitable_filament_detour. Evaluate
  first; change or delete that test only when the evidence supports it.
- **Detrital Enzymes and the rest of Substrate Ecology** should enter some builds
  (Jake). The coverage report lists 12 Detrital Enzymes candidates, mostly
  growth-led plans that already leave corpses. Choose which strategies get it
  as part of this work, and record the decisions.
- **Easy and Training opponents stay weak on purpose.** Add content to their
  theme only where it does not raise their difficulty.

Steps: build a Testing candidate per strategy (or per identical-plan group)
with Filament Overdrive and any Ecology goals sequenced after its existing
engine. Run the normal evidence ladder against the parent. Promote what
passes, keeping each strategy's intended difficulty. Then update the coverage
decisions: adopted content leaves the review on its own, and rejected
evaluations become NotApplicable with the evidence as rationale.

## TODO — Promote the archetype harness and themed Testing roster

**Roster pruned 2026-10-06** (Jake). 113 strategies that no campaign stage, the
solo pool, or simulation tooling used were deleted: the 83 finished
curated-Mycovariant trial pairs, 22 concluded diagnosis variants and
unreferenced probes, 6 unreferenced `Grow>Kill>Reclaim(…)` permutations, and
the two campaign Ecology variants no stage used
(`CMP_Bloom_ToxinborneJetting_Medium`, `CMP_Bloom_ToxinborneBallistospore_Hard`).
The roster went from 218 to 105 strategies. Jake chose to keep the two groups
below and give them a future.

**Goal:** tune each strategy below into a distinct, player-readable opponent,
add the good ones to the solo pool, and consider placing some in campaign
stages. Today they are Testing-only, so solo play and the campaign never see
them.

- **8-player archetype harness:** `TST_Arch01_GrowthResilience`,
  `TST_Arch02_ResilienceGrowth`, `TST_Arch03_FungicideSurge`,
  `TST_Arch04_DriftGrowth`, `TST_Arch05_DriftResilience`,
  `TST_Arch06_SurgeGrowth`, `TST_Arch07_DriftFungicide`,
  `TST_Arch08_SurgeResilience`.
- **Themed roster** (`AI_STRATEGY_AUTHORING.md` → *Testing Strategy Catalog*):
  `TST_HyperEconomyRamp`, `TST_EarlyReclaimerSwarm`, `TST_HyphalSurgeTempo`,
  `TST_FortressResilience`, `TST_OpportunisticCounterplay`,
  `TST_Tier3PlateauSpecialist`, `TST_LateGameSpike`,
  `TST_BalancedGeneralistControl`, `TST_BalancedControl_NoPreferredMyco`,
  `TST_RebirthAttrition`, `TST_BalancedControl_MaxEconomy`,
  `TST_LowTierEconomyGrinder`, `TST_LowTierSurgeSkirmisher`,
  `TST_BalancedControl_MinorEconomy`,
  `TST_CampaignMirror_AI12_BalancedControl_AnabolicFirst`,
  `TST_CampaignMirror_AI13_BalancedControl_MaxEconomy`,
  `TST_EcologyFrontierExpansion`, `TST_EcologyFrontierResilience`.

Steps:

1. Triage. Several overlap existing Proven entries (the `TST_BalancedControl_*`
   and `TST_CampaignMirror_*` lines mirror Proven or campaign builds). Decide
   which add a genuinely new identity and drop or merge the rest.
2. For each keeper, write the four-field profile (*Player-Facing Strategy
   Profile Contract*): a player-facing name, a one-sentence fantasy, a coherent
   mutation plan, and a curated, ordered Mycovariant list rather than a
   category set. Use the content tags and `MUTATION_CATALOG.md` to spot
   unused content (most Substrate Ecology mutations have no player-facing
   strategy).
3. Run the normal evidence ladder (smoke, calibration, comparison, holdout,
   contextual classification) and record a measured band.
4. Promote keepers to the Proven set (the solo pool) under machine-safe names
   with stable IDs pinned. The archetype harness must stay reproducible for
   8-player comparisons, so promote copies or record the harness change.
5. Consider campaign placement where a stage needs that difficulty and
   identity, following the campaign balance workflow.
6. Promotion brings each strategy into the content coverage review: record
   decisions for its new candidates (`AI_COVERAGE_DECISIONS.md`).

## Active Initiative — AI Architecture and Balance Overhaul

### 2026-09-05 Hoardspore start-offset diagnosis

- Baseline: `elite_fixed8_no_adapt_500_c00` through `c09`; treatment:
  `elite_fixed8_hoard_offset0_500_c00` through `c09`.
- Fixed controls: the same eight-strategy Campaign Elite lineup, 160x160 board,
  rotating slots, contiguous seeds `2026090400..2026090899`, nutrient patches
  off, Mycovariants off, and starting Adaptations off. The sole treatment was
  Hoardspore Regent's strategy-owned starting-spore edge offset changing from
  `+6` to `0`.
- Across 500 matched games, Hoardspore's win credit increased from `74.5%` to
  `78.4%` (paired delta `+3.9` percentage points; bootstrap 95% interval
  `-1.2..+9.0`, sign-flip `p=0.141`). Its mean board share increased from
  `28.31%` to `29.74%` (delta `+1.43` points; bootstrap 95% interval
  `+0.72..+2.14`, `p<0.001`), and mean rank improved from `1.302` to `1.236`
  (delta `-0.066`; bootstrap 95% interval `-0.128..-0.004`, `p=0.043`).
- Conclusion: the `+6` offset does not explain Hoardspore's dominance; it is a
  measurable territorial handicap. Continue diagnosis inside its mutation
  sequencing/economy behavior rather than treating the offset as an advantage.

### 2026-09-08 Mycovariant draft fix and campaign ladder measurement

- `MycovariantCategoryHelper.GetPreferredMycovariantIds` returned category ids in
  repository declaration order, and `ParameterizedSpendingStrategy` consumed that
  order as a strict ranking. Every strategy built that way preferred the weakest
  member of each tiered family — offered Mycelial Bastion I and III together it
  took I, 8 resistant cells instead of 16, and left III for an opponent.
  `AIDraftAlwaysPickScoreThreshold` never intervened: it is `99f` while the
  Bastion scores are 4/5/6. 82 roster entries were affected.
- Fixed by tagging the helper's output as `CategoryDerivedMycovariantIds` and
  resolving such a set by AI score at draft time. Hand-written id lists keep
  strict positional ranking, because those orderings are deliberate.
- Balance effect is not detectable. Proxy win rate across levels 0-6, 9 and 10
  (20 games each, seed `20260327`) moved by a mean of `-1.7` points, maximum
  single-level delta `10` points, which is two games. Every level's band verdict
  was identical before and after.
- The practical impact is smaller than the defect description implies. Tier-I
  variants are `IsUniversal` and permanently draftable, while tiers II and III
  are unique and leave the pool once anyone takes them, so the pathological
  comparison rarely arises. Treat this as a correctness fix, not a balance lever.
- Campaign levels 7 and 8 previously could not simulate at all: both presets
  listed `TST_CampaignPlayer_SafeBaseline` among their AI players while the
  harness also prepends it as the proxy, and the experiment contract rejects
  duplicate strategy names. Replaced with the nearest measured difficulty among
  strategies carrying a `FriendlyName` (`CMP_Defense_ReclaimShell_Easy` for
  Campaign7, `CMP_Bloom_NecrotoxinGauntlet_Elite` for Campaign8).
- Measured proxy win rate against the `CAMPAIGN_HELPER.md` bands: `L0 100%`
  (inside), `L1 80%` (below), `L2 95%` (inside), `L3 100%` (above), `L4 100%`
  (above), `L5 60%` (above), `L6 70%` (above), `L7 15%` (inside), `L8 10%`
  (inside), `L9 30%` (above), `L10 60%` (above).
- The ladder inverts after level 8. Levels 7 and 8 are the hardest measured
  rungs, and 9 and 10 are markedly easier than both. `validate_campaign_ai_rosters`
  passes because authored difficulty means rise monotonically, so that check does
  not currently predict measured proxy outcome at the top of the ladder.
- Confirmed on a single baseline. All eleven levels were rerun in a worktree
  pinned to `670bebc` (20 games each, seed `20260327`), and every proxy win rate
  reproduced the figure above exactly. That also shows `401eaee` and `d69d203`,
  which landed mid-measurement, did not move these outcomes. Artifacts are under
  `SimulationParquet/_ladder_singlebaseline_670bebc/`.
- Levels 7 and 8 land in band for a degenerate reason. In both, one strategy runs
  away with the level rather than the field being uniformly strong:
  `CMP_Reclaim_Scavenger_Easy` takes `65%` of Campaign7 and
  `CMP_Bloom_CreepingRegression_Elite` takes `70%` of Campaign8. Suppressing the
  proxy through a single dominant opponent is a different design than a level
  that is hard across the board, and it is worth deciding which was intended
  before treating those two rungs as correct.
- Remaining caveat: 20 games per level cannot resolve a small effect, so this
  ladder is reliable for its large shape and not for small differences between
  adjacent rungs.

### 2026-09-13 Board-state surge opportunity evaluation

- AI surge activation used to be purely calendar-driven: `surgePriorityIds` in
  list order on every `surgeAttemptTurnFrequency` round, a last-resort pass with
  leftovers on any round, and surges sitting in the generic fallback and random
  pools like ordinary mutations. Board-state gating was binary and thin: Mimetic
  Resilience needed only a larger rival (it does nothing when that rival has no
  resistant cells), Necrotic Clearance needed a single corpse, and Autolytic
  Surge and Chitin Fortification had no gate at all. Each activation also
  spends one of a finite budget (max level) and raises the next price.
- `SurgeOpportunityEvaluator` now estimates each activation's payoff in cells
  from the current board, mirroring the processor it models (frontier growth
  minus decay for Autolytic with a dead-cell-synergy discount, absorbable
  fortification under enemy contact for Chitin, contested corpse clears for
  Necrotic, the ranked marker's real placements for Beacon, rival resistant
  counts for Mimetic, redirectable toxin output for Antagonism), clips the
  window to the rounds left before the cap, and thresholds by activation cost.
  Every spending path defers to it except prerequisite purchases, which are
  bought for the unlock. Planned surges are ranked by margin instead of list
  order, fire off-cadence only on strong opportunities, are banked for on a
  first activation, and never enter the fallback or random pools. Unplanned
  surges are never bought: a trial that let the last-resort pass fire them
  diverted points the goal chain carries between turns (Arch04 lost ~110
  living cells per game), so the authored plan stays the only route.
- Beacon marker selection was the dominant per-game cost even before this
  change (6 harness games: 3:03 with the whole-board scan, 0:57 without). The
  scan is now bounded to the colony's reach plus the scored window with the same
  DDA stepping, bit-identical across 384 player-games, and the 8-archetype
  harness runs ~15 s/game against ~23 s/game before.
- 48 matched games, seed `12345`, rotating slots, archetype lineup Arch01-08:
  total surge spend rose 13670 -> 15011 MP, mostly Beacon (611 -> 743
  activations) and Chitin (810 -> 959) firing off-cadence, while Autolytic fell
  (442 -> 418) and Necrotic (280 -> 258) as weak activations were declined.
  Surviving cells per activation held or improved (Beacon 2.7 -> 3.3, Mimetic
  162 -> 165, Autolytic 49 -> 45). Paired living-cell deltas: Arch07 +269,
  Arch05 -157, Arch02 -90, others within +/-45; the already dominant Arch07
  benefits most from smarter surges. `players.parquet` gains
  `AiSurgeOpportunitiesDeclined`; `DefinitionSchemaVersion` is now v2.
- Resolved follow-up: the Autolytic decay penalty remains discounted only by
  owned dead-cell mutations, while the two ecology/corpse-payoff strategies now
  explicitly prioritize Autolytic Surge. Their controlled no-necro and delayed-
  necro variants preserve that preference; the no-Autolytic control does not.
  The board evaluator still gates every activation, so intent cannot force a
  wasteful surge.

### 2026-09-07 Necrotic Clearance

- Implemented `Necrotic Clearance`, a Tier-2 Mycelial Surge requiring
  Homeostatic Harmony 5. It has three levels, costs 5/6/7 mutation points, and
  lasts three rounds.
- Before Growth, each living cell may clear one adjacent own corpse: 5% per
  level normally, doubled when that corpse is adjacent to enemy living cells.
  Each source prioritizes contested corpses, and cleared corpses are removed
  directly without another death event or reactive death effect.
- This provides broadly applicable corpse denial while directly sacrificing
  nearby Regenerative Hyphae targets. Simulation exports track all cleared
  corpses and the subset cleared while contested.
- The resilience-oriented `CMP_Defense_ReclaimShell_Easy` AI is the initial
  named adopter. It uses the same visible eligibility rule as players and does
  not inspect enemy mutations.

### 2026-09-05 Necrohyphal Infiltration corpse-age treatment

- Gameplay change: Necrohyphal Infiltration can reclaim an enemy corpse only
  after it has been dead for at least five completed Growth Cycles. The same
  eligibility rule applies to the initial reclaim and every cascade target.
- Implementation: each newly killed cell records one nullable absolute death
  Growth Cycle. Round-start snapshots persist it additively; legacy corpses
  without a timestamp remain immediately eligible to preserve old-save
  behavior.
- Control artifacts: `elite_fixed8_hoard_offset0_500_c00` and `c01` (the first
  100 games of the prior no-offset baseline). Treatment artifact:
  `elite_fixed8_infiltration_age5_100`.
- Fixed controls: the same eight-strategy Campaign Elite lineup, 160x160 board,
  rotating slots, seeds `2026090400..2026090499`, nutrient patches off,
  Mycovariants off, starting Adaptations off, and Hoardspore's start offset
  overridden to zero. Both runs completed all 100 paired games with no parity
  mismatches.
- Hoardspore's Necrohyphal Infiltration living-cell output fell from `451.41`
  to `312.28` cells/game: paired delta `-139.13` (`-30.8%`), bootstrap 95%
  interval `-173.81..-105.03`.
- Hoardspore's win credit fell from `81%` to `73%` (delta `-8` percentage
  points; interval `-17..+1`), mean board share fell from `29.59%` to `28.72%`
  (delta `-0.87` points; interval `-2.17..+0.44`), and mean rank changed from
  `1.21` to `1.33` (delta `+0.12`; interval `+0.01..+0.23`).
- Conclusion: the cooldown materially and specifically reduces Infiltration's
  cell production without disabling the mutation. Hoardspore remains dominant,
  so treat this as a successful first moderation rather than a complete balance
  solution; continue human-counterplay work before applying another numerical
  nerf.

### Objective

Build a simpler, more effective AI strategy system and an autonomous,
reproducible evaluation workflow that can maintain a diverse roster of
campaign and single-player opponents across measurable difficulty levels.

### Scope and Decisions

- The current `ParameterizedSpendingStrategy` approach may be simplified,
  redesigned incrementally, or replaced entirely. Preserve it only where the
  investigation shows that it remains the best foundation.
- Cover the complete AI decision surface rather than mutation spending alone:
  mutation choices and ordering, mycovariant drafting, surge timing,
  adaptations, starting-position effects, and reactive board-state decisions.
- Every experimental variable must be independently controllable so tests can
  isolate causes. At minimum, this includes strategy logic, opponent lineup,
  player count, map size and geometry, starting slot, nutrient patches,
  mycovariants, adaptations, seeds, and other enabled gameplay systems.
- Target maximum safe autonomy. The workflow should generate candidate
  strategies or revisions, run controlled experiments, analyze results,
  iterate, and retest against holdout conditions with minimal human
  intervention. Promotion into player-facing pools remains evidence-based.
- Establish empirical AI performance bands rather than relying only on authored
  labels. Use parity-normalized final board share as a primary measure, where
  `1.0` means the strategy achieved the equal-share expectation for the active
  player count. Combine it with win-rate surplus, average rank, uncertainty,
  and robustness across seeds and opponent compositions.
- Treat map size and geometry as explicit performance dimensions. A strategy
  may have different small-, medium-, and large-map bands in addition to an
  overall classification; do not hide material contextual strengths or
  weaknesses inside one global difficulty label.
- Defining the target roster size and its distribution across difficulty bands
  and major strategic archetypes is part of this initiative, not a prerequisite
  supplied in advance.

### Planned Work

The canonical step-by-step plan, architecture hypothesis, experiment contract,
measurement model, phase gates, and open product decisions are in
`FungusToast.Core/docs/AI_ARCHITECTURE_BALANCE_OVERHAUL.md`.

1. Audit the current strategy representation, decision precedence, duplicated
   configuration, reactive capabilities, roster metadata, and authoring cost.
2. Audit the simulation and analytics pipeline for confounding variables,
   missing metrics, reproducibility gaps, weak statistical gates, and work that
   still requires manual interpretation.
3. Specify the replacement or revised AI architecture and a machine-readable
   experiment contract that exposes all isolation controls.
4. Implement an autonomous candidate-search and evaluation loop with staged
   smoke, calibration, comparison, and holdout validation gates.
5. Calibrate contextual performance bands across representative player counts,
   map sizes/geometries, seeds, and opponent pools.
6. Define the desired roster matrix by difficulty and archetype, identify gaps,
   and create or revise strategies to fill them.
7. Validate the resulting campaign and single-player pools, then document the
   promotion, regression, and periodic recalibration workflow.

### Current Queue

1. Phase 0 and both Phase 1 audit slices are complete. The evidence inventory,
   parity corpus, risk matrix, and Phase 2 ordering are in
   `FungusToast.Core/docs/second-level/AI_OVERHAUL_PHASE_0_1_AUDIT.md`.
2. P2-A is complete: Simulation now owns a versioned input-manifest model,
   strict structural and semantic validation, CLI-to-manifest translation, an
   enforced 100-game condition ceiling, an example JSON fixture, and a focused
   Simulation test project. Core AI behavior is unchanged.
3. P2.2 is complete: each Parquet export now includes a
   checksummed `resolved-manifest.json` with complete condition controls, exact
   selected and assigned lineups, actual starts/loadouts, code/config/geometry/
   strategy/outcome fingerprints, artifact hashes, and the seed schedule used
   by the runner. `--replay-manifest` performs strict code/strategy checks and
   fails unless the canonical outcome fingerprint matches; the separate-process
   replay smoke passed.
4. P2.3 is complete. `games.parquet` now carries the complete resolved causal
   controls and actual per-game assignments/starts/loadouts; `players.parquet`
   carries the player-specific realized context. A fixture with exact positions
   and two different Adaptations was read back successfully, and the existing
   offline analytics workflow completed against the expanded schema.
5. P2.4 is complete. `--compare-manifests <control> <treatment>` diffs causal
   replay inputs, while `--allow-differences` acts as the treatment hypothesis.
   Undeclared differences and declared paths that did not change both fail. A
   nutrient-toggle pair passed with the exact allowed path and failed without
   it.
6. P2.5 is complete. Each condition writes fingerprinted durable run state;
   `--resume` revalidates and skips a matching complete artifact, retries
   missing/failed/interrupted conditions, and refuses a completed artifact with
   a different execution fingerprint. The resume skip and mismatch refusal
   passed end to end. Offline analysis regeneration was byte-identical across
   repeated runs.
7. P2.6 is complete. The checked-in experiment-contract fixture proves a
   two-condition run can be selectively resumed after adding a third condition,
   then replays one completed condition in a separate process with an identical
   canonical outcome and a valid resolved-manifest checksum.
8. The legacy random mutation spender now uses its caller-provided seeded RNG;
   the unused base-strategy static RNG was removed. A regression test proves
   equal seeds produce equal portfolios and a different seed changes the
   result.
9. The resistant-cell Hyphal Resistance Transfer hook now requires an injected
   RNG, and its Unity caller uses `GameManager`'s gameplay stream. A focused test
   proves the supplied source controls the transfer rolls. Jake confirmed the
   Unity compile and affected flow work normally on 2026-09-02.
10. The Unity double-spending path is fixed at the source boundary. Core now
    exposes point-income-only mutation-phase setup for interactive front ends;
    normal Unity uses it and defers AI strategy execution until humans finish.
    Simulation and fast-forward retain the one-step income-plus-spend contract.
    Focused Core tests cover both paths, and the replay/resume fixture still
    passes.
11. Jake confirmed the Unity integration gate on 2026-09-02: Unity compiled
    cleanly, AI mutation purchases occurred once after human mutation turns,
    and Mycelial Bastion plus Hyphal Resistance Transfer worked normally.
12. P3.1 is complete. `players.parquet` records each game's total living-cell
    denominator, tie-aware competition rank, tie-group size, starting
    slot/coordinates, Adaptations, and raw condition ID. It also records
    structured condition dimensions for grouping without parsing the ID:
    input schema, strategy/selection and slot policies, start-position mode,
    player count, and board geometry fingerprint.
13. P3.2 is complete: offline analytics now computes normalized board share,
    win-rate surplus, tie-aware normalized rank, intervals, effect sizes, and
    context robustness summaries. P3.3 is complete: staged static, smoke
    (3–5), calibration (20), comparison (50), and holdout (100) gates prevent
    early promotion and retain the 100-game per-condition limit. Next: P3.4
    contextual map/player-count taxonomy.
14. P3.4 is complete. The manifest-derived taxonomy covers duel/small-table/
    crowded/swarm player counts; small/medium/large board area; square/wide/tall
    aspect; rectangle versus mask-fingerprint geometry; and generated/exact/
    preferred-pool starts.
15. P3.5 v1 is preserved as a historical artifact-backed reference baseline in
    `FungusToast.Core/docs/second-level/AI_P3_5_REFERENCE_BASELINE_V1.md`.
    It verifies two complete 50-game, 4-player artifacts and explicitly
    withholds player-facing classification and causal balance claims.
16. An adversarial review accepted on 2026-09-03 reopened P3.2, P3.3, and P3.5
    before Phase 4. The approved correction program is documented in the
    canonical initiative plan as P3.R1–P3.R7.
17. Current queue: implement P3.R1 cheap correctness, P3.R2 analytical identity,
    P3.R3 hierarchical RNG, P3.R4 paired inference, P3.R5 enforceable gates,
    P3.R6 derived context/version/runtime evidence, and P3.R7 corrected baseline.
    Phase 4 characterization remains blocked until that correction gate passes.
18. P3.R1a is complete: Simulation manifest execution rejects insufficient
    registered rosters instead of synthesizing numbered `LegacyRandom` seats;
    player-summary analysis requires `condition_id`; mutation and mycovariant
    picked/not-picked denominators are corrected; the endogenous reconstructed
    mutation-eligibility gate is removed; and observational association,
    synergy, and interaction outputs are explicitly non-evidential. Focused
    Simulation and Python analytics tests pass. Next: P3.R1b tie-aware outcomes.
19. P3.R1b is complete: final ties no longer select the earliest player as the
    sole winner. Results retain all winner IDs, assign fractional win credit,
    export explicit winner/co-winner/loser status, and use credit in downstream
    Simulation and offline analytical scores. Legacy P3 artifacts derive the
    same credit from their already-exported tie-aware rank fields. Fifteen
    Simulation tests, three Python analytics tests, a one-game Parquet smoke,
    and the separate-process replay/resume contract fixture passed. Next: P3.R2
    stable analytical identity.
20. P3.R2 is complete: every registered strategy receives an additive stable
    `legacy.<set>.<slug>.v1` ID and a deterministic behavior-configuration
    fingerprint. Result schema v2 records both in resolved lineups and every
    strategy-bearing Parquet dataset; analytics groups on ID plus fingerprint
    and treats name/theme as labels. Legacy artifacts receive explicitly marked
    fallback identities during regeneration. Core's definition-schema version
    must be bumped for behavior changes not represented by fingerprinted fields.
    Full Core, Simulation, Python analytics, Parquet identity smoke, and replay
    contract validation passed. Next: P3.R3 hierarchical RNG streams.
21. P3.R3 is implemented as `fungus-toast.random-streams.v1`. The historical
    seeded gameplay sequence remains intact, while roster selection, mutation
    spending, and interactive/simulated/fast-forward mycovariant decisions use
    deterministic SHA-256-derived streams keyed by seed, player, round,
    decision kind, and occurrence. `AIRoster.GetStrategies` now requires an
    explicit RNG. Result schema v3 and Parquet manifest v6 stamp the contract.
    A regression test proves 1,000 extra AI draws cannot perturb the gameplay
    stream; 620 Core tests, 15 Simulation tests, and the separate-process
    replay/resume contract pass. Unity Editor compile and normal/fast-forward AI
    spending plus draft validation remain part of the manual integration gate.
    Next: P3.R4 paired inference.
22. P3.R4 is complete. Input schema v2 accepts a validated shared pairing-group
    ID; result schema v4 and Parquet manifest v7 emit pair IDs per game and
    assigned slot. The offline analyzer accepts a treatment artifact, refuses
    incomplete pairs and mismatched seeds/starts/board/RNG controls, and writes
    paired differences with 95% intervals, observed correlation, and measured
    paired-versus-unpaired variance ratios for normalized board share, rank,
    and fractional win credit. Six analytics tests, 16 Simulation tests, and a
    real three-game control/treatment Parquet round trip passed. The smoke
    variance ratio was reported empirically rather than assumed. Next: P3.R5
    enforceable preregistered gates.
23. P3.R5 is complete. Input schema v3 requires analysis version, evidence
    stage, total-game budget, and runtime budget; requested conditions cannot
    exceed the game budget, and execution stops between games when runtime is
    exhausted. Smoke/calibration/comparison/holdout counts are enforced as
    3–5/20/50/100. Decision-bearing plans are limited to comparison/holdout and
    preregister one pairing context, stable target strategy, metric, paired
    estimand, direction, and margin. The analyzer emits a verdict only with
    explicit `--emit-verdict` and matching complete plans. Eight analytics and
    18 Simulation tests pass. A real 50-pair non-inferiority run emitted the one
    declared board-share verdict; exploratory v4 artifacts were correctly
    refused. Next: P3.R6 geometry, robustness, version, termination, and runtime
    evidence.
24. P3.R6 is complete. Result schema v6 and Parquet manifest v9 stamp analysis
    v2 and the pre-Phase-5 AI corpus; game evidence records measured runtime and
    round-cap versus occupancy-countdown termination; player evidence records
    first elimination round and opponent-lineup fingerprint. Starting-position
    controls are derived from actual starts and the full playable mask as
    eight-neighbor geodesic distance to nearest opponent/edge and distance to
    playable centroid. Robustness now uses a 20-game-prior shrunken 10th
    percentile/range instead of raw min-of-K. Runtime is excluded from replay's
    deterministic outcome hash but is summed against the shared verdict budget.
    620 Core, 18 Simulation, and 8 analytics tests pass; a three-game Parquet
    readback and the replay/resume contract passed. Next: P3.R7 corrected
    reference baseline.
25. P3.R7 is complete. Result schema v7 stamps the AI corpus in the
    replay-authoritative resolved manifest and rejects stale corpus replays.
    The two historical 50-game P3.5 conditions were rerun under isolated RNG,
    tie-aware outcomes, stable strategy identity, analysis v2, and corrected
    robustness fields. Both v2 artifacts passed manifest checks; corpus A
    reproduced its canonical outcome in a separate process; and the canonical
    resume/replay fixture passed. The immutable corrected record is
    `FungusToast.Core/docs/second-level/AI_P3_5_REFERENCE_BASELINE_V2.md`.
    Phase 4 characterization is now unblocked; no balance verdict was issued.
26. The pre-architecture mycovariant correctness fix is complete.
    `IMutationSpendingStrategy` now requires explicit draft selection;
    parameterized and intentionally random implementations each own their
    behavior; and `MycovariantDraftManager` no longer downcasts or silently
    substitutes random selection. A non-parameterized dispatch regression,
    621 Core tests, and 18 Simulation tests pass. The checked-in Unity Core
    DLL/PDB were refreshed; Unity Editor compile and normal/fast-forward draft
    validation remain manual integration checks.
27. The additive strategy-definition registry foundation is complete. Each
    registered strategy now has one immutable record binding behavior, stable
    ID, definition fingerprint, and catalog metadata. Simulation manifests,
    replay validation, profiles, and live metadata exports consume that record.
    Duplicate bootstrap metadata keys and orphaned override names now fail
    loudly. The audit exposed and removed three orphan overrides and fixed a
    duplicate `AI13` role assignment that had silently overwritten `Boss` with
    `Training`; its strong hard/elite boss metadata is now regression-tested.
    All names remain unchanged, and roster selection now rejects any request
    that would require a fabricated numbered `LegacyRandom` seat. 624 Core
    tests, 18 Simulation tests, and a
    three-game checksum-valid export smoke pass; Unity plugin binaries were
    refreshed.
28. Phase 4's architecture spike is pre-registered before either prototype.
    Its fixed backlog fixtures are trailing-state defensive fallback, a
    board-aware preferred-surge window, and owned-mutation-category-aware
    mycovariant drafting. Both designs must pass identical cases, preserve
    1,000 disabled-behavior legacy fixtures, stay within a 5% runtime envelope,
    and meet a symmetric 20% authoring-cost or unrelated-path isolation rule
    for a decisive verdict. Throwaway spike code belongs under ignored `TEMP/`.
29. The Phase 4 bake-off is complete and the full composed controller is
    invalidated for the current backlog. Both throwaway designs passed all
    three behavior fixtures and 1,000 disabled-feature parity cases. The
    revised parameterized design used 56.3%/44.4% fewer logical lines for B1/B2
    and was 21–25% faster across five fresh-process, one-million-decision runs;
    composition's better path isolation did not overcome the frozen 5% runtime
    gate. Retain `ParameterizedSpendingStrategy`, add only focused pure helpers
    or demonstrated typed seams, and keep traces opt-in. Decision record:
    `FungusToast.Core/docs/second-level/AI_PHASE4_ARCHITECTURE_DECISION.md`.
30. P4.1 current-behavior characterization is complete. New public-path tests
    pin authored mycovariant preferences and the absolute always-pick override,
    scheduled-versus-last-resort surge ordering, pre-window surge banking,
    exclusion filtering, board-aware Tendril choice, and outward/inward start
    offsets. Existing target/prerequisite tests cover sequential mutation
    spending. The focused slice passes 16/16 and the full Core suite passes
    632/632; no production AI behavior changed.
31. The remaining concrete-type dependency in mutation acquisition is removed.
    Mutator Phenotype free upgrades now consume `ExcludedMutationIds` through
    `IMutationSpendingStrategy`; the strategy base supplies the empty default
    and parameterized strategies override it. This also fixes a default-interface
    dispatch trap that initially bypassed parameterized exclusions. Both the
    existing parameterized case and a new non-parameterized implementation are
    regression-tested. Core passes 633/633 and Simulation passes 18/18; the
    checked-in Unity Core DLL/PDB were refreshed.
32. Phase 5 registry metadata validation now includes suggested Adaptation-set
    keys, so an Adaptation override for an unregistered strategy fails during
    roster initialization like every other metadata override. The atomic
    registry invariant also validates non-empty sets, duplicate IDs, and every
    referenced Adaptation ID, and now initializes `AIRoster` explicitly instead
    of depending on test order. The canonical plan was reconciled with the
    Phase 4 verdict: no legacy controller adapter or universal trace graph, no
    name reset, and automatic Adaptation resolution requires an explicit
    scenario grant count. Core passes 633/633 and Simulation passes 18/18; the
    checked-in Unity Core DLL/PDB were refreshed.
33. Final post-Phase-4 experiment-contract validation passes on the integrated
    code state. `verify-experiment-contract.sh` produced a checksum-valid source
    artifact and exact replay for experiment
    `contract_20260904T222728_526758`. Remaining Phase 5/6 work changes product
    behavior and needs an explicit scenario Adaptation grant-count rule or a
    pre-registered AI treatment hypothesis before implementation.
34. P5.6 AI starting-Adaptation rules are approved and implemented. Every AI
    gets the Adaptation matching its assigned mold icon. Campaign difficulty
    adds Training/Easy/Medium/Hard/Elite/Boss = 0/1/2/3/4/5 extras; authored
    fixed/pool additions count toward the quota and may exceed it, then the
    resolver fills without replacement from themed suggestions before global
    non-starting fallback. Selection uses a purpose-scoped per-player RNG.
    Simulation applies mold identity by slot before spore placement and treats
    explicit loadouts as additive. The behavior change increments the corpus to
    `fungus-toast.ai-corpus.phase5-starting-adaptations.v2`. Core currently
    passes 644/644 and Simulation 19/19. The versioned
    `AI_P3_5_REFERENCE_BASELINE_V3.md` freezes two new 50-game corpora; both
    completed with zero parity mismatches and valid checksums, corpus A matched
    its separate-process replay outcome, and all 8 analytics tests pass. Jake
    confirmed the Unity Editor compile and affected game flows on 2026-09-05,
    closing the Phase 5 gate.
35. The preregistered Phase 6 economy-bias pilot compared otherwise matched
    Minor, Moderate, and Max Balanced Control definitions for 100 games with
    rotating slots and Adaptations/nutrients/Mycovariants disabled. Neither
    candidate advanced: paired normalized-share lift versus Moderate was
    `+0.0116` (adjusted 97.5% CI `-0.0922..+0.1154`) for Minor and `+0.0242`
    (`-0.0763..+0.1247`) for Max, below the `+0.05` threshold with both
    intervals crossing zero. The run completed in 305.200 seconds with zero
    parity failures, valid checksums, balanced slot exposure, and exact replay
    outcome fingerprint
    `99862d893ed77f5ba541a7517f7ad4ab92587c5b6953d1ce3c908b7a5cc1c67c`.
    Per the frozen gate, do not build the candidate framework or retune a
    player-facing strategy from this result; fallback economy bias alone was
    not a useful promotion lever.
36. The next preregistered screen isolated Balanced Control's first two goal
    positions. Across 100 two-player games, Anabolic-first beat Creeping-first
    by `+0.7509` normalized board share (95% CI `+0.6335..+0.8683`) and 88% to
    12% win credit. All games completed in 325.002 seconds with zero parity
    failures, valid checksums, empty starting loadouts, and exactly balanced
    slots. This passes the advancement threshold; an unseen 140x100,
    seed-`2026090503` holdout is frozen in the canonical plan before execution.
37. The frozen Balanced Control opener-order holdout confirmed the candidate in
    the unseen 140x100 context. Across 100 games, Anabolic-first beat
    Creeping-first by `+0.8590` normalized board share (95% CI
    `+0.7512..+0.9668`) and 94% to 6% win credit. All games completed in
    292.770 seconds with zero parity failures, empty starting loadouts, valid
    checksums, and exactly balanced slots. A separate-process replay exactly
    reproduced outcome fingerprint
    `6283eca7257865fc5b9ab837815170196ca288e2c32f2577627cca0c5a3dbacd`.
    The Phase 6 gate now permits bounded candidate tooling around proven safe
    dimensions such as mutation-goal order; the Testing candidate remains out
    of player-facing pools pending explicit review.
38. P6.1 is complete. `fungus-toast.ai-candidate-genome.v1` in
    `FungusToast.Simulation/Candidates` defines a bounded, serializable
    candidate genome over ten genes covering the entire
    `ParameterizedSpendingStrategy` behavior surface. It sits beside the Phase 2
    experiment contract rather than in Core, so no AI behavior changed and the
    AI corpus version is unaffected. Genomes state their gene set in full,
    derive `candidateId` from parent lineage plus a SHA-256 behavior
    fingerprint, and declare `variedGenes`; validation fails both undeclared
    differences and declared genes that did not change, making single-variable
    treatments structural rather than procedural. Semantic bounds reject
    unknown mutation/mycovariant/category IDs, non-surge surge entries,
    out-of-range target levels, goal/exclusion overlap, and preferences not in
    Core's evaluation order. A round trip over all 132 registered parameterized
    strategies proves an extracted gene set re-materializes to Core's exact
    definition fingerprint; that test caught two first-draft bounds that
    contradicted real roster content, and established that a repeated mutation
    goal is a legitimate rising-level ladder. 48 Simulation tests and 649 Core
    tests pass, and the experiment-contract script's selective resume and exact
    replay both passed. Next: P6.2 deterministic candidate generation,
    deduplication, and lineage.
39. P6.2 is complete. `fungus-toast.ai-candidate-plan.v1` adds a validated
    generation plan and a generator that enumerates candidates exhaustively
    rather than sampling, so it takes no seed: the same plan against the same
    registry always yields identical candidates, names, lineage notes, and
    rejections in identical order. A plan whose enumeration exceeds its own cap
    fails before generating. Seven single-gene operators cover goal order,
    economy bias, high-tier preference, surge frequency, edge offset, and max
    tier; the three sweeps require declared value lists, and a value list
    without its operator is refused. Deduplication is by behavior fingerprint
    and emits typed rejections for parent duplicates, earlier-candidate
    duplicates, registered-strategy duplicates, and validation failures. Real
    roster behavior exercises all four: swapping Balanced Control's first two
    goals reconstructs `TST_BalancedControl_AnabolicFirst` and is refused, and
    promoting goals in `TST_Arch06_SurgeGrowth` inverts its rising level ladder
    into three validation rejections. 68 Simulation tests and 651 Core tests
    pass. The slice also exposed a latent non-AI defect:
    `AnalyticsEventSubscriber` kept a process-wide non-concurrent dictionary
    that tore once a second Simulation test class ran in parallel, fixed
    separately in `b3e1807` with no effect on outcomes, replay fingerprints, or
    the corpus version. Next: P6.3 staged evaluation.
40. P6.3 is partially complete: both zero-game stages are done. Static
    validation is the existing plan/genome/rejection layer, and the new
    `CandidateCharacterizationGate` adds the unit/characterization stage — it
    materializes each candidate and checks that it constructs, spends without
    throwing, buys something, honors its own declared exclusions, drafts an
    offered mycovariant, and repeats all of it identically under a fixed seed.
    Generating from all 132 registered parameterized parents produced 1,559
    proposals and 1,247 accepted candidates, and all 1,247 passed
    characterization in 2.5 seconds with zero findings; that is both a
    no-false-positive result and independent confirmation of AI seed
    determinism across 1,247 configurations. Because every failure the gate
    detects is unreachable through real materialization, `Run` takes an
    optional materializer so tests can prove each of the seven checks fires.
    78 Simulation tests and 651 Core tests pass. Still outstanding for P6.3:
    the three game-consuming stages. Those need candidates addressable by the
    manifest pipeline, which resolves strategies through `StrategyRegistry` by
    set and name, so the next slice is the generated testing catalog, then
    per-stage manifest emission and progression rules.
41. The generated testing catalog the Phase 6 gate calls for now exists.
    `GeneratedCandidateCatalog` publishes candidates into a new
    `StrategySetEnum.Generated` that `AIRoster` never registers, so a manifest
    naming a published candidate passes the ordinary
    `ExperimentManifestValidator` and its evaluation inherits the existing
    resolved-manifest and replay guarantees instead of bypassing them. Two
    additive Core changes support it: `StrategyRegistry.Register` takes an
    optional stable-ID factory so a candidate keeps its own `candidate.*`
    identity rather than being minted a second `legacy.*` one, and
    `AIRoster.AuthoredStrategySets` names the four registered sets so
    authored-content invariants stop iterating every enum value — two Core
    tests had assumed those were the same thing. Every published candidate
    carries `StrategyPool.None`, no difficulty band, and no campaign
    difficulty, so no pool-filtered selection path can reach one. Publishing is
    wholesale rather than incremental. Making candidates registrable also
    exposed a P6.1 assumption: the display-name collision rule checked every
    set, so re-publishing a candidate saw itself as a collision; it now
    excludes the generated set. 86 Simulation tests and 651 Core tests pass,
    Unity compiles against the refreshed Core plugin, and the experiment
    contract's selective resume and exact replay both passed. Next: per-stage
    manifest emission and progression rules for the three game-consuming
    stages.
42. Jake chose the evaluation shape for the remaining P6.3 stages on
    2026-09-06: a paired two-artifact swap (control runs the parent, treatment
    runs the candidate, matched seeds/slots/board/RNG) against one fixed
    opponent in a two-player context, with a holdout that must change both
    board geometry and seed. That choice exposed a latent pipeline defect and
    it is now fixed. Per-condition artifact IDs were derived from the
    condition's *shape* (players, board, strategy set), which is unique only
    because the CLI happens to encode exactly that shape into the condition ID
    it generates. A hand-authored manifest whose two conditions differ only in
    lineup — precisely a paired control/treatment comparison — derived one
    artifact ID, so the second run overwrote the first's export, or under
    `--resume` failed with an execution fingerprint mismatch that pointed
    nowhere near the cause. `ExperimentArtifactId` now derives from the
    condition ID, which the manifest already validates as unique. Artifact
    folders are renamed accordingly (`__p2_w20_h20_sTesting` becomes
    `__p2_w20_h20_s_testing`), and `verify-experiment-contract.sh` was updated
    and passes end to end. 93 Simulation tests and 651 Core tests pass.
    Note: the code for this fix was swept into unrelated commit `9f76786` by a
    concurrent session sharing this working tree; only its tests and this
    record are in the commit that names it. Next: per-stage manifest emission
    and progression rules.
43. The second blocker for the approved evaluation shape is closed. A condition
    names exactly one strategy set, but a treatment arm needs a generated
    candidate beside an authored opponent, so `GeneratedCandidateCatalog` now
    publishes an evaluation cast: candidates plus the authored references they
    are measured against. Per-name set qualification in the manifest was
    considered and rejected — Parquet records the strategy set once per run, so
    it would turn a run-level invariant into a per-player one and ripple
    through the input schema, resolved manifest, replay runner, export schema,
    and every set-grouping analytic, with three schema bumps that would
    invalidate replay of existing artifacts. A republished reference keeps its
    authored stable ID and definition fingerprint, so `strategy_id` still
    identifies a control arm exactly; only the set label changes. Reference
    metadata is copied verbatim except pools, because
    `StrategyRegistry.GetDefinition(IMutationSpendingStrategy)` resolves by
    reference across every set and a faithful copy makes it irrelevant which
    registration a metadata lookup finds — regression-tested against
    `GetThemeForStrategy` and `GetFavoredAgainstForStrategy`. A paired
    control/treatment manifest with matched players, board, set, and pairing
    group now validates and derives two distinct artifact IDs. 98 Simulation
    tests and 651 Core tests pass, and the experiment contract verified end to
    end including its checksum. Next: per-stage manifest emission and
    progression rules.
44. P6.3 is complete and the candidate loop now runs end to end: generate,
    characterize, publish, emit, run both arms, verdict.
    `CandidateEvaluationEmitter` emits a stage as two single-condition runs
    rather than one two-condition manifest, because the batch runner derives
    conditions from config strata and cannot express two conditions of
    identical shape differing only in lineup, while the analyzer pairs two
    artifact folders. Progression is refused rather than warned about, and a
    holdout must change both board and seed. Three blockers surfaced only by
    trying to run it. The verdict could not describe a strategy swap at all:
    it matched its target row requiring the same strategy ID in both arms, so
    a swap found no rows; an optional `controlStrategyId` fixes it, and
    omitting it preserves the original behavior exactly. This corrects the
    claim made when the shape was chosen — the paired machinery did not
    already support a swap. The runner also rejected the control arm because
    it required the hypothesis target in the lineup, and candidates did not
    exist for the simulator at all, since it runs as its own process with an
    empty generated set; `--candidate-catalog` loads a serialized evaluation
    cast before any lineup resolves. Input schema is now
    `fungus-toast.experiment-input.v4`; `controlStrategyId` is omitted when
    unset so existing manifests serialize byte-identically and the result
    schema stays at v7. A real comparison ran through the new path: both
    50-game arms executed from emitted command lines, and the analyzer issued
    a preregistered verdict of `not_supported` (estimate `-0.0173`, 95%
    interval `[-0.0564, +0.0218]`, margin `0.05`, 50 complete pairs). 122
    Simulation, 651 Core, and 10 analytics tests pass; the experiment contract
    verified end to end. Next: P6.4 pruning, budgets, retry caps, and
    resumable queues.
45. P6.4 is complete. `CandidateEvaluationQueue` holds durable, resumable state
    for running a field of candidates through the ladder, breadth-first by
    stage so a field is thinned at 10 games a head rather than 200. Retry caps
    distinguish two failure kinds, which is the safeguard that matters most: an
    integrity failure says nothing about the candidate and may be retried to the
    cap, while an evidence failure answers a preregistered question and stops
    the candidate immediately with no retry at any cap — retrying a lost
    hypothesis until it passes would turn the staged gates into a search for a
    favorable sample. Budgets are checked before dispatch rather than after, so
    a stage that cannot fit is never started; the runtime budget projects from
    the queue's own measured throughput rather than an authored guess. Two
    interval-based pruning rules: futility (the optimistic bound is below the
    margin) and domination (another candidate's whole interval sits above
    theirs, compared only within one stage since intervals from different game
    counts are not comparable). The 100-game ceiling holds because it is per
    batch and each arm is its own batch, so a holdout is two runs of 100. 138
    Simulation, 651 Core, and 10 analytics tests pass. Next: P6.5 ranking
    strength and robustness separately from archetype fidelity.
46. P6.5 is complete. `CandidateRanking` reports four independent measures and
    deliberately publishes no composite score, since collapsing them would let a
    strong-but-fragile candidate outrank a steady one or hide that a field
    converged on one behavior. Strength orders by the interval's lower bound
    rather than the point estimate. Robustness reports the worst context and
    whether the estimate kept its sign, and treats one context as not
    demonstrating robustness at all. Lineage fidelity compares observed category
    profiles against the parent's actual behavior rather than an authored
    archetype label, because generated candidates carry placeholder metadata
    until Phase 7 assigns bands from evidence. Behavioral diversity uses the raw
    per-mutation build instead, because category granularity is right for
    fidelity but collapses genuinely different candidates onto identical
    vectors. Over a seven-candidate field fidelity ranged `0.836`-`1.000` and
    diversity `0.084`-`0.170`, with promote-to-front candidates correctly the
    most drifted (observed Growth 21 to 14, Cellular Resilience 5 to 17). The
    queue now keeps per-stage measurements rather than overwriting, which is
    what makes cross-context robustness computable. 147 Simulation and 651 Core
    tests pass. Next: P6.6 promotion packet.
47. P6.6 is complete, and Phase 6's gate is met except for one piece.
    `CandidatePromotionPacket` assembles the gene-level diff against the parent,
    lineage with the parent's definition fingerprint, per-stage artifact IDs and
    contexts, measurements with intervals, the four ranking measures, the
    observed category profile, and every recorded failure and retry;
    `CandidatePromotionPacketMarkdown` renders it for human review. The packet
    reports mechanical eligibility and stops there, since a packet that
    recommended promotion would be quietly doing the reviewing that the gate
    reserves for a person. Blockers cover a status short of passed, a missing
    holdout, robustness in fewer than two contexts, and an advantage that
    reversed sign between contexts. Gate assessment: generate, reject, evaluate,
    and add-to-catalog-without-manual-edits are all done, and no candidate can
    reach a player-facing pool because every generated entry carries
    `StrategyPool.None`. Outstanding is an unattended driver: every component
    composes and the loop has been run end to end, but launching each arm's
    process, running the analyzer, and feeding the verdict back into the queue
    were done by hand. That is process orchestration rather than new evaluation
    logic. 155 Simulation and 651 Core tests pass.
48. The unattended driver is done, closing Phase 6. `CandidateEvaluationDriver`
    runs a queue to completion — emit, run both arms, analyze, record, prune,
    persist, repeat — with arm execution and analysis injected so the decision
    logic is testable without spawning processes;
    `ProcessCandidateExecution` supplies the process-backed defaults. Arms stay
    separate processes deliberately, which forces a candidate to arrive through
    the catalog file rather than surviving in memory. A failed arm or analysis
    is always an integrity failure; comparison and holdout pass or fail on their
    verdict, and a missing verdict there is integrity rather than a loss;
    calibration fails only on a clear regression; smoke never judges a
    candidate. Building it exposed a real defect in P6.4's pruning: futility was
    evaluated against the most recent interval including smoke's, whose few
    games per arm make it noise — the gates say never promote on smoke, and
    eliminating on it is the same mistake inverted. Pruning now ignores anything
    shallower than calibration. It also caught that a paired summary contains one
    row for the swapped slot and one for the unchanged opponent, so the reader
    now selects the row where the strategies actually differ rather than
    whichever came first. 166 Simulation and 651 Core tests pass.
    Jake set the near-term goal on 2026-09-06: use this machinery to identify
    over- and under-powered mutations, then tune ability strength,
    prerequisites, max-level bonuses, or add countering effects. The genome
    already carries the lever for that in `ExcludedMutationIds` — running a
    strategy with and without a mutation under matched seeds measures its
    contribution directly — but no generation operator produces ablations yet.
    Next: a mutation-ablation operator.
49. The mutation-ablation operator is done, and Jake clarified on 2026-09-06
    that there are two goals, not one: balancing mutations *and* identifying and
    tuning effective AI strategies. Ablation serves both, since a large drop
    when mutation X is removed says both that X is strong and that the strategy
    depends on it. `AblateTargetGoal` emits one candidate per distinct build
    goal, removing every occurrence of that mutation from the plan and blocking
    it outright; paired against the untouched parent, the difference is what
    that mutation contributed. Verified against the roster: exclusions hold on
    every acquisition path, and ablating Anabolic Inversion actually *grows*
    the observed build from 12 mutations to 14 as freed points go elsewhere,
    which is exactly why this needs measuring rather than reasoning about.
    Two correctness issues came out of it. Blocking a mutation also blocks
    everything gated behind it, so the measured effect is not that mutation
    alone; the operator now walks the prerequisite graph and records the
    downstream goals on the candidate — real chains were found, such as
    Necrosporulation gating Catabolic Rebirth. And pruning was direction-blind:
    an ablation hunts large *negative* differences, which increase-shaped
    futility pruning would have discarded first, silently deleting exactly the
    important mutations. Futility and domination pruning now require an explicit
    direction with no default, the calibration regression check applies only to
    increase hypotheses, and the driver passes the plan's direction through.
    176 Simulation, 651 Core, and 10 analytics tests pass. Next: Phase 7
    contextual band calibration, which is the roster-wide half of the strategy
    goal — measuring how strong each existing strategy is, rather than whether
    one variation beats its parent.
50. Jake confirmed Unity plays fine on 2026-09-07, closing the manual gate for
    everything through the ablation operator. P7.1 is complete.
    `ContextTaxonomy` implements the P3.4 class table, which had existed only as
    documentation: player-count, board-scale, aspect, geometry, and start-regime
    classes derived from resolved values rather than a preset list, with
    thresholds pinned to the anchors the plan names and deliberately not
    tunable. `CalibrationMatrix` freezes the context set before any measurement,
    split into a calibration half thresholds are fitted on and a holdout half
    reserved to check them. Validation refuses a context ID that does not start
    with its own derived rollup key, so a matrix cannot claim coverage it lacks;
    refuses a holdout reusing a calibration board, player count, or seed; and
    requires the calibration half to vary at least two player-count and two
    board-scale classes, since a matrix varying neither can only produce a
    global label with no evidence it generalizes. The checked-in
    `calibration-matrix.v1.example.json` freezes the reference panel Jake chose
    on 2026-09-07: the 19 `Proven` strategies solo play already draws from, so
    the yardstick is the opponents players actually meet. Sizing that panel
    exposed two problems the matrix now solves. One condition cannot supply a
    panel — 19 strategies sharing 100 two-player games get ten each — so a
    context declares `repeats` at consecutive seed blocks and
    `minimumGamesPerStrategy` is checked against panel size before anything
    runs, with the error naming the repeats needed. And even exposure is not
    fair opposition: `StratifiedCycle` slides a window over a fixed ordering, so
    in two-player games each strategy would face only its two neighbours and its
    rating would describe those matchups rather than general strength;
    `CoverageBalanced` over-samples rare themes for the same reason. The matrix
    requires `RandomUnique` whenever the panel exceeds a lineup, and checks that
    context seed spans do not overlap. Jake approved raising the per-condition
    game ceiling on 2026-09-07, having confirmed that agent token usage does not
    scale with games run — it is driven by how much run output is read back, and
    only summaries are read. The ceiling now follows the evidence stage: it is a
    promotion safeguard, so the four staged gates keep their frozen counts while
    an exploratory run, which cannot carry a hypothesis or emit a verdict, may
    run up to 1,000 games per condition. No schema bump, because the change only
    widens an accepted range and an older binary rejects an over-sized manifest
    rather than misreading it. The frozen matrix is 1,600 games across 7
    conditions with at least 30 games per strategy per context. 221 Simulation
    and 651 Core tests pass, and the experiment contract verifies end to end.
    Next: P7.2, running the matrix and quantifying slot, geometry, and lineup
    effects.
51. P7.2 scaffolding is in: `CalibrationConditionEmitter` renders runnable
    conditions with derived experiment IDs and `CalibrationDriver` runs them
    with durable resumable state, retrying a transient failure inside the pass
    rather than leaving a hole for analysis to find, refusing to resume against
    a different matrix, and costing only the added contexts when a matrix is
    widened. Running one condition for real proved the whole path — emit, run,
    analyze, read per-strategy shares with intervals — and exposed a wrong
    assumption in the P7.1 sizing. The artifact measured two strategies, not
    nineteen: the runner resolves its lineup once per run and rotates only slots
    within it, so a 300-game duel condition measures one pair rather than the
    panel. Every per-strategy sample calculation in P7.1 assumed the lineup was
    redrawn per game. The fix is per-game lineup selection from a purpose-scoped
    deterministic stream; enumerating all 171 duel pairs would work today with no
    code change and is statistically cleanest, but multiplies conditions by two
    orders of magnitude for the same evidence. 231 Simulation and 651 Core tests
    pass. Next: per-game lineup selection, without which the frozen matrix
    measures far less than it claims.
52. Per-game lineup selection is done, closing that gap. `PerGameLineupSelector`
    draws each game's lineup from a purpose-scoped stream keyed on that game's
    own seed, so a context samples the field, a replay reproduces the same
    lineups, and draw count cannot perturb gameplay. Enumerating all 171 duel
    pairs was considered — statistically cleanest, since every pair would meet
    equally often — but multiplies conditions by two orders of magnitude for the
    same evidence. Selection is opt-in via `--per-game-lineups`, added by the
    emitter only when the panel exceeds the table, so every existing run behaves
    exactly as before; when the panel is the table no selector is created, which
    is why the defect went unnoticed until a panel larger than a table was
    measured. Verified by running it: 40 two-player games over the 19-strategy
    panel measured all 19, with appearance counts spread 11 down to 1 around the
    expected mean of 4.2, where the same run previously measured two. 238
    Simulation and 651 Core tests pass and the experiment contract verifies end
    to end. Next: P7.2 proper — running the frozen matrix and quantifying slot,
    geometry, and lineup effects.
53. P7.2 through P7.4 are complete for strategy strength. The frozen matrix ran
    clean on 2026-09-07: 1,600 games across 7 conditions, zero failures, 96
    minutes, 145-195 games per strategy. `StrategyBandClassifier` places
    strategies into difficulty bands from parity-relative thresholds that were
    frozen before the campaign finished, so they could not be drawn around the
    results; placement uses the interval bound arguing against the band, and thin
    evidence is reported rather than guessed. Pooling averages interval bounds
    rather than inverse-variance weighting, which deliberately does not narrow
    the interval, because contexts genuinely differ and treating that as noise
    would claim confidence the design does not earn. Results are frozen in
    `AI_P7_REFERENCE_BANDS_V1.md`: a 12.5x spread across the strategies solo
    players face (`1.915` down to `0.153`), and six of nineteen contradicting
    their authored power tier — including one authored `Strong` and used as a
    Boss that measures Easy at `0.490`, and one authored `Spike` measuring
    `0.153`. Random per-game lineups gave uneven exposure (18-39 per cell against
    an expected 31.6), so six strategy/context cells fell under the 25-game floor
    and are reported unplaced; overall bands are unaffected. 251 Simulation and
    651 Core tests pass. Next: P7.5 regression alerts, then Phase 8 — or acting
    on these findings, which is a balance decision for Jake rather than an
    engineering one.
54. Jake approved relabelling from measurement on 2026-09-07. Seven metadata
    corrections applied to the Proven set: two authored `Strong` raised to
    `Spike` (measured Elite at 1.915/1.866), `Filament Regrowth` and
    `Power Mutations Max Econ` lowered to `Standard` (measured Normal), and
    `TST_CreepingNecroRegressionCascade` plus
    `Best_MaxEcon_Surge10_HyphalSurge` lowered to `Weak`. The Boss role on
    `TST_CreepingNecroRegressionCascade` became `Experimental`, since a strategy
    measuring Easy in all seven contexts cannot keep a Boss promise. One Core
    test pinned Filament Regrowth as Strong from authored intent and now asserts
    the measured value with the evidence cited.
    Campaign slotting was **not** changed, and should not be from this evidence:
    the panel measured is `Proven`, campaign presets reference only `CMP_*`
    strategies, and neither weak strategy appears in any preset. Both do affect
    solo play, which draws from `Proven`. Rearranging campaign difficulty needs
    the same matrix run against the Campaign set first. This also corrects an
    earlier characterisation: the Boss label was decorative metadata, not a
    campaign encounter players meet.
    Diagnosis is recorded in the reference doc. Fungicide investment correlates
    with strength at `r = 0.792` (buyers average 1.202, the five non-buyers
    0.409); the three `RegressionCascade` strategies sink 12-16 levels into
    Substrate Ecology instead and occupy three of the bottom five. Two causal
    tests on the weakest strategy both came back null: lifting its Tier4 cap
    gave `-0.0004` (CI `-0.011..+0.010`), and changing MaxEconomy to Neutral
    produced bit-identical games, so both genes are inert for it. Its weakness
    is its two-goal plan, which leaves it 5 Growth levels against 16-21 for
    every other strategy. The Fungicide correlation remains causally untested;
    an ablation sweep would settle it. 251 Simulation and 651 Core tests pass.
    Next: P7.5 regression alerts.
55. The Fungicide correlation was tested at mutation level and is **confounded,
    not causal**. All seven Fungicide levels in every top strategy are one
    Tier-1 mutation, `Mycotoxin Tracer`, reached through the fallback path and
    never declared as a goal. It cannot be ablated: it is a prerequisite of
    `Necrosporulation`, which the strong strategies target, and of
    `Catabolic Rebirth` through it. The generator marks the ablation
    unachievable and characterization rejects it as `ViolatedExclusions`. So
    `r = 0.792` measures "targets the Necrosporulation line" rather than any
    value of Fungicide itself; the `RegressionCascade` family targets
    `NecrophyticBloom` — a different mutation despite the name — and is never
    forced to buy the Tracer. No strategy in the panel buys it without needing
    it, so its own contribution cannot be isolated within this panel.
    Two enabling pieces landed. `AblateObservedPurchase` ablates any mutation a
    parent actually buys, not just declared goals, which is what mutation-level
    diagnosis needs since the most-bought Fungicide mutation is fallback-only.
    And a real defect was found and fixed: `PickBestTendrilMutation` substituted
    the best-direction tendril without re-applying the exclusion list, so an
    excluded tendril could be reacquired — the same bypass free upgrades once
    had. No registered strategy excludes a tendril so no existing result
    changes, but it would have silently broken any tendril ablation or
    controlled treatment. The unachievable-ablation detector was also corrected
    to walk the full prerequisite closure rather than only goal-to-goal links.
    652 Core and 254 Simulation tests pass.

56. A guard against the class of error item 55 represents. Jake's point was
    that the Fungicide conclusion was predictable from the prerequisite tree
    before any effort was spent on it, and that the pattern will recur — every
    root mutation and low-tier gateway produces the same spurious correlation,
    and any category dominated by one inherits it. The root cause is that a
    realized build is not a set of choices: it is declared goals plus whatever
    the prerequisite closure forced. `StructuralConfoundScreen` now partitions
    every mutation in an observed build into `Goal`, `RequiredByGoal`, or
    `Free`, and screens a panel so that only `FreeVariation` mutations may be
    reported as a purchase-level lead; `ExplainWhyNotEvidence` returns the
    sentence to write instead of the correlation. It is pure graph work over
    the prerequisite closure — no games, milliseconds — so the check is cheap
    enough to run when a lead is *formed* rather than when an experiment is
    launched, which was the actual sequencing failure. A regression test
    asserts `Mycotoxin Tracer` is never reportable across the Proven panel.
    Run over the panel the result is far larger than the case that prompted it:
    **17 of the 24 mutations the panel buys are not usable as purchase-level
    evidence**, and the most universal ones are the most confounded —
    `Mycelial Bloom`, `Homeostatic Harmony`, and `Mutator Phenotype` appear in
    all nineteen builds and were forced in 15–18 of them. Only four mutations
    vary freely across three or more owners, and only `Creeping Mold` has real
    sample. That is the honest size of the purchase-level evidence base.
    The deeper rule is recorded in the plan's *Structural confounding* section:
    correlate over genes rather than builds, because goals and biases are what
    an author chose and purchases are what the tree then forced.

57. The Campaign-set matrix ran on 2026-09-07: all 53 Campaign strategies,
    six contexts, 1,800 games, no failed or skipped conditions, 3,647s.
    Results are frozen in `AI_P7_CAMPAIGN_BANDS_V1.md`, and they say the
    campaign difficulty ladder does not hold. Median parity-normalized share by
    authored tier runs Training `0.415` < Easy `0.455` < **Elite `0.990`** <
    Medium `1.194` < Hard `1.902` — **`Elite` is the fourth-strongest tier of
    five and its median is below parity**, so a player promoted from Hard to
    Elite gets an easier fight. Six of the ten Elite bosses measure at or below
    parity and four band as `Easy`; the worst,
    `CMP_AnabolicBeaconRhizolith_Elite`, is authored `Strong`, slotted `Elite`,
    used as a Boss, and holds `0.498` — half an average opponent's board share.
    The middle tiers are not tiers: `Easy` and `Medium` each span ~14× and
    overlap almost totally, with `AI12` slotted `Easy` at `1.959` (second
    strongest in the panel) and a `Medium` entry at `0.141`. Twenty-five of 53
    strategies sit in `Medium`, so for half the roster the label carries almost
    no information. `Training` and `Hard` are internally tight at 1.9× and
    correctly ordered, so the ladder's ends work and its middle and top do not.
    Two strategies could not be placed at all:
    `CMP_Bloom_ToxinborneBallistospore_Hard` (2.244) and
    `CMP_Bloom_ToxinborneJetting_Medium` (2.062) return `IntervalTooWide` in
    every context on adequate games, which is the signature of boom-or-bust
    rather than reliable strength; they should not be slotted on pooled mean.
    **A reslotting is proposed but deliberately not applied** — how many
    encounters belong per tier and how the campaign paces them is a design
    call, and it needs a Unity validation pass.

58. The campaign reslotting was applied on 2026-09-07 at Jake's direction.
    **45 of the 53 strategies changed tier.** The band classifier's four-way
    thresholds leave the parity band nearly empty, so the campaign ladder got
    its own five, frozen in `AI_P7_CAMPAIGN_BANDS_V1.md`: `Elite` at `1.50`,
    `Hard` at `1.25`, `Medium` at `0.95`, `Easy` at `0.50`, `Training` below,
    giving 13/5/7/12/16. All six under-strength bosses left `Elite`;
    `CMP_AnabolicBeaconRhizolith_Elite` fell to `Training`. `AI12` went `Easy`
    to `Elite`, `AI13` `Hard` to `Elite` — which required updating the test
    pinning AI13's authored tier, though its `Boss` role and `Strong` power tier
    are untouched, since measurement says how strong a strategy is and authoring
    says what it is for. 652 Core and 259 Simulation tests pass; Unity Core
    DLL/PDB refreshed.

    **The reslotting is cosmetic on its own, and that is the more important
    finding.** A strategy's `CampaignDifficulty` is read in only two places — a
    label in the Board Preset inspector and an optional `StrategyCatalogFilter`
    predicate. It does *not* select which AIs a level fields: every level's
    roster is a hand-authored name list in its `BoardPreset` asset, either a
    fixed `aiPlayers` lineup or `aiStrategyPool` + `pooledAiPlayerCount`. The
    same enum's *other* use, `CampaignState.startDifficulty`, is unrelated to
    strategy metadata and does drive live levers: extra AI starting adaptations
    (0/1/2/3/4/5 by difficulty) and how far the human's allowed starting tiles
    slide toward worse positions.
    Joining each preset's roster with measured shares gives the real curve,
    which climbs `0.42` → `1.44` over sixteen levels and is far healthier than
    the metadata was, but dips at five levels. Three matter: **Campaign15, the
    finale, is the third-weakest of the last six** because it duplicates
    Economancer and HoardsporeRegent (four of seven seats on two strategies) and
    spends a fifth on `CMP_Surge_BeaconSprinter_Medium` at `0.358`;
    **Campaign10, named "4 AI Elite", is the softest of its neighbourhood** at
    `1.052` and is the only level fielding `CMP_AnabolicBeaconRhizolith_Elite`
    (`0.498`); and **Campaign2 is the sharpest drop**, leaving level 3 easier
    than level 2. Fixing these means editing BoardPreset assets, which is a
    pacing decision rather than a measurement one, so none were changed.

59. The campaign board presets were rerostered on 2026-09-07 at Jake's
    direction, so measured difficulty now rises at **every one of the sixteen
    levels**, `0.144` at Campaign0 to `1.805` at the finale. Board sizes, seat
    counts, human starting pools and level titles are untouched; only which
    opponents each level fields changed. The mean is a relative difficulty
    index, not a prediction of in-game share — shares were measured against a
    mixed panel and do not add up within one lineup.
    Four things worth remembering. **The finale now fields `AI13`**, which is
    authored `Role = Boss`, `PowerTier = Strong`, measures `2.076`, and
    previously appeared in no campaign level at all; the duplicated Economancer
    and HoardsporeRegent seats and the `0.358` filler are gone. **Campaign10's
    boss slot carried an Iron Shell loadout on the wrong strategy** —
    `adaptation_6/10/8` on `CMP_AnabolicBeaconRhizolith_Elite` (`0.498`, no
    suggested sets of its own), which is nearly
    `CMP_Defense_IronShell_Elite`'s own authored set `adaptation_6/10/7`, so
    Iron Shell (`1.284`) now holds the slot and Rhizolith moved down to
    Campaign4. **Authored `startingAdaptationIds` are a genuine difficulty
    lever**, not flavor: `AIStartingAdaptationResolver` adds them
    unconditionally and only tops up to the difficulty quota afterwards, so a
    boss with three authored adaptations still has three at `Training` where
    everyone else has none — Campaign10 is the only level using it. **Both
    Toxinborne variants are deliberately unfielded** because they are the only
    strategies the matrix could not place, so their effect on a level's
    difficulty is unpredictable; they suit the unused `bossBoardPresets` pool
    once their variance is measured. 51 of 53 strategies are fielded.
    `scripts/validate_campaign_ai_rosters.py` enforces the invariants: unknown
    names (which would silently fall back to a random lineup), duplicate seats,
    pools smaller than their seat count, and any level whose mean fails to
    exceed its predecessor. Negative-tested against a reintroduced duplicate and
    a typo.
60. Post-pull validation caught one stale test left by the campaign reroster:
    `Campaign_progression_board_presets_only_use_cmp_strategy_names` still
    treated the `CMP_` prefix as a runtime invariant, although the measured
    roster intentionally fields registered Campaign entries named `AI12`,
    `AI13`, and `TST_*`. The proposed naming standard below explicitly remains
    unapproved, and runtime selection is based on Campaign-set registration,
    not a prefix. The regression now verifies that every strategy referenced by
    a BoardPreset resolves in `CampaignStrategiesByName`, preserving the actual
    safety property without rejecting valid measured entries.

61. P7.5 regression-alert foundation is in. `StrategyRegressionAlerts` compares
    version-matched calibration snapshots and reports measured band movement,
    material-context/robustness changes, category-profile archetype drift,
    replay parity failures, and abnormal fallback or decision-failure rate
    increases. A missing profile or execution-health record is an explicit
    evidence gap, never silently interpreted as a zero rate; a classifier
    version change refuses all band comparisons. Versioned JSON snapshots and a
    Markdown report retain baseline/current matrix IDs, classifier version, and
    generation time beside the alert set. The detector is pure and tested;
    next, instrument/export the execution-health inputs from calibration
    artifacts and invoke the report as part of each recalibration run.

62. P7.5 execution-health export is in. Each funded AI mutation-spending turn
    now records a decision count and its actual points spent, while reaching a
    generic fallback branch records a separate fallback count; intentionally
    banking points is not mislabeled as a decision failure. Both counts are
    carried through game results into `players.parquet`, and the Unity Core
    plugin was refreshed. Next: aggregate those player rows into a calibration
    snapshot and invoke the persisted regression report after a recalibration.

63. The offline analyzer now writes `strategy_execution_health.csv`, grouped by
    stable strategy identity, with total funded decisions, fallback-branch
    decisions, and their observed rate. Legacy artifacts without the telemetry
    yield an empty health table rather than fabricated zeroes. Local Python
    unit execution is blocked because WSL lacks the repo's `numpy` dependency;
    the script passes syntax compilation. Next: have the calibration reader
    load this health artifact into a `StrategyRegressionSnapshot` and provide a
    command that writes the paired snapshot/report artifacts.

64. P7.5's artifact bridge is complete. `CalibrationMeasurementReader` now
    aggregates each completed condition's `strategy_execution_health.csv` into
    the durable regression snapshot; absent files and incomplete conditions are
    surfaced as evidence gaps, never healthy zeroes. The simulator's
    `--write-regression-snapshot` command writes the versioned snapshot from a
    calibration state plus analyzed artifact root, and with
    `--regression-baseline-snapshot` writes the paired Markdown alert report.
    Snapshot-building coverage includes aggregation and the missing-health gap;
    all 266 Simulation tests, plus Core and Simulation builds, pass. Category
    profiles and replay-parity telemetry remain intentionally absent until
    their own artifact sources exist, so the existing alert engine continues to
    report those as evidence gaps rather than guessing.

65. P7.5 category-profile evidence is now artifact-backed. The offline analyzer
    emits `strategy_category_profiles.csv`, summing each strategy's observed
    final mutation levels by category; the calibration reader aggregates those
    vectors across completed conditions into `StrategyRegressionSnapshot`.
    Therefore a strategy that shifts its realized build category mix can produce
    an archetype-drift alert instead of an unconditional missing-profile gap.
    Missing profile artifacts still remain explicit gaps. All 266 Simulation
    tests and Core/Simulation builds pass; Python unit execution is unavailable
    on this checkout because no documented `.venv` exists, so the analyzer was
    syntax-compiled only. Replay-parity telemetry remains the final P7.5 source
    gap.

66. P7.5 alert semantics are hardened: an unavailable decision-failure or
    replay-parity dimension is nullable in `StrategyExecutionHealth` and emits
    its own evidence-gap alert. Snapshot assembly no longer fabricates zero
    failures for dimensions that the health CSV does not observe. This preserves
    the valid fallback-rate comparison while preventing a clean-looking report
    from overstating evidence. 267 Simulation tests and the Simulation build
    pass. The next concrete source work is a bounded calibration replay verifier
    that records parity results without attempting to replay the full matrix in
    this session.

67. Replay validation now accepts the same 1,000-game exploratory ceiling as
    calibration artifacts. Previously `ResolvedExperimentReplayRunner` rejected
    valid exploratory conditions above the 100-game decision-stage cap, making
    the planned parity verifier unable to inspect the frozen calibration matrix.
    267 Simulation tests and the Simulation build pass.

68. The bounded calibration replay verifier is in. Running
    `--verify-calibration-replays` with the saved state and artifact root
    replays only completed conditions and writes
    `calibration-replay-parity.json` after each attempt. A failed or missing
    condition is recorded without abandoning later evidence, making the command
    safe to resume after a code-fingerprint mismatch or an outcome mismatch.
    268 Simulation tests and the Simulation build pass. Next: join this durable
    result into snapshots so per-strategy parity failures replace the current
    evidence gap.

69. Replay-parity results now flow into `StrategyRegressionSnapshot`: every
    strategy appearing in a verified condition receives the number of failed
    condition replays, while an absent or incomplete result file remains null
    and therefore alerts as an evidence gap. The snapshot-builder test proves a
    successful persisted replay result resolves to zero failures. 268 Simulation
    tests pass.

70. P7.5 decision-failure telemetry is now defined and exported: it records
    only an avoidable idle turn — funded points remain, the strategy did not
    declare banking, and at least one legal upgrade was affordable. Generic
    fallback use, unaffordable options, exhausted trees, prerequisites, surge
    plans, and failed simulation runs are not mislabeled as decision failures.
    The count flows through Core, Parquet, analyzer CSV, and regression snapshots;
    the Unity Core DLL/PDB was refreshed. 268 Simulation tests, Core and
    Simulation builds, and analyzer syntax compilation pass. Unity Editor
    compile plus normal and fast-forward AI spending are validated.

71. P8.1 has its first reusable behavior-comparison primitive.
    `RosterBehaviorComparison` observes the complete roster with the same
    deterministic characterization script used for candidate evaluation, then
    compares each pair by raw mutation-build cosine similarity and the coarser
    category-profile similarity. Raw mutation similarity is deliberately the
    redundancy signal: two strategies can have identical category totals while
    pursuing different mutations. The result intentionally does not declare a
    retirement, counter, or player-value verdict; similarity only identifies
    candidates for review, which still need contextual matchup evidence. Three
    focused Simulation tests pass, including the whole Proven roster (19 profiles
    and 171 pairs). Next: render the comparison into a durable P8.1 evidence
    artifact and combine it with measured context and matchup evidence before
    proposing any roster changes.

72. P8.1's deterministic behavior evidence is complete. The new
    `--write-roster-behavior-report` command writes a provenance-stamped Markdown
    artifact with current code hashes, stable IDs, definition fingerprints, complete
    observed builds, and all pairwise raw/category similarities. The frozen Proven
    artifact is `AI_P8_ROSTER_BEHAVIOR_V1.md`: four of its 171 pairs have an exact
    observed raw build — Creeping>Necrosporulation/Filament Regrowth,
    Grow>Kill>Reclaim(Econ)/Grow>Kill>Reclaim(Econ/Reclaim), and the two Balanced
    Control/CampaignMirror pairs. They are not automatic retirement targets. The P7
    reference matrix measures different shares within every pair (0.965/1.058,
    1.372/1.373, 1.866/1.915, and 1.347/1.271 respectively), confirming that the
    scripted spender is only one behavioral surface. There is no matched matchup
    matrix, so counter claims and merge/retire recommendations remain evidence gaps.
    All 272 Simulation tests pass. Next: P8.2 target-matrix policy, with the static
    review candidates and matchup-evidence gap explicit rather than hidden.

73. P8.2's policy proposal is recorded in
    `AI_P8_TARGET_MATRIX_PROPOSAL_V1.md`; it makes no gameplay or roster change.
    The proposed solo ceiling is 15 behaviorally distinct strategies, distributed
    4 Easy / 4 Normal / 4 Hard / 3 Elite. The current 15 distinct observed builds
    are bottom-heavy (7/4/2/2), so the future action surface is three excess Easy
    slots and gaps of two Hard plus one Elite — not a justification to relabel any
    current strategy. Exact-build matches need controlled reactive/draft/surge or
    real-game evidence before being merged, and a counter claim now has an explicit
    50-game matched comparison plus 100-game holdout gate. Next: P8.3 inventory
    the review candidates and decide retain/merge/retire/replace only on that
    evidence.

74. P8.3's first exact-build review screen ran cleanly. With the two-player
    Proven lineup, rotating slots, seed `2026091001`, 160x160 board, and nutrient
    patches, Mycovariants, and starting Adaptations all disabled, Filament Regrowth
    earned 29/50 win credit (58%, mean normalized board share 1.053) against
    Creeping>Necrosporulation's 21/50 (42%, 0.947). Their raw scripted builds are
    identical, so the difference confirms a real-game behavioral surface outside
    that screen; it is exploratory and has no holdout, therefore blocks an
    automatic merge rather than proving a permanent retain decision. The new
    `--summarize-direct-match` command reads a completed two-strategy Parquet
    artifact without needing the optional Python environment. Next: either repeat
    this review under the preregistered holdout matrix or screen another exact-build
    pair; do not retire either member yet.

75. The second exact-build screen used the same systems-off, rotating-slot protocol
    with seed `2026091002`. Grow>Kill>Reclaim(Econ/Reclaim) earned 26/50 win credit
    (52%, mean normalized board share 0.964) against Grow>Kill>Reclaim(Econ)'s
    24/50 (48%, 1.036). This exploratory sample is effectively even and cannot
    establish either a separate role or a merge; it leaves this pair as an explicit
    holdout-review candidate rather than a roster action. Two of the four exact-build
    pairs are now screened; the two Balanced Control/CampaignMirror pairs remain.

76. All four exact-build pairs have now received the same 50-game exploratory
    direct-match screen. With seed `2026091003`, CampaignMirror AnabolicFirst beat
    BalancedControl AnabolicFirst 29/21 (58%/42%; mean normalized board share
    1.083/0.917). With seed `2026091004`, BalancedControl MaxEconomy beat its
    CampaignMirror 27/23 (54%/46%; 1.084/0.916). Alongside the earlier Filament
    58%/42% split and Reclaim's 52%/48% near-even result, identical scripted builds
    clearly do not license an automatic merge. These are screens, not holdouts: no
    pair may be retained, merged, or retired from these point estimates alone. P8.3
    now has a complete review inventory; the next valid action is preregistered
    holdout evidence for an actual merge/retire hypothesis, or P8.4 work on the two
    Hard and one Elite gaps identified by P8.2.

77. P8.4's candidate-search protocol is now recorded in
    `AI_P8_CANDIDATE_SEARCH_PROTOCOL_V1.md`. It defines three non-player-facing
    lanes: Hard economy/control, Hard surge tempo, and Elite large-board scaler.
    Each names a parent family, bounded generator operators, an observable
    distinction, and the staged evaluation evidence required before a band or
    promotion claim. The protocol also records a real dependency: P8.2 requires
    diversity against the retained fifteen, while P8.3 intentionally made no
    retain/merge/retire decision from exploratory screens. Until that reference
    panel is recorded, generated builds may be static observations but cannot
    truthfully fill a matrix gap. Next: establish the retained-panel reference
    list (including any explicitly unresolved P8.3 slots), then commit bounded
    JSON generation plans for the three lanes.

78. Jake authorized an evidence-backed provisional retained-panel reference for
    P8.4. It keeps the four strongest measured Easy identities, uses the
    higher-share member of each exact-build pair only for diversity screening,
    and opens exactly H1 Hard economy/control, H2 Hard surge tempo, and E1 Elite
    large-board slots. The three lowest Easy lines remain in the repository but
    leave active-progression planning: AnabolicBeacon (0.366),
    Growth/Resilience (0.333), and Best_MaxEcon_Surge10_HyphalSurge (0.153).
    The last is explicitly not an H2 source because P7's causal checks already
    rejected its Tier-cap and timing genes as its remedy. Three bounded,
    checked-in candidate-generation plans now seed the open lanes; tests prove
    each plan validates and emits at least one structurally valid candidate.
    No candidate has been promoted or assigned a difficulty band.

79. Candidate plans can now be materialized without hand-editing an evaluation
    catalog: `--generate-candidate-catalog <plan>` plus
    `--write-candidate-catalog <path>` creates a generated-only catalog, includes
    the parent automatically, and accepts repeatable `--candidate-reference
    StrategySet:name-or-id` options for authored opponents. The command reports
    all deterministic duplicate/validation rejections. An end-to-end H1 smoke
    loaded the emitted catalog, ran a generated candidate against its authored
    reference, and completed with zero parity mismatches. This is tooling only;
    no generated candidate enters an authored pool.

80. The first P8 H1 candidate was screened and stopped at calibration. The
    generated-catalog behavior-report command now loads its catalog before
    resolving the requested set, allowing a static report over generated
    candidates plus the provisional retained panel. Of five novel H1 candidates,
    three reproduced the parent build and were screened out. The selected
    opening-order candidate `candidate.tst-balancedcontrol-maxeconomy.959c542898cc`
    completed the 5-game smoke and the preregistered 20-game paired calibration
    against `TST_BalancedControl_MaxEconomy`, with
    `Grow>Kill>Reclaim(Econ/Reclaim)` fixed as opponent (160x160, rotating slots,
    seed `2026091101`, nutrients/Mycovariants/starting Adaptations off). Its
    calibration normalized-board-share difference was `-0.2387` (95% CI
    `-0.3833..-0.0941`); the entire interval is below the frozen `-0.05`
    regression boundary. It is stopped on evidence, not retried, and neither the
    50-game comparison nor holdout was run. The protocol now contains the
    preregistration; next: screen the remaining H1 candidate whose observed
    build differs from the parent, then continue only if it clears calibration.

81. The remaining H1 resource-policy candidate cleared its preregistered
    calibration gate. Its five-game smoke and 20-game calibration used the
    frozen 160x160, rotating-slot, seed-`2026091102` paired swap against
    `TST_BalancedControl_MaxEconomy`, with
    `Grow>Kill>Reclaim(Econ/Reclaim)` fixed as opponent and nutrient patches,
    Mycovariants, and starting Adaptations disabled. The calibration treatment
    had been interrupted by the prior session and was resumed from durable state;
    both completed artifacts have valid manifest checksums. Candidate-minus-parent
    normalized board share was `-0.1075` (95% CI `-0.2727..+0.0577`). The upper
    bound is not below the frozen `-0.05` regression boundary, so it advances to
    the 50-game comparison. This does not support a promotion or band claim.

82. The remaining H1 candidate stopped at its preregistered 50-game comparison.
    The matched, checksum-valid swap emitted `not_supported`: candidate-minus-
    parent normalized board share was `-0.1613` (95% CI `-0.2726..-0.0500`),
    with 50 complete pairs and combined runtime 635.866 seconds against a
    900-second budget. The 95% interval is entirely below zero and does not
    clear the frozen `+0.05` increase margin. The candidate is stopped on
    evidence, not retried, and its holdout must not run. The H1 lane has no
    remaining distinct proposal under its current bounded plan; next: screen
    the H2 surge-tempo or E1 large-board lane after static diversity review.

83. The H2 surge-window candidate is through calibration. Static screening of
    the `TST_Arch06_SurgeGrowth` plan produced seven valid candidates; the
    selected every-three-round timing variant preserves the parent's observed
    mutation build but differs from both retained Hard representatives and
    exposes the intended earlier, more frequent surge windows. In five matched
    smoke games, exported surge events show activations at rounds 23 and 27 in
    the candidate where the five-round parent defers comparable attempts. The
    checksum-valid 20-game calibration against the parent, with
    `TST_BalancedControl_MaxEconomy` fixed as opponent, estimated
    candidate-minus-parent normalized board share at `-0.0160` (95% CI
    `-0.0564..+0.0244`). It clears the `-0.05` regression stop and advances to
    the 50-game comparison; no promotion or band claim follows from calibration.

84. The H2 every-three-round surge-window candidate stopped at its
    preregistered 50-game comparison. The checksum-valid paired verdict was
    `not_supported`: candidate-minus-parent normalized board share was `-0.0180`
    (95% CI `-0.0443..+0.0083`) across 50 pairs, with combined runtime 727.656
    seconds within the 900-second budget. It does not meet the frozen `+0.05`
    increase margin, so no holdout may run. The H2 timing branch is stopped on
    evidence; next: static-review and screen the E1 large-board-scaler lane.

85. The first E1 large-board regeneration-order candidate stopped at
    calibration. The 180x140, seed-`2026091104`, rotating-slot paired screen
    used `TST_CampaignMirror_AI13_AnabolicFirst` as the fixed retained-Elite
    opponent, with nutrient patches, Mycovariants, and starting Adaptations
    disabled. Smoke had zero parity mismatches; the checksum-valid 20-game
    calibration estimated candidate-minus-parent normalized board share at
    `-0.3404` (95% CI `-0.5505..-0.1303`). The entire interval is below the
    frozen `-0.05` regression boundary, so it is stopped on evidence and may
    not run comparison or holdout. Next: decide whether another already-
    generated E1 candidate has a sufficiently distinct large-board hypothesis
    to preregister, or widen the bounded search plan.

86. E1's remaining generated field stopped at static review, without consuming
    another game batch. Three economy/max-tier variants reproduce the parent's
    observed build; the most distant goal-order variant collapses Mycelial Bloom
    from 10 to 1; and the remaining economy/priority changes do not state a
    credible large-board-scaling mechanism. None meets the P8 requirement for a
    distinct, player-readable large-board hypothesis, so none is preregistered.
    The current single-gene E1 plan is exhausted. Next: add a bounded,
    testable goal-level or goal-inclusion generation operator tied to an
    explicit large-board mechanism, then repeat static diversity screening.

87. E1 now has one expanded, mechanism-specific candidate: Bloom-20 insertion
    `9c5157e4`, which raises observed Bloom from 10 to 21 and Growth from 16 to
    26. It passed static diversity review and its matched five-game smoke pair
    on the frozen 180x140 context: both artifacts are complete and checksum-
    valid. Its 20-game paired calibration is preregistered with a +0.05
    normalized-board-share increase margin; no band or promotion claim follows
    from smoke.

88. Bloom-20's first calibration pair was excluded because the manually launched
    arms omitted their pairing-group ID, leaving blank pair IDs. The corrected
    checksum-valid 20-game pair estimated candidate-minus-parent normalized
    board share at `+0.3771` (95% CI `+0.0979..+0.6564`). That clears the frozen
    calibration stop rule (upper bound is not below `-0.05`), so a 50-game
    paired comparison has been preregistered before execution. This remains
    neither a promotion nor a measured Elite band.

89. Bloom-20's checksum-valid 50-game comparison emitted the preregistered
    `supported` verdict: candidate-minus-parent normalized board share was
    `+0.3513` (95% CI `+0.1634..+0.5391`) across 50 pairs, with 647.956 seconds
    combined runtime against a 900-second budget. The distinct-seed 200x160
    100-game-per-arm holdout is now preregistered; passing it is required before
    contextual classification and still does not itself place the candidate in a
    player-facing pool.

90. The first 200x160 holdout control stopped cleanly but incomplete at the
    frozen 900-second cap (97/100 games). Its checksum is valid, but it is an
    integrity-only artifact: treatment and outcome analysis are forbidden. A
    fresh replacement holdout is preregistered with unused seed `2026091501`
    and a 2100-second combined-stage budget, derived only from the observed
    97-games-in-900-seconds execution pace; its pairing group is
    `p8-e1-bloom20-holdout2`. No partial result will be reused.

91. The replacement holdout completed checksum-valid control and treatment
    artifacts and emitted `supported`: candidate-minus-parent normalized board
    share was `+0.5494` (95% CI `+0.4484..+0.6503`) across 100 pairs. Combined
    runtime was 1757.365 seconds within the preregistered 2100-second budget.
    Bloom-20 now advances to contextual classification; it has not been
    promoted to a player-facing pool or assigned a difficulty band.

92. Bloom-20 completed candidate-only contextual classification against the
    frozen P7 Proven panel. One fixed-lineup manual artifact was excluded; all
    seven corrected contexts used per-game panel draws and checksum-valid
    manifests. The five calibration contexts conservatively clear the frozen
    Elite threshold, and both untouched holdouts do too. Bloom-20 is therefore
    measured **Elite** under `fungus-toast.ai-bands.v1`; this is not yet a
    player-facing roster, campaign, or promotion decision.

93. P8.5 review preparation is complete. The artifact-backed
    `AI_P8_BLOOM20_REVIEW_DOSSIER_V1.md` consolidates Bloom-20's readable
    large-board-scaler identity, smoke/calibration/comparison/holdout results,
    excluded integrity artifact, and Elite contextual classification. No
    mechanical evidence gate remains, but promotion remains a human product
    decision: approve or decline E1 promotion, choose a player-facing durable
    identity under the still-unapproved naming standard, and decide whether to
    limit initial entry to Proven solo play or separately consider campaign
    placement. The repository has no player-facing change until those decisions
    are made.

94. Jake approved Bloom-20 for E1 promotion as **Verdant Reclaimer**. The
    promoted Proven-solo definition preserves candidate `9c5157e4` exactly,
    uses durable strategy ID `ai.growth.verdant-reclaimer.v1`, and carries its
    measured Elite classification. Campaign placement was initially deferred
    as a separate pacing evaluation. Core passed 705/705 tests,
    Simulation passed 280/280, both projects build with zero warnings/errors,
    and the five-game rotating-slot promotion smoke completed with zero parity
    mismatches while exercising Verdant Reclaimer.

95. P8 H1 reopened with one bounded durability mechanism after its original
    order/resource-policy plan exhausted. The checked-in v2 plan inserts
    Homeostatic Harmony 20 after the MaxEconomy parent's Creeping Mold and
    Anabolic Inversion goals. Static characterization accepted candidate
    `757f2707`: observed Harmony rises from 5 to 10, no declared reference is an
    exact build match, and parent distance is `0.136`. Its staged screen is now
    preregistered before execution; no performance or Hard-band claim follows
    from generation or characterization.

96. H1 durability candidate `757f2707` cleared smoke integrity. Both five-game
    arms completed with checksum-valid manifests and zero parity mismatches;
    causal-input comparison passed with only the declared candidate definition
    change. Its preregistered 20-game calibration is now authorized in the same
    frozen screen. Comparison and holdout remain forbidden until earned.

97. H1 durability candidate `757f2707` stopped decisively at calibration. Both
    20-game arms completed checksum-valid with zero parity mismatches and only
    the declared treatment difference. Candidate-minus-parent normalized board
    share was `-0.4666` (95% CI `-0.5980..-0.3352`), wholly below the frozen
    `-0.05` regression boundary. Comparison and holdout are forbidden. This
    rejects the specific Harmony-20 insertion, not Homeostatic Harmony's balance.

98. H2's earlier cadence result cannot settle the current surge policy. It
    measured parent definition `93964c...`; board-aware surge opportunity gating
    later changed the directly relevant activation/banking behavior and the
    current parent is `970e39...`. A checked-in v2 plan now regenerates only the
    three-round cadence candidate under current behavior, with unused seeds and
    the full staged gate preregistered. No old outcome will be reused.

99. Current-version H2 candidate `dcb18b64` cleared smoke integrity and the
    required behavior check. Both five-game arms were checksum-valid with zero
    parity mismatches and only the declared treatment difference. The
    three-round candidate fired 70 surges versus the parent's 59 and began by
    round 8 in all five games, preserving a visible timing/volume distinction
    under board-aware gating. Its 20-game calibration is now authorized.

100. Current-version H2 candidate `dcb18b64` cleared its 20-game calibration.
     Both arms were checksum-valid with zero parity mismatches and only the
     declared treatment difference. Candidate-minus-parent normalized board
     share was `-0.0132` (95% CI `-0.0731..+0.0468`), so the interval is not
     wholly below the frozen `-0.05` regression stop. Its 50-game paired
     comparison is now preregistered in the unchanged 160x160 screen with
     hypothesis direction Increase and margin `+0.05`; holdout remains
     forbidden unless that comparison emits `supported`.

101. Current-version H2 candidate `dcb18b64` stopped at its preregistered
     50-game comparison. Both arms were checksum-valid with zero parity
     mismatches and only the declared treatment difference. Candidate-minus-
     parent normalized board share was `-0.0075` (95% CI
     `-0.0374..+0.0224`), and the verdict was `not_supported` against the frozen
     `+0.05` increase margin. Combined runtime was 679.489 seconds inside the
     900-second budget. Holdout is forbidden; the bounded three-round cadence
     treatment is exhausted under current board-aware surge gating.

102. The board-aware surge follow-up is implemented. `TST_EcologyAutolyticDetrital`
     and `TST_EcologyAutolyticReclaimer` now declare Autolytic Surge as an
     explicit surge priority, allowing their corpse-payoff identity to continue
     seeking rewarded activations after the staged level-three goals. The
     no-necro and delayed-necro diagnosis variants retain the same preference;
     the no-Autolytic control remains excluded and unprioritized. Opportunity
     thresholds still gate every activation. Core passed 705/705 tests,
     Simulation passed 282/282, and both projects build with zero warnings or
     errors. A five-game 160x160 implementation smoke completed with zero
     parity mismatches: both strategies activated Autolytic in all five games,
     and Detrital took rewarded post-goal activations above level three in three
     games (reaching level five twice), proving the explicit priority path is
     live without making a balance claim.

103. Verdant Reclaimer is now placed in the Campaign15 finale under the
     campaign alias `CMP_Growth_VerdantReclaimer_Elite`, replacing Rebirth
     Furnace. The alias preserves the promoted Bloom-20 mutation plan and adds
     a curated growth/reclamation Mycovariant order. Its conservative static
     difficulty index is the lowest P8 calibration-context 95% lower bound
     (`1.361`), under which the authored ladder still rises from Campaign14
     `1.601` to Campaign15 `1.769`. The first confirmation artifact stopped at
     69/100 games under the old 600-second runtime cap and is excluded. A fresh
     seed-`20261001` 100-game holdout completed in 847 seconds with zero
     invariant mismatches and a valid manifest checksum. The safe proxy won
     9%; Verdant won 35%, averaged 16.5% of living territory, and measured
     normalized share `1.327` (95% CI `1.242..1.412`). Campaign11-15 have no
     settled proxy bands, but the finale remains difficult and Verdant is a
     strong, non-exclusive threat, so the placement is accepted. The campaign
     harness now budgets 1,800 seconds for its 100-game confirmation standard.
     Jake manually validated the Unity-facing placement on 2026-09-30 in
     Campaign15 / player-facing Stage 16 (`Final Crust`): Verdant Reclaimer
     appeared in the intended lineup and the encounter started normally.

### Proposed — AI strategy naming and metadata standard

No convention currently governs AI strategy names, and the roster shows it:
`Grow>Kill>Reclaim(Econ/Reclaim)`, `Best_MaxEcon_Surge10_HyphalSurge`,
`TST_CampaignMirror_AI13_BalancedControl_MaxEconomy`, and `AI13` coexist. Names
mix prefix conventions (`TST_`, `CMP_`, none), embed implementation details
(`Surge10`), embed superlatives that measurement has since contradicted
(`Best_`), and use characters (`>`, `(`, `/`) that complicate CSV, path, and
report handling. `Best_MaxEcon_Surge10_HyphalSurge` measuring `0.153` is the
clearest case: the name asserts a claim the evidence refutes.

Scope for the proposal, to be agreed before any rename:

1. **A naming grammar.** The canonical plan already sketches
   `ai.<primary-archetype>.<identity>.v<major>` for machine IDs plus a short
   display name; settle both, and forbid superlatives, implementation details,
   and difficulty claims in either, since all three go stale.
2. **Migration.** Names appear in campaign preset assets, board presets, saved
   games, frozen baseline documents, and simulation artifacts. Stable strategy
   IDs already exist, so the rename should move display names while identity
   stays put; enumerate every reference site first and confirm save
   compatibility.
3. **Metadata fields to add.** Measured band, classifier version, and evidence
   date, so a label carries its provenance rather than an assertion. Consider a
   `MeasuredContext` note for contextual specialists.
4. **Metadata fields to reconsider.** `PowerTier` and `DifficultyBand` overlap
   now that bands are measured; decide whether the authored tier survives as
   intent, is derived from evidence, or goes. `StrategyTheme` versus
   `StrategyArchetype` similarly duplicate.
5. **A staleness rule.** Authored labels drifted from reality until Phase 7
   measured them. Decide what happens when a measurement contradicts a label:
   auto-derive, flag, or fail a test.

This is deliberately a proposal rather than a task list; the rename itself
should not start until the grammar and the migration surface are agreed.

**Agreed 2026-09-30 (Jake).** Strategy names stay internal keys; only the
worst offenders are renamed, with aliases, and Testing entries are left alone.
Stable IDs are pinned rather than re-derived, and `ai.*` IDs are assigned only
on promotion. The authored band survives as *intent*, beside a separately
recorded *measured* band, so a gap between them flags an AI that is not doing
what it was designed to. A measurement contradicting intent is flagged through
regression alerts and fails a test only for strategies in campaign presets.

Step 1 progress:

- **Identity and renames done 2026-09-30.** The twelve non-Testing Proven names
  with `>`, `(`, `/`, spaces, or `Best_` now use their display names in
  PascalCase (for example `Best_MaxEcon_Surge10_HyphalSurge` → `HyphalPulse`).
  `StrategyIdentity.Renames` keeps each legacy name as the source of the stable
  ID and fingerprint and as a per-set lookup alias, so old solo saves
  (`RoundStartRuntimeSnapshot.MutationStrategyName`), manifests, and CLI
  arguments still resolve. A full metadata dump of all 218 registered
  strategies was identical before and after for every Proven, Campaign, and
  Testing entry, including IDs and fingerprints. Three themes previously
  inferred from the old names were pinned so `StratifiedCycle` lineups do not
  move. The only difference: two Mycovariants-set permutations that still
  carry the `Grow>Kill>Reclaim(Econ…)` names no longer borrow the Proven
  entries' display names and Medium campaign difficulty by name collision.
  The 218 stable IDs are pinned in `FungusToast.Core.Tests/AI/StrategyStableIds.txt`.
  Tests also enforce machine-safe player-facing names and alias resolution.
  Frozen evidence docs and example manifests keep the old names, which still
  resolve.
- **`StrategyTheme` merged into `StrategyArchetype` 2026-09-30.** The enums were
  identical, so ordering and the exported `strategy_theme` column are unchanged.
- **Intended versus measured bands done 2026-09-30.** `PowerTier` is retired:
  its values had been overwritten from P7 measurements on 2026-09-07, so they
  were neither intent nor provenance-carrying evidence. `DifficultyBands` is now
  `IntendedBands` (authored intent, with no default; the old silent `Normal`
  default for Campaign entries fabricated intent nobody wrote).
  `StrategyMeasuredBands` records 73 measurements keyed by stable ID (P7
  reference panel 19, P7 campaign panel 53, and P8 for Verdant Reclaimer), each
  with matrix, classifier version, date, and source document, exposed as
  `StrategyDefinition.MeasuredBand`. The band report compares measured against
  intended. A new test fails when a campaign-preset strategy measures outside
  its intended band; 26 existing gaps are acknowledged there, measured before
  the 2026-09-07 reroster placed those strategies by strength without updating
  their intent. Re-authoring that intent belongs with the strategy-profile work
  below. Simulation compatibility: the manifest's `powerTiers` field stays in the
  schema but must be empty, `difficultyBands` keeps its JSON name, and run
  metadata no longer writes `strategyPowerTier` but still reads it. Condition
  fingerprints and serialized manifests were verified byte-identical against
  HEAD. The board-preset test also now covers pooled (`aiStrategyPool`) seats.
  Measurement records do not yet carry the definition fingerprint they were
  measured against, so a record cannot detect that a retune staled it. Add that
  when the band report emits records directly.
- Then (agreed direction): authored strategy intent descriptions, content
  tags, the content-to-profile coverage report, and skill integration. See the
  coverage review proposal below.

### Proposed — Follow-ups from the 2026-09-08 mycovariant and ladder work

None of these were done in that session; they are the loose ends it exposed.

1. **Measured campaign-ladder check resolved 2026-09-18.**
   `analyze_campaign_ladder.py` now discovers one common-seed set of 100-game
   campaign artifacts, validates complete Parquet/manifest evidence, reads the
   safe proxy's tie-aware win credit when available, and reports target-band
   status plus adjacent-level changes. A proxy win-rate increase is marked
   `INVERSION`, but the command remains report-only and exits successfully;
   missing, duplicate, incomplete, malformed, or non-holdout modern evidence
   fails loudly, as do resolved artifacts from mixed code commits. The current
   legacy seed-20260517 suite proves the surface: it
   reports inversions at levels 5→6 (+5 points) and 9→10 (+14 points), labels
   its reduced-provenance manifests, and identifies missing 100-game artifacts
   for levels 3 and 11–15. These findings nominate review only and make no
   balance change. All 7 focused analytics tests pass, and Core/Simulation build
   with zero warnings/errors. Full analytics discovery still contains the
   pre-existing unrelated failure in
   `test_execution_health_aggregates_decisions_and_fallback_rate`.

2. **A category preference is a very weak draft identity.** 78 of the 80
   `GetPreferredMycovariantIds` call sites name only one or two categories, and
   the categories are large — Fungicide holds ten mycovariants, Growth and
   Economy eight each, Resistance seven, out of roughly three dozen total. After
   the ordering fix a two-category preference marks fifteen or more mycovariants
   as equally wanted and resolves purely by `AIScore`, so most strategies express
   almost no draft intent. Decide whether campaign strategies should declare
   narrower, authored preferences instead of whole categories.

3. **`AIScore` tier-family audit resolved 2026-09-18.** Category sets are
   resolved entirely by score, so the tiered families were checked against
   their declared score progressions. The audit found one mapping defect:
   Ballistospore Discharge II used the tier-III score constant, tying tiers II
   and III at 6 instead of the declared 3/4/6 progression. Tier II now uses its
   intended score of 4, protected by a regression test covering all three
   definitions. The unused `HyphalResistanceTransferBaseAIScoreLate` constant,
   left behind when that score was deliberately made round-independent, was
   also removed. No other objective tier-ordering defect was found; further
   score changes would be balance tuning and require measured evidence. Core
   passes 708/708 tests, Simulation passes 282/282, and both projects build
   with zero warnings/errors.

4. **Dead code found while tracing the draft path.**
   Resolved 2026-09-18: history confirms
   `MycelialBastionSynergyBonusAIScore` was introduced beside the implemented
   one-way Reclamation Rhizomorphs bonus but was never consumed by a Bastion
   score. The inert constant is removed without changing draft behavior.
   Resolved 2026-09-17: the unused public
   `ParameterizedSpendingStrategy.GetPreferredMycovariant(Player)` helper was
   removed; live draft selection continues through
   `SelectMycovariantFromChoices`.

5. **`Player.AIType` dead state resolved 2026-09-18.** The live property and
   constructor parameter are removed; `MutationStrategy` remains the sole AI
   behavior selector. Save compatibility is preserved by retaining the legacy
   `AITypeEnum` and `PlayerRuntimeSnapshot.AIType` field with stable numeric
   values. Restore ignores that historically inert value, while new snapshots
   normalize it to `Random`, so old checkpoints remain readable without
   advertising a runtime setting that does not exist. The compatibility test
   restores an `Aggressive` legacy value and verifies a safe normalized
   re-export. Core passed 706/706 tests, Simulation passed 282/282, both builds
   have zero warnings/errors, and the checked-in Unity Core DLL/PDB are
   refreshed. Unity Editor compile validation passed on 2026-09-18.

6. **Player inspector diagnostics completed 2026-09-18.** The docked
   `PlayerInspectorPanel` and active-surge tiles now exist. On 2026-09-18 its
   Development Testing block gained live mutation points, income, banking
   intent, and executable target-goal progress; the first incomplete goal is
   visibly marked as current intent. It also gained a mutation ledger ordered
   by first-acquired round, plus live orthogonal-growth and random-decay rates.
   The random-decay value comes from the same new Core helper used by the decay
   engine, avoiding a Unity-side rules copy. The panel already refreshes these
   values on its bounded content interval. Core tests pass 707/707, Simulation
   tests pass 282/282, and both projects build with zero warnings/errors. This
   follow-up passed Unity Editor compile and visual validation.

7. **Balance-confirmation sample size resolved 2026-09-18.** Campaign balance
   confirmations use 100 games per level, matching the experiment contract's
   holdout stage and per-condition cap. `run_campaign_balance.py` now defaults
   to 100. Smaller samples require an explicit `--games` override and remain
   exploratory; they cannot support a final campaign tuning claim. An end-to-end
   Campaign 0 harness run completed all 100 games with zero parity mismatches;
   its resolved manifest records `holdout`, 100 requested games, and `complete`,
   and the manifest checksum verifies.

8. **Analytics virtual environment resolved 2026-09-17.** The documented
   `FungusToast.Analytics/.venv` now exists on the current machine and imports
   both pandas (`3.0.1`) and pyarrow (`23.0.1`) through its own Python binary.
   The README's commands are therefore accurate when run from the Analytics
   directory; no repository-path rewrite is needed.

### Proposed — Interactive HTML simulation results page

Reading a simulation run currently means opening several CSVs from
`FungusToast.Analytics/analyze_balance.py` side by side, or scrolling console
output. Neither supports the question actually being asked most of the time,
which is "why did this player win" — that requires pivoting between the player
summary, growth sources, mycovariant picks, and mutation timing, and each pivot
is a manual join.

Proposal: have `analyze_balance.py` emit a self-contained `results.html`
alongside the existing CSVs, explorable by clicking rather than by re-running
the analyzer with different flags.

Scope to agree before building:

1. **What the landing view answers.** Likely the per-player summary already in
   `post_simulation_player_summary.csv`, with win %, board share, and rank, plus
   the run's identity (experiment ID, seed, board, lineup) visible without a
   click.
2. **What drilling down opens.** Per-player growth sources, drafted
   mycovariants, and mutation purchase timing are the obvious three. Decide
   whether a game-by-game view is in scope or whether aggregate is enough.
3. **Multi-run comparison.** The recurring real task is before/after on one
   code change across a level sweep. Decide whether one page holds several runs
   or whether comparison stays a separate paired-analysis page.
4. **Self-containment.** The page should open from disk with no server and no
   network, which means inlining CSS/JS and embedding the data. Confirm that
   holds at the largest run sizes currently produced.
5. **Relationship to existing outputs.** The CSVs and `balance_recommendations.md`
   stay authoritative; the page is a reading surface over them, not a second
   source of truth, and should not re-derive numbers.

Prompted by the 2026-09-07 mycovariant-draft validation, where answering one
before/after question meant hand-assembling a table from eighteen separate
`post_simulation_player_summary.csv` files.

### Completion Criteria

- Strategy authoring and behavior are materially simpler or more capable than
  the current baseline, with the architectural choice supported by evidence.
- Controlled experiments can isolate every agreed gameplay and environment
  variable and reproduce their manifests and results.
- The autonomous workflow can propose, test, reject, and promote candidates
  without routine human steering while retaining explicit safety and evidence
  gates.
- Every player-facing AI has measured contextual performance metadata, and the
  final roster covers the initiative-defined difficulty/archetype matrix.
- Campaign and single-player validation artifacts support the final pool and
  difficulty assignments.

## Proposed — Thematic AI Strategy Profiles

### Why this is needed

The roster currently records implementation parameters, measured bands, and
some broad themes, but it does not consistently state what a player should
recognize about an opponent or what a future author is trying to preserve. That
gap makes candidate search drift toward small parameter variations rather than
new colony identities. The canonical profile requirements now live in
`FungusToast.Core/docs/AI_STRATEGY_AUTHORING.md` under *Player-Facing Strategy
Profile Contract*.

Profiles must describe passive board-development plans accurately. Do not use
generic RTS language such as "attack", "blitz", or "scheduled pulses" for an
ordinary mutation purchase. Reserve active-ability descriptions for observable
targeted effects and Mycelial Surges such as Chemotactic Beacon.

### Minimal profile for every active solo AI

1. Name.
2. Fantasy: one sentence about the colony's biological/ecological character.
3. Mutation plan: ordered backbone in gameplay terms.
4. Curated, ordered Mycovariant preferences; categories alone are not a
   sufficient player-facing draft identity.

Active abilities, Adaptations, player-visible tells, counterplay, context, and
evidence remain valuable implementation/evaluation notes, but are not required
to create or backfill a profile.

### Initial authored strategy briefs

These are design briefs, not approved balance changes or complete code
specifications. Each needs a precise mutation-level build, named ordered
Mycovariant list, static diversity screen, and the normal staged evidence
ladder before it can join a player-facing pool.

| Working identity | Fantasy | Mutation plan | Curated Mycovariant direction |
|---|---|---|---|
| **Steady Growth, Iron Shell** | A colony that makes moderately growing territory difficult to dislodge. | Moderate Growth, then resistance capabilities including Chitin Fortification. | An explicit ordered Resistance list, followed by complementary Growth/Reclamation picks. |
| **Murderous Necrosporulation** | A colony that spreads death through Necrosporulation while keeping its own growth alive. | Rush Necrosporulation, then toxins plus supporting Substrate Ecology. | An exact toxin-first list followed by ecology picks that sustain the plan. |
| **Substrate Spore Drop** | A colony that turns its own territory into a launch site for nearby toxin placement. | Substrate Ecology toxin-drop path plus Sporicidal Bloom. | Jetting Mycelium first, then exact compatible toxin-placement picks. |
| **Death and Reclamation** | A colony that turns contested loss into renewed growth. | Filament Overdrive, tendrils/Mycotropic Induction, Necrophytic Bloom, then Regenerative Hyphae. | An exact Reclamation/Growth list that supports the loop. |
| **Economy at All Costs** | A colony that exhausts its mutation economy before allowing itself a broader development plan. | Max Tier 1-2 Genetic Drift, bridge only as required into Ontogenic Regression, max Ontogenic Regression, then finish the remaining economy ladder. | Economy category set; future curated ordering remains a separate review. |

### Proposed content-to-profile coverage review

New mutations and Mycovariants should automatically be checked against the
roster's declared Mutation Plans and Mycovariant Plans. This is a review aid,
not an automatic live-build rewrite: it finds where new content plausibly
belongs, requires an author to record a disposition, and routes approved
changes through the normal Testing/evidence path.

1. Define compact, explicit compatibility metadata for mutations and
   Mycovariants (capabilities, interactions, and exclusions), alongside a
   profile-derived representation of each strategy's stated plans. The
   executable `ParameterizedAIStrategy` remains the source of truth for exact
   mutation goals and ordered Mycovariant preferences.
   **Done 2026-10-04.** Jake approved the vocabulary in
   `FungusToast.Core/docs/second-level/AI_CONTENT_TAGS.md`: 20 capabilities,
   16 board conditions, and Amplifies / Needs / Uses / Creates / Removes
   relations. *Uses* was split from *Needs* so salvage effects, such as
   Regenerative Hyphae on dead cells, never suggest producing more of the
   condition. Every mutation and non-Bait Mycovariant now carries a
   `ContentProfile` on its definition (`FungusToast.Core/ContentProfiles/`).
   Bait cards stay untagged. `ContentProfileTests` enforces the rules.
   `ContentCatalogTests` generates and guards `MUTATION_CATALOG.md`,
   `MYCOVARIANT_CATALOG.md`, and `CONTENT_TAG_INDEX.md`, which include
   player-facing strategy usage. Helpers, skills, the docs map, and the
   repo-wide hard rules require tagging. Measured per-content performance is
   deliberately left out of the catalogs until a measurement source exists;
   the preferred source is a dedicated normal-rules run that rotates through the
   whole non-Testing roster. Next: the decision-record format (step 3), then
   the coverage report (step 2). **Steps 2 and 3 done 2026-10-05** (Jake
   approved all five recommendations). The review runs as
   `CoverageDecisionTests` in `FungusToast.Core.Tests/ContentProfiles/Coverage/`.
   A match scoring 2 or more points, against a non-Retired Proven or Campaign
   strategy that does not already use the content, needs a recorded decision.
   Strategies with identical plans share one decision. The tests fail on
   missing, stale (reasons changed), orphaned, or malformed records, and print
   ready-to-paste records. The 335 candidates present on 2026-10-05 were
   imported once as `Baseline` (`CoverageBaseline.cs`; the writer refuses to
   rerun). Agents may record any disposition, marked `Agent`; nothing edits a
   player-facing strategy. Rules: `FungusToast.Core/docs/second-level/AI_COVERAGE_DECISIONS.md`;
   readable view: generated `CONTENT_COVERAGE_REPORT.md`. Remaining: step 5
   fixtures for the five briefs, and working down the Baseline backlog.
2. Build a deterministic coverage-report command/test that runs whenever a
   mutation or Mycovariant is added or materially changed. It identifies
   plausible strategy matches, explains each match, and flags missing or stale
   profiles instead of guessing silently.
3. Require an explicit disposition for every reported candidate: **Add for
   evaluation**, **Consider later**, or **Not applicable**, with a short
   rationale. The command should fail its authoring/CI check while a candidate
   lacks a disposition.
4. For an approved match, create a narrowly scoped Testing candidate or
   strategy patch with the exact mutation goal/order or Mycovariant preference
   change. Run its behavior tests, diversity screen, and staged simulation
   evidence before any promotion decision.
5. Add fixtures covering these four briefs plus deliberately related and
   unrelated new content, proving that the review finds intended candidates,
   avoids broad category-only matches, and never modifies roster configuration
   by itself.

### Proposed execution order

1. Establish the profile-derived metadata and coverage-report/disposition
   format before introducing the first themed builds, so future content has a
   consistent review path.
2. Convert each brief into a mutation-level backbone and a fully ordered
   Mycovariant preference list, auditing every proposed pick for actual
   compatibility, availability, and category score.
3. Implement each as a Testing-only strategy, with profile-specific behavior
   tests and a deterministic characterization report.
4. Run static diversity, smoke, calibration, comparison, holdout, then P7-style
   contextual classification. Promotion, band, campaign placement, and any
   balance adjustment remain separate evidence-backed decisions.
5. Backfill concise profiles for the existing Proven roster, beginning with the
   retained fifteen reference panel; retain an explicit `EvidenceGap` state
   wherever current behavior or counterplay is not yet measured.
   **Name/Fantasy complete 2026-09-12:** every non-Testing Proven and Campaign
   entry now resolves to explicit player-facing presentation metadata, protected
   by a catalog regression test. **Mutation/Mycovariant plans complete
   2026-09-12:** catalog entries derive both fields from executable strategy
   configuration, avoiding a duplicate build list. Testing controls
   intentionally retain technical identities while they are evaluated.

## Active Initiative — Surge Visibility

Active Mycelial Surges are invisible outside the mutation tree: the human
player has no in-board countdown, and there is no way to see what an opponent
has running. `Player.ActiveSurges` already carries mutation id, level, and
rounds remaining, so this is presentation work only. Each step is an
independently shippable commit.

1. **Shared surge presentation.** Procedural per-surge icons in a
   `SurgeArtRepository` (same pattern as `AdaptationArtRepository`, tinted with
   the Mycelial Surges category colour) and a `SurgeTooltipProvider` that shows
   name, level, rounds remaining, and the plain first paragraph of the
   mutation description. Done 2026-09-11; the rounds badge is a shared
   `CompactIconTileFactory.SetCornerBadge` so the sidebar can reuse it.
2. **Player inspector.** "Active Surges (N)" icon section above Adaptations in
   `PlayerInspectorPanel`, each tile carrying a rounds-remaining badge; hover
   for the tooltip. The tile-rebuild signature must include rounds remaining so
   a pinned panel keeps counting down. Done 2026-09-11; Unity Editor visual
   validation of the six procedural glyphs passed on 2026-09-18.
3. **Left panel surge section.** "Active Mycelial Surges" for the human
   player in `UI_MoldProfileRoot`, directly under the Random Decay row and
   hidden when nothing is active. Done 2026-09-13 as an icon-tile grid (same
   as Adaptations/Mycovariants, per Jake) rather than rows: each tile carries
   the rounds-remaining badge and the shared surge tooltip. Refreshes on
   `Player.MutationsChanged` (activation) and via a new
   `RefreshActiveSurges()` at round start, since the tick-down at round end
   raises no mutation event. The inspector section was renamed to match. Unity
   Editor visual validation passed on 2026-09-18.
4. **Mutation tree glyphs.** Show the surge icon on surge cards (body, above
   the name — the corners are taken by the tier glyph and the active-surge
   hourglass) and beside the title in `MutationInspectorPanel`. Done
   2026-09-11, pulled ahead of step 3: the glyph took the top-left status
   slot instead of the body (idle surge shows the glyph there; an active surge
   swaps the hourglass for the glyph plus a rounds badge, so the card matches
   the inspector tile). `SurgePresentation` now reads
   `Mutation.DescriptionSections.Summary` rather than re-parsing. Unity Editor
   visual validation passed on 2026-09-18.

## Working Rules

- Keep new work as a small, independently validated and committed slice.
- Refresh the checked-in Unity Core DLL/PDB when Core behavior or API changes.
- Record only current work, decisions, validation results, and genuinely pending
  follow-ups here; retain detailed historical evidence in commits, test output,
  and simulation artifacts.


## 2026-10-08 — Development testing campaign-option dropdown

- Code-built second dropdown beneath Campaign Stage for multi-variant stages, displaying authored titles/order and defaulting to first on stage change. Hidden on ordinary stages; no stale override leakage.
- Selection travels through testing configuration, GameManager startup, and endgame-card reload; normal seeded selection and saved-resume precedence unchanged. No scene/prefab/Core changes.
- Validation: campaign variant source-contract script (including picker/reset/routing assertions); Core build. Unity C# compilation, dropdown layout and actual launch/reset/resume remain Jake's manual Editor gate (see CAMPAIGN_HELPER).


## 2026-10-08 — Organic quarantine revision

- Jake requested replacing ruler-straight rot and maze-like passage with a rotted-bread patch and direct, slightly jagged route. Fresh layout now uses deterministic rounded/scalloped contours, 759/5011 pocket tiles (15.15%), 1285 rot, 54 passage. Route34 steps rather than74/64; authored starts/perks and optional remote access retained.
- Old saved masks remain unchanged; no variant renumbering or gameplay RNG changes. Earlier three-game population evidence describes the previous maze and is NOT evidence for the new layout.
- Manual Unity gate: fresh index11/Quarantined Crust compile/visual readability, organic edges/path, actual save/resume, and gameplay timing. CPU topology preview is not Unity rendering or difficulty calibration.

- Validation completed: Core767 and Simulation290 tests pass; Simulation build0warnings/errors; variant/coaching source contracts pass. Quarantine layout tests prove 34-step orthogonal/diagonal access, endpoint/interior cuts, narrow width, region connectivity, legal remote access and all128 mixed Centripetal loadouts.
- Current population smoke artifact: Simulation/bin/Debug/net8.0/SimulationParquet/quarantine_organic_g3_seed20261008; output hashes verified and strict replay outcome cc7e714385cc77223dc2645364bea5d11c4a7038b9858bd36587d6826ce6f73d. Games finish28/28/29 turns; pocket entry17/15/19, half occupation25/25/26; last recorded occupancy648/700/691 of759, living298/384/365. Earlier entry can be remote placement, not proof of corridor traversal. Safe proxy0/3 (0%); stage12 target band is unset, NOT calibrated.
- Nutrient-enabled one-game startup smoke quarantine_organic_nutrients_g1_seed20261009 also completes with all output hashes verified; last pocket occupancy 646/759, living 322.


## 2026-10-08 — Chemotactic Beacon cannot cross rot

- Jake reported Beacon could skip an entire rot patch. Shared Beacon-only candidate traversal now terminates at the first rot tile on the line or clockwise spiral; origin scanning also stops there so an existing remote friendly colony cannot restart the surge beyond the barrier. Generic Hyphal Vectoring rules are unchanged.
- Projection/AI/Unity preview and execution share the same traversal. Technical copy adds: "Growth stops at rot and cannot cross it." No target cost, scaling, RNG, marker duration or save schema changes.
- Regressions cover thick barriers, repeated growth passes, a friendly colony beyond rot, diagonal approach and spiral interruption/preview parity. Manual Unity check: target across rot and confirm preview/growth stop before it; target through the open passage still works; check technical text.
- Portable validation: focused Beacon34, full Core771 and Simulation290 tests pass; Simulation/Core build0warnings/errors. Shared preview/AI projection uses corrected traversal; actual Unity compile/preview/growth and displayed technical copy remain manual gates.
- One-game quarantine integration smoke beacon_rot_barrier_g1_seed20261008 completes with all output hashes verified. This is regression evidence only, not difficulty calibration.


## 2026-10-08 — Beacon rot-targeting warning

- Jake requested a warning or X markers so an unreachable target is not misleading. Chosen scoped implementation: contextual warning in the existing selection banner, with separate blocked-marker and spiral-only wording; semantic warning token and existing Cancel button retained. No new assets/prefabs, cost rules or placement restrictions.
- Shared read-only Core projection exposes the first stopping rot tile and whether it blocks the marker; preview metadata comes from the same traversal as execution, not a second Unity line algorithm. Existing line/spiral stop behavior preserved.
- Manual Unity gate: blocked target vs clear corridor, reachable marker/blocked spiral, move off board/UI, Cancel/Esc, confirm, menu/restart cleanup, banner readability and no compile errors/new warnings. Portable source contracts are not Unity verification.
- Warning replaces (rather than appends to) the ordinary instruction so it fits the existing compact banner; moving to a clear target or clearing hover restores normal instructions. Placement remains allowed for useful growth before the barrier.
- Validated: focused Beacon35, full Core772 + Simulation290 pass; build0errors/warnings; warning lifecycle source-contract script passes. One-game artifact beacon_rot_warning_g1_seed20261008 has identical outcome to pre-warning beacon_rot_barrier_g1_seed20261008 with all hashes verified. DLL/plugin refreshed and equal. Unity banner interaction/compile remains manual.


## 2026-12-10 — Remaining 2026-12-09 UX audit findings

- Branch `fix/ux-audit-remaining` fixes A04, B01–B07 (B07 in part), B09, B11, C03–C05 and the draft-feed coroutine error; details and evidence are in `UX-Playtest-2026-09-17/observations.md` under "2026-12-10 audit: remaining-findings remediation". Unity-only, no Core, scene or save changes.
- Validation: worktree Editor recompile 0 errors / 0 warnings; Play Mode captures of Settings, Custom Game setup, board sizes, mold step, Welcome, the mutation tree intro, targeting banner, pause confirmations, campaign hub and setup, Stage 1 results, the adaptation picker and Stage 2 start. Captures are in the worktree's `TEMP/ux-fix/`.
- The smoke script now presses **Next** then **Start Game** in Custom Game.
- Open: B08, B10, B12, C01, C02, C06–C10.
