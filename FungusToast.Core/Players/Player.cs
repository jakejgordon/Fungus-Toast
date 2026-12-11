using FungusToast.Core.AI;
using FungusToast.Core.Board;
using FungusToast.Core.Campaign;
using FungusToast.Core.Config;
using FungusToast.Core.Mycovariants;
using FungusToast.Core.Death;
using FungusToast.Core.Growth;
using FungusToast.Core.Metrics;
using FungusToast.Core.Mutations;
using FungusToast.Core.Phases;
using System;
using System.Collections.Generic;
using System.Linq;
using FungusToast.Core.Logging;
using FungusToast.Core.Common;

namespace FungusToast.Core.Players
{
    public class Player
    {
        private static readonly IRandomSource rng = new SystemRandomSource(new System.Random());
        private static readonly ICoreBalance balance = new DefaultCoreBalance();

        public int PlayerId { get; }
        public string PlayerName { get; }
        private PlayerTypeEnum playerType;
        public PlayerTypeEnum PlayerType { get => playerType; }
        public void SetPlayerType(PlayerTypeEnum type) => playerType = type;
        public int MutationPoints { get; set; }

        public Dictionary<int, PlayerMutation> PlayerMutations { get; } = new();

        public List<PlayerMycovariant> PlayerMycovariants { get; } = new();

        public List<PlayerAdaptation> PlayerAdaptations { get; } = new();

        public List<int> ControlledTileIds { get; } = new();

        public bool IsActive { get; set; }
        public int Score { get; set; }

        public bool WantsToBankPointsThisTurn { get; set; }

        /// <summary>
        /// Ephemeral flag used during mycovariant draft scoring to indicate that this player is the
        /// final AI drafter in the current draft order.
        /// </summary>
        public bool IsLastAiMycovariantDrafterForCurrentDraft { get; set; }

        private int baseMutationPoints = GameBalance.StartingMutationPoints;

        public IMutationSpendingStrategy? MutationStrategy { get; private set; }

        public int? StartingTileId { get; private set; }

        /// <summary>
        /// Sets the starting tile ID for this player. Can only be set once.
        /// </summary>
        public void SetStartingTile(int tileId)
        {
            if (!StartingTileId.HasValue) // Only set once
                StartingTileId = tileId;
        }

        public void RelocateStartingTile(int tileId)
        {
            StartingTileId = tileId;
        }

        // ------------------- SURGE STATE TRACKING -------------------

        public class ActiveSurgeInfo
        {
            public int MutationId { get; }
            public int Level { get; }
            public int TurnsRemaining { get; private set; }

            public ActiveSurgeInfo(int mutationId, int level, int duration)
            {
                MutationId = mutationId;
                Level = level;
                TurnsRemaining = duration;
            }

            public void AddTurns(int additionalTurns)
            {
                if (additionalTurns > 0)
                {
                    TurnsRemaining += additionalTurns;
                }
            }

            public void TickDown() => TurnsRemaining--;
            public bool IsExpired => TurnsRemaining <= 0;
        }

        // Only one surge of each type per player at a time
        // Key = MutationId
        public Dictionary<int, ActiveSurgeInfo> ActiveSurges { get; } = new();

        public bool IsSurgeActive(int mutationId) => ActiveSurges.ContainsKey(mutationId);

        public int GetSurgeTurnsRemaining(int mutationId)
            => ActiveSurges.TryGetValue(mutationId, out var surge) ? surge.TurnsRemaining : 0;

        /// <summary>
        /// Call at the end of the round (after the decay phase) to tick down all surges.
        /// Removes surges with 0 turns remaining.
        /// </summary>
        public void TickDownActiveSurges()
        {
            var expired = new List<int>();
            foreach (var kv in ActiveSurges.Values)
            {
                kv.TickDown();
                if (kv.IsExpired)
                    expired.Add(kv.MutationId);
            }
            foreach (var id in expired)
                ActiveSurges.Remove(id);
        }

