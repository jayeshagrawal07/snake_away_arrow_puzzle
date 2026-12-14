using System;
using System.Collections.Generic;
using UnityEngine;

namespace SnakeEscape.Application
{
    /// <summary>
    /// Composite analytics dispatcher supporting multiple SDK adapters (e.g., GameAnalytics + Firebase),
    /// common session context enrichment, and consent gating.
    /// </summary>
    public sealed class AnalyticsServiceHub : IAnalyticsService
    {
        private readonly List<IAnalyticsService> adapters = new List<IAnalyticsService>();
        private readonly Action<string> diagnosticWarningLogger;
        private Func<IReadOnlyDictionary<string, object>> commonContextProvider;
        private bool isInitialized;
        private bool consentGranted = true;
        private bool blockTelemetryWhenConsentDenied = true;

        public AnalyticsServiceHub(Action<string> diagnosticWarningLogger = null)
        {
            this.diagnosticWarningLogger = diagnosticWarningLogger ?? (msg => Debug.LogWarning(msg));
        }

        public bool ConsentGranted => consentGranted;

        public bool BlockTelemetryWhenConsentDenied
        {
            get => blockTelemetryWhenConsentDenied;
            set => blockTelemetryWhenConsentDenied = value;
        }

        public int AdapterCount => adapters.Count;

        public void RegisterAdapter(IAnalyticsService adapter)
        {
            if (adapter == null || ReferenceEquals(adapter, this) || adapters.Contains(adapter))
                return;

            adapters.Add(adapter);
            if (isInitialized)
            {
                InvokeSafely(() =>
                {
                    adapter.Initialize();
                    adapter.SetConsent(consentGranted, "INIT");
                }, adapter);
            }
        }

        public bool UnregisterAdapter(IAnalyticsService adapter)
        {
            return adapter != null && adapters.Remove(adapter);
        }

        public void ClearAdapters()
        {
            adapters.Clear();
        }

        public void SetCommonContextProvider(Func<IReadOnlyDictionary<string, object>> provider)
        {
            commonContextProvider = provider;
        }

        public void Initialize()
        {
            Initialize(consentGranted);
        }

        public void Initialize(bool initialConsentGranted)
        {
            consentGranted = initialConsentGranted;
            if (isInitialized)
                return;

            isInitialized = true;
            ForEachAdapter(adapter =>
            {
                adapter.Initialize();
                adapter.SetConsent(consentGranted, "INIT");
            });
        }

        public void SetConsent(bool granted, string regulation = "GDPR")
        {
            consentGranted = granted;
            ForEachAdapter(adapter => adapter.SetConsent(granted, regulation));

            var parameters = MergeParameters(new Dictionary<string, object>
            {
                { AnalyticsParams.ConsentGranted, granted },
                { AnalyticsParams.Regulation, string.IsNullOrEmpty(regulation) ? "GDPR" : regulation }
            });
            ForEachAdapter(adapter => adapter.TrackEvent(AnalyticsEvents.CmpConsentResult, parameters));
        }

        public void TrackEvent(string eventName, IReadOnlyDictionary<string, object> parameters = null)
        {
            if (string.IsNullOrEmpty(eventName) || IsTelemetryBlocked())
                return;

            var merged = MergeParameters(parameters);
            ForEachAdapter(adapter => adapter.TrackEvent(eventName, merged));
        }

        public void TrackProgression(
            AnalyticsProgressionStatus status,
            string mode,
            string levelOrModeId,
            IReadOnlyDictionary<string, object> parameters = null)
        {
            if (IsTelemetryBlocked())
                return;

            var merged = MergeParameters(parameters);
            ForEachAdapter(adapter => adapter.TrackProgression(status, mode, levelOrModeId, merged));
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
            if (amount <= 0 || IsTelemetryBlocked())
                return;

            var merged = MergeParameters(parameters);
            ForEachAdapter(adapter =>
                adapter.TrackResource(flowType, currency, amount, itemType, itemId, balanceAfter, merged));
        }

