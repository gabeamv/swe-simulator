using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Runs the working day: which job is on, the money, the upgrades, and what the PC shows.
/// Other scripts call the public methods here (TypeKey, RunTests, Ship...) and read the values.
/// </summary>
public class GameManager : MonoBehaviour
{
    public enum Page { JobBoard, Editor, Invoice, Gear, DayDone }

    [Header("Easy things to tweak")]
    [Tooltip("How many characters one key press tidies when you are fully focused.")]
    public float charactersPerKey = 2.5f;
    [Tooltip("Typing is this many times faster with the mechanical keyboard.")]
    public float mechanicalKeyboardBoost = 1.6f;
    [Tooltip("Typing speed when focus is empty (1 = no slowdown).")]
    [Range(0.1f, 1f)] public float tiredSpeed = 0.35f;
    [Tooltip("Focus lost with every key press (out of 100).")]
    public float focusPerKey = 0.2f;
    [Tooltip("Focus lost every second while a job is open (out of 100).")]
    public float focusPerSecond = 0.12f;
    [Tooltip("Key presses needed to fix one bug.")]
    public int pressesPerBug = 5;
    public float secondsPerTest = 0.55f;
    public int keyboardPrice = 110;
    public int monitorPrice = 220;
    public int startingMoney = 0;

    [Header("Jobs")]
    public Contract[] contracts;

    [Header("Things in the scene")]
    public PlayerController player;
    public GameAudio sound;
    public GameObject basicKeyboard, mechanicalKeyboard, secondMonitor;

    // What is happening right now
    public Page CurrentPage { get; private set; } = Page.JobBoard;
    public Contract Current { get; private set; }
    public CodeDocument Document { get; private set; }
    public Invoice LastInvoice { get; private set; }
    public int Money { get; private set; }
    public int EarnedToday { get; private set; }
    public float Focus { get; private set; } = 100f;
    public float TimeUsed { get; private set; }
    public bool Playing { get; private set; }          // false while the intro is up
    public bool Paused { get; private set; }
    public bool TestsRunning { get; private set; }
    public bool TestsAreFresh { get; private set; }    // true if nothing changed since the last run
    public float TestProgress { get; private set; }
    public bool ShipNeedsConfirm { get; private set; }
    public bool HasKeyboard { get; private set; }
    public bool HasSecondMonitor { get; private set; }
    public int BugsLanded { get; private set; }
    public int BugsFixed { get; private set; }

    public event Action PageChanged;
    public event Action<int> LineFinished;
    public event Action<int> BugLanded;

    float bugTimer;
    Coroutine testRun;

    public bool CanType => Playing && !Paused && player.Seated && CurrentPage == Page.Editor && !TestsRunning;

    void Awake()
    {
        Time.timeScale = 1f;
        Money = startingMoney;
        basicKeyboard.SetActive(true);
        mechanicalKeyboard.SetActive(false);
        secondMonitor.SetActive(false);
    }

    void Update()
    {
        if (!Playing || Paused || CurrentPage != Page.Editor) return;

        // The client's clock keeps running, even while you are making coffee.
        TimeUsed += Time.deltaTime;
        Focus = Mathf.Max(0, Focus - focusPerSecond * Time.deltaTime);
        foreach (CodeLine line in Document.lines) if (line.hasBug) line.bugAge += Time.deltaTime;
    }

    // ---------- starting, pausing ----------

    public void BeginDay() { Playing = true; sound.Click(); }

    public void SetPaused(bool paused)
    {
        if (!Playing) return;
        Paused = paused;
        Time.timeScale = paused ? 0f : 1f;
        AudioListener.pause = paused;
    }

