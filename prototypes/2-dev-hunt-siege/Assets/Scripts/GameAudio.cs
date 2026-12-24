using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Every sound in the game, made with maths when the game starts (there are no audio files).
/// Each "Make" call fills a clip sample by sample: noise for clicks, sine waves for tones.
/// </summary>
public class GameAudio : MonoBehaviour
{
    [Range(0, 1)] public float effectsVolume = 0.8f;
    [Range(0, 1)] public float musicVolume = 0.16f;
    [Range(0, 1)] public float gardenVolume = 0.22f;
    public AudioSource coffeeSpeaker, radioSpeaker, windowSpeaker, computerSpeaker;

    [NonSerialized] public bool mechanical;
    public bool MusicOn { get; private set; } = true;

    const int Rate = 44100;
    AudioSource[] speakers;
    int nextSpeaker;
    AudioClip[] softKeys, clackKeys, steps;
    AudioClip space, tick, chime, wrong, right, fix, alert, ship, cash, denied, roll, sip, mug, star;
    System.Random rng = new System.Random(7);
    int lastKey = -1;

    void Awake()
    {
        // Pitch belongs to a speaker, not a clip, so a small pool lets sounds overlap without bending each other.
        speakers = new AudioSource[10];
        for (int i = 0; i < speakers.Length; i++) speakers[i] = gameObject.AddComponent<AudioSource>();

        softKeys = new AudioClip[7];
        clackKeys = new AudioClip[7];
        for (int i = 0; i < 7; i++)
        {
            softKeys[i] = MakeKey("key soft " + i, 0.075f, 180 + i * 16, 0.10f, 0.42f);
            clackKeys[i] = MakeKey("key clack " + i, 0.11f, 320 + i * 27, 0.34f, 0.62f);
        }
        space = MakeKey("space bar", 0.13f, 120, 0.14f, 0.6f);
        steps = new AudioClip[4];
        for (int i = 0; i < 4; i++) steps[i] = MakeStep(i);

        tick = Tone("tick", 0.09f, 0.16f, 55, 1250);
        chime = Tone("line done", 0.32f, 0.17f, 13, 784, 1568);
        right = Tone("pass", 0.28f, 0.2f, 12, 660, 1320);
        wrong = Tone("fail", 0.34f, 0.26f, 10, 196, 207);
        alert = Notes("bug alert", 0.1f, 0.2f, 988, 740);
        fix = Notes("bug fixed", 0.07f, 0.2f, 660, 880, 1175);
        ship = Notes("ship", 0.1f, 0.22f, 523, 659, 784, 1047);
        cash = Notes("purchase", 0.08f, 0.22f, 784, 1175, 1568);
        denied = Tone("denied", 0.18f, 0.2f, 16, 165);
        star = Tone("star", 0.5f, 0.2f, 8, 880, 1760, 2640);
        roll = Noise("chair", 0.7f, t => Mathf.Sin(Mathf.PI * t) * 0.14f, 0.06f);
        sip = Noise("sip", 0.55f, t => Mathf.Sin(Mathf.PI * t) * 0.12f * (0.6f + 0.4f * Mathf.Sin(t * 90)), 0.45f);
        mug = MakeKey("mug", 0.16f, 900, 0.15f, 0.4f);

        Loop(coffeeSpeaker, MakeBrewing(), 0.5f, false);
        Loop(radioSpeaker, MakeMusic(), musicVolume, true);
        Loop(windowSpeaker, MakeGarden(), gardenVolume, true);
        Loop(computerSpeaker, MakeHum(), 0.12f, true);
    }

    // ---------- things other scripts call ----------

