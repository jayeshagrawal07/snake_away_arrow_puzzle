using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Standalone controller for the Main Campaign "Golden Power Snake":
/// - Deterministic variable 3-5 level intervals starting strictly at Level 11.
/// - Mid-board / interior candidate selection so outer snakes must be cleared first.
/// - Soft Warm Amber-Gold (#F59E0B / #EAB308) pulse tint without altering snake geometry.
/// - 0.08s staggered slither-out chain-exit for 3-4 nearest remaining snakes with Pause/Restart/rapid-tap guards.
/// </summary>
public sealed class GoldenPowerSnakeController : MonoBehaviour
{
    public const int FirstGoldenLevel = 11;
    public const int MaxChainTargets = 4;
    public const float ChainStaggerDelaySeconds = 0.08f;
    public const float ChainPitchStep = 0.04f;

    public static readonly Color WarmAmberGoldBase = new Color(0.961f, 0.620f, 0.043f, 1f);  // #F59E0B
    public static readonly Color WarmGoldPulseColor = new Color(0.918f, 0.702f, 0.031f, 1f); // #EAB308
    public static readonly Color WarmGoldPeakColor = new Color(0.988f, 0.784f, 0.180f, 1f);  // Soft warm highlight

    private struct CandidateScore
    {
        public SnakeController snake;
        public int wave;
        public int blockerCount;
        public float centerDistanceSq;
    }

    private SnakeController activeGoldenSnake;
    private Coroutine activeChainCoroutine;
    private bool isChainExiting;

    public SnakeController ActiveGoldenSnake => activeGoldenSnake;
    public bool IsChainExiting => isChainExiting;

    /// <summary>
    /// True strictly on Main Campaign levels starting at Level 11 and advancing by deterministic
    /// variable steps in {3, 4, 5}. Never spawns on Levels 1-10 or Challenge Modes.
    /// </summary>
    public static bool IsGoldenPowerLevel(int campaignLevel, bool isChallengeMode)
    {
        if (isChallengeMode || campaignLevel < FirstGoldenLevel)
            return false;

        int cursor = FirstGoldenLevel;
        while (cursor < campaignLevel)
            cursor += GetVariableIntervalStep(cursor);

        return cursor == campaignLevel;
    }

    private static int GetVariableIntervalStep(int cursorLevel)
    {
        unchecked
        {
            uint h = (uint)cursorLevel * 747796405u + 2891336453u;
            h = ((h >> ((int)((h >> 28) & 7u) + 4)) ^ h) * 277803737u;
            h ^= h >> 22;
            return 3 + (int)(h % 3u); // Deterministic non-fixed step in {3, 4, 5}
        }
    }

    public void ResetForLevelChange()
    {
        if (activeChainCoroutine != null)
        {
            StopCoroutine(activeChainCoroutine);
            activeChainCoroutine = null;
        }

        isChainExiting = false;
        activeGoldenSnake = null;
    }

    public void AssignGoldenSnake(SnakeController snake)
    {
        activeGoldenSnake = snake;
        if (snake != null)
            snake.SetGoldenAppearance(WarmAmberGoldBase);
    }

    public bool IsActiveGoldenSnake(SnakeController snake)
    {
        return snake != null && (snake == activeGoldenSnake || snake.isGoldenPowerSnake);
    }

    public void TickPulse(float unscaledTime, bool isPaused)
    {
        if (isPaused || activeGoldenSnake == null)
            return;

        if (activeGoldenSnake.isCleared || activeGoldenSnake.isMoving || activeGoldenSnake.isExiting)
            return;

        if (activeGoldenSnake.isHintHighlighted)
            return;

        float wave = Mathf.Sin(unscaledTime * 3.1f) * 0.5f + 0.5f;
        Color blendedBase = Color.Lerp(WarmAmberGoldBase, WarmGoldPulseColor, wave * 0.55f);
        Color tinted = Color.Lerp(blendedBase, WarmGoldPeakColor, wave * 0.40f);
        activeGoldenSnake.SetColor(tinted);
    }

