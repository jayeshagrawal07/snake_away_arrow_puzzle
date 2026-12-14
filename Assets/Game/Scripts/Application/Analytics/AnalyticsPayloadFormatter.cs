using System;
using System.Collections.Generic;
using System.Text;

namespace SnakeEscape.Application
{
    /// <summary>
    /// Normalizes analytics event names, parameters, and Impression-Level Ad Revenue (ILRD)
    /// into GA4 / Firebase Analytics constraints (40-char identifiers, 100-char string values, max 25 params).
    /// </summary>
    public static class AnalyticsPayloadFormatter
    {
        public const int MaxIdentifierLength = 40;
        public const int MaxStringValueLength = 100;
        public const int MaxParametersPerEvent = 25;

        public static string SanitizeIdentifier(string rawName, string fallback = "custom_event")
        {
            if (string.IsNullOrWhiteSpace(rawName))
                return fallback;

            var sb = new StringBuilder(Math.Min(MaxIdentifierLength, rawName.Length));
            for (int i = 0; i < rawName.Length && sb.Length < MaxIdentifierLength; i++)
            {
                char ch = rawName[i];
                if ((ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9') || ch == '_')
                    sb.Append(char.ToLowerInvariant(ch));
                else
                    sb.Append('_');
            }

            if (sb.Length == 0)
                return fallback;

            char first = sb[0];
            if (!((first >= 'a' && first <= 'z') || (first >= 'A' && first <= 'Z')))
                sb.Insert(0, "e_");

            if (sb.Length > MaxIdentifierLength)
                sb.Length = MaxIdentifierLength;

            return sb.ToString();
        }

        public static Dictionary<string, object> SanitizeParameters(IReadOnlyDictionary<string, object> raw)
        {
            var result = new Dictionary<string, object>();
            if (raw == null || raw.Count == 0)
                return result;

            foreach (var kv in raw)
            {
                if (result.Count >= MaxParametersPerEvent)
                    break;

                if (string.IsNullOrWhiteSpace(kv.Key) || kv.Value == null)
                    continue;

                string key = SanitizeIdentifier(kv.Key, "param");
                object val = NormalizeParameterValue(kv.Value);
                if (val != null)
                    result[key] = val;
            }

            return result;
        }

        public static Dictionary<string, object> BuildProgressionParameters(
            AnalyticsProgressionStatus status,
            string mode,
            string levelOrModeId,
            IReadOnlyDictionary<string, object> extra)
        {
            var merged = CopyOrEmpty(extra);
            merged["status"] = status.ToString().ToLowerInvariant();
            if (!string.IsNullOrEmpty(mode))
                merged[AnalyticsParams.Mode] = mode;
            if (!string.IsNullOrEmpty(levelOrModeId))
                merged[AnalyticsParams.LevelOrModeId] = levelOrModeId;
            return SanitizeParameters(merged);
        }

        public static Dictionary<string, object> BuildResourceParameters(
            AnalyticsResourceFlowType flowType,
            string currency,
            int amount,
            string itemType,
            string itemId,
            int balanceAfter,
            IReadOnlyDictionary<string, object> extra)
        {
            var merged = CopyOrEmpty(extra);
            merged["flow"] = flowType == AnalyticsResourceFlowType.Sink ? "sink" : "source";
            merged[AnalyticsParams.Currency] = string.IsNullOrEmpty(currency) ? "coins" : currency;
            merged[AnalyticsParams.Amount] = amount;
            if (flowType == AnalyticsResourceFlowType.Sink)
                merged[AnalyticsParams.Sink] = itemType ?? string.Empty;
            else
                merged[AnalyticsParams.Source] = itemType ?? string.Empty;
            merged["item_id"] = itemId ?? string.Empty;
            merged[AnalyticsParams.BalanceAfter] = balanceAfter;
            return SanitizeParameters(merged);
        }

        public static Dictionary<string, object> BuildAdFunnelParameters(
            AdFormat format,
            string placement,
            IReadOnlyDictionary<string, object> extra)
        {
            var merged = CopyOrEmpty(extra);
            merged[AnalyticsParams.AdFormat] = format.ToString().ToLowerInvariant();
            merged[AnalyticsParams.Placement] = placement ?? string.Empty;
            return SanitizeParameters(merged);
        }

        /// <summary>
        /// Builds GA4 standard ad_impression parameters (paired value + currency always present).
        /// </summary>
        public static Dictionary<string, object> BuildFirebaseAdImpressionParameters(AdImpressionRevenueData ilrd)
        {
            string adUnitName = !string.IsNullOrEmpty(ilrd.Placement)
                ? ilrd.Placement
                : (!string.IsNullOrEmpty(ilrd.AdUnitId) ? ilrd.AdUnitId : ilrd.Format.ToString().ToLowerInvariant());

            var dict = new Dictionary<string, object>
            {
                { "value", ilrd.RevenueUsd },
                { "currency", ilrd.Currency },
                { "ad_platform", ilrd.MediationPlatform },
                { "ad_source", ilrd.WinningNetwork },
                { "ad_format", ilrd.Format.ToString().ToLowerInvariant() },
                { "ad_unit_name", adUnitName },
                { AnalyticsParams.AdUnitId, ilrd.AdUnitId },
                { AnalyticsParams.Precision, ilrd.Precision }
            };
            return SanitizeParameters(dict);
        }

        private static Dictionary<string, object> CopyOrEmpty(IReadOnlyDictionary<string, object> source)
        {
            var dict = new Dictionary<string, object>();
            if (source == null)
                return dict;

            foreach (var kv in source)
            {
                if (!string.IsNullOrWhiteSpace(kv.Key) && kv.Value != null)
                    dict[kv.Key] = kv.Value;
            }
            return dict;
        }

        private static object NormalizeParameterValue(object value)
        {
            if (value is bool b)
                return b ? 1L : 0L;
            if (value is int i)
                return (long)i;
            if (value is long l)
                return l;
            if (value is float f)
                return float.IsNaN(f) || float.IsInfinity(f) ? 0d : (double)f;
            if (value is double d)
                return double.IsNaN(d) || double.IsInfinity(d) ? 0d : d;
            if (value is decimal dec)
                return (double)dec;

            string text = value.ToString() ?? string.Empty;
            if (text.Length > MaxStringValueLength)
                text = text.Substring(0, MaxStringValueLength);
            return text;
        }
    }
}
