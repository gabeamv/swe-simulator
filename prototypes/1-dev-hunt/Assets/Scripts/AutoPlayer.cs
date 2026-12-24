using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

/// <summary>
/// Test robot. Does nothing unless the game is started with: -autoplay SOME_FOLDER
/// It plays through the whole game by sending fake key presses and mouse movements to virtual devices,
/// so it goes through the same input code as a person. It saves screenshots and a result.txt, then quits.
/// </summary>
public class AutoPlayer : MonoBehaviour
{
    public GameManager game;
    public Hud hud;
    public DesktopScreen desktop;
    public EditorScreen editor;
    public BugWatchScreen bugWatch;
    public CoffeeMachine coffee;
    public DeskSeat seat;
    public Radio radio;

    static AutoPlayer running;         // survives the scene reload in the restart check
    static string folder;
    static readonly List<string> results = new List<string>();
    static int shots, failures, errors;
    static bool restarted;

    Keyboard keys;
    Mouse mouse;
    Vector2 pointer = new Vector2(800, 450);
    readonly HashSet<Key> held = new HashSet<Key>();
    PlayerController Player => game.player;

    void Start()
    {
        string[] args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-autoplay");
        if (at < 0 || at + 1 >= args.Length) { enabled = false; return; }
        folder = args[at + 1];
        Directory.CreateDirectory(folder);
        Application.runInBackground = true;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        Player.neverLockCursor = true;
        if (running == null)
        {
            Application.logMessageReceived += OnLog;
            foreach (InputDevice d in new List<InputDevice>(InputSystem.devices)) if (d is Keyboard || d is Mouse) InputSystem.DisableDevice(d);
        }
        running = this;
        keys = InputSystem.AddDevice<Keyboard>("RobotKeyboard" + (restarted ? "2" : ""));
        mouse = InputSystem.AddDevice<Mouse>("RobotMouse" + (restarted ? "2" : ""));
        StartCoroutine(restarted ? AfterRestart() : Guard());
    }

    static void OnLog(string message, string stack, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        errors++;
        if (errors < 10) results.Add("LOG " + type + ": " + message);
    }

    IEnumerator Guard()
    {
        StartCoroutine(Play());
        yield return new WaitForSecondsRealtime(160);
        Check(false, "finished within 160 seconds (page " + game.CurrentPage + ", seated " + Player.Seated + ")");
        yield return Shot("timeout");
        Finish();
    }

    // ---------- the play-through ----------

