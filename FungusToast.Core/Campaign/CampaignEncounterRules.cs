using FungusToast.Core.AI;
using FungusToast.Core.Board;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FungusToast.Core.Campaign
{
    /// <summary>
    /// How a campaign stage turns its authored setup into one encounter: which pooled AIs a run
    /// fields and where the human starts. Unity's campaign and the simulator's campaign harness both
    /// call these, so the simulator measures the encounter the player actually gets.
    /// </summary>
    public static class CampaignEncounterRules
    {
        /// <summary>
        /// Central-island variants reuse the original Stage 8 starts, so they read the catalog under
        /// this preset id instead of their own.
        /// </summary>
        public const string CentralIslandStartingPositionPresetId = "Campaign7";

        /// <summary>Pool entries that name a known campaign or proven strategy, normalized and de-duplicated in authored order.</summary>
        public static List<string> GetEligiblePooledAiNames(IEnumerable<string>? pool)
        {
            if (pool == null)
            {
                return new List<string>();
            }

            return pool
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(AIRoster.NormalizeCampaignStrategyName)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Where(IsKnownCampaignStrategyName)
                .ToList();
        }

        /// <summary>
        /// The pooled AIs a run fields on a stage: the eligible pool shuffled by the run's stage seed,
        /// then the first <paramref name="pooledAiPlayerCount"/> taken.
        /// </summary>
        public static List<string> ResolvePooledAiNames(
            IEnumerable<string>? pool,
            int pooledAiPlayerCount,
            int runSeed,
            int levelIndex,
            string presetId)
        {
            var eligible = GetEligiblePooledAiNames(pool);
            if (eligible.Count == 0 || pooledAiPlayerCount <= 0)
            {
                return new List<string>();
            }

            int desiredCount = Math.Min(pooledAiPlayerCount, eligible.Count);
            var random = new Random(CampaignRunDeterminism.GetPooledAiSelectionSeed(runSeed, levelIndex, presetId));
            return eligible.OrderBy(_ => random.Next()).Take(desiredCount).ToList();
        }

        /// <summary>
        /// Extra starting Adaptations every AI gets on this stage, on top of the start-difficulty quota
        /// (<see cref="Config.CampaignAiBalance.StageBonusStartingAdaptationsByLevelIndex"/>).
        /// </summary>
        public static int GetStageBonusStartingAdaptationCount(int levelIndex)
        {
            var table = Config.CampaignAiBalance.StageBonusStartingAdaptationsByLevelIndex;
            if (levelIndex < 0 || table.Length == 0)
            {
                return 0;
            }

            return table[Math.Min(levelIndex, table.Length - 1)];
        }

        /// <summary>
        /// Tiles every AI's starting spore moves toward the board center on this stage
        /// (<see cref="Config.CampaignAiBalance.StageAiStartingSporeCenterShiftByLevelIndex"/>).
        /// </summary>
        public static int GetStageAiStartingSporeCenterShift(int levelIndex)
        {
            var table = Config.CampaignAiBalance.StageAiStartingSporeCenterShiftByLevelIndex;
            if (levelIndex < 0 || table.Length == 0)
            {
                return 0;
            }

            return table[Math.Min(levelIndex, table.Length - 1)];
        }

        /// <summary>
        /// Starting-spore edge offset for one player on a campaign stage: the strategy's own offset,
        /// minus the stage's center shift for AIs (a negative edge offset moves toward the center).
        /// </summary>
        public static int GetCampaignStartingSporeEdgeOffset(int strategyEdgeOffset, bool isAi, int centerShift)
            => isAi ? strategyEdgeOffset - Math.Max(0, centerShift) : strategyEdgeOffset;

        public static bool IsKnownCampaignStrategyName(string strategyName)
        {
            var normalizedName = AIRoster.NormalizeCampaignStrategyName(strategyName);
            return AIRoster.CampaignStrategiesByName.ContainsKey(normalizedName)
                || AIRoster.ProvenStrategiesByName.ContainsKey(normalizedName);
        }

        public static string GetStartingPositionCatalogPresetId(string presetId, RotLayoutKind rotLayout)
            => rotLayout == RotLayoutKind.CentralIsland ? CentralIslandStartingPositionPresetId : presetId;

        /// <summary>
        /// The human's preferred start, and the players exempt from the minimum playable edge distance.
        /// An authored pool wins and exempts the human; otherwise the catalog's window for the start
        /// difficulty is used and the edge rule applies. Returns nulls when neither has a position.
        /// </summary>
        public static (IReadOnlyDictionary<int, (int x, int y)>? preferredPositionsByPlayerId, ISet<int>? ignoreMinimumPlayableEdgeDistancePlayerIds)
            ResolveHumanStart(
                int humanPlayerId,
                IReadOnlyList<(int x, int y)>? authoredStartingPool,
                string catalogPresetId,
                int playerCount,
                CampaignDifficulty startDifficulty,
                Random rng)
        {
            if (authoredStartingPool != null && authoredStartingPool.Count > 0)
            {
                var authored = authoredStartingPool[rng.Next(authoredStartingPool.Count)];
                return (
                    new Dictionary<int, (int x, int y)> { [humanPlayerId] = authored },
                    new HashSet<int> { humanPlayerId });
            }

            if (CampaignBoardStartingPositionCatalog.TryGetMetadata(catalogPresetId, playerCount, out var metadata))
            {
                var allowed = CampaignStartingPositionDifficultyResolver.GetAllowedStartingPositions(metadata, startDifficulty);
                if (allowed.Count > 0)
                {
                    return (
                        new Dictionary<int, (int x, int y)> { [humanPlayerId] = allowed[rng.Next(allowed.Count)] },
                        null);
                }
            }

            return (null, null);
        }
    }
}
