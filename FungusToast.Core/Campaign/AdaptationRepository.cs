using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using FungusToast.Core.Config;
using FungusToast.Core.Players;

namespace FungusToast.Core.Campaign
{
    /// <summary>
    /// Static adaptation catalog for campaign progression rewards.
    /// </summary>
    public static class AdaptationRepository
    {
        private static readonly string mycotoxicHaloPercent =
            (AdaptationGameBalance.MycotoxicHaloOrthogonalKillChanceBonus * 100f).ToString("0.0", CultureInfo.InvariantCulture);
        private static readonly string mycotoxicLashPercent =
            (AdaptationGameBalance.MycotoxicLashToxinDropKillChance * 100f).ToString("0.0", CultureInfo.InvariantCulture);
        private static readonly string vesicleBurstPercent =
            (AdaptationGameBalance.VesicleBurstExpiredToxinPopChance * 100f).ToString("0.0", CultureInfo.InvariantCulture);
        private static readonly string retrogradeBloomLostLevels =
            AdaptationGameBalance.RetrogradeBloomTier1LevelsLost.ToString(CultureInfo.InvariantCulture);
        private static readonly string retrogradeBloomGainedLevels =
            AdaptationGameBalance.RetrogradeBloomTier5LevelsGained.ToString(CultureInfo.InvariantCulture);
        private static readonly string hyphalPrimingLevelsGranted =
            AdaptationGameBalance.HyphalPrimingLevelsGranted.ToString(CultureInfo.InvariantCulture);
        private static readonly string tropicLysisRadius =
            AdaptationGameBalance.TropicLysisRadius.ToString(CultureInfo.InvariantCulture);

        // Starting adaptation computed description strings
        private static readonly string obliqueFilamentOrthogonalPercent =
            (AdaptationGameBalance.ObliqueFilamentOrthogonalPenalty * 100f).ToString("0.0", CultureInfo.InvariantCulture);
        private static readonly string obliqueFilamentDiagonalPercent =
            (AdaptationGameBalance.ObliqueFilamentDiagonalBonus * 100f).ToString("0.00", CultureInfo.InvariantCulture);
        private static readonly int centripetalShiftTiles =
            (int)Math.Ceiling(GameBalance.BoardWidth * AdaptationGameBalance.CentripetalGerminationShiftFactor);
        private static readonly string putrefactiveResiliencePercent =
            (AdaptationGameBalance.PutrefactiveResilienceKillChanceReduction * 100f).ToString("0", CultureInfo.InvariantCulture);

