using System;
using System.Collections.Generic;
using UnityEngine;

namespace ReleaseCaptain
{
    public enum SoundId
    {
        Switch, Knob, Cover, Button, LeverGrab, LeverTick, LeverStop, Handle,
        Refuse, Confirm, Chime, Success, Touchdown, Rollback
    }

    /// <summary>
    /// All audio in the game. Every sound is calculated here at start-up, so there are no audio files.
    /// </summary>
    public class SoundBoard : MonoBehaviour
    {
        [Range(0, 1)] public float effectsVolume = 0.8f;
        [Range(0, 1)] public float engineVolume = 0.30f;
        [Range(0, 1)] public float windVolume = 0.55f;
        [Range(0, 1)] public float alarmVolume = 0.28f;
        [Tooltip("Seconds between caution chimes.")]
        public float alarmInterval = 2.4f;

        const int Rate = 44100;
        static SoundBoard instance;

        readonly Dictionary<SoundId, AudioClip> clips = new Dictionary<SoundId, AudioClip>();
        AudioSource[] pool;
        AudioSource engine, wind, rattle;
        AudioClip alarmClip;
        int nextSource;
        bool alarm;
        float alarmTimer;
        System.Random rng = new System.Random(7);

        void Awake()
        {
            instance = this;
            BuildClips();
            pool = new AudioSource[10];
            for (int i = 0; i < pool.Length; i++)
            {
                var go = new GameObject("Voice " + i);
                go.transform.SetParent(transform, false);
                pool[i] = go.AddComponent<AudioSource>();
                pool[i].playOnAwake = false;
                pool[i].dopplerLevel = 0;
                pool[i].minDistance = 1.2f;
            }
            engine = Loop("Engine hum", MakeEngine());
            wind = Loop("Wind", MakeNoise(4f, 0.05f, 0.6f));
            rattle = Loop("Rattle", MakeRattle());
        }

        public static void Play(SoundId id, Vector3 position, float volume = 1f)
        {
            if (instance) instance.PlayClip(instance.clips[id], volume, 0.65f, position);
        }

        public static void Play2D(SoundId id, float volume = 1f)
        {
            if (instance) instance.PlayClip(instance.clips[id], volume, 0f, Vector3.zero);
        }

        public static void SetAlarm(bool on) { if (instance) instance.alarm = on; }

        /// <summary>Called every frame by the scenery so the background sound follows the flight.</summary>
        public static void SetFlight(float speed01, float rollout01, float turbulence)
        {
            if (!instance) return;
            var s = instance;
            float k = 1f - Mathf.Exp(-Time.deltaTime * 2.5f);
            s.engine.pitch = Mathf.Lerp(s.engine.pitch, 0.72f + 0.28f * speed01 + 0.18f * rollout01, k);
            s.engine.volume = Mathf.Lerp(s.engine.volume, s.engineVolume * (0.45f + 0.55f * speed01), k);
            s.wind.pitch = Mathf.Lerp(s.wind.pitch, 0.7f + 0.35f * speed01 + 0.4f * turbulence, k);
            s.wind.volume = Mathf.Lerp(s.wind.volume, s.windVolume * (0.04f + 0.3f * speed01 + 0.66f * turbulence), k);
            s.rattle.volume = Mathf.Lerp(s.rattle.volume, 0.5f * turbulence * turbulence, k);
        }

        void Update()
        {
            if (!alarm) { alarmTimer = 0.2f; return; }
            alarmTimer -= Time.unscaledDeltaTime;
            if (alarmTimer > 0 || Time.timeScale == 0) return;
            alarmTimer = alarmInterval;
            PlayClip(alarmClip, alarmVolume / Mathf.Max(0.01f, effectsVolume), 0, Vector3.zero);
        }

        void PlayClip(AudioClip clip, float volume, float spatial, Vector3 position)
        {
            var s = pool[nextSource];
            nextSource = (nextSource + 1) % pool.Length;
            s.transform.position = position;
            s.spatialBlend = spatial;
            s.pitch = clip.length < 0.3f ? UnityEngine.Random.Range(0.96f, 1.04f) : 1f;
            s.volume = volume * effectsVolume;
            s.clip = clip;
            s.Play();
        }

        AudioSource Loop(string label, AudioClip clip)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.clip = clip; s.loop = true; s.volume = 0; s.spatialBlend = 0; s.Play();
            return s;
        }

        // ---------------------------------------------------------- sound recipes

        void BuildClips()
        {
            clips[SoundId.Switch] = Clicks((0f, 1900f, 0.9f), (0.028f, 1250f, 0.6f));
            clips[SoundId.Knob] = Clicks((0f, 900f, 0.8f), (0.045f, 700f, 0.7f), (0.09f, 1000f, 0.5f));
            clips[SoundId.Cover] = Clicks((0f, 620f, 0.8f), (0.07f, 1500f, 0.5f));
            clips[SoundId.Button] = Clicks((0f, 1300f, 0.8f), (0.06f, 1700f, 0.35f));
            clips[SoundId.LeverGrab] = Clicks((0f, 420f, 0.5f));
            clips[SoundId.LeverTick] = Clicks((0f, 1500f, 0.28f));
            clips[SoundId.LeverStop] = Clicks((0f, 300f, 1f), (0.02f, 520f, 0.5f));
            clips[SoundId.Handle] = Clicks((0f, 240f, 1f), (0.05f, 380f, 0.9f), (0.12f, 900f, 0.5f));
            clips[SoundId.Refuse] = Tones(0.34f, 7f, (0f, 233f, 0.35f), (0.13f, 196f, 0.35f));
            clips[SoundId.Confirm] = Tones(0.5f, 9f, (0f, 784f, 0.22f), (0.08f, 1175f, 0.22f));
            clips[SoundId.Chime] = Tones(1.8f, 2.6f, (0f, 659f, 0.28f), (0.28f, 523f, 0.28f));
            clips[SoundId.Success] = Tones(2.6f, 2f, (0f, 392f, 0.2f), (0.16f, 494f, 0.2f), (0.32f, 587f, 0.2f), (0.5f, 784f, 0.26f));
            clips[SoundId.Rollback] = Tones(1.6f, 2.4f, (0f, 440f, 0.26f), (0.2f, 370f, 0.26f), (0.4f, 294f, 0.3f));
            clips[SoundId.Touchdown] = MakeTouchdown();
            alarmClip = Tones(1.1f, 4.5f, (0f, 740f, 0.4f), (0.2f, 932f, 0.4f));
        }

