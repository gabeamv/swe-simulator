using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Runs the night: opening, then a quiet spell and an assault for each wave, then the result.</summary>
public class GameManager : MonoBehaviour
{
    public enum Phase { Title, Opening, Prepare, Assault, Won, Lost }

    [Serializable]
    public class Wave
    {
        [Tooltip("Quiet seconds before the gang attacks.")]
        public float prepareSeconds = 75;
        [Tooltip("One squad per number. Each squad picks a different side of the house.")]
        public int[] squads = { 2 };
        [Tooltip("The leader comes alone through the cellar hatch.")]
        public bool leader;
        [Tooltip("Seconds into the assault when they cut the power. 0 means never.")]
        public float blackoutAfter;
        [Tooltip("Cameras that break at the start of the quiet spell.")]
        public int brokenCameras = 1;
        public int bulletsHidden = 2;
    }

    [Header("Easy things to tweak")]
    public Wave[] waves;
    public float secondsBetweenSquads = 9, secondsBetweenGunmen = 3;
    public float healBetweenWaves = 40;

    [Header("Parts of the game")]
    public PlayerController player;
    public GameAudio sound;
    public PowerGrid power;
    public Automation automation;
    public SecurityCameras cameras;
    public CameraRepair repair;
    public RadioTap radio;
    public TaskScreen taskScreen;
    public Television television;
    public Machine[] machines;
    public Entry[] entries;
    public Zone[] zones, searchZones;
    public AmmoPickup[] pickups;
    public Transform[] spawnPoints;          // same order as the Side enum
    public Enemy gunmanPrefab, leaderPrefab;
    public LayerMask sightBlockers, bulletTargets;

    public Phase Now { get; private set; }
    public bool Playing => Now == Phase.Prepare || Now == Phase.Assault;
    public bool Paused { get; private set; }
    public int WaveIndex { get; private set; } = -1;
    public Wave CurrentWave => waves[Mathf.Clamp(WaveIndex, 0, waves.Length - 1)];
    public float PrepareLeft { get; private set; }
    public float AssaultTime { get; private set; }
    public int StillToCome { get; private set; }
    public float NightSeconds { get; private set; }

    // For the result screen.
    public int KilledByMachines { get; private set; }
    public int KilledByPistol { get; private set; }
    [NonSerialized] public int BulletsFound, TasksDone;

    [NonSerialized] public readonly List<Enemy> enemies = new List<Enemy>();
    public readonly List<Side> plannedSides = new List<Side>();
    public readonly List<string> log = new List<string>();
    public string Message { get; private set; } = "";
    float messageUntil;

    [NonSerialized] public Side[] forcedSides;     // used by the automatic test
    [NonSerialized] public bool holdClock;         // used by the automatic test
    bool blackoutDone;

    void Awake()
    {
        Time.timeScale = 1;
        AudioListener.pause = false;
    }

    // ---------- the order of the night ----------

    public void BeginOpening() { if (Now == Phase.Title) Now = Phase.Opening; }
    public void BeginNight()
    {
        if (Now != Phase.Title && Now != Phase.Opening) return;
        Log("keep.sh 4.2 started. All house nodes answered.");
        StartPrepare(0);
    }

    void StartPrepare(int index)
    {
        WaveIndex = index;
        Now = Phase.Prepare;
        PrepareLeft = CurrentWave.prepareSeconds;
        blackoutDone = false;
        foreach (Entry e in entries) e.Repair();
        foreach (Machine m in machines) m.ResetMachine();
        if (index > 0) { player.Heal(healBetweenWaves); automation.Undeploy(); }
        ChooseSides();
        radio.NewTransmission(plannedSides);
        repair.BreakCameras(CurrentWave.brokenCameras);
        HideBullets(CurrentWave.bulletsHidden);
        Say(index == 0 ? "They followed you here. Get to the computer." : index == waves.Length - 1 ? "Last group is forming up. Their boss is with them." : "Quiet, for now. Get ready.", 5);
        Log("wave " + (index + 1) + ": vehicles on the forest road, contact in about " + Mathf.RoundToInt(PrepareLeft) + "s");
    }

    void ChooseSides()
    {
        plannedSides.Clear();
        var options = new List<Side> { Side.Front, Side.Back, Side.Patio };
        for (int i = 0; i < CurrentWave.squads.Length; i++)
        {
            Side side = forcedSides != null ? forcedSides[(i + WaveIndex) % forcedSides.Length] : options[UnityEngine.Random.Range(0, options.Count)];
            options.Remove(side);
            plannedSides.Add(side);
        }
        if (CurrentWave.leader) plannedSides.Add(Side.Hatch);
    }

    void HideBullets(int total)
    {
        foreach (AmmoPickup p in pickups) p.Fill(0);
        var spots = new List<AmmoPickup>(pickups);
        while (total > 0 && spots.Count > 0)
        {
            int n = Mathf.Min(total, UnityEngine.Random.Range(1, 3)), at = UnityEngine.Random.Range(0, spots.Count);
            spots[at].Fill(n);
            spots.RemoveAt(at);
            total -= n;
        }
    }

    /// <summary>The player can call the assault early if everything is ready.</summary>
    public void SkipPrepare() { if (Now == Phase.Prepare && PrepareLeft > 3) PrepareLeft = 3; }

