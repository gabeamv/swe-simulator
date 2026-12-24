using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// A swinging door. The front and back doors have a motorised lock that a gunman has to force.
/// The office door has no lock, but a closed door hides you and makes noise when somebody opens it.
/// </summary>
public class Door : Interactable
{
    public GameManager game;
    public bool exterior;
    public string label = "Office door";
    public Transform hinge;
    [Tooltip("Degrees the door turns when it opens.")]
    public float openAngle = 100f;
    public Collider leafCollider;
    [Tooltip("Only for outside doors: keeps people from walking through while it is shut.")]
    public NavMeshObstacle blocker;
    public AudioSource speaker;
    public Renderer lockLight;
    public Material lockArmedLook, lockDeadLook;

    public bool Open { get; private set; }
    public bool LockArmed { get; private set; } = true;
    /// <summary>How far a gunman has got with forcing this door, 0 to 1.</summary>
    public float Forced { get; private set; }

    float angle, shake;

    void Start() => Refresh();

    public override string Prompt
    {
        get
        {
            if (!exterior) return Open ? "Close the door" : "Open the door";
            return Open ? "Push the door shut" : "";
        }
    }

    public override void Interact(PlayerController player)
    {
        Swing(!Open);
        game.night.MakeNoise(transform.position, 2.5f);
    }

    public void Swing(bool open)
    {
        if (Open == open) return;
        Open = open;
        Forced = 0;
        Refresh();
        speaker.pitch = Random.Range(0.92f, 1.06f);
        speaker.PlayOneShot(open ? game.sound.doorOpen : game.sound.doorShut, 0.8f);
    }

    /// <summary>A gunman works on the lock. Returns true when it gives way.</summary>
    public bool Force(float amount)
    {
        Forced = Mathf.Clamp01(Forced + amount);
        if (Forced < 1) return false;
        Swing(true);
        speaker.PlayOneShot(game.sound.doorBreak, 1f);
        return true;
    }

    public void Rattle()
    {
        shake = 1;
        speaker.pitch = Random.Range(0.9f, 1.1f);
        speaker.PlayOneShot(game.sound.rattle, 0.9f);
    }

    /// <summary>The computer slams the bolt home again and shocks the handle.</summary>
    public void Bolt()
    {
        Forced = Mathf.Max(0, Forced - 0.45f);
        speaker.PlayOneShot(game.sound.bolt, 1f);
    }

    public void SetLock(bool armed)
    {
        LockArmed = armed;
        Refresh();
    }

    void Refresh()
    {
        leafCollider.enabled = !Open;
        if (blocker != null) blocker.enabled = !Open;
        if (lockLight != null) lockLight.sharedMaterial = LockArmed ? lockArmedLook : lockDeadLook;
    }

    void Update()
    {
        angle = Mathf.MoveTowards(angle, Open ? openAngle : 0, Time.deltaTime * 260f);
        shake = Mathf.MoveTowards(shake, 0, Time.deltaTime * 3f);
        hinge.localRotation = Quaternion.Euler(0, angle + Mathf.Sin(Time.time * 60) * shake * 0.8f, 0);
    }
}
