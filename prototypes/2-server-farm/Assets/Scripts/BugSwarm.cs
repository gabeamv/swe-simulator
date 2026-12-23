using UnityEngine;

/// <summary>
/// Sends a few bugs to settle on the crop. Driving past close enough scares them off.
/// </summary>
public class BugSwarm : MonoBehaviour
{
    enum State { Away, Landing, Sitting, Fleeing }

    class Bug
    {
        public Transform body;
        public State state;
        public Vector3 host, from;
        public float t, heading;
    }

    [SerializeField] RackCrop crop;
    [SerializeField] TractorController tractor;
    [Tooltip("One child object per bug. Their number is the most bugs there can be at once.")]
    [SerializeField] Transform[] bugBodies;

    [Header("Balance")]
    [SerializeField] float secondsBetweenBugs = 6f;
    [SerializeField] int racksBeforeBugs = 60;
    [Tooltip("How close the tractor must pass to clear a bug, in metres.")]
    [SerializeField] float clearRadius = 5f;
    [SerializeField] float damageRadius = 1.7f;

    Bug[] bugs;
    float timer;

    public int Cleared { get; private set; }
    public int Reported { get; private set; }
    public event System.Action<Vector3> Landed;
    public event System.Action<Vector3> Squashed;

    void Awake()
    {
        bugs = new Bug[bugBodies.Length];
        for (int i = 0; i < bugs.Length; i++)
        {
            bugs[i] = new Bug { body = bugBodies[i] };
            bugBodies[i].gameObject.SetActive(false);
        }
        timer = secondsBetweenBugs;
    }

    public int ActiveCount
    {
        get
        {
            int n = 0;
            foreach (Bug b in bugs) if (b.state == State.Sitting) n++;
            return n;
        }
    }

    /// <summary>For the minimap: position of bug i if it is on the crop.</summary>
    public bool TryGetBug(int i, out Vector3 position)
    {
        position = bugs[i].host;
        return bugs[i].state == State.Sitting;
    }
    public int Capacity => bugs.Length;

    void Update()
    {
        if (crop.Standing >= racksBeforeBugs)
        {
            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                timer = secondsBetweenBugs * Random.Range(0.7f, 1.3f);
                Send();
            }
        }
        foreach (Bug b in bugs) Tick(b);
    }

    void Send()
    {
        foreach (Bug b in bugs)
        {
            if (b.state != State.Away) continue;
            if (!crop.TryPickHost(tractor.transform.position, 9f, out b.host)) return;
            b.state = State.Landing;
            b.t = 0f;
            b.heading = Random.Range(0f, 360f);
            b.from = b.host + new Vector3(Random.Range(-9f, 9f), 7f, Random.Range(-9f, 9f));
            b.body.gameObject.SetActive(true);
            return;
        }
    }

    void Tick(Bug b)
    {
        if (b.state == State.Away) return;
        float dt = Time.deltaTime, time = Time.time;
        float top = crop.RackTop(b.host);
        Vector3 perch = b.host + Vector3.up * (Mathf.Max(top, 0.1f) + 0.05f);
        b.t += dt;
        b.body.localScale = Vector3.one;

        if (b.state == State.Landing)
        {
            float k = Mathf.SmoothStep(0f, 1f, b.t / 1.8f);
            b.body.position = Vector3.Lerp(b.from, perch, k) + new Vector3(Mathf.Sin(time * 9f), Mathf.Sin(time * 13f), Mathf.Cos(time * 8f)) * 0.25f * (1f - k);
            Vector3 d = perch - b.from;
            b.body.rotation = Quaternion.LookRotation(new Vector3(d.x, 0f, d.z + 0.01f));
            if (b.t >= 1.8f)
            {
                b.state = State.Sitting;
                Reported++;
                Landed?.Invoke(b.host);
            }
        }
        else if (b.state == State.Sitting)
        {
            crop.Infest(b.host, damageRadius);
            // Small nervous turns and a bob, as if chewing on something important.
            float twitch = Mathf.Floor(time * 1.3f + b.heading);
            float face = b.heading + Mathf.Sin(twitch * 12.9f) * 70f;
            b.body.SetPositionAndRotation(perch + Vector3.up * Mathf.Abs(Mathf.Sin(time * 7f)) * 0.03f,
                Quaternion.Slerp(b.body.rotation, Quaternion.Euler(0f, face, 0f), dt * 6f));
            Vector3 gap = b.host - (tractor.transform.position + tractor.transform.forward * 1.2f);
            bool near = gap.x * gap.x + gap.z * gap.z < clearRadius * clearRadius;
            if (near || top < 0f)
            {
                b.state = State.Fleeing;
                b.t = 0f;
                b.from = b.body.position;
                b.host = b.from + new Vector3(gap.x, 0f, gap.z).normalized * 9f + Vector3.up * 8f;
                if (near) { Cleared++; Squashed?.Invoke(b.from); }
            }
        }
        else
        {
            float k = b.t / 1.3f;
            b.body.position = Vector3.Lerp(b.from, b.host, k * k) + new Vector3(Mathf.Sin(time * 21f), 0f, Mathf.Cos(time * 17f)) * 0.2f;
            b.body.localScale = Vector3.one * Mathf.Clamp01(1.4f - k * 1.2f);
            if (k >= 1f)
            {
                b.state = State.Away;
                b.body.gameObject.SetActive(false);
            }
        }
    }
}
