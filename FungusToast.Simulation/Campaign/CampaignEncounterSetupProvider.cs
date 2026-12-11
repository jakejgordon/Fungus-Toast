using FungusToast.Core.AI;
using FungusToast.Core.Board;
using FungusToast.Core.Campaign;
using FungusToast.Core.Common;
using FungusToast.Simulation.Experiments;
using FungusToast.Simulation.Models;

namespace FungusToast.Simulation.Campaign
{
    /// <summary>
    /// Draws one campaign run per game for a stage and sets the game up the way the Unity campaign
    /// would for a Training-start player: pooled AI lineup from the run seed
    /// (CampaignController.BuildResolvedAiStrategyNames), AI seats shuffled, the human's start from
    /// the authored pool or the Training window of the starting-position catalog
    /// (GameManager.GetCampaignPreferredStartingPositions), the human's chosen mold first and the AIs
    /// on the remaining molds in order (PlayerMoldAssignmentService), and the human's drafted
    /// Adaptations. Every random choice comes from a stream derived from the game seed, so a run
    /// replays exactly and changing one choice never shifts gameplay draws.
    ///
    /// The proxy is a player who picks uniformly among each draft's offers and the mold uniformly
    /// among all molds. A Training start gives AIs no extra difficulty Adaptations, which matches
    /// the simulator's default.
    /// </summary>
    public static class CampaignEncounterSetupProvider
    {
        /// <summary>Offers per post-victory Adaptation draft (EndgameService asks the campaign for 3).</summary>
        public const int AdaptationDraftChoiceCount = 3;

        public const int HumanPlayerId = 0;

        /// <summary>The proxy followed by every AI the stage can field, for run metadata and validation.</summary>
        public static List<IMutationSpendingStrategy> GetPanel(CampaignEncounterSpec spec, StrategySetEnum strategySet)
        {
            var names = new List<string> { spec.ProxyStrategyName };
            names.AddRange(spec.FixedAiPlayers.Count > 0
                ? spec.FixedAiPlayers.Select(ai => ai.StrategyName)
                : GetEligiblePool(spec));
            return names
                .Select(AIRoster.NormalizeCampaignStrategyName)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(name => ResolveStrategy(name, strategySet))
                .ToList();
        }

        public static int GetPlayerCount(CampaignEncounterSpec spec)
            => 1 + (spec.FixedAiPlayers.Count > 0
                ? spec.FixedAiPlayers.Count
                : Math.Min(spec.PooledAiPlayerCount, GetEligiblePool(spec).Count));

        public static Func<int, int, PerGameSetup> Create(CampaignEncounterSpec spec, StrategySetEnum strategySet)
        {
            Validate(spec, strategySet);
            int playerCount = GetPlayerCount(spec);
            return (_, gameSeed) => Build(spec, strategySet, playerCount, gameSeed);
        }

        public static void Validate(CampaignEncounterSpec spec, StrategySetEnum strategySet)
        {
            if (spec.LevelIndex < 0) throw new ArgumentException("Campaign encounter level index must be zero or more.");
            if (spec.ProxyDraftedAdaptationCount < 0) throw new ArgumentException("Proxy drafted Adaptation count must be zero or more.");
            if (spec.FixedAiPlayers.Count > 0 && spec.AiStrategyPool.Count > 0)
                throw new ArgumentException("A campaign encounter uses either a fixed AI lineup or a pool, not both.");
            if (GetPlayerCount(spec) < 2)
                throw new ArgumentException("A campaign encounter needs at least one AI opponent.");
            GetPanel(spec, strategySet);
            foreach (var adaptationId in spec.FixedAiPlayers.Concat(spec.PoolAdaptationOverrides).SelectMany(ai => ai.AdaptationIds))
                if (!AdaptationRepository.TryGetById(adaptationId, out _))
                    throw new ArgumentException($"Unknown Adaptation id '{adaptationId}' in the campaign encounter.");
        }