        // Optional: Remove a specific surge (e.g., on game end, mutation loss, etc.)
        public void RemoveActiveSurge(int mutationId)
        {
            ActiveSurges.Remove(mutationId);
        }

        // -----------------------------------------------------------------------

        public Player(int playerId, string playerName, PlayerTypeEnum playerType)
        {
            PlayerId = playerId;
            PlayerName = playerName;
            this.playerType = playerType;
        }

        /* ---------------- Mutation-point helpers ---------------- */

        public void SetBaseMutationPoints(int amount) => baseMutationPoints = amount;
        public int GetBaseMutationPointIncome() => baseMutationPoints;
        public int GetMutationPointIncome() => GetBaseMutationPointIncome();
        public void SetMutationStrategy(IMutationSpendingStrategy? strat) => MutationStrategy = strat;

        /* ---------------- Growth / death chance --------------- */

        public float GetEffectiveGrowthChance()
        {
            float chance = GameBalance.BaseGrowthChance + GetMutationEffect(MutationType.GrowthChance) + GetMutationEffect(MutationType.HyphalSurge);
            if (HasAdaptation(AdaptationIds.ObliqueFilament))
                chance -= AdaptationGameBalance.ObliqueFilamentOrthogonalPenalty;
            return chance;
        }

        /// <summary>
        /// Current random-decay chance before cell-age risk. This is the same value used by the
        /// decay engine and includes round scaling plus active growth/fragility tradeoffs.
        /// </summary>
        public float GetEffectiveRandomDecayChance(int currentRound)
        {
            float harmonyReduction = GetMutationEffect(MutationType.DefenseSurvival);
            float mycelialBloomPenalty = GetMutationLevel(MutationIds.MycelialBloom)
                * GameBalance.MycelialBloomRandomDecayPenaltyPerLevel;
            float autolyticSurgePenalty = IsSurgeActive(MutationIds.HyphalSurge)
                ? GetMutationLevel(MutationIds.HyphalSurge) * GameBalance.HyphalSurgeRandomDecayPenaltyPerLevel
                : 0f;

            return Math.Max(
                0f,
                GameBalance.BaseRandomDecayChance
                + GameBalance.GetAdditionalRandomDecayChance(currentRound)
                + mycelialBloomPenalty
                + autolyticSurgePenalty
                - harmonyReduction);
        }

        /// <summary>
        /// Homeostatic Harmony's random/age decay reduction. Retained as the exported simulation
        /// metric even though the full random-decay chance is available separately.
        /// </summary>
        public float GetEffectiveSelfDeathChance()
        {
            return GetMutationEffect(MutationType.DefenseSurvival);
        }

        /* ---------------- Diagonal growth helpers ------------- */

        public float GetDiagonalGrowthChance(DiagonalDirection dir)
        {
            float bonus = HasAdaptation(AdaptationIds.ObliqueFilament) ? AdaptationGameBalance.ObliqueFilamentDiagonalBonus : 0f;
            return dir switch
            {
                DiagonalDirection.Northwest => GetMutationEffect(MutationType.GrowthDiagonal_NW) + bonus,
                DiagonalDirection.Northeast => GetMutationEffect(MutationType.GrowthDiagonal_NE) + bonus,
                DiagonalDirection.Southeast => GetMutationEffect(MutationType.GrowthDiagonal_SE) + bonus,
                DiagonalDirection.Southwest => GetMutationEffect(MutationType.GrowthDiagonal_SW) + bonus,
                _ => 0f
            };
        }

        /* ---------------- Mutation level / effect ------------- */

        public int GetMutationLevel(int mutationId) =>
            PlayerMutations.TryGetValue(mutationId, out var pm) ? pm.CurrentLevel : 0;

        public float GetMutationEffect(MutationType type) =>
            PlayerMutations.Values.Where(pm => pm.Mutation.Type == type)
                                  .Sum(pm => pm.GetEffect());

        public PlayerAdaptation? GetAdaptation(string adaptationId) =>
            PlayerAdaptations.FirstOrDefault(x => string.Equals(x.Adaptation.Id, adaptationId, StringComparison.Ordinal));

