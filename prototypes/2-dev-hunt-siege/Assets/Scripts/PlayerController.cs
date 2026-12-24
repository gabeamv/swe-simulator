using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Walking, crouching, looking, the torch, health, sitting at the computer, and using things with E.</summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Easy things to tweak")]
    public float walkSpeed = 2.4f;
    public float runSpeed = 3.9f, crouchSpeed = 1.2f;
    public float maxHealth = 100;
    [Tooltip("Degrees the view turns per pixel of mouse movement.")]
    public float mouseSensitivity = 0.09f;
    public float standingFieldOfView = 66, aimingFieldOfView = 44, seatFieldOfView = 54;
    public float sitDownSeconds = 0.55f;
    public float reach = 2.1f;

    [Header("Things in the scene")]
    public GameManager game;
    public Camera view;
    public Pistol pistol;
    public Tablet tablet;
    public Light torch;
    public Interactable[] interactables;
    public Transform seatView, standSpot, chair, chairTucked, chairPulledOut;

    public bool Seated { get; private set; }
    public bool Moving { get; private set; }               // sitting down or getting up
    public Interactable Target { get; private set; }
    public float HoldProgress { get; private set; }
    public float Health { get; private set; }
    public bool Alive => Health > 0;
    public bool TorchOn => torch.enabled;
    public bool Crouching { get; private set; }
    public bool IsMoving { get; private set; }
    public bool TabletUp => tablet.Up;
    public float WalkCycle { get; private set; }
    public float HurtFlash { get; private set; }
    public Vector3 HurtFrom { get; private set; }
    public bool HandsFree => game.Playing && !game.Paused && !Seated && !Moving && Alive;
    public bool JustFired => Time.time - firedAt < 1.5f;
    public Vector3 EyePoint => view.transform.position;
    public Vector3 Chest => Seated || Moving ? view.transform.position + Vector3.down * 0.3f : transform.position + Vector3.up * (Crouching ? 0.75f : 1.2f);

    [System.NonSerialized] public bool neverLockCursor;    // used by the automatic test

    CharacterController body;
    float yaw, pitch, eye = StandEye, firedAt = -9, noiseTimer;
    const float StandEye = 1.62f, CrouchEye = 0.95f;
    Vector2 lean, kick;

    void Awake()
    {
        body = GetComponent<CharacterController>();
        Health = maxHealth;
        yaw = transform.eulerAngles.y;
        view.fieldOfView = standingFieldOfView;
        chair.SetPositionAndRotation(chairPulledOut.position, chairPulledOut.rotation);
        PlaceCamera();
    }

    void Update()
    {
        SetCursor(HandsFree);
        HurtFlash = Mathf.MoveTowards(HurtFlash, 0, Time.deltaTime * 1.4f);
        if (!game.Playing || game.Paused || !Alive) return;

        Keyboard keys = Keyboard.current;
        if (HandsFree) { Look(); Walk(keys); FindTarget(); Use(keys); }
        else { Target = null; HoldProgress = 0; IsMoving = false; }

        if (keys == null) return;
        if (keys.fKey.wasPressedThisFrame && !Seated) { torch.enabled = !torch.enabled; game.sound.Click(); }
        if (Seated && !Moving && keys.tabKey.wasPressedThisFrame) StandUp();
    }

    void LateUpdate()
    {
        if (Seated && !Moving) PlaceSeatedCamera();
    }

    void SetCursor(bool locked)
    {
        if (neverLockCursor) return;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    // ---------- on foot ----------

    void Look()
    {
        if (Mouse.current == null) return;
        Vector2 move = Mouse.current.delta.ReadValue() * mouseSensitivity * Mathf.Lerp(1, 0.6f, pistol.Aim01);
        yaw += move.x;
        pitch = Mathf.Clamp(pitch - move.y, -80f, 80f);
    }

    void Walk(Keyboard k)
    {
        Vector2 input = Vector2.zero;
        bool run = false;
        if (k != null)
        {
            if (k.wKey.isPressed) input.y += 1;
            if (k.sKey.isPressed) input.y -= 1;
            if (k.dKey.isPressed) input.x += 1;
            if (k.aKey.isPressed) input.x -= 1;
            Crouching = k.leftCtrlKey.isPressed || k.cKey.isPressed;
            run = k.leftShiftKey.isPressed && input.y > 0 && !Crouching && !pistol.Aiming && !TabletUp;
        }
        input = Vector2.ClampMagnitude(input, 1f);
        float speed = Crouching ? crouchSpeed : run ? runSpeed : walkSpeed * (pistol.Aiming ? 0.6f : 1);
        transform.rotation = Quaternion.Euler(0, yaw, 0);
        body.height = Crouching ? 1.1f : 1.7f;
        body.center = Vector3.up * (body.height / 2 + 0.02f);
        Vector3 before = transform.position;
        body.Move((transform.TransformDirection(new Vector3(input.x, 0, input.y)) * speed + Vector3.down * 5f) * Time.deltaTime);

        Vector3 moved = transform.position - before;
        moved.y = 0;
        IsMoving = moved.magnitude > 0.4f * Time.deltaTime;
        float old = WalkCycle;
        WalkCycle += moved.magnitude * 1.25f;               // steps per metre
        if (Mathf.Floor(WalkCycle) > Mathf.Floor(old))
        {
            game.sound.Footstep(Crouching ? 0.25f : run ? 1f : 0.6f);
            game.Noise(transform.position, Crouching ? 0.8f : run ? 8f : 3.5f);
        }
        eye = Mathf.MoveTowards(eye, Crouching ? CrouchEye : StandEye, Time.deltaTime * 3.5f);
        PlaceCamera();
        view.fieldOfView = Mathf.Lerp(standingFieldOfView, aimingFieldOfView, pistol.Aim01);
    }

    void PlaceCamera()
    {
        kick = Vector2.Lerp(kick, Vector2.zero, 1 - Mathf.Exp(-9 * Time.deltaTime));
        float bob = Mathf.Abs(Mathf.Sin(WalkCycle * Mathf.PI)) * 0.022f;
        view.transform.SetPositionAndRotation(transform.position + Vector3.up * (eye - bob), Quaternion.Euler(pitch - kick.x, yaw + kick.y, HurtFlash * 1.5f));
    }

    /// <summary>The gun jumps. Part of the kick stays, so the player has to pull the aim back down.</summary>
    public void Recoil(float up, float side)
    {
        kick += new Vector2(up * 0.7f, side);
        pitch = Mathf.Clamp(pitch - up * 0.3f, -80, 80);
    }

    public void MarkFired() => firedAt = Time.time;

    // The thing closest to the middle of the view wins.
    void FindTarget()
    {
        Interactable old = Target;
        Target = null;
        float best = 26f;
        foreach (Interactable item in interactables)
        {
            if (string.IsNullOrEmpty(item.Prompt)) continue;
            Vector3 to = item.focusPoint.position - view.transform.position;
            float angle = Vector3.Angle(view.transform.forward, to);
            if (to.magnitude > reach || angle > best) continue;
            best = angle;
            Target = item;
        }
        if (Target != old) HoldProgress = 0;
    }

    void Use(Keyboard k)
    {
        if (k == null || Target == null) return;
        if (Target.HoldSeconds <= 0) { if (k.eKey.wasPressedThisFrame) Target.Interact(this); return; }
        HoldProgress = k.eKey.isPressed ? HoldProgress + Time.deltaTime / Target.HoldSeconds : 0;
        if (HoldProgress < 1) return;
        HoldProgress = 0;
        Target.Interact(this);
    }

    // ---------- health ----------

    public void Hurt(float amount, Vector3 from)
    {
        if (!Alive || !game.Playing) return;
        Health = Mathf.Max(0, Health - amount);
        HurtFrom = from;
        if (amount > 3) { HurtFlash = 1; game.sound.PlayerHurt(); } else HurtFlash = Mathf.Max(HurtFlash, 0.5f);
        if (Health <= 0) game.PlayerDied();
    }

    public void Heal(float amount) => Health = Mathf.Min(maxHealth, Health + amount);

    // ---------- at the computer ----------

    public void SitDown() { if (!Seated && !Moving) StartCoroutine(SitRoutine()); }
    public void StandUp() { if (Seated && !Moving) StartCoroutine(StandRoutine()); }

    IEnumerator SitRoutine()
    {
        Moving = true;
        Target = null;
        torch.enabled = false;
        body.enabled = false;
        lean = Vector2.zero;
        game.sound.ChairRoll();
        yield return Glide(seatView.position, seatView.rotation, seatFieldOfView, chairTucked);
        Seated = true;
        Moving = false;
    }

    IEnumerator StandRoutine()
    {
        Moving = true;
        Seated = false;
        game.sound.ChairRoll();
        transform.position = standSpot.position;
        yaw = standSpot.eulerAngles.y;
        pitch = 0;
        eye = StandEye;
        yield return Glide(standSpot.position + Vector3.up * StandEye, Quaternion.Euler(0, yaw, 0), standingFieldOfView, chairPulledOut);
        body.enabled = true;
        Moving = false;
    }

    // Moves the camera and the chair together, with a soft start and stop.
    IEnumerator Glide(Vector3 position, Quaternion rotation, float fov, Transform chairGoal)
    {
        Vector3 p0 = view.transform.position, c0 = chair.position;
        Quaternion r0 = view.transform.rotation, q0 = chair.rotation;
        float f0 = view.fieldOfView;
        for (float t = 0; t < 1; t += Time.deltaTime / sitDownSeconds)
        {
            float s = Mathf.SmoothStep(0, 1, t);
            view.transform.SetPositionAndRotation(Vector3.Lerp(p0, position, s), Quaternion.Slerp(r0, rotation, s));
            view.fieldOfView = Mathf.Lerp(f0, fov, s);
            chair.SetPositionAndRotation(Vector3.Lerp(c0, chairGoal.position, s), Quaternion.Slerp(q0, chairGoal.rotation, s));
            yield return null;
        }
        view.transform.SetPositionAndRotation(position, rotation);
        view.fieldOfView = fov;
        chair.SetPositionAndRotation(chairGoal.position, chairGoal.rotation);
    }

    void PlaceSeatedCamera()
    {
        Vector2 pointer = Vector2.zero;
        if (Mouse.current != null)
        {
            Vector2 m = Mouse.current.position.ReadValue();
            pointer = new Vector2(Mathf.Clamp(m.x / Screen.width * 2 - 1, -1, 1), Mathf.Clamp(m.y / Screen.height * 2 - 1, -1, 1));
        }
        lean = Vector2.Lerp(lean, pointer, 1 - Mathf.Exp(-4f * Time.deltaTime));
        Vector3 breathe = new Vector3(Mathf.Sin(Time.time * 0.53f), Mathf.Sin(Time.time * 1.1f), 0) * 0.002f;
        view.transform.SetPositionAndRotation(
            seatView.position + seatView.rotation * (new Vector3(lean.x * 0.03f, lean.y * 0.012f, 0) + breathe),
            seatView.rotation * Quaternion.Euler(-lean.y * 1.2f, lean.x * 3f, HurtFlash * 2));
    }
}
