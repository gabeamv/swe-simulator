using TMPro;
using UnityEditor;
using UnityEngine;

namespace ReleaseCaptain.EditorTools
{
    /// <summary>
    /// Builds the cockpit and connects its controls to the FlightDirector.
    /// On every panel, local X is right, Y is up and -Z points at the pilot.
    /// </summary>
    public static class CockpitBuilder
    {
        static Material shell, shellDark, panel, panelEdge, leather, black, metal, white, amber, red, blue, screen, lens, paper, wood, rubber, mug, coffee, face, yellow, carpet, orangeRubber, trim;
        static Material markWhite, markGreen, markAmber, markRed, needleMat, screenGlow, graphAmber, graphRed, ink;
        static readonly Color Label = new Color(0.90f, 0.88f, 0.80f), Dim = new Color(0.60f, 0.61f, 0.58f);

        static FlightDirector director;
        static CockpitDisplays displays;

        public static CockpitDisplays Build(FlightDirector d)
        {
            director = d;
            MakeMaterials();
            var root = Kit.Node(null, "Cockpit").transform;
            displays = root.gameObject.AddComponent<CockpitDisplays>();
            displays.director = d;
            Cabin(root);
            MainPanel(root);
            WarningStrip(root);
            Pedestal(root);
            Overhead(root);
            Clipboard(root);
            Dressing(root);
            Lights(root);
            return displays;
        }

        static void MakeMaterials()
        {
            const int S = 256;
            var grain = new Color[S * S];
            float H(int x, int y) => Kit.TileFbm(((x + S) % S) / (float)S, ((y + S) % S) / (float)S, 32, 3, 4);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    Vector3 n = new Vector3(H(x - 1, y) - H(x + 1, y), H(x, y - 1) - H(x, y + 1), 1.3f).normalized;
                    grain[y * S + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1);
                }
            var normal = Kit.SaveTexture("Grain", S, S, grain, i => { i.textureType = TextureImporterType.NormalMap; i.wrapMode = TextureWrapMode.Repeat; i.anisoLevel = 6; });

            shell = Kit.Lit("Shell", new Color(0.52f, 0.50f, 0.45f), 0.28f, 0, normal, 0.6f);
            shellDark = Kit.Lit("Shell dark", new Color(0.20f, 0.21f, 0.22f), 0.32f, 0, normal, 0.6f);
            trim = Kit.Lit("Window trim", new Color(0.17f, 0.18f, 0.19f), 0.38f);
            panel = Kit.Lit("Panel", new Color(0.235f, 0.275f, 0.30f), 0.36f, 0.05f, normal, 0.35f);
            panelEdge = Kit.Lit("Panel edge", new Color(0.12f, 0.135f, 0.15f), 0.42f, 0.1f, normal, 0.3f);
            leather = Kit.Lit("Leather", new Color(0.055f, 0.053f, 0.055f), 0.36f, 0, normal, 1.3f);
            black = Kit.Lit("Black plastic", new Color(0.035f, 0.036f, 0.04f), 0.5f);
            face = Kit.Lit("Dial face", new Color(0.018f, 0.020f, 0.024f), 0.25f);
            metal = Kit.Lit("Metal", new Color(0.66f, 0.66f, 0.67f), 0.68f, 0.95f);
            white = Kit.Lit("White plastic", new Color(0.80f, 0.78f, 0.72f), 0.55f);
            amber = Kit.Lit("Amber plastic", new Color(0.85f, 0.42f, 0.06f), 0.5f);
            red = Kit.Lit("Red paint", new Color(0.62f, 0.045f, 0.03f), 0.5f);
            blue = Kit.Lit("Blue plastic", new Color(0.12f, 0.30f, 0.55f), 0.5f);
            yellow = Kit.Lit("Yellow paint", new Color(0.85f, 0.62f, 0.06f), 0.4f);
            screen = Kit.Lit("Screen", new Color(0.012f, 0.018f, 0.024f), 0.82f, 0, null, 1, new Color(0.006f, 0.014f, 0.020f));
            lens = Kit.Lit("Lamp lens", new Color(0.05f, 0.05f, 0.05f), 0.6f);
            paper = Kit.Lit("Paper", new Color(0.70f, 0.67f, 0.59f), 0.08f);
            wood = Kit.Lit("Clipboard wood", new Color(0.36f, 0.20f, 0.10f), 0.35f, 0, normal, 0.5f);
            rubber = Kit.Lit("Yellow rubber", new Color(0.95f, 0.66f, 0.05f), 0.55f);
            orangeRubber = Kit.Lit("Orange rubber", new Color(0.90f, 0.30f, 0.04f), 0.5f);
            mug = Kit.Lit("Mug", new Color(0.13f, 0.27f, 0.30f), 0.7f);
            coffee = Kit.Lit("Coffee", new Color(0.05f, 0.025f, 0.012f), 0.85f);
            carpet = Kit.Lit("Carpet", new Color(0.10f, 0.10f, 0.12f), 0.05f, 0, normal, 1.5f);

            markWhite = Kit.Unlit("Mark white", new Color(0.86f, 0.85f, 0.78f));
            markGreen = Kit.Unlit("Mark green", new Color(0.20f, 0.72f, 0.34f));
            markAmber = Kit.Unlit("Mark amber", new Color(0.95f, 0.58f, 0.10f));
            markRed = Kit.Unlit("Mark red", new Color(0.88f, 0.16f, 0.10f));
            needleMat = Kit.Unlit("Needle", new Color(1.15f, 1.10f, 0.98f));
            screenGlow = Kit.Unlit("Screen line", new Color(0.14f, 0.24f, 0.28f));
            graphAmber = Kit.Unlit("Graph amber", new Color(1.5f, 0.95f, 0.35f));
            graphRed = Kit.Unlit("Graph red", new Color(1.5f, 0.50f, 0.36f));
            ink = Kit.Unlit("Green ink", new Color(0.08f, 0.36f, 0.16f));
        }

        // ----------------------------------------------------------------- cabin

