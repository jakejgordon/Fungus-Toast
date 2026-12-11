using System;
using System.Collections;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using FungusToast.Core.Players;
using FungusToast.Core.Mycovariants;
using FungusToast.Core.Config;
using FungusToast.Core.Mutations;
using FungusToast.Core.Board;
using FungusToast.Core.AI;
using FungusToast.Core.Growth;
using FungusToast.Core.Death;
using FungusToast.Core.Metrics;
using FungusToast.Unity.Grid;
using FungusToast.Unity.UI;
using FungusToast.Core.Phases;
using FungusToast.Core.Common;

#nullable enable

namespace FungusToast.Unity
{
    public static class GameManagerExtensions
    {
        public static MutationManager GetMutationManager(this GameManager gm) => gm.GetPrivateMutationManager();
        public static Player GetPrimaryHuman(this GameManager gm) => gm.GetPrimaryHumanInternal();
        public static System.Random GetRng(this GameManager gm) => gm.GetRngInternal();
        public static int GetGameplaySeed(this GameManager gm) => gm.GetGameplaySeedInternal();
        public static MycovariantPoolManager GetPersistentPool(this GameManager gm) => gm.GetPersistentPoolInternal();
        public static void TriggerEndGameFromFastForward(this GameManager gm) => gm.TriggerEndGameInternal();
        public static void ArmImmediateFinalRoundAfterFastForward(this GameManager gm) => gm.ArmImmediateFinalRoundAfterFastForwardIfNeeded();
    }

    public class FastForwardService
    {
        private readonly GameManager gameManager;
        private readonly Func<bool> getFastForwardFlag; private readonly Action<bool> setFastForwardFlag; private readonly Func<bool> gameEndedFunc;
        /// <summary>Optional callback invoked with progress text each iteration (e.g., to update a loading screen).</summary>
        private Action<string>? onProgress;
        /// <summary>Optional callback invoked when fast-forward finishes (e.g., to fade out a loading screen).</summary>
        private Action? onComplete;
        public FastForwardService(GameManager gm, Func<bool> getter, Action<bool> setter, Func<bool> gameEnded) { gameManager = gm; getFastForwardFlag = getter; setFastForwardFlag = setter; gameEndedFunc = gameEnded; }
        /// <summary>Wire optional progress/completion callbacks (call once after construction).</summary>
        public void SetProgressCallbacks(Action<string> progress, Action complete) { onProgress = progress; onComplete = complete; }
        public void StartFastForward(int target, bool skipToEnd, int? testingMycoId) { gameManager.StartCoroutine(FastForwardRoutine(target, skipToEnd, testingMycoId)); }

        private static string BuildFastForwardProgressLabel(int currentLevel, int targetLevel)
        {
            return $"Round {Math.Min(currentLevel, targetLevel)}/{targetLevel}";
        }

