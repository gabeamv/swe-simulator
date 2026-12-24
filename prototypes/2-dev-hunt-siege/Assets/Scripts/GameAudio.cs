using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Every sound in the game, made with maths when the game starts (there are no audio files).
/// Sounds in the house are 3D, so the player can hear where somebody is.
/// </summary>
public class GameAudio : MonoBehaviour
{
    [Range(0, 1)] public float effectsVolume = 0.8f;
    [Range(0, 1)] public float rainVolume = 0.30f;
    [Range(0, 1)] public float droneVolume = 0.30f;
    public GameManager game;
    public AudioSource generatorSpeaker, computerSpeaker, tvSpeaker, sprinklerSpeaker;

    const int Rate = 44100;
    AudioSource[] flat, placed;
    AudioSource rain, drone, radioHiss, radioVoice;
    int nextFlat, nextPlaced;
    AudioClip[] steps, creaks, bangs;
    AudioClip tick, snap, done, beep, denied, switchOn, pickup, roll, alarm, clear, hurt, shout, shot, enemyShot, empty, reload, hit, ricochet, heavyStep,
        metal, doorBreak, slam, shutter, strobe, zap, stairs, body, powerDown, powerUp;
    readonly System.Random rng = new System.Random(7);
    float nextCreak = 9, radioNoise, radioTalk;

    void Awake()
    {
        flat = new AudioSource[8];
        for (int i = 0; i < flat.Length; i++) flat[i] = gameObject.AddComponent<AudioSource>();
        placed = new AudioSource[16];
        for (int i = 0; i < placed.Length; i++)
        {
            placed[i] = new GameObject("3D sound " + i).AddComponent<AudioSource>();
            placed[i].transform.SetParent(transform);
            placed[i].spatialBlend = 1;
            placed[i].rolloffMode = AudioRolloffMode.Linear;
            placed[i].dopplerLevel = 0;
            placed[i].spread = 20;
        }

        steps = new AudioClip[4]; creaks = new AudioClip[3]; bangs = new AudioClip[3];
        for (int i = 0; i < 4; i++) steps[i] = Thump("step " + i, 0.17f, 72 + i * 7, 32, 0.5f, 0.05f);
        for (int i = 0; i < 3; i++) creaks[i] = Creak(i);
        for (int i = 0; i < 3; i++) bangs[i] = Thump("door bang " + i, 0.4f, 58 + i * 9, 13, 0.75f, 0.10f);
        heavyStep = Thump("heavy step", 0.26f, 48, 20, 0.8f, 0.05f);
        tick = Tone("tick", 0.06f, 0.14f, 70, 1250);
        snap = Notes("snap", 0.05f, 0.14f, 520, 780);
        done = Notes("task done", 0.09f, 0.16f, 440, 554, 659);
        beep = Notes("alert", 0.12f, 0.14f, 880, 880);
        denied = Tone("denied", 0.18f, 0.18f, 16, 165, 174);
        switchOn = Thump("switch", 0.09f, 300, 70, 0.35f, 0.4f);
        pickup = Notes("bullets", 0.05f, 0.14f, 1900, 2300, 2100);
        roll = Noise("chair", 0.6f, t => Mathf.Sin(Mathf.PI * t) * 0.13f, 0.06f);
        alarm = Notes("contact", 0.32f, 0.2f, 233, 220, 233, 220);
        clear = Notes("wave over", 0.4f, 0.13f, 220, 277, 330);
        hurt = Thump("hurt", 0.35f, 95, 12, 0.7f, 0.08f);
        shout = Voice("shout", 0.45f, 150, 0.6f);
        shot = Gun("pistol", 0.75f, 0.9f, 9);
        enemyShot = Gun("enemy pistol", 0.7f, 0.8f, 7);
        empty = Thump("empty click", 0.05f, 900, 110, 0.35f, 0.6f);
        reload = Reloading();
        hit = Thump("hit", 0.16f, 130, 30, 0.6f, 0.25f);
        ricochet = Noise("wall hit", 0.18f, t => Mathf.Exp(-t * 7) * 0.32f, 0.35f);
        metal = Ring("metal", 0.7f, 0.35f, 6, 311, 487, 823, 1290);
        doorBreak = Mix("door break", Thump("a", 0.9f, 46, 6, 0.8f, 0.12f), Crackle("b", 0.9f, 0.5f));
        slam = Mix("slam", Thump("a", 0.8f, 52, 8, 0.8f, 0.16f), Ring("b", 0.8f, 0.15f, 9, 190, 402));
        shutter = Rattle("shutter", 0.9f, 26, 0.3f);
        strobe = Noise("strobe", 0.8f, t => (Mathf.Repeat(t * 12, 1) < 0.5f ? 0.14f : 0.05f) * (1 - t), 0.5f);
        zap = Zapping();
        stairs = Mix("stairs", Rattle("a", 1.1f, 13, 0.6f), Thump("b", 1.1f, 44, 5, 0.6f, 0.1f));
        body = Thump("body fall", 0.5f, 55, 11, 0.75f, 0.06f);
        powerDown = Sweep("power down", 1.8f, 190, 28);
        powerUp = Sweep("power up", 1.6f, 30, 120);

        rain = Loop(gameObject.AddComponent<AudioSource>(), Rain(), 0, true);
        drone = Loop(gameObject.AddComponent<AudioSource>(), Drone(), 0, true);
        radioHiss = Loop(gameObject.AddComponent<AudioSource>(), Hum("hiss", 2, 0.5f, 0, 0.5f), 0, true);
        radioVoice = Loop(gameObject.AddComponent<AudioSource>(), Babble("radio voice", 6, 135, 0.4f), 0, true);
        Loop(generatorSpeaker, Motor(), 0.5f, true);
        Loop(computerSpeaker, Hum("fans", 3, 0.03f, 118, 1.1f), 0.12f, true);
        Loop(tvSpeaker, Babble("television", 8, 190, 0.5f), 0.9f, false);
        Loop(sprinklerSpeaker, Hum("water", 2, 0.3f, 0, 0.6f), 0.5f, false);
    }

