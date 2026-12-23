using UnityEngine;

namespace ReleaseCaptain
{
    /// <summary>A dial needle with weight: it swings to the new value and settles.</summary>
    public class GaugeNeedle : MonoBehaviour
    {
        public Transform needle;
        public float minValue, maxValue = 100f;
        public float minAngle = 130f, maxAngle = -130f;
        public float stiffness = 38f, damping = 8f;

        public float Target { get; set; }
        public float Shown { get; private set; }
        float velocity;

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.033f);
            float goal = Mathf.InverseLerp(minValue, maxValue, Target);
            velocity += ((goal - Shown) * stiffness - velocity * damping) * dt;
            Shown = Mathf.Clamp(Shown + velocity * dt, -0.02f, 1.02f);
            needle.localRotation = Quaternion.Euler(0, 0, Mathf.LerpUnclamped(minAngle, maxAngle, Shown));
        }
    }
}
