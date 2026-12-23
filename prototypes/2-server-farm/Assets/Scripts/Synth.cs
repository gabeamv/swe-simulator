using UnityEngine;

/// <summary>Makes every sound in the game from arithmetic, so there are no audio files.</summary>
public static class Synth
{
    const int Rate = 44100;
    const float Tau = Mathf.PI * 2f;

    static AudioClip Clip(string name, float[] data)
    {
        var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    /// <summary>Crossfades the end of a noise buffer into its start so that it loops without a click.</summary>
    static float[] MakeLoop(float[] d, int overlap)
    {
        var o = new float[d.Length - overlap];
        System.Array.Copy(d, o, o.Length);
        for (int i = 0; i < overlap; i++)
        {
            float t = (float)i / overlap;
            o[i] = d[i] * Mathf.Sqrt(t) + d[o.Length + i] * Mathf.Sqrt(1f - t);
        }
        return o;
    }

    static float[] FilteredNoise(float seconds, float low, float high, int seed)
    {
        var random = new System.Random(seed);
        var d = new float[(int)(seconds * Rate)];
        float a = 0f, b = 0f;
        float ka = 1f - Mathf.Exp(-Tau * high / Rate), kb = 1f - Mathf.Exp(-Tau * low / Rate);
        for (int i = 0; i < d.Length; i++)
        {
            float n = (float)random.NextDouble() * 2f - 1f;
            a += (n - a) * ka;
            b += (a - b) * kb;
            d[i] = a - b;
        }
        return d;
    }

    static void Normalise(float[] d, float peak)
    {
        float m = 1e-5f;
        foreach (float v in d) m = Mathf.Max(m, Mathf.Abs(v));
        for (int i = 0; i < d.Length; i++) d[i] *= peak / m;
    }

    /// <summary>A slow diesel: separate thumps from each cylinder with a rattle on top. One second, loops exactly.</summary>
    public static AudioClip Engine(string name, float brightness, int seed)
    {
        var d = new float[Rate];
        var noise = FilteredNoise(1f, 500f, 2600f, seed);
        const int beats = 28;                        // cylinder firings per second at pitch 1
        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / Rate;
            float phase = t * beats;
            int cylinder = (int)phase % 4;
            float p = phase % 1f;
            float strength = cylinder == 0 ? 1f : cylinder == 2 ? 0.88f : 0.78f;   // uneven, like a real one
            float thump = Mathf.Sin(Tau * 2f * p) * Mathf.Exp(-p * 3.2f) * strength;
            float body = Mathf.Sin(Tau * beats * t) * 0.35f + Mathf.Sin(Tau * beats * 2f * t + 0.7f) * 0.22f
                       + Mathf.Sin(Tau * beats * 0.5f * t) * 0.3f + Mathf.Sin(Tau * beats * 5f * t) * 0.10f * brightness;
            float rattle = noise[i] * Mathf.Exp(-p * 7f) * (0.5f + 1.6f * brightness) * strength;
            d[i] = (float)System.Math.Tanh((thump * 0.9f + body + rattle) * (0.9f + brightness));
        }
        Normalise(d, 0.8f);
        return Clip(name, d);
    }

