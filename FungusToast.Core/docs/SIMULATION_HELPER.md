# Fungus Toast Simulation Helper

> **📚 Related Documentation**: For technical architecture context, see [ARCHITECTURE_OVERVIEW.md](ARCHITECTURE_OVERVIEW.md). For the full documentation hierarchy, see [README.md](README.md).

This document contains the most effective commands for running different simulation scenarios and debugging the Fungus Toast game.

## Static rot smoke runs

Add --introductory-rot to normal simulations to use the same Core patch/decay rules as campaign level 5. Default off; placed after spores, before nutrients. Configuration records introductoryRotEnabled; game evidence records actual rot tile IDs/count and adjacent death chance. Player rows include DeathsFromRot (victim deaths, no enemy kill credit). Replay restores the toggle. Evidence fields are additive; strict replay still requires matching binaries.

```bash
dotnet run --no-build --project FungusToast.Simulation -- --games 3 --players 2 --width 40 --height 40 --introductory-rot --no-nutrient-patches --no-keyboard
```

This checks behavior, not campaign calibration. Spreading, clearing abilities, and campaign-wide rollout are deferred.

## Central Kaiser rot and campaign alternates

Use --central-rot for Core CentralRotLayout on the real 90x90 Kaiser bun mask.
It is mutually exclusive with the other rot layouts, placed before spores/resources,
and retains normal strategy edge offsets, starting Adaptations and preferred starts.
The optional centralRotEnabled input flag is omitted when false and restored by
strict replay. Existing per-game rot IDs/count/penalty evidence records the layout.

Run level8 Rotten Heart through the campaign harness (index7):

    python3 scripts/run_campaign_balance.py --level 7 --variant rotten-heart --games 100 --seed 20261008 --runtime-budget-seconds 240

Explicit --variant requires --level and an authored stable ID. The harness now parses
progression structurally, so nested alternates cannot overwrite the original preset.
For Rotten Heart it derives the real outline mask and applies the original Campaign7
Training-start human position window. It keeps authored nutrients enabled and the
existing canonical proxy prefix (adaptation_1..6 plus mold baseline), six resolved
pooled opponents and normal drafts. This describes one seed-resolved lineup, not all
pool combinations or player-earned loadouts. The level8/Campaign7 target is 15–35%.

## Quarantine corridor smoke and population evidence

Use --quarantine-rot for the shared stage-12 QuarantineRotLayout. It requires the real authored 120x120 hotdog mask and at most seven players; a rectangle is unsupported. Do not combine introductory rot or nonempty custom position/offset controls. The layout owns starts, supersedes strategy edge offsets, preserves starting Adaptations, validates effective placements and excludes the corridor from starting nutrient seeds/frontiers. Empty replay control dictionaries are not overrides.

Generate the canonical blocked-mask input with python3 scripts/inspect_quarantine_layout.py --output-dir TEMP/quarantine-layout. Then run the existing CLI with --width 120 --height 120 --blocked-tiles-file TEMP/quarantine-layout/blocked-tiles.txt --quarantine-rot, an explicit --strategy-set Campaign lineup, seed, unique experiment ID, purpose and bounded runtime. Default population probes use --no-nutrient-patches; test resource-enabled startup separately.

The optional quarantineRotEnabled input flag defaults off and is omitted when false, preserving old serialized system fingerprints. Replay restores it. Existing rot evidence contains actual mask IDs/count/penalty; quarantine runs also emit quarantine_population.json, hashed in resolved-manifest outputs. It contains geometry sizes/distances and post-Decay round samples: pocket fungal occupancy, living cells by player, corridor occupancy, first living pocket entry and first half-occupied pocket. Occupied includes dead/toxin fungal cells; it is not the living-cell score and excludes unclaimed nutrients. Population observations do not change rules or consume RNG.

Verify the resolved-manifest sidecar and all output hashes, and perform strict replay with the matching binaries. Three-game population smoke is not campaign calibration: the safe proxy lacks a real run's accumulated Adaptations, and the current curation policy has no settled stage-12 target band. Report any proxy win percentage against that explicitly-unsettled target, never claim difficulty acceptance from a small pilot.

## Experiment input contract

Simulation CLI options are validated through the versioned
`fungus-toast.experiment-input.v3` contract before a run starts. Unknown JSON
fields, invalid strategy or Adaptation references, illegal positions, ambiguous
position modes, unsupported player counts, and any condition above 100 games
are rejected. A canonical example is checked in at
`FungusToast.Simulation/Examples/experiment-input.v3.example.json`.

The input JSON file is a contract fixture in P2-A; direct execution of input
manifests is not available yet. Resolved artifacts are replayable.

Parquet runs also write `resolved-manifest.json` using
`fungus-toast.experiment-result.v7` plus `resolved-manifest.sha256`. The resolved
artifact records the code and binary identities, condition and board
fingerprints, selected lineup and strategy fingerprints, exact game seeds,
actual per-game slot assignments, starting coordinates and Adaptations,
completion status, canonical outcome fingerprint, row counts, and hashes for
every emitted dataset. Verify the sidecar from inside the artifact directory
with `sha256sum -c resolved-manifest.sha256`.

Replay and verify a completed artifact in one command:

```bash
dotnet run --no-build --project FungusToast.Simulation/FungusToast.Simulation.csproj -- \
  --replay-manifest /path/to/resolved-manifest.json
```

Replay is strict: the current Core and Simulation binaries and each selected
strategy fingerprint must match the artifact. It uses the recorded lineup and
exact game-seed schedule, writes to a timestamped replay artifact by default,
and exits unsuccessfully if the canonical outcome fingerprint differs. Use
`--replay-experiment-id <id>` only when a stable non-colliding artifact ID is
needed. Use --no-build to retain the recorded binaries; a rebuild can change
their identity even when gameplay source is unchanged.

