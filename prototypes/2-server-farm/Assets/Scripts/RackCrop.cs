using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The crop. Every rack is a small record in a list, not a GameObject, so that 700 of them stay cheap:
/// they are all drawn with GPU instancing in a couple of calls.
/// </summary>
public class RackCrop : MonoBehaviour
{
    class Rack
    {
        public Vector3 position;
        public Quaternion rotation;
        public float grow;        // 0 to 1
        public float health = 1f; // share of full yield
        public float sick;        // 0 to 1, drives the red LEDs
        public float duck;        // folds down out of the way of the tractor
        public float random;
        public bool infested;
    }

    [Header("Growth")]
    [Tooltip("Seconds from planting to a ripe rack.")]
    [SerializeField] float growSeconds = 36f;
    [SerializeField] float minimumSpacing = 0.72f;

    [Header("Bugs")]
    [Tooltip("Share of a rack's yield lost per second while bugs are on it.")]
    [SerializeField] float bugDamagePerSecond = 0.05f;
    [SerializeField] float lowestHealth = 0.2f;

    [Header("Drawing")]
    [SerializeField] Mesh rackMesh;
    [SerializeField] Material rackMaterial;
    [SerializeField] TractorController tractor;

    const int BatchSize = 500;
    static readonly int StateId = Shader.PropertyToID("_RackState");

    readonly List<Rack> racks = new List<Rack>();
    readonly Matrix4x4[] matrices = new Matrix4x4[BatchSize];
    readonly Vector4[] states = new Vector4[BatchSize];
    MaterialPropertyBlock block;

    public int Planted { get; private set; }
    public int Standing => racks.Count;
    public int Ripe { get; private set; }
    public float AverageGrowth { get; private set; }
    /// <summary>Set while the harvester header is attached, so ripe racks stand up to meet it.</summary>
    public bool HeaderInFront { get; set; }
    /// <summary>Position of the trailer axle, if one is being towed.</summary>
    public Transform Trailer { get; set; }
    public Mesh Mesh => rackMesh;
    public Material Material => rackMaterial;

    void Awake()
    {
        block = new MaterialPropertyBlock();
    }

    public bool Plant(Vector3 position, float heading)
    {
        position.y = 0.02f;
        foreach (Rack r in racks)
            if ((r.position - position).sqrMagnitude < minimumSpacing * minimumSpacing) return false;
        racks.Add(new Rack
        {
            position = position,
            rotation = Quaternion.Euler(Random.Range(-1.5f, 1.5f), heading + Random.Range(-3f, 3f), Random.Range(-1.5f, 1.5f)),
            random = Random.value,
        });
        Planted++;
        return true;
    }

    /// <summary>Takes every ripe rack inside the header's strip. Calls 'collected' with position and health.</summary>
    public int Harvest(Vector3 centre, Vector3 forward, float width, float length, System.Action<Vector3, float> collected)
    {
        int taken = 0;
        for (int i = racks.Count - 1; i >= 0; i--)
        {
            Rack r = racks[i];
            if (r.grow < 1f || !InStrip(r.position, centre, forward, width, length)) continue;
            racks.RemoveAt(i);
            collected(r.position, r.health);
            taken++;
        }
        return taken;
    }

    /// <summary>Ploughing over planted ground destroys the crop.</summary>
    public int Destroy(Vector3 centre, Vector3 forward, float width, float length)
    {
        int lost = racks.RemoveAll(r => InStrip(r.position, centre, forward, width, length));
        Planted -= lost;
        return lost;
    }

    static bool InStrip(Vector3 p, Vector3 centre, Vector3 forward, float width, float length)
    {
        Vector3 d = p - centre;
        float along = d.x * forward.x + d.z * forward.z;
        float across = d.x * forward.z - d.z * forward.x;
        return Mathf.Abs(along) < length * 0.5f && Mathf.Abs(across) < width * 0.5f;
    }