        public bool HasAdaptation(string adaptationId) => GetAdaptation(adaptationId) != null;

        public bool TryAddAdaptation(AdaptationDefinition adaptation)
        {
            if (adaptation == null || HasAdaptation(adaptation.Id))
            {
                return false;
            }

            PlayerAdaptations.Add(new PlayerAdaptation(PlayerId, adaptation));

            if (string.Equals(adaptation.Id, AdaptationIds.HyphalEcho, StringComparison.Ordinal))
            {
                ExtendActiveSurgesDuration(AdaptationGameBalance.HyphalEchoSurgeDurationBonus);
            }

            return true;
        }

        public int GetSurgeDurationBonus(Mutation mutation)
        {
            if (mutation == null || !mutation.IsSurge)
            {
                return 0;
            }

            if (HasAdaptation(AdaptationIds.HyphalEcho)
                && mutation.Category == MutationCategory.MycelialSurges)
            {
                return AdaptationGameBalance.HyphalEchoSurgeDurationBonus;
            }

            return 0;
        }

        public int GetSurgeDuration(Mutation mutation)
        {
            if (mutation == null)
            {
                return 0;
            }

            return Math.Max(0, mutation.SurgeDuration + GetSurgeDurationBonus(mutation));
        }

        private void ExtendActiveSurgesDuration(int additionalTurns)
        {
            if (additionalTurns <= 0)
            {
                return;
            }

            foreach (var activeSurge in ActiveSurges.Values)
            {
                activeSurge.AddTurns(additionalTurns);
            }
        }

        public int GetMutationPointCost(Mutation mutation)
        {
            if (!mutation.IsSurge)
            {
                return mutation.PointsPerUpgrade;
            }

            int currentLevel = GetMutationLevel(mutation.Id);
            int activationCost = mutation.GetSurgeActivationCost(currentLevel);

            if (HasAdaptation(AdaptationIds.HyphalEconomy)
                && mutation.Category == MutationCategory.MycelialSurges)
            {
                activationCost -= AdaptationGameBalance.HyphalEconomySurgeCostReduction;
            }

            if (HasAdaptation(AdaptationIds.SignalEconomy)
                && mutation.IsSurge
                && mutation.Tier == MutationTier.Tier2)
            {
                activationCost -= AdaptationGameBalance.SignalEconomyTier2SurgeCostReduction;
            }

            return Math.Max(0, activationCost);
        }

        /* ---------------- Upgrade API ------------------------- */

        public event Action<Player>? MutationsChanged; // Unified event for any mutation level change (manual, surge, auto, regression)

        private void UpdateDependentPrerequisiteBookkeeping(Mutation upgradedMutation, int currentRound)
        {
            foreach (var dependent in MutationRegistry.All.Values)
            {
                if (!MutationPrerequisiteEvaluator.CouldBeAffectedByUpgrade(dependent, upgradedMutation))
                    continue;

                if (!MutationPrerequisiteEvaluator.AreAllMet(dependent, this))
                    continue;

                if (!PlayerMutations.ContainsKey(dependent.Id))
                    PlayerMutations[dependent.Id] = new PlayerMutation(PlayerId, dependent.Id, dependent);

                var dependentPlayerMutation = PlayerMutations[dependent.Id];
                if (dependentPlayerMutation.PrereqMetRound == null)
                    dependentPlayerMutation.PrereqMetRound = currentRound;
            }
        }

