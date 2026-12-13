using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FungusToast.Core.Board;
using FungusToast.Core.Mutations;
using FungusToast.Core.Growth;
using FungusToast.Core.Phases;
using FungusToast.Core.Players;
using UnityEngine.Tilemaps;
using FungusToast.Unity.Grid;
using FungusToast.Unity;
using FungusToast.Unity.UI.MutationTree;
using FungusToast.Unity.UI.Tooltips;
using FungusToast.Unity.UI.Onboarding;
using System.Linq;
using FungusToast.Core.Metrics;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

#nullable enable

namespace FungusToast.Unity.UI.MutationTree
{
    public class UI_MutationManager : MonoBehaviour
    {
        private const string BeaconSelectionPrompt = "Click a highlighted tile to place your Chemotactic Beacon.";
        private const string BeaconRotLineWarning = "Blocked by rot: this Beacon cannot reach the marker.";
        private const string BeaconRotSpiralWarning = "The marker is reachable, but spiral growth stops at rot.";
        private const string SpendPointsTooltipText = "Open your upgrades and spend your mutation points now.";
        private const string BankPointsTooltipText = "Ends your mutation phase now.\nYour unspent points carry over to next round,\nso you can save up for a mutation you can't afford yet.";
        private const string FinalRoundSpendPointsTooltipText = "Final round: this is your last mutation phase.\nOne more growth and decay cycle follows,\nthen living cells decide the ranking.";
        private const string FinalRoundBankPointsTooltipText = "Ends your mutation phase now.\nThis is the final round, so banked points\nwill never be spent.";
        private const float SpendButtonMinWidth = 220f;
        private const float SpendButtonMinHeight = 40f;
        private const float SpendButtonTwoLineHeight = 60f;
        private const float SpendPointsRowHeight = 82f;
        private const float BankButtonMinWidth = 220f;
        private const float BankButtonMinHeight = UIStyleTokens.Interaction.MinimumTargetSize;
        private const float HeaderControlsHeight = 40f;
        private const float HeaderControlsHorizontalInset = 16f;
        private const float HeaderControlsSpacing = 12f;
        private const float HeaderButtonIconSize = 18f;
        private const float HeaderButtonContentSpacing = 8f;
        private const float HeaderButtonHorizontalPadding = 18f;
        private const float ReturnButtonMinWidth = 176f;
        private const string ReturnButtonLabel = "Return to Board";
        private const string ReturnButtonTooltipText = "Close the mutation workspace and return to the toast. Your unspent points remain available this turn.";
        private const float MutationPanelTopInsetPadding = 6f;
        private const float BankPointsCoachmarkWidth = 360f;
        private const float BankPointsCoachmarkHeight = 194f;
        private const float BankPointsCoachmarkHorizontalOffset = 5f;
        private const float BankPointsCoachmarkVerticalOffset = -12f;
        // The Bank Points button sits in the tree header beside Return to Board, so its intro hangs
        // below the header instead of to the right, where it covered Return to Board.
        private const float BankPointsCoachmarkBelowButtonGap = 10f;

        private enum MutationInspectorDockSide
        {
            Left,
            Right
        }

        [Header("General UI References")]
        private MutationManager mutationManager = null!;
        private GameObject mutationTreePanel = null!;
        [SerializeField] private Button spendPointsButton = null!;
        [SerializeField] private TextMeshProUGUI spendPointsButtonText = null!;
        [SerializeField] private Outline buttonOutline = null!;

        [Header("Mold Icon Display")]
        [SerializeField] private Image playerMoldIcon = null!;
        [SerializeField] private GridVisualizer gridVisualizer = null!;

        [Header("Mutation Tree Dynamic UI")]
        [SerializeField] private MutationTreeBuilder mutationTreeBuilder = null!;

        [Header("Dock")]
        [SerializeField] private Button dockButton = null!;
        [SerializeField] private TextMeshProUGUI dockButtonText = null!;

        [Header("UI Wiring")]
        [SerializeField] private TextMeshProUGUI mutationPointsCounterText = null!;
        // The per-round income suffix on the points counter is drawn smaller than the count itself.
        private const int MutationPointsIncomeFontScalePercent = 80;
        // The counter is the header row's title: bold like the header buttons beside it, and a step above their 18px labels.
        private const float MutationPointsCounterFontSize = 24f;
        [SerializeField] private Button bankPointsButton = null!;
        [SerializeField] private Sprite? bankPointsButtonIcon;
        [SerializeField] private AudioClip? mutationUpgradeSuccessClip = null;
        [SerializeField, Range(0f, 1f)] private float mutationUpgradeSuccessVolume = 1f;
        [SerializeField] private AudioClip? mutationBankPointsClip = null;
        [SerializeField, Range(0f, 1f)] private float mutationBankPointsVolume = 1f;
        [SerializeField] private AudioClip? mutationPointBonusPopClip = null;
        [SerializeField, Range(0f, 1f)] private float mutationPointBonusPopVolume = 1f;

        [Header("Tree Sliding Settings")]
        public float slideDuration = 0.5f;
        public Vector2 hiddenPosition = new Vector2(-1920, 0);
        public Vector2 visiblePosition = new Vector2(0, 0);

        [Header("Pulse Settings")]
        public float pulseStrength = 0.05f;
        public float pulseSpeed = 2f;

        [Header("Shimmer Settings")]
        [Tooltip("Stagger delay between each node shimmer when panel opens")]
        public float shimmerStaggerDelay = 0.03f;

        private RectTransform mutationTreeRect = null!;
        private RectTransform parentRectTransform = null!;
        private RectTransform mutationScrollViewRect = null!;
        private RectTransform mutationViewportRect = null!;
        private RectTransform mutationScrollViewContentRect = null!;
        private Canvas rootCanvas = null!;
        private Vector3 originalButtonScale;
        private Vector3 originalCounterScale;
        private bool isTreeOpen = false;
        private bool isSliding = false;
        // PopulateAllMutations can run while this object is still inactive (game start builds the
        // tree before the HUD is shown), and coroutines can't start there, so the next-frame
        // dependency-graph refresh is parked until OnEnable.
        private bool pendingDependencyGraphRefresh;
        private bool hasDismissedSpendMutationPointsIntroThisGame;
        private bool hasDismissedMutationWorkspaceIntroThisGame;
        private TooltipTrigger spendPointsTooltipTrigger = null!;
        private AudioSource soundEffectAudioSource = null!;
        private Image? bankPointsButtonIconImage;
        private CoachmarkLayoutUtility.CoachmarkCard? bankPointsCoachmark;
        private RectTransform headerControlsRowRect = null!;
        private RectTransform headerLeftSlotRect = null!;
        private RectTransform headerCenterSlotRect = null!;
        private RectTransform headerReturnSlotRect = null!;
        // Cached by RefreshResponsiveMutationPanelLayout() so a dock-side flip
        // (UpdateMutationInspectorDockSide) repositions the inspector against the
        // exact same top inset the scroll view was last laid out with, instead of
        // recomputing GetMutationPanelTopInset() independently and risking drift.
        private float cachedMutationPanelTopInset = -1f;
        private MutationInspectorPanel? mutationInspector;
        private MutationDependencyGraphGraphic? mutationDependencyGraph;
        private MycelialBackdropGraphic? mycelialBackdrop;

        private Player? humanPlayer;
        private bool humanTurnEnded = false;
        private List<MutationNodeUI> mutationButtons = new();
        private Dictionary<int, List<int>> directDependentsByMutationId = new();
        private Dictionary<int, Mutation> mutationsById = new();
        private readonly HashSet<int> pendingPathGrowthMutationIds = new();
        private string mutationSearchQuery = string.Empty;
        private const float InspectorHoverIntentDelaySeconds = 0.3f;
        private Mutation? hoveredMutation;
        private Player? hoveredMutationPlayer;
        private Mutation? selectedMutation;
        private Player? selectedMutationPlayer;
        private Mutation? pendingHoveredMutation;
        private Player? pendingHoveredMutationPlayer;
        private Coroutine? inspectorHoverIntentCoroutine;
        private Coroutine? inspectorHoverExitCoroutine;
        private bool isInspectorPinned;
        private bool hasPersistentRelationshipFocus;
        private bool isPointerOverMutationInspector;
        private MutationInspectorDockSide mutationInspectorDockSide = MutationInspectorDockSide.Right;
        // True when the panel is wide enough for the inspector to sit beside the tree for good.
        private bool inspectorHasFixedLeftDock;
        private PendingTargetedSurgeSelection? pendingTargetedSurgeSelection;
        private Vector2 lastKnownParentSize = new(-1f, -1f);
        private int lastKnownScreenWidth = -1;
        private int lastKnownScreenHeight = -1;
        private NewPlayerTooltipId activeMutationPointsCoachmarkTooltipId = NewPlayerTooltipId.BankMutationPointsIntro;
        private bool hasDismissedBankPointsCoachmarkThisGame;
        private Dictionary<int, PlayerBoardSummary>? mutationAvailabilityBoardSummaries;
        private bool humanMimeticResilienceHasEligibleTargets = true;
        private bool humanCompetitiveAntagonismHasEligibleTargets = true;

        private sealed class PendingTargetedSurgeSelection
        {
            public PendingTargetedSurgeSelection(Mutation mutation, int reservedCost, int currentRound)
            {
                Mutation = mutation;
                ReservedCost = reservedCost;
                CurrentRound = currentRound;
            }

            public Mutation Mutation { get; }
            public int ReservedCost { get; }
            public int CurrentRound { get; }
        }

        public bool IsTreeOpen => isTreeOpen;
        public RectTransform MutationTreeRect => mutationTreeRect;
        public Transform MutationTreeTransform => mutationTreePanel != null ? mutationTreePanel.transform : transform;
        public RectTransform? SpendPointsButtonRectTransform => spendPointsButton != null ? (RectTransform)spendPointsButton.transform : null;
        public AudioClip? MutationPointBonusPopClip => mutationPointBonusPopClip;
        public float MutationPointBonusPopVolume => mutationPointBonusPopVolume;

        private void Awake()
        {
            // Resolved here, in this component's own Awake(), rather than
            // injected by GameManager/GameUIManager: this logic below needs
            // both values immediately and synchronously, and Unity does not
            // guarantee any external composition root's Awake() runs before
            // this one. Self-resolution sidesteps that ordering hazard
            // entirely instead of racing it.
            // Null-forgiving: the field is a required scene reference; the
            // missing-marker case is caught by the guard below and reported,
            // rather than being modelled as a nullable field every call site
            // would have to re-check.
            mutationTreePanel = (FindAnyObjectByType<UI_MutationTreePanelMarker>(FindObjectsInactive.Include)?.gameObject)!;
            mutationManager = FindAnyObjectByType<MutationManager>(FindObjectsInactive.Include);
            if (mutationManager == null)
                Debug.LogError("[UI_MutationManager] No MutationManager found in the scene.");

            if (mutationTreePanel != null)
            {
                CacheMutationPanelLayoutReferences();
                ApplyPanelTheme();
                EnsureMutationInspector();
            }
            else
                Debug.LogError("[UI_MutationManager] No UI_MutationTreePanelMarker found in the scene — attach it to the mutation tree panel GameObject.");

            RefreshResponsiveMutationPanelLayout();

            // The workspace is authored active so its serialized references can
            // initialize, but it must not render during startup or player setup.
            // Waiting until Start leaves a frame (and an Initialize race) where
            // its off-screen edge can bleed into the closed left HUD.
            if (!isTreeOpen && mutationTreePanel != null)
            {
                mutationTreePanel.SetActive(false);
            }

            EnsureSoundEffectAudioSource();
        }

        private void OnEnable()
        {
            SetDockButtonVisible(true);
            RefreshResponsiveMutationPanelLayout();
            StartCoroutine(RefreshResponsiveMutationPanelLayoutNextFrame());
            if (pendingDependencyGraphRefresh)
            {
                ScheduleDependencyGraphRefresh();
            }
        }

        private void OnDisable()
        {
            CancelInspectorHoverTransitions();
            hoveredMutation = null;
            hoveredMutationPlayer = null;
            selectedMutation = null;
            selectedMutationPlayer = null;
            isInspectorPinned = false;
            isPointerOverMutationInspector = false;
            // `?.` skips only a C# null; a panel already destroyed during scene teardown
            // needs Unity's overloaded null check to be left alone.
            if (mutationInspector != null)
            {
                mutationInspector.Clear();
            }
            HideBankPointsCoachmarkImmediate(false);
            SetGlobalHudControlsSuppressed(false);
            SetDockButtonVisible(false);
        }

        private void OnRectTransformDimensionsChange()
        {
            if (mutationTreeRect == null)
            {
                return;
            }

            RefreshResponsiveMutationPanelLayout();
        }

        private void Start()
        {
            bankPointsButton.onClick.AddListener(OnBankMutationPointsClicked);
            RefreshSpendPointsButtonUI();
            CaptureOriginalControlScales();
            if (mutationPointsCounterText != null)
                originalCounterScale = mutationPointsCounterText.transform.localScale;

            spendPointsButton.onClick.AddListener(OnSpendPointsClicked);

            // ── Apply the dark panel theme to all backgrounds ──
            ApplyPanelTheme();

            EnsureHeaderControlsRow();
            ApplyActionStyles();
            RestoreActionRowLayout();
            WireSpendPointsTooltip();
            RefreshResponsiveMutationPanelLayout();

            // The workspace is authored active in the scene so its references are
            // available during initialization. Keep it fully inactive until the
            // explicit open flow; an off-screen active panel can otherwise leave a
            // visible edge over the board at unusual Game-view aspect ratios.
            if (!isTreeOpen && mutationTreePanel != null)
            {
                mutationTreePanel.SetActive(false);
            }

            // ── Bank Points button tooltip ──
            WireBankPointsTooltip();
        }

        private void ApplyActionStyles()
        {
            UIStyleTokens.Button.ApplyStyle(spendPointsButton, useSelectedAsNormal: true);
            UIStyleTokens.Button.SetButtonLabelColor(spendPointsButton, UIStyleTokens.Button.TextDefault);
            StyleSpendPointsButton();

            if (mutationPointsCounterText != null)
            {
                mutationPointsCounterText.color = MutationTreeColors.PrimaryText;
                mutationPointsCounterText.alignment = TextAlignmentOptions.MidlineLeft;
                mutationPointsCounterText.fontStyle = FontStyles.Bold;
                mutationPointsCounterText.enableAutoSizing = false;
                mutationPointsCounterText.fontSize = MutationPointsCounterFontSize;
            }
        }

        private void Update()
        {
            RefreshResponsiveMutationPanelLayoutIfNeeded();
            HandleMutationWorkspaceKeyboardInput();

            if (humanPlayer != null && humanPlayer.MutationPoints > 0)
                AnimatePulse();
            else
                ResetPulse();
        }

