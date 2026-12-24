using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// One of the Tollmen. He walks to a door or window, forces it, searches the rooms with a torch,
/// and shoots when he is sure that he sees the player.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class Gunman : MonoBehaviour
{
    public enum State { Approach, Breach, Climb, Search, Investigate, Lured, Fight, Stunned, Leaving, Dead }
    public enum Trouble { Hit, Blinded, Shocked, Tripped, Soaked }

    [Header("Easy things to tweak")]
    [Tooltip("Body shots needed to stop him. A head shot always does.")]
    public int bodyHits = 2;
    public float outsideSpeed = 1.7f, searchSpeed = 1.25f, chaseSpeed = 2.3f;
    [Tooltip("Seconds to force a working lock.")]
    public float forceLockSeconds = 21f;
    [Tooltip("Seconds to open a door when its lock is dead.")]
    public float deadLockSeconds = 2.5f;
    public float smashWindowSeconds = 12f;
    [Tooltip("After this many hits from house machines while still outside, he gives up and walks away.")]
    public int nerve = 4;
    [Tooltip("Seconds between seeing the player and the first shot.")]
    public float aimSeconds = 1.15f;
    public float secondsBetweenShots = 1.3f;
    public int damage = 34;
    [Range(0, 1)] public float hitChanceClose = 0.8f, hitChanceFar = 0.35f;

    [Header("How far he sees the player, in metres")]
    public float sightInLight = 9f;
    public float sightInDark = 2.6f, sightCrouchedInDark = 1.3f, sightInTorchBeam = 7f, sightCrouchedInBeam = 2.6f;

    [Header("Parts")]
    public GunmanLook look;
    public Transform eyes;
    public Light torch;
    public AudioSource feet, voice;
    public AudioLowPassFilter feetMuffle, voiceMuffle;
    public Collider headCollider;
    public Collider[] bodyColliders;
    public SearchableBody body;

    [System.NonSerialized] public GameManager game;

    public State Now { get; private set; }
    public bool Dead => Now == State.Dead;
    public Room CurrentRoom => House.RoomOf(transform.position);
    public House.Entry EntryPoint { get; private set; }
    public bool HasEntered { get; private set; }
    public Trouble LastTrouble { get; private set; }
    public bool SeesPlayerNow { get; private set; }

    /// <summary>Only the first few layers matter for sight and bullets: walls and furniture, and doors.</summary>
    public const int SolidLayers = 1 << 0 | 1 << 9;

    NavMeshAgent agent;
    State afterStun;
    float stunnedUntil, waitUntil, awareness, lostFor, nextShot, stepDistance, rattleAt, lureUntil, windowWork, doorWait, soakedAt = -99;
    int hitsTaken, scares;
    Vector3 lastKnown, lurePoint, lastPosition;
    readonly Queue<Vector3> route = new Queue<Vector3>();
    float baseYaw;

    public void Arrive(GameManager g, House.Entry entry)
    {
        game = g;
        EntryPoint = entry;
        agent = GetComponent<NavMeshAgent>();
        agent.enabled = true;
        agent.Warp(entry.spawn.position);
        agent.speed = outsideSpeed;
        agent.SetDestination(entry.outside.position);
        lastPosition = transform.position;
        Now = State.Approach;
    }

    public bool IsForcing(House.Entry entry) =>
        EntryPoint == entry && !HasEntered && (Now == State.Breach || Now == State.Stunned && afterStun == State.Breach);

    // ---------- every frame ----------

    void Update()
    {
        if (Dead || game == null) return;
        if (game.Now != GameManager.Phase.Playing) { if (agent.enabled) agent.isStopped = true; return; }

        LookForPlayer();
        if (game.house.SprinklerOn && House.InGarden(transform.position) && Time.time > soakedAt + 9f && Now != State.Climb)
        {
            soakedAt = Time.time;
            Stun(Trouble.Soaked, game.house.sprinklerSeconds - 1f);
        }

        switch (Now)
        {
            case State.Approach: Approach(); break;
            case State.Breach: Breach(); break;
            case State.Search: Search(); break;
            case State.Investigate: Investigate(); break;
            case State.Lured: BeLured(); break;
            case State.Fight: Fight(); break;
            case State.Leaving: if (Arrived(0.6f)) { game.night.GunmanLeft(this); Destroy(gameObject); } break;
            case State.Stunned: if (Time.time > stunnedUntil) Recover(); break;
        }
        Footsteps();
        Muffle();
    }

    // ---------- getting in ----------

    void Approach()
    {
        if (!Arrived(0.35f)) return;
        Now = State.Breach;
        rattleAt = Time.time + 0.6f;
    }

    void Breach()
    {
        Door door = EntryPoint.door;
        if (door != null && door.Open || door == null && EntryPoint.window.Broken && windowWork > 0) { StartEntering(); return; }
        Face(EntryPoint.inside.position);
        look.Working = true;
        float haste = game.night.Located ? 1.35f : 1f;
        if (door != null)
        {
            if (Time.time > rattleAt) { door.Rattle(); rattleAt = Time.time + (door.LockArmed ? 1.5f : 0.7f); }
            door.Force(Time.deltaTime * haste / (door.LockArmed ? forceLockSeconds : deadLockSeconds));
        }
        else
        {
            windowWork += Time.deltaTime * haste;
            if (Time.time > rattleAt) { EntryPoint.window.Hit(); rattleAt = Time.time + smashWindowSeconds / 3f / haste; }
        }
    }

    void StartEntering()
    {
        look.Working = false;
        Now = State.Climb;
        StartCoroutine(Enter());
    }

    // Steps over the threshold, or climbs over the window sill.
    IEnumerator Enter()
    {
        agent.enabled = false;
        bool window = EntryPoint.door == null;
        Vector3 from = transform.position, to = EntryPoint.inside.position;
        look.Climbing = window;
        for (float t = 0; t < 1; t += Time.deltaTime / (window ? 1.6f : 1.1f))
        {
            if (Dead) yield break;
            Vector3 p = Vector3.Lerp(from, to, t);
            if (window) p.y += Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * 0.75f;
            transform.position = p;
            Face(to + (to - from));
            yield return null;
        }
        if (Dead) yield break;
        look.Climbing = false;
        transform.position = to;
        agent.enabled = true;
        agent.Warp(to);
        HasEntered = true;
        if (Now != State.Climb) yield break;
        PlanRoute();
        Now = State.Search;
        game.night.SomeoneIsInside(this);
    }

    /// <summary>Used by the automatic test: skip the way in and start searching from here.</summary>
    public void PlaceInside(Vector3 where)
    {
        agent.Warp(where);
        lastPosition = where;
        HasEntered = true;
        PlanRoute();
        Now = State.Search;
    }

    // ---------- searching ----------

    void PlanRoute()
    {
        route.Clear();
        House h = game.house;
        if (game.night.Located) Add(h.officeSpots);             // the trace told them which room
        if (EntryPoint.kind == EntryKind.FrontDoor) { Add(h.hallSpots); Add(h.officeSpots); Add(h.livingSpots); }
        else { Add(h.livingSpots); Add(h.hallSpots); Add(h.officeSpots); }
        NextSpot();
    }

    void Add(Transform[] spots) { foreach (Transform t in spots) route.Enqueue(t.position); }

    void NextSpot()
    {
        if (route.Count == 0) { PlanRoute(); return; }
        waitUntil = 0;
        Go(route.Dequeue(), searchSpeed);
    }

    void Search()
    {
        if (!agent.enabled) return;
        if (WaitForDoor()) return;
        if (game.night.Located && !headingToOffice) { headingToOffice = true; PlanRoute(); return; }
        if (!Arrived(0.3f)) return;
        if (LookAround(2.4f)) NextSpot();
    }
    bool headingToOffice;

    void Investigate()
    {
        if (WaitForDoor()) return;
        if (!Arrived(0.5f)) return;
        if (LookAround(3f)) { Now = State.Search; waitUntil = 0; NextSpot(); }
    }

    void BeLured()
    {
        if (WaitForDoor()) return;
        if (Time.time > lureUntil) { Now = State.Search; waitUntil = 0; NextSpot(); return; }
        if (Arrived(0.6f)) Face(game.house.radioSpeaker.transform.position);
    }

    // Stands still and sweeps the torch from side to side. Returns true when he is done.
    bool LookAround(float seconds)
    {
        if (waitUntil == 0) { waitUntil = Time.time + seconds; baseYaw = transform.eulerAngles.y; }
        float k = 1 - (waitUntil - Time.time) / seconds;
        transform.rotation = Quaternion.Euler(0, baseYaw + Mathf.Sin(k * Mathf.PI * 2) * 75f, 0);
        return Time.time > waitUntil;
    }

    // The office door is the only inside door. He stops in front of it, turns the handle, then goes on.
    bool WaitForDoor()
    {
        Door d = game.house.officeDoor;
        if (d.Open) { doorWait = 0; return false; }
        bool goalInOffice = House.RoomOf(agent.destination) == Room.Office, meInOffice = CurrentRoom == Room.Office;
        Vector3 gap = d.transform.position - transform.position;
        gap.y = 0;
        if (goalInOffice == meInOffice || gap.magnitude > 1f) { doorWait = 0; return false; }
        if (doorWait == 0) { doorWait = 1.5f; agent.isStopped = true; d.Rattle(); }
        doorWait -= Time.deltaTime;
        Face(d.transform.position);
        if (doorWait > 0) return true;
        doorWait = 0;
        agent.isStopped = false;
        d.Swing(true);
        return false;
    }

    // ---------- hearing ----------

    /// <summary>Something made a noise. He only cares when he is in the house and not already busy.</summary>
    public void Hear(Vector3 where, float radius)
    {
        if (!HasEntered || Now != State.Search && Now != State.Investigate && Now != State.Lured) return;
        if (Vector3.Distance(where, transform.position) > radius) return;
        if (Now != State.Investigate) Say(game.sound.huh);
        Now = State.Investigate;
        waitUntil = 0;
        Go(where, searchSpeed * 1.25f);
    }

    public void Lure(Vector3 where, float until)
    {
        if (!HasEntered || Now != State.Search && Now != State.Investigate) return;
        Say(game.sound.huh);
        Now = State.Lured;
        lureUntil = until;
        waitUntil = 0;
        Go(where, searchSpeed * 1.3f);
    }

    // ---------- seeing ----------

    void LookForPlayer()
    {
        SeesPlayerNow = Now != State.Climb && (Now != State.Stunned || LastTrouble == Trouble.Hit) && CanSee();
        if (Now == State.Fight || Now == State.Stunned || Now == State.Climb) return;
        float distance = Vector3.Distance(eyes.position, game.player.Eyes);
        awareness = Mathf.Clamp01(awareness + (SeesPlayerNow ? Time.deltaTime / (0.3f + distance * 0.07f) : -Time.deltaTime * 0.5f));
        if (awareness >= 1) StartFight();
    }

    bool CanSee()
    {
        PlayerController p = game.player;
        Vector3 to = p.Eyes - eyes.position;
        float distance = to.magnitude;
        float range = p.LitUp ? sightInLight : p.Crouched ? sightCrouchedInDark : sightInDark;
        float angle = Vector3.Angle(transform.forward, new Vector3(to.x, 0, to.z));
        if (torch.enabled && angle < 26f) range = Mathf.Max(range, p.Crouched && !p.LitUp ? sightCrouchedInBeam : sightInTorchBeam);
        if (Now == State.Fight) range = Mathf.Max(range * 1.5f, 5f);
        if (distance > range || angle > (distance < 1.2f ? 120f : 70f)) return false;
        return Clear(p.Eyes) || Clear(p.Chest);
    }

    bool Clear(Vector3 point) => !Physics.Linecast(eyes.position, point, SolidLayers, QueryTriggerInteraction.Ignore);

    // ---------- fighting ----------

    void StartFight()
    {
        if (!HasEntered) return;                    // from outside he just hurries with the door
        Now = State.Fight;
        awareness = 1;
        lostFor = 0;
        lastKnown = game.player.transform.position;
        nextShot = Time.time + aimSeconds;
        Say(game.sound.shout);
        game.night.GunmanSawPlayer();
    }

    void Fight()
    {
        if (WaitForDoor()) return;
        if (SeesPlayerNow)
        {
            lostFor = 0;
            lastKnown = game.player.transform.position;
            float distance = Vector3.Distance(transform.position, lastKnown);
            look.Aiming = true;
            Face(lastKnown);
            if (distance > 4.5f) Go(lastKnown, searchSpeed); else agent.isStopped = true;
            if (Time.time > nextShot) Shoot(distance);
            return;
        }
        lostFor += Time.deltaTime;
        nextShot = Mathf.Max(nextShot, Time.time + aimSeconds * 0.6f);
        if (lostFor < 0.7f) return;
        look.Aiming = false;
        Go(lastKnown, chaseSpeed);
        if (!Arrived(0.5f) && lostFor < 8f) return;
        awareness = 0.4f;
        Now = State.Investigate;
        waitUntil = 0;
    }

    void Shoot(float distance)
    {
        nextShot = Time.time + secondsBetweenShots * Random.Range(0.85f, 1.2f);
        look.Fire();
        voice.PlayOneShot(game.sound.gunmanShot, 1f);
        float chance = Mathf.Lerp(hitChanceClose, hitChanceFar, Mathf.InverseLerp(2f, 8f, distance));
        if (game.player.Speed > 1.5f) chance -= 0.25f;
        if (game.player.Crouched) chance -= 0.1f;
        if (Random.value < chance) game.player.Hurt(damage, transform.position);
        else game.sound.BulletWhiz();
    }

    // ---------- trouble ----------

    /// <summary>A machine or a bullet stops him for a while.</summary>
    public void Stun(Trouble trouble, float seconds)
    {
        if (Dead || Now == State.Climb) return;
        if (Now != State.Stunned) afterStun = Now;
        if (!HasEntered && trouble != Trouble.Hit) scares++;
        Now = State.Stunned;
        LastTrouble = trouble;
        stunnedUntil = Time.time + seconds;
        if (agent.enabled) agent.isStopped = true;
        look.Aiming = false;
        look.Working = false;
        look.SetTrouble(trouble);
        Say(trouble == Trouble.Hit ? game.sound.hurt : game.sound.grunt);
    }

    void Recover()
    {
        look.ClearTrouble();
        agent.isStopped = false;
        Now = afterStun;
        if (!HasEntered && scares >= nerve) { Leave(); return; }
        if (Now == State.Breach) rattleAt = Time.time + 0.5f;
        if (Now == State.Fight) { nextShot = Time.time + aimSeconds * 0.8f; lostFor = 0; }
    }

    // The machines were too much for him: back to the street.
    void Leave()
    {
        if (Now != State.Leaving) game.night.GunmanGivesUp(this);
        Now = State.Leaving;
        Go(EntryPoint.spawn.position, chaseSpeed);
    }

    /// <summary>A bullet from the player's pistol.</summary>
    public void TakeHit(Collider part)
    {
        if (Dead) return;
        hitsTaken += part == headCollider ? bodyHits : 1;
        if (hitsTaken >= bodyHits) { Die(); return; }
        if (Now == State.Climb) return;
        if (HasEntered) { afterStun = State.Fight; lastKnown = game.player.transform.position; awareness = 1; Now = State.Stunned; }
        Stun(Trouble.Hit, 0.9f);
    }

    void Die()
    {
        Now = State.Dead;
        StopAllCoroutines();
        if (transform.position.y > 0.05f) transform.position = new Vector3(transform.position.x, 0, transform.position.z);
        agent.enabled = false;
        SeesPlayerNow = false;
        look.Die();
        torch.intensity *= 0.35f;
        Say(game.sound.fall);
        headCollider.enabled = false;
        foreach (Collider c in bodyColliders) c.enabled = false;
        game.player.interactables.Add(body);
        game.night.GunmanDown(this);
    }

    // ---------- small helpers ----------

    void Go(Vector3 where, float speed)
    {
        if (!agent.enabled) return;
        agent.speed = speed;
        agent.isStopped = false;
        agent.SetDestination(where);
    }

    bool Arrived(float within) => agent.enabled && !agent.pathPending && agent.remainingDistance <= within;

    void Face(Vector3 where)
    {
        Vector3 to = where - transform.position;
        to.y = 0;
        if (to.sqrMagnitude < 0.01f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 260f);
    }

    void Say(AudioClip clip)
    {
        voice.pitch = Random.Range(0.92f, 1.06f);
        voice.PlayOneShot(clip, 0.9f);
    }

    void Footsteps()
    {
        Vector3 moved = transform.position - lastPosition;
        lastPosition = transform.position;
        moved.y = 0;
        look.Speed = moved.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
        stepDistance += moved.magnitude;
        if (stepDistance < 0.72f || moved.magnitude > 1f) return;
        stepDistance = 0;
        feet.pitch = Random.Range(0.9f, 1.05f);
        feet.PlayOneShot(CurrentRoom == Room.Outside ? game.sound.RandomGravelStep() : game.sound.RandomBootStep(), 1f);
    }

    // Walls make him sound dull, so you can tell the next room from this one.
    void Muffle()
    {
        Room mine = CurrentRoom, yours = House.RoomOf(game.player.transform.position);
        float cutoff = 20000;
        if (mine != yours) cutoff = mine == Room.Outside ? 1100 : yours == Room.Office && !game.house.officeDoor.Open ? 900 : 3200;
        feetMuffle.cutoffFrequency = voiceMuffle.cutoffFrequency = Mathf.Lerp(feetMuffle.cutoffFrequency, cutoff, Time.deltaTime * 6f);
    }
}
