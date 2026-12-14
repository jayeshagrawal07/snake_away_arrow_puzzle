using System;
using System.Collections.Generic;
using NUnit.Framework;
using SnakeEscape.Application;
using UnityEngine;

namespace SnakeEscape.Tests
{
    [TestFixture]
    public class AnalyticsServiceTests
    {
        private sealed class SpyAnalyticsService : IAnalyticsService
        {
            public readonly List<(bool Granted, string Regulation)> ConsentCalls = new List<(bool, string)>();
            public readonly List<(string EventName, Dictionary<string, object> Parameters)> Events =
                new List<(string, Dictionary<string, object>)>();
            public readonly List<(AnalyticsProgressionStatus Status, string Mode, string LevelId, Dictionary<string, object> Parameters)> Progressions =
                new List<(AnalyticsProgressionStatus, string, string, Dictionary<string, object>)>();
            public readonly List<(AnalyticsResourceFlowType Flow, string Currency, int Amount, string ItemType, string ItemId, int BalanceAfter, Dictionary<string, object> Parameters)> Resources =
                new List<(AnalyticsResourceFlowType, string, int, string, string, int, Dictionary<string, object>)>();
            public readonly List<(AdFunnelStage Stage, AdFormat Format, string Placement, Dictionary<string, object> Parameters)> AdFunnels =
                new List<(AdFunnelStage, AdFormat, string, Dictionary<string, object>)>();
            public readonly List<AdImpressionRevenueData> Impressions = new List<AdImpressionRevenueData>();

            public int InitializeCount { get; private set; }
            public bool ConsentGranted { get; private set; } = true;
            public bool ThrowOnTrackEvent { get; set; }

            public void Initialize() => InitializeCount++;

            public void SetConsent(bool granted, string regulation = "GDPR")
            {
                ConsentGranted = granted;
                ConsentCalls.Add((granted, regulation));
            }

            public void TrackEvent(string eventName, IReadOnlyDictionary<string, object> parameters = null)
            {
                if (ThrowOnTrackEvent)
                    throw new InvalidOperationException("Simulated adapter failure");
                Events.Add((eventName, Copy(parameters)));
            }

            public void TrackProgression(
                AnalyticsProgressionStatus status,
                string mode,
                string levelOrModeId,
                IReadOnlyDictionary<string, object> parameters = null)
            {
                Progressions.Add((status, mode, levelOrModeId, Copy(parameters)));
            }

            public void TrackResource(
                AnalyticsResourceFlowType flowType,
                string currency,
                int amount,
                string itemType,
                string itemId,
                int balanceAfter,
                IReadOnlyDictionary<string, object> parameters = null)
            {
                Resources.Add((flowType, currency, amount, itemType, itemId, balanceAfter, Copy(parameters)));
            }

            public void TrackAdFunnel(
                AdFunnelStage stage,
                AdFormat format,
                string placement,
                IReadOnlyDictionary<string, object> parameters = null)
            {
                AdFunnels.Add((stage, format, placement, Copy(parameters)));
            }

            public void TrackAdImpressionRevenue(AdImpressionRevenueData impressionRevenue)
            {
                Impressions.Add(impressionRevenue);
            }

            private static Dictionary<string, object> Copy(IReadOnlyDictionary<string, object> source)
            {
                var copy = new Dictionary<string, object>();
                if (source == null)
                    return copy;

                foreach (var kv in source)
                    copy[kv.Key] = kv.Value;
                return copy;
            }
        }

        private sealed class FakeMediationRewardedProvider : IRewardedAdProvider
        {
            public event Action<string> OnAdRequested;
            public event Action<string, double> OnAdLoaded;
            public event Action<string, string, string, double> OnAdLoadFailed;
            public event Action<string> OnAdStarted;
            public event Action<AdImpressionRevenueData> OnImpressionRevenue;

            public bool Ready { get; set; } = true;
            public Action<string, Action<RewardedAdShowResult>> OnShow { get; set; }

