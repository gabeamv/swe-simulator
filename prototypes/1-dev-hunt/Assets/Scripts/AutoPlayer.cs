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
/// Test robot. Does nothing unless the game is started with: -autoplay SOME_FOLDER -scenario checks (or win, clumsy, passive)
/// It sends fake key presses and mouse movements to virtual devices, so it goes through the same input code as a person.
/// It saves screenshots and a result.txt, then quits.
/// </summary>
public class AutoPlayer : MonoBehaviour
{
    public GameManager game;

    static string folder, scenario = "checks";
    static readonly List<string> results = new List<string>();
    static bool Clumsy => scenario == "clumsy";                     // slow typing, late to every alert, poor aim
    static int shots, failures, errors, round;

    Keyboard keys;
    Mouse mouse;
    Vector2 pointer = new Vector2(800, 450);
    readonly HashSet<Key> held = new HashSet<Key>();
    bool leftDown, rightDown;

    PlayerController Player => game.player;
    Computer Pc => game.computer;
    House Home => game.house;

    void Start()
    {
        string[] args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-autoplay"), which = Array.IndexOf(args, "-scenario");
        if (at < 0 || at + 1 >= args.Length) { enabled = false; return; }
        folder = args[at + 1];
        if (which > 0 && which + 1 < args.Length) scenario = args[which + 1];
        Directory.CreateDirectory(folder);
        Application.runInBackground = true;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        Player.neverLockCursor = true;
        if (round == 0)
        {
            Application.logMessageReceived += OnLog;
            foreach (InputDevice d in new List<InputDevice>(InputSystem.devices)) if (d is Keyboard || d is Mouse) InputSystem.DisableDevice(d);
        }
        round++;
        keys = InputSystem.AddDevice<Keyboard>("RobotKeyboard" + round);
        mouse = InputSystem.AddDevice<Mouse>("RobotMouse" + round);
        StartCoroutine(Guard());
        if (round > 1) StartCoroutine(AfterRestart());
        else if (scenario == "win" || scenario == "clumsy") StartCoroutine(PlayToWin());
        else if (scenario == "passive") StartCoroutine(DoNothing());
        else StartCoroutine(Checks());
    }

    static void OnLog(string message, string stack, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        errors++;
        if (errors < 10) results.Add("LOG " + type + ": " + message + " " + stack.Split('\n')[0]);
    }

    IEnumerator Guard()
    {
        yield return new WaitForSecondsRealtime(scenario == "checks" ? 240 : 330);
        Check(false, "finished in time (phase " + game.Now + ", wave " + game.night.WaveNumber + ")");
        yield return Shot("timeout");
        Finish();
    }

    // ---------- scenario: check every part on its own ----------

    IEnumerator Checks()
    {
        yield return new WaitForSecondsRealtime(3f);
        string clips = game.sound.CheckClips(out bool clipsOk);
        Check(clipsOk, "sound clips have a sane level: " + clips);
        yield return Shot("title");
        yield return Click(game.hud.startButton);
        Check(game.Now == GameManager.Phase.Story, "Start shows the story");
        yield return new WaitForSecondsRealtime(3.5f);
        yield return Shot("story");
        game.night.scripted = false;                                   // no waves: the checks place gunmen themselves
        yield return Tap(Key.Escape);
        Check(game.Now == GameManager.Phase.Playing, "Esc skips the story");
        yield return new WaitForSecondsRealtime(2f);
        yield return Shot("office");
        yield return Tap(Key.Escape);
        Check(game.Paused && Time.timeScale == 0, "Esc pauses");
        yield return Shot("pause");
        yield return Click(game.hud.resumeButton);
        Check(!game.Paused, "Resume continues");

        yield return CheckComputer();
        yield return CheckMachines();
        yield return CheckEntries();
        yield return CheckShooting();
        yield return CheckHiding();
        yield return CheckDeath();
    }

