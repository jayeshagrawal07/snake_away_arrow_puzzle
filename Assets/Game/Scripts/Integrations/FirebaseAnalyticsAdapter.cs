using System;
using System.Collections.Generic;
using SnakeEscape.Application;
using UnityEngine;

#if FIREBASE_ANALYTICS_ENABLED || FIREBASE_CRASHLYTICS_ENABLED
using Firebase;
using Firebase.Extensions;
#endif
#if FIREBASE_ANALYTICS_ENABLED
using Firebase.Analytics;
#endif
#if FIREBASE_CRASHLYTICS_ENABLED
using Firebase.Crashlytics;
#endif

namespace SnakeEscape.Integrations
{
    /// <summary>
    /// Free Firebase Analytics &amp; Crashlytics adapter implementing <see cref="IAnalyticsService"/>.
    /// Automatically activates once Firebase Unity SDK assemblies are imported and detected.
    /// Queues early boot events until CheckAndFixDependenciesAsync resolves on the main thread.
    /// </summary>
    public sealed class FirebaseAnalyticsAdapter : IAnalyticsService
    {
        private const int MaxPendingOperations = 64;

        private readonly bool enableAnalytics;
        private readonly bool enableCrashlytics;
        private readonly bool verboseLogging;
#if FIREBASE_ANALYTICS_ENABLED || FIREBASE_CRASHLYTICS_ENABLED
        private readonly Queue<Action> pendingOperations = new Queue<Action>();
        private bool initStarted;
        private bool isReady;
        private bool initFailed;
#endif
        private bool consentGranted = true;

        public FirebaseAnalyticsAdapter(
            bool enableAnalytics = true,
            bool enableCrashlytics = true,
            bool verboseLogging = false)
        {
            this.enableAnalytics = enableAnalytics;
            this.enableCrashlytics = enableCrashlytics;
            this.verboseLogging = verboseLogging;
        }

        public bool ConsentGranted => consentGranted;

        public static bool IsSdkAvailable
        {
            get
            {
#if FIREBASE_ANALYTICS_ENABLED || FIREBASE_CRASHLYTICS_ENABLED
                return true;
#else
                return false;
#endif
            }
        }

        public bool IsReady
        {
            get
            {
#if FIREBASE_ANALYTICS_ENABLED || FIREBASE_CRASHLYTICS_ENABLED
                return isReady;
#else
                return false;
#endif
            }
        }

        public void Initialize()
        {
#if FIREBASE_ANALYTICS_ENABLED || FIREBASE_CRASHLYTICS_ENABLED
            if (initStarted || isReady || initFailed)
                return;

            initStarted = true;
            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.IsCanceled)
                {
                    initFailed = true;
                    Debug.LogWarning("[FirebaseAnalyticsAdapter] Dependency check failed or cancelled.");
                    pendingOperations.Clear();
                    return;
                }

                DependencyStatus status = task.Result;
                if (status != DependencyStatus.Available)
                {
                    initFailed = true;
                    Debug.LogWarning($"[FirebaseAnalyticsAdapter] Could not resolve Firebase dependencies: {status}");
                    pendingOperations.Clear();
                    return;
                }

                FirebaseApp _ = FirebaseApp.DefaultInstance;
                isReady = true;

#if FIREBASE_ANALYTICS_ENABLED
                if (enableAnalytics)
                {
                    ApplyConsentToSdk(consentGranted);
                    FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
                }
#endif

#if FIREBASE_CRASHLYTICS_ENABLED
                if (enableCrashlytics)
                {
                    Crashlytics.ReportUncaughtExceptionsAsFatal = true;
                    Crashlytics.IsCrashlyticsCollectionEnabled = true;
                }
#endif

                if (verboseLogging)
                    Debug.Log("[FirebaseAnalyticsAdapter] Initialized Firebase Analytics & Crashlytics.");

                FlushPendingOperations();
            });
#else
            if (verboseLogging)
                Debug.Log("[FirebaseAnalyticsAdapter] Firebase SDK not installed yet; staying in standby.");
