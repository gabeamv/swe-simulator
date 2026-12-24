using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>The small panels on top of the 3D view, plus the intro and pause menus.</summary>
public class Hud : MonoBehaviour
{
    public GameManager game;
    public CoffeeMachine coffee;

    [Header("In play")]
    public GameObject playPanel;
    public TextMeshProUGUI moneyText, focusText, hintText;
    public Image focusBar;
    public GameObject jobPanel, moneyPanel, hintPanel;
    public TextMeshProUGUI jobName, jobInfo;
    public GameObject promptPanel;
    public TextMeshProUGUI promptText;
    public GameObject crosshair;
    [Tooltip("Dims and drains the colours when focus is low.")]
    public Volume tiredLook;
    public Volume deskLook;

    [Header("Menus")]
    public GameObject introPanel;
    public GameObject pausePanel;
    public Button startButton, resumeButton, restartButton, quitButton;

    float shownMoney;

    void Start()
    {
        introPanel.SetActive(true);
        pausePanel.SetActive(false);
        startButton.onClick.AddListener(StartDay);
        resumeButton.onClick.AddListener(() => game.SetPaused(false));
        restartButton.onClick.AddListener(game.Restart);
        quitButton.onClick.AddListener(game.Quit);
        shownMoney = game.Money;
    }

    void StartDay()
    {
        introPanel.SetActive(false);
        game.BeginDay();
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (!game.Playing && keyboard.enterKey.wasPressedThisFrame) StartDay();
            else if (keyboard.escapeKey.wasPressedThisFrame) game.SetPaused(!game.Paused);
        }
        pausePanel.SetActive(game.Paused);
        playPanel.SetActive(game.Playing && !game.Paused);

        shownMoney = Mathf.MoveTowards(shownMoney, game.Money, Time.deltaTime * Mathf.Max(60, Mathf.Abs(game.Money - shownMoney) * 3));
        moneyText.text = "$" + Mathf.RoundToInt(shownMoney);

        focusBar.fillAmount = game.Focus / 100f;
        focusBar.color = game.Focus > 50 ? new Color(0.55f, 0.82f, 0.55f) : game.Focus > 25 ? new Color(1f, 0.75f, 0.35f) : new Color(1f, 0.45f, 0.38f);
        focusText.text = game.Focus > 50 ? "Focus" : game.Focus > 25 ? "Focus: fading" : "Focus: need coffee";

        // While you are away from the desk, remind you of the job that is still running.
        bool away = game.CurrentPage == GameManager.Page.Editor && !game.player.Seated;
        jobPanel.SetActive(away);
        if (away)
        {
            float left = game.Current.timeBudget - game.TimeUsed;
            jobName.text = game.Current.title;
            jobInfo.text = Mathf.FloorToInt(game.Document.Coverage * 100) + "% tidy   ·   " + (left >= 0 ? Clock(left) + " left" : Clock(-left) + " late");
        }

        Interactable target = game.player.Target;
        promptPanel.SetActive(target != null);
        if (target != null) promptText.text = "<b>E</b>   " + target.Prompt;
        crosshair.SetActive(!game.player.Seated && !game.player.Moving);

        // At the desk the monitor itself shows the money and the keys.
        moneyPanel.SetActive(!game.player.Seated);
        hintPanel.SetActive(!game.player.Seated);
        hintText.text = coffee.Now == CoffeeMachine.State.Brewing ? "Brewing... enjoy the smell for a moment" : "WASD  walk     Mouse  look     E  use     Esc  pause";
        tiredLook.weight = Mathf.MoveTowards(tiredLook.weight, game.CurrentPage == GameManager.Page.DayDone ? 0f : Mathf.Clamp01(1f - game.Focus / 35f), Time.deltaTime);
        deskLook.weight = Mathf.MoveTowards(deskLook.weight, game.player.Seated ? 1 : 0, Time.deltaTime * 1.5f);
    }

    public static string Clock(float seconds)
    {
        int s = Mathf.Max(0, Mathf.RoundToInt(seconds));
        return s / 60 + ":" + (s % 60).ToString("00");
    }
}
