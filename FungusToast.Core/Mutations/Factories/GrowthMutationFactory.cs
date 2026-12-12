using FungusToast.Core.Config;
using System.Collections.Generic;
using FungusToast.Core.ContentProfiles;
using Cap = FungusToast.Core.ContentProfiles.ContentCapability;
using Cond = FungusToast.Core.ContentProfiles.BoardCondition;

namespace FungusToast.Core.Mutations.Factories
{
    /// <summary>
    /// Factory for creating Growth category mutations.
    /// </summary>
    public static class GrowthMutationFactory
    {
        public static void CreateMutations(
            Dictionary<int, Mutation> allMutations,
            Dictionary<int, Mutation> rootMutations,
            MutationBuilderHelper helper)
        {
            // Tier-1 Root
            helper.MakeRoot(new Mutation(
                id: MutationIds.MycelialBloom,
                name: "Mycelial Bloom",
                description: $"Spreads faster in the four orthogonal directions (up / down / left / right), but more cells die in the Decay Phase.\n\n" +
                             $"<b>Technical:</b> Each level adds +{helper.FormatPercent(GameBalance.MycelialBloomEffectPerLevel)} orthogonal growth chance and +{helper.FormatPercent(GameBalance.MycelialBloomRandomDecayPenaltyPerLevel)} random decay chance.",
                flavorText: "Hyphal strands thicken and surge outward, driven by nutrient cues and quorum signals.",
                type: MutationType.GrowthChance,
                effectPerLevel: GameBalance.MycelialBloomEffectPerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier1),
                maxLevel: GameBalance.MycelialBloomMaxLevel,
                category: MutationCategory.Growth,
                tier: MutationTier.Tier1,
                profile: ContentProfile.Of(Cap.BaseGrowth).Creates(Cond.OwnCellDeaths)
            ));

            // Tier-2 Tendrils
            CreateTendril(MutationIds.TendrilNorthwest, "Northwest", MutationType.GrowthDiagonal_NW, helper);
            CreateTendril(MutationIds.TendrilNortheast, "Northeast", MutationType.GrowthDiagonal_NE, helper);
            CreateTendril(MutationIds.TendrilSoutheast, "Southeast", MutationType.GrowthDiagonal_SE, helper);
            CreateTendril(MutationIds.TendrilSouthwest, "Southwest", MutationType.GrowthDiagonal_SW, helper);

            // Tier-3
            helper.MakeChild(new Mutation(
                id: MutationIds.MycotropicInduction,
                name: "Mycotropic Induction",
                description: $"Strengthens the diagonal growth of every Tendril.\n\n" +
                             $"<b>Technical:</b> Each level raises every Tendril's diagonal growth chance by {helper.FormatPercent(GameBalance.MycotropicInductionEffectPerLevel)} of itself.",
                flavorText: "Signal transduction pathways activate branching vesicle recruitment along orthogonal gradients.",
                type: MutationType.TendrilDirectionalMultiplier,
                effectPerLevel: GameBalance.MycotropicInductionEffectPerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier3),
                maxLevel: GameBalance.MycotropicInductionMaxLevel,
                category: MutationCategory.Growth,
                tier: MutationTier.Tier3,
                profile: ContentProfile.Of(Cap.DiagonalGrowth).Amplifies(Cap.DiagonalGrowth)
            ),
                new MutationPrerequisite(MutationIds.TendrilNorthwest, 1),
                new MutationPrerequisite(MutationIds.TendrilNortheast, 1),
                new MutationPrerequisite(MutationIds.TendrilSoutheast, 1),
                new MutationPrerequisite(MutationIds.TendrilSouthwest, 1));

