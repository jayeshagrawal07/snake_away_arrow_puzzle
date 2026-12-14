using System;
using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SnakeEscape.Domain;
using SnakeEscape.Application;
using SnakeEscape.Integrations;

/// <summary>
/// Partial <see cref="GameManager"/> modal builders implementing the unified Pro Studio Royal Blue
/// theme via reusable components from <see cref="ProStudioModalKit"/>.
/// </summary>
public partial class GameManager
{
    private ProStudioModalDialogController outOfLivesDialog;
    private ProStudioModalDialogController hintDialog;
    private ProStudioModalDialogController gridGuideDialog;
    private ProStudioModalDialogController eraserDialog;
    private ProStudioModalDialogController halfTimeDialog;
    private ProStudioModalDialogController challengeEntryDialog;
    private ProStudioModalDialogController homeNoticeDialog;
    private ProStudioModalDialogController freeGiftDialog;
    private ProStudioModalDialogController dailySaturdayDialog;
    private ProStudioModalDialogController dailyRewardRevealedDialog;
    private ProStudioModalDialogController getFreeCoinsDialog;
    private ProStudioModalDialogController profileInfoDialog;
    private ProStudioModalDialogController profileRateDialog;
    private ProStudioModalDialogController profileWriteDialog;

    private ProStudioCapsuleButtonRefs challengeEntryCoinBtnRefs;
    private ProStudioCapsuleButtonRefs freeGiftWelcomeBtnRefs;
    private ProStudioCapsuleButtonRefs freeGiftMilestoneBtnRefs;
    private GameObject freeGiftWelcomeSpacerObj;

    private TMP_FontAsset ResolveModalFont()
        => levelText != null ? levelText.font : TMP_Settings.defaultFontAsset;

    // ── Out of Lives / Time's Up / Out of Moves ────────────────────────

    void BuildOutOfLivesModal(Transform canvasTr)
    {
        TMP_FontAsset font = ResolveModalFont();
        Sprite heartSprite = failBrokenHeartSprite != null
            ? failBrokenHeartSprite
            : ProStudioModalTheme.CrispHeartSprite;

        ProStudioCrestOptions crestOpts = ProStudioCrestOptions.White(
            heartSprite,
            ProStudioModalTheme.CoralAlertTintColor,
            92f);
        crestOpts.cornerBadgeText = "+1";
        crestOpts.cornerBadgeColor = ProStudioModalTheme.RoyalBlueInkColor;

        outOfLivesDialog = ProStudioModalComponents.CreateDialog(
            canvasTr,
            "GameOverModal",
            font,
            crestOpts,
            showCloseX: false,
            onCloseClicked: null,
            defaultHeight: 740f,
            topPadding: 118,
            bottomPadding: 48);

        gameOverModalObj = outOfLivesDialog.RootObject;
        failHeartPlateRect = outOfLivesDialog.CrestRect;
        failPlusBadgeText = outOfLivesDialog.CornerBadgeText;

        failCoinText = ProStudioModalComponents.AddBackdropCoinPill(
            outOfLivesDialog,
            goldCoinSprite != null ? goldCoinSprite : ProStudioModalTheme.StarCoinBadgeSprite,
            font,
            playerCoins.ToString("N0", CultureInfo.InvariantCulture));

        failHeaderTitleText = ProStudioModalComponents.AddTitle(
            outOfLivesDialog, "Out of Lives!", font, 56f, 72f);
        ProStudioModalComponents.AddSpacer(outOfLivesDialog.ContentColumn, 24f);

        Sprite adIcon = videoAdIconSprite != null
            ? videoAdIconSprite
            : ProStudioModalTheme.PlayTriangleSprite;
        ProStudioCapsuleButtonRefs watchAdBtn = ProStudioModalComponents.AddCapsuleButton(
            outOfLivesDialog,
            "WatchAdReviveBtn",
            ProStudioButtonVariant.Emerald3D,
            "Get +1 Life - Watch Ad",
            font,
            adIcon,
            40f,
            34f,
            114f,
            () =>
            {
                TriggerHaptic(false);
                PlayRewardedAdForPlacement(AdPlacements.ReviveLife, () => ApplyFailRevive(false));
            },
            tintIconWithLabel: true);
        failWatchAdBtnText = watchAdBtn.labelText;

        ProStudioModalComponents.AddSpacer(outOfLivesDialog.ContentColumn, 20f);

        Sprite coinSprite = goldCoinSprite != null
            ? goldCoinSprite
            : ProStudioModalTheme.StarCoinBadgeSprite;
        ProStudioCapsuleButtonRefs coinBtn = ProStudioModalComponents.AddCapsuleButton(
            outOfLivesDialog,
            "CoinReviveBtn",
            ProStudioButtonVariant.Gold3D,
            "Revive - 150 Coins",
            font,
            coinSprite,
            44f,
            34f,
            114f,
            () =>
            {
                TriggerHaptic(false);
                if (playerCoins < 150)
                {
                    ShowFailToast("Not enough coins! Watch Ad.");
                    return;
                }
                ApplyFailRevive(true);
            },
            tintIconWithLabel: false);
        failCoinReviveBtnText = coinBtn.labelText;

        ProStudioModalComponents.AddSpacer(outOfLivesDialog.ContentColumn, 20f);

        ProStudioCapsuleButtonRefs restartBtn = ProStudioModalComponents.AddCapsuleButton(
            outOfLivesDialog,
            "RestartGameBtn",
            ProStudioButtonVariant.White3D,
            "Restart Level",
            font,
            null,
            0f,
            34f,
            110f,
            () =>
            {
                TriggerHaptic(false);
                TrackAdOfferDeclined(AdPlacements.ReviveLife);
                TrackLevelRetry("fail_modal");
                HideFailToast();
                gameOverModalObj.SetActive(false);
                isPaused = false;
                pendingAnalyticsCampaignEntry = "fail_retry";
                RestartCurrentRun();
            });
        failRestartBtnText = restartBtn.labelText;

        failExitChallengeBtnObj = ProStudioModalComponents.AddFooterDividerAndLink(
            outOfLivesDialog,
            "BackToChallengesBtn",
            "Back to Challenges",
            font,
            ProStudioModalTheme.ArrowLeftSprite,
            32f,
            12f,
            () =>
            {
                TriggerHaptic(false);
                TrackAdOfferDeclined(AdPlacements.ReviveLife);
                HideFailToast();
                gameOverModalObj.SetActive(false);
                isChallengeMode = false;
                activeChallengeInitialSnapshot = null;
                OpenChallengesScreen();
            },
            out _);
        failExitChallengeBtnObj.SetActive(false);

        ProStudioModalComponents.AddToastBanner(
            outOfLivesDialog, "FailToast", font, out failToastObj, out failToastText);

        outOfLivesDialog.RefreshLayout(true);
        gameOverModalObj.SetActive(false);
    }

    void RefreshOutOfLivesModalUI()
    {
        if (failCoinText != null)
            failCoinText.text = playerCoins.ToString("N0", CultureInfo.InvariantCulture);

        Sprite crestHeart = failBrokenHeartSprite != null
            ? failBrokenHeartSprite
            : ProStudioModalTheme.CrispHeartSprite;

        if (currentFailReason == FailReason.TimeExpired)
        {
            if (failHeaderTitleText != null) failHeaderTitleText.text = "Time's Up!";
            if (failWatchAdBtnText != null) failWatchAdBtnText.text = "+30s - Watch Ad";
            outOfLivesDialog?.SetCrestVisual(
                ProStudioModalTheme.ClockSprite,
                ProStudioModalTheme.CoralAlertTintColor,
                "+30s",
                ProStudioModalTheme.RoyalBlueInkColor);
        }
        else if (currentFailReason == FailReason.OutOfMoves)
        {
            if (failHeaderTitleText != null) failHeaderTitleText.text = "Out of Moves!";
            if (failWatchAdBtnText != null) failWatchAdBtnText.text = "+5 Moves - Watch Ad";
            outOfLivesDialog?.SetCrestVisual(
                crestHeart,
                ProStudioModalTheme.CoralAlertTintColor,
                "+5",
                ProStudioModalTheme.RoyalBlueInkColor);
        }
        else
        {
            if (failHeaderTitleText != null) failHeaderTitleText.text = "Out of Lives!";
            if (failWatchAdBtnText != null) failWatchAdBtnText.text = "Get +1 Life - Watch Ad";
            outOfLivesDialog?.SetCrestVisual(
                crestHeart,
                ProStudioModalTheme.CoralAlertTintColor,
                "+1",
                ProStudioModalTheme.RoyalBlueInkColor);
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

        outOfLivesDialog?.RefreshLayout(true);
        HideFailToast();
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
            if (outOfLivesDialog != null)
                outOfLivesDialog.Open();
            else
            {
                gameOverModalObj.transform.SetAsLastSibling();
                gameOverModalObj.SetActive(true);
            }
            PlayGameOverSound();
            TrackAdOfferOpened(AdPlacements.ReviveLife);
        }
        else
        {
            RestartCurrentRun();
        }
    }

    // ── Shared Booster Refill Modal Component (Hint / Grid / Eraser) ───

