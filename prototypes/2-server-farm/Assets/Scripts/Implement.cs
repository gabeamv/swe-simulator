using UnityEngine;

/// <summary>
/// Base for everything that hooks onto the tractor. Handles parking, attaching, and raising and lowering.
/// Subclasses only say what happens to the ground in DoWork().
/// </summary>
public abstract class Implement : MonoBehaviour
{
    [Header("Labels")]
    public string displayName = "Implement";
    public string workingVerb = "Working";

    [Header("Work")]
    [SerializeField] protected float width = 4.4f;
    [Tooltip("Where the tool touches the ground, measured from the tractor's rear axle (z is forward).")]
    [SerializeField] protected float workOffset = -2.6f;
    [SerializeField] float liftSeconds = 0.8f;
    [SerializeField] float raisedHeight = 0.6f;
    [SerializeField] float raisedTilt = -6f;

    [Header("Parts")]
    [SerializeField] Transform moving;
    [SerializeField] bool mountsInFront;
    [SerializeField] ParticleSystem[] workParticles;
    [Tooltip("Where the tractor stops to pick this up.")]
    public Transform bay;

    [SerializeField] protected FieldGrid field;
    [SerializeField] protected RackCrop crop;

    protected TractorController tractor;
    Transform parkedParent;
    Vector3 parkedPosition;
    Quaternion parkedRotation;
    float lift;

    public bool Attached => tractor != null;
    public bool Lowered { get; private set; }
    /// <summary>Down, moving forward and over the field.</summary>
    public bool Working { get; private set; }
    public float Width => width;
    public float WorkOffset => workOffset;

    protected virtual void Awake()
    {
        parkedParent = transform.parent;
        parkedPosition = transform.position;
        parkedRotation = transform.rotation;
        SetEffects(false);
        ApplyLift();
    }

    public virtual void Attach(TractorController to)
    {
        tractor = to;
        transform.SetParent(mountsInFront ? to.FrontHitch : to.RearHitch, false);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
        Lowered = false;
        lift = 0f;
        ApplyLift();
    }

    public virtual void Park()
    {
        tractor.UnderLoad = false;
        tractor = null;
        Working = Lowered = false;
        lift = 1f;
        transform.SetParent(parkedParent, false);
        transform.SetPositionAndRotation(parkedPosition, parkedRotation);
        SetEffects(false);
        ApplyLift();
    }

    public void ToggleLift()
    {
        Lowered = !Lowered;
    }

    protected virtual void FixedUpdate()
    {
        if (tractor == null) return;
        lift = Mathf.MoveTowards(lift, Lowered ? 1f : 0f, Time.fixedDeltaTime / liftSeconds);
        ApplyLift();

        Vector3 forward = tractor.Rotation * Vector3.forward;
        Vector3 centre = tractor.Position + forward * workOffset;
        bool wasWorking = Working;
        Working = lift > 0.9f && tractor.Speed > 0.3f && FieldGrid.Contains(centre, 0.2f);
        tractor.UnderLoad = Working;
        if (Working) DoWork(centre, forward);
        if (Working != wasWorking) SetEffects(Working);
    }

    protected abstract void DoWork(Vector3 centre, Vector3 forward);

    void ApplyLift()
    {
        // Parked implements rest on the ground.
        float down = tractor == null ? 1f : Mathf.SmoothStep(0f, 1f, lift);
        moving.localPosition = Vector3.up * Mathf.Lerp(raisedHeight, 0f, down);
        moving.localRotation = Quaternion.Euler(Mathf.Lerp(raisedTilt, 0f, down), 0f, 0f);
    }

    void SetEffects(bool on)
    {
        foreach (var p in workParticles)
        {
            var e = p.emission;
            e.enabled = on;
        }
    }
}
