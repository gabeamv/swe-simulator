using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Front-mounted header that lifts ripe racks, a chute over the cab, and a tipping trailer that carries them.
/// </summary>
public class Harvester : Implement
{
    [Header("Harvester parts")]
    [SerializeField] Transform reel;
    [SerializeField] Transform intake;
    [SerializeField] Transform spout;

    [Header("Trailer")]
    [SerializeField] Transform trailer;       // origin on the ground under the axle
    [SerializeField] Transform bed;           // hinge at the back, tips up
    [SerializeField] Transform[] trailerWheels;
    [SerializeField] float drawbar = 3.9f;
    [SerializeField] float hitchOffset = -1.15f;
    [SerializeField] int fullLoad = 700;
    [SerializeField] float unloadSeconds = 5f;

    class Flying { public Vector3 from; public float t; public float health; public bool out_; public float random; }

    const int ShownRacks = 48;
    static readonly int StateId = Shader.PropertyToID("_RackState");
    readonly List<Flying> flying = new List<Flying>();
    readonly Matrix4x4[] matrices = new Matrix4x4[400];
    readonly Vector4[] states = new Vector4[400];
    MaterialPropertyBlock block;
    Vector3 trailerHome;
    Quaternion trailerHomeRotation;
    Vector3 unloadTarget;
    float reelSpeed;

    /// <summary>Racks on the trailer right now.</summary>
    public int Load { get; private set; }
    /// <summary>The same load weighted by rack health.</summary>
    public float LoadValue { get; private set; }
    public int TotalHarvested { get; private set; }
    public bool Unloading { get; private set; }
    public Transform Trailer => trailer;
    /// <summary>The back edge of the trailer, where the load comes out.</summary>
    public Vector3 TrailerRear => trailer.position - trailer.forward * 2.6f;
    public event System.Action<int> Collected;

    protected override void Awake()
    {
        base.Awake();
        block = new MaterialPropertyBlock();
        trailerHome = trailer.position;
        trailerHomeRotation = trailer.rotation;
    }

    public override void Attach(TractorController to)
    {
        base.Attach(to);
        crop.HeaderInFront = true;
        crop.Trailer = trailer;
        Vector3 hitch = HitchPoint();
        trailer.SetPositionAndRotation(hitch - to.transform.forward * drawbar, to.transform.rotation);
    }

    public override void Park()
    {
        base.Park();
        crop.HeaderInFront = false;
        crop.Trailer = null;
        trailer.SetPositionAndRotation(trailerHome, trailerHomeRotation);
    }

    Vector3 HitchPoint() => tractor.transform.position + tractor.transform.forward * hitchOffset;

    protected override void DoWork(Vector3 centre, Vector3 forward)
    {
        field.Work(FieldWork.Harvest, centre, forward, width, 0.4f);
        int n = crop.Harvest(centre, forward, width + 0.3f, 0.9f, (p, health) =>
            flying.Add(new Flying { from = p, health = health, random = Random.value }));
        if (n == 0) return;
        TotalHarvested += n;
        Collected?.Invoke(n);
    }

    void Update()
    {
        if (tractor != null)
        {
            FollowTractor();
            float goal = Lowered ? 200f + Mathf.Max(0f, tractor.Speed) * 40f : 0f;
            reelSpeed = Mathf.MoveTowards(reelSpeed, goal, Time.deltaTime * 260f);
            reel.Rotate(reelSpeed * Time.deltaTime, 0f, 0f, Space.Self);
        }
        MoveFlyingRacks();
        Draw();
    }

    /// <summary>The trailer axle is dragged behind the hitch at a fixed distance, which is how a real one tracks.</summary>
    void FollowTractor()
    {
        Vector3 hitch = HitchPoint();
        Vector3 along = hitch - trailer.position;
        along.y = 0f;
        // Do not let it fold into the tractor when reversing.
        float angle = Vector3.SignedAngle(tractor.transform.forward, along, Vector3.up);
        along = Quaternion.Euler(0f, Mathf.Clamp(angle, -75f, 75f), 0f) * tractor.transform.forward;
        Vector3 before = trailer.position;
        trailer.SetPositionAndRotation(hitch - along * drawbar, Quaternion.LookRotation(along));
        float rolled = Vector3.Dot(trailer.position - before, along);
        foreach (var w in trailerWheels) w.Rotate(rolled / 0.5f * Mathf.Rad2Deg, 0f, 0f, Space.Self);
    }

    void MoveFlyingRacks()
    {
        for (int i = flying.Count - 1; i >= 0; i--)
        {
            Flying f = flying[i];
            f.t += Time.deltaTime / (f.out_ ? 0.75f : 1.15f);
            if (f.t < 1f) continue;
            flying.RemoveAt(i);
            if (f.out_) continue;
            Load++;
            LoadValue += f.health;
        }
    }

