using UnityEngine;
using UnityEngine.AI;

/// <summary>Drives out of its dock to the nearest gunman in the house and trips him up.</summary>
[RequireComponent(typeof(NavMeshAgent))]
public class RobotVacuum : MonoBehaviour
{
    public GameManager game;
    public AudioSource motor;
    public Light beacon;
    public float tripSeconds = 5f;
    public float giveUpSeconds = 14f;

    public bool Busy { get; private set; }

    NavMeshAgent agent;
    Vector3 dock;
    Quaternion dockTurn;
    float until;
    bool goingHome;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.enabled = false;             // the floor map is made by House.Awake, so wait for Start
        dock = transform.position;
        dockTurn = transform.rotation;
    }

    void Start()
    {
        agent.enabled = true;
        beacon.enabled = false;
    }

    public void Launch()
    {
        Busy = true;
        goingHome = false;
        until = Time.time + giveUpSeconds;
        beacon.enabled = true;
        motor.Play();
    }

    void Update()
    {
        if (!Busy) return;
        if (goingHome)
        {
            if (agent.pathPending || agent.remainingDistance > 0.2f) return;
            Busy = false;
            beacon.enabled = false;
            motor.Stop();
            transform.rotation = dockTurn;
            return;
        }

        Gunman target = Nearest();
        if (target != null)
        {
            agent.SetDestination(target.transform.position);
            Vector3 gap = target.transform.position - transform.position;
            gap.y = 0;
            if (gap.magnitude < 0.6f)
            {
                target.Stun(Gunman.Trouble.Tripped, tripSeconds);
                GoHome();
            }
        }
        if (Time.time > until) GoHome();
    }

    void GoHome()
    {
        goingHome = true;
        agent.SetDestination(dock);
    }

    // The office door stops the vacuum when it is closed.
    Gunman Nearest()
    {
        Gunman best = null;
        float bestDistance = 99;
        foreach (Gunman g in game.night.Gunmen)
        {
            if (g.Dead || g.CurrentRoom == Room.Outside || g.CurrentRoom == Room.Office && !game.house.officeDoor.Open) continue;
            float d = Vector3.Distance(g.transform.position, transform.position);
            if (d < bestDistance) { bestDistance = d; best = g; }
        }
        return best;
    }
}