    IEnumerator CheckComputer()
    {
        yield return Sit();
        Check(Player.Seated && Pc.ScreenOn, "E sits down and switches the screen on");
        Pc.ledger.Unlock(1);
        yield return new WaitForSecondsRealtime(0.6f);
        yield return TypeUntil(() => Pc.ledger.PartProgress > 0.45f, 1);
        yield return Shot("ledger");
        yield return TypeUntil(() => Pc.ledger.PartsSent == 1, 3);
        Check(Pc.ledger.PartsSent == 1 && game.night.tin.Unlocked, "typing sends part 1 and opens the bread tin");
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Shot("sealed");

        Pc.StartTask(TaskKind.Trace, EntryKind.FrontDoor);
        yield return Tap(Key.F3);
        Check(Pc.Current == Computer.Page.Trace, "F3 opens the alert");
        yield return Shot("trace");
        float before = Pc.trace.bar.fillAmount;
        Button wrong = Array.Find(Pc.trace.relays, r => r != Pc.trace.NextRelay);
        yield return Click(wrong);
        Check(Pc.trace.bar.fillAmount > before + 0.08f, "trace: a wrong relay costs time");
        for (int i = 0; i < 6; i++) yield return Click(Pc.trace.NextRelay);
        Check(!Pc.trace.Running && !game.night.Located, "trace: six relays in order shake it off");
        Pc.StartTask(TaskKind.Trace, EntryKind.FrontDoor);
        Time.timeScale = 8;
        yield return Until(() => !Pc.trace.Running, 8);
        Time.timeScale = 1;
        Check(game.night.Located, "trace: ignored, they learn the room");

        Pc.StartTask(TaskKind.Lock, EntryKind.BackDoor);
        Check(!Home.backDoor.LockArmed && Home.Problem(Machine.BoltBack) != "", "lock task: the back door lock is dead and cannot be bolted");
        yield return Tap(Key.F3);
        yield return Tap(KeyOf(Pc.locks.NextLetter));
        yield return Tap(KeyOf(Pc.locks.NextLetter));
        yield return Shot("lock");
        yield return Tap(Pc.locks.NextLetter == 'Z' ? Key.X : Key.Z);
        Check(Pc.locks.Running && Pc.locks.code.text.StartsWith("<color=#77e199></color>"), "lock task: a wrong key starts over");
        for (int i = 0; i < Pc.locks.codeLength; i++) yield return Tap(KeyOf(Pc.locks.NextLetter));
        Check(!Pc.locks.Running && Home.backDoor.LockArmed, "lock task: the right code arms it again");

        Pc.StartTask(TaskKind.Breaker, EntryKind.FrontDoor);
        float battery = Home.Battery;
        Check(!Home.LampsLit && !Home.MainsOn, "power cut: the lamps go out");
        yield return Tap(Key.F3);
        yield return new WaitForSeconds(1f);
        yield return Shot("breaker");
        Check(Home.Battery < battery, "power cut: the battery drains");
        yield return Until(() => !Pc.breaker.InGreen, 3);
        yield return Tap(Key.Space);
        Check(Pc.breaker.Running, "power cut: Space outside the green does not help");
        for (int i = 0; i < 12 && Pc.breaker.Running; i++) { yield return Until(() => Pc.breaker.InGreen, 5); yield return Tap(Key.Space); }
        Check(!Pc.breaker.Running && Home.MainsOn && Home.LampsLit, "power cut: three hits bring the power back");
    }

