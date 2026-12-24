using UnityEngine;

/// <summary>Work lamps in the living room that pulse at full power. Gunmen in the room cover their eyes and cannot shoot.</summary>
public class Strobe : Machine
{
    public Zone zone;
    public Light[] lamps;
    public float brightness = 60, seconds = 6;
    [Tooltip("Pulses per second. Kept low on purpose: fast flashing light can make people ill.")]
    public float pulsesPerSecond = 1.6f;

    float left;
    public override bool Active => left > 0;

    protected override void Run()
    {
        left = seconds;
        game.sound.Strobe(zone.bounds.center);
    }

    protected override void Update()
    {
        base.Update();
        if (left > 0)
        {
            left -= Time.deltaTime;
            if (!Powered) left = 0;
            foreach (Enemy e in game.EnemiesIn(zone.bounds)) e.Stun(0.8f, true);
        }
        float pulse = left > 0 ? 0.35f + 0.65f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(Time.time * pulsesPerSecond * Mathf.PI * 2), 2) : 0;
        foreach (Light l in lamps) l.intensity = brightness * pulse;
    }
}