    ProStudioModalDialogController BuildBoosterRefillModal(
        Transform canvasTr,
        string modalName,
        string titleText,
        string subtitleText,
        Sprite crestIconSprite,
        bool crestInteractive,
        Action onCrestClicked,
        string coinBtnName,
        string coinBtnLabel,
        Action onWatchAdClicked,
        Action onCoinBuyClicked,
        Action onCloseClicked,
        out ProStudioCapsuleButtonRefs coinBtnRefs)
    {
        TMP_FontAsset font = ResolveModalFont();
        ProStudioCrestOptions crestOpts = ProStudioCrestOptions.White(
            crestIconSprite, Color.white, 90f);
        crestOpts.interactiveButton = crestInteractive;
        crestOpts.onCrestClicked = onCrestClicked;

        ProStudioModalDialogController dialog = ProStudioModalComponents.CreateDialog(
            canvasTr,
            modalName,
            font,
            crestOpts,
            showCloseX: true,
            onCloseClicked: onCloseClicked,
            defaultHeight: 588f,
            topPadding: 114,
            bottomPadding: 38);

        ProStudioModalComponents.AddTitle(dialog, titleText, font, 54f, 70f);
        ProStudioModalComponents.AddSpacer(dialog.ContentColumn, 8f);
        ProStudioModalComponents.AddBodyText(dialog, subtitleText, font, 28f);
        ProStudioModalComponents.AddSpacer(dialog.ContentColumn, 26f);

        Sprite adIcon = videoAdIconSprite != null
            ? videoAdIconSprite
            : ProStudioModalTheme.PlayTriangleSprite;
        ProStudioModalComponents.AddCapsuleButton(
            dialog,
            "WatchAdBtn",
            ProStudioButtonVariant.Emerald3D,
            "Watch Video Ad",
            font,
            adIcon,
            40f,
            36f,
            114f,
            onWatchAdClicked,
            tintIconWithLabel: true);

        ProStudioModalComponents.AddSpacer(dialog.ContentColumn, 20f);

        Sprite coinSprite = goldCoinSprite != null
            ? goldCoinSprite
            : ProStudioModalTheme.StarCoinBadgeSprite;
        coinBtnRefs = ProStudioModalComponents.AddCapsuleButton(
            dialog,
            coinBtnName,
            ProStudioButtonVariant.Gold3D,
            coinBtnLabel,
            font,
            coinSprite,
            44f,
            36f,
            114f,
            onCoinBuyClicked,
            tintIconWithLabel: false);

        ProStudioModalComponents.AddFooterDividerAndLink(
            dialog,
            "CloseModalLinkBtn",
            "Close",
            font,
            null,
            0f,
            0f,
            onCloseClicked,
            out _);

        dialog.RefreshLayout(true);
        return dialog;
    }

