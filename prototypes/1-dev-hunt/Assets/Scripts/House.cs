using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public enum EntryKind { FrontDoor, BackDoor, LivingWindow }
public enum Room { Outside, Office, Hall, Living }
public enum Machine { BoltFront, BoltBack, Floodlights, Sprinkler, Radio, Vacuum, Lights }

/// <summary>
/// The house as a machine: battery, mains power, doors, and everything the computer can switch on.
/// It also works out where people can walk (the "nav mesh") when the game starts.
/// </summary>
public class House : MonoBehaviour
{
    [Serializable]
    public class Entry
    {
        public EntryKind kind;
        public string label;
        public Transform spawn, outside, inside;
        public Door door;                    // empty for the window
        public BreakableWindow window;       // empty for the doors
    }

    [Serializable]
    public class MachineSetup
    {
        public Machine machine;
        public string label, effect;
        public float cost, cooldown;
        [NonSerialized] public float readyAt;
    }

    [Header("Easy things to tweak")]
    public float batteryAtStart = 100f;
    [Tooltip("Battery gained every second while the mains power is on.")]
    public float chargePerSecond = 0.7f;
    [Tooltip("Battery lost every second while the mains power is off.")]
    public float drainPerSecond = 0.35f;
    public float floodlightSeconds = 4.5f;
    public float sprinklerSeconds = 8f;
    public float radioSeconds = 11f;
    public float boltStunSeconds = 3.5f;
    public MachineSetup[] machines;

    [Header("Things in the scene")]
    public GameManager game;
    public Entry[] entries;
    public Door frontDoor, backDoor, officeDoor;
    public Transform[] hallSpots, livingSpots, officeSpots;
    public Transform radioSpot;
    public Light[] lamps;
    public Renderer[] lampShades;
    public Material shadeOn, shadeOff;
    public Light[] floodlights;
    public ParticleSystem[] sprinklers;
    public AudioSource sprinklerSpeaker, radioSpeaker;
    public RobotVacuum vacuum;

    public float Battery { get; private set; }
    public bool MainsOn { get; private set; } = true;
    public bool LightsWanted { get; private set; } = true;
    public bool LampsLit => LightsWanted && MainsOn;
    public bool FloodOn => Time.time < floodUntil;
    public bool SprinklerOn => Time.time < sprinklerUntil;
    public bool RadioOn => Time.time < radioUntil;

    float floodUntil = -1, sprinklerUntil = -1, radioUntil = -1;
    NavMeshDataInstance navMesh;

    void Awake()
    {
        Battery = batteryAtStart;
        BuildNavMesh();
        ApplyLamps();
    }

    void OnDestroy() => navMesh.Remove();

    // Looks at every collider on the Default layer and works out the walkable floor. Doors are on another layer, so they count as openings.
    void BuildNavMesh()
    {
        var sources = new List<NavMeshBuildSource>();
        var bounds = new Bounds(Vector3.zero, new Vector3(60, 12, 60));
        NavMeshBuilder.CollectSources(bounds, 1 << 0, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
        NavMeshBuildSettings settings = NavMesh.GetSettingsByIndex(0);
        settings.agentRadius = 0.24f;
        settings.agentHeight = 1.8f;
        settings.agentClimb = 0.2f;
        settings.overrideVoxelSize = true;
        settings.voxelSize = 0.06f;
        navMesh = NavMesh.AddNavMeshData(NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity));
    }

    void Update()
    {
        if (game.Active)
            Battery = Mathf.Clamp(Battery + (MainsOn ? chargePerSecond : -drainPerSecond) * Time.deltaTime, 0, 100);

        foreach (Light l in floodlights) l.enabled = FloodOn;
        foreach (ParticleSystem p in sprinklers)
            if (SprinklerOn != p.isEmitting) { if (SprinklerOn) p.Play(); else p.Stop(); }
        if (!SprinklerOn && sprinklerSpeaker.isPlaying) sprinklerSpeaker.Stop();
        if (!RadioOn && radioSpeaker.isPlaying) radioSpeaker.Stop();
    }

