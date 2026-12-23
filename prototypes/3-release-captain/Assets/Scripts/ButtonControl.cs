using System;
using UnityEngine;

namespace ReleaseCaptain
{
    /// <summary>A push button or pull handle that moves a short way and springs back.</summary>
    public class ButtonControl : CockpitControl
    {
        public Transform cap;
        [Tooltip("How far the cap moves when used, in its parent's space.")]
        public Vector3 travel = new Vector3(0, 0, 0.008f);
        [Tooltip("Stay moved after use (the rollback handle does this).")]
        public bool latches;
        public SoundId sound = SoundId.Button;

        public event Action<ButtonControl> Pressed;
        public bool Latched { get; private set; }

        Vector3 rest;
        bool held;
        float amount;

        void Awake() => rest = cap.localPosition;

        public override void Press()
        {
            if (Latched) return;
            held = true;
            SoundBoard.Play(sound, transform.position);
            Pressed?.Invoke(this);
        }

        public override void Release() => held = false;

        /// <summary>Called by the game when the press was accepted and the handle should stay out.</summary>
        public void Latch() { if (latches) Latched = true; }

        protected override void Update()
        {
            base.Update();
            amount = Mathf.MoveTowards(amount, held || Latched ? 1f : 0f, Time.deltaTime * (latches ? 5f : 14f));
            cap.localPosition = rest + travel * Mathf.SmoothStep(0, 1, amount);
        }
    }
}
