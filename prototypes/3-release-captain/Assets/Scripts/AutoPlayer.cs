using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace ReleaseCaptain
{
    /// <summary>
    /// A robot tester, only created when the game starts with "-autoplay folder".
    /// It plays through a pretend mouse and keyboard, so it uses the same path as a real player.
    /// It reads the dials, not the hidden state, to decide which fix to use.
    /// </summary>
    public class AutoPlayer : MonoBehaviour
    {
        string folder;
        float speed = 2.5f;
        int only = -1;
        Mouse mouse;
        Keyboard keyboard;
        bool leftHeld, rightHeld;
        Vector2 pointer;
        readonly StringBuilder log = new StringBuilder();
        int passed, failed, exceptions, shot;

        FlightDirector director;
        PilotCamera pilot;
        Hud hud;
        CockpitDisplays displays;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { FlightDirector.ForcedIncidents = null; FlightDirector.SkipBriefing = false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            string[] a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "-autoplay");
            if (i < 0 || i + 1 >= a.Length) return;
            var p = new GameObject("Auto player").AddComponent<AutoPlayer>();
            DontDestroyOnLoad(p.gameObject);
            p.folder = a[i + 1];
            int s = Array.IndexOf(a, "-autospeed"); if (s >= 0) p.speed = float.Parse(a[s + 1], System.Globalization.CultureInfo.InvariantCulture);
            int o = Array.IndexOf(a, "-scenario"); if (o >= 0) p.only = int.Parse(a[o + 1]);
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(folder);
            Application.logMessageReceived += (msg, trace, type) =>
            {
                if (type != LogType.Exception && type != LogType.Error) return;
                exceptions++; log.AppendLine("ERROR LOGGED: " + msg);
            };
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            foreach (var d in InputSystem.devices.ToArray()) if (d is Mouse || d is Keyboard) InputSystem.DisableDevice(d);
            mouse = InputSystem.AddDevice<Mouse>("AutoMouse");
            keyboard = InputSystem.AddDevice<Keyboard>("AutoKeyboard");
            mouse.MakeCurrent(); keyboard.MakeCurrent();
            AudioListener.volume = 0f;

            Func<IEnumerator>[] scenarios = { GoodFlight, SkipsAndRollsBack, RecklessOutage, HardLanding };
            for (int i = 0; i < scenarios.Length; i++)
            {
                if (only >= 0 && only != i) continue;
                yield return Guard(scenarios[i](), 420f, "scenario " + i);
            }
            Check(exceptions == 0, $"no errors or exceptions logged ({exceptions})");
            string head = failed == 0 ? "PASS" : "FAIL";
            File.WriteAllText(Path.Combine(folder, "result.txt"), $"{head}: {passed} passed, {failed} failed\n{log}");
            Application.Quit(failed == 0 ? 0 : 1);
        }

        /// <summary>Run a scenario but give up if it takes too long.</summary>
        IEnumerator Guard(IEnumerator routine, float seconds, string label)
        {
            bool done = false;
            IEnumerator Wrap() { yield return routine; done = true; }
            var c = StartCoroutine(Wrap());
            float start = Time.realtimeSinceStartup;
            while (!done && Time.realtimeSinceStartup - start < seconds) yield return null;
            if (!done) { StopAllCoroutines(); Check(false, label + " timed out in phase " + director.Phase); File.WriteAllText(Path.Combine(folder, "result.txt"), "FAIL: timed out\n" + log); Application.Quit(2); }
        }

        // ------------------------------------------------------------- scenarios

        IEnumerator GoodFlight()
        {
            FlightDirector.ForcedIncidents = new List<IncidentKind> { IncidentKind.MemoryLeak, IncidentKind.BadConfig, IncidentKind.TrafficSpike, IncidentKind.DatabaseOverload };
            Find();
            yield return Wait(1.2f);
            yield return Shot("briefing");
            Check(Cursor.lockState == CursorLockMode.None, "cursor is free on the briefing");
            yield return Click(hud.startButton.transform);
            Check(director.Phase == FlightPhase.Preflight, "Take the seat button starts pre-flight");
            Time.timeScale = speed;
            yield return Wait(1f);
            Check(Cursor.lockState == CursorLockMode.Locked, "cursor is captured in play");
            yield return Shot("seat");
            yield return Aim(displays.checklistPage.transform.parent);
            yield return Shot("clipboard");
            for (int i = 0; i < 5; i++)
            {
                yield return Use(director.checklistSwitches[i]);
                if (i == 1) yield return Shot("overhead");
                yield return Until(() => director.checklist[i].state == ItemState.Done, 12);
                if (i == 0)
                {
                    yield return Use(director.checklistSwitches[0]);
                    Check(director.checklist[0].state == ItemState.Done, "a finished check cannot be switched off");
                }
            }
            Check(director.ItemsUnfinished == 0, "all five checks finish");
            yield return Shot("overhead_done");

            // Pause and resume.
            yield return Key(UnityEngine.InputSystem.Key.Escape);
            Check(hud.Paused && Time.timeScale == 0f && Cursor.lockState == CursorLockMode.None, "Esc pauses and frees the cursor");
            yield return Shot("pause");
            yield return Click(hud.resumeButton.transform);
            Check(!hud.Paused && Mathf.Approximately(Time.timeScale, speed), "Resume continues");

            yield return Grab(director.rolloutLever);
            yield return Climb(true);
            Check(director.Phase == FlightPhase.Cruise, "climb reaches 100% and cruise");
            Check(director.Service.errorBudget > 90f, $"careful climb costs little budget ({director.Service.errorBudget:0})");
            LetGo();
            yield return LookAhead();
            yield return Shot("cruise");
            yield return Aim(displays.checklistPage.transform.parent);
            yield return Shot("handbook");
            yield return Cruise(true);
            Check(director.IncidentsFixed == 4, $"all four incident types diagnosed from the dials and fixed ({director.IncidentsFixed})");
            yield return LookAhead();
            yield return Wait(2f);
            yield return Shot("hold");
            yield return Until(() => director.Phase == FlightPhase.Landing, 60);
            yield return Land(false);
            Check(director.Phase == FlightPhase.Rollout, "touches down");
            yield return Shot("touchdown");
            yield return Until(() => director.Phase == FlightPhase.Report, 30);
            yield return Wait(1f);
            yield return Shot("report_good");
            Report();
            Check(director.Report.result == FlightResult.Landed && director.Report.score >= 78, "good flight earns an A or B");
            Check(director.Report.wrongControls == 0, "no wrong controls used");
            yield return Click(hud.againButton.transform);
            yield return Wait(1f);
            Find();
            Check(director.Phase == FlightPhase.Preflight && director.Service.rollout == 0f && Time.timeScale == 1f, "Fly again gives a fresh pre-flight");
        }

        IEnumerator SkipsAndRollsBack()
        {
            yield return FreshStart();
            FlightDirector.ForcedIncidents = new List<IncidentKind> { IncidentKind.BadConfig, IncidentKind.MemoryLeak };
            yield return Use(director.checklistSwitches[FlightDirector.Monitoring]);
            Check(director.checklist[FlightDirector.Monitoring].outOfOrder, "out-of-order switch is noticed");
            yield return Until(() => director.checklist[FlightDirector.Monitoring].state == ItemState.Done, 12);
            yield return Aim(director.rolloutLever.pivot.GetChild(1));
            Press(true); yield return Wait(0.3f);
            Check(director.Phase == FlightPhase.Preflight && !director.rolloutLever.Locked, "first grab warns about unfinished checks");
            yield return Shot("skip_warning");
            LetGo(); yield return Wait(0.3f);
            yield return Grab(director.rolloutLever);
            yield return Climb(false);
            LetGo();
            Check(director.Service.baseErrors > 0.5f, "skipping tests raises errors");
            yield return Use(director.checklistSwitches[FlightDirector.Backup]);
            yield return Wait(1f);
            Check(!director.checklistSwitches[FlightDirector.Backup].IsOn, "backup is refused in the air");
            yield return Until(() => director.Service.errorRate > 6f, 60);
            yield return LookAhead();
            yield return Shot("storm");
            yield return Use(director.replicaSwitch);
            yield return Wait(1.5f);
            Check(director.WrongControls == 1 && !director.replicaSwitch.IsOn && director.Current != null, "a wrong control springs back and does not fix it");
            // The closed cover must protect the handle.
            yield return Aim(director.rollbackHandle.transform);
            Check(pilot.Hovered == director.rollbackCover, "closed cover blocks the rollback handle");
            yield return Use(director.rollbackCover);
            yield return Wait(1f);
            yield return Shot("cover_open");
            yield return Use(director.rollbackHandle);
            Check(director.Phase == FlightPhase.RollingBack, "handle starts the rollback");
            yield return Until(() => director.Phase == FlightPhase.Report, 30);
            yield return Wait(1f);
            yield return Shot("report_rollback");
            Report();
            Check(director.Report.result == FlightResult.RolledBack && director.Report.skipped == 4 && director.Report.score <= 65, "rollback is graded lower, with skipped items counted");
        }

        IEnumerator RecklessOutage()
        {
            yield return FreshStart();
            FlightDirector.ForcedIncidents = new List<IncidentKind> { IncidentKind.TrafficSpike, IncidentKind.DatabaseOverload };
            yield return Aim(director.rolloutLever.pivot.GetChild(1));
            Press(true); yield return Wait(0.2f); LetGo(); yield return Wait(0.2f);
            yield return LookAhead();
            // This one uses the keyboard: hold W all the way.
            keyHeld = UnityEngine.InputSystem.Key.W;
            yield return Until(() => director.rolloutLever.Value >= 0.999f, 30);
            keyHeld = UnityEngine.InputSystem.Key.None;
            Check(director.rolloutLever.Value >= 0.999f, "W pushes the rollout lever");
            yield return Until(() => director.Service.Turbulence > 0.6f, 20);
            Check(director.Service.errorRate > 3f, "a slammed throttle causes errors");
            yield return Shot("too_fast");
            yield return Until(() => director.Phase == FlightPhase.Report, 150);
            yield return Wait(1f);
            yield return Shot("report_outage");
            Report();
            Check(director.Report.result == FlightResult.Outage && director.Report.grade == "F", "ignoring everything ends in an automatic rollback and an F");
        }

        IEnumerator HardLanding()
        {
            yield return FreshStart();
            FlightDirector.ForcedIncidents = null; // the real random draw
            foreach (var s in director.checklistSwitches) yield return Use(s);
            yield return Until(() => director.ItemsUnfinished == 0, 20);
            yield return Grab(director.rolloutLever);
            yield return Climb(false);
            LetGo();
            yield return Cruise(false);
            Check(director.IncidentsFixed == director.IncidentsTotal && director.IncidentsTotal is 2 or 3, $"random draw gives two or three incidents, all fixed ({director.IncidentsFixed})");
            yield return Until(() => director.Phase == FlightPhase.Landing, 60);
            yield return Land(true);
            yield return Until(() => director.Phase == FlightPhase.Report, 30);
            yield return Wait(1f);
            yield return Shot("report_hard");
            Report();
            Check(director.Report.result == FlightResult.Landed && director.Report.touchdownRate > director.hardTouchdown, "full lever gives a hard landing");
            yield return Real(1.2f); // Enter is ignored for the first second, so nobody skips the report by accident
            yield return Key(UnityEngine.InputSystem.Key.Enter);
            yield return Wait(1f);
            Find();
            Check(director.Phase == FlightPhase.Preflight, "Enter replays from the report");
        }

        // ----------------------------------------------------------- flying skill

        IEnumerator Climb(bool photos)
        {
            bool shotA = false, shotB = false;
            while (director.Phase == FlightPhase.Preflight || director.Phase == FlightPhase.Takeoff)
            {
                float want = (director.Service.rollout + 2.3f / director.climbResponse) / 100f;
                if (director.Service.rollout > 92f) want = 1f;
                yield return DriveLever(director.rolloutLever, want);
                if (photos && !shotA && director.Service.rollout > 3f) { shotA = true; yield return Shot("lever"); }
                if (photos && !shotB && director.Service.rollout > 45f)
                {
                    shotB = true;
                    LetGo(); yield return LookAhead(); yield return Shot("climb"); yield return Grab(director.rolloutLever);
                }
            }
        }

        /// <summary>Decide from the needles alone, as the clipboard explains.</summary>
        IEnumerator Cruise(bool photos)
        {
            float onlyErrors = 0f;
            int photo = 0;
            while (director.Phase == FlightPhase.Cruise)
            {
                float mem = displays.memoryDial.Shown * 100, db = displays.databaseDial.Shown * 100, trf = displays.trafficDial.Shown * 100, err = displays.errorDial.Shown * 10;
                bool calm = mem < 60 && db < 60 && trf < 60;
                onlyErrors = calm && err > 2.2f ? onlyErrors + Time.deltaTime : 0f;
                CockpitControl fix = trf > 76 ? director.serversLever : mem > 76 ? director.restartButton : db > 76 ? director.replicaSwitch : onlyErrors > 2f ? director.configKnob : null;
                if (fix == null) { yield return null; continue; }
                if (photos) { yield return LookAhead(); yield return Shot("incident_" + ++photo); }
                if (fix is LeverControl lever)
                {
                    yield return Grab(lever);
                    float until = Time.realtimeSinceStartup + 6f;
                    while (lever.Value < 0.9f && Time.realtimeSinceStartup < until) yield return DriveLever(lever, 1f);
                    LetGo();
                }
                else yield return Use(fix);
                yield return Wait(0.4f);
                if (photos && photo == 1) yield return Shot("fixing");
                yield return Until(() => director.Current == null || director.Phase != FlightPhase.Cruise, 40);
                yield return Wait(1.5f); // let the needles settle
                onlyErrors = 0f;
            }
        }

        IEnumerator Land(bool hard)
        {
            yield return Grab(director.retireLever);
            bool a = false, b = false;
            while (director.Phase == FlightPhase.Landing)
            {
                float rate = hard ? 9f : director.Service.oldVersion > 22f ? 2.8f : 1.0f;
                yield return DriveLever(director.retireLever, (rate - 0.5f) / (director.maxRetireRate - 0.5f));
                if (hard) continue;
                if (!a && director.Service.oldVersion < 55f) { a = true; LetGo(); yield return LookAhead(); yield return Shot("approach"); yield return Grab(director.retireLever); }
                if (!b && director.Service.oldVersion < 9f) { b = true; LetGo(); yield return LookAhead(); yield return Shot("short_final"); }
            }
            LetGo();
        }

        // ------------------------------------------------------- pretend hardware

        UnityEngine.InputSystem.Key keyHeld = UnityEngine.InputSystem.Key.None;
        Vector2 nextDelta;

        void Update()
        {
            // One hardware report per frame, like a real mouse.
            var s = new MouseState { position = pointer, delta = nextDelta };
            if (leftHeld) s = s.WithButton(MouseButton.Left);
            if (rightHeld) s = s.WithButton(MouseButton.Right);
            InputSystem.QueueStateEvent(mouse, s);
            InputSystem.QueueStateEvent(keyboard, keyHeld == UnityEngine.InputSystem.Key.None ? new KeyboardState() : new KeyboardState(keyHeld));
            nextDelta = Vector2.zero;
        }

        void Press(bool down) => leftHeld = down;
        void LetGo() => leftHeld = false;

        IEnumerator Key(UnityEngine.InputSystem.Key k)
        {
            keyHeld = k; yield return Real(0.1f);
            keyHeld = UnityEngine.InputSystem.Key.None; yield return Real(0.25f);
        }

        IEnumerator Click(Transform button)
        {
            pointer = RectTransformUtility.WorldToScreenPoint(null, ((RectTransform)button).TransformPoint(((RectTransform)button).rect.center));
            yield return Real(0.2f);
            leftHeld = true; yield return Real(0.12f);
            leftHeld = false; yield return Real(0.25f);
        }

        /// <summary>Turn the head with mouse movement until the target is under the crosshair.</summary>
        IEnumerator Aim(Transform target)
        {
            float give = Time.realtimeSinceStartup + 6f;
            int steady = 0;
            var cam = pilot.transform;
            while (steady < 4 && Time.realtimeSinceStartup < give)
            {
                Vector3 to = target.position - cam.position;
                yield return TurnToward(to);
                steady = Vector3.Angle(cam.forward, to) < 1.1f ? steady + 1 : 0;
            }
        }

        IEnumerator TurnToward(Vector3 to)
        {
            Vector3 want = Quaternion.LookRotation(to).eulerAngles, have = pilot.transform.eulerAngles;
            float dx = Mathf.DeltaAngle(have.y, want.y), dy = Mathf.DeltaAngle(have.x, want.x);
            nextDelta = Vector2.ClampMagnitude(new Vector2(dx, -dy) * 0.22f / pilot.mouseSensitivity, 60f);
            yield return null;
        }

        IEnumerator LookAhead()
        {
            float end = Time.realtimeSinceStartup + 1.2f;
            while (Time.realtimeSinceStartup < end) yield return TurnToward(Quaternion.Euler(16, 0, 0) * Vector3.forward);
        }

        IEnumerator Use(CockpitControl c)
        {
            Transform t = c switch { ToggleControl k when k == director.rollbackCover => k.pivot.GetChild(0), _ => c.transform };
            yield return Aim(t);
            if (pilot.Hovered != c) Check(false, $"crosshair reaches {c.displayName} (found {(pilot.Hovered ? pilot.Hovered.displayName : "nothing")})");
            leftHeld = true; yield return Real(0.1f);
            leftHeld = false; yield return Real(0.1f);
        }

        IEnumerator Grab(LeverControl lever)
        {
            yield return Aim(lever.pivot.GetChild(1));
            leftHeld = true; yield return Real(0.1f);
            if (pilot.Held != lever) Check(false, $"grabbed {lever.displayName}");
        }

        IEnumerator DriveLever(LeverControl lever, float want)
        {
            float px = (Mathf.Clamp01(want) - lever.Value) * lever.pixelsForFullThrow * lever.dragDirection;
            nextDelta = new Vector2(0, Mathf.Clamp(px, -25f, 25f));
            yield return null;
        }

        // --------------------------------------------------------------- plumbing

        IEnumerator FreshStart()
        {
            Find();
            FlightDirector.SkipBriefing = true;
            if (hud.MenuOpen && director.Phase == FlightPhase.Briefing) yield return Key(UnityEngine.InputSystem.Key.Enter);
            else
            {
                if (director.Phase != FlightPhase.Report) yield return Key(UnityEngine.InputSystem.Key.Escape);
                yield return Click(director.Phase == FlightPhase.Report ? hud.againButton.transform : hud.restartButton.transform);
            }
            yield return Real(0.8f);
            Find();
            Check(director.Phase == FlightPhase.Preflight, "restart leads to pre-flight");
            Time.timeScale = speed;
        }

        void Find()
        {
            director = FindAnyObjectByType<FlightDirector>(); pilot = FindAnyObjectByType<PilotCamera>();
            hud = FindAnyObjectByType<Hud>(); displays = FindAnyObjectByType<CockpitDisplays>();
        }

        void Report()
        {
            var r = director.Report;
            log.AppendLine($"  report: {r.result} grade {r.grade} score {r.score} pay {r.pay} uptime {r.uptime:0.00} failed {r.failedRequests} budget {director.Service.errorBudget:0} smooth {r.smoothness:0} touchdown {r.touchdownRate:0.0} fixed {r.incidentsFixed}/{r.incidentsTotal} wrong {r.wrongControls} minutes {r.minutes:0.0}");
        }

        void Check(bool ok, string what)
        {
            if (ok) passed++; else failed++;
            log.AppendLine((ok ? "pass  " : "FAIL  ") + what);
        }

        IEnumerator Shot(string label)
        {
            float before = Time.timeScale;
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"{shot++:00}_{label}.png"));
            yield return null; yield return null;
            Time.timeScale = before;
        }

        static IEnumerator Wait(float gameSeconds) { yield return new WaitForSeconds(gameSeconds); }
        static IEnumerator Real(float seconds) { yield return new WaitForSecondsRealtime(seconds); }

        IEnumerator Until(Func<bool> condition, float gameSeconds)
        {
            float end = Time.time + gameSeconds;
            while (!condition() && Time.time < end) yield return null;
        }
    }
}