        private void HandleMutationWorkspaceKeyboardInput()
        {
            if (!isTreeOpen || mutationInspector == null)
            {
                return;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            bool controlPressed = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
            if (controlPressed && keyboard.fKey.wasPressedThisFrame)
            {
                TMP_InputField? selectedInput = EventSystem.current?.currentSelectedGameObject
                    ?.GetComponentInParent<TMP_InputField>();
                if (selectedInput == null || mutationInspector.IsSearchFocused)
                {
                    mutationInspector.FocusSearch();
                }
            }

            if (mutationInspector.IsSearchFocused && keyboard.escapeKey.wasPressedThisFrame)
            {
                if (!string.IsNullOrEmpty(mutationSearchQuery))
                {
                    mutationInspector.ClearSearch();
                }
                else
                {
                    EventSystem.current?.SetSelectedGameObject(null);
                }

                return;
            }

            if (keyboard.escapeKey.wasPressedThisFrame
                && (isInspectorPinned || hasPersistentRelationshipFocus || hoveredMutation != null))
            {
                ClearMutationInspectorFocus();
            }

        }

        private void HandleMutationSearchChanged(string query)
        {
            mutationSearchQuery = query?.Trim() ?? string.Empty;
            ReapplyInspectedMutationState();
        }

        private void ApplyMutationSearchState()
        {
            bool searchActive = !string.IsNullOrWhiteSpace(mutationSearchQuery);
            foreach (MutationNodeUI node in mutationButtons)
            {
                node.SetSearchMatchState(searchActive, node.MatchesSearch(mutationSearchQuery));
            }
        }

        /// <summary>
        /// Resets transient UI/runtime state between games so stale coroutines and flags
        /// cannot lock spend-point interactions in the next level.
        /// </summary>
        public void ResetForNewGameState()
        {
            StopAllCoroutines();
            CaptureOriginalControlScales();
            RefreshResponsiveMutationPanelLayout();

            isTreeOpen = false;
            isSliding = false;
            humanTurnEnded = false;
            humanPlayer = null;
            mutationButtons.Clear();
            directDependentsByMutationId.Clear();
            mutationsById.Clear();
            mutationSearchQuery = string.Empty;
            hoveredMutation = null;
            hoveredMutationPlayer = null;
            selectedMutation = null;
            selectedMutationPlayer = null;
            pendingHoveredMutation = null;
            pendingHoveredMutationPlayer = null;
            inspectorHoverIntentCoroutine = null;
            inspectorHoverExitCoroutine = null;
            isInspectorPinned = false;
            hasPersistentRelationshipFocus = false;
            isPointerOverMutationInspector = false;
            mutationInspector?.Clear();
            mutationInspector?.SetPinState(false, false);
            mutationInspector?.ClearSearch();
            pendingTargetedSurgeSelection = null;
            hasDismissedSpendMutationPointsIntroThisGame = false;
            hasDismissedMutationWorkspaceIntroThisGame = false;
            activeMutationPointsCoachmarkTooltipId = NewPlayerTooltipId.BankMutationPointsIntro;
            hasDismissedBankPointsCoachmarkThisGame = false;
            HideBankPointsCoachmarkImmediate(true);

            if (mutationTreePanel != null)
            {
                mutationTreePanel.SetActive(false);
            }

            SetGlobalHudControlsSuppressed(false);

            if (mutationTreeRect != null)
            {
                mutationTreeRect.anchoredPosition = GetHiddenPosition();
            }

            if (dockButtonText != null)
            {
                dockButtonText.text = ReturnButtonLabel;
            }

            SetDockButtonVisible(false);

            if (spendPointsButton != null)
            {
                spendPointsButton.gameObject.SetActive(true);
                spendPointsButton.interactable = false;
            }

            if (bankPointsButton != null)
            {
                bankPointsButton.gameObject.SetActive(true);
                bankPointsButton.interactable = false;
            }

            SetSpendPointsButtonText("No Points Available");

            if (mutationPointsCounterText != null)
            {
                mutationPointsCounterText.text = "Mutation Points: 0";
            }

            ResetPulse();
            RestoreActionRowLayout();
        }

        public void Initialize(Player player)
        {
            if (mutationTreeRect == null && mutationTreePanel != null)
                CacheMutationPanelLayoutReferences();

            if (gridVisualizer == null)
            {
                Debug.LogError("❌ GridVisualizer is not assigned to MutationUIManager!");
                return;
            }

            if (player == null)
            {
                Debug.LogError("❌ Player passed to Initialize() is null!");
                return;
            }

            // Do NOT reset humanTurnEnded here; only do so at the true start of a new mutation phase

            humanPlayer = player;
            RefreshSpendPointsButtonUI();

            Tile tile = gridVisualizer.GetMoldIconTileForPlayer(player.PlayerId);
            if (tile != null && tile.sprite != null)
            {
                playerMoldIcon.sprite = tile.sprite;
                playerMoldIcon.enabled = true;
            }
            else
            {
                Debug.LogWarning("Player tile or tile sprite is null.");
                playerMoldIcon.enabled = false;
            }

            ConfigurePlayerHoverTargets(player.PlayerId, playerMoldIcon.enabled);

            PopulateAllMutations();
            RefreshResponsiveMutationPanelLayout();
            
            // Final safety check before starting coroutine
            if (gameObject.activeInHierarchy && enabled)
            {
                try
                {
                    StartCoroutine(SlideOutTree());
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"⚠️ Failed to start SlideOutTree coroutine: {e.Message}");
                }
            }
            else
            {
                Debug.LogWarning("⚠️ UI_MutationManager inactive, skipping SlideOutTree coroutine");
            }
        }

        // Call this ONLY at the true start of a new mutation phase
        public void StartNewMutationPhase()
        {
            humanTurnEnded = false;
        }

        public void OnSpendPointsClicked()
        {
            if (isSliding || pendingTargetedSurgeSelection != null || ShouldSuppressSpendPointsButton()) return;

            // Initialize if not already done
            if (humanPlayer == null && GameManager.Instance != null && GameManager.Instance.Board.Players.Count > 0)
            {
                Initialize(GameManager.Instance.Board.Players[0]);
            }

            if (!isTreeOpen)
                StartCoroutine(SlideInTree());
            else
                StartCoroutine(SlideOutTree());

            AcknowledgeSpendMutationPointsIntro();
            AcknowledgeWelcomeCoachmarkOnSpendPoints();
        }

        /// <summary>
        /// A player who clicks Spend Points while the welcome coachmark is still up has found the
        /// button on their own, so neither that coachmark nor the Spend Points one needs to follow.
        /// </summary>
        private void AcknowledgeWelcomeCoachmarkOnSpendPoints()
        {
            // Only counts as "found the button on their own" once the welcome is pending or up;
            // before round 1 evaluates it, the gate is just the game-start intro.
            GameManager? gameManager = GameManager.Instance;
            if (gameManager == null || !gameManager.IsWelcomeCoachmarkPendingOrVisible)
            {
                return;
            }

            gameManager.AcknowledgeWelcomeCoachmark();
            hasDismissedSpendMutationPointsIntroThisGame = true;
        }

        public void SetSpendPointsButtonVisible(bool visible)
        {
            if (spendPointsButton != null)
            {
                bool shouldShow = visible && !ShouldSuppressSpendPointsButton();
                spendPointsButton.gameObject.SetActive(shouldShow);
                if (shouldShow)
                {
                    RestoreActionRowLayout();
                    TryShowSpendMutationPointsCoachmark();
                }
            }
        }

        public void PopulateAllMutations()
        {
            if (humanPlayer == null || mutationTreeBuilder == null || mutationManager == null)
            {
                Debug.LogError("❌ Cannot build mutation tree — missing references.");
                return;
            }

            hoveredMutation = null;
            hoveredMutationPlayer = null;

            var mutations = mutationManager.GetAllMutations().ToList();
            mutationsById = mutations.ToDictionary(mutation => mutation.Id);
            BuildDirectDependentLookup(mutations);
            var layout = UI_MutationLayoutProvider.GetDefaultLayout();

            mutationButtons.Clear(); // reset in case we're rebuilding
            mutationButtons = mutationTreeBuilder.BuildTree(mutations, layout, humanPlayer, this);
            EnsureMutationDependencyGraph();
            mutationDependencyGraph?.Configure(mutationButtons, mutations);
            ScheduleDependencyGraphRefresh();
            Mutation? initialMutation = selectedMutation != null
                ? mutations.FirstOrDefault(candidate => candidate.Id == selectedMutation.Id)
                : mutations.FirstOrDefault(candidate => candidate.Id == MutationIds.MycelialBloom) ?? mutations.FirstOrDefault();
            if (initialMutation != null)
            {
                selectedMutation = initialMutation;
                selectedMutationPlayer = humanPlayer;
            }
            RefreshAllMutationButtons();
            RefreshResponsiveMutationPanelLayout();
        }

        public void TryUpgradeMutation(Mutation mutation, Action<bool> onResolved)
        {
            var player = humanPlayer;
            if (player == null)
            {
                Debug.LogWarning("⚠️ Cannot upgrade mutation because no human player is initialized.");
                onResolved?.Invoke(false);
                return;
            }

            if (mutation.Id == MutationIds.ChemotacticBeacon)
            {
                StartCoroutine(ResolveChemotacticBeaconUpgrade(mutation, onResolved));
                return;
            }

            int currentRound = GameManager.Instance.Board.CurrentRound;
            var board = GameManager.Instance.Board;

            // Get the observer through GameManager's GameUI.GameLogRouter
            var observer = GameManager.Instance.GameUI.GameLogRouter;
            HashSet<int> satisfiedBeforePurchase = GetPrerequisiteSatisfiedMutationIds(player);

            if (player.TryUpgradeMutation(mutation, observer, currentRound, board, mutationAvailabilityBoardSummaries))
            {
                RefreshSpendPointsButtonUI();
                RefreshAllMutationButtons(); // <-- Ensures hourglass overlays update
                GrowNewlyUnlockedPaths(satisfiedBeforePurchase, player);
                PlayMutationUpgradeSuccessSound();
                TryEndHumanTurn();
                onResolved?.Invoke(true);
                return;
            }

            Debug.LogWarning($"⚠️ Player {player.PlayerId} failed to upgrade {mutation.Name}");
            onResolved?.Invoke(false);
        }

        private IEnumerator ResolveChemotacticBeaconUpgrade(Mutation mutation, Action<bool> onResolved)
        {
            var gameManager = GameManager.Instance;
            var board = gameManager?.Board;
            if (gameManager == null || board == null || humanPlayer == null)
            {
                onResolved?.Invoke(false);
                yield break;
            }

            if (pendingTargetedSurgeSelection != null)
            {
                onResolved?.Invoke(false);
                yield break;
            }

            int currentRound = board.CurrentRound;
            if (!humanPlayer.CanUpgrade(mutation, currentRound, board, mutationAvailabilityBoardSummaries))
            {
                onResolved?.Invoke(false);
                yield break;
            }

            var validTiles = board.AllTiles()
                .Where(tile => board.IsTileOpenForChemobeacon(tile.TileId))
                .ToList();
            if (validTiles.Count == 0)
            {
                Debug.LogWarning("⚠️ No valid Chemobeacon tiles are available.");
                onResolved?.Invoke(false);
                yield break;
            }

            int reservedCost = humanPlayer.GetMutationPointCost(mutation);
            if (humanPlayer.MutationPoints < reservedCost)
            {
                onResolved?.Invoke(false);
                yield break;
            }

            HashSet<int> satisfiedBeforeTargetSelection = GetPrerequisiteSatisfiedMutationIds(humanPlayer);
            pendingTargetedSurgeSelection = new PendingTargetedSurgeSelection(mutation, reservedCost, currentRound);
            RefreshSpendPointsButtonUI();
            RefreshAllMutationButtons();
            SetMutationChoiceLocked(true);
            ForceCloseTreePanel();

            bool resolved = false;
            bool success = false;
            var observer = gameManager.GameUI.GameLogRouter;
            int projectedLevel = Math.Min(humanPlayer.GetMutationLevel(mutation.Id) + 1, mutation.MaxLevel);

            TileSelectionController.Instance.PromptSelectBoardTile(
                tile => board.IsTileOpenForChemobeacon(tile.TileId),
                tile =>
                {
                    success = humanPlayer.TryActivateReservedTargetedSurge(
                        mutation,
                        board,
                        tile.TileId,
                        observer,
                        currentRound,
                        reservedCost);

                    pendingTargetedSurgeSelection = null;
                    if (success)
                    {
                        var placedTile = board.GetTileById(tile.TileId);
                        if (placedTile != null)
                        {
                            observer.RecordChemobeaconPlacement(humanPlayer.PlayerId, placedTile.X, placedTile.Y);
                        }

                        RefreshSpendPointsButtonUI();
                        RefreshAllMutationButtons();
                        GrowNewlyUnlockedPaths(satisfiedBeforeTargetSelection, humanPlayer);
                        PlayMutationUpgradeSuccessSound();
                        TryEndHumanTurn();
                    }
                    else
                    {
                        RefreshSpendPointsButtonUI();
                        RefreshAllMutationButtons();
                    }

                    SetMutationChoiceLocked(false);

                    resolved = true;
                },
                () =>
                {
                    pendingTargetedSurgeSelection = null;
                    RefreshSpendPointsButtonUI();
                    RefreshAllMutationButtons();
                    SetMutationChoiceLocked(false);
                    resolved = true;
                },
                BeaconSelectionPrompt,
                showCancelButton: true,
                cancelButtonLabel: "Cancel (Esc)",
                cancellable: true
            );

            TileSelectionController.Instance.SetHoverPreviewCallback(tileId =>
            {
                var selection = TileSelectionController.Instance;
                if (selection == null || !selection.HasActiveSelection)
                {
                    gridVisualizer?.ClearChemotacticBeaconPreview();
                    return;
                }
                if (tileId < 0)
                {
                    gridVisualizer?.ClearChemotacticBeaconPreview();
                    gameManager.ShowSelectionPrompt(BeaconSelectionPrompt, true, "Cancel (Esc)", () => selection.CancelSelection());
                    return;
                }

                var projection = ChemotacticBeaconHelper.GetProjectedGrowthPath(humanPlayer, board, tileId, projectedLevel, humanPlayer.GetSurgeDuration(mutation));
                string prompt = BeaconSelectionPrompt;
                if (projection.BlockingRotTileId.HasValue)
                {
                    string warning = projection.MarkerBlockedByRot ? BeaconRotLineWarning : BeaconRotSpiralWarning;
                    string warningColor = ColorUtility.ToHtmlStringRGB(UIStyleTokens.State.Warning);
                    prompt = $"<color=#{warningColor}>{warning}</color>";
                }
                gameManager.ShowSelectionPrompt(prompt, true, "Cancel (Esc)", () => selection.CancelSelection());
                if (gridVisualizer == null) return;
                if (projection.OriginTileId < 0)
                {
                    gridVisualizer.ClearChemotacticBeaconPreview();
                    return;
                }

                gridVisualizer.ShowChemotacticBeaconPreview(projection.TraversedTileIds, projection.OriginTileId, projection.GrowthTileIds);
            });

            while (!resolved)
            {
                yield return null;
            }

            onResolved?.Invoke(success);
        }

        private void EnsureSoundEffectAudioSource()
        {
            if (soundEffectAudioSource != null)
            {
                return;
            }

            soundEffectAudioSource = GetComponent<AudioSource>();
            if (soundEffectAudioSource == null)
            {
                soundEffectAudioSource = gameObject.AddComponent<AudioSource>();
            }

            soundEffectAudioSource.playOnAwake = false;
            soundEffectAudioSource.loop = false;
            soundEffectAudioSource.spatialBlend = 0f;
        }

        private void PlayMutationUpgradeSuccessSound()
        {
            if (mutationUpgradeSuccessClip == null)
            {
                return;
            }

            EnsureSoundEffectAudioSource();
            float effectiveVolume = SoundEffectsSettings.GetEffectiveVolume(mutationUpgradeSuccessVolume);
            if (effectiveVolume <= 0f)
            {
                return;
            }

            soundEffectAudioSource.PlayOneShot(mutationUpgradeSuccessClip, effectiveVolume);
        }

