using System;
using System.Collections.Generic;

namespace SnakeEscape.Application
{
    public enum AnalyticsProgressionStatus
    {
        Start,
        Complete,
        Fail,
        Retry
    }

    public enum AnalyticsResourceFlowType
    {
        Source,
        Sink
    }

    public enum AdFormat
    {
        Banner,
        Rewarded,
        Interstitial
    }

    public enum AdFunnelStage
    {
        Request,
        Loaded,
        LoadFailed,
        OfferShown,
        Started,
        Completed,
        ClosedEarly,
        Declined,
        BannerShown,
        BannerClicked
    }

    /// <summary>
    /// Canonical event names shared across gameplay hooks, ad mediation adapters, and tests.
    /// </summary>
    public static class AnalyticsEvents
    {
        public const string AppSessionStart = "app_session_start";
        public const string LevelStart = "level_start";
        public const string LevelComplete = "level_complete";
        public const string LevelFail = "level_fail";
        public const string LevelRetry = "level_retry";
        public const string LevelRevive = "level_revive";

        public const string ChallengeEntryPrompt = "challenge_entry_prompt";
        public const string ChallengeStart = "challenge_start";
        public const string ChallengeComplete = "challenge_complete";
        public const string ChallengeFail = "challenge_fail";

        public const string EconomyEarn = "economy_earn";
        public const string EconomySpend = "economy_spend";
        public const string BoosterUsed = "booster_used";

        public const string AdRequest = "ad_request";
        public const string AdLoaded = "ad_loaded";
        public const string AdLoadFailed = "ad_load_failed";
        public const string AdOfferShown = "ad_offer_shown";
        public const string AdStarted = "ad_started";
        public const string AdRewardedCompleted = "ad_rewarded_completed";
        public const string AdClosedEarly = "ad_closed_early";
        public const string AdOfferDeclined = "ad_offer_declined";
        public const string AdImpressionRevenue = "ad_impression_revenue";
        public const string BannerAdShown = "banner_ad_shown";
        public const string BannerAdClick = "banner_ad_click";

        public const string TutorialStep = "tutorial_step";
        public const string DailyRewardClaimed = "daily_reward_claimed";
        public const string SettingsToggled = "settings_toggled";
        public const string HelpOpened = "help_opened";
        public const string CmpConsentResult = "cmp_consent_result";
    }

    /// <summary>
    /// Canonical parameter keys attached to analytics events.
    /// </summary>
    public static class AnalyticsParams
    {
        public const string AppVersion = "app_version";
        public const string Platform = "platform";
        public const string CurrentLevel = "current_level";
        public const string CoinBalance = "coin_balance";
        public const string SoundEnabled = "sound_enabled";
        public const string HapticsEnabled = "haptics_enabled";
        public const string Mode = "mode";
        public const string IsChallenge = "is_challenge";
        public const string IsFirstLaunch = "is_first_launch";

        public const string LevelNumber = "level_number";
        public const string Source = "source";
        public const string EntryMethod = "entry_method";
        public const string ChallengeMode = "challenge_mode";
        public const string PatternIndex = "pattern_index";
        public const string InitialSnakes = "initial_snakes";
        public const string IsTimed = "is_timed";
        public const string DurationSec = "duration_sec";
        public const string ElapsedSec = "elapsed_sec";
        public const string TimeRemainingSec = "time_remaining_sec";
        public const string HeartsLeft = "hearts_left";
        public const string HeartsLost = "hearts_lost";
        public const string CoinsEarned = "coins_earned";
        public const string TimerRemoved = "timer_removed";
        public const string FailReason = "fail_reason";
        public const string SnakesRemaining = "snakes_remaining";
        public const string SnakesClearedPct = "snakes_cleared_pct";
        public const string ReviveMethod = "revive_method";
        public const string RequirePayment = "require_payment";

        public const string Amount = "amount";
        public const string Sink = "sink";
        public const string BalanceAfter = "balance_after";
        public const string BoosterType = "booster_type";
        public const string LevelOrModeId = "level_or_mode_id";
        public const string WasFree = "was_free";

        public const string AdFormat = "ad_format";
        public const string Placement = "placement";
        public const string LoadTimeMs = "load_time_ms";
        public const string ErrorCode = "error_code";
        public const string ErrorMessage = "error_message";
        public const string RewardGranted = "reward_granted";
        public const string MediationPlatform = "mediation_platform";
        public const string WinningNetwork = "winning_network";
        public const string AdUnitId = "ad_unit_id";
        public const string RevenueUsd = "revenue_usd";
        public const string Currency = "currency";
        public const string Precision = "precision";

