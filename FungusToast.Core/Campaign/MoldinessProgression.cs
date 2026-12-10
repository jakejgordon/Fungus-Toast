using System;
using System.Collections.Generic;

namespace FungusToast.Core.Campaign
{
    [Serializable]
    public class MoldinessProgressionState
    {
        public int currentProgress;
        public int currentTierIndex;
        public int lifetimeEarned;
        public int highestUnlockedCampaignStartDifficultyIndex;
        public List<MoldinessUnlockTrigger> pendingUnlockTriggers = new();
        public int unlockLevel;
        public int failedRunAdaptationCarryoverCount;
        public List<string> unlockedRewardIds = new();
        public List<string> unlockedAdaptationIds = new();
        public List<int> unlockedMycovariantIds = new();
        public MoldinessUnlockChoiceState? pendingUnlockChoice;
    }

    [Serializable]
    public class MoldinessUnlockTrigger
    {
        public int tierIndex;
        public int threshold;
        public int overflowAfterUnlock;
    }

    [Serializable]
    public class MoldinessUnlockChoiceState
    {
        public int triggerTierIndex;
        public List<string> offeredUnlockIds = new();
    }

    public readonly struct MoldinessProgressSnapshot
    {
        public MoldinessProgressSnapshot(int currentProgress, int currentTierIndex, int currentThreshold, int lifetimeEarned, int pendingUnlockCount)
        {
            CurrentProgress = currentProgress;
            CurrentTierIndex = currentTierIndex;
            CurrentThreshold = currentThreshold;
            LifetimeEarned = lifetimeEarned;
            PendingUnlockCount = pendingUnlockCount;
        }

        public int CurrentProgress { get; }
        public int CurrentTierIndex { get; }
        public int CurrentThreshold { get; }
        public int LifetimeEarned { get; }
        public int PendingUnlockCount { get; }
    }

    public readonly struct MoldinessAwardResult
    {
        public MoldinessAwardResult(
            int amountAwarded,
            int previousProgress,
            int newProgress,
            int previousTierIndex,
            int newTierIndex,
            int currentThreshold,
            int lifetimeEarned,
            IReadOnlyList<MoldinessUnlockTrigger> unlockTriggers)
        {
            AmountAwarded = amountAwarded;
            PreviousProgress = previousProgress;
            NewProgress = newProgress;
            PreviousTierIndex = previousTierIndex;
            NewTierIndex = newTierIndex;
            CurrentThreshold = currentThreshold;
            LifetimeEarned = lifetimeEarned;
            UnlockTriggers = unlockTriggers ?? Array.Empty<MoldinessUnlockTrigger>();
        }

        public int AmountAwarded { get; }
        public int PreviousProgress { get; }
        public int NewProgress { get; }
        public int PreviousTierIndex { get; }
        public int NewTierIndex { get; }
        public int CurrentThreshold { get; }
        public int LifetimeEarned { get; }
        public IReadOnlyList<MoldinessUnlockTrigger> UnlockTriggers { get; }
        public bool TriggeredUnlock => UnlockTriggers.Count > 0;
    }

    public static class MoldinessProgression
    {
        private const int FinalCampaignVictoryRewardMultiplier = 2;

        // A lost stage pays this fraction of what clearing it would have paid, rounded down,
        // so losses at Stages 1-2 pay nothing and a Stage 3 loss pays 1.
        private const int LostLevelConsolationDivisor = 2;

        private static readonly int[] RewardByClearedLevelDisplay =
        {
            1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8
        };

        private static readonly int[] ThresholdsByTier =
        {
            6, 9, 12, 15, 18, 21, 24, 27, 30, 34
        };

        public static MoldinessProgressionState CreateDefaultState()
        {
            return new MoldinessProgressionState();
        }

        public static int GetRewardForClearedLevel(int clearedLevelDisplay, bool isFinalCampaignVictory = false)
        {
            if (clearedLevelDisplay <= 0)
            {
                return 0;
            }

            int index = Math.Clamp(clearedLevelDisplay - 1, 0, RewardByClearedLevelDisplay.Length - 1);
            int reward = RewardByClearedLevelDisplay[index];
            if (!isFinalCampaignVictory || index == 0)
            {
                return reward;
            }

            int previousReward = RewardByClearedLevelDisplay[index - 1];
            return Math.Max(reward, previousReward * FinalCampaignVictoryRewardMultiplier);
        }