    /// <summary>
    /// Selects 1 interior snake (preferring blocked wave &gt;= 1 snakes not at the very end of the solve order)
    /// so the player clears 1-3 surrounding outer snakes before freeing the Golden Power Snake.
    /// </summary>
    public static SnakeController SelectGoldenPowerSnakeCandidate(
        IReadOnlyList<SnakeController> snakes,
        int cols,
        int rows)
    {
        if (snakes == null || snakes.Count == 0 || cols <= 0 || rows <= 0)
            return null;

        SnakeController[,] grid = new SnakeController[cols, rows];
        Dictionary<SnakeController, int> indexMap = new Dictionary<SnakeController, int>(snakes.Count);

        for (int i = 0; i < snakes.Count; i++)
        {
            SnakeController s = snakes[i];
            if (s == null || s.isCleared || s.gridCells == null || s.gridCells.Count < 2)
                continue;

            indexMap[s] = i;
            for (int c = 0; c < s.gridCells.Count; c++)
            {
                Vector2Int cell = s.gridCells[c];
                if (cell.x >= 0 && cell.x < cols && cell.y >= 0 && cell.y < rows)
                    grid[cell.x, cell.y] = s;
            }
        }

        List<HashSet<int>> forwardBlockers = new List<HashSet<int>>(snakes.Count);
        for (int i = 0; i < snakes.Count; i++)
            forwardBlockers.Add(new HashSet<int>());

        for (int i = 0; i < snakes.Count; i++)
        {
            SnakeController s = snakes[i];
            if (s == null || s.isCleared || s.gridCells == null || s.gridCells.Count < 2)
                continue;

            Vector2Int head = s.GetGridHead();
            Vector2Int dir = s.GetGridForwardDir();
            if (dir == Vector2Int.zero)
                continue;

            int x = head.x + dir.x;
            int y = head.y + dir.y;
            while (x >= 0 && x < cols && y >= 0 && y < rows)
            {
                SnakeController occ = grid[x, y];
                if (occ != null && occ != s && indexMap.TryGetValue(occ, out int occIdx))
                    forwardBlockers[i].Add(occIdx);

                x += dir.x;
                y += dir.y;
            }
        }

        int[] waves = new int[snakes.Count];
        bool[] resolved = new bool[snakes.Count];
        for (int i = 0; i < waves.Length; i++)
            waves[i] = -1;

        int remainingValid = indexMap.Count;
        int currentWave = 0;
        while (remainingValid > 0)
        {
            List<int> waveCleared = new List<int>();
            for (int i = 0; i < snakes.Count; i++)
            {
                SnakeController s = snakes[i];
                if (s == null || s.isCleared || s.gridCells == null || s.gridCells.Count < 2 || resolved[i])
                    continue;

                bool stillBlocked = false;
                foreach (int b in forwardBlockers[i])
                {
                    if (!resolved[b])
                    {
                        stillBlocked = true;
                        break;
                    }
                }

                if (!stillBlocked)
                    waveCleared.Add(i);
            }

            if (waveCleared.Count == 0)
            {
                for (int i = 0; i < snakes.Count; i++)
                {
                    if (!resolved[i] && snakes[i] != null && !snakes[i].isCleared && snakes[i].gridCells.Count >= 2)
                    {
                        waves[i] = currentWave;
                        resolved[i] = true;
                        remainingValid--;
                    }
                }
                break;
            }

            for (int j = 0; j < waveCleared.Count; j++)
            {
                int idx = waveCleared[j];
                waves[idx] = currentWave;
                resolved[idx] = true;
                remainingValid--;
            }

            currentWave++;
        }

        int maxWave = 0;
        for (int i = 0; i < waves.Length; i++)
        {
            if (waves[i] > maxWave)
                maxWave = waves[i];
        }

        Vector2 boardCenter = new Vector2((cols - 1) * 0.5f, (rows - 1) * 0.5f);
        List<CandidateScore> scored = new List<CandidateScore>(snakes.Count);
        for (int i = 0; i < snakes.Count; i++)
        {
            SnakeController s = snakes[i];
            if (s == null || s.isCleared || s.gridCells == null || s.gridCells.Count < 2)
                continue;

            Vector2 sum = Vector2.zero;
            for (int c = 0; c < s.gridCells.Count; c++)
                sum += s.gridCells[c];
            Vector2 centroid = sum / s.gridCells.Count;

            scored.Add(new CandidateScore
            {
                snake = s,
                wave = Mathf.Max(0, waves[i]),
                blockerCount = forwardBlockers[i].Count,
                centerDistanceSq = (centroid - boardCenter).sqrMagnitude
            });
        }

        if (scored.Count == 0)
            return null;

        int idealUpperWave = Mathf.Max(1, maxWave - 1);
        CandidateScore best = scored[0];
        bool hasBest = false;

        for (int i = 0; i < scored.Count; i++)
        {
            CandidateScore c = scored[i];
            if (!hasBest)
            {
                best = c;
                hasBest = true;
                continue;
            }

            if (IsBetterCandidate(c, best, idealUpperWave))
                best = c;
        }

        return best.snake;
    }

