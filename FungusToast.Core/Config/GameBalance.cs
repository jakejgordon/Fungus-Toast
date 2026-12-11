using FungusToast.Core.Mutations;

namespace FungusToast.Core.Config
{
    public static class GameBalance
    {
        // ==================== GLOBAL GAME MECHANICS ====================
        public const int BoardWidth = 160;
        public const int BoardHeight = 160;
        public const int MaxNumberOfRoundsBeforeGameEndTrigger = 75;
        public const float BaseGrowthChance = 0.015f;
        public const float BaseRandomDecayChance = .032f;
        public const int AgeAtWhichDecayChanceIncreases = 10;
        public const float AgeDeathFactorPerGrowthCycle = 0.008f;
        public const int StartingMutationPoints = 5;
        public const int SmallBoardGameEndAreaUpperBound = 2500;
        public const int MediumBoardGameEndAreaUpperBound = 10000;
        public const float SmallBoardGameEndTileOccupancyThreshold = 0.80f;
        public const float MediumBoardGameEndTileOccupancyThreshold = 0.85f;
        public const float LargeBoardGameEndTileOccupancyThreshold = 0.90f;
        public const int TurnsAfterEndGameTileOccupancyThresholdMet = 3;
        public const float MaxEnemyDecayPressurePerCell = 0.25f;
        public const int DefaultSurgeAIAttemptTurnFrequency = 5;
        public const int TotalGrowthCycles = 5;
        public const int DefaultToxinDuration = 6;
        public const float NutrientPatchDensity = 0.005f;
        public const int NutrientPatchMinimumCount = 1;
        public const float NutrientPatchTotalTileMultiplier = 1.15f;
        public const int MinimumStartingSporeDistanceFromPlayableEdge = 3;
        /// <summary>
        /// A relocated starting spore keeps at least this fraction of the shared layout's closest-pair
        /// distance from spores already placed, so moving a spore off the rim cannot crowd a neighbour.
        /// </summary>
        public const float MinimumStartingSporeSpacingLayoutFraction = 0.5f;
        public const float NutrientPatchMinimumDistanceFromStartingSporeWidthFactor = 0.12f;
        public const int NutrientPatchMutationPointReward = 1;
        public const int NutrientPatchClusterMinimumSize = 4;
        public const int NutrientPatchClusterMaximumSize = 12;
        public const int HypervariationPatchClusterMinimumSize = 4;
        public const int HypervariationPatchClusterMaximumSize = 6;
        public const double HypervariationPatchChance = 0.12d;

        // --- NEW: Dynamic random decay scaling (starting at round 10 adds +0.1% per round) ---
        public const int RandomDecayScalingStartRound = 10; // Round at which incremental scaling begins
        public const float RandomDecayAdditionalChancePerRound = 0.001f; // 0.1% per round (expressed as fraction)
        /// <summary>
        /// Returns the additional random decay chance applied on top of BaseRandomDecayChance for the given round.
        /// Round 10 yields one increment (i.e., +RandomDecayAdditionalChancePerRound), round 11 yields two, etc.
        /// </summary>
        public static float GetAdditionalRandomDecayChance(int currentRound)
        {
            if (currentRound < RandomDecayScalingStartRound) return 0f;
            var roundsElapsed = currentRound - RandomDecayScalingStartRound + 1; // inclusive of start round
            return roundsElapsed * RandomDecayAdditionalChancePerRound;
        }

        public static float GetGameEndTileOccupancyThreshold(int boardArea)
        {
            if (boardArea < SmallBoardGameEndAreaUpperBound)
            {
                return SmallBoardGameEndTileOccupancyThreshold;
            }

            if (boardArea < MediumBoardGameEndAreaUpperBound)
            {
                return MediumBoardGameEndTileOccupancyThreshold;
            }

            return LargeBoardGameEndTileOccupancyThreshold;
        }

        // ==================== MUTATION-SPECIFIC CONSTANTS ====================

        // Latent Polymorphism (Tier 4 Genetic Drift)
        // AI keeps this reserve to make banked interest meaningful, except when the game is about to end.
        public const int LatentPolymorphismAiMinimumBankedPoints = 5;
        public const int LatentPolymorphismAiReserveDisabledFinalRounds = 3;
        
        // Mycelial Bloom (Tier 1 Growth)
        public const float MycelialBloomEffectPerLevel = 0.0025f;
        public const float MycelialBloomRandomDecayPenaltyPerLevel = 0.001f;
        public const int MycelialBloomMaxLevel = 150;

