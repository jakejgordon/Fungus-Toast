using FungusToast.Core.AI;
using FungusToast.Core.Board;
using FungusToast.Core.Config;
using FungusToast.Core.Mutations;
using FungusToast.Simulation.Analysis;
using FungusToast.Simulation.Calibration;
using FungusToast.Simulation.Campaign;
using FungusToast.Simulation.Candidates;
using FungusToast.Simulation.Experiments;
using FungusToast.Simulation.Export;
using FungusToast.Simulation.Models;
using Parquet.Serialization;
using System.Text;

namespace FungusToast.Simulation
{
    class Program
    {
        private const int DefaultNumberOfSimulationGames = 1;
        private const int DefaultNumberOfPlayers = 8;
        private const int MaxSupportedPlayers = 8;

        private readonly record struct BoardSize(int Width, int Height);

        static void Main(string[] args)
        {
            if (Array.Exists(args, argument => string.Equals(argument, "--verify-calibration-replays", StringComparison.OrdinalIgnoreCase)))
            {
                RunCalibrationReplayVerification(args);
                return;
            }

            var snapshotPath = GetOptionValue(args, "--write-regression-snapshot");
            if (snapshotPath != null)
            {
                RunRegressionSnapshotCommand(args, snapshotPath);
                return;
            }

            var rosterBehaviorReportPath = GetOptionValue(args, "--write-roster-behavior-report");
            if (rosterBehaviorReportPath != null)
            {
                RunRosterBehaviorReportCommand(args, rosterBehaviorReportPath);
                return;
            }

            var directMatchArtifactPath = GetOptionValue(args, "--summarize-direct-match");
            if (directMatchArtifactPath != null)
            {
                RunDirectMatchSummaryCommand(directMatchArtifactPath);
                return;
            }

            var candidateGenerationPlanPath = GetOptionValue(args, "--generate-candidate-catalog");
            if (candidateGenerationPlanPath != null)
            {
                RunCandidateCatalogGenerationCommand(args, candidateGenerationPlanPath);
                return;
            }

            var compareIndex = Array.FindIndex(args, argument =>
                string.Equals(argument, "--compare-manifests", StringComparison.OrdinalIgnoreCase));
            if (compareIndex >= 0)
            {
                if (compareIndex + 2 >= args.Length)
                {
                    Console.Error.WriteLine("--compare-manifests requires control and treatment resolved-manifest paths.");
                    Environment.ExitCode = 1;
                    return;
                }

                try
                {
                    var allowedPaths = (GetOptionValue(args, "--allow-differences") ?? string.Empty)
                        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                    var comparison = ResolvedExperimentComparator.CompareFiles(
                        args[compareIndex + 1],
                        args[compareIndex + 2],
                        allowedPaths);
                    foreach (var difference in comparison.Differences)
                    {
                        Console.WriteLine($"[{(difference.IsAllowed ? "ALLOWED" : "UNEXPECTED")}] {difference.Path}: {difference.ControlValue} -> {difference.TreatmentValue}");
                    }
                    foreach (var unusedPath in comparison.UnusedAllowedPaths)
                        Console.WriteLine($"[UNUSED ALLOWANCE] {unusedPath}");
                    Console.WriteLine(comparison.IsClean
                        ? "Manifest comparison passed: only declared treatment differences are present."
                        : "Manifest comparison failed: contamination or unused treatment allowances detected.");
                    Environment.ExitCode = comparison.IsClean ? 0 : 1;
                }
                catch (Exception exception)
                {
                    Console.Error.WriteLine($"Manifest comparison failed: {exception.Message}");
                    Environment.ExitCode = 1;
                }
                return;
            }

            if (Array.Exists(args, argument =>
                string.Equals(argument, "--regenerate-examples", StringComparison.OrdinalIgnoreCase)))
            {
                try
                {
                    var examplesDirectory = GetOptionValue(args, "--examples-directory")
                        ?? ResolveExamplesDirectory();
                    foreach (var example in CandidateGenomeExamples.BuildAll())
                    {
                        var path = Path.Combine(examplesDirectory, example.FileName);
                        var changed = !File.Exists(path) || File.ReadAllText(path) != example.Json;
                        File.WriteAllText(path, example.Json);
                        Console.WriteLine($"{(changed ? "updated" : "unchanged")}: {path}");
                    }
                }
                catch (Exception exception)
                {
                    Console.Error.WriteLine($"Example regeneration failed: {exception.Message}");
                    Environment.ExitCode = 1;
                }
                return;
            }

            var replayManifestPath = GetOptionValue(args, "--replay-manifest");
            if (replayManifestPath != null)
            {
                // Replay validates/resolves the recorded lineup too; Generated is process-local.
                if (!TryLoadCandidateCatalog(args)) return;
                try
                {
                    ResolvedExperimentReplayRunner.Run(
                        replayManifestPath,
                        GetOptionValue(args, "--replay-experiment-id"));
                }
                catch (Exception exception)
                {
                    Console.Error.WriteLine($"Replay failed: {exception.Message}");
                    Environment.ExitCode = 1;
                }
                return;
            }

            // Generated candidates live only in the process that published them, so a catalog must
            // be loaded before any lineup is resolved - ParseCommandLineArguments resolves
            // --strategy-names against the registry as it parses.
            if (!TryLoadCandidateCatalog(args)) return;

            // Parse command-line arguments
            var config = ParseCommandLineArguments(args);
            if (config == null) return; // Help was displayed, exit early

            string experimentId = string.IsNullOrWhiteSpace(config.ExperimentId)
                ? $"exp_{DateTime.UtcNow:yyyyMMddTHHmmss}"
                : config.ExperimentId.Trim();

            var inputManifest = BuildInputExperimentManifest(config, experimentId);
            var manifestErrors = ExperimentManifestValidator.Validate(inputManifest);
            if (manifestErrors.Count > 0)
            {
                Console.WriteLine("Invalid experiment configuration:");
                foreach (var error in manifestErrors) Console.WriteLine($"  - {error}");
                return;
            }

            // Always set up output redirection - if no filename specified, OutputManager will generate one
            OutputManager? outputManager = null;
            outputManager = new OutputManager(config.OutputFileName);

            try
            {
                if (config.IsBatchMode)
                {
                    RunStratifiedBatch(config, inputManifest);
                }
                else
                {
                    RunSingleSimulation(config, inputManifest);
                }
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"Simulation failed: {exception.Message}");
                Environment.ExitCode = 1;
                return;
            }
            finally
            {
                outputManager?.Dispose();
            }
            Environment.Exit(0);
        }

        private static string? GetOptionValue(string[] args, string option)
        {
            for (var index = 0; index < args.Length; index++)
            {
                if (string.Equals(args[index], option, StringComparison.OrdinalIgnoreCase) && index + 1 < args.Length)
                    return args[index + 1];
            }
            return null;
        }

        private static IReadOnlyList<string> GetOptionValues(string[] args, string option)
        {
            var values = new List<string>();
            for (var index = 0; index + 1 < args.Length; index++)
            {
                if (string.Equals(args[index], option, StringComparison.OrdinalIgnoreCase))
                    values.Add(args[++index]);
            }
            return values;
        }