For Generated lineups, also supply --candidate-catalog /path/to/catalog.json.
Replay publishes that catalog before validating or resolving the recorded lineup.
Invalid/missing catalogs fail rather than substituting an authored roster. All
existing binary, strategy-ID/definition and outcome checks remain strict. After
a replay-routing repair/rebuild, generate new proof artifacts under those binaries;
do not edit older manifests or relax fingerprint checks to make them replay.

The Parquet datasets duplicate the fields most often needed for causal
analysis. `games.parquet` includes condition and board fingerprints, the
selected and actually assigned lineups, geometry/mask identity, enabled-system
toggles, configured position/loadout controls, and actual per-game starts and
Adaptations. `players.parquet` includes the condition identity, board context,
toggles, each player's realized starting coordinate and Adaptation IDs, plus the
per-game total living-cell denominator and competition-style tie-aware final
rank. A first-place tie is exported as ranks `1, 1, 3` with a tie-group size of
`2`. `IsWinner` is true for every co-winner, `WinCredit` divides one total win
equally among them, and `OutcomeStatus` is `winner`, `co_winner`, or `loser`.
`games.parquet` retains `WinnerPlayerId` for single-winner compatibility (`-1`
for a tie) and records the complete `WinnerPlayerIds` set.
The player rows also carry the structured condition dimensions needed for
grouping without parsing an opaque ID: input schema, strategy set and selection
policy, slot-assignment policy, start-position mode, player count, and board
geometry/mask fingerprint.
All strategy-bearing Parquet rows also include `StrategyId` and
`StrategyDefinitionFingerprint`; `games.parquet` records selected and assigned
ID lineups. Result schema v2 uses these fields as analytical identity while
retaining strategy names as compatibility/display labels.
Detailed provenance and artifact hashes remain in `resolved-manifest.json`.

Compare a treatment against its control before interpreting results:

```bash
dotnet run --project FungusToast.Simulation/FungusToast.Simulation.csproj -- \
  --compare-manifests /path/control/resolved-manifest.json \
  /path/treatment/resolved-manifest.json \
  --allow-differences condition.systems.nutrientPatchesEnabled
```

Allowed paths use the camel-case causal snapshot rooted at `code`, `condition`,
`selectedLineup`, `randomness`, and `gamesRequested`. A path authorizes its
entire subtree. The command exits unsuccessfully when it finds an undeclared
difference or when a declared treatment path did not actually change.

Render deterministic observed behavior for a roster before proposing a Phase 8
roster change:

```bash
dotnet run --project FungusToast.Simulation/FungusToast.Simulation.csproj -- \
  --write-roster-behavior-report /path/roster-behavior.md \
  --behavior-strategy-set Proven
```

The report stamps the current commit, Core/Simulation binary hashes, stable
strategy identities, and definition fingerprints. It compares raw mutation
builds as the redundancy-review signal and category profiles as a coarser
explanation. Similarity is not a retirement or counter verdict; use contextual
matchup evidence before making either claim.

When Python analytics is unavailable, summarize a completed two-strategy
Parquet artifact directly:

```bash
dotnet run --project FungusToast.Simulation/FungusToast.Simulation.csproj -- \
  --summarize-direct-match /path/to/simulation-artifact
```

The command reports games, fractional win credit, win rate, and mean normalized
board share. It only accepts a two-strategy artifact and is a descriptive reader,
not a significance or promotion verdict.

Resume an experiment matrix without rerunning matching completed conditions:

```bash
dotnet run --project FungusToast.Simulation/FungusToast.Simulation.csproj -- \
  <the original options> --resume
```

Every Parquet condition writes `run-state.json` with an execution fingerprint
and `running`, `complete`, `interrupted`, or `failed` status. Resume rechecks the
resolved-manifest checksum before skipping a complete condition. Missing,
failed, and interrupted conditions run again. A complete artifact whose causal
inputs or current binaries differ is rejected instead of silently reused.
`--resume` cannot be combined with `--no-parquet`.

Analysis regeneration remains separate from simulation resume and is
idempotent: rerun `FungusToast.Analytics/analyze_balance.py` against the existing
run folder. Repeated regeneration was verified to produce byte-identical
analysis outputs.

Run the checked-in replay/resume contract fixture from the repository root:

```bash
bash FungusToast.Simulation/Examples/verify-experiment-contract.sh
```

The fixture builds the solution, runs two board-size conditions, resumes after
adding a third condition and requires exactly two skips plus one new run, then
replays the first condition in a separate process and verifies both canonical
outcome equality and the resolved-manifest checksum. Its generated simulation
artifacts remain under the normal ignored output directory; diagnostic logs are
written under `/tmp`.

### Random-stream contract

Resolved result schema v7 records `fungus-toast.random-streams.v1` and the
versioned AI corpus identity. Gameplay
continues to use the historical game-seed stream, while mutation-spending and
mycovariant-draft choices receive deterministic streams derived from game seed,
player, round, decision kind, and occurrence. Consequently, changing how many
random values an AI implementation consumes cannot shift later gameplay draws
when the selected action remains the same. Changing the contract requires a new
contract version and corrected reference baseline.

### Paired control/treatment analysis

Give independently run control and treatment artifacts the same seed, lineup,
slot policy, and `--pairing-group-id`. Current result schema v7 and Parquet manifest v9
emit a `pair_id` for every game and player row. Analyze the control folder with
the treatment folder attached:

```bash
./FungusToast.Analytics/.venv/bin/python FungusToast.Analytics/analyze_balance.py \
  --run-folder /path/to/control \
  --paired-treatment-folder /path/to/treatment \
  --output-dir /path/to/comparison
```