        // Homeostatic Harmony (Tier 1 CellularResilience)
        public const float HomeostaticHarmonyEffectPerLevel = 0.003f;
        public const int HomeostaticHarmonyMaxLevel = 100;

        // Mycotoxin Tracer (Tier 1 Fungicide)
        public const float MycotoxinTracerFailedGrowthWeightPerLevel = 0.013f;
        public const float MycotoxinTracerFailureRateWeightPerLevel = 0.8f; // Percentage-based bonus for early game
        public const int MycotoxinTracerTileDuration = 21;
        public const int MycotoxinTracerMaxToxinsDivisor = 60;
        public const int MycotoxinTracerMaxLevel = 50;

        // Mutator Phenotype (Tier 1 GeneticDrift)
        public const float MutatorPhenotypeEffectPerLevel = 0.1f;
        public const int MutatorPhenotypeMaxLevel = 10;

        // Aerated Frontier (Tier 1 Substrate Ecology)
        public const float AeratedFrontierEffectPerLevel = 0.004f;
        public const int AeratedFrontierMaxLevel = 20;
        public const int AeratedFrontierRequiredOpenOrthogonalSpaces = 2;
        // Aerated Frontier is available once a living cell reaches this age.
        public const int AeratedFrontierMinimumEligibleGrowthCycleAge = 5;
        public const float CrustwardTropismEffectPerLevel = 0.0075f;
        public const int CrustwardTropismMaxLevel = 5;
        public const float CompactionPressureEffectPerLevel = 0.02f;
        public const int CompactionPressureMaxLevel = 5;
        public const int CompactionPressureMinimumLegalOrthogonalTargets = 1;
        public const int CompactionPressureMaximumLegalOrthogonalTargets = 2;
        public const float DetritalEnzymesEffectPerLevel = 0.01f;
        public const int DetritalEnzymesMaxLevel = 5;
        public const float DetritalEnzymesDenseDeadMatterBonus = 0.01f;
        public const int DetritalEnzymesDenseDeadMatterRequiredNeighbors = 2;
        public const float ToxinMarginEffectPerLevel = 0.015f;
        public const int ToxinMarginMaxLevel = 5;
        public const float ToxinborneSeedingEffectPerLevel = 0.10f;
        public const int ToxinborneSeedingMaxLevel = 3;
        public const float SubstrateEcologyCombinedGrowthBonusCap = 0.25f;

        // Tendrils (Tier 2 Growth)
        public const float TendrilDiagonalGrowthEffectPerLevel = 0.017f;
        public const float TendrilOrthogonalGrowthPenaltyPerLevel = 0.004f;
        public const float TendrilOrthogonalGrowthMinimumChance = 0.005f;
        public const int TendrilDiagonalGrowthMaxLevel = 10;

        // Chronoresilient Cytoplasm (Tier 2 CellularResilience)
        public const float ChronoresilientCytoplasmEffectPerLevel = 4f;
        public const int ChronoresilientCytoplasmMaxLevel = 15;

        // Mycotoxin Potentiation (Tier 2 Fungicide)
        public const int MycotoxinPotentiationGrowthCycleExtensionPerLevel = 1;
        public const float MycotoxinPotentiationKillChancePerLevel = 0.017f;
        public const int MycotoxinPotentiationMaxLevel = 10;

        // Adaptive Expression (Tier 2 GeneticDrift)
        public const float AdaptiveExpressionEffectPerLevel = 0.19f;
        public const float AdaptiveExpressionSecondPointChancePerLevel = 0.14f; // Chance per level for second point if first is awarded
        public const int AdaptiveExpressionMaxLevel = 5;

        // Mycotoxin Catabolism (Tier 2 GeneticDrift)
        public const float MycotoxinCatabolismCleanupChancePerLevel = 0.03f;
        public const float MycotoxinCatabolismMutationPointChancePerLevel = 0.075f;
        public const int MycotoxinCatabolismMaxMutationPointsPerRound = 3;
        public const int MycotoxinCatabolismMaxLevel = 8;

        // Latent Polymorphism (Tier 4 Genetic Drift)
        public const float LatentPolymorphismInterestRatePerLevel = 0.10f;
        public const int LatentPolymorphismMaxInterestPerRound = 5;
        public const int LatentPolymorphismMaxLevel = 5;

