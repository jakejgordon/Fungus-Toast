using FungusToast.Core.Config;
using System.Collections.Generic;
using FungusToast.Core.ContentProfiles;
using Cap = FungusToast.Core.ContentProfiles.ContentCapability;
using Cond = FungusToast.Core.ContentProfiles.BoardCondition;

namespace FungusToast.Core.Mutations.Factories
{
    /// <summary>
    /// Factory for creating Fungicide category mutations.
    /// </summary>
    public static class FungicideMutationFactory
    {
        public static void CreateMutations(
            Dictionary<int, Mutation> allMutations,
            Dictionary<int, Mutation> rootMutations,
            MutationBuilderHelper helper)
        {
            // Tier-1 Root
            helper.MakeRoot(new Mutation(
                id: MutationIds.MycotoxinTracer,
                name: "Mycotoxin Tracer",
                description: "Toxifies empty tiles along enemy borders to slow expansion.\n\n" +
                             "<b>Technical:</b> At the start of each Decay Phase, toxify random empty tiles next to living enemies. Each level raises the toxin count, with extra toxins from your failed growth attempts and when your colony is small. Toxins block growth until overgrown.",
                flavorText: "Microscopic chemical trails seep outward, clouding enemy borders in dormant inhibition fields.",
                type: MutationType.FungicideToxinSpores,
                effectPerLevel: GameBalance.MycotoxinTracerFailedGrowthWeightPerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier1),
                maxLevel: 50,
                category: MutationCategory.Fungicide,
                tier: MutationTier.Tier1,
                profile: ContentProfile.Of(Cap.ToxinPlacement).Uses(Cond.EnemyContact).Creates(Cond.OwnToxins)
            ));

            // Tier-2
            helper.MakeChild(new Mutation(
                id: MutationIds.MycotoxinPotentiation,
                name: "Mycotoxin Potentiation",
                description: $"Toxins last longer and can kill adjacent enemy cells.\n\n" +
                             $"<b>Technical:</b> Each level adds {helper.FormatFloat(GameBalance.MycotoxinPotentiationGrowthCycleExtensionPerLevel)} Growth Cycle{(GameBalance.MycotoxinPotentiationGrowthCycleExtensionPerLevel == 1 ? string.Empty : "s")} to new toxins' lifespan and gives each toxin a {helper.FormatPercent(GameBalance.MycotoxinPotentiationKillChancePerLevel)} chance to kill an orthogonally adjacent (up / down / left / right) enemy cell each Decay Phase.",
                flavorText: "Toxins thicken with stabilizing glycoproteins, lingering longer and lashing out at encroaching invaders.",
                type: MutationType.ToxinKillAura,
                effectPerLevel: GameBalance.MycotoxinPotentiationKillChancePerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier2),
                maxLevel: GameBalance.MycotoxinPotentiationMaxLevel,
                category: MutationCategory.Fungicide,
                tier: MutationTier.Tier2,
                profile: ContentProfile.Of(Cap.ToxinLongevity, Cap.DirectKill).Amplifies(Cap.ToxinPlacement).Needs(Cond.OwnToxins).Creates(Cond.EnemyCellsKilledByYou)
            ),
            new MutationPrerequisite(MutationIds.MycotoxinTracer, 5));