`paired_comparison.csv` reports treatment-minus-control estimates and 95%
intervals for normalized board share, normalized rank, and fractional win
credit. It also reports observed within-pair correlation and the measured
paired-versus-unpaired variance ratio. Analysis fails on incomplete pairs or
mismatched seed, player count, start position, board fingerprint, or stream
contract; no variance gain is assumed in advance.

### Preregistered verdicts and budgets

Input schema v3 requires a total-game budget, runtime budget, analysis version,
and evidence stage. Stage sizes are enforced: smoke is 3–5 games, calibration
is 20, comparison is 50, and holdout is 100. A decision-bearing hypothesis is
legal only at comparison or holdout and must declare one pairing context,
target strategy ID, primary metric, paired-mean-difference estimand, direction,
and margin. Requested conditions must fit the total-game budget; the runner
stops between games when the runtime budget expires and exports partial evidence.

Supply every hypothesis option to both matched runs, then explicitly request
the verdict during paired analysis:

```bash
dotnet run --project FungusToast.Simulation/FungusToast.Simulation.csproj -- \
  --games 50 --evidence-stage Comparison \
  --pairing-group-id mutation-x-test --hypothesis-id mutation-x-share \
  --target-strategy-id legacy.testing.example.v1 \
  --primary-metric NormalizedBoardShare --direction NonInferiority --margin 0.05 \
  --runtime-budget-seconds 600 --no-keyboard

./FungusToast.Analytics/.venv/bin/python FungusToast.Analytics/analyze_balance.py \
  --run-folder /path/to/control --paired-treatment-folder /path/to/treatment \
  --output-dir /path/to/comparison --emit-verdict
```

`--emit-verdict` fails if either manifest lacks the same preregistered plan, the
target/context does not resolve uniquely, the analysis version is unsupported,
or the stage's required complete pairs are absent. Other tables remain
exploratory.

### Context and runtime evidence

Parquet manifest v9 stamps `analysis_version` and `ai_corpus_version`. Game rows
record termination reason and measured runtime. Player rows record elimination
round, an opponent-lineup fingerprint, and starting-position covariates derived
from the actual starts plus full playable mask: eight-neighbor geodesic distance
to the nearest opponent and playable edge, plus Euclidean distance to the
playable-mask centroid. `-1` means the relevant target was unreachable or the
player was never eliminated.

Runtime is diagnostic evidence and a hard decision budget: preregistered
verdicts sum recorded control/treatment game runtime and refuse results above
the shared budget. Runtime is intentionally excluded from deterministic outcome
fingerprints; termination and elimination outcomes remain included.

## Quick Commands

> **IMPORTANT:** The `run_simulation.ps1` script is located in the `FungusToast.Simulation` directory.
> You can run it from there directly, or from any directory by specifying the full path.

## Output File Location

**All simulations now automatically create output files** in:
```
FungusToast.Simulation\bin\Debug\net8.0\SimulationOutput\
```
Output files are generated with timestamped filenames even when no `--output` parameter is specified. The full path is displayed in the console after each simulation run, making it easy for AI assistants to locate and read the results.

## Minimum Balance Reporting Standard

> **Do not rely on live console output alone for balance summaries.**
> For any balance-reporting or campaign-validation reply, read the exported run artifacts and report from the canonical analysis sources below.
> If Parquet export is present, use `players.parquet` (or the offline analytics helper that reads it) as the source of truth for the final summary.
> If artifact-reading tooling is unavailable, the run is not fully validated yet. Report that blockage explicitly and do not make a final tuning call from console or harness summary text alone.

### Required workflow for balance and campaign conclusions

1. Run the simulation or campaign harness.
2. Read the exported artifacts.
3. Produce the summary from the canonical artifact sources.
4. Only then make a tuning or balance call.

Default artifact-reader expectation for this repo:
- use the repo-local analytics environment at `FungusToast.Analytics/.venv`
- run `FungusToast.Analytics/analyze_balance.py` with that interpreter before concluding that analytics tooling is unavailable

If step 2 or 3 fails after using the repo-local analytics environment, stop at "validation blocked" rather than promoting a result from console output alone.

### Allowed use of console output

Console or harness summary output is useful for:
- progress updates while a run is active
- quick sanity checks before artifact inspection
- locating the output/parquet folder

Console or harness summary output is **not** sufficient for:
- final balance summaries
- campaign tuning calls
- "good to go" / "too hard" / "too soft" decisions

For balance discussions, post-simulation summaries should always report these per-player metrics:

1. `Win %`
2. `Avg Living Cells`
3. `Avg Dead Cells`
4. `Avg Toxins`

Canonical source:

- `players.parquet`

Preferred rendered columns:

- `Player`
- `Win %`
- `Avg Living Cells`
- `Avg Dead Cells`
- `Avg Toxins`

Default sort:

- `Win %` descending
- then `Avg Living Cells` descending

These values are also emitted by the offline analytics workflow as:

- `post_simulation_player_summary.csv`

For end-state composition questions such as "where did this strategy's living cells come from?", render a table with:

- `Player`
- `Total Living`
- `Growth Source`
- `Count`
- `% From Growth Source`

Canonical source:

- `living_cell_sources.parquet`
- grain: one row per `(game, player, growth source)` with `LivingCellCount`

Required aggregation and sort order:

- Aggregate `Total Living` from `players.parquet`
- Aggregate source `Count` from `living_cell_sources.parquet`
- Compute `% From Growth Source = Count / Total Living`
- Sort by `Total Living` descending at the player level
- Then sort by `Count` descending within each player

These values are also emitted by the offline analytics workflow as:

- `growth_source_summary.csv`

Fallback if older output files do not include per-player end-toxin values:

- Use game-level `Avg Lingering Toxic Tiles` from `=== Game-Level Stats ===` and note that it is not per-player.