    public void KeyPress(int key)
    {
        AudioClip[] set = mechanical ? clackKeys : softKeys;
        int pick = key % set.Length;
        if (pick == lastKey) pick = (pick + 1) % set.Length;       // never the same sound twice in a row
        lastKey = pick;
        Play(set[pick], UnityEngine.Random.Range(0.75f, 1f), UnityEngine.Random.Range(0.94f, 1.07f));
    }
    public void SpaceBar() => Play(space, 0.9f, UnityEngine.Random.Range(0.95f, 1.05f));
    /// <summary>The chime climbs slowly as the file gets cleaner.</summary>
    public void LineDone(float coverage) => Play(chime, 0.55f, Mathf.Pow(2f, Mathf.Floor(coverage * 7f) * 2f / 12f) * 0.75f);
    public void FileDone() => Play(ship, 0.6f, 0.75f);
    public void BugFixed() => Play(fix, 0.8f, 1f);
    public void BugAlert() => Play(alert, 0.7f, 1f);
    public void Click() => Play(tick, 0.7f, 1f);
    public void ReceiptLine() => Play(tick, 0.8f, 0.7f);
    public void TestResult(bool passed, int index) => Play(passed ? right : wrong, 0.8f, passed ? 1f + index * 0.06f : 1f);
    public void Ship() => Play(ship, 0.9f, 1f);
    public void Purchase() => Play(cash, 0.9f, 1f);
    public void Denied() => Play(denied, 0.8f, 1f);
    public void Star(int index) => Play(star, 0.6f, 0.8f + index * 0.1f);
    public void Footstep() => Play(steps[UnityEngine.Random.Range(0, steps.Length)], 0.55f, UnityEngine.Random.Range(0.92f, 1.08f));
    public void ChairRoll() => Play(roll, 1f, 1f);
    public void Sip() => Play(sip, 1f, 1f);
    public void MugDown() => Play(mug, 0.6f, 0.9f);
    public void StartBrewing() => coffeeSpeaker.Play();
    public void StopBrewing() => StartCoroutine(FadeOut(coffeeSpeaker));

    public void ToggleMusic()
    {
        MusicOn = !MusicOn;
        radioSpeaker.volume = MusicOn ? musicVolume : 0;
        Click();
    }

    IEnumerator FadeOut(AudioSource source)
    {
        float full = source.volume;
        for (float t = 1; t > 0; t -= Time.deltaTime / 0.5f) { source.volume = full * t; yield return null; }
        source.Stop();
        source.volume = full;
    }

    void Play(AudioClip clip, float volume, float pitch)
    {
        AudioSource s = speakers[nextSpeaker];
        nextSpeaker = (nextSpeaker + 1) % speakers.Length;
        s.clip = clip;
        s.pitch = pitch;
        s.volume = volume * effectsVolume;
        s.Play();
    }

    static void Loop(AudioSource source, AudioClip clip, float volume, bool playNow)
    {
        source.clip = clip;
        source.loop = true;
        source.volume = volume;
        if (playNow) source.Play();
    }

    // ---------- making the clips ----------

    float White() => (float)rng.NextDouble() * 2f - 1f;

