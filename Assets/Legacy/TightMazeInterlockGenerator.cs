using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Allocation-light procedural tight-packing snake maze generator for Campaign (Level 6+)
/// and Challenge modes (1-Minute Rush, Zero Hearts, Daily Challenge).
/// Produces 96%-100% active mask occupancy with long (6-16 cell) multi-bend winding snakes,
/// clean >=4-cell thick silhouettes, anti-same-direction adjacency, 4-direction balance,
/// and verified anti-domino peel topology.
/// </summary>
public static class TightMazeInterlockGenerator
{
    public enum SilhouetteShape
    {
        FullRectangle = 0,
        Heart = 1,
        Diamond = 2,
        Crown = 3,
        Shield = 4,
        SquareBlock = 5,
        Hourglass = 6,
        Butterfly = 7,
        Hexagon = 8,
        PlusCross = 9,
        AppleLeaf = 10,
        PacManCrescent = 11
    }

    public struct BoardSpec
    {
        public string tierName;
        public int cols;
        public int rows;
        public int minSnakes;
        public int idealSnakes;
        public int maxSnakes;
        public int minSnakeLen;
        public int maxSnakeLen;
        public int minInitialFree;
        public int maxInitialFree;
        public int minWaves;
        public float maxAvgFreeFirst65Pct;
        public int maxSimultaneousFreeLimit;
        public float minOuterBlockedPct;
        public bool isSpike;
        public bool preferSingleKey;
        public bool enforceAntiDomino;
        public bool enforceDirBalance;
    }

    public struct PeelMetrics
    {
        public bool isSolvable;
        public int snakeCount;
        public int occupiedCells;
        public int activeMaskCells;
        public float fillRatio;
        public int initialFreeCount;
        public int totalWaves;
        public int maxSimultaneousFreeFirst65Pct;
        public float avgSimultaneousFreeFirst65Pct;
        public int longRangeLockCount;
        public int twoCellStubCount;
        public int underSixCount;
        public float outerBlockedPct;
        public float minDirRatio;
        public float maxDirRatio;
        public float sameDirAdjRatio;
        public float oppAndPerpAdjRatio;
    }

    private struct XorShift32
    {
        private uint state;

        public XorShift32(int seed)
        {
            state = unchecked((uint)seed);
            if (state == 0u) state = 0x9E3779B9u;
            NextUInt();
        }

        public uint NextUInt()
        {
            uint x = state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            state = x == 0u ? 0x6D2B79F5u : x;
            return state;
        }

        public int Range(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            return minInclusive + (int)(NextUInt() % (uint)(maxExclusive - minInclusive));
        }
    }

    private struct HeadCandidate
    {
        public int cellIdx;
        public int dir;
        public int score;
        public int maskRayLen;
    }

    private struct TempSnake
    {
        public int[] cells;
        public int len;
        public int dir;
        public bool hasBlocker;
    }

    private sealed class Workspace
    {
        public bool[] mask = Array.Empty<bool>();
        public bool[] occupied = Array.Empty<bool>();
        public int[] cellOwner = Array.Empty<int>();
        public int[] rayUnblocked = Array.Empty<int>();
        public int[] rayTotal = Array.Empty<int>();
        public int[] rayBestDist = Array.Empty<int>();
        public int[] maxExitAfterIdx = Array.Empty<int>();
        public int[] visitStamp = Array.Empty<int>();
        public int[] bfsQueue = Array.Empty<int>();
        public bool[] holeVisited = Array.Empty<bool>();
        public int[] compIds = Array.Empty<int>();
        public int[] peelOrder = Array.Empty<int>();
        public int[] peelRemoved = Array.Empty<int>();
        public int[] candidateDirs = new int[4];
        public int[] tmpPath = new int[32];
        public int[] workPath = new int[32];
        public int stampCounter = 1;

        public void EnsureCapacity(int totalCells, int maxSnakesCap)
        {
            if (mask.Length < totalCells)
            {
                mask = new bool[totalCells];
                occupied = new bool[totalCells];
                cellOwner = new int[totalCells];
                rayUnblocked = new int[totalCells];
                rayTotal = new int[totalCells];
                rayBestDist = new int[totalCells];
                maxExitAfterIdx = new int[totalCells];
                visitStamp = new int[totalCells];
                bfsQueue = new int[totalCells];
                holeVisited = new bool[totalCells];
                compIds = new int[totalCells];
                stampCounter = 1;
            }
            if (peelOrder.Length < maxSnakesCap)
            {
                peelOrder = new int[maxSnakesCap];
                peelRemoved = new int[maxSnakesCap];
            }
        }
    }

    // 0: Up(+Y), 1: Right(+X), 2: Down(-Y), 3: Left(-X)
    private static readonly int[] Dx = { 0, 1, 0, -1 };
    private static readonly int[] Dy = { 1, 0, -1, 0 };

    public static SilhouetteShape SelectCampaignShape(int level)
    {
        const int shapeCount = 12;
        int offset = Math.Max(0, level - 6);
        int cycleIdx = offset / shapeCount;
        int slotIdx = offset % shapeCount;

        int[] deck = new int[shapeCount];
        int prevLast = (int)SilhouetteShape.FullRectangle;

        for (int c = 0; c <= cycleIdx; c++)
        {
            for (int i = 0; i < shapeCount; i++)
                deck[i] = i;

            uint s = unchecked(0x9E3779B9u ^ (uint)(c + 1) * 0x85EBCA6Bu);
            for (int i = shapeCount - 1; i > 0; i--)
            {
                s ^= s << 13;
                s ^= s >> 17;
                s ^= s << 5;
                int j = (int)(s % (uint)(i + 1));
                int tmp = deck[i];
                deck[i] = deck[j];
                deck[j] = tmp;
            }

            if (deck[0] == prevLast)
            {
                int tmp = deck[0];
                deck[0] = deck[1];
                deck[1] = tmp;
            }
            prevLast = deck[shapeCount - 1];
        }

        return (SilhouetteShape)deck[slotIdx];
    }

    public static BoardSpec GetCampaignSpec(int level)
    {
        if (level == 6)
            return new BoardSpec
            {
                tierName = "Playful Flow",
                cols = 14, rows = 15,
                minSnakes = 25, idealSnakes = 28, maxSnakes = 32,
                minSnakeLen = 6, maxSnakeLen = 14,
                minInitialFree = 1, maxInitialFree = 3, minWaves = 11,
                maxAvgFreeFirst65Pct = 3.8f, maxSimultaneousFreeLimit = 5, minOuterBlockedPct = 72f,
                isSpike = false, preferSingleKey = false, enforceAntiDomino = false, enforceDirBalance = true
            };
        if (level == 7)
            return new BoardSpec
            {
                tierName = "Playful Flow",
                cols = 15, rows = 17,
                minSnakes = 31, idealSnakes = 34, maxSnakes = 38,
                minSnakeLen = 6, maxSnakeLen = 15,
                minInitialFree = 1, maxInitialFree = 3, minWaves = 13,
                maxAvgFreeFirst65Pct = 3.6f, maxSimultaneousFreeLimit = 5, minOuterBlockedPct = 74f,
                isSpike = false, preferSingleKey = false, enforceAntiDomino = false, enforceDirBalance = true
            };
        if (level == 8)
            return new BoardSpec
            {
                tierName = "Tricky Spike",
                cols = 17, rows = 20,
                minSnakes = 40, idealSnakes = 44, maxSnakes = 48,
                minSnakeLen = 6, maxSnakeLen = 16,
                minInitialFree = 1, maxInitialFree = 1, minWaves = 16,
                maxAvgFreeFirst65Pct = 2.5f, maxSimultaneousFreeLimit = 4, minOuterBlockedPct = 82f,
                isSpike = true, preferSingleKey = true, enforceAntiDomino = true, enforceDirBalance = true
            };
        if (level == 9)
            return new BoardSpec
            {
                tierName = "Playful Breather",
                cols = 16, rows = 18,
                minSnakes = 34, idealSnakes = 38, maxSnakes = 42,
                minSnakeLen = 6, maxSnakeLen = 15,
                minInitialFree = 1, maxInitialFree = 3, minWaves = 14,
                maxAvgFreeFirst65Pct = 3.4f, maxSimultaneousFreeLimit = 5, minOuterBlockedPct = 75f,
                isSpike = false, preferSingleKey = false, enforceAntiDomino = false, enforceDirBalance = true
            };
        if (level == 10)
            return new BoardSpec
            {
                tierName = "Normal Boss Spike",
                cols = 19, rows = 22,
                minSnakes = 50, idealSnakes = 54, maxSnakes = 58,
                minSnakeLen = 6, maxSnakeLen = 16,
                minInitialFree = 1, maxInitialFree = 1, minWaves = 19,
                maxAvgFreeFirst65Pct = 2.35f, maxSimultaneousFreeLimit = 4, minOuterBlockedPct = 84f,
                isSpike = true, preferSingleKey = true, enforceAntiDomino = true, enforceDirBalance = true
            };

        int cycle = (level - 11) % 4;
        int tierIdx = Math.Max(0, (level - 11) / 4);
        int tierBonus = tierIdx * 10;

        switch (cycle)
        {
            case 0:
            {
                int target = Math.Min(112, 54 + tierBonus);
                int area = target * 8;
                int c = Math.Clamp((int)Math.Round(Math.Sqrt(area * 0.88f)), 18, 30);
                int r = Math.Clamp((int)Math.Ceiling(area / (double)c), 20, 34);
                return new BoardSpec
                {
                    tierName = "Playful Hard Flow",
                    cols = c, rows = r,
                    minSnakes = target - 4, idealSnakes = target, maxSnakes = target + 5,
                    minSnakeLen = 6, maxSnakeLen = 16,
                    minInitialFree = 1, maxInitialFree = 2, minWaves = 18,
                    maxAvgFreeFirst65Pct = 3.1f, maxSimultaneousFreeLimit = 5, minOuterBlockedPct = 76f,
                    isSpike = false, preferSingleKey = false, enforceAntiDomino = true, enforceDirBalance = true
                };
            }
            case 1:
            {
                int target = Math.Min(124, 62 + tierBonus);
                int area = target * 8;
                int c = Math.Clamp((int)Math.Round(Math.Sqrt(area * 0.88f)), 19, 31);
                int r = Math.Clamp((int)Math.Ceiling(area / (double)c), 22, 35);
                return new BoardSpec
                {
                    tierName = "Rhythmic Interlock Flow",
                    cols = c, rows = r,
                    minSnakes = target - 4, idealSnakes = target, maxSnakes = target + 5,
                    minSnakeLen = 6, maxSnakeLen = 16,
                    minInitialFree = 1, maxInitialFree = 2, minWaves = 20,
                    maxAvgFreeFirst65Pct = 2.9f, maxSimultaneousFreeLimit = 5, minOuterBlockedPct = 78f,
                    isSpike = false, preferSingleKey = false, enforceAntiDomino = true, enforceDirBalance = true
                };
            }
            case 2:
            {
                int target = Math.Min(138, 76 + tierBonus);
                int area = (int)(target * 8.15f);
                int c = Math.Clamp((int)Math.Round(Math.Sqrt(area * 0.88f)), 22, 33);
                int r = Math.Clamp((int)Math.Ceiling(area / (double)c), 24, 37);
                return new BoardSpec
                {
                    tierName = "Tricky Trap Spike",
                    cols = c, rows = r,
                    minSnakes = target - 4, idealSnakes = target, maxSnakes = target + 5,
                    minSnakeLen = 6, maxSnakeLen = 16,
                    minInitialFree = 1, maxInitialFree = 1, minWaves = 24,
                    maxAvgFreeFirst65Pct = 2.45f, maxSimultaneousFreeLimit = 4, minOuterBlockedPct = 82f,
                    isSpike = true, preferSingleKey = true, enforceAntiDomino = true, enforceDirBalance = true
                };
            }
            default:
            {
                int target = Math.Min(152, 92 + tierBonus);
                int area = (int)(target * 8.25f);
                int c = Math.Clamp((int)Math.Round(Math.Sqrt(area * 0.88f)), 24, 35);
                int r = Math.Clamp((int)Math.Ceiling(area / (double)c), 26, 39);
                return new BoardSpec
                {
                    tierName = "Brutal Hard Boss Spike",
                    cols = c, rows = r,
                    minSnakes = target - 4, idealSnakes = target, maxSnakes = Math.Min(158, target + 5),
                    minSnakeLen = 6, maxSnakeLen = 16,
                    minInitialFree = 1, maxInitialFree = 1, minWaves = 28,
                    maxAvgFreeFirst65Pct = 2.05f, maxSimultaneousFreeLimit = 3, minOuterBlockedPct = 85f,
                    isSpike = true, preferSingleKey = true, enforceAntiDomino = true, enforceDirBalance = true
                };
            }
        }
    }

