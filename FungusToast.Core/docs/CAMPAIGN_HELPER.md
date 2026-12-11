# Campaign Helper

See also: [README.md](README.md) for the full documentation hierarchy, [ARCHITECTURE_OVERVIEW.md](ARCHITECTURE_OVERVIEW.md#round-flow-and-phase-structure) for the within-game round loop and win condition, [ADAPTATION_HELPER.md](ADAPTATION_HELPER.md) for Adaptation-specific workflow, [GAMEPLAY_TERMINOLOGY.md](GAMEPLAY_TERMINOLOGY.md) for canonical player-facing terms, and [SAVE_COMPATIBILITY.md](SAVE_COMPATIBILITY.md) for the canonical save/resume compatibility and breaking-change guidance.

This guide documents the current Campaign mode vision and where to configure progression, AI lineup/pools, campaign tiers, and adaptation rewards.

## Vision

Campaign is a roguelike-style run:
- Player starts on a small board versus a limited AI lineup.
- Losing ends the active run; eligible Adaptations may first be preserved for the next run when the permanent carry-over capacity is greater than zero.
- Winning a non-final level grants an Adaptation draft (3 choices, pick 1, no duplicates across the run).
- After selecting an Adaptation, player can Continue Campaign or return to Main Menu.
- Final level win shows completion messaging.
- Victorious full campaign clears now also unlock deeper campaign start difficulties for future runs.

## Player-Facing Campaign Flow

This section is the canonical overview of the journey a player takes through Campaign mode. Technical subsystems may have their own helper docs, but they should not contradict this sequence.

1. **Enter the campaign hub.** The player can resume an active run or begin the new-run setup flow. Moldiness is persistent meta-progression; the campaign level is the current stage inside one run. They are separate progress systems.
2. **Configure a new run.** The player chooses an unlocked campaign start difficulty and a mold. The start difficulty selects the opening campaign level; the mold grants its mapped starting Adaptation. Any Adaptations preserved after the previous defeat are also restored to the new run.
3. **Play a campaign level.** The selected campaign level supplies the board preset, opponent lineup or pool, and nutrient-patch rules. The level then follows the normal game loop documented in `ARCHITECTURE_OVERVIEW.md`: Mutation Phase, Growth Phase, Decay Phase, optional between-round Mycovariant drafts, occupancy countdown, and final living-cell ranking.
4. **Resolve a non-final victory.** Clearing a level awards persistent Moldiness based on campaign depth. Any crossed Moldiness thresholds are resolved before the normal post-victory Adaptation reward. The player then drafts one eligible Adaptation, which remains active for the rest of the current run, and advances to the next campaign level.
5. **Resolve a defeat.** A defeat pays a small Moldiness consolation: half the clear reward for the lost stage, rounded down (`MoldinessProgression.GetConsolationForLostLevel`), so a loss at Stages 1-2 pays nothing and a Stage 3 loss pays 1. The defeat screen shows it on the Moldiness meter; if it crosses a threshold, the reward is claimed from the campaign hub. The active run ends and its level progress is cleared, while Moldiness progress and permanent unlocks remain. If permanent failed-run carry-over capacity is available and the run earned eligible non-starting Adaptations, the player must choose the allowed number to preserve for the next new run; otherwise the reset completes immediately.
6. **Resolve a final victory.** Clearing the final level completes the run, awards its Moldiness, and unlocks the next authored campaign start difficulty when one remains.
7. **Resume safely.** Save state can resume an in-progress level, a pending Moldiness reward, a pending post-victory Adaptation selection, or a pending defeat carry-over selection. These pending choices must resolve before the campaign advances or resets.

### Progression terms that must remain distinct

- **Campaign level:** the numbered stage currently being played inside one run.
- **Campaign start difficulty:** a persistent option that determines which authored campaign level a new run starts on (`Training`, `Easy`, `Medium`, `Hard`, `Elite`, or `Boss`).
- **Moldiness progress / Moldiness unlock level:** persistent meta-progression earned from level clears (plus a small consolation for a lost stage) and used to offer permanent rewards.
- **Adaptation:** a campaign reward or starting trait that persists across levels in the current run; selected eligible Adaptations can persist into one subsequent run only through defeat carry-over.
- **Mycovariant:** a one-time or game-long ability drafted during an individual game; it does not persist to later campaign levels.

## Rot introduction

Player-facing level 5 (index 4, Cheddar Edge / Campaign4) introduces static, ownerless rot. The optional LevelSpec enableRotPatch flag defaults off. Core places a connected irregular tongue from the left playable edge toward the middle after spores and before nutrients/starting Adaptation effects. Starting-spore clearance may shift the tongue vertically; routes remain open around its tip. The introduction stays unchanged; stage 12 now adds an optional quarantine-corridor encounter.

Rot blocks mold, toxins, nutrients, and placement abilities. Orthogonal adjacency adds a non-stacking **5 percentage points** of death chance during Decay, preserving Resistant and last-living-cell protections. Deaths leave normal dead mold cells and use DeathReason.Rot, with no enemy kill credit. Rot cannot be cleared, claimed, or spread in this version. It counts toward endgame occupancy but never colony territory/score. Tuning is provisional, not an artifact-backed campaign balance conclusion.

A once-per-profile introductory coachmark explains the hazard; hover inspection remains available. Checkpoint restore uses saved rot tiles/rules and never seeds a patch or repeats the introduction.

Canonical rot art is FungusToast.Unity/Assets/Sprites/Tiles/Rot/rot_{01..05}.png. Five Resources/Rot/rot_{01..05}.asset Tile assets reference those imported sub-sprites directly, so editing the canonical images updates gameplay without duplicate PNG copies. Keep source filenames, .meta GUIDs, and sub-sprite IDs stable. The 512x512 originals use centered Full Rect sprites, 512 Pixels Per Unit, bilinear filtering, and uncompressed textures for a one-tile footprint. The earlier Resources/Rot/rot_patch_{1..5}_64x64.png placeholders remain unused; no scene/Inspector wiring is required.

## Alternate campaign encounters

A LevelSpec can author an equal-weight variants pool. Each LevelVariant supplies a stable variant ID, title, BoardPreset (medium/dimensions/opponents), RotLayoutKind, nutrient enablement and allowed nutrient types. Empty pools preserve legacy single-preset and boss-pool behavior; do not combine a variants pool and legacy boss pool. Each variant requires a unique preset ID within its stage so older saved preset identities map unambiguously.

CampaignLevelVariantSelection uses run seed plus stage index, independently of gameplay RNG and legacy boss selection. The chosen levelVariantId persists with the preset ID. Saved identities beat seed selection and survive pool reordering; unknown/mismatched identities fail rather than reroll. Old stage-12 saves with Campaign11 retain the original encounter. No stage is inserted or renumbered.

### Level 8: Rotten Heart

Level 8 (index 7) chooses equally between Country Slice (unchanged) and Rotten Heart.
Both retain the 90x90 Kaiser bun, six-opponent count and starting nutrient settings.
Rotten Heart alone replaces CMP_Bloom_NecrotoxinGauntlet_Elite in its eight-candidate
pool with CMP_Bloom_CreepingNecro_Medium (measured Normal; zero starting edge offset),
avoiding the center-start fallback forced by the island. Country Slice retains its
original pool. This affects newly resolved encounters; existing saved lineups persist.
Rotten Heart fills 1,145 of 5,726 playable tiles (19.9965%) with a single central,
uneven lobed island. The fixed RNG-free contour has broad irregular lobes and smaller
jagged scallops; it is not a square or a straight barrier. Normal growth must route
around the center. The surrounding playable region is connected under orthogonal
and diagonal movement, and rot never touches the playable outer edge.

Core places the island before spores/resources, preserving strategy edge offsets
and Centripetal Germination. The original Campaign7 human-start difficulty metadata
is reused. Tests cover the real asset-derived outline and all 128 mixed Centripetal
loadouts through shared spore placement. Existing rot rendering/decay rules apply;
there is no new coaching, artwork or ability restriction. Saved Country Slice
identities stay original; new Rotten Heart checkpoints retain stored terrain/rot.

Development reproduction: choose campaign level 8 (zero-based index 7), then
Campaign Level Option **Rotten Heart**, and start fresh. Its stable forced ID is
rotten-heart; country-original selects the original. Resume never rerolls.
Portable checks establish geometry/placement, not balance or actual Unity rendering.
Editor compile, jagged connected appearance, routes at normal zoom, original versus
alternate selection and both old/new save-resume remain manual gates.

### Stage 12: Quarantined Crust

Stage 12 chooses 50/50 between Flatbread Field (unchanged) and Quarantined Crust. Both use the existing 120x120 medium hotdog and the same six opponents/resources settings. On that rounded, elongated bread, the pocket is the far-right cap/end rather than a rectangular board corner. The actual outline contains 5,011 playable tiles, 759 pocket tiles (15.15%), 1,285 rot tiles (25.64%) and 54 passage tiles. A deterministic irregular rounded central patch tapers to the real crust, with a scalloped right boundary rather than rectangular edges. Entrance (60,60), exit (94,60): shortest passage 34 steps with either orthogonal or diagonal growth. The path stays within rows 59–61, mostly straight with slight jagged edges, not maze-like return legs. Single-cell throats and one/two-cell lanes permit only this normal-growth route, with no diagonal bypass. Remote seeding/placement can establish valid pocket territory; access is optional for victory.

The plan is deterministic, read-only and RNG-free; unsupported masks/dimensions fail instead of falling back. New games apply it before spores and keep all starts outside the pocket/corridor/rot. The human begins at (47,76), 16 diagonal steps from the mouth; a competing AI begins 11 steps away. Authored slots supersede strategy edge offsets. Centripetal Germination remains active: raw minima are ten-cell rot clearance and sixteen-cell separation; post-Adaptation minima are five and ten, validated after actual placement. Core tests cover all 128 mixed/all-Centripetal loadouts. No Adaptation is suppressed. Starting nutrient seeds and cluster frontiers exclude the corridor, preventing a free Sporemeal chain through it.

A separate once-per-profile round-one card teaches passage control and remote entry. Checkpoint restore uses saved mask/cells/RNG; it does not reseed or repeat coaching. Resets explicitly cancel owned cards even when Unity stops their coroutines.

Development reproduction: enable testing mode, choose zero-based campaign level 11, set GameManager.testingForcedCampaignVariantId to rot-quarantine or flatbread-original. This applies only to fresh testing-level starts and persists the chosen ID. Disable testing/clear the override for ordinary random runs; resume never rerolls. No scene/prefab edits are needed.

Portable checks: Core topology/identity/resource tests plus tools/validate_campaign_variants.py and tools/validate_rot_coaching.py. Generate the canonical mask/CPU topology preview with python3 scripts/inspect_quarantine_layout.py --output-dir TEMP/quarantine-layout (not a Unity capture). See SIMULATION_HELPER.md for replayable population evidence. Actual Unity compile, medium routing, visual readability, JSON save/resume and playability remain Editor gates. Population pilots are not difficulty calibration.

## Current Data Model

Campaign state is persisted in:
- `FungusToast.Unity/Assets/Scripts/Unity/Campaign/CampaignState.cs`

Important fields:
- `levelIndex`: current level (0-based)
- `selectedAdaptationIds`: unique adaptation IDs chosen this run
- `pendingAdaptationSelection`: true between level victory and adaptation selection
- `campaignCompleted`: true after final victory
- `pendingVictorySnapshot`: persisted endgame snapshot shown when resuming into a pending adaptation pick
- `boardPresetId`, `boardWidth`, `boardHeight`
- `levelVariantId`: active alternate identity; older saves resolve by their existing preset without rerolling
- `moldiness.highestUnlockedCampaignStartDifficultyIndex`: persistent meta-progression state that gates which campaign start difficulties the player can choose for a new run

## Campaign Start Difficulties

Campaign new-run flow now supports unlocked higher starting difficulties.

- The campaign panel exposes start-difficulty choices during the mold-selection step.
- Full campaign clears unlock the next authored start-difficulty option.
- The current authored start points are shallow campaign-depth skips rather than a separate parallel progression asset.
- Current authored starts are: `Training = Campaign0`, `Easy = Campaign3`, `Medium = Campaign4`, `Hard = Campaign5`, `Elite = Campaign6`, `Boss = Campaign7`.
- Starting deeper does not retroactively grant the skipped victories' Adaptation drafts or other per-level rewards; the player begins with only what a fresh run normally has plus any persistent campaign meta unlocks.
- This is why the current system can reasonably keep the `difficulty` label even before future AI/mechanics-based difficulty work lands.
- Development testing level overrides still bypass this system and remain testing-only.

Save file:
- `Application.persistentDataPath/campaign_save.json` for editor/debug development runs
- `Application.persistentDataPath/production/campaign_save.json` for non-debug production builds

Compatibility guidance:
- Use `SAVE_COMPATIBILITY.md` as the canonical reference for save/resume breaking-change risk, compatibility review, and migration expectations.

## Adaptations

Core adaptation catalog:
- `FungusToast.Core/Campaign/AdaptationRepository.cs`

Rules:
- Adaptations are unique per run.
- Campaign reward draft draws from remaining (unselected) adaptations.
- If no adaptations remain, campaign advances without a reward pick.
- Every AI starts with the Adaptation mapped to its assigned mold icon.
- Selected campaign start difficulty grants AI additional starting Adaptations:
  Training 0, Easy 1, Medium 2, Hard 3, Elite 4, Boss 5.
- Fixed-lineup and pool override Adaptations are applied first and count toward
  the quota. They are never removed when they exceed it, allowing authored boss
  encounters with larger loadouts.
- Remaining quota slots are selected deterministically without replacement,
  preferring the strategy's themed suggestions before the full non-starting
  Adaptation catalog. Player moldiness locks do not constrain AI loadouts.

## Campaign Progression Configuration

### 1) Level sequence
Configured in:
- `FungusToast.Unity/Assets/Configs/Campaign/CampaignProgression.asset`

Each level points to a `BoardPreset` asset and can independently enable or disable nutrient patches via `enableNutrientPatches`.

Levels can also optionally restrict which nutrient patch types are allowed via `allowedNutrientPatchTypes`.
- Empty list = use the default full patch set
- Non-empty list = only those patch types may spawn on the starting board for that level

Nutrient patches are optional board resource clusters:
- `Sporemeal` grants free growth across the rest of the claimed cluster
- `Adaptogen` grants mutation-point income
- `Hypervariation` grants a one-player mycovariant draft at the next normal draft timing

Current campaign onboarding rollout is intentionally staged:
- Campaign0-3: no nutrient patches
- Campaign4: `Sporemeal` only
- Campaign5: `Sporemeal` + `Adaptogen`
- Campaign6: `Sporemeal` + `Adaptogen` + `Hypervariation`
- Campaign7+: no nutrient-type restrictions

### 2) Board + AI lineup or pool per level
Configured in assets under:
- `FungusToast.Unity/Assets/Configs/Board Presets/`

`BoardPreset` fields:
- `presetId`
- `boardWidth`, `boardHeight`
- `humanStartingCoordinatePool`: optional authored human start coordinates that intentionally override generated campaign-slot metadata for that preset; use this when a level should keep bespoke positioning even if it is near the board edge
- `aiPlayers`: ordered fixed lineup of AI specs; preserves current behavior and remains the preferred option when a level wants exact opponents
- `pooledAiPlayerCount`: optional active AI count when using a strategy pool instead of a fixed lineup
- `aiStrategyPool`: optional pool of eligible strategy IDs for the level

Runtime usage:
- In campaign mode, fixed lineups still win: if `BoardPreset.aiPlayers` is populated, `PlayerInitializer` resolves those exact names via:
  - `AIRoster.CampaignStrategiesByName`
  - fallback: `AIRoster.ProvenStrategiesByName`
- If the fixed lineup is empty but `aiStrategyPool` is populated, `CampaignController` deterministically selects `pooledAiPlayerCount` unique strategy names from the eligible pool for that run/level and persists the resolved lineup in campaign save state so resume does not reshuffle opponents.

If the resolved lineup is invalid/incomplete, a random campaign fallback is used.

Current authored usage:
- Campaign0 and Campaign1 are the first levels intentionally converted to pooled selection while still spawning exactly 1 AI each.
- Later levels are currently still authored primarily as fixed lineups while campaign tuning continues.

## Official internal terminology

### Campaign Tier
A **Campaign Tier** is the internal difficulty grouping for a set of campaign levels that broadly share the same eligible AI pool and difficulty expectations.

Current intended tier language:
- `Training Tier`
- `Easy Tier`
- `Medium Tier`
- `Hard Tier`
- `Elite Tier`
- optional later: `Boss Tier`

Use **Campaign Tier** for the conceptual difficulty grouping or level band.

Examples:
- `Campaign0-2` are mainly in the `Training/Easy Tier` space
- `Campaign5-9` are mainly in the `Medium Tier`
- `Campaign12-14` are in `Hard/Elite Tier` territory

### AI Pool
An **AI Pool** is the actual set of eligible campaign strategy IDs that a level or campaign tier can draw from.

Examples:
- a `Medium Tier` pool may contain several curated `CMP_*` medium molds
- a specific `BoardPreset` may override the broader tier pool with a curated fixed lineup or a smaller per-level pool

### Fixed lineup vs pooled lineup
- **Fixed lineup**: exact `aiPlayers` list is authored in the preset and used as-is
- **Pooled lineup**: `aiStrategyPool` is authored and the runtime deterministically picks `pooledAiPlayerCount` unique opponents for that run/level

## Difficulty metadata and current campaign tiers

Campaign difficulty now has a formal metadata enum: `CampaignDifficulty`.
Use that as the primary campaign-facing difficulty signal.
`IntendedBands` record the authored design intent for catalog/simulation filtering, and `StrategyDefinition.MeasuredBand` records the latest classified measurement (`StrategyMeasuredBands`). Campaign curation should prefer `CampaignDifficulty` for level-pool decisions; a campaign-preset strategy whose measured band falls outside its intended band fails `Campaign_preset_strategies_measure_inside_their_intended_band` unless it is acknowledged there.

Current internal Campaign Tier intent:
- **Training/Easy Tier**
  - training molds like `TST_Training_ResilientMycelium`, `TST_Training_Overextender`, `TST_Training_ToxicTurtle`
  - easy curated molds like `CMP_TierCap_GrowthResilience_Easy`, `CMP_Reclaim_Scavenger_Easy`
  - select legacy easy bridges like `AI6`, `AI12`
- **Medium Tier**
  - legacy mediums like `AI7`, `AI8`, `AI9`, `AI11`
  - curated mediums like `CMP_Economy_KillReclaim_Medium`, `CMP_Bloom_CreepingNecro_Medium`, `CMP_Bloom_AnabolicRegression_Medium`, `CMP_Bloom_BeaconRegression_Medium`, `CMP_Bloom_FortifyMimic_Medium`, `CMP_Growth_Pressure_Medium`, `CMP_Surge_Pulsar_Easy` (promoted upward in intent; medium-tier use)
- **Hard Tier**
  - `CMP_Control_AnabolicFirst_Hard`
  - `CMP_Economy_LateSpike_Hard`
  - `AI13`
- **Elite Tier**
  - `AI1`, `AI2`, `AI3`, `AI10`
  - `CMP_Bloom_CreepingRegression_Elite`

These are working curation heuristics and can change as balance data evolves.

## Safe-proxy validation targets

Campaign balance validation should use `TST_CampaignPlayer_SafeBaseline` via `scripts/run_campaign_balance.py` so the test matches the authored board preset, opponent lineup or pool resolution, nutrient-patch setting, and current campaign starting-adaptation flow. The harness defaults to the repository's 100-game-per-level confirmation standard; pass a smaller `--games` value only for explicitly exploratory screening.
The 100-game confirmation also defaults to a 1,800-second runtime budget so
large late-campaign boards can complete; exploratory overrides retain a
600-second default unless `--runtime-budget-seconds` is supplied.

Current first-pass target curve agreed in principle for that proxy:
- `Campaign0-2`: `90-100%`
- `Campaign3`: `70-90%`
- `Campaign4`: `50-70%`
- `Campaign5`: `35-55%`
- `Campaign6`: `25-45%`
- `Campaign7`: `15-35%`
- `Campaign8`: `10-25%`
- `Campaign9`: `5-15%`
- `Campaign10`: `0-10%`

Intent behind this curve:
- Opening levels should be very forgiving for the conservative, non-reactive safe proxy.
- Difficulty should then decline roughly linearly through the early and mid campaign rather than hiding abrupt cliffs.
- Near-zero proxy success by around `Campaign10` is acceptable for the current model.

Current scope / unresolved edge:
- This table is the current validation target for `Campaign0-10`.
- `Campaign11+` and any later elite or boss progression are not fully settled yet; those levels may continue this decline or adopt a separate acceptance rule once late-campaign expectations are finalized.
- Treat these as artifact-backed validation targets, not a guarantee that every single pooled seed lands exactly inside band.

Baseline measured with the per-game campaign harness after the starting-position fix (2026-12-10,
100 games per stage, seed `20260327`, `campaign_balance_lvl0*_g100_seed20260327` artifacts). The
proxy's win rate is a difficulty index for a conservative, non-reactive player, not a human win rate;
compare stages with it, and only against runs made with the same harness and catalog.

| Stage | Preset | Proxy win rate (Wilson 95%) | Target | Verdict |
| --- | --- | --- | --- | --- |
| 1 | `Campaign0` | 100% (96-100) | 90-100% | inside |
| 2 | `Campaign1` | 92% (86-96) | 90-100% | inside |
| 3 | `Campaign2` | 62% (52-71) | 90-100% | below |
| 4 | `Campaign3` | 92% (85-96) | 70-90% | above |
| 5 | `Campaign4` | 86% (78-91) | 50-70% | above |
| 6 | `Campaign5` | 84% (76-90) | 35-55% | above |
| 7 | `Campaign6` | 77% (68-84) | 25-45% | above |

Earlier numbers from the same day (Stage 3 98%, Stage 5 59%) predate two fixes and are not comparable:
the starting-position catalog predated the 3-tile edge rule, so Stages 1-3 sent the human to the board
center, and its favor ranks were measured with shuffled spores, so a start difficulty's window was in
effect a random subset of seats rather than the most (or least) favorable ones.

After the retune on 2026-12-11 (same harness, seed and catalog; opponent pools changed for Stages 3-7,
see `docs/CAMPAIGN_AI_CURATION.md`):

| Stage | Preset | Proxy win rate (Wilson 95%) | Target | Verdict |
| --- | --- | --- | --- | --- |
| 3 | `Campaign2` | 98.5% (94-100) | 90-100% | inside |
| 4 | `Campaign3` | 76% (67-83) | 70-90% | inside |
| 5 | `Campaign4` | 70% (60-78) | 50-70% | inside |
| 6 | `Campaign5` | 70% (60-78) | 35-55% | above |
| 7 | `Campaign6` | 62.5% (53-71) | 25-45% | above |
| 8 | `Campaign7` | 58% (48-67) | 15-35% | above |
| 9 | `Campaign8` | 74% (65-82) | 10-25% | above |

Stages 6-9 stayed well above their bands, since opponent swaps alone moved them only 10-20 points.

### Stage bonus starting Adaptations

From Stage 6 on, every AI gets extra starting Adaptations on top of the start-difficulty quota
(`CampaignAiBalance.StageBonusStartingAdaptationsByLevelIndex`, read through
`CampaignEncounterRules.GetStageBonusStartingAdaptationCount`; stages past the table reuse its last
entry). `AIStartingAdaptationResolver` draws them from the strategy's suggested sets first, in the game
(`PlayerInitializer`) and in the campaign harness alike. Authored per-AI Adaptations still count toward the
combined quota. Measured 2026-12-11 (100 games, seed `20260327`):

| Stage | Preset | AI bonus | Proxy win rate (Wilson 95%) | Target | Verdict |
| --- | --- | --- | --- | --- | --- |
| 3 | `Campaign2` | +0 | 98.5% (94-100) | 90-100% | inside |
| 4 | `Campaign3` | +0 | 76% (67-83) | 70-90% | inside |
| 5 | `Campaign4` | +0 | 70% (60-78) | 50-70% | inside |
| 6 | `Campaign5` | +2 | 62% (52-71) | 35-55% | above |
| 7 | `Campaign6` | +3 | 43.5% (34-53) | 25-45% | inside |
| 8 | `Campaign7` | +4 | 24% (17-33) | 15-35% | inside |
| 9 | `Campaign8` | +5 | 43% (34-53) | 10-25% | above |
| 10 | `Campaign9` | +5 | 45% (36-55) | 0-10% | above |
| 11 | `Campaign10` | +5 | 40% (31-50) | not set | - |

After the Anabolic Inversion nerf (`57aa49a1`) the same runs gave Stages 5-10 65.5/60/37/30/43/48.5%, so
Stage 6 moved from +2 to +3. Current numbers (100 games, seed `20260327`):

| Stage | Preset | AI bonus | Proxy win rate (Wilson 95%) | Target | Verdict |
| --- | --- | --- | --- | --- | --- |
| 5 | `Campaign4` | +0 | 65.5% (56-74) | 50-70% | inside |
| 6 | `Campaign5` | +3 | 38% (29-48) | 35-55% | inside |
| 7 | `Campaign6` | +3 | 37% (28-47) | 25-45% | inside |
| 8 | `Campaign7` | +4 | 30% (22-40) | 15-35% | inside |
| 9 | `Campaign8` | +5 | 43% (34-53) | 10-25% | above |
| 10 | `Campaign9` | +5 | 48.5% (39-58) | 0-10% | above |

After the Anabolic Inversion payout cap (`efe9f883`), Stages 5-8 measured 69.5/43/44/31% (100 games, seed
`20260327`), all inside their bands, so the bonus table was left as is.

### After the engine review fixes and the Stage 9-10 lineup pass (2026-12-11)

The engine fixes (`cee3670c`) moved Stages 7-8 back up to 58/49%. The bonus table is now 0,0,0,0,0,3,5,6,6,
and Stages 8-10 field stronger opponents: Stage 8's pool swaps WildfireBloom and ReclaimShell for AI4 and AI6;
Stage 9 replaces Scavenger, TempoReclaim, Thanatophyte and NecrotoxinGauntlet with AI4, CreepingNecro,
KillReclaim and PutridTendrils; Stage 10 replaces Scavenger, TempoReclaim, CreepingRegression and LateSpike
with CreepingNecro, KillReclaim, PutridTendrils and `TST_Campaign7_KillReclaim_Offset8`. Raising Stage 10's
bonus to +8 did not move it, and HoardsporeRegent plus BeaconRegression made it easier (40% in a 50-game
screen). Current numbers (100 games, seed `20260327`):

| Stage | Preset | AI bonus | Proxy win rate (Wilson 95%) | Target | Verdict |
| --- | --- | --- | --- | --- | --- |
| 5 | `Campaign4` | +0 | 72.5% (63-80) | 50-70% | above |
| 6 | `Campaign5` | +3 | 54% (44-63) | 35-55% | inside |
| 7 | `Campaign6` | +5 | 44% (35-54) | 25-45% | inside |
| 8 | `Campaign7` | +6 | 31.5% (23-41) | 15-35% | inside |
| 9 | `Campaign8` | +6 | 30.5% (22-40) | 10-25% | above |
| 10 | `Campaign9` | +6 | 21% (14-30) | 0-10% | above |
| 11 | `Campaign10` | +6 | 37% (28-47) | not set | - |

Stages 5-10 now get harder in order, though Stage 9 is only about as hard as Stage 8, and Stages 9-10 sit
above their bands. Stage 11 is easier than Stage 10.

Stages 9-11 do not get steadily harder with more Adaptations (Stage 9 measured 38% at +5 and 56% at +6 in
50-game screens), so they need lineup work, and they are currently easier than Stage 8.

### Stronger Stage 9-11 lineups and the AI center shift (2026-12-11)

Two 400-game tournaments on the Stage 9 and 10 boards (the proxy plus six AIs drawn per game from 16 and
14 candidates) found only three strategies that out-win the safe proxy: `CMP_Growth_VerdantReclaimer_Elite`
(33% win, 17.6% share), `AI13` and `AI12` (23-30%). Every other candidate, including the hard and elite
identities, won less than the proxy. The new lineups:

- Stage 9 (`Campaign8`): `CMP_Growth_Pressure_Medium` becomes `AI12` and `CMP_Bloom_CreepingRegression_Elite`
  becomes `CMP_Bloom_AnabolicRegression_Medium`.
- Stage 10 (`Campaign9`): `CMP_Bloom_CreepingNecro_Medium`, `TST_Campaign7_KillReclaim_Offset8` and `AI5`
  become `CMP_Growth_VerdantReclaimer_Elite`, `AI13` and `AI12`.
- Stage 11 (`Campaign10`): `AI12`, `CMP_Growth_PutridTendrils_Medium`, `AI13`,
  `CMP_Bloom_AnabolicRegression_Medium`, `CMP_Growth_VerdantReclaimer_Elite` (IronShell and its authored
  Adaptations, AI4, CreepingRegression, CreepingNecro and LateSpike leave).

From Stage 9 on, every AI's starting spore also moves 12 tiles toward the board center
(`CampaignAiBalance.StageAiStartingSporeCenterShiftByLevelIndex`, read through
`CampaignEncounterRules.GetStageAiStartingSporeCenterShift`, applied as a negative edge offset on top of the
strategy's own in `GameManager.PlaceStartingSpores` and in the harness). The human's start is unchanged. On
the old lineups the shift alone was noisy (Stage 9: 30.5% at 0 tiles, 27.5/21/29% at 6/12/18), but with the
stronger lineups it lowered every stage on the same seed (Stage 9 28 -> 19%, Stage 10 12 -> 10%, Stage 11
13 -> 9%). `run_campaign_balance.py --ai-center-shift N` overrides the table for screening.

Numbers (100 games each, read with `analyze_balance.py`; Stages 5-8 unchanged):

| Stage | Preset | Proxy win, seed `20260327` | Holdout seed `20261211` | Target | Verdict |
| --- | --- | --- | --- | --- | --- |
| 5 | `Campaign4` | 72.5% | - | 50-70% | above |
| 6 | `Campaign5` | 54% | - | 35-55% | inside |
| 7 | `Campaign6` | 44% | - | 25-45% | inside |
| 8 | `Campaign7` | 31.5% | - | 15-35% | inside |
| 9 | `Campaign8` | 19% | 14% | 10-25% | inside |
| 10 | `Campaign9` | 10% | 15% | 5-15% | inside |
| 11 | `Campaign10` | 9% | 11% | 0-10% | inside (holdout 1 point over) |

Targets follow the curve above (`Campaign9` is 5-15%, `Campaign10` 0-10%); the earlier tables in this
section listed Stage 10 against 0-10% and Stage 11 as not set. Stages 12-16 inherit the 12-tile shift (the table's last entry) but were not re-measured. Stages 10-11 now
field the finale's (`Campaign15`) strongest identities, so the finale differs mainly by its size and two
extra AIs.

## Campaign strategy naming direction

Legacy campaign strategies currently use simple IDs like `AI1..AI13`.
For curated campaign work, prefer a descriptive stable naming convention:

- `CMP_<Theme>_<CorePlan>_<Difficulty>`

Examples:
- `CMP_Control_AnabolicCreeping_Hard`
- `CMP_Bloom_CreepingRegression_Elite`
- `CMP_TierCap_GrowthResilience_Easy`
- `CMP_Bloom_FortifyMimic_Medium`

Guidelines:
- `CMP_` prefix for campaign-curated identities
- concise theme/archetype first (`Control`, `Bloom`, `Economy`, `Surge`, `Defense`, `TierCap`, `Reclaim`)
- core plan second (`AnabolicCreeping`, `CreepingRegression`, `LateSpike`, etc.)
- difficulty suffix last (`Easy`, `Medium`, `Hard`, `Elite`, `Boss`)
- keep names stable once referenced by `BoardPreset` assets

## Runtime Flow Touchpoints

Main campaign orchestration:
- `FungusToast.Unity/Assets/Scripts/Unity/Campaign/CampaignController.cs`

Endgame integration:
- `FungusToast.Unity/Assets/Scripts/Unity/Services/EndgameService.cs`
- `FungusToast.Unity/Assets/Scripts/Unity/UI/UI_EndGamePanel.cs`

Adaptation draft UI reuse:
- `FungusToast.Unity/Assets/Scripts/Unity/UI/MycovariantDraft/MycovariantDraftController.cs`
- `FungusToast.Unity/Assets/Scripts/Unity/UI/MycovariantDraft/MycovariantCard.cs`

## Common Tasks

### Add a new campaign level
1. Create a new `BoardPreset` asset under `Assets/Configs/Board Presets/`.
2. Set board size and `aiPlayers` strategy names.
3. Add that preset reference to `CampaignProgression.asset`.
4. Verify `levelIndex` ordering is 0..N-1.

### Add more adaptations
1. Add entries to `AdaptationRepository.All`.
2. Keep IDs stable and unique (`adaptation_#` or slug style).
3. Wire gameplay effects through core/runtime hooks when needed.

### Tune difficulty
1. Adjust the relevant fixed lineup (`BoardPreset.aiPlayers`) or curated AI pool (`aiStrategyPool` + `pooledAiPlayerCount`).
2. Optionally adjust board sizes and nutrient-patch settings.
3. Use campaign-safe `CMP_*` identities where possible so simulation tooling and curated docs stay aligned.
4. Validate in Unity; CLI-side campaign validation now also exists via `scripts/run_campaign_balance.py` using the safe player proxy.
5. For any campaign tuning call based on simulation, follow the artifact-backed reporting workflow in `SIMULATION_HELPER.md`; do not treat harness summary text alone as final evidence.

## Notes

- Keep campaign logic deterministic where possible.
- Prefer data changes in assets and repositories over hardcoded branching.
- Keep Core adaptation definitions Unity-free.
- For non-campaign work, default validation is build + smoke simulation. Campaign changes need Unity-side validation instead.

### Connected rot surface presentation

Rot now uses a code-created mesh under the mold Tilemap, with `Resources/Rot/RotSurface.shader` sampling and smoothly mixing the five canonical images in continuous board coordinates. Only exposed edges receive noise/feathering and convex-corner rounding; diagonal-neighbor endpoint distances keep concave bends and holes seamless. The shader samples the central 64% of each full-image sprite, with smoothly warped coordinates and staggered rotated sampling phases to reduce mirrored repetition, avoiding transparent square PNG rims; original art is unchanged. Shader properties own presentation tuning: 0.30-cell corner radius, 0.045-cell edge inset plus 0.035-cell irregularity, 0.025-cell feather, ±5.5% brightness over 6 seconds, and 0.04-cell-per-axis texture drift on a 12-second base cycle. The silhouette never animates, expands, or changes occupied cells. Missing/unsupported shader falls back to static Tile rendering with an actionable Console error.

Mesh rebuilding is dirty-driven (board render, rot placement, or board change), not per-frame; idle animation runs in the shader with an explicit `_RotVisualTime` uniform updated from `Time.unscaledTime` every LateUpdate, before the clean-mesh early return. Ambient motion remains independent of pause/Time Lapse gameplay scaling. Reset/disable clears the mesh, destruction releases owned mesh/material/GameObject, and enabling again refreshes from the bound board. No scene, prefab, Inspector, original PNG, or deterministic Core rule changes are required.

Local reference validation: `python3 tools/validate_rot_surface.py` exhausts 1,024 adjacent-cell neighborhoods in both orientations (22,528 shared-edge comparisons) plus isolated/interior coverage, 601 temporal samples, bounded drift, measurable pulse swing, and a source-wiring assertion that the explicit unscaled clock updates before the clean-mesh early return. Optional `--preview TEMP/rot-surface-preview.png` uses Pillow for a CPU approximation only, not an Editor capture; `--time 3` changes the presentation sample time. These checks do not compile C# or the GPU shader.

Editor gate: refresh/recompile with no new errors or warnings; preview stage 5 at normal and magnified zoom; watch at least 12 seconds with rounds idle and during pause/Time Lapse; confirm continuous interiors, rounded irregular borders, subtle breathing/drift, correct sorting under hover/selection, unchanged blocked cells, checkpoint restore, and switching to a rot-free game without stale visuals.

### Development testing encounter picker

With Development Testing enabled, select a Campaign Stage. Stages with multiple authored variants show a second **Campaign Level Option** dropdown immediately below it, using encounter titles in authored order. It defaults to the first option on initial selection and whenever the stage changes; stages without multiple variants hide the control and clear stale variant overrides. Configuration reloads (including the endgame testing card) retain a valid explicit selection. This affects fresh development starts only; saved encounter identity still takes precedence on resume, and normal campaigns retain their seeded selection.

Manual Editor check: stage index 11 defaults to the original encounter; select Quarantined Crust and launch, confirm the correct board/title; switch to a single-option stage and back to verify hiding/default reset. Toggle testing off/on, check the endgame card, and confirm save/resume never swaps the encounter. Check Console for errors or new warnings.

Chemotactic Beacon is not a rot-crossing shortcut: its line and spiral stop at the first rot tile, and a friendly cell beyond rot cannot be selected as its growth origin. Other legal remote-placement abilities remain unchanged.
