using System;
using System.Collections.Generic;
using UnityEngine;

namespace SnakeEscape.Application
{
    /// <summary>
    /// Stores free Firebase + AppLovin MAX mediation keys, Ad Unit IDs, and CMP consent URLs
    /// in a single ScriptableObject loaded at runtime from Resources/MonetizationSdkConfig.
    /// </summary>
    [CreateAssetMenu(
        fileName = "MonetizationSdkConfig",
        menuName = "Snake Puzzle/Analytics & Mediation Config")]
    public sealed class MonetizationSdkConfig : ScriptableObject
    {
        public const string DefaultResourcePath = "MonetizationSdkConfig";

        [Header("Firebase (Analytics + Crashlytics)")]
        public bool enableFirebaseAnalytics = true;
        public bool enableFirebaseCrashlytics = true;

        [Header("AppLovin MAX Mediation (In-App Bidding)")]
        public bool enableAppLovinMax = true;
        public string maxSdkKey = string.Empty;

        [Header("Android Ad Unit IDs")]
        public string androidBannerAdUnitId = string.Empty;
        public string androidRewardedAdUnitId = string.Empty;

        [Header("iOS Ad Unit IDs (Optional)")]
        public string iosBannerAdUnitId = string.Empty;
        public string iosRewardedAdUnitId = string.Empty;

        [Header("Privacy & UMP Consent Flow")]
        public bool enableMaxBuiltInCmpFlow = true;
        public string privacyPolicyUrl = string.Empty;
        public string termsOfServiceUrl = string.Empty;

        [Header("Diagnostics")]
        public bool enableDebugLoggingInDev = true;

        public static MonetizationSdkConfig LoadOrNull()
        {
            return Resources.Load<MonetizationSdkConfig>(DefaultResourcePath);
        }

        public string GetBannerAdUnitId(RuntimePlatform platform)
        {
            string raw = platform == RuntimePlatform.IPhonePlayer
                ? iosBannerAdUnitId
                : androidBannerAdUnitId;
            return raw == null ? string.Empty : raw.Trim();
        }

        public string GetRewardedAdUnitId(RuntimePlatform platform)
        {
            string raw = platform == RuntimePlatform.IPhonePlayer
                ? iosRewardedAdUnitId
                : androidRewardedAdUnitId;
            return raw == null ? string.Empty : raw.Trim();
        }

        public bool HasValidMaxSdkKey()
        {
            return !string.IsNullOrWhiteSpace(maxSdkKey)
                && maxSdkKey.IndexOf("YOUR_", StringComparison.OrdinalIgnoreCase) < 0;
        }

        public bool HasBannerAdUnit(RuntimePlatform platform)
        {
            string id = GetBannerAdUnitId(platform);
            return !string.IsNullOrWhiteSpace(id)
                && id.IndexOf("YOUR_", StringComparison.OrdinalIgnoreCase) < 0;
        }

        public bool HasRewardedAdUnit(RuntimePlatform platform)
        {
            string id = GetRewardedAdUnitId(platform);
            return !string.IsNullOrWhiteSpace(id)
                && id.IndexOf("YOUR_", StringComparison.OrdinalIgnoreCase) < 0;
        }

        public List<string> ValidateForPlatform(RuntimePlatform platform)
        {
            var issues = new List<string>();
            if (!enableAppLovinMax)
                return issues;

            if (!HasValidMaxSdkKey())
                issues.Add("AppLovin MAX SDK Key is missing.");
            if (!HasBannerAdUnit(platform))
                issues.Add($"Banner Ad Unit ID is missing for {platform}.");
            if (!HasRewardedAdUnit(platform))
                issues.Add($"Rewarded Ad Unit ID is missing for {platform}.");
            if (enableMaxBuiltInCmpFlow && string.IsNullOrWhiteSpace(privacyPolicyUrl))
                issues.Add("Privacy Policy URL is recommended/required when MAX built-in Google UMP Consent Flow is enabled.");
            return issues;
        }
    }
}
