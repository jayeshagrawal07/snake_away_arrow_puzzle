using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public sealed class LegacyAudioFeedback : MonoBehaviour
{
    private const int SampleRate = 44100;
    private AudioSource audioSource;
    private AudioSource hissAudioSource;
    private AudioClip buttonClip;
    private AudioClip blockedClip;
    private AudioClip[] snakeHissClips;
    private AudioClip levelCompleteClip;
    private int lastHissIndex = -1;
    private bool isEnabled = true;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
        audioSource.volume = 0.24f;

        hissAudioSource = gameObject.AddComponent<AudioSource>();
        hissAudioSource.playOnAwake = false;
        hissAudioSource.loop = false;
        hissAudioSource.spatialBlend = 0f;
        hissAudioSource.volume = 1f;

        buttonClip = CreateTone("UI button", new[] { 740f }, 0.045f);
        blockedClip = CreateSoftMutedKnock("Blocked snake", 0.11f);
        snakeHissClips = new[]
        {
            CreateHiss("Snake escape 1", 0.21f, 1701u, 0.72f),
            CreateHiss("Snake escape 2", 0.20f, 3407u, 0.72f),
            CreateHiss("Snake escape 3", 0.22f, 5113u, 0.72f)
        };
        levelCompleteClip = CreateTone("Level complete", new[] { 523f, 659f, 784f }, 0.34f);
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
        Play(buttonClip);
    }

    public void PlayBlocked()
    {
        Play(blockedClip);
    }

    public void PlayEscape()
    {
        if (!isEnabled || hissAudioSource == null || snakeHissClips == null || snakeHissClips.Length == 0)
            return;

        int index = Random.Range(0, snakeHissClips.Length);
        if (snakeHissClips.Length > 1 && index == lastHissIndex)
            index = (index + Random.Range(1, snakeHissClips.Length)) % snakeHissClips.Length;
        lastHissIndex = index;

        AudioClip clip = snakeHissClips[index];
        if (clip != null)
        {
            hissAudioSource.pitch = Random.Range(0.96f, 1.04f);
            hissAudioSource.PlayOneShot(clip, 0.88f);
        }
    }

    private static AudioClip CreateSoftMutedKnock(string clipName, float duration)
    {
        const int sampleRate = 44100;
        int sampleCount = Mathf.Max(1, Mathf.RoundToInt(duration * sampleRate));
        float[] samples = new float[sampleCount];

        float primaryPhase = 0f;
        float bodyPhase = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)sampleRate;
            float attack = Mathf.SmoothStep(0f, 1f, t / 0.0045f);
            float tailFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((duration - t) / 0.015f));
            float env = attack * Mathf.Exp(-t * 38f) * tailFade;
            float bodyEnv = attack * Mathf.Exp(-t * 58f) * tailFade;

            float sweep = 1f - Mathf.Exp(-t * 45f);
            float primaryFreq = Mathf.Lerp(155f, 72f, sweep);
            float bodyFreq = Mathf.Lerp(230f, 115f, sweep);
            primaryPhase += 2f * Mathf.PI * primaryFreq / sampleRate;
            bodyPhase += 2f * Mathf.PI * bodyFreq / sampleRate;

            float wave = Mathf.Sin(primaryPhase) * env + 0.28f * Mathf.Sin(bodyPhase) * bodyEnv;
            samples[i] = Mathf.Clamp(wave * 0.42f, -0.95f, 0.95f);
        }

        AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    public void PlayLevelComplete()
    {
        Play(levelCompleteClip);
    }

    void OnDestroy()
    {
        DestroyClip(buttonClip);
        DestroyClip(blockedClip);
        if (snakeHissClips != null)
        {
            for (int i = 0; i < snakeHissClips.Length; i++)
                DestroyClip(snakeHissClips[i]);
        }
        DestroyClip(levelCompleteClip);
    }

    private void Play(AudioClip clip)
    {
        if (isEnabled && audioSource != null && clip != null)
        {
            audioSource.pitch = 1f;
            audioSource.PlayOneShot(clip);
        }
    }

    private static AudioClip CreateTone(string clipName, float[] notes, float duration)
    {
        int sampleCount = Mathf.CeilToInt(SampleRate * duration);
        float[] samples = new float[sampleCount];
        int samplesPerNote = Mathf.Max(1, sampleCount / notes.Length);
        double phase = 0d;

        for (int i = 0; i < sampleCount; i++)
        {
            int noteIndex = Mathf.Min(i / samplesPerNote, notes.Length - 1);
            int noteSample = i - noteIndex * samplesPerNote;
            int noteSampleCount = noteIndex == notes.Length - 1
                ? sampleCount - noteIndex * samplesPerNote
                : samplesPerNote;
            float noteProgress = noteSample / (float)Mathf.Max(1, noteSampleCount);
            float attack = Mathf.Clamp01(noteProgress * 18f);
            float release = Mathf.Clamp01((1f - noteProgress) * 10f);
            float envelope = attack * release;
            float frequency = notes[noteIndex];
            phase += 2d * Mathf.PI * frequency / SampleRate;

            float fundamental = Mathf.Sin((float)phase);
            float harmonic = Mathf.Sin((float)(phase * 2d)) * 0.22f;
            float overtone = Mathf.Sin((float)(phase * 3d)) * 0.08f;
            samples[i] = (fundamental + harmonic + overtone) * envelope * 0.34f;
        }

        AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateRealisticSnakeHiss(string clipName, float duration, uint seed, float toneBias)
    {
        int sampleCount = Mathf.CeilToInt(SampleRate * duration);
        float[] layerABuf = new float[sampleCount];
        float[] layerBBuf = new float[sampleCount];
        float[] samples = new float[sampleCount];
        uint randomState = seed != 0u ? seed : 9387u;

        // Paul Kellet pink-noise state for smooth natural breath density
        float pink0 = 0f, pink1 = 0f, pink2 = 0f;
        // Layer A: dual-stage resonant band-pass filtered noise (4.6 - 6.8 kHz, Q ~ 2.4)
        float a1X1 = 0f, a1X2 = 0f, a1Y1 = 0f, a1Y2 = 0f;
        float a2X1 = 0f, a2X2 = 0f, a2Y1 = 0f, a2Y2 = 0f;
        // Layer B: warm mid-band breath air (2.2 - 3.6 kHz, Q ~ 1.6)
        float b1X1 = 0f, b1X2 = 0f, b1Y1 = 0f, b1Y2 = 0f;

        float sumSqA = 0f;
        float sumSqB = 0f;
        float freqShiftA = toneBias * 260f;
        float freqShiftB = toneBias * 180f;

        for (int i = 0; i < sampleCount; i++)
        {
            randomState ^= randomState << 13;
            randomState ^= randomState >> 17;
            randomState ^= randomState << 5;
            float white = ((randomState >> 8) * (1f / 16777215f)) * 2f - 1f;

            pink0 = 0.99765f * pink0 + white * 0.0990460f;
            pink1 = 0.96300f * pink1 + white * 0.2965164f;
            pink2 = 0.57000f * pink2 + white * 1.0526913f;
            float pink = (pink0 + pink1 + pink2 + white * 0.1848f) * 0.18f;

            float hissSource = white * 0.72f + pink * 0.28f;
            float breathSource = pink * 0.62f + white * 0.38f;

            float t = i / (float)Mathf.Max(1, sampleCount - 1);

            // Layer A sweep across 4.6 - 6.8 kHz (dual-stage Q ~ 2.4 suppresses 9+ kHz digital fizz)
            float centerHzA = t < 0.28f
                ? Mathf.Lerp(4750f, 6700f, Mathf.SmoothStep(0f, 1f, t / 0.28f))
                : Mathf.Lerp(6700f, 4650f, (t - 0.28f) / 0.72f);
            centerHzA = Mathf.Clamp(centerHzA + freqShiftA, 4600f, 6800f);

            float stageA1 = StepBiquadBandPass(hissSource, centerHzA, 2.4f, ref a1X1, ref a1X2, ref a1Y1, ref a1Y2);
            float stageA2 = StepBiquadBandPass(stageA1, centerHzA * 0.97f, 2.4f, ref a2X1, ref a2X2, ref a2Y1, ref a2Y2);

            // Layer B warm 2.2 - 3.6 kHz breath-throat layer for clear mobile speaker presence
            float centerHzB = Mathf.Clamp(
                Mathf.Lerp(2350f, 3450f, Mathf.SmoothStep(0f, 1f, t * 0.85f)) + freqShiftB,
                2200f, 3600f);
            float layerB = StepBiquadBandPass(breathSource, centerHzB, 1.6f, ref b1X1, ref b1X2, ref b1Y1, ref b1Y2);

            layerABuf[i] = stageA2;
            layerBBuf[i] = layerB;
            sumSqA += stageA2 * stageA2;
            sumSqB += layerB * layerB;
        }

        float rmsA = Mathf.Sqrt(sumSqA / Mathf.Max(1, sampleCount));
        float rmsB = Mathf.Sqrt(sumSqB / Mathf.Max(1, sampleCount));
        float normA = rmsA > 1e-5f ? 1f / rmsA : 1f;
        float normB = rmsB > 1e-5f ? 1f / rmsB : 1f;

        const float attackSec = 0.014f;
        const float sustainEndSec = 0.099f; // 14ms attack + 85ms sustain
        float fadeSec = Mathf.Max(0.145f, duration - sustainEndSec); // ~161..221ms around 175ms taper
        float maxAbs = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float sec = i / (float)SampleRate;
            float env;
            if (sec < attackSec)
            {
                env = Mathf.SmoothStep(0f, 1f, sec / attackSec);
            }
            else if (sec < sustainEndSec)
            {
                float sU = (sec - attackSec) / (sustainEndSec - attackSec);
                env = Mathf.Lerp(1f, 0.90f, sU);
            }
            else
            {
                float tailU = Mathf.Clamp01((sec - sustainEndSec) / fadeSec);
                env = 0.90f * Mathf.Pow(1f - tailU, 1.6f) * Mathf.SmoothStep(1f, 0f, Mathf.Pow(tailU, 2.4f));
            }

            // 26 Hz gentle breath flutter (~12% depth)
            float flutter = 1f - 0.12f * (0.5f - 0.5f * Mathf.Cos(sec * Mathf.PI * 2f * 26f));

            float aSample = layerABuf[i] * normA * 0.65f;
            float bSample = layerBBuf[i] * normB * 0.35f;
            float mixed = (aSample + bSample) * env * flutter;
            samples[i] = mixed;

            float absVal = Mathf.Abs(mixed);
            if (absVal > maxAbs)
                maxAbs = absVal;
        }

        // Peak-normalize cleanly to 0.88f with 2ms zero-click fades
        float peakGain = maxAbs > 1e-5f ? 0.88f / maxAbs : 1f;
        int edgeSamples = Mathf.Min(sampleCount / 4, Mathf.RoundToInt(SampleRate * 0.002f));
        for (int i = 0; i < sampleCount; i++)
            samples[i] *= peakGain;

        for (int i = 0; i < edgeSamples; i++)
        {
            float w = i / (float)Mathf.Max(1, edgeSamples);
            samples[i] *= w;
            samples[sampleCount - 1 - i] *= w;
        }

        AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static float StepBiquadBandPass(
        float input,
        float centerHz,
        float q,
        ref float x1,
        ref float x2,
        ref float y1,
        ref float y2)
    {
        float omega = 2f * Mathf.PI * Mathf.Clamp(centerHz, 400f, SampleRate * 0.42f) / SampleRate;
        float sinW = Mathf.Sin(omega);
        float cosW = Mathf.Cos(omega);
        float alpha = sinW / (2f * Mathf.Max(0.4f, q));
        float a0Inv = 1f / (1f + alpha);

        float b0 = alpha * a0Inv;
        float b2 = -alpha * a0Inv;
        float a1 = (-2f * cosW) * a0Inv;
        float a2 = (1f - alpha) * a0Inv;

        float y0 = b0 * input + b2 * x2 - a1 * y1 - a2 * y2;
        x2 = x1;
        x1 = input;
        y2 = y1;
        y1 = y0;
        return y0;
    }

    private static AudioClip CreateHiss(string clipName, float duration, uint seed, float intensity)
    {
        int sampleCount = Mathf.CeilToInt(SampleRate * duration);
        float[] samples = new float[sampleCount];
        uint randomState = seed;
        float lowPassBody = 0f;
        float lowPassMid = 0f;
        float lowPassAir = 0f;
        float slowRoughness = 0f;

        float rateScale = 22050f / SampleRate;
        float bodyAlpha = 0.07f * rateScale;
        float midAlpha = 0.38f * rateScale;
        float airAlpha = 0.76f * rateScale;
        float roughAlpha = 0.012f * rateScale;

        for (int i = 0; i < sampleCount; i++)
        {
            randomState ^= randomState << 13;
            randomState ^= randomState >> 17;
            randomState ^= randomState << 5;
            float noise = ((randomState >> 8) * (1f / 16777215f)) * 2f - 1f;

            lowPassBody += (noise - lowPassBody) * bodyAlpha;
            lowPassMid += (noise - lowPassMid) * midAlpha;
            lowPassAir += (noise - lowPassAir) * airAlpha;
            slowRoughness += (noise - slowRoughness) * roughAlpha;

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
