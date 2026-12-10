using FungusToast.Core;
using FungusToast.Core.AI;
using FungusToast.Core.Board;
using FungusToast.Core.Config;
using FungusToast.Core.Death;
using FungusToast.Core.Events;
using FungusToast.Core.Growth;
using FungusToast.Core.Mutations;
using FungusToast.Core.Mycovariants;
using FungusToast.Core.Campaign;
using FungusToast.Core.Phases;
using FungusToast.Core.Players;
using FungusToast.Core.Metrics;
using FungusToast.Core.Persistence;
using FungusToast.Unity.Cameras;
using FungusToast.Unity.Events;
using FungusToast.Unity.Grid;
using FungusToast.Unity.Phases;
using FungusToast.Unity.Save;
using FungusToast.Unity.UI;
using FungusToast.Unity.UI.GameStart;
using FungusToast.Unity.UI.MycovariantDraft;
using FungusToast.Unity.UI.Tooltips;
using FungusToast.Unity.UI.Hotseat;
using FungusToast.Unity.UI.GameLog; // added for EnablePlayerSpecificFiltering
using FungusToast.Unity.UI.Onboarding;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;
using FungusToast.Unity.Campaign; // NEW: campaign namespace
using FungusToast.Unity.Endgame;

#nullable enable

namespace FungusToast.Unity
{
    public enum RoundPresentationSpeedMode
    {
        Normal,
        TimeLapse,
    }

    internal static class ScopedStorage
    {
        private const string ProductionDirectoryName = "production";

        public static bool UsesProductionScope => !Application.isEditor && !Debug.isDebugBuild;

        public static string ScopeName => UsesProductionScope ? "production" : "development";

        public static string PersistentDataDirectory
        {
            get
            {
                if (!UsesProductionScope)
                {
                    return Application.persistentDataPath;
                }

                string productionDirectory = Path.Combine(Application.persistentDataPath, ProductionDirectoryName);
                Directory.CreateDirectory(productionDirectory);
                return productionDirectory;
            }
        }

        public static string ResolvePersistentDataPath(string fileName)
        {
            return Path.Combine(PersistentDataDirectory, fileName);
        }

        public static string ResolveLegacyPersistentDataPath(string fileName)
        {
            return Path.Combine(Application.persistentDataPath, fileName);
        }

        public static void ClearPersistentData()
        {
            string persistentDataDirectory = PersistentDataDirectory;
            if (string.IsNullOrWhiteSpace(persistentDataDirectory) || !Directory.Exists(persistentDataDirectory))
            {
                return;
            }

            foreach (string filePath in Directory.GetFiles(persistentDataDirectory))
            {
                File.Delete(filePath);
            }

            foreach (string directoryPath in Directory.GetDirectories(persistentDataDirectory))
            {
                Directory.Delete(directoryPath, recursive: true);
            }

            if (UsesProductionScope)
            {
                using IEnumerator<string> remainingEntries = Directory.EnumerateFileSystemEntries(persistentDataDirectory).GetEnumerator();
                if (!remainingEntries.MoveNext())
                {
                    Directory.Delete(persistentDataDirectory);
                }
            }
        }

        public static string ScopePlayerPrefsKey(string key)
        {
            return UsesProductionScope ? $"Production::{key}" : key;
        }
    }

    internal static class ScopedPlayerPrefs
    {
        private const char IndexSeparator = '\n';
        private const string IndexKey = "System.ScopedPlayerPrefsIndex";

        public static int GetInt(string key, int defaultValue = 0)
        {
            string scopedKey = ScopedStorage.ScopePlayerPrefsKey(key);
            if (!ScopedStorage.UsesProductionScope || PlayerPrefs.HasKey(scopedKey) || !PlayerPrefs.HasKey(key))
            {
                return PlayerPrefs.GetInt(scopedKey, defaultValue);
            }

            int legacyValue = PlayerPrefs.GetInt(key, defaultValue);
            TrackKey(key);
            PlayerPrefs.SetInt(scopedKey, legacyValue);
            PlayerPrefs.Save();
            return legacyValue;
        }

        public static float GetFloat(string key, float defaultValue = 0f)
        {
            string scopedKey = ScopedStorage.ScopePlayerPrefsKey(key);
            if (!ScopedStorage.UsesProductionScope || PlayerPrefs.HasKey(scopedKey) || !PlayerPrefs.HasKey(key))
            {
                return PlayerPrefs.GetFloat(scopedKey, defaultValue);
            }

            float legacyValue = PlayerPrefs.GetFloat(key, defaultValue);
            TrackKey(key);
            PlayerPrefs.SetFloat(scopedKey, legacyValue);
            PlayerPrefs.Save();
            return legacyValue;
        }

        public static string GetString(string key, string defaultValue = "")
        {
            string scopedKey = ScopedStorage.ScopePlayerPrefsKey(key);
            if (!ScopedStorage.UsesProductionScope || PlayerPrefs.HasKey(scopedKey) || !PlayerPrefs.HasKey(key))
            {
                return PlayerPrefs.GetString(scopedKey, defaultValue);
            }

            string legacyValue = PlayerPrefs.GetString(key, defaultValue);
            TrackKey(key);
            PlayerPrefs.SetString(scopedKey, legacyValue);
            PlayerPrefs.Save();
            return legacyValue;
        }

        public static void SetInt(string key, int value)
        {
            TrackKey(key);
            PlayerPrefs.SetInt(ScopedStorage.ScopePlayerPrefsKey(key), value);
        }

        public static void SetFloat(string key, float value)
        {
            TrackKey(key);
            PlayerPrefs.SetFloat(ScopedStorage.ScopePlayerPrefsKey(key), value);
        }

        public static void SetString(string key, string value)
        {
            TrackKey(key);
            PlayerPrefs.SetString(ScopedStorage.ScopePlayerPrefsKey(key), value);
        }

        public static void Save()
        {
            PlayerPrefs.Save();
        }

        public static void DeleteTrackedKeys()
        {
            foreach (string key in GetTrackedKeys())
            {
                PlayerPrefs.DeleteKey(ScopedStorage.ScopePlayerPrefsKey(key));
            }

            PlayerPrefs.DeleteKey(GetScopedIndexKey());
            PlayerPrefs.Save();
        }

        private static void TrackKey(string key)
        {
            HashSet<string> trackedKeys = GetTrackedKeys();
            if (!trackedKeys.Add(key))
            {
                return;
            }

            SaveTrackedKeys(trackedKeys);
        }

        private static HashSet<string> GetTrackedKeys()
        {
            string raw = PlayerPrefs.GetString(GetScopedIndexKey(), string.Empty);
            var trackedKeys = new HashSet<string>(StringComparer.Ordinal);
            if (string.IsNullOrWhiteSpace(raw))
            {
                return trackedKeys;
            }

            string[] parts = raw.Split(IndexSeparator);
            for (int index = 0; index < parts.Length; index++)
            {
                if (!string.IsNullOrWhiteSpace(parts[index]))
                {
                    trackedKeys.Add(parts[index]);
                }
            }

            return trackedKeys;
        }

        private static void SaveTrackedKeys(HashSet<string> trackedKeys)
        {
            PlayerPrefs.SetString(GetScopedIndexKey(), string.Join(IndexSeparator.ToString(), trackedKeys));
        }

        private static string GetScopedIndexKey()
        {
            return ScopedStorage.ScopePlayerPrefsKey(IndexKey);
        }
    }

    public static class AlphaDataResetService
    {
        private const string AppliedResetTokenKey = "System.AlphaDataResetToken";
        private const string CurrentResetToken = "alpha-reset-2026-04-05";

        public static void ApplyIfNeeded()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            var appliedToken = ScopedPlayerPrefs.GetString(AppliedResetTokenKey, string.Empty);
            if (string.Equals(appliedToken, CurrentResetToken, StringComparison.Ordinal))
            {
                return;
            }

            Debug.Log($"[AlphaDataReset] Applying one-time alpha data reset token '{CurrentResetToken}' for {ScopedStorage.ScopeName} storage.");

            try
            {
                ClearPersistentDataDirectory();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[AlphaDataReset] Failed to fully clear persistent data directory: {exception.Message}\n{exception}");
            }

            ScopedPlayerPrefs.DeleteTrackedKeys();
            ScopedPlayerPrefs.SetString(AppliedResetTokenKey, CurrentResetToken);
            ScopedPlayerPrefs.Save();

            Debug.Log($"[AlphaDataReset] Cleared scoped PlayerPrefs and persistent data for {ScopedStorage.ScopeName} alpha compatibility.");
        }

