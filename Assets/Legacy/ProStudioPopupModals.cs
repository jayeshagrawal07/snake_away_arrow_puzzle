using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Standalone UI controller for:
/// 1) Level Cleared / Victory celebration overlay,
/// 2) Game Paused popup,
/// 3) Profile Settings popup, and
/// 4) Play with Friends (Coming Soon) popup.
/// Composes shared Royal Blue theme visuals and interactive controls from <see cref="ProStudioModalKit"/>.
/// </summary>
public sealed class ProStudioPopupModals : MonoBehaviour
{
    public struct VictoryModalData
    {
        public bool isChallengeMode;
        public bool isZeroHeartsMode;
        public string clearedPillLabel;
        public string headlinePraise;
        public int earnedCoins;
        public int currentCoinBalance;
        public int heartsLeft;
        public int maxHearts;
        public int litStars;
        public string challengeRewardNote;
        public string nextGoalLabel;
        public float nextGoalProgress01;
        public string doubleCoinsBtnLabel;
        public string nextButtonLabel;
    }

    private sealed class DisableRelay : MonoBehaviour
    {
        public Action onDisabled;
        private void OnDisable() => onDisabled?.Invoke();
    }

    private Canvas rootCanvas;
    private TMP_FontAsset uiFont;
    private Sprite crownAssetSprite;
    private Action onHapticTap;
    private bool isInitialized;

    // Victory Modal References
    private GameObject victoryRootObj;
    private CanvasGroup victoryCanvasGroup;
    private RectTransform victoryScreenRaysRect;
    private RectTransform victorySecondaryRaysRect;
    private RectTransform victoryCoreGlowRect;
    private Image victoryCoreGlowImage;
    private RectTransform victorySafeTopBarRect;
    private RectTransform victoryTopCoinPillRect;
    private TextMeshProUGUI victoryTopCoinText;
    private Button victoryHomeButton;

    private RectTransform victoryStageAreaRect;
    private RectTransform victoryCrestSlotRect;
    private static readonly Color SoftControlShadowColor = new Color(0.010f, 0.040f, 0.160f, 0.26f);

    private RectTransform victoryCrestVisualRect;
    private CanvasGroup victoryCrestCanvasGroup;
    private RectTransform victoryCrownHaloRect;
    private Image victoryCrownHaloImage;

    private readonly RectTransform[] victoryStarRects = new RectTransform[3];
    private readonly Image[] victoryStarImages = new Image[3];
    private readonly CanvasGroup[] victoryStarCanvasGroups = new CanvasGroup[3];
    private readonly Sprite[] victoryLitStarSprites = new Sprite[3];
    private Sprite victoryUnlitStarSprite;

    private RectTransform victoryTitleVisualRect;
    private CanvasGroup victoryTitleCanvasGroup;
    private TextMeshProUGUI victoryClearedPillText;
    private TextMeshProUGUI victoryHeadlineText;

    private RectTransform victoryCardVisualRect;
    private CanvasGroup victoryCardCanvasGroup;
    private RectTransform victoryRewardCardRect;
    private TextMeshProUGUI victoryRewardAmountText;
    private GameObject victoryStatusShieldObj;
    private TextMeshProUGUI victoryStatusLeftText;
    private TextMeshProUGUI victoryStatusRightText;
    private GameObject victoryStatusHeartObj;

    private RectTransform victoryBottomActionsRect;
    private RectTransform victoryCtaVisualRect;
    private CanvasGroup victoryCtaCanvasGroup;
    private Button victoryWatchAdButton;
    private Image victoryWatchAdLipImage;
    private Image victoryWatchAdFaceImage;
    private Image victoryWatchAdGradImage;
    private Image victoryWatchAdBadgeBgImage;
    private Image victoryWatchAdIconImage;
    private TextMeshProUGUI victoryWatchAdLabelText;
    private RectTransform victoryWatchAdRowRect;
    private RectTransform victoryWatchAdShimmerRect;

    private Button victoryNextButton;
    private RectTransform victoryNextRowRect;
    private GameObject victoryNextLeftArrowObj;
    private GameObject victoryNextRightArrowObj;
    private TextMeshProUGUI victoryNextLabelText;

    private struct VictoryRibbonParticle
    {
        public RectTransform rect;
        public Image image;
        public Vector2 pos;
        public Vector2 vel;
        public float rotDeg;
        public float vRotDeg;
        public float tilt;
        public float vTilt;
        public float swayPhase;
        public float swaySpeed;
        public float swayAmp;
        public Color frontCol;
        public Color backCol;
        public float baseAlpha;
    }

    private RectTransform victoryConfettiContainer;
    private readonly List<VictoryRibbonParticle> ribbonParticles = new List<VictoryRibbonParticle>();
    private float ribbonShowerElapsed;
    private float ribbonEmitAccumulator;
    private bool isRibbonShowerActive;

    private struct VictoryAmbientMote
    {
        public RectTransform rect;
        public Image image;
        public Vector2 basePos;
        public float yOffset;
        public float speedY;
        public float swayAmp;
        public float swaySpeed;
        public float swayPhase;
        public float twinklePhase;
        public float twinkleSpeed;
        public float baseAlpha;
        public float baseScale;
        public float rotSpeed;
        public bool isSparkle;
    }

    private RectTransform victoryAmbientContainer;
    private readonly List<VictoryAmbientMote> ambientMotes = new List<VictoryAmbientMote>();

    private Sprite victoryGoldGradSprite;
    private Sprite victoryEmeraldGradSprite;

    private Action onVictoryDoubleCoins;
    private Action onVictoryNext;
    private Action onVictoryHome;

    private float victoryAnimTime;
    private int victoryEarnedCoinsStart;
    private int victoryEarnedCoinsTarget;
    private bool isVictoryRewardCounting;
    private float victoryRewardCountElapsed;
    private int victoryCurrentDisplayedBalance;
    private int victoryBalanceStart;
    private int victoryTargetBalance;
    private bool isVictoryBalanceAnimating;
    private float victoryBalanceAnimElapsed;
    private float victoryCoinPillPulseTimer;
    private float victoryCtaWidth = 920f;
    private int victoryLastLayoutW = -1;
    private int victoryLastLayoutH = -1;
    private Rect victoryLastSafeArea;

    // Pause Modal References (composed with ProStudioModalKit)
    private ProStudioModalDialogController pauseDialog;
    private GameObject pauseTrayObj;
    private LayoutElement pauseTrayLayout;
    private RectTransform pauseChevronRect;
    private Button pauseSoundChipBtn;
    private Image pauseSoundChipBg;
    private Image pauseSoundChipOutline;
    private Image pauseSoundChipIcon;
    private TextMeshProUGUI pauseSoundChipLabel;
    private Button pauseHapticsChipBtn;
    private Image pauseHapticsChipBg;
    private Image pauseHapticsChipOutline;
    private Image pauseHapticsChipIcon;
    private TextMeshProUGUI pauseHapticsChipLabel;

    private Action onPauseResume;
    private Action onPauseRestart;
    private Action<bool> onPauseSoundToggled;
    private Action<bool> onPauseHapticsToggled;
    private Action onPauseMainMenu;

    private bool pauseSoundEnabled = true;
    private bool pauseHapticsEnabled = true;
    private bool isPauseSettingsExpanded;
    private float pauseChevronCurrentAngle;

    // Profile Settings Modal References (composed with ProStudioModalKit)
    private ProStudioModalDialogController settingsDialog;
    private ProStudioSwitchRowRefs settingsSoundToggle;
    private ProStudioSwitchRowRefs settingsHapticsToggle;

    private Action<bool> onSettingsSoundToggled;
    private Action<bool> onSettingsHapticsToggled;
    private Action onSettingsMainMenu;
    private Action onSettingsClose;

    private bool settingsSoundEnabled = true;
    private bool settingsHapticsEnabled = true;

    // Play With Friends ("Coming Soon") Modal References (composed with ProStudioModalKit)
    private ProStudioModalDialogController comingSoonDialog;
    private Action onComingSoonClose;

    public GameObject VictoryRootObject => victoryRootObj;
    public GameObject PauseRootObject => pauseDialog != null ? pauseDialog.RootObject : null;
    public GameObject SettingsRootObject => settingsDialog != null ? settingsDialog.RootObject : null;
    public GameObject MultiplayerRootObject => comingSoonDialog != null ? comingSoonDialog.RootObject : null;

    public void Initialize(
        Transform canvasTransform,
        TMP_FontAsset font,
        Action hapticCallback,
        Sprite crownSprite = null)
    {
        if (canvasTransform == null)
            return;

        rootCanvas = canvasTransform.GetComponent<Canvas>();
        uiFont = font != null ? font : TMP_Settings.defaultFontAsset;
        onHapticTap = hapticCallback;
        crownAssetSprite = crownSprite;

        if (!isInitialized)
        {
            BuildVictoryPopup(canvasTransform);
            BuildPausePopup(canvasTransform);
            BuildSettingsPopup(canvasTransform);
            BuildComingSoonPopup(canvasTransform);
            isInitialized = true;
        }
    }

    // Public Presentation API

