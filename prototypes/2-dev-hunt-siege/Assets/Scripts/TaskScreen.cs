using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>The left monitor: four tools on tabs (scripts, cameras, radio, power) and the log.</summary>
public class TaskScreen : MonoBehaviour
{
    public GameManager game;
    public GameObject liveScreen, deadScreen;
    public TextMeshProUGUI clockText, logText;
    public Button[] tabs;
    public GameObject[] pages;
    public TextMeshProUGUI[] tabLabels;
    public Button readyButton;

    [Header("Scripts")]
    public Button[] triggerButtons;
    public Button[] actionButtons, ruleButtons;
    public TextMeshProUGUI[] ruleTexts, ruleNotes;
    public Image[] uploadBars;
    public Button deployButton;

    [Header("Cameras")]
    public TextMeshProUGUI repairTitle;
    public TextMeshProUGUI repairNote;
    public GameObject dump;
    public Button[] byteButtons;
    public TextMeshProUGUI[] byteLabels;

    [Header("Radio")]
    public Slider dial;
    public TextMeshProUGUI frequencyText, messageText, radioNote;
    public Image signalBar, decodeBar;

    [Header("Power")]
    public Button[] circuitButtons;
    public TextMeshProUGUI[] circuitTexts;
    public Image[] circuitLamps;
    public TextMeshProUGUI powerNote;
    public Image[] loadCells;

    public int Page { get; private set; }
    public bool RadioOpen => Page == 2;

    static readonly Color On = new Color(0.45f, 0.95f, 0.62f), Off = new Color(0.20f, 0.25f, 0.23f), Warm = new Color(1f, 0.6f, 0.28f), Bad = new Color(1f, 0.35f, 0.28f);

    void Start()
    {
        for (int i = 0; i < tabs.Length; i++) { int n = i; tabs[i].onClick.AddListener(() => Open(n)); }
        readyButton.onClick.AddListener(game.SkipPrepare);
        Automation a = game.automation;
        for (int i = 0; i < triggerButtons.Length; i++) { int n = i; triggerButtons[i].onClick.AddListener(() => a.SnapTrigger(n)); }
        for (int i = 0; i < actionButtons.Length; i++) { int n = i; actionButtons[i].onClick.AddListener(() => a.SnapAction(n)); }
        for (int i = 0; i < ruleButtons.Length; i++) { int n = i; ruleButtons[i].onClick.AddListener(() => a.Select(n)); }
        deployButton.onClick.AddListener(a.Deploy);
        for (int i = 0; i < byteButtons.Length; i++) { int n = i; byteButtons[i].onClick.AddListener(() => game.repair.Click(n / CameraRepair.Columns, n % CameraRepair.Columns)); }
        dial.minValue = game.radio.lowest; dial.maxValue = game.radio.highest;
        dial.SetValueWithoutNotify(game.radio.Dial);
        dial.onValueChanged.AddListener(game.radio.Turn);
        for (int i = 0; i < circuitButtons.Length; i++) { int n = i; circuitButtons[i].onClick.AddListener(() => game.power.Toggle(game.power.lines[n].circuit)); }
        Open(3);
    }

    public void Open(int page)
    {
        Page = page;
        for (int i = 0; i < pages.Length; i++) pages[i].SetActive(i == page);
        game.sound.Click();
    }

    void Update()
    {
        bool alive = !game.power.Blackout;
        liveScreen.SetActive(alive);
        deadScreen.SetActive(!alive);
        if (!alive || !game.player.Seated && Time.frameCount % 10 != 0) return;

        bool prepare = game.Now == GameManager.Phase.Prepare;
        clockText.text = "WAVE " + (game.WaveIndex + 1) + "/" + game.waves.Length + "   " + (prepare ? "contact in " + Hud.Clock(game.PrepareLeft) : "<color=#ff6a55>UNDER ATTACK</color>");
        readyButton.gameObject.SetActive(prepare);

        for (int i = 0; i < tabs.Length; i++) tabs[i].image.color = i == Page ? new Color(0.17f, 0.27f, 0.23f) : new Color(0.08f, 0.12f, 0.11f);
        tabLabels[1].text = game.repair.Working >= 0 ? "CAMERAS <color=#ff9a4a>!</color>" : "CAMERAS";
        tabLabels[2].text = game.radio.Decoded ? "RADIO" : "RADIO <color=#ff9a4a>!</color>";

        string lines = "";
        for (int i = Mathf.Max(0, game.log.Count - 5); i < game.log.Count; i++) lines += game.log[i] + "\n";
        logText.text = lines;

        if (Page == 0) ShowScripts(); else if (Page == 1) ShowRepair(); else if (Page == 2) ShowRadio(); else ShowPower();

        // The dial can also be turned with A and D.
        Keyboard keys = Keyboard.current;
        if (RadioOpen && game.player.Seated && keys != null)
        {
            float turn = (keys.dKey.isPressed ? 1 : 0) - (keys.aKey.isPressed ? 1 : 0);
            if (turn != 0) dial.value = game.radio.Dial + turn * 1.6f * Time.deltaTime;
        }
    }

