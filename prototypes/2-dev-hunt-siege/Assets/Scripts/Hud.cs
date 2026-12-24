using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>The few things on top of the 3D view, plus the title, opening, pause and result screens.</summary>
public class Hud : MonoBehaviour
{
    public GameManager game;

    [Header("In play")]
    public GameObject playPanel;
    public GameObject footPanel, hintPanel, promptPanel;
    public TextMeshProUGUI waveText, ammoText, messageText, promptText, hintText;
    public Image healthBar, holdBar, hitMark, hurtArrow;
    public RectTransform[] crosshair;            // left, right, up, down
    [Tooltip("Red edges and grey colours when hurt.")]
    public Volume hurtLook;

    [Header("Screens")]
    public GameObject titlePanel;
    public GameObject openingPanel, pausePanel, resultPanel;
    public TextMeshProUGUI openingText, resultTitle, resultLine, resultStats;
    public Button startButton, resumeButton, pauseRestartButton, pauseQuitButton, againButton, quitButton;

    [TextArea] public string[] opening;
    public float lettersPerSecond = 38;

    public bool OpeningRunning { get; private set; }

    void Start()
    {
        titlePanel.SetActive(true);
        openingPanel.SetActive(false);
        startButton.onClick.AddListener(StartOpening);
        resumeButton.onClick.AddListener(() => game.SetPaused(false));
        pauseRestartButton.onClick.AddListener(game.Restart);
        pauseQuitButton.onClick.AddListener(game.Quit);
        againButton.onClick.AddListener(game.Restart);
        quitButton.onClick.AddListener(game.Quit);
    }

    void StartOpening()
    {
        if (game.Now != GameManager.Phase.Title) return;
        titlePanel.SetActive(false);
        game.BeginOpening();
        StartCoroutine(Opening());
    }

    IEnumerator Opening()
    {
        OpeningRunning = true;
        openingPanel.SetActive(true);
        yield return null;
        foreach (string page in opening)
        {
            openingText.text = page;
            float shown = 0;
            while (shown < page.Length + lettersPerSecond * 2.4f)
            {
                shown += lettersPerSecond * Time.deltaTime;
                openingText.maxVisibleCharacters = Mathf.FloorToInt(shown);
                yield return null;
                if (!OpeningRunning) break;
                if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) { yield return null; break; }
            }
            if (!OpeningRunning) break;
        }
        OpeningRunning = false;
        openingPanel.SetActive(false);
        game.BeginNight();
    }

    void Update()
    {
        Keyboard keys = Keyboard.current;
        if (keys != null)
        {
            if (game.Now == GameManager.Phase.Title && keys.enterKey.wasPressedThisFrame) StartOpening();
            else if (OpeningRunning && (keys.spaceKey.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame)) OpeningRunning = false;
            else if (keys.escapeKey.wasPressedThisFrame) game.SetPaused(!game.Paused);
        }
        pausePanel.SetActive(game.Paused);
        playPanel.SetActive(game.Playing && !game.Paused);
        ShowResult();

        PlayerController p = game.player;
        hurtLook.weight = Mathf.Clamp01(Mathf.Clamp01(1 - p.Health / 55f) * 0.75f + p.HurtFlash * 0.6f);
        if (!game.Playing) return;

        bool prepare = game.Now == GameManager.Phase.Prepare;
        waveText.text = "WAVE " + (game.WaveIndex + 1) + " OF " + game.waves.Length + "\n" + (prepare ? "Contact in " + Clock(game.PrepareLeft) : "<color=#ff7a5c>Under attack</color>   " + (game.EnemiesLeft + game.StillToCome) + " left");
        ammoText.text = p.pistol.Reloading ? "<size=60%>reloading</size>" : p.pistol.Loaded + "<size=55%><color=#9aa8a0>  /  " + p.pistol.Spare + "</color></size>";
        healthBar.fillAmount = p.Health / p.maxHealth;
        healthBar.color = p.Health > 50 ? new Color(0.72f, 0.82f, 0.76f) : new Color(0.95f, 0.4f, 0.3f);
        messageText.text = game.Message;

        footPanel.SetActive(!p.Seated);
        hintPanel.SetActive(true);
        hintText.text = p.Seated ? "Mouse  click the screens     1-9  machines     Tab  stand up     Esc  pause" :
            p.TabletUp ? "1-4  start a machine     Q  put the tablet away" :
            "WASD  move     Shift  run     C  crouch     F  torch     Q  tablet     E  use     R  reload     Right mouse  aim";

        promptPanel.SetActive(p.Target != null);
        if (p.Target != null) { promptText.text = "<b>E</b>   " + p.Target.Prompt; holdBar.fillAmount = p.HoldProgress; }

        bool cross = p.HandsFree && !p.TabletUp && !p.pistol.Reloading;
        float gap = 5 + p.pistol.Spread * 7;
        Vector2[] ways = { Vector2.left, Vector2.right, Vector2.up, Vector2.down };
        for (int i = 0; i < 4; i++)
        {
            crosshair[i].gameObject.SetActive(cross && p.pistol.Aim01 < 0.7f);
            crosshair[i].anchoredPosition = ways[i] * gap;
        }
        hitMark.gameObject.SetActive(p.pistol.HitMark > 0);

        // A red arrow on a circle around the middle shows where the last hit came from.
        hurtArrow.gameObject.SetActive(p.HurtFlash > 0.05f);
        Vector3 to = p.HurtFrom - p.view.transform.position;
        float angle = Vector3.SignedAngle(Vector3.ProjectOnPlane(p.view.transform.forward, Vector3.up), Vector3.ProjectOnPlane(to, Vector3.up), Vector3.up);
        hurtArrow.rectTransform.localRotation = Quaternion.Euler(0, 0, -angle);
        hurtArrow.rectTransform.anchoredPosition = Quaternion.Euler(0, 0, -angle) * Vector3.up * 170;
        hurtArrow.color = new Color(1f, 0.25f, 0.18f, p.HurtFlash * 0.9f);
    }

    void ShowResult()
    {
        bool over = game.Now == GameManager.Phase.Won || game.Now == GameManager.Phase.Lost;
        if (over == resultPanel.activeSelf) return;
        resultPanel.SetActive(over);
        if (!over) return;
        bool won = game.Now == GameManager.Phase.Won;
        Pistol gun = game.player.pistol;
        resultTitle.text = won ? "You are still here" : "They got you";
        resultLine.text = won ? "Grey light between the trees. No more engines on the road.\nThe Tallow Crew ran out of people before you ran out of house." :
            "Wave " + (game.WaveIndex + 1) + " of " + game.waves.Length + ". The lodge goes quiet, and somebody switches off your computer.";
        resultStats.text = "Night survived<pos=62%>" + Clock(game.NightSeconds) +
            "\nStopped by the house<pos=62%>" + game.KilledByMachines + "\nStopped by the pistol<pos=62%>" + game.KilledByPistol +
            "\nShots fired, hit<pos=62%>" + gun.Fired + ", " + gun.Hits + "\nBullets scavenged<pos=62%>" + game.BulletsFound + "\nComputer jobs finished<pos=62%>" + game.TasksDone;
    }

    public static string Clock(float seconds)
    {
        int s = Mathf.Max(0, Mathf.CeilToInt(seconds));
        return s / 60 + ":" + (s % 60).ToString("00");
    }
}