    void BuildGetHintAdModal(Transform canvasTr)
    {
        hintDialog = BuildBoosterRefillModal(
            canvasTr,
            "GetHintModal",
            "Get a Hint",
            "Reveal a clear snake path forward.",
            hintIconSprite != null ? hintIconSprite : ProStudioModalTheme.InfoGlyphSprite,
            crestInteractive: false,
            onCrestClicked: null,
            coinBtnName: "CoinHintBtn",
            coinBtnLabel: "Get x3 (500 Coins)",
            onWatchAdClicked: () =>
            {
                PlayRewardedAdForPlacement(AdPlacements.HintRefill, () =>
                {
                    remainingHints += 1;
                    SaveProgress();
                    UpdateCoinAndHintUI();
                    RefreshBoosterBadges();
                    if (hintAdModalObj != null) hintAdModalObj.SetActive(false);
                    isPaused = false;
                });
            },
            onCoinBuyClicked: () =>
            {
                if (SpendCoins(500, EconomySinks.Hint3Pack500, "hint_pack_3"))
                {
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
            },
            onCloseClicked: () =>
            {
                TrackAdOfferDeclined(AdPlacements.HintRefill);
                if (hintAdModalObj != null) hintAdModalObj.SetActive(false);
                isPaused = false;
            },
            out ProStudioCapsuleButtonRefs coinBtn);

        hintAdModalObj = hintDialog.RootObject;
        hintCoinButtonText = coinBtn.labelText;
        hintAdModalObj.SetActive(false);
    }

    void BuildGetGridGuideAdModal(Transform canvasTr)
    {
        gridGuideDialog = BuildBoosterRefillModal(
            canvasTr,
            "GetGridGuideModal",
            "Get a Grid Guide",
            "Display helper guide lines across the board.",
            gridGuideIconSprite != null ? gridGuideIconSprite : gridGuideButtonSprite,
            crestInteractive: false,
            onCrestClicked: null,
            coinBtnName: "CoinGridBtn",
            coinBtnLabel: "Get Grid Guide (100 Coins)",
            onWatchAdClicked: () =>
            {
                PlayRewardedAdForPlacement(AdPlacements.GridRefill, () =>
                {
                    remainingGridGuides += 1;
                    SaveProgress();
                    UpdateCoinAndHintUI();
                    RefreshBoosterBadges();
                    if (gridGuideAdModalObj != null) gridGuideAdModalObj.SetActive(false);
                    isPaused = false;
                });
            },
            onCoinBuyClicked: () =>
            {
                if (SpendCoins(100, EconomySinks.Grid100, "grid_guide_1"))
                {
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
            },
            onCloseClicked: () =>
            {
                TrackAdOfferDeclined(AdPlacements.GridRefill);
                if (gridGuideAdModalObj != null) gridGuideAdModalObj.SetActive(false);
                isPaused = false;
            },
            out ProStudioCapsuleButtonRefs coinBtn);

        gridGuideAdModalObj = gridGuideDialog.RootObject;
        gridGuideCoinButtonText = coinBtn.labelText;
        gridGuideAdModalObj.SetActive(false);
    }

    void BuildEraserModal(Transform canvasTr)
    {
        eraserDialog = BuildBoosterRefillModal(
            canvasTr,
            "EraserModal",
            "Choose an Eraser",
            "Select a snake to remove from this level.",
            eraserIconSprite,
            crestInteractive: true,
            onCrestClicked: () =>
            {
                if (CanUseFreeEraser())
                    BeginEraserSelection(true, 0);
            },
            coinBtnName: "CoinEraserBtn",
            coinBtnLabel: "Erase for 100 Coins",
            onWatchAdClicked: () =>
            {
                PlayRewardedAdForPlacement(
                    AdPlacements.EraserRefill, () =>
                {
                    rewardEraserCount += 1;
                    SaveProgress();
                    UpdateCoinAndHintUI();
                    RefreshBoosterBadges();
                    if (eraserModalObj != null) eraserModalObj.SetActive(false);
                    isPaused = false;
                });
            },
            onCoinBuyClicked: () =>
            {
                if (SpendCoins(100, EconomySinks.Eraser100, "eraser_1"))
                {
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
            },
            onCloseClicked: CloseEraserModal,
            out ProStudioCapsuleButtonRefs coinBtn);

        eraserModalObj = eraserDialog.RootObject;
        eraserFreeButton = eraserDialog.CrestButton;
        eraserCoinButtonText = coinBtn.labelText;
        eraserModalObj.SetActive(false);
        UpdateEraserAvailabilityUI();
    }

    // ── 50% Timer Offer Modal ──────────────────────────────────────────

    void BuildHalfTimeRemoveTimerModal(Transform canvasTr)
    {
        TMP_FontAsset font = ResolveModalFont();
        void DeclineOffer()
        {
            TriggerHaptic(false);
            TrackAdOfferDeclined(AdPlacements.RemoveTimer);
            if (halfTimeAdModalObj != null) halfTimeAdModalObj.SetActive(false);
            isPaused = false;
        }

        halfTimeDialog = ProStudioModalComponents.CreateDialog(
            canvasTr,
            "HalfTimeModal",
            font,
            ProStudioCrestOptions.White(
                ProStudioModalTheme.ClockSprite,
                ProStudioModalTheme.CoralAlertTintColor,
                92f),
            showCloseX: true,
            onCloseClicked: DeclineOffer,
            defaultHeight: 590f,
            topPadding: 118,
            bottomPadding: 48);

        halfTimeAdModalObj = halfTimeDialog.RootObject;

        ProStudioModalComponents.AddMicroBadge(
            halfTimeDialog, "TIMER OFFER", font, ProStudioModalTheme.AmberHighlightTextColor);
        ProStudioModalComponents.AddSpacer(halfTimeDialog.ContentColumn, 14f);
        ProStudioModalComponents.AddTitle(halfTimeDialog, "50% Time Left!", font, 54f, 70f);
        ProStudioModalComponents.AddSpacer(halfTimeDialog.ContentColumn, 12f);
        ProStudioModalComponents.AddBodyText(
            halfTimeDialog,
            "Watch a short video ad to remove\nthe timer for this level!",
            font,
            29f);
        ProStudioModalComponents.AddSpacer(halfTimeDialog.ContentColumn, 26f);

        Sprite adIcon = videoAdIconSprite != null
            ? videoAdIconSprite
            : ProStudioModalTheme.PlayTriangleSprite;
        ProStudioModalComponents.AddCapsuleButton(
            halfTimeDialog,
            "RemoveTimerAdBtn",
            ProStudioButtonVariant.Emerald3D,
            "Remove Timer",
            font,
            adIcon,
            40f,
            36f,
            114f,
            () =>
            {
                TriggerHaptic(false);
                PlayRewardedAdForPlacement(AdPlacements.RemoveTimer, () =>
                {
                    isTimerActive = false;
                    isTimerRemovedForCurrentRun = true;
                    if (timerPillObj != null) timerPillObj.SetActive(false);
                    if (halfTimeAdModalObj != null) halfTimeAdModalObj.SetActive(false);
                    isPaused = false;
                    SaveUnfinishedActiveRunSnapshot();
                });
            },
            tintIconWithLabel: true);

        ProStudioModalComponents.AddFooterDividerAndLink(
            halfTimeDialog,
            "KeepTimerBtn",
            "Continue With Timer",
            font,
            null,
            0f,
            0f,
            DeclineOffer,
            out _);

        halfTimeDialog.RefreshLayout(true);
        halfTimeAdModalObj.SetActive(false);
    }

    // ── Daily / Timed Challenge Entry Modal ────────────────────────────

    void BuildDailyChallengeEntryModal(Transform canvasTr)
    {
        TMP_FontAsset font = ResolveModalFont();
        Sprite trophySprite = friendsTrophySprite != null
            ? friendsTrophySprite
            : ProStudioModalTheme.FilledStarSprite;

        ProStudioCrestOptions crestOpts = new ProStudioCrestOptions
        {
            variant = ProStudioCrestVariant.RoyalBlueFullColor,
            iconSprite = trophySprite,
            iconTint = Color.white,
            iconSize = 90f
        };

        void HandleClose()
        {
            TrackAdOfferDeclined(AdPlacements.ChallengeUnlock);
            pendingNewChallengeGamePurchase = false;
            if (challengeEntryModalObj != null) challengeEntryModalObj.SetActive(false);
            isPaused = true;
        }

        challengeEntryDialog = ProStudioModalComponents.CreateDialog(
            canvasTr,
            "DailyChallengeEntryModal",
            font,
            crestOpts,
            showCloseX: true,
            onCloseClicked: HandleClose,
            defaultHeight: 640f,
            topPadding: 118,
            bottomPadding: 44);

        challengeEntryModalObj = challengeEntryDialog.RootObject;

        ProStudioModalComponents.AddMicroBadge(
            challengeEntryDialog, "CHALLENGE ENTRY", font, ProStudioModalTheme.AmberHighlightTextColor);
        ProStudioModalComponents.AddSpacer(challengeEntryDialog.ContentColumn, 14f);

        challengeEntryTitleText = ProStudioModalComponents.AddTitle(
            challengeEntryDialog, "Daily Challenge", font, 52f, 68f);
        ProStudioModalComponents.AddSpacer(challengeEntryDialog.ContentColumn, 10f);
        challengeEntryDescriptionText = ProStudioModalComponents.AddBodyText(
            challengeEntryDialog, "Pay 500 Coins or watch a reward ad to enter.", font, 28f);
        ProStudioModalComponents.AddSpacer(challengeEntryDialog.ContentColumn, 26f);

        Sprite coinSprite = goldCoinSprite != null
            ? goldCoinSprite
            : ProStudioModalTheme.StarCoinBadgeSprite;
        challengeEntryCoinBtnRefs = ProStudioModalComponents.AddCapsuleButton(
            challengeEntryDialog,
            "Play500CoinsBtn",
            ProStudioButtonVariant.Gold3D,
            "500 Coins",
            font,
            coinSprite,
            44f,
            38f,
            114f,
            () =>
            {
                if (playerCoins < 500)
                {
                    RefreshChallengeEntryModal();
                    ShowChallengeEntryToast("Not enough coins! Watch Reward Ad.");
                    return;
                }

                bool startingFreshNewGame = pendingNewChallengeGamePurchase;
                pendingNewChallengeGamePurchase = false;
                SpendCoins(500, EconomySinks.ChallengeUnlock500, selectedChallengeMode.ToString());
                pendingAnalyticsChallengeEntry = "coins_500";
                CompleteChallengeEntryUnlock(selectedChallengeMode, startingFreshNewGame);
            },
            tintIconWithLabel: false);
        challengeEntryCoinButton = challengeEntryCoinBtnRefs.button;
        challengeEntryCoinButtonImage = challengeEntryCoinBtnRefs.lipImage;
        challengeEntryCoinText = challengeEntryCoinBtnRefs.labelText;

        ProStudioModalComponents.AddSpacer(challengeEntryDialog.ContentColumn, 20f);

        Sprite adIcon = videoAdIconSprite != null
            ? videoAdIconSprite
            : ProStudioModalTheme.PlayTriangleSprite;
        ProStudioModalComponents.AddCapsuleButton(
            challengeEntryDialog,
            "PlayRewardAdBtn",
            ProStudioButtonVariant.Emerald3D,
            "Watch Reward Ad",
            font,
            adIcon,
            40f,
            36f,
            114f,
            () =>
            {
                ChallengeMode targetMode = selectedChallengeMode;
                bool startingFreshNewGame = pendingNewChallengeGamePurchase;
                PlayRewardedAdForPlacement(AdPlacements.ChallengeUnlock, () =>
                {
                    pendingNewChallengeGamePurchase = false;
                    pendingAnalyticsChallengeEntry = "rewarded_ad";
                    CompleteChallengeEntryUnlock(targetMode, startingFreshNewGame);
                });
            },
            tintIconWithLabel: true);

        ProStudioModalComponents.AddSpacer(challengeEntryDialog.ContentColumn, 16f);

        challengeEntryStatusText = ProStudioModalComponents.AddBodyText(
            challengeEntryDialog,
            string.Empty,
            font,
            25f,
            ProStudioModalTheme.AmberHighlightTextColor,
            TextAlignmentOptions.Center);
        challengeEntryStatusText.fontStyle = FontStyles.Bold;

        challengeEntryDialog.RefreshLayout(true);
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
            challengeEntryCoinText.text = "500 Coins";

        challengeEntryCoinBtnRefs?.SetVariant(
            playerCoins < 500 ? ProStudioButtonVariant.DisabledSlate3D : ProStudioButtonVariant.Gold3D,
            tintIconWithLabel: false);

        if (challengeEntryStatusText != null)
            challengeEntryStatusText.text = string.Empty;
        if (challengeEntryToastRoutine != null)
        {
            StopCoroutine(challengeEntryToastRoutine);
            challengeEntryToastRoutine = null;
        }

        challengeEntryDialog?.RefreshLayout(true);
    }

    // ── Home Notice Modal ──────────────────────────────────────────────

    void BuildHomeNoticeModal(Transform canvasTr)
    {
        TMP_FontAsset font = ResolveModalFont();
        homeNoticeDialog = ProStudioModalComponents.CreateDialog(
            canvasTr,
            "HomeNoticeModal",
            font,
            ProStudioCrestOptions.Gold(ProStudioModalTheme.InfoGlyphSprite, 86f),
            showCloseX: true,
            onCloseClicked: () =>
            {
                if (homeNoticeModalObj != null) homeNoticeModalObj.SetActive(false);
            },
            defaultHeight: 500f,
            topPadding: 118,
            bottomPadding: 48);

        homeNoticeModalObj = homeNoticeDialog.RootObject;

        homeNoticeTitleText = ProStudioModalComponents.AddTitle(
            homeNoticeDialog, "Notice", font, 52f, 68f);
        ProStudioModalComponents.AddSpacer(homeNoticeDialog.ContentColumn, 20f);

        ProStudioFrostedCardRefs card = ProStudioModalComponents.AddFrostedCard(
            homeNoticeDialog, "NoticeMessageCard", new RectOffset(28, 28, 22, 22), 0f, 32f);

        GameObject rowObj = new GameObject(
            "NoticeRow",
            typeof(RectTransform),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement));
        rowObj.transform.SetParent(card.rootObj.transform, false);
        RectTransform rowRt = rowObj.GetComponent<RectTransform>();
        HorizontalLayoutGroup rowHlg = rowObj.GetComponent<HorizontalLayoutGroup>();
        rowHlg.spacing = 16f;
        rowHlg.childAlignment = TextAnchor.MiddleCenter;
        rowHlg.childControlWidth = true;
        rowHlg.childControlHeight = true;
        rowHlg.childForceExpandWidth = false;
        rowHlg.childForceExpandHeight = false;
        LayoutElement rowLe = rowObj.GetComponent<LayoutElement>();
        rowLe.preferredWidth = 640f;
        homeNoticeDialog.RegisterResponsiveWidth(rowLe, 56f);

        Sprite coinSprite = goldCoinSprite != null
            ? goldCoinSprite
            : ProStudioModalTheme.StarCoinBadgeSprite;
        homeNoticeCoinImage = ProStudioModalComponents.CreateIconChild(
            rowObj.transform, "RewardCoinIcon", coinSprite, Color.white, 50f);
        homeNoticeCoinImage.gameObject.SetActive(false);

        homeNoticeMessageText = ProStudioModalComponents.AddBodyText(
            homeNoticeDialog,
            "This feature is coming soon.",
            font,
            29f,
            ProStudioModalTheme.SkyWhiteBodyColor,
            TextAlignmentOptions.Center,
            customParent: rowObj.transform);
        LayoutElement msgLe = homeNoticeMessageText.GetComponent<LayoutElement>();
        msgLe.preferredWidth = 560f;
        homeNoticeDialog.RegisterResponsiveWidth(msgLe, 130f);
        homeNoticeDialog.RegisterRowToRebuild(rowRt);

        ProStudioModalComponents.AddSpacer(homeNoticeDialog.ContentColumn, 26f);

        ProStudioModalComponents.AddCapsuleButton(
            homeNoticeDialog,
            "NoticeCloseButton",
            ProStudioButtonVariant.Gold3D,
            "Got it",
            font,
            null,
            0f,
            38f,
            114f,
            () =>
            {
                TriggerHaptic(false);
                if (homeNoticeModalObj != null) homeNoticeModalObj.SetActive(false);
            });

        homeNoticeDialog.RefreshLayout(true);
        homeNoticeModalObj.SetActive(false);
    }

    void ShowHomeNotice(string title, string message)
    {
        if (homeNoticeModalObj == null)
            return;

        if (homeNoticeTitleText != null)
            homeNoticeTitleText.text = title;
        if (homeNoticeMessageText != null)
            homeNoticeMessageText.text = message;

        bool showCoin = title == "Free Gift";
        if (homeNoticeCoinImage != null)
            homeNoticeCoinImage.gameObject.SetActive(showCoin);
        if (homeNoticeMessageText != null)
            homeNoticeMessageText.alignment = showCoin ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center;

        if (homeNoticeDialog != null)
        {
            if (showCoin)
            {
                Sprite coinSprite = goldCoinSprite != null
                    ? goldCoinSprite
                    : ProStudioModalTheme.StarCoinBadgeSprite;
                homeNoticeDialog.SetCrestDiscPalette(ProStudioCrestVariant.WhiteFullColor);
                homeNoticeDialog.SetCrestVisual(coinSprite, Color.white);
            }
            else
            {
                homeNoticeDialog.SetCrestDiscPalette(ProStudioCrestVariant.GoldMonochrome);
                homeNoticeDialog.SetCrestVisual(
                    ProStudioModalTheme.InfoGlyphSprite, ProStudioModalTheme.DarkInkColor);
            }

            homeNoticeDialog.Open();
        }
        else
        {
            homeNoticeModalObj.SetActive(true);
            homeNoticeModalObj.transform.SetAsLastSibling();
        }
    }

    // ── Get Free Coins Modal ───────────────────────────────────────────

    void BuildGetFreeCoinsModal(Transform canvasTr)
    {
        TMP_FontAsset font = ResolveModalFont();
        Sprite coinSprite = goldCoinSprite != null
            ? goldCoinSprite
            : ProStudioModalTheme.StarCoinBadgeSprite;

        ProStudioCrestOptions crestOpts = ProStudioCrestOptions.White(coinSprite, Color.white, 98f);
        crestOpts.cornerBadgeText = "+100";
        crestOpts.cornerBadgeColor = ProStudioModalTheme.EmeraldMidColor;

        void HandleClose()
        {
            TrackAdOfferDeclined(AdPlacements.FreeCoins);
            if (getFreeCoinsModalObj != null) getFreeCoinsModalObj.SetActive(false);
        }

        getFreeCoinsDialog = ProStudioModalComponents.CreateDialog(
            canvasTr,
            "GetFreeCoinsModal",
            font,
            crestOpts,
            showCloseX: true,
            onCloseClicked: HandleClose,
            defaultHeight: 590f,
            topPadding: 118,
            bottomPadding: 44);

        getFreeCoinsModalObj = getFreeCoinsDialog.RootObject;

        ProStudioModalComponents.AddMicroBadge(
            getFreeCoinsDialog, "FREE REWARD", font, ProStudioModalTheme.AmberHighlightTextColor);
        ProStudioModalComponents.AddSpacer(getFreeCoinsDialog.ContentColumn, 14f);
        ProStudioModalComponents.AddTitle(getFreeCoinsDialog, "Get Free Coins", font, 54f, 70f);
        ProStudioModalComponents.AddSpacer(getFreeCoinsDialog.ContentColumn, 22f);

        ProStudioFrostedCardRefs rewardCard = ProStudioModalComponents.AddFrostedCard(
            getFreeCoinsDialog, "FreeCoinsRewardCard", new RectOffset(28, 28, 20, 22), 10f, 32f);

        GameObject amountRow = new GameObject(
            "AmountRow",
            typeof(RectTransform),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement));
        amountRow.transform.SetParent(rewardCard.rootObj.transform, false);
        RectTransform amountRt = amountRow.GetComponent<RectTransform>();
        HorizontalLayoutGroup amountHlg = amountRow.GetComponent<HorizontalLayoutGroup>();
        amountHlg.spacing = 14f;
        amountHlg.childAlignment = TextAnchor.MiddleCenter;
        amountHlg.childControlWidth = true;
        amountHlg.childControlHeight = true;
        amountHlg.childForceExpandWidth = false;
        amountHlg.childForceExpandHeight = false;
        amountRow.GetComponent<LayoutElement>().preferredHeight = 56f;

        ProStudioModalComponents.CreateIconChild(
            amountRow.transform, "RewardCoinIcon", coinSprite, Color.white, 50f);

        GameObject amtTxtObj = new GameObject("FreeCoinsAmount", typeof(RectTransform));
        amtTxtObj.transform.SetParent(amountRow.transform, false);
        TextMeshProUGUI amtTmp = amtTxtObj.AddComponent<TextMeshProUGUI>();
        ProStudioModalTheme.ApplyTextStyle(
            amtTmp, font, "+100 Coins", 40f, FontStyles.Bold,
            ProStudioModalTheme.AmberHighlightTextColor, TextAlignmentOptions.MidlineLeft);
        amtTmp.textWrappingMode = TextWrappingModes.NoWrap;
        getFreeCoinsDialog.RegisterRowToRebuild(amountRt);

        TextMeshProUGUI descTmp = ProStudioModalComponents.AddBodyText(
            getFreeCoinsDialog,
            "Watch a reward ad to add coins to your wallet.",
            font,
            27f,
            ProStudioModalTheme.SkyWhiteBodyColor,
            TextAlignmentOptions.Center,
            customParent: rewardCard.rootObj.transform);
        getFreeCoinsDialog.RegisterResponsiveWidth(descTmp.GetComponent<LayoutElement>(), 56f);

        ProStudioModalComponents.AddSpacer(getFreeCoinsDialog.ContentColumn, 26f);

        Sprite adIcon = videoAdIconSprite != null
            ? videoAdIconSprite
            : ProStudioModalTheme.PlayTriangleSprite;
        ProStudioModalComponents.AddCapsuleButton(
            getFreeCoinsDialog,
            "FreeCoinsRewardAdButton",
            ProStudioButtonVariant.Emerald3D,
            "Watch Reward Ad",
            font,
            adIcon,
            40f,
            36f,
            114f,
            () =>
            {
                PlayRewardedAdForPlacement(AdPlacements.FreeCoins, () =>
                {
                    AddCoins(100, EconomySources.FreeCoinsAd, "free_coins_100");
                    PlayCoinSound();
                    if (getFreeCoinsModalObj != null) getFreeCoinsModalObj.SetActive(false);
                });
            },
            tintIconWithLabel: true);

        ProStudioModalComponents.AddFooterDividerAndLink(
            getFreeCoinsDialog,
            "CloseFreeCoinsLink",
            "No Thanks",
            font,
            null,
            0f,
            0f,
            HandleClose,
            out _);

        getFreeCoinsDialog.RefreshLayout(true);
        getFreeCoinsModalObj.SetActive(false);
    }

    // ── Free Gift Panel (Welcome Gift + Milestone Progress) ────────────

    void BuildFreeGiftPanel(Transform canvasTr)
    {
        TMP_FontAsset font = ResolveModalFont();
        Sprite coinSprite = goldCoinSprite != null
            ? goldCoinSprite
            : ProStudioModalTheme.StarCoinBadgeSprite;
        Sprite headerSprite = giftIconSprite != null ? giftIconSprite : coinSprite;

        freeGiftDialog = ProStudioModalComponents.CreateDialog(
            canvasTr,
            "FreeGiftPanel",
            font,
            ProStudioCrestOptions.White(headerSprite, Color.white, 94f),
            showCloseX: true,
            onCloseClicked: OpenHomeScreen,
            defaultHeight: 620f,
            topPadding: 118,
            bottomPadding: 44);

        freeGiftPanelObj = freeGiftDialog.RootObject;

        ProStudioModalComponents.AddTitle(freeGiftDialog, "Free Gift", font, 54f, 70f);
        ProStudioModalComponents.AddSpacer(freeGiftDialog.ContentColumn, 22f);

        // Card 1: One-time Welcome Gift (collapses automatically once claimed)
        ProStudioFrostedCardRefs welcomeCard = ProStudioModalComponents.AddFrostedCard(
            freeGiftDialog, "WelcomeGiftCard", new RectOffset(26, 26, 20, 20), 16f, 32f);
        freeGiftWelcomeCardObj = welcomeCard.rootObj;

        GameObject welcomeHeader = new GameObject(
            "WelcomeHeaderRow",
            typeof(RectTransform),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement));
        welcomeHeader.transform.SetParent(welcomeCard.rootObj.transform, false);
        RectTransform welcomeHeaderRt = welcomeHeader.GetComponent<RectTransform>();
        HorizontalLayoutGroup welcomeHlg = welcomeHeader.GetComponent<HorizontalLayoutGroup>();
        welcomeHlg.spacing = 18f;
        welcomeHlg.childAlignment = TextAnchor.MiddleLeft;
        welcomeHlg.childControlWidth = true;
        welcomeHlg.childControlHeight = true;
        welcomeHlg.childForceExpandWidth = false;
        welcomeHlg.childForceExpandHeight = false;
        LayoutElement welcomeHeaderLe = welcomeHeader.GetComponent<LayoutElement>();
        welcomeHeaderLe.preferredWidth = 644f;
        freeGiftDialog.RegisterResponsiveWidth(welcomeHeaderLe, 52f);

        ProStudioModalComponents.CreateIconChild(
            welcomeHeader.transform, "WelcomeCoinIcon", coinSprite, Color.white, 64f);

        GameObject welcomeTxtCol = new GameObject(
            "WelcomeTextCol",
            typeof(RectTransform),
            typeof(VerticalLayoutGroup),
            typeof(LayoutElement));
        welcomeTxtCol.transform.SetParent(welcomeHeader.transform, false);
        VerticalLayoutGroup wColVlg = welcomeTxtCol.GetComponent<VerticalLayoutGroup>();
        wColVlg.spacing = 4f;
        wColVlg.childAlignment = TextAnchor.MiddleLeft;
        wColVlg.childControlWidth = true;
        wColVlg.childControlHeight = true;
        wColVlg.childForceExpandWidth = false;
        wColVlg.childForceExpandHeight = false;
        welcomeTxtCol.GetComponent<LayoutElement>().flexibleWidth = 1f;

        GameObject wtTitleObj = new GameObject("WelcomeTitle", typeof(RectTransform));
        wtTitleObj.transform.SetParent(welcomeTxtCol.transform, false);
        TextMeshProUGUI wtTitleTmp = wtTitleObj.AddComponent<TextMeshProUGUI>();
        ProStudioModalTheme.ApplyTextStyle(
            wtTitleTmp, font, "Welcome Gift", 32f, FontStyles.Bold,
            Color.white, TextAlignmentOptions.MidlineLeft);
        wtTitleTmp.textWrappingMode = TextWrappingModes.NoWrap;

        GameObject wtAmtObj = new GameObject("WelcomeAmount", typeof(RectTransform));
        wtAmtObj.transform.SetParent(welcomeTxtCol.transform, false);
        freeGiftWelcomeText = wtAmtObj.AddComponent<TextMeshProUGUI>();
        ProStudioModalTheme.ApplyTextStyle(
            freeGiftWelcomeText, font, "200 Coins", 26f, FontStyles.Bold,
            ProStudioModalTheme.AmberHighlightTextColor, TextAlignmentOptions.MidlineLeft);
        freeGiftWelcomeText.textWrappingMode = TextWrappingModes.NoWrap;
        freeGiftDialog.RegisterRowToRebuild(welcomeHeaderRt);

        freeGiftWelcomeBtnRefs = ProStudioModalComponents.AddCapsuleButton(
            freeGiftDialog,
            "ClaimWelcomeGift",
            ProStudioButtonVariant.Gold3D,
            "Claim 200 Coins",
            font,
            null,
            0f,
            32f,
            92f,
            ClaimWelcomeGift,
            customParent: welcomeCard.rootObj.transform);
        freeGiftWelcomeClaimButton = freeGiftWelcomeBtnRefs.button;
        freeGiftDialog.RegisterResponsiveWidth(freeGiftWelcomeBtnRefs.layoutElement, 52f);

        freeGiftWelcomeSpacerObj = ProStudioModalComponents.AddSpacer(
            freeGiftDialog.ContentColumn, 20f).gameObject;

        // Card 2: Recurring Campaign Milestone Progress
        ProStudioFrostedCardRefs milestoneCard = ProStudioModalComponents.AddFrostedCard(
            freeGiftDialog, "MilestoneGiftCard", new RectOffset(26, 26, 20, 20), 14f, 32f);
        freeGiftMilestoneCardRect = milestoneCard.rectTransform;

        GameObject mTitleObj = new GameObject("MilestoneTitle", typeof(RectTransform), typeof(LayoutElement));
        mTitleObj.transform.SetParent(milestoneCard.rootObj.transform, false);
        TextMeshProUGUI mTitleTmp = mTitleObj.AddComponent<TextMeshProUGUI>();
        ProStudioModalTheme.ApplyTextStyle(
            mTitleTmp, font, "Campaign Milestone", 34f, FontStyles.Bold,
            Color.white, TextAlignmentOptions.Center);
        mTitleTmp.textWrappingMode = TextWrappingModes.NoWrap;
        mTitleObj.GetComponent<LayoutElement>().preferredHeight = 44f;

        GameObject mRewardRow = new GameObject(
            "MilestoneRewardRow",
            typeof(RectTransform),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement));
        mRewardRow.transform.SetParent(milestoneCard.rootObj.transform, false);
        RectTransform mRewardRowRt = mRewardRow.GetComponent<RectTransform>();
        HorizontalLayoutGroup mRewardHlg = mRewardRow.GetComponent<HorizontalLayoutGroup>();
        mRewardHlg.spacing = 12f;
        mRewardHlg.childAlignment = TextAnchor.MiddleCenter;
        mRewardHlg.childControlWidth = true;
        mRewardHlg.childControlHeight = true;
        mRewardHlg.childForceExpandWidth = false;
        mRewardHlg.childForceExpandHeight = false;
        mRewardRow.GetComponent<LayoutElement>().preferredHeight = 42f;