    public static AudioClip NoiseLoop(string name, float seconds, float low, float high, float flutter, int seed)
    {
        var d = FilteredNoise(seconds + 0.5f, low, high, seed);
        d = MakeLoop(d, Rate / 2);
        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / d.Length;
            d[i] *= 1f - flutter * (0.5f + 0.5f * Mathf.Sin(Tau * 3f * t) * Mathf.Sin(Tau * 7f * t + 1f));
        }
        Normalise(d, 0.7f);
        return Clip(name, d);
    }

    /// <summary>The hum of many small fans.</summary>
    public static AudioClip ServerHum()
    {
        var d = new float[Rate * 2];
        var air = FilteredNoise(2f, 400f, 1800f, 5);
        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / Rate;
            d[i] = Mathf.Sin(Tau * 120f * t) * 0.4f + Mathf.Sin(Tau * 240f * t) * 0.25f + Mathf.Sin(Tau * 361f * t) * 0.18f
                 + Mathf.Sin(Tau * 358.5f * t) * 0.18f + Mathf.Sin(Tau * 720f * t) * 0.05f + air[i] * 0.5f;
        }
        Normalise(d, 0.6f);
        return Clip("Server hum", d);
    }

    /// <summary>Ten seconds of evening: a few birds, answered from further off, and crickets.</summary>
    public static AudioClip Evening()
    {
        var random = new System.Random(12);
        var d = new float[Rate * 14];
        for (int bird = 0; bird < 9; bird++)
        {
            float start = 0.4f + (float)random.NextDouble() * 12f;
            float baseHz = 2100f + (float)random.NextDouble() * 1900f, loud = 0.25f + (float)random.NextDouble() * 0.75f;
            int notes = 2 + random.Next(4);
            float phase = 0f;
            for (int n = 0; n < notes; n++)
            {
                float len = 0.07f + (float)random.NextDouble() * 0.11f, bend = ((float)random.NextDouble() - 0.4f) * 1200f;
                int s0 = (int)((start + n * 0.19f) * Rate), count = (int)(len * Rate);
                for (int i = 0; i < count && s0 + i < d.Length; i++)
                {
                    float t = (float)i / count;
                    phase += (baseHz + bend * t + Mathf.Sin(t * 40f) * 90f) / Rate;
                    d[s0 + i] += Mathf.Sin(Tau * phase) * Mathf.Sin(Mathf.PI * t) * loud * 0.5f;
                }
            }
        }
        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / Rate;
            float chirp = Mathf.Max(0f, Mathf.Sin(Tau * 28f * t)) * Mathf.Clamp01(Mathf.Sin(Tau * t * 10f / 14f) * 3f);
            d[i] += Mathf.Sin(Tau * 4300f * t) * chirp * 0.035f;
        }
        Normalise(d, 0.6f);
        return Clip("Evening", d);
    }

    /// <summary>Struck metal: a handful of off-key partials that die away.</summary>
    public static AudioClip Metal(string name, float hz, float seconds, float noiseAmount)
    {
        var d = new float[(int)(seconds * Rate)];
        var n = FilteredNoise(seconds, 300f, 5000f, (int)hz);
        float[] ratio = { 1f, 1.51f, 2.32f, 3.17f, 4.79f };
        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / Rate, v = 0f;
            for (int k = 0; k < ratio.Length; k++) v += Mathf.Sin(Tau * hz * ratio[k] * t) * Mathf.Exp(-t * (4f + k * 5f) / seconds) / (k + 1);
            d[i] = v + n[i] * noiseAmount * Mathf.Exp(-t * 22f);
        }
        Normalise(d, 0.8f);
        return Clip(name, d);
    }

    public static AudioClip Sweep(string name, float fromHz, float toHz, float seconds, float noiseAmount)
    {
        var d = new float[(int)(seconds * Rate)];
        var n = FilteredNoise(seconds, 200f, 1400f, 77);
        float phase = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / d.Length;
            phase += Mathf.Lerp(fromHz, toHz, t) / Rate;
            float envelope = Mathf.Clamp01(t * 14f) * Mathf.Clamp01((1f - t) * 5f);
            d[i] = (Mathf.Sin(Tau * phase) + Mathf.Sin(Tau * phase * 2f) * 0.4f + n[i] * noiseAmount) * envelope;
        }
        Normalise(d, 0.6f);
        return Clip(name, d);
    }

    /// <summary>Soft plucked notes, one after another.</summary>
    public static AudioClip Notes(string name, float gap, float decay, params float[] hz)
    {
        var d = new float[(int)((gap * hz.Length + 1.6f / decay * 3f) * Rate)];
        for (int k = 0; k < hz.Length; k++)
        {
            int s0 = (int)(k * gap * Rate);
            for (int i = 0; s0 + i < d.Length; i++)
            {
                float t = (float)i / Rate;
                d[s0 + i] += (Mathf.Sin(Tau * hz[k] * t) + 0.35f * Mathf.Sin(Tau * hz[k] * 2f * t) + 0.12f * Mathf.Sin(Tau * hz[k] * 3f * t))
                           * Mathf.Exp(-t * decay) * Mathf.Clamp01(t * 300f);
            }
        }
        Normalise(d, 0.6f);
        return Clip(name, d);
    }

    public static AudioClip HornLoop()
    {
        var d = new float[Rate];
        for (int i = 0; i < d.Length; i++)
        {
            float t = (float)i / Rate;
            d[i] = (float)System.Math.Tanh((Mathf.Sin(Tau * 330f * t) + Mathf.Sin(Tau * 415f * t)) * 1.8f);
        }
        Normalise(d, 0.5f);
        return Clip("Horn", d);
    }
}
