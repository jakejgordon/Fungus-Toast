using FungusToast.Core.AI;
using FungusToast.Core.Config;
using FungusToast.Simulation.GameSimulation;
using FungusToast.Simulation.Models;
using Xunit;

namespace FungusToast.Simulation.Tests;

public class GameSimulatorDraftTimingTests
{
    /// <summary>
    /// Unity checks the endgame countdown at the end of a round, before the next round's draft, so a
    /// game that ends as round N would start never drafts for round N. Seeds 9, 26 and 32 end at
    /// round 20, a draft round, which is the case the simulator used to get wrong.
    /// </summary>
    [Theory]
    [InlineData(9)]
    [InlineData(26)]
    [InlineData(32)]
    [InlineData(2)]
    [InlineData(10)]
    public void A_game_never_drafts_for_the_round_it_ends_on(int seed)
    {
        var result = GameSimulator.RunSimulation(
            strategies: new List<IMutationSpendingStrategy>
            {
                new RandomMutationSpendingStrategy("A"),
                new RandomMutationSpendingStrategy("B"),
                new RandomMutationSpendingStrategy("C")
            },
            seed: seed,
            context: new SimulationTrackingContext(),
            boardWidth: 12,
            boardHeight: 12,
            enableNutrientPatches: false,
            enableMycovariantDraft: true);

        int draftsHeld = MycovariantGameBalance.MycovariantSelectionTriggerRounds.Count(round => round < result.TurnsPlayed);

        Assert.Equal("board-occupancy-countdown", result.TerminationReason);
        Assert.All(result.PlayerResults, player => Assert.True(player.Mycovariants.Count <= draftsHeld,
            $"Player {player.PlayerId} has {player.Mycovariants.Count} Mycovariants after {draftsHeld} drafts (game ended at round {result.TurnsPlayed})."));
        Assert.Equal(draftsHeld, result.PlayerResults.Max(player => player.Mycovariants.Count));
    }
}
