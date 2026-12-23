using UnityEngine;

/// <summary>Owns the audio sources and matches the engine, soil and field sounds to what the tractor is doing.</summary>
public class FarmAudio : MonoBehaviour
{
    [SerializeField] TractorController tractor;
    [SerializeField] GameDirector game;
    [SerializeField] FollowCamera followCamera;

    [Header("Volumes")]
    [SerializeField, Range(0f, 1f)] float engineVolume = 0.42f;
    [SerializeField, Range(0f, 1f)] float groundVolume = 0.40f;
    [SerializeField, Range(0f, 1f)] float ambienceVolume = 0.30f;
    [SerializeField, Range(0f, 1f)] float effectsVolume = 0.50f;

    AudioSource idle, load, soil, tyres, wind, birds, hum, reel, horn, effects;
    AudioClip clank, hydraulics, seed, rack, deliver, bugIn, bugOut, good, poor;

    void Awake()
    {
        idle = Loop(Synth.Engine("Engine low", 0.15f, 1));
        load = Loop(Synth.Engine("Engine high", 1f, 2));
        soil = Loop(Synth.NoiseLoop("Soil", 3f, 60f, 700f, 0.5f, 3));
        tyres = Loop(Synth.NoiseLoop("Tyres", 3f, 200f, 1600f, 0.3f, 4));
        wind = Loop(Synth.NoiseLoop("Wind", 9f, 80f, 420f, 0.7f, 6));
        birds = Loop(Synth.Evening());
        hum = Loop(Synth.ServerHum());
        reel = Loop(Synth.NoiseLoop("Reel", 0.5f, 700f, 3000f, 0.9f, 8));
        horn = Loop(Synth.HornLoop());
        effects = gameObject.AddComponent<AudioSource>();
        effects.playOnAwake = false;
        clank = Synth.Metal("Clank", 210f, 0.6f, 1.6f);
        hydraulics = Synth.Sweep("Hydraulics", 160f, 95f, 0.75f, 2.2f);
        seed = Synth.Metal("Seed", 620f, 0.12f, 0.8f);
        rack = Synth.Metal("Rack", 430f, 0.22f, 0.9f);
        deliver = Synth.Metal("Deliver", 300f, 0.25f, 1.2f);
        bugIn = Synth.Notes("Bug reported", 0.13f, 9f, 392f, 311f);
        bugOut = Synth.Notes("Bug cleared", 0.09f, 9f, 523f, 784f);
        good = Synth.Notes("Contract done", 0.16f, 2.6f, 392f, 494f, 587f, 784f);
        poor = Synth.Notes("Contract poor", 0.24f, 2.6f, 392f, 330f, 294f);
    }

    AudioSource Loop(AudioClip clip)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.clip = clip;
        s.loop = true;
        s.volume = 0f;
        s.playOnAwake = false;
        s.Play();
        return s;
    }

    void Update()
    {
        float k = 1f - Mathf.Exp(-Time.deltaTime * 8f);
        float revs = tractor.Revs, speed = Mathf.Abs(tractor.Speed);
        float effort = Mathf.Clamp01(Mathf.Abs(tractor.Throttle) * 0.7f + (tractor.UnderLoad ? 0.3f : 0f));
        float cab = followCamera.InCab ? 0.65f : 1f;           // quieter with the door shut
        float engine = engineVolume * cab * (game.State == GameState.Summary || game.State == GameState.Intro ? 0.45f : 1f);

        idle.pitch = Mathf.Lerp(0.62f, 1.7f, revs);
        load.pitch = Mathf.Lerp(0.62f, 1.7f, revs) * 1.003f;
        Set(idle, engine * Mathf.Lerp(0.75f, 0.45f, revs), k);
        Set(load, engine * Mathf.Lerp(0.05f, 0.55f, Mathf.Max(effort * 0.6f, revs)), k);

        bool working = game.Attached != null && game.Attached.Working;
        bool harvesting = game.Attached == game.Harvester && game.Harvester != null && game.Harvester.Lowered;
        Set(soil, working && !harvesting ? groundVolume * Mathf.Clamp01(speed / 4f) * cab : 0f, k);
        soil.pitch = 0.7f + speed * 0.07f;
        Set(tyres, groundVolume * 0.35f * Mathf.Clamp01(speed / 8f) * cab, k);
        Set(reel, harvesting ? groundVolume * 0.30f * cab : 0f, k * 0.3f);
        reel.pitch = 0.8f + speed * 0.05f;

        Set(wind, ambienceVolume * 0.7f * cab, k);
        Set(birds, ambienceVolume * 0.55f * cab, k);
        bool nearField = FieldGrid.Contains(tractor.transform.position, 12f);
        float crop = Mathf.Clamp01(game.Crop.Standing / 500f) * game.Crop.AverageGrowth;
        Set(hum, ambienceVolume * 0.55f * crop * (nearField ? 1f : 0.35f), k * 0.3f);
    }

    static void Set(AudioSource s, float volume, float k)
    {
        s.volume = Mathf.Lerp(s.volume, volume, k);
    }

    void Play(AudioClip clip, float volume, float wobble = 0f)
    {
        effects.pitch = 1f + Random.Range(-wobble, wobble);
        effects.PlayOneShot(clip, volume * effectsVolume);
    }

    public void Horn(bool on) => horn.volume = on ? 0.35f : 0f;
    public void Clank() => Play(clank, 1f);
    public void Hydraulics() => Play(hydraulics, 0.7f, 0.04f);
    public void SeedDropped() => Play(seed, 0.35f, 0.15f);
    public void RackCollected() => Play(rack, 0.4f, 0.2f);
    public void RackDelivered() => Play(deliver, 0.25f, 0.25f);
    public void BugLanded() => Play(bugIn, 0.6f);
    public void BugCleared() => Play(bugOut, 0.7f);
    public void ContractDone(bool wellDone) => Play(wellDone ? good : poor, 1f);
}
