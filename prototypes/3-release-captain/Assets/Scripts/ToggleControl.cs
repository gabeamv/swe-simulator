using System;
using UnityEngine;

namespace ReleaseCaptain
{
    /// <summary>
    /// A two-position control: a flip switch, a rotary selector or a hinged safety cover.
    /// They are the same thing with a different axis and pair of angles.
    /// </summary>
    public class ToggleControl : CockpitControl
    {
        public Transform pivot;
        public Vector3 axis = Vector3.right;
        public float offAngle = -24f;
        public float onAngle = 24f;
        public string offText = "OFF";
        public string onText = "ON";
        public SoundId sound = SoundId.Switch;

        public bool IsOn { get; private set; }
        public event Action<ToggleControl> Toggled;
        public override string Readout => IsOn ? onText : offText;

        float angle, angularVelocity;

        void Awake() => angle = offAngle;

        public override void Press()
        {
            IsOn = !IsOn;
            SoundBoard.Play(sound, transform.position);
            Toggled?.Invoke(this);
        }

        /// <summary>Move the switch from game code, without telling listeners.</summary>
        public void SnapBack(bool on)
        {
            if (IsOn == on) return;
            IsOn = on;
            SoundBoard.Play(sound, transform.position, 0.6f);
        }

        protected override void Update()
        {
            base.Update();
            // A stiff spring gives the snap and tiny overshoot of a real switch.
            float dt = Mathf.Min(Time.deltaTime, 0.02f);
            float target = IsOn ? onAngle : offAngle;
            angularVelocity += ((target - angle) * 1400f - angularVelocity * 46f) * dt;
            angle += angularVelocity * dt;
            pivot.localRotation = Quaternion.AngleAxis(angle, axis);
        }
    }
}
