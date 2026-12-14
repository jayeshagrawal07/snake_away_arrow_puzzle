using System;
using SnakeEscape.Application;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Optional external Ad SDK adapter (e.g., Google Mobile Ads BannerView or Unity LevelPlay).
/// Implement and register via GameplayBannerAdController.SetAdProvider to switch from the
/// placeholder UI to live native SDK banner ads without changing UI or GameManager logic.
/// </summary>
public interface IBannerAdProvider
{
    void LoadBanner();
    void ShowBanner();
    void HideBanner();
    void DestroyBanner();
}

/// <summary>
/// Controls a soft-grey full-width bottom ad dock tray containing a compact banner ad slot,
/// visually separated from the gameplay board and booster controls and shown only during active play.
/// </summary>
public sealed class GameplayBannerAdController : MonoBehaviour
{
    private const float DockContentHeight = 112f;
    private const float DockDividerHeight = 2f;
    private const float CardHeight = 88f;
    private const float CardBottomOffsetAboveSafeArea = 12f;
    private const float MaxCardWidth = 740f;
    private const float MinCardWidth = 440f;

    private static readonly Color DockTrayBgColor = new Color(0.945f, 0.961f, 0.976f, 1.00f);   // #F1F5F9
    private static readonly Color DockDividerColor = new Color(0.886f, 0.910f, 0.941f, 1.00f);  // #E2E8F0
    private static readonly Color CardSurfaceColor = Color.white;                               // #FFFFFF
    private static readonly Color CardBorderColor = new Color(0.820f, 0.859f, 0.910f, 1.00f);   // #CBD5E1
    private static readonly Color CardShadowColor = new Color(0.059f, 0.125f, 0.275f, 0.05f);
    private static readonly Color AdTagBgColor = new Color(0.933f, 0.945f, 1.000f, 1.00f);      // #EEF2FF
    private static readonly Color AdTagFgColor = new Color(0.310f, 0.275f, 0.898f, 1.00f);      // #4F46E5
    private static readonly Color TitleColor = new Color(0.059f, 0.090f, 0.165f, 1.00f);        // #0F172A
    private static readonly Color SubtitleColor = new Color(0.392f, 0.455f, 0.545f, 1.00f);     // #64748B
    private static readonly Color InfoBadgeBgColor = new Color(0.945f, 0.961f, 0.976f, 1.00f);  // #F1F5F9

    private GameObject bannerRootObj;
    private RectTransform bannerRect;
    private RectTransform cardRect;
    private bool isInitialized;
    private bool isBannerVisible;
    private bool hidePlaceholderWhenProviderActive = true;
    private Action onHapticTap;
    private IBannerAdProvider adProvider;

    public GameObject BannerRootObject => bannerRootObj;
    public RectTransform BannerRectTransform => bannerRect;
    public bool IsBannerVisible => isBannerVisible;

    public event Action OnBannerClicked;
    public event Action<bool> OnBannerVisibilityChanged;
    public event Action<AdImpressionRevenueData> OnBannerImpressionRevenue;

    public void Initialize(
        Transform canvasTr,
        Sprite roundedCardSprite,
        Sprite pillSprite,
        Sprite circleSprite,
        TMP_FontAsset uiFont,
        Action onHapticTap = null)
    {
        if (canvasTr == null)
            return;

        this.onHapticTap = onHapticTap;

        Transform existing = canvasTr.Find("GameplayBannerAd");
        if (existing != null)
            Destroy(existing.gameObject);

        // Full-width docked bottom tray that extends behind bottom gesture insets cleanly.
        bannerRootObj = new GameObject("GameplayBannerAd", typeof(RectTransform), typeof(Image));
        bannerRootObj.transform.SetParent(canvasTr, false);

        bannerRect = bannerRootObj.GetComponent<RectTransform>();
        bannerRect.anchorMin = new Vector2(0f, 0f);
        bannerRect.anchorMax = new Vector2(1f, 0f);
        bannerRect.pivot = new Vector2(0.5f, 0f);
        bannerRect.anchoredPosition = Vector2.zero;
        bannerRect.sizeDelta = new Vector2(0f, DockContentHeight);
        bannerRect.localScale = Vector3.one;

        Image trayBg = bannerRootObj.GetComponent<Image>();
        trayBg.color = DockTrayBgColor;
        trayBg.raycastTarget = true;

        BuildTopDivider();
        BuildBannerCard(roundedCardSprite, pillSprite, circleSprite, uiFont);

        isInitialized = true;
        isBannerVisible = false;
        bannerRootObj.SetActive(false);
    }