        public const string StepId = "step_id";
        public const string DayOfMonth = "day_of_month";
        public const string StreakCount = "streak_count";
        public const string RewardChoice = "reward_choice";
        public const string Setting = "setting";
        public const string Enabled = "enabled";
        public const string Entry = "entry";
        public const string ArticleId = "article_id";
        public const string ConsentGranted = "consent_granted";
        public const string Regulation = "regulation";
    }

    public static class AdPlacements
    {
        public const string DoubleCoins = "double_coins";
        public const string ReviveLife = "revive_life";
        public const string HintRefill = "hint_refill";
        public const string GridRefill = "grid_refill";
        public const string RemoveTimer = "remove_timer";
        public const string FreeCoins = "free_coins";
        public const string ChallengeUnlock = "challenge_unlock";
        public const string EraserRefill = "eraser_refill";
        public const string GameplayBanner = "gameplay_banner";
    }

    public static class EconomySources
    {
        public const string LevelClear = "level_clear";
        public const string DoubleCoinsAd = "double_coins_ad";
        public const string ChallengeClear = "challenge_clear";
        public const string DailyCalendar = "daily_calendar";
        public const string DailyStreakBonus = "daily_streak_bonus";
        public const string WelcomeGift = "welcome_gift";
        public const string MilestoneGift = "milestone_gift";
        public const string FreeCoinsAd = "free_coins_ad";
        public const string Other = "other";
    }

    public static class EconomySinks
    {
        public const string Hint3Pack500 = "hint_3pack_500";
        public const string Grid100 = "grid_100";
        public const string Eraser100 = "eraser_100";
        public const string Revive150 = "revive_150";
        public const string ChallengeUnlock500 = "challenge_unlock_500";
    }

    /// <summary>
    /// Normalized Impression-Level Revenue Data (ILRD) emitted by an ad mediation SDK
    /// (e.g., AppLovin MAX, Unity LevelPlay, Google AdMob Mediation).
    /// </summary>
    public readonly struct AdImpressionRevenueData
    {
        public string MediationPlatform { get; }
        public string WinningNetwork { get; }
        public string AdUnitId { get; }
        public string Placement { get; }
        public AdFormat Format { get; }
        public double RevenueUsd { get; }
        public string Currency { get; }
        public string Precision { get; }

        public AdImpressionRevenueData(
            string mediationPlatform,
            string winningNetwork,
            string adUnitId,
            string placement,
            AdFormat format,
            double revenueUsd,
            string currency = "USD",
            string precision = "estimated")
        {
            MediationPlatform = string.IsNullOrEmpty(mediationPlatform) ? "unknown" : mediationPlatform;
            WinningNetwork = string.IsNullOrEmpty(winningNetwork) ? "unknown" : winningNetwork;
            AdUnitId = adUnitId ?? string.Empty;
            Placement = placement ?? string.Empty;
            Format = format;
            RevenueUsd = revenueUsd < 0d || double.IsNaN(revenueUsd) || double.IsInfinity(revenueUsd) ? 0d : revenueUsd;
            Currency = string.IsNullOrEmpty(currency) ? "USD" : currency;
            Precision = string.IsNullOrEmpty(precision) ? "estimated" : precision;
        }

        public Dictionary<string, object> ToParameters()
        {
            return new Dictionary<string, object>
            {
                { AnalyticsParams.MediationPlatform, MediationPlatform },
                { AnalyticsParams.WinningNetwork, WinningNetwork },
                { AnalyticsParams.AdUnitId, AdUnitId },
                { AnalyticsParams.Placement, Placement },
                { AnalyticsParams.AdFormat, Format.ToString().ToLowerInvariant() },
                { AnalyticsParams.RevenueUsd, RevenueUsd },
                { AnalyticsParams.Currency, Currency },
                { AnalyticsParams.Precision, Precision }
            };
        }
    }

    /// <summary>
    /// Result delivered when a rewarded ad placement attempt finishes or fails.
    /// </summary>
    public readonly struct RewardedAdShowResult
    {
        public bool RewardGranted { get; }
        public bool ClosedEarly { get; }
        public string Placement { get; }
        public string ErrorMessage { get; }
        public AdImpressionRevenueData? ImpressionRevenue { get; }

        public RewardedAdShowResult(
            bool rewardGranted,
            bool closedEarly,
            string placement,
            string errorMessage = null,
            AdImpressionRevenueData? impressionRevenue = null)
        {
            RewardGranted = rewardGranted;
            ClosedEarly = closedEarly;
            Placement = placement ?? string.Empty;
            ErrorMessage = errorMessage;
            ImpressionRevenue = impressionRevenue;
        }

        public static RewardedAdShowResult Succeeded(string placement, AdImpressionRevenueData? ilrd = null)
            => new RewardedAdShowResult(true, false, placement, null, ilrd);

        public static RewardedAdShowResult Cancelled(string placement, string errorMessage = null, AdImpressionRevenueData? ilrd = null)
            => new RewardedAdShowResult(false, true, placement, errorMessage, ilrd);

        public static RewardedAdShowResult Failed(string placement, string errorMessage)
            => new RewardedAdShowResult(false, false, placement, errorMessage, null);
    }

