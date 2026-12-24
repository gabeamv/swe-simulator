using UnityEngine;

/// <summary>Soaks the kitchen floor. Harmless on its own, but water carries electricity: see LiveFloor.</summary>
public class Sprinklers : Machine
{
    public Zone zone;
    public ParticleSystem[] sprays;
    public AudioSource hiss;
    public Renderer puddle;
    public float spraySeconds = 5, wetSeconds = 14;

    float sprayLeft, wetLeft;
    public override bool Active => sprayLeft > 0;
    /// <summary>True from a moment after the water starts until the floor has drained.</summary>
    public bool Wet => wetLeft > 0 && wetLeft < wetSeconds - 1;

    protected override void Run()
    {
        sprayLeft = spraySeconds;
        wetLeft = wetSeconds;
        hiss.Play();
        foreach (ParticleSystem p in sprays) p.Play();
    }

    protected override void Update()
    {
        base.Update();
        if (wetLeft > 0) wetLeft -= Time.deltaTime;
        if (sprayLeft > 0)
        {
            sprayLeft -= Time.deltaTime;
            if (sprayLeft <= 0)
            {
                hiss.Stop();
                foreach (ParticleSystem p in sprays) p.Stop();
            }
        }
        puddle.enabled = Wet;
    }

    public override void ResetMachine() { base.ResetMachine(); wetLeft = 0; }
}
