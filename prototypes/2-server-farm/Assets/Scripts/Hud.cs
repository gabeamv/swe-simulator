using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Shows the state of the contract. It only reads from GameDirector; the buttons call back into it.</summary>
public class Hud : MonoBehaviour
{
    [Header("Playing")]
    [SerializeField] GameObject playPanels;
    [SerializeField] TMP_Text objective, objectiveDetail;
    [SerializeField] TMP_Text[] jobPercents;
    [SerializeField] RectTransform[] jobBars;
    [SerializeField] TMP_Text clock, requests, straightness;
    [SerializeField] TMP_Text speed, gear, implementName, implementState, load;
    [SerializeField] RawImage map;
    [SerializeField] RectTransform mapArrow;
    [SerializeField] RectTransform[] mapBugs;
    [SerializeField] GameObject promptPanel;
    [SerializeField] TMP_Text prompt;
    [SerializeField] CanvasGroup toastGroup;
    [SerializeField] TMP_Text toast;
    [SerializeField] Image toastStripe;
    [SerializeField] Color goodColor = Color.green, badColor = Color.red;

    [Header("Full-screen")]
    [SerializeField] CanvasGroup fade;
    [SerializeField] GameObject introPanel, pausePanel, summaryPanel;
    [SerializeField] TMP_Text gradeText, verdictText, summaryValues, payLabels, payValues, payTotal;
    [SerializeField] Button startButton, resumeButton, handInButton, restartButton, quitButton, againButton, summaryQuitButton;

    GameDirector game;
    float toastTimer;

    public Button StartButton => startButton;
    public Button AgainButton => againButton;

    public void Bind(GameDirector director)
    {
        game = director;
        startButton.onClick.AddListener(game.StartWork);
        resumeButton.onClick.AddListener(() => game.SetPaused(false));
        handInButton.onClick.AddListener(game.Finish);
        restartButton.onClick.AddListener(game.Restart);
        quitButton.onClick.AddListener(game.Quit);
        againButton.onClick.AddListener(game.Restart);
        summaryQuitButton.onClick.AddListener(game.Quit);
        map.texture = game.Field.MiniMap;
        summaryPanel.SetActive(false);
        toastGroup.alpha = 0f;
        fade.alpha = 0f;
        Refresh();
    }

    void Update()
    {
        if (game != null) Refresh();
    }

    void Refresh()
    {
        introPanel.SetActive(game.State == GameState.Intro);
        pausePanel.SetActive(game.State == GameState.Paused);
        playPanels.SetActive(game.State == GameState.Playing);
        toastTimer -= Time.deltaTime;
        toastGroup.alpha = game.State == GameState.Playing ? Mathf.Clamp01(toastTimer * 3f) : 0f;
        if (game.State != GameState.Playing) return;

        objective.text = ObjectiveText(game.Stage);
        objectiveDetail.text = DetailText(game.Stage);
        SetJob(0, game.Field.PloughedFraction);
        SetJob(1, game.Field.SeededFraction);
        SetJob(2, game.HarvestedFraction);

        clock.text = FormatTime(game.Seconds);
        requests.text = FormatMillions(game.EstimatedRequests);
        straightness.text = Mathf.RoundToInt(game.Field.Straightness * 100f) + "%";

        TractorController t = game.Tractor;
        speed.text = Mathf.RoundToInt(Mathf.Abs(t.Speed) * 3.6f).ToString();
        gear.text = Mathf.Abs(t.Speed) < 0.2f ? "N" : t.Speed < 0f ? "R" : t.Gear.ToString();
        Implement i = game.Attached;
        implementName.text = i == null ? "No implement" : i.displayName;
        implementState.text = i == null ? "See the shed" : i.Working ? i.workingVerb : i.Lowered ? "Lowered" : "Raised";
        implementState.color = i != null && i.Working ? goodColor : new Color(1f, 1f, 1f, 0.7f);
        load.text = i == game.Harvester ? game.Harvester.Load + " racks loaded"
                  : game.Crop.Standing > 0 ? game.Crop.Ripe + " of " + game.Crop.Standing + " racks ripe" : "";

        promptPanel.SetActive(game.Prompt != "");
        if (game.Prompt != "") prompt.text = game.Prompt;

        Vector3 p = t.transform.position;
        PlaceOnMap(mapArrow, p);
        mapArrow.localRotation = Quaternion.Euler(0f, 0f, -t.transform.eulerAngles.y);
        for (int b = 0; b < mapBugs.Length; b++)
        {
            bool on = game.Bugs.TryGetBug(b, out Vector3 bug);
            mapBugs[b].gameObject.SetActive(on);
            if (on) PlaceOnMap(mapBugs[b], bug);
        }
    }