    // ---------- where is somebody? ----------

    public static Room RoomOf(Vector3 p)
    {
        if (p.x < -2.6f || p.x > 8.1f || p.z < -4.2f || p.z > 2.35f) return Room.Outside;
        if (p.x > 2.57f) return Room.Living;
        return p.z > -2.32f ? Room.Office : Room.Hall;
    }

    public static bool InGarden(Vector3 p) => p.z > 2.35f;

    public Entry Find(EntryKind kind) => Array.Find(entries, e => e.kind == kind);

    // ---------- the machines ----------

    public MachineSetup Setup(Machine m) => Array.Find(machines, x => x.machine == m);

    /// <summary>Why a machine cannot be used right now, or empty if it can.</summary>
    public string Problem(Machine m)
    {
        MachineSetup s = Setup(m);
        if (Time.time < s.readyAt) return Mathf.CeilToInt(s.readyAt - Time.time) + " s";
        if (Battery < s.cost) return "battery low";
        if (m == Machine.Lights && !MainsOn) return "no mains";
        if (m == Machine.BoltFront && !CanBolt(frontDoor)) return frontDoor.Open ? "door is open" : "lock is dead";
        if (m == Machine.BoltBack && !CanBolt(backDoor)) return backDoor.Open ? "door is open" : "lock is dead";
        if (m == Machine.Vacuum && vacuum.Busy) return "running";
        return "";
    }

    static bool CanBolt(Door d) => !d.Open && d.LockArmed;

    public bool Use(Machine m)
    {
        if (Problem(m) != "") { game.sound.Denied(); return false; }
        MachineSetup s = Setup(m);
        Battery -= s.cost;
        s.readyAt = Time.time + s.cooldown;
        game.sound.Confirm();
        List<Gunman> gunmen = game.night.Gunmen;
        switch (m)
        {
            case Machine.BoltFront: Bolt(EntryKind.FrontDoor); break;
            case Machine.BoltBack: Bolt(EntryKind.BackDoor); break;
            case Machine.Floodlights:
                floodUntil = Time.time + 9f;
                foreach (Gunman g in gunmen) if (g.CurrentRoom == Room.Outside) g.Stun(Gunman.Trouble.Blinded, floodlightSeconds);
                break;
            case Machine.Sprinkler:
                sprinklerUntil = Time.time + sprinklerSeconds;
                sprinklerSpeaker.Play();
                break;
            case Machine.Radio:
                radioUntil = Time.time + radioSeconds;
                radioSpeaker.Play();
                foreach (Gunman g in gunmen) g.Lure(radioSpot.position, radioUntil);
                break;
            case Machine.Vacuum: vacuum.Launch(); break;
            case Machine.Lights: LightsWanted = !LightsWanted; ApplyLamps(); break;
        }
        return true;
    }

    void Bolt(EntryKind kind)
    {
        Entry entry = Find(kind);
        entry.door.Bolt();
        foreach (Gunman g in game.night.Gunmen)
            if (g.IsForcing(entry)) g.Stun(Gunman.Trouble.Shocked, boltStunSeconds);
    }

    // ---------- power ----------

    public void SetMains(bool on)
    {
        MainsOn = on;
        ApplyLamps();
        game.sound.Power(on);
    }

    void ApplyLamps()
    {
        foreach (Light l in lamps) l.enabled = LampsLit;
        foreach (Renderer r in lampShades) r.sharedMaterial = LampsLit ? shadeOn : shadeOff;
    }

    public void AddBattery(float amount) => Battery = Mathf.Clamp(Battery + amount, 0, 100);

    /// <summary>After a wave the motorised doors close and lock themselves again.</summary>
    public void ReseatDoors()
    {
        foreach (Door d in new[] { frontDoor, backDoor }) d.Swing(false);
    }
}