        private IEnumerator FastForwardRoutine(int fastForwardRounds, bool skipToEnd, int? testingMycoId)
        {
            var board = gameManager.Board; var ui = gameManager.GameUI; var mutationMgr = gameManager.GetMutationManager();
            ui.GameLogRouter.EnableSilentMode(); setFastForwardFlag(true);
            gameManager.gridVisualizer.RenderBoard(board, true);
            int startingRound = board.CurrentRound; int requestedValue = fastForwardRounds;
            bool treatAsTargetRound = requestedValue > startingRound; int targetRound = treatAsTargetRound ? requestedValue : (startingRound + requestedValue); if (targetRound < startingRound) targetRound = startingRound; int desiredRounds = targetRound - startingRound; int iterations = 0;
            // NEW: Capture and convert ALL human players (previous code only handled primary human)
            var humanPlayers = board.Players.Where(p => p.PlayerType == PlayerTypeEnum.Human).ToList();
            var originalStates = new List<(Player player, PlayerTypeEnum type, IMutationSpendingStrategy? strategy)>();
            // A single fallback strategy is sufficient; assign to any human lacking a strategy
            var fallbackStrategy = AIRoster.GetStrategies(
                1,
                StrategySetEnum.Proven,
                new RandomStreamContract(gameManager.GetGameplaySeed())
                    .CreateAiDecisionRandom(-1, board.CurrentRound, "fast-forward-fallback-strategy"))
                .FirstOrDefault();
            foreach (var hp in humanPlayers)
            {
                originalStates.Add((hp, hp.PlayerType, hp.MutationStrategy));
                hp.SetPlayerType(PlayerTypeEnum.AI);
                if (hp.MutationStrategy == null && fallbackStrategy != null)
                    hp.SetMutationStrategy(fallbackStrategy);
            }
            try
            {
                // Report progress via callback so GameManager can update its loading screen directly.
                // Yield a frame AFTER reporting and BEFORE heavy computation so Unity renders the text.
                onProgress?.Invoke(BuildFastForwardProgressLabel(board.CurrentRound, targetRound));
                yield return null; // let Unity render the initial status text
                while (board.CurrentRound < targetRound && iterations < desiredRounds && !gameEndedFunc())
                {
                    onProgress?.Invoke(BuildFastForwardProgressLabel(board.CurrentRound, targetRound));
                    yield return null; // render status before heavy computation
                    yield return RunSilentGrowthPhase(board);
                    yield return RunSilentDecayPhase(board);
                    yield return RunSilentMutationPhase(board, mutationMgr, ui);
                    foreach (var p in board.Players) p.TickDownActiveSurges(); board.SynchronizeChemobeaconsWithSurges(board.Players); board.IncrementRound(); iterations++;
                    RunSilentPendingHypervariationDrafts(board, ui, testingMycoId);
                    if (MycovariantGameBalance.MycovariantSelectionTriggerRounds.Contains(board.CurrentRound)) RunSilentDraft(board, ui, board.Players, testingMycoId, countsTowardRoundCompletion: true);
                }
                onComplete?.Invoke();
                // Restore original player types and strategies before UI updates
                foreach (var state in originalStates)
                {
                    state.player.SetPlayerType(state.type);
                    state.player.SetMutationStrategy(state.strategy);
                }
                setFastForwardFlag(false);
                ui.GameLogRouter.DisableSilentMode();
                gameManager.gridVisualizer.RenderBoard(board, true); ui.RightSidebar?.UpdatePlayerSummaries(board.Players); ui.RightSidebar?.SortPlayerSummaryRows(board.Players); float occupancy = board.GetOccupiedTileRatio() * 100f; ui.RightSidebar?.SetRoundAndOccupancy(board.CurrentRound, occupancy); ui.MoldProfileRoot?.ApplyDeferredRefreshIfNeeded();
                if (skipToEnd) { gameManager.TriggerEndGameFromFastForward(); yield break; }
                gameManager.ArmImmediateFinalRoundAfterFastForward();
                gameManager.SuppressNextPhaseIntroFeedback();
                if (testingMycoId.HasValue) gameManager.StartMycovariantDraftPhase(); else { gameManager.StartNextRound(); }
            }
            finally
            {
                // Defensive restoration in case of exception prior to normal restoration
                foreach (var state in originalStates)
                {
                    if (state.player.PlayerType != state.type) state.player.SetPlayerType(state.type);
                    if (state.player.MutationStrategy != state.strategy) state.player.SetMutationStrategy(state.strategy);
                }
                setFastForwardFlag(false); ui.GameLogRouter.DisableSilentMode();
            }
        }

        private void RunSilentPendingHypervariationDrafts(GameBoard board, GameUIManager ui, int? testingMycoId)
        {
            while (board.TryDequeuePendingHypervariationDraftPlayerId(out int playerId))
            {
                Player? draftPlayer = board.Players.FirstOrDefault(player => player.PlayerId == playerId);
                if (draftPlayer == null)
                {
                    continue;
                }

                RunSilentDraft(board, ui, new List<Player> { draftPlayer }, testingMycoId, countsTowardRoundCompletion: false);
            }
        }