    IEnumerator CheckMachines()
    {
        // Outside: bolt, floodlights, sprinkler.
        Gunman front = game.night.Spawn(EntryKind.FrontDoor), back = game.night.Spawn(EntryKind.BackDoor);
        yield return Tap(Key.F2);
        Time.timeScale = 2;
        yield return Until(() => front.transform.position.z > -9f, 12);
        Time.timeScale = 1;
        yield return new WaitForSecondsRealtime(0.5f);
        yield return Shot("cameras_front");
        CheckFeeds();
        Check(Pc.housePage.motionTexts[0].text == "MOTION", "the front camera marks the gunman");
        Time.timeScale = 3;
        yield return Until(() => front.Now == Gunman.State.Breach && Home.frontDoor.Forced > 0.5f, 12);
        Time.timeScale = 1;
        Check(Home.frontDoor.Forced > 0.5f && !Home.frontDoor.Open, "he forces the locked front door slowly");
        float forced = Home.frontDoor.Forced, battery = Home.Battery;
        yield return Tap(Key.Digit1);
        Check(front.Now == Gunman.State.Stunned && Home.frontDoor.Forced < forced - 0.3f && Home.Battery < battery - 10, "bolt: he is thrown back and it costs battery");
        yield return new WaitForSecondsRealtime(0.4f);
        yield return Shot("bolt");
        yield return Click(Pc.housePage.rows[2].button);
        Check(Home.FloodOn && front.Now == Gunman.State.Stunned && front.LastTrouble == Gunman.Trouble.Blinded, "floodlights: clicking the button blinds him");
        yield return new WaitForSecondsRealtime(0.8f);
        yield return Shot("floodlights");
        Time.timeScale = 3;
        yield return Until(() => House.InGarden(back.transform.position) && back.transform.position.x > -1f, 15);
        Time.timeScale = 1;
        yield return Shot("garden_walk");
        yield return Tap(Key.Digit4);
        yield return new WaitForSecondsRealtime(0.8f);
        Check(back.Now == Gunman.State.Stunned && back.LastTrouble == Gunman.Trouble.Soaked, "sprinkler: it stops the one in the garden");
        yield return Shot("sprinkler");
        Home.AddBattery(100);

        // Enough of that and he goes home.
        for (int i = 0; i < 4 && back.Now != Gunman.State.Leaving; i++) { back.Stun(Gunman.Trouble.Soaked, 0.2f); yield return new WaitForSeconds(0.5f); }
        Check(back.Now == Gunman.State.Leaving && game.night.DrivenOff == 1, "after four hits from machines he gives up");
        Time.timeScale = 4;
        yield return Until(() => back == null, 12);
        Time.timeScale = 1;
        Check(back == null && game.night.Gunmen.Count == 1, "and walks away from the house");

        // Inside: radio, vacuum, lights. The dead lock lets him in quickly.
        Home.frontDoor.SetLock(false);
        Hide();
        Time.timeScale = 3;
        yield return Until(() => front.HasEntered, 12);
        Time.timeScale = 1;
        Check(front.HasEntered && Home.frontDoor.Open, "a dead lock lets him in within seconds");
        Home.AddBattery(100);
        yield return new WaitForSecondsRealtime(0.5f);
        Check(Home.Use(Machine.Radio) && front.Now == Gunman.State.Lured, "radio: he turns towards it");
        Time.timeScale = 3;
        yield return Until(() => front.CurrentRoom == Room.Living, 6);
        Time.timeScale = 1;
        Check(front.CurrentRoom == Room.Living, "radio: he walks to the living room");
        yield return FilmFrom(new Vector3(6.9f, 1.6f, -0.2f), front.transform, "lured");
        Check(Home.Use(Machine.Vacuum), "vacuum: starts");
        Time.timeScale = 2;
        yield return Until(() => front.LastTrouble == Gunman.Trouble.Tripped && front.Now == Gunman.State.Stunned, 9);
        Check(front.LastTrouble == Gunman.Trouble.Tripped, "vacuum: it reaches him and trips him");
        Time.timeScale = 1;
        yield return new WaitForSeconds(0.8f);
        yield return FilmFrom(front.transform.position + new Vector3(1.6f, 1.6f, 1.2f), front.transform, "tripped");
        bool lit = Home.LampsLit;
        Home.Use(Machine.Lights);
        Check(lit && !Home.LampsLit, "lights: the switch turns the lamps off");
        yield return new WaitForSecondsRealtime(0.3f);
        yield return FilmFrom(new Vector3(6.9f, 1.6f, -0.2f), front.transform, "dark_house");
        yield return new WaitForSeconds(0.6f);
        Home.Use(Machine.Lights);
        yield return Clear();
    }

    // Lets one gunman in through each entrance and follows him until he has searched every room.
    IEnumerator CheckEntries()
    {
        foreach (EntryKind kind in new[] { EntryKind.FrontDoor, EntryKind.BackDoor, EntryKind.LivingWindow })
        {
            Home.ReseatDoors();
            Home.officeDoor.Swing(false);
            Hide();
            Gunman g = game.night.Spawn(kind);
            var rooms = new HashSet<Room>();
            float still = 0, worst = 0, limit = Time.time + 150;
            bool throughDoor = false;
            Vector3 last = g.transform.position;
            Time.timeScale = 6;
            while (Time.time < limit && !(rooms.Contains(Room.Office) && rooms.Contains(Room.Hall) && rooms.Contains(Room.Living)))
            {
                yield return null;
                if (g.CurrentRoom != Room.Outside) rooms.Add(g.CurrentRoom);
                if (!g.HasEntered && g.Now != Gunman.State.Climb && g.CurrentRoom != Room.Outside) throughDoor = true;
                if (g.CurrentRoom == Room.Office && !Home.officeDoor.Open) throughDoor = true;
                bool moved = (g.transform.position - last).magnitude > 0.02f;
                last = g.transform.position;
                still = moved || g.Now == Gunman.State.Breach ? 0 : still + Time.deltaTime;
                worst = Mathf.Max(worst, still);
            }
            Time.timeScale = 1;
            Check(rooms.Count == 3 && !throughDoor && worst < 6f, kind + ": gets in, searches office, hall and living room, never through a shut door (" + string.Join(", ", rooms) + ", longest stop " + worst.ToString("0.0") + " s)");
            if (kind == EntryKind.LivingWindow) Check(Home.Find(kind).window.Broken, "the window is smashed");
            yield return Clear();
        }
    }

