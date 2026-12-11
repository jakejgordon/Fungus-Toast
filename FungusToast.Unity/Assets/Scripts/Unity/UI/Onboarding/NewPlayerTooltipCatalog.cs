using System;
using System.Collections.Generic;
using FungusToast.Unity;

namespace FungusToast.Unity.UI.Onboarding
{
    public enum NewPlayerTooltipId
    {
        WelcomeIntro,
        SpendMutationPointsIntro,
        MutationWorkspaceIntro,
        TimeLapseModeIntro,
        BankMutationPointsIntro,
        ScoreboardWinCondition,
        InspectPlayersIntro,
        AdaptationPanelIntro,
        CameraPanIntro,
        MycovariantDraftIntro,
        AutoPlacementIntro,
        EndgameCountdownIntro,
        RotIntro,
        QuarantineCorridorIntro,
    }

    public enum NewPlayerTooltipSurface
    {
        PhaseBanner,
        MutationTreeToast,
        MutationTreeCoachmark,
        SidebarCoachmark,
        MoldProfileCoachmark,
        BoardCoachmark,
        ScreenCenterCoachmark,
        DraftCoachmark,
        SelectionPromptCoachmark,
    }

    public sealed class NewPlayerTooltipDefinition
    {
        public NewPlayerTooltipDefinition(
            NewPlayerTooltipId id,
            string seenKey,
            string title,
            string body,
            NewPlayerTooltipSurface surface,
            string triggerSummary)
        {
            Id = id;
            SeenKey = seenKey ?? string.Empty;
            Title = title ?? string.Empty;
            Body = body ?? string.Empty;
            Surface = surface;
            TriggerSummary = triggerSummary ?? string.Empty;
        }

        public NewPlayerTooltipId Id { get; }
        public string SeenKey { get; }
        public string Title { get; }
        public string Body { get; }
        public NewPlayerTooltipSurface Surface { get; }
        public string TriggerSummary { get; }
    }