        // Autolytic Surge (Tier 2 MycelialSurges; preserves the HyphalSurge save ID)
        public const float HyphalSurgeEffectPerLevel = .02f;
        public const float HyphalSurgeRandomDecayPenaltyPerLevel = .012f;
        public const int HyphalSurgeMaxLevel = 10;
        public const int HyphalSurgePointsPerActivation = 7;
        public const int HyphalSurgeDurationRounds = 3;
        public const int HyphalSurgePointIncreasePerLevel = 1;

        // Directed vector surge tuning shared by Beacon-targeted projections
        public const int DirectedVectorBaseTiles = 4;
        public const int DirectedVectorTilesPerLevel = 1;
        public const int DirectedVectorCandidateCellsToCheck = 50; // Number of candidate cells to check for origin selection
        public const int DirectedVectorMaxLevel = 5;
        public const int DirectedVectorPointsPerActivation = 5;
        public const int DirectedVectorSurgeDuration = 4;
        public const int DirectedVectorSurgePointIncreasePerLevel = 1;

        // Chemotactic Beacon (Tier 2 MycelialSurges)
        public const int ChemotacticBeaconBaseTiles = 2;
        public const int ChemotacticBeaconTilesPerLevel = DirectedVectorTilesPerLevel;
        public const int ChemotacticBeaconMaxLevel = DirectedVectorMaxLevel;
        public const int ChemotacticBeaconPointsPerActivation = DirectedVectorPointsPerActivation;
        public const int ChemotacticBeaconSurgeDuration = DirectedVectorSurgeDuration;
        public const int ChemotacticBeaconPointIncreasePerLevel = DirectedVectorSurgePointIncreasePerLevel;
        public const int ChemotacticBeaconAiBridgeBufferTiles = 10;
        public const int ChemotacticBeaconAiNutrientPathScore = 10;
        public const int ChemotacticBeaconAiEnemyLivingPathScore = 1;
        public const int ChemotacticBeaconAiDistancePenaltyPerTile = 2;

        // Chitin Fortification (Tier 2 MycelialSurges)
            public const int ChitinFortificationCellsPerLevel = 4; // X: cells fortified per level
        public const int ChitinFortificationDurationRounds = 3; // Y: rounds of protection
        public const int ChitinFortificationMaxLevel = 10;
        public const int ChitinFortificationPointsPerActivation = 2;
        public const int ChitinFortificationSurgeDuration = 3;
        public const int ChitinFortificationPointIncreasePerLevel = 1;

        // Necrotic Clearance (Tier 2 MycelialSurges)
        public const float NecroticClearanceChancePerLevel = 0.05f;
        public const int NecroticClearanceMaxLevel = 3;
        public const int NecroticClearancePointsPerActivation = 5;
        public const int NecroticClearanceSurgeDuration = 3;
        public const int NecroticClearancePointIncreasePerLevel = 1;

        // Necrosporulation (Tier 4 CellularResilience)
        public const float NecrosporulationEffectPerLevel = 0.04f;
        public const int NecrosporulationMaxLevel = 5;

        // Putrefactive Mycotoxin (Tier 3 Fungicide)
        public const float PutrefactiveMycotoxinEffectPerLevel = 0.016f;
        public const int PutrefactiveMycotoxinMaxLevel = 5;

        // Anabolic Inversion (Tier 3 GeneticDrift)
        public const int AnabolicInversionPointsPerUpgrade = 1; 
        public const float AnabolicInversionGapBonusPerLevel = 0.15f;
        public const int AnabolicInversionMaxMutationPointsPerRound = 2; // Cap on Anabolic Inversion points per round
        public const int AnabolicInversionMaxLevel = 3;
        // New distribution threshold constants (fractions of weight span)
        public const float AnabolicInversionHighRewardCutoff = 0.6f; // boundary before 4-5 MP bucket ends
        public const float AnabolicInversionMidRewardCutoff  = 0.8f; // boundary before 3 MP bucket ends
        public const float AnabolicInversionLowRewardCutoff  = 0.9f; // boundary before 2 MP bucket ends
        public const float AnabolicInversionCatabolismCleanupMultiplier = 1f; // Max-level Anabolic Inversion cleanup bonus reduced; no extra multiplier vs larger players' toxins

        // Mycotropic Induction (Tier 3 Growth)
        public const float MycotropicInductionEffectPerLevel = 0.13f;
        public const int MycotropicInductionMaxLevel = 5;