    public static BoardSpec GetOneMinuteRushSpec(int variantIdx, out bool[,] mask, out int activeCells)
    {
        // Strictly 40-45 snakes on a right-sized grid (~345-380 active cells for avg len ~8.2)
        SilhouetteShape[] rushShapes =
        {
            SilhouetteShape.FullRectangle,
            SilhouetteShape.Hourglass,
            SilhouetteShape.Crown,
            SilhouetteShape.Butterfly,
            SilhouetteShape.Shield,
            SilhouetteShape.Diamond,
            SilhouetteShape.Heart,
            SilhouetteShape.Hexagon,
            SilhouetteShape.PlusCross,
            SilhouetteShape.PacManCrescent
        };
        SilhouetteShape shape = rushShapes[((variantIdx % rushShapes.Length) + rushShapes.Length) % rushShapes.Length];

        BoardSpec baseSpec = new BoardSpec
        {
            tierName = "1-Minute Rush",
            cols = 18, rows = 20,
            minSnakes = 40, idealSnakes = 42, maxSnakes = 45,
            minSnakeLen = 6, maxSnakeLen = 15,
            minInitialFree = 1, maxInitialFree = 2, minWaves = 14,
            maxAvgFreeFirst65Pct = 2.8f, maxSimultaneousFreeLimit = 5, minOuterBlockedPct = 76f,
            isSpike = false, preferSingleKey = false, enforceAntiDomino = true, enforceDirBalance = true
        };

        BuildShapedSpecAndMask(baseSpec, shape, 8.65f, out BoardSpec shapedSpec, out mask, out activeCells);
        shapedSpec.minSnakes = 40;
        shapedSpec.idealSnakes = 42;
        shapedSpec.maxSnakes = 45;
        return shapedSpec;
    }

    public static BoardSpec GetZeroHeartsSpec(int variantIdx, out bool[,] mask, out int activeCells)
    {
        SilhouetteShape[] zhShapes =
        {
            SilhouetteShape.PlusCross,
            SilhouetteShape.SquareBlock,
            SilhouetteShape.Diamond,
            SilhouetteShape.Hexagon,
            SilhouetteShape.Shield,
            SilhouetteShape.AppleLeaf
        };
        SilhouetteShape shape = zhShapes[((variantIdx % zhShapes.Length) + zhShapes.Length) % zhShapes.Length];

        BoardSpec baseSpec = new BoardSpec
        {
            tierName = "Zero Hearts",
            cols = 23, rows = 26,
            minSnakes = 68, idealSnakes = 74, maxSnakes = 82,
            minSnakeLen = 6, maxSnakeLen = 16,
            minInitialFree = 1, maxInitialFree = 1, minWaves = 24,
            maxAvgFreeFirst65Pct = 2.05f, maxSimultaneousFreeLimit = 3, minOuterBlockedPct = 84f,
            isSpike = true, preferSingleKey = true, enforceAntiDomino = true, enforceDirBalance = true
        };

        BuildShapedSpecAndMask(baseSpec, shape, 8.0f, out BoardSpec shapedSpec, out mask, out activeCells);
        return shapedSpec;
    }

    public static BoardSpec GetDailyChallengeSpec(int variantIdx, out bool[,] mask, out int activeCells)
    {
        bool isMasterLabyrinth = (variantIdx % 2) == 0;
        SilhouetteShape[] dailyShapes =
        {
            SilhouetteShape.Heart,
            SilhouetteShape.Crown,
            SilhouetteShape.Hourglass,
            SilhouetteShape.Butterfly,
            SilhouetteShape.Shield,
            SilhouetteShape.AppleLeaf,
            SilhouetteShape.PacManCrescent,
            SilhouetteShape.Diamond,
            SilhouetteShape.Hexagon,
            SilhouetteShape.PlusCross
        };
        SilhouetteShape shape = isMasterLabyrinth
            ? SilhouetteShape.FullRectangle
            : dailyShapes[((variantIdx / 2) % dailyShapes.Length + dailyShapes.Length) % dailyShapes.Length];

        BoardSpec baseSpec = new BoardSpec
        {
            tierName = "Daily Challenge",
            cols = 28, rows = 36,
            minSnakes = 120, idealSnakes = 132, maxSnakes = 152,
            minSnakeLen = 6, maxSnakeLen = 16,
            minInitialFree = 1, maxInitialFree = 1, minWaves = 28,
            maxAvgFreeFirst65Pct = 2.05f, maxSimultaneousFreeLimit = 3, minOuterBlockedPct = 85f,
            isSpike = true, preferSingleKey = true, enforceAntiDomino = true, enforceDirBalance = true
        };

        BuildShapedSpecAndMask(baseSpec, shape, 8.15f, out BoardSpec shapedSpec, out mask, out activeCells);
        return shapedSpec;
    }

    public static void BuildShapedSpecAndMask(
        BoardSpec baseSpec,
        SilhouetteShape shape,
        float targetAvgLen,
        out BoardSpec shapedSpec,
        out bool[,] shapeMask,
        out int activeMaskCells)
    {
        shapedSpec = baseSpec;
        int targetArea = Math.Max(baseSpec.cols * baseSpec.rows, (int)Math.Round(baseSpec.idealSnakes * targetAvgLen));

        if (shape == SilhouetteShape.FullRectangle)
        {
            int rectArea = baseSpec.cols * baseSpec.rows;
            if (rectArea < targetArea)
            {
                float ratio = (float)Math.Sqrt(targetArea / (double)Math.Max(1, rectArea));
                shapedSpec.cols = Math.Clamp((int)Math.Round(baseSpec.cols * ratio), baseSpec.cols, 38);
                shapedSpec.rows = Math.Clamp((int)Math.Ceiling(targetArea / (double)shapedSpec.cols), baseSpec.rows, 44);
            }
            shapeMask = BuildCleanThickMask(shapedSpec.cols, shapedSpec.rows, shape, out activeMaskCells);
            return;
        }

        if (shape == SilhouetteShape.SquareBlock)
        {
            int side = Math.Clamp((int)Math.Ceiling(Math.Sqrt(targetArea)), Math.Max(12, baseSpec.cols), 38);
            shapedSpec.cols = side;
            shapedSpec.rows = side;
            shapeMask = BuildCleanThickMask(side, side, shape, out activeMaskCells);
            return;
        }

        float aspect = GetPreferredShapeAspect(shape, baseSpec.cols / (float)Math.Max(1, baseSpec.rows));
        float estFill = GetEstimatedShapeFill(shape);

        int startRows = Math.Clamp((int)Math.Round(Math.Sqrt(targetArea / Math.Max(0.45f, estFill * aspect))), 12, 42);
        int idealGoal = targetArea;
        int minAcceptable = (int)(targetArea * 0.96f);

        int bestCols = Math.Clamp((int)Math.Round(startRows * aspect), 12, 40);
        int bestRows = startRows;
        bool[,] bestMask = null;
        int bestActive = 0;
        int bestDiff = int.MaxValue;

        for (int step = -3; step <= 8; step++)
        {
            int candR = Math.Clamp(startRows + step, 12, 42);
            int candC = Math.Clamp((int)Math.Round(candR * aspect), 12, 40);
            for (int dc = -1; dc <= 1; dc++)
            {
                int testC = Math.Clamp(candC + dc, 12, 40);
                bool[,] testMask = BuildCleanThickMask(testC, candR, shape, out int active);
                int diff = Math.Abs(active - idealGoal);
                if (active < minAcceptable)
                    diff += (minAcceptable - active) * 10;

                if (diff < bestDiff)
                {
                    bestDiff = diff;
                    bestCols = testC;
                    bestRows = candR;
                    bestMask = testMask;
                    bestActive = active;
                }
            }
        }

        shapedSpec.cols = bestCols;
        shapedSpec.rows = bestRows;
        shapeMask = bestMask ?? BuildCleanThickMask(bestCols, bestRows, shape, out bestActive);
        activeMaskCells = bestActive;
    }

    private static float GetPreferredShapeAspect(SilhouetteShape shape, float fallback)
    {
        switch (shape)
        {
            case SilhouetteShape.SquareBlock:
            case SilhouetteShape.PlusCross:
            case SilhouetteShape.AppleLeaf:
            case SilhouetteShape.PacManCrescent:
                return 1.00f;
            case SilhouetteShape.Butterfly:
                return 1.08f;
            case SilhouetteShape.Crown:
                return 1.04f;
            case SilhouetteShape.Hourglass:
                return 0.88f;
            case SilhouetteShape.Heart:
            case SilhouetteShape.Diamond:
            case SilhouetteShape.Shield:
            case SilhouetteShape.Hexagon:
                return 0.94f;
            default:
                return fallback;
        }
    }

    private static float GetEstimatedShapeFill(SilhouetteShape shape)
    {
        switch (shape)
        {
            case SilhouetteShape.PlusCross: return 0.65f;
            case SilhouetteShape.Butterfly: return 0.64f;
            case SilhouetteShape.Hourglass: return 0.68f;
            case SilhouetteShape.Diamond: return 0.63f;
            case SilhouetteShape.Crown: return 0.72f;
            case SilhouetteShape.Heart: return 0.71f;
            case SilhouetteShape.PacManCrescent: return 0.72f;
            case SilhouetteShape.AppleLeaf: return 0.74f;
            case SilhouetteShape.Hexagon:
            case SilhouetteShape.Shield: return 0.76f;
            default: return 1.0f;
        }
    }

    public static bool IsCellInsideCleanShape(int x, int y, int cols, int rows, SilhouetteShape shape)
    {
        if (shape == SilhouetteShape.FullRectangle || shape == SilhouetteShape.SquareBlock)
            return true;

        float nx = cols > 1 ? ((x / (float)(cols - 1)) * 2f) - 1f : 0f;
        float ny = rows > 1 ? ((y / (float)(rows - 1)) * 2f) - 1f : 0f;
        float ax = Math.Abs(nx);
        float ay = Math.Abs(ny);
        float minArmHalf = Math.Max(0.36f, 4.2f / Math.Max(4, Math.Min(cols, rows)));

        switch (shape)
        {
            case SilhouetteShape.Heart:
            {
                if (ny < -0.92f) return false;
                float hx = nx * 1.02f;
                float hy = ny * 1.08f + 0.12f;
                float a = hx * hx + hy * hy - 1.04f;
                bool heartBody = (a * a * a - hx * hx * hy * hy * hy) <= 0.10f;
                if (!heartBody) return false;
                if (ny < -0.78f && ax < minArmHalf * 0.55f) return true;
                return true;
            }
            case SilhouetteShape.Diamond:
                return (ax + ay) <= 1.22f && ax <= 0.96f && ay <= 0.92f;
            case SilhouetteShape.Crown:
            {
                if (ny < -0.92f || ax > 0.96f) return false;
                float maxHalf = Lerp(0.86f, 0.96f, InverseLerp(-0.92f, 0.84f, ny));
                if (ax > maxHalf) return false;
                if (ny <= 0.14f) return true;
                // 3 broad architectural prongs (>= 4 cells thick each)
                bool leftProng = nx <= -0.34f && ny <= 0.88f;
                bool centerProng = ax <= 0.28f && ny <= 0.96f;
                bool rightProng = nx >= 0.34f && ny <= 0.88f;
                bool valley = ny <= 0.44f;
                return leftProng || centerProng || rightProng || valley;
            }
            case SilhouetteShape.Shield:
            {
                if (ny < -0.92f || ax > 0.94f) return false;
                if (ny >= -0.04f)
                    return ny <= (0.88f + 0.08f * (float)Math.Cos(nx * Math.PI));
                float taper = (float)Math.Pow(Math.Clamp((ny + 0.92f) / 0.88f, 0f, 1f), 0.52f);
                return ax <= Math.Max(0.24f, 0.94f * taper);
            }
            case SilhouetteShape.Hourglass:
            {
                if (ay > 0.96f) return false;
                float halfW = ay >= 0.74f
                    ? 0.94f
                    : Lerp(Math.Max(0.42f, minArmHalf * 1.15f), 0.94f, SmoothStep(0f, 1f, ay / 0.74f));
                return ax <= halfW;
            }
            case SilhouetteShape.Butterfly:
            {
                if (ax <= Math.Max(0.32f, minArmHalf * 0.9f) && ay <= 0.86f)
                    return true;
                float ux = (ax - 0.50f) / 0.48f;
                float uy = (ny - (0.34f + ax * 0.18f)) / 0.50f;
                if (ux * ux + uy * uy <= 1.0f) return true;
                float lx = (ax - 0.44f) / 0.44f;
                float ly = (ny + 0.44f) / 0.44f;
                return (lx * lx + ly * ly) <= 1.0f;
            }
            case SilhouetteShape.Hexagon:
                return ax <= 0.94f && ay <= 0.94f && (ax * 0.52f + ay) <= 1.10f;
            case SilhouetteShape.PlusCross:
                return (ax <= Math.Max(0.42f, minArmHalf) && ay <= 0.96f)
                    || (ay <= Math.Max(0.42f, minArmHalf) && ax <= 0.96f);
            case SilhouetteShape.AppleLeaf:
            {
                // Plump solid apple body with clean leaf crest and thick stem top
                bool mainBody = ((ax * ax) / (0.94f * 0.94f) + ((ny + 0.10f) * (ny + 0.10f)) / (0.82f * 0.82f)) <= 1.0f;
                bool cleftIndent = ny > 0.56f && ax < 0.16f && (nx > 0f);
                bool topLeaf = ny >= 0.52f && ny <= 0.96f && nx >= 0.04f && nx <= 0.74f
                    && Math.Abs((ny - 0.74f) - (nx - 0.36f) * 0.35f) <= 0.24f;
                bool stemPad = ny >= 0.48f && ny <= 0.92f && nx >= -0.24f && nx <= 0.18f;
                return (mainBody && !cleftIndent) || topLeaf || stemPad;
            }
            case SilhouetteShape.PacManCrescent:
            {
                float r2 = nx * nx + ny * ny;
                if (r2 > 0.96f * 0.96f) return false;
                // Wide clean mouth wedge leaving >= 5-cell thick upper & lower jaws
                bool inMouth = nx > 0.14f && ay < nx * 0.58f;
                return !inMouth;
            }
            default:
                return true;
        }
    }

