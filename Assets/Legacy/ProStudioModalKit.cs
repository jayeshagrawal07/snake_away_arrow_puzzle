using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Floating top circular crest preset styles used by <see cref="ProStudioModalComponents"/>.
/// </summary>
public enum ProStudioCrestVariant
{
    None = 0,
    GoldMonochrome = 1,
    WhiteFullColor = 2,
    RoyalBlueFullColor = 3
}

/// <summary>
/// Standardized 3D / frosted capsule button variants shared across all popups.
/// </summary>
public enum ProStudioButtonVariant
{
    Gold3D = 0,
    Emerald3D = 1,
    White3D = 2,
    FrostedGlass = 3,
    DisabledSlate3D = 4
}

/// <summary>
/// Configuration for the protruding circular 3D crest overlapping top center of a modal card.
/// </summary>
public struct ProStudioCrestOptions
{
    public ProStudioCrestVariant variant;
    public Sprite iconSprite;
    public Color iconTint;
    public float iconSize;
    public bool interactiveButton;
    public Action onCrestClicked;
    public string cornerBadgeText;
    public Color cornerBadgeColor;

    public static ProStudioCrestOptions Gold(Sprite iconSprite, float iconSize = 80f)
    {
        return new ProStudioCrestOptions
        {
            variant = ProStudioCrestVariant.GoldMonochrome,
            iconSprite = iconSprite,
            iconTint = ProStudioModalTheme.DarkInkColor,
            iconSize = iconSize
        };
    }

    public static ProStudioCrestOptions White(Sprite iconSprite, Color? iconTint = null, float iconSize = 86f)
    {
        return new ProStudioCrestOptions
        {
            variant = ProStudioCrestVariant.WhiteFullColor,
            iconSprite = iconSprite,
            iconTint = iconTint ?? Color.white,
            iconSize = iconSize
        };
    }
}

/// <summary>
/// References to a standardized capsule CTA button so callers can dynamically swap labels or visual variants.
/// </summary>
public sealed class ProStudioCapsuleButtonRefs
{
    public GameObject rootObj;
    public Button button;
    public Image lipImage;
    public Image faceImage;
    public Image gradImage;
    public Image borderOutlineImage;
    public Image softShadowImage;
    public GameObject glossObj;
    public Image iconBadgeImage;
    public Image iconInnerGlowImage;
    public Image iconImage;
    public Image chevronImage;
    public TextMeshProUGUI labelText;
    public LayoutElement layoutElement;
    public RectTransform rowRect;
    public float buttonHeight;

    public void SetLabel(string text)
    {
        if (labelText != null)
            labelText.text = text ?? string.Empty;
        if (rowRect != null && rowRect.gameObject.activeInHierarchy)
            LayoutRebuilder.ForceRebuildLayoutImmediate(rowRect);
    }

    public void SetVariant(ProStudioButtonVariant variant, bool tintIconWithLabel = true)
    {
        bool isGlass = variant == ProStudioButtonVariant.FrostedGlass;

        Color lipCol;
        Sprite faceSprite;
        Color faceTint;
        Color labelCol;
        Color shadowCol;
        bool showGloss;

        switch (variant)
        {
            case ProStudioButtonVariant.Gold3D:
                lipCol = ProStudioModalTheme.GoldLipColor;
                faceSprite = ProStudioModalTheme.GoldButtonGradSprite;
                faceTint = Color.white;
                labelCol = ProStudioModalTheme.DarkInkColor;
                shadowCol = new Color(0.004f, 0.018f, 0.095f, 0.28f);
                showGloss = true;
                break;

            case ProStudioButtonVariant.Emerald3D:
                lipCol = ProStudioModalTheme.EmeraldLipColor;
                faceSprite = ProStudioModalTheme.EmeraldButtonGradSprite;
                faceTint = Color.white;
                labelCol = Color.white;
                shadowCol = new Color(0.004f, 0.018f, 0.095f, 0.28f);
                showGloss = true;
                break;

            case ProStudioButtonVariant.DisabledSlate3D:
                lipCol = ProStudioModalTheme.DisabledLipColor;
                faceSprite = ProStudioModalTheme.CapsuleSprite;
                faceTint = ProStudioModalTheme.DisabledFaceColor;
                labelCol = ProStudioModalTheme.DisabledInkColor;
                shadowCol = new Color(0.006f, 0.022f, 0.100f, 0.18f);
                showGloss = false;
                break;

            case ProStudioButtonVariant.FrostedGlass:
                lipCol = ProStudioModalTheme.FrostedBtnFillColor;
                faceSprite = ProStudioModalTheme.CapsuleSprite;
                faceTint = ProStudioModalTheme.FrostedBtnFillColor;
                labelCol = Color.white;
                shadowCol = Color.clear;
                showGloss = false;
                break;

            default: // White3D
                lipCol = ProStudioModalTheme.WhiteLipColor;
                faceSprite = ProStudioModalTheme.WhiteButtonGradSprite;
                faceTint = Color.white;
                labelCol = ProStudioModalTheme.RoyalBlueInkColor;
                shadowCol = new Color(0.004f, 0.018f, 0.095f, 0.22f);
                showGloss = true;
                break;
        }

        if (softShadowImage != null)
        {
            softShadowImage.enabled = !isGlass;
            softShadowImage.color = shadowCol;
        }

        if (lipImage != null)
            lipImage.color = lipCol;

        if (faceImage != null)
        {
            faceImage.enabled = !isGlass;
            faceImage.sprite = faceSprite;
            faceImage.color = faceTint;
            faceImage.rectTransform.offsetMin = isGlass ? Vector2.zero : new Vector2(0f, 6f);
        }

        if (gradImage != null)
            gradImage.enabled = false;

        if (borderOutlineImage != null)
        {
            borderOutlineImage.enabled = isGlass;
            borderOutlineImage.color = ProStudioModalTheme.FrostedBtnBorderColor;
        }

        if (glossObj != null)
            glossObj.SetActive(showGloss);

        if (labelText != null)
            labelText.color = labelCol;

        if (iconBadgeImage != null)
        {
            bool showGlow = variant == ProStudioButtonVariant.Gold3D || variant == ProStudioButtonVariant.DisabledSlate3D;
            iconBadgeImage.enabled = showGlow;
            iconBadgeImage.color = variant == ProStudioButtonVariant.DisabledSlate3D
                ? new Color(1f, 1f, 1f, 0.25f)
                : new Color(1f, 1f, 1f, 0.72f);
        }

        if (iconInnerGlowImage != null)
        {
            bool showInnerGlow = variant == ProStudioButtonVariant.Gold3D || variant == ProStudioButtonVariant.DisabledSlate3D;
            iconInnerGlowImage.enabled = showInnerGlow;
            iconInnerGlowImage.color = variant == ProStudioButtonVariant.DisabledSlate3D
                ? new Color(1f, 1f, 1f, 0.28f)
                : new Color(1f, 1f, 1f, 0.94f);
        }

        if (iconImage != null && tintIconWithLabel)
            iconImage.color = isGlass ? ProStudioModalTheme.SkyWhiteIconTint : labelCol;

        if (chevronImage != null)
            chevronImage.color = isGlass ? ProStudioModalTheme.SkyWhiteIconTint : labelCol;

        if (button != null)
            button.targetGraphic = isGlass ? lipImage : faceImage;
    }
}

/// <summary>
/// References to a reusable frosted glass preference switch row (used by Settings and adaptable anywhere).
/// </summary>
public sealed class ProStudioSwitchRowRefs
{
    public GameObject rootObj;
    public LayoutElement layoutElement;
    public RectTransform rowRect;
    public Image iconImage;
    public Image trackImage;
    public Image trackBorderImage;
    public RectTransform thumbRect;
    public Sprite onSprite;
    public Sprite offSprite;
    public float currentThumbX;
    public float targetThumbX;

    public void ApplyState(bool isOn, bool instant)
    {
        if (iconImage != null)
        {
            iconImage.sprite = isOn ? onSprite : offSprite;
            iconImage.color = isOn ? Color.white : new Color(0.878f, 0.949f, 0.996f, 0.72f);
        }

        if (trackImage != null)
        {
            trackImage.color = isOn
                ? new Color(0.133f, 0.773f, 0.369f, 1f) // #22C55E
                : new Color(0.075f, 0.196f, 0.478f, 0.90f); // #13327A
        }

        if (trackBorderImage != null)
        {
            trackBorderImage.color = isOn
                ? new Color(0.525f, 0.937f, 0.675f, 0.45f)
                : new Color(1f, 1f, 1f, 0.24f);
        }

        targetThumbX = isOn ? 28f : -28f;
        if (instant)
        {
            currentThumbX = targetThumbX;
            if (thumbRect != null)
                thumbRect.anchoredPosition = new Vector2(targetThumbX, 0f);
        }

        if (rowRect != null && rowRect.gameObject.activeInHierarchy)
            LayoutRebuilder.ForceRebuildLayoutImmediate(rowRect);
    }

    public void TickThumb(float dt)
    {
        if (thumbRect == null || Mathf.Abs(currentThumbX - targetThumbX) <= 0.1f)
            return;

        currentThumbX = Mathf.MoveTowards(currentThumbX, targetThumbX, dt * 420f);
        thumbRect.anchoredPosition = new Vector2(currentThumbX, 0f);
    }
}

/// <summary>
/// References to a reusable translucent frosted inner card inside a Royal Blue modal.
/// </summary>
public sealed class ProStudioFrostedCardRefs
{
    public GameObject rootObj;
    public RectTransform rectTransform;
    public LayoutElement layoutElement;
    public Image backgroundImage;
    public Image borderImage;
}

/// <summary>
/// Central palette, typography helper, and lazily cached SDF/vector sprite bank shared across all UI popups.
/// </summary>
public static class ProStudioModalTheme
{
    public const float EntranceDuration = 0.26f;
    public const float CardCornerRadius = 72f;
    public const float MinCardWidth = 520f;
    public const float MaxCardWidth = 800f;
    public const float CardWidthRatio = 0.77f;
    public const float HorizontalPadding = 52f;

    public static readonly Color BackdropDimColor = new Color(0.016f, 0.055f, 0.180f, 0.84f);      // #040E2E @ 84%
    public static readonly Color CardGradTopColor = new Color(0.133f, 0.635f, 1.000f);            // #22A2FF
    public static readonly Color CardGradMidColor = new Color(0.114f, 0.388f, 0.922f);            // #1D63EB
    public static readonly Color CardGradBotColor = new Color(0.078f, 0.247f, 0.722f);            // #143FB8
    public static readonly Color CardLipColor = new Color(0.055f, 0.173f, 0.545f);                // #0E2C8B
    public static readonly Color CardRimColor = new Color(0.882f, 0.949f, 1.000f, 0.18f);
    public static readonly Color CardShadowColor = new Color(0.002f, 0.010f, 0.055f, 0.42f);
    public static readonly Color SoftCardShadowColor = new Color(0.002f, 0.010f, 0.055f, 0.42f);
    public static readonly Color SoftControlShadowColor = new Color(0.004f, 0.018f, 0.095f, 0.26f);

    public static readonly Color FrostedCardFillColor = new Color(1f, 1f, 1f, 0.14f);
    public static readonly Color FrostedCardBorderColor = new Color(1f, 1f, 1f, 0.28f);
    public static readonly Color FrostedBtnFillColor = new Color(0.063f, 0.165f, 0.420f, 0.48f);  // #102A6B @ 48%
    public static readonly Color FrostedBtnBorderColor = new Color(1f, 1f, 1f, 0.26f);

    public static readonly Color DarkInkColor = new Color(0.059f, 0.106f, 0.208f);                // #0F1B35
    public static readonly Color RoyalBlueInkColor = new Color(0.114f, 0.306f, 0.847f);           // #1D4ED8
    public static readonly Color SkyWhiteBodyColor = new Color(0.878f, 0.949f, 0.996f, 0.94f);    // #E0F2FE @ 94%
    public static readonly Color SkyWhiteIconTint = new Color(0.878f, 0.949f, 0.996f);            // #E0F2FE
    public static readonly Color FooterLinkTint = new Color(0.878f, 0.949f, 0.996f, 0.92f);
    public static readonly Color AmberHighlightTextColor = new Color(0.992f, 0.878f, 0.278f);     // #FDE047
    public static readonly Color CoralAlertTintColor = new Color(0.957f, 0.247f, 0.369f);         // #F43F5E

    public static readonly Color GoldTopColor = new Color(1.000f, 0.894f, 0.369f);                // #FFE45E
    public static readonly Color GoldMidColor = new Color(1.000f, 0.722f, 0.110f);                // #FFB81C
    public static readonly Color GoldBotColor = new Color(0.949f, 0.569f, 0.000f);                // #F29100
    public static readonly Color GoldLipColor = new Color(0.769f, 0.431f, 0.000f);                // #C46E00
    public static readonly Color GoldCrestLipColor = new Color(0.722f, 0.420f, 0.016f);           // #B86B04

    public static readonly Color EmeraldTopColor = new Color(0.235f, 0.878f, 0.478f);             // #3CE07A
    public static readonly Color EmeraldMidColor = new Color(0.094f, 0.745f, 0.369f);             // #18BE5E
    public static readonly Color EmeraldBotColor = new Color(0.055f, 0.604f, 0.282f);             // #0E9A48
    public static readonly Color EmeraldLipColor = new Color(0.039f, 0.451f, 0.204f);             // #0A7334

    public static readonly Color WhiteTopColor = new Color(1.000f, 1.000f, 1.000f);
    public static readonly Color WhiteMidColor = new Color(0.973f, 0.984f, 1.000f);
    public static readonly Color WhiteBotColor = new Color(0.914f, 0.945f, 0.988f);
    public static readonly Color WhiteLipColor = new Color(0.718f, 0.824f, 0.973f);
    public static readonly Color WhiteCrestLipColor = new Color(0.514f, 0.690f, 0.973f);          // #83B0F8
    public static readonly Color DisabledFaceColor = new Color(0.796f, 0.835f, 0.882f);           // #CBD5E1
    public static readonly Color DisabledLipColor = new Color(0.580f, 0.639f, 0.722f);            // #94A3B8
    public static readonly Color DisabledInkColor = new Color(0.278f, 0.333f, 0.412f);            // #475569
    public static readonly Color LightHudShadowColor = new Color(0.059f, 0.118f, 0.251f, 0.11f);
    public static readonly Color LightHudBorderColor = new Color(0.847f, 0.878f, 0.918f, 0.96f);  // #D8E0EA

    private static Sprite cardGradSprite;
    private static Sprite cardBodyGradSprite;
    private static Sprite cardMaskSprite;
    private static Sprite cardRim72Sprite;
    private static Sprite frostedBoxRim32Sprite;
    private static Sprite hudSquareRim24Sprite;
    private static Sprite softRoundedShadowSprite;
    private static Sprite softCapsuleShadowSprite;
    private static Sprite softCircleShadowSprite;
    private static Sprite capsuleSprite;
    private static Sprite capsuleOutline54Sprite;
    private static Sprite capsuleOutline56Sprite;
    private static Sprite capsuleOutline68Sprite;
    private static Sprite capsuleOutline128Sprite;
    private static Sprite capsuleOutline132Sprite;
    private static Sprite hudCapsuleRim80Sprite;
    private static Sprite goldButtonGradSprite;
    private static Sprite emeraldButtonGradSprite;
    private static Sprite whiteButtonGradSprite;
    private static Sprite goldCrestCircleSprite;
    private static Sprite royalBlueCrestCircleSprite;
    private static Sprite whiteCrestCircleSprite;
    private static Sprite crestWhiteRingSprite;
    private static Sprite badgeWhiteRingSprite;
    private static Sprite glossOverlaySprite;
    private static Sprite shimmerSweepSprite;
    private static Sprite circleSprite;
    private static Sprite circleOutlineSprite;
    private static Sprite radialSoftGlowSprite;
    private static Sprite fourPointSparkleSprite;

    private static Sprite closeXSprite;
    private static Sprite playTriangleSprite;
    private static Sprite pauseBarsSprite;
    private static Sprite settingsGearSprite;
    private static Sprite slidersSprite;
    private static Sprite chevronDownSprite;
    private static Sprite chevronRightSprite;
    private static Sprite arrowRightSprite;
    private static Sprite arrowLeftSprite;
    private static Sprite homeHouseSprite;
    private static Sprite usersFriendsSprite;
    private static Sprite speakerOnSprite;
    private static Sprite speakerOffSprite;
    private static Sprite hapticsSprite;
    private static Sprite playCircleSprite;
    private static Sprite shieldCheckSprite;
    private static Sprite refreshCcwSprite;
    private static Sprite crispHeartSprite;
    private static Sprite filledStarSprite;
    private static Sprite starOutlineSprite;
    private static Sprite mailEnvelopeSprite;
    private static Sprite clockSprite;
    private static Sprite ticketSprite;
    private static Sprite infoGlyphSprite;
    private static Sprite royalCrownSprite;
    private static Sprite starCoinBadgeSprite;
    private static Sprite coinStackBadgeSprite;
    private static Sprite victorySunburstSprite;
    private static Sprite secondarySunburstSprite;
    private static Sprite challengeBackdropSunburstSprite;
    private static Sprite challengeInnerSunburstSprite;
    private static Sprite victoryStarLitSideSprite;
    private static Sprite victoryStarLitCenterSprite;
    private static Sprite victoryStarUnlitSprite;
    private static Sprite wavyStreamerSprite;
    private static Sprite ribbonRectSprite;

    public static Sprite CardGradientSprite => cardGradSprite != null
        ? cardGradSprite
        : (cardGradSprite = CreateVerticalThreeStopGradientSprite(16, 256, CardGradTopColor, CardGradMidColor, CardGradBotColor));

    public static Sprite CardBodyGradSprite => cardBodyGradSprite != null
        ? cardBodyGradSprite
        : (cardBodyGradSprite = CreateCardBodyGradRoundedSprite());

    public static Sprite CardMaskSprite => cardMaskSprite != null
        ? cardMaskSprite
        : (cardMaskSprite = CreateSdfRoundedCardSprite());

    public static Sprite CardRim72Sprite => cardRim72Sprite != null
        ? cardRim72Sprite
        : (cardRim72Sprite = CreateSdfRoundedCardOutlineSprite(CardCornerRadius, 3.0f, true));

    public static Sprite FrostedBoxRim32Sprite => frostedBoxRim32Sprite != null
        ? frostedBoxRim32Sprite
        : (frostedBoxRim32Sprite = CreateSdfRoundedCardOutlineSprite(32f, 2.4f, false));

    public static Sprite HudSquareRim24Sprite => hudSquareRim24Sprite != null
        ? hudSquareRim24Sprite
        : (hudSquareRim24Sprite = CreateSdfRoundedCardOutlineSprite(24f, 2.0f, false));

    public static Sprite CapsuleSprite => capsuleSprite != null
        ? capsuleSprite
        : (capsuleSprite = CreateSdfCapsuleSprite());

    public static Sprite HudCapsuleRim80Sprite => hudCapsuleRim80Sprite != null
        ? hudCapsuleRim80Sprite
        : (hudCapsuleRim80Sprite = CreateSdfCapsuleOutlineSprite(80f, 1.8f));

    public static Sprite CapsuleOutline54Sprite => capsuleOutline54Sprite != null
        ? capsuleOutline54Sprite
        : (capsuleOutline54Sprite = CreateSdfCapsuleOutlineSprite(54f, 2.4f));

    public static Sprite CapsuleOutline56Sprite => capsuleOutline56Sprite != null
        ? capsuleOutline56Sprite
        : (capsuleOutline56Sprite = CreateSdfCapsuleOutlineSprite(56f, 2.4f));

    public static Sprite CapsuleOutline68Sprite => capsuleOutline68Sprite != null
        ? capsuleOutline68Sprite
        : (capsuleOutline68Sprite = CreateSdfCapsuleOutlineSprite(68f, 2.2f));

    public static Sprite CapsuleOutline128Sprite => capsuleOutline128Sprite != null
        ? capsuleOutline128Sprite
        : (capsuleOutline128Sprite = CreateSdfCapsuleOutlineSprite(128f, 2.6f));

    public static Sprite CapsuleOutline132Sprite => capsuleOutline132Sprite != null
        ? capsuleOutline132Sprite
        : (capsuleOutline132Sprite = CreateSdfCapsuleOutlineSprite(132f, 2.8f));