        private static PerGameSetup Build(CampaignEncounterSpec spec, StrategySetEnum strategySet, int playerCount, int gameSeed)
        {
            var streams = new RandomStreamContract(gameSeed);
            int runSeed = streams.CreateAiDecisionRandom(HumanPlayerId, 0, "campaign-run-seed").Next();

            var aiNames = spec.FixedAiPlayers.Count > 0
                ? spec.FixedAiPlayers.Select(ai => AIRoster.NormalizeCampaignStrategyName(ai.StrategyName)).ToList()
                : ResolvePooledAiNames(spec, runSeed);

            var lineup = new List<IMutationSpendingStrategy> { ResolveStrategy(spec.ProxyStrategyName, strategySet) };
            lineup.AddRange(aiNames.Select(name => ResolveStrategy(name, strategySet)));

            var molds = AssignMolds(playerCount, streams.CreateAiDecisionRandom(HumanPlayerId, 0, "campaign-human-mold"));

            var adaptations = new List<IReadOnlyList<string>>
            {
                DraftProxyAdaptations(spec, molds[0], streams.CreateAiDecisionRandom(HumanPlayerId, 0, "campaign-adaptation-draft"))
            };
            int stageBonus = CampaignEncounterRules.GetStageBonusStartingAdaptationCount(spec.LevelIndex);
            for (int aiIndex = 0; aiIndex < aiNames.Count; aiIndex++)
            {
                var authored = spec.FixedAiPlayers.Count > 0
                    ? spec.FixedAiPlayers[aiIndex].AdaptationIds
                    : spec.PoolAdaptationOverrides.FirstOrDefault(entry => entry.StrategyName == aiNames[aiIndex])?.AdaptationIds
                        ?? Array.Empty<string>();

                // Resolve the whole loadout here, as PlayerInitializer does in the game, so the stage
                // bonus draws from the strategy's suggested sets; the simulator then adds nothing more.
                int slot = aiIndex + 1;
                var definition = StrategyRegistry.GetDefinition(lineup[slot]);
                adaptations.Add(AIStartingAdaptationResolver.Resolve(
                    molds[slot],
                    CampaignDifficulty.Training,
                    authored,
                    definition?.Metadata.SuggestedAdaptationSets,
                    streams.CreateAiDecisionRandom(slot, 0, "starting-adaptation-loadout"),
                    stageBonus));
            }

            int centerShift = spec.AiStartingSporeCenterShiftOverride
                ?? CampaignEncounterRules.GetStageAiStartingSporeCenterShift(spec.LevelIndex);
            var edgeOffsetAdjustments = Enumerable.Range(0, playerCount)
                .Select(slot => CampaignEncounterRules.GetCampaignStartingSporeEdgeOffset(0, isAi: slot != HumanPlayerId, centerShift))
                .ToList();

            var (preferred, ignoreEdge) = ResolveHumanStart(spec, playerCount, streams.CreateAiDecisionRandom(HumanPlayerId, 0, "campaign-human-start"));

            return new PerGameSetup
            {
                Lineup = lineup,
                StartingAdaptationIds = adaptations,
                MoldIndexBySlot = molds,
                PreferredPositionsByPlayerId = preferred,
                ShuffleStartingSpores = true,
                EnforceMinimumPlayableEdgeDistanceForPreferredPositions = true,
                IgnoreMinimumPlayableEdgeDistancePlayerIds = ignoreEdge,
                StartingSporeEdgeOffsetAdjustmentsBySlot = edgeOffsetAdjustments
            };
        }

        private static List<string> GetEligiblePool(CampaignEncounterSpec spec)
            => CampaignEncounterRules.GetEligiblePooledAiNames(spec.AiStrategyPool);

        private static List<string> ResolvePooledAiNames(CampaignEncounterSpec spec, int runSeed)
            => CampaignEncounterRules.ResolvePooledAiNames(spec.AiStrategyPool, spec.PooledAiPlayerCount, runSeed, spec.LevelIndex, spec.PresetId);

        private static IMutationSpendingStrategy ResolveStrategy(string name, StrategySetEnum strategySet)
        {
            var normalized = AIRoster.NormalizeCampaignStrategyName(name);
            var strategies = AIRoster.GetStrategiesByName(strategySet, new[] { normalized }, out var missing);
            if (missing.Count > 0 || strategies.Count != 1)
                throw new ArgumentException($"Campaign encounter strategy '{normalized}' is not in strategy set {strategySet}.");
            return strategies[0];
        }

        private static List<int> AssignMolds(int playerCount, Random random)
        {
            int moldCount = MoldCatalog.All.Count;
            int humanMold = random.Next(moldCount);
            var remaining = Enumerable.Range(0, moldCount).Where(index => index != humanMold).ToList();
            var molds = new List<int> { humanMold };
            for (int slot = 1; slot < playerCount; slot++)
            {
                if (remaining.Count > 0)
                {
                    molds.Add(remaining[0]);
                    remaining.RemoveAt(0);
                }
                else
                {
                    molds.Add(slot % moldCount);
                }
            }

            return molds;
        }

        private static IReadOnlyList<string> DraftProxyAdaptations(CampaignEncounterSpec spec, int moldIndex, Random random)
        {
            var active = new HashSet<string>(StringComparer.Ordinal);
            var startingId = MoldCatalog.GetStartingAdaptationId(moldIndex);
            if (!string.IsNullOrWhiteSpace(startingId)) active.Add(startingId);

            var drafted = new List<string>();
            for (int draft = 0; draft < spec.ProxyDraftedAdaptationCount; draft++)
            {
                // A new player has no Moldiness unlocks, so locked Adaptations never appear.
                var offers = CampaignDraftEligibility.GetEligibleAdaptations(AdaptationRepository.All, active, Array.Empty<string>(), 0)
                    .OrderBy(adaptation => adaptation.Id, StringComparer.Ordinal)
                    .ToList();
                if (offers.Count == 0) break;
                while (offers.Count > AdaptationDraftChoiceCount)
                    offers.RemoveAt(random.Next(offers.Count));
                var pick = offers[random.Next(offers.Count)];
                active.Add(pick.Id);
                drafted.Add(pick.Id);
            }

            return drafted;
        }

        private static (IReadOnlyDictionary<int, (int x, int y)>? preferred, ISet<int>? ignoreEdge) ResolveHumanStart(
            CampaignEncounterSpec spec, int playerCount, Random random)
            => CampaignEncounterRules.ResolveHumanStart(
                HumanPlayerId,
                spec.HumanStartingCoordinatePool.Select(coordinate => (coordinate.X, coordinate.Y)).ToList(),
                spec.StartingPositionCatalogPresetId,
                playerCount,
                CampaignDifficulty.Training,
                random);
    }
}