## Campaign Balance Harness Note

For campaign-balance validation, `scripts/run_campaign_balance.py` is the preferred entry point rather than hand-assembling raw `dotnet run` commands.

The harness runs games on every core by default (`--parallel`, passed through to the simulator's
`--parallel <n>`). Each game depends only on its seed and setup, so every exported artifact is identical
to a one-at-a-time run; use `--parallel 1` only to debug a single game's console output.

The harness defaults to **100 games per level**, matching the experiment
contract's holdout stage and the repository's standard for a balance
confirmation. Smaller samples remain useful for explicitly exploratory
screening, but they must be requested with `--games` and must not support a
final campaign tuning claim.

To review the measured difficulty shape after the 100-game level artifacts
exist, run the report-only ladder analyzer with the common harness seed:

```bash
./FungusToast.Analytics/.venv/bin/python \
  FungusToast.Analytics/analyze_campaign_ladder.py \
  --run-root FungusToast.Simulation/bin/Debug/net8.0/SimulationParquet \
  --seed <campaign-harness-seed>
```

It compares adjacent safe-proxy win rates, renders the current target bands,
and flags increases as `INVERSION`. Inversions do not fail the command or
authorize tuning; missing or invalid evidence does fail so the report cannot
silently claim coverage it lacks.

Important reporting rule: the harness summary is still not the final source of truth. Use it to monitor the run, then read the exported artifacts before making a campaign tuning call.

Important behavior: since 2026-12-10 the harness simulates a fresh campaign run per game, the way
Unity sets up a Training-start player. It writes a campaign encounter file
(`TEMP/campaign-balance/<tag>.encounter.json`, schema `fungus-toast.campaign-encounter.v1`) and the
board's blocked tiles, and passes them as `--campaign-encounter` and `--blocked-tiles-file`.
`CampaignEncounterSetupProvider` then resolves each game from streams derived from its seed:

- **Lineup:** a pooled stage draws its AIs with Unity's run-seed formula
  (`CampaignController.BuildResolvedAiStrategyNames`), so every lineup the pool can field appears.
  The proxy is always player 0 and keeps that seat; starting spores are placed in shuffled order.
- **Start:** the human start comes from the stage's authored pool, or else from the Training window of
  `CampaignBoardStartingPositionCatalog`, with the same minimum-edge-distance rule Unity applies.
- **Mold:** the proxy's mold is drawn uniformly; the AIs take the remaining molds in ascending order
  (`PlayerMoldAssignmentService`).
- **Adaptations:** on stage index X the proxy has X drafted Adaptations (one per earlier win), each
  picked uniformly from 3 offers drawn from `CampaignDraftEligibility` with no Moldiness unlocks.
- **Board:** the baked mask, Stage 5's introductory rot, central rot variants and each stage's allowed
  nutrient patch types (`--allowed-nutrient-patch-types`) are all applied.

`--campaign-encounter` rejects options that would override what it resolves (explicit names, starting
Adaptations, starts, per-game lineups). Numbers from runs before 2026-12-10 used one fixed lineup, start,
mold and Adaptation set per stage and an unmasked board, and are not comparable.

The simulator also always grants every player its mold-matched starting
Adaptation before starting-spore placement. Explicit `--starting-adaptations` values are additions, not
replacements.

Use `--no-starting-adaptations` for controlled experiments that intentionally
require empty starting loadouts. It suppresses both the mold-matched baselines
and explicit `--starting-adaptations`; the resolved artifact records the toggle
and each player's realized empty loadout.

## Running Simulations

### Using the PowerShell Script (Recommended)
The PowerShell script automatically builds projects and launches simulations in new windows:
```powershell
# From FungusToast.Simulation directory:
cd FungusToast.Simulation
.\run_simulation.ps1 --games 100 --players 8

# Or from any directory using full path:
.\FungusToast.Simulation\run_simulation.ps1 --games 100 --players 8
```

### Direct dotnet run (Alternative)
```powershell
cd FungusToast.Simulation
dotnet run -- --games 100 --players 8
```

## Manual Execution (When Automated Tools Fail)

> **When to Use:** If automated execution via GitHub Copilot tools is hanging or failing, use this manual approach.

### For Humans in Visual Studio:

1. **Open Terminal in Visual Studio:**
   - Go to `View → Terminal` or press `Ctrl+`` (backtick)
   - Ensure you're using PowerShell (not Command Prompt)

2. **Navigate to Simulation Directory:**
   ```powershell
   cd FungusToast.Simulation
   ```

3. **Run Using PowerShell Script:**
   ```powershell
   .\run_simulation.ps1 --games 1 --players 8 --no-keyboard
   ```
   
   **Tip:** Add `--no-keyboard` for non-interactive runs to avoid accidental `Q`/`Escape` interruption.

4. **Direct dotnet run (if scripts fail):**
   ```powershell
   # Build projects first
   dotnet build "../FungusToast.Core/FungusToast.Core.csproj"
   dotnet build "FungusToast.Simulation.csproj"

   # Run simulation
   dotnet run -- --games 1 --players 8 --no-keyboard
   ```

## Automation-Safe Commands

Use these for CI/agents or unattended runs:

```powershell
# Fast non-interactive smoke test
dotnet run -- --games 1 --players 2 --width 40 --height 40 --no-keyboard