    public static Sprite GoldButtonGradSprite => goldButtonGradSprite != null
        ? goldButtonGradSprite
        : (goldButtonGradSprite = CreateGradientCapsuleSprite(GoldTopColor, GoldMidColor, GoldBotColor));

    public static Sprite EmeraldButtonGradSprite => emeraldButtonGradSprite != null
        ? emeraldButtonGradSprite
        : (emeraldButtonGradSprite = CreateGradientCapsuleSprite(EmeraldTopColor, EmeraldMidColor, EmeraldBotColor));

    public static Sprite WhiteButtonGradSprite => whiteButtonGradSprite != null
        ? whiteButtonGradSprite
        : (whiteButtonGradSprite = CreateGradientCapsuleSprite(WhiteTopColor, WhiteMidColor, WhiteBotColor));

    public static Sprite GoldCrestCircleSprite => goldCrestCircleSprite != null
        ? goldCrestCircleSprite
        : (goldCrestCircleSprite = CreateCircleVerticalGradientSprite(512, GoldTopColor, GoldMidColor, GoldBotColor, 0.452f));

    public static Sprite RoyalBlueCrestCircleSprite => royalBlueCrestCircleSprite != null
        ? royalBlueCrestCircleSprite
        : (royalBlueCrestCircleSprite = CreateCircleVerticalGradientSprite(512, CardGradTopColor, CardGradMidColor, CardGradBotColor, 0.452f));

    public static Sprite WhiteCrestCircleSprite => whiteCrestCircleSprite != null
        ? whiteCrestCircleSprite
        : (whiteCrestCircleSprite = CreateCircleVerticalGradientSprite(512, WhiteTopColor, new Color(0.961f, 0.980f, 1.000f), new Color(0.863f, 0.914f, 0.996f), 0.452f));

    public static Sprite CrestWhiteRingSprite => crestWhiteRingSprite != null
        ? crestWhiteRingSprite
        : (crestWhiteRingSprite = CreateConcentricCircleRingSprite(512, 0.428f, 0.485f));

    public static Sprite BadgeWhiteRingSprite => badgeWhiteRingSprite != null
        ? badgeWhiteRingSprite
        : (badgeWhiteRingSprite = CreateConcentricCircleRingSprite(256, 0.395f, 0.485f));

    public static Sprite SoftRoundedShadowSprite => softRoundedShadowSprite != null
        ? softRoundedShadowSprite
        : (softRoundedShadowSprite = CreateSdfSoftRoundedShadowSprite());

    public static Sprite SoftCapsuleShadowSprite => softCapsuleShadowSprite != null
        ? softCapsuleShadowSprite
        : (softCapsuleShadowSprite = CreateSdfSoftCapsuleShadowSprite());

    public static Sprite SoftCircleShadowSprite => softCircleShadowSprite != null
        ? softCircleShadowSprite
        : (softCircleShadowSprite = CreateSdfSoftCircleShadowSprite(512));

    public static Sprite GlossOverlaySprite => glossOverlaySprite != null
        ? glossOverlaySprite
        : (glossOverlaySprite = CreatePillGlossOverlaySprite(128, 32));

    public static Sprite ShimmerSweepSprite => shimmerSweepSprite != null
        ? shimmerSweepSprite
        : (shimmerSweepSprite = CreateHorizontalShimmerSprite(128, 32));

    public static Sprite CircleSprite => circleSprite != null
        ? circleSprite
        : (circleSprite = CreateCircleSprite(512));

    public static Sprite CircleOutlineSprite => circleOutlineSprite != null
        ? circleOutlineSprite
        : (circleOutlineSprite = CreateCircleOutlineSprite(256, 0.91f));

    public static Sprite RadialSoftGlowSprite => radialSoftGlowSprite != null
        ? radialSoftGlowSprite
        : (radialSoftGlowSprite = CreateRadialSoftGlowSprite(512));

    public static Sprite FourPointSparkleSprite => fourPointSparkleSprite != null
        ? fourPointSparkleSprite
        : (fourPointSparkleSprite = CreateFourPointSparkleSprite(128));

    public static Sprite CloseXSprite => closeXSprite != null ? closeXSprite : (closeXSprite = CreateCloseXSprite(128));
    public static Sprite PlayTriangleSprite => playTriangleSprite != null ? playTriangleSprite : (playTriangleSprite = CreatePlayTriangleSprite(128));
    public static Sprite PauseBarsSprite => pauseBarsSprite != null ? pauseBarsSprite : (pauseBarsSprite = CreatePauseBarsSprite(128));
    public static Sprite SettingsGearSprite => settingsGearSprite != null ? settingsGearSprite : (settingsGearSprite = CreateSettingsGearSprite(256));
    public static Sprite SlidersSprite => slidersSprite != null ? slidersSprite : (slidersSprite = CreateSlidersHorizontalSprite(128));
    public static Sprite ChevronDownSprite => chevronDownSprite != null ? chevronDownSprite : (chevronDownSprite = CreateChevronDownSprite(128));
    public static Sprite ChevronRightSprite => chevronRightSprite != null ? chevronRightSprite : (chevronRightSprite = CreateChevronRightSprite(128));
    public static Sprite ArrowRightSprite => arrowRightSprite != null ? arrowRightSprite : (arrowRightSprite = CreateArrowRightSprite(128));
    public static Sprite ArrowLeftSprite => arrowLeftSprite != null ? arrowLeftSprite : (arrowLeftSprite = CreateArrowLeftSprite(128));
    public static Sprite HomeHouseSprite => homeHouseSprite != null ? homeHouseSprite : (homeHouseSprite = CreateHomeHouseSprite(128));
    public static Sprite UsersFriendsSprite => usersFriendsSprite != null ? usersFriendsSprite : (usersFriendsSprite = CreateUsersFriendsSprite(128));
    public static Sprite SpeakerOnSprite => speakerOnSprite != null ? speakerOnSprite : (speakerOnSprite = CreateSpeakerSprite(128, false));
    public static Sprite SpeakerOffSprite => speakerOffSprite != null ? speakerOffSprite : (speakerOffSprite = CreateSpeakerSprite(128, true));
    public static Sprite HapticsSprite => hapticsSprite != null ? hapticsSprite : (hapticsSprite = CreateHapticsVibrateSprite(128));
    public static Sprite PlayCircleSprite => playCircleSprite != null ? playCircleSprite : (playCircleSprite = CreatePlayCircleSprite(128));
    public static Sprite ShieldCheckSprite => shieldCheckSprite != null ? shieldCheckSprite : (shieldCheckSprite = CreateShieldCheckSprite(128));
    public static Sprite RefreshCcwSprite => refreshCcwSprite != null ? refreshCcwSprite : (refreshCcwSprite = CreateRefreshCounterClockwiseSprite(128));
    public static Sprite CrispHeartSprite => crispHeartSprite != null ? crispHeartSprite : (crispHeartSprite = CreateCrispHeartSprite(128));
    public static Sprite FilledStarSprite => filledStarSprite != null ? filledStarSprite : (filledStarSprite = CreateVictoryStarSprite(128, true, true));
    public static Sprite StarOutlineSprite => starOutlineSprite != null ? starOutlineSprite : (starOutlineSprite = CreateStarPolygonSprite(128));
    public static Sprite MailEnvelopeSprite => mailEnvelopeSprite != null ? mailEnvelopeSprite : (mailEnvelopeSprite = CreateMailEnvelopeSprite(128));
    public static Sprite ClockSprite => clockSprite != null ? clockSprite : (clockSprite = CreateClockGlyphSprite(128));
    public static Sprite TicketSprite => ticketSprite != null ? ticketSprite : (ticketSprite = CreateTicketGlyphSprite(128));
    public static Sprite InfoGlyphSprite => infoGlyphSprite != null ? infoGlyphSprite : (infoGlyphSprite = CreateInfoGlyphSprite(128));
    public static Sprite RoyalCrownSprite => royalCrownSprite != null ? royalCrownSprite : (royalCrownSprite = CreateRoyalCrownSprite(256));
    public static Sprite StarCoinBadgeSprite => starCoinBadgeSprite != null ? starCoinBadgeSprite : (starCoinBadgeSprite = CreateStarCoinBadgeSprite(128));
    public static Sprite CoinStackBadgeSprite => coinStackBadgeSprite != null ? coinStackBadgeSprite : (coinStackBadgeSprite = CreateCoinStackBadgeSprite(256));
    public static Sprite VictorySunburstSprite => victorySunburstSprite != null
        ? victorySunburstSprite
        : (victorySunburstSprite = CreateHighQualitySunburstSprite(1280, 18, 0.50f, 0.016f, 0.018f, 0.078f, 0.42f, 0.96f, 0.28f));

    public static Sprite SecondarySunburstSprite => secondarySunburstSprite != null
        ? secondarySunburstSprite
        : (secondarySunburstSprite = CreateHighQualitySunburstSprite(1024, 12, 0.44f, 0.030f, 0.015f, 0.085f, 0.38f, 0.96f, 0.24f));

    public static Sprite ChallengeBackdropSunburstSprite => challengeBackdropSunburstSprite != null
        ? challengeBackdropSunburstSprite
        : (challengeBackdropSunburstSprite = CreateHighQualitySunburstSprite(1024, 18, 0.50f, 0.018f, 0.008f, 0.045f, 0.40f, 0.74f, 0.65f));

    public static Sprite ChallengeInnerSunburstSprite => challengeInnerSunburstSprite != null
        ? challengeInnerSunburstSprite
        : (challengeInnerSunburstSprite = CreateHighQualitySunburstSprite(1024, 18, 0.50f, 0.018f, 0.040f, 0.110f, 0.46f, 0.84f, 0.72f));
    public static Sprite VictoryStarLitSideSprite => victoryStarLitSideSprite != null ? victoryStarLitSideSprite : (victoryStarLitSideSprite = CreateVictoryStarSprite(128, false, true));
    public static Sprite VictoryStarLitCenterSprite => victoryStarLitCenterSprite != null ? victoryStarLitCenterSprite : (victoryStarLitCenterSprite = CreateVictoryStarSprite(160, true, true));
    public static Sprite VictoryStarUnlitSprite => victoryStarUnlitSprite != null ? victoryStarUnlitSprite : (victoryStarUnlitSprite = CreateVictoryStarSprite(128, false, false));
    public static Sprite WavyStreamerSprite => wavyStreamerSprite != null ? wavyStreamerSprite : (wavyStreamerSprite = CreateWavyStreamerSprite(96, 36));
    public static Sprite RibbonRectSprite => ribbonRectSprite != null ? ribbonRectSprite : (ribbonRectSprite = CreateRibbonRectSprite(32, 32));

    public static Sprite GetCapsuleOutlineForHeight(float height)
    {
        if (height <= 55f) return CapsuleOutline54Sprite;
        if (height <= 62f) return CapsuleOutline56Sprite;
        if (height <= 90f) return CapsuleOutline68Sprite;
        return CapsuleOutline128Sprite;
    }

    public static void ApplyCapsuleSlice(Image img, Sprite capSprite, float targetHeight)
    {
        if (img == null || capSprite == null) return;
        img.sprite = capSprite;
        img.type = Image.Type.Sliced;
        img.preserveAspect = false;
        img.pixelsPerUnitMultiplier = Mathf.Clamp(256f / Mathf.Max(8f, targetHeight), 0.25f, 64f);
    }

    public static void ApplyCapsuleOutlineSlice(Image img, Sprite outlineSprite, float targetHeight)
    {
        if (img == null || outlineSprite == null) return;
        img.sprite = outlineSprite;
        img.type = Image.Type.Sliced;
        img.preserveAspect = false;
        img.pixelsPerUnitMultiplier = Mathf.Clamp(256f / Mathf.Max(8f, targetHeight), 0.25f, 64f);
    }

    public static void ApplyRoundedCornerSlice(Image img, Sprite roundedSprite, float targetCornerPx)
    {
        if (img == null || roundedSprite == null) return;
        img.sprite = roundedSprite;
        img.type = Image.Type.Sliced;
        img.preserveAspect = false;
        img.pixelsPerUnitMultiplier = Mathf.Clamp(44f / Mathf.Max(4f, targetCornerPx), 0.25f, 16f);
    }

    public static void ApplySoftRoundedShadowSlice(Image img, float targetCornerPx)
    {
        if (img == null) return;
        img.sprite = SoftRoundedShadowSprite;
        img.type = Image.Type.Sliced;
        img.preserveAspect = false;
        img.pixelsPerUnitMultiplier = Mathf.Clamp(72f / Mathf.Max(12f, targetCornerPx), 0.25f, 8f);
    }

    public static void ApplySoftCapsuleShadowSlice(Image img, float totalShadowHeightPx)
    {
        if (img == null) return;
        img.sprite = SoftCapsuleShadowSprite;
        img.type = Image.Type.Sliced;
        img.preserveAspect = false;
        img.pixelsPerUnitMultiplier = Mathf.Clamp(256f / Mathf.Max(32f, totalShadowHeightPx), 0.25f, 16f);
    }

    public static float SdfEdgeCoverage(float signedDist, float aaHalf)
    {
        float t = Mathf.Clamp01((signedDist + aaHalf) / Mathf.Max(0.0001f, aaHalf * 2f));
        return 1f - Mathf.SmoothStep(0f, 1f, t);
    }

    public static void ApplyTextStyle(
        TMP_Text tmp,
        TMP_FontAsset font,
        string content,
        float fontSize,
        FontStyles style,
        Color color,
        TextAlignmentOptions alignment)
    {
        if (tmp == null) return;
        if (font != null) tmp.font = font;
        else if (TMP_Settings.defaultFontAsset != null && tmp.font == null) tmp.font = TMP_Settings.defaultFontAsset;
        tmp.text = content ?? string.Empty;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
    }

    public static Texture2D CreateCrispTexture(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        return tex;
    }