        private bool TryActivateSurgeInternal(
            Mutation mutation,
            ISimulationObserver simulationObserver,
            int currentRound,
            int? reservedActivationCost)
        {
            if (mutation == null) return false;

            if (!PlayerMutations.ContainsKey(mutation.Id))
                PlayerMutations[mutation.Id] = new PlayerMutation(PlayerId, mutation.Id, mutation);
            var pm = PlayerMutations[mutation.Id];

            bool prereqsMet = MutationPrerequisiteEvaluator.AreAllMet(mutation, this);
            bool hasPrerequisites = MutationPrerequisiteEvaluator.HasRequirements(mutation);

            if (hasPrerequisites && prereqsMet && pm.PrereqMetRound == null)
                pm.PrereqMetRound = currentRound;

            if (IsSurgeActive(mutation.Id)) return false;

            int activationCost = reservedActivationCost ?? GetMutationPointCost(mutation);

            if (MutationPoints < activationCost || pm.CurrentLevel >= mutation.MaxLevel)
                return false;

            if (hasPrerequisites && pm.PrereqMetRound.HasValue && pm.PrereqMetRound.Value == currentRound)
                return false;

            int oldLevel = pm.CurrentLevel;
            int mutationPointsBefore = MutationPoints;
            MutationPoints -= activationCost;

            pm.Upgrade(currentRound);
            int newLevel = pm.CurrentLevel;
            int duration = GetSurgeDuration(mutation);
            TryApplyApicalYield(mutation, oldLevel, newLevel, simulationObserver);

            ActiveSurges[mutation.Id] = new ActiveSurgeInfo(mutation.Id, newLevel, duration);

            UpdateDependentPrerequisiteBookkeeping(mutation, currentRound);

            simulationObserver.RecordMutationPointsSpent(PlayerId, mutation.Tier, activationCost);
            simulationObserver.RecordMutationUpgradeEvent(
                playerId: PlayerId,
                mutationId: mutation.Id,
                mutationName: mutation.Name,
                mutationTier: mutation.Tier,
                oldLevel: oldLevel,
                newLevel: newLevel,
                round: currentRound,
                mutationPointsBefore: mutationPointsBefore,
                mutationPointsAfter: MutationPoints,
                pointsSpent: activationCost,
                upgradeSource: "surge");
            MutationsChanged?.Invoke(this);
            return true;
        }

        public bool TryUpgradeMutation(
            Mutation mutation,
            ISimulationObserver simulationObserver,
            int currentRound,
            GameBoard? board = null,
            IReadOnlyDictionary<int, PlayerBoardSummary>? boardSummaries = null)
        {
            if (mutation == null) return false;

            // Get or create the PlayerMutation object
            if (!PlayerMutations.ContainsKey(mutation.Id))
                PlayerMutations[mutation.Id] = new PlayerMutation(PlayerId, mutation.Id, mutation);
            var pm = PlayerMutations[mutation.Id];

            // --- Prerequisite tracking logic ---
            bool prereqsMet = MutationPrerequisiteEvaluator.AreAllMet(mutation, this);
            bool hasPrerequisites = MutationPrerequisiteEvaluator.HasRequirements(mutation);
            // Only set PrereqMetRound the first time prerequisites are met
            if (hasPrerequisites && prereqsMet && pm.PrereqMetRound == null)
                pm.PrereqMetRound = currentRound;

            if (hasPrerequisites && !prereqsMet)
                return false;

            if (!CanUpgrade(mutation, currentRound, board, boardSummaries))
                return false;

            if (mutation.IsSurge)
            {
                return TryActivateSurgeInternal(mutation, simulationObserver, currentRound, reservedActivationCost: null);
            }
            else
            {
                int oldLevel = pm.CurrentLevel;
                int mutationPointsBefore = MutationPoints;
                MutationPoints -= mutation.PointsPerUpgrade;
                pm.Upgrade(currentRound);
                int newLevel = pm.CurrentLevel;
                TryApplyApicalYield(mutation, oldLevel, newLevel, simulationObserver);

                UpdateDependentPrerequisiteBookkeeping(mutation, currentRound);

                simulationObserver.RecordMutationPointsSpent(PlayerId, mutation.Tier, mutation.PointsPerUpgrade);
                simulationObserver.RecordMutationUpgradeEvent(
                    playerId: PlayerId,
                    mutationId: mutation.Id,
                    mutationName: mutation.Name,
                    mutationTier: mutation.Tier,
                    oldLevel: oldLevel,
                    newLevel: newLevel,
                    round: currentRound,
                    mutationPointsBefore: mutationPointsBefore,
                    mutationPointsAfter: MutationPoints,
                    pointsSpent: mutation.PointsPerUpgrade,
                    upgradeSource: "manual");
                MutationsChanged?.Invoke(this);
                return true;
            }
        }

