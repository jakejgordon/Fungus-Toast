using FungusToast.Core.Config;
using System.Collections.Generic;
using FungusToast.Core.ContentProfiles;
using Cap = FungusToast.Core.ContentProfiles.ContentCapability;
using Cond = FungusToast.Core.ContentProfiles.BoardCondition;

namespace FungusToast.Core.Mutations.Factories
{
    /// <summary>
    /// Factory for creating CellularResilience category mutations.
    /// </summary>
    public static class CellularResilienceMutationFactory
    {
        public static void CreateMutations(
            Dictionary<int, Mutation> allMutations,
            Dictionary<int, Mutation> rootMutations,
            MutationBuilderHelper helper)
        {
            // Tier-1 Root
            helper.MakeRoot(new Mutation(
                id: MutationIds.HomeostaticHarmony,
                name: "Homeostatic Harmony",
                description: $"Keeps more of your colony alive through the Decay Phase.\n\n" +
                             $"<b>Technical:</b> Each level reduces random decay chance and age-based decay chance by {helper.FormatPercent(GameBalance.HomeostaticHarmonyEffectPerLevel)}.",
                flavorText: "Oscillatory homeostasis stabilizes intracellular pressure and toxin accumulation.",
                type: MutationType.DefenseSurvival,
                effectPerLevel: GameBalance.HomeostaticHarmonyEffectPerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier1),
                maxLevel: GameBalance.HomeostaticHarmonyMaxLevel,
                category: MutationCategory.CellularResilience,
                tier: MutationTier.Tier1,
                profile: ContentProfile.Of(Cap.DecayResistance)
            ));

            // Tier-2
            helper.MakeChild(new Mutation(
                id: MutationIds.ChronoresilientCytoplasm,
                name: "Chronoresilient Cytoplasm",
                description: $"Your cells stay stable longer before age-based decay starts.\n\n" +
                             $"<b>Technical:</b> Each level delays age-based decay by {helper.FormatFloat(GameBalance.ChronoresilientCytoplasmEffectPerLevel)} Growth Cycles.",
                flavorText: "Temporal buffering vesicles shield core organelles from oxidative stress.",
                type: MutationType.AgeAndRandomnessDecayResistance,
                effectPerLevel: GameBalance.ChronoresilientCytoplasmEffectPerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier2),
                maxLevel: GameBalance.ChronoresilientCytoplasmMaxLevel,
                category: MutationCategory.CellularResilience,
                tier: MutationTier.Tier2,
                profile: ContentProfile.Of(Cap.DecayResistance)
            ), new MutationPrerequisite(MutationIds.HomeostaticHarmony, 5));