    public static Sprite CreateVerticalTwoStopGradientSprite(int w, int h, Color topCol, Color bottomCol)
    {
        Texture2D t = CreateCrispTexture(w, h);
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

    public static Sprite CreateVerticalThreeStopGradientSprite(
        int w, int h, Color topCol, Color midCol, Color bottomCol)
    {
        Texture2D t = CreateCrispTexture(w, h);
        Color[] pixels = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = y / (float)Mathf.Max(1, h - 1);
            Color baseCol = v < 0.5f
                ? Color.Lerp(bottomCol, midCol, v * 2f)
                : Color.Lerp(midCol, topCol, (v - 0.5f) * 2f);
            for (int x = 0; x < w; x++)
            {
                float dither = ((((x * 73856093) ^ (y * 19349663)) & 255) / 255f - 0.5f) * (0.85f / 255f);
                pixels[y * w + x] = new Color(
                    Mathf.Clamp01(baseCol.r + dither),
                    Mathf.Clamp01(baseCol.g + dither),
                    Mathf.Clamp01(baseCol.b + dither),
                    baseCol.a);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    public static Sprite CreateHorizontalThreeStopGradientSprite(
        int w, int h, Color leftCol, Color midCol, Color rightCol)
    {
        Texture2D t = CreateCrispTexture(w, h);
        Color[] pixels = new Color[w * h];
        for (int x = 0; x < w; x++)
        {
            float u = x / (float)Mathf.Max(1, w - 1);
            Color c = u < 0.5f
                ? Color.Lerp(leftCol, midCol, u * 2f)
                : Color.Lerp(midCol, rightCol, (u - 0.5f) * 2f);
            for (int y = 0; y < h; y++)
                pixels[y * w + x] = c;
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    public static Sprite CreateDiagonalThreeStopGradientSprite(
        int w, int h, Color topLeftCol, Color midCol, Color bottomRightCol)
    {
        Texture2D t = CreateCrispTexture(w, h);
        Color[] pixels = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = 1f - y / (float)Mathf.Max(1, h - 1);
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)Mathf.Max(1, w - 1);
                float d = (u + v) * 0.5f;
                pixels[y * w + x] = d < 0.5f
                    ? Color.Lerp(topLeftCol, midCol, d * 2f)
                    : Color.Lerp(midCol, bottomRightCol, (d - 0.5f) * 2f);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    public static Sprite CreateDiagonalCircleGradientSprite(int size, Color topLeftCol, Color bottomRightCol)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        float half = (size - 1) * 0.5f;
        float r = size * 0.47f;
        for (int y = 0; y < size; y++)
        {
            float v = 1f - y / (float)Mathf.Max(1, size - 1);
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)Mathf.Max(1, size - 1);
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half));
                float a = Mathf.Clamp01(0.5f + (r - d));
                Color c = Color.Lerp(topLeftCol, bottomRightCol, (u + v) * 0.5f);
                c.a = a;
                pixels[y * size + x] = c;
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    public static Sprite CreatePillGlossOverlaySprite(int w, int h)
    {
        Texture2D t = CreateCrispTexture(w, h);
        Color[] pixels = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            float v = y / (float)Mathf.Max(1, h - 1);
            // Crisp subtle specular catchlight along the upper pill edge only
            float vertAlpha = Mathf.Pow(v, 2.3f) * 0.18f;
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)Mathf.Max(1, w - 1);
                float endFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Sin(u * Mathf.PI) * 3.2f));
                pixels[y * w + x] = new Color(1f, 1f, 1f, vertAlpha * endFade);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    public static Sprite CreateSdfSoftRoundedShadowSprite()
    {
        const int texSize = 512;
        const float innerRadius = 72f;
        const float boxHalf = 111.5f; // (511 * 0.5) - 144 -> leaves 64+8px blur & margin

        Texture2D t = CreateCrispTexture(texSize, texSize);
        Color[] pixels = new Color[texSize * texSize];
        float half = (texSize - 1) * 0.5f;
        for (int y = 0; y < texSize; y++)
        {
            int row = y * texSize;
            for (int x = 0; x < texSize; x++)
            {
                float px = Mathf.Abs(x - half) - boxHalf;
                float py = Mathf.Abs(y - half) - boxHalf;
                float outD = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
                float inD = Mathf.Min(Mathf.Max(px, py), 0f);
                float sdf = outD + inD - innerRadius;
                float norm = Mathf.Clamp01((sdf + 18f) / 80f);
                float smooth = Mathf.SmoothStep(0f, 1f, norm);
                float a = Mathf.Pow(1f - smooth, 2.5f);
                pixels[row + x] = new Color(1f, 1f, 1f, a);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        Vector4 border = new Vector4(144f, 144f, 144f, 144f);
        return Sprite.Create(t, new Rect(0, 0, texSize, texSize), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }

    public static Sprite CreateSdfSoftCapsuleShadowSprite()
    {
        const int texW = 512;
        const int texH = 256;
        const float innerRadius = 64f;
        const float boxHalfX = 127.5f; // 255.5 - 128 -> pure horizontal middle stretch

        Texture2D t = CreateCrispTexture(texW, texH);
        Color[] pixels = new Color[texW * texH];
        float halfX = (texW - 1) * 0.5f;
        float halfY = (texH - 1) * 0.5f;
        for (int y = 0; y < texH; y++)
        {
            int row = y * texW;
            for (int x = 0; x < texW; x++)
            {
                float px = Mathf.Abs(x - halfX) - boxHalfX;
                float py = Mathf.Abs(y - halfY);
                float outD = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + py * py);
                float sdf = outD - innerRadius;
                float norm = Mathf.Clamp01((sdf + 12f) / 68f);
                float smooth = Mathf.SmoothStep(0f, 1f, norm);
                float a = Mathf.Pow(1f - smooth, 2.5f);
                pixels[row + x] = new Color(1f, 1f, 1f, a);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        Vector4 border = new Vector4(128f, 0f, 128f, 0f);
        return Sprite.Create(t, new Rect(0, 0, texW, texH), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }

    public static Sprite CreateSdfSoftCircleShadowSprite(int size)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        float half = (size - 1) * 0.5f;
        const float innerNorm = 0.28f;
        const float outerNorm = 0.94f;
        for (int y = 0; y < size; y++)
        {
            int row = y * size;
            for (int x = 0; x < size; x++)
            {
                float nx = (x - half) / half;
                float ny = (y - half) / half;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float norm = Mathf.Clamp01((r - innerNorm) / (outerNorm - innerNorm));
                float smooth = Mathf.SmoothStep(0f, 1f, norm);
                float a = Mathf.Pow(1f - smooth, 2.5f);
                pixels[row + x] = new Color(1f, 1f, 1f, a);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    public static Sprite CreateHorizontalShimmerSprite(int w, int h)
    {
        Texture2D t = CreateCrispTexture(w, h);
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

    public static Sprite CreateSdfRoundedCardSprite()
    {
        const int texSize = 512;
        const float texScale = 2f;
        const float texRadius = 88f;
        Texture2D t = CreateCrispTexture(texSize, texSize);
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
                float a = SdfEdgeCoverage(sdf, 0.85f);
                pixels[rowOffset + x] = new Color(1f, 1f, 1f, a);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        Vector4 border = new Vector4(96f, 96f, 96f, 96f);
        return Sprite.Create(t, new Rect(0, 0, texSize, texSize), new Vector2(0.5f, 0.5f), 100f * texScale, 0, SpriteMeshType.FullRect, border);
    }

    public static Sprite CreateCardBodyGradRoundedSprite()
    {
        const int texW = 256;
        const int texH = 512;
        const float texScale = 2f;
        const float texRadius = 88f;
        Texture2D t = CreateCrispTexture(texW, texH);
        Color[] pixels = new Color[texW * texH];
        float halfX = (texW - 1) * 0.5f;
        float halfY = (texH - 1) * 0.5f;
        float boxHalfX = Mathf.Max(1f, halfX - texScale - texRadius);
        float boxHalfY = Mathf.Max(1f, halfY - texScale - texRadius);
        for (int y = 0; y < texH; y++)
        {
            float v = y / (float)(texH - 1);
            Color baseCol = v < 0.5f
                ? Color.Lerp(CardGradBotColor, CardGradMidColor, v * 2f)
                : Color.Lerp(CardGradMidColor, CardGradTopColor, (v - 0.5f) * 2f);
            int rowOffset = y * texW;
            for (int x = 0; x < texW; x++)
            {
                float px = Mathf.Abs(x - halfX) - boxHalfX;
                float py = Mathf.Abs(y - halfY) - boxHalfY;
                float outD = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
                float inD = Mathf.Min(Mathf.Max(px, py), 0f);
                float sdf = outD + inD - texRadius;
                float a = SdfEdgeCoverage(sdf, 0.85f);
                pixels[rowOffset + x] = new Color(baseCol.r, baseCol.g, baseCol.b, a);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        Vector4 border = new Vector4(96f, 96f, 96f, 96f);
        return Sprite.Create(t, new Rect(0, 0, texW, texH), new Vector2(0.5f, 0.5f), 100f * texScale, 0, SpriteMeshType.FullRect, border);
    }

    public static Sprite CreateSdfRoundedCardOutlineSprite(
        float targetCornerPx, float uiStrokePx, bool topWeightedRim = false)
    {
        const int texSize = 512;
        const float texScale = 2f;
        const float texRadius = 88f;
        float ppuMult = Mathf.Clamp(44f / Mathf.Max(4f, targetCornerPx), 0.25f, 16f);
        float texThickness = Mathf.Max(2.0f, uiStrokePx * texScale * ppuMult);

        Texture2D t = CreateCrispTexture(texSize, texSize);
        Color[] pixels = new Color[texSize * texSize];
        float half = (texSize - 1) * 0.5f;
        float boxHalf = Mathf.Max(1f, half - texScale - texRadius);
        for (int y = 0; y < texSize; y++)
        {
            float v = y / (float)(texSize - 1);
            float vertWeight = topWeightedRim ? Mathf.Lerp(0.45f, 1.0f, v) : 1.0f;
            int rowOffset = y * texSize;
            for (int x = 0; x < texSize; x++)
            {
                float px = Mathf.Abs(x - half) - boxHalf;
                float py = Mathf.Abs(y - half) - boxHalf;
                float outD = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
                float inD = Mathf.Min(Mathf.Max(px, py), 0f);
                float sdf = outD + inD - texRadius;
                float outer = SdfEdgeCoverage(sdf, 0.85f);
                float inner = 1f - SdfEdgeCoverage(sdf + texThickness, 0.85f);
                pixels[rowOffset + x] = new Color(1f, 1f, 1f, outer * inner * vertWeight);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        Vector4 border = new Vector4(96f, 96f, 96f, 96f);
        return Sprite.Create(t, new Rect(0, 0, texSize, texSize), new Vector2(0.5f, 0.5f), 100f * texScale, 0, SpriteMeshType.FullRect, border);
    }

    public static Sprite CreateSdfCapsuleSprite()
    {
        return CreateGradientCapsuleSprite(Color.white, Color.white, Color.white);
    }

    public static Sprite CreateGradientCapsuleSprite(Color topCol, Color midCol, Color bottomCol)
    {
        const int texSize = 512;
        const float texScale = 2f;
        const float texRadius = 246f;
        Texture2D t = CreateCrispTexture(texSize, texSize);
        Color[] pixels = new Color[texSize * texSize];
        float half = (texSize - 1) * 0.5f;
        float boxHalfW = Mathf.Max(1f, half - 1.5f * texScale - texRadius);
        for (int y = 0; y < texSize; y++)
        {
            float v = Mathf.Clamp01((y - (half - texRadius)) / (texRadius * 2f));
            Color baseCol = v < 0.5f
                ? Color.Lerp(bottomCol, midCol, v * 2f)
                : Color.Lerp(midCol, topCol, (v - 0.5f) * 2f);
            int rowOffset = y * texSize;
            for (int x = 0; x < texSize; x++)
            {
                float px = Mathf.Abs(x - half) - boxHalfW;
                float py = Mathf.Abs(y - half);
                float outD = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + py * py);
                float a = SdfEdgeCoverage(outD - texRadius, 0.85f);
                pixels[rowOffset + x] = new Color(baseCol.r, baseCol.g, baseCol.b, a);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        Vector4 border = new Vector4(252f, 0f, 252f, 0f);
        return Sprite.Create(t, new Rect(0, 0, texSize, texSize), new Vector2(0.5f, 0.5f), 100f * texScale, 0, SpriteMeshType.FullRect, border);
    }

    public static Sprite CreateSdfCapsuleOutlineSprite(float targetHeight, float uiStrokePx)
    {
        const int size = 512;
        const float texScale = 2f;
        float ppuMult = Mathf.Clamp(256f / Mathf.Max(8f, targetHeight), 0.25f, 64f);
        float texThickness = Mathf.Max(2.2f, uiStrokePx * texScale * ppuMult);

        Texture2D t = CreateCrispTexture(size, size);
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
                float outer = SdfEdgeCoverage(sdf, 0.85f);
                float inner = 1f - SdfEdgeCoverage(sdf + texThickness, 0.85f);
                pixels[rowOffset + x] = new Color(1f, 1f, 1f, outer * inner);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        Vector4 border = new Vector4(252f, 0f, 252f, 0f);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f * texScale, 0, SpriteMeshType.FullRect, border);
    }

    public static Sprite CreateCircleSprite(int size)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        float half = (size - 1) * 0.5f;
        float r = size * 0.485f;
        const float aa = 1.6f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half));
                float a = SdfEdgeCoverage(d - r, aa);
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    public static Sprite CreateCircleVerticalGradientSprite(
        int size, Color topCol, Color midCol, Color bottomCol, float radiusFraction = 0.485f)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        float half = (size - 1) * 0.5f;
        float r = size * radiusFraction;
        const float aa = 1.6f;
        for (int y = 0; y < size; y++)
        {
            float v = Mathf.Clamp01((y - (half - r)) / Mathf.Max(1f, r * 2f));
            Color baseCol = v < 0.5f
                ? Color.Lerp(bottomCol, midCol, v * 2f)
                : Color.Lerp(midCol, topCol, (v - 0.5f) * 2f);
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half));
                float a = SdfEdgeCoverage(d - r, aa);
                pixels[y * size + x] = new Color(baseCol.r, baseCol.g, baseCol.b, a);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    public static Sprite CreateConcentricCircleRingSprite(
        int size, float innerRadiusNorm, float outerRadiusNorm)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        float half = (size - 1) * 0.5f;
        float rInner = size * innerRadiusNorm;
        float rOuter = size * outerRadiusNorm;
        const float aa = 1.6f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half));
                float outer = SdfEdgeCoverage(d - rOuter, aa);
                float inner = 1f - SdfEdgeCoverage(d - rInner, aa);
                pixels[y * size + x] = new Color(1f, 1f, 1f, outer * inner);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    public static Sprite CreateCircleOutlineSprite(int size, float innerNorm)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.5f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                float outer = SdfEdgeCoverage(r - 0.96f, aa);
                float inner = 1f - SdfEdgeCoverage(r - innerNorm, aa);
                pixels[y * size + x] = new Color(1f, 1f, 1f, outer * inner);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    public static Sprite CreateConicSunburstSprite(
        int size, int rayCount, float innerR, float midR, float outerR, float midAlpha)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        float sectorRad = (Mathf.PI * 2f) / Mathf.Max(1, rayCount);
        float halfRayRad = sectorRad * 0.25f;
        float aaRad = 0.012f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x / (float)(size - 1)) * 2f - 1f;
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                if (r >= outerR)
                {
                    pixels[y * size + x] = Color.clear;
                    continue;
                }

                float angle = Mathf.Atan2(ny, nx);
                if (angle < 0f) angle += Mathf.PI * 2f;
                float inSector = Mathf.Repeat(angle, sectorRad);
                float distFromRay = Mathf.Min(inSector, sectorRad - inSector);
                float rayMask = Mathf.Clamp01(1f - Mathf.Max(0f, distFromRay - halfRayRad) / aaRad);

                float radialMask;
                if (r <= innerR)
                    radialMask = 1f;
                else if (r <= midR)
                    radialMask = Mathf.Lerp(1f, midAlpha, Mathf.SmoothStep(0f, 1f, (r - innerR) / Mathf.Max(0.001f, midR - innerR)));
                else
                    radialMask = Mathf.Lerp(midAlpha, 0f, Mathf.SmoothStep(0f, 1f, (r - midR) / Mathf.Max(0.001f, outerR - midR)));

                pixels[y * size + x] = new Color(1f, 1f, 1f, rayMask * radialMask);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    public static Sprite CreateRadialSoftGlowSprite(int size)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float maxR = size * 0.48f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float rNorm = Mathf.Clamp01(Vector2.Distance(new Vector2(x, y), center) / maxR);
                float falloff = Mathf.Exp(-3.4f * rNorm * rNorm) * (1f - Mathf.SmoothStep(0.70f, 1.0f, rNorm));
                float dither = ((((x * 73856093) ^ (y * 19349663)) & 255) / 255f - 0.5f) * (0.75f / 255f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(falloff + dither));
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateFourPointSparkleSprite(int size)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = Mathf.Abs((x / (float)(size - 1)) * 2f - 1f);
                float ny = Mathf.Abs((y / (float)(size - 1)) * 2f - 1f);
                float d = Mathf.Pow(nx, 0.58f) + Mathf.Pow(ny, 0.58f) - 0.92f;
                float a = SdfEdgeCoverage(d, aa);
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    public static Sprite CreateHighQualitySunburstSprite(
        int size,
        int rayCount,
        float dutyCycle,
        float edgeSoftnessRad,
        float innerFadeIn,
        float innerPeak,
        float midR,
        float outerR,
        float midAlpha)
    {
        int evenSize = Mathf.Max(128, (size / 2) * 2);
        int half = evenSize / 2;
        Texture2D t = new Texture2D(evenSize, evenSize, TextureFormat.RGBA32, true);
        t.filterMode = FilterMode.Bilinear;
        t.wrapMode = TextureWrapMode.Clamp;
        t.anisoLevel = 4;

        Color[] pixels = new Color[evenSize * evenSize];
        float sectorRad = (Mathf.PI * 2f) / Mathf.Max(2, rayCount);
        float halfRayRad = sectorRad * Mathf.Clamp(dutyCycle, 0.1f, 0.9f) * 0.5f;
        float invMaxMinusOne = 1f / (evenSize - 1);
        float safeOuter = Mathf.Clamp(outerR, 0.2f, 1.0f);
        float safeMid = Mathf.Clamp(midR, 0.08f, safeOuter - 0.05f);
        float safeInnerPeak = Mathf.Clamp(innerPeak, 0.01f, safeMid - 0.01f);
        float safeInnerIn = Mathf.Clamp(innerFadeIn, 0.0f, safeInnerPeak - 0.005f);

        // Compute top-right quadrant only and mirror to all 4 quadrants (valid for multiples of 4 or 18 rays aligned on 0 deg)
        for (int qy = 0; qy < half; qy++)
        {
            int yTop = half + qy;
            int yBot = half - 1 - qy;
            float ny = Mathf.Abs((yTop * invMaxMinusOne) * 2f - 1f);

            for (int qx = 0; qx < half; qx++)
            {
                int xRight = half + qx;
                int xLeft = half - 1 - qx;
                float nx = Mathf.Abs((xRight * invMaxMinusOne) * 2f - 1f);

                float r = Mathf.Sqrt(nx * nx + ny * ny);
                Color pxCol;
                if (r >= safeOuter)
                {
                    pxCol = Color.clear;
                }
                else
                {
                    float angle = Mathf.Atan2(ny, nx);
                    float inSector = Mathf.Repeat(angle, sectorRad);
                    float distFromRay = Mathf.Min(inSector, sectorRad - inSector);

                    float rTex = r * half;
                    float perpPx = (distFromRay - halfRayRad) * Mathf.Max(8f, rTex);
                    float featherHalfPx = Mathf.Max(3.2f, rTex * edgeSoftnessRad);
                    float rayMask = SdfEdgeCoverage(perpPx, featherHalfPx);

                    float radialMask;
                    if (r <= safeInnerIn)
                        radialMask = 0f;
                    else if (r <= safeInnerPeak)
                        radialMask = Mathf.SmoothStep(0f, 1f, (r - safeInnerIn) / Mathf.Max(0.001f, safeInnerPeak - safeInnerIn));
                    else if (r <= safeMid)
                        radialMask = Mathf.Lerp(1f, midAlpha, Mathf.SmoothStep(0f, 1f, (r - safeInnerPeak) / Mathf.Max(0.001f, safeMid - safeInnerPeak)));
                    else
                        radialMask = Mathf.Lerp(midAlpha, 0f, Mathf.SmoothStep(0f, 1f, (r - safeMid) / Mathf.Max(0.001f, safeOuter - safeMid)));

                    float dither = ((((xRight * 73856093) ^ (yTop * 19349663)) & 255) / 255f - 0.5f) * (0.65f / 255f);
                    float a = Mathf.Clamp01(rayMask * radialMask + dither);
                    pxCol = new Color(1f, 1f, 1f, a);
                }

                pixels[yTop * evenSize + xRight] = pxCol;
                pixels[yTop * evenSize + xLeft] = pxCol;
                pixels[yBot * evenSize + xRight] = pxCol;
                pixels[yBot * evenSize + xLeft] = pxCol;
            }
        }

        t.SetPixels(pixels);
        t.Apply(true);
        return Sprite.Create(t, new Rect(0, 0, evenSize, evenSize), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateWavyStreamerSprite(int w, int h)
    {
        Texture2D t = CreateCrispTexture(w, h);
        Color[] pixels = new Color[w * h];
        float aa = 2.4f / h;
        for (int y = 0; y < h; y++)
        {
            float ny = (y / (float)(h - 1)) * 2f - 1f;
            for (int x = 0; x < w; x++)
            {
                float nx = (x / (float)(w - 1)) * 2f - 1f;
                float u = x / (float)(w - 1);
                float waveCenter = Mathf.Sin(u * Mathf.PI * 2f - Mathf.PI * 0.5f) * 0.28f;
                float dy = Mathf.Abs(ny - waveCenter) - 0.36f;
                float dx = Mathf.Abs(nx) - 0.86f;
                float cap = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f))
                    + Mathf.Min(Mathf.Max(dx, dy), 0f);
                pixels[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((-cap) / aa));
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateRibbonRectSprite(int w, int h)
    {
        Texture2D t = CreateCrispTexture(w, h);
        Color[] pixels = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            float fadeY = (y == 0 || y == h - 1) ? 0f : ((y == 1 || y == h - 2) ? 0.65f : 1f);
            for (int x = 0; x < w; x++)
            {
                float fadeX = (x == 0 || x == w - 1) ? 0f : ((x == 1 || x == w - 2) ? 0.65f : 1f);
                pixels[y * w + x] = new Color(1f, 1f, 1f, Mathf.Min(fadeX, fadeY));
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateUsersFriendsSprite(int size)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x / (float)(size - 1)) * 2f - 1f, (y / (float)(size - 1)) * 2f - 1f);
                float head1 = Vector2.Distance(p, new Vector2(-0.18f, 0.34f)) - 0.28f;
                Vector2 sh1 = new Vector2((p.x + 0.18f) / 0.58f, (p.y + 0.42f) / 0.42f);
                float body1 = Mathf.Max((sh1.magnitude - 1.0f) * 0.45f, -0.62f - p.y);
                float user1 = Mathf.Min(head1, body1);

                float head2 = Vector2.Distance(p, new Vector2(0.42f, 0.24f)) - 0.22f;
                Vector2 sh2 = new Vector2((p.x - 0.42f) / 0.44f, (p.y + 0.42f) / 0.34f);
                float body2 = Mathf.Max((sh2.magnitude - 1.0f) * 0.38f, -0.62f - p.y);
                float user2 = Mathf.Min(head2, body2);

                float d = Mathf.Min(user1, user2);
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((-d) / aa));
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateCoinStackBadgeSprite(int size)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];

        Color stackDarkAmber = new Color(0.706f, 0.325f, 0.035f);
        Color stackMedAmber = new Color(0.851f, 0.467f, 0.024f);
        Color stackOrangeGold = new Color(0.961f, 0.620f, 0.043f);
        Color stackGold = new Color(0.980f, 0.800f, 0.082f);
        Color stackTopPale = new Color(0.996f, 0.941f, 0.541f);
        Color rimTop = new Color(1.000f, 0.953f, 0.631f);
        Color rimMid = new Color(0.980f, 0.800f, 0.082f);
        Color rimBot = new Color(0.851f, 0.467f, 0.024f);
        Color coreTop = new Color(0.984f, 0.749f, 0.141f);
        Color coreBot = new Color(0.918f, 0.345f, 0.047f);

        float[] stackYs = { 43f, 39f, 35f, 31f, 27f, 23f };
        Color[] stackCols = { stackDarkAmber, stackOrangeGold, stackMedAmber, stackGold, stackMedAmber, stackTopPale };

        Vector2[] starPoly = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float ang = -Mathf.PI * 0.5f + i * (Mathf.PI / 5f);
            float rad = (i % 2 == 0) ? 9.6f : 4.2f;
            starPoly[i] = new Vector2(42f + Mathf.Cos(ang) * rad, 28.5f + Mathf.Sin(ang) * rad);
        }

        float aa = 68f / size * 1.3f;
        for (int y = 0; y < size; y++)
        {
            float sy = (1f - y / (float)(size - 1)) * 58f;
            for (int x = 0; x < size; x++)
            {
                float sx = (x / (float)(size - 1)) * 68f;
                Vector2 p = new Vector2(sx, sy);
                Color outCol = Color.clear;

                for (int i = 0; i < stackYs.Length; i++)
                {
                    float ex = (sx - 22f) / 15f;
                    float ey = (sy - stackYs[i]) / 6.2f;
                    float eSdf = (Mathf.Sqrt(ex * ex + ey * ey) - 1.0f) * 8.0f;
                    float ea = Mathf.Clamp01((-eSdf) / aa);
                    if (ea > 0f)
                    {
                        Color sc = stackCols[i];
                        sc.a = ea;
                        float aOut = sc.a + outCol.a * (1f - sc.a);
                        if (aOut > 0f)
                        {
                            outCol = new Color(
                                (sc.r * sc.a + outCol.r * outCol.a * (1f - sc.a)) / aOut,
                                (sc.g * sc.a + outCol.g * outCol.a * (1f - sc.a)) / aOut,
                                (sc.b * sc.a + outCol.b * outCol.a * (1f - sc.a)) / aOut,
                                aOut);
                        }
                    }
                }

                float cDist = Vector2.Distance(p, new Vector2(42f, 28f));
                float outerCoinA = Mathf.Clamp01((20f - cDist) / aa);
                if (outerCoinA > 0f)
                {
                    float rimT = Mathf.Clamp01((sy - 8f) / 40f);
                    Color rimGrad = rimT < 0.55f
                        ? Color.Lerp(rimTop, rimMid, rimT / 0.55f)
                        : Color.Lerp(rimMid, rimBot, (rimT - 0.55f) / 0.45f);
                    Color coinCol = Color.Lerp(rimGrad, stackTopPale, Mathf.Clamp01((cDist - 18.0f) / aa));

                    float coreA = Mathf.Clamp01((14.0f - cDist) / aa);
                    if (coreA > 0f)
                        coinCol = Color.Lerp(coinCol, Color.Lerp(coreTop, coreBot, Mathf.Clamp01((sy - 14f) / 28f)), coreA);

                    float starA = Mathf.Clamp01((-SignedDistToPoly(p, starPoly)) / aa);
                    if (starA > 0f)
                        coinCol = Color.Lerp(coinCol, Color.white, starA);

                    float aOut = outerCoinA + outCol.a * (1f - outerCoinA);
                    if (aOut > 0f)
                    {
                        outCol = new Color(
                            (coinCol.r * outerCoinA + outCol.r * outCol.a * (1f - outerCoinA)) / aOut,
                            (coinCol.g * outerCoinA + outCol.g * outCol.a * (1f - outerCoinA)) / aOut,
                            (coinCol.b * outerCoinA + outCol.b * outCol.a * (1f - outerCoinA)) / aOut,
                            aOut);
                    }
                }
                pixels[y * size + x] = outCol;
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateStarCoinBadgeSprite(int size)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        Color topGold = new Color(0.996f, 0.941f, 0.541f);
        Color midGold = new Color(0.980f, 0.800f, 0.082f);
        Color botGold = new Color(0.851f, 0.467f, 0.024f);
        Color rimAmber = new Color(0.996f, 0.953f, 0.780f);

        Vector2[] starPoly = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float ang = Mathf.PI * 0.5f + i * (Mathf.PI / 5f);
            float rad = (i % 2 == 0) ? 0.50f : 0.22f;
            starPoly[i] = new Vector2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad - 0.02f);
        }

        float aa = 3.2f / size;
        for (int y = 0; y < size; y++)
        {
            float v = y / (float)(size - 1);
            Color grad = v < 0.5f
                ? Color.Lerp(botGold, midGold, v * 2f)
                : Color.Lerp(midGold, topGold, (v - 0.5f) * 2f);

            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x / (float)(size - 1)) * 2f - 1f, (y / (float)(size - 1)) * 2f - 1f);
                float r = p.magnitude;
                float outerA = Mathf.Clamp01((0.94f - r) / aa);
                if (outerA <= 0f)
                {
                    pixels[y * size + x] = Color.clear;
                    continue;
                }
                Color col = Color.Lerp(grad, rimAmber, Mathf.Clamp01((r - 0.80f) / aa));
                col = Color.Lerp(col, Color.white, Mathf.Clamp01((-SignedDistToPoly(p, starPoly)) / aa));
                col.a = outerA;
                pixels[y * size + x] = col;
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateRoyalCrownSprite(int size)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];

        Color goldTop = new Color(0.996f, 0.976f, 0.765f);
        Color goldMid = new Color(0.980f, 0.800f, 0.082f);
        Color goldBot = new Color(0.918f, 0.345f, 0.047f);
        Color outlineCream = new Color(0.996f, 0.988f, 0.910f);
        Color bandAmber = new Color(0.961f, 0.620f, 0.043f);
        Color rubyFill = new Color(0.957f, 0.247f, 0.369f);
        Color rubyRim = new Color(1.000f, 0.894f, 0.902f);

        Vector2[] crownPoly =
        {
            new Vector2(10f, 44f),
            new Vector2(7f, 21f),
            new Vector2(20f, 31f),
            new Vector2(32f, 13f),
            new Vector2(44f, 31f),
            new Vector2(57f, 21f),
            new Vector2(54f, 44f)
        };
        Vector2[] gemPoly =
        {
            new Vector2(32f, 25f),
            new Vector2(36f, 31.5f),
            new Vector2(32f, 38f),
            new Vector2(28f, 31.5f)
        };

        float aa = 64f / size * 1.35f;
        for (int y = 0; y < size; y++)
        {
            float sy = (1f - y / (float)(size - 1)) * 64f;
            for (int x = 0; x < size; x++)
            {
                float sx = (x / (float)(size - 1)) * 64f;
                Vector2 p = new Vector2(sx, sy);

                float bodySdf = SignedDistToPoly(p, crownPoly);
                float outlineSdf = bodySdf - 0.9f;
                float bandClampedX = Mathf.Clamp(sx, 13.25f, 50.75f);
                float bandSdf = Vector2.Distance(p, new Vector2(bandClampedX, 48.25f)) - 3.25f;

                float pearlL = Vector2.Distance(p, new Vector2(7f, 19f)) - 3.0f;
                float pearlC = Vector2.Distance(p, new Vector2(32f, 11f)) - 3.8f;
                float pearlR = Vector2.Distance(p, new Vector2(57f, 19f)) - 3.0f;
                float pearlSdf = Mathf.Min(pearlL, Mathf.Min(pearlC, pearlR));

                float unionSdf = Mathf.Min(outlineSdf, Mathf.Min(bandSdf, pearlSdf));
                float alpha = Mathf.Clamp01((-unionSdf) / aa);
                if (alpha <= 0f)
                {
                    pixels[y * size + x] = Color.clear;
                    continue;
                }

                Color col = outlineCream;
                if (bandSdf <= 0.1f && bandSdf <= bodySdf)
                    col = bandAmber;
                else if (pearlC <= 0.1f)
                    col = Color.white;
                else if (pearlL <= 0.1f || pearlR <= 0.1f)
                    col = new Color(0.996f, 0.941f, 0.541f);
                else if (bodySdf <= 0f)
                {
                    float gradT = Mathf.Clamp01((sy - 13f) / 31f);
                    col = gradT < 0.5f
                        ? Color.Lerp(goldTop, goldMid, gradT * 2f)
                        : Color.Lerp(goldMid, goldBot, (gradT - 0.5f) * 2f);

                    float gemSdf = SignedDistToPoly(p, gemPoly);
                    float gemOuterA = Mathf.Clamp01((0.75f - gemSdf) / aa);
                    if (gemOuterA > 0f)
                        col = Color.Lerp(col, Color.Lerp(rubyRim, rubyFill, Mathf.Clamp01((-gemSdf) / aa)), gemOuterA);
                }

                col.a = alpha;
                pixels[y * size + x] = col;
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateVictoryStarSprite(int size, bool isCenterBright, bool isLit)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];

        Color topCol = isLit
            ? (isCenterBright ? Color.white : new Color(0.996f, 0.976f, 0.765f))
            : new Color(0.55f, 0.72f, 0.95f);
        Color midCol = isLit
            ? (isCenterBright ? new Color(0.992f, 0.878f, 0.278f) : new Color(0.980f, 0.800f, 0.082f))
            : new Color(0.35f, 0.54f, 0.86f);
        Color botCol = isLit
            ? new Color(0.918f, 0.345f, 0.047f)
            : new Color(0.22f, 0.38f, 0.72f);

        Vector2[] verts = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float ang = Mathf.PI * 0.5f + i * (Mathf.PI / 5f);
            float rad = (i % 2 == 0) ? 0.78f : 0.37f;
            verts[i] = new Vector2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad - 0.04f);
        }

        float aa = 3.2f / size;
        for (int y = 0; y < size; y++)
        {
            float v = Mathf.Clamp01((y / (float)(size - 1) - 0.14f) / 0.74f);
            Color grad = v < 0.5f
                ? Color.Lerp(botCol, midCol, v * 2f)
                : Color.Lerp(midCol, topCol, (v - 0.5f) * 2f);

            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x / (float)(size - 1)) * 2f - 1f, (y / (float)(size - 1)) * 2f - 1f);
                float sdf = SignedDistToPoly(p, verts);
                float outerA = Mathf.Clamp01((0.085f - sdf) / aa);
                if (outerA <= 0f)
                {
                    pixels[y * size + x] = Color.clear;
                    continue;
                }
                Color col = Color.Lerp(Color.white, grad, Mathf.Clamp01((-sdf) / aa));
                col.a = outerA;
                pixels[y * size + x] = col;
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateStarPolygonSprite(int size)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        Vector2[] verts = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float ang = Mathf.PI * 0.5f + i * (Mathf.PI / 5f);
            float rad = (i % 2 == 0) ? 0.78f : 0.36f;
            verts[i] = new Vector2(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad - 0.04f);
        }

        float aa = 3.2f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x / (float)(size - 1)) * 2f - 1f, (y / (float)(size - 1)) * 2f - 1f);
                float sdf = SignedDistToPoly(p, verts);
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((-sdf) / aa));
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateCrispHeartSprite(int size)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float rawNx = (x / (float)(size - 1)) * 2f - 1f;
                float rawNy = (y / (float)(size - 1)) * 2f - 1f;
                float px = Mathf.Abs(rawNx) * 0.66f;
                float py = rawNy * 0.66f + 0.55f;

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

                float a = Mathf.Clamp01((-sd) / aa);
                float vGrad = Mathf.SmoothStep(-0.75f, 0.80f, rawNy);
                Color baseRed = Color.Lerp(new Color(0.882f, 0.114f, 0.282f), new Color(0.984f, 0.443f, 0.522f), vGrad);
                float hiDist = Vector2.Distance(new Vector2(rawNx, rawNy), new Vector2(-0.30f, 0.34f));
                float specular = Mathf.Clamp01((0.24f - hiDist) / 0.24f) * 0.25f;
                Color c = Color.Lerp(baseRed, Color.white, specular);
                c.a = a;
                pixels[y * size + x] = c;
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateShieldCheckSprite(int size)
    {
        Texture2D t = CreateCrispTexture(size, size);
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
                float d = Mathf.Max(shield, -Mathf.Min(c1, c2));
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((-d) / aa));
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateRefreshCounterClockwiseSprite(int size)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x / (float)(size - 1)) * 2f - 1f, (y / (float)(size - 1)) * 2f - 1f);
                float r = p.magnitude;
                float ang = Mathf.Atan2(p.y, p.x);
                bool inArc = !(ang > 1.72f && ang < 2.68f);
                float arcSdf = inArc ? (Mathf.Abs(r - 0.66f) - 0.125f) : 1f;
                Vector2 tip = new Vector2(Mathf.Cos(2.60f) * 0.66f, Mathf.Sin(2.60f) * 0.66f);
                float h1 = DistPointToSeg(p, tip, tip + new Vector2(0.36f, 0.20f)) - 0.105f;
                float h2 = DistPointToSeg(p, tip, tip + new Vector2(0.02f, 0.40f)) - 0.105f;
                float d = Mathf.Min(arcSdf, Mathf.Min(h1, h2));
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((-d) / aa));
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreatePlayCircleSprite(int size)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        Vector2[] tri =
        {
            new Vector2(-0.20f, 0.34f),
            new Vector2(0.38f, 0.00f),
            new Vector2(-0.20f, -0.34f)
        };
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x / (float)(size - 1)) * 2f - 1f, (y / (float)(size - 1)) * 2f - 1f);
                float disc = p.magnitude - 0.80f;
                float cut = SignedDistToPoly(p, tri) - 0.04f;
                float d = Mathf.Max(disc, -cut);
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((-d) / aa));
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreatePlayTriangleSprite(int size)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        Vector2[] tri =
        {
            new Vector2(-0.48f, 0.72f),
            new Vector2(0.74f, 0.00f),
            new Vector2(-0.48f, -0.72f)
        };
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x / (float)(size - 1)) * 2f - 1f, (y / (float)(size - 1)) * 2f - 1f);
                float d = SignedDistToPoly(p, tri) - 0.08f;
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((-d) / aa));
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreatePauseBarsSprite(int size)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x / (float)(size - 1)) * 2f - 1f, (y / (float)(size - 1)) * 2f - 1f);
                float leftBar = DistPointToSeg(p, new Vector2(-0.30f, -0.52f), new Vector2(-0.30f, 0.52f)) - 0.165f;
                float rightBar = DistPointToSeg(p, new Vector2(0.30f, -0.52f), new Vector2(0.30f, 0.52f)) - 0.165f;
                float d = Mathf.Min(leftBar, rightBar);
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((-d) / aa));
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateCloseXSprite(int size)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x / (float)(size - 1)) * 2f - 1f, (y / (float)(size - 1)) * 2f - 1f);
                float d1 = DistPointToSeg(p, new Vector2(-0.54f, -0.54f), new Vector2(0.54f, 0.54f)) - 0.125f;
                float d2 = DistPointToSeg(p, new Vector2(-0.54f, 0.54f), new Vector2(0.54f, -0.54f)) - 0.125f;
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((-Mathf.Min(d1, d2)) / aa));
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateArrowRightSprite(int size)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x / (float)(size - 1)) * 2f - 1f, (y / (float)(size - 1)) * 2f - 1f);
                float shaft = DistPointToSeg(p, new Vector2(-0.56f, 0f), new Vector2(0.50f, 0f)) - 0.105f;
                float h1 = DistPointToSeg(p, new Vector2(0.12f, 0.42f), new Vector2(0.54f, 0f)) - 0.105f;
                float h2 = DistPointToSeg(p, new Vector2(0.12f, -0.42f), new Vector2(0.54f, 0f)) - 0.105f;
                float d = Mathf.Min(shaft, Mathf.Min(h1, h2));
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((-d) / aa));
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateArrowLeftSprite(int size)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x / (float)(size - 1)) * 2f - 1f, (y / (float)(size - 1)) * 2f - 1f);
                float shaft = DistPointToSeg(p, new Vector2(-0.50f, 0f), new Vector2(0.56f, 0f)) - 0.105f;
                float h1 = DistPointToSeg(p, new Vector2(-0.12f, 0.42f), new Vector2(-0.54f, 0f)) - 0.105f;
                float h2 = DistPointToSeg(p, new Vector2(-0.12f, -0.42f), new Vector2(-0.54f, 0f)) - 0.105f;
                float d = Mathf.Min(shaft, Mathf.Min(h1, h2));
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((-d) / aa));
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateSlidersHorizontalSprite(int size)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x / (float)(size - 1)) * 2f - 1f, (y / (float)(size - 1)) * 2f - 1f);
                float bar1 = DistPointToSeg(p, new Vector2(-0.78f, 0.38f), new Vector2(0.78f, 0.38f)) - 0.095f;
                float knob1 = Vector2.Distance(p, new Vector2(0.28f, 0.38f)) - 0.225f;
                float bar2 = DistPointToSeg(p, new Vector2(-0.78f, -0.38f), new Vector2(0.78f, -0.38f)) - 0.095f;
                float knob2 = Vector2.Distance(p, new Vector2(-0.28f, -0.38f)) - 0.225f;
                float d = Mathf.Min(Mathf.Min(bar1, knob1), Mathf.Min(bar2, knob2));
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((-d) / aa));
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateChevronDownSprite(int size)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x / (float)(size - 1)) * 2f - 1f, (y / (float)(size - 1)) * 2f - 1f);
                float d1 = DistPointToSeg(p, new Vector2(-0.66f, 0.30f), new Vector2(0f, -0.38f)) - 0.145f;
                float d2 = DistPointToSeg(p, new Vector2(0.66f, 0.30f), new Vector2(0f, -0.38f)) - 0.145f;
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((-Mathf.Min(d1, d2)) / aa));
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateChevronRightSprite(int size)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x / (float)(size - 1)) * 2f - 1f, (y / (float)(size - 1)) * 2f - 1f);
                float d1 = DistPointToSeg(p, new Vector2(-0.24f, 0.62f), new Vector2(0.38f, 0f)) - 0.135f;
                float d2 = DistPointToSeg(p, new Vector2(-0.24f, -0.62f), new Vector2(0.38f, 0f)) - 0.135f;
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((-Mathf.Min(d1, d2)) / aa));
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateSpeakerSprite(int size, bool muted)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        Vector2[] conePoly =
        {
            new Vector2(-0.78f, 0.30f),
            new Vector2(-0.34f, 0.30f),
            new Vector2(0.16f, 0.72f),
            new Vector2(0.16f, -0.72f),
            new Vector2(-0.34f, -0.30f),
            new Vector2(-0.78f, -0.30f)
        };
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x / (float)(size - 1)) * 2f - 1f, (y / (float)(size - 1)) * 2f - 1f);
                float d = SignedDistToPoly(p, conePoly) - 0.055f;
                if (!muted)
                {
                    Vector2 wc = new Vector2(0.14f, 0f);
                    Vector2 dp = p - wc;
                    float ang = Mathf.Atan2(dp.y, dp.x);
                    if (Mathf.Abs(ang) < 0.88f)
                    {
                        float w1 = Mathf.Abs(dp.magnitude - 0.42f) - 0.085f;
                        float w2 = Mathf.Abs(dp.magnitude - 0.70f) - 0.085f;
                        d = Mathf.Min(d, Mathf.Min(w1, w2));
                    }
                }
                else
                {
                    float x1 = DistPointToSeg(p, new Vector2(0.30f, -0.30f), new Vector2(0.80f, 0.30f)) - 0.095f;
                    float x2 = DistPointToSeg(p, new Vector2(0.30f, 0.30f), new Vector2(0.80f, -0.30f)) - 0.095f;
                    d = Mathf.Min(d, Mathf.Min(x1, x2));
                }
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((-d) / aa));
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateHapticsVibrateSprite(int size)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x / (float)(size - 1)) * 2f - 1f, (y / (float)(size - 1)) * 2f - 1f);
                float bx = Mathf.Abs(p.x) - 0.28f;
                float by = Mathf.Abs(p.y) - 0.58f;
                float phone = Mathf.Sqrt(Mathf.Max(bx, 0f) * Mathf.Max(bx, 0f) + Mathf.Max(by, 0f) * Mathf.Max(by, 0f))
                    + Mathf.Min(Mathf.Max(bx, by), 0f) - 0.11f;
                float waveL1 = DistPointToSeg(p, new Vector2(-0.58f, -0.44f), new Vector2(-0.58f, 0.44f)) - 0.085f;
                float waveL2 = DistPointToSeg(p, new Vector2(-0.82f, -0.24f), new Vector2(-0.82f, 0.24f)) - 0.085f;
                float waveR1 = DistPointToSeg(p, new Vector2(0.58f, -0.44f), new Vector2(0.58f, 0.44f)) - 0.085f;
                float waveR2 = DistPointToSeg(p, new Vector2(0.82f, -0.24f), new Vector2(0.82f, 0.24f)) - 0.085f;
                float d = Mathf.Min(phone, Mathf.Min(Mathf.Min(waveL1, waveL2), Mathf.Min(waveR1, waveR2)));
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((-d) / aa));
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateSettingsGearSprite(int size)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        const float sector = Mathf.PI / 3f;
        Vector2[] toothPoly =
        {
            new Vector2(0.45f, -0.22f),
            new Vector2(0.80f, -0.135f),
            new Vector2(0.80f, 0.135f),
            new Vector2(0.45f, 0.22f)
        };
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x / (float)(size - 1)) * 2f - 1f, (y / (float)(size - 1)) * 2f - 1f);
                float r = p.magnitude;
                float ang = Mathf.Atan2(p.y, p.x);
                float dAng = Mathf.Repeat(ang + sector * 0.5f, sector) - sector * 0.5f;
                Vector2 fp = new Vector2(Mathf.Cos(dAng), Mathf.Abs(Mathf.Sin(dAng))) * r;
                float ring = r - 0.60f;
                float tooth = SignedDistToPoly(fp, toothPoly) - 0.045f;
                float outer = Mathf.Min(ring, tooth);
                float d = Mathf.Max(outer, 0.26f - r);
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((-d) / aa));
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateHomeHouseSprite(int size)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        Vector2[] housePoly =
        {
            new Vector2(0f, 0.84f),
            new Vector2(0.84f, 0.14f),
            new Vector2(0.64f, 0.14f),
            new Vector2(0.64f, -0.78f),
            new Vector2(0.20f, -0.78f),
            new Vector2(0.20f, -0.20f),
            new Vector2(-0.20f, -0.20f),
            new Vector2(-0.20f, -0.78f),
            new Vector2(-0.64f, -0.78f),
            new Vector2(-0.64f, 0.14f),
            new Vector2(-0.84f, 0.14f)
        };
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x / (float)(size - 1)) * 2f - 1f, (y / (float)(size - 1)) * 2f - 1f);
                float d = SignedDistToPoly(p, housePoly) - 0.045f;
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((-d) / aa));
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateMailEnvelopeSprite(int size)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x / (float)(size - 1)) * 2f - 1f, (y / (float)(size - 1)) * 2f - 1f);
                float bx = Mathf.Abs(p.x) - 0.68f;
                float by = Mathf.Abs(p.y) - 0.46f;
                float rectD = Mathf.Sqrt(Mathf.Max(bx, 0f) * Mathf.Max(bx, 0f) + Mathf.Max(by, 0f) * Mathf.Max(by, 0f))
                    + Mathf.Min(Mathf.Max(bx, by), 0f) - 0.10f;
                float flap1 = DistPointToSeg(p, new Vector2(-0.66f, 0.36f), new Vector2(0f, -0.08f)) - 0.075f;
                float flap2 = DistPointToSeg(p, new Vector2(0.66f, 0.36f), new Vector2(0f, -0.08f)) - 0.075f;
                float cut = Mathf.Min(flap1, flap2);
                float d = Mathf.Max(rectD, -cut);
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((-d) / aa));
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateClockGlyphSprite(int size)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x / (float)(size - 1)) * 2f - 1f, (y / (float)(size - 1)) * 2f - 1f);
                float ring = Mathf.Abs(p.magnitude - 0.68f) - 0.115f;
                float h1 = DistPointToSeg(p, Vector2.zero, new Vector2(0f, 0.40f)) - 0.10f;
                float h2 = DistPointToSeg(p, Vector2.zero, new Vector2(0.32f, -0.16f)) - 0.10f;
                float d = Mathf.Min(ring, Mathf.Min(h1, h2));
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((-d) / aa));
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateTicketGlyphSprite(int size)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x / (float)(size - 1)) * 2f - 1f, (y / (float)(size - 1)) * 2f - 1f);
                float bx = Mathf.Abs(p.x) - 0.70f;
                float by = Mathf.Abs(p.y) - 0.44f;
                float box = Mathf.Sqrt(Mathf.Max(bx, 0f) * Mathf.Max(bx, 0f) + Mathf.Max(by, 0f) * Mathf.Max(by, 0f))
                    + Mathf.Min(Mathf.Max(bx, by), 0f) - 0.10f;
                float nL = Vector2.Distance(p, new Vector2(-0.80f, 0f)) - 0.17f;
                float nR = Vector2.Distance(p, new Vector2(0.80f, 0f)) - 0.17f;
                float perf1 = Vector2.Distance(p, new Vector2(0.10f, 0.24f)) - 0.06f;
                float perf2 = Vector2.Distance(p, new Vector2(0.10f, 0f)) - 0.06f;
                float perf3 = Vector2.Distance(p, new Vector2(0.10f, -0.24f)) - 0.06f;
                float hole = Mathf.Min(Mathf.Min(nL, nR), Mathf.Min(perf1, Mathf.Min(perf2, perf3)));
                float d = Mathf.Max(box, -hole);
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((-d) / aa));
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    private static Sprite CreateInfoGlyphSprite(int size)
    {
        Texture2D t = CreateCrispTexture(size, size);
        Color[] pixels = new Color[size * size];
        float aa = 3.2f / size;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x / (float)(size - 1)) * 2f - 1f, (y / (float)(size - 1)) * 2f - 1f);
                float stem = DistPointToSeg(p, new Vector2(0f, -0.50f), new Vector2(0f, 0.06f)) - 0.145f;
                float dot = Vector2.Distance(p, new Vector2(0f, 0.44f)) - 0.145f;
                float d = Mathf.Min(stem, dot);
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((-d) / aa));
            }
        }
        t.SetPixels(pixels);
        t.Apply(false);
        return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    public static float DistPointToSeg(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        if (lenSq <= 0.000001f)
            return Vector2.Distance(p, a);
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
        return Vector2.Distance(p, a + ab * t);
    }

    public static float SignedDistToPoly(Vector2 p, Vector2[] poly)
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