#endif
        }

        public void SetConsent(bool granted, string regulation = "GDPR")
        {
            consentGranted = granted;
#if FIREBASE_ANALYTICS_ENABLED
            if (!enableAnalytics)
                return;

            EnqueueOrRun(() => ApplyConsentToSdk(granted));
#endif
        }

        public void TrackEvent(string eventName, IReadOnlyDictionary<string, object> parameters = null)
        {
            if (string.IsNullOrEmpty(eventName))
                return;

            string safeName = AnalyticsPayloadFormatter.SanitizeIdentifier(eventName);
            Dictionary<string, object> sanitized = AnalyticsPayloadFormatter.SanitizeParameters(parameters);
            LogToFirebase(safeName, sanitized);
        }

        public void TrackProgression(
            AnalyticsProgressionStatus status,
            string mode,
            string levelOrModeId,
            IReadOnlyDictionary<string, object> parameters = null)
        {
            bool isChallenge = string.Equals(mode, "challenge", StringComparison.OrdinalIgnoreCase);
            string eventName = AnalyticsPayloadFormatter.SanitizeIdentifier(
                AnalyticsEventNameMapper.FromProgression(status, isChallenge));
            Dictionary<string, object> sanitized = AnalyticsPayloadFormatter.BuildProgressionParameters(
                status, mode, levelOrModeId, parameters);

            LogToFirebase(eventName, sanitized);
            UpdateCrashlyticsBreadcrumb(status, mode, levelOrModeId);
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
            string eventName = AnalyticsPayloadFormatter.SanitizeIdentifier(
                AnalyticsEventNameMapper.FromResourceFlow(flowType));
            Dictionary<string, object> sanitized = AnalyticsPayloadFormatter.BuildResourceParameters(
                flowType, currency, amount, itemType, itemId, balanceAfter, parameters);

            LogToFirebase(eventName, sanitized);
        }

        public void TrackAdFunnel(
            AdFunnelStage stage,
            AdFormat format,
            string placement,
            IReadOnlyDictionary<string, object> parameters = null)
        {
            string eventName = AnalyticsPayloadFormatter.SanitizeIdentifier(
                AnalyticsEventNameMapper.FromAdFunnelStage(stage));
            Dictionary<string, object> sanitized = AnalyticsPayloadFormatter.BuildAdFunnelParameters(
                format, placement, parameters);

            LogToFirebase(eventName, sanitized);
        }

        public void TrackAdImpressionRevenue(AdImpressionRevenueData impressionRevenue)
        {
            Dictionary<string, object> sanitized =
                AnalyticsPayloadFormatter.BuildFirebaseAdImpressionParameters(impressionRevenue);

#if FIREBASE_ANALYTICS_ENABLED
            if (!enableAnalytics)
                return;

            EnqueueOrRun(() =>
            {
                try
                {
                    Parameter[] fbParams = ConvertToFirebaseParameters(sanitized);
                    FirebaseAnalytics.LogEvent(FirebaseAnalytics.EventAdImpression, fbParams);
                    if (verboseLogging)
                    {
                        Debug.Log(
                            $"[FirebaseAnalyticsAdapter] ad_impression | network={impressionRevenue.WinningNetwork} " +
                            $"value={impressionRevenue.RevenueUsd:F6} {impressionRevenue.Currency}");
                    }
                }
                catch (Exception ex)
                {
                    ReportNonFatal(ex);
                }
            });
#endif
        }

        public static void LogNonFatalException(Exception exception)
        {
            if (exception == null)
                return;

#if FIREBASE_CRASHLYTICS_ENABLED
            try
            {
                Crashlytics.LogException(exception);
            }
            catch
            {
                // Never throw from crash-reporting helper.
            }
#endif
        }

        private void LogToFirebase(string eventName, Dictionary<string, object> sanitized)
        {
#if FIREBASE_ANALYTICS_ENABLED
            if (!enableAnalytics)
                return;

            EnqueueOrRun(() =>
            {
                try
                {
                    if (sanitized == null || sanitized.Count == 0)
                    {
                        FirebaseAnalytics.LogEvent(eventName);
                        return;
                    }

                    FirebaseAnalytics.LogEvent(eventName, ConvertToFirebaseParameters(sanitized));
                }
                catch (Exception ex)
                {
                    ReportNonFatal(ex);
                }
            });
#endif
        }

#if FIREBASE_ANALYTICS_ENABLED || FIREBASE_CRASHLYTICS_ENABLED
        private void EnqueueOrRun(Action operation)
        {
            if (initFailed || operation == null)
                return;

            if (isReady)
            {
                operation();
                return;
            }

            if (pendingOperations.Count < MaxPendingOperations)
                pendingOperations.Enqueue(operation);
        }

        private void FlushPendingOperations()
        {
            while (pendingOperations.Count > 0)
            {
                Action op = pendingOperations.Dequeue();
                op?.Invoke();
            }
        }

        private void ReportNonFatal(Exception ex)
        {
            if (verboseLogging)
                Debug.LogWarning($"[FirebaseAnalyticsAdapter] {ex.Message}");
            if (enableCrashlytics)
                LogNonFatalException(ex);
        }
#endif

        private void UpdateCrashlyticsBreadcrumb(AnalyticsProgressionStatus status, string mode, string levelOrModeId)
        {
#if FIREBASE_CRASHLYTICS_ENABLED
            if (!enableCrashlytics)
                return;

            EnqueueOrRun(() =>
            {
                try
                {
                    Crashlytics.SetCustomKey("game_mode", mode ?? string.Empty);
                    Crashlytics.SetCustomKey("level_or_mode", levelOrModeId ?? string.Empty);
                    Crashlytics.Log($"[Progression] {status} | {mode}:{levelOrModeId}");
                }
                catch
                {
                    // Ignore breadcrumb issues cleanly.
                }
            });
#endif
        }

#if FIREBASE_ANALYTICS_ENABLED
        private void ApplyConsentToSdk(bool granted)
        {
            try
            {
                ConsentStatus status = granted ? ConsentStatus.Granted : ConsentStatus.Denied;
                var consentSettings = new Dictionary<ConsentType, ConsentStatus>
                {
                    { ConsentType.AdStorage, status },
                    { ConsentType.AnalyticsStorage, status },
                    { ConsentType.AdUserData, status },
                    { ConsentType.AdPersonalization, status }
                };
                FirebaseAnalytics.SetConsent(consentSettings);
            }
            catch (Exception ex)
            {
                ReportNonFatal(ex);
            }
        }

        private static Parameter[] ConvertToFirebaseParameters(Dictionary<string, object> sanitized)
        {
            var parameters = new Parameter[sanitized.Count];
            int idx = 0;
            foreach (KeyValuePair<string, object> kv in sanitized)
            {
                if (kv.Value is long longVal)
                    parameters[idx++] = new Parameter(kv.Key, longVal);
                else if (kv.Value is double doubleVal)
                    parameters[idx++] = new Parameter(kv.Key, doubleVal);
                else
                    parameters[idx++] = new Parameter(kv.Key, kv.Value?.ToString() ?? string.Empty);
            }
            return parameters;
        }
#endif
    }
}
