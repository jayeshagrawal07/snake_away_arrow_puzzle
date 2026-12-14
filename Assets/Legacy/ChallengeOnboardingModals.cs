using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Standalone UI and PlayerPrefs economy controller for:
/// 1) First-launch "Welcome!" Privacy Policy &amp; Terms screen (before Level 1 / Home),
/// 2) Level 7 "Challenge Mode Unlocked!" modal, and
/// 3) Every-15-levels Free Challenge Milestone modal + single starter / milestone ticket helpers.
/// Kept isolated from GameManager.cs to keep gameplay code untouched and minimal.
/// </summary>
public sealed class ChallengeOnboardingModals : MonoBehaviour
{
    // Empty URL placeholders (ready to fill when store/legal pages are live)
    public const string TERMS_URL = "";
    public const string PRIVACY_POLICY_URL = "";
    public const string PRIVACY_OPTIONS_URL = "";

    public const string PrefAcceptedPrivacyTermsKey = "HasAcceptedPrivacyTerms_v1";
    public const string PrefShownChallengeUnlockKey = "HasShownChallengeUnlockPopup_v1";
    public const string PrefUnlockedChallengeModeKey = "HasUnlockedChallengeMode_v1";
    public const string PrefStarterFreeEntriesKey = "StarterFreeChallengeEntry";
    public const string PrefLastClaimedMilestoneKey = "LastClaimedMilestoneLevel";
    public const string PrefFreeEntryRushKey = "FreeEntry_Rush";
    public const string PrefFreeEntryZeroHeartsKey = "FreeEntry_ZeroHearts";

    public const int DefaultStarterFreeEntries = 1;
    public const int MilestoneIntervalLevels = 15;

    private static readonly Color BackdropDimColor = new Color(0.059f, 0.090f, 0.165f, 0.62f);
    private static readonly Color TitleDarkColor = new Color(0.059f, 0.090f, 0.165f);       // #0F172A
    private static readonly Color BodySlateColor = new Color(0.278f, 0.333f, 0.412f);       // #475569
    private static readonly Color MutedSlateColor = new Color(0.392f, 0.455f, 0.545f);      // #64748B
    private static readonly Color PrimaryBlueColor = new Color(0.145f, 0.388f, 0.922f);     // #2563EB
    private static readonly Color CardOutlineColor = new Color(0.886f, 0.910f, 0.941f);     // #E2E8F0
    private static readonly Color BadgeBgAmberColor = new Color(0.996f, 0.953f, 0.780f);    // #FEF3C7
    private static readonly Color BadgeRingAmberColor = new Color(0.961f, 0.620f, 0.043f);  // #F59E0B
    private static readonly Color GoldEmblemColor = new Color(0.851f, 0.467f, 0.024f);      // #D97706

    private sealed class DisableRelay : MonoBehaviour
    {
        public Action onDisabled;
        private void OnDisable() => onDisabled?.Invoke();
    }

    private sealed class TmpLinkClickRelay : MonoBehaviour, IPointerClickHandler
    {
        public TextMeshProUGUI targetText;
        public Action<string> onLinkClicked;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (targetText == null || eventData == null)
                return;

            int linkIndex = TMP_TextUtilities.FindIntersectingLink(
                targetText, eventData.position, eventData.pressEventCamera);
            if (linkIndex < 0 || linkIndex >= targetText.textInfo.linkCount)
                return;

