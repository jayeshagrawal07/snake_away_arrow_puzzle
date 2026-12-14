using System;
using System.Collections;
using System.Collections.Generic;
using SnakeEscape.Application;
using UnityEngine;

namespace SnakeEscape.Integrations
{
    /// <summary>
    /// AppLovin MAX mediation adapter implementing both <see cref="IBannerAdProvider"/> and
    /// <see cref="IRewardedAdProvider"/> for unified real-time bidding ("ad pooling"),
    /// built-in Google UMP Consent Flow, and Impression-Level Revenue Data (ILRD) forwarding.
    /// Automatically activates when the AppLovin MAX Unity Plugin is installed.
    /// </summary>
    public sealed class AppLovinMaxMediationService : IBannerAdProvider, IRewardedAdProvider, IDisposable
    {
        private bool hasConsent = true;

#if APPLOVIN_MAX_ENABLED
        private readonly MonoBehaviour coroutineHost;
        private readonly MonetizationSdkConfig config;
        private readonly string bannerAdUnitId;
        private readonly string rewardedAdUnitId;
        private bool isSdkInitialized;
        private bool isSdkInitializing;
        private bool bannerCreated;
        private bool pendingBannerLoad;
        private bool bannerVisibleRequested;
        private bool rewardedInitialized;
        private int rewardedRetryAttempt;
        private float rewardedLoadStartTime = -1f;
        private Coroutine rewardedRetryCoroutine;

        private string activeRewardedPlacement = string.Empty;
        private string pendingRewardedLoadPlacement = string.Empty;
        private Action<RewardedAdShowResult> activeShowCallback;
        private bool rewardEarnedForActiveShow;

        public event Action<string> OnAdRequested;
        public event Action<string, double> OnAdLoaded;
        public event Action<string, string, string, double> OnAdLoadFailed;
        public event Action<string> OnAdStarted;
        public event Action<AdImpressionRevenueData> OnImpressionRevenue;
        public event Action<bool> OnCmpConsentUpdated;
#else
        public event Action<string> OnAdRequested { add { } remove { } }
        public event Action<string, double> OnAdLoaded { add { } remove { } }
        public event Action<string, string, string, double> OnAdLoadFailed { add { } remove { } }
        public event Action<string> OnAdStarted { add { } remove { } }
        public event Action<AdImpressionRevenueData> OnImpressionRevenue { add { } remove { } }
        public event Action<bool> OnCmpConsentUpdated { add { } remove { } }
#endif

        public AppLovinMaxMediationService(
            MonoBehaviour coroutineHost,
            MonetizationSdkConfig config,
            bool initialConsent = true)
        {
            if (config == null)
                throw new ArgumentNullException(nameof(config));

            hasConsent = initialConsent;
#if APPLOVIN_MAX_ENABLED
            this.coroutineHost = coroutineHost;
            this.config = config;
            RuntimePlatform platform = UnityEngine.Application.platform;
            bannerAdUnitId = config.GetBannerAdUnitId(platform);
            rewardedAdUnitId = config.GetRewardedAdUnitId(platform);
#endif
        }

        public static bool IsSdkAvailable
        {
            get
            {
#if APPLOVIN_MAX_ENABLED
                return true;
#else
                return false;
#endif
            }
        }

        public bool IsSdkInitialized
        {
            get
            {
#if APPLOVIN_MAX_ENABLED
                return isSdkInitialized;
#else
                return false;
#endif
            }
        }

        public bool HasConsent => hasConsent;

        public void Initialize()
        {
#if APPLOVIN_MAX_ENABLED
            if (isSdkInitialized || isSdkInitializing)
                return;

            if (!config.HasValidMaxSdkKey())
            {
                Debug.LogWarning("[AppLovinMaxMediation] Cannot initialize MAX: missing SDK Key in MonetizationSdkConfig.");
                return;
            }

            isSdkInitializing = true;
            MaxSdkCallbacks.OnSdkInitializedEvent -= HandleMaxSdkInitialized;
            MaxSdkCallbacks.OnSdkInitializedEvent += HandleMaxSdkInitialized;

            MaxSdk.SetHasUserConsent(hasConsent);
            MaxSdk.SetSdkKey(config.maxSdkKey.Trim());
            MaxSdk.InitializeSdk();
#endif
        }

        public void SetHasUserConsent(bool granted)
        {
            hasConsent = granted;
#if APPLOVIN_MAX_ENABLED
            MaxSdk.SetHasUserConsent(granted);
#endif
        }