# Equivalent alias
dotnet run -- --games 1 --players 2 --width 40 --height 40 --non-interactive
```

### For AI Assistants:

Default workflow preference for this repository:

1. **Run the simulation for the user when asked.**
2. **Let the simulation run to completion unless the user asks to stop it or the run is clearly broken.** Long simulations are expected in this repository and may exceed normal task-duration guidance.
3. **Run analytics scripts for the user when asked.**
4. Fall back to manual user-run instructions only if tool/terminal execution is blocked.

### Default simulation-response rule

When the user asks for a simulation and provides any mix of details such as player count, board size, campaign level, lineup, or number of games, default to this workflow:

1. Choose the appropriate simulation entry point (`scripts/run_campaign_balance.py` for campaign validation, otherwise the normal simulation CLI).
2. Run the requested simulation in non-interactive mode when possible.
3. Do not interrupt the run merely because it is long.
4. Read the exported Parquet artifacts.
5. Use the repo-local analytics environment to generate the standard summaries.
6. Report the result using the standard per-player metrics:
   - `Win %`
   - `Avg Living Cells`
   - `Avg Dead Cells`
   - `Avg Toxins`

If the user asks for progress while the run is active, provide a brief status update, but do not treat the progress check as a reason to stop or restart the simulation.

When automated terminal execution fails:

1. **Inform the user** to run the simulation manually using the steps above
2. **Ask for the output file path** once the simulation completes
3. **Use a file-read tool** (for example `read_file`) to read and analyze simulation results
4. **Expected output path format:** `FungusToast.Simulation\bin\Debug\net8.0\SimulationOutput\Simulation_output_YYYY-MM-DDTHH-mm-ss.txt`

### Standard post-simulation analysis workflow

When the user asks for a simulation summary after a run, default to this workflow:

1. Read the Parquet export folder for the experiment.
2. Produce the per-player summary with `Win %`, `Avg Living Cells`, `Avg Dead Cells`, and `Avg Toxins`.
3. If the user asks about living-cell origins, also render the growth-source table using the required columns and sort order above.
4. Prefer the offline analytics helper when available so the summary can be generated quickly and consistently.
5. Do not give a final balance summary from partial terminal output if the Parquet/artifact-backed summary has not been checked yet.
6. If multiple Python environments exist, check the repo-local analytics environment before concluding that Parquet tooling is unavailable.
7. In this repo, prefer invoking the checked-in analytics venv directly (`FungusToast.Analytics/.venv`) instead of assuming a globally active `python` has the needed packages.
8. If artifact reading still fails after trying the repo-local analytics environment, explicitly report "validation blocked on artifact analysis" and stop short of a final tuning conclusion.

Recommended command:

```powershell
cd FungusToast.Analytics
.\.venv\Scripts\python.exe analyze_balance.py --run-folder "..\FungusToast.Simulation\bin\Debug\net8.0\SimulationParquet\<experiment-id>"
```

WSL/Linux equivalent:

```bash
cd FungusToast.Analytics
./.venv/bin/python analyze_balance.py --run-folder "../FungusToast.Simulation/bin/Debug/net8.0/SimulationParquet/<experiment-id>"
```

Fast default: if `post_simulation_player_summary.csv` already exists in the run folder, read it directly for the standard per-player result instead of recomputing the aggregation by hand. Re-run `analyze_balance.py` when the derived CSVs are missing or stale.

Standard analysis artifacts now include:

- `post_simulation_player_summary.csv`
- `growth_source_summary.csv`
- `balance_recommendations.md`

### Common Manual Execution Issues:

- **PowerShell Execution Policy:** If scripts won't run, try:
  ```powershell
  Set-ExecutionPolicy -ExecutionPolicy RemoteSigned -Scope CurrentUser
  ```
- **Build Errors:** Ensure both Core and Simulation projects build successfully before running
- **Path Issues:** Always run from the `FungusToast.Simulation` directory

## Simulation Scenarios

### Quick Testing (1 game)
```powershell
.\run_simulation.ps1 --games 1 --players 2
```

### Mutation Testing (focus on specific mutations)
```powershell
.\run_simulation.ps1 --games 10 --players 2
```

### Balance Testing (longer games)
```powershell
.\run_simulation.ps1 --games 50 --players 4
```

### Stress Testing (many games)
```powershell
.\run_simulation.ps1 --games 100 --players 2
```

### AI Strategy Testing
```powershell
.\run_simulation.ps1 --games 20 --players 3
```

### Board Size Testing
```powershell
# Test with smaller board
.\run_simulation.ps1 --games 10 --players 4 --width 50 --height 50

# Test with larger board
.\run_simulation.ps1 --games 10 --players 8 --width 150 --height 120