    Vector3 FlyingPosition(Flying f)
    {
        Vector3 inBed = trailer.TransformPoint(0f, 1.7f, 0.2f);
        if (f.out_)
        {
            Vector3 start = bed.TransformPoint(f.random * 1.6f - 0.8f, 0.45f, 0.3f);
            return Vector3.Lerp(start, unloadTarget, f.t) + Vector3.up * (Mathf.Sin(f.t * Mathf.PI) * 0.25f);
        }
        // Ground, header mouth, up and over the chute, into the trailer.
        if (f.t < 0.25f) return Vector3.Lerp(f.from, intake.position, f.t / 0.25f);
        if (f.t < 0.7f) return Vector3.Lerp(intake.position, spout.position, (f.t - 0.25f) / 0.45f);
        float u = (f.t - 0.7f) / 0.3f;
        return Vector3.Lerp(spout.position, inBed, u) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * 0.35f);
    }

    /// <summary>Tips the bed and pours the racks out. Reports each delivered share as it lands.</summary>
    public void Unload(Vector3 target, System.Action<int, float> delivered, System.Action done)
    {
        if (!Unloading) StartCoroutine(UnloadRoutine(target, delivered, done));
    }

    IEnumerator UnloadRoutine(Vector3 target, System.Action<int, float> delivered, System.Action done)
    {
        Unloading = true;
        unloadTarget = target;
        while (flying.Count > 0) yield return null;
        int startLoad = Load;
        float startValue = LoadValue, tip = 0f, t = 0f, seconds = Mathf.Lerp(1.5f, unloadSeconds, (float)startLoad / fullLoad);
        while (t < 1f || tip > 0f)
        {
            tip = Mathf.MoveTowards(tip, t < 1f ? 1f : 0f, Time.deltaTime / 1.6f);
            bed.localRotation = Quaternion.Euler(-42f * Mathf.SmoothStep(0f, 1f, tip), 0f, 0f);
            if (tip > 0.6f && t < 1f)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / seconds);
                int left = Mathf.RoundToInt(startLoad * (1f - t));
                int moved = Load - left;
                if (moved > 0)
                {
                    delivered(moved, startValue * moved / startLoad);
                    for (int i = 0; i < Mathf.Min(moved, 3) && flying.Count < 60; i++)
                        flying.Add(new Flying { out_ = true, t = -Random.value * 0.25f, random = Random.value });
                }
                Load = left;
                LoadValue = startValue * left / startLoad;
            }
            yield return null;
        }
        Load = 0;
        LoadValue = 0f;
        bed.localRotation = Quaternion.identity;
        Unloading = false;
        done();
    }

    void Draw()
    {
        int n = 0;
        // The heap in the trailer: racks lying down, 4 across, 3 along, in layers.
        int shown = Load == 0 ? 0 : Mathf.Clamp(Mathf.CeilToInt((float)Load / fullLoad * ShownRacks), 1, ShownRacks);
        for (int i = 0; i < shown; i++)
        {
            int layer = i / 12, along = i / 4 % 3, across = i % 4;
            float jitter = Mathf.Repeat(i * 0.618f, 1f) - 0.5f;
            var p = new Vector3((across - 1.5f) * 0.52f, 0.30f + layer * 0.46f, 0.35f + along * 1.30f + jitter * 0.08f);
            var q = Quaternion.Euler(90f, jitter * 8f, 0f);
            Add(ref n, bed.localToWorldMatrix * Matrix4x4.TRS(p, q, new Vector3(0.95f, 0.98f, 0.95f)), 0.6f, i * 0.37f);
        }
        foreach (Flying f in flying)
        {
            if (f.t < 0f || (!f.out_ && f.t > 0.27f && f.t < 0.68f)) continue;   // waiting, or inside the chute
            float size = f.out_ ? 0.8f : Mathf.Lerp(1f, 0.62f, f.t * 4f);
            var spin = Quaternion.Euler(f.t * 160f, f.random * 360f, f.random * 60f * f.t);
            Add(ref n, Matrix4x4.TRS(FlyingPosition(f), spin, Vector3.one * size), 1f, f.random);
        }
        if (n == 0) return;
        block.SetVectorArray(StateId, states);
        var rp = new RenderParams(crop.Material)
        { matProps = block, worldBounds = new Bounds(trailer.position, Vector3.one * 40f), shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On, receiveShadows = true };
        Graphics.RenderMeshInstanced(rp, crop.Mesh, 0, matrices, n);
    }

    void Add(ref int n, Matrix4x4 m, float ripe, float random)
    {
        if (n >= matrices.Length) return;
        matrices[n] = m;
        states[n] = new Vector4(1f, ripe, 0f, Mathf.Repeat(random, 1f));
        n++;
    }
}
