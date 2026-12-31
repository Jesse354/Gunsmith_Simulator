using UnityEngine;

public class PlaceholderAudio : MonoBehaviour
{
    public static PlaceholderAudio Instance { get; private set; }
    public static bool Muted { get; private set; }

    private AudioSource source;
    private AudioClip shotClip;
    private AudioClip dryFireClip;
    private AudioClip reloadClip;
    private AudioClip hitConfirmClip;
    private AudioClip killConfirmClip;
    private AudioClip zombieHitClip;
    private AudioClip zombieDieClip;
    private AudioClip uiClickClip;
    private AudioClip cashRegisterClip;
    private AudioClip nightHornClip;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        source = gameObject.GetComponent<AudioSource>();
        if (source == null) source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = RunRules.PlaceholderSfxVolume;
        BuildClips();
    }

    public static void Ensure()
    {
        if (Instance != null) return;
        GameObject go = GameObject.Find("PlaceholderAudio");
        if (go == null) go = new GameObject("PlaceholderAudio");
        if (go.GetComponent<PlaceholderAudio>() == null)
            go.AddComponent<PlaceholderAudio>();
    }

    public static void SetMuted(bool muted)
    {
        Muted = muted;
        if (Instance != null && Instance.source != null)
            Instance.source.mute = muted;
    }

    public static void ToggleMute()
    {
        SetMuted(!Muted);
    }

    public static void PlayShot() { Play(Instance != null ? Instance.shotClip : null); }
    public static void PlayDryFire() { Play(Instance != null ? Instance.dryFireClip : null); }
    public static void PlayReload() { Play(Instance != null ? Instance.reloadClip : null); }
    public static void PlayHitConfirm(bool killed)
    {
        if (Instance == null) return;
        Play(killed ? Instance.killConfirmClip : Instance.hitConfirmClip);
    }
    public static void PlayZombieHit() { Play(Instance != null ? Instance.zombieHitClip : null); }
    public static void PlayZombieDie() { Play(Instance != null ? Instance.zombieDieClip : null); }
    public static void PlayUiClick() { Play(Instance != null ? Instance.uiClickClip : null); }
    public static void PlayCashRegister() { Play(Instance != null ? Instance.cashRegisterClip : null); }
    public static void PlayNightHorn() { Play(Instance != null ? Instance.nightHornClip : null); }

    private static void Play(AudioClip clip)
    {
        if (Muted || clip == null) return;
        Ensure();
        if (Instance == null || Instance.source == null) return;
        Instance.source.PlayOneShot(clip, RunRules.PlaceholderSfxVolume);
    }

    private void BuildClips()
    {
        shotClip = BuildShot();
        dryFireClip = BuildClick(0.045f, 1800f, 0.55f);
        reloadClip = BuildReload();
        hitConfirmClip = BuildToneTick(0.07f, 1400f, 0.55f);
        killConfirmClip = BuildKillConfirm();
        zombieHitClip = BuildNoiseBurst(0.09f, 0.45f, 0.35f);
        zombieDieClip = BuildGrowl(0.42f);
        uiClickClip = BuildClick(0.035f, 2100f, 0.4f);
        cashRegisterClip = BuildChime();
        nightHornClip = BuildHorn(0.9f);
    }

    private static AudioClip BuildShot()
    {
        int rate = 22050;
        int samples = Mathf.RoundToInt(rate * 0.16f);
        float[] data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)rate;
            float env = Mathf.Exp(-t * 28f);
            float noise = (HashNoise(i) * 2f - 1f) * env;
            float punch = Mathf.Sin(2f * Mathf.PI * 90f * t) * Mathf.Exp(-t * 18f);
            data[i] = Mathf.Clamp(noise * 0.72f + punch * 0.55f, -1f, 1f);
        }
        return MakeClip("PlaceholderShot", data, rate);
    }

    private static AudioClip BuildClick(float seconds, float freq, float amp)
    {
        int rate = 22050;
        int samples = Mathf.Max(8, Mathf.RoundToInt(rate * seconds));
        float[] data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)rate;
            float env = Mathf.Exp(-t * 70f);
            data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * amp;
        }
        return MakeClip("PlaceholderClick", data, rate);
    }

    private static AudioClip BuildReload()
    {
        int rate = 22050;
        int samples = Mathf.RoundToInt(rate * 0.28f);
        float[] data = new float[samples];
        AddClick(data, rate, 0.02f, 1400f, 0.55f);
        AddClick(data, rate, 0.14f, 980f, 0.62f);
        return MakeClip("PlaceholderReload", data, rate);
    }

    private static AudioClip BuildToneTick(float seconds, float freq, float amp)
    {
        int rate = 22050;
        int samples = Mathf.Max(8, Mathf.RoundToInt(rate * seconds));
        float[] data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)rate;
            float env = Mathf.Exp(-t * 42f);
            data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * amp;
        }
        return MakeClip("PlaceholderTick", data, rate);
    }

    private static AudioClip BuildKillConfirm()
    {
        int rate = 22050;
        int samples = Mathf.RoundToInt(rate * 0.16f);
        float[] data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)rate;
            float env = Mathf.Exp(-t * 18f);
            float a = Mathf.Sin(2f * Mathf.PI * 1760f * t);
            float b = Mathf.Sin(2f * Mathf.PI * 2340f * t);
            data[i] = Mathf.Clamp((a * 0.62f + b * 0.38f) * env, -1f, 1f);
        }
        return MakeClip("PlaceholderKillTick", data, rate);
    }

    private static AudioClip BuildNoiseBurst(float seconds, float amp, float lowpass)
    {
        int rate = 22050;
        int samples = Mathf.Max(8, Mathf.RoundToInt(rate * seconds));
        float[] data = new float[samples];
        float prev = 0f;
        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)rate;
            float env = Mathf.Exp(-t * 22f);
            float n = HashNoise(i + 91) * 2f - 1f;
            prev = prev + (n - prev) * lowpass;
            data[i] = prev * env * amp;
        }
        return MakeClip("PlaceholderNoise", data, rate);
    }

    private static AudioClip BuildGrowl(float seconds)
    {
        int rate = 22050;
        int samples = Mathf.RoundToInt(rate * seconds);
        float[] data = new float[samples];
        float prev = 0f;
        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)rate;
            float env = Mathf.Clamp01(t * 8f) * Mathf.Exp(-t * 4.2f);
            float n = HashNoise(i + 17) * 2f - 1f;
            prev = prev + (n - prev) * 0.08f;
            float tone = Mathf.Sin(2f * Mathf.PI * (70f + 18f * Mathf.Sin(t * 9f)) * t);
            data[i] = Mathf.Clamp((prev * 0.7f + tone * 0.35f) * env, -1f, 1f);
        }
        return MakeClip("PlaceholderGrowl", data, rate);
    }

    private static AudioClip BuildChime()
    {
        int rate = 22050;
        int samples = Mathf.RoundToInt(rate * 0.32f);
        float[] data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)rate;
            float env = Mathf.Exp(-t * 7f);
            float a = Mathf.Sin(2f * Mathf.PI * 880f * t);
            float b = Mathf.Sin(2f * Mathf.PI * 1320f * t);
            data[i] = (a * 0.45f + b * 0.28f) * env;
        }
        return MakeClip("PlaceholderChime", data, rate);
    }

    private static AudioClip BuildHorn(float seconds)
    {
        int rate = 22050;
        int samples = Mathf.RoundToInt(rate * seconds);
        float[] data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)rate;
            float attack = Mathf.Clamp01(t / 0.06f);
            float release = Mathf.Clamp01((seconds - t) / 0.18f);
            float env = attack * release;
            float a = Mathf.Sin(2f * Mathf.PI * 146f * t);
            float b = Mathf.Sin(2f * Mathf.PI * 196f * t);
            data[i] = (a * 0.5f + b * 0.32f) * env * 0.7f;
        }
        return MakeClip("PlaceholderHorn", data, rate);
    }

    private static void AddClick(float[] data, int rate, float atSeconds, float freq, float amp)
    {
        int start = Mathf.RoundToInt(atSeconds * rate);
        int len = Mathf.RoundToInt(0.05f * rate);
        for (int i = 0; i < len; i++)
        {
            int idx = start + i;
            if (idx < 0 || idx >= data.Length) continue;
            float t = i / (float)rate;
            data[idx] += Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-t * 70f) * amp;
        }
    }

    private static AudioClip MakeClip(string name, float[] data, int rate)
    {
        AudioClip clip = AudioClip.Create(name, data.Length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static float HashNoise(int i)
    {
        unchecked
        {
            uint x = (uint)(i * 747796405 + 2891336453);
            x = ((x >> ((int)(x >> 28) + 4)) ^ x) * 277803737u;
            x = (x >> 22) ^ x;
            return (x & 0xFFFFFF) / 16777215f;
        }
    }
}