        public bool TryActivateTargetedSurge(
            Mutation mutation,
            GameBoard board,
            int targetTileId,
            ISimulationObserver simulationObserver,
            int currentRound)
        {
            if (mutation == null || board == null)
            {
                return false;
            }

            if (mutation.Id != MutationIds.ChemotacticBeacon)
            {
                return TryUpgradeMutation(mutation, simulationObserver, currentRound, board);
            }

            if (!board.IsTileOpenForChemobeacon(targetTileId))
            {
                return false;
            }

            if (!TryUpgradeMutation(mutation, simulationObserver, currentRound, board))
            {
                return false;
            }

            return board.TryPlaceChemobeacon(PlayerId, targetTileId, mutation.Id, GetSurgeDuration(mutation));
        }

        public bool TryActivateReservedTargetedSurge(
            Mutation mutation,
            GameBoard board,
            int targetTileId,
            ISimulationObserver simulationObserver,
            int currentRound,
            int reservedActivationCost)
        {
            if (mutation == null || board == null || mutation.Id != MutationIds.ChemotacticBeacon)
            {
                return false;
            }

            if (!board.IsTileOpenForChemobeacon(targetTileId))
            {
                return false;
            }

            if (!TryActivateSurgeInternal(mutation, simulationObserver, currentRound, reservedActivationCost))
            {
                return false;
            }

            return board.TryPlaceChemobeacon(PlayerId, targetTileId, mutation.Id, GetSurgeDuration(mutation));
        }

        public bool CanUpgrade(
            Mutation mut,
            int currentRound,
            GameBoard? board = null,
            IReadOnlyDictionary<int, PlayerBoardSummary>? boardSummaries = null)
        {
            if (mut == null) return false;

            // Surge: can't upgrade while active
            if (mut.IsSurge && IsSurgeActive(mut.Id))
                return false;

            if (!MutationPrerequisiteEvaluator.AreAllMet(mut, this))
                return false;

            int currentLevel = GetMutationLevel(mut.Id);
            int cost = mut.IsSurge
                ? GetMutationPointCost(mut)
                : mut.PointsPerUpgrade;

            // Enforce one-round delay after prereqs met (only for non-root mutations)
            if (MutationPrerequisiteEvaluator.HasRequirements(mut)
                && PlayerMutations.TryGetValue(mut.Id, out var pm)
                && pm.PrereqMetRound.HasValue
                && pm.PrereqMetRound.Value == currentRound)
                return false;

            if (MutationPoints < cost || currentLevel >= mut.MaxLevel)
                return false;

            if (mut.Id == MutationIds.MimeticResilience)
            {
                if (board == null)
                    return false;

                return MycelialSurgeMutationProcessor.HasMimeticResilienceEligibleTargets(this, board.Players, board, boardSummaries);
            }

            if (mut.Id == MutationIds.CompetitiveAntagonism)
            {
                if (board == null)
                    return false;

                return MycelialSurgeMutationProcessor.HasCompetitiveAntagonismEligibleTargets(this, board.Players, board, boardSummaries);
            }

            return true;
        }

        /* ---------------- Bonus MP & auto-upgrade ------------- */

        public int GetBonusMutationPoints(IRandomSource? randomSource = null, ICoreBalance? balanceSource = null)
        {
            if (!PlayerMutations.TryGetValue(MutationIds.AdaptiveExpression, out var pm) || pm.CurrentLevel <= 0)
                return 0;

            randomSource ??= rng;
            balanceSource ??= balance;

            int level = pm.CurrentLevel;
            float firstChance = level * balanceSource.AdaptiveExpressionEffectPerLevel;
            int bonus = 0;
            if (randomSource.NextDouble() < firstChance)
            {
                bonus = 1;
                float secondChance = level * balanceSource.AdaptiveExpressionSecondPointChancePerLevel;
                if (randomSource.NextDouble() < secondChance)
                {
                    bonus = 2;
                }
            }
            return bonus;
        }