        AudioClip Make(string label, float seconds, Func<float, float> f)
        {
            var data = new float[(int)(seconds * Rate)];
            for (int i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(f(i / (float)Rate), -1f, 1f);
            var clip = AudioClip.Create(label, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        float Noise() => (float)rng.NextDouble() * 2f - 1f;

        /// <summary>Mechanical clicks: a burst of noise plus a short ring for each (time, pitch, loudness).</summary>
        AudioClip Clicks(params (float t, float hz, float amp)[] hits)
        {
            return Make("click", 0.22f, t =>
            {
                float v = 0;
                foreach (var h in hits)
                {
                    float u = t - h.t;
                    if (u < 0) continue;
                    v += h.amp * (Noise() * Mathf.Exp(-u * 700f) * 0.7f
                        + Mathf.Sin(u * h.hz * 6.283f) * Mathf.Exp(-u * 130f) * 0.55f
                        + Mathf.Sin(u * h.hz * 0.31f * 6.283f) * Mathf.Exp(-u * 60f) * 0.35f);
                }
                return v * 0.7f;
            });
        }

        /// <summary>Soft bell notes at (time, pitch, loudness).</summary>
        AudioClip Tones(float seconds, float decay, params (float t, float hz, float amp)[] notes)
        {
            return Make("tone", seconds, t =>
            {
                float v = 0;
                foreach (var n in notes)
                {
                    float u = t - n.t;
                    if (u < 0) continue;
                    float env = Mathf.Min(1f, u * 160f) * Mathf.Exp(-u * decay) * Mathf.Clamp01((seconds - t) * 12f);
                    v += n.amp * env * (Mathf.Sin(u * n.hz * 6.283f) + 0.25f * Mathf.Sin(u * n.hz * 12.566f) * Mathf.Exp(-u * 6f));
                }
                return v;
            });
        }

        AudioClip MakeEngine()
        {
            // Whole numbers of cycles in 4 seconds, so the loop has no click.
            float[] hz = { 55f, 82.5f, 110f, 165.25f, 220.5f, 331f };
            float[] amp = { 0.30f, 0.16f, 0.14f, 0.07f, 0.04f, 0.02f };
            float low = 0;
            return Seamless(Make("engine", 4.25f, t =>
            {
                float v = 0;
                for (int i = 0; i < hz.Length; i++) v += amp[i] * Mathf.Sin(6.283185f * hz[i] * t + i);
                low += (Noise() - low) * 0.02f;
                return v * (0.9f + 0.1f * Mathf.Sin(6.283185f * 0.5f * t)) + low * 1.1f;
            }));
        }

        AudioClip MakeNoise(float seconds, float smoothing, float gain)
        {
            float a = 0, b = 0;
            return Seamless(Make("wind", seconds + 0.25f, t =>
            {
                a += (Noise() - a) * smoothing;
                b += (a - b) * 0.25f;
                return b * gain * 4.5f;
            }));
        }

        AudioClip MakeRattle()
        {
            float env = 0, body = 0;
            return Seamless(Make("rattle", 4.25f, t =>
            {
                if (rng.NextDouble() < 9.0 / Rate) env = 0.4f + 0.6f * (float)rng.NextDouble();
                env *= 0.9993f;
                body += (Noise() - body) * 0.06f;
                return body * env * 2.4f;
            }));
        }

        AudioClip MakeTouchdown()
        {
            float low = 0;
            return Make("touchdown", 1.6f, t =>
            {
                low += (Noise() - low) * 0.05f;
                float thump = Mathf.Sin(6.283f * 52f * t) * Mathf.Exp(-t * 9f) * 0.8f;
                float chirp = Noise() * Mathf.Exp(-Mathf.Abs(t - 0.05f) * 28f) * 0.28f;
                return thump + chirp + low * 1.6f * Mathf.Exp(-t * 2.6f);
            });
        }

        /// <summary>Blend the last quarter second over the start so the loop point cannot be heard.</summary>
        static AudioClip Seamless(AudioClip clip)
        {
            var data = new float[clip.samples];
            clip.GetData(data, 0);
            int fade = Rate / 4, n = data.Length - fade;
            var looped = new float[n];
            Array.Copy(data, looped, n);
            for (int i = 0; i < fade; i++)
                looped[i] = Mathf.Lerp(data[n + i], data[i], i / (float)fade);
            var result = AudioClip.Create(clip.name, n, 1, Rate, false);
            result.SetData(looped, 0);
            return result;
        }
    }
}
