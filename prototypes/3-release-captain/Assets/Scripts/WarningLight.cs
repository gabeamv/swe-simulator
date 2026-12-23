using TMPro;
using UnityEngine;

namespace ReleaseCaptain
{
    /// <summary>A lamp or lit legend. Set the state; it fades like a small bulb.</summary>
    public class WarningLight : MonoBehaviour
    {
        public Renderer lens;
        public TMP_Text legend;
        [ColorUsage(false, true)] public Color offColor = new Color(0.03f, 0.03f, 0.03f);
        public Color legendOff = new Color(0.42f, 0.42f, 0.40f);
        public Color legendOn = new Color(0.05f, 0.03f, 0.0f);

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        MaterialPropertyBlock block;
        Color target, shown;
        bool lit, blinking;

        void Awake() { block = new MaterialPropertyBlock(); target = shown = offColor; Apply(); }

        public bool IsLit => lit;

        public void Set(bool on, Color color, bool blink = false)
        {
            lit = on;
            blinking = blink;
            target = on ? color : offColor;
        }

        void Update()
        {
            Color goal = lit && blinking && Mathf.Repeat(Time.time, 0.7f) > 0.42f ? offColor : target;
            shown = Color.Lerp(shown, goal, 1f - Mathf.Exp(-Time.deltaTime * 18f));
            Apply();
        }

        void Apply()
        {
            lens.GetPropertyBlock(block);
            block.SetColor(EmissionId, shown);
            lens.SetPropertyBlock(block);
            if (legend) legend.color = shown.maxColorComponent > 0.35f ? legendOn : legendOff;
        }
    }
}