        private void PlayMutationBankPointsSound()
        {
            if (mutationBankPointsClip == null)
            {
                return;
            }

            EnsureSoundEffectAudioSource();
            float effectiveVolume = SoundEffectsSettings.GetEffectiveVolume(mutationBankPointsVolume);
            if (effectiveVolume <= 0f)
            {
                return;
            }

            soundEffectAudioSource.PlayOneShot(mutationBankPointsClip, effectiveVolume);
        }

        public void RefreshSpendPointsButtonUI()
        {
            if (spendPointsButton == null || buttonOutline == null || humanPlayer == null)
                return;

            RefreshFinalRoundTooltips();

            if (ShouldSuppressSpendPointsButton())
            {
                spendPointsButton.gameObject.SetActive(false);
                spendPointsButton.interactable = false;
                buttonOutline.enabled = false;

                if (mutationPointsCounterText != null)
                    mutationPointsCounterText.text = FormatMutationPointsCounter(humanPlayer.MutationPoints);

                return;
            }

            if (pendingTargetedSurgeSelection != null)
            {
                spendPointsButton.interactable = false;
                SetSpendPointsButtonText("Choosing Tile");
                buttonOutline.enabled = false;

                if (mutationPointsCounterText != null)
                    mutationPointsCounterText.text = FormatMutationPointsCounter(humanPlayer.MutationPoints);

                return;
            }

            int points = humanPlayer.MutationPoints;
            if (points > 0)
            {
                spendPointsButton.interactable = true;
                SetSpendPointsButtonText(BuildSpendPointsLabel(points));
                buttonOutline.enabled = true;
            }
            else
            {
                spendPointsButton.interactable = false;
                SetSpendPointsButtonText("No Points Available");
                buttonOutline.enabled = false;
            }

            if (mutationPointsCounterText != null)
                mutationPointsCounterText.text = FormatMutationPointsCounter(points);
        }

        /// <summary>
        /// The points counter plus the guaranteed income the colony gets each round, so a player
        /// can plan a save-up without counting rounds. Bonus income from mutations is chance-based
        /// and is left out.
        /// </summary>
        private string FormatMutationPointsCounter(int points)
        {
            if (humanPlayer == null)
            {
                return $"Mutation Points: {points}";
            }

            return $"Mutation Points: {points}  <size={MutationPointsIncomeFontScalePercent}%><color=#{UIStyleTokens.ToHtmlRgb(UIStyleTokens.Text.Secondary)}>+{humanPlayer.GetMutationPointIncome()} per round</color></size>";
        }

        private void AnimatePulse()
        {
            float pulse = Mathf.Sin(Time.time * pulseSpeed);
            float scale = 1f + pulse * pulseStrength;

            if (spendPointsButton != null)
                spendPointsButton.transform.localScale = originalButtonScale * scale;

            if (mutationPointsCounterText != null)
                mutationPointsCounterText.transform.localScale = originalCounterScale * scale;

            if (buttonOutline != null)
            {
                Color baseColor = MutationTreeColors.PulseOutline;
                float normalizedPulse = (pulse + 1f) / 2f;
                float alpha = Mathf.Lerp(0.5f, 1f, normalizedPulse);
                buttonOutline.effectColor = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
            }
        }

        private void ResetPulse()
        {
            CaptureOriginalControlScales();

            if (spendPointsButton != null)
                spendPointsButton.transform.localScale = originalButtonScale;

            if (mutationPointsCounterText != null)
                mutationPointsCounterText.transform.localScale = originalCounterScale;
        }

        public void TogglePanelDock()
        {
            if (!isActiveAndEnabled || mutationTreePanel == null)
            {
                return;
            }

            if (pendingTargetedSurgeSelection != null)
                return;

            if (isSliding)
                return;

            if (isTreeOpen)
                StartCoroutine(SlideOutTree());
            else
                StartCoroutine(SlideInTree());
        }

        public void ForceCloseTreePanel()
        {
            if (mutationTreePanel == null)
            {
                return;
            }

            StopAllCoroutines();

            isTreeOpen = false;
            isSliding = false;
            ApplyResponsiveMutationPanelLayout();

            if (mutationTreeRect != null)
            {
                mutationTreeRect.anchoredPosition = GetHiddenPosition();
            }

            mutationTreePanel.SetActive(false);
            SetGlobalHudControlsSuppressed(false);

            if (dockButtonText != null)
            {
                dockButtonText.text = ReturnButtonLabel;
            }

            SetDockButtonVisible(false);
        }



        private IEnumerator SlideInTree()
        {
            isSliding = true;

            mutationTreePanel.SetActive(true);
            SetGlobalHudControlsSuppressed(true);
            SetDockButtonVisible(true);
            isTreeOpen = true;
            RefreshResponsiveMutationPanelLayout();
            yield return null;
            RefreshResponsiveMutationPanelLayout();

            Vector2 startingPos = mutationTreeRect.anchoredPosition;
            Vector2 targetVisiblePosition = GetVisiblePosition();
            float elapsedTime = 0f;

            while (elapsedTime < slideDuration)
            {
                mutationTreeRect.anchoredPosition = Vector2.Lerp(startingPos, targetVisiblePosition, elapsedTime / slideDuration);
                elapsedTime += Time.deltaTime;
                yield return null;
            }

            mutationTreeRect.anchoredPosition = targetVisiblePosition;

            ConfigureReturnToBoardButton();

            isSliding = false;

            if (pendingPathGrowthMutationIds.Count > 0)
            {
                mutationDependencyGraph?.GrowNewlyUnlockedPaths(pendingPathGrowthMutationIds);
                pendingPathGrowthMutationIds.Clear();
            }

            // ── Play shimmer on affordable nodes after panel opens ──
            if (humanPlayer != null && humanPlayer.MutationPoints > 0)
                StartCoroutine(PlayAffordableShimmer());

            TryShowMutationWorkspaceIntro();
            TryShowBankPointsCoachmark();
        }

        private IEnumerator SlideOutTree()
        {
            isSliding = true;

            isTreeOpen = false;
            mutationSearchQuery = string.Empty;
            mutationInspector?.ClearSearch();
            RefreshResponsiveMutationPanelLayout();

            Vector2 startingPos = mutationTreeRect.anchoredPosition;
            Vector2 targetHiddenPosition = GetHiddenPosition();
            float elapsedTime = 0f;

            while (elapsedTime < slideDuration)
            {
                mutationTreeRect.anchoredPosition = Vector2.Lerp(startingPos, targetHiddenPosition, elapsedTime / slideDuration);
                elapsedTime += Time.deltaTime;
                yield return null;
            }

            mutationTreeRect.anchoredPosition = targetHiddenPosition;
            mutationTreePanel.SetActive(false);
            SetGlobalHudControlsSuppressed(false);
            HideBankPointsCoachmarkImmediate(false);

            if (dockButtonText != null)
                dockButtonText.text = ReturnButtonLabel;

            SetDockButtonVisible(false);
            isSliding = false;
        }

        private void SetDockButtonVisible(bool visible)
        {
            if (dockButton != null)
            {
                dockButton.gameObject.SetActive(visible);
            }
        }

        private static void SetGlobalHudControlsSuppressed(bool suppressed)
        {
            GameManager.Instance?.GameUI?.PauseMenuPanel?.SetHudControlsSuppressed(suppressed);
        }

        private void TryEndHumanTurn()
        {
            if (!humanTurnEnded && humanPlayer != null && humanPlayer.MutationPoints <= 0)
            {
                EndHumanMutationPhase();
            }
        }

        private IEnumerator ClosePanelThenTriggerAI()
        {
            var player = humanPlayer;

            if (isTreeOpen)
                yield return StartCoroutine(SlideOutTree());
            // Multi-human: now signal GameManager to advance to next human
            if (player != null && GameManager.Instance != null && GameManager.Instance.ConfiguredHumanPlayerCount > 1)
            {
                GameManager.Instance.OnHumanMutationTurnFinished(player);
                yield break;
            }
            // Single human: go straight to AI spending
            var gameManager = GameManager.Instance;
            if (gameManager != null)
            {
                gameManager.SpendAllMutationPointsForAIPlayers();
            }
        }

        public void RefreshAllMutationButtons()
        {
            RefreshMutationAvailabilityCache();

            foreach (var button in mutationButtons)
            {
                button.UpdateDisplay();
            }

            ReapplyInspectedMutationState();
        }

        public bool IsMutationDisabledBecauseNoEffect(Mutation mutation, Player player)
        {
            if (mutation == null || player == null)
                return false;

            if (humanPlayer == null || player.PlayerId != humanPlayer.PlayerId)
                return false;

            if (mutationAvailabilityBoardSummaries == null)
                RefreshMutationAvailabilityCache();

            return mutation.Id switch
            {
                MutationIds.MimeticResilience => !humanMimeticResilienceHasEligibleTargets,
                MutationIds.CompetitiveAntagonism => !humanCompetitiveAntagonismHasEligibleTargets,
                _ => false
            };
        }

        public IReadOnlyDictionary<int, PlayerBoardSummary>? GetMutationAvailabilityBoardSummaries()
        {
            return mutationAvailabilityBoardSummaries;
        }

        private void RefreshMutationAvailabilityCache()
        {
            var board = GameManager.Instance?.Board;
            if (board == null || humanPlayer == null)
            {
                mutationAvailabilityBoardSummaries = null;
                humanMimeticResilienceHasEligibleTargets = true;
                humanCompetitiveAntagonismHasEligibleTargets = true;
                return;
            }

            mutationAvailabilityBoardSummaries = BoardUtilities.GetPlayerBoardSummaries(board.Players, board);
            humanMimeticResilienceHasEligibleTargets = MycelialSurgeMutationProcessor.HasMimeticResilienceEligibleTargets(
                humanPlayer,
                board.Players,
                board,
                mutationAvailabilityBoardSummaries);
            humanCompetitiveAntagonismHasEligibleTargets = MycelialSurgeMutationProcessor.HasCompetitiveAntagonismEligibleTargets(
                humanPlayer,
                board.Players,
                board,
                mutationAvailabilityBoardSummaries);
        }

        public Mutation? GetMutationById(int id)
        {
            return mutationManager?.GetMutationById(id);
        }

        public void HandleMutationNodeHover(Mutation mutation, Player player)
        {
            CancelInspectorHoverExit();
            if (isInspectorPinned)
            {
                return;
            }

            if (hoveredMutation == null || hoveredMutation.Id == mutation.Id)
            {
                CancelInspectorHoverIntent();
                hoveredMutation = mutation;
                hoveredMutationPlayer = player;
                if (!hasPersistentRelationshipFocus)
                {
                    RememberInspectedMutation(mutation, player);
                }
                ReapplyInspectedMutationState();
                return;
            }

            CancelInspectorHoverIntent();
            pendingHoveredMutation = mutation;
            pendingHoveredMutationPlayer = player;
            inspectorHoverIntentCoroutine = StartCoroutine(ApplyInspectorHoverAfterDelay());
        }

        public void HandleMutationNodeHoverExit(Mutation mutation)
        {
            if (pendingHoveredMutation != null && pendingHoveredMutation.Id == mutation.Id)
            {
                CancelInspectorHoverIntent();
            }

            if (isInspectorPinned || isPointerOverMutationInspector)
            {
                return;
            }

            CancelInspectorHoverExit();
            inspectorHoverExitCoroutine = StartCoroutine(ClearInspectorHoverAfterDelay());
        }

        public void HandleMutationNodeSelected(Mutation mutation, Player player)
        {
            if (mutation == null || player == null)
            {
                return;
            }

            CancelInspectorHoverTransitions();
            hoveredMutation = null;
            hoveredMutationPlayer = null;
            selectedMutation = mutation;
            selectedMutationPlayer = player;
            isInspectorPinned = false;
            hasPersistentRelationshipFocus = true;
            ReapplyInspectedMutationState();
        }

        private void ToggleMutationInspectorPin()
        {
            if (isInspectorPinned)
            {
                isInspectorPinned = false;
                ReapplyInspectedMutationState();
                return;
            }

            Mutation? mutationToPin = hoveredMutation ?? selectedMutation;
            Player? playerToPin = hoveredMutationPlayer ?? selectedMutationPlayer;
            if (mutationToPin == null || playerToPin == null)
            {
                return;
            }

            CancelInspectorHoverTransitions();
            selectedMutation = mutationToPin;
            selectedMutationPlayer = playerToPin;
            hoveredMutation = null;
            hoveredMutationPlayer = null;
            isInspectorPinned = true;
            hasPersistentRelationshipFocus = true;
            ReapplyInspectedMutationState();
        }

        private void HandleMutationInspectorPointerEnter()
        {
            isPointerOverMutationInspector = true;
            CancelInspectorHoverTransitions();
        }

        private void HandleMutationInspectorPointerExit()
        {
            isPointerOverMutationInspector = false;
            if (!isInspectorPinned && hoveredMutation != null)
            {
                CancelInspectorHoverExit();
                inspectorHoverExitCoroutine = StartCoroutine(ClearInspectorHoverAfterDelay());
            }
        }

        private IEnumerator ApplyInspectorHoverAfterDelay()
        {
            yield return new WaitForSecondsRealtime(InspectorHoverIntentDelaySeconds);
            inspectorHoverIntentCoroutine = null;
            if (isInspectorPinned || isPointerOverMutationInspector || pendingHoveredMutation == null)
            {
                pendingHoveredMutation = null;
                pendingHoveredMutationPlayer = null;
                yield break;
            }

            hoveredMutation = pendingHoveredMutation;
            hoveredMutationPlayer = pendingHoveredMutationPlayer;
            if (!hasPersistentRelationshipFocus)
            {
                RememberInspectedMutation(hoveredMutation, hoveredMutationPlayer);
            }
            pendingHoveredMutation = null;
            pendingHoveredMutationPlayer = null;
            ReapplyInspectedMutationState();
        }

        private void RememberInspectedMutation(Mutation? mutation, Player? player)
        {
            if (mutation == null || player == null)
            {
                return;
            }

            selectedMutation = mutation;
            selectedMutationPlayer = player;
        }

        private IEnumerator ClearInspectorHoverAfterDelay()
        {
            yield return new WaitForSecondsRealtime(InspectorHoverIntentDelaySeconds);
            inspectorHoverExitCoroutine = null;
            if (isInspectorPinned || isPointerOverMutationInspector)
            {
                yield break;
            }

            hoveredMutation = null;
            hoveredMutationPlayer = null;
            ReapplyInspectedMutationState();
        }

        private void CancelInspectorHoverTransitions()
        {
            CancelInspectorHoverIntent();
            CancelInspectorHoverExit();
        }

        private void CancelInspectorHoverIntent()
        {
            if (inspectorHoverIntentCoroutine != null)
            {
                StopCoroutine(inspectorHoverIntentCoroutine);
                inspectorHoverIntentCoroutine = null;
            }

            pendingHoveredMutation = null;
            pendingHoveredMutationPlayer = null;
        }

        private void CancelInspectorHoverExit()
        {
            if (inspectorHoverExitCoroutine != null)
            {
                StopCoroutine(inspectorHoverExitCoroutine);
                inspectorHoverExitCoroutine = null;
            }
        }

