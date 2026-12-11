using FungusToast.Core.AI;
using FungusToast.Core.Board;
using FungusToast.Core.Campaign;
using FungusToast.Simulation.Campaign;
using FungusToast.Simulation.Experiments;
using FungusToast.Simulation.Models;
using Xunit;

namespace FungusToast.Simulation.Tests.Campaign;

public sealed class CampaignEncounterSetupProviderTests
{
    private const string Proxy = "TST_CampaignPlayer_SafeBaseline";

    private static readonly string[] Campaign2Pool =
    {
        "TST_Training_ResilientMycelium",
        "CMP_Surge_GrowthTempo_Medium",
        "CMP_Reclaim_InfiltrationSurge_Easy"
    };

    private static CampaignEncounterSpec PooledSpec(int draftedAdaptations = 2) => new()
    {
        SchemaVersion = CampaignEncounterSpec.CurrentSchemaVersion,
        LevelIndex = 2,
        PresetId = "Campaign2",
        StartingPositionCatalogPresetId = "Campaign2",
        ProxyStrategyName = Proxy,
        ProxyDraftedAdaptationCount = draftedAdaptations,
        AiStrategyPool = Campaign2Pool,
        PooledAiPlayerCount = 2
    };

    private static PerGameSetup Build(CampaignEncounterSpec spec, int gameSeed)
        => CampaignEncounterSetupProvider.Create(spec, StrategySetEnum.Campaign)(0, gameSeed);

    [Fact]
    public void Same_game_seed_gives_the_same_setup()
    {
        var first = Build(PooledSpec(), 4242);
        var second = Build(PooledSpec(), 4242);

        Assert.Equal(first.Lineup!.Select(s => s.StrategyName), second.Lineup!.Select(s => s.StrategyName));
        Assert.Equal(first.MoldIndexBySlot, second.MoldIndexBySlot);
        Assert.Equal(first.StartingAdaptationIds![0], second.StartingAdaptationIds![0]);
        Assert.Equal(first.PreferredPositionsByPlayerId, second.PreferredPositionsByPlayerId);
    }

    [Fact]
    public void Pooled_lineup_puts_the_proxy_first_and_draws_distinct_AIs_from_the_pool_that_vary_by_game()
    {
        var lineups = new HashSet<string>();
        for (int seed = 0; seed < 40; seed++)
        {
            var lineup = Build(PooledSpec(), seed).Lineup!.Select(s => s.StrategyName).ToList();
            Assert.Equal(3, lineup.Count);
            Assert.Equal(Proxy, lineup[0]);
            Assert.All(lineup.Skip(1), name => Assert.Contains(name, Campaign2Pool));
            Assert.Equal(2, lineup.Skip(1).Distinct().Count());
            lineups.Add(string.Join("|", lineup.Skip(1).OrderBy(n => n)));
        }

        Assert.True(lineups.Count > 1, "A pooled stage should field different lineups across runs.");
    }

    [Fact]
    public void Human_gets_a_drawn_mold_and_AIs_take_the_remaining_molds_in_order()
    {
        var humanMolds = new HashSet<int>();
        for (int seed = 0; seed < 40; seed++)
        {
            var molds = Build(PooledSpec(), seed).MoldIndexBySlot!;
            humanMolds.Add(molds[0]);
            var expectedAi = Enumerable.Range(0, MoldCatalog.All.Count).Where(m => m != molds[0]).Take(2);
            Assert.Equal(expectedAi, molds.Skip(1));
        }

        Assert.True(humanMolds.Count > 1, "The proxy's mold should vary across runs.");
    }

    [Fact]
    public void Proxy_drafts_one_distinct_Adaptation_per_earlier_stage_and_never_its_starting_one()
    {
        for (int seed = 0; seed < 20; seed++)
        {
            var setup = Build(PooledSpec(draftedAdaptations: 4), seed);
            var drafted = setup.StartingAdaptationIds![0];
            Assert.Equal(4, drafted.Count);
            Assert.Equal(4, drafted.Distinct().Count());
            Assert.DoesNotContain(MoldCatalog.GetStartingAdaptationId(setup.MoldIndexBySlot![0]), drafted);
            Assert.All(drafted, id => Assert.True(AdaptationRepository.TryGetById(id, out _)));
        }
    }

