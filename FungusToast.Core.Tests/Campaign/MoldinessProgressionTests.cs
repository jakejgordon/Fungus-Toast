using FungusToast.Core.Campaign;

namespace FungusToast.Core.Tests.Campaign;

public class MoldinessProgressionTests
{
    [Fact]
    public void Final_campaign_victory_reward_is_at_least_double_previous_level_reward()
    {
        int reward = MoldinessProgression.GetRewardForClearedLevel(clearedLevelDisplay: 15, isFinalCampaignVictory: true);

        Assert.Equal(14, reward);
    }

    [Fact]
    public void Non_final_clear_uses_authored_reward_curve()
    {
        int reward = MoldinessProgression.GetRewardForClearedLevel(clearedLevelDisplay: 15, isFinalCampaignVictory: false);

        Assert.Equal(8, reward);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 0)]
    [InlineData(3, 1)]
    [InlineData(6, 1)]
    [InlineData(7, 2)]
    [InlineData(15, 4)]
    [InlineData(0, 0)]
    public void Lost_stage_consolation_is_half_the_clear_reward_rounded_down(int lostLevelDisplay, int expected)
    {
        Assert.Equal(expected, MoldinessProgression.GetConsolationForLostLevel(lostLevelDisplay));
    }

    [Fact]
    public void Award_for_level_loss_applies_the_consolation()
    {
        var state = new MoldinessProgressionState { currentProgress = 2, lifetimeEarned = 2 };

        var result = MoldinessProgression.AwardForLevelLoss(state, lostLevelDisplay: 3);

        Assert.Equal(1, result.AmountAwarded);
        Assert.Equal(3, state.currentProgress);
        Assert.Equal(3, state.lifetimeEarned);
    }

    [Fact]
    public void Apply_award_rolls_multiple_thresholds_and_preserves_overflow()
    {
        var state = new MoldinessProgressionState
        {
            currentProgress = 5,
            currentTierIndex = 0,
            lifetimeEarned = 5
        };

        var result = MoldinessProgression.ApplyAward(state, 10);

        Assert.Equal(10, result.AmountAwarded);
        Assert.Equal(5, result.PreviousProgress);
        Assert.Equal(0, result.NewProgress);
        Assert.Equal(0, result.PreviousTierIndex);
        Assert.Equal(2, result.NewTierIndex);
        Assert.Equal(12, result.CurrentThreshold);
        Assert.Equal(15, result.LifetimeEarned);
        Assert.Equal(2, result.UnlockTriggers.Count);
        Assert.Equal(new[] { 6, 9 }, result.UnlockTriggers.Select(trigger => trigger.threshold).ToArray());
        Assert.Equal(2, state.pendingUnlockTriggers.Count);
    }

    [Fact]
    public void Thresholds_continue_with_plus_four_growth_after_authored_table()
    {
        Assert.Equal(34, MoldinessProgression.GetThresholdForTier(9));
        Assert.Equal(38, MoldinessProgression.GetThresholdForTier(10));
        Assert.Equal(42, MoldinessProgression.GetThresholdForTier(11));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 2)]
    [InlineData(3, 4)]
    public void Reward_unlock_level_maps_to_the_level_reached_after_crossing_the_threshold(
        int unlockLevel,
        int expectedMoldinessLevelDisplay)
    {
        Assert.Equal(
            expectedMoldinessLevelDisplay,
            MoldinessProgression.GetMoldinessLevelDisplayForUnlockLevel(unlockLevel));
    }
}
