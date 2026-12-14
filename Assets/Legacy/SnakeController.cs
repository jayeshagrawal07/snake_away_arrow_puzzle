using System.Collections;
using System.Collections.Generic;
using SnakeEscape.Domain;
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class SnakeController : MonoBehaviour
{
    public Color bodyColor = new Color(0.051f, 0.082f, 0.169f, 1f); // Deep Crisp Navy-Black (#0D152B)
    public Color exitBlueColor = new Color(0.12f, 0.42f, 0.98f); // Royal Blue when exiting!
    public Color hitColor = new Color(0.96f, 0.14f, 0.20f);      // Collision Red
    public Color hintColor = new Color(0.08f, 0.78f, 0.36f);     // Hint Green

    public float lineWidth = 0.14f;
    [Min(1f)] public float slitherSpeed = 11f;

    [HideInInspector] public bool isMoving = false;
    [HideInInspector] public bool isExiting = false;
    [HideInInspector] public bool isCleared = false;
    [HideInInspector] public bool isGoldenPowerSnake = false;
    [HideInInspector] public bool isHintHighlighted = false;
    [HideInInspector] public List<Vector2Int> gridCells = new List<Vector2Int>();

    private LineRenderer lr;
    private List<Vector2> baseWaypoints = new List<Vector2>();
    private List<Vector2> currentWaypoints = new List<Vector2>();

    private GameObject headHolder;
    private SpriteRenderer headRenderer;

    private static Material sharedSmoothLineMat;
    private static Sprite cachedHeadWithTongueSprite;
    private static Sprite cachedImpactCircleSprite;

    private static readonly float[] TailUPts = { 0.00f, 0.20f, 0.42f, 0.64f, 0.82f, 0.93f, 1.00f };
    private static readonly float[] TailWPts = { 1.00f, 0.93f, 0.74f, 0.46f, 0.21f, 0.09f, 0.00f };
    private readonly List<Vector2> roundedBuffer = new List<Vector2>(32);
    private readonly List<Vector3> finalPtsBuffer = new List<Vector3>(128);
    private readonly List<Vector3> refinedBuffer = new List<Vector3>(144);
    private readonly List<Vector2> impactPtsBuffer = new List<Vector2>(32);
    private readonly Keyframe[] tailKeysBuffer = new Keyframe[9];
    private Vector3[] posUploadBuffer = System.Array.Empty<Vector3>();

    void Awake()
    {
        lr = GetComponent<LineRenderer>();
        DisableColliders();
        SetupLineRenderer();
    }

    void DisableColliders()
    {
        Collider2D[] cols2D = GetComponentsInChildren<Collider2D>(true);
        for (int i = 0; i < cols2D.Length; i++)
        {
            if (cols2D[i] != null)
                cols2D[i].enabled = false;
        }
        Collider[] cols3D = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols3D.Length; i++)
        {
            if (cols3D[i] != null)
                cols3D[i].enabled = false;
        }
    }

    void OnDestroy()
    {
        if (isExiting && GameManager.Instance != null)
        {
            isExiting = false;
            GameManager.Instance.OnSnakeEscapeAnimationFinished(this);
        }
    }

    void SetupLineRenderer()
    {
        if (sharedSmoothLineMat == null)
        {
            sharedSmoothLineMat = new Material(Shader.Find("Sprites/Default"));
            sharedSmoothLineMat.mainTexture = GenerateAntiAliasedLineTexture();
        }

        lr.material = sharedSmoothLineMat;
        lr.textureMode = LineTextureMode.Stretch;
        lr.alignment = LineAlignment.TransformZ;
        lr.useWorldSpace = true;
        lr.numCapVertices = 6;
        lr.numCornerVertices = 6;
        lr.sortingOrder = 5;

        AnimationCurve taper = new AnimationCurve();
        taper.AddKey(new Keyframe(0.00f, 0.76f, 0f, 0f));
        taper.AddKey(new Keyframe(0.07f, 1.00f, 0f, 0f));
        taper.AddKey(new Keyframe(0.84f, 1.00f, 0f, 0f));
        taper.AddKey(new Keyframe(0.92f, 0.68f, -3.5f, -3.5f));
        taper.AddKey(new Keyframe(0.975f, 0.16f, -6.0f, -6.0f));
        taper.AddKey(new Keyframe(1.00f, 0.00f, -4.0f, 0f));

        lr.widthCurve = taper;
        lr.widthMultiplier = lineWidth;
        SetColor(bodyColor);
    }

    static Texture2D GenerateAntiAliasedLineTexture()
    {
        int w = 16, h = 128;
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.filterMode = FilterMode.Bilinear;
        t.wrapMode = TextureWrapMode.Clamp;
        t.anisoLevel = 1;

        for (int y = 0; y < h; y++)
        {
            float ny = Mathf.Abs((y / (float)(h - 1)) * 2f - 1f);
            float alpha = Mathf.Clamp01((0.92f - ny) / 0.12f);
            Color c = new Color(1f, 1f, 1f, alpha);
            for (int x = 0; x < w; x++) t.SetPixel(x, y, c);
        }
        t.Apply();
        return t;
    }

    public void InitSnake(List<Vector2Int> cells, List<Vector2> worldPts, float customWidth)
    {
        gridCells = new List<Vector2Int>(cells);
        baseWaypoints = new List<Vector2>(worldPts);
        currentWaypoints = new List<Vector2>(worldPts);

        lineWidth = Mathf.Max(customWidth, 0.032f);
        lr.widthMultiplier = lineWidth;

        RenderCleanSnakeBody(currentWaypoints);
        CreateOrUpdateHead(currentWaypoints);
    }

    public float GetDistanceToPoint(Vector2 worldPt)
    {
        float minDist = float.MaxValue;
        for (int i = 0; i < currentWaypoints.Count - 1; i++)
        {
            float d = DistancePointToSegment(worldPt, currentWaypoints[i], currentWaypoints[i + 1]);
            if (d < minDist) minDist = d;
        }
        if (currentWaypoints.Count > 0)
        {
            float dHead = Vector2.Distance(worldPt, currentWaypoints[0]);
            if (dHead < minDist) minDist = dHead;
        }
        return minDist;
    }

    float DistancePointToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        if (lenSq < 0.0001f) return Vector2.Distance(p, a);
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
        return Vector2.Distance(p, a + t * ab);
    }

    void RenderCleanSnakeBody(List<Vector2> pts)
    {
        if (pts == null || pts.Count < 2) return;

        roundedBuffer.Clear();
        roundedBuffer.Add(pts[0]);

        for (int i = 1; i < pts.Count - 1; i++)
        {
            Vector2 prev = pts[i - 1];
            Vector2 curr = pts[i];
            Vector2 next = pts[i + 1];

            Vector2 d1 = curr - prev;
            Vector2 d2 = next - curr;
            float l1 = d1.magnitude;
            float l2 = d2.magnitude;

            if (l1 > 0.03f && l2 > 0.03f && Vector2.Angle(d1, d2) > 10f)
            {
                float cut = Mathf.Min(l1 * 0.22f, l2 * 0.22f, lineWidth * 0.62f);
                Vector2 pA = curr - d1.normalized * cut;
                Vector2 pB = curr + d2.normalized * cut;

                for (int s = 0; s <= 6; s++)
                {
                    float t = s / 6f;
                    Vector2 arc = (1f - t) * (1f - t) * pA + 2f * (1f - t) * t * curr + t * t * pB;
                    roundedBuffer.Add(arc);
                }
            }
            else
            {
                roundedBuffer.Add(curr);
            }
        }
        roundedBuffer.Add(pts[pts.Count - 1]);

        finalPtsBuffer.Clear();
        for (int i = 0; i < roundedBuffer.Count - 1; i++)
        {
            Vector2 a = roundedBuffer[i];
            Vector2 b = roundedBuffer[i + 1];
            float segLen = Vector2.Distance(a, b);

            int steps = Mathf.Max(2, Mathf.CeilToInt(segLen / 0.04f));
            for (int s = 0; s < steps; s++)
            {
                float t = s / (float)steps;
                Vector2 pos = Vector2.Lerp(a, b, t);
                finalPtsBuffer.Add(new Vector3(pos.x, pos.y, 0f));
            }
        }

        Vector2 tail = roundedBuffer[roundedBuffer.Count - 1];
        finalPtsBuffer.Add(new Vector3(tail.x, tail.y, 0f));

        ApplyDynamicTailTaper(finalPtsBuffer);
        int ptCount = finalPtsBuffer.Count;
        if (posUploadBuffer.Length < ptCount)
            posUploadBuffer = new Vector3[Mathf.NextPowerOfTwo(ptCount)];
        finalPtsBuffer.CopyTo(0, posUploadBuffer, 0, ptCount);
        lr.positionCount = ptCount;
        lr.SetPositions(posUploadBuffer);
    }

    private AnimationCurve dynamicTailCurve;

    void ApplyDynamicTailTaper(List<Vector3> pts)
    {
        if (lr == null || pts == null || pts.Count < 2)
            return;

        float totalLen = 0f;
        for (int i = 1; i < pts.Count; i++)
            totalLen += Vector3.Distance(pts[i - 1], pts[i]);

        if (totalLen <= 0.0005f)
            return;

        // Keep full body thickness constant everywhere and taper only the trailing ~0.95 cell at tail end.
        float bodyWidth = Mathf.Max(0.02f, lr.widthMultiplier);
        float desiredTailLen = bodyWidth * 2.55f;
        float tailWorldLen = Mathf.Clamp(desiredTailLen, 0.02f, totalLen * 0.42f);
        float tailStartDist = Mathf.Max(0f, totalLen - tailWorldLen);
        float subStep = Mathf.Max(0.004f, tailWorldLen / 8f);

        refinedBuffer.Clear();
        refinedBuffer.Add(pts[0]);

        float cumDist = 0f;
        for (int i = 1; i < pts.Count; i++)
        {
            Vector3 a = pts[i - 1];
            Vector3 b = pts[i];
            float segLen = Vector3.Distance(a, b);
            if (segLen <= 0.00001f)
                continue;

            float segEnd = cumDist + segLen;
            if (segEnd > tailStartDist)
            {
                float splitStart = Mathf.Max(cumDist, tailStartDist);
                int steps = Mathf.CeilToInt((segEnd - splitStart) / subStep);
                for (int s = 1; s < steps; s++)
                {
                    float targetD = Mathf.Lerp(splitStart, segEnd, s / (float)steps);
                    float localT = (targetD - cumDist) / segLen;
                    if (localT > 0.001f && localT < 0.999f)
                        refinedBuffer.Add(Vector3.Lerp(a, b, localT));
                }
            }

            refinedBuffer.Add(b);
            cumDist = segEnd;
        }

        if (refinedBuffer.Count >= 2)
        {
            pts.Clear();
            pts.AddRange(refinedBuffer);
        }

        float tailStartT = Mathf.Clamp(tailStartDist / totalLen, 0.22f, 0.985f);
        float neckT = Mathf.Min(0.07f, tailStartT * 0.35f);
        float span = Mathf.Max(0.005f, 1f - tailStartT);

        tailKeysBuffer[0] = new Keyframe(0.00f, 0.76f, 0f, 0f);
        tailKeysBuffer[1] = new Keyframe(neckT, 1.00f, 0f, 0f);

        for (int i = 0; i < TailUPts.Length; i++)
        {
            float t = (i == TailUPts.Length - 1) ? 1.00f : (tailStartT + TailUPts[i] * span);
            float inSlope = 0f;
            float outSlope = 0f;

            if (i > 0)
            {
                float prevT = (i - 1 == 0) ? tailStartT : (tailStartT + TailUPts[i - 1] * span);
                float dtPrev = Mathf.Max(0.0005f, t - prevT);
                inSlope = (TailWPts[i] - TailWPts[i - 1]) / dtPrev;
            }
            if (i < TailUPts.Length - 1)
            {
                float nextT = (i + 1 == TailUPts.Length - 1) ? 1.00f : (tailStartT + TailUPts[i + 1] * span);
                float dtNext = Mathf.Max(0.0005f, nextT - t);
                outSlope = (TailWPts[i + 1] - TailWPts[i]) / dtNext;
            }

            if (i == 0)
            {
                inSlope = 0f;
                outSlope = Mathf.Min(0f, outSlope * 0.35f);
            }
            else if (i == TailUPts.Length - 1)
            {
                inSlope = Mathf.Min(0f, inSlope);
                outSlope = 0f;
            }
            else
            {
                float avg = 0.5f * (inSlope + outSlope);
                float clamped = Mathf.Clamp(avg, Mathf.Min(inSlope, outSlope) * 1.15f, 0f);
                inSlope = clamped;
                outSlope = clamped;
            }

            tailKeysBuffer[2 + i] = new Keyframe(t, TailWPts[i], inSlope, outSlope);
        }

        if (dynamicTailCurve == null)
            dynamicTailCurve = new AnimationCurve(tailKeysBuffer);
        else
            dynamicTailCurve.keys = tailKeysBuffer;

        lr.widthCurve = dynamicTailCurve;
    }

    void CreateOrUpdateHead(List<Vector2> pts)
    {
        if (pts.Count < 2) return;

        if (headHolder == null)
        {
            headHolder = new GameObject("ViperHead");
            headHolder.transform.SetParent(transform);

            GameObject hObj = new GameObject("HeadWithTongueSprite");
            hObj.transform.SetParent(headHolder.transform, false);
            headRenderer = hObj.AddComponent<SpriteRenderer>();
            headRenderer.material = new Material(Shader.Find("Sprites/Default"));
            headRenderer.sortingOrder = lr.sortingOrder + 2;

            if (cachedHeadWithTongueSprite == null)
                cachedHeadWithTongueSprite = GenerateOrganicViperHeadWithTongue();

            headRenderer.sprite = cachedHeadWithTongueSprite;
        }

        AlignHead(pts);
        SetColor(bodyColor);
    }

    void AlignHead(List<Vector2> pts)
    {
        if (pts.Count < 2 || headHolder == null) return;
        Vector2 head = pts[0];
        Vector2 neck = pts[1];
        Vector2 dir = (head - neck).normalized;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        headHolder.transform.position = new Vector3(head.x, head.y, 0f);
        headHolder.transform.rotation = Quaternion.Euler(0f, 0f, angle - 90f);
        headHolder.transform.localScale = Vector3.one * (lineWidth * 1.22f);
    }

    public Vector2Int GetGridHead() => gridCells[0];

    public Vector2Int GetGridForwardDir()
    {
        if (gridCells.Count < 2) return Vector2Int.up;
        Vector2Int d = gridCells[0] - gridCells[1];
        return new Vector2Int(Mathf.Clamp(d.x, -1, 1), Mathf.Clamp(d.y, -1, 1));
    }

    public Vector2 GetWorldForwardDir()
    {
        if (currentWaypoints.Count < 2) return Vector2.up;
        return (currentWaypoints[0] - currentWaypoints[1]).normalized;
    }

    public void EraseImmediately()
    {
        if (isMoving || isExiting || isCleared) return;

        isCleared = true;
        isExiting = false;
        DisableColliders();
        if (GameManager.Instance != null)
        {
            GameManager.Instance.RevealDotsAlongSnake(baseWaypoints);
            GameManager.Instance.OnSnakeCleared(this);
            GameManager.Instance.OnSnakeEscapeAnimationFinished(this);
        }
        Destroy(gameObject);
    }

    public void TriggerTap()
    {
        if (isMoving || isExiting || isCleared) return;
        if (GameManager.Instance == null || GameManager.Instance.isPaused) return;
        if (GameManager.Instance.IsGoldenChainExitInProgress) return;
        if (!GameManager.Instance.RegisterChallengeTap()) return;
        StartCoroutine(ExecuteTapRoutine(false, 1f));
    }

    public void TriggerForceChainExit(float audioPitch = 1f)
    {
        if (isMoving || isExiting || isCleared) return;
        if (GameManager.Instance == null || GameManager.Instance.isPaused) return;
        StartCoroutine(ExecuteTapRoutine(true, audioPitch));
    }

    public void SetGoldenAppearance(Color goldenColor)
    {
        isGoldenPowerSnake = true;
        bodyColor = goldenColor;
        SetColor(goldenColor);
    }

    IEnumerator ExecuteTapRoutine(bool ignoreBlockCheck, float escapeAudioPitch)
    {
        isMoving = true;

        int freeCellsAhead = 0;
        bool clear = ignoreBlockCheck;
        if (!clear)
        {
            MoveResult result = GameManager.Instance.EvaluateEscapeMove(this, out freeCellsAhead);
            clear = result.IsValid;
        }

        if (!clear)
        {
            float spacing = GameManager.Instance.currentSpacing;
            float maxMoveDist = (freeCellsAhead * spacing) + (spacing * 0.34f);
            Vector2 fwd = GetWorldForwardDir();

            float moved = 0f;
            float hitSpeed = slitherSpeed * 0.9f;
            while (moved < maxMoveDist)
            {
                if (GameManager.Instance.isPaused) { yield return null; continue; }
                float dt = Mathf.Min(Time.deltaTime, 0.033f);
                float step = Mathf.Min(hitSpeed * dt, maxMoveDist - moved);
                moved += step;
                AdvanceListAlongPath(currentWaypoints, fwd, step);
                RenderCleanSnakeBody(currentWaypoints);
                AlignHead(currentWaypoints);
                yield return null;
            }

            SetColor(hitColor);
            if (GameManager.Instance != null)
            {
                GameManager.Instance.PlayBlockedSound();
                GameManager.Instance.OnMistake();
            }

            GameObject impactDot = SpawnImpactCircle(currentWaypoints[0] + fwd * (lineWidth * 0.45f));

            impactPtsBuffer.Clear();
            impactPtsBuffer.AddRange(currentWaypoints);
            float shakeTimer = 0.24f;
            while (shakeTimer > 0f)
            {
                if (GameManager.Instance.isPaused) { yield return null; continue; }
                float dt = Mathf.Min(Time.deltaTime, 0.033f);
                shakeTimer -= dt;
                Vector2 jitter = Random.insideUnitCircle * (lineWidth * 0.16f);
                for (int i = 0; i < currentWaypoints.Count; i++)
                    currentWaypoints[i] = impactPtsBuffer[i] + jitter;
                RenderCleanSnakeBody(currentWaypoints);
                AlignHead(currentWaypoints);
                yield return null;
            }

            if (impactDot != null) Destroy(impactDot);

            float returnDuration = Mathf.Clamp(maxMoveDist / hitSpeed, 0.10f, 0.25f);
            float elapsed = 0f;
            while (elapsed < returnDuration)
            {
                if (GameManager.Instance.isPaused) { yield return null; continue; }
                float dt = Mathf.Min(Time.deltaTime, 0.033f);
                elapsed += dt;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / returnDuration);
                LerpPointListsInto(impactPtsBuffer, baseWaypoints, t, currentWaypoints);
                RenderCleanSnakeBody(currentWaypoints);
                AlignHead(currentWaypoints);
                yield return null;
            }

            currentWaypoints.Clear();
            currentWaypoints.AddRange(baseWaypoints);
            RenderCleanSnakeBody(currentWaypoints);
            AlignHead(currentWaypoints);
            SetColor(bodyColor);
            isMoving = false;
        }
        else
        {
            // Turn Vibrant Royal Blue, immediately release occupancy/colliders,
            // and play the full off-screen slither animation before triggering win!
            isExiting = true;
            isCleared = true;
            DisableColliders();
            SetColor(isGoldenPowerSnake ? bodyColor : exitBlueColor);

            Vector2 fwd = GetWorldForwardDir();
            if (fwd.sqrMagnitude < 0.0001f)
                fwd = Vector2.up;
            fwd.Normalize();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.TriggerHaptic(false);
                GameManager.Instance.PlayEscapeSound(escapeAudioPitch);
                GameManager.Instance.OnSnakeCleared(this);
                GameManager.Instance.RevealDotsAlongSnake(baseWaypoints);
            }

            float exitCenterX = 0f;
            float exitCenterY = 0f;
            float exitHalfW = 9.5f;
            float exitHalfH = 11.5f;
            if (GameManager.Instance != null)
                GameManager.Instance.GetExitViewportBounds(out exitCenterX, out exitCenterY, out exitHalfW, out exitHalfH);

            float launchElapsed = 0f;
            while (currentWaypoints.Count > 1 && launchElapsed < 4.5f)
            {
                if (GameManager.Instance != null && GameManager.Instance.isPaused)
                {
                    yield return null;
                    continue;
                }

                float dt = Mathf.Min(Time.deltaTime, 0.033f);
                launchElapsed += dt;
                float acceleration = Mathf.SmoothStep(0.58f, 1f, Mathf.Clamp01(launchElapsed / 0.42f));
                float step = Mathf.Max(1f, slitherSpeed) * acceleration * dt;
                AdvanceListAlongPath(currentWaypoints, fwd, step);

                RenderCleanSnakeBody(currentWaypoints);
                AlignHead(currentWaypoints);

                Vector2 tail = currentWaypoints[currentWaypoints.Count - 1];
                if (Mathf.Abs(tail.x - exitCenterX) > exitHalfW || Mathf.Abs(tail.y - exitCenterY) > exitHalfH)
                    break;

                yield return null;
            }

            isExiting = false;
            isMoving = false;
            if (GameManager.Instance != null)
                GameManager.Instance.OnSnakeEscapeAnimationFinished(this);
            Destroy(gameObject);
        }
    }

    GameObject SpawnImpactCircle(Vector2 pos)
    {
        if (cachedImpactCircleSprite == null)
        {
            int s = 128;
            Texture2D t = new Texture2D(s, s, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Bilinear;
            t.wrapMode = TextureWrapMode.Clamp;
            t.anisoLevel = 1;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2((s - 1) * 0.5f, (s - 1) * 0.5f));
                    float a = Mathf.Clamp01((s * 0.45f - d) / 2.2f);
                    t.SetPixel(x, y, new Color(0.75f, 0.78f, 0.82f, a * 0.75f));
                }
            }
            t.Apply();
            cachedImpactCircleSprite = Sprite.Create(t, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
        }

        GameObject go = new GameObject("ImpactCircle");
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = Vector3.one * (lineWidth * 2.2f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = cachedImpactCircleSprite;
        sr.sortingOrder = 4;
        return go;
    }

    void AdvanceListAlongPath(List<Vector2> pts, Vector2 headDir, float step)
    {
        if (pts.Count < 2) return;
        pts[0] += headDir * step;

        float rem = step;
        while (rem > 0f && pts.Count > 1)
        {
            int tailIdx = pts.Count - 1;
            Vector2 tail = pts[tailIdx];
            Vector2 prev = pts[tailIdx - 1];
            float segLen = Vector2.Distance(tail, prev);

            if (pts.Count > 2)
            {
                if (segLen <= rem)
                {
                    rem -= segLen;
                    pts.RemoveAt(tailIdx);
                }
                else
                {
                    pts[tailIdx] = Vector2.MoveTowards(tail, prev, rem);
                    rem = 0f;
                }
            }
            else
            {
                pts[tailIdx] += headDir * rem;
                rem = 0f;
            }
        }
    }

    void LerpPointListsInto(List<Vector2> from, List<Vector2> to, float t, List<Vector2> target)
    {
        target.Clear();
        int count = to.Count;
        for (int i = 0; i < count; i++)
        {
            Vector2 a = (i < from.Count) ? from[i] : from[from.Count - 1];
            Vector2 b = to[i];
            target.Add(Vector2.Lerp(a, b, t));
        }
    }

    public void SetColor(Color c)
    {
        isHintHighlighted = (c == hintColor);
        if (lr != null) { lr.startColor = c; lr.endColor = c; }
        if (headRenderer != null) headRenderer.color = c;
    }

    static Sprite GenerateOrganicViperHeadWithTongue()
    {
        int w = 256, h = 384;
        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.filterMode = FilterMode.Bilinear;
        t.wrapMode = TextureWrapMode.Clamp;
        t.anisoLevel = 1;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float nx = (x / (float)(w - 1)) * 2f - 1f;
                float ny = y / (float)(h - 1);
                float alpha = 0f;

                if (ny <= 0.64f)
                {
                    float hy = ny / 0.64f;
                    float maxW;
                    if (hy < 0.14f)
                        maxW = Mathf.Lerp(0.32f, 0.36f, hy / 0.14f);
                    else if (hy < 0.42f)
                        maxW = Mathf.Lerp(0.36f, 0.72f, Mathf.Sin(((hy - 0.14f) / 0.28f) * Mathf.PI * 0.5f));
                    else
                        maxW = 0.72f * Mathf.Cos(((hy - 0.42f) / 0.58f) * Mathf.PI * 0.5f * 0.88f);

                    alpha = Mathf.Clamp01((maxW - Mathf.Abs(nx)) / 0.025f);
                }

                if (ny >= 0.60f && ny <= 0.96f)
                {
                    float ty = (ny - 0.60f) / 0.36f;
                    float tAlpha = 0f;
                    if (ty < 0.44f)
                        tAlpha = Mathf.Clamp01((0.055f - Mathf.Abs(nx)) / 0.020f);
                    else
                    {
                        float fk = (ty - 0.44f) / 0.56f;
                        float center = fk * 0.28f;
                        float halfW = Mathf.Lerp(0.048f, 0.015f, fk);
                        tAlpha = Mathf.Clamp01((halfW - Mathf.Abs(Mathf.Abs(nx) - center)) / 0.020f);
                    }
                    alpha = Mathf.Max(alpha, tAlpha);
                }

                t.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.10f), 192f);
    }
}