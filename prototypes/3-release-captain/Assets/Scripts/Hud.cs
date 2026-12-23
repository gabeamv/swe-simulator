using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ReleaseCaptain
{
    /// <summary>The flat screen overlay: job strip, message card, crosshair, menus and report.</summary>
    public class Hud : MonoBehaviour
    {
        public FlightDirector director;
        public PilotCamera pilot;

        [Header("In flight")]
        public GameObject flightLayer;
        public TMP_Text jobText, objectiveText, hintText;
        public CanvasGroup card;
        public TMP_Text cardTitle, cardBody;
        public Image crosshair;
        public CanvasGroup tooltip;
        public TMP_Text tooltipName, tooltipHelp;

        [Header("Menus")]
        public GameObject briefingPanel, pausePanel, reportPanel;
        public Button startButton, resumeButton, restartButton, quitButton, againButton, reportQuitButton;
        public TMP_Text reportHeading, reportGrade, reportNames, reportValues, reportComment, reportPay;
        public CanvasGroup fade;

        public bool Paused { get; private set; }
        /// <summary>True when the mouse should be a normal pointer.</summary>
        public bool MenuOpen => Paused || briefingPanel.activeSelf || reportPanel.activeSelf;

        float cardTime, fadeTarget, fadeSpeed = 1f, timeScaleBeforePause = 1f, reportAge;
        string queuedTitle, queuedBody;
        float queuedSeconds;

        void Awake()
        {
            startButton.onClick.AddListener(director.BeginPreflight);
            resumeButton.onClick.AddListener(() => SetPaused(false));
            restartButton.onClick.AddListener(DoRestart);
            againButton.onClick.AddListener(DoRestart);
            quitButton.onClick.AddListener(Application.Quit);
            reportQuitButton.onClick.AddListener(Application.Quit);
            card.alpha = 0; tooltip.alpha = 0; fade.alpha = 1f; // fade in from dark
            briefingPanel.SetActive(false); pausePanel.SetActive(false); reportPanel.SetActive(false);
            var module = FindAnyObjectByType<InputSystemUIInputModule>();
            if (module && module.actionsAsset == null) module.AssignDefaultActions();
        }

        void DoRestart()
        {
            if (Paused) SetPaused(false);
            director.Restart();
        }

        public void ShowBriefing() => briefingPanel.SetActive(true);
        public void HideBriefing() => briefingPanel.SetActive(false);

        public void ShowCard(string title, string body, float seconds)
        {
            cardTitle.text = title; cardBody.text = body; cardTime = seconds;
            queuedTitle = null;
        }

        /// <summary>Show this after the current card has been on screen for a while.</summary>
        public void QueueCard(string title, string body, float seconds)
        {
            if (cardTime < 1f) { ShowCard(title, body, seconds); return; }
            queuedTitle = title; queuedBody = body; queuedSeconds = seconds;
            cardTime = Mathf.Min(cardTime, 5f);
        }

        public void FadeOut(float seconds) { fadeTarget = 1f; fadeSpeed = 1f / seconds; }

        public void SetPaused(bool value)
        {
            if (value == Paused || briefingPanel.activeSelf || reportPanel.activeSelf) return;
            Paused = value;
            pausePanel.SetActive(value);
            if (value) timeScaleBeforePause = Time.timeScale;
            Time.timeScale = value ? 0f : timeScaleBeforePause;
            AudioListener.pause = value;
        }

        void Update()
        {
            var keys = Keyboard.current;
            if (keys != null)
            {
                if (keys.escapeKey.wasPressedThisFrame) SetPaused(!Paused);
                if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)
                {
                    if (briefingPanel.activeSelf) director.BeginPreflight();
                    else if (reportPanel.activeSelf && reportAge > 1f) { DoRestart(); return; }
                }
            }
            if (reportPanel.activeSelf) reportAge += Time.unscaledDeltaTime;

            float dt = Time.deltaTime;
            cardTime -= dt;
            if (cardTime <= 0f && queuedTitle != null) ShowCard(queuedTitle, queuedBody, queuedSeconds);
            card.alpha = Mathf.MoveTowards(card.alpha, cardTime > 0f ? 1f : 0f, dt * 4f);
            fade.alpha = Mathf.MoveTowards(fade.alpha, fadeTarget, Time.unscaledDeltaTime * fadeSpeed);

            flightLayer.SetActive(!MenuOpen);
            UpdateTooltip();
            UpdateStrip();
        }

        void UpdateTooltip()
        {
            var c = pilot.Hovered;
            tooltip.alpha = Mathf.MoveTowards(tooltip.alpha, c != null ? 1f : 0f, Time.unscaledDeltaTime * 8f);
            crosshair.color = c != null ? new Color(1f, 0.78f, 0.42f, 1f) : new Color(1f, 1f, 1f, 0.55f);
            crosshair.rectTransform.localScale = Vector3.one * (pilot.Held != null ? 0.8f : c != null ? 1.5f : 1f);
            if (c == null) return;
            tooltipName.text = string.IsNullOrEmpty(c.Readout) ? c.displayName : $"{c.displayName}   <color=#FFC46B>{c.Readout}</color>";
            var s = director.Service;
            // While holding a lever, show the numbers it affects so eyes can stay on it.
            tooltipHelp.text = pilot.Held == director.rolloutLever && director.InFlight
                ? $"Live {s.rollout:0}%   Rate {s.changeRate:+0.0;-0.0;0.0}   Errors {s.errorRate:0.0}%"
                : pilot.Held == director.retireLever ? $"Old version {s.oldVersion:0}%   Rate {s.changeRate:+0.0;-0.0;0.0}" : c.help;
        }

        void UpdateStrip()
        {
            int secs = (int)director.FlightTime;
            jobText.text = $"Release 4.2, checkout service    {secs / 60}:{secs % 60:00}";
            objectiveText.text = director.Phase switch
            {
                FlightPhase.Preflight => director.ItemsUnfinished == 0 ? "Ease the ROLLOUT lever forward" : $"Pre-flight checklist: {5 - director.ItemsUnfinished} of 5",
                FlightPhase.Takeoff => "Climb to 100% of users",
                FlightPhase.Cruise => director.Current != null && director.CautionActive ? "Find the cause and fix it" : "Cruise: watch the dials",
                FlightPhase.Hold => "Hold steady at 100%",
                FlightPhase.Landing => "Retire the old version gently",
                FlightPhase.Rollout => "Stable release",
                FlightPhase.RollingBack => "Rolling back",
                _ => "",
            };
        }

        public void ShowReport(FlightReport r)
        {
            reportAge = 0f;
            fadeTarget = 0f; fadeSpeed = 1.5f;
            cardTime = 0f; card.alpha = 0f;
            reportHeading.text = r.result switch
            {
                FlightResult.Landed => "Stable release",
                FlightResult.RolledBack => "Rolled back safely",
                _ => "Release pulled",
            };
            reportGrade.text = r.grade;
            reportGrade.color = r.score >= 78 ? new Color(0.56f, 0.89f, 0.66f) : r.score >= 42 ? new Color(1f, 0.77f, 0.42f) : new Color(1f, 0.5f, 0.42f);
            reportNames.text = "Uptime\nFailed requests\nIncidents handled\nWrong controls used\nSmoothness\nTouchdown\nChecklist\nFlight time";
            string touchdown = r.result != FlightResult.Landed ? "none"
                : r.touchdownRate <= director.smoothTouchdown ? "smooth" : r.touchdownRate <= director.hardTouchdown ? "firm" : "hard";
            string list = r.skipped > 0 ? $"{r.skipped} skipped" : r.outOfOrder > 0 ? $"{r.outOfOrder} out of order" : "complete";
            reportValues.text = $"{r.uptime:0.00}%\n{r.failedRequests:#,0}\n{r.incidentsFixed} of {r.incidentsTotal}\n{r.wrongControls}\n{r.smoothness:0}%\n{touchdown}\n{list}\n{(int)r.minutes}:{(int)(r.minutes * 60) % 60:00}";
            reportComment.text = r.comment;
            reportPay.text = $"Pay  <color=#FFC46B>${r.pay:#,0}</color>";
            reportPanel.SetActive(true);
        }
    }
}