        private static readonly ReadOnlyCollection<AdaptationDefinition> all =
            new ReadOnlyCollection<AdaptationDefinition>(
                new List<AdaptationDefinition>
                {
                    new AdaptationDefinition(
                        "adaptation_1",
                        "Conidial Relay",
                        $"At the end of round {AdaptationGameBalance.ConidialRelayTriggerRound}, your starting spore moves to a random unoccupied tile.",
                        "conidial_relay"),
                    new AdaptationDefinition(
                        "adaptation_2",
                        "Hyphal Economy",
                        $"For the rest of the campaign, Mycelial Surges cost {AdaptationGameBalance.HyphalEconomySurgeCostReduction} fewer mutation {(AdaptationGameBalance.HyphalEconomySurgeCostReduction == 1 ? "point" : "points")} to activate.",
                        "hyphal_economy"),
                    new AdaptationDefinition(
                        "adaptation_3",
                        "Mycotoxic Halo",
                        $"For the rest of the campaign, your toxins gain +{mycotoxicHaloPercent}% chance to kill each orthogonally adjacent (up / down / left / right) enemy living cell in the Decay Phase. Stacks with Mycotoxin Potentiation.",
                        "mycotoxic_halo"),
                    new AdaptationDefinition(
                        "adaptation_4",
                        "Mycotoxic Lash",
                        $"For the rest of the campaign, each new toxin you place has a {mycotoxicLashPercent}% chance to kill one orthogonally adjacent (up / down / left / right) enemy living cell.",
                        "mycotoxic_lash"),
                    new AdaptationDefinition(
                        AdaptationIds.RetrogradeBloom,
                        "Retrograde Bloom",
                        $"At the start of round {AdaptationGameBalance.RetrogradeBloomTriggerRound}, {retrogradeBloomLostLevels} random Tier 1 mutation levels are lost and {retrogradeBloomGainedLevels} random Tier 5 mutation level is gained for free.",
                        "retrograde_bloom"),
                    new AdaptationDefinition(
                        AdaptationIds.AegisHyphae,
                        "Aegis Hyphae",
                        $"Each round, the first {(AdaptationGameBalance.AegisHyphaeCellsPerRound == 1 ? "cell you grow becomes" : AdaptationGameBalance.AegisHyphaeCellsPerRound + " cells you grow become")} Resistant.",
                        "aegis_hyphae"),
                    new AdaptationDefinition(
                        AdaptationIds.SaprophageRing,
                        "Saprophage Ring",
                        "For the rest of the campaign, your cells that die orthogonally adjacent (up / down / left / right) to one of your Resistant cells are cleared, leaving the tile empty instead of a dead cell.",
                        "saprophage_ring"),
                    new AdaptationDefinition(
                        AdaptationIds.MarginalClamp,
                        "Marginal Clamp",
                        "For the rest of the campaign, whenever one of your living cells grows, each orthogonally adjacent (up / down / left / right) enemy living cell or toxin on the board edge (the crust) is cleared. Resistant cells are unaffected.",
                        "marginal_clamp"),
                    new AdaptationDefinition(
                        AdaptationIds.ApicalYield,
                        "Apical Yield",
                        $"For the rest of the campaign, whenever one of your mutations reaches max level, gain {AdaptationGameBalance.ApicalYieldMutationPointAward} mutation points.",
                        "apical_yield"),
                    new AdaptationDefinition(
                        AdaptationIds.CrustalCallus,
                        "Crustal Callus",
                        "For the rest of the campaign, whenever one of your living cells establishes itself on the board edge (the crust), it becomes Resistant.",
                        "crustal_callus"),
                    new AdaptationDefinition(
                        AdaptationIds.DistalSpore,
                        "Distal Spore",
                        $"At the start of round {AdaptationGameBalance.DistalSporeTriggerRound}, a Resistant cell grows from your starting spore into the farthest corner of the board, replacing any non-Resistant occupant. If that corner is already Resistant, it takes the nearest non-Resistant tile instead.",
                        "distal_spore"),
                    new AdaptationDefinition(
                        AdaptationIds.AscusPrimacy,
                        "Ascus Primacy",
                        "For the rest of the campaign, you always draft first in Mycovariant drafts.",
                        "ascus_primacy"),
                    new AdaptationDefinition(
                        AdaptationIds.SporeSalvo,
                        "Spore Salvo",
                        "At the start of the game, your starting spore launches toxins that toxify the nearest empty tile beside each enemy starting spore.",
                        "spore_salvo",
                        isLocked: true,
                        requiredMoldinessUnlockLevel: 1),
                    new AdaptationDefinition(
                        AdaptationIds.HyphalBridge,
                        "Hyphal Bridge",
                        $"At the end of round {AdaptationGameBalance.HyphalBridgeTriggerRound}, {AdaptationGameBalance.HyphalBridgeCellCount} living cells drop at equal intervals on the line between your starting spore and the nearest enemy starting spore, replacing any non-Resistant occupant.",
                        "hyphal_bridge",
                        isLocked: true,
                        requiredMoldinessUnlockLevel: 1),
                    new AdaptationDefinition(
                        AdaptationIds.VesicleBurst,
                        "Vesicle Burst",
                        $"For the rest of the campaign, each of your expired toxins has a {vesicleBurstPercent}% chance to pop, poisoning orthogonally adjacent (up / down / left / right) non-Resistant enemy living cells and toxifying adjacent empty tiles, dead cells, and enemy toxins.",
                        "vesicle_burst",
                        isLocked: true,
                        requiredMoldinessUnlockLevel: 1),
                    new AdaptationDefinition(
                        AdaptationIds.RhizomorphicHunger,
                        "Rhizomorphic Hunger",
                        $"For the rest of the campaign, orthogonal (up / down / left / right) growth attempts onto a nutrient patch gain +{(int)(AdaptationGameBalance.RhizomorphicHungerGrowthBonus * 100)}% growth chance, and claimed patches pay out as if one tile larger.",
                        "rhizomorphic_hunger"),
                    new AdaptationDefinition(
                        AdaptationIds.MycelialCrescendo,
                        "Mycelial Crescendo",
                        $"At the start of the Mutation Phase in rounds {AdaptationGameBalance.MycelialCrescendoFirstTriggerRound} and {AdaptationGameBalance.MycelialCrescendoSecondTriggerRound}, a random inactive Mycelial Surge activates for free.",
                        "mycelial_crescendo"),
                    new AdaptationDefinition(
                        AdaptationIds.OssifiedAdvance,
                        "Ossified Advance",
                        $"For the rest of the campaign, each of your Resistant cells gains +{(int)(AdaptationGameBalance.OssifiedAdvanceOrthogonalBonus * 100)}% orthogonal growth chance (up / down / left / right).",
                        "ossified_advance"),
                    new AdaptationDefinition(
                        AdaptationIds.ConidiaAscent,
                        "Conidia Ascent",
                        $"At the start of round {AdaptationGameBalance.ConidiaAscentTriggerRound}, if you have a 3x3 block of non-Resistant living cells and an empty 2x2 opening, the block dies and a new 2x2 colony colonizes a random empty 2x2 opening.",
                        "conidia_ascent"),
                    new AdaptationDefinition(
                        AdaptationIds.HyphalPriming,
                        "Hyphal Priming",
                        $"At the start of round {AdaptationGameBalance.HyphalPrimingTriggerRound}'s Mutation Phase, a random Tier 2 mutation outside Mycelial Surges gains {hyphalPrimingLevelsGranted} free levels, ignoring prerequisites.",
                        "hyphal_priming",
                        isLocked: true,
                        requiredMoldinessUnlockLevel: 1),
                    new AdaptationDefinition(
                        AdaptationIds.TropicLysis,
                        "Tropic Lysis",
                        $"After each Mycovariant draft in which you drafted a Mycovariant, clear all enemy cells, dead cells, and toxins within {tropicLysisRadius} tiles (including diagonals) of your starting spore and your active Chemotactic Beacon marker. Enemy Resistant cells are unaffected.",
                        "tropic_lysis",
                        isLocked: true,
                        requiredMoldinessUnlockLevel: 1),
                    new AdaptationDefinition(
                        AdaptationIds.PrimePulse,
                        "Prime Pulse",
                        $"Each game, one payout is picked at random: {AdaptationGameBalance.PrimePulseFirstTriggerRound} mutation points on round {AdaptationGameBalance.PrimePulseFirstTriggerRound}, {AdaptationGameBalance.PrimePulseSecondTriggerRound} on round {AdaptationGameBalance.PrimePulseSecondTriggerRound}, or {AdaptationGameBalance.PrimePulseThirdTriggerRound} on round {AdaptationGameBalance.PrimePulseThirdTriggerRound}, at the start of that Mutation Phase.",
                        "prime_pulse",
                        isLocked: true,
                        requiredMoldinessUnlockLevel: 1),
                    new AdaptationDefinition(
                        AdaptationIds.HyphalEcho,
                        "Hyphal Echo",
                        $"For the rest of the campaign, your Mycelial Surges last {AdaptationGameBalance.HyphalEchoSurgeDurationBonus} additional round{(AdaptationGameBalance.HyphalEchoSurgeDurationBonus == 1 ? string.Empty : "s")}.",
                        "hyphal_echo",
                        isLocked: true,
                        requiredMoldinessUnlockLevel: 32),
                    // Starting adaptations - assigned by mold selection, never offered in mid-run drafts
                    new AdaptationDefinition(
                        AdaptationIds.ObliqueFilament,
                        "Oblique Filament",
                        $"Your growth trades -{obliqueFilamentOrthogonalPercent}% orthogonal chance (up / down / left / right) for +{obliqueFilamentDiagonalPercent}% chance in each diagonal direction.",
                        "oblique_filament",
                        isStartingAdaptation: true),
                    new AdaptationDefinition(
                        AdaptationIds.ThanatrophicRebound,
                        "Thanatrophic Rebound",
                        $"The first {AdaptationGameBalance.ThanatrophicReboundReclaimCount} times one of your living cells dies, it is immediately reclaimed as a Resistant cell.",
                        "thanatrophic_rebound",
                        isStartingAdaptation: true),
                    new AdaptationDefinition(
                        AdaptationIds.ToxinPrimacy,
                        "Toxin Primacy",
                        $"Your colony starts the game with Mycotoxin Tracer already at level {AdaptationGameBalance.ToxinPrimacyStartingLevel}.",
                        "toxin_primacy",
                        isStartingAdaptation: true),
                    new AdaptationDefinition(
                        AdaptationIds.CentripetalGermination,
                        "Centripetal Germination",
                        $"Your starting spore is placed {centripetalShiftTiles} tiles closer to the center of the board.",
                        "centripetal_germination",
                        isStartingAdaptation: true),
                    new AdaptationDefinition(
                        AdaptationIds.SignalEconomy,
                        "Signal Economy",
                        $"Your Tier 2 Mycelial Surges (Autolytic Surge, Necrotic Clearance, Chemotactic Beacon, and Chitin Fortification) cost {AdaptationGameBalance.SignalEconomyTier2SurgeCostReduction} fewer mutation {(AdaptationGameBalance.SignalEconomyTier2SurgeCostReduction == 1 ? "point" : "points")} to activate.",
                        "signal_economy",
                        isStartingAdaptation: true),
                    new AdaptationDefinition(
                        AdaptationIds.LiminalSporemeal,
                        "Liminal Sporemeal",
                        $"At the start of the game, a {AdaptationGameBalance.LiminalSporemealPatchSize}-tile Sporemeal Patch is placed near the board edge (the crust) closest to your starting spore.",
                        "liminal_sporemeal",
                        isStartingAdaptation: true),
                    new AdaptationDefinition(
                        AdaptationIds.PutrefactiveResilience,
                        "Putrefactive Resilience",
                        $"Putrefactive Mycotoxin and Mycotoxin Potentiation have {putrefactiveResiliencePercent} percentage points less chance to kill your cells.",
                        "putrefactive_resilience",
                        isStartingAdaptation: true),
                    new AdaptationDefinition(
                        AdaptationIds.CompoundReserve,
                        "Compound Reserve",
                        $"When you bank {AdaptationGameBalance.CompoundReserveBankingThreshold}+ mutation points in a turn, gain {AdaptationGameBalance.CompoundReserveBonusPoints} bonus mutation {(AdaptationGameBalance.CompoundReserveBonusPoints == 1 ? "point" : "points")}.",
                        "compound_reserve",
                        isStartingAdaptation: true),
                });

