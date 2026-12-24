using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>The right monitor: live camera pictures and a button for every machine.</summary>
public class HouseScreen : MonoBehaviour
{
    public GameManager game;
    public GameObject liveScreen, deadScreen;
    public RawImage mainPicture;
    public TextMeshProUGUI mainLabel, noSignal;
    public Button[] feedButtons;
    public RawImage[] feedPictures;
    public Image[] feedFrames;
    public TextMeshProUGUI[] feedLabels;
    public Zone[] feedZones;                 // a room for the motion warning, or empty for outside cameras
    public Entry[] feedEntries;
    public Button[] machineButtons;
    public TextMeshProUGUI[] machineNames, machineStates;

    void Start()
    {
        for (int i = 0; i < feedButtons.Length; i++)
        {
            int n = i;
            feedButtons[i].onClick.AddListener(() => game.cameras.Select(n));
            feedPictures[i].texture = game.cameras.feeds[i].picture;
        }
        for (int i = 0; i < machineButtons.Length; i++) { int n = i; machineButtons[i].onClick.AddListener(() => game.machines[n].Trigger("you")); }
    }

    void Update()
    {
        bool alive = !game.power.Blackout;
        liveScreen.SetActive(alive);
        deadScreen.SetActive(!alive);
        if (!alive) return;

        SecurityCameras c = game.cameras;
        SecurityCameras.Feed main = c.feeds[c.Selected];
        bool picture = c.HasPicture(main);
        mainPicture.texture = main.picture;
        mainPicture.color = picture ? Color.white : new Color(0.03f, 0.04f, 0.04f);
        noSignal.text = picture ? "" : !game.power.IsOn(Circuit.Cameras) ? "CAMERAS HAVE NO POWER" : main.lockedOut ? "CAMERA LOCKED" : "NO SIGNAL\n<size=60%>repair it on the CAMERAS tab</size>";
        mainLabel.text = "CAM " + (c.Selected + 1) + "  " + main.name.ToUpper();

        for (int i = 0; i < feedButtons.Length; i++)
        {
            feedPictures[i].color = c.HasPicture(c.feeds[i]) ? Color.white : new Color(0.03f, 0.04f, 0.04f);
            bool alarm = feedZones[i] != null && feedZones[i].Motion || feedEntries[i] != null && feedEntries[i].UnderAttack;
            bool blink = alarm && Mathf.Repeat(Time.time, 0.6f) < 0.35f;
            feedFrames[i].color = blink ? new Color(1f, 0.4f, 0.2f) : i == c.Selected ? new Color(0.45f, 0.95f, 0.62f) : new Color(0.12f, 0.17f, 0.155f);
            feedLabels[i].text = (i + 1) + (c.feeds[i].broken ? " OFF" : alarm ? " MOTION" : "");
        }

        Keyboard keys = Keyboard.current;
        for (int i = 0; i < machineButtons.Length; i++)
        {
            Machine m = game.machines[i];
            if (game.player.Seated && keys != null && keys[Key.Digit1 + i].wasPressedThisFrame) m.Trigger("you");
            bool ready = m.Powered && m.ReadyIn <= 0;
            machineNames[i].text = "<color=#8fb7a0>" + (i + 1) + "</color> " + m.displayName;
            machineStates[i].text = m.Status;
            machineStates[i].color = !m.Powered ? new Color(0.95f, 0.42f, 0.35f) : m.Active ? new Color(1f, 0.75f, 0.35f) : ready ? new Color(0.45f, 0.95f, 0.62f) : new Color(0.55f, 0.65f, 0.6f);
            machineButtons[i].image.color = m.Active ? new Color(0.36f, 0.22f, 0.10f) : ready ? new Color(0.13f, 0.24f, 0.19f) : new Color(0.08f, 0.11f, 0.10f);
        }
    }
}
