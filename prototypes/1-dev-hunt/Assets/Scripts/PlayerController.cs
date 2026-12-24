using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Walking around the office, sitting at the desk, and using things with E.</summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Easy things to tweak")]
    public float walkSpeed = 1.9f;
    [Tooltip("Degrees the view turns per pixel of mouse movement.")]
    public float mouseSensitivity = 0.09f;
    public float standingFieldOfView = 62f;
    public float sitDownSeconds = 0.9f;
    [Tooltip("How much the seated camera leans towards the mouse pointer, in metres.")]
    public float leanAmount = 0.03f;
    public float reach = 1.9f;

    [Header("Things in the scene")]
    public GameManager game;
    public Camera view;
    public CoffeeMachine coffee;
    public Interactable[] interactables;
    public Transform seatView, seatViewTwoMonitors;
    public float seatFieldOfView = 41f, seatFieldOfViewTwoMonitors = 44f;
    public Transform standSpot;
    public Transform chair, chairTucked, chairPulledOut;
    public Transform deskMouse;

    public bool Seated { get; private set; }
    public bool Moving { get; private set; }               // sitting down or getting up
    public Interactable Target { get; private set; }

    [System.NonSerialized] public bool neverLockCursor;    // used by the automatic test

    CharacterController body;
    float yaw, pitch, walkCycle, nudge;
    const float EyeHeight = 1.62f;
    Vector3 deskMouseHome;
    Vector2 lean;

    void Awake()
    {
        body = GetComponent<CharacterController>();
        yaw = transform.eulerAngles.y;
        pitch = 9f;
        deskMouseHome = deskMouse.localPosition;
        view.fieldOfView = standingFieldOfView;
        chair.SetPositionAndRotation(chairPulledOut.position, chairPulledOut.rotation);
        PlaceStandingCamera();
    }

    void Update()
    {
        bool walking = game.Playing && !game.Paused && !Seated && !Moving;
        SetCursor(walking);
        if (!game.Playing || game.Paused) return;

        if (walking) { Look(); Walk(); FindTarget(); }
        else Target = null;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && !Moving)
        {
            if (!Seated && Target != null && keyboard.eKey.wasPressedThisFrame) Target.Interact(this);
            else if (Seated && keyboard.tabKey.wasPressedThisFrame) StandUp();
        }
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
        Vector2 move = Mouse.current.delta.ReadValue() * mouseSensitivity;
        yaw += move.x;
        pitch = Mathf.Clamp(pitch - move.y, -75f, 75f);
    }

    void Walk()
    {
        Vector2 input = Vector2.zero;
        Keyboard k = Keyboard.current;
        if (k != null)
        {
            if (k.wKey.isPressed || k.upArrowKey.isPressed) input.y += 1;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) input.y -= 1;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) input.x += 1;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) input.x -= 1;
        }
        input = Vector2.ClampMagnitude(input, 1f);
        transform.rotation = Quaternion.Euler(0, yaw, 0);
        Vector3 before = transform.position;
        body.Move((transform.TransformDirection(new Vector3(input.x, 0, input.y)) * walkSpeed + Vector3.down * 2f) * Time.deltaTime);

        Vector3 moved = transform.position - before;
        moved.y = 0;
        float oldCycle = walkCycle;
        walkCycle += moved.magnitude * 1.45f;               // steps per metre
        if (Mathf.Floor(walkCycle) > Mathf.Floor(oldCycle)) game.sound.Footstep();
        PlaceStandingCamera();
    }

    void PlaceStandingCamera()
    {
        float bob = Mathf.Abs(Mathf.Sin(walkCycle * Mathf.PI)) * 0.018f;
        view.transform.SetPositionAndRotation(transform.position + Vector3.up * (EyeHeight - bob), Quaternion.Euler(pitch, yaw, 0));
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

    // ---------- at the desk ----------

    public void SitDown() { if (!Seated && !Moving) StartCoroutine(SitRoutine()); }
    public void StandUp() { if (Seated && !Moving) StartCoroutine(StandRoutine()); }

    Transform SeatPose => game.HasSecondMonitor ? seatViewTwoMonitors : seatView;
    float SeatFov => game.HasSecondMonitor ? seatFieldOfViewTwoMonitors : seatFieldOfView;

    IEnumerator SitRoutine()
    {
        Moving = true;
        Target = null;
        body.enabled = false;
        game.sound.ChairRoll();
        lean = Vector2.zero;
        yield return Glide(SeatPose.position, SeatPose.rotation, SeatFov, chairTucked);
        Seated = true;
        Moving = false;
        coffee.PutMugOnDesk();
    }

    IEnumerator StandRoutine()
    {
        Moving = true;
        Seated = false;
        game.sound.ChairRoll();
        transform.position = standSpot.position;
        yaw = standSpot.eulerAngles.y;
        pitch = 6f;
        walkCycle = 0;
        yield return Glide(standSpot.position + Vector3.up * EyeHeight, Quaternion.Euler(pitch, yaw, 0), standingFieldOfView, chairPulledOut);
        transform.rotation = Quaternion.Euler(0, yaw, 0);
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

    /// <summary>A tiny bump of the camera for each key press.</summary>
    public void Nudge() => nudge = Mathf.Min(nudge + 0.35f, 1f);

    void PlaceSeatedCamera()
    {
        nudge = Mathf.MoveTowards(nudge, 0, Time.unscaledDeltaTime * 5f);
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
        Quaternion turn = Quaternion.Euler(-lean.y * 0.9f + nudge * 0.06f, lean.x * 1.4f, Mathf.Sin(time * 0.37f) * 0.12f);
        view.transform.SetPositionAndRotation(
            Vector3.Lerp(view.transform.position, SeatPose.position + SeatPose.rotation * offset, 1 - Mathf.Exp(-14f * Time.deltaTime)),
            SeatPose.rotation * turn);
        view.fieldOfView = Mathf.Lerp(view.fieldOfView, SeatFov, 1 - Mathf.Exp(-4f * Time.deltaTime));

        // The mouse on the desk follows your real one.
        deskMouse.localPosition = deskMouseHome + new Vector3(lean.x * 0.045f, 0, lean.y * 0.03f);
    }
}
