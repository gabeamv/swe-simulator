using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Draws the code editor on the monitor: the file, the overview strip, the tests and the buttons.</summary>
public class EditorScreen : MonoBehaviour, IScrollHandler
{
    public GameManager game;

    [Header("Code area")]
    public CodeRow[] rows;
    public RectTransform rowHolder;
    public RectTransform caret;
    public float rowHeight = 30f;
    public int visibleRows = 20;
    [Tooltip("How fast the tidy sweep catches up with your typing.")]
    public float sweepSpeed = 70f;
    public TextMeshProUGUI fileName;

    [Header("Overview strip")]
    public RawImage overview;
    public RectTransform overviewWindow;

    [Header("Side panel")]
    public TextMeshProUGUI jobTitle, clientName, tidyText, timeText, statusText;
    public Image tidyBar, timeBar, testBar;
    public GameObject testBarHolder;
    public TestRow[] testRows;
    public Button testButton, shipButton;
    public TextMeshProUGUI testLabel, shipLabel;

    CodeDocument shown;
    Texture2D map;
    float scroll, scrollGoal;
    float charWidth;
    bool followCaret = true;
    int lastActive = -1;
    bool mapDirty;

    static readonly Color Good = new Color(0.52f, 0.85f, 0.5f), Warm = new Color(1f, 0.75f, 0.35f), Bad = new Color(1f, 0.42f, 0.36f);

    void Start()
    {
        testButton.onClick.AddListener(game.RunTests);
        shipButton.onClick.AddListener(game.Ship);
        foreach (TestRow t in testRows) t.editor = this;
    }

    void Update()
    {
        if (game.Document == null) return;
        if (shown != game.Document) Open(game.Document);
        AnimateLines();
        ScrollView();
        DrawRows();
        DrawOverview();
        DrawSidePanel();
    }