    public static bool[,] BuildCleanThickMask(int cols, int rows, SilhouetteShape shape, out int activeCount)
    {
        bool[,] raw = new bool[cols, rows];
        activeCount = 0;
        for (int x = 0; x < cols; x++)
        {
            for (int y = 0; y < rows; y++)
            {
                if (IsCellInsideCleanShape(x, y, cols, rows, shape))
                {
                    raw[x, y] = true;
                    activeCount++;
                }
            }
        }

        if (shape == SilhouetteShape.FullRectangle || shape == SilhouetteShape.SquareBlock)
            return raw;

        return CleanseBinaryMaskThickness(raw, cols, rows, 3, out activeCount);
    }

    /// <summary>
    /// Cleans any silhouette or challenge mask so there are zero isolated islands,
    /// zero internal 1-cell pinholes, and zero 1-cell/2-cell needle tips.
    /// </summary>
    public static bool[,] CleanseBinaryMaskThickness(bool[,] input, int cols, int rows, int minChordWidth, out int activeCount)
    {
        bool[,] mask = (bool[,])input.Clone();
        activeCount = 0;

        // 1. Fill enclosed 1x1 interior holes
        for (int x = 1; x < cols - 1; x++)
        {
            for (int y = 1; y < rows - 1; y++)
            {
                if (!mask[x, y] && mask[x - 1, y] && mask[x + 1, y] && mask[x, y - 1] && mask[x, y + 1])
                    mask[x, y] = true;
            }
        }

        // 2. Iteratively trim narrow (< minChordWidth) outer needle tips and 1-neighbor spurs
        if (cols >= 8 && rows >= 8)
        {
            for (int pass = 0; pass < 4; pass++)
            {
                bool changed = false;
                for (int x = 0; x < cols; x++)
                {
                    for (int y = 0; y < rows; y++)
                    {
                        if (!mask[x, y]) continue;
                        int deg = 0;
                        if (x > 0 && mask[x - 1, y]) deg++;
                        if (x + 1 < cols && mask[x + 1, y]) deg++;
                        if (y > 0 && mask[x, y - 1]) deg++;
                        if (y + 1 < rows && mask[x, y + 1]) deg++;

                        if (deg <= 1)
                        {
                            mask[x, y] = false;
                            changed = true;
                            continue;
                        }

                        if (minChordWidth >= 3 && deg == 2)
                        {
                            int hSpan = 1;
                            for (int lx = x - 1; lx >= 0 && mask[lx, y]; lx--) hSpan++;
                            for (int rx = x + 1; rx < cols && mask[rx, y]; rx++) hSpan++;
                            int vSpan = 1;
                            for (int dy = y - 1; dy >= 0 && mask[x, dy]; dy--) vSpan++;
                            for (int uy = y + 1; uy < rows && mask[x, uy]; uy++) vSpan++;

                            if (hSpan < minChordWidth && vSpan < minChordWidth)
                            {
                                mask[x, y] = false;
                                changed = true;
                            }
                        }
                    }
                }
                if (!changed) break;
            }
        }

        // 3. Keep only the largest 4-connected component
        bool[,] visited = new bool[cols, rows];
        int[] q = new int[cols * rows];
        int bestSize = 0;
        int bestSeed = -1;

        for (int x = 0; x < cols; x++)
        {
            for (int y = 0; y < rows; y++)
            {
                if (!mask[x, y] || visited[x, y]) continue;
                int head = 0, tail = 0;
                int seedIdx = y * cols + x;
                q[tail++] = seedIdx;
                visited[x, y] = true;
                while (head < tail)
                {
                    int cur = q[head++];
                    int cx = cur % cols;
                    int cy = cur / cols;
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = cx + Dx[d], ny = cy + Dy[d];
                        if (nx >= 0 && nx < cols && ny >= 0 && ny < rows && mask[nx, ny] && !visited[nx, ny])
                        {
                            visited[nx, ny] = true;
                            q[tail++] = ny * cols + nx;
                        }
                    }
                }
                if (tail > bestSize)
                {
                    bestSize = tail;
                    bestSeed = seedIdx;
                }
            }
        }