        private void RunSilentDraft(GameBoard board, GameUIManager ui, IReadOnlyList<Player> draftPlayers, int? testingMycoId, bool countsTowardRoundCompletion)
        {
            Func<Player, List<Mycovariant>, Mycovariant>? custom = null; var pool = gameManager.GetPersistentPool(); var rng = gameManager.GetRng();
            var randomStreams = new RandomStreamContract(gameManager.GetGameplaySeed());
            if (testingMycoId.HasValue) { var testingMyco = MycovariantRepository.All.FirstOrDefault(m => m.Id == testingMycoId.Value); if (testingMyco != null && !testingMyco.IsUniversal) { pool.TemporarilyRemoveFromPool(testingMycoId.Value); custom = (player, choices) => { var decisionRng = randomStreams.CreateAiDecisionRandom(player.PlayerId, board.CurrentRound, "testing-mycovariant-draft", player.PlayerMycovariants.Count); return choices.Where(c => c.Id != testingMycoId.Value).OrderByDescending(m => m.GetBaseAIScore(player, board)).ThenBy(_ => decisionRng.Next()).FirstOrDefault() ?? choices.First(); }; } }
            var campaignStartDifficulty = gameManager.CurrentGameMode == FungusToast.Unity.Campaign.GameMode.Campaign
                ? gameManager.CampaignController?.CurrentStartDifficulty
                : null;
            MycovariantDraftManager.RunDraft(
                draftPlayers.ToList(),
                pool,
                board,
                rng,
                player => randomStreams.CreateAiDecisionRandom(
                    player.PlayerId,
                    board.CurrentRound,
                    "mycovariant-draft",
                    player.PlayerMycovariants.Count),
                ui.GameLogRouter,
                MycovariantGameBalance.MycovariantSelectionDraftSize,
                custom,
                campaignStartDifficulty);
            if (countsTowardRoundCompletion)
            {
                gameManager.MarkMycovariantDraftCompleteForRound(board.CurrentRound);
            }
            if (testingMycoId.HasValue) { var testingMyco = MycovariantRepository.All.FirstOrDefault(m => m.Id == testingMycoId.Value); if (testingMyco != null && !testingMyco.IsUniversal) pool.RestoreToPool(testingMycoId.Value); }
        }

        private IEnumerator RunSilentMutationPhase(GameBoard board, MutationManager mm, GameUIManager ui)
        {
            var all = mm.AllMutations.Values.ToList();
            var randomStreams = new RandomStreamContract(gameManager.GetGameplaySeed());
            TurnEngine.AssignMutationPoints(
                board,
                board.Players,
                all,
                gameManager.GetRng(),
                player => randomStreams.CreateAiDecisionRandom(player.PlayerId, board.CurrentRound, "mutation-spending"),
                ui.GameLogRouter);
            yield return null;
        }
        private Dictionary<int, int> silentFailedGrowthsByPlayerId = new();
        private IEnumerator RunSilentGrowthPhase(GameBoard board)
        {
            silentFailedGrowthsByPlayerId = TurnEngine.RunGrowthPhase(board, board.Players, gameManager.GetRng(), gameManager.GameUI.GameLogRouter);
            yield return null;
        }
        private IEnumerator RunSilentDecayPhase(GameBoard board)
        {
            TurnEngine.RunDecayPhase(board, board.Players, silentFailedGrowthsByPlayerId, gameManager.GetRng(), gameManager.GameUI.GameLogRouter);
            yield return null;
        }
        public IEnumerator WaitForFadeInAnimationsToComplete(GridVisualizer gv) { if (gv == null) yield break; while (gv.HasActiveAnimations) yield return null; }
    }
}
