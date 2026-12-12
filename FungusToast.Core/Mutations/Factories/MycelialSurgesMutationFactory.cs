using FungusToast.Core.Config;
using System.Collections.Generic;
using FungusToast.Core.ContentProfiles;
using Cap = FungusToast.Core.ContentProfiles.ContentCapability;
using Cond = FungusToast.Core.ContentProfiles.BoardCondition;

namespace FungusToast.Core.Mutations.Factories
{
    /// <summary>
    /// Factory for creating MycelialSurges category mutations.
    /// </summary>
    public static class MycelialSurgesMutationFactory
    {
        public static void CreateMutations(
            Dictionary<int, Mutation> allMutations,
            Dictionary<int, Mutation> rootMutations,
            MutationBuilderHelper helper)
        {
            // Tier-2
            helper.MakeChild(new Mutation(
                id: MutationIds.HyphalSurge,
                name: "Autolytic Surge",
                description: $"Boosts growth, but more of your cells die.\n\n" +
                             $"<b>Technical:</b> While active ({GameBalance.HyphalSurgeDurationRounds} rounds), each level adds +{helper.FormatPercent(GameBalance.HyphalSurgeEffectPerLevel)} orthogonal growth chance (up / down / left / right) and +{helper.FormatPercent(GameBalance.HyphalSurgeRandomDecayPenaltyPerLevel)} random decay chance. Activation costs {GameBalance.HyphalSurgePointsPerActivation} mutation points plus {GameBalance.HyphalSurgePointIncreasePerLevel} per current level.",
                flavorText: "The colony drives rapid outward growth by dissolving part of its own living network into fresh substrate.",
                type: MutationType.HyphalSurge,
                effectPerLevel: GameBalance.HyphalSurgeEffectPerLevel,
                pointsPerUpgrade: GameBalance.HyphalSurgePointsPerActivation,
                maxLevel: GameBalance.HyphalSurgeMaxLevel,
                category: MutationCategory.MycelialSurges,
                tier: MutationTier.Tier2,
                profile: ContentProfile.Of(Cap.BaseGrowth).Creates(Cond.OwnCellDeaths, Cond.OwnDeadCells),
                isSurge: true,
                surgeDuration: GameBalance.HyphalSurgeDurationRounds,
                pointsPerActivation: GameBalance.HyphalSurgePointsPerActivation,
                pointIncreasePerLevel: GameBalance.HyphalSurgePointIncreasePerLevel
            ),
            new MutationPrerequisite(MutationIds.MycelialBloom, 5)
            );

            helper.MakeChild(new Mutation(
                id: MutationIds.NecroticClearance,
                name: "Necrotic Clearance",
                description:
                    "Clears your dead cells near enemies before they can reclaim them.\n\n" +
                    $"<b>Technical:</b> While active, before each Growth Phase, each living cell has a {helper.FormatPercent(GameBalance.NecroticClearanceChancePerLevel)} chance per level to clear one orthogonally adjacent (up / down / left / right) dead cell you own, with double chance for dead cells next to enemy living cells. Activation costs {GameBalance.NecroticClearancePointsPerActivation} mutation points plus {GameBalance.NecroticClearancePointIncreasePerLevel} per current level.",
                flavorText: "The colony dissolves compromised tissue before rival hyphae can turn it into a foothold.",
                type: MutationType.NecroticClearance,
                effectPerLevel: GameBalance.NecroticClearanceChancePerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier2),
                maxLevel: GameBalance.NecroticClearanceMaxLevel,
                category: MutationCategory.MycelialSurges,
                tier: MutationTier.Tier2,
                profile: ContentProfile.Of(Cap.CorpseDenial).Uses(Cond.OwnDeadCells).Removes(Cond.OwnDeadCells),
                isSurge: true,
                surgeDuration: GameBalance.NecroticClearanceSurgeDuration,
                pointsPerActivation: GameBalance.NecroticClearancePointsPerActivation,
                pointIncreasePerLevel: GameBalance.NecroticClearancePointIncreasePerLevel
            ),
            new MutationPrerequisite(MutationIds.HomeostaticHarmony, 5)
            );

            helper.MakeChild(new Mutation(
                id: MutationIds.ChemotacticBeacon,
                name: "Chemotactic Beacon",
                description:
                    $"Marks a tile and grows a straight line of cells toward it.\n\n" +
                    $"<b>Technical:</b> On activation, mark an empty non-nutrient tile. At the end of each Growth Phase while active, grow {GameBalance.ChemotacticBeaconBaseTiles} + {GameBalance.ChemotacticBeaconTilesPerLevel}/level cells in a line from your starting spore toward the marker, starting past your furthest cell on that line. After reaching the marker, growth spirals clockwise around it. Growth overgrows toxins, reclaims dead cells, infests enemy living cells, and colonizes empty tiles, but stops at rot.",
                flavorText: "A volatile lure condenses over bare substrate, exhaling a phantom food trail that bends the colony's advance while the beacon itself slowly evaporates.",
                type: MutationType.ChemotacticBeacon,
                effectPerLevel: GameBalance.ChemotacticBeaconTilesPerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier2),
                maxLevel: GameBalance.ChemotacticBeaconMaxLevel,
                category: MutationCategory.MycelialSurges,
                tier: MutationTier.Tier2,
                profile: ContentProfile.Of(Cap.RemotePlacement).Uses(Cond.OpenSpace),
                isSurge: true,
                surgeDuration: GameBalance.ChemotacticBeaconSurgeDuration,
                pointsPerActivation: GameBalance.ChemotacticBeaconPointsPerActivation,
                pointIncreasePerLevel: GameBalance.ChemotacticBeaconPointIncreasePerLevel
            ),
            new MutationPrerequisite(MutationIds.MycelialBloom, 7)
            );