    public static class NewPlayerTooltipCatalog
    {
        private static readonly IReadOnlyList<NewPlayerTooltipDefinition> Definitions = new[]
        {
            new NewPlayerTooltipDefinition(
                NewPlayerTooltipId.RotIntro,
                "Onboarding.RotIntroSeen",
                "Rot Blocks the Way",
                $"Rot is ownerless and blocks mold, toxins, and nutrients. Grow around the patch: it cannot be cleared or claimed.\n\nOrthogonally adjacent living cells gain +{FungusToast.Core.Config.RotBalance.AdjacentDeathChance * 100f:0.##} percentage points death chance during Decay (non-stacking). Resistant cells and the last living cell are protected.\n\nRot stays in place. It counts toward occupied space, never your score. Hover it to inspect.",
                NewPlayerTooltipSurface.ScreenCenterCoachmark,
                "Show once per profile during round 1 of a new game on the first authored campaign level with rot, after the title clears and mutation controls initialize. Other round-1 coaching waits until it closes. Never show on later rot levels, during checkpoint restore, or while fast-forwarding."),
            new NewPlayerTooltipDefinition(
                NewPlayerTooltipId.QuarantineCorridorIntro,
                "Onboarding.QuarantineCorridorIntroSeen",
                "A Passage Through the Rot",
                "The far pocket holds unclaimed space. A narrow passage is the only growth route through the rot, and cells beside rot face extra decay. Establish a foothold, then hold the passage.\n\nRemote seeding or placement can reach the pocket without walking the corridor. Necrosporulation, compatible mycovariants, or Adaptations can provide a shortcut.",
                NewPlayerTooltipSurface.ScreenCenterCoachmark,
                "Show once per profile during round 1 of a new human campaign game using the quarantine-corridor variant with actual rot. Never show on checkpoint restore or fast-forward."),
            new NewPlayerTooltipDefinition(
                NewPlayerTooltipId.WelcomeIntro,
                "Onboarding.WelcomeIntroSeen",
                "Welcome to Fungus Toast",
                "Your mold grows on its own every round. Your job is to spend mutation points to shape how it grows.\n\nWhen the toast fills up, the colony with the most living cells wins.",
                NewPlayerTooltipSurface.ScreenCenterCoachmark,
                "Show centered on screen shortly after round 1 begins for a human player, once the game-start title card has cleared. The round-1 Spend Points and camera coachmarks wait until this one is closed; clicking Spend Points also closes it. Suppress while fast-forwarding, skip persisted seen-state checks only during forced first-game experience, and otherwise show once per profile."),
            new NewPlayerTooltipDefinition(
                NewPlayerTooltipId.SpendMutationPointsIntro,
                "Onboarding.SpendMutationPointsIntroSeen",
                "Spend Mutation Points",
                "Click the Spend Points button to open the mutation tree and upgrade your mold.",
                NewPlayerTooltipSurface.SidebarCoachmark,
                "Show beside the Spend Points button during round 1 for a human player unless the game is fast-forwarding or the welcome coachmark is still open (it follows as soon as that closes); skip persisted seen-state checks only during forced first-game experience, and otherwise suppress in testing mode or after it has already been seen."),
            new NewPlayerTooltipDefinition(
                NewPlayerTooltipId.MutationWorkspaceIntro,
                "Onboarding.MutationWorkspaceIntroSeen",
                "The Mutation Tree",
                "Spend points by clicking an available mutation. Hover a mutation to inspect what it does, what it requires, and what it unlocks in this panel.\n\nClick a requirement or unlock to jump to it. Use Pin to keep a mutation selected while you explore.",
                NewPlayerTooltipSurface.MutationTreeToast,
                "Show the first time the player opens the mutation tree by clicking Spend Points. Position the modal beside the persistent inspector. Do not show again after dismissal in the current game; suppress while fast-forwarding and, outside forced first-game experience, show once per profile."),
            new NewPlayerTooltipDefinition(
                NewPlayerTooltipId.TimeLapseModeIntro,
                "Onboarding.TimeLapseModeIntroSeen",
                "Set the Pace",
                "Time-Lapse skips most Growth and Decay animations so rounds go by faster.\n\nClick this button any time to switch between Normal and Time-Lapse.",
                NewPlayerTooltipSurface.SidebarCoachmark,
                "Show on round 4 or later at the start of the human mutation phase, anchored to the pace toggle in the sidebar, unless it has already been dismissed this game or the player switched Time-Lapse on; suppress while fast-forwarding, and otherwise show once per profile unless forced first-game experience is active."),
            new NewPlayerTooltipDefinition(
                NewPlayerTooltipId.BankMutationPointsIntro,
                "Onboarding.BankMutationPointsIntroSeen",
                "Bank Points & End Turn",
                "This ends your mutation phase right away and carries your unspent points into next round. Use it to save up for a mutation you cannot afford yet.",
                NewPlayerTooltipSurface.MutationTreeCoachmark,
                "Show when the mutation tree opens on round 6 or later unless it has already been dismissed this game; suppress while fast-forwarding, and otherwise show once per profile unless forced first-game experience is active."),
            new NewPlayerTooltipDefinition(
                NewPlayerTooltipId.ScoreboardWinCondition,
                "Onboarding.ScoreboardWinConditionSeen",
                "How to Win",
                "This scoreboard is the clearest way to see who is ahead.\n\nWatch the Alive column. When the toast fills up and the game ends, the colony with the most living cells wins.",
                NewPlayerTooltipSurface.SidebarCoachmark,
                "Show on round 2 or later unless dismissed this game or while fast-forwarding; skip persisted seen-state checks only during forced first-game experience, and otherwise show once per profile."),
            new NewPlayerTooltipDefinition(
                NewPlayerTooltipId.InspectPlayersIntro,
                "Onboarding.InspectPlayersIntroSeen",
                "Scout Your Rivals",
                "Hover any mold icon in the scoreboard to see what that colony has been up to.\n\nClick the icon to pin that panel open, then hover its adaptation and mycovariant icons to read exactly what each one does.",
                NewPlayerTooltipSurface.SidebarCoachmark,
                "Show on round 8 or later unless the player has already pinned the inspector, dismissed it this game, or the game is fast-forwarding; skip persisted seen-state checks only during forced first-game experience, and otherwise show once per profile."),
            new NewPlayerTooltipDefinition(
                NewPlayerTooltipId.AdaptationPanelIntro,
                "Onboarding.AdaptationPanelIntroSeen",
                "Adaptations",
                "Adaptations are permanent boosts that last the whole game. In the campaign, they carry over to every later stage.",
                NewPlayerTooltipSurface.MoldProfileCoachmark,
                "Show on round 3 or later when the adaptations section is visible, unless dismissed this game or while fast-forwarding; skip persisted seen-state checks only during forced first-game experience, and otherwise show once per profile."),
            new NewPlayerTooltipDefinition(
                NewPlayerTooltipId.CameraPanIntro,
                "Onboarding.CameraPanIntroSeen",
                "Pan and Zoom the Board",
                "Move around the toast with WASD or by holding right mouse and dragging.\nZoom with the mouse wheel.\n\nThis hint closes as soon as you move or zoom the camera.",
                NewPlayerTooltipSurface.BoardCoachmark,
                "Show during round 1 a short delay after the welcome coachmark closes, if a human player has not already dismissed it this game and has not moved or zoomed the camera; suppress while fast-forwarding, skip persisted seen-state checks only during forced first-game experience, and otherwise show once per profile."),
            new NewPlayerTooltipDefinition(
                NewPlayerTooltipId.MycovariantDraftIntro,
                "Onboarding.MycovariantDraftIntroSeen",
                "Mycovariant Drafting",
                "Mycovariants are special mutations that either improve your mold for the rest of the level or provide a one-time active boost immediately. Draft order goes from the fewest living cells to the most. Each drafted card is replaced by a random new one for the next player.",
                NewPlayerTooltipSurface.DraftCoachmark,
                "Show the first time the Mycovariant draft panel opens unless it has already been dismissed this game; skip persisted seen-state checks only during forced first-game experience, and otherwise show once per profile."),
            new NewPlayerTooltipDefinition(
                NewPlayerTooltipId.AutoPlacementIntro,
                "Onboarding.AutoPlacementIntroSeen",
                "Auto Placement",
                "Short on time? Click Auto Placement to choose the remaining cells automatically.",
                NewPlayerTooltipSurface.SelectionPromptCoachmark,
                "Show the first time an active Mycovariant exposes the Auto Placement button. Suppress while fast-forwarding and mark it seen as soon as it is displayed, so a player who first encounters this feature several games in is coached exactly once."),
            new NewPlayerTooltipDefinition(
                NewPlayerTooltipId.EndgameCountdownIntro,
                "Onboarding.EndgameCountdownIntroSeen",
                "Game End Approaching",
                "The toast is nearly covered, so the game ends in 3 rounds. The player with the most living cells then wins.\n\nThe countdown at the top of the sidebar tracks the rounds left.",
                NewPlayerTooltipSurface.SidebarCoachmark,
                "Show the first time the endgame countdown begins unless it has already been dismissed this game; skip persisted seen-state checks only during forced first-game experience, and otherwise show once per profile. The card retires itself (counted as dismissed) when the countdown next advances, leaving the sidebar countdown to carry the information."),
        };

