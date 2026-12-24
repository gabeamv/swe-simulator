using System;
using UnityEngine;

public enum Circuit { Cameras, SlamDoor, Strobe, Television, Stairs, Kitchen, ShutterFront, ShutterBack, ShutterPatio }

/// <summary>
/// The generator can only feed a few machines at once, so the player has to choose.
/// Asking for more than it can give trips the breaker and everything goes off.
/// </summary>
public class PowerGrid : MonoBehaviour
{
    [Serializable]
    public class Line { public string name; public Circuit circuit; public int cost = 1; public bool on; }

    public GameManager game;
    public int capacity = 6;
    [Tooltip("Seconds without power after asking for too much.")]
    public float tripSeconds = 6;
    public Line[] lines;
    public Light[] houseLights;
    public Renderer[] bulbs;
    public Material deadBulb;

    /// <summary>The gang has cut the power. Even the computer is off until the generator is restarted.</summary>
    public bool Blackout { get; private set; }
    public float TripLeft { get; private set; }
    public int Trips { get; private set; }
    /// <summary>In a blackout the eyes adjust a little, so the rooms stay readable without the torch.</summary>
    public float darkVision = 2.6f;
    Color[] roomLight;
    float[] lightLevels;
    Material[] litBulbs;

    void Awake()
    {
        roomLight = new[] { RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor };
        litBulbs = Array.ConvertAll(bulbs, b => b.sharedMaterial);
        lightLevels = new float[houseLights.Length];
        for (int i = 0; i < houseLights.Length; i++) lightLevels[i] = houseLights[i].intensity;
    }

    public int Used { get { int sum = 0; foreach (Line l in lines) if (l.on) sum += l.cost; return sum; } }

    public Line Get(Circuit c) => Array.Find(lines, l => l.circuit == c);
    public bool IsOn(Circuit c) => !Blackout && TripLeft <= 0 && Get(c).on;

    public void Toggle(Circuit c)
    {
        if (Blackout || TripLeft > 0) { game.sound.Denied(); return; }
        Line line = Get(c);
        if (!line.on && Used + line.cost > capacity)
        {
            foreach (Line l in lines) l.on = false;
            TripLeft = tripSeconds;
            Trips++;
            game.sound.PowerDown();
            game.Log("power: OVERLOAD, breaker tripped. Every circuit is off.", true);
            return;
        }
        line.on = !line.on;
        game.sound.Switch();
    }

    void SetBulbs(bool lit) { for (int i = 0; i < bulbs.Length; i++) bulbs[i].sharedMaterial = lit ? litBulbs[i] : deadBulb; }

    void SetRoomLight(float times)
    {
        RenderSettings.ambientSkyColor = roomLight[0] * times;
        RenderSettings.ambientEquatorColor = roomLight[1] * times;
        RenderSettings.ambientGroundColor = roomLight[2] * times;
    }

    public void CutPower()
    {
        SetBulbs(false);
        SetRoomLight(darkVision);
        Blackout = true;
        game.sound.PowerDown();
        game.Say("They cut the power. Restart the generator, utility room upstairs.", 7);
        game.Log("power: mains and generator lost", true);
    }

    public void RestoreGenerator()
    {
        if (!Blackout) return;
        Blackout = false;
        SetBulbs(true);
        SetRoomLight(1);
        game.sound.PowerUp();
        game.Say("Power is back. Machines and computer online.", 4);
        game.Log("power: generator running");
    }

    void Update()
    {
        if (TripLeft > 0)
        {
            TripLeft -= Time.deltaTime;
            if (TripLeft <= 0) game.Log("power: breaker reset, turn circuits back on");
        }
        // House lamps die in a blackout and stutter a little now and then.
        for (int i = 0; i < houseLights.Length; i++)
        {
            float flicker = Mathf.PerlinNoise(Time.time * 7f, i * 9.7f) < 0.17f ? 0.55f : 1f;
            houseLights[i].intensity = Blackout ? 0 : lightLevels[i] * flicker;
        }
    }
}
