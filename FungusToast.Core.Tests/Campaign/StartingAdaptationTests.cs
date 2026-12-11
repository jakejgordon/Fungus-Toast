using FungusToast.Core.AI;
using FungusToast.Core.Campaign;
using FungusToast.Core.Common;
using FungusToast.Core.Players;

namespace FungusToast.Core.Tests.Campaign;

/// <summary>
/// Tests for the starting-adaptation feature: per-slot adaptation assignment at game init,
/// deduplication, unknown-ID safety, and boss-level seed determinism.
/// </summary>
public class StartingAdaptationTests
{
    [Fact]
    public void Ai_resolver_always_grants_the_mold_matched_starting_adaptation()
    {
        var resolved = AIStartingAdaptationResolver.Resolve(
            moldIndex: 3,
            campaignDifficulty: null,
            authoredAdditionalIds: null,
            suggestedAdaptationSets: null,
            new Random(1));

        Assert.Equal(new[] { AdaptationIds.CentripetalGermination }, resolved);
    }

    [Theory]
    [InlineData(CampaignDifficulty.Training, 0)]
    [InlineData(CampaignDifficulty.Easy, 1)]
    [InlineData(CampaignDifficulty.Medium, 2)]
    [InlineData(CampaignDifficulty.Hard, 3)]
    [InlineData(CampaignDifficulty.Elite, 4)]
    [InlineData(CampaignDifficulty.Boss, 5)]
    public void Ai_resolver_adds_one_extra_adaptation_per_campaign_difficulty_level(
        CampaignDifficulty difficulty,
        int expectedExtraCount)
    {
        var resolved = AIStartingAdaptationResolver.Resolve(
            moldIndex: 0,
            difficulty,
            authoredAdditionalIds: null,
            suggestedAdaptationSets: null,
            new Random(123));

        Assert.Equal(1 + expectedExtraCount, resolved.Count);
        Assert.Equal(AdaptationIds.ObliqueFilament, resolved[0]);
        Assert.Equal(resolved.Count, resolved.Distinct(StringComparer.Ordinal).Count());
        Assert.All(
            resolved.Skip(1),
            id => Assert.False(RequireAdaptation(id).IsStartingAdaptation));
    }

