# Campaign AI Curation

This document should stay short and current.

Use it for:
- durable campaign-AI curation policy
- current authored late-campaign snapshot
- current keep/review guidance for campaign-safe molds

Do **not** use it for detailed simulation history or long experiment logs. Those belong in `docs/WORKLOG.md`, or a new dated experiment file if a future pass warrants one — fold any durable conclusions back into this file and delete the experiment file once it's superseded.

## Current policy direction

- Only strategies with campaign-safe metadata and current intended use should be authored into campaign presets.
- Campaign placement should be based on **contextual fit** on the real board, not just a static difficulty label.
- Late campaign should be validated with the safe proxy and artifact-backed reporting.
- For balance conclusions, follow `FungusToast.Core/docs/SIMULATION_HELPER.md`.
- Starting Adaptations are now a real authoring lever for curated elites/boss-like opponents.
- Hard-tier molds (`*_Hard`) are too punishing before roughly Campaign10; even one hard mold as early as Campaign8 has driven the safe proxy to `0/20` in prior screens. Introduce hard identities gradually starting around Campaign10, and confirm with an artifact-backed run before locking in an earlier placement.

## Early and mid-campaign pools (Stages 2-7, retuned 2026-12-11)

- `Campaign1` (`15x15 1 AI.asset`): one of `CMP_Reclaim_InfiltrationSurge_Easy`, `TST_Training_ResilientMycelium`.
- `Campaign2` (`20x20 2 AI.asset`): two of `TST_Training_ResilientMycelium`, `CMP_Attrition_ToxicTurtle_Training_Offset1`, `CMP_Reclaim_InfiltrationSurge_Easy`. `GrowthTempo` was dropped here: with the fixed starting positions it and InfiltrationSurge together held the proxy to 62%.
- `Campaign3` (`30x30 3 AI.asset`): fixed `ResilientMycelium_Offset1`, `CMP_Surge_GrowthTempo_Medium`, `ResilientMycelium_Offset3`.
- `Campaign4` (`40x40 4 AI.asset`): two Overextender variants swapped for `CMP_Surge_GrowthTempo_Medium` and `CMP_Surge_Pulsar_Easy`.
- `Campaign5` and `Campaign6` now draw from the Stage 8 roster (`Scavenger`, `Pressure`, `Thanatophyte`, `NecrotoxinGauntlet`, plus `TempoReclaim` or `FortifyMimic`/`WildfireBloom`). They still measure above band; see the table in `CAMPAIGN_HELPER.md`.
- Keep `CMP_Surge_BeaconTempo_Medium` and `CMP_Surge_BeaconSprinter_Medium` out of Stages 1-4: on small boards any lineup with one held the proxy to 49-75%, and adding one to Stage 4 dropped it to 40-54%. Those screens ran before the starting-position fix, so recheck before reusing them.
- Change only which opponents a stage draws, not how many: the starting-position catalog is generated per player count.

## Late-campaign lineups (Stages 9-11, 2026-12-11)

- Only `CMP_Growth_VerdantReclaimer_Elite`, `AI13` and `AI12` out-win the safe proxy on the 100-110 tile boards (400-game tournaments; details and numbers in `CAMPAIGN_HELPER.md`). Every other candidate, hard and elite identities included, wins less than the proxy there, so adding more of them does not make a late stage harder.
- `Campaign8`: `KillReclaim`, `PutridTendrils`, `AI12`, `AI4`, `CreepingNecro`, `AnabolicRegression`.
- `Campaign9`: `VerdantReclaimer`, `KillReclaim`, `PutridTendrils`, `AI13`, `AI12`, `AI4`.
- `Campaign10`: `AI12`, `PutridTendrils`, `AI13`, `AnabolicRegression`, `VerdantReclaimer`.
- From Stage 9 on, AIs also start 12 tiles closer to the center (`CampaignAiBalance.StageAiStartingSporeCenterShiftByLevelIndex`).

## Supplemental campaign difficulty indices

The ladder validator primarily uses the frozen P7 Campaign-panel point estimates.
Newer promoted strategies may use a conservative supplemental index when their
artifact-backed classification postdates that matrix. The index must be the
lowest relevant 95% interval bound, not a cross-panel point estimate, so it can
only make the static ordering check harder to pass.

| Strategy | Conservative index | Evidence |
|---|---:|---|
| `CMP_Growth_VerdantReclaimer_Elite` | `1.361` | Lowest P8 calibration-context 95% lower bound; all five calibration contexts and both holdouts classified Elite. |

## Current naming / roster reality

The campaign no longer needs a speculative rename plan as the main focus.

What matters now is the actual authored and campaign-eligible roster in `AIRoster`, including named curated molds such as:
- `CMP_Control_AnabolicFirst_Hard`
- `CMP_Economy_LateSpike_Hard`
- `CMP_Bloom_CreepingRegression_Elite`
- `CMP_Bloom_ToxinborneJetting_Medium`
- `CMP_Bloom_ToxinborneBallistospore_Hard`