    IEnumerator CheckShooting()
    {
        if (Player.Seated) { yield return Tap(Key.Tab); yield return Until(() => !Player.Seated && !Player.Moving, 3); }
        Home.ReseatDoors();
        Home.officeDoor.Swing(true);
        Teleport(new Vector3(3.2f, 0, -0.6f));
        Gunman g = PlaceInside(new Vector3(6.6f, 0, 0.6f));
        g.enabled = false;                                             // stand still: this is about aiming
        yield return LookAt(() => g.look.torso.position + Vector3.up * 0.3f, 1.5f);
        yield return Shot("pistol_hip");
        SetMouse(false, true);
        yield return new WaitForSecondsRealtime(0.5f);
        yield return LookAt(() => g.look.torso.position + Vector3.up * 0.3f, 1.2f);
        yield return Shot("pistol_aim");
        int loaded = game.pistol.Loaded;
        yield return Shoot("muzzle_flash");
        Check(game.pistol.Loaded == loaded - 1 && game.pistol.ShotsHit == 1 && !g.Dead, "an aimed shot at the crosshair hits, one body shot does not kill");
        yield return new WaitForSecondsRealtime(0.5f);
        yield return LookAt(() => g.look.torso.position + Vector3.up * 0.3f, 1.2f);
        yield return Shoot(null);
        Check(g.Dead && game.night.Gunmen.Count == 0, "the second body shot stops him");
        SetMouse(false, false);
        yield return new WaitForSecondsRealtime(1.2f);
        yield return Shot("gunman_down");

        yield return Tap(Key.R);
        Check(game.pistol.Reloading, "R reloads");
        yield return new WaitForSecondsRealtime(0.8f);
        yield return Shot("reload");
        yield return Until(() => !game.pistol.Reloading, 3);
        Check(game.pistol.Loaded == 6 && game.pistol.Spare == 1, "reload takes only what is missing (" + game.pistol.Loaded + " + " + game.pistol.Spare + ")");

        int spare = game.pistol.Spare;
        yield return WalkTo(g.body.focusPoint, 1.0f);
        yield return LookAt(() => g.body.focusPoint.position, 1f);
        Check(Player.Target == g.body, "his pockets can be reached");
        yield return Tap(Key.E);
        Check(game.pistol.Spare == spare + 1, "searching him gives one round");
        yield return WalkTo(game.night.tin.focusPoint, 1.2f);
        yield return LookAt(() => game.night.tin.focusPoint.position, 1f);
        yield return Shot("bread_tin");
        yield return Tap(Key.E);
        Check(game.pistol.Spare == spare + 5, "the bread tin gives four rounds");

        // Head shot.
        Gunman h = PlaceInside(new Vector3(4.2f, 0, -2.6f));
        h.enabled = false;
        SetMouse(false, true);
        yield return LookAt(() => h.headCollider.bounds.center, 1.2f);
        yield return new WaitForSecondsRealtime(0.4f);
        yield return LookAt(() => h.headCollider.bounds.center, 0.8f);
        yield return Shot("close_up");
        yield return Shoot(null);
        Check(h.Dead, "a head shot stops him at once");
        SetMouse(false, false);
        yield return LookAt(() => Player.Eyes + new Vector3(0, -0.2f, 3), 3);
        int guard = 0;
        while (game.pistol.Loaded + game.pistol.Spare > 0 && guard++ < 30)
        {
            if (game.pistol.Loaded == 0) { yield return Tap(Key.R); Time.timeScale = 4; yield return Until(() => !game.pistol.Reloading, 3); Time.timeScale = 1; }
            yield return Shoot(null);
        }
        int fired = game.pistol.ShotsFired;
        yield return Shoot(null);
        Check(game.pistol.ShotsFired == fired && game.pistol.Loaded == 0, "then the ammo is gone: the trigger only clicks");
        yield return Shot("empty");
    }

    // A crouching player in the dark, behind the armchair, against one in the light.
    IEnumerator CheckHiding()
    {
        yield return Clear();
        Home.ReseatDoors();
        if (Home.LampsLit) Home.Use(Machine.Lights);
        yield return new WaitForSeconds(0.6f);
        Player.Heal(100);
        Teleport(new Vector3(-2.05f, 0, 0.55f));
        if (!Player.Crouched) yield return Tap(Key.C);
        yield return LookAt(() => Home.officeDoor.focusPoint.position, 2);
        Home.officeDoor.Swing(false);
        Gunman g = PlaceInside(new Vector3(0.5f, 0, -3.2f));
        bool opened = false, inOffice = false, leftAgain = false, seen = false;
        float limit = Time.time + 60;
        Time.timeScale = 2;
        while (Time.time < limit && !leftAgain && !seen)
        {
            yield return null;
            opened |= Home.officeDoor.Open;
            if (g.CurrentRoom == Room.Office)
            {
                if (!inOffice) { inOffice = true; Time.timeScale = 1; yield return new WaitForSeconds(0.7f); yield return Shot("hiding"); Time.timeScale = 2; }
            }
            else if (inOffice) leftAgain = true;
            seen |= g.Now == Gunman.State.Fight;
        }
        Time.timeScale = 1;
        Check(opened && inOffice, "he opens the shut office door and comes in");
        Check(leftAgain && !seen, "crouched in the dark corner: he searches the office and leaves without seeing the player");
        yield return Clear();
        if (Player.Crouched) yield return Tap(Key.C);
        if (!Home.LampsLit) Home.Use(Machine.Lights);
    }