        static void Cabin(Transform root)
        {
            var cabin = Kit.Node(root, "Cabin").transform;
            // Window posts in plan view (x, z), left to right around the nose.
            Vector2[] plan = { new Vector2(-1.22f, -0.95f), new Vector2(-1.24f, 0.30f), new Vector2(-0.98f, 1.18f), new Vector2(-0.44f, 1.62f), new Vector2(0.44f, 1.62f), new Vector2(0.98f, 1.18f), new Vector2(1.24f, 0.30f), new Vector2(1.22f, -0.95f) };
            const float sill = 0.98f, head = 1.98f;
            Vector3 Top(Vector2 p) => new Vector3(p.x * 0.86f, head, p.y > 0 ? p.y * 0.86f : p.y);
            for (int i = 0; i < plan.Length - 1; i++)
            {
                Vector2 a = plan[i], b = plan[i + 1];
                Wall(cabin, "Lower wall", a, b, 0, sill, 0.07f, shell);
                Vector3 ta = Top(a), tb = Top(b);
                Wall(cabin, "Header", new Vector2(ta.x, ta.z), new Vector2(tb.x, tb.z), head, head + 0.22f, 0.08f, shell);
                Kit.Shape(cabin, "Sill trim", Kit.TubeMesh("Sill " + i, new[] { new Vector3(a.x, sill, a.y), new Vector3(b.x, sill, b.y) }, 0.034f), trim, Vector3.zero);
                Kit.Shape(cabin, "Header trim", Kit.TubeMesh("Head " + i, new[] { ta, tb }, 0.034f), trim, Vector3.zero);
            }
            for (int i = 0; i < plan.Length; i++)
            {
                Vector3 a = new Vector3(plan[i].x, sill, plan[i].y), b = Top(plan[i]);
                Kit.Shape(cabin, "Window post", Kit.TubeMesh("Post " + i, new[] { a, Vector3.Lerp(a, b, 0.5f) , b }, 0.036f), trim, Vector3.zero);
            }
            Kit.Box(cabin, "Roof", new Vector3(0, 2.22f, 0.2f), new Vector3(2.7f, 0.08f, 3.1f), 0.03f, shell);
            Kit.Box(cabin, "Floor", new Vector3(0, -0.02f, 0.2f), new Vector3(2.7f, 0.04f, 3.1f), 0.01f, carpet);
            Kit.Box(cabin, "Back wall", new Vector3(0, 1.1f, -1.0f), new Vector3(2.6f, 2.3f, 0.08f), 0.02f, shell);
            Kit.Box(cabin, "Door", new Vector3(0, 0.98f, -0.95f), new Vector3(0.8f, 1.9f, 0.05f), 0.03f, shellDark);

            // Glareshield: the padded hood over the instruments.
            Kit.Box(cabin, "Glareshield", new Vector3(0, 1.045f, 1.27f), new Vector3(1.78f, 0.06f, 0.62f), 0.028f, leather, new Vector3(6, 0, 0));
            // Side consoles with arm rests.
            foreach (float s in new[] { -1f, 1f })
            {
                Kit.Box(cabin, "Side console", new Vector3(s * 0.98f, 0.33f, 0.22f), new Vector3(0.40f, 0.66f, 1.35f), 0.03f, shellDark);
                Kit.Box(cabin, "Console top", new Vector3(s * 0.98f, 0.672f, 0.22f), new Vector3(0.42f, 0.03f, 1.37f), 0.014f, panelEdge);
                Kit.Box(cabin, "Arm rest", new Vector3(s * 0.36f, 0.62f, -0.12f), new Vector3(0.09f, 0.06f, 0.42f), 0.028f, leather);
                Kit.Box(cabin, "Arm rest post", new Vector3(s * 0.36f, 0.32f, -0.2f), new Vector3(0.05f, 0.56f, 0.08f), 0.02f, shellDark);
            }
            // The rest of the seat, visible when looking down.
            Kit.Box(cabin, "Seat cushion", new Vector3(0, 0.44f, -0.12f), new Vector3(0.56f, 0.14f, 0.52f), 0.06f, leather);
            Kit.Box(cabin, "Seat base", new Vector3(0, 0.19f, -0.12f), new Vector3(0.40f, 0.36f, 0.40f), 0.03f, shellDark);
            Kit.Box(cabin, "Seat back", new Vector3(0, 0.95f, -0.46f), new Vector3(0.54f, 0.95f, 0.14f), 0.06f, leather, new Vector3(-8, 0, 0));
        }

        static void Wall(Transform parent, string name, Vector2 a, Vector2 b, float y0, float y1, float thick, Material m)
        {
            Vector2 mid = (a + b) / 2, d = b - a;
            Kit.Box(parent, name, new Vector3(mid.x, (y0 + y1) / 2, mid.y), new Vector3(d.magnitude + 0.05f, y1 - y0, thick), 0.02f, m, new Vector3(0, -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, 0));
        }

        static void Screws(Transform p, float hx, float hy, float z = -0.001f)
        {
            foreach (float sx in new[] { -1f, 1f }) foreach (float sy in new[] { -1f, 1f })
                {
                    var s = Kit.Peg(p, "Screw", new Vector3(sx * hx, sy * hy, z), 0.0065f, 0.0035f, metal).transform;
                    Kit.Box(s, "Slot", new Vector3(0, 0, -0.0034f), new Vector3(0.010f, 0.0016f, 0.0008f), 0, black, new Vector3(0, 0, 37 + sx * 50 + sy * 20));
                }
        }

        // ------------------------------------------------------------ main panel

        static void MainPanel(Transform root)
        {
            var p = Kit.Node(root, "Main panel", new Vector3(0, 0.85f, 0.97f), new Vector3(18, 0, 0)).transform;
            Kit.Box(p, "Panel board", new Vector3(0, 0, 0.022f), new Vector3(1.70f, 0.49f, 0.044f), 0.012f, panel);
            Kit.Box(p, "Left wing", new Vector3(-0.60f, -0.02f, -0.002f), new Vector3(0.43f, 0.42f, 0.012f), 0.005f, panelEdge);
            Kit.Box(p, "Right wing", new Vector3(0.60f, -0.02f, -0.002f), new Vector3(0.43f, 0.42f, 0.012f), 0.005f, panelEdge);
            Kit.Box(p, "Dial plate", new Vector3(0, -0.018f, -0.002f), new Vector3(0.75f, 0.445f, 0.012f), 0.005f, panelEdge);
            Screws(p, 0.835f, 0.228f);

            float r = 0.0755f, x0 = -0.273f, dx = 0.182f, y1 = 0.092f, y2 = -0.108f;
            displays.dialReadouts = new TMP_Text[8];
            var d = displays;
            d.rolloutDial = Dial(p, 0, new Vector3(x0, y1), r, "ROLLOUT  %", 0, 100, 25, 5);
            d.oldVersionNeedle = SecondNeedle(d.rolloutDial, r);
            d.changeDial = Dial(p, 1, new Vector3(x0 + dx, y1), r, "CHANGE RATE  %/s", -6, 6, 2, 4,
                (0, 2.6f, markGreen), (2.6f, 4, markAmber), (4, 6, markRed), (-3.6f, -2, markGreen), (-1.7f, -0.4f, markGreen), (-6, -3.6f, markAmber));
            d.errorDial = Dial(p, 2, new Vector3(x0 + dx * 2, y1), r, "ERRORS  %", 0, 10, 2, 4, (0, 1, markGreen), (1, 2, markAmber), (2, 10, markRed));
            d.latencyDial = Dial(p, 3, new Vector3(x0 + dx * 3, y1), r, "LATENCY  ms", 0, 1000, 250, 5, (0, 250, markGreen), (250, 400, markAmber), (400, 1000, markRed));
            d.trafficDial = Dial(p, 4, new Vector3(x0, y2), r, "TRAFFIC  %", 0, 100, 25, 5, (0, 60, markGreen), (60, 75, markAmber), (75, 100, markRed));
            d.memoryDial = Dial(p, 5, new Vector3(x0 + dx, y2), r, "MEMORY  %", 0, 100, 25, 5, (0, 60, markGreen), (60, 75, markAmber), (75, 100, markRed));
            d.databaseDial = Dial(p, 6, new Vector3(x0 + dx * 2, y2), r, "DATABASE  %", 0, 100, 25, 5, (0, 60, markGreen), (60, 75, markAmber), (75, 100, markRed));
            d.budgetDial = Dial(p, 7, new Vector3(x0 + dx * 3, y2), r, "ERROR BUDGET  %", 0, 100, 25, 5, (0, 25, markRed), (25, 50, markAmber), (50, 100, markGreen));
            d.budgetDial.Target = 100;

            // Left screen: what to do now.
            var left = Screen(p, "Guide screen", new Vector3(-0.60f, -0.015f, -0.008f));
            d.guideTitle = Kit.Text(left, "PRE-FLIGHT", new Vector3(0, 0.122f, -0.004f), 0.025f, new Color(0.55f, 0.88f, 1f), 0.34f, TextAlignmentOptions.Left, 0.04f, FontStyles.Bold);
            Kit.Box(left, "Rule", new Vector3(0, 0.099f, -0.0035f), new Vector3(0.34f, 0.0015f, 0.0005f), 0, screenGlow);
            d.guideBody = Kit.Text(left, "", new Vector3(0, -0.003f, -0.004f), 0.0245f, new Color(0.93f, 0.95f, 0.93f), 0.34f, TextAlignmentOptions.TopLeft, 0.18f);
            Kit.Box(left, "Rule", new Vector3(0, -0.108f, -0.0035f), new Vector3(0.34f, 0.0015f, 0.0005f), 0, screenGlow);
            d.guideFooter = Kit.Text(left, "", new Vector3(0, -0.127f, -0.004f), 0.0165f, new Color(0.62f, 0.72f, 0.74f), 0.34f, TextAlignmentOptions.Left, 0.03f);

            // Right screen: history.
            var right = Screen(p, "Trend screen", new Vector3(0.60f, -0.015f, -0.008f));
            d.trendTitle = Kit.Text(right, "LAST MINUTE", new Vector3(0, 0.122f, -0.004f), 0.025f, new Color(0.55f, 0.88f, 1f), 0.34f, TextAlignmentOptions.Left, 0.04f, FontStyles.Bold);
            Kit.Box(right, "Rule", new Vector3(0, 0.099f, -0.0035f), new Vector3(0.34f, 0.0015f, 0.0005f), 0, screenGlow);
            for (int i = 0; i < 5; i++) Kit.Box(right, "Grid", new Vector3(0, -0.060f + i * 0.036f, -0.0033f), new Vector3(0.34f, 0.0009f, 0.0004f), 0, screenGlow);
            d.rolloutTrend = Trend(right, "Altitude line", graphAmber, 105);
            d.errorTrend = Trend(right, "Error line", graphRed, 8);
            d.trendValues = Kit.Text(right, "", new Vector3(0, -0.107f, -0.004f), 0.021f, new Color(0.9f, 0.92f, 0.9f), 0.34f, TextAlignmentOptions.Left, 0.05f);
        }

