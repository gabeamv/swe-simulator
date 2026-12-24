using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// A small handheld screen (Q). It shows which rooms have motion and can start four of the machines,
/// but it has no cameras, and the pistol is down while it is up.
/// </summary>
public class Tablet : MonoBehaviour
{
    public GameManager game;
    public PlayerController player;
    public Transform model, upPose, downPose;
    public TextMeshProUGUI motionText, machineText;
    public Light glow;
    [Tooltip("Machines on keys 1 to 4.")]
    public Machine[] machines;

    public bool Up { get; private set; }

    void Update()
    {
        Keyboard keys = Keyboard.current;
        if (!player.HandsFree) Up = false;
        else if (keys != null)
        {
            if (keys.qKey.wasPressedThisFrame) { Up = !Up; game.sound.Click(); }
            if (Up)
                for (int i = 0; i < machines.Length; i++)
                    if (keys[Key.Digit1 + i].wasPressedThisFrame) machines[i].Trigger("you");
        }
        Transform goal = Up ? upPose : downPose;
        float k = 1 - Mathf.Exp(-14 * Time.deltaTime);
        model.localPosition = Vector3.Lerp(model.localPosition, goal.localPosition, k);
        model.localRotation = Quaternion.Slerp(model.localRotation, goal.localRotation, k);
        glow.enabled = Up;
        model.gameObject.SetActive(Up || Vector3.Distance(model.localPosition, downPose.localPosition) > 0.02f);
        if (Up) Refresh();
    }

    void Refresh()
    {
        if (game.power.Blackout)
        {
            motionText.text = "<color=#ff6a55>NO LINK</color>\nHouse power is off.\nRestart the generator.";
            machineText.text = "";
            return;
        }
        string rooms = "";
        foreach (Zone z in game.zones) if (z.Motion) rooms += (rooms == "" ? "" : ", ") + z.displayName;
        motionText.text = rooms == "" ? "<color=#8fb7a0>No motion inside</color>" : "<color=#ff9a4a>MOTION</color>\n" + rooms;
        string list = "";
        for (int i = 0; i < machines.Length; i++)
        {
            bool ready = machines[i].Powered && machines[i].ReadyIn <= 0;
            list += (i + 1) + "  <color=" + (ready ? "#e8f2ea" : "#71807a") + ">" + machines[i].displayName + "<pos=66%>" + machines[i].Status + "</color>\n";
        }
        machineText.text = list;
    }
}
