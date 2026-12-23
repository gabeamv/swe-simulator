using UnityEngine;

namespace ReleaseCaptain
{
    /// <summary>
    /// Anything in the cockpit the player can point at and use.
    /// PilotCamera finds these with a raycast and calls Press / Drag / Release.
    /// </summary>
    public abstract class CockpitControl : MonoBehaviour
    {
        public string displayName = "Control";
        [TextArea] public string help = "";
        [Tooltip("These renderers glow softly while the player looks at the control.")]
        public Renderer[] highlightRenderers;
        public Color highlightColor = new Color(0.32f, 0.22f, 0.08f);

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock block;
        float glow;
        bool hovered;

        /// <summary>Short live value shown beside the crosshair, for example "35%".</summary>
        public virtual string Readout => "";
        /// <summary>True for controls that follow the mouse while the button is held.</summary>
        public virtual bool IsDraggable => false;

        public void SetHovered(bool value) => hovered = value;

        public virtual void Press() { }
        public virtual void Drag(float mousePixels) { }
        public virtual void Release() { }

        protected virtual void Update()
        {
            float target = hovered ? 1f : 0f;
            if (Mathf.Approximately(glow, target)) return;
            glow = Mathf.MoveTowards(glow, target, Time.unscaledDeltaTime * 8f);
            block ??= new MaterialPropertyBlock();
            foreach (var r in highlightRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor(EmissionId, highlightColor * glow);
                r.SetPropertyBlock(block);
            }
        }
    }
}
