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
            0, 0, 0, 0, 0, 3, 5, 6, 6
        };

        /// <summary>
        /// Tiles each AI's starting spore moves from its layout slot toward the board center on a stage,
        /// by level index (Stage 1 is index 0), on top of the strategy's own edge offset. The human's
        /// start is not moved. Stages past the end of the table use its last entry. Tuned 2026-12-11 with
        /// the Stage 9-11 lineups; see CAMPAIGN_HELPER.md.
        /// </summary>
        public static readonly int[] StageAiStartingSporeCenterShiftByLevelIndex =
        {
            0, 0, 0, 0, 0, 0, 0, 0, 12
        };
    }
}