            // Tier-3
            helper.MakeChild(new Mutation(
                id: MutationIds.PutrefactiveMycotoxin,
                name: "Putrefactive Mycotoxin",
                description: $"Your living cells can kill adjacent enemy cells.\n\n" +
                             $"<b>Technical:</b> Each level adds a {helper.FormatPercent(GameBalance.PutrefactiveMycotoxinEffectPerLevel)} death chance to each enemy cell orthogonally adjacent (up / down / left / right) to your living cells. Chances from several of your cells add up.\n" +
                             $"<b>Max Level Bonus:</b> While your Chemotactic Beacon is active, it applies this chance within 2 tiles of its marker, including diagonals.",
                flavorText: "Secretes lipid-bound mycotoxins through adjacent cell walls, disrupting membrane integrity.",
                type: MutationType.AdjacentFungicide,
                effectPerLevel: GameBalance.PutrefactiveMycotoxinEffectPerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier3),
                maxLevel: GameBalance.PutrefactiveMycotoxinMaxLevel,
                category: MutationCategory.Fungicide,
                tier: MutationTier.Tier3,
                profile: ContentProfile.Of(Cap.DirectKill).Uses(Cond.EnemyContact).Creates(Cond.EnemyCellsKilledByYou)
            ), new MutationPrerequisite(MutationIds.MycotoxinPotentiation, 1));

            // Tier-4
            helper.MakeChild(new Mutation(
                id: MutationIds.SporicidalBloom,
                name: "Sporicidal Bloom",
                description:
                    "Drops toxic spores outside your territory, scaling with colony size.\n\n" +
                    "<b>Technical:</b> Each Decay Phase, drop spores on about " + helper.FormatPercent(GameBalance.SporicialBloomEffectPerLevel) + " of your living cell count per level, onto tiles outside your territory. Spores poison enemy living cells and toxify empty tiles and dead cells.\n" +
                    "<b>Max Level Bonus:</b> Removes 25% of empty tiles from the target pool, so more spores hit enemies.",
                flavorText:
                    "Once mature, the colony vents cytotoxic spores that settle everywhere except its own territory. At peak expression, the spores stop wasting themselves on empty ground.",
                type: MutationType.FungicideSporeDrop,
                effectPerLevel: GameBalance.SporicialBloomEffectPerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier4),
                maxLevel: GameBalance.SporicidalBloomMaxLevel,
                category: MutationCategory.Fungicide,
                tier: MutationTier.Tier4,
                profile: ContentProfile.Of(Cap.ToxinPlacement).Needs(Cond.LargeColony).Creates(Cond.OwnToxins)
            ),
            new MutationPrerequisite(MutationIds.PutrefactiveMycotoxin, 1),
            new MutationPrerequisite(MutationIds.MycelialBloom, 7)
            );

            // Tier-5
            helper.MakeChild(new Mutation(
                id: MutationIds.NecrotoxicConversion,
                name: "Necrotoxic Conversion",
                description: $"Cells your toxins kill can be reclaimed as your own.\n\n" +
                             $"<b>Technical:</b> Each level gives a {helper.FormatPercent(GameBalance.NecrotoxicConversionReclaimChancePerLevel)} chance to reclaim any cell killed by your toxins (Putrefactive Mycotoxin, Mycotoxin Potentiation, Sporicidal Bloom, or Putrefactive Cascade) as your own living cell.",
                flavorText: "Necrotoxin does not wait for the corpse to cool; the colony grows into the tissue it just killed.",
                type: MutationType.NecrotoxicConversion,
                effectPerLevel: GameBalance.NecrotoxicConversionReclaimChancePerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier5),
                maxLevel: GameBalance.NecrotoxicConversionMaxLevel,
                category: MutationCategory.Fungicide,
                tier: MutationTier.Tier5,
                profile: ContentProfile.Of(Cap.CorpseCapture).Needs(Cond.EnemyCellsKilledByYou, Cond.OwnToxins)
            ),
            new MutationPrerequisite(MutationIds.PutrefactiveMycotoxin, 5),
            new MutationPrerequisite(MutationIds.RegenerativeHyphae, 1));

            helper.MakeChild(new Mutation(
                id: MutationIds.PutrefactiveRejuvenation,
                name: "Putrefactive Rejuvenation",
                description: $"Putrefactive kills make your nearby living cells younger.\n\n" +
                             $"<b>Technical:</b> When Putrefactive Mycotoxin kills an enemy cell, your living cells within {GameBalance.PutrefactiveRejuvenationEffectRadius} tiles (including diagonals) lose {GameBalance.PutrefactiveRejuvenationAgeReductionPerLevel} Growth Cycles of age per level. Each level also adds {helper.FormatPercent(GameBalance.PutrefactiveRejuvenationMycotoxinBonusPerLevel)} to Putrefactive Mycotoxin's chance.\n" +
                             $"<b>Max Level Bonus:</b> The radius becomes {GameBalance.PutrefactiveRejuvenationEffectRadius * GameBalance.PutrefactiveRejuvenationMaxLevelRangeRadiusMultiplier} tiles.",
                flavorText: "The colony's most advanced toxins not only destroy rivals, but catalyze a surge of rejuvenation, siphoning the essence of the fallen to extend its own life.",
                type: MutationType.PutrefactiveRejuvenation,
                effectPerLevel: GameBalance.PutrefactiveRejuvenationAgeReductionPerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier5),
                maxLevel: GameBalance.PutrefactiveRejuvenationMaxLevel,
                category: MutationCategory.Fungicide,
                tier: MutationTier.Tier5,
                profile: ContentProfile.Of(Cap.DecayResistance).Needs(Cond.EnemyCellsKilledByYou)
            ),
            new MutationPrerequisite(MutationIds.PutrefactiveMycotoxin, 2),
            new MutationPrerequisite(MutationIds.ChronoresilientCytoplasm, 1));

            // Tier-6
            helper.MakeChild(new Mutation(
                id: MutationIds.PutrefactiveCascade,
                name: "Putrefactive Cascade",
                description: $"A putrefactive kill can chain onward through enemy cells in a line.\n\n" +
                             $"<b>Technical:</b> Each level adds {helper.FormatPercent(GameBalance.PutrefactiveCascadeEffectivenessBonus)} to Putrefactive Mycotoxin's chance and gives each of its kills a {helper.FormatPercent(GameBalance.PutrefactiveCascadeCascadeChance)} chance to chain to the next living enemy cell in the same direction, until a chain misses or reaches anything else.\n" +
                             $"<b>Max Level Bonus:</b> Chained kills poison their targets instead of leaving dead cells.",
                flavorText: "Putrefaction learns direction: each ruptured membrane primes the next one along the line.",
                type: MutationType.PutrefactiveCascade,
                effectPerLevel: GameBalance.PutrefactiveCascadeCascadeChance,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier6),
                maxLevel: GameBalance.PutrefactiveCascadeMaxLevel,
                category: MutationCategory.Fungicide,
                tier: MutationTier.Tier6,
                profile: ContentProfile.Of(Cap.DirectKill).Amplifies(Cap.DirectKill).Uses(Cond.EnemyContact).Creates(Cond.EnemyCellsKilledByYou)
            ),
            new MutationPrerequisite(MutationIds.NecrotoxicConversion, 1),
            new MutationPrerequisite(MutationIds.ChemotacticBeacon, 1));
        }
    }
}