        public void TrackAdFunnel(
            AdFunnelStage stage,
            AdFormat format,
            string placement,
            IReadOnlyDictionary<string, object> parameters = null)
        {
            if (IsTelemetryBlocked())
                return;

            var merged = MergeParameters(parameters);
            ForEachAdapter(adapter => adapter.TrackAdFunnel(stage, format, placement, merged));
        }

        public void TrackAdImpressionRevenue(AdImpressionRevenueData impressionRevenue)
        {
            if (IsTelemetryBlocked())
                return;

            ForEachAdapter(adapter => adapter.TrackAdImpressionRevenue(impressionRevenue));
        }

        private bool IsTelemetryBlocked()
        {
            return blockTelemetryWhenConsentDenied && !consentGranted;
        }

        private IReadOnlyDictionary<string, object> MergeParameters(IReadOnlyDictionary<string, object> explicitParams)
        {
            IReadOnlyDictionary<string, object> context = null;
            if (commonContextProvider != null)
            {
                try
                {
                    context = commonContextProvider();
                }
                catch (Exception ex)
                {
                    diagnosticWarningLogger?.Invoke($"[AnalyticsServiceHub] Context provider failed: {ex.Message}");
                }
            }

            if ((context == null || context.Count == 0) && (explicitParams == null || explicitParams.Count == 0))
                return null;

            var combined = new Dictionary<string, object>();
            if (context != null)
            {
                foreach (var kv in context)
                {
                    if (!string.IsNullOrEmpty(kv.Key) && kv.Value != null)
                        combined[kv.Key] = kv.Value;
                }
            }

            if (explicitParams != null)
            {
                foreach (var kv in explicitParams)
                {
                    if (!string.IsNullOrEmpty(kv.Key) && kv.Value != null)
                        combined[kv.Key] = kv.Value;
                }
            }

            return combined.Count > 0 ? combined : null;
        }

        private void ForEachAdapter(Action<IAnalyticsService> action)
        {
            for (int i = 0; i < adapters.Count; i++)
            {
                IAnalyticsService adapter = adapters[i];
                if (adapter != null)
                    InvokeSafely(() => action(adapter), adapter);
            }
        }

