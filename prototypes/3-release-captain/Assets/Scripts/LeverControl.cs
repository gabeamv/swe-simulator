using System;
using UnityEngine;

namespace ReleaseCaptain
{
    /// <summary>A lever dragged with the mouse. Value runs from 0 to 1.</summary>
    public class LeverControl : CockpitControl
    {
        public Transform pivot;
        public float angleAtZero = -32f;
        public float angleAtOne = 32f;
        [Tooltip("Mouse travel for the full throw. Bigger = finer control.")]
        public float pixelsForFullThrow = 620f;
        [Tooltip("+1: push forward to increase. -1: pull back to increase.")]
        public float dragDirection = 1f;
        public string readoutFormat = "{0:0}%";
        public float readoutScale = 100f;
        public float readoutOffset;

        public float Value { get; private set; }
        public bool Held { get; private set; }
        public bool Locked { get; set; }

        /// <summary>The player grabbed the lever while it was locked.</summary>
        public event Action LockedGrab;
        public event Action Grabbed;
        public event Action Released;

        public override bool IsDraggable => true;
        public override string Readout => string.Format(readoutFormat, readoutOffset + Value * readoutScale);

        float shownValue, springTarget = -1f;
        int lastNotch;

        public override void Press()
        {
            if (Locked) { SoundBoard.Play(SoundId.Refuse, transform.position); LockedGrab?.Invoke(); return; }
            Held = true;
            springTarget = -1f;
            SoundBoard.Play(SoundId.LeverGrab, transform.position);
            Grabbed?.Invoke();
        }

        public override void Drag(float mousePixels)
        {
            if (Held) SetValue(Value + mousePixels * dragDirection / pixelsForFullThrow);
        }

        public override void Release()
        {
            if (!Held) return;
            Held = false;
            Released?.Invoke();
        }

        /// <summary>Small steps from the keyboard or scroll wheel.</summary>
        public void Nudge(float delta) { if (!Locked) { springTarget = -1f; SetValue(Value + delta); } }

        /// <summary>After scrolling, wait a moment and then act as if the player let go.</summary>
        public void ReleaseAfterNudge() { CancelInvoke(nameof(FireReleased)); Invoke(nameof(FireReleased), 0.7f); }
        void FireReleased() => Released?.Invoke();

        /// <summary>Game code moves the lever (for example, back to standby).</summary>
        public void SpringTo(float value) => springTarget = value;

        void SetValue(float v)
        {
            Value = Mathf.Clamp01(v);
            int notch = Mathf.RoundToInt(Value * 20f);
            if (notch == lastNotch) return;
            lastNotch = notch;
            SoundBoard.Play(notch == 0 || notch == 20 ? SoundId.LeverStop : SoundId.LeverTick, transform.position);
        }

        protected override void Update()
        {
            base.Update();
            if (springTarget >= 0f)
            {
                Value = Mathf.MoveTowards(Value, springTarget, Time.deltaTime * 1.2f);
                if (Mathf.Approximately(Value, springTarget)) springTarget = -1f;
            }
            shownValue = Mathf.Lerp(shownValue, Value, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 22f));
            pivot.localRotation = Quaternion.Euler(Mathf.Lerp(angleAtZero, angleAtOne, shownValue), 0, 0);
        }
    }
}
