using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>
/// Provides disjoint deterministic 32-bit seed generation per game mode and a
/// rolling 100-entry 64-bit played-board fingerprint history persisted in PlayerPrefs
/// so Campaign levels and Challenge Mode runs never collide or repeat recently played layouts.
/// </summary>
public static class LevelSeedGuard
{
    public const uint CampaignSalt = 0x1A2B3C4Du;
    public const uint DailySalt = 0x5E6F7A8Bu;
    public const uint RushSalt = 0x9C0D1E2Fu;
    public const uint ZeroHeartsSalt = 0xB3C4D5E7u;
    public const uint OneHeartSalt = 0xD4E5F6A1u;
    public const uint MoveMasterSalt = 0xF1E2D3C5u;

    public const int MaxDedupeRetries = 6;
    private const int MaxHistoryCount = 100;
    private const string PlayedHistoryPrefsKey = "SnakePuzzle_PlayedBoardSignatures_v1";

    private struct HistoryEntry
    {
        public string sourceKey;
        public string sigHex;
    }

    private static readonly List<HistoryEntry> cachedHistory = new List<HistoryEntry>(MaxHistoryCount + 4);
    private static bool historyLoaded;

    public static int MixSeed(uint modeSalt, int primaryIndex, int secondaryIndex)
    {
        unchecked
        {
            uint h = modeSalt ^ 0x9E3779B9u;
            h ^= (uint)primaryIndex * 0x85EBCA6Bu;
            h = (h << 13) | (h >> 19);
            h *= 0xC2B2AE35u;
            h ^= (uint)secondaryIndex * 0x27D4EB2Fu;
            h ^= h >> 16;
            h *= 0x85EBCA6Bu;
            h ^= h >> 13;
            h *= 0xC2B2AE35u;
            h ^= h >> 16;
            int result = (int)(h & 0x7FFFFFFFu);
            return result == 0 ? 1 : result;
        }
    }

    public static int AllocatePlayCounter(string prefsKey)
    {
        int next = PlayerPrefs.GetInt(prefsKey, 0) + 1;
        PlayerPrefs.SetInt(prefsKey, next);
        PlayerPrefs.Save();
        return next;
    }

    public static ulong ComputeBoardSignature(
        int shapeId,
        int cols,
        int rows,
        List<List<Vector2Int>> paths)
    {
        unchecked
        {
            const ulong fnvOffset = 14695981039346656037ul;
            const ulong fnvPrime = 1099511628211ul;

            ulong hash = fnvOffset;
            hash = (hash ^ (uint)shapeId) * fnvPrime;
            hash = (hash ^ (uint)cols) * fnvPrime;
            hash = (hash ^ (uint)rows) * fnvPrime;

            int snakeCount = paths != null ? paths.Count : 0;
            hash = (hash ^ (uint)snakeCount) * fnvPrime;

            if (paths != null)
            {
                int limit = Math.Min(12, snakeCount);
                for (int i = 0; i < limit; i++)
                {
                    List<Vector2Int> path = paths[i];
                    if (path == null || path.Count == 0)
                    {
                        hash = (hash ^ 0xFFFFFFFFu) * fnvPrime;
                        continue;
                    }

                    Vector2Int head = path[0];
                    Vector2Int tail = path[path.Count - 1];
                    hash = (hash ^ (uint)(head.x & 0xFFFF) ^ ((uint)(head.y & 0xFFFF) << 16)) * fnvPrime;
                    hash = (hash ^ (uint)(tail.x & 0xFFFF) ^ ((uint)(tail.y & 0xFFFF) << 16)) * fnvPrime;
                }
            }

            // Final 64-bit SplitMix avalanche
            hash ^= hash >> 30;
            hash *= 0xBF58476D1CE4E5B9ul;
            hash ^= hash >> 27;
            hash *= 0x94D049BB133111EBul;
            hash ^= hash >> 31;
            return hash == 0ul ? 1ul : hash;
        }
    }

    public static bool IsDuplicateForOtherSource(string sourceKey, ulong signature)
    {
        EnsureLoaded();
        string sigHex = signature.ToString("X16", CultureInfo.InvariantCulture);

        for (int i = 0; i < cachedHistory.Count; i++)
        {
            HistoryEntry entry = cachedHistory[i];
            if (string.Equals(entry.sigHex, sigHex, StringComparison.Ordinal)
                && !string.Equals(entry.sourceKey, sourceKey, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    public static void RecordSignature(string sourceKey, ulong signature)
    {
        EnsureLoaded();
        string safeKey = string.IsNullOrEmpty(sourceKey) ? "_" : sourceKey.Replace('|', '_').Replace(',', '_');
        string sigHex = signature.ToString("X16", CultureInfo.InvariantCulture);

        for (int i = cachedHistory.Count - 1; i >= 0; i--)
        {
            HistoryEntry existing = cachedHistory[i];
            if (string.Equals(existing.sourceKey, safeKey, StringComparison.Ordinal)
                && string.Equals(existing.sigHex, sigHex, StringComparison.Ordinal))
            {
                cachedHistory.RemoveAt(i);
            }
        }

        cachedHistory.Add(new HistoryEntry { sourceKey = safeKey, sigHex = sigHex });
        while (cachedHistory.Count > MaxHistoryCount)
            cachedHistory.RemoveAt(0);

        SaveHistory();
    }

    private static void EnsureLoaded()
    {
        if (historyLoaded) return;
        historyLoaded = true;
        cachedHistory.Clear();

        string raw = PlayerPrefs.GetString(PlayedHistoryPrefsKey, string.Empty);
        if (string.IsNullOrEmpty(raw))
            return;

        string[] items = raw.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
        int start = Math.Max(0, items.Length - MaxHistoryCount);
        for (int i = start; i < items.Length; i++)
        {
            int sep = items[i].IndexOf('|');
            if (sep <= 0 || sep >= items[i].Length - 1)
                continue;

            cachedHistory.Add(new HistoryEntry
            {
                sourceKey = items[i].Substring(0, sep),
                sigHex = items[i].Substring(sep + 1)
            });
        }
    }

    private static void SaveHistory()
    {
        string[] packed = new string[cachedHistory.Count];
        for (int i = 0; i < cachedHistory.Count; i++)
            packed[i] = $"{cachedHistory[i].sourceKey}|{cachedHistory[i].sigHex}";

        PlayerPrefs.SetString(PlayedHistoryPrefsKey, string.Join(",", packed));
        PlayerPrefs.Save();
    }
}