            public bool IsRewardedReady(string placement) => Ready;

            public void LoadRewarded(string placement)
            {
                OnAdRequested?.Invoke(placement);
                if (Ready)
                    OnAdLoaded?.Invoke(placement, 142.46);
                else
                    OnAdLoadFailed?.Invoke(placement, "NO_FILL", "No bidder returned an ad", 98.12);
            }

            public void ShowRewarded(string placement, Action<RewardedAdShowResult> onCompleted)
            {
                OnAdStarted?.Invoke(placement);
                OnShow?.Invoke(placement, onCompleted);
            }

            public void EmitImpression(AdImpressionRevenueData ilrd)
            {
                OnImpressionRevenue?.Invoke(ilrd);
            }
        }

        [TearDown]
        public void TearDown()
        {
            AnalyticsRuntime.Reset(attachDebugLogger: false);
        }

        [Test]
        public void Hub_MulticastsEnrichedContextAndIsolatesAdapterFailures()
        {
            var hub = new AnalyticsServiceHub(_ => { });
            var failingSpy = new SpyAnalyticsService { ThrowOnTrackEvent = true };
            var healthySpy = new SpyAnalyticsService();

            hub.RegisterAdapter(failingSpy);
            hub.RegisterAdapter(failingSpy); // Duplicate registration ignored
            hub.RegisterAdapter(healthySpy);
            Assert.AreEqual(2, hub.AdapterCount);

            hub.SetCommonContextProvider(() => new Dictionary<string, object>
            {
                { AnalyticsParams.CurrentLevel, 7 },
                { AnalyticsParams.Mode, "campaign" }
            });
            hub.Initialize();

            var callerParams = new Dictionary<string, object>
            {
                { AnalyticsParams.Mode, "challenge" },
                { AnalyticsParams.StepId, "L3_hint_spotlight" }
            };

            hub.TrackEvent(AnalyticsEvents.TutorialStep, callerParams);

            Assert.AreEqual(1, healthySpy.InitializeCount);
            Assert.AreEqual(1, healthySpy.Events.Count);
            Assert.AreEqual(AnalyticsEvents.TutorialStep, healthySpy.Events[0].EventName);
            Assert.AreEqual(7, healthySpy.Events[0].Parameters[AnalyticsParams.CurrentLevel]);
            Assert.AreEqual("challenge", healthySpy.Events[0].Parameters[AnalyticsParams.Mode]);
            Assert.AreEqual("L3_hint_spotlight", healthySpy.Events[0].Parameters[AnalyticsParams.StepId]);
            Assert.IsFalse(callerParams.ContainsKey(AnalyticsParams.CurrentLevel));
        }

        [Test]
        public void Hub_ConsentDeniedBlocksTelemetryButAllowsComplianceAuditAndRestore()
        {
            var hub = new AnalyticsServiceHub(_ => { });
            var spy = new SpyAnalyticsService();
            hub.RegisterAdapter(spy);
            hub.Initialize(initialConsentGranted: false);

            hub.TrackProgression(AnalyticsProgressionStatus.Start, "campaign", "level_1");
            hub.TrackResource(AnalyticsResourceFlowType.Source, "coins", 30, EconomySources.LevelClear, "level_1", 30);
            hub.TrackAdFunnel(AdFunnelStage.OfferShown, AdFormat.Rewarded, AdPlacements.DoubleCoins);
            hub.TrackAdImpressionRevenue(new AdImpressionRevenueData("max", "admob", "unit1", AdPlacements.DoubleCoins, AdFormat.Rewarded, 0.012));

            Assert.AreEqual(0, spy.Progressions.Count);
            Assert.AreEqual(0, spy.Resources.Count);
            Assert.AreEqual(0, spy.AdFunnels.Count);
            Assert.AreEqual(0, spy.Impressions.Count);

            hub.SetConsent(true, "GDPR");
            Assert.IsTrue(hub.ConsentGranted);
            Assert.IsTrue(spy.ConsentGranted);
            Assert.AreEqual(AnalyticsEvents.CmpConsentResult, spy.Events[spy.Events.Count - 1].EventName);

            hub.TrackProgression(AnalyticsProgressionStatus.Complete, "campaign", "level_1");
            Assert.AreEqual(1, spy.Progressions.Count);
        }