    IEnumerator CheckDeath()
    {
        Teleport(new Vector3(0.3f, 0, 0.3f));
        Home.officeDoor.Swing(true);
        yield return LookAt(() => Home.officeDoor.focusPoint.position, 2);
        Gunman g = PlaceInside(new Vector3(-0.9f, 0, -3.4f));
        Vector3 start = g.transform.position;
        yield return Until(() => g.Now == Gunman.State.Fight, 10);
        Check(g.Now == Gunman.State.Fight, "he sees a player who stands in the light");
        yield return Until(() => Player.Health < 100, 12);
        yield return Shot("under_fire");
        Check(Player.Health < 100, "he shoots and hits");
        Time.timeScale = 2;
        yield return Until(() => game.Now == GameManager.Phase.Lost, 25);
        Time.timeScale = 1;
        Check(game.Now == GameManager.Phase.Lost, "the player can die");
        yield return new WaitForSecondsRealtime(1.0f);
        yield return Shot("dying");
        yield return new WaitForSecondsRealtime(3.2f);
        yield return Shot("lost");
        yield return Click(game.hud.againButton);
    }

    IEnumerator AfterRestart()
    {
        yield return new WaitForSecondsRealtime(1.5f);
        bool fresh = game.Now == GameManager.Phase.Title && Player.Health == 100 && game.pistol.Loaded == 6 && game.pistol.Spare == 3 && game.night.Gunmen.Count == 0 && game.night.WaveNumber == 0 && !game.night.Located
            && Pc.ledger.PartsSent == 0 && Home.Battery >= 99 && !Home.frontDoor.Open && !Home.Find(EntryKind.LivingWindow).window.Broken && Time.timeScale == 1 && game.hud.titlePanel.activeInHierarchy;
        Check(fresh, "Try again gives a completely fresh night");
        yield return Tap(Key.Enter);
        yield return new WaitForSecondsRealtime(0.3f);
        yield return Tap(Key.Escape);
        Check(game.Now == GameManager.Phase.Playing, "and it starts again");
        Finish();
    }

    // ---------- scenario: a player who does nothing ----------

    IEnumerator DoNothing()
    {
        yield return new WaitForSecondsRealtime(2f);
        yield return Tap(Key.Enter);
        yield return new WaitForSecondsRealtime(0.3f);
        yield return Tap(Key.Escape);
        Time.timeScale = 4;
        yield return Until(() => game.Now == GameManager.Phase.Lost || game.Now == GameManager.Phase.Won, 200);
        Time.timeScale = 1;
        Check(game.Now == GameManager.Phase.Lost, "a player who does nothing loses, after " + game.SecondsPlayed.ToString("0") + " s in wave " + game.night.WaveNumber);
        yield return new WaitForSecondsRealtime(4.5f);
        yield return Shot("passive_lost");
        Finish();
    }

    // ---------- scenario: the whole night ----------