    IEnumerator Play()
    {
        yield return new WaitForSecondsRealtime(3f);
        string clips = game.sound.CheckClips(out bool clipsOk);
        Check(clipsOk, "sound clips have a sane level: " + clips);
        CheckInvoiceMaths();
        yield return Shot("intro");
        yield return Click(hud.startButton);
        Check(game.Playing, "Start button begins the day");
        yield return new WaitForSecondsRealtime(0.4f);
        yield return Shot("room");
        yield return Tap(Key.Escape);
        Check(game.Paused && Time.timeScale == 0, "Esc pauses");
        yield return Shot("pause");
        yield return Click(hud.resumeButton);
        Check(!game.Paused && Time.timeScale == 1, "Resume continues");

        yield return LookAround();
        yield return WalkTo(seat);
        yield return Shot("at_desk");
        yield return Tap(Key.E);
        yield return Until(() => Player.Seated, 4);
        Check(Player.Seated, "E sits down at the desk");
        yield return new WaitForSecondsRealtime(0.8f);
        yield return Shot("job_board");

        // Job 1: miss a bug on purpose, let the tests find it, then fix and ship.
        yield return Click(desktop.cards[0].accept);
        Check(game.CurrentPage == GameManager.Page.Editor, "Accept opens the file");
        yield return Shot("messy_file");
        yield return TypeUntil(() => game.Document.Coverage > 0.45f, false, 5);
        yield return Shot("typing");
        yield return TypeUntil(() => game.Document.activeLine < 0, false, 5);
        Check(game.Document.Coverage >= 0.999f, "typing tidies the whole file");
        Check(game.BugsLanded > 0, "bugs landed while typing: " + game.BugsLanded);
        yield return Shot("tidy_with_bugs");
        float timeAtEnd = game.TimeUsed;
        yield return Tap(Key.F5);
        Check(game.TestsRunning, "F5 runs the tests");
        yield return new WaitForSecondsRealtime(0.8f);
        yield return Shot("tests_running");
        yield return Until(() => !game.TestsRunning, 10);
        Check(!game.AllTestsPassed, "tests fail when a bug is left in");
        yield return Shot("tests_failed");
        yield return Tap(Key.F8);
        Check(game.CurrentPage == GameManager.Page.Editor && game.ShipNeedsConfirm, "shipping failing work asks first");
        int guard = 0;
        while (!game.AllTestsPassed && guard++ < 6)
        {
            CodeTest failed = game.Document.tests.Find(t => t.state == CodeTest.State.Failed);
            if (failed != null)
            {
                yield return ClickOn(editor.testRows[game.Document.tests.IndexOf(failed)].transform);
                if (guard == 1) Check(game.Document.activeLine == failed.failedLine, "clicking a failed test goes to line " + (failed.failedLine + 1));
            }
            for (int i = 0; i < game.pressesPerBug; i++) yield return TapLetter(5);
            while (game.Document.BugCount > 0 && VisibleBug() >= 0)
            {
                int before = game.Document.BugCount;
                yield return Tap(Key.Enter);
                for (int i = 0; i < game.pressesPerBug; i++) yield return TapLetter(5);
                if (game.Document.BugCount == before) break;
            }
            yield return Click(editor.testButton);
            yield return Until(() => !game.TestsRunning, 10);
        }
        Check(game.AllTestsPassed, "all tests pass after fixing");
        yield return Shot("tests_passed");
        yield return Click(editor.shipButton);
        Check(game.CurrentPage == GameManager.Page.Invoice, "Ship opens the invoice");
        yield return new WaitForSeconds(4.6f);
        yield return Shot("invoice_small");
        Note("small job: typing done at " + timeAtEnd.ToString("0") + "s, " + Describe(game.LastInvoice) + ", focus left " + game.Focus.ToString("0"));
        Check(game.LastInvoice.stars >= 4 && game.Money == game.LastInvoice.total, "good work earns 4+ stars and the money");

        // Spend it on the keyboard.
        yield return Click(desktop.invoiceGearButton);
        yield return Shot("gear");
        yield return Click(desktop.monitorCard.buy);
        Check(!game.HasSecondMonitor, "cannot buy what you cannot afford");
        float speedBefore = game.charactersPerKey;
        yield return Click(desktop.keyboardCard.buy);
        Check(game.HasKeyboard && game.mechanicalKeyboard.activeInHierarchy && !game.basicKeyboard.activeInHierarchy, "mechanical keyboard appears on the desk");
        yield return new WaitForSecondsRealtime(0.9f);
        yield return Shot("new_keyboard");
        yield return Click(desktop.jobsTab);
        yield return Shot("job_board_after");

        // Job 2: get tired, make coffee, finish properly.
        yield return Click(desktop.cards[1].accept);
        yield return TypeUntil(() => game.Document.Coverage > 0.35f, true, 5);
        game.RestoreFocus(12 - game.Focus);             // shortcut so the test does not need another two minutes of typing
        float slow = game.CharactersPerPress;
        yield return new WaitForSecondsRealtime(0.8f);
        yield return TypeUntil(() => game.Document.Coverage > 0.4f, true, 5);
        yield return Shot("tired");
        yield return Tap(Key.Tab);
        yield return Until(() => !Player.Seated && !Player.Moving, 4);
        Check(!Player.Seated, "Tab stands up");
        yield return WalkTo(coffee);
        yield return Shot("coffee_machine");
        yield return Tap(Key.E);
        Check(coffee.Now == CoffeeMachine.State.Brewing, "E starts the coffee machine");
        yield return new WaitForSeconds(2.6f);
        yield return Shot("coffee_brewing");
        yield return Until(() => coffee.Now == CoffeeMachine.State.Ready, 8);
        yield return Tap(Key.E);
        yield return new WaitForSeconds(0.8f);
        yield return Shot("coffee_sip");
        yield return new WaitForSeconds(1.2f);
        Check(game.Focus > 95 && game.CharactersPerPress > slow * 1.8f, "coffee restores focus and typing speed (" + slow.ToString("0.0") + " to " + game.CharactersPerPress.ToString("0.0") + " characters per key)");
        yield return WalkTo(seat);
        yield return Tap(Key.E);
        yield return Until(() => Player.Seated, 4);
        Check(coffee.deskMug.activeInHierarchy, "the mug is on the desk");
        yield return TypeUntil(() => game.Document.activeLine < 0 && VisibleBug() < 0, true, 5);
        yield return Tap(Key.F5);
        yield return Until(() => !game.TestsRunning, 10);
        yield return FixAllByScrolling();
        yield return Shot("medium_done");
        yield return Tap(Key.F8);
        if (game.CurrentPage == GameManager.Page.Editor) yield return Tap(Key.F8);
        yield return new WaitForSeconds(4.6f);
        Note("medium job: " + Describe(game.LastInvoice));
        yield return Click(desktop.invoiceGearButton);
        yield return Click(desktop.monitorCard.buy);
        Check(game.HasSecondMonitor && game.secondMonitor.activeInHierarchy, "second monitor appears on the desk");
        yield return Click(desktop.jobsTab);

        // Job 3: leave bugs in and ship half of it.
        yield return Click(desktop.cards[2].accept);
        yield return TypeUntil(() => game.Document.BugCount >= 2 && game.Document.Coverage > 0.4f, false, 5);
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Shot("two_monitors");
        int bugs = game.Document.BugCount;
        yield return Click(bugWatch.rows[0]);
        Check(game.Document.ActiveLineHasBug, "clicking the bug list goes to the bug");
        for (int i = 0; i < game.pressesPerBug; i++) yield return TapLetter(5);
        Check(game.Document.BugCount == bugs - 1, "typing fixes it");
        yield return TypeUntil(() => game.Document.Coverage > 0.55f, false, 5);
        yield return Tap(Key.F8);
        yield return Tap(Key.F8);
        Check(game.CurrentPage == GameManager.Page.Invoice, "pressing ship twice sends unfinished work");
        yield return new WaitForSeconds(4.6f);
        yield return Shot("invoice_poor");
        Note("large job, half done: " + Describe(game.LastInvoice));
        Check(game.LastInvoice.stars <= 3 && game.LastInvoice.total < game.contracts[2].pay, "poor work earns less");
        yield return Click(desktop.nextButton);
        Check(game.CurrentPage == GameManager.Page.DayDone, "after three jobs the day is done");
        yield return Shot("day_done");
        yield return Tap(Key.Tab);
        yield return Until(() => !Player.Seated && !Player.Moving, 4);
        yield return new WaitForSecondsRealtime(0.3f);
        yield return Shot("desk_upgraded");

        yield return WalkTo(radio);
        bool music = game.sound.MusicOn;
        yield return Tap(Key.E);
        Check(game.sound.MusicOn != music, "radio switches the music");
        yield return Shot("bookshelf");

        yield return Tap(Key.Escape);
        restarted = true;
        yield return Click(hud.restartButton);
    }