        public void ShowCmpForExistingUser(Action<bool, string> onCompleted = null)
        {
#if APPLOVIN_MAX_ENABLED
            MaxSdk.CmpService.ShowCmpForExistingUser(error =>
            {
                if (error == null)
                {
                    bool effectiveConsent = MaxSdk.HasUserConsent();
                    hasConsent = effectiveConsent;
                    OnCmpConsentUpdated?.Invoke(effectiveConsent);
                    onCompleted?.Invoke(true, null);
                }
                else
                {
                    onCompleted?.Invoke(false, error.Message);
                }
            });
#else
            onCompleted?.Invoke(false, "AppLovin MAX SDK is not installed.");
#endif
        }

        // ── IBannerAdProvider ────────────────────────────────────────────

        public void LoadBanner()
        {
#if APPLOVIN_MAX_ENABLED
            if (string.IsNullOrEmpty(bannerAdUnitId))
                return;

            if (!isSdkInitialized)
            {
                pendingBannerLoad = true;
                Initialize();
                return;
            }

            EnsureBannerCreated();
            MaxSdk.StartBannerAutoRefresh(bannerAdUnitId);
#endif
        }

        public void ShowBanner()
        {
#if APPLOVIN_MAX_ENABLED
            bannerVisibleRequested = true;
            if (!isSdkInitialized)
            {
                pendingBannerLoad = true;
                return;
            }

            if (string.IsNullOrEmpty(bannerAdUnitId))
                return;

            EnsureBannerCreated();
            MaxSdk.ShowBanner(bannerAdUnitId);
#endif
        }

        public void HideBanner()
        {
#if APPLOVIN_MAX_ENABLED
            bannerVisibleRequested = false;
            if (!isSdkInitialized || !bannerCreated || string.IsNullOrEmpty(bannerAdUnitId))
                return;

            MaxSdk.HideBanner(bannerAdUnitId);
#endif
        }

        public void DestroyBanner()
        {
#if APPLOVIN_MAX_ENABLED
            UnsubscribeBannerCallbacks();
            bannerVisibleRequested = false;
            pendingBannerLoad = false;
            if (bannerCreated && !string.IsNullOrEmpty(bannerAdUnitId))
                MaxSdk.DestroyBanner(bannerAdUnitId);
            bannerCreated = false;
#endif
        }

        // ── IRewardedAdProvider ──────────────────────────────────────────

        public bool IsRewardedReady(string placement)
        {
#if APPLOVIN_MAX_ENABLED
            return isSdkInitialized
                && !string.IsNullOrEmpty(rewardedAdUnitId)
                && MaxSdk.IsRewardedAdReady(rewardedAdUnitId);
#else
            return false;
#endif
        }

        public void LoadRewarded(string placement)
        {
#if APPLOVIN_MAX_ENABLED
            if (string.IsNullOrEmpty(rewardedAdUnitId))
                return;

            pendingRewardedLoadPlacement = placement ?? string.Empty;
            if (!isSdkInitialized)
            {
                Initialize();
                return;
            }

            InitializeRewardedCallbacksOnce();
            rewardedLoadStartTime = Time.realtimeSinceStartup;
            OnAdRequested?.Invoke(pendingRewardedLoadPlacement);
            MaxSdk.LoadRewardedAd(rewardedAdUnitId);
#endif
        }

        public void ShowRewarded(string placement, Action<RewardedAdShowResult> onCompleted)
        {
#if APPLOVIN_MAX_ENABLED
            string normalizedPlacement = placement ?? string.Empty;
            if (activeShowCallback != null)
            {
                onCompleted?.Invoke(RewardedAdShowResult.Failed(normalizedPlacement, "rewarded_already_showing"));
                return;
            }

            if (!IsRewardedReady(normalizedPlacement))
            {
                LoadRewarded(normalizedPlacement);
                onCompleted?.Invoke(RewardedAdShowResult.Failed(normalizedPlacement, "rewarded_not_ready"));
                return;
            }

            activeRewardedPlacement = normalizedPlacement;
            activeShowCallback = onCompleted;
            rewardEarnedForActiveShow = false;
            MaxSdk.ShowRewardedAd(rewardedAdUnitId, normalizedPlacement);
#else
            onCompleted?.Invoke(RewardedAdShowResult.Failed(placement ?? string.Empty, "max_sdk_not_installed"));
#endif
        }

