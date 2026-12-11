using FungusToast.Core.AI;
using FungusToast.Core.Board;
using FungusToast.Core.Config;
using FungusToast.Core.Death;
using FungusToast.Simulation.GameSimulation;
using FungusToast.Simulation.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FungusToast.Simulation.Analysis
{
    public static class MatchupRunner
    {
        /// <summary>
        /// Run a head-to-head matchup between two strategies across many games.
        /// Players alternate between A and B for fairness. Requires even player count.
        /// </summary>
        public static List<GameResult> RunMatchups(
            IMutationSpendingStrategy strategyA,
            IMutationSpendingStrategy strategyB,
            int gamesToPlay,
            int playersPerGame = 4,
            int boardWidth = GameBalance.BoardWidth,
            int boardHeight = GameBalance.BoardHeight)
        {
            if (playersPerGame % 2 != 0)
                throw new ArgumentException("playersPerGame must be even for fair A vs B matchup");

            var results = new List<GameResult>();
            var startTime = DateTime.UtcNow;

            for (int i = 0; i < gamesToPlay; i++)
            {
                var rng = new Random(i); // Deterministic seed for reproducibility

                var strategies = new List<IMutationSpendingStrategy>();
                for (int j = 0; j < playersPerGame; j++)
                {
                    // Alternate assignment for fairness
                    bool flip = (i % 2 == 1);
                    bool assignA = (j % 2 == 0) ^ flip;

                    var strategy = assignA ? strategyA : strategyB;
                    strategies.Add(strategy);
                }

                var context = new SimulationTrackingContext();

                var result = GameSimulator.RunSimulation(
                    strategies,
                    seed: i,
                    gameIndex: i + 1,
                    totalGames: gamesToPlay,
                    startTime: startTime,
                    context: context,
                    boardWidth: boardWidth,
                    boardHeight: boardHeight
                );

                results.Add(result);
            }

            return results;
        }

        /// <summary>
        /// Run games using a fixed list of strategies per match.
        /// Useful for 1–8 player simulation loops.
        /// </summary>
        public static SimulationBatchResult RunMatchups(
            List<IMutationSpendingStrategy> strategies,
            int gamesToPlay,
            int boardWidth = GameBalance.BoardWidth,
            int boardHeight = GameBalance.BoardHeight,
            bool enableKeyboardInterrupt = true,
            int baseSeed = 0,
            SlotAssignmentPolicy slotAssignmentPolicy = SlotAssignmentPolicy.Fixed,
            bool enableNutrientPatches = true,
            bool enableMycovariantDraft = true,
            IReadOnlyCollection<int>? permanentlyBlockedTileIds = null,
            IReadOnlyList<(int x, int y)>? startingPositionOverride = null,
            IReadOnlyList<IReadOnlyList<string>>? startingAdaptationIds = null,
            IReadOnlyDictionary<int, IReadOnlyList<(int x, int y)>>? preferredStartingPositionPoolsByPlayerId = null,
            IReadOnlyList<int>? gameSeedSchedule = null,
            double? runtimeBudgetSeconds = null,
            bool enableStartingAdaptations = true,
            IReadOnlyDictionary<string, int>? strategyStartingSporeEdgeOffsetOverrides = null,
            Func<int, int, List<IMutationSpendingStrategy>>? perGameLineupSelector = null,
            bool enableIntroductoryRot = false,
            bool enableQuarantineRot = false,
            bool enableCentralRot = false,
            Func<int, int, PerGameSetup>? perGameSetupProvider = null,
            IReadOnlyCollection<NutrientPatchType>? allowedNutrientPatchTypes = null,
            int maxParallelGames = 1)
        {
            if (maxParallelGames < 1)
                throw new ArgumentOutOfRangeException(nameof(maxParallelGames), "At least one game must run at a time.");
            if (perGameSetupProvider != null && perGameLineupSelector != null)
                throw new ArgumentException("A per-game setup provider already chooses the lineup; do not also pass a lineup selector.");
            if (gameSeedSchedule != null && gameSeedSchedule.Count != gamesToPlay)
                throw new ArgumentException("Game seed schedule count must match gamesToPlay.", nameof(gameSeedSchedule));

            var startTime = DateTime.UtcNow;
            var cumulativeDeathReasons = new Dictionary<DeathReason, int>();
            var gameResults = new GameResult?[gamesToPlay];
            int nextGameIndex = -1;
            int stopRequested = 0;

            if (enableKeyboardInterrupt)
            {
                Console.WriteLine("Press 'Q' at any time to stop the simulation and see results.");
            }

            // Each worker claims the next game index in order, and only the unbroken run of finished
            // games from game 0 is kept, so a run stopped by the budget or the user holds a prefix of
            // the schedule. A game's outcome depends only on its seed and setup, so the results match
            // a one-at-a-time run exactly.
            void RunWorker()
            {
                while (Volatile.Read(ref stopRequested) == 0)
                {
                    int i = Interlocked.Increment(ref nextGameIndex);
                    if (i >= gamesToPlay)
                    {
                        return;
                    }

                    if (runtimeBudgetSeconds.HasValue
                        && (DateTime.UtcNow - startTime).TotalSeconds >= runtimeBudgetSeconds.Value)
                    {
                        if (Interlocked.Exchange(ref stopRequested, 1) == 0)
                        {
                            Console.WriteLine($"\nRuntime budget of {runtimeBudgetSeconds.Value:0.###} seconds reached after {i} games were started; exporting partial evidence.");
                        }
                        return;
                    }

                    if (enableKeyboardInterrupt && IsInterruptKeyPressed())
                    {
                        if (Interlocked.Exchange(ref stopRequested, 1) == 0)
                        {
                            Console.WriteLine("\nSimulation interrupted by user! Generating results so far...");
                        }
                        return;
                    }

                    var context = new SimulationTrackingContext();
                    int gameSeed = gameSeedSchedule?[i] ?? unchecked(baseSeed + i);

                    // Without a selector the lineup is the whole strategy list, which is the historical
                    // behaviour and is right when the panel is the table. A panel larger than the table
                    // needs a lineup drawn per game, or every game measures the same few strategies.
                    var setup = perGameSetupProvider?.Invoke(i, gameSeed);
                    var lineup = setup?.Lineup ?? perGameLineupSelector?.Invoke(i, gameSeed) ?? strategies;
                    // A per-game setup has already placed every strategy in its seat.
                    var assigned = setup != null ? lineup : BuildAssignedStrategies(lineup, i, slotAssignmentPolicy);
                    var preferredPositionsByPlayerId = setup != null
                        ? setup.PreferredPositionsByPlayerId
                        : SelectPreferredStartingPositions(preferredStartingPositionPoolsByPlayerId, gameSeed);

                    var result = GameSimulator.RunSimulation(
                        assigned,
                        seed: gameSeed,
                        gameIndex: i + 1,
                        totalGames: gamesToPlay,
                        startTime: startTime,
                        context: context,
                        boardWidth: boardWidth,
                        boardHeight: boardHeight,
                        shuffleStartingSpores: setup?.ShuffleStartingSpores ?? slotAssignmentPolicy != SlotAssignmentPolicy.Fixed,
                        enableNutrientPatches: enableNutrientPatches,
                        enableMycovariantDraft: enableMycovariantDraft,
                        permanentlyBlockedTileIds: permanentlyBlockedTileIds,
                        startingPositionOverride: startingPositionOverride,
                        startingAdaptationIds: setup?.StartingAdaptationIds ?? startingAdaptationIds,
                        preferredPositionsByPlayerId: preferredPositionsByPlayerId,
                        enableStartingAdaptations: enableStartingAdaptations,
                        strategyStartingSporeEdgeOffsetOverrides: strategyStartingSporeEdgeOffsetOverrides,
                        enableIntroductoryRot: enableIntroductoryRot,
                        enableCentralRot: enableCentralRot,
                        enableQuarantineRot: enableQuarantineRot,
                        moldIndexBySlot: setup?.MoldIndexBySlot,
                        enforceMinimumPlayableEdgeDistanceForPreferredPositions: setup?.EnforceMinimumPlayableEdgeDistanceForPreferredPositions ?? false,
                        ignoreMinimumPlayableEdgeDistancePlayerIds: setup?.IgnoreMinimumPlayableEdgeDistancePlayerIds,
                        allowedNutrientPatchTypes: allowedNutrientPatchTypes,
                        startingSporeEdgeOffsetAdjustmentsBySlot: setup?.StartingSporeEdgeOffsetAdjustmentsBySlot
                    );

                    gameResults[i] = result;
                }
            }

            if (maxParallelGames == 1 || gamesToPlay <= 1)
            {
                RunWorker();
            }
            else
            {
                var workers = Enumerable.Range(0, Math.Min(maxParallelGames, gamesToPlay))
                    .Select(_ => Task.Run(RunWorker))
                    .ToArray();
                Task.WaitAll(workers);
            }

            var results = gameResults.TakeWhile(result => result != null).Select(result => result!).ToList();

            // Aggregate cumulative death reasons across all games
            foreach (var result in results)
            {
                foreach (var pr in result.PlayerResults)
                {
                    if (pr.DeathsByReason == null) continue;
                    foreach (var kvp in pr.DeathsByReason)
                    {
                        if (!cumulativeDeathReasons.ContainsKey(kvp.Key))
                            cumulativeDeathReasons[kvp.Key] = 0;
                        cumulativeDeathReasons[kvp.Key] += kvp.Value;
                    }
                }
            }

            // You may want to change this if you want a batch-level context, but
            // for now just pick the context from the last game or set to null if results.Count == 0
            return new SimulationBatchResult
            {
                GameResults = results,
                CumulativeDeathReasons = cumulativeDeathReasons
            };
        }

        private static readonly object InterruptKeyLock = new();

        private static bool IsInterruptKeyPressed()
        {
            lock (InterruptKeyLock)
            {
                if (!Console.KeyAvailable)
                {
                    return false;
                }

                var key = Console.ReadKey(intercept: true);
                return key.Key == ConsoleKey.Q || key.Key == ConsoleKey.Escape;
            }
        }

        private static List<IMutationSpendingStrategy> BuildAssignedStrategies(
            List<IMutationSpendingStrategy> strategies,
            int gameIndex,
            SlotAssignmentPolicy slotAssignmentPolicy)
        {
            if (strategies.Count == 0 || slotAssignmentPolicy == SlotAssignmentPolicy.Fixed)
            {
                return strategies;
            }

            if (slotAssignmentPolicy == SlotAssignmentPolicy.RotateByGame)
            {
                int offset = gameIndex % strategies.Count;
                if (offset == 0)
                {
                    return strategies;
                }

                var rotated = new List<IMutationSpendingStrategy>(strategies.Count);
                for (int slot = 0; slot < strategies.Count; slot++)
                {
                    int sourceIndex = (slot + offset) % strategies.Count;
                    rotated.Add(strategies[sourceIndex]);
                }

                return rotated;
            }

            return strategies;
        }

        private static IReadOnlyDictionary<int, (int x, int y)>? SelectPreferredStartingPositions(
            IReadOnlyDictionary<int, IReadOnlyList<(int x, int y)>>? preferredStartingPositionPoolsByPlayerId,
            int gameSeed)
        {
            if (preferredStartingPositionPoolsByPlayerId == null || preferredStartingPositionPoolsByPlayerId.Count == 0)
            {
                return null;
            }

            var rng = new Random(gameSeed);
            var selected = new Dictionary<int, (int x, int y)>();
            foreach (var kvp in preferredStartingPositionPoolsByPlayerId)
            {
                if (kvp.Value == null || kvp.Value.Count == 0)
                {
                    continue;
                }

                selected[kvp.Key] = kvp.Value[rng.Next(kvp.Value.Count)];
            }

            return selected.Count > 0 ? selected : null;
        }



        /*
        private void ApplyTrackingContext(GameResult result, SimulationTrackingContext context)
        {
            foreach (var pr in result.PlayerResults)
            {
                pr.CreepingMoldMoves = context.GetCreepingMoldMoves(pr.PlayerId);
                pr.ReclaimedCells = context.GetReclaimedCells(pr.PlayerId);
                pr.SporocidalSpores = context.GetSporocidalSporeDropCount(pr.PlayerId);
                pr.NecrosporulationSpores = context.GetNecrosporeDropCount(pr.PlayerId);
                pr.NecrophyticBloomPatchesCreated = context.GetNecrophyticBloomPatchCreationCount(pr.PlayerId);
                pr.MycotoxinTracerSpores = context.GetMycotoxinSporeDropCount(pr.PlayerId);
            }
        }
        */
    }
}