    void Update()
    {
        bool cellar = game.player.transform.position.y < -1.5f;
        float dt = Time.deltaTime;
        rain.volume = Mathf.MoveTowards(rain.volume, rainVolume * (cellar ? 0.35f : 1f), dt * 0.4f);

        // The drone grows when somebody is close, whether the player has noticed them or not.
        float danger = game.Now == GameManager.Phase.Assault ? 0.25f : 0.08f;
        foreach (Enemy e in game.enemies)
            if (!e.Dead) danger = Mathf.Max(danger, Mathf.InverseLerp(24, 4, Vector3.Distance(e.transform.position, game.player.transform.position)));
        drone.volume = Mathf.MoveTowards(drone.volume, danger * droneVolume, dt * 0.12f);
        drone.pitch = Mathf.Lerp(0.85f, 1.15f, danger);

        radioHiss.volume = Mathf.MoveTowards(radioHiss.volume, radioNoise * 0.09f, dt);
        radioVoice.volume = Mathf.MoveTowards(radioVoice.volume, radioTalk * 0.22f, dt);

        nextCreak -= dt;
        if (nextCreak > 0) return;
        nextCreak = UnityEngine.Random.Range(9f, 22f);
        Vector3 off = UnityEngine.Random.onUnitSphere * 5; off.y = 2;
        Place(creaks[UnityEngine.Random.Range(0, 3)], game.player.transform.position + off, 0.35f, UnityEngine.Random.Range(0.8f, 1.1f), 14);
    }

    // ---------- things other scripts call ----------