# Test with rectangular board
.\run_simulation.ps1 --games 5 --players 6 --width 200 --height 75
```

## Debugging Commands

### Check for Build Errors
```powershell
cd FungusToast.Core; dotnet build --verbosity normal
cd FungusToast.Simulation; dotnet build --verbosity normal
```

### Run with Custom Output Filename
```powershell
.\run_simulation.ps1 --games 1 --players 2 --output test_results.txt
```

### Check Simulation Output Files
```powershell
ls bin\Debug\net8.0\SimulationOutput\
```

### AI/Cursor File Access
After each simulation, the output file path is displayed in **two places**:

1. **PowerShell script output** (main console):
   ```
   No --output specified. Simulation will auto-generate a timestamped filename.
   ```
   OR
   ```
   Output will be written to: bin\Debug\net8.0\SimulationOutput\custom_filename.txt
   ```

2. **Simulation output** (in the simulation window):
   ```
   Simulation output redirected to: C:\Users\cogord\GitHub Repos\Fungus-Toast\FungusToast.Simulation\bin\Debug\net8.0\SimulationOutput\Simulation_output_2025-01-15T14-30-22.txt
   ```

**AI/Cursor can:**
- **Use the simulation path** - Copy the absolute path from the simulation window output
- **Find latest file** - If exact path isn't available:
  ```powershell
  Get-ChildItem "bin\Debug\net8.0\SimulationOutput\*.txt" | Sort-Object LastWriteTime -Descending | Select-Object -First 1
  ```

**Note**: Output files are **always created automatically** in `bin\Debug\net8.0\SimulationOutput\` with either:
- Auto-generated timestamped filenames: `Simulation_output_YYYY-MM-DDTHH-mm-ss.txt`
- Custom filenames when using `--output filename.txt`

## Command Line Options

The simulation supports the following command-line parameters:

| Parameter | Short | Description | Default |
|-----------|-------|-------------|---------|
| `--games` | `-g` | Number of games to play per matchup | 1 |
| `--players` | `-p` | Number of players/strategies to use | 8 |
| `--width` | `-w` | Board width (number of tiles) | 160 |
| `--height` | | Board height (number of tiles) | 160 |
| `--strategy-set` | `-s` | Strategy pool to sample from (`Proven`, `Testing`, `Mycovariants`, `Campaign`) | `Testing` |
| `--strategy-names` | | Explicit strategy names for single-run mode; overrides `--players` | Off |
| `--selection-policy` | | Strategy sampler (`RandomUnique`, `CoverageBalanced`, `StratifiedCycle`) | `CoverageBalanced` |
| `--player-counts` | | Batch strata list for players (CSV), e.g. `2,4,8` | Off |
| `--board-sizes` | | Batch strata list for board sizes (CSV), e.g. `80x80,160x160` | Off |
| `--strategy-sets` | | Batch strata list for strategy sets (CSV) | Off |
| `--seed` | | Base deterministic seed for strategy sampling and per-game seeds | 0 |
| `--rotate-slots` | | Rotate strategy-to-player slot assignment every game | Off |
| `--fixed-slots` | | Keep strategy-to-player slot assignment fixed | On |
| `--experiment-id` | | Export tag for analytics artifacts | Auto timestamp ID |
| `--parquet` | | Export canonical Parquet datasets | On |
| `--no-parquet` | | Disable Parquet export | Off |
| `--no-starting-adaptations` | | Disable all baseline and explicit starting Adaptations | Off |
| `--strategy-start-offset-overrides` | | Override strategy-owned starting-spore edge offsets as `Name=value` pairs | Off |
| `--output` | `-o` | Specify output filename (optional) | Auto-generated timestamp |
| `--no-keyboard` | | Disable keyboard interruption (`Q`/`Escape`) | Off |
| `--non-interactive` | | Alias for `--no-keyboard` | Off |
| `--help` | | Show help message | |

### Examples:
```powershell
# Run with defaults - creates auto-generated output file
dotnet run

# Run 10 games per matchup - creates auto-generated output file
dotnet run --games 10

# Run 4 players, 20 games each - creates auto-generated output file
dotnet run --players 4 --games 20

# Run 6 players, 15 games each (short form) - creates auto-generated output file
dotnet run -p 6 -g 15

# Run with custom board dimensions - creates auto-generated output file
dotnet run --width 50 --height 75

# Run 4 players on 200x100 board - creates auto-generated output file
dotnet run -w 200 -p 4

# Combine multiple options with custom output filename
dotnet run --width 150 --height 120 --players 6 --games 25 --output large_board_test.txt

# Deterministic proven strategy experiment with slot rotation and Parquet export
dotnet run --games 200 --players 8 --strategy-set Proven --seed 12345 --rotate-slots --experiment-id proven_seed12345 --no-keyboard

# Fixed explicit lineup for reproducible balance passes (single-run mode only)
# Note: explicit names are resolved only inside the selected --strategy-set; do not mix Proven/Testing/Campaign/Mycovariants names in one --strategy-names list.
# Current behavior: --fixed-slots also keeps starting-spore assignment fixed, so it is a true position test.
# For balance/fairness evaluation, prefer --rotate-slots. For true position studies, use --fixed-slots with an explicit lineup.
dotnet run --games 200 --strategy-set Proven --strategy-names StrategyA,StrategyB,StrategyC,StrategyD --seed 12345 --rotate-slots --experiment-id proven_fixed_lineup --no-keyboard

# Coverage-balanced testing run for statistically diverse strategy lineups
dotnet run --games 200 --players 8 --strategy-set Testing --selection-policy CoverageBalanced --seed 12345 --rotate-slots --experiment-id testing_cov_balanced --no-keyboard

# Best practice: keep the emitted manifest.json with analysis artifacts so lineup provenance stays attached to results

# Deterministic strategy cycle across strata
dotnet run --games 150 --player-counts 4,8 --board-sizes 120x120,160x160 --strategy-sets Testing --selection-policy StratifiedCycle --seed 12345 --experiment-id testing_cycle --no-keyboard

# Stratified batch run across player counts, board sizes, and strategy sets
dotnet run --games 50 --player-counts 2,4,8 --board-sizes 80x80,160x160 --strategy-sets Testing,Proven --seed 12345 --rotate-slots --experiment-id stratified_v1 --no-keyboard