        private static readonly Dictionary<NewPlayerTooltipId, NewPlayerTooltipDefinition> DefinitionsById = BuildDefinitionsById();

        public static IReadOnlyList<NewPlayerTooltipDefinition> All => Definitions;

        public static NewPlayerTooltipDefinition Get(NewPlayerTooltipId id)
        {
            if (!DefinitionsById.TryGetValue(id, out NewPlayerTooltipDefinition definition))
            {
                throw new ArgumentOutOfRangeException(nameof(id), id, "Unknown new-player tooltip id.");
            }

            return definition;
        }

        public static bool HasBeenSeen(NewPlayerTooltipId id)
        {
            return ScopedPlayerPrefs.GetInt(Get(id).SeenKey, 0) != 0;
        }

        public static void MarkSeen(NewPlayerTooltipId id)
        {
            ScopedPlayerPrefs.SetInt(Get(id).SeenKey, 1);
            ScopedPlayerPrefs.Save();
        }

        public static void ResetAllSeenFlags()
        {
            foreach (NewPlayerTooltipDefinition definition in Definitions)
            {
                ScopedPlayerPrefs.SetInt(definition.SeenKey, 0);
            }

            ScopedPlayerPrefs.Save();
        }

        private static Dictionary<NewPlayerTooltipId, NewPlayerTooltipDefinition> BuildDefinitionsById()
        {
            var lookup = new Dictionary<NewPlayerTooltipId, NewPlayerTooltipDefinition>();
            foreach (NewPlayerTooltipDefinition definition in Definitions)
            {
                lookup[definition.Id] = definition;
            }

            return lookup;
        }
    }