    IEnumerator PlayToWin()
    {
        yield return new WaitForSecondsRealtime(2f);
        yield return Tap(Key.Enter);
        yield return new WaitForSecondsRealtime(0.3f);
        yield return Tap(Key.Escape);
        yield return new WaitForSecondsRealtime(1f);
        const float speed = 3f;
        Time.timeScale = speed;
        int wave = 0, health = 100;
        float nextPeek = 0, alertSince = -1;
        bool tinTaken = false, shotInside = false;
        while (game.Now == GameManager.Phase.Playing)
        {
            yield return null;
            if (game.night.WaveNumber != wave) { wave = game.night.WaveNumber; Note("wave " + wave + " at " + game.SecondsPlayed.ToString("0") + " s, ledger " + (Pc.ledger.TotalProgress * 100).ToString("0") + "%, ammo " + game.pistol.Loaded + "+" + game.pistol.Spare + ", health " + Player.Health); }
            if (Player.Health != health) { health = Player.Health; Note("health " + health + " at " + game.SecondsPlayed.ToString("0") + " s"); }

            Gunman inside = Nearest();
            if (inside != null)
            {
                if (Player.Seated)
                {
                    if (Home.LampsLit) { yield return Tap(Key.F2); yield return Tap(Key.Digit7); }
                    yield return Tap(Key.Tab);
                    yield return Until(() => !Player.Moving, 3);
                    if (game.pistol.Loaded < 6 && game.pistol.Spare > 0) yield return Tap(Key.R);
                }
                yield return Ambush(inside);
                if (!shotInside) { shotInside = true; yield return Shot("win_fight"); }
                continue;
            }
            SetMouse(false, false);
            if (!Player.Seated && !Player.Moving)
            {
                if (game.night.Gunmen.Count == 0 && game.night.tin.Unlocked && !tinTaken && game.night.WaveNumber < 3)
                {
                    tinTaken = true;
                    yield return OpenOfficeDoor();
                    yield return WalkTo(game.night.tin.focusPoint, 1.2f);
                    yield return LookAt(() => game.night.tin.focusPoint.position, 1.5f);
                    yield return Tap(Key.E);
                    Note("fetched the ammo at " + game.SecondsPlayed.ToString("0") + " s: " + game.pistol.Loaded + "+" + game.pistol.Spare);
                }
                yield return Sit();
                continue;
            }
            if (Player.Moving) continue;

            // At the desk: alerts first, then a look at the doors, then the ledger.
            bool alert = Pc.trace.Running || Pc.locks.Running || Pc.breaker.Running;
            if (!alert) alertSince = -1; else if (alertSince < 0) alertSince = Time.time;
            bool late = Clumsy && alert && Time.time - alertSince < 7;       // has not noticed it yet
            if (late) { if (Pc.ledger.CanType) { if (Pc.Current != Computer.Page.Ledger) yield return Tap(Key.F1); yield return TapLetter(speed); } }
            else if (Pc.trace.Running) { yield return Tap(Key.F3); if (Pc.Current != Computer.Page.Trace) continue; for (int i = 0; i < 6 && Pc.trace.Running; i++) { yield return Click(Pc.trace.NextRelay); if (Clumsy) yield return new WaitForSeconds(1.5f); } }
            else if (Pc.locks.Running) { if (Pc.Current != Computer.Page.Lock) { yield return Tap(Key.F3); continue; } yield return Tap(KeyOf(Pc.locks.NextLetter)); yield return new WaitForSeconds(Clumsy ? 0.8f : 0.25f); }
            else if (Pc.breaker.Running) { if (Pc.Current != Computer.Page.Breaker) { yield return Tap(Key.F3); continue; } if (Pc.breaker.InGreen) yield return Tap(Key.Space); }
            else if (Time.time > nextPeek && game.night.Gunmen.Count > 0)
            {
                nextPeek = Time.time + (Clumsy ? 10 : 5);
                yield return Tap(Key.F2);
                if (Home.frontDoor.Forced > 0.5f && Home.Problem(Machine.BoltFront) == "") yield return Tap(Key.Digit1);
                if (Home.backDoor.Forced > 0.5f && Home.Problem(Machine.BoltBack) == "") yield return Tap(Key.Digit2);
                if (game.night.Gunmen.Exists(g => g.Now == Gunman.State.Breach) && Home.Battery > 60) yield return Tap(Key.Digit3);
                yield return new WaitForSeconds(0.6f);
            }
            else
            {
                if (Pc.Current != Computer.Page.Ledger) yield return Tap(Key.F1);
                if (Pc.ledger.CanType) yield return TapLetter(speed);
                else if (game.night.Gunmen.Count == 0 && game.night.tin.Unlocked && !tinTaken && game.night.WaveNumber < 3) { yield return Tap(Key.Tab); yield return Until(() => !Player.Moving, 3); }
            }
        }
        Time.timeScale = 1;
        Check(game.Now == GameManager.Phase.Won, "the night can be won: " + game.SecondsPlayed.ToString("0") + " s, " + game.night.Down + " down, " + game.night.DrivenOff + " driven off, " + game.pistol.ShotsHit + " of " + game.pistol.ShotsFired + " shots hit, health " + Player.Health);
        yield return new WaitForSecondsRealtime(3.5f);
        yield return Shot("won");
        Finish();
    }

    // The nearest gunman inside, and one who can be seen before one behind a wall.
    Gunman Nearest()
    {
        Gunman best = null;
        float bestScore = 999;
        foreach (Gunman g in game.night.Gunmen)
        {
            if (!g.HasEntered) continue;
            float score = Vector3.Distance(g.transform.position, Player.transform.position) + (Physics.Linecast(Player.Eyes, g.look.torso.position + Vector3.up * 0.3f, Gunman.SolidLayers) ? 50 : 0);
            if (score < bestScore) { best = g; bestScore = score; }
        }
        return best;
    }

    Vector3 aimOff;

    // Waits in the corner of the office with the gun on the door, and shoots at what comes into view.
    IEnumerator Ambush(Gunman target)
    {
        if (!Player.Crouched) yield return Tap(Key.C);
        SetMouse(false, true);
        Vector3 chest = target.look.torso.position + Vector3.up * 0.3f;
        bool visible = Vector3.Distance(Player.Eyes, chest) < 9f && !Physics.Linecast(Player.Eyes, chest, Gunman.SolidLayers);
        Vector3 aimAt = visible ? chest : Home.officeDoor.transform.position + Vector3.up * 1.25f;
        float off = Turn(aimAt);
        if (visible && Clumsy) { yield return new WaitForSeconds(0.6f); aimOff = UnityEngine.Random.insideUnitSphere * 0.35f; yield return LookAt(() => target.look.torso.position + Vector3.up * 0.3f + aimOff, 1.5f); off = 0; }
        if (visible && off < 1.6f && !game.pistol.Reloading) { yield return Shoot(null); yield return new WaitForSeconds(0.25f); }
        if (!visible && game.pistol.Loaded <= 2 && game.pistol.Spare > 0 && !game.pistol.Reloading) yield return Tap(Key.R);
    }

