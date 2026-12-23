using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>All keys and buttons in one place. Change a binding here and it changes everywhere.</summary>
public class TractorInput : MonoBehaviour
{
    InputAction drive, steer, look, interact, lift, view, horn, unstick, pause, finish;

    public float Drive => drive.ReadValue<float>();
    public float Steer => steer.ReadValue<float>();
    public Vector2 Look => look.ReadValue<Vector2>();
    public bool InteractPressed => interact.WasPressedThisFrame();
    public bool LiftPressed => lift.WasPressedThisFrame();
    public bool ViewPressed => view.WasPressedThisFrame();
    public bool HornHeld => horn.IsPressed();
    public bool UnstickPressed => unstick.WasPressedThisFrame();
    public bool PausePressed => pause.WasPressedThisFrame();
    public bool FinishPressed => finish.WasPressedThisFrame();

    void Awake()
    {
        drive = Axis("Drive", "<Keyboard>/s", "<Keyboard>/w", "<Keyboard>/downArrow", "<Keyboard>/upArrow", "<Gamepad>/leftTrigger", "<Gamepad>/rightTrigger");
        steer = Axis("Steer", "<Keyboard>/a", "<Keyboard>/d", "<Keyboard>/leftArrow", "<Keyboard>/rightArrow", "<Gamepad>/leftStick/left", "<Gamepad>/leftStick/right");
        look = new InputAction("Look", InputActionType.Value, "<Mouse>/delta");
        look.AddBinding("<Gamepad>/rightStick").WithProcessor("scaleVector2(x=14,y=14)");
        interact = Button("Interact", "<Keyboard>/e", "<Gamepad>/buttonSouth");
        lift = Button("Lift", "<Keyboard>/f", "<Gamepad>/buttonWest");
        view = Button("View", "<Keyboard>/c", "<Gamepad>/buttonNorth");
        horn = Button("Horn", "<Keyboard>/h", "<Gamepad>/leftStickPress");
        unstick = Button("Unstick", "<Keyboard>/r", "<Gamepad>/select");
        pause = Button("Pause", "<Keyboard>/escape", "<Gamepad>/start");
        finish = Button("Finish", "<Keyboard>/enter", "<Gamepad>/buttonEast");
        foreach (var a in All()) a.Enable();
    }

    void OnDestroy()
    {
        foreach (var a in All()) a.Dispose();
    }

    InputAction[] All() => new[] { drive, steer, look, interact, lift, view, horn, unstick, pause, finish };

    /// <summary>Pairs of (negative, positive) controls.</summary>
    static InputAction Axis(string name, params string[] pairs)
    {
        var action = new InputAction(name, InputActionType.Value);
        for (int i = 0; i < pairs.Length; i += 2)
            action.AddCompositeBinding("1DAxis").With("Negative", pairs[i]).With("Positive", pairs[i + 1]);
        return action;
    }

    static InputAction Button(string name, params string[] paths)
    {
        var action = new InputAction(name, InputActionType.Button);
        foreach (string p in paths) action.AddBinding(p);
        return action;
    }
}