            // Tier-4
            helper.MakeChild(new Mutation(
                id: MutationIds.CreepingMold,
                name: "Creeping Mold",
                description: $"A failed growth attempt can move the cell into the target tile instead.\n\n" +
                             $"<b>Technical:</b> When a growth attempt fails, each level gives a {helper.FormatPercent(GameBalance.CreepingMoldMoveChancePerLevel)} chance to move into the target tile instead, if it is at least as open as the source and has 2+ open sides. Resistant cells never move.\n" +
                             $"<b>Max Level Bonus:</b> Can also jump over one toxin (orthogonally: up / down / left / right) to the open tile beyond it.",
                flavorText: "Hyphal strands abandon anchor points to invade fresh substrate through pseudopodial crawling.",
                type: MutationType.CreepingMovementOnFailedGrowth,
                effectPerLevel: GameBalance.CreepingMoldMoveChancePerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier4),
                maxLevel: GameBalance.CreepingMoldMaxLevel,
                category: MutationCategory.Growth,
                tier: MutationTier.Tier4,
                profile: ContentProfile.Of(Cap.Repositioning)
            ),
                new MutationPrerequisite(MutationIds.MycotropicInduction, 3));

            // Tier-5
            helper.MakeChild(new Mutation(
                id: MutationIds.FilamentOverdrive,
                name: "Filament Overdrive",
                description: "A successful Tendril growth can kill its source cell to launch a longer diagonal run.\n\n" +
                             $"<b>Technical:</b> Each successful Tendril growth from a living, non-Resistant cell (once per cell per Growth Cycle) rolls {helper.FormatPercent(GameBalance.FilamentOverdriveTriggerChancePerLevel)} per level. On success, colonize up to {GameBalance.FilamentOverdriveBonusCells} more empty tiles in the same diagonal direction, then kill the source cell.\n" +
                             $"<b>Max Level Bonus:</b> Colonizes up to {GameBalance.FilamentOverdriveMaxLevelBonusCells} more tiles instead.",
                flavorText: "The launching filament liquefies its own mature anchor, forcing a final pulse of cytoplasm through the advancing tip.",
                type: MutationType.FilamentOverdrive,
                effectPerLevel: GameBalance.FilamentOverdriveTriggerChancePerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier5),
                maxLevel: GameBalance.FilamentOverdriveMaxLevel,
                category: MutationCategory.Growth,
                tier: MutationTier.Tier5,
                profile: ContentProfile.Of(Cap.DiagonalGrowth, Cap.RemotePlacement).Amplifies(Cap.DiagonalGrowth).Uses(Cond.OpenSpace).Creates(Cond.OwnCellDeaths, Cond.OwnDeadCells)
            ),
                new MutationPrerequisite(MutationIds.CreepingMold, 3),
                new MutationPrerequisite(MutationIds.HyphalSurge, 1),
                new MutationPrerequisite(MutationIds.AeratedFrontier, 5));
        }

        private static void CreateTendril(int id, string direction, MutationType type, MutationBuilderHelper helper)
        {
            string directionWithHint = direction switch
            {
                "Northwest" => "northwest (up and to the left)",
                "Northeast" => "northeast (up and to the right)",
                "Southeast" => "southeast (down and to the right)",
                "Southwest" => "southwest (down and to the left)",
                _ => direction.ToLower()
            };

            helper.MakeChild(new Mutation(
                id: id,
                name: $"Tendril {direction}",
                description: $"Grows toward the {directionWithHint} at the cost of some orthogonal growth.\n\n" +
                             $"<b>Technical:</b> Each level adds +{helper.FormatPercent(GameBalance.TendrilDiagonalGrowthEffectPerLevel)} growth chance toward the {direction.ToLower()} and -{helper.FormatPercent(GameBalance.TendrilOrthogonalGrowthPenaltyPerLevel)} orthogonal growth chance (up / down / left / right), to a minimum of {helper.FormatPercent(GameBalance.TendrilOrthogonalGrowthMinimumChance)}.",
                flavorText: $"Polarity vectors align hyphal tip extension toward {direction.ToLower()} moisture gradients.",
                type: type,
                effectPerLevel: GameBalance.TendrilDiagonalGrowthEffectPerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier2),
                maxLevel: GameBalance.TendrilDiagonalGrowthMaxLevel,
                category: MutationCategory.Growth,
                tier: MutationTier.Tier2,
                profile: ContentProfile.Of(Cap.DiagonalGrowth)
            ),
            new MutationPrerequisite(MutationIds.MycelialBloom, 10));
        }
    }
}
