using UnityEngine;
using UnityEngine.Rendering;

namespace ReleaseCaptain
{
    /// <summary>Soft light from the sky that fills the cockpit shadows, and dims in bad weather.</summary>
    [ExecuteAlways]
    public class CabinAmbience : MonoBehaviour
    {
        public Color everywhere = new Color(0.62f, 0.62f, 0.68f);
        public Color fromAbove = new Color(0.34f, 0.37f, 0.48f);
        public Color fromWindscreen = new Color(0.50f, 0.38f, 0.28f);
        public Light sun;
        public float sunIntensity = 2.6f;

        void OnEnable() => Apply(0f);

        /// <summary>storm: 0 = clear dawn, 1 = inside a dark cloud.</summary>
        public void Apply(float storm)
        {
            float dim = Mathf.Lerp(1f, 0.62f, storm);
            var probe = new SphericalHarmonicsL2();
            probe.AddAmbientLight(everywhere * dim);
            probe.AddDirectionalLight(Vector3.up, fromAbove * dim, 1f);
            probe.AddDirectionalLight(new Vector3(-0.2f, 0.25f, 1f).normalized, fromWindscreen * dim, 1f);
            RenderSettings.ambientMode = AmbientMode.Custom;
            RenderSettings.ambientProbe = probe;
            if (sun) sun.intensity = sunIntensity * Mathf.Lerp(1f, 0.12f, storm);
        }
    }
}
