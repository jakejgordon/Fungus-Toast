using FungusToast.Core.Config;
using System.Collections.Generic;
using FungusToast.Core.ContentProfiles;
using Cap = FungusToast.Core.ContentProfiles.ContentCapability;
using Cond = FungusToast.Core.ContentProfiles.BoardCondition;

namespace FungusToast.Core.Mutations.Factories
{
    /// <summary>
    /// Factory for creating Substrate Ecology category mutations.
    /// </summary>
    public static class SubstrateEcologyMutationFactory
    {
        public static void CreateMutations(
            Dictionary<int, Mutation> allMutations,
            Dictionary<int, Mutation> rootMutations,
            MutationBuilderHelper helper)
        {
            helper.MakeRoot(new Mutation(
                id: MutationIds.AeratedFrontier,
                name: "Aerated Frontier",
                description: "Helps your colony spread from established cells with room to branch.\n\n" +
                             $"<b>Technical:</b> Each level adds +{helper.FormatPercent(GameBalance.AeratedFrontierEffectPerLevel)} growth chance to every growth attempt from a living cell at least {GameBalance.AeratedFrontierMinimumEligibleGrowthCycleAge} Growth Cycles old with at least {GameBalance.AeratedFrontierRequiredOpenOrthogonalSpaces} open orthogonal neighbors (up / down / left / right). A neighbor is open if it holds no cell, toxin, nutrient patch, block, or Beacon marker.",
                flavorText: "Loose pores around the hyphal tip keep oxygen and moisture flowing through the advancing substrate.",
                type: MutationType.AeratedFrontierGrowthChance,
                effectPerLevel: GameBalance.AeratedFrontierEffectPerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier1),
                maxLevel: GameBalance.AeratedFrontierMaxLevel,
                category: MutationCategory.SubstrateEcology,
                tier: MutationTier.Tier1,
                profile: ContentProfile.Of(Cap.ConditionalGrowth).Uses(Cond.OpenSpace)
            ));

            helper.MakeChild(new Mutation(
                id: MutationIds.CrustwardTropism,
                name: "Crustward Tropism",
                description: "Helps your colony press outward toward the crust.\n\n" +
                             $"<b>Technical:</b> Each level adds +{helper.FormatPercent(GameBalance.CrustwardTropismEffectPerLevel)} growth chance to orthogonal (up / down / left / right) and Tendril diagonal attempts that move toward the board edge (the crust).\n" +
                             "<b>Max Level Bonus:</b> Once per Growth Cycle, the first such attempt that would place a cell on the crust succeeds automatically.",
                flavorText: "Hyphal tips align with the drying gradient at the medium's perimeter, seeking the exposed crust.",
                type: MutationType.CrustwardTropismGrowthChance,
                effectPerLevel: GameBalance.CrustwardTropismEffectPerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier2),
                maxLevel: GameBalance.CrustwardTropismMaxLevel,
                category: MutationCategory.SubstrateEcology,
                tier: MutationTier.Tier2,
                profile: ContentProfile.Of(Cap.ConditionalGrowth).Uses(Cond.BoardEdge)
            ),
                new MutationPrerequisite(MutationIds.AeratedFrontier, 10));