        static TrendGraph Trend(Transform parent, string name, Material m, float max)
        {
            var go = Kit.Node(parent, name, new Vector3(0, 0.012f, -0.0045f));
            go.AddComponent<MeshFilter>();
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var g = go.AddComponent<TrendGraph>();
            g.size = new Vector2(0.34f, 0.144f); g.maxValue = max; g.samples = 100; g.secondsPerSample = 0.6f;
            return g;
        }

        static Transform Screen(Transform p, string name, Vector3 pos)
        {
            var s = Kit.Node(p, name, pos).transform;
            Kit.Box(s, "Bezel", new Vector3(0, 0, -0.002f), new Vector3(0.40f, 0.325f, 0.016f), 0.007f, black);
            Kit.Box(s, "Glass", new Vector3(0, 0, -0.0095f), new Vector3(0.368f, 0.293f, 0.003f), 0.001f, screen);
            for (int i = 0; i < 5; i++) Kit.Box(s, "Screen key", new Vector3(-0.13f + i * 0.065f, -0.1545f, -0.010f), new Vector3(0.022f, 0.008f, 0.006f), 0.002f, shellDark);
            return Kit.Node(s, "Content", new Vector3(0, 0, -0.009f)).transform;
        }

        static GaugeNeedle Dial(Transform parent, int index, Vector3 pos, float r, string label, float min, float max, float major, int minorPer, params (float from, float to, Material mat)[] zones)
        {
            pos.z = -0.008f;
            var g = Kit.Node(parent, "Dial " + label, pos).transform;
            Kit.Round(g, "Bezel", Vector3.zero, black, default, new Vector2(r + 0.009f, 0), new Vector2(r + 0.009f, 0.009f), new Vector2(r + 0.005f, 0.014f), new Vector2(r, 0.013f), new Vector2(r - 0.004f, 0.003f));
            Kit.Peg(g, "Face", Vector3.zero, r, 0.003f, face);

            const float sweep = 130f;
            float Angle(float v) => Mathf.Lerp(-sweep, sweep, Mathf.InverseLerp(min, max, v));
            var ticks = new Kit.FlatMesh();
            int steps = Mathf.RoundToInt((max - min) / major);
            for (int i = 0; i <= steps * minorPer; i++)
            {
                bool big = i % minorPer == 0;
                Vector2 d = Kit.Dir(Angle(min + i * major / minorPer));
                ticks.Line(d * (r * (big ? 0.80f : 0.86f)), d * (r * 0.93f), big ? 0.0022f : 0.0010f);
                if (big) Kit.Text(g, $"{min + i / minorPer * major:0}", (Vector3)(d * r * 0.645f) + Vector3.back * 0.0046f, 0.0185f, Label, 0.05f, TextAlignmentOptions.Center, 0.02f, FontStyles.Bold);
            }
            Kit.Shape(g, "Ticks", Kit.Save("Ticks " + index, ticks.Build()), markWhite, Vector3.back * 0.0042f, default, false);
            foreach (var z in zones) Kit.Shape(g, "Zone", Kit.ArcMesh(r * 0.935f, r * 0.985f, Angle(z.from), Angle(z.to)), z.mat, Vector3.back * 0.0040f, default, false);

            Kit.Text(parent, label, new Vector3(pos.x, pos.y - r - 0.0185f, -0.0088f), 0.0172f, Label, 0.19f, TextAlignmentOptions.Center, 0.02f, FontStyles.Bold);
            Kit.Box(g, "Readout window", new Vector3(0, -r * 0.60f, -0.0035f), new Vector3(0.052f, 0.026f, 0.002f), 0.0008f, black);
            displays.dialReadouts[index] = Kit.Text(g, "0", new Vector3(0, -r * 0.60f, -0.0052f), 0.0235f, new Color(1f, 0.80f, 0.42f), 0.06f, TextAlignmentOptions.Center, 0.03f, FontStyles.Bold);

            var needle = g.gameObject.AddComponent<GaugeNeedle>();
            needle.minValue = min; needle.maxValue = max; needle.minAngle = sweep; needle.maxAngle = -sweep;
            needle.needle = Needle(g, r * 0.86f, 0.0052f, needleMat, -0.0085f);
            Kit.Peg(g, "Hub", new Vector3(0, 0, -0.006f), 0.0105f, 0.006f, metal);
            return needle;
        }

        static Transform Needle(Transform g, float length, float width, Material m, float z)
        {
            var pivot = Kit.Node(g, "Needle", new Vector3(0, 0, z)).transform;
            var f = new Kit.FlatMesh();
            f.Quad(new Vector2(-width / 2, -length * 0.22f), new Vector2(-width / 2, length * 0.72f), new Vector2(width / 2, length * 0.72f), new Vector2(width / 2, -length * 0.22f));
            f.Quad(new Vector2(-width / 2, length * 0.72f), new Vector2(0, length), new Vector2(0, length), new Vector2(width / 2, length * 0.72f));
            Kit.Shape(pivot, "Blade", Kit.Save($"Needle {length:0.000} {width:0.000}", f.Build()), m, Vector3.zero, default, false);
            return pivot;
        }