    // ---------- moving gunmen and the player about for the checks ----------

    Gunman PlaceInside(Vector3 where)
    {
        Gunman g = game.night.Spawn(EntryKind.LivingWindow);
        g.PlaceInside(where);
        return g;
    }

    void Teleport(Vector3 where)
    {
        var body = Player.GetComponent<CharacterController>();
        body.enabled = false;
        Player.transform.position = where;
        body.enabled = true;
    }

    // Puts the player at the far end of the garden, so that nobody finds them.
    void Hide()
    {
        if (Player.Seated) Player.StandUp();
        StartCoroutine(HideSoon());
    }

    IEnumerator HideSoon()
    {
        while (Player.Moving) yield return null;
        Teleport(new Vector3(11f, 0, 10.5f));
    }

    IEnumerator Clear()
    {
        foreach (Gunman g in new List<Gunman>(game.night.Gunmen)) Destroy(g.gameObject);
        game.night.Gunmen.Clear();
        yield return null;
    }

    IEnumerator Sit()
    {
        yield return LookAt(() => Player.interactables[0].focusPoint.position, 4);
        if (Player.Target != Player.interactables[0]) yield return WalkTo(Player.interactables[0].focusPoint, 1.5f);
        yield return LookAt(() => Player.interactables[0].focusPoint.position, 4);
        yield return Tap(Key.E);
        yield return Until(() => Player.Seated, 3);
    }

    IEnumerator OpenOfficeDoor()
    {
        if (Home.officeDoor.Open) yield break;
        yield return WalkTo(Home.officeDoor.focusPoint, 1.3f);
        yield return LookAt(() => Home.officeDoor.focusPoint.position, 3);
        yield return Tap(Key.E);
    }

    // A picture from any place, for looking at what the house does while the player is away.
    IEnumerator FilmFrom(Vector3 where, Transform at, string name)
    {
        Transform eye = Player.view.transform;
        Player.enabled = false;
        eye.position = where;
        eye.LookAt(at.position + Vector3.up * 0.9f);
        yield return null;
        yield return Shot(name);
        Player.enabled = true;
    }

    void CheckFeeds()
    {
        for (int i = 0; i < 4; i++)
        {
            RenderTexture feed = Pc.housePage.cameras.cameras[i].targetTexture, old = RenderTexture.active;
            var copy = new Texture2D(feed.width, feed.height, TextureFormat.RGB24, false);
            RenderTexture.active = feed;
            copy.ReadPixels(new Rect(0, 0, feed.width, feed.height), 0, 0);
            RenderTexture.active = old;
            float sum = 0, max = 0;
            Color[] px = copy.GetPixels();
            foreach (Color c in px) { sum += c.grayscale; max = Mathf.Max(max, c.grayscale); }
            File.WriteAllBytes(Path.Combine(folder, "feed" + (i + 1) + ".png"), copy.EncodeToPNG());
            Destroy(copy);
            float average = sum / px.Length;
            Check(average > 0.04f && average < 0.7f && max > 0.25f, "camera " + (i + 1) + " shows a readable picture (average " + average.ToString("0.00") + ")");
        }
    }

    // ---------- robot hands ----------

    static Key KeyOf(char c) => c >= 'A' && c <= 'Z' ? Key.A + (c - 'A') : c == '0' ? Key.Digit0 : Key.Digit1 + (c - '1');

    IEnumerator TypeUntil(Func<bool> done, float speed)
    {
        Time.timeScale = speed;
        float limit = Time.realtimeSinceStartup + 40;
        while (!done() && Time.realtimeSinceStartup < limit) yield return TapLetter(speed);
        Time.timeScale = 1;
    }

    // About six presses per game second, like a person mashing keys.
    IEnumerator TapLetter(float speed)
    {
        float wait = 1f / (Clumsy ? 4f : 6f) / speed, start = Time.realtimeSinceStartup;
        yield return Tap(Key.A + UnityEngine.Random.Range(0, 26));
        while (Time.realtimeSinceStartup - start < wait) yield return null;
    }

    IEnumerator Tap(Key key)
    {
        held.Add(key); SendKeys();
        yield return null; yield return null;
        held.Remove(key); SendKeys();
        yield return null;
    }

