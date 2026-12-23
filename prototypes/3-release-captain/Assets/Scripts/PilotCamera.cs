using UnityEngine;
using UnityEngine.InputSystem;

namespace ReleaseCaptain
{
    /// <summary>
    /// The pilot's head and hand: mouse look, zoom, shake, and using whatever is under the crosshair.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class PilotCamera : MonoBehaviour
    {
        public FlightDirector director;
        public Hud hud;

        [Header("Look")]
        [Tooltip("Degrees of turn per pixel of mouse movement.")]
        public float mouseSensitivity = 0.075f;
        public float yawLimit = 115f;
        public Vector2 pitchLimits = new Vector2(-72f, 62f);
        public float normalFov = 54f, zoomFov = 26f;

        [Header("Use")]
        public float reach = 2.6f;
        public float keyboardLeverSpeed = 0.14f;

        [Tooltip("In rough air the crosshair can slip off a switch. It still counts for this many seconds.")]
        public float aimForgiveness = 0.15f;

        [Header("Shake")]
        [Tooltip("0 turns camera shake off.")]
        public float shakeAmount = 1f;

        public CockpitControl Hovered { get; private set; }
        public CockpitControl Held { get; private set; }

        Camera cam;
        Vector3 seat;
        float yaw, pitch = 16f, smoothYaw, smoothPitch = 16f, trauma, bump, bumpVelocity, lastFoundTime;

        void Awake()
        {
            cam = GetComponent<Camera>();
            seat = transform.localPosition;
        }

        void Update()
        {
            var mouse = Mouse.current;
            bool playing = !hud.MenuOpen;
            Cursor.lockState = playing ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !playing;

            if (playing && mouse != null)
            {
                Vector2 move = mouse.delta.ReadValue();
                if (Held != null && Held.IsDraggable) Held.Drag(move.y);
                else
                {
                    float speed = mouseSensitivity * cam.fieldOfView / normalFov;
                    yaw = Mathf.Clamp(yaw + move.x * speed, -yawLimit, yawLimit);
                    pitch = Mathf.Clamp(pitch - move.y * speed, pitchLimits.x, pitchLimits.y);
                }
                float fov = mouse.rightButton.isPressed ? zoomFov : normalFov;
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 12f));
            }
            else if (Held != null) LetGo();
            if (director.Phase == FlightPhase.Report) { yaw = 0f; pitch = 8f; } // look outside behind the report

            ApplyHead();
            if (playing && mouse != null) UseControls(mouse);
            else SetHovered(null);
        }

        void ApplyHead()
        {
            float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 28f);
            smoothYaw = Mathf.Lerp(smoothYaw, yaw, k);
            smoothPitch = Mathf.Lerp(smoothPitch, pitch, k);

            // Shake: slow swaying plus a finer rattle, both from smooth noise.
            float groundRumble = director.AltitudeMeters < 1f ? Mathf.Clamp01(director.GroundSpeed / 90f) * 0.16f : 0f;
            float wanted = director.Phase == FlightPhase.Report ? 0f : director.Service.Turbulence + groundRumble;
            trauma = Mathf.Lerp(trauma, wanted, 1f - Mathf.Exp(-Time.deltaTime * 2.5f));
            bumpVelocity -= director.BumpImpulse * 0.35f;
            float dt = Mathf.Min(Time.deltaTime, 0.02f);
            bumpVelocity += (-bump * 160f - bumpVelocity * 12f) * dt;
            bump += bumpVelocity * dt;

            float t = Time.time, a = trauma * shakeAmount;
            float N(float seed, float speed) => Mathf.PerlinNoise(seed, t * speed) - 0.5f;
            Vector3 offset = new Vector3(N(1, 7f), N(2, 9f), N(3, 6f)) * 0.022f * a + Vector3.up * bump;
            Vector3 twist = new Vector3(N(4, 6f), N(5, 5f), N(6, 4f)) * 2.0f * a + new Vector3(N(7, 19f), N(8, 21f), 0) * 0.5f * a;
            transform.localPosition = seat + offset;
            transform.localRotation = Quaternion.Euler(smoothPitch, smoothYaw, 0) * Quaternion.Euler(twist);
        }

        void UseControls(Mouse mouse)
        {
            if (Held == null)
            {
                CockpitControl found = null;
                if (Physics.Raycast(transform.position, transform.forward, out var hit, reach))
                    found = hit.collider.GetComponentInParent<CockpitControl>();
                if (found != null) lastFoundTime = Time.unscaledTime;
                else if (Hovered != null && Time.unscaledTime - lastFoundTime < aimForgiveness) found = Hovered;
                SetHovered(found);
                if (found != null && mouse.leftButton.wasPressedThisFrame) { Held = found; found.Press(); }
            }
            else if (!mouse.leftButton.isPressed) LetGo();

            if (Hovered is LeverControl lever)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                {
                    lever.Nudge(Mathf.Sign(scroll) * lever.dragDirection * 0.015f);
                    if (Held == null && lever == director.serversLever) lever.ReleaseAfterNudge();
                }
            }

            var keys = Keyboard.current;
            if (keys == null) return;
            float step = keyboardLeverSpeed * Time.deltaTime;
            if (keys.wKey.isPressed) director.rolloutLever.Nudge(step);
            if (keys.sKey.isPressed) director.rolloutLever.Nudge(-step);
        }

        void LetGo()
        {
            var c = Held;
            Held = null;
            if (c != null) c.Release();
        }

        void SetHovered(CockpitControl c)
        {
            if (c == Hovered) return;
            if (Hovered != null) Hovered.SetHovered(false);
            Hovered = c;
            if (c != null) c.SetHovered(true);
        }
    }
}
