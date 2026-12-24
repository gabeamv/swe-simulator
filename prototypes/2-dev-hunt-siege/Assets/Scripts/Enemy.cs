using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// One gunman. He walks out of the trees to a door, breaks it, searches the house room by room,
/// and hunts the player when he sees or hears them. EnemyBody does the animation.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class Enemy : MonoBehaviour
{
    public enum State { Approach, Breach, Search, Hunt, Fight, Lured, Stunned, Dead }

    [Header("Easy things to tweak")]
    public float health = 100;
    public float walkSpeed = 1.5f, huntSpeed = 2.5f;
    [Tooltip("Seconds between seeing the player and the first shot.")]
    public float reactionSeconds = 1.0f;
    public float secondsBetweenShots = 1.35f;
    public float shotDamage = 17;
    [Tooltip("How far he sees when the player is in the dark, and when the player's torch is on.")]
    public float sightDark = 8, sightLit = 16;
    [Tooltip("After this long inside, he stops searching at random and closes in.")]
    public float patience = 28;
    public bool leader;

    [Header("Parts")]
    public NavMeshAgent agent;
    public EnemyBody body;
    public Transform muzzle;
    public Light torch, muzzleFlash;
    public LineRenderer tracer;

    [System.NonSerialized] public GameManager game;
    [System.NonSerialized] public Entry entry;

    public State Now { get; private set; } = State.Approach;
    public bool Dead => Now == State.Dead;
    public bool Inside { get; private set; }
    public bool Dazzled { get; private set; }
    public Vector3 Chest => transform.position + Vector3.up * 1.2f;
    public Entry EnteredBy { get; private set; }
    public float StuckTime { get; private set; }

    readonly List<Zone> plan = new List<Zone>();
    Vector3 lastKnown, checkPos;
    float stun, alert, seenFor, shotTimer, insideTime, lookAround, repath, tracerLeft, stepCycle, checkTimer;
    bool decided;

    PlayerController Player => game.player;

    void Start()
    {
        agent.speed = walkSpeed;
        decided = leader;                    // the leader sticks to the hatch whatever the shutters do
        checkPos = transform.position;
        SetGoal(entry.outsideSpot.position);
    }

    void Update()
    {
        if (tracerLeft > 0) { tracerLeft -= Time.deltaTime; if (tracerLeft <= 0) { tracer.enabled = false; muzzleFlash.enabled = false; } }
        if (Dead) return;
        Footsteps();

        if (stun > 0)
        {
            stun -= Time.deltaTime;
            Stop();
            seenFor = 0;
            Now = State.Stunned;
            if (stun <= 0) { Dazzled = false; Now = Inside ? State.Search : State.Approach; if (!Inside) SetGoal(entry.outsideSpot.position); }
            return;
        }

        bool sees = Player.Alive && CanSee();
        if (sees)
        {
            if (alert <= 0) game.sound.Shout(Chest);
            alert = 7;
            lastKnown = Player.transform.position;
            seenFor += Time.deltaTime;
            game.TellOthers(this);
        }
        else { seenFor = Mathf.Max(0, seenFor - Time.deltaTime * 0.5f); alert -= Time.deltaTime; }

        if (Inside) { insideTime += Time.deltaTime; CheckStuck(); }

        if (sees) Fight();
        else if (!Inside) GetIn();
        else if (alert > 0) Hunt();
        else if (game.television.Active) GoToTelevision();
        else Search();
    }

    // ---------- senses ----------

    bool CanSee()
    {
        Vector3 to = Player.EyePoint - body.EyePoint;
        float range = Player.TorchOn || Player.JustFired ? sightLit : sightDark;
        if (alert > 0) range = Mathf.Max(range, 12);
        if (!Inside) range *= 0.8f;
        if (to.magnitude > range) return false;
        // Anything very close is noticed even from behind, unless the player is crouching.
        bool inFront = Vector3.Angle(transform.forward, to) < 65;
        if (!inFront && !(to.magnitude < (Player.Crouching ? 1.2f : 2.5f)) && alert <= 0) return false;
        return !Physics.Linecast(body.EyePoint, Player.EyePoint, game.sightBlockers, QueryTriggerInteraction.Ignore);
    }

    /// <summary>Called when something loud happens, or a friend shouts.</summary>
    public void Hear(Vector3 where)
    {
        if (Dead || !Inside) return;
        lastKnown = where;
        alert = Mathf.Max(alert, 6);
    }

    // ---------- outside ----------

    void GetIn()
    {
        if (game.television.Active && !decided && entry.side != Side.Hatch) SwitchTo(game.EntryAt(Side.Patio));   // the noise draws them round the house
        Vector3 to = entry.outsideSpot.position - transform.position;
        to.y = 0;

        if (Now != State.Breach)
        {
            Now = State.Approach;
            agent.speed = walkSpeed;
            Go();
            if (!decided && to.magnitude < 7)
            {
                decided = true;
                Entry easier = game.EasiestEntry(this);
                if (easier != entry) { SwitchTo(easier); return; }
            }
            if (to.magnitude < 0.9f) Now = State.Breach;
            else if (Time.time > repath) SetGoal(entry.outsideSpot.position);
            return;
        }

        if (entry.Blocked)
        {
            Stop();
            Face(entry.transform.position);
            entry.Work(Time.deltaTime);
            // A shutter came down while he was working: is there an easier way?
            if (entry.ShutterShut && Time.time > repath)
            {
                repath = Time.time + 4;
                Entry easier = game.EasiestEntry(this);
                if (easier != entry) SwitchTo(easier);
            }
            return;
        }
        Inside = true;
        EnteredBy = entry;
        Now = State.Search;
        insideTime = 0;
        checkPos = transform.position;
        MakePlan();
        SetGoal(entry.insideSpot.position);
    }

    void SwitchTo(Entry other)
    {
        if (other == entry) return;
        entry = other;
        decided = true;
        Now = State.Approach;
        SetGoal(entry.outsideSpot.position);
    }

    // ---------- inside ----------

    void MakePlan()
    {
        // Two rooms on the floor he came in on, then the cellar rooms.
        plan.Clear();
        bool cellarFirst = entry.side == Side.Hatch;
        var up = new List<Zone>(); var down = new List<Zone>();
        foreach (Zone z in game.searchZones) (z.basement ? down : up).Add(z);
        up.Sort((a, b) => Vector3.Distance(a.searchSpot.position, transform.position).CompareTo(Vector3.Distance(b.searchSpot.position, transform.position)));
        if (up.Count > 2) up.RemoveRange(2, up.Count - 2);
        plan.AddRange(cellarFirst ? down : up);
        plan.AddRange(cellarFirst ? up : down);
    }

    void Search()
    {
        Now = State.Search;
        agent.speed = walkSpeed;
        Go();
        if (insideTime > patience)
        {
            // He has worked out where the player must be.
            if (Time.time > repath) { repath = Time.time + 3; agent.SetDestination(Player.transform.position); }
            return;
        }
        if (plan.Count == 0) MakePlan();
        if (Time.time > repath) SetGoal(plan[0].searchSpot.position);
        if (Vector3.Distance(transform.position, plan[0].searchSpot.position) < 0.9f)
        {
            lookAround += Time.deltaTime;
            Stop();
            transform.Rotate(0, Mathf.Sin(lookAround * 3f) * 110 * Time.deltaTime, 0);
            if (lookAround > 2f) { lookAround = 0; plan.RemoveAt(0); if (plan.Count > 0) SetGoal(plan[0].searchSpot.position); }
        }
    }

    void Hunt()
    {
        Now = State.Hunt;
        agent.speed = huntSpeed;
        Go();
        if (Time.time > repath) SetGoal(lastKnown, 0.7f);
        if (Vector3.Distance(transform.position, lastKnown) < 0.8f)
        {
            Stop();
            transform.Rotate(0, 120 * Time.deltaTime, 0);
        }
    }

    void GoToTelevision()
    {
        Now = State.Lured;
        agent.speed = walkSpeed;
        Vector3 spot = game.television.lureSpot.position;
        if (Vector3.Distance(transform.position, spot) < 1.6f) { Stop(); Face(game.television.transform.position); return; }
        Go();
        if (Time.time > repath) SetGoal(spot);
    }

    // ---------- fighting ----------

    void Fight()
    {
        // With only his eyes past a door frame he keeps coming: he may not shoot before the player can hit him too.
        bool inTheOpen = !Physics.Linecast(Chest, Player.EyePoint, game.sightBlockers, QueryTriggerInteraction.Ignore);
        if (!Inside && !inTheOpen) { GetIn(); return; }
        Now = State.Fight;
        float distance = Vector3.Distance(Chest, Player.Chest);
        if (Inside && (distance > 6 || !inTheOpen)) { agent.speed = walkSpeed; Go(); if (Time.time > repath) SetGoal(Player.transform.position, 0.5f); }
        else Stop();
        Face(Player.transform.position);
        shotTimer -= Time.deltaTime;
        if (inTheOpen && seenFor > reactionSeconds && shotTimer <= 0) Fire(distance);
    }

    void Fire(float distance)
    {
        shotTimer = secondsBetweenShots * Random.Range(0.8f, 1.25f);
        float chance = Mathf.Lerp(0.8f, 0.3f, distance / 12f);
        if (Player.IsMoving) chance *= 0.7f;
        if (Player.Crouching) chance *= 0.8f;
        bool hit = Random.value < chance;
        Vector3 aim = Player.Chest + (hit ? Vector3.zero : Random.onUnitSphere * 0.7f);
        Vector3 from = muzzle.position, dir = (aim - from).normalized;
        Vector3 end = Physics.Raycast(from, dir, out RaycastHit wall, 40, game.sightBlockers, QueryTriggerInteraction.Ignore) && !hit ? wall.point : from + dir * (hit ? distance : 20);

        tracer.enabled = true; tracer.SetPosition(0, from); tracer.SetPosition(1, end);
        muzzleFlash.enabled = true;
        tracerLeft = 0.05f;
        body.Kick();
        game.sound.EnemyShot(from);
        if (hit) Player.Hurt(shotDamage, transform.position);
        else game.sound.Ricochet(end);
    }

    // ---------- things that happen to him ----------

    public void Damage(float amount, bool byMachine)
    {
        if (Dead) return;
        health -= amount;
        if (health <= 0) { Die(byMachine); return; }
        if (!byMachine)
        {
            body.Flinch();
            stun = Mathf.Max(stun, leader ? 0.25f : 0.55f);
            alert = 7;
            lastKnown = Player.transform.position;
        }
    }

    public void Stun(float seconds, bool dazzled = false)
    {
        if (Dead) return;
        stun = Mathf.Max(stun, leader ? seconds * 0.6f : seconds);
        Dazzled = dazzled;
    }

    public void Shove(Vector3 direction) { if (!Dead) agent.Move(direction * 0.7f); }

    public void FallTo(Vector3 where)
    {
        if (Dead) return;
        agent.Warp(where + new Vector3(Random.Range(-0.5f, 0.5f), 0, Random.Range(-0.3f, 0.5f)));
    }

    void Die(bool byMachine)
    {
        Now = State.Dead;
        Stop();
        agent.enabled = false;
        torch.intensity *= 0.35f;
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
        body.Fall();
        game.EnemyDown(this, byMachine);
    }

    /// <summary>Puts him straight into a room. Used by the automatic test.</summary>
    public void PlaceInside(Vector3 where)
    {
        agent.Warp(where);
        Inside = decided = true;
        EnteredBy = entry;
        Now = State.Search;
        MakePlan();
    }

    // ---------- moving ----------

    void SetGoal(Vector3 goal, float again = 1.2f)
    {
        repath = Time.time + again;
        if (agent.isOnNavMesh) agent.SetDestination(goal);
    }
    void Stop() { if (agent.isOnNavMesh) agent.isStopped = true; }
    void Go() { if (agent.isOnNavMesh) agent.isStopped = false; }

    void Face(Vector3 point)
    {
        Vector3 to = point - transform.position;
        to.y = 0;
        if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 260 * Time.deltaTime);
    }

    // If he has not got anywhere for a while (a machine shut a door on his route), try another room.
    void CheckStuck()
    {
        checkTimer += Time.deltaTime;
        if (Vector3.Distance(transform.position, checkPos) > 0.6f) { checkPos = transform.position; checkTimer = 0; }
        StuckTime = Now == State.Fight || Now == State.Lured || Now == State.Stunned ? 0 : checkTimer;
        if (checkTimer < 6 || Now != State.Search) return;
        checkTimer = 0;
        if (plan.Count > 0) plan.RemoveAt(0);
        repath = 0;
    }

    void Footsteps()
    {
        stepCycle += agent.velocity.magnitude * Time.deltaTime / 0.75f;
        if (stepCycle < 1) return;
        stepCycle = 0;
        game.sound.EnemyStep(transform.position, Inside, leader);
    }
}