    void Open(CodeDocument doc)
    {
        shown = doc;
        scroll = scrollGoal = 0;
        followCaret = true;
        lastActive = -1;
        charWidth = rows[0].code.GetPreferredValues("MMMMMMMMMMMMMMMMMMMM").x / 20f;
        fileName.text = game.Current.fileName;
        jobTitle.text = game.Current.title;
        clientName.text = "for " + game.Current.client;
        if (map != null) Destroy(map);
        map = new Texture2D(60, doc.lines.Count * 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        overview.texture = map;
        mapDirty = true;
        for (int i = 0; i < testRows.Length; i++) testRows[i].gameObject.SetActive(i < doc.tests.Count);
    }

    void AnimateLines()
    {
        foreach (CodeLine l in shown.lines)
        {
            float before = l.shownSweep;
            l.shownSweep = Mathf.MoveTowards(l.shownSweep, l.sweep, sweepSpeed * Mathf.Max(1f, (l.sweep - l.shownSweep) / 8f) * Time.deltaTime);
            if (before != l.shownSweep) mapDirty = true;
            // The flash waits until the sweep has reached the end of the line.
            if (l.flash > 0 && l.shownSweep >= l.sweep) l.flash = Mathf.Max(0, l.flash - Time.deltaTime * 2.2f);
        }
    }

    // ---------- scrolling ----------

    float MaxScroll => Mathf.Max(0, shown.lines.Count - visibleRows);

    void ScrollView()
    {
        if (shown.activeLine != lastActive) { lastActive = shown.activeLine; followCaret = true; }
        if (followCaret && shown.activeLine >= 0)
        {
            // Keep the caret a bit below the middle, so you can watch the tidy part above it.
            if (shown.activeLine < scrollGoal + 3 || shown.activeLine > scrollGoal + visibleRows - 6)
                scrollGoal = shown.activeLine - visibleRows * 0.55f;
        }
        scrollGoal = Mathf.Clamp(Mathf.Round(scrollGoal), 0, MaxScroll);
        scroll = Mathf.Lerp(scroll, scrollGoal, 1 - Mathf.Exp(-9f * Time.deltaTime));
        if (Mathf.Abs(scroll - scrollGoal) < 0.005f) scroll = scrollGoal;
    }

    public void OnScroll(PointerEventData eventData)
    {
        followCaret = false;
        scrollGoal -= Mathf.Sign(eventData.scrollDelta.y) * 3;
    }

    public void ShowLine(int line)
    {
        if (!game.JumpToLine(line)) return;
        followCaret = true;
        lastActive = -1;
    }

    /// <summary>Enter key: go to the closest bug you can see on the screen.</summary>
    public void JumpToVisibleBug()
    {
        if (shown == null) return;
        int first = Mathf.RoundToInt(scroll);
        int bug = shown.NearestBug(first, first + visibleRows - 1);
        if (bug >= 0) ShowLine(bug);
    }

    // ---------- drawing ----------

    void DrawRows()
    {
        int first = Mathf.FloorToInt(scroll);
        rowHolder.anchoredPosition = new Vector2(rowHolder.anchoredPosition.x, (scroll - first) * rowHeight);
        for (int r = 0; r < rows.Length; r++)
        {
            int index = first + r;
            bool used = index < shown.lines.Count;
            if (rows[r].gameObject.activeSelf != used) rows[r].gameObject.SetActive(used);
            if (!used) continue;
            rows[r].Bind(shown.lines[index], index);
            rows[r].Refresh(index == shown.activeLine, charWidth);
        }

        int row = shown.activeLine - first;
        bool showCaret = shown.activeLine >= 0 && row >= 0 && row < rows.Length;
        caret.gameObject.SetActive(showCaret && (Time.time * 1.6f % 1f < 0.6f || game.TestsRunning == false && shown.lines[shown.activeLine].shownSweep < shown.lines[shown.activeLine].sweep));
        if (!showCaret) return;
        CodeLine line = shown.lines[shown.activeLine];
        float column = line.hasBug ? line.bugStart + line.bugLength : line.shownSweep;
        caret.anchoredPosition = new Vector2(rows[0].code.rectTransform.anchoredPosition.x + column * charWidth, -row * rowHeight - 3);
    }

    // The strip is the whole file seen from above, like a field: brown is messy, green is mown.
    void DrawOverview()
    {
        float height = overview.rectTransform.rect.height / shown.lines.Count;
        overviewWindow.anchoredPosition = new Vector2(0, -scroll * height);
        overviewWindow.sizeDelta = new Vector2(0, Mathf.Min(visibleRows, shown.lines.Count) * height);
        if (!mapDirty && Time.frameCount % 15 != 0) return;
        mapDirty = false;

        var pixels = new Color32[map.width * map.height];
        for (int i = 0; i < shown.lines.Count; i++)
        {
            CodeLine l = shown.lines[i];
            Color32 mown = i % 2 == 0 ? new Color32(118, 196, 112, 255) : new Color32(92, 170, 92, 255);
            for (int x = 0; x < map.width; x++)
            {
                bool tidy = x < l.shownSweep;
                string s = tidy ? l.clean : l.messy;
                bool inText = x < s.Length && x >= s.Length - s.TrimStart().Length;
                Color32 c = inText ? (tidy ? mown : new Color32(150, 118, 70, 255)) : new Color32(0, 0, 0, 0);
                // Only the second monitor's bug watcher marks bugs here.
                if (l.hasBug && game.HasSecondMonitor) c = new Color32(255, 80, 70, 255);
                for (int y = 1; y < 4; y++) pixels[(map.height - 1 - (i * 4 + y - 1)) * map.width + x] = c;
            }
        }
        map.SetPixels32(pixels);
        map.Apply(false);
    }

    void DrawSidePanel()
    {
        float tidy = shown.Coverage;
        tidyText.text = Mathf.FloorToInt(tidy * 100f + 0.001f) + "%";
        tidyBar.fillAmount = Mathf.Lerp(tidyBar.fillAmount, tidy, 1 - Mathf.Exp(-10f * Time.deltaTime));

        float left = game.Current.timeBudget - game.TimeUsed;
        timeText.text = left >= 0 ? Hud.Clock(left) : "+" + Hud.Clock(-left);
        timeText.color = left < 0 ? Bad : left < game.Current.timeBudget * 0.2f ? Warm : Color.white;
        timeBar.fillAmount = Mathf.Clamp01(left / game.Current.timeBudget);
        timeBar.color = left < game.Current.timeBudget * 0.2f ? Warm : new Color(0.55f, 0.75f, 0.95f);

        testBarHolder.SetActive(game.TestsRunning);
        testBar.fillAmount = game.TestProgress;
        for (int i = 0; i < shown.tests.Count; i++) testRows[i].Show(shown.tests[i]);

        testButton.interactable = shipButton.interactable = !game.TestsRunning;
        testLabel.text = game.TestsRunning ? "Testing..." : "Run tests  <alpha=#99>F5";
        shipLabel.text = game.ShipNeedsConfirm ? "Ship it anyway?" : "Ship it  <alpha=#99>F8";
        shipButton.image.color = game.ShipNeedsConfirm ? Warm : game.AllTestsPassed ? Good : new Color(0.36f, 0.42f, 0.42f);

        if (game.TestsRunning) Status("Checking the file...", Color.white);
        else if (game.ShipNeedsConfirm) Status(game.TestsAreFresh ? "Some tests are failing. Ship it anyway?" : "Not tested yet. Ship it anyway?", Warm);
        else if (game.AllTestsPassed) Status("Everything passes. Ready to ship!", Good);
        else if (game.TestsAreFresh) Status("Click a failed test to go to its line.", Bad);
        else if (shown.ActiveLineHasBug) Status("Type to fix the bug.", Bad);
        else if (shown.activeLine < 0) Status("All tidy. Look for red squiggles, then run the tests.", Good);
        else if (game.Focus < 35) Status("Getting tired. A coffee would help (Tab to stand up).", Warm);
        else Status("Type any letters to tidy the file.", new Color(0.78f, 0.82f, 0.78f));
    }

    void Status(string text, Color color)
    {
        if (statusText.text != text) statusText.text = text;
        statusText.color = color;
    }
}