    public void Click() => Play(tick, 0.7f);
    public void Snap() => Play(snap, 0.8f);
    public void Done() => Play(done, 0.9f);
    public void Beep() => Play(beep, 0.55f);
    public void Denied() => Play(denied, 0.8f);
    public void Switch() => Play(switchOn, 0.9f);
    public void Pickup() => Play(pickup, 0.8f);
    public void ChairRoll() => Play(roll, 0.8f);
    public void Alarm() => Play(alarm, 0.9f);
    public void WaveClear() => Play(clear, 0.9f);
    public void PlayerHurt() => Play(hurt, 1f);
    public void PlayerShot() => Play(shot, 0.8f, UnityEngine.Random.Range(0.96f, 1.04f));
    public void EmptyClick() => Play(empty, 0.9f);
    public void Reload() => Play(reload, 0.8f);
    public void PowerDown() => Play(powerDown, 0.9f);
    public void PowerUp() => Play(powerUp, 0.9f);
    public void Footstep(float loud) => Play(steps[UnityEngine.Random.Range(0, 4)], loud * 0.5f, UnityEngine.Random.Range(0.92f, 1.08f));
    public void RadioNoise(float hiss, float voice) { radioNoise = hiss; radioTalk = voice; }

    public void EnemyStep(Vector3 at, bool inside, bool heavy) => Place(heavy ? heavyStep : steps[UnityEngine.Random.Range(0, 4)], at, inside ? 1f : 0.5f, UnityEngine.Random.Range(0.72f, 0.84f), inside ? 17 : 13);
    public void EnemyShot(Vector3 at) => Place(enemyShot, at, 0.9f, UnityEngine.Random.Range(0.94f, 1.05f), 45);
    public void Shout(Vector3 at) => Place(shout, at, 0.8f, UnityEngine.Random.Range(0.85f, 1.1f), 22);
    public void Ricochet(Vector3 at) => Place(ricochet, at, 0.7f, UnityEngine.Random.Range(0.8f, 1.2f), 20);
    public void BulletHit(Vector3 at) => Place(hit, at, 1f, 1, 25);
    public void BodyFall(Vector3 at) => Place(body, at, 1f, 0.95f, 22);
    public void DoorBang(Vector3 at) => Place(bangs[UnityEngine.Random.Range(0, 3)], at, 1f, UnityEngine.Random.Range(0.9f, 1.1f), 26);
    public void Metal(Vector3 at) => Place(metal, at, 0.8f, UnityEngine.Random.Range(0.8f, 1.1f), 24);
    public void DoorBreak(Vector3 at) => Place(doorBreak, at, 1f, 1, 32);
    public void Slam(Vector3 at) => Place(slam, at, 1f, 1, 32);
    public void ShutterRoll(Vector3 at) => Place(shutter, at, 0.9f, 1, 28);
    public void Strobe(Vector3 at) => Place(strobe, at, 1f, 1, 24);
    public void Zap(Vector3 at) => Place(zap, at, 0.9f, 1, 28);
    public void StairsFall(Vector3 at) => Place(stairs, at, 1f, 1, 30);

    void Play(AudioClip clip, float volume, float pitch = 1)
    {
        AudioSource s = flat[nextFlat];
        nextFlat = (nextFlat + 1) % flat.Length;
        s.clip = clip; s.pitch = pitch; s.volume = volume * effectsVolume;
        s.Play();
    }

    void Place(AudioClip clip, Vector3 at, float volume, float pitch, float range)
    {
        AudioSource s = placed[nextPlaced];
        nextPlaced = (nextPlaced + 1) % placed.Length;
        // A floor in between swallows part of the sound.
        if (Mathf.Abs(at.y - game.player.transform.position.y) > 2.2f) volume *= 0.6f;
        s.transform.position = at;
        s.minDistance = 1.5f; s.maxDistance = range;
        s.clip = clip; s.pitch = pitch; s.volume = volume * effectsVolume;
        s.Play();
    }

