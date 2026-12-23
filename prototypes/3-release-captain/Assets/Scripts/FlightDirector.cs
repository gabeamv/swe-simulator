using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ReleaseCaptain
{
    public enum FlightPhase { Briefing, Preflight, Takeoff, Cruise, Hold, Landing, Rollout, RollingBack, Report }
    public enum FlightResult { Landed, RolledBack, Outage }
    public enum ItemState { Off, Running, Done }

    /// <summary>One line of the pre-flight checklist.</summary>
    [Serializable]
    public class ChecklistItem
    {
        public string title;
        [TextArea] public string explanation;
        [TextArea] public string ifSkipped;
        public float runSeconds = 2f;
        [NonSerialized] public ItemState state;
        [NonSerialized] public float timeLeft;
        [NonSerialized] public bool outOfOrder;
    }

    /// <summary>Everything the report screen needs.</summary>
    public class FlightReport
    {
        public FlightResult result;
        public string grade;
        public int score, pay, skipped, outOfOrder, wrongControls, incidentsFixed, incidentsTotal;
        public float uptime, smoothness, touchdownRate, minutes;
        public long failedRequests;
        public string comment;
    }

    /// <summary>
    /// Runs one release from checklist to report. It listens to the cockpit controls,
    /// feeds the ServiceModel, and tells the HUD what to say. Start reading here.
    /// </summary>
    public class FlightDirector : MonoBehaviour
    {
        // Indexes into the checklist, in the correct order.
        public const int Tests = 0, Backup = 1, Flags = 2, Monitoring = 3, OnCall = 4;

        [Header("Service numbers")]
        public ServiceModel service = new ServiceModel();

        [Header("Checklist")]
        public ChecklistItem[] checklist;

        [Header("Flight tuning")]
        [Tooltip("How eagerly the rollout chases the lever. Higher = twitchier.")]
        public float climbResponse = 0.36f;
        public float maxClimbRate = 9f;
        public float cruiseAltitude = 420f;
        public float firstIncidentDelay = 7f;
        public float gapBetweenIncidents = 8f;
        public float fixSeconds = 2.5f;
        public float holdSeconds = 10f;
        [Tooltip("Old servers retired per second with the lever all the way back.")]
        public float maxRetireRate = 6.5f;
        public float smoothTouchdown = 1.7f, hardTouchdown = 3.1f;
        public int basePay = 1200;

        [Header("Cockpit controls")]
        public ToggleControl[] checklistSwitches;
        public WarningLight[] checklistLamps;
        public LeverControl rolloutLever, retireLever, serversLever;
        public ButtonControl restartButton, cautionButton, rollbackHandle;
        public ToggleControl replicaSwitch, configKnob, rollbackCover;
        public WarningLight restartLamp, replicaLamp, configLamp, serversLamp;

        [Header("Other parts")]
        public Hud hud;

        // Set by the automatic tester; null in normal play.
        public static List<IncidentKind> ForcedIncidents;
        public static bool SkipBriefing;

        public FlightPhase Phase { get; private set; } = FlightPhase.Briefing;
        public Incident Current { get; private set; }
        public FlightReport Report { get; private set; }
        public float FlightTime { get; private set; }
        public float HoldLeft { get; private set; }
        public float GroundSpeed { get; private set; }      // metres per second, for the scenery
        public float AirportZ { get; private set; } = -140f; // where the runway starts, relative to us
        public float AltitudeMeters { get; private set; }
        public float BumpImpulse { get; private set; }      // one-frame kick for the camera
        public bool CautionActive { get; private set; }
        public int IncidentsTotal => queue.Count;
        public int IncidentsFixed { get; private set; }
        public int WrongControls => wrongControls;
        public bool MonitoringOn => checklist[Monitoring].state == ItemState.Done;
        public bool InDescentBand => service.changeRate <= -BandLow && service.changeRate >= -BandHigh;
        public float BandLow => service.oldVersion > 18f ? 2f : 0.4f;
        public float BandHigh => service.oldVersion > 18f ? 3.6f : 1.7f;
        public ServiceModel Service => service;

        const float GlideMetersPerPercent = 45f;
        const float TouchdownPoint = 380f;

        List<IncidentKind> queue = new List<IncidentKind>();
        int nextIncident;
        float incidentTimer, phaseTime, sink, bandTime, landingTime, roughness, airTime, touchdownRate;
        float budgetWarnLevel = 50f;
        int wrongControls;
        bool skipWarned, cautionSilenced, tooFastTold;
        FlightResult pendingResult;

        // ------------------------------------------------------------------ setup

        void Start()
        {
            for (int i = 0; i < checklistSwitches.Length; i++)
            {
                int index = i;
                checklistSwitches[i].Toggled += s => OnChecklistSwitch(index, s);
            }
            rolloutLever.LockedGrab += OnRolloutLocked;
            retireLever.LockedGrab += () => hud.ShowCard("Not yet",
                "The old version is your safety net. It stays up until 100% has held steady.", 5f);
            restartButton.Pressed += _ => UseFix(IncidentKind.MemoryLeak);
            replicaSwitch.Toggled += s => { if (s.IsOn) UseFix(IncidentKind.DatabaseOverload); };
            configKnob.Toggled += s => { if (s.IsOn) UseFix(IncidentKind.BadConfig); };
            serversLever.Released += OnServersReleased;
            rollbackHandle.Pressed += _ => OnRollback();
            cautionButton.Pressed += _ => cautionSilenced = true;

            rolloutLever.Locked = true;
            retireLever.Locked = true;
            if (SkipBriefing) BeginPreflight(); else hud.ShowBriefing();
        }

        public void BeginPreflight()
        {
            if (Phase != FlightPhase.Briefing) return;
            Phase = FlightPhase.Preflight;
            hud.HideBriefing();
            SoundBoard.Play2D(SoundId.Chime);
            hud.ShowCard("Pre-flight", "Look up. Flip the five switches from left to right. The clipboard on your left has the list.", 9f);
        }

        public void Restart()
        {
            SkipBriefing = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        // -------------------------------------------------------------- pre-flight

        public int NextItem => Array.FindIndex(checklist, i => i.state == ItemState.Off);
        public int ItemsUnfinished
        {
            get { int n = 0; foreach (var i in checklist) if (i.state != ItemState.Done) n++; return n; }
        }

        void OnChecklistSwitch(int index, ToggleControl s)
        {
            var item = checklist[index];
            // Once we are moving, only monitoring can still be switched on.
            bool allowed = Phase == FlightPhase.Preflight || (index == Monitoring && InFlight);
            if (!s.IsOn || !allowed || item.state != ItemState.Off)
            {
                s.SnapBack(item.state != ItemState.Off);
                SoundBoard.Play(SoundId.Refuse, s.transform.position);
                if (InFlight && item.state == ItemState.Off)
                    hud.ShowCard("Too late for that", item.ifSkipped, 6f);
                return;
            }
            item.outOfOrder = Phase == FlightPhase.Preflight && index != NextItem;
            item.state = ItemState.Running;
            item.timeLeft = item.runSeconds;
            hud.ShowCard(item.title + (item.outOfOrder ? "  (out of order)" : ""), item.explanation, 9f);
        }

        void UpdateChecklist(float dt)
        {
            for (int i = 0; i < checklist.Length; i++)
            {
                var item = checklist[i];
                if (item.state == ItemState.Running)
                {
                    item.timeLeft -= dt;
                    if (item.timeLeft <= 0f)
                    {
                        item.state = ItemState.Done;
                        SoundBoard.Play(SoundId.Confirm, checklistSwitches[i].transform.position);
                        if (Phase == FlightPhase.Preflight && ItemsUnfinished == 0)
                        {
                            SoundBoard.Play2D(SoundId.Chime);
                            hud.QueueCard("Checklist complete",
                                "Look down at the big white ROLLOUT lever. Hold the mouse on it and ease it forward to send the first users to the new version.", 9f);
                        }
                    }
                }
                Color amber = new Color(2.6f, 1.2f, 0.15f), green = new Color(0.25f, 2.2f, 0.6f);
                bool isNext = Phase == FlightPhase.Preflight && i == NextItem;
                if (item.state == ItemState.Done) checklistLamps[i].Set(true, green);
                else if (item.state == ItemState.Running) checklistLamps[i].Set(true, amber, true);
                else checklistLamps[i].Set(isNext, new Color(0.9f, 0.9f, 0.85f), true);
            }
        }

        void OnRolloutLocked()
        {
            if (Phase != FlightPhase.Preflight) return;
            if (!skipWarned && ItemsUnfinished > 0)
            {
                skipWarned = true;
                hud.ShowCard("Checklist not finished",
                    $"{ItemsUnfinished} of 5 items are not done. Grab the lever again to take off anyway. Skipped steps come back to bite.", 8f);
                rolloutLever.Locked = false;
            }
        }

        // ------------------------------------------------------------------ flight

        public bool InFlight => Phase >= FlightPhase.Takeoff && Phase <= FlightPhase.Landing;

        void Update()
        {
            float dt = Time.deltaTime;
            BumpImpulse = 0f;
            if (Phase == FlightPhase.Briefing || Phase == FlightPhase.Report) return;
            phaseTime += dt;
            UpdateChecklist(dt);

            switch (Phase)
            {
                case FlightPhase.Preflight: UpdatePreflight(); break;
                case FlightPhase.Takeoff: UpdateRollout(dt); UpdateTakeoff(); break;
                case FlightPhase.Cruise: UpdateRollout(dt); UpdateIncidents(dt); UpdateCruise(dt); break;
                case FlightPhase.Hold: UpdateRollout(dt); UpdateHold(dt); break;
                case FlightPhase.Landing: UpdateRollout(dt); UpdateLanding(dt); break;
                case FlightPhase.Rollout: UpdateLandingRoll(dt); break;
                case FlightPhase.RollingBack: UpdateRollingBack(dt); break;
            }
            if (Phase == FlightPhase.Report) return;

            service.Step(dt, Current);
            UpdateScenery(dt);
            UpdateCaution();
            UpdateFixLamps();

            if (InFlight)
            {
                FlightTime += dt;
                airTime += dt;
                roughness += service.Turbulence * dt;
                if (service.errorBudget < budgetWarnLevel)
                {
                    hud.ShowCard(budgetWarnLevel > 30f ? "Error budget at half" : "Error budget nearly gone",
                        "The error budget is how much failure customers will put up with. At zero, the release is pulled for you.", 6f);
                    budgetWarnLevel = budgetWarnLevel > 30f ? 20f : -1f;
                }
                if (service.errorBudget <= 0f) BeginRollback(FlightResult.Outage);
            }
        }

        void UpdatePreflight()
        {
            if (ItemsUnfinished == 0) rolloutLever.Locked = false;
            if (rolloutLever.Value > 0.005f) BeginTakeoff();
        }

        void BeginTakeoff()
        {
            Phase = FlightPhase.Takeoff;
            phaseTime = 0f;
            bool testsSkipped = checklist[Tests].state != ItemState.Done;
            if (testsSkipped) service.baseErrors = 0.95f;
            if (checklist[Flags].state != ItemState.Done) service.configPenalty = 1.7f;
            queue = ForcedIncidents ?? ServiceModel.PickIncidents(testsSkipped);
            SoundBoard.Play2D(SoundId.Confirm);
            hud.ShowCard("Rolling: 1% of users",
                "This is a gradual rollout. A small slice of real users tries the new version first. Keep the CHANGE RATE needle in the green as you climb.", 9f);
        }

        /// <summary>The live rollout follows the lever, with some lag.</summary>
        void UpdateRollout(float dt)
        {
            var s = service;
            float target = Mathf.Max(1f, rolloutLever.Value * 100f);
            float rate = Mathf.Clamp((target - s.rollout) * climbResponse, -maxClimbRate, maxClimbRate);
            if (Phase != FlightPhase.Landing) s.changeRate = Mathf.MoveTowards(s.changeRate, rate, dt * 7f);
            float step = Phase == FlightPhase.Landing ? rate : s.changeRate;
            s.rollout = Mathf.Clamp(s.rollout + step * dt, 0f, 100f);
            if (target > 99.5f && s.rollout > 99.3f) s.rollout = Mathf.MoveTowards(s.rollout, 100f, dt);

            if (!tooFastTold && s.changeRate > s.safeClimbRate + 1.6f)
            {
                tooFastTold = true;
                hud.ShowCard("Too fast", "New servers start cold and need time to warm up. Ease back until the CHANGE RATE needle is in the green.", 6f);
            }
        }

        void UpdateTakeoff()
        {
            if (service.rollout < 99.5f) return;
            Phase = FlightPhase.Cruise;
            phaseTime = 0f;
            incidentTimer = firstIncidentDelay;
            SoundBoard.Play2D(SoundId.Chime);
            hud.ShowCard("Cruise: 100% of users",
                "Everyone is on the new version. Watch the dials for trouble. The clipboard now shows which control fixes what.", 8f);
        }

        // --------------------------------------------------------------- incidents

        void UpdateCruise(float dt)
        {
            if (Current != null) return;
            incidentTimer -= dt;
            if (incidentTimer > 0f) return;
            if (nextIncident < queue.Count)
            {
                Current = new Incident { kind = queue[nextIncident++] };
                cautionSilenced = false;
                return;
            }
            Phase = FlightPhase.Hold;
            phaseTime = 0f;
            HoldLeft = holdSeconds;
            retireLever.Locked = true;
            SoundBoard.Play2D(SoundId.Chime);
            hud.ShowCard("Runway in sight", "Hold steady at 100% for a moment. The old version is still running behind you as a safety net.", 8f);
        }

        void UpdateIncidents(float dt)
        {
            var i = Current;
            if (i == null) return;
            float grow = i.kind == IncidentKind.BadConfig ? 0.35f : i.kind == IncidentKind.MemoryLeak ? 1.1f : 0.7f;
            switch (i.state)
            {
                case IncidentState.Growing:
                    i.severity = Mathf.MoveTowards(i.severity, 1f, dt / (service.incidentGrowTime * grow));
                    break;
                case IncidentState.Fixing:
                    i.fixTimeLeft -= dt;
                    if (i.fixTimeLeft <= 0f)
                    {
                        i.state = IncidentState.Recovering;
                        SoundBoard.Play2D(SoundId.Confirm);
                        var (title, text) = Lesson(i.kind);
                        hud.ShowCard(title, text, 9f);
                    }
                    break;
                case IncidentState.Recovering:
                    i.severity = Mathf.MoveTowards(i.severity, 0f, dt / 3.5f);
                    if (i.severity <= 0f)
                    {
                        i.state = IncidentState.Resolved;
                        IncidentsFixed++;
                        ReturnControl(i.kind);
                        Current = null;
                        incidentTimer = gapBetweenIncidents;
                    }
                    break;
            }
        }

        static (string, string) Lesson(IncidentKind kind) => kind switch
        {
            IncidentKind.MemoryLeak => ("Fixed: memory leak",
                "The new code kept data it no longer needed until servers ran out of room. Restarting them a few at a time clears it while you find the bug."),
            IncidentKind.DatabaseOverload => ("Fixed: database overload",
                "Too many slow questions for one database. Read replicas are live copies that share the reading work."),
            IncidentKind.BadConfig => ("Fixed: bad config",
                "Errors with every other dial normal usually means a wrong setting, not overload. Going back to the last good settings fixed it."),
            _ => ("Fixed: traffic spike",
                "A crowd turned up at once. More servers share the load. The dials for database and speed were only symptoms."),
        };

        /// <summary>The player used one of the four fix controls.</summary>
        public void UseFix(IncidentKind kind)
        {
            if (Phase == FlightPhase.RollingBack || Phase == FlightPhase.Rollout) { ReturnControl(kind); return; }
            var i = Current;
            if (i != null && i.kind == kind)
            {
                if (i.state != IncidentState.Growing) return;
                i.state = IncidentState.Fixing;
                bool nobodyOnCall = checklist[OnCall].state != ItemState.Done;
                bool noBackup = kind == IncidentKind.DatabaseOverload && checklist[Backup].state != ItemState.Done;
                i.fixTimeLeft = fixSeconds * (nobodyOnCall ? 3f : 1f) + (noBackup ? 5f : 0f);
                hud.ShowCard("Working on it", nobodyOnCall
                    ? "Nobody was put on call, so this takes longer while someone wakes up."
                    : noBackup ? "There is no fresh backup to build the copies from, so this takes longer."
                    : "Good call. Give it a few seconds.", 5f);
                return;
            }

            ReturnControl(kind);
            if (!InFlight)
            {
                hud.ShowCard("Not needed on the ground", "Those controls are for problems in the air.", 4f);
                return;
            }
            wrongControls++;
            service.stress += 0.28f;
            SoundBoard.Play2D(SoundId.Refuse);
            hud.ShowCard("That was not the problem", kind switch
            {
                IncidentKind.MemoryLeak => "Memory was fine. Restarting healthy servers only drops some requests.",
                IncidentKind.DatabaseOverload => "The database was coping. Moving reads for no reason causes hiccups.",
                IncidentKind.BadConfig => "The settings were not at fault. Changing them caused a brief wobble.",
                _ => "There was no crowd. Shuffling servers caused a brief wobble.",
            }, 6f);
        }

        void OnServersReleased()
        {
            if (serversLever.Value >= 0.65f) UseFix(IncidentKind.TrafficSpike);
            else if (serversLever.Value > 0.02f)
            {
                if (Current != null && Current.kind == IncidentKind.TrafficSpike && InFlight)
                    hud.ShowCard("Not enough servers", "Keep going. Ten or more should cover this crowd.", 4f);
                else serversLever.SpringTo(0f);
            }
        }

        /// <summary>Put a fix control back to standby.</summary>
        void ReturnControl(IncidentKind kind)
        {
            if (kind == IncidentKind.DatabaseOverload) StartCoroutine(SnapLater(replicaSwitch));
            if (kind == IncidentKind.BadConfig) StartCoroutine(SnapLater(configKnob));
            if (kind == IncidentKind.TrafficSpike) serversLever.SpringTo(0f);
        }

        static System.Collections.IEnumerator SnapLater(ToggleControl t)
        {
            yield return new WaitForSeconds(0.6f);
            t.SnapBack(false);
        }

        void UpdateFixLamps()
        {
            void Lamp(WarningLight lamp, IncidentKind kind)
            {
                bool mine = Current != null && Current.kind == kind;
                bool working = mine && Current.state == IncidentState.Fixing;
                bool good = mine && Current.state == IncidentState.Recovering;
                lamp.Set(working || good, good ? new Color(0.25f, 2.2f, 0.6f) : new Color(2.6f, 1.2f, 0.15f), working);
            }
            Lamp(restartLamp, IncidentKind.MemoryLeak);
            Lamp(replicaLamp, IncidentKind.DatabaseOverload);
            Lamp(configLamp, IncidentKind.BadConfig);
            Lamp(serversLamp, IncidentKind.TrafficSpike);
        }

        void UpdateCaution()
        {
            var s = service;
            bool trouble = s.errorRate > 2f || s.latency > 400f || s.memory > 75f || s.database > 75f || s.traffic > 75f || s.errorBudget < 25f;
            if (!trouble) cautionSilenced = false;
            CautionActive = trouble && MonitoringOn && (InFlight || Phase == FlightPhase.RollingBack);
            SoundBoard.SetAlarm(CautionActive && !cautionSilenced && InFlight);
        }

        // ----------------------------------------------------------------- landing

        void UpdateHold(float dt)
        {
            bool steady = service.rollout > 98.5f;
            HoldLeft -= dt * (steady ? 1f : 0.15f);
            if (HoldLeft > 0f) return;
            HoldLeft = 0f;
            Phase = FlightPhase.Landing;
            phaseTime = 0f;
            sink = 110f / GlideMetersPerPercent; // matches the cruise speed, so there is no jolt
            retireLever.Locked = false;
            SoundBoard.Play2D(SoundId.Chime);
            hud.ShowCard("Begin landing", "Pull the amber OLD VERSION lever back gently. It switches off the old servers, and that brings you down. Keep the needle in the lower green band.", 10f);
        }

        void UpdateLanding(float dt)
        {
            var s = service;
            landingTime += dt;
            bool steady = s.rollout > 97f;
            float wanted = steady ? Mathf.Lerp(0.5f, maxRetireRate, retireLever.Value) : 0.5f;
            wanted += (Mathf.PerlinNoise(Time.time * 0.45f, 1.3f) - 0.5f) * 0.7f * Mathf.Clamp01(s.oldVersion / 20f);
            sink = Mathf.Lerp(sink, Mathf.Max(0.35f, wanted), 1f - Mathf.Exp(-dt * 0.9f));
            s.changeRate = -sink;
            s.oldVersion = Mathf.Max(0f, s.oldVersion - sink * dt);
            if (InDescentBand) bandTime += dt;
            if (sink > 4.2f) s.stress += (sink - 4.2f) * 0.06f * dt;

            if (s.oldVersion <= 0f)
            {
                touchdownRate = sink;
                Phase = FlightPhase.Rollout;
                phaseTime = 0f;
                float hardness = Mathf.InverseLerp(0.4f, 5f, sink);
                BumpImpulse = Mathf.Lerp(0.25f, 1.6f, hardness);
                SoundBoard.Play2D(SoundId.Touchdown, Mathf.Lerp(0.5f, 1f, hardness));
                if (sink > hardTouchdown) s.requestsFailed += 6000;
                hud.ShowCard(sink <= smoothTouchdown ? "Smooth touchdown" : sink <= hardTouchdown ? "Firm touchdown" : "Hard landing",
                    sink <= hardTouchdown ? "The old servers finished their last requests before switching off. Stable release."
                                          : "The old servers were cut off mid-request, and some customers saw errors.", 7f);
            }
        }

        void UpdateLandingRoll(float dt)
        {
            service.changeRate = Mathf.MoveTowards(service.changeRate, 0f, dt * 3f);
            if (phaseTime > 6.5f) Finish(FlightResult.Landed);
        }

        // ---------------------------------------------------------------- rollback

        void OnRollback()
        {
            if (!InFlight)
            {
                hud.ShowCard("Nothing to roll back", "No users are moving between versions right now.", 4f);
                return;
            }
            BeginRollback(FlightResult.RolledBack);
        }

        void BeginRollback(FlightResult result)
        {
            pendingResult = result;
            Phase = FlightPhase.RollingBack;
            phaseTime = 0f;
            rollbackHandle.Latch();
            rolloutLever.Release(); rolloutLever.Locked = true; rolloutLever.SpringTo(0f);
            retireLever.Release(); retireLever.Locked = true;
            SoundBoard.Play2D(SoundId.Rollback);
            if (result == FlightResult.RolledBack)
            {
                bool noBackup = checklist[Backup].state != ItemState.Done;
                hud.ShowCard("Rolling back", noBackup
                    ? "Everyone goes back to the old version. With no backup, some of today's orders are lost."
                    : "Everyone goes back to the old version. It is the safe choice, and good teams use it without shame.", 7f);
            }
            else hud.ShowCard("Error budget spent", "Too many customers saw errors. The safety system has pulled the release for you.", 7f);
        }

        void UpdateRollingBack(float dt)
        {
            var s = service;
            float before = s.rollout;
            s.rollout = Mathf.MoveTowards(s.rollout, 0f, dt * 18f);
            s.changeRate = Mathf.Lerp(s.changeRate, before > 0f ? -6f : 0f, dt * 3f);
            if (Current != null) Current.severity = Mathf.MoveTowards(Current.severity, 0f, dt * 0.3f);
            if (phaseTime > 4.2f) hud.FadeOut(1.8f);
            if (phaseTime > 6.5f) Finish(pendingResult);
        }

        // ----------------------------------------------------------------- scenery

        void UpdateScenery(float dt)
        {
            var s = service;
            float climb = Mathf.Max(0f, (s.rollout - 4f) / 96f);
            AltitudeMeters = cruiseAltitude * climb * (s.oldVersion / 100f);

            if (Phase == FlightPhase.Hold || Phase == FlightPhase.Landing)
            {
                // On approach the runway distance follows the old-version count, so we always arrive on the numbers.
                float z = GlideMetersPerPercent * s.oldVersion + HoldLeft * 110f - TouchdownPoint;
                if (Phase == FlightPhase.Hold && phaseTime < dt * 1.5f) AirportZ = z;
                GroundSpeed = Mathf.Max(0f, (AirportZ - z) / Mathf.Max(dt, 1e-4f));
                AirportZ = z;
                return;
            }
            if (Phase == FlightPhase.RollingBack && phaseTime > 6.1f)
            {
                // The screen is dark now: park back on the runway.
                GroundSpeed = 0f; AirportZ = -140f;
                return;
            }
            float wanted = Phase == FlightPhase.Preflight ? 0f : Phase == FlightPhase.Rollout ? 0f : 110f;
            float accel = Phase == FlightPhase.Rollout ? 11f : 15f;
            GroundSpeed = Mathf.MoveTowards(GroundSpeed, wanted, dt * accel);
            AirportZ -= GroundSpeed * dt;
        }

        // ------------------------------------------------------------------ report

        void Finish(FlightResult result)
        {
            var r = new FlightReport
            {
                result = result,
                uptime = service.Uptime,
                failedRequests = (long)service.requestsFailed,
                wrongControls = wrongControls,
                incidentsFixed = IncidentsFixed,
                incidentsTotal = nextIncident,
                touchdownRate = touchdownRate,
                minutes = FlightTime / 60f,
                skipped = ItemsUnfinished,
            };
            foreach (var i in checklist) if (i.outOfOrder) r.outOfOrder++;

            float rough = airTime > 0 ? roughness / airTime : 0f;
            r.smoothness = Mathf.Clamp(100f - rough * 160f, 0f, 100f);
            float offBand = landingTime > 0 ? 1f - bandTime / landingTime : 0f;

            float score = 100f;
            score -= r.skipped * 6f + r.outOfOrder * 2f + wrongControls * 4f;
            score -= (100f - service.errorBudget) * 0.35f;
            score -= (100f - r.smoothness) * 0.12f;
            score -= offBand * 10f;
            if (result == FlightResult.Landed && touchdownRate > smoothTouchdown) score -= touchdownRate > hardTouchdown ? 12f : 4f;
            if (result == FlightResult.RolledBack) score = Mathf.Min(score, 65f) - (checklist[Backup].state != ItemState.Done ? 12f : 0f);
            if (result == FlightResult.RolledBack) score = Mathf.Max(score, 44f); // a safe escape always beats an outage
            if (result == FlightResult.Outage) score = Mathf.Min(score, 25f);
            r.score = Mathf.RoundToInt(Mathf.Clamp(score, 0f, 100f));
            r.grade = r.score >= 90 ? "A" : r.score >= 78 ? "B" : r.score >= 60 ? "C" : r.score >= 42 ? "D" : "F";

            float share = result == FlightResult.Landed ? 1f : result == FlightResult.RolledBack ? 0.45f : 0.1f;
            r.pay = Mathf.RoundToInt(basePay * share * r.score / 100f / 5f) * 5;
            if (result == FlightResult.Landed && touchdownRate <= smoothTouchdown) r.pay += 150;
            r.comment = Comment(r);

            Report = r;
            Phase = FlightPhase.Report;
            SoundBoard.SetAlarm(false);
            SoundBoard.Play2D(result == FlightResult.Outage ? SoundId.Refuse : SoundId.Success);
            hud.ShowReport(r);
        }

        static string Comment(FlightReport r)
        {
            if (r.result == FlightResult.Outage) return "The release was pulled automatically. Climb slower, and fix trouble before it spreads.";
            if (r.result == FlightResult.RolledBack) return "Safe and sound on the old version. Find the cause, then try again tomorrow.";
            if (r.skipped > 0) return "You got it down, but the skipped checks made the trip harder than it needed to be.";
            if (r.wrongControls > 1) return "Check all the dials before you reach for a control. The odd one out is the cause.";
            if (r.touchdownRate > 3.1f) return "Good flying until the last few feet. Ease the lever forward again before the ground.";
            return r.score >= 90 ? "Textbook release. Most customers never noticed, which is the point." : "Solid release. A gentler climb and quicker fixes would earn more.";
        }
    }
}
