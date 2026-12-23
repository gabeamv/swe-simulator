using TMPro;
using UnityEngine;

namespace ReleaseCaptain
{
    /// <summary>Copies the service numbers onto the dials, lights, screens and clipboard.</summary>
    public class CockpitDisplays : MonoBehaviour
    {
        public FlightDirector director;

        [Header("Dials")]
        public GaugeNeedle rolloutDial, oldVersionNeedle, changeDial, errorDial, latencyDial, trafficDial, memoryDial, databaseDial, budgetDial;
        public TMP_Text[] dialReadouts; // same order as the eight dials

        [Header("Warning lights")]
        public WarningLight master, errors, latency, traffic, memory, database, budget;

        [Header("Screens")]
        public TMP_Text guideTitle, guideBody, guideFooter, trendTitle, trendValues, stripReadout;
        public TrendGraph rolloutTrend, errorTrend;

        [Header("Clipboard")]
        public GameObject checklistPage, handbookPage;
        public GameObject[] ticks;

        [Tooltip("With monitoring off, the dials only refresh this often.")]
        public float staleSeconds = 5f;

        float staleTimer, textTimer;
        // The last numbers the instruments received.
        float err, lat, trf, mem, db;

        static readonly Color Amber = new Color(1.25f, 0.56f, 0.05f), Red = new Color(1.45f, 0.13f, 0.06f);

        void Update()
        {
            var s = director.Service;
            bool monitoring = director.MonitoringOn;
            bool grounded = director.Phase <= FlightPhase.Preflight;

            staleTimer -= Time.deltaTime;
            if (monitoring || grounded || staleTimer <= 0f)
            {
                staleTimer = staleSeconds;
                err = s.errorRate; lat = s.latency; trf = s.traffic; mem = s.memory; db = s.database;
            }

            rolloutDial.Target = s.rollout;
            oldVersionNeedle.Target = s.oldVersion;
            changeDial.Target = s.changeRate;
            errorDial.Target = err;
            latencyDial.Target = lat;
            trafficDial.Target = trf;
            memoryDial.Target = mem;
            databaseDial.Target = db;
            budgetDial.Target = s.errorBudget;

            master.Set(director.CautionActive, Amber, true);
            errors.Set(monitoring && err > 2f, Red);
            latency.Set(monitoring && lat > 400f, Amber);
            traffic.Set(monitoring && trf > 75f, Amber);
            memory.Set(monitoring && mem > 75f, Amber);
            database.Set(monitoring && db > 75f, Amber);
            budget.Set(monitoring && s.errorBudget < 25f, Red);

            rolloutTrend.Feed(s.rollout * s.oldVersion / 100f, Time.deltaTime);
            errorTrend.Feed(err, Time.deltaTime);

            for (int i = 0; i < ticks.Length; i++) ticks[i].SetActive(director.checklist[i].state == ItemState.Done);
            bool handbook = director.Phase >= FlightPhase.Takeoff;
            if (handbookPage.activeSelf != handbook) { handbookPage.SetActive(handbook); checklistPage.SetActive(!handbook); }

            textTimer -= Time.unscaledDeltaTime;
            if (textTimer > 0f) return;
            textTimer = 0.15f;
            WriteText(s, monitoring);
        }

        void WriteText(ServiceModel s, bool monitoring)
        {
            dialReadouts[0].text = $"{s.rollout:0}";
            dialReadouts[1].text = $"{s.changeRate:+0.0;-0.0;0.0}";
            dialReadouts[2].text = $"{err:0.0}";
            dialReadouts[3].text = $"{lat:0}";
            dialReadouts[4].text = $"{trf:0}";
            dialReadouts[5].text = $"{mem:0}";
            dialReadouts[6].text = $"{db:0}";
            dialReadouts[7].text = $"{s.errorBudget:0}";
            stripReadout.text = $"UPTIME {s.Uptime:0.00}%";
            trendValues.text = $"<color=#FFC46B>ALTITUDE</color> {director.AltitudeMeters * 3.28f:0} ft\n<color=#FF7A66>ERRORS</color> {err:0.0}%";

            var (title, body) = Guide(s);
            guideTitle.text = title;
            guideBody.text = body;
            guideFooter.text = monitoring || director.Phase <= FlightPhase.Preflight
                ? $"FAILED REQUESTS  {s.requestsFailed:#,0}"
                : "<color=#FF8A6A>MONITORING OFF: DIALS ARE LATE</color>";
        }

        (string, string) Guide(ServiceModel s)
        {
            switch (director.Phase)
            {
                case FlightPhase.Briefing:
                case FlightPhase.Preflight:
                    int next = director.NextItem;
                    if (director.ItemsUnfinished == 0) return ("READY FOR TAKE-OFF", "Push the white ROLLOUT lever forward, slowly.");
                    return ("PRE-FLIGHT", next < 0 ? "Waiting for the last item to finish." : $"Next switch, overhead:\n<color=#FFC46B>{next + 1}. {director.checklist[next].title}</color>");
                case FlightPhase.Takeoff:
                    string speed = s.changeRate > s.safeClimbRate + 0.4f ? "<color=#FF8A6A>TOO FAST. Ease back.</color>"
                                 : s.changeRate < 0.8f ? "Room to climb. Push a little more." : "<color=#8FE3A8>Good climb. Hold this.</color>";
                    return ("CLIMB", $"{speed}\nNew version serves {s.rollout:0}% of users.");
                case FlightPhase.Cruise:
                    if (director.Current == null) return ("CRUISE", "All quiet. Keep an eye on the dials.");
                    return director.Current.state switch
                    {
                        IncidentState.Growing => director.CautionActive
                            ? ("TROUBLE", "Which dial is far from normal? Match it to the clipboard on your left.")
                            : ("CRUISE", "All quiet. Keep an eye on the dials."),
                        IncidentState.Fixing => ("FIX IN PROGRESS", "Right control. Give it a moment."),
                        _ => ("RECOVERING", "The dials are settling back to normal."),
                    };
                case FlightPhase.Hold:
                    return s.rollout < 98.5f ? ("HOLD AT 100%", "<color=#FF8A6A>Push ROLLOUT fully forward.</color>")
                                             : ("HOLD AT 100%", $"Keep it steady.\nLanding begins in {director.HoldLeft:0} s.");
                case FlightPhase.Landing:
                    if (s.rollout < 97f) return ("LANDING", "<color=#FF8A6A>Push ROLLOUT back to 100%.</color>");
                    string flare = s.oldVersion < 25f ? "Nearly down. Ease forward to under 1.7." : "Pull OLD VERSION. Aim for 2.0 to 3.6.";
                    string state = director.InDescentBand ? "<color=#8FE3A8>ON TARGET</color>"
                                 : -s.changeRate > director.BandHigh ? "<color=#FF8A6A>TOO FAST</color>" : "<color=#FFC46B>TOO SLOW</color>";
                    return ($"LANDING  {s.oldVersion:0}%", $"{flare}\n{-s.changeRate:0.0} per second  {state}");
                case FlightPhase.Rollout: return ("STABLE RELEASE", "The new version is on its own now. Well flown.");
                case FlightPhase.RollingBack: return ("ROLLING BACK", "Users are returning to the old version.");
                default: return ("PARKED", "Flight complete.");
            }
        }
    }
}
