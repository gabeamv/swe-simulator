using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

/// <summary>
/// Test robot. Does nothing unless the game is started with: -autoplay SOME_FOLDER -scenario NAME
///   tour     looks at every room and screen and saves pictures
///   checks   tries every control, task, machine, entry, dying and restarting
///   win      plays the whole night sensibly and should survive
///   pistol   plays the night but ignores the machines, and should run out of bullets
///   passive  does nothing at all and should be killed
/// It uses fake keyboard and mouse devices, so it goes through the same input code as a person.
/// </summary>
public class AutoPlayer : MonoBehaviour
{
    public GameManager game;
    public Hud hud;
    public HouseScreen house;

    static bool started, restarted;
    static string folder, scenario;
    static float speed = 1;
    static readonly List<string> results = new List<string>();
    static int shots, failures, errors;

    Keyboard keys;
    Mouse mouse;
    Vector2 pointer = new Vector2(800, 450);
    bool leftDown, rightDown;
    readonly HashSet<Key> held = new HashSet<Key>();
    static bool Night => scenario == "win" || scenario == "pistol";
    bool ranDry;
    PlayerController Player => game.player;
    TaskScreen Tasks => game.taskScreen;

    static string Arg(string name, string otherwise)
    {
        string[] args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, name);
        return at >= 0 && at + 1 < args.Length ? args[at + 1] : otherwise;
    }

    void Start()
    {
        folder = Arg("-autoplay", null);
        if (folder == null) { enabled = false; return; }
        scenario = Arg("-scenario", "tour");
        speed = float.Parse(Arg("-speed", "1"), System.Globalization.CultureInfo.InvariantCulture);
        UnityEngine.Random.InitState(int.Parse(Arg("-seed", "1")));
        Directory.CreateDirectory(folder);
        Application.runInBackground = true;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        Player.neverLockCursor = true;
        if (!started)
        {
            started = true;
            Application.logMessageReceived += OnLog;
            foreach (InputDevice d in new List<InputDevice>(InputSystem.devices)) if (d is Keyboard || d is Mouse) InputSystem.DisableDevice(d);
        }
        keys = InputSystem.AddDevice<Keyboard>("RobotKeyboard" + (restarted ? "2" : ""));
        mouse = InputSystem.AddDevice<Mouse>("RobotMouse" + (restarted ? "2" : ""));
        if (restarted) { StartCoroutine(AfterRestart()); return; }
        StartCoroutine(Guard());
        StartCoroutine(scenario == "checks" ? Checks() : Night ? PlayNight() : scenario == "passive" ? Passive() : Tour());
    }

    static void OnLog(string message, string stack, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        errors++;
        if (errors < 10) results.Add("LOG " + type + ": " + message + " " + stack.Split('\n')[0]);
    }

    IEnumerator Guard()
    {
        yield return new WaitForSecondsRealtime(540);
        Check(false, "finished in time (phase " + game.Now + ")");
        yield return Shot("timeout");
        Finish();
    }

    // ---------- tour ----------

    IEnumerator Tour()
    {
        game.holdClock = true;
        yield return new WaitForSecondsRealtime(2f);
        yield return Shot("title");
        yield return Click(hud.startButton);
        yield return new WaitForSecondsRealtime(2.5f);
        yield return Shot("opening");
        yield return Tap(Key.Space);
        yield return new WaitForSecondsRealtime(0.7f);
        yield return Shot("control_room");
        Toggle(Circuit.Stairs); Toggle(Circuit.Kitchen);
        yield return Look("control_desk", V(-3.5f, -2.9f, -0.6f), V(-3.7f, -1.9f, -3));
        yield return Look("store", V(-0.7f, -2.9f, -2.2f), V(5, -2, -0.5f));
        yield return Look("passage", V(-4, -2.9f, 5.4f), V(3, -1.9f, 5.4f));
        yield return Look("stairs_up", V(-0.66f, -2.9f, 5.6f), V(-0.66f, -0.8f, 1));
        yield return Look("laundry", V(-2.0f, -2.9f, 2.0f), V(-5, -2.0f, 3.8f));
        yield return Look("hall", V(0.3f, 0, 0.3f), V(-0.2f, 1.2f, -4));
        yield return Look("front_hall", V(0, 0, -1.6f), V(0, 1.2f, -4.5f));
        yield return Look("living", V(-1.9f, 0, -1.3f), V(-5, 1, 1.4f));
        yield return Look("living_tv", V(-5.8f, 0, 0.6f), V(-3, 1, 4.2f));
        yield return Look("window", V(-3.9f, 0, -3.2f), V(-2.5f, 1.4f, -12));
        yield return Look("kitchen", V(1.8f, 0, 0.1f), V(5.4f, 1, 3.4f));
        yield return Look("utility", V(1.9f, 0, -1.6f), V(5.7f, 0.7f, -3.9f));
        Enemy a = game.Spawn(Side.Front, false), b = game.Spawn(Side.Patio, false), c = game.Spawn(Side.Hatch, true);
        a.agent.Warp(V(-3.4f, 0, -10)); b.agent.Warp(V(-9.5f, 0, 0.3f)); c.agent.Warp(V(11, 0, -2));
        Player.neverLockCursor = true;
        yield return Look("enemy_window", V(-4.2f, 0, -3.3f), V(-1f, 1.2f, -9), 1.0f);
        yield return SitDown();
        yield return new WaitForSecondsRealtime(1.2f);
        yield return Shot("seated_power");
        for (int i = 0; i < 3; i++) { yield return Click(Tasks.tabs[i]); yield return new WaitForSecondsRealtime(0.3f); yield return Shot("seated_tab_" + i); }
        for (int i = 0; i < 8; i++) { game.cameras.feeds[i].broken = false; yield return Click(house.feedButtons[i]); yield return new WaitForSecondsRealtime(0.4f); yield return Zoomed("cam_" + (i + 1)); }
        a.PlaceInside(V(0.3f, 0, -1.4f)); b.PlaceInside(V(-3.6f, 0, -0.4f)); c.PlaceInside(V(4.6f, 0, 0.8f));
        for (int i = 4; i < 7; i++) { yield return Click(house.feedButtons[i]); yield return new WaitForSecondsRealtime(0.4f); yield return Zoomed("cam_inside_" + (i + 1)); }
        yield return Tap(Key.Tab);
        yield return new WaitForSecondsRealtime(1);
        // Face to face, lit by torch, then in the dark.
        foreach (Enemy e in game.enemies) { e.PlaceInside(V(5, -2.9f, 5.4f)); e.Stun(100); }
        a.agent.Warp(V(1.2f, -2.9f, 5.4f)); a.transform.rotation = Quaternion.Euler(0, 250, 0); c.agent.Warp(V(2.6f, -2.9f, 5.6f)); c.transform.rotation = Quaternion.Euler(0, 270, 0);
        yield return Look("enemies_dark", V(-2.2f, -2.9f, 5.3f), V(1.2f, -1.6f, 5.4f));
        Player.torch.enabled = true;
        yield return Look("enemies_torch", V(-1.0f, -2.9f, 5.3f), V(1.2f, -1.6f, 5.4f));
        rightDown = true; SendMouse(Vector2.zero);
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Shot("aiming");
        leftDown = true; SendMouse(Vector2.zero); yield return null; yield return null; yield return Shot("firing"); leftDown = rightDown = false; SendMouse(Vector2.zero);
        Player.torch.enabled = false;
        yield return Tap(Key.Q);
        yield return new WaitForSecondsRealtime(0.6f);
        yield return Shot("tablet");
        yield return Tap(Key.Q);
        a.PlaceInside(V(-4, 0, -1)); a.Stun(100);
        Toggle(Circuit.Kitchen); Toggle(Circuit.Strobe); Toggle(Circuit.Television);
        yield return null;
        game.machines[1].Trigger("you"); game.machines[2].Trigger("you");
        yield return Look("strobe_tv", V(-1.7f, 0, -1.2f), V(-4, 1, 1), 0.5f);
        Toggle(Circuit.Strobe); Toggle(Circuit.Television); Toggle(Circuit.Kitchen);
        yield return null;
        c.PlaceInside(V(4.5f, 0, 3.3f));
        game.machines[4].Trigger("you");
        yield return Look("sprinklers", V(1.8f, 0, 0.1f), V(4.6f, 1, 3), 1.6f);
        game.machines[5].Trigger("you");
        yield return new WaitForSecondsRealtime(0.4f);
        yield return Shot("live_floor");
        game.power.CutPower();
        yield return Look("blackout_hall", V(0.5f, 0, 0.3f), V(0, 1.2f, -4));
        Player.torch.enabled = true;
        yield return Look("blackout_utility_torch", V(2.2f, 0, -1.6f), V(5.7f, 0.7f, -3.9f));
        results.Add("INFO average frame rate " + (Time.frameCount / Time.realtimeSinceStartup).ToString("0"));
        Finish();
    }

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    void Toggle(Circuit c) => game.power.Toggle(c);

    IEnumerator Teleport(Vector3 at, float yaw)
    {
        var body = Player.GetComponent<CharacterController>();
        body.enabled = false; Player.transform.position = at + Vector3.up * 0.03f; body.enabled = true;
        yield return null;
        yield return TurnTo(Player.EyePoint + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 5, 0.5f, 3);
    }

    IEnumerator Look(string name, Vector3 from, Vector3 at, float wait = 0.35f)
    {
        yield return Teleport(from, 0);
        yield return TurnTo(at, 0.4f, 3);
        yield return new WaitForSecondsRealtime(wait);
        yield return Shot(name);
    }

    // ---------- checks ----------

    IEnumerator Checks()
    {
        game.holdClock = true;
        yield return new WaitForSecondsRealtime(2);
        string clips = sound(out bool ok);
        Check(ok, "sound levels are sane: " + clips);
        yield return Tap(Key.Enter);
        Check(game.Now == GameManager.Phase.Opening, "Enter starts the opening");
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Tap(Key.Space);
        yield return new WaitForSecondsRealtime(0.3f);
        Check(game.Now == GameManager.Phase.Prepare && game.WaveIndex == 0, "Space skips the opening");
        yield return CheckHands();
        yield return CheckTasks();
        yield return CheckMachines();
        yield return CheckEntries();
        yield return CheckDoorway();
        yield return CheckBlackout();
        yield return CheckDeath();
    }

    string sound(out bool ok) => game.sound.CheckClips(out ok);

    IEnumerator CheckHands()
    {
        yield return Tap(Key.Escape);
        Check(game.Paused && Time.timeScale == 0, "Esc pauses");
        yield return Shot("pause");
        yield return Click(hud.resumeButton);
        Check(!game.Paused, "Resume button works");
        yield return Tap(Key.F); Check(Player.TorchOn, "F turns the torch on"); yield return Tap(Key.F);
        yield return Tap(Key.Q); Check(Player.TabletUp, "Q raises the tablet"); yield return Tap(Key.Q);
        Hold(Key.C); yield return new WaitForSecondsRealtime(0.4f); Check(Player.Crouching && Player.EyePoint.y < -1.8f, "C crouches"); Release();

        // Walking speeds, and a wall that stops the player.
        yield return Teleport(V(-4, -2.9f, 5.4f), 90);
        Vector3 p = Player.transform.position; float t = Time.time;
        Hold(Key.W); yield return new WaitForSecondsRealtime(0.8f); float walk = Vector3.Distance(p, Player.transform.position) / (Time.time - t);
        p = Player.transform.position; t = Time.time;
        Hold(Key.LeftShift); yield return new WaitForSecondsRealtime(0.8f); float run = Vector3.Distance(p, Player.transform.position) / (Time.time - t); Release();
        Check(Mathf.Abs(walk - Player.walkSpeed) < 0.4f && run > walk + 0.8f, "W walks at " + walk.ToString("0.0") + " m/s, Shift runs at " + run.ToString("0.0"));
        yield return WalkTo(V(0, 0, -1.2f), 25); Check(Vector3.Distance(Player.transform.position, V(0, 0, -1.2f)) < 0.8f, "player can climb the cellar stairs to the hall");

        // Shooting: body, head, miss, ammunition.
        Player.pistol.AddBullets(10 - Player.pistol.Loaded);
        yield return Tap(Key.R); yield return new WaitForSeconds(2);
        Enemy e = Dummy(V(0, 0, -4), 180);
        yield return Teleport(V(0, 0, 0.3f), 180);
        yield return new WaitForSeconds(0.3f);
        rightDown = true; SendMouse(Vector2.zero);
        yield return TurnTo(e.body.chest.position + Vector3.up * 0.2f, 0.4f, 3); yield return new WaitForSecondsRealtime(0.4f); yield return TurnTo(e.body.chest.position + Vector3.up * 0.2f, 0.2f, 2);
        yield return Trigger();
        Check(Mathf.Approximately(e.health, 100 - Player.pistol.bodyDamage), "aimed body shot lands where the sights point, health " + e.health);
        Check(Player.pistol.Loaded == 5, "one round used");
        yield return new WaitForSeconds(0.7f);
        yield return TurnTo(e.body.head.position + Vector3.up * 0.1f, 0.15f, 3);
        yield return Trigger();
        Check(e.Dead, "head shot kills");
        yield return Shot("kill");
        yield return TurnTo(V(1.2f, 1.6f, -2.4f), 0.5f, 3);
        for (int i = 0; i < 8 && !Player.pistol.Reloading; i++) { yield return Trigger(); yield return new WaitForSeconds(0.4f); }
        Check(Player.pistol.Loaded == 0 || Player.pistol.Reloading, "magazine runs dry");
        yield return Until(() => Player.pistol.Loaded > 0, 5);
        Check(Player.pistol.Loaded == 4 && Player.pistol.Spare == 0, "reload takes the last 4 spare rounds (" + Player.pistol.Loaded + "/" + Player.pistol.Spare + ")");
        for (int i = 0; i < 6; i++) { yield return Trigger(); yield return new WaitForSeconds(0.4f); }
        Check(Player.pistol.Loaded == 0 && Player.pistol.Spare == 0 && Player.pistol.Fired == 10, "ammunition runs out after 10 shots");
        rightDown = false; SendMouse(Vector2.zero);

        AmmoPickup pick = Array.Find(game.pickups, x => x.Bullets > 0);
        int n = pick.Bullets;
        yield return WalkTo(pick.focusPoint.position, 30, 1.3f);
        yield return TurnTo(pick.focusPoint.position, 0.5f, 3);
        yield return Tap(Key.E);
        Check(Player.pistol.Spare == n, "E picks up " + n + " bullets from the " + pick.place);
        yield return Tap(Key.R); yield return new WaitForSeconds(2); Check(Player.pistol.Loaded == n, "R reloads");
        int reachable = 0;
        foreach (AmmoPickup a in game.pickups) { var path = new NavMeshPath(); NavMesh.SamplePosition(Floor(a.focusPoint.position), out NavMeshHit h, 2.0f, NavMesh.AllAreas); if (NavMesh.CalculatePath(Player.transform.position, h.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete && Vector3.Distance(h.position + Vector3.up * 1.6f, a.focusPoint.position) < Player.reach) reachable++; else Note("cannot reach " + a.place + " from " + h.position); }
        Check(reachable == game.pickups.Length, "all " + game.pickups.Length + " bullet places can be reached: " + reachable);
    }

    static Vector3 Floor(Vector3 p) => new Vector3(p.x, p.y > -0.5f ? 0 : -2.9f, p.z);

    // A gunman who just stands there.
    Enemy Dummy(Vector3 at, float yaw, float stun = 60)
    {
        Enemy e = game.Spawn(Side.Front, false);
        e.PlaceInside(at);
        e.transform.rotation = Quaternion.Euler(0, yaw, 0);
        if (stun > 0) e.Stun(stun);
        return e;
    }

    IEnumerator Clear()
    {
        foreach (Enemy e in game.enemies) Destroy(e.gameObject);
        game.enemies.Clear();
        yield return null;
    }

    IEnumerator SitDown()
    {
        yield return Teleport(V(-3.7f, -2.9f, -1.5f), 180);
        yield return TurnTo(V(-3.7f, -1.95f, -2.8f), 0.4f, 2);
        yield return Tap(Key.E);
        yield return Until(() => Player.Seated, 4);
        Check(Player.Seated, "E sits down at the computer");
    }

    IEnumerator CheckTasks()
    {
        yield return Clear();
        yield return SitDown();
        PowerGrid p = game.power;

        // Cameras: repair one, lock another.
        yield return Click(Tasks.tabs[1]);
        int cam = game.repair.Working;
        Check(cam >= 0 && game.cameras.feeds[cam].broken, "a camera is broken at the start");
        for (int r = 0; r < CameraRepair.Rows; r++) yield return Click(Tasks.byteButtons[r * CameraRepair.Columns + game.repair.badColumn[r]]);
        Check(!game.cameras.feeds[cam].broken, "clicking the four odd bytes repairs the camera");
        game.repair.BreakCameras(1);
        cam = game.repair.Working;
        for (int i = 0; i < 3; i++) yield return Click(Tasks.byteButtons[(game.repair.badColumn[0] + 1) % CameraRepair.Columns]);
        Check(game.cameras.feeds[cam].lockedOut && game.repair.Working < 0, "three wrong clicks lock the camera for this wave");
        yield return Shot("camera_locked");

        // Radio: lose the channel once, then decode.
        yield return Click(Tasks.tabs[2]);
        yield return Tune(() => game.radio.Progress > 0.3f, 25);
        float before = game.radio.Progress;
        Time.timeScale = 4;
        yield return Until(() => game.radio.Hops > 0, 40);          // hands off: it drifts away and they change channel
        Time.timeScale = 1;
        Check(game.radio.Hops == 1 && game.radio.Progress < 1, "too slow: they change channel, progress " + before.ToString("0.00") + " to " + game.radio.Progress.ToString("0.00"));
        yield return Tune(() => game.radio.Decoded, 60);
        Check(game.radio.Decoded, "radio decoded with A and D: " + game.radio.Text());
        yield return Shot("radio_decoded");

        // Power: overload trips the breaker.
        yield return Click(Tasks.tabs[3]);
        for (int i = 0; i < p.lines.Length && p.TripLeft <= 0; i++) if (!p.lines[i].on) yield return Click(Tasks.circuitButtons[i]);
        Check(p.TripLeft > 0 && p.Used == 0, "asking for more than " + p.capacity + " kW trips the breaker and turns everything off");
        yield return Shot("tripped");
        yield return Until(() => p.TripLeft <= 0, 10);
        yield return Click(Tasks.circuitButtons[4]);
        Check(p.IsOn(Circuit.Stairs) && p.Used == 2, "a circuit can be switched on after the reset");

        // Scripts: one that works, one without power.
        yield return MakeRule(0, 4, 5);
        Check(!game.automation.rules[0].deployed, "a rule does nothing before it is uploaded");
        yield return Until(() => game.automation.rules[0].deployed, 8);
        Check(game.automation.rules[0].deployed, "rule deployed");
        yield return MakeRule(1, 2, 3);
        yield return Until(() => game.automation.rules[1].deployed, 8);
        yield return Shot("scripts");
        Enemy onStairs = Dummy(V(-0.66f, -1.5f, 2.75f), 0, 30), inKitchen = Dummy(V(4.8f, 0, 2), 0, 30);
        yield return new WaitForSeconds(0.8f);
        Check(onStairs.Dead && game.machines[3].TimesUsed == 1, "rule: motion on stairs drops the stairs and kills");
        Check(!inKitchen.Dead && game.machines[4].TimesUsed == 0 && game.automation.rules[1].note.Contains("no power"), "rule without power fails and says so");
        yield return Clear();
        yield return Click(Tasks.tabs[3]);
        yield return Click(Tasks.circuitButtons[5]); // kitchen
        yield return MakeRule(2, 3, 4);
        yield return Until(() => game.automation.rules[2].deployed, 8);
        Enemy wet = Dummy(V(4.8f, 0, 2), 0, 1);
        yield return Until(() => wet.Dead, 12);
        Check(wet.Dead, "two rules chained: sprinklers, then live floor, kill a gunman in the kitchen");
        yield return Click(Tasks.tabs[0]);
        yield return Click(Tasks.ruleButtons[0]); yield return Click(Tasks.triggerButtons[0]);
        Check(!game.automation.rules[0].deployed, "editing a rule takes it offline");
        yield return Tap(Key.Tab);
        yield return Until(() => !Player.Seated && !Player.Moving, 3);
        Check(!Player.Seated, "Tab stands up");
        yield return Clear();
    }

    IEnumerator MakeRule(int rule, int trigger, int action)
    {
        yield return Click(Tasks.tabs[0]);
        yield return Click(Tasks.ruleButtons[rule]);
        yield return Click(Tasks.triggerButtons[trigger]);
        yield return Click(Tasks.actionButtons[action]);
        yield return Click(Tasks.deployButton);
    }

    IEnumerator Tune(Func<bool> done, float seconds)
    {
        float limit = Time.realtimeSinceStartup + seconds;
        while (!done() && Time.realtimeSinceStartup < limit)
        {
            float off = game.radio.Channel - game.radio.Dial;
            held.Clear();
            if (Mathf.Abs(off) > 0.12f) held.Add(off > 0 ? Key.D : Key.A);
            SendKeys();
            yield return null;
        }
        Release();
    }

    void PowerOnly(params Circuit[] on)
    {
        foreach (PowerGrid.Line l in game.power.lines) l.on = false;
        foreach (Circuit c in on) game.power.Toggle(c);
        foreach (Machine m in game.machines) m.ResetMachine();
        foreach (Automation.Rule r in game.automation.rules) r.deployed = false;
    }

    IEnumerator CheckMachines()
    {
        Machine[] m = game.machines;
        yield return Teleport(V(-3.7f, -2.9f, -0.8f), 0);

        PowerOnly();
        Check(!m[0].Trigger("you"), "a machine without power does not start");

        PowerOnly(Circuit.SlamDoor);
        Enemy e = Dummy(V(0, 0, -2.6f), 0, 0.1f);
        yield return Tap(Key.Q); yield return Tap(Key.Digit1);
        Check(m[0].Active, "tablet key 1 slams the door");
        yield return new WaitForSeconds(0.5f);
        Check(e.Dead, "slam door kills a gunman in the doorway");
        Check(((SlamDoor)m[0]).blocker.enabled, "slam door blocks the way while shut");
        yield return Tap(Key.Q);
        yield return Clear();

        yield return new WaitForSeconds(6);
        PowerOnly(Circuit.SlamDoor);
        e = game.Spawn(Side.Front, true); e.PlaceInside(V(0, 0, -2.6f)); e.Stun(0.1f);
        m[0].Trigger("you");
        yield return new WaitForSeconds(0.5f);
        Check(Mathf.Approximately(e.health, 100) && e.Now == Enemy.State.Stunned, "slam door hurts and stuns the boss, health " + e.health);
        yield return Clear();

        PowerOnly(Circuit.Strobe, Circuit.Television);
        e = Dummy(V(-3.6f, 0, -1.2f), 0, 0.1f);
        m[1].Trigger("you");
        yield return new WaitForSeconds(0.4f);
        Check(e.Dazzled && e.Now == Enemy.State.Stunned, "strobe lamps dazzle a gunman in the living room");
        yield return Clear();
        e = Dummy(V(0.3f, 0, -0.6f), 0, 0.1f);
        m[2].Trigger("you");
        yield return Until(() => Vector3.Distance(e.transform.position, game.television.lureSpot.position) < 1.8f, 12);
        Check(Vector3.Distance(e.transform.position, game.television.lureSpot.position) < 1.8f, "TV lures a gunman from the hall");
        yield return Clear();

        PowerOnly(Circuit.Kitchen);
        e = Dummy(V(4.8f, 0, 2f), 0, 30);
        m[5].Trigger("you");
        yield return new WaitForSeconds(3.2f);
        Check(e.health == 100, "live floor does nothing while dry");
        foreach (Machine x in m) x.ResetMachine();
        m[4].Trigger("you");
        yield return new WaitForSeconds(1.5f);
        Check(e.health == 100, "sprinklers alone do no damage");
        m[5].Trigger("you");
        yield return new WaitForSeconds(3);
        Check(e.Dead, "live floor kills on a wet floor");
        yield return Clear();

        // Shutters: gunmen go somewhere else, and cut through if every way is shut.
        PowerOnly(Circuit.ShutterFront);
        m[6].Trigger("you");
        yield return new WaitForSeconds(1);
        e = game.Spawn(Side.Front, false); yield return null; e.agent.Warp(V(0.5f, 0, -12));
        Time.timeScale = 3;
        yield return Until(() => e.Inside, 30);
        Time.timeScale = 1;
        Check(e.Inside && e.EnteredBy.side != Side.Front, "front shutter sends him to: " + (e.EnteredBy ? e.EnteredBy.displayName : "nowhere"));
        yield return Clear();
        foreach (Entry x in game.entries) x.Repair();
        PowerOnly(Circuit.ShutterFront, Circuit.ShutterBack, Circuit.ShutterPatio);
        yield return null;
        for (int i = 6; i < 9; i++) if (!((Shutter)m[i]).Shut) m[i].Trigger("you");
        yield return new WaitForSeconds(1);
        e = game.Spawn(Side.Back, false); yield return null; e.agent.Warp(V(4.4f, 0, 12));
        float began = Time.time;
        Time.timeScale = 4;
        yield return Until(() => e.Inside, 30);
        Time.timeScale = 1;
        Check(e.Inside, "with every shutter down he gets in after " + (Time.time - began).ToString("0") + "s by: " + (e.EnteredBy ? e.EnteredBy.displayName : "nowhere"));
        PowerOnly();
        yield return null;
        Check(!((Shutter)m[6]).Shut, "shutters open when they lose power");
        yield return Clear();
    }

    IEnumerator CheckEntries()
    {
        yield return Teleport(V(-5.2f, -2.9f, 0.6f), 90);
        var heal = StartCoroutine(StayAlive());
        PowerOnly();
        foreach (Entry x in game.entries)
        {
            x.Repair();
            yield return null; yield return null;
            Enemy e = game.Spawn(x.side, x.side == Side.Hatch);
            float worst = 0, began = Time.time;
            bool throughShut = false, sawPlayer = false;
            Time.timeScale = 4;
            float limit = Time.realtimeSinceStartup + 32;
            while (Time.realtimeSinceStartup < limit && !sawPlayer)
            {
                worst = Mathf.Max(worst, e.StuckTime);
                if (!e.Inside && Mathf.Abs(e.transform.position.x) < 6.2f && Mathf.Abs(e.transform.position.z) < 4.2f) throughShut = true;
                sawPlayer = e.Now == Enemy.State.Fight;
                yield return null;
            }
            Time.timeScale = 1;
            Check(e.Inside && e.EnteredBy == x && sawPlayer && !throughShut, x.displayName + ": broke in and found the player after " + (Time.time - began).ToString("0") + "s, longest standstill " + worst.ToString("0.0") + "s");
            if (x.side == Side.Front) yield return Shot("found_by_enemy");
            yield return Clear();
        }
        StopCoroutine(heal);
    }

    IEnumerator StayAlive() { while (true) { Player.Heal(100); yield return null; } }

    // The boss comes through the control room door towards the corner where he once could shoot from cover.
    IEnumerator CheckDoorway()
    {
        yield return Clear();
        PowerOnly();
        Player.Heal(100);
        yield return Teleport(V(-5.0f, -2.9f, 1.4f), 124);
        Enemy boss = game.Spawn(Side.Hatch, true);
        boss.PlaceInside(V(1.2f, -2.9f, -2.2f));
        boss.Hear(Player.transform.position);
        float health = Player.Health, limit = Time.time + 25;
        while (Player.Health >= health && Time.time < limit) yield return null;
        Check(Player.Health < health && !Physics.Linecast(Player.EyePoint, boss.Chest, game.sightBlockers, QueryTriggerInteraction.Ignore), "the boss shoots only when the player can hit him back, from " + boss.transform.position.ToString("0.0"));
        Player.pistol.AddBullets(12);
        if (Player.pistol.Loaded < 6) { yield return Tap(Key.R); yield return new WaitForSeconds(1.8f); }
        yield return Fight();
        Check(boss.Dead && Player.Alive, "the boss can be shot in the control room doorway, player health " + Player.Health);
        Player.Heal(100);
        yield return Clear();
    }

    IEnumerator CheckBlackout()
    {
        foreach (Entry x in game.entries) x.Repair();
        PowerOnly(Circuit.Cameras, Circuit.SlamDoor);
        yield return SitDown();
        game.power.CutPower();
        yield return new WaitForSecondsRealtime(0.4f);
        Check(Tasks.deadScreen.activeSelf && !game.machines[0].Trigger("you"), "power cut: computer and machines are dead");
        yield return Shot("blackout_desk");
        yield return Tap(Key.Tab);
        yield return Until(() => !Player.Moving && !Player.Seated, 3);
        yield return RestartGenerator();
        Check(!game.power.Blackout, "walked upstairs and restarted the generator by holding E");
    }

    IEnumerator RestartGenerator()
    {
        Interactable gen = Array.Find(Player.interactables, i => i is Generator);
        yield return WalkTo(V(4.9f, 0, -2.9f), 40);
        for (int tries = 0; tries < 3 && game.power.Blackout && Player.Alive; tries++)
        {
            yield return TurnTo(gen.focusPoint.position, 1, 3);
            Hold(Key.E);
            float limit = Time.time + 5;
            while (game.power.Blackout && Time.time < limit && Player.Alive) { if (Visible() != null && Night) { Release(); yield return Fight(); yield return TurnTo(gen.focusPoint.position, 1, 3); Hold(Key.E); limit = Time.time + 5; } yield return null; }
            Release();
        }
    }

    IEnumerator CheckDeath()
    {
        yield return Clear();
        yield return Teleport(V(-3.6f, -2.9f, 5.4f), 90);
        game.power.CutPower();
        Dummy(V(1, -2.9f, 5.4f), 270, 0);
        Time.timeScale = 3;
        yield return Until(() => game.Now == GameManager.Phase.Lost, 25);
        Time.timeScale = 1;
        Check(game.Now == GameManager.Phase.Lost && !Player.Alive, "a gunman can kill the player");
        yield return new WaitForSecondsRealtime(0.8f);
        yield return Shot("lost");
        restarted = true;
        yield return Click(hud.againButton);
    }

    IEnumerator AfterRestart()
    {
        yield return new WaitForSecondsRealtime(1);
        Check(game.Now == GameManager.Phase.Title && Time.timeScale == 1, "Try again goes back to the title");
        yield return Click(hud.startButton);
        yield return new WaitForSecondsRealtime(0.4f);
        yield return Tap(Key.Space);
        yield return new WaitForSecondsRealtime(0.4f);
        Pistol g = Player.pistol;
        Check(game.WaveIndex == 0 && Player.Health == 100 && g.Loaded == g.startLoaded && g.Spare == g.startSpare && game.enemies.Count == 0 && !game.power.Blackout && game.power.Used == 2 && game.KilledByPistol == 0 && !game.automation.rules[0].deployed && game.radio.Progress == 0, "restart gives a clean state");
        Finish();
    }

    // ---------- a whole night ----------

    IEnumerator Passive()
    {
        yield return new WaitForSecondsRealtime(1);
        yield return Tap(Key.Enter); yield return new WaitForSecondsRealtime(0.3f); yield return Tap(Key.Space);
        yield return new WaitForSecondsRealtime(0.3f);
        Time.timeScale = speed;
        while (game.Playing) yield return null;
        Time.timeScale = 1;
        yield return new WaitForSecondsRealtime(0.6f);
        yield return Shot("passive_end");
        Check(game.Now == GameManager.Phase.Lost, "doing nothing loses: wave " + (game.WaveIndex + 1) + " after " + Hud.Clock(game.NightSeconds));
        Finish();
    }

    IEnumerator PlayNight()
    {
        yield return new WaitForSecondsRealtime(1);
        yield return Tap(Key.Enter); yield return new WaitForSecondsRealtime(0.3f); yield return Tap(Key.Space);
        yield return new WaitForSecondsRealtime(0.3f);
        Time.timeScale = speed;
        StartCoroutine(Diary());
        StartCoroutine(HurtNotes());
        while (game.Playing)
        {
            int wave = game.WaveIndex;
            yield return Prepare();
            while (game.Playing && game.WaveIndex == wave) yield return Defend();
        }
        Release(); leftDown = rightDown = false; SendMouse(Vector2.zero);
        Time.timeScale = 1;
        yield return new WaitForSecondsRealtime(0.8f);
        yield return Shot("night_end");
        Pistol g = Player.pistol;
        Note("machines " + game.KilledByMachines + ", pistol " + game.KilledByPistol + ", fired " + g.Fired + ", hits " + g.Hits + ", left " + (g.Loaded + g.Spare) + ", found " + game.BulletsFound + ", tasks " + game.TasksDone + ", health " + Player.Health.ToString("0"));
        if (scenario == "pistol") Check(ranDry, "ignoring the machines runs out of bullets: " + game.Now + " in wave " + (game.WaveIndex + 1) + " after " + Hud.Clock(game.NightSeconds));
        else Check(game.Now == GameManager.Phase.Won, "sensible play: " + game.Now + " in wave " + (game.WaveIndex + 1) + " after " + Hud.Clock(game.NightSeconds));
        Finish();
    }

    // Writes down what happens every few seconds, to judge the balance.
    IEnumerator Diary()
    {
        int lastLog = 0, stuck = 0;
        while (game.Playing)
        {
            if (Player.pistol.Loaded + Player.pistol.Spare == 0) ranDry = true;
            string who = "";
            foreach (Enemy e in game.enemies) if (!e.Dead) { who += " " + e.Now + (e.Inside ? "(in)" : "") + (e.StuckTime > 5 ? "!stuck" : ""); if (e.StuckTime > 7) stuck++; }
            if (game.Now == GameManager.Phase.Assault || game.log.Count != lastLog) Note("w" + (game.WaveIndex + 1) + " " + Hud.Clock(game.NightSeconds) + " hp" + Player.Health.ToString("0") + " ammo" + (Player.pistol.Loaded + Player.pistol.Spare) + who);
            lastLog = game.log.Count;
            yield return new WaitForSeconds(5);
        }
        if (stuck > 0) Note("standstill samples: " + stuck);
    }

    // One line whenever the player is hurt: what could he see, and could he have shot back?
    string doing = "";
    IEnumerator HurtNotes()
    {
        float health = Player.Health;
        while (game.Playing || Player.Health < health)
        {
            if (Player.Health < health)
            {
                string who = "";
                foreach (Enemy e in game.enemies) if (!e.Dead && e.Now == Enemy.State.Fight)
                {
                    bool wall = Physics.Linecast(Player.EyePoint, e.body.head.position + Vector3.up * 0.1f, out RaycastHit hit, game.sightBlockers, QueryTriggerInteraction.Ignore);
                    who += (e.leader ? " boss" : " gunman") + e.transform.position.ToString("0.0") + (wall ? " head hidden by " + hit.collider.name + hit.point.ToString("0.0") : " head in sight");
                }
                Pistol g = Player.pistol;
                Note("hurt at " + Hud.Clock(game.NightSeconds) + " hp" + Player.Health.ToString("0") + " doing:" + doing + " at" + Player.transform.position.ToString("0.0") + " facing" + Player.view.transform.forward.ToString("0.0") + " loaded" + g.Loaded + " spare" + g.Spare + (g.Reloading ? " reloading" : "") + (Player.HandsFree ? "" : " HANDS BUSY") + (Player.TabletUp ? " TABLET" : "") + (Mouse.current == mouse && Keyboard.current == keys ? "" : " INPUT LOST to " + Mouse.current?.name + "/" + Keyboard.current?.name) + " fps" + (1 / Time.unscaledDeltaTime).ToString("0") + who);
            }
            health = Player.Health;
            yield return null;
        }
    }

    IEnumerator Prepare()
    {
        doing = "prepare";
        if (scenario == "pistol") { yield return Scavenge(); yield break; }
        yield return WalkTo(V(-3.7f, -2.9f, -1.5f), 30);
        yield return TurnTo(V(-3.7f, -1.95f, -2.8f), 0.5f, 3);
        yield return Tap(Key.E);
        yield return Until(() => Player.Seated, 3);
        if (!Player.Seated) yield break;
        // Listen first, then feed the machines on the sides they will use.
        yield return Click(Tasks.tabs[2]);
        yield return Tune(() => game.radio.Decoded || game.Now == GameManager.Phase.Assault, 40);
        if (game.WaveIndex == 0) yield return Shot("win_radio");
        var plan = new List<int> { 0, 4 };                       // cameras and stairs always
        if (game.plannedSides.Contains(Side.Back)) plan.Add(5);
        if (game.plannedSides.Contains(Side.Front)) plan.Add(1);
        if (game.plannedSides.Contains(Side.Patio)) { plan.Add(2); plan.Add(3); }
        yield return Click(Tasks.tabs[3]);
        for (int i = 0; i < 9; i++) if (game.power.lines[i].on && !plan.Contains(i)) yield return Click(Tasks.circuitButtons[i]);
        foreach (int i in plan) if (!game.power.lines[i].on && game.power.Used + game.power.lines[i].cost <= game.power.capacity) yield return Click(Tasks.circuitButtons[i]);
        yield return Shot("win_power_wave" + (game.WaveIndex + 1));
        yield return Rule(0, 4, 5);
        if (plan.Contains(5)) { yield return Rule(1, 2, 3); yield return Rule(2, 3, 4); }
        else if (plan.Contains(1)) yield return Rule(1, 0, 0);
        else yield return Rule(1, 1, 1);
        yield return Click(Tasks.tabs[1]);
        while (game.repair.Working >= 0 && game.PrepareLeft > 30)
            for (int r = 0; r < CameraRepair.Rows && game.repair.Working >= 0; r++) if (!game.repair.done[r]) yield return Click(Tasks.byteButtons[r * CameraRepair.Columns + game.repair.badColumn[r]]);
        yield return Shot("win_ready_wave" + (game.WaveIndex + 1));
        yield return Tap(Key.Tab);
        yield return Until(() => !Player.Seated && !Player.Moving, 3);
        yield return Scavenge();
    }

    // Collects bullets as long as there is time to come back.
    IEnumerator Scavenge()
    {
        foreach (AmmoPickup a in game.pickups)
        {
            if (a.Bullets == 0 || game.PrepareLeft < 14) continue;
            yield return WalkTo(a.focusPoint.position, 15, 1.3f);
            yield return TurnTo(a.focusPoint.position, 1, 2);
            yield return Tap(Key.E);
        }
        if (Player.pistol.Loaded < 6 && Player.pistol.Spare > 0) yield return Tap(Key.R);
    }

    IEnumerator Rule(int rule, int trigger, int action)
    {
        Automation.Rule r = game.automation.rules[rule];
        if (r.trigger == trigger && r.action == action) { yield return Click(Tasks.tabs[0]); yield return Click(Tasks.ruleButtons[rule]); yield return Click(Tasks.deployButton); }
        else yield return MakeRule(rule, trigger, action);
        yield return Until(() => r.deployed || !game.Playing, 8);
    }

    // Waits in a corner of the control room that covers both doors, and leaves it to restart the generator.
    IEnumerator Defend()
    {
        doing = "generator";
        if (game.power.Blackout) { yield return RestartGenerator(); }
        doing = "to post";
        Vector3 post = V(-5.3f, -2.9f, 0.9f);
        if (Vector3.Distance(Player.transform.position, post) > 0.9f) yield return WalkTo(post, 30, 0.6f);
        doing = "post";
        if (Visible() != null) { yield return Fight(); yield break; }
        if (Player.pistol.Loaded < 3 && Player.pistol.Spare > 0) yield return Tap(Key.R);
        yield return TurnTo(V(-1.4f, -1.5f, -1.7f), 2, 0.3f);
        yield return null;
    }

    Enemy Visible()
    {
        Enemy best = null;
        float near = 14;
        foreach (Enemy e in game.enemies)
        {
            if (e.Dead) continue;
            float d = Vector3.Distance(Player.EyePoint, e.body.head.position);
            if (d > near || !Exposed(e, out _)) continue;
            near = d; best = e;
        }
        return best;
    }

    // The part of him the player can see from here: head first, then the edge of the mask, then the chest.
    bool Exposed(Enemy e, out Vector3 point)
    {
        foreach (Vector3 p in new[] { e.body.head.position + Vector3.up * 0.1f, e.body.EyePoint, e.body.chest.position + Vector3.up * 0.25f })
        {
            point = p;
            if (!Physics.Linecast(Player.EyePoint, p, game.sightBlockers, QueryTriggerInteraction.Ignore)) return true;
        }
        point = e.body.head.position;
        return false;
    }

    // Aims like an average player: a short reaction, a limited turning speed and a hand that is not steady.
    IEnumerator Fight()
    {
        Release();
        doing += " fight";
        yield return new WaitForSeconds(0.3f);
        while (Player.Alive && game.Playing)
        {
            Enemy e = Visible();
            if (e == null || Player.pistol.Loaded + Player.pistol.Spare == 0) break;
            if (Player.pistol.Loaded == 0) { yield return Tap(Key.R); yield return new WaitForSeconds(1.8f); continue; }
            rightDown = true;
            Vector3 wobble = UnityEngine.Random.insideUnitSphere * 0.13f;
            float limit = Time.time + 1.1f;
            while (e != null && !e.Dead && Time.time < limit)
            {
                if (Steer((Exposed(e, out Vector3 seen) ? seen : e.body.head.position) + wobble, 260) < 0.8f && Player.pistol.Aim01 > 0.9f) break;
                yield return null;
            }
            yield return Trigger();
            yield return new WaitForSeconds(0.35f);
        }
        rightDown = false; SendMouse(Vector2.zero);
    }

    // ---------- robot hands ----------

    void Hold(Key key) { held.Add(key); SendKeys(); }
    void Release() { held.Clear(); SendKeys(); }

    IEnumerator Tap(Key key)
    {
        held.Add(key); SendKeys();
        yield return null; yield return null;
        held.Remove(key); SendKeys();
        yield return null;
    }

    IEnumerator Trigger()
    {
        leftDown = true; SendMouse(Vector2.zero);
        yield return null; yield return null;
        leftDown = false; SendMouse(Vector2.zero);
        yield return null;
    }

    void SendKeys()
    {
        var state = new KeyboardState();
        foreach (Key k in held) state.Set(k, true);
        InputSystem.QueueStateEvent(keys, state);
    }

    void SendMouse(Vector2 delta)
    {
        var state = new MouseState { position = pointer, delta = delta };
        if (leftDown) state = state.WithButton(MouseButton.Left);
        if (rightDown) state = state.WithButton(MouseButton.Right);
        InputSystem.QueueStateEvent(mouse, state);
    }

    IEnumerator Click(Button button)
    {
        for (int i = 0; i < 14; i++) { pointer = ScreenPoint(button.transform); SendMouse(Vector2.zero); yield return null; }
        pointer = ScreenPoint(button.transform);
        leftDown = true; SendMouse(Vector2.zero);
        yield return null; yield return null;
        leftDown = false; SendMouse(Vector2.zero);
        yield return null; yield return null;
    }

    Vector2 ScreenPoint(Transform target)
    {
        var rect = (RectTransform)target;
        Vector3 centre = rect.TransformPoint(rect.rect.center);
        Canvas canvas = target.GetComponentInParent<Canvas>().rootCanvas;
        return canvas.renderMode == RenderMode.WorldSpace ? (Vector2)Player.view.WorldToScreenPoint(centre) : (Vector2)centre;
    }

    /// <summary>One frame of turning towards a point with the mouse. Returns how many degrees are left.</summary>
    float Steer(Vector3 point, float degreesPerSecond)
    {
        Vector3 angles = Quaternion.LookRotation(point - Player.EyePoint).eulerAngles, now = Player.view.transform.eulerAngles;
        var off = new Vector2(Mathf.DeltaAngle(now.y, angles.y), -Mathf.DeltaAngle(now.x, angles.x));
        float most = degreesPerSecond * Time.deltaTime;
        SendMouse(Vector2.ClampMagnitude(off * 0.6f, most) / (Player.mouseSensitivity * Mathf.Lerp(1, 0.6f, Player.pistol.Aim01)));
        return off.magnitude;
    }

    IEnumerator TurnTo(Vector3 point, float close, float seconds)
    {
        float limit = Time.realtimeSinceStartup + seconds;
        while (Steer(point, 700) > close && Time.realtimeSinceStartup < limit) yield return null;
        SendMouse(Vector2.zero);
        yield return null;
    }

    // Follows the walkable map with W and the mouse, and stops to fight during a real night.
    IEnumerator WalkTo(Vector3 goal, float seconds, float close = 0.45f)
    {
        float limit = Time.time + seconds;
        float reach = close;
        var path = new NavMeshPath();
        goal = Floor(goal);
        NavMesh.SamplePosition(goal, out NavMeshHit end, 2.2f, NavMesh.AllAreas);
        float slow = 0;
        while (Time.time < limit && Player.HandsFree)
        {
            Vector3 flat = goal - Player.transform.position; float up = Mathf.Abs(flat.y); flat.y = 0;
            if (flat.magnitude < reach && up < 2) break;
            Vector3 atEnd = end.position - Player.transform.position; atEnd.y = 0;
            if (atEnd.magnitude < 0.25f && Mathf.Abs(end.position.y - Player.transform.position.y) < 1) break;
            if (Night && Visible() != null && Player.pistol.Loaded + Player.pistol.Spare > 0) { yield return Fight(); continue; }
            NavMesh.SamplePosition(Player.transform.position, out NavMeshHit here, 1.5f, NavMesh.AllAreas);
            if (!NavMesh.CalculatePath(here.position, end.position, NavMesh.AllAreas, path) || path.corners.Length < 2) { yield return null; continue; }
            Vector3 next = path.corners[1];
            for (int i = 1; i < path.corners.Length; i++) { next = path.corners[i]; Vector3 gap = next - Player.transform.position; gap.y = 0; if (gap.magnitude > 0.35f) break; }
            next.y = Player.EyePoint.y - 0.15f;
            float off = Steer(next, 420);
            held.Clear();
            if (off < 25) held.Add(Key.W);
            if (off < 12 && Night && game.power.Blackout) held.Add(Key.LeftShift);
            Vector3 before = Player.transform.position;
            if (slow > 0.6f) held.Add(slow % 1.2f < 0.6f ? Key.A : Key.D);
            SendKeys();
            yield return null;
            slow = (Player.transform.position - before).magnitude < 0.3f * Time.deltaTime ? slow + Time.deltaTime : 0;
        }
        Release(); SendMouse(Vector2.zero);
        yield return null;
    }

    IEnumerator Until(Func<bool> done, float seconds)
    {
        float limit = Time.realtimeSinceStartup + seconds;
        while (!done() && Time.realtimeSinceStartup < limit) yield return null;
        yield return null;
    }

    // ---------- reporting ----------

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

    // The picture of the selected security camera itself.
    IEnumerator Zoomed(string name)
    {
        yield return new WaitForEndOfFrame();
        RenderTexture rt = game.cameras.feeds[game.cameras.Selected].picture;
        RenderTexture old = RenderTexture.active;
        RenderTexture.active = rt;
        var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        RenderTexture.active = old;
        File.WriteAllBytes(Path.Combine(folder, (++shots).ToString("00") + "_" + name + ".png"), image.EncodeToPNG());
        Destroy(image);
    }

    static void Finish()
    {
        Check(errors == 0, "no errors in the log");
        results.Insert(0, failures == 0 ? "RESULT PASS" : "RESULT FAIL (" + failures + ")");
        File.WriteAllLines(Path.Combine(folder, "result.txt"), results);
        Application.Quit(failures == 0 ? 0 : 1);
    }
}
