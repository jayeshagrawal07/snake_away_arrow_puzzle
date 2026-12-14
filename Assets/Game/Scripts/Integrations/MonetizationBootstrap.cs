using System;
using SnakeEscape.Application;
using UnityEngine;

namespace SnakeEscape.Integrations
{
    /// <summary>
    /// Wires available free analytics (Firebase + Crashlytics) and mediation (AppLovin MAX)
    /// integrations at startup using <see cref="MonetizationSdkConfig"/> without modifying gameplay logic.
    /// </summary>
    public sealed class MonetizationBootstrap
    {
        private FirebaseAnalyticsAdapter firebaseAdapter;
        private AppLovinMaxMediationService maxMediationService;
        private Action<bool> consentChangedHandler;

        public FirebaseAnalyticsAdapter FirebaseAdapter => firebaseAdapter;
        public AppLovinMaxMediationService MaxMediationService => maxMediationService;

        public void Initialize(
            MonoBehaviour coroutineHost,
            GameplayBannerAdController bannerController,
            bool initialConsentGranted,
            Action<bool> onCmpConsentChanged = null)
        {
            consentChangedHandler = onCmpConsentChanged;
            MonetizationSdkConfig config = MonetizationSdkConfig.LoadOrNull();
            bool devLogs = config != null ? config.enableDebugLoggingInDev : (UnityEngine.Debug.isDebugBuild || UnityEngine.Application.isEditor);

            AnalyticsRuntime.Hub.Initialize(initialConsentGranted);

            if (FirebaseAnalyticsAdapter.IsSdkAvailable && (config == null || config.enableFirebaseAnalytics || config.enableFirebaseCrashlytics))
            {
                bool useAnalytics = config == null || config.enableFirebaseAnalytics;
                bool useCrashlytics = config == null || config.enableFirebaseCrashlytics;
                firebaseAdapter = new FirebaseAnalyticsAdapter(useAnalytics, useCrashlytics, devLogs);
                AnalyticsRuntime.Hub.RegisterAdapter(firebaseAdapter);
            }

            if (AppLovinMaxMediationService.IsSdkAvailable
                && config != null
                && config.enableAppLovinMax
                && config.HasValidMaxSdkKey())
            {
                maxMediationService = new AppLovinMaxMediationService(coroutineHost, config, initialConsentGranted);
                maxMediationService.OnCmpConsentUpdated -= HandleCmpConsentUpdated;
                maxMediationService.OnCmpConsentUpdated += HandleCmpConsentUpdated;
                maxMediationService.Initialize();

                if (config.HasRewardedAdUnit(UnityEngine.Application.platform))
                    AnalyticsRuntime.RewardedAdProvider = maxMediationService;

                if (bannerController != null && config.HasBannerAdUnit(UnityEngine.Application.platform))
                    bannerController.SetAdProvider(maxMediationService, loadImmediately: true, hidePlaceholder: true);
            }
        }

        public void SyncConsent(bool granted)
        {
            maxMediationService?.SetHasUserConsent(granted);
        }

        public void ShowPrivacySettingsFlow(Action<bool, string> onCompleted = null)
        {
            if (maxMediationService != null)
            {
                maxMediationService.ShowCmpForExistingUser(onCompleted);
                return;
            }

            onCompleted?.Invoke(false, "AppLovin MAX CMP is unavailable until MAX SDK & config are active.");
        }

        public void Shutdown()
        {
            if (maxMediationService != null)
            {
                maxMediationService.OnCmpConsentUpdated -= HandleCmpConsentUpdated;
                maxMediationService.Dispose();
                maxMediationService = null;
            }

            if (firebaseAdapter != null)
            {
                AnalyticsRuntime.Hub.UnregisterAdapter(firebaseAdapter);
                firebaseAdapter = null;
            }
        }

        private void HandleCmpConsentUpdated(bool granted)
        {
            consentChangedHandler?.Invoke(granted);
        }
    }
}