    public static class NewPlayerTooltipRules
    {
        public static bool ShouldShowQuarantineCorridorIntro(bool isNewGame, bool isCampaign,
            bool isQuarantineVariant, bool hasRot, int currentRound, int humanPlayerCount, bool isFastForwarding)
            => isNewGame && isCampaign && isQuarantineVariant && hasRot && currentRound == 1
                && humanPlayerCount > 0 && !isFastForwarding
                && !NewPlayerTooltipCatalog.HasBeenSeen(NewPlayerTooltipId.QuarantineCorridorIntro);

        public static bool ShouldShowRotIntro(bool isNewGame, bool isCampaign, bool isFirstRotLevel,
            bool hasRot, int currentRound, int humanPlayerCount, bool isFastForwarding)
            => isNewGame && isCampaign && isFirstRotLevel && hasRot && currentRound == 1
                && humanPlayerCount > 0 && !isFastForwarding
                && !NewPlayerTooltipCatalog.HasBeenSeen(NewPlayerTooltipId.RotIntro);

        /// <summary>
        /// Same gating as <see cref="ShouldShowCameraPanIntro"/>: unlike the Spend Points intro this
        /// is not suppressed by plain testing mode, so the first-game flow can be exercised there.
        /// </summary>
        public static bool ShouldShowWelcomeIntro(
            bool forceFirstGameExperience,
            int currentRound,
            int humanPlayerCount,
            bool hasDismissedThisGame,
            bool isFastForwarding)
        {
            if (currentRound != 1 || humanPlayerCount <= 0 || hasDismissedThisGame || isFastForwarding)
            {
                return false;
            }

            return forceFirstGameExperience || !NewPlayerTooltipCatalog.HasBeenSeen(NewPlayerTooltipId.WelcomeIntro);
        }

        public static bool ShouldShowSpendMutationPointsIntro(
            bool forceFirstGameExperience,
            int currentRound,
            int humanPlayerCount,
            bool isFastForwarding,
            bool testingModeEnabled)
        {
            if (currentRound != 1 || humanPlayerCount <= 0 || isFastForwarding)
            {
                return false;
            }

            if (forceFirstGameExperience)
            {
                return true;
            }

            return !testingModeEnabled && !NewPlayerTooltipCatalog.HasBeenSeen(NewPlayerTooltipId.SpendMutationPointsIntro);
        }

        public static bool ShouldShowMutationWorkspaceIntro(
            bool forceFirstGameExperience,
            bool hasDismissedThisGame,
            bool isFastForwarding)
        {
            if (hasDismissedThisGame || isFastForwarding)
            {
                return false;
            }

            return forceFirstGameExperience || !NewPlayerTooltipCatalog.HasBeenSeen(NewPlayerTooltipId.MutationWorkspaceIntro);
        }

        public static bool ShouldShowScoreboardWinCondition(
            bool forceFirstGameExperience,
            int currentRound,
            bool hasDismissedThisGame,
            bool isFastForwarding)
        {
            if (currentRound < 2 || hasDismissedThisGame || isFastForwarding)
            {
                return false;
            }

            return forceFirstGameExperience || !NewPlayerTooltipCatalog.HasBeenSeen(NewPlayerTooltipId.ScoreboardWinCondition);
        }

