using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>The few things on top of the 3D view, plus the title, story, pause and result screens.</summary>
public class Hud : MonoBehaviour
{
    public GameManager game;

    [Header("In play")]
    public GameObject playPanel;
    public GameObject ammoPanel, promptPanel, crosshair, hintPanel;
    public TextMeshProUGUI ammoText, spareText, promptText, hintText, goalText, toastText, subtitleText;
    public Image subtitleBack, hurtEdge, healthBar;
    public GameObject healthPanel;

    [Header("Screens")]
    public GameObject titlePanel;
    public GameObject storyPanel, pausePanel, resultPanel;
    public Image fade;
    public TextMeshProUGUI storyText, resultTitle, resultLine, resultNames, resultValues;
    public Button startButton, resumeButton, restartButton, quitButton, againButton, leaveButton;
    [TextArea(2, 6)] public string[] story;
    public float secondsPerLetter = 0.028f;

    float toastUntil, subtitleUntil, hurt;
    bool skip;
    int page = -1;

    void Start()
    {
        titlePanel.SetActive(true);
        storyPanel.SetActive(false);
        pausePanel.SetActive(false);
        resultPanel.SetActive(false);
        fade.gameObject.SetActive(false);
        toastText.text = "";
        startButton.onClick.AddListener(StartStory);
        resumeButton.onClick.AddListener(() => game.SetPaused(false));
        restartButton.onClick.AddListener(game.Restart);
        quitButton.onClick.AddListener(game.Quit);
        againButton.onClick.AddListener(game.Restart);
        leaveButton.onClick.AddListener(game.Quit);
    }

    // ---------- title and story ----------

    void StartStory()
    {
        if (game.Now != GameManager.Phase.Title) return;
        game.ShowStory();
        titlePanel.SetActive(false);
        storyPanel.SetActive(true);
        StartCoroutine(TellStory());
    }

    // White text on black, one page at a time. Any click or Enter goes on, Esc skips everything.
    IEnumerator TellStory()
    {
        for (page = 0; page < story.Length; page++)
        {
            storyText.text = story[page];
            storyText.maxVisibleCharacters = 0;
            skip = false;
            yield return null;
            int letters = storyText.textInfo.characterCount;
            for (float shown = 0; shown < letters && !skip; shown += Time.deltaTime / secondsPerLetter)
            {
                storyText.maxVisibleCharacters = (int)shown;
                yield return null;
            }
            storyText.maxVisibleCharacters = 99999;
            skip = false;
            for (float wait = 0; wait < 6f && !skip; wait += Time.deltaTime) yield return null;
        }
        EndStory();
    }

    void EndStory()
    {
        StopAllCoroutines();
        storyPanel.SetActive(false);
        game.BeginNight();
        StartCoroutine(Fade(1, 0, 1.6f));
    }

    IEnumerator Fade(float from, float to, float seconds)
    {
        fade.gameObject.SetActive(true);
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime / seconds)
        {
            fade.color = new Color(0, 0, 0, Mathf.Lerp(from, to, t));
            yield return null;
        }
        fade.color = new Color(0, 0, 0, to);
        fade.gameObject.SetActive(to > 0);
    }

    // ---------- during the night ----------

    public void Toast(string text)
    {
        toastText.text = text;
        toastUntil = Time.time + 3.5f;
    }

    public void Subtitle(string text)
    {
        subtitleText.text = text;
        subtitleUntil = Time.time + 3.5f + text.Length * 0.045f;
    }

    public void ShowHurt() => hurt = 1;

    void Update()
    {
        ReadKeys();
        pausePanel.SetActive(game.Paused);
        playPanel.SetActive(game.Active);

        PlayerController p = game.player;
        bool onFoot = !p.Seated && !p.Moving;
        ammoPanel.SetActive(onFoot);
        hintPanel.SetActive(onFoot);
        crosshair.SetActive(onFoot && game.pistol.Aim < 0.6f);
        ammoText.text = game.pistol.Reloading ? "..." : game.pistol.Loaded.ToString();
        spareText.text = "+ " + game.pistol.Spare;
        ammoText.color = game.pistol.Loaded == 0 ? Palette.Red : Palette.Text;
        healthPanel.SetActive(p.Health < p.startingHealth);
        healthBar.fillAmount = p.Health / (float)p.startingHealth;

        promptPanel.SetActive(p.Target != null);
        if (p.Target != null) promptText.text = "<b>E</b>   " + p.Target.Prompt;
        hintText.text = "WASD walk    Shift run    C crouch    Right mouse aim    Left mouse shoot    R reload    F torch";

        NightDirector n = game.night;
        goalText.text = n.PatrolComing ? "Patrol in " + Mathf.CeilToInt(Mathf.Max(0, n.PatrolIn)) + " s"
            : (n.WaveNumber == 0 ? "Before the first wave" : "Wave " + n.WaveNumber + " of " + n.waves.Length) + "    Ledger " + Mathf.FloorToInt(game.computer.ledger.TotalProgress * 100) + "%";

        toastText.alpha = Mathf.Clamp01(toastUntil - Time.time);
        float s = Mathf.Clamp01((subtitleUntil - Time.time) * 2);
        subtitleText.alpha = s;
        subtitleBack.color = new Color(0, 0, 0, 0.6f * s);

        hurt = Mathf.MoveTowards(hurt, 0, Time.deltaTime * 0.8f);
        float weak = game.Now == GameManager.Phase.Playing ? (1 - p.Health / (float)p.startingHealth) * 0.45f : 0;
        hurtEdge.color = new Color(0.45f, 0.02f, 0.02f, Mathf.Max(hurt * 0.9f, weak));
    }

    void ReadKeys()
    {
        Keyboard keys = Keyboard.current;
        bool click = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        bool enter = keys != null && (keys.enterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame);
        bool escape = keys != null && keys.escapeKey.wasPressedThisFrame;
        if (game.Now == GameManager.Phase.Title) { if (enter) StartStory(); }
        else if (game.Now == GameManager.Phase.Story) { if (escape) EndStory(); else if (click || enter) skip = true; }
        else if (game.Now == GameManager.Phase.Playing) { if (escape) game.SetPaused(!game.Paused); }
        else if (resultPanel.activeSelf && enter) game.Restart();
    }

    // ---------- the end ----------

    public void ShowResult(bool won) => StartCoroutine(Result(won));

    IEnumerator Result(bool won)
    {
        yield return new WaitForSecondsRealtime(won ? 0.6f : 1.6f);
        yield return Fade(0, 0.99f, 1.4f);
        NightDirector n = game.night;
        resultTitle.text = won ? "You are still here" : "They found you";
        resultTitle.color = won ? Palette.Green : Palette.Red;
        resultLine.text = won ? "Blue light on the wet street. Wren has the ledger, and the Tollmen have a problem." : game.computer.ledger.AllSent
            ? "The ledger got out. You did not." : "The ledger is still on your desk. Nobody will ever read it.";
        Pistol gun = game.pistol;
        int seconds = Mathf.RoundToInt(game.SecondsPlayed);
        resultNames.text = "Waves survived\nGunmen stopped\nDriven off by the house\nLedger sent\nShots fired\nShots that hit\nTime";
        resultValues.text = n.WavesSurvived + " of " + n.waves.Length + "\n" + n.Down + "\n" + n.DrivenOff + "\n" + Mathf.FloorToInt(game.computer.ledger.TotalProgress * 100) + "%\n"
            + gun.ShotsFired + "\n" + gun.ShotsHit + "\n" + seconds / 60 + ":" + (seconds % 60).ToString("00");
        resultPanel.SetActive(true);
    }
}