        [Test]
        public void RewardedCoordinator_ForwardsMediationLifecycleAndIlrdWithoutDuplication()
        {
            var hub = new AnalyticsServiceHub(_ => { });
            var spy = new SpyAnalyticsService();
            hub.RegisterAdapter(spy);
            hub.Initialize();

            var provider = new FakeMediationRewardedProvider();
            var coordinator = new RewardedAdAnalyticsCoordinator(hub);
            coordinator.SetProvider(provider);

            var expectedIlrd = new AdImpressionRevenueData(
                mediationPlatform: "max",
                winningNetwork: "mintegral",
                adUnitId: "rew_double_coins_01",
                placement: AdPlacements.DoubleCoins,
                format: AdFormat.Rewarded,
                revenueUsd: 0.0185,
                currency: "USD",
                precision: "exact");

            provider.OnShow = (placement, done) =>
            {
                provider.EmitImpression(expectedIlrd);
                done(RewardedAdShowResult.Succeeded(placement));
            };

            coordinator.NotifyOfferShown(AdPlacements.DoubleCoins);
            provider.LoadRewarded(AdPlacements.DoubleCoins);

            bool rewardCallbackInvoked = false;
            coordinator.ShowRewarded(AdPlacements.DoubleCoins, res => rewardCallbackInvoked = res.RewardGranted);

            Assert.IsTrue(rewardCallbackInvoked);
            Assert.AreEqual(5, spy.AdFunnels.Count);
            Assert.AreEqual(AdFunnelStage.OfferShown, spy.AdFunnels[0].Stage);
            Assert.AreEqual(AdFunnelStage.Request, spy.AdFunnels[1].Stage);
            Assert.AreEqual(AdFunnelStage.Loaded, spy.AdFunnels[2].Stage);
            Assert.AreEqual(AdFunnelStage.Started, spy.AdFunnels[3].Stage);
            Assert.AreEqual(AdFunnelStage.Completed, spy.AdFunnels[4].Stage);
            Assert.AreEqual(142.5, spy.AdFunnels[2].Parameters[AnalyticsParams.LoadTimeMs]);

            Assert.AreEqual(1, spy.Impressions.Count);
            Assert.AreEqual("max", spy.Impressions[0].MediationPlatform);
            Assert.AreEqual("mintegral", spy.Impressions[0].WinningNetwork);
            Assert.AreEqual(0.0185, spy.Impressions[0].RevenueUsd, 1e-6);

            coordinator.Dispose();
        }

        [Test]
        public void RewardedCoordinator_TracksLoadFailureEarlyCloseDeclineAndFallback()
        {
            var hub = new AnalyticsServiceHub(_ => { });
            var spy = new SpyAnalyticsService();
            hub.RegisterAdapter(spy);
            hub.Initialize();

            var provider = new FakeMediationRewardedProvider { Ready = false };
            var coordinator = new RewardedAdAnalyticsCoordinator(hub);
            coordinator.SetProvider(provider);

            provider.LoadRewarded(AdPlacements.ReviveLife);
            Assert.AreEqual(2, spy.AdFunnels.Count);
            Assert.AreEqual(AdFunnelStage.LoadFailed, spy.AdFunnels[1].Stage);
            Assert.AreEqual("NO_FILL", spy.AdFunnels[1].Parameters[AnalyticsParams.ErrorCode]);

            provider.Ready = true;
            provider.OnShow = (placement, done) => done(RewardedAdShowResult.Cancelled(placement, "closed_early"));
            bool rewarded = true;
            coordinator.ShowRewarded(AdPlacements.ReviveLife, res => rewarded = res.RewardGranted);
            Assert.IsFalse(rewarded);
            Assert.AreEqual(AdFunnelStage.ClosedEarly, spy.AdFunnels[spy.AdFunnels.Count - 1].Stage);

            coordinator.NotifyOfferDeclined(AdPlacements.ReviveLife);
            Assert.AreEqual(AdFunnelStage.Declined, spy.AdFunnels[spy.AdFunnels.Count - 1].Stage);

            coordinator.SetProvider(null);
            bool fallbackRewarded = false;
            coordinator.ShowRewarded(
                AdPlacements.FreeCoins,
                res => fallbackRewarded = res.RewardGranted,
                fallbackSimulator: (p, done) => done(RewardedAdShowResult.Succeeded(p)));
            Assert.IsTrue(fallbackRewarded);
            Assert.AreEqual(AdFunnelStage.Completed, spy.AdFunnels[spy.AdFunnels.Count - 1].Stage);

            coordinator.Dispose();
        }