    IEnumerator AfterRestart()
    {
        yield return new WaitForSecondsRealtime(1f);
        bool fresh = game.Money == game.startingMoney && !game.HasKeyboard && !game.HasSecondMonitor && !game.Playing && Time.timeScale == 1
            && Array.TrueForAll(game.contracts, c => !c.finished) && hud.introPanel.activeInHierarchy;
        Check(fresh, "Restart gives a fresh day");
        yield return Tap(Key.Enter);
        Check(game.Playing, "Enter starts the day too");
        yield return Shot("after_restart");
        Finish();
    }

    void CheckInvoiceMaths()
    {
        Contract c = game.contracts[0];
        Invoice perfect = Invoice.Create(c, 1f, 10, 10, 0, 10);
        Invoice late = Invoice.Create(c, 1f, 10, 10, 0, c.timeBudget * 2.5f);
        Invoice buggy = Invoice.Create(c, 1f, 10, 10, 5, 10);
        Invoice nothing = Invoice.Create(c, 0.1f, 1, 10, 0, 10);
        Check(perfect.stars == 5 && perfect.total > c.pay, "invoice: perfect work gets 5 stars and a tip");
        Check(late.stars < 5 && late.total < c.pay && late.total > 0, "invoice: late work costs money (" + late.stars + " stars, $" + late.total + ")");
        Check(buggy.stars < 4 && buggy.total < c.pay, "invoice: buggy work costs money (" + buggy.stars + " stars, $" + buggy.total + ")");
        Check(nothing.rejected && nothing.total == 0 && nothing.stars == 1, "invoice: untouched file is rejected");
    }

