using System;
using System.Linq;
using System.Runtime.CompilerServices;
using FungusToast.Core.Board;
using FungusToast.Core.Config;
using FungusToast.Core.Death;
using FungusToast.Core.Events;
using FungusToast.Core.Growth;
using FungusToast.Core.Mutations;
using FungusToast.Core.Persistence;
using FungusToast.Core.Phases;
using FungusToast.Core.Players;
using FungusToast.Core.Tests.Mutations;

namespace FungusToast.Core.Tests.Review;

/// <summary>
/// Regression tests for the December 2026 engine review. Each one failed on main before
/// its fix (Putrefactive Mycotoxin roll, restore iteration order, toxin conversion raising
/// CellReclaimed, and the event subscriber holding finished boards alive).
/// </summary>
public class EngineReviewRegressionTests
{
    [Fact]
    public void Putrefactive_mycotoxin_does_not_kill_when_roll_is_above_its_chance()
    {
        var board = new GameBoard(width: 3, height: 3, playerCount: 2);
        var defender = new Player(0, "Defender", PlayerTypeEnum.AI);
        var attacker = new Player(1, "Attacker", PlayerTypeEnum.AI);
        board.Players.Add(defender);
        board.Players.Add(attacker);

        Assert.True(board.SpawnSporeForPlayer(defender, tileId: 4, GrowthSource.Manual)); // centre, not resistant
        board.PlaceInitialSpore(attacker.PlayerId, x: 1, y: 2);
        attacker.SetMutationLevel(MutationIds.PutrefactiveMycotoxin, newLevel: 1, currentRound: 1);

        var cell = board.GetCell(4)!;
        // Level 1 is a 1.6% kill chance; a 0.99 roll must survive both base decay and the toxin.
        var result = MutationEffectCoordinator.CalculateDeathChance(
            defender, cell, board, board.Players, roll: 0.99, rng: new Random(0), observer: new TestSimulationObserver());

        Assert.False(result.ShouldDie, $"Cell died with reason {result.Reason} on a 0.99 roll.");
    }

    [Fact]
    public void Putrefactive_mycotoxin_kill_inside_its_chance_names_the_attacker()
    {
        var board = new GameBoard(width: 3, height: 3, playerCount: 2);
        var defender = new Player(0, "Defender", PlayerTypeEnum.AI);
        var attacker = new Player(1, "Attacker", PlayerTypeEnum.AI);
        board.Players.Add(defender);
        board.Players.Add(attacker);
        board.SpawnSporeForPlayer(defender, tileId: 4, GrowthSource.Manual);
        board.PlaceInitialSpore(attacker.PlayerId, x: 1, y: 2);
        attacker.SetMutationLevel(MutationIds.PutrefactiveMycotoxin, newLevel: 1, currentRound: 1);

        // Decay roll 0.99 misses base decay; the toxin's own draw (0.001) lands inside 1.6%.
        var result = MutationEffectCoordinator.CalculateDeathChance(
            defender, board.GetCell(4)!, board, board.Players, roll: 0.99, rng: new FixedRandom(0.001), observer: new TestSimulationObserver());

        Assert.True(result.ShouldDie);
        Assert.Equal(DeathReason.PutrefactiveMycotoxin, result.Reason);
        Assert.Equal(attacker.PlayerId, result.KillerPlayerId);
        Assert.Equal(board.GetTile(1, 2)!.TileId, result.AttackerTileId);
    }

    [Fact]
    public void Growth_phase_returns_failed_growths_summed_over_every_cycle()
    {
        var board = new GameBoard(width: 5, height: 5, playerCount: 1);
        var player = new Player(0, "Solo", PlayerTypeEnum.AI);
        board.Players.Add(player);
        board.PlaceInitialSpore(0, 2, 2);

        // Every growth roll misses, so the lone starting cell fails once per cycle.
        var failed = TurnEngine.RunGrowthPhase(board, board.Players, new FixedRandom(0.999), new TestSimulationObserver());

        Assert.Equal(GameBalance.TotalGrowthCycles, failed[player.PlayerId]);
    }