    public void ShowVictoryModal(
        VictoryModalData data,
        Action onDoubleCoinsClicked,
        Action onNextClicked,
        Action onHomeClicked = null)
    {
        if (!isInitialized || victoryRootObj == null)
            return;

        onVictoryDoubleCoins = onDoubleCoinsClicked;
        onVictoryNext = onNextClicked;
        onVictoryHome = onHomeClicked;

        if (victoryClearedPillText != null)
            victoryClearedPillText.text = string.IsNullOrEmpty(data.clearedPillLabel)
                ? "LEVEL CLEARED"
                : data.clearedPillLabel.ToUpperInvariant();

        if (victoryHeadlineText != null)
            victoryHeadlineText.text = string.IsNullOrEmpty(data.headlinePraise) ? "Masterful!" : data.headlinePraise;

        victoryCurrentDisplayedBalance = Mathf.Max(0, data.currentCoinBalance);
        victoryBalanceStart = victoryCurrentDisplayedBalance;
        victoryTargetBalance = victoryCurrentDisplayedBalance;
        isVictoryBalanceAnimating = false;
        victoryBalanceAnimElapsed = 0f;
        victoryCoinPillPulseTimer = 0f;
        if (victoryTopCoinPillRect != null)
            victoryTopCoinPillRect.localScale = Vector3.one;
        if (victoryTopCoinText != null)
            victoryTopCoinText.text = victoryCurrentDisplayedBalance.ToString("N0", CultureInfo.InvariantCulture);

        victoryEarnedCoinsStart = 0;
        victoryEarnedCoinsTarget = Mathf.Max(0, data.earnedCoins);
        victoryRewardCountElapsed = 0f;
        isVictoryRewardCounting = victoryEarnedCoinsTarget > 0;
        if (victoryRewardAmountText != null)
            victoryRewardAmountText.text = isVictoryRewardCounting ? "+0" : $"+{victoryEarnedCoinsTarget}";

        int maxH = Mathf.Clamp(data.maxHearts, 1, 3);
        int leftH = Mathf.Clamp(data.heartsLeft, 0, maxH);
        if (data.isZeroHeartsMode)
        {
            if (victoryStatusShieldObj != null) victoryStatusShieldObj.SetActive(true);
            if (victoryStatusHeartObj != null) victoryStatusHeartObj.SetActive(false);
            if (victoryStatusLeftText != null) victoryStatusLeftText.text = "Flawless";
            if (victoryStatusRightText != null)
                victoryStatusRightText.text = ExtractConciseZeroHeartsBoosterLabel(data.challengeRewardNote);
        }
        else
        {
            if (victoryStatusShieldObj != null) victoryStatusShieldObj.SetActive(false);
            if (victoryStatusHeartObj != null) victoryStatusHeartObj.SetActive(true);
            if (victoryStatusLeftText != null)
            {
                if (data.isChallengeMode)
                    victoryStatusLeftText.text = leftH >= maxH ? "Flawless" : (leftH == 2 ? "Great" : "Cleared");
                else
                    victoryStatusLeftText.text = leftH >= 3 ? "Flawless" : (leftH == 2 ? "Great" : "Cleared");
            }
            if (victoryStatusRightText != null)
                victoryStatusRightText.text = $"{leftH}/{maxH}";
        }

        if (victoryWatchAdButton != null)
            victoryWatchAdButton.interactable = true;
        if (victoryWatchAdLipImage != null)
            victoryWatchAdLipImage.color = ProStudioModalTheme.GoldLipColor;
        if (victoryWatchAdFaceImage != null)
            victoryWatchAdFaceImage.color = new Color(0.984f, 0.749f, 0.141f);
        if (victoryWatchAdGradImage != null && victoryGoldGradSprite != null)
            victoryWatchAdGradImage.sprite = victoryGoldGradSprite;
        if (victoryWatchAdShimmerRect != null)
        {
            victoryWatchAdShimmerRect.gameObject.SetActive(true);
            victoryWatchAdShimmerRect.anchoredPosition = new Vector2(-victoryCtaWidth * 0.78f, 0f);
        }
        Color warmInk = new Color(0.110f, 0.098f, 0.090f);
        if (victoryWatchAdBadgeBgImage != null)
            victoryWatchAdBadgeBgImage.color = warmInk;
        if (victoryWatchAdIconImage != null)
            victoryWatchAdIconImage.color = new Color(0.984f, 0.749f, 0.141f);
        if (victoryWatchAdLabelText != null)
        {
            victoryWatchAdLabelText.color = warmInk;
            victoryWatchAdLabelText.text = string.IsNullOrEmpty(data.doubleCoinsBtnLabel)
                ? $"Claim 2x Coins (+{data.earnedCoins * 2})"
                : data.doubleCoinsBtnLabel;
        }

        if (victoryNextLabelText != null)
            victoryNextLabelText.text = string.IsNullOrEmpty(data.nextButtonLabel) ? "Continue" : data.nextButtonLabel;
        if (victoryNextLeftArrowObj != null)
            victoryNextLeftArrowObj.SetActive(data.isChallengeMode);
        if (victoryNextRightArrowObj != null)
            victoryNextRightArrowObj.SetActive(!data.isChallengeMode);

        victoryAnimTime = 0f;
        if (victoryCanvasGroup != null)
            victoryCanvasGroup.alpha = 1f;

        if (victoryCrestVisualRect != null)
        {
            victoryCrestVisualRect.localScale = Vector3.one * 0.75f;
            victoryCrestVisualRect.anchoredPosition = new Vector2(0f, -24f);
        }
        if (victoryCrestCanvasGroup != null)
            victoryCrestCanvasGroup.alpha = 0f;

        int litCount = Mathf.Clamp(data.litStars, 1, 3);
        float[] baseTilts = { 10f, 0f, -10f };
        for (int i = 0; i < 3; i++)
        {
            if (victoryStarImages[i] != null)
            {
                bool lit = i < litCount;
                victoryStarImages[i].sprite = lit ? victoryLitStarSprites[i] : victoryUnlitStarSprite;
                victoryStarImages[i].color = lit ? Color.white : new Color(0.76f, 0.88f, 1f, 0.40f);
            }
            if (victoryStarCanvasGroups[i] != null)
                victoryStarCanvasGroups[i].alpha = 0f;
            if (victoryStarRects[i] != null)
            {
                victoryStarRects[i].localScale = Vector3.one * 0.35f;
                victoryStarRects[i].localRotation = Quaternion.Euler(0f, 0f, baseTilts[i] + 14f);
            }
        }

        if (victoryTitleCanvasGroup != null) victoryTitleCanvasGroup.alpha = 0f;
        if (victoryTitleVisualRect != null) victoryTitleVisualRect.anchoredPosition = new Vector2(0f, -24f);
        if (victoryCardCanvasGroup != null) victoryCardCanvasGroup.alpha = 0f;
        if (victoryCardVisualRect != null) victoryCardVisualRect.anchoredPosition = new Vector2(0f, -24f);
        if (victoryCtaCanvasGroup != null) victoryCtaCanvasGroup.alpha = 0f;
        if (victoryCtaVisualRect != null) victoryCtaVisualRect.anchoredPosition = new Vector2(0f, -24f);

        victoryRootObj.SetActive(true);
        victoryRootObj.transform.SetAsLastSibling();
        UpdateVictoryLayout(true);
        if (victoryWatchAdRowRect != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(victoryWatchAdRowRect);
        if (victoryNextRowRect != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(victoryNextRowRect);
        SpawnVictoryConfetti(58);
    }

    private void BuildVictoryAmbientMotes(Transform parent)
    {
        GameObject ambObj = new GameObject("VictoryAmbientStage", typeof(RectTransform));
        ambObj.transform.SetParent(parent, false);
        victoryAmbientContainer = ambObj.GetComponent<RectTransform>();
        victoryAmbientContainer.anchorMin = Vector2.zero;
        victoryAmbientContainer.anchorMax = Vector2.one;
        victoryAmbientContainer.offsetMin = Vector2.zero;
        victoryAmbientContainer.offsetMax = Vector2.zero;

        ambientMotes.Clear();
        const int MoteCount = 14;
        for (int i = 0; i < MoteCount; i++)
        {
            bool isSparkle = i >= 10;
            GameObject moteObj = new GameObject(
                isSparkle ? $"AmbientSparkle_{i}" : $"AmbientBokeh_{i}",
                typeof(RectTransform),
                typeof(Image));
            moteObj.transform.SetParent(victoryAmbientContainer, false);
            Image img = moteObj.GetComponent<Image>();
            img.sprite = isSparkle
                ? ProStudioModalTheme.FourPointSparkleSprite
                : ProStudioModalTheme.RadialSoftGlowSprite;
            img.preserveAspect = true;
            img.raycastTarget = false;

            float xNorm = ((i * 0.6180339f) % 1f) - 0.5f;
            float yNorm = ((i * 0.3819660f) % 1f) - 0.5f;
            float size = isSparkle
                ? Mathf.Lerp(18f, 28f, (i % 3) / 2f)
                : Mathf.Lerp(32f, 84f, (i % 5) / 4f);
            float baseAlpha = isSparkle
                ? Mathf.Lerp(0.18f, 0.30f, (i % 3) / 2f)
                : Mathf.Lerp(0.055f, 0.115f, (i % 4) / 3f);

            Color col = isSparkle
                ? new Color(0.95f, 0.98f, 1.00f, baseAlpha)
                : new Color(0.75f, 0.92f, 1.00f, baseAlpha);
            img.color = col;

            RectTransform rt = moteObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);

            Vector2 seedPos = new Vector2(xNorm * 920f, yNorm * 1680f);
            rt.anchoredPosition = seedPos;

            ambientMotes.Add(new VictoryAmbientMote
            {
                rect = rt,
                image = img,
                basePos = seedPos,
                yOffset = 0f,
                speedY = Mathf.Lerp(18f, 38f, (i * 0.29f) % 1f),
                swayAmp = Mathf.Lerp(10f, 26f, (i * 0.43f) % 1f),
                swaySpeed = Mathf.Lerp(0.6f, 1.35f, (i * 0.37f) % 1f),
                swayPhase = i * 1.15f,
                twinklePhase = i * 0.85f,
                twinkleSpeed = isSparkle ? Mathf.Lerp(1.6f, 2.5f, (i % 3) / 2f) : Mathf.Lerp(0.9f, 1.6f, (i % 4) / 3f),
                baseAlpha = baseAlpha,
                baseScale = 1f,
                rotSpeed = isSparkle ? ((i % 2 == 0 ? 1f : -1f) * 28f) : 0f,
                isSparkle = isSparkle
            });
        }
    }

    private void TickVictoryAmbientMotes(float dt)
    {
        if (victoryAmbientContainer == null || ambientMotes.Count == 0)
            return;

        float halfH = victoryAmbientContainer.rect.height > 100f
            ? victoryAmbientContainer.rect.height * 0.5f
            : 960f;
        float wrapSpan = halfH * 2f + 160f;

        for (int i = 0; i < ambientMotes.Count; i++)
        {
            VictoryAmbientMote m = ambientMotes[i];
            if (m.rect == null || m.image == null)
                continue;

            m.yOffset += m.speedY * dt;
            m.swayPhase += m.swaySpeed * dt;
            m.twinklePhase += m.twinkleSpeed * dt;

            float y = m.basePos.y + m.yOffset;
            while (y > halfH + 80f)
            {
                y -= wrapSpan;
                m.yOffset -= wrapSpan;
            }

            // Smooth fade near vertical wrap bounds + calm sinusoidal glow twinkle
            float edgeT = Mathf.Clamp01(1f - Mathf.Max(0f, Mathf.Abs(y) - (halfH - 120f)) / 180f);
            float pulse = Mathf.Sin(m.twinklePhase) * 0.5f + 0.5f;
            float alphaFactor = (0.30f + 0.70f * pulse * pulse) * edgeT;

            Color c = m.image.color;
            c.a = m.baseAlpha * alphaFactor;
            m.image.color = c;

            float x = m.basePos.x + Mathf.Sin(m.swayPhase) * m.swayAmp;
            m.rect.anchoredPosition = new Vector2(x, y);
            if (m.isSparkle)
            {
                float sc = m.baseScale * (0.72f + 0.42f * pulse);
                m.rect.localScale = Vector3.one * sc;
                m.rect.Rotate(0f, 0f, m.rotSpeed * dt);
            }

            ambientMotes[i] = m;
        }
    }

    private static string ExtractConciseZeroHeartsBoosterLabel(string summaryNote)
    {
        if (!string.IsNullOrEmpty(summaryNote))
        {
            if (summaryNote.IndexOf("Hint", StringComparison.OrdinalIgnoreCase) >= 0) return "+1 Free Hint";
            if (summaryNote.IndexOf("Clean", StringComparison.OrdinalIgnoreCase) >= 0) return "+1 Free Clean";
            if (summaryNote.IndexOf("Grid", StringComparison.OrdinalIgnoreCase) >= 0) return "+1 Free Grid";
        }
        return "+1 Free Booster";
    }

    public void UpdateVictoryAfterDoubleCoins(int newCoinBalance, int doubledRewardCoins)
    {
        if (!isInitialized)
            return;

        victoryEarnedCoinsStart = victoryEarnedCoinsTarget;
        victoryEarnedCoinsTarget = Mathf.Max(0, doubledRewardCoins);
        victoryRewardCountElapsed = 0f;
        isVictoryRewardCounting = true;

        victoryBalanceStart = victoryCurrentDisplayedBalance;
        victoryTargetBalance = Mathf.Max(0, newCoinBalance);
        victoryBalanceAnimElapsed = 0f;
        if (victoryTargetBalance != victoryCurrentDisplayedBalance)
        {
            isVictoryBalanceAnimating = true;
            victoryCoinPillPulseTimer = 0.45f;
        }
        else if (victoryTopCoinText != null)
        {
            victoryTopCoinText.text = victoryTargetBalance.ToString("N0", CultureInfo.InvariantCulture);
        }

        if (victoryWatchAdButton != null)
            victoryWatchAdButton.interactable = false;
        if (victoryWatchAdLipImage != null)
            victoryWatchAdLipImage.color = new Color(0.082f, 0.502f, 0.239f);
        if (victoryWatchAdFaceImage != null)
            victoryWatchAdFaceImage.color = new Color(0.133f, 0.773f, 0.369f);
        if (victoryWatchAdGradImage != null && victoryEmeraldGradSprite != null)
            victoryWatchAdGradImage.sprite = victoryEmeraldGradSprite;
        if (victoryWatchAdShimmerRect != null)
            victoryWatchAdShimmerRect.gameObject.SetActive(false);
        if (victoryWatchAdBadgeBgImage != null)
            victoryWatchAdBadgeBgImage.color = new Color(0.055f, 0.365f, 0.173f);
        if (victoryWatchAdIconImage != null)
            victoryWatchAdIconImage.color = Color.white;
        if (victoryWatchAdLabelText != null)
        {
            victoryWatchAdLabelText.color = Color.white;
            victoryWatchAdLabelText.text = $"2x Coins Claimed (+{doubledRewardCoins})";
        }

        if (victoryWatchAdRowRect != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(victoryWatchAdRowRect);

        SpawnVictoryConfetti(58);
    }

    public void HideVictoryModal()
    {
        ClearVictoryConfetti();
        if (victoryRootObj != null)
            victoryRootObj.SetActive(false);
    }

    public void ShowPauseModal(
        bool soundOn,
        bool hapticsOn,
        Action onResume,
        Action onRestart,
        Action<bool> onSoundToggled,
        Action<bool> onHapticsToggled,
        Action onMainMenu)
    {
        if (!isInitialized || pauseDialog == null)
            return;

        onPauseResume = onResume;
        onPauseRestart = onRestart;
        onPauseSoundToggled = onSoundToggled;
        onPauseHapticsToggled = onHapticsToggled;
        onPauseMainMenu = onMainMenu;

        pauseSoundEnabled = soundOn;
        pauseHapticsEnabled = hapticsOn;
        isPauseSettingsExpanded = false;
        pauseChevronCurrentAngle = 0f;
        if (pauseChevronRect != null)
            pauseChevronRect.localRotation = Quaternion.identity;
        if (pauseTrayObj != null)
            pauseTrayObj.SetActive(false);

        ApplyPauseChipVisuals();
        pauseDialog.Open();
        pauseDialog.RefreshLayout(true);
    }

    public void SyncPausePreferenceToggles(bool soundOn, bool hapticsOn)
    {
        SyncPreferenceToggles(soundOn, hapticsOn);
    }

    public void SyncPreferenceToggles(bool soundOn, bool hapticsOn)
    {
        pauseSoundEnabled = soundOn;
        pauseHapticsEnabled = hapticsOn;
        settingsSoundEnabled = soundOn;
        settingsHapticsEnabled = hapticsOn;
        ApplyPauseChipVisuals();
        settingsSoundToggle?.ApplyState(settingsSoundEnabled, true);
        settingsHapticsToggle?.ApplyState(settingsHapticsEnabled, true);
    }

    public void ShowSettingsModal(
        bool soundOn,
        bool hapticsOn,
        Action<bool> onSoundToggled,
        Action<bool> onHapticsToggled,
        Action onMainMenu,
        Action onClose)
    {
        if (!isInitialized || settingsDialog == null)
            return;

        onSettingsSoundToggled = onSoundToggled;
        onSettingsHapticsToggled = onHapticsToggled;
        onSettingsMainMenu = onMainMenu;
        onSettingsClose = onClose;

        settingsSoundEnabled = soundOn;
        settingsHapticsEnabled = hapticsOn;
        settingsSoundToggle?.ApplyState(settingsSoundEnabled, true);
        settingsHapticsToggle?.ApplyState(settingsHapticsEnabled, true);

        settingsDialog.Open();
    }

    public void HideSettingsModal()
    {
        if (settingsDialog != null)
            settingsDialog.Close();
    }

    public void HidePauseModal()
    {
        if (pauseDialog != null)
            pauseDialog.Close();
    }

    public void ShowComingSoonModal(Action onClose = null)
    {
        if (!isInitialized || comingSoonDialog == null)
            return;

        onComingSoonClose = onClose;
        comingSoonDialog.Open();
    }

    public void HideComingSoonModal()
    {
        if (comingSoonDialog != null)
            comingSoonDialog.Close();
    }

    public void HideAllModals()
    {
        HideVictoryModal();
        HidePauseModal();
        HideSettingsModal();
        HideComingSoonModal();
    }

    private void LateUpdate()
    {
        float unscaledDt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

        if (victoryRootObj != null && victoryRootObj.activeSelf)
        {
            UpdateVictoryLayout(false);
            TickVictoryAnimations(unscaledDt);
        }

        if (pauseDialog != null && pauseDialog.RootObject.activeSelf && pauseChevronRect != null && unscaledDt > 0f)
        {
            float targetAngle = isPauseSettingsExpanded ? 180f : 0f;
            if (Mathf.Abs(pauseChevronCurrentAngle - targetAngle) > 0.25f)
            {
                pauseChevronCurrentAngle = Mathf.MoveTowards(pauseChevronCurrentAngle, targetAngle, unscaledDt * 780f);
                pauseChevronRect.localRotation = Quaternion.Euler(0f, 0f, pauseChevronCurrentAngle);
            }
        }
    }

    // Victory Modal Builder (Full-Screen Royal Blue Celebration Stage)

    private void BuildVictoryPopup(Transform canvasTransform)
    {
        Transform existing = canvasTransform.Find("WinCelebrationModal");
        if (existing != null)
            Destroy(existing.gameObject);

        Sprite fullBackdropGradSprite = ProStudioModalTheme.CreateVerticalThreeStopGradientSprite(
            32, 512,
            new Color(0.180f, 0.698f, 1.000f),
            new Color(0.118f, 0.478f, 0.902f),
            new Color(0.075f, 0.306f, 0.710f));
        Sprite cardMaskSprite = ProStudioModalTheme.CardMaskSprite;
        Sprite cardOutlineSprite = ProStudioModalTheme.CardRim72Sprite;
        Sprite pillSprite = ProStudioModalTheme.CapsuleSprite;
        Sprite hudPillOutlineSprite = ProStudioModalTheme.CreateSdfCapsuleOutlineSprite(96f, 2.6f);
        Sprite clearedPillOutlineSprite = ProStudioModalTheme.CapsuleOutline56Sprite;
        Sprite statusPillOutlineSprite = ProStudioModalTheme.CreateSdfCapsuleOutlineSprite(64f, 2.2f);
        Sprite circleSprite = ProStudioModalTheme.CircleSprite;
        Sprite hudCircleOutlineSprite = ProStudioModalTheme.CreateCircleOutlineSprite(256, 0.91f);
        Sprite medallionGradSprite = ProStudioModalTheme.CreateCircleVerticalGradientSprite(
            256,
            new Color(0.231f, 0.443f, 0.910f),
            new Color(0.149f, 0.322f, 0.780f),
            new Color(0.102f, 0.224f, 0.600f));
        Sprite medallionGoldBorderSprite = ProStudioModalTheme.CreateCircleOutlineSprite(256, 0.885f);
        Sprite medallionHaloRingSprite = ProStudioModalTheme.CreateCircleOutlineSprite(256, 0.925f);

        Sprite royalCrownSprite = crownAssetSprite != null
            ? crownAssetSprite
            : ProStudioModalTheme.RoyalCrownSprite;
        victoryLitStarSprites[0] = ProStudioModalTheme.VictoryStarLitSideSprite;
        victoryLitStarSprites[1] = ProStudioModalTheme.VictoryStarLitCenterSprite;
        victoryLitStarSprites[2] = ProStudioModalTheme.VictoryStarLitSideSprite;
        victoryUnlitStarSprite = ProStudioModalTheme.VictoryStarUnlitSprite;

        victoryGoldGradSprite = ProStudioModalTheme.CreateVerticalThreeStopGradientSprite(
            16, 128,
            new Color(1.000f, 0.878f, 0.400f),
            new Color(0.984f, 0.749f, 0.141f),
            new Color(0.961f, 0.620f, 0.043f));
        victoryEmeraldGradSprite = ProStudioModalTheme.CreateVerticalThreeStopGradientSprite(
            16, 128,
            new Color(0.290f, 0.871f, 0.502f),
            new Color(0.133f, 0.773f, 0.369f),
            new Color(0.086f, 0.639f, 0.290f));
        Sprite whiteBtnGradSprite = ProStudioModalTheme.CreateVerticalTwoStopGradientSprite(
            16, 128,
            Color.white,
            new Color(0.945f, 0.961f, 0.976f));

        victoryRootObj = new GameObject(
            "WinCelebrationModal", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        victoryRootObj.transform.SetParent(canvasTransform, false);
        Image backdropImg = victoryRootObj.GetComponent<Image>();
        backdropImg.sprite = fullBackdropGradSprite;
        backdropImg.type = Image.Type.Simple;
        backdropImg.color = Color.white;
        backdropImg.raycastTarget = true;
        victoryCanvasGroup = victoryRootObj.GetComponent<CanvasGroup>();
        victoryCanvasGroup.alpha = 1f;
        RectTransform rootRt = victoryRootObj.GetComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        DisableRelay relay = victoryRootObj.AddComponent<DisableRelay>();
        relay.onDisabled = ClearVictoryConfetti;

        // Soft counter-rotating depth sunburst behind primary beams
        GameObject secRaysObj = new GameObject(
            "SecondaryRotatingSunburst", typeof(RectTransform), typeof(Image));
        secRaysObj.transform.SetParent(victoryRootObj.transform, false);
        Image secRaysImg = secRaysObj.GetComponent<Image>();
        secRaysImg.sprite = ProStudioModalTheme.SecondarySunburstSprite;
        secRaysImg.color = new Color(0.70f, 0.89f, 1.00f, 0.038f);
        secRaysImg.preserveAspect = true;
        secRaysImg.raycastTarget = false;
        victorySecondaryRaysRect = secRaysObj.GetComponent<RectTransform>();
        victorySecondaryRaysRect.anchorMin = new Vector2(0.5f, 0.72f);
        victorySecondaryRaysRect.anchorMax = new Vector2(0.5f, 0.72f);
        victorySecondaryRaysRect.pivot = new Vector2(0.5f, 0.5f);
        victorySecondaryRaysRect.anchoredPosition = Vector2.zero;
        victorySecondaryRaysRect.sizeDelta = new Vector2(3000f, 3000f);

        // Crisp high-res mipmapped primary rotating sunburst centered behind Crown medallion
        GameObject screenRaysObj = new GameObject(
            "ScreenRotatingSunburst", typeof(RectTransform), typeof(Image));
        screenRaysObj.transform.SetParent(victoryRootObj.transform, false);
        Image screenRaysImg = screenRaysObj.GetComponent<Image>();
        screenRaysImg.sprite = ProStudioModalTheme.VictorySunburstSprite;
        screenRaysImg.color = new Color(0.78f, 0.92f, 1.00f, 0.088f);
        screenRaysImg.preserveAspect = true;
        screenRaysImg.raycastTarget = false;
        victoryScreenRaysRect = screenRaysObj.GetComponent<RectTransform>();
        victoryScreenRaysRect.anchorMin = new Vector2(0.5f, 0.72f);
        victoryScreenRaysRect.anchorMax = new Vector2(0.5f, 0.72f);
        victoryScreenRaysRect.pivot = new Vector2(0.5f, 0.5f);
        victoryScreenRaysRect.anchoredPosition = Vector2.zero;
        victoryScreenRaysRect.sizeDelta = new Vector2(3000f, 3000f);

        GameObject coreGlowObj = new GameObject(
            "CrownRadiantCoreGlow", typeof(RectTransform), typeof(Image));
        coreGlowObj.transform.SetParent(victoryRootObj.transform, false);
        victoryCoreGlowImage = coreGlowObj.GetComponent<Image>();
        victoryCoreGlowImage.sprite = ProStudioModalTheme.RadialSoftGlowSprite;
        victoryCoreGlowImage.color = new Color(0.729f, 0.902f, 0.992f, 0.26f);
        victoryCoreGlowImage.preserveAspect = true;
        victoryCoreGlowImage.raycastTarget = false;
        victoryCoreGlowRect = coreGlowObj.GetComponent<RectTransform>();
        victoryCoreGlowRect.anchorMin = new Vector2(0.5f, 0.72f);
        victoryCoreGlowRect.anchorMax = new Vector2(0.5f, 0.72f);
        victoryCoreGlowRect.pivot = new Vector2(0.5f, 0.5f);
        victoryCoreGlowRect.anchoredPosition = Vector2.zero;
        victoryCoreGlowRect.sizeDelta = new Vector2(820f, 820f);

        BuildVictoryAmbientMotes(victoryRootObj.transform);

        GameObject stageObj = new GameObject(
            "VictoryCenterStage", typeof(RectTransform), typeof(VerticalLayoutGroup));
        stageObj.transform.SetParent(victoryRootObj.transform, false);
        victoryStageAreaRect = stageObj.GetComponent<RectTransform>();
        victoryStageAreaRect.anchorMin = Vector2.zero;
        victoryStageAreaRect.anchorMax = Vector2.one;
        victoryStageAreaRect.offsetMin = new Vector2(54f, 386f);
        victoryStageAreaRect.offsetMax = new Vector2(-54f, -168f);

        VerticalLayoutGroup stageVlg = stageObj.GetComponent<VerticalLayoutGroup>();
        stageVlg.spacing = 0f;
        stageVlg.childAlignment = TextAnchor.MiddleCenter;
        stageVlg.childControlWidth = true;
        stageVlg.childControlHeight = true;
        stageVlg.childForceExpandWidth = false;
        stageVlg.childForceExpandHeight = false;

        GameObject crestSlotObj = new GameObject(
            "CrownMedallionSlot", typeof(RectTransform), typeof(LayoutElement));
        crestSlotObj.transform.SetParent(stageObj.transform, false);
        victoryCrestSlotRect = crestSlotObj.GetComponent<RectTransform>();
        LayoutElement crestSlotLe = crestSlotObj.GetComponent<LayoutElement>();
        crestSlotLe.preferredWidth = 296f;
        crestSlotLe.preferredHeight = 296f;

        GameObject crestVisualObj = new GameObject(
            "CrownVisual", typeof(RectTransform), typeof(CanvasGroup));
        crestVisualObj.transform.SetParent(crestSlotObj.transform, false);
        victoryCrestVisualRect = crestVisualObj.GetComponent<RectTransform>();
        victoryCrestVisualRect.anchorMin = Vector2.zero;
        victoryCrestVisualRect.anchorMax = Vector2.one;
        victoryCrestVisualRect.offsetMin = Vector2.zero;
        victoryCrestVisualRect.offsetMax = Vector2.zero;
        victoryCrestCanvasGroup = crestVisualObj.GetComponent<CanvasGroup>();

        GameObject haloObj = new GameObject("CrownOuterHalo", typeof(RectTransform), typeof(Image));
        haloObj.transform.SetParent(crestVisualObj.transform, false);
        victoryCrownHaloImage = haloObj.GetComponent<Image>();
        victoryCrownHaloImage.sprite = medallionHaloRingSprite;
        victoryCrownHaloImage.color = new Color(1f, 1f, 1f, 0.18f);
        victoryCrownHaloImage.raycastTarget = false;
        victoryCrownHaloRect = haloObj.GetComponent<RectTransform>();
        victoryCrownHaloRect.anchorMin = Vector2.zero;
        victoryCrownHaloRect.anchorMax = Vector2.one;
        victoryCrownHaloRect.offsetMin = Vector2.zero;
        victoryCrownHaloRect.offsetMax = Vector2.zero;

        GameObject crownShadowObj = new GameObject("CrownSoftShadow", typeof(RectTransform), typeof(Image));
        crownShadowObj.transform.SetParent(crestVisualObj.transform, false);
        Image crownShadowImg = crownShadowObj.GetComponent<Image>();
        crownShadowImg.sprite = ProStudioModalTheme.SoftCircleShadowSprite;
        crownShadowImg.color = ProStudioModalTheme.CardShadowColor;
        crownShadowImg.preserveAspect = true;
        crownShadowImg.raycastTarget = false;
        RectTransform crownShadowRt = crownShadowObj.GetComponent<RectTransform>();
        crownShadowRt.anchorMin = new Vector2(0.5f, 0.5f);
        crownShadowRt.anchorMax = new Vector2(0.5f, 0.5f);
        crownShadowRt.pivot = new Vector2(0.5f, 0.5f);
        crownShadowRt.anchoredPosition = new Vector2(0f, -10f);
        crownShadowRt.sizeDelta = new Vector2(356f, 356f);

        GameObject medallionObj = new GameObject(
            "CrownSapphireMedallion", typeof(RectTransform), typeof(Image), typeof(Mask));
        medallionObj.transform.SetParent(crestVisualObj.transform, false);
        RectTransform medallionRect = medallionObj.GetComponent<RectTransform>();
        medallionRect.anchorMin = new Vector2(0.5f, 0.5f);
        medallionRect.anchorMax = new Vector2(0.5f, 0.5f);
        medallionRect.pivot = new Vector2(0.5f, 0.5f);
        medallionRect.sizeDelta = new Vector2(268f, 268f);
        Image medallionImg = medallionObj.GetComponent<Image>();
        medallionImg.sprite = medallionGradSprite;
        medallionImg.color = Color.white;
        medallionImg.raycastTarget = false;
        medallionObj.GetComponent<Mask>().showMaskGraphic = true;

        GameObject innerSpecObj = new GameObject("CrownInnerSpec", typeof(RectTransform), typeof(Image));
        innerSpecObj.transform.SetParent(medallionObj.transform, false);
        Image innerSpecImg = innerSpecObj.GetComponent<Image>();
        innerSpecImg.sprite = circleSprite;
        innerSpecImg.color = new Color(1f, 1f, 1f, 0.18f);
        innerSpecImg.raycastTarget = false;
        RectTransform innerSpecRt = innerSpecObj.GetComponent<RectTransform>();
        innerSpecRt.anchorMin = new Vector2(0.5f, 1f);
        innerSpecRt.anchorMax = new Vector2(0.5f, 1f);
        innerSpecRt.pivot = new Vector2(0.5f, 0.5f);
        innerSpecRt.anchoredPosition = new Vector2(0f, -14f);
        innerSpecRt.sizeDelta = new Vector2(216f, 120f);

        GameObject goldRimObj = new GameObject("CrownGoldRing", typeof(RectTransform), typeof(Image));
        goldRimObj.transform.SetParent(crestVisualObj.transform, false);
        Image goldRimImg = goldRimObj.GetComponent<Image>();
        goldRimImg.sprite = medallionGoldBorderSprite;
        goldRimImg.color = ProStudioModalTheme.AmberHighlightTextColor;
        goldRimImg.raycastTarget = false;
        RectTransform goldRimRt = goldRimObj.GetComponent<RectTransform>();
        goldRimRt.anchorMin = new Vector2(0.5f, 0.5f);
        goldRimRt.anchorMax = new Vector2(0.5f, 0.5f);
        goldRimRt.pivot = new Vector2(0.5f, 0.5f);
        goldRimRt.sizeDelta = new Vector2(268f, 268f);

        GameObject crownArtObj = new GameObject("RoyalCrownEmblem", typeof(RectTransform), typeof(Image), typeof(Shadow));
        crownArtObj.transform.SetParent(crestVisualObj.transform, false);
        Image crownArtImg = crownArtObj.GetComponent<Image>();
        crownArtImg.sprite = royalCrownSprite;
        crownArtImg.color = Color.white;
        crownArtImg.preserveAspect = true;
        crownArtImg.raycastTarget = false;
        Shadow crownArtSh = crownArtObj.GetComponent<Shadow>();
        crownArtSh.effectColor = new Color(0.020f, 0.059f, 0.173f, 0.28f);
        crownArtSh.effectDistance = new Vector2(0f, -4f);
        RectTransform crownArtRt = crownArtObj.GetComponent<RectTransform>();
        crownArtRt.anchorMin = new Vector2(0.5f, 0.5f);
        crownArtRt.anchorMax = new Vector2(0.5f, 0.5f);
        crownArtRt.pivot = new Vector2(0.5f, 0.5f);
        crownArtRt.sizeDelta = new Vector2(142f, 142f);

        ProStudioModalComponents.AddSpacer(stageObj.transform, 30f);

        GameObject starsRowObj = new GameObject(
            "VictoryStarsRow", typeof(RectTransform), typeof(LayoutElement));
        starsRowObj.transform.SetParent(stageObj.transform, false);
        LayoutElement starsLe = starsRowObj.GetComponent<LayoutElement>();
        starsLe.preferredWidth = 380f;
        starsLe.preferredHeight = 122f;

        Vector2[] starPositions =
        {
            new Vector2(-114f, -4f),
            new Vector2(0f, 12f),
            new Vector2(114f, -4f)
        };
        float[] starSizes = { 94f, 118f, 94f };
        for (int i = 0; i < 3; i++)
        {
            GameObject starObj = new GameObject(
                $"VictoryStar_{i}", typeof(RectTransform), typeof(Image), typeof(Shadow), typeof(CanvasGroup));
            starObj.transform.SetParent(starsRowObj.transform, false);
            Image sImg = starObj.GetComponent<Image>();
            sImg.sprite = victoryLitStarSprites[i];
            sImg.color = Color.white;
            sImg.preserveAspect = true;
            sImg.raycastTarget = false;
            Shadow sSh = starObj.GetComponent<Shadow>();
            sSh.effectColor = new Color(0.020f, 0.059f, 0.173f, 0.24f);
            sSh.effectDistance = new Vector2(0f, -4f);
            RectTransform sRt = starObj.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.5f, 0.5f);
            sRt.anchorMax = new Vector2(0.5f, 0.5f);
            sRt.pivot = new Vector2(0.5f, 0.5f);
            sRt.anchoredPosition = starPositions[i];
            sRt.sizeDelta = new Vector2(starSizes[i], starSizes[i]);
            victoryStarImages[i] = sImg;
            victoryStarRects[i] = sRt;
            victoryStarCanvasGroups[i] = starObj.GetComponent<CanvasGroup>();
        }

        ProStudioModalComponents.AddSpacer(stageObj.transform, 26f);

        GameObject titleSlotObj = new GameObject(
            "TitleBlockSlot", typeof(RectTransform), typeof(LayoutElement));
        titleSlotObj.transform.SetParent(stageObj.transform, false);
        LayoutElement titleSlotLe = titleSlotObj.GetComponent<LayoutElement>();
        titleSlotLe.preferredWidth = 860f;
        titleSlotLe.preferredHeight = 166f;

        GameObject titleVisualObj = new GameObject(
            "TitleVisual", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(CanvasGroup));
        titleVisualObj.transform.SetParent(titleSlotObj.transform, false);
        victoryTitleVisualRect = titleVisualObj.GetComponent<RectTransform>();
        victoryTitleVisualRect.anchorMin = Vector2.zero;
        victoryTitleVisualRect.anchorMax = Vector2.one;
        victoryTitleVisualRect.offsetMin = Vector2.zero;
        victoryTitleVisualRect.offsetMax = Vector2.zero;
        victoryTitleCanvasGroup = titleVisualObj.GetComponent<CanvasGroup>();
        VerticalLayoutGroup titleVlg = titleVisualObj.GetComponent<VerticalLayoutGroup>();
        titleVlg.spacing = 14f;
        titleVlg.childAlignment = TextAnchor.MiddleCenter;
        titleVlg.childControlWidth = true;
        titleVlg.childControlHeight = true;
        titleVlg.childForceExpandWidth = false;
        titleVlg.childForceExpandHeight = false;

        GameObject clearedPillObj = new GameObject(
            "ClearedPill",
            typeof(RectTransform),
            typeof(Image),
            typeof(HorizontalLayoutGroup),
            typeof(ContentSizeFitter),
            typeof(LayoutElement));
        clearedPillObj.transform.SetParent(titleVisualObj.transform, false);
        Image clearedPillBg = clearedPillObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyCapsuleSlice(clearedPillBg, pillSprite, 56f);
        clearedPillBg.color = new Color(1f, 1f, 1f, 0.20f);
        clearedPillBg.raycastTarget = false;
        LayoutElement clearedLe = clearedPillObj.GetComponent<LayoutElement>();
        clearedLe.preferredHeight = 56f;
        HorizontalLayoutGroup clearedHlg = clearedPillObj.GetComponent<HorizontalLayoutGroup>();
        clearedHlg.padding = new RectOffset(38, 38, 10, 10);
        clearedHlg.childAlignment = TextAnchor.MiddleCenter;
        clearedHlg.childControlWidth = true;
        clearedHlg.childControlHeight = true;
        clearedHlg.childForceExpandWidth = false;
        clearedHlg.childForceExpandHeight = false;
        clearedPillObj.GetComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject clearedBorderObj = new GameObject(
            "ClearedPillBorder", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        clearedBorderObj.transform.SetParent(clearedPillObj.transform, false);
        Image clearedBorderImg = clearedBorderObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyCapsuleOutlineSlice(clearedBorderImg, clearedPillOutlineSprite, 56f);
        clearedBorderImg.color = new Color(1f, 1f, 1f, 0.40f);
        clearedBorderImg.raycastTarget = false;
        clearedBorderObj.GetComponent<LayoutElement>().ignoreLayout = true;
        RectTransform clearedBorderRt = clearedBorderObj.GetComponent<RectTransform>();
        clearedBorderRt.anchorMin = Vector2.zero;
        clearedBorderRt.anchorMax = Vector2.one;
        clearedBorderRt.offsetMin = Vector2.zero;
        clearedBorderRt.offsetMax = Vector2.zero;

        GameObject clearedTxtObj = new GameObject("ClearedPillLabel", typeof(RectTransform));
        clearedTxtObj.transform.SetParent(clearedPillObj.transform, false);
        victoryClearedPillText = clearedTxtObj.AddComponent<TextMeshProUGUI>();
        ProStudioModalTheme.ApplyTextStyle(
            victoryClearedPillText, uiFont, "LEVEL 1 CLEARED", 26f, FontStyles.Bold,
            Color.white, TextAlignmentOptions.Center);
        victoryClearedPillText.characterSpacing = 3.2f;
        victoryClearedPillText.textWrappingMode = TextWrappingModes.NoWrap;

        GameObject headlineObj = new GameObject(
            "VictoryHeadline", typeof(RectTransform), typeof(LayoutElement), typeof(Shadow));
        headlineObj.transform.SetParent(titleVisualObj.transform, false);
        victoryHeadlineText = headlineObj.AddComponent<TextMeshProUGUI>();
        ProStudioModalTheme.ApplyTextStyle(
            victoryHeadlineText, uiFont, "Masterful!", 86f, FontStyles.Bold,
            Color.white, TextAlignmentOptions.Center);
        victoryHeadlineText.textWrappingMode = TextWrappingModes.NoWrap;
        victoryHeadlineText.enableAutoSizing = true;
        victoryHeadlineText.fontSizeMin = 56f;
        victoryHeadlineText.fontSizeMax = 86f;
        Shadow headShadow = headlineObj.GetComponent<Shadow>();
        headShadow.effectColor = new Color(0.020f, 0.059f, 0.173f, 0.24f);
        headShadow.effectDistance = new Vector2(0f, -3f);
        LayoutElement headLe = headlineObj.GetComponent<LayoutElement>();
        headLe.preferredWidth = 840f;
        headLe.preferredHeight = 96f;

        ProStudioModalComponents.AddSpacer(stageObj.transform, 38f);

        GameObject cardSlotObj = new GameObject(
            "RewardCardSlot", typeof(RectTransform), typeof(LayoutElement));
        cardSlotObj.transform.SetParent(stageObj.transform, false);
        victoryRewardCardRect = cardSlotObj.GetComponent<RectTransform>();
        LayoutElement cardSlotLe = cardSlotObj.GetComponent<LayoutElement>();
        cardSlotLe.preferredWidth = 780f;
        cardSlotLe.preferredHeight = 314f;

        GameObject cardShadowObj = new GameObject("RewardCardSoftShadow", typeof(RectTransform), typeof(Image));
        cardShadowObj.transform.SetParent(cardSlotObj.transform, false);
        Image cardShadowImg = cardShadowObj.GetComponent<Image>();
        ProStudioModalTheme.ApplySoftRoundedShadowSlice(cardShadowImg, 72f);
        cardShadowImg.color = ProStudioModalTheme.CardShadowColor;
        cardShadowImg.raycastTarget = false;
        RectTransform cardShadowRt = cardShadowObj.GetComponent<RectTransform>();
        cardShadowRt.anchorMin = Vector2.zero;
        cardShadowRt.anchorMax = Vector2.one;
        cardShadowRt.offsetMin = new Vector2(-64f, -78f);
        cardShadowRt.offsetMax = new Vector2(64f, 50f);

        GameObject cardVisualObj = new GameObject(
            "RewardCardVisual",
            typeof(RectTransform),
            typeof(Image),
            typeof(CanvasGroup),
            typeof(VerticalLayoutGroup));
        cardVisualObj.transform.SetParent(cardSlotObj.transform, false);
        victoryCardVisualRect = cardVisualObj.GetComponent<RectTransform>();
        victoryCardVisualRect.anchorMin = Vector2.zero;
        victoryCardVisualRect.anchorMax = Vector2.one;
        victoryCardVisualRect.offsetMin = Vector2.zero;
        victoryCardVisualRect.offsetMax = Vector2.zero;
        victoryCardCanvasGroup = cardVisualObj.GetComponent<CanvasGroup>();
        Image cardGlassBg = cardVisualObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyRoundedCornerSlice(cardGlassBg, cardMaskSprite, 72f);
        cardGlassBg.color = new Color(1f, 1f, 1f, 0.16f);
        cardGlassBg.raycastTarget = false;

        VerticalLayoutGroup cardVlg = cardVisualObj.GetComponent<VerticalLayoutGroup>();
        cardVlg.padding = new RectOffset(44, 44, 38, 36);
        cardVlg.spacing = 26f;
        cardVlg.childAlignment = TextAnchor.MiddleCenter;
        cardVlg.childControlWidth = true;
        cardVlg.childControlHeight = true;
        cardVlg.childForceExpandWidth = false;
        cardVlg.childForceExpandHeight = false;

        GameObject cardBorderObj = new GameObject(
            "RewardCardBorder", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        cardBorderObj.transform.SetParent(cardVisualObj.transform, false);
        Image cardBorderImg = cardBorderObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyRoundedCornerSlice(cardBorderImg, cardOutlineSprite, 72f);
        cardBorderImg.color = new Color(1f, 1f, 1f, 0.40f);
        cardBorderImg.raycastTarget = false;
        cardBorderObj.GetComponent<LayoutElement>().ignoreLayout = true;
        RectTransform cardBorderRt = cardBorderObj.GetComponent<RectTransform>();
        cardBorderRt.anchorMin = Vector2.zero;
        cardBorderRt.anchorMax = Vector2.one;
        cardBorderRt.offsetMin = Vector2.zero;
        cardBorderRt.offsetMax = Vector2.zero;

        GameObject cardTopRow = new GameObject(
            "RewardCardTopRow",
            typeof(RectTransform),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement));
        cardTopRow.transform.SetParent(cardVisualObj.transform, false);
        HorizontalLayoutGroup cardTopHlg = cardTopRow.GetComponent<HorizontalLayoutGroup>();
        cardTopHlg.spacing = 34f;
        cardTopHlg.childAlignment = TextAnchor.MiddleCenter;
        cardTopHlg.childControlWidth = true;
        cardTopHlg.childControlHeight = true;
        cardTopHlg.childForceExpandWidth = false;
        cardTopHlg.childForceExpandHeight = false;
        cardTopRow.GetComponent<LayoutElement>().preferredHeight = 136f;

        GameObject coinStackObj = new GameObject(
            "RewardCoinStack", typeof(RectTransform), typeof(Image), typeof(Shadow), typeof(LayoutElement));
        coinStackObj.transform.SetParent(cardTopRow.transform, false);
        Image coinStackImg = coinStackObj.GetComponent<Image>();
        coinStackImg.sprite = ProStudioModalTheme.CoinStackBadgeSprite;
        coinStackImg.color = Color.white;
        coinStackImg.preserveAspect = true;
        coinStackImg.raycastTarget = false;
        Shadow coinStackSh = coinStackObj.GetComponent<Shadow>();
        coinStackSh.effectColor = new Color(0.020f, 0.059f, 0.173f, 0.22f);
        coinStackSh.effectDistance = new Vector2(0f, -4f);
        LayoutElement coinStackLe = coinStackObj.GetComponent<LayoutElement>();
        coinStackLe.preferredWidth = 148f;
        coinStackLe.preferredHeight = 126f;

        GameObject amountColObj = new GameObject(
            "RewardTextCol", typeof(RectTransform), typeof(VerticalLayoutGroup));
        amountColObj.transform.SetParent(cardTopRow.transform, false);
        VerticalLayoutGroup amountColVlg = amountColObj.GetComponent<VerticalLayoutGroup>();
        amountColVlg.spacing = 6f;
        amountColVlg.childAlignment = TextAnchor.MiddleLeft;
        amountColVlg.childControlWidth = true;
        amountColVlg.childControlHeight = true;
        amountColVlg.childForceExpandWidth = false;
        amountColVlg.childForceExpandHeight = false;

        GameObject amountValObj = new GameObject("RewardAmount", typeof(RectTransform), typeof(Shadow));
        amountValObj.transform.SetParent(amountColObj.transform, false);
        victoryRewardAmountText = amountValObj.AddComponent<TextMeshProUGUI>();
        ProStudioModalTheme.ApplyTextStyle(
            victoryRewardAmountText, uiFont, "+50", 88f, FontStyles.Bold,
            ProStudioModalTheme.GoldTopColor, TextAlignmentOptions.MidlineLeft);
        victoryRewardAmountText.textWrappingMode = TextWrappingModes.NoWrap;
        Shadow amountSh = amountValObj.GetComponent<Shadow>();
        amountSh.effectColor = new Color(0.020f, 0.059f, 0.173f, 0.24f);
        amountSh.effectDistance = new Vector2(0f, -3f);

        GameObject earnedLblObj = new GameObject("CoinsEarnedLabel", typeof(RectTransform));
        earnedLblObj.transform.SetParent(amountColObj.transform, false);
        TextMeshProUGUI earnedLblTmp = earnedLblObj.AddComponent<TextMeshProUGUI>();
        ProStudioModalTheme.ApplyTextStyle(
            earnedLblTmp, uiFont, "Coins Earned", 34f, FontStyles.Bold,
            new Color(1f, 1f, 1f, 0.95f), TextAlignmentOptions.MidlineLeft);
        earnedLblTmp.textWrappingMode = TextWrappingModes.NoWrap;

        GameObject statusPillObj = new GameObject(
            "RewardStatusPill",
            typeof(RectTransform),
            typeof(Image),
            typeof(HorizontalLayoutGroup),
            typeof(ContentSizeFitter),
            typeof(LayoutElement));
        statusPillObj.transform.SetParent(cardVisualObj.transform, false);
        Image statusBg = statusPillObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyCapsuleSlice(statusBg, pillSprite, 64f);
        statusBg.color = new Color(0.059f, 0.196f, 0.471f, 0.40f);
        statusBg.raycastTarget = false;
        statusPillObj.GetComponent<LayoutElement>().preferredHeight = 64f;
        HorizontalLayoutGroup statusHlg = statusPillObj.GetComponent<HorizontalLayoutGroup>();
        statusHlg.padding = new RectOffset(34, 34, 12, 12);
        statusHlg.spacing = 14f;
        statusHlg.childAlignment = TextAnchor.MiddleCenter;
        statusHlg.childControlWidth = true;
        statusHlg.childControlHeight = true;
        statusHlg.childForceExpandWidth = false;
        statusHlg.childForceExpandHeight = false;
        statusPillObj.GetComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject statusBorderObj = new GameObject(
            "StatusPillBorder", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        statusBorderObj.transform.SetParent(statusPillObj.transform, false);
        Image statusBorderImg = statusBorderObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyCapsuleOutlineSlice(statusBorderImg, statusPillOutlineSprite, 64f);
        statusBorderImg.color = new Color(1f, 1f, 1f, 0.20f);
        statusBorderImg.raycastTarget = false;
        statusBorderObj.GetComponent<LayoutElement>().ignoreLayout = true;
        RectTransform statusBorderRt = statusBorderObj.GetComponent<RectTransform>();
        statusBorderRt.anchorMin = Vector2.zero;
        statusBorderRt.anchorMax = Vector2.one;
        statusBorderRt.offsetMin = Vector2.zero;
        statusBorderRt.offsetMax = Vector2.zero;

        victoryStatusShieldObj = ProStudioModalComponents.CreateIconChild(
            statusPillObj.transform, "StatusShieldIcon", ProStudioModalTheme.ShieldCheckSprite,
            new Color(0.525f, 0.937f, 0.675f), 32f).gameObject;
        victoryStatusShieldObj.SetActive(false);

        GameObject statusLeftObj = new GameObject("StatusLeftLabel", typeof(RectTransform));
        statusLeftObj.transform.SetParent(statusPillObj.transform, false);
        victoryStatusLeftText = statusLeftObj.AddComponent<TextMeshProUGUI>();
        ProStudioModalTheme.ApplyTextStyle(
            victoryStatusLeftText, uiFont, "Flawless", 30f, FontStyles.Bold,
            new Color(1f, 1f, 1f, 0.95f), TextAlignmentOptions.MidlineLeft);
        victoryStatusLeftText.margin = Vector4.zero;
        victoryStatusLeftText.textWrappingMode = TextWrappingModes.NoWrap;

        ProStudioModalComponents.CreateIconChild(
            statusPillObj.transform, "StatusDotSeparator", circleSprite,
            new Color(1f, 1f, 1f, 0.72f), 10f);

        GameObject statusRightObj = new GameObject("StatusRightLabel", typeof(RectTransform));
        statusRightObj.transform.SetParent(statusPillObj.transform, false);
        victoryStatusRightText = statusRightObj.AddComponent<TextMeshProUGUI>();
        ProStudioModalTheme.ApplyTextStyle(
            victoryStatusRightText, uiFont, "3/3", 30f, FontStyles.Bold,
            new Color(1f, 1f, 1f, 0.95f), TextAlignmentOptions.MidlineLeft);
        victoryStatusRightText.margin = Vector4.zero;
        victoryStatusRightText.textWrappingMode = TextWrappingModes.NoWrap;

        victoryStatusHeartObj = ProStudioModalComponents.CreateIconChild(
            statusPillObj.transform, "StatusHeartIcon", ProStudioModalTheme.CrispHeartSprite,
            Color.white, 32f).gameObject;

        // Bottom CTAs
        GameObject bottomActionsObj = new GameObject("VictoryBottomActions", typeof(RectTransform));
        bottomActionsObj.transform.SetParent(victoryRootObj.transform, false);
        victoryBottomActionsRect = bottomActionsObj.GetComponent<RectTransform>();
        victoryBottomActionsRect.anchorMin = new Vector2(0.5f, 0f);
        victoryBottomActionsRect.anchorMax = new Vector2(0.5f, 0f);
        victoryBottomActionsRect.pivot = new Vector2(0.5f, 0f);
        victoryBottomActionsRect.anchoredPosition = new Vector2(0f, 52f);
        victoryBottomActionsRect.sizeDelta = new Vector2(920f, 316f);

        GameObject ctaVisualObj = new GameObject(
            "VictoryCtaVisual",
            typeof(RectTransform),
            typeof(VerticalLayoutGroup),
            typeof(CanvasGroup));
        ctaVisualObj.transform.SetParent(bottomActionsObj.transform, false);
        victoryCtaVisualRect = ctaVisualObj.GetComponent<RectTransform>();
        victoryCtaVisualRect.anchorMin = Vector2.zero;
        victoryCtaVisualRect.anchorMax = Vector2.one;
        victoryCtaVisualRect.offsetMin = Vector2.zero;
        victoryCtaVisualRect.offsetMax = Vector2.zero;
        victoryCtaCanvasGroup = ctaVisualObj.GetComponent<CanvasGroup>();
        VerticalLayoutGroup ctaVlg = ctaVisualObj.GetComponent<VerticalLayoutGroup>();
        ctaVlg.spacing = 36f;
        ctaVlg.childAlignment = TextAnchor.LowerCenter;
        ctaVlg.childControlWidth = true;
        ctaVlg.childControlHeight = true;
        ctaVlg.childForceExpandWidth = true;
        ctaVlg.childForceExpandHeight = false;

        const float ctaHeight = 132f;
        Color warmInk = new Color(0.110f, 0.098f, 0.090f);
        GameObject watchAdObj = new GameObject(
            "VictoryWatchAdButton",
            typeof(RectTransform),
            typeof(Button),
            typeof(Image),
            typeof(LayoutElement));
        watchAdObj.transform.SetParent(ctaVisualObj.transform, false);
        victoryWatchAdButton = watchAdObj.GetComponent<Button>();
        Image watchHitImg = watchAdObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyCapsuleSlice(watchHitImg, pillSprite, ctaHeight);
        watchHitImg.color = Color.clear;
        watchHitImg.raycastTarget = true;
        watchAdObj.GetComponent<LayoutElement>().preferredHeight = ctaHeight;

        float watchPad = ctaHeight * 0.5f;
        GameObject watchShadowObj = new GameObject("WatchAdSoftShadow", typeof(RectTransform), typeof(Image));
        watchShadowObj.transform.SetParent(watchAdObj.transform, false);
        Image watchShadowImg = watchShadowObj.GetComponent<Image>();
        ProStudioModalTheme.ApplySoftCapsuleShadowSlice(watchShadowImg, ctaHeight * 2.0f);
        watchShadowImg.color = SoftControlShadowColor;
        watchShadowImg.raycastTarget = false;
        RectTransform watchShadowRt = watchShadowObj.GetComponent<RectTransform>();
        watchShadowRt.anchorMin = Vector2.zero;
        watchShadowRt.anchorMax = Vector2.one;
        watchShadowRt.offsetMin = new Vector2(-watchPad, -watchPad - 8f);
        watchShadowRt.offsetMax = new Vector2(watchPad, watchPad - 8f);

        GameObject watchLipObj = new GameObject("WatchAdLip", typeof(RectTransform), typeof(Image));
        watchLipObj.transform.SetParent(watchAdObj.transform, false);
        victoryWatchAdLipImage = watchLipObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyCapsuleSlice(victoryWatchAdLipImage, pillSprite, ctaHeight);
        victoryWatchAdLipImage.color = ProStudioModalTheme.GoldLipColor;
        victoryWatchAdLipImage.raycastTarget = false;
        RectTransform watchLipRt = watchLipObj.GetComponent<RectTransform>();
        watchLipRt.anchorMin = Vector2.zero;
        watchLipRt.anchorMax = Vector2.one;
        watchLipRt.offsetMin = Vector2.zero;
        watchLipRt.offsetMax = Vector2.zero;

        GameObject watchFaceObj = new GameObject(
            "WatchAdFace", typeof(RectTransform), typeof(Image), typeof(Mask));
        watchFaceObj.transform.SetParent(watchAdObj.transform, false);
        victoryWatchAdFaceImage = watchFaceObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyCapsuleSlice(victoryWatchAdFaceImage, pillSprite, ctaHeight - 6f);
        victoryWatchAdFaceImage.color = new Color(0.984f, 0.749f, 0.141f);
        victoryWatchAdFaceImage.raycastTarget = false;
        watchFaceObj.GetComponent<Mask>().showMaskGraphic = true;
        RectTransform watchFaceRt = watchFaceObj.GetComponent<RectTransform>();
        watchFaceRt.anchorMin = Vector2.zero;
        watchFaceRt.anchorMax = Vector2.one;
        watchFaceRt.offsetMin = new Vector2(0f, 6f);
        watchFaceRt.offsetMax = Vector2.zero;

        GameObject watchGradObj = new GameObject("WatchAdGradient", typeof(RectTransform), typeof(Image));
        watchGradObj.transform.SetParent(watchFaceObj.transform, false);
        victoryWatchAdGradImage = watchGradObj.GetComponent<Image>();
        victoryWatchAdGradImage.sprite = victoryGoldGradSprite;
        victoryWatchAdGradImage.type = Image.Type.Simple;
        victoryWatchAdGradImage.preserveAspect = false;
        victoryWatchAdGradImage.raycastTarget = false;
        RectTransform watchGradRt = watchGradObj.GetComponent<RectTransform>();
        watchGradRt.anchorMin = Vector2.zero;
        watchGradRt.anchorMax = Vector2.one;
        watchGradRt.offsetMin = Vector2.zero;
        watchGradRt.offsetMax = Vector2.zero;

        CreateTopGlossOverlay(watchFaceObj.transform, ProStudioModalTheme.GlossOverlaySprite);

        GameObject watchShimmerObj = new GameObject("WatchAdShimmerSweep", typeof(RectTransform), typeof(Image));
        watchShimmerObj.transform.SetParent(watchFaceObj.transform, false);
        Image watchShimmerImg = watchShimmerObj.GetComponent<Image>();
        watchShimmerImg.sprite = ProStudioModalTheme.ShimmerSweepSprite;
        watchShimmerImg.color = Color.white;
        watchShimmerImg.preserveAspect = false;
        watchShimmerImg.raycastTarget = false;
        victoryWatchAdShimmerRect = watchShimmerObj.GetComponent<RectTransform>();
        victoryWatchAdShimmerRect.anchorMin = new Vector2(0.5f, 0.5f);
        victoryWatchAdShimmerRect.anchorMax = new Vector2(0.5f, 0.5f);
        victoryWatchAdShimmerRect.pivot = new Vector2(0.5f, 0.5f);
        victoryWatchAdShimmerRect.anchoredPosition = new Vector2(-680f, 0f);
        victoryWatchAdShimmerRect.sizeDelta = new Vector2(320f, ctaHeight * 1.4f);

        GameObject watchRowObj = new GameObject(
            "WatchAdContent", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        watchRowObj.transform.SetParent(watchFaceObj.transform, false);
        victoryWatchAdRowRect = watchRowObj.GetComponent<RectTransform>();
        HorizontalLayoutGroup watchHlg = watchRowObj.GetComponent<HorizontalLayoutGroup>();
        watchHlg.padding = new RectOffset(28, 28, 0, 0);
        watchHlg.spacing = 24f;
        watchHlg.childAlignment = TextAnchor.MiddleCenter;
        watchHlg.childControlWidth = true;
        watchHlg.childControlHeight = true;
        watchHlg.childForceExpandWidth = false;
        watchHlg.childForceExpandHeight = false;
        victoryWatchAdRowRect.anchorMin = Vector2.zero;
        victoryWatchAdRowRect.anchorMax = Vector2.one;
        victoryWatchAdRowRect.offsetMin = Vector2.zero;
        victoryWatchAdRowRect.offsetMax = Vector2.zero;

        GameObject watchBadgeObj = new GameObject(
            "WatchAdPlayBadge", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        watchBadgeObj.transform.SetParent(watchRowObj.transform, false);
        victoryWatchAdBadgeBgImage = watchBadgeObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyRoundedCornerSlice(victoryWatchAdBadgeBgImage, cardMaskSprite, 14f);
        victoryWatchAdBadgeBgImage.color = warmInk;
        victoryWatchAdBadgeBgImage.raycastTarget = false;
        LayoutElement watchBadgeLe = watchBadgeObj.GetComponent<LayoutElement>();
        watchBadgeLe.preferredWidth = 64f;
        watchBadgeLe.preferredHeight = 52f;

        GameObject watchTriObj = new GameObject("PlayTriangle", typeof(RectTransform), typeof(Image));
        watchTriObj.transform.SetParent(watchBadgeObj.transform, false);
        victoryWatchAdIconImage = watchTriObj.GetComponent<Image>();
        victoryWatchAdIconImage.sprite = ProStudioModalTheme.PlayTriangleSprite;
        victoryWatchAdIconImage.color = new Color(0.984f, 0.749f, 0.141f);
        victoryWatchAdIconImage.preserveAspect = true;
        victoryWatchAdIconImage.raycastTarget = false;
        RectTransform watchTriRt = watchTriObj.GetComponent<RectTransform>();
        watchTriRt.anchorMin = new Vector2(0.5f, 0.5f);
        watchTriRt.anchorMax = new Vector2(0.5f, 0.5f);
        watchTriRt.pivot = new Vector2(0.5f, 0.5f);
        watchTriRt.sizeDelta = new Vector2(26f, 26f);

        GameObject watchTxtObj = new GameObject("WatchAdLabel", typeof(RectTransform));
        watchTxtObj.transform.SetParent(watchRowObj.transform, false);
        victoryWatchAdLabelText = watchTxtObj.AddComponent<TextMeshProUGUI>();
        ProStudioModalTheme.ApplyTextStyle(
            victoryWatchAdLabelText, uiFont, "Claim 2x Coins (+100)", 42f, FontStyles.Bold,
            warmInk, TextAlignmentOptions.MidlineLeft);
        victoryWatchAdLabelText.margin = Vector4.zero;
        victoryWatchAdLabelText.textWrappingMode = TextWrappingModes.NoWrap;
        victoryWatchAdLabelText.enableAutoSizing = true;
        victoryWatchAdLabelText.fontSizeMin = 28f;
        victoryWatchAdLabelText.fontSizeMax = 42f;

        ColorBlock watchCb = victoryWatchAdButton.colors;
        watchCb.disabledColor = Color.white;
        victoryWatchAdButton.colors = watchCb;
        victoryWatchAdButton.targetGraphic = victoryWatchAdGradImage;
        victoryWatchAdButton.onClick.AddListener(() => onVictoryDoubleCoins?.Invoke());

        // Secondary 3D White Button: Continue
        Color royalBlueInk = new Color(0.114f, 0.361f, 0.878f);
        GameObject nextBtnObj = new GameObject(
            "VictoryNextButton",
            typeof(RectTransform),
            typeof(Button),
            typeof(Image),
            typeof(LayoutElement));
        nextBtnObj.transform.SetParent(ctaVisualObj.transform, false);
        victoryNextButton = nextBtnObj.GetComponent<Button>();
        Image nextHitImg = nextBtnObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyCapsuleSlice(nextHitImg, pillSprite, ctaHeight);
        nextHitImg.color = Color.clear;
        nextHitImg.raycastTarget = true;
        nextBtnObj.GetComponent<LayoutElement>().preferredHeight = ctaHeight;

        float nextPad = ctaHeight * 0.5f;
        GameObject nextShadowObj = new GameObject("NextButtonSoftShadow", typeof(RectTransform), typeof(Image));
        nextShadowObj.transform.SetParent(nextBtnObj.transform, false);
        Image nextShadowImg = nextShadowObj.GetComponent<Image>();
        ProStudioModalTheme.ApplySoftCapsuleShadowSlice(nextShadowImg, ctaHeight * 2.0f);
        nextShadowImg.color = SoftControlShadowColor;
        nextShadowImg.raycastTarget = false;
        RectTransform nextShadowRt = nextShadowObj.GetComponent<RectTransform>();
        nextShadowRt.anchorMin = Vector2.zero;
        nextShadowRt.anchorMax = Vector2.one;
        nextShadowRt.offsetMin = new Vector2(-nextPad, -nextPad - 8f);
        nextShadowRt.offsetMax = new Vector2(nextPad, nextPad - 8f);

        GameObject nextLipObj = new GameObject("NextButtonLip", typeof(RectTransform), typeof(Image));
        nextLipObj.transform.SetParent(nextBtnObj.transform, false);
        Image nextLipImg = nextLipObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyCapsuleSlice(nextLipImg, pillSprite, ctaHeight);
        nextLipImg.color = ProStudioModalTheme.DisabledFaceColor;
        nextLipImg.raycastTarget = false;
        RectTransform nextLipRt = nextLipObj.GetComponent<RectTransform>();
        nextLipRt.anchorMin = Vector2.zero;
        nextLipRt.anchorMax = Vector2.one;
        nextLipRt.offsetMin = Vector2.zero;
        nextLipRt.offsetMax = Vector2.zero;

        GameObject nextFaceObj = new GameObject(
            "NextButtonFace", typeof(RectTransform), typeof(Image));
        nextFaceObj.transform.SetParent(nextBtnObj.transform, false);
        Image nextFaceImg = nextFaceObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyCapsuleSlice(
            nextFaceImg, ProStudioModalTheme.WhiteButtonGradSprite, ctaHeight - 6f);
        nextFaceImg.color = Color.white;
        nextFaceImg.raycastTarget = false;
        RectTransform nextFaceRt = nextFaceObj.GetComponent<RectTransform>();
        nextFaceRt.anchorMin = Vector2.zero;
        nextFaceRt.anchorMax = Vector2.one;
        nextFaceRt.offsetMin = new Vector2(0f, 6f);
        nextFaceRt.offsetMax = Vector2.zero;

        CreateTopGlossOverlay(nextFaceObj.transform, ProStudioModalTheme.GlossOverlaySprite);

        GameObject nextRowObj = new GameObject(
            "NextButtonContent", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        nextRowObj.transform.SetParent(nextFaceObj.transform, false);
        victoryNextRowRect = nextRowObj.GetComponent<RectTransform>();
        HorizontalLayoutGroup nextHlg = nextRowObj.GetComponent<HorizontalLayoutGroup>();
        nextHlg.padding = new RectOffset(28, 28, 0, 0);
        nextHlg.spacing = 18f;
        nextHlg.childAlignment = TextAnchor.MiddleCenter;
        nextHlg.childControlWidth = true;
        nextHlg.childControlHeight = true;
        nextHlg.childForceExpandWidth = false;
        nextHlg.childForceExpandHeight = false;
        victoryNextRowRect.anchorMin = Vector2.zero;
        victoryNextRowRect.anchorMax = Vector2.one;
        victoryNextRowRect.offsetMin = Vector2.zero;
        victoryNextRowRect.offsetMax = Vector2.zero;

        victoryNextLeftArrowObj = ProStudioModalComponents.CreateIconChild(
            nextRowObj.transform, "NextLeftArrow", ProStudioModalTheme.ArrowLeftSprite, royalBlueInk, 38f).gameObject;
        victoryNextLeftArrowObj.SetActive(false);

        GameObject nextTxtObj = new GameObject("NextButtonLabel", typeof(RectTransform));
        nextTxtObj.transform.SetParent(nextRowObj.transform, false);
        victoryNextLabelText = nextTxtObj.AddComponent<TextMeshProUGUI>();
        ProStudioModalTheme.ApplyTextStyle(
            victoryNextLabelText, uiFont, "Continue", 42f, FontStyles.Bold,
            royalBlueInk, TextAlignmentOptions.MidlineLeft);
        victoryNextLabelText.margin = Vector4.zero;
        victoryNextLabelText.textWrappingMode = TextWrappingModes.NoWrap;

        victoryNextRightArrowObj = ProStudioModalComponents.CreateIconChild(
            nextRowObj.transform, "NextRightArrow", ProStudioModalTheme.ArrowRightSprite, royalBlueInk, 38f).gameObject;

        victoryNextButton.targetGraphic = nextFaceImg;
        victoryNextButton.onClick.AddListener(() => onVictoryNext?.Invoke());

        // Ribbon Shower Overlay
        GameObject confettiObj = new GameObject("VictoryConfettiContainer", typeof(RectTransform));
        confettiObj.transform.SetParent(victoryRootObj.transform, false);
        victoryConfettiContainer = confettiObj.GetComponent<RectTransform>();
        victoryConfettiContainer.anchorMin = Vector2.zero;
        victoryConfettiContainer.anchorMax = Vector2.one;
        victoryConfettiContainer.offsetMin = Vector2.zero;
        victoryConfettiContainer.offsetMax = Vector2.zero;

        // Top HUD Bar
        GameObject topBarObj = new GameObject("VictoryTopBar", typeof(RectTransform));
        topBarObj.transform.SetParent(victoryRootObj.transform, false);
        victorySafeTopBarRect = topBarObj.GetComponent<RectTransform>();
        victorySafeTopBarRect.anchorMin = new Vector2(0f, 1f);
        victorySafeTopBarRect.anchorMax = new Vector2(1f, 1f);
        victorySafeTopBarRect.pivot = new Vector2(0.5f, 1f);
        victorySafeTopBarRect.anchoredPosition = new Vector2(0f, -44f);
        victorySafeTopBarRect.sizeDelta = new Vector2(-108f, 104f);

        GameObject coinPillObj = new GameObject(
            "VictoryTopCoinPill",
            typeof(RectTransform),
            typeof(HorizontalLayoutGroup),
            typeof(ContentSizeFitter));
        coinPillObj.transform.SetParent(topBarObj.transform, false);
        victoryTopCoinPillRect = coinPillObj.GetComponent<RectTransform>();
        victoryTopCoinPillRect.anchorMin = new Vector2(0f, 0.5f);
        victoryTopCoinPillRect.anchorMax = new Vector2(0f, 0.5f);
        victoryTopCoinPillRect.pivot = new Vector2(0f, 0.5f);
        victoryTopCoinPillRect.anchoredPosition = Vector2.zero;
        victoryTopCoinPillRect.sizeDelta = new Vector2(260f, 96f);

        GameObject coinPillShadow = new GameObject(
            "CoinPillSoftShadow", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        coinPillShadow.transform.SetParent(coinPillObj.transform, false);
        Image coinPillShadowImg = coinPillShadow.GetComponent<Image>();
        ProStudioModalTheme.ApplySoftCapsuleShadowSlice(coinPillShadowImg, 96f * 2.0f);
        coinPillShadowImg.color = SoftControlShadowColor;
        coinPillShadowImg.raycastTarget = false;
        coinPillShadow.GetComponent<LayoutElement>().ignoreLayout = true;
        RectTransform coinPillShadowRt = coinPillShadow.GetComponent<RectTransform>();
        coinPillShadowRt.anchorMin = Vector2.zero;
        coinPillShadowRt.anchorMax = Vector2.one;
        coinPillShadowRt.offsetMin = new Vector2(-48f, -54f);
        coinPillShadowRt.offsetMax = new Vector2(48f, 42f);

        GameObject coinPillBg = new GameObject(
            "CoinPillBg", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        coinPillBg.transform.SetParent(coinPillObj.transform, false);
        Image coinPillImg = coinPillBg.GetComponent<Image>();
        ProStudioModalTheme.ApplyCapsuleSlice(coinPillImg, pillSprite, 96f);
        coinPillImg.color = new Color(1f, 1f, 1f, 0.20f);
        coinPillImg.raycastTarget = false;
        coinPillBg.GetComponent<LayoutElement>().ignoreLayout = true;
        RectTransform coinPillBgRt = coinPillBg.GetComponent<RectTransform>();
        coinPillBgRt.anchorMin = Vector2.zero;
        coinPillBgRt.anchorMax = Vector2.one;
        coinPillBgRt.offsetMin = Vector2.zero;
        coinPillBgRt.offsetMax = Vector2.zero;

        GameObject coinPillBorder = new GameObject(
            "CoinPillBorder", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        coinPillBorder.transform.SetParent(coinPillObj.transform, false);
        Image coinPillBorderImg = coinPillBorder.GetComponent<Image>();
        ProStudioModalTheme.ApplyCapsuleOutlineSlice(coinPillBorderImg, hudPillOutlineSprite, 96f);
        coinPillBorderImg.color = new Color(1f, 1f, 1f, 0.45f);
        coinPillBorderImg.raycastTarget = false;
        coinPillBorder.GetComponent<LayoutElement>().ignoreLayout = true;
        RectTransform coinPillBorderRt = coinPillBorder.GetComponent<RectTransform>();
        coinPillBorderRt.anchorMin = Vector2.zero;
        coinPillBorderRt.anchorMax = Vector2.one;
        coinPillBorderRt.offsetMin = Vector2.zero;
        coinPillBorderRt.offsetMax = Vector2.zero;

        HorizontalLayoutGroup coinPillLayout = coinPillObj.GetComponent<HorizontalLayoutGroup>();
        coinPillLayout.padding = new RectOffset(14, 34, 10, 10);
        coinPillLayout.spacing = 18f;
        coinPillLayout.childAlignment = TextAnchor.MiddleLeft;
        coinPillLayout.childControlWidth = true;
        coinPillLayout.childControlHeight = true;
        coinPillLayout.childForceExpandWidth = false;
        coinPillLayout.childForceExpandHeight = false;

        ContentSizeFitter coinPillFitter = coinPillObj.GetComponent<ContentSizeFitter>();
        coinPillFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        coinPillFitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

        GameObject topCoinIconObj = new GameObject(
            "TopCoinIcon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        topCoinIconObj.transform.SetParent(coinPillObj.transform, false);
        Image topCoinIconImg = topCoinIconObj.GetComponent<Image>();
        topCoinIconImg.sprite = ProStudioModalTheme.StarCoinBadgeSprite;
        topCoinIconImg.color = Color.white;
        topCoinIconImg.preserveAspect = true;
        topCoinIconImg.raycastTarget = false;
        LayoutElement topCoinLe = topCoinIconObj.GetComponent<LayoutElement>();
        topCoinLe.preferredWidth = 68f;
        topCoinLe.preferredHeight = 68f;

        GameObject topCoinTxtObj = new GameObject("TopCoinBalance", typeof(RectTransform));
        topCoinTxtObj.transform.SetParent(coinPillObj.transform, false);
        victoryTopCoinText = topCoinTxtObj.AddComponent<TextMeshProUGUI>();
        ProStudioModalTheme.ApplyTextStyle(
            victoryTopCoinText, uiFont, "0", 42f, FontStyles.Bold,
            Color.white, TextAlignmentOptions.MidlineLeft);
        victoryTopCoinText.textWrappingMode = TextWrappingModes.NoWrap;

        GameObject homeBtnObj = new GameObject(
            "VictoryHomeButton", typeof(RectTransform), typeof(Button), typeof(Image));
        homeBtnObj.transform.SetParent(topBarObj.transform, false);
        victoryHomeButton = homeBtnObj.GetComponent<Button>();
        Image homeHit = homeBtnObj.GetComponent<Image>();
        homeHit.sprite = circleSprite;
        homeHit.color = Color.clear;
        homeHit.preserveAspect = true;
        homeHit.raycastTarget = true;
        RectTransform homeRt = homeBtnObj.GetComponent<RectTransform>();
        homeRt.anchorMin = new Vector2(1f, 0.5f);
        homeRt.anchorMax = new Vector2(1f, 0.5f);
        homeRt.pivot = new Vector2(1f, 0.5f);
        homeRt.anchoredPosition = Vector2.zero;
        homeRt.sizeDelta = new Vector2(96f, 96f);

        GameObject homeShadowObj = new GameObject("HomeSoftShadow", typeof(RectTransform), typeof(Image));
        homeShadowObj.transform.SetParent(homeBtnObj.transform, false);
        Image homeShadowImg = homeShadowObj.GetComponent<Image>();
        homeShadowImg.sprite = ProStudioModalTheme.SoftCircleShadowSprite;
        homeShadowImg.color = SoftControlShadowColor;
        homeShadowImg.preserveAspect = true;
        homeShadowImg.raycastTarget = false;
        RectTransform homeShadowRt = homeShadowObj.GetComponent<RectTransform>();
        homeShadowRt.anchorMin = Vector2.zero;
        homeShadowRt.anchorMax = Vector2.one;
        homeShadowRt.offsetMin = new Vector2(-28f, -34f);
        homeShadowRt.offsetMax = new Vector2(28f, 22f);

        GameObject homeBgObj = new GameObject("HomeBg", typeof(RectTransform), typeof(Image));
        homeBgObj.transform.SetParent(homeBtnObj.transform, false);
        Image homeBg = homeBgObj.GetComponent<Image>();
        homeBg.sprite = circleSprite;
        homeBg.color = new Color(1f, 1f, 1f, 0.20f);
        homeBg.preserveAspect = true;
        homeBg.raycastTarget = false;
        RectTransform homeBgRt = homeBgObj.GetComponent<RectTransform>();
        homeBgRt.anchorMin = Vector2.zero;
        homeBgRt.anchorMax = Vector2.one;
        homeBgRt.offsetMin = Vector2.zero;
        homeBgRt.offsetMax = Vector2.zero;
        victoryHomeButton.targetGraphic = homeBg;

        GameObject homeBorderObj = new GameObject("HomeBorder", typeof(RectTransform), typeof(Image));
        homeBorderObj.transform.SetParent(homeBtnObj.transform, false);
        Image homeBorderImg = homeBorderObj.GetComponent<Image>();
        homeBorderImg.sprite = hudCircleOutlineSprite;
        homeBorderImg.color = new Color(1f, 1f, 1f, 0.45f);
        homeBorderImg.preserveAspect = true;
        homeBorderImg.raycastTarget = false;
        RectTransform homeBorderRt = homeBorderObj.GetComponent<RectTransform>();
        homeBorderRt.anchorMin = Vector2.zero;
        homeBorderRt.anchorMax = Vector2.one;
        homeBorderRt.offsetMin = Vector2.zero;
        homeBorderRt.offsetMax = Vector2.zero;

        GameObject homeIconObj = new GameObject("HomeGlyph", typeof(RectTransform), typeof(Image));
        homeIconObj.transform.SetParent(homeBtnObj.transform, false);
        Image homeIconImg = homeIconObj.GetComponent<Image>();
        homeIconImg.sprite = ProStudioModalTheme.HomeHouseSprite;
        homeIconImg.color = Color.white;
        homeIconImg.preserveAspect = true;
        homeIconImg.raycastTarget = false;
        RectTransform homeIconRt = homeIconObj.GetComponent<RectTransform>();
        homeIconRt.anchorMin = new Vector2(0.5f, 0.5f);
        homeIconRt.anchorMax = new Vector2(0.5f, 0.5f);
        homeIconRt.pivot = new Vector2(0.5f, 0.5f);
        homeIconRt.sizeDelta = new Vector2(44f, 44f);

        victoryHomeButton.onClick.AddListener(() => onVictoryHome?.Invoke());

        victoryRootObj.SetActive(false);
    }

    // Pause Modal Builder (Composed via ProStudioModalKit)

    private void BuildPausePopup(Transform canvasTransform)
    {
        pauseDialog = ProStudioModalComponents.CreateDialog(
            canvasTransform,
            "PauseModal",
            uiFont,
            ProStudioCrestOptions.Gold(ProStudioModalTheme.PauseBarsSprite, 78f),
            showCloseX: true,
            onCloseClicked: () => onPauseResume?.Invoke(),
            defaultHeight: 840f);

        ProStudioModalComponents.AddTitle(pauseDialog, "Game Paused", uiFont, 62f, 76f);
        ProStudioModalComponents.AddSpacer(pauseDialog.ContentColumn, 48f);

        ProStudioModalComponents.AddCapsuleButton(
            pauseDialog,
            "ContinueButton",
            ProStudioButtonVariant.Gold3D,
            "Continue",
            uiFont,
            ProStudioModalTheme.PlayTriangleSprite,
            42f,
            44f,
            140f,
            () => onPauseResume?.Invoke());

        ProStudioModalComponents.AddSpacer(pauseDialog.ContentColumn, 26f);

        ProStudioModalComponents.AddCapsuleButton(
            pauseDialog,
            "RestartGameButton",
            ProStudioButtonVariant.White3D,
            "Restart Game",
            uiFont,
            iconSprite: null,
            iconSize: 0f,
            fontSize: 41f,
            btnHeight: 128f,
            onClick: () => onPauseRestart?.Invoke());

        ProStudioModalComponents.AddSpacer(pauseDialog.ContentColumn, 26f);

        ProStudioCapsuleButtonRefs settingsBtnRefs = ProStudioModalComponents.AddCapsuleButton(
            pauseDialog,
            "SettingsAndSoundButton",
            ProStudioButtonVariant.FrostedGlass,
            "Settings & Sound",
            uiFont,
            ProStudioModalTheme.SlidersSprite,
            42f,
            40f,
            128f,
            onClick: () =>
            {
                onHapticTap?.Invoke();
                TogglePauseSettingsTray();
            },
            tintIconWithLabel: true,
            trailingChevronSprite: ProStudioModalTheme.ChevronDownSprite,
            chevronSize: 32f);
        if (settingsBtnRefs.chevronImage != null)
            pauseChevronRect = settingsBtnRefs.chevronImage.rectTransform;

        // Expandable Inline Quick-Toggle Tray (Sound + Haptics)
        pauseTrayObj = new GameObject(
            "QuickSettingsTray",
            typeof(RectTransform),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement));
        pauseTrayObj.transform.SetParent(pauseDialog.ContentColumn, false);
        HorizontalLayoutGroup trayHlg = pauseTrayObj.GetComponent<HorizontalLayoutGroup>();
        trayHlg.padding = new RectOffset(0, 0, 18, 0);
        trayHlg.spacing = 18f;
        trayHlg.childAlignment = TextAnchor.MiddleCenter;
        trayHlg.childControlWidth = true;
        trayHlg.childControlHeight = true;
        trayHlg.childForceExpandWidth = true;
        trayHlg.childForceExpandHeight = true;
        pauseTrayLayout = pauseTrayObj.GetComponent<LayoutElement>();
        pauseTrayLayout.preferredWidth = 696f;
        pauseTrayLayout.preferredHeight = 136f;
        pauseDialog.RegisterResponsiveWidth(pauseTrayLayout, 0f);

        Sprite chipOutlineSprite = ProStudioModalTheme.FrostedBoxRim32Sprite;

        CreateQuickToggleChip(
            pauseTrayObj.transform,
            "SoundToggleChip",
            ProStudioModalTheme.CardMaskSprite,
            chipOutlineSprite,
            ProStudioModalTheme.SpeakerOnSprite,
            "Sound On",
            out pauseSoundChipBtn,
            out pauseSoundChipBg,
            out pauseSoundChipOutline,
            out pauseSoundChipIcon,
            out pauseSoundChipLabel);
        pauseSoundChipBtn.onClick.AddListener(() =>
        {
            pauseSoundEnabled = !pauseSoundEnabled;
            ApplyPauseChipVisuals();
            onPauseSoundToggled?.Invoke(pauseSoundEnabled);
        });

        CreateQuickToggleChip(
            pauseTrayObj.transform,
            "HapticsToggleChip",
            ProStudioModalTheme.CardMaskSprite,
            chipOutlineSprite,
            ProStudioModalTheme.HapticsSprite,
            "Haptics On",
            out pauseHapticsChipBtn,
            out pauseHapticsChipBg,
            out pauseHapticsChipOutline,
            out pauseHapticsChipIcon,
            out pauseHapticsChipLabel);
        pauseHapticsChipBtn.onClick.AddListener(() =>
        {
            pauseHapticsEnabled = !pauseHapticsEnabled;
            ApplyPauseChipVisuals();
            onPauseHapticsToggled?.Invoke(pauseHapticsEnabled);
        });

        pauseTrayObj.SetActive(false);

        ProStudioModalComponents.AddFooterDividerAndLink(
            pauseDialog,
            "MainMenuButton",
            "Main Menu",
            uiFont,
            ProStudioModalTheme.HomeHouseSprite,
            38f,
            14f,
            () => onPauseMainMenu?.Invoke(),
            out _);

        pauseDialog.RefreshLayout(true);
    }

    // Profile Settings Modal Builder (Composed via ProStudioModalKit)

    private void BuildSettingsPopup(Transform canvasTransform)
    {
        settingsDialog = ProStudioModalComponents.CreateDialog(
            canvasTransform,
            "SettingsModal",
            uiFont,
            ProStudioCrestOptions.Gold(ProStudioModalTheme.SettingsGearSprite, 82f),
            showCloseX: true,
            onCloseClicked: () => onSettingsClose?.Invoke(),
            defaultHeight: 820f);

        ProStudioModalComponents.AddTitle(settingsDialog, "Settings", uiFont, 62f, 76f);
        ProStudioModalComponents.AddSpacer(settingsDialog.ContentColumn, 44f);

        settingsSoundToggle = ProStudioModalComponents.AddFrostedSwitchRow(
            settingsDialog,
            "SoundEffectsBtn",
            "Sound Effects",
            uiFont,
            ProStudioModalTheme.SpeakerOnSprite,
            ProStudioModalTheme.SpeakerOffSprite,
            () =>
            {
                settingsSoundEnabled = !settingsSoundEnabled;
                settingsSoundToggle?.ApplyState(settingsSoundEnabled, false);
                onSettingsSoundToggled?.Invoke(settingsSoundEnabled);
            });

        ProStudioModalComponents.AddSpacer(settingsDialog.ContentColumn, 22f);

        settingsHapticsToggle = ProStudioModalComponents.AddFrostedSwitchRow(
            settingsDialog,
            "HapticsBtn",
            "Haptics",
            uiFont,
            ProStudioModalTheme.HapticsSprite,
            ProStudioModalTheme.HapticsSprite,
            () =>
            {
                settingsHapticsEnabled = !settingsHapticsEnabled;
                settingsHapticsToggle?.ApplyState(settingsHapticsEnabled, false);
                onSettingsHapticsToggled?.Invoke(settingsHapticsEnabled);
            });

        ProStudioModalComponents.AddSpacer(settingsDialog.ContentColumn, 22f);

        ProStudioModalComponents.AddFrostedNavRow(
            settingsDialog,
            "GoHomeBtn",
            "Main Menu",
            uiFont,
            ProStudioModalTheme.HomeHouseSprite,
            ProStudioModalTheme.ChevronRightSprite,
            () => onSettingsMainMenu?.Invoke());

        ProStudioModalComponents.AddSpacer(settingsDialog.ContentColumn, 38f);

        ProStudioModalComponents.AddCapsuleButton(
            settingsDialog,
            "CloseSetBtn",
            ProStudioButtonVariant.Gold3D,
            "Save & Close",
            uiFont,
            iconSprite: null,
            iconSize: 0f,
            fontSize: 42f,
            btnHeight: 132f,
            onClick: () => onSettingsClose?.Invoke());

        settingsDialog.RefreshLayout(true);
    }

    // Play With Friends ("Coming Soon") Modal Builder (Composed via ProStudioModalKit)

    private void BuildComingSoonPopup(Transform canvasTransform)
    {
        comingSoonDialog = ProStudioModalComponents.CreateDialog(
            canvasTransform,
            "MultiplayerModal",
            uiFont,
            ProStudioCrestOptions.Gold(ProStudioModalTheme.UsersFriendsSprite, 82f),
            showCloseX: true,
            onCloseClicked: CloseComingSoonPopup,
            defaultHeight: 640f,
            topPadding: 126,
            bottomPadding: 54);

        ProStudioModalComponents.AddMicroBadge(comingSoonDialog, "COMING SOON", uiFont);
        ProStudioModalComponents.AddSpacer(comingSoonDialog.ContentColumn, 24f);
        ProStudioModalComponents.AddTitle(comingSoonDialog, "Play with Friends", uiFont, 56f, 72f);
        ProStudioModalComponents.AddSpacer(comingSoonDialog.ContentColumn, 14f);
        ProStudioModalComponents.AddBodyText(
            comingSoonDialog,
            "Multiplayer battles & friend invites are on the way!",
            uiFont,
            30f);
        ProStudioModalComponents.AddSpacer(comingSoonDialog.ContentColumn, 38f);

        ProStudioModalComponents.AddCapsuleButton(
            comingSoonDialog,
            "BackToHomeButton",
            ProStudioButtonVariant.Gold3D,
            "Back to Home",
            uiFont,
            ProStudioModalTheme.HomeHouseSprite,
            42f,
            41f,
            132f,
            CloseComingSoonPopup);

        comingSoonDialog.RefreshLayout(true);
    }

    private void CloseComingSoonPopup()
    {
        HideComingSoonModal();
        onComingSoonClose?.Invoke();
    }

    private void CreateQuickToggleChip(
        Transform parent,
        string name,
        Sprite bgSprite,
        Sprite borderSprite,
        Sprite iconSprite,
        string defaultLabel,
        out Button button,
        out Image bgImg,
        out Image borderImg,
        out Image iconImg,
        out TextMeshProUGUI labelTmp)
    {
        GameObject chipObj = new GameObject(
            name,
            typeof(RectTransform),
            typeof(Button),
            typeof(Image),
            typeof(VerticalLayoutGroup));
        chipObj.transform.SetParent(parent, false);
        button = chipObj.GetComponent<Button>();
        bgImg = chipObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyRoundedCornerSlice(bgImg, bgSprite, 36f);
        bgImg.color = new Color(1f, 1f, 1f, 0.18f);
        bgImg.raycastTarget = true;

        VerticalLayoutGroup vlg = chipObj.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(14, 14, 14, 12);
        vlg.spacing = 6f;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        GameObject borderObj = new GameObject("ChipBorder", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        borderObj.transform.SetParent(chipObj.transform, false);
        borderImg = borderObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyRoundedCornerSlice(borderImg, borderSprite, 36f);
        borderImg.color = new Color(1f, 1f, 1f, 0.30f);
        borderImg.raycastTarget = false;
        borderObj.GetComponent<LayoutElement>().ignoreLayout = true;
        RectTransform borderRt = borderObj.GetComponent<RectTransform>();
        borderRt.anchorMin = Vector2.zero;
        borderRt.anchorMax = Vector2.one;
        borderRt.offsetMin = Vector2.zero;
        borderRt.offsetMax = Vector2.zero;

        iconImg = ProStudioModalComponents.CreateIconChild(
            chipObj.transform, "ChipIcon", iconSprite, ProStudioModalTheme.GoldTopColor, 46f);

        GameObject lblObj = new GameObject("ChipLabel", typeof(RectTransform), typeof(LayoutElement));
        lblObj.transform.SetParent(chipObj.transform, false);
        labelTmp = lblObj.AddComponent<TextMeshProUGUI>();
        ProStudioModalTheme.ApplyTextStyle(
            labelTmp, uiFont, defaultLabel, 26f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        labelTmp.textWrappingMode = TextWrappingModes.NoWrap;
        lblObj.GetComponent<LayoutElement>().preferredHeight = 32f;
    }

    private void TogglePauseSettingsTray()
    {
        isPauseSettingsExpanded = !isPauseSettingsExpanded;
        if (pauseTrayObj != null)
            pauseTrayObj.SetActive(isPauseSettingsExpanded);
        pauseDialog?.RefreshLayout(true);
    }

    private void ApplyPauseChipVisuals()
    {
        Color onFill = new Color(1f, 1f, 1f, 0.18f);
        Color offFill = new Color(0.063f, 0.165f, 0.420f, 0.58f);
        Color onBorder = new Color(1f, 1f, 1f, 0.32f);
        Color offBorder = new Color(1f, 1f, 1f, 0.18f);
        Color onIconCol = ProStudioModalTheme.GoldTopColor;
        Color offIconCol = new Color(0.729f, 0.902f, 0.992f, 0.65f);
        Color onTextCol = Color.white;
        Color offTextCol = new Color(0.878f, 0.949f, 0.996f, 0.72f);

        if (pauseSoundChipBg != null) pauseSoundChipBg.color = pauseSoundEnabled ? onFill : offFill;
        if (pauseSoundChipOutline != null) pauseSoundChipOutline.color = pauseSoundEnabled ? onBorder : offBorder;
        if (pauseSoundChipIcon != null)
        {
            pauseSoundChipIcon.sprite = pauseSoundEnabled
                ? ProStudioModalTheme.SpeakerOnSprite
                : ProStudioModalTheme.SpeakerOffSprite;
            pauseSoundChipIcon.color = pauseSoundEnabled ? onIconCol : offIconCol;
        }
        if (pauseSoundChipLabel != null)
        {
            pauseSoundChipLabel.color = pauseSoundEnabled ? onTextCol : offTextCol;
            pauseSoundChipLabel.text = pauseSoundEnabled ? "Sound On" : "Sound Off";
        }

        if (pauseHapticsChipBg != null) pauseHapticsChipBg.color = pauseHapticsEnabled ? onFill : offFill;
        if (pauseHapticsChipOutline != null) pauseHapticsChipOutline.color = pauseHapticsEnabled ? onBorder : offBorder;
        if (pauseHapticsChipIcon != null) pauseHapticsChipIcon.color = pauseHapticsEnabled ? onIconCol : offIconCol;
        if (pauseHapticsChipLabel != null)
        {
            pauseHapticsChipLabel.color = pauseHapticsEnabled ? onTextCol : offTextCol;
            pauseHapticsChipLabel.text = pauseHapticsEnabled ? "Haptics On" : "Haptics Off";
        }
    }

    // Victory Responsive Layout & Animations

    private void UpdateVictoryLayout(bool force)
    {
        if (victoryStageAreaRect == null || victoryBottomActionsRect == null)
            return;

        Rect safe = Screen.safeArea;
        if (!force
            && victoryLastLayoutW == Screen.width
            && victoryLastLayoutH == Screen.height
            && victoryLastSafeArea == safe)
            return;

        victoryLastLayoutW = Screen.width;
        victoryLastLayoutH = Screen.height;
        victoryLastSafeArea = safe;

        if (Screen.width <= 0 || Screen.height <= 0)
            return;

        if (safe.width <= 0f || safe.height <= 0f)
            safe = new Rect(0f, 0f, Screen.width, Screen.height);

        float scaleFactor = rootCanvas != null && rootCanvas.scaleFactor > 0.0001f
            ? rootCanvas.scaleFactor
            : 1f;

        float leftInset = safe.xMin / scaleFactor;
        float rightInset = (Screen.width - safe.xMax) / scaleFactor;
        float topInset = (Screen.height - safe.yMax) / scaleFactor;
        float bottomInset = safe.yMin / scaleFactor;
        float canvasW = Screen.width / scaleFactor;
        float safeW = Mathf.Max(460f, canvasW - leftInset - rightInset);

        if (victorySafeTopBarRect != null)
        {
            float barPosX = (leftInset - rightInset) * 0.5f;
            victorySafeTopBarRect.anchoredPosition = new Vector2(barPosX, -(34f + topInset));
            victorySafeTopBarRect.sizeDelta = new Vector2(-(108f + leftInset + rightInset), 104f);
        }

        float centerOffsetX = (leftInset - rightInset) * 0.5f;
        float ctaW = Mathf.Clamp(safeW * 0.88f, 600f, 940f);
        victoryCtaWidth = ctaW;
        victoryBottomActionsRect.anchoredPosition = new Vector2(centerOffsetX, 52f + bottomInset);
        victoryBottomActionsRect.sizeDelta = new Vector2(ctaW, 316f);

        float cardW = Mathf.Clamp(safeW * 0.74f, 540f, 780f);
        if (victoryRewardCardRect != null)
        {
            LayoutElement cardLe = victoryRewardCardRect.GetComponent<LayoutElement>();
            if (cardLe != null)
                cardLe.preferredWidth = cardW;
        }

        victoryStageAreaRect.offsetMin = new Vector2(54f + leftInset, 396f + bottomInset);
        victoryStageAreaRect.offsetMax = new Vector2(-54f - rightInset, -(172f + topInset));

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(victoryStageAreaRect);
        LayoutRebuilder.ForceRebuildLayoutImmediate(victoryBottomActionsRect);
        if (victoryWatchAdRowRect != null) LayoutRebuilder.ForceRebuildLayoutImmediate(victoryWatchAdRowRect);
        if (victoryNextRowRect != null) LayoutRebuilder.ForceRebuildLayoutImmediate(victoryNextRowRect);

        if (victoryCrestSlotRect != null)
        {
            Vector3 crownPos = victoryCrestSlotRect.position;
            if (victoryScreenRaysRect != null) victoryScreenRaysRect.position = crownPos;
            if (victorySecondaryRaysRect != null) victorySecondaryRaysRect.position = crownPos;
            if (victoryCoreGlowRect != null) victoryCoreGlowRect.position = crownPos;
        }
    }

    private void TickVictoryAnimations(float dt)
    {
        if (dt <= 0f)
            return;

        victoryAnimTime += dt;

        if (victoryScreenRaysRect != null)
            victoryScreenRaysRect.Rotate(0f, 0f, -(360f / 32f) * dt);
        if (victorySecondaryRaysRect != null)
            victorySecondaryRaysRect.Rotate(0f, 0f, (360f / 54f) * dt);

        if (victoryCrestSlotRect != null)
        {
            Vector3 crownPos = victoryCrestSlotRect.position;
            if (victoryScreenRaysRect != null) victoryScreenRaysRect.position = crownPos;
            if (victorySecondaryRaysRect != null) victorySecondaryRaysRect.position = crownPos;
            if (victoryCoreGlowRect != null) victoryCoreGlowRect.position = crownPos;
        }

        if (victoryCoreGlowRect != null)
        {
            float breathe = Mathf.Sin(victoryAnimTime * 1.65f) * 0.5f + 0.5f;
            victoryCoreGlowRect.localScale = Vector3.one * Mathf.Lerp(0.95f, 1.07f, breathe);
            if (victoryCoreGlowImage != null)
            {
                Color c = victoryCoreGlowImage.color;
                c.a = Mathf.Lerp(0.22f, 0.31f, breathe);
                victoryCoreGlowImage.color = c;
            }
        }

        TickVictoryAmbientMotes(dt);

        if (victoryCrownHaloRect != null)
        {
            float haloScale = 0.97f + (Mathf.Sin(victoryAnimTime * 2.2f) * 0.5f + 0.5f) * 0.08f;
            victoryCrownHaloRect.localScale = Vector3.one * haloScale;
        }
        if (victoryCrownHaloImage != null)
        {
            Color c = victoryCrownHaloImage.color;
            c.a = 0.14f + (Mathf.Sin(victoryAnimTime * 2.2f) * 0.5f + 0.5f) * 0.10f;
            victoryCrownHaloImage.color = c;
        }

        if (victoryCrestVisualRect != null)
        {
            float t = victoryAnimTime - 0.04f;
            if (t <= 0f)
            {
                victoryCrestVisualRect.localScale = Vector3.one * 0.75f;
                victoryCrestVisualRect.anchoredPosition = new Vector2(0f, -24f);
                if (victoryCrestCanvasGroup != null) victoryCrestCanvasGroup.alpha = 0f;
            }
            else if (t < 0.42f)
            {
                float u = t / 0.42f;
                float sc;
                float y;
                if (u < 0.70f)
                {
                    float k = Mathf.SmoothStep(0f, 1f, u / 0.70f);
                    sc = Mathf.Lerp(0.75f, 1.04f, k);
                    y = Mathf.Lerp(-24f, 3f, k);
                }
                else
                {
                    float k = Mathf.SmoothStep(0f, 1f, (u - 0.70f) / 0.30f);
                    sc = Mathf.Lerp(1.04f, 1.0f, k);
                    y = Mathf.Lerp(3f, 0f, k);
                }
                victoryCrestVisualRect.localScale = Vector3.one * sc;
                victoryCrestVisualRect.anchoredPosition = new Vector2(0f, y);
                if (victoryCrestCanvasGroup != null)
                    victoryCrestCanvasGroup.alpha = Mathf.Clamp01(u / 0.35f);
            }
            else
            {
                float bob = Mathf.Sin((victoryAnimTime - 0.46f) * 2.1f) * 5f;
                victoryCrestVisualRect.localScale = Vector3.one;
                victoryCrestVisualRect.anchoredPosition = new Vector2(0f, bob);
                if (victoryCrestCanvasGroup != null) victoryCrestCanvasGroup.alpha = 1f;
            }
        }

        float[] starDelays = { 0.20f, 0.28f, 0.36f };
        float[] starDurs = { 0.38f, 0.40f, 0.38f };
        float[] baseTilts = { 10f, 0f, -10f };
        for (int i = 0; i < 3; i++)
        {
            RectTransform starRt = victoryStarRects[i];
            if (starRt == null) continue;
            float localT = victoryAnimTime - starDelays[i];
            if (localT <= 0f)
            {
                starRt.localScale = Vector3.one * 0.35f;
                if (victoryStarCanvasGroups[i] != null) victoryStarCanvasGroups[i].alpha = 0f;
                continue;
            }
            float dur = starDurs[i];
            if (localT < dur)
            {
                float u = Mathf.Clamp01(localT / dur);
                float sc;
                float rot;
                if (u < 0.70f)
                {
                    float k = Mathf.SmoothStep(0f, 1f, u / 0.70f);
                    sc = Mathf.Lerp(0.35f, 1.12f, k);
                    rot = Mathf.Lerp(baseTilts[i] + 14f, baseTilts[i] - 3f, k);
                }
                else
                {
                    float k = Mathf.SmoothStep(0f, 1f, (u - 0.70f) / 0.30f);
                    sc = Mathf.Lerp(1.12f, 1.0f, k);
                    rot = Mathf.Lerp(baseTilts[i] - 3f, baseTilts[i], k);
                }
                starRt.localScale = Vector3.one * sc;
                starRt.localRotation = Quaternion.Euler(0f, 0f, rot);
                if (victoryStarCanvasGroups[i] != null)
                    victoryStarCanvasGroups[i].alpha = Mathf.Clamp01(u / 0.35f);
            }
            else if (Mathf.Abs(starRt.localScale.x - 1f) > 0.001f || (victoryStarCanvasGroups[i] != null && victoryStarCanvasGroups[i].alpha < 0.99f))
            {
                starRt.localScale = Vector3.one;
                starRt.localRotation = Quaternion.Euler(0f, 0f, baseTilts[i]);
                if (victoryStarCanvasGroups[i] != null) victoryStarCanvasGroups[i].alpha = 1f;
            }
        }

        TickVictorySoftFadeUp(victoryTitleVisualRect, victoryTitleCanvasGroup, victoryAnimTime - 0.24f, 0.32f);
        TickVictorySoftFadeUp(victoryCardVisualRect, victoryCardCanvasGroup, victoryAnimTime - 0.34f, 0.34f);
        TickVictorySoftFadeUp(victoryCtaVisualRect, victoryCtaCanvasGroup, victoryAnimTime - 0.42f, 0.34f);

        if (victoryWatchAdShimmerRect != null && victoryWatchAdShimmerRect.gameObject.activeSelf)
        {
            float halfTravel = victoryCtaWidth * 0.78f;
            float sheenT = victoryAnimTime - 0.68f;
            if (sheenT >= 0f && sheenT <= 0.65f)
            {
                float k = sheenT / 0.65f;
                float eased = 1f - Mathf.Pow(1f - k, 2f);
                victoryWatchAdShimmerRect.anchoredPosition =
                    new Vector2(Mathf.Lerp(-halfTravel, halfTravel, eased), 0f);
            }
            else if (sheenT > 0.65f)
            {
                victoryWatchAdShimmerRect.anchoredPosition = new Vector2(halfTravel, 0f);
            }
            else
            {
                victoryWatchAdShimmerRect.anchoredPosition = new Vector2(-halfTravel, 0f);
            }
        }

        if (isVictoryRewardCounting && victoryRewardAmountText != null)
        {
            victoryRewardCountElapsed += dt;
            float countT = Mathf.Clamp01(victoryRewardCountElapsed / 0.38f);
            float eased = 1f - Mathf.Pow(1f - countT, 3f);
            int val = Mathf.RoundToInt(Mathf.Lerp(victoryEarnedCoinsStart, victoryEarnedCoinsTarget, eased));
            victoryRewardAmountText.text = $"+{val}";
            if (countT >= 1f)
            {
                victoryRewardAmountText.text = $"+{victoryEarnedCoinsTarget}";
                isVictoryRewardCounting = false;
            }
        }

        if (isVictoryBalanceAnimating && victoryTopCoinText != null)
        {
            victoryBalanceAnimElapsed += dt;
            float balT = Mathf.Clamp01(victoryBalanceAnimElapsed / 0.48f);
            float easedBal = 1f - Mathf.Pow(1f - balT, 3f);
            victoryCurrentDisplayedBalance = Mathf.RoundToInt(
                Mathf.Lerp(victoryBalanceStart, victoryTargetBalance, easedBal));
            victoryTopCoinText.text = victoryCurrentDisplayedBalance.ToString("N0", CultureInfo.InvariantCulture);
            if (balT >= 1f)
            {
                victoryCurrentDisplayedBalance = victoryTargetBalance;
                victoryTopCoinText.text = victoryTargetBalance.ToString("N0", CultureInfo.InvariantCulture);
                isVictoryBalanceAnimating = false;
            }
        }
        if (victoryCoinPillPulseTimer > 0f && victoryTopCoinPillRect != null)
        {
            victoryCoinPillPulseTimer = Mathf.Max(0f, victoryCoinPillPulseTimer - dt);
            float pulse = Mathf.Sin((victoryCoinPillPulseTimer / 0.45f) * Mathf.PI);
            victoryTopCoinPillRect.localScale = Vector3.one * (1f + pulse * 0.08f);
        }

        TickVictoryConfetti(dt);
    }

    private static void TickVictorySoftFadeUp(
        RectTransform rect, CanvasGroup cg, float localT, float duration)
    {
        if (rect == null || cg == null)
            return;

        if (localT <= 0f)
        {
            cg.alpha = 0f;
            rect.anchoredPosition = new Vector2(0f, -24f);
        }
        else if (localT < duration)
        {
            float u = Mathf.Clamp01(localT / duration);
            float eased = 1f - Mathf.Pow(1f - u, 3f);
            cg.alpha = eased;
            rect.anchoredPosition = new Vector2(0f, Mathf.Lerp(-24f, 0f, eased));
        }
        else if (cg.alpha < 0.999f || Mathf.Abs(rect.anchoredPosition.y) > 0.1f)
        {
            cg.alpha = 1f;
            rect.anchoredPosition = Vector2.zero;
        }
    }

    private static readonly Color[] RibbonFrontPalette =
    {
        new Color(1.000f, 0.361f, 0.541f),
        new Color(1.000f, 0.878f, 0.278f),
        new Color(0.361f, 0.882f, 0.902f),
        new Color(0.290f, 0.871f, 0.502f),
        new Color(0.984f, 0.573f, 0.235f),
        new Color(0.753f, 0.518f, 0.988f),
        Color.white,
        new Color(0.957f, 0.447f, 0.714f)
    };

    private static readonly Color[] RibbonBackPalette =
    {
        new Color(0.859f, 0.153f, 0.467f),
        new Color(0.918f, 0.702f, 0.031f),
        new Color(0.055f, 0.647f, 0.914f),
        new Color(0.086f, 0.639f, 0.290f),
        new Color(0.918f, 0.345f, 0.047f),
        new Color(0.576f, 0.200f, 0.918f),
        new Color(0.796f, 0.835f, 0.882f),
        new Color(0.745f, 0.094f, 0.365f)
    };

    private void SpawnVictoryConfetti(int count)
    {
        if (victoryConfettiContainer == null)
            return;

        ClearVictoryConfetti();
        ribbonShowerElapsed = 0f;
        ribbonEmitAccumulator = 0f;
        isRibbonShowerActive = true;

        float halfW = victoryConfettiContainer.rect.width > 100f
            ? victoryConfettiContainer.rect.width * 0.5f
            : 540f;
        float halfH = victoryConfettiContainer.rect.height > 100f
            ? victoryConfettiContainer.rect.height * 0.5f
            : 960f;

        for (int i = 0; i < count; i++)
        {
            float initY = halfH + UnityEngine.Random.Range(-420f, 40f);
            SpawnSingleRibbonParticle(initY, halfW);
        }
    }

    private void SpawnSingleRibbonParticle(float startY, float halfW)
    {
        if (victoryConfettiContainer == null)
            return;

        int colorIdx = UnityEngine.Random.Range(0, RibbonFrontPalette.Length);
        float roll = UnityEngine.Random.value;
        int pType = roll < 0.36f ? 0 : (roll < 0.80f ? 1 : 2);
        float depth = UnityEngine.Random.Range(0.78f, 1.22f);

        float w = (pType == 0 ? UnityEngine.Random.Range(38f, 58f) : pType == 1 ? UnityEngine.Random.Range(24f, 38f) : UnityEngine.Random.Range(16f, 24f)) * depth;
        float h = (pType == 0 ? UnityEngine.Random.Range(13f, 18f) : pType == 1 ? UnityEngine.Random.Range(12f, 18f) : UnityEngine.Random.Range(16f, 24f)) * depth;

        GameObject piece = new GameObject("RibbonPiece", typeof(RectTransform), typeof(Image));
        piece.transform.SetParent(victoryConfettiContainer, false);
        Image img = piece.GetComponent<Image>();
        img.sprite = pType == 0 ? ProStudioModalTheme.WavyStreamerSprite : ProStudioModalTheme.RibbonRectSprite;
        Color front = RibbonFrontPalette[colorIdx];
        front.a = 0.96f;
        img.color = front;
        img.preserveAspect = pType == 0;
        img.raycastTarget = false;

        Vector2 startPos = new Vector2(UnityEngine.Random.Range(-halfW + 30f, halfW - 30f), startY);
        RectTransform rt = piece.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = startPos;
        rt.sizeDelta = new Vector2(w, h);
        float rotDeg = UnityEngine.Random.Range(0f, 360f);
        rt.localRotation = Quaternion.Euler(0f, 0f, rotDeg);

        ribbonParticles.Add(new VictoryRibbonParticle
        {
            rect = rt,
            image = img,
            pos = startPos,
            vel = new Vector2(
                UnityEngine.Random.Range(-110f, 110f),
                -UnityEngine.Random.Range(380f, 740f) * depth),
            rotDeg = rotDeg,
            vRotDeg = UnityEngine.Random.Range(-260f, 260f),
            tilt = UnityEngine.Random.Range(0f, Mathf.PI * 2f),
            vTilt = UnityEngine.Random.Range(5.4f, 12.6f),
            swayPhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f),
            swaySpeed = UnityEngine.Random.Range(2.7f, 5.4f),
            swayAmp = UnityEngine.Random.Range(110f, 270f),
            frontCol = front,
            backCol = RibbonBackPalette[colorIdx],
            baseAlpha = 0.96f
        });
    }

    private void TickVictoryConfetti(float dt)
    {
        if (!isRibbonShowerActive || victoryConfettiContainer == null)
            return;

        const float duration = 3.0f;
        const float emitEnd = 2.15f;
        const float fadeStart = 2.50f;

        ribbonShowerElapsed += dt;

        float halfW = victoryConfettiContainer.rect.width > 100f
            ? victoryConfettiContainer.rect.width * 0.5f
            : 540f;
        float halfH = victoryConfettiContainer.rect.height > 100f
            ? victoryConfettiContainer.rect.height * 0.5f
            : 960f;

        if (ribbonShowerElapsed < emitEnd)
        {
            ribbonEmitAccumulator += dt;
            while (ribbonEmitAccumulator >= 0.036f)
            {
                ribbonEmitAccumulator -= 0.036f;
                SpawnSingleRibbonParticle(halfH + UnityEngine.Random.Range(24f, 64f), halfW);
                if (UnityEngine.Random.value < 0.75f)
                    SpawnSingleRibbonParticle(halfH + UnityEngine.Random.Range(24f, 74f), halfW);
            }
        }

        float globalFade = ribbonShowerElapsed <= fadeStart
            ? 1f
            : Mathf.Clamp01(1f - (ribbonShowerElapsed - fadeStart) / (duration - fadeStart));

        for (int i = ribbonParticles.Count - 1; i >= 0; i--)
        {
            VictoryRibbonParticle p = ribbonParticles[i];
            if (p.rect == null || p.image == null)
            {
                ribbonParticles.RemoveAt(i);
                continue;
            }

            p.swayPhase += p.swaySpeed * dt;
            p.tilt += p.vTilt * dt;
            p.rotDeg += p.vRotDeg * dt;

            p.vel.y = Mathf.Max(p.vel.y - 240f * dt, -760f);
            p.pos.x += (p.vel.x + Mathf.Sin(p.swayPhase) * p.swayAmp) * dt;
            p.pos.y += p.vel.y * dt;

            if (p.pos.y < -halfH - 80f)
            {
                p.rect.gameObject.SetActive(false);
                Destroy(p.rect.gameObject);
                ribbonParticles.RemoveAt(i);
                continue;
            }

            float flipCos = Mathf.Cos(p.tilt);
            float sy = Mathf.Max(0.14f, Mathf.Abs(flipCos));
            Color col = flipCos >= 0f ? p.frontCol : p.backCol;
            col.a = p.baseAlpha * globalFade;

            p.image.color = col;
            p.rect.anchoredPosition = p.pos;
            p.rect.localRotation = Quaternion.Euler(0f, 0f, p.rotDeg);
            p.rect.localScale = new Vector3(1f, sy, 1f);
            ribbonParticles[i] = p;
        }

        if (ribbonShowerElapsed >= duration)
            ClearVictoryConfetti();
    }

    private void ClearVictoryConfetti()
    {
        isRibbonShowerActive = false;
        for (int i = 0; i < ribbonParticles.Count; i++)
        {
            if (ribbonParticles[i].rect != null)
            {
                ribbonParticles[i].rect.gameObject.SetActive(false);
                Destroy(ribbonParticles[i].rect.gameObject);
            }
        }
        ribbonParticles.Clear();
    }

    private static void CreateTopGlossOverlay(Transform parent, Sprite glossSprite)
    {
        GameObject glossObj = new GameObject("TopSpecularGloss", typeof(RectTransform), typeof(Image));
        glossObj.transform.SetParent(parent, false);
        Image img = glossObj.GetComponent<Image>();
        img.sprite = glossSprite;
        img.type = Image.Type.Simple;
        img.preserveAspect = false;
        img.raycastTarget = false;
        RectTransform rt = glossObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.09f, 0.82f);
        rt.anchorMax = new Vector2(0.91f, 0.99f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
