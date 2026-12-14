using UnityEngine;

/// <summary>
/// Synthesizes and plays UI and gameplay sound effects, restoring the 51de036 22050 Hz snake hiss.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public sealed class LegacyAudioFeedback : MonoBehaviour
{
    private const int SampleRate = 44100;
    private const int HissSampleRate = 22050;

    private struct BiquadState
    {
        public float X1, X2, Y1, Y2;
    }

    private AudioSource audioSource;
    private AudioSource hissAudioSource;

    private AudioClip buttonClip;
    private AudioClip blockedClip;
    private AudioClip escapeClip;
    private AudioClip boosterClip;
    private AudioClip eraseClip;
    private AudioClip coinCollectClip;
    private AudioClip levelCompleteClip;
    private AudioClip gameOverClip;

    private bool isEnabled = true;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
        audioSource.volume = 1f;

        hissAudioSource = gameObject.AddComponent<AudioSource>();
        hissAudioSource.playOnAwake = false;
        hissAudioSource.loop = false;
        hissAudioSource.spatialBlend = 0f;
        hissAudioSource.volume = 1f;

        buttonClip = CreateSoftClickClip("UI button", 0.028f);
        blockedClip = CreateHiss51de036("Blocked snake", 0.2f, 1701u, 0.56f);
        escapeClip = CreateHiss51de036("Snake escape", 0.34f, 9387u, 0.68f);
        boosterClip = CreateChimeSequence(
            "Booster use", new[] { 587.33f, 880.00f }, 0.22f, 0.085f, true);
        eraseClip = CreateEraseWhooshClip("Snake erase", 0.17f);
        coinCollectClip = CreateChimeSequence(
            "Coin collect", new[] { 987.77f, 1318.51f }, 0.26f, 0.075f, true);
        levelCompleteClip = CreateChimeSequence(
            "Level complete", new[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.56f, 0.095f, true);
        gameOverClip = CreateChimeSequence(
            "Game over", new[] { 392.00f, 329.63f, 261.63f }, 0.48f, 0.125f, false);
    }

    public void SetEnabled(bool enabled)
    {
        isEnabled = enabled;
        if (!isEnabled)
        {
            if (audioSource != null)
                audioSource.Stop();
            if (hissAudioSource != null)
                hissAudioSource.Stop();
        }
    }

    public void PlayButton()
    {
        PlayOneShotScaled(buttonClip, 0.30f, Random.Range(0.97f, 1.03f));
    }

    public void PlayBlocked()
    {
        PlayOneShotScaled(blockedClip, 0.60f, 1f);
    }

    public void PlayEscape()
    {
        PlayEscape(1f);
    }

    public void PlayEscape(float pitch)
    {
        if (!isEnabled || hissAudioSource == null || escapeClip == null)
            return;

        hissAudioSource.pitch = Mathf.Clamp(pitch, 0.85f, 1.35f);
        hissAudioSource.PlayOneShot(escapeClip, 0.65f);
    }

    public void PlayBooster()
    {
        PlayOneShotScaled(boosterClip, 0.58f, 1f);
    }

    public void PlayErase()
    {
        PlayOneShotScaled(eraseClip, 0.68f, Random.Range(0.97f, 1.03f));
    }

    public void PlayCoinCollect()
    {
        PlayOneShotScaled(coinCollectClip, 0.62f, 1f);
    }

    public void PlayLevelComplete()
    {
        PlayOneShotScaled(levelCompleteClip, 0.72f, 1f);
    }

    public void PlayGameOver()
    {
        PlayOneShotScaled(gameOverClip, 0.64f, 1f);
    }

    void OnDestroy()
    {
        DestroyClip(buttonClip);
        DestroyClip(blockedClip);
        DestroyClip(escapeClip);
        DestroyClip(boosterClip);
        DestroyClip(eraseClip);
        DestroyClip(coinCollectClip);
        DestroyClip(levelCompleteClip);
        DestroyClip(gameOverClip);
    }

    private void PlayOneShotScaled(AudioClip clip, float volume, float pitch)
    {
        if (!isEnabled || audioSource == null || clip == null)
            return;

        audioSource.pitch = pitch;
        audioSource.PlayOneShot(clip, volume);
    }

    private static float NextWhiteNoise(ref uint rng)
    {
        rng ^= rng << 13;
        rng ^= rng >> 17;
        rng ^= rng << 5;
        return ((rng >> 8) * (1f / 16777215f)) * 2f - 1f;
    }

    private static AudioClip CreateHiss51de036(string clipName, float duration, uint seed, float intensity)
    {
        int sampleCount = Mathf.CeilToInt(HissSampleRate * duration);
        float[] samples = new float[sampleCount];
        uint randomState = seed != 0u ? seed : 9387u;
        float lowPassBody = 0f;
        float lowPassMid = 0f;
        float lowPassAir = 0f;
        float slowRoughness = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float noise = NextWhiteNoise(ref randomState);

            lowPassBody += (noise - lowPassBody) * 0.07f;
            lowPassMid += (noise - lowPassMid) * 0.38f;
            lowPassAir += (noise - lowPassAir) * 0.76f;
            slowRoughness += (noise - slowRoughness) * 0.012f;

            float progress = i / (float)Mathf.Max(1, sampleCount - 1);
            float attack = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress * 9f));
            float release = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - progress) * 3.5f));
            float breath = 0.91f + Mathf.Sin(progress * Mathf.PI) * 0.09f;
            float envelope = attack * release * breath;

            float body = lowPassMid - lowPassBody;
            float airy = lowPassAir - lowPassMid;
            float rasp = noise - lowPassAir;
            float texture = body * 0.2f + airy * 0.66f + rasp * 0.14f + slowRoughness * 0.12f;
            samples[i] = texture * envelope * intensity;
        }

        AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, HissSampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateSoftClickClip(string clipName, float duration)
    {
        int sampleCount = Mathf.Max(1, Mathf.RoundToInt(duration * SampleRate));
        float[] samples = new float[sampleCount];

        uint rng = 6131u;
        BiquadState tickBp = default;
        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)SampleRate;
            float env = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.0015f)) * Mathf.Exp(-t * 175f);
            float body = Mathf.Sin(2f * Mathf.PI * 820f * t) * Mathf.Exp(-t * 190f);
            float microClick = StepBiquadBandPass(NextWhiteNoise(ref rng), 2800f, 1.5f, ref tickBp);
            samples[i] = (body * 0.55f + microClick * 0.65f) * env;
        }

        return FinalizeClip(clipName, samples, 0.80f, 0.0015f);
    }

    private static AudioClip CreateEraseWhooshClip(string clipName, float duration)
    {
        int sampleCount = Mathf.Max(1, Mathf.RoundToInt(duration * SampleRate));
        float[] samples = new float[sampleCount];

        uint rng = 4219u;
        BiquadState bp = default;
        double phase = 0d;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)SampleRate;
            float u = i / (float)Mathf.Max(1, sampleCount - 1);

            float white = NextWhiteNoise(ref rng);
            float puffFreq = Mathf.Lerp(1800f, 4400f, u);
            float puff = StepBiquadBandPass(white, puffFreq, 1.8f, ref bp);
            float puffEnv = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.12f)) * Mathf.Exp(-u * 4.5f);

            float sweepFreq = Mathf.Lerp(420f, 940f, Mathf.SmoothStep(0f, 1f, u));
            phase += 2d * Mathf.PI * sweepFreq / SampleRate;
            float popEnv = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.005f)) * Mathf.Exp(-t * 18f);

            samples[i] = Mathf.Sin((float)phase) * popEnv * 0.72f + puff * puffEnv * 0.32f;
        }

        return FinalizeClip(clipName, samples, 0.86f, 0.002f);
    }

    private static AudioClip CreateChimeSequence(
        string clipName,
        float[] noteFrequencies,
        float totalDuration,
        float noteStepSeconds,
        bool brightShimmer)
    {
        int sampleCount = Mathf.Max(1, Mathf.RoundToInt(totalDuration * SampleRate));
        float[] samples = new float[sampleCount];
        float decayRate = brightShimmer ? 10.5f : 8.5f;

        for (int n = 0; n < noteFrequencies.Length; n++)
        {
            float startSec = n * noteStepSeconds;
            int startIdx = Mathf.RoundToInt(startSec * SampleRate);
            if (startIdx >= sampleCount)
                break;

            float freq = noteFrequencies[n];
            double phase = 0d;
            for (int i = startIdx; i < sampleCount; i++)
            {
                float nt = (i - startIdx) / (float)SampleRate;
                float attack = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(nt / 0.006f));
                float env = attack * Mathf.Exp(-nt * decayRate);

                phase += 2d * Mathf.PI * freq / SampleRate;
                float fundamental = Mathf.Sin((float)phase);
                float overtone2 = Mathf.Sin((float)(phase * 2d)) * (brightShimmer ? 0.24f : 0.14f);
                float overtone3 = brightShimmer ? Mathf.Sin((float)(phase * 3d)) * 0.08f : 0f;

                samples[i] += (fundamental + overtone2 + overtone3) * env * 0.48f;
            }
        }

        return FinalizeClip(clipName, samples, 0.88f, 0.003f);
    }

    private static float StepBiquadBandPass(float input, float centerHz, float q, ref BiquadState st)
    {
        float omega = 2f * Mathf.PI * Mathf.Clamp(centerHz, 80f, SampleRate * 0.44f) / SampleRate;
        float sinW = Mathf.Sin(omega);
        float cosW = Mathf.Cos(omega);
        float alpha = sinW / (2f * Mathf.Max(0.35f, q));
        float a0Inv = 1f / (1f + alpha);

        float b0 = alpha * a0Inv;
        float b2 = -alpha * a0Inv;
        float a1 = (-2f * cosW) * a0Inv;
        float a2 = (1f - alpha) * a0Inv;

        float y0 = b0 * input + b2 * st.X2 - a1 * st.Y1 - a2 * st.Y2;
        st.X2 = st.X1;
        st.X1 = input;
        st.Y2 = st.Y1;
        st.Y1 = y0;
        return y0;
    }

    private static AudioClip FinalizeClip(string clipName, float[] samples, float targetPeak, float fadeSec)
    {
        int sampleCount = samples.Length;
        float maxAbs = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            float a = Mathf.Abs(samples[i]);
            if (a > maxAbs)
                maxAbs = a;
        }

        float gain = maxAbs > 1e-5f ? Mathf.Clamp(targetPeak / maxAbs, 0.05f, 12f) : 1f;
        for (int i = 0; i < sampleCount; i++)
            samples[i] = Mathf.Clamp(samples[i] * gain, -0.96f, 0.96f);

        int fadeSamples = Mathf.Min(sampleCount / 4, Mathf.RoundToInt(SampleRate * fadeSec));
        for (int i = 0; i < fadeSamples; i++)
        {
            float w = i / (float)Mathf.Max(1, fadeSamples);
            samples[i] *= w;
            samples[sampleCount - 1 - i] *= w;
        }

        AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static void DestroyClip(AudioClip clip)
    {
        if (clip != null)
            Destroy(clip);
    }
}