    /// <summary>The map image covers exactly the field, so the anchor is just the position inside the field.</summary>
    void PlaceOnMap(RectTransform icon, Vector3 world)
    {
        Rect f = FarmLayout.Field;
        var a = new Vector2(Mathf.Clamp((world.x - f.xMin) / f.width, -0.04f, 1.04f), Mathf.Clamp((world.z - f.yMin) / f.height, -0.08f, 1.08f));
        icon.anchorMin = icon.anchorMax = a;
        icon.anchoredPosition = Vector2.zero;
    }

    void SetJob(int i, float share)
    {
        jobPercents[i].text = Mathf.FloorToInt(share * 100f + 0.01f) + "%";
        jobBars[i].anchorMax = new Vector2(Mathf.Clamp01(share), 1f);
    }

    string ObjectiveText(Stage s)
    {
        switch (s)
        {
            case Stage.FetchPlough: return "Pick up the refactor plough";
            case Stage.Plough: return "Plough the legacy code under";
            case Stage.FetchSeeder: return "Swap to the deploy seeder";
            case Stage.Seed: return "Deploy servers in rows";
            case Stage.FetchHarvester: return "Swap to the harvester";
            case Stage.Harvest: return game.Crop.Ripe == 0 ? "Wait for the racks to ripen" : "Harvest the ripe racks";
            default: return "Haul the load to the data barn";
        }
    }

    string DetailText(Stage s)
    {
        switch (s)
        {
            case Stage.FetchPlough: return "First bay of the shed, straight ahead. Stop beside it and press E.";
            case Stage.Plough: return "Press F to lower. Overlap your passes a little and keep them straight.";
            case Stage.FetchSeeder: return "Middle bay of the shed.";
            case Stage.Seed: return "Racks only take in ploughed soil. Drive near bugs to clear them.";
            case Stage.FetchHarvester: return "Far bay of the shed. The racks ripen while you drive.";
            case Stage.Harvest: return "Green lights are ripe. The header takes them from the front.";
            default: return "South on the lane. Pull through until the trailer is over the grate, then press E.";
        }
    }

    public void Toast(string message, bool bad)
    {
        toast.text = message;
        toastStripe.color = bad ? badColor : goodColor;
        toastTimer = 3.2f;
    }

    public IEnumerator Fade(float to, float seconds)
    {
        while (!Mathf.Approximately(fade.alpha, to))
        {
            fade.alpha = Mathf.MoveTowards(fade.alpha, to, Time.deltaTime / seconds);
            yield return null;
        }
    }

    public void ShowSummary(Result r)
    {
        summaryPanel.SetActive(true);
        gradeText.text = r.grade;
        verdictText.text = r.verdict;
        summaryValues.text = Percent(r.coverage) + "\n" + Percent(r.yield) + "\n" + Percent(r.straightness) + "\n"
                           + FormatTime(r.seconds) + "\n" + r.bugsCleared + " of " + r.bugsReported + "\n" + FormatMillions(r.requests);
        payValues.text = Money(r.cropPay) + "\n" + Money(r.straightBonus) + "\n" + Money(r.timeBonus);
        payTotal.text = Money(r.TotalPay);
    }

    static string Percent(float v) => Mathf.RoundToInt(v * 100f) + "%";
    static string Money(int v) => "$" + v.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
    static string FormatTime(float s) => Mathf.FloorToInt(s / 60f) + ":" + Mathf.FloorToInt(s % 60f).ToString("00");
    static string FormatMillions(long v) => (v / 1000000f).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " M";
}