    IEnumerator Assault()
    {
        Now = Phase.Assault;
        AssaultTime = 0;
        StillToCome = CurrentWave.leader ? 1 : 0;
        foreach (int n in CurrentWave.squads) StillToCome += n;
        sound.Alarm();
        Say("They are here.", 3);
        Log("wave " + (WaveIndex + 1) + ": " + StillToCome + " gunmen at the tree line", true);
        for (int s = 0; s < CurrentWave.squads.Length; s++)
        {
            for (int i = 0; i < CurrentWave.squads[s]; i++)
            {
                Spawn(plannedSides[s], false);
                StillToCome--;
                yield return new WaitForSeconds(secondsBetweenGunmen);
            }
            yield return new WaitForSeconds(secondsBetweenSquads);
        }
        if (CurrentWave.leader) { Spawn(Side.Hatch, true); StillToCome--; }
    }

    public Enemy Spawn(Side side, bool asLeader)
    {
        Vector3 at = spawnPoints[(int)side].position + new Vector3(UnityEngine.Random.Range(-1.5f, 1.5f), 0, UnityEngine.Random.Range(-1.5f, 1.5f));
        Enemy e = Instantiate(asLeader ? leaderPrefab : gunmanPrefab, at, Quaternion.LookRotation(-at));
        e.game = this;
        e.entry = EntryAt(side);
        e.gameObject.SetActive(true);
        enemies.Add(e);
        return e;
    }

    void Update()
    {
        if (Message != "" && Time.time > messageUntil) Message = "";
        if (!Playing) return;
        NightSeconds += Time.deltaTime;
        if (Now == Phase.Prepare)
        {
            if (!holdClock) PrepareLeft -= Time.deltaTime;
            if (PrepareLeft <= 0) StartCoroutine(Assault());
            return;
        }
        AssaultTime += Time.deltaTime;
        if (CurrentWave.blackoutAfter > 0 && !blackoutDone && AssaultTime > CurrentWave.blackoutAfter) { blackoutDone = true; power.CutPower(); }
        if (StillToCome == 0 && EnemiesLeft == 0) WaveOver();
    }

    public int EnemiesLeft { get { int n = 0; foreach (Enemy e in enemies) if (!e.Dead) n++; return n; } }

    void WaveOver()
    {
        Log("wave " + (WaveIndex + 1) + " is over. Locks re-engaged.");
        sound.WaveClear();
        foreach (Enemy e in enemies) Destroy(e.gameObject, 12);
        enemies.Clear();
        if (WaveIndex + 1 < waves.Length) StartPrepare(WaveIndex + 1);
        else { StopAllCoroutines(); Now = Phase.Won; }
    }

    public void PlayerDied()
    {
        if (!Playing) return;
        StopAllCoroutines();
        Now = Phase.Lost;
        sound.PowerDown();
    }

    // ---------- things the gunmen ask ----------

    public Entry EntryAt(Side side) => Array.Find(entries, e => e.side == side);

    /// <summary>The entry this gunman could get through soonest, counting the walk around the house.</summary>
    public Entry EasiestEntry(Enemy who)
    {
        Entry best = who.entry;
        float bestTime = float.MaxValue;
        foreach (Entry e in entries)
        {
            float walk = Vector3.Distance(who.transform.position, e.outsideSpot.position) * 1.3f / who.walkSpeed;
            float time = walk + e.TimeToBreak + (e == who.entry ? 0 : 2);
            if (time < bestTime) { bestTime = time; best = e; }
        }
        return best;
    }

    public List<Enemy> EnemiesIn(Bounds area) => enemies.FindAll(e => !e.Dead && area.Contains(e.Chest));

    /// <summary>Something loud happened. Everyone indoors within range goes to look.</summary>
    public void Noise(Vector3 where, float range)
    {
        foreach (Enemy e in enemies)
        {
            Vector3 gap = e.transform.position - where;
            gap.y *= 2;                                   // floors muffle sound
            if (gap.magnitude < range) e.Hear(where);
        }
    }

    public void TellOthers(Enemy from)
    {
        foreach (Enemy e in enemies)
            if (e != from && Vector3.Distance(e.transform.position, from.transform.position) < 7) e.Hear(player.transform.position);
    }

    public void EntryBroken(Entry entry) => Say(entry.displayName + " is open", 2.5f);

    public void EnemyDown(Enemy e, bool byMachine)
    {
        if (byMachine) KilledByMachines++; else KilledByPistol++;
        sound.BodyFall(e.transform.position);
        Log("contact down" + (byMachine ? " (machine)" : ""));
    }

    // ---------- messages ----------

    public void Say(string text, float seconds = 2.5f) { Message = text; messageUntil = Time.time + seconds; }

    /// <summary>Adds a line to the log at the bottom of the computer screen.</summary>
    public void Log(string text, bool important = false)
    {
        int s = Mathf.FloorToInt(NightSeconds);
        log.Add("<color=#5f7a6c>" + (s / 60).ToString("00") + ":" + (s % 60).ToString("00") + "</color>  " + (important ? "<color=#ff9a4a>" + text + "</color>" : text));
        if (log.Count > 40) log.RemoveAt(0);
        if (important && sound != null) sound.Beep();
    }

    // ---------- menus ----------

    public void SetPaused(bool pause)
    {
        if (!Playing) return;
        Paused = pause;
        Time.timeScale = pause ? 0 : 1;
        AudioListener.pause = pause;
    }

    public void Restart()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void Quit() => Application.Quit();
}