    void ShowScripts()
    {
        Automation a = game.automation;
        for (int i = 0; i < a.rules.Length; i++)
        {
            Automation.Rule r = a.rules[i];
            string t = r.trigger < 0 ? "<color=#5f7a6c>[ trigger ]</color>" : "<color=#ffc169>" + a.triggers[r.trigger].label + "</color>";
            string d = r.action < 0 ? "<color=#5f7a6c>[ action ]</color>" : "<color=#7fd8ff>" + a.actions[r.action].label + "</color>";
            ruleTexts[i].text = "when " + t + "\n   do " + d;
            ruleNotes[i].text = r.deployed ? "<color=#73f29e>" + r.note + "</color>" : r.note;
            uploadBars[i].fillAmount = r.upload < 0 ? (r.deployed ? 1 : 0) : r.upload;
            ruleButtons[i].image.color = i == a.Selected ? new Color(0.19f, 0.30f, 0.26f) : new Color(0.09f, 0.14f, 0.125f);
        }
        Automation.Rule s = a.rules[a.Selected];
        deployButton.interactable = s.trigger >= 0 && s.action >= 0 && !s.deployed && s.upload < 0;
    }

    void ShowRepair()
    {
        CameraRepair r = game.repair;
        dump.SetActive(r.Working >= 0);
        if (r.Working < 0)
        {
            bool locked = System.Array.Exists(game.cameras.feeds, f => f.lockedOut);
            repairTitle.text = locked ? "No repairable cameras" : "All cameras answer";
            repairNote.text = locked ? "A camera locked itself after bad writes.\nIt can be repaired again after this wave." : "Nothing to fix.";
            return;
        }
        repairTitle.text = "Camera " + (r.Working + 1) + ", " + game.cameras.feeds[r.Working].name + ": firmware damaged";
        repairNote.text = "Each row repeats one value. Click the byte that does not match.\nWrong clicks: " + r.Mistakes + " of " + (r.mistakesAllowed + 1) + " before the camera locks for this wave.";
        for (int i = 0; i < byteLabels.Length; i++)
        {
            int row = i / CameraRepair.Columns;
            byteLabels[i].text = r.bytes[row, i % CameraRepair.Columns];
            byteLabels[i].color = r.done[row] ? On : new Color(0.85f, 0.92f, 0.87f);
        }
    }

    void ShowRadio()
    {
        RadioTap r = game.radio;
        frequencyText.text = r.Dial.ToString("0.00") + " MHz";
        signalBar.fillAmount = r.Decoded ? 1 : Mathf.Clamp01(r.Signal * 0.92f + Mathf.PerlinNoise(Time.time * 9, 0) * 0.08f);
        signalBar.color = r.Decoded || r.Locked ? On : Warm;
        decodeBar.fillAmount = r.Progress;
        messageText.text = r.Text();
        messageText.color = r.Decoded ? new Color(1f, 0.87f, 0.55f) : new Color(0.55f, 0.70f, 0.62f);
        radioNote.text = r.Decoded ? "Decoded. This is where they will hit." :
            r.Locked ? "ON CHANNEL. Hold it, the channel drifts. They switch in " + Mathf.CeilToInt(r.HopLeft) + "s" :
            r.Signal > 0.05f ? "Voices close to this frequency. Fine tune." : "Only noise. Drag the dial, or hold A / D.";
    }

    void ShowPower()
    {
        PowerGrid p = game.power;
        for (int i = 0; i < circuitButtons.Length; i++)
        {
            PowerGrid.Line line = p.lines[i];
            bool on = p.IsOn(line.circuit);
            circuitLamps[i].color = on ? On : Off;
            circuitTexts[i].text = line.name + "<pos=82%><color=#8fb7a0>" + line.cost + " kW" + "</color>";
            circuitButtons[i].image.color = on ? new Color(0.14f, 0.27f, 0.21f) : new Color(0.09f, 0.14f, 0.125f);
        }
        for (int i = 0; i < loadCells.Length; i++) loadCells[i].color = i < p.Used ? (p.Used == p.capacity ? Warm : On) : Off;
        powerNote.text = p.TripLeft > 0 ? "<color=#ff6a55>BREAKER TRIPPED. Reset in " + Mathf.CeilToInt(p.TripLeft) + "s</color>" : "Generator load " + p.Used + " of " + p.capacity + " kW. One more than that trips the breaker.";
    }
}