        public static IReadOnlyList<AdaptationDefinition> All => all;

        public static int GetCentripetalGerminationShiftTiles(int boardWidth)
        {
            int safeBoardWidth = Math.Max(1, boardWidth);
            return (int)Math.Ceiling(safeBoardWidth * AdaptationGameBalance.CentripetalGerminationShiftFactor);
        }

        public static string GetTooltipDescription(AdaptationDefinition adaptation, int boardWidth)
        {
            if (adaptation == null)
            {
                return string.Empty;
            }

            if (string.Equals(adaptation.Id, AdaptationIds.CentripetalGermination, StringComparison.Ordinal))
            {
                int shiftTiles = GetCentripetalGerminationShiftTiles(boardWidth);
                string tileLabel = shiftTiles == 1 ? "tile" : "tiles";
                return $"Your starting spore is placed {shiftTiles} {tileLabel} closer to the center of the board.";
            }

            return adaptation.Description;
        }

        public static string GetTooltipDescription(PlayerAdaptation playerAdaptation, int boardWidth)
        {
            if (playerAdaptation?.Adaptation == null)
            {
                return string.Empty;
            }

            if (string.Equals(playerAdaptation.Adaptation.Id, AdaptationIds.PrimePulse, StringComparison.Ordinal))
            {
                return GetPrimePulseTooltipDescription(playerAdaptation);
            }

            return GetTooltipDescription(playerAdaptation.Adaptation, boardWidth);
        }

        private static string GetPrimePulseTooltipDescription(PlayerAdaptation playerAdaptation)
        {
            if (!playerAdaptation.HasRuntimeValue)
            {
                return playerAdaptation.Adaptation.Description;
            }

            int triggerRound = playerAdaptation.RuntimeValue;
            string pointLabel = triggerRound == 1 ? "point" : "points";
            return playerAdaptation.HasTriggered
                ? $"This stage's pulse triggered on round {triggerRound}, granting {triggerRound} mutation {pointLabel} at the start of that Mutation Phase."
                : $"This stage's pulse will trigger on round {triggerRound}, granting {triggerRound} mutation {pointLabel} at the start of that Mutation Phase.";
        }

        public static bool TryGetById(string id, out AdaptationDefinition adaptation)
        {
            adaptation = all.FirstOrDefault(x => string.Equals(x.Id, id, StringComparison.Ordinal));
            return adaptation != null;
        }
    }
}