        ProStudioModalComponents.CreateIconChild(
            mRewardRow.transform, "MilestoneCoinIcon", coinSprite, Color.white, 38f);

        GameObject mRewardTxtObj = new GameObject("MilestoneReward", typeof(RectTransform));
        mRewardTxtObj.transform.SetParent(mRewardRow.transform, false);
        freeGiftMilestoneText = mRewardTxtObj.AddComponent<TextMeshProUGUI>();
        ProStudioModalTheme.ApplyTextStyle(
            freeGiftMilestoneText, font, "Level 10 — 150 Coins", 27f, FontStyles.Bold,
            ProStudioModalTheme.AmberHighlightTextColor, TextAlignmentOptions.MidlineLeft);
        freeGiftMilestoneText.textWrappingMode = TextWrappingModes.NoWrap;
        freeGiftDialog.RegisterRowToRebuild(mRewardRowRt);

        const float progressTrackH = 26f;
        GameObject progressTrack = new GameObject(
            "MilestoneProgressBackground",
            typeof(RectTransform),
            typeof(Image),
            typeof(Mask),
            typeof(LayoutElement));
        progressTrack.transform.SetParent(milestoneCard.rootObj.transform, false);
        Image trackImg = progressTrack.GetComponent<Image>();
        ProStudioModalTheme.ApplyCapsuleSlice(trackImg, ProStudioModalTheme.CapsuleSprite, progressTrackH);
        trackImg.color = new Color(0.059f, 0.141f, 0.341f, 0.55f);
        trackImg.raycastTarget = false;
        progressTrack.GetComponent<Mask>().showMaskGraphic = true;
        LayoutElement trackLe = progressTrack.GetComponent<LayoutElement>();
        trackLe.preferredWidth = 640f;
        trackLe.preferredHeight = progressTrackH;
        freeGiftDialog.RegisterResponsiveWidth(trackLe, 52f);