    /// <summary>
    /// Optional event source implemented by live mediation banner or rewarded adapters
    /// to forward winning-bid ILRD payloads directly into analytics.
    /// </summary>
    public interface IAdMediationRevenueSource
    {
        event Action<AdImpressionRevenueData> OnImpressionRevenue;
    }

    /// <summary>
    /// Mediation-ready abstraction for full-screen rewarded placements.
    /// Implement for AppLovin MAX, Unity LevelPlay, or AdMob Mediation without changing UI or GameManager logic.
    /// </summary>
    public interface IRewardedAdProvider : IAdMediationRevenueSource
    {
        event Action<string> OnAdRequested;
        event Action<string, double> OnAdLoaded;
        event Action<string, string, string, double> OnAdLoadFailed;
        event Action<string> OnAdStarted;

        bool IsRewardedReady(string placement);
        void LoadRewarded(string placement);
        void ShowRewarded(string placement, Action<RewardedAdShowResult> onCompleted);
    }

    /// <summary>
    /// Vendor-independent analytics contract dispatching gameplay, economy, and ad mediation telemetry.
    /// </summary>
    public interface IAnalyticsService
    {
        bool ConsentGranted { get; }

        void Initialize();
        void SetConsent(bool granted, string regulation = "GDPR");
        void TrackEvent(string eventName, IReadOnlyDictionary<string, object> parameters = null);
        void TrackProgression(
            AnalyticsProgressionStatus status,
            string mode,
            string levelOrModeId,
            IReadOnlyDictionary<string, object> parameters = null);
        void TrackResource(
            AnalyticsResourceFlowType flowType,
            string currency,
            int amount,
            string itemType,
            string itemId,
            int balanceAfter,
            IReadOnlyDictionary<string, object> parameters = null);
        void TrackAdFunnel(
            AdFunnelStage stage,
            AdFormat format,
            string placement,
            IReadOnlyDictionary<string, object> parameters = null);
        void TrackAdImpressionRevenue(AdImpressionRevenueData impressionRevenue);
    }

    /// <summary>
    /// Shared canonical event-name mapping helpers used by generic analytics backends and tests.
    /// </summary>
    public static class AnalyticsEventNameMapper
    {
        public static string FromAdFunnelStage(AdFunnelStage stage)
        {
            switch (stage)
            {
                case AdFunnelStage.Request: return AnalyticsEvents.AdRequest;
                case AdFunnelStage.Loaded: return AnalyticsEvents.AdLoaded;
                case AdFunnelStage.LoadFailed: return AnalyticsEvents.AdLoadFailed;
                case AdFunnelStage.OfferShown: return AnalyticsEvents.AdOfferShown;
                case AdFunnelStage.Started: return AnalyticsEvents.AdStarted;
                case AdFunnelStage.Completed: return AnalyticsEvents.AdRewardedCompleted;
                case AdFunnelStage.ClosedEarly: return AnalyticsEvents.AdClosedEarly;
                case AdFunnelStage.Declined: return AnalyticsEvents.AdOfferDeclined;
                case AdFunnelStage.BannerShown: return AnalyticsEvents.BannerAdShown;
                case AdFunnelStage.BannerClicked: return AnalyticsEvents.BannerAdClick;
                default: return string.Empty;
            }
        }

        public static string FromProgression(AnalyticsProgressionStatus status, bool isChallenge)
        {
            switch (status)
            {
                case AnalyticsProgressionStatus.Start:
                    return isChallenge ? AnalyticsEvents.ChallengeStart : AnalyticsEvents.LevelStart;
                case AnalyticsProgressionStatus.Complete:
                    return isChallenge ? AnalyticsEvents.ChallengeComplete : AnalyticsEvents.LevelComplete;
                case AnalyticsProgressionStatus.Fail:
                    return isChallenge ? AnalyticsEvents.ChallengeFail : AnalyticsEvents.LevelFail;
                case AnalyticsProgressionStatus.Retry:
                    return AnalyticsEvents.LevelRetry;
                default:
                    return string.Empty;
            }
        }

        public static string FromResourceFlow(AnalyticsResourceFlowType flowType)
        {
            return flowType == AnalyticsResourceFlowType.Sink
                ? AnalyticsEvents.EconomySpend
                : AnalyticsEvents.EconomyEarn;
        }
    }
}
