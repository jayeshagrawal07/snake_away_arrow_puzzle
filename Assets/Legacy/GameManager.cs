using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using SnakeEscape.Domain;
using SnakeEscape.Application;

public class GameManager : MonoBehaviour
{
    private enum ChallengeMode
    {
        Daily,
        OneMinuteRush,
        ZeroHearts,
        OneHeartSurvival,
        MoveMaster
    }

    private enum UiIcon
    {
        Home,
        Users,
        Gift,
        Lock,
        User,
        Clock,
        Daily,
        Undo,
        Reset,
        Shield,
        Heart,
        Bolt,
        Navigation
    }

    public static GameManager Instance;

    [Header("Level, Coins & Player State")]
    public bool resetToLevel1Now = false;
    public int currentLevel = 1;
    public int lives = 3;
    public int remainingHints = 0;
    public int remainingGridGuides = 0;
    public int playerCoins = 0;
    public bool hapticsEnabled = true;
    public bool soundEffectsEnabled = true;
    [HideInInspector] public bool isPaused = false;
    [HideInInspector] public bool isChallengeMode = false;

    [Header("Canvas References (Auto-Linked)")]
    public TextMeshProUGUI levelText;
    public TextMeshProUGUI snakeCountText;
    public TextMeshProUGUI difficultyText;
    public Transform heartsContainer;
    public Button nextLevelButton;
    public Button hintButton;
    public Button pauseButton;

    [Header("Custom Assets (Auto-Loaded from Assets Folder)")]
    public Sprite winnerIconSprite;
    public Sprite pauseAssetSprite;
    public Sprite settingsAssetSprite;
    public Sprite hintIconSprite;
    public Sprite gridGuideIconSprite;
    public Sprite eraserIconAssetSprite;
    public Sprite giftIconSprite;
    public Sprite userIconSprite;
    public Sprite coinIconSprite;
    public Sprite homeIconSprite;
    public Sprite dailyIconSprite;

    [HideInInspector] public float currentSpacing = 0.45f;

    private List<SnakeController> activeSnakes = new List<SnakeController>();
    private List<SnakeController> levelSnakes = new List<SnakeController>();
    private readonly List<SnakeController> exitingSnakes = new List<SnakeController>();
    private SnakeController[,] cellToSnakeGrid;
    private bool pendingVictoryReady = false;
    private int pendingVictoryGeneration = -1;
    private int pendingWinHeartCount = 3;
    private int pendingWinCoinsEarned = 0;
    private int pendingWinHeartsLeft = 3;
    private int pendingWinMaxHearts = 3;
    private bool pendingWinWasTimed = false;
    private float pendingWinRecordedSeconds = 0f;
    private List<Image> heartImages = new List<Image>();
    private GameObject dotGridContainer;
    private GameObject gridGuideLinesContainer;
    private Dictionary<Vector2Int, Transform> gridDots = new Dictionary<Vector2Int, Transform>();
    private Vector2 currentOriginOffset;

    private int currentCols = 14;
    private int currentRows = 16;
    private int lockedLevelSeed = 0;
    private int lastGeneratedLevel = -1;
    private int challengeRunCount = 0;
    private int activeChallengePatternIndex = 0;
    private int activeChallengeSeed = 0;
    private int challengeTapCount;
    private int eraserFreeUseLevel;
    private int rewardEraserCount;
    private bool pendingRewardEraserUse;
    private int levelGeneration = 0;
    private bool isCurrentChallengeUnlocked = false;
    private bool isChallengeRunTerminated = false;
    private ChallengeLevelSnapshot activeChallengeInitialSnapshot;
    private ChallengeMode selectedChallengeMode = ChallengeMode.Daily;
    private ChallengeMode activeChallengeMode = ChallengeMode.Daily;

    private const string PrefCampaignSnapshotKey = "SnakePuzzle_ActiveCampaignSnapshot";
    private const string PrefChallengeSavePrefix = "ChallengeSave_";
    private const string PrefRushRunIndexKey = "Challenge_Rush_RunIndex";
    private const string PrefRushLastPatternKey = "Challenge_Rush_LastPattern";
    private const string PrefZeroRunIndexKey = "Challenge_ZeroHearts_RunIndex";
    private const string PrefZeroLastPatternKey = "Challenge_ZeroHearts_LastPattern";
    private const string PrefHasCompletedFirstLaunchKey = "HasCompletedFirstLaunch";
    private const int CURRENT_SAVE_SCHEMA_VERSION = 6;
    private const string PrefSaveSchemaVersionKey = "SaveSchemaVersion";
    private const string PrefHintsCountKey = "SnakePuzzle_Hints";
    private const string PrefGridsCountKey = "SnakePuzzle_Grids";
    private const string PrefCleanCountKey = "SnakePuzzle_RewardErasers";
    private const string PrefCoinsCountKey = "SnakePuzzle_Coins";
    private const string PrefDailyStreakCountKey = "DailyStreakCount";
    private const string PrefLastDailyClaimDateKey = "LastDailyClaimDate";
    private const string PrefDailyStreakGoalCycleKey = "DailyStreakGoalCycle";
    private const int DAILY_STREAK_GOAL_DAYS = 7;
    private const int DAILY_STREAK_MILESTONE_COINS = 500;
    private const string PrefTutorialTapDoneKey = "Tutorial_TapDone";
    private const string PrefTutorialL2TooltipDoneKey = "Tutorial_L2TooltipDone";
    private const string PrefTutorialHintDoneKey = "Tutorial_HintDone";
    private const string PrefTutorialGridDoneKey = "Tutorial_GridDone";
    private const string PrefTutorialCleanDoneKey = "Tutorial_CleanDone";
    private const string PrefTutorialHintGrantedKey = "Tutorial_HintGranted";
    private const string PrefTutorialGridGrantedKey = "Tutorial_GridGranted";
    private const string PrefTutorialCleanGrantedKey = "Tutorial_CleanGranted";
    private const string PrefDailyCompletedPrefix = "DailyChallenge_Completed_";
    private const string PrefDailyFreeClaimedPrefix = "DailyChallenge_FreeClaimed_";
    private const string PrefDailyRunIndexPrefix = "DailyChallenge_RunIndex_";
    private const string CampaignLevelsResourcePath = "Levels/CampaignLevels";

    [System.Serializable]
    private sealed class HandcraftedSnakeJson
    {
        public List<int> coords = new List<int>();
    }

    [System.Serializable]
    private sealed class HandcraftedLevelJson
    {
        public int levelNumber;
        public string difficulty;
        public int cols;
        public int rows;
        public bool timed;
        public float timerSeconds;
        public string tutorialHintText;
        public int awardHint;
        public int awardGrid;
        public int awardClean;
        public List<HandcraftedSnakeJson> snakes = new List<HandcraftedSnakeJson>();
    }

    [System.Serializable]
    private sealed class NormalBandLevelJson
    {
        public int levelNumber;
        public int cols;
        public int rows;
        public int minSnakes;
        public int idealSnakes;
        public int maxSnakes;
        public int minWaveDepth;
        public int maxInitialFree;
        public int shapeType;
    }

    [System.Serializable]
    private sealed class SawtoothSlotJson
    {
        public int slot;
        public string label;
        public string difficulty;
        public int baseSnakes;
        public int snakesPerCycle;
        public int maxSnakesCap;
        public int baseCols;
        public int baseRows;
        public int minWaveDepth;
        public int maxInitialFree;
    }

    [System.Serializable]
    private sealed class CampaignLevelsDatabaseJson
    {
        public int schemaVersion;
        public List<HandcraftedLevelJson> handcraftedLevels = new List<HandcraftedLevelJson>();
        public List<NormalBandLevelJson> normalBandLevels = new List<NormalBandLevelJson>();
        public List<SawtoothSlotJson> sawtoothCycle = new List<SawtoothSlotJson>();
    }

    private CampaignLevelsDatabaseJson cachedCampaignDb;
    private bool campaignDbLoaded = false;

    [System.Serializable]
    private sealed class SavedCampaignSnake
    {
        public List<int> coords = new List<int>();
    }

    [System.Serializable]
    private sealed class CampaignLevelSnapshot
    {
        public int levelNumber;
        public int cols;
        public int rows;
        public float spacing;
        public Vector2 originOffset;
        public int remainingHearts;
        public float remainingTimeSeconds;
        public float totalTimerDuration;
        public float elapsedTimeSeconds;
        public bool isTimerActive;
        public bool isTimerRemovedForCurrentRun;
        public bool halfTimePopupShown;
        public bool isGridGuideActive;
        public bool isBoardGridVisible;
        public int initialSnakeCount;
        public List<int> allBoardCoords = new List<int>();
        public List<SavedCampaignSnake> remainingSnakes = new List<SavedCampaignSnake>();
    }

    [System.Serializable]
    private sealed class ChallengeLevelSnapshot
    {
        public string modeId;
        public int patternIndex;
        public int seed;
        public string dateKey;
        public int cols;
        public int rows;
        public float spacing;
        public Vector2 originOffset;
        public int remainingHearts;
        public float remainingTimeSeconds;
        public float totalTimerDuration;
        public float elapsedTimeSeconds;
        public int challengeTapCount;
        public bool isTimerActive;
        public bool isTimerRemovedForCurrentRun;
        public bool halfTimePopupShown;
        public bool isGridGuideActive;
        public bool isBoardGridVisible;
        public int initialSnakeCount;
        public List<int> allBoardCoords = new List<int>();
        public List<SavedCampaignSnake> remainingSnakes = new List<SavedCampaignSnake>();
        public List<SavedCampaignSnake> initialSnakes = new List<SavedCampaignSnake>();
    }

    private sealed class ChallengeCardUiRefs
    {
        public Button playButton;
        public RectTransform playRect;
        public Image playBgImage;
        public TextMeshProUGUI playLabel;
        public Image playArrowImage;
        public LayoutElement playArrowLayout;
        public GameObject restartButtonObj;
        public TextMeshProUGUI tagText;
        public RectTransform tagRect;
        public GameObject inProgressBadgeObj;
        public Image inProgressBadgeBg;
        public TextMeshProUGUI inProgressBadgeText;
        public GameObject progressWrapObj;
        public Image progressFillImage;
        public TextMeshProUGUI progressCountText;
        public TextMeshProUGUI progressStatusText;
        public TextMeshProUGUI dailyResetHintText;
        public Color accentTextColor;
    }

    private readonly Dictionary<ChallengeMode, ChallengeCardUiRefs> challengeCardUiRefs
        = new Dictionary<ChallengeMode, ChallengeCardUiRefs>();

    private bool hasStartedCurrentCampaignSession = false;
    private bool hasMadeCampaignMove = false;
    private bool hasInMemoryCampaignSession = false;
    private int loadedCampaignLevel = -1;
    private bool isWinCelebrationActive = false;
    private PlayerSaveService playerSaveService;
    private LegacyAudioFeedback audioFeedback;
    private TextMeshProUGUI soundEffectsToggleBtnText;
    private Canvas responsiveCanvas;
    private CanvasScaler responsiveCanvasScaler;
    private readonly List<SafeAreaAnchor> safeAreaAnchors = new List<SafeAreaAnchor>();
    private int lastLayoutScreenWidth = -1;
    private int lastLayoutScreenHeight = -1;
    private Rect lastLayoutSafeArea;
    private float lastLayoutScaleFactor = -1f;

    private sealed class SafeAreaAnchor
    {
        public RectTransform rectTransform;
        public Vector2 basePosition;
        public Vector2 baseSizeDelta;
        public Vector2 anchorPoint;
        public bool horizontalStretch;
        public bool verticalStretch;
    }

    // Milestone & Timer State
    private int initialSnakeCountInLevel = 0;
    private bool isTimerActive = false;
    private bool isTimerActiveForCurrentRun = false;
    private bool isTimerRemovedForCurrentRun = false;
    private float timeRemaining = 0f;
    private float totalTimerDuration = 180f;
    private float levelElapsedTime = 0f;
    private bool halfTimePopupShown = false;
    private bool isGridGuideActiveThisLevel = false;
    private bool isBoardGridVisible;
    private bool isEraserSelectionActive;
    private bool pendingFreeEraserUse;
    private int pendingEraserCoinCost;
    private GameObject timerPillObj;
    private TextMeshProUGUI timerText;
    private Image levelProgressFill;
    private GameObject levelHeaderPillObj;
    private RectTransform levelHeaderPillRect;
    private Image levelHeaderPillBg;
    private HorizontalLayoutGroup levelHeaderOuterLayout;
    private GameObject difficultyBadgeObj;
    private RectTransform difficultyBadgeRect;
    private Image difficultyBadgeBg;
    private float targetLevelProgress;
    private float currentLevelProgressDisplay;
    private float lastHapticTriggerTime = -10f;
#if UNITY_ANDROID && !UNITY_EDITOR
    private AndroidJavaObject androidVibrator;
    private AndroidJavaClass androidVibrationEffectClass;
    private int androidSdkInt = -1;
    private bool androidVibratorInitialized = false;
    private bool androidHasAmplitudeControl = false;
#endif

    // Dynamic UI Text References
    private TextMeshProUGUI hintBadgeText;
    private TextMeshProUGUI gridBadgeText;
    private Sprite eraserIconSprite;
    private Image eraserButtonBackground;
    private TextMeshProUGUI eraserBadgeText;
    private TextMeshProUGUI hintCoinButtonText;
    private TextMeshProUGUI gridGuideCoinButtonText;
    private Button eraserFreeButton;
    private TextMeshProUGUI eraserCoinButtonText;
    private TextMeshProUGUI homeCoinText;
    private TextMeshProUGUI challengeCoinText;
    private TextMeshProUGUI homePlayTitleText;
    private TextMeshProUGUI homePlayLevelText;
    private RectTransform homeTitleRect;
    private RectTransform homeChallengeCardRect;
    private RectTransform homeFriendsCardRect;
    private RectTransform homePlayShadowRect;
    private GameObject homeRestartButtonObj;
    private RectTransform homeRestartButtonRect;
    private TextMeshProUGUI homeMilestoneBadgeText;
    private TextMeshProUGUI homeLevelNavText;
    private TextMeshProUGUI modeSubtitleText;
    private TextMeshProUGUI challengeEntryCoinText;
    private TextMeshProUGUI challengeEntryTitleText;
    private TextMeshProUGUI challengeEntryDescriptionText;
    private TextMeshProUGUI challengeEntryStatusText;
    private bool pendingNewChallengeGamePurchase;
    private TextMeshProUGUI dailyCoinText;
    private Image challengeEntryCoinButtonImage;
    private Button challengeEntryCoinButton;
    private Button dailyChallengePlayButton;
    private TextMeshProUGUI dailyChallengePlayLabel;
    private TextMeshProUGUI dailyChallengeTagText;
    private TextMeshProUGUI freeGiftWelcomeText;
    private TextMeshProUGUI freeGiftMilestoneText;
    private TextMeshProUGUI freeGiftProgressText;
    private Image freeGiftProgressFill;
    private Button freeGiftWelcomeClaimButton;
    private Button freeGiftMilestoneClaimButton;
    private TextMeshProUGUI dailyMonthTitleText;
    private RectTransform dailyChallengeTagRect;
    private RectTransform homeNavItemsTransform;
    private RectTransform dailyNavItemsTransform;
    private RectTransform profileNavItemsTransform;
    private TextMeshProUGUI dailyStreakText;
    private TextMeshProUGUI dailyClaimStatusTagText;
    private TextMeshProUGUI dailyClaimHeadlineText;
    private TextMeshProUGUI dailyClaimSubtext;
    private Button dailyClaimButton;
    private Image dailyClaimButtonImage;
    private TextMeshProUGUI dailyClaimButtonLabel;
    private GameObject dailySaturdayModalObj;
    private GameObject dailyRewardRevealedModalObj;
    private Image dailyRewardModalIconBoxImage;
    private Image dailyRewardModalIconImage;
    private TextMeshProUGUI dailyRewardModalTitleText;
    private TextMeshProUGUI dailyRewardModalSubtitleText;
    private Coroutine challengeEntryToastRoutine;
    private int challengeEntryToastVersion;
    private int displayedGiftMilestoneLevel;
    private int displayedGiftMilestoneReward;
    private string activeDailyChallengeDateKey;
    private TextMeshProUGUI hapticsToggleBtnText;
    private readonly SmoothBoardCameraController boardCameraController = new SmoothBoardCameraController();
    private int lastDisplayedTimerSeconds = -1;
    private int lastDisplayedSnakeCount = -1;
    private RectTransform tutorialTapRootRect;
    private Sprite cachedSmoothDotSprite;
    private readonly List<Vector2> spawnWorldPtsBuffer = new List<Vector2>(20);
    private static readonly string[] TwoDigitStrings = BuildTwoDigitLookup();
    private static readonly WaitForSeconds WaitDotPopInterval = new WaitForSeconds(0.018f);
    private static readonly WaitForSeconds WaitGameOverDelay = new WaitForSeconds(0.55f);

    static string[] BuildTwoDigitLookup()
    {
        string[] table = new string[60];
        for (int i = 0; i < 60; i++)
            table[i] = i < 10 ? ("0" + i) : i.ToString();
        return table;
    }

    // Pinch Zoom & Pan State
    private float defaultOrthoSize = 5.5f;
    private float minOrthoSize = 2.2f;
    private float maxOrthoSize = 7.2f;
    private Vector3 defaultCamPos = new Vector3(0f, -0.25f, -10f);
    private int suppressBoardInputUntilFrame = -1;
    private Vector2 boardWorldCenter = new Vector2(0f, -0.20f);
    private Vector2 boardWorldHalfExtents = new Vector2(2.75f, 2.75f);
    private bool isBoardIntroPlaying = false;
    private GameObject resetZoomBtnObj;
    private GameObject gameplayBoosterContainerObj;
    private GameplayBannerAdController bannerAdController;
    private GameObject hintBoosterButtonObj;
    private GameObject cleanBoosterButtonObj;
    private GameObject gridBoosterButtonObj;
    private readonly List<CanvasGroup> gameplayHudCanvasGroups = new List<CanvasGroup>();

    // Progressive 5-Level Tutorial State
    private GameObject tutorialLayerObj;
    private GameObject tutorialTapRootObj;
    private CanvasGroup tutorialTapCanvasGroup;
    private RectTransform tutorialTapRingRect;
    private Image tutorialTapRingImage;
    private RectTransform tutorialTapPointerRect;
    private RectTransform tutorialTapTooltipRect;
    private TextMeshProUGUI tutorialTapTooltipText;
    private SnakeController tutorialHighlightedSnake;
    private bool isTapTutorialActive = false;

    private GameObject tutorialSpotlightRootObj;
    private CanvasGroup tutorialSpotlightCanvasGroup;
    private RectTransform tutorialSpotlightTargetRect;
    private RectTransform tutorialSpotlightHaloRect;
    private Image tutorialSpotlightHaloImage;
    private RectTransform tutorialSpotlightPointerRect;
    private RectTransform tutorialSpotlightTooltipRect;
    private TextMeshProUGUI tutorialSpotlightTooltipText;
    private Button tutorialSpotlightTargetButton;
    private Image tutorialSpotlightTargetImage;
    private Image tutorialSpotlightTargetIcon;
    private TextMeshProUGUI tutorialSpotlightTargetBadge;
    private int activeBoosterTutorialStep = 0;
    private bool isBoosterSpotlightActive = false;
    private Coroutine tutorialFadeCoroutine;
    private Sprite tutorialPointerSprite;
    private Sprite tutorialRingSprite;

    // Overlays & Modals
    private Image damageVignette;
    private GameObject homeScreenObj;
    private GameObject challengesScreenObj;
    private GameObject dailyRewardsScreenObj;
    private GameObject profileScreenObj;
    private TextMeshProUGUI profileCoinText;
    private TextMeshProUGUI profileSubtitleText;
    private TextMeshProUGUI profileClearedText;
    private GameObject profileInfoModalObj;
    private TextMeshProUGUI profileInfoTitleText;
    private TextMeshProUGUI profileInfoBodyText;
    private GameObject profileRateModalObj;
    private readonly Image[] profileRateStarImages = new Image[5];
    private int profileSelectedRating;
    private GameObject profileWriteModalObj;
    private TMP_InputField profileFeedbackInput;
    private GameObject profileToastObj;
    private TextMeshProUGUI profileToastText;
    private Coroutine profileToastRoutine;
    private int profileToastVersion;
    private GameObject freeGiftPanelObj;
    private GameObject getFreeCoinsModalObj;
    private GameObject freeGiftWelcomeCardObj;
    private Transform dailyCalendarGrid;
    private RectTransform freeGiftMilestoneCardRect;
    private GameObject freeGiftNotificationDot;
    private GameObject homeNoticeModalObj;
    private TextMeshProUGUI homeNoticeTitleText;
    private TextMeshProUGUI homeNoticeMessageText;
    private Image homeNoticeCoinImage;
    private GameObject settingsModalObj;
    private HelpAboutModalController helpAboutModalController;
    private GameObject challengeEntryModalObj;
    private GameObject multiplayerModalObj;
    private GameObject pauseModalObj;
    private GameObject winModalObj;
    private GameObject gameOverModalObj;
    private GameObject hintAdModalObj;
    private TextMeshProUGUI dailyStreakGoalTitleText;
    private TextMeshProUGUI dailyStreakGoalProgressText;
    private Image dailyStreakProgressFill;
    private RectTransform dailyStreakProgressTrackRect;
    private RectTransform dailyTodayClaimCardRect;
    private GameObject gridGuideAdModalObj;
    private GameObject halfTimeAdModalObj;
    private GameObject eraserModalObj;
    private GameObject adSimOverlayObj;
    private TextMeshProUGUI adSimTimerText;
    private Image timerClockIcon;
    private RectTransform homePlayButtonRect;
    private Image homePlayButtonImage;
    private RectTransform homePlayDropShadowRect;
    private Image homePlayDropShadowImage;
    private RectTransform homeShimmerRect;
    private Image homeShimmerClipMaskImage;
    private RectTransform profileBodyRect;
    private RectTransform challengesContentRect;
    private RectTransform dailyCalendarCardRect;
    private RectTransform dailyWeekdaysRect;
    private GridLayoutGroup dailyCalendarGridLayout;
    private RectTransform dailyCalendarGridRect;
    private float homeAnimationTime;
    private Transform snakeCountPill;
    private readonly Dictionary<UiIcon, Sprite> uiIconSprites = new Dictionary<UiIcon, Sprite>();

    private enum FailReason
    {
        OutOfLives,
        TimeExpired,
        OutOfMoves
    }

    // Rotating Sunburst Transforms
    private List<RectTransform> activeSunburstRays = new List<RectTransform>();
    private TextMeshProUGUI winHeaderTitleText;
    private TextMeshProUGUI winCoinRewardText;
    private TextMeshProUGUI winCardPraiseText;
    private TextMeshProUGUI winNextBtnText;
    private RectTransform winNextButtonRect;
    private GameObject winNextLeftArrowObj;
    private GameObject winNextRightArrowObj;
    private CanvasGroup winModalCanvasGroup;
    private RectTransform winCrestRect;
    private Vector2 winCrestBasePos;
    private RectTransform winCrestHaloRect;
    private Image winCrestHaloImage;
    private readonly Image[] winStarImages = new Image[3];
    private readonly RectTransform[] winStarRects = new RectTransform[3];
    private TextMeshProUGUI winTopCoinText;
    private TextMeshProUGUI winClearedPillText;
    private GameObject winTimeChipObj;
    private RectTransform winTimeChipRect;
    private RectTransform winHeartsChipRect;
    private TextMeshProUGUI winTimeChipLabelText;
    private TextMeshProUGUI winElapsedTimeText;
    private TextMeshProUGUI winHeartsText;
    private GameObject winMilestoneSectionObj;
    private GameObject winChallengeStatusObj;
    private TextMeshProUGUI winChallengeStatusText;
    private TextMeshProUGUI winMilestoneLabelText;
    private TextMeshProUGUI winMilestonePctText;
    private Image winMilestoneProgressFill;
    private float targetWinMilestoneProgress;
    private float currentWinMilestoneProgressDisplay;
    private Button winDoubleCoinsButton;
    private TextMeshProUGUI winDoubleCoinsBtnText;
    private RectTransform winConfettiContainer;
    private int lastWinBaseCoinsEarned;
    private bool winBaseCoinsGranted;
    private bool winDoubleCoinsClaimed;

    // Out of Lives / Level Failed UI References
    private FailReason currentFailReason = FailReason.OutOfLives;
    private RectTransform failCardRect;
    private RectTransform failHeartPlateRect;
    private TextMeshProUGUI failCoinText;
    private TextMeshProUGUI failHeaderTitleText;
    private TextMeshProUGUI failPlusBadgeText;
    private TextMeshProUGUI failWatchAdBtnText;
    private TextMeshProUGUI failCoinReviveBtnText;
    private TextMeshProUGUI failRestartBtnText;
    private GameObject failExitChallengeBtnObj;
    private GameObject failToastObj;
    private TextMeshProUGUI failToastText;
    private Coroutine failToastRoutine;
    private int failToastVersion;

    // Level 2 Non-Blocking Tooltip & Celebration State
    private GameObject l2TooltipRootObj;
    private CanvasGroup l2TooltipCanvasGroup;
    private TextMeshProUGUI l2TooltipText;
    private Coroutine l2TooltipCoroutine;
    private int l2TooltipVersion = 0;

    // 3-Second Board Celebration
    private GameObject praiseFloatingObj;
    private TextMeshProUGUI praiseFloatingText;
    private Image praiseFloatingStarImage;
    private CanvasGroup praiseFloatingCanvasGroup;
    private int praiseMessageIndex = 0;
    private RectTransform confettiContainer;

    // HD Procedural Sprites
    private Sprite crispHeartSprite;
    private Sprite brokenHeart3DSprite;
    private Sprite goldCoinSprite;
    private Sprite pillSprite;
    private Sprite pillShadowSprite;
    private Sprite roundedCardSprite;
    private Sprite circleSprite;
    private Sprite uiRoundedRectSprite;
    private Sprite uiPillSprite;
    private Sprite uiCircleSprite;
    private Sprite homePlayButtonGradientSprite;
    private Sprite yellowSunburstCardSprite;
    private Sprite sunburstRaysOverlaySprite;
    private Sprite videoAdIconSprite;
    private Sprite snakeCountIconSprite;
    private Sprite calendarBadgeSprite;
    private Sprite friendsTrophySprite;
    private Sprite gridGuideButtonSprite;
    private Sprite gearIconSprite;
    private Sprite yellowSunburstBackgroundSprite;
    private Sprite challengeSoftGlowSprite;
    private Sprite challengeGlassBoxSprite;
    private Sprite challengeGlassPlaySprite;
    private Sprite dailyCalendarCardSprite;
    private Sprite dailyRoundedCellSprite;
    private Sprite dailyTodayCellGradientSprite;
    private Sprite dailyPastClaimedCellSprite;
    private Sprite dailyFutureCellSprite;
    private Sprite dailyTodayClaimCardSprite;
    private Sprite dailyYellowIconBoxSprite;
    private Sprite dailyBlueGradientBtnSprite;
    private Sprite dailyAwesomeBtnSprite;
    private Sprite winBackdropGradientSprite;
    private Sprite winRadialSunburstSprite;
    private Sprite winGlassPillSprite;
    private Sprite winGlassCircleSprite;
    private Sprite winGlassCardSprite;
    private Sprite winDarkChipSprite;
    private Sprite winCrestRingSprite;
    private Sprite winCrestInnerDiscSprite;
    private Sprite winStarSprite;
    private Sprite winMilestoneFillSprite;
    private Sprite winGoldBtnSprite;
    private Sprite winWhiteBtnSprite;
    private Sprite winCrestGlowSprite;
    private Sprite failHeaderGradientSprite;
    private Sprite failBrokenHeartSprite;
    private Sprite failEmeraldBtnSprite;
    private Sprite profileSummaryGradientSprite;
    private Sprite profileGroupCardSprite;
    private Sprite profileHelpIconSprite;
    private Sprite profileAboutIconSprite;
    private Sprite profileTermsIconSprite;
    private Sprite profileMailIconSprite;
    private Sprite uiBackArrowSprite;
    private Sprite uiNextArrowSprite;
    private Sprite uiForwardChevronSprite;

#if UNITY_EDITOR
    void OnValidate()
    {
        AutoLoadCustomSpritesFromAssets();
    }

    void AutoLoadCustomSpritesFromAssets()
    {
        if (winnerIconSprite == null)
            winnerIconSprite = FindSpriteByKeyword("crown") ?? FindSpriteByKeyword("winner") ?? FindSpriteByKeyword("trophy");
        if (pauseAssetSprite == null)
            pauseAssetSprite = FindSpriteByKeyword("pause");
        if (settingsAssetSprite == null)
            settingsAssetSprite = FindSpriteByKeyword("settings");
        if (hintIconSprite == null)
            hintIconSprite = FindSpriteByKeyword("idea");
        if (gridGuideIconSprite == null)
            gridGuideIconSprite = FindSpriteByKeyword("grid (1)") ?? FindSpriteByKeyword("grid");
        if (eraserIconAssetSprite == null)
            eraserIconAssetSprite = FindSpriteByKeyword("clean-code") ?? FindSpriteByKeyword("clean icon") ?? FindSpriteByKeyword("clean");
        if (giftIconSprite == null)
            giftIconSprite = FindSpriteByKeyword("prize");
        if (userIconSprite == null)
            userIconSprite = FindSpriteByKeyword("user");
        if (coinIconSprite == null)
            coinIconSprite = FindSpriteByKeyword("star");
        if (homeIconSprite == null)
            homeIconSprite = FindSpriteByKeyword("home-button");
        if (dailyIconSprite == null)
            dailyIconSprite = FindSpriteByKeyword("calendar (1)");
    }

    Sprite FindSpriteByKeyword(string keyword)
    {
        string[] guids = UnityEditor.AssetDatabase.FindAssets("t:Sprite");
        foreach (string g in guids)
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(g);
            string fileName = System.IO.Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            if (fileName.Contains("restart") || fileName.Contains("return"))
                continue;
            Sprite sp = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp == null)
            {
                UnityEngine.Object[] subAssets = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path);
                for (int i = 0; i < subAssets.Length; i++)
                {
                    if (subAssets[i] is Sprite subSprite)
                    {
                        sp = subSprite;
                        break;
                    }
                }
            }
            if (sp != null && fileName.Contains(keyword.ToLowerInvariant()))
                return sp;
        }
        return null;
    }
#endif

    void Awake()
    {
        Instance = this;
        ConfigureCrispRenderingQuality();
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = Mathf.Clamp(
            Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value), 60, 120);

#if UNITY_EDITOR
        AutoLoadCustomSpritesFromAssets();
#endif

        bool schemaResetTriggered = false;
        if (PlayerPrefs.GetInt(PrefSaveSchemaVersionKey, 0) < CURRENT_SAVE_SCHEMA_VERSION)
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.SetInt(PrefSaveSchemaVersionKey, CURRENT_SAVE_SCHEMA_VERSION);
            PlayerPrefs.SetInt(PrefHasCompletedFirstLaunchKey, 0);
            PlayerPrefs.SetInt(PrefDailyStreakCountKey, 0);
            PlayerPrefs.SetString(PrefLastDailyClaimDateKey, string.Empty);
            PlayerPrefs.SetInt(PrefDailyStreakGoalCycleKey, 0);
            PlayerPrefs.SetInt(PrefHintsCountKey, 0);
            PlayerPrefs.SetInt(PrefGridsCountKey, 0);
            PlayerPrefs.SetInt(PrefCleanCountKey, 0);
            PlayerPrefs.SetInt(PrefCoinsCountKey, 0);
            PlayerPrefs.SetInt(PrefTutorialTapDoneKey, 0);
            PlayerPrefs.SetInt(PrefTutorialL2TooltipDoneKey, 0);
            PlayerPrefs.SetInt(PrefTutorialHintDoneKey, 0);
            PlayerPrefs.SetInt(PrefTutorialGridDoneKey, 0);
            PlayerPrefs.SetInt(PrefTutorialCleanDoneKey, 0);
            PlayerPrefs.SetInt(PrefTutorialHintGrantedKey, 0);
            PlayerPrefs.SetInt(PrefTutorialGridGrantedKey, 0);
            PlayerPrefs.SetInt(PrefTutorialCleanGrantedKey, 0);
            PlayerPrefs.Save();

            currentLevel = 1;
            playerCoins = 0;
            remainingHints = 0;
            remainingGridGuides = 0;
            challengeRunCount = 0;
            eraserFreeUseLevel = 0;
            rewardEraserCount = 0;
            isCurrentChallengeUnlocked = false;
            hasStartedCurrentCampaignSession = false;
            hasMadeCampaignMove = false;
            hasInMemoryCampaignSession = false;
            loadedCampaignLevel = -1;
            lastGeneratedLevel = -1;
            lockedLevelSeed = 0;
            cachedCampaignDb = null;
            campaignDbLoaded = false;
            activeChallengeInitialSnapshot = null;
            schemaResetTriggered = true;
        }

        bool hasExistingSave = !schemaResetTriggered && HasExistingSavedProgress();
        bool isFreshStart = schemaResetTriggered || resetToLevel1Now || !hasExistingSave;
        if (resetToLevel1Now && !schemaResetTriggered)
        {
            PlayerPrefs.DeleteAll();
            PlayerPrefs.SetInt(PrefSaveSchemaVersionKey, CURRENT_SAVE_SCHEMA_VERSION);
            PlayerPrefs.SetInt(PrefHasCompletedFirstLaunchKey, 0);
            PlayerPrefs.SetInt(PrefDailyStreakCountKey, 0);
            PlayerPrefs.SetString(PrefLastDailyClaimDateKey, string.Empty);
            PlayerPrefs.SetInt(PrefDailyStreakGoalCycleKey, 0);
            PlayerPrefs.SetInt(PrefHintsCountKey, 0);
            PlayerPrefs.SetInt(PrefGridsCountKey, 0);
            PlayerPrefs.SetInt(PrefCleanCountKey, 0);
            PlayerPrefs.SetInt(PrefCoinsCountKey, 0);
            PlayerPrefs.SetInt(PrefTutorialTapDoneKey, 0);
            PlayerPrefs.SetInt(PrefTutorialL2TooltipDoneKey, 0);
            PlayerPrefs.SetInt(PrefTutorialHintDoneKey, 0);
            PlayerPrefs.SetInt(PrefTutorialGridDoneKey, 0);
            PlayerPrefs.SetInt(PrefTutorialCleanDoneKey, 0);
            PlayerPrefs.SetInt(PrefTutorialHintGrantedKey, 0);
            PlayerPrefs.SetInt(PrefTutorialGridGrantedKey, 0);
            PlayerPrefs.SetInt(PrefTutorialCleanGrantedKey, 0);
            PlayerPrefs.Save();
        }

        playerSaveService = new PlayerSaveService(new UnityPlayerSaveStore());
        PlayerSaveData savedProgress = playerSaveService.LoadOrMigrate(isFreshStart);
        resetToLevel1Now = false;

        if (isFreshStart)
        {
            currentLevel = 1;
            remainingHints = 0;
            remainingGridGuides = 0;
            playerCoins = 0;
            challengeRunCount = 0;
            eraserFreeUseLevel = 0;
            rewardEraserCount = 0;
            isCurrentChallengeUnlocked = false;
            hapticsEnabled = savedProgress.hapticsEnabled;
            soundEffectsEnabled = savedProgress.soundEffectsEnabled;
            SaveProgress(1);
        }
        else
        {
            LoadProgress(true);

            if (!PlayerPrefs.HasKey(PrefHasCompletedFirstLaunchKey) && currentLevel > 1)
            {
                PlayerPrefs.SetInt(PrefHasCompletedFirstLaunchKey, 1);
                PlayerPrefs.Save();
            }

            if (currentLevel >= 6)
                MarkAllTutorialsDone();
        }

        audioFeedback = GetComponent<LegacyAudioFeedback>();
        if (audioFeedback == null)
            audioFeedback = gameObject.AddComponent<LegacyAudioFeedback>();
        audioFeedback.SetEnabled(soundEffectsEnabled);
    }

    static bool HasExistingSavedProgress()
    {
        return PlayerPrefs.HasKey("SnakePuzzle_Save_v1")
            || PlayerPrefs.HasKey("SnakePuzzle_Level")
            || PlayerPrefs.HasKey("SnakePuzzle_Coins")
            || PlayerPrefs.HasKey("SnakePuzzle_Hints")
            || PlayerPrefs.HasKey("SnakePuzzle_Grids")
            || PlayerPrefs.HasKey(PrefHasCompletedFirstLaunchKey);
    }

    static void MarkAllTutorialsDone()
    {
        PlayerPrefs.SetInt(PrefTutorialTapDoneKey, 1);
        PlayerPrefs.SetInt(PrefTutorialL2TooltipDoneKey, 1);
        PlayerPrefs.SetInt(PrefTutorialHintDoneKey, 1);
        PlayerPrefs.SetInt(PrefTutorialGridDoneKey, 1);
        PlayerPrefs.SetInt(PrefTutorialCleanDoneKey, 1);
        PlayerPrefs.Save();
    }

    [ContextMenu("Reset Fresh First-Launch Progress")]
    public void ResetFreshFirstLaunchProgress()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();

        resetToLevel1Now = false;
        currentLevel = 1;
        lives = 3;
        remainingHints = 0;
        remainingGridGuides = 0;
        playerCoins = 0;
        challengeRunCount = 0;
        eraserFreeUseLevel = 0;
        rewardEraserCount = 0;
        isCurrentChallengeUnlocked = false;
        hasStartedCurrentCampaignSession = false;
        hasMadeCampaignMove = false;
        hasInMemoryCampaignSession = false;

        if (!Application.isPlaying)
            return;

        playerSaveService = playerSaveService ?? new PlayerSaveService(new UnityPlayerSaveStore());
        playerSaveService.LoadOrMigrate(true);
        playerCoins = 0;
        currentLevel = 1;
        remainingHints = 0;
        remainingGridGuides = 0;
        SaveProgress(1);

        PlayerPrefs.SetInt(PrefSaveSchemaVersionKey, CURRENT_SAVE_SCHEMA_VERSION);
        PlayerPrefs.SetInt(PrefHasCompletedFirstLaunchKey, 1);
        PlayerPrefs.Save();

        HideAllHomeAndMenuScreens();
        isPaused = false;
        isChallengeMode = false;
        hasStartedCurrentCampaignSession = true;
        LoadLevel(1);
    }

    void Start()
    {
        SetupCamera();
        AutoFixAndStyleCanvasUI();
        bool hasCompletedFirstLaunch = PlayerPrefs.GetInt(PrefHasCompletedFirstLaunchKey, 0) == 1;
        if (!hasCompletedFirstLaunch)
        {
            PlayerPrefs.SetInt(PrefHasCompletedFirstLaunchKey, 1);
            PlayerPrefs.Save();
            HideAllHomeAndMenuScreens();
            isPaused = false;
            isChallengeMode = false;
            hasStartedCurrentCampaignSession = true;
            LoadLevel(1);
            RefreshGameplayBannerVisibility();
            return;
        }

        hasStartedCurrentCampaignSession = false;
        LoadLevel(currentLevel);
        OpenHomeScreen();
        RefreshGameplayBannerVisibility();
    }

    void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
            SaveUnfinishedActiveRunSnapshot();
    }

    void OnApplicationQuit()
    {
        SaveUnfinishedActiveRunSnapshot();
    }

    void LoadProgress(bool applySavedLevel = true)
    {
        playerSaveService = playerSaveService ?? new PlayerSaveService(new UnityPlayerSaveStore());
        PlayerSaveData savedProgress = playerSaveService.LoadOrMigrate(false);

        if (applySavedLevel)
            currentLevel = Mathf.Max(1, savedProgress.currentLevel);

        remainingHints = Mathf.Max(0, PlayerPrefs.HasKey(PrefHintsCountKey)
            ? PlayerPrefs.GetInt(PrefHintsCountKey, savedProgress.hints)
            : savedProgress.hints);
        remainingGridGuides = Mathf.Max(0, PlayerPrefs.HasKey(PrefGridsCountKey)
            ? PlayerPrefs.GetInt(PrefGridsCountKey, savedProgress.gridGuides)
            : savedProgress.gridGuides);
        rewardEraserCount = Mathf.Max(0, PlayerPrefs.GetInt(PrefCleanCountKey, 0));
        playerCoins = Mathf.Max(0, PlayerPrefs.HasKey(PrefCoinsCountKey)
            ? PlayerPrefs.GetInt(PrefCoinsCountKey, savedProgress.coins)
            : savedProgress.coins);
        challengeRunCount = Mathf.Max(0, savedProgress.challengeRunCount);
        eraserFreeUseLevel = savedProgress.eraserFreeUseLevel;
        isCurrentChallengeUnlocked = savedProgress.challengeUnlocked;
        hapticsEnabled = savedProgress.hapticsEnabled;
        soundEffectsEnabled = savedProgress.soundEffectsEnabled;
        if (audioFeedback != null)
            audioFeedback.SetEnabled(soundEffectsEnabled);
    }

    void SaveProgress()
    {
        SaveProgress(currentLevel);
    }

    void SaveProgress(int levelToSave)
    {
        currentLevel = Mathf.Max(1, currentLevel);
        remainingHints = Mathf.Max(0, remainingHints);
        remainingGridGuides = Mathf.Max(0, remainingGridGuides);
        rewardEraserCount = Mathf.Max(0, rewardEraserCount);
        playerCoins = Mathf.Max(0, playerCoins);
        challengeRunCount = Mathf.Max(0, challengeRunCount);

        playerSaveService = playerSaveService ?? new PlayerSaveService(new UnityPlayerSaveStore());
        playerSaveService.Save(new PlayerSaveData
        {
            currentLevel = Mathf.Max(1, levelToSave),
            hints = remainingHints,
            gridGuides = remainingGridGuides,
            coins = playerCoins,
            challengeRunCount = challengeRunCount,
            eraserFreeUseLevel = eraserFreeUseLevel,
            challengeUnlocked = isCurrentChallengeUnlocked,
            hapticsEnabled = hapticsEnabled,
            soundEffectsEnabled = soundEffectsEnabled
        });

        PlayerPrefs.SetInt(PrefHintsCountKey, remainingHints);
        PlayerPrefs.SetInt(PrefGridsCountKey, remainingGridGuides);
        PlayerPrefs.SetInt(PrefCleanCountKey, rewardEraserCount);
        PlayerPrefs.SetInt(PrefCoinsCountKey, playerCoins);
        PlayerPrefs.Save();
    }

    // Point 3: Tactile Haptic Feedback
    public void TriggerHaptic(bool heavyImpact)
    {
        if (!hapticsEnabled) return;
        float now = Time.unscaledTime;
        if (now - lastHapticTriggerTime < 0.045f) return;
        lastHapticTriggerTime = now;

#if UNITY_ANDROID && !UNITY_EDITOR
        EnsureAndroidVibratorInitialized();
        if (androidVibrator == null) return;

        long durationMs = heavyImpact ? 38L : 20L;
        int amplitude = androidHasAmplitudeControl ? (heavyImpact ? 220 : 140) : -1;

        if (androidSdkInt >= 26 && androidVibrationEffectClass != null)
        {
            try
            {
                using (AndroidJavaObject oneshot = androidVibrationEffectClass.CallStatic<AndroidJavaObject>(
                    "createOneShot", durationMs, amplitude))
                {
                    if (oneshot != null)
                    {
                        androidVibrator.Call("vibrate", oneshot);
                        return;
                    }
                }
            }
            catch
            {
            }
        }

        try
        {
            androidVibrator.Call("vibrate", durationMs);
        }
        catch
        {
            if (heavyImpact)
                Handheld.Vibrate();
        }
#elif UNITY_IOS && !UNITY_EDITOR
        if (heavyImpact)
            Handheld.Vibrate();
#endif
    }

    public void TriggerVictoryHaptic()
    {
        if (!hapticsEnabled) return;
        lastHapticTriggerTime = Time.unscaledTime;

#if UNITY_ANDROID && !UNITY_EDITOR
        EnsureAndroidVibratorInitialized();
        if (androidVibrator == null) return;

        long[] timings = { 0L, 25L, 55L, 42L };
        int[] amplitudes = { 0, 165, 0, 235 };

        if (androidSdkInt >= 26 && androidVibrationEffectClass != null)
        {
            try
            {
                using (AndroidJavaObject wave = androidHasAmplitudeControl
                    ? androidVibrationEffectClass.CallStatic<AndroidJavaObject>("createWaveform", timings, amplitudes, -1)
                    : androidVibrationEffectClass.CallStatic<AndroidJavaObject>("createWaveform", timings, -1))
                {
                    if (wave != null)
                    {
                        androidVibrator.Call("vibrate", wave);
                        return;
                    }
                }
            }
            catch
            {
                try
                {
                    using (AndroidJavaObject fallback = androidVibrationEffectClass.CallStatic<AndroidJavaObject>(
                        "createOneShot", 40L, androidHasAmplitudeControl ? 220 : -1))
                    {
                        if (fallback != null)
                        {
                            androidVibrator.Call("vibrate", fallback);
                            return;
                        }
                    }
                }
                catch
                {
                }
            }
        }

        try
        {
            androidVibrator.Call("vibrate", timings, -1);
        }
        catch
        {
            Handheld.Vibrate();
        }
#elif UNITY_IOS && !UNITY_EDITOR
        Handheld.Vibrate();
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    void EnsureAndroidVibratorInitialized()
    {
        if (androidVibratorInitialized) return;
        try
        {
            using (AndroidJavaClass versionClass = new AndroidJavaClass("android.os.Build$VERSION"))
                androidSdkInt = versionClass.GetStatic<int>("SDK_INT");

            using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            {
                if (activity == null)
                    return;

                androidVibratorInitialized = true;
                AndroidJavaObject vib = null;
                if (androidSdkInt >= 31)
                {
                    try
                    {
                        using (AndroidJavaObject vibMgr = activity.Call<AndroidJavaObject>("getSystemService", "vibrator_manager"))
                        {
                            if (vibMgr != null)
                                vib = vibMgr.Call<AndroidJavaObject>("getDefaultVibrator");
                        }
                    }
                    catch
                    {
                        vib = null;
                    }
                }

                if (vib == null)
                    vib = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");

                if (vib != null)
                {
                    bool hasVib = true;
                    try { hasVib = vib.Call<bool>("hasVibrator"); } catch { }
                    if (hasVib)
                    {
                        androidVibrator = vib;
                        if (androidSdkInt >= 26)
                        {
                            try { androidHasAmplitudeControl = vib.Call<bool>("hasAmplitudeControl"); } catch { }
                        }
                    }
                }
            }

            if (androidSdkInt >= 26)
                androidVibrationEffectClass = new AndroidJavaClass("android.os.VibrationEffect");
        }
        catch
        {
            androidVibratorInitialized = true;
            androidVibrator = null;
        }
    }
#endif

    public void PlayBlockedSound()
    {
        if (audioFeedback != null)
            audioFeedback.PlayBlocked();
    }

    void PlayButtonSound()
    {
        if (audioFeedback != null)
            audioFeedback.PlayButton();
    }

    public void PlayEscapeSound()
    {
        if (audioFeedback != null)
            audioFeedback.PlayEscape();
    }

    public void PlayBoosterSound()
    {
        if (audioFeedback != null)
            audioFeedback.PlayBooster();
    }

    public void PlayEraseSound()
    {
        if (audioFeedback != null)
            audioFeedback.PlayErase();
    }

    public void PlayCoinSound()
    {
        if (audioFeedback != null)
            audioFeedback.PlayCoinCollect();
    }

    public void PlayGameOverSound()
    {
        if (audioFeedback != null)
            audioFeedback.PlayGameOver();
    }

    void AddCoins(int amount)
    {
        playerCoins = (int)System.Math.Min(int.MaxValue, (long)playerCoins + amount);
        SaveProgress();
        UpdateCoinAndHintUI();
    }

    void Update()
    {
        UpdateResponsiveCanvasLayout();
        RefreshGameplayBannerVisibility();
        UpdateHomeAnimations();
        UpdateTutorialVisuals();
        if (levelProgressFill != null)
        {
            float clampedUnscaled = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (Mathf.Abs(currentLevelProgressDisplay - targetLevelProgress) > 0.0002f)
            {
                currentLevelProgressDisplay = Mathf.MoveTowards(
                    currentLevelProgressDisplay, targetLevelProgress, clampedUnscaled * 8f);
            }
            SetUniformProgressBarFill(levelProgressFill, currentLevelProgressDisplay);
        }

        for (int i = 0; i < activeSunburstRays.Count; i++)
        {
            if (activeSunburstRays[i] != null && activeSunburstRays[i].gameObject.activeInHierarchy)
            {
                activeSunburstRays[i].Rotate(0f, 0f, -26f * Time.unscaledDeltaTime);
            }
        }

        if (winModalObj != null && winModalObj.activeInHierarchy)
        {
            float unscaledT = Time.unscaledTime;
            if (winCrestRect != null)
            {
                winCrestRect.anchoredPosition = winCrestBasePos +
                    new Vector2(0f, Mathf.Sin(unscaledT * 2.1f) * 9f);
            }
            if (winCrestHaloRect != null)
            {
                float haloPulse = 0.94f + (Mathf.Sin(unscaledT * 2.4f) * 0.5f + 0.5f) * 0.14f;
                winCrestHaloRect.localScale = Vector3.one * haloPulse;
            }
            if (winCrestHaloImage != null)
            {
                Color haloCol = winCrestHaloImage.color;
                haloCol.a = 0.55f + (Mathf.Sin(unscaledT * 2.4f) * 0.5f + 0.5f) * 0.35f;
                winCrestHaloImage.color = haloCol;
            }
            if (winMilestoneProgressFill != null)
            {
                float clampedUnscaled = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                if (Mathf.Abs(currentWinMilestoneProgressDisplay - targetWinMilestoneProgress) > 0.0002f)
                {
                    currentWinMilestoneProgressDisplay = Mathf.MoveTowards(
                        currentWinMilestoneProgressDisplay,
                        targetWinMilestoneProgress,
                        clampedUnscaled * 1.4f);
                }
                SetUniformProgressBarFill(winMilestoneProgressFill, currentWinMilestoneProgressDisplay);
            }
        }

        if (gameOverModalObj != null && gameOverModalObj.activeInHierarchy && failHeartPlateRect != null)
        {
            float cycle = Mathf.Repeat(Time.unscaledTime * 0.5f, 1f);
            float heartScale = 1f;
            float heartRot = 0f;
            if (cycle < 0.25f)
            {
                float wave = Mathf.Sin((cycle / 0.25f) * Mathf.PI);
                heartScale = 1f + 0.08f * wave;
                heartRot = -3f * wave;
            }
            else if (cycle >= 0.50f && cycle < 0.75f)
            {
                float wave = Mathf.Sin(((cycle - 0.50f) / 0.25f) * Mathf.PI);
                heartScale = 1f + 0.06f * wave;
                heartRot = 3f * wave;
            }
            failHeartPlateRect.localScale = Vector3.one * heartScale;
            failHeartPlateRect.localRotation = Quaternion.Euler(0f, 0f, heartRot);
        }

        boardCameraController.TickReveal(
            Camera.main,
            isPaused,
            IsAnyMenuOverlayOpen(),
            Time.unscaledDeltaTime,
            levelGeneration);
        isBoardIntroPlaying = boardCameraController.IsRevealPlaying;

        if (isPaused) return;
        if (homeScreenObj != null && homeScreenObj.activeSelf) return;

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame
            && (challengesScreenObj == null || !challengesScreenObj.activeSelf)
            && (dailyRewardsScreenObj == null || !dailyRewardsScreenObj.activeSelf)
            && (profileScreenObj == null || !profileScreenObj.activeSelf))
        {
            SaveUnfinishedActiveRunSnapshot();
            OpenHomeScreen();
            return;
        }

        if (activeSnakes.Count > 0 && !pendingVictoryReady && !isBoardIntroPlaying)
            levelElapsedTime += Time.deltaTime;

        // Point 9: 3-Minute Timer + 50% Timer Completed Ad Offer Popup
        if (isTimerActive && activeSnakes.Count > 0 && !pendingVictoryReady && !isBoardIntroPlaying)
        {
            timeRemaining -= Time.deltaTime;

            bool showHalfTimeOffer = !isChallengeMode || activeChallengeMode == ChallengeMode.Daily;
            if (showHalfTimeOffer && !halfTimePopupShown && timeRemaining <= (totalTimerDuration * 0.5f) && timeRemaining > 2f)
            {
                halfTimePopupShown = true;
                isPaused = true;
                if (halfTimeAdModalObj != null)
                {
                    halfTimeAdModalObj.SetActive(true);
                    halfTimeAdModalObj.transform.SetAsLastSibling();
                }
                return;
            }

            if (timeRemaining <= 0f)
            {
                timeRemaining = 0f;
                isTimerActive = false;
                if (isChallengeMode)
                {
                    isChallengeRunTerminated = true;
                    ClearSavedChallengeSnapshot(activeChallengeMode);
                }
                else
                {
                    ClearUnfinishedCampaignSnapshot();
                }
                currentFailReason = FailReason.TimeExpired;
                UpdateTimerUI();
                StartCoroutine(ShowGameOverModalAfterDelay(levelGeneration));
                return;
            }
            UpdateTimerUI();
        }

        if (isBoardIntroPlaying || isBoosterSpotlightActive || isWinCelebrationActive || pendingVictoryReady || Time.frameCount <= suppressBoardInputUntilFrame)
            return;

        Camera activeCam = Camera.main;
        if (activeCam == null) return;

        boardCameraController.TickInputAndCamera(
            activeCam,
            IsActivePointerOverUI,
            Time.unscaledDeltaTime,
            out bool allowTap,
            out Vector2 tapScreenPos);

        if (allowTap)
        {
            Vector3 mouseWorld = activeCam.ScreenToWorldPoint(tapScreenPos);
            Vector2 tapPt = new Vector2(mouseWorld.x, mouseWorld.y);

            SnakeController closestSnake = null;
            float bestDist = currentSpacing * 0.58f;

            for (int i = 0; i < activeSnakes.Count; i++)
            {
                SnakeController sc = activeSnakes[i];
                if (sc == null || sc.isMoving || sc.isExiting || sc.isCleared) continue;

                float d = sc.GetDistanceToPoint(tapPt);
                if (d < bestDist)
                {
                    bestDist = d;
                    closestSnake = sc;
                }
            }

            if (closestSnake != null)
            {
                if (isTapTutorialActive && CheckPathClearAndDistance(closestSnake, out _))
                    CompleteTapTutorialSmoothly();
                MarkCampaignMovePerformed();
                if (isEraserSelectionActive)
                    EraseSelectedSnake(closestSnake);
                else
                    closestSnake.TriggerTap();
            }
        }
    }

    void LateUpdate()
    {
        RefreshGameplayBannerVisibility();
    }

    static bool IsActivePointerOverUI()
    {
        if (EventSystem.current == null) return false;
        Touchscreen ts = Touchscreen.current;
        if (ts != null)
        {
            bool anyTouchActive = false;
            var touches = ts.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                var touch = touches[i];
                if (!touch.press.isPressed && !touch.press.wasReleasedThisFrame)
                    continue;
                anyTouchActive = true;
                if (EventSystem.current.IsPointerOverGameObject(touch.touchId.ReadValue()))
                    return true;
            }
            if (anyTouchActive)
                return false;
        }
        return EventSystem.current.IsPointerOverGameObject();
    }

    void HandlePinchZoomAndPan()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        boardCameraController.TickInputAndCamera(cam, IsActivePointerOverUI, Time.unscaledDeltaTime, out _, out _);
    }

    void ClampCameraPan(Camera cam)
    {
        if (cam == null) return;
        if (cam.orthographicSize >= defaultOrthoSize - 0.05f)
            cam.transform.position = defaultCamPos;
    }

    void UpdateResetZoomButtonVisibility(Camera cam)
    {
        if (resetZoomBtnObj != null && cam != null)
            resetZoomBtnObj.SetActive(cam.orthographicSize < defaultOrthoSize * 0.88f - 0.08f);
    }

    public void ResetCameraZoom()
    {
        boardCameraController.ResetZoom(Camera.main, false);
        if (resetZoomBtnObj != null) resetZoomBtnObj.SetActive(false);
    }

    static void ConfigureCrispTexture(Texture2D tex)
    {
        if (tex == null) return;
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.anisoLevel = 1;
    }

    void EnsureCrispSerializedSpriteTextures()
    {
        Sprite[] customSprites =
        {
            winnerIconSprite,
            pauseAssetSprite,
            settingsAssetSprite,
            hintIconSprite,
            gridGuideIconSprite,
            eraserIconAssetSprite,
            giftIconSprite,
            userIconSprite,
            coinIconSprite,
            homeIconSprite,
            dailyIconSprite
        };
        for (int i = 0; i < customSprites.Length; i++)
        {
            if (customSprites[i] != null && customSprites[i].texture != null)
                ConfigureCrispTexture(customSprites[i].texture);
        }
    }

    void ConfigureCrispRenderingQuality()
    {
        QualitySettings.globalTextureMipmapLimit = 0;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
        QualitySettings.antiAliasing = 4;

        if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is
            UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset urpAsset)
        {
            urpAsset.renderScale = 1.0f;
            urpAsset.msaaSampleCount = 4;
        }

        EnsureCrispSerializedSpriteTextures();
    }

    void SetupCamera()
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.white;
            cam.orthographic = true;
            cam.allowMSAA = true;
            cam.orthographicSize = defaultOrthoSize;
            cam.transform.position = defaultCamPos;
        }
    }

    void AutoFixAndStyleCanvasUI()
    {
        GameObject canvasObj = GameObject.Find("Canvas");
        if (canvasObj == null) return;

        Image canvasBg = canvasObj.GetComponent<Image>();
        if (canvasBg != null) canvasBg.enabled = false;

        Canvas c = canvasObj.GetComponent<Canvas>();
        if (c != null)
        {
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.pixelPerfect = false;
        }

        if (canvasObj.GetComponent<GraphicRaycaster>() == null)
            canvasObj.AddComponent<GraphicRaycaster>();
        CanvasScaler cs = canvasObj.GetComponent<CanvasScaler>();
        if (cs == null)
            cs = canvasObj.AddComponent<CanvasScaler>();
        if (cs != null)
        {
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1080, 1920);
            cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            cs.matchWidthOrHeight = 0.5f;
            cs.referencePixelsPerUnit = 100f;
        }

        string[] unwantedHUD = { "TopRestartButton", "TopCoinWallet", "BottomChallengeBtn", "ChallengeHubModal" };
        foreach (string u in unwantedHUD)
        {
            Transform tr = canvasObj.transform.Find(u);
            if (tr != null) Destroy(tr.gameObject);
        }

        if (levelText == null) levelText = canvasObj.transform.Find("LevelTitleText")?.GetComponent<TextMeshProUGUI>();
        if (difficultyText == null) difficultyText = canvasObj.transform.Find("DifficultyText")?.GetComponent<TextMeshProUGUI>();
        if (snakeCountText == null) snakeCountText = canvasObj.transform.Find("SnakeCountText")?.GetComponent<TextMeshProUGUI>();
        if (heartsContainer == null) heartsContainer = canvasObj.transform.Find("HeartsContainer");
        if (nextLevelButton == null) nextLevelButton = canvasObj.transform.Find("NextLevelButton")?.GetComponent<Button>();
        if (hintButton == null) hintButton = canvasObj.transform.Find("HintButton")?.GetComponent<Button>();

        if (nextLevelButton != null) nextLevelButton.gameObject.SetActive(false);

        activeSunburstRays.Clear();
        lastDisplayedTimerSeconds = -1;
        lastDisplayedSnakeCount = -1;
        tutorialTapRootRect = null;
        EnsureCrispSerializedSpriteTextures();
        uiRoundedRectSprite = CreateSdfRoundedRectSprite(256, 44f);
        uiPillSprite = CreateSdfPillSprite(256, 124f);
        uiCircleSprite = CreateSdfCircleSprite(256);
        homePlayButtonGradientSprite = CreateHomePlayButtonSprite(256, 256);
        pillSprite = uiPillSprite;
        pillShadowSprite = uiPillSprite;
        roundedCardSprite = uiRoundedRectSprite;
        circleSprite = uiCircleSprite;
        crispHeartSprite = CreatePlump3DHeartSprite(256, false);
        brokenHeart3DSprite = CreatePlump3DHeartSprite(256, true);
        goldCoinSprite = coinIconSprite != null ? coinIconSprite : CreateGoldStarCoinSprite(256);
        yellowSunburstCardSprite = CreateYellowSunburstSprite(512, 512, false);
        yellowSunburstBackgroundSprite = yellowSunburstCardSprite;
        sunburstRaysOverlaySprite = CreateRotatingSunburstRaysSprite(512);
        videoAdIconSprite = CreateVideoAdClapperSprite(256);
        snakeCountIconSprite = CreateCrispSnakeBadgeIcon(256);
        calendarBadgeSprite = CreateCalendarIconSprite(256);
        friendsTrophySprite = CreateTrophyIconSprite(256);
        gridGuideButtonSprite = gridGuideIconSprite != null ? gridGuideIconSprite : CreateGridGuideRulerButtonSprite(256);
        eraserIconSprite = eraserIconAssetSprite != null ? eraserIconAssetSprite : CreateEraserIconSprite(256);
        gearIconSprite = settingsAssetSprite != null ? settingsAssetSprite : CreateGearIconSprite(256);
        challengeSoftGlowSprite = CreateSoftRadialGlowSprite(256, 0.08f);
        challengeGlassBoxSprite = CreateRoundedBoxSprite(
            256, 256, 56f, new Color(1f, 1f, 1f, 0.22f), new Color(1f, 1f, 1f, 0.22f),
            new Color(1f, 1f, 1f, 0.42f), 4f, false);
        challengeGlassPlaySprite = CreateSdfGradientPillSprite(
            new Color(1f, 1f, 1f, 0.18f), new Color(1f, 1f, 1f, 0.18f),
            new Color(1f, 1f, 1f, 0.45f), 3f, false);
        dailyCalendarCardSprite = CreateRoundedBoxSprite(
            256, 256, 44f, new Color(0.973f, 0.980f, 0.988f), new Color(0.973f, 0.980f, 0.988f),
            new Color(0.886f, 0.910f, 0.941f), 2f, false);
        dailyRoundedCellSprite = uiRoundedRectSprite;
        dailyTodayCellGradientSprite = CreateRoundedBoxSprite(
            256, 256, 44f, new Color(0.145f, 0.773f, 1f), new Color(0.114f, 0.435f, 0.949f),
            Color.clear, 0f, true);
        dailyPastClaimedCellSprite = CreateRoundedBoxSprite(
            256, 256, 44f, new Color(0.925f, 0.992f, 0.961f), new Color(0.925f, 0.992f, 0.961f),
            new Color(0.655f, 0.953f, 0.816f), 3f, false);
        dailyFutureCellSprite = CreateRoundedBoxSprite(
            256, 256, 44f, Color.white, Color.white,
            new Color(0.886f, 0.910f, 0.941f), 3f, false);
        dailyTodayClaimCardSprite = CreateRoundedBoxSprite(
            256, 256, 44f, new Color(1f, 0.984f, 0.922f), new Color(0.996f, 0.953f, 0.780f),
            new Color(0.992f, 0.902f, 0.541f), 2f, true);
        dailyYellowIconBoxSprite = CreateRoundedBoxSprite(
            256, 256, 44f, new Color(0.984f, 0.749f, 0.141f), new Color(0.984f, 0.749f, 0.141f),
            Color.clear, 0f, false);
        dailyBlueGradientBtnSprite = CreateSdfGradientPillSprite(
            new Color(0.145f, 0.773f, 1f), new Color(0.114f, 0.435f, 0.949f),
            Color.clear, 0f, false);
        dailyAwesomeBtnSprite = dailyBlueGradientBtnSprite;
        winBackdropGradientSprite = CreateVictoryBackdropGradientSprite(128, 256);
        winRadialSunburstSprite = CreateRadialSunburstRaysSprite(512, 18);
        winGlassPillSprite = CreateSdfGradientPillSprite(
            new Color(1f, 1f, 1f, 0.16f), new Color(1f, 1f, 1f, 0.16f),
            new Color(1f, 1f, 1f, 0.25f), 3f, false);
        winGlassCircleSprite = uiCircleSprite;
        winGlassCardSprite = CreateRoundedBoxSprite(
            256, 256, 44f, new Color(1f, 1f, 1f, 0.16f), new Color(1f, 1f, 1f, 0.16f),
            new Color(1f, 1f, 1f, 0.25f), 2f, false);
        winDarkChipSprite = CreateRoundedBoxSprite(
            256, 256, 44f, new Color(0f, 0f, 0f, 0.20f), new Color(0f, 0f, 0f, 0.20f),
            new Color(1f, 1f, 1f, 0.10f), 2f, false);
        winCrestRingSprite = CreateCircleRingSprite(256, 0.89f, 0.96f, new Color(1f, 1f, 1f, 0.28f));
        winCrestInnerDiscSprite = CreateCircleGradientSprite(
            256, new Color(0.059f, 0.090f, 0.165f), new Color(0.118f, 0.106f, 0.294f));
        winCrestGlowSprite = CreateSoftRadialGlowSprite(256, 0.58f);
        winStarSprite = CreateFivePointStarSprite(256);
        winMilestoneFillSprite = CreateSdfGradientPillSprite(
            new Color(0.988f, 0.827f, 0.302f), new Color(0.204f, 0.827f, 0.600f),
            Color.clear, 0f, true);
        winGoldBtnSprite = CreateSdfGradientPillSprite(
            new Color(0.988f, 0.827f, 0.302f), new Color(0.984f, 0.573f, 0.235f),
            Color.clear, 0f, false);
        winWhiteBtnSprite = uiPillSprite;
        failHeaderGradientSprite = CreateTopRoundedHeaderSprite(
            256, 256, 44f,
            new Color(1.000f, 0.369f, 0.384f),
            new Color(0.957f, 0.247f, 0.369f),
            new Color(0.882f, 0.114f, 0.282f));
        failBrokenHeartSprite = CreateBrokenHeartSilhouetteSprite(256);
        failEmeraldBtnSprite = CreateSdfGradientPillSprite(
            new Color(0.063f, 0.725f, 0.506f),
            new Color(0.133f, 0.773f, 0.369f),
            Color.clear, 0f, false);
        profileSummaryGradientSprite = CreateRoundedBoxSprite(
            256, 256, 44f,
            new Color(0.145f, 0.773f, 1f),
            new Color(0.114f, 0.435f, 0.949f),
            Color.clear, 0f, true);
        profileGroupCardSprite = CreateRoundedBoxSprite(
            256, 256, 44f,
            Color.white,
            Color.white,
            new Color(0.886f, 0.910f, 0.941f, 0.75f), 2f, false);
        profileHelpIconSprite = CreateProfileBadgeGlyphSprite(256, 0);
        profileAboutIconSprite = CreateProfileBadgeGlyphSprite(256, 1);
        profileTermsIconSprite = CreateProfileBadgeGlyphSprite(256, 2);
        profileMailIconSprite = CreateProfileBadgeGlyphSprite(256, 3);
        uiBackArrowSprite = CreateDirectionalArrowSprite(256, true);
        uiNextArrowSprite = CreateDirectionalArrowSprite(256, false);
        uiForwardChevronSprite = CreateForwardChevronSprite(128);
        activeSunburstRays.Clear();

        if (winnerIconSprite == null) winnerIconSprite = friendsTrophySprite;

        // 1. Row 1 Center: Clean White Rounded Pill with Level Title + Inline Difficulty Badge
        SetupTopLevelDifficultyHeaderPill(canvasObj.transform);

        // 2. Row 1 Right: Soft Mint Pill with Snake Icon + Remaining Count
        if (snakeCountText != null)
        {
            GameObject countBg = EnsureCardBackground(
            snakeCountText.transform, canvasObj.transform, "CountBoxBG",
            new Vector2(1f, 1f), new Vector2(-128f, -96f), new Vector2(168f, 84f), uiPillSprite, true);
            snakeCountPill = countBg.transform;

            Transform iconTr = countBg.transform.Find("MiniSnakeIcon");
            GameObject iconObj = iconTr != null ? iconTr.gameObject : new GameObject("MiniSnakeIcon", typeof(RectTransform), typeof(Image));
            iconObj.transform.SetParent(countBg.transform, false);
            Image iconImg = iconObj.GetComponent<Image>();
            if (iconImg == null) iconImg = iconObj.AddComponent<Image>();
            iconImg.sprite = snakeCountIconSprite;
            iconImg.color = new Color(0.118f, 0.161f, 0.231f); // #1E293B
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            Image countBackground = countBg.GetComponent<Image>();
            if (countBackground != null)
            {
                countBackground.color = Color.white; // #FFFFFF
                countBackground.raycastTarget = false;
            }
            Outline countOutline = countBg.GetComponent<Outline>();
            if (countOutline == null) countOutline = countBg.AddComponent<Outline>();
            countOutline.effectColor = new Color(0.886f, 0.910f, 0.941f); // #E2E8F0
            countOutline.effectDistance = new Vector2(1.5f, -1.5f);
            Shadow countShadow = countBg.GetComponent<Shadow>();
            if (countShadow == null) countShadow = countBg.AddComponent<Shadow>();
            countShadow.effectColor = new Color(0.06f, 0.12f, 0.25f, 0.08f);
            countShadow.effectDistance = new Vector2(0f, -6f);

            RectTransform iconRt = iconObj.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.anchoredPosition = new Vector2(-36f, 0f);
            iconRt.sizeDelta = new Vector2(36f, 36f);

            snakeCountText.transform.SetParent(countBg.transform, false);
            RectTransform rt = snakeCountText.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(24f, 0f);
            rt.sizeDelta = new Vector2(76f, 54f);
            StyleBoldTMP(snakeCountText, 36f, new Color(0.04f, 0.07f, 0.14f));
        }

        // 3. Difficulty badge is hosted inline inside LevelHeaderPill (configured above).

        // 4. Row 2 Right: 3 Red Hearts aligned to right of Level Progress Bar
        if (heartsContainer != null)
        {
            RectTransform rt = heartsContainer.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(-132f, -212f);
            rt.sizeDelta = new Vector2(184f, 52f);

            Image containerImg = heartsContainer.GetComponent<Image>();
            if (containerImg != null) containerImg.enabled = false;

            heartImages.Clear();
            while (heartsContainer.childCount < 3)
            {
                GameObject newH = new GameObject(
                    $"Heart_{heartsContainer.childCount}", typeof(RectTransform), typeof(Image));
                newH.transform.SetParent(heartsContainer, false);
            }

            for (int i = 0; i < 3; i++)
            {
                Transform child = heartsContainer.GetChild(i);
                RectTransform hRt = child.GetComponent<RectTransform>();
                if (hRt != null)
                {
                    hRt.anchorMin = new Vector2(0.5f, 0.5f);
                    hRt.anchorMax = new Vector2(0.5f, 0.5f);
                    hRt.pivot = new Vector2(0.5f, 0.5f);
                    hRt.anchoredPosition = new Vector2((i - 1) * 58f, 0f);
                    hRt.sizeDelta = new Vector2(44f, 44f);
                    hRt.localScale = Vector3.one;
                }
                Image hImg = child.GetComponent<Image>();
                if (hImg == null) hImg = child.gameObject.AddComponent<Image>();
                hImg.sprite = crispHeartSprite;
                hImg.type = Image.Type.Simple;
                hImg.preserveAspect = true;
                heartImages.Add(hImg);
            }
        }

        // 5. Clean Top-Left Pause, Top-Right Settings & 3-Min Timer Pill
        SetupGameplayHudStrip(canvasObj.transform);
        SetupCleanGameplayHUD(canvasObj.transform);
        SetupLevelProgressBar(canvasObj.transform);

        // 6. Bottom Bar: Hint, grid visibility, and Grid Guide controls + active-play Banner Ad.
        SetupBottomHintAndGridGuideButtons(canvasObj.transform);
        SetupGameplayBannerAd(canvasObj.transform);

        // 7. Build All Yellow-Sunburst Popups & Screens
        BuildPraiseAndConfettiUI(canvasObj.transform);
        BuildPauseModal(canvasObj.transform);
        BuildSettingsModal(canvasObj.transform);
        BuildWinCelebrationModal(canvasObj.transform);
        BuildOutOfLivesModal(canvasObj.transform);
        BuildGetHintAdModal(canvasObj.transform);
        BuildGetGridGuideAdModal(canvasObj.transform);
        BuildHalfTimeRemoveTimerModal(canvasObj.transform);
        BuildEraserModal(canvasObj.transform);
        BuildHomeScreen(canvasObj.transform);
        BuildChallengesScreen(canvasObj.transform);
        BuildDailyChallengeEntryModal(canvasObj.transform);
        BuildHomeNoticeModal(canvasObj.transform);
        BuildFreeGiftPanel(canvasObj.transform);
        BuildDailyRewardsScreen(canvasObj.transform);
        BuildProfileScreen(canvasObj.transform);
        BuildGetFreeCoinsModal(canvasObj.transform);
        BuildMultiplayerComingSoonModal(canvasObj.transform);
        EnsureHelpAboutModalController(canvasObj.transform);
        BuildSimulatedAdOverlay(canvasObj.transform);
        RefreshFreeGiftPanel();

        Transform vigTr = canvasObj.transform.Find("DamageVignette");
        GameObject vigObj = vigTr != null ? vigTr.gameObject : new GameObject("DamageVignette");
        vigObj.transform.SetParent(canvasObj.transform, false);
        damageVignette = vigObj.GetComponent<Image>();
        if (damageVignette == null) damageVignette = vigObj.AddComponent<Image>();
        damageVignette.sprite = CreateVignetteSprite(128);
        damageVignette.color = new Color(0.95f, 0.15f, 0.20f, 0f);
        damageVignette.raycastTarget = false;
        RectTransform vigRt = vigObj.GetComponent<RectTransform>();
        vigRt.anchorMin = Vector2.zero;
        vigRt.anchorMax = Vector2.one;
        vigRt.sizeDelta = Vector2.zero;

        responsiveCanvas = c;
        responsiveCanvasScaler = cs;
        safeAreaAnchors.Clear();
        RegisterSafeAreaAnchors(canvasObj.transform as RectTransform);
        lastLayoutScreenWidth = -1;
        UpdateResponsiveCanvasLayout();
        CollectGameplayHudCanvasGroups(canvasObj.transform);
        BuildTutorialOverlays(canvasObj.transform);
        BuildLevel2TooltipOverlay(canvasObj.transform);
        SanitizeStrayCanvasPlaceholders(canvasObj.transform);

        foreach (Button button in canvasObj.GetComponentsInChildren<Button>(true))
            button.onClick.AddListener(PlayButtonSound);
    }

    void SetupGameplayHudStrip(Transform canvasTr)
    {
        Transform existing = canvasTr.Find("GameplayHudStrip");
        if (existing != null) Destroy(existing.gameObject);
    }

    void UpdateResponsiveCanvasLayout()
    {
        if (responsiveCanvas == null || responsiveCanvasScaler == null)
            return;

        responsiveCanvasScaler.matchWidthOrHeight = 0.5f;

        Rect safeArea = Screen.safeArea;
        if (safeArea.width <= 0f || safeArea.height <= 0f)
            safeArea = new Rect(0f, 0f, Screen.width, Screen.height);

        float scaleFactor = Mathf.Max(0.0001f, responsiveCanvas.scaleFactor);
        if (lastLayoutScreenWidth == Screen.width
            && lastLayoutScreenHeight == Screen.height
            && lastLayoutSafeArea == safeArea
            && Mathf.Approximately(lastLayoutScaleFactor, scaleFactor))
            return;

        float leftInset = safeArea.xMin / scaleFactor;
        float rightInset = (Screen.width - safeArea.xMax) / scaleFactor;
        float bottomInset = safeArea.yMin / scaleFactor;
        float topInset = (Screen.height - safeArea.yMax) / scaleFactor;

        for (int i = safeAreaAnchors.Count - 1; i >= 0; i--)
        {
            SafeAreaAnchor anchor = safeAreaAnchors[i];
            if (anchor.rectTransform == null)
            {
                safeAreaAnchors.RemoveAt(i);
                continue;
            }

            Vector2 position = anchor.basePosition;
            Vector2 size = anchor.baseSizeDelta;
            if (anchor.horizontalStretch)
            {
                position.x += (leftInset - rightInset) * 0.5f;
                size.x -= leftInset + rightInset;
            }
            else
            {
                position.x += Mathf.Lerp(leftInset, -rightInset, anchor.anchorPoint.x);
            }

            if (anchor.verticalStretch)
            {
                position.y += (bottomInset - topInset) * 0.5f;
                size.y -= bottomInset + topInset;
            }
            else
            {
                position.y += Mathf.Lerp(bottomInset, -topInset, anchor.anchorPoint.y);
            }

            anchor.rectTransform.anchoredPosition = position;
            if (anchor.rectTransform.GetComponent<ContentSizeFitter>() == null)
                anchor.rectTransform.sizeDelta = size;
        }

        if (levelHeaderPillRect != null)
            RebuildAndClampTopLevelHeaderPill();

        if (profileBodyRect != null)
        {
            profileBodyRect.offsetMin = new Vector2(40f + leftInset, 172f + bottomInset);
            profileBodyRect.offsetMax = new Vector2(-40f - rightInset, -148f - topInset);
        }

        if (challengesContentRect != null)
        {
            challengesContentRect.offsetMin = new Vector2(44f + leftInset, 76f + bottomInset);
            challengesContentRect.offsetMax = new Vector2(-44f - rightInset, -175f - topInset);
        }

        UpdateHomeFeatureCardsLayout(scaleFactor, leftInset, rightInset, topInset);
        UpdateDailyCalendarGridSizing();
        if (bannerAdController != null)
            bannerAdController.UpdateSafeAreaLayout(Screen.width / Mathf.Max(0.0001f, scaleFactor), leftInset, rightInset, bottomInset);

        lastLayoutScreenWidth = Screen.width;
        lastLayoutScreenHeight = Screen.height;
        lastLayoutSafeArea = safeArea;
        lastLayoutScaleFactor = scaleFactor;
    }

    void UpdateHomeFeatureCardsLayout(float scaleFactor, float leftInset, float rightInset, float topInset)
    {
        if (homeChallengeCardRect == null && homeFriendsCardRect == null)
            return;

        float safeScale = Mathf.Max(0.0001f, scaleFactor);
        float canvasWidth = Screen.width / safeScale;
        const float outerMargin = 50f;
        const float centerGap = 28f;
        float availWidth = canvasWidth - (outerMargin + leftInset) - (outerMargin + rightInset) - centerGap;
        float cardWidth = Mathf.Clamp(availWidth * 0.5f, 340f, 480f);
        const float cardHeight = 446f;
        float centerBiasX = (leftInset - rightInset) * 0.5f;
        float halfSpan = (cardWidth + centerGap) * 0.5f;
        float cardPosY = -492f - topInset;

        if (homeChallengeCardRect != null)
        {
            homeChallengeCardRect.anchoredPosition = new Vector2(centerBiasX - halfSpan, cardPosY);
            homeChallengeCardRect.sizeDelta = new Vector2(cardWidth, cardHeight);
        }
        if (homeFriendsCardRect != null)
        {
            homeFriendsCardRect.anchoredPosition = new Vector2(centerBiasX + halfSpan, cardPosY);
            homeFriendsCardRect.sizeDelta = new Vector2(cardWidth, cardHeight);
        }
    }

    void RegisterSafeAreaAnchors(RectTransform fullScreenParent)
    {
        if (fullScreenParent == null || fullScreenParent.GetComponent<LayoutGroup>() != null)
            return;

        for (int i = 0; i < fullScreenParent.childCount; i++)
        {
            RectTransform child = fullScreenParent.GetChild(i) as RectTransform;
            if (child == null)
                continue;

            bool isHomeFeatureCard = child == homeChallengeCardRect || child == homeFriendsCardRect;
            bool isManagedBannerDock = bannerAdController != null && child == bannerAdController.BannerRectTransform;
            bool fillsParent = child.anchorMin == Vector2.zero && child.anchorMax == Vector2.one;
            bool horizontalStretch = !Mathf.Approximately(child.anchorMin.x, child.anchorMax.x);
            bool verticalStretch = !Mathf.Approximately(child.anchorMin.y, child.anchorMax.y);
            if (!fillsParent && !verticalStretch && !isHomeFeatureCard && !isManagedBannerDock)
            {
                safeAreaAnchors.Add(new SafeAreaAnchor
                {
                    rectTransform = child,
                    basePosition = child.anchoredPosition,
                    baseSizeDelta = child.sizeDelta,
                    anchorPoint = new Vector2((child.anchorMin.x + child.anchorMax.x) * 0.5f, child.anchorMin.y),
                    horizontalStretch = horizontalStretch,
                    verticalStretch = verticalStretch
                });
            }

            if (fillsParent && child.GetComponent<LayoutGroup>() == null)
                RegisterSafeAreaAnchors(child);
        }
    }

    void SetupTopLevelDifficultyHeaderPill(Transform canvasTr)
    {
        if (canvasTr == null) return;

        int siblingIdx = levelText != null ? levelText.transform.GetSiblingIndex() : -1;
        if (levelText != null) levelText.transform.SetParent(canvasTr, false);
        if (difficultyText != null) difficultyText.transform.SetParent(canvasTr, false);

        Transform oldPill = canvasTr.Find("LevelHeaderPill");
        if (oldPill != null) Destroy(oldPill.gameObject);
        Transform oldDiffBg = canvasTr.Find("DiffBoxBG");
        if (oldDiffBg != null) Destroy(oldDiffBg.gameObject);

        levelHeaderPillObj = new GameObject(
            "LevelHeaderPill",
            typeof(RectTransform),
            typeof(Image),
            typeof(HorizontalLayoutGroup),
            typeof(ContentSizeFitter));
        levelHeaderPillObj.transform.SetParent(canvasTr, false);
        if (siblingIdx >= 0 && siblingIdx < canvasTr.childCount)
            levelHeaderPillObj.transform.SetSiblingIndex(siblingIdx);

        levelHeaderPillRect = levelHeaderPillObj.GetComponent<RectTransform>();
        levelHeaderPillRect.anchorMin = new Vector2(0.5f, 1f);
        levelHeaderPillRect.anchorMax = new Vector2(0.5f, 1f);
        levelHeaderPillRect.pivot = new Vector2(0.5f, 0.5f);
        levelHeaderPillRect.anchoredPosition = new Vector2(0f, -96f);
        levelHeaderPillRect.localScale = Vector3.one;

        levelHeaderPillBg = levelHeaderPillObj.GetComponent<Image>();
        ApplyPillStyle(levelHeaderPillBg, uiPillSprite, 70f);
        levelHeaderPillBg.color = Color.white; // #FFFFFF
        levelHeaderPillBg.raycastTarget = false;

        Outline outerOutline = levelHeaderPillObj.AddComponent<Outline>();
        outerOutline.effectColor = new Color(0.910f, 0.929f, 0.953f); // #E8EDF3
        outerOutline.effectDistance = new Vector2(1.5f, -1.5f);

        Shadow outerShadow = levelHeaderPillObj.AddComponent<Shadow>();
        outerShadow.effectColor = new Color(0.06f, 0.12f, 0.25f, 0.08f);
        outerShadow.effectDistance = new Vector2(0f, -6f);

        levelHeaderOuterLayout = levelHeaderPillObj.GetComponent<HorizontalLayoutGroup>();
        levelHeaderOuterLayout.padding = new RectOffset(28, 18, 12, 12);
        levelHeaderOuterLayout.spacing = 16f;
        levelHeaderOuterLayout.childAlignment = TextAnchor.MiddleCenter;
        levelHeaderOuterLayout.childControlWidth = true;
        levelHeaderOuterLayout.childControlHeight = true;
        levelHeaderOuterLayout.childForceExpandWidth = false;
        levelHeaderOuterLayout.childForceExpandHeight = false;

        ContentSizeFitter outerFitter = levelHeaderPillObj.GetComponent<ContentSizeFitter>();
        outerFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        outerFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        if (levelText == null)
        {
            GameObject lvlObj = new GameObject("LevelTitleText", typeof(RectTransform));
            lvlObj.transform.SetParent(levelHeaderPillObj.transform, false);
            levelText = lvlObj.AddComponent<TextMeshProUGUI>();
        }
        else
        {
            levelText.transform.SetParent(levelHeaderPillObj.transform, false);
        }

        levelText.gameObject.SetActive(true);
        DisableLegacyGraphicEffects(levelText.gameObject);
        StyleBoldTMP(levelText, 42f, new Color(0.043f, 0.071f, 0.129f)); // #0B1221
        levelText.alignment = TextAlignmentOptions.Midline;
        levelText.enableAutoSizing = false;
        levelText.margin = Vector4.zero;
        levelText.raycastTarget = false;
        LayoutElement levelLayoutElem = levelText.GetComponent<LayoutElement>();
        if (levelLayoutElem == null) levelLayoutElem = levelText.gameObject.AddComponent<LayoutElement>();
        levelLayoutElem.minHeight = 48f;
        levelLayoutElem.flexibleWidth = 0f;

        difficultyBadgeObj = new GameObject(
            "DiffBoxBG",
            typeof(RectTransform),
            typeof(Image),
            typeof(HorizontalLayoutGroup),
            typeof(ContentSizeFitter),
            typeof(LayoutElement));
        difficultyBadgeObj.transform.SetParent(levelHeaderPillObj.transform, false);
        difficultyBadgeRect = difficultyBadgeObj.GetComponent<RectTransform>();
        difficultyBadgeBg = difficultyBadgeObj.GetComponent<Image>();
        ApplyPillStyle(difficultyBadgeBg, uiPillSprite, 48f);
        difficultyBadgeBg.raycastTarget = false;

        HorizontalLayoutGroup badgeLayout = difficultyBadgeObj.GetComponent<HorizontalLayoutGroup>();
        badgeLayout.padding = new RectOffset(22, 22, 8, 8);
        badgeLayout.spacing = 0f;
        badgeLayout.childAlignment = TextAnchor.MiddleCenter;
        badgeLayout.childControlWidth = true;
        badgeLayout.childControlHeight = true;
        badgeLayout.childForceExpandWidth = false;
        badgeLayout.childForceExpandHeight = false;

        ContentSizeFitter badgeFitter = difficultyBadgeObj.GetComponent<ContentSizeFitter>();
        badgeFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        badgeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        LayoutElement badgeLayoutElem = difficultyBadgeObj.GetComponent<LayoutElement>();
        badgeLayoutElem.flexibleWidth = 0f;
        badgeLayoutElem.flexibleHeight = 0f;

        if (difficultyText == null)
        {
            GameObject diffTxtObj = new GameObject("DifficultyText", typeof(RectTransform));
            diffTxtObj.transform.SetParent(difficultyBadgeObj.transform, false);
            difficultyText = diffTxtObj.AddComponent<TextMeshProUGUI>();
        }
        else
        {
            difficultyText.transform.SetParent(difficultyBadgeObj.transform, false);
        }

        difficultyText.gameObject.SetActive(true);
        DisableLegacyGraphicEffects(difficultyText.gameObject);
        LayoutElement diffTxtLayoutElem = difficultyText.GetComponent<LayoutElement>();
        if (diffTxtLayoutElem != null) diffTxtLayoutElem.enabled = false;
        StyleBoldTMP(difficultyText, 26f, new Color(0.310f, 0.275f, 0.898f)); // #4F46E5
        difficultyText.characterSpacing = 2f;
        difficultyText.alignment = TextAlignmentOptions.Midline;
        difficultyText.enableAutoSizing = false;
        difficultyText.margin = Vector4.zero;
        difficultyText.raycastTarget = false;

        int initialLevel = Mathf.Max(1, currentLevel);
        UpdateTopLevelDifficultyHeader(
            isChallengeMode ? GetChallengeModeLabel(activeChallengeMode) : $"Level {initialLevel}",
            !isChallengeMode,
            isChallengeMode ? string.Empty : GetCampaignDifficultyLabel(initialLevel));
    }

    static void DisableLegacyGraphicEffects(GameObject targetObj)
    {
        if (targetObj == null) return;
        Shadow[] effects = targetObj.GetComponents<Shadow>();
        for (int i = 0; i < effects.Length; i++)
        {
            if (effects[i] != null)
                effects[i].enabled = false;
        }
    }

    static void ResolveDifficultyBadgeColors(out Color bgColor, out Color textColor)
    {
        // Consistent soft lavender-indigo badge palette across all campaign difficulty labels.
        bgColor = new Color(0.933f, 0.945f, 1.000f);   // #EEF1FF
        textColor = new Color(0.310f, 0.275f, 0.898f); // #4F46E5
    }

    void UpdateTopLevelDifficultyHeader(string titleText, bool showDifficultyBadge, string rawDifficultyLabel)
    {
        string safeTitle = string.IsNullOrEmpty(titleText) ? "Level 1" : titleText;
        if (levelHeaderOuterLayout != null)
        {
            levelHeaderOuterLayout.padding = showDifficultyBadge
                ? new RectOffset(28, 18, 12, 12)
                : new RectOffset(28, 28, 12, 12);
        }

        if (levelText != null)
        {
            levelText.text = safeTitle;
            levelText.fontSize = (!showDifficultyBadge && safeTitle.Length > 12) ? 36f : 42f;
            levelText.color = new Color(0.043f, 0.071f, 0.129f); // #0B1221
        }

        if (difficultyBadgeObj != null)
        {
            difficultyBadgeObj.SetActive(showDifficultyBadge);
            if (showDifficultyBadge && difficultyText != null)
            {
                string upperDiff = string.IsNullOrWhiteSpace(rawDifficultyLabel)
                    ? "NORMAL"
                    : rawDifficultyLabel.Trim().ToUpperInvariant();
                ResolveDifficultyBadgeColors(out Color badgeBg, out Color badgeFg);
                difficultyText.fontSize = 26f;
                difficultyText.characterSpacing = 2f;
                difficultyText.text = upperDiff;
                difficultyText.color = badgeFg;
                if (difficultyBadgeBg != null)
                    difficultyBadgeBg.color = badgeBg;
            }
        }

        RebuildAndClampTopLevelHeaderPill();
    }

    void RebuildAndClampTopLevelHeaderPill()
    {
        if (levelHeaderPillRect == null) return;

        levelHeaderPillRect.localScale = Vector3.one;
        if (levelText != null)
            levelText.ForceMeshUpdate();
        if (difficultyText != null && difficultyBadgeObj != null && difficultyBadgeObj.activeSelf)
            difficultyText.ForceMeshUpdate();

        if (difficultyBadgeRect != null && difficultyBadgeObj != null && difficultyBadgeObj.activeSelf)
            LayoutRebuilder.ForceRebuildLayoutImmediate(difficultyBadgeRect);
        LayoutRebuilder.ForceRebuildLayoutImmediate(levelHeaderPillRect);

        float canvasW = 1080f;
        if (responsiveCanvas != null)
        {
            Rect canvasRect = ((RectTransform)responsiveCanvas.transform).rect;
            if (canvasRect.width > 100f)
                canvasW = canvasRect.width;
        }

        // Right CountBoxBG left edge is 212px from screen right; keep >= 16px clear gap when centered.
        float maxAllowedWidth = Mathf.Max(280f, (canvasW * 0.5f - 228f) * 2f);
        int shrinkGuard = 0;
        while (levelHeaderPillRect.rect.width > maxAllowedWidth && shrinkGuard < 5)
        {
            shrinkGuard++;
            if (levelText != null)
            {
                levelText.fontSize = Mathf.Max(30f, levelText.fontSize - 2.5f);
                levelText.ForceMeshUpdate();
            }
            if (difficultyText != null && difficultyBadgeObj != null && difficultyBadgeObj.activeSelf)
            {
                difficultyText.fontSize = Mathf.Max(19f, difficultyText.fontSize - 1.5f);
                difficultyText.ForceMeshUpdate();
            }
            if (difficultyBadgeRect != null && difficultyBadgeObj != null && difficultyBadgeObj.activeSelf)
                LayoutRebuilder.ForceRebuildLayoutImmediate(difficultyBadgeRect);
            LayoutRebuilder.ForceRebuildLayoutImmediate(levelHeaderPillRect);
        }

        if (levelHeaderPillRect.rect.width > maxAllowedWidth && levelHeaderPillRect.rect.width > 1f)
        {
            float scale = maxAllowedWidth / levelHeaderPillRect.rect.width;
            levelHeaderPillRect.localScale = new Vector3(scale, scale, 1f);
        }

        if (levelHeaderPillBg != null && levelHeaderPillRect.rect.height > 8f)
            ApplyPillStyle(levelHeaderPillBg, uiPillSprite, levelHeaderPillRect.rect.height);

        if (difficultyBadgeObj != null
            && difficultyBadgeObj.activeSelf
            && difficultyBadgeBg != null
            && difficultyBadgeRect != null
            && difficultyBadgeRect.rect.height > 8f)
        {
            ApplyPillStyle(difficultyBadgeBg, uiPillSprite, difficultyBadgeRect.rect.height);
        }
    }

    void ApplyTopHudRoundedSquareButtonStyle(GameObject buttonObj, Image buttonImg)
    {
        ApplyRoundedRectStyle(buttonImg, uiRoundedRectSprite, 2.0f);
        buttonImg.color = Color.white; // #FFFFFF
        buttonImg.raycastTarget = true;

        Button btn = buttonObj.GetComponent<Button>();
        if (btn != null)
            btn.transition = Selectable.Transition.ColorTint;

        Outline outline = buttonObj.GetComponent<Outline>();
        if (outline == null) outline = buttonObj.AddComponent<Outline>();
        outline.enabled = true;
        outline.effectColor = new Color(0.886f, 0.910f, 0.941f); // #E2E8F0
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        Shadow shadow = buttonObj.GetComponent<Shadow>();
        if (shadow == null) shadow = buttonObj.AddComponent<Shadow>();
        shadow.enabled = true;
        shadow.effectColor = new Color(0.06f, 0.12f, 0.25f, 0.08f);
        shadow.effectDistance = new Vector2(0f, -6f);
    }

    void SetupCleanGameplayHUD(Transform canvasTr)
    {
        Transform pauseTr = canvasTr.Find("PauseButton");
        GameObject pauseObj = pauseTr != null
            ? pauseTr.gameObject
            : new GameObject("PauseButton", typeof(RectTransform), typeof(Button), typeof(Image));
        pauseObj.transform.SetParent(canvasTr, false);
        for (int i = pauseObj.transform.childCount - 1; i >= 0; i--)
            Destroy(pauseObj.transform.GetChild(i).gameObject);

        pauseButton = pauseObj.GetComponent<Button>();
        if (pauseButton == null) pauseButton = pauseObj.AddComponent<Button>();
        Image pauseImg = pauseObj.GetComponent<Image>();
        if (pauseImg == null) pauseImg = pauseObj.AddComponent<Image>();
        ApplyTopHudRoundedSquareButtonStyle(pauseObj, pauseImg);

        GameObject pauseIconObject = new GameObject("PauseGlyph", typeof(RectTransform), typeof(Image));
        pauseIconObject.transform.SetParent(pauseObj.transform, false);
        Image pauseIcon = pauseIconObject.GetComponent<Image>();
        pauseIcon.sprite = pauseAssetSprite != null ? pauseAssetSprite : CreateCrispPauseIconSprite(256);
        pauseIcon.color = pauseAssetSprite != null ? Color.white : new Color(0.118f, 0.161f, 0.231f); // #1E293B
        pauseIcon.preserveAspect = true;
        pauseIcon.raycastTarget = false;
        RectTransform pauseIconRect = pauseIconObject.GetComponent<RectTransform>();
        pauseIconRect.anchorMin = new Vector2(0.5f, 0.5f);
        pauseIconRect.anchorMax = new Vector2(0.5f, 0.5f);
        pauseIconRect.pivot = new Vector2(0.5f, 0.5f);
        pauseIconRect.anchoredPosition = Vector2.zero;
        pauseIconRect.sizeDelta = new Vector2(44f, 44f);

        RectTransform pauseRt = pauseObj.GetComponent<RectTransform>();
        pauseRt.anchorMin = new Vector2(0f, 1f);
        pauseRt.anchorMax = new Vector2(0f, 1f);
        pauseRt.pivot = new Vector2(0.5f, 0.5f);
        pauseRt.anchoredPosition = new Vector2(90f, -96f);
        pauseRt.sizeDelta = new Vector2(92f, 92f);

        pauseButton.onClick.RemoveAllListeners();
        pauseButton.onClick.AddListener(() => { TriggerHaptic(false); TogglePause(); });

        // Top-Right Settings Gear Button removed from Gameplay HUD (accessible via Pause & Profile)
        Transform setTr = canvasTr.Find("TopSettingsButton");
        if (setTr != null) Destroy(setTr.gameObject);

        Transform oldSubtitle = canvasTr.Find("ModeSubtitle");
        if (oldSubtitle != null) Destroy(oldSubtitle.gameObject);
        modeSubtitleText = null;

        Transform oldTimer = canvasTr.Find("TopTimerPill");
        if (oldTimer != null) Destroy(oldTimer.gameObject);

        timerPillObj = new GameObject("TopTimerPill", typeof(RectTransform), typeof(Image));
        timerPillObj.transform.SetParent(canvasTr, false);
        Image tBg = timerPillObj.GetComponent<Image>();
        ApplyPillStyle(tBg, uiPillSprite, 44f);
        tBg.color = new Color(1.0f, 0.95f, 0.82f);
        tBg.raycastTarget = false;
        RectTransform tRt = timerPillObj.GetComponent<RectTransform>();
        tRt.anchorMin = new Vector2(0.5f, 1f);
        tRt.anchorMax = new Vector2(0.5f, 1f);
        tRt.anchoredPosition = new Vector2(0f, -158f);
        tRt.sizeDelta = new Vector2(166f, 44f);

        GameObject tTxtObj = new GameObject("TimerText", typeof(RectTransform));
        tTxtObj.transform.SetParent(timerPillObj.transform, false);
        timerText = tTxtObj.AddComponent<TextMeshProUGUI>();
        StyleBoldTMP(timerText, 26f, new Color(0.75f, 0.28f, 0.04f));
        RectTransform ttRt = tTxtObj.GetComponent<RectTransform>();
        ttRt.anchorMin = new Vector2(0.5f, 0.5f);
        ttRt.anchorMax = new Vector2(0.5f, 0.5f);
        ttRt.anchoredPosition = new Vector2(15f, 0f);
        ttRt.sizeDelta = new Vector2(110f, 40f);

        GameObject clockObject = new GameObject("ClockIcon", typeof(RectTransform), typeof(Image));
        clockObject.transform.SetParent(timerPillObj.transform, false);
        timerClockIcon = clockObject.GetComponent<Image>();
        timerClockIcon.sprite = GetOrCreateUiIconSprite(UiIcon.Clock);
        timerClockIcon.color = new Color(0.75f, 0.28f, 0.04f);
        timerClockIcon.preserveAspect = true;
        timerClockIcon.raycastTarget = false;
        RectTransform clockRect = clockObject.GetComponent<RectTransform>();
        clockRect.anchorMin = new Vector2(0.5f, 0.5f);
        clockRect.anchorMax = new Vector2(0.5f, 0.5f);
        clockRect.anchoredPosition = new Vector2(-50f, 0f);
        clockRect.sizeDelta = new Vector2(24f, 24f);
    }

    // Builds the centered Hint, Eraser, and Grid Guide booster row.
    void SetupBottomHintAndGridGuideButtons(Transform canvasTr)
    {
        Transform oldBooster = canvasTr.Find("GameplayBoosterContainer");
        if (oldBooster != null) Destroy(oldBooster.gameObject);

        GameObject boosterContainer = new GameObject(
            "GameplayBoosterContainer", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        gameplayBoosterContainerObj = boosterContainer;
        boosterContainer.transform.SetParent(canvasTr, false);
        RectTransform boosterContainerRect = boosterContainer.GetComponent<RectTransform>();
        boosterContainerRect.anchorMin = new Vector2(0.5f, 0f);
        boosterContainerRect.anchorMax = new Vector2(0.5f, 0f);
        boosterContainerRect.pivot = new Vector2(0.5f, 0.5f);
        boosterContainerRect.anchoredPosition = new Vector2(0f, 214f);
        boosterContainerRect.sizeDelta = new Vector2(582f, 146f);
        HorizontalLayoutGroup boosterLayout = boosterContainer.GetComponent<HorizontalLayoutGroup>();
        boosterLayout.childAlignment = TextAnchor.MiddleCenter;
        boosterLayout.childControlWidth = false;
        boosterLayout.childControlHeight = false;
        boosterLayout.childForceExpandWidth = false;
        boosterLayout.childForceExpandHeight = false;
        boosterLayout.spacing = 72f;

        if (hintButton == null)
        {
            GameObject fallbackHintObj = new GameObject(
                "HintButton", typeof(RectTransform), typeof(Button), typeof(Image));
            hintButton = fallbackHintObj.GetComponent<Button>();
        }

        hintButton.transform.SetParent(boosterContainer.transform, false);
        RectTransform rt = hintButton.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(146f, 146f);

        for (int i = hintButton.transform.childCount - 1; i >= 0; i--)
            Destroy(hintButton.transform.GetChild(i).gameObject);

        Image btnImg = hintButton.GetComponent<Image>();
        if (btnImg == null) btnImg = hintButton.gameObject.AddComponent<Image>();
        ApplyCircleStyle(btnImg);
        btnImg.color = Color.white;
        btnImg.raycastTarget = true;

        Shadow hintShadow = hintButton.GetComponent<Shadow>();
        if (hintShadow == null) hintShadow = hintButton.gameObject.AddComponent<Shadow>();
        hintShadow.effectColor = new Color(0.06f, 0.12f, 0.25f, 0.08f);
        hintShadow.effectDistance = new Vector2(0f, -6f);

        GameObject hintIconObject = new GameObject("HintBulbIcon", typeof(RectTransform), typeof(Image));
        hintIconObject.transform.SetParent(hintButton.transform, false);
        Image hintIcon = hintIconObject.GetComponent<Image>();
        if (hintIconSprite == null)
            Debug.LogError("The Gameplay Hint button requires a bulb icon sprite.", this);
        hintIcon.sprite = hintIconSprite;
        hintIcon.color = Color.white;
        hintIcon.preserveAspect = true;
        hintIcon.raycastTarget = false;
        hintIconObject.GetComponent<RectTransform>().sizeDelta = new Vector2(76f, 76f);

        hintBadgeText = CreateHudCountBadge(hintButton.transform, "HintCountBadge", new Vector2(146f, 146f), true);
        AddGameplayBoosterOutline(hintButton.gameObject);

        hintButton.onClick.RemoveAllListeners();
        hintButton.onClick.AddListener(() => { TriggerHaptic(false); GiveHint(); });
        hintBoosterButtonObj = hintButton.gameObject;

        Transform oldGridToggle = canvasTr.Find("GridToggleButton");
        if (oldGridToggle != null) Destroy(oldGridToggle.gameObject);

        Transform oldGridBtn = canvasTr.Find("GridGuideButton");
        if (oldGridBtn != null) Destroy(oldGridBtn.gameObject);
        Transform oldEraserButton = canvasTr.Find("EraserButton");
        if (oldEraserButton != null) Destroy(oldEraserButton.gameObject);

        GameObject eraserButton = CreateEraserIconButton(
            boosterContainer.transform, "EraserButton", Vector2.zero, new Vector2(146f, 146f),
            OnEraserButtonPressed, out eraserButtonBackground, out eraserBadgeText,
            false, true, true, true);
        cleanBoosterButtonObj = eraserButton;

        GameObject gridBtnObj = new GameObject(
            "GridGuideButton", typeof(RectTransform), typeof(Button), typeof(Image));
        gridBoosterButtonObj = gridBtnObj;
        gridBtnObj.transform.SetParent(boosterContainer.transform, false);
        Button gridBtn = gridBtnObj.GetComponent<Button>();
        Image gImg = gridBtnObj.GetComponent<Image>();
        ApplyCircleStyle(gImg);
        gImg.color = Color.white;
        Shadow gridShadow = gridBtnObj.AddComponent<Shadow>();
        gridShadow.effectColor = new Color(0.06f, 0.12f, 0.25f, 0.08f);
        gridShadow.effectDistance = new Vector2(0f, -6f);
        AddGameplayBoosterOutline(gridBtnObj);

        RectTransform gRt = gridBtnObj.GetComponent<RectTransform>();
        gRt.anchorMin = new Vector2(0.5f, 0.5f);
        gRt.anchorMax = new Vector2(0.5f, 0.5f);
        gRt.pivot = new Vector2(0.5f, 0.5f);
        gRt.anchoredPosition = Vector2.zero;
        gRt.sizeDelta = new Vector2(146f, 146f);

        GameObject gridIconObject = new GameObject("GridGuideIcon", typeof(RectTransform), typeof(Image));
        gridIconObject.transform.SetParent(gridBtnObj.transform, false);
        Image gridIcon = gridIconObject.GetComponent<Image>();
        gridIcon.sprite = gridGuideButtonSprite;
        gridIcon.color = Color.white;
        gridIcon.preserveAspect = true;
        gridIcon.raycastTarget = false;
        gridIconObject.GetComponent<RectTransform>().sizeDelta = new Vector2(76f, 76f);

        gridBadgeText = CreateHudCountBadge(gridBtnObj.transform, "GridCountBadge", new Vector2(146f, 146f), true);

        gridBtn.onClick.AddListener(() => { TriggerHaptic(false); UseGridGuide(); });

        Transform oldZoomBtn = canvasTr.Find("ResetZoomBtn");
        if (oldZoomBtn != null) Destroy(oldZoomBtn.gameObject);

        resetZoomBtnObj = CreatePillButton(canvasTr, "ResetZoomBtn", "Reset Zoom", new Color(0.18f, 0.24f, 0.34f, 0.9f), Color.white, new Vector2(0f, 358f), new Vector2(240f, 68f), 28f, false);
        RectTransform rzRt = resetZoomBtnObj.GetComponent<RectTransform>();
        rzRt.anchorMin = new Vector2(0.5f, 0f);
        rzRt.anchorMax = new Vector2(0.5f, 0f);
        rzRt.anchoredPosition = new Vector2(0f, 358f);
        resetZoomBtnObj.GetComponent<Button>().onClick.AddListener(ResetCameraZoom);
        resetZoomBtnObj.SetActive(false);

        UpdateCoinAndHintUI();
        UpdateBoosterBarVisibility();
    }

    void SetupLevelProgressBar(Transform canvasTr)
    {
        Transform existing = canvasTr.Find("LevelProgressBar");
        if (existing != null)
            Destroy(existing.gameObject);

        GameObject progressRoot = new GameObject(
            "LevelProgressBar", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
        progressRoot.transform.SetParent(canvasTr, false);
        RectTransform rootRect = progressRoot.GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0f, 1f);
        rootRect.anchorMax = new Vector2(1f, 1f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.anchoredPosition = new Vector2(-102f, -212f);
        rootRect.sizeDelta = new Vector2(-292f, 18f);

        Image track = progressRoot.GetComponent<Image>();
        ApplyPillStyle(track, uiPillSprite, 18f);
        track.color = new Color(0.945f, 0.961f, 0.976f); // #F1F5F9
        track.raycastTarget = false;

        GameObject fillObject = new GameObject(
            "Fill", typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(progressRoot.transform, false);
        levelProgressFill = fillObject.GetComponent<Image>();
        ApplyPillStyle(levelProgressFill, uiPillSprite, 18f);
        levelProgressFill.color = new Color(0.145f, 0.388f, 0.922f); // #2563EB
        levelProgressFill.raycastTarget = false;
        targetLevelProgress = 0f;
        currentLevelProgressDisplay = 0f;
        SetUniformProgressBarFill(levelProgressFill, 0f);
    }

    void ResetBoardGrid()
    {
        if (gridGuideLinesContainer != null)
            Destroy(gridGuideLinesContainer);
        gridGuideLinesContainer = null;
        isBoardGridVisible = false;
    }

    void RefreshBoosterBadges()
    {
        ApplyBoosterBadgeText(hintBadgeText, remainingHints);
        ApplyBoosterBadgeText(eraserBadgeText, rewardEraserCount);
        ApplyBoosterBadgeText(gridBadgeText, remainingGridGuides);

        if (eraserFreeButton != null)
            eraserFreeButton.interactable = rewardEraserCount > 0;
    }

    static void ApplyBoosterBadgeText(TextMeshProUGUI badgeText, int count)
    {
        if (badgeText == null)
            return;

        badgeText.text = count > 0 ? count.ToString() : "+";
        badgeText.fontStyle = FontStyles.Bold;
        badgeText.color = Color.white;
        badgeText.alignment = TextAlignmentOptions.Center;
        badgeText.ForceMeshUpdate();
    }

    void UpdateCoinAndHintUI()
    {
        if (homeCoinText != null) homeCoinText.text = playerCoins.ToString();
        if (challengeCoinText != null) challengeCoinText.text = playerCoins.ToString();
        if (dailyCoinText != null) dailyCoinText.text = playerCoins.ToString();
        if (profileCoinText != null) profileCoinText.text = playerCoins.ToString();
        if (winTopCoinText != null)
            winTopCoinText.text = playerCoins.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
        if (failCoinText != null)
            failCoinText.text = playerCoins.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
        RefreshBoosterBadges();
        RefreshFreeGiftPanel();
    }

    void UpdateTimerUI()
    {
        if (timerText == null) return;
        int totalSecs = Mathf.Max(0, Mathf.FloorToInt(timeRemaining));
        if (totalSecs == lastDisplayedTimerSeconds) return;
        lastDisplayedTimerSeconds = totalSecs;
        int mins = totalSecs / 60;
        int secs = totalSecs % 60;
        string minStr = mins < 60 ? TwoDigitStrings[mins] : mins.ToString();
        timerText.text = minStr + ":" + TwoDigitStrings[secs];
    }

    // Helper: Creates a Yellow & Light-Yellow Sunburst Popup Card (Point 11!)
    GameObject CreateYellowSunburstModalCard(Transform parent, string name, Vector2 size)
    {
        GameObject card = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Mask), typeof(Shadow));
        card.transform.SetParent(parent, false);
        Image img = card.GetComponent<Image>();
        ApplyRoundedRectStyle(img, uiRoundedRectSprite, 1.15f);
        img.color = Color.white;
        card.GetComponent<Mask>().showMaskGraphic = true;

        Shadow sh = card.GetComponent<Shadow>();
        sh.effectColor = new Color(0.06f, 0.12f, 0.25f, 0.18f);
        sh.effectDistance = new Vector2(0f, -12f);

        RectTransform rt = card.GetComponent<RectTransform>();
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;

        GameObject sunburstBg = new GameObject("SunburstBackground", typeof(RectTransform), typeof(Image));
        sunburstBg.transform.SetParent(card.transform, false);
        Image sbImg = sunburstBg.GetComponent<Image>();
        sbImg.sprite = yellowSunburstCardSprite;
        sbImg.color = Color.white;
        sbImg.raycastTarget = false;
        RectTransform sbRt = sunburstBg.GetComponent<RectTransform>();
        sbRt.anchorMin = Vector2.zero;
        sbRt.anchorMax = Vector2.one;
        sbRt.sizeDelta = Vector2.zero;

        // Add subtle rotating sunburst rays inside the card
        GameObject rays = new GameObject("SunburstRays", typeof(RectTransform), typeof(Image));
        rays.transform.SetParent(card.transform, false);
        Image rImg = rays.GetComponent<Image>();
        rImg.sprite = sunburstRaysOverlaySprite;
        rImg.color = new Color(0.80f, 0.90f, 1f, 0.22f);
        rImg.raycastTarget = false;
        RectTransform rRt = rays.GetComponent<RectTransform>();
        rRt.sizeDelta = new Vector2(size.x * 0.92f, size.x * 0.92f);
        activeSunburstRays.Add(rRt);

        return card;
    }

    void BuildPraiseAndConfettiUI(Transform canvasTr)
    {
        Transform oldConf = canvasTr.Find("ConfettiContainer");
        if (oldConf != null) Destroy(oldConf.gameObject);

        GameObject confObj = new GameObject("ConfettiContainer", typeof(RectTransform));
        confObj.transform.SetParent(canvasTr, false);
        confettiContainer = confObj.GetComponent<RectTransform>();
        confettiContainer.anchorMin = Vector2.zero;
        confettiContainer.anchorMax = Vector2.one;
        confettiContainer.sizeDelta = Vector2.zero;

        Transform oldPraise = canvasTr.Find("PraiseFloatingBanner");
        if (oldPraise != null) Destroy(oldPraise.gameObject);

        praiseFloatingObj = new GameObject(
            "PraiseFloatingBanner", typeof(RectTransform), typeof(Image), typeof(Shadow), typeof(Outline), typeof(CanvasGroup));
        praiseFloatingObj.transform.SetParent(canvasTr, false);
        praiseFloatingCanvasGroup = praiseFloatingObj.GetComponent<CanvasGroup>();
        praiseFloatingCanvasGroup.alpha = 1f;
        praiseFloatingCanvasGroup.blocksRaycasts = false;
        praiseFloatingCanvasGroup.interactable = false;
        Image bg = praiseFloatingObj.GetComponent<Image>();
        ApplyPillStyle(bg, uiPillSprite, 108f);
        bg.color = Color.white;
        bg.raycastTarget = false;
        Outline outline = praiseFloatingObj.GetComponent<Outline>();
        outline.effectColor = new Color(0.886f, 0.910f, 0.941f, 0.92f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);
        Shadow sh = praiseFloatingObj.GetComponent<Shadow>();
        sh.effectColor = new Color(0.059f, 0.125f, 0.275f, 0.18f);
        sh.effectDistance = new Vector2(0f, -12f);

        RectTransform rt = praiseFloatingObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.56f);
        rt.anchorMax = new Vector2(0.5f, 0.56f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(490f, 108f);

        GameObject starObj = new GameObject("CelebrationStar", typeof(RectTransform), typeof(Image));
        starObj.transform.SetParent(praiseFloatingObj.transform, false);
        praiseFloatingStarImage = starObj.GetComponent<Image>();
        praiseFloatingStarImage.sprite = winStarSprite;
        praiseFloatingStarImage.color = new Color(0.984f, 0.749f, 0.141f, 1f);
        praiseFloatingStarImage.preserveAspect = true;
        praiseFloatingStarImage.raycastTarget = false;
        RectTransform starRt = starObj.GetComponent<RectTransform>();
        starRt.anchorMin = new Vector2(0f, 0.5f);
        starRt.anchorMax = new Vector2(0f, 0.5f);
        starRt.pivot = new Vector2(0.5f, 0.5f);
        starRt.anchoredPosition = new Vector2(62f, 0f);
        starRt.sizeDelta = new Vector2(46f, 46f);

        GameObject txtObj = new GameObject("PraiseText", typeof(RectTransform));
        txtObj.transform.SetParent(praiseFloatingObj.transform, false);
        praiseFloatingText = txtObj.AddComponent<TextMeshProUGUI>();
        praiseFloatingText.text = "Awesome!";
        StyleBoldTMP(praiseFloatingText, 40f, new Color(0.145f, 0.388f, 0.922f));
        praiseFloatingText.alignment = TextAlignmentOptions.MidlineLeft;
        praiseFloatingText.raycastTarget = false;
        RectTransform tRt = txtObj.GetComponent<RectTransform>();
        tRt.anchorMin = Vector2.zero;
        tRt.anchorMax = Vector2.one;
        tRt.offsetMin = new Vector2(106f, 0f);
        tRt.offsetMax = new Vector2(-34f, 0f);

        praiseFloatingObj.SetActive(false);
    }

    void BuildLevel2TooltipOverlay(Transform canvasTr)
    {
        Transform existing = canvasTr.Find("TutorialL2TooltipPill");
        if (existing != null) Destroy(existing.gameObject);

        l2TooltipRootObj = new GameObject(
            "TutorialL2TooltipPill", typeof(RectTransform), typeof(Image), typeof(Shadow), typeof(Outline), typeof(CanvasGroup));
        l2TooltipRootObj.transform.SetParent(canvasTr, false);
        l2TooltipCanvasGroup = l2TooltipRootObj.GetComponent<CanvasGroup>();
        l2TooltipCanvasGroup.alpha = 0f;
        l2TooltipCanvasGroup.blocksRaycasts = false;
        l2TooltipCanvasGroup.interactable = false;

        Image bg = l2TooltipRootObj.GetComponent<Image>();
        ApplyPillStyle(bg, uiPillSprite, 76f);
        bg.color = Color.white;
        bg.raycastTarget = false;

        Outline outline = l2TooltipRootObj.GetComponent<Outline>();
        outline.effectColor = new Color(0.843f, 0.890f, 0.961f, 0.95f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        Shadow shadow = l2TooltipRootObj.GetComponent<Shadow>();
        shadow.effectColor = new Color(0.059f, 0.125f, 0.275f, 0.14f);
        shadow.effectDistance = new Vector2(0f, -8f);

        RectTransform rt = l2TooltipRootObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, -356f);
        rt.sizeDelta = new Vector2(620f, 76f);

        GameObject dotObj = new GameObject("InfoDot", typeof(RectTransform), typeof(Image));
        dotObj.transform.SetParent(l2TooltipRootObj.transform, false);
        Image dotImg = dotObj.GetComponent<Image>();
        ApplyCircleStyle(dotImg);
        dotImg.color = new Color(0.145f, 0.388f, 0.922f, 1f);
        dotImg.raycastTarget = false;
        RectTransform dotRt = dotObj.GetComponent<RectTransform>();
        dotRt.anchorMin = new Vector2(0f, 0.5f);
        dotRt.anchorMax = new Vector2(0f, 0.5f);
        dotRt.pivot = new Vector2(0.5f, 0.5f);
        dotRt.anchoredPosition = new Vector2(44f, 0f);
        dotRt.sizeDelta = new Vector2(18f, 18f);

        GameObject txtObj = new GameObject("TooltipText", typeof(RectTransform));
        txtObj.transform.SetParent(l2TooltipRootObj.transform, false);
        l2TooltipText = txtObj.AddComponent<TextMeshProUGUI>();
        l2TooltipText.text = "Clear blocking snakes first!";
        StyleBoldTMP(l2TooltipText, 28f, new Color(0.118f, 0.161f, 0.231f));
        l2TooltipText.alignment = TextAlignmentOptions.MidlineLeft;
        l2TooltipText.raycastTarget = false;
        RectTransform txtRt = txtObj.GetComponent<RectTransform>();
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = new Vector2(72f, 0f);
        txtRt.offsetMax = new Vector2(-28f, 0f);

        l2TooltipRootObj.SetActive(false);
    }

    void ShowLevel2TooltipIfNeeded(string message)
    {
        if (l2TooltipRootObj == null || l2TooltipCanvasGroup == null) return;
        if (l2TooltipCoroutine != null)
        {
            StopCoroutine(l2TooltipCoroutine);
            l2TooltipCoroutine = null;
        }

        if (l2TooltipText != null)
            l2TooltipText.text = string.IsNullOrEmpty(message) ? "Clear blocking snakes first!" : message;

        l2TooltipVersion++;
        l2TooltipCoroutine = StartCoroutine(ShowLevel2TooltipRoutine(l2TooltipVersion));
    }

    IEnumerator ShowLevel2TooltipRoutine(int version)
    {
        if (l2TooltipRootObj == null || l2TooltipCanvasGroup == null) yield break;

        l2TooltipRootObj.SetActive(true);
        l2TooltipRootObj.transform.SetAsLastSibling();
        if (tutorialLayerObj != null && tutorialLayerObj.activeSelf)
            tutorialLayerObj.transform.SetAsLastSibling();

        float elapsed = 0f;
        const float fadeIn = 0.22f;
        while (elapsed < fadeIn)
        {
            if (version != l2TooltipVersion) yield break;
            elapsed += Time.unscaledDeltaTime;
            l2TooltipCanvasGroup.alpha = Mathf.Clamp01(elapsed / fadeIn);
            yield return null;
        }
        l2TooltipCanvasGroup.alpha = 1f;

        float hold = 0f;
        const float holdDuration = 3.8f;
        while (hold < holdDuration)
        {
            if (version != l2TooltipVersion) yield break;
            hold += Time.unscaledDeltaTime;
            yield return null;
        }

        elapsed = 0f;
        const float fadeOut = 0.25f;
        while (elapsed < fadeOut)
        {
            if (version != l2TooltipVersion) yield break;
            elapsed += Time.unscaledDeltaTime;
            l2TooltipCanvasGroup.alpha = 1f - Mathf.Clamp01(elapsed / fadeOut);
            yield return null;
        }

        if (version == l2TooltipVersion && l2TooltipRootObj != null)
        {
            l2TooltipCanvasGroup.alpha = 0f;
            l2TooltipRootObj.SetActive(false);
        }
        l2TooltipCoroutine = null;
    }

    void HideLevel2TooltipImmediate()
    {
        l2TooltipVersion++;
        if (l2TooltipCoroutine != null)
        {
            StopCoroutine(l2TooltipCoroutine);
            l2TooltipCoroutine = null;
        }
        if (l2TooltipCanvasGroup != null)
            l2TooltipCanvasGroup.alpha = 0f;
        if (l2TooltipRootObj != null)
            l2TooltipRootObj.SetActive(false);
    }

    void SanitizeStrayCanvasPlaceholders(Transform canvasTr)
    {
        if (canvasTr == null) return;
        for (int i = canvasTr.childCount - 1; i >= 0; i--)
        {
            Transform child = canvasTr.GetChild(i);
            if (child == null) continue;
            string n = child.name;
            if (n == "LevelHeaderPill" || n == "LevelTitleText" || n == "DifficultyText" || n == "SnakeCountText"
                || n == "HeartsContainer" || n == "NextLevelButton" || n == "HintButton"
                || n == "GameplayHudStrip" || n == "CountBoxBG" || n == "DiffBoxBG"
                || n == "PauseButton" || n == "TopSettingsButton" || n == "TimerPill"
                || n == "ModeSubtitle" || n == "LevelProgressBar" || n == "GameplayBoosterBar"
                || n == "ResetZoomBtn" || n == "GameplayBannerAd" || n == "TutorialL2TooltipPill" || n == "PraiseFloatingBanner"
                || n == "ConfettiContainer" || n == "PauseModal" || n == "SettingsModal"
                || n == "WinModal" || n == "GameOverModal" || n == "HintAdModal"
                || n == "GridGuideAdModal" || n == "HalfTimeAdModal" || n == "EraserModal"
                || n == "HomeScreen" || n == "ChallengesScreen" || n == "DailyChallengeEntryModal"
                || n == "HomeNoticeModal" || n == "FreeGiftPanel" || n == "DailyRewardsScreen"
                || n == "ProfileScreen" || n == "GetFreeCoinsModal" || n == "MultiplayerModal"
                || n == "SimulatedAdOverlay" || n == "DamageVignette" || n == "TutorialLayer")
            {
                continue;
            }

            Image img = child.GetComponent<Image>();
            if (img != null && child.GetComponent<Button>() == null && child.GetComponent<TextMeshProUGUI>() == null)
            {
                string spriteName = img.sprite != null ? img.sprite.name : string.Empty;
                if (spriteName == "Knob" || spriteName == "UISprite" || n.Contains("Circle") || n.Contains("Knob"))
                    Destroy(child.gameObject);
            }
        }
    }

    void PurgeOrphanedBoardCircles()
    {
        SpriteRenderer[] renderers = FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None);
        for (int i = 0; i < renderers.Length; i++)
        {
            SpriteRenderer sr = renderers[i];
            if (sr == null || sr.gameObject == null) continue;
            if (sr.gameObject.name == "ImpactCircle")
            {
                Destroy(sr.gameObject);
                continue;
            }

            if (sr.transform.parent == null
                && sr.gameObject.GetComponent<SnakeController>() == null
                && sr.gameObject != dotGridContainer
                && sr.gameObject != gridGuideLinesContainer
                && sr.gameObject.name.IndexOf("Snake", System.StringComparison.OrdinalIgnoreCase) < 0)
            {
                Destroy(sr.gameObject);
            }
        }
    }

    CampaignLevelsDatabaseJson GetCampaignDatabase()
    {
        if (campaignDbLoaded) return cachedCampaignDb;
        campaignDbLoaded = true;
        TextAsset asset = Resources.Load<TextAsset>(CampaignLevelsResourcePath);
        if (asset != null && !string.IsNullOrEmpty(asset.text))
            cachedCampaignDb = JsonUtility.FromJson<CampaignLevelsDatabaseJson>(asset.text);
        return cachedCampaignDb;
    }

    HandcraftedLevelJson GetHandcraftedLevelConfig(int levelNumber)
    {
        CampaignLevelsDatabaseJson db = GetCampaignDatabase();
        if (db == null || db.handcraftedLevels == null) return null;
        for (int i = 0; i < db.handcraftedLevels.Count; i++)
        {
            HandcraftedLevelJson entry = db.handcraftedLevels[i];
            if (entry != null && entry.levelNumber == levelNumber)
                return entry;
        }
        return null;
    }

    NormalBandLevelJson GetNormalBandConfig(int levelNumber)
    {
        CampaignLevelsDatabaseJson db = GetCampaignDatabase();
        if (db == null || db.normalBandLevels == null) return null;
        for (int i = 0; i < db.normalBandLevels.Count; i++)
        {
            NormalBandLevelJson entry = db.normalBandLevels[i];
            if (entry != null && entry.levelNumber == levelNumber)
                return entry;
        }
        return null;
    }

    SawtoothSlotJson GetSawtoothSlotConfig(int levelNumber)
    {
        if (levelNumber < 11)
            return null;
        CampaignLevelsDatabaseJson db = GetCampaignDatabase();
        if (db == null || db.sawtoothCycle == null || db.sawtoothCycle.Count == 0) return null;
        int slotNum = ((levelNumber - 11) % 4) + 1;
        for (int i = 0; i < db.sawtoothCycle.Count; i++)
        {
            SawtoothSlotJson entry = db.sawtoothCycle[i];
            if (entry != null && entry.slot == slotNum)
                return entry;
        }
        return null;
    }

    void BuildPauseModal(Transform canvasTr)
    {
        Transform existing = canvasTr.Find("PauseModal");
        if (existing != null) Destroy(existing.gameObject);

        pauseModalObj = new GameObject("PauseModal", typeof(RectTransform), typeof(Image));
        pauseModalObj.transform.SetParent(canvasTr, false);
        EnsureRedSunburstBackdrop(pauseModalObj);

        GameObject card = CreateYellowSunburstModalCard(pauseModalObj.transform, "PauseCard", new Vector2(820f, 760f));

        GameObject tObj = new GameObject("Title");
        tObj.transform.SetParent(card.transform, false);
        TextMeshProUGUI tt = tObj.AddComponent<TextMeshProUGUI>();
        tt.text = "Game Paused";
        StyleBoldTMP(tt, 56f, new Color(0.12f, 0.07f, 0.02f));
        RectTransform tRt = tObj.GetComponent<RectTransform>();
        tRt.anchoredPosition = new Vector2(0f, 270f);
        tRt.sizeDelta = new Vector2(680f, 85f);

        GameObject contBtn = CreatePillButton(card.transform, "ContinueBtn", "Continue", new Color(0.14f, 0.52f, 0.98f), Color.white, new Vector2(0f, 120f), new Vector2(660f, 118f), 42f, false);
        contBtn.GetComponent<Button>().onClick.AddListener(() => { TriggerHaptic(false); TogglePause(); });

        GameObject restBtn = CreatePillButton(card.transform, "RestartBtn", "Restart Game", Color.white, new Color(0.14f, 0.52f, 0.98f), new Vector2(0f, -20f), new Vector2(660f, 118f), 40f, false);
        restBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            TriggerHaptic(false);
            TogglePause();
            if (isChallengeMode)
            {
                RestartCurrentChallengeSameBoard();
            }
            else
            {
                ClearUnfinishedCampaignSnapshot();
                hasStartedCurrentCampaignSession = true;
                LoadLevel(currentLevel);
            }
        });

        GameObject pauseSettingsBtn = CreatePillButton(card.transform, "PauseSettingsBtn", "Settings & Sound", new Color(0.945f, 0.961f, 0.976f), new Color(0.118f, 0.161f, 0.231f), new Vector2(0f, -155f), new Vector2(660f, 108f), 34f, false);
        pauseSettingsBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            TriggerHaptic(false);
            pauseModalObj.SetActive(false);
            OpenSettingsModal();
        });

        GameObject homeBtn = CreateBorderlessTextButton(card.transform, "HomeBtn", "Main Menu", new Color(0.16f, 0.10f, 0.02f), new Vector2(0f, -285f), new Vector2(420f, 80f), 42f);
        homeBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            TriggerHaptic(false);
            SaveUnfinishedActiveRunSnapshot();
            isPaused = false;
            pauseModalObj.SetActive(false);
            OpenHomeScreen();
        });

        pauseModalObj.SetActive(false);
    }

    GameObject CreateRedSunburstModalOverlay(Transform canvasTr, string modalName, Vector2 sunburstOffset)
    {
        Transform existing = canvasTr.Find(modalName);
        if (existing != null) Destroy(existing.gameObject);

        GameObject modal = new GameObject(
            modalName, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        modal.transform.SetParent(canvasTr, false);
        EnsureRedSunburstBackdrop(modal, sunburstOffset);

        return modal;
    }

    void EnsureRedSunburstBackdrop(GameObject modalOverlayRoot, Vector2 sunburstOffset = default)
    {
        if (modalOverlayRoot == null) return;

        Image bg = modalOverlayRoot.GetComponent<Image>();
        if (bg == null) bg = modalOverlayRoot.AddComponent<Image>();
        bg.sprite = null;
        bg.color = new Color(0.01f, 0.03f, 0.09f, 0.62f);
        bg.raycastTarget = true;

        RectTransform rt = modalOverlayRoot.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        if (winRadialSunburstSprite == null)
            winRadialSunburstSprite = CreateRadialSunburstRaysSprite(512, 18);

        Transform existingRays = modalOverlayRoot.transform.Find("OuterSunburstRays");
        GameObject outerRaysObj = existingRays != null
            ? existingRays.gameObject
            : new GameObject("OuterSunburstRays", typeof(RectTransform), typeof(Image));
        outerRaysObj.transform.SetParent(modalOverlayRoot.transform, false);
        outerRaysObj.transform.SetSiblingIndex(0);

        Image outerRaysImg = outerRaysObj.GetComponent<Image>();
        outerRaysImg.sprite = winRadialSunburstSprite;
        outerRaysImg.color = new Color(1f, 0.37f, 0.38f, 0.22f);
        outerRaysImg.raycastTarget = false;

        RectTransform outerRaysRt = outerRaysObj.GetComponent<RectTransform>();
        outerRaysRt.anchorMin = new Vector2(0.5f, 0.5f);
        outerRaysRt.anchorMax = new Vector2(0.5f, 0.5f);
        outerRaysRt.anchoredPosition = sunburstOffset;
        outerRaysRt.sizeDelta = new Vector2(2100f, 2100f);

        if (!activeSunburstRays.Contains(outerRaysRt))
            activeSunburstRays.Add(outerRaysRt);
    }

    GameObject CreateCleanWhiteModalCardWithShadow(Transform parent, string cardName, Vector2 size)
    {
        GameObject card = new GameObject(
            cardName, typeof(RectTransform), typeof(Image), typeof(Shadow), typeof(Outline));
        card.transform.SetParent(parent, false);
        Image cardImg = card.GetComponent<Image>();
        ApplyRoundedRectStyle(cardImg, uiRoundedRectSprite, 1.15f);
        cardImg.color = Color.white;
        Outline cardOutline = card.GetComponent<Outline>();
        cardOutline.effectColor = new Color(0.886f, 0.910f, 0.941f, 0.75f);
        cardOutline.effectDistance = new Vector2(1.5f, -1.5f);
        Shadow cardShadow = card.GetComponent<Shadow>();
        cardShadow.effectColor = new Color(0.008f, 0.024f, 0.090f, 0.36f);
        cardShadow.effectDistance = new Vector2(0f, -18f);
        RectTransform cardRt = card.GetComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.anchoredPosition = Vector2.zero;
        cardRt.sizeDelta = size;
        return card;
    }

    void BuildSettingsModal(Transform canvasTr)
    {
        settingsModalObj = CreateRedSunburstModalOverlay(canvasTr, "SettingsModal", Vector2.zero);

        GameObject card = CreateCleanWhiteModalCardWithShadow(
            settingsModalObj.transform, "SettingsCard", new Vector2(820f, 760f));

        GameObject tObj = new GameObject("Title", typeof(RectTransform));
        tObj.transform.SetParent(card.transform, false);
        TextMeshProUGUI tt = tObj.AddComponent<TextMeshProUGUI>();
        tt.text = "Settings";
        StyleBoldTMP(tt, 56f, new Color(0.118f, 0.161f, 0.231f)); // #1E293B
        RectTransform tRt = tObj.GetComponent<RectTransform>();
        tRt.anchoredPosition = new Vector2(0f, 285f);
        tRt.sizeDelta = new Vector2(680f, 85f);

        GameObject soundBtn = CreatePillButton(card.transform, "SoundEffectsBtn", soundEffectsEnabled ? "Sound Effects: ON" : "Sound Effects: OFF", new Color(0.14f, 0.52f, 0.98f), Color.white, new Vector2(0f, 115f), new Vector2(660f, 115f), 36f, false);
        soundEffectsToggleBtnText = soundBtn.GetComponentInChildren<TextMeshProUGUI>();
        soundBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            soundEffectsEnabled = !soundEffectsEnabled;
            if (audioFeedback != null)
                audioFeedback.SetEnabled(soundEffectsEnabled);
            SaveProgress();
            if (soundEffectsToggleBtnText != null)
                soundEffectsToggleBtnText.text = soundEffectsEnabled ? "Sound Effects: ON" : "Sound Effects: OFF";
        });

        GameObject hapBtn = CreatePillButton(card.transform, "HapticsBtn", hapticsEnabled ? "Haptics (Vibration): ON" : "Haptics (Vibration): OFF", new Color(0.14f, 0.76f, 0.38f), Color.white, new Vector2(0f, -35f), new Vector2(660f, 115f), 36f, false);
        hapticsToggleBtnText = hapBtn.GetComponentInChildren<TextMeshProUGUI>();
        hapBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            hapticsEnabled = !hapticsEnabled;
            SaveProgress();
            if (hapticsToggleBtnText != null)
                hapticsToggleBtnText.text = hapticsEnabled ? "Haptics (Vibration): ON" : "Haptics (Vibration): OFF";
            TriggerHaptic(false);
        });

        GameObject homeBtn = CreatePillButton(card.transform, "GoHomeBtn", "Main Menu", new Color(0.945f, 0.961f, 0.976f), new Color(0.145f, 0.388f, 0.922f), new Vector2(0f, -190f), new Vector2(660f, 115f), 38f, false);
        homeBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            TriggerHaptic(false);
            SaveUnfinishedActiveRunSnapshot();
            settingsModalObj.SetActive(false);
            OpenHomeScreen();
        });

        GameObject closeBtn = CreateBorderlessTextButton(card.transform, "CloseSetBtn", "Close", new Color(0.278f, 0.333f, 0.412f), new Vector2(0f, -320f), new Vector2(400f, 75f), 38f);
        closeBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            TriggerHaptic(false);
            settingsModalObj.SetActive(false);
            bool anyOverlayScreenOpen = (homeScreenObj != null && homeScreenObj.activeSelf)
                || (dailyRewardsScreenObj != null && dailyRewardsScreenObj.activeSelf)
                || (challengesScreenObj != null && challengesScreenObj.activeSelf)
                || (profileScreenObj != null && profileScreenObj.activeSelf);
            if (!anyOverlayScreenOpen)
                isPaused = false;
            if (homeScreenObj != null && homeScreenObj.activeSelf)
                SetHomeNavigationActive(homeNavItemsTransform, "HomeTab");
            if (dailyRewardsScreenObj != null && dailyRewardsScreenObj.activeSelf)
                SetHomeNavigationActive(dailyNavItemsTransform, "DailyTab");
            if (profileScreenObj != null && profileScreenObj.activeSelf)
                SetHomeNavigationActive(profileNavItemsTransform, "ProfileTab");
        });

        settingsModalObj.SetActive(false);
    }

    public void OpenSettingsModal()
    {
        isPaused = true;
        if (settingsModalObj != null)
        {
            settingsModalObj.SetActive(true);
            settingsModalObj.transform.SetAsLastSibling();
        }
    }

    void SetupGameplayBannerAd(Transform canvasTr)
    {
        if (canvasTr == null) return;
        if (bannerAdController == null)
            bannerAdController = canvasTr.GetComponent<GameplayBannerAdController>();
        if (bannerAdController == null)
            bannerAdController = canvasTr.gameObject.AddComponent<GameplayBannerAdController>();

        TMP_FontAsset uiFont = levelText != null ? levelText.font : TMP_Settings.defaultFontAsset;
        bannerAdController.Initialize(
            canvasTr,
            uiRoundedRectSprite,
            uiPillSprite,
            uiCircleSprite,
            uiFont,
            () => TriggerHaptic(false));
    }

    bool ShouldShowGameplayBanner()
    {
        if (IsAnyMenuOverlayOpen())
            return false;
        if (homeNoticeModalObj != null && homeNoticeModalObj.activeSelf)
            return false;
        if (dailySaturdayModalObj != null && dailySaturdayModalObj.activeSelf)
            return false;
        if (dailyRewardRevealedModalObj != null && dailyRewardRevealedModalObj.activeSelf)
            return false;
        if (profileInfoModalObj != null && profileInfoModalObj.activeSelf)
            return false;
        if (profileRateModalObj != null && profileRateModalObj.activeSelf)
            return false;
        if (profileWriteModalObj != null && profileWriteModalObj.activeSelf)
            return false;
        if (winModalObj != null && winModalObj.activeSelf)
            return false;
        if (gameOverModalObj != null && gameOverModalObj.activeSelf)
            return false;
        if (adSimOverlayObj != null && adSimOverlayObj.activeSelf)
            return false;
        return true;
    }

    void RefreshGameplayBannerVisibility()
    {
        if (bannerAdController == null)
            return;
        bannerAdController.SetBannerVisible(ShouldShowGameplayBanner());
    }

    void EnsureHelpAboutModalController(Transform canvasTr)
    {
        if (canvasTr == null) return;
        if (helpAboutModalController == null)
            helpAboutModalController = canvasTr.GetComponent<HelpAboutModalController>();
        if (helpAboutModalController == null)
            helpAboutModalController = canvasTr.gameObject.AddComponent<HelpAboutModalController>();

        TMP_FontAsset uiFont = levelText != null ? levelText.font : TMP_Settings.defaultFontAsset;
        helpAboutModalController.Initialize(
            canvasTr,
            uiFont,
            () => { TriggerHaptic(false); PlayButtonSound(); },
            HandleHelpAboutModalClosed);
    }

    void HandleHelpAboutModalClosed()
    {
        bool settingsStillOpen = settingsModalObj != null && settingsModalObj.activeSelf;
        if (!settingsStillOpen && !IsAnyMenuOverlayOpen())
            isPaused = false;
    }

    public void OpenHelpCenterModal()
    {
        Transform canvasTr = responsiveCanvas != null
            ? responsiveCanvas.transform
            : GameObject.Find("Canvas")?.transform;
        EnsureHelpAboutModalController(canvasTr);
        isPaused = true;
        if (helpAboutModalController != null)
            helpAboutModalController.OpenHelpList();
    }

    public void OpenAboutGameModal()
    {
        Transform canvasTr = responsiveCanvas != null
            ? responsiveCanvas.transform
            : GameObject.Find("Canvas")?.transform;
        EnsureHelpAboutModalController(canvasTr);
        isPaused = true;
        if (helpAboutModalController != null)
            helpAboutModalController.OpenAboutDirect();
    }

    void BuildWinCelebrationModal(Transform canvasTr)
    {
        Transform existing = canvasTr.Find("WinCelebrationModal");
        if (existing != null) Destroy(existing.gameObject);

        winModalObj = new GameObject(
            "WinCelebrationModal", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        winModalObj.transform.SetParent(canvasTr, false);

        Image bg = winModalObj.GetComponent<Image>();
        bg.sprite = winBackdropGradientSprite;
        bg.color = Color.white;
        winModalCanvasGroup = winModalObj.GetComponent<CanvasGroup>();
        winModalCanvasGroup.alpha = 1f;

        RectTransform rt = winModalObj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.sizeDelta = Vector2.zero;

        GameObject raysObj = new GameObject(
            "WinRotatingSunburst", typeof(RectTransform), typeof(Image));
        raysObj.transform.SetParent(winModalObj.transform, false);
        Image raysImg = raysObj.GetComponent<Image>();
        raysImg.sprite = winRadialSunburstSprite;
        raysImg.color = new Color(1f, 1f, 1f, 0.14f);
        raysImg.raycastTarget = false;
        RectTransform raysRt = raysObj.GetComponent<RectTransform>();
        raysRt.anchorMin = new Vector2(0.5f, 0.5f);
        raysRt.anchorMax = new Vector2(0.5f, 0.5f);
        raysRt.anchoredPosition = new Vector2(0f, 220f);
        raysRt.sizeDelta = new Vector2(2200f, 2200f);
        activeSunburstRays.Add(raysRt);

        GameObject confObj = new GameObject("WinConfettiContainer", typeof(RectTransform));
        confObj.transform.SetParent(winModalObj.transform, false);
        winConfettiContainer = confObj.GetComponent<RectTransform>();
        winConfettiContainer.anchorMin = Vector2.zero;
        winConfettiContainer.anchorMax = Vector2.one;
        winConfettiContainer.sizeDelta = Vector2.zero;

        // Top Bar: Glass Coin Pill Only
        GameObject topBar = new GameObject("WinTopBar", typeof(RectTransform));
        topBar.transform.SetParent(winModalObj.transform, false);
        RectTransform topBarRt = topBar.GetComponent<RectTransform>();
        topBarRt.anchorMin = new Vector2(0f, 1f);
        topBarRt.anchorMax = new Vector2(1f, 1f);
        topBarRt.pivot = new Vector2(0.5f, 1f);
        topBarRt.anchoredPosition = new Vector2(0f, -32f);
        topBarRt.sizeDelta = new Vector2(-88f, 96f);

        GameObject coinPill = new GameObject(
            "WinCoinPill", typeof(RectTransform), typeof(Image), typeof(Shadow));
        coinPill.transform.SetParent(topBar.transform, false);
        Image coinPillImg = coinPill.GetComponent<Image>();
        ApplyPillStyle(coinPillImg, winGlassPillSprite, 78f);
        coinPillImg.color = Color.white;
        Shadow coinPillShadow = coinPill.GetComponent<Shadow>();
        coinPillShadow.effectColor = new Color(0.04f, 0.06f, 0.16f, 0.18f);
        coinPillShadow.effectDistance = new Vector2(0f, -6f);
        RectTransform coinPillRt = coinPill.GetComponent<RectTransform>();
        coinPillRt.anchorMin = new Vector2(0f, 0.5f);
        coinPillRt.anchorMax = new Vector2(0f, 0.5f);
        coinPillRt.pivot = new Vector2(0f, 0.5f);
        coinPillRt.anchoredPosition = Vector2.zero;
        coinPillRt.sizeDelta = new Vector2(246f, 78f);

        GameObject topCoinIcon = new GameObject("CoinIcon", typeof(RectTransform), typeof(Image));
        topCoinIcon.transform.SetParent(coinPill.transform, false);
        Image topCoinImg = topCoinIcon.GetComponent<Image>();
        topCoinImg.sprite = goldCoinSprite;
        topCoinImg.color = Color.white;
        topCoinImg.preserveAspect = true;
        topCoinImg.raycastTarget = false;
        RectTransform topCoinIconRt = topCoinIcon.GetComponent<RectTransform>();
        topCoinIconRt.anchorMin = new Vector2(0f, 0.5f);
        topCoinIconRt.anchorMax = new Vector2(0f, 0.5f);
        topCoinIconRt.pivot = new Vector2(0.5f, 0.5f);
        topCoinIconRt.anchoredPosition = new Vector2(44f, 0f);
        topCoinIconRt.sizeDelta = new Vector2(48f, 48f);

        GameObject topCoinTxtObj = new GameObject("CoinBalanceText", typeof(RectTransform));
        topCoinTxtObj.transform.SetParent(coinPill.transform, false);
        winTopCoinText = topCoinTxtObj.AddComponent<TextMeshProUGUI>();
        winTopCoinText.text = playerCoins.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
        StyleBoldTMP(winTopCoinText, 32f, Color.white);
        winTopCoinText.alignment = TextAlignmentOptions.MidlineLeft;
        winTopCoinText.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform topCoinTxtRt = topCoinTxtObj.GetComponent<RectTransform>();
        topCoinTxtRt.anchorMin = new Vector2(0f, 0f);
        topCoinTxtRt.anchorMax = new Vector2(1f, 1f);
        topCoinTxtRt.offsetMin = new Vector2(82f, 0f);
        topCoinTxtRt.offsetMax = new Vector2(-18f, 0f);

        // Center Victory Content
        GameObject centerGroup = new GameObject("WinCenterContent", typeof(RectTransform));
        centerGroup.transform.SetParent(winModalObj.transform, false);
        RectTransform centerRt = centerGroup.GetComponent<RectTransform>();
        centerRt.anchorMin = new Vector2(0.5f, 0.5f);
        centerRt.anchorMax = new Vector2(0.5f, 0.5f);
        centerRt.anchoredPosition = new Vector2(0f, 50f);
        centerRt.sizeDelta = new Vector2(992f, 1140f);

        // Glowing Crown Victory Crest
        GameObject crestObj = new GameObject("WinCrownCrest", typeof(RectTransform));
        crestObj.transform.SetParent(centerGroup.transform, false);
        winCrestRect = crestObj.GetComponent<RectTransform>();
        winCrestRect.anchorMin = new Vector2(0.5f, 0.5f);
        winCrestRect.anchorMax = new Vector2(0.5f, 0.5f);
        winCrestBasePos = new Vector2(0f, 355f);
        winCrestRect.anchoredPosition = winCrestBasePos;
        winCrestRect.sizeDelta = new Vector2(280f, 280f);

        GameObject haloObj = new GameObject("CrestHalo", typeof(RectTransform), typeof(Image));
        haloObj.transform.SetParent(crestObj.transform, false);
        winCrestHaloImage = haloObj.GetComponent<Image>();
        winCrestHaloImage.sprite = winCrestGlowSprite;
        winCrestHaloImage.color = new Color(0.988f, 0.827f, 0.302f, 0.72f);
        winCrestHaloImage.raycastTarget = false;
        winCrestHaloRect = haloObj.GetComponent<RectTransform>();
        winCrestHaloRect.sizeDelta = new Vector2(310f, 310f);

        GameObject ringObj = new GameObject("CrestRing", typeof(RectTransform), typeof(Image));
        ringObj.transform.SetParent(crestObj.transform, false);
        Image ringImg = ringObj.GetComponent<Image>();
        ringImg.sprite = winCrestRingSprite;
        ringImg.color = Color.white;
        ringImg.raycastTarget = false;
        ringObj.GetComponent<RectTransform>().sizeDelta = new Vector2(256f, 256f);

        GameObject outerDisc = new GameObject(
            "CrestWhiteDisc", typeof(RectTransform), typeof(Image), typeof(Shadow));
        outerDisc.transform.SetParent(crestObj.transform, false);
        Image outerDiscImg = outerDisc.GetComponent<Image>();
        ApplyCircleStyle(outerDiscImg);
        outerDiscImg.color = Color.white;
        outerDiscImg.raycastTarget = false;
        Shadow crestShadow = outerDisc.GetComponent<Shadow>();
        crestShadow.effectColor = new Color(0.04f, 0.06f, 0.18f, 0.34f);
        crestShadow.effectDistance = new Vector2(0f, -14f);
        outerDisc.GetComponent<RectTransform>().sizeDelta = new Vector2(204f, 204f);

        GameObject innerDisc = new GameObject("CrestInnerDisc", typeof(RectTransform), typeof(Image));
        innerDisc.transform.SetParent(outerDisc.transform, false);
        Image innerDiscImg = innerDisc.GetComponent<Image>();
        innerDiscImg.sprite = winCrestInnerDiscSprite;
        innerDiscImg.color = Color.white;
        innerDiscImg.raycastTarget = false;
        innerDisc.GetComponent<RectTransform>().sizeDelta = new Vector2(188f, 188f);

        GameObject crownCrestArt = new GameObject("CrownCrestIcon", typeof(RectTransform), typeof(Image));
        crownCrestArt.transform.SetParent(innerDisc.transform, false);
        Image crownCrestImg = crownCrestArt.GetComponent<Image>();
        crownCrestImg.sprite = winnerIconSprite != null ? winnerIconSprite : friendsTrophySprite;
        crownCrestImg.color = Color.white;
        crownCrestImg.preserveAspect = true;
        crownCrestImg.raycastTarget = false;
        crownCrestArt.GetComponent<RectTransform>().sizeDelta = new Vector2(114f, 114f);

        // 3 Popping Golden Stars
        Vector2[] starOffsets = {
            new Vector2(-94f, 168f),
            new Vector2(0f, 184f),
            new Vector2(94f, 168f)
        };
        float[] starSizes = { 74f, 92f, 74f };
        for (int i = 0; i < 3; i++)
        {
            GameObject starObj = new GameObject($"WinStar_{i}", typeof(RectTransform), typeof(Image));
            starObj.transform.SetParent(centerGroup.transform, false);
            Image sImg = starObj.GetComponent<Image>();
            sImg.sprite = winStarSprite;
            sImg.color = new Color(0.988f, 0.827f, 0.302f, 1f); // #FCD34D
            sImg.preserveAspect = true;
            sImg.raycastTarget = false;
            RectTransform sRt = starObj.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.5f, 0.5f);
            sRt.anchorMax = new Vector2(0.5f, 0.5f);
            sRt.anchoredPosition = starOffsets[i];
            sRt.sizeDelta = new Vector2(starSizes[i], starSizes[i]);
            winStarImages[i] = sImg;
            winStarRects[i] = sRt;
        }

        // Level Cleared Translucent Pill
        GameObject clearedPill = new GameObject("ClearedPill", typeof(RectTransform), typeof(Image));
        clearedPill.transform.SetParent(centerGroup.transform, false);
        Image cpImg = clearedPill.GetComponent<Image>();
        ApplyPillStyle(cpImg, uiPillSprite, 52f);
        cpImg.color = new Color(1f, 1f, 1f, 0.16f);
        cpImg.raycastTarget = false;
        RectTransform cpRt = clearedPill.GetComponent<RectTransform>();
        cpRt.anchorMin = new Vector2(0.5f, 0.5f);
        cpRt.anchorMax = new Vector2(0.5f, 0.5f);
        cpRt.anchoredPosition = new Vector2(0f, 84f);
        cpRt.sizeDelta = new Vector2(460f, 52f);

        GameObject clearedTxtObj = new GameObject("ClearedPillText", typeof(RectTransform));
        clearedTxtObj.transform.SetParent(clearedPill.transform, false);
        winClearedPillText = clearedTxtObj.AddComponent<TextMeshProUGUI>();
        StyleBoldTMP(winClearedPillText, 22f, new Color(1f, 1f, 1f, 0.94f));
        winClearedPillText.characterSpacing = 3.5f;
        winClearedPillText.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform cptRt = clearedTxtObj.GetComponent<RectTransform>();
        cptRt.anchorMin = Vector2.zero;
        cptRt.anchorMax = Vector2.one;
        cptRt.offsetMin = new Vector2(20f, 0f);
        cptRt.offsetMax = new Vector2(-20f, 0f);

        // Bold White Headline
        GameObject praiseTxtObj = new GameObject("WinHeadlineText", typeof(RectTransform));
        praiseTxtObj.transform.SetParent(centerGroup.transform, false);
        winCardPraiseText = praiseTxtObj.AddComponent<TextMeshProUGUI>();
        StyleBoldTMP(winCardPraiseText, 72f, Color.white);
        winCardPraiseText.text = "Masterful!";
        RectTransform ptRt = praiseTxtObj.GetComponent<RectTransform>();
        ptRt.anchorMin = new Vector2(0.5f, 0.5f);
        ptRt.anchorMax = new Vector2(0.5f, 0.5f);
        ptRt.anchoredPosition = new Vector2(0f, 4f);
        ptRt.sizeDelta = new Vector2(900f, 92f);

        // Frosted Glass Stats & Milestone Card
        GameObject statsCard = new GameObject(
            "WinStatsGlassCard", typeof(RectTransform), typeof(Image), typeof(Shadow));
        statsCard.transform.SetParent(centerGroup.transform, false);
        Image statsBg = statsCard.GetComponent<Image>();
        ApplyRoundedRectStyle(statsBg, winGlassCardSprite, 1.15f);
        statsBg.color = Color.white;
        Shadow statsShadow = statsCard.GetComponent<Shadow>();
        statsShadow.effectColor = new Color(0.04f, 0.06f, 0.18f, 0.20f);
        statsShadow.effectDistance = new Vector2(0f, -10f);
        RectTransform statsRt = statsCard.GetComponent<RectTransform>();
        statsRt.anchorMin = new Vector2(0.5f, 0.5f);
        statsRt.anchorMax = new Vector2(0.5f, 0.5f);
        statsRt.anchoredPosition = new Vector2(0f, -246f);
        statsRt.sizeDelta = new Vector2(980f, 380f);

        // Left: REWARD EARNED
        GameObject rewardLblObj = new GameObject("RewardEarnedLabel", typeof(RectTransform));
        rewardLblObj.transform.SetParent(statsCard.transform, false);
        TextMeshProUGUI rewardLbl = rewardLblObj.AddComponent<TextMeshProUGUI>();
        rewardLbl.text = "REWARD EARNED";
        StyleBoldTMP(rewardLbl, 22f, new Color(1f, 1f, 1f, 0.78f));
        rewardLbl.alignment = TextAlignmentOptions.MidlineLeft;
        rewardLbl.characterSpacing = 1.8f;
        RectTransform rLblRt = rewardLblObj.GetComponent<RectTransform>();
        rLblRt.anchorMin = new Vector2(0f, 1f);
        rLblRt.anchorMax = new Vector2(0f, 1f);
        rLblRt.pivot = new Vector2(0f, 1f);
        rLblRt.anchoredPosition = new Vector2(44f, -34f);
        rLblRt.sizeDelta = new Vector2(420f, 36f);

        GameObject cardCoinObj = new GameObject("RewardCoinIcon", typeof(RectTransform), typeof(Image));
        cardCoinObj.transform.SetParent(statsCard.transform, false);
        Image cardCoinImg = cardCoinObj.GetComponent<Image>();
        cardCoinImg.sprite = goldCoinSprite;
        cardCoinImg.color = Color.white;
        cardCoinImg.preserveAspect = true;
        cardCoinImg.raycastTarget = false;
        RectTransform cardCoinRt = cardCoinObj.GetComponent<RectTransform>();
        cardCoinRt.anchorMin = new Vector2(0f, 1f);
        cardCoinRt.anchorMax = new Vector2(0f, 1f);
        cardCoinRt.pivot = new Vector2(0f, 1f);
        cardCoinRt.anchoredPosition = new Vector2(44f, -84f);
        cardCoinRt.sizeDelta = new Vector2(54f, 54f);

        GameObject rewardValObj = new GameObject("WinRewardCounter", typeof(RectTransform));
        rewardValObj.transform.SetParent(statsCard.transform, false);
        winCoinRewardText = rewardValObj.AddComponent<TextMeshProUGUI>();
        StyleBoldTMP(winCoinRewardText, 54f, new Color(0.988f, 0.827f, 0.302f)); // #FCD34D
        winCoinRewardText.alignment = TextAlignmentOptions.MidlineLeft;
        winCoinRewardText.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform rValRt = rewardValObj.GetComponent<RectTransform>();
        rValRt.anchorMin = new Vector2(0f, 1f);
        rValRt.anchorMax = new Vector2(0f, 1f);
        rValRt.pivot = new Vector2(0f, 1f);
        rValRt.anchoredPosition = new Vector2(110f, -72f);
        rValRt.sizeDelta = new Vector2(410f, 76f);

        // Right Chips: Time & Hearts
        winElapsedTimeText = CreateVictoryStatChip(
            statsCard.transform, "TimeChip", new Vector2(-250f, -34f),
            "Time", "00:00", Color.white, out winTimeChipLabelText, out winTimeChipObj, out winTimeChipRect);
        winHeartsText = CreateVictoryStatChip(
            statsCard.transform, "HeartsChip", new Vector2(-44f, -34f),
            "Hearts", "3 / 3", new Color(0.431f, 0.906f, 0.718f), out _, out _, out winHeartsChipRect);

        // Divider Line
        GameObject divider = new GameObject("CardDivider", typeof(RectTransform), typeof(Image));
        divider.transform.SetParent(statsCard.transform, false);
        Image divImg = divider.GetComponent<Image>();
        divImg.color = new Color(1f, 1f, 1f, 0.16f);
        divImg.raycastTarget = false;
        RectTransform divRt = divider.GetComponent<RectTransform>();
        divRt.anchorMin = new Vector2(0f, 0.5f);
        divRt.anchorMax = new Vector2(1f, 0.5f);
        divRt.anchoredPosition = new Vector2(0f, -6f);
        divRt.sizeDelta = new Vector2(-88f, 2f);

        // Main Campaign Milestone Progress Section
        winMilestoneSectionObj = new GameObject("WinMilestoneSection", typeof(RectTransform));
        winMilestoneSectionObj.transform.SetParent(statsCard.transform, false);
        RectTransform msRt = winMilestoneSectionObj.GetComponent<RectTransform>();
        msRt.anchorMin = new Vector2(0f, 0f);
        msRt.anchorMax = new Vector2(1f, 0f);
        msRt.pivot = new Vector2(0.5f, 0f);
        msRt.anchoredPosition = new Vector2(0f, 34f);
        msRt.sizeDelta = new Vector2(-88f, 118f);

        GameObject msLblObj = new GameObject("MilestoneLabel", typeof(RectTransform));
        msLblObj.transform.SetParent(winMilestoneSectionObj.transform, false);
        winMilestoneLabelText = msLblObj.AddComponent<TextMeshProUGUI>();
        StyleBoldTMP(winMilestoneLabelText, 26f, new Color(1f, 1f, 1f, 0.90f));
        winMilestoneLabelText.alignment = TextAlignmentOptions.MidlineLeft;
        winMilestoneLabelText.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform msLblRt = msLblObj.GetComponent<RectTransform>();
        msLblRt.anchorMin = new Vector2(0f, 1f);
        msLblRt.anchorMax = new Vector2(1f, 1f);
        msLblRt.pivot = new Vector2(0.5f, 1f);
        msLblRt.anchoredPosition = new Vector2(-70f, -4f);
        msLblRt.sizeDelta = new Vector2(-140f, 44f);

        GameObject msPctObj = new GameObject("MilestonePct", typeof(RectTransform));
        msPctObj.transform.SetParent(winMilestoneSectionObj.transform, false);
        winMilestonePctText = msPctObj.AddComponent<TextMeshProUGUI>();
        StyleBoldTMP(winMilestonePctText, 28f, new Color(0.988f, 0.827f, 0.302f));
        winMilestonePctText.alignment = TextAlignmentOptions.MidlineRight;
        winMilestonePctText.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform msPctRt = msPctObj.GetComponent<RectTransform>();
        msPctRt.anchorMin = new Vector2(1f, 1f);
        msPctRt.anchorMax = new Vector2(1f, 1f);
        msPctRt.pivot = new Vector2(1f, 1f);
        msPctRt.anchoredPosition = new Vector2(0f, -4f);
        msPctRt.sizeDelta = new Vector2(140f, 44f);

        GameObject trackObj = new GameObject(
            "MilestoneTrack", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
        trackObj.transform.SetParent(winMilestoneSectionObj.transform, false);
        Image trackImg = trackObj.GetComponent<Image>();
        ApplyPillStyle(trackImg, uiPillSprite, 22f);
        trackImg.color = new Color(0f, 0f, 0f, 0.25f);
        trackImg.raycastTarget = false;
        RectTransform trackRt = trackObj.GetComponent<RectTransform>();
        trackRt.anchorMin = new Vector2(0f, 0f);
        trackRt.anchorMax = new Vector2(1f, 0f);
        trackRt.pivot = new Vector2(0.5f, 0f);
        trackRt.anchoredPosition = new Vector2(0f, 14f);
        trackRt.sizeDelta = new Vector2(0f, 22f);

        GameObject fillObj = new GameObject("MilestoneFill", typeof(RectTransform), typeof(Image));
        fillObj.transform.SetParent(trackObj.transform, false);
        winMilestoneProgressFill = fillObj.GetComponent<Image>();
        ApplyPillStyle(winMilestoneProgressFill, winMilestoneFillSprite, 22f);
        winMilestoneProgressFill.color = Color.white;
        winMilestoneProgressFill.raycastTarget = false;
        currentWinMilestoneProgressDisplay = 0f;
        SetUniformProgressBarFill(winMilestoneProgressFill, 0f);

        // Challenge Status Alternative Footer
        winChallengeStatusObj = new GameObject("WinChallengeStatus", typeof(RectTransform));
        winChallengeStatusObj.transform.SetParent(statsCard.transform, false);
        RectTransform csRt = winChallengeStatusObj.GetComponent<RectTransform>();
        csRt.anchorMin = new Vector2(0f, 0f);
        csRt.anchorMax = new Vector2(1f, 0f);
        csRt.pivot = new Vector2(0.5f, 0f);
        csRt.anchoredPosition = new Vector2(0f, 34f);
        csRt.sizeDelta = new Vector2(-88f, 118f);

        GameObject csTxtObj = new GameObject("ChallengeStatusText", typeof(RectTransform));
        csTxtObj.transform.SetParent(winChallengeStatusObj.transform, false);
        winChallengeStatusText = csTxtObj.AddComponent<TextMeshProUGUI>();
        StyleBoldTMP(winChallengeStatusText, 28f, new Color(1f, 1f, 1f, 0.92f));
        RectTransform cstRt = csTxtObj.GetComponent<RectTransform>();
        cstRt.anchorMin = Vector2.zero;
        cstRt.anchorMax = Vector2.one;
        cstRt.sizeDelta = Vector2.zero;
        winChallengeStatusObj.SetActive(false);

        // Bottom Action Buttons
        GameObject bottomGroup = new GameObject("WinBottomButtons", typeof(RectTransform));
        bottomGroup.transform.SetParent(winModalObj.transform, false);
        RectTransform botRt = bottomGroup.GetComponent<RectTransform>();
        botRt.anchorMin = new Vector2(0f, 0f);
        botRt.anchorMax = new Vector2(1f, 0f);
        botRt.pivot = new Vector2(0.5f, 0f);
        botRt.anchoredPosition = new Vector2(0f, 68f);
        botRt.sizeDelta = new Vector2(-88f, 272f);

        // Gold Button: Watch Ad - 2x Coins
        GameObject doubleBtnObj = new GameObject(
            "WinDoubleCoinsBtn", typeof(RectTransform), typeof(Button), typeof(Image), typeof(Shadow), typeof(HorizontalLayoutGroup));
        doubleBtnObj.transform.SetParent(bottomGroup.transform, false);
        winDoubleCoinsButton = doubleBtnObj.GetComponent<Button>();
        Image doubleImg = doubleBtnObj.GetComponent<Image>();
        ApplyPillStyle(doubleImg, winGoldBtnSprite, 128f);
        doubleImg.color = Color.white;
        Shadow doubleShadow = doubleBtnObj.GetComponent<Shadow>();
        doubleShadow.effectColor = new Color(0.05f, 0.05f, 0.16f, 0.28f);
        doubleShadow.effectDistance = new Vector2(0f, -10f);
        RectTransform doubleRt = doubleBtnObj.GetComponent<RectTransform>();
        doubleRt.anchorMin = new Vector2(0.5f, 0f);
        doubleRt.anchorMax = new Vector2(0.5f, 0f);
        doubleRt.pivot = new Vector2(0.5f, 0f);
        doubleRt.anchoredPosition = new Vector2(0f, 142f);
        doubleRt.sizeDelta = new Vector2(940f, 128f);

        HorizontalLayoutGroup doubleLayout = doubleBtnObj.GetComponent<HorizontalLayoutGroup>();
        doubleLayout.childAlignment = TextAnchor.MiddleCenter;
        doubleLayout.spacing = 18f;
        doubleLayout.childControlWidth = true;
        doubleLayout.childControlHeight = false;
        doubleLayout.childForceExpandWidth = false;
        doubleLayout.childForceExpandHeight = false;

        GameObject adIconObj = new GameObject(
            "AdIcon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        adIconObj.transform.SetParent(doubleBtnObj.transform, false);
        Image adIconImg = adIconObj.GetComponent<Image>();
        adIconImg.sprite = videoAdIconSprite;
        adIconImg.color = new Color(0.059f, 0.090f, 0.165f);
        adIconImg.preserveAspect = true;
        adIconImg.raycastTarget = false;
        LayoutElement adIconLe = adIconObj.GetComponent<LayoutElement>();
        adIconLe.preferredWidth = 50f;
        adIconLe.preferredHeight = 40f;
        adIconObj.GetComponent<RectTransform>().sizeDelta = new Vector2(50f, 40f);

        GameObject doubleTxtObj = new GameObject("DoubleCoinsText", typeof(RectTransform));
        doubleTxtObj.transform.SetParent(doubleBtnObj.transform, false);
        winDoubleCoinsBtnText = doubleTxtObj.AddComponent<TextMeshProUGUI>();
        winDoubleCoinsBtnText.text = "Watch Ad - 2x Coins";
        StyleBoldTMP(winDoubleCoinsBtnText, 34f, new Color(0.059f, 0.090f, 0.165f));
        winDoubleCoinsBtnText.textWrappingMode = TextWrappingModes.NoWrap;
        doubleTxtObj.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 70f);

        winDoubleCoinsButton.onClick.AddListener(OnWinDoubleCoinsClicked);

        // White Button: Next Level (X+1) -> / <- Back to Challenges
        GameObject nextBtnObj = new GameObject(
            "WinNextBtn", typeof(RectTransform), typeof(Button), typeof(Image), typeof(Shadow), typeof(HorizontalLayoutGroup));
        nextBtnObj.transform.SetParent(bottomGroup.transform, false);
        Image nextImg = nextBtnObj.GetComponent<Image>();
        ApplyPillStyle(nextImg, winWhiteBtnSprite, 114f);
        nextImg.color = Color.white;
        Shadow nextShadow = nextBtnObj.GetComponent<Shadow>();
        nextShadow.effectColor = new Color(0.05f, 0.08f, 0.22f, 0.22f);
        nextShadow.effectDistance = new Vector2(0f, -8f);
        RectTransform nextRt = nextBtnObj.GetComponent<RectTransform>();
        winNextButtonRect = nextRt;
        nextRt.anchorMin = new Vector2(0.5f, 0f);
        nextRt.anchorMax = new Vector2(0.5f, 0f);
        nextRt.pivot = new Vector2(0.5f, 0f);
        nextRt.anchoredPosition = Vector2.zero;
        nextRt.sizeDelta = new Vector2(940f, 114f);

        HorizontalLayoutGroup nextLayout = nextBtnObj.GetComponent<HorizontalLayoutGroup>();
        nextLayout.childAlignment = TextAnchor.MiddleCenter;
        nextLayout.spacing = 14f;
        nextLayout.padding = new RectOffset(32, 32, 0, 0);
        nextLayout.childControlWidth = true;
        nextLayout.childControlHeight = false;
        nextLayout.childForceExpandWidth = false;
        nextLayout.childForceExpandHeight = false;

        Color nextBtnInk = new Color(0.263f, 0.220f, 0.792f); // #4338CA
        winNextLeftArrowObj = CreateButtonArrowIcon(nextBtnObj.transform, "LeftBackArrow", uiBackArrowSprite, nextBtnInk, 34f);
        winNextLeftArrowObj.SetActive(false);

        GameObject nextTxtObj = new GameObject("NextBtnText", typeof(RectTransform));
        nextTxtObj.transform.SetParent(nextBtnObj.transform, false);
        winNextBtnText = nextTxtObj.AddComponent<TextMeshProUGUI>();
        winNextBtnText.text = "Next Level";
        StyleBoldTMP(winNextBtnText, 34f, nextBtnInk);
        winNextBtnText.textWrappingMode = TextWrappingModes.NoWrap;
        winNextBtnText.raycastTarget = false;
        nextTxtObj.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 70f);

        winNextRightArrowObj = CreateButtonArrowIcon(nextBtnObj.transform, "RightNextArrow", uiNextArrowSprite, nextBtnInk, 34f);

        nextBtnObj.GetComponent<Button>().onClick.AddListener(OnWinNextClicked);

        winModalObj.SetActive(false);
    }

    TextMeshProUGUI CreateVictoryStatChip(
        Transform parent,
        string name,
        Vector2 anchoredTopRight,
        string label,
        string defaultValue,
        Color valueColor,
        out TextMeshProUGUI labelText,
        out GameObject chipObj,
        out RectTransform chipRect)
    {
        GameObject chip = new GameObject(name, typeof(RectTransform), typeof(Image));
        chipObj = chip;
        chip.transform.SetParent(parent, false);
        Image chipImg = chip.GetComponent<Image>();
        ApplyRoundedRectStyle(chipImg, winDarkChipSprite, 1.5f);
        chipImg.color = Color.white;
        chipImg.raycastTarget = false;
        RectTransform chipRt = chip.GetComponent<RectTransform>();
        chipRect = chipRt;
        chipRt.anchorMin = new Vector2(1f, 1f);
        chipRt.anchorMax = new Vector2(1f, 1f);
        chipRt.pivot = new Vector2(1f, 1f);
        chipRt.anchoredPosition = anchoredTopRight;
        chipRt.sizeDelta = new Vector2(190f, 122f);

        GameObject lblObj = new GameObject("ChipLabel", typeof(RectTransform));
        lblObj.transform.SetParent(chip.transform, false);
        labelText = lblObj.AddComponent<TextMeshProUGUI>();
        labelText.text = label;
        StyleBoldTMP(labelText, 22f, new Color(1f, 1f, 1f, 0.72f));
        labelText.fontStyle = FontStyles.Normal;
        RectTransform lblRt = lblObj.GetComponent<RectTransform>();
        lblRt.anchorMin = new Vector2(0.5f, 0.5f);
        lblRt.anchorMax = new Vector2(0.5f, 0.5f);
        lblRt.anchoredPosition = new Vector2(0f, 24f);
        lblRt.sizeDelta = new Vector2(170f, 34f);

        GameObject valObj = new GameObject("ChipValue", typeof(RectTransform));
        valObj.transform.SetParent(chip.transform, false);
        TextMeshProUGUI valTmp = valObj.AddComponent<TextMeshProUGUI>();
        valTmp.text = defaultValue;
        StyleBoldTMP(valTmp, 32f, valueColor);
        valTmp.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform valRt = valObj.GetComponent<RectTransform>();
        valRt.anchorMin = new Vector2(0.5f, 0.5f);
        valRt.anchorMax = new Vector2(0.5f, 0.5f);
        valRt.anchoredPosition = new Vector2(0f, -20f);
        valRt.sizeDelta = new Vector2(170f, 44f);

        return valTmp;
    }

    void OnWinDoubleCoinsClicked()
    {
        if (winDoubleCoinsClaimed) return;
        TriggerHaptic(false);

        PlaySimulatedVideoAd(() =>
        {
            if (winDoubleCoinsClaimed) return;
            winDoubleCoinsClaimed = true;

            int doubleCoins = lastWinBaseCoinsEarned * 2;
            int coinsToAdd = winBaseCoinsGranted ? lastWinBaseCoinsEarned : doubleCoins;
            winBaseCoinsGranted = true;
            AddCoins(coinsToAdd);
            RefreshHomeDashboard();

            if (winCoinRewardText != null)
                winCoinRewardText.text = $"+{doubleCoins} <size=28><color=#FFFFFFE6>Coins</color></size>";
            if (winTopCoinText != null)
                winTopCoinText.text = playerCoins.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

            if (winDoubleCoinsButton != null)
            {
                winDoubleCoinsButton.interactable = false;
                Image btnImg = winDoubleCoinsButton.GetComponent<Image>();
                if (btnImg != null) btnImg.color = new Color(1f, 1f, 1f, 0.55f);
            }
            if (winDoubleCoinsBtnText != null)
                winDoubleCoinsBtnText.text = $"2x Coins Claimed (+{doubleCoins})";

            if (audioFeedback != null)
                audioFeedback.PlayLevelComplete();
        });
    }

    void OnWinNextClicked()
    {
        TriggerHaptic(false);
        if (!winBaseCoinsGranted)
        {
            winBaseCoinsGranted = true;
            AddCoins(lastWinBaseCoinsEarned);
        }

        ClearContainerChildren(winConfettiContainer);
        if (winModalObj != null) winModalObj.SetActive(false);
        isPaused = false;

        if (isChallengeMode)
        {
            isChallengeMode = false;
            OpenChallengesScreen();
        }
        else
        {
            NextLevel();
        }
    }

    GameObject CreateCoralRoseModalHeader(
        Transform cardTransform,
        float headerHeight,
        string title,
        float titleY,
        out TextMeshProUGUI titleText,
        out RectTransform iconPlateRect)
    {
        GameObject headerObj = new GameObject(
            "CoralHeader", typeof(RectTransform), typeof(Image), typeof(Mask));
        headerObj.transform.SetParent(cardTransform, false);
        Image headerImg = headerObj.GetComponent<Image>();
        ApplyRoundedRectStyle(headerImg, failHeaderGradientSprite, 1.15f);
        headerImg.color = Color.white;
        headerObj.GetComponent<Mask>().showMaskGraphic = true;
        RectTransform headerRt = headerObj.GetComponent<RectTransform>();
        headerRt.anchorMin = new Vector2(0f, 1f);
        headerRt.anchorMax = new Vector2(1f, 1f);
        headerRt.pivot = new Vector2(0.5f, 1f);
        headerRt.anchoredPosition = Vector2.zero;
        headerRt.sizeDelta = new Vector2(0f, headerHeight);

        GameObject innerRaysObj = new GameObject(
            "InnerSunburstRays", typeof(RectTransform), typeof(Image));
        innerRaysObj.transform.SetParent(headerObj.transform, false);
        Image innerRaysImg = innerRaysObj.GetComponent<Image>();
        innerRaysImg.sprite = winRadialSunburstSprite;
        innerRaysImg.color = new Color(1f, 1f, 1f, 0.18f);
        innerRaysImg.raycastTarget = false;
        RectTransform innerRaysRt = innerRaysObj.GetComponent<RectTransform>();
        innerRaysRt.anchorMin = new Vector2(0.5f, 0.5f);
        innerRaysRt.anchorMax = new Vector2(0.5f, 0.5f);
        innerRaysRt.anchoredPosition = new Vector2(0f, 34f);
        innerRaysRt.sizeDelta = new Vector2(780f, 780f);
        activeSunburstRays.Add(innerRaysRt);

        GameObject iconPlate = new GameObject(
            "HeaderIconPlate", typeof(RectTransform), typeof(Image), typeof(Shadow));
        iconPlate.transform.SetParent(headerObj.transform, false);
        Image plateImg = iconPlate.GetComponent<Image>();
        ApplyCircleStyle(plateImg);
        plateImg.color = Color.white;
        plateImg.raycastTarget = false;
        Shadow plateShadow = iconPlate.GetComponent<Shadow>();
        plateShadow.effectColor = new Color(0f, 0f, 0f, 0.22f);
        plateShadow.effectDistance = new Vector2(0f, -10f);
        iconPlateRect = iconPlate.GetComponent<RectTransform>();
        iconPlateRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconPlateRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconPlateRect.anchoredPosition = new Vector2(0f, 52f);
        iconPlateRect.sizeDelta = new Vector2(184f, 184f);

        GameObject titleObj = new GameObject("HeaderTitle", typeof(RectTransform));
        titleObj.transform.SetParent(headerObj.transform, false);
        titleText = titleObj.AddComponent<TextMeshProUGUI>();
        titleText.text = title;
        StyleBoldTMP(titleText, 52f, Color.white);
        RectTransform titleRt = titleObj.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0.5f, 0.5f);
        titleRt.anchorMax = new Vector2(0.5f, 0.5f);
        titleRt.anchoredPosition = new Vector2(0f, titleY);
        titleRt.sizeDelta = new Vector2(760f, 82f);

        return headerObj;
    }

    void BuildOutOfLivesModal(Transform canvasTr)
    {
        gameOverModalObj = CreateRedSunburstModalOverlay(
            canvasTr, "GameOverModal", new Vector2(0f, 60f));

        // Top-Right Coin Pill
        GameObject coinPill = new GameObject(
            "FailCoinPill", typeof(RectTransform), typeof(Image), typeof(Shadow));
        coinPill.transform.SetParent(gameOverModalObj.transform, false);
        Image coinPillBg = coinPill.GetComponent<Image>();
        ApplyPillStyle(coinPillBg, uiPillSprite, 78f);
        coinPillBg.color = new Color(1f, 1f, 1f, 0.96f);
        Shadow coinPillSh = coinPill.GetComponent<Shadow>();
        coinPillSh.effectColor = new Color(0f, 0f, 0f, 0.24f);
        coinPillSh.effectDistance = new Vector2(0f, -8f);
        RectTransform coinPillRt = coinPill.GetComponent<RectTransform>();
        coinPillRt.anchorMin = new Vector2(1f, 1f);
        coinPillRt.anchorMax = new Vector2(1f, 1f);
        coinPillRt.pivot = new Vector2(1f, 1f);
        coinPillRt.anchoredPosition = new Vector2(-44f, -44f);
        coinPillRt.sizeDelta = new Vector2(246f, 78f);

        GameObject failCoinIcon = new GameObject("CoinIcon", typeof(RectTransform), typeof(Image));
        failCoinIcon.transform.SetParent(coinPill.transform, false);
        Image fCoinImg = failCoinIcon.GetComponent<Image>();
        fCoinImg.sprite = goldCoinSprite;
        fCoinImg.color = Color.white;
        fCoinImg.preserveAspect = true;
        fCoinImg.raycastTarget = false;
        RectTransform fCoinRt = failCoinIcon.GetComponent<RectTransform>();
        fCoinRt.anchorMin = new Vector2(0f, 0.5f);
        fCoinRt.anchorMax = new Vector2(0f, 0.5f);
        fCoinRt.pivot = new Vector2(0.5f, 0.5f);
        fCoinRt.anchoredPosition = new Vector2(44f, 0f);
        fCoinRt.sizeDelta = new Vector2(48f, 48f);

        GameObject failCoinTxtObj = new GameObject("FailCoinText", typeof(RectTransform));
        failCoinTxtObj.transform.SetParent(coinPill.transform, false);
        failCoinText = failCoinTxtObj.AddComponent<TextMeshProUGUI>();
        failCoinText.text = playerCoins.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
        StyleBoldTMP(failCoinText, 32f, new Color(0.118f, 0.161f, 0.231f)); // #1E293B
        failCoinText.alignment = TextAlignmentOptions.MidlineLeft;
        failCoinText.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform fCoinTxtRt = failCoinTxtObj.GetComponent<RectTransform>();
        fCoinTxtRt.anchorMin = Vector2.zero;
        fCoinTxtRt.anchorMax = Vector2.one;
        fCoinTxtRt.offsetMin = new Vector2(82f, 0f);
        fCoinTxtRt.offsetMax = new Vector2(-18f, 0f);

        // Centered White Rounded Card
        GameObject card = CreateCleanWhiteModalCardWithShadow(
            gameOverModalObj.transform, "OutOfLivesCard", new Vector2(840f, 856f));
        failCardRect = card.GetComponent<RectTransform>();

        // Top Coral-Rose Gradient Header with Clipped Inner Sunburst
        CreateCoralRoseModalHeader(
            card.transform, 390f, "Out of Lives!", -108f,
            out failHeaderTitleText, out failHeartPlateRect);

        GameObject bigBrokenHeart = new GameObject(
            "BrokenHeartIcon", typeof(RectTransform), typeof(Image));
        bigBrokenHeart.transform.SetParent(failHeartPlateRect, false);
        Image bhImg = bigBrokenHeart.GetComponent<Image>();
        bhImg.sprite = failBrokenHeartSprite;
        bhImg.color = new Color(0.957f, 0.247f, 0.369f); // #F43F5E
        bhImg.preserveAspect = true;
        bhImg.raycastTarget = false;
        bigBrokenHeart.GetComponent<RectTransform>().sizeDelta = new Vector2(96f, 96f);

        GameObject plusBadgeRing = new GameObject(
            "PlusBadgeRing", typeof(RectTransform), typeof(Image), typeof(Shadow));
        plusBadgeRing.transform.SetParent(failHeartPlateRect, false);
        Image pbRingImg = plusBadgeRing.GetComponent<Image>();
        ApplyCircleStyle(pbRingImg);
        pbRingImg.color = Color.white;
        pbRingImg.raycastTarget = false;
        Shadow pbShadow = plusBadgeRing.GetComponent<Shadow>();
        pbShadow.effectColor = new Color(0f, 0f, 0f, 0.20f);
        pbShadow.effectDistance = new Vector2(0f, -5f);
        RectTransform pbRingRt = plusBadgeRing.GetComponent<RectTransform>();
        pbRingRt.anchorMin = new Vector2(0.5f, 0.5f);
        pbRingRt.anchorMax = new Vector2(0.5f, 0.5f);
        pbRingRt.anchoredPosition = new Vector2(72f, 72f);
        pbRingRt.sizeDelta = new Vector2(84f, 84f);

        GameObject plusBadge = new GameObject(
            "PlusOneBadge", typeof(RectTransform), typeof(Image));
        plusBadge.transform.SetParent(plusBadgeRing.transform, false);
        Image pbImg = plusBadge.GetComponent<Image>();
        ApplyCircleStyle(pbImg);
        pbImg.color = new Color(0.145f, 0.388f, 0.922f); // #2563EB
        pbImg.raycastTarget = false;
        plusBadge.GetComponent<RectTransform>().sizeDelta = new Vector2(72f, 72f);

        GameObject pbTxtObj = new GameObject("PlusOneText", typeof(RectTransform));
        pbTxtObj.transform.SetParent(plusBadge.transform, false);
        failPlusBadgeText = pbTxtObj.AddComponent<TextMeshProUGUI>();
        failPlusBadgeText.text = "+1";
        StyleBoldTMP(failPlusBadgeText, 28f, Color.white);
        failPlusBadgeText.textWrappingMode = TextWrappingModes.NoWrap;
        pbTxtObj.GetComponent<RectTransform>().sizeDelta = new Vector2(70f, 70f);

        // Button 1: Emerald Gradient Watch Ad Revive
        GameObject watchAdBtn = new GameObject(
            "WatchAdReviveBtn", typeof(RectTransform), typeof(Button), typeof(Image), typeof(Shadow), typeof(HorizontalLayoutGroup));
        watchAdBtn.transform.SetParent(card.transform, false);
        Image watchAdBg = watchAdBtn.GetComponent<Image>();
        ApplyPillStyle(watchAdBg, failEmeraldBtnSprite, 114f);
        watchAdBg.color = Color.white;
        Shadow watchAdSh = watchAdBtn.GetComponent<Shadow>();
        watchAdSh.effectColor = new Color(0.063f, 0.725f, 0.506f, 0.32f);
        watchAdSh.effectDistance = new Vector2(0f, -10f);
        RectTransform watchAdRt = watchAdBtn.GetComponent<RectTransform>();
        watchAdRt.anchorMin = new Vector2(0.5f, 1f);
        watchAdRt.anchorMax = new Vector2(0.5f, 1f);
        watchAdRt.pivot = new Vector2(0.5f, 1f);
        watchAdRt.anchoredPosition = new Vector2(0f, -432f);
        watchAdRt.sizeDelta = new Vector2(740f, 114f);

        HorizontalLayoutGroup watchLayout = watchAdBtn.GetComponent<HorizontalLayoutGroup>();
        watchLayout.childAlignment = TextAnchor.MiddleCenter;
        watchLayout.spacing = 16f;
        watchLayout.childControlWidth = true;
        watchLayout.childControlHeight = false;
        watchLayout.childForceExpandWidth = false;
        watchLayout.childForceExpandHeight = false;

        GameObject wIconObj = new GameObject(
            "VideoAdIcon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        wIconObj.transform.SetParent(watchAdBtn.transform, false);
        Image wIconImg = wIconObj.GetComponent<Image>();
        wIconImg.sprite = videoAdIconSprite;
        wIconImg.color = Color.white;
        wIconImg.preserveAspect = true;
        wIconImg.raycastTarget = false;
        LayoutElement wIconLe = wIconObj.GetComponent<LayoutElement>();
        wIconLe.preferredWidth = 48f;
        wIconLe.preferredHeight = 38f;
        wIconObj.GetComponent<RectTransform>().sizeDelta = new Vector2(48f, 38f);

        GameObject wTxtObj = new GameObject("WatchAdText", typeof(RectTransform));
        wTxtObj.transform.SetParent(watchAdBtn.transform, false);
        failWatchAdBtnText = wTxtObj.AddComponent<TextMeshProUGUI>();
        failWatchAdBtnText.text = "Get +1 Life - Watch Ad";
        StyleBoldTMP(failWatchAdBtnText, 32f, Color.white);
        failWatchAdBtnText.textWrappingMode = TextWrappingModes.NoWrap;
        wTxtObj.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 64f);

        watchAdBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            TriggerHaptic(false);
            PlaySimulatedVideoAd(() => ApplyFailRevive(false));
        });

        // Button 2: Blue Coin Revive (150 Coins)
        GameObject coinReviveBtn = new GameObject(
            "CoinReviveBtn", typeof(RectTransform), typeof(Button), typeof(Image), typeof(Shadow), typeof(HorizontalLayoutGroup));
        coinReviveBtn.transform.SetParent(card.transform, false);
        Image coinRevBg = coinReviveBtn.GetComponent<Image>();
        ApplyPillStyle(coinRevBg, uiPillSprite, 114f);
        coinRevBg.color = new Color(0.145f, 0.388f, 0.922f);
        Shadow coinRevSh = coinReviveBtn.GetComponent<Shadow>();
        coinRevSh.effectColor = new Color(0.06f, 0.14f, 0.32f, 0.22f);
        coinRevSh.effectDistance = new Vector2(0f, -6f);
        RectTransform coinRevRt = coinReviveBtn.GetComponent<RectTransform>();
        coinRevRt.anchorMin = new Vector2(0.5f, 1f);
        coinRevRt.anchorMax = new Vector2(0.5f, 1f);
        coinRevRt.pivot = new Vector2(0.5f, 1f);
        coinRevRt.anchoredPosition = new Vector2(0f, -572f);
        coinRevRt.sizeDelta = new Vector2(740f, 114f);

        HorizontalLayoutGroup coinLayout = coinReviveBtn.GetComponent<HorizontalLayoutGroup>();
        coinLayout.childAlignment = TextAnchor.MiddleCenter;
        coinLayout.spacing = 16f;
        coinLayout.childControlWidth = true;
        coinLayout.childControlHeight = false;
        coinLayout.childForceExpandWidth = false;
        coinLayout.childForceExpandHeight = false;

        GameObject cIconObj = new GameObject(
            "CoinIcon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        cIconObj.transform.SetParent(coinReviveBtn.transform, false);
        Image cIconImg = cIconObj.GetComponent<Image>();
        cIconImg.sprite = goldCoinSprite;
        cIconImg.color = Color.white;
        cIconImg.preserveAspect = true;
        cIconImg.raycastTarget = false;
        LayoutElement cIconLe = cIconObj.GetComponent<LayoutElement>();
        cIconLe.preferredWidth = 46f;
        cIconLe.preferredHeight = 46f;
        cIconObj.GetComponent<RectTransform>().sizeDelta = new Vector2(46f, 46f);

        GameObject cTxtObj = new GameObject("CoinReviveText", typeof(RectTransform));
        cTxtObj.transform.SetParent(coinReviveBtn.transform, false);
        failCoinReviveBtnText = cTxtObj.AddComponent<TextMeshProUGUI>();
        failCoinReviveBtnText.text = "Revive - 150 Coins";
        StyleBoldTMP(failCoinReviveBtnText, 32f, Color.white);
        failCoinReviveBtnText.textWrappingMode = TextWrappingModes.NoWrap;
        cTxtObj.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 64f);

        coinReviveBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            TriggerHaptic(false);
            if (playerCoins < 150)
            {
                ShowFailToast("Not enough coins! Watch Ad.");
                return;
            }
            ApplyFailRevive(true);
        });

        // Button 3: Soft Light Grey Restart Button
        GameObject retryBtn = new GameObject(
            "RestartGameBtn", typeof(RectTransform), typeof(Button), typeof(Image));
        retryBtn.transform.SetParent(card.transform, false);
        Image retryBg = retryBtn.GetComponent<Image>();
        ApplyPillStyle(retryBg, uiPillSprite, 96f);
        retryBg.color = new Color(0.945f, 0.961f, 0.976f);
        RectTransform retryRt = retryBtn.GetComponent<RectTransform>();
        retryRt.anchorMin = new Vector2(0.5f, 1f);
        retryRt.anchorMax = new Vector2(0.5f, 1f);
        retryRt.pivot = new Vector2(0.5f, 1f);
        retryRt.anchoredPosition = new Vector2(0f, -712f);
        retryRt.sizeDelta = new Vector2(740f, 96f);

        GameObject retryTxtObj = new GameObject("RestartText", typeof(RectTransform));
        retryTxtObj.transform.SetParent(retryBtn.transform, false);
        failRestartBtnText = retryTxtObj.AddComponent<TextMeshProUGUI>();
        failRestartBtnText.text = "Restart Level";
        StyleBoldTMP(failRestartBtnText, 28f, new Color(0.278f, 0.333f, 0.412f)); // #475569
        failRestartBtnText.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform retryTxtRt = retryTxtObj.GetComponent<RectTransform>();
        retryTxtRt.anchorMin = Vector2.zero;
        retryTxtRt.anchorMax = Vector2.one;
        retryTxtRt.sizeDelta = Vector2.zero;

        retryBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            TriggerHaptic(false);
            HideFailToast();
            gameOverModalObj.SetActive(false);
            isPaused = false;
            RestartCurrentRun();
        });

        // Compact Back to Challenges Link (visible only during Challenge Mode)
        failExitChallengeBtnObj = new GameObject(
            "BackToChallengesBtn", typeof(RectTransform), typeof(Button), typeof(Image));
        failExitChallengeBtnObj.transform.SetParent(card.transform, false);
        failExitChallengeBtnObj.GetComponent<Image>().color = Color.clear;
        RectTransform exitRt = failExitChallengeBtnObj.GetComponent<RectTransform>();
        exitRt.anchorMin = new Vector2(0.5f, 1f);
        exitRt.anchorMax = new Vector2(0.5f, 1f);
        exitRt.pivot = new Vector2(0.5f, 1f);
        exitRt.anchoredPosition = new Vector2(0f, -826f);
        exitRt.sizeDelta = new Vector2(520f, 68f);

        GameObject exitTxtObj = new GameObject("ExitText", typeof(RectTransform));
        exitTxtObj.transform.SetParent(failExitChallengeBtnObj.transform, false);
        TextMeshProUGUI exitTmp = exitTxtObj.AddComponent<TextMeshProUGUI>();
        exitTmp.text = "Back to Challenges";
        StyleBoldTMP(exitTmp, 26f, new Color(0.392f, 0.455f, 0.545f));
        RectTransform etRt = exitTxtObj.GetComponent<RectTransform>();
        etRt.anchorMin = Vector2.zero;
        etRt.anchorMax = Vector2.one;
        etRt.sizeDelta = Vector2.zero;

        failExitChallengeBtnObj.GetComponent<Button>().onClick.AddListener(() =>
        {
            TriggerHaptic(false);
            HideFailToast();
            gameOverModalObj.SetActive(false);
            isChallengeMode = false;
            activeChallengeInitialSnapshot = null;
            OpenChallengesScreen();
        });
        failExitChallengeBtnObj.SetActive(false);

        // Modal In-Place Feedback Toast
        failToastObj = new GameObject(
            "FailToast", typeof(RectTransform), typeof(Image), typeof(Shadow));
        failToastObj.transform.SetParent(gameOverModalObj.transform, false);
        Image toastBg = failToastObj.GetComponent<Image>();
        ApplyPillStyle(toastBg, uiPillSprite, 76f);
        toastBg.color = new Color(0.059f, 0.090f, 0.165f, 0.96f); // #0F172A
        toastBg.raycastTarget = false;
        Shadow toastSh = failToastObj.GetComponent<Shadow>();
        toastSh.effectColor = new Color(0f, 0f, 0f, 0.30f);
        toastSh.effectDistance = new Vector2(0f, -10f);
        RectTransform toastRt = failToastObj.GetComponent<RectTransform>();
        toastRt.anchorMin = new Vector2(0.5f, 1f);
        toastRt.anchorMax = new Vector2(0.5f, 1f);
        toastRt.pivot = new Vector2(0.5f, 1f);
        toastRt.anchoredPosition = new Vector2(0f, -148f);
        toastRt.sizeDelta = new Vector2(620f, 76f);

        GameObject toastTxtObj = new GameObject("ToastText", typeof(RectTransform));
        toastTxtObj.transform.SetParent(failToastObj.transform, false);
        failToastText = toastTxtObj.AddComponent<TextMeshProUGUI>();
        StyleBoldTMP(failToastText, 26f, Color.white);
        failToastText.raycastTarget = false;
        RectTransform ttRt = toastTxtObj.GetComponent<RectTransform>();
        ttRt.anchorMin = Vector2.zero;
        ttRt.anchorMax = Vector2.one;
        ttRt.offsetMin = new Vector2(20f, 0f);
        ttRt.offsetMax = new Vector2(-20f, 0f);
        failToastObj.SetActive(false);

        gameOverModalObj.SetActive(false);
    }

    void RefreshOutOfLivesModalUI()
    {
        if (failCoinText != null)
            failCoinText.text = playerCoins.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

        if (currentFailReason == FailReason.TimeExpired)
        {
            if (failHeaderTitleText != null) failHeaderTitleText.text = "Time's Up!";
            if (failPlusBadgeText != null) failPlusBadgeText.text = "+30s";
            if (failWatchAdBtnText != null) failWatchAdBtnText.text = "+30s - Watch Ad";
        }
        else if (currentFailReason == FailReason.OutOfMoves)
        {
            if (failHeaderTitleText != null) failHeaderTitleText.text = "Out of Moves!";
            if (failPlusBadgeText != null) failPlusBadgeText.text = "+5";
            if (failWatchAdBtnText != null) failWatchAdBtnText.text = "+5 Moves - Watch Ad";
        }
        else
        {
            if (failHeaderTitleText != null) failHeaderTitleText.text = "Out of Lives!";
            if (failPlusBadgeText != null) failPlusBadgeText.text = "+1";
            if (failWatchAdBtnText != null) failWatchAdBtnText.text = "Get +1 Life - Watch Ad";
        }

        if (failCoinReviveBtnText != null)
            failCoinReviveBtnText.text = "Revive - 150 Coins";

        if (failRestartBtnText != null)
        {
            failRestartBtnText.text = isChallengeMode
                ? $"Retry {GetChallengeModeLabel(activeChallengeMode)}"
                : $"Restart Level {currentLevel}";
        }

        if (failExitChallengeBtnObj != null)
            failExitChallengeBtnObj.SetActive(isChallengeMode);

        if (failCardRect != null)
            failCardRect.sizeDelta = new Vector2(840f, isChallengeMode ? 932f : 856f);

        HideFailToast();
    }

    void ApplyFailRevive(bool spentCoins)
    {
        if (spentCoins)
        {
            if (playerCoins < 150)
            {
                ShowFailToast("Not enough coins! Watch Ad.");
                return;
            }
            playerCoins -= 150;
            SaveProgress();
            UpdateCoinAndHintUI();
        }

        HideFailToast();
        if (gameOverModalObj != null) gameOverModalObj.SetActive(false);
        isPaused = false;

        if (currentFailReason == FailReason.TimeExpired)
        {
            timeRemaining = 30f;
            isTimerActive = true;
            if (timerPillObj != null) timerPillObj.SetActive(true);
            UpdateTimerUI();
        }
        else if (currentFailReason == FailReason.OutOfMoves)
        {
            challengeTapCount = Mathf.Max(0, challengeTapCount - 5);
        }
        else
        {
            bool isZeroHearts = isChallengeMode && activeChallengeMode == ChallengeMode.ZeroHearts;
            lives = isZeroHearts ? 0 : 1;
            if (totalTimerDuration > 0f && timeRemaining <= 3f)
            {
                timeRemaining = Mathf.Max(timeRemaining, 30f);
                isTimerActive = true;
                UpdateTimerUI();
            }
            UpdateHeartsUI();
        }

        if (!isChallengeMode)
        {
            MarkCampaignMovePerformed();
            SaveUnfinishedCampaignSnapshot();
        }
        else
        {
            isChallengeRunTerminated = false;
            SaveUnfinishedChallengeSnapshot();
        }
    }

    void ShowFailToast(string message)
    {
        PlayBlockedSound();
        if (failToastObj == null || failToastText == null) return;
        failToastText.text = message;
        failToastObj.SetActive(true);
        failToastObj.transform.SetAsLastSibling();
        if (failToastRoutine != null)
            StopCoroutine(failToastRoutine);
        int version = ++failToastVersion;
        failToastRoutine = StartCoroutine(HideFailToastAfterDelay(version));
    }

    void HideFailToast()
    {
        failToastVersion++;
        if (failToastRoutine != null)
        {
            StopCoroutine(failToastRoutine);
            failToastRoutine = null;
        }
        if (failToastObj != null)
            failToastObj.SetActive(false);
    }

    IEnumerator HideFailToastAfterDelay(int version)
    {
        yield return new WaitForSecondsRealtime(2.4f);
        if (version == failToastVersion && failToastObj != null)
            failToastObj.SetActive(false);
        failToastRoutine = null;
    }

    // Point 11: Yellow Sunburst "Get a Hint" Popup
    void BuildGetHintAdModal(Transform canvasTr)
    {
        Transform existing = canvasTr.Find("GetHintModal");
        if (existing != null) Destroy(existing.gameObject);

        hintAdModalObj = new GameObject("GetHintModal", typeof(RectTransform), typeof(Image));
        hintAdModalObj.transform.SetParent(canvasTr, false);
        EnsureRedSunburstBackdrop(hintAdModalObj);

        GameObject card = CreateYellowSunburstModalCard(hintAdModalObj.transform, "HintCard", new Vector2(820f, 780f));

        GameObject tObj = new GameObject("Title", typeof(RectTransform));
        tObj.transform.SetParent(card.transform, false);
        TextMeshProUGUI tt = tObj.AddComponent<TextMeshProUGUI>();
        tt.text = "Get a Hint";
        StyleBoldTMP(tt, 54f, new Color(0.12f, 0.07f, 0.02f));
        RectTransform tRt = tObj.GetComponent<RectTransform>();
        tRt.anchoredPosition = new Vector2(0f, 260f);
        tRt.sizeDelta = new Vector2(720f, 85f);

        GameObject bulbIconObj = new GameObject("BulbPreview", typeof(RectTransform), typeof(Image));
        bulbIconObj.transform.SetParent(card.transform, false);
        Image bImg = bulbIconObj.GetComponent<Image>();
        bImg.sprite = hintIconSprite;
        bImg.color = Color.white;
        bImg.preserveAspect = true;
        bImg.raycastTarget = false;
        RectTransform bRt = bulbIconObj.GetComponent<RectTransform>();
        bRt.anchoredPosition = new Vector2(0f, 85f);
        bRt.sizeDelta = new Vector2(110f, 110f);

        GameObject adBtn = CreatePillButton(card.transform, "WatchAdHintBtn", "Watch Video Ad", new Color(0.18f, 0.68f, 0.30f), Color.white, new Vector2(0f, -85f), new Vector2(660f, 125f), 40f, true);
        adBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            PlaySimulatedVideoAd(() =>
            {
                remainingHints += 1;
                SaveProgress();
                UpdateCoinAndHintUI();
                RefreshBoosterBadges();
                if (hintAdModalObj != null) hintAdModalObj.SetActive(false);
                isPaused = false;
            });
        });

        GameObject coinBtn = CreatePillButton(card.transform, "CoinHintBtn", "Get x3 (500 Coins)", Color.white, new Color(0.12f, 0.46f, 0.96f), new Vector2(0f, -225f), new Vector2(660f, 120f), 38f, false);
        AddCoinIconToButton(coinBtn);
        hintCoinButtonText = coinBtn.GetComponentInChildren<TextMeshProUGUI>();
        coinBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            if (playerCoins >= 500)
            {
                playerCoins -= 500;
                remainingHints += 3;
                SaveProgress();
                UpdateCoinAndHintUI();
                RefreshBoosterBadges();
                PlayBoosterSound();
                if (hintAdModalObj != null) hintAdModalObj.SetActive(false);
                isPaused = false;
            }
            else if (hintCoinButtonText != null)
            {
                PlayBlockedSound();
                hintCoinButtonText.text = $"Need 500 Coins ({playerCoins})";
            }
        });

        GameObject closeBtn = CreateBorderlessTextButton(card.transform, "CloseHintBtn", "Close", new Color(0.16f, 0.10f, 0.02f), new Vector2(0f, -330f), new Vector2(380f, 75f), 38f);
        closeBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            hintAdModalObj.SetActive(false);
            isPaused = false;
        });

        hintAdModalObj.SetActive(false);
    }

    // Point 6 & 11: Yellow Sunburst "Get a Grid Guide" Popup (matching 80789f93...jpg!)
    void BuildGetGridGuideAdModal(Transform canvasTr)
    {
        Transform existing = canvasTr.Find("GetGridGuideModal");
        if (existing != null) Destroy(existing.gameObject);

        gridGuideAdModalObj = new GameObject("GetGridGuideModal", typeof(RectTransform), typeof(Image));
        gridGuideAdModalObj.transform.SetParent(canvasTr, false);
        EnsureRedSunburstBackdrop(gridGuideAdModalObj);

        GameObject card = CreateYellowSunburstModalCard(gridGuideAdModalObj.transform, "GridGuideCard", new Vector2(820f, 780f));

        GameObject tObj = new GameObject("Title", typeof(RectTransform));
        tObj.transform.SetParent(card.transform, false);
        TextMeshProUGUI tt = tObj.AddComponent<TextMeshProUGUI>();
        tt.text = "Get a Grid Guide";
        StyleBoldTMP(tt, 54f, new Color(0.12f, 0.07f, 0.02f));
        RectTransform tRt = tObj.GetComponent<RectTransform>();
        tRt.anchoredPosition = new Vector2(0f, 260f);
        tRt.sizeDelta = new Vector2(720f, 85f);

        GameObject rulerObj = new GameObject("RulerPreview", typeof(RectTransform), typeof(Image));
        rulerObj.transform.SetParent(card.transform, false);
        Image rImg = rulerObj.GetComponent<Image>();
        rImg.sprite = gridGuideIconSprite;
        rImg.color = Color.white;
        rImg.preserveAspect = true;
        rImg.raycastTarget = false;
        RectTransform rRt = rulerObj.GetComponent<RectTransform>();
        rRt.anchoredPosition = new Vector2(0f, 85f);
        rRt.sizeDelta = new Vector2(110f, 110f);

        GameObject adBtn = CreatePillButton(card.transform, "WatchAdGridBtn", "Watch Video Ad", new Color(0.18f, 0.68f, 0.30f), Color.white, new Vector2(0f, -85f), new Vector2(660f, 125f), 40f, true);
        adBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            PlaySimulatedVideoAd(() =>
            {
                remainingGridGuides += 1;
                SaveProgress();
                UpdateCoinAndHintUI();
                RefreshBoosterBadges();
                if (gridGuideAdModalObj != null) gridGuideAdModalObj.SetActive(false);
                isPaused = false;
            });
        });

        GameObject coinBtn = CreatePillButton(card.transform, "CoinGridBtn", "Get Grid Guide (100 Coins)", Color.white, new Color(0.12f, 0.46f, 0.96f), new Vector2(0f, -225f), new Vector2(660f, 120f), 38f, false);
        AddCoinIconToButton(coinBtn);
        gridGuideCoinButtonText = coinBtn.GetComponentInChildren<TextMeshProUGUI>();
        coinBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            if (playerCoins >= 100)
            {
                playerCoins -= 100;
                remainingGridGuides += 1;
                SaveProgress();
                UpdateCoinAndHintUI();
                RefreshBoosterBadges();
                PlayBoosterSound();
                if (gridGuideAdModalObj != null) gridGuideAdModalObj.SetActive(false);
                isPaused = false;
            }
            else if (gridGuideCoinButtonText != null)
            {
                PlayBlockedSound();
                gridGuideCoinButtonText.text = $"Need 100 Coins ({playerCoins})";
            }
        });

        GameObject closeBtn = CreateBorderlessTextButton(card.transform, "CloseGridBtn", "Close", new Color(0.16f, 0.10f, 0.02f), new Vector2(0f, -330f), new Vector2(380f, 75f), 38f);
        closeBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            gridGuideAdModalObj.SetActive(false);
            isPaused = false;
        });

        gridGuideAdModalObj.SetActive(false);
    }

    // Point 9: 50% Timer Completed Popup -> Watch Video Ad to Remove Timer Completely!
    void BuildHalfTimeRemoveTimerModal(Transform canvasTr)
    {
        halfTimeAdModalObj = CreateRedSunburstModalOverlay(
            canvasTr, "HalfTimeModal", new Vector2(0f, 60f));

        GameObject card = CreateCleanWhiteModalCardWithShadow(
            halfTimeAdModalObj.transform, "HalfTimeCard", new Vector2(840f, 836f));

        CreateCoralRoseModalHeader(
            card.transform, 370f, "50% Time Left!", -98f,
            out _, out RectTransform timerPlateRect);

        GameObject clockIconObj = new GameObject(
            "TimerClockIcon", typeof(RectTransform), typeof(Image));
        clockIconObj.transform.SetParent(timerPlateRect, false);
        Image clockImg = clockIconObj.GetComponent<Image>();
        clockImg.sprite = GetOrCreateUiIconSprite(UiIcon.Clock);
        clockImg.color = new Color(0.957f, 0.247f, 0.369f); // #F43F5E
        clockImg.preserveAspect = true;
        clockImg.raycastTarget = false;
        clockIconObj.GetComponent<RectTransform>().sizeDelta = new Vector2(104f, 104f);

        GameObject subObj = new GameObject("Sub", typeof(RectTransform));
        subObj.transform.SetParent(card.transform, false);
        TextMeshProUGUI st = subObj.AddComponent<TextMeshProUGUI>();
        st.text = "Watch a short video ad to remove\nthe timer for this level!";
        StyleBoldTMP(st, 30f, new Color(0.278f, 0.333f, 0.412f)); // #475569
        st.fontStyle = FontStyles.Normal;
        st.textWrappingMode = TextWrappingModes.Normal;
        RectTransform sRt = subObj.GetComponent<RectTransform>();
        sRt.anchorMin = new Vector2(0.5f, 1f);
        sRt.anchorMax = new Vector2(0.5f, 1f);
        sRt.pivot = new Vector2(0.5f, 1f);
        sRt.anchoredPosition = new Vector2(0f, -408f);
        sRt.sizeDelta = new Vector2(740f, 102f);

        // Vibrant Emerald Green "Remove Timer" Button
        GameObject adBtn = new GameObject(
            "RemoveTimerAdBtn", typeof(RectTransform), typeof(Button), typeof(Image), typeof(Shadow), typeof(HorizontalLayoutGroup));
        adBtn.transform.SetParent(card.transform, false);
        Image adBg = adBtn.GetComponent<Image>();
        ApplyPillStyle(adBg, failEmeraldBtnSprite, 116f);
        adBg.color = Color.white;
        Shadow adSh = adBtn.GetComponent<Shadow>();
        adSh.effectColor = new Color(0.063f, 0.725f, 0.506f, 0.32f);
        adSh.effectDistance = new Vector2(0f, -10f);
        RectTransform adRt = adBtn.GetComponent<RectTransform>();
        adRt.anchorMin = new Vector2(0.5f, 1f);
        adRt.anchorMax = new Vector2(0.5f, 1f);
        adRt.pivot = new Vector2(0.5f, 1f);
        adRt.anchoredPosition = new Vector2(0f, -540f);
        adRt.sizeDelta = new Vector2(740f, 116f);

        HorizontalLayoutGroup adLayout = adBtn.GetComponent<HorizontalLayoutGroup>();
        adLayout.childAlignment = TextAnchor.MiddleCenter;
        adLayout.spacing = 16f;
        adLayout.childControlWidth = true;
        adLayout.childControlHeight = false;
        adLayout.childForceExpandWidth = false;
        adLayout.childForceExpandHeight = false;

        GameObject adIconObj = new GameObject(
            "VideoAdIcon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        adIconObj.transform.SetParent(adBtn.transform, false);
        Image adIconImg = adIconObj.GetComponent<Image>();
        adIconImg.sprite = videoAdIconSprite;
        adIconImg.color = Color.white;
        adIconImg.preserveAspect = true;
        adIconImg.raycastTarget = false;
        LayoutElement adIconLe = adIconObj.GetComponent<LayoutElement>();
        adIconLe.preferredWidth = 48f;
        adIconLe.preferredHeight = 38f;
        adIconObj.GetComponent<RectTransform>().sizeDelta = new Vector2(48f, 38f);

        GameObject adTxtObj = new GameObject("RemoveTimerText", typeof(RectTransform));
        adTxtObj.transform.SetParent(adBtn.transform, false);
        TextMeshProUGUI adTxt = adTxtObj.AddComponent<TextMeshProUGUI>();
        adTxt.text = "Remove Timer";
        StyleBoldTMP(adTxt, 34f, Color.white);
        adTxt.textWrappingMode = TextWrappingModes.NoWrap;
        adTxtObj.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 64f);

        adBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            TriggerHaptic(false);
            PlaySimulatedVideoAd(() =>
            {
                isTimerActive = false;
                isTimerRemovedForCurrentRun = true;
                if (timerPillObj != null) timerPillObj.SetActive(false);
                halfTimeAdModalObj.SetActive(false);
                isPaused = false;
                SaveUnfinishedActiveRunSnapshot();
            });
        });

        // Soft Light-Grey "Continue With Timer" Button
        GameObject contBtn = new GameObject(
            "KeepTimerBtn", typeof(RectTransform), typeof(Button), typeof(Image));
        contBtn.transform.SetParent(card.transform, false);
        Image contBg = contBtn.GetComponent<Image>();
        ApplyPillStyle(contBg, uiPillSprite, 100f);
        contBg.color = new Color(0.945f, 0.961f, 0.976f);
        RectTransform contRt = contBtn.GetComponent<RectTransform>();
        contRt.anchorMin = new Vector2(0.5f, 1f);
        contRt.anchorMax = new Vector2(0.5f, 1f);
        contRt.pivot = new Vector2(0.5f, 1f);
        contRt.anchoredPosition = new Vector2(0f, -684f);
        contRt.sizeDelta = new Vector2(740f, 100f);

        GameObject contTxtObj = new GameObject("KeepTimerText", typeof(RectTransform));
        contTxtObj.transform.SetParent(contBtn.transform, false);
        TextMeshProUGUI contTxt = contTxtObj.AddComponent<TextMeshProUGUI>();
        contTxt.text = "Continue With Timer";
        StyleBoldTMP(contTxt, 28f, new Color(0.278f, 0.333f, 0.412f)); // #475569
        contTxt.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform contTxtRt = contTxtObj.GetComponent<RectTransform>();
        contTxtRt.anchorMin = Vector2.zero;
        contTxtRt.anchorMax = Vector2.one;
        contTxtRt.sizeDelta = Vector2.zero;

        contBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            TriggerHaptic(false);
            halfTimeAdModalObj.SetActive(false);
            isPaused = false;
        });

        halfTimeAdModalObj.SetActive(false);
    }

    // Point 2: Home Screen Layout Order:
    // Builds the active legacy home dashboard and its responsive bottom navigation.
    void BuildHomeScreen(Transform canvasTr)
    {
        Transform existing = canvasTr.Find("HomeScreen");
        if (existing != null) Destroy(existing.gameObject);

        homeScreenObj = new GameObject("HomeScreen", typeof(RectTransform), typeof(Image));
        homeScreenObj.transform.SetParent(canvasTr, false);
        Image bg = homeScreenObj.GetComponent<Image>();
        bg.color = Color.white;
        bg.raycastTarget = true;
        RectTransform rt = homeScreenObj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.sizeDelta = Vector2.zero;

        CreateCoinWallet(homeScreenObj.transform, "HomeCoinPill", new Vector2(0f, 1f), new Vector2(214f, -135f), new Vector2(340f, 92f), out homeCoinText);

        GameObject challengeCard = CreateHomeFeatureCard(
            homeScreenObj.transform, "ChallengeFeatureCard", -252f, new Vector2(476f, 446f),
            "SOLO MODE", "Challenge", "Speed Run",
            new Color(0.22f, 0.74f, 0.97f), new Color(0.15f, 0.39f, 0.92f), new Color(0.12f, 0.25f, 0.69f),
            friendsTrophySprite, true);
        homeChallengeCardRect = challengeCard.GetComponent<RectTransform>();
        challengeCard.GetComponent<Button>().onClick.AddListener(() =>
        {
            TriggerHaptic(false);
            OpenChallengesScreen();
        });

        GameObject friendsCard = CreateHomeFeatureCard(
            homeScreenObj.transform, "PlayFriendsFeatureCard", 252f, new Vector2(476f, 446f),
            "2 PLAYERS", "Play Friends", "Invite",
            new Color(1.00f, 0.40f, 0.48f), new Color(0.96f, 0.22f, 0.36f), new Color(0.79f, 0.13f, 0.29f),
            GetOrCreateUiIconSprite(UiIcon.Users), false);
        homeFriendsCardRect = friendsCard.GetComponent<RectTransform>();
        friendsCard.GetComponent<Button>().onClick.AddListener(() =>
        {
            TriggerHaptic(false);
            OpenMultiplayerComingSoonModal();
        });

        if (responsiveCanvas != null && responsiveCanvas.scaleFactor > 0.0001f)
        {
            Rect safe = Screen.safeArea.width > 0f && Screen.safeArea.height > 0f
                ? Screen.safeArea
                : new Rect(0f, 0f, Screen.width, Screen.height);
            float sf = responsiveCanvas.scaleFactor;
            UpdateHomeFeatureCardsLayout(
                sf,
                safe.xMin / sf,
                (Screen.width - safe.xMax) / sf,
                (Screen.height - safe.yMax) / sf);
        }

        Transform existingFreeGift = homeScreenObj.transform.Find("FreeGiftBadge");
        if (existingFreeGift != null) Destroy(existingFreeGift.gameObject);

        GameObject titleObject = new GameObject("GameTitle", typeof(RectTransform));
        titleObject.transform.SetParent(homeScreenObj.transform, false);
        TextMeshProUGUI title = titleObject.AddComponent<TextMeshProUGUI>();
        title.text = "Snake Puzzle";
        StyleBoldTMP(title, 82f, new Color(0.16f, 0.21f, 0.31f));
        RectTransform titleRect = titleObject.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 0.5f);
        titleRect.anchorMax = new Vector2(0.5f, 0.5f);
        titleRect.anchoredPosition = new Vector2(0f, -160f);
        titleRect.sizeDelta = new Vector2(920f, 125f);
        homeTitleRect = titleRect;

        GameObject playButtonShadow = new GameObject("PlayButtonShadow", typeof(RectTransform));
        playButtonShadow.transform.SetParent(homeScreenObj.transform, false);
        RectTransform playShadowRect = playButtonShadow.GetComponent<RectTransform>();
        playShadowRect.anchorMin = new Vector2(0.5f, 0f);
        playShadowRect.anchorMax = new Vector2(0.5f, 0f);
        playShadowRect.anchoredPosition = new Vector2(0f, 330f);
        playShadowRect.sizeDelta = new Vector2(900f, 154f);
        homePlayShadowRect = playShadowRect;

        GameObject playDropShadowObj = new GameObject("HomePlayDropShadow", typeof(RectTransform), typeof(Image));
        playDropShadowObj.transform.SetParent(playButtonShadow.transform, false);
        playDropShadowObj.transform.SetAsFirstSibling();
        Image playDropImg = playDropShadowObj.GetComponent<Image>();
        ApplyPillStyle(playDropImg, uiPillSprite, 154f);
        playDropImg.color = new Color(0.114f, 0.306f, 0.847f, 0.28f);
        playDropImg.raycastTarget = false;
        homePlayDropShadowImage = playDropImg;
        RectTransform playDropRect = playDropShadowObj.GetComponent<RectTransform>();
        playDropRect.anchorMin = new Vector2(0.5f, 0.5f);
        playDropRect.anchorMax = new Vector2(0.5f, 0.5f);
        playDropRect.anchoredPosition = new Vector2(0f, -10f);
        playDropRect.sizeDelta = new Vector2(896f, 154f);
        homePlayDropShadowRect = playDropRect;

        GameObject playButton = new GameObject("HomePlayButton", typeof(RectTransform), typeof(Button), typeof(Image));
        playButton.transform.SetParent(playButtonShadow.transform, false);
        playButton.transform.SetAsLastSibling();
        Button playButtonComponent = playButton.GetComponent<Button>();
        Image playImage = playButton.GetComponent<Image>();
        if (homePlayButtonGradientSprite == null)
            homePlayButtonGradientSprite = CreateHomePlayButtonSprite(256, 256);
        ApplyPillStyle(playImage, homePlayButtonGradientSprite, 154f);
        playImage.enabled = true;
        playImage.color = Color.white;
        playButtonComponent.targetGraphic = playImage;
        homePlayButtonImage = playImage;
        RectTransform playRect = playButton.GetComponent<RectTransform>();
        playRect.anchorMin = new Vector2(0.5f, 0.5f);
        playRect.anchorMax = new Vector2(0.5f, 0.5f);
        playRect.anchoredPosition = Vector2.zero;
        playRect.sizeDelta = new Vector2(900f, 154f);
        homePlayButtonRect = playRect;
        playButtonComponent.onClick.AddListener(StartCampaignFromHome);

        GameObject shimmerClip = new GameObject("PlayShimmerClip", typeof(RectTransform), typeof(Image), typeof(Mask));
        shimmerClip.transform.SetParent(playButton.transform, false);
        shimmerClip.transform.SetAsFirstSibling();
        Image shimmerClipMask = shimmerClip.GetComponent<Image>();
        ApplyPillStyle(shimmerClipMask, uiPillSprite, 154f);
        shimmerClipMask.color = Color.white;
        shimmerClipMask.raycastTarget = false;
        homeShimmerClipMaskImage = shimmerClipMask;
        Mask clipMask = shimmerClip.GetComponent<Mask>();
        clipMask.showMaskGraphic = false;
        RectTransform shimmerClipRect = shimmerClip.GetComponent<RectTransform>();
        shimmerClipRect.anchorMin = Vector2.zero;
        shimmerClipRect.anchorMax = Vector2.one;
        shimmerClipRect.offsetMin = new Vector2(1.5f, 1.5f);
        shimmerClipRect.offsetMax = new Vector2(-1.5f, -1.5f);

        Image shimmer = new GameObject("PlayShimmer", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        shimmer.transform.SetParent(shimmerClip.transform, false);
        shimmer.sprite = CreatePlayShimmerSprite(256, 128);
        shimmer.raycastTarget = false;
        homeShimmerRect = shimmer.rectTransform;
        homeShimmerRect.anchorMin = new Vector2(0.5f, 0.5f);
        homeShimmerRect.anchorMax = new Vector2(0.5f, 0.5f);
        homeShimmerRect.sizeDelta = new Vector2(220f, 280f);
        homeShimmerRect.localRotation = Quaternion.Euler(0f, 0f, -20f);
        homeShimmerRect.anchoredPosition = new Vector2(-640f, 0f);

        homePlayTitleText = CreateHomeText(playButton.transform, "PlayText", "PLAY", 60f, Color.white, new Vector2(0f, 20f), new Vector2(820f, 76f));
        homePlayTitleText.fontStyle = FontStyles.Bold;
        homePlayTitleText.rectTransform.SetAsLastSibling();
        homePlayLevelText = CreateHomeText(playButton.transform, "PlayLevelText", $"Level {currentLevel}", 30f, new Color(1f, 1f, 1f, 0.92f), new Vector2(0f, -40f), new Vector2(820f, 44f));
        homePlayLevelText.rectTransform.SetAsLastSibling();

        homeRestartButtonObj = new GameObject(
            "HomeRestartButton", typeof(RectTransform), typeof(Button), typeof(Image), typeof(Outline), typeof(Shadow));
        homeRestartButtonObj.transform.SetParent(homeScreenObj.transform, false);
        Image restartImg = homeRestartButtonObj.GetComponent<Image>();
        ApplyPillStyle(restartImg, uiPillSprite, 122f);
        restartImg.color = Color.white;
        Outline restartOutline = homeRestartButtonObj.GetComponent<Outline>();
        restartOutline.effectColor = new Color(0.886f, 0.910f, 0.941f, 0.75f); // #E2E8F0
        restartOutline.effectDistance = new Vector2(1.5f, -1.5f);
        Shadow restartShadow = homeRestartButtonObj.GetComponent<Shadow>();
        restartShadow.effectColor = new Color(0.06f, 0.12f, 0.25f, 0.08f);
        restartShadow.effectDistance = new Vector2(0f, -6f);
        homeRestartButtonRect = homeRestartButtonObj.GetComponent<RectTransform>();
        homeRestartButtonRect.anchorMin = new Vector2(0.5f, 0f);
        homeRestartButtonRect.anchorMax = new Vector2(0.5f, 0f);
        homeRestartButtonRect.pivot = new Vector2(0.5f, 0.5f);
        homeRestartButtonRect.anchoredPosition = new Vector2(0f, 272f);
        homeRestartButtonRect.sizeDelta = new Vector2(900f, 122f);

        TextMeshProUGUI restartBtnTxt = CreateHomeText(
            homeRestartButtonObj.transform, "RestartButtonText", "Restart Game", 34f,
            new Color(0.145f, 0.388f, 0.922f), Vector2.zero, new Vector2(820f, 64f)); // #2563EB
        restartBtnTxt.fontStyle = FontStyles.Bold;
        homeRestartButtonObj.GetComponent<Button>().onClick.AddListener(RestartCampaignFromHome);
        homeRestartButtonObj.SetActive(false);

        BuildHomeBottomNavigation(homeScreenObj.transform);

        homeScreenObj.SetActive(false);
    }

    GameObject CreateHomeFeatureCard(
        Transform parent,
        string name,
        float xPosition,
        Vector2 cardSize,
        string tag,
        string title,
        string subtitle,
        Color topColor,
        Color middleColor,
        Color bottomColor,
        Sprite iconSprite,
        bool tighterTopLeft)
    {
        GameObject cardObj = new GameObject(name, typeof(RectTransform), typeof(Button), typeof(Image), typeof(Shadow));
        cardObj.transform.SetParent(parent, false);
        Button button = cardObj.GetComponent<Button>();
        Image cardImg = cardObj.GetComponent<Image>();
        ApplyRoundedRectStyle(cardImg, CreateHomeFeatureCardSprite(256, 256, topColor, middleColor, bottomColor, tighterTopLeft), 0.72f);
        cardImg.color = Color.white;

        Shadow sh = cardObj.GetComponent<Shadow>();
        sh.effectColor = new Color(0.06f, 0.12f, 0.25f, 0.14f);
        sh.effectDistance = new Vector2(0f, -10f);

        RectTransform rt = cardObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(xPosition, -492f);
        rt.sizeDelta = cardSize;

        GameObject watermark = new GameObject("WatermarkIcon", typeof(RectTransform), typeof(Image));
        watermark.transform.SetParent(cardObj.transform, false);
        Image watermarkImage = watermark.GetComponent<Image>();
        watermarkImage.sprite = iconSprite;
        watermarkImage.color = new Color(1f, 1f, 1f, 0.10f);
        watermarkImage.preserveAspect = true;
        watermarkImage.raycastTarget = false;
        RectTransform watermarkRect = watermark.GetComponent<RectTransform>();
        watermarkRect.anchorMin = new Vector2(1f, 0f);
        watermarkRect.anchorMax = new Vector2(1f, 0f);
        watermarkRect.pivot = new Vector2(1f, 0f);
        watermarkRect.anchoredPosition = new Vector2(22f, -10f);
        watermarkRect.sizeDelta = new Vector2(196f, 196f);

        GameObject glassBadge = new GameObject("GlassIconBadge", typeof(RectTransform), typeof(Image), typeof(Shadow));
        glassBadge.transform.SetParent(cardObj.transform, false);
        Image glassImage = glassBadge.GetComponent<Image>();
        ApplyRoundedRectStyle(glassImage, challengeGlassBoxSprite, 1.45f);
        glassImage.color = Color.white;
        glassImage.raycastTarget = false;
        Shadow badgeShadow = glassBadge.GetComponent<Shadow>();
        badgeShadow.effectColor = new Color(0.05f, 0.14f, 0.35f, 0.10f);
        badgeShadow.effectDistance = new Vector2(0f, -4f);

        RectTransform glassRect = glassBadge.GetComponent<RectTransform>();
        glassRect.anchorMin = new Vector2(0f, 1f);
        glassRect.anchorMax = new Vector2(0f, 1f);
        glassRect.pivot = new Vector2(0f, 1f);
        glassRect.anchoredPosition = new Vector2(36f, -36f);
        glassRect.sizeDelta = new Vector2(108f, 108f);

        GameObject iconObject = new GameObject("CardIcon", typeof(RectTransform), typeof(Image));
        iconObject.transform.SetParent(glassBadge.transform, false);
        Image icon = iconObject.GetComponent<Image>();
        icon.sprite = iconSprite;
        icon.color = Color.white;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        RectTransform cardIconRect = iconObject.GetComponent<RectTransform>();
        cardIconRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardIconRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardIconRect.pivot = new Vector2(0.5f, 0.5f);
        cardIconRect.anchoredPosition = Vector2.zero;
        cardIconRect.sizeDelta = new Vector2(58f, 58f);

        TextMeshProUGUI cardTitleText = CreateHomeText(
            cardObj.transform, "CardTitle", title, title == "Play Friends" ? 41f : 45f,
            Color.white, new Vector2(0f, -24f), new Vector2(-48f, 58f));
        cardTitleText.fontStyle = FontStyles.Bold;
        cardTitleText.textWrappingMode = TextWrappingModes.NoWrap;
        cardTitleText.enableAutoSizing = true;
        cardTitleText.fontSizeMin = 30f;
        cardTitleText.fontSizeMax = title == "Play Friends" ? 41f : 45f;
        RectTransform cardTitleRect = cardTitleText.rectTransform;
        cardTitleRect.anchorMin = new Vector2(0f, 0.5f);
        cardTitleRect.anchorMax = new Vector2(1f, 0.5f);
        cardTitleRect.anchoredPosition = new Vector2(0f, -24f);
        cardTitleRect.sizeDelta = new Vector2(-48f, 58f);

        TextMeshProUGUI cardSubtitleText = CreateHomeText(
            cardObj.transform, "CardSubtitle", subtitle, 27f, new Color(1f, 1f, 1f, 0.88f),
            new Vector2(0f, -80f), new Vector2(-48f, 44f));
        cardSubtitleText.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform cardSubtitleRect = cardSubtitleText.rectTransform;
        cardSubtitleRect.anchorMin = new Vector2(0f, 0.5f);
        cardSubtitleRect.anchorMax = new Vector2(1f, 0.5f);
        cardSubtitleRect.anchoredPosition = new Vector2(0f, -80f);
        cardSubtitleRect.sizeDelta = new Vector2(-48f, 44f);

        button.transition = Selectable.Transition.ColorTint;

        return cardObj;
    }

    void CreateCoinWallet(
        Transform parent,
        string objectName,
        Vector2 anchor,
        Vector2 position,
        Vector2 size,
        out TextMeshProUGUI countText)
    {
        GameObject wallet = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Shadow));
        wallet.transform.SetParent(parent, false);
        Image background = wallet.GetComponent<Image>();
        ApplyPillStyle(background, uiPillSprite, size.y);
        background.color = Color.white;
        Outline outline = wallet.GetComponent<Outline>();
        outline.effectColor = new Color(0.886f, 0.910f, 0.941f, 0.75f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);
        Shadow shadow = wallet.GetComponent<Shadow>();
        shadow.effectColor = new Color(0.06f, 0.12f, 0.25f, 0.08f);
        shadow.effectDistance = new Vector2(0f, -6f);

        RectTransform walletRect = wallet.GetComponent<RectTransform>();
        walletRect.anchorMin = anchor;
        walletRect.anchorMax = anchor;
        walletRect.pivot = new Vector2(0.5f, 0.5f);
        walletRect.anchoredPosition = position;
        walletRect.sizeDelta = size;

        GameObject coinObject = new GameObject("CoinIcon", typeof(RectTransform), typeof(Image));
        coinObject.transform.SetParent(wallet.transform, false);
        Image coinImage = coinObject.GetComponent<Image>();
        coinImage.sprite = goldCoinSprite;
        coinImage.color = Color.white;
        coinImage.preserveAspect = true;
        coinImage.raycastTarget = false;
        RectTransform coinRect = coinObject.GetComponent<RectTransform>();
        coinRect.anchorMin = new Vector2(0f, 0.5f);
        coinRect.anchorMax = new Vector2(0f, 0.5f);
        coinRect.pivot = new Vector2(0.5f, 0.5f);
        coinRect.anchoredPosition = new Vector2(47f, 0f);
        coinRect.sizeDelta = new Vector2(56f, 56f);

        GameObject countObject = new GameObject("CoinCount", typeof(RectTransform));
        countObject.transform.SetParent(wallet.transform, false);
        countText = countObject.AddComponent<TextMeshProUGUI>();
        countText.text = playerCoins.ToString();
        StyleBoldTMP(countText, 38f, new Color(0.12f, 0.17f, 0.25f));
        RectTransform countRect = countObject.GetComponent<RectTransform>();
        countRect.anchorMin = new Vector2(0.5f, 0.5f);
        countRect.anchorMax = new Vector2(0.5f, 0.5f);
        countRect.anchoredPosition = new Vector2(8f, 0f);
        countRect.sizeDelta = new Vector2(150f, 68f);

        GameObject plusObject = new GameObject(
            "AddCoinsButton", typeof(RectTransform), typeof(Button), typeof(Image));
        plusObject.transform.SetParent(wallet.transform, false);
        Button plusButton = plusObject.GetComponent<Button>();
        Image plusBackground = plusObject.GetComponent<Image>();
        ApplyCircleStyle(plusBackground);
        plusBackground.color = new Color(0.06f, 0.09f, 0.15f);
        RectTransform plusRect = plusObject.GetComponent<RectTransform>();
        plusRect.anchorMin = new Vector2(1f, 0.5f);
        plusRect.anchorMax = new Vector2(1f, 0.5f);
        plusRect.pivot = new Vector2(0.5f, 0.5f);
        plusRect.anchoredPosition = new Vector2(-43f, 0f);
        plusRect.sizeDelta = new Vector2(50f, 50f);
        TextMeshProUGUI plusText = CreateHomeText(plusObject.transform, "PlusText", "+", 34f, Color.white, Vector2.zero, new Vector2(48f, 48f));
        plusText.fontStyle = FontStyles.Bold;
        plusButton.onClick.AddListener(() => ShowHomeNotice("Coins", "Coin purchases are not available yet."));
    }

    GameObject CreateIconPod(
        Transform parent,
        string objectName,
        Vector2 anchor,
        Vector2 position,
        Vector2 size,
        Sprite icon,
        Color iconColor)
    {
        GameObject pod = new GameObject(objectName, typeof(RectTransform), typeof(Button), typeof(Image), typeof(Outline), typeof(Shadow));
        pod.transform.SetParent(parent, false);
        Button button = pod.GetComponent<Button>();
        Image background = pod.GetComponent<Image>();
        ApplyCircleStyle(background);
        background.color = Color.white;
        Outline outline = pod.GetComponent<Outline>();
        outline.effectColor = new Color(0.886f, 0.910f, 0.941f, 0.75f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);
        Shadow shadow = pod.GetComponent<Shadow>();
        shadow.effectColor = new Color(0.06f, 0.12f, 0.25f, 0.08f);
        shadow.effectDistance = new Vector2(0f, -6f);
        RectTransform rect = pod.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        GameObject iconObject = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        iconObject.transform.SetParent(pod.transform, false);
        Image iconImage = iconObject.GetComponent<Image>();
        iconImage.sprite = icon;
        iconImage.color = iconColor;
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;
        iconObject.GetComponent<RectTransform>().sizeDelta = size * 0.52f;
        button.targetGraphic = background;
        return pod;
    }

    void CreateHomeFloatingBadge(
        Transform parent,
        string objectName,
        bool rightSide,
        UiIcon icon,
        string badgeText,
        string label,
        int milestone,
        System.Action onClick)
    {
        GameObject group = new GameObject(objectName, typeof(RectTransform));
        group.transform.SetParent(parent, false);
        RectTransform groupRect = group.GetComponent<RectTransform>();
        groupRect.anchorMin = new Vector2(rightSide ? 1f : 0f, 0.5f);
        groupRect.anchorMax = groupRect.anchorMin;
        groupRect.pivot = new Vector2(0.5f, 0.5f);
        groupRect.anchoredPosition = new Vector2(rightSide ? -128f : 128f, 10f);
        groupRect.sizeDelta = new Vector2(176f, 190f);

        bool isGift = icon == UiIcon.Gift;
        Color badgeColor = isGift
            ? Color.white
            : rightSide
                ? new Color(0.42f, 0.27f, 0.84f)
                : new Color(0.98f, 0.68f, 0.17f);
        GameObject actionButton = new GameObject("ActionButton", typeof(RectTransform), typeof(Button), typeof(Image));
        actionButton.transform.SetParent(group.transform, false);
        Button button = actionButton.GetComponent<Button>();
        Image background = actionButton.GetComponent<Image>();
        ApplyCircleStyle(background);
        background.color = badgeColor;
        Outline border = actionButton.AddComponent<Outline>();
        border.effectColor = Color.white;
        border.effectDistance = new Vector2(3f, -3f);
        Shadow shadow = actionButton.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.06f, 0.12f, 0.25f, 0.12f);
        shadow.effectDistance = new Vector2(0f, -6f);
        RectTransform buttonRect = actionButton.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.5f, 1f);
        buttonRect.anchorMax = new Vector2(0.5f, 1f);
        buttonRect.anchoredPosition = new Vector2(0f, -78f);
        buttonRect.sizeDelta = new Vector2(132f, 132f);

        GameObject iconObject = new GameObject("ActionIcon", typeof(RectTransform), typeof(Image));
        iconObject.transform.SetParent(actionButton.transform, false);
        Image iconImage = iconObject.GetComponent<Image>();
        iconImage.sprite = GetOrCreateUiIconSprite(icon);
        iconImage.color = Color.white;
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;
        iconObject.GetComponent<RectTransform>().sizeDelta = isGift
            ? new Vector2(120f, 120f)
            : new Vector2(60f, 60f);

        if (isGift)
        {
            GameObject notificationDot = new GameObject(
                "GiftNotificationDot", typeof(RectTransform), typeof(Image));
            notificationDot.transform.SetParent(actionButton.transform, false);
            Image dotImage = notificationDot.GetComponent<Image>();
            ApplyCircleStyle(dotImage);
            dotImage.color = new Color(0.94f, 0.20f, 0.24f);
            dotImage.raycastTarget = false;
            RectTransform dotRect = notificationDot.GetComponent<RectTransform>();
            dotRect.anchorMin = new Vector2(1f, 1f);
            dotRect.anchorMax = dotRect.anchorMin;
            dotRect.pivot = new Vector2(0.5f, 0.5f);
            dotRect.anchoredPosition = new Vector2(-4f, -4f);
            dotRect.sizeDelta = new Vector2(24f, 24f);
            freeGiftNotificationDot = notificationDot;
        }

        string dynamicBadge = rightSide ? $"LVL {milestone}" : badgeText;
        if (!isGift && !string.IsNullOrEmpty(dynamicBadge))
        {
            GameObject badgeObject = new GameObject("ActionBadge", typeof(RectTransform), typeof(Image));
            badgeObject.transform.SetParent(actionButton.transform, false);
            Image badgeBackground = badgeObject.GetComponent<Image>();
            ApplyPillStyle(badgeBackground, uiPillSprite, 34f);
            badgeBackground.color = rightSide ? new Color(1f, 0.75f, 0.18f) : new Color(0.90f, 0.12f, 0.25f);
            RectTransform badgeRect = badgeObject.GetComponent<RectTransform>();
            badgeRect.anchorMin = new Vector2(1f, 1f);
            badgeRect.anchorMax = new Vector2(1f, 1f);
            badgeRect.pivot = new Vector2(0.5f, 0.5f);
            badgeRect.anchoredPosition = new Vector2(-2f, -4f);
            badgeRect.sizeDelta = new Vector2(rightSide ? 92f : 76f, 34f);
            TextMeshProUGUI badgeLabel = CreateHomeText(
                badgeObject.transform, "BadgeText", dynamicBadge, 18f,
                rightSide ? new Color(0.13f, 0.16f, 0.22f) : Color.white, Vector2.zero,
                new Vector2(rightSide ? 88f : 72f, 32f));
            badgeLabel.fontStyle = FontStyles.Bold;
            if (rightSide)
                homeMilestoneBadgeText = badgeLabel;
        }

        GameObject labelPill = new GameObject("ActionLabelPill", typeof(RectTransform), typeof(Image));
        labelPill.transform.SetParent(group.transform, false);
        Image labelBackground = labelPill.GetComponent<Image>();
        ApplyPillStyle(labelBackground, uiPillSprite, 36f);
        labelBackground.color = rightSide ? new Color(0.42f, 0.27f, 0.84f) : new Color(0.16f, 0.39f, 0.86f);
        labelBackground.raycastTarget = false;
        RectTransform labelRect = labelPill.GetComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0.5f, 1f);
        labelRect.anchorMax = new Vector2(0.5f, 1f);
        labelRect.anchoredPosition = new Vector2(0f, -165f);
        labelRect.sizeDelta = new Vector2(154f, 36f);
        CreateHomeText(labelPill.transform, "ActionLabel", label, 21f, Color.white, Vector2.zero, new Vector2(150f, 34f));

        button.onClick.AddListener(() =>
        {
            TriggerHaptic(false);
            onClick?.Invoke();
        });
    }

    void BuildHomeBottomNavigation(Transform parent)
    {
        homeNavItemsTransform = BuildThreeTabBottomNavigation(
            parent, "HomeBottomNavigation", "HomeNavItems", "HomeTab");
    }

    RectTransform BuildThreeTabBottomNavigation(
        Transform parent,
        string rootName,
        string itemsName,
        string activeTabName)
    {
        GameObject navigation = new GameObject(
            rootName, typeof(RectTransform), typeof(Image));
        navigation.transform.SetParent(parent, false);
        Image background = navigation.GetComponent<Image>();
        background.color = Color.white;
        Shadow shadow = navigation.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.12f, 0.18f, 0.28f, 0.05f);
        shadow.effectDistance = new Vector2(0f, 3f);
        RectTransform rect = navigation.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.sizeDelta = new Vector2(0f, 160f);

        GameObject divider = new GameObject(
            "TopDivider", typeof(RectTransform), typeof(Image));
        divider.transform.SetParent(navigation.transform, false);
        Image dividerImage = divider.GetComponent<Image>();
        dividerImage.color = new Color(0.90f, 0.92f, 0.95f, 1f);
        dividerImage.raycastTarget = false;
        RectTransform dividerRect = divider.GetComponent<RectTransform>();
        dividerRect.anchorMin = new Vector2(0f, 1f);
        dividerRect.anchorMax = new Vector2(1f, 1f);
        dividerRect.pivot = new Vector2(0.5f, 1f);
        dividerRect.sizeDelta = new Vector2(0f, 2f);

        GameObject navItems = new GameObject(itemsName, typeof(RectTransform));
        navItems.transform.SetParent(navigation.transform, false);
        RectTransform navItemsRect = navItems.GetComponent<RectTransform>();
        navItemsRect.anchorMin = Vector2.zero;
        navItemsRect.anchorMax = Vector2.one;
        navItemsRect.offsetMin = Vector2.zero;
        navItemsRect.offsetMax = Vector2.zero;
        HorizontalLayoutGroup navLayout = navItems.AddComponent<HorizontalLayoutGroup>();
        navLayout.padding = new RectOffset(18, 18, 12, 12);
        navLayout.spacing = 16f;
        navLayout.childControlWidth = true;
        navLayout.childControlHeight = true;
        navLayout.childForceExpandWidth = true;
        navLayout.childForceExpandHeight = true;
        navLayout.childAlignment = TextAnchor.MiddleCenter;

        bool homeActive = activeTabName == "HomeTab";
        bool dailyActive = activeTabName == "DailyTab";
        bool profileActive = activeTabName == "ProfileTab";
        Color activeColor = new Color(0.145f, 0.388f, 0.922f); // #2563EB
        Color inactiveColor = new Color(0.392f, 0.455f, 0.545f); // #64748B

        CreateHomeNavTab(navItems.transform, "HomeTab", 0.15f, UiIcon.Home, "Home",
            homeActive ? activeColor : inactiveColor, false,
            () => { if (!homeActive) OpenHomeScreen(); }, false, homeActive);
        CreateHomeNavTab(navItems.transform, "DailyTab", 0.50f, UiIcon.Daily, "Daily",
            dailyActive ? activeColor : inactiveColor, false,
            () => { if (!dailyActive) OpenDailyRewardsScreen(); }, false, dailyActive);
        CreateHomeNavTab(navItems.transform, "ProfileTab", 0.85f, UiIcon.User, "Profile",
            profileActive ? activeColor : inactiveColor, false,
            () => { if (!profileActive) OpenProfileScreen(); }, false, profileActive);

        return navItemsRect;
    }

    void CreateHomeNavTab(
        Transform parent,
        string name,
        float anchorX,
        UiIcon icon,
        string label,
        Color color,
        bool useDisc,
        System.Action onClick,
        bool showNotification = false,
        bool isActive = false)
    {
        GameObject tab = new GameObject(name, typeof(RectTransform), typeof(Button), typeof(Image));
        tab.transform.SetParent(parent, false);
        Button button = tab.GetComponent<Button>();
        Image hitArea = tab.GetComponent<Image>();
        hitArea.color = new Color(1f, 1f, 1f, 0f);
        RectTransform tabRect = tab.GetComponent<RectTransform>();
        bool isHomeNavigation = parent.name == "HomeNavItems"
            || parent.name == "DailyNavItems"
            || parent.name == "ProfileNavItems";
        if (isHomeNavigation)
        {
            tabRect.anchorMin = new Vector2(0.5f, 0.5f);
            tabRect.anchorMax = tabRect.anchorMin;
            tabRect.anchoredPosition = Vector2.zero;
            tabRect.sizeDelta = Vector2.zero;
        }
        else
        {
            tabRect.anchorMin = new Vector2(anchorX, 0.5f);
            tabRect.anchorMax = tabRect.anchorMin;
            tabRect.anchoredPosition = Vector2.zero;
            tabRect.sizeDelta = new Vector2(140f, 138f);
        }

        Transform iconParent = tab.transform;
        Transform staleHighlight = tab.transform.Find("ActiveTabHighlight");
        if (staleHighlight != null)
            Destroy(staleHighlight.gameObject);

        if (useDisc)
        {
            GameObject disc = new GameObject("IconDisc", typeof(RectTransform), typeof(Image));
            disc.transform.SetParent(tab.transform, false);
            Image discImage = disc.GetComponent<Image>();
            ApplyCircleStyle(discImage);
            discImage.color = icon == UiIcon.Clock
                ? new Color(1f, 0.96f, 0.86f)
                : icon == UiIcon.Lock
                    ? new Color(0.96f, 0.93f, 1f)
                    : new Color(0.91f, 0.95f, 1f);
            RectTransform discRect = disc.GetComponent<RectTransform>();
            discRect.anchorMin = new Vector2(0.5f, 1f);
            discRect.anchorMax = new Vector2(0.5f, 1f);
            discRect.anchoredPosition = new Vector2(0f, -34f);
            discRect.sizeDelta = new Vector2(58f, 58f);
            iconParent = disc.transform;
        }

        GameObject iconObject = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        iconObject.transform.SetParent(iconParent, false);
        Image iconImage = iconObject.GetComponent<Image>();
        iconImage.sprite = icon == UiIcon.Clock ? goldCoinSprite : GetOrCreateUiIconSprite(icon);
        bool hasColoredAsset = (icon == UiIcon.Home && homeIconSprite != null)
            || (icon == UiIcon.User && userIconSprite != null)
            || (icon == UiIcon.Daily && dailyIconSprite != null);
        iconImage.color = isHomeNavigation || icon == UiIcon.Clock || hasColoredAsset
            ? Color.white
            : color;
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, isHomeNavigation ? 0.5f : 1f);
        iconRect.anchorMax = iconRect.anchorMin;
        iconRect.anchoredPosition = isHomeNavigation
            ? new Vector2(0f, 25f)
            : new Vector2(0f, useDisc ? -34f : -34f);
        float iconSize = isHomeNavigation ? 66f : useDisc ? 34f : 50f;
        iconRect.sizeDelta = new Vector2(iconSize, iconSize);

        if (showNotification)
        {
            GameObject notification = new GameObject("NotificationDot", typeof(RectTransform), typeof(Image));
            notification.transform.SetParent(iconParent, false);
            Image dot = notification.GetComponent<Image>();
            ApplyCircleStyle(dot);
            dot.color = new Color(0.93f, 0.19f, 0.27f);
            RectTransform dotRect = notification.GetComponent<RectTransform>();
            dotRect.anchorMin = new Vector2(1f, 1f);
            dotRect.anchorMax = new Vector2(1f, 1f);
            dotRect.anchoredPosition = new Vector2(-5f, -4f);
            dotRect.sizeDelta = new Vector2(16f, 16f);
        }

        Color labelColor = isHomeNavigation
            ? (isActive ? new Color(0.145f, 0.388f, 0.922f) : new Color(0.392f, 0.455f, 0.545f))
            : color;
        TextMeshProUGUI labelText = CreateHomeText(
            tab.transform, "Label", label, isHomeNavigation ? 24f : 22f, labelColor,
            new Vector2(0f, isHomeNavigation ? -32f : -95f),
            new Vector2(isHomeNavigation ? 150f : 140f, 34f));
        if (isHomeNavigation)
            labelText.fontStyle = isActive ? FontStyles.Bold : FontStyles.Normal;
        if (name == "LevelTab")
            homeLevelNavText = labelText;
        button.onClick.AddListener(() =>
        {
            TriggerHaptic(false);
            if (isHomeNavigation)
                SetHomeNavigationActive(parent, name);
            onClick?.Invoke();
        });
    }

    void SetHomeNavigationActive(Transform navItems, string activeTabName)
    {
        if (navItems == null) return;
        foreach (Transform tab in navItems)
        {
            Transform highlight = tab.Find("ActiveTabHighlight");
            if (highlight != null)
                highlight.gameObject.SetActive(false);

            bool isSelected = tab.name == activeTabName;
            TextMeshProUGUI label = tab.Find("Label")?.GetComponent<TextMeshProUGUI>();
            if (label != null)
            {
                label.color = isSelected
                    ? new Color(0.145f, 0.388f, 0.922f)
                    : new Color(0.392f, 0.455f, 0.545f);
                label.fontStyle = isSelected ? FontStyles.Bold : FontStyles.Normal;
            }
        }
    }

    TextMeshProUGUI CreateHomeText(
        Transform parent,
        string objectName,
        string text,
        float fontSize,
        Color color,
        Vector2 position,
        Vector2 size)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform));
        textObject.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = textObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        StyleBoldTMP(tmp, fontSize, color);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return tmp;
    }

    void CreateBoosterLabel(Transform parent, string name, string label, float width)
    {
        TextMeshProUGUI text = CreateHomeText(
            parent, name, label, 22f, new Color(0.392f, 0.455f, 0.545f),
            new Vector2(0f, -95f), new Vector2(width + 48f, 30f));
        text.fontStyle = FontStyles.Bold;
    }

    void CreateSimpleBoosterButton(
        Transform parent,
        string name,
        string label,
        UiIcon icon,
        Vector2 position,
        System.Action onClick,
        string badge = "+")
    {
        GameObject booster = new GameObject(name, typeof(RectTransform), typeof(Button), typeof(Image), typeof(Shadow));
        booster.transform.SetParent(parent, false);
        Button button = booster.GetComponent<Button>();
        Image background = booster.GetComponent<Image>();
        ApplyCircleStyle(background);
        background.color = Color.white;
        Shadow shadow = booster.GetComponent<Shadow>();
        shadow.effectColor = new Color(0.06f, 0.12f, 0.25f, 0.08f);
        shadow.effectDistance = new Vector2(0f, -6f);
        RectTransform rect = booster.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(116f, 116f);

        GameObject iconObject = new GameObject("BoosterIcon", typeof(RectTransform), typeof(Image));
        iconObject.transform.SetParent(booster.transform, false);
        Image iconImage = iconObject.GetComponent<Image>();
        iconImage.sprite = GetOrCreateUiIconSprite(icon);
        iconImage.color = new Color(0.18f, 0.42f, 0.86f);
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;
        iconObject.GetComponent<RectTransform>().sizeDelta = new Vector2(64f, 64f);

        TextMeshProUGUI badgeText = CreateHudCountBadge(booster.transform, "BoosterBadge", new Vector2(116f, 116f));
        badgeText.text = badge;
        CreateBoosterLabel(booster.transform, name + "Label", label, 116f);
        button.onClick.AddListener(() =>
        {
            TriggerHaptic(false);
            onClick?.Invoke();
        });
    }

    Sprite CreateHomeFeatureCardSprite(int size, int height, Color topColor, Color middleColor, Color bottomColor, bool tighterTopLeft)
    {
        const int s = 512;
        const float bigRadius = 128f;
        const float tightRadius = 68f;
        Texture2D texture = new Texture2D(s, s, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(texture);
        Color[] pixels = new Color[s * s];

        float half = (s - 1) * 0.5f;
        float edgeLimit = half - 2f;
        for (int y = 0; y < s; y++)
        {
            float vertical = 1f - y / (float)(s - 1);
            Color gradient = vertical < 0.5f
                ? Color.Lerp(bottomColor, middleColor, vertical * 2f)
                : Color.Lerp(middleColor, topColor, (vertical - 0.5f) * 2f);
            bool isTopHalf = y >= half;
            int rowOffset = y * s;
            for (int x = 0; x < s; x++)
            {
                bool isLeftHalf = x < half;
                bool useTightCorner = isTopHalf && (tighterTopLeft ? isLeftHalf : !isLeftHalf);
                float cornerRadius = useTightCorner ? tightRadius : bigRadius;
                float boxHalf = Mathf.Max(1f, edgeLimit - cornerRadius);

                float px = Mathf.Abs(x - half) - boxHalf;
                float py = Mathf.Abs(y - half) - boxHalf;
                float outDist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
                float inDist = Mathf.Min(Mathf.Max(px, py), 0f);
                float alpha = Mathf.Clamp01(0.5f - (outDist + inDist - cornerRadius));
                gradient.a = alpha;
                pixels[rowOffset + x] = gradient;
            }
        }
        texture.SetPixels(pixels);
        texture.Apply(false);
        Vector4 border = new Vector4(136f, 136f, 136f, 136f);
        return Sprite.Create(texture, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 200f, 0, SpriteMeshType.FullRect, border);
    }

    Sprite CreateHomePlayButtonSprite(int width, int height)
    {
        return CreateSdfGradientPillSprite(
            new Color(0.231f, 0.510f, 0.965f), // #3B82F6
            new Color(0.114f, 0.306f, 0.847f), // #1D4ED8
            Color.clear, 0f, false);
    }

    Sprite CreatePlayShimmerSprite(int width, int height)
    {
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(texture);
        Color[] pixels = new Color[width * height];
        for (int x = 0; x < width; x++)
        {
            float t = x / (float)(width - 1);
            float wave = Mathf.Clamp01(Mathf.Sin(t * Mathf.PI));
            float alpha = (x == 0 || x == width - 1) ? 0f : Mathf.Pow(wave, 2.4f) * 0.30f;
            Color col = alpha > 0f ? new Color(1f, 1f, 1f, alpha) : Color.clear;
            for (int y = 0; y < height; y++)
                pixels[y * width + x] = col;
        }
        texture.SetPixels(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
    }

    Sprite GetOrCreateUiIconSprite(UiIcon icon, bool allowColoredAsset = true)
    {
        if (allowColoredAsset)
        {
            if (icon == UiIcon.Home && homeIconSprite != null) return homeIconSprite;
            if (icon == UiIcon.User && userIconSprite != null) return userIconSprite;
            if (icon == UiIcon.Daily && dailyIconSprite != null) return dailyIconSprite;
            if (icon == UiIcon.Gift && giftIconSprite != null) return giftIconSprite;
        }

        if (uiIconSprites.TryGetValue(icon, out Sprite sprite) && sprite != null)
            return sprite;

        const int size = 128;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(texture);
        Color clear = new Color(1f, 1f, 1f, 0f);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                texture.SetPixel(x, y, clear);

        float stroke = size * 0.055f;
        switch (icon)
        {
            case UiIcon.Home:
                DrawUiPolyline(texture, new[] { new Vector2(0.16f, 0.49f), new Vector2(0.5f, 0.80f), new Vector2(0.84f, 0.49f) }, stroke, true);
                DrawUiPolyline(texture, new[] { new Vector2(0.27f, 0.54f), new Vector2(0.27f, 0.21f), new Vector2(0.73f, 0.21f), new Vector2(0.73f, 0.54f) }, stroke, false);
                DrawUiPolyline(texture, new[] { new Vector2(0.44f, 0.21f), new Vector2(0.44f, 0.42f), new Vector2(0.56f, 0.42f), new Vector2(0.56f, 0.21f) }, stroke, false);
                break;
            case UiIcon.Users:
                // Bold 3-person group silhouette (tall center person + two side figures)
                texture.Apply();
                sprite = CreateGroupUsersIconSprite(256);
                uiIconSprites[icon] = sprite;
                return sprite;
            case UiIcon.Gift:
                DrawUiPolyline(texture, new[] { new Vector2(0.22f, 0.55f), new Vector2(0.78f, 0.55f), new Vector2(0.74f, 0.24f), new Vector2(0.26f, 0.24f), new Vector2(0.22f, 0.55f) }, stroke, false);
                DrawUiPolyline(texture, new[] { new Vector2(0.18f, 0.57f), new Vector2(0.82f, 0.57f), new Vector2(0.82f, 0.68f), new Vector2(0.18f, 0.68f), new Vector2(0.18f, 0.57f) }, stroke, false);
                DrawUiLine(texture, new Vector2(0.50f, 0.24f), new Vector2(0.50f, 0.68f), stroke, Color.white);
                DrawUiPolyline(texture, new[] { new Vector2(0.50f, 0.68f), new Vector2(0.34f, 0.74f), new Vector2(0.26f, 0.68f), new Vector2(0.31f, 0.62f), new Vector2(0.50f, 0.68f) }, stroke, false);
                DrawUiPolyline(texture, new[] { new Vector2(0.50f, 0.68f), new Vector2(0.66f, 0.74f), new Vector2(0.74f, 0.68f), new Vector2(0.69f, 0.62f), new Vector2(0.50f, 0.68f) }, stroke, false);
                break;
            case UiIcon.Lock:
                DrawUiPolyline(texture, new[] { new Vector2(0.24f, 0.56f), new Vector2(0.76f, 0.56f), new Vector2(0.76f, 0.20f), new Vector2(0.24f, 0.20f), new Vector2(0.24f, 0.56f) }, stroke, false);
                DrawUiPolyline(texture, new[] { new Vector2(0.34f, 0.56f), new Vector2(0.34f, 0.68f), new Vector2(0.40f, 0.78f), new Vector2(0.50f, 0.81f), new Vector2(0.60f, 0.78f), new Vector2(0.66f, 0.68f), new Vector2(0.66f, 0.56f) }, stroke, false);
                DrawUiCircle(texture, new Vector2(0.50f, 0.42f), 0.045f, stroke, true);
                DrawUiLine(texture, new Vector2(0.50f, 0.39f), new Vector2(0.50f, 0.30f), stroke, Color.white);
                break;
            case UiIcon.User:
                DrawUiCircle(texture, new Vector2(0.50f, 0.67f), 0.15f, 0f, true);
                DrawUiPolyline(texture, new[] { new Vector2(0.20f, 0.22f), new Vector2(0.22f, 0.34f), new Vector2(0.31f, 0.43f), new Vector2(0.50f, 0.48f), new Vector2(0.69f, 0.43f), new Vector2(0.78f, 0.34f), new Vector2(0.80f, 0.22f) }, stroke, false);
                break;
            case UiIcon.Clock:
                DrawUiCircle(texture, new Vector2(0.50f, 0.50f), 0.34f, stroke, false);
                DrawUiLine(texture, new Vector2(0.50f, 0.50f), new Vector2(0.50f, 0.70f), stroke, Color.white);
                DrawUiLine(texture, new Vector2(0.50f, 0.50f), new Vector2(0.66f, 0.42f), stroke, Color.white);
                break;
            case UiIcon.Daily:
                DrawUiPolyline(texture, new[] { new Vector2(0.24f, 0.72f), new Vector2(0.76f, 0.72f), new Vector2(0.76f, 0.22f), new Vector2(0.24f, 0.22f), new Vector2(0.24f, 0.72f) }, stroke, false);
                DrawUiLine(texture, new Vector2(0.36f, 0.82f), new Vector2(0.36f, 0.65f), stroke, Color.white);
                DrawUiLine(texture, new Vector2(0.64f, 0.82f), new Vector2(0.64f, 0.65f), stroke, Color.white);
                DrawUiLine(texture, new Vector2(0.30f, 0.54f), new Vector2(0.70f, 0.54f), stroke, Color.white);
                break;
            case UiIcon.Undo:
                DrawUiPolyline(texture, new[] { new Vector2(0.28f, 0.68f), new Vector2(0.17f, 0.68f), new Vector2(0.17f, 0.57f) }, stroke, false);
                DrawUiPolyline(texture, new[] { new Vector2(0.18f, 0.64f), new Vector2(0.34f, 0.77f), new Vector2(0.56f, 0.77f), new Vector2(0.74f, 0.65f), new Vector2(0.78f, 0.48f), new Vector2(0.70f, 0.32f), new Vector2(0.52f, 0.25f), new Vector2(0.34f, 0.28f) }, stroke, false);
                break;
            case UiIcon.Reset:
                DrawUiPolyline(texture, new[] { new Vector2(0.74f, 0.64f), new Vector2(0.69f, 0.79f), new Vector2(0.55f, 0.85f), new Vector2(0.38f, 0.82f), new Vector2(0.25f, 0.70f), new Vector2(0.20f, 0.52f), new Vector2(0.26f, 0.35f), new Vector2(0.40f, 0.24f), new Vector2(0.58f, 0.23f), new Vector2(0.73f, 0.32f) }, stroke, false);
                DrawUiPolyline(texture, new[] { new Vector2(0.74f, 0.64f), new Vector2(0.74f, 0.45f), new Vector2(0.56f, 0.49f) }, stroke, false);
                break;
            case UiIcon.Shield:
                DrawUiPolyline(texture, new[] { new Vector2(0.50f, 0.82f), new Vector2(0.78f, 0.70f), new Vector2(0.75f, 0.46f), new Vector2(0.64f, 0.29f), new Vector2(0.50f, 0.18f), new Vector2(0.36f, 0.29f), new Vector2(0.25f, 0.46f), new Vector2(0.22f, 0.70f), new Vector2(0.50f, 0.82f) }, stroke, false);
                break;
            case UiIcon.Heart:
                DrawUiPolyline(texture, new[] { new Vector2(0.50f, 0.24f), new Vector2(0.20f, 0.52f), new Vector2(0.20f, 0.66f), new Vector2(0.30f, 0.77f), new Vector2(0.42f, 0.78f), new Vector2(0.50f, 0.68f), new Vector2(0.58f, 0.78f), new Vector2(0.70f, 0.77f), new Vector2(0.80f, 0.66f), new Vector2(0.80f, 0.52f), new Vector2(0.50f, 0.24f) }, stroke, false);
                break;
            case UiIcon.Bolt:
                DrawUiPolyline(texture, new[] { new Vector2(0.57f, 0.84f), new Vector2(0.29f, 0.49f), new Vector2(0.48f, 0.49f), new Vector2(0.40f, 0.17f), new Vector2(0.72f, 0.55f), new Vector2(0.53f, 0.55f), new Vector2(0.57f, 0.84f) }, stroke, false);
                break;
            case UiIcon.Navigation:
                DrawUiPolyline(texture, new[] { new Vector2(0.22f, 0.50f), new Vector2(0.78f, 0.50f), new Vector2(0.55f, 0.74f) }, stroke, false);
                DrawUiLine(texture, new Vector2(0.78f, 0.50f), new Vector2(0.55f, 0.26f), stroke, Color.white);
                break;
        }

        texture.Apply();
        sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        uiIconSprites[icon] = sprite;
        return sprite;
    }

    static void DrawUiPolyline(Texture2D texture, Vector2[] points, float thickness, bool close)
    {
        for (int i = 0; i < points.Length - 1; i++)
            DrawUiLine(texture, points[i], points[i + 1], thickness, Color.white);
        if (close && points.Length > 2)
            DrawUiLine(texture, points[points.Length - 1], points[0], thickness, Color.white);
    }

    static void DrawUiLine(Texture2D texture, Vector2 start, Vector2 end, float thickness, Color color)
    {
        Vector2 a = Vector2.Scale(start, new Vector2(texture.width - 1, texture.height - 1));
        Vector2 b = Vector2.Scale(end, new Vector2(texture.width - 1, texture.height - 1));
        float radius = Mathf.Max(0.5f, thickness * 0.5f);
        int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x) - radius - 1f));
        int maxX = Mathf.Min(texture.width - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x) + radius + 1f));
        int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y) - radius - 1f));
        int maxY = Mathf.Min(texture.height - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y) + radius + 1f));
        Vector2 delta = b - a;
        float lengthSquared = delta.sqrMagnitude;
        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                Vector2 point = new Vector2(x, y);
                float t = lengthSquared > 0f ? Mathf.Clamp01(Vector2.Dot(point - a, delta) / lengthSquared) : 0f;
                float distance = Vector2.Distance(point, a + delta * t);
                float coverage = Mathf.Clamp01(radius + 0.75f - distance);
                if (coverage > 0f)
                    BlendUiPixel(texture, x, y, color, coverage);
            }
        }
    }

    static void DrawUiCircle(Texture2D texture, Vector2 center, float radius, float thickness, bool filled)
    {
        Vector2 pixelCenter = Vector2.Scale(center, new Vector2(texture.width - 1, texture.height - 1));
        float pixelRadius = radius * texture.width;
        float pixelThickness = Mathf.Max(1f, thickness);
        int minX = Mathf.Max(0, Mathf.FloorToInt(pixelCenter.x - pixelRadius - 1f));
        int maxX = Mathf.Min(texture.width - 1, Mathf.CeilToInt(pixelCenter.x + pixelRadius + 1f));
        int minY = Mathf.Max(0, Mathf.FloorToInt(pixelCenter.y - pixelRadius - 1f));
        int maxY = Mathf.Min(texture.height - 1, Mathf.CeilToInt(pixelCenter.y + pixelRadius + 1f));
        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), pixelCenter);
                float coverage = filled
                    ? Mathf.Clamp01(pixelRadius + 0.5f - distance)
                    : Mathf.Clamp01(pixelThickness * 0.5f + 0.75f - Mathf.Abs(distance - pixelRadius));
                if (coverage > 0f)
                    BlendUiPixel(texture, x, y, Color.white, coverage);
            }
        }
    }

    static void BlendUiPixel(Texture2D texture, int x, int y, Color color, float coverage)
    {
        Color source = color;
        source.a *= coverage;
        Color destination = texture.GetPixel(x, y);
        float alpha = source.a + destination.a * (1f - source.a);
        if (alpha <= 0f)
        {
            texture.SetPixel(x, y, Color.clear);
            return;
        }
        Color result = (source * source.a + destination * destination.a * (1f - source.a)) / alpha;
        result.a = alpha;
        texture.SetPixel(x, y, result);
    }

    void UpdateHomeAnimations()
    {
        if (homeScreenObj == null || !homeScreenObj.activeInHierarchy)
            return;

        homeAnimationTime += Time.unscaledDeltaTime;
        if (homePlayButtonRect != null)
            homePlayButtonRect.localScale = Vector3.one * (1f + Mathf.Sin(homeAnimationTime * 2.1f) * 0.008f);

        if (homeShimmerRect != null)
        {
            const float cycleDuration = 3.6f;
            const float sweepDuration = 1.45f;
            float cycleTime = homeAnimationTime % cycleDuration;
            if (cycleTime <= sweepDuration)
            {
                float u = Mathf.Clamp01(cycleTime / sweepDuration);
                float eased = u * u * (3f - 2f * u);
                homeShimmerRect.anchoredPosition = new Vector2(Mathf.Lerp(-640f, 640f, eased), 0f);
            }
            else
            {
                homeShimmerRect.anchoredPosition = new Vector2(640f, 0f);
            }
        }
    }

    int GetNextMilestoneLevel()
    {
        return ((Mathf.Max(1, currentLevel) - 1) / 25 + 1) * 25;
    }

    void SetHomeElementRectLayout(RectTransform target, Vector2 pos, Vector2 size)
    {
        if (target == null) return;
        target.anchoredPosition = pos;
        target.sizeDelta = size;
        for (int i = 0; i < safeAreaAnchors.Count; i++)
        {
            if (safeAreaAnchors[i].rectTransform == target)
            {
                safeAreaAnchors[i].basePosition = pos;
                safeAreaAnchors[i].baseSizeDelta = size;
            }
        }
    }

    void RefreshHomeDashboard()
    {
        if (homeCoinText != null)
            homeCoinText.text = playerCoins.ToString();
        if (challengeCoinText != null)
            challengeCoinText.text = playerCoins.ToString();
        if (profileCoinText != null)
            profileCoinText.text = playerCoins.ToString();

        bool hasUnfinished = HasResumableCampaignLevel();
        if (homePlayButtonGradientSprite == null)
            homePlayButtonGradientSprite = CreateHomePlayButtonSprite(256, 256);

        if (hasUnfinished)
        {
            SetHomeElementRectLayout(homeTitleRect, new Vector2(0f, -110f), new Vector2(920f, 125f));
            SetHomeElementRectLayout(homePlayShadowRect, new Vector2(0f, 431f), new Vector2(900f, 148f));
            if (homePlayDropShadowRect != null)
            {
                homePlayDropShadowRect.anchoredPosition = new Vector2(0f, -10f);
                homePlayDropShadowRect.sizeDelta = new Vector2(896f, 148f);
                homePlayDropShadowRect.SetAsFirstSibling();
            }
            ApplyPillStyle(homePlayDropShadowImage, uiPillSprite, 148f);
            if (homePlayButtonRect != null)
            {
                homePlayButtonRect.anchoredPosition = Vector2.zero;
                homePlayButtonRect.sizeDelta = new Vector2(900f, 148f);
                homePlayButtonRect.SetAsLastSibling();
            }
            if (homePlayButtonImage != null)
            {
                homePlayButtonImage.enabled = true;
                homePlayButtonImage.color = Color.white;
                ApplyPillStyle(homePlayButtonImage, homePlayButtonGradientSprite, 148f);
            }
            if (homeShimmerClipMaskImage != null)
                ApplyPillStyle(homeShimmerClipMaskImage, uiPillSprite, 148f);
            if (homePlayTitleText != null)
            {
                homePlayTitleText.gameObject.SetActive(true);
                homePlayTitleText.enabled = true;
                homePlayTitleText.text = "Continue Game";
                homePlayTitleText.fontSize = 40f;
                homePlayTitleText.color = Color.white;
                homePlayTitleText.rectTransform.anchoredPosition = new Vector2(0f, 18f);
                homePlayTitleText.rectTransform.SetAsLastSibling();
            }
            if (homePlayLevelText != null)
            {
                homePlayLevelText.gameObject.SetActive(true);
                homePlayLevelText.enabled = true;
                homePlayLevelText.text = $"Level {currentLevel}";
                homePlayLevelText.fontSize = 24f;
                homePlayLevelText.color = new Color(1f, 1f, 1f, 0.92f);
                homePlayLevelText.rectTransform.anchoredPosition = new Vector2(0f, -26f);
                homePlayLevelText.rectTransform.SetAsLastSibling();
            }
            if (homeRestartButtonObj != null)
                homeRestartButtonObj.SetActive(true);
        }
        else
        {
            SetHomeElementRectLayout(homeTitleRect, new Vector2(0f, -160f), new Vector2(920f, 125f));
            SetHomeElementRectLayout(homePlayShadowRect, new Vector2(0f, 330f), new Vector2(900f, 154f));
            if (homePlayDropShadowRect != null)
            {
                homePlayDropShadowRect.anchoredPosition = new Vector2(0f, -10f);
                homePlayDropShadowRect.sizeDelta = new Vector2(896f, 154f);
                homePlayDropShadowRect.SetAsFirstSibling();
            }
            ApplyPillStyle(homePlayDropShadowImage, uiPillSprite, 154f);
            if (homePlayButtonRect != null)
            {
                homePlayButtonRect.anchoredPosition = Vector2.zero;
                homePlayButtonRect.sizeDelta = new Vector2(900f, 154f);
                homePlayButtonRect.SetAsLastSibling();
            }
            if (homePlayButtonImage != null)
            {
                homePlayButtonImage.enabled = true;
                homePlayButtonImage.color = Color.white;
                ApplyPillStyle(homePlayButtonImage, homePlayButtonGradientSprite, 154f);
            }
            if (homeShimmerClipMaskImage != null)
                ApplyPillStyle(homeShimmerClipMaskImage, uiPillSprite, 154f);
            if (homePlayTitleText != null)
            {
                homePlayTitleText.gameObject.SetActive(true);
                homePlayTitleText.enabled = true;
                homePlayTitleText.text = "PLAY";
                homePlayTitleText.fontSize = 60f;
                homePlayTitleText.color = Color.white;
                homePlayTitleText.rectTransform.anchoredPosition = new Vector2(0f, 20f);
                homePlayTitleText.rectTransform.SetAsLastSibling();
            }
            if (homePlayLevelText != null)
            {
                homePlayLevelText.gameObject.SetActive(true);
                homePlayLevelText.enabled = true;
                homePlayLevelText.text = $"Level {currentLevel}";
                homePlayLevelText.fontSize = 30f;
                homePlayLevelText.color = new Color(1f, 1f, 1f, 0.92f);
                homePlayLevelText.rectTransform.anchoredPosition = new Vector2(0f, -40f);
                homePlayLevelText.rectTransform.SetAsLastSibling();
            }
            if (homeRestartButtonObj != null)
                homeRestartButtonObj.SetActive(false);
        }

        lastLayoutScreenWidth = -1;
        UpdateResponsiveCanvasLayout();

        int milestone = GetNextMilestoneLevel();
        if (homeMilestoneBadgeText != null)
            homeMilestoneBadgeText.text = $"LVL {milestone}";
        if (homeLevelNavText != null)
            homeLevelNavText.text = $"Level {milestone}";
    }

    void HideAllHomeAndMenuScreens()
    {
        if (homeScreenObj != null) homeScreenObj.SetActive(false);
        if (challengesScreenObj != null) challengesScreenObj.SetActive(false);
        if (dailyRewardsScreenObj != null) dailyRewardsScreenObj.SetActive(false);
        if (profileScreenObj != null) profileScreenObj.SetActive(false);
        if (dailySaturdayModalObj != null) dailySaturdayModalObj.SetActive(false);
        if (dailyRewardRevealedModalObj != null) dailyRewardRevealedModalObj.SetActive(false);
        if (freeGiftPanelObj != null) freeGiftPanelObj.SetActive(false);
        if (getFreeCoinsModalObj != null) getFreeCoinsModalObj.SetActive(false);
        RefreshGameplayBannerVisibility();
    }

    void CloseChallengeTransitionOverlays()
    {
        HideAllHomeAndMenuScreens();
        if (eraserModalObj != null) eraserModalObj.SetActive(false);
        if (hintAdModalObj != null) hintAdModalObj.SetActive(false);
        if (gridGuideAdModalObj != null) gridGuideAdModalObj.SetActive(false);
        if (halfTimeAdModalObj != null) halfTimeAdModalObj.SetActive(false);
        if (pauseModalObj != null) pauseModalObj.SetActive(false);
        if (settingsModalObj != null) settingsModalObj.SetActive(false);
        if (winModalObj != null) winModalObj.SetActive(false);
        if (gameOverModalObj != null) gameOverModalObj.SetActive(false);
        if (praiseFloatingObj != null) praiseFloatingObj.SetActive(false);
        if (challengeEntryModalObj != null) challengeEntryModalObj.SetActive(false);
        if (multiplayerModalObj != null) multiplayerModalObj.SetActive(false);
        if (homeNoticeModalObj != null) homeNoticeModalObj.SetActive(false);
        if (helpAboutModalController != null && helpAboutModalController.IsOpen)
            helpAboutModalController.CloseModal(false);
        RefreshGameplayBannerVisibility();
    }

    void StartCampaignFromHome()
    {
        TriggerHaptic(false);
        SaveUnfinishedChallengeSnapshot();
        HideAllHomeAndMenuScreens();
        isChallengeMode = false;
        isChallengeRunTerminated = false;
        activeChallengeMode = ChallengeMode.Daily;
        hasStartedCurrentCampaignSession = true;
        isPaused = false;

        if (HasResumableCampaignLevel() && ResumeSavedCampaignOrInMemory())
            return;

        ClearUnfinishedCampaignSnapshot();
        LoadLevel(currentLevel);
    }

    void RestartCampaignFromHome()
    {
        TriggerHaptic(false);
        SaveUnfinishedChallengeSnapshot();
        HideAllHomeAndMenuScreens();
        ClearUnfinishedCampaignSnapshot();
        isChallengeMode = false;
        isChallengeRunTerminated = false;
        activeChallengeMode = ChallengeMode.Daily;
        hasStartedCurrentCampaignSession = true;
        isPaused = false;
        LoadLevel(currentLevel);
    }

    void MarkCampaignMovePerformed()
    {
        if (!isChallengeMode && hasStartedCurrentCampaignSession)
            hasMadeCampaignMove = true;
    }

    bool HasCurrentInMemoryCampaignProgress()
    {
        return hasInMemoryCampaignSession
            && hasStartedCurrentCampaignSession
            && !isChallengeMode
            && !isWinCelebrationActive
            && loadedCampaignLevel == currentLevel
            && activeSnakes.Count > 0
            && lives > 0
            && (!isTimerActive || timeRemaining > 0.25f)
            && (hasMadeCampaignMove || activeSnakes.Count < initialSnakeCountInLevel || lives < 3 || levelElapsedTime >= 0.4f);
    }

    bool HasResumableCampaignLevel()
    {
        return HasCurrentInMemoryCampaignProgress() || TryGetSavedCampaignSnapshot(out _);
    }

    bool TryGetSavedCampaignSnapshot(out CampaignLevelSnapshot snapshot)
    {
        snapshot = null;
        string json = PlayerPrefs.GetString(PrefCampaignSnapshotKey, string.Empty);
        if (string.IsNullOrEmpty(json))
            return false;

        snapshot = JsonUtility.FromJson<CampaignLevelSnapshot>(json);
        if (snapshot == null
            || snapshot.levelNumber != currentLevel
            || snapshot.cols <= 0
            || snapshot.rows <= 0
            || snapshot.remainingSnakes == null
            || snapshot.remainingSnakes.Count == 0
            || snapshot.remainingHearts <= 0
            || (snapshot.isTimerActive && snapshot.remainingTimeSeconds <= 0.25f))
            return false;

        return true;
    }

    void SaveUnfinishedCampaignSnapshot()
    {
        if (isChallengeMode
            || !hasStartedCurrentCampaignSession
            || isWinCelebrationActive
            || loadedCampaignLevel != currentLevel
            || activeSnakes.Count == 0
            || lives <= 0
            || (isTimerActive && timeRemaining <= 0.25f))
            return;

        if (!hasMadeCampaignMove && activeSnakes.Count >= initialSnakeCountInLevel && lives >= 3 && levelElapsedTime < 0.4f)
            return;

        CampaignLevelSnapshot snapshot = new CampaignLevelSnapshot
        {
            levelNumber = currentLevel,
            cols = currentCols,
            rows = currentRows,
            spacing = currentSpacing,
            originOffset = currentOriginOffset,
            remainingHearts = lives,
            remainingTimeSeconds = timeRemaining,
            totalTimerDuration = totalTimerDuration,
            elapsedTimeSeconds = levelElapsedTime,
            isTimerActive = isTimerActive,
            isTimerRemovedForCurrentRun = isTimerRemovedForCurrentRun,
            halfTimePopupShown = halfTimePopupShown,
            isGridGuideActive = isGridGuideActiveThisLevel,
            isBoardGridVisible = isBoardGridVisible,
            initialSnakeCount = Mathf.Max(initialSnakeCountInLevel, activeSnakes.Count)
        };

        foreach (Vector2Int cell in gridDots.Keys)
        {
            snapshot.allBoardCoords.Add(cell.x);
            snapshot.allBoardCoords.Add(cell.y);
        }

        foreach (SnakeController sc in activeSnakes)
        {
            if (sc == null || sc.isCleared || sc.gridCells == null || sc.gridCells.Count < 2)
                continue;
            SavedCampaignSnake sData = new SavedCampaignSnake();
            foreach (Vector2Int c in sc.gridCells)
            {
                sData.coords.Add(c.x);
                sData.coords.Add(c.y);
            }
            snapshot.remainingSnakes.Add(sData);
        }

        if (snapshot.remainingSnakes.Count == 0)
            return;

        PlayerPrefs.SetString(PrefCampaignSnapshotKey, JsonUtility.ToJson(snapshot));
        PlayerPrefs.Save();
    }

    void ClearUnfinishedCampaignSnapshot()
    {
        hasMadeCampaignMove = false;
        hasInMemoryCampaignSession = false;
        PlayerPrefs.DeleteKey(PrefCampaignSnapshotKey);
        PlayerPrefs.Save();
    }

    bool ResumeSavedCampaignOrInMemory()
    {
        if (HasCurrentInMemoryCampaignProgress())
        {
            LoadProgress(false);
            if (pauseModalObj != null) pauseModalObj.SetActive(false);
            if (winModalObj != null) winModalObj.SetActive(false);
            if (gameOverModalObj != null) gameOverModalObj.SetActive(false);
            if (settingsModalObj != null) settingsModalObj.SetActive(false);
            isPaused = false;
            SetGameplayHudAlpha(1f);
            UpdateCoinAndHintUI();
            RefreshBoosterBadges();
            UpdateBoosterBarVisibility();
            TryStartActiveLevelTutorial();
            return true;
        }

        if (!TryGetSavedCampaignSnapshot(out CampaignLevelSnapshot snap))
            return false;

        ResetLevelTransitionEffects();
        CancelEraserSelection();
        if (eraserModalObj != null) eraserModalObj.SetActive(false);
        if (pauseModalObj != null) pauseModalObj.SetActive(false);
        if (winModalObj != null) winModalObj.SetActive(false);
        if (gameOverModalObj != null) gameOverModalObj.SetActive(false);
        ResetBoardGrid();
        DestroyLevelSnakes();

        isChallengeMode = false;
        activeChallengeMode = ChallengeMode.Daily;
        challengeTapCount = 0;
        currentFailReason = FailReason.OutOfLives;
        isWinCelebrationActive = false;
        hasStartedCurrentCampaignSession = true;
        hasMadeCampaignMove = true;
        hasInMemoryCampaignSession = true;
        loadedCampaignLevel = currentLevel;
        isPaused = false;

        currentCols = snap.cols;
        currentRows = snap.rows;
        currentSpacing = snap.spacing > 0.05f ? snap.spacing : (5.5f / Mathf.Max(currentCols, currentRows - 1));
        currentOriginOffset = snap.originOffset;
        lives = Mathf.Clamp(snap.remainingHearts, 1, 3);
        totalTimerDuration = snap.totalTimerDuration;
        timeRemaining = snap.remainingTimeSeconds;
        levelElapsedTime = snap.elapsedTimeSeconds;
        isTimerActive = snap.isTimerActive;
        isTimerRemovedForCurrentRun = snap.isTimerRemovedForCurrentRun;
        isTimerActiveForCurrentRun = currentLevel > 10;
        halfTimePopupShown = snap.halfTimePopupShown;
        isGridGuideActiveThisLevel = snap.isGridGuideActive;

        defaultOrthoSize = 5.5f;
        minOrthoSize = 2.2f;
        maxOrthoSize = 7.2f;
        ResetCameraZoom();

        LoadProgress(false);
        UpdateHeartsUI();
        UpdateCoinAndHintUI();
        RefreshBoosterBadges();
        UpdateTopLevelDifficultyHeader(
            $"Level {currentLevel}", true, GetCampaignDifficultyLabel(currentLevel));
        if (timerPillObj != null) timerPillObj.SetActive(isTimerActive);
        if (isTimerActive) UpdateTimerUI();

        bool[,] occupied = new bool[currentCols, currentRows];
        List<Vector2Int> remainingCells = new List<Vector2Int>();
        float snakeWidth = GetGameplaySnakeWidth(currentCols, currentSpacing);

        foreach (SavedCampaignSnake sData in snap.remainingSnakes)
        {
            if (sData == null || sData.coords == null || sData.coords.Count < 4) continue;
            List<Vector2Int> path = new List<Vector2Int>(sData.coords.Count / 2);
            bool valid = true;
            for (int i = 0; i + 1 < sData.coords.Count; i += 2)
            {
                int cx = sData.coords[i];
                int cy = sData.coords[i + 1];
                if (cx < 0 || cx >= currentCols || cy < 0 || cy >= currentRows || occupied[cx, cy])
                {
                    valid = false;
                    break;
                }
                path.Add(new Vector2Int(cx, cy));
            }
            if (valid && path.Count >= 2)
                SpawnAndRegisterSnake(path, occupied, remainingCells, snakeWidth);
        }

        if (activeSnakes.Count == 0)
            return false;

        List<Vector2Int> allBoardCells = new List<Vector2Int>();
        for (int i = 0; i + 1 < snap.allBoardCoords.Count; i += 2)
            allBoardCells.Add(new Vector2Int(snap.allBoardCoords[i], snap.allBoardCoords[i + 1]));
        if (allBoardCells.Count == 0)
            allBoardCells.AddRange(remainingCells);

        BuildDotsUnderSnakesOnly(allBoardCells, currentSpacing, currentOriginOffset);
        float revealedScale = GetGameplayDotScale(currentSpacing);
        foreach (KeyValuePair<Vector2Int, Transform> kv in gridDots)
        {
            Vector2Int cell = kv.Key;
            bool stillOccupied = cell.x >= 0 && cell.x < currentCols && cell.y >= 0 && cell.y < currentRows && occupied[cell.x, cell.y];
            if (!stillOccupied && kv.Value != null)
                kv.Value.localScale = Vector3.one * revealedScale;
        }

        if (isGridGuideActiveThisLevel)
        {
            RenderGridGuideLinesOnBoard();
            isBoardGridVisible = snap.isBoardGridVisible;
            if (gridGuideLinesContainer != null)
                gridGuideLinesContainer.SetActive(isBoardGridVisible);
        }

        initialSnakeCountInLevel = Mathf.Max(activeSnakes.Count, snap.initialSnakeCount);
        UpdateSnakeCounter();
        currentLevelProgressDisplay = targetLevelProgress;
        SetUniformProgressBarFill(levelProgressFill, currentLevelProgressDisplay);
        ConfigureBoardBoundsAndCamera(false);
        UpdateBoosterBarVisibility();
        TryStartActiveLevelTutorial();
        return true;
    }

    void ClaimHomeGift()
    {
        OpenFreeGiftPanel();
    }

    void BuildFreeGiftPanel(Transform canvasTr)
    {
        freeGiftPanelObj = new GameObject(
            "FreeGiftPanel", typeof(RectTransform), typeof(Image));
        freeGiftPanelObj.transform.SetParent(canvasTr, false);
        EnsureRedSunburstBackdrop(freeGiftPanelObj);

        GameObject card = new GameObject(
            "FreeGiftCard", typeof(RectTransform), typeof(Image), typeof(Shadow), typeof(Outline));
        card.transform.SetParent(freeGiftPanelObj.transform, false);
        Image cardImage = card.GetComponent<Image>();
        ApplyRoundedRectStyle(cardImage, uiRoundedRectSprite, 1.15f);
        cardImage.color = Color.white;
        Outline cardOutline = card.GetComponent<Outline>();
        cardOutline.effectColor = new Color(0.886f, 0.910f, 0.941f, 0.75f);
        cardOutline.effectDistance = new Vector2(1.5f, -1.5f);
        Shadow shadow = card.GetComponent<Shadow>();
        shadow.effectColor = new Color(0.06f, 0.12f, 0.25f, 0.16f);
        shadow.effectDistance = new Vector2(0f, -10f);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = cardRect.anchorMin;
        cardRect.sizeDelta = new Vector2(860f, 520f);

        CreateHomeText(card.transform, "GiftPanelTitle", "Free Gift", 48f,
            new Color(0.08f, 0.12f, 0.20f), new Vector2(0f, 205f), new Vector2(680f, 72f))
            .fontStyle = FontStyles.Bold;
        CreateModalCloseButton(card.transform, OpenHomeScreen);

        GameObject welcomeCard = new GameObject(
            "WelcomeGiftCard", typeof(RectTransform), typeof(Image));
        freeGiftWelcomeCardObj = welcomeCard;
        welcomeCard.transform.SetParent(card.transform, false);
        Image welcomeBackground = welcomeCard.GetComponent<Image>();
        ApplyRoundedRectStyle(welcomeBackground, uiRoundedRectSprite, 1.6f);
        welcomeBackground.color = new Color(0.96f, 0.98f, 1f);
        RectTransform welcomeRect = welcomeCard.GetComponent<RectTransform>();
        welcomeRect.anchorMin = new Vector2(0.5f, 0.5f);
        welcomeRect.anchorMax = welcomeRect.anchorMin;
        welcomeRect.anchoredPosition = new Vector2(0f, 90f);
        welcomeRect.sizeDelta = new Vector2(800f, 170f);

        GameObject giftObject = new GameObject(
            "GiftIcon", typeof(RectTransform), typeof(Image));
        giftObject.transform.SetParent(welcomeCard.transform, false);
        Image giftImage = giftObject.GetComponent<Image>();
        giftImage.sprite = goldCoinSprite;
        giftImage.color = Color.white;
        giftImage.preserveAspect = true;
        RectTransform giftRect = giftObject.GetComponent<RectTransform>();
        giftRect.anchorMin = new Vector2(0f, 0.5f);
        giftRect.anchorMax = giftRect.anchorMin;
        giftRect.anchoredPosition = new Vector2(95f, 0f);
        giftRect.sizeDelta = new Vector2(88f, 88f);

        CreateHomeText(welcomeCard.transform, "WelcomeTitle", "Welcome Gift", 30f,
            new Color(0.10f, 0.16f, 0.25f), new Vector2(120f, 65f), new Vector2(430f, 46f))
            .fontStyle = FontStyles.Bold;
        freeGiftWelcomeText = CreateHomeText(welcomeCard.transform, "WelcomeAmount", "200 Coins", 28f,
            new Color(0.27f, 0.33f, 0.42f), new Vector2(120f, 20f), new Vector2(330f, 46f));
        CreateCoinIcon(welcomeCard.transform, "WelcomeCoinIcon", new Vector2(1f, 0.5f),
            new Vector2(-270f, 20f), new Vector2(42f, 42f));
        freeGiftWelcomeClaimButton = CreatePillButton(
            welcomeCard.transform, "ClaimWelcomeGift", "Claim 200 Coins", new Color(0.145f, 0.388f, 0.922f),
            Color.white, new Vector2(0f, -70f), new Vector2(690f, 68f), 25f, false).GetComponent<Button>();
        freeGiftWelcomeClaimButton.onClick.AddListener(ClaimWelcomeGift);

        GameObject milestoneCard = new GameObject(
            "MilestoneGiftCard", typeof(RectTransform), typeof(Image));
        milestoneCard.transform.SetParent(card.transform, false);
        Image milestoneBackground = milestoneCard.GetComponent<Image>();
        ApplyRoundedRectStyle(milestoneBackground, uiRoundedRectSprite, 1.5f);
        milestoneBackground.color = new Color(0.96f, 0.98f, 1f);
        freeGiftMilestoneCardRect = milestoneCard.GetComponent<RectTransform>();
        freeGiftMilestoneCardRect.anchorMin = new Vector2(0.5f, 0.5f);
        freeGiftMilestoneCardRect.anchorMax = freeGiftMilestoneCardRect.anchorMin;
        freeGiftMilestoneCardRect.anchoredPosition = new Vector2(0f, -130f);
        freeGiftMilestoneCardRect.sizeDelta = new Vector2(800f, 240f);

        CreateHomeText(milestoneCard.transform, "MilestoneTitle", "Campaign Milestone", 30f,
            new Color(0.10f, 0.16f, 0.25f), new Vector2(0f, 155f), new Vector2(680f, 48f))
            .fontStyle = FontStyles.Bold;
        freeGiftMilestoneText = CreateHomeText(milestoneCard.transform, "MilestoneReward",
            "Reach Level 10 — 150 Coins", 27f, new Color(0.27f, 0.33f, 0.42f),
            new Vector2(0f, 98f), new Vector2(680f, 46f));
        CreateCoinIcon(milestoneCard.transform, "MilestoneCoinIcon",
            new Vector2(0.5f, 0.5f), new Vector2(0f, 47f), new Vector2(38f, 38f));

        GameObject progressBackground = new GameObject(
            "MilestoneProgressBackground", typeof(RectTransform), typeof(Image), typeof(Mask));
        progressBackground.transform.SetParent(milestoneCard.transform, false);
        Image progressBackgroundImage = progressBackground.GetComponent<Image>();
        ApplyPillStyle(progressBackgroundImage, uiPillSprite, 26f);
        progressBackgroundImage.color = new Color(0.87f, 0.90f, 0.94f);
        progressBackground.GetComponent<Mask>().showMaskGraphic = true;
        RectTransform progressRect = progressBackground.GetComponent<RectTransform>();
        progressRect.anchorMin = new Vector2(0.5f, 0.5f);
        progressRect.anchorMax = progressRect.anchorMin;
        progressRect.anchoredPosition = new Vector2(0f, -2f);
        progressRect.sizeDelta = new Vector2(680f, 26f);

        GameObject progressFillObject = new GameObject(
            "MilestoneProgressFill", typeof(RectTransform), typeof(Image));
        progressFillObject.transform.SetParent(progressBackground.transform, false);
        freeGiftProgressFill = progressFillObject.GetComponent<Image>();
        freeGiftProgressFill.sprite = uiPillSprite;
        freeGiftProgressFill.type = Image.Type.Filled;
        freeGiftProgressFill.fillMethod = Image.FillMethod.Horizontal;
        freeGiftProgressFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        freeGiftProgressFill.color = new Color(0.145f, 0.388f, 0.922f);
        RectTransform fillRect = progressFillObject.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        freeGiftProgressText = CreateHomeText(milestoneCard.transform, "MilestoneProgressText",
            "0 / 10 levels", 22f, new Color(0.39f, 0.45f, 0.54f),
            new Vector2(0f, -44f), new Vector2(680f, 38f));
        freeGiftMilestoneClaimButton = CreatePillButton(
            milestoneCard.transform, "ClaimMilestoneGift", "Claim Milestone",
            new Color(0.145f, 0.388f, 0.922f), Color.white,
            new Vector2(0f, -125f), new Vector2(690f, 68f), 25f, false).GetComponent<Button>();
        freeGiftMilestoneClaimButton.onClick.AddListener(ClaimMilestoneGift);

        freeGiftPanelObj.SetActive(false);
        RefreshFreeGiftPanel();
    }

    void CreateModalCloseButton(Transform parent, System.Action closeAction)
    {
        GameObject closeObject = new GameObject(
            "CloseButton", typeof(RectTransform), typeof(Button), typeof(Image));
        closeObject.transform.SetParent(parent, false);
        Button closeButton = closeObject.GetComponent<Button>();
        Image closeImage = closeObject.GetComponent<Image>();
        ApplyCircleStyle(closeImage);
        closeImage.color = new Color(0.945f, 0.961f, 0.976f);
        RectTransform closeRect = closeObject.GetComponent<RectTransform>();
        closeRect.anchorMin = new Vector2(1f, 1f);
        closeRect.anchorMax = closeRect.anchorMin;
        closeRect.anchoredPosition = new Vector2(-36f, -36f);
        closeRect.sizeDelta = new Vector2(56f, 56f);
        TextMeshProUGUI closeText = CreateHomeText(
            closeObject.transform, "CloseText", "×", 34f, new Color(0.20f, 0.25f, 0.33f),
            Vector2.zero, new Vector2(52f, 52f));
        closeText.fontStyle = FontStyles.Bold;
        closeButton.onClick.AddListener(() => closeAction?.Invoke());
    }

    GameObject CreateCoinIcon(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
    {
        GameObject iconObject = new GameObject(name, typeof(RectTransform), typeof(Image));
        iconObject.transform.SetParent(parent, false);
        Image icon = iconObject.GetComponent<Image>();
        icon.sprite = goldCoinSprite;
        icon.color = Color.white;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.anchorMin = anchor;
        iconRect.anchorMax = anchor;
        iconRect.anchoredPosition = position;
        iconRect.sizeDelta = size;
        return iconObject;
    }

    void OpenFreeGiftPanel()
    {
        isPaused = true;
        if (homeScreenObj != null) homeScreenObj.SetActive(false);
        if (challengesScreenObj != null) challengesScreenObj.SetActive(false);
        if (dailyRewardsScreenObj != null) dailyRewardsScreenObj.SetActive(false);
        if (profileScreenObj != null) profileScreenObj.SetActive(false);
        if (dailySaturdayModalObj != null) dailySaturdayModalObj.SetActive(false);
        if (dailyRewardRevealedModalObj != null) dailyRewardRevealedModalObj.SetActive(false);
        if (getFreeCoinsModalObj != null) getFreeCoinsModalObj.SetActive(false);
        if (freeGiftPanelObj != null)
        {
            RefreshFreeGiftPanel();
            freeGiftPanelObj.SetActive(true);
            freeGiftPanelObj.transform.SetAsLastSibling();
        }
    }

    void ClaimWelcomeGift()
    {
        const string welcomeGiftKey = "FreeGift_First200Claimed";
        if (PlayerPrefs.GetInt(welcomeGiftKey, 0) == 1) return;
        PlayerPrefs.SetInt(welcomeGiftKey, 1);
        PlayerPrefs.Save();
        AddCoins(200);
        PlayCoinSound();
        RefreshFreeGiftPanel();
    }

    int GetHighestCompletedMainLevel()
    {
        return Mathf.Max(0, PlayerPrefs.GetInt("SnakePuzzle_Level", currentLevel) - 1);
    }

    void GetNextGiftMilestone(out int level, out int reward)
    {
        int[] initialLevels = { 10, 15, 20, 30, 45, 65 };
        int[] initialRewards = { 150, 300, 500, 150, 300, 500 };
        int index = 0;
        while (true)
        {
            if (index < initialLevels.Length)
            {
                level = initialLevels[index];
                reward = initialRewards[index];
            }
            else
            {
                int cycleIndex = index - initialLevels.Length;
                int cycle = cycleIndex / 3;
                int slot = cycleIndex % 3;
                level = 65 + cycle * 45 + (slot == 0 ? 10 : slot == 1 ? 25 : 45);
                reward = slot == 0 ? (cycle % 2 == 0 ? 100 : 150) : slot == 1 ? 300 : 500;
            }

            if (PlayerPrefs.GetInt("FreeGift_MilestoneClaimed_" + level, 0) != 1)
                return;
            index++;
        }
    }

    void RefreshFreeGiftPanel()
    {
        bool welcomeClaimed = PlayerPrefs.GetInt("FreeGift_First200Claimed", 0) == 1;
        int completedLevel = GetHighestCompletedMainLevel();
        GetNextGiftMilestone(out displayedGiftMilestoneLevel, out displayedGiftMilestoneReward);
        bool milestoneReady = completedLevel >= displayedGiftMilestoneLevel;

        if (freeGiftWelcomeText != null)
            freeGiftWelcomeText.text = welcomeClaimed ? "Already claimed" : "Welcome Gift — 200 Coins";
        if (freeGiftWelcomeCardObj != null)
            freeGiftWelcomeCardObj.SetActive(!welcomeClaimed);
        if (freeGiftMilestoneCardRect != null)
            freeGiftMilestoneCardRect.anchoredPosition = new Vector2(0f, welcomeClaimed ? -90f : -180f);
        if (freeGiftWelcomeClaimButton != null)
        {
            freeGiftWelcomeClaimButton.interactable = !welcomeClaimed;
            TextMeshProUGUI label = freeGiftWelcomeClaimButton.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) label.text = welcomeClaimed ? "Claimed" : "Claim 200";
        }
        if (freeGiftMilestoneText != null)
            freeGiftMilestoneText.text = $"Level {displayedGiftMilestoneLevel} — {displayedGiftMilestoneReward} Coins";
        if (freeGiftProgressText != null)
            freeGiftProgressText.text = milestoneReady
                ? $"Level {displayedGiftMilestoneLevel} reached — ready to claim!"
                : $"{completedLevel} / {displayedGiftMilestoneLevel} levels";
        if (freeGiftProgressFill != null)
            freeGiftProgressFill.fillAmount = Mathf.Clamp01(
                completedLevel / (float)displayedGiftMilestoneLevel);
        if (freeGiftMilestoneClaimButton != null)
        {
            freeGiftMilestoneClaimButton.interactable = milestoneReady;
            TextMeshProUGUI label = freeGiftMilestoneClaimButton.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null)
                label.text = milestoneReady
                    ? "Claim"
                    : "Locked";
        }
        if (freeGiftNotificationDot != null)
            freeGiftNotificationDot.SetActive(!welcomeClaimed || milestoneReady);
    }

    void ClaimMilestoneGift()
    {
        if (GetHighestCompletedMainLevel() < displayedGiftMilestoneLevel)
            return;

        PlayerPrefs.SetInt("FreeGift_MilestoneClaimed_" + displayedGiftMilestoneLevel, 1);
        PlayerPrefs.Save();
        AddCoins(displayedGiftMilestoneReward);
        PlayCoinSound();
        RefreshFreeGiftPanel();
    }

    void BuildDailyRewardsScreen(Transform canvasTr)
    {
        RemoveScreenPlaceholder(canvasTr, "Daily Rewards");
        Transform existing = canvasTr.Find("DailyRewardsScreen");
        if (existing != null) Destroy(existing.gameObject);

        dailyRewardsScreenObj = new GameObject(
            "DailyRewardsScreen", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        dailyRewardsScreenObj.transform.SetParent(canvasTr, false);
        Image background = dailyRewardsScreenObj.GetComponent<Image>();
        background.color = Color.white;
        background.enabled = false;
        CanvasGroup screenGroup = dailyRewardsScreenObj.GetComponent<CanvasGroup>();
        screenGroup.alpha = 1f;
        RectTransform screenRect = dailyRewardsScreenObj.GetComponent<RectTransform>();
        screenRect.anchorMin = Vector2.zero;
        screenRect.anchorMax = Vector2.one;
        screenRect.sizeDelta = Vector2.zero;
        screenRect.localScale = Vector3.one;

        GameObject backgroundObject = new GameObject(
            "DailyRewardsBackground", typeof(RectTransform), typeof(Image));
        backgroundObject.transform.SetParent(dailyRewardsScreenObj.transform, false);
        RectTransform backgroundRect = backgroundObject.GetComponent<RectTransform>();
        backgroundRect.anchorMin = Vector2.zero;
        backgroundRect.anchorMax = Vector2.one;
        backgroundRect.sizeDelta = Vector2.zero;
        backgroundObject.GetComponent<Image>().color = Color.white;
        backgroundObject.transform.SetAsFirstSibling();

        GameObject watermarkObj = new GameObject(
            "DailySnakeWatermark", typeof(RectTransform), typeof(Image));
        watermarkObj.transform.SetParent(dailyRewardsScreenObj.transform, false);
        Image watermarkImg = watermarkObj.GetComponent<Image>();
        watermarkImg.sprite = snakeCountIconSprite;
        watermarkImg.color = new Color(0.059f, 0.090f, 0.165f, 0.03f);
        watermarkImg.preserveAspect = true;
        watermarkImg.raycastTarget = false;
        RectTransform watermarkRect = watermarkObj.GetComponent<RectTransform>();
        watermarkRect.anchorMin = new Vector2(1f, 0f);
        watermarkRect.anchorMax = new Vector2(1f, 0f);
        watermarkRect.pivot = new Vector2(1f, 0f);
        watermarkRect.anchoredPosition = new Vector2(40f, 210f);
        watermarkRect.sizeDelta = new Vector2(420f, 420f);

        CreateScreenTopHeader(
            dailyRewardsScreenObj.transform,
            "DailyRewardsHeader",
            "DailyBackButton",
            "DailyRewardsTitle",
            "Daily Rewards",
            "DailyRewardsCoinPill",
            OpenHomeScreen,
            out dailyCoinText);

        GameObject contentObject = new GameObject("DailyRewardsContent", typeof(RectTransform));
        contentObject.transform.SetParent(dailyRewardsScreenObj.transform, false);
        RectTransform contentRect = contentObject.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = new Vector2(0f, -155f);
        contentRect.sizeDelta = new Vector2(-88f, 1272f);
        contentRect.localScale = Vector3.one;

        // Month Banner & Real Streak Row (y = 0 .. -115 inside content => 155px from top)
        GameObject monthBanner = new GameObject("DailyMonthBanner", typeof(RectTransform));
        monthBanner.transform.SetParent(contentObject.transform, false);
        RectTransform bannerRect = monthBanner.GetComponent<RectTransform>();
        bannerRect.anchorMin = new Vector2(0f, 1f);
        bannerRect.anchorMax = new Vector2(1f, 1f);
        bannerRect.pivot = new Vector2(0.5f, 1f);
        bannerRect.anchoredPosition = Vector2.zero;
        bannerRect.sizeDelta = new Vector2(0f, 115f);

        GameObject monthTitleObj = new GameObject("MonthTitle", typeof(RectTransform));
        monthTitleObj.transform.SetParent(monthBanner.transform, false);
        dailyMonthTitleText = monthTitleObj.AddComponent<TextMeshProUGUI>();
        StyleBoldTMP(dailyMonthTitleText, 38f, new Color(0.118f, 0.161f, 0.231f));
        dailyMonthTitleText.alignment = TextAlignmentOptions.MidlineLeft;
        dailyMonthTitleText.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform monthTitleRect = dailyMonthTitleText.rectTransform;
        monthTitleRect.anchorMin = new Vector2(0f, 1f);
        monthTitleRect.anchorMax = new Vector2(1f, 1f);
        monthTitleRect.pivot = new Vector2(0f, 1f);
        monthTitleRect.anchoredPosition = new Vector2(0f, -4f);
        monthTitleRect.sizeDelta = new Vector2(-324f, 52f);

        GameObject monthSubObj = new GameObject("MonthSubtitle", typeof(RectTransform));
        monthSubObj.transform.SetParent(monthBanner.transform, false);
        TextMeshProUGUI monthSubText = monthSubObj.AddComponent<TextMeshProUGUI>();
        StyleBoldTMP(monthSubText, 22f, new Color(0.580f, 0.639f, 0.722f));
        monthSubText.fontStyle = FontStyles.Normal;
        monthSubText.alignment = TextAlignmentOptions.MidlineLeft;
        monthSubText.text = "Open every day to claim a surprise reward";
        RectTransform monthSubRect = monthSubText.rectTransform;
        monthSubRect.anchorMin = new Vector2(0f, 1f);
        monthSubRect.anchorMax = new Vector2(1f, 1f);
        monthSubRect.pivot = new Vector2(0f, 1f);
        monthSubRect.anchoredPosition = new Vector2(0f, -62f);
        monthSubRect.sizeDelta = new Vector2(-324f, 40f);

        GameObject streakPill = new GameObject(
            "StreakPill", typeof(RectTransform), typeof(Image));
        streakPill.transform.SetParent(monthBanner.transform, false);
        Image streakPillBg = streakPill.GetComponent<Image>();
        ApplyPillStyle(streakPillBg, uiPillSprite, 62f);
        streakPillBg.color = new Color(0.937f, 0.965f, 1f);
        RectTransform streakPillRect = streakPill.GetComponent<RectTransform>();
        streakPillRect.anchorMin = new Vector2(1f, 0.5f);
        streakPillRect.anchorMax = new Vector2(1f, 0.5f);
        streakPillRect.pivot = new Vector2(1f, 0.5f);
        streakPillRect.anchoredPosition = Vector2.zero;
        streakPillRect.sizeDelta = new Vector2(304f, 62f);

        GameObject streakDot = new GameObject("StreakDot", typeof(RectTransform), typeof(Image));
        streakDot.transform.SetParent(streakPill.transform, false);
        Image streakDotImg = streakDot.GetComponent<Image>();
        ApplyCircleStyle(streakDotImg);
        streakDotImg.color = new Color(0.231f, 0.510f, 0.965f);
        streakDotImg.raycastTarget = false;
        RectTransform streakDotRect = streakDot.GetComponent<RectTransform>();
        streakDotRect.anchorMin = new Vector2(0f, 0.5f);
        streakDotRect.anchorMax = new Vector2(0f, 0.5f);
        streakDotRect.pivot = new Vector2(0.5f, 0.5f);
        streakDotRect.anchoredPosition = new Vector2(28f, 0f);
        streakDotRect.sizeDelta = new Vector2(16f, 16f);

        GameObject streakTxtObj = new GameObject("StreakText", typeof(RectTransform));
        streakTxtObj.transform.SetParent(streakPill.transform, false);
        dailyStreakText = streakTxtObj.AddComponent<TextMeshProUGUI>();
        StyleBoldTMP(dailyStreakText, 24f, new Color(0.145f, 0.388f, 0.922f));
        dailyStreakText.textWrappingMode = TextWrappingModes.NoWrap;
        dailyStreakText.text = "0/7 Day Streak";
        RectTransform streakTxtRect = dailyStreakText.rectTransform;
        streakTxtRect.anchorMin = Vector2.zero;
        streakTxtRect.anchorMax = Vector2.one;
        streakTxtRect.offsetMin = new Vector2(46f, 0f);
        streakTxtRect.offsetMax = new Vector2(-18f, 0f);

        // Monthly Calendar Card (y = -140 inside content => 295px from top, height = 790px)
        GameObject calendarCard = new GameObject(
            "DailyCalendarCard", typeof(RectTransform), typeof(Image), typeof(Shadow));
        calendarCard.transform.SetParent(contentObject.transform, false);
        Image calendarCardBg = calendarCard.GetComponent<Image>();
        ApplyRoundedRectStyle(calendarCardBg, dailyCalendarCardSprite, 1.15f);
        calendarCardBg.color = Color.white;
        Shadow calendarShadow = calendarCard.GetComponent<Shadow>();
        calendarShadow.effectColor = new Color(0.06f, 0.12f, 0.25f, 0.08f);
        calendarShadow.effectDistance = new Vector2(0f, -6f);
        RectTransform calendarCardRect = calendarCard.GetComponent<RectTransform>();
        dailyCalendarCardRect = calendarCardRect;
        calendarCardRect.anchorMin = new Vector2(0f, 1f);
        calendarCardRect.anchorMax = new Vector2(1f, 1f);
        calendarCardRect.pivot = new Vector2(0.5f, 1f);
        calendarCardRect.anchoredPosition = new Vector2(0f, -140f);
        calendarCardRect.sizeDelta = new Vector2(0f, 790f);

        GameObject weekdaysObject = new GameObject(
            "WeekdayHeaders", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        weekdaysObject.transform.SetParent(calendarCard.transform, false);
        RectTransform weekdaysRect = weekdaysObject.GetComponent<RectTransform>();
        dailyWeekdaysRect = weekdaysRect;
        weekdaysRect.anchorMin = new Vector2(0f, 1f);
        weekdaysRect.anchorMax = new Vector2(1f, 1f);
        weekdaysRect.pivot = new Vector2(0.5f, 1f);
        weekdaysRect.offsetMin = new Vector2(20f, -72f);
        weekdaysRect.offsetMax = new Vector2(-20f, -32f);
        HorizontalLayoutGroup weekdayLayout = weekdaysObject.GetComponent<HorizontalLayoutGroup>();
        weekdayLayout.spacing = 10f;
        weekdayLayout.childAlignment = TextAnchor.MiddleCenter;
        weekdayLayout.childControlWidth = true;
        weekdayLayout.childControlHeight = true;
        weekdayLayout.childForceExpandWidth = true;
        weekdayLayout.childForceExpandHeight = true;
        string[] weekdayNames = { "MON", "TUE", "WED", "THU", "FRI", "SAT", "SUN" };
        for (int i = 0; i < weekdayNames.Length; i++)
        {
            GameObject dayObject = new GameObject(weekdayNames[i], typeof(RectTransform));
            dayObject.transform.SetParent(weekdaysObject.transform, false);
            TextMeshProUGUI dayText = dayObject.AddComponent<TextMeshProUGUI>();
            StyleBoldTMP(dayText, 24f, new Color(0.580f, 0.639f, 0.722f));
            dayText.text = weekdayNames[i];
            LayoutElement dayLayout = dayObject.AddComponent<LayoutElement>();
            dayLayout.flexibleWidth = 1f;
        }

        GameObject calendarObject = new GameObject(
            "CalendarGrid", typeof(RectTransform), typeof(GridLayoutGroup));
        calendarObject.transform.SetParent(calendarCard.transform, false);
        dailyCalendarGrid = calendarObject.transform;
        RectTransform calendarRect = calendarObject.GetComponent<RectTransform>();
        dailyCalendarGridRect = calendarRect;
        calendarRect.anchorMin = new Vector2(0f, 1f);
        calendarRect.anchorMax = new Vector2(1f, 1f);
        calendarRect.pivot = new Vector2(0.5f, 1f);
        calendarRect.offsetMin = new Vector2(20f, -762f);
        calendarRect.offsetMax = new Vector2(-20f, -90f);
        GridLayoutGroup calendarLayout = calendarObject.GetComponent<GridLayoutGroup>();
        dailyCalendarGridLayout = calendarLayout;
        calendarLayout.cellSize = new Vector2(118f, 100f);
        calendarLayout.spacing = new Vector2(10f, 10f);
        calendarLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        calendarLayout.constraintCount = 7;
        calendarLayout.childAlignment = TextAnchor.UpperCenter;
        UpdateDailyCalendarGridSizing();

        // Compact 7-Day Streak Goal Progress Row (y = -946 inside content, height = 84px)
        GameObject streakGoalCard = new GameObject(
            "DailyStreakGoalCard", typeof(RectTransform), typeof(Image), typeof(Shadow));
        streakGoalCard.transform.SetParent(contentObject.transform, false);
        Image streakGoalBg = streakGoalCard.GetComponent<Image>();
        ApplyRoundedRectStyle(streakGoalBg, dailyCalendarCardSprite, 1.5f);
        streakGoalBg.color = Color.white;
        Shadow streakGoalShadow = streakGoalCard.GetComponent<Shadow>();
        streakGoalShadow.effectColor = new Color(0.06f, 0.12f, 0.25f, 0.06f);
        streakGoalShadow.effectDistance = new Vector2(0f, -4f);
        RectTransform streakGoalRect = streakGoalCard.GetComponent<RectTransform>();
        streakGoalRect.anchorMin = new Vector2(0f, 1f);
        streakGoalRect.anchorMax = new Vector2(1f, 1f);
        streakGoalRect.pivot = new Vector2(0.5f, 1f);
        streakGoalRect.anchoredPosition = new Vector2(0f, -946f);
        streakGoalRect.sizeDelta = new Vector2(0f, 84f);

        GameObject streakGoalTitleObj = new GameObject("StreakGoalTitle", typeof(RectTransform));
        streakGoalTitleObj.transform.SetParent(streakGoalCard.transform, false);
        dailyStreakGoalTitleText = streakGoalTitleObj.AddComponent<TextMeshProUGUI>();
        StyleBoldTMP(dailyStreakGoalTitleText, 23f, new Color(0.118f, 0.161f, 0.231f));
        dailyStreakGoalTitleText.alignment = TextAlignmentOptions.MidlineLeft;
        dailyStreakGoalTitleText.textWrappingMode = TextWrappingModes.NoWrap;
        dailyStreakGoalTitleText.text = "7-Day Streak Goal: +500 Coins";
        RectTransform streakGoalTitleRt = dailyStreakGoalTitleText.rectTransform;
        streakGoalTitleRt.anchorMin = new Vector2(0f, 1f);
        streakGoalTitleRt.anchorMax = new Vector2(1f, 1f);
        streakGoalTitleRt.pivot = new Vector2(0.5f, 1f);
        streakGoalTitleRt.offsetMin = new Vector2(28f, -44f);
        streakGoalTitleRt.offsetMax = new Vector2(-130f, -10f);

        GameObject streakGoalPctObj = new GameObject("StreakGoalProgress", typeof(RectTransform));
        streakGoalPctObj.transform.SetParent(streakGoalCard.transform, false);
        dailyStreakGoalProgressText = streakGoalPctObj.AddComponent<TextMeshProUGUI>();
        StyleBoldTMP(dailyStreakGoalProgressText, 23f, new Color(0.145f, 0.388f, 0.922f));
        dailyStreakGoalProgressText.alignment = TextAlignmentOptions.MidlineRight;
        dailyStreakGoalProgressText.textWrappingMode = TextWrappingModes.NoWrap;
        dailyStreakGoalProgressText.text = "0/7";
        RectTransform streakGoalPctRt = dailyStreakGoalProgressText.rectTransform;
        streakGoalPctRt.anchorMin = new Vector2(1f, 1f);
        streakGoalPctRt.anchorMax = new Vector2(1f, 1f);
        streakGoalPctRt.pivot = new Vector2(1f, 1f);
        streakGoalPctRt.anchoredPosition = new Vector2(-28f, -10f);
        streakGoalPctRt.sizeDelta = new Vector2(96f, 34f);

        GameObject streakTrackObj = new GameObject(
            "StreakProgressTrack", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
        streakTrackObj.transform.SetParent(streakGoalCard.transform, false);
        Image streakTrackImg = streakTrackObj.GetComponent<Image>();
        ApplyPillStyle(streakTrackImg, uiPillSprite, 16f);
        streakTrackImg.color = new Color(0.890f, 0.925f, 0.976f);
        streakTrackImg.raycastTarget = false;
        dailyStreakProgressTrackRect = streakTrackObj.GetComponent<RectTransform>();
        dailyStreakProgressTrackRect.anchorMin = new Vector2(0f, 0f);
        dailyStreakProgressTrackRect.anchorMax = new Vector2(1f, 0f);
        dailyStreakProgressTrackRect.pivot = new Vector2(0.5f, 0f);
        dailyStreakProgressTrackRect.offsetMin = new Vector2(28f, 16f);
        dailyStreakProgressTrackRect.offsetMax = new Vector2(-28f, 32f);

        GameObject streakFillObj = new GameObject(
            "StreakProgressFill", typeof(RectTransform), typeof(Image));
        streakFillObj.transform.SetParent(streakTrackObj.transform, false);
        dailyStreakProgressFill = streakFillObj.GetComponent<Image>();
        ApplyPillStyle(dailyStreakProgressFill, uiPillSprite, 16f);
        dailyStreakProgressFill.color = new Color(0.145f, 0.388f, 0.922f);
        dailyStreakProgressFill.raycastTarget = false;
        SetUniformProgressBarFill(dailyStreakProgressFill, 0f);

        // Warm Amber Today Claim Card (y = -1046 inside content, height = 220px)
        GameObject claimCard = new GameObject(
            "TodayClaimCard", typeof(RectTransform), typeof(Image), typeof(Shadow));
        claimCard.transform.SetParent(contentObject.transform, false);
        Image claimCardBg = claimCard.GetComponent<Image>();
        ApplyRoundedRectStyle(claimCardBg, dailyTodayClaimCardSprite, 1.35f);
        claimCardBg.color = Color.white;
        Shadow claimCardShadow = claimCard.GetComponent<Shadow>();
        claimCardShadow.effectColor = new Color(0.45f, 0.30f, 0.05f, 0.08f);
        claimCardShadow.effectDistance = new Vector2(0f, -6f);
        RectTransform claimCardRect = claimCard.GetComponent<RectTransform>();
        dailyTodayClaimCardRect = claimCardRect;
        claimCardRect.anchorMin = new Vector2(0f, 1f);
        claimCardRect.anchorMax = new Vector2(1f, 1f);
        claimCardRect.pivot = new Vector2(0.5f, 1f);
        claimCardRect.anchoredPosition = new Vector2(0f, -1046f);
        claimCardRect.sizeDelta = new Vector2(0f, 220f);

        GameObject giftIconBox = new GameObject(
            "GiftIconBox", typeof(RectTransform), typeof(Image), typeof(Shadow));
        giftIconBox.transform.SetParent(claimCard.transform, false);
        Image giftBoxImg = giftIconBox.GetComponent<Image>();
        ApplyRoundedRectStyle(giftBoxImg, dailyYellowIconBoxSprite, 2.0f);
        giftBoxImg.color = Color.white;
        Shadow giftBoxShadow = giftIconBox.GetComponent<Shadow>();
        giftBoxShadow.effectColor = new Color(0.60f, 0.38f, 0.02f, 0.14f);
        giftBoxShadow.effectDistance = new Vector2(0f, -4f);
        RectTransform giftBoxRect = giftIconBox.GetComponent<RectTransform>();
        giftBoxRect.anchorMin = new Vector2(0f, 0.5f);
        giftBoxRect.anchorMax = new Vector2(0f, 0.5f);
        giftBoxRect.pivot = new Vector2(0f, 0.5f);
        giftBoxRect.anchoredPosition = new Vector2(36f, 0f);
        giftBoxRect.sizeDelta = new Vector2(116f, 116f);

        GameObject giftArtObj = new GameObject("GiftSprite", typeof(RectTransform), typeof(Image));
        giftArtObj.transform.SetParent(giftIconBox.transform, false);
        Image giftArtImg = giftArtObj.GetComponent<Image>();
        giftArtImg.sprite = giftIconSprite != null ? giftIconSprite : GetOrCreateUiIconSprite(UiIcon.Gift);
        giftArtImg.color = Color.white;
        giftArtImg.preserveAspect = true;
        giftArtImg.raycastTarget = false;
        RectTransform giftArtRect = giftArtObj.GetComponent<RectTransform>();
        giftArtRect.anchorMin = new Vector2(0.5f, 0.5f);
        giftArtRect.anchorMax = new Vector2(0.5f, 0.5f);
        giftArtRect.pivot = new Vector2(0.5f, 0.5f);
        giftArtRect.anchoredPosition = Vector2.zero;
        giftArtRect.sizeDelta = new Vector2(80f, 80f);

        GameObject claimTextGroup = new GameObject("ClaimTextGroup", typeof(RectTransform));
        claimTextGroup.transform.SetParent(claimCard.transform, false);
        RectTransform claimTextGroupRect = claimTextGroup.GetComponent<RectTransform>();
        claimTextGroupRect.anchorMin = Vector2.zero;
        claimTextGroupRect.anchorMax = Vector2.one;
        claimTextGroupRect.offsetMin = new Vector2(180f, 22f);
        claimTextGroupRect.offsetMax = new Vector2(-282f, -22f);

        GameObject statusTagObj = new GameObject("TodayStatusTag", typeof(RectTransform));
        statusTagObj.transform.SetParent(claimTextGroup.transform, false);
        dailyClaimStatusTagText = statusTagObj.AddComponent<TextMeshProUGUI>();
        StyleBoldTMP(dailyClaimStatusTagText, 22f, new Color(0.706f, 0.325f, 0.035f));
        dailyClaimStatusTagText.alignment = TextAlignmentOptions.MidlineLeft;
        RectTransform statusTagRect = dailyClaimStatusTagText.rectTransform;
        statusTagRect.anchorMin = new Vector2(0f, 0.5f);
        statusTagRect.anchorMax = new Vector2(1f, 0.5f);
        statusTagRect.pivot = new Vector2(0.5f, 0.5f);
        statusTagRect.anchoredPosition = new Vector2(0f, 52f);
        statusTagRect.sizeDelta = new Vector2(0f, 34f);

        GameObject headlineObj = new GameObject("ClaimHeadline", typeof(RectTransform));
        headlineObj.transform.SetParent(claimTextGroup.transform, false);
        dailyClaimHeadlineText = headlineObj.AddComponent<TextMeshProUGUI>();
        StyleBoldTMP(dailyClaimHeadlineText, 34f, new Color(0.059f, 0.090f, 0.165f));
        dailyClaimHeadlineText.alignment = TextAlignmentOptions.MidlineLeft;
        dailyClaimHeadlineText.overflowMode = TextOverflowModes.Ellipsis;
        dailyClaimHeadlineText.text = "Today's Reward";
        RectTransform headlineRect = dailyClaimHeadlineText.rectTransform;
        headlineRect.anchorMin = new Vector2(0f, 0.5f);
        headlineRect.anchorMax = new Vector2(1f, 0.5f);
        headlineRect.pivot = new Vector2(0.5f, 0.5f);
        headlineRect.anchoredPosition = new Vector2(0f, 6f);
        headlineRect.sizeDelta = new Vector2(0f, 46f);

        GameObject subtextObj = new GameObject("ClaimSubtext", typeof(RectTransform));
        subtextObj.transform.SetParent(claimTextGroup.transform, false);
        dailyClaimSubtext = subtextObj.AddComponent<TextMeshProUGUI>();
        StyleBoldTMP(dailyClaimSubtext, 24f, new Color(0.278f, 0.333f, 0.412f));
        dailyClaimSubtext.fontStyle = FontStyles.Normal;
        dailyClaimSubtext.alignment = TextAlignmentOptions.MidlineLeft;
        dailyClaimSubtext.textWrappingMode = TextWrappingModes.Normal;
        dailyClaimSubtext.text = "Tap claim to open your daily gift";
        RectTransform subtextRect = dailyClaimSubtext.rectTransform;
        subtextRect.anchorMin = new Vector2(0f, 0.5f);
        subtextRect.anchorMax = new Vector2(1f, 0.5f);
        subtextRect.pivot = new Vector2(0.5f, 0.5f);
        subtextRect.anchoredPosition = new Vector2(0f, -46f);
        subtextRect.sizeDelta = new Vector2(0f, 54f);

        GameObject claimBtnObj = new GameObject(
            "ClaimDailyRewardBtn", typeof(RectTransform), typeof(Button), typeof(Image), typeof(Shadow));
        claimBtnObj.transform.SetParent(claimCard.transform, false);
        dailyClaimButton = claimBtnObj.GetComponent<Button>();
        dailyClaimButtonImage = claimBtnObj.GetComponent<Image>();
        ApplyPillStyle(dailyClaimButtonImage, dailyBlueGradientBtnSprite, 96f);
        dailyClaimButtonImage.color = Color.white;
        Shadow claimBtnShadow = claimBtnObj.GetComponent<Shadow>();
        claimBtnShadow.effectColor = new Color(0.114f, 0.435f, 0.949f, 0.35f);
        claimBtnShadow.effectDistance = new Vector2(0f, -8f);
        RectTransform claimBtnRect = claimBtnObj.GetComponent<RectTransform>();
        claimBtnRect.anchorMin = new Vector2(1f, 0.5f);
        claimBtnRect.anchorMax = new Vector2(1f, 0.5f);
        claimBtnRect.pivot = new Vector2(1f, 0.5f);
        claimBtnRect.anchoredPosition = new Vector2(-32f, 0f);
        claimBtnRect.sizeDelta = new Vector2(230f, 96f);

        GameObject claimBtnTxtObj = new GameObject("Label", typeof(RectTransform));
        claimBtnTxtObj.transform.SetParent(claimBtnObj.transform, false);
        dailyClaimButtonLabel = claimBtnTxtObj.AddComponent<TextMeshProUGUI>();
        StyleBoldTMP(dailyClaimButtonLabel, 30f, Color.white);
        dailyClaimButtonLabel.text = "Claim";
        RectTransform claimBtnTxtRect = dailyClaimButtonLabel.rectTransform;
        claimBtnTxtRect.anchorMin = Vector2.zero;
        claimBtnTxtRect.anchorMax = Vector2.one;
        claimBtnTxtRect.offsetMin = Vector2.zero;
        claimBtnTxtRect.offsetMax = Vector2.zero;
        dailyClaimButton.onClick.AddListener(OnDailyClaimPressed);

        // Keep existing 3-tab bottom navigation bar (Home, Daily, Profile)
        dailyNavItemsTransform = BuildThreeTabBottomNavigation(
            dailyRewardsScreenObj.transform, "DailyBottomNavigation", "DailyNavItems", "DailyTab");

        BuildDailySaturdayChoiceModal(canvasTr);
        BuildDailyRewardRevealedModal(canvasTr);

        dailyRewardsScreenObj.transform.SetAsLastSibling();
        dailyRewardsScreenObj.SetActive(false);
    }

    void BuildDailySaturdayChoiceModal(Transform canvasTr)
    {
        Transform existing = canvasTr.Find("DailySaturdayChoiceModal");
        if (existing != null) Destroy(existing.gameObject);

        dailySaturdayModalObj = new GameObject(
            "DailySaturdayChoiceModal", typeof(RectTransform), typeof(Image));
        dailySaturdayModalObj.transform.SetParent(canvasTr, false);
        EnsureRedSunburstBackdrop(dailySaturdayModalObj);

        GameObject card = new GameObject(
            "SaturdayChoiceCard", typeof(RectTransform), typeof(Image), typeof(Shadow));
        card.transform.SetParent(dailySaturdayModalObj.transform, false);
        Image cardImage = card.GetComponent<Image>();
        ApplyRoundedRectStyle(cardImage, uiRoundedRectSprite, 1.15f);
        cardImage.color = Color.white;
        Shadow shadow = card.GetComponent<Shadow>();
        shadow.effectColor = new Color(0.06f, 0.12f, 0.25f, 0.18f);
        shadow.effectDistance = new Vector2(0f, -12f);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.anchoredPosition = Vector2.zero;
        cardRect.sizeDelta = new Vector2(860f, 640f);

        CreateModalCloseButton(card.transform, () => dailySaturdayModalObj.SetActive(false));

        GameObject badgePill = new GameObject(
            "SaturdayBadgePill", typeof(RectTransform), typeof(Image));
        badgePill.transform.SetParent(card.transform, false);
        Image badgeImg = badgePill.GetComponent<Image>();
        ApplyPillStyle(badgeImg, uiPillSprite, 46f);
        badgeImg.color = new Color(0.937f, 0.965f, 1f);
        RectTransform badgeRect = badgePill.GetComponent<RectTransform>();
        badgeRect.anchorMin = new Vector2(0.5f, 0.5f);
        badgeRect.anchorMax = new Vector2(0.5f, 0.5f);
        badgeRect.anchoredPosition = new Vector2(0f, 232f);
        badgeRect.sizeDelta = new Vector2(270f, 46f);
        TextMeshProUGUI badgeText = CreateHomeText(
            badgePill.transform, "BadgeText", "SATURDAY BONUS", 21f,
            new Color(0.145f, 0.388f, 0.922f), Vector2.zero, new Vector2(250f, 42f));
        badgeText.fontStyle = FontStyles.Bold;

        GameObject titleObj = new GameObject("SaturdayTitle", typeof(RectTransform));
        titleObj.transform.SetParent(card.transform, false);
        TextMeshProUGUI titleText = titleObj.AddComponent<TextMeshProUGUI>();
        StyleBoldTMP(titleText, 38f, new Color(0.059f, 0.090f, 0.165f));
        titleText.text = "Saturday Bonus!\nPick Your Free Booster";
        titleText.textWrappingMode = TextWrappingModes.Normal;
        RectTransform titleRect = titleText.rectTransform;
        titleRect.anchorMin = new Vector2(0.5f, 0.5f);
        titleRect.anchorMax = new Vector2(0.5f, 0.5f);
        titleRect.anchoredPosition = new Vector2(0f, 140f);
        titleRect.sizeDelta = new Vector2(760f, 108f);

        TextMeshProUGUI subText = CreateHomeText(
            card.transform, "SaturdaySubtitle", "Choose one booster to unlock for gameplay.",
            24f, new Color(0.392f, 0.455f, 0.545f), new Vector2(0f, 60f), new Vector2(760f, 40f));
        subText.fontStyle = FontStyles.Normal;

        Sprite gridChoiceSprite = gridGuideIconSprite != null ? gridGuideIconSprite : gridGuideButtonSprite;
        CreateSaturdayBoosterOption(
            card.transform, "SaturdayPickEraserBtn", new Vector2(-198f, -112f),
            eraserIconSprite, new Color(0.996f, 0.949f, 0.949f), "+1 Eraser",
            () =>
            {
                dailySaturdayModalObj.SetActive(false);
                GrantDailyReward(false);
            });
        CreateSaturdayBoosterOption(
            card.transform, "SaturdayPickGridBtn", new Vector2(198f, -112f),
            gridChoiceSprite, new Color(0.937f, 0.965f, 1f), "+1 Grid Guide",
            () =>
            {
                dailySaturdayModalObj.SetActive(false);
                GrantDailyReward(true);
            });

        dailySaturdayModalObj.SetActive(false);
    }

    void CreateSaturdayBoosterOption(
        Transform parent,
        string name,
        Vector2 anchoredPos,
        Sprite iconSprite,
        Color circleTint,
        string titleLabel,
        System.Action onClick)
    {
        GameObject option = new GameObject(
            name, typeof(RectTransform), typeof(Button), typeof(Image), typeof(Shadow));
        option.transform.SetParent(parent, false);
        Image bg = option.GetComponent<Image>();
        ApplyRoundedRectStyle(bg, dailyFutureCellSprite, 1.5f);
        bg.color = Color.white;
        Shadow shadow = option.GetComponent<Shadow>();
        shadow.effectColor = new Color(0.06f, 0.12f, 0.25f, 0.08f);
        shadow.effectDistance = new Vector2(0f, -6f);
        RectTransform optionRect = option.GetComponent<RectTransform>();
        optionRect.anchorMin = new Vector2(0.5f, 0.5f);
        optionRect.anchorMax = new Vector2(0.5f, 0.5f);
        optionRect.anchoredPosition = anchoredPos;
        optionRect.sizeDelta = new Vector2(360f, 260f);

        GameObject iconPlate = new GameObject("IconPlate", typeof(RectTransform), typeof(Image));
        iconPlate.transform.SetParent(option.transform, false);
        Image plateImg = iconPlate.GetComponent<Image>();
        ApplyCircleStyle(plateImg);
        plateImg.color = circleTint;
        plateImg.raycastTarget = false;
        RectTransform plateRect = iconPlate.GetComponent<RectTransform>();
        plateRect.anchorMin = new Vector2(0.5f, 0.5f);
        plateRect.anchorMax = new Vector2(0.5f, 0.5f);
        plateRect.anchoredPosition = new Vector2(0f, 44f);
        plateRect.sizeDelta = new Vector2(116f, 116f);

        GameObject iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        iconObj.transform.SetParent(iconPlate.transform, false);
        Image iconImg = iconObj.GetComponent<Image>();
        iconImg.sprite = iconSprite;
        iconImg.color = Color.white;
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;
        RectTransform iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = Vector2.zero;
        iconRect.sizeDelta = new Vector2(82f, 82f);

        CreateHomeText(
            option.transform, "Title", titleLabel, 30f,
            new Color(0.059f, 0.090f, 0.165f), new Vector2(0f, -52f), new Vector2(330f, 44f))
            .fontStyle = FontStyles.Bold;

        GameObject ctaPill = new GameObject("PickPill", typeof(RectTransform), typeof(Image));
        ctaPill.transform.SetParent(option.transform, false);
        Image ctaImg = ctaPill.GetComponent<Image>();
        ApplyPillStyle(ctaImg, uiPillSprite, 38f);
        ctaImg.color = new Color(0.937f, 0.965f, 1f);
        ctaImg.raycastTarget = false;
        RectTransform ctaRect = ctaPill.GetComponent<RectTransform>();
        ctaRect.anchorMin = new Vector2(0.5f, 0.5f);
        ctaRect.anchorMax = new Vector2(0.5f, 0.5f);
        ctaRect.anchoredPosition = new Vector2(0f, -98f);
        ctaRect.sizeDelta = new Vector2(200f, 38f);
        CreateHomeText(
            ctaPill.transform, "PickText", "Tap to Claim", 20f,
            new Color(0.145f, 0.388f, 0.922f), Vector2.zero, new Vector2(190f, 34f))
            .fontStyle = FontStyles.Bold;

        option.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());
    }

    void BuildDailyRewardRevealedModal(Transform canvasTr)
    {
        Transform existing = canvasTr.Find("DailyRewardRevealedModal");
        if (existing != null) Destroy(existing.gameObject);

        dailyRewardRevealedModalObj = new GameObject(
            "DailyRewardRevealedModal", typeof(RectTransform), typeof(Image));
        dailyRewardRevealedModalObj.transform.SetParent(canvasTr, false);
        EnsureRedSunburstBackdrop(dailyRewardRevealedModalObj);

        GameObject card = new GameObject(
            "RewardRevealedCard", typeof(RectTransform), typeof(Image), typeof(Shadow));
        card.transform.SetParent(dailyRewardRevealedModalObj.transform, false);
        Image cardImage = card.GetComponent<Image>();
        ApplyRoundedRectStyle(cardImage, uiRoundedRectSprite, 1.15f);
        cardImage.color = Color.white;
        Shadow shadow = card.GetComponent<Shadow>();
        shadow.effectColor = new Color(0.06f, 0.12f, 0.25f, 0.18f);
        shadow.effectDistance = new Vector2(0f, -12f);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.anchoredPosition = Vector2.zero;
        cardRect.sizeDelta = new Vector2(820f, 680f);

        GameObject iconBox = new GameObject(
            "RewardIconBox", typeof(RectTransform), typeof(Image));
        iconBox.transform.SetParent(card.transform, false);
        dailyRewardModalIconBoxImage = iconBox.GetComponent<Image>();
        ApplyRoundedRectStyle(dailyRewardModalIconBoxImage, uiRoundedRectSprite, 1.8f);
        dailyRewardModalIconBoxImage.color = new Color(0.996f, 0.953f, 0.780f);
        RectTransform iconBoxRect = iconBox.GetComponent<RectTransform>();
        iconBoxRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconBoxRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconBoxRect.anchoredPosition = new Vector2(0f, 168f);
        iconBoxRect.sizeDelta = new Vector2(160f, 160f);

        GameObject iconObj = new GameObject("RewardSprite", typeof(RectTransform), typeof(Image));
        iconObj.transform.SetParent(iconBox.transform, false);
        dailyRewardModalIconImage = iconObj.GetComponent<Image>();
        dailyRewardModalIconImage.sprite = goldCoinSprite;
        dailyRewardModalIconImage.color = Color.white;
        dailyRewardModalIconImage.preserveAspect = true;
        dailyRewardModalIconImage.raycastTarget = false;
        RectTransform iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = Vector2.zero;
        iconRect.sizeDelta = new Vector2(104f, 104f);

        GameObject pillObj = new GameObject("ClaimedPill", typeof(RectTransform), typeof(Image));
        pillObj.transform.SetParent(card.transform, false);
        Image pillImg = pillObj.GetComponent<Image>();
        ApplyPillStyle(pillImg, uiPillSprite, 48f);
        pillImg.color = new Color(0.937f, 0.965f, 1f);
        RectTransform pillRect = pillObj.GetComponent<RectTransform>();
        pillRect.anchorMin = new Vector2(0.5f, 0.5f);
        pillRect.anchorMax = new Vector2(0.5f, 0.5f);
        pillRect.anchoredPosition = new Vector2(0f, 40f);
        pillRect.sizeDelta = new Vector2(360f, 48f);
        CreateHomeText(
            pillObj.transform, "PillText", "DAILY REWARD CLAIMED", 22f,
            new Color(0.145f, 0.388f, 0.922f), Vector2.zero, new Vector2(340f, 42f))
            .fontStyle = FontStyles.Bold;

        dailyRewardModalTitleText = CreateHomeText(
            card.transform, "RewardTitle", "+100 Coins", 54f,
            new Color(0.059f, 0.090f, 0.165f), new Vector2(0f, -34f), new Vector2(720f, 74f));
        dailyRewardModalTitleText.fontStyle = FontStyles.Bold;

        GameObject subObj = new GameObject("RewardSubtitle", typeof(RectTransform));
        subObj.transform.SetParent(card.transform, false);
        dailyRewardModalSubtitleText = subObj.AddComponent<TextMeshProUGUI>();
        StyleBoldTMP(dailyRewardModalSubtitleText, 26f, new Color(0.392f, 0.455f, 0.545f));
        dailyRewardModalSubtitleText.fontStyle = FontStyles.Normal;
        dailyRewardModalSubtitleText.textWrappingMode = TextWrappingModes.Normal;
        RectTransform subRect = dailyRewardModalSubtitleText.rectTransform;
        subRect.anchorMin = new Vector2(0.5f, 0.5f);
        subRect.anchorMax = new Vector2(0.5f, 0.5f);
        subRect.anchoredPosition = new Vector2(0f, -108f);
        subRect.sizeDelta = new Vector2(720f, 92f);

        GameObject awesomeBtnObj = new GameObject(
            "AwesomeBtn", typeof(RectTransform), typeof(Button), typeof(Image), typeof(Shadow));
        awesomeBtnObj.transform.SetParent(card.transform, false);
        Image awesomeBg = awesomeBtnObj.GetComponent<Image>();
        ApplyPillStyle(awesomeBg, dailyAwesomeBtnSprite, 112f);
        awesomeBg.color = Color.white;
        Shadow awesomeShadow = awesomeBtnObj.GetComponent<Shadow>();
        awesomeShadow.effectColor = new Color(0.114f, 0.435f, 0.949f, 0.35f);
        awesomeShadow.effectDistance = new Vector2(0f, -8f);
        RectTransform awesomeRect = awesomeBtnObj.GetComponent<RectTransform>();
        awesomeRect.anchorMin = new Vector2(0.5f, 0.5f);
        awesomeRect.anchorMax = new Vector2(0.5f, 0.5f);
        awesomeRect.anchoredPosition = new Vector2(0f, -232f);
        awesomeRect.sizeDelta = new Vector2(700f, 112f);

        CreateHomeText(
            awesomeBtnObj.transform, "AwesomeText", "Awesome!", 34f,
            Color.white, Vector2.zero, new Vector2(660f, 80f))
            .fontStyle = FontStyles.Bold;
        awesomeBtnObj.GetComponent<Button>().onClick.AddListener(() =>
        {
            dailyRewardRevealedModalObj.SetActive(false);
        });

        dailyRewardRevealedModalObj.SetActive(false);
    }

    void OpenDailyRewardsScreen()
    {
        StopBoardIntroIfRunning();
        HideAllTutorialOverlaysImmediate();
        HideLevel2TooltipImmediate();
        PurgeOrphanedBoardCircles();
        isPaused = true;
        if (homeScreenObj != null) homeScreenObj.SetActive(false);
        if (challengesScreenObj != null) challengesScreenObj.SetActive(false);
        if (profileScreenObj != null) profileScreenObj.SetActive(false);
        if (freeGiftPanelObj != null) freeGiftPanelObj.SetActive(false);
        if (getFreeCoinsModalObj != null) getFreeCoinsModalObj.SetActive(false);
        if (dailySaturdayModalObj != null) dailySaturdayModalObj.SetActive(false);
        if (dailyRewardRevealedModalObj != null) dailyRewardRevealedModalObj.SetActive(false);
        if (dailyRewardsScreenObj != null)
        {
            UpdateCoinAndHintUI();
            RefreshDailyRewardsScreen();
            SetHomeNavigationActive(dailyNavItemsTransform, "DailyTab");
            dailyRewardsScreenObj.SetActive(true);
            dailyRewardsScreenObj.transform.SetAsLastSibling();
        }
    }

    void BuildProfileScreen(Transform canvasTr)
    {
        Transform existing = canvasTr.Find("ProfileScreen");
        if (existing != null) Destroy(existing.gameObject);

        profileScreenObj = new GameObject(
            "ProfileScreen", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        profileScreenObj.transform.SetParent(canvasTr, false);
        Image screenBg = profileScreenObj.GetComponent<Image>();
        screenBg.color = new Color(0.973f, 0.980f, 0.988f); // #F8FAFC
        screenBg.raycastTarget = true;
        RectTransform screenRect = profileScreenObj.GetComponent<RectTransform>();
        screenRect.anchorMin = Vector2.zero;
        screenRect.anchorMax = Vector2.one;
        screenRect.sizeDelta = Vector2.zero;

        // Subtle background snake watermark
        GameObject watermarkObj = new GameObject(
            "ProfileSnakeWatermark", typeof(RectTransform), typeof(Image));
        watermarkObj.transform.SetParent(profileScreenObj.transform, false);
        Image watermarkImg = watermarkObj.GetComponent<Image>();
        watermarkImg.sprite = snakeCountIconSprite;
        watermarkImg.color = new Color(0.059f, 0.090f, 0.165f, 0.03f);
        watermarkImg.preserveAspect = true;
        watermarkImg.raycastTarget = false;
        RectTransform watermarkRect = watermarkObj.GetComponent<RectTransform>();
        watermarkRect.anchorMin = new Vector2(1f, 0f);
        watermarkRect.anchorMax = new Vector2(1f, 0f);
        watermarkRect.pivot = new Vector2(1f, 0f);
        watermarkRect.anchoredPosition = new Vector2(40f, 200f);
        watermarkRect.sizeDelta = new Vector2(420f, 420f);

        // Top White Header (height = 130px)
        GameObject topHeader = new GameObject(
            "ProfileTopHeader", typeof(RectTransform), typeof(Image));
        topHeader.transform.SetParent(profileScreenObj.transform, false);
        topHeader.GetComponent<Image>().color = Color.white;
        RectTransform headerRect = topHeader.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.anchoredPosition = Vector2.zero;
        headerRect.sizeDelta = new Vector2(0f, 130f);

        GameObject headerDivider = new GameObject(
            "HeaderBottomDivider", typeof(RectTransform), typeof(Image));
        headerDivider.transform.SetParent(topHeader.transform, false);
        Image headerDivImg = headerDivider.GetComponent<Image>();
        headerDivImg.color = new Color(0.945f, 0.961f, 0.976f); // #F1F5F9
        headerDivImg.raycastTarget = false;
        RectTransform headerDivRt = headerDivider.GetComponent<RectTransform>();
        headerDivRt.anchorMin = new Vector2(0f, 0f);
        headerDivRt.anchorMax = new Vector2(1f, 0f);
        headerDivRt.pivot = new Vector2(0.5f, 0f);
        headerDivRt.sizeDelta = new Vector2(0f, 2f);

        TextMeshProUGUI meTitle = CreateHomeText(
            topHeader.transform, "MeHeaderTitle", "Me", 44f,
            new Color(0.118f, 0.161f, 0.231f), Vector2.zero, new Vector2(360f, 70f)); // #1E293B
        meTitle.fontStyle = FontStyles.Bold;

        GameObject headerCoinPill = new GameObject(
            "ProfileCoinPill", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Shadow));
        headerCoinPill.transform.SetParent(topHeader.transform, false);
        Image coinPillImg = headerCoinPill.GetComponent<Image>();
        ApplyPillStyle(coinPillImg, uiPillSprite, 74f);
        coinPillImg.color = Color.white;
        Outline coinPillOutline = headerCoinPill.GetComponent<Outline>();
        coinPillOutline.effectColor = new Color(0.886f, 0.910f, 0.941f, 0.75f);
        coinPillOutline.effectDistance = new Vector2(1.5f, -1.5f);
        Shadow coinPillShadow = headerCoinPill.GetComponent<Shadow>();
        coinPillShadow.effectColor = new Color(0.06f, 0.12f, 0.25f, 0.08f);
        coinPillShadow.effectDistance = new Vector2(0f, -6f);
        RectTransform coinPillRt = headerCoinPill.GetComponent<RectTransform>();
        coinPillRt.anchorMin = new Vector2(1f, 0.5f);
        coinPillRt.anchorMax = new Vector2(1f, 0.5f);
        coinPillRt.pivot = new Vector2(1f, 0.5f);
        coinPillRt.anchoredPosition = new Vector2(-40f, 0f);
        coinPillRt.sizeDelta = new Vector2(226f, 74f);

        GameObject coinIconObj = new GameObject("CoinIcon", typeof(RectTransform), typeof(Image));
        coinIconObj.transform.SetParent(headerCoinPill.transform, false);
        Image coinIconImg = coinIconObj.GetComponent<Image>();
        coinIconImg.sprite = goldCoinSprite;
        coinIconImg.color = Color.white;
        coinIconImg.preserveAspect = true;
        coinIconImg.raycastTarget = false;
        RectTransform coinIconRt = coinIconObj.GetComponent<RectTransform>();
        coinIconRt.anchorMin = new Vector2(0f, 0.5f);
        coinIconRt.anchorMax = new Vector2(0f, 0.5f);
        coinIconRt.pivot = new Vector2(0.5f, 0.5f);
        coinIconRt.anchoredPosition = new Vector2(40f, 0f);
        coinIconRt.sizeDelta = new Vector2(44f, 44f);

        GameObject coinTxtObj = new GameObject("CoinBalance", typeof(RectTransform));
        coinTxtObj.transform.SetParent(headerCoinPill.transform, false);
        profileCoinText = coinTxtObj.AddComponent<TextMeshProUGUI>();
        profileCoinText.text = playerCoins.ToString();
        StyleBoldTMP(profileCoinText, 32f, new Color(0.118f, 0.161f, 0.231f));
        profileCoinText.alignment = TextAlignmentOptions.MidlineLeft;
        profileCoinText.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform coinTxtRt = coinTxtObj.GetComponent<RectTransform>();
        coinTxtRt.anchorMin = Vector2.zero;
        coinTxtRt.anchorMax = Vector2.one;
        coinTxtRt.offsetMin = new Vector2(74f, 0f);
        coinTxtRt.offsetMax = new Vector2(-18f, 0f);

        // Balanced VerticalLayoutGroup filling header-to-bottom-nav space cleanly
        GameObject bodyObj = new GameObject(
            "ProfileBodyContent", typeof(RectTransform), typeof(VerticalLayoutGroup));
        bodyObj.transform.SetParent(profileScreenObj.transform, false);
        RectTransform bodyRt = bodyObj.GetComponent<RectTransform>();
        bodyRt.anchorMin = Vector2.zero;
        bodyRt.anchorMax = Vector2.one;
        bodyRt.offsetMin = new Vector2(40f, 172f);
        bodyRt.offsetMax = new Vector2(-40f, -148f);
        profileBodyRect = bodyRt;

        VerticalLayoutGroup bodyLayout = bodyObj.GetComponent<VerticalLayoutGroup>();
        bodyLayout.padding = new RectOffset(0, 0, 0, 0);
        bodyLayout.spacing = 28f;
        bodyLayout.childAlignment = TextAnchor.UpperCenter;
        bodyLayout.childControlWidth = true;
        bodyLayout.childControlHeight = true;
        bodyLayout.childForceExpandWidth = true;
        bodyLayout.childForceExpandHeight = false;

        // Blue Gradient Profile Summary Card (preferredHeight = 230px, flexibleHeight = 0f)
        GameObject summaryCard = new GameObject(
            "ProfileSummaryCard", typeof(RectTransform), typeof(Image), typeof(Shadow), typeof(LayoutElement));
        summaryCard.transform.SetParent(bodyObj.transform, false);
        Image summaryBg = summaryCard.GetComponent<Image>();
        ApplyRoundedRectStyle(summaryBg, profileSummaryGradientSprite, 1.15f);
        summaryBg.color = Color.white;
        summaryBg.raycastTarget = false;
        Shadow summarySh = summaryCard.GetComponent<Shadow>();
        summarySh.effectColor = new Color(0.114f, 0.435f, 0.949f, 0.28f);
        summarySh.effectDistance = new Vector2(0f, -10f);
        LayoutElement summaryLe = summaryCard.GetComponent<LayoutElement>();
        summaryLe.minHeight = 215f;
        summaryLe.preferredHeight = 230f;
        summaryLe.flexibleHeight = 0f;

        Sprite glassAvatarBox = CreateRoundedBoxSprite(
            256, 256, 44f, new Color(1f, 1f, 1f, 0.22f), new Color(1f, 1f, 1f, 0.22f),
            new Color(1f, 1f, 1f, 0.34f), 3f, false);
        GameObject avatarBox = new GameObject("AvatarBox", typeof(RectTransform), typeof(Image));
        avatarBox.transform.SetParent(summaryCard.transform, false);
        Image avatarBoxImg = avatarBox.GetComponent<Image>();
        ApplyRoundedRectStyle(avatarBoxImg, glassAvatarBox, 1.8f);
        avatarBoxImg.color = Color.white;
        avatarBoxImg.raycastTarget = false;
        RectTransform avatarRt = avatarBox.GetComponent<RectTransform>();
        avatarRt.anchorMin = new Vector2(0f, 0.5f);
        avatarRt.anchorMax = new Vector2(0f, 0.5f);
        avatarRt.pivot = new Vector2(0f, 0.5f);
        avatarRt.anchoredPosition = new Vector2(36f, 0f);
        avatarRt.sizeDelta = new Vector2(124f, 124f);

        GameObject avatarIconObj = new GameObject("UserAvatarIcon", typeof(RectTransform), typeof(Image));
        avatarIconObj.transform.SetParent(avatarBox.transform, false);
        Image avatarIconImg = avatarIconObj.GetComponent<Image>();
        avatarIconImg.sprite = userIconSprite != null
            ? userIconSprite
            : GetOrCreateUiIconSprite(UiIcon.User, false);
        avatarIconImg.color = Color.white;
        avatarIconImg.preserveAspect = true;
        avatarIconImg.raycastTarget = false;
        avatarIconObj.GetComponent<RectTransform>().sizeDelta = new Vector2(88f, 88f);

        GameObject nameObj = new GameObject("ProfileName", typeof(RectTransform));
        nameObj.transform.SetParent(summaryCard.transform, false);
        TextMeshProUGUI nameTmp = nameObj.AddComponent<TextMeshProUGUI>();
        nameTmp.text = "ME";
        StyleBoldTMP(nameTmp, 44f, Color.white);
        nameTmp.alignment = TextAlignmentOptions.MidlineLeft;
        nameTmp.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform nameRt = nameObj.GetComponent<RectTransform>();
        nameRt.anchorMin = new Vector2(0f, 0.5f);
        nameRt.anchorMax = new Vector2(1f, 0.5f);
        nameRt.pivot = new Vector2(0.5f, 0.5f);
        nameRt.offsetMin = new Vector2(186f, -2f);
        nameRt.offsetMax = new Vector2(-280f, 60f);

        GameObject subObj = new GameObject("ProfileSubtitle", typeof(RectTransform));
        subObj.transform.SetParent(summaryCard.transform, false);
        profileSubtitleText = subObj.AddComponent<TextMeshProUGUI>();
        profileSubtitleText.text = "Level 1 - 0 Day Streak";
        StyleBoldTMP(profileSubtitleText, 28f, new Color(0.859f, 0.918f, 0.996f)); // #DBEAFE
        profileSubtitleText.fontStyle = FontStyles.Normal;
        profileSubtitleText.alignment = TextAlignmentOptions.MidlineLeft;
        profileSubtitleText.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform subRt = subObj.GetComponent<RectTransform>();
        subRt.anchorMin = new Vector2(0f, 0.5f);
        subRt.anchorMax = new Vector2(1f, 0.5f);
        subRt.pivot = new Vector2(0.5f, 0.5f);
        subRt.offsetMin = new Vector2(186f, -58f);
        subRt.offsetMax = new Vector2(-280f, -4f);

        GameObject clearedPill = new GameObject(
            "ClearedPill", typeof(RectTransform), typeof(Image));
        clearedPill.transform.SetParent(summaryCard.transform, false);
        Image clearedBg = clearedPill.GetComponent<Image>();
        ApplyPillStyle(clearedBg, uiPillSprite, 68f);
        clearedBg.color = new Color(1f, 1f, 1f, 0.22f);
        clearedBg.raycastTarget = false;
        RectTransform clearedRt = clearedPill.GetComponent<RectTransform>();
        clearedRt.anchorMin = new Vector2(1f, 0.5f);
        clearedRt.anchorMax = new Vector2(1f, 0.5f);
        clearedRt.pivot = new Vector2(1f, 0.5f);
        clearedRt.anchoredPosition = new Vector2(-32f, 0f);
        clearedRt.sizeDelta = new Vector2(236f, 68f);

        GameObject clearedTxtObj = new GameObject("ClearedText", typeof(RectTransform));
        clearedTxtObj.transform.SetParent(clearedPill.transform, false);
        profileClearedText = clearedTxtObj.AddComponent<TextMeshProUGUI>();
        profileClearedText.text = "0 Cleared";
        StyleBoldTMP(profileClearedText, 26f, Color.white);
        profileClearedText.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform ctRt = clearedTxtObj.GetComponent<RectTransform>();
        ctRt.anchorMin = Vector2.zero;
        ctRt.anchorMax = Vector2.one;
        ctRt.sizeDelta = Vector2.zero;

        // Group 1 Card: Settings (1 row)
        GameObject group1 = CreateProfileMenuGroupCard(bodyObj.transform, "ProfileGroup1", 148f, 1f);
        CreateProfileMenuRow(
            group1.transform, "Row_Settings", 0, "Settings",
            new Color(0.231f, 0.510f, 0.965f), // #3B82F6
            uiRoundedRectSprite,
            settingsAssetSprite != null ? settingsAssetSprite : gearIconSprite,
            settingsAssetSprite != null,
            false,
            OpenSettingsModal);

        // Group 2 Card: Help, About Game, Privacy Policy, Terms of Service (4 rows)
        GameObject group2 = CreateProfileMenuGroupCard(bodyObj.transform, "ProfileGroup2", 576f, 4f);
        CreateProfileMenuRow(
            group2.transform, "Row_Help", 0, "Help",
            new Color(0.063f, 0.725f, 0.506f), // #10B981
            uiRoundedRectSprite, profileHelpIconSprite, false, true,
            OpenHelpCenterModal);
        CreateProfileMenuRow(
            group2.transform, "Row_About", 1, "About Game",
            new Color(0.055f, 0.647f, 0.914f), // #0EA5E9
            uiRoundedRectSprite, profileAboutIconSprite, false, true,
            OpenAboutGameModal);
        CreateProfileMenuRow(
            group2.transform, "Row_Privacy", 2, "Privacy Policy",
            new Color(0.388f, 0.400f, 0.945f), // #6366F1
            uiRoundedRectSprite, GetOrCreateUiIconSprite(UiIcon.Shield, false), false, true,
            () => OpenProfileInfoModal(
                "Privacy Policy",
                "We respect your privacy. Game progress, coin balances, and settings are stored securely on your device.\n\n" +
                "Rewarded video ads are served through standard ad partners in compliance with global privacy regulations."));
        CreateProfileMenuRow(
            group2.transform, "Row_Terms", 3, "Terms of Service",
            new Color(0.545f, 0.361f, 0.965f), // #8B5CF6
            uiRoundedRectSprite, profileTermsIconSprite, false, false,
            () => OpenProfileInfoModal(
                "Terms of Service",
                "By playing Snake Puzzle, you agree to use the app for personal, non-commercial entertainment.\n\n" +
                "In-game coins and boosters have no real-world monetary value and cannot be transferred."));

        // Group 3 Card: Rate Us, Write Us (2 rows)
        GameObject group3 = CreateProfileMenuGroupCard(bodyObj.transform, "ProfileGroup3", 288f, 2f);
        CreateProfileMenuRow(
            group3.transform, "Row_RateUs", 0, "Rate Us",
            new Color(0.984f, 0.749f, 0.141f), // #FBBF24
            uiRoundedRectSprite, winStarSprite, false, true,
            OpenProfileRateModal);
        CreateProfileMenuRow(
            group3.transform, "Row_WriteUs", 1, "Write Us",
            new Color(0.957f, 0.247f, 0.369f), // #F43F5E
            uiRoundedRectSprite, profileMailIconSprite, false, false,
            OpenProfileWriteModal);

        // Footer Version Label centered right above bottom nav bar
        GameObject footerObj = new GameObject(
            "ProfileFooterVersion", typeof(RectTransform), typeof(LayoutElement));
        footerObj.transform.SetParent(bodyObj.transform, false);
        TextMeshProUGUI footerTmp = footerObj.AddComponent<TextMeshProUGUI>();
        footerTmp.text = "Snake Puzzle - v1.0.0";
        StyleBoldTMP(footerTmp, 24f, new Color(0.580f, 0.639f, 0.722f)); // #94A3B8
        footerTmp.fontStyle = FontStyles.Normal;
        footerTmp.alignment = TextAlignmentOptions.Center;
        LayoutElement footerLe = footerObj.GetComponent<LayoutElement>();
        footerLe.minHeight = 48f;
        footerLe.preferredHeight = 64f;
        footerLe.flexibleHeight = 0f;

        // Keep existing 3-tab bottom bar (Home, Daily, Profile)
        profileNavItemsTransform = BuildThreeTabBottomNavigation(
            profileScreenObj.transform, "ProfileBottomNavigation", "ProfileNavItems", "ProfileTab");

        BuildProfileModals(profileScreenObj.transform);

        profileScreenObj.SetActive(false);
    }

    GameObject CreateProfileMenuGroupCard(
        Transform parent,
        string name,
        float preferredHeight,
        float flexibleHeight)
    {
        GameObject card = new GameObject(
            name, typeof(RectTransform), typeof(Image), typeof(Shadow), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        card.transform.SetParent(parent, false);
        Image bg = card.GetComponent<Image>();
        ApplyRoundedRectStyle(bg, profileGroupCardSprite, 1.15f);
        bg.color = Color.white;
        Shadow sh = card.GetComponent<Shadow>();
        sh.effectColor = new Color(0.06f, 0.12f, 0.25f, 0.08f);
        sh.effectDistance = new Vector2(0f, -6f);

        VerticalLayoutGroup groupLayout = card.GetComponent<VerticalLayoutGroup>();
        groupLayout.padding = new RectOffset(0, 0, 0, 0);
        groupLayout.spacing = 0f;
        groupLayout.childAlignment = TextAnchor.MiddleCenter;
        groupLayout.childControlWidth = true;
        groupLayout.childControlHeight = true;
        groupLayout.childForceExpandWidth = true;
        groupLayout.childForceExpandHeight = true;

        LayoutElement le = card.GetComponent<LayoutElement>();
        le.minHeight = preferredHeight * 0.85f;
        le.preferredHeight = preferredHeight;
        le.flexibleHeight = flexibleHeight;
        return card;
    }

    void CreateProfileMenuRow(
        Transform parent,
        string name,
        int rowIndex,
        string label,
        Color badgeColor,
        Sprite badgeSprite,
        Sprite iconSprite,
        bool fullFillBadgeIcon,
        bool addDividerBelow,
        System.Action onClick)
    {
        GameObject row = new GameObject(
            name, typeof(RectTransform), typeof(Button), typeof(Image), typeof(LayoutElement));
        row.transform.SetParent(parent, false);
        Image hitBg = row.GetComponent<Image>();
        hitBg.color = new Color(1f, 1f, 1f, 0f);
        LayoutElement rowLe = row.GetComponent<LayoutElement>();
        rowLe.minHeight = 116f;
        rowLe.preferredHeight = 144f;
        rowLe.flexibleHeight = 1f;

        GameObject badgeObj = new GameObject("Badge", typeof(RectTransform), typeof(Image));
        badgeObj.transform.SetParent(row.transform, false);
        Image badgeImg = badgeObj.GetComponent<Image>();
        ApplyRoundedRectStyle(badgeImg, badgeSprite, 2.4f);
        badgeImg.color = fullFillBadgeIcon ? Color.clear : badgeColor;
        badgeImg.raycastTarget = false;
        RectTransform badgeRt = badgeObj.GetComponent<RectTransform>();
        badgeRt.anchorMin = new Vector2(0f, 0.5f);
        badgeRt.anchorMax = new Vector2(0f, 0.5f);
        badgeRt.pivot = new Vector2(0f, 0.5f);
        badgeRt.anchoredPosition = new Vector2(32f, 0f);
        badgeRt.sizeDelta = new Vector2(80f, 80f);

        GameObject iconObj = new GameObject("BadgeIcon", typeof(RectTransform), typeof(Image));
        iconObj.transform.SetParent(badgeObj.transform, false);
        Image iconImg = iconObj.GetComponent<Image>();
        iconImg.sprite = iconSprite;
        iconImg.color = Color.white;
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;
        float iconSz = fullFillBadgeIcon ? 80f : 44f;
        iconObj.GetComponent<RectTransform>().sizeDelta = new Vector2(iconSz, iconSz);

        GameObject txtObj = new GameObject("RowLabel", typeof(RectTransform));
        txtObj.transform.SetParent(row.transform, false);
        TextMeshProUGUI labelTmp = txtObj.AddComponent<TextMeshProUGUI>();
        labelTmp.text = label;
        StyleBoldTMP(labelTmp, 34f, new Color(0.118f, 0.161f, 0.231f)); // #1E293B
        labelTmp.alignment = TextAlignmentOptions.MidlineLeft;
        labelTmp.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform txtRt = txtObj.GetComponent<RectTransform>();
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = new Vector2(138f, 0f);
        txtRt.offsetMax = new Vector2(-84f, 0f);

        GameObject chevObj = new GameObject("Chevron", typeof(RectTransform), typeof(Image));
        chevObj.transform.SetParent(row.transform, false);
        Image chevImg = chevObj.GetComponent<Image>();
        chevImg.sprite = uiForwardChevronSprite;
        chevImg.color = new Color(0.580f, 0.639f, 0.722f); // #94A3B8
        chevImg.preserveAspect = true;
        chevImg.raycastTarget = false;
        RectTransform chevRt = chevObj.GetComponent<RectTransform>();
        chevRt.anchorMin = new Vector2(1f, 0.5f);
        chevRt.anchorMax = new Vector2(1f, 0.5f);
        chevRt.pivot = new Vector2(1f, 0.5f);
        chevRt.anchoredPosition = new Vector2(-34f, 0f);
        chevRt.sizeDelta = new Vector2(28f, 28f);

        if (addDividerBelow)
        {
            GameObject divObj = new GameObject("RowDivider", typeof(RectTransform), typeof(Image));
            divObj.transform.SetParent(row.transform, false);
            Image divImg = divObj.GetComponent<Image>();
            divImg.color = new Color(0.945f, 0.961f, 0.976f); // #F1F5F9
            divImg.raycastTarget = false;
            RectTransform divRt = divObj.GetComponent<RectTransform>();
            divRt.anchorMin = new Vector2(0f, 0f);
            divRt.anchorMax = new Vector2(1f, 0f);
            divRt.pivot = new Vector2(0.5f, 0f);
            divRt.offsetMin = new Vector2(28f, 0f);
            divRt.offsetMax = new Vector2(-28f, 2f);
        }

        row.GetComponent<Button>().onClick.AddListener(() =>
        {
            TriggerHaptic(false);
            onClick?.Invoke();
        });
    }

    void BuildProfileModals(Transform parent)
    {
        // 1. Shared Info Modal (Help / About / Privacy / Terms)
        profileInfoModalObj = new GameObject(
            "ProfileInfoModal", typeof(RectTransform), typeof(Image));
        profileInfoModalObj.transform.SetParent(parent, false);
        EnsureRedSunburstBackdrop(profileInfoModalObj);

        GameObject infoCard = CreateCleanWhiteModalCardWithShadow(
            profileInfoModalObj.transform, "InfoCard", new Vector2(840f, 640f));

        GameObject infoTitleObj = new GameObject("InfoTitle", typeof(RectTransform));
        infoTitleObj.transform.SetParent(infoCard.transform, false);
        profileInfoTitleText = infoTitleObj.AddComponent<TextMeshProUGUI>();
        StyleBoldTMP(profileInfoTitleText, 40f, new Color(0.059f, 0.090f, 0.165f));
        profileInfoTitleText.alignment = TextAlignmentOptions.MidlineLeft;
        RectTransform itRt = infoTitleObj.GetComponent<RectTransform>();
        itRt.anchorMin = new Vector2(0f, 1f);
        itRt.anchorMax = new Vector2(1f, 1f);
        itRt.pivot = new Vector2(0.5f, 1f);
        itRt.anchoredPosition = new Vector2(-36f, -38f);
        itRt.sizeDelta = new Vector2(-140f, 62f);

        CreateModalCloseButton(infoCard.transform, () => profileInfoModalObj.SetActive(false));

        GameObject infoBodyObj = new GameObject("InfoBody", typeof(RectTransform));
        infoBodyObj.transform.SetParent(infoCard.transform, false);
        profileInfoBodyText = infoBodyObj.AddComponent<TextMeshProUGUI>();
        StyleBoldTMP(profileInfoBodyText, 27f, new Color(0.278f, 0.333f, 0.412f)); // #475569
        profileInfoBodyText.fontStyle = FontStyles.Normal;
        profileInfoBodyText.alignment = TextAlignmentOptions.TopLeft;
        profileInfoBodyText.textWrappingMode = TextWrappingModes.Normal;
        RectTransform ibRt = infoBodyObj.GetComponent<RectTransform>();
        ibRt.anchorMin = Vector2.zero;
        ibRt.anchorMax = Vector2.one;
        ibRt.offsetMin = new Vector2(46f, 128f);
        ibRt.offsetMax = new Vector2(-46f, -124f);

        GameObject infoOkBtn = CreatePillButton(
            infoCard.transform, "InfoCloseBtn", "Got It",
            new Color(0.145f, 0.388f, 0.922f), Color.white,
            new Vector2(0f, -242f), new Vector2(740f, 92f), 32f, false);
        infoOkBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            TriggerHaptic(false);
            profileInfoModalObj.SetActive(false);
        });
        profileInfoModalObj.SetActive(false);

        // 2. Interactive 5-Star Rate Us Modal
        profileRateModalObj = new GameObject(
            "ProfileRateModal", typeof(RectTransform), typeof(Image));
        profileRateModalObj.transform.SetParent(parent, false);
        EnsureRedSunburstBackdrop(profileRateModalObj);

        GameObject rateCard = CreateCleanWhiteModalCardWithShadow(
            profileRateModalObj.transform, "RateCard", new Vector2(820f, 520f));
        CreateModalCloseButton(rateCard.transform, () => profileRateModalObj.SetActive(false));

        TextMeshProUGUI rateTitle = CreateHomeText(
            rateCard.transform, "RateTitle", "Rate Us", 42f,
            new Color(0.059f, 0.090f, 0.165f), new Vector2(0f, 182f), new Vector2(680f, 64f));
        rateTitle.fontStyle = FontStyles.Bold;

        TextMeshProUGUI ratePrompt = CreateHomeText(
            rateCard.transform, "RatePrompt",
            "Enjoying Snake Puzzle? Tap a star to rate your experience!", 26f,
            new Color(0.392f, 0.455f, 0.545f), new Vector2(0f, 108f), new Vector2(720f, 70f));
        ratePrompt.fontStyle = FontStyles.Normal;
        ratePrompt.textWrappingMode = TextWrappingModes.Normal;

        GameObject starsRow = new GameObject(
            "RateStarsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        starsRow.transform.SetParent(rateCard.transform, false);
        RectTransform starsRt = starsRow.GetComponent<RectTransform>();
        starsRt.anchorMin = new Vector2(0.5f, 0.5f);
        starsRt.anchorMax = new Vector2(0.5f, 0.5f);
        starsRt.anchoredPosition = new Vector2(0f, -6f);
        starsRt.sizeDelta = new Vector2(540f, 96f);
        HorizontalLayoutGroup starsLayout = starsRow.GetComponent<HorizontalLayoutGroup>();
        starsLayout.childAlignment = TextAnchor.MiddleCenter;
        starsLayout.spacing = 18f;
        starsLayout.childControlWidth = false;
        starsLayout.childControlHeight = false;

        for (int i = 0; i < 5; i++)
        {
            int starValue = i + 1;
            GameObject starBtn = new GameObject(
                $"RateStar_{starValue}", typeof(RectTransform), typeof(Button), typeof(Image));
            starBtn.transform.SetParent(starsRow.transform, false);
            starBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(84f, 84f);
            Image starImg = starBtn.GetComponent<Image>();
            starImg.sprite = winStarSprite;
            starImg.color = new Color(0.796f, 0.835f, 0.882f); // #CBD5E1
            starImg.preserveAspect = true;
            profileRateStarImages[i] = starImg;

            starBtn.GetComponent<Button>().onClick.AddListener(() =>
            {
                TriggerHaptic(false);
                profileSelectedRating = starValue;
                RefreshRateStarsVisual();
            });
        }

        GameObject submitRateBtn = CreatePillButton(
            rateCard.transform, "SubmitRateBtn", "Submit Rating",
            new Color(0.145f, 0.388f, 0.922f), Color.white,
            new Vector2(0f, -158f), new Vector2(700f, 102f), 32f, false);
        submitRateBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            TriggerHaptic(false);
            if (profileSelectedRating > 0)
            {
                PlayerPrefs.SetInt("Profile_UserRating", profileSelectedRating);
                PlayerPrefs.Save();
            }
            profileRateModalObj.SetActive(false);
            ShowProfileToast(profileSelectedRating > 0
                ? $"Thanks for rating {profileSelectedRating}*!"
                : "Thanks for your feedback!");
        });
        profileRateModalObj.SetActive(false);

        // 3. Write Us Modal with TMP_InputField
        profileWriteModalObj = new GameObject(
            "ProfileWriteModal", typeof(RectTransform), typeof(Image));
        profileWriteModalObj.transform.SetParent(parent, false);
        EnsureRedSunburstBackdrop(profileWriteModalObj);

        GameObject writeCard = CreateCleanWhiteModalCardWithShadow(
            profileWriteModalObj.transform, "WriteCard", new Vector2(840f, 640f));
        CreateModalCloseButton(writeCard.transform, () => profileWriteModalObj.SetActive(false));

        TextMeshProUGUI writeTitle = CreateHomeText(
            writeCard.transform, "WriteTitle", "Write Us", 42f,
            new Color(0.059f, 0.090f, 0.165f), new Vector2(0f, 240f), new Vector2(680f, 64f));
        writeTitle.fontStyle = FontStyles.Bold;

        TextMeshProUGUI writePrompt = CreateHomeText(
            writeCard.transform, "WritePrompt",
            "Have a question, bug report, or feedback? Send us a message.", 25f,
            new Color(0.392f, 0.455f, 0.545f), new Vector2(0f, 174f), new Vector2(730f, 60f));
        writePrompt.fontStyle = FontStyles.Normal;
        writePrompt.textWrappingMode = TextWrappingModes.Normal;

        Sprite inputBgSprite = CreateRoundedBoxSprite(
            256, 256, 44f,
            new Color(0.973f, 0.980f, 0.988f),
            new Color(0.973f, 0.980f, 0.988f),
            new Color(0.796f, 0.835f, 0.882f), 2f, false);
        GameObject inputObj = new GameObject(
            "FeedbackInputField", typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
        inputObj.transform.SetParent(writeCard.transform, false);
        Image inputBg = inputObj.GetComponent<Image>();
        ApplyRoundedRectStyle(inputBg, inputBgSprite, 2.0f);
        inputBg.color = Color.white;
        RectTransform inputRt = inputObj.GetComponent<RectTransform>();
        inputRt.anchorMin = new Vector2(0.5f, 0.5f);
        inputRt.anchorMax = new Vector2(0.5f, 0.5f);
        inputRt.anchoredPosition = new Vector2(0f, 2f);
        inputRt.sizeDelta = new Vector2(740f, 240f);

        GameObject textArea = new GameObject(
            "TextArea", typeof(RectTransform), typeof(RectMask2D));
        textArea.transform.SetParent(inputObj.transform, false);
        RectTransform areaRt = textArea.GetComponent<RectTransform>();
        areaRt.anchorMin = Vector2.zero;
        areaRt.anchorMax = Vector2.one;
        areaRt.offsetMin = new Vector2(24f, 18f);
        areaRt.offsetMax = new Vector2(-24f, -18f);

        GameObject phObj = new GameObject("Placeholder", typeof(RectTransform));
        phObj.transform.SetParent(textArea.transform, false);
        TextMeshProUGUI phTmp = phObj.AddComponent<TextMeshProUGUI>();
        phTmp.text = "Type your message here...";
        StyleBoldTMP(phTmp, 26f, new Color(0.580f, 0.639f, 0.722f));
        phTmp.fontStyle = FontStyles.Normal;
        phTmp.alignment = TextAlignmentOptions.TopLeft;
        phTmp.textWrappingMode = TextWrappingModes.Normal;
        RectTransform phRt = phTmp.rectTransform;
        phRt.anchorMin = Vector2.zero;
        phRt.anchorMax = Vector2.one;
        phRt.sizeDelta = Vector2.zero;

        GameObject valObj = new GameObject("Text", typeof(RectTransform));
        valObj.transform.SetParent(textArea.transform, false);
        TextMeshProUGUI valTmp = valObj.AddComponent<TextMeshProUGUI>();
        StyleBoldTMP(valTmp, 26f, new Color(0.118f, 0.161f, 0.231f));
        valTmp.fontStyle = FontStyles.Normal;
        valTmp.alignment = TextAlignmentOptions.TopLeft;
        valTmp.textWrappingMode = TextWrappingModes.Normal;
        RectTransform valRt = valTmp.rectTransform;
        valRt.anchorMin = Vector2.zero;
        valRt.anchorMax = Vector2.one;
        valRt.sizeDelta = Vector2.zero;

        profileFeedbackInput = inputObj.GetComponent<TMP_InputField>();
        profileFeedbackInput.textViewport = areaRt;
        profileFeedbackInput.textComponent = valTmp;
        profileFeedbackInput.placeholder = phTmp;
        profileFeedbackInput.fontAsset = valTmp.font != null ? valTmp.font : TMP_Settings.defaultFontAsset;
        profileFeedbackInput.pointSize = 26f;
        profileFeedbackInput.lineType = TMP_InputField.LineType.MultiLineNewline;
        profileFeedbackInput.characterLimit = 400;
        profileFeedbackInput.customCaretColor = true;
        profileFeedbackInput.caretColor = new Color(0.145f, 0.388f, 0.922f);
        profileFeedbackInput.selectionColor = new Color(0.145f, 0.388f, 0.922f, 0.25f);

        GameObject sendBtn = CreatePillButton(
            writeCard.transform, "SendFeedbackBtn", "Send Message",
            new Color(0.145f, 0.388f, 0.922f), Color.white,
            new Vector2(0f, -206f), new Vector2(740f, 102f), 32f, false);
        sendBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            TriggerHaptic(false);
            string msg = profileFeedbackInput != null ? profileFeedbackInput.text.Trim() : string.Empty;
            if (string.IsNullOrEmpty(msg))
            {
                ShowProfileToast("Please enter a message first.");
                return;
            }
            if (profileFeedbackInput != null)
                profileFeedbackInput.text = string.Empty;
            profileWriteModalObj.SetActive(false);
            ShowProfileToast("Message sent! Support will reply soon.");
        });
        profileWriteModalObj.SetActive(false);

        // 4. Profile Confirmation Toast
        profileToastObj = new GameObject(
            "ProfileToast", typeof(RectTransform), typeof(Image), typeof(Shadow));
        profileToastObj.transform.SetParent(parent, false);
        Image toastBg = profileToastObj.GetComponent<Image>();
        ApplyPillStyle(toastBg, uiPillSprite, 76f);
        toastBg.color = new Color(0.059f, 0.090f, 0.165f, 0.96f); // #0F172A
        toastBg.raycastTarget = false;
        Shadow toastSh = profileToastObj.GetComponent<Shadow>();
        toastSh.effectColor = new Color(0f, 0f, 0f, 0.28f);
        toastSh.effectDistance = new Vector2(0f, -8f);
        RectTransform toastRt = profileToastObj.GetComponent<RectTransform>();
        toastRt.anchorMin = new Vector2(0.5f, 0f);
        toastRt.anchorMax = new Vector2(0.5f, 0f);
        toastRt.pivot = new Vector2(0.5f, 0f);
        toastRt.anchoredPosition = new Vector2(0f, 196f);
        toastRt.sizeDelta = new Vector2(680f, 76f);

        GameObject ptObj = new GameObject("ProfileToastText", typeof(RectTransform));
        ptObj.transform.SetParent(profileToastObj.transform, false);
        profileToastText = ptObj.AddComponent<TextMeshProUGUI>();
        StyleBoldTMP(profileToastText, 26f, Color.white);
        profileToastText.raycastTarget = false;
        RectTransform ptRt = ptObj.GetComponent<RectTransform>();
        ptRt.anchorMin = Vector2.zero;
        ptRt.anchorMax = Vector2.one;
        ptRt.offsetMin = new Vector2(20f, 0f);
        ptRt.offsetMax = new Vector2(-20f, 0f);
        profileToastObj.SetActive(false);
    }

    void OpenProfileScreen()
    {
        StopBoardIntroIfRunning();
        HideAllTutorialOverlaysImmediate();
        HideLevel2TooltipImmediate();
        PurgeOrphanedBoardCircles();
        isPaused = true;
        if (homeScreenObj != null) homeScreenObj.SetActive(false);
        if (challengesScreenObj != null) challengesScreenObj.SetActive(false);
        if (dailyRewardsScreenObj != null) dailyRewardsScreenObj.SetActive(false);
        if (freeGiftPanelObj != null) freeGiftPanelObj.SetActive(false);
        if (getFreeCoinsModalObj != null) getFreeCoinsModalObj.SetActive(false);
        if (dailySaturdayModalObj != null) dailySaturdayModalObj.SetActive(false);
        if (dailyRewardRevealedModalObj != null) dailyRewardRevealedModalObj.SetActive(false);

        if (profileScreenObj != null)
        {
            if (profileInfoModalObj != null) profileInfoModalObj.SetActive(false);
            if (profileRateModalObj != null) profileRateModalObj.SetActive(false);
            if (profileWriteModalObj != null) profileWriteModalObj.SetActive(false);
            if (profileToastObj != null) profileToastObj.SetActive(false);

            RefreshProfileScreen();
            SetHomeNavigationActive(profileNavItemsTransform, "ProfileTab");
            profileScreenObj.SetActive(true);
            profileScreenObj.transform.SetAsLastSibling();
        }
    }

    void RefreshProfileScreen()
    {
        if (profileCoinText != null)
            profileCoinText.text = playerCoins.ToString();

        int streak = CalculateDailyRewardStreak(System.DateTime.Now);
        if (profileSubtitleText != null)
            profileSubtitleText.text = $"Level {currentLevel} - {streak} Day Streak";

        int cleared = Mathf.Max(0, currentLevel - 1);
        if (profileClearedText != null)
            profileClearedText.text = $"{cleared} Cleared";
    }

    void OpenProfileInfoModal(string title, string body)
    {
        if (profileInfoModalObj == null) return;
        if (profileInfoTitleText != null) profileInfoTitleText.text = title;
        if (profileInfoBodyText != null) profileInfoBodyText.text = body;
        profileInfoModalObj.SetActive(true);
        profileInfoModalObj.transform.SetAsLastSibling();
    }

    void OpenProfileRateModal()
    {
        if (profileRateModalObj == null) return;
        profileSelectedRating = PlayerPrefs.GetInt("Profile_UserRating", 0);
        RefreshRateStarsVisual();
        profileRateModalObj.SetActive(true);
        profileRateModalObj.transform.SetAsLastSibling();
    }

    void RefreshRateStarsVisual()
    {
        Color amber = new Color(0.984f, 0.749f, 0.141f); // #FBBF24
        Color inactive = new Color(0.796f, 0.835f, 0.882f); // #CBD5E1
        for (int i = 0; i < profileRateStarImages.Length; i++)
        {
            if (profileRateStarImages[i] != null)
                profileRateStarImages[i].color = (i + 1) <= profileSelectedRating ? amber : inactive;
        }
    }

    void OpenProfileWriteModal()
    {
        if (profileWriteModalObj == null) return;
        profileWriteModalObj.SetActive(true);
        profileWriteModalObj.transform.SetAsLastSibling();
        if (profileFeedbackInput != null)
            profileFeedbackInput.ActivateInputField();
    }

    void ShowProfileToast(string message)
    {
        if (profileToastObj == null || profileToastText == null) return;
        profileToastText.text = message;
        profileToastObj.SetActive(true);
        profileToastObj.transform.SetAsLastSibling();
        if (profileToastRoutine != null)
            StopCoroutine(profileToastRoutine);
        int version = ++profileToastVersion;
        profileToastRoutine = StartCoroutine(HideProfileToastAfterDelay(version));
    }

    IEnumerator HideProfileToastAfterDelay(int version)
    {
        yield return new WaitForSecondsRealtime(2.4f);
        if (version == profileToastVersion && profileToastObj != null)
            profileToastObj.SetActive(false);
        profileToastRoutine = null;
    }

    Sprite CreateProfileBadgeGlyphSprite(int size, int kind)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);
        float aa = 3.2f / size;
        float rStroke = 0.068f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                Vector2 p = new Vector2(nx, ny);
                float alpha = 0f;

                if (kind == 0) // Help: circle + question mark
                {
                    float ring = Mathf.Clamp01((rStroke - Mathf.Abs(p.magnitude - 0.72f)) / aa);
                    float hookDist = Mathf.Abs(Vector2.Distance(p, new Vector2(0f, 0.22f)) - 0.20f);
                    float hook = (ny >= 0.06f && !(nx < 0f && ny < 0.20f))
                        ? Mathf.Clamp01((rStroke * 0.85f - hookDist) / aa) : 0f;
                    float stem = Mathf.Clamp01((rStroke * 0.85f - DistPointToSegment(p, new Vector2(0f, 0.04f), new Vector2(0f, -0.14f))) / aa);
                    float dot = Mathf.Clamp01((0.085f - Vector2.Distance(p, new Vector2(0f, -0.34f))) / aa);
                    alpha = Mathf.Max(ring, Mathf.Max(hook, Mathf.Max(stem, dot)));
                }
                else if (kind == 1) // About: circle + info 'i'
                {
                    float ring = Mathf.Clamp01((rStroke - Mathf.Abs(p.magnitude - 0.72f)) / aa);
                    float dot = Mathf.Clamp01((0.09f - Vector2.Distance(p, new Vector2(0f, 0.30f))) / aa);
                    float stem = Mathf.Clamp01((rStroke * 0.9f - DistPointToSegment(p, new Vector2(0f, 0.08f), new Vector2(0f, -0.34f))) / aa);
                    alpha = Mathf.Max(ring, Mathf.Max(dot, stem));
                }
                else if (kind == 2) // Terms: outlined document + lines
                {
                    Vector2[] doc = {
                        new Vector2(-0.50f, -0.66f), new Vector2(0.50f, -0.66f),
                        new Vector2(0.50f, 0.38f), new Vector2(0.22f, 0.66f),
                        new Vector2(-0.50f, 0.66f)
                    };
                    float outline = Mathf.Clamp01((rStroke * 0.9f - Mathf.Abs(SignedDistanceToPolygon(p, doc))) / aa);
                    float l1 = Mathf.Clamp01((0.055f - DistPointToSegment(p, new Vector2(-0.24f, 0.16f), new Vector2(0.24f, 0.16f))) / aa);
                    float l2 = Mathf.Clamp01((0.055f - DistPointToSegment(p, new Vector2(-0.24f, -0.12f), new Vector2(0.24f, -0.12f))) / aa);
                    float l3 = Mathf.Clamp01((0.055f - DistPointToSegment(p, new Vector2(-0.24f, -0.38f), new Vector2(0.10f, -0.38f))) / aa);
                    alpha = Mathf.Max(outline, Mathf.Max(l1, Mathf.Max(l2, l3)));
                }
                else // Write Us: envelope
                {
                    Vector2[] env = {
                        new Vector2(-0.68f, -0.46f), new Vector2(0.68f, -0.46f),
                        new Vector2(0.68f, 0.46f), new Vector2(-0.68f, 0.46f)
                    };
                    float outline = Mathf.Clamp01((rStroke * 0.9f - Mathf.Abs(SignedDistanceToPolygon(p, env))) / aa);
                    float flap1 = Mathf.Clamp01((0.055f - DistPointToSegment(p, new Vector2(-0.62f, 0.40f), new Vector2(0f, -0.06f))) / aa);
                    float flap2 = Mathf.Clamp01((0.055f - DistPointToSegment(p, new Vector2(0f, -0.06f), new Vector2(0.62f, 0.40f))) / aa);
                    alpha = Mathf.Max(outline, Mathf.Max(flap1, flap2));
                }

                t.SetPixel(x, y, alpha > 0f ? new Color(1f, 1f, 1f, alpha) : Color.clear);
            }
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    static GameObject CreateButtonArrowIcon(
        Transform parent,
        string objectName,
        Sprite sprite,
        Color color,
        float iconSize)
    {
        GameObject iconObj = new GameObject(
            objectName, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        iconObj.transform.SetParent(parent, false);
        Image iconImg = iconObj.GetComponent<Image>();
        iconImg.sprite = sprite;
        iconImg.color = color;
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;
        LayoutElement le = iconObj.GetComponent<LayoutElement>();
        le.preferredWidth = iconSize;
        le.preferredHeight = iconSize;
        iconObj.GetComponent<RectTransform>().sizeDelta = new Vector2(iconSize, iconSize);
        return iconObj;
    }

    Sprite CreateDirectionalArrowSprite(int size, bool pointsLeft)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        float stroke = 0.095f;
        float sign = pointsLeft ? 1f : -1f;

        Vector2 tip = new Vector2(-0.56f * sign, 0f);
        Vector2 tail = new Vector2(0.56f * sign, 0f);
        Vector2 wingTop = new Vector2(-0.04f * sign, 0.50f);
        Vector2 wingBot = new Vector2(-0.04f * sign, -0.50f);

        for (int y = 0; y < size; y++)
        {
            float ny = (y / (float)(size - 1)) * 2f - 1f;
            int rowOffset = y * size;
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;
                Vector2 p = new Vector2(nx, ny);
                float dStem = DistPointToSegment(p, tip, tail);
                float dTop = DistPointToSegment(p, tip, wingTop);
                float dBot = DistPointToSegment(p, tip, wingBot);
                float dist = Mathf.Min(dStem, Mathf.Min(dTop, dBot));
                float alpha = Mathf.Clamp01((stroke - dist) / aa);
                pixels[rowOffset + x] = alpha > 0f ? new Color(1f, 1f, 1f, alpha) : Color.clear;
            }
        }

        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    Sprite CreateForwardChevronSprite(int size)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        float stroke = 0.095f;

        Vector2 top = new Vector2(-0.18f, 0.50f);
        Vector2 mid = new Vector2(0.30f, 0f);
        Vector2 bot = new Vector2(-0.18f, -0.50f);

        for (int y = 0; y < size; y++)
        {
            float ny = (y / (float)(size - 1)) * 2f - 1f;
            int rowOffset = y * size;
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;
                Vector2 p = new Vector2(nx, ny);
                float dist = Mathf.Min(DistPointToSegment(p, top, mid), DistPointToSegment(p, mid, bot));
                float alpha = Mathf.Clamp01((stroke - dist) / aa);
                pixels[rowOffset + x] = alpha > 0f ? new Color(1f, 1f, 1f, alpha) : Color.clear;
            }
        }

        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    void UpdateDailyCalendarGridSizing()
    {
        if (dailyCalendarCardRect == null || dailyCalendarGridLayout == null)
            return;

        if (dailyCalendarCardRect.gameObject.activeInHierarchy)
            LayoutRebuilder.ForceRebuildLayoutImmediate(dailyCalendarCardRect);

        float cardWidth = dailyCalendarCardRect.rect.width;
        if (cardWidth <= 100f && responsiveCanvas != null)
        {
            RectTransform canvasRt = responsiveCanvas.GetComponent<RectTransform>();
            float canvasW = canvasRt != null && canvasRt.rect.width > 100f ? canvasRt.rect.width : 1080f;
            float scaleFactor = Mathf.Max(0.0001f, responsiveCanvas.scaleFactor);
            Rect sa = Screen.safeArea;
            if (sa.width <= 0f || sa.height <= 0f)
                sa = new Rect(0f, 0f, Screen.width, Screen.height);
            float hInset = (sa.xMin + (Screen.width - sa.xMax)) / scaleFactor;
            cardWidth = Mathf.Max(420f, canvasW - 88f - hInset);
        }

        const float horizontalPadding = 40f;
        const float cellSpacing = 10f;
        float innerWidth = Mathf.Max(320f, cardWidth - horizontalPadding);
        float cellW = Mathf.Floor((innerWidth - 6f * cellSpacing) / 7f);
        float cellH = Mathf.Clamp(Mathf.Round(cellW * 0.84f), 84f, 104f);

        dailyCalendarGridLayout.spacing = new Vector2(cellSpacing, cellSpacing);
        dailyCalendarGridLayout.cellSize = new Vector2(cellW, cellH);

        if (dailyWeekdaysRect != null)
        {
            dailyWeekdaysRect.offsetMin = new Vector2(20f, -72f);
            dailyWeekdaysRect.offsetMax = new Vector2(-20f, -32f);
        }

        if (dailyCalendarGridRect != null)
        {
            float gridHeight = 6f * cellH + 5f * cellSpacing;
            dailyCalendarGridRect.offsetMin = new Vector2(20f, -90f - gridHeight);
            dailyCalendarGridRect.offsetMax = new Vector2(-20f, -90f);
        }
    }

    void RefreshDailyRewardsScreen()
    {
        UpdateDailyCalendarGridSizing();
        System.DateTime now = System.DateTime.Now;
        if (dailyMonthTitleText != null)
            dailyMonthTitleText.text = now.ToString("MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture);

        int streak = CalculateDailyRewardStreak(now);
        int streakInCycle = GetDailyStreakInCycle(streak);
        if (dailyStreakText != null)
            dailyStreakText.text = $"{streakInCycle}/{DAILY_STREAK_GOAL_DAYS} Day Streak";

        if (dailyStreakGoalTitleText != null)
        {
            dailyStreakGoalTitleText.text = (streak > 0 && streakInCycle == DAILY_STREAK_GOAL_DAYS)
                ? "7-Day Streak Goal Complete! (+500 Coins)"
                : "7-Day Streak Goal: +500 Coins";
        }
        if (dailyStreakGoalProgressText != null)
            dailyStreakGoalProgressText.text = $"{streakInCycle}/{DAILY_STREAK_GOAL_DAYS}";
        if (dailyStreakProgressFill != null)
            SetUniformProgressBarFill(dailyStreakProgressFill, Mathf.Clamp01(streakInCycle / (float)DAILY_STREAK_GOAL_DAYS));

        RebuildDailyCalendar(now);
        RefreshDailyClaimCard(now);
    }

    bool IsDailyRewardClaimed(System.DateTime date)
    {
        return PlayerPrefs.GetInt("DailyReward_Claimed_" + GetDateKey(date), 0) == 1;
    }

    int GetActiveDailyStreakCount(System.DateTime now)
    {
        int storedCount = Mathf.Max(0, PlayerPrefs.GetInt(PrefDailyStreakCountKey, 0));
        string lastDateStr = PlayerPrefs.GetString(PrefLastDailyClaimDateKey, string.Empty);
        if (storedCount <= 0 || string.IsNullOrEmpty(lastDateStr))
            return 0;

        string todayKey = GetDateKey(now);
        string yesterdayKey = GetDateKey(now.AddDays(-1));
        if (lastDateStr == todayKey || lastDateStr == yesterdayKey)
            return storedCount;

        return 0;
    }

    int GetDailyStreakInCycle(int activeStreakCount)
    {
        if (activeStreakCount <= 0)
            return 0;
        int mod = activeStreakCount % DAILY_STREAK_GOAL_DAYS;
        return mod == 0 ? DAILY_STREAK_GOAL_DAYS : mod;
    }

    int CalculateDailyRewardStreak(System.DateTime now)
    {
        return GetActiveDailyStreakCount(now);
    }

    void RebuildDailyCalendar(System.DateTime now)
    {
        if (dailyCalendarGrid == null) return;
        for (int i = dailyCalendarGrid.childCount - 1; i >= 0; i--)
            Destroy(dailyCalendarGrid.GetChild(i).gameObject);

        int daysInMonth = System.DateTime.DaysInMonth(now.Year, now.Month);
        System.DateTime firstDay = new System.DateTime(now.Year, now.Month, 1);
        int leadingCells = ((int)firstDay.DayOfWeek + 6) % 7;

        for (int i = 0; i < leadingCells; i++)
            CreateEmptyCalendarCell(dailyCalendarGrid);

        for (int day = 1; day <= daysInMonth; day++)
        {
            System.DateTime date = new System.DateTime(now.Year, now.Month, day);
            bool isToday = date.Date == now.Date;
            bool isPast = date.Date < now.Date;
            bool isClaimed = IsDailyRewardClaimed(date);

            if (isToday && !isClaimed)
                CreateTodayUnclaimedCell(dailyCalendarGrid, day);
            else if (isToday && isClaimed)
                CreateTodayClaimedCell(dailyCalendarGrid, day);
            else if (isClaimed)
                CreatePastClaimedCell(dailyCalendarGrid, day);
            else if (isPast)
                CreatePastUnclaimedCell(dailyCalendarGrid, day);
            else
                CreateFutureMysteryCell(dailyCalendarGrid, day);
        }
    }

    void CreateEmptyCalendarCell(Transform parent)
    {
        GameObject emptyCell = new GameObject("EmptyDay", typeof(RectTransform));
        emptyCell.transform.SetParent(parent, false);
    }

    void CreateTodayUnclaimedCell(Transform parent, int day)
    {
        GameObject cell = new GameObject(
            "TodayUnclaimedCell", typeof(RectTransform), typeof(Button), typeof(Image), typeof(Shadow));
        cell.transform.SetParent(parent, false);
        Image bg = cell.GetComponent<Image>();
        ApplyRoundedRectStyle(bg, dailyTodayCellGradientSprite, 2.0f);
        bg.color = Color.white;
        Shadow shadow = cell.GetComponent<Shadow>();
        shadow.effectColor = new Color(0.114f, 0.435f, 0.949f, 0.35f);
        shadow.effectDistance = new Vector2(0f, -5f);

        TextMeshProUGUI dayText = CreateHomeText(
            cell.transform, "DayText", day.ToString(), 30f, Color.white,
            new Vector2(0f, 12f), new Vector2(116f, 42f));
        dayText.fontStyle = FontStyles.Bold;

        GameObject dot = new GameObject("ReadyDot", typeof(RectTransform), typeof(Image));
        dot.transform.SetParent(cell.transform, false);
        Image dotImg = dot.GetComponent<Image>();
        ApplyCircleStyle(dotImg);
        dotImg.color = new Color(0.988f, 0.827f, 0.302f);
        dotImg.raycastTarget = false;
        RectTransform dotRect = dot.GetComponent<RectTransform>();
        dotRect.anchorMin = new Vector2(0.5f, 0.5f);
        dotRect.anchorMax = new Vector2(0.5f, 0.5f);
        dotRect.anchoredPosition = new Vector2(0f, -22f);
        dotRect.sizeDelta = new Vector2(14f, 14f);

        Button btn = cell.GetComponent<Button>();
        btn.onClick.AddListener(() =>
        {
            PlayButtonSound();
            OnDailyClaimPressed();
        });
    }

    void CreateTodayClaimedCell(Transform parent, int day)
    {
        GameObject cell = new GameObject(
            "TodayClaimedCell", typeof(RectTransform), typeof(Image), typeof(Shadow));
        cell.transform.SetParent(parent, false);
        Image bg = cell.GetComponent<Image>();
        ApplyRoundedRectStyle(bg, dailyRoundedCellSprite, 2.0f);
        bg.color = new Color(0.063f, 0.725f, 0.506f);
        bg.raycastTarget = false;
        Shadow shadow = cell.GetComponent<Shadow>();
        shadow.effectColor = new Color(0.063f, 0.725f, 0.506f, 0.25f);
        shadow.effectDistance = new Vector2(0f, -4f);

        TextMeshProUGUI dayText = CreateHomeText(
            cell.transform, "DayText", day.ToString(), 28f, Color.white,
            new Vector2(0f, 14f), new Vector2(116f, 38f));
        dayText.fontStyle = FontStyles.Bold;

        TextMeshProUGUI okText = CreateHomeText(
            cell.transform, "OkText", "OK", 19f, Color.white,
            new Vector2(0f, -21f), new Vector2(116f, 26f));
        okText.fontStyle = FontStyles.Bold;
    }

    void CreatePastClaimedCell(Transform parent, int day)
    {
        GameObject cell = new GameObject(
            "PastClaimedCell", typeof(RectTransform), typeof(Image));
        cell.transform.SetParent(parent, false);
        Image bg = cell.GetComponent<Image>();
        ApplyRoundedRectStyle(bg, dailyPastClaimedCellSprite, 2.0f);
        bg.color = Color.white;
        bg.raycastTarget = false;

        TextMeshProUGUI dayText = CreateHomeText(
            cell.transform, "DayText", day.ToString(), 28f, new Color(0.016f, 0.471f, 0.341f),
            new Vector2(0f, 14f), new Vector2(116f, 38f));
        dayText.fontStyle = FontStyles.Bold;

        TextMeshProUGUI okText = CreateHomeText(
            cell.transform, "OkText", "OK", 18f, new Color(0.016f, 0.471f, 0.341f),
            new Vector2(0f, -21f), new Vector2(116f, 26f));
        okText.fontStyle = FontStyles.Bold;
    }

    void CreatePastUnclaimedCell(Transform parent, int day)
    {
        GameObject cell = new GameObject(
            "PastUnclaimedCell", typeof(RectTransform), typeof(Image));
        cell.transform.SetParent(parent, false);
        Image bg = cell.GetComponent<Image>();
        ApplyRoundedRectStyle(bg, dailyRoundedCellSprite, 2.0f);
        bg.color = new Color(0.945f, 0.961f, 0.976f);
        bg.raycastTarget = false;

        TextMeshProUGUI dayText = CreateHomeText(
            cell.transform, "DayText", day.ToString(), 28f, new Color(0.580f, 0.639f, 0.722f),
            Vector2.zero, new Vector2(116f, 44f));
        dayText.fontStyle = FontStyles.Bold;
    }

    void CreateFutureMysteryCell(Transform parent, int day)
    {
        GameObject cell = new GameObject(
            "FutureMysteryCell", typeof(RectTransform), typeof(Image));
        cell.transform.SetParent(parent, false);
        Image bg = cell.GetComponent<Image>();
        ApplyRoundedRectStyle(bg, dailyFutureCellSprite, 2.0f);
        bg.color = Color.white;
        bg.raycastTarget = false;

        TextMeshProUGUI dayText = CreateHomeText(
            cell.transform, "DayText", day.ToString(), 28f, new Color(0.392f, 0.455f, 0.545f),
            Vector2.zero, new Vector2(116f, 44f));
        dayText.fontStyle = FontStyles.Bold;
    }

    void RefreshDailyClaimCard(System.DateTime now)
    {
        string dateKey = GetDateKey(now);
        bool claimed = IsDailyRewardClaimed(now);
        string datePrefix = now.ToString("MMM dd", System.Globalization.CultureInfo.InvariantCulture).ToUpperInvariant();

        if (dailyClaimStatusTagText != null)
        {
            dailyClaimStatusTagText.text = claimed
                ? datePrefix + " - CLAIMED"
                : datePrefix + " - READY";
            dailyClaimStatusTagText.color = claimed
                ? new Color(0.020f, 0.588f, 0.412f)
                : new Color(0.706f, 0.325f, 0.035f);
        }

        if (dailyClaimHeadlineText != null)
        {
            dailyClaimHeadlineText.text = claimed
                ? "Claimed: " + GetSavedClaimedRewardLabel(now, dateKey)
                : "Today's Reward";
        }

        if (dailyClaimSubtext != null)
        {
            dailyClaimSubtext.text = claimed
                ? "Come back tomorrow for a new gift!"
                : "Tap claim to open your daily gift";
        }

        if (dailyClaimButton != null)
            dailyClaimButton.interactable = !claimed;

        if (dailyClaimButtonImage != null)
        {
            if (claimed)
            {
                ApplyPillStyle(dailyClaimButtonImage, uiPillSprite, 96f);
                dailyClaimButtonImage.color = new Color(0.063f, 0.725f, 0.506f);
            }
            else
            {
                ApplyPillStyle(dailyClaimButtonImage, dailyBlueGradientBtnSprite, 96f);
                dailyClaimButtonImage.color = Color.white;
            }
        }

        if (dailyClaimButtonLabel != null)
            dailyClaimButtonLabel.text = claimed ? "Claimed" : "Claim";
    }

    string GetSavedClaimedRewardLabel(System.DateTime date, string dateKey)
    {
        string stored = PlayerPrefs.GetString("DailyReward_ClaimedLabel_" + dateKey, string.Empty);
        if (!string.IsNullOrEmpty(stored))
            return stored;

        switch (date.DayOfWeek)
        {
            case System.DayOfWeek.Monday: return "+100 Coins";
            case System.DayOfWeek.Tuesday: return "+150 Coins";
            case System.DayOfWeek.Wednesday: return "+200 Coins";
            case System.DayOfWeek.Thursday: return "+250 Coins";
            case System.DayOfWeek.Friday: return "+1 Free Hint";
            case System.DayOfWeek.Saturday:
                string choice = PlayerPrefs.GetString("DailyReward_SaturdayChoice_" + dateKey, "Eraser");
                return choice == "Grid" ? "+1 Free Grid Guide" : "+1 Free Eraser";
            default: return "+500 Coins";
        }
    }

    void OnDailyClaimPressed()
    {
        TriggerHaptic(false);
        System.DateTime now = System.DateTime.Now;
        if (IsDailyRewardClaimed(now))
            return;

        if (now.DayOfWeek == System.DayOfWeek.Saturday && dailySaturdayModalObj != null)
        {
            dailySaturdayModalObj.SetActive(true);
            dailySaturdayModalObj.transform.SetAsLastSibling();
            return;
        }

        GrantDailyReward(false);
    }

    void GrantDailyReward(bool chooseGridOnSaturday)
    {
        System.DateTime now = System.DateTime.Now;
        string dateKey = GetDateKey(now);
        string claimKey = "DailyReward_Claimed_" + dateKey;
        if (PlayerPrefs.GetInt(claimKey, 0) == 1)
            return;

        string rewardTitle;
        string rewardSubtitle;
        Sprite rewardSprite;
        bool isCoinReward = false;

        switch (now.DayOfWeek)
        {
            case System.DayOfWeek.Monday:
                AddCoins(100);
                rewardTitle = "+100 Coins";
                rewardSubtitle = "Added to your coin wallet!";
                rewardSprite = goldCoinSprite;
                isCoinReward = true;
                break;
            case System.DayOfWeek.Tuesday:
                AddCoins(150);
                rewardTitle = "+150 Coins";
                rewardSubtitle = "Added to your coin wallet!";
                rewardSprite = goldCoinSprite;
                isCoinReward = true;
                break;
            case System.DayOfWeek.Wednesday:
                AddCoins(200);
                rewardTitle = "+200 Coins";
                rewardSubtitle = "Added to your coin wallet!";
                rewardSprite = goldCoinSprite;
                isCoinReward = true;
                break;
            case System.DayOfWeek.Thursday:
                AddCoins(250);
                rewardTitle = "+250 Coins";
                rewardSubtitle = "Added to your coin wallet!";
                rewardSprite = goldCoinSprite;
                isCoinReward = true;
                break;
            case System.DayOfWeek.Friday:
                remainingHints++;
                SaveProgress();
                UpdateCoinAndHintUI();
                RefreshBoosterBadges();
                rewardTitle = "+1 Free Hint";
                rewardSubtitle = "Added to your Hint booster inventory!";
                rewardSprite = hintIconSprite;
                break;
            case System.DayOfWeek.Saturday:
                if (chooseGridOnSaturday)
                {
                    remainingGridGuides++;
                    rewardTitle = "+1 Free Grid Guide";
                    rewardSubtitle = "Added to your Grid Guide booster inventory!";
                    rewardSprite = gridGuideIconSprite != null ? gridGuideIconSprite : gridGuideButtonSprite;
                    PlayerPrefs.SetString("DailyReward_SaturdayChoice_" + dateKey, "Grid");
                }
                else
                {
                    rewardEraserCount++;
                    PlayerPrefs.SetInt(PrefCleanCountKey, rewardEraserCount);
                    rewardTitle = "+1 Free Eraser";
                    rewardSubtitle = "Added to your Eraser booster inventory!";
                    rewardSprite = eraserIconSprite;
                    PlayerPrefs.SetString("DailyReward_SaturdayChoice_" + dateKey, "Eraser");
                }
                SaveProgress();
                UpdateCoinAndHintUI();
                RefreshBoosterBadges();
                break;
            default:
                AddCoins(500);
                rewardTitle = "+500 Coins";
                rewardSubtitle = "Sunday mega coin bonus!";
                rewardSprite = goldCoinSprite;
                isCoinReward = true;
                break;
        }

        int prevStreak = Mathf.Max(0, PlayerPrefs.GetInt(PrefDailyStreakCountKey, 0));
        string prevClaimDate = PlayerPrefs.GetString(PrefLastDailyClaimDateKey, string.Empty);
        string yesterdayKey = GetDateKey(now.AddDays(-1));
        int nextStreak = prevClaimDate == yesterdayKey ? prevStreak + 1 : 1;

        PlayerPrefs.SetInt(PrefDailyStreakCountKey, nextStreak);
        PlayerPrefs.SetString(PrefLastDailyClaimDateKey, dateKey);

        bool completedSevenDayGoal = nextStreak > 0 && (nextStreak % DAILY_STREAK_GOAL_DAYS) == 0;
        if (completedSevenDayGoal)
        {
            PlayerPrefs.SetInt(PrefDailyStreakGoalCycleKey, nextStreak / DAILY_STREAK_GOAL_DAYS);
            AddCoins(DAILY_STREAK_MILESTONE_COINS);
            remainingHints++;
            rewardEraserCount++;
            PlayerPrefs.SetInt(PrefCleanCountKey, rewardEraserCount);
            SaveProgress();
            rewardSubtitle = "7-Day Streak Goal Complete! +500 Coins (+1 Hint, +1 Clean)";
        }

        PlayerPrefs.SetInt(claimKey, 1);
        PlayerPrefs.SetString("DailyReward_ClaimedLabel_" + dateKey, rewardTitle);
        PlayerPrefs.Save();

        UpdateCoinAndHintUI();
        RefreshBoosterBadges();
        RefreshHomeDashboard();
        RefreshDailyRewardsScreen();
        RefreshProfileScreen();
        PlayCoinSound();
        ShowDailyRewardRevealedModal(rewardTitle, rewardSubtitle, rewardSprite, isCoinReward);
    }

    void ShowDailyRewardRevealedModal(string title, string subtitle, Sprite sprite, bool isCoinReward)
    {
        if (dailyRewardRevealedModalObj == null)
            return;

        if (dailyRewardModalTitleText != null)
            dailyRewardModalTitleText.text = title;
        if (dailyRewardModalSubtitleText != null)
            dailyRewardModalSubtitleText.text = subtitle;
        if (dailyRewardModalIconImage != null)
            dailyRewardModalIconImage.sprite = sprite;
        if (dailyRewardModalIconBoxImage != null)
            dailyRewardModalIconBoxImage.color = isCoinReward
                ? new Color(0.996f, 0.953f, 0.780f)
                : new Color(0.937f, 0.965f, 1f);

        dailyRewardRevealedModalObj.SetActive(true);
        dailyRewardRevealedModalObj.transform.SetAsLastSibling();
    }

    void RemoveScreenPlaceholder(Transform canvasTr, string title)
    {
        for (int i = canvasTr.childCount - 1; i >= 0; i--)
        {
            Transform child = canvasTr.GetChild(i);
            if (child == dailyRewardsScreenObj || child == challengesScreenObj)
                continue;

            TextMeshProUGUI[] texts = child.GetComponentsInChildren<TextMeshProUGUI>(true);
            for (int j = 0; j < texts.Length; j++)
            {
                if (texts[j] != null && texts[j].text == title)
                {
                    Destroy(child.gameObject);
                    break;
                }
            }
        }
    }

    void BuildGetFreeCoinsModal(Transform canvasTr)
    {
        getFreeCoinsModalObj = new GameObject(
            "GetFreeCoinsModal", typeof(RectTransform), typeof(Image));
        getFreeCoinsModalObj.transform.SetParent(canvasTr, false);
        EnsureRedSunburstBackdrop(getFreeCoinsModalObj);

        GameObject card = new GameObject(
            "GetFreeCoinsCard", typeof(RectTransform), typeof(Image), typeof(Shadow), typeof(Outline));
        card.transform.SetParent(getFreeCoinsModalObj.transform, false);
        Image cardImage = card.GetComponent<Image>();
        ApplyRoundedRectStyle(cardImage, uiRoundedRectSprite, 1.15f);
        cardImage.color = Color.white;
        Outline cardOutline = card.GetComponent<Outline>();
        cardOutline.effectColor = new Color(0.886f, 0.910f, 0.941f, 0.75f);
        cardOutline.effectDistance = new Vector2(1.5f, -1.5f);
        Shadow shadow = card.GetComponent<Shadow>();
        shadow.effectColor = new Color(0.06f, 0.12f, 0.25f, 0.16f);
        shadow.effectDistance = new Vector2(0f, -10f);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = cardRect.anchorMin;
        cardRect.sizeDelta = new Vector2(800f, 600f);

        CreateHomeText(card.transform, "GetFreeCoinsTitle", "Get Free Coins", 44f,
            new Color(0.06f, 0.10f, 0.17f), new Vector2(0f, 205f), new Vector2(680f, 68f))
            .fontStyle = FontStyles.Bold;
        CreateModalCloseButton(card.transform, () => getFreeCoinsModalObj.SetActive(false));
        CreateCoinIcon(card.transform, "RewardCoinIcon", new Vector2(0.5f, 0.5f),
            new Vector2(-90f, 92f), new Vector2(72f, 72f));
        CreateHomeText(card.transform, "FreeCoinsAmount", "+100 Coins", 36f,
            new Color(0.12f, 0.17f, 0.25f), new Vector2(92f, 92f), new Vector2(310f, 58f))
            .fontStyle = FontStyles.Bold;
        CreateHomeText(card.transform, "FreeCoinsDescription",
            "Watch a reward ad to add coins to your wallet.", 24f,
            new Color(0.39f, 0.45f, 0.54f), new Vector2(0f, 12f), new Vector2(680f, 58f));
        GameObject rewardButton = CreatePillButton(
            card.transform, "FreeCoinsRewardAdButton", "Watch Reward Ad",
            new Color(0.063f, 0.725f, 0.506f), Color.white,
            new Vector2(0f, -102f), new Vector2(650f, 105f), 34f, true);
        rewardButton.GetComponent<Button>().onClick.AddListener(() =>
        {
            PlaySimulatedVideoAd(() =>
            {
                AddCoins(100);
                PlayCoinSound();
                getFreeCoinsModalObj.SetActive(false);
            });
        });
        getFreeCoinsModalObj.SetActive(false);
    }

    void OpenGetFreeCoinsModal()
    {
        isPaused = true;
        if (getFreeCoinsModalObj != null)
        {
            getFreeCoinsModalObj.SetActive(true);
            getFreeCoinsModalObj.transform.SetAsLastSibling();
        }
    }

    void RestartCurrentRun()
    {
        if (isChallengeMode)
        {
            RestartCurrentChallengeSameBoard();
        }
        else
        {
            ClearUnfinishedCampaignSnapshot();
            hasStartedCurrentCampaignSession = true;
            LoadLevel(currentLevel);
        }
    }

    void ShowHomeNotice(string title, string message)
    {
        if (homeNoticeModalObj == null)
            return;
        homeNoticeTitleText.text = title;
        homeNoticeMessageText.text = message;
        bool showCoin = title == "Free Gift";
        if (homeNoticeCoinImage != null)
            homeNoticeCoinImage.gameObject.SetActive(showCoin);
        RectTransform messageRect = homeNoticeMessageText.GetComponent<RectTransform>();
        messageRect.anchoredPosition = new Vector2(showCoin ? 45f : 0f, 10f);
        messageRect.sizeDelta = new Vector2(showCoin ? 560f : 680f, 100f);
        homeNoticeModalObj.SetActive(true);
        homeNoticeModalObj.transform.SetAsLastSibling();
    }

    void BuildHomeNoticeModal(Transform canvasTr)
    {
        Transform existing = canvasTr.Find("HomeNoticeModal");
        if (existing != null) Destroy(existing.gameObject);

        homeNoticeModalObj = new GameObject(
            "HomeNoticeModal", typeof(RectTransform), typeof(Image));
        homeNoticeModalObj.transform.SetParent(canvasTr, false);
        EnsureRedSunburstBackdrop(homeNoticeModalObj);

        GameObject card = new GameObject("NoticeCard", typeof(RectTransform), typeof(Image), typeof(Shadow), typeof(Outline));
        card.transform.SetParent(homeNoticeModalObj.transform, false);
        Image cardImage = card.GetComponent<Image>();
        ApplyRoundedRectStyle(cardImage, uiRoundedRectSprite, 1.15f);
        cardImage.color = Color.white;
        Outline cardOutline = card.GetComponent<Outline>();
        cardOutline.effectColor = new Color(0.886f, 0.910f, 0.941f, 0.75f);
        cardOutline.effectDistance = new Vector2(1.5f, -1.5f);
        Shadow cardShadow = card.GetComponent<Shadow>();
        cardShadow.effectColor = new Color(0.06f, 0.12f, 0.25f, 0.16f);
        cardShadow.effectDistance = new Vector2(0f, -10f);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.anchoredPosition = Vector2.zero;
        cardRect.sizeDelta = new Vector2(780f, 440f);

        homeNoticeTitleText = CreateHomeText(card.transform, "NoticeTitle", "Coming Soon", 54f,
            new Color(0.12f, 0.18f, 0.29f), new Vector2(0f, 118f), new Vector2(690f, 80f));
        homeNoticeMessageText = CreateHomeText(card.transform, "NoticeMessage", "This feature is coming soon.",
            32f, new Color(0.38f, 0.44f, 0.54f), new Vector2(0f, 10f), new Vector2(680f, 100f));
        GameObject noticeCoinObject = new GameObject(
            "RewardCoinIcon", typeof(RectTransform), typeof(Image));
        noticeCoinObject.transform.SetParent(card.transform, false);
        homeNoticeCoinImage = noticeCoinObject.GetComponent<Image>();
        homeNoticeCoinImage.sprite = goldCoinSprite;
        homeNoticeCoinImage.color = Color.white;
        homeNoticeCoinImage.preserveAspect = true;
        homeNoticeCoinImage.raycastTarget = false;
        RectTransform noticeCoinRect = noticeCoinObject.GetComponent<RectTransform>();
        noticeCoinRect.anchorMin = new Vector2(0.5f, 0.5f);
        noticeCoinRect.anchorMax = new Vector2(0.5f, 0.5f);
        noticeCoinRect.anchoredPosition = new Vector2(-285f, 10f);
        noticeCoinRect.sizeDelta = new Vector2(48f, 48f);
        noticeCoinObject.SetActive(false);
        GameObject closeButton = CreatePillButton(card.transform, "NoticeCloseButton", "Got it",
            new Color(0.20f, 0.43f, 0.91f), Color.white, new Vector2(0f, -135f),
            new Vector2(470f, 92f), 36f, false);
        closeButton.GetComponent<Button>().onClick.AddListener(() => homeNoticeModalObj.SetActive(false));
        homeNoticeModalObj.SetActive(false);
    }

    void BuildChallengesScreen(Transform canvasTr)
    {
        RemoveScreenPlaceholder(canvasTr, "Challenges");
        Transform existing = canvasTr.Find("ChallengesScreen");
        if (existing != null) Destroy(existing.gameObject);

        challengesScreenObj = new GameObject(
            "ChallengesScreen", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        challengesScreenObj.transform.SetParent(canvasTr, false);
        Image background = challengesScreenObj.GetComponent<Image>();
        background.color = Color.white;
        background.enabled = false;
        CanvasGroup screenGroup = challengesScreenObj.GetComponent<CanvasGroup>();
        screenGroup.alpha = 1f;
        RectTransform screenRect = challengesScreenObj.GetComponent<RectTransform>();
        screenRect.anchorMin = Vector2.zero;
        screenRect.anchorMax = Vector2.one;
        screenRect.sizeDelta = Vector2.zero;
        screenRect.localScale = Vector3.one;

        GameObject backgroundObject = new GameObject(
            "ChallengesBackground", typeof(RectTransform), typeof(Image));
        backgroundObject.transform.SetParent(challengesScreenObj.transform, false);
        RectTransform backgroundRect = backgroundObject.GetComponent<RectTransform>();
        backgroundRect.anchorMin = Vector2.zero;
        backgroundRect.anchorMax = Vector2.one;
        backgroundRect.sizeDelta = Vector2.zero;
        backgroundObject.GetComponent<Image>().color = Color.white;
        backgroundObject.transform.SetAsFirstSibling();

        CreateScreenTopHeader(
            challengesScreenObj.transform,
            "ChallengesHeader",
            "ChallengesBackButton",
            "ChallengesTitle",
            "Challenges",
            "ChallengesCoinPill",
            OpenHomeScreen,
            out challengeCoinText);

        GameObject contentObject = new GameObject("ChallengeListContent", typeof(RectTransform));
        contentObject.transform.SetParent(challengesScreenObj.transform, false);
        RectTransform contentRect = contentObject.GetComponent<RectTransform>();
        challengesContentRect = contentRect;
        contentRect.anchorMin = Vector2.zero;
        contentRect.anchorMax = Vector2.one;
        contentRect.offsetMin = new Vector2(44f, 76f);
        contentRect.offsetMax = new Vector2(-44f, -175f);
        contentRect.localScale = Vector3.one;

        challengeCardUiRefs.Clear();
        CreateChallengeCard(contentObject.transform, "OneMinuteRushCard", "1-Minute Rush", "60 SECONDS",
            "Complete the entire puzzle in 1 minute before time runs out.",
            new Color(0.055f, 0.647f, 0.914f), new Color(0.145f, 0.388f, 0.922f), new Color(0.114f, 0.306f, 0.847f),
            UiIcon.Clock, ChallengeMode.OneMinuteRush);
        CreateChallengeCard(contentObject.transform, "ZeroHeartsCard", "Zero Hearts", "NO MISTAKES",
            "Zero hearts allowed. One wrong tap ends the game.",
            new Color(0.984f, 0.443f, 0.522f), new Color(0.957f, 0.247f, 0.369f), new Color(0.745f, 0.071f, 0.235f),
            UiIcon.Shield, ChallengeMode.ZeroHearts);
        CreateChallengeCard(contentObject.transform, "DailyChallengeCard", "Daily Challenge", GetDailyChallengeTag(),
            "Solve today's special puzzle! First run FREE, replay anytime.",
            new Color(0.659f, 0.333f, 0.969f), new Color(0.486f, 0.227f, 0.929f), new Color(0.310f, 0.275f, 0.898f),
            UiIcon.Daily, ChallengeMode.Daily);

        RefreshChallengeCardsUI();
        challengesScreenObj.transform.SetAsLastSibling();
        challengesScreenObj.SetActive(false);
    }

    void CreateScreenTopHeader(
        Transform parent,
        string headerName,
        string backButtonName,
        string titleName,
        string titleLabel,
        string coinPillName,
        System.Action onBackClick,
        out TextMeshProUGUI coinText)
    {
        GameObject header = new GameObject(headerName, typeof(RectTransform));
        header.transform.SetParent(parent, false);
        RectTransform headerRect = header.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.anchoredPosition = Vector2.zero;
        headerRect.sizeDelta = new Vector2(0f, 130f);
        headerRect.localScale = Vector3.one;

        GameObject backButton = new GameObject(
            backButtonName, typeof(RectTransform), typeof(Button), typeof(Image));
        backButton.transform.SetParent(header.transform, false);
        Button back = backButton.GetComponent<Button>();
        Image backBackground = backButton.GetComponent<Image>();
        ApplyCircleStyle(backBackground);
        backBackground.color = new Color(0.945f, 0.961f, 0.976f);
        Shadow backShadow = backButton.AddComponent<Shadow>();
        backShadow.effectColor = new Color(0.06f, 0.12f, 0.25f, 0.08f);
        backShadow.effectDistance = new Vector2(0f, -6f);
        RectTransform backRect = backButton.GetComponent<RectTransform>();
        backRect.anchorMin = new Vector2(0f, 0.5f);
        backRect.anchorMax = new Vector2(0f, 0.5f);
        backRect.pivot = new Vector2(0f, 0.5f);
        backRect.anchoredPosition = new Vector2(44f, 0f);
        backRect.sizeDelta = new Vector2(92f, 92f);

        GameObject backIconObject = new GameObject("BackIcon", typeof(RectTransform), typeof(Image));
        backIconObject.transform.SetParent(backButton.transform, false);
        Image backIconImg = backIconObject.GetComponent<Image>();
        backIconImg.sprite = uiBackArrowSprite;
        backIconImg.color = new Color(0.20f, 0.25f, 0.33f);
        backIconImg.preserveAspect = true;
        backIconImg.raycastTarget = false;
        RectTransform backIconRect = backIconObject.GetComponent<RectTransform>();
        backIconRect.anchorMin = new Vector2(0.5f, 0.5f);
        backIconRect.anchorMax = new Vector2(0.5f, 0.5f);
        backIconRect.pivot = new Vector2(0.5f, 0.5f);
        backIconRect.anchoredPosition = Vector2.zero;
        backIconRect.sizeDelta = new Vector2(46f, 46f);
        back.onClick.AddListener(() => onBackClick?.Invoke());

        TextMeshProUGUI title = CreateHomeText(
            header.transform, titleName, titleLabel, titleLabel == "Challenges" ? 38f : 36f,
            new Color(0.118f, 0.161f, 0.231f), Vector2.zero, Vector2.zero);
        title.fontStyle = FontStyles.Bold;
        title.alignment = TextAlignmentOptions.Center;
        title.textWrappingMode = TextWrappingModes.NoWrap;
        title.overflowMode = TextOverflowModes.Overflow;
        RectTransform titleRect = title.rectTransform;
        titleRect.anchorMin = Vector2.zero;
        titleRect.anchorMax = Vector2.one;
        titleRect.pivot = new Vector2(0.5f, 0.5f);
        titleRect.offsetMin = new Vector2(155f, 0f);
        titleRect.offsetMax = new Vector2(-300f, 0f);

        GameObject wallet = new GameObject(coinPillName, typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Shadow));
        wallet.transform.SetParent(header.transform, false);
        Image walletBg = wallet.GetComponent<Image>();
        ApplyPillStyle(walletBg, uiPillSprite, 82f);
        walletBg.color = Color.white;
        Outline walletOutline = wallet.GetComponent<Outline>();
        walletOutline.effectColor = new Color(0.886f, 0.910f, 0.941f, 0.75f);
        walletOutline.effectDistance = new Vector2(1.5f, -1.5f);
        Shadow walletShadow = wallet.GetComponent<Shadow>();
        walletShadow.effectColor = new Color(0.06f, 0.12f, 0.25f, 0.08f);
        walletShadow.effectDistance = new Vector2(0f, -6f);
        RectTransform walletRect = wallet.GetComponent<RectTransform>();
        walletRect.anchorMin = new Vector2(1f, 0.5f);
        walletRect.anchorMax = new Vector2(1f, 0.5f);
        walletRect.pivot = new Vector2(1f, 0.5f);
        walletRect.anchoredPosition = new Vector2(-44f, 0f);
        walletRect.sizeDelta = new Vector2(246f, 82f);

        GameObject coinObject = new GameObject("CoinIcon", typeof(RectTransform), typeof(Image));
        coinObject.transform.SetParent(wallet.transform, false);
        Image coinImage = coinObject.GetComponent<Image>();
        coinImage.sprite = goldCoinSprite;
        coinImage.color = Color.white;
        coinImage.preserveAspect = true;
        coinImage.raycastTarget = false;
        RectTransform coinRect = coinObject.GetComponent<RectTransform>();
        coinRect.anchorMin = new Vector2(0f, 0.5f);
        coinRect.anchorMax = new Vector2(0f, 0.5f);
        coinRect.pivot = new Vector2(0.5f, 0.5f);
        coinRect.anchoredPosition = new Vector2(36f, 0f);
        coinRect.sizeDelta = new Vector2(44f, 44f);

        GameObject countObject = new GameObject("CoinCount", typeof(RectTransform));
        countObject.transform.SetParent(wallet.transform, false);
        coinText = countObject.AddComponent<TextMeshProUGUI>();
        coinText.text = playerCoins.ToString();
        StyleBoldTMP(coinText, 32f, new Color(0.118f, 0.161f, 0.231f));
        coinText.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform countRect = countObject.GetComponent<RectTransform>();
        countRect.anchorMin = new Vector2(0.5f, 0.5f);
        countRect.anchorMax = new Vector2(0.5f, 0.5f);
        countRect.pivot = new Vector2(0.5f, 0.5f);
        countRect.anchoredPosition = new Vector2(-4f, 0f);
        countRect.sizeDelta = new Vector2(102f, 56f);

        GameObject plusObject = new GameObject(
            "AddCoinsButton", typeof(RectTransform), typeof(Button), typeof(Image));
        plusObject.transform.SetParent(wallet.transform, false);
        Button plusButton = plusObject.GetComponent<Button>();
        Image plusBackground = plusObject.GetComponent<Image>();
        ApplyCircleStyle(plusBackground);
        plusBackground.color = new Color(0.118f, 0.161f, 0.231f);
        RectTransform plusRect = plusObject.GetComponent<RectTransform>();
        plusRect.anchorMin = new Vector2(1f, 0.5f);
        plusRect.anchorMax = new Vector2(1f, 0.5f);
        plusRect.pivot = new Vector2(0.5f, 0.5f);
        plusRect.anchoredPosition = new Vector2(-34f, 0f);
        plusRect.sizeDelta = new Vector2(48f, 48f);
        TextMeshProUGUI plusText = CreateHomeText(
            plusObject.transform, "PlusText", "+", 32f, Color.white, Vector2.zero, new Vector2(46f, 46f));
        plusText.fontStyle = FontStyles.Bold;
        plusButton.onClick.AddListener(OpenGetFreeCoinsModal);
    }

    Sprite CreateChallengeCardGradientSprite(Color topLeftCol, Color midCol, Color bottomRightCol)
    {
        const int size = 512;
        const float sdfRadius = 96f;
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);
        Color[] pixels = new Color[size * size];

        float half = (size - 1) * 0.5f;
        float boxHalf = Mathf.Max(1f, half - 2f - sdfRadius);

        for (int y = 0; y < size; y++)
        {
            float vy = 1f - y / (float)(size - 1);
            int rowOffset = y * size;
            for (int x = 0; x < size; x++)
            {
                float vx = x / (float)(size - 1);
                float px = Mathf.Abs(x - half) - boxHalf;
                float py = Mathf.Abs(y - half) - boxHalf;
                float outD = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
                float inD = Mathf.Min(Mathf.Max(px, py), 0f);
                float alpha = Mathf.Clamp01(0.5f - (outD + inD - sdfRadius));
                if (alpha <= 0f)
                {
                    pixels[rowOffset + x] = Color.clear;
                    continue;
                }

                float diag = Mathf.Clamp01(vx * 0.48f + vy * 0.52f);
                Color gradCol = diag < 0.50f
                    ? Color.Lerp(topLeftCol, midCol, diag * 2f)
                    : Color.Lerp(midCol, bottomRightCol, (diag - 0.50f) * 2f);

                // Subtle HTML top-left diagonal card sheen
                float sheenDiag = (vx * 0.65f + vy * 0.35f);
                float sheen = sheenDiag < 0.58f
                    ? Mathf.Lerp(0.18f, 0.02f, Mathf.SmoothStep(0f, 0.58f, sheenDiag))
                    : 0f;
                gradCol = Color.Lerp(gradCol, Color.white, sheen);
                gradCol.a = alpha;
                pixels[rowOffset + x] = gradCol;
            }
        }

        t.SetPixels(pixels);
        t.Apply(false);
        float b = Mathf.Min(sdfRadius + 8f, (size - 4f) * 0.5f);
        return Sprite.Create(
            t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 200f, 0, SpriteMeshType.FullRect,
            new Vector4(b, b, b, b));
    }

    void CreateChallengeCard(
        Transform parent,
        string objectName,
        string title,
        string tag,
        string description,
        Color topColor,
        Color midColor,
        Color bottomColor,
        UiIcon icon,
        ChallengeMode mode)
    {
        const float cardSpacing = 30f;
        int cardIndex = parent.childCount;
        float topAnchorY = 1f - cardIndex / 3f;
        float bottomAnchorY = 1f - (cardIndex + 1) / 3f;
        float topOffsetY = -cardIndex * (cardSpacing / 3f);
        float bottomOffsetY = (2 - cardIndex) * (cardSpacing / 3f);

        GameObject card = new GameObject(
            objectName, typeof(RectTransform), typeof(Image), typeof(Shadow), typeof(Outline));
        card.transform.SetParent(parent, false);
        Image background = card.GetComponent<Image>();
        ApplyRoundedRectStyle(background, CreateChallengeCardGradientSprite(topColor, midColor, bottomColor), 1.15f);
        background.color = Color.white;

        Shadow shadow = card.GetComponent<Shadow>();
        shadow.effectColor = new Color(midColor.r * 0.45f, midColor.g * 0.45f, midColor.b * 0.55f, 0.32f);
        shadow.effectDistance = new Vector2(0f, -12f);

        Outline outline = card.GetComponent<Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.28f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0f, bottomAnchorY);
        cardRect.anchorMax = new Vector2(1f, topAnchorY);
        cardRect.offsetMin = new Vector2(0f, bottomOffsetY);
        cardRect.offsetMax = new Vector2(0f, topOffsetY);
        cardRect.localScale = Vector3.one;

        // Soft decorative right glow + rotated icon watermark matching HTML card depth
        GameObject glowWatermark = new GameObject(
            "ChallengeSoftGlow", typeof(RectTransform), typeof(Image));
        glowWatermark.transform.SetParent(card.transform, false);
        Image glowImage = glowWatermark.GetComponent<Image>();
        glowImage.sprite = challengeSoftGlowSprite;
        glowImage.color = new Color(1f, 1f, 1f, 0.90f);
        glowImage.preserveAspect = true;
        glowImage.raycastTarget = false;
        RectTransform glowRect = glowWatermark.GetComponent<RectTransform>();
        glowRect.anchorMin = new Vector2(1f, 0f);
        glowRect.anchorMax = new Vector2(1f, 0f);
        glowRect.pivot = new Vector2(1f, 0f);
        glowRect.anchoredPosition = new Vector2(20f, -18f);
        glowRect.sizeDelta = new Vector2(280f, 280f);

        GameObject watermarkIconObj = new GameObject(
            "ChallengeWatermarkIcon", typeof(RectTransform), typeof(Image));
        watermarkIconObj.transform.SetParent(card.transform, false);
        Image watermarkImg = watermarkIconObj.GetComponent<Image>();
        watermarkImg.sprite = GetOrCreateUiIconSprite(icon, false);
        watermarkImg.color = new Color(1f, 1f, 1f, 0.10f);
        watermarkImg.preserveAspect = true;
        watermarkImg.raycastTarget = false;
        RectTransform wmRt = watermarkIconObj.GetComponent<RectTransform>();
        wmRt.anchorMin = new Vector2(1f, 1f);
        wmRt.anchorMax = new Vector2(1f, 1f);
        wmRt.pivot = new Vector2(1f, 1f);
        wmRt.anchoredPosition = new Vector2(18f, -52f);
        wmRt.sizeDelta = new Vector2(236f, 236f);
        wmRt.localRotation = Quaternion.Euler(0f, 0f, mode == ChallengeMode.ZeroHearts ? 12f : -12f);

        // Top-left frosted squircle icon box
        GameObject iconBadge = new GameObject(
            "ChallengeIconBadge", typeof(RectTransform), typeof(Image));
        iconBadge.transform.SetParent(card.transform, false);
        Image iconBackground = iconBadge.GetComponent<Image>();
        ApplyRoundedRectStyle(iconBackground, challengeGlassBoxSprite, 1.55f);
        iconBackground.color = Color.white;
        RectTransform iconRect = iconBadge.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0f, 1f);
        iconRect.anchorMax = new Vector2(0f, 1f);
        iconRect.pivot = new Vector2(0f, 1f);
        iconRect.anchoredPosition = new Vector2(40f, -38f);
        iconRect.sizeDelta = new Vector2(116f, 116f);

        GameObject iconObject = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        iconObject.transform.SetParent(iconBadge.transform, false);
        Image iconImage = iconObject.GetComponent<Image>();
        iconImage.sprite = GetOrCreateUiIconSprite(icon, false);
        iconImage.color = Color.white;
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;
        RectTransform innerIconRect = iconObject.GetComponent<RectTransform>();
        innerIconRect.anchorMin = new Vector2(0.5f, 0.5f);
        innerIconRect.anchorMax = new Vector2(0.5f, 0.5f);
        innerIconRect.pivot = new Vector2(0.5f, 0.5f);
        innerIconRect.anchoredPosition = Vector2.zero;
        innerIconRect.sizeDelta = new Vector2(62f, 62f);

        // Single clean dark translucent tag chip above title (zero coin/+FREE chips)
        float tagWidth = GetChallengeTagPillWidth(tag);
        GameObject tagPill = new GameObject(
            "ChallengeTagPill", typeof(RectTransform), typeof(Image));
        tagPill.transform.SetParent(card.transform, false);
        Image tagBackground = tagPill.GetComponent<Image>();
        ApplyPillStyle(tagBackground, uiPillSprite, 40f);
        tagBackground.color = new Color(0f, 0f, 0f, 0.22f);
        tagBackground.raycastTarget = false;
        RectTransform tagRect = tagPill.GetComponent<RectTransform>();
        tagRect.anchorMin = new Vector2(0f, 1f);
        tagRect.anchorMax = new Vector2(0f, 1f);
        tagRect.pivot = new Vector2(0f, 1f);
        tagRect.anchoredPosition = new Vector2(180f, -40f);
        tagRect.sizeDelta = new Vector2(tagWidth, 40f);
        TextMeshProUGUI tagText = CreateHomeText(
            tagPill.transform, "TagText", tag, 20f, new Color(0.95f, 0.98f, 1f), Vector2.zero, Vector2.zero);
        tagText.fontStyle = FontStyles.Bold;
        RectTransform tagTextRect = tagText.rectTransform;
        tagTextRect.anchorMin = Vector2.zero;
        tagTextRect.anchorMax = Vector2.one;
        tagTextRect.offsetMin = new Vector2(12f, 0f);
        tagTextRect.offsetMax = new Vector2(-12f, 0f);
        if (mode == ChallengeMode.Daily)
        {
            dailyChallengeTagText = tagText;
            dailyChallengeTagRect = tagRect;
        }

        // Bold white card title next to icon box below tag pill
        GameObject titleObj = new GameObject("ChallengeTitle", typeof(RectTransform));
        titleObj.transform.SetParent(card.transform, false);
        TextMeshProUGUI titleText = titleObj.AddComponent<TextMeshProUGUI>();
        titleText.text = title;
        StyleBoldTMP(titleText, 44f, Color.white);
        titleText.alignment = TextAlignmentOptions.MidlineLeft;
        titleText.textWrappingMode = TextWrappingModes.NoWrap;
        titleText.enableAutoSizing = true;
        titleText.fontSizeMin = 30f;
        titleText.fontSizeMax = 44f;
        RectTransform titleRect = titleText.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(69f, -92f);
        titleRect.sizeDelta = new Vector2(-218f, 56f);

        // Description text below icon row
        GameObject descObj = new GameObject("ChallengeDescription", typeof(RectTransform));
        descObj.transform.SetParent(card.transform, false);
        TextMeshProUGUI descriptionText = descObj.AddComponent<TextMeshProUGUI>();
        descriptionText.text = description;
        StyleBoldTMP(descriptionText, 27f, new Color(1f, 1f, 1f, 0.94f));
        descriptionText.fontStyle = FontStyles.Normal;
        descriptionText.alignment = TextAlignmentOptions.TopLeft;
        descriptionText.textWrappingMode = TextWrappingModes.Normal;
        descriptionText.overflowMode = TextOverflowModes.Overflow;
        RectTransform descRect = descriptionText.rectTransform;
        descRect.anchorMin = new Vector2(0f, 1f);
        descRect.anchorMax = new Vector2(1f, 1f);
        descRect.pivot = new Vector2(0.5f, 1f);
        descRect.anchoredPosition = new Vector2(0f, -172f);
        descRect.sizeDelta = new Vector2(-80f, 84f);

        // Compact frosted mid-run progress meter (shown only when hasSaved == true)
        GameObject progressWrap = new GameObject(
            "ProgressWrap", typeof(RectTransform), typeof(Image));
        progressWrap.transform.SetParent(card.transform, false);
        Image progressWrapImg = progressWrap.GetComponent<Image>();
        ApplyRoundedRectStyle(progressWrapImg, uiRoundedRectSprite, 1.85f);
        progressWrapImg.color = new Color(0f, 0f, 0f, 0.18f);
        progressWrapImg.raycastTarget = false;
        RectTransform progressWrapRect = progressWrap.GetComponent<RectTransform>();
        progressWrapRect.anchorMin = new Vector2(0f, 0f);
        progressWrapRect.anchorMax = new Vector2(1f, 0f);
        progressWrapRect.pivot = new Vector2(0.5f, 0f);
        progressWrapRect.anchoredPosition = new Vector2(0f, 134f);
        progressWrapRect.sizeDelta = new Vector2(-80f, 76f);

        TextMeshProUGUI progressCountText = CreateHomeText(
            progressWrap.transform, "ProgressCountText", "0 / 0 Snakes Cleared", 21f,
            new Color(0.92f, 0.97f, 1f), Vector2.zero, Vector2.zero);
        progressCountText.fontStyle = FontStyles.Bold;
        progressCountText.alignment = TextAlignmentOptions.MidlineLeft;
        RectTransform pCountRt = progressCountText.rectTransform;
        pCountRt.anchorMin = new Vector2(0f, 1f);
        pCountRt.anchorMax = new Vector2(0.70f, 1f);
        pCountRt.pivot = new Vector2(0.5f, 1f);
        pCountRt.offsetMin = new Vector2(24f, -40f);
        pCountRt.offsetMax = new Vector2(0f, -10f);

        TextMeshProUGUI progressStatusText = CreateHomeText(
            progressWrap.transform, "ProgressStatusText", string.Empty, 21f,
            new Color(0.992f, 0.878f, 0.278f), Vector2.zero, Vector2.zero);
        progressStatusText.fontStyle = FontStyles.Bold;
        progressStatusText.alignment = TextAlignmentOptions.MidlineRight;
        RectTransform pStatusRt = progressStatusText.rectTransform;
        pStatusRt.anchorMin = new Vector2(0.68f, 1f);
        pStatusRt.anchorMax = new Vector2(1f, 1f);
        pStatusRt.pivot = new Vector2(0.5f, 1f);
        pStatusRt.offsetMin = new Vector2(0f, -40f);
        pStatusRt.offsetMax = new Vector2(-24f, -10f);

        GameObject progTrack = new GameObject(
            "ProgressTrack", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
        progTrack.transform.SetParent(progressWrap.transform, false);
        Image progTrackImg = progTrack.GetComponent<Image>();
        ApplyPillStyle(progTrackImg, uiPillSprite, 12f);
        progTrackImg.color = new Color(1f, 1f, 1f, 0.22f);
        progTrackImg.raycastTarget = false;
        RectTransform progTrackRt = progTrack.GetComponent<RectTransform>();
        progTrackRt.anchorMin = new Vector2(0f, 0f);
        progTrackRt.anchorMax = new Vector2(1f, 0f);
        progTrackRt.pivot = new Vector2(0.5f, 0f);
        progTrackRt.offsetMin = new Vector2(24f, 16f);
        progTrackRt.offsetMax = new Vector2(-24f, 28f);

        GameObject progFill = new GameObject(
            "ProgressFill", typeof(RectTransform), typeof(Image));
        progFill.transform.SetParent(progTrack.transform, false);
        Image progFillImg = progFill.GetComponent<Image>();
        ApplyPillStyle(progFillImg, uiPillSprite, 12f);
        progFillImg.color = new Color(0.988f, 0.827f, 0.302f);
        progFillImg.raycastTarget = false;
        SetUniformProgressBarFill(progFillImg, 0f);
        progressWrap.SetActive(false);

        // Daily countdown hint shown bottom-left when Daily is not mid-run
        TextMeshProUGUI dailyResetHintText = null;
        if (mode == ChallengeMode.Daily)
        {
            dailyResetHintText = CreateHomeText(
                card.transform, "DailyResetHint", string.Empty, 22f,
                new Color(0.91f, 0.84f, 1f, 0.92f), Vector2.zero, Vector2.zero);
            dailyResetHintText.fontStyle = FontStyles.Bold;
            dailyResetHintText.alignment = TextAlignmentOptions.MidlineLeft;
            RectTransform drRt = dailyResetHintText.rectTransform;
            drRt.anchorMin = new Vector2(0f, 0f);
            drRt.anchorMax = new Vector2(0f, 0f);
            drRt.pivot = new Vector2(0f, 0.5f);
            drRt.anchoredPosition = new Vector2(40f, 77f);
            drRt.sizeDelta = new Vector2(360f, 44f);
        }

        // Frosted glass secondary NEW GAME pill
        GameObject restartButtonObject = new GameObject(
            "ChallengeRestartButton", typeof(RectTransform), typeof(Button), typeof(Image));
        restartButtonObject.transform.SetParent(card.transform, false);
        Button restartButton = restartButtonObject.GetComponent<Button>();
        Image restartBackground = restartButtonObject.GetComponent<Image>();
        ApplyPillStyle(restartBackground, challengeGlassPlaySprite, 82f);
        restartBackground.color = Color.white;
        RectTransform restartRect = restartButtonObject.GetComponent<RectTransform>();
        restartRect.anchorMin = new Vector2(1f, 0f);
        restartRect.anchorMax = new Vector2(1f, 0f);
        restartRect.pivot = new Vector2(1f, 0f);
        restartRect.anchoredPosition = new Vector2(-296f, 34f);
        restartRect.sizeDelta = new Vector2(212f, 82f);
        TextMeshProUGUI restartLabel = CreateHomeText(
            restartButtonObject.transform, "RestartText", "NEW GAME", 22f,
            Color.white, Vector2.zero, Vector2.zero);
        restartLabel.fontStyle = FontStyles.Bold;
        restartLabel.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform restartTxtRect = restartLabel.rectTransform;
        restartTxtRect.anchorMin = Vector2.zero;
        restartTxtRect.anchorMax = Vector2.one;
        restartTxtRect.offsetMin = new Vector2(10f, 0f);
        restartTxtRect.offsetMax = new Vector2(-10f, 0f);
        restartButtonObject.SetActive(false);

        // Crisp white 3D-lip primary CTA pill (PLAY -> / CONTINUE -> / PLAY AGAIN ->)
        GameObject playButtonObject = new GameObject(
            "ChallengePlayButton", typeof(RectTransform), typeof(Button), typeof(Image), typeof(Shadow), typeof(HorizontalLayoutGroup));
        playButtonObject.transform.SetParent(card.transform, false);
        Button playButton = playButtonObject.GetComponent<Button>();
        Image playBackground = playButtonObject.GetComponent<Image>();
        ApplyPillStyle(playBackground, uiPillSprite, 86f);
        playBackground.color = Color.white;
        Shadow playLipShadow = playButtonObject.GetComponent<Shadow>();
        playLipShadow.effectColor = new Color(0.059f, 0.090f, 0.165f, 0.18f);
        playLipShadow.effectDistance = new Vector2(0f, -5f);
        RectTransform playRect = playButtonObject.GetComponent<RectTransform>();
        playRect.anchorMin = new Vector2(1f, 0f);
        playRect.anchorMax = new Vector2(1f, 0f);
        playRect.pivot = new Vector2(1f, 0f);
        playRect.anchoredPosition = new Vector2(-40f, 34f);
        playRect.sizeDelta = new Vector2(246f, 86f);

        // Top-right IN PROGRESS pill (amber fill + status dot + dark amber text)
        GameObject inProgressBadge = new GameObject(
            "InProgressBadge", typeof(RectTransform), typeof(Image));
        inProgressBadge.transform.SetParent(card.transform, false);
        Image inProgressBg = inProgressBadge.GetComponent<Image>();
        ApplyPillStyle(inProgressBg, uiPillSprite, 44f);
        inProgressBg.color = new Color(0.996f, 0.953f, 0.780f, 0.98f); // #FEF3C7
        inProgressBg.raycastTarget = false;
        RectTransform inProgressRect = inProgressBadge.GetComponent<RectTransform>();
        inProgressRect.anchorMin = new Vector2(1f, 1f);
        inProgressRect.anchorMax = new Vector2(1f, 1f);
        inProgressRect.pivot = new Vector2(1f, 1f);
        inProgressRect.anchoredPosition = new Vector2(-36f, -38f);
        inProgressRect.sizeDelta = new Vector2(214f, 44f);

        GameObject dotObj = new GameObject("StatusDot", typeof(RectTransform), typeof(Image));
        dotObj.transform.SetParent(inProgressBadge.transform, false);
        Image dotImg = dotObj.GetComponent<Image>();
        dotImg.sprite = uiCircleSprite;
        dotImg.color = mode == ChallengeMode.ZeroHearts
            ? new Color(0.957f, 0.247f, 0.369f)
            : new Color(0.961f, 0.620f, 0.043f);
        dotImg.preserveAspect = true;
        dotImg.raycastTarget = false;
        RectTransform dotRt = dotObj.GetComponent<RectTransform>();
        dotRt.anchorMin = new Vector2(0f, 0.5f);
        dotRt.anchorMax = new Vector2(0f, 0.5f);
        dotRt.pivot = new Vector2(0.5f, 0.5f);
        dotRt.anchoredPosition = new Vector2(24f, 0f);
        dotRt.sizeDelta = new Vector2(12f, 12f);

        TextMeshProUGUI inProgressText = CreateHomeText(
            inProgressBadge.transform, "BadgeText", "IN PROGRESS", 19f,
            new Color(0.573f, 0.251f, 0.055f), Vector2.zero, Vector2.zero); // #92400E
        inProgressText.fontStyle = FontStyles.Bold;
        inProgressText.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform inProgressTxtRect = inProgressText.rectTransform;
        inProgressTxtRect.anchorMin = Vector2.zero;
        inProgressTxtRect.anchorMax = Vector2.one;
        inProgressTxtRect.offsetMin = new Vector2(38f, 0f);
        inProgressTxtRect.offsetMax = new Vector2(-14f, 0f);
        inProgressBadge.SetActive(false);

        HorizontalLayoutGroup playLayout = playButtonObject.GetComponent<HorizontalLayoutGroup>();
        playLayout.childAlignment = TextAnchor.MiddleCenter;
        playLayout.spacing = 10f;
        playLayout.padding = new RectOffset(20, 18, 0, 0);
        playLayout.childControlWidth = true;
        playLayout.childControlHeight = false;
        playLayout.childForceExpandWidth = false;
        playLayout.childForceExpandHeight = false;

        Color accentTextColor = mode == ChallengeMode.OneMinuteRush
            ? new Color(0.145f, 0.388f, 0.922f)
            : mode == ChallengeMode.ZeroHearts
                ? new Color(0.882f, 0.114f, 0.282f)
                : new Color(0.486f, 0.227f, 0.929f);

        GameObject btnLabelObj = new GameObject("ButtonText", typeof(RectTransform));
        btnLabelObj.transform.SetParent(playButtonObject.transform, false);
        TextMeshProUGUI buttonLabel = btnLabelObj.AddComponent<TextMeshProUGUI>();
        buttonLabel.text = "PLAY";
        StyleBoldTMP(buttonLabel, 28f, accentTextColor);
        buttonLabel.textWrappingMode = TextWrappingModes.NoWrap;
        buttonLabel.raycastTarget = false;
        btnLabelObj.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 52f);

        GameObject playArrowObj = CreateButtonArrowIcon(
            playButtonObject.transform, "NextArrowIcon", uiNextArrowSprite, accentTextColor, 26f);
        Image playArrowImage = playArrowObj.GetComponent<Image>();
        LayoutElement playArrowLayout = playArrowObj.GetComponent<LayoutElement>();

        challengeCardUiRefs[mode] = new ChallengeCardUiRefs
        {
            playButton = playButton,
            playRect = playRect,
            playBgImage = playBackground,
            playLabel = buttonLabel,
            playArrowImage = playArrowImage,
            playArrowLayout = playArrowLayout,
            restartButtonObj = restartButtonObject,
            tagText = tagText,
            tagRect = tagRect,
            inProgressBadgeObj = inProgressBadge,
            inProgressBadgeBg = inProgressBg,
            inProgressBadgeText = inProgressText,
            progressWrapObj = progressWrap,
            progressFillImage = progFillImg,
            progressCountText = progressCountText,
            progressStatusText = progressStatusText,
            dailyResetHintText = dailyResetHintText,
            accentTextColor = accentTextColor
        };
        if (mode == ChallengeMode.Daily)
        {
            dailyChallengePlayButton = playButton;
            dailyChallengePlayLabel = buttonLabel;
        }
        restartButton.onClick.AddListener(() =>
        {
            TriggerHaptic(false);
            OpenChallengeFreshEntryModal(mode, true);
        });
        playButton.onClick.AddListener(() =>
        {
            TriggerHaptic(false);
            RequestChallengeRun(mode);
        });
    }

    void CompleteChallengeEntryUnlock(ChallengeMode mode, bool startingFreshPaidNewGame)
    {
        if (startingFreshPaidNewGame)
        {
            ClearSavedChallengeSnapshot(mode);
            if (activeChallengeInitialSnapshot != null && activeChallengeInitialSnapshot.modeId == mode.ToString())
                activeChallengeInitialSnapshot = null;
            if (activeChallengeMode == mode)
                activeChallengeSeed = 0;
        }

        isCurrentChallengeUnlocked = true;
        SaveProgress();
        if (challengeEntryModalObj != null)
            challengeEntryModalObj.SetActive(false);
        StartChallengeGameplay(true, mode);
    }

    static float GetChallengeTagPillWidth(string tag)
    {
        if (string.IsNullOrEmpty(tag)) return 168f;
        return Mathf.Clamp(96f + tag.Length * 11.4f, 168f, 290f);
    }

    void BuildChallengesBottomNavigation(Transform parent)
    {
        GameObject navigation = new GameObject("ChallengesBottomNavigation");
        navigation.transform.SetParent(parent, false);
        Image background = navigation.AddComponent<Image>();
        background.color = Color.white;
        Shadow shadow = navigation.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.12f, 0.18f, 0.28f, 0.08f);
        shadow.effectDistance = new Vector2(0f, 8f);
        RectTransform rect = navigation.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.sizeDelta = new Vector2(0f, 150f);

        CreateHomeNavTab(navigation.transform, "HomeTab", 0.18f, UiIcon.Home, "Home",
            new Color(0.48f, 0.54f, 0.63f), false, OpenHomeScreen);
        CreateHomeNavTab(navigation.transform, "ChallengesTab", 0.50f, UiIcon.Lock, "Challenges",
            new Color(0.16f, 0.42f, 0.92f), true, () => { });
        CreateHomeNavTab(navigation.transform, "PlayGameTab", 0.82f, UiIcon.Navigation, "Play Game",
            new Color(0.48f, 0.54f, 0.63f), false, StartCampaignFromHome);
    }

    void RequestChallengeRun(ChallengeMode mode)
    {
        selectedChallengeMode = mode;
        if (HasSavedChallengeRun(mode) && ResumeSavedChallengeRun(mode))
            return;

        if (mode == ChallengeMode.Daily && !HasClaimedFreeDailyRunToday(System.DateTime.Now))
        {
            isCurrentChallengeUnlocked = true;
            SaveProgress();
            StartChallengeGameplay(true, ChallengeMode.Daily);
            return;
        }

        OpenChallengeFreshEntryModal(mode);
    }

    void OpenChallengeFreshEntryModal(ChallengeMode mode, bool requirePaymentForNewGame = false)
    {
        selectedChallengeMode = mode;
        pendingNewChallengeGamePurchase = requirePaymentForNewGame;
        if (!requirePaymentForNewGame && mode == ChallengeMode.Daily && !HasClaimedFreeDailyRunToday(System.DateTime.Now))
        {
            isCurrentChallengeUnlocked = true;
            SaveProgress();
            StartChallengeGameplay(true, ChallengeMode.Daily);
            return;
        }

        isPaused = true;
        if (challengeEntryModalObj != null)
        {
            RefreshChallengeEntryModal();
            challengeEntryModalObj.SetActive(true);
            challengeEntryModalObj.transform.SetAsLastSibling();
        }
    }

    static string GetChallengeSaveKey(ChallengeMode mode)
    {
        return PrefChallengeSavePrefix + mode.ToString();
    }

    void SaveUnfinishedActiveRunSnapshot()
    {
        SaveUnfinishedCampaignSnapshot();
        SaveUnfinishedChallengeSnapshot();
    }

    bool IsChallengeModeAliveForSave()
    {
        if (!isChallengeMode || isChallengeRunTerminated || activeSnakes.Count == 0)
            return false;
        if (activeChallengeMode != ChallengeMode.ZeroHearts && lives <= 0)
            return false;
        if (isTimerActive && timeRemaining <= 0.25f)
            return false;
        if (activeChallengeMode == ChallengeMode.MoveMaster && currentFailReason == FailReason.OutOfMoves)
            return false;
        return true;
    }

    void SaveUnfinishedChallengeSnapshot()
    {
        if (!IsChallengeModeAliveForSave())
            return;

        ChallengeLevelSnapshot snapshot = new ChallengeLevelSnapshot
        {
            modeId = activeChallengeMode.ToString(),
            patternIndex = activeChallengePatternIndex,
            seed = activeChallengeSeed,
            dateKey = activeChallengeMode == ChallengeMode.Daily
                ? (!string.IsNullOrEmpty(activeDailyChallengeDateKey)
                    ? activeDailyChallengeDateKey
                    : GetDateKey(System.DateTime.Now))
                : string.Empty,
            cols = currentCols,
            rows = currentRows,
            spacing = currentSpacing,
            originOffset = currentOriginOffset,
            remainingHearts = lives,
            remainingTimeSeconds = timeRemaining,
            totalTimerDuration = totalTimerDuration,
            elapsedTimeSeconds = levelElapsedTime,
            challengeTapCount = challengeTapCount,
            isTimerActive = isTimerActive,
            isTimerRemovedForCurrentRun = isTimerRemovedForCurrentRun,
            halfTimePopupShown = halfTimePopupShown,
            isGridGuideActive = isGridGuideActiveThisLevel,
            isBoardGridVisible = isBoardGridVisible,
            initialSnakeCount = Mathf.Max(initialSnakeCountInLevel, activeSnakes.Count)
        };

        foreach (Vector2Int cell in gridDots.Keys)
        {
            snapshot.allBoardCoords.Add(cell.x);
            snapshot.allBoardCoords.Add(cell.y);
        }

        foreach (SnakeController sc in activeSnakes)
        {
            if (sc == null || sc.isCleared || sc.gridCells == null || sc.gridCells.Count < 2)
                continue;
            SavedCampaignSnake sData = new SavedCampaignSnake();
            foreach (Vector2Int c in sc.gridCells)
            {
                sData.coords.Add(c.x);
                sData.coords.Add(c.y);
            }
            snapshot.remainingSnakes.Add(sData);
        }

        if (snapshot.remainingSnakes.Count == 0)
            return;

        if (activeChallengeInitialSnapshot != null
            && activeChallengeInitialSnapshot.modeId == activeChallengeMode.ToString()
            && activeChallengeInitialSnapshot.initialSnakes != null
            && activeChallengeInitialSnapshot.initialSnakes.Count > 0)
        {
            snapshot.initialSnakes = CloneSnakePathList(activeChallengeInitialSnapshot.initialSnakes);
        }

        PlayerPrefs.SetString(GetChallengeSaveKey(activeChallengeMode), JsonUtility.ToJson(snapshot));
        PlayerPrefs.Save();
        RefreshChallengeCardsUI();
    }

    static List<SavedCampaignSnake> CloneSnakePathList(List<SavedCampaignSnake> source)
    {
        List<SavedCampaignSnake> copy = new List<SavedCampaignSnake>();
        if (source == null) return copy;
        foreach (SavedCampaignSnake s in source)
        {
            if (s == null || s.coords == null || s.coords.Count < 4) continue;
            SavedCampaignSnake cloned = new SavedCampaignSnake();
            cloned.coords.AddRange(s.coords);
            copy.Add(cloned);
        }
        return copy;
    }

    List<SavedCampaignSnake> CaptureCurrentActiveSnakePaths()
    {
        List<SavedCampaignSnake> list = new List<SavedCampaignSnake>();
        foreach (SnakeController sc in activeSnakes)
        {
            if (sc == null || sc.isCleared || sc.gridCells == null || sc.gridCells.Count < 2)
                continue;
            SavedCampaignSnake sData = new SavedCampaignSnake();
            foreach (Vector2Int c in sc.gridCells)
            {
                sData.coords.Add(c.x);
                sData.coords.Add(c.y);
            }
            list.Add(sData);
        }
        return list;
    }

    void CaptureInitialChallengeSnapshot(ChallengeMode mode)
    {
        float initialTime = GetInitialChallengeTimerSeconds(mode);
        List<SavedCampaignSnake> initialList = CaptureCurrentActiveSnakePaths();
        ChallengeLevelSnapshot snapshot = new ChallengeLevelSnapshot
        {
            modeId = mode.ToString(),
            patternIndex = activeChallengePatternIndex,
            seed = activeChallengeSeed,
            dateKey = activeDailyChallengeDateKey ?? string.Empty,
            cols = currentCols,
            rows = currentRows,
            spacing = currentSpacing,
            originOffset = currentOriginOffset,
            remainingHearts = GetInitialChallengeLives(mode),
            remainingTimeSeconds = initialTime,
            totalTimerDuration = initialTime,
            elapsedTimeSeconds = 0f,
            challengeTapCount = 0,
            isTimerActive = initialTime > 0f,
            isTimerRemovedForCurrentRun = false,
            halfTimePopupShown = false,
            isGridGuideActive = false,
            isBoardGridVisible = false,
            initialSnakeCount = initialList.Count,
            initialSnakes = initialList
        };
        foreach (Vector2Int cell in gridDots.Keys)
        {
            snapshot.allBoardCoords.Add(cell.x);
            snapshot.allBoardCoords.Add(cell.y);
        }
        activeChallengeInitialSnapshot = snapshot;
    }

    static int GetInitialChallengeLives(ChallengeMode mode)
    {
        return mode == ChallengeMode.ZeroHearts
            ? 0
            : mode == ChallengeMode.OneHeartSurvival || mode == ChallengeMode.MoveMaster
                ? 1
                : 3;
    }

    static float GetInitialChallengeTimerSeconds(ChallengeMode mode)
    {
        return mode == ChallengeMode.Daily ? 180f : mode == ChallengeMode.OneMinuteRush ? 60f : 0f;
    }

    void RestartCurrentChallengeSameBoard()
    {
        ChallengeMode mode = activeChallengeMode;
        ChallengeLevelSnapshot initSnap = activeChallengeInitialSnapshot;

        SaveUnfinishedCampaignSnapshot();
        hasInMemoryCampaignSession = false;

        ResetLevelTransitionEffects();
        CancelEraserSelection();
        CloseChallengeTransitionOverlays();

        DestroyLevelSnakes();
        ResetBoardGrid();

        selectedChallengeMode = mode;
        activeChallengeMode = mode;
        challengeTapCount = 0;
        levelElapsedTime = 0f;
        currentFailReason = FailReason.OutOfLives;
        isChallengeMode = true;
        isChallengeRunTerminated = false;
        isCurrentChallengeUnlocked = true;
        isPaused = false;
        isGridGuideActiveThisLevel = false;
        halfTimePopupShown = false;
        defaultOrthoSize = 5.5f;
        minOrthoSize = 2.2f;
        maxOrthoSize = 7.2f;
        ResetCameraZoom();
        ClearSavedChallengeSnapshot(mode);

        lives = GetInitialChallengeLives(mode);
        LoadProgress(false);
        UpdateHeartsUI();
        UpdateCoinAndHintUI();
        RefreshBoosterBadges();

        string modeTitle = GetChallengeModeLabel(mode);
        UpdateTopLevelDifficultyHeader(modeTitle, false, string.Empty);
        if (modeSubtitleText != null)
            modeSubtitleText.text = modeTitle;

        totalTimerDuration = GetInitialChallengeTimerSeconds(mode);
        timeRemaining = totalTimerDuration;
        isTimerActive = totalTimerDuration > 0f;
        isTimerActiveForCurrentRun = (mode == ChallengeMode.OneMinuteRush);
        isTimerRemovedForCurrentRun = false;
        if (timerPillObj != null) timerPillObj.SetActive(isTimerActive);
        if (isTimerActive) UpdateTimerUI();

        if (initSnap != null
            && initSnap.modeId == mode.ToString()
            && initSnap.initialSnakes != null
            && initSnap.initialSnakes.Count > 0)
        {
            activeChallengePatternIndex = initSnap.patternIndex;
            activeChallengeSeed = initSnap.seed;
            if (mode == ChallengeMode.Daily && !string.IsNullOrEmpty(initSnap.dateKey))
                activeDailyChallengeDateKey = initSnap.dateKey;

            currentCols = initSnap.cols;
            currentRows = initSnap.rows;
            currentSpacing = initSnap.spacing > 0.05f
                ? initSnap.spacing
                : (5.5f / Mathf.Max(currentCols, currentRows - 1));
            currentOriginOffset = initSnap.originOffset;

            bool[,] occupied = new bool[currentCols, currentRows];
            List<Vector2Int> spawnedCells = new List<Vector2Int>();
            float snakeWidth = GetGameplaySnakeWidth(currentCols, currentSpacing);

            foreach (SavedCampaignSnake sData in initSnap.initialSnakes)
            {
                if (sData == null || sData.coords == null || sData.coords.Count < 4) continue;
                List<Vector2Int> path = new List<Vector2Int>(sData.coords.Count / 2);
                bool valid = true;
                for (int i = 0; i + 1 < sData.coords.Count; i += 2)
                {
                    int cx = sData.coords[i];
                    int cy = sData.coords[i + 1];
                    if (cx < 0 || cx >= currentCols || cy < 0 || cy >= currentRows || occupied[cx, cy])
                    {
                        valid = false;
                        break;
                    }
                    path.Add(new Vector2Int(cx, cy));
                }
                if (valid && path.Count >= 2)
                    SpawnAndRegisterSnake(path, occupied, spawnedCells, snakeWidth);
            }

            List<Vector2Int> allBoardCells = new List<Vector2Int>();
            for (int i = 0; i + 1 < initSnap.allBoardCoords.Count; i += 2)
                allBoardCells.Add(new Vector2Int(initSnap.allBoardCoords[i], initSnap.allBoardCoords[i + 1]));
            if (allBoardCells.Count == 0)
                allBoardCells.AddRange(spawnedCells);

            BuildDotsUnderSnakesOnly(allBoardCells, currentSpacing, currentOriginOffset);
            ApplyChallengeCameraFraming(mode);
        }
        else
        {
            int seedToUse = activeChallengeSeed != 0 ? activeChallengeSeed : 9973;
            int patternToUse = activeChallengePatternIndex;
            GenerateChallengeModeMaze(mode, patternToUse, seedToUse, 0, 0, null, false);
            CaptureInitialChallengeSnapshot(mode);
        }

        initialSnakeCountInLevel = activeSnakes.Count;
        ResetLevelProgress();
        UpdateSnakeCounter();
        HideAllTutorialOverlaysImmediate();
        HideLevel2TooltipImmediate();
        PurgeOrphanedBoardCircles();
        UpdateBoosterBarVisibility();
        ConfigureBoardBoundsAndCamera(true);
        RefreshGameplayBannerVisibility();
    }

    bool TryGetSavedChallengeSnapshot(ChallengeMode mode, out ChallengeLevelSnapshot snapshot)
    {
        snapshot = null;
        string json = PlayerPrefs.GetString(GetChallengeSaveKey(mode), string.Empty);
        if (string.IsNullOrEmpty(json))
            return false;

        snapshot = JsonUtility.FromJson<ChallengeLevelSnapshot>(json);
        if (snapshot == null
            || snapshot.modeId != mode.ToString()
            || snapshot.cols <= 0
            || snapshot.rows <= 0
            || snapshot.remainingSnakes == null
            || snapshot.remainingSnakes.Count == 0)
            return false;

        if (mode != ChallengeMode.ZeroHearts && snapshot.remainingHearts <= 0)
            return false;

        if (snapshot.isTimerActive && snapshot.remainingTimeSeconds <= 0.25f)
            return false;

        if (mode == ChallengeMode.Daily &&
            snapshot.dateKey != GetDateKey(System.DateTime.Now) &&
            snapshot.dateKey != System.DateTime.Now.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture))
            return false;

        return true;
    }

    bool HasSavedChallengeRun(ChallengeMode mode)
    {
        return TryGetSavedChallengeSnapshot(mode, out _);
    }

    void ClearSavedChallengeSnapshot(ChallengeMode mode)
    {
        string key = GetChallengeSaveKey(mode);
        if (PlayerPrefs.HasKey(key))
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }
        RefreshChallengeCardsUI();
    }

    void RefreshChallengeCardsUI()
    {
        System.DateTime now = System.DateTime.Now;
        string dailyTag = GetDailyChallengeTag();
        if (dailyChallengeTagText != null)
            dailyChallengeTagText.text = dailyTag;
        if (dailyChallengeTagRect != null)
            dailyChallengeTagRect.sizeDelta = new Vector2(GetChallengeTagPillWidth(dailyTag), 40f);

        bool dailyFreeAvailable = !HasClaimedFreeDailyRunToday(now);
        System.TimeSpan resetSpan = now.Date.AddDays(1) - now;
        string resetLabel = $"Resets in {(int)resetSpan.TotalHours}h {resetSpan.Minutes:00}m";

        foreach (KeyValuePair<ChallengeMode, ChallengeCardUiRefs> kv in challengeCardUiRefs)
        {
            ChallengeMode mode = kv.Key;
            ChallengeCardUiRefs refs = kv.Value;
            if (refs == null) continue;

            if (mode == ChallengeMode.Daily)
            {
                if (refs.tagText != null) refs.tagText.text = dailyTag;
                if (refs.tagRect != null)
                    refs.tagRect.sizeDelta = new Vector2(GetChallengeTagPillWidth(dailyTag), 40f);
            }

            bool hasSaved = TryGetSavedChallengeSnapshot(mode, out ChallengeLevelSnapshot snap);

            if (refs.inProgressBadgeObj != null)
                refs.inProgressBadgeObj.SetActive(hasSaved);
            if (hasSaved)
            {
                if (refs.inProgressBadgeBg != null)
                    refs.inProgressBadgeBg.color = new Color(0.996f, 0.953f, 0.780f, 0.98f);
                if (refs.inProgressBadgeText != null)
                {
                    refs.inProgressBadgeText.text = "IN PROGRESS";
                    refs.inProgressBadgeText.color = new Color(0.573f, 0.251f, 0.055f);
                }
            }

            if (refs.progressWrapObj != null)
                refs.progressWrapObj.SetActive(hasSaved);
            if (hasSaved && snap != null)
            {
                int totalSnakes = Mathf.Max(snap.initialSnakeCount, snap.remainingSnakes.Count);
                int cleared = Mathf.Max(0, totalSnakes - snap.remainingSnakes.Count);
                float pct = Mathf.Clamp01(cleared / (float)Mathf.Max(1, totalSnakes));
                if (refs.progressCountText != null)
                    refs.progressCountText.text = $"{cleared} / {totalSnakes} Snakes Cleared";
                if (refs.progressStatusText != null)
                {
                    if (snap.isTimerActive)
                    {
                        int secs = Mathf.Max(0, Mathf.CeilToInt(snap.remainingTimeSeconds));
                        refs.progressStatusText.text = secs >= 60 ? $"{secs / 60}m {secs % 60:00}s left" : $"{secs}s left";
                    }
                    else if (mode == ChallengeMode.ZeroHearts)
                    {
                        refs.progressStatusText.text = "0 Errors";
                    }
                    else
                    {
                        refs.progressStatusText.text = $"{Mathf.RoundToInt(pct * 100f)}%";
                    }
                }
                if (refs.progressFillImage != null)
                    SetUniformProgressBarFill(refs.progressFillImage, pct);
            }

            if (refs.dailyResetHintText != null)
            {
                refs.dailyResetHintText.gameObject.SetActive(mode == ChallengeMode.Daily && !hasSaved);
                refs.dailyResetHintText.text = resetLabel;
            }

            if (refs.restartButtonObj != null)
                refs.restartButtonObj.SetActive(hasSaved);

            if (refs.playButton != null)
                refs.playButton.interactable = true;

            if (hasSaved)
            {
                if (refs.playRect != null)
                    refs.playRect.sizeDelta = new Vector2(246f, 82f);
                if (refs.playBgImage != null)
                {
                    ApplyPillStyle(refs.playBgImage, uiPillSprite, 82f);
                    refs.playBgImage.color = Color.white;
                }
                if (refs.playLabel != null)
                {
                    refs.playLabel.text = "CONTINUE";
                    refs.playLabel.fontSize = 23f;
                    refs.playLabel.color = refs.accentTextColor;
                }
                if (refs.playArrowLayout != null)
                {
                    refs.playArrowLayout.preferredWidth = 22f;
                    refs.playArrowLayout.preferredHeight = 22f;
                }
            }
            else if (mode == ChallengeMode.Daily && !dailyFreeAvailable)
            {
                if (refs.playRect != null)
                    refs.playRect.sizeDelta = new Vector2(282f, 86f);
                if (refs.playBgImage != null)
                {
                    ApplyPillStyle(refs.playBgImage, uiPillSprite, 86f);
                    refs.playBgImage.color = Color.white;
                }
                if (refs.playLabel != null)
                {
                    refs.playLabel.color = refs.accentTextColor;
                    refs.playLabel.text = "PLAY AGAIN";
                    refs.playLabel.fontSize = 24f;
                }
                if (refs.playArrowLayout != null)
                {
                    refs.playArrowLayout.preferredWidth = 24f;
                    refs.playArrowLayout.preferredHeight = 24f;
                }
            }
            else
            {
                if (refs.playRect != null)
                    refs.playRect.sizeDelta = new Vector2(246f, 86f);
                if (refs.playBgImage != null)
                {
                    ApplyPillStyle(refs.playBgImage, uiPillSprite, 86f);
                    refs.playBgImage.color = Color.white;
                }
                if (refs.playLabel != null)
                {
                    refs.playLabel.color = refs.accentTextColor;
                    refs.playLabel.text = "PLAY";
                    refs.playLabel.fontSize = 28f;
                }
                if (refs.playArrowLayout != null)
                {
                    refs.playArrowLayout.preferredWidth = 26f;
                    refs.playArrowLayout.preferredHeight = 26f;
                }
            }

            if (refs.playArrowImage != null)
                refs.playArrowImage.color = refs.accentTextColor;
            if (refs.playRect != null && refs.playRect.gameObject.activeInHierarchy)
                LayoutRebuilder.ForceRebuildLayoutImmediate(refs.playRect);
        }
    }

    bool ResumeSavedChallengeRun(ChallengeMode mode)
    {
        if (!TryGetSavedChallengeSnapshot(mode, out ChallengeLevelSnapshot snap))
            return false;

        SaveUnfinishedCampaignSnapshot();
        hasInMemoryCampaignSession = false;

        ResetLevelTransitionEffects();
        CancelEraserSelection();
        CloseChallengeTransitionOverlays();

        DestroyLevelSnakes();
        ResetBoardGrid();

        selectedChallengeMode = mode;
        activeChallengeMode = mode;
        activeChallengePatternIndex = snap.patternIndex;
        activeChallengeSeed = snap.seed;
        activeDailyChallengeDateKey = mode == ChallengeMode.Daily
            ? (!string.IsNullOrEmpty(snap.dateKey) ? snap.dateKey : GetDateKey(System.DateTime.Now))
            : null;
        challengeTapCount = snap.challengeTapCount;
        levelElapsedTime = snap.elapsedTimeSeconds;
        currentFailReason = FailReason.OutOfLives;
        isChallengeMode = true;
        isChallengeRunTerminated = false;
        isCurrentChallengeUnlocked = true;
        isPaused = false;
        isGridGuideActiveThisLevel = snap.isGridGuideActive;
        halfTimePopupShown = snap.halfTimePopupShown;

        currentCols = snap.cols;
        currentRows = snap.rows;
        currentSpacing = snap.spacing > 0.05f ? snap.spacing : (5.5f / Mathf.Max(currentCols, currentRows - 1));
        currentOriginOffset = snap.originOffset;

        lives = mode == ChallengeMode.ZeroHearts
            ? 0
            : mode == ChallengeMode.OneHeartSurvival || mode == ChallengeMode.MoveMaster
                ? Mathf.Clamp(snap.remainingHearts, 1, 1)
                : Mathf.Clamp(snap.remainingHearts, 1, 3);
        LoadProgress(false);
        UpdateHeartsUI();
        UpdateCoinAndHintUI();
        RefreshBoosterBadges();

        string modeTitle = GetChallengeModeLabel(mode);
        UpdateTopLevelDifficultyHeader(modeTitle, false, string.Empty);
        if (modeSubtitleText != null)
            modeSubtitleText.text = modeTitle;

        totalTimerDuration = snap.totalTimerDuration;
        timeRemaining = snap.remainingTimeSeconds;
        isTimerRemovedForCurrentRun = snap.isTimerRemovedForCurrentRun;
        isTimerActive = snap.isTimerActive && !isTimerRemovedForCurrentRun;
        isTimerActiveForCurrentRun = (mode == ChallengeMode.OneMinuteRush) && snap.isTimerActive;
        if (timerPillObj != null) timerPillObj.SetActive(isTimerActive);
        if (isTimerActive) UpdateTimerUI();

        bool[,] occupied = new bool[currentCols, currentRows];
        List<Vector2Int> remainingCells = new List<Vector2Int>();
        float snakeWidth = GetGameplaySnakeWidth(currentCols, currentSpacing);

        foreach (SavedCampaignSnake sData in snap.remainingSnakes)
        {
            if (sData == null || sData.coords == null || sData.coords.Count < 4) continue;
            List<Vector2Int> path = new List<Vector2Int>(sData.coords.Count / 2);
            bool valid = true;
            for (int i = 0; i + 1 < sData.coords.Count; i += 2)
            {
                int cx = sData.coords[i];
                int cy = sData.coords[i + 1];
                if (cx < 0 || cx >= currentCols || cy < 0 || cy >= currentRows || occupied[cx, cy])
                {
                    valid = false;
                    break;
                }
                path.Add(new Vector2Int(cx, cy));
            }
            if (valid && path.Count >= 2)
                SpawnAndRegisterSnake(path, occupied, remainingCells, snakeWidth);
        }

        if (activeSnakes.Count == 0)
        {
            ClearSavedChallengeSnapshot(mode);
            return false;
        }

        List<Vector2Int> allBoardCells = new List<Vector2Int>();
        for (int i = 0; i + 1 < snap.allBoardCoords.Count; i += 2)
            allBoardCells.Add(new Vector2Int(snap.allBoardCoords[i], snap.allBoardCoords[i + 1]));
        if (allBoardCells.Count == 0)
            allBoardCells.AddRange(remainingCells);

        BuildDotsUnderSnakesOnly(allBoardCells, currentSpacing, currentOriginOffset);
        float revealedScale = GetGameplayDotScale(currentSpacing);
        foreach (KeyValuePair<Vector2Int, Transform> kv in gridDots)
        {
            Vector2Int cell = kv.Key;
            bool stillOccupied = cell.x >= 0 && cell.x < currentCols && cell.y >= 0 && cell.y < currentRows && occupied[cell.x, cell.y];
            if (!stillOccupied && kv.Value != null)
                kv.Value.localScale = Vector3.one * revealedScale;
        }

        if (isGridGuideActiveThisLevel)
        {
            RenderGridGuideLinesOnBoard();
            isBoardGridVisible = snap.isBoardGridVisible;
            if (gridGuideLinesContainer != null)
                gridGuideLinesContainer.SetActive(isBoardGridVisible);
        }

        ApplyChallengeCameraFraming(mode);
        activeChallengeInitialSnapshot = new ChallengeLevelSnapshot
        {
            modeId = mode.ToString(),
            patternIndex = snap.patternIndex,
            seed = snap.seed,
            dateKey = activeDailyChallengeDateKey ?? string.Empty,
            cols = currentCols,
            rows = currentRows,
            spacing = currentSpacing,
            originOffset = currentOriginOffset,
            remainingHearts = GetInitialChallengeLives(mode),
            remainingTimeSeconds = snap.totalTimerDuration,
            totalTimerDuration = snap.totalTimerDuration,
            initialSnakeCount = (snap.initialSnakes != null && snap.initialSnakes.Count > 0)
                ? snap.initialSnakes.Count
                : activeSnakes.Count,
            allBoardCoords = new List<int>(snap.allBoardCoords),
            initialSnakes = (snap.initialSnakes != null && snap.initialSnakes.Count > 0)
                ? CloneSnakePathList(snap.initialSnakes)
                : new List<SavedCampaignSnake>()
        };
        initialSnakeCountInLevel = Mathf.Max(activeSnakes.Count, snap.initialSnakeCount);
        UpdateSnakeCounter();
        currentLevelProgressDisplay = targetLevelProgress;
        SetUniformProgressBarFill(levelProgressFill, currentLevelProgressDisplay);
        HideAllTutorialOverlaysImmediate();
        HideLevel2TooltipImmediate();
        PurgeOrphanedBoardCircles();
        UpdateBoosterBarVisibility();
        ConfigureBoardBoundsAndCamera(false);
        RefreshGameplayBannerVisibility();
        return true;
    }

    void BuildDailyChallengeEntryModal(Transform canvasTr)
    {
        Transform existing = canvasTr.Find("DailyChallengeEntryModal");
        if (existing != null) Destroy(existing.gameObject);

        challengeEntryModalObj = new GameObject(
            "DailyChallengeEntryModal", typeof(RectTransform), typeof(Image));
        challengeEntryModalObj.transform.SetParent(canvasTr, false);
        EnsureRedSunburstBackdrop(challengeEntryModalObj);

        GameObject card = new GameObject(
            "ChallengeEntryCard", typeof(RectTransform), typeof(Image), typeof(Shadow), typeof(Outline));
        card.transform.SetParent(challengeEntryModalObj.transform, false);
        Image cardImage = card.GetComponent<Image>();
        ApplyRoundedRectStyle(cardImage, uiRoundedRectSprite, 1.15f);
        cardImage.color = Color.white;
        Outline cardOutline = card.GetComponent<Outline>();
        cardOutline.effectColor = new Color(0.886f, 0.910f, 0.941f, 0.75f);
        cardOutline.effectDistance = new Vector2(1.5f, -1.5f);
        Shadow cardShadow = card.GetComponent<Shadow>();
        cardShadow.effectColor = new Color(0.06f, 0.12f, 0.25f, 0.16f);
        cardShadow.effectDistance = new Vector2(0f, -10f);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = cardRect.anchorMin;
        cardRect.sizeDelta = new Vector2(800f, 640f);

        GameObject titleObject = new GameObject("Title", typeof(RectTransform));
        titleObject.transform.SetParent(card.transform, false);
        challengeEntryTitleText = titleObject.AddComponent<TextMeshProUGUI>();
        StyleBoldTMP(challengeEntryTitleText, 44f, new Color(0.059f, 0.090f, 0.161f));
        challengeEntryTitleText.enableAutoSizing = true;
        challengeEntryTitleText.fontSizeMin = 30f;
        challengeEntryTitleText.fontSizeMax = 44f;
        challengeEntryTitleText.rectTransform.anchoredPosition = new Vector2(0f, 210f);
        challengeEntryTitleText.rectTransform.sizeDelta = new Vector2(680f, 70f);

        GameObject descriptionObject = new GameObject("Description", typeof(RectTransform));
        descriptionObject.transform.SetParent(card.transform, false);
        challengeEntryDescriptionText = descriptionObject.AddComponent<TextMeshProUGUI>();
        StyleBoldTMP(challengeEntryDescriptionText, 25f, new Color(0.39f, 0.44f, 0.52f));
        challengeEntryDescriptionText.text = "Pay 500 Coins or watch a reward ad to enter.";
        challengeEntryDescriptionText.rectTransform.anchoredPosition = new Vector2(0f, 140f);
        challengeEntryDescriptionText.rectTransform.sizeDelta = new Vector2(700f, 52f);

        GameObject closeButton = new GameObject(
            "CloseButton", typeof(RectTransform), typeof(Button), typeof(Image));
        closeButton.transform.SetParent(card.transform, false);
        Button close = closeButton.GetComponent<Button>();
        Image closeImage = closeButton.GetComponent<Image>();
        ApplyCircleStyle(closeImage);
        closeImage.color = new Color(0.945f, 0.961f, 0.976f);
        RectTransform closeRect = closeButton.GetComponent<RectTransform>();
        closeRect.anchorMin = new Vector2(1f, 1f);
        closeRect.anchorMax = closeRect.anchorMin;
        closeRect.anchoredPosition = new Vector2(-34f, -34f);
        closeRect.sizeDelta = new Vector2(52f, 52f);
        TextMeshProUGUI closeText = CreateHomeText(
            closeButton.transform, "CloseText", "×", 32f, new Color(0.20f, 0.25f, 0.33f),
            Vector2.zero, new Vector2(48f, 48f));
        closeText.fontStyle = FontStyles.Bold;
        close.onClick.AddListener(() =>
        {
            pendingNewChallengeGamePurchase = false;
            challengeEntryModalObj.SetActive(false);
            isPaused = true;
        });

        GameObject coinButtonObject = CreatePillButton(
            card.transform, "Play500CoinsBtn", "500 Coins", new Color(0.145f, 0.388f, 0.922f),
            Color.white, new Vector2(0f, 42f), new Vector2(660f, 112f), 38f, false);
        challengeEntryCoinButton = coinButtonObject.GetComponent<Button>();
        challengeEntryCoinButtonImage = coinButtonObject.GetComponent<Image>();
        challengeEntryCoinText = coinButtonObject.GetComponentInChildren<TextMeshProUGUI>();
        AddCoinIconToButton(coinButtonObject);
        challengeEntryCoinButton.onClick.AddListener(() =>
        {
            if (playerCoins < 500)
            {
                RefreshChallengeEntryModal();
                ShowChallengeEntryToast("Not enough coins! Watch Reward Ad.");
                return;
            }

            bool startingFreshNewGame = pendingNewChallengeGamePurchase;
            pendingNewChallengeGamePurchase = false;
            playerCoins -= 500;
            UpdateCoinAndHintUI();
            CompleteChallengeEntryUnlock(selectedChallengeMode, startingFreshNewGame);
        });

        GameObject adButtonObject = CreatePillButton(
            card.transform, "PlayRewardAdBtn", "Watch Reward Ad", new Color(0.063f, 0.725f, 0.506f),
            Color.white, new Vector2(0f, -92f), new Vector2(660f, 112f), 36f, false);
        Button adButton = adButtonObject.GetComponent<Button>();
        adButton.onClick.AddListener(() =>
        {
            ChallengeMode targetMode = selectedChallengeMode;
            bool startingFreshNewGame = pendingNewChallengeGamePurchase;
            PlaySimulatedVideoAd(() =>
            {
                pendingNewChallengeGamePurchase = false;
                CompleteChallengeEntryUnlock(targetMode, startingFreshNewGame);
            });
        });

        GameObject statusObject = new GameObject("Status", typeof(RectTransform));
        statusObject.transform.SetParent(card.transform, false);
        challengeEntryStatusText = statusObject.AddComponent<TextMeshProUGUI>();
        StyleBoldTMP(challengeEntryStatusText, 24f, new Color(0.75f, 0.20f, 0.20f));
        challengeEntryStatusText.rectTransform.anchoredPosition = new Vector2(0f, -220f);
        challengeEntryStatusText.rectTransform.sizeDelta = new Vector2(700f, 52f);

        challengeEntryModalObj.SetActive(false);
    }

    public void OpenDailyChallengeEntryModal()
    {
        RequestChallengeRun(ChallengeMode.Daily);
    }

    void RefreshChallengeEntryModal()
    {
        if (challengeEntryTitleText != null)
        {
            string modeLabel = GetChallengeModeLabel(selectedChallengeMode);
            challengeEntryTitleText.text = pendingNewChallengeGamePurchase
                ? modeLabel + " - New Game"
                : modeLabel;
        }
        if (challengeEntryDescriptionText != null)
        {
            challengeEntryDescriptionText.text = pendingNewChallengeGamePurchase
                ? "Pay 500 Coins or watch a reward ad to start a new puzzle."
                : "Pay 500 Coins or watch a reward ad to enter.";
        }
        if (challengeEntryCoinText != null)
        {
            challengeEntryCoinText.text = "500 Coins";
            challengeEntryCoinText.color = playerCoins < 500
                ? new Color(0.29f, 0.33f, 0.40f)
                : Color.white;
        }
        if (challengeEntryCoinButtonImage != null)
            challengeEntryCoinButtonImage.color = playerCoins < 500
                ? new Color(0.796f, 0.835f, 0.886f)
                : new Color(0.145f, 0.388f, 0.922f);
        if (challengeEntryStatusText != null)
            challengeEntryStatusText.text = string.Empty;
        if (challengeEntryToastRoutine != null)
        {
            StopCoroutine(challengeEntryToastRoutine);
            challengeEntryToastRoutine = null;
        }
    }

    void ShowChallengeEntryToast(string message)
    {
        PlayBlockedSound();
        if (challengeEntryStatusText == null) return;
        challengeEntryStatusText.text = message;
        int version = ++challengeEntryToastVersion;
        challengeEntryToastRoutine = StartCoroutine(ClearChallengeEntryToast(version));
    }

    IEnumerator ClearChallengeEntryToast(int version)
    {
        yield return new WaitForSecondsRealtime(2.5f);
        if (version == challengeEntryToastVersion && challengeEntryStatusText != null)
            challengeEntryStatusText.text = string.Empty;
        challengeEntryToastRoutine = null;
    }

    string GetDailyChallengeTag()
    {
        return System.DateTime.Now
            .ToString("MMM dd", System.Globalization.CultureInfo.InvariantCulture)
            .ToUpperInvariant();
    }

    string GetDateKey(System.DateTime date)
    {
        return date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
    }

    static string GetDailyYyyymmdd(System.DateTime date)
    {
        return date.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);
    }

    bool HasClaimedFreeDailyRunToday(System.DateTime date)
    {
        string yyyymmdd = GetDailyYyyymmdd(date);
        if (PlayerPrefs.GetInt(PrefDailyFreeClaimedPrefix + yyyymmdd, 0) == 1)
            return true;
        return IsDailyChallengeCompleted(date);
    }

    int GetDailyChallengeRunIndexToday(System.DateTime date)
    {
        return Mathf.Max(0, PlayerPrefs.GetInt(PrefDailyRunIndexPrefix + GetDailyYyyymmdd(date), 0));
    }

    bool IsDailyChallengeCompleted(System.DateTime date)
    {
        string yyyymmdd = GetDailyYyyymmdd(date);
        if (PlayerPrefs.GetInt(PrefDailyCompletedPrefix + yyyymmdd, 0) == 1)
            return true;
        string legacyKey = GetDateKey(date);
        return PlayerPrefs.GetInt(PrefDailyCompletedPrefix + legacyKey, 0) == 1;
    }

    void BuildEraserModal(Transform canvasTr)
    {
        Transform existing = canvasTr.Find("EraserModal");
        if (existing != null) Destroy(existing.gameObject);

        eraserModalObj = new GameObject("EraserModal", typeof(RectTransform), typeof(Image));
        eraserModalObj.transform.SetParent(canvasTr, false);
        EnsureRedSunburstBackdrop(eraserModalObj);

        GameObject card = CreateYellowSunburstModalCard(eraserModalObj.transform, "EraserCard", new Vector2(820f, 780f));
        GameObject titleObject = new GameObject("Title", typeof(RectTransform));
        titleObject.transform.SetParent(card.transform, false);
        TextMeshProUGUI title = titleObject.AddComponent<TextMeshProUGUI>();
        title.text = "Choose an Eraser";
        StyleBoldTMP(title, 54f, new Color(0.08f, 0.15f, 0.27f));
        RectTransform titleRect = titleObject.GetComponent<RectTransform>();
        titleRect.anchoredPosition = new Vector2(0f, 260f);
        titleRect.sizeDelta = new Vector2(720f, 85f);

        GameObject descriptionObject = new GameObject("Description", typeof(RectTransform));
        descriptionObject.transform.SetParent(card.transform, false);
        TextMeshProUGUI description = descriptionObject.AddComponent<TextMeshProUGUI>();
        description.text = "Select a snake to remove from this level.";
        StyleBoldTMP(description, 30f, new Color(0.25f, 0.32f, 0.43f));
        RectTransform descriptionRect = descriptionObject.GetComponent<RectTransform>();
        descriptionRect.anchoredPosition = new Vector2(0f, 195f);
        descriptionRect.sizeDelta = new Vector2(740f, 60f);

        GameObject freeButton = CreateEraserIconButton(
            card.transform, "FreeEraserBtn", new Vector2(0f, 85f), new Vector2(110f, 110f),
            () =>
        {
            if (CanUseFreeEraser())
                BeginEraserSelection(true, 0);
        }, out _, out _, false, false, false);
        eraserFreeButton = freeButton.GetComponent<Button>();

        GameObject adButton = CreatePillButton(
            card.transform, "AdEraserBtn", "Watch Video Ad",
            new Color(0.18f, 0.68f, 0.30f), Color.white,
            new Vector2(0f, -85f), new Vector2(660f, 125f), 40f, true);
        adButton.GetComponent<Button>().onClick.AddListener(() =>
        {
            PlaySimulatedVideoAd(() =>
            {
                rewardEraserCount += 1;
                SaveProgress();
                UpdateCoinAndHintUI();
                RefreshBoosterBadges();
                if (eraserModalObj != null) eraserModalObj.SetActive(false);
                isPaused = false;
            });
        });

        GameObject coinButton = CreatePillButton(
            card.transform, "CoinEraserBtn", "Erase for 100 Coins",
            Color.white, new Color(0.12f, 0.46f, 0.96f),
            new Vector2(0f, -225f), new Vector2(660f, 120f), 38f, false);
        AddCoinIconToButton(coinButton);
        eraserCoinButtonText = coinButton.GetComponentInChildren<TextMeshProUGUI>();
        coinButton.GetComponent<Button>().onClick.AddListener(() =>
        {
            if (playerCoins >= 100)
            {
                playerCoins -= 100;
                rewardEraserCount += 1;
                SaveProgress();
                UpdateCoinAndHintUI();
                RefreshBoosterBadges();
                PlayBoosterSound();
                if (eraserModalObj != null) eraserModalObj.SetActive(false);
                isPaused = false;
            }
            else if (eraserCoinButtonText != null)
            {
                PlayBlockedSound();
                eraserCoinButtonText.text = $"Need 100 Coins ({playerCoins})";
            }
        });

        GameObject closeButton = CreateBorderlessTextButton(
            card.transform, "CloseEraserBtn", "Close",
            new Color(0.16f, 0.10f, 0.02f), new Vector2(0f, -330f), new Vector2(380f, 75f), 38f);
        closeButton.GetComponent<Button>().onClick.AddListener(CloseEraserModal);

        eraserModalObj.SetActive(false);
        UpdateEraserAvailabilityUI();
    }

    void OpenEraserModal()
    {
        if (eraserModalObj == null) return;

        isPaused = true;
        UpdateEraserAvailabilityUI();
        if (eraserCoinButtonText != null)
            eraserCoinButtonText.text = "Erase for 100 Coins";
        eraserModalObj.SetActive(true);
        eraserModalObj.transform.SetAsLastSibling();
    }

    bool CanUseFreeEraser()
    {
        return rewardEraserCount > 0;
    }

    int GetCurrentEraserUseToken()
    {
        return isChallengeMode ? -Mathf.Max(1, challengeRunCount) : Mathf.Max(1, currentLevel);
    }

    void UpdateEraserAvailabilityUI()
    {
        RefreshBoosterBadges();
    }

    void BeginTutorialCleanSelection()
    {
        BeginEraserSelection(true, 0);
        if (rewardEraserCount > 0)
            pendingRewardEraserUse = true;
    }

    void BeginEraserSelection(bool useFreeEraser, int coinCost)
    {
        pendingFreeEraserUse = useFreeEraser;
        pendingRewardEraserUse = useFreeEraser && rewardEraserCount > 0;
        pendingEraserCoinCost = coinCost;
        isEraserSelectionActive = true;
        isPaused = false;
        if (eraserModalObj != null)
            eraserModalObj.SetActive(false);
        if (eraserButtonBackground != null)
            eraserButtonBackground.color = new Color(1f, 0.78f, 0.72f);
        PlayBoosterSound();
    }

    void OnEraserButtonPressed()
    {
        if (isPaused) return;
        TriggerHaptic(false);
        if (isEraserSelectionActive)
        {
            CancelEraserSelection();
            return;
        }

        if (rewardEraserCount > 0)
        {
            BeginEraserSelection(true, 0);
            return;
        }

        OpenEraserModal();
    }

    void EraseSelectedSnake(SnakeController snake)
    {
        if (!isEraserSelectionActive || snake == null || snake.isMoving || snake.isCleared)
            return;

        if (pendingEraserCoinCost > playerCoins)
        {
            PlayBlockedSound();
            CancelEraserSelection();
            OpenEraserModal();
            if (eraserCoinButtonText != null)
                eraserCoinButtonText.text = $"Need 100 Coins ({playerCoins})";
            return;
        }

        if (pendingFreeEraserUse)
        {
            if (pendingRewardEraserUse || rewardEraserCount > 0)
            {
                rewardEraserCount = Mathf.Max(0, rewardEraserCount - 1);
                PlayerPrefs.SetInt(PrefCleanCountKey, rewardEraserCount);
                PlayerPrefs.Save();
            }
            else
            {
                eraserFreeUseLevel = GetCurrentEraserUseToken();
            }
        }
        if (pendingEraserCoinCost > 0)
            playerCoins -= pendingEraserCoinCost;

        CancelEraserSelection();
        MarkCampaignMovePerformed();
        SaveProgress();
        UpdateCoinAndHintUI();
        RefreshBoosterBadges();
        PlayEraseSound();
        snake.EraseImmediately();
        SaveUnfinishedActiveRunSnapshot();
    }

    void CancelEraserSelection()
    {
        isEraserSelectionActive = false;
        pendingFreeEraserUse = false;
        pendingRewardEraserUse = false;
        pendingEraserCoinCost = 0;
        if (eraserButtonBackground != null)
            eraserButtonBackground.color = Color.white;
    }

    void CloseEraserModal()
    {
        if (eraserModalObj != null)
            eraserModalObj.SetActive(false);
        isPaused = false;
    }

    void BuildMultiplayerComingSoonModal(Transform canvasTr)
    {
        Transform existing = canvasTr.Find("MultiplayerModal");
        if (existing != null) Destroy(existing.gameObject);

        multiplayerModalObj = new GameObject("MultiplayerModal", typeof(RectTransform), typeof(Image));
        multiplayerModalObj.transform.SetParent(canvasTr, false);
        EnsureRedSunburstBackdrop(multiplayerModalObj);

        GameObject card = CreateCleanWhiteModalCard(multiplayerModalObj.transform, "MultiplayerCard", new Vector2(760f, 620f));

        GameObject tObj = new GameObject("Title");
        tObj.transform.SetParent(card.transform, false);
        TextMeshProUGUI tt = tObj.AddComponent<TextMeshProUGUI>();
        tt.text = "Play with Friends";
        StyleBoldTMP(tt, 58f, new Color(0.08f, 0.15f, 0.27f));
        RectTransform tRt = tObj.GetComponent<RectTransform>();
        tRt.anchoredPosition = new Vector2(0f, 110f);
        tRt.sizeDelta = new Vector2(680f, 85f);

        GameObject messageObject = new GameObject("ComingSoon");
        messageObject.transform.SetParent(card.transform, false);
        TextMeshProUGUI message = messageObject.AddComponent<TextMeshProUGUI>();
        message.text = "Coming Soon";
        StyleBoldTMP(message, 44f, new Color(0.20f, 0.42f, 0.68f));
        RectTransform messageRect = messageObject.GetComponent<RectTransform>();
        messageRect.anchoredPosition = new Vector2(0f, 0f);
        messageRect.sizeDelta = new Vector2(680f, 75f);

        GameObject closeBtn = CreateBorderlessTextButton(card.transform, "CloseMpBtn", "Back to Home", new Color(0.12f, 0.20f, 0.32f), new Vector2(0f, -155f), new Vector2(460f, 80f), 40f);
        closeBtn.GetComponent<Button>().onClick.AddListener(() =>
        {
            multiplayerModalObj.SetActive(false);
        });

        multiplayerModalObj.SetActive(false);
    }

    public void OpenMultiplayerComingSoonModal()
    {
        if (multiplayerModalObj != null)
        {
            multiplayerModalObj.SetActive(true);
            multiplayerModalObj.transform.SetAsLastSibling();
        }
    }

    void PrepareChallengeRunSeedAndVariant(
        ChallengeMode mode,
        System.DateTime now,
        out int variantIdx,
        out int challengeSeed,
        out int seedPrimaryIndex,
        out int seedSecondaryIndex,
        out string boardSourceKey)
    {
        if (mode == ChallengeMode.OneMinuteRush)
        {
            int runIndex = LevelSeedGuard.AllocatePlayCounter(PrefRushRunIndexKey);
            int lastPattern = PlayerPrefs.GetInt(PrefRushLastPatternKey, -1);
            challengeSeed = LevelSeedGuard.MixSeed(LevelSeedGuard.RushSalt, runIndex, 101);
            variantIdx = Mathf.Abs(runIndex * 3 + (challengeSeed % 7) + 1) % 10;
            if (variantIdx == lastPattern)
                variantIdx = (variantIdx + 1) % 10;

            PlayerPrefs.SetInt(PrefRushLastPatternKey, variantIdx);
            PlayerPrefs.Save();

            seedPrimaryIndex = runIndex;
            seedSecondaryIndex = 101;
            boardSourceKey = $"R:{runIndex}";
            return;
        }

        if (mode == ChallengeMode.ZeroHearts)
        {
            int runIndex = LevelSeedGuard.AllocatePlayCounter(PrefZeroRunIndexKey);
            int lastPattern = PlayerPrefs.GetInt(PrefZeroLastPatternKey, -1);
            challengeSeed = LevelSeedGuard.MixSeed(LevelSeedGuard.ZeroHeartsSalt, runIndex, 202);
            variantIdx = Mathf.Abs(runIndex * 5 + (challengeSeed % 5) + 1) % 6;
            if (variantIdx == lastPattern)
                variantIdx = (variantIdx + 1) % 6;

            PlayerPrefs.SetInt(PrefZeroLastPatternKey, variantIdx);
            PlayerPrefs.Save();

            seedPrimaryIndex = runIndex;
            seedSecondaryIndex = 202;
            boardSourceKey = $"Z:{runIndex}";
            return;
        }

        int baseDateSeed = now.Year * 10000 + now.Month * 100 + now.Day;
        if (mode == ChallengeMode.Daily)
        {
            string yyyymmdd = GetDailyYyyymmdd(now);
            int dailyRunIdx = LevelSeedGuard.AllocatePlayCounter(PrefDailyRunIndexPrefix + yyyymmdd);
            int dailyPattern = (GetDailySilhouetteIndex(baseDateSeed) + Mathf.Max(0, dailyRunIdx - 1)) % 20;
            variantIdx = dailyPattern;
            challengeSeed = LevelSeedGuard.MixSeed(LevelSeedGuard.DailySalt, baseDateSeed, dailyRunIdx);
            seedPrimaryIndex = baseDateSeed;
            seedSecondaryIndex = dailyRunIdx;
            boardSourceKey = $"D:{baseDateSeed}:{dailyRunIdx}";
            return;
        }

        int otherRunIndex = LevelSeedGuard.AllocatePlayCounter($"Challenge_RunCounter_{mode}");
        uint otherSalt = GetChallengeModeSalt(mode);
        int otherSecondary = mode == ChallengeMode.OneHeartSurvival ? 303 : 404;
        variantIdx = otherRunIndex % 6;
        challengeSeed = LevelSeedGuard.MixSeed(otherSalt, otherRunIndex, otherSecondary);
        seedPrimaryIndex = otherRunIndex;
        seedSecondaryIndex = otherSecondary;
        boardSourceKey = $"M{(int)mode}:{otherRunIndex}";
    }

    static uint GetChallengeModeSalt(ChallengeMode mode)
    {
        switch (mode)
        {
            case ChallengeMode.Daily: return LevelSeedGuard.DailySalt;
            case ChallengeMode.OneMinuteRush: return LevelSeedGuard.RushSalt;
            case ChallengeMode.ZeroHearts: return LevelSeedGuard.ZeroHeartsSalt;
            case ChallengeMode.OneHeartSurvival: return LevelSeedGuard.OneHeartSalt;
            default: return LevelSeedGuard.MoveMasterSalt;
        }
    }

    public void StartChallengeGameplay(bool advancePatternSeed)
    {
        StartChallengeGameplay(advancePatternSeed, ChallengeMode.Daily);
    }

    void StartChallengeGameplay(bool advancePatternSeed, ChallengeMode mode)
    {

        if (!advancePatternSeed
            && ((activeChallengeInitialSnapshot != null && activeChallengeInitialSnapshot.modeId == mode.ToString())
                || (activeChallengeMode == mode && activeChallengeSeed != 0)))
        {
            activeChallengeMode = mode;
            RestartCurrentChallengeSameBoard();
            return;
        }

        SaveUnfinishedCampaignSnapshot();
        if (isChallengeMode && activeChallengeMode != mode)
            SaveUnfinishedChallengeSnapshot();
        hasInMemoryCampaignSession = false;
        activeChallengeInitialSnapshot = null;

        ResetLevelTransitionEffects();
        CancelEraserSelection();
        CloseChallengeTransitionOverlays();

        if (advancePatternSeed)
        {
            challengeRunCount++;
            SaveProgress();
        }

        selectedChallengeMode = mode;
        activeChallengeMode = mode;
        challengeTapCount = 0;
        levelElapsedTime = 0f;
        currentFailReason = FailReason.OutOfLives;
        isChallengeMode = true;
        isChallengeRunTerminated = false;
        isPaused = false;
        isGridGuideActiveThisLevel = false;
        halfTimePopupShown = false;
        defaultOrthoSize = 5.5f;
        minOrthoSize = 2.2f;
        maxOrthoSize = 7.2f;
        ResetCameraZoom();
        ClearSavedChallengeSnapshot(mode);

        DestroyLevelSnakes();
        ResetBoardGrid();

        lives = mode == ChallengeMode.ZeroHearts
            ? 0
            : mode == ChallengeMode.OneHeartSurvival || mode == ChallengeMode.MoveMaster
                ? 1
                : 3;
        LoadProgress(false);
        UpdateHeartsUI();
        UpdateCoinAndHintUI();
        RefreshBoosterBadges();

        System.DateTime now = System.DateTime.Now;
        activeDailyChallengeDateKey = mode == ChallengeMode.Daily ? GetDateKey(now) : null;
        string modeTitle = GetChallengeModeLabel(mode);
        UpdateTopLevelDifficultyHeader(modeTitle, false, string.Empty);
        if (modeSubtitleText != null)
            modeSubtitleText.text = modeTitle;

        totalTimerDuration = mode == ChallengeMode.Daily ? 180f : mode == ChallengeMode.OneMinuteRush ? 60f : 0f;
        timeRemaining = totalTimerDuration;
        isTimerActive = totalTimerDuration > 0f;
        isTimerActiveForCurrentRun = (mode == ChallengeMode.OneMinuteRush);
        isTimerRemovedForCurrentRun = false;
        if (timerPillObj != null) timerPillObj.SetActive(isTimerActive);
        if (isTimerActive) UpdateTimerUI();

        PrepareChallengeRunSeedAndVariant(
            mode,
            now,
            out int variantIdx,
            out int challengeSeed,
            out int seedPrimaryIndex,
            out int seedSecondaryIndex,
            out string boardSourceKey);
        activeChallengePatternIndex = variantIdx;
        activeChallengeSeed = challengeSeed;
        GenerateChallengeModeMaze(
            mode,
            variantIdx,
            challengeSeed,
            seedPrimaryIndex,
            seedSecondaryIndex,
            boardSourceKey);
        if (mode == ChallengeMode.Daily && activeSnakes.Count == 0)
        {
            isChallengeMode = false;
            OpenChallengesScreen();
            ShowHomeNotice("Daily Challenge Unavailable", "Could not initialize today's puzzle board.");
            return;
        }
        CaptureInitialChallengeSnapshot(mode);
        initialSnakeCountInLevel = activeSnakes.Count;
        ResetLevelProgress();
        UpdateSnakeCounter();
        HideAllTutorialOverlaysImmediate();
        HideLevel2TooltipImmediate();
        PurgeOrphanedBoardCircles();
        UpdateBoosterBarVisibility();
        ConfigureBoardBoundsAndCamera(true);
        RefreshGameplayBannerVisibility();
    }

    public void OpenHomeScreen()
    {
        StopBoardIntroIfRunning();
        HideAllTutorialOverlaysImmediate();
        HideLevel2TooltipImmediate();
        PurgeOrphanedBoardCircles();
        HideLevel2TooltipImmediate();
        PurgeOrphanedBoardCircles();
        SaveUnfinishedActiveRunSnapshot();
        isPaused = true;
        UpdateCoinAndHintUI();
        RefreshHomeDashboard();
        RefreshFreeGiftPanel();
        if (dailyRewardsScreenObj != null) dailyRewardsScreenObj.SetActive(false);
        if (profileScreenObj != null) profileScreenObj.SetActive(false);
        if (dailySaturdayModalObj != null) dailySaturdayModalObj.SetActive(false);
        if (dailyRewardRevealedModalObj != null) dailyRewardRevealedModalObj.SetActive(false);
        if (freeGiftPanelObj != null) freeGiftPanelObj.SetActive(false);
        if (getFreeCoinsModalObj != null) getFreeCoinsModalObj.SetActive(false);
        if (challengeEntryModalObj != null)
            challengeEntryModalObj.SetActive(false);
        if (challengesScreenObj != null)
            challengesScreenObj.SetActive(false);
        if (homeScreenObj != null)
        {
            SetHomeNavigationActive(homeNavItemsTransform, "HomeTab");
            homeScreenObj.SetActive(true);
            homeScreenObj.transform.SetAsLastSibling();
        }
        RefreshGameplayBannerVisibility();
    }

    void OpenChallengesScreen()
    {
        StopBoardIntroIfRunning();
        HideAllTutorialOverlaysImmediate();
        HideLevel2TooltipImmediate();
        PurgeOrphanedBoardCircles();
        HideLevel2TooltipImmediate();
        PurgeOrphanedBoardCircles();
        SaveUnfinishedActiveRunSnapshot();
        isPaused = true;
        if (homeScreenObj != null) homeScreenObj.SetActive(false);
        if (dailyRewardsScreenObj != null) dailyRewardsScreenObj.SetActive(false);
        if (profileScreenObj != null) profileScreenObj.SetActive(false);
        if (dailySaturdayModalObj != null) dailySaturdayModalObj.SetActive(false);
        if (dailyRewardRevealedModalObj != null) dailyRewardRevealedModalObj.SetActive(false);
        if (challengesScreenObj == null) return;
        RefreshChallengeCardsUI();
        RefreshHomeDashboard();
        challengesScreenObj.SetActive(true);
        challengesScreenObj.transform.SetAsLastSibling();
        RefreshGameplayBannerVisibility();
    }

    string GetChallengeModeLabel(ChallengeMode mode)
    {
        switch (mode)
        {
            case ChallengeMode.OneMinuteRush: return "1-Minute Rush";
            case ChallengeMode.ZeroHearts: return "Zero Hearts";
            case ChallengeMode.OneHeartSurvival: return "1-Heart Survival";
            case ChallengeMode.MoveMaster: return "Move Master";
            default: return "Daily Challenge";
        }
    }

    public bool RegisterChallengeTap()
    {
        if (!isChallengeMode || activeChallengeMode != ChallengeMode.MoveMaster)
            return true;

        if (challengeTapCount >= 20)
        {
            isTimerActive = false;
            isChallengeRunTerminated = true;
            ClearSavedChallengeSnapshot(activeChallengeMode);
            currentFailReason = FailReason.OutOfMoves;
            PlayBlockedSound();
            StartCoroutine(ShowGameOverModalAfterDelay(levelGeneration));
            return false;
        }

        challengeTapCount++;
        return true;
    }

    void BuildSimulatedAdOverlay(Transform canvasTr)
    {
        Transform existing = canvasTr.Find("SimulatedAdOverlay");
        if (existing != null) Destroy(existing.gameObject);

        adSimOverlayObj = new GameObject("SimulatedAdOverlay");
        adSimOverlayObj.transform.SetParent(canvasTr, false);
        Image bg = adSimOverlayObj.AddComponent<Image>();
        bg.color = new Color(0.03f, 0.05f, 0.10f, 0.96f);
        RectTransform rt = adSimOverlayObj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.sizeDelta = Vector2.zero;

        GameObject txtObj = new GameObject("AdText");
        txtObj.transform.SetParent(adSimOverlayObj.transform, false);
        adSimTimerText = txtObj.AddComponent<TextMeshProUGUI>();
        StyleBoldTMP(adSimTimerText, 46f, Color.white);
        RectTransform tRt = txtObj.GetComponent<RectTransform>();
        tRt.sizeDelta = new Vector2(800f, 200f);

        adSimOverlayObj.SetActive(false);
    }

    void PlaySimulatedVideoAd(System.Action onRewardGranted)
    {
        StartCoroutine(SimulateVideoAdRoutine(onRewardGranted, levelGeneration));
    }

    IEnumerator SimulateVideoAdRoutine(System.Action onRewardGranted, int generation)
    {
        if (generation != levelGeneration) yield break;

        if (adSimOverlayObj != null)
        {
            adSimOverlayObj.SetActive(true);
            adSimOverlayObj.transform.SetAsLastSibling();
        }

        float remaining = 1.3f;
        while (remaining > 0f)
        {
            if (generation != levelGeneration) yield break;
            if (adSimTimerText != null)
                adSimTimerText.text = $"Video Ad Playing...\n\n<size=34>Reward in {Mathf.CeilToInt(remaining)}s</size>";
            remaining -= Time.unscaledDeltaTime;
            yield return null;
        }

        if (generation != levelGeneration) yield break;
        if (adSimOverlayObj != null) adSimOverlayObj.SetActive(false);
        onRewardGranted?.Invoke();
    }

    GameObject CreateCleanWhiteModalCard(Transform parent, string name, Vector2 size)
    {
        GameObject card = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Shadow), typeof(Outline));
        card.transform.SetParent(parent, false);
        Image img = card.GetComponent<Image>();
        ApplyRoundedRectStyle(img, uiRoundedRectSprite, 1.15f);
        img.color = Color.white;

        Outline outline = card.GetComponent<Outline>();
        outline.effectColor = new Color(0.886f, 0.910f, 0.941f, 0.75f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        Shadow sh = card.GetComponent<Shadow>();
        sh.effectColor = new Color(0.06f, 0.12f, 0.25f, 0.16f);
        sh.effectDistance = new Vector2(0f, -12f);

        RectTransform rt = card.GetComponent<RectTransform>();
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;
        return card;
    }

    GameObject CreatePillButton(Transform parent, string name, string label, Color bgCol, Color txtCol, Vector2 pos, Vector2 size, float fontSize, bool showVideoAdIcon)
    {
        GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(Button), typeof(Image));
        btnObj.transform.SetParent(parent, false);
        Image img = btnObj.GetComponent<Image>();
        ApplyPillStyle(img, uiPillSprite, size.y);
        img.color = bgCol;

        if (bgCol.r > 0.92f && bgCol.g > 0.92f && bgCol.b > 0.92f)
        {
            Outline outline = btnObj.AddComponent<Outline>();
            outline.effectColor = new Color(0.886f, 0.910f, 0.941f, 0.75f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
        }

        Shadow sh = btnObj.AddComponent<Shadow>();
        sh.effectColor = (bgCol.r > 0.9f && bgCol.g > 0.9f && bgCol.b > 0.9f)
            ? new Color(0.06f, 0.12f, 0.25f, 0.08f)
            : new Color(0.05f, 0.15f, 0.35f, 0.22f);
        sh.effectDistance = new Vector2(0f, -6f);

        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        GameObject txtObj = new GameObject("Text", typeof(RectTransform));
        txtObj.transform.SetParent(btnObj.transform, false);
        TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        StyleBoldTMP(tmp, fontSize, txtCol);
        RectTransform tRt = tmp.GetComponent<RectTransform>();
        tRt.anchorMin = Vector2.zero;
        tRt.anchorMax = Vector2.one;
        tRt.sizeDelta = Vector2.zero;
        tRt.anchoredPosition = showVideoAdIcon ? new Vector2(-28f, 0f) : Vector2.zero;

        if (showVideoAdIcon && videoAdIconSprite != null)
        {
            GameObject iconObj = new GameObject("VideoAdIcon", typeof(RectTransform), typeof(Image));
            iconObj.transform.SetParent(btnObj.transform, false);
            Image icImg = iconObj.GetComponent<Image>();
            icImg.sprite = videoAdIconSprite;
            icImg.color = txtCol;
            icImg.preserveAspect = true;
            RectTransform icRt = iconObj.GetComponent<RectTransform>();
            icRt.anchorMin = new Vector2(0.5f, 0.5f);
            icRt.anchorMax = new Vector2(0.5f, 0.5f);
            icRt.anchoredPosition = new Vector2(size.x * 0.30f, 0f);
            icRt.sizeDelta = new Vector2(52f, 42f);
        }

        return btnObj;
    }

    void AddCoinIconToButton(GameObject buttonObject)
    {
        GameObject iconObject = new GameObject(
            "CoinIcon", typeof(RectTransform), typeof(Image));
        iconObject.transform.SetParent(buttonObject.transform, false);
        Image iconImage = iconObject.GetComponent<Image>();
        iconImage.sprite = goldCoinSprite;
        iconImage.color = Color.white;
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = iconRect.anchorMin;
        iconRect.anchoredPosition = new Vector2(-276f, 0f);
        iconRect.sizeDelta = new Vector2(44f, 44f);

        TextMeshProUGUI label = buttonObject.GetComponentInChildren<TextMeshProUGUI>();
        if (label != null)
            label.rectTransform.anchoredPosition = new Vector2(24f, 0f);
    }

    GameObject CreateBorderlessTextButton(Transform parent, string name, string label, Color txtCol, Vector2 pos, Vector2 size, float fontSize)
    {
        GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(Button), typeof(Image));
        btnObj.transform.SetParent(parent, false);
        Image img = btnObj.GetComponent<Image>();
        img.color = Color.clear;

        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        GameObject txtObj = new GameObject("Text", typeof(RectTransform));
        txtObj.transform.SetParent(btnObj.transform, false);
        TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        StyleBoldTMP(tmp, fontSize, txtCol);
        RectTransform tRt = tmp.GetComponent<RectTransform>();
        tRt.anchorMin = Vector2.zero;
        tRt.anchorMax = Vector2.one;
        tRt.sizeDelta = Vector2.zero;

        return btnObj;
    }

    public void TogglePause()
    {
        isPaused = !isPaused;
        if (isPaused)
            SaveUnfinishedActiveRunSnapshot();
        if (pauseModalObj != null)
        {
            pauseModalObj.SetActive(isPaused);
            pauseModalObj.transform.SetAsLastSibling();
        }
    }

    void StyleBoldTMP(TextMeshProUGUI tmp, float size, Color col)
    {
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = col;
        tmp.outlineWidth = 0f;
        tmp.extraPadding = false;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.transform.localScale = Vector3.one;
    }

    GameObject EnsureCardBackground(
        Transform targetText,
        Transform canvasTransform,
        string bgName,
        Vector2 anchor,
        Vector2 pos,
        Vector2 size,
        Sprite sp,
        bool isPill = false)
    {
        Transform existing = canvasTransform.Find(bgName);
        GameObject bgObj = existing != null
            ? existing.gameObject
            : new GameObject(bgName, typeof(RectTransform), typeof(Image));
        bgObj.transform.SetParent(canvasTransform, false);
        bgObj.transform.SetSiblingIndex(targetText.GetSiblingIndex());

        Image img = bgObj.GetComponent<Image>();
        if (img == null) img = bgObj.AddComponent<Image>();
        if (isPill)
            ApplyPillStyle(img, sp, size.y);
        else
            ApplyRoundedRectStyle(img, sp, 1.15f);
        img.color = new Color(0.925f, 0.942f, 0.968f);

        RectTransform rt = bgObj.GetComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return bgObj;
    }

    void ApplyPillStyle(Image img, Sprite sprite, float targetHeight)
    {
        if (img == null) return;
        if (sprite != null) img.sprite = sprite;
        else if (img.sprite == null && uiPillSprite != null) img.sprite = uiPillSprite;
        img.type = Image.Type.Sliced;
        img.preserveAspect = false;
        img.pixelsPerUnitMultiplier = Mathf.Clamp(256f / Mathf.Max(8f, targetHeight), 0.5f, 32f);
    }

    void ApplyRoundedRectStyle(Image img, Sprite sprite, float ppuMultiplier = 1.15f)
    {
        if (img == null) return;
        if (sprite != null) img.sprite = sprite;
        else if (uiRoundedRectSprite != null) img.sprite = uiRoundedRectSprite;
        img.type = Image.Type.Sliced;
        img.preserveAspect = false;
        img.pixelsPerUnitMultiplier = ppuMultiplier;
    }

    void ApplyCircleStyle(Image img, Sprite sprite = null)
    {
        if (img == null) return;
        if (sprite != null) img.sprite = sprite;
        else if (uiCircleSprite != null) img.sprite = uiCircleSprite;
        img.type = Image.Type.Simple;
        img.preserveAspect = true;
    }

    public bool CheckPathClearAndDistance(SnakeController snake, out int freeSteps)
    {
        return EvaluateEscapeMove(snake, out freeSteps).IsValid;
    }

    public bool IsSnakeBlocked(SnakeController snake)
    {
        return !EvaluateEscapeMove(snake, out _).IsValid;
    }

    int GetActiveNonExitingSnakeCount()
    {
        int count = 0;
        for (int i = 0; i < activeSnakes.Count; i++)
        {
            SnakeController sc = activeSnakes[i];
            if (sc != null && !sc.isCleared && !sc.isExiting && sc.gameObject.activeInHierarchy)
                count++;
        }
        return count;
    }

    void ReleaseSnakeFromOccupancyGrid(SnakeController snake)
    {
        if (cellToSnakeGrid == null) return;
        int gridCols = cellToSnakeGrid.GetLength(0);
        int gridRows = cellToSnakeGrid.GetLength(1);
        if (snake != null && snake.gridCells != null)
        {
            for (int i = 0; i < snake.gridCells.Count; i++)
            {
                Vector2Int c = snake.gridCells[i];
                if (c.x >= 0 && c.x < gridCols && c.y >= 0 && c.y < gridRows && cellToSnakeGrid[c.x, c.y] == snake)
                    cellToSnakeGrid[c.x, c.y] = null;
            }
        }
        for (int x = 0; x < gridCols; x++)
        {
            for (int y = 0; y < gridRows; y++)
            {
                SnakeController occupant = cellToSnakeGrid[x, y];
                if (occupant != null && (occupant == snake || occupant.isCleared || occupant.isExiting || !occupant.gameObject.activeInHierarchy))
                    cellToSnakeGrid[x, y] = null;
            }
        }
    }

    public void GetExitViewportBounds(out float centerX, out float centerY, out float exitHalfW, out float exitHalfH)
    {
        Camera cam = Camera.main;
        float halfH = Mathf.Max(defaultOrthoSize, cam != null ? cam.orthographicSize : 5.5f);
        float aspect = cam != null ? Mathf.Max(0.42f, cam.aspect) : 0.5625f;
        centerX = boardWorldCenter.x;
        centerY = boardWorldCenter.y;
        exitHalfW = Mathf.Max(9.5f, boardWorldHalfExtents.x + halfH * aspect + currentSpacing * 2f);
        exitHalfH = Mathf.Max(11.5f, boardWorldHalfExtents.y + halfH + currentSpacing * 2f);
    }

    public MoveResult EvaluateEscapeMove(SnakeController snake, out int freeSteps)
    {
        freeSteps = 0;
        if (snake == null || snake.isCleared || snake.isExiting || !snake.gameObject.activeInHierarchy)
            return MoveResult.AlreadyEscaped(snake != null ? snake.gameObject.name : string.Empty);

        Vector2Int head = snake.GetGridHead();
        Vector2Int direction = snake.GetGridForwardDir();
        int nonExitingRemaining = GetActiveNonExitingSnakeCount();
        if (nonExitingRemaining <= 1 && cellToSnakeGrid != null)
        {
            int gridCols = cellToSnakeGrid.GetLength(0);
            int gridRows = cellToSnakeGrid.GetLength(1);
            for (int x = 0; x < gridCols; x++)
            {
                for (int y = 0; y < gridRows; y++)
                {
                    if (cellToSnakeGrid[x, y] != snake)
                        cellToSnakeGrid[x, y] = null;
                }
            }
        }

        return EscapeRouteGeometry.EvaluateMove(
            snake.gameObject.name,
            new GridCoord(head.x, head.y),
            new GridCoord(direction.x, direction.y),
            currentCols,
            currentRows,
            cell =>
            {
                if (nonExitingRemaining <= 1)
                    return null;

                if (cellToSnakeGrid != null
                    && cell.Col >= 0 && cell.Col < cellToSnakeGrid.GetLength(0)
                    && cell.Row >= 0 && cell.Row < cellToSnakeGrid.GetLength(1))
                {
                    SnakeController occupant = cellToSnakeGrid[cell.Col, cell.Row];
                    if (occupant != null)
                    {
                        if (occupant == snake || occupant.isCleared || occupant.isExiting || !occupant.gameObject.activeInHierarchy)
                        {
                            cellToSnakeGrid[cell.Col, cell.Row] = null;
                            return null;
                        }
                        return occupant.gameObject.name;
                    }
                    return null;
                }

                for (int i = 0; i < activeSnakes.Count; i++)
                {
                    SnakeController other = activeSnakes[i];
                    if (other == null || other == snake || other.isCleared || other.isExiting || !other.gameObject.activeInHierarchy)
                        continue;
                    if (other.gridCells.Contains(new Vector2Int(cell.Col, cell.Row)))
                        return other.gameObject.name;
                }
                return null;
            },
            out freeSteps);
    }

    public void LoadLevel(int level)
    {
        ResetLevelTransitionEffects();
        CancelEraserSelection();
        if (eraserModalObj != null) eraserModalObj.SetActive(false);

        isChallengeMode = false;
        activeChallengeMode = ChallengeMode.Daily;
        challengeTapCount = 0;
        levelElapsedTime = 0f;
        currentFailReason = FailReason.OutOfLives;
        isWinCelebrationActive = false;
        hasMadeCampaignMove = false;
        isPaused = false;
        isGridGuideActiveThisLevel = false;
        halfTimePopupShown = false;
        defaultOrthoSize = 5.5f;
        minOrthoSize = 2.2f;
        maxOrthoSize = 7.2f;
        ResetCameraZoom();
        currentLevel = Mathf.Max(1, level);
        loadedCampaignLevel = currentLevel;
        hasInMemoryCampaignSession = hasStartedCurrentCampaignSession;
        LoadProgress(false);
        SaveProgress();

        if (pauseModalObj != null) pauseModalObj.SetActive(false);
        if (winModalObj != null) winModalObj.SetActive(false);
        if (gameOverModalObj != null) gameOverModalObj.SetActive(false);
        if (praiseFloatingObj != null) praiseFloatingObj.SetActive(false);
        ResetBoardGrid();

        DestroyLevelSnakes();

        lives = 3;
        UpdateHeartsUI();
        UpdateCoinAndHintUI();
        RefreshBoosterBadges();

        UpdateTopLevelDifficultyHeader(
            $"Level {currentLevel}", true, GetCampaignDifficultyLabel(currentLevel));

        // Point 9: Timer active on Level 11+ (02:30)
        if (currentLevel > 10)
        {
            totalTimerDuration = 150f;
            timeRemaining = 150f;
            isTimerActive = true;
            isTimerActiveForCurrentRun = true;
            isTimerRemovedForCurrentRun = false;
            if (timerPillObj != null) timerPillObj.SetActive(true);
            UpdateTimerUI();
        }
        else
        {
            isTimerActive = false;
            isTimerActiveForCurrentRun = false;
            isTimerRemovedForCurrentRun = false;
            if (timerPillObj != null) timerPillObj.SetActive(false);
        }

        if (lastGeneratedLevel != currentLevel)
        {
            lastGeneratedLevel = currentLevel;
            lockedLevelSeed = LevelSeedGuard.MixSeed(LevelSeedGuard.CampaignSalt, currentLevel, 0);
        }

        string levelSource = "DeepInterlock";
        if (currentLevel <= 5)
        {
            if (TryLoadHandcraftedJsonLevel(currentLevel))
            {
                levelSource = "JSON";
            }
            else if (currentLevel == 1)
            {
                BuildTutorialLevel1();
                levelSource = "JSON_Fallback";
            }
            else
            {
                GenerateAddictiveLongSpineMaze(currentLevel, lockedLevelSeed, false);
                levelSource = "DeepInterlock_Fallback";
            }
        }
        else
        {
            GenerateAddictiveLongSpineMaze(currentLevel, lockedLevelSeed, false);
        }

        List<List<Vector2Int>> loadedPaths = CaptureCurrentSnakePathsForAudit();
        if (currentLevel <= 5 && loadedPaths.Count > 0)
        {
            ulong handcraftedSig = LevelSeedGuard.ComputeBoardSignature(0, currentCols, currentRows, loadedPaths);
            LevelSeedGuard.RecordSignature($"C:{currentLevel}", handcraftedSig);
        }
        AnalyzeMazeDifficultyAndChain(
            loadedPaths, currentCols, currentRows,
            out int dbgFree, out int dbgWaves, out int dbgLongBlockers, out _);
        EvaluateCampaignMazeMetrics(
            loadedPaths, currentCols, currentRows,
            out float dbgInwardPct, out int dbgGatekeepers);
        Debug.Log(
            $"[MainLevel] L{currentLevel} | Snakes={activeSnakes.Count} | InitFree={dbgFree} | Waves={dbgWaves} | InwardOuter={dbgInwardPct:F0}% | Gatekeepers={dbgGatekeepers} | LongRay={dbgLongBlockers} | Source={levelSource}");

        initialSnakeCountInLevel = activeSnakes.Count;
        ResetLevelProgress();
        UpdateSnakeCounter();
        HideAllTutorialOverlaysImmediate();
        HideLevel2TooltipImmediate();
        PurgeOrphanedBoardCircles();
        UpdateBoosterBarVisibility();
        ConfigureBoardBoundsAndCamera(hasStartedCurrentCampaignSession);

        if (currentLevel == 2 && !isChallengeMode && PlayerPrefs.GetInt(PrefTutorialL2TooltipDoneKey, 0) == 0)
        {
            PlayerPrefs.SetInt(PrefTutorialL2TooltipDoneKey, 1);
            PlayerPrefs.Save();
            HandcraftedLevelJson l2Cfg = GetHandcraftedLevelConfig(2);
            ShowLevel2TooltipIfNeeded(l2Cfg != null ? l2Cfg.tutorialHintText : "Clear blocking snakes first!");
        }
    }

    void ResetLevelTransitionEffects()
    {
        levelGeneration++;
        lastDisplayedTimerSeconds = -1;
        lastDisplayedSnakeCount = -1;
        isWinCelebrationActive = false;
        pendingVictoryReady = false;
        pendingVictoryGeneration = -1;
        suppressBoardInputUntilFrame = -1;
        exitingSnakes.Clear();
        StopBoardIntroIfRunning();
        HideAllTutorialOverlaysImmediate();
        HideLevel2TooltipImmediate();
        PurgeOrphanedBoardCircles();
        HideFailToast();
        if (adSimOverlayObj != null)
            adSimOverlayObj.SetActive(false);

        ClearContainerChildren(confettiContainer);
        ClearContainerChildren(winConfettiContainer);
    }

    void ClearContainerChildren(RectTransform container)
    {
        if (container == null) return;
        for (int i = container.childCount - 1; i >= 0; i--)
        {
            Transform piece = container.GetChild(i);
            piece.gameObject.SetActive(false);
            Destroy(piece.gameObject);
        }
    }

    void DestroyLevelSnakes()
    {
        foreach (SnakeController snake in levelSnakes)
        {
            if (snake == null) continue;
            snake.isExiting = false;
            snake.isCleared = true;
            snake.gameObject.SetActive(false);
            Destroy(snake.gameObject);
        }

        levelSnakes.Clear();
        activeSnakes.Clear();
        exitingSnakes.Clear();
        cellToSnakeGrid = null;
        PurgeOrphanedBoardCircles();
    }

    string GetCampaignDifficultyLabel(int level)
    {
        if (level <= 5)
        {
            HandcraftedLevelJson hc = GetHandcraftedLevelConfig(level);
            return (hc != null && !string.IsNullOrEmpty(hc.difficulty)) ? hc.difficulty : "Easy";
        }
        if (level <= 10)
            return "Normal";

        SawtoothSlotJson slot = GetSawtoothSlotConfig(level);
        if (slot != null && !string.IsNullOrEmpty(slot.difficulty))
            return slot.difficulty;
        return ((level - 11) % 4 == 3) ? "Master" : "Hard";
    }

    bool TryLoadHandcraftedJsonLevel(int level)
    {
        if (level > 5)
            return false;

        HandcraftedLevelJson cfg = GetHandcraftedLevelConfig(level);
        if (cfg == null || cfg.cols < 4 || cfg.rows < 4 || cfg.snakes == null || cfg.snakes.Count == 0)
            return false;

        List<List<Vector2Int>> parsedPaths = new List<List<Vector2Int>>(cfg.snakes.Count);
        for (int i = 0; i < cfg.snakes.Count; i++)
        {
            HandcraftedSnakeJson s = cfg.snakes[i];
            if (s == null || s.coords == null || s.coords.Count < 4)
                return false;
            List<Vector2Int> path = new List<Vector2Int>(s.coords.Count / 2);
            for (int c = 0; c + 1 < s.coords.Count; c += 2)
                path.Add(new Vector2Int(s.coords[c], s.coords[c + 1]));
            parsedPaths.Add(path);
        }

        if (!IsCarvedSnakeOrderSolvable(parsedPaths, cfg.cols, cfg.rows)
            || !SimulateFullPeel(parsedPaths, cfg.cols, cfg.rows, out _, out _, out _, out _))
            return false;

        currentCols = cfg.cols;
        currentRows = cfg.rows;
        currentSpacing = (currentCols <= 5 && currentRows <= 6)
            ? 0.86f
            : (5.5f / Mathf.Max(currentCols, currentRows));
        float snakeWidth = GetGameplaySnakeWidth(currentCols, currentSpacing);
        currentOriginOffset = new Vector2(
            (currentCols - 1) * currentSpacing * 0.5f,
            (currentRows - 1) * currentSpacing * 0.5f + 0.22f);

        bool[,] occupied = new bool[currentCols, currentRows];
        List<Vector2Int> allCells = new List<Vector2Int>();
        for (int i = 0; i < parsedPaths.Count; i++)
            SpawnAndRegisterSnake(parsedPaths[i], occupied, allCells, snakeWidth);

        BuildDotsUnderSnakesOnly(allCells, currentSpacing, currentOriginOffset);
        return activeSnakes.Count > 0;
    }

    void BuildTutorialLevel1()
    {
        currentCols = 5;
        currentRows = 6;
        currentSpacing = 0.85f;
        float snakeWidth = GetGameplaySnakeWidth(currentCols, currentSpacing);
        currentOriginOffset = new Vector2((currentCols - 1) * currentSpacing * 0.5f, (currentRows - 1) * currentSpacing * 0.5f + 0.22f);

        bool[,] occupied = new bool[currentCols, currentRows];
        List<Vector2Int> allCells = new List<Vector2Int>();

        SpawnAndRegisterSnake(new List<Vector2Int> {
            new Vector2Int(1, 4), new Vector2Int(1, 3), new Vector2Int(1, 2), new Vector2Int(1, 1)
        }, occupied, allCells, snakeWidth);

        SpawnAndRegisterSnake(new List<Vector2Int> {
            new Vector2Int(2, 4), new Vector2Int(2, 3), new Vector2Int(2, 2), new Vector2Int(2, 1)
        }, occupied, allCells, snakeWidth);

        SpawnAndRegisterSnake(new List<Vector2Int> {
            new Vector2Int(3, 1), new Vector2Int(3, 2), new Vector2Int(3, 3), new Vector2Int(3, 4)
        }, occupied, allCells, snakeWidth);

        BuildDotsUnderSnakesOnly(allCells, currentSpacing, currentOriginOffset);
    }

    static int GetChallengeShapeId(ChallengeMode mode, int variantIdx)
    {
        if (mode == ChallengeMode.OneMinuteRush)
        {
            int[] rushShapeIds = { 0, 6, 3, 7, 4, 2, 1, 8, 9, 11 };
            return rushShapeIds[((variantIdx % rushShapeIds.Length) + rushShapeIds.Length) % rushShapeIds.Length];
        }
        if (mode == ChallengeMode.ZeroHearts)
        {
            int[] zhShapeIds = { 9, 5, 2, 8, 4, 10 };
            return zhShapeIds[((variantIdx % zhShapeIds.Length) + zhShapeIds.Length) % zhShapeIds.Length];
        }
        if (mode == ChallengeMode.Daily)
        {
            if ((variantIdx % 2) == 0) return 0;
            int[] dailyShapeIds = { 1, 3, 6, 7, 4, 10, 11, 2, 8, 9 };
            int idx = ((variantIdx / 2) % dailyShapeIds.Length + dailyShapeIds.Length) % dailyShapeIds.Length;
            return dailyShapeIds[idx];
        }
        int[] otherShapeIds = { 9, 5, 2, 8, 4, 10 };
        return otherShapeIds[((variantIdx % otherShapeIds.Length) + otherShapeIds.Length) % otherShapeIds.Length];
    }

    void GenerateChallengeModeMaze(
        ChallengeMode mode,
        int variantIdx,
        int challengeSeed,
        int seedPrimaryIndex = 0,
        int seedSecondaryIndex = 0,
        string boardSourceKey = null,
        bool checkDedupe = true)
    {
        TightMazeInterlockGenerator.BoardSpec spec;
        bool[,] mask;
        int maskCells;
        int maxAttempts;

        if (mode == ChallengeMode.OneMinuteRush)
        {
            spec = TightMazeInterlockGenerator.GetOneMinuteRushSpec(variantIdx, out mask, out maskCells);
            maxAttempts = 7;
        }
        else if (mode == ChallengeMode.ZeroHearts || mode == ChallengeMode.OneHeartSurvival || mode == ChallengeMode.MoveMaster)
        {
            spec = TightMazeInterlockGenerator.GetZeroHeartsSpec(variantIdx, out mask, out maskCells);
            maxAttempts = 6;
        }
        else
        {
            spec = TightMazeInterlockGenerator.GetDailyChallengeSpec(variantIdx, out mask, out maskCells);
            maxAttempts = 4;
        }

        int cols = spec.cols;
        int rows = spec.rows;
        int shapeId = GetChallengeShapeId(mode, variantIdx);
        uint modeSalt = GetChallengeModeSalt(mode);

        List<List<Vector2Int>> acceptedPaths = null;
        TightMazeInterlockGenerator.PeelMetrics acceptedMetrics = default;
        int acceptedSeed = challengeSeed;
        ulong acceptedSig = 0ul;

        int maxDedupeAttempts = checkDedupe ? LevelSeedGuard.MaxDedupeRetries : 0;
        for (int dedupeAttempt = 0; dedupeAttempt <= maxDedupeAttempts; dedupeAttempt++)
        {
            int candidateSeed = dedupeAttempt == 0
                ? challengeSeed
                : LevelSeedGuard.MixSeed(modeSalt, seedPrimaryIndex, seedSecondaryIndex + dedupeAttempt * 97);

            List<List<Vector2Int>> candidatePaths = null;
            TightMazeInterlockGenerator.PeelMetrics candidateMetrics = default;
            WithSeededRandomState(candidateSeed, () =>
            {
                candidatePaths = TightMazeInterlockGenerator.GenerateChallengeBoard(
                    spec, mask, maskCells, candidateSeed, maxAttempts, out candidateMetrics);
            });

            if (candidatePaths == null || candidatePaths.Count == 0 || !IsCarvedSnakeOrderSolvable(candidatePaths, cols, rows))
                continue;

            ulong sig = LevelSeedGuard.ComputeBoardSignature(shapeId, cols, rows, candidatePaths);
            acceptedPaths = candidatePaths;
            acceptedMetrics = candidateMetrics;
            acceptedSeed = candidateSeed;
            acceptedSig = sig;

            if (!checkDedupe
                || dedupeAttempt == maxDedupeAttempts
                || string.IsNullOrEmpty(boardSourceKey)
                || !LevelSeedGuard.IsDuplicateForOtherSource(boardSourceKey, sig))
            {
                break;
            }
        }

        if (acceptedPaths == null || acceptedPaths.Count == 0)
        {
            Debug.LogError(
                $"Challenge generation could not satisfy solvable target for {mode} (seed {challengeSeed}).",
                this);
            return;
        }

        activeChallengeSeed = acceptedSeed;
        if (checkDedupe && !string.IsNullOrEmpty(boardSourceKey))
            LevelSeedGuard.RecordSignature(boardSourceKey, acceptedSig);

        Debug.Log(
            $"[ChallengeGen] {mode} v{variantIdx} (Seed={acceptedSeed}) | Grid={cols}x{rows} | Snakes={acceptedPaths.Count} | Fill={acceptedMetrics.fillRatio:P0} | InitFree={acceptedMetrics.initialFreeCount} | Waves={acceptedMetrics.totalWaves} | AvgFree65={acceptedMetrics.avgSimultaneousFreeFirst65Pct:F2} | Stubs2={acceptedMetrics.twoCellStubCount}");

        currentCols = cols;
        currentRows = rows;
        currentSpacing = 5.5f / Mathf.Max(currentCols, currentRows - 1);
        float snakeWidth = GetGameplaySnakeWidth(currentCols, currentSpacing);
        currentOriginOffset = new Vector2(
            (currentCols - 1) * currentSpacing * 0.5f,
            (currentRows - 1) * currentSpacing * 0.5f + 0.20f);

        bool[,] occupied = new bool[currentCols, currentRows];
        List<Vector2Int> allSnakeCells = new List<Vector2Int>(acceptedPaths.Count * 8);
        for (int i = 0; i < acceptedPaths.Count; i++)
            SpawnAndRegisterSnake(acceptedPaths[i], occupied, allSnakeCells, snakeWidth);

        BuildDotsUnderSnakesOnly(allSnakeCells, currentSpacing, currentOriginOffset);
        ApplyChallengeCameraFraming(mode);
    }

    static float GetGameplaySnakeWidth(int cols, float spacing)
    {
        if (cols >= 30) return spacing * 0.335f;
        if (cols >= 16) return spacing * 0.345f;
        if (cols >= 10) return spacing * 0.355f;
        return spacing * 0.38f;
    }

    static float GetGameplayDotScale(float spacing)
    {
        return Mathf.Clamp(spacing * 0.16f, 0.025f, 0.105f);
    }

    int GetDailySilhouetteIndex(int dateSeed)
    {
        int year = Mathf.Clamp(dateSeed / 10000, 2000, 2100);
        int month = Mathf.Clamp((dateSeed / 100) % 100, 1, 12);
        int maxDay = System.DateTime.DaysInMonth(year, month);
        int day = Mathf.Clamp(dateSeed % 100, 1, maxDay);
        System.DateTime d = new System.DateTime(year, month, day);
        int daysSinceRef = (int)(d - new System.DateTime(2025, 1, 1)).TotalDays;
        return ((daysSinceRef % 20) + 20) % 20;
    }

    static readonly string[] KnightPedestalMask =
    {
        "..........###...........",
        ".........#######........",
        ".......############.....",
        ".....###############....",
        "....#################...",
        "..####################..",
        ".#####################..",
        ".#####################..",
        "..###################...",
        "...##################...",
        "............#########...",
        "...........##########...",
        "..........###########...",
        ".........############...",
        "........##############..",
        ".......###############..",
        "......################..",
        ".....##################.",
        "....###################.",
        "...####################.",
        "...####################.",
        "..#####################.",
        "..#####################.",
        "..#####################.",
        "..#####################.",
        "..#####################.",
        "..#####################."
    };

    bool[,] BuildChallengeMask(
        ChallengeMode mode,
        int variantIdx,
        out int cols,
        out int rows,
        out int activeCount)
    {
        if (mode == ChallengeMode.OneMinuteRush)
        {
            int rushIdx = ((variantIdx % 10) + 10) % 10;
            if (rushIdx == 0) // ChessKnight
            {
                rows = KnightPedestalMask.Length;
                cols = KnightPedestalMask[0].Length;
                bool[,] rushMask = new bool[cols, rows];
                activeCount = 0;
                for (int y = 0; y < rows; y++)
                {
                    string rowStr = KnightPedestalMask[rows - 1 - y];
                    for (int x = 0; x < cols; x++)
                    {
                        if (rowStr[x] == '#')
                        {
                            rushMask[x, y] = true;
                            activeCount++;
                        }
                    }
                }
                return rushMask;
            }

            bool widerRush = rushIdx == 6;
            cols = widerRush ? 25 : 24;
            rows = (rushIdx == 2 || rushIdx == 3 || rushIdx == 9) ? 26 : 27;
            bool[,] rushShapeMask = new bool[cols, rows];
            activeCount = 0;
            for (int x = 0; x < cols; x++)
            {
                for (int y = 0; y < rows; y++)
                {
                    if (IsCellInsideRushSilhouette(x, y, cols, rows, rushIdx))
                    {
                        rushShapeMask[x, y] = true;
                        activeCount++;
                    }
                }
            }
            return rushShapeMask;
        }

        if (mode == ChallengeMode.ZeroHearts)
        {
            int zVariant = ((variantIdx % 6) + 6) % 6;
            cols = (zVariant == 4 || zVariant == 5) ? 25 : 24;
            rows = (zVariant == 5) ? 27 : 26;
        }
        else
        {
            // Daily Challenge: Alternating Even Master Labyrinths (~26x34) & Odd Iconic Silhouettes (~34x36)
            if ((variantIdx % 2) == 0)
            {
                cols = 26;
                rows = 34;
                bool[,] fullMask = new bool[cols, rows];
                activeCount = cols * rows;
                for (int x = 0; x < cols; x++)
                    for (int y = 0; y < rows; y++)
                        fullMask[x, y] = true;
                return fullMask;
            }

            int silIdx = (variantIdx / 2) % 10;
            bool extraWideShape = silIdx == 1 || silIdx == 3 || silIdx == 6;
            cols = extraWideShape ? 36 : 34;
            rows = 36;
        }

        bool[,] mask = new bool[cols, rows];
        activeCount = 0;
        for (int x = 0; x < cols; x++)
        {
            for (int y = 0; y < rows; y++)
            {
                bool inside = mode == ChallengeMode.ZeroHearts
                    ? IsCellInsideZeroHeartsMask(x, y, cols, rows, variantIdx)
                    : IsCellInsideDailySilhouette(x, y, cols, rows, (variantIdx / 2) % 10);
                mask[x, y] = inside;
                if (inside) activeCount++;
            }
        }
        return mask;
    }

    bool IsCellInsideRushSilhouette(int x, int y, int cols, int rows, int rushIdx)
    {
        float nx = (x / (float)(cols - 1)) * 2f - 1f;
        float ny = (y / (float)(rows - 1)) * 2f - 1f;
        float ax = Mathf.Abs(nx);

        switch (rushIdx)
        {
            case 1: // Hourglass
                if (Mathf.Abs(ny) > 0.96f) return false;
                if (Mathf.Abs(ny) >= 0.72f) return ax <= 0.92f;
                return ax <= (0.48f + 0.44f * Mathf.Pow(Mathf.Abs(ny), 1.15f));
            case 2: // CrownCrest
                if (ny < -0.90f || ax > 0.92f) return false;
                if (ny <= -0.04f) return ax <= 0.88f + 0.04f * (ny + 0.90f);
                return ny <= (0.34f + 0.58f * Mathf.Abs(Mathf.Cos(nx * Mathf.PI * 1.18f)));
            case 3: // Butterfly
            {
                float uw = (ax - 0.42f) / 0.56f;
                float uh = (ny - 0.32f) / 0.62f;
                bool upper = ny >= -0.14f && (uw * uw + uh * uh) <= 1.0f;
                float lw = (ax - 0.36f) / 0.50f;
                float lh = (ny + 0.48f) / 0.48f;
                bool lower = ny < 0.08f && (lw * lw + lh * lh) <= 1.0f;
                return upper || lower || (ax <= 0.28f && Mathf.Abs(ny) <= 0.92f);
            }
            case 4: // ShieldVault
            {
                if (ny < -0.94f) return false;
                if (ny >= 0.00f)
                {
                    float crest = 0.86f + 0.10f * Mathf.Cos(nx * Mathf.PI);
                    return ax <= 0.90f && ny <= crest;
                }
                return ax <= 0.90f * Mathf.Sqrt(Mathf.Clamp01((ny + 0.94f) / 0.94f));
            }
            case 5: // TwinTowers
            {
                if (ny < -0.96f || ny > 0.94f || ax > 0.94f) return false;
                if (ny <= 0.48f) return true;
                return ax <= 0.24f || ax >= 0.42f;
            }
            case 6: // DiamondMaze
                return (ax + Mathf.Abs(ny)) <= 1.24f;
            case 7: // Anchor
            {
                bool collar = ny >= 0.56f && ny <= 0.96f && ax <= 0.46f;
                bool crossbar = ny >= 0.28f && ny <= 0.54f && ax <= 0.88f;
                bool shank = ax <= 0.36f && ny >= -0.92f && ny <= 0.90f;
                float flukeDist = Mathf.Sqrt((nx * 0.94f) * (nx * 0.94f) + ((ny + 0.08f) / 0.86f) * ((ny + 0.08f) / 0.86f));
                bool flukes = ny <= 0.14f && flukeDist <= 0.98f;
                bool tips = ny >= 0.04f && ny <= 0.36f && ax >= 0.60f && ax <= 0.96f;
                return collar || crossbar || shank || flukes || tips;
            }
            case 8: // Flame
            {
                bool baseBulb = ((nx * nx) / (0.92f * 0.92f) + ((ny + 0.26f) * (ny + 0.26f)) / (0.70f * 0.70f)) <= 1.0f;
                float cx = 0.09f * Mathf.Sin((ny + 0.20f) * 3.4f);
                float hw = 0.86f * (1f - 0.60f * Mathf.Clamp01((ny + 0.20f) / 1.18f))
                    + 0.16f * Mathf.Max(0f, Mathf.Sin((ny + 0.10f) * 6.0f));
                return baseBulb || (ny >= -0.26f && ny <= 0.96f && Mathf.Abs(nx - cx) <= Mathf.Max(0.20f, hw));
            }
            default: // SpiralFort
                return ax <= 0.96f && Mathf.Abs(ny) <= 0.96f && (ax + Mathf.Abs(ny)) <= 1.58f;
        }
    }

    bool IsCellInsideZeroHeartsMask(int x, int y, int cols, int rows, int variant)
    {
        float nx = (x / (float)(cols - 1)) * 2f - 1f;
        float ny = (y / (float)(rows - 1)) * 2f - 1f;
        float ax = Mathf.Abs(nx);
        float ay = Mathf.Abs(ny);
        int v = ((variant % 6) + 6) % 6;

        switch (v)
        {
            case 0: // Dense Cross-Locked Chamber
                return ax <= 0.64f || ay <= 0.60f;
            case 1: // Twin-Spiral Box
                return ax <= 0.96f && ay <= 0.96f;
            case 2: // Stepped Diamond
                return (ax + ay) <= 1.42f;
            case 3: // Interlocking Maze Frame
                return ax <= 0.96f && ay <= 0.96f && (ax * 0.78f + ay) <= 1.46f;
            case 4: // Split Twin Vault (solid stadium chamber)
                return ax <= 0.96f && ay <= 0.96f && (ax * ax * 0.85f + ay * ay) <= 1.18f;
            default: // Octagon Sanctum
                return ax <= 0.96f && ay <= 0.96f && (ax + ay) <= 1.58f;
        }
    }

    bool IsCellInsideDailySilhouette(int x, int y, int cols, int rows, int shapeIdx)
    {
        float nx = (x / (float)(cols - 1)) * 2f - 1f;
        float ny = (y / (float)(rows - 1)) * 2f - 1f;
        float ax = Mathf.Abs(nx);
        int idx = ((shapeIdx % 10) + 10) % 10;

        switch (idx)
        {
            case 0: // Mushroom (broad dome cap + subtly curved stem)
            {
                bool inCap = ny >= -0.22f
                    && ((nx * nx) / (0.98f * 0.98f) + ((ny + 0.02f) * (ny + 0.02f)) / (0.99f * 0.99f)) <= 1.0f;
                float stemCenter = Mathf.Sin((ny + 0.25f) * 2.1f) * 0.08f;
                float stemHalfW = 0.50f + 0.14f * Mathf.Clamp01((-ny - 0.40f) / 0.56f);
                bool inStem = ny < -0.04f && ny >= -0.96f && Mathf.Abs(nx - stemCenter) <= stemHalfW;
                return inCap || inStem;
            }
            case 1: // RoyalCrown
            {
                if (ny < -0.92f || ax > 0.92f) return false;
                if (ny <= -0.06f) return ax <= 0.88f + 0.04f * (ny + 0.92f);
                float spires = 0.36f + 0.58f * Mathf.Abs(Mathf.Cos(nx * Mathf.PI * 1.18f));
                return ny <= spires;
            }
            case 2: // Hourglass
            {
                if (Mathf.Abs(ny) > 0.96f) return false;
                if (Mathf.Abs(ny) >= 0.72f) return ax <= 0.93f;
                float pinch = 0.50f + 0.46f * Mathf.Pow(Mathf.Abs(ny), 1.15f);
                return ax <= pinch;
            }
            case 3: // Butterfly
            {
                float uw = (ax - 0.42f) / 0.58f;
                float uh = (ny - 0.34f) / 0.62f;
                bool upperWing = ny >= -0.16f && (uw * uw + uh * uh) <= 1.0f;
                float lw = (ax - 0.36f) / 0.54f;
                float lh = (ny + 0.48f) / 0.48f;
                bool lowerWing = ny < 0.10f && (lw * lw + lh * lh) <= 1.0f;
                bool thorax = ax <= 0.30f && Mathf.Abs(ny) <= 0.94f;
                return upperWing || lowerWing || thorax;
            }
            case 4: // ShieldCrest
            {
                if (ny < -0.96f) return false;
                if (ny >= -0.02f)
                {
                    float topCrest = 0.88f + 0.09f * Mathf.Cos(nx * Mathf.PI);
                    return ax <= 0.92f && ny <= topCrest;
                }
                float shieldW = 0.92f * Mathf.Sqrt(Mathf.Clamp01((ny + 0.96f) / 0.96f));
                return ax <= shieldW;
            }
            case 5: // Owl
            {
                bool head = ny >= 0.20f && ((nx * nx) / (0.80f * 0.80f) + ((ny - 0.46f) * (ny - 0.46f)) / (0.46f * 0.46f)) <= 1.0f;
                bool tufts = ny >= 0.54f && ny <= 0.94f && ax >= 0.40f && ax <= 0.88f && (ny - 0.54f) <= (ax - 0.28f) * 1.15f;
                bool body = ((nx * nx) / (0.92f * 0.92f) + ((ny + 0.20f) * (ny + 0.20f)) / (0.72f * 0.72f)) <= 1.0f;
                bool talons = ny <= -0.60f && ny >= -0.94f && ax <= 0.62f;
                return head || tufts || body || talons;
            }
            case 6: // Anchor
            {
                bool collar = ny >= 0.56f && ny <= 0.96f && ax <= 0.48f;
                bool crossbar = ny >= 0.28f && ny <= 0.55f && ax <= 0.90f;
                bool shank = ax <= 0.38f && ny >= -0.92f && ny <= 0.92f;
                float flukeDist = Mathf.Sqrt((nx * 0.92f) * (nx * 0.92f) + ((ny + 0.08f) / 0.86f) * ((ny + 0.08f) / 0.86f));
                bool flukes = ny <= 0.14f && flukeDist <= 0.99f;
                bool tips = ny >= 0.04f && ny <= 0.38f && ax >= 0.60f && ax <= 0.97f;
                return collar || crossbar || shank || flukes || tips;
            }
            case 7: // Flame
            {
                bool emberBase = ((nx * nx) / (0.94f * 0.94f) + ((ny + 0.26f) * (ny + 0.26f)) / (0.72f * 0.72f)) <= 1.0f;
                float cx = 0.09f * Mathf.Sin((ny + 0.20f) * 3.4f);
                float hw = 0.88f * (1f - 0.56f * Mathf.Clamp01((ny + 0.20f) / 1.18f))
                    + 0.18f * Mathf.Max(0f, Mathf.Sin((ny + 0.10f) * 6.0f));
                bool tongue = ny >= -0.26f && ny <= 0.96f && Mathf.Abs(nx - cx) <= Mathf.Max(0.24f, hw);
                return emberBase || tongue;
            }
            case 8: // DiamondVault
            {
                if (ny > 0.90f || ny < -0.96f) return false;
                if (ny >= 0.24f)
                {
                    float t = Mathf.Clamp01((ny - 0.24f) / 0.66f);
                    return ax <= Mathf.Lerp(0.95f, 0.56f, t);
                }
                float lowT = Mathf.Clamp01((0.24f - ny) / 1.20f);
                return ax <= Mathf.Lerp(0.95f, 0.18f, lowT);
            }
            default: // OakLeaf
            {
                if (Mathf.Abs(ny) > 0.96f) return false;
                if (ny < -0.68f) return ax <= 0.36f;
                float tipTaper = Mathf.Max(0f, ny - 0.64f) * 0.88f;
                float lobes = 0.86f + 0.13f * Mathf.Sin((ny + 0.58f) * 6.2f) - tipTaper;
                return ax <= Mathf.Clamp(lobes, 0.32f, 0.97f);
            }
        }
    }

    static bool[,] ComputeRemainingMaskCells(bool[,] mask, List<List<Vector2Int>> paths, int cols, int rows)
    {
        bool[,] remaining = (bool[,])mask.Clone();
        if (paths == null) return remaining;
        for (int i = 0; i < paths.Count; i++)
        {
            List<Vector2Int> p = paths[i];
            if (p == null) continue;
            for (int j = 0; j < p.Count; j++)
            {
                Vector2Int c = p[j];
                if (c.x >= 0 && c.x < cols && c.y >= 0 && c.y < rows)
                    remaining[c.x, c.y] = false;
            }
        }
        return remaining;
    }

    struct FastHeadCandidate
    {
        public int x;
        public int y;
        public int dir;
        public int score;
        public int wave;
        public int blockerCount;
    }

    List<List<Vector2Int>> CarveFastDeepInterlockedBoard(
        bool[,] mask,
        int cols,
        int rows,
        int minSnakes,
        int idealSnakes,
        int maxSnakes,
        int minFreeKeys,
        int maxFreeKeys,
        int styleBias,
        bool pairedDecoyLanes,
        bool allowGatekeepers,
        int maxTailAbsorbCap,
        out int achievedFree,
        out int achievedWaves)
    {
        int[] dx = { 0, 1, 0, -1 };
        int[] dy = { 1, 0, -1, 0 };

        bool[,] unassigned = (bool[,])mask.Clone();
        bool[,] vacatedGrid = new bool[cols, rows];
        bool[,] lastSnakeGrid = new bool[cols, rows];
        bool[,] isOuterLayer = new bool[cols, rows];
        bool[,] rayForbiddenForTail = new bool[cols, rows];
        int[,] cellDirGrid = new int[cols, rows];
        int[,] waveGrid = CreateInitializedWaveGrid(cols, rows);
        int[] dirCounts = new int[4];

        int remainingCells = 0;
        int remainingInteriorCells = 0;
        for (int x = 0; x < cols; x++)
        {
            for (int y = 0; y < rows; y++)
            {
                if (!unassigned[x, y]) continue;
                remainingCells++;

                bool nearEdge = x <= 1 || x >= cols - 2 || y <= 1 || y >= rows - 2;
                if (!nearEdge)
                {
                    for (int edgeOffX = -2; edgeOffX <= 2 && !nearEdge; edgeOffX++)
                    {
                        for (int edgeOffY = -2; edgeOffY <= 2; edgeOffY++)
                        {
                            if (Mathf.Abs(edgeOffX) + Mathf.Abs(edgeOffY) > 2) continue;
                            int innerX = x + edgeOffX, innerY = y + edgeOffY;
                            if (innerX < 0 || innerX >= cols || innerY < 0 || innerY >= rows || !mask[innerX, innerY])
                            {
                                nearEdge = true;
                                break;
                            }
                        }
                    }
                }
                isOuterLayer[x, y] = nearEdge;
                if (!nearEdge) remainingInteriorCells++;
            }
        }
        int totalMaskCells = Mathf.Max(1, remainingCells);

        List<List<Vector2Int>> carvedSnakes = new List<List<Vector2Int>>(maxSnakes + 16);
        List<FastHeadCandidate> headCandidates = new List<FastHeadCandidate>(2 * cols + 2 * rows);
        List<Vector2Int> lastSnakeCells = new List<Vector2Int>(24);
        int freeStartersUsed = 0;
        int gatekeepersBuilt = 0;
        int safety = 0;
        int safetyCap = maxSnakes * 4 + 140;

        while (safety < safetyCap && remainingCells >= 2 && carvedSnakes.Count < maxSnakes)
        {
            safety++;
            bool strictLock = freeStartersUsed >= maxFreeKeys
                || (freeStartersUsed >= minFreeKeys && carvedSnakes.Count >= 1);

            CollectExtremeEscapeHeads(
                unassigned, vacatedGrid, lastSnakeGrid, isOuterLayer, cellDirGrid, waveGrid, dirCounts,
                dx, dy, cols, rows, strictLock, styleBias, pairedDecoyLanes, freeStartersUsed, minFreeKeys,
                remainingCells, totalMaskCells, remainingInteriorCells, headCandidates);

            if (headCandidates.Count == 0 && strictLock && freeStartersUsed < maxFreeKeys)
            {
                CollectExtremeEscapeHeads(
                    unassigned, vacatedGrid, lastSnakeGrid, isOuterLayer, cellDirGrid, waveGrid, dirCounts,
                    dx, dy, cols, rows, false, styleBias, pairedDecoyLanes, freeStartersUsed, minFreeKeys,
                    remainingCells, totalMaskCells, remainingInteriorCells, headCandidates);
            }

            if (headCandidates.Count == 0)
                break;

            int remainingTargets = Mathf.Max(1, idealSnakes - carvedSnakes.Count);
            float avgNeeded = remainingCells / (float)remainingTargets;

            bool makeGatekeeper = allowGatekeepers
                && gatekeepersBuilt * 100 < carvedSnakes.Count * 36
                && avgNeeded >= 3.6f
                && remainingCells > Mathf.Max(0, minSnakes - carvedSnakes.Count) * 3.1f + 10f;

            bool wantSpiralCoil = makeGatekeeper
                || (carvedSnakes.Count < 4 && remainingCells >= 24 && avgNeeded >= 3.6f)
                || (avgNeeded >= 4.4f && (carvedSnakes.Count % 2) == 0);
            int spiralTurnSign = ((styleBias + carvedSnakes.Count) % 2 == 0) ? 1 : -1;

            int minL;
            int maxL;
            if (makeGatekeeper || wantSpiralCoil)
            {
                minL = Mathf.Clamp(Mathf.RoundToInt(avgNeeded + 3.2f), 7, 12);
                maxL = Mathf.Clamp(minL + 6, 11, 18);
            }
            else if (avgNeeded <= 3.1f)
            {
                minL = 3;
                maxL = 5;
            }
            else if (avgNeeded <= 4.5f)
            {
                minL = 4;
                maxL = 7;
            }
            else
            {
                minL = 5;
                maxL = Mathf.Clamp(Mathf.RoundToInt(avgNeeded + 3.5f), 8, 15);
            }

            List<Vector2Int> chosenPath;
            int chosenDir;
            int chosenWave;
            bool carved = TryCarveCandidatePath(
                minL, maxL, true, wantSpiralCoil, spiralTurnSign,
                out chosenPath, out chosenDir, out chosenWave);

            if (!carved && minL > 3)
            {
                carved = TryCarveCandidatePath(
                    3, Mathf.Max(4, minL), false, false, spiralTurnSign,
                    out chosenPath, out chosenDir, out chosenWave);
            }

            if (!carved && strictLock && freeStartersUsed < maxFreeKeys)
            {
                CollectExtremeEscapeHeads(
                    unassigned, vacatedGrid, lastSnakeGrid, isOuterLayer, cellDirGrid, waveGrid, dirCounts,
                    dx, dy, cols, rows, false, styleBias, pairedDecoyLanes, freeStartersUsed, minFreeKeys,
                    remainingCells, totalMaskCells, remainingInteriorCells, headCandidates);
                carved = TryCarveCandidatePath(
                    3, 6, false, false, spiralTurnSign,
                    out chosenPath, out chosenDir, out chosenWave);
            }

            if (!carved || chosenPath == null)
                break;

            if (chosenWave == 0) freeStartersUsed++;
            if (makeGatekeeper || (wantSpiralCoil && chosenPath.Count >= 7)) gatekeepersBuilt++;
            CommitCarvedSnake(
                chosenPath, chosenDir, chosenWave, dx, dy, cols, rows,
                carvedSnakes, unassigned, vacatedGrid, lastSnakeGrid, lastSnakeCells, isOuterLayer, cellDirGrid, waveGrid, dirCounts,
                ref remainingCells, ref remainingInteriorCells);
        }

        // Fill remaining pockets in two passes (medium pockets, then 2-3 cell micro-gaps)
        for (int pass = 0; pass < 2; pass++)
        {
            int passMinL = pass == 0 ? 3 : 2;
            int passMaxL = pass == 0 ? 6 : 3;
            int gapSafety = 0;
            int gapSafetyCap = cols * rows + 20;

            while (gapSafety < gapSafetyCap && remainingCells >= passMinL && carvedSnakes.Count < maxSnakes)
            {
                gapSafety++;
                bool gapStrictLock = freeStartersUsed >= maxFreeKeys
                    || (freeStartersUsed >= minFreeKeys && carvedSnakes.Count >= 1);

                CollectExtremeEscapeHeads(
                    unassigned, vacatedGrid, lastSnakeGrid, isOuterLayer, cellDirGrid, waveGrid, dirCounts,
                    dx, dy, cols, rows, gapStrictLock, styleBias, pairedDecoyLanes, freeStartersUsed, minFreeKeys,
                    remainingCells, totalMaskCells, remainingInteriorCells, headCandidates);

                if (headCandidates.Count == 0 && gapStrictLock && freeStartersUsed < maxFreeKeys)
                {
                    CollectExtremeEscapeHeads(
                        unassigned, vacatedGrid, lastSnakeGrid, isOuterLayer, cellDirGrid, waveGrid, dirCounts,
                        dx, dy, cols, rows, false, styleBias, pairedDecoyLanes, freeStartersUsed, minFreeKeys,
                        remainingCells, totalMaskCells, remainingInteriorCells, headCandidates);
                }

                if (headCandidates.Count == 0)
                    break;

                int gapTurnSign = ((styleBias + carvedSnakes.Count) % 2 == 0) ? 1 : -1;
                if (!TryCarveCandidatePath(
                        passMinL, passMaxL, pass == 0, false, gapTurnSign,
                        out List<Vector2Int> gapPath, out int gapDir, out int gapWave))
                    break;

                if (gapWave == 0) freeStartersUsed++;
                CommitCarvedSnake(
                    gapPath, gapDir, gapWave, dx, dy, cols, rows,
                    carvedSnakes, unassigned, vacatedGrid, lastSnakeGrid, lastSnakeCells, isOuterLayer, cellDirGrid, waveGrid, dirCounts,
                    ref remainingCells, ref remainingInteriorCells);
            }
        }

        bool TryCarveCandidatePath(
            int lenMin,
            int lenMax,
            bool preferLong,
            bool coilSpiral,
            int turnSign,
            out List<Vector2Int> outPath,
            out int outDir,
            out int outWave)
        {
            outPath = null;
            outDir = 0;
            outWave = 0;
            int tryCap = Mathf.Min(headCandidates.Count, 36);
            for (int h = 0; h < tryCap; h++)
            {
                FastHeadCandidate cand = headCandidates[h];
                List<Vector2Int> path = GrowFastSnakeBody(
                    unassigned, vacatedGrid, dx, dy, cols, rows,
                    cand.x, cand.y, cand.dir, lenMin, lenMax, preferLong, styleBias,
                    coilSpiral, turnSign);
                if (path != null)
                {
                    outPath = path;
                    outDir = cand.dir;
                    outWave = cand.wave;
                    return true;
                }
            }
            return false;
        }

        // O(N) forward ray-safe tail orphan absorption to keep 97-100% zero-gap density
        int[] ox = { 1, -1, 0, 0 };
        int[] oy = { 0, 0, 1, -1 };
        for (int pass = 0; pass < 3; pass++)
        {
            int capForPass = pass == 2 ? maxTailAbsorbCap + 4 : maxTailAbsorbCap;
            System.Array.Clear(rayForbiddenForTail, 0, rayForbiddenForTail.Length);
            for (int k = 0; k < carvedSnakes.Count; k++)
            {
                List<Vector2Int> sPath = carvedSnakes[k];
                if (sPath != null && sPath.Count >= 2)
                {
                    Vector2Int sDir = sPath[0] - sPath[1];
                    int sDirIdx = sDir.y > 0 ? 0 : (sDir.x > 0 ? 1 : (sDir.y < 0 ? 2 : 3));
                    if (sPath.Count < capForPass)
                    {
                        Vector2Int tail = sPath[sPath.Count - 1];
                        for (int d = 0; d < 4; d++)
                        {
                            int nx = tail.x + ox[d], ny = tail.y + oy[d];
                            if (nx < 0 || nx >= cols || ny < 0 || ny >= rows || !unassigned[nx, ny])
                                continue;
                            if (rayForbiddenForTail[nx, ny])
                                continue;
                            if (IsCellOnRayInBounds(sPath[0].x, sPath[0].y, sDir.x, sDir.y, cols, rows, nx, ny))
                                continue;

                            sPath.Add(new Vector2Int(nx, ny));
                            unassigned[nx, ny] = false;
                            vacatedGrid[nx, ny] = true;
                            cellDirGrid[nx, ny] = sDirIdx + 1;
                            remainingCells--;
                            break;
                        }
                    }

                    int rx = sPath[0].x + sDir.x, ry = sPath[0].y + sDir.y;
                    while (rx >= 0 && rx < cols && ry >= 0 && ry < rows)
                    {
                        rayForbiddenForTail[rx, ry] = true;
                        rx += sDir.x;
                        ry += sDir.y;
                    }
                }
            }
        }

        achievedFree = freeStartersUsed;
        achievedWaves = carvedSnakes.Count > 0 ? Mathf.Max(1, waveGrid.Length > 0 ? ComputeMaxWaveGrid(waveGrid, cols, rows) + 1 : 1) : 0;
        return carvedSnakes;
    }

    static int ComputeMaxWaveGrid(int[,] waveGrid, int cols, int rows)
    {
        int best = 0;
        for (int x = 0; x < cols; x++)
            for (int y = 0; y < rows; y++)
                if (waveGrid[x, y] > best) best = waveGrid[x, y];
        return best;
    }

    static void CommitCarvedSnake(
        List<Vector2Int> path,
        int chosenDir,
        int chosenWave,
        int[] dx,
        int[] dy,
        int cols,
        int rows,
        List<List<Vector2Int>> carvedSnakes,
        bool[,] unassigned,
        bool[,] vacatedGrid,
        bool[,] lastSnakeGrid,
        List<Vector2Int> lastSnakeCells,
        bool[,] isOuterLayer,
        int[,] cellDirGrid,
        int[,] waveGrid,
        int[] dirCounts,
        ref int remainingCells,
        ref int remainingInteriorCells)
    {
        carvedSnakes.Add(path);
        if (chosenDir >= 0 && chosenDir < 4) dirCounts[chosenDir]++;
        for (int i = 0; i < lastSnakeCells.Count; i++)
        {
            Vector2Int prev = lastSnakeCells[i];
            lastSnakeGrid[prev.x, prev.y] = false;
        }
        lastSnakeCells.Clear();
        for (int i = 0; i < path.Count; i++)
        {
            Vector2Int c = path[i];
            unassigned[c.x, c.y] = false;
            vacatedGrid[c.x, c.y] = true;
            lastSnakeGrid[c.x, c.y] = true;
            lastSnakeCells.Add(c);
            cellDirGrid[c.x, c.y] = chosenDir + 1;
            waveGrid[c.x, c.y] = chosenWave;
            remainingCells--;
            if (!isOuterLayer[c.x, c.y])
                remainingInteriorCells--;
        }
    }

    static void CollectExtremeEscapeHeads(
        bool[,] unassigned,
        bool[,] vacatedGrid,
        bool[,] lastSnakeGrid,
        bool[,] isOuterLayer,
        int[,] cellDirGrid,
        int[,] waveGrid,
        int[] dirCounts,
        int[] dx,
        int[] dy,
        int cols,
        int rows,
        bool strictLock,
        int styleBias,
        bool pairedDecoyLanes,
        int freeStartersUsed,
        int minFreeKeys,
        int remainingCells,
        int totalMaskCells,
        int remainingInteriorCells,
        List<FastHeadCandidate> output)
    {
        output.Clear();

        // Dir 0: UP (+Y), scan from top downward per col
        for (int x = 0; x < cols; x++)
        {
            for (int y = rows - 1; y >= 1; y--)
            {
                if (!unassigned[x, y]) continue;
                if (unassigned[x, y - 1])
                    TryAppendExtremeCandidate(x, y, 0, unassigned, vacatedGrid, lastSnakeGrid, isOuterLayer, cellDirGrid, waveGrid, dirCounts, dx, dy, cols, rows, strictLock, styleBias, pairedDecoyLanes, freeStartersUsed, minFreeKeys, remainingCells, totalMaskCells, remainingInteriorCells, output);
                break;
            }
        }
        // Dir 2: DOWN (-Y), scan from bottom upward per col
        for (int x = 0; x < cols; x++)
        {
            for (int y = 0; y < rows - 1; y++)
            {
                if (!unassigned[x, y]) continue;
                if (unassigned[x, y + 1])
                    TryAppendExtremeCandidate(x, y, 2, unassigned, vacatedGrid, lastSnakeGrid, isOuterLayer, cellDirGrid, waveGrid, dirCounts, dx, dy, cols, rows, strictLock, styleBias, pairedDecoyLanes, freeStartersUsed, minFreeKeys, remainingCells, totalMaskCells, remainingInteriorCells, output);
                break;
            }
        }
        // Dir 1: RIGHT (+X), scan from right leftward per row
        for (int y = 0; y < rows; y++)
        {
            for (int x = cols - 1; x >= 1; x--)
            {
                if (!unassigned[x, y]) continue;
                if (unassigned[x - 1, y])
                    TryAppendExtremeCandidate(x, y, 1, unassigned, vacatedGrid, lastSnakeGrid, isOuterLayer, cellDirGrid, waveGrid, dirCounts, dx, dy, cols, rows, strictLock, styleBias, pairedDecoyLanes, freeStartersUsed, minFreeKeys, remainingCells, totalMaskCells, remainingInteriorCells, output);
                break;
            }
        }
        // Dir 3: LEFT (-X), scan from left rightward per row
        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < cols - 1; x++)
            {
                if (!unassigned[x, y]) continue;
                if (unassigned[x + 1, y])
                    TryAppendExtremeCandidate(x, y, 3, unassigned, vacatedGrid, lastSnakeGrid, isOuterLayer, cellDirGrid, waveGrid, dirCounts, dx, dy, cols, rows, strictLock, styleBias, pairedDecoyLanes, freeStartersUsed, minFreeKeys, remainingCells, totalMaskCells, remainingInteriorCells, output);
                break;
            }
        }

        output.Sort((a, b) => a.score.CompareTo(b.score));
    }

    static void TryAppendExtremeCandidate(
        int hx,
        int hy,
        int dirIdx,
        bool[,] unassigned,
        bool[,] vacatedGrid,
        bool[,] lastSnakeGrid,
        bool[,] isOuterLayer,
        int[,] cellDirGrid,
        int[,] waveGrid,
        int[] dirCounts,
        int[] dx,
        int[] dy,
        int cols,
        int rows,
        bool strictLock,
        int styleBias,
        bool pairedDecoyLanes,
        int freeStartersUsed,
        int minFreeKeys,
        int remainingCells,
        int totalMaskCells,
        int remainingInteriorCells,
        List<FastHeadCandidate> output)
    {
        int rdx = dx[dirIdx], rdy = dy[dirIdx];
        int x = hx + rdx, y = hy + rdy;
        int dist = 1, firstBlockerDist = -1, blockersCrossed = 0, maxHitWave = -1;
        bool hitsLast = false;

        while (x >= 0 && x < cols && y >= 0 && y < rows)
        {
            if (vacatedGrid[x, y])
            {
                blockersCrossed++;
                if (firstBlockerDist < 0) firstBlockerDist = dist;
                int w = waveGrid[x, y];
                if (w > maxHitWave) maxHitWave = w;
            }
            if (lastSnakeGrid[x, y]) hitsLast = true;
            x += rdx;
            y += rdy;
            dist++;
        }

        if (strictLock && blockersCrossed == 0)
            return;

        int wave = maxHitWave < 0 ? 0 : (maxHitWave + 1);
        int minDirCount = Mathf.Min(
            Mathf.Min(dirCounts[0], dirCounts[1]),
            Mathf.Min(dirCounts[2], dirCounts[3]));
        int score = (dirCounts[dirIdx] - minDirCount) * 72;
        if (blockersCrossed == 0) score += 2400;
        else score -= maxHitWave * 145;
        if (hitsLast) score -= 110;
        score -= blockersCrossed * 8;

        if (firstBlockerDist >= 6 && firstBlockerDist <= 12) score -= 320;
        else if (firstBlockerDist >= 3 && firstBlockerDist < 6) score -= 105;
        else if (firstBlockerDist == 1) score += 35;

        bool interiorStillDense = remainingInteriorCells > Mathf.Max(4, totalMaskCells / 12);
        if (isOuterLayer[hx, hy])
        {
            float inwardDot = (cols * 0.5f - hx) * rdx + (rows * 0.5f - hy) * rdy;
            if (blockersCrossed > 0)
            {
                if (inwardDot > 0.35f)
                {
                    score -= 620;
                    if (firstBlockerDist >= 5) score -= 240;
                }
                else if (Mathf.Abs(inwardDot) <= 0.35f && firstBlockerDist >= 4)
                {
                    score -= 220;
                }
                else if (freeStartersUsed >= minFreeKeys)
                {
                    score += interiorStillDense ? 1600 : 1100;
                }
            }
            else if (freeStartersUsed >= minFreeKeys)
            {
                score += 1800;
            }
        }
        else if (interiorStillDense)
        {
            // Hollow out interior core snakes first so outer perimeter snaps inward across the board
            score -= 760;
        }

        int px = -rdy, py = rdx;
        bool leftNeighborVac = hx + px >= 0 && hx + px < cols && hy + py >= 0 && hy + py < rows && vacatedGrid[hx + px, hy + py];
        bool rightNeighborVac = hx - px >= 0 && hx - px < cols && hy - py >= 0 && hy - py < rows && vacatedGrid[hx - px, hy - py];
        if (leftNeighborVac || rightNeighborVac)
            score -= pairedDecoyLanes ? 120 : 60;

        // Avoid 3+ adjacent parallel snakes pointing the exact same direction
        int sameDirNeighbors = 0;
        for (int pk = -2; pk <= 2; pk++)
        {
            if (pk == 0) continue;
            int scanX = hx + pk * px, scanY = hy + pk * py;
            if (scanX >= 0 && scanX < cols && scanY >= 0 && scanY < rows && cellDirGrid[scanX, scanY] == dirIdx + 1)
                sameDirNeighbors++;
        }
        if (sameDirNeighbors >= 2)
            score += pairedDecoyLanes ? 680 : 2600;
        else if (sameDirNeighbors == 1)
            score += pairedDecoyLanes ? 35 : 190;

        int patternMode = (styleBias / 2) % 5;
        if (patternMode == 1) // Spiral clockwise torque
        {
            float torque = (hx - cols * 0.5f) * rdy - (hy - rows * 0.5f) * rdx;
            if (torque > 0f) score -= 85;
        }
        else if (patternMode == 2) // Comb corridors
        {
            if (((hx % 2 == 0) && rdx == 0) || ((hy % 2 == 0) && rdy == 0))
                score -= 75;
        }
        else if (patternMode == 3) // Cross vault rays
        {
            if (Mathf.Abs(hx - cols * 0.5f) <= 3.5f || Mathf.Abs(hy - rows * 0.5f) <= 3.5f)
                score -= 80;
        }

        score += Random.Range(-18, 19);

        output.Add(new FastHeadCandidate
        {
            x = hx,
            y = hy,
            dir = dirIdx,
            score = score,
            wave = wave,
            blockerCount = blockersCrossed
        });
    }

    List<Vector2Int> GrowFastSnakeBody(
        bool[,] unassigned,
        bool[,] vacatedGrid,
        int[] dx,
        int[] dy,
        int cols,
        int rows,
        int hx,
        int hy,
        int dir,
        int minLen,
        int maxLen,
        bool preferLongRunsAndBends,
        int styleBias,
        bool coilSpiral = false,
        int spiralTurnSign = 1)
    {
        int nx = hx - dx[dir], ny = hy - dy[dir];
        if (nx < 0 || nx >= cols || ny < 0 || ny >= rows || !unassigned[nx, ny])
            return null;

        List<Vector2Int> cells = new List<Vector2Int>(maxLen)
        {
            new Vector2Int(hx, hy),
            new Vector2Int(nx, ny)
        };

        int targetLen = Random.Range(minLen, maxLen + 1);
        int cx = nx, cy = ny, lastDir = dir, straightRun = 1;
        int desiredRun = coilSpiral
            ? Random.Range(2, 5)
            : (preferLongRunsAndBends ? Random.Range(2, 5) : Random.Range(1, 3));
        int rdx = dx[dir], rdy = dy[dir];
        int[] ox = { 1, -1, 0, 0 };
        int[] oy = { 0, 0, 1, -1 };

        for (int step = 2; step < targetLen; step++)
        {
            int bestD = -1;
            int bestSc = int.MaxValue;
            int turnOrder = coilSpiral ? spiralTurnSign : (((styleBias + step) % 2 == 0) ? 1 : -1);

            for (int candD = 0; candD < 4; candD++)
            {
                int bx = cx - dx[candD], by = cy - dy[candD];
                if (bx < 0 || bx >= cols || by < 0 || by >= rows || !unassigned[bx, by])
                    continue;
                Vector2Int candCell = new Vector2Int(bx, by);
                if (cells.Contains(candCell))
                    continue;
                if (IsCellOnRayInBounds(hx, hy, rdx, rdy, cols, rows, bx, by))
                    continue;

                int wallCount = 0;
                int selfCoilHug = 0;
                int ownDeg = 0;
                int orphanPenalty = 0;
                for (int k = 0; k < 4; k++)
                {
                    int qx = bx + ox[k], qy = by + oy[k];
                    if (qx < 0 || qx >= cols || qy < 0 || qy >= rows || vacatedGrid[qx, qy])
                    {
                        wallCount++;
                        continue;
                    }
                    int selfIdx = cells.IndexOf(new Vector2Int(qx, qy));
                    if (selfIdx >= 0)
                    {
                        if (selfIdx <= cells.Count - 3)
                            selfCoilHug++;
                        continue;
                    }
                    if (!unassigned[qx, qy])
                        continue;

                    ownDeg++;
                    int nbFree = 0;
                    for (int m = 0; m < 4; m++)
                    {
                        int rx = qx + ox[m], ry = qy + oy[m];
                        if (rx < 0 || rx >= cols || ry < 0 || ry >= rows) continue;
                        if (rx == bx && ry == by) continue;
                        if (unassigned[rx, ry] && !cells.Contains(new Vector2Int(rx, ry)))
                            nbFree++;
                    }
                    if (nbFree == 0) orphanPenalty += 520;
                    else if (nbFree == 1) orphanPenalty += 22;
                }

                int sc = orphanPenalty - wallCount * 24 - (ownDeg <= 1 ? 42 : 0);
                if (coilSpiral)
                {
                    sc -= selfCoilHug * 36;
                    if (straightRun < desiredRun)
                    {
                        if (candD == lastDir) sc -= 32;
                    }
                    else if ((lastDir + spiralTurnSign + 4) % 4 == candD)
                    {
                        sc -= 96;
                    }
                    else if (candD != lastDir)
                    {
                        sc -= 42;
                    }
                }
                else
                {
                    if (straightRun < desiredRun)
                    {
                        if (candD == lastDir) sc -= 26;
                    }
                    else if (candD != lastDir)
                    {
                        sc -= 32;
                    }
                    if ((lastDir + turnOrder + 4) % 4 == candD)
                        sc -= 10;
                }
                sc += Random.Range(-5, 6);

                if (sc < bestSc)
                {
                    bestSc = sc;
                    bestD = candD;
                }
            }

            if (bestD < 0)
                break;

            int addX = cx - dx[bestD], addY = cy - dy[bestD];
            cells.Add(new Vector2Int(addX, addY));
            cx = addX;
            cy = addY;
            if (bestD == lastDir)
            {
                straightRun++;
            }
            else
            {
                straightRun = 1;
                desiredRun = coilSpiral
                    ? Random.Range(2, 4)
                    : (preferLongRunsAndBends ? Random.Range(2, 5) : Random.Range(1, 3));
            }
            lastDir = bestD;
        }

        return cells.Count >= minLen ? cells : null;
    }

    List<List<Vector2Int>> CarveChallengeMaskMaze(
        bool[,] unassigned,
        int cols,
        int rows,
        ChallengeMode mode,
        int variantIdx,
        int minSnakes,
        int maxSnakes,
        int idealSnakes,
        int minFree,
        int maxFree,
        bool deceptiveLongRange,
        int initialMaskCells)
    {
        int[] dx = { 0, 1, 0, -1 };
        int[] dy = { 1, 0, -1, 0 };
        var carvedSnakes = new List<List<Vector2Int>>();
        HashSet<Vector2Int> allVacated = new HashSet<Vector2Int>();
        HashSet<Vector2Int> lastVacated = new HashSet<Vector2Int>();
        int[,] waveGrid = CreateInitializedWaveGrid(cols, rows);
        int[] dirCounts = new int[4];
        int remainingCells = initialMaskCells;
        int freeStartersUsed = 0;

        int safety = 0;
        int safetyCap = maxSnakes * 4 + 120;
        while (safety < safetyCap && remainingCells >= 2 && carvedSnakes.Count < maxSnakes)
        {
            safety++;
            int remainingGoals = Mathf.Max(1, idealSnakes - carvedSnakes.Count);
            float adaptiveAvg = remainingCells / (float)remainingGoals;

            int minL, maxL;
            bool preferLongCorridors;
            if (mode == ChallengeMode.OneMinuteRush)
            {
                bool longLane = (carvedSnakes.Count % 3 != 2) && adaptiveAvg >= 5.2f;
                minL = longLane ? 6 : 4;
                maxL = longLane
                    ? Mathf.Clamp(Mathf.RoundToInt(adaptiveAvg + 4f), 8, 14)
                    : Mathf.Clamp(Mathf.RoundToInt(adaptiveAvg + 1.5f), 5, 9);
                preferLongCorridors = longLane;
            }
            else if (mode == ChallengeMode.Daily)
            {
                bool gatekeeper = (carvedSnakes.Count % 9 == 1 || carvedSnakes.Count % 9 == 5)
                    && adaptiveAvg >= 4.2f
                    && remainingCells > Mathf.Max(0, minSnakes - carvedSnakes.Count) * 4;
                minL = gatekeeper ? 7 : (adaptiveAvg < 3.4f ? 2 : 3);
                maxL = gatekeeper
                    ? 11
                    : Mathf.Clamp(Mathf.RoundToInt(adaptiveAvg + 0.5f), minL, 6);
                preferLongCorridors = gatekeeper;
            }
            else // ZeroHearts
            {
                minL = adaptiveAvg < 4.5f ? 3 : 5;
                maxL = Mathf.Clamp(Mathf.RoundToInt(adaptiveAvg + 3f), minL + 2, 11);
                preferLongCorridors = true;
            }

            bool strictLock = freeStartersUsed >= maxFree
                || (freeStartersUsed >= minFree && carvedSnakes.Count >= 1);
            List<Vector2Int> snake = CarveSingleChallengeSnake(
                unassigned, allVacated, lastVacated, waveGrid, dirCounts,
                cols, rows, dx, dy,
                minL, maxL, strictLock, preferLongCorridors, mode, variantIdx, deceptiveLongRange, out int chosenDir);

            if (snake == null && minL > 3)
            {
                snake = CarveSingleChallengeSnake(
                    unassigned, allVacated, lastVacated, waveGrid, dirCounts,
                    cols, rows, dx, dy,
                    3, Mathf.Max(4, maxL - 2), strictLock, false, mode, variantIdx, deceptiveLongRange, out chosenDir);
            }

            if (snake == null && strictLock)
            {
                snake = CarveSingleChallengeSnake(
                    unassigned, allVacated, lastVacated, waveGrid, dirCounts,
                    cols, rows, dx, dy,
                    2, 4, true, false, mode, variantIdx, deceptiveLongRange, out chosenDir);
            }

            if (snake == null && freeStartersUsed < maxFree)
            {
                snake = CarveSingleChallengeSnake(
                    unassigned, allVacated, lastVacated, waveGrid, dirCounts,
                    cols, rows, dx, dy,
                    2, 5, false, false, mode, variantIdx, deceptiveLongRange, out chosenDir);
            }

            if (snake != null)
            {
                int snakeWave = ComputeRaySnakeWave(
                    snake[0].x, snake[0].y, dx[chosenDir], dy[chosenDir], cols, rows, waveGrid, out _);
                if (snakeWave == 0)
                    freeStartersUsed++;
                carvedSnakes.Add(snake);
                if (chosenDir >= 0 && chosenDir < 4) dirCounts[chosenDir]++;
                lastVacated.Clear();
                foreach (Vector2Int c in snake)
                {
                    unassigned[c.x, c.y] = false;
                    allVacated.Add(c);
                    lastVacated.Add(c);
                    waveGrid[c.x, c.y] = snakeWave;
                    remainingCells--;
                }
            }
            else
            {
                break;
            }
        }

        return carvedSnakes;
    }

    List<Vector2Int> CarveSingleChallengeSnake(
        bool[,] unassigned,
        HashSet<Vector2Int> allVacated,
        HashSet<Vector2Int> lastVacated,
        int[,] waveGrid,
        int[] dirCounts,
        int cols,
        int rows,
        int[] dx,
        int[] dy,
        int minLen,
        int maxLen,
        bool strictLock,
        bool preferLongCorridors,
        ChallengeMode mode,
        int variantIdx,
        bool deceptiveLongRange,
        out int chosenDir)
    {
        chosenDir = 0;
        List<Vector3Int> validHeads = new List<Vector3Int>();

        for (int x = 0; x < cols; x++)
        {
            for (int y = 0; y < rows; y++)
            {
                if (!unassigned[x, y]) continue;
                for (int d = 0; d < 4; d++)
                {
                    int nx = x - dx[d], ny = y - dy[d];
                    if (nx < 0 || nx >= cols || ny < 0 || ny >= rows || !unassigned[nx, ny]) continue;
                    if (!IsRayClearOfUnassigned(unassigned, cols, rows, x, y, dx[d], dy[d])) continue;

                    if (strictLock && !DoesRayCrossAnyCell(x, y, dx[d], dy[d], cols, rows, allVacated))
                        continue;

                    validHeads.Add(new Vector3Int(x, y, d));
                }
            }
        }

        if (validHeads.Count == 0) return null;

        for (int i = 0; i < validHeads.Count; i++)
        {
            int sw = Random.Range(i, validHeads.Count);
            Vector3Int tmp = validHeads[i];
            validHeads[i] = validHeads[sw];
            validHeads[sw] = tmp;
        }

        validHeads.Sort((a, b) =>
        {
            int scA = ScoreChallengeHead(
                a.x, a.y, a.z, dx, dy, cols, rows,
                unassigned, allVacated, lastVacated, waveGrid, dirCounts, mode, variantIdx, deceptiveLongRange);
            int scB = ScoreChallengeHead(
                b.x, b.y, b.z, dx, dy, cols, rows,
                unassigned, allVacated, lastVacated, waveGrid, dirCounts, mode, variantIdx, deceptiveLongRange);
            return scA.CompareTo(scB);
        });

        int maxTry = minLen <= 3 ? Mathf.Min(validHeads.Count, 120) : Mathf.Min(validHeads.Count, 80);
        for (int i = 0; i < maxTry; i++)
        {
            Vector3Int h = validHeads[i];
            int hx = h.x, hy = h.y, dir = h.z;
            int nx = hx - dx[dir], ny = hy - dy[dir];

            List<Vector2Int> cells = new List<Vector2Int> { new Vector2Int(hx, hy), new Vector2Int(nx, ny) };
            int targetLen = Random.Range(minLen, maxLen + 1);
            int cx = nx, cy = ny, lastDir = dir, straightRun = 1;

            bool inRushPedestal = mode == ChallengeMode.OneMinuteRush && variantIdx == 0 && hy <= 4;
            int desiredRunBeforeTurn = inRushPedestal
                ? Random.Range(3, 7)
                : deceptiveLongRange
                    ? Random.Range(2, 4)
                    : (preferLongCorridors ? Random.Range(2, 5) : Random.Range(1, 3));

            for (int step = 2; step < targetLen; step++)
            {
                List<int> dirs = new List<int> { 0, 1, 2, 3 };
                for (int k = 0; k < 4; k++)
                {
                    int sw = Random.Range(k, 4);
                    int t = dirs[k]; dirs[k] = dirs[sw]; dirs[sw] = t;
                }

                dirs.Sort((dA, dB) =>
                {
                    int scA = ScoreBodyStep(
                        cx - dx[dA], cy - dy[dA], dA, lastDir, straightRun,
                        desiredRunBeforeTurn, hx, hy, dx[dir], dy[dir],
                        cols, rows, unassigned, cells, inRushPedestal);
                    int scB = ScoreBodyStep(
                        cx - dx[dB], cy - dy[dB], dB, lastDir, straightRun,
                        desiredRunBeforeTurn, hx, hy, dx[dir], dy[dir],
                        cols, rows, unassigned, cells, inRushPedestal);
                    return scA.CompareTo(scB);
                });

                bool added = false;
                foreach (int nextD in dirs)
                {
                    int bx = cx - dx[nextD], by = cy - dy[nextD];
                    if (bx < 0 || bx >= cols || by < 0 || by >= rows) continue;
                    if (!unassigned[bx, by] || cells.Contains(new Vector2Int(bx, by))) continue;
                    if (IsCellOnRayInBounds(hx, hy, dx[dir], dy[dir], cols, rows, bx, by)) continue;

                    cells.Add(new Vector2Int(bx, by));
                    cx = bx;
                    cy = by;
                    if (nextD == lastDir)
                    {
                        straightRun++;
                    }
                    else
                    {
                        straightRun = 1;
                        desiredRunBeforeTurn = inRushPedestal
                            ? Random.Range(2, 6)
                            : deceptiveLongRange
                                ? Random.Range(2, 4)
                                : (preferLongCorridors ? Random.Range(2, 4) : Random.Range(1, 3));
                    }
                    lastDir = nextD;
                    added = true;
                    break;
                }
                if (!added) break;
            }

            if (cells.Count >= minLen)
            {
                chosenDir = dir;
                return cells;
            }
        }

        return null;
    }

    int ScoreChallengeHead(
        int hx,
        int hy,
        int dirIdx,
        int[] dx,
        int[] dy,
        int cols,
        int rows,
        bool[,] unassigned,
        HashSet<Vector2Int> allVacated,
        HashSet<Vector2Int> lastVacated,
        int[,] waveGrid,
        int[] dirCounts,
        ChallengeMode mode,
        int variantIdx,
        bool deceptiveLongRange)
    {
        int rdx = dx[dirIdx], rdy = dy[dirIdx];
        int score = dirCounts[dirIdx] * (mode == ChallengeMode.Daily ? 4 : 2);
        int x = hx + rdx, y = hy + rdy;
        int dist = 1, firstBlockerDist = -1, blockersCrossed = 0, maxHitWave = -1;
        bool hitsLast = false;

        while (x >= 0 && x < cols && y >= 0 && y < rows)
        {
            Vector2Int pt = new Vector2Int(x, y);
            if (allVacated.Contains(pt))
            {
                blockersCrossed++;
                if (firstBlockerDist < 0) firstBlockerDist = dist;
                int w = waveGrid[x, y];
                if (w > maxHitWave) maxHitWave = w;
            }
            if (lastVacated.Contains(pt)) hitsLast = true;
            x += rdx;
            y += rdy;
            dist++;
        }

        if (blockersCrossed == 0 && allVacated.Count > 0)
            score += 2000;
        else if (maxHitWave >= 0)
            score -= maxHitWave * 115;

        if (hitsLast) score -= 90;
        score -= blockersCrossed * 9;

        if (deceptiveLongRange)
        {
            if (firstBlockerDist >= 6 && firstBlockerDist <= 14) score -= 240;
            else if (firstBlockerDist >= 4 && firstBlockerDist < 6) score -= 85;
            else if (firstBlockerDist == 1) score += 55;

            bool nearEdge = hx <= 2 || hx >= cols - 3 || hy <= 2 || hy >= rows - 3;
            if (nearEdge)
            {
                float inwardDot = (cols * 0.5f - hx) * rdx + (rows * 0.5f - hy) * rdy;
                if (inwardDot > 0.5f && firstBlockerDist >= 5) score -= 145;
                else if (firstBlockerDist < 0) score += 140;
            }

            int px = -rdy, py = rdx;
            if (allVacated.Contains(new Vector2Int(hx + px, hy + py))
                || allVacated.Contains(new Vector2Int(hx - px, hy - py)))
                score -= 65;
        }

        if (mode == ChallengeMode.OneMinuteRush && variantIdx == 0 && hy <= 4 && rdy == 0)
            score -= 22;

        int adjExposed = CountExposedSides(hx, hy, cols, rows, unassigned, new List<Vector2Int>());
        score -= adjExposed * 6;
        return score;
    }

    int ScoreBodyStep(
        int bx,
        int by,
        int nextD,
        int lastDir,
        int straightRun,
        int desiredRunBeforeTurn,
        int hx,
        int hy,
        int rdx,
        int rdy,
        int cols,
        int rows,
        bool[,] unassigned,
        List<Vector2Int> cells,
        bool inRushPedestal)
    {
        if (bx < 0 || bx >= cols || by < 0 || by >= rows || !unassigned[bx, by])
            return 100000;
        Vector2Int cand = new Vector2Int(bx, by);
        if (cells.Contains(cand) || IsCellOnRayInBounds(hx, hy, rdx, rdy, cols, rows, bx, by))
            return 100000;

        int sc = -CountExposedSides(bx, by, cols, rows, unassigned, cells) * 4;

        // Warnsdorff anti-orphan check: avoid trapping neighboring unassigned cells at degree 0
        int[] ox = { 1, -1, 0, 0 };
        int[] oy = { 0, 0, 1, -1 };
        int ownDeg = 0;
        for (int i = 0; i < 4; i++)
        {
            int qx = bx + ox[i], qy = by + oy[i];
            if (qx < 0 || qx >= cols || qy < 0 || qy >= rows) continue;
            if (!unassigned[qx, qy] || cells.Contains(new Vector2Int(qx, qy))) continue;
            ownDeg++;

            int nbFree = 0;
            for (int j = 0; j < 4; j++)
            {
                int rx = qx + ox[j], ry = qy + oy[j];
                if (rx < 0 || rx >= cols || ry < 0 || ry >= rows) continue;
                if (rx == bx && ry == by) continue;
                if (unassigned[rx, ry] && !cells.Contains(new Vector2Int(rx, ry))) nbFree++;
            }
            if (nbFree == 0) sc += 520;
            else if (nbFree == 1) sc += 25;
        }
        if (ownDeg <= 1) sc -= 45;

        if (straightRun < desiredRunBeforeTurn)
        {
            if (nextD == lastDir) sc -= inRushPedestal ? 18 : 10;
        }
        else if (nextD != lastDir)
        {
            sc -= 24;
        }

        if (inRushPedestal && (nextD == 1 || nextD == 3))
            sc -= 8;

        return sc;
    }

    void AbsorbOrphanCellsIntoTails(
        List<List<Vector2Int>> paths,
        bool[,] unassigned,
        int cols,
        int rows,
        int maxAllowedLength)
    {
        AbsorbOrphanCellsIntoTails(paths, unassigned, null, cols, rows, maxAllowedLength);
    }

    void AbsorbOrphanCellsIntoTails(
        List<List<Vector2Int>> paths,
        bool[,] unassigned,
        HashSet<Vector2Int> allVacated,
        int cols,
        int rows,
        int maxAllowedLength)
    {
        if (paths == null || paths.Count == 0) return;
        int[] ox = { 1, -1, 0, 0 };
        int[] oy = { 0, 0, 1, -1 };

        for (int pass = 0; pass < 3; pass++)
        {
            bool changed = false;
            for (int sIdx = paths.Count - 1; sIdx >= 0; sIdx--)
            {
                List<Vector2Int> path = paths[sIdx];
                if (path == null || path.Count < 2 || path.Count >= maxAllowedLength) continue;
                Vector2Int dir = path[0] - path[1];
                Vector2Int tail = path[path.Count - 1];

                for (int d = 0; d < 4; d++)
                {
                    int nx = tail.x + ox[d], ny = tail.y + oy[d];
                    if (nx < 0 || nx >= cols || ny < 0 || ny >= rows || !unassigned[nx, ny])
                        continue;
                    if (IsCellOnRayInBounds(path[0].x, path[0].y, dir.x, dir.y, cols, rows, nx, ny))
                        continue;
                    if (IsCellBlockedByEarlierSnakeRay(paths, sIdx, cols, rows, nx, ny))
                        continue;

                    Vector2Int cell = new Vector2Int(nx, ny);
                    path.Add(cell);
                    unassigned[nx, ny] = false;
                    allVacated?.Add(cell);
                    changed = true;
                    break;
                }
            }
            if (!changed) break;
        }
    }

    bool IsCellBlockedByEarlierSnakeRay(
        List<List<Vector2Int>> paths,
        int beforeIndex,
        int cols,
        int rows,
        int tx,
        int ty)
    {
        for (int k = 0; k < beforeIndex; k++)
        {
            List<Vector2Int> earlier = paths[k];
            if (earlier == null || earlier.Count < 2) continue;
            Vector2Int eDir = earlier[0] - earlier[1];
            if (IsCellOnRayInBounds(earlier[0].x, earlier[0].y, eDir.x, eDir.y, cols, rows, tx, ty))
                return true;
        }
        return false;
    }

    void ComputeSolveWavesAndStats(
        List<List<Vector2Int>> paths,
        int cols,
        int rows,
        out int initialFreeCount,
        out int waveCount,
        out int longRangeBlockers,
        out int totalOccupiedCells)
    {
        initialFreeCount = 0;
        waveCount = 0;
        longRangeBlockers = 0;
        totalOccupiedCells = 0;
        if (paths == null || paths.Count == 0) return;

        bool[,] occupied = new bool[cols, rows];
        foreach (List<Vector2Int> path in paths)
        {
            foreach (Vector2Int cell in path)
            {
                occupied[cell.x, cell.y] = true;
                totalOccupiedCells++;
            }
        }

        // Count snakes whose nearest forward blocker is 7-14 cells away
        foreach (List<Vector2Int> path in paths)
        {
            Vector2Int head = path[0];
            Vector2Int dir = head - path[1];
            int step = 1, x = head.x + dir.x, y = head.y + dir.y;
            while (x >= 0 && x < cols && y >= 0 && y < rows)
            {
                if (occupied[x, y])
                {
                    if (step >= 7 && step <= 14) longRangeBlockers++;
                    break;
                }
                x += dir.x;
                y += dir.y;
                step++;
            }
        }

        HashSet<int> remaining = new HashSet<int>();
        for (int i = 0; i < paths.Count; i++) remaining.Add(i);

        while (remaining.Count > 0)
        {
            List<int> clearWave = new List<int>();
            foreach (int idx in remaining)
            {
                List<Vector2Int> path = paths[idx];
                Vector2Int head = path[0];
                Vector2Int dir = head - path[1];
                int x = head.x + dir.x, y = head.y + dir.y;
                bool blocked = false;
                while (x >= 0 && x < cols && y >= 0 && y < rows)
                {
                    if (occupied[x, y])
                    {
                        blocked = true;
                        break;
                    }
                    x += dir.x;
                    y += dir.y;
                }
                if (!blocked) clearWave.Add(idx);
            }

            if (waveCount == 0)
                initialFreeCount = clearWave.Count;

            if (clearWave.Count == 0) break;
            foreach (int idx in clearWave)
            {
                remaining.Remove(idx);
                foreach (Vector2Int cell in paths[idx])
                    occupied[cell.x, cell.y] = false;
            }
            waveCount++;
        }
    }

    static bool IsCellOnRayInBounds(int hx, int hy, int rdx, int rdy, int cols, int rows, int tx, int ty)
    {
        int x = hx + rdx, y = hy + rdy;
        while (x >= 0 && x < cols && y >= 0 && y < rows)
        {
            if (x == tx && y == ty) return true;
            x += rdx;
            y += rdy;
        }
        return false;
    }

    void ApplyChallengeCameraFraming(ChallengeMode mode)
    {
        ConfigureBoardBoundsAndCamera(false);
    }

    void CollectGameplayHudCanvasGroups(Transform canvasTr)
    {
        gameplayHudCanvasGroups.Clear();
        if (canvasTr == null) return;

        AddHudCanvasGroupTarget(levelHeaderPillObj != null ? levelHeaderPillObj : (levelText != null ? levelText.gameObject : canvasTr.Find("LevelTitleText")?.gameObject));
        AddHudCanvasGroupTarget(snakeCountPill != null ? snakeCountPill.gameObject : canvasTr.Find("CountBoxBG")?.gameObject);
        AddHudCanvasGroupTarget(heartsContainer != null ? heartsContainer.gameObject : canvasTr.Find("HeartsContainer")?.gameObject);
        AddHudCanvasGroupTarget(pauseButton != null ? pauseButton.gameObject : canvasTr.Find("PauseButton")?.gameObject);
        AddHudCanvasGroupTarget(timerPillObj != null ? timerPillObj : canvasTr.Find("TopTimerPill")?.gameObject);
        AddHudCanvasGroupTarget(canvasTr.Find("LevelProgressBar")?.gameObject);
        AddHudCanvasGroupTarget(gameplayBoosterContainerObj != null ? gameplayBoosterContainerObj : canvasTr.Find("GameplayBoosterContainer")?.gameObject);
        AddHudCanvasGroupTarget(bannerAdController != null ? bannerAdController.BannerRootObject : canvasTr.Find("GameplayBannerAd")?.gameObject);
    }

    void AddHudCanvasGroupTarget(GameObject go)
    {
        if (go == null) return;
        CanvasGroup cg = go.GetComponent<CanvasGroup>();
        if (cg == null) cg = go.AddComponent<CanvasGroup>();
        if (!gameplayHudCanvasGroups.Contains(cg))
            gameplayHudCanvasGroups.Add(cg);
    }

    void SetGameplayHudAlpha(float alpha)
    {
        float clamped = Mathf.Clamp01(alpha);
        bool allowClicks = clamped > 0.5f;
        for (int i = 0; i < gameplayHudCanvasGroups.Count; i++)
        {
            CanvasGroup cg = gameplayHudCanvasGroups[i];
            if (cg == null) continue;
            cg.alpha = clamped;
            cg.interactable = allowClicks;
            cg.blocksRaycasts = allowClicks;
        }
    }

    bool IsAnyMenuOverlayOpen()
    {
        return (homeScreenObj != null && homeScreenObj.activeSelf)
            || (challengesScreenObj != null && challengesScreenObj.activeSelf)
            || (dailyRewardsScreenObj != null && dailyRewardsScreenObj.activeSelf)
            || (profileScreenObj != null && profileScreenObj.activeSelf)
            || (challengeEntryModalObj != null && challengeEntryModalObj.activeSelf)
            || (freeGiftPanelObj != null && freeGiftPanelObj.activeSelf)
            || (getFreeCoinsModalObj != null && getFreeCoinsModalObj.activeSelf)
            || (multiplayerModalObj != null && multiplayerModalObj.activeSelf)
            || (helpAboutModalController != null && helpAboutModalController.IsOpen);
    }

    void StopBoardIntroIfRunning()
    {
        boardCameraController.StopRevealAndSnapHud();
        isBoardIntroPlaying = false;
        SetGameplayHudAlpha(1f);
    }

    void ConfigureBoardBoundsAndCamera(bool playIntroIfLarge)
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            SetGameplayHudAlpha(1f);
            isBoardIntroPlaying = false;
            return;
        }

        float minWX = float.MaxValue;
        float maxWX = float.MinValue;
        float minWY = float.MaxValue;
        float maxWY = float.MinValue;

        if (gridDots != null && gridDots.Count > 0)
        {
            foreach (Vector2Int cell in gridDots.Keys)
            {
                float wx = cell.x * currentSpacing - currentOriginOffset.x;
                float wy = cell.y * currentSpacing - currentOriginOffset.y;
                if (wx < minWX) minWX = wx;
                if (wx > maxWX) maxWX = wx;
                if (wy < minWY) minWY = wy;
                if (wy > maxWY) maxWY = wy;
            }
        }
        else if (activeSnakes != null && activeSnakes.Count > 0)
        {
            for (int i = 0; i < activeSnakes.Count; i++)
            {
                SnakeController sc = activeSnakes[i];
                if (sc == null || sc.gridCells == null) continue;
                for (int j = 0; j < sc.gridCells.Count; j++)
                {
                    Vector2Int cell = sc.gridCells[j];
                    float wx = cell.x * currentSpacing - currentOriginOffset.x;
                    float wy = cell.y * currentSpacing - currentOriginOffset.y;
                    if (wx < minWX) minWX = wx;
                    if (wx > maxWX) maxWX = wx;
                    if (wy < minWY) minWY = wy;
                    if (wy > maxWY) maxWY = wy;
                }
            }
        }

        if (minWX > maxWX)
        {
            minWX = -currentOriginOffset.x;
            maxWX = (currentCols - 1) * currentSpacing - currentOriginOffset.x;
            minWY = -currentOriginOffset.y;
            maxWY = (currentRows - 1) * currentSpacing - currentOriginOffset.y;
        }

        float pad = currentSpacing * 1.15f;
        boardWorldCenter = new Vector2((minWX + maxWX) * 0.5f, (minWY + maxWY) * 0.5f);
        boardWorldHalfExtents = new Vector2(
            Mathf.Max(currentSpacing * 1.5f, (maxWX - minWX) * 0.5f + pad),
            Mathf.Max(currentSpacing * 1.5f, (maxWY - minWY) * 0.5f + pad));
        defaultCamPos = new Vector3(boardWorldCenter.x, boardWorldCenter.y, -10f);

        float aspect = Mathf.Max(0.42f, cam.aspect);
        float fullBoardOrtho = Mathf.Max(
            5.5f,
            boardWorldHalfExtents.x / (aspect * 0.90f),
            boardWorldHalfExtents.y / 0.62f);

        defaultOrthoSize = fullBoardOrtho;
        minOrthoSize = currentCols >= 30 ? 1.45f : (currentCols >= 14 ? 1.85f : 2.2f);
        maxOrthoSize = fullBoardOrtho * 1.08f;

        StopBoardIntroIfRunning();

        bool canPlayReveal = playIntroIfLarge
            && (isChallengeMode || hasStartedCurrentCampaignSession)
            && !isPaused
            && !IsAnyMenuOverlayOpen();

        boardCameraController.ConfigureBoard(
            cam,
            boardWorldCenter,
            boardWorldHalfExtents,
            defaultOrthoSize,
            minOrthoSize,
            maxOrthoSize,
            currentSpacing,
            activeSnakes.Count,
            canPlayReveal,
            levelGeneration,
            SetGameplayHudAlpha,
            visible =>
            {
                if (resetZoomBtnObj != null)
                    resetZoomBtnObj.SetActive(visible);
            },
            () =>
            {
                isBoardIntroPlaying = false;
                suppressBoardInputUntilFrame = Time.frameCount + 1;
                TryStartActiveLevelTutorial();
            });

        isBoardIntroPlaying = boardCameraController.IsRevealPlaying;
        if (!isBoardIntroPlaying)
            TryStartActiveLevelTutorial();
    }

    static bool AreAllBoosterTutorialsDone()
    {
        return PlayerPrefs.GetInt(PrefTutorialTapDoneKey, 0) == 1
            && PlayerPrefs.GetInt(PrefTutorialHintDoneKey, 0) == 1
            && PlayerPrefs.GetInt(PrefTutorialGridDoneKey, 0) == 1
            && PlayerPrefs.GetInt(PrefTutorialCleanDoneKey, 0) == 1;
    }

    void UpdateBoosterBarVisibility()
    {
        if (gameplayBoosterContainerObj == null) return;

        bool showAll = isChallengeMode || currentLevel >= 6 || AreAllBoosterTutorialsDone();
        bool showHint = showAll || currentLevel >= 3;
        bool showGrid = showAll || currentLevel >= 4;
        bool showClean = showAll || currentLevel >= 5;

        gameplayBoosterContainerObj.SetActive(showHint || showGrid || showClean);
        if (hintBoosterButtonObj != null) hintBoosterButtonObj.SetActive(showHint);
        if (gridBoosterButtonObj != null) gridBoosterButtonObj.SetActive(showGrid);
        if (cleanBoosterButtonObj != null) cleanBoosterButtonObj.SetActive(showClean);
    }

    void BuildTutorialOverlays(Transform canvasTr)
    {
        Transform existingLayer = canvasTr.Find("TutorialLayer");
        if (existingLayer != null) Destroy(existingLayer.gameObject);

        if (tutorialPointerSprite == null)
            tutorialPointerSprite = CreateTutorialPointerSprite(256);
        if (tutorialRingSprite == null)
            tutorialRingSprite = CreateCircleRingSprite(256, 0.80f, 0.96f, Color.white);

        tutorialLayerObj = new GameObject("TutorialLayer", typeof(RectTransform));
        tutorialLayerObj.transform.SetParent(canvasTr, false);
        RectTransform layerRt = tutorialLayerObj.GetComponent<RectTransform>();
        layerRt.anchorMin = Vector2.zero;
        layerRt.anchorMax = Vector2.one;
        layerRt.sizeDelta = Vector2.zero;

        // 1. Level 1 Non-Blocking Free-Snake Tap Tutorial
        tutorialTapRootObj = new GameObject(
            "TutorialTapRoot", typeof(RectTransform), typeof(CanvasGroup));
        tutorialTapRootObj.transform.SetParent(tutorialLayerObj.transform, false);
        RectTransform tapRootRt = tutorialTapRootObj.GetComponent<RectTransform>();
        tapRootRt.anchorMin = Vector2.zero;
        tapRootRt.anchorMax = Vector2.one;
        tapRootRt.sizeDelta = Vector2.zero;
        tutorialTapCanvasGroup = tutorialTapRootObj.GetComponent<CanvasGroup>();
        tutorialTapCanvasGroup.interactable = false;
        tutorialTapCanvasGroup.blocksRaycasts = false;
        tutorialTapCanvasGroup.alpha = 1f;

        GameObject tapRingObj = new GameObject(
            "TutorialTapRing", typeof(RectTransform), typeof(Image));
        tapRingObj.transform.SetParent(tutorialTapRootObj.transform, false);
        tutorialTapRingImage = tapRingObj.GetComponent<Image>();
        tutorialTapRingImage.sprite = tutorialRingSprite;
        tutorialTapRingImage.color = new Color(0.145f, 0.388f, 0.922f, 0.90f);
        tutorialTapRingImage.preserveAspect = true;
        tutorialTapRingImage.raycastTarget = false;
        tutorialTapRingRect = tapRingObj.GetComponent<RectTransform>();
        tutorialTapRingRect.anchorMin = new Vector2(0.5f, 0.5f);
        tutorialTapRingRect.anchorMax = new Vector2(0.5f, 0.5f);
        tutorialTapRingRect.sizeDelta = new Vector2(138f, 138f);

        GameObject tapPtrObj = new GameObject(
            "TutorialTapPointer", typeof(RectTransform), typeof(Image));
        tapPtrObj.transform.SetParent(tutorialTapRootObj.transform, false);
        Image tapPtrImg = tapPtrObj.GetComponent<Image>();
        tapPtrImg.sprite = tutorialPointerSprite;
        tapPtrImg.color = Color.white;
        tapPtrImg.preserveAspect = true;
        tapPtrImg.raycastTarget = false;
        tutorialTapPointerRect = tapPtrObj.GetComponent<RectTransform>();
        tutorialTapPointerRect.anchorMin = new Vector2(0.5f, 0.5f);
        tutorialTapPointerRect.anchorMax = new Vector2(0.5f, 0.5f);
        tutorialTapPointerRect.sizeDelta = new Vector2(92f, 92f);

        GameObject tapTipObj = new GameObject(
            "TutorialTapTooltip", typeof(RectTransform), typeof(Image), typeof(Shadow));
        tapTipObj.transform.SetParent(tutorialTapRootObj.transform, false);
        Image tapTipImg = tapTipObj.GetComponent<Image>();
        ApplyPillStyle(tapTipImg, uiPillSprite, 84f);
        tapTipImg.color = new Color(0.059f, 0.090f, 0.165f, 0.95f);
        tapTipImg.raycastTarget = false;
        Shadow tapTipSh = tapTipObj.GetComponent<Shadow>();
        tapTipSh.effectColor = new Color(0.02f, 0.06f, 0.16f, 0.28f);
        tapTipSh.effectDistance = new Vector2(0f, -8f);
        tutorialTapTooltipRect = tapTipObj.GetComponent<RectTransform>();
        tutorialTapTooltipRect.anchorMin = new Vector2(0.5f, 0.5f);
        tutorialTapTooltipRect.anchorMax = new Vector2(0.5f, 0.5f);
        tutorialTapTooltipRect.sizeDelta = new Vector2(680f, 84f);

        GameObject tapTipTxtObj = new GameObject("Text", typeof(RectTransform));
        tapTipTxtObj.transform.SetParent(tapTipObj.transform, false);
        tutorialTapTooltipText = tapTipTxtObj.AddComponent<TextMeshProUGUI>();
        tutorialTapTooltipText.text = "Tap a free snake to guide it out!";
        StyleBoldTMP(tutorialTapTooltipText, 30f, Color.white);
        tutorialTapTooltipText.textWrappingMode = TextWrappingModes.NoWrap;
        tutorialTapTooltipText.raycastTarget = false;
        RectTransform tapTipTxtRt = tutorialTapTooltipText.rectTransform;
        tapTipTxtRt.anchorMin = Vector2.zero;
        tapTipTxtRt.anchorMax = Vector2.one;
        tapTipTxtRt.offsetMin = new Vector2(28f, 0f);
        tapTipTxtRt.offsetMax = new Vector2(-28f, 0f);

        tutorialTapRootObj.SetActive(false);

        // 2. Levels 3-5 Dark Spotlight Booster Tutorial
        tutorialSpotlightRootObj = new GameObject(
            "TutorialSpotlightRoot", typeof(RectTransform), typeof(Image), typeof(Button), typeof(CanvasGroup));
        tutorialSpotlightRootObj.transform.SetParent(tutorialLayerObj.transform, false);
        RectTransform spotRootRt = tutorialSpotlightRootObj.GetComponent<RectTransform>();
        spotRootRt.anchorMin = Vector2.zero;
        spotRootRt.anchorMax = Vector2.one;
        spotRootRt.sizeDelta = Vector2.zero;
        Image spotDim = tutorialSpotlightRootObj.GetComponent<Image>();
        spotDim.color = new Color(15f / 255f, 23f / 255f, 42f / 255f, 0.55f);
        spotDim.raycastTarget = true;
        tutorialSpotlightCanvasGroup = tutorialSpotlightRootObj.GetComponent<CanvasGroup>();
        tutorialSpotlightCanvasGroup.alpha = 1f;
        Button spotBackdropBtn = tutorialSpotlightRootObj.GetComponent<Button>();
        spotBackdropBtn.transition = Selectable.Transition.None;
        spotBackdropBtn.onClick.AddListener(() =>
        {
            TriggerHaptic(false);
            DismissBoosterSpotlightTutorial(false);
        });

        GameObject haloObj = new GameObject(
            "SpotlightHalo", typeof(RectTransform), typeof(Image));
        haloObj.transform.SetParent(tutorialSpotlightRootObj.transform, false);
        tutorialSpotlightHaloImage = haloObj.GetComponent<Image>();
        tutorialSpotlightHaloImage.sprite = challengeSoftGlowSprite != null ? challengeSoftGlowSprite : uiCircleSprite;
        tutorialSpotlightHaloImage.color = new Color(0.220f, 0.741f, 0.973f, 0.75f);
        tutorialSpotlightHaloImage.preserveAspect = true;
        tutorialSpotlightHaloImage.raycastTarget = false;
        tutorialSpotlightHaloRect = haloObj.GetComponent<RectTransform>();
        tutorialSpotlightHaloRect.anchorMin = new Vector2(0.5f, 0.5f);
        tutorialSpotlightHaloRect.anchorMax = new Vector2(0.5f, 0.5f);
        tutorialSpotlightHaloRect.sizeDelta = new Vector2(228f, 228f);

        GameObject spotRingObj = new GameObject(
            "SpotlightRing", typeof(RectTransform), typeof(Image));
        spotRingObj.transform.SetParent(haloObj.transform, false);
        Image spotRingImg = spotRingObj.GetComponent<Image>();
        spotRingImg.sprite = tutorialRingSprite;
        spotRingImg.color = new Color(1f, 1f, 1f, 0.90f);
        spotRingImg.preserveAspect = true;
        spotRingImg.raycastTarget = false;
        spotRingObj.GetComponent<RectTransform>().sizeDelta = new Vector2(174f, 174f);

        GameObject spotBtnObj = new GameObject(
            "SpotlightTargetButton", typeof(RectTransform), typeof(Button), typeof(Image), typeof(Shadow));
        spotBtnObj.transform.SetParent(tutorialSpotlightRootObj.transform, false);
        tutorialSpotlightTargetButton = spotBtnObj.GetComponent<Button>();
        tutorialSpotlightTargetImage = spotBtnObj.GetComponent<Image>();
        ApplyCircleStyle(tutorialSpotlightTargetImage);
        tutorialSpotlightTargetImage.color = Color.white;
        AddGameplayBoosterOutline(spotBtnObj);
        Shadow spotBtnSh = spotBtnObj.GetComponent<Shadow>();
        spotBtnSh.effectColor = new Color(0.06f, 0.12f, 0.25f, 0.16f);
        spotBtnSh.effectDistance = new Vector2(0f, -6f);
        tutorialSpotlightTargetRect = spotBtnObj.GetComponent<RectTransform>();
        tutorialSpotlightTargetRect.anchorMin = new Vector2(0.5f, 0.5f);
        tutorialSpotlightTargetRect.anchorMax = new Vector2(0.5f, 0.5f);
        tutorialSpotlightTargetRect.sizeDelta = new Vector2(146f, 146f);

        GameObject spotIconObj = new GameObject(
            "Icon", typeof(RectTransform), typeof(Image));
        spotIconObj.transform.SetParent(spotBtnObj.transform, false);
        tutorialSpotlightTargetIcon = spotIconObj.GetComponent<Image>();
        tutorialSpotlightTargetIcon.color = Color.white;
        tutorialSpotlightTargetIcon.preserveAspect = true;
        tutorialSpotlightTargetIcon.raycastTarget = false;
        spotIconObj.GetComponent<RectTransform>().sizeDelta = new Vector2(76f, 76f);

        tutorialSpotlightTargetBadge = CreateHudCountBadge(
            spotBtnObj.transform, "SpotlightCountBadge", new Vector2(146f, 146f), true);

        tutorialSpotlightTargetButton.onClick.AddListener(() =>
        {
            TriggerHaptic(false);
            DismissBoosterSpotlightTutorial(true);
        });

        GameObject spotTipObj = new GameObject(
            "SpotlightTooltip", typeof(RectTransform), typeof(Image), typeof(Shadow));
        spotTipObj.transform.SetParent(tutorialSpotlightRootObj.transform, false);
        Image spotTipBg = spotTipObj.GetComponent<Image>();
        ApplyPillStyle(spotTipBg, uiPillSprite, 90f);
        spotTipBg.color = new Color(0.059f, 0.090f, 0.165f, 0.96f);
        spotTipBg.raycastTarget = false;
        Shadow spotTipSh = spotTipObj.GetComponent<Shadow>();
        spotTipSh.effectColor = new Color(0.01f, 0.03f, 0.09f, 0.35f);
        spotTipSh.effectDistance = new Vector2(0f, -10f);
        tutorialSpotlightTooltipRect = spotTipObj.GetComponent<RectTransform>();
        tutorialSpotlightTooltipRect.anchorMin = new Vector2(0.5f, 0.5f);
        tutorialSpotlightTooltipRect.anchorMax = new Vector2(0.5f, 0.5f);
        tutorialSpotlightTooltipRect.sizeDelta = new Vector2(760f, 90f);

        GameObject spotTipTxtObj = new GameObject("Text", typeof(RectTransform));
        spotTipTxtObj.transform.SetParent(spotTipObj.transform, false);
        tutorialSpotlightTooltipText = spotTipTxtObj.AddComponent<TextMeshProUGUI>();
        StyleBoldTMP(tutorialSpotlightTooltipText, 28f, Color.white);
        tutorialSpotlightTooltipText.textWrappingMode = TextWrappingModes.NoWrap;
        tutorialSpotlightTooltipText.raycastTarget = false;
        RectTransform spotTipTxtRt = tutorialSpotlightTooltipText.rectTransform;
        spotTipTxtRt.anchorMin = Vector2.zero;
        spotTipTxtRt.anchorMax = Vector2.one;
        spotTipTxtRt.offsetMin = new Vector2(28f, 0f);
        spotTipTxtRt.offsetMax = new Vector2(-28f, 0f);

        GameObject spotPtrObj = new GameObject(
            "SpotlightPointer", typeof(RectTransform), typeof(Image));
        spotPtrObj.transform.SetParent(tutorialSpotlightRootObj.transform, false);
        Image spotPtrImg = spotPtrObj.GetComponent<Image>();
        spotPtrImg.sprite = tutorialPointerSprite;
        spotPtrImg.color = Color.white;
        spotPtrImg.preserveAspect = true;
        spotPtrImg.raycastTarget = false;
        tutorialSpotlightPointerRect = spotPtrObj.GetComponent<RectTransform>();
        tutorialSpotlightPointerRect.anchorMin = new Vector2(0.5f, 0.5f);
        tutorialSpotlightPointerRect.anchorMax = new Vector2(0.5f, 0.5f);
        tutorialSpotlightPointerRect.sizeDelta = new Vector2(88f, 88f);

        tutorialSpotlightRootObj.SetActive(false);
    }

    void HideAllTutorialOverlaysImmediate()
    {
        if (tutorialFadeCoroutine != null)
        {
            StopCoroutine(tutorialFadeCoroutine);
            tutorialFadeCoroutine = null;
        }
        isTapTutorialActive = false;
        isBoosterSpotlightActive = false;
        activeBoosterTutorialStep = 0;
        tutorialHighlightedSnake = null;
        if (tutorialTapCanvasGroup != null) tutorialTapCanvasGroup.alpha = 1f;
        if (tutorialSpotlightCanvasGroup != null) tutorialSpotlightCanvasGroup.alpha = 1f;
        if (tutorialTapRingImage != null) tutorialTapRingImage.enabled = false;
        if (tutorialTapRootObj != null) tutorialTapRootObj.SetActive(false);
        if (tutorialSpotlightRootObj != null) tutorialSpotlightRootObj.SetActive(false);
    }

    SnakeController FindFirstFreeActiveSnake()
    {
        for (int i = 0; i < activeSnakes.Count; i++)
        {
            SnakeController sc = activeSnakes[i];
            if (sc == null || sc.isMoving || sc.isCleared || sc.gridCells == null || sc.gridCells.Count < 2)
                continue;
            if (CheckPathClearAndDistance(sc, out _))
                return sc;
        }
        return null;
    }

    void TryStartActiveLevelTutorial()
    {
        if (tutorialLayerObj == null
            || isChallengeMode
            || !hasStartedCurrentCampaignSession
            || isPaused
            || isBoardIntroPlaying
            || IsAnyMenuOverlayOpen())
            return;

        UpdateBoosterBarVisibility();
        HideAllTutorialOverlaysImmediate();
        HideLevel2TooltipImmediate();
        PurgeOrphanedBoardCircles();

        if (currentLevel == 1 && PlayerPrefs.GetInt(PrefTutorialTapDoneKey, 0) == 0)
        {
            SnakeController freeSnake = FindFirstFreeActiveSnake();
            if (freeSnake == null || tutorialTapRootObj == null)
                return;

            tutorialHighlightedSnake = freeSnake;
            isTapTutorialActive = true;
            if (tutorialTapRingImage != null)
                tutorialTapRingImage.enabled = true;
            if (tutorialTapTooltipText != null)
                tutorialTapTooltipText.text = "Tap a free snake to guide it out!";
            if (tutorialTapCanvasGroup != null)
                tutorialTapCanvasGroup.alpha = 1f;
            tutorialTapRootObj.SetActive(true);
            tutorialLayerObj.transform.SetAsLastSibling();
            UpdateTutorialVisuals();
            return;
        }

        if (currentLevel == 3 && PlayerPrefs.GetInt(PrefTutorialHintDoneKey, 0) == 0)
        {
            if (PlayerPrefs.GetInt(PrefTutorialHintGrantedKey, 0) == 0)
            {
                PlayerPrefs.SetInt(PrefTutorialHintGrantedKey, 1);
                remainingHints++;
                SaveProgress();
                UpdateCoinAndHintUI();
                RefreshBoosterBadges();
            }
            ShowBoosterSpotlightTutorial(
                3,
                hintBoosterButtonObj,
                "Stuck? Tap Hint to highlight a free snake!",
                hintIconSprite,
                hintBadgeText != null ? hintBadgeText.text : "1");
            return;
        }

        if (currentLevel == 4 && PlayerPrefs.GetInt(PrefTutorialGridDoneKey, 0) == 0)
        {
            if (PlayerPrefs.GetInt(PrefTutorialGridGrantedKey, 0) == 0)
            {
                PlayerPrefs.SetInt(PrefTutorialGridGrantedKey, 1);
                remainingGridGuides++;
                SaveProgress();
                UpdateCoinAndHintUI();
                RefreshBoosterBadges();
            }
            ShowBoosterSpotlightTutorial(
                4,
                gridBoosterButtonObj,
                "Tap Grid to see clear exit paths!",
                gridGuideButtonSprite,
                gridBadgeText != null ? gridBadgeText.text : "1");
            return;
        }

        if (currentLevel == 5 && PlayerPrefs.GetInt(PrefTutorialCleanDoneKey, 0) == 0)
        {
            if (PlayerPrefs.GetInt(PrefTutorialCleanGrantedKey, 0) == 0)
            {
                PlayerPrefs.SetInt(PrefTutorialCleanGrantedKey, 1);
                rewardEraserCount++;
                PlayerPrefs.SetInt(PrefCleanCountKey, rewardEraserCount);
                SaveProgress();
                UpdateCoinAndHintUI();
                RefreshBoosterBadges();
            }
            ShowBoosterSpotlightTutorial(
                5,
                cleanBoosterButtonObj,
                "Tap Clean to remove a blocking snake!",
                eraserIconSprite,
                eraserBadgeText != null ? eraserBadgeText.text : "1");
        }
    }

    void ShowBoosterSpotlightTutorial(
        int step,
        GameObject sourceButtonObj,
        string message,
        Sprite iconSprite,
        string badgeLabel)
    {
        if (tutorialSpotlightRootObj == null || sourceButtonObj == null || !sourceButtonObj.activeInHierarchy)
            return;

        Canvas.ForceUpdateCanvases();
        if (gameplayBoosterContainerObj != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(gameplayBoosterContainerObj.GetComponent<RectTransform>());

        RectTransform spotRt = tutorialSpotlightRootObj.GetComponent<RectTransform>();
        RectTransform sourceRt = sourceButtonObj.GetComponent<RectTransform>();
        Vector3 worldCenter = sourceRt.TransformPoint(sourceRt.rect.center);
        Vector2 screenCenter = RectTransformUtility.WorldToScreenPoint(null, worldCenter);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(spotRt, screenCenter, null, out Vector2 localCenter);

        activeBoosterTutorialStep = step;
        isBoosterSpotlightActive = true;

        if (tutorialSpotlightTargetRect != null)
            tutorialSpotlightTargetRect.anchoredPosition = localCenter;
        if (tutorialSpotlightHaloRect != null)
            tutorialSpotlightHaloRect.anchoredPosition = localCenter;
        if (tutorialSpotlightTargetIcon != null)
            tutorialSpotlightTargetIcon.sprite = iconSprite;
        if (tutorialSpotlightTargetBadge != null)
            tutorialSpotlightTargetBadge.text = string.IsNullOrEmpty(badgeLabel) ? "1" : badgeLabel;
        if (tutorialSpotlightTooltipText != null)
            tutorialSpotlightTooltipText.text = message;
        if (tutorialSpotlightTooltipRect != null)
            tutorialSpotlightTooltipRect.anchoredPosition = new Vector2(
                Mathf.Clamp(localCenter.x, -130f, 130f), localCenter.y + 225f);
        if (tutorialSpotlightPointerRect != null)
        {
            tutorialSpotlightPointerRect.anchoredPosition = localCenter + new Vector2(-18f, 102f);
            tutorialSpotlightPointerRect.localRotation = Quaternion.Euler(0f, 0f, 180f);
        }

        if (tutorialSpotlightCanvasGroup != null)
            tutorialSpotlightCanvasGroup.alpha = 1f;
        tutorialSpotlightRootObj.SetActive(true);
        tutorialLayerObj.transform.SetAsLastSibling();
    }

    void DismissBoosterSpotlightTutorial(bool activateBooster)
    {
        if (!isBoosterSpotlightActive) return;

        int completedStep = activeBoosterTutorialStep;
        isBoosterSpotlightActive = false;
        activeBoosterTutorialStep = 0;
        suppressBoardInputUntilFrame = Time.frameCount + 1;

        if (completedStep == 3)
            PlayerPrefs.SetInt(PrefTutorialHintDoneKey, 1);
        else if (completedStep == 4)
            PlayerPrefs.SetInt(PrefTutorialGridDoneKey, 1);
        else if (completedStep == 5)
            PlayerPrefs.SetInt(PrefTutorialCleanDoneKey, 1);
        PlayerPrefs.Save();

        if (tutorialFadeCoroutine != null)
            StopCoroutine(tutorialFadeCoroutine);
        tutorialFadeCoroutine = StartCoroutine(FadeOutTutorialRootRoutine(tutorialSpotlightRootObj, tutorialSpotlightCanvasGroup));

        if (!activateBooster) return;

        if (completedStep == 3)
            GiveHint();
        else if (completedStep == 4)
            UseGridGuide();
        else if (completedStep == 5)
            BeginTutorialCleanSelection();
    }

    void CompleteTapTutorialSmoothly()
    {
        if (!isTapTutorialActive) return;

        isTapTutorialActive = false;
        tutorialHighlightedSnake = null;
        PlayerPrefs.SetInt(PrefTutorialTapDoneKey, 1);
        PlayerPrefs.Save();

        if (tutorialFadeCoroutine != null)
            StopCoroutine(tutorialFadeCoroutine);
        tutorialFadeCoroutine = StartCoroutine(FadeOutTutorialRootRoutine(tutorialTapRootObj, tutorialTapCanvasGroup));
    }

    IEnumerator FadeOutTutorialRootRoutine(GameObject rootObj, CanvasGroup group)
    {
        if (rootObj == null) yield break;
        if (group == null)
        {
            rootObj.SetActive(false);
            tutorialFadeCoroutine = null;
            yield break;
        }

        float elapsed = 0f;
        const float duration = 0.18f;
        float startAlpha = group.alpha;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(startAlpha, 0f, Mathf.Clamp01(elapsed / duration));
            yield return null;
        }

        group.alpha = 0f;
        rootObj.SetActive(false);
        group.alpha = 1f;
        tutorialFadeCoroutine = null;
    }

    void UpdateTutorialVisuals()
    {
        if (tutorialLayerObj == null) return;

        bool suppressForUi = isPaused || isBoardIntroPlaying || IsAnyMenuOverlayOpen();

        if (isTapTutorialActive && tutorialTapRootObj != null)
        {
            bool anyMovedOrExited = activeSnakes.Count < initialSnakeCountInLevel;
            if (!anyMovedOrExited)
            {
                for (int i = 0; i < activeSnakes.Count; i++)
                {
                    SnakeController s = activeSnakes[i];
                    if (s != null && (s.isMoving || s.isCleared))
                    {
                        anyMovedOrExited = true;
                        break;
                    }
                }
            }

            if (tutorialHighlightedSnake == null
                || tutorialHighlightedSnake.isCleared
                || tutorialHighlightedSnake.isMoving
                || anyMovedOrExited)
            {
                CompleteTapTutorialSmoothly();
            }
            else if (suppressForUi)
            {
                if (tutorialTapRootObj.activeSelf)
                    tutorialTapRootObj.SetActive(false);
            }
            else
            {
                if (!tutorialTapRootObj.activeSelf)
                    tutorialTapRootObj.SetActive(true);

                Camera cam = Camera.main;
                if (tutorialTapRootRect == null)
                    tutorialTapRootRect = tutorialTapRootObj.GetComponent<RectTransform>();
                RectTransform tapRootRt = tutorialTapRootRect;
                if (cam != null && tapRootRt != null && tutorialHighlightedSnake.gridCells != null && tutorialHighlightedSnake.gridCells.Count >= 2)
                {
                    Vector2Int c0 = tutorialHighlightedSnake.gridCells[0];
                    Vector2Int c1 = tutorialHighlightedSnake.gridCells[1];
                    Vector2 w0 = new Vector2(c0.x * currentSpacing - currentOriginOffset.x, c0.y * currentSpacing - currentOriginOffset.y);
                    Vector2 w1 = new Vector2(c1.x * currentSpacing - currentOriginOffset.x, c1.y * currentSpacing - currentOriginOffset.y);
                    Vector3 worldTarget = new Vector3(Mathf.Lerp(w0.x, w1.x, 0.35f), Mathf.Lerp(w0.y, w1.y, 0.35f), 0f);
                    Vector2 screenPt = cam.WorldToScreenPoint(worldTarget);
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(tapRootRt, screenPt, null, out Vector2 localPt);

                    float pulseCycle = Mathf.Repeat(Time.unscaledTime * 1.15f, 1f);
                    if (tutorialTapRingRect != null)
                    {
                        tutorialTapRingRect.anchoredPosition = localPt;
                        tutorialTapRingRect.localScale = Vector3.one * Mathf.Lerp(0.68f, 1.38f, pulseCycle);
                    }
                    if (tutorialTapRingImage != null)
                    {
                        Color rc = tutorialTapRingImage.color;
                        rc.a = (1f - pulseCycle) * 0.90f;
                        tutorialTapRingImage.color = rc;
                    }
                    if (tutorialTapPointerRect != null)
                    {
                        float bob = Mathf.Sin(Time.unscaledTime * 5.2f) * 11f;
                        tutorialTapPointerRect.anchoredPosition = localPt + new Vector2(36f, -50f + bob);
                    }
                    if (tutorialTapTooltipRect != null)
                    {
                        float tipY = localPt.y > 40f ? localPt.y - 245f : localPt.y - 315f;
                        tipY = Mathf.Clamp(tipY, -560f, 340f);
                        tutorialTapTooltipRect.anchoredPosition = new Vector2(Mathf.Clamp(localPt.x, -160f, 160f), tipY);
                    }
                }
            }
        }

        if (isBoosterSpotlightActive && tutorialSpotlightRootObj != null)
        {
            if (suppressForUi)
            {
                if (tutorialSpotlightRootObj.activeSelf)
                    tutorialSpotlightRootObj.SetActive(false);
            }
            else
            {
                if (!tutorialSpotlightRootObj.activeSelf)
                    tutorialSpotlightRootObj.SetActive(true);
                float pulse = Mathf.Sin(Time.unscaledTime * 4.2f) * 0.5f + 0.5f;
                if (tutorialSpotlightHaloRect != null)
                    tutorialSpotlightHaloRect.localScale = Vector3.one * Mathf.Lerp(0.94f, 1.12f, pulse);
                if (tutorialSpotlightTargetRect != null && tutorialSpotlightPointerRect != null)
                {
                    float bob = Mathf.Sin(Time.unscaledTime * 5.4f) * 11f;
                    tutorialSpotlightPointerRect.anchoredPosition =
                        tutorialSpotlightTargetRect.anchoredPosition + new Vector2(-18f, 102f + bob);
                }
            }
        }
    }

    Sprite CreateTutorialPointerSprite(int size)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);
        float aa = 4.5f / size;

        Vector2 fingerTip = new Vector2(-0.18f, 0.54f);
        Vector2 fingerBase = new Vector2(0.06f, -0.04f);
        Vector2 thumbTip = new Vector2(-0.34f, 0.02f);
        Vector2 thumbBase = new Vector2(-0.12f, -0.22f);
        Vector2 midKnuckle = new Vector2(0.18f, 0.04f);
        Vector2 midEnd = new Vector2(0.22f, -0.18f);
        Vector2 ringKnuckle = new Vector2(0.32f, -0.02f);
        Vector2 ringEnd = new Vector2(0.34f, -0.22f);
        Vector2 palmA = new Vector2(0.02f, -0.26f);
        Vector2 palmB = new Vector2(0.22f, -0.28f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                Vector2 p = new Vector2(nx, ny);

                float sdFinger = DistPointToSegment(p, fingerTip, fingerBase) - 0.115f;
                float sdThumb = DistPointToSegment(p, thumbTip, thumbBase) - 0.095f;
                float sdMid = DistPointToSegment(p, midKnuckle, midEnd) - 0.095f;
                float sdRing = DistPointToSegment(p, ringKnuckle, ringEnd) - 0.088f;
                float sdPalm = DistPointToSegment(p, palmA, palmB) - 0.215f;

                float sd = Mathf.Min(sdFinger, Mathf.Min(sdThumb, Mathf.Min(sdMid, Mathf.Min(sdRing, sdPalm))));
                float outerAlpha = Mathf.Clamp01((0.052f - sd) / aa);
                if (outerAlpha <= 0f)
                {
                    t.SetPixel(x, y, Color.clear);
                    continue;
                }

                float fillMask = Mathf.Clamp01(-sd / aa);
                Color outlineCol = new Color(0.059f, 0.090f, 0.165f, 1f); // #0F172A
                Color fillCol = Color.Lerp(new Color(0.93f, 0.96f, 1f, 1f), Color.white, Mathf.Clamp01((ny + 0.5f) * 0.8f));
                Color c = Color.Lerp(outlineCol, fillCol, fillMask);
                c.a = outerAlpha;
                t.SetPixel(x, y, c);
            }
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    // POINTS 1 & 5: ADDICTIVE LONG-BACKBONE + INTERLOCKING SERPENTINE GENERATOR
    // Pass 1 carves LONG SPINE/BACKBONE SNAKES (8 to 18 blocks) that span across the board (just like Arrow Puzzle image (6).jpg!),
    // Pass 2 & 3 wrap medium and compact interlocking snakes around those long backbones so zero space is wasted!
    void GenerateAddictiveLongSpineMaze(int level, int seed, bool isDailyChallenge150Plus)
    {
        WithSeededRandomState(seed, () => GenerateAddictiveLongSpineMazeCore(level, seed, isDailyChallenge150Plus));
    }

    static void WithSeededRandomState(int seed, System.Action generate)
    {
        Random.State previousRandomState = Random.state;
        try
        {
            Random.InitState(seed);
            generate();
        }
        finally
        {
            Random.state = previousRandomState;
        }
    }

    void GenerateAddictiveLongSpineMazeCore(int level, int seed, bool isDailyChallenge150Plus)
    {
        List<List<Vector2Int>> carvedSnakes;
        if (isDailyChallenge150Plus)
        {
            carvedSnakes = null;
            int bestSnakeCount = 0;
            int bestCols = 0;
            int bestRows = 0;
            const int generationAttempts = 6;
            const int minimumDailySnakes = 130;

            for (int attempt = 0; attempt < generationAttempts; attempt++)
            {
                int attemptSeed = seed + attempt * 7919;
                Random.InitState(attemptSeed);
                List<List<Vector2Int>> candidate = GenerateSnakePaths(
                    level, attemptSeed, true, 0, out int candidateCols, out int candidateRows);

                if (candidate.Count > bestSnakeCount && IsCarvedSnakeOrderSolvable(candidate, candidateCols, candidateRows))
                {
                    carvedSnakes = candidate;
                    bestSnakeCount = candidate.Count;
                    bestCols = candidateCols;
                    bestRows = candidateRows;
                }

                if (candidate.Count >= minimumDailySnakes &&
                    IsCarvedSnakeOrderSolvable(candidate, candidateCols, candidateRows))
                {
                    carvedSnakes = candidate;
                    bestCols = candidateCols;
                    bestRows = candidateRows;
                    break;
                }
            }

            if (carvedSnakes == null || carvedSnakes.Count == 0)
            {
                Debug.LogError(
                    $"Daily challenge generation failed solvability check for seed {seed}.",
                    this);
                return;
            }

            currentCols = bestCols;
            currentRows = bestRows;
        }
        else if (level >= 6)
        {
            carvedSnakes = GenerateReverseInsertionCampaignMaze(
                level, seed, out int revCols, out int revRows);
            currentCols = revCols;
            currentRows = revRows;
        }
        else
        {
            carvedSnakes = null;
            List<List<Vector2Int>> fallbackCandidate = null;
            int fallbackCols = 0, fallbackRows = 0, fallbackScore = int.MinValue;
            int bestScore = int.MinValue;
            int bestCols = 0;
            int bestRows = 0;
            int campaignAttempts = level >= 3 ? 6 : 4;
            int minTargetWaves = level <= 2 ? 3 : (level == 3 ? 5 : 6);
            int maxAllowedFree = 2;
            int targetMinSnakes = 3;
            int targetMaxSnakes = 22;

            for (int attempt = 0; attempt < campaignAttempts; attempt++)
            {
                int attemptSeed = seed + attempt * 7919;
                Random.InitState(attemptSeed);
                List<List<Vector2Int>> candidate = GenerateSnakePaths(
                    level, attemptSeed, false, challengeRunCount, out int candCols, out int candRows);

                if (candidate == null || candidate.Count == 0
                    || !SimulateFullPeel(candidate, candCols, candRows, out int freeCount, out int waveCount, out _, out int longRangeBlockers))
                    continue;

                EvaluateCampaignMazeMetrics(
                    candidate, candCols, candRows,
                    out float inwardOuterPct, out int gatekeeperCount);

                int occCount = 0;
                for (int s = 0; s < candidate.Count; s++) occCount += candidate[s].Count;
                int totalMask = candCols * candRows;
                float ratio = totalMask > 0 ? occCount / (float)totalMask : 1f;
                int score = Mathf.RoundToInt(ratio * 12000f);
                if (candidate.Count >= targetMinSnakes && candidate.Count <= targetMaxSnakes)
                    score += 3600;
                else
                    score -= Mathf.Min(Mathf.Abs(candidate.Count - targetMinSnakes), Mathf.Abs(candidate.Count - targetMaxSnakes)) * 110;

                if (level >= 3)
                {
                    if (freeCount >= 1 && freeCount <= maxAllowedFree)
                        score += 5200;
                    else
                        score -= Mathf.Abs(freeCount - maxAllowedFree) * 2600;

                    score += Mathf.Min(waveCount, 22) * 180;
                    if (waveCount >= minTargetWaves) score += 2200;
                    else score -= (minTargetWaves - waveCount) * 520;
                    score += Mathf.RoundToInt(inwardOuterPct * 55f);
                    if (inwardOuterPct >= 80f) score += 2400;
                    score += gatekeeperCount * 90 + longRangeBlockers * 85;
                }

                if (score > fallbackScore)
                {
                    fallbackScore = score;
                    fallbackCandidate = candidate;
                    fallbackCols = candCols;
                    fallbackRows = candRows;
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    carvedSnakes = candidate;
                    bestCols = candCols;
                    bestRows = candRows;
                }
            }

            if (carvedSnakes == null && fallbackCandidate != null)
            {
                carvedSnakes = fallbackCandidate;
                bestCols = fallbackCols;
                bestRows = fallbackRows;
            }

            if (carvedSnakes == null)
                carvedSnakes = GenerateSnakePaths(
                    level, seed, false, challengeRunCount, out currentCols, out currentRows);
            else
            {
                currentCols = bestCols;
                currentRows = bestRows;
            }
        }

        currentSpacing = 5.5f / Mathf.Max(currentCols, currentRows - 1);
        float snakeWidth = GetGameplaySnakeWidth(currentCols, currentSpacing);
        currentOriginOffset = new Vector2((currentCols - 1) * currentSpacing * 0.5f, (currentRows - 1) * currentSpacing * 0.5f + 0.20f);

        bool[,] occupied = new bool[currentCols, currentRows];
        List<Vector2Int> allSnakeOccupiedCells = new List<Vector2Int>();

        foreach (var path in carvedSnakes)
            SpawnAndRegisterSnake(path, occupied, allSnakeOccupiedCells, snakeWidth);

        BuildDotsUnderSnakesOnly(allSnakeOccupiedCells, currentSpacing, currentOriginOffset);
    }

    List<List<Vector2Int>> CaptureCurrentSnakePathsForAudit()
    {
        List<List<Vector2Int>> paths = new List<List<Vector2Int>>(activeSnakes.Count);
        for (int i = 0; i < activeSnakes.Count; i++)
        {
            SnakeController sc = activeSnakes[i];
            if (sc != null && !sc.isCleared && sc.gridCells != null && sc.gridCells.Count >= 2)
                paths.Add(sc.gridCells);
        }
        return paths;
    }

    static void EvaluateCampaignMazeMetrics(
        List<List<Vector2Int>> paths,
        int cols,
        int rows,
        out float inwardOuterPct,
        out int gatekeeperCount,
        bool[,] shapeMask = null)
    {
        inwardOuterPct = 100f;
        gatekeeperCount = 0;
        if (paths == null || paths.Count == 0 || cols <= 0 || rows <= 0)
            return;

        bool[,] occupied = new bool[cols, rows];
        for (int i = 0; i < paths.Count; i++)
        {
            List<Vector2Int> p = paths[i];
            if (p == null) continue;
            for (int c = 0; c < p.Count; c++)
            {
                Vector2Int cell = p[c];
                if (cell.x >= 0 && cell.x < cols && cell.y >= 0 && cell.y < rows)
                    occupied[cell.x, cell.y] = true;
            }
        }

        int outerTotal = 0;
        int outerLockedOrInward = 0;

        for (int i = 0; i < paths.Count; i++)
        {
            List<Vector2Int> p = paths[i];
            if (p == null || p.Count < 2) continue;

            if (p.Count >= 8)
            {
                int turns = 0;
                Vector2Int prevDir = p[0] - p[1];
                for (int s = 1; s < p.Count - 1; s++)
                {
                    Vector2Int segDir = p[s] - p[s + 1];
                    if (segDir != prevDir)
                    {
                        turns++;
                        prevDir = segDir;
                    }
                }
                if (turns >= 3) gatekeeperCount++;
            }

            Vector2Int head = p[0];
            bool nearEdge = head.x <= 1 || head.x >= cols - 2 || head.y <= 1 || head.y >= rows - 2;
            if (!nearEdge && shapeMask != null)
            {
                nearEdge = !shapeMask[head.x - 1, head.y]
                    || !shapeMask[head.x + 1, head.y]
                    || !shapeMask[head.x, head.y - 1]
                    || !shapeMask[head.x, head.y + 1];
            }
            if (!nearEdge) continue;

            outerTotal++;
            Vector2Int dir = head - p[1];
            float inwardDot = (cols * 0.5f - head.x) * dir.x + (rows * 0.5f - head.y) * dir.y;
            bool blocked = false;
            int rx = head.x + dir.x, ry = head.y + dir.y;
            while (rx >= 0 && rx < cols && ry >= 0 && ry < rows)
            {
                if (occupied[rx, ry])
                {
                    blocked = true;
                    break;
                }
                rx += dir.x;
                ry += dir.y;
            }

            if (inwardDot > 0.25f || (blocked && inwardDot >= -0.25f))
                outerLockedOrInward++;
        }

        if (outerTotal > 0)
            inwardOuterPct = (outerLockedOrInward * 100f) / outerTotal;
    }

    static int[,] CreateInitializedWaveGrid(int cols, int rows)
    {
        int[,] grid = new int[cols, rows];
        for (int x = 0; x < cols; x++)
            for (int y = 0; y < rows; y++)
                grid[x, y] = -1;
        return grid;
    }

    static int ComputeRaySnakeWave(
        int hx,
        int hy,
        int rdx,
        int rdy,
        int cols,
        int rows,
        int[,] waveGrid,
        out int firstBlockerDist)
    {
        firstBlockerDist = -1;
        int maxHitWave = -1;
        int step = 1;
        int x = hx + rdx;
        int y = hy + rdy;
        while (x >= 0 && x < cols && y >= 0 && y < rows)
        {
            int w = waveGrid[x, y];
            if (w >= 0)
            {
                if (firstBlockerDist < 0) firstBlockerDist = step;
                if (w > maxHitWave) maxHitWave = w;
            }
            x += rdx;
            y += rdy;
            step++;
        }
        return maxHitWave < 0 ? 0 : (maxHitWave + 1);
    }

    private struct CampaignBottleneckSpec
    {
        public string tierName;
        public int cols;
        public int rows;
        public int minSnakes;
        public int idealSnakes;
        public int maxSnakes;
        public int minInitialFree;
        public int maxInitialFree;
        public int minWaves;
        public float maxAvgFree60;
        public float minOuterBlockedPct;
        public bool isSpike;
        public bool preferSingleKey;
    }

    private struct ReverseHeadCandidate
    {
        public int x;
        public int y;
        public int dir;
        public int score;
        public int rayLenToEdge;
    }

    CampaignBottleneckSpec GetCampaignBottleneckSpec(int level)
    {
        if (level == 6)
            return new CampaignBottleneckSpec { tierName = "Playful Flow", cols = 10, rows = 11, minSnakes = 28, idealSnakes = 30, maxSnakes = 32, minInitialFree = 2, maxInitialFree = 3, minWaves = 9, maxAvgFree60 = 4.2f, minOuterBlockedPct = 72f, isSpike = false, preferSingleKey = false };
        if (level == 7)
            return new CampaignBottleneckSpec { tierName = "Playful Flow", cols = 11, rows = 12, minSnakes = 34, idealSnakes = 36, maxSnakes = 38, minInitialFree = 2, maxInitialFree = 3, minWaves = 11, maxAvgFree60 = 4.0f, minOuterBlockedPct = 75f, isSpike = false, preferSingleKey = false };
        if (level == 8)
            return new CampaignBottleneckSpec { tierName = "Tricky Spike", cols = 12, rows = 13, minSnakes = 44, idealSnakes = 47, maxSnakes = 50, minInitialFree = 1, maxInitialFree = 2, minWaves = 15, maxAvgFree60 = 2.8f, minOuterBlockedPct = 82f, isSpike = true, preferSingleKey = false };
        if (level == 9)
            return new CampaignBottleneckSpec { tierName = "Playful Breather", cols = 11, rows = 13, minSnakes = 38, idealSnakes = 41, maxSnakes = 44, minInitialFree = 2, maxInitialFree = 3, minWaves = 12, maxAvgFree60 = 3.8f, minOuterBlockedPct = 75f, isSpike = false, preferSingleKey = false };
        if (level == 10)
            return new CampaignBottleneckSpec { tierName = "Normal Boss Spike", cols = 13, rows = 15, minSnakes = 54, idealSnakes = 58, maxSnakes = 62, minInitialFree = 1, maxInitialFree = 2, minWaves = 18, maxAvgFree60 = 2.6f, minOuterBlockedPct = 85f, isSpike = true, preferSingleKey = false };

        int cycle = (level - 11) % 4;
        int tierIdx = Mathf.Max(0, (level - 11) / 4);
        int tierBonus = tierIdx * 14;

        switch (cycle)
        {
            case 0:
            {
                int target = Mathf.Min(120, 54 + tierBonus);
                int c = Mathf.Clamp(14 + tierIdx, 14, 19);
                int r = Mathf.Clamp(16 + (tierIdx * 3) / 2, 16, 23);
                return new CampaignBottleneckSpec { tierName = "Playful Hard Flow", cols = c, rows = r, minSnakes = target - 3, idealSnakes = target, maxSnakes = target + 4, minInitialFree = 2, maxInitialFree = 3, minWaves = 16, maxAvgFree60 = 3.6f, minOuterBlockedPct = 76f, isSpike = false, preferSingleKey = false };
            }
            case 1:
            {
                int target = Mathf.Min(132, 60 + tierBonus);
                int c = Mathf.Clamp(15 + tierIdx, 15, 20);
                int r = Mathf.Clamp(17 + (tierIdx * 3) / 2, 17, 24);
                return new CampaignBottleneckSpec { tierName = "Rhythmic Interlock Flow", cols = c, rows = r, minSnakes = target - 3, idealSnakes = target, maxSnakes = target + 4, minInitialFree = 2, maxInitialFree = 3, minWaves = 18, maxAvgFree60 = 3.4f, minOuterBlockedPct = 78f, isSpike = false, preferSingleKey = false };
            }
            case 2:
            {
                int target = Mathf.Min(145, 74 + tierBonus);
                int c = Mathf.Clamp(16 + tierIdx, 16, 21);
                int r = Mathf.Clamp(19 + (tierIdx * 3) / 2, 19, 25);
                return new CampaignBottleneckSpec { tierName = "Tricky Trap Spike", cols = c, rows = r, minSnakes = target - 3, idealSnakes = target, maxSnakes = target + 4, minInitialFree = 1, maxInitialFree = 2, minWaves = 22, maxAvgFree60 = 2.6f, minOuterBlockedPct = 82f, isSpike = true, preferSingleKey = false };
            }
            default:
            {
                int target = Mathf.Min(155, 86 + tierBonus);
                int c = Mathf.Clamp(17 + tierIdx, 17, 22);
                int r = Mathf.Clamp(21 + (tierIdx * 3) / 2, 21, 27);
                return new CampaignBottleneckSpec { tierName = "Brutal Hard Boss Spike", cols = c, rows = r, minSnakes = target - 3, idealSnakes = target, maxSnakes = Mathf.Min(158, target + 4), minInitialFree = 1, maxInitialFree = 2, minWaves = 26, maxAvgFree60 = 2.2f, minOuterBlockedPct = 85f, isSpike = true, preferSingleKey = true };
            }
        }
    }

    bool SimulateFullPeel(
        List<List<Vector2Int>> paths,
        int cols,
        int rows,
        out int initialFreeCount,
        out int totalWaves,
        out float avgFreeFirst60Pct,
        out int longRangeBlockCount)
    {
        initialFreeCount = 0;
        totalWaves = 0;
        avgFreeFirst60Pct = 0f;
        longRangeBlockCount = 0;
        if (paths == null || paths.Count == 0 || cols <= 0 || rows <= 0)
            return false;

        int n = paths.Count;
        bool[,] occupied = new bool[cols, rows];
        for (int i = 0; i < n; i++)
        {
            List<Vector2Int> path = paths[i];
            if (path == null || path.Count < 2)
                return false;

            HashSet<Vector2Int> pathSet = new HashSet<Vector2Int>();
            for (int c = 0; c < path.Count; c++)
            {
                Vector2Int cell = path[c];
                if (cell.x < 0 || cell.x >= cols || cell.y < 0 || cell.y >= rows
                    || occupied[cell.x, cell.y] || !pathSet.Add(cell))
                    return false;
                if (c > 0 && Mathf.Abs(path[c - 1].x - cell.x) + Mathf.Abs(path[c - 1].y - cell.y) != 1)
                    return false;
                occupied[cell.x, cell.y] = true;
            }

            Vector2Int dCheck = path[0] - path[1];
            if (Mathf.Abs(dCheck.x) + Mathf.Abs(dCheck.y) != 1)
                return false;
        }

        for (int i = 0; i < n; i++)
        {
            Vector2Int head = paths[i][0];
            Vector2Int dir = head - paths[i][1];
            int step = 1, x = head.x + dir.x, y = head.y + dir.y;
            while (x >= 0 && x < cols && y >= 0 && y < rows)
            {
                if (occupied[x, y])
                {
                    if (step >= 5) longRangeBlockCount++;
                    break;
                }
                x += dir.x;
                y += dir.y;
                step++;
            }
        }

        bool[] cleared = new bool[n];
        int clearedCount = 0;
        int target60Count = Mathf.Max(1, Mathf.CeilToInt(n * 0.65f));
        int waveFreeSum60 = 0;
        int waveSamples60 = 0;
        List<int> freedNow = new List<int>(Mathf.Min(n, 32));

        while (clearedCount < n)
        {
            freedNow.Clear();
            for (int i = 0; i < n; i++)
            {
                if (cleared[i]) continue;
                Vector2Int head = paths[i][0];
                Vector2Int dir = head - paths[i][1];
                int rx = head.x + dir.x, ry = head.y + dir.y;
                bool blocked = false;
                while (rx >= 0 && rx < cols && ry >= 0 && ry < rows)
                {
                    if (occupied[rx, ry])
                    {
                        blocked = true;
                        break;
                    }
                    rx += dir.x;
                    ry += dir.y;
                }
                if (!blocked)
                    freedNow.Add(i);
            }

            if (freedNow.Count == 0)
                return false;

            if (totalWaves == 0)
                initialFreeCount = freedNow.Count;
            if (clearedCount < target60Count)
            {
                waveFreeSum60 += freedNow.Count;
                waveSamples60++;
            }
            totalWaves++;

            for (int k = 0; k < freedNow.Count; k++)
            {
                int idx = freedNow[k];
                cleared[idx] = true;
                clearedCount++;
                List<Vector2Int> cp = paths[idx];
                for (int c = 0; c < cp.Count; c++)
                    occupied[cp[c].x, cp[c].y] = false;
            }
        }

        avgFreeFirst60Pct = waveSamples60 > 0 ? waveFreeSum60 / (float)waveSamples60 : initialFreeCount;
        return clearedCount == n;
    }

    private enum CampaignBoardShape
    {
        Heart = 0,
        FullRectangle = 1,
        Diamond = 2,
        Crown = 3,
        SquareBlock = 4,
        Shield = 5,
        Hourglass = 6,
        Star = 7,
        Butterfly = 8,
        Hexagon = 9,
        PlusCross = 10,
        LeafApple = 11
    }

    static bool IsMaskCellActive(bool[,] mask, int x, int y)
    {
        return mask == null || mask[x, y];
    }

    /// <summary>
    /// Deterministically rotates through all 12 campaign board shapes for Level 6+ without back-to-back repeats.
    /// </summary>
    static CampaignBoardShape SelectCampaignBoardShape(int level)
    {
        const int shapeCount = 12;
        int offset = Mathf.Max(0, level - 6);
        int cycleIdx = offset / shapeCount;
        int slotIdx = offset % shapeCount;

        int[] deck = new int[shapeCount];
        int prevLastShape = (int)CampaignBoardShape.FullRectangle; // Level 5 ends on rectangle

        for (int c = 0; c <= cycleIdx; c++)
        {
            for (int i = 0; i < shapeCount; i++)
                deck[i] = i;

            uint s = (uint)(0x9E3779B9u ^ (uint)(c + 1) * 0x85EBCA6Bu);
            for (int i = shapeCount - 1; i > 0; i--)
            {
                s ^= s << 13;
                s ^= s >> 17;
                s ^= s << 5;
                int j = (int)(s % (uint)(i + 1));
                int tmp = deck[i];
                deck[i] = deck[j];
                deck[j] = tmp;
            }

            if (deck[0] == prevLastShape)
            {
                int tmp = deck[0];
                deck[0] = deck[1];
                deck[1] = tmp;
            }
            prevLastShape = deck[shapeCount - 1];
        }

        return (CampaignBoardShape)deck[slotIdx];
    }

    static bool IsCellInsideCampaignShapeMask(int x, int y, int cols, int rows, CampaignBoardShape shape)
    {
        if (shape == CampaignBoardShape.FullRectangle || shape == CampaignBoardShape.SquareBlock)
            return true;

        float nx = cols > 1 ? ((x / (float)(cols - 1)) * 2f) - 1f : 0f;
        float ny = rows > 1 ? ((y / (float)(rows - 1)) * 2f) - 1f : 0f;
        float ax = Mathf.Abs(nx);
        float ay = Mathf.Abs(ny);

        switch (shape)
        {
            case CampaignBoardShape.Heart:
            {
                float hx = nx * 1.05f;
                float hy = ny * 1.10f + 0.14f;
                float a = hx * hx + hy * hy - 1.02f;
                return (a * a * a - hx * hx * hy * hy * hy) <= 0.08f;
            }
            case CampaignBoardShape.Diamond:
                return (ax + ay) <= 1.16f;
            case CampaignBoardShape.Crown:
            {
                if (ny < -0.92f || ax > 0.96f)
                    return false;
                float maxBaseHalf = Mathf.Lerp(0.84f, 0.96f, Mathf.InverseLerp(-0.92f, 0.84f, ny));
                if (ax > maxBaseHalf)
                    return false;
                if (ny <= -0.06f)
                    return true;
                float centerSpire = 0.96f - 2.15f * ax;
                float sideSpire = 0.84f - 1.85f * Mathf.Abs(ax - 0.78f);
                return ny <= Mathf.Max(centerSpire, sideSpire);
            }
            case CampaignBoardShape.Shield:
            {
                if (ny < -0.96f || ax > 0.92f)
                    return false;
                if (ny >= -0.05f)
                    return ny <= (0.88f + 0.10f * Mathf.Cos(nx * Mathf.PI));
                return ax <= 0.92f * Mathf.Pow(Mathf.Clamp01((ny + 0.96f) / 0.91f), 0.60f);
            }
            case CampaignBoardShape.Hourglass:
            {
                if (ay > 0.96f)
                    return false;
                float halfW = ay >= 0.78f
                    ? 0.94f
                    : Mathf.Lerp(0.28f, 0.94f, Mathf.SmoothStep(0f, 1f, ay / 0.78f));
                return ax <= halfW;
            }
            case CampaignBoardShape.Star:
            {
                float sx = nx * 1.04f;
                float sy = ny + 0.06f;
                float ang = Mathf.Atan2(sx, sy);
                float sector = Mathf.Abs(Mathf.Repeat(ang * (5f / (2f * Mathf.PI)) + 0.5f, 1f) * 2f - 1f);
                float rMax = Mathf.Lerp(1.06f, 0.50f, Mathf.Pow(sector, 0.85f));
                return (sx * sx + sy * sy) <= (rMax * rMax);
            }
            case CampaignBoardShape.Butterfly:
            {
                if (ax <= 0.22f && ny >= -0.78f && ny <= 0.62f)
                    return true;
                float ux = (ax - 0.52f) / 0.46f;
                float uy = (ny - (0.34f + ax * 0.24f)) / 0.44f;
                if (ux * ux + uy * uy <= 1.0f)
                    return true;
                float lx = (ax - 0.44f) / 0.40f;
                float ly = (ny + 0.48f) / 0.38f;
                return (lx * lx + ly * ly) <= 1.0f;
            }
            case CampaignBoardShape.Hexagon:
                return ax <= 0.92f && ay <= 0.96f && (ax * 0.52f + ay) <= 1.04f;
            case CampaignBoardShape.PlusCross:
                return (ax <= 0.36f && ay <= 0.96f) || (ay <= 0.36f && ax <= 0.96f);
            case CampaignBoardShape.LeafApple:
            {
                float u = (nx + ny) * 0.70710678f;
                if (u < -1.08f || u > 1.08f)
                    return false;
                float v = (-nx + ny) * 0.70710678f;
                float vCurve = v - 0.08f * Mathf.Sin(u * 2.0f);
                float uNorm = u / 1.14f;
                float maxV = 0.62f * Mathf.Max(0f, 1f - uNorm * uNorm);
                return Mathf.Abs(vCurve) <= maxV;
            }
            default:
                return true;
        }
    }

    static bool[,] BuildCampaignShapeMask(int cols, int rows, CampaignBoardShape shape, out int activeCount)
    {
        bool[,] raw = new bool[cols, rows];
        activeCount = 0;
        for (int x = 0; x < cols; x++)
        {
            for (int y = 0; y < rows; y++)
            {
                if (IsCellInsideCampaignShapeMask(x, y, cols, rows, shape))
                {
                    raw[x, y] = true;
                    activeCount++;
                }
            }
        }

        if (shape == CampaignBoardShape.FullRectangle || shape == CampaignBoardShape.SquareBlock)
            return raw;

        // Keep only the largest 4-connected silhouette component so zero isolated cells remain
        bool[,] visited = new bool[cols, rows];
        int[] ox = { 1, -1, 0, 0 };
        int[] oy = { 0, 0, 1, -1 };
        List<Vector2Int> largestComp = null;
        Queue<Vector2Int> q = new Queue<Vector2Int>();

        for (int x = 0; x < cols; x++)
        {
            for (int y = 0; y < rows; y++)
            {
                if (!raw[x, y] || visited[x, y])
                    continue;
                List<Vector2Int> comp = new List<Vector2Int>();
                visited[x, y] = true;
                q.Enqueue(new Vector2Int(x, y));
                while (q.Count > 0)
                {
                    Vector2Int cur = q.Dequeue();
                    comp.Add(cur);
                    for (int d = 0; d < 4; d++)
                    {
                        int adjX = cur.x + ox[d];
                        int adjY = cur.y + oy[d];
                        if (adjX >= 0 && adjX < cols && adjY >= 0 && adjY < rows
                            && raw[adjX, adjY] && !visited[adjX, adjY])
                        {
                            visited[adjX, adjY] = true;
                            q.Enqueue(new Vector2Int(adjX, adjY));
                        }
                    }
                }
                if (largestComp == null || comp.Count > largestComp.Count)
                    largestComp = comp;
            }
        }

        if (largestComp == null || largestComp.Count == activeCount)
            return raw;

        bool[,] clean = new bool[cols, rows];
        for (int i = 0; i < largestComp.Count; i++)
            clean[largestComp[i].x, largestComp[i].y] = true;
        activeCount = largestComp.Count;
        return clean;
    }

    static float GetCampaignShapePreferredAspect(CampaignBoardShape shape, float fallbackAspect)
    {
        switch (shape)
        {
            case CampaignBoardShape.SquareBlock:
            case CampaignBoardShape.Star:
            case CampaignBoardShape.PlusCross:
            case CampaignBoardShape.LeafApple:
                return 1.00f;
            case CampaignBoardShape.Butterfly:
                return 1.08f;
            case CampaignBoardShape.Crown:
                return 1.04f;
            case CampaignBoardShape.Hourglass:
                return 0.86f;
            case CampaignBoardShape.Heart:
            case CampaignBoardShape.Diamond:
            case CampaignBoardShape.Shield:
            case CampaignBoardShape.Hexagon:
                return 0.92f;
            default:
                return fallbackAspect;
        }
    }

    static void BuildShapedCampaignSpecAndMask(
        CampaignBottleneckSpec baseSpec,
        CampaignBoardShape shape,
        out CampaignBottleneckSpec shapedSpec,
        out bool[,] shapeMask,
        out int activeMaskCells)
    {
        shapedSpec = baseSpec;
        if (shape == CampaignBoardShape.FullRectangle)
        {
            shapeMask = BuildCampaignShapeMask(baseSpec.cols, baseSpec.rows, shape, out activeMaskCells);
            return;
        }

        int targetArea = Mathf.Max(baseSpec.cols * baseSpec.rows, baseSpec.idealSnakes * 3);
        if (shape == CampaignBoardShape.SquareBlock)
        {
            int side = Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(targetArea)), baseSpec.cols, 34);
            shapedSpec.cols = side;
            shapedSpec.rows = side;
            shapeMask = BuildCampaignShapeMask(side, side, shape, out activeMaskCells);
            return;
        }

        float aspect = GetCampaignShapePreferredAspect(shape, baseSpec.cols / (float)Mathf.Max(1, baseSpec.rows));
        float estFill = 0.60f;
        switch (shape)
        {
            case CampaignBoardShape.Star: estFill = 0.50f; break;
            case CampaignBoardShape.LeafApple: estFill = 0.54f; break;
            case CampaignBoardShape.Butterfly: estFill = 0.56f; break;
            case CampaignBoardShape.PlusCross: estFill = 0.59f; break;
            case CampaignBoardShape.Hourglass: estFill = 0.62f; break;
            case CampaignBoardShape.Crown:
            case CampaignBoardShape.Diamond:
            case CampaignBoardShape.Heart: estFill = 0.64f; break;
            case CampaignBoardShape.Hexagon:
            case CampaignBoardShape.Shield: estFill = 0.73f; break;
        }

        int startRows = Mathf.Clamp(Mathf.RoundToInt(Mathf.Sqrt(targetArea / Mathf.Max(0.4f, estFill * aspect))), 11, 35);
        int startCols = Mathf.Clamp(Mathf.RoundToInt(startRows * aspect), 11, 35);

        int idealGoal = Mathf.RoundToInt(targetArea * 1.02f);
        int minAcceptable = Mathf.RoundToInt(targetArea * 0.97f);

        int bestCols = startCols;
        int bestRows = startRows;
        bool[,] bestMask = null;
        int bestActive = 0;
        int bestDiff = int.MaxValue;

        for (int step = -2; step <= 8; step++)
        {
            int candR = Mathf.Clamp(startRows + step, 11, 35);
            int candC = Mathf.Clamp(Mathf.RoundToInt(candR * aspect), 11, 35);
            for (int dc = 0; dc <= 1; dc++)
            {
                int testC = Mathf.Clamp(candC + dc, 11, 35);
                bool[,] testMask = BuildCampaignShapeMask(testC, candR, shape, out int active);
                int diff = Mathf.Abs(active - idealGoal);
                if (active < minAcceptable)
                    diff += (minAcceptable - active) * 12;

                if (diff < bestDiff)
                {
                    bestDiff = diff;
                    bestCols = testC;
                    bestRows = candR;
                    bestMask = testMask;
                    bestActive = active;
                }
            }
        }

        shapedSpec.cols = bestCols;
        shapedSpec.rows = bestRows;
        shapeMask = bestMask ?? BuildCampaignShapeMask(bestCols, bestRows, shape, out bestActive);
        activeMaskCells = bestActive;
    }

    List<List<Vector2Int>> GenerateReverseInsertionCampaignMaze(
        int level,
        int seed,
        out int outCols,
        out int outRows)
    {
        TightMazeInterlockGenerator.BoardSpec spec = TightMazeInterlockGenerator.GetCampaignSpec(level);
        TightMazeInterlockGenerator.SilhouetteShape shape = TightMazeInterlockGenerator.SelectCampaignShape(level);
        string sourceKey = $"C:{level}";

        List<List<Vector2Int>> winner = null;
        outCols = spec.cols;
        outRows = spec.rows;
        TightMazeInterlockGenerator.PeelMetrics metrics = default;
        int acceptedSeed = seed;
        ulong acceptedSig = 0ul;

        for (int dedupeAttempt = 0; dedupeAttempt <= LevelSeedGuard.MaxDedupeRetries; dedupeAttempt++)
        {
            int candidateSeed = dedupeAttempt == 0
                ? seed
                : LevelSeedGuard.MixSeed(LevelSeedGuard.CampaignSalt, level, dedupeAttempt);

            List<List<Vector2Int>> candidate = TightMazeInterlockGenerator.GenerateCampaignBoard(
                level, candidateSeed, out int candCols, out int candRows, out TightMazeInterlockGenerator.PeelMetrics candMetrics);

            if (candidate == null || candidate.Count == 0 || !IsCarvedSnakeOrderSolvable(candidate, candCols, candRows))
                candidate = GenerateSnakePaths(level, candidateSeed + 919, false, 0, out candCols, out candRows);

            if (candidate == null || candidate.Count == 0)
                continue;

            ulong sig = LevelSeedGuard.ComputeBoardSignature((int)shape, candCols, candRows, candidate);
            winner = candidate;
            outCols = candCols;
            outRows = candRows;
            metrics = candMetrics;
            acceptedSeed = candidateSeed;
            acceptedSig = sig;

            if (dedupeAttempt == LevelSeedGuard.MaxDedupeRetries
                || !LevelSeedGuard.IsDuplicateForOtherSource(sourceKey, sig))
            {
                break;
            }
        }

        if (winner == null)
            winner = new List<List<Vector2Int>>();

        lockedLevelSeed = acceptedSeed;
        if (winner.Count > 0)
            LevelSeedGuard.RecordSignature(sourceKey, acceptedSig);

        Debug.Log(
            $"[LevelGen] L{level} ({spec.tierName}, Shape={shape}, Seed={acceptedSeed}) | Grid={outCols}x{outRows} | Snakes={winner.Count} | Occ={metrics.fillRatio:P0} | InitFree={metrics.initialFreeCount} | Waves={metrics.totalWaves} | AvgFree65={metrics.avgSimultaneousFreeFirst65Pct:F2} | MaxFree65={metrics.maxSimultaneousFreeFirst65Pct} | SameDirAdj={metrics.sameDirAdjRatio:P0} | Stubs2={metrics.twoCellStubCount}");
        return winner;
    }

    List<List<Vector2Int>> BuildReverseInsertionCandidate(
        CampaignBottleneckSpec spec,
        bool[,] shapeMask,
        int activeMaskCells,
        int attemptSeed)
    {
        int cols = spec.cols;
        int rows = spec.rows;
        int[] dx = { 0, 1, 0, -1 };
        int[] dy = { 1, 0, -1, 0 };

        bool[,] occupied = new bool[cols, rows];
        int[,] cellDirGrid = new int[cols, rows];
        int[,] rayUnblockedCover = new int[cols, rows];
        int[,] rayTotalCover = new int[cols, rows];
        int[,] rayBestDist = new int[cols, rows];
        int[] dirCounts = new int[4];

        List<List<Vector2Int>> placed = new List<List<Vector2Int>>(spec.idealSnakes + 8);
        List<int> placedDirs = new List<int>(spec.idealSnakes + 8);
        List<bool> placedHasBlocker = new List<bool>(spec.idealSnakes + 8);

        int remainingEmpty = activeMaskCells > 0 ? activeMaskCells : (cols * rows);
        int unblockedCount = 0;

        void CommitReverseSnake(List<Vector2Int> path, int dir)
        {
            int newIdx = placed.Count;
            placed.Add(path);
            placedDirs.Add(dir);
            placedHasBlocker.Add(false);
            if (dir >= 0 && dir < 4) dirCounts[dir]++;
            unblockedCount++;

            // Mark newly occupied cells AND check which earlier unblocked snakes' rays are now locked
            for (int c = 0; c < path.Count; c++)
            {
                Vector2Int cell = path[c];
                occupied[cell.x, cell.y] = true;
                cellDirGrid[cell.x, cell.y] = dir + 1;
                remainingEmpty--;
            }

            // Refresh unblocked state of earlier placed snakes when new cells cross their rays
            for (int j = 0; j < newIdx; j++)
            {
                if (placedHasBlocker[j]) continue;
                Vector2Int h = placed[j][0];
                int dJ = placedDirs[j];
                int rx = h.x + dx[dJ], ry = h.y + dy[dJ];
                bool hit = false;
                while (rx >= 0 && rx < cols && ry >= 0 && ry < rows)
                {
                    if (occupied[rx, ry])
                    {
                        hit = true;
                        break;
                    }
                    rx += dx[dJ];
                    ry += dy[dJ];
                }
                if (hit)
                {
                    placedHasBlocker[j] = true;
                    unblockedCount--;
                    int cx = h.x + dx[dJ], cy = h.y + dy[dJ];
                    while (cx >= 0 && cx < cols && cy >= 0 && cy < rows)
                    {
                        if (rayUnblockedCover[cx, cy] > 0) rayUnblockedCover[cx, cy]--;
                        cx += dx[dJ];
                        cy += dy[dJ];
                    }
                }
            }

            // Project new snake's open ray across currently empty cells
            Vector2Int nh = path[0];
            int nrx = nh.x + dx[dir], nry = nh.y + dy[dir];
            int rDist = 1;
            while (nrx >= 0 && nrx < cols && nry >= 0 && nry < rows)
            {
                rayUnblockedCover[nrx, nry]++;
                rayTotalCover[nrx, nry]++;
                if (rDist >= 5 && rDist <= 12)
                    rayBestDist[nrx, nry] = rDist;
                else if (rayBestDist[nrx, nry] == 0)
                    rayBestDist[nrx, nry] = rDist;
                nrx += dx[dir];
                nry += dy[dir];
                rDist++;
            }
        }

        // Step A: Seed 2-4 deep coiled multi-bend core snakes in board center
        int coreCount = spec.isSpike ? 2 : Random.Range(2, 5);
        int coreMinX = Mathf.Max(2, cols / 4);
        int coreMaxX = Mathf.Min(cols - 3, (cols * 3) / 4);
        int coreMinY = Mathf.Max(2, rows / 4);
        int coreMaxY = Mathf.Min(rows - 3, (rows * 3) / 4);

        for (int s = 0; s < coreCount && placed.Count < spec.idealSnakes && remainingEmpty >= 16; s++)
        {
            List<ReverseHeadCandidate> coreHeads = new List<ReverseHeadCandidate>();
            for (int searchPass = 0; searchPass < 2 && coreHeads.Count == 0; searchPass++)
            {
                int scanMinX = searchPass == 0 ? coreMinX : 0;
                int scanMaxX = searchPass == 0 ? coreMaxX : (cols - 1);
                int scanMinY = searchPass == 0 ? coreMinY : 0;
                int scanMaxY = searchPass == 0 ? coreMaxY : (rows - 1);

                for (int x = scanMinX; x <= scanMaxX; x++)
                {
                    for (int y = scanMinY; y <= scanMaxY; y++)
                    {
                        if (!IsMaskCellActive(shapeMask, x, y) || occupied[x, y]) continue;
                        for (int d = 0; d < 4; d++)
                        {
                            int nx = x - dx[d], ny = y - dy[d];
                            if (nx < 0 || nx >= cols || ny < 0 || ny >= rows || !IsMaskCellActive(shapeMask, nx, ny) || occupied[nx, ny]) continue;
                            if (IsRayClearOfOccupiedGrid(occupied, cols, rows, x, y, dx[d], dy[d], out int rEdge) && rEdge >= 4)
                            {
                                int lockScore = rayUnblockedCover[x, y] > 0 ? -1500 : 0;
                                coreHeads.Add(new ReverseHeadCandidate
                                {
                                    x = x,
                                    y = y,
                                    dir = d,
                                    rayLenToEdge = rEdge,
                                    score = lockScore + dirCounts[d] * 80 - Mathf.Min(rEdge, 10) * 35 + Random.Range(-20, 21)
                                });
                            }
                        }
                    }
                }
            }
            if (coreHeads.Count == 0) break;
            coreHeads.Sort((a, b) => a.score.CompareTo(b.score));

            int slotsLeft = Mathf.Max(1, spec.idealSnakes - placed.Count);
            int maxAllowed = Mathf.Max(4, remainingEmpty - (slotsLeft - 1) * 3);
            int cMinL = Mathf.Clamp(6, 4, maxAllowed);
            int cMaxL = Mathf.Clamp(12, cMinL, Mathf.Min(14, maxAllowed));

            for (int h = 0; h < Mathf.Min(coreHeads.Count, 12); h++)
            {
                ReverseHeadCandidate hc = coreHeads[h];
                List<Vector2Int> grown = GrowReverseBottleneckPath(
                    occupied, rayUnblockedCover, rayTotalCover, rayBestDist,
                    dx, dy, cols, rows, hc.x, hc.y, hc.dir, cMinL, cMaxL,
                    s > 0 && spec.isSpike, ((attemptSeed + s) % 2 == 0) ? 1 : -1, true, shapeMask);
                if (grown != null)
                {
                    CommitReverseSnake(grown, hc.dir);
                    break;
                }
            }
        }

        // Step B: Active Ray-Locking Placement (maintain bottleneck funnel <= maxInitialFree!)
        List<ReverseHeadCandidate> heads = new List<ReverseHeadCandidate>(cols * 2 + rows * 2);
        int safety = 0;
        int maxSafety = spec.maxSnakes * 3 + 40;
        while (safety < maxSafety && placed.Count < spec.idealSnakes && remainingEmpty >= 3)
        {
            safety++;
            heads.Clear();

            // O(cols * rows) directional scans find every forward ray that is 100% clear of already-placed snakes
            // Dir 0: UP (+Y)
            for (int x = 0; x < cols; x++)
            {
                for (int y = rows - 1; y >= 1; y--)
                {
                    if (occupied[x, y]) break;
                    if (!IsMaskCellActive(shapeMask, x, y)) continue;
                    if (IsMaskCellActive(shapeMask, x, y - 1) && !occupied[x, y - 1])
                        AppendReverseHeadCandidate(x, y, 0, (rows - 1) - y, cols, rows, dx, dy, occupied, cellDirGrid, rayUnblockedCover, rayTotalCover, rayBestDist, dirCounts, unblockedCount, spec, placed.Count, heads, shapeMask);
                }
            }
            // Dir 2: DOWN (-Y)
            for (int x = 0; x < cols; x++)
            {
                for (int y = 0; y < rows - 1; y++)
                {
                    if (occupied[x, y]) break;
                    if (!IsMaskCellActive(shapeMask, x, y)) continue;
                    if (IsMaskCellActive(shapeMask, x, y + 1) && !occupied[x, y + 1])
                        AppendReverseHeadCandidate(x, y, 2, y, cols, rows, dx, dy, occupied, cellDirGrid, rayUnblockedCover, rayTotalCover, rayBestDist, dirCounts, unblockedCount, spec, placed.Count, heads, shapeMask);
                }
            }
            // Dir 1: RIGHT (+X)
            for (int y = 0; y < rows; y++)
            {
                for (int x = cols - 1; x >= 1; x--)
                {
                    if (occupied[x, y]) break;
                    if (!IsMaskCellActive(shapeMask, x, y)) continue;
                    if (IsMaskCellActive(shapeMask, x - 1, y) && !occupied[x - 1, y])
                        AppendReverseHeadCandidate(x, y, 1, (cols - 1) - x, cols, rows, dx, dy, occupied, cellDirGrid, rayUnblockedCover, rayTotalCover, rayBestDist, dirCounts, unblockedCount, spec, placed.Count, heads, shapeMask);
                }
            }
            // Dir 3: LEFT (-X)
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < cols - 1; x++)
                {
                    if (occupied[x, y]) break;
                    if (!IsMaskCellActive(shapeMask, x, y)) continue;
                    if (IsMaskCellActive(shapeMask, x + 1, y) && !occupied[x + 1, y])
                        AppendReverseHeadCandidate(x, y, 3, x, cols, rows, dx, dy, occupied, cellDirGrid, rayUnblockedCover, rayTotalCover, rayBestDist, dirCounts, unblockedCount, spec, placed.Count, heads, shapeMask);
                }
            }

            if (heads.Count == 0)
                break;

            heads.Sort((a, b) => a.score.CompareTo(b.score));

            int slotsLeft = Mathf.Max(1, spec.idealSnakes - placed.Count);
            float avgRem = remainingEmpty / (float)slotsLeft;
            int maxAllowed = Mathf.Max(2, remainingEmpty - (slotsLeft - 1) * 3);

            int minL, maxL;
            if (avgRem <= 3.1f)
            {
                minL = Mathf.Min(3, maxAllowed);
                maxL = Mathf.Min(5, maxAllowed);
            }
            else if (avgRem <= 4.5f)
            {
                minL = Mathf.Min(3, maxAllowed);
                maxL = Mathf.Clamp(Mathf.RoundToInt(avgRem + 2.4f), minL + 1, Mathf.Min(9, maxAllowed));
            }
            else
            {
                minL = Mathf.Clamp(Mathf.RoundToInt(avgRem * 0.78f), 4, Mathf.Min(7, maxAllowed));
                maxL = Mathf.Clamp(Mathf.RoundToInt(avgRem + 4.5f), minL + 2, Mathf.Min(14, maxAllowed));
            }

            bool mustLockUnblocked = unblockedCount >= spec.maxInitialFree && DoesAnyEmptyCellHaveUnblockedRay(occupied, rayUnblockedCover, cols, rows, shapeMask);
            List<Vector2Int> chosenPath = null;
            int chosenDir = 0;

            int tryCap = Mathf.Min(heads.Count, 30);
            for (int pass = 0; pass < 2 && chosenPath == null; pass++)
            {
                bool enforceLock = mustLockUnblocked && pass == 0;
                for (int h = 0; h < tryCap; h++)
                {
                    ReverseHeadCandidate cand = heads[h];
                    if (enforceLock && cand.rayLenToEdge <= 1 && unblockedCount >= spec.maxInitialFree)
                        continue;

                    int turnSign = ((attemptSeed + placed.Count + h) % 2 == 0) ? 1 : -1;
                    List<Vector2Int> path = GrowReverseBottleneckPath(
                        occupied, rayUnblockedCover, rayTotalCover, rayBestDist,
                        dx, dy, cols, rows, cand.x, cand.y, cand.dir, minL, maxL,
                        enforceLock, turnSign, false, shapeMask);

                    if (path == null && minL > 3 && pass == 1)
                    {
                        path = GrowReverseBottleneckPath(
                            occupied, rayUnblockedCover, rayTotalCover, rayBestDist,
                            dx, dy, cols, rows, cand.x, cand.y, cand.dir, 3, Mathf.Min(5, maxL),
                            false, turnSign, false, shapeMask);
                    }

                    if (path != null)
                    {
                        chosenPath = path;
                        chosenDir = cand.dir;
                        break;
                    }
                }
            }

            if (chosenPath == null)
                break;

            CommitReverseSnake(chosenPath, chosenDir);
        }

        // Step B-Seal: Tightly seal interior gaps & hit target snake count cleanly via Acyclic Pocket Insertion
        InsertPocketSnakesAcyclically(placed, occupied, cols, rows, dx, dy, dirCounts, spec, attemptSeed, shapeMask);

        // Final 1-cell ray-safe tail orphan absorption
        AbsorbTailOrphansInReverseOrder(placed, occupied, cols, rows, 15, shapeMask);

        // Reverse list so index 0 exits FIRST (Move 0 opening key) and index last exits LAST (core seed)
        List<List<Vector2Int>> forwardOrder = new List<List<Vector2Int>>(placed.Count);
        for (int i = placed.Count - 1; i >= 0; i--)
            forwardOrder.Add(placed[i]);

        return forwardOrder;
    }

    static bool IsRayClearOfOccupiedGrid(
        bool[,] occupied, int cols, int rows, int hx, int hy, int rdx, int rdy, out int rayEdgeDist)
    {
        rayEdgeDist = 0;
        int x = hx + rdx, y = hy + rdy;
        while (x >= 0 && x < cols && y >= 0 && y < rows)
        {
            if (occupied[x, y])
                return false;
            rayEdgeDist++;
            x += rdx;
            y += rdy;
        }
        return true;
    }

    static bool DoesAnyEmptyCellHaveUnblockedRay(
        bool[,] occupied, int[,] rayUnblockedCover, int cols, int rows, bool[,] shapeMask = null)
    {
        for (int x = 0; x < cols; x++)
            for (int y = 0; y < rows; y++)
                if (IsMaskCellActive(shapeMask, x, y) && !occupied[x, y] && rayUnblockedCover[x, y] > 0)
                    return true;
        return false;
    }

    static void AppendReverseHeadCandidate(
        int hx,
        int hy,
        int dirIdx,
        int rayLenToEdge,
        int cols,
        int rows,
        int[] dx,
        int[] dy,
        bool[,] occupied,
        int[,] cellDirGrid,
        int[,] rayUnblockedCover,
        int[,] rayTotalCover,
        int[,] rayBestDist,
        int[] dirCounts,
        int currentUnblockedCount,
        CampaignBottleneckSpec spec,
        int placedCount,
        List<ReverseHeadCandidate> output,
        bool[,] shapeMask = null)
    {
        int rdx = dx[dirIdx], rdy = dy[dirIdx];
        int minD = Mathf.Min(Mathf.Min(dirCounts[0], dirCounts[1]), Mathf.Min(dirCounts[2], dirCounts[3]));
        int score = (dirCounts[dirIdx] - minD) * 95;

        bool onOuter = hx <= 1 || hx >= cols - 2 || hy <= 1 || hy >= rows - 2;
        if (!onOuter && shapeMask != null)
        {
            onOuter = !shapeMask[hx - 1, hy] || !shapeMask[hx + 1, hy]
                || !shapeMask[hx, hy - 1] || !shapeMask[hx, hy + 1];
        }

        int maskRaySteps = rayLenToEdge;
        if (shapeMask != null)
        {
            maskRaySteps = 0;
            int mx = hx + rdx, my = hy + rdy;
            while (mx >= 0 && mx < cols && my >= 0 && my < rows && shapeMask[mx, my])
            {
                maskRaySteps++;
                mx += rdx;
                my += rdy;
            }
        }

        if (onOuter)
        {
            float inwardDot = (cols * 0.5f - hx) * rdx + (rows * 0.5f - hy) * rdy;
            if (maskRaySteps <= 1)
            {
                if (currentUnblockedCount >= spec.maxInitialFree || placedCount < spec.idealSnakes - 2)
                    score += 18000;
                else
                    score += 1800;
            }
            else if (inwardDot > 0.25f)
            {
                score -= 920;
                if (maskRaySteps >= 5) score -= 340;
            }
            else if (maskRaySteps >= 4)
            {
                score -= 480;
            }
            else
            {
                score += 650;
            }
        }
        else
        {
            if (maskRaySteps <= 2 && currentUnblockedCount >= spec.maxInitialFree)
                score += 4200;
            else if (maskRaySteps >= 5 && maskRaySteps <= 12)
                score -= 220;
        }

        if (rayUnblockedCover[hx, hy] > 0)
        {
            score -= 2600;
            int bd = rayBestDist[hx, hy];
            if (bd >= 5 && bd <= 12)
                score -= 1400;
        }
        else
        {
            // Also check if neck/near neighbor sits directly on an unblocked ray
            int nx = hx - rdx, ny = hy - rdy;
            if (nx >= 0 && nx < cols && ny >= 0 && ny < rows && rayUnblockedCover[nx, ny] > 0)
            {
                score -= 2100;
                int bd = rayBestDist[nx, ny];
                if (bd >= 5 && bd <= 12) score -= 1100;
            }
            else if (rayTotalCover[hx, hy] > 0)
            {
                score -= 420;
            }
        }

        // Anti-parallel stack guard
        int px = -rdy, py = rdx;
        int sameDirNeighbors = 0;
        for (int pk = -2; pk <= 2; pk++)
        {
            if (pk == 0) continue;
            int sx = hx + pk * px, sy = hy + pk * py;
            if (sx >= 0 && sx < cols && sy >= 0 && sy < rows && cellDirGrid[sx, sy] == dirIdx + 1)
                sameDirNeighbors++;
        }
        if (sameDirNeighbors >= 2)
            score += 4500;
        else if (sameDirNeighbors == 1)
            score += 360;

        score += Random.Range(-35, 36);
        output.Add(new ReverseHeadCandidate
        {
            x = hx,
            y = hy,
            dir = dirIdx,
            score = score,
            rayLenToEdge = maskRaySteps
        });
    }

    static List<Vector2Int> GrowReverseBottleneckPath(
        bool[,] occupied,
        int[,] rayUnblockedCover,
        int[,] rayTotalCover,
        int[,] rayBestDist,
        int[] dx,
        int[] dy,
        int cols,
        int rows,
        int hx,
        int hy,
        int dir,
        int minLen,
        int maxLen,
        bool requireLockUnblockedRay,
        int turnSign,
        bool preferExtraBends,
        bool[,] shapeMask = null)
    {
        int nx = hx - dx[dir], ny = hy - dy[dir];
        if (nx < 0 || nx >= cols || ny < 0 || ny >= rows || !IsMaskCellActive(shapeMask, nx, ny) || occupied[nx, ny])
            return null;

        List<Vector2Int> cells = new List<Vector2Int>(maxLen)
        {
            new Vector2Int(hx, hy),
            new Vector2Int(nx, ny)
        };

        bool lockedAnyUnblocked = rayUnblockedCover[hx, hy] > 0 || rayUnblockedCover[nx, ny] > 0;
        int targetLen = Random.Range(minLen, maxLen + 1);
        int cx = nx, cy = ny, lastDir = dir, straightRun = 1;
        int desiredRun = preferExtraBends ? Random.Range(2, 4) : Random.Range(2, 5);
        int rdx = dx[dir], rdy = dy[dir];
        int[] ox = { 1, -1, 0, 0 };
        int[] oy = { 0, 0, 1, -1 };

        for (int step = 2; step < targetLen; step++)
        {
            int bestD = -1;
            int bestSc = int.MaxValue;

            for (int candD = 0; candD < 4; candD++)
            {
                int bx = cx - dx[candD], by = cy - dy[candD];
                if (bx < 0 || bx >= cols || by < 0 || by >= rows || !IsMaskCellActive(shapeMask, bx, by) || occupied[bx, by])
                    continue;
                Vector2Int candCell = new Vector2Int(bx, by);
                if (cells.Contains(candCell))
                    continue;
                if (IsCellOnRayInBounds(hx, hy, rdx, rdy, cols, rows, bx, by))
                    continue;

                int wallCount = 0;
                int selfCoilHug = 0;
                int ownDeg = 0;
                int orphanPenalty = 0;
                for (int k = 0; k < 4; k++)
                {
                    int qx = bx + ox[k], qy = by + oy[k];
                    if (qx < 0 || qx >= cols || qy < 0 || qy >= rows || !IsMaskCellActive(shapeMask, qx, qy) || occupied[qx, qy])
                    {
                        wallCount++;
                        continue;
                    }
                    int selfIdx = cells.IndexOf(new Vector2Int(qx, qy));
                    if (selfIdx >= 0)
                    {
                        if (selfIdx <= cells.Count - 3)
                            selfCoilHug++;
                        continue;
                    }

                    ownDeg++;
                    int nbFree = 0;
                    for (int m = 0; m < 4; m++)
                    {
                        int rx = qx + ox[m], ry = qy + oy[m];
                        if (rx < 0 || rx >= cols || ry < 0 || ry >= rows) continue;
                        if (rx == bx && ry == by) continue;
                        if (IsMaskCellActive(shapeMask, rx, ry) && !occupied[rx, ry] && !cells.Contains(new Vector2Int(rx, ry)))
                            nbFree++;
                    }
                    if (nbFree == 0) orphanPenalty += 620;
                    else if (nbFree == 1) orphanPenalty += 28;
                }

                int sc = orphanPenalty - wallCount * 22 - selfCoilHug * 32 - (ownDeg <= 1 ? 45 : 0);

                if (rayUnblockedCover[bx, by] > 0 && !lockedAnyUnblocked)
                {
                    sc -= 5800;
                    int bd = rayBestDist[bx, by];
                    if (bd >= 5 && bd <= 12) sc -= 1800;
                }
                else if (rayTotalCover[bx, by] > 0)
                {
                    sc -= 850;
                    int bd = rayBestDist[bx, by];
                    if (bd >= 5 && bd <= 12) sc -= 650;
                }

                if (straightRun < desiredRun)
                {
                    if (candD == lastDir) sc -= 32;
                }
                else if ((lastDir + turnSign + 4) % 4 == candD)
                {
                    sc -= 78;
                }
                else if (candD != lastDir)
                {
                    sc -= 46;
                }

                sc += Random.Range(-6, 7);
                if (sc < bestSc)
                {
                    bestSc = sc;
                    bestD = candD;
                }
            }

            if (bestD < 0)
                break;

            int addX = cx - dx[bestD], addY = cy - dy[bestD];
            cells.Add(new Vector2Int(addX, addY));
            if (rayUnblockedCover[addX, addY] > 0)
                lockedAnyUnblocked = true;

            cx = addX;
            cy = addY;
            if (bestD == lastDir)
                straightRun++;
            else
            {
                straightRun = 1;
                desiredRun = preferExtraBends ? Random.Range(2, 4) : Random.Range(2, 5);
            }
            lastDir = bestD;
        }

        if (cells.Count < minLen)
            return null;
        if (requireLockUnblockedRay && !lockedAnyUnblocked)
            return null;
        return cells;
    }

    void InsertPocketSnakesAcyclically(
        List<List<Vector2Int>> placed,
        bool[,] occupied,
        int cols,
        int rows,
        int[] dx,
        int[] dy,
        int[] dirCounts,
        CampaignBottleneckSpec spec,
        int attemptSeed,
        bool[,] shapeMask = null)
    {
        int[,] cellOwnerIdx = new int[cols, rows];
        int[,] maxVictimIdxOnCell = new int[cols, rows];
        int maxIterations = cols * rows + 24;

        for (int pass = 0; pass < 2; pass++)
        {
            int passMinLen = pass == 0 ? 3 : 2;
            int passMaxLen = pass == 0 ? 8 : 4;
            int guard = 0;

            while (placed.Count < spec.maxSnakes && guard < maxIterations)
            {
                guard++;
                for (int x = 0; x < cols; x++)
                {
                    for (int y = 0; y < rows; y++)
                    {
                        cellOwnerIdx[x, y] = -1;
                        maxVictimIdxOnCell[x, y] = -1;
                    }
                }

                for (int j = 0; j < placed.Count; j++)
                {
                    List<Vector2Int> p = placed[j];
                    for (int c = 0; c < p.Count; c++)
                        cellOwnerIdx[p[c].x, p[c].y] = j;

                    Vector2Int h = p[0];
                    Vector2Int dirV = h - p[1];
                    int rx = h.x + dirV.x, ry = h.y + dirV.y;
                    while (rx >= 0 && rx < cols && ry >= 0 && ry < rows)
                    {
                        if (!occupied[rx, ry] && j > maxVictimIdxOnCell[rx, ry])
                            maxVictimIdxOnCell[rx, ry] = j;
                        rx += dirV.x;
                        ry += dirV.y;
                    }
                }

                List<Vector3Int> gapHeads = new List<Vector3Int>();
                List<int> gapMinBlockers = new List<int>();
                List<int> gapScores = new List<int>();

                for (int x = 0; x < cols; x++)
                {
                    for (int y = 0; y < rows; y++)
                    {
                        if (!IsMaskCellActive(shapeMask, x, y) || occupied[x, y]) continue;
                        int reqAfter = maxVictimIdxOnCell[x, y];
                        for (int d = 0; d < 4; d++)
                        {
                            int nx = x - dx[d], ny = y - dy[d];
                            if (nx < 0 || nx >= cols || ny < 0 || ny >= rows || !IsMaskCellActive(shapeMask, nx, ny) || occupied[nx, ny]) continue;

                            int minBlocker = placed.Count;
                            int blockersHit = 0;
                            int firstBlockStep = -1;
                            int rx = x + dx[d], ry = y + dy[d], step = 1;
                            while (rx >= 0 && rx < cols && ry >= 0 && ry < rows)
                            {
                                int owner = cellOwnerIdx[rx, ry];
                                if (owner >= 0)
                                {
                                    blockersHit++;
                                    if (firstBlockStep < 0) firstBlockStep = step;
                                    if (owner < minBlocker) minBlocker = owner;
                                }
                                rx += dx[d];
                                ry += dy[d];
                                step++;
                            }

                            int headReqAfter = Mathf.Max(reqAfter, maxVictimIdxOnCell[nx, ny]);
                            if (headReqAfter >= minBlocker)
                                continue;
                            // Avoid inserting at Move-0 end if we don't want to inflate opening keys
                            if (minBlocker == placed.Count && blockersHit == 0 && headReqAfter < placed.Count - 1 && placed.Count >= 4)
                                minBlocker = placed.Count - 1;
                            if (headReqAfter >= minBlocker)
                                continue;

                            int sc = dirCounts[d] * 60 - blockersHit * 45 - (headReqAfter >= 0 ? 180 : 0);
                            if (firstBlockStep >= 5 && firstBlockStep <= 12) sc -= 320;
                            else if (firstBlockStep < 0) sc += 900;

                            gapHeads.Add(new Vector3Int(x, y, d));
                            gapMinBlockers.Add(minBlocker);
                            gapScores.Add(sc + Random.Range(-15, 16));
                        }
                    }
                }

                if (gapHeads.Count == 0)
                    break;

                List<int> order = new List<int>(gapHeads.Count);
                for (int i = 0; i < gapHeads.Count; i++) order.Add(i);
                order.Sort((a, b) => gapScores[a].CompareTo(gapScores[b]));

                List<Vector2Int> bestGapPath = null;
                int bestGapDir = 0;
                int bestInsertIdx = placed.Count;

                int[] ox = { 1, -1, 0, 0 };
                int[] oy = { 0, 0, 1, -1 };
                int tryGapCap = Mathf.Min(order.Count, 32);

                for (int g = 0; g < tryGapCap; g++)
                {
                    int idx = order[g];
                    Vector3Int gh = gapHeads[idx];
                    int hx = gh.x, hy = gh.y, dir = gh.z;
                    int minBlocker = gapMinBlockers[idx];
                    int nx = hx - dx[dir], ny = hy - dy[dir];

                    List<Vector2Int> cells = new List<Vector2Int>(passMaxLen)
                    {
                        new Vector2Int(hx, hy),
                        new Vector2Int(nx, ny)
                    };
                    int maxVictimAcross = Mathf.Max(maxVictimIdxOnCell[hx, hy], maxVictimIdxOnCell[nx, ny]);
                    int cx = nx, cy = ny, lastDir = dir, straightRun = 1;
                    int targetLen = Random.Range(passMinLen, passMaxLen + 1);
                    int turnSign = ((attemptSeed + guard + g) % 2 == 0) ? 1 : -1;

                    for (int step = 2; step < targetLen; step++)
                    {
                        int bestD = -1;
                        int bestBodySc = int.MaxValue;
                        for (int candD = 0; candD < 4; candD++)
                        {
                            int bx = cx - dx[candD], by = cy - dy[candD];
                            if (bx < 0 || bx >= cols || by < 0 || by >= rows || !IsMaskCellActive(shapeMask, bx, by) || occupied[bx, by]) continue;
                            Vector2Int bc = new Vector2Int(bx, by);
                            if (cells.Contains(bc)) continue;
                            if (IsCellOnRayInBounds(hx, hy, dx[dir], dy[dir], cols, rows, bx, by)) continue;
                            if (maxVictimIdxOnCell[bx, by] >= minBlocker) continue;

                            int ownDeg = 0;
                            int walls = 0;
                            for (int k = 0; k < 4; k++)
                            {
                                int qx = bx + ox[k], qy = by + oy[k];
                                if (qx < 0 || qx >= cols || qy < 0 || qy >= rows || !IsMaskCellActive(shapeMask, qx, qy) || occupied[qx, qy])
                                    walls++;
                                else if (!cells.Contains(new Vector2Int(qx, qy)))
                                    ownDeg++;
                            }
                            int sc = -walls * 20 - (ownDeg <= 1 ? 35 : 0);
                            if (straightRun < 2 && candD == lastDir) sc -= 18;
                            else if ((lastDir + turnSign + 4) % 4 == candD) sc -= 30;
                            if (maxVictimIdxOnCell[bx, by] >= 0) sc -= 90;
                            if (sc < bestBodySc)
                            {
                                bestBodySc = sc;
                                bestD = candD;
                            }
                        }
                        if (bestD < 0) break;
                        int ax = cx - dx[bestD], ay = cy - dy[bestD];
                        cells.Add(new Vector2Int(ax, ay));
                        if (maxVictimIdxOnCell[ax, ay] > maxVictimAcross)
                            maxVictimAcross = maxVictimIdxOnCell[ax, ay];
                        cx = ax;
                        cy = ay;
                        straightRun = (bestD == lastDir) ? straightRun + 1 : 1;
                        lastDir = bestD;
                    }

                    if (cells.Count >= passMinLen && maxVictimAcross < minBlocker)
                    {
                        bestGapPath = cells;
                        bestGapDir = dir;
                        bestInsertIdx = Mathf.Clamp(minBlocker, maxVictimAcross + 1, placed.Count);
                        if (bestInsertIdx == placed.Count && maxVictimAcross + 1 < placed.Count && placed.Count >= 4)
                            bestInsertIdx = placed.Count - 1;
                        break;
                    }
                }

                if (bestGapPath == null)
                    break;

                placed.Insert(bestInsertIdx, bestGapPath);
                if (bestGapDir >= 0 && bestGapDir < 4) dirCounts[bestGapDir]++;
                for (int c = 0; c < bestGapPath.Count; c++)
                    occupied[bestGapPath[c].x, bestGapPath[c].y] = true;
            }
        }
    }

    static void AbsorbTailOrphansInReverseOrder(
        List<List<Vector2Int>> placed,
        bool[,] occupied,
        int cols,
        int rows,
        int maxSnakeLen,
        bool[,] shapeMask = null)
    {
        int[] ox = { 1, -1, 0, 0 };
        int[] oy = { 0, 0, 1, -1 };
        int[,] maxExitAfterIdx = new int[cols, rows];

        for (int pass = 0; pass < 2; pass++)
        {
            for (int x = 0; x < cols; x++)
                for (int y = 0; y < rows; y++)
                    maxExitAfterIdx[x, y] = -1;

            for (int m = 0; m < placed.Count; m++)
            {
                Vector2Int h = placed[m][0];
                Vector2Int dV = h - placed[m][1];
                int rx = h.x + dV.x, ry = h.y + dV.y;
                while (rx >= 0 && rx < cols && ry >= 0 && ry < rows)
                {
                    if (m > maxExitAfterIdx[rx, ry])
                        maxExitAfterIdx[rx, ry] = m;
                    rx += dV.x;
                    ry += dV.y;
                }
            }

            for (int k = 0; k < placed.Count; k++)
            {
                List<Vector2Int> sPath = placed[k];
                if (sPath == null || sPath.Count < 2 || sPath.Count >= maxSnakeLen)
                    continue;

                Vector2Int sDir = sPath[0] - sPath[1];
                Vector2Int tail = sPath[sPath.Count - 1];
                for (int d = 0; d < 4; d++)
                {
                    int nx = tail.x + ox[d], ny = tail.y + oy[d];
                    if (nx < 0 || nx >= cols || ny < 0 || ny >= rows || !IsMaskCellActive(shapeMask, nx, ny) || occupied[nx, ny])
                        continue;
                    if (maxExitAfterIdx[nx, ny] >= k)
                        continue;
                    if (IsCellOnRayInBounds(sPath[0].x, sPath[0].y, sDir.x, sDir.y, cols, rows, nx, ny))
                        continue;

                    sPath.Add(new Vector2Int(nx, ny));
                    occupied[nx, ny] = true;
                    break;
                }
            }
        }
    }

    void AnalyzeMazeDifficultyAndChain(
        List<List<Vector2Int>> paths,
        int cols,
        int rows,
        out int initialFreeCount,
        out int waveCount,
        out int longRangeBlockers,
        out int totalOccupiedCells)
    {
        initialFreeCount = 0;
        waveCount = 0;
        longRangeBlockers = 0;
        totalOccupiedCells = 0;
        if (paths == null || paths.Count == 0 || cols <= 0 || rows <= 0)
            return;

        bool[,] occupied = new bool[cols, rows];
        foreach (List<Vector2Int> path in paths)
        {
            foreach (Vector2Int cell in path)
            {
                occupied[cell.x, cell.y] = true;
                totalOccupiedCells++;
            }
        }

        foreach (List<Vector2Int> path in paths)
        {
            Vector2Int head = path[0];
            Vector2Int dir = head - path[1];
            int step = 1, x = head.x + dir.x, y = head.y + dir.y;
            while (x >= 0 && x < cols && y >= 0 && y < rows)
            {
                if (occupied[x, y])
                {
                    if (step >= 6 && step <= 14) longRangeBlockers++;
                    break;
                }
                x += dir.x;
                y += dir.y;
                step++;
            }
        }

        List<int> remaining = new List<int>(paths.Count);
        for (int i = 0; i < paths.Count; i++)
            remaining.Add(i);

        List<int> freedNow = new List<int>();
        while (remaining.Count > 0)
        {
            freedNow.Clear();
            for (int r = 0; r < remaining.Count; r++)
            {
                int idx = remaining[r];
                List<Vector2Int> path = paths[idx];
                Vector2Int head = path[0];
                Vector2Int dir = head - path[1];
                int x = head.x + dir.x, y = head.y + dir.y;
                bool blocked = false;
                while (x >= 0 && x < cols && y >= 0 && y < rows)
                {
                    if (occupied[x, y])
                    {
                        blocked = true;
                        break;
                    }
                    x += dir.x;
                    y += dir.y;
                }
                if (!blocked)
                    freedNow.Add(r);
            }

            if (freedNow.Count == 0)
                break;

            if (waveCount == 0)
                initialFreeCount = freedNow.Count;
            waveCount++;

            for (int i = freedNow.Count - 1; i >= 0; i--)
            {
                int remPos = freedNow[i];
                List<Vector2Int> clearedPath = paths[remaining[remPos]];
                for (int c = 0; c < clearedPath.Count; c++)
                    occupied[clearedPath[c].x, clearedPath[c].y] = false;
                remaining.RemoveAt(remPos);
            }
        }
    }

    bool IsCarvedSnakeOrderSolvable(List<List<Vector2Int>> paths, int cols, int rows)
    {
        if (paths == null || cols <= 0 || rows <= 0)
            return false;

        bool[,] occupied = new bool[cols, rows];
        foreach (List<Vector2Int> path in paths)
        {
            if (path == null || path.Count < 2)
                return false;

            HashSet<Vector2Int> pathCells = new HashSet<Vector2Int>();
            for (int i = 0; i < path.Count; i++)
            {
                Vector2Int cell = path[i];
                if (cell.x < 0 || cell.x >= cols || cell.y < 0 || cell.y >= rows ||
                    occupied[cell.x, cell.y] || !pathCells.Add(cell))
                    return false;
                if (i > 0 && Mathf.Abs(path[i - 1].x - cell.x) + Mathf.Abs(path[i - 1].y - cell.y) != 1)
                    return false;
            }

            foreach (Vector2Int cell in path)
                occupied[cell.x, cell.y] = true;
        }

        foreach (List<Vector2Int> path in paths)
            if (!IsOrderValidCellCheck(path, occupied))
                return false;

        foreach (List<Vector2Int> path in paths)
        {
            Vector2Int head = path[0];
            Vector2Int direction = head - path[1];
            if (Mathf.Abs(direction.x) + Mathf.Abs(direction.y) != 1)
                return false;
            int x = head.x + direction.x;
            int y = head.y + direction.y;
            while (x >= 0 && x < cols && y >= 0 && y < rows)
            {
                if (occupied[x, y])
                    return false;
                x += direction.x;
                y += direction.y;
            }

            foreach (Vector2Int cell in path)
                occupied[cell.x, cell.y] = false;
        }

        return SimulateFullPeel(paths, cols, rows, out _, out _, out _, out _);
    }

    static bool IsOrderValidCellCheck(List<Vector2Int> path, bool[,] occupied)
    {
        return path != null && path.Count >= 2 && occupied != null;
    }

    List<List<Vector2Int>> GenerateSnakePaths(
        int level,
        int seed,
        bool isDailyChallenge150Plus,
        int currentChallengeRunCount,
        out int cols,
        out int rows)
    {
        if (isDailyChallenge150Plus)
        {
            var dailySpec = TightMazeInterlockGenerator.GetDailyChallengeSpec(
                currentChallengeRunCount, out bool[,] dailyMask, out int dailyActive);
            cols = dailySpec.cols;
            rows = dailySpec.rows;
            return TightMazeInterlockGenerator.GenerateChallengeBoard(
                dailySpec, dailyMask, dailyActive, seed, 4, out _);
        }

        if (level >= 6)
        {
            return TightMazeInterlockGenerator.GenerateCampaignBoard(
                level, seed, out cols, out rows, out _);
        }

        int minSnakes = 32;
        int idealSnakes = 42;
        int maxSnakes = 52;
        int minFreeKeys = 1;
        int maxFreeKeys = 2;
        int shapeType = 0;

        if (level <= 5)
        {
            cols = Mathf.Clamp(4 + level, 5, 8);
            rows = Mathf.Clamp(4 + level, 5, 8);
            int[] idealTargets = { 3, 5, 8, 11, 18 };
            idealSnakes = idealTargets[Mathf.Clamp(level - 1, 0, 4)];
            minSnakes = Mathf.Max(3, idealSnakes - 1);
            maxSnakes = idealSnakes + 1;
            shapeType = 0;
        }
        else if (level <= 10)
        {
            NormalBandLevelJson nb = GetNormalBandConfig(level);
            if (nb != null)
            {
                cols = nb.cols;
                rows = nb.rows;
                minSnakes = nb.minSnakes;
                idealSnakes = nb.idealSnakes;
                maxSnakes = nb.maxSnakes;
                maxFreeKeys = Mathf.Clamp(nb.maxInitialFree, 1, 2);
                shapeType = nb.shapeType;
            }
            else
            {
                cols = 10 + ((level - 6) / 2);
                rows = 10 + ((level - 5) / 2);
                idealSnakes = 18 + (level - 6) * 2;
                minSnakes = idealSnakes - 2;
                maxSnakes = Mathf.Min(30, idealSnakes + 2);
                shapeType = GetCampaignShapeType(level);
            }
        }
        else
        {
            // Level 11+: 5-Level Flow -> Hard -> Boss Spike Wave Pacing
            int cycleIdx = (level - 11) / 5;
            SawtoothSlotJson slot = GetSawtoothSlotConfig(level);
            int[] fallbackBase = { 32, 36, 42, 40, 68 };
            int[] fallbackStep = { 3, 4, 4, 3, 8 };
            int[] fallbackCap = { 52, 56, 60, 58, 112 };
            int[] fallbackCols = { 12, 13, 14, 14, 16 };
            int[] fallbackRows = { 13, 14, 15, 15, 18 };
            int sIdx = (level - 1) % 5;

            int baseSnakes = slot != null ? slot.baseSnakes : fallbackBase[sIdx];
            int stepSnakes = slot != null ? slot.snakesPerCycle : fallbackStep[sIdx];
            int capSnakes = slot != null ? slot.maxSnakesCap : fallbackCap[sIdx];
            int baseC = slot != null ? slot.baseCols : fallbackCols[sIdx];
            int baseR = slot != null ? slot.baseRows : fallbackRows[sIdx];

            idealSnakes = Mathf.Min(capSnakes, baseSnakes + cycleIdx * stepSnakes);
            minSnakes = Mathf.Max(26, idealSnakes - 4);
            maxSnakes = Mathf.Min(116, idealSnakes + 5);
            maxFreeKeys = slot != null ? Mathf.Clamp(slot.maxInitialFree, 1, 3) : (sIdx == 4 ? 1 : (sIdx == 2 ? 2 : 3));
            minFreeKeys = (sIdx == 0 || sIdx == 1 || sIdx == 3) && maxFreeKeys >= 3 ? 2 : 1;

            if (sIdx == 4)
            {
                cols = Mathf.Clamp(baseC + cycleIdx / 2, 16, 18);
                rows = Mathf.Clamp(baseR + (cycleIdx * 2) / 3, 18, 22);
            }
            else
            {
                cols = Mathf.Clamp(baseC + cycleIdx / 2, 12, 16);
                rows = Mathf.Clamp(baseR + cycleIdx / 2, 13, 16);
            }

            shapeType = GetCampaignShapeType(level);
        }

        bool[,] mask = new bool[cols, rows];
        for (int x = 0; x < cols; x++)
            for (int y = 0; y < rows; y++)
                mask[x, y] = IsCellInsideShape(x, y, cols, rows, shapeType, seed);

        return CarveFastDeepInterlockedBoard(
            mask, cols, rows,
            minSnakes, idealSnakes, maxSnakes,
            minFreeKeys, maxFreeKeys,
            level * 2, level >= 11 && ((level - 1) % 5 == 2 || (level % 5 == 0)),
            level >= 3, level <= 5 ? 10 : 18,
            out _, out _);
    }

    int GetCampaignShapeType(int level)
    {
        if (level <= 5)
            return 0;

        if (level <= 10)
        {
            NormalBandLevelJson nb = GetNormalBandConfig(level);
            if (nb != null)
                return nb.shapeType;
            return level == 8 ? 1 : (level == 10 ? 2 : 0);
        }

        int sIdx = (level - 1) % 5;
        int cycleIdx = (level - 11) / 5;
        if (sIdx == 4) // Boss Spike X5: iconic crisp silhouettes alternating with full boards
        {
            int[] bossShapes = { 1, 2, 3, 4, 0 };
            return bossShapes[cycleIdx % bossShapes.Length];
        }
        if (sIdx == 2) // Hard X3: alternating SolidRect, Diamond, Shield
        {
            int[] hardShapes = { 0, 2, 0, 4 };
            return hardShapes[cycleIdx % hardShapes.Length];
        }
        // Flow X1, X2, X4: predominantly crisp Full Rectangles with occasional Heart/Diamond
        return (sIdx == 1 && (cycleIdx % 2) == 1) ? 1 : 0;
    }

    int CountActiveShapeCells(int level, int seed, int cols, int rows)
    {
        int shapeType = GetCampaignShapeType(level);

        int count = 0;
        for (int x = 0; x < cols; x++)
            for (int y = 0; y < rows; y++)
                if (IsCellInsideShape(x, y, cols, rows, shapeType, seed))
                    count++;
        return count;
    }

    int CountTwoByTwoUnassignedPockets(bool[,] unassigned, int cols, int rows)
    {
        int pockets = 0;
        for (int x = 0; x < cols - 1; x++)
        {
            for (int y = 0; y < rows - 1; y++)
            {
                if (unassigned[x, y] && unassigned[x + 1, y] && unassigned[x, y + 1] && unassigned[x + 1, y + 1])
                    pockets++;
            }
        }
        return pockets;
    }

    void ComputePocketIdsAndSizes(
        bool[,] unassigned,
        int cols,
        int rows,
        out int[,] pocketId,
        out List<int> pocketSizes)
    {
        pocketId = new int[cols, rows];
        pocketSizes = new List<int> { 0 };
        int[] ox = { 1, -1, 0, 0 };
        int[] oy = { 0, 0, 1, -1 };
        Queue<Vector2Int> bfs = new Queue<Vector2Int>();

        for (int x = 0; x < cols; x++)
        {
            for (int y = 0; y < rows; y++)
            {
                if (!unassigned[x, y] || pocketId[x, y] != 0) continue;

                int id = pocketSizes.Count;
                int size = 0;
                pocketId[x, y] = id;
                bfs.Enqueue(new Vector2Int(x, y));

                while (bfs.Count > 0)
                {
                    Vector2Int cur = bfs.Dequeue();
                    size++;
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = cur.x + ox[d], ny = cur.y + oy[d];
                        if (nx < 0 || nx >= cols || ny < 0 || ny >= rows) continue;
                        if (!unassigned[nx, ny] || pocketId[nx, ny] != 0) continue;
                        pocketId[nx, ny] = id;
                        bfs.Enqueue(new Vector2Int(nx, ny));
                    }
                }
                pocketSizes.Add(size);
            }
        }
    }

    bool IsCellPartOfTwoByTwoPocket(bool[,] unassigned, int cols, int rows, int x, int y)
    {
        for (int ox = -1; ox <= 0; ox++)
        {
            for (int oy = -1; oy <= 0; oy++)
            {
                int sx = x + ox, sy = y + oy;
                if (sx < 0 || sy < 0 || sx + 1 >= cols || sy + 1 >= rows) continue;
                if (unassigned[sx, sy] && unassigned[sx + 1, sy] && unassigned[sx, sy + 1] && unassigned[sx + 1, sy + 1])
                    return true;
            }
        }
        return false;
    }

    void FillRemainingGapsInterlocked(
        List<List<Vector2Int>> carvedSnakes,
        bool[,] unassigned,
        HashSet<Vector2Int> allVacated,
        int cols,
        int rows,
        int minLen,
        int maxLen,
        bool prioritizeLargePockets,
        int hardCapSnakes,
        bool preferLockedHeads = false)
    {
        if (carvedSnakes == null) return;
        int[] dx = { 0, 1, 0, -1 };
        int[] dy = { 1, 0, -1, 0 };
        int maxIterations = (cols * rows) / 2 + 24;

        for (int iter = 0; iter < maxIterations && carvedSnakes.Count < hardCapSnakes; iter++)
        {
            ComputePocketIdsAndSizes(unassigned, cols, rows, out int[,] pocketId, out List<int> pocketSizes);

            List<Vector3Int> heads = new List<Vector3Int>();
            for (int x = 0; x < cols; x++)
            {
                for (int y = 0; y < rows; y++)
                {
                    if (!unassigned[x, y]) continue;
                    int pSize = pocketSizes[pocketId[x, y]];
                    if (pSize < minLen) continue;

                    for (int d = 0; d < 4; d++)
                    {
                        int nx = x - dx[d], ny = y - dy[d];
                        if (nx < 0 || nx >= cols || ny < 0 || ny >= rows || !unassigned[nx, ny]) continue;
                        if (IsRayClearOfUnassigned(unassigned, cols, rows, x, y, dx[d], dy[d]))
                            heads.Add(new Vector3Int(x, y, d));
                    }
                }
            }

            if (heads.Count == 0)
                break;

            heads.Sort((a, b) =>
            {
                int pA = pocketSizes[pocketId[a.x, a.y]];
                int pB = pocketSizes[pocketId[b.x, b.y]];
                int scA = -pA * 32;
                int scB = -pB * 32;

                if (prioritizeLargePockets)
                {
                    if (IsCellPartOfTwoByTwoPocket(unassigned, cols, rows, a.x, a.y)) scA -= 600;
                    if (IsCellPartOfTwoByTwoPocket(unassigned, cols, rows, b.x, b.y)) scB -= 600;
                }

                bool lockA = DoesRayCrossAnyCell(a.x, a.y, dx[a.z], dy[a.z], cols, rows, allVacated);
                bool lockB = DoesRayCrossAnyCell(b.x, b.y, dx[b.z], dy[b.z], cols, rows, allVacated);
                if (preferLockedHeads && allVacated.Count > 0)
                {
                    scA += lockA ? -1600 : 3500;
                    scB += lockB ? -1600 : 3500;
                }
                else
                {
                    if (lockA) scA -= 180;
                    if (lockB) scB -= 180;
                }

                scA += CountWallNeighbors(a.x, a.y, cols, rows, allVacated) * -14;
                scB += CountWallNeighbors(b.x, b.y, cols, rows, allVacated) * -14;
                return scA.CompareTo(scB);
            });

            List<Vector2Int> bestCandidate = null;
            int bestScore = int.MaxValue;
            int evalCap = prioritizeLargePockets ? Mathf.Min(heads.Count, 140) : heads.Count;

            for (int i = 0; i < evalCap; i++)
            {
                Vector3Int h = heads[i];
                int hx = h.x, hy = h.y, dir = h.z;
                int pSize = pocketSizes[pocketId[hx, hy]];
                int targetMax = Mathf.Clamp(pSize, minLen, maxLen);

                for (int variant = 0; variant < 4; variant++)
                {
                    List<Vector2Int> path = GrowPocketCandidatePath(
                        unassigned, allVacated, cols, rows, dx, dy, hx, hy, dir, minLen, targetMax, variant);
                    if (path == null || path.Count < minLen) continue;

                    int orphans = CountDegreeZeroOrphansCreated(unassigned, cols, rows, path);
                    int wallsTouched = 0;
                    for (int c = 0; c < path.Count; c++)
                        wallsTouched += CountWallNeighbors(path[c].x, path[c].y, cols, rows, allVacated);

                    int candScore = orphans * 1000 - path.Count * 85 - wallsTouched * 14;
                    if (path.Count == pSize) candScore -= 280;

                    if (candScore < bestScore)
                    {
                        bestScore = candScore;
                        bestCandidate = path;
                    }

                    if (orphans == 0 && (path.Count == pSize || path.Count >= targetMax))
                        break;
                }

                if (bestCandidate != null && bestScore <= -650)
                    break;
            }

            if (bestCandidate == null)
                break;

            carvedSnakes.Add(bestCandidate);
            for (int i = 0; i < bestCandidate.Count; i++)
            {
                Vector2Int c = bestCandidate[i];
                unassigned[c.x, c.y] = false;
                allVacated.Add(c);
            }
        }
    }

    void FillTwoCellMicroGapsExhaustive(
        List<List<Vector2Int>> carvedSnakes,
        bool[,] unassigned,
        HashSet<Vector2Int> allVacated,
        int cols,
        int rows,
        int hardCapSnakes,
        bool preferLockedHeads = false)
    {
        if (carvedSnakes == null) return;
        int[] dx = { 0, 1, 0, -1 };
        int[] dy = { 1, 0, -1, 0 };
        int maxIterations = (cols * rows) / 2 + 24;

        for (int iter = 0; iter < maxIterations && carvedSnakes.Count < hardCapSnakes; iter++)
        {
            List<Vector2Int> bestPair = null;
            int bestScore = int.MaxValue;

            for (int x = 0; x < cols; x++)
            {
                for (int y = 0; y < rows; y++)
                {
                    if (!unassigned[x, y]) continue;
                    bool inTwoByTwo = IsCellPartOfTwoByTwoPocket(unassigned, cols, rows, x, y);

                    for (int d = 0; d < 4; d++)
                    {
                        int nx = x - dx[d], ny = y - dy[d];
                        if (nx < 0 || nx >= cols || ny < 0 || ny >= rows || !unassigned[nx, ny])
                            continue;
                        if (!IsRayClearOfUnassigned(unassigned, cols, rows, x, y, dx[d], dy[d]))
                            continue;

                        List<Vector2Int> pair = new List<Vector2Int>
                        {
                            new Vector2Int(x, y),
                            new Vector2Int(nx, ny)
                        };
                        int orphans = CountDegreeZeroOrphansCreated(unassigned, cols, rows, pair);
                        int walls = CountWallNeighbors(x, y, cols, rows, allVacated)
                            + CountWallNeighbors(nx, ny, cols, rows, allVacated);
                        bool hasLock = DoesRayCrossAnyCell(x, y, dx[d], dy[d], cols, rows, allVacated);
                        int lockScore = (preferLockedHeads && allVacated.Count > 0)
                            ? (hasLock ? -1400 : 3500)
                            : (hasLock ? -140 : 0);
                        int score = orphans * 1000
                            + lockScore
                            - walls * 16
                            - (inTwoByTwo ? 300 : 0);

                        if (score < bestScore)
                        {
                            bestScore = score;
                            bestPair = pair;
                        }
                    }
                }
            }

            if (bestPair == null)
                break;

            carvedSnakes.Add(bestPair);
            for (int i = 0; i < bestPair.Count; i++)
            {
                Vector2Int cell = bestPair[i];
                unassigned[cell.x, cell.y] = false;
                allVacated.Add(cell);
            }
        }
    }

    int CountWallNeighbors(int x, int y, int cols, int rows, HashSet<Vector2Int> allVacated)
    {
        int walls = 0;
        int[] ox = { 1, -1, 0, 0 };
        int[] oy = { 0, 0, 1, -1 };
        for (int i = 0; i < 4; i++)
        {
            int nx = x + ox[i], ny = y + oy[i];
            if (nx < 0 || nx >= cols || ny < 0 || ny >= rows || allVacated.Contains(new Vector2Int(nx, ny)))
                walls++;
        }
        return walls;
    }

    int CountDegreeZeroOrphansCreated(bool[,] unassigned, int cols, int rows, List<Vector2Int> path)
    {
        int[] ox = { 1, -1, 0, 0 };
        int[] oy = { 0, 0, 1, -1 };
        HashSet<Vector2Int> pathSet = new HashSet<Vector2Int>(path);
        HashSet<Vector2Int> checkedAdj = new HashSet<Vector2Int>();
        int orphans = 0;

        for (int i = 0; i < path.Count; i++)
        {
            Vector2Int p = path[i];
            for (int d = 0; d < 4; d++)
            {
                int qx = p.x + ox[d], qy = p.y + oy[d];
                if (qx < 0 || qx >= cols || qy < 0 || qy >= rows) continue;
                Vector2Int q = new Vector2Int(qx, qy);
                if (!unassigned[qx, qy] || pathSet.Contains(q) || !checkedAdj.Add(q)) continue;

                int nbFree = 0;
                for (int k = 0; k < 4; k++)
                {
                    int rx = qx + ox[k], ry = qy + oy[k];
                    if (rx < 0 || rx >= cols || ry < 0 || ry >= rows) continue;
                    Vector2Int r = new Vector2Int(rx, ry);
                    if (unassigned[rx, ry] && !pathSet.Contains(r))
                        nbFree++;
                }
                if (nbFree == 0)
                    orphans++;
            }
        }
        return orphans;
    }

    List<Vector2Int> GrowPocketCandidatePath(
        bool[,] unassigned,
        HashSet<Vector2Int> allVacated,
        int cols,
        int rows,
        int[] dx,
        int[] dy,
        int hx,
        int hy,
        int dir,
        int minLen,
        int targetLen,
        int variant)
    {
        int nx = hx - dx[dir], ny = hy - dy[dir];
        if (nx < 0 || nx >= cols || ny < 0 || ny >= rows || !unassigned[nx, ny])
            return null;

        List<Vector2Int> cells = new List<Vector2Int> { new Vector2Int(hx, hy), new Vector2Int(nx, ny) };
        int cx = nx, cy = ny, lastDir = dir;

        for (int step = 2; step < targetLen; step++)
        {
            List<int> dirs = new List<int> { 0, 1, 2, 3 };
            int turnOrder = (variant % 2 == 1) ? 1 : -1;
            dirs.Sort((dA, dB) =>
            {
                int scA = ScorePocketGrowthStep(
                    cx - dx[dA], cy - dy[dA], dA, lastDir, step, turnOrder,
                    hx, hy, dx[dir], dy[dir], cols, rows, unassigned, allVacated, cells, variant >= 2);
                int scB = ScorePocketGrowthStep(
                    cx - dx[dB], cy - dy[dB], dB, lastDir, step, turnOrder,
                    hx, hy, dx[dir], dy[dir], cols, rows, unassigned, allVacated, cells, variant >= 2);
                if (scA == scB)
                    return ((dA + variant) % 4).CompareTo((dB + variant) % 4);
                return scA.CompareTo(scB);
            });

            bool added = false;
            for (int k = 0; k < dirs.Count; k++)
            {
                int nextD = dirs[k];
                int bx = cx - dx[nextD], by = cy - dy[nextD];
                if (bx < 0 || bx >= cols || by < 0 || by >= rows) continue;
                Vector2Int cand = new Vector2Int(bx, by);
                if (!unassigned[bx, by] || cells.Contains(cand)) continue;
                if (IsCellOnRayInBounds(hx, hy, dx[dir], dy[dir], cols, rows, bx, by)) continue;

                cells.Add(cand);
                cx = bx;
                cy = by;
                lastDir = nextD;
                added = true;
                break;
            }
            if (!added) break;
        }

        return cells.Count >= minLen ? cells : null;
    }

    int ScorePocketGrowthStep(
        int bx,
        int by,
        int nextD,
        int lastDir,
        int step,
        int turnOrder,
        int hx,
        int hy,
        int rdx,
        int rdy,
        int cols,
        int rows,
        bool[,] unassigned,
        HashSet<Vector2Int> allVacated,
        List<Vector2Int> cells,
        bool preferStraightRun = false)
    {
        if (bx < 0 || bx >= cols || by < 0 || by >= rows || !unassigned[bx, by])
            return 100000;
        Vector2Int cand = new Vector2Int(bx, by);
        if (cells.Contains(cand) || IsCellOnRayInBounds(hx, hy, rdx, rdy, cols, rows, bx, by))
            return 100000;

        int sc = -CountWallNeighbors(bx, by, cols, rows, allVacated) * 20;

        int[] ox = { 1, -1, 0, 0 };
        int[] oy = { 0, 0, 1, -1 };
        int ownDeg = 0;
        for (int i = 0; i < 4; i++)
        {
            int qx = bx + ox[i], qy = by + oy[i];
            if (qx < 0 || qx >= cols || qy < 0 || qy >= rows) continue;
            if (!unassigned[qx, qy] || cells.Contains(new Vector2Int(qx, qy))) continue;
            ownDeg++;

            int nbFree = 0;
            for (int j = 0; j < 4; j++)
            {
                int rx = qx + ox[j], ry = qy + oy[j];
                if (rx < 0 || rx >= cols || ry < 0 || ry >= rows) continue;
                if (rx == bx && ry == by) continue;
                if (unassigned[rx, ry] && !cells.Contains(new Vector2Int(rx, ry))) nbFree++;
            }
            if (nbFree == 0) sc += 480;
            else if (nbFree == 1) sc += 18;
        }
        if (ownDeg <= 1) sc -= 36;

        // Encourage L-turns and U-hooks (or straight bridges on variants >= 2) inside open pockets
        bool isTurn = nextD != lastDir;
        if (preferStraightRun && step <= 3 && !isTurn)
            sc -= 24;
        else if (!preferStraightRun && step <= 4 && isTurn)
            sc -= 26;
        if ((lastDir + turnOrder + 4) % 4 == nextD)
            sc -= 10;

        return sc;
    }

    List<Vector2Int> CarveNextInterlockingSnake(bool[,] unassigned, HashSet<Vector2Int> allVacated, HashSet<Vector2Int> lastVacated, int cols, int rows, int[] dx, int[] dy, int minLen, int maxLen, bool strictLock, bool preferLongCorridors)
    {
        return CarveNextInterlockingSnake(unassigned, allVacated, lastVacated, CreateInitializedWaveGrid(cols, rows), cols, rows, dx, dy, minLen, maxLen, strictLock, preferLongCorridors, false);
    }

    List<Vector2Int> CarveNextInterlockingSnake(
        bool[,] unassigned,
        HashSet<Vector2Int> allVacated,
        HashSet<Vector2Int> lastVacated,
        int[,] waveGrid,
        int cols,
        int rows,
        int[] dx,
        int[] dy,
        int minLen,
        int maxLen,
        bool strictLock,
        bool preferLongCorridors,
        bool deceptiveLongRange)
    {
        List<Vector3Int> validHeads = new List<Vector3Int>();

        for (int x = 0; x < cols; x++)
        {
            for (int y = 0; y < rows; y++)
            {
                if (!unassigned[x, y]) continue;
                for (int d = 0; d < 4; d++)
                {
                    int nx = x - dx[d], ny = y - dy[d];
                    if (nx < 0 || nx >= cols || ny < 0 || ny >= rows || !unassigned[nx, ny]) continue;
                    if (IsRayClearOfUnassigned(unassigned, cols, rows, x, y, dx[d], dy[d]))
                    {
                        if (strictLock && !DoesRayCrossAnyCell(x, y, dx[d], dy[d], cols, rows, allVacated))
                            continue;
                        validHeads.Add(new Vector3Int(x, y, d));
                    }
                }
            }
        }

        if (validHeads.Count == 0) return null;

        for (int i = 0; i < validHeads.Count; i++)
        {
            int sw = Random.Range(i, validHeads.Count);
            Vector3Int tmp = validHeads[i]; validHeads[i] = validHeads[sw]; validHeads[sw] = tmp;
        }

        validHeads.Sort((a, b) =>
        {
            int scoreA = ScoreInterlockHead(a.x, a.y, dx[a.z], dy[a.z], cols, rows, allVacated, lastVacated, waveGrid, deceptiveLongRange);
            int scoreB = ScoreInterlockHead(b.x, b.y, dx[b.z], dy[b.z], cols, rows, allVacated, lastVacated, waveGrid, deceptiveLongRange);
            return scoreA.CompareTo(scoreB);
        });

        int maxTry = Mathf.Min(validHeads.Count, 80);
        for (int i = 0; i < maxTry; i++)
        {
            Vector3Int h = validHeads[i];
            int hx = h.x, hy = h.y, dir = h.z;
            int nx = hx - dx[dir], ny = hy - dy[dir];

            List<Vector2Int> cells = new List<Vector2Int> { new Vector2Int(hx, hy), new Vector2Int(nx, ny) };
            int targetLen = Random.Range(minLen, maxLen + 1);
            int cx = nx, cy = ny, lastDir = dir, straightRun = 1;
            int desiredRunBeforeTurn = preferLongCorridors ? Random.Range(3, 6) : Random.Range(1, 3);

            for (int step = 2; step < targetLen; step++)
            {
                List<int> dirs = new List<int> { 0, 1, 2, 3 };
                for (int k = 0; k < 4; k++)
                {
                    int sw = Random.Range(k, 4);
                    int t = dirs[k]; dirs[k] = dirs[sw]; dirs[sw] = t;
                }

                dirs.Sort((dA, dB) =>
                {
                    Vector2Int pA = new Vector2Int(cx - dx[dA], cy - dy[dA]);
                    Vector2Int pB = new Vector2Int(cx - dx[dB], cy - dy[dB]);
                    int scA = -CountExposedSides(pA.x, pA.y, cols, rows, unassigned, cells) * 2;
                    int scB = -CountExposedSides(pB.x, pB.y, cols, rows, unassigned, cells) * 2;

                    if (straightRun < desiredRunBeforeTurn)
                    {
                        if (dA == lastDir) scA -= 5;
                        if (dB == lastDir) scB -= 5;
                    }
                    else
                    {
                        if (dA != lastDir) scA -= 6;
                        if (dB != lastDir) scB -= 6;
                    }
                    return scA.CompareTo(scB);
                });

                bool added = false;
                foreach (int nextD in dirs)
                {
                    int bx = cx - dx[nextD], by = cy - dy[nextD];
                    if (bx < 0 || bx >= cols || by < 0 || by >= rows) continue;
                    if (!unassigned[bx, by] || cells.Contains(new Vector2Int(bx, by))) continue;
                    if (IsCellOnRay(hx, hy, dx[dir], dy[dir], bx, by)) continue;

                    cells.Add(new Vector2Int(bx, by));
                    cx = bx; cy = by;
                    if (nextD == lastDir)
                    {
                        straightRun++;
                    }
                    else
                    {
                        straightRun = 1;
                        desiredRunBeforeTurn = preferLongCorridors ? Random.Range(2, 5) : Random.Range(1, 3);
                    }
                    lastDir = nextD;
                    added = true;
                    break;
                }
                if (!added) break;
            }

            if (cells.Count >= minLen) return cells;
        }
        return null;
    }

    bool DoesRayCrossAnyCell(int hx, int hy, int rdx, int rdy, int cols, int rows, HashSet<Vector2Int> targetCells)
    {
        int x = hx + rdx, y = hy + rdy;
        while (x >= 0 && x < cols && y >= 0 && y < rows)
        {
            if (targetCells.Contains(new Vector2Int(x, y))) return true;
            x += rdx; y += rdy;
        }
        return false;
    }

    int ScoreInterlockHead(int hx, int hy, int rdx, int rdy, int cols, int rows, HashSet<Vector2Int> allVacated, HashSet<Vector2Int> lastVacated)
    {
        return ScoreInterlockHead(hx, hy, rdx, rdy, cols, rows, allVacated, lastVacated, CreateInitializedWaveGrid(cols, rows), false);
    }

    int ScoreInterlockHead(
        int hx,
        int hy,
        int rdx,
        int rdy,
        int cols,
        int rows,
        HashSet<Vector2Int> allVacated,
        HashSet<Vector2Int> lastVacated,
        int[,] waveGrid,
        bool deceptiveLongRange)
    {
        int score = 0, x = hx + rdx, y = hy + rdy, dist = 1, firstBlockerDist = -1, blockersCrossed = 0, maxHitWave = -1;
        bool hitsLast = false;
        while (x >= 0 && x < cols && y >= 0 && y < rows)
        {
            Vector2Int pt = new Vector2Int(x, y);
            if (allVacated.Contains(pt))
            {
                blockersCrossed++;
                if (firstBlockerDist < 0) firstBlockerDist = dist;
                int w = waveGrid[x, y];
                if (w > maxHitWave) maxHitWave = w;
            }
            if (lastVacated.Contains(pt)) hitsLast = true;
            x += rdx; y += rdy;
            dist++;
        }

        if (blockersCrossed == 0 && allVacated.Count > 0)
            score += 2000;
        else if (maxHitWave >= 0)
            score -= maxHitWave * 115;

        if (hitsLast) score -= 90;
        score -= blockersCrossed * 9;

        if (deceptiveLongRange)
        {
            if (firstBlockerDist >= 6 && firstBlockerDist <= 14) score -= 220;
            else if (firstBlockerDist >= 4 && firstBlockerDist < 6) score -= 75;
            else if (firstBlockerDist == 1) score += 50;

            bool nearEdge = hx <= 2 || hx >= cols - 3 || hy <= 2 || hy >= rows - 3;
            if (nearEdge)
            {
                float inwardDot = (cols * 0.5f - hx) * rdx + (rows * 0.5f - hy) * rdy;
                if (inwardDot > 0.5f && firstBlockerDist >= 5) score -= 140;
                else if (firstBlockerDist < 0) score += 140;
            }
        }
        return score;
    }

    int CountExposedSides(int x, int y, int cols, int rows, bool[,] unassigned, List<Vector2Int> currentPath)
    {
        if (x < 0 || x >= cols || y < 0 || y >= rows) return 0;
        int exposed = 0;
        int[] nx = { x + 1, x - 1, x, x };
        int[] ny = { y, y, y + 1, y - 1 };
        for (int i = 0; i < 4; i++)
        {
            if (nx[i] < 0 || nx[i] >= cols || ny[i] < 0 || ny[i] >= rows || !unassigned[nx[i], ny[i]] || currentPath.Contains(new Vector2Int(nx[i], ny[i])))
                exposed++;
        }
        return exposed;
    }

    bool IsRayClearOfUnassigned(bool[,] unassigned, int cols, int rows, int hx, int hy, int rdx, int rdy)
    {
        int x = hx + rdx, y = hy + rdy;
        while (x >= 0 && x < cols && y >= 0 && y < rows)
        {
            if (unassigned[x, y]) return false;
            x += rdx; y += rdy;
        }
        return true;
    }

    void SpawnAndRegisterSnake(List<Vector2Int> chosenSnake, bool[,] occupied, List<Vector2Int> allCells, float snakeWidth)
    {
        foreach (var c in chosenSnake)
        {
            occupied[c.x, c.y] = true;
            allCells.Add(c);
        }

        spawnWorldPtsBuffer.Clear();
        for (int i = 0; i < chosenSnake.Count; i++)
        {
            Vector2Int c = chosenSnake[i];
            spawnWorldPtsBuffer.Add(new Vector2(c.x * currentSpacing - currentOriginOffset.x, c.y * currentSpacing - currentOriginOffset.y));
        }

        GameObject sObj = new GameObject($"Snake_{activeSnakes.Count}");
        SnakeController sc = sObj.AddComponent<SnakeController>();
        sc.InitSnake(chosenSnake, spawnWorldPtsBuffer, snakeWidth);
        activeSnakes.Add(sc);
        levelSnakes.Add(sc);

        if (currentCols > 0 && currentRows > 0)
        {
            if (cellToSnakeGrid == null || cellToSnakeGrid.GetLength(0) != currentCols || cellToSnakeGrid.GetLength(1) != currentRows)
                cellToSnakeGrid = new SnakeController[currentCols, currentRows];

            for (int i = 0; i < chosenSnake.Count; i++)
            {
                Vector2Int cell = chosenSnake[i];
                if (cell.x >= 0 && cell.x < currentCols && cell.y >= 0 && cell.y < currentRows)
                    cellToSnakeGrid[cell.x, cell.y] = sc;
            }
        }
    }

    bool IsCellInsideShape(int x, int y, int cols, int rows, int shape, int seed)
    {
        float nx = ((x / (float)(cols - 1)) * 2f) - 1f;
        float ny = ((y / (float)(rows - 1)) * 2f) - 1f;

        if (shape == 1) // Crisp Heart
        {
            float hy = ny * 1.12f + 0.16f, hx = nx * 1.12f;
            float a = hx * hx + hy * hy - 1f;
            return (a * a * a - hx * hx * hy * hy * hy) <= 0.14f;
        }
        else if (shape == 2) // Crisp Diamond
        {
            return (Mathf.Abs(nx) + Mathf.Abs(ny)) <= 1.32f;
        }
        else if (shape == 3) // Crisp Crown
        {
            float ax = Mathf.Abs(nx);
            if (ny < -0.92f || ax > 0.94f) return false;
            if (ny <= -0.10f) return true;
            return ny <= (0.34f + 0.56f * Mathf.Abs(Mathf.Cos(nx * Mathf.PI * 1.15f)));
        }
        else if (shape == 4) // Crisp Shield
        {
            float ax = Mathf.Abs(nx);
            if (ny < -0.94f || ax > 0.92f) return false;
            if (ny >= 0.00f)
                return ny <= (0.86f + 0.10f * Mathf.Cos(nx * Mathf.PI));
            return ax <= 0.92f * Mathf.Sqrt(Mathf.Clamp01((ny + 0.94f) / 0.94f));
        }
        return true;
    }

    bool IsCellOnRay(int hx, int hy, int rdx, int rdy, int tx, int ty)
    {
        int x = hx + rdx, y = hy + rdy;
        while (x >= 0 && x < 45 && y >= 0 && y < 45)
        {
            if (x == tx && y == ty) return true;
            x += rdx; y += rdy;
        }
        return false;
    }

    void BuildDotsUnderSnakesOnly(List<Vector2Int> snakeCells, float spacing, Vector2 originOffset)
    {
        PurgeOrphanedBoardCircles();
        if (dotGridContainer != null) Destroy(dotGridContainer);
        dotGridContainer = new GameObject("DotMatrixGrid");
        gridDots.Clear();

        if (cachedSmoothDotSprite == null)
            cachedSmoothDotSprite = CreateSmoothCircleSprite(256, 200f);
        Sprite dotSp = cachedSmoothDotSprite;
        Color dotCol = new Color(0.796f, 0.835f, 0.882f, 0.55f); // #CBD5E1

        foreach (Vector2Int cell in snakeCells)
        {
            if (gridDots.ContainsKey(cell)) continue;
            GameObject dot = new GameObject($"Dot_{cell.x}_{cell.y}");
            dot.transform.SetParent(dotGridContainer.transform, false);
            dot.transform.position = new Vector3(cell.x * spacing - originOffset.x, cell.y * spacing - originOffset.y, 0f);

            SpriteRenderer sr = dot.AddComponent<SpriteRenderer>();
            sr.sprite = dotSp;
            sr.color = dotCol;
            sr.sortingOrder = 1;

            dot.transform.localScale = Vector3.zero;
            gridDots[cell] = dot.transform;
        }
    }

    // Point 6: Draws Fine Grid Guide Lines across the board (like Arrow Puzzle image (6).jpg!)
    public void UseGridGuide()
    {
        if (isPaused) return;
        if (isGridGuideActiveThisLevel)
        {
            isBoardGridVisible = !isBoardGridVisible;
            if (gridGuideLinesContainer != null)
                gridGuideLinesContainer.SetActive(isBoardGridVisible);
            PlayBoosterSound();
            return;
        }

        if (remainingGridGuides <= 0)
        {
            if (gridGuideAdModalObj != null)
            {
                if (gridGuideCoinButtonText != null)
                    gridGuideCoinButtonText.text = "Get Grid Guide (100 Coins)";
                isPaused = true;
                gridGuideAdModalObj.transform.SetAsLastSibling();
                gridGuideAdModalObj.SetActive(true);
            }
            return;
        }

        remainingGridGuides = Mathf.Max(0, remainingGridGuides - 1);
        isGridGuideActiveThisLevel = true;
        MarkCampaignMovePerformed();
        SaveProgress();
        UpdateCoinAndHintUI();
        RefreshBoosterBadges();
        RenderGridGuideLinesOnBoard();
        PlayBoosterSound();
        SaveUnfinishedActiveRunSnapshot();
    }

    void RenderGridGuideLinesOnBoard()
    {
        if (gridGuideLinesContainer != null) Destroy(gridGuideLinesContainer);
        gridGuideLinesContainer = new GameObject("GridGuideLinesContainer");
        isBoardGridVisible = true;

        Material lineMat = new Material(Shader.Find("Sprites/Default"));
        Color gridLineCol = new Color(0.82f, 0.86f, 0.93f, 0.65f);
        float lineThickness = currentSpacing * 0.045f;

        float minX = -currentOriginOffset.x - currentSpacing;
        float maxX = (currentCols - 1) * currentSpacing - currentOriginOffset.x + currentSpacing;
        float minY = -currentOriginOffset.y - currentSpacing;
        float maxY = (currentRows - 1) * currentSpacing - currentOriginOffset.y + currentSpacing;

        for (int x = 0; x < currentCols; x++)
        {
            float wx = x * currentSpacing - currentOriginOffset.x;
            CreateSingleGridLine(gridGuideLinesContainer.transform, new Vector3(wx, minY, 0f), new Vector3(wx, maxY, 0f), lineMat, gridLineCol, lineThickness);
        }

        for (int y = 0; y < currentRows; y++)
        {
            float wy = y * currentSpacing - currentOriginOffset.y;
            CreateSingleGridLine(gridGuideLinesContainer.transform, new Vector3(minX, wy, 0f), new Vector3(maxX, wy, 0f), lineMat, gridLineCol, lineThickness);
        }
    }

    void CreateSingleGridLine(Transform parent, Vector3 start, Vector3 end, Material mat, Color col, float width)
    {
        GameObject go = new GameObject("GridLine");
        go.transform.SetParent(parent, false);
        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.material = mat;
        lr.useWorldSpace = true;
        lr.sortingOrder = 0;
        lr.startWidth = width;
        lr.endWidth = width;
        lr.startColor = col;
        lr.endColor = col;
        lr.positionCount = 2;
        lr.SetPosition(0, start);
        lr.SetPosition(1, end);
    }

    public void RevealDotsAlongSnake(List<Vector2> snakeWorldPts)
    {
        StartCoroutine(PopDotsRoutine(snakeWorldPts));
    }

    IEnumerator PopDotsRoutine(List<Vector2> worldPts)
    {
        float targetScale = GetGameplayDotScale(currentSpacing);
        for (int i = worldPts.Count - 1; i >= 0; i--)
        {
            Vector2 wp = worldPts[i];
            int gx = Mathf.RoundToInt((wp.x + currentOriginOffset.x) / currentSpacing);
            int gy = Mathf.RoundToInt((wp.y + currentOriginOffset.y) / currentSpacing);
            Vector2Int key = new Vector2Int(gx, gy);

            if (gridDots.TryGetValue(key, out Transform dotTr) && dotTr != null)
                StartCoroutine(AnimateSingleDotPop(dotTr, targetScale));
            yield return WaitDotPopInterval;
        }
    }

    IEnumerator AnimateSingleDotPop(Transform dotTr, float targetScale)
    {
        float t = 0f;
        while (t < 0.15f)
        {
            if (dotTr == null) yield break;
            t += Time.deltaTime;
            float s = Mathf.Sin((t / 0.15f) * Mathf.PI * 0.75f) * (targetScale * 1.25f);
            dotTr.localScale = Vector3.one * s;
            yield return null;
        }
        if (dotTr != null) dotTr.localScale = Vector3.one * targetScale;
    }

    public void OnSnakeCleared(SnakeController s)
    {
        ReleaseSnakeFromOccupancyGrid(s);
        activeSnakes.Remove(s);
        if (s != null && s.isExiting && !exitingSnakes.Contains(s))
            exitingSnakes.Add(s);
        UpdateSnakeCounter();

        if (activeSnakes.Count > 0)
        {
            if (currentLevel == 2 && !isChallengeMode)
                HideLevel2TooltipImmediate();

            if (isChallengeMode)
            {
                SaveUnfinishedChallengeSnapshot();
            }
            else
            {
                MarkCampaignMovePerformed();
                SaveUnfinishedCampaignSnapshot();
            }
            return;
        }

        if (activeSnakes.Count == 0 && !pendingVictoryReady && !isWinCelebrationActive)
        {
            int maxHeartsAtWin = isChallengeMode
                ? (activeChallengeMode == ChallengeMode.ZeroHearts
                    ? 0
                    : (activeChallengeMode == ChallengeMode.OneHeartSurvival || activeChallengeMode == ChallengeMode.MoveMaster ? 1 : 3))
                : 3;
            int heartsLeftAtWin = Mathf.Clamp(lives, 0, maxHeartsAtWin);
            bool wasTimedAtWin = isTimerActiveForCurrentRun
                && !isTimerRemovedForCurrentRun
                && (!isChallengeMode || activeChallengeMode == ChallengeMode.OneMinuteRush);
            float recordedWinSeconds = wasTimedAtWin
                ? Mathf.Max(0f, timeRemaining)
                : Mathf.Max(0f, levelElapsedTime);

            isTimerActive = false;
            int heartCount = Mathf.Clamp(lives, 1, 3);
            int coinsEarned = isChallengeMode ? GetChallengeReward(activeChallengeMode) : (heartCount * 10);
            AddCoins(coinsEarned);

            if (isChallengeMode)
            {
                // Challenge finished! Next challenge will require unlock and rotate to a fresh pattern
                isChallengeRunTerminated = true;
                isCurrentChallengeUnlocked = false;
                activeChallengeInitialSnapshot = null;
                SaveProgress();
                if (activeChallengeMode == ChallengeMode.OneMinuteRush)
                {
                    PlayerPrefs.SetInt(PrefRushRunIndexKey, PlayerPrefs.GetInt(PrefRushRunIndexKey, 0) + 1);
                    PlayerPrefs.SetInt(PrefRushLastPatternKey, activeChallengePatternIndex);
                    PlayerPrefs.Save();
                }
                else if (activeChallengeMode == ChallengeMode.ZeroHearts)
                {
                    PlayerPrefs.SetInt(PrefZeroRunIndexKey, PlayerPrefs.GetInt(PrefZeroRunIndexKey, 0) + 1);
                    PlayerPrefs.SetInt(PrefZeroLastPatternKey, activeChallengePatternIndex);
                    PlayerPrefs.Save();
                }
                else if (activeChallengeMode == ChallengeMode.Daily)
                {
                    System.DateTime solveNow = System.DateTime.Now;
                    string dateKey = !string.IsNullOrEmpty(activeDailyChallengeDateKey)
                        ? activeDailyChallengeDateKey
                        : GetDateKey(solveNow);
                    string yyyymmdd = GetDailyYyyymmdd(solveNow);
                    string solveCountKey = "DailyChallenge_SolveCount_" + yyyymmdd;
                    int nextRunIndex = PlayerPrefs.GetInt(PrefDailyRunIndexPrefix + yyyymmdd, 0) + 1;
                    PlayerPrefs.SetInt(PrefDailyFreeClaimedPrefix + yyyymmdd, 1);
                    PlayerPrefs.SetInt(PrefDailyRunIndexPrefix + yyyymmdd, nextRunIndex);
                    PlayerPrefs.SetInt(solveCountKey, Mathf.Max(1, nextRunIndex));
                    PlayerPrefs.SetInt("DailyChallenge_LastPattern_" + yyyymmdd, activeChallengePatternIndex);
                    PlayerPrefs.SetInt(PrefDailyCompletedPrefix + yyyymmdd, 1);
                    PlayerPrefs.SetInt(PrefDailyCompletedPrefix + dateKey, 1);
                    PlayerPrefs.Save();
                }
                ClearSavedChallengeSnapshot(activeChallengeMode);
            }
            else
            {
                hasStartedCurrentCampaignSession = false;
                ClearUnfinishedCampaignSnapshot();
                SaveProgress(currentLevel + 1);
                RefreshFreeGiftPanel();
            }

            isWinCelebrationActive = true;
            pendingVictoryReady = true;
            pendingVictoryGeneration = levelGeneration;
            pendingWinHeartCount = heartCount;
            pendingWinCoinsEarned = coinsEarned;
            pendingWinHeartsLeft = heartsLeftAtWin;
            pendingWinMaxHearts = maxHeartsAtWin;
            pendingWinWasTimed = wasTimedAtWin;
            pendingWinRecordedSeconds = recordedWinSeconds;

            if (exitingSnakes.Count == 0)
            {
                pendingVictoryReady = false;
                TriggerVictoryHaptic();
                StartCoroutine(Celebrate3SecondsAndShowWinScreen(
                    pendingWinHeartCount, pendingWinCoinsEarned, levelGeneration,
                    pendingWinHeartsLeft, pendingWinMaxHearts, pendingWinWasTimed, pendingWinRecordedSeconds));
            }
        }
    }

    int GetChallengeReward(ChallengeMode mode)
    {
        switch (mode)
        {
            case ChallengeMode.OneMinuteRush: return 50;
            case ChallengeMode.ZeroHearts: return 75;
            case ChallengeMode.OneHeartSurvival: return 100;
            case ChallengeMode.MoveMaster: return 150;
            default: return 250;
        }
    }

    public void OnSnakeEscapeAnimationFinished(SnakeController snake)
    {
        if (snake != null)
        {
            exitingSnakes.Remove(snake);
            levelSnakes.Remove(snake);
        }
        else
        {
            exitingSnakes.RemoveAll(s => s == null || !s.isExiting);
        }

        if (pendingVictoryReady
            && pendingVictoryGeneration == levelGeneration
            && activeSnakes.Count == 0
            && exitingSnakes.Count == 0)
        {
            pendingVictoryReady = false;
            TriggerVictoryHaptic();
            StartCoroutine(Celebrate3SecondsAndShowWinScreen(
                pendingWinHeartCount, pendingWinCoinsEarned, levelGeneration,
                pendingWinHeartsLeft, pendingWinMaxHearts, pendingWinWasTimed, pendingWinRecordedSeconds));
        }
    }

    static readonly string[] CelebrationPraisePhrases =
    {
        "Awesome!",
        "Way to Go!",
        "Nicely Solved!",
        "Impressive!"
    };

    IEnumerator Celebrate3SecondsAndShowWinScreen(
        int heartCount,
        int coinsEarned,
        int generation,
        int heartsLeftAtWin,
        int maxHeartsAtWin,
        bool wasTimedAtWin,
        float recordedWinSeconds)
    {
        isPaused = true;
        HideLevel2TooltipImmediate();
        PurgeOrphanedBoardCircles();
        lastWinBaseCoinsEarned = coinsEarned;
        winBaseCoinsGranted = true;
        winDoubleCoinsClaimed = false;

        if (praiseFloatingObj != null)
        {
            if (praiseFloatingText != null)
            {
                praiseFloatingText.text = CelebrationPraisePhrases[praiseMessageIndex % CelebrationPraisePhrases.Length];
                praiseMessageIndex++;
            }
            if (praiseFloatingCanvasGroup != null)
                praiseFloatingCanvasGroup.alpha = 0f;
            praiseFloatingObj.transform.SetAsLastSibling();
            praiseFloatingObj.transform.localScale = Vector3.one * 0.68f;
            praiseFloatingObj.SetActive(true);
        }

        // Gather cleared grid dots sorted by radial distance from board center
        List<Transform> dotTransforms = new List<Transform>(gridDots.Count);
        List<SpriteRenderer> dotRenderers = new List<SpriteRenderer>(gridDots.Count);
        List<float> dotDistNorms = new List<float>(gridDots.Count);
        Vector2 boardCenter = Vector2.zero;
        if (gridDots.Count > 0)
        {
            foreach (Transform t in gridDots.Values)
            {
                if (t == null) continue;
                boardCenter += new Vector2(t.position.x, t.position.y);
                dotTransforms.Add(t);
            }
            if (dotTransforms.Count > 0)
                boardCenter /= dotTransforms.Count;
        }

        float maxRadius = 0.001f;
        for (int i = 0; i < dotTransforms.Count; i++)
        {
            float d = Vector2.Distance(new Vector2(dotTransforms[i].position.x, dotTransforms[i].position.y), boardCenter);
            if (d > maxRadius) maxRadius = d;
        }

        for (int i = 0; i < dotTransforms.Count; i++)
        {
            Transform dt = dotTransforms[i];
            dotRenderers.Add(dt != null ? dt.GetComponent<SpriteRenderer>() : null);
            float d = dt != null
                ? Vector2.Distance(new Vector2(dt.position.x, dt.position.y), boardCenter)
                : 0f;
            dotDistNorms.Add(Mathf.Clamp01(d / maxRadius));
        }

        float baseDotScale = GetGameplayDotScale(currentSpacing);
        Color baseDotColor = new Color(0.796f, 0.835f, 0.882f, 0.55f); // #CBD5E1
        Color rippleBlueColor = new Color(0.376f, 0.647f, 0.980f, 0.96f); // #60A5FA

        const float completionAnimDuration = 0.76f;
        float elapsed = 0f;
        while (elapsed < completionAnimDuration)
        {
            if (generation != levelGeneration) yield break;
            elapsed += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(elapsed / completionAnimDuration);

            // Outward radial dot ripple -> sky-blue pulse -> shrink & fade to alpha 0
            for (int i = 0; i < dotTransforms.Count; i++)
            {
                Transform dt = dotTransforms[i];
                if (dt == null) continue;
                float startDelay = dotDistNorms[i] * 0.28f;
                float localDuration = completionAnimDuration - 0.28f;
                float waveT = Mathf.Clamp01((elapsed - startDelay) / localDuration);
                if (waveT <= 0f)
                {
                    dt.localScale = Vector3.one * baseDotScale;
                    if (dotRenderers[i] != null)
                        dotRenderers[i].color = baseDotColor;
                }
                else if (waveT < 0.42f)
                {
                    float p = waveT / 0.42f;
                    float s = Mathf.Lerp(baseDotScale, baseDotScale * 1.65f, Mathf.SmoothStep(0f, 1f, p));
                    dt.localScale = Vector3.one * s;
                    if (dotRenderers[i] != null)
                        dotRenderers[i].color = Color.Lerp(baseDotColor, rippleBlueColor, p);
                }
                else
                {
                    float p = (waveT - 0.42f) / 0.58f;
                    float s = Mathf.Lerp(baseDotScale * 1.65f, 0f, Mathf.SmoothStep(0f, 1f, p));
                    dt.localScale = Vector3.one * s;
                    if (dotRenderers[i] != null)
                        dotRenderers[i].color = new Color(rippleBlueColor.r, rippleBlueColor.g, rippleBlueColor.b, (1f - p) * 0.96f);
                }
            }

            // Crisp white celebration pill spring pop & smooth exit
            if (praiseFloatingObj != null)
            {
                float pillScale;
                float pillAlpha;
                if (u < 0.34f)
                {
                    float p = u / 0.34f;
                    pillScale = Mathf.Lerp(0.68f, 1.08f, Mathf.SmoothStep(0f, 1f, p));
                    pillAlpha = Mathf.Clamp01(p * 1.4f);
                }
                else if (u < 0.78f)
                {
                    float p = (u - 0.34f) / 0.44f;
                    pillScale = Mathf.Lerp(1.08f, 1.0f, p);
                    pillAlpha = 1f;
                }
                else
                {
                    float p = (u - 0.78f) / 0.22f;
                    pillScale = Mathf.Lerp(1.0f, 0.92f, p);
                    pillAlpha = 1f - Mathf.Clamp01(p);
                }

                praiseFloatingObj.transform.localScale = Vector3.one * pillScale;
                if (praiseFloatingCanvasGroup != null)
                    praiseFloatingCanvasGroup.alpha = pillAlpha;
            }

            yield return null;
        }

        for (int i = 0; i < dotTransforms.Count; i++)
        {
            if (dotTransforms[i] != null)
                dotTransforms[i].localScale = Vector3.zero;
            if (dotRenderers[i] != null)
                dotRenderers[i].color = new Color(rippleBlueColor.r, rippleBlueColor.g, rippleBlueColor.b, 0f);
        }

        if (praiseFloatingObj != null)
        {
            if (praiseFloatingCanvasGroup != null)
                praiseFloatingCanvasGroup.alpha = 0f;
            praiseFloatingObj.SetActive(false);
        }

        if (generation != levelGeneration) yield break;

        if (winModalObj != null)
        {
            PopulateWinCelebrationModal(
                heartCount, coinsEarned,
                heartsLeftAtWin, maxHeartsAtWin, wasTimedAtWin, recordedWinSeconds);

            if (winModalCanvasGroup != null)
                winModalCanvasGroup.alpha = 0f;

            winModalObj.transform.SetAsLastSibling();
            winModalObj.SetActive(true);

            if (audioFeedback != null)
                audioFeedback.PlayLevelComplete();

            StartCoroutine(FadeInWinModalAndAnimateRoutine(coinsEarned, generation));
            StartCoroutine(SpawnVictoryConfettiRoutine(generation));
        }
        else
        {
            isPaused = false;
            NextLevel();
        }
    }

    void PopulateWinCelebrationModal(
        int heartCount,
        int coinsEarned,
        int heartsLeftAtWin,
        int maxHeartsAtWin,
        bool wasTimedAtWin,
        float recordedWinSeconds)
    {
        if (winCardPraiseText != null)
        {
            bool zeroHeartsPerfect = isChallengeMode && activeChallengeMode == ChallengeMode.ZeroHearts;
            winCardPraiseText.text = (heartCount >= 3 || zeroHeartsPerfect)
                ? "Masterful!"
                : (heartCount == 2) ? "Nicely Solved!" : "Well Done!";
        }

        if (winClearedPillText != null)
        {
            winClearedPillText.text = isChallengeMode
                ? $"{GetChallengeModeLabel(activeChallengeMode).ToUpperInvariant()} CLEARED"
                : $"LEVEL {currentLevel} CLEARED";
            RectTransform pillParentRt = winClearedPillText.transform.parent != null
                ? winClearedPillText.transform.parent.GetComponent<RectTransform>()
                : null;
            if (pillParentRt != null)
            {
                float pillWidth = Mathf.Clamp(winClearedPillText.text.Length * 22f + 76f, 400f, 800f);
                pillParentRt.sizeDelta = new Vector2(pillWidth, 52f);
            }
        }

        if (winTopCoinText != null)
            winTopCoinText.text = playerCoins.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

        if (winCoinRewardText != null)
            winCoinRewardText.text = $"+{coinsEarned} <size=28><color=#FFFFFFE6>Coins</color></size>";

        if (winTimeChipObj != null)
            winTimeChipObj.SetActive(wasTimedAtWin);

        if (wasTimedAtWin)
        {
            if (winTimeChipRect != null)
                winTimeChipRect.anchoredPosition = new Vector2(-250f, -34f);
            if (winTimeChipLabelText != null)
                winTimeChipLabelText.text = "Time Left";
            if (winElapsedTimeText != null)
            {
                int totalSecs = Mathf.Max(0, Mathf.FloorToInt(recordedWinSeconds));
                winElapsedTimeText.text = string.Format("{0:00}:{1:00}", totalSecs / 60, totalSecs % 60);
            }
        }

        if (winHeartsChipRect != null)
            winHeartsChipRect.anchoredPosition = new Vector2(-44f, -34f);

        if (winHeartsText != null)
            winHeartsText.text = $"{heartsLeftAtWin} / {maxHeartsAtWin}";

        if (isChallengeMode)
        {
            if (winMilestoneSectionObj != null) winMilestoneSectionObj.SetActive(false);
            if (winChallengeStatusObj != null) winChallengeStatusObj.SetActive(true);
            if (winChallengeStatusText != null)
                winChallengeStatusText.text = $"{GetChallengeModeLabel(activeChallengeMode)} Cleared - Reward Added!";
        }
        else
        {
            if (winMilestoneSectionObj != null) winMilestoneSectionObj.SetActive(true);
            if (winChallengeStatusObj != null) winChallengeStatusObj.SetActive(false);

            int completedLevel = GetHighestCompletedMainLevel();
            GetNextGiftMilestone(out int nextMilestoneLevel, out _);
            float pct = Mathf.Clamp01((float)completedLevel / Mathf.Max(1, nextMilestoneLevel));
            int pctInt = Mathf.RoundToInt(pct * 100f);
            int nextLevel = currentLevel + 1;

            if (winMilestoneLabelText != null)
                winMilestoneLabelText.text = $"Get Ready: Level {nextLevel}";
            if (winMilestonePctText != null)
                winMilestonePctText.text = $"{pctInt}%";
            currentWinMilestoneProgressDisplay = 0f;
            SetUniformProgressBarFill(winMilestoneProgressFill, 0f);
            targetWinMilestoneProgress = pct;
        }

        int doubleCoins = coinsEarned * 2;
        if (winDoubleCoinsButton != null)
        {
            winDoubleCoinsButton.interactable = true;
            Image doubleBg = winDoubleCoinsButton.GetComponent<Image>();
            if (doubleBg != null) doubleBg.color = Color.white;
        }
        if (winDoubleCoinsBtnText != null)
            winDoubleCoinsBtnText.text = $"Watch Ad - 2x Coins (+{doubleCoins})";

        if (winNextBtnText != null)
        {
            winNextBtnText.text = isChallengeMode
                ? "Back to Challenges"
                : $"Next Level ({currentLevel + 1})";
        }
        if (winNextLeftArrowObj != null)
            winNextLeftArrowObj.SetActive(isChallengeMode);
        if (winNextRightArrowObj != null)
            winNextRightArrowObj.SetActive(!isChallengeMode);
        if (winNextButtonRect != null && winNextButtonRect.gameObject.activeInHierarchy)
            LayoutRebuilder.ForceRebuildLayoutImmediate(winNextButtonRect);

        for (int i = 0; i < 3; i++)
        {
            if (winStarRects[i] != null)
                winStarRects[i].localScale = Vector3.zero;
        }
    }

    IEnumerator FadeInWinModalAndAnimateRoutine(int coinsEarned, int generation)
    {
        float fadeT = 0f;
        const float fadeDuration = 0.28f;
        while (fadeT < fadeDuration)
        {
            if (generation != levelGeneration || winModalObj == null || !winModalObj.activeInHierarchy)
                yield break;
            fadeT += Time.unscaledDeltaTime;
            if (winModalCanvasGroup != null)
                winModalCanvasGroup.alpha = Mathf.Clamp01(fadeT / fadeDuration);
            yield return null;
        }
        if (winModalCanvasGroup != null)
            winModalCanvasGroup.alpha = 1f;

        for (int i = 0; i < 3; i++)
        {
            if (winStarRects[i] != null)
                StartCoroutine(PopWinStarRoutine(winStarRects[i], i * 0.14f, generation));
        }

        if (!winDoubleCoinsClaimed)
        {
            yield return StartCoroutine(AnimateWinCounterRoutine(
                winCoinRewardText, 0, coinsEarned, 0.50f, true));
        }
    }

    IEnumerator PopWinStarRoutine(RectTransform starRt, float delay, int generation)
    {
        if (delay > 0f)
            yield return new WaitForSecondsRealtime(delay);
        if (starRt == null || generation != levelGeneration || winModalObj == null || !winModalObj.activeInHierarchy)
            yield break;

        float elapsed = 0f;
        const float duration = 0.42f;
        while (elapsed < duration)
        {
            if (starRt == null || generation != levelGeneration) yield break;
            elapsed += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(elapsed / duration);
            float scale;
            float rot;
            if (u < 0.68f)
            {
                float k = Mathf.SmoothStep(0f, 1f, u / 0.68f);
                scale = Mathf.Lerp(0f, 1.24f, k);
                rot = Mathf.Lerp(-28f, 7f, k);
            }
            else
            {
                float k = (u - 0.68f) / 0.32f;
                scale = Mathf.Lerp(1.24f, 1f, k);
                rot = Mathf.Lerp(7f, 0f, k);
            }
            starRt.localScale = Vector3.one * scale;
            starRt.localRotation = Quaternion.Euler(0f, 0f, rot);
            yield return null;
        }

        if (starRt != null)
        {
            starRt.localScale = Vector3.one;
            starRt.localRotation = Quaternion.identity;
        }
    }

    IEnumerator AnimateWinCounterRoutine(
        TextMeshProUGUI label,
        int startVal,
        int endVal,
        float duration,
        bool isRewardLabel)
    {
        if (label == null) yield break;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (isRewardLabel && winDoubleCoinsClaimed) yield break;
            elapsed += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
            float eased = 1f - Mathf.Pow(1f - u, 3f);
            int val = Mathf.RoundToInt(Mathf.Lerp(startVal, endVal, eased));
            label.text = isRewardLabel
                ? $"+{val} <size=28><color=#FFFFFFE6>Coins</color></size>"
                : val.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
            yield return null;
        }
        if (isRewardLabel && winDoubleCoinsClaimed) yield break;
        label.text = isRewardLabel
            ? $"+{endVal} <size=28><color=#FFFFFFE6>Coins</color></size>"
            : endVal.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
    }

    IEnumerator SpawnVictoryConfettiRoutine(int generation)
    {
        if (winConfettiContainer == null || generation != levelGeneration) yield break;
        ClearContainerChildren(winConfettiContainer);

        Color[] palette = new Color[] {
            new Color(0.992f, 0.878f, 0.278f), // #FDE047
            new Color(0.204f, 0.827f, 0.600f), // #34D399
            Color.white,
            new Color(0.957f, 0.447f, 0.714f), // #F472B6
            new Color(0.220f, 0.741f, 0.973f)  // #38BDF8
        };

        List<RectTransform> pieces = new List<RectTransform>();
        List<Vector2> velocities = new List<Vector2>();
        List<float> spinSpeeds = new List<float>();

        for (int i = 0; i < 46; i++)
        {
            GameObject p = new GameObject($"WinConfetti_{i}", typeof(RectTransform), typeof(Image));
            p.transform.SetParent(winConfettiContainer, false);
            Image img = p.GetComponent<Image>();
            img.color = palette[i % palette.Length];
            img.raycastTarget = false;

            RectTransform rt = p.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(Random.Range(-520f, 520f), Random.Range(100f, 1180f));
            rt.sizeDelta = new Vector2(Random.Range(14f, 24f), Random.Range(10f, 18f));
            rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

            pieces.Add(rt);
            velocities.Add(new Vector2(Random.Range(-85f, 85f), Random.Range(-380f, -640f)));
            spinSpeeds.Add(Random.Range(-280f, 280f));
        }

        float elapsed = 0f;
        const float duration = 5.5f;
        while (elapsed < duration)
        {
            if (generation != levelGeneration || winModalObj == null || !winModalObj.activeInHierarchy)
            {
                ClearContainerChildren(winConfettiContainer);
                yield break;
            }
            elapsed += Time.unscaledDeltaTime;
            for (int i = 0; i < pieces.Count; i++)
            {
                if (pieces[i] == null) continue;
                Vector2 pos = pieces[i].anchoredPosition + velocities[i] * Time.unscaledDeltaTime;
                if (pos.y < -1040f && elapsed < 3.6f)
                {
                    pos.y = 1040f;
                    pos.x = Random.Range(-520f, 520f);
                }
                pieces[i].anchoredPosition = pos;
                pieces[i].Rotate(0f, 0f, spinSpeeds[i] * Time.unscaledDeltaTime);
            }
            yield return null;
        }

        ClearContainerChildren(winConfettiContainer);
    }

    public void NextLevel()
    {
        ClearUnfinishedCampaignSnapshot();
        hasStartedCurrentCampaignSession = true;
        currentLevel++;
        LoadLevel(currentLevel);
    }

    public void OnMistake()
    {
        TriggerHaptic(true);
        if (isChallengeMode && activeChallengeMode == ChallengeMode.ZeroHearts)
        {
            lives = 0;
            isChallengeRunTerminated = true;
            ClearSavedChallengeSnapshot(activeChallengeMode);
            currentFailReason = FailReason.OutOfLives;
            UpdateHeartsUI();
            StartCoroutine(AnimateBrokenHeartAndFlash(0));
            StartCoroutine(ShowGameOverModalAfterDelay(levelGeneration));
            return;
        }

        if (lives > 0)
        {
            lives--;
            MarkCampaignMovePerformed();
            UpdateHeartsUI();
            StartCoroutine(AnimateBrokenHeartAndFlash(lives));

            if (lives <= 0)
            {
                if (isChallengeMode)
                {
                    isChallengeRunTerminated = true;
                    ClearSavedChallengeSnapshot(activeChallengeMode);
                }
                else
                {
                    ClearUnfinishedCampaignSnapshot();
                }
                currentFailReason = FailReason.OutOfLives;
                StartCoroutine(ShowGameOverModalAfterDelay(levelGeneration));
            }
            else
            {
                SaveUnfinishedActiveRunSnapshot();
            }
        }
    }

    IEnumerator ShowGameOverModalAfterDelay(int generation)
    {
        isPaused = true;
        if (isChallengeMode)
        {
            isChallengeRunTerminated = true;
            ClearSavedChallengeSnapshot(activeChallengeMode);
        }
        yield return WaitGameOverDelay;
        if (generation != levelGeneration) yield break;

        if (gameOverModalObj != null)
        {
            PurgeOrphanedBoardCircles();
            HideLevel2TooltipImmediate();
            RefreshOutOfLivesModalUI();
            if (failCardRect != null)
                failCardRect.localScale = Vector3.one * 0.75f;
            gameOverModalObj.transform.SetAsLastSibling();
            gameOverModalObj.SetActive(true);
            PlayGameOverSound();

            if (failCardRect != null)
            {
                float elapsed = 0f;
                const float duration = 0.38f;
                while (elapsed < duration)
                {
                    if (generation != levelGeneration || !gameOverModalObj.activeInHierarchy) yield break;
                    elapsed += Time.unscaledDeltaTime;
                    float u = Mathf.Clamp01(elapsed / duration);
                    float scale = u < 0.68f
                        ? Mathf.Lerp(0.75f, 1.03f, Mathf.SmoothStep(0f, 1f, u / 0.68f))
                        : Mathf.Lerp(1.03f, 1.0f, (u - 0.68f) / 0.32f);
                    failCardRect.localScale = Vector3.one * scale;
                    yield return null;
                }
                failCardRect.localScale = Vector3.one;
            }
        }
        else RestartCurrentRun();
    }

    IEnumerator AnimateBrokenHeartAndFlash(int brokenHeartIndex)
    {
        if (damageVignette != null)
        {
            damageVignette.transform.SetAsLastSibling();
            damageVignette.color = new Color(0.95f, 0.15f, 0.20f, 0.34f);
        }

        Transform heartTr = (brokenHeartIndex >= 0 && brokenHeartIndex < heartImages.Count)
            ? heartImages[brokenHeartIndex].transform : null;

        float elapsed = 0f;
        while (elapsed < 0.28f)
        {
            elapsed += Time.deltaTime;
            if (damageVignette != null)
                damageVignette.color = new Color(0.95f, 0.15f, 0.20f, Mathf.Lerp(0.34f, 0f, elapsed / 0.28f));
            if (heartTr != null)
                heartTr.localScale = Vector3.one * (1f + Mathf.Sin((elapsed / 0.28f) * Mathf.PI) * 0.35f);
            yield return null;
        }

        if (heartTr != null) heartTr.localScale = Vector3.one;
        if (damageVignette != null) damageVignette.color = new Color(0.95f, 0.15f, 0.20f, 0f);
    }

    void UpdateSnakeCounter()
    {
        int count = activeSnakes.Count;
        if (snakeCountText != null && count != lastDisplayedSnakeCount)
        {
            lastDisplayedSnakeCount = count;
            snakeCountText.text = count.ToString();
        }

        if (levelProgressFill != null)
        {
            int totalSnakes = Mathf.Max(1, initialSnakeCountInLevel);
            targetLevelProgress = Mathf.Clamp01(
                (float)(initialSnakeCountInLevel - count) / totalSnakes);
        }
    }

    void ResetLevelProgress()
    {
        targetLevelProgress = 0f;
        currentLevelProgressDisplay = 0f;
        SetUniformProgressBarFill(levelProgressFill, 0f);
    }

    void SetUniformProgressBarFill(Image fillImage, float progress01)
    {
        if (fillImage == null) return;
        float p = Mathf.Clamp01(progress01);
        if (p <= 0.001f)
        {
            if (fillImage.enabled) fillImage.enabled = false;
            return;
        }
        RectTransform rt = fillImage.rectTransform;
        if (fillImage.enabled && Mathf.Abs(rt.anchorMax.x - p) <= 0.0005f)
            return;
        if (!fillImage.enabled) fillImage.enabled = true;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = new Vector2(p, 1f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    void UpdateHeartsUI()
    {
        for (int i = 0; i < heartImages.Count; i++)
        {
            Image h = heartImages[i];
            if (h != null)
            {
                if (crispHeartSprite != null) h.sprite = crispHeartSprite;
                h.color = (i < lives) ? Color.white : new Color(0.82f, 0.85f, 0.90f, 0.55f);
            }
        }
    }

    public void GiveHint()
    {
        if (isPaused) return;

        if (remainingHints <= 0)
        {
            if (hintAdModalObj != null)
            {
                if (hintCoinButtonText != null)
                    hintCoinButtonText.text = "Get x3 (500 Coins)";
                isPaused = true;
                hintAdModalObj.transform.SetAsLastSibling();
                hintAdModalObj.SetActive(true);
            }
            return;
        }

        foreach (var sc in activeSnakes)
        {
            if (sc == null || sc.isMoving || sc.isCleared) continue;
            int freeSteps;
            if (CheckPathClearAndDistance(sc, out freeSteps))
            {
                remainingHints = Mathf.Max(0, remainingHints - 1);
                MarkCampaignMovePerformed();
                SaveProgress();
                UpdateCoinAndHintUI();
                RefreshBoosterBadges();
                PlayBoosterSound();
                sc.SetColor(sc.hintColor);
                SaveUnfinishedActiveRunSnapshot();
                break;
            }
        }
    }

    // --- STUDIO-GRADE PROCEDURAL SPRITE GENERATORS ---

    // Point 11: Yellow & Light-Yellow Radial Sunburst Card Sprite!
    Sprite CreateYellowSunburstSprite(int w, int h, bool roundedCorners = true)
    {
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);

        Vector2 center = new Vector2(w * 0.5f, h * 0.54f);
        float cornerRadius = 46f;
        Color deepBlue = new Color(0.78f, 0.87f, 0.98f, 1f);
        Color paleBlue = new Color(0.96f, 0.98f, 1f, 1f);
        Color whiteRay = new Color(1f, 1f, 1f, 1f);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float alpha = 1f;
                if (roundedCorners)
                {
                    float cx = Mathf.Clamp(x, cornerRadius, w - cornerRadius);
                    float cy = Mathf.Clamp(y, cornerRadius, h - cornerRadius);
                    float edgeDist = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    alpha = Mathf.Clamp01((cornerRadius - edgeDist) / 1.8f);
                }

                if (alpha <= 0f)
                {
                    t.SetPixel(x, y, Color.clear);
                    continue;
                }

                Vector2 diff = new Vector2(x, y) - center;
                float dist = diff.magnitude / (w * 0.72f);
                float beam = Mathf.SmoothStep(0.25f, 0.75f, Mathf.Sin(Mathf.Atan2(diff.y, diff.x) * 16f) * 0.5f + 0.5f);

                Color baseCol = Color.Lerp(paleBlue, deepBlue, Mathf.Clamp01(dist));
                Color finalCol = Color.Lerp(baseCol, whiteRay, beam * 0.24f * Mathf.Clamp01(1f - dist * 0.45f));
                finalCol.a = alpha;
                t.SetPixel(x, y, finalCol);
            }
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
    }

    // Point 6: Floating Grid Guide Button Sprite (White 3D Circle + Tilted Purple Ruler)
    Sprite CreateGridGuideRulerButtonSprite(int s)
    {
        Texture2D t = new Texture2D(s, s, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);
        Vector2 mainCenter = new Vector2(-0.04f, -0.04f);
        float mainRadius = 0.76f;
        Vector2 shadowCenter = new Vector2(-0.04f, -0.10f);

        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float nx = (x / (float)(s - 1)) * 2f - 1f;
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                Vector2 p = new Vector2(nx, ny);
                Color finalCol = Color.clear;

                float dShadow = Vector2.Distance(p, shadowCenter);
                if (dShadow <= mainRadius + 0.08f)
                {
                    float shA = Mathf.Clamp01(1f - Mathf.Max(0f, dShadow - (mainRadius - 0.04f)) / 0.12f) * 0.25f;
                    finalCol = new Color(0.40f, 0.48f, 0.62f, shA);
                }

                float dMain = Vector2.Distance(p, mainCenter);
                if (dMain <= mainRadius)
                {
                    float edgeA = Mathf.Clamp01((mainRadius - dMain) / 0.025f);
                    bool isRim = dMain >= (mainRadius - 0.055f);
                    Color plateCol = isRim ? new Color(0.84f, 0.88f, 0.94f) : Color.white;
                    finalCol = Color.Lerp(finalCol, new Color(plateCol.r, plateCol.g, plateCol.b, 1f), edgeA);
                }

                // Tilted Purple Ruler inside Circle (matching image (6).jpg!)
                Vector2 rp = (p - mainCenter) * 0.92f;
                float rx = rp.x * 0.866f + rp.y * 0.50f;
                float ry = -rp.x * 0.50f + rp.y * 0.866f;

                if (Mathf.Abs(rx) <= 0.18f && Mathf.Abs(ry) <= 0.38f)
                {
                    Color rulerCol = Color.Lerp(new Color(0.38f, 0.32f, 0.92f), new Color(0.52f, 0.46f, 0.98f), (ry + 0.38f) / 0.76f);
                    bool isTick = (rx < -0.05f && Mathf.Abs(Mathf.Sin(ry * 38f)) > 0.75f);
                    finalCol = isTick ? new Color(0.22f, 0.16f, 0.62f, 1f) : rulerCol;
                }

                t.SetPixel(x, y, finalCol);
            }
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
    }

    Sprite CreateEraserIconSprite(int s)
    {
        Texture2D texture = new Texture2D(s, s, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(texture);

        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float nx = (x / (float)(s - 1)) * 2f - 1f;
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                float along = (nx + ny) * 0.7071f;
                float across = (-nx + ny) * 0.7071f;
                float clampedAlong = Mathf.Clamp(along, -0.34f, 0.34f);
                float distance = Mathf.Sqrt(
                    (along - clampedAlong) * (along - clampedAlong) + across * across);

                Color color = Color.clear;
                if (distance < 0.19f)
                    color = new Color(0.10f, 0.19f, 0.34f, 1f);
                if (distance < 0.15f)
                    color = along < 0f
                        ? new Color(0.98f, 0.43f, 0.50f, 1f)
                        : new Color(0.24f, 0.63f, 0.94f, 1f);
                if (distance < 0.15f && Mathf.Abs(along) < 0.035f)
                    color = new Color(0.96f, 0.98f, 1f, 1f);

                texture.SetPixel(x, y, color);
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
    }

    GameObject CreateEraserIconButton(
        Transform parent,
        string objectName,
        Vector2 position,
        Vector2 size,
        System.Action onClick,
        out Image background,
        out TextMeshProUGUI badgeText,
        bool anchorToBottom = true,
        bool showCircleBackground = true,
        bool showBadge = true,
        bool useGameplayBadge = false)
    {
        GameObject buttonObject = new GameObject(
            objectName, typeof(RectTransform), typeof(Button), typeof(Image));
        buttonObject.transform.SetParent(parent, false);
        Button button = buttonObject.GetComponent<Button>();
        background = buttonObject.GetComponent<Image>();
        if (showCircleBackground)
            ApplyCircleStyle(background);
        else
            background.sprite = null;
        background.color = showCircleBackground ? Color.white : Color.clear;
        if (showCircleBackground)
        {
            Shadow shadow = buttonObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.06f, 0.12f, 0.25f, 0.08f);
            shadow.effectDistance = new Vector2(0f, -6f);
            if (useGameplayBadge)
                AddGameplayBoosterOutline(buttonObject);
        }

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = anchorToBottom ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f);
        buttonRect.anchorMax = buttonRect.anchorMin;
        buttonRect.pivot = new Vector2(0.5f, 0.5f);
        buttonRect.anchoredPosition = position;
        buttonRect.sizeDelta = size;

        GameObject iconObject = new GameObject("EraserIcon", typeof(RectTransform), typeof(Image));
        iconObject.transform.SetParent(buttonObject.transform, false);
        Image icon = iconObject.GetComponent<Image>();
        icon.sprite = eraserIconSprite;
        icon.color = Color.white;
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        if (useGameplayBadge)
        {
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = new Vector2(76f, 76f);
        }
        else
        {
            if (showCircleBackground)
            {
                iconRect.anchorMin = Vector2.zero;
                iconRect.anchorMax = Vector2.one;
                iconRect.sizeDelta = new Vector2(-size.x * 0.30f, -size.y * 0.30f);
            }
            else
            {
                iconRect.anchorMin = new Vector2(0.5f, 0.5f);
                iconRect.anchorMax = iconRect.anchorMin;
                iconRect.sizeDelta = new Vector2(110f, 110f);
                LayoutElement previewLayout = iconObject.AddComponent<LayoutElement>();
                previewLayout.minWidth = 110f;
                previewLayout.minHeight = 110f;
                previewLayout.preferredWidth = 110f;
                previewLayout.preferredHeight = 110f;
                previewLayout.flexibleWidth = 0f;
                previewLayout.flexibleHeight = 0f;
            }
        }
        iconRect.anchoredPosition = Vector2.zero;

        badgeText = null;
        if (showBadge)
            badgeText = CreateHudCountBadge(
                buttonObject.transform, "EraserCountBadge", size, useGameplayBadge);

        button.onClick.AddListener(() => onClick?.Invoke());
        return buttonObject;
    }

    void AddGameplayBoosterOutline(GameObject buttonObject)
    {
        Outline outline = buttonObject.GetComponent<Outline>();
        if (outline == null)
            outline = buttonObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.886f, 0.910f, 0.941f, 0.75f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);
    }

    TextMeshProUGUI CreateHudCountBadge(
        Transform parent,
        string objectName,
        Vector2 buttonSize,
        bool useGameplayBadge = false)
    {
        GameObject badgeObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        badgeObject.transform.SetParent(parent, false);
        Image badgeBackground = badgeObject.GetComponent<Image>();
        ApplyCircleStyle(badgeBackground);
        badgeBackground.color = useGameplayBadge
            ? new Color(0.290196f, 0.564706f, 0.886275f)
            : new Color(0.14f, 0.48f, 0.96f);
        badgeBackground.raycastTarget = false;
        RectTransform badgeRect = badgeObject.GetComponent<RectTransform>();
        badgeRect.anchorMin = new Vector2(0.5f, 0.5f);
        badgeRect.anchorMax = new Vector2(0.5f, 0.5f);
        badgeRect.pivot = new Vector2(0.5f, 0.5f);
        badgeRect.anchoredPosition = useGameplayBadge
            ? new Vector2(48f, 48f)
            : new Vector2(buttonSize.x * 0.29f, buttonSize.y * 0.29f);
        badgeRect.sizeDelta = useGameplayBadge
            ? new Vector2(44f, 44f)
            : new Vector2(buttonSize.x * 0.34f, buttonSize.y * 0.34f);

        GameObject textObject = new GameObject("CountText", typeof(RectTransform));
        textObject.transform.SetParent(badgeObject.transform, false);
        TextMeshProUGUI badgeText = textObject.AddComponent<TextMeshProUGUI>();
        StyleBoldTMP(badgeText, useGameplayBadge ? 24f : buttonSize.x * 0.16f, Color.white);
        badgeText.raycastTarget = false;
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.sizeDelta = Vector2.zero;
        textRect.anchoredPosition = Vector2.zero;
        badgeObject.transform.SetAsLastSibling();
        return badgeText;
    }

    Sprite CreateGearIconSprite(int s)
    {
        Texture2D t = new Texture2D(s, s, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);
        float aa = 2.8f / s;
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float nx = (x / (float)(s - 1)) * 2f - 1f;
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float ang = Mathf.Atan2(ny, nx);
                float toothWave = Mathf.Clamp(Mathf.Cos(ang * 8f) * 1.45f, -1f, 1f);
                float outerR = 0.66f + toothWave * 0.13f;
                float sd = Mathf.Max(r - outerR, 0.25f - r);
                float alpha = Mathf.Clamp01((-sd) / aa);
                t.SetPixel(x, y, alpha > 0f ? new Color(1f, 1f, 1f, alpha) : Color.clear);
            }
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
    }

    Sprite CreateSoftRadialGlowSprite(int size, float peakAlpha)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float maxRadius = size * 0.48f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center);
                float norm = Mathf.Clamp01(1f - d / maxRadius);
                float alpha = Mathf.Pow(norm, 1.8f) * peakAlpha;
                t.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    Sprite CreateSdfRoundedRectSprite(int size = 256, float radius = 44f)
    {
        const int texSize = 512;
        float texScale = texSize / (float)Mathf.Max(1, size);
        float texRadius = radius * texScale;
        Texture2D t = new Texture2D(texSize, texSize, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);
        Color[] pixels = new Color[texSize * texSize];

        float half = (texSize - 1) * 0.5f;
        float boxHalf = Mathf.Max(1f, half - texScale - texRadius);
        for (int y = 0; y < texSize; y++)
        {
            int rowOffset = y * texSize;
            for (int x = 0; x < texSize; x++)
            {
                float px = Mathf.Abs(x - half) - boxHalf;
                float py = Mathf.Abs(y - half) - boxHalf;
                float outDist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
                float inDist = Mathf.Min(Mathf.Max(px, py), 0f);
                float a = Mathf.Clamp01(0.5f - (outDist + inDist - texRadius));
                pixels[rowOffset + x] = new Color(1f, 1f, 1f, a);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        Vector4 border = new Vector4(48f, 48f, 48f, 48f) * texScale;
        return Sprite.Create(t, new Rect(0, 0, texSize, texSize), new Vector2(0.5f, 0.5f), 100f * texScale, 0, SpriteMeshType.FullRect, border);
    }

    Sprite CreateSdfPillSprite(int size = 256, float radius = 124f)
    {
        const int texSize = 512;
        float texScale = texSize / (float)Mathf.Max(1, size);
        float texRadius = radius * texScale;
        Texture2D t = new Texture2D(texSize, texSize, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);
        Color[] pixels = new Color[texSize * texSize];

        float half = (texSize - 1) * 0.5f;
        float boxHalfW = Mathf.Max(1f, half - 1.5f * texScale - texRadius);
        for (int y = 0; y < texSize; y++)
        {
            int rowOffset = y * texSize;
            for (int x = 0; x < texSize; x++)
            {
                float px = Mathf.Abs(x - half) - boxHalfW;
                float py = Mathf.Abs(y - half);
                float outDist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + py * py);
                float a = Mathf.Clamp01(0.5f - (outDist - texRadius));
                pixels[rowOffset + x] = new Color(1f, 1f, 1f, a);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        Vector4 border = new Vector4(126f, 0f, 126f, 0f) * texScale;
        return Sprite.Create(t, new Rect(0, 0, texSize, texSize), new Vector2(0.5f, 0.5f), 100f * texScale, 0, SpriteMeshType.FullRect, border);
    }

    Sprite CreateSdfCircleSprite(int size = 256)
    {
        return CreateSmoothCircleSprite(Mathf.Max(size, 512), 100f);
    }

    Sprite CreateSdfGradientPillSprite(
        Color topCol,
        Color bottomCol,
        Color borderCol,
        float borderWidth,
        bool horizontalGradient)
    {
        const int size = 512;
        const float radius = 248f;
        float texBorderWidth = borderWidth * 2f;
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);
        Color[] pixels = new Color[size * size];

        float half = (size - 1) * 0.5f;
        float boxHalfW = Mathf.Max(1f, half - 3f - radius);
        for (int y = 0; y < size; y++)
        {
            float vFactor = 1f - y / (float)(size - 1);
            int rowOffset = y * size;
            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Abs(x - half) - boxHalfW;
                float py = Mathf.Abs(y - half);
                float outDist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + py * py);
                float sd = outDist - radius;
                float outerAlpha = Mathf.Clamp01(0.5f - sd);
                if (outerAlpha <= 0f)
                {
                    pixels[rowOffset + x] = Color.clear;
                    continue;
                }

                float gradT = horizontalGradient ? x / (float)(size - 1) : vFactor;
                Color fillCol = Color.Lerp(topCol, bottomCol, gradT);

                if (texBorderWidth > 0f && borderCol.a > 0f)
                {
                    float borderMask = Mathf.Clamp01(sd + texBorderWidth + 0.5f);
                    Color premulFill = new Color(fillCol.r * fillCol.a, fillCol.g * fillCol.a, fillCol.b * fillCol.a, fillCol.a);
                    Color premulBorder = new Color(borderCol.r * borderCol.a, borderCol.g * borderCol.a, borderCol.b * borderCol.a, borderCol.a);
                    Color blended = Color.Lerp(premulFill, premulBorder, borderMask);
                    float alpha = blended.a;
                    pixels[rowOffset + x] = alpha > 0.0001f
                        ? new Color(blended.r / alpha, blended.g / alpha, blended.b / alpha, alpha * outerAlpha)
                        : Color.clear;
                }
                else
                {
                    fillCol.a *= outerAlpha;
                    pixels[rowOffset + x] = fillCol;
                }
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        Vector4 border = new Vector4(252f, 0f, 252f, 0f);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 200f, 0, SpriteMeshType.FullRect, border);
    }

    Sprite CreateRoundedBoxSprite(
        int w,
        int h,
        float radius,
        Color startCol,
        Color endCol,
        Color borderCol,
        float borderWidth,
        bool diagonalGradient)
    {
        const int size = 512;
        float sdfRadius = Mathf.Clamp(radius * 2f, 16f, 224f);
        float texBorderWidth = borderWidth * 2f;
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);
        Color[] pixels = new Color[size * size];

        float half = (size - 1) * 0.5f;
        float boxHalf = Mathf.Max(1f, half - 2f - sdfRadius);

        for (int y = 0; y < size; y++)
        {
            float vFactor = 1f - y / (float)(size - 1);
            int rowOffset = y * size;
            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Abs(x - half) - boxHalf;
                float py = Mathf.Abs(y - half) - boxHalf;
                float outDist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
                float inDist = Mathf.Min(Mathf.Max(px, py), 0f);
                float sd = outDist + inDist - sdfRadius;

                float outerAlpha = Mathf.Clamp01(0.5f - sd);
                if (outerAlpha <= 0f)
                {
                    pixels[rowOffset + x] = Color.clear;
                    continue;
                }

                float gradT = diagonalGradient
                    ? (x / (float)(size - 1) + vFactor) * 0.5f
                    : vFactor;
                Color fillCol = Color.Lerp(startCol, endCol, gradT);

                if (texBorderWidth > 0f && borderCol.a > 0f)
                {
                    float borderMask = Mathf.Clamp01(sd + texBorderWidth + 0.5f);
                    float outRgbA = Mathf.Lerp(fillCol.a, borderCol.a, borderMask) * outerAlpha;
                    if (outRgbA <= 0.0001f)
                    {
                        pixels[rowOffset + x] = Color.clear;
                        continue;
                    }
                    Color premulFill = new Color(fillCol.r * fillCol.a, fillCol.g * fillCol.a, fillCol.b * fillCol.a, fillCol.a);
                    Color premulBorder = new Color(borderCol.r * borderCol.a, borderCol.g * borderCol.a, borderCol.b * borderCol.a, borderCol.a);
                    Color blended = Color.Lerp(premulFill, premulBorder, borderMask);
                    float alpha = blended.a;
                    pixels[rowOffset + x] = new Color(blended.r / alpha, blended.g / alpha, blended.b / alpha, alpha * outerAlpha);
                }
                else
                {
                    fillCol.a *= outerAlpha;
                    pixels[rowOffset + x] = fillCol;
                }
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        float b = Mathf.Min(sdfRadius + 8f, (size - 4f) * 0.5f);
        Vector4 border = new Vector4(b, b, b, b);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 200f, 0, SpriteMeshType.FullRect, border);
    }

    Sprite CreateVerticalGradientCardSprite(int w, int h, float radius, Color topCol, Color botCol)
    {
        const int size = 512;
        float sdfRadius = Mathf.Clamp(radius * 2f, 16f, 224f);
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);
        Color[] pixels = new Color[size * size];

        float half = (size - 1) * 0.5f;
        float boxHalf = Mathf.Max(1f, half - 2f - sdfRadius);
        for (int y = 0; y < size; y++)
        {
            Color rowCol = Color.Lerp(botCol, topCol, y / (float)(size - 1));
            int rowOffset = y * size;
            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Abs(x - half) - boxHalf;
                float py = Mathf.Abs(y - half) - boxHalf;
                float outD = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
                float inD = Mathf.Min(Mathf.Max(px, py), 0f);
                float a = Mathf.Clamp01(0.5f - (outD + inD - sdfRadius));
                pixels[rowOffset + x] = new Color(rowCol.r, rowCol.g, rowCol.b, a);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        float b = Mathf.Min(sdfRadius + 8f, (size - 4f) * 0.5f);
        Vector4 border = new Vector4(b, b, b, b);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 200f, 0, SpriteMeshType.FullRect, border);
    }

    Sprite CreateCalendarIconSprite(int s)
    {
        Texture2D t = new Texture2D(s, s, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float nx = (x / (float)(s - 1)) * 2f - 1f;
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                if (Mathf.Abs(nx) > 0.72f || Mathf.Abs(ny) > 0.72f) { t.SetPixel(x, y, Color.clear); continue; }
                Color c = (ny > 0.35f) ? new Color(1.0f, 0.68f, 0.12f, 1f) : Color.white;
                float dCenter = Vector2.Distance(new Vector2(nx, ny), new Vector2(0f, -0.12f));
                if (dCenter < 0.28f && dCenter > 0.18f) c = new Color(0.82f, 0.86f, 0.92f, 1f);
                t.SetPixel(x, y, c);
            }
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
    }

    Sprite CreateTrophyIconSprite(int s)
    {
        Texture2D t = new Texture2D(s, s, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);
        float aa = 3.2f / s;

        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float nx = (x / (float)(s - 1)) * 2f - 1f;
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                float ax = Mathf.Abs(nx);

                float cupT = Mathf.Clamp01((ny + 0.08f) / 0.72f);
                float cupHalfW = Mathf.Lerp(0.18f, 0.46f, Mathf.Pow(cupT, 0.52f));
                float cupSdf = Mathf.Max(ax - cupHalfW, Mathf.Max(-0.08f - ny, ny - 0.64f));

                float ex = (ax - 0.41f) / 0.25f;
                float ey = (ny - 0.32f) / 0.20f;
                float er = Mathf.Sqrt(ex * ex + ey * ey);
                float ringDist = Mathf.Abs(er - 1.0f) * 0.21f;
                float handleSdf = (ax >= 0.35f && ny >= 0.05f && ny <= 0.57f) ? (ringDist - 0.062f) : 1.0f;

                float stemSdf = Mathf.Max(ax - 0.092f, Mathf.Max(-0.42f - ny, ny + 0.06f));
                float baseTopSdf = Mathf.Max(ax - 0.24f, Mathf.Max(-0.50f - ny, ny + 0.38f));
                float baseFootSdf = Mathf.Max(ax - 0.40f, Mathf.Max(-0.64f - ny, ny + 0.49f));
                float sdf = Mathf.Min(cupSdf, Mathf.Min(handleSdf, Mathf.Min(stemSdf, Mathf.Min(baseTopSdf, baseFootSdf))));
                float alpha = Mathf.Clamp01((0.01f - sdf) / aa);

                if (alpha > 0f)
                {
                    Color gold = Color.Lerp(
                        new Color(0.961f, 0.690f, 0.047f, 1f),
                        new Color(0.992f, 0.878f, 0.278f, 1f),
                        Mathf.Clamp01((ny + 0.64f) / 1.28f));
                    gold.a = alpha;
                    t.SetPixel(x, y, gold);
                }
                else
                {
                    t.SetPixel(x, y, Color.clear);
                }
            }
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
    }

    Sprite CreateGroupUsersIconSprite(int s)
    {
        Texture2D t = new Texture2D(s, s, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);
        float aa = 3.2f / s;

        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float nx = (x / (float)(s - 1)) * 2f - 1f;
                float ny = (y / (float)(s - 1)) * 2f - 1f;

                // Center primary user silhouette
                float cHead = Vector2.Distance(new Vector2(nx, ny), new Vector2(0f, 0.26f)) - 0.205f;
                float cTorsoX = nx / 0.37f;
                float cTorsoY = (ny + 0.35f) / 0.33f;
                float cTorsoEllipse = (Mathf.Sqrt(cTorsoX * cTorsoX + Mathf.Max(0f, cTorsoY) * Mathf.Max(0f, cTorsoY)) - 1.0f) * 0.33f;
                float cTorso = Mathf.Max(cTorsoEllipse, -0.50f - ny);
                float centerSdf = Mathf.Min(cHead, cTorso);
                // Cutout halo around center user so side users read distinctly
                float centerHaloSdf = centerSdf - 0.055f;

                // Side users (left and right symmetric smaller silhouettes)
                float sx = Mathf.Abs(nx) - 0.49f;
                float sHead = Vector2.Distance(new Vector2(sx, ny), new Vector2(0f, 0.14f)) - 0.155f;
                float sTorsoX = sx / 0.27f;
                float sTorsoY = (ny + 0.36f) / 0.26f;
                float sTorsoEllipse = (Mathf.Sqrt(sTorsoX * sTorsoX + Mathf.Max(0f, sTorsoY) * Mathf.Max(0f, sTorsoY)) - 1.0f) * 0.26f;
                float sTorso = Mathf.Max(sTorsoEllipse, -0.46f - ny);
                float sideRawSdf = Mathf.Min(sHead, sTorso);
                float sideSdf = Mathf.Max(sideRawSdf, -centerHaloSdf);

                float finalSdf = Mathf.Min(centerSdf, sideSdf);
                float alpha = Mathf.Clamp01((-finalSdf) / aa);
                t.SetPixel(x, y, alpha > 0f ? new Color(1f, 1f, 1f, alpha) : Color.clear);
            }
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
    }

    Sprite CreateCrispSnakeBadgeIcon(int s)
    {
        Texture2D t = new Texture2D(s, s, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);

        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float nx = (x / (float)(s - 1)) * 2f - 1f;
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                float rx = nx * 0.766f - ny * 0.643f;
                float ry = nx * 0.643f + ny * 0.766f;

                float alpha = 0f;
                if (ry >= -0.74f && ry <= 0.36f)
                {
                    float curve = Mathf.Sin(ry * 4.8f) * 0.20f;
                    float w = Mathf.Lerp(0.05f, 0.15f, (ry + 0.74f) / 1.10f);
                    alpha = Mathf.Clamp01((w - Mathf.Abs(rx - curve)) / 0.035f);
                }
                else if (ry > 0.36f && ry <= 0.76f)
                {
                    float hk = (ry - 0.36f) / 0.40f;
                    float maxW = Mathf.Sin(hk * Mathf.PI) * 0.24f + 0.05f;
                    alpha = Mathf.Clamp01((maxW - Mathf.Abs(rx)) / 0.035f);
                }

                t.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
    }

    Sprite CreatePlump3DHeartSprite(int size, bool isBroken)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float rawNx = (x / (float)(size - 1)) * 2f - 1f;
                float rawNy = (y / (float)(size - 1)) * 2f - 1f;

                if (isBroken)
                {
                    float zig = Mathf.Sin(rawNy * 12f) * 0.055f + (rawNy * 0.03f);
                    float crackWidth = 0.055f * Mathf.Clamp01(1.1f - Mathf.Abs(rawNy) * 0.4f);
                    if (Mathf.Abs(rawNx - zig) < crackWidth)
                    {
                        t.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    rawNx += (rawNx > zig) ? -0.025f : 0.025f;
                }

                float px = Mathf.Abs(rawNx) * 0.645f;
                float py = rawNy * 0.645f + 0.545f;

                float sd;
                if (py + px > 1.0f)
                {
                    float dx = px - 0.25f, dy = py - 0.75f;
                    sd = Mathf.Sqrt(dx * dx + dy * dy) - (Mathf.Sqrt(2.0f) / 4.0f);
                }
                else
                {
                    float dx1 = px, dy1 = py - 1.0f;
                    float d1 = dx1 * dx1 + dy1 * dy1;
                    float m = 0.5f * Mathf.Max(px + py, 0.0f);
                    float d2 = (px - m) * (px - m) + (py - m) * (py - m);
                    sd = Mathf.Sqrt(Mathf.Min(d1, d2)) * Mathf.Sign(px - py);
                }

                float aa = 3.2f / size;
                float alpha = Mathf.Clamp01((-sd) / aa);
                float vGrad = Mathf.SmoothStep(-0.78f, 0.82f, rawNy);
                Color baseRed = Color.Lerp(new Color(0.84f, 0.08f, 0.20f), new Color(1.0f, 0.34f, 0.42f), vGrad);
                float hiDist = Vector2.Distance(new Vector2(rawNx, rawNy), new Vector2(-0.32f, 0.34f));
                float specular = Mathf.Clamp01((0.26f - hiDist) / 0.26f) * 0.22f;
                Color heartCol = Color.Lerp(baseRed, Color.white, specular);
                heartCol.a = alpha;
                t.SetPixel(x, y, heartCol);
            }
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    Sprite CreateGoldStarCoinSprite(int s)
    {
        Texture2D t = new Texture2D(s, s, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);
        Vector2 c = new Vector2(s * 0.5f, s * 0.5f);
        float r = s * 0.45f;

        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), c);
                float a = Mathf.Clamp01((r - d) / 1.6f);
                if (a <= 0f) { t.SetPixel(x, y, Color.clear); continue; }
                bool isRim = d > r * 0.76f;
                Color gold = isRim ? new Color(0.96f, 0.62f, 0.05f, a) : new Color(1.0f, 0.84f, 0.18f, a);
                t.SetPixel(x, y, gold);
            }
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
    }

    Sprite CreateRotatingSunburstRaysSprite(int size)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 diff = new Vector2(x, y) - center;
                float dist = diff.magnitude / (size * 0.5f);
                float angle = Mathf.Atan2(diff.y, diff.x);
                float ray = Mathf.SmoothStep(-0.2f, 0.2f, Mathf.Sin(angle * 14f));
                float fade = Mathf.Clamp01(1f - dist * 0.85f);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, ray * fade));
            }
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    Sprite Create9SlicePillSprite(int w, int h, float radius)
    {
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);

        float halfW = (w - 1) * 0.5f;
        float halfH = (h - 1) * 0.5f;
        float boxHalfW = Mathf.Max(1f, w * 0.5f - 1f - radius);
        float boxHalfH = Mathf.Max(1f, h * 0.5f - 1f - radius);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float px = Mathf.Abs(x - halfW) - boxHalfW;
                float py = Mathf.Abs(y - halfH) - boxHalfH;
                float outDist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
                float inDist = Mathf.Min(Mathf.Max(px, py), 0f);
                float a = Mathf.Clamp01(0.5f - (outDist + inDist - radius));
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        t.Apply();
        float bx = Mathf.Min(radius + 2f, (w - 4f) * 0.5f);
        float by = Mathf.Min(radius + 2f, (h - 4f) * 0.5f);
        Vector4 border = new Vector4(bx, by, bx, by);
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }

    Sprite Create9Slice3DPillSprite(int w, int h, float radius)
    {
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);

        float halfW = (w - 1) * 0.5f;
        float halfH = (h - 1) * 0.5f;
        float boxHalfW = Mathf.Max(1f, w * 0.5f - 1f - radius);
        float boxHalfH = Mathf.Max(1f, h * 0.5f - 1f - radius);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float px = Mathf.Abs(x - halfW) - boxHalfW;
                float py = Mathf.Abs(y - halfH) - boxHalfH;
                float outDist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
                float inDist = Mathf.Min(Mathf.Max(px, py), 0f);
                float a = Mathf.Clamp01(0.5f - (outDist + inDist - radius));
                bool isLip = (y < h * 0.13f);
                Color col = isLip ? new Color(0.82f, 0.90f, 0.99f, a) : new Color(1f, 1f, 1f, a);
                t.SetPixel(x, y, col);
            }
        }
        t.Apply();
        float bx = Mathf.Min(radius + 2f, (w - 4f) * 0.5f);
        float by = Mathf.Min(radius + 2f, (h - 4f) * 0.5f);
        Vector4 border = new Vector4(bx, by, bx, by);
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }

    Sprite Create9SliceRoundedCardSprite(int w, int h, float radius)
    {
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);

        float halfW = (w - 1) * 0.5f;
        float halfH = (h - 1) * 0.5f;
        float boxHalfW = Mathf.Max(1f, w * 0.5f - 1f - radius);
        float boxHalfH = Mathf.Max(1f, h * 0.5f - 1f - radius);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float px = Mathf.Abs(x - halfW) - boxHalfW;
                float py = Mathf.Abs(y - halfH) - boxHalfH;
                float outDist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
                float inDist = Mathf.Min(Mathf.Max(px, py), 0f);
                float a = Mathf.Clamp01(0.5f - (outDist + inDist - radius));
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        t.Apply();
        float bx = Mathf.Min(radius + 4f, (w - 4f) * 0.5f);
        float by = Mathf.Min(radius + 4f, (h - 4f) * 0.5f);
        Vector4 border = new Vector4(bx, by, bx, by);
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }

    Sprite CreateVideoAdClapperSprite(int s)
    {
        Texture2D t = new Texture2D(s, s, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);
        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float nx = (x / (float)(s - 1)) * 2f - 1f;
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                bool inBox = Mathf.Abs(nx) <= 0.82f && Mathf.Abs(ny) <= 0.65f;
                if (!inBox) { t.SetPixel(x, y, Color.clear); continue; }
                float py = ny + 0.05f, px = nx - 0.05f;
                bool inTriangle = (px >= -0.22f && px <= 0.30f && Mathf.Abs(py) <= (0.30f - px) * 0.62f);
                t.SetPixel(x, y, inTriangle ? Color.clear : Color.white);
            }
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
    }

    Sprite CreateCrispPauseIconSprite(int s)
    {
        Texture2D t = new Texture2D(s, s, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);
        Vector2 center = new Vector2(s * 0.5f, s * 0.5f);
        float radius = s * 0.45f;
        Color circleBg = new Color(0.92f, 0.95f, 0.99f, 1f);
        Color iconBlue = new Color(0.12f, 0.46f, 0.96f, 1f);

        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center);
                float bgA = Mathf.Clamp01((radius - d) / 1.8f);
                if (bgA <= 0f) { t.SetPixel(x, y, Color.clear); continue; }
                float nx = (x / (float)(s - 1)) * 2f - 1f;
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                bool fg = (Mathf.Abs(Mathf.Abs(nx) - 0.18f) <= 0.08f && Mathf.Abs(ny) <= 0.34f);
                Color c = fg ? iconBlue : circleBg;
                c.a = bgA;
                t.SetPixel(x, y, c);
            }
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
    }

    Sprite CreateSmoothCircleSprite(int size, float pixelsPerUnit = 100f)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);
        Color[] pixels = new Color[size * size];
        float r = size * 0.46f;
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);

        for (int y = 0; y < size; y++)
        {
            int rowOffset = y * size;
            for (int x = 0; x < size; x++)
            {
                float a = Mathf.Clamp01(0.5f + (r - Vector2.Distance(new Vector2(x, y), center)));
                pixels[rowOffset + x] = new Color(1f, 1f, 1f, a);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), pixelsPerUnit);
    }

    Sprite CreateArrowPuzzleHintButtonSprite(int s, bool includeButtonChrome = true, bool includeBadge = true)
    {
        Texture2D t = new Texture2D(s, s, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);
        Vector2 mainCenter = new Vector2(-0.04f, -0.04f);
        float mainRadius = 0.76f;
        Vector2 shadowCenter = new Vector2(-0.04f, -0.10f);
        Vector2 badgeCenter = new Vector2(0.50f, 0.50f);
        float badgeRadius = 0.28f;

        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float nx = (x / (float)(s - 1)) * 2f - 1f;
                float ny = (y / (float)(s - 1)) * 2f - 1f;
                Vector2 p = new Vector2(nx, ny);
                Color finalCol = Color.clear;

                float dShadow = Vector2.Distance(p, shadowCenter);
                if (includeButtonChrome && dShadow <= mainRadius + 0.08f)
                {
                    float shA = Mathf.Clamp01(1f - Mathf.Max(0f, dShadow - (mainRadius - 0.04f)) / 0.12f) * 0.25f;
                    finalCol = new Color(0.40f, 0.48f, 0.62f, shA);
                }

                float dMain = Vector2.Distance(p, mainCenter);
                if (includeButtonChrome && dMain <= mainRadius)
                {
                    float edgeA = Mathf.Clamp01((mainRadius - dMain) / 0.025f);
                    bool isRim = dMain >= (mainRadius - 0.055f);
                    Color plateCol = isRim ? new Color(0.84f, 0.88f, 0.94f) : Color.white;
                    finalCol = Color.Lerp(finalCol, new Color(plateCol.r, plateCol.g, plateCol.b, 1f), edgeA);
                }

                Vector2 bp = (p - mainCenter) * 0.85f;
                float bx = bp.x * 0.8829f + bp.y * 0.4695f;
                float by = -bp.x * 0.4695f + bp.y * 0.8829f;

                float dGlass = Vector2.Distance(new Vector2(bx, by), new Vector2(0f, 0.10f));
                bool inNeck = (by >= -0.18f && by <= 0.05f && Mathf.Abs(bx) <= Mathf.Lerp(0.14f, 0.25f, (by + 0.18f) / 0.23f));
                if (dGlass <= 0.26f || inNeck)
                {
                    Color bulbCol = Color.Lerp(new Color(0.98f, 0.62f, 0.02f), new Color(1.0f, 0.88f, 0.22f), Mathf.Clamp01((by + 0.15f) / 0.50f));
                    float highlightDist = Vector2.Distance(new Vector2(bx, by), new Vector2(-0.09f, 0.17f));
                    if (highlightDist < 0.08f)
                        bulbCol = Color.Lerp(bulbCol, Color.white, Mathf.Clamp01((0.08f - highlightDist) / 0.04f) * 0.8f);
                    finalCol = bulbCol;
                }

                if (by >= -0.32f && by < -0.17f && Mathf.Abs(bx) <= 0.13f)
                    finalCol = new Color(0.55f, 0.65f, 0.80f, 1f);
                if (by >= -0.37f && by < -0.32f && Mathf.Abs(bx) <= 0.08f)
                    finalCol = new Color(0.32f, 0.38f, 0.50f, 1f);

                float dBadge = Vector2.Distance(p, badgeCenter);
                if (includeBadge && dBadge <= badgeRadius)
                {
                    float bEdge = Mathf.Clamp01((badgeRadius - dBadge) / 0.025f);
                    finalCol = Color.Lerp(finalCol, new Color(0.14f, 0.44f, 0.88f, 1f), bEdge);
                }

                t.SetPixel(x, y, finalCol);
            }
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
    }

    Sprite CreateVictoryBackdropGradientSprite(int w, int h)
    {
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);

        Color colViolet = new Color(0.486f, 0.227f, 0.929f, 1f); // #7C3AED
        Color colIndigo = new Color(0.310f, 0.275f, 0.898f, 1f); // #4F46E5
        Color colCyan = new Color(0.008f, 0.518f, 0.780f, 1f);   // #0284C7

        for (int y = 0; y < h; y++)
        {
            float vy = 1f - y / (float)Mathf.Max(1, h - 1);
            for (int x = 0; x < w; x++)
            {
                float vx = x / (float)Mathf.Max(1, w - 1);
                float grad = Mathf.Clamp01(vx * 0.42f + vy * 0.58f);
                Color c = grad < 0.48f
                    ? Color.Lerp(colViolet, colIndigo, grad / 0.48f)
                    : Color.Lerp(colIndigo, colCyan, (grad - 0.48f) / 0.52f);
                t.SetPixel(x, y, c);
            }
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
    }

    Sprite CreateRadialSunburstRaysSprite(int size, int rayCount)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);

        float sectorRad = (Mathf.PI * 2f) / Mathf.Max(1, rayCount);
        float halfRayRad = sectorRad * 0.225f;
        float aaRad = 0.015f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                if (r >= 0.98f)
                {
                    t.SetPixel(x, y, Color.clear);
                    continue;
                }

                float angle = Mathf.Atan2(ny, nx);
                if (angle < 0f) angle += Mathf.PI * 2f;
                float inSector = Mathf.Repeat(angle, sectorRad);
                float distFromRay = Mathf.Min(inSector, sectorRad - inSector);
                float rayMask = Mathf.Clamp01(1f - Mathf.Max(0f, distFromRay - halfRayRad) / aaRad);
                float innerFade = Mathf.SmoothStep(0.06f, 0.22f, r);
                float outerFade = 1f - Mathf.SmoothStep(0.28f, 0.96f, r);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, rayMask * innerFade * outerFade));
            }
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    Sprite CreateCircleRingSprite(int size, float innerNorm, float outerNorm, Color col)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);
        float aa = 3f / size;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float outerA = Mathf.Clamp01((outerNorm - r) / aa);
                float innerA = Mathf.Clamp01((r - innerNorm) / aa);
                float a = col.a * outerA * innerA;
                t.SetPixel(x, y, a > 0f ? new Color(col.r, col.g, col.b, a) : Color.clear);
            }
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    Sprite CreateCircleGradientSprite(int size, Color topLeftCol, Color bottomRightCol)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);
        float aa = 3f / size;

        for (int y = 0; y < size; y++)
        {
            float vy = 1f - y / (float)Mathf.Max(1, size - 1);
            for (int x = 0; x < size; x++)
            {
                float vx = x / (float)Mathf.Max(1, size - 1);
                float nx = vx * 2f - 1f;
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float a = Mathf.Clamp01((0.96f - r) / aa);
                if (a <= 0f)
                {
                    t.SetPixel(x, y, Color.clear);
                    continue;
                }
                Color c = Color.Lerp(topLeftCol, bottomRightCol, (vx + vy) * 0.5f);
                c.a = a;
                t.SetPixel(x, y, c);
            }
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    static float DistPointToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        if (lenSq <= 0.00001f) return Vector2.Distance(p, a);
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
        return Vector2.Distance(p, a + ab * t);
    }

    static float SignedDistanceToPolygon(Vector2 p, Vector2[] poly)
    {
        bool inside = false;
        float minDist = float.MaxValue;
        int n = poly.Length;
        for (int i = 0, j = n - 1; i < n; j = i++)
        {
            Vector2 a = poly[i];
            Vector2 b = poly[j];
            minDist = Mathf.Min(minDist, DistPointToSegment(p, a, b));
            if (((a.y > p.y) != (b.y > p.y)) &&
                (p.x < (b.x - a.x) * (p.y - a.y) / ((b.y - a.y) + 0.000001f) + a.x))
            {
                inside = !inside;
            }
        }
        return inside ? -minDist : minDist;
    }

    Sprite CreateFivePointStarSprite(int size)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);

        Vector2[] verts = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float angle = Mathf.PI * 0.5f + i * (Mathf.PI / 5f);
            float rad = (i % 2 == 0) ? 0.88f : 0.39f;
            verts[i] = new Vector2(Mathf.Cos(angle) * rad, Mathf.Sin(angle) * rad - 0.04f);
        }

        float aa = 3.2f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                float sd = SignedDistanceToPolygon(new Vector2(nx, ny), verts);
                float a = Mathf.Clamp01((0.02f - sd) / aa);
                t.SetPixel(x, y, a > 0f ? new Color(1f, 1f, 1f, a) : Color.clear);
            }
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    Sprite CreateTopRoundedHeaderSprite(int w, int h, float topRadius, Color startCol, Color midCol, Color endCol)
    {
        const int size = 512;
        const float sdfRadius = 88f;
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);
        Color[] pixels = new Color[size * size];

        float half = (size - 1) * 0.5f;
        float boxHalf = Mathf.Max(1f, half - 2f - sdfRadius);

        for (int y = 0; y < size; y++)
        {
            float vy = 1f - y / (float)(size - 1);
            int rowOffset = y * size;
            for (int x = 0; x < size; x++)
            {
                float vx = x / (float)(size - 1);
                float px = Mathf.Abs(x - half) - boxHalf;
                float py = y >= half ? (y - half) - boxHalf : -sdfRadius - 2f;
                float outDist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
                float inDist = Mathf.Min(Mathf.Max(px, py), 0f);
                float alpha = Mathf.Clamp01(0.5f - (outDist + inDist - sdfRadius));
                if (alpha <= 0f)
                {
                    pixels[rowOffset + x] = Color.clear;
                    continue;
                }

                float grad = Mathf.Clamp01(vx * 0.52f + vy * 0.48f);
                Color c = grad < 0.55f
                    ? Color.Lerp(startCol, midCol, grad / 0.55f)
                    : Color.Lerp(midCol, endCol, (grad - 0.55f) / 0.45f);
                c.a = alpha;
                pixels[rowOffset + x] = c;
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        Vector4 border = new Vector4(96f, 8f, 96f, 96f);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 200f, 0, SpriteMeshType.FullRect, border);
    }

    Sprite CreateBrokenHeartSilhouetteSprite(int size)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);

        Vector2[] crack = new Vector2[]
        {
            new Vector2(0.06f, 0.52f),
            new Vector2(-0.10f, 0.18f),
            new Vector2(0.11f, -0.04f),
            new Vector2(-0.08f, -0.34f),
            new Vector2(0.05f, -0.78f)
        };

        float aa = 3.5f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                float hy = ny * 1.15f + 0.16f - Mathf.Sqrt(Mathf.Abs(nx)) * 0.62f;
                float heartDist = Mathf.Sqrt(nx * nx * 0.92f + hy * hy) - 0.72f;
                float heartA = Mathf.Clamp01(-heartDist / aa);

                float crackDist = float.MaxValue;
                for (int i = 0; i < crack.Length - 1; i++)
                    crackDist = Mathf.Min(crackDist, DistPointToSegment(new Vector2(nx, ny), crack[i], crack[i + 1]));
                float crackA = Mathf.Clamp01((crackDist - 0.045f) / aa);

                float a = heartA * crackA;
                t.SetPixel(x, y, a > 0f ? new Color(1f, 1f, 1f, a) : Color.clear);
            }
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    Sprite CreateVignetteSprite(int size)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        ConfigureCrispTexture(t);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)size) * 2f - 1f, ny = (y / (float)size) * 2f - 1f;
                float a = Mathf.Clamp01((Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny)) - 0.70f) / 0.30f);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }
}