    /// <summary>Picks a rack for a bug to land on, or returns false if none is suitable.</summary>
    public bool TryPickHost(Vector3 avoid, float avoidRadius, out Vector3 position)
    {
        for (int attempt = 0; attempt < 12 && racks.Count > 0; attempt++)
        {
            Rack r = racks[Random.Range(0, racks.Count)];
            if (r.grow < 0.2f || r.infested || (r.position - avoid).sqrMagnitude < avoidRadius * avoidRadius) continue;
            position = r.position;
            return true;
        }
        position = default;
        return false;
    }

    /// <summary>Height of the rack at this spot, or -1 if it is gone.</summary>
    public float RackTop(Vector3 position)
    {
        foreach (Rack r in racks)
            if ((r.position - position).sqrMagnitude < 0.05f) return Mathf.Max(0.18f, r.grow * 1.25f) * (1f - 0.8f * r.duck);
        return -1f;
    }

    /// <summary>Called by a sitting bug every frame.</summary>
    public void Infest(Vector3 centre, float radius)
    {
        foreach (Rack r in racks)
            if ((r.position - centre).sqrMagnitude < radius * radius) r.infested = true;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        Vector3 tp = tractor.transform.position, tf = tractor.transform.forward;
        int ripe = 0;
        float growth = 0f;
        foreach (Rack r in racks)
        {
            if (!r.infested) r.grow = Mathf.Min(1f, r.grow + dt / growSeconds);
            else r.health = Mathf.Max(lowestHealth, r.health - bugDamagePerSecond * dt);
            r.sick = Mathf.MoveTowards(r.sick, r.infested ? 1f : 0f, dt * 2f);
            r.infested = false;   // bugs set this again next frame if they are still there

            // Fold racks down where the tractor or trailer passes over them.
            bool under = InStrip(r.position, tp + tf * (HeaderInFront ? 0.6f : 0.9f), tf, 2.5f, HeaderInFront ? 5.2f : 6.4f);
            if (HeaderInFront && r.grow < 1f) under |= InStrip(r.position, tp + tf * 4f, tf, 4.8f, 2.6f);
            if (Trailer != null) under |= InStrip(r.position, Trailer.position, Trailer.forward, 2.7f, 5.4f);
            r.duck = Mathf.MoveTowards(r.duck, under ? 1f : 0f, dt * (under ? 7f : 1.6f));

            if (r.grow >= 1f) ripe++;
            growth += r.grow;
        }
        Ripe = ripe;
        AverageGrowth = racks.Count == 0 ? 0f : growth / racks.Count;
        Draw();
    }

    void Draw()
    {
        var bounds = new Bounds(Vector3.zero, new Vector3(60f, 10f, 60f));
        for (int start = 0; start < racks.Count; start += BatchSize)
        {
            int count = Mathf.Min(BatchSize, racks.Count - start);
            for (int i = 0; i < count; i++)
            {
                Rack r = racks[start + i];
                float girth = Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(r.grow * 1.6f));
                var tilt = Quaternion.Euler(0f, 0f, r.duck * 14f * (r.random > 0.5f ? 1f : -1f));
                matrices[i] = Matrix4x4.TRS(r.position, r.rotation * tilt, new Vector3(girth, 1f - 0.8f * r.duck, girth));
                // Growth arrives a unit at a time (7 units), with a small pop between steps.
                float g = Mathf.Lerp(0.10f, 1f, r.grow) * 7f;
                float step = (Mathf.Floor(g) + Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((g % 1f) * 2.2f))) / 7f;
                states[i] = new Vector4(Mathf.Min(1f, step), r.grow >= 1f ? 1f : 0f, r.sick, r.random);
            }
            block.SetVectorArray(StateId, states);
            var rp = new RenderParams(rackMaterial)
            { matProps = block, worldBounds = bounds, shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On, receiveShadows = true };
            Graphics.RenderMeshInstanced(rp, rackMesh, 0, matrices, count);
        }
    }
}