Legacy `AI1`-style identifiers still exist and are still used in authored campaign presets where appropriate.

## Current late-campaign authored snapshot

Current real authored presets in Unity:

- `Campaign7` (`90x90 6 AI.asset`)
- `Campaign12` (`130x130 7 AI.asset`)
- `Campaign13` (`140x140 7 AI.asset`)
- `Campaign14` (`150x150 7 AI.asset`)
- `Campaign15` (`160x160 7 AI.asset`)

### Campaign7
The original authored pool resolves six unique opponents from eight candidates.
Rotten Heart (Campaign7_RottenHeart) preserves that pool except it replaces
CMP_Bloom_NecrotoxinGauntlet_Elite with CMP_Bloom_CreepingNecro_Medium, whose
recorded Campaign-panel band is Normal and whose default starting edge offset is
zero. The central rot otherwise forces Necrotoxin away from its preferred center
start. The substitution is variant-local; candidates remain pooled, not guaranteed
opponents. Original Country Slice and already-resolved saved lineups are unchanged.
The updated seed-resolved lineup received a 100-game confirmation: safe proxy
34% versus the 15–35% target (1 point below the upper bound), Creeping Necro39%.
This is one fixed lineup/context, not acceptance of every pool combination.
Details and artifact provenance: docs/WORKLOG.md, 2026-10-10.

### Campaign12
Current authored pool resolves seven unique opponents from ten hard/elite/medium candidates, including `CMP_Bloom_ToxinborneBallistospore_Hard`. It is intentionally a pool, not a fixed lineup, so Ballistospore Rot is eligible but not guaranteed every run.

Current status:
- late-campaign acceptance targets are not settled beyond Campaign10
- keep under review if late-campaign tuning resumes

### Campaign13
Current authored lineup:
- `AI1`
- `AI2`
- `AI3`
- `CMP_Control_AnabolicFirst_Hard`
- `CMP_Economy_LateSpike_Hard`
- `CMP_Bloom_CreepingRegression_Elite`
- `CMP_Bloom_ToxinborneBallistospore_Hard`
- `AI1`

Current status:
- accepted for now as a good late-campaign level after confirmation

### Campaign14
Current authored lineup:
- `AI1`
- `AI2`
- `AI3`
- `CMP_Bloom_CreepingRegression_Elite` with starting adaptations:
  - `SporeSalvo`
  - `MycotoxicHalo`
  - `MycotoxicLash`
  - `VesicleBurst`
  - `HyphalBridge`
  - `ApicalYield`
- `AI1`
- `CMP_Control_AnabolicFirst_Hard`
- `CMP_Economy_LateSpike_Hard`

Current status:
- accepted for now as one of the final standard levels
- latest 50-game artifact-backed validation put the safe proxy at `8.0%`
- this is harsh, but currently considered appropriate for the level’s place in the campaign

### Campaign15
Current authored lineup:
- `AI13`
- `AI12`
- `CMP_Bloom_AnabolicRegression_Medium`
- `CMP_Control_AnabolicFirst_Hard`
- `CMP_Economy_Economancer_Elite`
- `CMP_Control_AnabolicRebirth_Medium`
- `CMP_Growth_VerdantReclaimer_Elite`

Current status:
- Verdant Reclaimer replaces Rebirth Furnace as the finale's large-board growth/reclamation identity
- static ladder ordering remains conservative because Verdant uses its lowest P8 95% lower bound
- the fresh-seed 100-game Campaign15 holdout completed with zero invariant mismatches and a valid resolved-manifest checksum
- the safe proxy won 9%, while Verdant won 35% with 1.327 normalized board share; the placement is accepted

## Current campaign-safe mold guidance

### Keep as current hard/elite campaign molds
- `AI1`
- `AI2`
- `AI3`
- `AI10`
- `CMP_Control_AnabolicFirst_Hard`
- `CMP_Economy_LateSpike_Hard`
- `CMP_Bloom_CreepingRegression_Elite`

### Keep as current medium/hard support candidates
- `AI7`
- `AI8`
- `AI9`
- `AI11`
- `AI13`
- `CMP_Control_AnabolicRebirth_Medium`
- `CMP_Economy_KillReclaim_Medium`
- `CMP_Bloom_CreepingNecro_Medium`
- `CMP_Bloom_BeaconRegression_Medium`
- `CMP_Bloom_ToxinborneJetting_Medium`

### Review before relying on them for campaign curation
- `AI4`
- `AI5`
- any pair of molds that feel functionally redundant in authored boards

## Practical guidance

When tuning campaign levels:
- validate the exact authored Unity board preset, not a remembered lineup
- use `scripts/run_campaign_balance.py` for campaign checks
- treat console output as progress only
- make the final call from exported artifacts / analytics output

For detailed evidence, commands, and seeds behind the current snapshot above, see `docs/WORKLOG.md`.
