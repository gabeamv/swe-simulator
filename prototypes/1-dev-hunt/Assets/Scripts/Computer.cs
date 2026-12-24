using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public enum TaskKind { Trace, Lock, Breaker }

/// <summary>
/// The desktop on the main monitor: the ledger, the house page with cameras and machines,
/// and the three small programs for when something goes wrong.
/// </summary>
public class Computer : MonoBehaviour
{
    public enum Page { Ledger, House, Trace, Lock, Breaker }

    public GameManager game;
    public LedgerApp ledger;
    public HousePage housePage;
    public TraceTask trace;
    public LockTask locks;
    public BreakerTask breaker;
    public MessagesScreen messages;
    public GameObject[] pages;                 // same order as Page
    public Canvas mainScreen, sideScreen;
    public GameObject screenOff;               // black glass, shown while the monitor is off
    public Light glow, sideGlow;
    public float typingNoise = 4.6f;

    [Header("Bars")]
    public TextMeshProUGUI clock;
    public TextMeshProUGUI batteryText, mainsText, calmText;
    public Image batteryBar;
    public Button ledgerTab, houseTab;
    public Button[] alertButtons;              // same order as TaskKind
    public TextMeshProUGUI[] alertTexts;

    public Page Current { get; private set; } = Page.Ledger;
    public bool ScreenOn { get; private set; } = true;

    TaskProgram[] tasks;
    static readonly Color TabOn = new Color(0.36f, 0.75f, 0.52f, 0.30f), TabOff = new Color(1, 1, 1, 0.05f);

    void Awake()
    {
        tasks = new TaskProgram[] { trace, locks, breaker };
    }

    void Start()
    {
        ledgerTab.onClick.AddListener(() => Show(Page.Ledger));
        houseTab.onClick.AddListener(() => Show(Page.House));
        for (int i = 0; i < alertButtons.Length; i++)
        {
            Page page = Page.Trace + i;
            alertButtons[i].onClick.AddListener(() => Show(page));
        }
        Show(Page.Ledger);
        SetScreen(false);
    }

    public void SetScreen(bool on)
    {
        ScreenOn = on;
        mainScreen.enabled = sideScreen.enabled = on;
        screenOff.SetActive(!on);
        glow.enabled = sideGlow.enabled = on;
    }

    public void Show(Page page)
    {
        if (game.Now == GameManager.Phase.Playing) game.sound.Click();
        Current = page;
        for (int i = 0; i < pages.Length; i++) pages[i].SetActive(i == (int)page);
        ledgerTab.image.color = page == Page.Ledger ? TabOn : TabOff;
        houseTab.image.color = page == Page.House ? TabOn : TabOff;
    }

    public void StartTask(TaskKind kind, EntryKind door)
    {
        if (kind == TaskKind.Lock) locks.Break(door);
        else tasks[(int)kind].Begin();
        game.sound.TaskAlert();
    }

    public TaskProgram Task(TaskKind kind) => tasks[(int)kind];

    void Update()
    {
        bool atDesk = game.Active && game.player.Seated && ScreenOn;
        housePage.cameras.watching = atDesk && Current == Page.House && game.house.Battery > 0;
        if (game.Active) foreach (TaskProgram t in tasks) t.Tick();
        ShowBars();
        if (atDesk) ReadKeys(Keyboard.current);
    }

    // ---------- the keyboard ----------

    void ReadKeys(Keyboard keys)
    {
        if (keys == null) return;
        if (keys.f1Key.wasPressedThisFrame) Show(Page.Ledger);
        if (keys.f2Key.wasPressedThisFrame) Show(Page.House);
        if (keys.f3Key.wasPressedThisFrame) ShowNextAlert();

        for (Key key = Key.A; key <= Key.Z; key++)
            if (keys[key].wasPressedThisFrame) Typed(key, (char)('A' + (key - Key.A)));
        for (Key key = Key.Digit1; key <= Key.Digit0; key++)
            if (keys[key].wasPressedThisFrame) Typed(key, key == Key.Digit0 ? '0' : (char)('1' + (key - Key.Digit1)));
        if (keys.spaceKey.wasPressedThisFrame) Typed(Key.Space, ' ');
    }

    void Typed(Key key, char letter)
    {
        game.sound.KeyPress((int)key);
        game.player.Nudge();
        game.night.MakeNoise(game.player.transform.position, typingNoise);
        if (Current == Page.Ledger && letter != ' ') ledger.TypeKey();
        else if (Current == Page.House && letter >= '1' && letter <= '7') housePage.Press(letter - '1');
        else if (Current >= Page.Trace) tasks[Current - Page.Trace].KeyTyped(letter);
    }

    /// <summary>F3 opens the first open alert, or the next one if you are already looking at it.</summary>
    void ShowNextAlert()
    {
        int from = Current >= Page.Trace ? Current - Page.Trace + 1 : 0;
        for (int i = 0; i < tasks.Length; i++)
        {
            int n = (from + i) % tasks.Length;
            if (tasks[n].Running) { Show(Page.Trace + n); return; }
        }
        game.sound.Denied();
    }

    /// <summary>Called by a task when it is solved: go back to work.</summary>
    public void TaskClosed(TaskProgram task)
    {
        int index = System.Array.IndexOf(tasks, task);
        if (Current == Page.Trace + index) Show(Page.Ledger);
    }

    // ---------- top and bottom bars ----------

    void ShowBars()
    {
        int minutes = 60 + Mathf.FloorToInt(game.SecondsPlayed / 3f);          // three seconds are one minute on this clock
        clock.text = (minutes / 60 % 24).ToString("00") + ":" + (minutes % 60).ToString("00");
        float battery = game.house.Battery;
        batteryText.text = Mathf.RoundToInt(battery) + "%";
        batteryBar.fillAmount = battery / 100f;
        batteryBar.color = battery > 40 ? Palette.Green : battery > 18 ? Palette.Amber : Palette.Red;
        mainsText.text = game.house.MainsOn ? "charging" : "NO MAINS";
        mainsText.color = game.house.MainsOn ? Palette.Dim : Palette.Red;

        bool any = false;
        for (int i = 0; i < tasks.Length; i++)
        {
            bool on = tasks[i].Running;
            any |= on;
            alertButtons[i].gameObject.SetActive(on);
            if (!on) continue;
            alertTexts[i].text = tasks[i].Headline;
            float pulse = 0.55f + 0.25f * Mathf.Sin(Time.time * 6f);
            alertButtons[i].image.color = Current == Page.Trace + i ? new Color(0.45f, 0.16f, 0.13f) : new Color(pulse, 0.17f, 0.13f);
        }
        calmText.gameObject.SetActive(!any);
    }
}

/// <summary>The colours of the screens.</summary>
public static class Palette
{
    public static readonly Color Green = new Color(0.47f, 0.88f, 0.60f), Amber = new Color(1f, 0.74f, 0.36f), Red = new Color(1f, 0.38f, 0.32f),
        Text = new Color(0.82f, 0.88f, 0.83f), Dim = new Color(0.52f, 0.60f, 0.56f);
}