        public bool TryAutoUpgrade(Mutation mut, int currentRound, ISimulationObserver? simulationObserver = null)
        {
            if (mut == null) return false;

            if (!PlayerMutations.ContainsKey(mut.Id))
                PlayerMutations[mut.Id] = new PlayerMutation(PlayerId, mut.Id, mut);

            var pm = PlayerMutations[mut.Id];
            if (pm.CurrentLevel < mut.MaxLevel)
            {
                int oldLevel = pm.CurrentLevel;
                int mutationPointsBefore = MutationPoints;
                pm.Upgrade(currentRound);
                int newLevel = pm.CurrentLevel;
                if (simulationObserver != null)
                {
                    TryApplyApicalYield(mut, oldLevel, newLevel, simulationObserver);
                }
                MutationsChanged?.Invoke(this);

                UpdateDependentPrerequisiteBookkeeping(mut, currentRound);

                simulationObserver?.RecordMutationUpgradeEvent(
                    playerId: PlayerId,
                    mutationId: mut.Id,
                    mutationName: mut.Name,
                    mutationTier: mut.Tier,
                    oldLevel: oldLevel,
                    newLevel: newLevel,
                    round: currentRound,
                    mutationPointsBefore: mutationPointsBefore,
                    mutationPointsAfter: MutationPoints,
                    pointsSpent: 0,
                    upgradeSource: "auto");

                return true;
            }
            return false;
        }

        /* ---------------- Tile bookkeeping ------------------- */

        public void AddControlledTile(int id)
        {
            if (!ControlledTileIds.Contains(id))
                ControlledTileIds.Add(id);
        }
        public void RemoveControlledTile(int id) => ControlledTileIds.Remove(id);

        public int RollAnabolicInversionBonus(List<Player> allPlayers, IRandomSource randomSource, GameBoard board, IReadOnlyDictionary<int,int>? precomputedLivingCellCounts = null, ICoreBalance? balanceSource = null)
        {
            if (!PlayerMutations.TryGetValue(MutationIds.AnabolicInversion, out var pm) || pm.CurrentLevel <= 0)
                return 0;

            balanceSource ??= balance;

            int myLivingCells;
            if (precomputedLivingCellCounts != null)
                precomputedLivingCellCounts.TryGetValue(PlayerId, out myLivingCells);
            else
                myLivingCells = board.GetAllCellsOwnedBy(PlayerId).Count(c => c.IsAlive);

            var others = allPlayers.Where(p => p != this).ToList();
            if (others.Count == 0) return 0;

            float avgOthersLivingCells;
            if (precomputedLivingCellCounts != null)
            {
                float sum = 0f;
                foreach (var op in others)
                {
                    precomputedLivingCellCounts.TryGetValue(op.PlayerId, out int val);
                    sum += val;
                }
                avgOthersLivingCells = sum / others.Count;
            }
            else
            {
                avgOthersLivingCells = (float)others.Average(p => board.GetAllCellsOwnedBy(p.PlayerId).Count(c => c.IsAlive));
            }
            if (avgOthersLivingCells <= 0f) avgOthersLivingCells = 1f;

            float ratio = Math.Clamp(myLivingCells / avgOthersLivingCells, 0f, 1f); // 0 = far behind, 1 = at/above average
            if (ratio >= 1f)
                return 0; // Catch-up only: no payout at or above the average colony size.
            float rawChance = (1f - ratio) + pm.CurrentLevel * balanceSource.AnabolicInversionGapBonusPerLevel;
            float chance = Math.Clamp(rawChance, 0f, 1f); // Prevent >100% auto-triggering

            if (randomSource.NextDouble() < chance)
            {
                float weight = 1f - ratio; // More weight => more likely higher payout
                float rand = (float)randomSource.NextDouble();
                int bonus;

                float highCutoff = weight * balanceSource.AnabolicInversionHighRewardCutoff;
                float midCutoff  = weight * balanceSource.AnabolicInversionMidRewardCutoff;
                float lowCutoff  = weight * balanceSource.AnabolicInversionLowRewardCutoff;

                if (rand < highCutoff)
                {
                    bonus = randomSource.NextDouble() < weight ? 5 : 4;
                }
                else if (rand < midCutoff)
                {
                    bonus = 3;
                }
                else if (rand < lowCutoff)
                {
                    bonus = 2;
                }
                else
                {
                    bonus = 1;
                }

                // Enforce configured per-round cap (prevents 5 if cap is 4)
                if (bonus > balanceSource.AnabolicInversionMaxMutationPointsPerRound)
                    bonus = balanceSource.AnabolicInversionMaxMutationPointsPerRound;

                return bonus;
            }

            return 0;
        }