        // Mimetic Resilience (Tier 3 MycelialSurges)
        public const float MimeticResilienceMinimumBoardControlThreshold = 0.01f; // 1%
        public const float MimeticResilienceMinimumCellAdvantageThreshold = 0.20f; // 20%
        public const int MimeticResilienceMaxLevel = 3;
        public const int MimeticResiliencePointsPerActivation = 7;
        public const int MimeticResilienceSurgeDuration = 5;
        public const int MimeticResiliencePointIncreasePerLevel = 1;

        // Competitive Antagonism (Tier 3 MycelialSurge) 
        public const int CompetitiveAntagonismPointsPerActivation = 3;
        public const int CompetitiveAntagonismSurgeDuration = 5;
        public const int CompetitiveAntagonismPointIncreasePerLevel = 1;
        public const int CompetitiveAntagonismMaxLevel = 5;
        public const float CompetitiveAntagonismSporicidalBloomEmptyTileReduction = 0.3f; // Additional 30% empty tile reduction
        public const float CompetitiveAntagonismSporicidalBloomSmallerColonyReduction = 0.75f; // 75% smaller colony tile reduction
        public const float CompetitiveAntagonismNecrophyticBloomSmallerColonyReduction = 0.75f; // 75% smaller colony dead cell reduction

        // AI surge opportunity evaluation (see SurgeOpportunityEvaluator). Values are in "cells":
        // expected cells gained, saved, fortified, or denied over the surge window.
        public const float AiSurgeMinimumValuePerMutationPoint = 0.6f;
        public const float AiSurgeMinimumAbsoluteValue = 2f;
        public const float AiSurgeOffScheduleValueMultiplier = 2f; // Off-schedule planned surges need this much margin over the floor
        public const float AiAutolyticDecayLossWeight = 1.5f; // Corpses are reclaimable holes, so a death costs more than a growth gains
        public const float AiAutolyticMaxDeathSynergyDiscount = 0.75f; // Dead-cell payoffs can discount at most this share of the loss
        public const float AiAutolyticNecrophyticBloomDeathDiscount = 0.25f;
        public const float AiAutolyticDetritalEnzymesDeathDiscount = 0.15f;
        public const float AiChitinValuePerFortifiedCell = 0.5f;
        public const int AiChitinMinimumFullRoundsOfCapacity = 2; // Need enough unfortified cells to fill this many rounds
        public const float AiNecroticContestedClearValue = 1f;
        public const float AiNecroticUncontestedClearValue = 0.35f;
        public const float AiBeaconValuePerPlacement = 1f;
        public const float AiBeaconValuePerEnemyLivingCrossed = 1f; // On top of the placement itself
        public const float AiBeaconValuePerEnemyToxinCrossed = 0.5f;
        public const float AiBeaconValuePerNutrientTile = 1f;
        public const float AiMimeticValuePerPlacement = 1f;
        public const float AiAntagonismValuePerTracerLevelRound = 0.05f;
        public const float AiAntagonismValuePerSporicidalLevelRound = 0.5f;

        // Regenerative Hyphae (Tier 3 CellularResilience)
        public const float RegenerativeHyphaeReclaimChance = 0.03f;
        public const int RegenerativeHyphaeMaxLevel = 5;

        // Creeping Mold (Tier 4 Growth)
        public const float CreepingMoldMoveChancePerLevel = .035f;
        public const int CreepingMoldMaxLevel = 4;

        // Filament Overdrive (Tier 5 Growth)
        public const float FilamentOverdriveTriggerChancePerLevel = 0.10f;
        public const int FilamentOverdriveBonusCells = 2;
        public const int FilamentOverdriveMaxLevelBonusCells = 3;
        public const int FilamentOverdriveMaxLevel = 5;

        // Sporocidal Bloom (Tier 4 Fungicide)
        public const float SporicialBloomEffectPerLevel = .09f;
        public const int SporocidalToxinTileDuration = 13;
        public const int SporicidalBloomMaxLevel = 5;

        // Necrophytic Bloom (Tier 4 GeneticDrift)
        public const int NecrophyticBloomBaseClusterThreshold = 10;
        public const float NecrophyticBloomBaseCompostChance = 0.20f;
        public const int NecrophyticBloomClusterThresholdReductionPerLevel = 1;
        public const float NecrophyticBloomCompostChanceIncreasePerLevel = 0.05f;
        public const int NecrophyticBloomPatchTileReduction = 2;
        public const int NecrophyticBloomMaxPatchSize = 10;
        public const int NecrophyticBloomMaxPatchesPerRound = 2;
        public const int NecrophyticBloomMaxLevel = 5;