        /// <summary>
        /// The small Moldiness consolation for losing a stage: half the clear reward, rounded down.
        /// </summary>
        public static int GetConsolationForLostLevel(int lostLevelDisplay)
        {
            if (lostLevelDisplay <= 0)
            {
                return 0;
            }

            return GetRewardForClearedLevel(lostLevelDisplay) / LostLevelConsolationDivisor;
        }

        public static int GetThresholdForTier(int tierIndex)
        {
            tierIndex = Math.Max(0, tierIndex);
            if (tierIndex < ThresholdsByTier.Length)
            {
                return ThresholdsByTier[tierIndex];
            }

            int overflowTierIndex = tierIndex - ThresholdsByTier.Length + 1;
            return ThresholdsByTier[ThresholdsByTier.Length - 1] + (overflowTierIndex * 4);
        }

        public static int GetMoldinessLevelDisplayForUnlockLevel(int unlockLevel)
        {
            return Math.Max(0, unlockLevel) + 1;
        }

        public static MoldinessProgressSnapshot GetSnapshot(MoldinessProgressionState state)
        {
            state ??= CreateDefaultState();
            state.pendingUnlockTriggers ??= new List<MoldinessUnlockTrigger>();

            return new MoldinessProgressSnapshot(
                state.currentProgress,
                state.currentTierIndex,
                GetThresholdForTier(state.currentTierIndex),
                state.lifetimeEarned,
                state.pendingUnlockTriggers.Count);
        }

        public static MoldinessAwardResult AwardForLevelClear(
            MoldinessProgressionState state,
            int clearedLevelDisplay,
            bool isFinalCampaignVictory = false)
        {
            state ??= CreateDefaultState();
            int amount = GetRewardForClearedLevel(clearedLevelDisplay, isFinalCampaignVictory);
            return ApplyAward(state, amount);
        }

        public static MoldinessAwardResult AwardForLevelLoss(
            MoldinessProgressionState state,
            int lostLevelDisplay)
        {
            state ??= CreateDefaultState();
            return ApplyAward(state, GetConsolationForLostLevel(lostLevelDisplay));
        }

        public static MoldinessAwardResult ApplyAward(MoldinessProgressionState state, int amount)
        {
            state ??= CreateDefaultState();
            state.pendingUnlockTriggers ??= new List<MoldinessUnlockTrigger>();

            int safeAmount = Math.Max(0, amount);
            int previousProgress = state.currentProgress;
            int previousTierIndex = state.currentTierIndex;

            if (safeAmount == 0)
            {
                return new MoldinessAwardResult(
                    0,
                    previousProgress,
                    state.currentProgress,
                    previousTierIndex,
                    state.currentTierIndex,
                    GetThresholdForTier(state.currentTierIndex),
                    state.lifetimeEarned,
                    Array.Empty<MoldinessUnlockTrigger>());
            }

            state.currentProgress += safeAmount;
            state.lifetimeEarned += safeAmount;

            var newTriggers = new List<MoldinessUnlockTrigger>();
            while (state.currentProgress >= GetThresholdForTier(state.currentTierIndex))
            {
                int threshold = GetThresholdForTier(state.currentTierIndex);
                state.currentProgress -= threshold;

                var trigger = new MoldinessUnlockTrigger
                {
                    tierIndex = state.currentTierIndex,
                    threshold = threshold,
                    overflowAfterUnlock = state.currentProgress
                };

                newTriggers.Add(trigger);
                state.pendingUnlockTriggers.Add(trigger);
                state.currentTierIndex++;
            }

            return new MoldinessAwardResult(
                safeAmount,
                previousProgress,
                state.currentProgress,
                previousTierIndex,
                state.currentTierIndex,
                GetThresholdForTier(state.currentTierIndex),
                state.lifetimeEarned,
                newTriggers);
        }
    }
}