            string linkId = targetText.textInfo.linkInfo[linkIndex].GetLinkID();
            onLinkClicked?.Invoke(linkId);
        }
    }

    private struct ActionPopupRefs
    {
        public GameObject rootObj;
        public ProStudioModalDialogController dialog;
        public TextMeshProUGUI titleText;
        public TextMeshProUGUI bodyText;
        public ProStudioCapsuleButtonRefs primaryButton;
    }

    private struct ChallengeUnlockModalRefs
    {
        public GameObject rootObj;
        public RectTransform backdropSunburstRect;
        public RectTransform cardWrapperRect;
        public CanvasGroup cardWrapperCanvasGroup;
        public RectTransform contentColumnRect;
        public RectTransform innerSunburstRect;
        public RectTransform crestRect;
        public LayoutElement headlineLayout;
        public LayoutElement subtitleLayout;
        public LayoutElement ticketStripLayout;
        public LayoutElement ctaButtonLayout;
        public RectTransform[] sparkleRects;
        public Image[] sparkleImages;
        public RectTransform ctaShimmerRect;
        public RectTransform confettiContainer;
        public float ctaButtonWidth;
        public float animTime;
        public float entranceElapsed;
        public bool isAnimatingEntrance;
        public int lastLayoutW;
        public int lastLayoutH;
    }

    private Canvas rootCanvas;
    private Sprite roundedRectSprite;
    private Sprite pillSprite;
    private static readonly Color SoftControlShadowColor = new Color(0.010f, 0.040f, 0.160f, 0.26f);

    private Sprite circleSprite;
    private Sprite emblemSprite;
    private Sprite trophyAssetSprite;
    private Sprite capsuleSdfSprite;
    private Sprite roundedCardSdfSprite;
    private TMP_FontAsset uiFont;
    private Action onHapticTap;

    private readonly System.Collections.Generic.List<RectTransform> challengeConfettiRects
        = new System.Collections.Generic.List<RectTransform>();
    private readonly System.Collections.Generic.List<Vector2> challengeConfettiVelocities
        = new System.Collections.Generic.List<Vector2>();
    private readonly System.Collections.Generic.List<float> challengeConfettiSpins
        = new System.Collections.Generic.List<float>();

    private GameObject welcomeScreenObj;
    private RectTransform welcomeSafeAreaRect;
    private RectTransform welcomeAcceptBtnRect;
    private Action onWelcomeAccepted;

    private ChallengeUnlockModalRefs challengeUnlockPopup;
    private ActionPopupRefs milestonePopup;
    private Action onExploreChallengesCallback;
    private Action onChallengeUnlockLaterCallback;
    private Action onMilestonePlayFreeCallback;
    private Action onMilestoneContinueCallback;

    private bool isInitialized;
    private int lastScreenW = -1;
    private int lastScreenH = -1;
    private Rect lastSafeArea;

    public bool IsAnyModalOpen
        => (welcomeScreenObj != null && welcomeScreenObj.activeSelf)
        || (challengeUnlockPopup.rootObj != null && challengeUnlockPopup.rootObj.activeSelf)
        || (milestonePopup.rootObj != null && milestonePopup.rootObj.activeSelf);

    // ── PlayerPrefs Economy & Milestone Helpers ───────────────────────

    public static void ResetOnboardingPrefsForSchemaMigration()
    {
        PlayerPrefs.DeleteKey("ChallengeStarterFreeEntries");
        PlayerPrefs.SetInt(PrefAcceptedPrivacyTermsKey, 0);
        PlayerPrefs.SetInt(PrefShownChallengeUnlockKey, 0);
        PlayerPrefs.SetInt(PrefUnlockedChallengeModeKey, 0);
        PlayerPrefs.SetInt(PrefStarterFreeEntriesKey, DefaultStarterFreeEntries);
        PlayerPrefs.SetInt(PrefLastClaimedMilestoneKey, 0);
        PlayerPrefs.SetInt(PrefFreeEntryRushKey, 0);
        PlayerPrefs.SetInt(PrefFreeEntryZeroHeartsKey, 0);
        PlayerPrefs.Save();
    }

    public static void EnsureChallengeEconomyInitialized()
    {
        if (!PlayerPrefs.HasKey(PrefStarterFreeEntriesKey))
        {
            PlayerPrefs.SetInt(PrefStarterFreeEntriesKey, DefaultStarterFreeEntries);
            PlayerPrefs.Save();
        }
    }

    public static bool HasAcceptedPrivacyTerms()
        => PlayerPrefs.GetInt(PrefAcceptedPrivacyTermsKey, 0) == 1;

    public static void MarkPrivacyTermsAccepted()
    {
        PlayerPrefs.SetInt(PrefAcceptedPrivacyTermsKey, 1);
        PlayerPrefs.Save();
    }

    public static bool HasShownChallengeUnlockPopup()
        => PlayerPrefs.GetInt(PrefShownChallengeUnlockKey, 0) == 1;

    public static void MarkChallengeUnlockPopupShown()
    {
        PlayerPrefs.SetInt(PrefShownChallengeUnlockKey, 1);
        PlayerPrefs.Save();
    }

    public static bool HasUnlockedChallengeMode()
        => PlayerPrefs.GetInt(PrefUnlockedChallengeModeKey, 0) == 1;

    public static void MarkChallengeModeUnlocked()
    {
        PlayerPrefs.SetInt(PrefUnlockedChallengeModeKey, 1);
        PlayerPrefs.Save();
    }

    public static int GetStarterFreeEntriesRemaining()
    {
        EnsureChallengeEconomyInitialized();
        return Mathf.Max(0, PlayerPrefs.GetInt(PrefStarterFreeEntriesKey, DefaultStarterFreeEntries));
    }

    public static bool TryConsumeStarterFreeEntry()
    {
        int remaining = GetStarterFreeEntriesRemaining();
        if (remaining <= 0)
            return false;

        PlayerPrefs.SetInt(PrefStarterFreeEntriesKey, remaining - 1);
        PlayerPrefs.Save();
        return true;
    }

    public static int GetModeFreeEntryTickets(bool isZeroHearts)
    {
        string key = isZeroHearts ? PrefFreeEntryZeroHeartsKey : PrefFreeEntryRushKey;
        return Mathf.Max(0, PlayerPrefs.GetInt(key, 0));
    }

    public static void AddModeFreeEntryTicket(bool isZeroHearts)
    {
        string key = isZeroHearts ? PrefFreeEntryZeroHeartsKey : PrefFreeEntryRushKey;
        int current = Mathf.Max(0, PlayerPrefs.GetInt(key, 0));
        PlayerPrefs.SetInt(key, current + 1);
        PlayerPrefs.Save();
    }

    public static bool TryConsumeModeFreeEntryTicket(bool isZeroHearts)
    {
        string key = isZeroHearts ? PrefFreeEntryZeroHeartsKey : PrefFreeEntryRushKey;
        int current = Mathf.Max(0, PlayerPrefs.GetInt(key, 0));
        if (current <= 0)
            return false;

        PlayerPrefs.SetInt(key, current - 1);
        PlayerPrefs.Save();
        return true;
    }

    public static int GetLastClaimedMilestoneLevel()
        => Mathf.Max(0, PlayerPrefs.GetInt(PrefLastClaimedMilestoneKey, 0));

    public static int GetNextMilestoneLevel()
        => GetLastClaimedMilestoneLevel() + MilestoneIntervalLevels;

    /// <summary>
    /// Strict alternation: odd multiples of 15 (15, 45, 75...) target 1-Minute Rush;
    /// even multiples of 15 (30, 60, 90...) target Zero Hearts.
    /// </summary>
    public static bool IsZeroHeartsMilestoneTarget(int milestoneLevel)
    {
        int milestoneIndex = Mathf.Max(1, milestoneLevel / MilestoneIntervalLevels);
        return (milestoneIndex % 2) == 0;
    }

    public static bool TryAdvanceCompletedMilestone(
        int completedCampaignLevel,
        out int unlockedMilestoneLevel,
        out bool targetIsZeroHearts)
    {
        int nextMilestone = GetNextMilestoneLevel();
        if (completedCampaignLevel < nextMilestone)
        {
            unlockedMilestoneLevel = 0;
            targetIsZeroHearts = false;
            return false;
        }

        targetIsZeroHearts = IsZeroHeartsMilestoneTarget(nextMilestone);
        unlockedMilestoneLevel = nextMilestone;
        AddModeFreeEntryTicket(targetIsZeroHearts);
        PlayerPrefs.SetInt(PrefLastClaimedMilestoneKey, nextMilestone);
        PlayerPrefs.Save();
        return true;
    }

    // ── Lifecycle & Modal Presentation ─────────────────────────────────

    public void Initialize(
        Transform canvasTransform,
        Sprite roundedRectSprite,
        Sprite pillSprite,
        Sprite circleSprite,
        Sprite emblemSprite,
        TMP_FontAsset font,
        Action hapticCallback,
        Sprite challengeTrophySprite = null)
    {
        if (canvasTransform == null)
            return;

        rootCanvas = canvasTransform.GetComponent<Canvas>();
        this.roundedRectSprite = roundedRectSprite;
        this.pillSprite = pillSprite;
        this.circleSprite = circleSprite;
        this.emblemSprite = emblemSprite;
        this.trophyAssetSprite = challengeTrophySprite;
        uiFont = font != null ? font : TMP_Settings.defaultFontAsset;
        onHapticTap = hapticCallback;
        if (capsuleSdfSprite == null) capsuleSdfSprite = ProStudioModalTheme.CapsuleSprite;
        if (roundedCardSdfSprite == null) roundedCardSdfSprite = ProStudioModalTheme.CardMaskSprite;

        EnsureChallengeEconomyInitialized();

        if (!isInitialized)
        {
            BuildWelcomePrivacyScreen(canvasTransform);
            challengeUnlockPopup = BuildChallengeUnlockPopup(
                canvasTransform,
                HandleExploreChallengesClicked,
                HandleChallengeUnlockLaterClicked);

            milestonePopup = BuildActionPopup(
                canvasTransform,
                "ChallengeMilestoneModal",
                "Congratulations!",
                "You completed Level 15 and unlocked a FREE 1-Minute Rush entry!",
                "Play Free Now",
                "Continue",
                HandleMilestonePlayFreeClicked,
                HandleMilestoneContinueClicked);

            isInitialized = true;
        }
    }

    public void ShowWelcomePrivacyScreen(Action onAccepted)
    {
        if (!isInitialized || welcomeScreenObj == null)
            return;

        onWelcomeAccepted = onAccepted;
        welcomeScreenObj.SetActive(true);
        welcomeScreenObj.transform.SetAsLastSibling();
        UpdateWelcomeSafeAreaLayout(true);
    }

    public void ShowChallengeUnlockedPopup(Action onExploreChallenges, Action onLater)
    {
        if (!isInitialized || challengeUnlockPopup.rootObj == null)
            return;

        onExploreChallengesCallback = onExploreChallenges;
        onChallengeUnlockLaterCallback = onLater;
        challengeUnlockPopup.animTime = 0f;
        challengeUnlockPopup.entranceElapsed = 0f;
        challengeUnlockPopup.isAnimatingEntrance = true;
        if (challengeUnlockPopup.cardWrapperCanvasGroup != null)
            challengeUnlockPopup.cardWrapperCanvasGroup.alpha = 0f;
        if (challengeUnlockPopup.cardWrapperRect != null)
        {
            challengeUnlockPopup.cardWrapperRect.localScale = Vector3.one * 0.86f;
            challengeUnlockPopup.cardWrapperRect.anchoredPosition = new Vector2(0f, 22f);
        }
        challengeUnlockPopup.rootObj.SetActive(true);
        challengeUnlockPopup.rootObj.transform.SetAsLastSibling();
        UpdateChallengeUnlockLayout(true);
        SpawnChallengeConfetti(54);
    }

    public void ShowMilestoneUnlockedPopup(
        int milestoneLevel,
        string modeLabel,
        Action onPlayFreeNow,
        Action onContinue)
    {
        if (!isInitialized || milestonePopup.rootObj == null)
            return;

        onMilestonePlayFreeCallback = onPlayFreeNow;
        onMilestoneContinueCallback = onContinue;

        if (milestonePopup.titleText != null)
            milestonePopup.titleText.text = "Congratulations!";
        if (milestonePopup.bodyText != null)
            milestonePopup.bodyText.text = $"You completed Level {milestoneLevel} and unlocked a FREE {modeLabel} entry!";

        if (milestonePopup.dialog != null)
            milestonePopup.dialog.Open();
        else
        {
            milestonePopup.rootObj.SetActive(true);
            milestonePopup.rootObj.transform.SetAsLastSibling();
        }
    }

    public void HideAllModals()
    {
        ClearChallengeConfetti();
        if (welcomeScreenObj != null) welcomeScreenObj.SetActive(false);
        if (challengeUnlockPopup.rootObj != null) challengeUnlockPopup.rootObj.SetActive(false);
        if (milestonePopup.dialog != null) milestonePopup.dialog.Close();
        else if (milestonePopup.rootObj != null) milestonePopup.rootObj.SetActive(false);
    }

    private void LateUpdate()
    {
        if (welcomeScreenObj != null && welcomeScreenObj.activeSelf)
            UpdateWelcomeSafeAreaLayout(false);

        if (challengeUnlockPopup.rootObj != null && challengeUnlockPopup.rootObj.activeSelf)
        {
            UpdateChallengeUnlockLayout(false);
            TickChallengeUnlockAnimations(Time.unscaledDeltaTime);
        }
    }

    // ── Builders ───────────────────────────────────────────────────────

    private void BuildWelcomePrivacyScreen(Transform canvasTransform)
    {
        Transform existing = canvasTransform.Find("WelcomePrivacyTermsScreen");
        if (existing != null)
            Destroy(existing.gameObject);

        welcomeScreenObj = new GameObject(
            "WelcomePrivacyTermsScreen", typeof(RectTransform), typeof(Image));
        welcomeScreenObj.transform.SetParent(canvasTransform, false);

        Image bg = welcomeScreenObj.GetComponent<Image>();
        bg.color = Color.white;
        bg.raycastTarget = true;

        RectTransform rootRt = welcomeScreenObj.GetComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        GameObject safeAreaObj = new GameObject("WelcomeSafeArea", typeof(RectTransform));
        safeAreaObj.transform.SetParent(welcomeScreenObj.transform, false);
        welcomeSafeAreaRect = safeAreaObj.GetComponent<RectTransform>();
        welcomeSafeAreaRect.anchorMin = Vector2.zero;
        welcomeSafeAreaRect.anchorMax = Vector2.one;
        welcomeSafeAreaRect.offsetMin = Vector2.zero;
        welcomeSafeAreaRect.offsetMax = Vector2.zero;

        // Centered message block slightly above vertical middle
        GameObject centerGroup = new GameObject("CenterContent", typeof(RectTransform));
        centerGroup.transform.SetParent(welcomeSafeAreaRect, false);
        RectTransform centerRt = centerGroup.GetComponent<RectTransform>();
        centerRt.anchorMin = new Vector2(0.5f, 0.54f);
        centerRt.anchorMax = new Vector2(0.5f, 0.54f);
        centerRt.pivot = new Vector2(0.5f, 0.5f);
        centerRt.anchoredPosition = Vector2.zero;
        centerRt.sizeDelta = new Vector2(900f, 540f);

        GameObject titleObj = new GameObject("WelcomeTitle", typeof(RectTransform));
        titleObj.transform.SetParent(centerGroup.transform, false);
        TextMeshProUGUI titleTmp = titleObj.AddComponent<TextMeshProUGUI>();
        ApplyTextStyle(titleTmp, "Welcome!", 58f, FontStyles.Bold, TitleDarkColor, TextAlignmentOptions.Center);
        RectTransform titleRt = titleTmp.rectTransform;
        titleRt.anchorMin = new Vector2(0.5f, 1f);
        titleRt.anchorMax = new Vector2(0.5f, 1f);
        titleRt.pivot = new Vector2(0.5f, 1f);
        titleRt.anchoredPosition = new Vector2(0f, -10f);
        titleRt.sizeDelta = new Vector2(880f, 82f);

        GameObject bodyObj = new GameObject("PrivacyBodyText", typeof(RectTransform));
        bodyObj.transform.SetParent(centerGroup.transform, false);
        TextMeshProUGUI bodyTmp = bodyObj.AddComponent<TextMeshProUGUI>();
        bodyTmp.text =
            "Please read and accept our <link=\"terms\"><color=#3B82F6>Terms</color></link> and " +
            "<link=\"privacy\"><color=#3B82F6>Privacy Policy</color></link> which set out the terms of use of our app " +
            "and explain how we collect, use and process your information, the privacy rights available to you and " +
            "instructions on how you can exercise such privacy rights, otherwise " +
            "<link=\"options\"><color=#3B82F6>see the options</color></link> available to you.";
        ApplyTextStyle(bodyTmp, bodyTmp.text, 32f, FontStyles.Normal, BodySlateColor, TextAlignmentOptions.Top);
        bodyTmp.textWrappingMode = TextWrappingModes.Normal;
        bodyTmp.lineSpacing = 12f;
        bodyTmp.raycastTarget = true;

        RectTransform bodyRt = bodyTmp.rectTransform;
        bodyRt.anchorMin = new Vector2(0.5f, 1f);
        bodyRt.anchorMax = new Vector2(0.5f, 1f);
        bodyRt.pivot = new Vector2(0.5f, 1f);
        bodyRt.anchoredPosition = new Vector2(0f, -124f);
        bodyRt.sizeDelta = new Vector2(880f, 380f);

        TmpLinkClickRelay linkRelay = bodyObj.AddComponent<TmpLinkClickRelay>();
        linkRelay.targetText = bodyTmp;
        linkRelay.onLinkClicked = HandleWelcomeLinkClicked;

        // Wide vibrant blue Accept pill at bottom
        GameObject acceptObj = new GameObject(
            "AcceptButton", typeof(RectTransform), typeof(Button), typeof(Image));
        acceptObj.transform.SetParent(welcomeSafeAreaRect, false);
        Image acceptHitImg = acceptObj.GetComponent<Image>();
        ApplyPillStyle(acceptHitImg, 120f);
        acceptHitImg.color = Color.clear;
        acceptHitImg.raycastTarget = true;

        welcomeAcceptBtnRect = acceptObj.GetComponent<RectTransform>();
        welcomeAcceptBtnRect.anchorMin = new Vector2(0.5f, 0f);
        welcomeAcceptBtnRect.anchorMax = new Vector2(0.5f, 0f);
        welcomeAcceptBtnRect.pivot = new Vector2(0.5f, 0f);
        welcomeAcceptBtnRect.anchoredPosition = new Vector2(0f, 72f);
        welcomeAcceptBtnRect.sizeDelta = new Vector2(860f, 120f);

        GameObject acceptShadowObj = new GameObject(
            "AcceptSoftShadow", typeof(RectTransform), typeof(Image));
        acceptShadowObj.transform.SetParent(acceptObj.transform, false);
        Image acceptShadowImg = acceptShadowObj.GetComponent<Image>();
        ProStudioModalTheme.ApplySoftCapsuleShadowSlice(acceptShadowImg, 120f * 2.0f);
        acceptShadowImg.color = SoftControlShadowColor;
        acceptShadowImg.raycastTarget = false;
        RectTransform acceptShadowRt = acceptShadowObj.GetComponent<RectTransform>();
        acceptShadowRt.anchorMin = Vector2.zero;
        acceptShadowRt.anchorMax = Vector2.one;
        acceptShadowRt.offsetMin = new Vector2(-60f, -68f);
        acceptShadowRt.offsetMax = new Vector2(60f, 52f);

        GameObject acceptBgObj = new GameObject(
            "AcceptBg", typeof(RectTransform), typeof(Image));
        acceptBgObj.transform.SetParent(acceptObj.transform, false);
        Image acceptImg = acceptBgObj.GetComponent<Image>();
        ApplyPillStyle(acceptImg, 120f);
        acceptImg.color = PrimaryBlueColor;
        acceptImg.raycastTarget = false;
        RectTransform acceptBgRt = acceptBgObj.GetComponent<RectTransform>();
        acceptBgRt.anchorMin = Vector2.zero;
        acceptBgRt.anchorMax = Vector2.one;
        acceptBgRt.offsetMin = Vector2.zero;
        acceptBgRt.offsetMax = Vector2.zero;
        acceptObj.GetComponent<Button>().targetGraphic = acceptImg;

        GameObject acceptLblObj = new GameObject("AcceptLabel", typeof(RectTransform));
        acceptLblObj.transform.SetParent(acceptObj.transform, false);
        TextMeshProUGUI acceptTmp = acceptLblObj.AddComponent<TextMeshProUGUI>();
        ApplyTextStyle(acceptTmp, "Accept", 36f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        acceptTmp.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform acceptLblRt = acceptTmp.rectTransform;
        acceptLblRt.anchorMin = Vector2.zero;
        acceptLblRt.anchorMax = Vector2.one;
        acceptLblRt.offsetMin = Vector2.zero;
        acceptLblRt.offsetMax = Vector2.zero;

        acceptObj.GetComponent<Button>().onClick.AddListener(HandleAcceptClicked);
        welcomeScreenObj.SetActive(false);
    }

    // ── Redesigned Level 7 "Challenge Mode Unlocked!" Popup ────────────

    private ChallengeUnlockModalRefs BuildChallengeUnlockPopup(
        Transform canvasTransform,
        Action onExploreChallenges,
        Action onDismiss)
    {
        const string rootName = "ChallengeUnlockModal";
        Transform existing = canvasTransform.Find(rootName);
        if (existing != null)
            Destroy(existing.gameObject);

        // Procedurally generated crisp Unity sprites (no Unicode emojis)
        Sprite cardMaskSprite = roundedCardSdfSprite;
        Sprite cardWhiteRimSprite = CreateSdfRoundedCardOutlineSprite(78f, 3.2f);
        Sprite cardGradientSprite = CreateVerticalThreeStopGradientSprite(
            16, 256,
            new Color(0.055f, 0.647f, 0.914f), // #0EA5E9
            new Color(0.145f, 0.388f, 0.922f), // #2563EB
            new Color(0.118f, 0.227f, 0.541f)); // #1E3A8A
        Sprite topGlossSprite = CreateVerticalTwoStopGradientSprite(
            8, 64,
            new Color(1f, 1f, 1f, 0.16f),
            new Color(1f, 1f, 1f, 0f));
        Sprite centerGlowSprite = CreateRadialSoftGlowSprite(256);

        Sprite crestMaskSprite = roundedCardSdfSprite;
        Sprite crestWhiteRimSprite = CreateSdfRoundedCardOutlineSprite(62f, 5.5f);
        Sprite crestGradientSprite = CreateDiagonalThreeStopGradientSprite(
            128, 128,
            new Color(0.220f, 0.741f, 0.973f), // #38BDF8
            new Color(0.145f, 0.388f, 0.922f), // #2563EB
            new Color(0.114f, 0.306f, 0.847f)); // #1D4ED8
        Sprite crestGlossSprite = CreateVerticalTwoStopGradientSprite(
            8, 64,
            new Color(1f, 1f, 1f, 0.40f),
            new Color(1f, 1f, 1f, 0f));
        Sprite trophySprite = trophyAssetSprite != null
            ? trophyAssetSprite
            : CreateGoldenTrophySprite(256);
        Sprite emeraldCircleSprite = CreateDiagonalCircleGradientSprite(
            256,
            new Color(0.063f, 0.725f, 0.506f), // #10B981
            new Color(0.020f, 0.588f, 0.412f)); // #059669
        Sprite circleRingSprite = ProStudioModalTheme.BadgeWhiteRingSprite;
        Sprite unlockedPadlockSprite = CreateUnlockedPadlockSprite(128);

        Sprite sparkleSprite = CreateFourPointSparkleSprite(128);
        Sprite closeXSprite = CreateCloseXSprite(128);
        Sprite badgeClockSprite = CreateClockGlyphSprite(128);
        Sprite badgeShieldCheckSprite = CreateShieldCheckGlyphSprite(128);
        Sprite badgeCalendarStarSprite = CreateCalendarStarGlyphSprite(128);
        Sprite ticketSprite = CreateTicketGlyphSprite(128);
        Sprite arrowRightSprite = CreateArrowRightSprite(128);

        Sprite statusPillOutlineSprite = CreateSdfCapsuleOutlineSprite(54f, 2.5f);
        Sprite ticketOutlineSprite = CreateSdfRoundedCardOutlineSprite(40f, 2.2f);
        Sprite goldCtaGradientSprite = CreateVerticalThreeStopGradientSprite(
            16, 128,
            new Color(0.996f, 0.941f, 0.541f), // #FEF08A
            new Color(0.980f, 0.800f, 0.082f), // #FACC15
            new Color(0.961f, 0.620f, 0.043f)); // #F59E0B
        Sprite ctaShimmerSprite = CreateHorizontalShimmerSprite(128, 32);

        // 1. Full-screen dimmed navy backdrop (#071024 at ~68% alpha)
        GameObject rootObj = new GameObject(rootName, typeof(RectTransform), typeof(Image));
        rootObj.transform.SetParent(canvasTransform, false);
        Image backdropImg = rootObj.GetComponent<Image>();
        backdropImg.color = new Color(0.027f, 0.063f, 0.141f, 0.68f); // #071024
        backdropImg.raycastTarget = true;
        RectTransform rootRt = rootObj.GetComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        DisableRelay relay = rootObj.AddComponent<DisableRelay>();
        relay.onDisabled = ClearChallengeConfetti;

        // Rotating soft sky-blue mipmapped sunburst glow centered behind popup
        GameObject backdropSunburstObj = new GameObject(
            "BackdropSunburst", typeof(RectTransform), typeof(Image));
        backdropSunburstObj.transform.SetParent(rootObj.transform, false);
        Image backdropSunburstImg = backdropSunburstObj.GetComponent<Image>();
        backdropSunburstImg.sprite = ProStudioModalTheme.ChallengeBackdropSunburstSprite;
        backdropSunburstImg.color = new Color(0.220f, 0.741f, 0.973f, 0.30f); // #38BDF8
        backdropSunburstImg.preserveAspect = true;
        backdropSunburstImg.raycastTarget = false;
        RectTransform backdropSunburstRt = backdropSunburstObj.GetComponent<RectTransform>();
        backdropSunburstRt.anchorMin = new Vector2(0.5f, 0.52f);
        backdropSunburstRt.anchorMax = new Vector2(0.5f, 0.52f);
        backdropSunburstRt.pivot = new Vector2(0.5f, 0.5f);
        backdropSunburstRt.anchoredPosition = Vector2.zero;
        backdropSunburstRt.sizeDelta = new Vector2(1820f, 1820f);

        // 2. Outer card wrapper (hosts entrance scale/alpha + protruding trophy crest above clipped card)
        GameObject wrapperObj = new GameObject(
            "UnlockCardWrapper", typeof(RectTransform), typeof(CanvasGroup));
        wrapperObj.transform.SetParent(rootObj.transform, false);
        RectTransform wrapperRt = wrapperObj.GetComponent<RectTransform>();
        wrapperRt.anchorMin = new Vector2(0.5f, 0.5f);
        wrapperRt.anchorMax = new Vector2(0.5f, 0.5f);
        wrapperRt.pivot = new Vector2(0.5f, 0.5f);
        wrapperRt.anchoredPosition = Vector2.zero;
        wrapperRt.sizeDelta = new Vector2(840f, 1060f);
        CanvasGroup wrapperCg = wrapperObj.GetComponent<CanvasGroup>();
        wrapperCg.alpha = 1f;

        // 3. Soft blurred drop shadow behind card (kept separate from Mask to avoid stencil distortion)
        GameObject cardShadowObj = new GameObject("CardShadowDrop", typeof(RectTransform), typeof(Image));
        cardShadowObj.transform.SetParent(wrapperObj.transform, false);
        Image cardShadowImg = cardShadowObj.GetComponent<Image>();
        ProStudioModalTheme.ApplySoftRoundedShadowSlice(cardShadowImg, 78f);
        cardShadowImg.color = ProStudioModalTheme.CardShadowColor;
        cardShadowImg.raycastTarget = false;
        RectTransform cardShadowRt = cardShadowObj.GetComponent<RectTransform>();
        cardShadowRt.anchorMin = Vector2.zero;
        cardShadowRt.anchorMax = Vector2.one;
        cardShadowRt.offsetMin = new Vector2(-70f, -84f);
        cardShadowRt.offsetMax = new Vector2(70f, 56f);

        // Clipped Blue Sunburst Card Surface
        GameObject cardBodyObj = new GameObject(
            "UnlockCardBody", typeof(RectTransform), typeof(Image), typeof(Mask));
        cardBodyObj.transform.SetParent(wrapperObj.transform, false);
        RectTransform cardBodyRt = cardBodyObj.GetComponent<RectTransform>();
        cardBodyRt.anchorMin = Vector2.zero;
        cardBodyRt.anchorMax = Vector2.one;
        cardBodyRt.offsetMin = Vector2.zero;
        cardBodyRt.offsetMax = Vector2.zero;

        Image cardMaskImg = cardBodyObj.GetComponent<Image>();
        ApplyRoundedCornerSlice(cardMaskImg, cardMaskSprite, 78f);
        cardMaskImg.color = new Color(0.145f, 0.388f, 0.922f, 1f); // #2563EB edge anti-fringe base
        cardMaskImg.raycastTarget = true;

        Mask cardMask = cardBodyObj.GetComponent<Mask>();
        cardMask.showMaskGraphic = true;

        // Vertical gradient background (#0EA5E9 -> #2563EB -> #1E3A8A)
        GameObject gradBgObj = new GameObject("CardGradientBg", typeof(RectTransform), typeof(Image));
        gradBgObj.transform.SetParent(cardBodyObj.transform, false);
        Image gradBgImg = gradBgObj.GetComponent<Image>();
        gradBgImg.sprite = cardGradientSprite;
        gradBgImg.type = Image.Type.Simple;
        gradBgImg.preserveAspect = false;
        gradBgImg.raycastTarget = false;
        RectTransform gradBgRt = gradBgObj.GetComponent<RectTransform>();
        gradBgRt.anchorMin = Vector2.zero;
        gradBgRt.anchorMax = Vector2.one;
        gradBgRt.offsetMin = Vector2.zero;
        gradBgRt.offsetMax = Vector2.zero;

        // Rotating inner white mipmapped radial sunburst clipped inside card bounds
        GameObject innerSunburstObj = new GameObject(
            "InnerCardSunburst", typeof(RectTransform), typeof(Image));
        innerSunburstObj.transform.SetParent(cardBodyObj.transform, false);
        Image innerSunburstImg = innerSunburstObj.GetComponent<Image>();
        innerSunburstImg.sprite = ProStudioModalTheme.ChallengeInnerSunburstSprite;
        innerSunburstImg.color = new Color(0.88f, 0.96f, 1.00f, 0.11f);
        innerSunburstImg.preserveAspect = true;
        innerSunburstImg.raycastTarget = false;
        RectTransform innerSunburstRt = innerSunburstObj.GetComponent<RectTransform>();
        innerSunburstRt.anchorMin = new Vector2(0.5f, 0.68f);
        innerSunburstRt.anchorMax = new Vector2(0.5f, 0.68f);
        innerSunburstRt.pivot = new Vector2(0.5f, 0.5f);
        innerSunburstRt.anchoredPosition = Vector2.zero;
        innerSunburstRt.sizeDelta = new Vector2(1580f, 1580f);

        // Subtle radial center luminance behind title
        GameObject centerGlowObj = new GameObject("CenterLuminance", typeof(RectTransform), typeof(Image));
        centerGlowObj.transform.SetParent(cardBodyObj.transform, false);
        Image centerGlowImg = centerGlowObj.GetComponent<Image>();
        centerGlowImg.sprite = centerGlowSprite;
        centerGlowImg.color = new Color(0.490f, 0.827f, 0.988f, 0.25f); // sky-300/25
        centerGlowImg.preserveAspect = true;
        centerGlowImg.raycastTarget = false;
        RectTransform centerGlowRt = centerGlowObj.GetComponent<RectTransform>();
        centerGlowRt.anchorMin = new Vector2(0.5f, 1f);
        centerGlowRt.anchorMax = new Vector2(0.5f, 1f);
        centerGlowRt.pivot = new Vector2(0.5f, 0.5f);
        centerGlowRt.anchoredPosition = new Vector2(0f, -240f);
        centerGlowRt.sizeDelta = new Vector2(620f, 620f);

        // Subtle top gloss highlight inside card
        GameObject topGlossObj = new GameObject("TopGlossHighlight", typeof(RectTransform), typeof(Image));
        topGlossObj.transform.SetParent(cardBodyObj.transform, false);
        Image topGlossImg = topGlossObj.GetComponent<Image>();
        topGlossImg.sprite = topGlossSprite;
        topGlossImg.type = Image.Type.Simple;
        topGlossImg.preserveAspect = false;
        topGlossImg.raycastTarget = false;
        RectTransform topGlossRt = topGlossObj.GetComponent<RectTransform>();
        topGlossRt.anchorMin = new Vector2(0f, 1f);
        topGlossRt.anchorMax = new Vector2(1f, 1f);
        topGlossRt.pivot = new Vector2(0.5f, 1f);
        topGlossRt.anchoredPosition = Vector2.zero;
        topGlossRt.sizeDelta = new Vector2(0f, 150f);

        // Decorative procedural sparkles
        RectTransform[] sparkleRects = new RectTransform[3];
        Image[] sparkleImages = new Image[3];
        CreateSparkleAccent(
            cardBodyObj.transform, "SparkleTopLeft", sparkleSprite,
            new Vector2(0f, 1f), new Vector2(66f, -64f), 34f,
            new Color(0.988f, 0.827f, 0.302f, 0.95f),
            out sparkleRects[0], out sparkleImages[0]);
        CreateSparkleAccent(
            cardBodyObj.transform, "SparkleUpperLeft", sparkleSprite,
            new Vector2(0f, 1f), new Vector2(108f, -138f), 24f,
            new Color(0.729f, 0.902f, 0.992f, 0.80f),
            out sparkleRects[1], out sparkleImages[1]);
        CreateSparkleAccent(
            cardBodyObj.transform, "SparkleTopRight", sparkleSprite,
            new Vector2(1f, 1f), new Vector2(-132f, -104f), 28f,
            new Color(0.992f, 0.902f, 0.541f, 0.92f),
            out sparkleRects[2], out sparkleImages[2]);

        // 4. Vertical Content Column (clean spacing, zero overlap)
        GameObject contentObj = new GameObject(
            "UnlockContentColumn",
            typeof(RectTransform),
            typeof(VerticalLayoutGroup),
            typeof(ContentSizeFitter));
        contentObj.transform.SetParent(cardBodyObj.transform, false);
        RectTransform contentRt = contentObj.GetComponent<RectTransform>();
        contentRt.anchorMin = new Vector2(0f, 1f);
        contentRt.anchorMax = new Vector2(1f, 1f);
        contentRt.pivot = new Vector2(0.5f, 1f);
        contentRt.anchoredPosition = Vector2.zero;
        contentRt.sizeDelta = new Vector2(0f, 1060f);

        VerticalLayoutGroup colLayout = contentObj.GetComponent<VerticalLayoutGroup>();
        colLayout.padding = new RectOffset(48, 48, 154, 46);
        colLayout.spacing = 0f;
        colLayout.childAlignment = TextAnchor.UpperCenter;
        colLayout.childControlWidth = true;
        colLayout.childControlHeight = true;
        colLayout.childForceExpandWidth = false;
        colLayout.childForceExpandHeight = false;

        ContentSizeFitter colFitter = contentObj.GetComponent<ContentSizeFitter>();
        colFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        colFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // 4.1 Micro Status Pill ("NEW MODE UNLOCKED")
        const float statusPillH = 54f;
        GameObject statusPillObj = new GameObject(
            "StatusPill",
            typeof(RectTransform),
            typeof(Image),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement));
        statusPillObj.transform.SetParent(contentObj.transform, false);
        Image statusBg = statusPillObj.GetComponent<Image>();
        ApplyCapsuleSlice(statusBg, capsuleSdfSprite, statusPillH);
        statusBg.color = new Color(1f, 1f, 1f, 0.15f);
        statusBg.raycastTarget = false;

        GameObject statusOutlineObj = new GameObject(
            "StatusOutline", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        statusOutlineObj.transform.SetParent(statusPillObj.transform, false);
        Image statusOutlineImg = statusOutlineObj.GetComponent<Image>();
        ApplyCapsuleOutlineSlice(statusOutlineImg, statusPillOutlineSprite, statusPillH);
        statusOutlineImg.color = new Color(1f, 1f, 1f, 0.30f);
        statusOutlineImg.raycastTarget = false;
        statusOutlineObj.GetComponent<LayoutElement>().ignoreLayout = true;
        RectTransform statusOutlineRt = statusOutlineObj.GetComponent<RectTransform>();
        statusOutlineRt.anchorMin = Vector2.zero;
        statusOutlineRt.anchorMax = Vector2.one;
        statusOutlineRt.offsetMin = Vector2.zero;
        statusOutlineRt.offsetMax = Vector2.zero;

        HorizontalLayoutGroup statusLayout = statusPillObj.GetComponent<HorizontalLayoutGroup>();
        statusLayout.padding = new RectOffset(28, 28, 10, 10);
        statusLayout.spacing = 10f;
        statusLayout.childAlignment = TextAnchor.MiddleCenter;
        statusLayout.childControlWidth = true;
        statusLayout.childControlHeight = true;
        statusLayout.childForceExpandWidth = false;
        statusLayout.childForceExpandHeight = false;

        LayoutElement statusLe = statusPillObj.GetComponent<LayoutElement>();
        statusLe.preferredHeight = statusPillH;

        GameObject statusIconObj = new GameObject(
            "StatusSparkleIcon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        statusIconObj.transform.SetParent(statusPillObj.transform, false);
        Image statusIconImg = statusIconObj.GetComponent<Image>();
        statusIconImg.sprite = sparkleSprite;
        statusIconImg.color = new Color(0.988f, 0.827f, 0.302f); // #FCD34D
        statusIconImg.preserveAspect = true;
        statusIconImg.raycastTarget = false;
        LayoutElement statusIconLe = statusIconObj.GetComponent<LayoutElement>();
        statusIconLe.preferredWidth = 24f;
        statusIconLe.preferredHeight = 24f;

        GameObject statusTxtObj = new GameObject("StatusLabel", typeof(RectTransform));
        statusTxtObj.transform.SetParent(statusPillObj.transform, false);
        TextMeshProUGUI statusTmp = statusTxtObj.AddComponent<TextMeshProUGUI>();
        ApplyTextStyle(
            statusTmp, "NEW MODE UNLOCKED", 22f, FontStyles.Bold,
            new Color(0.992f, 0.902f, 0.541f), TextAlignmentOptions.Center); // #FDE68A
        statusTmp.characterSpacing = 3.2f;
        statusTmp.textWrappingMode = TextWrappingModes.NoWrap;

        AddVerticalSpacer(contentObj.transform, 24f);

        // 4.2 Main Headline ("Challenge Mode Unlocked!") — wraps cleanly onto 2 lines matching HTML card proportions
        GameObject headlineObj = new GameObject(
            "HeadlineText", typeof(RectTransform), typeof(LayoutElement), typeof(Shadow));
        headlineObj.transform.SetParent(contentObj.transform, false);
        TextMeshProUGUI headlineTmp = headlineObj.AddComponent<TextMeshProUGUI>();
        ApplyTextStyle(
            headlineTmp, "Challenge Mode\nUnlocked!", 54f, FontStyles.Bold,
            Color.white, TextAlignmentOptions.Center);
        headlineTmp.textWrappingMode = TextWrappingModes.Normal;
        headlineTmp.lineSpacing = -4f;
        Shadow headlineShadow = headlineObj.GetComponent<Shadow>();
        headlineShadow.effectColor = new Color(0.020f, 0.059f, 0.173f, 0.22f);
        headlineShadow.effectDistance = new Vector2(0f, -3f);
        LayoutElement headlineLe = headlineObj.GetComponent<LayoutElement>();
        headlineLe.preferredWidth = 744f;
        headlineLe.preferredHeight = 122f;

        AddVerticalSpacer(contentObj.transform, 14f);

        // 4.3 Subtitle ("Test your skills in 3 exciting new modes:")
        GameObject subObj = new GameObject(
            "SubtitleText", typeof(RectTransform), typeof(LayoutElement));
        subObj.transform.SetParent(contentObj.transform, false);
        TextMeshProUGUI subTmp = subObj.AddComponent<TextMeshProUGUI>();
        ApplyTextStyle(
            subTmp, "Test your skills in 3 exciting new modes:", 29f, FontStyles.Normal,
            new Color(0.878f, 0.949f, 0.996f, 0.95f), TextAlignmentOptions.Center);
        subTmp.textWrappingMode = TextWrappingModes.Normal;
        LayoutElement subLe = subObj.GetComponent<LayoutElement>();
        subLe.preferredWidth = 700f;
        subLe.preferredHeight = 74f;

        AddVerticalSpacer(contentObj.transform, 28f);

        // 4.4 Three Crisp White Mode Preview Pills (2 centered rows matching HTML wrap)
        GameObject modePillsGroup = new GameObject(
            "ModePreviewPills",
            typeof(RectTransform),
            typeof(VerticalLayoutGroup));
        modePillsGroup.transform.SetParent(contentObj.transform, false);
        VerticalLayoutGroup pillsVlg = modePillsGroup.GetComponent<VerticalLayoutGroup>();
        pillsVlg.spacing = 16f;
        pillsVlg.childAlignment = TextAnchor.UpperCenter;
        pillsVlg.childControlWidth = true;
        pillsVlg.childControlHeight = true;
        pillsVlg.childForceExpandWidth = false;
        pillsVlg.childForceExpandHeight = false;

        GameObject pillsRow1 = new GameObject(
            "ModePillsRow1",
            typeof(RectTransform),
            typeof(HorizontalLayoutGroup));
        pillsRow1.transform.SetParent(modePillsGroup.transform, false);
        HorizontalLayoutGroup row1Layout = pillsRow1.GetComponent<HorizontalLayoutGroup>();
        row1Layout.spacing = 16f;
        row1Layout.childAlignment = TextAnchor.MiddleCenter;
        row1Layout.childControlWidth = true;
        row1Layout.childControlHeight = true;
        row1Layout.childForceExpandWidth = false;
        row1Layout.childForceExpandHeight = false;

        CreateModePreviewPill(
            pillsRow1.transform,
            "RushModePill",
            "1-Minute Rush",
            new Color(0.114f, 0.306f, 0.847f), // #1D4ED8
            new Color(0.220f, 0.741f, 0.973f), // #38BDF8
            new Color(0.145f, 0.388f, 0.922f), // #2563EB
            badgeClockSprite,
            cardMaskSprite);

        CreateModePreviewPill(
            pillsRow1.transform,
            "ZeroHeartsModePill",
            "Zero Hearts",
            new Color(0.882f, 0.114f, 0.282f), // #E11D48
            new Color(0.984f, 0.443f, 0.522f), // #FB7185
            new Color(0.882f, 0.114f, 0.282f), // #E11D48
            badgeShieldCheckSprite,
            cardMaskSprite);

        GameObject pillsRow2 = new GameObject(
            "ModePillsRow2",
            typeof(RectTransform),
            typeof(HorizontalLayoutGroup));
        pillsRow2.transform.SetParent(modePillsGroup.transform, false);
        HorizontalLayoutGroup row2Layout = pillsRow2.GetComponent<HorizontalLayoutGroup>();
        row2Layout.spacing = 16f;
        row2Layout.childAlignment = TextAnchor.MiddleCenter;
        row2Layout.childControlWidth = true;
        row2Layout.childControlHeight = true;
        row2Layout.childForceExpandWidth = false;
        row2Layout.childForceExpandHeight = false;

        CreateModePreviewPill(
            pillsRow2.transform,
            "DailyModePill",
            "Daily Challenge",
            new Color(0.427f, 0.157f, 0.851f), // #6D28D9
            new Color(0.655f, 0.545f, 0.980f), // #A78BFA
            new Color(0.576f, 0.200f, 0.918f), // #9333EA
            badgeCalendarStarSprite,
            cardMaskSprite);

        AddVerticalSpacer(contentObj.transform, 32f);

        // 4.5 Free Entry Ticket Strip (NO coin icon!)
        GameObject ticketStripObj = new GameObject(
            "FreeEntryTicketStrip",
            typeof(RectTransform),
            typeof(Image),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement));
        ticketStripObj.transform.SetParent(contentObj.transform, false);
        Image ticketBg = ticketStripObj.GetComponent<Image>();
        ApplyRoundedCornerSlice(ticketBg, cardMaskSprite, 40f);
        ticketBg.color = new Color(0.059f, 0.090f, 0.165f, 0.26f); // #0F172A @ 26%
        ticketBg.raycastTarget = false;

        GameObject ticketOutlineObj = new GameObject(
            "TicketStripOutline", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        ticketOutlineObj.transform.SetParent(ticketStripObj.transform, false);
        Image ticketOutlineImg = ticketOutlineObj.GetComponent<Image>();
        ApplyRoundedCornerSlice(ticketOutlineImg, ticketOutlineSprite, 40f);
        ticketOutlineImg.color = new Color(1f, 1f, 1f, 0.22f);
        ticketOutlineImg.raycastTarget = false;
        ticketOutlineObj.GetComponent<LayoutElement>().ignoreLayout = true;
        RectTransform ticketOutlineRt = ticketOutlineObj.GetComponent<RectTransform>();
        ticketOutlineRt.anchorMin = Vector2.zero;
        ticketOutlineRt.anchorMax = Vector2.one;
        ticketOutlineRt.offsetMin = Vector2.zero;
        ticketOutlineRt.offsetMax = Vector2.zero;

        HorizontalLayoutGroup ticketLayout = ticketStripObj.GetComponent<HorizontalLayoutGroup>();
        ticketLayout.padding = new RectOffset(24, 24, 16, 16);
        ticketLayout.spacing = 16f;
        ticketLayout.childAlignment = TextAnchor.MiddleCenter;
        ticketLayout.childControlWidth = true;
        ticketLayout.childControlHeight = true;
        ticketLayout.childForceExpandWidth = false;
        ticketLayout.childForceExpandHeight = false;

        LayoutElement ticketLe = ticketStripObj.GetComponent<LayoutElement>();
        ticketLe.preferredWidth = 744f;
        ticketLe.preferredHeight = 102f;

        // Emerald-green ticket icon badge
        GameObject ticketBadgeObj = new GameObject(
            "TicketIconBadge", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        ticketBadgeObj.transform.SetParent(ticketStripObj.transform, false);
        Image ticketBadgeBg = ticketBadgeObj.GetComponent<Image>();
        ticketBadgeBg.sprite = CreateDiagonalRoundedSprite(
            96, 22f,
            new Color(0.204f, 0.827f, 0.600f), // #34D399
            new Color(0.020f, 0.588f, 0.412f)); // #059669
        ticketBadgeBg.color = Color.white;
        ticketBadgeBg.preserveAspect = true;
        ticketBadgeBg.raycastTarget = false;
        LayoutElement ticketBadgeLe = ticketBadgeObj.GetComponent<LayoutElement>();
        ticketBadgeLe.preferredWidth = 54f;
        ticketBadgeLe.preferredHeight = 54f;

        GameObject ticketIconObj = new GameObject(
            "TicketGlyph", typeof(RectTransform), typeof(Image));
        ticketIconObj.transform.SetParent(ticketBadgeObj.transform, false);
        Image ticketIconImg = ticketIconObj.GetComponent<Image>();
        ticketIconImg.sprite = ticketSprite;
        ticketIconImg.color = Color.white;
        ticketIconImg.preserveAspect = true;
        ticketIconImg.raycastTarget = false;
        RectTransform ticketIconRt = ticketIconObj.GetComponent<RectTransform>();
        ticketIconRt.anchorMin = new Vector2(0.5f, 0.5f);
        ticketIconRt.anchorMax = new Vector2(0.5f, 0.5f);
        ticketIconRt.pivot = new Vector2(0.5f, 0.5f);
        ticketIconRt.sizeDelta = new Vector2(34f, 34f);

        GameObject ticketTextObj = new GameObject(
            "TicketStripText", typeof(RectTransform), typeof(LayoutElement));
        ticketTextObj.transform.SetParent(ticketStripObj.transform, false);
        TextMeshProUGUI ticketTmp = ticketTextObj.AddComponent<TextMeshProUGUI>();
        ApplyTextStyle(
            ticketTmp,
            "Your first Challenge entry is <b><color=#FCD34D>FREE!</color></b>",
            28f,
            FontStyles.Bold,
            Color.white,
            TextAlignmentOptions.Center);
        ticketTmp.textWrappingMode = TextWrappingModes.NoWrap;
        ticketTmp.enableAutoSizing = true;
        ticketTmp.fontSizeMin = 22f;
        ticketTmp.fontSizeMax = 28f;
        LayoutElement ticketTxtLe = ticketTextObj.GetComponent<LayoutElement>();
        ticketTxtLe.preferredHeight = 46f;

        AddVerticalSpacer(contentObj.transform, 38f);

        // 4.6 Primary Tactile 3D Golden CTA Button ("Explore Challenges")
        const float ctaWidth = 744f;
        const float ctaHeight = 118f;
        GameObject ctaBtnObj = new GameObject(
            "ExploreChallengesButton",
            typeof(RectTransform),
            typeof(Button),
            typeof(Image),
            typeof(LayoutElement));
        ctaBtnObj.transform.SetParent(contentObj.transform, false);
        Image ctaHitImg = ctaBtnObj.GetComponent<Image>();
        ApplyCapsuleSlice(ctaHitImg, capsuleSdfSprite, ctaHeight);
        ctaHitImg.color = Color.clear;
        ctaHitImg.raycastTarget = true;

        LayoutElement ctaLe = ctaBtnObj.GetComponent<LayoutElement>();
        ctaLe.preferredWidth = ctaWidth;
        ctaLe.preferredHeight = ctaHeight;

        float ctaPad = ctaHeight * 0.5f;
        GameObject ctaShadowObj = new GameObject(
            "CtaSoftShadow", typeof(RectTransform), typeof(Image));
        ctaShadowObj.transform.SetParent(ctaBtnObj.transform, false);
        Image ctaShadowImg = ctaShadowObj.GetComponent<Image>();
        ProStudioModalTheme.ApplySoftCapsuleShadowSlice(ctaShadowImg, ctaHeight * 2.0f);
        ctaShadowImg.color = SoftControlShadowColor;
        ctaShadowImg.raycastTarget = false;
        RectTransform ctaShadowRt = ctaShadowObj.GetComponent<RectTransform>();
        ctaShadowRt.anchorMin = Vector2.zero;
        ctaShadowRt.anchorMax = Vector2.one;
        ctaShadowRt.offsetMin = new Vector2(-ctaPad, -ctaPad - 8f);
        ctaShadowRt.offsetMax = new Vector2(ctaPad, ctaPad - 8f);

        GameObject ctaLipObj = new GameObject(
            "CtaLip", typeof(RectTransform), typeof(Image));
        ctaLipObj.transform.SetParent(ctaBtnObj.transform, false);
        Image ctaLipImg = ctaLipObj.GetComponent<Image>();
        ApplyCapsuleSlice(ctaLipImg, capsuleSdfSprite, ctaHeight);
        ctaLipImg.color = new Color(0.706f, 0.325f, 0.035f); // #B45309 bottom 3D lip
        ctaLipImg.raycastTarget = false;
        RectTransform ctaLipRt = ctaLipObj.GetComponent<RectTransform>();
        ctaLipRt.anchorMin = Vector2.zero;
        ctaLipRt.anchorMax = Vector2.one;
        ctaLipRt.offsetMin = Vector2.zero;
        ctaLipRt.offsetMax = Vector2.zero;

        // Top Gold Face with Mask for shimmer sweep
        GameObject ctaFaceObj = new GameObject(
            "GoldButtonFace", typeof(RectTransform), typeof(Image), typeof(Mask));
        ctaFaceObj.transform.SetParent(ctaBtnObj.transform, false);
        Image ctaFaceMaskImg = ctaFaceObj.GetComponent<Image>();
        ApplyCapsuleSlice(ctaFaceMaskImg, capsuleSdfSprite, ctaHeight - 6f);
        ctaFaceMaskImg.color = new Color(0.980f, 0.800f, 0.082f, 1f);
        ctaFaceMaskImg.raycastTarget = false;
        ctaFaceObj.GetComponent<Mask>().showMaskGraphic = true;
        RectTransform ctaFaceRt = ctaFaceObj.GetComponent<RectTransform>();
        ctaFaceRt.anchorMin = Vector2.zero;
        ctaFaceRt.anchorMax = Vector2.one;
        ctaFaceRt.offsetMin = new Vector2(0f, 6f);
        ctaFaceRt.offsetMax = Vector2.zero;

        GameObject ctaGradObj = new GameObject(
            "GoldButtonGradient", typeof(RectTransform), typeof(Image));
        ctaGradObj.transform.SetParent(ctaFaceObj.transform, false);
        Image ctaGradImg = ctaGradObj.GetComponent<Image>();
        ctaGradImg.sprite = goldCtaGradientSprite;
        ctaGradImg.type = Image.Type.Simple;
        ctaGradImg.preserveAspect = false;
        ctaGradImg.raycastTarget = false;
        RectTransform ctaGradRt = ctaGradObj.GetComponent<RectTransform>();
        ctaGradRt.anchorMin = Vector2.zero;
        ctaGradRt.anchorMax = Vector2.one;
        ctaGradRt.offsetMin = Vector2.zero;
        ctaGradRt.offsetMax = Vector2.zero;

        // Periodic white shimmer sweep across CTA face
        GameObject ctaShimmerObj = new GameObject(
            "CtaShimmerSweep", typeof(RectTransform), typeof(Image));
        ctaShimmerObj.transform.SetParent(ctaFaceObj.transform, false);
        Image ctaShimmerImg = ctaShimmerObj.GetComponent<Image>();
        ctaShimmerImg.sprite = ctaShimmerSprite;
        ctaShimmerImg.color = Color.white;
        ctaShimmerImg.preserveAspect = false;
        ctaShimmerImg.raycastTarget = false;
        RectTransform ctaShimmerRt = ctaShimmerObj.GetComponent<RectTransform>();
        ctaShimmerRt.anchorMin = new Vector2(0.5f, 0.5f);
        ctaShimmerRt.anchorMax = new Vector2(0.5f, 0.5f);
        ctaShimmerRt.pivot = new Vector2(0.5f, 0.5f);
        ctaShimmerRt.anchoredPosition = new Vector2(-ctaWidth * 0.7f, 0f);
        ctaShimmerRt.sizeDelta = new Vector2(280f, ctaHeight * 1.4f);

        // CTA Centered Content (Text + Arrow)
        GameObject ctaContentObj = new GameObject(
            "CtaContentRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        ctaContentObj.transform.SetParent(ctaFaceObj.transform, false);
        HorizontalLayoutGroup ctaRowLayout = ctaContentObj.GetComponent<HorizontalLayoutGroup>();
        ctaRowLayout.spacing = 14f;
        ctaRowLayout.childAlignment = TextAnchor.MiddleCenter;
        ctaRowLayout.childControlWidth = true;
        ctaRowLayout.childControlHeight = true;
        ctaRowLayout.childForceExpandWidth = false;
        ctaRowLayout.childForceExpandHeight = false;
        RectTransform ctaContentRt = ctaContentObj.GetComponent<RectTransform>();
        ctaContentRt.anchorMin = Vector2.zero;
        ctaContentRt.anchorMax = Vector2.one;
        ctaContentRt.offsetMin = Vector2.zero;
        ctaContentRt.offsetMax = Vector2.zero;

        Color deepNavy = new Color(0.075f, 0.114f, 0.212f); // #131D36
        GameObject ctaLabelObj = new GameObject("ExploreLabel", typeof(RectTransform));
        ctaLabelObj.transform.SetParent(ctaContentObj.transform, false);
        TextMeshProUGUI ctaTmp = ctaLabelObj.AddComponent<TextMeshProUGUI>();
        ApplyTextStyle(ctaTmp, "Explore Challenges", 37f, FontStyles.Bold, deepNavy, TextAlignmentOptions.Center);
        ctaTmp.textWrappingMode = TextWrappingModes.NoWrap;

        GameObject ctaArrowObj = new GameObject(
            "ExploreArrow", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        ctaArrowObj.transform.SetParent(ctaContentObj.transform, false);
        Image ctaArrowImg = ctaArrowObj.GetComponent<Image>();
        ctaArrowImg.sprite = arrowRightSprite;
        ctaArrowImg.color = deepNavy;
        ctaArrowImg.preserveAspect = true;
        ctaArrowImg.raycastTarget = false;
        LayoutElement ctaArrowLe = ctaArrowObj.GetComponent<LayoutElement>();
        ctaArrowLe.preferredWidth = 32f;
        ctaArrowLe.preferredHeight = 32f;

        Button ctaBtn = ctaBtnObj.GetComponent<Button>();
        ctaBtn.targetGraphic = ctaGradImg;
        ctaBtn.onClick.AddListener(() => onExploreChallenges?.Invoke());

        AddVerticalSpacer(contentObj.transform, 22f);

        // 4.7 Secondary Dismiss Link ("Later")
        GameObject laterBtnObj = new GameObject(
            "LaterButton",
            typeof(RectTransform),
            typeof(Button),
            typeof(Image),
            typeof(LayoutElement));
        laterBtnObj.transform.SetParent(contentObj.transform, false);
        laterBtnObj.GetComponent<Image>().color = Color.clear;
        LayoutElement laterLe = laterBtnObj.GetComponent<LayoutElement>();
        laterLe.preferredWidth = 360f;
        laterLe.preferredHeight = 60f;

        GameObject laterTxtObj = new GameObject("LaterLabel", typeof(RectTransform));
        laterTxtObj.transform.SetParent(laterBtnObj.transform, false);
        TextMeshProUGUI laterTmp = laterTxtObj.AddComponent<TextMeshProUGUI>();
        ApplyTextStyle(
            laterTmp, "Later", 30f, FontStyles.Bold,
            new Color(0.878f, 0.949f, 0.996f, 0.85f), TextAlignmentOptions.Center);
        laterTmp.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform laterTxtRt = laterTmp.rectTransform;
        laterTxtRt.anchorMin = Vector2.zero;
        laterTxtRt.anchorMax = Vector2.one;
        laterTxtRt.offsetMin = Vector2.zero;
        laterTxtRt.offsetMax = Vector2.zero;

        laterBtnObj.GetComponent<Button>().onClick.AddListener(() => onDismiss?.Invoke());

        // 5. Top-Right Circular Translucent Close ("X") Button inside CardBody (last sibling inside card)
        GameObject closeBtnObj = new GameObject(
            "CloseXButton", typeof(RectTransform), typeof(Button), typeof(Image));
        closeBtnObj.transform.SetParent(cardBodyObj.transform, false);
        Image closeBgImg = closeBtnObj.GetComponent<Image>();
        if (circleSprite != null) closeBgImg.sprite = circleSprite;
        closeBgImg.color = new Color(1f, 1f, 1f, 0.16f);
        closeBgImg.preserveAspect = true;
        RectTransform closeRt = closeBtnObj.GetComponent<RectTransform>();
        closeRt.anchorMin = new Vector2(1f, 1f);
        closeRt.anchorMax = new Vector2(1f, 1f);
        closeRt.pivot = new Vector2(1f, 1f);
        closeRt.anchoredPosition = new Vector2(-34f, -34f);
        closeRt.sizeDelta = new Vector2(78f, 78f);

        GameObject closeRingObj = new GameObject("CloseXRing", typeof(RectTransform), typeof(Image));
        closeRingObj.transform.SetParent(closeBtnObj.transform, false);
        Image closeRingImg = closeRingObj.GetComponent<Image>();
        closeRingImg.sprite = circleRingSprite;
        closeRingImg.color = new Color(1f, 1f, 1f, 0.28f);
        closeRingImg.preserveAspect = true;
        closeRingImg.raycastTarget = false;
        RectTransform closeRingRt = closeRingObj.GetComponent<RectTransform>();
        closeRingRt.anchorMin = Vector2.zero;
        closeRingRt.anchorMax = Vector2.one;
        closeRingRt.offsetMin = Vector2.zero;
        closeRingRt.offsetMax = Vector2.zero;

        GameObject closeGlyphObj = new GameObject("CloseXGlyph", typeof(RectTransform), typeof(Image));
        closeGlyphObj.transform.SetParent(closeBtnObj.transform, false);
        Image closeGlyphImg = closeGlyphObj.GetComponent<Image>();
        closeGlyphImg.sprite = closeXSprite;
        closeGlyphImg.color = Color.white;
        closeGlyphImg.preserveAspect = true;
        closeGlyphImg.raycastTarget = false;
        RectTransform closeGlyphRt = closeGlyphObj.GetComponent<RectTransform>();
        closeGlyphRt.anchorMin = new Vector2(0.5f, 0.5f);
        closeGlyphRt.anchorMax = new Vector2(0.5f, 0.5f);
        closeGlyphRt.pivot = new Vector2(0.5f, 0.5f);
        closeGlyphRt.sizeDelta = new Vector2(30f, 30f);

        closeBtnObj.GetComponent<Button>().onClick.AddListener(() => onDismiss?.Invoke());

        // Crisp translucent white outer rim over the masked card perimeter
        GameObject cardRimObj = new GameObject("CardWhiteRimFrame", typeof(RectTransform), typeof(Image));
        cardRimObj.transform.SetParent(wrapperObj.transform, false);
        Image cardRimImg = cardRimObj.GetComponent<Image>();
        ApplyRoundedCornerSlice(cardRimImg, cardWhiteRimSprite, 78f);
        cardRimImg.color = new Color(1f, 1f, 1f, 0.85f);
        cardRimImg.raycastTarget = false;
        RectTransform cardRimRt = cardRimObj.GetComponent<RectTransform>();
        cardRimRt.anchorMin = Vector2.zero;
        cardRimRt.anchorMax = Vector2.one;
        cardRimRt.offsetMin = Vector2.zero;
        cardRimRt.offsetMax = Vector2.zero;

        // 6. Floating 3D Golden Trophy Crest (protruding above top center, NO coin icon)
        GameObject crestObj = new GameObject(
            "FloatingTrophyCrest", typeof(RectTransform));
        crestObj.transform.SetParent(wrapperObj.transform, false);
        RectTransform crestRt = crestObj.GetComponent<RectTransform>();
        crestRt.anchorMin = new Vector2(0.5f, 1f);
        crestRt.anchorMax = new Vector2(0.5f, 1f);
        crestRt.pivot = new Vector2(0.5f, 0.5f);
        crestRt.anchoredPosition = Vector2.zero;
        crestRt.sizeDelta = new Vector2(226f, 226f);

        GameObject crestShadowObj = new GameObject("CrestShadowDrop", typeof(RectTransform), typeof(Image));
        crestShadowObj.transform.SetParent(crestObj.transform, false);
        Image crestShadowImg = crestShadowObj.GetComponent<Image>();
        ProStudioModalTheme.ApplySoftRoundedShadowSlice(crestShadowImg, 62f);
        crestShadowImg.color = ProStudioModalTheme.CardShadowColor;
        crestShadowImg.raycastTarget = false;
        RectTransform crestShadowRt = crestShadowObj.GetComponent<RectTransform>();
        crestShadowRt.anchorMin = Vector2.zero;
        crestShadowRt.anchorMax = Vector2.one;
        crestShadowRt.offsetMin = new Vector2(-55f, -65f);
        crestShadowRt.offsetMax = new Vector2(55f, 45f);

        // Crest clipped squircle gradient body
        GameObject crestMaskObj = new GameObject(
            "CrestMaskBody", typeof(RectTransform), typeof(Image), typeof(Mask));
        crestMaskObj.transform.SetParent(crestObj.transform, false);
        Image crestMaskImg = crestMaskObj.GetComponent<Image>();
        ApplyRoundedCornerSlice(crestMaskImg, crestMaskSprite, 62f);
        crestMaskImg.color = new Color(0.145f, 0.388f, 0.922f, 1f);
        crestMaskImg.raycastTarget = false;
        crestMaskObj.GetComponent<Mask>().showMaskGraphic = true;
        RectTransform crestMaskRt = crestMaskObj.GetComponent<RectTransform>();
        crestMaskRt.anchorMin = Vector2.zero;
        crestMaskRt.anchorMax = Vector2.one;
        crestMaskRt.offsetMin = Vector2.zero;
        crestMaskRt.offsetMax = Vector2.zero;

        GameObject crestGradObj = new GameObject("CrestGradient", typeof(RectTransform), typeof(Image));
        crestGradObj.transform.SetParent(crestMaskObj.transform, false);
        Image crestGradImg = crestGradObj.GetComponent<Image>();
        crestGradImg.sprite = crestGradientSprite;
        crestGradImg.type = Image.Type.Simple;
        crestGradImg.preserveAspect = false;
        crestGradImg.raycastTarget = false;
        RectTransform crestGradRt = crestGradObj.GetComponent<RectTransform>();
        crestGradRt.anchorMin = Vector2.zero;
        crestGradRt.anchorMax = Vector2.one;
        crestGradRt.offsetMin = Vector2.zero;
        crestGradRt.offsetMax = Vector2.zero;

        GameObject crestGlossObj = new GameObject("CrestSpecularGloss", typeof(RectTransform), typeof(Image));
        crestGlossObj.transform.SetParent(crestMaskObj.transform, false);
        Image crestGlossImg = crestGlossObj.GetComponent<Image>();
        crestGlossImg.sprite = ProStudioModalTheme.GlossOverlaySprite;
        crestGlossImg.type = Image.Type.Simple;
        crestGlossImg.preserveAspect = false;
        crestGlossImg.raycastTarget = false;
        RectTransform crestGlossRt = crestGlossObj.GetComponent<RectTransform>();
        crestGlossRt.anchorMin = new Vector2(0.04f, 0.78f);
        crestGlossRt.anchorMax = new Vector2(0.96f, 1.00f);
        crestGlossRt.offsetMin = Vector2.zero;
        crestGlossRt.offsetMax = Vector2.zero;

        // Solid white outer frame on crest
        GameObject crestRimObj = new GameObject("CrestWhiteFrame", typeof(RectTransform), typeof(Image));
        crestRimObj.transform.SetParent(crestObj.transform, false);
        Image crestRimImg = crestRimObj.GetComponent<Image>();
        ApplyRoundedCornerSlice(crestRimImg, crestWhiteRimSprite, 62f);
        crestRimImg.color = Color.white;
        crestRimImg.raycastTarget = false;
        RectTransform crestRimRt = crestRimObj.GetComponent<RectTransform>();
        crestRimRt.anchorMin = Vector2.zero;
        crestRimRt.anchorMax = Vector2.one;
        crestRimRt.offsetMin = Vector2.zero;
        crestRimRt.offsetMax = Vector2.zero;

        // Crisp Golden Trophy Icon inside crest
        GameObject trophyObj = new GameObject("GoldenTrophyIcon", typeof(RectTransform), typeof(Image));
        trophyObj.transform.SetParent(crestObj.transform, false);
        Image trophyImg = trophyObj.GetComponent<Image>();
        trophyImg.sprite = trophySprite;
        trophyImg.color = Color.white;
        trophyImg.preserveAspect = true;
        trophyImg.raycastTarget = false;
        RectTransform trophyRt = trophyObj.GetComponent<RectTransform>();
        trophyRt.anchorMin = new Vector2(0.5f, 0.5f);
        trophyRt.anchorMax = new Vector2(0.5f, 0.5f);
        trophyRt.pivot = new Vector2(0.5f, 0.5f);
        trophyRt.anchoredPosition = Vector2.zero;
        trophyRt.sizeDelta = new Vector2(138f, 138f);

        // Emerald Unlocked Padlock Badge at bottom-right of crest
        GameObject lockBadgeObj = new GameObject(
            "UnlockedPadlockBadge", typeof(RectTransform));
        lockBadgeObj.transform.SetParent(crestObj.transform, false);
        RectTransform lockBadgeRt = lockBadgeObj.GetComponent<RectTransform>();
        lockBadgeRt.anchorMin = new Vector2(1f, 0f);
        lockBadgeRt.anchorMax = new Vector2(1f, 0f);
        lockBadgeRt.pivot = new Vector2(0.5f, 0.5f);
        lockBadgeRt.anchoredPosition = new Vector2(-12f, 12f);
        lockBadgeRt.sizeDelta = new Vector2(82f, 82f);

        GameObject lockShadowObj = new GameObject("BadgeSoftShadow", typeof(RectTransform), typeof(Image));
        lockShadowObj.transform.SetParent(lockBadgeObj.transform, false);
        Image lockShadowImg = lockShadowObj.GetComponent<Image>();
        lockShadowImg.sprite = ProStudioModalTheme.SoftCircleShadowSprite;
        lockShadowImg.color = SoftControlShadowColor;
        lockShadowImg.preserveAspect = true;
        lockShadowImg.raycastTarget = false;
        RectTransform lockShadowRt = lockShadowObj.GetComponent<RectTransform>();
        lockShadowRt.anchorMin = Vector2.zero;
        lockShadowRt.anchorMax = Vector2.one;
        lockShadowRt.offsetMin = new Vector2(-24f, -28f);
        lockShadowRt.offsetMax = new Vector2(24f, 20f);

        GameObject lockBgObj = new GameObject("BadgeBg", typeof(RectTransform), typeof(Image));
        lockBgObj.transform.SetParent(lockBadgeObj.transform, false);
        Image lockBadgeBg = lockBgObj.GetComponent<Image>();
        lockBadgeBg.sprite = emeraldCircleSprite;
        lockBadgeBg.color = Color.white;
        lockBadgeBg.preserveAspect = true;
        lockBadgeBg.raycastTarget = false;
        RectTransform lockBgRt = lockBgObj.GetComponent<RectTransform>();
        lockBgRt.anchorMin = Vector2.zero;
        lockBgRt.anchorMax = Vector2.one;
        lockBgRt.offsetMin = new Vector2(3f, 3f);
        lockBgRt.offsetMax = new Vector2(-3f, -3f);

        GameObject lockOutlineObj = new GameObject("PadlockWhiteBorder", typeof(RectTransform), typeof(Image));
        lockOutlineObj.transform.SetParent(lockBadgeObj.transform, false);
        Image lockOutlineImg = lockOutlineObj.GetComponent<Image>();
        lockOutlineImg.sprite = circleRingSprite;
        lockOutlineImg.color = Color.white;
        lockOutlineImg.preserveAspect = true;
        lockOutlineImg.raycastTarget = false;
        RectTransform lockOutlineRt = lockOutlineObj.GetComponent<RectTransform>();
        lockOutlineRt.anchorMin = Vector2.zero;
        lockOutlineRt.anchorMax = Vector2.one;
        lockOutlineRt.offsetMin = Vector2.zero;
        lockOutlineRt.offsetMax = Vector2.zero;

        GameObject lockGlyphObj = new GameObject("PadlockGlyph", typeof(RectTransform), typeof(Image));
        lockGlyphObj.transform.SetParent(lockBadgeObj.transform, false);
        Image lockGlyphImg = lockGlyphObj.GetComponent<Image>();
        lockGlyphImg.sprite = unlockedPadlockSprite;
        lockGlyphImg.color = Color.white;
        lockGlyphImg.preserveAspect = true;
        lockGlyphImg.raycastTarget = false;
        RectTransform lockGlyphRt = lockGlyphObj.GetComponent<RectTransform>();
        lockGlyphRt.anchorMin = new Vector2(0.5f, 0.5f);
        lockGlyphRt.anchorMax = new Vector2(0.5f, 0.5f);
        lockGlyphRt.pivot = new Vector2(0.5f, 0.5f);
        lockGlyphRt.anchoredPosition = Vector2.zero;
        lockGlyphRt.sizeDelta = new Vector2(40f, 40f);

        // Confetti burst container (above card backdrop/crest, non-blocking)
        GameObject confettiObj = new GameObject("ChallengeConfettiContainer", typeof(RectTransform));
        confettiObj.transform.SetParent(rootObj.transform, false);
        RectTransform confettiRt = confettiObj.GetComponent<RectTransform>();
        confettiRt.anchorMin = Vector2.zero;
        confettiRt.anchorMax = Vector2.one;
        confettiRt.offsetMin = Vector2.zero;
        confettiRt.offsetMax = Vector2.zero;

        // Compute exact fitted card height so content never overlaps or clips
        LayoutRebuilder.ForceRebuildLayoutImmediate(contentRt);
        float fittedHeight = Mathf.Max(1040f, contentRt.rect.height);
        wrapperRt.sizeDelta = new Vector2(840f, fittedHeight);

        rootObj.SetActive(false);

        return new ChallengeUnlockModalRefs
        {
            rootObj = rootObj,
            backdropSunburstRect = backdropSunburstRt,
            cardWrapperRect = wrapperRt,
            cardWrapperCanvasGroup = wrapperCg,
            contentColumnRect = contentRt,
            innerSunburstRect = innerSunburstRt,
            crestRect = crestRt,
            headlineLayout = headlineLe,
            subtitleLayout = subLe,
            ticketStripLayout = ticketLe,
            ctaButtonLayout = ctaLe,
            sparkleRects = sparkleRects,
            sparkleImages = sparkleImages,
            ctaShimmerRect = ctaShimmerRt,
            confettiContainer = confettiRt,
            ctaButtonWidth = ctaWidth,
            animTime = 0f,
            entranceElapsed = 0f,
            isAnimatingEntrance = false,
            lastLayoutW = -1,
            lastLayoutH = -1
        };
    }

    private void CreateSparkleAccent(
        Transform parent,
        string name,
        Sprite sparkleSprite,
        Vector2 anchor,
        Vector2 anchoredPos,
        float size,
        Color color,
        out RectTransform rt,
        out Image img)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        img = obj.GetComponent<Image>();
        img.sprite = sparkleSprite;
        img.color = color;
        img.preserveAspect = true;
        img.raycastTarget = false;
        rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = new Vector2(size, size);
    }

    private static void AddVerticalSpacer(Transform parent, float height)
    {
        GameObject spacer = new GameObject("Spacer", typeof(RectTransform), typeof(LayoutElement));
        spacer.transform.SetParent(parent, false);
        LayoutElement le = spacer.GetComponent<LayoutElement>();
        le.preferredHeight = height;
        le.minHeight = height;
    }

    private void CreateModePreviewPill(
        Transform parent,
        string name,
        string label,
        Color textColor,
        Color badgeTopLeftColor,
        Color badgeBottomRightColor,
        Sprite iconSprite,
        Sprite pillBgSprite)
    {
        GameObject pillObj = new GameObject(
            name,
            typeof(RectTransform),
            typeof(Image),
            typeof(Shadow),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement));
        pillObj.transform.SetParent(parent, false);
        Image pillImg = pillObj.GetComponent<Image>();
        ApplyRoundedCornerSlice(pillImg, pillBgSprite, 28f);
        pillImg.color = new Color(1f, 1f, 1f, 0.96f);
        pillImg.raycastTarget = false;

        Shadow pillShadow = pillObj.GetComponent<Shadow>();
        pillShadow.effectColor = new Color(0.020f, 0.059f, 0.173f, 0.14f);
        pillShadow.effectDistance = new Vector2(0f, -3f);

        HorizontalLayoutGroup hlg = pillObj.GetComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(14, 22, 12, 12);
        hlg.spacing = 12f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        pillObj.GetComponent<LayoutElement>().preferredHeight = 68f;

        GameObject badgeObj = new GameObject(
            "IconBadge", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        badgeObj.transform.SetParent(pillObj.transform, false);
        Image badgeBg = badgeObj.GetComponent<Image>();
        badgeBg.sprite = CreateDiagonalRoundedSprite(96, 22f, badgeTopLeftColor, badgeBottomRightColor);
        badgeBg.color = Color.white;
        badgeBg.preserveAspect = true;
        badgeBg.raycastTarget = false;
        LayoutElement badgeLe = badgeObj.GetComponent<LayoutElement>();
        badgeLe.preferredWidth = 44f;
        badgeLe.preferredHeight = 44f;

        GameObject glyphObj = new GameObject("Glyph", typeof(RectTransform), typeof(Image));
        glyphObj.transform.SetParent(badgeObj.transform, false);
        Image glyphImg = glyphObj.GetComponent<Image>();
        glyphImg.sprite = iconSprite;
        glyphImg.color = Color.white;
        glyphImg.preserveAspect = true;
        glyphImg.raycastTarget = false;
        RectTransform glyphRt = glyphObj.GetComponent<RectTransform>();
        glyphRt.anchorMin = new Vector2(0.5f, 0.5f);
        glyphRt.anchorMax = new Vector2(0.5f, 0.5f);
        glyphRt.pivot = new Vector2(0.5f, 0.5f);
        glyphRt.sizeDelta = new Vector2(28f, 28f);

        GameObject labelObj = new GameObject("Label", typeof(RectTransform));
        labelObj.transform.SetParent(pillObj.transform, false);
        TextMeshProUGUI labelTmp = labelObj.AddComponent<TextMeshProUGUI>();
        ApplyTextStyle(labelTmp, label, 26f, FontStyles.Bold, textColor, TextAlignmentOptions.MidlineLeft);
        labelTmp.textWrappingMode = TextWrappingModes.NoWrap;
    }

    private void UpdateChallengeUnlockLayout(bool force)
    {
        if (challengeUnlockPopup.cardWrapperRect == null || challengeUnlockPopup.contentColumnRect == null)
            return;

        if (!force
            && challengeUnlockPopup.lastLayoutW == Screen.width
            && challengeUnlockPopup.lastLayoutH == Screen.height)
            return;

        challengeUnlockPopup.lastLayoutW = Screen.width;
        challengeUnlockPopup.lastLayoutH = Screen.height;

        float scaleFactor = rootCanvas != null && rootCanvas.scaleFactor > 0.0001f
            ? rootCanvas.scaleFactor
            : 1f;
        float canvasW = Screen.width > 0 ? (Screen.width / scaleFactor) : 1080f;
        float targetWidth = Mathf.Clamp(canvasW * 0.84f, 540f, 840f);
        float innerWidth = Mathf.Max(440f, targetWidth - 96f);

        if (challengeUnlockPopup.headlineLayout != null)
            challengeUnlockPopup.headlineLayout.preferredWidth = innerWidth;
        if (challengeUnlockPopup.subtitleLayout != null)
            challengeUnlockPopup.subtitleLayout.preferredWidth = Mathf.Max(400f, innerWidth - 44f);
        if (challengeUnlockPopup.ticketStripLayout != null)
            challengeUnlockPopup.ticketStripLayout.preferredWidth = innerWidth;
        if (challengeUnlockPopup.ctaButtonLayout != null)
            challengeUnlockPopup.ctaButtonLayout.preferredWidth = innerWidth;
        challengeUnlockPopup.ctaButtonWidth = innerWidth;

        challengeUnlockPopup.cardWrapperRect.sizeDelta = new Vector2(
            targetWidth, challengeUnlockPopup.cardWrapperRect.sizeDelta.y);
        LayoutRebuilder.ForceRebuildLayoutImmediate(challengeUnlockPopup.contentColumnRect);
        float fittedHeight = Mathf.Max(1040f, challengeUnlockPopup.contentColumnRect.rect.height);
        challengeUnlockPopup.cardWrapperRect.sizeDelta = new Vector2(targetWidth, fittedHeight);
    }

    private void TickChallengeUnlockAnimations(float dt)
    {
        if (dt <= 0f)
            return;

        float clampedDt = Mathf.Min(dt, 0.05f);
        challengeUnlockPopup.animTime += clampedDt;

        // 1. Entrance scale pop-in (0.86 -> 1.02 -> 1.0 over ~0.35s)
        if (challengeUnlockPopup.isAnimatingEntrance && challengeUnlockPopup.cardWrapperRect != null)
        {
            challengeUnlockPopup.entranceElapsed += clampedDt;
            const float duration = 0.36f;
            float u = Mathf.Clamp01(challengeUnlockPopup.entranceElapsed / duration);
            float scale;
            float offsetY;
            if (u < 0.68f)
            {
                float k = Mathf.SmoothStep(0f, 1f, u / 0.68f);
                scale = Mathf.Lerp(0.86f, 1.02f, k);
                offsetY = Mathf.Lerp(22f, -3f, k);
            }
            else
            {
                float k = Mathf.SmoothStep(0f, 1f, (u - 0.68f) / 0.32f);
                scale = Mathf.Lerp(1.02f, 1.0f, k);
                offsetY = Mathf.Lerp(-3f, 0f, k);
            }

            challengeUnlockPopup.cardWrapperRect.localScale = Vector3.one * scale;
            challengeUnlockPopup.cardWrapperRect.anchoredPosition = new Vector2(0f, offsetY);
            if (challengeUnlockPopup.cardWrapperCanvasGroup != null)
                challengeUnlockPopup.cardWrapperCanvasGroup.alpha = Mathf.Clamp01(u / 0.45f);

            if (u >= 1f)
            {
                challengeUnlockPopup.cardWrapperRect.localScale = Vector3.one;
                challengeUnlockPopup.cardWrapperRect.anchoredPosition = Vector2.zero;
                if (challengeUnlockPopup.cardWrapperCanvasGroup != null)
                    challengeUnlockPopup.cardWrapperCanvasGroup.alpha = 1f;
                challengeUnlockPopup.isAnimatingEntrance = false;
            }
        }

        // 2. Slow rotating outer & inner sunburst rays
        if (challengeUnlockPopup.backdropSunburstRect != null)
            challengeUnlockPopup.backdropSunburstRect.Rotate(0f, 0f, -12.86f * clampedDt);
        if (challengeUnlockPopup.innerSunburstRect != null)
            challengeUnlockPopup.innerSunburstRect.Rotate(0f, 0f, -15f * clampedDt);

        // 3. Gentle floating trophy crest
        if (challengeUnlockPopup.crestRect != null)
        {
            float bob = Mathf.Sin(challengeUnlockPopup.animTime * 2.4f) * 9f;
            challengeUnlockPopup.crestRect.anchoredPosition = new Vector2(0f, bob);
        }

        // 4. Subtle sparkle twinkle
        if (challengeUnlockPopup.sparkleRects != null && challengeUnlockPopup.sparkleImages != null)
        {
            for (int i = 0; i < challengeUnlockPopup.sparkleRects.Length; i++)
            {
                if (i == 1) continue; // Keep secondary small upper-left sparkle steady
                RectTransform spRt = challengeUnlockPopup.sparkleRects[i];
                Image spImg = challengeUnlockPopup.sparkleImages[i];
                if (spRt == null || spImg == null) continue;
                float phase = challengeUnlockPopup.animTime * 2.9f + i * 1.4f;
                float wave = Mathf.Sin(phase) * 0.5f + 0.5f;
                spRt.localScale = Vector3.one * Mathf.Lerp(0.90f, 1.18f, wave);
                Color c = spImg.color;
                c.a = Mathf.Lerp(0.55f, 1.0f, wave);
                spImg.color = c;
            }
        }

        // 5. Periodic white shimmer sweep across Golden CTA button
        if (challengeUnlockPopup.ctaShimmerRect != null)
        {
            float cycle = Mathf.Repeat(challengeUnlockPopup.animTime, 3.0f);
            float travelHalf = challengeUnlockPopup.ctaButtonWidth * 0.72f;
            if (cycle < 1.05f)
            {
                float t = Mathf.SmoothStep(0f, 1f, cycle / 1.05f);
                challengeUnlockPopup.ctaShimmerRect.anchoredPosition =
                    new Vector2(Mathf.Lerp(-travelHalf, travelHalf, t), 0f);
            }
            else
            {
                challengeUnlockPopup.ctaShimmerRect.anchoredPosition = new Vector2(-travelHalf, 0f);
            }
        }

        // 6. Confetti burst physics
        TickChallengeConfetti(clampedDt);
    }

    private void SpawnChallengeConfetti(int count)
    {
        if (challengeUnlockPopup.confettiContainer == null)
            return;

        ClearChallengeConfetti();

        Color[] palette =
        {
            new Color(0.980f, 0.800f, 0.082f), // #FACC15
            new Color(0.220f, 0.741f, 0.973f), // #38BDF8
            new Color(0.290f, 0.871f, 0.502f), // #4ADE80
            new Color(0.957f, 0.247f, 0.369f), // #F43F5E
            Color.white
        };

        for (int i = 0; i < count; i++)
        {
            GameObject piece = new GameObject($"UnlockConfetti_{i}", typeof(RectTransform), typeof(Image));
            piece.transform.SetParent(challengeUnlockPopup.confettiContainer, false);
            Image img = piece.GetComponent<Image>();
            img.color = palette[i % palette.Length];
            img.raycastTarget = false;

            float angleDeg = UnityEngine.Random.Range(24f, 156f);
            float angleRad = angleDeg * Mathf.Deg2Rad;
            float speed = UnityEngine.Random.Range(320f, 900f);

            RectTransform rt = piece.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(
                UnityEngine.Random.Range(-100f, 100f),
                UnityEngine.Random.Range(320f, 440f));
            rt.sizeDelta = new Vector2(
                UnityEngine.Random.Range(14f, 24f),
                UnityEngine.Random.Range(9f, 18f));
            rt.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));

            challengeConfettiRects.Add(rt);
            challengeConfettiVelocities.Add(new Vector2(
                Mathf.Cos(angleRad) * speed * 1.12f,
                Mathf.Sin(angleRad) * speed * 0.72f));
            challengeConfettiSpins.Add(UnityEngine.Random.Range(-360f, 360f));
        }
    }

    private void TickChallengeConfetti(float dt)
    {
        if (challengeConfettiRects.Count == 0 || dt <= 0f)
            return;

        const float gravity = 1180f;
        for (int i = challengeConfettiRects.Count - 1; i >= 0; i--)
        {
            RectTransform rt = challengeConfettiRects[i];
            if (rt == null)
            {
                challengeConfettiRects.RemoveAt(i);
                challengeConfettiVelocities.RemoveAt(i);
                challengeConfettiSpins.RemoveAt(i);
                continue;
            }

            Vector2 vel = challengeConfettiVelocities[i];
            vel.x *= (1f - Mathf.Min(0.45f, dt * 0.65f));
            vel.y -= gravity * dt;
            challengeConfettiVelocities[i] = vel;

            Vector2 pos = rt.anchoredPosition + vel * dt;
            if (pos.y < -1120f)
            {
                rt.gameObject.SetActive(false);
                Destroy(rt.gameObject);
                challengeConfettiRects.RemoveAt(i);
                challengeConfettiVelocities.RemoveAt(i);
                challengeConfettiSpins.RemoveAt(i);
                continue;
            }
            rt.anchoredPosition = pos;
            rt.Rotate(0f, 0f, challengeConfettiSpins[i] * dt);
        }
    }

    private void ClearChallengeConfetti()
    {
        for (int i = 0; i < challengeConfettiRects.Count; i++)
        {
            if (challengeConfettiRects[i] != null)
            {
                challengeConfettiRects[i].gameObject.SetActive(false);
                Destroy(challengeConfettiRects[i].gameObject);
            }
        }
        challengeConfettiRects.Clear();
        challengeConfettiVelocities.Clear();
        challengeConfettiSpins.Clear();
    }

    private ActionPopupRefs BuildActionPopup(
        Transform canvasTransform,
        string rootName,
        string defaultTitle,
        string defaultBody,
        string primaryLabel,
        string secondaryLabel,
        Action onPrimary,
        Action onSecondary)
    {
        Sprite trophySprite = trophyAssetSprite != null
            ? trophyAssetSprite
            : CreateGoldenTrophySprite(256);

        ProStudioCrestOptions crestOpts = new ProStudioCrestOptions
        {
            variant = ProStudioCrestVariant.RoyalBlueFullColor,
            iconSprite = trophySprite,
            iconTint = Color.white,
            iconSize = 94f,
            cornerBadgeText = "+1",
            cornerBadgeColor = ProStudioModalTheme.EmeraldMidColor
        };

        ProStudioModalDialogController dialog = ProStudioModalComponents.CreateDialog(
            canvasTransform,
            rootName,
            uiFont,
            crestOpts,
            showCloseX: true,
            onCloseClicked: onSecondary,
            defaultHeight: 620f,
            topPadding: 118,
            bottomPadding: 48);

        ProStudioModalComponents.AddMicroBadge(
            dialog,
            "MILESTONE REWARD",
            uiFont,
            ProStudioModalTheme.AmberHighlightTextColor);
        ProStudioModalComponents.AddSpacer(dialog.ContentColumn, 16f);

        TextMeshProUGUI titleTmp = ProStudioModalComponents.AddTitle(
            dialog, defaultTitle, uiFont, 56f, 72f);
        ProStudioModalComponents.AddSpacer(dialog.ContentColumn, 24f);

        ProStudioFrostedCardRefs rewardCard = ProStudioModalComponents.AddFrostedCard(
            dialog, "MilestoneRewardCard", new RectOffset(26, 26, 20, 20), 0f, 32f);

        GameObject rowObj = new GameObject(
            "MilestoneRewardRow",
            typeof(RectTransform),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement));
        rowObj.transform.SetParent(rewardCard.rootObj.transform, false);
        RectTransform rowRt = rowObj.GetComponent<RectTransform>();
        HorizontalLayoutGroup rowHlg = rowObj.GetComponent<HorizontalLayoutGroup>();
        rowHlg.spacing = 18f;
        rowHlg.childAlignment = TextAnchor.MiddleLeft;
        rowHlg.childControlWidth = true;
        rowHlg.childControlHeight = true;
        rowHlg.childForceExpandWidth = false;
        rowHlg.childForceExpandHeight = false;
        LayoutElement rowLe = rowObj.GetComponent<LayoutElement>();
        rowLe.preferredWidth = 644f;
        dialog.RegisterResponsiveWidth(rowLe, 52f);

        // Emerald ticket badge matching Challenge Mode Unlocked strip
        GameObject badgeObj = new GameObject(
            "MilestoneTicketBadge",
            typeof(RectTransform),
            typeof(Image),
            typeof(LayoutElement));
        badgeObj.transform.SetParent(rowObj.transform, false);
        Image badgeBg = badgeObj.GetComponent<Image>();
        badgeBg.sprite = CreateDiagonalRoundedSprite(
            96, 22f,
            ProStudioModalTheme.EmeraldTopColor,
            ProStudioModalTheme.EmeraldBotColor);
        badgeBg.color = Color.white;
        badgeBg.preserveAspect = true;
        badgeBg.raycastTarget = false;
        LayoutElement badgeLe = badgeObj.GetComponent<LayoutElement>();
        badgeLe.preferredWidth = 60f;
        badgeLe.preferredHeight = 60f;

        GameObject ticketIconObj = new GameObject(
            "MilestoneTicketGlyph", typeof(RectTransform), typeof(Image));
        ticketIconObj.transform.SetParent(badgeObj.transform, false);
        Image ticketIconImg = ticketIconObj.GetComponent<Image>();
        ticketIconImg.sprite = ProStudioModalTheme.TicketSprite;
        ticketIconImg.color = Color.white;
        ticketIconImg.preserveAspect = true;
        ticketIconImg.raycastTarget = false;
        RectTransform ticketIconRt = ticketIconObj.GetComponent<RectTransform>();
        ticketIconRt.anchorMin = new Vector2(0.5f, 0.5f);
        ticketIconRt.anchorMax = new Vector2(0.5f, 0.5f);
        ticketIconRt.pivot = new Vector2(0.5f, 0.5f);
        ticketIconRt.sizeDelta = new Vector2(36f, 36f);

        TextMeshProUGUI bodyTmp = ProStudioModalComponents.AddBodyText(
            dialog,
            defaultBody,
            uiFont,
            29f,
            ProStudioModalTheme.SkyWhiteBodyColor,
            TextAlignmentOptions.MidlineLeft,
            customParent: rowObj.transform);
        LayoutElement bodyLe = bodyTmp.GetComponent<LayoutElement>();
        bodyLe.preferredWidth = 564f;
        dialog.RegisterResponsiveWidth(bodyLe, 134f);
        dialog.RegisterRowToRebuild(rowRt);

        ProStudioModalComponents.AddSpacer(dialog.ContentColumn, 32f);

        ProStudioCapsuleButtonRefs primaryBtn = ProStudioModalComponents.AddCapsuleButton(
            dialog,
            "PrimaryButton",
            ProStudioButtonVariant.Gold3D,
            primaryLabel,
            uiFont,
            ProStudioModalTheme.PlayTriangleSprite,
            36f,
            40f,
            130f,
            onPrimary);

        ProStudioModalComponents.AddFooterDividerAndLink(
            dialog,
            "SecondaryButton",
            secondaryLabel,
            uiFont,
            null,
            0f,
            0f,
            onSecondary,
            out _);

        dialog.RefreshLayout(true);

        return new ActionPopupRefs
        {
            rootObj = dialog.RootObject,
            dialog = dialog,
            titleText = titleTmp,
            bodyText = bodyTmp,
            primaryButton = primaryBtn
        };
    }

    // ── Click Handlers ─────────────────────────────────────────────────

    private void HandleWelcomeLinkClicked(string linkId)
    {
        onHapticTap?.Invoke();
        string url = null;
        if (string.Equals(linkId, "terms", StringComparison.Ordinal))
            url = TERMS_URL;
        else if (string.Equals(linkId, "privacy", StringComparison.Ordinal))
            url = PRIVACY_POLICY_URL;
        else if (string.Equals(linkId, "options", StringComparison.Ordinal))
            url = PRIVACY_OPTIONS_URL;

        if (!string.IsNullOrEmpty(url))
            UnityEngine.Application.OpenURL(url);
    }

    private void HandleAcceptClicked()
    {
        onHapticTap?.Invoke();
        MarkPrivacyTermsAccepted();
        if (welcomeScreenObj != null)
            welcomeScreenObj.SetActive(false);

        Action callback = onWelcomeAccepted;
        onWelcomeAccepted = null;
        callback?.Invoke();
    }

    private void HandleExploreChallengesClicked()
    {
        onHapticTap?.Invoke();
        ClearChallengeConfetti();
        if (challengeUnlockPopup.rootObj != null)
            challengeUnlockPopup.rootObj.SetActive(false);

        Action callback = onExploreChallengesCallback;
        onExploreChallengesCallback = null;
        onChallengeUnlockLaterCallback = null;
        callback?.Invoke();
    }

    private void HandleChallengeUnlockLaterClicked()
    {
        onHapticTap?.Invoke();
        ClearChallengeConfetti();
        if (challengeUnlockPopup.rootObj != null)
            challengeUnlockPopup.rootObj.SetActive(false);

        Action callback = onChallengeUnlockLaterCallback;
        onExploreChallengesCallback = null;
        onChallengeUnlockLaterCallback = null;
        callback?.Invoke();
    }

    private void HandleMilestonePlayFreeClicked()
    {
        onHapticTap?.Invoke();
        if (milestonePopup.dialog != null)
            milestonePopup.dialog.Close();
        else if (milestonePopup.rootObj != null)
            milestonePopup.rootObj.SetActive(false);

        Action callback = onMilestonePlayFreeCallback;
        onMilestonePlayFreeCallback = null;
        onMilestoneContinueCallback = null;
        callback?.Invoke();
    }

    private void HandleMilestoneContinueClicked()
    {
        onHapticTap?.Invoke();
        if (milestonePopup.dialog != null)
            milestonePopup.dialog.Close();
        else if (milestonePopup.rootObj != null)
            milestonePopup.rootObj.SetActive(false);

        Action callback = onMilestoneContinueCallback;
        onMilestonePlayFreeCallback = null;
        onMilestoneContinueCallback = null;
        callback?.Invoke();
    }

    // ── Layout & Style Helpers ─────────────────────────────────────────

    private void UpdateWelcomeSafeAreaLayout(bool force)
    {
        if (welcomeSafeAreaRect == null)
            return;

        Rect safe = Screen.safeArea;
        if (!force
            && lastScreenW == Screen.width
            && lastScreenH == Screen.height
            && lastSafeArea == safe)
            return;

        lastScreenW = Screen.width;
        lastScreenH = Screen.height;
        lastSafeArea = safe;

        if (Screen.width <= 0 || Screen.height <= 0)
            return;

        if (safe.width <= 0f || safe.height <= 0f)
            safe = new Rect(0f, 0f, Screen.width, Screen.height);

        float scaleFactor = rootCanvas != null && rootCanvas.scaleFactor > 0.0001f
            ? rootCanvas.scaleFactor
            : 1f;

        float leftInset = safe.xMin / scaleFactor;
        float rightInset = (Screen.width - safe.xMax) / scaleFactor;
        float bottomInset = safe.yMin / scaleFactor;
        float topInset = (Screen.height - safe.yMax) / scaleFactor;

        welcomeSafeAreaRect.anchorMin = Vector2.zero;
        welcomeSafeAreaRect.anchorMax = Vector2.one;
        welcomeSafeAreaRect.offsetMin = new Vector2(leftInset, bottomInset);
        welcomeSafeAreaRect.offsetMax = new Vector2(-rightInset, -topInset);

        if (welcomeAcceptBtnRect != null)
        {
            float safeCanvasWidth = Mathf.Max(320f, (Screen.width / scaleFactor) - leftInset - rightInset);
            float btnWidth = Mathf.Clamp(safeCanvasWidth * 0.82f, 300f, 940f);
            welcomeAcceptBtnRect.sizeDelta = new Vector2(btnWidth, 120f);
        }
    }

    private void ApplyTextStyle(
        TextMeshProUGUI tmp,
        string content,
        float fontSize,
        FontStyles style,
        Color color,
        TextAlignmentOptions alignment)
    {
        if (tmp == null) return;
        if (uiFont != null) tmp.font = uiFont;
        tmp.text = content ?? string.Empty;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
    }

    private void ApplyPillStyle(Image img, float targetHeight)
    {
        if (img == null) return;
        Sprite sp = capsuleSdfSprite != null ? capsuleSdfSprite : pillSprite;
        if (sp != null)
        {
            img.sprite = sp;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = Mathf.Clamp(256f / Mathf.Max(8f, targetHeight), 0.25f, 64f);
        }
        img.preserveAspect = false;
    }

    private static void ApplyCapsuleSlice(Image img, Sprite capsuleSprite, float targetHeight)
    {
        if (img == null || capsuleSprite == null) return;
        img.sprite = capsuleSprite;
        img.type = Image.Type.Sliced;
        img.preserveAspect = false;
        img.pixelsPerUnitMultiplier = Mathf.Clamp(256f / Mathf.Max(8f, targetHeight), 0.25f, 64f);
    }

    private static void ApplyCapsuleOutlineSlice(Image img, Sprite capsuleOutlineSprite, float targetHeight)
    {
        if (img == null || capsuleOutlineSprite == null) return;
        img.sprite = capsuleOutlineSprite;
        img.type = Image.Type.Sliced;
        img.preserveAspect = false;
        img.pixelsPerUnitMultiplier = Mathf.Clamp(256f / Mathf.Max(8f, targetHeight), 0.25f, 64f);
    }

    private static void ApplyRoundedCornerSlice(Image img, Sprite cardSprite, float targetCornerPx)
    {
        if (img == null || cardSprite == null) return;
        img.sprite = cardSprite;
        img.type = Image.Type.Sliced;
        img.preserveAspect = false;
        img.pixelsPerUnitMultiplier = Mathf.Clamp(44f / Mathf.Max(4f, targetCornerPx), 0.25f, 16f);
    }

    private void ApplyRoundedRectStyle(Image img, float ppuMultiplier)
    {
        if (img == null) return;
        Sprite sp = roundedCardSdfSprite != null ? roundedCardSdfSprite : roundedRectSprite;
        if (sp != null)
        {
            img.sprite = sp;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = ppuMultiplier;
        }
        img.preserveAspect = false;
    }

    private static Sprite CreateSdfRoundedCardSprite()
    {
        const int texSize = 512;
        const float texScale = 2f;
        const float texRadius = 88f;
        Texture2D t = CreateCrispUiTexture(texSize, texSize);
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
                float outD = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
                float inD = Mathf.Min(Mathf.Max(px, py), 0f);
                float a = ProStudioModalTheme.SdfEdgeCoverage(outD + inD - texRadius, 0.85f);
                pixels[rowOffset + x] = new Color(1f, 1f, 1f, a);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        Vector4 border = new Vector4(96f, 96f, 96f, 96f);
        return Sprite.Create(t, new Rect(0, 0, texSize, texSize), new Vector2(0.5f, 0.5f), 100f * texScale, 0, SpriteMeshType.FullRect, border);
    }

    private static Sprite CreateSdfRoundedCardOutlineSprite(float targetCornerPx, float uiStrokePx)
    {
        const int texSize = 512;
        const float texScale = 2f;
        const float texRadius = 88f;
        float ppuMult = Mathf.Clamp(44f / Mathf.Max(4f, targetCornerPx), 0.25f, 16f);
        float texThickness = Mathf.Max(2.0f, uiStrokePx * texScale * ppuMult);

        Texture2D t = CreateCrispUiTexture(texSize, texSize);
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
                float outD = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
                float inD = Mathf.Min(Mathf.Max(px, py), 0f);
                float sdf = outD + inD - texRadius;
                float outer = ProStudioModalTheme.SdfEdgeCoverage(sdf, 0.85f);
                float inner = 1f - ProStudioModalTheme.SdfEdgeCoverage(sdf + texThickness, 0.85f);
                pixels[rowOffset + x] = new Color(1f, 1f, 1f, outer * inner);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        Vector4 border = new Vector4(96f, 96f, 96f, 96f);
        return Sprite.Create(t, new Rect(0, 0, texSize, texSize), new Vector2(0.5f, 0.5f), 100f * texScale, 0, SpriteMeshType.FullRect, border);
    }

    private static Sprite CreateSdfCapsuleSprite()
    {
        const int texSize = 512;
        const float texScale = 2f;
        const float texRadius = 246f;
        Texture2D t = CreateCrispUiTexture(texSize, texSize);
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
                float outD = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + py * py);
                float a = ProStudioModalTheme.SdfEdgeCoverage(outD - texRadius, 0.85f);
                pixels[rowOffset + x] = new Color(1f, 1f, 1f, a);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        Vector4 border = new Vector4(252f, 0f, 252f, 0f);
        return Sprite.Create(t, new Rect(0, 0, texSize, texSize), new Vector2(0.5f, 0.5f), 100f * texScale, 0, SpriteMeshType.FullRect, border);
    }

    private static Sprite CreateSdfCapsuleOutlineSprite(float targetHeight, float uiStrokePx)
    {
        const int size = 512;
        const float texScale = 2f;
        float ppuMult = Mathf.Clamp(256f / Mathf.Max(8f, targetHeight), 0.25f, 64f);
        float texThickness = Mathf.Max(2.2f, uiStrokePx * texScale * ppuMult);

        Texture2D t = CreateCrispUiTexture(size, size);
        Color[] pixels = new Color[size * size];
        float half = (size - 1) * 0.5f;
        const float boxHalfX = 6.5f;
        const float radius = 246f;
        for (int y = 0; y < size; y++)
        {
            int rowOffset = y * size;
            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Abs(x - half) - boxHalfX;
                float py = Mathf.Abs(y - half);
                float outD = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + py * py);
                float sdf = outD - radius;
                float outer = ProStudioModalTheme.SdfEdgeCoverage(sdf, 0.85f);
                float inner = 1f - ProStudioModalTheme.SdfEdgeCoverage(sdf + texThickness, 0.85f);
                pixels[rowOffset + x] = new Color(1f, 1f, 1f, outer * inner);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        Vector4 border = new Vector4(252f, 0f, 252f, 0f);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f * texScale, 0, SpriteMeshType.FullRect, border);
    }

    private static Sprite CreateFallbackStarSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float outerR = size * 0.44f;
        float innerR = size * 0.20f;

        Vector2[] poly = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float angle = (i * 36f - 90f) * Mathf.Deg2Rad;
            float r = (i % 2 == 0) ? outerR : innerR;
            poly[i] = new Vector2(center.x + Mathf.Cos(angle) * r, center.y - Mathf.Sin(angle) * r);
        }

        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool inside = false;
                for (int i = 0, j = 9; i < 10; j = i++)
                {
                    if (((poly[i].y > y) != (poly[j].y > y)) &&
                        (x < (poly[j].x - poly[i].x) * (y - poly[i].y) / (poly[j].y - poly[i].y + 1e-6f) + poly[i].x))
                    {
                        inside = !inside;
                    }
                }
                pixels[y * size + x] = inside ? Color.white : Color.clear;
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    // ── Procedural Sprites for Challenge Unlock Modal ──────────────────

    private static Texture2D CreateCrispUiTexture(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        return tex;
    }

    private static Sprite CreateVerticalTwoStopGradientSprite(int w, int h, Color topCol, Color bottomCol)
    {
        Texture2D t = CreateCrispUiTexture(w, h);
        Color[] pixels = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = y / (float)Mathf.Max(1, h - 1);
            Color c = Color.Lerp(bottomCol, topCol, v);
            for (int x = 0; x < w; x++)
                pixels[y * w + x] = c;
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateVerticalThreeStopGradientSprite(
        int w, int h, Color topCol, Color midCol, Color bottomCol)
    {
        Texture2D t = CreateCrispUiTexture(w, h);
        Color[] pixels = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = y / (float)Mathf.Max(1, h - 1); // 0 = bottom, 1 = top
            Color c = v < 0.5f
                ? Color.Lerp(bottomCol, midCol, v * 2f)
                : Color.Lerp(midCol, topCol, (v - 0.5f) * 2f);
            for (int x = 0; x < w; x++)
                pixels[y * w + x] = c;
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateDiagonalThreeStopGradientSprite(
        int w, int h, Color topLeftCol, Color midCol, Color bottomRightCol)
    {
        Texture2D t = CreateCrispUiTexture(w, h);
        Color[] pixels = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            float vy = 1f - (y / (float)Mathf.Max(1, h - 1));
            for (int x = 0; x < w; x++)
            {
                float vx = x / (float)Mathf.Max(1, w - 1);
                float g = Mathf.Clamp01((vx + vy) * 0.5f);
                pixels[y * w + x] = g < 0.5f
                    ? Color.Lerp(topLeftCol, midCol, g * 2f)
                    : Color.Lerp(midCol, bottomRightCol, (g - 0.5f) * 2f);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateDiagonalRoundedSprite(
        int size, float radius, Color topLeftCol, Color bottomRightCol)
    {
        Texture2D t = CreateCrispUiTexture(size, size);
        Color[] pixels = new Color[size * size];
        float half = (size - 1) * 0.5f;
        float boxHalf = Mathf.Max(1f, half - 1.5f - radius);
        for (int y = 0; y < size; y++)
        {
            float vy = 1f - (y / (float)Mathf.Max(1, size - 1));
            for (int x = 0; x < size; x++)
            {
                float vx = x / (float)Mathf.Max(1, size - 1);
                float px = Mathf.Abs(x - half) - boxHalf;
                float py = Mathf.Abs(y - half) - boxHalf;
                float outD = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
                float inD = Mathf.Min(Mathf.Max(px, py), 0f);
                float a = ProStudioModalTheme.SdfEdgeCoverage(outD + inD - radius, 0.85f);
                Color c = Color.Lerp(topLeftCol, bottomRightCol, (vx + vy) * 0.5f);
                c.a = a;
                pixels[y * size + x] = c;
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateSdfRoundedBoxSprite(int size, float radius, Color fillCol)
    {
        Texture2D t = CreateCrispUiTexture(size, size);
        Color[] pixels = new Color[size * size];
        float half = (size - 1) * 0.5f;
        float boxHalf = Mathf.Max(1f, half - 2f - radius);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Abs(x - half) - boxHalf;
                float py = Mathf.Abs(y - half) - boxHalf;
                float outD = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
                float inD = Mathf.Min(Mathf.Max(px, py), 0f);
                float a = ProStudioModalTheme.SdfEdgeCoverage(outD + inD - radius, 0.85f);
                pixels[y * size + x] = new Color(fillCol.r, fillCol.g, fillCol.b, fillCol.a * a);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        float b = Mathf.Min(radius + 4f, (size - 4f) * 0.5f);
        Vector4 border = new Vector4(b, b, b, b);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }

    private static Sprite CreateSdfRoundedOutlineSprite(int size, float radius, float thickness)
    {
        Texture2D t = CreateCrispUiTexture(size, size);
        Color[] pixels = new Color[size * size];
        float half = (size - 1) * 0.5f;
        float boxHalf = Mathf.Max(1f, half - 2f - radius);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Abs(x - half) - boxHalf;
                float py = Mathf.Abs(y - half) - boxHalf;
                float outD = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
                float inD = Mathf.Min(Mathf.Max(px, py), 0f);
                float sdf = outD + inD - radius; // <= 0 inside
                float outerA = ProStudioModalTheme.SdfEdgeCoverage(sdf, 0.85f);
                float innerA = 1f - ProStudioModalTheme.SdfEdgeCoverage(sdf + thickness, 0.85f);
                float a = outerA * innerA;
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        float b = Mathf.Min(radius + 4f, (size - 4f) * 0.5f);
        Vector4 border = new Vector4(b, b, b, b);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }

    private static Sprite CreateRadialSoftGlowSprite(int size)
    {
        Texture2D t = CreateCrispUiTexture(size, size);
        Color[] pixels = new Color[size * size];
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float maxR = size * 0.48f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center);
                float norm = Mathf.Clamp01(1f - d / maxR);
                float a = Mathf.Pow(norm, 2.2f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateDiagonalCircleGradientSprite(int size, Color topLeftCol, Color bottomRightCol)
    {
        Texture2D t = CreateCrispUiTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.5f / size;
        for (int y = 0; y < size; y++)
        {
            float vy = 1f - (y / (float)(size - 1));
            for (int x = 0; x < size; x++)
            {
                float vx = x / (float)(size - 1);
                float nx = vx * 2f - 1f;
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float a = ProStudioModalTheme.SdfEdgeCoverage(r - 0.96f, aa);
                Color c = Color.Lerp(topLeftCol, bottomRightCol, (vx + vy) * 0.5f);
                c.a = a;
                pixels[y * size + x] = c;
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateCircleOutlineRingSprite(int size, float innerNorm)
    {
        Texture2D t = CreateCrispUiTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.5f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float outer = ProStudioModalTheme.SdfEdgeCoverage(r - 0.97f, aa);
                float inner = 1f - ProStudioModalTheme.SdfEdgeCoverage(r - innerNorm, aa);
                pixels[y * size + x] = new Color(1f, 1f, 1f, outer * inner);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateHorizontalShimmerSprite(int w, int h)
    {
        Texture2D t = CreateCrispUiTexture(w, h);
        Color[] pixels = new Color[w * h];
        for (int x = 0; x < w; x++)
        {
            float u = x / (float)Mathf.Max(1, w - 1);
            float wave = Mathf.Sin(u * Mathf.PI);
            float a = (x == 0 || x == w - 1) ? 0f : Mathf.Pow(Mathf.Clamp01(wave), 2.1f) * 0.45f;
            Color c = new Color(1f, 1f, 1f, a);
            for (int y = 0; y < h; y++)
                pixels[y * w + x] = c;
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateGoldenTrophySprite(int size)
    {
        Texture2D t = CreateCrispUiTexture(size, size);
        Color[] pixels = new Color[size * size];

        Color cupTop = new Color(0.996f, 0.976f, 0.765f);    // #FEF9C3
        Color cupMid = new Color(0.980f, 0.800f, 0.082f);    // #FACC15
        Color cupBottom = new Color(0.918f, 0.345f, 0.047f); // #EA580C
        Color handleCol = new Color(0.992f, 0.878f, 0.278f); // #FDE047
        Color stemCol = new Color(0.961f, 0.620f, 0.043f);   // #F59E0B
        Color baseCol = new Color(0.996f, 0.941f, 0.541f);   // #FEF08A

        // 5-point star centered in cup at (20, 16.6)
        Vector2[] starPoly = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float ang = -Mathf.PI * 0.5f + i * (Mathf.PI / 5f);
            float r = (i % 2 == 0) ? 4.65f : 2.05f;
            starPoly[i] = new Vector2(20f + Mathf.Cos(ang) * r, 16.6f + Mathf.Sin(ang) * r);
        }

        float aa = 40f / size * 1.4f;
        for (int y = 0; y < size; y++)
        {
            float sy = (1f - y / (float)(size - 1)) * 40f; // SVG y: 0..40 top->bottom
            for (int x = 0; x < size; x++)
            {
                float sx = (x / (float)(size - 1)) * 40f;
                Vector2 p = new Vector2(sx, sy);

                // Cup SDF: upper box x in [10,30], y in [7.5,16.8], lower bowl ellipse centered at (20, 16.8) rx=10, ry=10.2
                float cupUpper = Mathf.Max(Mathf.Abs(sx - 20f) - 10f, Mathf.Max(7.5f - sy, sy - 16.8f));
                float ex = (sx - 20f) / 10f;
                float ey = (sy - 16.8f) / 10.2f;
                float bowlDist = (Mathf.Sqrt(ex * ex + ey * ey) - 1f) * 10f;
                float cupLower = Mathf.Max(bowlDist, 16.8f - sy);
                float cupSdf = Mathf.Min(cupUpper, cupLower);

                // Handles SDF (curved left & right loops outside cup)
                float handleDist = EvaluateTrophyHandleDistance(Mathf.Abs(sx - 20f), sy);
                float handleSdf = handleDist - 1.35f;

                // Stem SDF: x in [17.4, 22.6], y in [26.4, 31.0]
                float stemSdf = Mathf.Max(Mathf.Abs(sx - 20f) - 2.6f, Mathf.Max(26.4f - sy, sy - 31.0f));

                // Pedestal SDF: pill x in [12, 28], y in [30.4, 34.2], radius 1.9
                float pedClampedX = Mathf.Clamp(sx, 13.9f, 26.1f);
                float pedSdf = Vector2.Distance(p, new Vector2(pedClampedX, 32.3f)) - 1.9f;

                float bodySdf = Mathf.Min(cupSdf, Mathf.Min(handleSdf, Mathf.Min(stemSdf, pedSdf)));
                float bodyA = Mathf.Clamp01((-bodySdf) / aa);
                if (bodyA <= 0f)
                {
                    pixels[y * size + x] = Color.clear;
                    continue;
                }

                // Determine top-most layer color
                Color col = cupMid;
                if (pedSdf <= 0.1f && pedSdf <= stemSdf && pedSdf <= cupSdf)
                {
                    col = baseCol;
                }
                else if (stemSdf <= 0.1f && stemSdf <= cupSdf)
                {
                    col = stemCol;
                }
                else if (cupSdf <= handleSdf + 0.15f)
                {
                    float gradT = Mathf.Clamp01((sy - 7.5f) / 19.5f);
                    col = gradT < 0.48f
                        ? Color.Lerp(cupTop, cupMid, gradT / 0.48f)
                        : Color.Lerp(cupMid, cupBottom, (gradT - 0.48f) / 0.52f);

                    // Crisp white center star emblem
                    float starSdf = SignedDistToPoly(p, starPoly);
                    float starA = Mathf.Clamp01((-starSdf) / (aa * 0.85f));
                    if (starA > 0f)
                        col = Color.Lerp(col, Color.white, starA);
                }
                else
                {
                    col = handleCol;
                }

                col.a = bodyA;
                pixels[y * size + x] = col;
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static float EvaluateTrophyHandleDistance(float axFromCenter, float sy)
    {
        // Right-half SVG coords relative to center (20): (10,11) -> (13.8, 11) -> (13.8, 16.2) -> (11.6, 19.4) -> (7.4, 20.8)
        Vector2 p = new Vector2(axFromCenter, sy);
        float d = float.MaxValue;
        d = Mathf.Min(d, DistPointToSeg(p, new Vector2(10.0f, 11.0f), new Vector2(13.2f, 11.0f)));
        d = Mathf.Min(d, DistPointToSeg(p, new Vector2(13.2f, 11.0f), new Vector2(13.8f, 13.8f)));
        d = Mathf.Min(d, DistPointToSeg(p, new Vector2(13.8f, 13.8f), new Vector2(13.0f, 17.2f)));
        d = Mathf.Min(d, DistPointToSeg(p, new Vector2(13.0f, 17.2f), new Vector2(10.8f, 19.6f)));
        d = Mathf.Min(d, DistPointToSeg(p, new Vector2(10.8f, 19.6f), new Vector2(7.4f, 20.8f)));
        return d;
    }

    private static Sprite CreateUnlockedPadlockSprite(int size)
    {
        Texture2D t = CreateCrispUiTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                Vector2 p = new Vector2(nx, ny);

                // Rounded lock body: x in [-0.48, 0.48], y in [-0.62, 0.04], radius 0.14
                float bx = Mathf.Abs(nx) - 0.34f;
                float by = Mathf.Abs(ny + 0.29f) - 0.19f;
                float bodySdf = Mathf.Sqrt(Mathf.Max(bx, 0f) * Mathf.Max(bx, 0f) + Mathf.Max(by, 0f) * Mathf.Max(by, 0f))
                    + Mathf.Min(Mathf.Max(bx, by), 0f) - 0.14f;

                // Keyhole cutout inside body
                float holeCircle = Vector2.Distance(p, new Vector2(0f, -0.22f)) - 0.085f;
                float holeSlot = DistPointToSeg(p, new Vector2(0f, -0.22f), new Vector2(0f, -0.40f)) - 0.045f;
                float holeSdf = Mathf.Min(holeCircle, holeSlot);
                float bodyCutSdf = Mathf.Max(bodySdf, -holeSdf);

                // Unlocked shackle (shifted left/up and open on right side!)
                float leftPost = DistPointToSeg(p, new Vector2(-0.26f, 0.02f), new Vector2(-0.26f, 0.34f)) - 0.075f;
                Vector2 arcCenter = new Vector2(0.01f, 0.34f);
                Vector2 dArc = p - arcCenter;
                float ang = Mathf.Atan2(dArc.y, dArc.x);
                float arcSdf = (ang >= -0.05f && ang <= Mathf.PI + 0.05f)
                    ? Mathf.Abs(dArc.magnitude - 0.27f) - 0.075f
                    : 1f;
                // Short open tip on right at (0.28, 0.34 -> 0.24)
                float rightTip = DistPointToSeg(p, new Vector2(0.28f, 0.34f), new Vector2(0.28f, 0.24f)) - 0.075f;
                float shackleSdf = Mathf.Min(leftPost, Mathf.Min(arcSdf, rightTip));

                float finalSdf = Mathf.Min(bodyCutSdf, shackleSdf);
                float a = Mathf.Clamp01((-finalSdf) / aa);
                pixels[y * size + x] = a > 0f ? new Color(1f, 1f, 1f, a) : Color.clear;
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateFourPointSparkleSprite(int size)
    {
        Texture2D t = CreateCrispUiTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = Mathf.Abs((x / (float)(size - 1)) * 2f - 1f);
                float ny = Mathf.Abs((y / (float)(size - 1)) * 2f - 1f);
                float d = Mathf.Pow(nx, 0.58f) + Mathf.Pow(ny, 0.58f) - 0.92f;
                float a = Mathf.Clamp01((-d) / aa);
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateCloseXSprite(int size)
    {
        Texture2D t = CreateCrispUiTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x / (float)(size - 1)) * 2f - 1f, (y / (float)(size - 1)) * 2f - 1f);
                float d1 = DistPointToSeg(p, new Vector2(-0.46f, -0.46f), new Vector2(0.46f, 0.46f)) - 0.11f;
                float d2 = DistPointToSeg(p, new Vector2(-0.46f, 0.46f), new Vector2(0.46f, -0.46f)) - 0.11f;
                float a = Mathf.Clamp01((-Mathf.Min(d1, d2)) / aa);
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateArrowRightSprite(int size)
    {
        Texture2D t = CreateCrispUiTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x / (float)(size - 1)) * 2f - 1f, (y / (float)(size - 1)) * 2f - 1f);
                float shaft = DistPointToSeg(p, new Vector2(-0.58f, 0f), new Vector2(0.52f, 0f)) - 0.105f;
                float topHead = DistPointToSeg(p, new Vector2(0.12f, 0.44f), new Vector2(0.56f, 0f)) - 0.105f;
                float botHead = DistPointToSeg(p, new Vector2(0.12f, -0.44f), new Vector2(0.56f, 0f)) - 0.105f;
                float d = Mathf.Min(shaft, Mathf.Min(topHead, botHead));
                float a = Mathf.Clamp01((-d) / aa);
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateClockGlyphSprite(int size)
    {
        Texture2D t = CreateCrispUiTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x / (float)(size - 1)) * 2f - 1f, (y / (float)(size - 1)) * 2f - 1f);
                float disc = p.magnitude - 0.72f;
                float hand1 = DistPointToSeg(p, new Vector2(0f, 0f), new Vector2(0f, 0.42f)) - 0.085f;
                float hand2 = DistPointToSeg(p, new Vector2(0f, 0f), new Vector2(0.32f, -0.16f)) - 0.085f;
                float cut = Mathf.Min(hand1, hand2);
                float d = Mathf.Max(disc, -cut);
                float a = Mathf.Clamp01((-d) / aa);
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateShieldCheckGlyphSprite(int size)
    {
        Texture2D t = CreateCrispUiTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        Vector2[] shieldPoly =
        {
            new Vector2(0f, 0.78f),
            new Vector2(0.62f, 0.56f),
            new Vector2(0.58f, -0.06f),
            new Vector2(0.36f, -0.48f),
            new Vector2(0f, -0.78f),
            new Vector2(-0.36f, -0.48f),
            new Vector2(-0.58f, -0.06f),
            new Vector2(-0.62f, 0.56f)
        };

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x / (float)(size - 1)) * 2f - 1f, (y / (float)(size - 1)) * 2f - 1f);
                float shield = SignedDistToPoly(p, shieldPoly) - 0.04f;
                float c1 = DistPointToSeg(p, new Vector2(-0.26f, -0.02f), new Vector2(-0.06f, -0.22f)) - 0.08f;
                float c2 = DistPointToSeg(p, new Vector2(-0.06f, -0.22f), new Vector2(0.30f, 0.18f)) - 0.08f;
                float check = Mathf.Min(c1, c2);
                float d = Mathf.Max(shield, -check);
                float a = Mathf.Clamp01((-d) / aa);
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateCalendarStarGlyphSprite(int size)
    {
        Texture2D t = CreateCrispUiTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        Vector2[] starPoly = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float ang = Mathf.PI * 0.5f + i * (Mathf.PI / 5f);
            float r = (i % 2 == 0) ? 0.34f : 0.15f;
            starPoly[i] = new Vector2(Mathf.Cos(ang) * r, -0.14f + Mathf.Sin(ang) * r);
        }

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x / (float)(size - 1)) * 2f - 1f, (y / (float)(size - 1)) * 2f - 1f);
                float bx = Mathf.Abs(p.x) - 0.52f;
                float by = Mathf.Abs(p.y + 0.06f) - 0.44f;
                float body = Mathf.Sqrt(Mathf.Max(bx, 0f) * Mathf.Max(bx, 0f) + Mathf.Max(by, 0f) * Mathf.Max(by, 0f))
                    + Mathf.Min(Mathf.Max(bx, by), 0f) - 0.14f;
                float pin1 = DistPointToSeg(p, new Vector2(-0.32f, 0.50f), new Vector2(-0.32f, 0.72f)) - 0.08f;
                float pin2 = DistPointToSeg(p, new Vector2(0.32f, 0.50f), new Vector2(0.32f, 0.72f)) - 0.08f;
                float baseShape = Mathf.Min(body, Mathf.Min(pin1, pin2));

                float headerLine = DistPointToSeg(p, new Vector2(-0.56f, 0.30f), new Vector2(0.56f, 0.30f)) - 0.05f;
                float star = SignedDistToPoly(p, starPoly);
                float cut = Mathf.Min(headerLine, star);
                float d = Mathf.Max(baseShape, -cut);
                float a = Mathf.Clamp01((-d) / aa);
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateTicketGlyphSprite(int size)
    {
        Texture2D t = CreateCrispUiTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x / (float)(size - 1)) * 2f - 1f, (y / (float)(size - 1)) * 2f - 1f);
                // Slight tilt for lively ticket silhouette
                float rx = p.x * 0.94f + p.y * 0.34f;
                float ry = -p.x * 0.34f + p.y * 0.94f;
                float bx = Mathf.Abs(rx) - 0.62f;
                float by = Mathf.Abs(ry) - 0.34f;
                float ticketBox = Mathf.Sqrt(Mathf.Max(bx, 0f) * Mathf.Max(bx, 0f) + Mathf.Max(by, 0f) * Mathf.Max(by, 0f))
                    + Mathf.Min(Mathf.Max(bx, by), 0f) - 0.10f;

                float notchLeft = Vector2.Distance(new Vector2(rx, ry), new Vector2(-0.74f, 0f)) - 0.16f;
                float notchRight = Vector2.Distance(new Vector2(rx, ry), new Vector2(0.74f, 0f)) - 0.16f;
                float stubLine = (Mathf.Abs(rx + 0.18f) < 0.055f && Mathf.Abs(ry) < 0.34f && Mathf.Sin(ry * 26f) > 0f)
                    ? -0.02f : 1f;
                float d = Mathf.Max(ticketBox, -Mathf.Min(notchLeft, Mathf.Min(notchRight, stubLine)));
                float a = Mathf.Clamp01((-d) / aa);
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static float DistPointToSeg(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        if (lenSq <= 0.000001f)
            return Vector2.Distance(p, a);
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
        return Vector2.Distance(p, a + ab * t);
    }

    private static float SignedDistToPoly(Vector2 p, Vector2[] poly)
    {
        bool inside = false;
        float minDist = float.MaxValue;
        int n = poly.Length;
        for (int i = 0, j = n - 1; i < n; j = i++)
        {
            Vector2 a = poly[i];
            Vector2 b = poly[j];
            minDist = Mathf.Min(minDist, DistPointToSeg(p, a, b));
            if (((a.y > p.y) != (b.y > p.y)) &&
                (p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y + 1e-6f) + a.x))
            {
                inside = !inside;
            }
        }
        return inside ? -minDist : minDist;
    }
}