        private static void ClearPersistentDataDirectory()
        {
            ScopedStorage.ClearPersistentData();
        }
    }

    public class GameManager : MonoBehaviour
    {
        private const string TropicLysisDisplayName = "Tropic Lysis";

        #region Inspector Fields

        [Header("Board Settings")] 
        public int boardWidth =160; 
        public int boardHeight =160; 
        public int playerCount =2;

        [Header("Testing Mode")] 
        public bool testingModeEnabled = false; 
        public bool testingHasMycovariantOverride = false;
        public int testingMycovariantId = 0;
        public int testingCampaignLevelIndex = 0;
        public string testingForcedCampaignVariantId = string.Empty;
        public string testingForcedAdaptationId = string.Empty;
        public string testingForcedMoldinessRewardId = string.Empty;
        public List<string> testingForcedStartingAdaptationIds = new();
        public bool testingModeForceHumanFirst = true; 
        public ForcedGameResultMode testingForcedGameResult = ForcedGameResultMode.Natural;
        public bool testingForceMoldinessRewards = false;
        public int fastForwardRounds =0; 
        public bool testingSkipToEndgameAfterFastForward = false;
        public bool testingTreatAsFirstGame = false;

        [Header("References")] 
        public GridVisualizer gridVisualizer = null!; 
        public CameraCenterer cameraCenterer = null!; 
        private MutationManager mutationManager = null!;
        [SerializeField] private GrowthPhaseRunner growthPhaseRunner = null!;
        private GameUIManager gameUIManager = null!;
        [SerializeField] private DecayPhaseRunner decayPhaseRunner = null!;
        private MycovariantDraftController mycovariantDraftController = null!;
        private UI_HotseatTurnPrompt hotseatTurnPrompt = null!;
        // Retained (not resolved via composition root): UI_SelectionPromptPanel
        // has no bespoke component type for FindAnyObjectByType to target, and
        // it starts inactive in the scene, so GameObject.Find can't see it
        // either. See UNITY_CODE_FIRST_MIGRATION_PLAN.md section 9 for the
        // full reasoning.
        public GameObject SelectionPromptPanel = null!;
        public TextMeshProUGUI SelectionPromptText = null!;
        // Already unassigned in the scene — SelectionPromptService self-builds
        // these via code when null, so there was never a real cross-reference
        // here to resolve, just a dead Inspector slot.
        private Button selectionPromptCancelButton = null!;
        private TextMeshProUGUI selectionPromptCancelButtonText = null!;

        // Resolved live through MainMenuRegistry instead of held as serialized
        // cross-references, since panel Awake order across the scene is not
        // guaranteed. See UNITY_CODE_FIRST_MIGRATION.md.
        private UI_StartGamePanel startGamePanel => MainMenuRegistry.StartGamePanel;
        private GameObject modeSelectPanel => MainMenuRegistry.ModeSelectPanel != null ? MainMenuRegistry.ModeSelectPanel.gameObject : null!;
        [SerializeField] private AudioClip? mutationPhaseStartClip = null;
        [SerializeField, Range(0f, 1f)] private float mutationPhaseStartVolume = 1f;
        [SerializeField] private AudioClip? growthPhaseStartClip = null;
        [SerializeField, Range(0f, 1f)] private float growthPhaseStartVolume = 1f;
        [SerializeField] private AudioClip? decayPhaseStartClip = null;
        [SerializeField, Range(0f, 1f)] private float decayPhaseStartVolume = 1f;
        [SerializeField] private AudioClip? draftPhaseStartClip = null;
        [SerializeField, Range(0f, 1f)] private float draftPhaseStartVolume = 1f;
        [SerializeField] private AudioClip? startingSporeDropClip = null;
        [SerializeField, Range(0f, 1f)] private float startingSporeDropVolume = 1f;
        [SerializeField] private AudioClip? jettingMyceliumLaunchClip = null;
        [SerializeField, Range(0f, 1f)] private float jettingMyceliumLaunchVolume = 1f;
        [SerializeField] private AudioClip? jettingMyceliumSprayLoopClip = null;
        [SerializeField, Range(0f, 1f)] private float jettingMyceliumSprayLoopVolume = 0.85f;
        [SerializeField] private AudioClip? jettingMyceliumReleaseClip = null;
        [SerializeField, Range(0f, 1f)] private float jettingMyceliumReleaseVolume = 0.9f;
        [SerializeField, Min(0f)] private float jettingMyceliumLoopFadeOutSeconds = 0.05f;
        [SerializeField] private AudioClip? gameplayMusicClip = null;
        [SerializeField] private AudioClip[] additionalGameplayMusicClips = new AudioClip[0];
        [SerializeField, Range(0f, 1f)] private float gameplayMusicVolume = 1f;
        [SerializeField, Min(0f)] private float gameplayMusicInitialDelaySeconds = 10f;
        [SerializeField, Min(0f)] private float gameplayMusicReplayDelaySeconds = 5f;
        [SerializeField, Min(0f)] private float gameplayMusicFadeInSeconds = 1f;
        [SerializeField] private AudioMixerGroup? gameplayMusicMixerGroup = null;
        [Header("Title Track")]
        [SerializeField] private AudioClip? titleTrackClip = null;
        [SerializeField, Range(0f, 1f)] private float titleTrackVolume = 1f;
        [SerializeField] private AudioMixerGroup? titleTrackMixerGroup = null;
        [Header("Campaign Victory Track")]
        [SerializeField] private AudioClip? campaignVictoryTrackClip = null;
        [SerializeField, Range(0f, 1f)] private float campaignVictoryTrackVolume = 1f;
        [SerializeField] private AudioMixerGroup? campaignVictoryTrackMixerGroup = null;

        [Header("Hotseat Config")] 
        public int configuredHumanPlayerCount =1; 
        public int ConfiguredHumanPlayerCount => configuredHumanPlayerCount; 
        private readonly List<int> configuredHumanMoldIndices = new();
        public void SetHotseatConfig(int humanCount) => SetHotseatConfig(humanCount, null);
        public void SetHotseatConfig(int humanCount, IReadOnlyList<int>? humanMoldIndices)
        {
            configuredHumanPlayerCount = Mathf.Max(1, humanCount);
            configuredHumanMoldIndices.Clear();

            if (humanMoldIndices == null)
            {
                return;
            }

            for (int i = 0; i < humanMoldIndices.Count; i++)
            {
                configuredHumanMoldIndices.Add(humanMoldIndices[i]);
            }
        }

        [Header("Campaign Config")] 
        public CampaignProgression? campaignProgression; // assign ScriptableObject in inspector
        public CampaignProgression? CampaignProgression => campaignProgression;

        [Header("Magnifier")]
        [SerializeField] private MagnifyingGlassFollowMouse? magnifyingGlass; // new serialized reference

        // NEW: current mode
        public GameMode CurrentGameMode { get; private set; } = GameMode.Hotseat;
        private CampaignController? campaignController; // lazy created

        #endregion

        #region State Fields / Services

        private bool gameEnded = false; 
        private System.Random rng = null!; 
        private MycovariantPoolManager persistentPoolManager = null!;

        public GameBoard Board { get; private set; } = null!;
        public GameUIManager GameUI => gameUIManager; 
        public SpecialEventPresentationService SpecialEventPresentationService => specialEventPresentationService;
        public CampaignController? CampaignController => campaignController;
        public static GameManager Instance { get; private set; } = null!;

        private readonly List<Player> players = new(); 
        private readonly List<Player> humanPlayers = new(); 
        private Player humanPlayer = null!; // primary

        private bool isInDraftPhase = false; 
        public bool IsDraftPhaseActive => isInDraftPhase; 
        public bool IsDraftOverlayVisible => mycovariantDraftController != null && mycovariantDraftController.IsDraftUiVisible;
        private int lastCompletedMycovariantDraftRound = -1;
        private bool activeDraftCountsTowardRoundCompletion;
        private bool isMycovariantDraftChainActive;
        private bool humanDraftedMycovariantThisDraftChain;
        public int LastCompletedMycovariantDraftRound => lastCompletedMycovariantDraftRound;
        public int? EndgameCountdownRoundsRemaining => endgameService?.CountdownRoundsRemaining;
        public bool IsFinalRound => EndgameCountdownRoundsRemaining == 1;
        private Dictionary<(int playerId, int mutationId), List<int>> FirstUpgradeRounds = new();

        public bool IsTestingModeEnabled => testingModeEnabled; 
        public int? TestingMycovariantId => TestingMycovariantIdOrNull;
        public int TestingCampaignLevelIndex => testingCampaignLevelIndex;
        public string TestingForcedCampaignVariantId => testingForcedCampaignVariantId;
        public string TestingForcedAdaptationId => testingForcedAdaptationId;
        public string TestingForcedMoldinessRewardId => testingForcedMoldinessRewardId;
        public IReadOnlyList<string> TestingForcedStartingAdaptationIds => testingForcedStartingAdaptationIds;
        public ForcedGameResultMode TestingForcedGameResult => testingForcedGameResult;
        public bool TestingForceMoldinessRewards => testingForceMoldinessRewards;
        public bool ShouldForceFirstGameExperience => testingModeEnabled && testingTreatAsFirstGame;

        private const string RoundPresentationSpeedModeKey = "Settings.RoundPresentationSpeedMode";
        // Long enough for the game-start title card (up to ~3.7s) to clear before the welcome coachmark takes the center of the screen.
        private const float WelcomeCoachmarkDelaySeconds = 4f;

        private bool isFastForwarding = false;
        public bool IsFastForwarding => isFastForwarding;
        /// <summary>True while rot introduction or welcome owns round-one teaching; Spend Points and camera coaching wait on this slot.</summary>
        public bool IsWelcomeCoachmarkActive => isRotIntroPendingOrVisible
            || (welcomeCoachmark != null && welcomeCoachmark.IsActive);
        private bool isRotIntroPendingOrVisible;
        private QuarantineRotPlan? quarantineRotPlan;
        public bool IsWelcomeCoachmarkPendingOrVisible => welcomeCoachmark != null && welcomeCoachmark.IsPendingOrVisible;

        /// <summary>
        /// Screen-space bounds of the active human's living cells, so a coachmark placed over the
        /// board can keep out of the colony it is talking about. False before a board exists or
        /// when the human has no living cells.
        /// </summary>
        public bool TryGetHumanColonyScreenRect(out Rect screenRect)
        {
            screenRect = default;
            Camera? camera = Camera.main;
            if (Board == null || humanPlayer == null || gridVisualizer == null || gridVisualizer.toastTilemap == null || camera == null)
            {
                return false;
            }

            bool hasAny = false;
            Vector2 min = default;
            Vector2 max = default;
            foreach (var cell in Board.GetAllCellsOwnedBy(humanPlayer.PlayerId))
            {
                if (!cell.IsAlive)
                {
                    continue;
                }

                var cellPosition = new Vector3Int(cell.TileId % Board.Width, cell.TileId / Board.Width, 0);
                Vector2 screenPoint = camera.WorldToScreenPoint(gridVisualizer.toastTilemap.GetCellCenterWorld(cellPosition));
                min = hasAny ? Vector2.Min(min, screenPoint) : screenPoint;
                max = hasAny ? Vector2.Max(max, screenPoint) : screenPoint;
                hasAny = true;
            }

            if (!hasAny)
            {
                return false;
            }

            screenRect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            return true;
        }
        private RoundPresentationSpeedMode roundPresentationSpeedMode = RoundPresentationSpeedMode.Normal;
        public RoundPresentationSpeedMode RoundPresentationSpeedMode => roundPresentationSpeedMode;
        public bool IsFastRoundPresentationMode => roundPresentationSpeedMode == RoundPresentationSpeedMode.TimeLapse;
        private bool _fastForwardStarted = false;
        private bool initialMutationPointsAssigned = false;
        private bool skipMutationPointAssignmentForRoundStart;
        private int suppressedPhaseIntroFeedbackCount;
        private float nextUiStuckCheckTime;
        private bool hasApplicationFocus = true;
        private int currentLevelGameplaySeed;

        private int? TestingMycovariantIdOrNull => testingHasMycovariantOverride ? testingMycovariantId : (int?)null;
        private int? pendingGameplaySeed;

        // Services
        private PlayerInitializer playerInitializer = null!; 
        private HotseatTurnManager hotseatTurnManager = null!; 
        private FastForwardService fastForwardService = null!; 
        private PostGrowthVisualSequence postGrowthVisualSequence = null!;
        private EndgameService endgameService = null!;
        private NewPlayerWelcomeCoachmark welcomeCoachmark = null!;
        private EndgamePlayerStatisticsTracker endgamePlayerStatisticsTracker = null!;
        private MutationPointService mutationPointService = null!;
        private SpecialEventPresentationService specialEventPresentationService = null!;
        private BackgroundMusicService backgroundMusicService = null!;
        private SoundEffectService soundEffectService = null!;
        private PauseMenuService pauseMenuService = null!;
        private SelectionPromptService selectionPromptService = null!;
        private GameTransitionService gameTransitionService = null!;
        private GameStartService gameStartService = null!;
        private PlayerPerspectiveService playerPerspectiveService = null!;
        private PlayerMoldAssignmentService playerMoldAssignmentService = null!;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            FungusToast.Core.Logging.CoreLogger.Log = Debug.Log;
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            AlphaDataResetService.ApplyIfNeeded();
            BoardLayoutCompatibilityService.ApplyIfNeeded(campaignProgression, gridVisualizer != null ? gridVisualizer.ActiveBoardMedium : null);
            LoadPersistedRoundPresentationSpeedMode();
            rng = new System.Random();
            BootstrapServices();
            // Create campaign controller if progression present
            if (campaignProgression != null)
            {
                campaignController = new CampaignController(campaignProgression);
            }
        }

        private void Start()
        {
            if (Application.isPlaying)
            {
                pauseMenuService?.ForceClose();
                gameTransitionService?.ShowStartGamePanel();
                // Start the title/menu music when in start/menu screens
                backgroundMusicService?.StartTitleMusic();
            }
        }

        private void Update()
        {
            pauseMenuService?.HandleInput();

            // Safety net: recover from rare transition bugs where all gameplay UI roots end up hidden.
            if (Time.unscaledTime < nextUiStuckCheckTime)
            {
                return;
            }

            nextUiStuckCheckTime = Time.unscaledTime + 0.5f;
            RecoverGameplayUiIfStuck();
        }

        public void CycleRoundPresentationSpeedMode()
        {
            SetRoundPresentationSpeedMode(
                roundPresentationSpeedMode == RoundPresentationSpeedMode.TimeLapse
                    ? RoundPresentationSpeedMode.Normal
                    : RoundPresentationSpeedMode.TimeLapse);
        }

        public void SetRoundPresentationSpeedMode(RoundPresentationSpeedMode mode)
        {
            roundPresentationSpeedMode = mode;
            ScopedPlayerPrefs.SetInt(RoundPresentationSpeedModeKey, (int)mode);
            ScopedPlayerPrefs.Save();
            gameUIManager?.PauseMenuPanel?.RefreshPaceToggle();
            ApplyGameplayTimeScale();
        }

        /// <summary>
        /// Time.timeScale gameplay should run at right now. The mycovariant draft is paced entirely by
        /// coroutine waits and deltaTime-driven animations, so Time Lapse doubles the clock for the whole
        /// draft phase instead of threading a multiplier through every effect animator.
        /// </summary>
        public float GetGameplayTimeScale()
        {
            return isInDraftPhase && IsFastRoundPresentationMode
                ? UIEffectConstants.TimeLapseDraftTimeScale
                : 1f;
        }

        private void ApplyGameplayTimeScale()
        {
            // The pause menu owns Time.timeScale while it is open; it restores the gameplay scale on resume.
            if (pauseMenuService != null && pauseMenuService.IsOpen)
            {
                return;
            }

            Time.timeScale = GetGameplayTimeScale();
        }

        private void LoadPersistedRoundPresentationSpeedMode()
        {
            roundPresentationSpeedMode = (RoundPresentationSpeedMode)ScopedPlayerPrefs.GetInt(
                RoundPresentationSpeedModeKey,
                (int)RoundPresentationSpeedMode.Normal);
        }

        public float GetRoundPresentationDelaySeconds(float baseSeconds)
        {
            if (!IsFastRoundPresentationMode)
            {
                return baseSeconds;
            }

            return baseSeconds * UIEffectConstants.FastRoundPresentationDelayMultiplier;
        }

        internal void SuppressNextPhaseIntroFeedback(int count = 1)
        {
            suppressedPhaseIntroFeedbackCount = Mathf.Max(suppressedPhaseIntroFeedbackCount, count);
        }

        private bool ConsumeSuppressedPhaseIntroFeedback()
        {
            if (suppressedPhaseIntroFeedbackCount <= 0)
            {
                return false;
            }

            suppressedPhaseIntroFeedbackCount--;
            return true;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            hasApplicationFocus = hasFocus;

            if (!Application.isPlaying)
            {
                return;
            }

            if (!hasFocus)
            {
                backgroundMusicService?.Pause();
                return;
            }

            backgroundMusicService?.Resume();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            OnApplicationFocus(!pauseStatus);
        }

        public void PlayJettingMyceliumVolleySound()
        {
            soundEffectService?.PlayOneShot(jettingMyceliumLaunchClip, jettingMyceliumLaunchVolume);
            soundEffectService?.PlayLoop(jettingMyceliumSprayLoopClip, jettingMyceliumSprayLoopVolume);
        }

        /// <summary>The starting-spore landing; also reused for each tile the moldiness toast molds over.</summary>
        public void PlayStartingSporeDropSound()
        {
            soundEffectService?.PlayOneShot(startingSporeDropClip, startingSporeDropVolume);
        }

        // Loaded from Resources rather than serialized on the scene, so replacing a file in place
        // swaps in a new recording. The reward-claim clip is still a placeholder copy of an
        // existing effect (see the moldiness-sound TODO in docs/WORKLOG.md).
        private const string MoldinessToastCrumbleClipPath = "Audio/SFX/sfx_ui_moldiness_toast_crumble_01";
        private const string MoldinessLevelUpClipPath = "Audio/SFX/sfx_ui_moldiness_level_up_01";
        private const float MoldinessToastCrumbleVolume = 1f;
        private const string MoldinessRewardClaimClipPath = "Audio/SFX/sfx_ui_moldiness_reward_claim_01";
        private const float MoldinessLevelUpVolume = 1f;
        private const float MoldinessRewardClaimVolume = 1f;
        private AudioClip? moldinessToastCrumbleClip;
        private AudioClip? moldinessLevelUpClip;
        private AudioClip? moldinessRewardClaimClip;

        /// <summary>A full moldiness toast crumbling into spores.</summary>
        public void PlayMoldinessToastCrumbleSound()
        {
            moldinessToastCrumbleClip ??= Resources.Load<AudioClip>(MoldinessToastCrumbleClipPath);
            soundEffectService?.PlayOneShot(moldinessToastCrumbleClip, MoldinessToastCrumbleVolume);
        }

        /// <summary>The "Level Up!" banner for a newly reached moldiness level.</summary>
        public void PlayMoldinessLevelUpSound()
        {
            moldinessLevelUpClip ??= Resources.Load<AudioClip>(MoldinessLevelUpClipPath);
            soundEffectService?.PlayOneShot(moldinessLevelUpClip, MoldinessLevelUpVolume);
        }

        /// <summary>The player claiming their chosen moldiness reward.</summary>
        public void PlayMoldinessRewardClaimSound()
        {
            moldinessRewardClaimClip ??= Resources.Load<AudioClip>(MoldinessRewardClaimClipPath);
            soundEffectService?.PlayOneShot(moldinessRewardClaimClip, MoldinessRewardClaimVolume);
        }

        public void StopJettingMyceliumVolleySound()
        {
            soundEffectService?.StopLoop(jettingMyceliumLoopFadeOutSeconds);
            soundEffectService?.PlayOneShot(jettingMyceliumReleaseClip, jettingMyceliumReleaseVolume);
        }

        #endregion

        #region Bootstrap

        private void BootstrapServices()
        {
            // GameUIManager is a single scene-authored instance; resolved here
            // rather than serialized so this, the last remaining baseline field
            // in section 8 of the migration plan, doesn't stay an unexamined
            // exception. Must run before everything below, all of which uses it.
            gameUIManager = FindAnyObjectByType<GameUIManager>(FindObjectsInactive.Include);
            if (gameUIManager == null)
            {
                Debug.LogError("[GameManager] No GameUIManager found in the scene.");
            }

            // Must run before anything below reads gameUIManager's owned
            // panels/managers (e.g. gameUIManager.GameLogRouter just below) —
            // Unity does not guarantee GameUIManager.Awake() has already run
            // by the time GameManager.Awake() calls this method.
            // Null-forgiving: gameUIManager is a non-null invariant of this
            // component; a missing one is a scene-authoring error, already
            // reported above, and every use below dereferences it unguarded.
            gameUIManager!.ResolveOwnedReferences();

            // Was double-wired with UI_MutationManager's own separate
            // [SerializeField] pointing at the identical scene object (same
            // bug shape as the old phaseProgressTracker duplication). Each
            // side now resolves its own copy independently — UI_MutationManager
            // resolves its own in its own Awake(), since it needs the value
            // synchronously there and can't rely on this method's ordering.
            mutationManager = FindAnyObjectByType<MutationManager>(FindObjectsInactive.Include);
            if (mutationManager == null)
            {
                Debug.LogError("[GameManager] No MutationManager found in the scene.");
            }

            // Must run before GameTransitionService/GameStartService below,
            // which each capture mycovariantDraftController by value in their
            // constructors — unlike a lazily-read property, a constructor
            // argument is captured once and never re-read, so an unresolved
            // value here would be permanently baked into both services.
            mycovariantDraftController = FindAnyObjectByType<MycovariantDraftController>(FindObjectsInactive.Include);
            if (mycovariantDraftController == null)
            {
                Debug.LogError("[GameManager] No MycovariantDraftController found in the scene.");
            }

            // Same reasoning as mycovariantDraftController above: HotseatTurnManager
            // below captures this by value in its constructor.
            hotseatTurnPrompt = FindAnyObjectByType<UI_HotseatTurnPrompt>(FindObjectsInactive.Include);
            if (hotseatTurnPrompt == null)
            {
                Debug.LogError("[GameManager] No UI_HotseatTurnPrompt found in the scene.");
            }

            soundEffectService = new SoundEffectService(gameObject);
            pauseMenuService = new PauseMenuService(
                gameObject,
                gameUIManager,
                CanOpenPauseMenu,
                TryCancelActiveSelection,
                () => gameUIManager?.MutationUIManager?.ForceCloseTreePanel(),
                ReturnToMainMenu,
                RestartCurrentLevel,
                QuitGame,
                SkipToNextTrack,
                ResetDismissedTutorialTips,
                GetCurrentGameplayTrackName,
                GetNextGameplayTrackName,
                GetGameplayTimeScale);
            pauseMenuService.Initialize();
            selectionPromptService = new SelectionPromptService(
                SelectionPromptPanel,
                SelectionPromptText,
                selectionPromptCancelButton,
                selectionPromptCancelButtonText);
            gameTransitionService = new GameTransitionService(
                gameUIManager,
                modeSelectPanel,
                startGamePanel,
                () => Board,
                () => backgroundMusicService?.StopGameplayMusic(),
                UnsubscribeFromPlayerMutationEvents,
                currentBoard =>
                {
                    GameRulesEventSubscriber.UnsubscribeAll(currentBoard);
                    GameUIEventSubscriber.Unsubscribe(currentBoard, gameUIManager);
                    endgamePlayerStatisticsTracker?.Detach();
                    var observer = gameUIManager?.GameLogRouter;
                    if (observer != null)
                    {
                        AnalyticsEventSubscriber.Unsubscribe(currentBoard, observer);
                    }
                },
                StopAllCoroutines,
                mycovariantDraftController,
                growthPhaseRunner,
                decayPhaseRunner,
                gridVisualizer,
                specialEventPresentationService,
                postGrowthVisualSequence,
                pauseMenuService,
                SaveCurrentRunForResume,
                ResetManagerStateForMainMenuReturn);
            gameStartService = new GameStartService(
                () => campaignController,
                gridVisualizer,
                gameUIManager,
                modeSelectPanel,
                startGamePanel,
                mycovariantDraftController,
                mode => CurrentGameMode = mode,
                () => CurrentGameMode,
                () => rng,
                () => testingModeEnabled,
                () => testingForcedAdaptationId,
                () => playerCount,
                () => currentLevelGameplaySeed,
                (width, height) =>
                {
                    boardWidth = width;
                    boardHeight = height;
                },
                (humanCount, humanMoldIndices) => SetHotseatConfig(humanCount, humanMoldIndices),
                playerCount => playerMoldAssignmentService?.ApplyConfiguredPlayerMoldAssignments(playerCount),
                seed => pendingGameplaySeed = seed,
                InitializeGame,
                InitializeRestoredGame,
                StopAllCoroutines,
                () =>
                {
                    gameTransitionService?.ResetRuntimeStateForGameTransition();
                    ResetManagerStateForMainMenuReturn();
                    gridVisualizer?.ClearAllHighlights();
                    gridVisualizer?.ClearHoverEffect();
                    gameTransitionService?.ShowStartGamePanel();
                });
            playerPerspectiveService = new PlayerPerspectiveService(gameUIManager);
            playerMoldAssignmentService = new PlayerMoldAssignmentService(
                gridVisualizer,
                () => configuredHumanPlayerCount,
                () => configuredHumanMoldIndices);
            backgroundMusicService = new BackgroundMusicService(this, transform, () => !hasApplicationFocus);
            // Configure both gameplay and title music
            backgroundMusicService.ConfigureTitleTrack(titleTrackClip, titleTrackVolume, titleTrackMixerGroup);
            backgroundMusicService.ConfigureVictoryTrack(campaignVictoryTrackClip, campaignVictoryTrackVolume, campaignVictoryTrackMixerGroup);
            ConfigureBackgroundMusicService();

            playerInitializer = new PlayerInitializer(
                gridVisualizer,
                gameUIManager,
                () => configuredHumanPlayerCount,
                () => CurrentGameMode,
                () => campaignController?.CurrentBoardPreset,
                () => campaignController?.CurrentResolvedAiStrategyNames,
                () => configuredHumanMoldIndices,
                () => testingForcedStartingAdaptationIds,
                () => currentLevelGameplaySeed,
                () => campaignController?.CurrentStartDifficulty ?? CampaignDifficulty.Training);
            hotseatTurnManager = new HotseatTurnManager(
                gameUIManager,
                hotseatTurnPrompt,
                humanPlayers,
                () => humanPlayer,
                () => isFastForwarding,
                OnAllHumansFinishedMutationTurn);
            fastForwardService = new FastForwardService(this, () => isFastForwarding, v => isFastForwarding = v, () => endgameService.GameEnded);
            fastForwardService.SetProgressCallbacks(
                progress =>
                {
                    gameUIManager.LoadingScreen?.FadeOut();
                    gameUIManager.PhaseBanner?.ShowPersistent(progress);
                },
                () =>
                {
                    gameUIManager.PhaseBanner?.HideImmediate();
                    gameUIManager.LoadingScreen?.FadeOut();
                });
            postGrowthVisualSequence = new PostGrowthVisualSequence(this, gridVisualizer, () => isFastForwarding || IsFastRoundPresentationMode, StartDecayPhase);
            endgamePlayerStatisticsTracker = new EndgamePlayerStatisticsTracker();
            gameUIManager.GameLogRouter.SetEndgamePlayerStatisticsTracker(endgamePlayerStatisticsTracker);
            endgameService = new EndgameService(
                gameUIManager,
                () => Board,
                () => humanPlayer,
                () => CurrentGameMode,
                () => campaignController,
                () => campaignProgression,
                () => endgamePlayerStatisticsTracker.CreateSnapshot(Board?.Players ?? players),
                () => FirstUpgradeRounds,
                () => testingModeEnabled,
                () => testingForcedGameResult,
                () => testingForceMoldinessRewards,
                () => testingForcedMoldinessRewardId);
            welcomeCoachmark = new NewPlayerWelcomeCoachmark(ResolveRootUiCanvas, () => ShouldForceFirstGameExperience);
            welcomeCoachmark.ClosedByPlayer += () => gameUIManager?.MutationUIManager?.TryShowSpendMutationPointsCoachmark();
            mutationPointService = new MutationPointService(
                gameUIManager,
                () => Board,
                () => mutationManager,
                () => rng,
                () => currentLevelGameplaySeed,
                () => isFastForwarding,
                () => testingModeEnabled,
                () => fastForwardRounds,
                StartGrowthPhase);
            specialEventPresentationService = new SpecialEventPresentationService(
                () => gameUIManager,
                () => gridVisualizer,
                () => humanPlayer,
                () => isFastForwarding || IsFastRoundPresentationMode);
        }

        #endregion

        #region Initialization

        // PUBLIC API to start modes (called by future UI panels)
        public void StartHotseatGame(int numberOfPlayers)
        {
            gameStartService?.StartHotseatGame(numberOfPlayers);
        }

        public void StartCampaignNew(int humanMoldIndex = 0, CampaignDifficulty startDifficulty = CampaignDifficulty.Training, int? startLevelIndex = null)
        {
            gameStartService?.StartCampaignNew(humanMoldIndex, startDifficulty, startLevelIndex);
        }

        public void StartCampaignResume()
        {
            gameStartService?.StartCampaignResume();
        }

        public void StartHotseatResume()
        {
            gameStartService?.StartHotseatResume();
        }

        public void RestartCurrentLevel()
        {
            AbortActiveSelection();
            gameStartService?.RestartCurrentLevel();
        }

        public void ShowPendingCampaignMoldinessRewardFromMainMenu()
        {
            gameStartService?.ShowPendingCampaignMoldinessRewardFromMainMenu();
        }

        // Accessor for external panels
        public bool HasCampaignSave() => gameStartService != null && gameStartService.HasCampaignSave();
        public bool HasSoloSave() => gameStartService != null && gameStartService.HasSoloSave();
        public bool HasResumableCampaignSave() => gameStartService != null && gameStartService.HasResumableCampaignSave();

        public void ResetDismissedTutorialTips()
        {
            NewPlayerTooltipCatalog.ResetAllSeenFlags();
        }
        public bool IsCampaignAwaitingAdaptationSelection() =>
            gameStartService != null && gameStartService.IsCampaignAwaitingAdaptationSelection();
        public bool HasPendingCampaignMoldinessUnlockOnSavedRun()
        {
            return gameStartService != null && gameStartService.HasPendingCampaignMoldinessUnlockOnSavedRun();
        }

        public bool ResetCampaignMoldinessProgression()
        {
            return campaignController != null && campaignController.ResetMoldinessProgression();
        }

        private IReadOnlyCollection<int> ResolveBoardBlockedTileIds(int width, int height)
        {
            return gridVisualizer?.ActiveBoardMedium?.GetBlockedTileIdsForSize(width, height) ?? Array.Empty<int>();
        }

        public bool TryStartCampaignAdaptationDraft(Action onSelectionComplete)
        {
            return gameStartService != null && gameStartService.TryStartCampaignAdaptationDraft(onSelectionComplete);
        }

        public void InitializeGame(int numberOfPlayers)
        {
            if (!PrepareGameplayInitialization(numberOfPlayers, "Seeding the colony…"))
            {
                return;
            }

            var ui = gameUIManager;

            Board = new GameBoard(boardWidth, boardHeight, playerCount, ResolveBoardBlockedTileIds(boardWidth, boardHeight));
            ui.SetBoard(Board); // expose board to UI components via façade
            rng = new System.Random(ResolveGameplaySeedForNewSession());
            postGrowthVisualSequence.Register(Board); // board post-growth events

            GameRulesEventSubscriber.SubscribeAll(Board, players, rng, ui.GameLogRouter);
            GameUIEventSubscriber.Subscribe(Board, ui, specialEventPresentationService);
            AnalyticsEventSubscriber.Subscribe(Board, ui.GameLogRouter);

            playerMoldAssignmentService?.ApplyConfiguredPlayerMoldAssignments(playerCount);

            playerInitializer.InitializePlayers(Board, players, humanPlayers, out humanPlayer, playerCount);
            ApplyCampaignAdaptations();
            SubscribeToPlayerMutationEvents();

            persistentPoolManager = new MycovariantPoolManager();
            persistentPoolManager.InitializePool(GetInitialMycovariantPool(), rng);

            mutationManager.ResetMutationPoints(players);
            initialMutationPointsAssigned = true;

            gridVisualizer.Initialize(Board);
            PlaceStartingSpores();
            endgamePlayerStatisticsTracker.Attach(Board);
            gridVisualizer.RenderBoard(Board);
            playerPerspectiveService?.InitializeGameplayPerspective(humanPlayer, Board, players, gridVisualizer);

            // Ensure any title/menu music is stopped when starting gameplay music.
            backgroundMusicService?.StopTitleMusic();
            backgroundMusicService?.StartGameplayMusic();
            StartCoroutine(PlayStartingSporeIntroAndContinue());

            gameUIManager.LeftSidebar?.gameObject.SetActive(true);
            gameUIManager.RightSidebar?.gameObject.SetActive(true);
            gameUIManager.MutationUIManager.gameObject.SetActive(true);
            pauseMenuService?.SetGameplayVisibility(true);
            mycovariantDraftController?.gameObject.SetActive(false);
            cameraCenterer?.CaptureInitialFraming();
            InitGameLogs();

            gameUIManager.PhaseProgressTracker?.ResetTracker();
            UpdatePhaseProgressTrackerLabel();
            gameUIManager.PhaseProgressTracker?.HighlightMutationPhase();

            if (cameraCenterer != null)
            {
                cameraCenterer.CenterCameraInstant();
                cameraCenterer.CaptureInitialFraming();
            }

            // Magnifier control
            MagnifyingGlassFollowMouse.gameStarted = true; // ensure enabled for all modes
            if (magnifyingGlass != null)
            {
                magnifyingGlass.ApplyBoardSizeGate(Board.Width, Board.Height);
            }
        }

        public void InitializeRestoredGame(RoundStartRuntimeSnapshot snapshot, RandomStateSnapshot? randomState, int gameplaySeed)
        {
            if (snapshot == null)
            {
                Debug.LogError("[GameManager] Cannot restore game: snapshot is missing.");
                return;
            }

            if (!PrepareGameplayInitialization(snapshot.Players?.Count ?? 0, "Reloading autosave…"))
            {
                return;
            }

            currentLevelGameplaySeed = gameplaySeed;
            pendingGameplaySeed = null;

            var restored = RoundStartRuntimeSnapshotFactory.Restore(
                snapshot,
                ResolveMutationStrategyFromSnapshot,
                MycovariantRepository.All);

            Board = restored.Board;
            persistentPoolManager = restored.MycovariantPoolManager ?? new MycovariantPoolManager();
            gameUIManager.SetBoard(Board);
            rng = randomState != null
                ? RandomStateSerialization.Restore(randomState)
                : new System.Random(gameplaySeed);
            postGrowthVisualSequence.Register(Board);

            players.Clear();
            players.AddRange(Board.Players.OrderBy(player => player.PlayerId));
            humanPlayers.Clear();
            humanPlayers.AddRange(players.Where(player => player.PlayerType == PlayerTypeEnum.Human).OrderBy(player => player.PlayerId));
            if (humanPlayers.Count == 0)
            {
                Debug.LogError("[GameManager] Cannot restore game: no human player was found in the snapshot.");
                gameUIManager.LoadingScreen?.FadeOut();
                return;
            }

            humanPlayer = humanPlayers[0];

            GameRulesEventSubscriber.SubscribeAll(Board, players, rng, gameUIManager.GameLogRouter);
            GameUIEventSubscriber.Subscribe(Board, gameUIManager, specialEventPresentationService);
            AnalyticsEventSubscriber.Subscribe(Board, gameUIManager.GameLogRouter);

            playerMoldAssignmentService?.ApplyConfiguredPlayerMoldAssignments(playerCount);
            AssignPlayerIconsToUiBinder(players);
            SubscribeToPlayerMutationEvents();

            initialMutationPointsAssigned = true;
            skipMutationPointAssignmentForRoundStart = true;

            gridVisualizer.Initialize(Board);
            endgamePlayerStatisticsTracker.Attach(Board);
            gridVisualizer.RenderBoard(Board, suppressAnimations: true);
            playerPerspectiveService?.InitializeGameplayPerspective(humanPlayer, Board, players, gridVisualizer);

            backgroundMusicService?.StopTitleMusic();
            backgroundMusicService?.StartGameplayMusic();

            gameUIManager.LeftSidebar?.gameObject.SetActive(true);
            gameUIManager.RightSidebar?.gameObject.SetActive(true);
            gameUIManager.MutationUIManager.gameObject.SetActive(true);
            pauseMenuService?.SetGameplayVisibility(true);
            mycovariantDraftController?.gameObject.SetActive(false);
            cameraCenterer?.CaptureInitialFraming();
            InitGameLogs();

            gameUIManager.PhaseProgressTracker?.ResetTracker();
            UpdatePhaseProgressTrackerLabel();
            gameUIManager.PhaseProgressTracker?.HighlightMutationPhase();
            ConfigureDraftHistoryUi();
            gameUIManager.RightSidebar?.SetGridVisualizer(gridVisualizer);
            gameUIManager.RightSidebar?.InitializePlayerSummaries(players);
            gameUIManager.RightSidebar?.SetPerspectivePlayer(humanPlayer);
            gameUIManager.RightSidebar?.SetRoundAndOccupancy(Board.CurrentRound, Board.GetOccupiedTileRatio() * 100f);
            gameUIManager.MoldProfileRoot?.RefreshRandomDecayChance();

            if (cameraCenterer != null)
            {
                cameraCenterer.CenterCameraInstant();
                cameraCenterer.CaptureInitialFraming();
            }

            MagnifyingGlassFollowMouse.gameStarted = true;
            if (magnifyingGlass != null)
            {
                magnifyingGlass.ApplyBoardSizeGate(Board.Width, Board.Height);
            }

            StartCoroutine(PlayRestoredGameIntroAndContinue());
        }

        private void InitGameLogs()
        {
            if (gameUIManager.GameLogManager != null && gameUIManager.GameLogPanel != null)
            {
                gameUIManager.GameLogManager.Initialize(Board);
                gameUIManager.GameLogPanel.Initialize(gameUIManager.GameLogManager);
            }
            if (gameUIManager.GlobalGameLogManager != null && gameUIManager.GlobalGameLogPanel != null)
            {
                gameUIManager.GlobalGameLogManager.Initialize(Board);
                gameUIManager.GlobalGameLogPanel.Initialize(gameUIManager.GlobalGameLogManager);
            }
        }

        private void AssignPlayerIconsToUiBinder(IEnumerable<Player> playersToBind)
        {
            if (gameUIManager?.PlayerUIBinder == null || gridVisualizer == null || playersToBind == null)
            {
                return;
            }

            gameUIManager.PlayerUIBinder.ClearIcons();

            foreach (var player in playersToBind)
            {
                var icon = gridVisualizer.GetMoldIconTileForPlayer(player.PlayerId)?.sprite;
                if (icon != null)
                {
                    gameUIManager.PlayerUIBinder.AssignIcon(player, icon);
                }
            }
        }

        private void SubscribeToPlayerMutationEvents()
        {
            foreach (var p in Board.Players)
            {
                p.MutationsChanged += OnPlayerMutationsChanged;
            }
        }

        private void UnsubscribeFromPlayerMutationEvents()
        {
            foreach (var p in players)
            {
                p.MutationsChanged -= OnPlayerMutationsChanged;
            }
        }

        private void ApplyCampaignAdaptations()
        {
            if (CurrentGameMode != GameMode.Campaign || campaignController == null || humanPlayer == null)
            {
                return;
            }

            foreach (var adaptation in campaignController.GetSelectedAdaptations())
            {
                humanPlayer.TryAddAdaptation(adaptation);
            }
        }

        private List<Mycovariant> GetInitialMycovariantPool()
        {
            var allMycovariants = MycovariantRepository.All.ToList();
            if (CurrentGameMode != GameMode.Campaign || campaignController == null)
            {
                return allMycovariants;
            }

            int? forcedMycovariantId = testingModeEnabled ? TestingMycovariantIdOrNull : null;
            return campaignController.GetEligibleMycovariantsForCampaignDraft(allMycovariants, forcedMycovariantId);
        }

        private void OnPlayerMutationsChanged(Player p)
        {
            if (p == humanPlayer && !isFastForwarding)
            {
                gameUIManager.MoldProfileRoot?.Refresh();
            }
        }

        #endregion

        #region Phase Control

        private void PlaceStartingSpores()
        {
            var edgeOffsets = players
                .Select(player => player.MutationStrategy is ParameterizedSpendingStrategy parameterized ? parameterized.StartingSporeEdgeOffset : 0)
                .ToArray();
            quarantineRotPlan = null;
            if (CurrentGameMode == GameMode.Campaign
                && campaignController?.CurrentRotLayout == RotLayoutKind.QuarantineCorridor)
            {
                quarantineRotPlan = QuarantineRotLayout.Build(Board, players.Count);
                Board.ConfigureRot(RotBalance.AdjacentDeathChance);
                foreach (int tileId in quarantineRotPlan.RotTileIds)
                    if (!Board.TryPlaceRot(tileId))
                        throw new InvalidOperationException($"Quarantine rot tile {tileId} overlaps starting board state.");
                // Authored encounter slots supersede strategy-specific edge offsets.
                Array.Clear(edgeOffsets, 0, edgeOffsets.Length);
            }
            if (CurrentGameMode == GameMode.Campaign
                && campaignController?.CurrentRotLayout == RotLayoutKind.CentralIsland)
                CentralRotLayout.Place(Board);
            var (campaignPreferredPositions, ignoreMinimumPlayableEdgeDistancePlayerIds) = GetCampaignPreferredStartingPositions();
            StartingSporeUtility.PlaceStartingSpores(
                Board,
                players,
                rng,
                edgeOffsets: edgeOffsets,
                preferredPositionsByPlayerId: campaignPreferredPositions,
                enforceMinimumPlayableEdgeDistanceForPreferredPositions: true,
                ignoreMinimumPlayableEdgeDistancePlayerIds: ignoreMinimumPlayableEdgeDistancePlayerIds);
            if (quarantineRotPlan != null)
                QuarantineRotLayout.ValidateEffectiveStartingPositions(Board, quarantineRotPlan);
            // Authored level option; only seed new games, never checkpoint restores.
            if (CurrentGameMode == GameMode.Campaign
                && campaignController?.CurrentRotLayout == RotLayoutKind.IntroductoryTongue)
            {
                Board.ConfigureRot(FungusToast.Core.Config.RotBalance.AdjacentDeathChance);
                RotPlacementUtility.PlaceIntroductoryPatch(Board);
            }

            if (ShouldPlaceStartingNutrientPatches())
            {
                NutrientPatchPlacementUtility.PlaceStartingNutrientPatches(
                    Board,
                    players,
                    rng,
                    gameUIManager.GameLogRouter,
                    GetAllowedCampaignNutrientPatchTypes(),
                    excludedTileIds: quarantineRotPlan != null ? new HashSet<int>(quarantineRotPlan.CorridorTileIds) : null);
            }

            int round = Board.CurrentRound;
            float occ = Board.GetOccupiedTileRatio() *100f;
            gameUIManager.RightSidebar.SetRoundAndOccupancy(round, occ);
        }

        private (IReadOnlyDictionary<int, (int x, int y)>? preferredPositionsByPlayerId, ISet<int>? ignoreMinimumPlayableEdgeDistancePlayerIds) GetCampaignPreferredStartingPositions()
        {
            if (CurrentGameMode != GameMode.Campaign || humanPlayers.Count != 1)
            {
                return (null, null);
            }

            var authoredPlan = quarantineRotPlan;
            if (authoredPlan != null)
            {
                var orderedPlayers = players.OrderBy(player => player.PlayerType == PlayerTypeEnum.Human ? 0 : 1)
                    .ThenBy(player => player.PlayerId).ToList();
                var authored = orderedPlayers.Select((player, slot) =>
                        (player.PlayerId, Position: authoredPlan.StartingPositions[slot]))
                    .ToDictionary(entry => entry.PlayerId, entry => entry.Position);
                // The plan independently validates silhouette, rot, and inter-player clearance.
                return (authored, new HashSet<int>(authored.Keys));
            }
            var preset = campaignController?.CurrentBoardPreset;
            if (preset?.humanStartingCoordinatePool != null && preset.humanStartingCoordinatePool.Count > 0)
            {
                int selectedIndex = rng.Next(preset.humanStartingCoordinatePool.Count);
                var fallbackCoordinate = preset.humanStartingCoordinatePool[selectedIndex];
                int humanPlayerId = humanPlayers[0].PlayerId;
                return (
                    new Dictionary<int, (int x, int y)>
                    {
                        [humanPlayerId] = (fallbackCoordinate.x, fallbackCoordinate.y)
                    },
                    new HashSet<int> { humanPlayerId });
            }

            if (preset != null
                && CampaignBoardStartingPositionCatalog.TryGetMetadata(
                    campaignController?.CurrentRotLayout == RotLayoutKind.CentralIsland ? "Campaign7" : preset.presetId,
                    players.Count, out var metadata))
            {
                var preferredCoordinates = CampaignStartingPositionDifficultyResolver.GetAllowedStartingPositions(
                    metadata,
                    campaignController?.CurrentStartDifficulty ?? CampaignDifficulty.Training);

                if (preferredCoordinates.Count > 0)
                {
                    var selectedCoordinate = preferredCoordinates[rng.Next(preferredCoordinates.Count)];
                    return (
                        new Dictionary<int, (int x, int y)>
                        {
                            [humanPlayers[0].PlayerId] = selectedCoordinate
                        },
                        null);
                }
            }

            return (null, null);
        }

        private bool ShouldPlaceStartingNutrientPatches()
        {
            if (CurrentGameMode != GameMode.Campaign)
            {
                return true;
            }

            return campaignController?.CurrentNutrientPatchesEnabled ?? true;
        }

        private IReadOnlyCollection<NutrientPatchType>? GetAllowedCampaignNutrientPatchTypes()
        {
            if (CurrentGameMode != GameMode.Campaign)
            {
                return null;
            }

            return campaignController?.CurrentAllowedNutrientPatchTypes;
        }

        public void StartGrowthPhase()
        {
            bool suppressIntroFeedback = isFastForwarding || ConsumeSuppressedPhaseIntroFeedback();
            gameUIManager.MutationUIManager.SetSpendPointsButtonInteractable(false);
            gameUIManager.GameLogRouter?.OnPhaseStart("Growth");
            gameUIManager.GameLogManager?.OnLogSegmentStart("GrowthPhase");
            growthPhaseRunner.Initialize(Board, Board.Players, gridVisualizer);
            gridVisualizer.ClearNewlyGrownFlagsForNextGrowthPhase();
            if (!suppressIntroFeedback)
            {
                soundEffectService?.PlayOneShot(growthPhaseStartClip, growthPhaseStartVolume);
                gameUIManager.PhaseBanner.ShowRoutinePhase("Growth");
            }
            gameUIManager.PhaseProgressTracker?.AdvanceToNextGrowthCycle(Board.CurrentGrowthCycle);
            StartCoroutine(BeginGrowthPhaseAfterPreGrowthEffects());
        }

        private IEnumerator BeginGrowthPhaseAfterPreGrowthEffects()
        {
            var chitinFortificationTileIds = new List<int>();
            var necroticClearanceTileIds = new List<int>();
            var conduitProjections = new List<GameBoard.ConduitProjectionEventArgs>();

            void BufferPreGrowthResistanceAnimation(int playerId, GrowthSource source, IReadOnlyList<int> tileIds)
            {
                if (source != GrowthSource.ChitinFortification || tileIds == null || tileIds.Count == 0)
                {
                    return;
                }

                foreach (var tileId in tileIds)
                {
                    if (!chitinFortificationTileIds.Contains(tileId))
                    {
                        chitinFortificationTileIds.Add(tileId);
                    }
                }
            }

            void BufferConduitProjection(GameBoard.ConduitProjectionEventArgs e)
            {
                if (e == null || e.AffectedTileIds == null || e.AffectedTileIds.Count == 0)
                {
                    return;
                }

                conduitProjections.Add(e);
            }

            void BufferNecroticClearanceAnimation(int playerId, IReadOnlyList<int> tileIds)
            {
                if (tileIds == null || tileIds.Count == 0)
                {
                    return;
                }

                foreach (int tileId in tileIds)
                {
                    if (!necroticClearanceTileIds.Contains(tileId))
                    {
                        necroticClearanceTileIds.Add(tileId);
                    }
                }
            }

            Board.ResistanceAppliedBatch += BufferPreGrowthResistanceAnimation;
            Board.NecroticClearanceBatch += BufferNecroticClearanceAnimation;
            Board.ConduitProjection += BufferConduitProjection;
            try
            {
                Board.OnPreGrowthPhase();
            }
            finally
            {
                Board.ResistanceAppliedBatch -= BufferPreGrowthResistanceAnimation;
                Board.NecroticClearanceBatch -= BufferNecroticClearanceAnimation;
                Board.ConduitProjection -= BufferConduitProjection;
            }

            if (!(isFastForwarding || IsFastRoundPresentationMode)
                && (chitinFortificationTileIds.Count > 0 || necroticClearanceTileIds.Count > 0 || conduitProjections.Count > 0))
            {
                if (chitinFortificationTileIds.Count > 0)
                {
                    gridVisualizer.DeferResistanceOverlayReveal(chitinFortificationTileIds);
                }

                if (conduitProjections.Count > 0)
                {
                    gridVisualizer.RegisterPreAnimationHiddenPreviewTiles(
                        conduitProjections
                            .SelectMany(projection => projection.AffectedTileIds)
                            .Where(tileId => tileId >= 0)
                            .Distinct());
                }

                gridVisualizer.RenderBoard(Board, suppressAnimations: true);

                // This visual deliberately runs outside WaitForAllAnimations so it never delays Growth Phase.
                gridVisualizer.PlayNecroticClearanceShrinkAsync(necroticClearanceTileIds);

                if (chitinFortificationTileIds.Count > 0)
                {
                    gridVisualizer.PlayResistancePulseBatchScaled(chitinFortificationTileIds, 0.5f);
                    yield return gridVisualizer.WaitForAllAnimations();
                }

                for (int i = 0; i < conduitProjections.Count; i++)
                {
                    StartCoroutine(gridVisualizer.PlayConduitProjectionPresentation(conduitProjections[i]));

                    if (i < conduitProjections.Count - 1)
                    {
                        yield return new WaitForSeconds(UIEffectConstants.ConduitProjectionParallelStaggerSeconds);
                    }
                }

                yield return gridVisualizer.WaitForAllAnimations();
            }

            growthPhaseRunner.StartGrowthPhase();
        }

        public void StartDecayPhase()
        {
            if (gameEnded)
            {
                return;
            }

            bool suppressIntroFeedback = isFastForwarding || ConsumeSuppressedPhaseIntroFeedback();
            gameUIManager.GameLogRouter?.OnPhaseStart("Decay");
            gameUIManager.GameLogManager?.OnLogSegmentStart("DecayPhase");
            decayPhaseRunner.Initialize(Board, Board.Players, gridVisualizer);
            if (!suppressIntroFeedback)
            {
                soundEffectService?.PlayOneShot(decayPhaseStartClip, decayPhaseStartVolume);
                gameUIManager.PhaseBanner.ShowRoutinePhase("Decay");
            }
            gameUIManager.PhaseProgressTracker?.HighlightDecayPhase();
            decayPhaseRunner.StartDecayPhase(
                growthPhaseRunner.FailedGrowthsByPlayerId,
                rng,
                gameUIManager.GameLogRouter,
                specialEventPresentationService);
        }

        public void OnRoundComplete()
        {
            if (gameEnded)
            {
                return;
            }
            gameUIManager.GameLogRouter?.OnRoundComplete(Board.CurrentRound, Board);
            foreach (var p in Board.Players)
            {
                p.TickDownActiveSurges();
            }
            Board.SynchronizeChemobeaconsWithSurges(Board.Players);
            CheckForEndgameCondition();
            if (endgameService.GameEnded)
            {
                return;
            }
            Board.IncrementRound();
            int round = Board.CurrentRound;
            float occ = Board.GetOccupiedTileRatio() *100f;
            gameUIManager.RightSidebar.SetRoundAndOccupancy(round, occ);
            if (HasQueuedDraftPhaseForCurrentRound())
            {
                StartCoroutine(DelayedStartDraft());
                return;
            }
            StartNextRound();
            gameUIManager.RightSidebar.SetRoundAndOccupancy(round, occ);
            gameUIManager.MoldProfileRoot?.RefreshRandomDecayChance();
            TrackFirstUpgradeRounds();
        }

        private void TrackFirstUpgradeRounds()
        {
            foreach (var player in Board.Players)
            {
                foreach (var pm in player.PlayerMutations.Values)
                {
                    if (!pm.FirstUpgradeRound.HasValue)
                    {
                        continue;
                    }
                    var key = (player.PlayerId, pm.MutationId);
                    if (!FirstUpgradeRounds.ContainsKey(key))
                    {
                        FirstUpgradeRounds[key] = new List<int>();
                    }
                    FirstUpgradeRounds[key].Add(pm.FirstUpgradeRound.Value);
                }
            }
        }

        public void StartNextRound()
        {
            if (gameEnded)
            {
                return;
            }

            // Safety net: if a transition bug ever leaves opening points at zero,
            // reseed round-1 mutation points so the game can always progress.
            if (Board != null
                && Board.CurrentRound == 1
                && Board.Players.Count > 0
                && Board.Players.All(p => p.MutationPoints <= 0))
            {
                Debug.LogWarning("[GameManager] Round 1 started with zero mutation points for all players. Reapplying starting mutation points.");
                mutationManager.ResetMutationPoints(Board.Players);
            }

            var board = Board!;
            var ui = gameUIManager;
            if (ui == null)
            {
                Debug.LogError("[GameManager] Cannot start mutation phase: GameUIManager reference is missing.");
                return;
            }

            Player? activeHuman = null;
            if (humanPlayers.Count > 0)
            {
                activeHuman = humanPlayers[0];
                SetActiveHumanPlayer(activeHuman);
            }

            ui.GameLogRouter?.OnRoundStart(board.CurrentRound);
            ui.GameLogManager?.OnLogSegmentStart("MutationPhaseStart");

            bool shouldAssignMutationPoints = !skipMutationPointAssignmentForRoundStart
                && !(board.CurrentRound == 1 && initialMutationPointsAssigned);
            skipMutationPointAssignmentForRoundStart = false;

            if (shouldAssignMutationPoints)
            {
                AssignMutationPoints();
            }
            else
            {
                board.OnMutationPhaseStart();
            }

            PersistRoundStartAutosave();

            if (activeHuman != null)
            {
                ui.GameLogManager?.EmitPendingSegmentSummariesFor(activeHuman.PlayerId);
            }

            // Armed before the Spend Points button is revealed so that coachmark defers to this one.
            if (humanPlayers.Count > 0
                && welcomeCoachmark.TryArm(board.CurrentRound, humanPlayers.Count, isFastForwarding))
            {
                StartCoroutine(ShowWelcomeCoachmarkAfterDelay());
            }

            hotseatTurnManager.BeginHumanMutationPhase();

            // Fail-safe: campaign continuation can traverse custom UI steps; ensure mutation controls are re-armed.
            if (activeHuman != null)
            {
                ui.MutationUIManager?.SetSpendPointsButtonVisible(true);
                ui.MutationUIManager?.RefreshSpendPointsButtonUI();
                ui.MutationUIManager?.SetSpendPointsButtonInteractable(activeHuman.MutationPoints > 0);
            }

            ui.RightSidebar?.UpdatePlayerSummaries(board.Players);
            if (humanPlayers.Count > 0)
            {
                ui.RightSidebar?.TryShowScoreboardWinConditionCoachmark(board.CurrentRound);
                ui.RightSidebar?.TryShowInspectPlayersCoachmark(board.CurrentRound);
                ui.PauseMenuPanel?.TryShowPaceCoachmark(board.CurrentRound);
                ui.MoldProfileRoot?.TryShowAdaptationCoachmark(board.CurrentRound);
            }
            ui.MoldProfileRoot?.RefreshRandomDecayChance();
            // Surges ticked down at the end of the previous round without a mutation event.
            ui.MoldProfileRoot?.RefreshActiveSurges();
            ui.GameLogRouter?.OnPhaseStart("Mutation");
            bool suppressIntroFeedback = isFastForwarding || ConsumeSuppressedPhaseIntroFeedback();
            if (!suppressIntroFeedback)
            {
                soundEffectService?.PlayOneShot(mutationPhaseStartClip, mutationPhaseStartVolume);
                gameUIManager.PhaseBanner.ShowRoutinePhase("Mutation");
            }
            if (specialEventPresentationService != null && specialEventPresentationService.HasPendingImmediateEvents)
            {
                StartCoroutine(specialEventPresentationService.PresentPendingImmediate());
            }
            UpdatePhaseProgressTrackerLabel();
            gameUIManager.PhaseProgressTracker?.HighlightMutationPhase();
        }

        #endregion

        #region Hotseat Callbacks

        public void OnHumanMutationTurnFinished(Player player)
        {
            hotseatTurnManager.HandleHumanTurnFinished(player);
        }

        private void OnAllHumansFinishedMutationTurn()
        {
            SpendAllMutationPointsForAIPlayers();
        }

        #endregion

        #region Endgame / Countdown

        private void CheckForEndgameCondition()
        {
            bool wasGameEnded = gameEnded;
            endgameService.CheckForEndgameCondition();
            // Sync local flag for backward compatibility with existing checks
            gameEnded = endgameService.GameEnded;
            if (!wasGameEnded && gameEnded)
            {
                ClearInProgressSaveAfterGameEnded();
            }
        }

        private void EndGame()
        {
            bool wasGameEnded = gameEnded;
            endgameService.EndGame();
            gameEnded = endgameService.GameEnded;
            if (!wasGameEnded && gameEnded)
            {
                ClearInProgressSaveAfterGameEnded();
            }
        }

        #endregion

        #region Mutation Points / AI

        private void AssignMutationPoints()
        {
            mutationPointService.AssignMutationPoints();
        }

        public void SpendAllMutationPointsForAIPlayers()
        {
            mutationPointService.SpendAllMutationPointsForAIPlayers();
        }

        #endregion

        #region Draft Phase

        private void UpdatePhaseProgressTrackerLabel()
        {
            gameUIManager.PhaseProgressTracker?.SetMutationPhaseLabel(isInDraftPhase ? "DRAFT" : "MUTATION");
        }

        private bool HasQueuedDraftPhaseForCurrentRound()
        {
            if (Board == null)
            {
                return false;
            }

            return Board.HasPendingHypervariationDrafts
                || (MycovariantGameBalance.MycovariantSelectionTriggerRounds.Contains(Board.CurrentRound)
                    && lastCompletedMycovariantDraftRound != Board.CurrentRound);
        }

        private bool TryStartQueuedDraftPhaseForCurrentRound()
        {
            if (Board == null)
            {
                return false;
            }

            while (Board.TryDequeuePendingHypervariationDraftPlayerId(out int playerId))
            {
                Player? draftPlayer = Board.Players.FirstOrDefault(player => player.PlayerId == playerId);
                if (draftPlayer == null)
                {
                    continue;
                }

                StartMycovariantDraftPhase(
                    customDraftOrder: new List<Player> { draftPlayer },
                    phaseBannerMessage: "Hypervariation Draft!",
                    draftTitle: "Hypervariation Draft",
                    draftBlurb: "Hypervariation destabilized the colony. The patch claimer drafts one mycovariant.",
                    draftStartMessage: $"Hypervariation draft triggered. Only {draftPlayer.PlayerName} drafts this round.",
                    humanTurnBannerText: "Your Hypervariation draft awaits!",
                    aiTurnBannerPrefix: "Hypervariation Drafting",
                    countsTowardRoundCompletion: false);
                return true;
            }

            if (MycovariantGameBalance.MycovariantSelectionTriggerRounds.Contains(Board.CurrentRound)
                && lastCompletedMycovariantDraftRound != Board.CurrentRound)
            {
                StartMycovariantDraftPhase();
                return true;
            }

            return false;
        }

        public void StartMycovariantDraftPhase()
        {
            StartMycovariantDraftPhase(null, null, null, null, null, null, null, true);
        }

        private void StartMycovariantDraftPhase(
            List<Player>? customDraftOrder,
            string? phaseBannerMessage,
            string? draftTitle,
            string? draftBlurb,
            string? draftStartMessage,
            string? humanTurnBannerText,
            string? aiTurnBannerPrefix,
            bool countsTowardRoundCompletion)
        {
            if (!isMycovariantDraftChainActive)
            {
                isMycovariantDraftChainActive = true;
                humanDraftedMycovariantThisDraftChain = false;
            }

            isInDraftPhase = true;
            activeDraftCountsTowardRoundCompletion = countsTowardRoundCompletion;
            ApplyGameplayTimeScale();
            RefreshRightSidebarTopStats();
            TooltipManager.Instance?.CancelAll();
            // Mark draft phase segment boundary so prior aggregation (e.g., decay phase) is queued
            gameUIManager.GameLogManager?.OnLogSegmentStart("DraftPhase");
            var order = customDraftOrder ?? (testingModeEnabled && testingModeForceHumanFirst
                ? Board.Players
                    .OrderBy(p => p.PlayerType == PlayerTypeEnum.Human ?0 :1)
                    .ThenBy(p => Board.GetAllCellsOwnedBy(p.PlayerId).Count(c => c.IsAlive))
                    .ToList()
                : MycovariantDraftManager.BuildDraftOrder(Board.Players, Board));
            if (customDraftOrder == null && testingModeEnabled && testingModeForceHumanFirst)
            {
                testingModeForceHumanFirst = false;
            }

            // Activate the controller before draft setup so layout/calculation work and any
            // first-turn coroutines run against an active MonoBehaviour.
            mycovariantDraftController.gameObject.SetActive(true);
            mycovariantDraftController.StartDraft(
                Board.Players,
                persistentPoolManager,
                order,
                rng,
                MycovariantGameBalance.MycovariantSelectionDraftSize,
                draftTitle,
                draftBlurb,
                draftStartMessage,
                humanTurnBannerText,
                aiTurnBannerPrefix);
            bool suppressIntroFeedback = isFastForwarding || ConsumeSuppressedPhaseIntroFeedback();
            if (!suppressIntroFeedback && countsTowardRoundCompletion && testingHasMycovariantOverride)
            {
                int? testingMycovariantOverride = TestingMycovariantIdOrNull;
                var tMyco = testingMycovariantOverride.HasValue
                    ? MycovariantRepository.All.FirstOrDefault(m => m.Id == testingMycovariantOverride.Value)
                    : null;
                var name = tMyco?.Name ?? "Unknown";
                soundEffectService?.PlayOneShot(draftPhaseStartClip, draftPhaseStartVolume);
                gameUIManager.PhaseBanner.Show($"Testing: {name}",2f);
                gameUIManager.GameLogRouter?.OnDraftPhaseStart(name);
            }
            else if (!suppressIntroFeedback)
            {
                soundEffectService?.PlayOneShot(draftPhaseStartClip, draftPhaseStartVolume);
                gameUIManager.PhaseBanner.Show(phaseBannerMessage ?? "Mycovariant Draft Phase!",2f);
                if (countsTowardRoundCompletion)
                {
                    gameUIManager.GameLogRouter?.OnDraftPhaseStart();
                }
            }
            gameUIManager.PhaseProgressTracker?.HighlightDraftPhase();
            gameUIManager.MutationUIManager.gameObject.SetActive(false);
            gameUIManager.LeftSidebar?.gameObject.SetActive(false);
        }

        public void OnMycovariantDraftComplete()
        {
            isInDraftPhase = false;
            ApplyGameplayTimeScale();
            if (activeDraftCountsTowardRoundCompletion)
            {
                lastCompletedMycovariantDraftRound = Board?.CurrentRound ?? -1;
            }
            activeDraftCountsTowardRoundCompletion = false;
            RefreshRightSidebarBoardState();
            TooltipManager.Instance?.CancelAll();
            gameUIManager.MutationUIManager.gameObject.SetActive(true);
            gameUIManager.RightSidebar?.gameObject.SetActive(true);
            gameUIManager.RightSidebar?.RefreshDraftHistoryAvailability();
            gameUIManager.LeftSidebar?.gameObject.SetActive(true);
            mycovariantDraftController.gameObject.SetActive(false);
            if (TryStartQueuedDraftPhaseForCurrentRound())
            {
                return;
            }

            gameUIManager.GameLogRouter?.DisableSilentMode();
            isMycovariantDraftChainActive = false;
            bool shouldResolveTropicLysis = ShouldResolveTropicLysisAfterDraftChain();
            humanDraftedMycovariantThisDraftChain = false;

            if (shouldResolveTropicLysis)
            {
                StartCoroutine(ResolvePostDraftEffectsThenAdvance());
                return;
            }

            if (testingModeEnabled)
            {
                StartNextRound();
            }
            else
            {
                StartCoroutine(DelayedStartNextRound());
            }
        }

        private IEnumerator DelayedStartNextRound()
        {
            yield return new WaitForSeconds(1f);
            StartNextRound();
        }

        private IEnumerator ShowWelcomeCoachmarkAfterDelay()
        {
            yield return new WaitForSecondsRealtime(WelcomeCoachmarkDelaySeconds);
            while (isRotIntroPendingOrVisible) yield return null;
            welcomeCoachmark?.ShowIfArmed();
        }

        /// <summary>Closes the welcome coachmark without chaining the Spend Points coachmark, because the player already found the button.</summary>
        public void AcknowledgeWelcomeCoachmark()
        {
            welcomeCoachmark?.Acknowledge();
        }

        private Canvas? ResolveRootUiCanvas()
        {
            Canvas? uiCanvas = gameUIManager != null ? gameUIManager.GetComponentInParent<Canvas>() : null;
            return uiCanvas != null ? uiCanvas.rootCanvas : null;
        }

        private IEnumerator DelayedStartDraft()
        {
            yield return new WaitForSeconds(2.5f);
            yield return StartCoroutine(fastForwardService.WaitForFadeInAnimationsToComplete(gridVisualizer));
            TryStartQueuedDraftPhaseForCurrentRound();
        }

        private IEnumerator StartImmediateTestingDraftAfterUiSettles()
        {
            // Mirror the working fast-forward timing: let gameplay UI finish its
            // first-frame layout/fade work before opening the modal draft overlay.
            yield return null;
            yield return new WaitForEndOfFrame();
            yield return StartCoroutine(fastForwardService.WaitForFadeInAnimationsToComplete(gridVisualizer));

            if (Board == null
                || !testingModeEnabled
                || !testingHasMycovariantOverride
                || testingSkipToEndgameAfterFastForward
                || fastForwardRounds > 0
                || isInDraftPhase)
            {
                yield break;
            }

            StartMycovariantDraftPhase();
        }

        public void ResolveMycovariantDraftPick(Player player, Mycovariant picked)
        {
            player.AddMycovariant(picked);
            if (player.PlayerType == PlayerTypeEnum.Human)
            {
                humanDraftedMycovariantThisDraftChain = true;
            }

            var pm = player.PlayerMycovariants.LastOrDefault(x => x.MycovariantId == picked.Id);
            if (pm != null)
            {
                pm.DraftedRound = Board?.CurrentRound ?? 0;
            }
            var board = Board;
            if (pm != null && picked.AutoMarkTriggered && board != null)
            {
                picked.ApplyEffect?.Invoke(pm, board, rng, gameUIManager.GameLogRouter);
            }
            gameUIManager.RightSidebar?.UpdatePlayerSummaries(players);
        }

        private bool ShouldResolveTropicLysisAfterDraftChain()
        {
            return Board != null
                && humanPlayer != null
                && humanDraftedMycovariantThisDraftChain
                && humanPlayer.HasAdaptation(AdaptationIds.TropicLysis);
        }

        private IEnumerator ResolvePostDraftEffectsThenAdvance()
        {
            var result = AdaptationEffectProcessor.TryResolveTropicLysisAfterDraft(
                humanPlayer,
                Board,
                gameUIManager.GameLogRouter);

            gameUIManager.GameLogRouter?.DisableSilentMode();
            gameUIManager.GameLogManager?.RecordVisibleTropicLysisEffect(
                humanPlayer != null ? humanPlayer.PlayerId : result.PlayerId,
                result.EnemyLivingCellsCleared,
                result.CorpsesCleared,
                result.ToxinsCleared);

            if (result.AnyCleared)
            {
                RefreshRightSidebarTopStats();
                gameUIManager.RightSidebar?.UpdatePlayerSummaries(players);

                if (gridVisualizer != null)
                {
                    yield return StartCoroutine(
                        gridVisualizer.PlayTropicLysisAnimation(
                            result.StartingTileId,
                            result.ToastDestinationTileId,
                            result.AffectedTileIds,
                            TropicLysisDisplayName));

                    gridVisualizer.RenderBoard(Board, suppressAnimations: true);
                }

                StartNextRound();
                yield break;
            }

            if (!testingModeEnabled)
            {
                yield return new WaitForSeconds(1f);
            }

            StartNextRound();
        }

        public void MarkMycovariantDraftCompleteForRound(int round)
        {
            lastCompletedMycovariantDraftRound = round;
        }

        private void RefreshRightSidebarTopStats()
        {
            if (Board == null || gameUIManager?.RightSidebar == null)
            {
                return;
            }

            int round = Board.CurrentRound;
            float occ = Board.GetOccupiedTileRatio() * 100f;
            gameUIManager.RightSidebar.SetRoundAndOccupancy(round, occ);
            gameUIManager.MoldProfileRoot?.RefreshRandomDecayChance();
        }

        public void RefreshRightSidebarBoardState()
        {
            RefreshRightSidebarTopStats();

            if (Board == null || gameUIManager?.RightSidebar == null)
            {
                return;
            }

            gameUIManager.RightSidebar.UpdatePlayerSummaries(Board.Players);
            gameUIManager.RightSidebar.SortPlayerSummaryRows(Board.Players);
        }

        private void ConfigureDraftHistoryUi()
        {
            if (gameUIManager?.RightSidebar == null || mycovariantDraftController == null)
            {
                return;
            }

            gameUIManager.RightSidebar.SetDraftHistoryHandler(
                () => mycovariantDraftController.ShowDraftHistoryOverlay(),
                () => mycovariantDraftController.HasDraftHistory);
        }

        #endregion

        #region UI Helpers

        public void ShowStartGamePanel()
        {
            gameTransitionService?.ShowStartGamePanel();
        }

        public void ReturnToMainMenu()
        {
            AbortActiveSelection();
            gameTransitionService?.ReturnToMainMenu();
        }

        public void QuitGame()
        {
            gameTransitionService?.QuitGame();
        }

        private void ResetManagerStateForMainMenuReturn()
        {
            gameEnded = false;
            isInDraftPhase = false;
            ApplyGameplayTimeScale();
            isFastForwarding = false;
            _fastForwardStarted = false;
            DisableTestingMode();
            initialMutationPointsAssigned = false;
            skipMutationPointAssignmentForRoundStart = false;
            currentLevelGameplaySeed = 0;
            pendingGameplaySeed = null;
            endgameService?.Reset();
            RotIntroCoachmark.Cancel();
            quarantineRotPlan = null;
            isRotIntroPendingOrVisible = false;
            welcomeCoachmark?.ResetForNewGame();

            FirstUpgradeRounds?.Clear();
            players.Clear();
            humanPlayers.Clear();
            humanPlayer = null!;
            Board = null!;
            // Start title/menu music when returning to main menu
            backgroundMusicService?.StartTitleMusic();
        }

        public void ShowSelectionPrompt(
            string message,
            bool showCancelButton = false,
            string cancelButtonLabel = "Cancel",
            Action? onCancel = null,
            bool showActionButton = false,
            string actionButtonLabel = "Action",
            Action? onAction = null,
            string? actionButtonTooltip = null)
        {
            selectionPromptService?.Show(
                message,
                showCancelButton,
                cancelButtonLabel,
                onCancel,
                showActionButton,
                actionButtonLabel,
                onAction,
                actionButtonTooltip);
        }

        public void HideSelectionPrompt()
        {
            selectionPromptService?.Hide();
        }

        public void SetActiveHumanPlayer(Player player)
        {
            playerPerspectiveService?.SetActiveHumanPlayer(player, Board, humanPlayers.Count, activePlayer => humanPlayer = activePlayer);
        }

        #endregion

        #region Testing Mode API / Fast Forward

        public void EnableTestingMode(
            int? mycovariantId,
            int fastForwardRounds =0,
            bool skipToEndgameAfterFastForward = false,
            bool forceFirstGame = false,
            ForcedGameResultMode forcedGameResult = ForcedGameResultMode.Natural,
            bool forceMoldinessRewards = false,
            int campaignLevelIndex = 0,
            string forcedAdaptationId = "",
            string forcedMoldinessRewardId = "",
            IReadOnlyList<string>? forcedStartingAdaptationIds = null,
            string forcedCampaignVariantId = "")
        {
            testingModeEnabled = true;
            testingHasMycovariantOverride = mycovariantId.HasValue;
            testingMycovariantId = mycovariantId ?? 0;
            testingCampaignLevelIndex = Math.Max(0, campaignLevelIndex);
            testingForcedCampaignVariantId = forcedCampaignVariantId ?? string.Empty;
            testingForcedAdaptationId = forcedAdaptationId ?? string.Empty;
            testingForcedMoldinessRewardId = forcedMoldinessRewardId ?? string.Empty;
            testingForcedStartingAdaptationIds = forcedStartingAdaptationIds?
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct(StringComparer.Ordinal)
                .ToList()
                ?? new List<string>();
            testingModeForceHumanFirst = mycovariantId.HasValue;
            testingForcedGameResult = forcedGameResult;
            testingForceMoldinessRewards = skipToEndgameAfterFastForward
                && forcedGameResult == ForcedGameResultMode.ForcedWin
                && forceMoldinessRewards;
            this.fastForwardRounds = fastForwardRounds;
            testingSkipToEndgameAfterFastForward = skipToEndgameAfterFastForward;
            testingTreatAsFirstGame = forceFirstGame;
        }

        public void DisableTestingMode()
        {
            testingModeEnabled = false;
            testingHasMycovariantOverride = false;
            testingMycovariantId = 0;
            testingCampaignLevelIndex = 0;
            testingForcedCampaignVariantId = string.Empty;
            testingForcedAdaptationId = string.Empty;
            testingForcedMoldinessRewardId = string.Empty;
            testingForcedStartingAdaptationIds = new List<string>();
            testingModeForceHumanFirst = false;
            testingForcedGameResult = ForcedGameResultMode.Natural;
            testingForceMoldinessRewards = false;
            fastForwardRounds =0;
            testingSkipToEndgameAfterFastForward = false;
            testingTreatAsFirstGame = false;
            _fastForwardStarted = false;
        }

        internal void RequestFastForwardIfNeeded()
        {
            if (testingModeEnabled && fastForwardRounds >0 && !_fastForwardStarted)
            {
                _fastForwardStarted = true;
                fastForwardService.StartFastForward(fastForwardRounds, testingSkipToEndgameAfterFastForward, TestingMycovariantIdOrNull);
            }
        }

        #endregion

        #region Intro Coroutine

        private List<int> ResolveStartingSporeIntroTileIds()
        {
            if (Board == null)
            {
                return new List<int>();
            }

            List<int> playerStartingIds = Board.Players
                .Select(p => p.StartingTileId)
                .Where(id => id.HasValue)
                .Select(id => id!.Value)
                .Distinct()
                .ToList();

            if (playerStartingIds.Count > 0)
            {
                return playerStartingIds;
            }

            List<int> boardStartingIds = Board.AllTiles()
                .Where(tile =>
                {
                    FungalCell? cell = tile.FungalCell;
                    return cell != null
                        && cell.IsAlive
                        && cell.IsResistant
                        && (cell.SourceOfGrowth ?? GrowthSource.Unknown) == GrowthSource.InitialSpore;
                })
                .Select(tile => tile.TileId)
                .Distinct()
                .OrderBy(tileId => tileId)
                .ToList();

            if (boardStartingIds.Count > 0)
            {
                Debug.LogWarning("[GameManager] Player starting tile metadata was missing; using board state to drive the starting spore intro.");
            }

            return boardStartingIds;
        }

        private bool ShouldSkipStartingSporeIntro()
        {
            if (!testingModeEnabled)
            {
                return false;
            }

            return fastForwardRounds > 0
                || testingSkipToEndgameAfterFastForward
                || testingForcedGameResult != ForcedGameResultMode.Natural
                || testingHasMycovariantOverride;
        }

        private bool ShouldSkipTestingStartupEffects()
        {
            return testingModeEnabled && testingSkipToEndgameAfterFastForward;
        }

        private IEnumerator PlayStartingSporeIntroAndContinue()
        {
            yield return PlayGameplayEntryFlow(applyStartingSporeEffects: true, allowSkippingIntroForTesting: true);
        }

        private IEnumerator PlayRestoredGameIntroAndContinue()
        {
            yield return PlayGameplayEntryFlow(applyStartingSporeEffects: false, allowSkippingIntroForTesting: true);
        }

        private void ShowGameStartBanner()
        {
            if (gameUIManager?.PhaseBanner == null)
            {
                return;
            }

            if (CurrentGameMode == GameMode.Campaign)
            {
                if (campaignController != null && campaignController.HasActiveRun)
                {
                    gameUIManager.PhaseBanner.ShowCampaignLevelIntro(
                        campaignController.CurrentLevelDisplay,
                        campaignController.CurrentLevelTitle);
                    return;
                }

                gameUIManager.PhaseBanner.Show("Campaign Stage", 2f);
                return;
            }

            int width = Board?.Width ?? boardWidth;
            int height = Board?.Height ?? boardHeight;
            string surfaceName = BoardThemeFlavorResolver.ResolveGameStartTitle(gridVisualizer?.ActiveBoardMedium, width, height);
            gameUIManager.PhaseBanner.ShowGameStartSurfaceIntro(surfaceName);
        }

        private (string overline, string title) BuildNonCampaignStartBanner()
        {
            int width = Board?.Width ?? boardWidth;
            int height = Board?.Height ?? boardHeight;
            string sizeDescriptor = GetBoardSizeDescriptor(width, height);
            (string themeLabel, string themeNoun) = ResolveBoardThemeFlavor(width, height);

            string overline = $"{width}x{height} {themeLabel}";
            var random = new System.Random(BuildNonCampaignStartBannerSeed(width, height, themeLabel));
            string[] titleOptions =
            {
                $"{sizeDescriptor} {themeLabel} Skirmish",
                $"{themeLabel} Shuffle",
                $"{themeNoun} Clash",
                $"{sizeDescriptor} {themeNoun} Tangle",
                $"{themeLabel} Rumble",
                $"{sizeDescriptor} Mold Melee"
            };

            return (overline, titleOptions[random.Next(titleOptions.Length)]);
        }

        private string GetBoardSizeDescriptor(int width, int height)
        {
            int shortSide = Mathf.Min(width, height);
            if (shortSide <= 15)
            {
                return "Tiny";
            }

            if (shortSide <= 30)
            {
                return "Small";
            }

            if (shortSide <= 75)
            {
                return "Broad";
            }

            if (shortSide <= 120)
            {
                return "Grand";
            }

            return "Massive";
        }

        private (string themeLabel, string themeNoun) ResolveBoardThemeFlavor(int width, int height)
        {
            return BoardThemeFlavorResolver.Resolve(gridVisualizer?.ActiveBoardMedium, width, height);
        }

        private int BuildNonCampaignStartBannerSeed(int width, int height, string themeLabel)
        {
            int seed = currentLevelGameplaySeed;
            seed = unchecked((seed * 397) ^ width);
            seed = unchecked((seed * 397) ^ height);
            seed = unchecked((seed * 397) ^ configuredHumanPlayerCount);

            for (int i = 0; i < themeLabel.Length; i++)
            {
                seed = unchecked((seed * 397) ^ themeLabel[i]);
            }

            return seed == int.MinValue ? int.MaxValue : Math.Abs(seed);
        }

        private IEnumerator PlayGameplayEntryFlow(bool applyStartingSporeEffects, bool allowSkippingIntroForTesting)
        {
            List<int> startingIds = ResolveStartingSporeIntroTileIds();
            bool skipStartingSporeIntro = allowSkippingIntroForTesting && ShouldSkipStartingSporeIntro();
            bool skipTestingStartupEffects = ShouldSkipTestingStartupEffects();
            bool shouldStartImmediateTestingDraft = testingModeEnabled
                && !testingSkipToEndgameAfterFastForward
                && testingHasMycovariantOverride
                && fastForwardRounds <= 0;
            if (startingIds.Count > 0 && !skipStartingSporeIntro)
            {
                yield return gridVisualizer.PlayStartingSporeArrivalAnimation(
                    startingIds,
                    PlayStartingSporeDropSound);
            }

            bool willFastForward = testingModeEnabled && fastForwardRounds > 0 && !_fastForwardStarted;
            gameUIManager.LoadingScreen?.FadeOut();

            if (applyStartingSporeEffects && !skipTestingStartupEffects)
            {
                AdaptationEffectProcessor.OnStartingSporesEstablished(Board, players, rng);
            }

            if (skipTestingStartupEffects)
            {
                specialEventPresentationService?.Reset();
            }
            else if (specialEventPresentationService != null && specialEventPresentationService.HasPendingImmediateEvents)
            {
                yield return specialEventPresentationService.PresentPendingImmediate();
            }
            else
            {
                gridVisualizer.RenderBoard(Board, suppressAnimations: true);
            }

            gameUIManager.LeftSidebar?.gameObject.SetActive(true);
            gameUIManager.RightSidebar?.gameObject.SetActive(true);
            gameUIManager.MutationUIManager.gameObject.SetActive(true);
            mycovariantDraftController?.gameObject.SetActive(false);
            cameraCenterer?.CaptureInitialFraming();
            InitGameLogs();
            playerPerspectiveService?.InitializeGameplayPerspective(humanPlayer, Board, players, gridVisualizer);
            ConfigureDraftHistoryUi();
            if (testingModeEnabled)
            {
                if (fastForwardRounds > 0 && !_fastForwardStarted)
                {
                    _fastForwardStarted = true;
                    fastForwardService.StartFastForward(fastForwardRounds, testingSkipToEndgameAfterFastForward, TestingMycovariantIdOrNull);
                }
                else if (testingSkipToEndgameAfterFastForward)
                {
                    TriggerEndGameInternal();
                    yield break;
                }
                else if (shouldStartImmediateTestingDraft)
                {
                    // Let the normal gameplay UI initialization finish first; starting the
                    // draft earlier leaves the overlay in a half-initialized state.
                }
                else
                {
                    ShowGameStartBanner();
                }
            }
            else
            {
                ShowGameStartBanner();
            }

            gameUIManager.PhaseProgressTracker?.ResetTracker();
            UpdatePhaseProgressTrackerLabel();
            gameUIManager.PhaseProgressTracker?.HighlightMutationPhase();
            ConfigureDraftHistoryUi();
            gameUIManager.RightSidebar?.SetGridVisualizer(gridVisualizer);
            gameUIManager.RightSidebar?.InitializePlayerSummaries(players);
            gameUIManager.RightSidebar?.SetPerspectivePlayer(humanPlayer);
            gameUIManager.MoldProfileRoot?.RefreshRandomDecayChance();
            if (shouldStartImmediateTestingDraft)
            {
                StartCoroutine(StartImmediateTestingDraftAfterUiSettles());
            }
            else if (!willFastForward)
            {
                var introBoard = Board;
                bool showQuarantineIntro = NewPlayerTooltipRules.ShouldShowQuarantineCorridorIntro(
                    applyStartingSporeEffects, CurrentGameMode == GameMode.Campaign,
                    campaignController?.CurrentRotLayout == RotLayoutKind.QuarantineCorridor,
                    introBoard.RotTileIds.Count > 0, introBoard.CurrentRound, humanPlayers.Count, isFastForwarding);
                var introTooltipId = showQuarantineIntro
                    ? NewPlayerTooltipId.QuarantineCorridorIntro : NewPlayerTooltipId.RotIntro;
                isRotIntroPendingOrVisible = showQuarantineIntro || NewPlayerTooltipRules.ShouldShowRotIntro(
                    applyStartingSporeEffects, CurrentGameMode == GameMode.Campaign,
                    campaignController?.IsFirstRotLevel == true, introBoard.RotTileIds.Count > 0,
                    introBoard.CurrentRound, humanPlayers.Count, isFastForwarding);
                try
                {
                    // Reserve the teaching slot before round-one controls/coachmarks initialize.
                    StartNextRound();
                    if (isRotIntroPendingOrVisible)
                    {
                        yield return new WaitForSecondsRealtime(WelcomeCoachmarkDelaySeconds);
                        bool StillInIntroRound() => ReferenceEquals(Board, introBoard)
                            && introBoard.CurrentRound == 1 && !isFastForwarding && !gameEnded;
                        if (StillInIntroRound())
                            yield return RotIntroCoachmark.Show(ResolveRootUiCanvas(), StillInIntroRound, introTooltipId);
                    }
                }
                finally
                {
                    isRotIntroPendingOrVisible = false;
                    if (ReferenceEquals(Board, introBoard) && introBoard.CurrentRound == 1 && !isFastForwarding && !gameEnded)
                        gameUIManager?.MutationUIManager?.TryShowSpendMutationPointsCoachmark();
                }
            }
        }

        #endregion

        #region Internal Accessors For Services

        internal MutationManager GetPrivateMutationManager() => mutationManager;
        internal Player GetPrimaryHumanInternal() => humanPlayer;
        internal System.Random GetRngInternal() => rng;
        internal int GetGameplaySeedInternal() => currentLevelGameplaySeed;
        internal MycovariantPoolManager GetPersistentPoolInternal() => persistentPoolManager;

        private bool PrepareGameplayInitialization(int numberOfPlayers, string loadingMessage)
        {
            var ui = gameUIManager;
            if (ui == null)
            {
                Debug.LogError("[GameManager] Cannot initialize game: GameUIManager reference is missing.");
                return false;
            }

            gameTransitionService?.ResetRuntimeStateForGameTransition();
            ConfigureBackgroundMusicService();
            ui.MutationUIManager?.ResetForNewGameState();
            ui.PauseMenuPanel?.ResetForNewGame();
            RotIntroCoachmark.Cancel();
            quarantineRotPlan = null;
            isRotIntroPendingOrVisible = false;
            welcomeCoachmark?.ResetForNewGame();
            ui.EndGamePanel?.gameObject.SetActive(false);
            pauseMenuService?.ForceClose();

            ui.LoadingScreen?.Show(loadingMessage);
            gameEnded = false;
            isInDraftPhase = false;
            ApplyGameplayTimeScale();
            activeDraftCountsTowardRoundCompletion = false;
            isMycovariantDraftChainActive = false;
            humanDraftedMycovariantThisDraftChain = false;
            lastCompletedMycovariantDraftRound = -1;
            endgameService.Reset();
            endgamePlayerStatisticsTracker.Reset();
            specialEventPresentationService?.Reset();
            playerCount = numberOfPlayers;
            ui.MutationUIManager?.SetSpendPointsButtonInteractable(false);
            return true;
        }

        private int ResolveGameplaySeedForNewSession()
        {
            currentLevelGameplaySeed = pendingGameplaySeed ?? UnityEngine.Random.Range(int.MinValue, int.MaxValue);
            pendingGameplaySeed = null;
            return currentLevelGameplaySeed;
        }

        private void PersistRoundStartAutosave()
        {
            if (Board == null || rng == null)
            {
                return;
            }

            var snapshot = RoundStartRuntimeSnapshotFactory.Export(Board, persistentPoolManager);
            var randomState = RandomStateSerialization.Capture(rng, currentLevelGameplaySeed);

            if (CurrentGameMode == GameMode.Campaign && campaignController != null && campaignController.HasActiveRun)
            {
                campaignController.SaveGameplayCheckpoint(snapshot, randomState, currentLevelGameplaySeed);
                return;
            }

            if (CurrentGameMode != GameMode.Hotseat)
            {
                return;
            }

            SoloGameSaveService.Save(new SoloGameSaveState
            {
                boardWidth = boardWidth,
                boardHeight = boardHeight,
                playerCount = playerCount,
                humanPlayerCount = configuredHumanPlayerCount,
                humanMoldIndices = configuredHumanMoldIndices.ToList(),
                gameplaySeed = currentLevelGameplaySeed,
                runtimeSnapshot = snapshot,
                randomState = randomState
            });
        }

        private void SaveCurrentRunForResume()
        {
            if (Board == null || rng == null || gameEnded)
            {
                return;
            }

            var snapshot = RoundStartRuntimeSnapshotFactory.Export(Board, persistentPoolManager);
            var randomState = RandomStateSerialization.Capture(rng, currentLevelGameplaySeed);

            if (CurrentGameMode == GameMode.Campaign && campaignController != null && campaignController.HasActiveRun)
            {
                campaignController.SaveGameplayCheckpoint(snapshot, randomState, currentLevelGameplaySeed);
                return;
            }

            if (CurrentGameMode != GameMode.Hotseat)
            {
                return;
            }

            SoloGameSaveService.Save(new SoloGameSaveState
            {
                boardWidth = boardWidth,
                boardHeight = boardHeight,
                playerCount = playerCount,
                humanPlayerCount = configuredHumanPlayerCount,
                humanMoldIndices = configuredHumanMoldIndices.ToList(),
                gameplaySeed = currentLevelGameplaySeed,
                runtimeSnapshot = snapshot,
                randomState = randomState
            });
        }

        private void ClearInProgressSaveAfterGameEnded()
        {
            if (CurrentGameMode == GameMode.Campaign)
            {
                campaignController?.ClearGameplayCheckpoint();
                return;
            }

            if (CurrentGameMode == GameMode.Hotseat)
            {
                SoloGameSaveService.Delete();
            }
        }

        private IMutationSpendingStrategy? ResolveMutationStrategyFromSnapshot(PlayerRuntimeSnapshot snapshot)
        {
            if (snapshot == null || string.IsNullOrWhiteSpace(snapshot.MutationStrategyName))
            {
                return null;
            }

            string strategyName = snapshot.MutationStrategyName;
            if (AIRoster.ProvenStrategiesByName.TryGetValue(strategyName, out var provenStrategy))
            {
                return provenStrategy;
            }

            if (AIRoster.TestingStrategiesByName.TryGetValue(strategyName, out var testingStrategy))
            {
                return testingStrategy;
            }

            string normalizedCampaignName = AIRoster.NormalizeCampaignStrategyName(strategyName);
            if (AIRoster.CampaignStrategiesByName.TryGetValue(normalizedCampaignName, out var campaignStrategy))
            {
                return campaignStrategy;
            }

            if (AIRoster.CampaignStrategiesByName.TryGetValue(strategyName, out campaignStrategy))
            {
                return campaignStrategy;
            }

            Debug.LogWarning($"[GameManager] Could not resolve saved mutation strategy '{strategyName}' during restore.");
            return null;
        }

        public bool IsPauseMenuOpen => pauseMenuService != null && pauseMenuService.IsOpen;

        internal void TriggerEndGameInternal()
        {
            bool wasGameEnded = gameEnded;
            endgameService.EndGame();
            gameEnded = endgameService.GameEnded;
            if (!wasGameEnded && gameEnded)
            {
                ClearInProgressSaveAfterGameEnded();
            }
        }

        internal void ArmImmediateFinalRoundAfterFastForwardIfNeeded()
        {
            endgameService.TryArmImmediateFinalRoundCountdown();
            gameEnded = endgameService.GameEnded;
        }

        private void RecoverGameplayUiIfStuck()
        {
            if (Board == null || gameUIManager == null)
            {
                return;
            }

            bool inMenu = (modeSelectPanel != null && modeSelectPanel.activeInHierarchy)
                          || (startGamePanel != null && startGamePanel.gameObject.activeInHierarchy);
            if (inMenu)
            {
                return;
            }

            bool draftVisible = mycovariantDraftController != null && mycovariantDraftController.gameObject.activeInHierarchy;
            bool endgameVisible = gameUIManager.EndGamePanel != null && gameUIManager.EndGamePanel.gameObject.activeInHierarchy;
            if (draftVisible || endgameVisible)
            {
                return;
            }

            bool leftVisible = gameUIManager.LeftSidebar != null && gameUIManager.LeftSidebar.gameObject.activeInHierarchy;
            bool rightVisible = gameUIManager.RightSidebar != null && gameUIManager.RightSidebar.gameObject.activeInHierarchy;
            bool mutationVisible = gameUIManager.MutationUIManager != null && gameUIManager.MutationUIManager.gameObject.activeInHierarchy;

            if (leftVisible || rightVisible || mutationVisible)
            {
                return;
            }

            Debug.LogWarning("[GameManager] UI recovery triggered: all gameplay UI roots were hidden unexpectedly.");
            gameUIManager.LeftSidebar?.gameObject.SetActive(true);
            gameUIManager.RightSidebar?.gameObject.SetActive(true);
            if (gameUIManager.MutationUIManager != null)
            {
                gameUIManager.MutationUIManager.gameObject.SetActive(true);
                gameUIManager.MutationUIManager.SetSpendPointsButtonVisible(true);
                gameUIManager.MutationUIManager.RefreshSpendPointsButtonUI();
                if (humanPlayer != null)
                {
                    gameUIManager.MutationUIManager.SetSpendPointsButtonInteractable(humanPlayer.MutationPoints > 0);
                }
            }
        }

        private bool CanOpenPauseMenu()
        {
            if (Board == null || gameEnded)
            {
                return false;
            }

            bool inMenu = (modeSelectPanel != null && modeSelectPanel.activeInHierarchy)
                          || (startGamePanel != null && startGamePanel.gameObject.activeInHierarchy);
            if (inMenu)
            {
                return false;
            }

            if (gameUIManager?.EndGamePanel != null && gameUIManager.EndGamePanel.gameObject.activeInHierarchy)
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Player-initiated cancel (Escape). Returns true only when a selection was actually
        /// backed out of; a mandatory placement refuses, so Escape falls through to the
        /// pause menu instead of forfeiting the effect.
        /// </summary>
        private bool TryCancelActiveSelection()
        {
            if (MultiCellSelectionController.Instance != null && MultiCellSelectionController.Instance.HasActiveSelection)
            {
                return MultiCellSelectionController.Instance.CancelSelection();
            }

            if (MultiTileSelectionController.Instance != null && MultiTileSelectionController.Instance.HasActiveSelection)
            {
                return MultiTileSelectionController.Instance.CancelSelection();
            }

            if (TileSelectionController.Instance != null && TileSelectionController.Instance.HasActiveSelection)
            {
                return TileSelectionController.Instance.CancelSelection();
            }

            return false;
        }

        /// <summary>
        /// Forced teardown of whatever selection is in progress, cancellable or not, for
        /// when the game itself is going away.
        /// </summary>
        private void AbortActiveSelection()
        {
            MultiCellSelectionController.Instance?.AbortSelection();
            MultiTileSelectionController.Instance?.AbortSelection();
            TileSelectionController.Instance?.AbortSelection();
        }

        public void SkipToNextTrack()
        {
            backgroundMusicService?.SkipToNextTrack();
        }

        public void RefreshMusicVolume()
        {
            backgroundMusicService?.RefreshVolume();
        }

        public void StartCampaignVictoryMusic()
        {
            backgroundMusicService?.StartVictoryMusic();
        }

        public void StopCampaignVictoryMusic()
        {
            backgroundMusicService?.StopVictoryMusic();
        }

        public string GetCurrentGameplayTrackName()
        {
            return MusicTrackCatalog.GetDisplayName(backgroundMusicService?.GetCurrentGameplayTrack());
        }

        public string GetNextGameplayTrackName()
        {
            return MusicTrackCatalog.GetDisplayName(backgroundMusicService?.GetNextGameplayTrack());
        }

        private void ConfigureBackgroundMusicService()
        {
            backgroundMusicService?.ConfigureGameplayMusic(
                BuildGameplayMusicPlaylist(),
                gameplayMusicVolume,
                gameplayMusicInitialDelaySeconds,
                gameplayMusicReplayDelaySeconds,
                gameplayMusicFadeInSeconds,
                gameplayMusicMixerGroup);
        }

        private AudioClip[] BuildGameplayMusicPlaylist()
        {
            List<AudioClip> playlist = new();

            if (gameplayMusicClip != null)
            {
                playlist.Add(gameplayMusicClip);
            }

            if (additionalGameplayMusicClips == null)
            {
                return playlist.ToArray();
            }

            foreach (AudioClip clip in additionalGameplayMusicClips)
            {
                if (clip == null || playlist.Contains(clip))
                {
                    continue;
                }

                playlist.Add(clip);
            }

            return playlist.ToArray();
        }

        #endregion
    }
}