# Non-interactive run for automation (ignores Q/Escape key interruption)
dotnet run --games 1 --players 2 --no-keyboard
```

## Parquet Analytics Export

When Parquet export is enabled, simulation writes analytics datasets to:

```
FungusToast.Simulation\bin\Debug\net8.0\SimulationParquet\<experiment-id>\
```

Files produced:

- `games.parquet`
- `players.parquet`
- `mutations.parquet`
- `mycovariants.parquet`
- `upgrade_events.parquet`
- `manifest.json`

These files are designed for downstream AI/statistical analysis in `FungusToast.Analytics`.

`manifest.json` is the canonical run-provenance record: it captures strategy set, selection policy, whether the lineup was sampled or explicitly provided, and the exact selected strategy lineup in order.

`upgrade_events.parquet` logs ordered mutation upgrades for each player with round, level change, mutation points before/after spend, and source (`manual`, `surge`, `auto`).

## Canonical Experiment Best Practices

Use this as the default process when a run is meant to support balance decisions or cross-revision comparisons.

For controlled diagnosis of a dominant strategy, including early mutation timing and mycovariant timing questions, use `DOMINANCE_DIAGNOSIS_WORKFLOW.md`.

- Prefer explicit `--strategy-names` for canonical comparison runs so lineup composition does not drift with roster edits.
- Treat sampled-roster runs (`--players` + `--strategy-set`) as exploratory unless you keep the emitted `manifest.json` and intentionally compare the same sampled lineup.
- Keep `--seed`, `--selection-policy`, slot policy (`--fixed-slots`/`--rotate-slots`), board size, player count, and strategy set fixed while comparing revisions.
- Always set an explicit `--experiment-id` for named experiments so downstream analysis folders are stable and easy to diff.
- Keep `manifest.json` with any exported CSV/Parquet analysis outputs; it is the authoritative roster provenance record.
- `--strategy-names` is resolved against exactly one `--strategy-set`. A named-lineup experiment cannot mix roster sets in the same run.
- If you need cross-set coverage, run separate experiments per set (for example `..._proven` and `..._testing`) instead of combining names from multiple rosters.

### Fairness-testing workflow (do this by default)

For starting-position fairness studies and other symmetry-sensitive simulation work:

- **Do not edit source files just to test a candidate layout.** Use simulation parameters instead.
- Use explicit lineups via `--strategy-names` so every slot gets the same AI (or another intentionally fixed lineup).
- For pure slot-fairness testing, disable asymmetry sources unless they are the subject of the test:
  - `--no-nutrient-patches`
  - `--no-mycovariants`
- Use `--starting-positions x1:y1,x2:y2,...` to test a candidate layout without changing `StartingSporeUtility`.
- Use `--strategy-start-offset-overrides "StrategyName=0"` to isolate a strategy-owned edge offset without editing its roster definition.
- Use `--fixed-slots` for true position studies; use `--rotate-slots` for general balance tests where slot bias should average out.
- Use explicit `--output` and `--experiment-id` values when comparing multiple candidates so each run can be traced unambiguously.
- For candidate bakeoffs, use a staged process:
  1. short screening runs (for example 20 games each)
  2. longer confirmation runs (for example 100 games) only for the best survivors
- Only promote a layout into the precomputed fast-path after it survives the longer clean validation.

## Starting Position Fairness Notes

`StartingSporeUtility` now exposes two relevant APIs:

- `GetStartingPositions(width, height, playerCount)` → returns the chosen start coordinates
- `GetStartingPositionAnalysis(width, height, playerCount)` → returns the geometric fairness analysis for those positions

The analysis includes, per slot:
- coordinate
- uncontested tile count
- early uncontested tile count (within ~10 tiles)
- tie tile count
- favor rank
- overall layout score

This is intended as a reusable difficulty/balance lever, especially for campaign tuning when certain slots should be intentionally favored or disadvantaged.

### Saved reference: 160x160, 8 players

Current chosen layout:
- P0 `(142,106)`
- P1 `(106,142)`
- P2 `(54,142)`
- P3 `(18,106)`
- P4 `(18,54)`
- P5 `(54,18)`
- P6 `(106,18)`
- P7 `(142,54)`

True-fixed identical-AI validation:
- Seed `20260323`: `16,10,10,14,9,13,14,14`
- Seed `20260324`: `10,9,16,8,13,16,14,14`

Compared to the previous layout, this reduced the observed slot-win range from `15` (`22..7`) to `7-8` (`16..9` and `16..8`) in the 160x160 / 8-player square tests.

### Precomputed fast-path layouts

To avoid expensive startup-time layout searches during normal gameplay, canonical square-board reference layouts are now stored for the most important player counts and scaled to the active board size at runtime.

Current fast-path behavior:
- `1` player: direct center placement (`boardWidth / 2`, `boardHeight / 2`)
- `2-8` players: use precomputed `160x160` reference coordinates, scaled to the target board size
- other player counts: fall back to the search-based layout generator

Current precomputed references:
- 2 players: `(128,80)`, `(32,80)`
- 3 players: `(141,80)`, `(50,133)`, `(50,27)`
- 4 players: `(128,128)`, `(32,128)`, `(32,32)`, `(128,32)`
- 5 players: `(114,104)`, `(67,120)`, `(38,80)`, `(67,40)`, `(114,56)`
- 6 players: `(136,95)`, `(92,126)`, `(37,123)`, `(24,65)`, `(68,34)`, `(123,37)`
- 7 players: `(139,94)`, `(106,135)`, `(54,135)`, `(21,94)`, `(32,42)`, `(80,19)`, `(128,42)`
- 8 players: `(142,106)`, `(106,142)`, `(54,142)`, `(18,106)`, `(18,54)`, `(54,18)`, `(106,18)`, `(142,54)`

Scaling note:
- These reference coordinates are scaled independently across width and height, then de-duplicated if rounding would collide positions on smaller boards.
- This means the game now starts from the intended slot geometry without recomputing an expensive search for player counts `2-8`.

### Saved reference: 160x160, 3 players

Selected current layout:
- P0 `(141,80)`
- P1 `(50,133)`
- P2 `(50,27)`

Clean identical-AI validation (`--fixed-slots --no-nutrient-patches --no-mycovariants`):
- Seed `20260327`: `33,35,32`

Observed win rates:
- P0 `33%`
- P1 `35%`
- P2 `32%`

Observed slot-win range: `3`.

This replaced the prior 3-player auto-selected layout, which had a clean 100-game result of `38,28,34` (range `10`).

### Saved reference: 160x160, 4 players

Selected symmetric square-board layout:
- P0 `(128,128)`
- P1 `(32,128)`
- P2 `(32,32)`
- P3 `(128,32)`

Assumption for square boards:
- For 4 players on a square board, a symmetric equidistant corner layout should be geometrically even enough that dedicated tuning is lower priority than 3/5/6/7-player cases.
- This layout is therefore treated as the canonical 4-player fast-path reference unless future simulation evidence shows a meaningful residual bias.

### Saved reference: 160x160, 5 players

Selected current layout:
- P0 `(114,104)`
- P1 `(67,120)`
- P2 `(38,80)`
- P3 `(67,40)`
- P4 `(114,56)`

Clean identical-AI validation (`--fixed-slots --no-nutrient-patches --no-mycovariants`):
- Seed `20260327`: `22,18,22,16,22`

Observed win rates:
- P0 `22%`
- P1 `18%`
- P2 `22%`
- P3 `16%`
- P4 `22%`

Observed slot-win range: `6`.

This replaced the prior 5-player auto-selected layout, which had a clean 100-game result of `22,15,27,14,22` (range `13`).

### Saved reference: 160x160, 6 players

Selected current layout:
- P0 `(136,95)`
- P1 `(92,126)`
- P2 `(37,123)`
- P3 `(24,65)`
- P4 `(68,34)`
- P5 `(123,37)`

Clean identical-AI validation (`--fixed-slots --no-nutrient-patches --no-mycovariants`):
- Seed `20260327`: `17,12,19,16,18,18`

Observed win rates:
- P0 `17%`
- P1 `12%`
- P2 `19%`
- P3 `16%`
- P4 `18%`
- P5 `18%`

Observed slot-win range: `7`.

This was the best-performing tested 6-player candidate among the 100-game clean confirmations run in this pass.

The search-based fallback remains in place for other player counts and for future tuning passes.

## Repeatability Notes

Current simulation entrypoints are mostly seed-driven:

- roster sampling uses the run seed (or derived stratum seed in batch mode),
- each game gets a deterministic per-game seed derived from the base seed plus game index,
- core simulation phases share that per-game `Random` instance through game setup, draft, growth, decay, and mutation processors.

Strict reproducibility note:

- `ParameterizedSpendingStrategy.GetShuffledCategories()` now uses the same seeded per-game `Random` instance as the rest of the simulation path, removing the prior `Guid.NewGuid()` fallback-ordering divergence.

Practical guidance: for the strongest apples-to-apples comparisons, still keep `--seed`, lineup/selection policy, slot policy, board size, and player count fixed when re-running.

In batch mode (`--player-counts` / `--board-sizes` / `--strategy-sets`), each stratum is exported to a separate folder with suffixes like:

- `<experiment-id>__p8_w160_h160_sTesting`

## Common Issues & Solutions

### PowerShell Syntax Issues
- Use `Start-Process` instead of `start` for opening new windows
- Use semicolons `;` instead of `&&` for command chaining
- Quote paths with spaces

### Build Issues
- The script automatically builds both `FungusToast.Core` and `FungusToast.Simulation`
- Check for missing using statements or namespace issues
- Verify all event handlers are properly subscribed

### Simulation Issues
- Check that mutation events are firing correctly
- Verify tracking context is recording events
- Ensure PlayerResult fields are populated from tracking context

### Automated Tool Failures
- **GitHub Copilot Terminal Issues:** If terminal execution hangs or fails, use manual execution
- **PowerShell Script Hanging:** Try the simplified scripts or direct `dotnet run`
- **Build Path Errors:** Ensure you're running from the correct directory (`FungusToast.Simulation`)

## Key Files for Debugging

### Core Game Logic
- `FungusToast.Core/Phases/MutationEffectProcessor.cs` - Mutation effects
- `FungusToast.Core/Board/GameBoard.cs` - Game events
- `FungusToast.Core/Events/` - Event definitions

### Simulation Tracking
- `FungusToast.Simulation/Models/SimulationTrackingContext*.cs` - tracking implementation partials
- `FungusToast.Simulation/Models/PlayerResult.cs` - result fields
- `FungusToast.Simulation/Models/GameResult.cs` - result population
- For the detailed partial-file map and effect-wiring checklist, see `second-level/SIMULATION_TRACKING_IMPLEMENTATION.md`

### Output Display
- `FungusToast.Simulation/Analysis/PlayerMutationUsageTracker.cs` - Effect display
- `FungusToast.Simulation/OutputManager.cs` - Output redirection

## Simulation Tracking Implementation Note

If you are adding new simulation-tracked gameplay effects, do not document the wiring pattern here.
Use [second-level/SIMULATION_TRACKING_IMPLEMENTATION.md](second-level/SIMULATION_TRACKING_IMPLEMENTATION.md) for the implementation checklist, `ISimulationObserver` guidance, and `SimulationTrackingContext` partial-file map.

## Notes for AI Assistant

- **Script Location**: The `run_simulation.ps1` script is in `FungusToast.Simulation` directory
- **Usage**: Run from `FungusToast.Simulation` directory or use full path from anywhere
- **Auto-builds**: Script automatically builds both Core and Simulation projects
- **New Window**: Simulation runs in separate PowerShell window for monitoring
- **Manual Fallback**: When automated execution fails, guide users to manual execution steps
- **Output files**: **Always generated automatically** - check simulation window output for exact filename
- **File location**: All output files are in `bin\Debug\net8.0\SimulationOutput\`
- **Filename format**: `Simulation_output_YYYY-MM-DDTHH-mm-ss.txt` (auto-generated) or custom name with `--output`
- **Latest file**: Use `Get-ChildItem` with `Sort-Object LastWriteTime -Descending` to find most recent output
- **Board dimensions**: Support for custom `--width` and `--height` parameters for testing different board sizes
