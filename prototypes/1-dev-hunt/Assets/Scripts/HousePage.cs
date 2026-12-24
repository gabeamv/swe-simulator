using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Four live cameras on the left, the machines you can switch on on the right.</summary>
public class HousePage : MonoBehaviour
{
    [Serializable]
    public class MachineRow
    {
        public Button button;
        public TextMeshProUGUI state;
        public Image cooldown;
    }

    public GameManager game;
    public SecurityCameras cameras;
    public Image[] frames;                     // turn red when somebody moves in the picture
    public TextMeshProUGUI[] motionTexts;
    public GameObject[] noSignal;
    public MachineRow[] rows;                  // same order as the machines list in House

    void Start()
    {
        for (int i = 0; i < rows.Length; i++)
        {
            int index = i;
            rows[i].button.onClick.AddListener(() => Press(index));
        }
    }

    public void Press(int index)
    {
        if (index < rows.Length) game.house.Use(game.house.machines[index].machine);
    }

    void Update()
    {
        bool dead = game.house.Battery <= 0;
        for (int i = 0; i < frames.Length; i++)
        {
            bool motion = !dead && cameras.SeesMotion(i);
            frames[i].color = motion ? Color.Lerp(Palette.Red, new Color(0.4f, 0.1f, 0.08f), Mathf.PingPong(Time.time * 3, 1)) : new Color(0.20f, 0.27f, 0.24f);
            motionTexts[i].text = motion ? "MOTION" : "";
            noSignal[i].SetActive(dead);
        }

        for (int i = 0; i < rows.Length; i++)
        {
            House.MachineSetup m = game.house.machines[i];
            string problem = game.house.Problem(m.machine);
            bool ok = problem == "";
            string ready = m.cost > 0 ? m.cost + "%" : game.house.LightsWanted ? "on" : "off";
            rows[i].state.text = ok ? ready : problem;
            rows[i].state.color = ok ? Palette.Green : Palette.Amber;
            rows[i].button.interactable = ok;
            rows[i].cooldown.fillAmount = Mathf.Clamp01((m.readyAt - Time.time) / Mathf.Max(0.1f, m.cooldown));
        }
    }
}
