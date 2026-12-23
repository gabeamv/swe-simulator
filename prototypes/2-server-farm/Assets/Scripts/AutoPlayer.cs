using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

/// <summary>
/// Test robot. Only exists when the game is started with  -autoplay &lt;folder&gt;.
/// It presses keys on a virtual keyboard, so it plays through the same bindings and physics as a person,
/// takes screenshots, writes result.txt and quits. You can ignore or delete this file.
/// </summary>
public class AutoPlayer : MonoBehaviour
{
    public static bool Active { get; private set; }

    readonly StringBuilder report = new StringBuilder();
    readonly HashSet<Key> keys = new HashSet<Key>();
    string folder;
    int failures, errors, shot;
    float started;
    Keyboard keyboard;
    Mouse mouse;
    GameDirector game;
    Hud hud;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        string[] args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-autoplay");
        if (i < 0 || i + 1 >= args.Length) return;
        Active = true;
        var go = new GameObject("AutoPlayer");
        DontDestroyOnLoad(go);
        go.AddComponent<AutoPlayer>().folder = args[i + 1];
    }

    IEnumerator Start()
    {
        Directory.CreateDirectory(folder);
        started = Time.realtimeSinceStartup;
        Application.logMessageReceived += (message, stack, type) =>
        {
            if (type != LogType.Exception && type != LogType.Error) return;
            errors++;
            report.AppendLine("LOG " + type + ": " + message);
        };
        Application.runInBackground = true;
        QualitySettings.vSyncCount = 0;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        keyboard = InputSystem.AddDevice<Keyboard>("AutoKeyboard");
        mouse = InputSystem.AddDevice<Mouse>("AutoMouse");
        Find();
        StartCoroutine(Watchdog());

        yield return Playthrough();
        yield return EdgeCases();
        yield return PartialRun();
        Finish();
    }

    void Find()
    {
        game = FindAnyObjectByType<GameDirector>();
        hud = FindAnyObjectByType<Hud>();
    }

    IEnumerator Watchdog()
    {
        while (Time.realtimeSinceStartup - started < 280f) yield return null;
        Check(false, "finished before the 280 s watchdog (stage " + game.Stage + ", tractor " + game.Tractor.Position + ")");
        yield return Shot("watchdog");
        Finish();
    }

    void Finish()
    {
        Check(errors == 0, "no errors or exceptions logged (" + errors + ")");
        report.Insert(0, (failures == 0 ? "PASS" : "FAIL (" + failures + ")") + "\n");
        report.AppendLine("Real seconds: " + (Time.realtimeSinceStartup - started).ToString("0"));
        File.WriteAllText(Path.Combine(folder, "result.txt"), report.ToString());
        Application.Quit(failures == 0 ? 0 : 1);
    }

    void Check(bool ok, string what)
    {
        if (!ok) failures++;
        report.AppendLine((ok ? "ok    " : "FAIL  ") + what);
    }

    void Note(string what) => report.AppendLine("      " + what);

    // ---------------------------------------------------------------- the main run

    IEnumerator Playthrough()
    {
        yield return new WaitForSecondsRealtime(1.5f);
        Check(game.State == GameState.Intro, "starts on the intro panel");
        yield return Shot("intro");
        yield return Click(hud.StartButton);
        Check(game.State == GameState.Playing, "clicking Start work begins the contract");
        yield return FrameRate("empty farm");
        float loudest = 0f;
        var samples = new float[1024];
        for (int i = 0; i < 40; i++)
        {
            AudioListener.GetOutputData(samples, 0);
            foreach (float v in samples) loudest = Mathf.Max(loudest, Mathf.Abs(v));
            yield return null;
        }
        Check(loudest > 0.005f && loudest < 0.98f, "engine and ambience are audible and not clipping (peak " + loudest.ToString("0.000") + ")");

        Time.captureDeltaTime = 1f / 30f;     // from here on, run as fast as the PC can draw
        yield return Seconds(1f);
        yield return Shot("start");

        yield return FetchFrom(game.Plough);
        yield return Shot("plough attached");
        yield return WorkField(game.Plough, new[] { 0, 2, 4, 1, 3 }, "ploughing");
        Check(game.Field.PloughedFraction > 0.95f, "ploughed " + game.Field.PloughedFraction.ToString("P1"));

        yield return FetchFrom(game.Seeder);
        yield return WorkField(game.Seeder, new[] { 0, 2, 4, 1, 3 }, "seeding");
        Check(game.Field.SeededFraction > 0.93f, "seeded " + game.Field.SeededFraction.ToString("P1") + ", racks " + game.Crop.Planted);
        Check(game.Bugs.Reported > 0, "bugs arrived during growth: " + game.Bugs.Reported + ", cleared so far " + game.Bugs.Cleared);

        yield return FetchFrom(game.Harvester);
        Note("ripe when harvester attached: " + game.Crop.Ripe + " of " + game.Crop.Standing);
        yield return Shot("harvester attached");
        Time.captureDeltaTime = 0f;
        yield return FrameRate("full crop, in view of the field");
        Time.captureDeltaTime = 1f / 30f;
        yield return WorkField(game.Harvester, new[] { 0, 2, 4, 1, 3 }, "harvesting");
        // Go round again for racks that were not ripe the first time.
        if (game.Stage == Stage.Harvest)
        {
            Note("second lap needed for " + game.Crop.Standing + " racks");
            yield return WorkField(game.Harvester, new[] { 4, 2, 0, 3, 1 }, "second lap");
        }
        Check(game.HarvestedFraction > 0.95f, "harvested " + game.HarvestedFraction.ToString("P1") + ", load " + game.Harvester.Load);
        Check(game.Stage == Stage.Deliver, "objective switched to delivery");

        yield return DriveToPit();
        yield return Shot("at the pit");
        yield return Tap(Key.E);
        Check(game.Harvester.Unloading, "E starts unloading");
        yield return Seconds(3.5f);
        yield return Shot("unloading");
        for (float t = 0f; t < 15f && game.State != GameState.Summary; t += Time.deltaTime) yield return null;
        Check(game.State == GameState.Summary, "summary appears after unloading");
        yield return Seconds(1f);
        yield return Shot("summary");
        Result r = game.Result;
        Note("grade " + r.grade + " score " + r.score.ToString("0.0") + " coverage " + r.coverage.ToString("P0") + " yield " + r.yield.ToString("P0")
           + " straight " + r.straightness.ToString("P0") + " time " + r.seconds.ToString("0") + "s pay $" + r.TotalPay + " racks " + r.racks + " bugs " + r.bugsCleared + "/" + r.bugsReported);
        Check(r.racks == game.Harvester.TotalHarvested, "every harvested rack was delivered");
        Check(r.TotalPay > 1500, "a good run pays well");
    }

    IEnumerator DriveToPit()
    {
        yield return ToHeadland();
        yield return GoTo(new Vector3(25f, 0f, -14f), 5f, false);
        yield return FollowLine(new Vector3(29f, 0f, -13f), new Vector3(29f, 0f, -29f), 3f, true);
        Check(game.AtPit(), "trailer stopped over the intake grate (" + game.Harvester.TrailerRear + ")");
    }

    /// <summary>One row only, with part of it ploughed up again, handed in with Enter at the grate.</summary>
    IEnumerator PartialRun()
    {
        Time.captureDeltaTime = 0f;
        yield return Click(hud.AgainButton);
        yield return new WaitForSecondsRealtime(1f);
        Find();
        yield return Tap(Key.Enter);
        Time.captureDeltaTime = 1f / 30f;
        yield return FetchFrom(game.Plough);
        yield return WorkField(game.Plough, new[] { 0 }, "partial plough");
        yield return FetchFrom(game.Seeder);
        yield return WorkField(game.Seeder, new[] { 0 }, "partial seed");
        int planted = game.Crop.Planted;
        yield return FetchFrom(game.Plough);
        yield return GoTo(new Vector3(25.2f, 0f, -4.9f), 3.2f, false);
        yield return FollowLine(new Vector3(28f, 0f, -7.9f), new Vector3(17.7f, 0f, -7.9f), 3f);
        yield return Tap(Key.F);
        yield return FollowLine(new Vector3(28f, 0f, -7.9f), new Vector3(8f, 0f, -7.9f), 5f);
        yield return Tap(Key.F);
        Check(game.Crop.Planted < planted && game.Crop.Planted > 0, "ploughing over planted racks removes them (" + planted + " to " + game.Crop.Planted + ")");
        yield return FollowLine(new Vector3(8f, 0f, -7.9f), new Vector3(-23f, 0f, -7.9f), 7f);
        yield return FetchFrom(game.Harvester);
        yield return WorkField(game.Harvester, new[] { 0 }, "partial harvest");
        Check(game.Harvester.Load > 0, "part load collected: " + game.Harvester.Load);
        yield return DriveToPit();
        yield return Tap(Key.E);
        yield return Seconds(8f);
        Check(game.State == GameState.Playing && game.DeliveredRacks > 0, "a part load does not end the contract");
        Check(game.Prompt.Contains("Enter"), "Enter is offered at the grate: " + game.Prompt);
        yield return Tap(Key.Enter);
        yield return Seconds(0.5f);
        Result r = game.Result;
        Check(game.State == GameState.Summary && (r.grade == "D" || r.grade == "F"), "part of a field gets a low grade: " + r.grade + " " + r.score.ToString("0") + ", $" + r.TotalPay);
        yield return Shot("summary partial");
    }

    IEnumerator EdgeCases()
    {
        Time.captureDeltaTime = 0f;
        yield return Click(hud.AgainButton);
        yield return new WaitForSecondsRealtime(1f);
        Find();
        Check(game.State == GameState.Intro && game.Crop.Planted == 0 && game.Field.PloughedFraction == 0f && game.Seconds == 0f, "Work it again resets everything");
        yield return Tap(Key.Enter);
        Check(game.State == GameState.Playing, "Enter also starts the contract");

        yield return Tap(Key.Escape);
        float clock = game.Seconds;
        yield return new WaitForSecondsRealtime(0.6f);
        Check(game.State == GameState.Paused && Mathf.Approximately(game.Seconds, clock), "Esc pauses and stops the clock");
        Check(Cursor.lockState == CursorLockMode.None, "cursor is free while paused");
        yield return Shot("paused");
        yield return Tap(Key.Escape);
        Check(game.State == GameState.Playing, "Esc again resumes");

        yield return Tap(Key.F);
        Check(game.Attached == null, "F with nothing attached does nothing");
        float before = game.FollowCamera.transform.eulerAngles.y;
        for (int i = 0; i < 10; i++)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(800, 450), delta = new Vector2(40f, 0f) });
            yield return null;
        }
        yield return null;
        Check(Mathf.Abs(Mathf.DeltaAngle(before, game.FollowCamera.transform.eulerAngles.y)) > 10f, "mouse orbits the camera");

        Time.captureDeltaTime = 1f / 30f;
        yield return FetchFrom(game.Seeder);
        Check(game.Attached == game.Seeder, "seeder can be taken before ploughing");
        yield return Tap(Key.F);
        yield return FollowLine(new Vector3(24f, 0f, 0f), new Vector3(4f, 0f, 0f), 5f);
        Check(game.Crop.Planted == 0 && game.Seeder.Working, "seeding unploughed ground plants nothing");

        Press(Key.W, false);
        yield return Hold(Key.S, 3f);
        Check(game.Tractor.Speed < -1f, "S brakes and then reverses (" + game.Tractor.Speed.ToString("0.0") + " m/s)");
        yield return Tap(Key.R);
        yield return Seconds(0.2f);
        Check(Mathf.Abs(game.Tractor.Position.x - FarmLayout.LaneX) < 0.5f, "R puts the tractor back on the lane");
        // Drive straight at the shed: it has to stop us.
        Press(Key.D, true);
        yield return Hold(Key.W, 6f);
        Press(Key.D, false);
        Vector3 p = game.Tractor.Position;
        Check(p.x > -31f && p.x < 45f && p.z > -42f && p.z < 21f, "stays inside the fences " + p);
        yield return Hold(Key.W, 14f);
        p = game.Tractor.Position;
        Check(p.x > -31f && p.x < 45f && p.z > -42f && p.z < 21f, "still inside after driving at a wall " + p);
        yield return Shot("against a wall");

        game.Finish();
        yield return Seconds(0.5f);
        Check(game.State == GameState.Summary && game.Result.grade == "F" && game.Result.TotalPay == 0, "handing in an untouched field gives F and no pay");
        yield return Shot("summary F");
    }

    // ---------------------------------------------------------------- driving

    static readonly float[] rowZ = { -7.9f, -3.95f, 0f, 3.95f, 7.9f };

    IEnumerator FetchFrom(Implement implement)
    {
        float bayZ = implement.bay.position.z - 1.2f;
        if (game.Tractor.Position.x < 22f) yield return ToHeadland();
        if (game.Tractor.Position.z > -16f)
        {
            yield return GoTo(new Vector3(24f, 0f, -14f), 5f, false);
        }
        yield return FollowLine(new Vector3(29f, 0f, -18f), new Vector3(29f, 0f, bayZ), 5f);
        yield return Stop();
        Check(game.Prompt.Contains("<b>E</b>"), "prompt at the " + implement.displayName + " bay: " + game.Prompt);
        yield return Shot("bay " + implement.displayName);
        yield return Tap(Key.E);
        yield return Seconds(1.3f);
        Check(game.Attached == implement, "E attaches the " + implement.displayName);
        if (game.Attached != implement) Finish();
    }

    /// <summary>From wherever the last row ended, go round the outside of the field to the lane side.</summary>
    IEnumerator ToHeadland()
    {
        Vector3 p = game.Tractor.Position;
        if (p.x < -15f) yield return GoTo(new Vector3(-25f, 0f, -12f), 3f, false);
        if (p.x < 15f) yield return FollowLine(new Vector3(-22f, 0f, -14f), new Vector3(21f, 0f, -14f), 7f);
    }

    IEnumerator WorkField(Implement implement, int[] order, string label)
    {
        bool west = true;
        for (int n = 0; n < order.Length; n++)
        {
            float z = rowZ[order[n]], sign = west ? -1f : 1f;
            var a = new Vector3(-28f * sign, 0f, z);
            // Line up on the headland, then lower as the tool reaches the edge of the field.
            float tool = implement.WorkOffset;
            float turnX = tool > 0f ? 28f : 25.2f;
            float dz = game.Tractor.Position.z - z;
            if (Mathf.Abs(dz) > 2f) yield return GoTo(new Vector3(-turnX * sign, 0f, z + (tool > 0f ? 4f : 3f) * Mathf.Sign(dz)), 3.2f, false);
            yield return FollowLine(a, new Vector3((-20.3f - tool) * sign, 0f, z), n == 0 ? 3f : 3.4f, false, () =>
            {
                float toolX = (game.Tractor.Position.x + game.Tractor.transform.forward.x * tool) * sign;
                bool aligned = game.Tractor.transform.forward.x * sign > 0.9f;
                if (!implement.Lowered && aligned && toolX > -23.5f) StartCoroutine(Tap(Key.F));
            });
            if (!implement.Lowered) yield return Tap(Key.F);
            bool shotTaken = false;
            yield return FollowLine(a, new Vector3((20.1f - tool) * sign, 0f, z), 6.2f, false, () =>
            {
                float x = game.Tractor.Position.x * sign;
                if (!shotTaken && x > -2f && n != 3)
                {
                    shotTaken = true;
                    StartCoroutine(Shot(label + " row " + (n + 1)));
                }
                if (!shotTaken && n == 3 && x > -2f)
                {
                    shotTaken = true;
                    StartCoroutine(CabShot(label));
                }
            });
            yield return Tap(Key.F);
            west = !west;
        }
        yield return Shot(label + " done");
    }

    IEnumerator CabShot(string label)
    {
        yield return Tap(Key.C);
        yield return Seconds(0.4f);
        yield return Shot(label + " cab");
        yield return Tap(Key.C);
    }

    /// <summary>Steers onto the line a-b and along it until past b. Bang-bang steering, exactly like tapping A and D.</summary>
    IEnumerator FollowLine(Vector3 a, Vector3 b, float speed, bool stop = false, Action each = null)
    {
        Vector3 dir = (b - a).normalized;
        float t0 = Time.time;
        while (true)
        {
            Vector3 p = game.Tractor.Position;
            float along = Vector3.Dot(p - a, dir);
            if (along > (b - a).magnitude) break;
            if (Time.time - t0 > 60f) { Check(false, "stuck following a line near " + p); break; }
            float off = Mathf.Abs(Vector3.Dot(p - a, new Vector3(dir.z, 0f, -dir.x)));
            float look = Mathf.Lerp(3.2f, 5.5f, Mathf.Clamp01(1f - off / 3f));
            float facing = Vector3.Dot(game.Tractor.transform.forward, dir);
            Steer(a + dir * (along + look), facing < 0.9f || off > 1f ? Mathf.Min(speed, 3f) : speed);
            each?.Invoke();
            yield return null;
        }
        Press(Key.A, false); Press(Key.D, false);
        if (stop) yield return Stop();
    }

    IEnumerator GoTo(Vector3 target, float speed, bool stop)
    {
        float t0 = Time.time;
        while (true)
        {
            Vector3 d = target - game.Tractor.Position;
            d.y = 0f;
            if (d.magnitude < 1.8f) break;
            if (Time.time - t0 > 40f) { Check(false, "stuck going to " + target + " from " + game.Tractor.Position); break; }
            Steer(target, Mathf.Min(speed, stop ? 0.8f + d.magnitude * 0.5f : speed));
            yield return null;
        }
        if (stop) yield return Stop();
    }

    void Steer(Vector3 target, float speed)
    {
        TractorController t = game.Tractor;
        Vector3 local = Quaternion.Inverse(t.Rotation) * (target - t.Position);
        float angle = Mathf.Atan2(local.x, local.z);
        float want = Mathf.Abs(angle) > 1.5f ? Mathf.Sign(angle) * 60f
                   : Mathf.Atan(2f * 2.45f * Mathf.Sin(angle) / Mathf.Max(1f, new Vector2(local.x, local.z).magnitude)) * Mathf.Rad2Deg;
        float error = want - t.SteerAngle;
        Press(Key.D, error > 2f);
        Press(Key.A, error < -2f);
        Press(Key.W, t.Speed < speed);
        Press(Key.S, t.Speed > speed + 0.7f);
    }

    IEnumerator Stop()
    {
        Press(Key.W, false); Press(Key.A, false); Press(Key.D, false);
        for (float t = 0f; t < 6f && Mathf.Abs(game.Tractor.Speed) > 0.3f; t += Time.deltaTime)
        {
            Press(Key.S, game.Tractor.Speed > 0.5f);
            yield return null;
        }
        Press(Key.S, false);
        yield return Seconds(0.3f);
    }

    // ---------------------------------------------------------------- virtual keyboard and mouse

    void Press(Key key, bool down)
    {
        bool changed = down ? keys.Add(key) : keys.Remove(key);
        if (!changed) return;
        var all = new Key[keys.Count];
        keys.CopyTo(all);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(all));
    }

    IEnumerator Tap(Key key)
    {
        Press(key, true);
        yield return null;
        yield return null;
        Press(key, false);
        yield return null;
        yield return null;
    }

    IEnumerator Hold(Key key, float seconds)
    {
        Press(key, true);
        yield return Seconds(seconds);
        Press(key, false);
    }

    IEnumerator Click(Button button)
    {
        bool clicked = false;
        button.onClick.AddListener(() => clicked = true);
        string name = button.name;
        Vector2 at = RectTransformUtility.WorldToScreenPoint(null, ((RectTransform)button.transform).TransformPoint(((RectTransform)button.transform).rect.center));
        InputSystem.QueueStateEvent(mouse, new MouseState { position = at });
        yield return null; yield return null;
        InputSystem.QueueStateEvent(mouse, new MouseState { position = at }.WithButton(MouseButton.Left));
        yield return null; yield return null;
        InputSystem.QueueStateEvent(mouse, new MouseState { position = at });
        yield return null; yield return null; yield return null;
        Check(clicked, "virtual mouse click reached the button " + name);
        if (!clicked) { button.onClick.Invoke(); yield return null; yield return null; }
    }

    static IEnumerator Seconds(float s)
    {
        for (float t = 0f; t < s; t += Time.deltaTime) yield return null;
    }

    IEnumerator FrameRate(string label)
    {
        yield return new WaitForSecondsRealtime(0.5f);
        int f0 = Time.frameCount;
        float t0 = Time.realtimeSinceStartup;
        yield return new WaitForSecondsRealtime(2f);
        Note("frame rate, " + label + ": " + ((Time.frameCount - f0) / (Time.realtimeSinceStartup - t0)).ToString("0") + " fps at " + Screen.width + "x" + Screen.height);
    }

    IEnumerator Shot(string label)
    {
        shot++;
        Note("[" + (Time.realtimeSinceStartup - started).ToString("0") + " s real, " + game.Seconds.ToString("0") + " s game, frame " + Time.frameCount + "] " + label);
        string file = shot.ToString("00") + "-" + label.Replace(' ', '-').ToLower() + ".png";
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, file));
        yield return null;
        yield return null;
    }
}