    public void SetAdProvider(IBannerAdProvider provider, bool loadImmediately = true, bool hidePlaceholder = true)
    {
        if (adProvider is IAdMediationRevenueSource prevRevSource)
            prevRevSource.OnImpressionRevenue -= HandleProviderImpressionRevenue;

        if (adProvider != null && !ReferenceEquals(adProvider, provider))
            adProvider.DestroyBanner();

        adProvider = provider;
        hidePlaceholderWhenProviderActive = hidePlaceholder;

        if (adProvider is IAdMediationRevenueSource nextRevSource)
            nextRevSource.OnImpressionRevenue += HandleProviderImpressionRevenue;

        if (adProvider != null)
        {
            if (loadImmediately)
                adProvider.LoadBanner();
            ApplyVisibilityToTarget(isBannerVisible);
        }
        else if (isInitialized && bannerRootObj != null)
        {
            bannerRootObj.SetActive(isBannerVisible);
        }
    }

    private void HandleProviderImpressionRevenue(AdImpressionRevenueData ilrd)
    {
        var normalized = new AdImpressionRevenueData(
            ilrd.MediationPlatform,
            ilrd.WinningNetwork,
            ilrd.AdUnitId,
            string.IsNullOrEmpty(ilrd.Placement) ? AdPlacements.GameplayBanner : ilrd.Placement,
            AdFormat.Banner,
            ilrd.RevenueUsd,
            ilrd.Currency,
            ilrd.Precision);
        OnBannerImpressionRevenue?.Invoke(normalized);
    }

    public void SetBannerVisible(bool visible)
    {
        if (!isInitialized)
            return;
        if (isBannerVisible == visible)
            return;

        isBannerVisible = visible;
        ApplyVisibilityToTarget(visible);
        OnBannerVisibilityChanged?.Invoke(visible);
    }

    public void UpdateSafeAreaLayout(float canvasWidth, float leftInset, float rightInset, float bottomInset)
    {
        if (bannerRect != null)
        {
            bannerRect.anchoredPosition = Vector2.zero;
            bannerRect.sizeDelta = new Vector2(0f, DockContentHeight + Mathf.Max(0f, bottomInset));
        }

        if (cardRect != null)
        {
            float safeAvailWidth = Mathf.Max(MinCardWidth, canvasWidth - leftInset - rightInset - 56f);
            float targetWidth = Mathf.Clamp(safeAvailWidth, MinCardWidth, MaxCardWidth);
            cardRect.anchoredPosition = new Vector2(
                (leftInset - rightInset) * 0.5f,
                CardBottomOffsetAboveSafeArea + Mathf.Max(0f, bottomInset));
            cardRect.sizeDelta = new Vector2(targetWidth, CardHeight);
        }
    }

    private void ApplyVisibilityToTarget(bool visible)
    {
        if (adProvider != null)
        {
            if (visible)
                adProvider.ShowBanner();
            else
                adProvider.HideBanner();

            if (bannerRootObj != null)
                bannerRootObj.SetActive(visible && !hidePlaceholderWhenProviderActive);
            return;
        }

        if (bannerRootObj != null)
            bannerRootObj.SetActive(visible);
    }

    private void HandleBannerClicked()
    {
        onHapticTap?.Invoke();
        OnBannerClicked?.Invoke();
    }

    private void BuildTopDivider()
    {
        GameObject divObj = new GameObject("DockTopDivider", typeof(RectTransform), typeof(Image));
        divObj.transform.SetParent(bannerRootObj.transform, false);

        Image divImg = divObj.GetComponent<Image>();
        divImg.color = DockDividerColor;
        divImg.raycastTarget = false;

        RectTransform divRt = divObj.GetComponent<RectTransform>();
        divRt.anchorMin = new Vector2(0f, 1f);
        divRt.anchorMax = new Vector2(1f, 1f);
        divRt.pivot = new Vector2(0.5f, 1f);
        divRt.anchoredPosition = Vector2.zero;
        divRt.sizeDelta = new Vector2(0f, DockDividerHeight);
    }