        GameObject progressFill = new GameObject(
            "MilestoneProgressFill", typeof(RectTransform), typeof(Image));
        progressFill.transform.SetParent(progressTrack.transform, false);
        freeGiftProgressFill = progressFill.GetComponent<Image>();
        freeGiftProgressFill.sprite = ProStudioModalTheme.CapsuleSprite;
        freeGiftProgressFill.type = Image.Type.Filled;
        freeGiftProgressFill.fillMethod = Image.FillMethod.Horizontal;
        freeGiftProgressFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        freeGiftProgressFill.color = new Color(0.518f, 0.800f, 0.086f); // vibrant lime
        freeGiftProgressFill.raycastTarget = false;
        RectTransform fillRt = progressFill.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;

        freeGiftProgressText = ProStudioModalComponents.AddBodyText(
            freeGiftDialog,
            "0 / 10 levels",
            font,
            24f,
            ProStudioModalTheme.SkyWhiteBodyColor,
            TextAlignmentOptions.Center,
            customParent: milestoneCard.rootObj.transform);
        freeGiftDialog.RegisterResponsiveWidth(freeGiftProgressText.GetComponent<LayoutElement>(), 52f);

        freeGiftMilestoneBtnRefs = ProStudioModalComponents.AddCapsuleButton(
            freeGiftDialog,
            "ClaimMilestoneGift",
            ProStudioButtonVariant.DisabledSlate3D,
            "Locked",
            font,
            null,
            0f,
            32f,
            92f,
            ClaimMilestoneGift,
            customParent: milestoneCard.rootObj.transform);
        freeGiftMilestoneClaimButton = freeGiftMilestoneBtnRefs.button;
        freeGiftDialog.RegisterResponsiveWidth(freeGiftMilestoneBtnRefs.layoutElement, 52f);

        freeGiftPanelObj.SetActive(false);
        RefreshFreeGiftPanel();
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
        if (freeGiftWelcomeSpacerObj != null)
            freeGiftWelcomeSpacerObj.SetActive(!welcomeClaimed);

