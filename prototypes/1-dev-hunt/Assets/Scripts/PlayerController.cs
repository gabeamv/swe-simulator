using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Walking, crouching, the player's torch, using things with E, sitting at the desk, and getting hurt.</summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Easy things to tweak")]
    public float walkSpeed = 2.1f;
    public float runSpeed = 3.7f, crouchSpeed = 1.1f;
    [Tooltip("Degrees the view turns per pixel of mouse movement.")]
    public float mouseSensitivity = 0.09f;
    public float standUpSeconds = 0.55f, sitDownSeconds = 0.75f;
    [Tooltip("How much the seated camera leans towards the mouse pointer, in metres.")]
    public float leanAmount = 0.03f;
    public float reach = 1.9f;
    public int startingHealth = 100;
    [Tooltip("How far away a gunman can hear you: creeping, walking, running (metres).")]
    public float crouchNoise = 0.6f, walkNoise = 2.6f, runNoise = 7f;

    [Header("Things in the scene")]
    public GameManager game;
    public Camera view;
    public Light torch;
    public List<Interactable> interactables;
    public Transform seatView;
    public float seatFieldOfView = 44f;
    public Transform standSpot;
    public Transform chair, chairTucked, chairPulledOut;
    public Transform deskMouse;

    public bool Seated { get; private set; }
    public bool Moving { get; private set; }               // sitting down or getting up
    public bool Crouched { get; private set; }
    public float Speed { get; private set; }
    public float WalkCycle { get; private set; }
    public int Health { get; private set; }
    public Interactable Target { get; private set; }

    public Vector3 Eyes => view.transform.position;
    public Vector3 Chest => transform.position + Vector3.up * (Crouched ? 0.45f : 1.1f);

    /// <summary>Is there enough light on the player for a gunman to see them across a room?</summary>
    public bool LitUp => torch.enabled || Seated && game.computer.ScreenOn || game.house.LampsLit;

    [System.NonSerialized] public bool neverLockCursor;    // used by the automatic test

    CharacterController body;
    float yaw, pitch, nudge, eyeHeight = StandingEyes, recoil;
    const float StandingEyes = 1.62f, CrouchedEyes = 0.85f;
    Vector3 deskMouseHome;
    Vector2 lean;

    void Awake()
    {
        body = GetComponent<CharacterController>();
        Health = startingHealth;
        yaw = transform.eulerAngles.y;
        pitch = 6f;
        deskMouseHome = deskMouse.localPosition;
        chair.SetPositionAndRotation(chairPulledOut.position, chairPulledOut.rotation);
        torch.enabled = false;
        PlaceStandingCamera();
    }

    void Update()
    {
        bool onFoot = game.Active && !Seated && !Moving;
        SetCursor(onFoot);
        Speed = 0;
        if (!game.Active) return;

        if (onFoot) { Look(); Walk(); FindTarget(); }
        else Target = null;

        Keyboard keys = Keyboard.current;
        if (keys == null || Moving) return;
        if (Seated) { if (keys.tabKey.wasPressedThisFrame) StandUp(); return; }
        if (Target != null && keys.eKey.wasPressedThisFrame) Target.Interact(this);
        if (keys.fKey.wasPressedThisFrame) { torch.enabled = !torch.enabled; game.sound.Click(); }
        if (keys.cKey.wasPressedThisFrame || keys.leftCtrlKey.wasPressedThisFrame) SetCrouch(!Crouched);
    }

    void LateUpdate()
    {
        if (Seated && !Moving && game.Now == GameManager.Phase.Playing) PlaceSeatedCamera();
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
        Vector2 move = Mouse.current.delta.ReadValue() * mouseSensitivity * Mathf.Lerp(1f, 0.65f, game.pistol.Aim);
        yaw += move.x;
        pitch = Mathf.Clamp(pitch - move.y, -80f, 80f);
    }

    void SetCrouch(bool crouch)
    {
        Crouched = crouch;
        body.height = crouch ? 1.0f : 1.7f;
        body.center = Vector3.up * (body.height / 2 + 0.02f);
    }

    void Walk()
    {
        Vector2 input = Vector2.zero;
        Keyboard k = Keyboard.current;
        bool run = false;
        if (k != null)
        {
            if (k.wKey.isPressed || k.upArrowKey.isPressed) input.y += 1;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) input.y -= 1;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) input.x += 1;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) input.x -= 1;
            run = k.leftShiftKey.isPressed && !Crouched && game.pistol.Aim < 0.5f;
        }
        input = Vector2.ClampMagnitude(input, 1f);
        float speed = Crouched ? crouchSpeed : run ? runSpeed : walkSpeed * Mathf.Lerp(1f, 0.6f, game.pistol.Aim);
        transform.rotation = Quaternion.Euler(0, yaw, 0);
        Vector3 before = transform.position;
        body.Move((transform.TransformDirection(new Vector3(input.x, 0, input.y)) * speed + Vector3.down * 2f) * Time.deltaTime);

        Vector3 moved = transform.position - before;
        moved.y = 0;
        Speed = moved.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
        float oldCycle = WalkCycle;
        WalkCycle += moved.magnitude * (run ? 1.05f : 1.45f);               // steps per metre
        if (Mathf.Floor(WalkCycle) > Mathf.Floor(oldCycle))
        {
            game.sound.Footstep(Crouched ? 0.18f : run ? 0.85f : 0.45f);
            game.night.MakeNoise(transform.position, Crouched ? crouchNoise : run ? runNoise : walkNoise);
        }
        eyeHeight = Mathf.MoveTowards(eyeHeight, Crouched ? CrouchedEyes : StandingEyes, Time.deltaTime * 3.2f);
        recoil = Mathf.MoveTowards(recoil, 0, Time.deltaTime * 14f);
        PlaceStandingCamera();
    }

    /// <summary>A shot throws the view up. Most of it settles again, a little stays.</summary>
    public void Recoil(float degrees)
    {
        recoil += degrees;
        pitch -= degrees * 0.25f;
        yaw += Random.Range(-0.4f, 0.4f) * degrees * 0.3f;
    }

    void PlaceStandingCamera()
    {
        float bob = Mathf.Abs(Mathf.Sin(WalkCycle * Mathf.PI)) * 0.018f;
        view.transform.SetPositionAndRotation(transform.position + Vector3.up * (eyeHeight - bob), Quaternion.Euler(pitch - recoil, yaw, 0));
    }

    // The thing closest to the middle of the view wins.
    void FindTarget()
    {
        Target = null;
        float best = 32f;
        foreach (Interactable item in interactables)
        {
            if (string.IsNullOrEmpty(item.Prompt)) continue;
            Vector3 to = item.focusPoint.position - view.transform.position;
            float angle = Vector3.Angle(view.transform.forward, to);
            if (to.magnitude > reach || angle > best) continue;
            best = angle;
            Target = item;
        }
    }

    // ---------- getting hurt ----------

    public void Hurt(int amount, Vector3 from)
    {
        if (game.Now != GameManager.Phase.Playing || Health <= 0) return;
        Health = Mathf.Max(0, Health - amount);
        game.sound.PlayerHurt();
        game.hud.ShowHurt();
        recoil += 4f;
        if (Health > 0) return;
        StopAllCoroutines();
        StartCoroutine(FallDown());
        game.Lose();
    }

    public void Heal(int amount) => Health = Mathf.Min(startingHealth, Health + amount);

    IEnumerator FallDown()
    {
        Moving = true;
        torch.enabled = false;
        Vector3 p0 = view.transform.position, p1 = new Vector3(p0.x, 0.22f, p0.z) - view.transform.forward * 0.25f;
        p1.y = 0.22f;
        Quaternion r0 = view.transform.rotation, r1 = Quaternion.Euler(8, r0.eulerAngles.y + 15, 72);
        for (float t = 0; t < 1; t += Time.deltaTime / 0.9f)
        {
            view.transform.SetPositionAndRotation(Vector3.Lerp(p0, p1, t * t), Quaternion.Slerp(r0, r1, t * t));
            yield return null;
        }
    }

    // ---------- at the desk ----------

    public void SitDown() { if (!Seated && !Moving) StartCoroutine(SitRoutine()); }
    public void StandUp() { if (Seated && !Moving) StartCoroutine(StandRoutine()); }

    IEnumerator SitRoutine()
    {
        Moving = true;
        Target = null;
        SetCrouch(false);
        eyeHeight = StandingEyes;
        torch.enabled = false;
        body.enabled = false;
        game.sound.ChairRoll();
        game.computer.SetScreen(true);
        lean = Vector2.zero;
        transform.position = new Vector3(seatView.position.x, 0, seatView.position.z);
        yield return Glide(seatView.position, seatView.rotation, seatFieldOfView, chairTucked, sitDownSeconds);
        Seated = true;
        Moving = false;
    }

    // Standing up also switches the screen off, so its glow does not give you away.
    IEnumerator StandRoutine()
    {
        Moving = true;
        Seated = false;
        game.computer.SetScreen(false);
        game.sound.ChairRoll();
        transform.position = standSpot.position;
        yaw = standSpot.eulerAngles.y;
        pitch = 3f;
        recoil = 0;
        yield return Glide(standSpot.position + Vector3.up * StandingEyes, Quaternion.Euler(pitch, yaw, 0), game.pistol.hipFieldOfView, chairPulledOut, standUpSeconds);
        transform.rotation = Quaternion.Euler(0, yaw, 0);
        body.enabled = true;
        Moving = false;
    }

    // Moves the camera and the chair together, with a soft start and stop.
    IEnumerator Glide(Vector3 position, Quaternion rotation, float fov, Transform chairGoal, float seconds)
    {
        Vector3 p0 = view.transform.position, c0 = chair.position;
        Quaternion r0 = view.transform.rotation, q0 = chair.rotation;
        float f0 = view.fieldOfView;
        for (float t = 0; t < 1; t += Time.deltaTime / seconds)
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

    /// <summary>A tiny bump of the camera for each key press.</summary>
    public void Nudge() => nudge = Mathf.Min(nudge + 0.35f, 1f);

    void PlaceSeatedCamera()
    {
        nudge = Mathf.MoveTowards(nudge, 0, Time.unscaledDeltaTime * 5f);
        recoil = Mathf.MoveTowards(recoil, 0, Time.deltaTime * 14f);
        Vector2 pointer = Vector2.zero;
        if (Mouse.current != null)
        {
            Vector2 m = Mouse.current.position.ReadValue();
            pointer = new Vector2(Mathf.Clamp(m.x / Screen.width * 2 - 1, -1, 1), Mathf.Clamp(m.y / Screen.height * 2 - 1, -1, 1));
        }
        lean = Vector2.Lerp(lean, pointer, 1 - Mathf.Exp(-3f * Time.deltaTime));

        float time = Time.time;
        Vector3 sway = new Vector3(Mathf.Sin(time * 0.53f) * 0.0022f, Mathf.Sin(time * 1.1f) * 0.0022f, 0);   // breathing
        Vector3 offset = new Vector3(lean.x * leanAmount, lean.y * leanAmount * 0.5f - nudge * 0.0012f, 0) + sway;
        Quaternion turn = Quaternion.Euler(-lean.y * 0.9f + nudge * 0.06f - recoil, lean.x * 1.4f, Mathf.Sin(time * 0.37f) * 0.12f);
        view.transform.SetPositionAndRotation(
            Vector3.Lerp(view.transform.position, seatView.position + seatView.rotation * offset, 1 - Mathf.Exp(-14f * Time.deltaTime)),
            seatView.rotation * turn);

        // The mouse on the desk follows your real one.
        deskMouse.localPosition = deskMouseHome + new Vector3(lean.x * 0.045f, 0, lean.y * 0.03f);
    }
}