        private static void RunCandidateCatalogGenerationCommand(string[] args, string planPath)
        {
            try
            {
                var outputPath = GetOptionValue(args, "--write-candidate-catalog")
                    ?? throw new ArgumentException("--write-candidate-catalog is required with --generate-candidate-catalog.");
                var references = GetOptionValues(args, "--candidate-reference")
                    .Select(ParseCandidateReference)
                    .ToList();
                var plan = CandidateGenerationPlanJson.Deserialize(File.ReadAllText(planPath));
                var result = CandidateCatalogGeneration.Build(plan, references);

                var fullOutputPath = Path.GetFullPath(outputPath);
                var directory = Path.GetDirectoryName(fullOutputPath);
                if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
                File.WriteAllText(fullOutputPath, CandidateCatalogFileJson.Serialize(result.Catalog));
                Console.WriteLine(
                    $"Wrote candidate catalog: {fullOutputPath} ({result.Generation.Accepted.Count} accepted, {result.Generation.Rejected.Count} rejected).");
                foreach (var rejection in result.Generation.Rejected)
                    Console.WriteLine($"[REJECTED] {rejection.Operator}/{rejection.OperatorIndex}: {rejection.Reason} — {rejection.Detail}");
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"Candidate catalog generation failed: {exception.Message}");
                Environment.ExitCode = 1;
            }
        }

        private static CandidateCatalogReference ParseCandidateReference(string value)
        {
            var separator = value.IndexOf(':');
            if (separator <= 0 || separator == value.Length - 1
                || !Enum.TryParse<StrategySetEnum>(value[..separator], ignoreCase: true, out var strategySet))
            {
                throw new ArgumentException(
                    $"--candidate-reference must be StrategySet:strategy-name-or-id; received '{value}'.");
            }

            return new CandidateCatalogReference
            {
                StrategySet = strategySet,
                StrategyName = value[(separator + 1)..]
            };
        }

        private static void RunRegressionSnapshotCommand(string[] args, string snapshotPath)
        {
            try
            {
                var statePath = GetRequiredOptionValue(args, "--calibration-state");
                var exportRoot = GetRequiredOptionValue(args, "--calibration-export-root");
                var snapshotId = GetRequiredOptionValue(args, "--regression-snapshot-id");
                var state = CalibrationRunStateJson.Load(statePath);
                var snapshot = StrategyRegressionSnapshotBuilder.Build(
                    state, exportRoot, snapshotId, DateTime.UtcNow, out var warnings);

                var fullSnapshotPath = Path.GetFullPath(snapshotPath);
                Directory.CreateDirectory(Path.GetDirectoryName(fullSnapshotPath)!);
                File.WriteAllText(fullSnapshotPath, StrategyRegressionSnapshotJson.Serialize(snapshot));
                Console.WriteLine($"Wrote regression snapshot: {fullSnapshotPath}");
                foreach (var warning in warnings) Console.WriteLine($"[EVIDENCE GAP] {warning}");

                var baselinePath = GetOptionValue(args, "--regression-baseline-snapshot");
                if (baselinePath == null) return;

                var baseline = StrategyRegressionSnapshotJson.Deserialize(File.ReadAllText(baselinePath));
                var alerts = StrategyRegressionAlerts.Compare(baseline, snapshot);
                var reportPath = GetOptionValue(args, "--regression-report")
                    ?? Path.ChangeExtension(fullSnapshotPath, ".md");
                var fullReportPath = Path.GetFullPath(reportPath);
                Directory.CreateDirectory(Path.GetDirectoryName(fullReportPath)!);
                File.WriteAllText(fullReportPath, StrategyRegressionAlertReport.Render(baseline, snapshot, alerts));
                Console.WriteLine($"Wrote regression report: {fullReportPath} ({alerts.Count} alert(s))");
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"Regression snapshot failed: {exception.Message}");
                Environment.ExitCode = 1;
            }
        }

        private static void RunRosterBehaviorReportCommand(string[] args, string reportPath)
        {
            try
            {
                // Generated candidates exist only after their catalog is published. Load it before
                // resolving the requested set so P8 can screen a generated evaluation cast with
                // the same provenance-stamped behavior report used for authored rosters.
                if (!TryLoadCandidateCatalog(args)) return;

                var setText = GetOptionValue(args, "--behavior-strategy-set") ?? nameof(StrategySetEnum.Proven);
                if (!Enum.TryParse<StrategySetEnum>(setText, ignoreCase: true, out var strategySet))
                    throw new ArgumentException($"Invalid --behavior-strategy-set value '{setText}'.");

                // Enter through AIRoster so its static registration has completed before reading
                // the registry-backed definitions the report stamps for provenance.
                var strategies = AIRoster.GetStrategiesByFilter(strategySet, filter: null);
                if (strategies.Count == 0)
                    throw new InvalidOperationException($"Strategy set '{strategySet}' has no registered strategies.");

                var settings = new CandidateCharacterizationSettings();
                var profiles = RosterBehaviorComparison.ObserveProfiles(strategies, settings);
                var pairs = RosterBehaviorComparison.Compare(profiles);
                var report = RosterBehaviorReport.Render(
                    strategySet, profiles, pairs, settings, CodeIdentityResolver.Resolve());
                var fullReportPath = Path.GetFullPath(reportPath);
                var directory = Path.GetDirectoryName(fullReportPath);
                if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
                File.WriteAllText(fullReportPath, report);
                Console.WriteLine($"Wrote roster behavior report: {fullReportPath} ({profiles.Count} strategies, {pairs.Count} pairs).");
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"Roster behavior report failed: {exception.Message}");
                Environment.ExitCode = 1;
            }
        }

        private static void RunDirectMatchSummaryCommand(string artifactPath)
        {
            try
            {
                var playersPath = Path.Combine(Path.GetFullPath(artifactPath), "players.parquet");
                using var stream = File.OpenRead(playersPath);
                var rows = ParquetSerializer.DeserializeAsync<PlayerExportRow>(stream).GetAwaiter().GetResult();
                var summaries = DirectMatchSummary.Build(rows);
                if (summaries.Count != 2)
                    throw new InvalidOperationException($"Expected exactly two strategies, found {summaries.Count}.");

                Console.WriteLine("| Strategy | Games | Win credit | Win rate | Mean normalized board share |");
                Console.WriteLine("|---|---:|---:|---:|---:|");
                foreach (var summary in summaries)
                    Console.WriteLine($"| {summary.StrategyName} | {summary.Games} | {summary.WinCredit:0.0} | {summary.WinRate:P1} | {summary.MeanNormalizedBoardShare:0.000} |");
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"Direct-match summary failed: {exception.Message}");
                Environment.ExitCode = 1;
            }
        }

        private static void RunCalibrationReplayVerification(string[] args)
        {
            try
            {
                var state = CalibrationRunStateJson.Load(GetRequiredOptionValue(args, "--calibration-state"));
                var exportRoot = GetRequiredOptionValue(args, "--calibration-export-root");
                var results = CalibrationReplayVerifier.Verify(state, exportRoot, ResolvedExperimentReplayRunner.Run);
                Console.WriteLine($"Calibration replay verification finished: {results.Count(result => result.Passed)}/{results.Count} passed.");
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"Calibration replay verification failed: {exception.Message}");
                Environment.ExitCode = 1;
            }
        }

        private static string GetRequiredOptionValue(string[] args, string option)
            => GetOptionValue(args, option)
               ?? throw new ArgumentException($"{option} is required with --write-regression-snapshot.");

        /// <summary>
        /// Finds the checked-in examples directory by walking up from the working directory and
        /// then the binary location, mirroring how the commit resolver locates the repository.
        /// </summary>
        private static string ResolveExamplesDirectory()
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
            {
                var directory = new DirectoryInfo(start);
                while (directory != null)
                {
                    var candidate = Path.Combine(
                        directory.FullName,
                        CandidateGenomeExamples.ExamplesDirectoryRelativePath.Replace('/', Path.DirectorySeparatorChar));
                    if (Directory.Exists(candidate)) return candidate;
                    directory = directory.Parent;
                }
            }

            throw new InvalidOperationException(
                $"Could not locate '{CandidateGenomeExamples.ExamplesDirectoryRelativePath}' from the working directory "
                + "or the binary location. Pass --examples-directory <path> to set it explicitly.");
        }

        private static void RunSingleSimulation(SimulationConfig config, ExperimentManifest inputManifest)
        {
            var condition = inputManifest.Conditions.Single();
            var strategyRng = config.BaseSeed.HasValue ? new Random(config.BaseSeed.Value) : null;
            var filteredStrategyPool = AIRoster.GetStrategiesByFilter(config.StrategySet, config.StrategyFilter);
            // A per-game-lineup run measures a panel, so the panel is kept whole rather than being
            // truncated to the table: the lineup is drawn per game from everything available.
            var strategies = config.CampaignEncounter != null
                ? CampaignEncounterSetupProvider.GetPanel(config.CampaignEncounter, config.StrategySet)
                : config.ExplicitStrategyNames is { Count: > 0 }
                ? AIRoster.GetStrategiesByName(config.StrategySet, config.ExplicitStrategyNames, out _)
                : config.UsePerGameLineups
                    ? filteredStrategyPool
                    : SelectStrategies(
                        config.NumberOfPlayers,
                        config.StrategySet,
                        strategyRng,
                        config.StrategySelectionPolicy,
                        config.StrategyFilter,
                        cycleIndex: 0,
                        prefilteredStrategies: filteredStrategyPool);

            var perGameLineupSelector = config.UsePerGameLineups
                ? PerGameLineupSelector.Create(strategies, config.NumberOfPlayers)
                : null;
            var perGameSetupProvider = config.CampaignEncounter != null
                ? CampaignEncounterSetupProvider.Create(config.CampaignEncounter, config.StrategySet)
                : null;
            var playersPerGame = config.UsePerGameLineups || perGameSetupProvider != null ? config.NumberOfPlayers : strategies.Count;
            var runMetadata = BuildRunMetadata(
                config,
                inputManifest,
                condition,
                strategies,
                config.BoardWidth,
                config.BoardHeight,
                config.StrategySet,
                config.BaseSeed ?? 0);

            ExecuteWithRunState(config, runMetadata, () =>
                SimulationRunner.RunStandardSimulation(
                    playersPerGame,
                    config.NumberOfGames,
                    strategies,
                    config.BoardWidth,
                    config.BoardHeight,
                    enableKeyboardInterrupt: !config.DisableKeyboardInterrupt,
                    baseSeed: config.BaseSeed,
                    strategySet: config.StrategySet,
                    slotAssignmentPolicy: config.SlotAssignmentPolicy,
                    runMetadata: runMetadata,
                    exportParquet: config.ExportParquet,
                    enableNutrientPatches: config.EnableNutrientPatches,
                    enableIntroductoryRot: config.EnableIntroductoryRot,
                    enableQuarantineRot: config.EnableQuarantineRot,
                    enableCentralRot: config.EnableCentralRot,
                    enableMycovariantDraft: config.EnableMycovariantDraft,
                    permanentlyBlockedTileIds: config.PermanentlyBlockedTileIds,
                    startingPositionOverride: config.StartingPositionOverride,
                    startingAdaptationIds: config.StartingAdaptationIds,
                    preferredStartingPositionPoolsByPlayerId: config.PreferredStartingPositionPoolsByPlayerId,
                    runtimeBudgetSeconds: config.RuntimeBudgetSeconds,
                    enableStartingAdaptations: config.EnableStartingAdaptations,
                    strategyStartingSporeEdgeOffsetOverrides: config.StrategyStartingSporeEdgeOffsetOverrides,
                    perGameLineupSelector: perGameLineupSelector,
                    perGameSetupProvider: perGameSetupProvider,
                    allowedNutrientPatchTypes: config.AllowedNutrientPatchTypes,
                    maxParallelGames: config.MaxParallelGames));
        }

        private static void RunStratifiedBatch(SimulationConfig config, ExperimentManifest inputManifest)
        {
            string experimentId = inputManifest.ExperimentId;
            var playerCounts = config.PlayerCounts?.Count > 0
                ? config.PlayerCounts
                : new List<int> { config.NumberOfPlayers };
            var boardSizes = config.BoardSizes?.Count > 0
                ? config.BoardSizes
                : new List<BoardSize> { new(config.BoardWidth, config.BoardHeight) };
            var strategySets = config.StrategySets?.Count > 0
                ? config.StrategySets
                : new List<StrategySetEnum> { config.StrategySet };

            int totalStrata = playerCounts.Count * boardSizes.Count * strategySets.Count;
            int stratumIndex = 0;
            int failedStrata = 0;
            var experimentStart = DateTime.UtcNow;

            Console.WriteLine($"Starting stratified batch '{experimentId}' with {totalStrata} strata.");
            Console.WriteLine($"Per-stratum games: {config.NumberOfGames}");

            bool enableKeyboardInterrupt = !config.DisableKeyboardInterrupt;
            if (enableKeyboardInterrupt)
            {
                Console.WriteLine("Batch mode detected: keyboard interruption remains enabled. Use --no-keyboard for unattended runs.");
            }

            foreach (var players in playerCounts)
            {
                foreach (var board in boardSizes)
                {
                    foreach (var strategySet in strategySets)
                    {
                        stratumIndex++;
                        int stratumSeed = DeriveStratumSeed(config.BaseSeed ?? 0, players, board.Width, board.Height, strategySet);
                        var condition = inputManifest.Conditions.Single(candidate =>
                            candidate.PlayerCount == players &&
                            candidate.Board.Width == board.Width &&
                            candidate.Board.Height == board.Height &&
                            candidate.Strategies.StrategySet == strategySet);
                        var strategyRng = new Random(stratumSeed);
                        var filteredStrategyPool = AIRoster.GetStrategiesByFilter(strategySet, config.StrategyFilter);
                        var strategies = SelectStrategies(
                            players,
                            strategySet,
                            strategyRng,
                            config.StrategySelectionPolicy,
                            config.StrategyFilter,
                            cycleIndex: stratumIndex - 1,
                            prefilteredStrategies: filteredStrategyPool);
                        var runMetadata = BuildRunMetadata(
                            config,
                            inputManifest,
                            condition,
                            strategies,
                            board.Width,
                            board.Height,
                            strategySet,
                            stratumSeed);

                        Console.WriteLine();
                        Console.WriteLine($"=== Stratum {stratumIndex}/{totalStrata} ===");
                        Console.WriteLine($"Players={players}, Board={board.Width}x{board.Height}, StrategySet={strategySet}, Seed={stratumSeed}");

                        double remainingRuntimeSeconds = config.RuntimeBudgetSeconds - (DateTime.UtcNow - experimentStart).TotalSeconds;
                        if (remainingRuntimeSeconds <= 0)
                        {
                            Console.WriteLine("Total experiment runtime budget reached; remaining strata were not started.");
                            return;
                        }

                        try
                        {
                            ExecuteWithRunState(config, runMetadata, () =>
                                SimulationRunner.RunStandardSimulation(
                                    players,
                                    config.NumberOfGames,
                                    strategies,
                                    board.Width,
                                    board.Height,
                                    enableKeyboardInterrupt: enableKeyboardInterrupt,
                                    baseSeed: stratumSeed,
                                    strategySet: strategySet,
                                    slotAssignmentPolicy: config.SlotAssignmentPolicy,
                                    runMetadata: runMetadata,
                                    exportParquet: config.ExportParquet,
                                    enableNutrientPatches: config.EnableNutrientPatches,
                                    enableIntroductoryRot: config.EnableIntroductoryRot,
                                    enableQuarantineRot: config.EnableQuarantineRot,
                    enableCentralRot: config.EnableCentralRot,
                                    enableMycovariantDraft: config.EnableMycovariantDraft,
                                    permanentlyBlockedTileIds: config.PermanentlyBlockedTileIds,
                                    startingPositionOverride: config.StartingPositionOverride,
                                    startingAdaptationIds: config.StartingAdaptationIds,
                                    preferredStartingPositionPoolsByPlayerId: config.PreferredStartingPositionPoolsByPlayerId,
                                    runtimeBudgetSeconds: remainingRuntimeSeconds,
                                    enableStartingAdaptations: config.EnableStartingAdaptations,
                                    strategyStartingSporeEdgeOffsetOverrides: config.StrategyStartingSporeEdgeOffsetOverrides,
                                    maxParallelGames: config.MaxParallelGames));
                        }
                        catch (Exception exception)
                        {
                            failedStrata++;
                            Console.Error.WriteLine($"Stratum failed and was recorded for retry: {exception.Message}");
                        }
                    }
                }
            }

            Console.WriteLine();
            Console.WriteLine($"Batch complete. Export root hint: SimulationParquet/{experimentId}__*");
            if (failedStrata > 0)
                throw new InvalidOperationException($"{failedStrata} batch strata failed; rerun with --resume after resolving the cause.");
        }

        private static void ExecuteWithRunState(
            SimulationConfig config,
            SimulationRunMetadata metadata,
            Action execute)
        {
            if (!config.ExportParquet)
            {
                execute();
                return;
            }

            if (config.Resume && ExperimentRunStateStore.ShouldSkipCompleted(metadata))
            {
                Console.WriteLine($"Skipping completed matching condition: {metadata.ExperimentId}");
                return;
            }

            ExperimentRunStateStore.MarkRunning(metadata);
            try
            {
                execute();
            }
            catch (Exception exception)
            {
                ExperimentRunStateStore.MarkFailed(metadata, exception);
                throw;
            }
        }

        private static List<IMutationSpendingStrategy> SelectStrategies(
            int count,
            StrategySetEnum strategySet,
            Random? rng,
            StrategySelectionPolicy selectionPolicy,
            StrategyCatalogFilter? filter,
            int cycleIndex,
            IReadOnlyList<IMutationSpendingStrategy>? prefilteredStrategies = null)
        {
            if (filter == null || filter.IsEmpty)
            {
                var availableStrategies = prefilteredStrategies?.ToList()
                    ?? AIRoster.GetStrategiesByFilter(strategySet, new StrategyCatalogFilter());
                if (count > availableStrategies.Count)
                {
                    throw new InvalidOperationException(
                        $"Requested {count} strategies, but {strategySet} contains only {availableStrategies.Count}; " +
                        "simulation experiments do not synthesize fallback strategies.");
                }

                return selectionPolicy switch
                {
                    StrategySelectionPolicy.RandomUnique => availableStrategies.OrderBy(_ => rng?.Next() ?? Random.Shared.Next()).Take(count).ToList(),
                    StrategySelectionPolicy.CoverageBalanced => availableStrategies.OrderBy(_ => rng?.Next() ?? Random.Shared.Next()).Take(count).ToList(),
                    StrategySelectionPolicy.StratifiedCycle => availableStrategies.Skip(cycleIndex % availableStrategies.Count).Concat(availableStrategies.Take(cycleIndex % availableStrategies.Count)).Take(count).ToList(),
                    _ => availableStrategies.Take(count).ToList()
                };
            }

            var sourceStrategies = prefilteredStrategies?.ToList() ?? AIRoster.GetStrategiesByFilter(strategySet, filter);
            if (sourceStrategies.Count == 0)
            {
                throw new InvalidOperationException($"No strategies matched the requested filters for set {strategySet}.");
            }

            if (count > sourceStrategies.Count)
            {
                throw new InvalidOperationException($"Requested {count} strategies, but only {sourceStrategies.Count} matched the requested filters for set {strategySet}.");
            }

            return selectionPolicy switch
            {
                StrategySelectionPolicy.RandomUnique => sourceStrategies.OrderBy(_ => rng?.Next() ?? Random.Shared.Next()).Take(count).ToList(),
                StrategySelectionPolicy.CoverageBalanced => sourceStrategies.OrderBy(_ => rng?.Next() ?? Random.Shared.Next()).Take(count).ToList(),
                StrategySelectionPolicy.StratifiedCycle => sourceStrategies.Skip(cycleIndex % sourceStrategies.Count).Concat(sourceStrategies.Take(cycleIndex % sourceStrategies.Count)).Take(count).ToList(),
                _ => sourceStrategies.Take(count).ToList()
            };
        }

        private static SimulationRunMetadata BuildRunMetadata(
            SimulationConfig config,
            ExperimentManifest inputManifest,
            ExperimentCondition condition,
            IReadOnlyList<IMutationSpendingStrategy> selectedStrategies,
            int boardWidth,
            int boardHeight,
            StrategySetEnum strategySet,
            int baseSeed)
        {
            var metadata = new SimulationRunMetadata
            {
                ExperimentId = ExperimentArtifactId.Derive(
                    inputManifest.ExperimentId,
                    condition.ConditionId,
                    config.IsBatchMode),
                RunTimestampUtc = DateTime.UtcNow,
                StrategySet = strategySet,
                BaseSeed = baseSeed,
                SlotAssignmentPolicy = config.SlotAssignmentPolicy,
                StrategySelectionPolicy = config.StrategySelectionPolicy,
                StrategySelectionSource = config.ExplicitStrategyNames is { Count: > 0 }
                    ? StrategySelectionSource.ExplicitLineup
                    : StrategySelectionSource.Sampled,
                NumberOfPlayers = selectedStrategies.Count,
                NumberOfGamesRequested = config.NumberOfGames,
                BoardWidth = boardWidth,
                BoardHeight = boardHeight,
                InputSchemaVersion = inputManifest.SchemaVersion,
                Purpose = inputManifest.Purpose,
                TotalGameBudget = inputManifest.TotalGameBudget,
                RuntimeBudgetSeconds = inputManifest.RuntimeBudgetSeconds,
                Analysis = inputManifest.Analysis,
                Condition = condition,
                GameSeedSchedule = Enumerable.Range(0, config.NumberOfGames)
                    .Select(index => unchecked(baseSeed + index))
                    .ToList(),
                SelectedStrategies = selectedStrategies
                    .Select((strategy, index) =>
                    {
                        var definition = StrategyRegistry.GetDefinition(strategySet, strategy.StrategyName)
                            ?? throw new InvalidOperationException(
                                $"Strategy '{strategy.StrategyName}' is not registered in {strategySet}.");
                        var metadata = definition.Metadata;
                        return new SelectedStrategyMetadata
                        {
                            LineupOrder = index + 1,
                            StrategyName = strategy.StrategyName,
                            StrategyId = definition.StrategyId,
                            DefinitionFingerprint = definition.DefinitionFingerprint,
                            StrategyTheme = metadata.Archetype.ToString(),
                            StrategyStatus = metadata.Status.ToString(),
                            StrategyRole = metadata.Role.ToString(),
                            StrategyLifecycle = metadata.Lifecycle.ToString(),
                            IntendedBands = metadata.IntendedBands.Select(x => x.ToString()).ToList(),
                            StrategyPools = metadata.Pools.ToString(),
                            FavoredAgainst = metadata.FavoredAgainst.Select(FormatCounterTag).ToList(),
                            WeakAgainst = metadata.WeakAgainst.Select(FormatCounterTag).ToList(),
                            Notes = metadata.Notes,
                            Intent = metadata.Intent
                        };
                    })
                    .ToList()
            };
            var targetStrategyId = inputManifest.Analysis.Hypothesis?.TargetStrategyId;
            // A strategy-swap treatment declares both sides of the swap, and each arm contains only
            // its own side: the control arm runs the control strategy, the treatment arm runs the
            // target. Both arms carry the same hypothesis because the analyzer reads it from the
            // control manifest, so either declared identity satisfies this check.
            var controlStrategyId = inputManifest.Analysis.Hypothesis?.ControlStrategyId;
            var acceptableStrategyIds = new[] { targetStrategyId, controlStrategyId }
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .ToList();
            if (acceptableStrategyIds.Count > 0
                && metadata.SelectedStrategies.All(strategy => !acceptableStrategyIds.Contains(strategy.StrategyId, StringComparer.Ordinal)))
            {
                throw new InvalidOperationException(
                    $"Preregistered target strategy '{targetStrategyId}' is not present in the resolved lineup.");
            }
            return metadata;
        }

        private static string FormatCounterTag(CounterTag counterTag)
        {
            var target = counterTag.StrategyName
                ?? counterTag.Archetype?.ToString()
                ?? "Unknown";

            if (string.IsNullOrWhiteSpace(counterTag.Reason))
            {
                return target;
            }

            return $"{target}: {counterTag.Reason}";
        }

        private static int DeriveStratumSeed(int baseSeed, int players, int width, int height, StrategySetEnum strategySet)
        {
            unchecked
            {
                int seed = baseSeed;
                seed = (seed * 397) ^ players;
                seed = (seed * 397) ^ width;
                seed = (seed * 397) ^ height;
                seed = (seed * 397) ^ (int)strategySet;
                return seed;
            }
        }

        private static ExperimentManifest BuildInputExperimentManifest(SimulationConfig config, string experimentId)
        {
            var playerCounts = config.PlayerCounts?.Count > 0
                ? config.PlayerCounts
                : new List<int> { config.NumberOfPlayers };
            var boardSizes = config.BoardSizes?.Count > 0
                ? config.BoardSizes
                : new List<BoardSize> { new(config.BoardWidth, config.BoardHeight) };
            var strategySets = config.StrategySets?.Count > 0
                ? config.StrategySets
                : new List<StrategySetEnum> { config.StrategySet };
            var conditions = new List<ExperimentCondition>();

            foreach (var players in playerCounts)
            foreach (var board in boardSizes)
            foreach (var strategySet in strategySets)
            {
                conditions.Add(new ExperimentCondition
                {
                    ConditionId = $"p{players}.w{board.Width}.h{board.Height}.s.{strategySet.ToString().ToLowerInvariant()}",
                    PairingGroupId = config.PairingGroupId,
                    PlayerCount = players,
                    Board = new ExperimentBoard
                    {
                        Width = board.Width,
                        Height = board.Height,
                        GeometryId = config.PermanentlyBlockedTileIds is { Count: > 0 } ? "custom-mask" : "rectangle",
                        BlockedTileIds = config.PermanentlyBlockedTileIds?.OrderBy(id => id).ToList() ?? new List<int>()
                    },
                    Strategies = new ExperimentStrategySelection
                    {
                        StrategySet = strategySet,
                        SelectionPolicy = config.StrategySelectionPolicy,
                        ExplicitStrategyNames = config.ExplicitStrategyNames ?? new List<string>(),
                        Filter = new ExperimentStrategyFilter
                        {
                            Archetypes = config.StrategyFilter.Archetypes.ToList(),
                            Roles = config.StrategyFilter.Roles.ToList(),
                            Lifecycles = config.StrategyFilter.Lifecycles.ToList(),
                            IntendedBands = config.StrategyFilter.IntendedBands.ToList(),
                            CampaignDifficulties = config.StrategyFilter.CampaignDifficulties.ToList(),
                            Pools = config.StrategyFilter.Pools.ToList()
                        }
                    },
                    Systems = new ExperimentSystems
                    {
                        NutrientPatchesEnabled = config.EnableNutrientPatches,
                        IntroductoryRotEnabled = config.EnableIntroductoryRot,
                        QuarantineRotEnabled = config.EnableQuarantineRot,
                        CentralRotEnabled = config.EnableCentralRot,
                        MycovariantDraftEnabled = config.EnableMycovariantDraft,
                        StartingAdaptationsEnabled = config.EnableStartingAdaptations,
                        AllowedNutrientPatchTypes = config.AllowedNutrientPatchTypes,
                        StartingAdaptations = config.StartingAdaptationIds?
                            .Select((ids, slot) => new PlayerStartingAdaptations
                            {
                                PlayerSlot = slot,
                                AdaptationIds = ids
                            })
                            .ToList()
                            ?? new List<PlayerStartingAdaptations>()
                    },
                    Positioning = new ExperimentPositioning
                    {
                        ExactStartingPositions = config.StartingPositionOverride?
                            .Select(position => new BoardCoordinate { X = position.x, Y = position.y })
                            .ToList()
                            ?? new List<BoardCoordinate>(),
                        PreferredPositionPools = config.PreferredStartingPositionPoolsByPlayerId?
                            .OrderBy(entry => entry.Key)
                            .Select(entry => new PlayerStartingPositionPool
                            {
                                PlayerSlot = entry.Key,
                                Positions = entry.Value
                                    .Select(position => new BoardCoordinate { X = position.x, Y = position.y })
                                    .ToList()
                            })
                            .ToList() ?? new List<PlayerStartingPositionPool>(),
                        StrategyEdgeOffsetOverrides = config.StrategyStartingSporeEdgeOffsetOverrides?
                            .OrderBy(entry => entry.Key, StringComparer.Ordinal)
                            .Select(entry => new StrategyStartingSporeEdgeOffsetOverride
                            {
                                StrategyName = entry.Key,
                                EdgeOffset = entry.Value
                            })
                            .ToList() ?? new List<StrategyStartingSporeEdgeOffsetOverride>()
                    },
                    SlotAssignmentPolicy = config.SlotAssignmentPolicy,
                    CampaignEncounter = config.CampaignEncounter
                });
            }

            return new ExperimentManifest
            {
                SchemaVersion = ExperimentManifest.CurrentSchemaVersion,
                ExperimentId = experimentId,
                Purpose = config.ExperimentPurpose,
                GamesPerCondition = config.NumberOfGames,
                BaseSeed = config.BaseSeed ?? 0,
                TotalGameBudget = config.TotalGameBudget > 0
                    ? config.TotalGameBudget
                    : checked(config.NumberOfGames * conditions.Count),
                RuntimeBudgetSeconds = config.RuntimeBudgetSeconds,
                Analysis = BuildAnalysisPlan(config),
                Conditions = conditions
            };
        }

        /// <summary>
        /// Publishes a candidate catalog named by --candidate-catalog, if present. Returns false
        /// when loading failed, so the run stops instead of silently falling back to a lineup that
        /// happens to resolve.
        /// </summary>
        private static bool TryLoadCandidateCatalog(string[] args)
        {
            var index = Array.FindIndex(args, argument => string.Equals(argument, "--candidate-catalog", StringComparison.Ordinal));
            if (index < 0) return true;
            if (index + 1 >= args.Length || args[index + 1].StartsWith("-", StringComparison.Ordinal))
            {
                Console.Error.WriteLine("--candidate-catalog requires a path to a candidate catalog JSON file.");
                Environment.ExitCode = 1;
                return false;
            }

            var path = args[index + 1];
            try
            {
                var published = CandidateCatalogLoader.LoadAndPublish(path);
                Console.WriteLine($"Loaded candidate catalog '{path}' with {published.Count} generated entries.");
                return true;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"Failed to load candidate catalog '{path}': {exception.Message}");
                Environment.ExitCode = 1;
                return false;
            }
        }

        private static ExperimentAnalysisPlan BuildAnalysisPlan(SimulationConfig config)
        {
            ExperimentHypothesis? hypothesis = null;
            bool anyHypothesisField = !string.IsNullOrWhiteSpace(config.HypothesisId)
                || !string.IsNullOrWhiteSpace(config.TargetStrategyId)
                || config.PrimaryMetric.HasValue
                || config.HypothesisDirection.HasValue
                || config.HypothesisMargin.HasValue;
            bool allHypothesisFields = !string.IsNullOrWhiteSpace(config.HypothesisId)
                && !string.IsNullOrWhiteSpace(config.PairingGroupId)
                && !string.IsNullOrWhiteSpace(config.TargetStrategyId)
                && config.PrimaryMetric.HasValue
                && config.HypothesisDirection.HasValue
                && config.HypothesisMargin.HasValue;
            if (anyHypothesisField && !allHypothesisFields)
            {
                throw new InvalidOperationException(
                    "A preregistered hypothesis requires --hypothesis-id, --pairing-group-id, --target-strategy-id, --primary-metric, --direction, and --margin.");
            }
            if (allHypothesisFields)
            {
                hypothesis = new ExperimentHypothesis
                {
                    HypothesisId = config.HypothesisId,
                    PrimaryContextId = config.PairingGroupId,
                    TargetStrategyId = config.TargetStrategyId,
                    // Optional: only a strategy-swap treatment needs to name the control side.
                    ControlStrategyId = string.IsNullOrWhiteSpace(config.ControlStrategyId) ? null : config.ControlStrategyId,
                    PrimaryMetric = config.PrimaryMetric!.Value,
                    Estimand = ExperimentEstimand.PairedMeanDifference,
                    Direction = config.HypothesisDirection!.Value,
                    Margin = config.HypothesisMargin!.Value
                };
            }
            return new ExperimentAnalysisPlan
            {
                AnalysisVersion = config.AnalysisVersion,
                EvidenceStage = config.EvidenceStage,
                Hypothesis = hypothesis
            };
        }

        private static SimulationConfig? ParseCommandLineArguments(string[] args)
        {
            bool playersExplicitlySpecified = false;
            var config = new SimulationConfig
            {
                NumberOfGames = DefaultNumberOfSimulationGames,
                NumberOfPlayers = DefaultNumberOfPlayers,
                BoardWidth = GameBalance.BoardWidth,
                BoardHeight = GameBalance.BoardHeight,
                OutputFileName = "", // Default to empty string for auto-generated filename
                DisableKeyboardInterrupt = false,
                StrategySet = StrategySetEnum.Testing,
                BaseSeed = 0,
                SlotAssignmentPolicy = SlotAssignmentPolicy.Fixed,
                StrategySelectionPolicy = StrategySelectionPolicy.CoverageBalanced,
                ExportParquet = true,
                Resume = false,
                EnableNutrientPatches = true,
                EnableMycovariantDraft = true,
                EnableStartingAdaptations = true,
                StartingPositionOverride = null,
                ExperimentId = "",
                ExperimentPurpose = "CLI simulation run",
                PairingGroupId = "",
                TotalGameBudget = 0,
                RuntimeBudgetSeconds = 600,
                AnalysisVersion = "fungus-toast.analysis.v2",
                EvidenceStage = ExperimentEvidenceStage.Exploratory,
                PlayerCounts = null,
                BoardSizes = null,
                StrategySets = null,
                StrategyFilter = new StrategyCatalogFilter(),
                StartingAdaptationIds = null,
                PreferredStartingPositionPoolsByPlayerId = null,
                StrategyStartingSporeEdgeOffsetOverrides = null,
                PermanentlyBlockedTileIds = null
            };

            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i].ToLower())
                {
                    case "--games":
                    case "-g":
                        if (i + 1 < args.Length && int.TryParse(args[i + 1], out int games))
                        {
                            config.NumberOfGames = games;
                            i++; // Skip the next argument since we consumed it
                        }
                        break;
                    case "--players":
                    case "-p":
                        if (i + 1 < args.Length && int.TryParse(args[i + 1], out int players))
                        {
                            config.NumberOfPlayers = players;
                            playersExplicitlySpecified = true;
                            i++; // Skip the next argument since we consumed it
                        }
                        break;
                    case "--width":
                    case "-w":
                        if (i + 1 < args.Length && int.TryParse(args[i + 1], out int width))
                        {
                            config.BoardWidth = width;
                            i++; // Skip the next argument since we consumed it
                        }
                        break;
                    case "--height":
                    case "-h":
                        if (i + 1 < args.Length && int.TryParse(args[i + 1], out int height))
                        {
                            config.BoardHeight = height;
                            i++; // Skip the next argument since we consumed it
                        }
                        break;
                    case "--output":
                    case "-o":
                        if (i + 1 < args.Length && !args[i + 1].StartsWith("-"))
                        {
                            config.OutputFileName = args[i + 1];
                            i++; // Skip the next argument since we consumed it
                        }
                        break;
                    case "--help":
                        PrintUsage();
                        return null; // Return null to indicate help was displayed
                    case "--strategy-set":
                    case "-s":
                        if (i + 1 < args.Length)
                        {
                            var strategySetValue = args[i + 1];
                            if (!Enum.TryParse<StrategySetEnum>(strategySetValue, ignoreCase: true, out var parsedSet))
                            {
                                Console.WriteLine($"Invalid strategy set: {strategySetValue}");
                                Console.WriteLine($"Valid values: {string.Join(", ", Enum.GetNames(typeof(StrategySetEnum)))}");
                                return null;
                            }

                            config.StrategySet = parsedSet;
                            i++; // Skip the next argument since we consumed it
                        }
                        break;
                    case "--strategy-names":
                    case "--strategies":
                        if (i + 1 < args.Length)
                        {
                            var parsedNames = ParseCsvStrings(args[i + 1]);
                            if (parsedNames.Count == 0)
                            {
                                Console.WriteLine($"Invalid --strategy-names value: {args[i + 1]}");
                                return null;
                            }

                            if (parsedNames.Count > MaxSupportedPlayers)
                            {
                                Console.WriteLine($"--strategy-names contains {parsedNames.Count} entries, exceeding max supported players ({MaxSupportedPlayers}).");
                                return null;
                            }

                            config.ExplicitStrategyNames = parsedNames;
                            i++;
                        }
                        break;
                    case "--player-counts":
                        if (i + 1 < args.Length)
                        {
                            var parsed = ParseCsvIntegers(args[i + 1]);
                            if (parsed.Count == 0)
                            {
                                Console.WriteLine($"Invalid --player-counts value: {args[i + 1]}");
                                return null;
                            }

                            config.PlayerCounts = parsed;
                            i++;
                        }
                        break;
                    case "--board-sizes":
                        if (i + 1 < args.Length)
                        {
                            var parsed = ParseBoardSizes(args[i + 1]);
                            if (parsed.Count == 0)
                            {
                                Console.WriteLine($"Invalid --board-sizes value: {args[i + 1]}");
                                Console.WriteLine("Expected format: 80x80,160x160");
                                return null;
                            }

                            config.BoardSizes = parsed;
                            i++;
                        }
                        break;
                    case "--strategy-sets":
                        if (i + 1 < args.Length)
                        {
                            var parsed = ParseStrategySets(args[i + 1]);
                            if (parsed.Count == 0)
                            {
                                Console.WriteLine($"Invalid --strategy-sets value: {args[i + 1]}");
                                Console.WriteLine($"Valid values: {string.Join(", ", Enum.GetNames(typeof(StrategySetEnum)))}");
                                return null;
                            }

                            config.StrategySets = parsed;
                            i++;
                        }
                        break;
                    case "--archetypes":
                        if (i + 1 < args.Length)
                        {
                            var parsed = ParseCsvEnums<StrategyArchetype>(args[i + 1]);
                            if (parsed.Count == 0)
                            {
                                Console.WriteLine($"Invalid --archetypes value: {args[i + 1]}");
                                Console.WriteLine($"Valid values: {string.Join(", ", Enum.GetNames(typeof(StrategyArchetype)))}");
                                return null;
                            }

                            config.StrategyFilter.Archetypes = parsed;
                            i++;
                        }
                        break;
                    case "--power-tiers":
                        Console.WriteLine("--power-tiers is retired; use --intended-bands, which matches each strategy's authored intended band.");
                        return null;
                    case "--roles":
                        if (i + 1 < args.Length)
                        {
                            var parsed = ParseCsvEnums<StrategyRole>(args[i + 1]);
                            if (parsed.Count == 0)
                            {
                                Console.WriteLine($"Invalid --roles value: {args[i + 1]}");
                                Console.WriteLine($"Valid values: {string.Join(", ", Enum.GetNames(typeof(StrategyRole)))}");
                                return null;
                            }

                            config.StrategyFilter.Roles = parsed;
                            i++;
                        }
                        break;
                    case "--lifecycles":
                        if (i + 1 < args.Length)
                        {
                            var parsed = ParseCsvEnums<StrategyLifecycle>(args[i + 1]);
                            if (parsed.Count == 0)
                            {
                                Console.WriteLine($"Invalid --lifecycles value: {args[i + 1]}");
                                Console.WriteLine($"Valid values: {string.Join(", ", Enum.GetNames(typeof(StrategyLifecycle)))}");
                                return null;
                            }

                            config.StrategyFilter.Lifecycles = parsed;
                            i++;
                        }
                        break;
                    case "--intended-bands":
                    case "--difficulty-bands":
                        if (i + 1 < args.Length)
                        {
                            var parsed = ParseCsvEnums<DifficultyBand>(args[i + 1]);
                            if (parsed.Count == 0)
                            {
                                Console.WriteLine($"Invalid {args[i]} value: {args[i + 1]}");
                                Console.WriteLine($"Valid values: {string.Join(", ", Enum.GetNames(typeof(DifficultyBand)))}");
                                return null;
                            }

                            config.StrategyFilter.IntendedBands = parsed;
                            i++;
                        }
                        break;
                    case "--pools":
                        if (i + 1 < args.Length)
                        {
                            var parsed = ParseCsvEnums<StrategyPool>(args[i + 1]);
                            if (parsed.Count == 0)
                            {
                                Console.WriteLine($"Invalid --pools value: {args[i + 1]}");
                                Console.WriteLine($"Valid values: {string.Join(", ", Enum.GetNames(typeof(StrategyPool)).Where(n => n != nameof(StrategyPool.None)))}");
                                return null;
                            }

                            config.StrategyFilter.Pools = parsed;
                            i++;
                        }
                        break;
                    case "--seed":
                        if (i + 1 < args.Length && int.TryParse(args[i + 1], out int baseSeed))
                        {
                            config.BaseSeed = baseSeed;
                            i++; // Skip the next argument since we consumed it
                        }
                        break;
                    case "--selection-policy":
                    case "--strategy-selection":
                        if (i + 1 < args.Length)
                        {
                            if (!Enum.TryParse<StrategySelectionPolicy>(args[i + 1], ignoreCase: true, out var selectionPolicy))
                            {
                                Console.WriteLine($"Invalid selection policy: {args[i + 1]}");
                                Console.WriteLine($"Valid values: {string.Join(", ", Enum.GetNames(typeof(StrategySelectionPolicy)))}");
                                return null;
                            }

                            config.StrategySelectionPolicy = selectionPolicy;
                            i++;
                        }
                        break;
                    case "--experiment-id":
                        if (i + 1 < args.Length && !args[i + 1].StartsWith("-"))
                        {
                            config.ExperimentId = args[i + 1];
                            i++;
                        }
                        break;
                    case "--purpose":
                        if (i + 1 < args.Length && !args[i + 1].StartsWith("-"))
                        {
                            config.ExperimentPurpose = args[i + 1].Trim();
                            i++;
                        }
                        break;
                    case "--pairing-group-id":
                        if (i + 1 < args.Length && !args[i + 1].StartsWith("-"))
                        {
                            config.PairingGroupId = args[i + 1].Trim();
                            i++;
                        }
                        break;
                    case "--total-game-budget":
                        if (i + 1 < args.Length && int.TryParse(args[i + 1], out int totalGameBudget))
                        {
                            config.TotalGameBudget = totalGameBudget;
                            i++;
                        }
                        break;
                    case "--runtime-budget-seconds":
                        if (i + 1 < args.Length && double.TryParse(args[i + 1], out double runtimeBudgetSeconds))
                        {
                            config.RuntimeBudgetSeconds = runtimeBudgetSeconds;
                            i++;
                        }
                        break;
                    case "--analysis-version":
                        if (i + 1 < args.Length && !args[i + 1].StartsWith("-"))
                        {
                            config.AnalysisVersion = args[i + 1].Trim();
                            i++;
                        }
                        break;
                    case "--evidence-stage":
                        if (i + 1 < args.Length && Enum.TryParse<ExperimentEvidenceStage>(args[i + 1], true, out var evidenceStage))
                        {
                            config.EvidenceStage = evidenceStage;
                            i++;
                        }
                        break;
                    case "--hypothesis-id":
                        if (i + 1 < args.Length && !args[i + 1].StartsWith("-"))
                        {
                            config.HypothesisId = args[i + 1].Trim();
                            i++;
                        }
                        break;
                    case "--target-strategy-id":
                        if (i + 1 < args.Length && !args[i + 1].StartsWith("-"))
                        {
                            config.TargetStrategyId = args[i + 1].Trim();
                            i++;
                        }
                        break;
                    case "--per-game-lineups":
                        config.UsePerGameLineups = true;
                        break;
                    case "--control-strategy-id":
                        if (i + 1 < args.Length && !args[i + 1].StartsWith("-"))
                        {
                            config.ControlStrategyId = args[i + 1].Trim();
                            i++;
                        }
                        break;
                    case "--primary-metric":
                        if (i + 1 < args.Length && Enum.TryParse<ExperimentPrimaryMetric>(args[i + 1], true, out var primaryMetric))
                        {
                            config.PrimaryMetric = primaryMetric;
                            i++;
                        }
                        break;
                    case "--direction":
                        if (i + 1 < args.Length && Enum.TryParse<ExperimentDirection>(args[i + 1], true, out var direction))
                        {
                            config.HypothesisDirection = direction;
                            i++;
                        }
                        break;
                    case "--margin":
                        if (i + 1 < args.Length && double.TryParse(args[i + 1], out double margin))
                        {
                            config.HypothesisMargin = margin;
                            i++;
                        }
                        break;
                    case "--no-keyboard":
                    case "--non-interactive":
                        config.DisableKeyboardInterrupt = true;
                        break;
                    case "--parquet":
                        config.ExportParquet = true;
                        break;
                    case "--no-parquet":
                        config.ExportParquet = false;
                        break;
                    case "--resume":
                        config.Resume = true;
                        break;
                    case "--central-rot":
                        config.EnableCentralRot = true;
                        break;
                    case "--quarantine-rot":
                        config.EnableQuarantineRot = true;
                        break;
                    case "--introductory-rot":
                        config.EnableIntroductoryRot = true;
                        break;
                    case "--no-nutrient-patches":
                    case "--disable-nutrient-patches":
                        config.EnableNutrientPatches = false;
                        break;
                    case "--no-mycovariants":
                    case "--disable-mycovariants":
                    case "--no-mycovariant-draft":
                        config.EnableMycovariantDraft = false;
                        break;
                    case "--no-starting-adaptations":
                    case "--disable-starting-adaptations":
                        config.EnableStartingAdaptations = false;
                        break;
                    case "--starting-positions":
                        if (i + 1 < args.Length)
                        {
                            var parsed = ParseStartingPositions(args[i + 1]);
                            if (parsed.Count == 0)
                            {
                                Console.WriteLine($"Invalid --starting-positions value: {args[i + 1]}");
                                Console.WriteLine("Expected format: x1:y1,x2:y2,...");
                                return null;
                            }

                            config.StartingPositionOverride = parsed;
                            i++;
                        }
                        break;
                    case "--rotate-slots":
                        config.SlotAssignmentPolicy = SlotAssignmentPolicy.RotateByGame;
                        break;
                    case "--fixed-slots":
                        config.SlotAssignmentPolicy = SlotAssignmentPolicy.Fixed;
                        break;
                    case "--starting-adaptations":
                        if (i + 1 < args.Length)
                        {
                            var slotGroups = args[i + 1].Split('|');
                            var adaptationIds = new List<List<string>>();
                            foreach (var group in slotGroups)
                            {
                                var ids = group.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                                    .ToList();
                                adaptationIds.Add(ids);
                            }
                            config.StartingAdaptationIds = adaptationIds;
                            i++;
                        }
                        break;
                    case "--preferred-starting-position-pools":
                        if (i + 1 < args.Length)
                        {
                            var parsed = ParsePreferredStartingPositionPools(args[i + 1]);
                            if (parsed == null)
                            {
                                Console.WriteLine($"Invalid --preferred-starting-position-pools value: {args[i + 1]}");
                                Console.WriteLine("Expected format: playerId=x:y;x:y,playerId=x:y");
                                return null;
                            }

                            config.PreferredStartingPositionPoolsByPlayerId = parsed;
                            i++;
                        }
                        break;
                    case "--strategy-start-offset-overrides":
                        if (i + 1 < args.Length)
                        {
                            var parsed = ParseStrategyStartingSporeEdgeOffsetOverrides(args[i + 1]);
                            if (parsed == null)
                            {
                                Console.WriteLine($"Invalid --strategy-start-offset-overrides value: {args[i + 1]}");
                                Console.WriteLine("Expected format: StrategyName=offset,OtherStrategy=offset");
                                return null;
                            }

                            config.StrategyStartingSporeEdgeOffsetOverrides = parsed;
                            i++;
                        }
                        break;
                    case "--blocked-tiles-file":
                        if (i + 1 < args.Length)
                        {
                            var parsed = ParseBlockedTileIdsFile(args[i + 1]);
                            if (parsed == null)
                            {
                                Console.WriteLine($"Invalid --blocked-tiles-file value: {args[i + 1]}");
                                Console.WriteLine("Expected a readable text file containing tile ids separated by commas, spaces, or newlines.");
                                return null;
                            }

                            config.PermanentlyBlockedTileIds = parsed;
                            i++;
                        }
                        break;
                    case "--campaign-encounter":
                        if (i + 1 < args.Length)
                        {
                            try
                            {
                                config.CampaignEncounter = CampaignEncounterSpec.Load(args[i + 1]);
                            }
                            catch (Exception exception) when (exception is IOException or InvalidOperationException or System.Text.Json.JsonException or UnauthorizedAccessException)
                            {
                                Console.WriteLine($"Invalid --campaign-encounter value: {args[i + 1]} ({exception.Message})");
                                return null;
                            }

                            i++;
                        }
                        break;
                    case "--parallel":
                        if (i + 1 < args.Length && int.TryParse(args[i + 1], out int maxParallelGames) && maxParallelGames >= 1)
                        {
                            config.MaxParallelGames = maxParallelGames;
                            i++;
                        }
                        else
                        {
                            Console.WriteLine("Invalid --parallel value (expected a whole number of 1 or more)");
                            return null;
                        }
                        break;
                    case "--allowed-nutrient-patch-types":
                        if (i + 1 < args.Length)
                        {
                            var types = ParseCsvIntegers(args[i + 1]);
                            if (types.Count == 0 || types.Any(type => !Enum.IsDefined(typeof(NutrientPatchType), type)))
                            {
                                Console.WriteLine($"Invalid --allowed-nutrient-patch-types value: {args[i + 1]} (expected numeric NutrientPatchType values, e.g. 1,2)");
                                return null;
                            }

                            config.AllowedNutrientPatchTypes = types.Select(type => (NutrientPatchType)type).OrderBy(type => type).ToList();
                            i++;
                        }
                        break;
                }
            }

            if (config.CampaignEncounter != null)
            {
                var conflicts = new List<string>();
                if (config.IsBatchMode) conflicts.Add("batch lists");
                if (config.ExplicitStrategyNames is { Count: > 0 }) conflicts.Add("--strategy-names");
                if (config.StartingAdaptationIds is { Count: > 0 }) conflicts.Add("--starting-adaptations");
                if (config.StartingPositionOverride is { Count: > 0 }) conflicts.Add("--starting-positions");
                if (config.PreferredStartingPositionPoolsByPlayerId is { Count: > 0 }) conflicts.Add("--preferred-starting-position-pools");
                if (config.UsePerGameLineups) conflicts.Add("--per-game-lineups");
                if (config.EnableQuarantineRot) conflicts.Add("--quarantine-rot");
                if (config.StrategySet != StrategySetEnum.Campaign) conflicts.Add("a strategy set other than Campaign");
                if (conflicts.Count > 0)
                {
                    Console.WriteLine($"--campaign-encounter sets the lineup, Adaptations and starts per game; it cannot be combined with {string.Join(", ", conflicts)}.");
                    return null;
                }

                try
                {
                    CampaignEncounterSetupProvider.Validate(config.CampaignEncounter, config.StrategySet);
                }
                catch (ArgumentException exception)
                {
                    Console.WriteLine($"Invalid campaign encounter: {exception.Message}");
                    return null;
                }

                config.NumberOfPlayers = CampaignEncounterSetupProvider.GetPlayerCount(config.CampaignEncounter);
            }

            if (config.NumberOfPlayers > MaxSupportedPlayers)
            {
                Console.WriteLine($"Requested players ({config.NumberOfPlayers}) exceeds supported maximum ({MaxSupportedPlayers}).");
                return null;
            }

            if (config.PlayerCounts != null && config.PlayerCounts.Count > 0)
            {
                var unsupported = config.PlayerCounts.Where(v => v > MaxSupportedPlayers).ToList();
                if (unsupported.Count > 0)
                {
                    Console.WriteLine($"--player-counts entries exceed supported maximum ({MaxSupportedPlayers}): {string.Join(", ", unsupported)}.");
                    return null;
                }
            }

            if (config.ExplicitStrategyNames is { Count: > 0 })
            {
                if (config.IsBatchMode)
                {
                    Console.WriteLine("--strategy-names is currently supported only for single-run mode (not with --player-counts/--board-sizes/--strategy-sets).");
                    return null;
                }

                var selectedByName = AIRoster.GetStrategiesByName(config.StrategySet, config.ExplicitStrategyNames, out var missingNames);
                if (missingNames.Count > 0)
                {
                    var availableNames = AIRoster.GetStrategyProfiles(config.StrategySet)
                        .Select(p => p.StrategyName)
                        .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                        .ToList();
                    Console.WriteLine($"Unknown strategy name(s) for set {config.StrategySet}: {string.Join(", ", missingNames)}");
                    Console.WriteLine($"Available strategies: {string.Join(", ", availableNames)}");
                    return null;
                }

                if (selectedByName.Count == 0)
                {
                    Console.WriteLine("No valid strategy names were provided.");
                    return null;
                }

                if (playersExplicitlySpecified && config.NumberOfPlayers != selectedByName.Count)
                {
                    Console.WriteLine($"Overriding --players with explicit strategy count: {selectedByName.Count}");
                }

                config.NumberOfPlayers = selectedByName.Count;
            }

            if (config.StartingPositionOverride is { Count: > 0 } && config.StartingPositionOverride.Count != config.NumberOfPlayers)
            {
                Console.WriteLine($"--starting-positions count ({config.StartingPositionOverride.Count}) must match player count ({config.NumberOfPlayers}).");
                return null;
            }

            if (config.PreferredStartingPositionPoolsByPlayerId is { Count: > 0 })
            {
                foreach (var playerId in config.PreferredStartingPositionPoolsByPlayerId.Keys)
                {
                    if (playerId < 0 || playerId >= config.NumberOfPlayers)
                    {
                        Console.WriteLine($"--preferred-starting-position-pools contains out-of-range player id {playerId} for player count {config.NumberOfPlayers}.");
                        return null;
                    }
                }
            }

            if ((config.StrategyFilter?.IsEmpty ?? true) == false)
            {
                var filteredStrategies = AIRoster.GetStrategiesByFilter(config.StrategySet, config.StrategyFilter);
                if (filteredStrategies.Count == 0)
                {
                    Console.WriteLine($"No strategies matched the requested filters for set {config.StrategySet}.");
                    return null;
                }

                if (config.NumberOfPlayers > filteredStrategies.Count)
                {
                    Console.WriteLine($"Requested {config.NumberOfPlayers} players, but only {filteredStrategies.Count} strategies matched the requested filters for set {config.StrategySet}.");
                    return null;
                }
            }

            if (config.Resume && !config.ExportParquet)
            {
                Console.WriteLine("--resume requires Parquet artifact export; remove --no-parquet.");
                return null;
            }

            return config;
        }

        private static void PrintUsage()
        {
            Console.WriteLine("FungusToast Simulation Runner");
            Console.WriteLine();
            Console.WriteLine("Usage: dotnet run [options]");
            Console.WriteLine();
            Console.WriteLine("Options:");
            Console.WriteLine($"  -g, --games <number>     Games per condition (default: {DefaultNumberOfSimulationGames}, max: {ExperimentManifest.MaximumGamesPerCondition})");
            Console.WriteLine($"  -p, --players <number>   Number of players/strategies to use (default: {DefaultNumberOfPlayers}, max: {MaxSupportedPlayers})");
            Console.WriteLine($"  -w, --width <number>     Board width (default: {GameBalance.BoardWidth})");
            Console.WriteLine($"  --height <number>        Board height (default: {GameBalance.BoardHeight})");
            Console.WriteLine("  -s, --strategy-set <set> Strategy set: Proven, Testing, Mycovariants, Campaign (default: Testing)");
            Console.WriteLine("  --player-counts <csv>    Batch mode list, e.g. 2,4,8");
            Console.WriteLine("  --board-sizes <csv>      Batch mode list, e.g. 80x80,160x160");
            Console.WriteLine("  --strategy-sets <csv>    Batch mode list, e.g. Testing,Proven,Mycovariants");
            Console.WriteLine("  --strategy-names <csv>   Explicit strategy names for single-run mode (overrides --players)");
            Console.WriteLine("  --archetypes <csv>       Filter roster by archetype metadata");
            Console.WriteLine("  --roles <csv>            Filter roster by role metadata");
            Console.WriteLine("  --lifecycles <csv>       Filter roster by lifecycle metadata");
            Console.WriteLine("  --intended-bands <csv>   Filter roster by authored intended band (alias: --difficulty-bands)");
            Console.WriteLine("  --pools <csv>            Filter roster by pool metadata");
            Console.WriteLine("  --seed <number>          Base seed for deterministic strategy/order/game seeds (default: 0)");
            Console.WriteLine("  --selection-policy <p>   Strategy sampler: RandomUnique, CoverageBalanced, StratifiedCycle (default: CoverageBalanced)");
            Console.WriteLine("  --experiment-id <id>     Identifier for this run's analytics artifacts");
            Console.WriteLine("  --purpose <text>         Human-readable reason for the experiment");
            Console.WriteLine("  --pairing-group-id <id> Shared ID for control/treatment runs using the same game/seat schedule");
            Console.WriteLine("  --total-game-budget <n> Maximum games across all generated conditions (default: exact requested total)");
            Console.WriteLine("  --runtime-budget-seconds <n> Runtime budget recorded for the experiment (default: 600)");
            Console.WriteLine("  --analysis-version <id> Analysis implementation contract (default: fungus-toast.analysis.v2)");
            Console.WriteLine("  --evidence-stage <s>    Exploratory, Smoke, Calibration, Comparison, or Holdout");
            Console.WriteLine("  --hypothesis-id <id>    Preregistered hypothesis ID (requires all hypothesis options)");
            Console.WriteLine("  --target-strategy-id <id> Stable strategy ID for the primary estimand");
            Console.WriteLine("  --primary-metric <m>    NormalizedBoardShare, NormalizedRank, or WinCredit");
            Console.WriteLine("  --direction <d>         Increase, Decrease, or NonInferiority");
            Console.WriteLine("  --margin <n>            Non-negative preregistered difference margin");
            Console.WriteLine("  --replay-manifest <path> Replay and verify a resolved-manifest.json artifact");
            Console.WriteLine("  --replay-experiment-id   Optional artifact ID for a replay (default: timestamped)");
            Console.WriteLine("  --compare-manifests <control> <treatment>  Diff causal inputs in two resolved manifests");
            Console.WriteLine("  --allow-differences <csv> Declared treatment paths for manifest comparison");
            Console.WriteLine("  --regenerate-examples    Rewrite the checked-in candidate genome examples from the live registry");
            Console.WriteLine("  --examples-directory <path> Override where --regenerate-examples writes (default: resolved from the repo)");
            Console.WriteLine("  --write-regression-snapshot <path> Build a calibration snapshot from analyzed artifacts");
            Console.WriteLine("  --write-roster-behavior-report <path> Render deterministic observed roster behavior to Markdown");
            Console.WriteLine("  --behavior-strategy-set <set> Strategy set for the behavior report (default: Proven)");
            Console.WriteLine("  --summarize-direct-match <artifact-dir> Summarize a completed two-strategy Parquet artifact");
            Console.WriteLine("  --verify-calibration-replays Replay completed calibration artifacts and persist parity results");
            Console.WriteLine("  --calibration-state <path> Durable calibration run-state JSON (required with --write-regression-snapshot)");
            Console.WriteLine("  --calibration-export-root <path> Root containing one analyzed folder per calibration experiment");
            Console.WriteLine("  --regression-snapshot-id <id> Durable ID for the new regression snapshot");
            Console.WriteLine("  --regression-baseline-snapshot <path> Optional prior snapshot to compare and report");
            Console.WriteLine("  --regression-report <path> Optional Markdown report path (defaults beside the new snapshot)");
            Console.WriteLine("  -o, --output <filename>  Specify output filename (default: auto-generated with timestamp)");
            Console.WriteLine("  --no-keyboard            Disable keyboard interruption (Q/Escape), useful for automation");
            Console.WriteLine("  --non-interactive        Alias for --no-keyboard");
            Console.WriteLine("  --parquet                Export canonical Parquet datasets (default: enabled)");
            Console.WriteLine("  --no-parquet             Disable Parquet export");
            Console.WriteLine("  --resume                 Skip matching complete conditions; retry missing/failed/interrupted ones");
            Console.WriteLine("  --introductory-rot       Place a static introductory rot patch (default: off)");
            Console.WriteLine("  --central-rot           Level8 central Kaiser rot island (90x90, matching mask)");
            Console.WriteLine("  --quarantine-rot         Authored 120x120 hotdog corridor; matching mask, <=7 players, no custom positions/offsets");
            Console.WriteLine("  --no-nutrient-patches    Disable nutrient patch placement");
            Console.WriteLine("  --no-mycovariants        Disable mycovariant drafting");
            Console.WriteLine("  --no-starting-adaptations Disable all baseline and explicit starting Adaptations");
            Console.WriteLine("  --starting-positions     Override start positions as x1:y1,x2:y2,...");
            Console.WriteLine("  --starting-adaptations   Per-slot adaptation IDs; pipe-delimited slots, comma-delimited IDs (e.g. \"|adaptation_3,adaptation_4||adaptation_1\")");
            Console.WriteLine("  --strategy-start-offset-overrides Override strategy-owned starting-spore edge offsets (e.g. \"StrategyA=0,StrategyB=-3\")");
            Console.WriteLine("  --blocked-tiles-file     Text file with permanently blocked tile ids for shaped boards");
            Console.WriteLine("  --campaign-encounter     JSON stage spec; draws a fresh campaign run (lineup, seats, starts, mold, drafted Adaptations) per game");
            Console.WriteLine("  --parallel <n>               Games to run at once (default: 1); results match a serial run");
            Console.WriteLine("  --allowed-nutrient-patch-types <csv>  Starting nutrient patch types to allow (1=Adaptogen, 2=Sporemeal, 3=Hypervariation)");
            Console.WriteLine("  --rotate-slots           Rotate strategy-to-player slot assignment each game");
            Console.WriteLine("  --fixed-slots            Keep strategy-to-player slot assignment fixed (default)");
            Console.WriteLine("  --help                   Show this help message");
            Console.WriteLine();
            Console.WriteLine("Note: All simulation output is automatically saved to the SimulationOutput folder.");
            Console.WriteLine("If no output filename is specified, a timestamped filename will be generated.");
            Console.WriteLine();
            Console.WriteLine("Examples:");
            Console.WriteLine("  dotnet run                           # Run with defaults, auto-generated output file");
            Console.WriteLine("  dotnet run --games 10               # Run 10 games per matchup");
            Console.WriteLine("  dotnet run --players 4 --games 20   # Run 4 players, 20 games each");
            Console.WriteLine("  dotnet run -p 6 -g 15               # Run 6 players, 15 games each");
            Console.WriteLine("  dotnet run --strategy-set Proven    # Use proven strategy roster");
            Console.WriteLine("  dotnet run --player-counts 2,4,8 --board-sizes 80x80,160x160 --strategy-sets Testing,Proven --games 50 --no-keyboard");
            Console.WriteLine("  dotnet run --seed 12345             # Run with deterministic seed 12345");
            Console.WriteLine("  dotnet run --selection-policy StratifiedCycle --games 100 --no-keyboard");
            Console.WriteLine("  dotnet run --strategy-set Testing --strategy-names TST_BalancedGeneralistControl,TST_BalancedControl_MaxEconomy --games 20 --no-keyboard");
            Console.WriteLine("  dotnet run --strategy-set Testing --roles Experimental --intended-bands Hard,Elite --games 50 --no-keyboard");
            Console.WriteLine("  dotnet run --experiment-id testA    # Tag outputs under experiment ID testA");
            Console.WriteLine("  dotnet run --width 50 --height 75   # Run with 50x75 board");
            Console.WriteLine("  dotnet run -w 200 -p 4              # Run 4 players on 200x100 board");
            Console.WriteLine("  dotnet run -o my_test.txt           # Run with custom output filename");
            Console.WriteLine("  dotnet run --rotate-slots --games 100 --no-keyboard  # Rotate slot assignment per game");
            Console.WriteLine("  dotnet run --games 100 --fixed-slots --no-nutrient-patches --no-mycovariants --no-keyboard");
            Console.WriteLine("  dotnet run --games 20 --starting-positions 136:95,92:126,37:123,24:65,68:34,123:37 --no-keyboard");
            Console.WriteLine("  dotnet run --games 20 --preferred-starting-position-pools \"0=66:90;27:88;49:24;88:27\" --no-keyboard");
            Console.WriteLine("  dotnet run --games 50 --blocked-tiles-file ../tmp/hotdog_115_blocked.txt --rotate-slots --no-nutrient-patches --no-mycovariants --no-keyboard");
            Console.WriteLine("  dotnet run --games 1 --no-keyboard  # Run non-interactive (no Q/Escape listener)");
        }

        private class SimulationConfig
        {
            public int NumberOfGames { get; set; }
            public int NumberOfPlayers { get; set; }
            public int BoardWidth { get; set; }
            public int BoardHeight { get; set; }
            public string OutputFileName { get; set; } = "";
            public bool DisableKeyboardInterrupt { get; set; }
            public StrategySetEnum StrategySet { get; set; }
            public int? BaseSeed { get; set; }
            public SlotAssignmentPolicy SlotAssignmentPolicy { get; set; }
            public StrategySelectionPolicy StrategySelectionPolicy { get; set; }
            public bool ExportParquet { get; set; }
            public bool Resume { get; set; }
            public bool EnableIntroductoryRot { get; set; }
            public bool EnableQuarantineRot { get; set; }
            public bool EnableCentralRot { get; set; }
            public bool EnableNutrientPatches { get; set; }
            public bool EnableMycovariantDraft { get; set; }
            public bool EnableStartingAdaptations { get; set; }
            public List<(int x, int y)>? StartingPositionOverride { get; set; }
            public string ExperimentId { get; set; } = "";
            public string ExperimentPurpose { get; set; } = "";
            public string PairingGroupId { get; set; } = "";
            public int TotalGameBudget { get; set; }
            public double RuntimeBudgetSeconds { get; set; }
            public string AnalysisVersion { get; set; } = "";
            public ExperimentEvidenceStage EvidenceStage { get; set; }
            public string HypothesisId { get; set; } = "";
            public string TargetStrategyId { get; set; } = "";
            /// <summary>Set only when the treatment swaps one strategy for another.</summary>
            public string ControlStrategyId { get; set; } = "";
            /// <summary>Draw each game's lineup from the panel instead of fixing one for the whole run.</summary>
            public bool UsePerGameLineups { get; set; }
            public ExperimentPrimaryMetric? PrimaryMetric { get; set; }
            public ExperimentDirection? HypothesisDirection { get; set; }
            public double? HypothesisMargin { get; set; }
            public List<int>? PlayerCounts { get; set; }
            public List<BoardSize>? BoardSizes { get; set; }
            public List<StrategySetEnum>? StrategySets { get; set; }
            public List<string>? ExplicitStrategyNames { get; set; }
            public StrategyCatalogFilter StrategyFilter { get; set; } = new();
            public List<List<string>>? StartingAdaptationIds { get; set; } // per-slot; outer index = player slot 0..N-1
            public Dictionary<int, IReadOnlyList<(int x, int y)>>? PreferredStartingPositionPoolsByPlayerId { get; set; }
            public Dictionary<string, int>? StrategyStartingSporeEdgeOffsetOverrides { get; set; }
            public IReadOnlyCollection<int>? PermanentlyBlockedTileIds { get; set; }
            /// <summary>Per-game campaign runs for one stage; see CampaignEncounterSetupProvider.</summary>
            public CampaignEncounterSpec? CampaignEncounter { get; set; }
            /// <summary>Starting nutrient patch types to allow; null allows every type.</summary>
            public IReadOnlyList<NutrientPatchType>? AllowedNutrientPatchTypes { get; set; }
            /// <summary>Games run at once. Results are identical to a one-at-a-time run.</summary>
            public int MaxParallelGames { get; set; } = 1;

            public bool IsBatchMode =>
                (PlayerCounts != null && PlayerCounts.Count > 0) ||
                (BoardSizes != null && BoardSizes.Count > 0) ||
                (StrategySets != null && StrategySets.Count > 0);
        }

        private static IReadOnlyList<TEnum> ParseCsvEnums<TEnum>(string csv)
            where TEnum : struct, Enum
        {
            var result = new List<TEnum>();
            var parts = csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var part in parts)
            {
                if (!Enum.TryParse<TEnum>(part, ignoreCase: true, out var value))
                {
                    return Array.Empty<TEnum>();
                }

                result.Add(value);
            }

            return result.Distinct().ToList();
        }

        private static List<int> ParseCsvIntegers(string csv)
        {
            var result = new List<int>();
            var parts = csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var part in parts)
            {
                if (!int.TryParse(part, out var value) || value <= 0)
                {
                    return new List<int>();
                }

                result.Add(value);
            }

            return result.Distinct().ToList();
        }

        private static Dictionary<int, IReadOnlyList<(int x, int y)>>? ParsePreferredStartingPositionPools(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return new Dictionary<int, IReadOnlyList<(int x, int y)>>();
            }

            var result = new Dictionary<int, IReadOnlyList<(int x, int y)>>();
            var playerGroups = value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var playerGroup in playerGroups)
            {
                var parts = playerGroup.Split('=', 2, StringSplitOptions.TrimEntries);
                if (parts.Length != 2 || !int.TryParse(parts[0], out int playerId))
                {
                    return null;
                }

                var positions = new List<(int x, int y)>();
                foreach (var token in parts[1].Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    var coordinate = token.Split(':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                    if (coordinate.Length != 2
                        || !int.TryParse(coordinate[0], out int x)
                        || !int.TryParse(coordinate[1], out int y))
                    {
                        return null;
                    }

                    positions.Add((x, y));
                }

                if (positions.Count == 0)
                {
                    return null;
                }

                result[playerId] = positions;
            }

            return result;
        }

        private static Dictionary<string, int>? ParseStrategyStartingSporeEdgeOffsetOverrides(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            }

            var result = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var token in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var parts = token.Split('=', 2, StringSplitOptions.TrimEntries);
                if (parts.Length != 2
                    || string.IsNullOrWhiteSpace(parts[0])
                    || !int.TryParse(parts[1], out int edgeOffset)
                    || !result.TryAdd(parts[0], edgeOffset))
                {
                    return null;
                }
            }

            return result;
        }

        private static IReadOnlyCollection<int>? ParseBlockedTileIdsFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return null;
            }

            string fullPath = Path.GetFullPath(path);
            if (!File.Exists(fullPath))
            {
                return null;
            }

            try
            {
                var text = File.ReadAllText(fullPath);
                var parts = text.Split(new[] { ',', ' ', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                var ids = new List<int>(parts.Length);
                foreach (var part in parts)
                {
                    if (!int.TryParse(part, out int tileId) || tileId < 0)
                    {
                        return null;
                    }

                    ids.Add(tileId);
                }

                return ids.Distinct().OrderBy(tileId => tileId).ToArray();
            }
            catch (IOException)
            {
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                return null;
            }
        }

        private static List<(int x, int y)> ParseStartingPositions(string csv)
        {
            var result = new List<(int x, int y)>();
            var parts = csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            foreach (var part in parts)
            {
                var dims = part.Split(':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (dims.Length != 2 || !int.TryParse(dims[0], out var x) || !int.TryParse(dims[1], out var y))
                {
                    return new List<(int x, int y)>();
                }

                result.Add((x, y));
            }

            return result;
        }

        private static List<BoardSize> ParseBoardSizes(string csv)
        {
            var result = new List<BoardSize>();
            var parts = csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            foreach (var part in parts)
            {
                var dims = part.Split('x', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (dims.Length != 2 ||
                    !int.TryParse(dims[0], out var width) ||
                    !int.TryParse(dims[1], out var height) ||
                    width <= 0 ||
                    height <= 0)
                {
                    return new List<BoardSize>();
                }

                result.Add(new BoardSize(width, height));
            }

            return result.Distinct().ToList();
        }

        private static List<StrategySetEnum> ParseStrategySets(string csv)
        {
            var result = new List<StrategySetEnum>();
            var parts = csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var part in parts)
            {
                if (!Enum.TryParse<StrategySetEnum>(part, ignoreCase: true, out var parsed))
                {
                    return new List<StrategySetEnum>();
                }

                result.Add(parsed);
            }

            return result.Distinct().ToList();
        }

        private static List<string> ParseCsvStrings(string csv)
        {
            return csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(part => part.Trim())
                .Where(part => !string.IsNullOrWhiteSpace(part))
                .ToList();
        }
    }
}