        /// <summary>
        /// Deliberately the last of the fixed-round hints: after the round 1-3 sidebar and mold
        /// profile coachmarks and the round 5-6 mutation tree ones, and before the round-15 draft
        /// intro, so it never shares a round with another. Skipped entirely for a player who
        /// already pinned the inspector on their own.
        /// </summary>
        public static bool ShouldShowInspectPlayersIntro(
            bool forceFirstGameExperience,
            int currentRound,
            bool hasDismissedThisGame,
            bool hasPinnedInspector,
            bool isFastForwarding)
        {
            if (currentRound < 8 || hasDismissedThisGame || hasPinnedInspector || isFastForwarding)
            {
                return false;
            }

            return forceFirstGameExperience || !NewPlayerTooltipCatalog.HasBeenSeen(NewPlayerTooltipId.InspectPlayersIntro);
        }

        public static bool ShouldShowTimeLapseModeIntro(
            bool forceFirstGameExperience,
            int currentRound,
            bool hasDismissedThisGame,
            bool isFastForwarding)
        {
            if (currentRound < 4 || hasDismissedThisGame || isFastForwarding)
            {
                return false;
            }

            return forceFirstGameExperience || !NewPlayerTooltipCatalog.HasBeenSeen(NewPlayerTooltipId.TimeLapseModeIntro);
        }

        public static bool ShouldShowBankMutationPointsIntro(
            bool forceFirstGameExperience,
            int currentRound,
            bool hasDismissedThisGame,
            bool isFastForwarding)
        {
            if (currentRound < 6 || hasDismissedThisGame || isFastForwarding)
            {
                return false;
            }

            return forceFirstGameExperience || !NewPlayerTooltipCatalog.HasBeenSeen(NewPlayerTooltipId.BankMutationPointsIntro);
        }

        public static bool ShouldShowAdaptationPanelIntro(
            bool forceFirstGameExperience,
            int currentRound,
            bool hasDismissedThisGame,
            bool isFastForwarding)
        {
            if (currentRound < 3 || hasDismissedThisGame || isFastForwarding)
            {
                return false;
            }

            return forceFirstGameExperience || !NewPlayerTooltipCatalog.HasBeenSeen(NewPlayerTooltipId.AdaptationPanelIntro);
        }

        public static bool ShouldShowCameraPanIntro(
            bool forceFirstGameExperience,
            int currentRound,
            int humanPlayerCount,
            bool hasDismissedThisGame,
            bool isFastForwarding)
        {
            if (currentRound != 1 || humanPlayerCount <= 0 || hasDismissedThisGame || isFastForwarding)
            {
                return false;
            }

            if (forceFirstGameExperience)
            {
                return true;
            }

            return !NewPlayerTooltipCatalog.HasBeenSeen(NewPlayerTooltipId.CameraPanIntro);
        }

        public static bool ShouldShowMycovariantDraftIntro(
            bool forceFirstGameExperience,
            bool hasDismissedThisGame,
            bool isFastForwarding)
        {
            if (hasDismissedThisGame || isFastForwarding)
            {
                return false;
            }

            return forceFirstGameExperience || !NewPlayerTooltipCatalog.HasBeenSeen(NewPlayerTooltipId.MycovariantDraftIntro);
        }

        public static bool ShouldShowEndgameCountdownIntro(
            bool forceFirstGameExperience,
            bool hasDismissedThisGame,
            bool isFastForwarding)
        {
            if (hasDismissedThisGame || isFastForwarding)
            {
                return false;
            }

            return forceFirstGameExperience || !NewPlayerTooltipCatalog.HasBeenSeen(NewPlayerTooltipId.EndgameCountdownIntro);
        }

        public static bool ShouldShowAutoPlacementIntro(bool isFastForwarding)
        {
            return !isFastForwarding
                && !NewPlayerTooltipCatalog.HasBeenSeen(NewPlayerTooltipId.AutoPlacementIntro);
        }
    }
}