        private void FocusMutationFromInspector(int mutationId)
        {
            if (humanPlayer == null)
            {
                return;
            }

            MutationNodeUI? node = mutationButtons.FirstOrDefault(candidate => candidate.MutationId == mutationId);
            if (node == null)
            {
                return;
            }

            int previousMutationId = (hoveredMutation ?? selectedMutation)?.Id ?? -1;
            hoveredMutation = null;
            hoveredMutationPlayer = null;
            selectedMutation = node.GetMutation();
            selectedMutationPlayer = humanPlayer;
            isInspectorPinned = true;
            hasPersistentRelationshipFocus = true;
            ReapplyInspectedMutationState();
            mutationDependencyGraph?.EmphasizeDirectRoute(previousMutationId, mutationId);
            ScrollMutationNodeIntoView(node);
        }

        private void ClearMutationInspectorFocus()
        {
            CancelInspectorHoverTransitions();
            hoveredMutation = null;
            hoveredMutationPlayer = null;
            selectedMutation = null;
            selectedMutationPlayer = null;
            isInspectorPinned = false;
            hasPersistentRelationshipFocus = false;
            ReapplyInspectedMutationState();
        }

        private void ScrollMutationNodeIntoView(MutationNodeUI node)
        {
            if (node == null || mutationScrollViewContentRect == null || mutationViewportRect == null)
            {
                return;
            }

            ScrollRect? scrollRect = mutationScrollViewRect != null
                ? mutationScrollViewRect.GetComponent<ScrollRect>()
                : null;
            RectTransform? nodeRect = node.transform as RectTransform;
            if (scrollRect == null || nodeRect == null)
            {
                return;
            }

            Canvas.ForceUpdateCanvases();
            Bounds nodeBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(mutationScrollViewContentRect, nodeRect);
            float scrollableHeight = mutationScrollViewContentRect.rect.height - mutationViewportRect.rect.height;
            if (scrollableHeight <= 0f)
            {
                scrollRect.verticalNormalizedPosition = 1f;
                return;
            }

            float desiredDistanceFromTop = mutationScrollViewContentRect.rect.yMax
                - nodeBounds.center.y
                - (mutationViewportRect.rect.height * 0.5f);
            scrollRect.verticalNormalizedPosition = 1f - Mathf.Clamp01(desiredDistanceFromTop / scrollableHeight);
        }

        private void ReapplyInspectedMutationState()
        {
            Mutation? inspectedMutation = hoveredMutation ?? selectedMutation;
            Player? inspectedPlayer = hoveredMutationPlayer ?? selectedMutationPlayer;

            ClearAllHighlights();
            if (inspectedMutation == null || inspectedPlayer == null)
            {
                mutationInspector?.Clear();
                mutationInspector?.SetPinState(false, false);
                ApplyMutationSearchState();
                ClearProjectedCost();
                return;
            }

            MutationNodeUI? inspectedNode = mutationButtons.FirstOrDefault(node => node.MutationId == inspectedMutation.Id);
            bool relationshipContextActive = hoveredMutation != null
                || isInspectorPinned
                || hasPersistentRelationshipFocus;
            if (relationshipContextActive)
            {
                HashSet<int> prerequisitePathIds = GetPrerequisitePathIds(inspectedMutation);
                prerequisitePathIds.Add(inspectedMutation.Id);
                HashSet<int> directDependentIds = GetDirectDependentIds(inspectedMutation.Id);
                ApplyRelationshipContext(prerequisitePathIds, directDependentIds);
                inspectedNode?.SetInspectedHighlight(true);
                HighlightPrerequisites(inspectedMutation, inspectedPlayer);
                HighlightDirectDependents(inspectedMutation);
                mutationDependencyGraph?.SetInspection(inspectedMutation.Id, inspectedPlayer);
            }
            if (inspectedNode != null)
            {
                UpdateMutationInspectorDockSide(inspectedNode);
                mutationInspector?.Show(inspectedNode, inspectedMutation, inspectedPlayer, this, FocusMutationFromInspector);
            }
            mutationInspector?.SetPinState(isInspectorPinned, inspectedNode != null);
            ApplyMutationSearchState();

            int currentLevel = inspectedPlayer.GetMutationLevel(inspectedMutation.Id);
            bool isMaxed = currentLevel >= inspectedMutation.MaxLevel;
            if (isMaxed)
            {
                ClearProjectedCost();
                return;
            }

            int cost = inspectedPlayer.GetMutationPointCost(inspectedMutation);
            ShowProjectedCost(cost, inspectedPlayer.MutationPoints >= cost);
        }

        private void OnBankMutationPointsClicked()
        {
            if (pendingTargetedSurgeSelection != null)
            {
                return;
            }

            if (humanPlayer != null)
            {
                int pointsBanked = humanPlayer.MutationPoints;
                humanPlayer.WantsToBankPointsThisTurn = true;
                AdaptationEffectProcessor.OnMutationPointsBanked(humanPlayer, pointsBanked);
                int latentPolymorphismInterest = GeneticDriftMutationProcessor.OnMutationPointsBanked_LatentPolymorphism(humanPlayer, pointsBanked);
                int bonusPointsAwarded = Math.Max(0, humanPlayer.MutationPoints - pointsBanked);
                if (bonusPointsAwarded > 0)
                {
                    RefreshSpendPointsButtonUI();
                    if (bonusPointsAwarded > latentPolymorphismInterest)
                    {
                        GameManager.Instance?.GameUI?.GameLogRouter?.RecordCompoundReserveBonus(
                            humanPlayer.PlayerId,
                            bonusPointsAwarded - latentPolymorphismInterest);
                    }
                    if (latentPolymorphismInterest > 0)
                    {
                        GameManager.Instance?.GameUI?.GameLogRouter?.RecordLatentPolymorphismInterest(
                            humanPlayer.PlayerId,
                            latentPolymorphismInterest);
                    }
                }

                PlayMutationBankPointsSound();
                EndHumanMutationPhase();
            }
        }

        private void SetMutationChoiceLocked(bool locked)
        {
            if (bankPointsButton != null)
            {
                bankPointsButton.interactable = !locked;
            }

            if (locked)
            {
                SetSpendPointsButtonInteractable(false);
            }
            else if (humanPlayer != null)
            {
                RefreshSpendPointsButtonUI();
            }
        }

        private void EndHumanMutationPhase()
        {
            humanTurnEnded = true;
            SetSpendPointsButtonInteractable(false);
            // Defer notifying GameManager until UI is closed so prompt shows cleanly
            StartCoroutine(ClosePanelThenTriggerAI());
        }

        public void DisableAllMutationButtons()
        {
            foreach (var btn in mutationButtons)
                btn.DisableUpgrade();
        }

        private void ApplyResponsiveMutationPanelLayout() => ApplyResponsiveMutationPanelLayout(GetMutationPanelTopInset());

        // Takes topInset explicitly so RefreshResponsiveMutationPanelLayout() can pass the
        // exact same value it later hands to PositionMutationInspector(). Both used to call
        // GetMutationPanelTopInset() independently, but ForceMutationPanelLayoutRebuild()
        // runs between those two calls and can shift the header row's measured rect, letting
        // the scroll view and the inspector panel align to two subtly different top insets.
        private void ApplyResponsiveMutationPanelLayout(float topInset)
        {
            if (mutationTreeRect == null)
            {
                return;
            }

            CacheMutationPanelLayoutReferences();

            // The panel's own fill shows behind the header row and any canvas the
            // workspace leaves uncovered. Give it the sidebar surface so it reads
            // as chrome around the workspace rather than as a black void.
            if (mutationTreeRect.TryGetComponent<Image>(out var panelImage))
            {
                // The scene's grey placeholder sprite multiplies the tint down to near
                // black, so draw a flat token fill instead.
                panelImage.sprite = null;
                panelImage.color = UIStyleTokens.Surface.PanelPrimary;
            }

            float targetWidth = GetTargetPanelWidth();
            if (targetWidth > 0f)
            {
                ConfigureMutationPanelRect(targetWidth);
            }

            float inspectorWidth = GetMutationInspectorWidth();
            ConfigureMutationScrollViewRect(topInset, inspectorWidth);

            if (mutationViewportRect != null)
            {
                mutationViewportRect.anchorMin = Vector2.zero;
                mutationViewportRect.anchorMax = Vector2.one;
                mutationViewportRect.offsetMin = Vector2.zero;
                mutationViewportRect.offsetMax = Vector2.zero;
                mutationViewportRect.pivot = new Vector2(0f, 1f);
            }

            if (mutationScrollViewContentRect != null)
            {
                mutationScrollViewContentRect.anchorMin = new Vector2(0.5f, 1f);
                mutationScrollViewContentRect.anchorMax = new Vector2(0.5f, 1f);
                mutationScrollViewContentRect.pivot = new Vector2(0.5f, 1f);
                mutationScrollViewContentRect.anchoredPosition = Vector2.zero;
            }

            if (!isSliding)
            {
                mutationTreeRect.anchoredPosition = isTreeOpen ? GetVisiblePosition() : GetHiddenPosition();
            }
        }

        private float GetTargetPanelWidth()
        {
            Vector2 canvasSize = GetEffectiveCanvasSize();
            if (canvasSize.x <= 0f)
            {
                return 1920f;
            }

            return canvasSize.x;
        }

        private float GetMutationPanelTopInset()
        {
            float headerTopInset = GetKnownHeaderTopInset();
            if (headerTopInset > 0f)
            {
                return headerTopInset + MutationPanelTopInsetPadding;
            }

            if (mutationTreeRect == null)
            {
                return 45f;
            }

            float topInset = 0f;
            for (int i = 0; i < mutationTreeRect.childCount; i++)
            {
                RectTransform? child = mutationTreeRect.GetChild(i) as RectTransform;
                if (child == null || child == mutationScrollViewRect)
                {
                    continue;
                }

                if (!child.gameObject.activeInHierarchy)
                {
                    continue;
                }

                if (child.anchorMin.y < 0.9f || child.anchorMax.y < 0.9f)
                {
                    continue;
                }

                float childHeight = child == headerControlsRowRect
                    ? HeaderControlsHeight
                    : child.rect.height;
                float childTopInset = Mathf.Max(0f, -child.anchoredPosition.y + (childHeight * child.pivot.y));
                topInset = Mathf.Max(topInset, childTopInset);
            }

            return topInset > 0f ? topInset + MutationPanelTopInsetPadding : 45f;
        }

        private float GetKnownHeaderTopInset()
        {
            if (TryGetTopInsetForRect(headerControlsRowRect, HeaderControlsHeight, out float headerRowInset))
            {
                return headerRowInset;
            }

            float legacyInset = 0f;
            if (TryGetTopInsetForRect(mutationPointsCounterText != null ? mutationPointsCounterText.rectTransform : null, fallbackHeight: 40f, out float pointsInset))
            {
                legacyInset = Mathf.Max(legacyInset, pointsInset);
            }

            if (TryGetTopInsetForRect(bankPointsButton != null ? bankPointsButton.transform as RectTransform : null, fallbackHeight: BankButtonMinHeight, out float bankInset))
            {
                legacyInset = Mathf.Max(legacyInset, bankInset);
            }

            return legacyInset;
        }

        private static bool TryGetTopInsetForRect(RectTransform? rectTransform, float fallbackHeight, out float topInset)
        {
            topInset = 0f;
            if (rectTransform == null || !rectTransform.gameObject.activeInHierarchy)
            {
                return false;
            }

            float rectHeight = rectTransform.rect.height > 0f ? rectTransform.rect.height : fallbackHeight;
            topInset = Mathf.Max(0f, -rectTransform.anchoredPosition.y + (rectHeight * rectTransform.pivot.y));
            return topInset > 0f;
        }

        private Vector2 GetVisiblePosition()
        {
            return visiblePosition;
        }

        private Vector2 GetHiddenPosition()
        {
            if (mutationTreeRect == null)
            {
                return hiddenPosition;
            }

            float hiddenX = -Mathf.Max(mutationTreeRect.rect.width, 1f);
            return new Vector2(hiddenX, visiblePosition.y);
        }

        private void CacheMutationPanelLayoutReferences()
        {
            if (mutationTreePanel == null)
            {
                return;
            }

            mutationTreeRect ??= mutationTreePanel.GetComponent<RectTransform>()!;
            parentRectTransform ??= (mutationTreeRect.parent as RectTransform)!;
            rootCanvas ??= mutationTreeRect.GetComponentInParent<Canvas>()?.rootCanvas!;

            if (mutationTreeRect == null)
            {
                return;
            }

            mutationScrollViewRect ??= (mutationTreeRect.Find("UI_MutationScrollView") as RectTransform)!;
            mutationViewportRect ??= (mutationScrollViewRect?.Find("UI_MutationViewport") as RectTransform)!;
            mutationScrollViewContentRect ??= (mutationViewportRect?.Find("UI_MutationScrollViewContent") as RectTransform)!;
            EnsureMycelialBackdrop();
            EnsureMutationInspector();
        }

        private void EnsureMycelialBackdrop()
        {
            if (mycelialBackdrop != null || mutationViewportRect == null)
            {
                return;
            }

            Transform existing = mutationViewportRect.Find("UI_MycelialBackdrop");
            if (existing != null)
            {
                mycelialBackdrop = existing.GetComponent<MycelialBackdropGraphic>();
                if (mycelialBackdrop != null)
                {
                    return;
                }
            }

            var backdropObject = new GameObject("UI_MycelialBackdrop", typeof(RectTransform), typeof(MycelialBackdropGraphic));
            backdropObject.layer = mutationViewportRect.gameObject.layer;
            RectTransform backdropRect = backdropObject.GetComponent<RectTransform>();
            backdropRect.SetParent(mutationViewportRect, false);
            backdropRect.anchorMin = Vector2.zero;
            backdropRect.anchorMax = Vector2.one;
            backdropRect.offsetMin = Vector2.zero;
            backdropRect.offsetMax = Vector2.zero;
            backdropRect.SetAsFirstSibling();
            mycelialBackdrop = backdropObject.GetComponent<MycelialBackdropGraphic>();
            mycelialBackdrop.raycastTarget = false;
        }

        private void ConfigureMutationPanelRect(float targetWidth)
        {
            Vector2 canvasSize = GetEffectiveCanvasSize();

            mutationTreeRect.anchorMin = new Vector2(0f, 0f);
            mutationTreeRect.anchorMax = new Vector2(0f, 1f);
            mutationTreeRect.pivot = new Vector2(0f, 0.5f);
            mutationTreeRect.sizeDelta = new Vector2(targetWidth, 0f);

            if (canvasSize.y > 0f)
            {
                mutationTreeRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, canvasSize.y);
            }
        }

        private void ConfigureMutationScrollViewRect(float topInset, float inspectorWidth)
        {
            if (mutationScrollViewRect == null)
            {
                return;
            }

            mutationScrollViewRect.anchorMin = Vector2.zero;
            mutationScrollViewRect.anchorMax = Vector2.one;
            mutationScrollViewRect.pivot = new Vector2(0f, 1f);
            mutationScrollViewRect.anchoredPosition = new Vector2(0f, -topInset);

            // On a wide canvas the inspector fits beside the tree on either side,
            // so the workspace spans the whole panel and the tree sits in its
            // centre. Reserving the inspector's width on the right only made sense
            // when the inspector has to overlap the workspace; on ultrawide it left
            // the tree off-centre with a dead strip of canvas on the right.
            float inspectorReserve = inspectorWidth + (MutationInspectorPanel.OuterGap * 2f);
            float contentWidth = mutationScrollViewContentRect != null ? mutationScrollViewContentRect.rect.width : 0f;
            bool inspectorFitsBesideTree = contentWidth > 0f
                && mutationTreeRect != null
                && mutationTreeRect.rect.width >= contentWidth + (inspectorReserve * 2f);
            // When it fits, the inspector stays docked on the tree's left and the workspace
            // starts after a left inset of one inspector width: that moves the tree right by
            // half the inspector, so the inspector and tree together sit in the panel's centre.
            inspectorHasFixedLeftDock = inspectorFitsBesideTree;
            if (inspectorFitsBesideTree)
            {
                mutationScrollViewRect.anchoredPosition = new Vector2(inspectorReserve, -topInset);
                mutationScrollViewRect.sizeDelta = new Vector2(-inspectorReserve, -topInset);
            }
            else
            {
                mutationScrollViewRect.sizeDelta = new Vector2(-inspectorReserve, -topInset);
            }

            ScrollRect scrollRect = mutationScrollViewRect.GetComponent<ScrollRect>();
            if (scrollRect != null)
            {
                scrollRect.horizontal = false;
                scrollRect.vertical = true;
            }
        }