        // Necrohyphal Infiltration (Tier 5 CellularResilience)
        public const float NecrohyphalInfiltrationChancePerLevel = 0.007f;
        public const float NecrohyphalInfiltrationCascadeChancePerLevel = 0.075f;
        public const int NecrohyphalInfiltrationMinimumCorpseAgeGrowthCycles = 5;
        public const int NecrohyphalInfiltrationMaxLevel = 5;

        // Necrotoxic Conversion (Tier 5 Fungicide)
        public const float NecrotoxicConversionReclaimChancePerLevel = .06f;
        public const int NecrotoxicConversionMaxLevel = 5;

        // Putrefactive Rejuvenation (Tier 5 Fungicide)
        public const int PutrefactiveRejuvenationAgeReductionPerLevel = 6; // growth cycles
        public const int PutrefactiveRejuvenationEffectRadius = 3;
        public const float PutrefactiveRejuvenationMycotoxinBonusPerLevel = 0.004f;
        public const int PutrefactiveRejuvenationMaxLevel = 4;
        public const int PutrefactiveRejuvenationMaxLevelRangeRadiusMultiplier = 3;

        // Hyperadaptive Drift (Tier 5 GeneticDrift)
        public const float HyperadaptiveDriftHigherTierChancePerLevel = .28f;
        public const float HyperadaptiveDriftBonusTierOneMutationChancePerLevel = .3f;
        public const int HyperadaptiveDriftBonusTierOneMutationFreeUpgradeTimes = 3;
        public const int HyperadaptiveDriftMaxLevel = 3;

        // Catabolic Rebirth (Tier 6 CellularResilience)
        public const float CatabolicRebirthResurrectionChancePerLevel = 0.12f;
        public const int CatabolicRebirthMaxLevel = 3;

        // Putrefactive Cascade (Tier 6 Fungicide)
        public const float PutrefactiveCascadeEffectivenessBonus = 0.0085f; // X% per level boost to Putrefactive Mycotoxin
        public const float PutrefactiveCascadeCascadeChance = 0.28f; // Y% per level chance for cascade
        public const int PutrefactiveCascadeMaxCascadeDepth = 10; // Maximum cascade depth to prevent infinite recursion
        public const int PutrefactiveCascadeMaxLevel = 3;

        // Ontogenic Regression (Tier 6 GeneticDrift)
        public const float OntogenicRegressionChancePerLevel = 0.33f;
        public const int OntogenicRegressionTier1LevelsToConsume = 3;
        public const int OntogenicRegressionMaxLevel = 3;
        public const int OntogenicRegressionFailureConsolationPoints = 3; // Points awarded when regression fails
        public const float OntogenicRegressionMaxLevelTier6Bias = 0.70f; // 20-point max-level bias toward Tier 6 targets when both Tier 5 and Tier 6 are available

        // Hypersystemic Regeneration (Tier 7 CellularResilience)
        public const float HypersystemicRegenerationEffectivenessBonus = 0.015f; // X% per level boost to Regenerative Hyphae
        public const float HypersystemicRegenerationResistanceChance = 0.16f; // Y% per level chance for resistant cells
        public const int HypersystemicRegenerationMaxLevel = 3;

        // Legacy constants (keeping for backward compatibility, can be removed later if not needed)
        public const int AgeResetReductionPerLevel = 5;


        public static class MutationCosts
        {
            public const int Tier1UpgradeCost = 1;
            public const int Tier2UpgradeCost = 2;
            public const int Tier3UpgradeCost = 4;
            public const int Tier4UpgradeCost = 5;
            public const int Tier5UpgradeCost = 6;
            public const int Tier6UpgradeCost = 7;
            public const int Tier7UpgradeCost = 8;

            public static int GetUpgradeCostByTier(MutationTier tier)
            {
                return tier switch
                {
                    MutationTier.Tier1 => Tier1UpgradeCost,
                    MutationTier.Tier2 => Tier2UpgradeCost,
                    MutationTier.Tier3 => Tier3UpgradeCost,
                    MutationTier.Tier4 => Tier4UpgradeCost,
                    MutationTier.Tier5 => Tier5UpgradeCost,
                    MutationTier.Tier6 => Tier6UpgradeCost,
                    MutationTier.Tier7 => Tier7UpgradeCost,
                    _ => Tier6UpgradeCost,
                };
            }
        }


    }
}