    [Fact]
    public void Ai_resolver_adds_the_stage_bonus_on_top_of_the_difficulty_quota()
    {
        var resolved = AIStartingAdaptationResolver.Resolve(
            moldIndex: 0,
            CampaignDifficulty.Easy,
            authoredAdditionalIds: null,
            suggestedAdaptationSets: null,
            new Random(123),
            stageBonusAdaptationCount: 2);

        Assert.Equal(1 + 1 + 2, resolved.Count);
        Assert.Equal(resolved.Count, resolved.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void Stage_bonus_follows_the_table_and_carries_its_last_entry_forward()
    {
        var table = FungusToast.Core.Config.CampaignAiBalance.StageBonusStartingAdaptationsByLevelIndex;

        Assert.Equal(0, CampaignEncounterRules.GetStageBonusStartingAdaptationCount(-1));
        for (int level = 0; level < table.Length; level++)
            Assert.Equal(table[level], CampaignEncounterRules.GetStageBonusStartingAdaptationCount(level));
        Assert.Equal(table[^1], CampaignEncounterRules.GetStageBonusStartingAdaptationCount(table.Length + 5));
        Assert.True(table.Zip(table.Skip(1), (a, b) => b >= a).All(ok => ok), "The stage bonus must never drop from one stage to the next.");
    }

    [Fact]
    public void Ai_center_shift_follows_the_table_and_moves_only_ais_toward_the_center()
    {
        var table = FungusToast.Core.Config.CampaignAiBalance.StageAiStartingSporeCenterShiftByLevelIndex;

        Assert.Equal(0, CampaignEncounterRules.GetStageAiStartingSporeCenterShift(-1));
        for (int level = 0; level < table.Length; level++)
            Assert.Equal(table[level], CampaignEncounterRules.GetStageAiStartingSporeCenterShift(level));
        Assert.Equal(table[^1], CampaignEncounterRules.GetStageAiStartingSporeCenterShift(table.Length + 5));
        Assert.True(table.Zip(table.Skip(1), (a, b) => b >= a).All(ok => ok), "The AI center shift must never drop from one stage to the next.");

        // A negative edge offset moves toward the center; the human keeps its strategy offset.
        Assert.Equal(3 - 12, CampaignEncounterRules.GetCampaignStartingSporeEdgeOffset(3, isAi: true, centerShift: 12));
        Assert.Equal(3, CampaignEncounterRules.GetCampaignStartingSporeEdgeOffset(3, isAi: false, centerShift: 12));
        Assert.Equal(3, CampaignEncounterRules.GetCampaignStartingSporeEdgeOffset(3, isAi: true, centerShift: -4));
    }

    [Fact]
    public void Ai_resolver_counts_authored_additions_toward_quota_and_preserves_excess_boss_loadout()
    {
        var authored = new[]
        {
            AdaptationIds.MycotoxicHalo,
            AdaptationIds.AegisHyphae,
            AdaptationIds.ApicalYield,
            AdaptationIds.SporeSalvo,
            AdaptationIds.VesicleBurst,
            AdaptationIds.HyphalBridge
        };

        var resolved = AIStartingAdaptationResolver.Resolve(
            moldIndex: 1,
            CampaignDifficulty.Boss,
            authored,
            suggestedAdaptationSets: null,
            new Random(1));

        Assert.Equal(1 + authored.Length, resolved.Count);
        Assert.Equal(AdaptationIds.ThanatrophicRebound, resolved[0]);
        Assert.Equal(authored, resolved.Skip(1));
    }

    [Fact]
    public void Ai_resolver_uses_themed_candidates_before_global_fallback()
    {
        var themed = new AdaptationSynergySet(
            "Economy theme",
            "Test",
            new[]
            {
                AdaptationIds.HyphalEconomy,
                AdaptationIds.ApicalYield,
                AdaptationIds.RetrogradeBloom
            });

        var resolved = AIStartingAdaptationResolver.Resolve(
            moldIndex: 4,
            CampaignDifficulty.Hard,
            authoredAdditionalIds: null,
            suggestedAdaptationSets: new[] { themed },
            new Random(7));

        Assert.Equal(4, resolved.Count);
        Assert.Equal(AdaptationIds.SignalEconomy, resolved[0]);
        Assert.Equal(
            themed.AdaptationIds.OrderBy(id => id),
            resolved.Skip(1).OrderBy(id => id));
    }

    [Fact]
    public void Ai_resolver_is_deterministic_for_the_same_random_stream()
    {
        var first = AIStartingAdaptationResolver.Resolve(
            moldIndex: 6,
            CampaignDifficulty.Elite,
            authoredAdditionalIds: null,
            suggestedAdaptationSets: null,
            new Random(8675309));
        var second = AIStartingAdaptationResolver.Resolve(
            moldIndex: 6,
            CampaignDifficulty.Elite,
            authoredAdditionalIds: null,
            suggestedAdaptationSets: null,
            new Random(8675309));

        Assert.Equal(first, second);
    }

    [Fact]
    public void Ai_adaptation_selection_does_not_advance_the_gameplay_random_stream()
    {
        var treatmentStreams = new RandomStreamContract(12345);
        var controlStreams = new RandomStreamContract(12345);

        AIStartingAdaptationResolver.Resolve(
            moldIndex: 2,
            CampaignDifficulty.Boss,
            authoredAdditionalIds: null,
            suggestedAdaptationSets: null,
            treatmentStreams.CreateAiDecisionRandom(2, round: 0, decisionKind: "starting-adaptation-loadout"));

        Assert.Equal(
            Enumerable.Range(0, 20).Select(_ => controlStreams.Gameplay.Next()).ToArray(),
            Enumerable.Range(0, 20).Select(_ => treatmentStreams.Gameplay.Next()).ToArray());
    }

    // ─────────────────────────────────────────────────────────────────────────
    // TryAddAdaptation — core grant behaviour
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void TryAddAdaptation_grants_adaptation_to_player()
    {
        var player = MakePlayer();
        var def = RequireAdaptation(AdaptationIds.MycotoxicHalo);

        var result = player.TryAddAdaptation(def);

        Assert.True(result);
        Assert.True(player.HasAdaptation(AdaptationIds.MycotoxicHalo));
    }

    [Fact]
    public void TryAddAdaptation_is_idempotent_duplicate_grants_return_false()
    {
        var player = MakePlayer();
        var def = RequireAdaptation(AdaptationIds.MycotoxicHalo);

        player.TryAddAdaptation(def);
        var second = player.TryAddAdaptation(def);

        Assert.False(second);
        Assert.Single(player.PlayerAdaptations);
    }

    [Fact]
    public void TryAddAdaptation_multiple_distinct_adaptations_all_granted()
    {
        var player = MakePlayer();
        var ids = new[]
        {
            AdaptationIds.MycotoxicHalo,
            AdaptationIds.AegisHyphae,
            AdaptationIds.ApicalYield
        };

        foreach (var id in ids)
            player.TryAddAdaptation(RequireAdaptation(id));

        Assert.Equal(3, player.PlayerAdaptations.Count);
        foreach (var id in ids)
            Assert.True(player.HasAdaptation(id), $"Expected player to have adaptation {id}");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // AdaptationRepository — unknown IDs
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void AdaptationRepository_TryGetById_returns_false_for_unknown_id()
    {
        var found = AdaptationRepository.TryGetById("adaptation_does_not_exist", out var def);

        Assert.False(found);
        Assert.Null(def);
    }

    [Fact]
    public void AdaptationRepository_TryGetById_returns_true_for_every_known_id()
    {
        var knownIds = new[]
        {
            AdaptationIds.ConidialRelay, AdaptationIds.HyphalEconomy,
            AdaptationIds.MycotoxicHalo, AdaptationIds.MycotoxicLash,
            AdaptationIds.RetrogradeBloom, AdaptationIds.AegisHyphae,
            AdaptationIds.SaprophageRing, AdaptationIds.MarginalClamp,
            AdaptationIds.ApicalYield, AdaptationIds.CrustalCallus,
            AdaptationIds.DistalSpore, AdaptationIds.AscusPrimacy,
            AdaptationIds.SporeSalvo, AdaptationIds.VesicleBurst,
            AdaptationIds.HyphalBridge, AdaptationIds.RhizomorphicHunger,
            AdaptationIds.MycelialCrescendo, AdaptationIds.OssifiedAdvance,
            AdaptationIds.ConidiaAscent, AdaptationIds.HyphalPriming,
            AdaptationIds.TropicLysis,
            AdaptationIds.PrimePulse,
            AdaptationIds.ObliqueFilament,
            AdaptationIds.ThanatrophicRebound, AdaptationIds.ToxinPrimacy,
            AdaptationIds.CentripetalGermination, AdaptationIds.SignalEconomy,
            AdaptationIds.LiminalSporemeal, AdaptationIds.PutrefactiveResilience,
            AdaptationIds.CompoundReserve,
        };

        foreach (var id in knownIds)
        {
            var found = AdaptationRepository.TryGetById(id, out var def);
            Assert.True(found, $"Expected {id} to exist in AdaptationRepository");
            Assert.NotNull(def);
            Assert.Equal(id, def!.Id);
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Slot-aligned adaptation application (simulating what GameSimulator does)
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Slot_aligned_application_grants_correct_adaptations_per_player()
    {
        var players = new[] { MakePlayer(0), MakePlayer(1), MakePlayer(2) };

        // Slot 0: no adaptations (proxy slot)
        // Slot 1: MycotoxicHalo + AegisHyphae
        // Slot 2: ApicalYield
        var slotAdaptations = new List<List<string>>
        {
            new(),
            new() { AdaptationIds.MycotoxicHalo, AdaptationIds.AegisHyphae },
            new() { AdaptationIds.ApicalYield },
        };

        ApplyStartingAdaptations(players, slotAdaptations);

        Assert.Empty(players[0].PlayerAdaptations);
        Assert.Equal(2, players[1].PlayerAdaptations.Count);
        Assert.True(players[1].HasAdaptation(AdaptationIds.MycotoxicHalo));
        Assert.True(players[1].HasAdaptation(AdaptationIds.AegisHyphae));
        Assert.Single(players[2].PlayerAdaptations);
        Assert.True(players[2].HasAdaptation(AdaptationIds.ApicalYield));
    }

    [Fact]
    public void Slot_aligned_application_ignores_unknown_ids_silently()
    {
        var players = new[] { MakePlayer(0), MakePlayer(1) };

        var slotAdaptations = new List<List<string>>
        {
            new() { "adaptation_does_not_exist", AdaptationIds.AegisHyphae },
            new() { "another_bad_id" },
        };

        ApplyStartingAdaptations(players, slotAdaptations);

        // Only the valid id should have been applied
        Assert.Single(players[0].PlayerAdaptations);
        Assert.True(players[0].HasAdaptation(AdaptationIds.AegisHyphae));
        Assert.Empty(players[1].PlayerAdaptations);
    }

    [Fact]
    public void Slot_aligned_application_tolerates_more_players_than_slots()
    {
        var players = new[] { MakePlayer(0), MakePlayer(1), MakePlayer(2) };

        // Only one slot defined — players[1] and [2] should get nothing
        var slotAdaptations = new List<List<string>>
        {
            new() { AdaptationIds.ConidialRelay },
        };

        ApplyStartingAdaptations(players, slotAdaptations);

        Assert.Single(players[0].PlayerAdaptations);
        Assert.Empty(players[1].PlayerAdaptations);
        Assert.Empty(players[2].PlayerAdaptations);
    }

    [Fact]
    public void Slot_aligned_application_tolerates_more_slots_than_players()
    {
        var players = new[] { MakePlayer(0) };

        var slotAdaptations = new List<List<string>>
        {
            new() { AdaptationIds.ConidialRelay },
            new() { AdaptationIds.AegisHyphae }, // no player for this slot
        };

        // Should not throw
        ApplyStartingAdaptations(players, slotAdaptations);

        Assert.Single(players[0].PlayerAdaptations);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Boss level seed determinism
    // ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Boss_selection_seed_is_deterministic_for_same_run_seed_and_level()
    {
        int runSeed = 12345;
        int levelIndex = 14;
        int bossCount = 3;

        int pick1 = PickBossIndex(runSeed, levelIndex, bossCount);
        int pick2 = PickBossIndex(runSeed, levelIndex, bossCount);

        Assert.Equal(pick1, pick2);
    }

    [Fact]
    public void Boss_selection_seed_produces_valid_index_in_range()
    {
        int bossCount = 3;

        foreach (var seed in new[] { 0, 1, 99999, -42, int.MaxValue, int.MinValue })
        {
            int pick = PickBossIndex(seed, levelIndex: 14, bossCount);
            Assert.InRange(pick, 0, bossCount - 1);
        }
    }

    [Fact]
    public void Boss_selection_varies_across_different_run_seeds()
    {
        // With 3 bosses and enough seeds, we should see at least 2 distinct picks
        int bossCount = 3;
        var picks = Enumerable.Range(0, 30)
            .Select(i => PickBossIndex(runSeed: i * 397, levelIndex: 14, bossCount))
            .Distinct()
            .Count();

        Assert.True(picks > 1, "Expected boss selection to vary across different run seeds.");
    }

    [Fact]
    public void Boss_selection_is_independent_for_different_level_indices()
    {
        // Same run seed, different level indices → can produce different picks (they aren't required
        // to be the same, and this just validates the seed derivation doesn't collapse them)
        int runSeed = 20260329;
        int bossCount = 3;

        var picks = Enumerable.Range(0, 10)
            .Select(levelIndex => PickBossIndex(runSeed, levelIndex, bossCount))
            .ToList();

        // At least two distinct values across 10 level indices
        Assert.True(picks.Distinct().Count() > 1,
            "Expected boss selection to vary across different level indices.");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────────────────────────────────

    private static Player MakePlayer(int id = 0) =>
        new Player(playerId: id, playerName: $"Player {id}", playerType: PlayerTypeEnum.AI);

    private static AdaptationDefinition RequireAdaptation(string id)
    {
        Assert.True(AdaptationRepository.TryGetById(id, out var def), $"Adaptation {id} not found.");
        return def!;
    }

    /// <summary>
    /// Mirrors the slot-application logic in GameSimulator.InitializeGame and PlayerInitializer.
    /// </summary>
    private static void ApplyStartingAdaptations(
        IReadOnlyList<Player> players,
        IReadOnlyList<IReadOnlyList<string>> slotAdaptations)
    {
        for (int i = 0; i < players.Count; i++)
        {
            if (i >= slotAdaptations.Count) break;
            foreach (var id in slotAdaptations[i])
            {
                if (AdaptationRepository.TryGetById(id, out var def))
                    players[i].TryAddAdaptation(def);
            }
        }
    }

    /// <summary>
    /// Uses the shared campaign determinism helper so the tests hit the production seed logic directly.
    /// </summary>
    private static int PickBossIndex(int runSeed, int levelIndex, int bossCount)
    {
        return CampaignRunDeterminism.PickBossPresetIndex(runSeed, levelIndex, bossCount);
    }
}