    private void BuildBannerCard(Sprite roundedCardSprite, Sprite pillSprite, Sprite circleSprite, TMP_FontAsset uiFont)
    {
        GameObject cardObj = new GameObject(
            "BannerAdCard",
            typeof(RectTransform),
            typeof(Image),
            typeof(Button),
            typeof(Outline),
            typeof(Shadow));
        cardObj.transform.SetParent(bannerRootObj.transform, false);

        cardRect = cardObj.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0f);
        cardRect.anchorMax = new Vector2(0.5f, 0f);
        cardRect.pivot = new Vector2(0.5f, 0f);
        cardRect.anchoredPosition = new Vector2(0f, CardBottomOffsetAboveSafeArea);
        cardRect.sizeDelta = new Vector2(MaxCardWidth, CardHeight);
        cardRect.localScale = Vector3.one;

        Image cardBg = cardObj.GetComponent<Image>();
        if (roundedCardSprite != null)
        {
            cardBg.sprite = roundedCardSprite;
            cardBg.type = Image.Type.Sliced;
            cardBg.pixelsPerUnitMultiplier = 1.6f;
        }
        cardBg.color = CardSurfaceColor;
        cardBg.raycastTarget = true;

        Outline outline = cardObj.GetComponent<Outline>();
        outline.effectColor = CardBorderColor;
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        Shadow shadow = cardObj.GetComponent<Shadow>();
        shadow.effectColor = CardShadowColor;
        shadow.effectDistance = new Vector2(0f, -2f);

        Button btn = cardObj.GetComponent<Button>();
        btn.transition = Selectable.Transition.ColorTint;
        btn.targetGraphic = cardBg;
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(HandleBannerClicked);