        [Test]
        public void IlrdAndEventMappers_NormalizeValuesAndMapCanonicalNames()
        {
            var invalid = new AdImpressionRevenueData(null, null, null, null, AdFormat.Banner, -5.0, null, null);
            Assert.AreEqual("unknown", invalid.MediationPlatform);
            Assert.AreEqual("unknown", invalid.WinningNetwork);
            Assert.AreEqual(0d, invalid.RevenueUsd);
            Assert.AreEqual("USD", invalid.Currency);
            Assert.AreEqual("estimated", invalid.Precision);

            var nanIlrd = new AdImpressionRevenueData("levelplay", "unity_ads", "u", "p", AdFormat.Banner, double.NaN);
            Assert.AreEqual(0d, nanIlrd.RevenueUsd);

            Assert.AreEqual(AnalyticsEvents.AdOfferShown, AnalyticsEventNameMapper.FromAdFunnelStage(AdFunnelStage.OfferShown));
            Assert.AreEqual(AnalyticsEvents.BannerAdClick, AnalyticsEventNameMapper.FromAdFunnelStage(AdFunnelStage.BannerClicked));
            Assert.AreEqual(AnalyticsEvents.ChallengeStart, AnalyticsEventNameMapper.FromProgression(AnalyticsProgressionStatus.Start, true));
            Assert.AreEqual(AnalyticsEvents.LevelComplete, AnalyticsEventNameMapper.FromProgression(AnalyticsProgressionStatus.Complete, false));
            Assert.AreEqual(AnalyticsEvents.EconomyEarn, AnalyticsEventNameMapper.FromResourceFlow(AnalyticsResourceFlowType.Source));
            Assert.AreEqual(AnalyticsEvents.EconomySpend, AnalyticsEventNameMapper.FromResourceFlow(AnalyticsResourceFlowType.Sink));
        }

        [Test]
        public void DebugLogAdapter_FormatsWithoutThrowingWhenDisabledOrEnabled()
        {
            var messages = new List<string>();
            var logger = new DebugLogAnalyticsService(messages.Add, enabled: true);

            logger.Initialize();
            logger.TrackProgression(AnalyticsProgressionStatus.Start, "campaign", "level_2");
            logger.TrackAdImpressionRevenue(new AdImpressionRevenueData("admob", "meta", "u1", AdPlacements.HintRefill, AdFormat.Rewarded, 0.025));

            Assert.AreEqual(3, messages.Count);
            Assert.IsTrue(messages[2].Contains("admob:meta"));

            logger.Enabled = false;
            logger.TrackEvent(AnalyticsEvents.SettingsToggled);
            Assert.AreEqual(3, messages.Count);
        }