        public int AssignMutationPoints(List<Player> allPlayers,
                                        System.Random rng,
                                        GameBoard board,
                                        ISimulationObserver simulationObserver,
                                        IEnumerable<Mutation>? allMutations = null)
        {
            int baseIncome = GetMutationPointIncome();
            int newMutationPoints = baseIncome;
            simulationObserver.RecordMutationPointIncome(PlayerId, newMutationPoints);

            AddMutationPoints(newMutationPoints);

            return MutationPoints;
        }

        public void AddMutationPoints(int amount)
        {
            MutationPoints += amount;
        }

        private void TryApplyApicalYield(Mutation mutation, int oldLevel, int newLevel, ISimulationObserver simulationObserver)
        {
            if (simulationObserver == null
                || mutation == null
                || !HasAdaptation(AdaptationIds.ApicalYield)
                || oldLevel >= mutation.MaxLevel
                || newLevel < mutation.MaxLevel)
            {
                return;
            }

            AddMutationPoints(AdaptationGameBalance.ApicalYieldMutationPointAward);
            simulationObserver.RecordApicalYieldBonus(PlayerId, mutation.Name, AdaptationGameBalance.ApicalYieldMutationPointAward);
        }


        public bool HasMycovariant(int id) =>
            PlayerMycovariants.Any(m => m.MycovariantId == id);

        public PlayerMycovariant? GetMycovariant(int id) =>
            PlayerMycovariants.FirstOrDefault(m => m.MycovariantId == id);

        public void AddMycovariant(Mycovariant picked)
        {
            // Prevent duplicates
            if (HasMycovariant(picked.Id))
                return;

            var playerMyco = new PlayerMycovariant(PlayerId, picked.Id, picked);
            
            // Automatically mark as triggered if specified
            if (picked.AutoMarkTriggered)
            {
                playerMyco.MarkTriggered();
            }
            
            PlayerMycovariants.Add(playerMyco);
        }

        internal void SetMutationLevel(int id, int newLevel, int currentRound = -1, ISimulationObserver? simulationObserver = null)
        {
            // Get the mutation definition from the registry
            if (!FungusToast.Core.Mutations.MutationRegistry.All.TryGetValue(id, out var mutation))
                return; // Invalid mutation ID

            // Clamp the new level to valid range
            newLevel = System.Math.Max(0, System.Math.Min(newLevel, mutation.MaxLevel));

            // Get or create the PlayerMutation object
            if (!PlayerMutations.ContainsKey(id))
                PlayerMutations[id] = new PlayerMutation(PlayerId, id, mutation);

            var pm = PlayerMutations[id];
            int oldLevel = pm.CurrentLevel;

            // Set the level directly
            pm.CurrentLevel = newLevel;

            if (simulationObserver != null)
            {
                TryApplyApicalYield(mutation, oldLevel, newLevel, simulationObserver);
            }

            // If setting to 0, we could remove the entry entirely, but keeping it for consistency
            if (newLevel == 0)
                PlayerMutations.Remove(id);

            // If the level increased and we have a current round, check if this change affects dependent mutations' PrereqMetRound
            if (newLevel > oldLevel && currentRound >= 0)
            {
                UpdateDependentPrerequisiteBookkeeping(mutation, currentRound);
            }
            if (newLevel != oldLevel)
                MutationsChanged?.Invoke(this);
        }
    }
}
