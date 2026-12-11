using FungusToast.Core.AI;
using FungusToast.Core.Board;
using FungusToast.Core.Campaign;

namespace FungusToast.Core.Tests.Campaign;

public class CampaignEncounterRulesTests
{
    private static readonly string[] Pool =
    {
        "TST_Training_ResilientMycelium",
        "CMP_Surge_GrowthTempo_Medium",
        "CMP_Reclaim_InfiltrationSurge_Easy"
    };

    [Fact]
    public void Eligible_pool_drops_blank_unknown_and_duplicate_names_in_authored_order()
    {
        var eligible = CampaignEncounterRules.GetEligiblePooledAiNames(
            new[] { "", Pool[1], "NOT_A_STRATEGY", Pool[0], Pool[1].ToLowerInvariant() });

        Assert.Equal(new[] { Pool[1], Pool[0] }, eligible);
    }

    [Fact]
    public void Pooled_AIs_are_the_run_seeded_shuffle_of_the_eligible_pool()
    {
        const int runSeed = 1234;
        var random = new Random(CampaignRunDeterminism.GetPooledAiSelectionSeed(runSeed, 2, "Campaign2"));
        var expected = Pool.OrderBy(_ => random.Next()).Take(2).ToList();

        var resolved = CampaignEncounterRules.ResolvePooledAiNames(Pool, 2, runSeed, 2, "Campaign2");

        Assert.Equal(expected, resolved);
        Assert.Equal(resolved, CampaignEncounterRules.ResolvePooledAiNames(Pool, 2, runSeed, 2, "Campaign2"));
    }

    [Fact]
    public void Pooled_AI_count_is_capped_by_the_eligible_pool()
    {
        Assert.Equal(3, CampaignEncounterRules.ResolvePooledAiNames(Pool, 5, 1, 2, "Campaign2").Count);
        Assert.Empty(CampaignEncounterRules.ResolvePooledAiNames(Pool, 0, 1, 2, "Campaign2"));
        Assert.Empty(CampaignEncounterRules.ResolvePooledAiNames(null, 2, 1, 2, "Campaign2"));
    }

    [Fact]
    public void Central_island_variants_read_the_original_stage_8_starts()
    {
        Assert.Equal("Campaign7", CampaignEncounterRules.GetStartingPositionCatalogPresetId("Campaign7_RottenHeart", RotLayoutKind.CentralIsland));
        Assert.Equal("Campaign5", CampaignEncounterRules.GetStartingPositionCatalogPresetId("Campaign5", RotLayoutKind.IntroductoryTongue));
    }

    [Fact]
    public void Authored_start_pool_wins_and_exempts_the_human_from_the_edge_rule()
    {
        var (preferred, ignore) = CampaignEncounterRules.ResolveHumanStart(
            humanPlayerId: 0,
            authoredStartingPool: new[] { (4, 5) },
            catalogPresetId: "Campaign2",
            playerCount: 3,
            startDifficulty: CampaignDifficulty.Training,
            rng: new Random(1));

        Assert.Equal((4, 5), preferred![0]);
        Assert.Equal(new[] { 0 }, ignore!);
    }

    [Fact]
    public void Catalog_start_comes_from_the_difficulty_window_and_keeps_the_edge_rule()
    {
        Assert.True(CampaignBoardStartingPositionCatalog.TryGetMetadata("Campaign2", 3, out var metadata));
        var allowed = CampaignStartingPositionDifficultyResolver.GetAllowedStartingPositions(metadata, CampaignDifficulty.Training);

        var (preferred, ignore) = CampaignEncounterRules.ResolveHumanStart(0, null, "Campaign2", 3, CampaignDifficulty.Training, new Random(7));

        Assert.Contains(preferred![0], allowed);
        Assert.Null(ignore);
    }

    [Fact]
    public void Missing_catalog_entry_gives_no_preferred_start()
    {
        var (preferred, ignore) = CampaignEncounterRules.ResolveHumanStart(0, Array.Empty<(int x, int y)>(), "NoSuchPreset", 3, CampaignDifficulty.Training, new Random(7));

        Assert.Null(preferred);
        Assert.Null(ignore);
    }
}