        [Test]
        public void PayloadFormatter_EnforcesGa4LimitsAndFormatsMaxIlrdForFirebase()
        {
            string sanitized = AnalyticsPayloadFormatter.SanitizeIdentifier("123-Very.Long Event Name Exceeding Forty Characters Limit");
            Assert.IsTrue(sanitized.Length <= AnalyticsPayloadFormatter.MaxIdentifierLength);
            Assert.IsTrue(char.IsLetter(sanitized[0]));
            Assert.IsFalse(sanitized.Contains(" "));

            var oversized = new Dictionary<string, object>();
            for (int i = 0; i < 30; i++)
                oversized[$"key_{i}"] = i;
            oversized["long_str"] = new string('x', 150);
            oversized["flag"] = true;
            oversized["nan_val"] = double.NaN;

            Dictionary<string, object> sanitizedParams = AnalyticsPayloadFormatter.SanitizeParameters(oversized);
            Assert.AreEqual(AnalyticsPayloadFormatter.MaxParametersPerEvent, sanitizedParams.Count);

            var smallInput = new Dictionary<string, object>
            {
                { "long_str", new string('x', 150) },
                { "flag", true },
                { "nan_val", double.NaN }
            };
            Dictionary<string, object> sanitizedSmall = AnalyticsPayloadFormatter.SanitizeParameters(smallInput);
            Assert.AreEqual(AnalyticsPayloadFormatter.MaxStringValueLength, ((string)sanitizedSmall["long_str"]).Length);
            Assert.AreEqual(1L, sanitizedSmall["flag"]);
            Assert.AreEqual(0d, sanitizedSmall["nan_val"]);

            var maxIlrd = new AdImpressionRevenueData(
                mediationPlatform: "applovin_max",
                winningNetwork: "Mintegral",
                adUnitId: "android_rew_01",
                placement: AdPlacements.DoubleCoins,
                format: AdFormat.Rewarded,
                revenueUsd: 0.0245,
                currency: "USD",
                precision: "exact");

            Dictionary<string, object> fbImpression =
                AnalyticsPayloadFormatter.BuildFirebaseAdImpressionParameters(maxIlrd);
            Assert.AreEqual(0.0245, (double)fbImpression["value"], 1e-6);
            Assert.AreEqual("USD", fbImpression["currency"]);
            Assert.AreEqual("applovin_max", fbImpression["ad_platform"]);
            Assert.AreEqual("Mintegral", fbImpression["ad_source"]);
            Assert.AreEqual("rewarded", fbImpression["ad_format"]);
            Assert.AreEqual(AdPlacements.DoubleCoins, fbImpression["ad_unit_name"]);
        }
    }

    [TestFixture]
    public class MonetizationSdkConfigTests
    {
        [Test]
        public void ConfigValidation_DetectsMissingKeysAndSelectsPlatformAdUnits()
        {
            MonetizationSdkConfig cfg = ScriptableObject.CreateInstance<MonetizationSdkConfig>();
            cfg.maxSdkKey = "YOUR_MAX_SDK_KEY";
            cfg.androidBannerAdUnitId = "ban_android";
            cfg.androidRewardedAdUnitId = string.Empty;
            cfg.iosBannerAdUnitId = "ban_ios";

            Assert.IsFalse(cfg.HasValidMaxSdkKey());
            Assert.IsTrue(cfg.HasBannerAdUnit(RuntimePlatform.Android));
            Assert.IsFalse(cfg.HasRewardedAdUnit(RuntimePlatform.Android));
            Assert.AreEqual("ban_android", cfg.GetBannerAdUnitId(RuntimePlatform.Android));
            Assert.AreEqual("ban_ios", cfg.GetBannerAdUnitId(RuntimePlatform.IPhonePlayer));
            Assert.AreEqual(3, cfg.ValidateForPlatform(RuntimePlatform.Android).Count);

            cfg.maxSdkKey = "real_sdk_key";
            cfg.androidRewardedAdUnitId = "rew_android";
            cfg.privacyPolicyUrl = "https://example.com/privacy";
            Assert.AreEqual(0, cfg.ValidateForPlatform(RuntimePlatform.Android).Count);

            UnityEngine.Object.DestroyImmediate(cfg);
        }
    }
}