        bool[,] clean = new bool[cols, rows];
        if (bestSeed >= 0)
        {
            int head = 0, tail = 0;
            q[tail++] = bestSeed;
            clean[bestSeed % cols, bestSeed / cols] = true;
            while (head < tail)
            {
                int cur = q[head++];
                int cx = cur % cols;
                int cy = cur / cols;
                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + Dx[d], ny = cy + Dy[d];
                    if (nx >= 0 && nx < cols && ny >= 0 && ny < rows && mask[nx, ny] && !clean[nx, ny])
                    {
                        clean[nx, ny] = true;
                        q[tail++] = ny * cols + nx;
                    }
                }
            }
            activeCount = tail;
        }
        return clean;
    }

    public static List<List<Vector2Int>> GenerateCampaignBoard(
        int level,
        int seed,
        out int outCols,
        out int outRows,
        out PeelMetrics outMetrics)
    {
        BoardSpec baseSpec = GetCampaignSpec(level);
        SilhouetteShape shape = SelectCampaignShape(level);
        float avgLen = level <= 10 ? 7.30f : (baseSpec.isSpike ? 7.65f : 7.50f);
        BuildShapedSpecAndMask(baseSpec, shape, avgLen, out BoardSpec spec, out bool[,] shapeMask, out int activeCells);
        outCols = spec.cols;
        outRows = spec.rows;

        int maxAttempts = spec.idealSnakes >= 120 ? 4 : 6;
        return GenerateBestBoardForSpec(spec, shapeMask, activeCells, seed, maxAttempts, out outMetrics);
    }

    public static List<List<Vector2Int>> GenerateChallengeBoard(
        BoardSpec spec,
        bool[,] shapeMask,
        int activeCells,
        int seed,
        int maxAttempts,
        out PeelMetrics outMetrics)
    {
        return GenerateBestBoardForSpec(spec, shapeMask, activeCells, seed, maxAttempts, out outMetrics);
    }

    private static List<List<Vector2Int>> GenerateBestBoardForSpec(
        BoardSpec spec,
        bool[,] shapeMask,
        int activeCells,
        int seed,
        int maxAttempts,
        out PeelMetrics bestMetrics)
    {
        Workspace ws = new Workspace();
        int totalCells = spec.cols * spec.rows;
        ws.EnsureCapacity(totalCells, Math.Max(256, spec.maxSnakes + 32));

        for (int y = 0; y < spec.rows; y++)
            for (int x = 0; x < spec.cols; x++)
                ws.mask[y * spec.cols + x] = shapeMask == null || shapeMask[x, y];

        if (activeCells <= 0)
        {
            activeCells = 0;
            for (int i = 0; i < totalCells; i++)
                if (ws.mask[i]) activeCells++;
        }

        List<List<Vector2Int>> bestCompliant = null;
        PeelMetrics bestCompMetrics = default;
        double bestCompScore = double.NegativeInfinity;

        List<List<Vector2Int>> bestFallback = null;
        PeelMetrics bestFbMetrics = default;
        double bestFbScore = double.NegativeInfinity;

        int attempts = Math.Clamp(maxAttempts, 2, 12);
        for (int attempt = 0; attempt < attempts; attempt++)
        {
            int attemptSeed = unchecked(seed + attempt * 7919 + spec.cols * 131 + spec.rows * 17);
            List<TempSnake> rawSnakes = CarveCandidate(ws, spec, activeCells, attemptSeed);
            if (rawSnakes == null || rawSnakes.Count == 0)
                continue;

            // Aggressive 2-cell stub dissolution (re-run tail absorption after)
            DissolveTwoCellStubs(ws, rawSnakes, spec);
            AbsorbTailGapsMultiPass(ws, rawSnakes, spec, activeCells, Math.Max(spec.maxSnakeLen, 16));

            if (!ComputeTopologicalPeelOrder(ws, rawSnakes, spec, activeCells, out List<List<Vector2Int>> orderedPaths, out PeelMetrics metrics))
                continue;

            if (!metrics.isSolvable || !IsCarvedOrderStrictlySolvable(ws, orderedPaths, spec.cols, spec.rows))
                continue;

            double score = ScoreCandidate(metrics, spec, out bool isCompliant);
            if (isCompliant && score > bestCompScore)
            {
                bestCompScore = score;
                bestCompliant = orderedPaths;
                bestCompMetrics = metrics;
            }
            if (score > bestFbScore)
            {
                bestFbScore = score;
                bestFallback = orderedPaths;
                bestFbMetrics = metrics;
            }

            // Early deterministic exit only after trying at least 3 candidates and finding a clean compliant winner
            if (attempt >= 2 && bestCompliant != null
                && bestCompMetrics.fillRatio >= 0.985f
                && bestCompMetrics.twoCellStubCount == 0)
            {
                break;
            }
        }

        if (bestCompliant != null)
        {
            bestMetrics = bestCompMetrics;
            return bestCompliant;
        }
        bestMetrics = bestFbMetrics;
        return bestFallback ?? new List<List<Vector2Int>>();
    }

    private static double ScoreCandidate(in PeelMetrics m, in BoardSpec spec, out bool compliant)
    {
        bool countOk = m.snakeCount >= spec.minSnakes && m.snakeCount <= spec.maxSnakes;
        bool fillOk = m.fillRatio >= 0.96f;
        bool freeOk = m.initialFreeCount >= 1 && m.initialFreeCount <= spec.maxInitialFree;
        bool wavesOk = m.totalWaves >= spec.minWaves;
        bool stubOk = m.twoCellStubCount == 0;
        bool bottleOk = !spec.enforceAntiDomino || m.avgSimultaneousFreeFirst65Pct <= spec.maxAvgFreeFirst65Pct;
        bool dirOk = !spec.enforceDirBalance || (m.minDirRatio >= 0.19f && m.maxDirRatio <= 0.31f);

        compliant = countOk && fillOk && freeOk && wavesOk && stubOk && bottleOk && dirOk;

        double sc = 0.0;
        sc += m.fillRatio * 24000.0;
        if (m.fillRatio >= 0.98f) sc += 2500.0;
        else if (m.fillRatio < 0.96f) sc -= (0.96 - m.fillRatio) * 55000.0;

        sc -= m.twoCellStubCount * 4200.0;
        sc -= m.underSixCount * 160.0;

        if (countOk)
            sc += 8000.0 - Math.Abs(m.snakeCount - spec.idealSnakes) * 140.0;
        else
        {
            int dist = m.snakeCount < spec.minSnakes ? (spec.minSnakes - m.snakeCount) : (m.snakeCount - spec.maxSnakes);
            sc -= dist * 950.0;
        }

        if (freeOk)
        {
            sc += 4200.0;
            if (spec.preferSingleKey && m.initialFreeCount == 1) sc += 1800.0;
        }
        else
        {
            sc -= Math.Abs(m.initialFreeCount - spec.maxInitialFree) * 2600.0;
        }

        sc += Math.Min(m.totalWaves, 42) * 180.0;
        if (m.totalWaves < spec.minWaves)
            sc -= (spec.minWaves - m.totalWaves) * 320.0;

        sc -= m.avgSimultaneousFreeFirst65Pct * (spec.isSpike ? 2200.0 : 900.0);
        if (spec.enforceAntiDomino && m.avgSimultaneousFreeFirst65Pct > spec.maxAvgFreeFirst65Pct)
            sc -= (m.avgSimultaneousFreeFirst65Pct - spec.maxAvgFreeFirst65Pct) * 6500.0;

        sc -= m.maxSimultaneousFreeFirst65Pct * 240.0;
        sc += m.longRangeLockCount * 95.0;
        sc += m.outerBlockedPct * 35.0;
        sc -= m.sameDirAdjRatio * 9000.0;
        sc += m.oppAndPerpAdjRatio * 3200.0;

        float dirSpread = m.maxDirRatio - m.minDirRatio;
        sc -= dirSpread * 8500.0;
        if (m.minDirRatio >= 0.21f && m.maxDirRatio <= 0.29f)
            sc += 1800.0;

        return sc;
    }

    private static List<TempSnake> CarveCandidate(Workspace ws, in BoardSpec spec, int activeCells, int seed)
    {
        XorShift32 rng = new XorShift32(seed);
        int cols = spec.cols;
        int rows = spec.rows;
        int totalCells = cols * rows;

        Array.Clear(ws.occupied, 0, totalCells);
        Array.Clear(ws.rayUnblocked, 0, totalCells);
        Array.Clear(ws.rayTotal, 0, totalCells);
        Array.Clear(ws.rayBestDist, 0, totalCells);
        for (int i = 0; i < totalCells; i++)
            ws.cellOwner[i] = -1;

        var placed = new List<TempSnake>(spec.maxSnakes + 8);
        var snakeDirs = new List<int>(spec.maxSnakes + 8);
        var hasBlocker = new List<bool>(spec.maxSnakes + 8);
        int[] dirCounts = new int[4];
        int remainingEmpty = activeCells;
        int unblockedCount = 0;

        void Commit(int[] buf, int len, int dir)
        {
            int idx = placed.Count;
            int[] arr = new int[len];
            Array.Copy(buf, arr, len);
            placed.Add(new TempSnake { cells = arr, len = len, dir = dir, hasBlocker = false });
            snakeDirs.Add(dir);
            hasBlocker.Add(false);
            dirCounts[dir]++;
            unblockedCount++;

            for (int c = 0; c < len; c++)
            {
                int cellIdx = arr[c];
                ws.occupied[cellIdx] = true;
                ws.cellOwner[cellIdx] = idx;
                remainingEmpty--;
            }

            // Update earlier unblocked snakes that this new snake now intercepts
            for (int j = 0; j < idx; j++)
            {
                if (hasBlocker[j]) continue;
                int hj = placed[j].cells[0];
                int dJ = placed[j].dir;
                int hx = hj % cols, hy = hj / cols;
                int rx = hx + Dx[dJ], ry = hy + Dy[dJ];
                bool hit = false;
                while (rx >= 0 && rx < cols && ry >= 0 && ry < rows)
                {
                    if (ws.occupied[ry * cols + rx])
                    {
                        hit = true;
                        break;
                    }
                    rx += Dx[dJ];
                    ry += Dy[dJ];
                }
                if (hit)
                {
                    hasBlocker[j] = true;
                    unblockedCount--;
                    int cx = hx + Dx[dJ], cy = hy + Dy[dJ];
                    while (cx >= 0 && cx < cols && cy >= 0 && cy < rows)
                    {
                        int cIdx = cy * cols + cx;
                        if (ws.rayUnblocked[cIdx] > 0) ws.rayUnblocked[cIdx]--;
                        cx += Dx[dJ];
                        cy += Dy[dJ];
                    }
                }
            }

            // Project newly placed snake's ray onto currently empty board cells
            int nh = arr[0];
            int nx = nh % cols + Dx[dir], ny = nh / cols + Dy[dir];
            int step = 1;
            while (nx >= 0 && nx < cols && ny >= 0 && ny < rows)
            {
                int nIdx = ny * cols + nx;
                ws.rayUnblocked[nIdx]++;
                ws.rayTotal[nIdx]++;
                if (step >= 6 && step <= 14)
                    ws.rayBestDist[nIdx] = step;
                else if (ws.rayBestDist[nIdx] == 0)
                    ws.rayBestDist[nIdx] = step;
                nx += Dx[dir];
                ny += Dy[dir];
                step++;
            }
        }

        // Phase A: Seed 1-2 deep winding interior core snakes
        int coreSeeds = spec.isSpike ? 1 : 2;
        var coreHeads = new List<HeadCandidate>(64);
        for (int s = 0; s < coreSeeds && placed.Count < spec.idealSnakes && remainingEmpty >= 20; s++)
        {
            coreHeads.Clear();
            int cMinX = Math.Max(1, cols / 4), cMaxX = Math.Min(cols - 2, (cols * 3) / 4);
            int cMinY = Math.Max(1, rows / 4), cMaxY = Math.Min(rows - 2, (rows * 3) / 4);
            for (int x = cMinX; x <= cMaxX; x++)
            {
                for (int y = cMinY; y <= cMaxY; y++)
                {
                    int hIdx = y * cols + x;
                    if (!ws.mask[hIdx] || ws.occupied[hIdx]) continue;
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = x - Dx[d], ny = y - Dy[d];
                        if (nx < 0 || nx >= cols || ny < 0 || ny >= rows) continue;
                        int nIdx = ny * cols + nx;
                        if (!ws.mask[nIdx] || ws.occupied[nIdx]) continue;
                        if (!IsRayClear(ws.occupied, cols, rows, x, y, Dx[d], Dy[d], out int rEdge) || rEdge < 4)
                            continue;
                        int lockBias = ws.rayUnblocked[hIdx] > 0 ? -1800 : 0;
                        int sc = lockBias + dirCounts[d] * 140 - Math.Min(rEdge, 12) * 35 + rng.Range(-25, 26);
                        coreHeads.Add(new HeadCandidate { cellIdx = hIdx, dir = d, score = sc, maskRayLen = rEdge });
                    }
                }
            }
            if (coreHeads.Count == 0) break;
            coreHeads.Sort((a, b) => a.score.CompareTo(b.score));
            int cLenMin = Math.Clamp(7, spec.minSnakeLen, 12);
            int cLenMax = Math.Clamp(15, cLenMin, spec.maxSnakeLen);
            for (int h = 0; h < Math.Min(coreHeads.Count, 12); h++)
            {
                if (coreHeads[h].maskRayLen < 4) continue;
                int turnSign = ((seed + s + h) & 1) == 0 ? 1 : -1;
                if (GrowWindingSnake(ws, cols, rows, coreHeads[h].cellIdx, coreHeads[h].dir,
                    cLenMin, cLenMax, false, spec.enforceAntiDomino, turnSign, placed.Count, snakeDirs, ref rng, out int outLen))
                {
                    Commit(ws.tmpPath, outLen, coreHeads[h].dir);
                    break;
                }
            }
        }

        // Phase B: Tight-packing reverse-insertion loop
        var heads = new List<HeadCandidate>(cols * 2 + rows * 2);
        int safety = 0;
        int maxSafety = spec.maxSnakes * 4 + 40;
        while (safety < maxSafety && placed.Count < spec.maxSnakes && remainingEmpty >= 4)
        {
            safety++;
            heads.Clear();

            // O(cols * rows) directional scans guarantee zero occupied cells on any emitted ray
            // Dir 0: +Y
            for (int x = 0; x < cols; x++)
            {
                for (int y = rows - 1; y >= 1; y--)
                {
                    int hIdx = y * cols + x;
                    if (ws.occupied[hIdx]) break;
                    if (!ws.mask[hIdx]) continue;
                    int neckIdx = (y - 1) * cols + x;
                    if (ws.mask[neckIdx] && !ws.occupied[neckIdx])
                        AppendHeadCandidate(ws, cols, rows, x, y, 0, (rows - 1) - y, dirCounts, unblockedCount, spec, placed.Count, snakeDirs, heads, ref rng);
                }
            }
            // Dir 2: -Y
            for (int x = 0; x < cols; x++)
            {
                for (int y = 0; y < rows - 1; y++)
                {
                    int hIdx = y * cols + x;
                    if (ws.occupied[hIdx]) break;
                    if (!ws.mask[hIdx]) continue;
                    int neckIdx = (y + 1) * cols + x;
                    if (ws.mask[neckIdx] && !ws.occupied[neckIdx])
                        AppendHeadCandidate(ws, cols, rows, x, y, 2, y, dirCounts, unblockedCount, spec, placed.Count, snakeDirs, heads, ref rng);
                }
            }
            // Dir 1: +X
            for (int y = 0; y < rows; y++)
            {
                for (int x = cols - 1; x >= 1; x--)
                {
                    int hIdx = y * cols + x;
                    if (ws.occupied[hIdx]) break;
                    if (!ws.mask[hIdx]) continue;
                    int neckIdx = y * cols + (x - 1);
                    if (ws.mask[neckIdx] && !ws.occupied[neckIdx])
                        AppendHeadCandidate(ws, cols, rows, x, y, 1, (cols - 1) - x, dirCounts, unblockedCount, spec, placed.Count, snakeDirs, heads, ref rng);
                }
            }
            // Dir 3: -X
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < cols - 1; x++)
                {
                    int hIdx = y * cols + x;
                    if (ws.occupied[hIdx]) break;
                    if (!ws.mask[hIdx]) continue;
                    int neckIdx = y * cols + (x + 1);
                    if (ws.mask[neckIdx] && !ws.occupied[neckIdx])
                        AppendHeadCandidate(ws, cols, rows, x, y, 3, x, dirCounts, unblockedCount, spec, placed.Count, snakeDirs, heads, ref rng);
                }
            }

            if (heads.Count == 0) break;
            heads.Sort((a, b) => a.score.CompareTo(b.score));

            int slotsLeft = Math.Max(1, spec.idealSnakes - placed.Count);
            float avgRem = remainingEmpty / (float)slotsLeft;
            int minL = Math.Clamp((int)Math.Round(avgRem * 0.76f), spec.minSnakeLen, 10);
            int maxL = Math.Clamp((int)Math.Round(avgRem + 4.2f), minL + 2, spec.maxSnakeLen);
            if (remainingEmpty < minL + 5 && remainingEmpty >= 4)
            {
                minL = Math.Min(minL, remainingEmpty);
                maxL = Math.Min(spec.maxSnakeLen, remainingEmpty);
            }

            bool mustLockUnblocked = unblockedCount >= spec.maxInitialFree && AnyEmptyUnblockedCell(ws, totalCells);
            bool strictLockBudgetReached = unblockedCount >= spec.maxInitialFree;
            int chosenLen = 0;
            int chosenDir = 0;

            for (int pass = 0; pass < 3 && chosenLen == 0; pass++)
            {
                bool enforceLock = mustLockUnblocked && (pass < 2);
                // Strictly refuse adding extra free Move-0 snakes once maxInitialFree is reached (unless board barely started)
                if (pass == 2 && strictLockBudgetReached && placed.Count >= 2)
                    break;

                int tryCap = pass == 1 ? heads.Count : Math.Min(heads.Count, 42);
                int passMinLen = pass == 0 ? minL : Math.Max(3, Math.Min(minL, remainingEmpty));
                int passMaxLen = pass == 0 ? maxL : Math.Max(passMinLen, Math.Min(11, remainingEmpty));

                for (int h = 0; h < tryCap; h++)
                {
                    HeadCandidate hc = heads[h];
                    // Always keep >= 2 empty mask cells ahead of a Phase B snake so the next snake can lock its ray
                    if (hc.maskRayLen < (pass == 0 ? 3 : 2))
                        continue;

                    int turnSign = ((placed.Count + h + seed) & 1) == 0 ? 1 : -1;
                    if (GrowWindingSnake(ws, cols, rows, hc.cellIdx, hc.dir,
                        passMinLen, passMaxLen, enforceLock, spec.enforceAntiDomino, turnSign, placed.Count, snakeDirs, ref rng, out int len))
                    {
                        chosenLen = len;
                        chosenDir = hc.dir;
                        break;
                    }
                }
            }

            if (chosenLen == 0) break;
            Commit(ws.tmpPath, chosenLen, chosenDir);
        }

        // Phase C: Acyclic gap fill prioritizing locked >=4-cell snakes -> exact peel-verified locked pockets -> tail absorption
        FillRemainingPocketsAcyclically(ws, placed, snakeDirs, dirCounts, spec, seed, false, false, false);
        AbsorbTailGapsMultiPass(ws, placed, spec, activeCells, Math.Min(spec.maxSnakeLen, 15));

        FillRemainingPocketsAcyclically(ws, placed, snakeDirs, dirCounts, spec, seed ^ 0x13572468, false, false, true);
        AbsorbTailGapsMultiPass(ws, placed, spec, activeCells, Math.Max(spec.maxSnakeLen, 16));

        int occCheck = 0;
        for (int i = 0; i < totalCells; i++) if (ws.mask[i] && ws.occupied[i]) occCheck++;
        if (activeCells > 0 && (occCheck / (float)activeCells) < 0.965f)
        {
            FillRemainingPocketsAcyclically(ws, placed, snakeDirs, dirCounts, spec, seed ^ 0x24681357, true, false, true);
            AbsorbTailGapsMultiPass(ws, placed, spec, activeCells, Math.Max(spec.maxSnakeLen, 16) + 2);
        }

        occCheck = 0;
        for (int i = 0; i < totalCells; i++) if (ws.mask[i] && ws.occupied[i]) occCheck++;
        if (activeCells > 0 && (occCheck / (float)activeCells) < 0.945f)
        {
            FillRemainingPocketsAcyclically(ws, placed, snakeDirs, dirCounts, spec, seed ^ 0x35792468, true, true, true);
            AbsorbTailGapsMultiPass(ws, placed, spec, activeCells, Math.Max(spec.maxSnakeLen, 16) + 2);
        }

        return placed;
    }

    private static void AppendHeadCandidate(
        Workspace ws, int cols, int rows,
        int hx, int hy, int d, int rayToEdge,
        int[] dirCounts, int unblockedCount,
        in BoardSpec spec, int placedCount,
        List<int> snakeDirs, List<HeadCandidate> output, ref XorShift32 rng)
    {
        int rdx = Dx[d], rdy = Dy[d];
        int hIdx = hy * cols + hx;

        // 4-direction balance term
        int minD = Math.Min(Math.Min(dirCounts[0], dirCounts[1]), Math.Min(dirCounts[2], dirCounts[3]));
        float targetFrac = placedCount >= 8 ? placedCount * 0.25f : 2f;
        int sc = (dirCounts[d] - minD) * (spec.enforceDirBalance ? 360 : 140);
        if (placedCount >= 12 && dirCounts[d] > targetFrac * 1.10f)
            sc += 1400;

        bool onOuter = hx <= 1 || hx >= cols - 2 || hy <= 1 || hy >= rows - 2;
        if (!onOuter)
        {
            if (hx > 0 && !ws.mask[hy * cols + (hx - 1)]) onOuter = true;
            else if (hx + 1 < cols && !ws.mask[hy * cols + (hx + 1)]) onOuter = true;
            else if (hy > 0 && !ws.mask[(hy - 1) * cols + hx]) onOuter = true;
            else if (hy + 1 < rows && !ws.mask[(hy + 1) * cols + hx]) onOuter = true;
        }

        int maskRaySteps = 0;
        int mx = hx + rdx, my = hy + rdy;
        while (mx >= 0 && mx < cols && my >= 0 && my < rows && ws.mask[my * cols + mx] && !ws.occupied[my * cols + mx])
        {
            maskRaySteps++;
            mx += rdx;
            my += rdy;
        }
        if (maskRaySteps < 2)
            return;

        if (onOuter)
        {
            float inwardDot = (cols * 0.5f - hx) * rdx + (rows * 0.5f - hy) * rdy;
            if (maskRaySteps <= 2)
                sc += 6500;
            else if (inwardDot > 0.25f)
                sc -= (maskRaySteps >= 6 ? 1500 : 1050);
            else if (maskRaySteps >= 5)
                sc -= 500;
            else
                sc += 950;
        }
        else if (maskRaySteps <= 2)
        {
            sc += 5500;
        }

        // Anti-Domino Funnel Locking: intercepting a currently-unblocked snake ray (especially 6-14 cells out)
        int nx = hx - rdx, ny = hy - rdy;
        int nIdx = ny * cols + nx;
        if (ws.rayUnblocked[hIdx] > 0)
        {
            sc -= 5200;
            int bd = ws.rayBestDist[hIdx];
            if (bd >= 6 && bd <= 14) sc -= 1800;
        }
        else if (ws.rayUnblocked[nIdx] > 0)
        {
            sc -= 4200;
            int bd = ws.rayBestDist[nIdx];
            if (bd >= 6 && bd <= 14) sc -= 1400;
        }
        else
        {
            if (unblockedCount >= spec.maxInitialFree) sc += 2600;
            if (ws.rayTotal[hIdx] > 0) sc -= 420;
        }

        // Strict Anti-Same-Direction Adjacency around Head + Neck
        int sameOrtho = 0, oppOrtho = 0, perpOrtho = 0;
        for (int pass = 0; pass < 2; pass++)
        {
            int px = pass == 0 ? hx : nx;
            int py = pass == 0 ? hy : ny;
            for (int k = 0; k < 4; k++)
            {
                int qx = px + Dx[k], qy = py + Dy[k];
                if (qx < 0 || qx >= cols || qy < 0 || qy >= rows) continue;
                int owner = ws.cellOwner[qy * cols + qx];
                if (owner < 0) continue;
                int od = snakeDirs[owner];
                if (od == d) sameOrtho++;
                else if (od == (d ^ 2)) oppOrtho++;
                else perpOrtho++;
            }
        }
        int samePenalty = spec.enforceAntiDomino ? 3600 : 1600;
        sc += sameOrtho * samePenalty;
        sc -= oppOrtho * 340 + perpOrtho * 240;

        sc += rng.Range(-30, 31);
        output.Add(new HeadCandidate { cellIdx = hIdx, dir = d, score = sc, maskRayLen = maskRaySteps });
    }

    private static bool GrowWindingSnake(
        Workspace ws, int cols, int rows,
        int hIdx, int dir, int minLen, int maxLen,
        bool requireLockUnblockedRay, bool enforceAntiDomino, int turnSign,
        int placedCount, List<int> snakeDirs, ref XorShift32 rng,
        out int outLen)
    {
        outLen = 0;
        int hx = hIdx % cols, hy = hIdx / cols;
        int nx = hx - Dx[dir], ny = hy - Dy[dir];
        if (nx < 0 || nx >= cols || ny < 0 || ny >= rows) return false;
        int nIdx = ny * cols + nx;
        if (!ws.mask[nIdx] || ws.occupied[nIdx]) return false;

        int capLen = Math.Min(maxLen, ws.tmpPath.Length);
        int stamp = ++ws.stampCounter;
        ws.tmpPath[0] = hIdx;
        ws.tmpPath[1] = nIdx;
        ws.visitStamp[hIdx] = stamp;
        ws.visitStamp[nIdx] = stamp;
        int len = 2;

        bool lockedAnyUnblocked = ws.rayUnblocked[hIdx] > 0 || ws.rayUnblocked[nIdx] > 0;
        int targetLen = rng.Range(minLen, capLen + 1);
        int cx = nx, cy = ny, lastDir = dir, straightRun = 1, bends = 0;
        int desiredRun = rng.Range(2, 4);
        int rdx = Dx[dir], rdy = Dy[dir];

        for (int step = 2; step < targetLen; step++)
        {
            int bestD = -1;
            int bestSc = int.MaxValue;

            for (int candD = 0; candD < 4; candD++)
            {
                int bx = cx - Dx[candD], by = cy - Dy[candD];
                if (bx < 0 || bx >= cols || by < 0 || by >= rows) continue;
                int bIdx = by * cols + bx;
                if (!ws.mask[bIdx] || ws.occupied[bIdx] || ws.visitStamp[bIdx] == stamp) continue;
                if (IsCellOnRay(hx, hy, rdx, rdy, bx, by)) continue;

                int wallCount = 0;
                int selfCoilHug = 0;
                int ownDeg = 0;
                int orphanPenalty = 0;
                int sameDirTouch = 0;
                int oppDirTouch = 0;
                int perpDirTouch = 0;

                for (int k = 0; k < 4; k++)
                {
                    int qx = bx + Dx[k], qy = by + Dy[k];
                    if (qx < 0 || qx >= cols || qy < 0 || qy >= rows || !ws.mask[qy * cols + qx])
                    {
                        wallCount++;
                        continue;
                    }
                    int qIdx = qy * cols + qx;
                    if (ws.occupied[qIdx])
                    {
                        wallCount++;
                        int owner = ws.cellOwner[qIdx];
                        if (owner >= 0 && owner < snakeDirs.Count)
                        {
                            int od = snakeDirs[owner];
                            if (od == dir) sameDirTouch++;
                            else if (od == (dir ^ 2)) oppDirTouch++;
                            else perpDirTouch++;
                        }
                        continue;
                    }
                    if (ws.visitStamp[qIdx] == stamp)
                    {
                        // Self-coil hug if not just previous cell (cx, cy)
                        if (qx != cx || qy != cy)
                            selfCoilHug++;
                        continue;
                    }

                    ownDeg++;
                    int nbFree = 0;
                    for (int m = 0; m < 4; m++)
                    {
                        int rx = qx + Dx[m], ry = qy + Dy[m];
                        if (rx < 0 || rx >= cols || ry < 0 || ry >= rows) continue;
                        if (rx == bx && ry == by) continue;
                        int rIdx = ry * cols + rx;
                        if (ws.mask[rIdx] && !ws.occupied[rIdx] && ws.visitStamp[rIdx] != stamp)
                            nbFree++;
                    }
                    if (nbFree == 0) orphanPenalty += 950;
                    else if (nbFree == 1) orphanPenalty += 45;
                }

                // Warnsdorff + wall hugging + tight self-coiling + strong anti-same-direction adjacency
                int sameBodyPen = enforceAntiDomino ? 750 : 350;
                int sc = orphanPenalty
                    - wallCount * 42
                    - selfCoilHug * 78
                    - (ownDeg == 0 ? 320 : ownDeg == 1 ? 140 : ownDeg == 2 ? 40 : 0)
                    + sameDirTouch * sameBodyPen
                    - oppDirTouch * 210
                    - perpDirTouch * 150;

                if (ws.rayUnblocked[bIdx] > 0)
                {
                    if (!lockedAnyUnblocked)
                    {
                        sc -= 6800;
                        int bd = ws.rayBestDist[bIdx];
                        if (bd >= 6 && bd <= 14) sc -= 1800;
                    }
                    else if (enforceAntiDomino)
                    {
                        // Avoid unlocking 2+ free snakes simultaneously on one snake
                        sc += 850;
                    }
                }
                else if (ws.rayTotal[bIdx] > 0)
                {
                    if (enforceAntiDomino && ws.rayTotal[bIdx] >= 3)
                        sc += 1100;
                    else
                    {
                        sc -= 520;
                        int bd = ws.rayBestDist[bIdx];
                        if (bd >= 6 && bd <= 14) sc -= 420;
                    }
                }

                // Winding 90-degree bends (2-5 bends, crisp >=2-cell runs)
                if (straightRun < desiredRun)
                {
                    if (candD == lastDir) sc -= 95;
                }
                else if (bends < 5)
                {
                    int prefTurn = (lastDir + turnSign + 4) & 3;
                    if (candD == prefTurn) sc -= 185;
                    else if (candD != lastDir) sc -= 125;
                }

                sc += rng.Range(-8, 9);
                if (sc < bestSc)
                {
                    bestSc = sc;
                    bestD = candD;
                }
            }

            if (bestD < 0) break;

            int addX = cx - Dx[bestD], addY = cy - Dy[bestD];
            int addIdx = addY * cols + addX;
            ws.tmpPath[len++] = addIdx;
            ws.visitStamp[addIdx] = stamp;
            if (ws.rayUnblocked[addIdx] > 0)
                lockedAnyUnblocked = true;

            cx = addX;
            cy = addY;
            if (bestD == lastDir)
            {
                straightRun++;
            }
            else
            {
                bends++;
                straightRun = 1;
                desiredRun = rng.Range(2, 4);
                // Mix spiral coil vs S-bend cleanly
                if ((bends & 1) == 0 && (placedCount & 1) == 1)
                    turnSign = -turnSign;
            }
            lastDir = bestD;
        }

        if (len < minLen) return false;
        if (requireLockUnblockedRay && !lockedAnyUnblocked) return false;
        outLen = len;
        return true;
    }

    private static void FillRemainingPocketsAcyclically(
        Workspace ws,
        List<TempSnake> placed,
        List<int> snakeDirs,
        int[] dirCounts,
        in BoardSpec spec,
        int seed,
        bool includeTwoCellFallback,
        bool allowFreeEdgeFallback,
        bool exactPeelCheck)
    {
        int cols = spec.cols;
        int rows = spec.rows;
        int totalCells = cols * rows;
        XorShift32 rng = new XorShift32(seed ^ 0x517CC1B7);

        int[] passMins = includeTwoCellFallback ? new[] { 4, 2 } : (exactPeelCheck ? new[] { 5, 3 } : new[] { 6, 4 });
        int[] passMaxs = includeTwoCellFallback ? new[] { 8, 4 } : (exactPeelCheck ? new[] { 10, 6 } : new[] { 14, 9 });
        var gapCells = new List<int>(64);
        var gapDirs = new List<int>(64);
        var gapBlockers = new List<int>(64);
        var gapScores = new List<int>(64);
        var order = new List<int>(64);

        for (int pass = 0; pass < passMins.Length; pass++)
        {
            int pMin = passMins[pass];
            int pMax = passMaxs[pass];
            int maxIter = exactPeelCheck ? 28 : (cols * rows + 20);
            int iter = 0;

            while (placed.Count < spec.maxSnakes && iter < maxIter)
            {
                iter++;
                for (int i = 0; i < totalCells; i++)
                {
                    ws.cellOwner[i] = -1;
                    ws.maxExitAfterIdx[i] = -1;
                }

                for (int j = 0; j < placed.Count; j++)
                {
                    TempSnake ts = placed[j];
                    for (int c = 0; c < ts.len; c++)
                        ws.cellOwner[ts.cells[c]] = j;

                    int h = ts.cells[0];
                    int dj = ts.dir;
                    int rx = h % cols + Dx[dj], ry = h / cols + Dy[dj];
                    while (rx >= 0 && rx < cols && ry >= 0 && ry < rows)
                    {
                        int rIdx = ry * cols + rx;
                        if (!ws.occupied[rIdx] && j > ws.maxExitAfterIdx[rIdx])
                            ws.maxExitAfterIdx[rIdx] = j;
                        rx += Dx[dj];
                        ry += Dy[dj];
                    }
                }

                // Track how many snakes are currently unblocked on Move 0 so we don't accidentally inflate Move-0 keys
                int currentFreeCount = 0;
                for (int j = 0; j < placed.Count; j++)
                {
                    TempSnake ts = placed[j];
                    int rx = ts.cells[0] % cols + Dx[ts.dir], ry = ts.cells[0] / cols + Dy[ts.dir];
                    bool blocked = false;
                    while (rx >= 0 && rx < cols && ry >= 0 && ry < rows)
                    {
                        if (ws.occupied[ry * cols + rx]) { blocked = true; break; }
                        rx += Dx[ts.dir];
                        ry += Dy[ts.dir];
                    }
                    if (!blocked) currentFreeCount++;
                }

                gapCells.Clear();
                gapDirs.Clear();
                gapBlockers.Clear();
                gapScores.Clear();

                int minD = Math.Min(Math.Min(dirCounts[0], dirCounts[1]), Math.Min(dirCounts[2], dirCounts[3]));

                for (int x = 0; x < cols; x++)
                {
                    for (int y = 0; y < rows; y++)
                    {
                        int hIdx = y * cols + x;
                        if (!ws.mask[hIdx] || ws.occupied[hIdx]) continue;
                        int reqAfter = ws.maxExitAfterIdx[hIdx];

                        for (int d = 0; d < 4; d++)
                        {
                            int nx = x - Dx[d], ny = y - Dy[d];
                            if (nx < 0 || nx >= cols || ny < 0 || ny >= rows) continue;
                            int nIdx = ny * cols + nx;
                            if (!ws.mask[nIdx] || ws.occupied[nIdx]) continue;

                            int minBlocker = placed.Count;
                            int blockersHit = 0;
                            int firstStep = -1;
                            int rx = x + Dx[d], ry = y + Dy[d], step = 1;
                            while (rx >= 0 && rx < cols && ry >= 0 && ry < rows)
                            {
                                int owner = ws.cellOwner[ry * cols + rx];
                                if (owner >= 0)
                                {
                                    blockersHit++;
                                    if (firstStep < 0) firstStep = step;
                                    if (owner < minBlocker) minBlocker = owner;
                                }
                                rx += Dx[d];
                                ry += Dy[d];
                                step++;
                            }

                            // Strictly prevent Move-0 key inflation unless extreme <94.5% emergency fallback
                            int emergencyFreeLimit = allowFreeEdgeFallback ? Math.Max(spec.maxInitialFree, 2) : spec.maxInitialFree;
                            if (blockersHit == 0 && (!allowFreeEdgeFallback || currentFreeCount >= emergencyFreeLimit))
                                continue;

                            int headReqAfter = Math.Max(reqAfter, ws.maxExitAfterIdx[nIdx]);
                            if (!exactPeelCheck)
                            {
                                if (headReqAfter >= minBlocker) continue;
                                if (minBlocker == placed.Count && blockersHit == 0 && headReqAfter < placed.Count - 1 && placed.Count >= 4)
                                    minBlocker = placed.Count - 1;
                                if (headReqAfter >= minBlocker) continue;
                            }

                            int sc = (dirCounts[d] - minD) * 280 - blockersHit * 55 - (headReqAfter >= 0 ? 1400 : 0);
                            if (firstStep >= 6 && firstStep <= 14) sc -= 480;
                            else if (firstStep < 0) sc += 24000;

                            // Penalize matching orthogonal exit direction
                            for (int k = 0; k < 4; k++)
                            {
                                int qx = x + Dx[k], qy = y + Dy[k];
                                if (qx < 0 || qx >= cols || qy < 0 || qy >= rows) continue;
                                int own = ws.cellOwner[qy * cols + qx];
                                if (own >= 0)
                                {
                                    if (placed[own].dir == d) sc += (spec.enforceAntiDomino ? 1800 : 800);
                                    else sc -= 180;
                                }
                            }

                            gapCells.Add(hIdx);
                            gapDirs.Add(d);
                            gapBlockers.Add(minBlocker);
                            gapScores.Add(sc + rng.Range(-15, 16));
                        }
                    }
                }

                if (gapCells.Count == 0) break;

                order.Clear();
                for (int i = 0; i < gapCells.Count; i++) order.Add(i);
                order.Sort((a, b) => gapScores[a].CompareTo(gapScores[b]));

                int chosenLen = 0;
                int chosenDir = 0;
                int chosenInsertIdx = placed.Count;
                int maxTries = Math.Min(order.Count, exactPeelCheck ? 44 : 110);

                for (int g = 0; g < maxTries; g++)
                {
                    int idx = order[g];
                    int hIdx = gapCells[idx];
                    int dir = gapDirs[idx];
                    int minBlocker = gapBlockers[idx];
                    int hx = hIdx % cols, hy = hIdx / cols;
                    int nx = hx - Dx[dir], ny = hy - Dy[dir];
                    int nIdx = ny * cols + nx;

                    int stamp = ++ws.stampCounter;
                    ws.tmpPath[0] = hIdx;
                    ws.tmpPath[1] = nIdx;
                    ws.visitStamp[hIdx] = stamp;
                    ws.visitStamp[nIdx] = stamp;
                    int len = 2;

                    int maxVictimAcross = Math.Max(ws.maxExitAfterIdx[hIdx], ws.maxExitAfterIdx[nIdx]);
                    int cx = nx, cy = ny, lastDir = dir, straightRun = 1;
                    int targetLen = rng.Range(pMin, pMax + 1);
                    int turnSign = ((iter + g + seed) & 1) == 0 ? 1 : -1;

                    for (int step = 2; step < targetLen && len < ws.tmpPath.Length; step++)
                    {
                        int bestD = -1;
                        int bestBodySc = int.MaxValue;
                        for (int candD = 0; candD < 4; candD++)
                        {
                            int bx = cx - Dx[candD], by = cy - Dy[candD];
                            if (bx < 0 || bx >= cols || by < 0 || by >= rows) continue;
                            int bIdx = by * cols + bx;
                            if (!ws.mask[bIdx] || ws.occupied[bIdx] || ws.visitStamp[bIdx] == stamp) continue;
                            if (IsCellOnRay(hx, hy, Dx[dir], Dy[dir], bx, by)) continue;
                            if (!exactPeelCheck && ws.maxExitAfterIdx[bIdx] >= minBlocker) continue;

                            int walls = 0, ownDeg = 0, sameTouch = 0, crossOppTouch = 0;
                            for (int k = 0; k < 4; k++)
                            {
                                int qx = bx + Dx[k], qy = by + Dy[k];
                                if (qx < 0 || qx >= cols || qy < 0 || qy >= rows || !ws.mask[qy * cols + qx])
                                {
                                    walls++;
                                    continue;
                                }
                                int qIdx = qy * cols + qx;
                                if (ws.occupied[qIdx])
                                {
                                    walls++;
                                    int qOwn = ws.cellOwner[qIdx];
                                    if (qOwn >= 0 && qOwn < placed.Count)
                                    {
                                        if (placed[qOwn].dir == dir) sameTouch++;
                                        else crossOppTouch++;
                                    }
                                }
                                else if (ws.visitStamp[qIdx] != stamp)
                                {
                                    ownDeg++;
                                }
                            }

                            int bSc = -walls * 26 - (ownDeg <= 1 ? 65 : 0) + sameTouch * (spec.enforceAntiDomino ? 700 : 280) - crossOppTouch * 140;
                            if (straightRun < 2 && candD == lastDir) bSc -= 28;
                            else if (((lastDir + turnSign + 4) & 3) == candD) bSc -= 42;
                            if (ws.maxExitAfterIdx[bIdx] >= 0) bSc -= 110;
                            if (bSc < bestBodySc)
                            {
                                bestBodySc = bSc;
                                bestD = candD;
                            }
                        }

                        if (bestD < 0) break;
                        int ax = cx - Dx[bestD], ay = cy - Dy[bestD];
                        int aIdx = ay * cols + ax;
                        ws.tmpPath[len++] = aIdx;
                        ws.visitStamp[aIdx] = stamp;
                        if (ws.maxExitAfterIdx[aIdx] > maxVictimAcross)
                            maxVictimAcross = ws.maxExitAfterIdx[aIdx];
                        cx = ax;
                        cy = ay;
                        straightRun = (bestD == lastDir) ? straightRun + 1 : 1;
                        lastDir = bestD;
                    }

                    if (len >= pMin)
                    {
                        if (maxVictimAcross < minBlocker)
                        {
                            chosenLen = len;
                            chosenDir = dir;
                            chosenInsertIdx = Math.Clamp(minBlocker, maxVictimAcross + 1, placed.Count);
                            if (chosenInsertIdx == placed.Count && maxVictimAcross + 1 < placed.Count && placed.Count >= 4)
                                chosenInsertIdx = placed.Count - 1;
                            break;
                        }
                        if (exactPeelCheck)
                        {
                            int[] testArr = new int[len];
                            Array.Copy(ws.tmpPath, testArr, len);
                            for (int c = 0; c < len; c++) ws.occupied[testArr[c]] = true;
                            placed.Add(new TempSnake { cells = testArr, len = len, dir = dir });
                            bool ok = QuickCanPeelSolveAll(ws, placed, cols, rows);
                            placed.RemoveAt(placed.Count - 1);
                            for (int c = 0; c < len; c++) ws.occupied[testArr[c]] = false;
                            if (ok)
                            {
                                chosenLen = len;
                                chosenDir = dir;
                                chosenInsertIdx = placed.Count;
                                break;
                            }
                        }
                    }
                }

                if (chosenLen == 0) break;

                int[] arr = new int[chosenLen];
                Array.Copy(ws.tmpPath, arr, chosenLen);
                placed.Insert(chosenInsertIdx, new TempSnake { cells = arr, len = chosenLen, dir = chosenDir });
                snakeDirs.Insert(chosenInsertIdx, chosenDir);
                dirCounts[chosenDir]++;
                for (int c = 0; c < chosenLen; c++)
                    ws.occupied[arr[c]] = true;
            }
        }
    }

    private static void AbsorbTailGapsMultiPass(Workspace ws, List<TempSnake> placed, in BoardSpec spec, int activeCells, int capLen)
    {
        int cols = spec.cols;
        int rows = spec.rows;
        int totalCells = cols * rows;
        int maxSnakeLen = Math.Max(capLen, 14);

        // Pass 1: exact reverse-order safe tail absorption until convergence
        for (int pass = 0; pass < 10; pass++)
        {
            for (int i = 0; i < totalCells; i++)
                ws.maxExitAfterIdx[i] = -1;

            for (int m = 0; m < placed.Count; m++)
            {
                int h = placed[m].cells[0];
                int d = placed[m].dir;
                int rx = h % cols + Dx[d], ry = h / cols + Dy[d];
                while (rx >= 0 && rx < cols && ry >= 0 && ry < rows)
                {
                    int rIdx = ry * cols + rx;
                    if (m > ws.maxExitAfterIdx[rIdx])
                        ws.maxExitAfterIdx[rIdx] = m;
                    rx += Dx[d];
                    ry += Dy[d];
                }
            }

            bool absorbedAny = false;
            for (int k = 0; k < placed.Count; k++)
            {
                TempSnake ts = placed[k];
                if (ts.len >= maxSnakeLen) continue;

                int tail = ts.cells[ts.len - 1];
                int tx = tail % cols, ty = tail / cols;
                int hx = ts.cells[0] % cols, hy = ts.cells[0] / cols;
                int rdx = Dx[ts.dir], rdy = Dy[ts.dir];

                int bestCell = -1;
                int bestDeg = int.MaxValue;
                for (int d = 0; d < 4; d++)
                {
                    int nx = tx + Dx[d], ny = ty + Dy[d];
                    if (nx < 0 || nx >= cols || ny < 0 || ny >= rows) continue;
                    int nIdx = ny * cols + nx;
                    if (!ws.mask[nIdx] || ws.occupied[nIdx]) continue;
                    if (ws.maxExitAfterIdx[nIdx] >= k) continue;
                    if (IsCellOnRay(hx, hy, rdx, rdy, nx, ny)) continue;

                    int freeDeg = 0;
                    for (int q = 0; q < 4; q++)
                    {
                        int qx = nx + Dx[q], qy = ny + Dy[q];
                        if (qx >= 0 && qx < cols && qy >= 0 && qy < rows)
                        {
                            int qIdx = qy * cols + qx;
                            if (ws.mask[qIdx] && !ws.occupied[qIdx]) freeDeg++;
                        }
                    }
                    if (freeDeg < bestDeg)
                    {
                        bestDeg = freeDeg;
                        bestCell = nIdx;
                    }
                }

                if (bestCell >= 0)
                {
                    AppendCellToTempSnake(ref ts, bestCell);
                    placed[k] = ts;
                    ws.occupied[bestCell] = true;
                    absorbedAny = true;
                }
            }
            if (!absorbedAny) break;
        }

        // Pass 2: For any stubborn remaining empty cells where reverse-order check was too conservative
        // (because another snake index was merely ordered earlier in array without true cyclic dependence),
        // directly test peel-solvability upon tail extension.
        int remainingEmpty = activeCells;
        for (int i = 0; i < totalCells; i++)
            if (ws.mask[i] && ws.occupied[i]) remainingEmpty--;

        if (remainingEmpty <= 0) return;

        for (int pass = 0; pass < 6; pass++)
        {
            bool progress = false;
            for (int k = 0; k < placed.Count; k++)
            {
                TempSnake ts = placed[k];
                if (ts.len >= maxSnakeLen) continue;
                int tail = ts.cells[ts.len - 1];
                int tx = tail % cols, ty = tail / cols;
                int hx = ts.cells[0] % cols, hy = ts.cells[0] / cols;
                int rdx = Dx[ts.dir], rdy = Dy[ts.dir];
                bool advanced = false;

                for (int d = 0; d < 4; d++)
                {
                    int nx = tx + Dx[d], ny = ty + Dy[d];
                    if (nx < 0 || nx >= cols || ny < 0 || ny >= rows) continue;
                    int nIdx = ny * cols + nx;
                    if (!ws.mask[nIdx] || ws.occupied[nIdx]) continue;
                    if (IsCellOnRay(hx, hy, rdx, rdy, nx, ny)) continue;

                    AppendCellToTempSnake(ref ts, nIdx);
                    placed[k] = ts;
                    ws.occupied[nIdx] = true;

                    if (QuickCanPeelSolveAll(ws, placed, cols, rows))
                    {
                        progress = true;
                        advanced = true;
                        break;
                    }

                    // Rollback
                    ts.len--;
                    placed[k] = ts;
                    ws.occupied[nIdx] = false;
                }

                // Also try advancing head 1 cell straight forward along its own exit ray
                if (!advanced)
                {
                    int fx = hx + rdx, fy = hy + rdy;
                    if (fx >= 0 && fx < cols && fy >= 0 && fy < rows)
                    {
                        int fIdx = fy * cols + fx;
                        if (ws.mask[fIdx] && !ws.occupied[fIdx])
                        {
                            int[] origCells = ts.cells;
                            int origLen = ts.len;
                            int[] prep = new int[Math.Max(origCells.Length, origLen + 2)];
                            prep[0] = fIdx;
                            Array.Copy(origCells, 0, prep, 1, origLen);
                            ts.cells = prep;
                            ts.len = origLen + 1;
                            placed[k] = ts;
                            ws.occupied[fIdx] = true;

                            if (QuickCanPeelSolveAll(ws, placed, cols, rows))
                            {
                                progress = true;
                            }
                            else
                            {
                                ts.cells = origCells;
                                ts.len = origLen;
                                placed[k] = ts;
                                ws.occupied[fIdx] = false;
                            }
                        }
                    }
                }
            }
            if (!progress) break;
        }
    }

    private static void DissolveTwoCellStubs(Workspace ws, List<TempSnake> placed, in BoardSpec spec)
    {
        int cols = spec.cols;
        int rows = spec.rows;
        int totalCells = cols * rows;
        int maxLen = Math.Max(spec.maxSnakeLen, 16) + 2;

        for (int pass = 0; pass < 3; pass++)
        {
            bool dissolvedAny = false;
            for (int i = placed.Count - 1; i >= 0; i--)
            {
                TempSnake stub = placed[i];
                if (stub.len > 2) continue;
                if (placed.Count - 1 < spec.minSnakes) break;

                int c0 = stub.cells[0];
                int c1 = stub.cells[1];

                // Temporarily remove stub cells from occupied
                ws.occupied[c0] = false;
                ws.occupied[c1] = false;
                bool resolved = false;

                // Option 1: Extend ONE neighboring snake's tail across both cells (c0 then c1, or c1 then c0)
                for (int orderFlip = 0; orderFlip < 2 && !resolved; orderFlip++)
                {
                    int firstCell = orderFlip == 0 ? c0 : c1;
                    int secondCell = orderFlip == 0 ? c1 : c0;
                    int fx = firstCell % cols, fy = firstCell / cols;
                    int sx = secondCell % cols, sy = secondCell / cols;

                    for (int k = 0; k < placed.Count && !resolved; k++)
                    {
                        if (k == i) continue;
                        TempSnake nbr = placed[k];
                        if (nbr.len + 2 > maxLen) continue;
                        int tail = nbr.cells[nbr.len - 1];
                        int tx = tail % cols, ty = tail / cols;
                        if (Math.Abs(tx - fx) + Math.Abs(ty - fy) != 1) continue;

                        int hx = nbr.cells[0] % cols, hy = nbr.cells[0] / cols;
                        int rdx = Dx[nbr.dir], rdy = Dy[nbr.dir];
                        if (IsCellOnRay(hx, hy, rdx, rdy, fx, fy) || IsCellOnRay(hx, hy, rdx, rdy, sx, sy))
                            continue;

                        AppendCellToTempSnake(ref nbr, firstCell);
                        AppendCellToTempSnake(ref nbr, secondCell);
                        placed[k] = nbr;
                        ws.occupied[c0] = true;
                        ws.occupied[c1] = true;

                        if (QuickCanPeelSolveAllExcluding(ws, placed, i, cols, rows))
                        {
                            placed.RemoveAt(i);
                            resolved = true;
                            dissolvedAny = true;
                            break;
                        }

                        nbr.len -= 2;
                        placed[k] = nbr;
                        ws.occupied[c0] = false;
                        ws.occupied[c1] = false;
                    }
                }

                // Option 2: Split c0 and c1 onto two DIFFERENT neighboring tails
                if (!resolved)
                {
                    int kA = -1, kB = -1;
                    for (int k = 0; k < placed.Count && kA < 0; k++)
                    {
                        if (k == i) continue;
                        TempSnake nA = placed[k];
                        if (nA.len >= maxLen) continue;
                        int tailA = nA.cells[nA.len - 1];
                        if (Math.Abs(tailA % cols - c0 % cols) + Math.Abs(tailA / cols - c0 / cols) != 1) continue;
                        if (IsCellOnRay(nA.cells[0] % cols, nA.cells[0] / cols, Dx[nA.dir], Dy[nA.dir], c0 % cols, c0 / cols)) continue;

                        for (int m = 0; m < placed.Count; m++)
                        {
                            if (m == i || m == k) continue;
                            TempSnake nB = placed[m];
                            if (nB.len >= maxLen) continue;
                            int tailB = nB.cells[nB.len - 1];
                            if (Math.Abs(tailB % cols - c1 % cols) + Math.Abs(tailB / cols - c1 / cols) != 1) continue;
                            if (IsCellOnRay(nB.cells[0] % cols, nB.cells[0] / cols, Dx[nB.dir], Dy[nB.dir], c1 % cols, c1 / cols)) continue;

                            AppendCellToTempSnake(ref nA, c0);
                            AppendCellToTempSnake(ref nB, c1);
                            placed[k] = nA;
                            placed[m] = nB;
                            ws.occupied[c0] = true;
                            ws.occupied[c1] = true;

                            if (QuickCanPeelSolveAllExcluding(ws, placed, i, cols, rows))
                            {
                                kA = k;
                                kB = m;
                                placed.RemoveAt(i);
                                resolved = true;
                                dissolvedAny = true;
                                break;
                            }

                            nA.len--;
                            nB.len--;
                            placed[k] = nA;
                            placed[m] = nB;
                            ws.occupied[c0] = false;
                            ws.occupied[c1] = false;
                        }
                    }
                }

                // Option 3: Prepend straight forward along an adjacent neighbor's HEAD ray
                if (!resolved)
                {
                    for (int k = 0; k < placed.Count && !resolved; k++)
                    {
                        if (k == i) continue;
                        TempSnake nbr = placed[k];
                        if (nbr.len + 2 > maxLen) continue;
                        int hCell = nbr.cells[0];
                        int hx = hCell % cols, hy = hCell / cols;
                        int rdx = Dx[nbr.dir], rdy = Dy[nbr.dir];
                        int nextX = hx + rdx, nextY = hy + rdy;
                        if (nextX < 0 || nextX >= cols || nextY < 0 || nextY >= rows) continue;
                        int nextIdx = nextY * cols + nextX;
                        if (nextIdx != c0 && nextIdx != c1) continue;

                        int farX = nextX + rdx, farY = nextY + rdy;
                        bool canTwo = farX >= 0 && farX < cols && farY >= 0 && farY < rows && (farY * cols + farX == (nextIdx == c0 ? c1 : c0));
                        if (!canTwo) continue;

                        int secondIdx = nextIdx == c0 ? c1 : c0;
                        int[] shifted = new int[Math.Max(nbr.cells.Length, nbr.len + 2)];
                        shifted[0] = secondIdx;
                        shifted[1] = nextIdx;
                        Array.Copy(nbr.cells, 0, shifted, 2, nbr.len);
                        int[] origArr = nbr.cells;
                        nbr.cells = shifted;
                        nbr.len += 2;
                        placed[k] = nbr;
                        ws.occupied[c0] = true;
                        ws.occupied[c1] = true;

                        if (QuickCanPeelSolveAllExcluding(ws, placed, i, cols, rows))
                        {
                            placed.RemoveAt(i);
                            resolved = true;
                            dissolvedAny = true;
                            break;
                        }

                        nbr.cells = origArr;
                        nbr.len -= 2;
                        placed[k] = nbr;
                        ws.occupied[c0] = false;
                        ws.occupied[c1] = false;
                    }
                }

                if (!resolved)
                {
                    ws.occupied[c0] = true;
                    ws.occupied[c1] = true;
                }
            }
            if (!dissolvedAny) break;
        }
    }

    private static void AppendCellToTempSnake(ref TempSnake ts, int cellIdx)
    {
        if (ts.len >= ts.cells.Length)
        {
            int[] grown = new int[Math.Max(ts.cells.Length * 2, ts.len + 4)];
            Array.Copy(ts.cells, grown, ts.len);
            ts.cells = grown;
        }
        ts.cells[ts.len++] = cellIdx;
    }

    private static bool QuickCanPeelSolveAll(Workspace ws, List<TempSnake> snakes, int cols, int rows)
    {
        return QuickCanPeelSolveAllExcluding(ws, snakes, -1, cols, rows);
    }

    private static bool QuickCanPeelSolveAllExcluding(Workspace ws, List<TempSnake> snakes, int skipIdx, int cols, int rows)
    {
        int n = snakes.Count;
        int activeTotal = skipIdx >= 0 ? n - 1 : n;
        if (activeTotal <= 0) return false;

        int stamp = ++ws.stampCounter;
        int clearedCount = 0;

        // Caller guarantees ws.occupied reflects exact live cells of active snakes!
        bool solved = true;
        int freedBatchTail = 0;

        while (clearedCount < activeTotal)
        {
            freedBatchTail = 0;
            for (int i = 0; i < n; i++)
            {
                if (i == skipIdx || ws.peelRemoved[i] == stamp) continue;
                TempSnake ts = snakes[i];
                int hx = ts.cells[0] % cols, hy = ts.cells[0] / cols;
                int dx = Dx[ts.dir], dy = Dy[ts.dir];
                int rx = hx + dx, ry = hy + dy;
                bool blocked = false;
                while (rx >= 0 && rx < cols && ry >= 0 && ry < rows)
                {
                    if (ws.occupied[ry * cols + rx])
                    {
                        blocked = true;
                        break;
                    }
                    rx += dx;
                    ry += dy;
                }
                if (!blocked)
                    ws.peelOrder[freedBatchTail++] = i;
            }

            if (freedBatchTail == 0)
            {
                solved = false;
                break;
            }

            for (int k = 0; k < freedBatchTail; k++)
            {
                int idx = ws.peelOrder[k];
                ws.peelRemoved[idx] = stamp;
                clearedCount++;
                TempSnake ts = snakes[idx];
                for (int c = 0; c < ts.len; c++)
                    ws.occupied[ts.cells[c]] = false;
            }
        }

        // Restore ws.occupied cleanly
        for (int i = 0; i < n; i++)
        {
            if (i == skipIdx) continue;
            TempSnake ts = snakes[i];
            for (int c = 0; c < ts.len; c++)
                ws.occupied[ts.cells[c]] = true;
        }
        return solved;
    }

    private static bool ComputeTopologicalPeelOrder(
        Workspace ws,
        List<TempSnake> snakes,
        in BoardSpec spec,
        int activeCells,
        out List<List<Vector2Int>> orderedPaths,
        out PeelMetrics metrics)
    {
        int n = snakes.Count;
        int cols = spec.cols;
        int rows = spec.rows;
        int totalCells = cols * rows;

        metrics = new PeelMetrics
        {
            isSolvable = false,
            snakeCount = n,
            activeMaskCells = activeCells
        };
        orderedPaths = new List<List<Vector2Int>>(n);
        if (n == 0) return false;

        Array.Clear(ws.occupied, 0, totalCells);
        for (int i = 0; i < totalCells; i++)
            ws.cellOwner[i] = -1;

        int[] dirCounts = new int[4];
        int totalOcc = 0;
        int stubs2 = 0, under6 = 0;
        int outerTotal = 0, outerBlocked = 0;
        int longLocks = 0;

        for (int i = 0; i < n; i++)
        {
            TempSnake ts = snakes[i];
            if (ts.len < 2) return false;
            if (ts.len == 2) stubs2++;
            if (ts.len < 6) under6++;
            dirCounts[ts.dir]++;
            for (int c = 0; c < ts.len; c++)
            {
                int cellIdx = ts.cells[c];
                ws.occupied[cellIdx] = true;
                ws.cellOwner[cellIdx] = i;
                totalOcc++;
            }
        }

        // Adjacency & ray metrics prior to clearing
        int sameEdges = 0, perpOppEdges = 0;
        for (int i = 0; i < n; i++)
        {
            TempSnake ts = snakes[i];
            int hx = ts.cells[0] % cols, hy = ts.cells[0] / cols;
            int dx = Dx[ts.dir], dy = Dy[ts.dir];
            bool nearEdge = hx <= 1 || hx >= cols - 2 || hy <= 1 || hy >= rows - 2;
            if (!nearEdge)
            {
                if (hx > 0 && !ws.mask[hy * cols + (hx - 1)]) nearEdge = true;
                else if (hx + 1 < cols && !ws.mask[hy * cols + (hx + 1)]) nearEdge = true;
                else if (hy > 0 && !ws.mask[(hy - 1) * cols + hx]) nearEdge = true;
                else if (hy + 1 < rows && !ws.mask[(hy + 1) * cols + hx]) nearEdge = true;
            }

            int rx = hx + dx, ry = hy + dy, step = 1;
            bool blocked = false;
            while (rx >= 0 && rx < cols && ry >= 0 && ry < rows)
            {
                if (ws.occupied[ry * cols + rx])
                {
                    blocked = true;
                    if (step >= 6 && step <= 14) longLocks++;
                    break;
                }
                rx += dx;
                ry += dy;
                step++;
            }

            if (nearEdge)
            {
                outerTotal++;
                float inwardDot = (cols * 0.5f - hx) * dx + (rows * 0.5f - hy) * dy;
                if (inwardDot > 0.25f || (blocked && inwardDot >= -0.25f))
                    outerBlocked++;
            }

            for (int c = 0; c < ts.len; c++)
            {
                int cell = ts.cells[c];
                int cx = cell % cols, cy = cell / cols;
                // Count orthogonal right & up neighbor pairs between distinct snakes
                if (cx + 1 < cols)
                {
                    int other = ws.cellOwner[cell + 1];
                    if (other >= 0 && other != i)
                    {
                        if (snakes[other].dir == ts.dir) sameEdges++;
                        else perpOppEdges++;
                    }
                }
                if (cy + 1 < rows)
                {
                    int other = ws.cellOwner[cell + cols];
                    if (other >= 0 && other != i)
                    {
                        if (snakes[other].dir == ts.dir) sameEdges++;
                        else perpOppEdges++;
                    }
                }
            }
        }

        // Full peel simulation tracking first 65% simultaneously-free counts and emission order
        int stamp = ++ws.stampCounter;
        int clearedCount = 0;
        int initFree = 0, waves = 0;
        int target65 = Math.Max(1, (int)Math.Ceiling(n * 0.65f));
        int waveSum65 = 0, waveSamples65 = 0, maxFree65 = 0;
        var waveBatch = new List<int>(32);

        while (clearedCount < n)
        {
            waveBatch.Clear();
            for (int i = 0; i < n; i++)
            {
                if (ws.peelRemoved[i] == stamp) continue;
                TempSnake ts = snakes[i];
                int hx = ts.cells[0] % cols, hy = ts.cells[0] / cols;
                int dx = Dx[ts.dir], dy = Dy[ts.dir];
                int rx = hx + dx, ry = hy + dy;
                bool blocked = false;
                while (rx >= 0 && rx < cols && ry >= 0 && ry < rows)
                {
                    if (ws.occupied[ry * cols + rx])
                    {
                        blocked = true;
                        break;
                    }
                    rx += dx;
                    ry += dy;
                }
                if (!blocked) waveBatch.Add(i);
            }

            if (waveBatch.Count == 0)
                return false;

            if (waves == 0) initFree = waveBatch.Count;
            if (clearedCount < target65)
            {
                waveSum65 += waveBatch.Count;
                waveSamples65++;
                if (waveBatch.Count > maxFree65) maxFree65 = waveBatch.Count;
            }
            waves++;

            for (int b = 0; b < waveBatch.Count; b++)
            {
                int idx = waveBatch[b];
                ws.peelRemoved[idx] = stamp;
                clearedCount++;
                TempSnake ts = snakes[idx];
                var path = new List<Vector2Int>(ts.len);
                for (int c = 0; c < ts.len; c++)
                {
                    int cellIdx = ts.cells[c];
                    ws.occupied[cellIdx] = false;
                    path.Add(new Vector2Int(cellIdx % cols, cellIdx / cols));
                }
                orderedPaths.Add(path);
            }
        }

        float minR = 1f, maxR = 0f;
        for (int d = 0; d < 4; d++)
        {
            float r = dirCounts[d] / (float)n;
            if (r < minR) minR = r;
            if (r > maxR) maxR = r;
        }
        int totalEdges = sameEdges + perpOppEdges;

        metrics.isSolvable = true;
        metrics.occupiedCells = totalOcc;
        metrics.fillRatio = activeCells > 0 ? totalOcc / (float)activeCells : 0f;
        metrics.initialFreeCount = initFree;
        metrics.totalWaves = waves;
        metrics.maxSimultaneousFreeFirst65Pct = maxFree65;
        metrics.avgSimultaneousFreeFirst65Pct = waveSamples65 > 0 ? waveSum65 / (float)waveSamples65 : initFree;
        metrics.longRangeLockCount = longLocks;
        metrics.twoCellStubCount = stubs2;
        metrics.underSixCount = under6;
        metrics.outerBlockedPct = outerTotal > 0 ? (outerBlocked * 100f) / outerTotal : 100f;
        metrics.minDirRatio = minR;
        metrics.maxDirRatio = maxR;
        metrics.sameDirAdjRatio = totalEdges > 0 ? sameEdges / (float)totalEdges : 0f;
        metrics.oppAndPerpAdjRatio = totalEdges > 0 ? perpOppEdges / (float)totalEdges : 1f;
        return true;
    }

    private static bool IsCarvedOrderStrictlySolvable(Workspace ws, List<List<Vector2Int>> paths, int cols, int rows)
    {
        if (paths == null || paths.Count == 0) return false;
        int totalCells = cols * rows;
        Array.Clear(ws.occupied, 0, totalCells);

        for (int i = 0; i < paths.Count; i++)
        {
            List<Vector2Int> p = paths[i];
            if (p == null || p.Count < 2) return false;
            for (int c = 0; c < p.Count; c++)
            {
                Vector2Int cell = p[c];
                if (cell.x < 0 || cell.x >= cols || cell.y < 0 || cell.y >= rows) return false;
                int idx = cell.y * cols + cell.x;
                if (ws.occupied[idx]) return false;
                if (c > 0 && Math.Abs(p[c - 1].x - cell.x) + Math.Abs(p[c - 1].y - cell.y) != 1) return false;
                ws.occupied[idx] = true;
            }
        }

        for (int i = 0; i < paths.Count; i++)
        {
            List<Vector2Int> p = paths[i];
            Vector2Int h = p[0];
            Vector2Int dir = h - p[1];
            if (Math.Abs(dir.x) + Math.Abs(dir.y) != 1) return false;
            int rx = h.x + dir.x, ry = h.y + dir.y;
            while (rx >= 0 && rx < cols && ry >= 0 && ry < rows)
            {
                if (ws.occupied[ry * cols + rx]) return false;
                rx += dir.x;
                ry += dir.y;
            }
            for (int c = 0; c < p.Count; c++)
                ws.occupied[p[c].y * cols + p[c].x] = false;
        }
        return true;
    }

    private static bool AnyEmptyUnblockedCell(Workspace ws, int totalCells)
    {
        for (int i = 0; i < totalCells; i++)
            if (ws.mask[i] && !ws.occupied[i] && ws.rayUnblocked[i] > 0)
                return true;
        return false;
    }

    private static bool IsRayClear(bool[] occupied, int cols, int rows, int hx, int hy, int dx, int dy, out int edgeDist)
    {
        edgeDist = 0;
        int x = hx + dx, y = hy + dy;
        while (x >= 0 && x < cols && y >= 0 && y < rows)
        {
            if (occupied[y * cols + x]) return false;
            edgeDist++;
            x += dx;
            y += dy;
        }
        return true;
    }

    private static bool IsCellOnRay(int hx, int hy, int rdx, int rdy, int tx, int ty)
    {
        if (rdx > 0) return ty == hy && tx > hx;
        if (rdx < 0) return ty == hy && tx < hx;
        if (rdy > 0) return tx == hx && ty > hy;
        return tx == hx && ty < hy;
    }

    private static float Lerp(float a, float b, float t) => a + (b - a) * Math.Clamp(t, 0f, 1f);
    private static float InverseLerp(float a, float b, float v) => Math.Abs(b - a) < 1e-6f ? 0f : Math.Clamp((v - a) / (b - a), 0f, 1f);
    private static float SmoothStep(float a, float b, float t)
    {
        float x = Math.Clamp((t - a) / Math.Max(1e-6f, b - a), 0f, 1f);
        return x * x * (3f - 2f * x);
    }
}
