using UnityEngine;

/// <summary>
/// Drives the tractor. The physics is a simple "bicycle" model: the rear axle rolls forward, the front wheels
/// decide how fast it turns. A Rigidbody carries the result so that walls and fences still stop you.
/// The object's origin sits on the ground under the rear axle.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class TractorController : MonoBehaviour
{
    [Header("Speed (metres per second; multiply by 3.6 for km/h)")]
    [SerializeField] float roadSpeed = 9f;
    [SerializeField] float workSpeed = 6f;
    [SerializeField] float reverseSpeed = 3.4f;
    [SerializeField] float acceleration = 3.2f;
    [SerializeField] float brakePower = 7f;
    [SerializeField] float rollingDrag = 1.6f;

    [Header("Steering")]
    [SerializeField] float wheelBase = 2.45f;
    [Tooltip("Sharpest wheel angle when slow. Bigger = tighter headland turns.")]
    [SerializeField] float slowSteerAngle = 50f;
    [SerializeField] float fastSteerAngle = 15f;
    [SerializeField] float steerSpeed = 75f;
    [SerializeField] float steerReturnSpeed = 110f;
    [Tooltip("Gently straightens the tractor along the rows when you let go of the steering. 0 = off.")]
    [SerializeField] float rowAssist = 1.4f;

    [Header("Moving parts")]
    [SerializeField] Transform body;
    [SerializeField] Transform[] frontSteer;
    [SerializeField] Transform[] frontWheels;
    [SerializeField] Transform[] rearWheels;
    [SerializeField] Transform steeringWheel;
    [SerializeField] float frontRadius = 0.58f;
    [SerializeField] float rearRadius = 0.86f;
    [SerializeField] Transform rearHitch;
    [SerializeField] Transform frontHitch;

    [Header("Effects")]
    [SerializeField] ParticleSystem wheelDust;
    [SerializeField] ParticleSystem exhaust;

    static readonly float[] gearTopSpeed = { 1.9f, 3.7f, 5.8f, 8.9f };
    static readonly int TractorPosId = Shader.PropertyToID("_TractorPos");
    static readonly int TractorForwardId = Shader.PropertyToID("_TractorForward");

    Rigidbody rb;
    float throttle, lastSpeed, travelled, shiftTimer;
    float pitch, pitchVelocity, roll, rollVelocity;

    public float Speed { get; private set; }
    public float SteerAngle { get; private set; }
    public float Throttle => throttle;
    /// <summary>0 = idle, 1 = flat out. Drives the engine sound.</summary>
    public float Revs { get; private set; }
    public int Gear { get; private set; } = 1;
    /// <summary>True while an implement is in the ground: the engine works harder and top speed drops.</summary>
    public bool UnderLoad { get; set; }
    /// <summary>Set by the game director: -1 to 1.</summary>
    public float DriveInput { get; set; }
    public float SteerInput { get; set; }
    public Transform RearHitch => rearHitch;
    public Transform FrontHitch => frontHitch;
    public Transform Body => body;
    public Vector3 Position => rb.position;
    public Quaternion Rotation => rb.rotation;
    public float MaxSteer => Mathf.Lerp(slowSteerAngle, fastSteerAngle, Mathf.InverseLerp(2.5f, roadSpeed, Mathf.Abs(Speed)));

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.centerOfMass = Vector3.zero;
        // Keep the turning axis upright. Left to itself Unity tilts it to suit the off-centre collider and the tractor rolls over.
        rb.inertiaTensorRotation = Quaternion.identity;
        rb.inertiaTensor = Vector3.one * 18000f;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        Vector3 forward = rb.rotation * Vector3.forward;
        // Start from what the body is really doing, so hitting a fence costs you your speed.
        float v = Vector3.Dot(rb.linearVelocity, forward);

        // The engine takes a moment to spool up, but the brakes answer at once.
        bool changingDirection = DriveInput * throttle < 0f || DriveInput == 0f || DriveInput * v < -0.1f;
        throttle = Mathf.MoveTowards(throttle, DriveInput, dt * (changingDirection ? 9f : 2.2f));
        float limit = UnderLoad ? workSpeed : roadSpeed;
        if (throttle > 0.01f && v > -0.15f)
        {
            if (v < limit) v += acceleration * throttle * Mathf.Clamp01(1.15f - v / limit) * 1.4f * dt;
            else v = Mathf.MoveTowards(v, limit, 3f * dt);
        }
        else if (throttle < -0.01f && v < 0.15f) v = Mathf.MoveTowards(v, reverseSpeed * throttle, acceleration * 0.8f * dt);
        else if (Mathf.Abs(throttle) > 0.01f) v = Mathf.MoveTowards(v, 0f, brakePower * Mathf.Abs(throttle) * dt);
        else v = Mathf.MoveTowards(v, 0f, (UnderLoad ? rollingDrag * 2.2f : rollingDrag) * dt);

        float target = SteerInput * MaxSteer;
        bool steering = Mathf.Abs(SteerInput) > 0.05f;
        if (!steering && UnderLoad && v > 1f) target = RowAssistAngle();
        float rate = Mathf.Abs(target) < Mathf.Abs(SteerAngle) || target * SteerAngle < 0f ? steerReturnSpeed : steerSpeed;
        SteerAngle = Mathf.MoveTowards(SteerAngle, target, rate * dt);

        float yawRate = v * Mathf.Tan(SteerAngle * Mathf.Deg2Rad) / wheelBase;
        rb.angularVelocity = new Vector3(0f, yawRate, 0f);
        rb.linearVelocity = forward * v;

        Speed = v;
        travelled += Mathf.Abs(v) * dt;
        UpdateEngine(dt);
        UpdateSuspension(dt, (v - lastSpeed) / dt, yawRate * v);
        lastSpeed = v;
    }

    float RowAssistAngle()
    {
        float heading = rb.rotation.eulerAngles.y;
        float error = Mathf.DeltaAngle(heading, Mathf.Round(heading / 90f) * 90f);
        return Mathf.Abs(error) < 7f ? Mathf.Clamp(error * rowAssist, -5f, 5f) : 0f;
    }

    void UpdateEngine(float dt)
    {
        float speed = Mathf.Abs(Speed);
        shiftTimer -= dt;
        if (shiftTimer <= 0f)
        {
            if (Gear < gearTopSpeed.Length && speed > gearTopSpeed[Gear - 1] * 0.97f) { Gear++; shiftTimer = 0.7f; }
            else if (Gear > 1 && speed < gearTopSpeed[Gear - 2] * 0.8f) { Gear--; shiftTimer = 0.5f; }
        }
        float inGear = Mathf.Clamp01(speed / gearTopSpeed[Gear - 1]);
        float goal = 0.12f * Mathf.Abs(throttle) + 0.72f * inGear * Mathf.Lerp(0.75f, 1f, Mathf.Abs(throttle)) + (UnderLoad ? 0.14f : 0f);
        Revs = Mathf.Lerp(Revs, Mathf.Clamp01(goal), 1f - Mathf.Exp(-dt * 5f));
    }

    /// <summary>The cab rocks on its springs: back when pulling away, forward when braking, and over bumps.</summary>
    void UpdateSuspension(float dt, float accel, float sideways)
    {
        float rough = FieldGrid.Contains(rb.position, 1f) ? 1f : 0.45f;
        rough *= Mathf.Clamp01(Mathf.Abs(Speed) / 3f);
        float bumpA = (Mathf.PerlinNoise(travelled * 0.9f, 3.3f) - 0.5f) * 2.6f * rough;
        float bumpB = (Mathf.PerlinNoise(travelled * 1.1f, 9.7f) - 0.5f) * 3.4f * rough;
        float pitchGoal = Mathf.Clamp(-accel * 0.55f, -3f, 3f) + bumpA;
        float rollGoal = Mathf.Clamp(sideways * 0.45f, -3.5f, 3.5f) + bumpB;
        pitchVelocity += ((pitchGoal - pitch) * 70f - pitchVelocity * 9f) * dt;
        rollVelocity += ((rollGoal - roll) * 60f - rollVelocity * 8f) * dt;
        pitch += pitchVelocity * dt;
        roll += rollVelocity * dt;
    }

    void Update()
    {
        body.localRotation = Quaternion.Euler(pitch, 0f, roll);
        foreach (var t in frontSteer) t.localRotation = Quaternion.Euler(0f, SteerAngle, 0f);
        float degrees = Speed * Time.deltaTime * Mathf.Rad2Deg;
        foreach (var w in frontWheels) w.Rotate(degrees / frontRadius, 0f, 0f, Space.Self);
        foreach (var w in rearWheels) w.Rotate(degrees / rearRadius, 0f, 0f, Space.Self);
        steeringWheel.localRotation = Quaternion.Euler(0f, 0f, -SteerAngle * 5f);

        var dust = wheelDust.emission;
        float dry = FieldGrid.Contains(transform.position) ? 0.4f : 1f;
        dust.rateOverTime = Mathf.Abs(Speed) > 1f ? Mathf.Abs(Speed) * 3.2f * dry : 0f;
        var smoke = exhaust.emission;
        smoke.rateOverTime = 5f + 22f * Mathf.Max(0f, throttle) * (1f - Revs) + (UnderLoad ? 9f : 0f);

        // The grass shader flattens plants under the tractor.
        Vector3 p = transform.position;
        Shader.SetGlobalVector(TractorPosId, new Vector4(p.x, p.y, p.z, 1f));
        Shader.SetGlobalVector(TractorForwardId, transform.forward);
    }

    public void Teleport(Vector3 position, float heading)
    {
        rb.position = position;
        rb.rotation = Quaternion.Euler(0f, heading, 0f);
        transform.SetPositionAndRotation(rb.position, rb.rotation);
        rb.linearVelocity = rb.angularVelocity = Vector3.zero;
        SteerAngle = throttle = 0f;
    }
}