    static AudioSource Loop(AudioSource source, AudioClip clip, float volume, bool playNow)
    {
        source.clip = clip; source.loop = true; source.volume = volume;
        source.playOnAwake = false;
        if (playNow) source.Play();
        return source;
    }

    // ---------- making the clips ----------

    float White() => (float)rng.NextDouble() * 2f - 1f;

    AudioClip Make(string name, float[] data)
    {
        // Nothing may be louder than 0.9, whatever the recipe says.
        float peak = 0;
        foreach (float f in data) peak = Mathf.Max(peak, Mathf.Abs(f));
        if (peak > 0.9f) for (int i = 0; i < data.Length; i++) data[i] *= 0.9f / peak;
        AudioClip clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    AudioClip Fill(string name, float length, Func<float, float> wave)
    {
        var data = new float[(int)(length * Rate)];
        for (int i = 0; i < data.Length; i++) data[i] = wave(i / (float)Rate) * Mathf.Clamp01((length - i / (float)Rate) * 60);
        return Make(name, data);
    }

    // A dull knock: a low tone that falls a little, plus filtered noise.
    AudioClip Thump(string name, float length, float pitch, float decay, float loud, float bright)
    {
        float low = 0, phase = 0;
        return Fill(name, length, t =>
        {
            low += (White() - low) * bright;
            phase += 2 * Mathf.PI * pitch * (1 + Mathf.Exp(-t * 40)) / Rate;
            return (low / Mathf.Sqrt(bright) * 0.5f + Mathf.Sin(phase) * 0.6f) * Mathf.Exp(-t * decay) * Mathf.Clamp01(t * 500) * loud;
        });
    }

    AudioClip Tone(string name, float length, float loud, float decay, params float[] pitches) => Fill(name, length, t =>
    {
        float sum = 0;
        for (int p = 0; p < pitches.Length; p++) sum += Mathf.Sin(2 * Mathf.PI * pitches[p] * t) / (1 + p);
        return sum * loud * Mathf.Exp(-t * decay) * Mathf.Clamp01(t * 400);
    });

    AudioClip Ring(string name, float length, float loud, float decay, params float[] pitches) => Fill(name, length, t =>
    {
        float sum = 0;
        for (int p = 0; p < pitches.Length; p++) sum += Mathf.Sin(2 * Mathf.PI * pitches[p] * t) * Mathf.Exp(-t * decay * (1 + p * 0.6f));
        return sum * loud * 0.5f * Mathf.Clamp01(t * 900);
    });

    AudioClip Notes(string name, float step, float loud, params float[] pitches) => Fill(name, step * pitches.Length + 0.4f, t =>
    {
        float sum = 0;
        for (int p = 0; p < pitches.Length; p++)
        {
            float s = t - p * step;
            if (s > 0) sum += Mathf.Sin(2 * Mathf.PI * pitches[p] * s) * Mathf.Exp(-s * 11) * Mathf.Clamp01(s * 400);
        }
        return sum * loud;
    });

    AudioClip Noise(string name, float length, Func<float, float> loud, float bright)
    {
        float low = 0;
        return Fill(name, length, t => { low += (White() - low) * bright; return low * loud(t / length) / Mathf.Sqrt(bright); });
    }

    AudioClip Gun(string name, float length, float loud, float decay)
    {
        float low = 0, deep = 0;
        return Fill(name, length, t =>
        {
            float n = White();
            low += (n - low) * 0.4f;
            deep += (n - deep) * 0.04f;
            return (low * Mathf.Exp(-t * 45) + deep * 3.2f * Mathf.Exp(-t * decay) + Mathf.Sin(2 * Mathf.PI * 62 * t) * Mathf.Exp(-t * 18) * 0.5f) * loud * Mathf.Clamp01(t * 3000);
        });
    }

    AudioClip Reloading()
    {
        float low = 0;
        float[] clicks = { 0.1f, 0.55f, 1.0f, 1.42f, 1.5f };
        return Fill("reload", 1.7f, t =>
        {
            low += (White() - low) * 0.5f;
            float sum = 0;
            foreach (float c in clicks) if (t > c) sum += (low * 0.6f + Mathf.Sin(2 * Mathf.PI * 640 * (t - c)) * 0.3f) * Mathf.Exp(-(t - c) * 60);
            return sum * 0.5f;
        });
    }

    AudioClip Crackle(string name, float length, float loud)
    {
        float level = 0;
        return Fill(name, length, t => { if (rng.NextDouble() < 0.0016f * (1 - t / length)) level = loud; level *= 0.996f; return White() * level; });
    }

    AudioClip Rattle(string name, float length, float perSecond, float loud)
    {
        float low = 0;
        return Fill(name, length, t =>
        {
            low += (White() - low) * 0.35f;
            float s = Mathf.Repeat(t * perSecond, 1) / perSecond;
            return (low + Mathf.Sin(2 * Mathf.PI * 240 * s) * 0.5f) * Mathf.Exp(-s * 70) * loud;
        });
    }

    AudioClip Zapping()
    {
        float gate = 0;
        return Fill("zap", 3f, t =>
        {
            if (rng.NextDouble() < 0.0008) gate = 1;
            gate *= 0.9985f;
            float buzz = Mathf.Sign(Mathf.Sin(2 * Mathf.PI * 100 * t)) * 0.10f + Mathf.Sin(2 * Mathf.PI * 50 * t) * 0.15f;
            return (buzz + White() * gate * 0.35f) * Mathf.Clamp01((3 - t) * 4);
        });
    }

    AudioClip Sweep(string name, float length, float from, float to)
    {
        float phase = 0;
        return Fill(name, length, t =>
        {
            phase += 2 * Mathf.PI * Mathf.Lerp(from, to, Mathf.Sqrt(t / length)) / Rate;
            return (Mathf.Sin(phase) + 0.4f * Mathf.Sin(phase * 2) + 0.2f * Mathf.Sin(phase * 3)) * 0.28f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / length * 0.9f + 0.08f));
        });
    }

    AudioClip Creak(int index)
    {
        float phase = 0, wood = 0;
        float pitch = 150 + index * 45;
        return Fill("creak " + index, 1.1f, t =>
        {
            phase += 2 * Mathf.PI * (pitch + 60 * Mathf.Sin(t * 5 + index)) / Rate;
            float grain = Mathf.Pow(Mathf.Abs(Mathf.Sin(phase * 0.13f)), 6);
            wood += (White() - wood) * 0.2f;
            return (Mathf.Sin(phase) + wood) * grain * 0.22f * Mathf.Sin(Mathf.PI * t / 1.1f);
        });
    }

    // Wordless speech: a buzzing tone through a slow filter, with gaps.
    AudioClip Voice(string name, float length, float pitch, float loud)
    {
        float phase = 0;
        return Fill(name, length, t =>
        {
            phase += 2 * Mathf.PI * pitch * (1.25f - 0.5f * t / length) / Rate;
            float f = 0;
            for (int h = 1; h < 9; h++) f += Mathf.Sin(phase * h) * Mathf.Exp(-Mathf.Pow((h * pitch - 620) / 420, 2));
            return f * 0.3f * loud * Mathf.Sin(Mathf.PI * Mathf.Pow(t / length, 0.6f));
        });
    }

    AudioClip Babble(string name, int seconds, float pitch, float loud)
    {
        var data = new float[seconds * Rate];
        float phase = 0;
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)Rate;
            int syllable = Mathf.FloorToInt(t * 5.5f);
            float k = Mathf.Repeat(t * 5.5f, 1), a = Mathf.PerlinNoise(syllable * 0.73f, 3.1f), b = Mathf.PerlinNoise(syllable * 1.31f, 8.4f);
            phase += 2 * Mathf.PI * pitch * (0.8f + 0.5f * a) / Rate;
            float formant = 350 + 900 * b, sum = 0;
            for (int h = 1; h < 8; h++) sum += Mathf.Sin(phase * h) * Mathf.Exp(-Mathf.Pow((h * pitch - formant) / 260, 2));
            data[i] = b < 0.3f ? 0 : sum * Mathf.Sin(Mathf.PI * k) * loud * 0.6f;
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

    AudioClip Hum(string name, int seconds, float bright, float tone, float loud)
    {
        var data = new float[Rate * seconds];
        float low = 0;
        for (int i = 0; i < data.Length; i++)
        {
            low += (White() - low) * bright;
            data[i] = low * loud + Mathf.Sin(2 * Mathf.PI * tone * i / Rate) * 0.03f;
        }
        return Make(name, Seamless(data, Rate / 2));
    }

    AudioClip Motor()
    {
        var data = new float[Rate * 2];
        float low = 0;
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)Rate, chug = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(2 * Mathf.PI * 14 * t), 3);
            low += (White() - low) * 0.08f;
            data[i] = (Mathf.Sin(2 * Mathf.PI * 56 * t) * 0.35f + low * 1.2f) * (0.35f + 0.65f * chug) * 0.6f;
        }
        return Make("generator", data);
    }

    AudioClip Rain()
    {
        var data = new float[Rate * 12];
        float low = 0, drop = 0;
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)Rate, n = White();
            low += (n - low) * 0.22f;
            if (rng.NextDouble() < 0.0025) drop = 0.05f + 0.16f * (float)rng.NextDouble();
            drop *= 0.985f;
            data[i] = low * (0.42f + 0.10f * Mathf.Sin(t * 0.9f)) + n * drop;
        }
        return Make("rain", Seamless(data, Rate));
    }

    AudioClip Drone()
    {
        var data = new float[Rate * 16];                  // every pitch fits a whole number of times, so it loops cleanly
        float[] pitches = { 41, 41.25f, 61.5f, 82.125f, 87 };
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)Rate, sum = 0;
            for (int p = 0; p < pitches.Length; p++) sum += Mathf.Sin(2 * Mathf.PI * pitches[p] * t) * (0.6f + 0.4f * Mathf.Sin(2 * Mathf.PI * (p + 1) / 16f * t)) / (1 + p * 0.5f);
            data[i] = sum * 0.3f;
        }
        return Make("drone", data);
    }

    AudioClip Mix(string name, AudioClip a, AudioClip b)
    {
        var x = new float[a.samples]; var y = new float[b.samples];
        a.GetData(x, 0); b.GetData(y, 0);
        for (int i = 0; i < Mathf.Min(x.Length, y.Length); i++) x[i] += y[i];
        return Make(name, x);
    }

    /// <summary>Used by the automatic test: checks the level of every generated clip.</summary>
    public string CheckClips(out bool ok)
    {
        ok = true;
        string report = "";
        AudioClip[] all = { steps[0], creaks[0], bangs[0], tick, snap, done, beep, denied, switchOn, pickup, roll, alarm, clear, hurt, shout, shot, enemyShot, empty, reload, hit, ricochet, heavyStep,
            metal, doorBreak, slam, shutter, strobe, zap, stairs, body, powerDown, powerUp, rain.clip, drone.clip, radioHiss.clip, radioVoice.clip, generatorSpeaker.clip, computerSpeaker.clip, tvSpeaker.clip, sprinklerSpeaker.clip };
        foreach (AudioClip clip in all)
        {
            var data = new float[clip.samples];
            clip.GetData(data, 0);
            float peak = 0;
            foreach (float f in data) peak = Mathf.Max(peak, Mathf.Abs(f));
            report += clip.name + "=" + peak.ToString("0.00") + " ";
            if (peak < 0.02f || peak > 0.95f || float.IsNaN(peak)) ok = false;
        }
        return report;
    }
}