        private float GetMutationInspectorWidth()
        {
            Vector2 canvasSize = GetEffectiveCanvasSize();
            if (canvasSize.x <= 0f)
            {
                return MutationInspectorPanel.PreferredWidth;
            }

            return Mathf.Clamp(canvasSize.x * 0.23f, 320f, MutationInspectorPanel.PreferredWidth);
        }

        private void PositionMutationInspector() =>
            PositionMutationInspector(cachedMutationPanelTopInset >= 0f ? cachedMutationPanelTopInset : GetMutationPanelTopInset());

        private void PositionMutationInspector(float topInset)
        {
            if (mutationInspector == null || mutationTreeRect == null || mutationScrollViewContentRect == null)
            {
                return;
            }

            float inspectorWidth = GetMutationInspectorWidth();
            Bounds treeBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(
                mutationTreeRect,
                mutationScrollViewContentRect);

            float panelWidth = mutationTreeRect.rect.width;
            float rightDockLeft = treeBounds.max.x + MutationInspectorPanel.OuterGap;
            float leftDockLeft = treeBounds.min.x - MutationInspectorPanel.OuterGap - inspectorWidth;
            bool canDockLeft = leftDockLeft >= MutationInspectorPanel.OuterGap;

            bool dockLeft = inspectorHasFixedLeftDock || mutationInspectorDockSide == MutationInspectorDockSide.Left;
            float requestedLeft = dockLeft && canDockLeft
                ? leftDockLeft
                : rightDockLeft;
            float clampedLeft = Mathf.Clamp(
                requestedLeft,
                MutationInspectorPanel.OuterGap,
                Mathf.Max(MutationInspectorPanel.OuterGap, panelWidth - inspectorWidth - MutationInspectorPanel.OuterGap));

            mutationInspector.SetLayout(topInset, inspectorWidth, clampedLeft);
        }

        private void UpdateMutationInspectorDockSide(MutationNodeUI inspectedNode)
        {
            if (isInspectorPinned || isPointerOverMutationInspector || mutationScrollViewContentRect == null)
            {
                return;
            }

            Bounds nodeBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(
                mutationScrollViewContentRect,
                inspectedNode.DependencyAnchorRect);
            MutationInspectorDockSide requestedSide = nodeBounds.center.x < mutationScrollViewContentRect.rect.center.x
                ? MutationInspectorDockSide.Left
                : MutationInspectorDockSide.Right;

            if (requestedSide == mutationInspectorDockSide)
            {
                return;
            }

            mutationInspectorDockSide = requestedSide;
            PositionMutationInspector();
        }

        private void EnsureMutationInspector()
        {
            if (mutationInspector != null || mutationTreeRect == null)
            {
                return;
            }

            Transform existing = mutationTreeRect.Find("UI_MutationInspector");
            if (existing != null && existing.TryGetComponent(out MutationInspectorPanel existingInspector))
            {
                mutationInspector = existingInspector;
            }
            else
            {
                mutationInspector = MutationInspectorPanel.Create(mutationTreeRect, mutationPointsCounterText?.font);
            }

            mutationInspector.transform.SetAsLastSibling();
            mutationInspector.BindWorkspaceControls(
                HandleMutationSearchChanged,
                ToggleMutationInspectorPin,
                HandleMutationInspectorPointerEnter,
                HandleMutationInspectorPointerExit);
        }

        private void EnsureMutationDependencyGraph()
        {
            if (mutationDependencyGraph != null || mutationViewportRect == null)
            {
                return;
            }

            Transform existing = mutationViewportRect.Find("UI_MutationDependencyGraph");
            if (existing == null && mutationScrollViewContentRect != null)
            {
                existing = mutationScrollViewContentRect.Find("UI_MutationDependencyGraph");
            }

            if (existing != null)
            {
                mutationDependencyGraph = existing.GetComponent<MutationDependencyGraphGraphic>();
                if (mutationDependencyGraph != null)
                {
                    ConfigureDependencyGraphRect(existing.GetComponent<RectTransform>());
                    mutationDependencyGraph.BindScrollRect(mutationScrollViewRect != null
                        ? mutationScrollViewRect.GetComponent<ScrollRect>()
                        : null);
                    existing.SetAsLastSibling();
                    return;
                }
            }

            var graphObject = new GameObject(
                "UI_MutationDependencyGraph",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(MutationDependencyGraphGraphic));
            graphObject.layer = mutationViewportRect.gameObject.layer;
            RectTransform graphRect = graphObject.GetComponent<RectTransform>();
            ConfigureDependencyGraphRect(graphRect);
            graphRect.SetAsLastSibling();

            mutationDependencyGraph = graphObject.GetComponent<MutationDependencyGraphGraphic>();
            mutationDependencyGraph.color = Color.white;
            mutationDependencyGraph.raycastTarget = false;
            mutationDependencyGraph.BindScrollRect(mutationScrollViewRect != null
                ? mutationScrollViewRect.GetComponent<ScrollRect>()
                : null);
        }

        private void ConfigureDependencyGraphRect(RectTransform graphRect)
        {
            graphRect.SetParent(mutationViewportRect, false);
            graphRect.anchorMin = Vector2.zero;
            graphRect.anchorMax = Vector2.one;
            graphRect.pivot = new Vector2(0.5f, 0.5f);
            graphRect.anchoredPosition = Vector2.zero;
            graphRect.sizeDelta = Vector2.zero;
        }

        private void ScheduleDependencyGraphRefresh()
        {
            if (!isActiveAndEnabled)
            {
                pendingDependencyGraphRefresh = true;
                return;
            }

            pendingDependencyGraphRefresh = false;
            StartCoroutine(RefreshMutationDependencyGraphNextFrame());
        }

        private IEnumerator RefreshMutationDependencyGraphNextFrame()
        {
            yield return null;
            ForceMutationPanelLayoutRebuild();
            mutationDependencyGraph?.RefreshGeometry();
        }

        private void RefreshResponsiveMutationPanelLayout()
        {
            CacheMutationPanelLayoutReferences();
            // Computed once and reused below so the scroll view and the inspector
            // panel can't drift onto two different top insets — see the comment
            // on ApplyResponsiveMutationPanelLayout(float).
            float topInset = GetMutationPanelTopInset();
            cachedMutationPanelTopInset = topInset;
            ApplyResponsiveMutationPanelLayout(topInset);
            if (mutationTreeBuilder != null)
            {
                mutationTreeBuilder.RefreshHeaderLabelSizes();
            }
            ForceMutationPanelLayoutRebuild();
            PositionMutationInspector(topInset);

            if (IsBankPointsCoachmarkVisible() && bankPointsCoachmark?.Draggable?.HasBeenMoved != true)
            {
                Button? activeAnchorButton = activeMutationPointsCoachmarkTooltipId == NewPlayerTooltipId.SpendMutationPointsIntro
                    ? spendPointsButton
                    : bankPointsButton;
                if (activeAnchorButton != null)
                {
                    PositionBankPointsCoachmark(activeAnchorButton);
                }
            }

            CaptureResponsiveMutationPanelLayoutState();
        }

        private void RefreshResponsiveMutationPanelLayoutIfNeeded()
        {
            if (mutationTreeRect == null)
            {
                return;
            }

            CacheMutationPanelLayoutReferences();

            Vector2 parentSize = GetEffectiveCanvasSize();
            if (parentSize == lastKnownParentSize
                && Screen.width == lastKnownScreenWidth
                && Screen.height == lastKnownScreenHeight)
            {
                return;
            }

            RefreshResponsiveMutationPanelLayout();
        }

        private IEnumerator RefreshResponsiveMutationPanelLayoutNextFrame()
        {
            yield return null;
            RefreshResponsiveMutationPanelLayout();
            yield return null;
            RefreshResponsiveMutationPanelLayout();
        }

        private void CaptureResponsiveMutationPanelLayoutState()
        {
            lastKnownParentSize = GetEffectiveCanvasSize();
            lastKnownScreenWidth = Screen.width;
            lastKnownScreenHeight = Screen.height;
        }

        private Vector2 GetEffectiveCanvasSize()
        {
            if (rootCanvas != null && rootCanvas.scaleFactor > 0f)
            {
                return new Vector2(Screen.width / rootCanvas.scaleFactor, Screen.height / rootCanvas.scaleFactor);
            }

            if (parentRectTransform != null)
            {
                return parentRectTransform.rect.size;
            }

            return Vector2.zero;
        }

