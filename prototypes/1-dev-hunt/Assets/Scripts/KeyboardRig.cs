using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Moves the keycaps on the desk when you press the same keys on your real keyboard.</summary>
public class KeyboardRig : MonoBehaviour
{
    [Serializable]
    public class Cap
    {
        public Key key;
        public Transform cap;
        [NonSerialized] public float restHeight, press;
    }

    public PlayerController player;
    public Cap[] caps;
    [Tooltip("How far a key goes down, in metres.")]
    public float travel = 0.004f;
    [Tooltip("How quickly a key comes back up.")]
    public float returnSpeed = 14f;

    void Awake()
    {
        foreach (Cap c in caps) c.restHeight = c.cap.localPosition.y;
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        foreach (Cap c in caps)
        {
            bool held = keyboard != null && player.Seated && c.key != Key.None && keyboard[c.key].isPressed;
            float before = c.press;
            c.press = held ? 1f : Mathf.MoveTowards(c.press, 0f, returnSpeed * Time.unscaledDeltaTime);
            if (Mathf.Approximately(before, c.press)) continue;
            Vector3 p = c.cap.localPosition;
            p.y = c.restHeight - travel * c.press;
            c.cap.localPosition = p;
        }
    }
}