/// <summary>
/// Reusable dialog controller handling responsive card width, auto-layout rebuild,
/// unscaled entrance pop-in, optional switch thumb ticks, and dynamic crest updates.
/// </summary>
public sealed class ProStudioModalDialogController : MonoBehaviour
{
    private struct WidthTarget
    {
        public LayoutElement element;
        public float paddingDelta;
    }

    private Canvas rootCanvas;
    private RectTransform wrapperRect;
    private CanvasGroup wrapperCanvasGroup;
    private RectTransform contentColumnRect;
    private RectTransform crestRect;
    private Image crestLipImage;
    private Image crestDiscImage;
    private Image crestIconImage;
    private Button crestButton;
    private GameObject cornerBadgeObj;
    private Image cornerBadgeCircleImage;
    private TextMeshProUGUI cornerBadgeText;
    private RectTransform safeCoinPillRect;
    private TextMeshProUGUI titleText;

    private float minDefaultHeight = 560f;
    private int lastLayoutW = -1;
    private int lastLayoutH = -1;
    private Rect lastSafeArea;
    private float entranceElapsed;
    private bool isAnimatingEntrance;

    private readonly List<WidthTarget> widthTargets = new List<WidthTarget>();
    private readonly List<RectTransform> rowRebuildTargets = new List<RectTransform>();
    private readonly List<ProStudioSwitchRowRefs> switchRows = new List<ProStudioSwitchRowRefs>();