        private void InvokeSafely(Action call, IAnalyticsService adapter)
        {
            try
            {
                call();
            }
            catch (Exception ex)
            {
                diagnosticWarningLogger?.Invoke(
                    $"[AnalyticsServiceHub] Adapter {adapter.GetType().Name} threw: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// Development/Editor logger adapter that formats all events and ILRD payloads without requiring vendor SDKs.
    /// </summary>
    public sealed class DebugLogAnalyticsService : IAnalyticsService
    {
        private readonly Action<string> logSink;

        public DebugLogAnalyticsService(Action<string> logSink = null, bool enabled = true)
        {
            this.logSink = logSink ?? (msg => Debug.Log(msg));
            Enabled = enabled;
        }

        public bool Enabled { get; set; }
        public bool ConsentGranted { get; private set; } = true;

        public void Initialize()
        {
            Emit("init", null);
        }

        public void SetConsent(bool granted, string regulation = "GDPR")
        {
            ConsentGranted = granted;
            Emit("consent", new Dictionary<string, object>
            {
                { AnalyticsParams.ConsentGranted, granted },
                { AnalyticsParams.Regulation, regulation }
            });
        }

        public void TrackEvent(string eventName, IReadOnlyDictionary<string, object> parameters = null)
        {
            Emit($"event:{eventName}", parameters);
        }

        public void TrackProgression(
            AnalyticsProgressionStatus status,
            string mode,
            string levelOrModeId,
            IReadOnlyDictionary<string, object> parameters = null)
        {
            Emit($"progression:{status}:{mode}:{levelOrModeId}", parameters);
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
            Emit($"resource:{flowType}:{currency}:{amount}:{itemType}/{itemId}:bal={balanceAfter}", parameters);
        }

        public void TrackAdFunnel(
            AdFunnelStage stage,
            AdFormat format,
            string placement,
            IReadOnlyDictionary<string, object> parameters = null)
        {
            Emit($"ad:{stage}:{format}:{placement}", parameters);
        }

        public void TrackAdImpressionRevenue(AdImpressionRevenueData ilrd)
        {
            Emit(
                $"ilrd:{ilrd.MediationPlatform}:{ilrd.WinningNetwork}:{ilrd.Format}:{ilrd.Placement}={ilrd.RevenueUsd:F6} {ilrd.Currency} ({ilrd.Precision})",
                null);
        }

        private void Emit(string prefix, IReadOnlyDictionary<string, object> parameters)
        {
            if (!Enabled)
                return;

            if (parameters == null || parameters.Count == 0)
            {
                logSink($"[Analytics] {prefix}");
                return;
            }

            var parts = new List<string>(parameters.Count);
            foreach (var kv in parameters)
                parts.Add($"{kv.Key}={kv.Value}");

            logSink($"[Analytics] {prefix} | {string.Join(", ", parts)}");
        }
    }

    /// <summary>
    /// Coordinates rewarded-ad lifecycle callbacks and ILRD emissions between an IRewardedAdProvider and analytics.
    /// Works identically with live mediation SDKs and EditMode test providers.
    /// </summary>
    public sealed class RewardedAdAnalyticsCoordinator : IDisposable
    {
        private readonly IAnalyticsService analytics;
        private IRewardedAdProvider provider;

        public RewardedAdAnalyticsCoordinator(IAnalyticsService analytics)
        {
            this.analytics = analytics ?? throw new ArgumentNullException(nameof(analytics));
        }

        public IRewardedAdProvider Provider => provider;

        public void SetProvider(IRewardedAdProvider newProvider)
        {
            if (ReferenceEquals(provider, newProvider))
                return;

            UnsubscribeProvider();
            provider = newProvider;
            SubscribeProvider();
        }

        public void NotifyOfferShown(string placement, IReadOnlyDictionary<string, object> context = null)
        {
            analytics.TrackAdFunnel(AdFunnelStage.OfferShown, AdFormat.Rewarded, placement, context);
        }

        public void NotifyOfferDeclined(string placement, IReadOnlyDictionary<string, object> context = null)
        {
            analytics.TrackAdFunnel(AdFunnelStage.Declined, AdFormat.Rewarded, placement, context);
        }

        public void ShowRewarded(
            string placement,
            Action<RewardedAdShowResult> onCompleted,
            Action<string, Action<RewardedAdShowResult>> fallbackSimulator = null,
            IReadOnlyDictionary<string, object> context = null)
        {
            if (provider != null)
            {
                provider.ShowRewarded(placement, result => HandleShowCompleted(result, onCompleted, context));
                return;
            }

            HandleAdStarted(placement);
            if (fallbackSimulator != null)
            {
                fallbackSimulator(placement, result => HandleShowCompleted(result, onCompleted, context));
                return;
            }

            HandleShowCompleted(RewardedAdShowResult.Succeeded(placement), onCompleted, context);
        }

        public void Dispose()
        {
            UnsubscribeProvider();
            provider = null;
        }

        private void SubscribeProvider()
        {
            if (provider == null)
                return;

            provider.OnAdRequested += HandleAdRequested;
            provider.OnAdLoaded += HandleAdLoaded;
            provider.OnAdLoadFailed += HandleAdLoadFailed;
            provider.OnAdStarted += HandleAdStarted;
            provider.OnImpressionRevenue += HandleImpressionRevenue;
        }

        private void UnsubscribeProvider()
        {
            if (provider == null)
                return;

            provider.OnAdRequested -= HandleAdRequested;
            provider.OnAdLoaded -= HandleAdLoaded;
            provider.OnAdLoadFailed -= HandleAdLoadFailed;
            provider.OnAdStarted -= HandleAdStarted;
            provider.OnImpressionRevenue -= HandleImpressionRevenue;
        }

        private void HandleAdRequested(string placement)
        {
            analytics.TrackAdFunnel(AdFunnelStage.Request, AdFormat.Rewarded, placement);
        }

        private void HandleAdLoaded(string placement, double loadTimeMs)
        {
            var extra = new Dictionary<string, object> { { AnalyticsParams.LoadTimeMs, Math.Round(loadTimeMs, 1) } };
            analytics.TrackAdFunnel(AdFunnelStage.Loaded, AdFormat.Rewarded, placement, extra);
        }

        private void HandleAdLoadFailed(string placement, string errorCode, string errorMessage, double loadTimeMs)
        {
            var extra = new Dictionary<string, object>
            {
                { AnalyticsParams.ErrorCode, errorCode ?? string.Empty },
                { AnalyticsParams.ErrorMessage, errorMessage ?? string.Empty },
                { AnalyticsParams.LoadTimeMs, Math.Round(loadTimeMs, 1) }
            };
            analytics.TrackAdFunnel(AdFunnelStage.LoadFailed, AdFormat.Rewarded, placement, extra);
        }

        private void HandleAdStarted(string placement)
        {
            analytics.TrackAdFunnel(AdFunnelStage.Started, AdFormat.Rewarded, placement);
        }

        private void HandleShowCompleted(
            RewardedAdShowResult result,
            Action<RewardedAdShowResult> onCompleted,
            IReadOnlyDictionary<string, object> context)
        {
            string placement = result.Placement;
            if (result.RewardGranted)
            {
                analytics.TrackAdFunnel(AdFunnelStage.Completed, AdFormat.Rewarded, placement, context);
            }
            else if (result.ClosedEarly)
            {
                analytics.TrackAdFunnel(AdFunnelStage.ClosedEarly, AdFormat.Rewarded, placement, context);
            }
            else
            {
                var failedExtra = new Dictionary<string, object>
                {
                    { AnalyticsParams.ErrorMessage, result.ErrorMessage ?? "show_failed" }
                };
                if (context != null)
                {
                    foreach (var kv in context)
                        failedExtra[kv.Key] = kv.Value;
                }
                analytics.TrackAdFunnel(AdFunnelStage.LoadFailed, AdFormat.Rewarded, placement, failedExtra);
            }

            if (result.ImpressionRevenue.HasValue)
                HandleImpressionRevenue(result.ImpressionRevenue.Value);

            onCompleted?.Invoke(result);
        }

        private void HandleImpressionRevenue(AdImpressionRevenueData ilrd)
        {
            analytics.TrackAdImpressionRevenue(ilrd);
        }
    }

    /// <summary>
    /// Shared process-level runtime accessor initialized during game boot or isolated in tests.
    /// </summary>
    public static class AnalyticsRuntime
    {
        private static AnalyticsServiceHub hub;
        private static IRewardedAdProvider rewardedAdProvider;
        private static RewardedAdAnalyticsCoordinator coordinator;

        public static AnalyticsServiceHub Hub
        {
            get
            {
                if (hub == null)
                    Reset(attachDebugLogger: UnityEngine.Debug.isDebugBuild || UnityEngine.Application.isEditor);
                return hub;
            }
        }

        public static IAnalyticsService Current => Hub;

        public static RewardedAdAnalyticsCoordinator Coordinator
        {
            get
            {
                if (coordinator == null)
                    coordinator = new RewardedAdAnalyticsCoordinator(Hub);
                return coordinator;
            }
        }

        public static IRewardedAdProvider RewardedAdProvider
        {
            get => rewardedAdProvider;
            set
            {
                rewardedAdProvider = value;
                Coordinator.SetProvider(value);
            }
        }

        public static void EnsureInitialized()
        {
            Hub.Initialize();
        }

        public static AnalyticsServiceHub Reset(bool attachDebugLogger = false)
        {
            coordinator?.Dispose();
            hub = new AnalyticsServiceHub();
            rewardedAdProvider = null;
            coordinator = new RewardedAdAnalyticsCoordinator(hub);
            if (attachDebugLogger)
                hub.RegisterAdapter(new DebugLogAnalyticsService());
            return hub;
        }
    }
}