        public void Dispose()
        {
#if APPLOVIN_MAX_ENABLED
            MaxSdkCallbacks.OnSdkInitializedEvent -= HandleMaxSdkInitialized;
            DestroyBanner();
            UnsubscribeRewardedCallbacks();
            if (rewardedRetryCoroutine != null && coroutineHost != null)
            {
                coroutineHost.StopCoroutine(rewardedRetryCoroutine);
                rewardedRetryCoroutine = null;
            }
            activeShowCallback = null;
#endif
        }

#if APPLOVIN_MAX_ENABLED
        private void HandleMaxSdkInitialized(MaxSdkBase.SdkConfiguration sdkConfig)
        {
            isSdkInitializing = false;
            isSdkInitialized = true;

            if (sdkConfig.ConsentFlowUserGeography == MaxSdkBase.ConsentFlowUserGeography.Gdpr)
            {
                hasConsent = MaxSdk.HasUserConsent();
                OnCmpConsentUpdated?.Invoke(hasConsent);
            }

            if (pendingBannerLoad || bannerVisibleRequested)
            {
                pendingBannerLoad = false;
                EnsureBannerCreated();
                if (bannerVisibleRequested)
                    MaxSdk.ShowBanner(bannerAdUnitId);
            }

            if (config.HasRewardedAdUnit(UnityEngine.Application.platform))
                LoadRewarded(string.Empty);

            if (config.enableDebugLoggingInDev)
                Debug.Log("[AppLovinMaxMediation] MAX SDK initialized cleanly.");
        }

        private void EnsureBannerCreated()
        {
            if (bannerCreated || string.IsNullOrEmpty(bannerAdUnitId))
                return;

            SubscribeBannerCallbacks();
            var adViewConfig = new MaxSdk.AdViewConfiguration(MaxSdk.AdViewPosition.BottomCenter);
            MaxSdk.CreateBanner(bannerAdUnitId, adViewConfig);
            MaxSdk.SetBannerBackgroundColor(bannerAdUnitId, Color.clear);
            bannerCreated = true;
        }

        private void SubscribeBannerCallbacks()
        {
            UnsubscribeBannerCallbacks();
            MaxSdkCallbacks.Banner.OnAdRevenuePaidEvent += HandleBannerAdRevenuePaid;
            MaxSdkCallbacks.Banner.OnAdLoadFailedEvent += HandleBannerAdLoadFailed;
        }

        private void UnsubscribeBannerCallbacks()
        {
            MaxSdkCallbacks.Banner.OnAdRevenuePaidEvent -= HandleBannerAdRevenuePaid;
            MaxSdkCallbacks.Banner.OnAdLoadFailedEvent -= HandleBannerAdLoadFailed;
        }

        private void InitializeRewardedCallbacksOnce()
        {
            if (rewardedInitialized)
                return;

            rewardedInitialized = true;
            MaxSdkCallbacks.Rewarded.OnAdLoadedEvent += HandleRewardedLoaded;
            MaxSdkCallbacks.Rewarded.OnAdLoadFailedEvent += HandleRewardedLoadFailed;
            MaxSdkCallbacks.Rewarded.OnAdDisplayedEvent += HandleRewardedDisplayed;
            MaxSdkCallbacks.Rewarded.OnAdHiddenEvent += HandleRewardedHidden;
            MaxSdkCallbacks.Rewarded.OnAdDisplayFailedEvent += HandleRewardedDisplayFailed;
            MaxSdkCallbacks.Rewarded.OnAdReceivedRewardEvent += HandleRewardedReceivedReward;
            MaxSdkCallbacks.Rewarded.OnAdRevenuePaidEvent += HandleRewardedRevenuePaid;
        }

        private void UnsubscribeRewardedCallbacks()
        {
            if (!rewardedInitialized)
                return;

            rewardedInitialized = false;
            MaxSdkCallbacks.Rewarded.OnAdLoadedEvent -= HandleRewardedLoaded;
            MaxSdkCallbacks.Rewarded.OnAdLoadFailedEvent -= HandleRewardedLoadFailed;
            MaxSdkCallbacks.Rewarded.OnAdDisplayedEvent -= HandleRewardedDisplayed;
            MaxSdkCallbacks.Rewarded.OnAdHiddenEvent -= HandleRewardedHidden;
            MaxSdkCallbacks.Rewarded.OnAdDisplayFailedEvent -= HandleRewardedDisplayFailed;
            MaxSdkCallbacks.Rewarded.OnAdReceivedRewardEvent -= HandleRewardedReceivedReward;
            MaxSdkCallbacks.Rewarded.OnAdRevenuePaidEvent -= HandleRewardedRevenuePaid;
        }

        private void HandleBannerAdLoadFailed(string adUnitId, MaxSdkBase.ErrorInfo errorInfo)
        {
            if (config.enableDebugLoggingInDev)
                Debug.LogWarning($"[AppLovinMaxMediation] Banner load failed ({errorInfo.Code}): {errorInfo.Message}");
        }

        private void HandleBannerAdRevenuePaid(string adUnitId, MaxSdkBase.AdInfo adInfo)
        {
            OnImpressionRevenue?.Invoke(BuildIlrd(AdFormat.Banner, adInfo, AdPlacements.GameplayBanner));
        }

