using UnityEngine;

/// <summary>Turns the living room TV up loud. Gunmen who have not seen the player go to find out who is watching.</summary>
public class Television : Machine
{
    public Zone zone;
    public Transform lureSpot;
    public Renderer screen;
    public Material screenOn, screenOff;
    public Light glow;
    public AudioSource speaker;
    public float seconds = 14;

    float left;
    public override bool Active => left > 0;

    protected override void Run()
    {
        left = seconds;
        speaker.Play();
    }

    protected override void Update()
    {
        base.Update();
        if (left > 0)
        {
            left -= Time.deltaTime;
            if (!Powered) left = 0;
            if (left <= 0) speaker.Stop();
        }
        screen.sharedMaterial = Active ? screenOn : screenOff;
        glow.intensity = Active ? 5f + 3f * Mathf.PerlinNoise(Time.time * 6f, 0) : 0;
    }
}