        /// <summary>The amber needle on the rollout dial: how much of the old version still runs.</summary>
        static GaugeNeedle SecondNeedle(GaugeNeedle main, float r)
        {
            var go = Kit.Node(main.transform, "Old version needle");
            var n = go.AddComponent<GaugeNeedle>();
            n.minAngle = 130; n.maxAngle = -130;
            n.needle = Needle(go.transform, r * 0.58f, 0.0072f, markAmber, -0.0068f);
            n.Target = 100;
            return n;
        }

        // --------------------------------------------------------- warning strip

        static void WarningStrip(Transform root)
        {
            var p = Kit.Node(root, "Warning strip", new Vector3(0, 1.112f, 0.945f), new Vector3(12, 0, 0)).transform;
            Kit.Box(p, "Strip", new Vector3(0, 0, 0.02f), new Vector3(1.52f, 0.078f, 0.04f), 0.012f, panelEdge);
            Screws(p, 0.74f, 0.0f);
            var d = displays;
            // Master caution is also a button: press it to hush the chime.
            var button = Control<ButtonControl>(p, "Master caution", new Vector3(-0.545f, 0, 0), new Vector3(0.16f, 0.06f, 0.05f));
            var cap = Legend(button.transform, "MASTER\nCAUTION", 0.145f, 0.054f, 0.0170f, out d.master);
            button.cap = cap; button.travel = new Vector3(0, 0, 0.005f);
            button.displayName = "Master caution"; button.help = "Press to hush the warning chime";
            button.highlightRenderers = new Renderer[0];
            director.cautionButton = button;

            string[] names = { "ERRORS", "LATENCY", "TRAFFIC", "MEMORY", "DATABASE", "BUDGET" };
            var lights = new WarningLight[6];
            for (int i = 0; i < 6; i++)
                Legend(Kit.Node(p, "Light " + names[i], new Vector3(-0.375f + i * 0.128f, 0, 0)).transform, names[i], 0.118f, 0.044f, 0.0182f, out lights[i]);
            (d.errors, d.latency, d.traffic, d.memory, d.database, d.budget) = (lights[0], lights[1], lights[2], lights[3], lights[4], lights[5]);

            Kit.Box(p, "Uptime window", new Vector3(0.545f, 0, -0.001f), new Vector3(0.26f, 0.046f, 0.006f), 0.002f, black);
            d.stripReadout = Kit.Text(p, "UPTIME 100.00%", new Vector3(0.545f, 0, -0.006f), 0.0235f, new Color(1f, 0.80f, 0.42f), 0.26f, TextAlignmentOptions.Center, 0.04f, FontStyles.Bold);
        }

        static Transform Legend(Transform parent, string text, float w, float h, float em, out WarningLight light)
        {
            var body = Kit.Box(parent, "Lens", new Vector3(0, 0, -0.004f), new Vector3(w, h, 0.012f), 0.003f, lens);
            light = body.AddComponent<WarningLight>();
            light.lens = body.GetComponent<Renderer>();
            light.legend = Kit.Text(body.transform, text, new Vector3(0, 0, -0.0068f), em, Dim, w, TextAlignmentOptions.Center, h, FontStyles.Bold);
            light.legend.lineSpacing = -18;
            return body.transform;
        }

        // ------------------------------------------------------ control helpers

        static T Control<T>(Transform parent, string name, Vector3 pos, Vector3 hitbox) where T : CockpitControl
        {
            var go = Kit.Node(parent, "Control: " + name, pos);
            var c = go.AddComponent<T>();
            c.displayName = name;
            var box = go.AddComponent<BoxCollider>();
            box.size = hitbox; box.center = new Vector3(0, 0, -hitbox.z * 0.5f);
            return c;
        }

        static WarningLight Lamp(Transform parent, Vector3 pos, float radius)
        {
            Kit.Round(parent, "Lamp ring", pos, metal, default, new Vector2(radius * 1.45f, 0), new Vector2(radius * 1.45f, radius * 0.4f), new Vector2(radius * 1.05f, radius * 0.6f), new Vector2(radius, 0));
            var go = Kit.Round(parent, "Lamp", pos, lens, default, new Vector2(radius, 0), new Vector2(radius, radius * 0.45f), new Vector2(radius * 0.8f, radius * 0.85f), new Vector2(radius * 0.4f, radius * 1.05f), new Vector2(0, radius * 1.1f));
            var l = go.AddComponent<WarningLight>();
            l.lens = go.GetComponent<Renderer>();
            return l;
        }

        static ToggleControl FlipSwitch(Transform parent, string name, Vector3 pos, float scale, Material tip)
        {
            var t = Control<ToggleControl>(parent, name, pos, new Vector3(0.075f, 0.095f, 0.06f) * scale);
            Kit.Round(t.transform, "Bushing", Vector3.zero, metal, default, new Vector2(0.017f, 0) * scale, new Vector2(0.017f, 0.005f) * scale, new Vector2(0.012f, 0.007f) * scale, new Vector2(0.011f, 0.014f) * scale, new Vector2(0.006f, 0.016f) * scale);
            t.pivot = Kit.Node(t.transform, "Bat", new Vector3(0, 0, -0.008f * scale)).transform;
            var bat = Kit.Round(t.pivot, "Bat metal", Vector3.zero, metal, default, new Vector2(0.0042f, 0) * scale, new Vector2(0.0068f, 0.034f) * scale, new Vector2(0.0066f, 0.036f) * scale);
            var cap = Kit.Round(t.pivot, "Bat tip", new Vector3(0, 0, -0.032f * scale), tip, default, new Vector2(0.0076f, 0) * scale, new Vector2(0.0088f, 0.010f) * scale, new Vector2(0.0075f, 0.0155f) * scale, new Vector2(0.004f, 0.018f) * scale, new Vector2(0, 0.0185f) * scale);
            t.highlightRenderers = new[] { bat.GetComponent<Renderer>(), cap.GetComponent<Renderer>() };
            return t;
        }

        static LeverControl Lever(Transform parent, string name, Vector3 pos, float armLength, Vector3 grip, Material gripMat, string[] marks)
        {
            const float throwAngle = 33f, depth = 0.03f;
            var l = Control<LeverControl>(parent, name, pos, new Vector3(Mathf.Max(0.085f, grip.x), 0.26f, 0.05f));
            Kit.Box(l.transform, "Slot plate", new Vector3(0, 0, -0.001f), new Vector3(0.046f, 0.200f, 0.006f), 0.0025f, black);
            Kit.Box(l.transform, "Slot", new Vector3(0, 0, -0.0045f), new Vector3(0.013f, 0.176f, 0.001f), 0, face);
            for (int i = 0; i < marks.Length; i++)
            {
                float f = i / (marks.Length - 1f), y = Mathf.Sin(Mathf.Lerp(-throwAngle, throwAngle, f) * Mathf.Deg2Rad) * 0.150f;
                Kit.Box(l.transform, "Mark", new Vector3(0.031f, y, -0.0005f), new Vector3(0.010f, 0.0018f, 0.0008f), 0, markWhite);
                Kit.Text(l.transform, marks[i], new Vector3(0.0385f + 0.03f, y, -0.001f), 0.0165f, Label, 0.06f, TextAlignmentOptions.Left, 0.02f, FontStyles.Bold);
            }
            l.pivot = Kit.Node(l.transform, "Arm", new Vector3(0, 0, depth)).transform;
            l.angleAtZero = -throwAngle; l.angleAtOne = throwAngle;
            var arm = Kit.Box(l.pivot, "Arm metal", new Vector3(0, 0, -armLength * 0.5f), new Vector3(0.010f, 0.016f, armLength), 0.003f, metal);
            var knob = Kit.Box(l.pivot, "Grip", new Vector3(0, 0, -armLength), grip, Mathf.Min(grip.y, grip.z) * 0.42f, gripMat);
            var hit = knob.AddComponent<BoxCollider>(); hit.size = grip + Vector3.one * 0.018f;
            l.highlightRenderers = new[] { arm.GetComponent<Renderer>(), knob.GetComponent<Renderer>() };
            return l;
        }