    // ---------- robot hands ----------

    IEnumerator TypeUntil(Func<bool> done, bool fixBugs, float speed)
    {
        // At 60 frames a second and 5x speed this is about 6 presses per game second, like a person mashing keys.
        Time.timeScale = speed;
        float limit = Time.realtimeSinceStartup + 40;
        while (!done() && Time.realtimeSinceStartup < limit)
        {
            if (fixBugs && !game.Document.ActiveLineHasBug && VisibleBug() >= 0) yield return Tap(Key.Enter);
            yield return TapLetter(speed);
        }
        Time.timeScale = 1;
    }

    IEnumerator TapLetter(float speed)
    {
        float wait = 1f / 6f / speed;                 // real seconds between presses
        float start = Time.realtimeSinceStartup;
        yield return Tap(Key.A + UnityEngine.Random.Range(0, 26));
        while (Time.realtimeSinceStartup - start < wait) yield return null;
    }

    int VisibleBug()
    {
        for (int i = 0; i < editor.rows.Length; i++)
            if (editor.rows[i].gameObject.activeInHierarchy && editor.rows[i].LineIndex >= 0 && game.Document.lines[editor.rows[i].LineIndex].hasBug) return editor.rows[i].LineIndex;
        return -1;
    }

    IEnumerator FixAllByScrolling()
    {
        int guard = 0;
        while (game.Document.BugCount > 0 && guard++ < 8)
        {
            CodeTest failed = game.Document.tests.Find(t => t.state == CodeTest.State.Failed);
            if (failed != null) yield return ClickOn(editor.testRows[game.Document.tests.IndexOf(failed)].transform);
            else if (VisibleBug() >= 0) yield return Tap(Key.Enter);
            for (int i = 0; i < game.pressesPerBug; i++) yield return TapLetter(5);
            yield return Tap(Key.F5);
            yield return Until(() => !game.TestsRunning, 10);
        }
    }

    IEnumerator Tap(Key key)
    {
        held.Add(key); SendKeys();
        yield return null;
        yield return null;
        held.Remove(key); SendKeys();
        yield return null;
    }

    void SendKeys()
    {
        var state = new KeyboardState();
        foreach (Key k in held) state.Set(k, true);
        InputSystem.QueueStateEvent(keys, state);
    }

    void SendMouse(Vector2 delta, bool button)
    {
        var state = new MouseState { position = pointer, delta = delta };
        InputSystem.QueueStateEvent(mouse, button ? state.WithButton(MouseButton.Left) : state);
    }

    IEnumerator Click(Button button) => ClickOn(button.transform);

    IEnumerator ClickOn(Transform target)
    {
        // Move there first and wait for the camera lean to settle, as a hand would.
        for (int i = 0; i < 25; i++) { pointer = ScreenPoint(target); SendMouse(Vector2.zero, false); yield return null; }
        pointer = ScreenPoint(target);
        SendMouse(Vector2.zero, true);
        yield return null; yield return null;
        SendMouse(Vector2.zero, false);
        yield return null; yield return null; yield return null;
    }