        if (freeGiftWelcomeClaimButton != null)
        {
            freeGiftWelcomeClaimButton.interactable = !welcomeClaimed;
            freeGiftWelcomeBtnRefs?.SetLabel(welcomeClaimed ? "Claimed" : "Claim 200");
            freeGiftWelcomeBtnRefs?.SetVariant(
                welcomeClaimed ? ProStudioButtonVariant.DisabledSlate3D : ProStudioButtonVariant.Gold3D);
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
            freeGiftMilestoneBtnRefs?.SetLabel(milestoneReady ? "Claim" : "Locked");
            freeGiftMilestoneBtnRefs?.SetVariant(
                milestoneReady ? ProStudioButtonVariant.Gold3D : ProStudioButtonVariant.DisabledSlate3D);
        }

        if (freeGiftNotificationDot != null)
            freeGiftNotificationDot.SetActive(!welcomeClaimed || milestoneReady);

        freeGiftDialog?.RefreshLayout(true);
    }

    // ── Daily Saturday Choice & Reward Revealed Modals ─────────────────

    void BuildDailySaturdayChoiceModal(Transform canvasTr)
    {
        TMP_FontAsset font = ResolveModalFont();
        Sprite giftSprite = giftIconSprite != null ? giftIconSprite : ProStudioModalTheme.FilledStarSprite;

        dailySaturdayDialog = ProStudioModalComponents.CreateDialog(
            canvasTr,
            "DailySaturdayChoiceModal",
            font,
            ProStudioCrestOptions.White(giftSprite, Color.white, 92f),
            showCloseX: true,
            onCloseClicked: () =>
            {
                if (dailySaturdayModalObj != null) dailySaturdayModalObj.SetActive(false);
            },
            defaultHeight: 620f,
            topPadding: 118,
            bottomPadding: 48);

        dailySaturdayModalObj = dailySaturdayDialog.RootObject;

        ProStudioModalComponents.AddMicroBadge(
            dailySaturdayDialog, "SATURDAY BONUS", font, ProStudioModalTheme.AmberHighlightTextColor);
        ProStudioModalComponents.AddSpacer(dailySaturdayDialog.ContentColumn, 14f);
        ProStudioModalComponents.AddTitle(
            dailySaturdayDialog, "Pick Your Free Booster", font, 50f, 68f);
        ProStudioModalComponents.AddSpacer(dailySaturdayDialog.ContentColumn, 10f);
        ProStudioModalComponents.AddBodyText(
            dailySaturdayDialog, "Choose one booster to unlock for gameplay.", font, 27f);
        ProStudioModalComponents.AddSpacer(dailySaturdayDialog.ContentColumn, 26f);

        GameObject choicesRow = new GameObject(
            "SaturdayChoicesRow",
            typeof(RectTransform),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement));
        choicesRow.transform.SetParent(dailySaturdayDialog.ContentColumn, false);
        RectTransform choicesRowRt = choicesRow.GetComponent<RectTransform>();
        HorizontalLayoutGroup choicesHlg = choicesRow.GetComponent<HorizontalLayoutGroup>();
        choicesHlg.spacing = 22f;
        choicesHlg.childAlignment = TextAnchor.MiddleCenter;
        choicesHlg.childControlWidth = true;
        choicesHlg.childControlHeight = true;
        choicesHlg.childForceExpandWidth = true;
        choicesHlg.childForceExpandHeight = true;
        LayoutElement choicesLe = choicesRow.GetComponent<LayoutElement>();
        choicesLe.preferredWidth = 696f;
        choicesLe.preferredHeight = 290f;
        dailySaturdayDialog.RegisterResponsiveWidth(choicesLe, 0f);

        Sprite gridChoiceSprite = gridGuideIconSprite != null ? gridGuideIconSprite : gridGuideButtonSprite;
        AddSaturdayChoiceCard(
            dailySaturdayDialog,
            choicesRow.transform,
            "SaturdayPickEraserBtn",
            font,
            eraserIconSprite,
            "+1 Eraser",
            () =>
            {
                TriggerHaptic(false);
                if (dailySaturdayModalObj != null) dailySaturdayModalObj.SetActive(false);
                GrantDailyReward(false);
            });

        AddSaturdayChoiceCard(
            dailySaturdayDialog,
            choicesRow.transform,
            "SaturdayPickGridBtn",
            font,
            gridChoiceSprite,
            "+1 Grid Guide",
            () =>
            {
                TriggerHaptic(false);
                if (dailySaturdayModalObj != null) dailySaturdayModalObj.SetActive(false);
                GrantDailyReward(true);
            });

        dailySaturdayDialog.RegisterRowToRebuild(choicesRowRt);
        dailySaturdayDialog.RefreshLayout(true);
        dailySaturdayModalObj.SetActive(false);
    }

    static void AddSaturdayChoiceCard(
        ProStudioModalDialogController dialog,
        Transform parent,
        string name,
        TMP_FontAsset font,
        Sprite iconSprite,
        string titleLabel,
        Action onClick)
    {
        GameObject optionObj = new GameObject(
            name,
            typeof(RectTransform),
            typeof(Button),
            typeof(Image),
            typeof(VerticalLayoutGroup),
            typeof(LayoutElement));
        optionObj.transform.SetParent(parent, false);

        Image bgImg = optionObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyRoundedCornerSlice(bgImg, ProStudioModalTheme.CardMaskSprite, 32f);
        bgImg.color = ProStudioModalTheme.FrostedCardFillColor;
        bgImg.raycastTarget = true;

        GameObject borderObj = new GameObject(
            "ChoiceBorder", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        borderObj.transform.SetParent(optionObj.transform, false);
        Image borderImg = borderObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyRoundedCornerSlice(
            borderImg, ProStudioModalTheme.FrostedBoxRim32Sprite, 32f);
        borderImg.color = ProStudioModalTheme.FrostedCardBorderColor;
        borderImg.raycastTarget = false;
        borderObj.GetComponent<LayoutElement>().ignoreLayout = true;
        RectTransform borderRt = borderObj.GetComponent<RectTransform>();
        borderRt.anchorMin = Vector2.zero;
        borderRt.anchorMax = Vector2.one;
        borderRt.offsetMin = Vector2.zero;
        borderRt.offsetMax = Vector2.zero;

        VerticalLayoutGroup vlg = optionObj.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(16, 16, 22, 20);
        vlg.spacing = 14f;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = false;
        vlg.childForceExpandHeight = false;

        GameObject iconPlate = new GameObject(
            "IconPlate", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        iconPlate.transform.SetParent(optionObj.transform, false);
        Image plateImg = iconPlate.GetComponent<Image>();
        plateImg.sprite = ProStudioModalTheme.CircleSprite;
        plateImg.color = Color.white;
        plateImg.raycastTarget = false;
        LayoutElement plateLe = iconPlate.GetComponent<LayoutElement>();
        plateLe.preferredWidth = 112f;
        plateLe.preferredHeight = 112f;

        GameObject iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        iconObj.transform.SetParent(iconPlate.transform, false);
        Image iconImg = iconObj.GetComponent<Image>();
        iconImg.sprite = iconSprite;
        iconImg.color = Color.white;
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;
        RectTransform iconRt = iconObj.GetComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0.5f, 0.5f);
        iconRt.anchorMax = new Vector2(0.5f, 0.5f);
        iconRt.pivot = new Vector2(0.5f, 0.5f);
        iconRt.sizeDelta = new Vector2(72f, 72f);

        GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(LayoutElement));
        titleObj.transform.SetParent(optionObj.transform, false);
        TextMeshProUGUI titleTmp = titleObj.AddComponent<TextMeshProUGUI>();
        ProStudioModalTheme.ApplyTextStyle(
            titleTmp, font, titleLabel, 30f, FontStyles.Bold,
            Color.white, TextAlignmentOptions.Center);
        titleTmp.textWrappingMode = TextWrappingModes.NoWrap;
        titleTmp.enableAutoSizing = true;
        titleTmp.fontSizeMin = 22f;
        titleTmp.fontSizeMax = 30f;
        LayoutElement titleLe = titleObj.GetComponent<LayoutElement>();
        titleLe.preferredWidth = 280f;
        titleLe.preferredHeight = 42f;

        const float pillH = 44f;
        GameObject ctaPill = new GameObject(
            "PickPill", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        ctaPill.transform.SetParent(optionObj.transform, false);
        Image ctaImg = ctaPill.GetComponent<Image>();
        ProStudioModalTheme.ApplyCapsuleSlice(ctaImg, ProStudioModalTheme.CapsuleSprite, pillH);
        ctaImg.color = ProStudioModalTheme.GoldMidColor;
        ctaImg.raycastTarget = false;
        LayoutElement ctaLe = ctaPill.GetComponent<LayoutElement>();
        ctaLe.preferredWidth = 220f;
        ctaLe.preferredHeight = pillH;

        GameObject ctaTxtObj = new GameObject("PickText", typeof(RectTransform));
        ctaTxtObj.transform.SetParent(ctaPill.transform, false);
        TextMeshProUGUI ctaTmp = ctaTxtObj.AddComponent<TextMeshProUGUI>();
        ProStudioModalTheme.ApplyTextStyle(
            ctaTmp, font, "Tap to Claim", 22f, FontStyles.Bold,
            ProStudioModalTheme.DarkInkColor, TextAlignmentOptions.Center);
        ctaTmp.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform ctaTxtRt = ctaTmp.rectTransform;
        ctaTxtRt.anchorMin = Vector2.zero;
        ctaTxtRt.anchorMax = Vector2.one;
        ctaTxtRt.offsetMin = Vector2.zero;
        ctaTxtRt.offsetMax = Vector2.zero;

        Button btn = optionObj.GetComponent<Button>();
        btn.targetGraphic = bgImg;
        btn.onClick.AddListener(() => onClick?.Invoke());
        dialog.RegisterRowToRebuild(optionObj.GetComponent<RectTransform>());
    }

    void BuildDailyRewardRevealedModal(Transform canvasTr)
    {
        TMP_FontAsset font = ResolveModalFont();
        Sprite defaultSprite = goldCoinSprite != null
            ? goldCoinSprite
            : ProStudioModalTheme.StarCoinBadgeSprite;

        dailyRewardRevealedDialog = ProStudioModalComponents.CreateDialog(
            canvasTr,
            "DailyRewardRevealedModal",
            font,
            ProStudioCrestOptions.White(defaultSprite, Color.white, 96f),
            showCloseX: false,
            onCloseClicked: null,
            defaultHeight: 540f,
            topPadding: 118,
            bottomPadding: 48);

        dailyRewardRevealedModalObj = dailyRewardRevealedDialog.RootObject;
        if (dailyRewardRevealedDialog.CrestRect != null)
        {
            Transform iconTr = dailyRewardRevealedDialog.CrestRect.Find("CrestInnerDisc/CrestGlyph");
            if (iconTr != null)
                dailyRewardModalIconImage = iconTr.GetComponent<Image>();
        }

        ProStudioModalComponents.AddMicroBadge(
            dailyRewardRevealedDialog,
            "DAILY REWARD CLAIMED",
            font,
            ProStudioModalTheme.AmberHighlightTextColor);
        ProStudioModalComponents.AddSpacer(dailyRewardRevealedDialog.ContentColumn, 14f);

        dailyRewardModalTitleText = ProStudioModalComponents.AddTitle(
            dailyRewardRevealedDialog, "+100 Coins", font, 56f, 74f);
        ProStudioModalComponents.AddSpacer(dailyRewardRevealedDialog.ContentColumn, 10f);

        dailyRewardModalSubtitleText = ProStudioModalComponents.AddBodyText(
            dailyRewardRevealedDialog, string.Empty, font, 28f);
        ProStudioModalComponents.AddSpacer(dailyRewardRevealedDialog.ContentColumn, 34f);

        ProStudioModalComponents.AddCapsuleButton(
            dailyRewardRevealedDialog,
            "AwesomeBtn",
            ProStudioButtonVariant.Gold3D,
            "Awesome!",
            font,
            null,
            0f,
            40f,
            128f,
            () =>
            {
                TriggerHaptic(false);
                if (dailyRewardRevealedModalObj != null) dailyRewardRevealedModalObj.SetActive(false);
            });

        dailyRewardRevealedDialog.RefreshLayout(true);
        dailyRewardRevealedModalObj.SetActive(false);
    }

    void ShowDailyRewardRevealedModal(string title, string subtitle, Sprite sprite, bool isCoinReward)
    {
        if (dailyRewardRevealedModalObj == null)
            return;

        if (dailyRewardModalTitleText != null)
            dailyRewardModalTitleText.text = title;
        if (dailyRewardModalSubtitleText != null)
            dailyRewardModalSubtitleText.text = subtitle;
        if (dailyRewardRevealedDialog != null)
        {
            dailyRewardRevealedDialog.SetCrestVisual(sprite, Color.white);
            dailyRewardRevealedDialog.Open();
        }
        else
        {
            if (dailyRewardModalIconImage != null)
                dailyRewardModalIconImage.sprite = sprite;
            dailyRewardRevealedModalObj.SetActive(true);
            dailyRewardRevealedModalObj.transform.SetAsLastSibling();
        }
    }

    // ── Profile Modals (Info / Rate Us / Write Us + Toast) ─────────────

    void BuildProfileModals(Transform parent)
    {
        TMP_FontAsset font = ResolveModalFont();

        // 1. Shared Info Modal
        profileInfoDialog = ProStudioModalComponents.CreateDialog(
            parent,
            "ProfileInfoModal",
            font,
            ProStudioCrestOptions.Gold(ProStudioModalTheme.InfoGlyphSprite, 86f),
            showCloseX: true,
            onCloseClicked: () =>
            {
                if (profileInfoModalObj != null) profileInfoModalObj.SetActive(false);
            },
            defaultHeight: 580f,
            topPadding: 118,
            bottomPadding: 48);

        profileInfoModalObj = profileInfoDialog.RootObject;
        profileInfoTitleText = ProStudioModalComponents.AddTitle(
            profileInfoDialog, "Info", font, 52f, 68f);
        ProStudioModalComponents.AddSpacer(profileInfoDialog.ContentColumn, 20f);

        ProStudioFrostedCardRefs infoCard = ProStudioModalComponents.AddFrostedCard(
            profileInfoDialog, "InfoBodyCard", new RectOffset(28, 28, 22, 22), 0f, 32f);
        profileInfoBodyText = ProStudioModalComponents.AddBodyText(
            profileInfoDialog,
            string.Empty,
            font,
            27f,
            ProStudioModalTheme.SkyWhiteBodyColor,
            TextAlignmentOptions.TopLeft,
            customParent: infoCard.rootObj.transform);
        profileInfoDialog.RegisterResponsiveWidth(
            profileInfoBodyText.GetComponent<LayoutElement>(), 56f);

        ProStudioModalComponents.AddSpacer(profileInfoDialog.ContentColumn, 30f);
        ProStudioModalComponents.AddCapsuleButton(
            profileInfoDialog,
            "InfoCloseBtn",
            ProStudioButtonVariant.Gold3D,
            "Got It",
            font,
            null,
            0f,
            38f,
            122f,
            () =>
            {
                TriggerHaptic(false);
                if (profileInfoModalObj != null) profileInfoModalObj.SetActive(false);
            });
        profileInfoDialog.RefreshLayout(true);
        profileInfoModalObj.SetActive(false);

        // 2. Interactive 5-Star Rate Us Modal
        ProStudioCrestOptions rateCrestOpts = new ProStudioCrestOptions
        {
            variant = ProStudioCrestVariant.RoyalBlueFullColor,
            iconSprite = winStarSprite != null ? winStarSprite : ProStudioModalTheme.FilledStarSprite,
            iconTint = Color.white,
            iconSize = 94f
        };
        profileRateDialog = ProStudioModalComponents.CreateDialog(
            parent,
            "ProfileRateModal",
            font,
            rateCrestOpts,
            showCloseX: true,
            onCloseClicked: () =>
            {
                if (profileRateModalObj != null) profileRateModalObj.SetActive(false);
            },
            defaultHeight: 540f,
            topPadding: 118,
            bottomPadding: 48);

        profileRateModalObj = profileRateDialog.RootObject;
        ProStudioModalComponents.AddTitle(profileRateDialog, "Rate Us", font, 54f, 70f);
        ProStudioModalComponents.AddSpacer(profileRateDialog.ContentColumn, 10f);
        ProStudioModalComponents.AddBodyText(
            profileRateDialog,
            "Enjoying Snake Puzzle? Tap a star to rate your experience!",
            font,
            27f);
        ProStudioModalComponents.AddSpacer(profileRateDialog.ContentColumn, 24f);

        ProStudioFrostedCardRefs starsCard = ProStudioModalComponents.AddFrostedCard(
            profileRateDialog, "RateStarsCard", new RectOffset(20, 20, 18, 18), 0f, 32f);

        GameObject starsRow = new GameObject(
            "RateStarsRow",
            typeof(RectTransform),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement));
        starsRow.transform.SetParent(starsCard.rootObj.transform, false);
        RectTransform starsRt = starsRow.GetComponent<RectTransform>();
        HorizontalLayoutGroup starsLayout = starsRow.GetComponent<HorizontalLayoutGroup>();
        starsLayout.childAlignment = TextAnchor.MiddleCenter;
        starsLayout.spacing = 18f;
        starsLayout.childControlWidth = false;
        starsLayout.childControlHeight = false;
        LayoutElement starsRowLe = starsRow.GetComponent<LayoutElement>();
        starsRowLe.preferredWidth = 540f;
        starsRowLe.preferredHeight = 90f;

        Sprite starSprite = winStarSprite != null ? winStarSprite : ProStudioModalTheme.FilledStarSprite;
        for (int i = 0; i < 5; i++)
        {
            int starValue = i + 1;
            GameObject starBtn = new GameObject(
                $"RateStar_{starValue}", typeof(RectTransform), typeof(Button), typeof(Image));
            starBtn.transform.SetParent(starsRow.transform, false);
            starBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(84f, 84f);
            Image starImg = starBtn.GetComponent<Image>();
            starImg.sprite = starSprite;
            starImg.color = new Color(1f, 1f, 1f, 0.30f);
            starImg.preserveAspect = true;
            profileRateStarImages[i] = starImg;

            starBtn.GetComponent<Button>().onClick.AddListener(() =>
            {
                TriggerHaptic(false);
                profileSelectedRating = starValue;
                RefreshRateStarsVisual();
            });
        }
        profileRateDialog.RegisterRowToRebuild(starsRt);

        ProStudioModalComponents.AddSpacer(profileRateDialog.ContentColumn, 26f);
        ProStudioModalComponents.AddCapsuleButton(
            profileRateDialog,
            "SubmitRateBtn",
            ProStudioButtonVariant.Gold3D,
            "Submit Rating",
            font,
            null,
            0f,
            38f,
            114f,
            () =>
            {
                TriggerHaptic(false);
                if (profileSelectedRating > 0)
                {
                    PlayerPrefs.SetInt("Profile_UserRating", profileSelectedRating);
                    PlayerPrefs.Save();
                }
                if (profileRateModalObj != null) profileRateModalObj.SetActive(false);
                ShowProfileToast(profileSelectedRating > 0
                    ? $"Thanks for rating {profileSelectedRating}*!"
                    : "Thanks for your feedback!");
            });
        profileRateDialog.RefreshLayout(true);
        profileRateModalObj.SetActive(false);

        // 3. Write Us Modal with Styled TMP_InputField
        profileWriteDialog = ProStudioModalComponents.CreateDialog(
            parent,
            "ProfileWriteModal",
            font,
            ProStudioCrestOptions.Gold(ProStudioModalTheme.MailEnvelopeSprite, 86f),
            showCloseX: true,
            onCloseClicked: () =>
            {
                if (profileWriteModalObj != null) profileWriteModalObj.SetActive(false);
            },
            defaultHeight: 650f,
            topPadding: 118,
            bottomPadding: 48);

        profileWriteModalObj = profileWriteDialog.RootObject;
        ProStudioModalComponents.AddTitle(profileWriteDialog, "Write Us", font, 54f, 70f);
        ProStudioModalComponents.AddSpacer(profileWriteDialog.ContentColumn, 10f);
        ProStudioModalComponents.AddBodyText(
            profileWriteDialog,
            "Have a question, bug report, or feedback? Send us a message.",
            font,
            26f);
        ProStudioModalComponents.AddSpacer(profileWriteDialog.ContentColumn, 22f);

        GameObject inputObj = new GameObject(
            "FeedbackInputField",
            typeof(RectTransform),
            typeof(Image),
            typeof(TMP_InputField),
            typeof(LayoutElement));
        inputObj.transform.SetParent(profileWriteDialog.ContentColumn, false);
        Image inputBg = inputObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyRoundedCornerSlice(inputBg, ProStudioModalTheme.CardMaskSprite, 28f);
        inputBg.color = new Color(0.039f, 0.086f, 0.220f, 0.56f);
        LayoutElement inputLe = inputObj.GetComponent<LayoutElement>();
        inputLe.preferredWidth = 696f;
        inputLe.preferredHeight = 230f;
        profileWriteDialog.RegisterResponsiveWidth(inputLe, 0f);

        GameObject inputBorderObj = new GameObject(
            "InputBorder", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        inputBorderObj.transform.SetParent(inputObj.transform, false);
        Image inputBorderImg = inputBorderObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyRoundedCornerSlice(
            inputBorderImg, ProStudioModalTheme.FrostedBoxRim32Sprite, 28f);
        inputBorderImg.color = new Color(1f, 1f, 1f, 0.34f);
        inputBorderImg.raycastTarget = false;
        inputBorderObj.GetComponent<LayoutElement>().ignoreLayout = true;
        RectTransform inputBorderRt = inputBorderObj.GetComponent<RectTransform>();
        inputBorderRt.anchorMin = Vector2.zero;
        inputBorderRt.anchorMax = Vector2.one;
        inputBorderRt.offsetMin = Vector2.zero;
        inputBorderRt.offsetMax = Vector2.zero;

        GameObject textArea = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
        textArea.transform.SetParent(inputObj.transform, false);
        RectTransform areaRt = textArea.GetComponent<RectTransform>();
        areaRt.anchorMin = Vector2.zero;
        areaRt.anchorMax = Vector2.one;
        areaRt.offsetMin = new Vector2(24f, 18f);
        areaRt.offsetMax = new Vector2(-24f, -18f);

        GameObject phObj = new GameObject("Placeholder", typeof(RectTransform));
        phObj.transform.SetParent(textArea.transform, false);
        TextMeshProUGUI phTmp = phObj.AddComponent<TextMeshProUGUI>();
        ProStudioModalTheme.ApplyTextStyle(
            phTmp, font, "Type your message here...", 26f, FontStyles.Normal,
            new Color(0.729f, 0.902f, 0.992f, 0.65f), TextAlignmentOptions.TopLeft);
        phTmp.textWrappingMode = TextWrappingModes.Normal;
        RectTransform phRt = phTmp.rectTransform;
        phRt.anchorMin = Vector2.zero;
        phRt.anchorMax = Vector2.one;
        phRt.sizeDelta = Vector2.zero;

        GameObject valObj = new GameObject("Text", typeof(RectTransform));
        valObj.transform.SetParent(textArea.transform, false);
        TextMeshProUGUI valTmp = valObj.AddComponent<TextMeshProUGUI>();
        ProStudioModalTheme.ApplyTextStyle(
            valTmp, font, string.Empty, 26f, FontStyles.Normal,
            Color.white, TextAlignmentOptions.TopLeft);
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
        profileFeedbackInput.caretColor = ProStudioModalTheme.AmberHighlightTextColor;
        profileFeedbackInput.selectionColor = new Color(0.220f, 0.741f, 0.973f, 0.30f);

        ProStudioModalComponents.AddSpacer(profileWriteDialog.ContentColumn, 24f);
        ProStudioModalComponents.AddCapsuleButton(
            profileWriteDialog,
            "SendFeedbackBtn",
            ProStudioButtonVariant.Gold3D,
            "Send Message",
            font,
            null,
            0f,
            38f,
            114f,
            () =>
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
                if (profileWriteModalObj != null) profileWriteModalObj.SetActive(false);
                ShowProfileToast("Message sent! Support will reply soon.");
            });

        profileWriteDialog.RefreshLayout(true);
        profileWriteModalObj.SetActive(false);

        // 4. Profile Confirmation Toast
        const float toastH = 76f;
        profileToastObj = new GameObject("ProfileToast", typeof(RectTransform));
        profileToastObj.transform.SetParent(parent, false);
        RectTransform toastRt = profileToastObj.GetComponent<RectTransform>();
        toastRt.anchorMin = new Vector2(0.5f, 0f);
        toastRt.anchorMax = new Vector2(0.5f, 0f);
        toastRt.pivot = new Vector2(0.5f, 0f);
        toastRt.anchoredPosition = new Vector2(0f, 196f);
        toastRt.sizeDelta = new Vector2(680f, toastH);

        const float ptPad = toastH * 0.5f;
        GameObject ptShadowObj = new GameObject("ProfileToastSoftShadow", typeof(RectTransform), typeof(Image));
        ptShadowObj.transform.SetParent(profileToastObj.transform, false);
        Image ptShadowImg = ptShadowObj.GetComponent<Image>();
        ProStudioModalTheme.ApplySoftCapsuleShadowSlice(ptShadowImg, toastH * 2.0f);
        ptShadowImg.color = new Color(0.004f, 0.016f, 0.080f, 0.36f);
        ptShadowImg.raycastTarget = false;
        RectTransform ptShadowRt = ptShadowObj.GetComponent<RectTransform>();
        ptShadowRt.anchorMin = Vector2.zero;
        ptShadowRt.anchorMax = Vector2.one;
        ptShadowRt.offsetMin = new Vector2(-ptPad, -ptPad - 6f);
        ptShadowRt.offsetMax = new Vector2(ptPad, ptPad - 6f);

        GameObject ptBgObj = new GameObject("ProfileToastBg", typeof(RectTransform), typeof(Image));
        ptBgObj.transform.SetParent(profileToastObj.transform, false);
        Image toastBg = ptBgObj.GetComponent<Image>();
        ProStudioModalTheme.ApplyCapsuleSlice(toastBg, ProStudioModalTheme.CapsuleSprite, toastH);
        toastBg.color = new Color(0.059f, 0.090f, 0.165f, 0.96f);
        toastBg.raycastTarget = false;
        RectTransform ptBgRt = ptBgObj.GetComponent<RectTransform>();
        ptBgRt.anchorMin = Vector2.zero;
        ptBgRt.anchorMax = Vector2.one;
        ptBgRt.offsetMin = Vector2.zero;
        ptBgRt.offsetMax = Vector2.zero;

        GameObject ptObj = new GameObject("ProfileToastText", typeof(RectTransform));
        ptObj.transform.SetParent(profileToastObj.transform, false);
        profileToastText = ptObj.AddComponent<TextMeshProUGUI>();
        ProStudioModalTheme.ApplyTextStyle(
            profileToastText, font, string.Empty, 26f, FontStyles.Bold,
            Color.white, TextAlignmentOptions.Center);
        profileToastText.textWrappingMode = TextWrappingModes.NoWrap;
        profileToastText.raycastTarget = false;
        RectTransform ptRt = ptObj.GetComponent<RectTransform>();
        ptRt.anchorMin = Vector2.zero;
        ptRt.anchorMax = Vector2.one;
        ptRt.offsetMin = new Vector2(20f, 0f);
        ptRt.offsetMax = new Vector2(-20f, 0f);
        profileToastObj.SetActive(false);
    }

    void RefreshRateStarsVisual()
    {
        Color amber = ProStudioModalTheme.GoldMidColor;
        Color inactive = new Color(1f, 1f, 1f, 0.30f);
        for (int i = 0; i < profileRateStarImages.Length; i++)
        {
            if (profileRateStarImages[i] != null)
                profileRateStarImages[i].color = (i + 1) <= profileSelectedRating ? amber : inactive;
        }
    }
}