            helper.MakeChild(new Mutation(
                id: MutationIds.CompactionPressure,
                name: "Compaction Pressure",
                description: "Helps your colony push through cramped territory.\n\n" +
                             $"<b>Technical:</b> Each level adds +{helper.FormatPercent(GameBalance.CompactionPressureEffectPerLevel)} growth chance to every growth attempt from a living cell with {GameBalance.CompactionPressureMinimumLegalOrthogonalTargets}-{GameBalance.CompactionPressureMaximumLegalOrthogonalTargets} legal orthogonal growth targets (up / down / left / right).",
                flavorText: "Compressed hyphae redirect their force into the few pores that remain.",
                type: MutationType.CompactionPressureGrowthChance,
                effectPerLevel: GameBalance.CompactionPressureEffectPerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier2),
                maxLevel: GameBalance.CompactionPressureMaxLevel,
                category: MutationCategory.SubstrateEcology,
                tier: MutationTier.Tier2,
                profile: ContentProfile.Of(Cap.ConditionalGrowth).Uses(Cond.CrampedSpace)
            ),
                new MutationPrerequisite(MutationIds.AeratedFrontier, 10));

            helper.MakeChildWithAnyPrerequisiteGroup(new Mutation(
                id: MutationIds.DetritalEnzymes,
                name: "Detrital Enzymes",
                description: "Helps your colony spread through nearby dead matter.\n\n" +
                             $"<b>Technical:</b> Each level adds +{helper.FormatPercent(GameBalance.DetritalEnzymesEffectPerLevel)} growth chance toward a target tile with an orthogonally adjacent (up / down / left / right) non-toxic dead cell of any colony. Extra dead neighbors do not stack.\n" +
                             $"<b>Max Level Bonus:</b> +{helper.FormatPercent(GameBalance.DetritalEnzymesDenseDeadMatterBonus)} more growth chance when the target has {GameBalance.DetritalEnzymesDenseDeadMatterRequiredNeighbors}+ such dead neighbors.",
                flavorText: "Released enzymes soften the remnants of fallen colonies, opening a transient path through the detritus.",
                type: MutationType.DetritalEnzymesGrowthChance,
                effectPerLevel: GameBalance.DetritalEnzymesEffectPerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier3),
                maxLevel: GameBalance.DetritalEnzymesMaxLevel,
                category: MutationCategory.SubstrateEcology,
                tier: MutationTier.Tier3,
                profile: ContentProfile.Of(Cap.ConditionalGrowth).Uses(Cond.OwnDeadCells, Cond.EnemyDeadCells)
            ),
                new MutationPrerequisite(MutationIds.CrustwardTropism, 1),
                new MutationPrerequisite(MutationIds.CompactionPressure, 1));

            helper.MakeChild(new Mutation(
                id: MutationIds.ToxinMargin,
                name: "Toxin Margin",
                description: "Helps your colony grow around enemy toxin fields.\n\n" +
                             $"<b>Technical:</b> Each level adds +{helper.FormatPercent(GameBalance.ToxinMarginEffectPerLevel)} growth chance to orthogonal (up / down / left / right) and Tendril diagonal attempts whose empty target is orthogonally adjacent to an enemy toxin. Multiple toxins do not stack.",
                flavorText: "Stabilized hyphal tips trace the chemical boundary, finding the few viable pores around an inhibitory field.",
                type: MutationType.ToxinMarginGrowthChance,
                effectPerLevel: GameBalance.ToxinMarginEffectPerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier3),
                maxLevel: GameBalance.ToxinMarginMaxLevel,
                category: MutationCategory.SubstrateEcology,
                tier: MutationTier.Tier3,
                profile: ContentProfile.Of(Cap.ConditionalGrowth).Uses(Cond.EnemyToxins)
            ),
                new MutationPrerequisite(MutationIds.AeratedFrontier, 5),
                new MutationPrerequisite(MutationIds.HomeostaticHarmony, 5));

            helper.MakeChild(new Mutation(
                id: MutationIds.NecrophyticBloom,
                name: "Necrophytic Bloom",
                description:
                    $"Large clusters of your dead cells can compost into neutral nutrient patches.\n\n" +
                    $"<b>Technical:</b> At Decay Phase end, each dead non-toxin cluster is split into groups of {GameBalance.NecrophyticBloomBaseClusterThreshold} cells, and each full group has a {helper.FormatPercent(GameBalance.NecrophyticBloomBaseCompostChance, 1)} chance to become a neutral nutrient patch (up to {GameBalance.NecrophyticBloomMaxPatchSize} tiles; {GameBalance.NecrophyticBloomMaxPatchesPerRound} patches per round). Each level lowers the group size by {GameBalance.NecrophyticBloomClusterThresholdReductionPerLevel} and adds {helper.FormatPercent(GameBalance.NecrophyticBloomCompostChanceIncreasePerLevel, 1)} chance.\n" +
                    $"<b>Max Level Bonus:</b> Can also create Hypervariation Patches.",
                flavorText: "The colony learns to compost its dead into concentrated nourishment, turning loss into contested resources.",
                type: MutationType.NecrophyticBloomSporeDrop,
                effectPerLevel: GameBalance.NecrophyticBloomCompostChanceIncreasePerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier4) + 1,
                maxLevel: GameBalance.NecrophyticBloomMaxLevel,
                category: MutationCategory.SubstrateEcology,
                tier: MutationTier.Tier4,
                profile: ContentProfile.Of(Cap.Composting).Uses(Cond.OwnDeadCells, Cond.EnemyDeadCells).Creates(Cond.NutrientPatches).Removes(Cond.OwnDeadCells, Cond.EnemyDeadCells)
            ),
                new MutationPrerequisite(MutationIds.DetritalEnzymes, 3),
                new MutationPrerequisite(MutationIds.AdaptiveExpression, 3));

            helper.MakeChild(new Mutation(
                id: MutationIds.MycotoxinFission,
                name: "Toxinborne Seeding",
                description: "Lets a mobile toxin carry a newly grown cell into enemy territory.\n\n" +
                             $"<b>Technical:</b> Each level adds +{helper.FormatPercent(GameBalance.ToxinborneSeedingEffectPerLevel)} growth chance toward an empty tile orthogonally adjacent (up / down / left / right) to one of your toxins. After such a growth, that toxin moves next to an enemy living cell and carries the new cell to a random open tile beside it (the cell is lost if none is open). A carried cell cannot trigger another seeding.",
                flavorText: "A toxin-bearing vesicle carries a living hyphal fragment through the air, planting a fragile outpost where its chemical payload comes to rest.",
                type: MutationType.ToxinborneSeedingGrowthChance,
                effectPerLevel: GameBalance.ToxinborneSeedingEffectPerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier5),
                maxLevel: GameBalance.ToxinborneSeedingMaxLevel,
                category: MutationCategory.SubstrateEcology,
                tier: MutationTier.Tier5,
                profile: ContentProfile.Of(Cap.ConditionalGrowth, Cap.ToxinMobility, Cap.RemotePlacement).Needs(Cond.OwnToxins).Uses(Cond.EnemyContact)
            ),
                new MutationPrerequisite(MutationIds.NecrophyticBloom, 1),
                new MutationPrerequisite(MutationIds.SporicidalBloom, 1));
        }
    }
}
