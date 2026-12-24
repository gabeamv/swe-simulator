using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Runs the night: when each wave comes, which computer tasks go wrong in between, what the contact writes,
/// and when the night is won. Change the "Waves" list in the Inspector to make your own night.
/// </summary>
public class NightDirector : MonoBehaviour
{
    [Serializable]
    public class Arrival { public EntryKind entry; public float afterSeconds; }

    [Serializable]
    public class TaskEvent { public TaskKind task; public EntryKind door; public float afterSeconds; }

    [Serializable]
    public class Wave
    {
        public string warning;
        public Arrival[] gunmen;
        public TaskEvent[] trouble;
    }

    [Header("Easy things to tweak")]
    public float secondsBeforeFirstWave = 26f;
    public float secondsBetweenWaves = 24f;
    [Tooltip("The next wave comes after this long, even if somebody from this one is still about.")]
    public float longestWave = 150f;
    [Tooltip("After the last ledger part is sent, a patrol needs this long to reach the house.")]
    public float patrolSeconds = 60f;
    [Tooltip("If the ledger is not finished after the last wave, one more gunman comes every this many seconds.")]
    public float reinforcementSeconds = 35f;
    public int healBetweenWaves = 35;
    public Wave[] waves;

    [Header("Things in the scene")]
    public GameManager game;
    public Gunman gunmanTemplate;
    public AmmoTin tin;

    public List<Gunman> Gunmen { get; } = new List<Gunman>();       // only the ones still standing
    public int WaveNumber { get; private set; }                     // 0 before the first wave
    public int Down { get; private set; }
    public int DrivenOff { get; private set; }
    public bool Located { get; private set; }                       // the trace succeeded: they know which room you are in
    public bool PatrolComing { get; private set; }
    public float PatrolIn { get; private set; }
    public int WavesSurvived { get; private set; }
    public float Danger { get; private set; }                       // 0 calm to 1: drives the drone and the heartbeat

    [NonSerialized] public bool scripted = true;                    // the automatic test switches the timetable off

    int stillToCome;

    public void Begin()
    {
        if (scripted) StartCoroutine(Night());
        StartCoroutine(HouseCreaks());
    }

    IEnumerator Night()
    {
        MessagesScreen m = game.computer.messages;
        yield return new WaitForSeconds(1.5f);
        m.Contact("You made it home. Good. Sit down and send me the ledger. It is the only thing that ends this.");
        yield return new WaitForSeconds(9f);
        game.computer.ledger.Unlock(1);
        m.Contact("Part 1 is open. Just type. Watch your cameras with F2.");
        yield return new WaitForSeconds(secondsBeforeFirstWave - 10.5f);

        for (int i = 0; i < waves.Length; i++)
        {
            WaveNumber = i + 1;
            bool last = i == waves.Length - 1;
            game.computer.ledger.Unlock(i + 1);
            m.System(waves[i].warning);
            game.hud.Toast("Wave " + WaveNumber + " of " + waves.Length);
            game.sound.WaveSting();
            stillToCome = waves[i].gunmen.Length;
            foreach (Arrival a in waves[i].gunmen) StartCoroutine(ArriveLater(a));
            foreach (TaskEvent t in waves[i].trouble) StartCoroutine(TroubleLater(t));

            float started = Time.time;
            if (last) break;
            while ((stillToCome > 0 || Gunmen.Count > 0) && Time.time - started < longestWave) yield return null;
            if (Gunmen.Count == 0) yield return Lull(m);
        }
        yield return LastStand(m);
    }

    IEnumerator Lull(MessagesScreen m)
    {
        WavesSurvived = WaveNumber;
        Located = false;
        yield return new WaitForSeconds(3f);
        game.house.ReseatDoors();
        game.player.Heal(healBetweenWaves);
        m.Contact(WavesSurvived == 1 ? "They will notice he is not answering. More will come. Keep sending." : "Next time they will not come one by one. Finish it.");
        yield return new WaitForSeconds(secondsBetweenWaves - 3f);
    }