    private static bool IsBetterCandidate(CandidateScore a, CandidateScore b, int idealUpperWave)
    {
        bool aBlocked = a.wave >= 1 && a.blockerCount >= 1;
        bool bBlocked = b.wave >= 1 && b.blockerCount >= 1;
        if (aBlocked != bBlocked)
            return aBlocked;

        bool aMidWave = a.wave >= 1 && a.wave <= idealUpperWave;
        bool bMidWave = b.wave >= 1 && b.wave <= idealUpperWave;
        if (aMidWave != bMidWave)
            return aMidWave;

        bool aWaveOneOrTwo = a.wave == 1 || a.wave == 2;
        bool bWaveOneOrTwo = b.wave == 1 || b.wave == 2;
        if (aWaveOneOrTwo != bWaveOneOrTwo)
            return aWaveOneOrTwo;

        return a.centerDistanceSq < b.centerDistanceSq;
    }

    public bool TryStartChainExit(
        SnakeController sourceGoldenSnake,
        IReadOnlyList<SnakeController> remainingSnakes,
        Func<SnakeController, bool> isImmediatelyClearFn,
        Func<int> getGenerationFn,
        Func<bool> isPausedFn,
        Action onSequenceCompleted)
    {
        if (sourceGoldenSnake == null || isChainExiting || remainingSnakes == null || remainingSnakes.Count == 0)
            return false;

        List<SnakeController> targets = SelectChainTargets(sourceGoldenSnake, remainingSnakes, isImmediatelyClearFn);
        if (targets.Count == 0)
            return false;

        if (activeChainCoroutine != null)
            StopCoroutine(activeChainCoroutine);

        activeGoldenSnake = null;
        isChainExiting = true;
        int startGeneration = getGenerationFn != null ? getGenerationFn() : 0;
        activeChainCoroutine = StartCoroutine(ChainExitRoutine(
            targets, startGeneration, getGenerationFn, isPausedFn, onSequenceCompleted));
        return true;
    }

