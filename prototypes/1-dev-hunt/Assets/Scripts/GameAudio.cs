using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// Every sound in the game, made with maths when the game starts (there are no audio files).
/// Sounds in the house play from their own 3D speakers, so you can hear where they come from.
/// </summary>
public class GameAudio : MonoBehaviour
{
    [Range(0, 1)] public float effectsVolume = 0.8f;
    [Range(0, 1)] public float rainVolume = 0.20f;
    [Range(0, 1)] public float droneVolume = 0.38f;
    public GameManager game;
    public AudioSource windowSpeaker, computerSpeaker, radioSpeaker, sprinklerSpeaker, vacuumSpeaker, creakSpeaker, sirenSpeaker;

    // Clips that other objects play from their own place in the world.
    [NonSerialized] public AudioClip doorOpen, doorShut, doorBreak, rattle, bolt, glassHit, glassBreak, huh, shout, hurt, grunt, fall, gunmanShot;

    const int Rate = 44100;
    AudioSource[] speakers;
    AudioSource rain, drone, heart;
    int nextSpeaker, lastKey = -1;
    AudioClip[] keys, steps, boots, gravel, creaks;
    AudioClip tick, denied, confirm, lineDone, sent, alert, solved, failed, relay, message, motion, intruder, sting, spotted, powerDown, powerUp;
    AudioClip pickUp, empty, shot, thud, reload, whiz, ouch, roll, thunder;
    readonly System.Random rng = new System.Random(7);