    [Fact]
    public void Restored_round_start_snapshot_grows_identically_to_the_original_board()
    {
        var original = BuildGrownBoard();
        var snapshot = RoundStartRuntimeSnapshotFactory.Export(original);
        var (restored, _) = RoundStartRuntimeSnapshotFactory.Restore(snapshot);
        Assert.Equal(Fingerprint(original), Fingerprint(restored));
        Assert.Equal(original.Players[0].ControlledTileIds, restored.Players[0].ControlledTileIds);

        string before = Fingerprint(original);
        var originalRng = new Random(7);
        var restoredRng = new Random(7);
        for (int cycle = 0; cycle < 10; cycle++)
        {
            GrowthEngine.ExecuteGrowthCycle(original, original.Players, originalRng, new RoundContext(), new TestSimulationObserver());
            GrowthEngine.ExecuteGrowthCycle(restored, restored.Players, restoredRng, new RoundContext(), new TestSimulationObserver());
        }
        Assert.NotEqual(before, Fingerprint(original));

        Assert.Equal(Fingerprint(original), Fingerprint(restored));
    }

    [Fact]
    public void Converting_a_previously_reclaimed_dead_cell_to_toxin_does_not_raise_cell_reclaimed()
    {
        var board = new GameBoard(width: 3, height: 3, playerCount: 2);
        var owner = new Player(0, "Owner", PlayerTypeEnum.AI);
        var toxinOwner = new Player(1, "Toxin", PlayerTypeEnum.AI);
        board.Players.Add(owner);
        board.Players.Add(toxinOwner);

        board.SpawnSporeForPlayer(owner, tileId: 4, GrowthSource.Manual);
        var cell = board.GetCell(4)!;
        board.KillFungalCell(cell, DeathReason.Randomness);
        Assert.True(board.TryReclaimDeadCell(owner.PlayerId, 4, GrowthSource.RegenerativeHyphae));
        board.KillFungalCell(cell, DeathReason.Randomness);

        int reclaimedEvents = 0;
        board.CellReclaimed += (_, _, _) => reclaimedEvents++;

        ToxinHelper.ConvertToToxin(board, 4, toxinLifespan: 3, GrowthSource.Manual, toxinOwner);

        Assert.True(board.GetCell(4)!.IsToxin);
        Assert.Equal(0, reclaimedEvents);
    }

    [Fact]
    public void Game_rules_subscription_does_not_keep_a_finished_board_alive()
    {
        var control = SubscribeAndDropBoard(subscribe: false);
        var weakBoard = SubscribeAndDropBoard(subscribe: true);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.False(control.IsAlive, "Control board without subscriptions should be collectable.");
        Assert.False(weakBoard.IsAlive, "GameRulesEventSubscriber still references a board nobody else holds.");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference SubscribeAndDropBoard(bool subscribe)
    {
        var board = new GameBoard(width: 8, height: 8, playerCount: 1);
        var player = new Player(0, "Leak", PlayerTypeEnum.AI);
        board.Players.Add(player);
        if (subscribe) GameRulesEventSubscriber.SubscribeAll(board, board.Players, new Random(1), new TestSimulationObserver());
        return new WeakReference(board);
    }

    private sealed class FixedRandom : Random
    {
        private readonly double value;
        public FixedRandom(double value) => this.value = value;
        public override double NextDouble() => value;
        protected override double Sample() => value;
        public override int Next(int minValue, int maxValue) => minValue;
        public override int Next(int maxValue) => 0;
    }

    private static GameBoard BuildGrownBoard()
    {
        var board = new GameBoard(width: 24, height: 24, playerCount: 2);
        board.Players.Add(new Player(0, "A", PlayerTypeEnum.AI));
        board.Players.Add(new Player(1, "B", PlayerTypeEnum.AI));
        foreach (var player in board.Players)
            player.SetMutationLevel(MutationIds.MycelialBloom, 10, currentRound: 1);
        board.PlaceInitialSpore(0, 6, 6);
        board.PlaceInitialSpore(1, 17, 17);
        var rng = new Random(1);
        for (int cycle = 0; cycle < 60; cycle++)
        {
            GrowthEngine.ExecuteGrowthCycle(board, board.Players, rng, new RoundContext(), new TestSimulationObserver());
        }

        Assert.True(board.Players.All(p => p.ControlledTileIds.Count > 5));
        return board;
    }

    private static string Fingerprint(GameBoard board)
        => string.Join(";", board.GetAllCells()
            .OrderBy(c => c.TileId)
            .Select(c => $"{c.TileId}:{c.OwnerPlayerId}:{c.CellType}"));
}
