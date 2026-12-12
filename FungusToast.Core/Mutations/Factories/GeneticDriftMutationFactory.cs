using FungusToast.Core.Config;
using System.Collections.Generic;
using FungusToast.Core.ContentProfiles;
using Cap = FungusToast.Core.ContentProfiles.ContentCapability;
using Cond = FungusToast.Core.ContentProfiles.BoardCondition;

namespace FungusToast.Core.Mutations.Factories
{
    /// <summary>
    /// Factory for creating GeneticDrift category mutations.
    /// </summary>
    public static class GeneticDriftMutationFactory
    {
        public static void CreateMutations(
            Dictionary<int, Mutation> allMutations,
            Dictionary<int, Mutation> rootMutations,
            MutationBuilderHelper helper)
        {
            // Tier-1 Root
            helper.MakeRoot(new Mutation(
                id: MutationIds.MutatorPhenotype,
                name: "Mutator Phenotype",
                description: $"Can upgrade a random Tier 1 mutation for free at the start of the Mutation Phase.\n\n" +
                             $"<b>Technical:</b> Each level gives a {helper.FormatPercent(GameBalance.MutatorPhenotypeEffectPerLevel, 1)} chance per Mutation Phase to upgrade one random Tier 1 mutation.",
                flavorText: "Transposons disrupt regulatory silencing, igniting stochastic trait amplification.",
                type: MutationType.AutoUpgradeRandom,
                effectPerLevel: GameBalance.MutatorPhenotypeEffectPerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier1),
                maxLevel: GameBalance.MutatorPhenotypeMaxLevel,
                category: MutationCategory.GeneticDrift,
                tier: MutationTier.Tier1,
                profile: ContentProfile.Of(Cap.FreeUpgrades)
            ));

            // Tier-2
            helper.MakeChild(new Mutation(
                id: MutationIds.AdaptiveExpression,
                name: "Adaptive Expression",
                description: $"Can grant bonus mutation points at the start of the Mutation Phase.\n\n" +
                             $"<b>Technical:</b> Each level gives a {helper.FormatPercent(GameBalance.AdaptiveExpressionEffectPerLevel, 1)} chance to gain 1 bonus mutation point. If it triggers, each level gives a {helper.FormatPercent(GameBalance.AdaptiveExpressionSecondPointChancePerLevel, 1)} chance to gain a second.",
                flavorText: "Epigenetic drift activates opportunistic transcription bursts in volatile environments.",
                type: MutationType.BonusMutationPointChance,
                effectPerLevel: GameBalance.AdaptiveExpressionEffectPerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier2),
                maxLevel: GameBalance.AdaptiveExpressionMaxLevel,
                category: MutationCategory.GeneticDrift,
                tier: MutationTier.Tier2,
                profile: ContentProfile.Of(Cap.PointIncome)
            ), new MutationPrerequisite(MutationIds.MutatorPhenotype, 5));