            // Tier-3
            helper.MakeChild(new Mutation(
                id: MutationIds.RegenerativeHyphae,
                name: "Regenerative Hyphae",
                description: $"Reclaims your own dead cells next to living ones.\n\n" +
                             $"<b>Technical:</b> Between the Growth and Decay Phases, each living cell rolls {helper.FormatPercent(GameBalance.RegenerativeHyphaeReclaimChance)} per level to reclaim one adjacent dead cell you owned (orthogonal: up / down / left / right). Each dead cell is checked once per round.",
                flavorText: "Regrowth cascades from necrotic margins, guided by residual cytoplasmic signaling.",
                type: MutationType.ReclaimOwnDeadCells,
                effectPerLevel: GameBalance.RegenerativeHyphaeReclaimChance,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier3),
                maxLevel: GameBalance.RegenerativeHyphaeMaxLevel,
                category: MutationCategory.CellularResilience,
                tier: MutationTier.Tier3,
                profile: ContentProfile.Of(Cap.SelfReclamation).Uses(Cond.OwnDeadCells)
            ), new MutationPrerequisite(MutationIds.ChronoresilientCytoplasm, 5));

            // Tier-4
            helper.MakeChild(new Mutation(
                id: MutationIds.Necrosporulation,
                name: "Necrosporulation",
                description: $"A dying cell can colonize an empty tile elsewhere on the board.\n\n" +
                             $"<b>Technical:</b> When one of your cells dies, each level gives a {helper.FormatPercent(GameBalance.NecrosporulationEffectPerLevel)} chance to colonize a random empty tile.",
                flavorText: "Cytoplasmic apoptosis releases sporogenic factors for opportunistic rebirth.",
                type: MutationType.Necrosporulation,
                effectPerLevel: GameBalance.NecrosporulationEffectPerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier4),
                maxLevel: GameBalance.NecrosporulationMaxLevel,
                category: MutationCategory.CellularResilience,
                tier: MutationTier.Tier4,
                profile: ContentProfile.Of(Cap.RemotePlacement).Needs(Cond.OwnCellDeaths)
            ),
                new MutationPrerequisite(MutationIds.RegenerativeHyphae, 2),
                new MutationPrerequisite(MutationIds.MycotoxinTracer, 7));

            // Tier-5
            helper.MakeChild(new Mutation(
                id: MutationIds.NecrohyphalInfiltration,
                name: "Necrohyphal Infiltration",
                description:
                    $"A failed growth attempt can reclaim long-dead enemy cells.\n\n" +
                    $"<b>Technical:</b> When a living cell fails to grow, each level gives a {helper.FormatPercent(GameBalance.NecrohyphalInfiltrationChancePerLevel)} chance to reclaim an orthogonally adjacent (up / down / left / right) enemy dead cell that has been dead for {GameBalance.NecrohyphalInfiltrationMinimumCorpseAgeGrowthCycles}+ Growth Cycles. On success, each level gives a {helper.FormatPercent(GameBalance.NecrohyphalInfiltrationCascadeChancePerLevel)} chance to reclaim another.",
                flavorText: "Necrohyphae thread through the remains of rivals and wake them as extensions of the colony. Occasionally the wave keeps going, and a whole graveyard changes allegiance.",
                type: MutationType.NecrohyphalInfiltration,
                effectPerLevel: GameBalance.NecrohyphalInfiltrationChancePerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier4),
                maxLevel: GameBalance.NecrohyphalInfiltrationMaxLevel,
                category: MutationCategory.CellularResilience,
                tier: MutationTier.Tier5,
                profile: ContentProfile.Of(Cap.CorpseCapture).Uses(Cond.EnemyDeadCells, Cond.EnemyContact)
            ),
            new MutationPrerequisite(MutationIds.Necrosporulation, 1),
            new MutationPrerequisite(MutationIds.DetritalEnzymes, 1));

            // Tier-6
            helper.MakeChild(new Mutation(
                id: MutationIds.CatabolicRebirth,
                name: "Catabolic Rebirth",
                description: $"Expired toxins can reclaim your adjacent dead cells.\n\n" +
                             $"<b>Technical:</b> When a toxin expires next to one of your dead cells (orthogonal: up / down / left / right), each level gives a {helper.FormatPercent(GameBalance.CatabolicRebirthResurrectionChancePerLevel)} chance to reclaim it.\n" +
                             $"<b>Max Level Bonus:</b> Toxins next to your dead cells age twice as fast.",
                flavorText: "Catabolized toxin residue feeds dormant cellular machinery in the dead cells beside it. At full expression, the colony hurries nearby toxins toward the same breakdown.",
                type: MutationType.ToxinExpirationResurrection,
                effectPerLevel: GameBalance.CatabolicRebirthResurrectionChancePerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier6),
                maxLevel: GameBalance.CatabolicRebirthMaxLevel,
                category: MutationCategory.CellularResilience,
                tier: MutationTier.Tier6,
                profile: ContentProfile.Of(Cap.SelfReclamation).Needs(Cond.OwnToxins).Uses(Cond.OwnDeadCells)
            ),
            new MutationPrerequisite(MutationIds.Necrosporulation, 5),
            new MutationPrerequisite(MutationIds.MycotoxinCatabolism, 5));

            // Tier-7
            helper.MakeChild(new Mutation(
                id: MutationIds.HypersystemicRegeneration,
                name: "Hypersystemic Regeneration",
                description: $"Strengthens Regenerative Hyphae; reclaimed cells may come back Resistant.\n\n" +
                             $"<b>Technical:</b> Each level adds {helper.FormatPercent(GameBalance.HypersystemicRegenerationEffectivenessBonus)} to Regenerative Hyphae's chance and a {helper.FormatPercent(GameBalance.HypersystemicRegenerationResistanceChance)} chance for reclaimed cells to become Resistant.\n" +
                             $"<b>Max Level Bonus:</b> Regenerative Hyphae can also reclaim diagonally adjacent dead cells.",
                flavorText: "Regeneration becomes systemic: reclaimed tissue comes back hardened, and the recovery front reaches further into the substrate than the hyphae that started it.",
                type: MutationType.HypersystemicRegeneration,
                effectPerLevel: GameBalance.HypersystemicRegenerationEffectivenessBonus,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier7),
                maxLevel: GameBalance.HypersystemicRegenerationMaxLevel,
                category: MutationCategory.CellularResilience,
                tier: MutationTier.Tier7,
                profile: ContentProfile.Of(Cap.SelfReclamation, Cap.ResistantCells).Amplifies(Cap.SelfReclamation).Uses(Cond.OwnDeadCells).Creates(Cond.OwnResistantCells)
            ),
            new MutationPrerequisite(MutationIds.RegenerativeHyphae, 3),
            new MutationPrerequisite(MutationIds.MycotropicInduction, 1));
        }
    }
}