        // -------------------------------------------------------------- pedestal

        static void Pedestal(Transform root)
        {
            var p = Kit.Node(root, "Pedestal", new Vector3(0, 0.575f, 0.665f), new Vector3(66, 0, 0)).transform;
            Kit.Box(p, "Pedestal top", new Vector3(0, 0, 0.022f), new Vector3(1.10f, 0.45f, 0.044f), 0.014f, panel);
            Kit.Box(root, "Pedestal body", new Vector3(0, 0.27f, 0.70f), new Vector3(1.02f, 0.46f, 0.36f), 0.03f, shellDark);
            Screws(p, 0.53f, 0.205f);

            const float yLever = 0.035f, yName = -0.150f;
            void Name(string s, float x, Color c) => Kit.Text(p, s, new Vector3(x, yName, -0.0012f), 0.0200f, c, 0.17f, TextAlignmentOptions.Top, 0.05f, FontStyles.Bold).lineSpacing = -14;
            void Group(string s, float from, float to)
            {
                Kit.Box(p, "Group line", new Vector3((from + to) / 2, 0.186f, -0.0004f), new Vector3(to - from, 0.0014f, 0.0008f), 0, markWhite);
                Kit.Text(p, s, new Vector3((from + to) / 2, 0.203f, -0.0012f), 0.0155f, Dim, 0.4f, TextAlignmentOptions.Center, 0.02f, FontStyles.Bold);
            }
            Group("RELEASE", -0.49f, -0.17f);
            Group("FIXES", -0.12f, 0.36f);
            Group("ESCAPE", 0.405f, 0.51f);

            // Release levers.
            var old = Lever(p, "Old version", new Vector3(-0.445f, yLever, 0), 0.165f, new Vector3(0.052f, 0.030f, 0.030f), amber, new[] { "OFF", "HALF", "KEEP" });
            old.dragDirection = -1; old.angleAtZero = 33; old.angleAtOne = -33;
            old.help = "Pull back to switch off old servers. Landing only.";
            old.readoutFormat = "{0:0.0} per second"; old.readoutScale = 6f; old.readoutOffset = 0.5f; old.pixelsForFullThrow = 760;
            Name("OLD\nVERSION", -0.445f, new Color(1f, 0.72f, 0.36f));
            director.retireLever = old;

            var roll = Lever(p, "Rollout", new Vector3(-0.275f, yLever, 0), 0.200f, new Vector3(0.088f, 0.036f, 0.036f), white, new[] { "0", "25", "50", "75", "100" });
            roll.help = "Hold and push forward. W and S also work.";
            roll.pixelsForFullThrow = 900;
            Name("ROLLOUT", -0.265f, Label);
            director.rolloutLever = roll;

            // Fix 1: restart button.
            const float yCtl = 0.045f, yLamp = 0.145f;
            var restart = Control<ButtonControl>(p, "Rolling restart", new Vector3(-0.075f, yCtl, 0), new Vector3(0.09f, 0.09f, 0.04f));
            Kit.Box(restart.transform, "Guard ring", new Vector3(0, 0, -0.004f), new Vector3(0.076f, 0.076f, 0.012f), 0.005f, black);
            var cap = Kit.Box(restart.transform, "Cap", new Vector3(0, 0, -0.014f), new Vector3(0.058f, 0.058f, 0.022f), 0.007f, blue);
            restart.cap = cap.transform; restart.travel = new Vector3(0, 0, 0.009f);
            restart.highlightRenderers = new[] { cap.GetComponent<Renderer>() };
            restart.help = "Restarts servers a few at a time. Clears memory.";
            Kit.Shape(cap.transform, "Arrow ring", Kit.ArcMesh(0.012f, 0.0165f, 30, 320), markWhite, new Vector3(0, 0, -0.0114f), default, false);
            var head = new Kit.FlatMesh(); head.Quad(new Vector2(0.001f, 0.006f), new Vector2(0.001f, 0.0235f), new Vector2(0.0125f, 0.0143f), new Vector2(0.0125f, 0.0143f));
            Kit.Shape(cap.transform, "Arrow head", Kit.Save("Arrow head", head.Build()), markWhite, new Vector3(0, 0, -0.0115f), default, false);
            director.restartButton = restart; director.restartLamp = Lamp(p, new Vector3(-0.075f, yLamp, 0), 0.0085f);
            Name("RESTART\nSERVERS", -0.075f, Label);

            // Fix 2: read replicas switch.
            var rep = FlipSwitch(p, "Read replicas", new Vector3(0.050f, yCtl - 0.005f, 0), 1.35f, white);
            rep.offText = "standby"; rep.onText = "on"; rep.help = "Copies of the database share the reading work.";
            Kit.Text(p, "ON", new Vector3(0.050f, yCtl + 0.055f, -0.001f), 0.0145f, Dim, 0.08f, TextAlignmentOptions.Center, 0.02f, FontStyles.Bold);
            Kit.Text(p, "STANDBY", new Vector3(0.050f, yCtl - 0.068f, -0.001f), 0.0145f, Dim, 0.1f, TextAlignmentOptions.Center, 0.02f, FontStyles.Bold);
            director.replicaSwitch = rep; director.replicaLamp = Lamp(p, new Vector3(0.050f, yLamp, 0), 0.0085f);
            Name("DATABASE\nREPLICAS", 0.050f, Label);

            // Fix 3: config selector.
            var knob = Control<ToggleControl>(p, "Config version", new Vector3(0.180f, yCtl - 0.012f, 0), new Vector3(0.085f, 0.085f, 0.05f));
            Kit.Peg(knob.transform, "Dial plate", Vector3.zero, 0.037f, 0.004f, black);
            knob.pivot = Kit.Node(knob.transform, "Knob", new Vector3(0, 0, -0.004f)).transform;
            var drum = Kit.Peg(knob.pivot, "Drum", Vector3.zero, 0.0265f, 0.014f, shellDark);
            var bar = Kit.Box(knob.pivot, "Grip bar", new Vector3(0, 0, -0.018f), new Vector3(0.014f, 0.056f, 0.022f), 0.005f, white);
            Kit.Box(knob.pivot, "Pointer", new Vector3(0, 0.0175f, -0.0293f), new Vector3(0.003f, 0.016f, 0.0008f), 0, markRed);
            knob.axis = Vector3.forward; knob.offAngle = 42; knob.onAngle = -42; knob.sound = SoundId.Knob;
            knob.offText = "new"; knob.onText = "last good"; knob.help = "Goes back to the last settings that worked.";
            knob.highlightRenderers = new[] { drum.GetComponent<Renderer>(), bar.GetComponent<Renderer>() };
            Kit.Text(p, "NEW", new Vector3(0.143f, yCtl + 0.040f, -0.001f), 0.0145f, Dim, 0.08f, TextAlignmentOptions.Center, 0.02f, FontStyles.Bold);
            Kit.Text(p, "LAST\nGOOD", new Vector3(0.222f, yCtl + 0.045f, -0.001f), 0.0145f, Dim, 0.08f, TextAlignmentOptions.Center, 0.03f, FontStyles.Bold).lineSpacing = -20;
            director.configKnob = knob; director.configLamp = Lamp(p, new Vector3(0.180f, yLamp, 0), 0.0085f);
            Name("CONFIG", 0.180f, Label);

            // Fix 4: servers lever.
            var srv = Lever(p, "Servers", new Vector3(0.300f, yLever - 0.012f, 0), 0.130f, new Vector3(0.036f, 0.026f, 0.026f), blue, new[] { "4", "8", "12" });
            srv.readoutFormat = "{0:0} running"; srv.readoutScale = 8; srv.readoutOffset = 4; srv.pixelsForFullThrow = 420;
            srv.help = "Push forward to add servers for a crowd. Let go to order them.";
            director.serversLever = srv; director.serversLamp = Lamp(p, new Vector3(0.300f, yLamp + 0.012f, 0), 0.0085f);
            Name("SERVERS", 0.305f, Label);

            // Rollback handle under a red cover.
            var plate = Kit.Node(p, "Rollback plate", new Vector3(0.458f, 0.02f, 0)).transform;
            for (int i = 0; i < 9; i++) Kit.Box(plate, "Hazard stripe", new Vector3(0, -0.092f + i * 0.023f, -0.0005f), new Vector3(0.120f, 0.0115f, 0.002f), 0.0004f, i % 2 == 0 ? yellow : black);
            Kit.Box(plate, "Handle bed", new Vector3(0, 0, -0.001f), new Vector3(0.088f, 0.170f, 0.005f), 0.002f, black);
            var handle = Control<ButtonControl>(plate, "Rollback", new Vector3(0, -0.005f, -0.003f), new Vector3(0.080f, 0.120f, 0.030f));
            var grip = Kit.Node(handle.transform, "Handle", new Vector3(0, 0.030f, -0.016f)).transform;
            var barH = Kit.Box(grip, "Bar", Vector3.zero, new Vector3(0.070f, 0.022f, 0.022f), 0.010f, red);
            var stem = Kit.Box(grip, "Stem", new Vector3(0, 0.020f, 0.006f), new Vector3(0.016f, 0.044f, 0.012f), 0.004f, metal);
            handle.cap = grip; handle.travel = new Vector3(0, -0.060f, -0.014f); handle.latches = true; handle.sound = SoundId.Handle;
            handle.highlightRenderers = new[] { barH.GetComponent<Renderer>(), stem.GetComponent<Renderer>() };
            handle.help = "Pull to send everyone back to the old version.";
            director.rollbackHandle = handle;

            var cover = Kit.Node(plate, "Control: Rollback cover", new Vector3(0, 0.088f, -0.004f)).AddComponent<ToggleControl>();
            cover.displayName = "Rollback cover"; cover.help = "Lift the cover to reach the handle."; cover.offText = "closed"; cover.onText = "open";
            cover.sound = SoundId.Cover; cover.offAngle = 0; cover.onAngle = 118; cover.axis = Vector3.right;
            cover.pivot = Kit.Node(cover.transform, "Hinge").transform;
            var lid = Kit.Box(cover.pivot, "Lid", new Vector3(0, -0.088f, -0.040f), new Vector3(0.096f, 0.180f, 0.007f), 0.003f, red);
            var s1 = Kit.Box(cover.pivot, "Lid side", new Vector3(-0.0455f, -0.088f, -0.020f), new Vector3(0.005f, 0.176f, 0.040f), 0.002f, red);
            var s2 = Kit.Box(cover.pivot, "Lid side", new Vector3(0.0455f, -0.088f, -0.020f), new Vector3(0.005f, 0.176f, 0.040f), 0.002f, red);
            var s3 = Kit.Box(cover.pivot, "Lid end", new Vector3(0, -0.1755f, -0.020f), new Vector3(0.094f, 0.005f, 0.040f), 0.002f, red);
            Kit.Text(cover.pivot, "ROLL\nBACK", new Vector3(0, -0.088f, -0.0442f), 0.0235f, new Color(1f, 0.95f, 0.86f), 0.1f, TextAlignmentOptions.Center, 0.08f, FontStyles.Bold).lineSpacing = -14;
            foreach (var part in new[] { lid, s1, s2, s3 }) part.AddComponent<BoxCollider>();
            cover.highlightRenderers = new[] { lid.GetComponent<Renderer>(), s1.GetComponent<Renderer>(), s2.GetComponent<Renderer>(), s3.GetComponent<Renderer>() };
            director.rollbackCover = cover;
            Name("GUARDED", 0.458f, new Color(1f, 0.55f, 0.45f));
        }