            helper.MakeChild(new Mutation(
                id: MutationIds.MycotoxinCatabolism,
                name: "Mycotoxin Catabolism",
                description: $"Living cells clear adjacent toxins, sometimes earning mutation points.\n\n" +
                             $"<b>Technical:</b> Before each Growth Phase, each living cell rolls {helper.FormatPercent(GameBalance.MycotoxinCatabolismCleanupChancePerLevel, 1)} per level to clear each orthogonally adjacent (up / down / left / right) toxin. Each toxin cleared has a {helper.FormatPercent(GameBalance.MycotoxinCatabolismMutationPointChancePerLevel, 1)} chance to give 1 mutation point (max {GameBalance.MycotoxinCatabolismMaxMutationPointsPerRound} per round).",
                flavorText: "Evolved metabolic pathways enable the breakdown of toxic compounds, reclaiming nutrients from chemical hazards and occasionally triggering adaptive bursts of mutation.",
                type: MutationType.ToxinCleanupAndMPBonus,
                effectPerLevel: GameBalance.MycotoxinCatabolismCleanupChancePerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier2),
                maxLevel: GameBalance.MycotoxinCatabolismMaxLevel,
                category: MutationCategory.GeneticDrift,
                tier: MutationTier.Tier2,
                profile: ContentProfile.Of(Cap.ToxinCleanup, Cap.PointIncome).Uses(Cond.EnemyToxins).Removes(Cond.OwnToxins, Cond.EnemyToxins)
            ), new MutationPrerequisite(MutationIds.MutatorPhenotype, 2));

            // Tier-3
            helper.MakeChild(new Mutation(
                id: MutationIds.AnabolicInversion,
                name: "Anabolic Inversion",
                description: $"Falling behind can pay out bonus mutation points.\n\n" +
                    $"<b>Technical:</b> At the start of the Mutation Phase, if you have fewer living cells than the enemy average, each level adds a {helper.FormatPercent(GameBalance.AnabolicInversionGapBonusPerLevel, 1)} chance to gain 1-{GameBalance.AnabolicInversionMaxMutationPointsPerRound} bonus mutation points. A bigger deficit raises both the odds and the payout.",
                flavorText: "Under metabolic duress, anabolism inverts into compensatory feedback loops, prioritizing genomic plasticity.",
                type: MutationType.BonusMutationPointChance,
                effectPerLevel: GameBalance.AnabolicInversionGapBonusPerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier3),
                maxLevel: GameBalance.AnabolicInversionMaxLevel,
                category: MutationCategory.GeneticDrift,
                tier: MutationTier.Tier3,
                profile: ContentProfile.Of(Cap.PointIncome).Uses(Cond.FallingBehind)
            ), new MutationPrerequisite(MutationIds.AdaptiveExpression, 3));

            // Tier-4
            helper.MakeChild(new Mutation(
                id: MutationIds.LatentPolymorphism,
                name: "Latent Polymorphism",
                description: "Makes banked mutation points earn interest.\n\n" +
                             $"<b>Technical:</b> Banking mutation points earns {helper.FormatPercent(GameBalance.LatentPolymorphismInterestRatePerLevel)} interest per level, rounded down, up to {GameBalance.LatentPolymorphismMaxInterestPerRound} bonus mutation points per Mutation Phase.",
                flavorText: "Quiescent gene networks accrue regulatory pressure until reserve metabolites release a sudden adaptive dividend.",
                type: MutationType.LatentPolymorphismBankedInterest,
                effectPerLevel: GameBalance.LatentPolymorphismInterestRatePerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier4),
                maxLevel: GameBalance.LatentPolymorphismMaxLevel,
                category: MutationCategory.GeneticDrift,
                tier: MutationTier.Tier4,
                profile: ContentProfile.Of(Cap.PointIncome).Needs(Cond.BankedPoints)
            ),
                new MutationPrerequisite(MutationIds.MutatorPhenotype, 7),
                new MutationPrerequisite(MutationIds.AdaptiveExpression, 5),
                new MutationPrerequisite(MutationIds.AnabolicInversion, 3));

            // Tier-5
            helper.MakeChild(new Mutation(
                id: MutationIds.HyperadaptiveDrift,
                name: "Hyperadaptive Drift",
                description:
                    $"Mutator Phenotype can hit higher tiers and chain extra Tier 1 upgrades.\n\n" +
                    $"<b>Technical:</b> When Mutator Phenotype triggers, each level gives a {helper.FormatPercent(GameBalance.HyperadaptiveDriftHigherTierChancePerLevel, 1)} chance to upgrade a Tier 2-4 non-surge mutation instead. Otherwise, each level gives a {helper.FormatPercent(GameBalance.HyperadaptiveDriftBonusTierOneMutationChancePerLevel, 1)} chance for up to {GameBalance.HyperadaptiveDriftBonusTierOneMutationFreeUpgradeTimes} upgrade attempts on that Tier 1 mutation.\n" +
                    $"<b>Max Level Bonus:</b> Also upgrades a second Tier 1 mutation.",
                flavorText: "The colony achieves a state of hyperplasticity, capable of instantaneous genomic restructuring and parallel mutation cascades.",
                type: MutationType.FreeMutationUpgrade,
                effectPerLevel: 1.0f,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier5),
                maxLevel: GameBalance.HyperadaptiveDriftMaxLevel,
                category: MutationCategory.GeneticDrift,
                tier: MutationTier.Tier5,
                profile: ContentProfile.Of(Cap.FreeUpgrades).Amplifies(Cap.FreeUpgrades)
            ),
            new MutationPrerequisite(MutationIds.MutatorPhenotype, GameBalance.MutatorPhenotypeMaxLevel - 2),
            new MutationPrerequisite(MutationIds.AnabolicInversion, GameBalance.AnabolicInversionMaxLevel),
            new MutationPrerequisite(MutationIds.ChitinFortification, 1));

            // Tier-6
            helper.MakeChildWithCategoryInvestmentPrerequisites(new Mutation(
                id: MutationIds.OntogenicRegression,
                name: "Ontogenic Regression",
                description: $"Trades early mutation levels for late-game ones.\n\n" +
                             $"<b>Technical:</b> At the start of the Mutation Phase, each level gives a {helper.FormatPercent(GameBalance.OntogenicRegressionChancePerLevel, 1)} chance to remove {GameBalance.OntogenicRegressionTier1LevelsToConsume} levels from a random Tier 1 mutation and add 1 level to a random Tier 5 or 6 mutation, ignoring prerequisites. If it fails or has no valid target, gain {GameBalance.OntogenicRegressionFailureConsolationPoints} mutation points.\n" +
                             $"<b>Max Level Bonus:</b> Rolls twice, and each swap has a {helper.FormatPercent(GameBalance.OntogenicRegressionMaxLevelTier6Bias, 0)} chance to target Tier 6 instead of Tier 5.",
                flavorText: "The genome unwinds its own early chapters to pay for a later one. What it loses, it does not miss.",
                type: MutationType.OntogenicRegression,
                effectPerLevel: GameBalance.OntogenicRegressionChancePerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier6),
                maxLevel: GameBalance.OntogenicRegressionMaxLevel,
                category: MutationCategory.GeneticDrift,
                tier: MutationTier.Tier6,
                profile: ContentProfile.Of(Cap.TreePivot)
            ),
            new[]
            {
                new MutationPrerequisite(MutationIds.HyperadaptiveDrift, 2)
            },
            new MutationCategoryInvestmentPrerequisite(
                MutationTier.Tier1,
                requiredLevelsPerCategory: 10,
                requiredCategoryCount: 3));
        }
    }
}
