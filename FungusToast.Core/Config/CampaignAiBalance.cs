namespace FungusToast.Core.Config
{
    /// <summary>
    /// Campaign AI tuning that depends on the stage rather than the player's chosen start difficulty.
    /// </summary>
    public static class CampaignAiBalance
    {
        /// <summary>
        /// Extra starting Adaptations each AI gets on a stage, by level index (Stage 1 is index 0), on top
        /// of the start-difficulty quota. Stages past the end of the table use its last entry, so the
        /// late campaign never gets easier than the last tuned stage. Tuned 2026-12-11 against the
        /// campaign harness; see CAMPAIGN_HELPER.md.
        /// </summary>
        public static readonly int[] StageBonusStartingAdaptationsByLevelIndex =
        {
            0, 0, 0, 0, 0, 2, 3, 4, 5
        };
    }
}