        // -------------------------------------------------------------- overhead

        static void Overhead(Transform root)
        {
            var p = Kit.Node(root, "Overhead panel", new Vector3(0, 1.835f, 0.62f), new Vector3(-50, 0, 0)).transform;
            Kit.Box(p, "Overhead board", new Vector3(0, 0, 0.03f), new Vector3(0.86f, 0.30f, 0.06f), 0.016f, panel);
            Kit.Box(root, "Overhead housing", new Vector3(0, 2.06f, 0.72f), new Vector3(0.84f, 0.26f, 0.42f), 0.03f, shellDark);
            Kit.Box(p, "Switch plate", new Vector3(0, -0.018f, -0.002f), new Vector3(0.80f, 0.215f, 0.010f), 0.004f, panelEdge);
            Screws(p, 0.41f, 0.132f);
            Kit.Text(p, "PRE-FLIGHT CHECKS", new Vector3(0, 0.118f, -0.0012f), 0.0210f, Label, 0.6f, TextAlignmentOptions.Center, 0.03f, FontStyles.Bold);

            string[] labels = { "RUN\nTESTS", "DATABASE\nBACKUP", "FEATURE\nFLAGS", "MONITORING", "PAGE\nON-CALL" };
            string[] help = { "Runs every automatic check on the new code.", "Saves a copy of all customer data.", "Puts off-switches on the new features.", "Turns on live dials and warning lights.", "Tells an engineer to stand by." };
            director.checklistSwitches = new ToggleControl[5];
            director.checklistLamps = new WarningLight[5];
            for (int i = 0; i < 5; i++)
            {
                float x = -0.312f + i * 0.156f;
                var s = FlipSwitch(p, labels[i].Replace('\n', ' '), new Vector3(x, -0.008f, -0.007f), 1.45f, white);
                s.displayName = director.checklist[i].title; s.help = help[i];
                director.checklistSwitches[i] = s;
                director.checklistLamps[i] = Lamp(p, new Vector3(x, 0.066f, -0.007f), 0.0095f);
                Kit.Text(p, $"{i + 1}", new Vector3(x - 0.040f, 0.066f, -0.0078f), 0.0230f, Dim, 0.05f, TextAlignmentOptions.Center, 0.03f, FontStyles.Bold);
                Kit.Text(p, labels[i], new Vector3(x, -0.094f, -0.0078f), 0.0185f, Label, 0.155f, TextAlignmentOptions.Center, 0.05f, FontStyles.Bold).lineSpacing = -14;
                if (i > 0) Kit.Box(p, "Divider", new Vector3(x - 0.078f, -0.018f, -0.0074f), new Vector3(0.0012f, 0.18f, 0.0008f), 0, markWhite);
            }
        }

