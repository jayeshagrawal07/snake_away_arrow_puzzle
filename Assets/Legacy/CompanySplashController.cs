using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays a pure black (#000000) 2.0-second LYNOS company splash overlay on startup
/// using unscaled time before revealing Home Screen or first-launch Privacy Terms.
/// </summary>
public sealed class CompanySplashController : MonoBehaviour
{
    private const float FadeInDuration = 0.35f;
    private const float HoldEndDuration = 1.65f;
    private const float TotalDuration = 2.00f;

    private Canvas rootCanvas;
    private CanvasGroup rootCanvasGroup;
    private RectTransform logoRect;
    private CanvasGroup logoCanvasGroup;
    private Action onBeforeFadeOut;
    private Action onCompleted;

    private float elapsed;
    private bool firstFrameSkipped;
    private bool didTriggerReveal;
    private bool isFinished;
    private int lastScreenWidth = -1;

    public static CompanySplashController Show(
        Sprite fallbackSprite,
        TMP_FontAsset font,
        Action onBeforeFadeOut,
        Action onCompleted)
    {
        GameObject rootObj = new GameObject(
            "CompanySplashOverlay",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster),
            typeof(CanvasGroup),
            typeof(CompanySplashController));
        DontDestroyOnLoad(rootObj);

        CompanySplashController controller = rootObj.GetComponent<CompanySplashController>();
        controller.BuildAndStart(fallbackSprite, font, onBeforeFadeOut, onCompleted);
        return controller;
    }

    private void BuildAndStart(
        Sprite fallbackSprite,
        TMP_FontAsset font,
        Action beforeFadeOutCallback,
        Action completedCallback)
    {
        onBeforeFadeOut = beforeFadeOutCallback;
        onCompleted = completedCallback;

        rootCanvas = GetComponent<Canvas>();
        rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        rootCanvas.sortingOrder = 32000;

        CanvasScaler scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        rootCanvasGroup = GetComponent<CanvasGroup>();
        rootCanvasGroup.alpha = 1f;
        rootCanvasGroup.interactable = true;
        rootCanvasGroup.blocksRaycasts = true;

        GameObject backdropObj = new GameObject("BlackBackdrop", typeof(RectTransform), typeof(Image));
        backdropObj.transform.SetParent(transform, false);
        Image backdropImg = backdropObj.GetComponent<Image>();
        backdropImg.color = Color.black; // #000000
        backdropImg.raycastTarget = true;
        RectTransform backdropRt = backdropObj.GetComponent<RectTransform>();
        backdropRt.anchorMin = Vector2.zero;
        backdropRt.anchorMax = Vector2.one;
        backdropRt.offsetMin = Vector2.zero;
        backdropRt.offsetMax = Vector2.zero;

        GameObject logoObj = new GameObject("LynosLogoGroup", typeof(RectTransform), typeof(CanvasGroup));
        logoObj.transform.SetParent(transform, false);
        logoRect = logoObj.GetComponent<RectTransform>();
        logoRect.anchorMin = new Vector2(0.5f, 0.5f);
        logoRect.anchorMax = new Vector2(0.5f, 0.5f);
        logoRect.pivot = new Vector2(0.5f, 0.5f);
        logoRect.anchoredPosition = Vector2.zero;
        logoRect.localScale = Vector3.one * 0.95f;

        logoCanvasGroup = logoObj.GetComponent<CanvasGroup>();
        logoCanvasGroup.alpha = 0f;
        logoCanvasGroup.blocksRaycasts = false;

        Sprite lynosSprite = ResolveLynosLogoSprite(fallbackSprite);
        if (lynosSprite != null)
        {
            Image logoImg = logoObj.AddComponent<Image>();
            logoImg.sprite = lynosSprite;
            logoImg.color = Color.white;
            logoImg.preserveAspect = true;
            logoImg.raycastTarget = false;
        }
        else
        {
            TextMeshProUGUI wordmark = logoObj.AddComponent<TextMeshProUGUI>();
            if (font != null)
                wordmark.font = font;
            else if (TMP_Settings.defaultFontAsset != null)
                wordmark.font = TMP_Settings.defaultFontAsset;
            wordmark.text = "LYNOS";
            wordmark.fontSize = 112f;
            wordmark.fontStyle = FontStyles.Bold;
            wordmark.characterSpacing = 14f;
            wordmark.color = Color.white;
            wordmark.alignment = TextAlignmentOptions.Center;
            wordmark.textWrappingMode = TextWrappingModes.NoWrap;
            wordmark.overflowMode = TextOverflowModes.Overflow;
            wordmark.raycastTarget = false;
        }

        UpdateLogoSizing();
        elapsed = 0f;
        firstFrameSkipped = false;
        didTriggerReveal = false;
        isFinished = false;
    }

    private void Update()
    {
        if (isFinished)
            return;

        if (Screen.width != lastScreenWidth)
            UpdateLogoSizing();

        // Allow frame 0 to present pure black (#000000) before starting fade-in timer
        if (!firstFrameSkipped)
        {
            firstFrameSkipped = true;
            return;
        }

        elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);

        if (elapsed < FadeInDuration)
        {
            float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / FadeInDuration));
            if (logoCanvasGroup != null)
                logoCanvasGroup.alpha = u;
            if (logoRect != null)
                logoRect.localScale = Vector3.one * Mathf.Lerp(0.95f, 1.0f, u);
            return;
        }

        if (logoCanvasGroup != null && logoCanvasGroup.alpha < 1f)
            logoCanvasGroup.alpha = 1f;
        if (logoRect != null && logoRect.localScale != Vector3.one)
            logoRect.localScale = Vector3.one;

        if (elapsed < HoldEndDuration)
            return;

        if (!didTriggerReveal)
        {
            didTriggerReveal = true;
            onBeforeFadeOut?.Invoke();
        }

        if (elapsed < TotalDuration)
        {
            float fadeU = Mathf.Clamp01((elapsed - HoldEndDuration) / Mathf.Max(0.01f, TotalDuration - HoldEndDuration));
            if (rootCanvasGroup != null)
                rootCanvasGroup.alpha = 1f - Mathf.SmoothStep(0f, 1f, fadeU);
            return;
        }

        isFinished = true;
        if (rootCanvasGroup != null)
        {
            rootCanvasGroup.alpha = 0f;
            rootCanvasGroup.blocksRaycasts = false;
            rootCanvasGroup.interactable = false;
        }
        onCompleted?.Invoke();
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    private void UpdateLogoSizing()
    {
        if (logoRect == null)
            return;

        lastScreenWidth = Screen.width;
        float scaleFactor = rootCanvas != null && rootCanvas.scaleFactor > 0.0001f
            ? rootCanvas.scaleFactor
            : 1f;
        float canvasW = Screen.width > 0 ? (Screen.width / scaleFactor) : 1080f;
        float canvasH = Screen.height > 0 ? (Screen.height / scaleFactor) : 1920f;
        float targetSize = Mathf.Clamp(Mathf.Min(canvasW * 0.62f, canvasH * 0.56f), 420f, 760f);
        logoRect.sizeDelta = new Vector2(targetSize, targetSize);
    }

    private static Sprite ResolveLynosLogoSprite(Sprite fallbackSprite)
    {
        Sprite resSprite = Resources.Load<Sprite>("LynosLogo");
        if (resSprite != null)
            return resSprite;

        Texture2D tex = Resources.Load<Texture2D>("LynosLogo");
        if (tex != null)
        {
            return Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                100f);
        }

        return fallbackSprite;
    }
}