        private void HandleRewardedLoaded(string adUnitId, MaxSdkBase.AdInfo adInfo)
        {
            rewardedRetryAttempt = 0;
            double loadMs = rewardedLoadStartTime >= 0f
                ? Math.Max(0d, (Time.realtimeSinceStartup - rewardedLoadStartTime) * 1000d)
                : 0d;
            rewardedLoadStartTime = -1f;
            OnAdLoaded?.Invoke(pendingRewardedLoadPlacement, loadMs);
        }

        private void HandleRewardedLoadFailed(string adUnitId, MaxSdkBase.ErrorInfo errorInfo)
        {
            double loadMs = rewardedLoadStartTime >= 0f
                ? Math.Max(0d, (Time.realtimeSinceStartup - rewardedLoadStartTime) * 1000d)
                : 0d;
            rewardedLoadStartTime = -1f;

            OnAdLoadFailed?.Invoke(
                pendingRewardedLoadPlacement,
                errorInfo.Code.ToString(),
                errorInfo.Message ?? "load_failed",
                loadMs);

            rewardedRetryAttempt++;
            float retryDelay = Mathf.Pow(2f, Mathf.Min(6, rewardedRetryAttempt));
            ScheduleRewardedRetry(retryDelay);
        }

        private void HandleRewardedDisplayed(string adUnitId, MaxSdkBase.AdInfo adInfo)
        {
            OnAdStarted?.Invoke(activeRewardedPlacement);
        }

        private void HandleRewardedReceivedReward(string adUnitId, MaxSdk.Reward reward, MaxSdkBase.AdInfo adInfo)
        {
            rewardEarnedForActiveShow = true;
        }

        private void HandleRewardedHidden(string adUnitId, MaxSdkBase.AdInfo adInfo)
        {
            Action<RewardedAdShowResult> callback = activeShowCallback;
            string placement = activeRewardedPlacement;
            bool earned = rewardEarnedForActiveShow;

            activeShowCallback = null;
            activeRewardedPlacement = string.Empty;
            rewardEarnedForActiveShow = false;

            callback?.Invoke(earned
                ? RewardedAdShowResult.Succeeded(placement)
                : RewardedAdShowResult.Cancelled(placement, "closed_before_reward"));

            LoadRewarded(string.Empty);
        }

        private void HandleRewardedDisplayFailed(string adUnitId, MaxSdkBase.ErrorInfo errorInfo, MaxSdkBase.AdInfo adInfo)
        {
            Action<RewardedAdShowResult> callback = activeShowCallback;
            string placement = activeRewardedPlacement;

            activeShowCallback = null;
            activeRewardedPlacement = string.Empty;
            rewardEarnedForActiveShow = false;

            callback?.Invoke(RewardedAdShowResult.Failed(placement, errorInfo.Message ?? "display_failed"));
            LoadRewarded(string.Empty);
        }

        private void HandleRewardedRevenuePaid(string adUnitId, MaxSdkBase.AdInfo adInfo)
        {
            string placement = !string.IsNullOrEmpty(adInfo.Placement)
                ? adInfo.Placement
                : activeRewardedPlacement;
            OnImpressionRevenue?.Invoke(BuildIlrd(AdFormat.Rewarded, adInfo, placement));
        }

        private void ScheduleRewardedRetry(float delaySeconds)
        {
            if (coroutineHost == null || !coroutineHost.isActiveAndEnabled)
                return;

            if (rewardedRetryCoroutine != null)
                coroutineHost.StopCoroutine(rewardedRetryCoroutine);
            rewardedRetryCoroutine = coroutineHost.StartCoroutine(RetryLoadAfterDelay(delaySeconds));
        }

        private IEnumerator RetryLoadAfterDelay(float delaySeconds)
        {
            yield return new WaitForSecondsRealtime(delaySeconds);
            rewardedRetryCoroutine = null;
            LoadRewarded(pendingRewardedLoadPlacement);
        }

        private static AdImpressionRevenueData BuildIlrd(
            AdFormat format,
            MaxSdkBase.AdInfo adInfo,
            string fallbackPlacement)
        {
            string placement = !string.IsNullOrEmpty(adInfo.Placement)
                ? adInfo.Placement
                : (fallbackPlacement ?? string.Empty);
            return new AdImpressionRevenueData(
                mediationPlatform: "applovin_max",
                winningNetwork: adInfo.NetworkName,
                adUnitId: adInfo.AdUnitIdentifier,
                placement: placement,
                format: format,
                revenueUsd: adInfo.Revenue,
                currency: "USD",
                precision: adInfo.RevenuePrecision);
        }
#endif
    }
}