    // The last wave ends when everybody is down and the ledger is sent, or when the patrol arrives.
    IEnumerator LastStand(MessagesScreen m)
    {
        float nextReinforcement = -1;
        while (true)
        {
            bool clear = stillToCome == 0 && Gunmen.Count == 0;
            if (PatrolComing)
            {
                PatrolIn -= Time.deltaTime;
                if (PatrolIn < 14f) game.sound.StartSirens();
                if (clear && PatrolIn > 6f) PatrolIn = 6f;             // nobody left: do not make the player wait
                if (PatrolIn <= 0) break;
            }
            else if (clear)
            {
                if (nextReinforcement < 0)
                {
                    nextReinforcement = Time.time + reinforcementSeconds;
                    m.Contact("I still need the rest of the ledger. They will keep coming until I have it.");
                }
                else if (Time.time > nextReinforcement)
                {
                    nextReinforcement = -1;
                    Spawn((EntryKind)UnityEngine.Random.Range(0, 3));
                    m.System("MOTION  street");
                }
            }
            yield return null;
        }
        WavesSurvived = waves.Length;
        game.Win();
    }

    IEnumerator ArriveLater(Arrival a)
    {
        yield return new WaitForSeconds(a.afterSeconds);
        stillToCome--;
        Spawn(a.entry);
        yield return new WaitForSeconds(2.5f);
        game.computer.messages.System("MOTION  " + (a.entry == EntryKind.BackDoor ? "west side path" : "front path"));
        game.sound.MotionAlert();
    }

    IEnumerator TroubleLater(TaskEvent t)
    {
        yield return new WaitForSeconds(t.afterSeconds);
        game.computer.StartTask(t.task, t.door);
    }

    /// <summary>Puts a new gunman on the street, on his way to the given entrance.</summary>
    public Gunman Spawn(EntryKind entry)
    {
        House.Entry e = game.house.Find(entry);
        Gunman g = Instantiate(gunmanTemplate, e.spawn.position, e.spawn.rotation);
        g.name = "Gunman (" + e.label + ")";
        g.gameObject.SetActive(true);
        g.Arrive(game, e);
        Gunmen.Add(g);
        return g;
    }

    // ---------- things that happen ----------

    public void GunmanDown(Gunman g)
    {
        Gunmen.Remove(g);
        Down++;
    }

    public void GunmanGivesUp(Gunman g)
    {
        DrivenOff++;
        game.computer.messages.System("LEAVING  He gave up on the " + g.EntryPoint.label + ".");
    }

    public void GunmanLeft(Gunman g) => Gunmen.Remove(g);

    public void SomeoneIsInside(Gunman g)
    {
        game.computer.messages.System("INTRUDER  inside, " + g.EntryPoint.label);
        game.sound.IntruderAlert();
    }

    public void GunmanSawPlayer() => game.sound.Spotted();

    public void TraceFinished()
    {
        Located = true;
        game.computer.messages.System("TRACED  They know which room you are in.");
    }

    public void PartSent(int part)
    {
        MessagesScreen m = game.computer.messages;
        if (part == 1)
        {
            tin.Unlock();
            m.Contact("Got part 1. Your bread tin in the kitchen is on a smart lock. I just opened it. There are rounds inside.");
        }
        else if (part == 2)
        {
            game.house.AddBattery(100);
            m.Contact("Got part 2. I sent some charge to your house battery. It is full again.");
        }
        else
        {
            PatrolComing = true;
            PatrolIn = patrolSeconds;
            m.Contact("That is all of it. A patrol is on the way. Stay alive for one more minute.");
            game.hud.Toast("Ledger sent. Survive until the patrol arrives.");
        }
    }

    /// <summary>Every sound the player makes goes through here, so gunmen inside can hear it.</summary>
    public void MakeNoise(Vector3 where, float radius)
    {
        foreach (Gunman g in Gunmen) g.Hear(where, radius);
    }

    void Update()
    {
        float goal = 0;
        foreach (Gunman g in Gunmen)
        {
            float d = Vector3.Distance(g.transform.position, game.player.transform.position);
            float near = Mathf.InverseLerp(16, 2, d) * (g.HasEntered ? 1f : 0.45f);
            goal = Mathf.Max(goal, g.Now == Gunman.State.Fight ? 1f : Mathf.Max(near, 0.2f));
        }
        Danger = Mathf.MoveTowards(Danger, game.Now == GameManager.Phase.Playing ? goal : 0, Time.deltaTime * 0.35f);
    }

    // Old houses make noises too. Not every sound is a gunman.
    IEnumerator HouseCreaks()
    {
        while (true)
        {
            yield return new WaitForSeconds(UnityEngine.Random.Range(11f, 26f));
            game.sound.Creak(new Vector3(UnityEngine.Random.Range(-2f, 7f), 2.4f, UnityEngine.Random.Range(-4f, 2f)));
        }
    }
}
