using FungusToast.Core.AI;
using FungusToast.Simulation.Analysis;
using FungusToast.Simulation.Models;
using Xunit;

namespace FungusToast.Simulation.Tests.Analysis;

public sealed class MatchupRunnerParallelTests
{
    private static List<IMutationSpendingStrategy> Lineup() => new()
    {
        new RandomMutationSpendingStrategy("A"),
        new RandomMutationSpendingStrategy("B"),
        new RandomMutationSpendingStrategy("C")
    };

    [Fact]
    public void Parallel_games_give_the_same_results_in_the_same_order_as_a_serial_run()
    {
        var serial = MatchupRunner.RunMatchups(Lineup(), gamesToPlay: 12, boardWidth: 12, boardHeight: 12,
            enableKeyboardInterrupt: false, baseSeed: 500, slotAssignmentPolicy: SlotAssignmentPolicy.RotateByGame);
        var parallel = MatchupRunner.RunMatchups(Lineup(), gamesToPlay: 12, boardWidth: 12, boardHeight: 12,
            enableKeyboardInterrupt: false, baseSeed: 500, slotAssignmentPolicy: SlotAssignmentPolicy.RotateByGame,
            maxParallelGames: 4);

        Assert.Equal(serial.GameResults.Count, parallel.GameResults.Count);
        for (int i = 0; i < serial.GameResults.Count; i++)
        {
            var expected = serial.GameResults[i];
            var actual = parallel.GameResults[i];
            Assert.Equal(expected.GameSeed, actual.GameSeed);
            Assert.Equal(expected.TurnsPlayed, actual.TurnsPlayed);
            Assert.Equal(expected.WinnerIds, actual.WinnerIds);
            Assert.Equal(
                expected.PlayerResults.Select(player => (player.PlayerId, player.StrategyName, player.LivingCells, player.DeadCells)),
                actual.PlayerResults.Select(player => (player.PlayerId, player.StrategyName, player.LivingCells, player.DeadCells)));
        }
    }

    [Fact]
    public void Parallel_run_stops_before_starting_a_game_when_the_budget_is_spent()
    {
        var result = MatchupRunner.RunMatchups(Lineup(), gamesToPlay: 8, boardWidth: 12, boardHeight: 12,
            enableKeyboardInterrupt: false, runtimeBudgetSeconds: 0, maxParallelGames: 4);

        Assert.Empty(result.GameResults);
    }

    [Fact]
    public void Parallel_game_count_must_be_positive()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            MatchupRunner.RunMatchups(Lineup(), gamesToPlay: 1, enableKeyboardInterrupt: false, maxParallelGames: 0));
    }
}