    public void Restart()
    {
        AudioListener.pause = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---------- the job loop ----------

    public void StartContract(int index)
    {
        Contract c = contracts[index];
        if (c.finished) return;
        Current = c;
        Document = new CodeDocument(c, Environment.TickCount);
        TimeUsed = 0;
        BugsLanded = BugsFixed = 0;
        TestsAreFresh = false;
        ShipNeedsConfirm = false;
        bugTimer = NextBugDelay() * 0.7f;
        sound.Click();
        Show(Page.Editor);
    }

    float NextBugDelay() => Current.bugInterval * UnityEngine.Random.Range(0.75f, 1.25f);

    /// <summary>Typing speed right now, in characters per key press.</summary>
    public float CharactersPerPress
    {
        get
        {
            float speed = charactersPerKey * (HasKeyboard ? mechanicalKeyboardBoost : 1f);
            // Above half focus you feel fine. Below that, typing gets slower and slower.
            return speed * Mathf.Lerp(tiredSpeed, 1f, Mathf.Clamp01(Focus / 50f));
        }
    }

    /// <summary>The player pressed a letter key.</summary>
    public void TypeKey()
    {
        if (!CanType) return;
        int lineBefore = Document.activeLine;
        TypeResult result = Document.Type(CharactersPerPress, pressesPerBug);
        if (result == TypeResult.Nothing) return;

        Focus = Mathf.Max(0, Focus - focusPerKey);
        FileChanged();
        if (result == TypeResult.LineDone)
        {
            sound.LineDone(Document.Coverage);
            LineFinished?.Invoke(lineBefore);
            if (Document.activeLine < 0) sound.FileDone();
        }
        else if (result == TypeResult.BugFixed) { BugsFixed++; sound.BugFixed(); }

        if (result == TypeResult.Typed || result == TypeResult.LineDone) CountDownToBug();
    }

    // Bugs arrive while you write, a little faster when you are tired.
    void CountDownToBug()
    {
        float tired = Focus < 30 ? 1.6f : 1f;
        bugTimer -= tired * Mathf.Min(0.5f, Time.time - lastTypeTime);
        lastTypeTime = Time.time;
        if (bugTimer > 0) return;
        int line = Document.SpawnBug();
        if (line < 0) return;
        bugTimer = NextBugDelay();
        BugsLanded++;
        BugLanded?.Invoke(line);
        if (HasSecondMonitor) sound.BugAlert();      // without the monitor you have to spot it yourself
    }
    float lastTypeTime;

    void FileChanged()
    {
        ShipNeedsConfirm = false;
        if (!TestsAreFresh) return;
        TestsAreFresh = false;
        foreach (CodeTest t in Document.tests) t.state = CodeTest.State.NotRun;
    }

    /// <summary>Click on a line (or press Enter on a bug) to move the caret there.</summary>
    public bool JumpToLine(int line)
    {
        if (!CanType || !Document.JumpTo(line)) return false;
        sound.Click();
        return true;
    }

    public void RunTests()
    {
        if (!CanType) return;
        ShipNeedsConfirm = false;
        sound.Click();
        testRun = StartCoroutine(RunTestsRoutine());
    }

    IEnumerator RunTestsRoutine()
    {
        TestsRunning = true;
        TestProgress = 0;
        foreach (CodeTest t in Document.tests) { t.state = CodeTest.State.NotRun; t.failedLine = -1; }
        for (int i = 0; i < Document.tests.Count; i++)
        {
            CodeTest test = Document.tests[i];
            test.state = CodeTest.State.Running;
            for (float t = 0; t < secondsPerTest; t += Time.deltaTime)
            {
                TestProgress = (i + t / secondsPerTest) / Document.tests.Count;
                yield return null;
            }
            Document.Evaluate(test);
            sound.TestResult(test.state == CodeTest.State.Passed, i);
        }
        TestProgress = 1;
        TestsRunning = false;
        TestsAreFresh = true;
    }

    public bool AllTestsPassed => TestsAreFresh && Document.tests.TrueForAll(t => t.state == CodeTest.State.Passed);

    /// <summary>Send the work to the client. Untested or failing work asks once more first.</summary>
    public void Ship()
    {
        if (!CanType) return;
        if (!AllTestsPassed && !ShipNeedsConfirm)
        {
            ShipNeedsConfirm = true;
            sound.Click();
            return;
        }
        LastInvoice = Invoice.Create(Current, Document.Coverage, Document.LinesDone, Document.LinesToDo, Document.BugCount, TimeUsed);
        Current.finished = true;
        Current.stars = LastInvoice.stars;
        Money += LastInvoice.total;
        EarnedToday += LastInvoice.total;
        sound.Ship();
        Show(Page.Invoice);
    }

    public bool AllJobsFinished => Array.TrueForAll(contracts, c => c.finished);

    /// <summary>From the invoice: back to the job board, or the end-of-day summary after the last job.</summary>
    public void NextJob()
    {
        sound.Click();
        Show(AllJobsFinished ? Page.DayDone : Page.JobBoard);
    }

    public void OpenGear() { sound.Click(); Show(Page.Gear); }

    // ---------- upgrades ----------

    public bool BuyKeyboard()
    {
        if (HasKeyboard || Money < keyboardPrice) { sound.Denied(); return false; }
        Money -= keyboardPrice;
        HasKeyboard = true;
        basicKeyboard.SetActive(false);
        mechanicalKeyboard.SetActive(true);
        StartCoroutine(DropIn(mechanicalKeyboard.transform));
        sound.mechanical = true;
        sound.Purchase();
        return true;
    }

    public bool BuySecondMonitor()
    {
        if (HasSecondMonitor || Money < monitorPrice) { sound.Denied(); return false; }
        Money -= monitorPrice;
        HasSecondMonitor = true;
        secondMonitor.SetActive(true);
        StartCoroutine(DropIn(secondMonitor.transform));
        sound.Purchase();
        return true;
    }

    // New gear settles onto the desk instead of just appearing.
    IEnumerator DropIn(Transform item)
    {
        Vector3 end = item.localPosition;
        for (float t = 0; t < 1; t += Time.deltaTime / 0.6f)
        {
            float k = 1 - t;
            item.localPosition = end + Vector3.up * (0.12f * k * k * k);
            yield return null;
        }
        item.localPosition = end;
    }

    public void RestoreFocus(float amount) => Focus = Mathf.Min(100, Focus + amount);

    void Show(Page page)
    {
        CurrentPage = page;
        PageChanged?.Invoke();
    }
}