    public GameObject RootObject => gameObject;
    public RectTransform WrapperRect => wrapperRect;
    public CanvasGroup WrapperCanvasGroup => wrapperCanvasGroup;
    public RectTransform ContentColumn => contentColumnRect;
    public RectTransform CrestRect => crestRect;
    public Button CrestButton => crestButton;
    public TextMeshProUGUI CornerBadgeText => cornerBadgeText;
    public TextMeshProUGUI TitleText
    {
        get => titleText;
        internal set => titleText = value;
    }

    internal void BindStructure(
        Canvas canvas,
        RectTransform wrapperRt,
        CanvasGroup wrapperCg,
        RectTransform contentColRt,
        RectTransform crestRt,
        Image crestLip,
        Image crestDisc,
        Image crestIcon,
        Button crestBtn,
        GameObject badgeObj,
        Image badgeCircleImg,
        TextMeshProUGUI badgeTmp,
        float defaultHeight)
    {
        rootCanvas = canvas;
        wrapperRect = wrapperRt;
        wrapperCanvasGroup = wrapperCg;
        contentColumnRect = contentColRt;
        crestRect = crestRt;
        crestLipImage = crestLip;
        crestDiscImage = crestDisc;
        crestIconImage = crestIcon;
        crestButton = crestBtn;
        cornerBadgeObj = badgeObj;
        cornerBadgeCircleImage = badgeCircleImg;
        cornerBadgeText = badgeTmp;
        minDefaultHeight = Mathf.Max(320f, defaultHeight);
    }

    internal void SetSafeCoinPill(RectTransform coinPillRt)
    {
        safeCoinPillRect = coinPillRt;
    }

    public void RegisterResponsiveWidth(LayoutElement element, float paddingDelta = 0f)
    {
        if (element == null) return;
        widthTargets.Add(new WidthTarget { element = element, paddingDelta = paddingDelta });
    }

    public void RegisterRowToRebuild(RectTransform rowRt)
    {
        if (rowRt != null)
            rowRebuildTargets.Add(rowRt);
    }

    public void RegisterSwitchRow(ProStudioSwitchRowRefs row)
    {
        if (row != null)
            switchRows.Add(row);
    }

    public void SetCrestVisual(
        Sprite iconSprite,
        Color iconTint,
        string cornerBadgeLabel = null,
        Color? cornerBadgeCol = null)
    {
        if (crestIconImage != null)
        {
            if (iconSprite != null)
                crestIconImage.sprite = iconSprite;
            crestIconImage.color = iconTint;
        }

        if (cornerBadgeObj != null)
        {
            bool hasBadge = !string.IsNullOrEmpty(cornerBadgeLabel);
            cornerBadgeObj.SetActive(hasBadge);
            if (hasBadge)
            {
                if (cornerBadgeText != null)
                    cornerBadgeText.text = cornerBadgeLabel;
                if (cornerBadgeCircleImage != null && cornerBadgeCol.HasValue)
                    cornerBadgeCircleImage.color = cornerBadgeCol.Value;
            }
        }
    }

    public void SetCrestDiscPalette(ProStudioCrestVariant variant)
    {
        if (crestLipImage != null)
        {
            crestLipImage.color = variant == ProStudioCrestVariant.GoldMonochrome
                ? ProStudioModalTheme.GoldCrestLipColor
                : (variant == ProStudioCrestVariant.RoyalBlueFullColor
                    ? ProStudioModalTheme.CardLipColor
                    : ProStudioModalTheme.WhiteCrestLipColor);
        }

        if (crestDiscImage != null)
        {
            if (variant == ProStudioCrestVariant.GoldMonochrome)
            {
                crestDiscImage.sprite = ProStudioModalTheme.GoldCrestCircleSprite;
                crestDiscImage.color = Color.white;
            }
            else if (variant == ProStudioCrestVariant.RoyalBlueFullColor)
            {
                crestDiscImage.sprite = ProStudioModalTheme.RoyalBlueCrestCircleSprite;
                crestDiscImage.color = Color.white;
            }
            else
            {
                crestDiscImage.sprite = ProStudioModalTheme.WhiteCrestCircleSprite;
                crestDiscImage.color = Color.white;
            }
        }
    }

    public void Open()
    {
        bool wasActive = gameObject.activeSelf;
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        if (wasActive)
            RefreshLayout(true);
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }

    public void RefreshLayout(bool force = true)
    {
        if (wrapperRect == null || contentColumnRect == null)
            return;

        Rect safe = Screen.safeArea;
        if (!force
            && lastLayoutW == Screen.width
            && lastLayoutH == Screen.height
            && lastSafeArea == safe)
            return;

        lastLayoutW = Screen.width;
        lastLayoutH = Screen.height;
        lastSafeArea = safe;

        float scaleFactor = rootCanvas != null && rootCanvas.scaleFactor > 0.0001f
            ? rootCanvas.scaleFactor
            : 1f;
        float canvasW = Screen.width > 0 ? (Screen.width / scaleFactor) : 1080f;

        if (safeCoinPillRect != null)
        {
            if (safe.width <= 0f || safe.height <= 0f)
                safe = new Rect(0f, 0f, Screen.width, Screen.height);
            float rightInset = (Screen.width - safe.xMax) / scaleFactor;
            float topInset = (Screen.height - safe.yMax) / scaleFactor;
            safeCoinPillRect.anchoredPosition = new Vector2(-(40f + rightInset), -(36f + topInset));
        }

        float cardWidth = Mathf.Clamp(
            canvasW * ProStudioModalTheme.CardWidthRatio,
            ProStudioModalTheme.MinCardWidth,
            ProStudioModalTheme.MaxCardWidth);
        float innerWidth = Mathf.Max(360f, cardWidth - ProStudioModalTheme.HorizontalPadding * 2f);

        for (int i = 0; i < widthTargets.Count; i++)
        {
            WidthTarget wt = widthTargets[i];
            if (wt.element != null)
                wt.element.preferredWidth = Mathf.Max(260f, innerWidth - wt.paddingDelta);
        }

        Canvas.ForceUpdateCanvases();
        for (int i = 0; i < rowRebuildTargets.Count; i++)
        {
            RectTransform rt = rowRebuildTargets[i];
            if (rt != null && rt.gameObject.activeInHierarchy)
                LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
        }

        wrapperRect.sizeDelta = new Vector2(cardWidth, wrapperRect.sizeDelta.y);
        LayoutRebuilder.ForceRebuildLayoutImmediate(contentColumnRect);
        LayoutRebuilder.ForceRebuildLayoutImmediate(contentColumnRect);

        float fittedH = Mathf.Max(minDefaultHeight, contentColumnRect.rect.height);
        wrapperRect.sizeDelta = new Vector2(cardWidth, fittedH);
        LayoutRebuilder.ForceRebuildLayoutImmediate(wrapperRect);
    }

    private void OnEnable()
    {
        if (wrapperRect == null || contentColumnRect == null)
            return;

        wrapperRect.localScale = Vector3.one;
        RefreshLayout(true);

        entranceElapsed = 0f;
        isAnimatingEntrance = true;
        if (wrapperCanvasGroup != null)
            wrapperCanvasGroup.alpha = 0f;
        wrapperRect.localScale = Vector3.one * 0.90f;
        wrapperRect.anchoredPosition = new Vector2(0f, -18f);
    }

    private void LateUpdate()
    {
        RefreshLayout(false);

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        if (dt <= 0f)
            return;

        if (isAnimatingEntrance && wrapperRect != null)
        {
            entranceElapsed += dt;
            float u = Mathf.Clamp01(entranceElapsed / ProStudioModalTheme.EntranceDuration);
            float eased = 1f - Mathf.Pow(1f - u, 3f);

            wrapperRect.localScale = Vector3.one * Mathf.Lerp(0.90f, 1.0f, eased);
            wrapperRect.anchoredPosition = new Vector2(0f, Mathf.Lerp(-18f, 0f, eased));
            if (wrapperCanvasGroup != null)
                wrapperCanvasGroup.alpha = Mathf.Clamp01(u / 0.65f);

            if (u >= 1f)
            {
                wrapperRect.localScale = Vector3.one;
                wrapperRect.anchoredPosition = Vector2.zero;
                if (wrapperCanvasGroup != null)
                    wrapperCanvasGroup.alpha = 1f;
                isAnimatingEntrance = false;
            }
        }

        for (int i = 0; i < switchRows.Count; i++)
            switchRows[i].TickThumb(dt);
    }
}