        BuildAdBadgeChip(cardObj.transform, pillSprite, uiFont);
        BuildBannerTextLabels(cardObj.transform, uiFont);
        BuildInfoGlyph(cardObj.transform, circleSprite, uiFont);
    }

    private void BuildAdBadgeChip(Transform parent, Sprite pillSprite, TMP_FontAsset uiFont)
    {
        GameObject badgeObj = new GameObject("AdBadgePill", typeof(RectTransform), typeof(Image));
        badgeObj.transform.SetParent(parent, false);

        Image badgeImg = badgeObj.GetComponent<Image>();
        if (pillSprite != null)
        {
            badgeImg.sprite = pillSprite;
            badgeImg.type = Image.Type.Sliced;
            badgeImg.pixelsPerUnitMultiplier = Mathf.Clamp(256f / 36f, 0.5f, 32f);
        }
        badgeImg.color = AdTagBgColor;
        badgeImg.raycastTarget = false;

        RectTransform badgeRt = badgeObj.GetComponent<RectTransform>();
        badgeRt.anchorMin = new Vector2(0f, 0.5f);
        badgeRt.anchorMax = new Vector2(0f, 0.5f);
        badgeRt.pivot = new Vector2(0.5f, 0.5f);
        badgeRt.anchoredPosition = new Vector2(52f, 0f);
        badgeRt.sizeDelta = new Vector2(60f, 36f);

        GameObject txtObj = new GameObject("AdBadgeText", typeof(RectTransform));
        txtObj.transform.SetParent(badgeObj.transform, false);
        TextMeshProUGUI txt = txtObj.AddComponent<TextMeshProUGUI>();
        if (uiFont != null) txt.font = uiFont;
        txt.text = "AD";
        txt.fontSize = 19f;
        txt.fontStyle = FontStyles.Bold;
        txt.alignment = TextAlignmentOptions.Midline;
        txt.color = AdTagFgColor;
        txt.textWrappingMode = TextWrappingModes.NoWrap;
        txt.overflowMode = TextOverflowModes.Overflow;
        txt.raycastTarget = false;

        RectTransform txtRt = txt.rectTransform;
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = Vector2.zero;
        txtRt.offsetMax = Vector2.zero;
    }

    private void BuildBannerTextLabels(Transform parent, TMP_FontAsset uiFont)
    {
        GameObject titleObj = new GameObject("BannerTitleText", typeof(RectTransform));
        titleObj.transform.SetParent(parent, false);
        TextMeshProUGUI titleTmp = titleObj.AddComponent<TextMeshProUGUI>();
        if (uiFont != null) titleTmp.font = uiFont;
        titleTmp.text = "Banner Ad";
        titleTmp.fontSize = 23f;
        titleTmp.fontStyle = FontStyles.Bold;
        titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
        titleTmp.color = TitleColor;
        titleTmp.textWrappingMode = TextWrappingModes.NoWrap;
        titleTmp.overflowMode = TextOverflowModes.Ellipsis;
        titleTmp.raycastTarget = false;

        RectTransform titleRt = titleTmp.rectTransform;
        titleRt.anchorMin = new Vector2(0f, 0.5f);
        titleRt.anchorMax = new Vector2(1f, 0.5f);
        titleRt.pivot = new Vector2(0.5f, 0.5f);
        titleRt.offsetMin = new Vector2(100f, -2f);
        titleRt.offsetMax = new Vector2(-66f, 30f);

        GameObject subObj = new GameObject("BannerSubtitleText", typeof(RectTransform));
        subObj.transform.SetParent(parent, false);
        TextMeshProUGUI subTmp = subObj.AddComponent<TextMeshProUGUI>();
        if (uiFont != null) subTmp.font = uiFont;
        subTmp.text = "320x50 mobile ad unit";
        subTmp.fontSize = 17f;
        subTmp.fontStyle = FontStyles.Normal;
        subTmp.alignment = TextAlignmentOptions.MidlineLeft;
        subTmp.color = SubtitleColor;
        subTmp.textWrappingMode = TextWrappingModes.NoWrap;
        subTmp.overflowMode = TextOverflowModes.Ellipsis;
        subTmp.raycastTarget = false;

        RectTransform subRt = subTmp.rectTransform;
        subRt.anchorMin = new Vector2(0f, 0.5f);
        subRt.anchorMax = new Vector2(1f, 0.5f);
        subRt.pivot = new Vector2(0.5f, 0.5f);
        subRt.offsetMin = new Vector2(100f, -28f);
        subRt.offsetMax = new Vector2(-66f, 0f);
    }

    private void BuildInfoGlyph(Transform parent, Sprite circleSprite, TMP_FontAsset uiFont)
    {
        GameObject infoObj = new GameObject("AdInfoBadge", typeof(RectTransform), typeof(Image));
        infoObj.transform.SetParent(parent, false);
        Image infoImg = infoObj.GetComponent<Image>();
        if (circleSprite != null)
            infoImg.sprite = circleSprite;
        infoImg.color = InfoBadgeBgColor;
        infoImg.raycastTarget = false;

        RectTransform infoRt = infoObj.GetComponent<RectTransform>();
        infoRt.anchorMin = new Vector2(1f, 0.5f);
        infoRt.anchorMax = new Vector2(1f, 0.5f);
        infoRt.pivot = new Vector2(0.5f, 0.5f);
        infoRt.anchoredPosition = new Vector2(-34f, 0f);
        infoRt.sizeDelta = new Vector2(32f, 32f);

        GameObject glyphObj = new GameObject("InfoGlyphText", typeof(RectTransform));
        glyphObj.transform.SetParent(infoObj.transform, false);
        TextMeshProUGUI glyphTmp = glyphObj.AddComponent<TextMeshProUGUI>();
        if (uiFont != null) glyphTmp.font = uiFont;
        glyphTmp.text = "i";
        glyphTmp.fontSize = 17f;
        glyphTmp.fontStyle = FontStyles.Bold;
        glyphTmp.alignment = TextAlignmentOptions.Midline;
        glyphTmp.color = SubtitleColor;
        glyphTmp.textWrappingMode = TextWrappingModes.NoWrap;
        glyphTmp.overflowMode = TextOverflowModes.Overflow;
        glyphTmp.raycastTarget = false;

        RectTransform glyphRt = glyphTmp.rectTransform;
        glyphRt.anchorMin = Vector2.zero;
        glyphRt.anchorMax = Vector2.one;
        glyphRt.offsetMin = Vector2.zero;
        glyphRt.offsetMax = Vector2.zero;
    }

    private void OnDestroy()
    {
        if (adProvider is IAdMediationRevenueSource revSource)
            revSource.OnImpressionRevenue -= HandleProviderImpressionRevenue;

        if (adProvider != null)
        {
            adProvider.DestroyBanner();
            adProvider = null;
        }
    }
}