    private static List<SnakeController> SelectChainTargets(
        SnakeController goldenSnake,
        IReadOnlyList<SnakeController> remainingSnakes,
        Func<SnakeController, bool> isImmediatelyClearFn)
    {
        Vector2 originCenter = ComputeGridCentroid(goldenSnake);
        List<SnakeController> unblocked = new List<SnakeController>(remainingSnakes.Count);
        List<SnakeController> blocked = new List<SnakeController>(remainingSnakes.Count);
        Dictionary<SnakeController, float> distanceCache = new Dictionary<SnakeController, float>(remainingSnakes.Count);

        for (int i = 0; i < remainingSnakes.Count; i++)
        {
            SnakeController candidate = remainingSnakes[i];
            if (candidate == null || candidate == goldenSnake || candidate.isCleared || candidate.isMoving || candidate.isExiting)
                continue;

            float distSq = ComputeMinGridDistanceSq(goldenSnake, candidate, originCenter);
            distanceCache[candidate] = distSq;

            bool isClear = isImmediatelyClearFn != null && isImmediatelyClearFn(candidate);
            if (isClear)
                unblocked.Add(candidate);
            else
                blocked.Add(candidate);
        }

        Comparison<SnakeController> byClosest = (a, b) =>
        {
            float da = distanceCache.TryGetValue(a, out float va) ? va : float.MaxValue;
            float db = distanceCache.TryGetValue(b, out float vb) ? vb : float.MaxValue;
            return da.CompareTo(db);
        };

        unblocked.Sort(byClosest);
        blocked.Sort(byClosest);

        int maxToPick = Mathf.Min(MaxChainTargets, unblocked.Count + blocked.Count);
        List<SnakeController> picked = new List<SnakeController>(maxToPick);

        for (int i = 0; i < unblocked.Count && picked.Count < maxToPick; i++)
            picked.Add(unblocked[i]);
        for (int i = 0; i < blocked.Count && picked.Count < maxToPick; i++)
            picked.Add(blocked[i]);

        return picked;
    }

    private static Vector2 ComputeGridCentroid(SnakeController snake)
    {
        if (snake == null || snake.gridCells == null || snake.gridCells.Count == 0)
            return Vector2.zero;

        Vector2 sum = Vector2.zero;
        for (int i = 0; i < snake.gridCells.Count; i++)
            sum += snake.gridCells[i];
        return sum / snake.gridCells.Count;
    }

    private static float ComputeMinGridDistanceSq(
        SnakeController source,
        SnakeController candidate,
        Vector2 sourceCentroid)
    {
        if (source != null && source.gridCells != null && source.gridCells.Count > 0
            && candidate != null && candidate.gridCells != null && candidate.gridCells.Count > 0)
        {
            float minSq = float.MaxValue;
            for (int i = 0; i < source.gridCells.Count; i++)
            {
                Vector2 a = source.gridCells[i];
                for (int j = 0; j < candidate.gridCells.Count; j++)
                {
                    Vector2 b = candidate.gridCells[j];
                    float sq = (a - b).sqrMagnitude;
                    if (sq < minSq)
                        minSq = sq;
                }
            }
            return minSq;
        }

        Vector2 candCentroid = ComputeGridCentroid(candidate);
        return (candCentroid - sourceCentroid).sqrMagnitude;
    }

    private IEnumerator ChainExitRoutine(
        List<SnakeController> targets,
        int expectedGeneration,
        Func<int> getGenerationFn,
        Func<bool> isPausedFn,
        Action onSequenceCompleted)
    {
        try
        {
            for (int i = 0; i < targets.Count; i++)
            {
                float waited = 0f;
                while (waited < ChainStaggerDelaySeconds)
                {
                    if (getGenerationFn != null && getGenerationFn() != expectedGeneration)
                        yield break;

                    if (isPausedFn != null && isPausedFn())
                    {
                        yield return null;
                        continue;
                    }

                    waited += Mathf.Min(Time.deltaTime, 0.033f);
                    yield return null;
                }

                while (isPausedFn != null && isPausedFn())
                {
                    if (getGenerationFn != null && getGenerationFn() != expectedGeneration)
                        yield break;
                    yield return null;
                }

                if (getGenerationFn != null && getGenerationFn() != expectedGeneration)
                    yield break;

                SnakeController target = targets[i];
                if (target != null && !target.isMoving && !target.isExiting && !target.isCleared)
                {
                    float pitch = 1.0f + ((i + 1) * ChainPitchStep);
                    target.TriggerForceChainExit(pitch);
                }
            }
        }
        finally
        {
            if (getGenerationFn == null || getGenerationFn() == expectedGeneration)
            {
                isChainExiting = false;
                activeChainCoroutine = null;
                onSequenceCompleted?.Invoke();
            }
        }
    }
}