    [Fact]
    public void Catalog_start_comes_from_the_Training_window_and_keeps_the_edge_rule()
    {
        Assert.True(CampaignBoardStartingPositionCatalog.TryGetMetadata("Campaign2", 3, out var metadata));
        var allowed = CampaignStartingPositionDifficultyResolver.GetAllowedStartingPositions(metadata, CampaignDifficulty.Training);

        for (int seed = 0; seed < 20; seed++)
        {
            var setup = Build(PooledSpec(), seed);
            Assert.Contains(setup.PreferredPositionsByPlayerId![CampaignEncounterSetupProvider.HumanPlayerId], allowed);
            Assert.True(setup.EnforceMinimumPlayableEdgeDistanceForPreferredPositions);
            Assert.Null(setup.IgnoreMinimumPlayableEdgeDistancePlayerIds);
        }
    }

    [Fact]
    public void Authored_start_pool_is_used_and_exempts_the_human_from_the_edge_rule()
    {
        var spec = new CampaignEncounterSpec
        {
            SchemaVersion = CampaignEncounterSpec.CurrentSchemaVersion,
            LevelIndex = 2,
            PresetId = "Campaign2",
            StartingPositionCatalogPresetId = "Campaign2",
            ProxyStrategyName = Proxy,
            ProxyDraftedAdaptationCount = 0,
            AiStrategyPool = Campaign2Pool,
            PooledAiPlayerCount = 2,
            HumanStartingCoordinatePool = new[] { new BoardCoordinate { X = 4, Y = 5 } }
        };

        var setup = Build(spec, 99);

        Assert.Equal((4, 5), setup.PreferredPositionsByPlayerId![CampaignEncounterSetupProvider.HumanPlayerId]);
        Assert.Equal(new[] { CampaignEncounterSetupProvider.HumanPlayerId }, setup.IgnoreMinimumPlayableEdgeDistancePlayerIds!);
    }

    [Fact]
    public void Validate_rejects_a_spec_with_both_fixed_AIs_and_a_pool()
    {
        var spec = new CampaignEncounterSpec
        {
            SchemaVersion = CampaignEncounterSpec.CurrentSchemaVersion,
            LevelIndex = 0,
            PresetId = "Campaign0",
            StartingPositionCatalogPresetId = "Campaign0",
            ProxyStrategyName = Proxy,
            ProxyDraftedAdaptationCount = 0,
            FixedAiPlayers = new[] { new CampaignEncounterAi { StrategyName = Campaign2Pool[0] } },
            AiStrategyPool = Campaign2Pool,
            PooledAiPlayerCount = 1
        };

        Assert.Throws<ArgumentException>(() => CampaignEncounterSetupProvider.Validate(spec, StrategySetEnum.Campaign));
    }

    [Fact]
    public void Manifest_validator_requires_the_encounter_player_count()
    {
        var manifest = new ExperimentManifest
        {
            SchemaVersion = ExperimentManifest.CurrentSchemaVersion,
            ExperimentId = "campaign_encounter_contract_test",
            Purpose = "contract test",
            GamesPerCondition = 10,
            BaseSeed = 1,
            TotalGameBudget = 10,
            RuntimeBudgetSeconds = 600,
            Analysis = new ExperimentAnalysisPlan { AnalysisVersion = "fungus-toast.analysis.v2", EvidenceStage = ExperimentEvidenceStage.Exploratory },
            Conditions = new[]
            {
                new ExperimentCondition
                {
                    ConditionId = "p2.w20.h20.campaign",
                    PlayerCount = 2,
                    Board = new ExperimentBoard { Width = 20, Height = 20, GeometryId = "rectangle" },
                    Strategies = new ExperimentStrategySelection { StrategySet = StrategySetEnum.Campaign, SelectionPolicy = StrategySelectionPolicy.CoverageBalanced },
                    Systems = new ExperimentSystems { NutrientPatchesEnabled = false, MycovariantDraftEnabled = true },
                    Positioning = new ExperimentPositioning(),
                    SlotAssignmentPolicy = SlotAssignmentPolicy.RotateByGame,
                    CampaignEncounter = PooledSpec()
                }
            }
        };

        var errors = ExperimentManifestValidator.Validate(manifest);

        Assert.Contains(errors, error => error.Contains("playerCount must be 3", StringComparison.Ordinal));
    }
}
