using FungusToast.Core.AI;

namespace FungusToast.Simulation.Models
{
    /// <summary>
    /// Everything about one game's setup that varies from game to game when a run samples a
    /// distribution of encounters (for example, one campaign run per game) instead of replaying
    /// a single fixed setup. Slot i of every list belongs to player i.
    /// </summary>
    public sealed class PerGameSetup
    {
        public required List<IMutationSpendingStrategy> Lineup { get; init; }

        /// <summary>Additional starting Adaptations per slot; the mold's own Adaptation is added by the simulator.</summary>
        public required IReadOnlyList<IReadOnlyList<string>> StartingAdaptationIds { get; init; }

        /// <summary>Mold index per slot, which selects each player's mandatory starting Adaptation.</summary>
        public required IReadOnlyList<int> MoldIndexBySlot { get; init; }

        public IReadOnlyDictionary<int, (int x, int y)>? PreferredPositionsByPlayerId { get; init; }

        /// <summary>When true, players without a preferred position are shuffled across the base positions.</summary>
        public bool ShuffleStartingSpores { get; init; } = true;

        public bool EnforceMinimumPlayableEdgeDistanceForPreferredPositions { get; init; }

        public ISet<int>? IgnoreMinimumPlayableEdgeDistancePlayerIds { get; init; }

        /// <summary>
        /// Added to each slot's strategy starting-spore edge offset; negative moves toward the center.
        /// The campaign harness uses it for the stage's AI center shift.
        /// </summary>
        public IReadOnlyList<int>? StartingSporeEdgeOffsetAdjustmentsBySlot { get; init; }
    }
}