        private void ForceMutationPanelLayoutRebuild()
        {
            if (mutationTreeRect == null)
            {
                return;
            }

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(mutationTreeRect);

            if (mutationScrollViewRect != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(mutationScrollViewRect);
            }

            if (mutationViewportRect != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(mutationViewportRect);
            }

            if (mutationScrollViewContentRect != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(mutationScrollViewContentRect);

                float preferredWidth = LayoutUtility.GetPreferredWidth(mutationScrollViewContentRect);
                float preferredHeight = LayoutUtility.GetPreferredHeight(mutationScrollViewContentRect);

                if (preferredWidth > 0f || preferredHeight > 0f)
                {
                    mutationScrollViewContentRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, preferredWidth);
                    mutationScrollViewContentRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, preferredHeight);
                    LayoutRebuilder.ForceRebuildLayoutImmediate(mutationScrollViewContentRect);
                }
            }
        }

        public void SetSpendPointsButtonInteractable(bool interactable)
        {
            if (spendPointsButton != null)
                spendPointsButton.interactable = interactable && !ShouldSuppressSpendPointsButton();
        }

        private bool ShouldSuppressSpendPointsButton()
        {
            var manager = GameManager.Instance;
            if (manager == null)
            {
                return false;
            }

            bool endgameVisible = manager.GameUI?.EndGamePanel != null
                && manager.GameUI.EndGamePanel.gameObject.activeInHierarchy;

            return endgameVisible || manager.IsDraftOverlayVisible;
        }

        // Highlights the prerequisite path for a hovered mutation. Unmet requirements
        // remain distinguishable through their normal locked state and tooltip copy.
        public void HighlightPrerequisites(Mutation mutation, Player player)
        {
            if (mutation == null || player == null) return;

            foreach (int prerequisiteId in GetPrerequisitePathIds(mutation))
            {
                var node = mutationButtons.FirstOrDefault(n => n.MutationId == prerequisiteId);
                if (node != null)
                {
                    node.SetPrerequisiteHighlight(true);
                    node.SetPurchasablePrerequisitePulse(IsUnmetPurchasablePrerequisite(mutation, prerequisiteId, player));
                }
            }
        }

        /// <summary>
        /// Plays a one-shot attention pulse on every unmet prerequisite node on the
        /// path to <paramref name="mutation"/>. Called when the player clicks a locked
        /// mutation so the specific blockers are obvious.
        /// </summary>
        public void PulseUnmetPrerequisitesFor(Mutation mutation, Player player)
        {
            if (mutation == null || player == null) return;

            foreach (int prerequisiteId in GetPrerequisitePathIds(mutation))
            {
                if (!IsUnmetPrerequisiteOnPath(mutation, prerequisiteId, player, new HashSet<int>()))
                    continue;

                var node = mutationButtons.FirstOrDefault(n => n.MutationId == prerequisiteId);
                node?.PlayUnmetPrerequisiteAttentionPulse();
            }
        }

        private bool IsUnmetPurchasablePrerequisite(Mutation inspectedMutation, int prerequisiteId, Player player)
        {
            if (!mutationsById.TryGetValue(prerequisiteId, out Mutation prerequisiteMutation)
                || GameManager.Instance?.Board == null)
            {
                return false;
            }

            if (!IsUnmetPrerequisiteOnPath(inspectedMutation, prerequisiteId, player, new HashSet<int>()))
            {
                return false;
            }

            return player.CanUpgrade(
                prerequisiteMutation,
                GameManager.Instance.Board.CurrentRound,
                GameManager.Instance.Board,
                mutationAvailabilityBoardSummaries);
        }

        private bool IsUnmetPrerequisiteOnPath(
            Mutation mutation,
            int prerequisiteId,
            Player player,
            HashSet<int> visitedMutationIds)
        {
            if (!visitedMutationIds.Add(mutation.Id))
            {
                return false;
            }

            foreach (MutationPrerequisite prerequisite in mutation.Prerequisites.Concat(mutation.AnyPrerequisiteGroups.SelectMany(group => group.Alternatives)))
            {
                if (prerequisite.MutationId == prerequisiteId
                    && player.GetMutationLevel(prerequisiteId) < prerequisite.RequiredLevel)
                {
                    return true;
                }

                if (mutationsById.TryGetValue(prerequisite.MutationId, out Mutation prerequisiteMutation)
                    && IsUnmetPrerequisiteOnPath(prerequisiteMutation, prerequisiteId, player, visitedMutationIds))
                {
                    return true;
                }
            }

            return false;
        }

        // Highlights direct dependent nodes for a hovered, currently unlocked mutation.
        public void HighlightDirectDependents(Mutation mutation)
        {
            if (mutation == null) return;

            if (!directDependentsByMutationId.TryGetValue(mutation.Id, out var dependentIds))
                return;

            foreach (var dependentId in dependentIds)
            {
                var node = mutationButtons.FirstOrDefault(n => n.MutationId == dependentId);
                if (node != null)
                    node.SetDependentHighlight(true);
            }
        }

        // Clears all node highlights
        public void ClearAllHighlights()
        {
            foreach (var node in mutationButtons)
            {
                node.ClearHighlights();
                node.SetRelationshipContextState(false, false);
            }

            mutationDependencyGraph?.ClearInspection();
        }

        private void ApplyRelationshipContext(HashSet<int> prerequisitePathIds, HashSet<int> directDependentIds)
        {
            foreach (MutationNodeUI node in mutationButtons)
            {
                bool isRelated = prerequisitePathIds.Contains(node.MutationId)
                    || directDependentIds.Contains(node.MutationId);
                node.SetRelationshipContextState(true, isRelated);
            }
        }

        private HashSet<int> GetPrerequisitePathIds(Mutation mutation)
        {
            var result = new HashSet<int>();
            CollectPrerequisitePathIds(mutation, result);
            return result;
        }

        private void CollectPrerequisitePathIds(Mutation mutation, HashSet<int> result)
        {
            foreach (MutationPrerequisite prerequisite in mutation.Prerequisites.Concat(mutation.AnyPrerequisiteGroups.SelectMany(group => group.Alternatives)))
            {
                if (!result.Add(prerequisite.MutationId))
                {
                    continue;
                }

                if (mutationsById.TryGetValue(prerequisite.MutationId, out Mutation prerequisiteMutation))
                {
                    CollectPrerequisitePathIds(prerequisiteMutation, result);
                }
            }
        }

        private HashSet<int> GetDirectDependentIds(int mutationId)
        {
            return directDependentsByMutationId.TryGetValue(mutationId, out List<int> dependentIds)
                ? new HashSet<int>(dependentIds)
                : new HashSet<int>();
        }

        private HashSet<int> GetPrerequisiteSatisfiedMutationIds(Player player)
        {
            return mutationsById.Values
                .Where(mutation => MutationPrerequisiteEvaluator.HasRequirements(mutation)
                    && MutationPrerequisiteEvaluator.AreAllMet(mutation, player))
                .Select(mutation => mutation.Id)
                .ToHashSet();
        }

        private void GrowNewlyUnlockedPaths(HashSet<int> satisfiedBeforePurchase, Player player)
        {
            HashSet<int> newlySatisfied = GetPrerequisiteSatisfiedMutationIds(player);
            newlySatisfied.ExceptWith(satisfiedBeforePurchase);
            if (isTreeOpen)
            {
                mutationDependencyGraph?.GrowNewlyUnlockedPaths(newlySatisfied);
            }
            else
            {
                pendingPathGrowthMutationIds.UnionWith(newlySatisfied);
            }
        }

        private void BuildDirectDependentLookup(List<Mutation> mutations)
        {
            directDependentsByMutationId = new Dictionary<int, List<int>>();
            if (mutations == null) return;

            foreach (var mutation in mutations)
            {
                foreach (var prereq in mutation.Prerequisites.Concat(mutation.AnyPrerequisiteGroups.SelectMany(group => group.Alternatives)))
                {
                    if (!directDependentsByMutationId.TryGetValue(prereq.MutationId, out var dependents))
                    {
                        dependents = new List<int>();
                        directDependentsByMutationId[prereq.MutationId] = dependents;
                    }

                    if (!dependents.Contains(mutation.Id))
                        dependents.Add(mutation.Id);
                }
            }
        }

        public void UpdateAllMutationNodeInteractables()
        {
            foreach (var node in mutationButtons)
            {
                node.UpdateInteractable();
            }
        }

        public void ReinitializeForPlayer(Player player, bool keepPanelClosed = true)
        {
            if (player == null)
            {
                Debug.LogError("❌ ReinitializeForPlayer received null player");
                return;
            }
            CaptureOriginalControlScales();
            humanPlayer = player;
            SetSpendPointsButtonVisible(true);
            // Ensure spend button exists
            if (spendPointsButton == null)
                Debug.LogError("[UI_MutationManager] spendPointsButton missing");

            RefreshSpendPointsButtonUI();

            // Update icon
            if (gridVisualizer != null)
            {
                Tile tile = gridVisualizer.GetMoldIconTileForPlayer(player.PlayerId);
                if (tile != null && tile.sprite != null)
                {
                    playerMoldIcon.sprite = tile.sprite;
                    playerMoldIcon.enabled = true;
                }
                else
                {
                    playerMoldIcon.enabled = false;
                }
            }
            else
            {
                Debug.LogWarning("[UI_MutationManager] GridVisualizer null during ReinitializeForPlayer");
            }

            ConfigurePlayerHoverTargets(player.PlayerId, playerMoldIcon.enabled);

            PopulateAllMutations();
            // Force enable controls regardless of previous turn state
            SetSpendPointsButtonInteractable(true);
            if (bankPointsButton != null)
            {
                bankPointsButton.gameObject.SetActive(true);
                bankPointsButton.interactable = true;
            }
            if (buttonOutline != null) buttonOutline.enabled = player.MutationPoints > 0;
            SetSpendPointsButtonText(player.MutationPoints > 0 ? BuildSpendPointsLabel(player.MutationPoints) : "No Points Available");
            if (mutationPointsCounterText != null)
                mutationPointsCounterText.text = $"Mutation Points: {player.MutationPoints}";

            RestoreActionRowLayout();

            if (!keepPanelClosed && !isTreeOpen && gameObject.activeInHierarchy && enabled)
            {
                StartCoroutine(SlideOutTree()); // maintain original closed presentation
            }
        }

        // ═══════════════════════════════════════════════════════════════
        //  Projected cost display on hover
        // ═══════════════════════════════════════════════════════════════

        private string? basePointsText;

        /// <summary>
        /// Shows the projected cost next to the mutation points counter when hovering a node.
        /// When the player cannot afford the upgrade the cost segment turns danger-red and
        /// spells out the shortfall, so the blocker reads at a glance.
        /// </summary>
        public void ShowProjectedCost(int cost, bool canAfford = true)
        {
            if (mutationPointsCounterText == null || humanPlayer == null) return;
            int current = humanPlayer.MutationPoints;
            basePointsText ??= mutationPointsCounterText.text;

            if (canAfford)
            {
                int projected = Mathf.Max(0, current - cost);
                mutationPointsCounterText.text = $"Mutation Points: {current}  <color=#{UIStyleTokens.ToHtmlRgb(UIStyleTokens.Text.Secondary)}>Cost: {cost} · After purchase: {projected}</color>";
                return;
            }

            int shortfall = Mathf.Max(1, cost - current);
            string pointWord = shortfall == 1 ? "point" : "points";
            mutationPointsCounterText.text = $"Mutation Points: {current}  <color=#{UIStyleTokens.ToHtmlRgb(UIStyleTokens.State.Danger)}>Cost: {cost} · Need {shortfall} more {pointWord}</color>";
        }

        /// <summary>Restores normal points counter text.</summary>
        public void ClearProjectedCost()
        {
            if (mutationPointsCounterText == null || humanPlayer == null) return;
            mutationPointsCounterText.text = FormatMutationPointsCounter(humanPlayer.MutationPoints);
            basePointsText = null;
        }

        // ═══════════════════════════════════════════════════════════════
        //  Affordable node shimmer on panel open
        // ═══════════════════════════════════════════════════════════════

        private IEnumerator PlayAffordableShimmer()
        {
            foreach (var node in mutationButtons)
            {
                if (node.IsAffordableAndAvailable())
                {
                    StartCoroutine(node.PlayShimmer());
                    yield return new WaitForSeconds(shimmerStaggerDelay);
                }
            }
        }

        // ═══════════════════════════════════════════════════════════════
        //  Bank Points button tooltip
        // ═══════════════════════════════════════════════════════════════

        private void WireBankPointsTooltip()
        {
            if (bankPointsButton == null) return;

            // ── Make the button clearly visible against the dark panel ──
            StyleBankPointsButton();

            var trigger = bankPointsButton.GetComponent<TooltipTrigger>();
            if (trigger == null)
                trigger = bankPointsButton.gameObject.AddComponent<TooltipTrigger>();

            trigger.SetStaticText(BankPointsTooltipText);
        }

        private void EnsureHeaderControlsRow()
        {
            if (mutationTreeRect == null)
            {
                CacheMutationPanelLayoutReferences();
            }

            if (mutationTreeRect == null || mutationPointsCounterText == null || bankPointsButton == null)
            {
                return;
            }

            if (headerControlsRowRect == null)
            {
                var rowObject = new GameObject("UI_MutationHeaderControlsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                headerControlsRowRect = rowObject.GetComponent<RectTransform>();
                headerControlsRowRect.SetParent(mutationTreeRect, false);
            }

            ConfigureHeaderControlsRowRect();
            ConfigureHeaderControlsRowLayout();

            headerLeftSlotRect ??= CreateHeaderSlot("UI_MutationHeaderLeftSlot", flexibleWidth: 1f, preferredWidth: 0f);
            headerCenterSlotRect ??= CreateHeaderSlot("UI_MutationHeaderCenterSlot", flexibleWidth: 0f, preferredWidth: BankButtonMinWidth);
            headerReturnSlotRect ??= CreateHeaderSlot("UI_MutationHeaderReturnSlot", flexibleWidth: 0f, preferredWidth: ReturnButtonMinWidth);

            ConfigureHeaderSlotLayout(headerLeftSlotRect, flexibleWidth: 1f, preferredWidth: 0f);
            ConfigureHeaderSlotLayout(headerCenterSlotRect, flexibleWidth: 0f, preferredWidth: BankButtonMinWidth);
            ConfigureHeaderSlotLayout(headerReturnSlotRect, flexibleWidth: 0f, preferredWidth: ReturnButtonMinWidth);

            MoveLabelToHeaderLeftSlot();
            MoveButtonToHeaderCenterSlot(bankPointsButton);
            MoveButtonToHeaderSlot(dockButton, headerReturnSlotRect);
            ConfigureReturnToBoardButton();
            RefreshHeaderActionButtonWidths();
        }

        private void ConfigureHeaderControlsRowRect()
        {
            if (headerControlsRowRect == null || mutationTreeRect == null)
            {
                return;
            }

            headerControlsRowRect.SetParent(mutationTreeRect, false);
            headerControlsRowRect.SetAsLastSibling();
            headerControlsRowRect.anchorMin = new Vector2(0f, 1f);
            headerControlsRowRect.anchorMax = new Vector2(1f, 1f);
            headerControlsRowRect.pivot = new Vector2(0.5f, 0.5f);
            headerControlsRowRect.anchoredPosition = new Vector2(0f, -20f);
            headerControlsRowRect.sizeDelta = new Vector2(-(HeaderControlsHorizontalInset * 2f), HeaderControlsHeight);
            headerControlsRowRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, HeaderControlsHeight);
        }

        private void ConfigureHeaderControlsRowLayout()
        {
            if (headerControlsRowRect == null)
            {
                return;
            }

            var rowLayout = headerControlsRowRect.GetComponent<HorizontalLayoutGroup>();
            if (rowLayout == null)
            {
                rowLayout = headerControlsRowRect.gameObject.AddComponent<HorizontalLayoutGroup>();
            }

            rowLayout.padding = new RectOffset(0, 0, 0, 0);
            rowLayout.spacing = HeaderControlsSpacing;
            rowLayout.childAlignment = TextAnchor.MiddleCenter;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childForceExpandHeight = false;
        }

        private RectTransform CreateHeaderSlot(string name, float flexibleWidth, float preferredWidth)
        {
            var slotObject = new GameObject(name, typeof(RectTransform), typeof(LayoutElement));
            var slotRect = slotObject.GetComponent<RectTransform>();
            slotRect.SetParent(headerControlsRowRect, false);
            ConfigureHeaderSlotLayout(slotRect, flexibleWidth, preferredWidth);

            return slotRect;
        }

        private void ConfigureHeaderSlotLayout(RectTransform slotRect, float flexibleWidth, float preferredWidth)
        {
            if (slotRect == null)
            {
                return;
            }

            slotRect.anchorMin = Vector2.zero;
            slotRect.anchorMax = Vector2.one;
            slotRect.pivot = new Vector2(0.5f, 0.5f);
            slotRect.sizeDelta = Vector2.zero;
            slotRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, HeaderControlsHeight);

            var layoutElement = slotRect.GetComponent<LayoutElement>();
            if (layoutElement == null)
            {
                layoutElement = slotRect.gameObject.AddComponent<LayoutElement>();
            }

            layoutElement.flexibleWidth = flexibleWidth;
            layoutElement.preferredWidth = preferredWidth;
            layoutElement.minHeight = HeaderControlsHeight;
            layoutElement.preferredHeight = HeaderControlsHeight;
            layoutElement.flexibleHeight = 0f;
        }

        private void MoveLabelToHeaderLeftSlot()
        {
            var label = mutationPointsCounterText;
            var labelRect = label != null ? label.rectTransform : null;
            if (labelRect == null || headerLeftSlotRect == null || label == null)
            {
                return;
            }

            labelRect.SetParent(headerLeftSlotRect, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.pivot = new Vector2(0f, 0.5f);
            labelRect.anchoredPosition = Vector2.zero;
            labelRect.sizeDelta = Vector2.zero;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.enableAutoSizing = false;
            FungusToast.Unity.UI.TMPOverflowUtility.SetSafeEllipsis(label);
            label.raycastTarget = false;
        }

        private void MoveButtonToHeaderCenterSlot(Button button)
        {
            if (button == null || headerCenterSlotRect == null)
            {
                return;
            }

            var rect = button.GetComponent<RectTransform>();
            rect.SetParent(headerCenterSlotRect, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
        }

        private static void MoveButtonToHeaderSlot(Button button, RectTransform slotRect)
        {
            if (button == null || slotRect == null)
            {
                return;
            }

            var rect = button.GetComponent<RectTransform>();
            rect.SetParent(slotRect, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
        }

        private void ConfigureReturnToBoardButton()
        {
            if (dockButton == null)
            {
                return;
            }

            if (dockButtonText != null)
            {
                dockButtonText.text = ReturnButtonLabel;
                dockButtonText.color = UIStyleTokens.Text.Primary;
                dockButtonText.fontStyle = FontStyles.Bold;
                dockButtonText.enableAutoSizing = true;
                dockButtonText.fontSizeMin = 14f;
                dockButtonText.fontSizeMax = 18f;
                dockButtonText.textWrappingMode = TextWrappingModes.NoWrap;
                dockButtonText.raycastTarget = false;
            }

            UIStyleTokens.Button.ApplyPanelSecondaryStyle(dockButton);
            UIStyleTokens.Button.SetButtonLabelColor(dockButton, UIStyleTokens.Text.Primary);

            var layout = dockButton.GetComponent<LayoutElement>();
            if (layout == null)
            {
                layout = dockButton.gameObject.AddComponent<LayoutElement>();
            }

            layout.minWidth = ReturnButtonMinWidth;
            layout.preferredWidth = ReturnButtonMinWidth;
            layout.minHeight = HeaderControlsHeight;
            layout.preferredHeight = HeaderControlsHeight;

            if (dockButton.TryGetComponent<RectTransform>(out var rect))
            {
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, ReturnButtonMinWidth);
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, HeaderControlsHeight);
            }

            var trigger = dockButton.GetComponent<TooltipTrigger>();
            if (trigger == null)
            {
                trigger = dockButton.gameObject.AddComponent<TooltipTrigger>();
            }
            trigger.SetStaticText(ReturnButtonTooltipText);
        }

        private void WireSpendPointsTooltip()
        {
            if (spendPointsButton == null)
            {
                return;
            }

            spendPointsTooltipTrigger = spendPointsButton.GetComponent<TooltipTrigger>();
            if (spendPointsTooltipTrigger == null)
            {
                spendPointsTooltipTrigger = spendPointsButton.gameObject.AddComponent<TooltipTrigger>();
            }

            spendPointsTooltipTrigger.SetStaticText(SpendPointsTooltipText);
            spendPointsTooltipTrigger.SetAutoPlacementOffsetX(60f);
        }

        private void ConfigurePlayerHoverTargets(int playerId, bool hasVisibleIcon)
        {
            var iconHoverHandler = PlayerMoldIconHoverHandler.Attach(playerMoldIcon != null ? playerMoldIcon.gameObject : null, playerId, gridVisualizer);
            if (iconHoverHandler != null)
            {
                iconHoverHandler.enabled = hasVisibleIcon && gridVisualizer != null;
            }

            if (playerMoldIcon != null)
            {
                playerMoldIcon.raycastTarget = hasVisibleIcon && gridVisualizer != null;
            }
        }

        /// <summary>
        /// Called whenever the Spend Points button is revealed, and again by GameManager once the
        /// round-1 welcome coachmark closes, since this one defers to it.
        /// </summary>
        public void TryShowSpendMutationPointsCoachmark()
        {
            if (isTreeOpen || spendPointsButton == null || !spendPointsButton.gameObject.activeInHierarchy)
            {
                return;
            }

            GameManager? gameManager = GameManager.Instance;
            bool forceFirstGame = gameManager != null && gameManager.ShouldForceFirstGameExperience;
            bool isFastForwarding = gameManager != null && gameManager.IsFastForwarding;
            int currentRound = gameManager?.Board?.CurrentRound ?? 0;
            if (!NewPlayerTooltipRules.ShouldShowSpendMutationPointsIntro(
                forceFirstGame,
                currentRound,
                humanPlayer != null ? 1 : 0,
                isFastForwarding,
                gameManager != null && gameManager.IsTestingModeEnabled)
                || hasDismissedSpendMutationPointsIntroThisGame
                || (gameManager != null && gameManager.IsWelcomeCoachmarkActive))
            {
                return;
            }

            bankPointsCoachmark ??= BuildBankPointsCoachmark();
            if (bankPointsCoachmark == null)
            {
                return;
            }

            activeMutationPointsCoachmarkTooltipId = NewPlayerTooltipId.SpendMutationPointsIntro;
            NewPlayerTooltipDefinition definition = NewPlayerTooltipCatalog.Get(activeMutationPointsCoachmarkTooltipId);
            ShowMutationPointsCoachmark(definition, spendPointsButton);
        }

        private void AcknowledgeSpendMutationPointsIntro()
        {
            if (activeMutationPointsCoachmarkTooltipId != NewPlayerTooltipId.SpendMutationPointsIntro)
            {
                return;
            }

            hasDismissedSpendMutationPointsIntroThisGame = true;
            bool forceFirstGame = GameManager.Instance != null && GameManager.Instance.ShouldForceFirstGameExperience;
            if (!forceFirstGame)
            {
                NewPlayerTooltipCatalog.MarkSeen(NewPlayerTooltipId.SpendMutationPointsIntro);
            }

            HideBankPointsCoachmarkImmediate(false);
        }

        private void TryShowMutationWorkspaceIntro()
        {
            GameManager? gameManager = GameManager.Instance;
            bool forceFirstGame = gameManager != null && gameManager.ShouldForceFirstGameExperience;
            bool isFastForwarding = gameManager != null && gameManager.IsFastForwarding;
            if (!NewPlayerTooltipRules.ShouldShowMutationWorkspaceIntro(
                    forceFirstGame,
                    hasDismissedMutationWorkspaceIntroThisGame,
                    isFastForwarding))
            {
                return;
            }

            UI_MutationTreeToastPresenter? toastPresenter = gameManager?.GameUI?.MutationTreeToastPresenter;
            if (toastPresenter == null)
            {
                return;
            }

            NewPlayerTooltipDefinition definition = NewPlayerTooltipCatalog.Get(NewPlayerTooltipId.MutationWorkspaceIntro);
            toastPresenter.ShowModalIfTreeOpen(
                definition.Title,
                definition.Body,
                OnMutationWorkspaceIntroDismissed,
                positionNearInspector: true);
        }

        private void OnMutationWorkspaceIntroDismissed()
        {
            hasDismissedMutationWorkspaceIntroThisGame = true;

            bool forceFirstGame = GameManager.Instance != null && GameManager.Instance.ShouldForceFirstGameExperience;
            if (!forceFirstGame)
            {
                NewPlayerTooltipCatalog.MarkSeen(NewPlayerTooltipId.MutationWorkspaceIntro);
            }
        }

        private void TryShowBankPointsCoachmark()
        {
            if (!isTreeOpen || mutationTreePanel == null || !mutationTreePanel.activeInHierarchy || bankPointsButton == null)
            {
                return;
            }

            GameManager gameManager = GameManager.Instance;
            bool forceFirstGame = gameManager != null && gameManager.ShouldForceFirstGameExperience;
            bool isFastForwarding = gameManager != null && gameManager.IsFastForwarding;
            int currentRound = gameManager?.Board?.CurrentRound ?? 0;
            if (!NewPlayerTooltipRules.ShouldShowBankMutationPointsIntro(
                    forceFirstGame,
                    currentRound,
                    hasDismissedBankPointsCoachmarkThisGame,
                    isFastForwarding))
            {
                return;
            }

            bankPointsCoachmark ??= BuildBankPointsCoachmark();
            if (bankPointsCoachmark == null)
            {
                return;
            }

            activeMutationPointsCoachmarkTooltipId = NewPlayerTooltipId.BankMutationPointsIntro;
            NewPlayerTooltipDefinition definition = NewPlayerTooltipCatalog.Get(activeMutationPointsCoachmarkTooltipId);
            ShowMutationPointsCoachmark(definition, bankPointsButton);
        }

        private void ShowMutationPointsCoachmark(NewPlayerTooltipDefinition definition, Button anchorButton)
        {
            if (definition == null || anchorButton == null || bankPointsCoachmark == null)
            {
                return;
            }

            bankPointsCoachmark.Show(definition);
            PositionBankPointsCoachmark(anchorButton);
        }

        /// <summary>
        /// One card serves both the spend-points and bank-points intros; it hangs off the
        /// right edge of whichever button it is describing. It is an overlay card: the
        /// bank-points intro is shown over the open tree it teaches.
        /// </summary>
        private CoachmarkLayoutUtility.CoachmarkCard? BuildBankPointsCoachmark()
        {
            Transform? parent = rootCanvas != null
                ? rootCanvas.transform
                : mutationTreeRect?.GetComponentInParent<Canvas>()?.rootCanvas?.transform;
            if (parent == null)
            {
                return null;
            }

            return CoachmarkLayoutUtility.BuildCard(
                "UI_BankPointsCoachmark",
                parent,
                new Vector2(BankPointsCoachmarkWidth, BankPointsCoachmarkHeight),
                OnMutationPointsCoachmarkDismissed,
                layer: CoachmarkLayer.Overlay);
        }

        private void PositionBankPointsCoachmark(Button anchorButton)
        {
            RectTransform? anchorRect = anchorButton != null ? anchorButton.transform as RectTransform : null;
            RectTransform? coachmarkRoot = bankPointsCoachmark?.Root;
            RectTransform? parentRect = coachmarkRoot != null ? coachmarkRoot.parent as RectTransform : null;
            Canvas? canvas = rootCanvas != null ? rootCanvas.rootCanvas : anchorButton?.GetComponentInParent<Canvas>()?.rootCanvas;
            if (anchorRect == null || parentRect == null || canvas == null || coachmarkRoot == null)
            {
                return;
            }

            Canvas.ForceUpdateCanvases();

            Vector3[] corners = new Vector3[4];
            anchorRect.GetWorldCorners(corners);
            bool hangBelow = activeMutationPointsCoachmarkTooltipId == NewPlayerTooltipId.BankMutationPointsIntro;
            Vector3 anchorWorld = hangBelow
                ? corners[0]
                : (corners[2] + corners[3]) * 0.5f;
            Vector2 offset = hangBelow
                ? new Vector2(0f, -BankPointsCoachmarkBelowButtonGap)
                : new Vector2(BankPointsCoachmarkHorizontalOffset, BankPointsCoachmarkVerticalOffset);

            CoachmarkLayoutUtility.TryPlaceAtWorldPoint(
                coachmarkRoot,
                parentRect,
                canvas,
                anchorWorld,
                offset,
                CoachmarkLayoutUtility.DefaultScreenPadding);
        }

        private void OnMutationPointsCoachmarkDismissed()
        {
            if (activeMutationPointsCoachmarkTooltipId == NewPlayerTooltipId.SpendMutationPointsIntro)
            {
                hasDismissedSpendMutationPointsIntroThisGame = true;
            }
            else
            {
                hasDismissedBankPointsCoachmarkThisGame = true;
            }

            bool forceFirstGame = GameManager.Instance != null && GameManager.Instance.ShouldForceFirstGameExperience;
            if (!forceFirstGame)
            {
                NewPlayerTooltipCatalog.MarkSeen(activeMutationPointsCoachmarkTooltipId);
            }

            HideBankPointsCoachmarkImmediate(false);
        }

        private void HideBankPointsCoachmarkImmediate(bool resetSessionDismissal)
        {
            if (resetSessionDismissal)
            {
                hasDismissedBankPointsCoachmarkThisGame = false;
            }

            bankPointsCoachmark?.HideImmediate();
        }

        private bool IsBankPointsCoachmarkVisible()
        {
            return bankPointsCoachmark != null && bankPointsCoachmark.IsVisible;
        }

        /// <summary>
        /// Styles the Bank Points button with explicit colors and a storage icon
        /// so it stands out against the dark panel header.
        /// </summary>
        private void StyleBankPointsButton()
        {
            UIStyleTokens.Button.ApplySecondaryMenuAction(
                bankPointsButton,
                BankButtonMinWidth,
                preferredHeight: BankButtonMinHeight,
                minHeight: BankButtonMinHeight);
            UIStyleTokens.Button.SetButtonLabelColor(bankPointsButton, UIStyleTokens.Text.Primary);

            var colors = bankPointsButton.colors;
            colors.normalColor = UIStyleTokens.Surface.PanelElevated;
            colors.highlightedColor = Color.Lerp(UIStyleTokens.Surface.PanelElevated, UIStyleTokens.Accent.Spore, 0.55f);
            colors.pressedColor = UIStyleTokens.Surface.PanelPrimary;
            colors.selectedColor = colors.highlightedColor;
            colors.fadeDuration = 0.08f;
            bankPointsButton.transition = Selectable.Transition.ColorTint;
            bankPointsButton.colors = colors;

            var outline = bankPointsButton.GetComponent<Outline>();
            if (outline == null)
            {
                outline = bankPointsButton.gameObject.AddComponent<Outline>();
            }

            outline.effectColor = new Color(UIStyleTokens.State.Focus.r, UIStyleTokens.State.Focus.g, UIStyleTokens.State.Focus.b, 0.95f);
            outline.effectDistance = new Vector2(2f, -2f);

            var layout = bankPointsButton.GetComponent<LayoutElement>();
            if (layout == null)
                layout = bankPointsButton.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = Mathf.Max(layout.minHeight, BankButtonMinHeight);
            layout.minWidth = Mathf.Max(layout.minWidth, BankButtonMinWidth);
            layout.preferredHeight = Mathf.Max(layout.preferredHeight, BankButtonMinHeight);
            layout.preferredWidth = Mathf.Max(layout.preferredWidth, BankButtonMinWidth);

            _ = ConfigureHeaderActionButtonContent(
                bankPointsButton,
                ref bankPointsButtonIconImage,
                "Bank Points & End Turn",
                "BankMutationPointsButtonContent",
                "BankMutationPointsButtonIcon",
                bankPointsButtonIcon,
                UIStyleTokens.Text.Primary,
                UIStyleTokens.Accent.Spore);
            RefreshHeaderActionButtonWidths();
        }

        private void StyleSpendPointsButton()
        {
            if (spendPointsButton == null)
            {
                return;
            }

            var colors = spendPointsButton.colors;
            colors.normalColor = UIStyleTokens.Button.BackgroundSelected;
            colors.highlightedColor = Color.Lerp(UIStyleTokens.Button.BackgroundSelected, Color.white, 0.8f);
            colors.pressedColor = UIStyleTokens.Button.BackgroundPressed;
            colors.selectedColor = colors.highlightedColor;
            colors.fadeDuration = 0.08f;
            spendPointsButton.transition = Selectable.Transition.ColorTint;
            spendPointsButton.colors = colors;

            if (buttonOutline != null)
            {
                buttonOutline.enabled = spendPointsButton.interactable;
                buttonOutline.effectColor = new Color(UIStyleTokens.State.Focus.r, UIStyleTokens.State.Focus.g, UIStyleTokens.State.Focus.b, 0.7f);
                buttonOutline.effectDistance = new Vector2(1f, -1f);
            }
        }

        private void RefreshHeaderActionButtonWidths()
        {
            UpdateHeaderActionButtonWidth(bankPointsButton, headerCenterSlotRect, BankButtonMinWidth);
            UpdateHeaderActionButtonWidth(dockButton, headerReturnSlotRect, ReturnButtonMinWidth);
        }

        private static bool IsFinalRound => GameManager.Instance != null && GameManager.Instance.IsFinalRound;

        private static string BuildSpendPointsLabel(int points)
        {
            // The final-round cue sits on its own small caption line so the button keeps
            // its usual width; RefreshSpendPointsButtonWidth grows the height to fit it.
            return IsFinalRound
                ? $"<size=62%><b><cspace=0.08em>FINAL ROUND</cspace></b></size>\nSpend {points} Points!"
                : $"Spend {points} Points!";
        }

        private void RefreshFinalRoundTooltips()
        {
            bool isFinalRound = IsFinalRound;
            if (spendPointsTooltipTrigger != null)
            {
                spendPointsTooltipTrigger.SetStaticText(isFinalRound ? FinalRoundSpendPointsTooltipText : SpendPointsTooltipText);
            }

            if (bankPointsButton != null && bankPointsButton.TryGetComponent<TooltipTrigger>(out var bankTrigger))
            {
                bankTrigger.SetStaticText(isFinalRound ? FinalRoundBankPointsTooltipText : BankPointsTooltipText);
            }
        }

        private void SetSpendPointsButtonText(string text)
        {
            if (spendPointsButtonText == null)
            {
                return;
            }

            spendPointsButtonText.text = text;
            RefreshSpendPointsButtonWidth();
        }

        private void RefreshSpendPointsButtonWidth()
        {
            if (spendPointsButton == null || spendPointsButtonText == null)
            {
                return;
            }

            Canvas.ForceUpdateCanvases();

            float preferredWidth = SpendButtonMinWidth;
            float labelWidth = FungusToast.Unity.UI.TMPOverflowUtility.GetPreferredWidthWithoutEllipsis(
                spendPointsButtonText,
                spendPointsButtonText.text);
            preferredWidth = Mathf.Max(preferredWidth, Mathf.Ceil(labelWidth) + (HeaderButtonHorizontalPadding * 2f));

            var layout = spendPointsButton.GetComponent<LayoutElement>();
            if (layout == null)
            {
                layout = spendPointsButton.gameObject.AddComponent<LayoutElement>();
            }

            // Assigned outright rather than Max'd so the two-line final-round height
            // does not carry into the next game.
            float buttonHeight = spendPointsButtonText.text.Contains('\n') ? SpendButtonTwoLineHeight : SpendButtonMinHeight;

            layout.minWidth = preferredWidth;
            layout.preferredWidth = preferredWidth;
            layout.minHeight = buttonHeight;
            layout.preferredHeight = buttonHeight;

            if (spendPointsButton.TryGetComponent<RectTransform>(out var buttonRect))
            {
                buttonRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, preferredWidth);
                buttonRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, buttonHeight);
            }

            ForceLayoutRebuild(spendPointsButton.transform.parent as RectTransform);
        }

        private void UpdateHeaderActionButtonWidth(Button button, RectTransform slotRect, float minWidth)
        {
            if (button == null || slotRect == null)
            {
                return;
            }

            Canvas.ForceUpdateCanvases();

            float preferredWidth = minWidth;
            var contentRoot = GetHeaderActionButtonContentRoot(button);
            if (contentRoot != null)
            {
                float contentWidth = 0f;
                var contentRect = contentRoot;
                var label = contentRoot.GetComponentInChildren<TextMeshProUGUI>(true);
                if (label != null)
                {
                    contentWidth += FungusToast.Unity.UI.TMPOverflowUtility.GetPreferredWidthWithoutEllipsis(
                        label,
                        label.text);
                }

                var icon = contentRoot.GetComponentInChildren<Image>(true);
                if (icon != null && icon.gameObject.activeSelf)
                {
                    contentWidth += HeaderButtonIconSize;
                    if (label != null)
                    {
                        contentWidth += HeaderButtonContentSpacing;
                    }
                }

                contentWidth = Mathf.Max(contentWidth, LayoutUtility.GetPreferredWidth(contentRect));
                preferredWidth = Mathf.Max(minWidth, Mathf.Ceil(contentWidth) + (HeaderButtonHorizontalPadding * 2f));
            }

            var slotLayout = slotRect.GetComponent<LayoutElement>();
            if (slotLayout == null)
            {
                slotLayout = slotRect.gameObject.AddComponent<LayoutElement>();
            }

            slotLayout.minWidth = preferredWidth;
            slotLayout.preferredWidth = preferredWidth;
            slotLayout.flexibleWidth = 0f;

            var buttonLayout = button.GetComponent<LayoutElement>();
            if (buttonLayout == null)
            {
                buttonLayout = button.gameObject.AddComponent<LayoutElement>();
            }

            buttonLayout.minWidth = preferredWidth;
            buttonLayout.preferredWidth = preferredWidth;

            if (button.TryGetComponent<RectTransform>(out var buttonRect))
            {
                buttonRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, preferredWidth);
                buttonRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, BankButtonMinHeight);
            }
        }

        private RectTransform? GetHeaderActionButtonContentRoot(Button button)
        {
            if (button == null)
            {
                return null;
            }

            if (button == bankPointsButton)
            {
                return button.transform.Find("BankMutationPointsButtonContent") as RectTransform;
            }

            return button.GetComponentsInChildren<HorizontalLayoutGroup>(true)
                .FirstOrDefault(layout => layout != null && layout.transform.parent == button.transform)
                ?.GetComponent<RectTransform>();
        }

        private TextMeshProUGUI? ConfigureHeaderActionButtonContent(
            Button button,
            ref Image? iconImage,
            string labelText,
            string contentRootName,
            string iconObjectName,
            Sprite? iconSprite,
            Color labelColor,
            Color iconColor)
        {
            if (button == null)
            {
                return null;
            }

            var contentRoot = button.transform.Find(contentRootName) as RectTransform;
            if (contentRoot == null)
            {
                var contentRootObject = new GameObject(contentRootName, typeof(RectTransform));
                contentRoot = contentRootObject.GetComponent<RectTransform>();
                contentRoot.SetParent(button.transform, false);
                contentRoot.anchorMin = new Vector2(0.5f, 0.5f);
                contentRoot.anchorMax = new Vector2(0.5f, 0.5f);
                contentRoot.pivot = new Vector2(0.5f, 0.5f);
                contentRoot.anchoredPosition = Vector2.zero;
            }

            var contentLayout = contentRoot.gameObject.GetComponent<HorizontalLayoutGroup>();
            if (contentLayout == null)
            {
                contentLayout = contentRoot.gameObject.AddComponent<HorizontalLayoutGroup>();
            }

            contentLayout.spacing = HeaderButtonContentSpacing;
            contentLayout.padding = new RectOffset(0, 0, 0, 0);
            contentLayout.childAlignment = TextAnchor.MiddleCenter;
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = false;
            contentLayout.childForceExpandHeight = false;

            var fitter = contentRoot.gameObject.GetComponent<ContentSizeFitter>();
            if (fitter == null)
            {
                fitter = contentRoot.gameObject.AddComponent<ContentSizeFitter>();
            }

            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TextMeshProUGUI label = contentRoot.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label == null)
            {
                label = button.GetComponentsInChildren<TextMeshProUGUI>(true)
                    .FirstOrDefault(candidate => candidate.transform != contentRoot);
            }

            if (label == null)
            {
                var labelObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
                label = labelObject.GetComponent<TextMeshProUGUI>();
            }

            label.transform.SetParent(contentRoot, false);
            label.gameObject.name = "Label";
            label.text = labelText;
            label.fontSize = 18f;
            label.fontStyle = FontStyles.Bold;
            label.characterSpacing = 0.5f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            FungusToast.Unity.UI.TMPOverflowUtility.SetSafeEllipsis(label);
            label.alignment = TextAlignmentOptions.Center;
            label.color = labelColor;
            label.margin = Vector4.zero;
            label.raycastTarget = false;

            var labelLayout = label.GetComponent<LayoutElement>();
            if (labelLayout == null)
            {
                labelLayout = label.gameObject.AddComponent<LayoutElement>();
            }

            labelLayout.minHeight = 24f;
            labelLayout.preferredHeight = 24f;
            labelLayout.flexibleWidth = 0f;
            labelLayout.flexibleHeight = 0f;

            iconImage = EnsureHeaderActionButtonIcon(contentRoot, iconObjectName, iconImage, iconSprite, iconColor);
            if (iconImage != null)
            {
                iconImage.transform.SetSiblingIndex(0);
            }

            label.transform.SetSiblingIndex(iconImage != null ? 1 : 0);
            return label;
        }

        private Image? EnsureHeaderActionButtonIcon(
            RectTransform contentRoot,
            string iconObjectName,
            Image? existingIconImage,
            Sprite? iconSprite,
            Color iconColor)
        {
            if (contentRoot == null)
            {
                return null;
            }

            if (iconSprite == null)
            {
                if (existingIconImage != null)
                {
                    existingIconImage.gameObject.SetActive(false);
                }

                return existingIconImage;
            }

            if (existingIconImage == null)
            {
                var iconObject = new GameObject(iconObjectName, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
                iconObject.transform.SetParent(contentRoot, false);
                existingIconImage = iconObject.GetComponent<Image>();
            }

            existingIconImage.gameObject.SetActive(true);
            existingIconImage.gameObject.name = iconObjectName;
            existingIconImage.sprite = iconSprite;
            existingIconImage.color = iconColor;
            existingIconImage.preserveAspect = true;
            existingIconImage.raycastTarget = false;

            var iconLayout = existingIconImage.GetComponent<LayoutElement>();
            if (iconLayout == null)
            {
                iconLayout = existingIconImage.gameObject.AddComponent<LayoutElement>();
            }

            iconLayout.minWidth = HeaderButtonIconSize;
            iconLayout.preferredWidth = HeaderButtonIconSize;
            iconLayout.minHeight = HeaderButtonIconSize;
            iconLayout.preferredHeight = HeaderButtonIconSize;
            iconLayout.flexibleWidth = 0f;
            iconLayout.flexibleHeight = 0f;
            return existingIconImage;
        }

        // ═══════════════════════════════════════════════════════════════
        //  Panel-wide dark theme
        // ═══════════════════════════════════════════════════════════════

        /// <summary>
        /// Walks the mutation tree panel hierarchy and recolors backgrounds,
        /// buttons, and text to match the MutationTreeColors dark theme.
        /// Called once in Start().
        /// </summary>
        private void ApplyPanelTheme()
        {
            if (mutationTreePanel == null) return;

            // Root panel background
            SetImageColor(mutationTreePanel, MutationTreeColors.PanelBG);

            // Walk everything and apply context-aware colors
            ApplyThemeRecursive(mutationTreePanel.transform);
        }

        private void ApplyThemeRecursive(Transform root)
        {
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                string nameLower = child.name.ToLowerInvariant();

                // ── Skip dynamically-created mutation nodes; they theme themselves ──
                if (child.GetComponent<MutationNodeUI>() != null)
                    continue;

                // The persistent inspector is runtime-built from shared semantic tokens.
                if (child.GetComponent<MutationInspectorPanel>() != null)
                    continue;

                // ── Skip category headers and their children; they have explicit styling ──
                if (nameLower.StartsWith("header"))
                    continue;

                // ── Scroll views / viewports ──
                if (nameLower.Contains("scroll") || nameLower.Contains("viewport"))
                {
                    SetImageColor(child.gameObject, MutationTreeColors.ScrollAreaBG);
                }
                // ── Column containers should be transparent so scroll BG shows ──
                else if (nameLower.Contains("column") || nameLower.Contains("content"))
                {
                    SetImageColor(child.gameObject, Color.clear);
                }
                // ── Dock / side bar ──
                else if (nameLower.Contains("dock"))
                {
                    SetImageColor(child.gameObject, MutationTreeColors.DockBG);
                }
                // ── Top bar / header bar ──
                else if (nameLower.Contains("topbar") || nameLower.Contains("headerbar") || nameLower.Contains("top_bar") || nameLower.Contains("header_bar"))
                {
                    SetImageColor(child.gameObject, MutationTreeColors.TopBarBG);
                }
                // ── Generic panels that look too bright ──
                else
                {
                    var img = child.GetComponent<Image>();
                    if (img != null && IsDefaultOrBrightColor(img.color))
                        img.color = MutationTreeColors.TopBarBG;
                }

                // ── Theme any buttons on this child ──
                var btn = child.GetComponent<Button>();
                if (btn != null)
                    ThemeButton(btn);

                // ── Soften text colors ──
                var tmp = child.GetComponent<TextMeshProUGUI>();
                if (tmp != null && IsDefaultOrBrightColor(tmp.color))
                    tmp.color = MutationTreeColors.PrimaryText;

                // Recurse (but skip mutation nodes handled above)
                ApplyThemeRecursive(child);
            }
        }

        private static void ThemeButton(Button btn)
        {
            var colors = btn.colors;
            colors.normalColor      = MutationTreeColors.ButtonNormal;
            colors.highlightedColor = MutationTreeColors.ButtonHighlight;
            colors.pressedColor     = MutationTreeColors.ButtonPressed;
            colors.selectedColor    = MutationTreeColors.ButtonHighlight;
            colors.disabledColor    = new Color(
                MutationTreeColors.ButtonNormal.r * 0.6f,
                MutationTreeColors.ButtonNormal.g * 0.6f,
                MutationTreeColors.ButtonNormal.b * 0.6f, 1f);
            btn.colors = colors;

            // Also theme the button's Image if it's bright
            var img = btn.GetComponent<Image>();
            if (img != null && IsDefaultOrBrightColor(img.color))
                img.color = MutationTreeColors.ButtonNormal;
        }

        private static void SetImageColor(GameObject go, Color color)
        {
            var img = go.GetComponent<Image>();
            if (img != null)
                img.color = color;
        }

        /// <summary>
        /// Returns true when a color looks like Unity's default white/light-gray
        /// or any bright panel background that should be darkened.
        /// </summary>
        private static bool IsDefaultOrBrightColor(Color c)
        {
            // Consider anything with average RGB > 0.55 and meaningful alpha as "bright"
            float avg = (c.r + c.g + c.b) / 3f;
            return avg > 0.55f && c.a > 0.3f;
        }

        private void CaptureOriginalControlScales()
        {
            if (spendPointsButton != null)
            {
                Vector3 currentScale = spendPointsButton.transform.localScale;
                if (!IsUsableScale(originalButtonScale))
                {
                    originalButtonScale = IsUsableScale(currentScale) ? currentScale : Vector3.one;
                }
            }

            if (mutationPointsCounterText != null)
            {
                Vector3 currentScale = mutationPointsCounterText.transform.localScale;
                if (!IsUsableScale(originalCounterScale))
                {
                    originalCounterScale = IsUsableScale(currentScale) ? currentScale : Vector3.one;
                }
            }
        }

        private void RestoreActionRowLayout()
        {
            EnsureHeaderControlsRow();
            RestoreSpendButtonLayout();
            RestoreBankButtonLayout();

            if (mutationPointsCounterText != null)
            {
                mutationPointsCounterText.transform.localScale = originalCounterScale;
            }

            RefreshHeaderActionButtonWidths();
            ForceLayoutRebuild(headerControlsRowRect);
            ForceLayoutRebuild(spendPointsButton != null ? spendPointsButton.transform.parent as RectTransform : null);
        }

        private void RestoreSpendButtonLayout()
        {
            if (spendPointsButton == null)
            {
                return;
            }

            spendPointsButton.gameObject.SetActive(true);
            spendPointsButton.transform.localScale = originalButtonScale;

            // The closed-tree action row shares the left sidebar with the
            // growth preview. Reserve its full vertical lane, then center the
            // mold identity and action together so their visual baselines do
            // not drift apart as the sidebar resizes.
            if (spendPointsButton.transform.parent is RectTransform spendRowRect)
            {
                var spendRowLayout = spendRowRect.GetComponent<HorizontalLayoutGroup>();
                if (spendRowLayout != null)
                {
                    spendRowLayout.childAlignment = TextAnchor.MiddleLeft;
                    spendRowLayout.childControlHeight = false;
                    spendRowLayout.childForceExpandHeight = false;
                }

                var rowSurface = spendRowRect.GetComponent<Image>();
                if (rowSurface == null)
                {
                    rowSurface = spendRowRect.gameObject.AddComponent<Image>();
                }
                rowSurface.color = UIStyleTokens.Surface.PanelSecondary;
                rowSurface.raycastTarget = false;

                var spendRowLayoutElement = spendRowRect.GetComponent<LayoutElement>();
                if (spendRowLayoutElement == null)
                {
                    spendRowLayoutElement = spendRowRect.gameObject.AddComponent<LayoutElement>();
                }

                spendRowLayoutElement.minHeight = SpendPointsRowHeight;
                spendRowLayoutElement.preferredHeight = SpendPointsRowHeight;
                spendRowLayoutElement.flexibleHeight = 0f;
            }

            if (spendPointsButton.TryGetComponent<RectTransform>(out var rectTransform))
            {
                if (rectTransform.sizeDelta.y < SpendButtonMinHeight)
                {
                    rectTransform.sizeDelta = new Vector2(rectTransform.sizeDelta.x, SpendButtonMinHeight);
                }
            }

            var layout = spendPointsButton.GetComponent<LayoutElement>();
            if (layout == null)
            {
                layout = spendPointsButton.gameObject.AddComponent<LayoutElement>();
            }

            layout.minHeight = Mathf.Max(layout.minHeight, SpendButtonMinHeight);
            layout.preferredHeight = Mathf.Max(layout.preferredHeight, SpendButtonMinHeight);

            RefreshSpendPointsButtonWidth();
        }

        private void RestoreBankButtonLayout()
        {
            if (bankPointsButton == null)
            {
                return;
            }

            bankPointsButton.gameObject.SetActive(true);

            var layout = bankPointsButton.GetComponent<LayoutElement>();
            if (layout == null)
            {
                layout = bankPointsButton.gameObject.AddComponent<LayoutElement>();
            }

            layout.minWidth = Mathf.Max(layout.minWidth, BankButtonMinWidth);
            layout.minHeight = Mathf.Max(layout.minHeight, BankButtonMinHeight);
            layout.preferredHeight = Mathf.Max(layout.preferredHeight, BankButtonMinHeight);
        }

        private static void ForceLayoutRebuild(RectTransform? rowRect)
        {
            if (rowRect == null)
            {
                return;
            }

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(rowRect);

            if (rowRect.parent is RectTransform parentRect)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(parentRect);
            }
        }

        private static bool IsUsableScale(Vector3 scale)
        {
            return scale.x > 0f
                && scale.y > 0f
                && scale.z > 0f
                && !float.IsNaN(scale.x)
                && !float.IsNaN(scale.y)
                && !float.IsNaN(scale.z);
        }
    }
}