    AudioClip Make(string name, float[] data)
    {
        AudioClip clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // A key press: a short filtered click, a low thud as it lands, and a quieter click on the way up.
    AudioClip MakeKey(string name, float length, float thud, float brightness, float loudness)
    {
        var data = new float[(int)(length * Rate)];
        float low = 0;
        float upAt = length * 0.55f;
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)Rate;
            float noise = White();
            low += (noise - low) * Mathf.Lerp(0.12f, 0.75f, brightness);
            float down = Mathf.Exp(-t * 240f);
            float up = t > upAt ? Mathf.Exp(-(t - upAt) * 320f) * 0.35f : 0f;
            float body = Mathf.Sin(2 * Mathf.PI * thud * t) * Mathf.Exp(-t * 75f) * 0.55f;
            float ring = Mathf.Sin(2 * Mathf.PI * thud * 7.3f * t) * Mathf.Exp(-t * 110f) * brightness * 0.35f;
            data[i] = (low * (down + up) + body + ring) * loudness * Mathf.Clamp01((length - t) * 200f);
        }
        return Make(name, data);
    }

    AudioClip MakeStep(int index)
    {
        var data = new float[(int)(0.16f * Rate)];
        float low = 0;
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)Rate;
            low += (White() - low) * 0.05f;
            data[i] = (low * 1.6f + Mathf.Sin(2 * Mathf.PI * (72 + index * 6) * t) * 0.35f) * Mathf.Exp(-t * 34f) * Mathf.Clamp01(t * 300f) * 0.7f;
        }
        return Make("step " + index, data);
    }

    AudioClip Tone(string name, float length, float loudness, float decay, params float[] pitches)
    {
        var data = new float[(int)(length * Rate)];
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)Rate, sum = 0;
            for (int p = 0; p < pitches.Length; p++) sum += Mathf.Sin(2 * Mathf.PI * pitches[p] * t) / (1 + p * 1.5f);
            data[i] = sum * loudness * Mathf.Exp(-t * decay) * Mathf.Clamp01(t * 400f) * Mathf.Clamp01((length - t) * 100f);
        }
        return Make(name, data);
    }

    AudioClip Notes(string name, float step, float loudness, params float[] pitches)
    {
        float length = step * pitches.Length + 0.45f;
        var data = new float[(int)(length * Rate)];
        for (int p = 0; p < pitches.Length; p++)
            for (int i = (int)(p * step * Rate); i < data.Length; i++)
            {
                float t = i / (float)Rate - p * step;
                float wave = Mathf.Sin(2 * Mathf.PI * pitches[p] * t) + 0.25f * Mathf.Sin(4 * Mathf.PI * pitches[p] * t);
                data[i] += wave * loudness * Mathf.Exp(-t * 11f) * Mathf.Clamp01(t * 400f) * Mathf.Clamp01((length - i / (float)Rate) * 50f);
            }
        return Make(name, data);
    }

    AudioClip Noise(string name, float length, Func<float, float> loudness, float brightness)
    {
        var data = new float[(int)(length * Rate)];
        float low = 0;
        for (int i = 0; i < data.Length; i++)
        {
            low += (White() - low) * brightness;
            data[i] = low * loudness(i / (float)data.Length) * (1f / Mathf.Sqrt(brightness));
        }
        return Make(name, data);
    }

    // Fades the end of a loop into its start so there is no click where it repeats.
    static float[] Seamless(float[] data, int overlap)
    {
        var result = new float[data.Length - overlap];
        Array.Copy(data, result, result.Length);
        for (int i = 0; i < overlap; i++)
        {
            float k = i / (float)overlap;
            result[i] = data[i] * Mathf.Sqrt(k) + data[result.Length + i] * Mathf.Sqrt(1 - k);
        }
        return result;
    }

    AudioClip MakeBrewing()
    {
        var data = new float[Rate * 3];
        float low = 0, bubble = 0, bubblePitch = 300, bubbleTime = 0;
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)Rate;
            low += (White() - low) * 0.09f;
            bubbleTime += 1f / Rate;
            if (bubbleTime > 0.07f && rng.NextDouble() < 0.0006) { bubbleTime = 0; bubble = 0.2f; bubblePitch = 220 + (float)rng.NextDouble() * 380; }
            bubble *= 0.9994f;
            float pump = Mathf.Sin(2 * Mathf.PI * 50 * t) * 0.10f + Mathf.Sin(2 * Mathf.PI * 100 * t) * 0.06f;
            data[i] = low * 0.55f + pump + Mathf.Sin(2 * Mathf.PI * bubblePitch * bubbleTime * (1 + bubbleTime * 5)) * bubble;
        }
        return Make("brewing", Seamless(data, Rate / 4));
    }

    AudioClip MakeHum()
    {
        var data = new float[Rate * 3];
        float low = 0;
        for (int i = 0; i < data.Length; i++)
        {
            low += (White() - low) * 0.03f;
            data[i] = low * 1.1f + Mathf.Sin(2 * Mathf.PI * 118 * i / Rate) * 0.03f;
        }
        return Make("computer fan", Seamless(data, Rate / 2));
    }

    // A light breeze with a few birds, 20 seconds long.
    AudioClip MakeGarden()
    {
        var data = new float[Rate * 20];
        float low = 0;
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)Rate;
            low += (White() - low) * 0.05f;
            data[i] = low * (0.35f + 0.2f * Mathf.Sin(t * 0.63f) + 0.12f * Mathf.Sin(t * 1.9f));
        }
        for (int song = 0; song < 13; song++)
        {
            float start = 0.6f + (float)rng.NextDouble() * 17.5f, basePitch = 2300 + (float)rng.NextDouble() * 1900, loud = 0.03f + (float)rng.NextDouble() * 0.07f;
            int notes = 2 + rng.Next(5);
            float slide = ((float)rng.NextDouble() - 0.4f) * 900;
            for (int n = 0; n < notes; n++)
            {
                int from = (int)((start + n * 0.13f) * Rate);
                float phase = 0;
                for (int i = 0; i < Rate * 0.085f && from + i < data.Length; i++)
                {
                    float k = i / (Rate * 0.085f);
                    phase += 2 * Mathf.PI * (basePitch + slide * k + 160 * Mathf.Sin(k * 22)) / Rate;
                    data[from + i] += Mathf.Sin(phase) * Mathf.Sin(Mathf.PI * k) * loud;
                }
            }
        }
        return Make("garden", Seamless(data, Rate));
    }

    // A slow four-chord loop on a soft electric piano, for the radio.
    AudioClip MakeMusic()
    {
        const float beat = 60f / 72f;
        float bar = beat * 4;
        int[][] chords = { new[] { 53, 60, 64, 69 }, new[] { 52, 59, 62, 67 }, new[] { 50, 57, 60, 65 }, new[] { 48, 55, 59, 64 } };
        int[] melody = { 76, 72, 74, 69, 71, 67, 72, 74, 69, 72, 65, 69, 67, 71, 64, 67 };
        int total = (int)(bar * 8 * Rate);
        var data = new float[total];
        for (int b = 0; b < 8; b++)
        {
            int[] chord = chords[b % 4];
            for (int n = 0; n < chord.Length; n++)
            {
                AddNote(data, b * bar + n * 0.03f, chord[n], 3.2f, 0.11f);
                AddNote(data, b * bar + beat * 2.5f + n * 0.02f, chord[n], 1.6f, 0.06f);
            }
            AddNote(data, b * bar, chord[0] - 12, 2.8f, 0.16f);
            for (int m = 0; m < 2; m++)
                if (rng.NextDouble() < 0.85) AddNote(data, b * bar + beat * (1 + m * 2) + beat * 0.5f * rng.Next(0, 2), melody[(b * 2 + m) % melody.Length], 1.7f, 0.07f);
        }
        return Make("radio music", data);
    }

    static void AddNote(float[] data, float start, int note, float length, float loudness)
    {
        float pitch = 440f * Mathf.Pow(2f, (note - 69) / 12f);
        int from = (int)(start * Rate), count = (int)(length * Rate);
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)Rate;
            float envelope = Mathf.Exp(-t * 1.7f) * Mathf.Clamp01(t * 90f) * Mathf.Clamp01((length - t) * 6f);
            float bell = Mathf.Sin(2 * Mathf.PI * pitch * 2f * t) * Mathf.Exp(-t * 5f) * 0.9f;
            float tremolo = 1f + 0.12f * Mathf.Sin(2 * Mathf.PI * 4.2f * t);
            data[(from + i) % data.Length] += Mathf.Sin(2 * Mathf.PI * pitch * t + bell) * envelope * loudness * tremolo;   // wraps around, so it loops cleanly
        }
    }

    /// <summary>Used by the automatic test: loudest sample of every generated clip.</summary>
    public string CheckClips(out bool ok)
    {
        ok = true;
        string report = "";
        AudioClip[] all = { softKeys[0], clackKeys[0], space, steps[0], tick, chime, right, wrong, alert, fix, ship, cash, denied, star, roll, sip, mug,
            coffeeSpeaker.clip, radioSpeaker.clip, windowSpeaker.clip, computerSpeaker.clip };
        foreach (AudioClip clip in all)
        {
            var data = new float[clip.samples];
            clip.GetData(data, 0);
            float peak = 0;
            foreach (float f in data) peak = Mathf.Max(peak, Mathf.Abs(f));
            report += clip.name + "=" + peak.ToString("0.00") + " ";
            if (peak < 0.02f || peak > 1f || float.IsNaN(peak)) ok = false;
        }
        return report;
    }
}