        // ------------------------------------------------------------- clipboard

        static void Clipboard(Transform root)
        {
            Vector3 eye = SceneBuilder.Eye, at = new Vector3(-0.665f, 1.03f, 0.50f);
            var arm = Kit.Node(root, "Clipboard").transform;
            Kit.Shape(arm, "Bracket", Kit.TubeMesh("Clipboard bracket", new[] { new Vector3(-0.86f, 0.68f, 0.55f), new Vector3(-0.85f, 0.85f, 0.57f), new Vector3(-0.76f, 0.97f, 0.57f), at + new Vector3(-0.02f, 0, 0.03f) }, 0.010f), metal, Vector3.zero);
            var p = Kit.Node(arm, "Board", at).transform;
            p.rotation = Quaternion.LookRotation(at - eye, Vector3.up) * Quaternion.Euler(4, 0, 2.0f);
            Kit.Box(p, "Backing", new Vector3(0, 0, 0.004f), new Vector3(0.30f, 0.40f, 0.007f), 0.003f, wood);
            Kit.Box(p, "Paper", new Vector3(0, -0.010f, -0.0006f), new Vector3(0.272f, 0.355f, 0.0016f), 0.0004f, paper);
            Kit.Box(p, "Clip", new Vector3(0, 0.180f, -0.005f), new Vector3(0.115f, 0.026f, 0.012f), 0.004f, metal);
            Kit.Peg(p, "Clip roll", new Vector3(-0.045f, 0.195f, -0.008f), 0.008f, 0.09f, metal, new Vector3(0, -90, 0));

            Color dark = new Color(0.10f, 0.11f, 0.15f), soft = new Color(0.33f, 0.33f, 0.36f), redInk = new Color(0.62f, 0.10f, 0.08f);
            const float z = -0.0020f, w = 0.244f;

            var list = Kit.Node(p, "Checklist page").transform;
            Kit.Text(list, "BEFORE TAKE-OFF", new Vector3(0, 0.140f, z), 0.0225f, dark, w, TextAlignmentOptions.Left, 0.03f, FontStyles.Bold);
            string[] notes = { "Does the new code work?", "Can we get data back?", "Can we switch features off?", "Will we see trouble coming?", "Is someone ready to help?" };
            displays.ticks = new GameObject[5];
            for (int i = 0; i < 5; i++)
            {
                float y = 0.096f - i * 0.052f;
                Kit.Box(list, "Tick box", new Vector3(-0.108f, y, -0.0016f), new Vector3(0.022f, 0.022f, 0.0006f), 0, black);
                Kit.Box(list, "Tick box paper", new Vector3(-0.108f, y, -0.0020f), new Vector3(0.0185f, 0.0185f, 0.0006f), 0, paper);
                var tick = new Kit.FlatMesh();
                tick.Line(new Vector2(-0.010f, 0.000f), new Vector2(-0.002f, -0.009f), 0.0040f);
                tick.Line(new Vector2(-0.0035f, -0.0085f), new Vector2(0.014f, 0.014f), 0.0040f);
                displays.ticks[i] = Kit.Shape(list, "Tick", Kit.Save("Tick " + i, tick.Build()), ink, new Vector3(-0.108f, y, -0.0028f), default, false);
                displays.ticks[i].SetActive(false);
                Kit.Text(list, $"{i + 1}. {director.checklist[i].title}", new Vector3(0.022f, y + 0.0085f, z), 0.0188f, dark, 0.21f, TextAlignmentOptions.Left, 0.02f, FontStyles.Bold);
                Kit.Text(list, notes[i], new Vector3(0.022f, y - 0.0125f, z), 0.0150f, soft, 0.21f, TextAlignmentOptions.Left, 0.02f);
            }
            Kit.Text(list, "Then ease ROLLOUT forward.", new Vector3(0, -0.168f, z), 0.0160f, dark, w, TextAlignmentOptions.Left, 0.02f, FontStyles.Italic);

            var book = Kit.Node(p, "Handbook page").transform;
            Kit.Text(book, "IF A DIAL GOES WRONG", new Vector3(0, 0.140f, z), 0.0180f, dark, w, TextAlignmentOptions.Left, 0.03f, FontStyles.Bold);
            string[] signs = { "MEMORY high", "DATABASE high", "TRAFFIC high", "Only ERRORS high" };
            string[] cures = { "Press RESTART SERVERS", "Switch REPLICAS on", "Push SERVERS to 10 or more", "Turn CONFIG to last good" };
            for (int i = 0; i < 4; i++)
            {
                float y = 0.100f - i * 0.054f;
                Kit.Text(book, signs[i], new Vector3(0, y, z), 0.0168f, dark, w, TextAlignmentOptions.Left, 0.02f, FontStyles.Bold);
                Kit.Text(book, cures[i], new Vector3(0.008f, y - 0.021f, z), 0.0168f, new Color(0.08f, 0.26f, 0.46f), w - 0.016f, TextAlignmentOptions.Left, 0.02f);
                Kit.Box(book, "Rule", new Vector3(0, y - 0.0365f, -0.0016f), new Vector3(w, 0.0008f, 0.0004f), 0, shell);
            }
            Kit.Text(book, "Latency and errors rise with most problems. They are symptoms.", new Vector3(0, -0.128f, z), 0.0140f, soft, w, TextAlignmentOptions.Left, 0.034f);
            Kit.Text(book, "Out of ideas? ROLL BACK.", new Vector3(0, -0.167f, z), 0.0168f, redInk, w, TextAlignmentOptions.Left, 0.02f, FontStyles.Bold);
            book.gameObject.SetActive(false);

            displays.checklistPage = list.gameObject;
            displays.handbookPage = book.gameObject;
        }

        // -------------------------------------------------------------- dressing