    void Awake()
    {
        speakers = new AudioSource[12];
        for (int i = 0; i < speakers.Length; i++) speakers[i] = gameObject.AddComponent<AudioSource>();
        rain = gameObject.AddComponent<AudioSource>();
        drone = gameObject.AddComponent<AudioSource>();
        heart = gameObject.AddComponent<AudioSource>();

        keys = Set(7, i => Key("key " + i, 0.075f, 180 + i * 16, 0.12f, 0.42f));
        steps = Set(4, i => Step("own step " + i, 72 + i * 6, 0.05f, 34f, 0.7f));
        boots = Set(5, i => Step("boot " + i, 56 + i * 5, 0.10f, 22f, 1f));
        gravel = Set(4, i => Noise("gravel " + i, 0.17f, t => Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.4f)) * 0.5f * (0.5f + 0.5f * Mathf.Abs(Mathf.Sin(t * (50 + i * 9)))), 0.32f));
        creaks = Set(4, i => MakeCreak(i));

        tick = Tone("tick", 0.09f, 0.15f, 55, 1250);
        denied = Tone("denied", 0.2f, 0.22f, 14, 146, 155);
        confirm = Notes("machine on", 0.05f, 0.16f, 440, 660);
        lineDone = Tone("line done", 0.3f, 0.14f, 13, 523, 1046);
        sent = Notes("part sent", 0.12f, 0.2f, 392, 494, 587, 784);
        alert = Notes("alert", 0.13f, 0.24f, 830, 622, 830, 622);
        solved = Notes("solved", 0.08f, 0.18f, 523, 659, 784);
        failed = Notes("failed", 0.18f, 0.26f, 233, 185, 139);
        relay = Tone("relay", 0.18f, 0.18f, 18, 520, 1040);
        message = Notes("message", 0.09f, 0.15f, 587, 880);
        motion = Notes("motion", 0.1f, 0.2f, 1175, 1175);
        intruder = Notes("intruder", 0.16f, 0.26f, 466, 440, 466, 440, 466);
        sting = MakeSting("wave", 2.6f, 55, 58.3f, 82.4f, 0.32f);
        spotted = MakeSting("spotted", 1.3f, 196, 207.7f, 293.7f, 0.42f);
        powerDown = Slide("power down", 1.1f, 190, 34, 0.35f);
        powerUp = Slide("power up", 0.8f, 40, 120, 0.3f);

        pickUp = Key("pick up", 0.2f, 700, 0.5f, 0.45f);
        empty = Key("empty click", 0.09f, 900, 0.8f, 0.5f);
        shot = MakeShot("pistol", 1.3f, 0.6f, 95);
        gunmanShot = MakeShot("gunman pistol", 1.1f, 0.42f, 80);
        thud = Step("bullet thud", 90, 0.12f, 26f, 1f);
        reload = MakeReload();
        whiz = Noise("whiz", 0.22f, t => Mathf.Pow(1 - t, 2.5f) * Mathf.Clamp01(t * 30) * 0.4f, 0.8f);
        ouch = Voice("hurt player", 0.35f, 170, 110, 620, 1150, 0.35f, 0.4f);
        roll = Noise("chair", 0.6f, t => Mathf.Sin(Mathf.PI * t) * 0.14f, 0.06f);
        thunder = MakeThunder();

        doorOpen = Mix("door open", 0.9f, Step("a", 80, 0.2f, 18f, 0.6f), MakeCreak(9));
        doorShut = Step("door shut", 62, 0.16f, 13f, 1f);
        doorBreak = Mix("door gives way", 1.1f, Step("b", 48, 0.3f, 8f, 1f), Noise("c", 0.5f, t => Mathf.Pow(1 - t, 3) * 0.7f, 0.4f));
        rattle = MakeRattle();
        bolt = Mix("bolt", 0.7f, Key("d", 0.3f, 210, 0.9f, 0.9f), Noise("e", 0.55f, t => Mathf.Pow(1 - t, 1.5f) * 0.4f * (Mathf.Sin(t * 420) > 0 ? 1 : 0.2f), 0.9f));
        glassHit = MakeGlass("glass hit", 0.35f, 6, 0.4f);
        glassBreak = MakeGlass("glass breaks", 1.4f, 42, 0.7f);
        huh = Voice("huh", 0.38f, 105, 150, 560, 1050, 0.12f, 0.5f);
        shout = Voice("shout", 0.5f, 190, 130, 720, 1250, 0.3f, 0.75f);
        hurt = Voice("hurt", 0.45f, 180, 95, 640, 1100, 0.3f, 0.65f);
        grunt = Voice("grunt", 0.4f, 125, 85, 480, 900, 0.3f, 0.6f);
        fall = Mix("falls", 1.2f, Voice("f", 0.5f, 130, 60, 500, 950, 0.45f, 0.5f), Delay(Step("g", 44, 0.12f, 9f, 1f), 0.38f));

        Loop(rain, MakeRain(), rainVolume, true);
        Loop(windowSpeaker, rain.clip, 0.35f, true);
        Loop(computerSpeaker, MakeHum(), 0.12f, true);
        Loop(drone, MakeDrone(), 0, true);
        Loop(heart, MakeHeart(), 0, true);
        Loop(radioSpeaker, MakeRadio(), 0.9f, false);
        Loop(sprinklerSpeaker, MakeSprinkler(), 0.6f, false);
        Loop(vacuumSpeaker, MakeMotor(), 0.45f, false);
        Loop(sirenSpeaker, MakeSiren(), 0, false);
    }

    void Update()
    {
        float danger = game.night.Danger, dt = Time.unscaledDeltaTime;
        bool playing = game.Now == GameManager.Phase.Playing;
        drone.volume = Mathf.MoveTowards(drone.volume, (playing ? 0.12f + 0.88f * danger : 0.12f) * droneVolume, dt * 0.2f);
        drone.pitch = 1 + danger * 0.12f;
        float hurtLevel = playing ? 1 - game.player.Health / (float)game.player.startingHealth : 0;
        heart.volume = Mathf.MoveTowards(heart.volume, playing ? Mathf.Clamp01(Mathf.Max(hurtLevel, (danger - 0.55f) * 1.4f)) * 0.55f : 0, dt * 0.5f);
        heart.pitch = 1 + danger * 0.45f;
        if (sirenSpeaker.isPlaying) sirenSpeaker.volume = Mathf.MoveTowards(sirenSpeaker.volume, 0.34f, dt * 0.03f);
    }

    // ---------- things other scripts call ----------

    public void KeyPress(int key)
    {
        int pick = key % keys.Length;
        if (pick == lastKey) pick = (pick + 1) % keys.Length;       // never the same sound twice in a row
        lastKey = pick;
        Play(keys[pick], Random.Range(0.75f, 1f), Random.Range(0.94f, 1.07f));
    }
    public void Click() => Play(tick, 0.7f, 1f);
    public void Denied() => Play(denied, 0.8f, 1f);
    public void Confirm() => Play(confirm, 0.8f, 1f);
    public void LineDone(float progress) => Play(lineDone, 0.6f, 0.75f + Mathf.Floor(progress * 6) / 12f);
    public void PartSent() => Play(sent, 0.9f, 1f);
    public void TaskAlert() => Play(alert, 0.8f, 1f);
    public void TaskSolved() => Play(solved, 0.9f, 1f);
    public void TaskFailed() => Play(failed, 0.9f, 1f);
    public void RelayOk(int step) => Play(relay, 0.8f, 0.8f + step * 0.08f);
    public void Message() => Play(message, 0.8f, 1f);
    public void MotionAlert() => Play(motion, 0.6f, 1f);
    public void IntruderAlert() => Play(intruder, 0.7f, 1f);
    public void WaveSting() => Play(sting, 1f, 1f);
    public void Spotted() => Play(spotted, 0.8f, 1f);
    public void Power(bool on) => Play(on ? powerUp : powerDown, 0.9f, 1f);
    public void PickUp() => Play(pickUp, 0.9f, 1f);
    public void EmptyClick() => Play(empty, 1f, 1f);
    public void PlayerShot() => Play(shot, 1f, Random.Range(0.96f, 1.04f));
    public void BulletThud() => Play(thud, 0.8f, 1.2f);
    public void BulletWhiz() => Play(whiz, 0.8f, Random.Range(0.9f, 1.2f));
    public void Reload() => Play(reload, 0.9f, 1f);
    public void PlayerHurt() => Play(ouch, 1f, Random.Range(0.95f, 1.05f));
    public void ChairRoll() => Play(roll, 1f, 1f);
    public void Footstep(float volume) => Play(steps[Random.Range(0, steps.Length)], volume, Random.Range(0.92f, 1.08f));
    public void Thunder(float volume) => Play(thunder, volume, Random.Range(0.8f, 1.05f));
    public AudioClip RandomBootStep() => boots[Random.Range(0, boots.Length)];
    public AudioClip RandomGravelStep() => gravel[Random.Range(0, gravel.Length)];

    public void Creak(Vector3 where)
    {
        creakSpeaker.transform.position = where;
        creakSpeaker.pitch = Random.Range(0.7f, 1.1f);
        creakSpeaker.PlayOneShot(creaks[Random.Range(0, creaks.Length)], 0.5f);
    }

    public void StartSirens() { if (!sirenSpeaker.isPlaying) sirenSpeaker.Play(); }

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
    static float Sin(float cycles) => Mathf.Sin(2 * Mathf.PI * cycles);

    static AudioClip[] Set(int count, Func<int, AudioClip> make)
    {
        var set = new AudioClip[count];
        for (int i = 0; i < count; i++) set[i] = make(i);
        return set;
    }

    // Every clip goes through a soft limiter, so nothing can be painfully loud.
    static AudioClip Make(string name, float[] data)
    {
        for (int i = 0; i < data.Length; i++) data[i] = (float)Math.Tanh(data[i]) * 0.95f;
        AudioClip clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static float[] Buffer(float seconds) => new float[(int)(seconds * Rate)];

    // A key press: a short filtered click, a low thud as it lands, and a quieter click on the way up.
    AudioClip Key(string name, float length, float pitch, float brightness, float loudness)
    {
        var data = Buffer(length);
        float low = 0, upAt = length * 0.55f;
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)Rate;
            low += (White() - low) * Mathf.Lerp(0.12f, 0.75f, brightness);
            float down = Mathf.Exp(-t * 240f), up = t > upAt ? Mathf.Exp(-(t - upAt) * 320f) * 0.35f : 0f;
            float body = Sin(pitch * t) * Mathf.Exp(-t * 75f) * 0.55f, ring = Sin(pitch * 7.3f * t) * Mathf.Exp(-t * 110f) * brightness * 0.35f;
            data[i] = (low * (down + up) + body + ring) * loudness * Mathf.Clamp01((length - t) * 200f);
        }
        return Make(name, data);
    }

    AudioClip Step(string name, float pitch, float brightness, float decay, float loudness)
    {
        var data = Buffer(Mathf.Min(1f, 6f / decay));
        float low = 0;
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)Rate;
            low += (White() - low) * brightness;
            data[i] = (low * 1.6f + Sin(pitch * t) * 0.45f) * Mathf.Exp(-t * decay) * Mathf.Clamp01(t * 300f) * loudness;
        }
        return Make(name, data);
    }

    AudioClip Tone(string name, float length, float loudness, float decay, params float[] pitches)
    {
        var data = Buffer(length);
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)Rate, sum = 0;
            for (int p = 0; p < pitches.Length; p++) sum += Sin(pitches[p] * t) / (1 + p * 1.5f);
            data[i] = sum * loudness * Mathf.Exp(-t * decay) * Mathf.Clamp01(t * 400f) * Mathf.Clamp01((length - t) * 100f);
        }
        return Make(name, data);
    }

    AudioClip Notes(string name, float step, float loudness, params float[] pitches)
    {
        float length = step * pitches.Length + 0.4f;
        var data = Buffer(length);
        for (int p = 0; p < pitches.Length; p++)
            for (int i = (int)(p * step * Rate); i < data.Length; i++)
            {
                float t = i / (float)Rate - p * step;
                data[i] += (Sin(pitches[p] * t) + 0.25f * Sin(2 * pitches[p] * t)) * loudness * Mathf.Exp(-t * 11f) * Mathf.Clamp01(t * 400f) * Mathf.Clamp01((length - i / (float)Rate) * 50f);
            }
        return Make(name, data);
    }

    AudioClip Noise(string name, float length, Func<float, float> loudness, float brightness)
    {
        var data = Buffer(length);
        float low = 0;
        for (int i = 0; i < data.Length; i++)
        {
            low += (White() - low) * brightness;
            data[i] = low * loudness(i / (float)data.Length) * (1f / Mathf.Sqrt(brightness));
        }
        return Make(name, data);
    }

    AudioClip Slide(string name, float length, float from, float to, float loudness)
    {
        var data = Buffer(length);
        float phase = 0;
        for (int i = 0; i < data.Length; i++)
        {
            float k = i / (float)data.Length;
            phase += Mathf.Lerp(from, to, Mathf.Sqrt(k)) / Rate;
            data[i] = (Sin(phase) + 0.4f * Sin(phase * 2) + 0.2f * Sin(phase * 3)) * loudness * (1 - k) * Mathf.Clamp01(k * 40);
        }
        return Make(name, data);
    }

    // A rough human voice: a buzz (the throat) through two resonances (the mouth). No words.
    AudioClip Voice(string name, float length, float pitchFrom, float pitchTo, float mouth1, float mouth2, float breath, float loudness)
    {
        var data = Buffer(length);
        float phase = 0, a1 = 0, a2 = 0, b1 = 0, b2 = 0;
        for (int i = 0; i < data.Length; i++)
        {
            float k = i / (float)data.Length;
            phase += Mathf.Lerp(pitchFrom, pitchTo, k) * (1 + 0.02f * Sin(i * 27f / Rate)) / Rate;
            float buzz = (Mathf.Repeat(phase, 1) * 2 - 1) * (1 - breath) + White() * breath;
            float a = Resonate(buzz, mouth1, 0.985f, ref a1, ref a2), b = Resonate(buzz, mouth2, 0.98f, ref b1, ref b2);
            data[i] = (a + b * 0.6f) * 0.09f * loudness * Mathf.Sin(Mathf.PI * Mathf.Pow(k, 0.45f));
        }
        float peak = 0.001f;
        foreach (float f in data) peak = Mathf.Max(peak, Mathf.Abs(f));
        for (int i = 0; i < data.Length; i++) data[i] *= loudness / peak;
        return Make(name, data);
    }

    static float Resonate(float input, float pitch, float sharp, ref float y1, ref float y2)
    {
        float y = input + 2 * sharp * Mathf.Cos(2 * Mathf.PI * pitch / Rate) * y1 - sharp * sharp * y2;
        y2 = y1; y1 = y;
        return y;
    }

    static float[] Data(AudioClip c) { var d = new float[c.samples]; c.GetData(d, 0); return d; }

    static AudioClip Mix(string name, float length, AudioClip a, AudioClip b)
    {
        var data = Buffer(length);
        foreach (AudioClip c in new[] { a, b })
        {
            float[] d = Data(c);
            for (int i = 0; i < d.Length && i < data.Length; i++) data[i] += d[i];
        }
        return Make(name, data);
    }

    static AudioClip Delay(AudioClip c, float seconds)
    {
        float[] d = Data(c);
        var data = new float[d.Length + (int)(seconds * Rate)];
        Array.Copy(d, 0, data, data.Length - d.Length, d.Length);
        return Make(c.name, data);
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

    AudioClip MakeCreak(int seed)
    {
        var data = Buffer(0.8f);
        float phase = 0, basePitch = 90 + seed % 5 * 23, y1 = 0, y2 = 0;
        for (int i = 0; i < data.Length; i++)
        {
            float k = i / (float)data.Length;
            phase += basePitch * (1 + 0.5f * Mathf.Sin(k * 5 + seed) + 0.1f * White()) / Rate;
            float pulse = Mathf.Repeat(phase, 1) < 0.06f ? 1 : 0;
            data[i] = Resonate(pulse, 700 + seed % 3 * 150, 0.98f, ref y1, ref y2) * 0.10f * Mathf.Sin(Mathf.PI * k);
        }
        return Make("creak " + seed, data);
    }

    AudioClip MakeRattle()
    {
        var data = Buffer(0.75f);
        float low = 0;
        float[] hits = { 0f, 0.09f, 0.17f, 0.31f, 0.38f, 0.5f };
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)Rate, sum = 0;
            low += (White() - low) * 0.4f;
            foreach (float h in hits)
                if (t > h) sum += (low * 0.9f + Sin(120 * (t - h)) * 0.6f + Sin(1730 * (t - h)) * 0.13f) * Mathf.Exp(-(t - h) * 42f);
            data[i] = sum * 0.8f;
        }
        return Make("rattle", data);
    }

    AudioClip MakeGlass(string name, float length, int pieces, float loudness)
    {
        var data = Buffer(length);
        for (int p = 0; p < pieces; p++)
        {
            float start = p < pieces / 3 ? 0 : (float)rng.NextDouble() * length * 0.6f, pitch = 1700 + (float)rng.NextDouble() * 4800, loud = 0.06f + (float)rng.NextDouble() * 0.14f;
            for (int i = (int)(start * Rate); i < data.Length; i++)
            {
                float t = i / (float)Rate - start;
                if (t > 0.3f) break;
                data[i] += (Sin(pitch * t) + 0.5f * Sin(pitch * 1.47f * t)) * loud * Mathf.Exp(-t * 26f);
            }
        }
        float low = 0;
        for (int i = 0; i < data.Length; i++) { low += (White() - low) * 0.7f; float t = i / (float)Rate; data[i] = (data[i] + low * Mathf.Exp(-t * 20f) * 0.8f) * loudness * Mathf.Clamp01((length - t) * 30); }
        return Make(name, data);
    }

    AudioClip MakeShot(string name, float length, float loudness, float pitch)
    {
        var data = Buffer(length);
        float low = 0, tail = 0;
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)Rate, n = White();
            low += (n - low) * 0.55f;
            tail += (n - tail) * 0.045f;
            data[i] = (low * Mathf.Exp(-t * 55f) * 1.8f + Sin(pitch * t * (1 - t * 0.6f)) * Mathf.Exp(-t * 20f) * 1.1f + tail * Mathf.Exp(-t * 5f) * 1.5f) * loudness * 1.5f * Mathf.Clamp01((length - t) * 8);
        }
        return Make(name, data);
    }

    AudioClip MakeReload()
    {
        var data = Buffer(1.6f);
        float[] at = { 0.15f, 0.75f, 0.95f, 1.35f, 1.42f };
        float[] pitch = { 420, 300, 520, 380, 610 };
        for (int h = 0; h < at.Length; h++)
        {
            float[] d = Data(Key("click", 0.14f, pitch[h], 0.7f, 0.55f));
            int from = (int)(at[h] * Rate);
            for (int i = 0; i < d.Length && from + i < data.Length; i++) data[from + i] += d[i];
        }
        return Make("reload", data);
    }

    // Three close notes that rub against each other.
    AudioClip MakeSting(string name, float length, float a, float b, float c, float loudness)
    {
        var data = Buffer(length);
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)Rate, k = t / length, sum = 0;
            foreach (float p in new[] { a, b, c }) sum += Sin(p * t) + 0.5f * Sin(p * 2.01f * t) + 0.25f * Sin(p * 3.02f * t);
            data[i] = sum * loudness * 0.4f * Mathf.Clamp01(t * 25) * Mathf.Pow(1 - k, 1.6f);
        }
        return Make(name, data);
    }

    AudioClip MakeThunder()
    {
        var data = Buffer(5f);
        float low = 0, lower = 0;
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)Rate;
            low += (White() - low) * 0.03f; lower += (low - lower) * 0.03f;
            float rumble = Mathf.Exp(-t * 0.9f) * (0.6f + 0.4f * Mathf.Sin(t * 7f) * Mathf.Sin(t * 3.1f));
            data[i] = (low * 0.8f * Mathf.Exp(-t * 3) + lower * 5.5f * rumble) * Mathf.Clamp01(t * 12) * Mathf.Clamp01(5 - t);
        }
        return Make("thunder", data);
    }

    // ---------- loops ----------

    AudioClip MakeRain()
    {
        var data = Buffer(9);
        float low = 0, mid = 0, drop = 0, dropPitch = 900, dropTime = 0;
        for (int i = 0; i < data.Length; i++)
        {
            float n = White(), t = i / (float)Rate;
            low += (n - low) * 0.06f; mid += (n - mid) * 0.35f;
            dropTime += 1f / Rate;
            if (rng.NextDouble() < 0.0009) { drop = 0.05f + (float)rng.NextDouble() * 0.09f; dropPitch = 700 + (float)rng.NextDouble() * 2400; dropTime = 0; }
            drop *= 0.9975f;
            data[i] = low * 0.55f + mid * 0.20f * (0.9f + 0.1f * Mathf.Sin(t * 1.4f)) + Sin(dropPitch * dropTime) * drop;
        }
        return Make("rain", Seamless(data, Rate));
    }

    AudioClip MakeHum()
    {
        var data = Buffer(3);
        float low = 0;
        for (int i = 0; i < data.Length; i++) { low += (White() - low) * 0.03f; data[i] = low * 1.1f + Sin(118f * i / Rate) * 0.03f; }
        return Make("computer fan", Seamless(data, Rate / 2));
    }

    AudioClip MakeDrone()
    {
        var data = Buffer(12);
        float low = 0;
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)Rate;
            low += (White() - low) * 0.012f;
            data[i] = (Sin(41.2f * t) + 0.8f * Sin(43.7f * t) + 0.35f * Sin(82.1f * t) * (0.6f + 0.4f * Sin(t * 0.17f)) + 0.12f * Sin(123.9f * t + Sin(t * 0.3f))) * 0.3f + low * 1.6f;
        }
        return Make("drone", Seamless(data, Rate * 2));
    }

    AudioClip MakeHeart()
    {
        var data = Buffer(1);
        foreach (float at in new[] { 0.02f, 0.27f })
            for (int i = (int)(at * Rate); i < data.Length; i++)
            {
                float t = i / (float)Rate - at;
                data[i] += Sin(52 * t * (1 - t * 0.7f)) * Mathf.Exp(-t * 17f) * Mathf.Clamp01(t * 120) * (at < 0.1f ? 0.9f : 0.65f);
            }
        return Make("heartbeat", data);
    }

    // A cheerful tune on a cheap, half-tuned radio. It is loud on purpose.
    AudioClip MakeRadio()
    {
        int[] tune = { 67, 71, 74, 71, 69, 72, 76, 72, 66, 69, 74, 69, 67, 71, 74, 79 };
        const float beat = 0.26f;
        var data = Buffer(beat * tune.Length * 2);
        float hiss = 0;
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)Rate;
            int n = (int)(t / beat) % tune.Length;
            float into = t % beat, p = 440f * Mathf.Pow(2, (tune[n] - 69) / 12f), bass = 440f * Mathf.Pow(2, (tune[n / 4 * 4] - 93) / 12f);
            hiss += (White() - hiss) * 0.8f;
            float square = Mathf.Sign(Sin(p * t)) * Mathf.Exp(-into * 6f) * 0.28f + Mathf.Sign(Sin(bass * 2 * t)) * 0.12f;
            data[i] = square * (0.9f + 0.1f * Sin(6 * t)) + hiss * 0.05f;
        }
        return Make("radio", data);
    }

    AudioClip MakeSprinkler()
    {
        var data = Buffer(2);
        float n = 0;
        for (int i = 0; i < data.Length; i++)
        {
            float into = Mathf.Repeat(i / (float)Rate, 0.125f);
            n += (White() - n) * 0.6f;
            data[i] = n * (0.12f + 0.5f * Mathf.Exp(-into * 60f));
        }
        return Make("sprinkler", data);
    }

    AudioClip MakeMotor()
    {
        var data = Buffer(2);
        float n = 0;
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)Rate;
            n += (White() - n) * 0.3f;
            data[i] = n * 0.25f + Mathf.Repeat(t * 210, 1) * 0.12f + Sin(420 * t) * 0.08f - 0.06f;
        }
        return Make("vacuum motor", data);
    }

    AudioClip MakeSiren()
    {
        var data = Buffer(4);
        float phase = 0;
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)Rate;
            phase += (620 + 260 * Mathf.Sin(2 * Mathf.PI * t / 4 - Mathf.PI / 2)) / Rate;
            data[i] = (Sin(phase) + 0.3f * Sin(phase * 2)) * 0.35f;
        }
        return Make("sirens", data);
    }

    /// <summary>Used by the automatic test: loudest sample of every generated clip.</summary>
    public string CheckClips(out bool ok)
    {
        ok = true;
        string report = "";
        AudioClip[] all = { keys[0], steps[0], boots[0], gravel[0], creaks[0], tick, denied, confirm, lineDone, sent, alert, solved, failed, relay, message, motion, intruder, sting, spotted,
            powerDown, powerUp, pickUp, empty, shot, thud, reload, whiz, ouch, roll, thunder, doorOpen, doorShut, doorBreak, rattle, bolt, glassHit, glassBreak, huh, shout, hurt, grunt, fall, gunmanShot,
            rain.clip, computerSpeaker.clip, drone.clip, heart.clip, radioSpeaker.clip, sprinklerSpeaker.clip, vacuumSpeaker.clip, sirenSpeaker.clip };
        foreach (AudioClip clip in all)
        {
            float peak = 0;
            foreach (float f in Data(clip)) peak = Mathf.Max(peak, float.IsNaN(f) ? 99 : Mathf.Abs(f));
            report += clip.name + "=" + peak.ToString("0.00") + " ";
            if (peak < 0.02f || peak > 1f) ok = false;
        }
        return report;
    }
}