    Vector2 ScreenPoint(Transform target)
    {
        var rect = (RectTransform)target;
        Vector3 centre = rect.TransformPoint(rect.rect.center);
        Canvas canvas = target.GetComponentInParent<Canvas>().rootCanvas;
        return canvas.renderMode == RenderMode.WorldSpace ? (Vector2)Player.view.WorldToScreenPoint(centre) : (Vector2)centre;
    }

    IEnumerator LookAround()
    {
        for (int i = 0; i < 60; i++) { SendMouse(new Vector2(-10, 0), false); yield return null; }
        yield return Shot("room_left");
        for (int i = 0; i < 120; i++) { SendMouse(new Vector2(12, 0), false); yield return null; }
        yield return Shot("room_right");
    }

    // Turns with mouse movement and walks with W, sliding sideways if furniture is in the way.
    IEnumerator WalkTo(Interactable goal)
    {
        float limit = Time.realtimeSinceStartup + 14;
        float stuck = 0;
        while (Time.realtimeSinceStartup < limit)
        {
            Vector3 eye = Player.view.transform.position;
            Vector3 to = goal.focusPoint.position - eye;
            Vector3 angles = Quaternion.LookRotation(to).eulerAngles;
            Vector3 now = Player.view.transform.eulerAngles;
            float yaw = Mathf.DeltaAngle(now.y, angles.y), pitch = Mathf.DeltaAngle(now.x, angles.x);
            float flat = new Vector2(to.x, to.z).magnitude;
            bool near = Player.Target == goal && flat < 1.35f;
            if (near && Mathf.Abs(yaw) < 3) break;
            SendMouse(new Vector2(Mathf.Clamp(yaw, -6, 6), Mathf.Clamp(-pitch, -4, 4)) / Player.mouseSensitivity * 0.5f, false);
            Vector3 before = Player.transform.position;
            held.Clear();
            if (Mathf.Abs(yaw) < 25 && !near) held.Add(Key.W);
            if (stuck > 0.4f) held.Add(stuck % 3f < 1.7f ? Key.D : Key.A);
            SendKeys();
            yield return null;
            bool blocked = held.Contains(Key.W) && (Player.transform.position - before).magnitude < Player.walkSpeed * Time.deltaTime * 0.35f;
            stuck = blocked || stuck > 0.4f && stuck < 1.2f ? stuck + Time.deltaTime : 0;
        }
        held.Clear(); SendKeys(); SendMouse(Vector2.zero, false);
        yield return null; yield return null;
        Check(Player.Target == goal, "walked to the " + goal.name + " with WASD and mouse");
    }

    IEnumerator Until(Func<bool> done, float seconds)
    {
        float limit = Time.realtimeSinceStartup + seconds;
        while (!done() && Time.realtimeSinceStartup < limit) yield return null;
        yield return null;
    }

    // ---------- reporting ----------

    static string Describe(Invoice i) => i.stars + " stars, $" + i.total + ", " + (i.coverage * 100).ToString("0") + "% tidy, " + i.bugsShipped + " bugs, " + i.timeUsed.ToString("0") + "s of " + i.timeBudget + "s";
    static void Note(string text) => results.Add("INFO " + text);
    static void Check(bool ok, string what)
    {
        if (!ok) failures++;
        results.Add((ok ? "PASS " : "FAIL ") + what);
    }

    IEnumerator Shot(string name)
    {
        yield return new WaitForEndOfFrame();
        Texture2D image = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(folder, (++shots).ToString("00") + "_" + name + ".png"), image.EncodeToPNG());
        Destroy(image);
    }

    static void Finish()
    {
        Check(errors == 0, "no errors in the log");
        results.Insert(0, failures == 0 ? "RESULT PASS" : "RESULT FAIL (" + failures + ")");
        results.Add("INFO average frame rate " + (Time.frameCount / Time.realtimeSinceStartup).ToString("0"));
        File.WriteAllLines(Path.Combine(folder, "result.txt"), results);
        Application.Quit(failures == 0 ? 0 : 1);
    }
}