        static void Dressing(Transform root)
        {
            var d = Kit.Node(root, "Set dressing").transform;
            // Coffee, right-hand console.
            var cup = Kit.Node(d, "Coffee mug", new Vector3(0.92f, 0.687f, 0.52f), new Vector3(90, 0, 0)).transform;
            Kit.Round(cup, "Mug body", Vector3.zero, mug, default, new Vector2(0.036f, 0), new Vector2(0.040f, 0.006f), new Vector2(0.041f, 0.090f), new Vector2(0.0395f, 0.0925f), new Vector2(0.037f, 0.090f), new Vector2(0.036f, 0.070f));
            Kit.Peg(cup, "Coffee", new Vector3(0, 0, 0), 0.0368f, 0.078f, coffee);
            var handle = new Vector3[9];
            for (int i = 0; i < 9; i++) { float a = Mathf.Lerp(-90, 90, i / 8f) * Mathf.Deg2Rad; handle[i] = new Vector3(-0.038f - Mathf.Cos(a) * 0.026f, 0, -0.047f - Mathf.Sin(a) * 0.026f); }
            Kit.Shape(cup, "Mug handle", Kit.TubeMesh("Mug handle", handle, 0.0055f), mug, Vector3.zero);

            // The engineer's co-pilot: a rubber duck.
            var sphere = Resources.GetBuiltinResource<Mesh>("New-Sphere.fbx");
            var duck = Kit.Node(d, "Rubber duck", new Vector3(0.62f, 1.096f, 1.06f), new Vector3(0, 208, 0)).transform;
            duck.localScale = Vector3.one * 1.55f;
            void Ball(string n, Vector3 pos, Vector3 size, Material m, Vector3 e = default) { var b = Kit.Shape(duck, n, sphere, m, pos, e); b.transform.localScale = size; }
            Ball("Body", new Vector3(0, 0.026f, 0), new Vector3(0.070f, 0.054f, 0.088f), rubber);
            Ball("Tail", new Vector3(0, 0.043f, -0.040f), new Vector3(0.030f, 0.020f, 0.034f), rubber, new Vector3(40, 0, 0));
            Ball("Head", new Vector3(0, 0.072f, 0.022f), new Vector3(0.050f, 0.048f, 0.050f), rubber);
            Ball("Beak", new Vector3(0, 0.067f, 0.053f), new Vector3(0.024f, 0.009f, 0.030f), orangeRubber);
            Ball("Eye", new Vector3(0.0150f, 0.083f, 0.0405f), new Vector3(0.0110f, 0.0125f, 0.0110f), black);
            Ball("Eye", new Vector3(-0.0150f, 0.083f, 0.0405f), new Vector3(0.0110f, 0.0125f, 0.0110f), black);
            Ball("Wing", new Vector3(0.033f, 0.030f, -0.006f), new Vector3(0.012f, 0.030f, 0.050f), rubber, new Vector3(-12, 0, 0));
            Ball("Wing", new Vector3(-0.033f, 0.030f, -0.006f), new Vector3(0.012f, 0.030f, 0.050f), rubber, new Vector3(-12, 0, 0));

            // Sticky note on the right wing of the panel.
            var note = Kit.Node(d, "Sticky note", new Vector3(0.90f, 0.92f, 0.86f)).transform;
            note.rotation = Quaternion.LookRotation(note.position - SceneBuilder.Eye) * Quaternion.Euler(0, 0, -5);
            Kit.Box(note, "Note", Vector3.zero, new Vector3(0.105f, 0.095f, 0.0014f), 0.0004f, yellow);
            Kit.Text(note, "No releases on a Friday!", new Vector3(0, 0, -0.0012f), 0.0205f, new Color(0.12f, 0.10f, 0.08f), 0.092f, TextAlignmentOptions.Center, 0.09f, FontStyles.Italic);
            Kit.Shape(d, "Note stalk", Kit.TubeMesh("Note stalk", new[] { new Vector3(0.93f, 0.68f, 0.86f), new Vector3(0.925f, 0.80f, 0.87f), new Vector3(0.905f, 0.92f, 0.868f) }, 0.004f), metal, Vector3.zero);

            // Radio handset and a rugged tablet on the consoles.
            var radio = Kit.Node(d, "Handset", new Vector3(0.94f, 0.705f, 0.22f), new Vector3(90, 24, 0)).transform;
            Kit.Box(radio, "Handset body", Vector3.zero, new Vector3(0.055f, 0.15f, 0.034f), 0.012f, black);
            Kit.Box(radio, "Handset key", new Vector3(0, 0.02f, -0.018f), new Vector3(0.030f, 0.04f, 0.005f), 0.002f, shellDark);
            Kit.Shape(d, "Handset cord", Kit.TubeMesh("Cord", Coil(new Vector3(0.94f, 0.70f, 0.13f), new Vector3(1.05f, 0.695f, -0.25f), 0.012f, 26), 0.0032f, 6), black, Vector3.zero);
            var tablet = Kit.Node(d, "Tablet", new Vector3(-0.95f, 0.70f, 0.18f), new Vector3(90, -14, 0)).transform;
            Kit.Box(tablet, "Tablet body", Vector3.zero, new Vector3(0.20f, 0.27f, 0.014f), 0.006f, black);
            Kit.Box(tablet, "Tablet glass", new Vector3(0, 0, -0.0068f), new Vector3(0.178f, 0.245f, 0.002f), 0.0005f, screen);
            Kit.Text(tablet, "WEATHER\nClear at dawn.\nCloud builds with errors.", new Vector3(0, 0.05f, -0.0085f), 0.0165f, new Color(0.75f, 0.88f, 0.92f), 0.15f, TextAlignmentOptions.TopLeft, 0.12f);

            // Two compass-style air vents give the dash corners something to do.
            foreach (float s in new[] { -1f, 1f })
            {
                var vent = Kit.Node(d, "Air vent", new Vector3(s * 0.865f, 1.055f, 1.02f), new Vector3(10, s * 22, 0)).transform;
                Kit.Round(vent, "Vent ring", Vector3.zero, shellDark, default, new Vector2(0.046f, 0), new Vector2(0.046f, 0.016f), new Vector2(0.040f, 0.022f), new Vector2(0.034f, 0.018f), new Vector2(0.034f, 0.002f));
                for (int i = -2; i <= 2; i++) Kit.Box(vent, "Vane", new Vector3(0, i * 0.0125f, -0.010f), new Vector3(0.062f - Mathf.Abs(i) * 0.009f, 0.0022f, 0.010f), 0.0008f, black, new Vector3(24, 0, 0));
                Kit.Peg(vent, "Vent back", Vector3.zero, 0.036f, 0.002f, face);
            }
        }

        static Vector3[] Coil(Vector3 a, Vector3 b, float r, int turns)
        {
            int n = turns * 10;
            var p = new Vector3[n + 1];
            Vector3 dir = (b - a).normalized, side = Vector3.Cross(dir, Vector3.up).normalized, up = Vector3.Cross(side, dir);
            for (int i = 0; i <= n; i++) { float ang = i / 10f * Mathf.PI * 2; p[i] = Vector3.Lerp(a, b, i / (float)n) + (side * Mathf.Cos(ang) + up * Mathf.Sin(ang)) * r + Vector3.up * r; }
            return p;
        }

        // ---------------------------------------------------------------- lights

        static void Lights(Transform root)
        {
            var l = Kit.Node(root, "Cabin lights").transform;
            void Point(string name, Vector3 pos, Color c, float intensity, float range)
            {
                var li = Kit.Node(l, name, pos).AddComponent<Light>();
                li.type = LightType.Point; li.color = c; li.intensity = intensity; li.range = range; li.shadows = LightShadows.None;
            }
            Color warm = new Color(1f, 0.88f, 0.74f);
            Point("Panel flood left", new Vector3(-0.45f, 1.02f, 0.66f), warm, 0.16f, 1.1f);
            Point("Panel flood right", new Vector3(0.45f, 1.02f, 0.66f), warm, 0.16f, 1.1f);
            Point("Pedestal flood", new Vector3(0.05f, 0.95f, 0.45f), warm, 0.14f, 1.0f);
            Point("Overhead flood", new Vector3(0, 1.55f, 0.38f), warm, 0.13f, 0.9f);
            Point("Clipboard lamp", new Vector3(-0.45f, 1.30f, 0.25f), warm, 0.035f, 0.8f);
        }
    }
}