/// <summary>
/// Composable UI factory methods building standardized Royal Blue Pro Studio modal dialogs and child components.
/// </summary>
public static class ProStudioModalComponents
{
    public static ProStudioModalDialogController CreateDialog(
        Transform canvasTransform,
        string modalName,
        TMP_FontAsset font,
        ProStudioCrestOptions crestOptions,
        bool showCloseX,
        Action onCloseClicked,
        float defaultHeight = 560f,
        int topPadding = 118,
        int bottomPadding = 52)
    {
        Transform existing = canvasTransform.Find(modalName);
        if (existing != null)
            UnityEngine.Object.Destroy(existing.gameObject);

        // 1. Frosted Dark-Sapphire Backdrop (#0A1633 @ 62%)
        GameObject rootObj = new GameObject(modalName, typeof(RectTransform), typeof(Image));
        rootObj.SetActive(false);
        rootObj.transform.SetParent(canvasTransform, false);
        Image backdropImg = rootObj.GetComponent<Image>();
        backdropImg.color = ProStudioModalTheme.BackdropDimColor;
        backdropImg.raycastTarget = true;
        RectTransform rootRt = rootObj.GetComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        // 2. Card Wrapper (responsive width, smooth entrance scale/alpha target)
        GameObject wrapperObj = new GameObject(
            modalName + "CardWrapper", typeof(RectTransform), typeof(CanvasGroup));
        wrapperObj.transform.SetParent(rootObj.transform, false);
        RectTransform wrapperRt = wrapperObj.GetComponent<RectTransform>();
        wrapperRt.anchorMin = new Vector2(0.5f, 0.5f);
        wrapperRt.anchorMax = new Vector2(0.5f, 0.5f);
        wrapperRt.pivot = new Vector2(0.5f, 0.5f);
        wrapperRt.anchoredPosition = Vector2.zero;
        wrapperRt.sizeDelta = new Vector2(ProStudioModalTheme.MaxCardWidth, defaultHeight);
        CanvasGroup wrapperCg = wrapperObj.GetComponent<CanvasGroup>();
        wrapperCg.alpha = 1f;

        // Outer diffused Gaussian drop shadow (unclipped symmetric margin matching 72px corners)
        GameObject shadowObj = new GameObject("CardShadow", typeof(RectTransform), typeof(Image));
        shadowObj.transform.SetParent(wrapperObj.transform, false);
        Image shadowImg = shadowObj.GetComponent<Image>();
        ProStudioModalTheme.ApplySoftRoundedShadowSlice(shadowImg, ProStudioModalTheme.CardCornerRadius);
        shadowImg.color = ProStudioModalTheme.CardShadowColor;
        shadowImg.raycastTarget = false;
        RectTransform shadowRt = shadowObj.GetComponent<RectTransform>();
        shadowRt.anchorMin = Vector2.zero;
        shadowRt.anchorMax = Vector2.one;
        shadowRt.offsetMin = new Vector2(-64f, -78f);
        shadowRt.offsetMax = new Vector2(64f, 50f);

        // Sleek deep-blue 3D bottom lip (#0E2C8B)
        GameObject lipObj = new GameObject("CardBottomLip", typeof(RectTransform), typeof(Image));
        lipObj.transform.SetParent(wrapperObj.transform, false);
        Image lipImg = lipObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyRoundedCornerSlice(
            lipImg, ProStudioModalTheme.CardMaskSprite, ProStudioModalTheme.CardCornerRadius);
        lipImg.color = ProStudioModalTheme.CardLipColor;
        lipImg.raycastTarget = false;
        RectTransform lipRt = lipObj.GetComponent<RectTransform>();
        lipRt.anchorMin = Vector2.zero;
        lipRt.anchorMax = Vector2.one;
        lipRt.offsetMin = new Vector2(0f, -5f);
        lipRt.offsetMax = Vector2.zero;

        // 3. Smooth GPU-antialiased Royal Blue Card Body (zero 1-bit Mask stencil stair-stepping)
        GameObject cardBodyObj = new GameObject(
            "CardBody", typeof(RectTransform), typeof(Image));
        cardBodyObj.transform.SetParent(wrapperObj.transform, false);
        RectTransform cardBodyRt = cardBodyObj.GetComponent<RectTransform>();
        cardBodyRt.anchorMin = Vector2.zero;
        cardBodyRt.anchorMax = Vector2.one;
        cardBodyRt.offsetMin = Vector2.zero;
        cardBodyRt.offsetMax = Vector2.zero;
        Image cardBodyImg = cardBodyObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyRoundedCornerSlice(
            cardBodyImg, ProStudioModalTheme.CardBodyGradSprite, ProStudioModalTheme.CardCornerRadius);
        cardBodyImg.color = Color.white;
        cardBodyImg.raycastTarget = true;

        // Soft atmospheric radial studio light safely inset inside upper header (zero corner bleed)
        GameObject topGlowObj = new GameObject("TopAtmosphericGlow", typeof(RectTransform), typeof(Image));
        topGlowObj.transform.SetParent(cardBodyObj.transform, false);
        Image topGlowImg = topGlowObj.GetComponent<Image>();
        topGlowImg.sprite = ProStudioModalTheme.RadialSoftGlowSprite;
        topGlowImg.color = new Color(0.549f, 0.878f, 1.000f, 0.14f);
        topGlowImg.preserveAspect = false;
        topGlowImg.raycastTarget = false;
        RectTransform topGlowRt = topGlowObj.GetComponent<RectTransform>();
        topGlowRt.anchorMin = new Vector2(0.5f, 1f);
        topGlowRt.anchorMax = new Vector2(0.5f, 1f);
        topGlowRt.pivot = new Vector2(0.5f, 0.5f);
        topGlowRt.anchoredPosition = new Vector2(0f, -155f);
        topGlowRt.sizeDelta = new Vector2(520f, 280f);

        // Vertical Content Column
        GameObject colObj = new GameObject(
            "ContentColumn",
            typeof(RectTransform),
            typeof(VerticalLayoutGroup),
            typeof(ContentSizeFitter));
        colObj.transform.SetParent(cardBodyObj.transform, false);
        RectTransform colRt = colObj.GetComponent<RectTransform>();
        colRt.anchorMin = new Vector2(0f, 1f);
        colRt.anchorMax = new Vector2(1f, 1f);
        colRt.pivot = new Vector2(0.5f, 1f);
        colRt.anchoredPosition = Vector2.zero;
        colRt.sizeDelta = new Vector2(0f, defaultHeight);

        VerticalLayoutGroup colLayout = colObj.GetComponent<VerticalLayoutGroup>();
        int pad = Mathf.RoundToInt(ProStudioModalTheme.HorizontalPadding);
        int resolvedTopPad = crestOptions.variant == ProStudioCrestVariant.None ? 52 : Mathf.Max(topPadding, 120);
        int resolvedBotPad = Mathf.Min(bottomPadding, 40);
        colLayout.padding = new RectOffset(pad, pad, resolvedTopPad, resolvedBotPad);
        colLayout.spacing = 0f;
        colLayout.childAlignment = TextAnchor.UpperCenter;
        colLayout.childControlWidth = true;
        colLayout.childControlHeight = true;
        colLayout.childForceExpandWidth = false;
        colLayout.childForceExpandHeight = false;

        ContentSizeFitter colFitter = colObj.GetComponent<ContentSizeFitter>();
        colFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        colFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // 4. Optional Top-Right Circular Close ("X") Button
        if (showCloseX)
        {
            GameObject closeBtnObj = new GameObject(
                "CloseXButton", typeof(RectTransform), typeof(Button), typeof(Image));
            closeBtnObj.transform.SetParent(cardBodyObj.transform, false);
            Image closeBg = closeBtnObj.GetComponent<Image>();
            closeBg.sprite = ProStudioModalTheme.CircleSprite;
            closeBg.color = new Color(1f, 1f, 1f, 0.16f);
            closeBg.preserveAspect = true;
            RectTransform closeRt = closeBtnObj.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(1f, 1f);
            closeRt.anchorMax = new Vector2(1f, 1f);
            closeRt.pivot = new Vector2(1f, 1f);
            closeRt.anchoredPosition = new Vector2(-30f, -30f);
            closeRt.sizeDelta = new Vector2(66f, 66f);

            GameObject closeBorderObj = new GameObject("CloseBorder", typeof(RectTransform), typeof(Image));
            closeBorderObj.transform.SetParent(closeBtnObj.transform, false);
            Image closeBorderImg = closeBorderObj.GetComponent<Image>();
            closeBorderImg.sprite = ProStudioModalTheme.CircleOutlineSprite;
            closeBorderImg.color = new Color(1f, 1f, 1f, 0.24f);
            closeBorderImg.raycastTarget = false;
            RectTransform closeBorderRt = closeBorderObj.GetComponent<RectTransform>();
            closeBorderRt.anchorMin = Vector2.zero;
            closeBorderRt.anchorMax = Vector2.one;
            closeBorderRt.offsetMin = Vector2.zero;
            closeBorderRt.offsetMax = Vector2.zero;

            GameObject closeGlyphObj = new GameObject("CloseGlyph", typeof(RectTransform), typeof(Image));
            closeGlyphObj.transform.SetParent(closeBtnObj.transform, false);
            Image closeGlyphImg = closeGlyphObj.GetComponent<Image>();
            closeGlyphImg.sprite = ProStudioModalTheme.CloseXSprite;
            closeGlyphImg.color = Color.white;
            closeGlyphImg.preserveAspect = true;
            closeGlyphImg.raycastTarget = false;
            RectTransform closeGlyphRt = closeGlyphObj.GetComponent<RectTransform>();
            closeGlyphRt.anchorMin = new Vector2(0.5f, 0.5f);
            closeGlyphRt.anchorMax = new Vector2(0.5f, 0.5f);
            closeGlyphRt.pivot = new Vector2(0.5f, 0.5f);
            closeGlyphRt.sizeDelta = new Vector2(26f, 26f);

            closeBtnObj.GetComponent<Button>().onClick.AddListener(() => onCloseClicked?.Invoke());
        }

        // 5. Card Subtle White Inner Rim
        GameObject cardRimObj = new GameObject("CardRim", typeof(RectTransform), typeof(Image));
        cardRimObj.transform.SetParent(wrapperObj.transform, false);
        Image cardRimImg = cardRimObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyRoundedCornerSlice(
            cardRimImg, ProStudioModalTheme.CardRim72Sprite, ProStudioModalTheme.CardCornerRadius);
        cardRimImg.color = ProStudioModalTheme.CardRimColor;
        cardRimImg.raycastTarget = false;
        RectTransform cardRimRt = cardRimObj.GetComponent<RectTransform>();
        cardRimRt.anchorMin = Vector2.zero;
        cardRimRt.anchorMax = Vector2.one;
        cardRimRt.offsetMin = Vector2.zero;
        cardRimRt.offsetMax = Vector2.zero;

        // 6. Floating 3D Circular Top Crest (optional)
        RectTransform crestRt = null;
        Image crestLipImg = null;
        Image crestDiscImg = null;
        Image crestIconImg = null;
        Button crestBtn = null;
        GameObject badgeObj = null;
        Image badgeCircleImg = null;
        TextMeshProUGUI badgeTmp = null;

        if (crestOptions.variant != ProStudioCrestVariant.None)
        {
            GameObject crestObj = new GameObject("FloatingCrest", typeof(RectTransform));
            crestObj.transform.SetParent(wrapperObj.transform, false);
            crestRt = crestObj.GetComponent<RectTransform>();
            crestRt.anchorMin = new Vector2(0.5f, 1f);
            crestRt.anchorMax = new Vector2(0.5f, 1f);
            crestRt.pivot = new Vector2(0.5f, 0.5f);
            crestRt.anchoredPosition = Vector2.zero;
            crestRt.sizeDelta = new Vector2(176f, 176f);

            GameObject crestShadowObj = new GameObject("CrestShadow", typeof(RectTransform), typeof(Image));
            crestShadowObj.transform.SetParent(crestObj.transform, false);
            Image crestShadowImg = crestShadowObj.GetComponent<Image>();
            crestShadowImg.sprite = ProStudioModalTheme.SoftCircleShadowSprite;
            crestShadowImg.color = new Color(0.004f, 0.016f, 0.080f, 0.36f);
            crestShadowImg.raycastTarget = false;
            RectTransform crestShadowRt = crestShadowObj.GetComponent<RectTransform>();
            crestShadowRt.anchorMin = Vector2.zero;
            crestShadowRt.anchorMax = Vector2.one;
            crestShadowRt.offsetMin = new Vector2(-44f, -52f);
            crestShadowRt.offsetMax = new Vector2(44f, 36f);

            GameObject crestDiscObj = new GameObject("CrestInnerDisc", typeof(RectTransform), typeof(Image));
            crestDiscObj.transform.SetParent(crestObj.transform, false);
            crestDiscImg = crestDiscObj.GetComponent<Image>();
            crestDiscImg.preserveAspect = true;
            crestDiscImg.raycastTarget = crestOptions.interactiveButton;
            RectTransform crestDiscRt = crestDiscObj.GetComponent<RectTransform>();
            crestDiscRt.anchorMin = Vector2.zero;
            crestDiscRt.anchorMax = Vector2.one;
            crestDiscRt.offsetMin = Vector2.zero;
            crestDiscRt.offsetMax = Vector2.zero;

            GameObject crestWhiteFrameObj = new GameObject("CrestWhiteBorder", typeof(RectTransform), typeof(Image));
            crestWhiteFrameObj.transform.SetParent(crestObj.transform, false);
            Image crestFrameImg = crestWhiteFrameObj.GetComponent<Image>();
            crestFrameImg.sprite = ProStudioModalTheme.CrestWhiteRingSprite;
            crestFrameImg.color = Color.white;
            crestFrameImg.preserveAspect = true;
            crestFrameImg.raycastTarget = false;
            RectTransform crestFrameRt = crestWhiteFrameObj.GetComponent<RectTransform>();
            crestFrameRt.anchorMin = Vector2.zero;
            crestFrameRt.anchorMax = Vector2.one;
            crestFrameRt.offsetMin = Vector2.zero;
            crestFrameRt.offsetMax = Vector2.zero;

            GameObject crestGlyphObj = new GameObject("CrestGlyph", typeof(RectTransform), typeof(Image));
            crestGlyphObj.transform.SetParent(crestDiscObj.transform, false);
            crestIconImg = crestGlyphObj.GetComponent<Image>();
            crestIconImg.sprite = crestOptions.iconSprite;
            crestIconImg.color = crestOptions.iconTint;
            crestIconImg.preserveAspect = true;
            crestIconImg.raycastTarget = false;
            RectTransform crestGlyphRt = crestGlyphObj.GetComponent<RectTransform>();
            crestGlyphRt.anchorMin = new Vector2(0.5f, 0.5f);
            crestGlyphRt.anchorMax = new Vector2(0.5f, 0.5f);
            crestGlyphRt.pivot = new Vector2(0.5f, 0.5f);
            float glyphSize = crestOptions.iconSize > 0f ? crestOptions.iconSize : 80f;
            crestGlyphRt.sizeDelta = new Vector2(glyphSize, glyphSize);

            if (crestOptions.interactiveButton)
            {
                crestBtn = crestObj.AddComponent<Button>();
                crestBtn.targetGraphic = crestDiscImg;
                if (crestOptions.onCrestClicked != null)
                    crestBtn.onClick.AddListener(() => crestOptions.onCrestClicked?.Invoke());
            }

            // Corner circular badge (+1 / +30s / +5) with seamless concentric white ring
            badgeObj = new GameObject("CrestCornerBadge", typeof(RectTransform));
            badgeObj.transform.SetParent(crestObj.transform, false);
            RectTransform badgeRt = badgeObj.GetComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(1f, 1f);
            badgeRt.anchorMax = new Vector2(1f, 1f);
            badgeRt.pivot = new Vector2(0.5f, 0.5f);
            badgeRt.anchoredPosition = new Vector2(-16f, -16f);
            badgeRt.sizeDelta = new Vector2(68f, 68f);

            GameObject badgeShadowObj = new GameObject("BadgeSoftShadow", typeof(RectTransform), typeof(Image));
            badgeShadowObj.transform.SetParent(badgeObj.transform, false);
            Image badgeShImg = badgeShadowObj.GetComponent<Image>();
            badgeShImg.sprite = ProStudioModalTheme.SoftCircleShadowSprite;
            badgeShImg.color = new Color(0.004f, 0.016f, 0.080f, 0.34f);
            badgeShImg.raycastTarget = false;
            RectTransform badgeShRt = badgeShadowObj.GetComponent<RectTransform>();
            badgeShRt.anchorMin = Vector2.zero;
            badgeShRt.anchorMax = Vector2.one;
            badgeShRt.offsetMin = new Vector2(-18f, -22f);
            badgeShRt.offsetMax = new Vector2(18f, 14f);

            GameObject badgeFillObj = new GameObject("BadgeFill", typeof(RectTransform), typeof(Image));
            badgeFillObj.transform.SetParent(badgeObj.transform, false);
            badgeCircleImg = badgeFillObj.GetComponent<Image>();
            badgeCircleImg.sprite = ProStudioModalTheme.CircleSprite;
            badgeCircleImg.color = crestOptions.cornerBadgeColor.a > 0.01f
                ? crestOptions.cornerBadgeColor
                : ProStudioModalTheme.CardGradMidColor;
            badgeCircleImg.raycastTarget = false;
            RectTransform badgeFillRt = badgeFillObj.GetComponent<RectTransform>();
            badgeFillRt.anchorMin = Vector2.zero;
            badgeFillRt.anchorMax = Vector2.one;
            badgeFillRt.offsetMin = new Vector2(3f, 3f);
            badgeFillRt.offsetMax = new Vector2(-3f, -3f);

            GameObject badgeRingObj = new GameObject("BadgeWhiteRing", typeof(RectTransform), typeof(Image));
            badgeRingObj.transform.SetParent(badgeObj.transform, false);
            Image badgeRingImg = badgeRingObj.GetComponent<Image>();
            badgeRingImg.sprite = ProStudioModalTheme.BadgeWhiteRingSprite;
            badgeRingImg.color = Color.white;
            badgeRingImg.preserveAspect = true;
            badgeRingImg.raycastTarget = false;
            RectTransform badgeRingRt = badgeRingObj.GetComponent<RectTransform>();
            badgeRingRt.anchorMin = Vector2.zero;
            badgeRingRt.anchorMax = Vector2.one;
            badgeRingRt.offsetMin = Vector2.zero;
            badgeRingRt.offsetMax = Vector2.zero;

            GameObject badgeLblObj = new GameObject("BadgeText", typeof(RectTransform));
            badgeLblObj.transform.SetParent(badgeFillObj.transform, false);
            badgeTmp = badgeLblObj.AddComponent<TextMeshProUGUI>();
            ProStudioModalTheme.ApplyTextStyle(
                badgeTmp, font, crestOptions.cornerBadgeText ?? string.Empty,
                26f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            badgeTmp.enableAutoSizing = true;
            badgeTmp.fontSizeMin = 18f;
            badgeTmp.fontSizeMax = 28f;
            badgeTmp.textWrappingMode = TextWrappingModes.NoWrap;
            RectTransform badgeLblRt = badgeTmp.rectTransform;
            badgeLblRt.anchorMin = Vector2.zero;
            badgeLblRt.anchorMax = Vector2.one;
            badgeLblRt.offsetMin = new Vector2(4f, 0f);
            badgeLblRt.offsetMax = new Vector2(-4f, 0f);

            badgeObj.SetActive(!string.IsNullOrEmpty(crestOptions.cornerBadgeText));
        }

        ProStudioModalDialogController controller = rootObj.AddComponent<ProStudioModalDialogController>();
        controller.BindStructure(
            canvasTransform.GetComponentInParent<Canvas>(),
            wrapperRt,
            wrapperCg,
            colRt,
            crestRt,
            crestLipImg,
            crestDiscImg,
            crestIconImg,
            crestBtn,
            badgeObj,
            badgeCircleImg,
            badgeTmp,
            defaultHeight);

        if (crestOptions.variant != ProStudioCrestVariant.None)
            controller.SetCrestDiscPalette(crestOptions.variant);

        return controller;
    }

    public static RectTransform AddMicroBadge(
        ProStudioModalDialogController dialog,
        string text,
        TMP_FontAsset font,
        Color? textColor = null)
    {
        const float badgeH = 54f;
        GameObject pillObj = new GameObject(
            "MicroStatusPill",
            typeof(RectTransform),
            typeof(Image),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement));
        pillObj.transform.SetParent(dialog.ContentColumn, false);
        Image bgImg = pillObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyCapsuleSlice(bgImg, ProStudioModalTheme.CapsuleSprite, badgeH);
        bgImg.color = new Color(1f, 1f, 1f, 0.16f);
        bgImg.raycastTarget = false;

        GameObject borderObj = new GameObject(
            "MicroBadgeBorder", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        borderObj.transform.SetParent(pillObj.transform, false);
        Image borderImg = borderObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyCapsuleOutlineSlice(
            borderImg, ProStudioModalTheme.GetCapsuleOutlineForHeight(badgeH), badgeH);
        borderImg.color = new Color(1f, 1f, 1f, 0.34f);
        borderImg.raycastTarget = false;
        borderObj.GetComponent<LayoutElement>().ignoreLayout = true;
        RectTransform borderRt = borderObj.GetComponent<RectTransform>();
        borderRt.anchorMin = Vector2.zero;
        borderRt.anchorMax = Vector2.one;
        borderRt.offsetMin = Vector2.zero;
        borderRt.offsetMax = Vector2.zero;

        HorizontalLayoutGroup hlg = pillObj.GetComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(28, 28, 0, 0);
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        LayoutElement le = pillObj.GetComponent<LayoutElement>();
        le.preferredHeight = badgeH;

        GameObject txtObj = new GameObject("MicroBadgeLabel", typeof(RectTransform));
        txtObj.transform.SetParent(pillObj.transform, false);
        TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
        ProStudioModalTheme.ApplyTextStyle(
            tmp,
            font,
            text,
            25f,
            FontStyles.Bold,
            textColor ?? ProStudioModalTheme.AmberHighlightTextColor,
            TextAlignmentOptions.Center);
        tmp.characterSpacing = 2.8f;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;

        RectTransform rt = pillObj.GetComponent<RectTransform>();
        dialog.RegisterRowToRebuild(rt);
        return rt;
    }

    public static TextMeshProUGUI AddTitle(
        ProStudioModalDialogController dialog,
        string title,
        TMP_FontAsset font,
        float fontSize = 58f,
        float height = 76f)
    {
        GameObject titleObj = new GameObject(
            "ModalTitle", typeof(RectTransform), typeof(LayoutElement), typeof(Shadow));
        titleObj.transform.SetParent(dialog.ContentColumn, false);
        TextMeshProUGUI titleTmp = titleObj.AddComponent<TextMeshProUGUI>();
        ProStudioModalTheme.ApplyTextStyle(
            titleTmp, font, title, fontSize, FontStyles.Bold,
            Color.white, TextAlignmentOptions.Center);
        titleTmp.textWrappingMode = TextWrappingModes.Normal;
        titleTmp.enableAutoSizing = true;
        titleTmp.fontSizeMin = 32f;
        titleTmp.fontSizeMax = fontSize;

        Shadow titleSh = titleObj.GetComponent<Shadow>();
        titleSh.effectColor = new Color(0.015f, 0.045f, 0.145f, 0.22f);
        titleSh.effectDistance = new Vector2(0f, -3f);

        LayoutElement titleLe = titleObj.GetComponent<LayoutElement>();
        titleLe.preferredWidth = 696f;
        titleLe.preferredHeight = height;

        dialog.RegisterResponsiveWidth(titleLe, 0f);
        dialog.TitleText = titleTmp;
        return titleTmp;
    }

    public static TextMeshProUGUI AddBodyText(
        ProStudioModalDialogController dialog,
        string text,
        TMP_FontAsset font,
        float fontSize = 30f,
        Color? color = null,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center,
        Transform customParent = null,
        float widthDelta = 24f)
    {
        Transform parent = customParent != null ? customParent : dialog.ContentColumn;
        GameObject bodyObj = new GameObject("BodyText", typeof(RectTransform), typeof(LayoutElement));
        bodyObj.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = bodyObj.AddComponent<TextMeshProUGUI>();
        ProStudioModalTheme.ApplyTextStyle(
            tmp,
            font,
            text,
            fontSize,
            FontStyles.Normal,
            color ?? ProStudioModalTheme.SkyWhiteBodyColor,
            alignment);
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.lineSpacing = 8f;

        LayoutElement le = bodyObj.GetComponent<LayoutElement>();
        le.preferredWidth = 672f;
        if (customParent == null)
            dialog.RegisterResponsiveWidth(le, widthDelta);
        return tmp;
    }

    public static LayoutElement AddSpacer(Transform parent, float height)
    {
        GameObject spacer = new GameObject("Spacer", typeof(RectTransform), typeof(LayoutElement));
        spacer.transform.SetParent(parent, false);
        LayoutElement le = spacer.GetComponent<LayoutElement>();
        le.preferredHeight = height;
        le.minHeight = height;
        return le;
    }

    public static ProStudioCapsuleButtonRefs AddCapsuleButton(
        ProStudioModalDialogController dialog,
        string name,
        ProStudioButtonVariant variant,
        string label,
        TMP_FontAsset font,
        Sprite iconSprite = null,
        float iconSize = 40f,
        float fontSize = 40f,
        float btnHeight = 128f,
        Action onClick = null,
        bool tintIconWithLabel = true,
        Sprite trailingChevronSprite = null,
        float chevronSize = 32f,
        Transform customParent = null)
    {
        Transform parent = customParent != null ? customParent : dialog.ContentColumn;
        float btnW = 696f;

        GameObject btnObj = new GameObject(
            name,
            typeof(RectTransform),
            typeof(Button),
            typeof(Image),
            typeof(LayoutElement));
        btnObj.transform.SetParent(parent, false);

        Image hitImg = btnObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyCapsuleSlice(hitImg, ProStudioModalTheme.CapsuleSprite, btnHeight);
        hitImg.color = Color.clear;
        hitImg.raycastTarget = true;

        LayoutElement le = btnObj.GetComponent<LayoutElement>();
        le.preferredWidth = btnW;
        le.preferredHeight = btnHeight;
        if (customParent == null && dialog != null)
            dialog.RegisterResponsiveWidth(le, 0f);

        // Diffused unclipped Gaussian soft shadow behind button
        float shadowPad = btnHeight * 0.5f;
        GameObject softShObj = new GameObject(
            "ButtonSoftShadow", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        softShObj.transform.SetParent(btnObj.transform, false);
        Image softShImg = softShObj.GetComponent<Image>();
        ProStudioModalTheme.ApplySoftCapsuleShadowSlice(softShImg, btnHeight * 2.0f);
        softShImg.raycastTarget = false;
        softShObj.GetComponent<LayoutElement>().ignoreLayout = true;
        RectTransform softShRt = softShObj.GetComponent<RectTransform>();
        softShRt.anchorMin = Vector2.zero;
        softShRt.anchorMax = Vector2.one;
        softShRt.offsetMin = new Vector2(-shadowPad, -shadowPad - 8f);
        softShRt.offsetMax = new Vector2(shadowPad, shadowPad - 8f);

        // Tactile 3D capsule lip
        GameObject lipObj = new GameObject(
            "ButtonLip", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        lipObj.transform.SetParent(btnObj.transform, false);
        Image lipImg = lipObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyCapsuleSlice(lipImg, ProStudioModalTheme.CapsuleSprite, btnHeight);
        lipImg.raycastTarget = false;
        lipObj.GetComponent<LayoutElement>().ignoreLayout = true;
        RectTransform lipRt = lipObj.GetComponent<RectTransform>();
        lipRt.anchorMin = Vector2.zero;
        lipRt.anchorMax = Vector2.one;
        lipRt.offsetMin = Vector2.zero;
        lipRt.offsetMax = Vector2.zero;

        // Optional frosted glass outline border
        GameObject borderObj = new GameObject(
            "GlassBorder", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        borderObj.transform.SetParent(btnObj.transform, false);
        Image borderImg = borderObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyCapsuleOutlineSlice(
            borderImg, ProStudioModalTheme.GetCapsuleOutlineForHeight(btnHeight), btnHeight);
        borderImg.raycastTarget = false;
        borderObj.GetComponent<LayoutElement>().ignoreLayout = true;
        RectTransform borderRt = borderObj.GetComponent<RectTransform>();
        borderRt.anchorMin = Vector2.zero;
        borderRt.anchorMax = Vector2.one;
        borderRt.offsetMin = Vector2.zero;
        borderRt.offsetMax = Vector2.zero;

        // Top 3D capsule face (GPU-antialiased baked gradient, zero Mask stencil aliasing)
        GameObject faceObj = new GameObject(
            "ButtonFace", typeof(RectTransform), typeof(Image));
        faceObj.transform.SetParent(btnObj.transform, false);
        Image faceImg = faceObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyCapsuleSlice(
            faceImg, ProStudioModalTheme.CapsuleSprite, Mathf.Max(40f, btnHeight - 6f));
        faceImg.raycastTarget = false;
        RectTransform faceRt = faceObj.GetComponent<RectTransform>();
        faceRt.anchorMin = Vector2.zero;
        faceRt.anchorMax = Vector2.one;
        faceRt.offsetMin = new Vector2(0f, 6f);
        faceRt.offsetMax = Vector2.zero;

        Image gradImg = null;

        GameObject glossObj = new GameObject("TopSpecularGloss", typeof(RectTransform), typeof(Image));
        glossObj.transform.SetParent(faceObj.transform, false);
        Image glossImg = glossObj.GetComponent<Image>();
        glossImg.sprite = ProStudioModalTheme.GlossOverlaySprite;
        glossImg.type = Image.Type.Simple;
        glossImg.preserveAspect = false;
        glossImg.raycastTarget = false;
        RectTransform glossRt = glossObj.GetComponent<RectTransform>();
        glossRt.anchorMin = new Vector2(0.09f, 0.82f);
        glossRt.anchorMax = new Vector2(0.91f, 0.99f);
        glossRt.offsetMin = Vector2.zero;
        glossRt.offsetMax = Vector2.zero;

        // Content row directly inside btnObj when frosted OR inside faceObj when 3D; placing in faceObj handles both cleanly!
        GameObject rowObj = new GameObject(
            "ButtonRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        rowObj.transform.SetParent(faceObj.transform, false);
        RectTransform rowRt = rowObj.GetComponent<RectTransform>();
        rowRt.anchorMin = Vector2.zero;
        rowRt.anchorMax = Vector2.one;
        rowRt.offsetMin = Vector2.zero;
        rowRt.offsetMax = Vector2.zero;

        bool hasIcon = iconSprite != null && iconSize > 0f;
        bool hasChevron = trailingChevronSprite != null && chevronSize > 0f;

        HorizontalLayoutGroup hlg = rowObj.GetComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(28, 28, 0, 0);
        hlg.spacing = (hasIcon || hasChevron) ? 16f : 0f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        Image iconBadgeImg = null;
        Image iconInnerGlowImg = null;
        Image iconImg = null;
        if (hasIcon)
        {
            if (!tintIconWithLabel)
            {
                float slotSize = Mathf.Max(iconSize + 4f, 48f);
                GameObject badgeSlot = new GameObject(
                    "ButtonIconBadgeSlot", typeof(RectTransform), typeof(LayoutElement));
                badgeSlot.transform.SetParent(rowObj.transform, false);
                LayoutElement badgeLe = badgeSlot.GetComponent<LayoutElement>();
                badgeLe.preferredWidth = slotSize;
                badgeLe.preferredHeight = slotSize;

                GameObject outerGlowObj = new GameObject("IconOuterWhiteGlow", typeof(RectTransform), typeof(Image));
                outerGlowObj.transform.SetParent(badgeSlot.transform, false);
                iconBadgeImg = outerGlowObj.GetComponent<Image>();
                iconBadgeImg.sprite = ProStudioModalTheme.RadialSoftGlowSprite;
                iconBadgeImg.color = new Color(1f, 1f, 1f, 0.72f);
                iconBadgeImg.preserveAspect = true;
                iconBadgeImg.raycastTarget = false;
                RectTransform outerGlowRt = outerGlowObj.GetComponent<RectTransform>();
                outerGlowRt.anchorMin = new Vector2(0.5f, 0.5f);
                outerGlowRt.anchorMax = new Vector2(0.5f, 0.5f);
                outerGlowRt.pivot = new Vector2(0.5f, 0.5f);
                float outerGlowSize = iconSize * 2.15f;
                outerGlowRt.sizeDelta = new Vector2(outerGlowSize, outerGlowSize);

                GameObject innerGlowObj = new GameObject("IconInnerWhiteGlow", typeof(RectTransform), typeof(Image));
                innerGlowObj.transform.SetParent(badgeSlot.transform, false);
                iconInnerGlowImg = innerGlowObj.GetComponent<Image>();
                iconInnerGlowImg.sprite = ProStudioModalTheme.RadialSoftGlowSprite;
                iconInnerGlowImg.color = new Color(1f, 1f, 1f, 0.94f);
                iconInnerGlowImg.preserveAspect = true;
                iconInnerGlowImg.raycastTarget = false;
                RectTransform innerGlowRt = innerGlowObj.GetComponent<RectTransform>();
                innerGlowRt.anchorMin = new Vector2(0.5f, 0.5f);
                innerGlowRt.anchorMax = new Vector2(0.5f, 0.5f);
                innerGlowRt.pivot = new Vector2(0.5f, 0.5f);
                float innerGlowSize = iconSize * 1.44f;
                innerGlowRt.sizeDelta = new Vector2(innerGlowSize, innerGlowSize);

                GameObject iconObj = new GameObject("ButtonIcon", typeof(RectTransform), typeof(Image));
                iconObj.transform.SetParent(badgeSlot.transform, false);
                iconImg = iconObj.GetComponent<Image>();
                iconImg.sprite = iconSprite;
                iconImg.color = Color.white;
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
                RectTransform iconRt = iconObj.GetComponent<RectTransform>();
                iconRt.anchorMin = new Vector2(0.5f, 0.5f);
                iconRt.anchorMax = new Vector2(0.5f, 0.5f);
                iconRt.pivot = new Vector2(0.5f, 0.5f);
                float displayIconSize = Mathf.Max(iconSize, 46f);
                iconRt.sizeDelta = new Vector2(displayIconSize, displayIconSize);
            }
            else
            {
                iconImg = CreateIconChild(rowObj.transform, "ButtonIcon", iconSprite, Color.white, iconSize);
            }
        }

        GameObject txtObj = new GameObject("ButtonLabel", typeof(RectTransform));
        txtObj.transform.SetParent(rowObj.transform, false);
        TextMeshProUGUI tmp = txtObj.AddComponent<TextMeshProUGUI>();
        ProStudioModalTheme.ApplyTextStyle(
            tmp,
            font,
            label,
            fontSize,
            FontStyles.Bold,
            Color.white,
            (hasIcon || hasChevron) ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center);
        tmp.margin = Vector4.zero;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 24f;
        tmp.fontSizeMax = fontSize;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;

        Image chevImg = null;
        if (hasChevron)
            chevImg = CreateIconChild(rowObj.transform, "ButtonChevron", trailingChevronSprite, Color.white, chevronSize);

        Button btn = btnObj.GetComponent<Button>();
        btn.targetGraphic = lipImg;
        if (onClick != null)
            btn.onClick.AddListener(() => onClick?.Invoke());

        var refs = new ProStudioCapsuleButtonRefs
        {
            rootObj = btnObj,
            button = btn,
            lipImage = lipImg,
            faceImage = faceImg,
            gradImage = gradImg,
            borderOutlineImage = borderImg,
            softShadowImage = softShImg,
            glossObj = glossObj,
            iconBadgeImage = iconBadgeImg,
            iconInnerGlowImage = iconInnerGlowImg,
            iconImage = iconImg,
            chevronImage = chevImg,
            labelText = tmp,
            layoutElement = le,
            rowRect = rowRt,
            buttonHeight = btnHeight
        };
        refs.SetVariant(variant, tintIconWithLabel);

        if (dialog != null)
            dialog.RegisterRowToRebuild(rowRt);

        return refs;
    }

    public static ProStudioFrostedCardRefs AddFrostedCard(
        ProStudioModalDialogController dialog,
        string name,
        RectOffset padding,
        float spacing = 14f,
        float cornerRadius = 32f,
        Color? fillOverride = null)
    {
        GameObject cardObj = new GameObject(
            name,
            typeof(RectTransform),
            typeof(Image),
            typeof(VerticalLayoutGroup),
            typeof(LayoutElement));
        cardObj.transform.SetParent(dialog.ContentColumn, false);

        Image bgImg = cardObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyRoundedCornerSlice(bgImg, ProStudioModalTheme.CardMaskSprite, cornerRadius);
        bgImg.color = fillOverride ?? ProStudioModalTheme.FrostedCardFillColor;
        bgImg.raycastTarget = false;

        GameObject borderObj = new GameObject(
            "FrostedBorder", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        borderObj.transform.SetParent(cardObj.transform, false);
        Image borderImg = borderObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyRoundedCornerSlice(borderImg, ProStudioModalTheme.FrostedBoxRim32Sprite, cornerRadius);
        borderImg.color = ProStudioModalTheme.FrostedCardBorderColor;
        borderImg.raycastTarget = false;
        borderObj.GetComponent<LayoutElement>().ignoreLayout = true;
        RectTransform borderRt = borderObj.GetComponent<RectTransform>();
        borderRt.anchorMin = Vector2.zero;
        borderRt.anchorMax = Vector2.one;
        borderRt.offsetMin = Vector2.zero;
        borderRt.offsetMax = Vector2.zero;

        VerticalLayoutGroup vlg = cardObj.GetComponent<VerticalLayoutGroup>();
        vlg.padding = padding ?? new RectOffset(28, 28, 22, 22);
        vlg.spacing = spacing;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = false;
        vlg.childForceExpandHeight = false;

        LayoutElement le = cardObj.GetComponent<LayoutElement>();
        le.preferredWidth = 696f;
        dialog.RegisterResponsiveWidth(le, 0f);

        RectTransform rt = cardObj.GetComponent<RectTransform>();
        dialog.RegisterRowToRebuild(rt);

        return new ProStudioFrostedCardRefs
        {
            rootObj = cardObj,
            rectTransform = rt,
            layoutElement = le,
            backgroundImage = bgImg,
            borderImage = borderImg
        };
    }

    public static ProStudioSwitchRowRefs AddFrostedSwitchRow(
        ProStudioModalDialogController dialog,
        string name,
        string labelText,
        TMP_FontAsset font,
        Sprite onSprite,
        Sprite offSprite,
        Action onClick,
        float rowHeight = 124f)
    {
        GameObject rowObj = new GameObject(
            name,
            typeof(RectTransform),
            typeof(Button),
            typeof(Image),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement));
        rowObj.transform.SetParent(dialog.ContentColumn, false);
        RectTransform rowRt = rowObj.GetComponent<RectTransform>();
        Image bgImg = rowObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyRoundedCornerSlice(bgImg, ProStudioModalTheme.CardMaskSprite, 32f);
        bgImg.color = ProStudioModalTheme.FrostedCardFillColor;
        bgImg.raycastTarget = true;

        LayoutElement le = rowObj.GetComponent<LayoutElement>();
        le.preferredWidth = 696f;
        le.preferredHeight = rowHeight;
        dialog.RegisterResponsiveWidth(le, 0f);

        GameObject borderObj = new GameObject("RowBorder", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        borderObj.transform.SetParent(rowObj.transform, false);
        Image borderImg = borderObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyRoundedCornerSlice(borderImg, ProStudioModalTheme.FrostedBoxRim32Sprite, 32f);
        borderImg.color = ProStudioModalTheme.FrostedCardBorderColor;
        borderImg.raycastTarget = false;
        borderObj.GetComponent<LayoutElement>().ignoreLayout = true;
        RectTransform borderRt = borderObj.GetComponent<RectTransform>();
        borderRt.anchorMin = Vector2.zero;
        borderRt.anchorMax = Vector2.one;
        borderRt.offsetMin = Vector2.zero;
        borderRt.offsetMax = Vector2.zero;

        HorizontalLayoutGroup hlg = rowObj.GetComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(22, 24, 0, 0);
        hlg.spacing = 20f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        GameObject badgeObj = new GameObject("IconBadge", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        badgeObj.transform.SetParent(rowObj.transform, false);
        Image badgeImg = badgeObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyRoundedCornerSlice(badgeImg, ProStudioModalTheme.CardMaskSprite, 24f);
        badgeImg.color = new Color(1f, 1f, 1f, 0.18f);
        badgeImg.raycastTarget = false;
        LayoutElement badgeLe = badgeObj.GetComponent<LayoutElement>();
        badgeLe.preferredWidth = 76f;
        badgeLe.preferredHeight = 76f;

        GameObject iconObj = new GameObject("BadgeIcon", typeof(RectTransform), typeof(Image));
        iconObj.transform.SetParent(badgeObj.transform, false);
        Image iconImg = iconObj.GetComponent<Image>();
        iconImg.sprite = onSprite;
        iconImg.color = Color.white;
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;
        RectTransform iconRt = iconObj.GetComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0.5f, 0.5f);
        iconRt.anchorMax = new Vector2(0.5f, 0.5f);
        iconRt.pivot = new Vector2(0.5f, 0.5f);
        iconRt.sizeDelta = new Vector2(40f, 40f);

        GameObject txtObj = new GameObject("RowLabel", typeof(RectTransform), typeof(LayoutElement));
        txtObj.transform.SetParent(rowObj.transform, false);
        TextMeshProUGUI labelTmp = txtObj.AddComponent<TextMeshProUGUI>();
        ProStudioModalTheme.ApplyTextStyle(
            labelTmp, font, labelText, 38f, FontStyles.Bold, Color.white, TextAlignmentOptions.MidlineLeft);
        labelTmp.margin = Vector4.zero;
        labelTmp.textWrappingMode = TextWrappingModes.NoWrap;
        LayoutElement txtLe = txtObj.GetComponent<LayoutElement>();
        txtLe.flexibleWidth = 1f;
        txtLe.preferredHeight = 56f;

        const float swW = 128f;
        const float swH = 68f;
        GameObject swObj = new GameObject("ToggleSwitch", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        swObj.transform.SetParent(rowObj.transform, false);
        Image trackImg = swObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyCapsuleSlice(trackImg, ProStudioModalTheme.CapsuleSprite, swH);
        trackImg.color = new Color(0.133f, 0.773f, 0.369f);
        trackImg.raycastTarget = false;
        LayoutElement swLe = swObj.GetComponent<LayoutElement>();
        swLe.preferredWidth = swW;
        swLe.preferredHeight = swH;

        GameObject swBorderObj = new GameObject("SwitchBorder", typeof(RectTransform), typeof(Image));
        swBorderObj.transform.SetParent(swObj.transform, false);
        Image swBorderImg = swBorderObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyCapsuleOutlineSlice(
            swBorderImg, ProStudioModalTheme.CapsuleOutline68Sprite, swH);
        swBorderImg.color = new Color(1f, 1f, 1f, 0.24f);
        swBorderImg.raycastTarget = false;
        RectTransform swBorderRt = swBorderObj.GetComponent<RectTransform>();
        swBorderRt.anchorMin = Vector2.zero;
        swBorderRt.anchorMax = Vector2.one;
        swBorderRt.offsetMin = Vector2.zero;
        swBorderRt.offsetMax = Vector2.zero;

        GameObject thumbObj = new GameObject("SwitchThumb", typeof(RectTransform));
        thumbObj.transform.SetParent(swObj.transform, false);
        RectTransform thumbRt = thumbObj.GetComponent<RectTransform>();
        thumbRt.anchorMin = new Vector2(0.5f, 0.5f);
        thumbRt.anchorMax = new Vector2(0.5f, 0.5f);
        thumbRt.pivot = new Vector2(0.5f, 0.5f);
        thumbRt.sizeDelta = new Vector2(54f, 54f);
        thumbRt.anchoredPosition = new Vector2(28f, 0f);

        GameObject thumbShObj = new GameObject("ThumbSoftShadow", typeof(RectTransform), typeof(Image));
        thumbShObj.transform.SetParent(thumbObj.transform, false);
        Image thumbShImg = thumbShObj.GetComponent<Image>();
        thumbShImg.sprite = ProStudioModalTheme.SoftCircleShadowSprite;
        thumbShImg.color = new Color(0.004f, 0.016f, 0.080f, 0.30f);
        thumbShImg.raycastTarget = false;
        RectTransform thumbShRt = thumbShObj.GetComponent<RectTransform>();
        thumbShRt.anchorMin = Vector2.zero;
        thumbShRt.anchorMax = Vector2.one;
        thumbShRt.offsetMin = new Vector2(-14f, -18f);
        thumbShRt.offsetMax = new Vector2(14f, 10f);

        GameObject thumbDiscObj = new GameObject("ThumbDisc", typeof(RectTransform), typeof(Image));
        thumbDiscObj.transform.SetParent(thumbObj.transform, false);
        Image thumbImg = thumbDiscObj.GetComponent<Image>();
        thumbImg.sprite = ProStudioModalTheme.CircleSprite;
        thumbImg.color = Color.white;
        thumbImg.raycastTarget = false;
        RectTransform thumbDiscRt = thumbDiscObj.GetComponent<RectTransform>();
        thumbDiscRt.anchorMin = Vector2.zero;
        thumbDiscRt.anchorMax = Vector2.one;
        thumbDiscRt.offsetMin = Vector2.zero;
        thumbDiscRt.offsetMax = Vector2.zero;

        Button btn = rowObj.GetComponent<Button>();
        btn.targetGraphic = bgImg;
        btn.onClick.AddListener(() => onClick?.Invoke());

        var refs = new ProStudioSwitchRowRefs
        {
            rootObj = rowObj,
            layoutElement = le,
            rowRect = rowRt,
            iconImage = iconImg,
            trackImage = trackImg,
            trackBorderImage = swBorderImg,
            thumbRect = thumbRt,
            onSprite = onSprite,
            offSprite = offSprite,
            currentThumbX = 28f,
            targetThumbX = 28f
        };
        refs.ApplyState(true, true);

        dialog.RegisterRowToRebuild(rowRt);
        dialog.RegisterSwitchRow(refs);
        return refs;
    }

    public static GameObject AddFrostedNavRow(
        ProStudioModalDialogController dialog,
        string name,
        string labelText,
        TMP_FontAsset font,
        Sprite iconSprite,
        Sprite chevronSprite,
        Action onClick,
        float rowHeight = 124f)
    {
        GameObject rowObj = new GameObject(
            name,
            typeof(RectTransform),
            typeof(Button),
            typeof(Image),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement));
        rowObj.transform.SetParent(dialog.ContentColumn, false);
        RectTransform rowRt = rowObj.GetComponent<RectTransform>();
        Image bgImg = rowObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyRoundedCornerSlice(bgImg, ProStudioModalTheme.CardMaskSprite, 32f);
        bgImg.color = ProStudioModalTheme.FrostedCardFillColor;
        bgImg.raycastTarget = true;

        LayoutElement le = rowObj.GetComponent<LayoutElement>();
        le.preferredWidth = 696f;
        le.preferredHeight = rowHeight;
        dialog.RegisterResponsiveWidth(le, 0f);

        GameObject borderObj = new GameObject("RowBorder", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        borderObj.transform.SetParent(rowObj.transform, false);
        Image borderImg = borderObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyRoundedCornerSlice(borderImg, ProStudioModalTheme.FrostedBoxRim32Sprite, 32f);
        borderImg.color = ProStudioModalTheme.FrostedCardBorderColor;
        borderImg.raycastTarget = false;
        borderObj.GetComponent<LayoutElement>().ignoreLayout = true;
        RectTransform borderRt = borderObj.GetComponent<RectTransform>();
        borderRt.anchorMin = Vector2.zero;
        borderRt.anchorMax = Vector2.one;
        borderRt.offsetMin = Vector2.zero;
        borderRt.offsetMax = Vector2.zero;

        HorizontalLayoutGroup hlg = rowObj.GetComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(22, 26, 0, 0);
        hlg.spacing = 20f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        GameObject badgeObj = new GameObject("IconBadge", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        badgeObj.transform.SetParent(rowObj.transform, false);
        Image badgeImg = badgeObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyRoundedCornerSlice(badgeImg, ProStudioModalTheme.CardMaskSprite, 24f);
        badgeImg.color = new Color(1f, 1f, 1f, 0.18f);
        badgeImg.raycastTarget = false;
        LayoutElement badgeLe = badgeObj.GetComponent<LayoutElement>();
        badgeLe.preferredWidth = 76f;
        badgeLe.preferredHeight = 76f;

        GameObject iconObj = new GameObject("BadgeIcon", typeof(RectTransform), typeof(Image));
        iconObj.transform.SetParent(badgeObj.transform, false);
        Image iconImg = iconObj.GetComponent<Image>();
        iconImg.sprite = iconSprite;
        iconImg.color = Color.white;
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;
        RectTransform iconRt = iconObj.GetComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0.5f, 0.5f);
        iconRt.anchorMax = new Vector2(0.5f, 0.5f);
        iconRt.pivot = new Vector2(0.5f, 0.5f);
        iconRt.sizeDelta = new Vector2(38f, 38f);

        GameObject txtObj = new GameObject("RowLabel", typeof(RectTransform), typeof(LayoutElement));
        txtObj.transform.SetParent(rowObj.transform, false);
        TextMeshProUGUI labelTmp = txtObj.AddComponent<TextMeshProUGUI>();
        ProStudioModalTheme.ApplyTextStyle(
            labelTmp, font, labelText, 38f, FontStyles.Bold, Color.white, TextAlignmentOptions.MidlineLeft);
        labelTmp.margin = Vector4.zero;
        labelTmp.textWrappingMode = TextWrappingModes.NoWrap;
        LayoutElement txtLe = txtObj.GetComponent<LayoutElement>();
        txtLe.flexibleWidth = 1f;
        txtLe.preferredHeight = 56f;

        CreateIconChild(rowObj.transform, "NavChevronRight", chevronSprite, new Color(1f, 1f, 1f, 0.85f), 30f);

        Button btn = rowObj.GetComponent<Button>();
        btn.targetGraphic = bgImg;
        btn.onClick.AddListener(() => onClick?.Invoke());

        dialog.RegisterRowToRebuild(rowRt);
        return rowObj;
    }

    public static GameObject AddFooterDividerAndLink(
        ProStudioModalDialogController dialog,
        string btnName,
        string labelText,
        TMP_FontAsset font,
        Sprite iconSprite,
        float iconSize,
        float iconGap,
        Action onClick,
        out TextMeshProUGUI labelTmp)
    {
        GameObject sectionObj = new GameObject(
            "FooterSection",
            typeof(RectTransform),
            typeof(VerticalLayoutGroup),
            typeof(LayoutElement));
        sectionObj.transform.SetParent(dialog.ContentColumn, false);
        VerticalLayoutGroup vlg = sectionObj.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 0f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = false;
        vlg.childForceExpandHeight = false;

        LayoutElement sectionLe = sectionObj.GetComponent<LayoutElement>();
        sectionLe.preferredWidth = 696f;
        dialog.RegisterResponsiveWidth(sectionLe, 0f);

        AddSpacer(sectionObj.transform, 24f);

        GameObject dividerObj = new GameObject(
            "FooterDivider", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        dividerObj.transform.SetParent(sectionObj.transform, false);
        Image dividerImg = dividerObj.GetComponent<Image>();
        dividerImg.color = new Color(1f, 1f, 1f, 0.16f);
        dividerImg.raycastTarget = false;
        LayoutElement dividerLe = dividerObj.GetComponent<LayoutElement>();
        dividerLe.preferredWidth = 696f;
        dividerLe.preferredHeight = 1.5f;
        dialog.RegisterResponsiveWidth(dividerLe, 0f);

        AddSpacer(sectionObj.transform, 16f);

        GameObject footerButtonObj = new GameObject(
            btnName,
            typeof(RectTransform),
            typeof(Button),
            typeof(Image),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement));
        footerButtonObj.transform.SetParent(sectionObj.transform, false);
        footerButtonObj.GetComponent<Image>().color = Color.clear;
        LayoutElement footerLe = footerButtonObj.GetComponent<LayoutElement>();
        footerLe.preferredWidth = 460f;
        footerLe.preferredHeight = 58f;

        HorizontalLayoutGroup footerHlg = footerButtonObj.GetComponent<HorizontalLayoutGroup>();
        footerHlg.spacing = iconSprite != null ? iconGap : 0f;
        footerHlg.childAlignment = TextAnchor.MiddleCenter;
        footerHlg.childControlWidth = true;
        footerHlg.childControlHeight = true;
        footerHlg.childForceExpandWidth = false;
        footerHlg.childForceExpandHeight = false;

        if (iconSprite != null)
            CreateIconChild(footerButtonObj.transform, "FooterIcon", iconSprite, ProStudioModalTheme.FooterLinkTint, iconSize);

        GameObject txtObj = new GameObject("FooterLabel", typeof(RectTransform));
        txtObj.transform.SetParent(footerButtonObj.transform, false);
        labelTmp = txtObj.AddComponent<TextMeshProUGUI>();
        ProStudioModalTheme.ApplyTextStyle(
            labelTmp,
            font,
            labelText,
            34f,
            FontStyles.Bold,
            ProStudioModalTheme.FooterLinkTint,
            iconSprite != null ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center);
        labelTmp.margin = Vector4.zero;
        labelTmp.enableAutoSizing = true;
        labelTmp.fontSizeMin = 24f;
        labelTmp.fontSizeMax = 34f;
        labelTmp.textWrappingMode = TextWrappingModes.NoWrap;

        footerButtonObj.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());

        dialog.RegisterRowToRebuild(footerButtonObj.GetComponent<RectTransform>());
        return sectionObj;
    }

    public static TextMeshProUGUI AddBackdropCoinPill(
        ProStudioModalDialogController dialog,
        Sprite coinSprite,
        TMP_FontAsset font,
        string initialText)
    {
        const float pillH = 78f;
        GameObject coinPill = new GameObject(
            "ModalCoinPill", typeof(RectTransform));
        coinPill.transform.SetParent(dialog.RootObject.transform, false);

        const float coinPad = pillH * 0.5f;
        GameObject coinShObj = new GameObject("CoinPillShadow", typeof(RectTransform), typeof(Image));
        coinShObj.transform.SetParent(coinPill.transform, false);
        Image coinShImg = coinShObj.GetComponent<Image>();
        ProStudioModalTheme.ApplySoftCapsuleShadowSlice(coinShImg, pillH * 2.0f);
        coinShImg.color = new Color(0.004f, 0.016f, 0.080f, 0.34f);
        coinShImg.raycastTarget = false;
        RectTransform coinShRt = coinShObj.GetComponent<RectTransform>();
        coinShRt.anchorMin = Vector2.zero;
        coinShRt.anchorMax = Vector2.one;
        coinShRt.offsetMin = new Vector2(-coinPad, -coinPad - 6f);
        coinShRt.offsetMax = new Vector2(coinPad, coinPad - 6f);

        GameObject coinBgObj = new GameObject("CoinPillBg", typeof(RectTransform), typeof(Image));
        coinBgObj.transform.SetParent(coinPill.transform, false);
        Image coinPillBg = coinBgObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyCapsuleSlice(coinPillBg, ProStudioModalTheme.CapsuleSprite, pillH);
        coinPillBg.color = new Color(1f, 1f, 1f, 0.96f);
        coinPillBg.raycastTarget = false;
        RectTransform coinBgRt = coinBgObj.GetComponent<RectTransform>();
        coinBgRt.anchorMin = Vector2.zero;
        coinBgRt.anchorMax = Vector2.one;
        coinBgRt.offsetMin = Vector2.zero;
        coinBgRt.offsetMax = Vector2.zero;

        RectTransform coinPillRt = coinPill.GetComponent<RectTransform>();
        coinPillRt.anchorMin = new Vector2(1f, 1f);
        coinPillRt.anchorMax = new Vector2(1f, 1f);
        coinPillRt.pivot = new Vector2(1f, 1f);
        coinPillRt.anchoredPosition = new Vector2(-40f, -36f);
        coinPillRt.sizeDelta = new Vector2(246f, pillH);

        GameObject coinIcon = new GameObject("CoinIcon", typeof(RectTransform), typeof(Image));
        coinIcon.transform.SetParent(coinPill.transform, false);
        Image coinImg = coinIcon.GetComponent<Image>();
        coinImg.sprite = coinSprite;
        coinImg.color = Color.white;
        coinImg.preserveAspect = true;
        coinImg.raycastTarget = false;
        RectTransform coinRt = coinIcon.GetComponent<RectTransform>();
        coinRt.anchorMin = new Vector2(0f, 0.5f);
        coinRt.anchorMax = new Vector2(0f, 0.5f);
        coinRt.pivot = new Vector2(0.5f, 0.5f);
        coinRt.anchoredPosition = new Vector2(44f, 0f);
        coinRt.sizeDelta = new Vector2(48f, 48f);

        GameObject txtObj = new GameObject("CoinCountText", typeof(RectTransform));
        txtObj.transform.SetParent(coinPill.transform, false);
        TextMeshProUGUI countTmp = txtObj.AddComponent<TextMeshProUGUI>();
        ProStudioModalTheme.ApplyTextStyle(
            countTmp, font, initialText, 32f, FontStyles.Bold,
            new Color(0.118f, 0.161f, 0.231f), TextAlignmentOptions.MidlineLeft);
        countTmp.enableAutoSizing = true;
        countTmp.fontSizeMin = 20f;
        countTmp.fontSizeMax = 32f;
        countTmp.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform txtRt = countTmp.rectTransform;
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = new Vector2(82f, 0f);
        txtRt.offsetMax = new Vector2(-18f, 0f);

        dialog.SetSafeCoinPill(coinPillRt);
        return countTmp;
    }

    public static void AddToastBanner(
        ProStudioModalDialogController dialog,
        string name,
        TMP_FontAsset font,
        out GameObject toastObj,
        out TextMeshProUGUI toastText)
    {
        const float toastH = 76f;
        toastObj = new GameObject(name, typeof(RectTransform));
        toastObj.transform.SetParent(dialog.RootObject.transform, false);

        const float toastPad = toastH * 0.5f;
        GameObject toastShObj = new GameObject("ToastSoftShadow", typeof(RectTransform), typeof(Image));
        toastShObj.transform.SetParent(toastObj.transform, false);
        Image toastShImg = toastShObj.GetComponent<Image>();
        ProStudioModalTheme.ApplySoftCapsuleShadowSlice(toastShImg, toastH * 2.0f);
        toastShImg.color = new Color(0.004f, 0.016f, 0.080f, 0.38f);
        toastShImg.raycastTarget = false;
        RectTransform toastShRt = toastShObj.GetComponent<RectTransform>();
        toastShRt.anchorMin = Vector2.zero;
        toastShRt.anchorMax = Vector2.one;
        toastShRt.offsetMin = new Vector2(-toastPad, -toastPad - 6f);
        toastShRt.offsetMax = new Vector2(toastPad, toastPad - 6f);

        GameObject toastBgObj = new GameObject("ToastBg", typeof(RectTransform), typeof(Image));
        toastBgObj.transform.SetParent(toastObj.transform, false);
        Image toastBg = toastBgObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyCapsuleSlice(toastBg, ProStudioModalTheme.CapsuleSprite, toastH);
        toastBg.color = new Color(0.059f, 0.090f, 0.165f, 0.96f);
        toastBg.raycastTarget = false;
        RectTransform toastBgRt = toastBgObj.GetComponent<RectTransform>();
        toastBgRt.anchorMin = Vector2.zero;
        toastBgRt.anchorMax = Vector2.one;
        toastBgRt.offsetMin = Vector2.zero;
        toastBgRt.offsetMax = Vector2.zero;

        RectTransform toastRt = toastObj.GetComponent<RectTransform>();
        toastRt.anchorMin = new Vector2(0.5f, 1f);
        toastRt.anchorMax = new Vector2(0.5f, 1f);
        toastRt.pivot = new Vector2(0.5f, 1f);
        toastRt.anchoredPosition = new Vector2(0f, -148f);
        toastRt.sizeDelta = new Vector2(620f, toastH);

        GameObject txtObj = new GameObject("ToastText", typeof(RectTransform));
        txtObj.transform.SetParent(toastObj.transform, false);
        toastText = txtObj.AddComponent<TextMeshProUGUI>();
        ProStudioModalTheme.ApplyTextStyle(
            toastText, font, string.Empty, 26f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        toastText.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform txtRt = toastText.rectTransform;
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = new Vector2(24f, 0f);
        txtRt.offsetMax = new Vector2(-24f, 0f);
        toastObj.SetActive(false);
    }

    public static Image CreateIconChild(
        Transform parent, string name, Sprite sprite, Color color, float size)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        obj.transform.SetParent(parent, false);
        Image img = obj.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.preserveAspect = true;
        img.raycastTarget = false;
        LayoutElement le = obj.GetComponent<LayoutElement>();
        le.preferredWidth = size;
        le.preferredHeight = size;
        return img;
    }

    public static void AttachLightHudPillLayers(
        Transform parent,
        float pillHeight,
        bool insideLayoutGroup,
        out Image softShadowImg,
        out Image bgImg,
        out Image borderImg)
    {
        softShadowImg = null;
        bgImg = null;
        borderImg = null;
        if (parent == null)
            return;

        Shadow[] legacyShadows = parent.GetComponents<Shadow>();
        for (int i = 0; i < legacyShadows.Length; i++)
        {
            if (legacyShadows[i] != null)
            {
                legacyShadows[i].enabled = false;
                UnityEngine.Object.Destroy(legacyShadows[i]);
            }
        }

        Image parentImg = parent.GetComponent<Image>();
        if (parentImg != null)
            parentImg.enabled = false;

        softShadowImg = EnsureHudChildLayer("HudPillSoftShadow", parent, insideLayoutGroup);
        softShadowImg.color = ProStudioModalTheme.LightHudShadowColor;

        bgImg = EnsureHudChildLayer("HudPillBg", parent, insideLayoutGroup);
        bgImg.color = Color.white;

        borderImg = EnsureHudChildLayer("HudPillBorder", parent, insideLayoutGroup);
        borderImg.color = ProStudioModalTheme.LightHudBorderColor;

        softShadowImg.transform.SetSiblingIndex(0);
        bgImg.transform.SetSiblingIndex(1);
        borderImg.transform.SetSiblingIndex(2);

        SyncLightHudPillLayers(softShadowImg, bgImg, borderImg, pillHeight);
    }

    public static void SyncLightHudPillLayers(
        Image softShadowImg,
        Image bgImg,
        Image borderImg,
        float pillHeight)
    {
        float safeH = Mathf.Max(24f, pillHeight);
        if (softShadowImg != null)
        {
            ProStudioModalTheme.ApplySoftCapsuleShadowSlice(softShadowImg, safeH * 2.0f);
            float pad = safeH * 0.5f;
            RectTransform shRt = softShadowImg.rectTransform;
            shRt.anchorMin = Vector2.zero;
            shRt.anchorMax = Vector2.one;
            shRt.offsetMin = new Vector2(-pad, -pad - 5f);
            shRt.offsetMax = new Vector2(pad, pad - 5f);
        }

        if (bgImg != null)
        {
            ProStudioModalTheme.ApplyCapsuleSlice(bgImg, ProStudioModalTheme.CapsuleSprite, safeH);
            RectTransform bgRt = bgImg.rectTransform;
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
        }

        if (borderImg != null)
        {
            ProStudioModalTheme.ApplyCapsuleOutlineSlice(
                borderImg, ProStudioModalTheme.HudCapsuleRim80Sprite, safeH);
            RectTransform brRt = borderImg.rectTransform;
            brRt.anchorMin = Vector2.zero;
            brRt.anchorMax = Vector2.one;
            brRt.offsetMin = Vector2.zero;
            brRt.offsetMax = Vector2.zero;
        }
    }

    public static void ApplyLightHudSquareLayers(
        GameObject buttonObj,
        Image hitImage,
        float cornerRadius = 24f)
    {
        if (buttonObj == null)
            return;

        Shadow[] legacyShadows = buttonObj.GetComponents<Shadow>();
        for (int i = 0; i < legacyShadows.Length; i++)
        {
            if (legacyShadows[i] != null)
            {
                legacyShadows[i].enabled = false;
                UnityEngine.Object.Destroy(legacyShadows[i]);
            }
        }

        if (hitImage != null)
        {
            ProStudioModalTheme.ApplyRoundedCornerSlice(
                hitImage, ProStudioModalTheme.CardMaskSprite, cornerRadius);
            hitImage.color = Color.clear;
            hitImage.raycastTarget = true;
        }

        Image shImg = EnsureHudChildLayer("HudSquareSoftShadow", buttonObj.transform, false);
        ProStudioModalTheme.ApplySoftRoundedShadowSlice(shImg, cornerRadius);
        shImg.color = ProStudioModalTheme.LightHudShadowColor;
        float pad = cornerRadius * (64f / 72f);
        RectTransform shRt = shImg.rectTransform;
        shRt.anchorMin = Vector2.zero;
        shRt.anchorMax = Vector2.one;
        shRt.offsetMin = new Vector2(-pad, -pad - 5f);
        shRt.offsetMax = new Vector2(pad, pad - 5f);

        Image bgImg = EnsureHudChildLayer("HudSquareBg", buttonObj.transform, false);
        ProStudioModalTheme.ApplyRoundedCornerSlice(
            bgImg, ProStudioModalTheme.CardMaskSprite, cornerRadius);
        bgImg.color = Color.white;
        RectTransform bgRt = bgImg.rectTransform;
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;

        Image borderImg = EnsureHudChildLayer("HudSquareBorder", buttonObj.transform, false);
        ProStudioModalTheme.ApplyRoundedCornerSlice(
            borderImg, ProStudioModalTheme.HudSquareRim24Sprite, cornerRadius);
        borderImg.color = ProStudioModalTheme.LightHudBorderColor;
        RectTransform brRt = borderImg.rectTransform;
        brRt.anchorMin = Vector2.zero;
        brRt.anchorMax = Vector2.one;
        brRt.offsetMin = Vector2.zero;
        brRt.offsetMax = Vector2.zero;

        shImg.transform.SetSiblingIndex(0);
        bgImg.transform.SetSiblingIndex(1);
        borderImg.transform.SetSiblingIndex(2);

        Button btn = buttonObj.GetComponent<Button>();
        if (btn != null)
        {
            btn.transition = Selectable.Transition.ColorTint;
            btn.targetGraphic = bgImg;
        }
    }

    private static Image EnsureHudChildLayer(string childName, Transform parent, bool ignoreLayout)
    {
        Transform existing = parent.Find(childName);
        GameObject obj = existing != null
            ? existing.gameObject
            : (ignoreLayout
                ? new GameObject(childName, typeof(RectTransform), typeof(Image), typeof(LayoutElement))
                : new GameObject(childName, typeof(RectTransform), typeof(Image)));
        if (existing == null)
            obj.transform.SetParent(parent, false);
        if (ignoreLayout)
        {
            LayoutElement le = obj.GetComponent<LayoutElement>();
            if (le == null) le = obj.AddComponent<LayoutElement>();
            le.ignoreLayout = true;
        }
        Image img = obj.GetComponent<Image>();
        if (img == null) img = obj.AddComponent<Image>();
        img.raycastTarget = false;
        return img;
    }
}