            // Tier-3
            helper.MakeChild(new Mutation(
                id: MutationIds.MimeticResilience,
                name: "Mimetic Resilience",
                description:
                    $"Copies Resistant cells from stronger enemies.\n\n" +
                    $"<b>Technical:</b> While active, targets enemies with {helper.FormatPercent(GameBalance.MimeticResilienceMinimumCellAdvantageThreshold, 1)}+ more living cells and {helper.FormatPercent(GameBalance.MimeticResilienceMinimumBoardControlThreshold, 1)}+ board control. Around each of their Resistant cells, place one of your Resistant cells within level + 1 tiles (including diagonals): infest enemy living cells first, then overgrow enemy toxins, colonize empty tiles, or reclaim dead cells. Each success makes later attempts against that enemy 5% less likely, up to 20 successes per Growth Phase. Activation costs {GameBalance.MimeticResiliencePointsPerActivation} mutation points plus {GameBalance.MimeticResiliencePointIncreasePerLevel} per level.",
                flavorText: "The colony copies the hardened tissue of whichever rival is winning, and plants it in their territory.",
                type: MutationType.MimeticResilience,
                effectPerLevel: 1.0f, // Static effect: always 1 placement per qualifying target player
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier3),
                maxLevel: GameBalance.MimeticResilienceMaxLevel,
                category: MutationCategory.MycelialSurges,
                tier: MutationTier.Tier3,
                profile: ContentProfile.Of(Cap.ResistantCells, Cap.LeaderFocus).Uses(Cond.EnemyResistantCells, Cond.FallingBehind).Creates(Cond.OwnResistantCells),
                isSurge: true,
                surgeDuration: GameBalance.MimeticResilienceSurgeDuration,
                pointsPerActivation: GameBalance.MimeticResiliencePointsPerActivation,
                pointIncreasePerLevel: GameBalance.MimeticResiliencePointIncreasePerLevel,
                aiTags: MutationAITags.CatchUp
            ),
            new MutationPrerequisite(MutationIds.ChitinFortification, 1),
            new MutationPrerequisite(MutationIds.MycotoxinTracer, 10)
            );

            helper.MakeChild(new Mutation(
                id: MutationIds.CompetitiveAntagonism,
                name: "Competitive Antagonism",
                description:
                    $"Aims your toxins at the largest colonies.\n\n" +
                    $"<b>Technical:</b> While active, Mycotoxin Tracer targets tiles next to larger colonies first, and Sporicidal Bloom drops far fewer spores on empty tiles and smaller colonies. Activation costs {GameBalance.CompetitiveAntagonismPointsPerActivation} mutation points plus {GameBalance.CompetitiveAntagonismPointIncreasePerLevel} per level.",
                flavorText: "Chemoreceptors tune to the scent of the largest rival colony, and the toxin output follows.",
                type: MutationType.CompetitiveAntagonism,
                effectPerLevel: 1.0f, // Effect strength per level
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier3),
                maxLevel: GameBalance.CompetitiveAntagonismMaxLevel,
                category: MutationCategory.MycelialSurges,
                tier: MutationTier.Tier3,
                profile: ContentProfile.Of(Cap.LeaderFocus).Amplifies(Cap.ToxinPlacement).Uses(Cond.FallingBehind),
                isSurge: true,
                surgeDuration: GameBalance.CompetitiveAntagonismSurgeDuration,
                pointsPerActivation: GameBalance.CompetitiveAntagonismPointsPerActivation,
                pointIncreasePerLevel: GameBalance.CompetitiveAntagonismPointIncreasePerLevel,
                aiTags: MutationAITags.CatchUp
            ),
            new MutationPrerequisite(MutationIds.MycotoxinTracer, 15)
            );

            helper.MakeChild(new Mutation(
                id: MutationIds.ChitinFortification,
                name: "Chitin Fortification",
                description:
                    $"Makes part of your colony permanently Resistant.\n\n" +
                    $"<b>Technical:</b> While active, before each Growth Phase, {GameBalance.ChitinFortificationCellsPerLevel} random non-Resistant living cells per level become Resistant for the rest of the game. Resistant cells cannot be killed, infested, or poisoned. Activation costs {GameBalance.ChitinFortificationPointsPerActivation} mutation points plus {GameBalance.ChitinFortificationPointIncreasePerLevel} per level.",
                flavorText: "Rapid chitin synthesis sheathes a few cells in armor that outlasts the surge that made it.",
                type: MutationType.ChitinFortification,
                effectPerLevel: GameBalance.ChitinFortificationCellsPerLevel,
                pointsPerUpgrade: GameBalance.MutationCosts.GetUpgradeCostByTier(MutationTier.Tier2),
                maxLevel: GameBalance.ChitinFortificationMaxLevel,
                category: MutationCategory.MycelialSurges,
                tier: MutationTier.Tier2,
                profile: ContentProfile.Of(Cap.ResistantCells).Creates(Cond.OwnResistantCells),
                isSurge: true,
                surgeDuration: GameBalance.ChitinFortificationSurgeDuration,
                pointsPerActivation: GameBalance.ChitinFortificationPointsPerActivation,
                pointIncreasePerLevel: GameBalance.ChitinFortificationPointIncreasePerLevel
            ),
            new MutationPrerequisite(MutationIds.HomeostaticHarmony, 5)
            );
        }
    }
}