    void SendKeys()
    {
        var state = new KeyboardState();
        foreach (Key k in held) state.Set(k, true);
        InputSystem.QueueStateEvent(keys, state);
    }

    void SetMouse(bool left, bool right) { leftDown = left; rightDown = right; SendMouse(Vector2.zero); }

    void SendMouse(Vector2 delta)
    {
        var state = new MouseState { position = pointer, delta = delta };
        if (leftDown) state = state.WithButton(MouseButton.Left);
        if (rightDown) state = state.WithButton(MouseButton.Right);
        InputSystem.QueueStateEvent(mouse, state);
    }

    IEnumerator Shoot(string picture)
    {
        leftDown = true; SendMouse(Vector2.zero);
        yield return null;
        if (picture != null) yield return Shot(picture); else yield return null;
        leftDown = false; SendMouse(Vector2.zero);
        yield return new WaitForSeconds(0.32f);
    }

    IEnumerator Click(Button button)
    {
        // Move there first and wait for the camera lean to settle, as a hand would.
        for (int i = 0; i < 18; i++) { pointer = ScreenPoint(button.transform); SendMouse(Vector2.zero); yield return null; }
        pointer = ScreenPoint(button.transform);
        leftDown = true; SendMouse(Vector2.zero);
        yield return null; yield return null;
        leftDown = false; SendMouse(Vector2.zero);
        yield return null; yield return null; yield return null;
    }

    Vector2 ScreenPoint(Transform target)
    {
        var rect = (RectTransform)target;
        Vector3 centre = rect.TransformPoint(rect.rect.center);
        Canvas canvas = target.GetComponentInParent<Canvas>().rootCanvas;
        return canvas.renderMode == RenderMode.WorldSpace ? (Vector2)Player.view.WorldToScreenPoint(centre) : (Vector2)centre;
    }

    // One small mouse movement towards a point. Returns how many degrees are left.
    float Turn(Vector3 to)
    {
        Vector3 want = Quaternion.LookRotation(to - Player.Eyes).eulerAngles, now = Player.view.transform.eulerAngles;
        float yaw = Mathf.DeltaAngle(now.y, want.y), pitch = Mathf.DeltaAngle(now.x, want.x);
        float scale = 1f / (Player.mouseSensitivity * Mathf.Lerp(1f, 0.65f, game.pistol.Aim));
        SendMouse(new Vector2(Mathf.Clamp(yaw * 0.4f, -9, 9), Mathf.Clamp(-pitch * 0.4f, -6, 6)) * scale);
        return Mathf.Max(Mathf.Abs(yaw), Mathf.Abs(pitch));
    }

    IEnumerator LookAt(Func<Vector3> point, float within)
    {
        float limit = Time.realtimeSinceStartup + 4;
        int good = 0;
        while (good < 3 && Time.realtimeSinceStartup < limit)
        {
            good = Turn(point()) < within ? good + 1 : 0;
            yield return null; yield return null;                       // wait until the last movement has arrived
        }
        SendMouse(Vector2.zero);
        yield return null;
    }

    // Finds the way over the floor map, then turns with the mouse and walks with W.
    IEnumerator WalkTo(Transform goal, float close)
    {
        var path = new NavMeshPath();
        NavMesh.SamplePosition(goal.position, out NavMeshHit end, 2.5f, NavMesh.AllAreas);
        float limit = Time.time + 25;
        while (Time.time < limit)
        {
            Vector3 flat = goal.position - Player.transform.position;
            flat.y = 0;
            if (flat.magnitude < close) break;
            NavMesh.SamplePosition(Player.transform.position, out NavMeshHit from, 1f, NavMesh.AllAreas);
            if (!NavMesh.CalculatePath(from.position, end.position, NavMesh.AllAreas, path) || path.corners.Length < 2) break;
            Vector3 next = path.corners[1];
            for (int i = 1; i < path.corners.Length - 1 && (next - Player.transform.position).magnitude < 0.35f; i++) next = path.corners[i + 1];
            if ((path.corners[path.corners.Length - 1] - Player.transform.position).magnitude < 0.25f) break;
            float off = Turn(new Vector3(next.x, Player.Eyes.y, next.z));
            held.Clear();
            if (off < 30) held.Add(Key.W);
            SendKeys();
            yield return null;
        }
        held.Clear(); SendKeys(); SendMouse(Vector2.zero);
        yield return null; yield return null;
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

    static void Finish()
    {
        Check(errors == 0, "no errors in the log");
        results.Insert(0, failures == 0 ? "RESULT PASS" : "RESULT FAIL (" + failures + ")");
        results.Add("INFO average frame rate " + (Time.frameCount / Time.realtimeSinceStartup).ToString("0"));
        File.WriteAllLines(Path.Combine(folder, "result.txt"), results);
        Application.Quit(failures == 0 ? 0 : 1);
    }
}
