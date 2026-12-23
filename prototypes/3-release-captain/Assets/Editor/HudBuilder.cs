using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEditor;

namespace ReleaseCaptain.EditorTools
{
    /// <summary>Builds the flat overlay: job strip, message card, crosshair, menus and report.</summary>
    public static class HudBuilder
    {
        static Sprite round, dot;
        static readonly Color Ink = new Color(0.05f, 0.065f, 0.08f, 0.88f), InkSolid = new Color(0.055f, 0.07f, 0.085f, 0.985f);
        static readonly Color Cream = new Color(0.96f, 0.94f, 0.88f), Soft = new Color(0.76f, 0.78f, 0.78f), Gold = new Color(1f, 0.77f, 0.42f);

        public static Hud Build(FlightDirector director)
        {
            round = Rounded("Rounded", 64, 14); dot = Rounded("Dot", 32, 16);
            var go = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
            var hud = go.AddComponent<Hud>();
            hud.director = director;

            var fade = Panel(go.transform, "Fade", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.01f, 0.012f, 0.018f, 1), null);
            hud.fade = fade.gameObject.AddComponent<CanvasGroup>(); hud.fade.blocksRaycasts = false; hud.fade.interactable = false;

            // ---- in flight
            var fl = Rect(go.transform, "Flight layer", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            hud.flightLayer = fl.gameObject;
            var strip = Panel(fl, "Job strip", new Vector2(0, 1), new Vector2(0, 1), new Vector2(32, -32), new Vector2(560, 92), Ink, round, new Vector2(0, 1));
            hud.jobText = Label(strip, "Job", "", 22, Soft, new Vector2(22, -12), new Vector2(430, 30), TextAlignmentOptions.Left);
            hud.objectiveText = Label(strip, "Objective", "", 28, Cream, new Vector2(22, -44), new Vector2(520, 38), TextAlignmentOptions.Left, FontStyles.Bold);

            var card = Panel(fl, "Message card", new Vector2(0, 1), new Vector2(0, 1), new Vector2(32, -136), new Vector2(560, 190), Ink, round, new Vector2(0, 1));
            hud.card = card.gameObject.AddComponent<CanvasGroup>();
            Panel(card, "Accent", new Vector2(0, 0), new Vector2(0, 1), new Vector2(18, 0), new Vector2(5, -36), Gold, null, new Vector2(0, 0.5f));
            hud.cardTitle = Label(card, "Title", "", 28, Gold, new Vector2(42, -14), new Vector2(496, 36), TextAlignmentOptions.Left, FontStyles.Bold);
            hud.cardBody = Label(card, "Body", "", 24, Cream, new Vector2(42, -52), new Vector2(496, 128), TextAlignmentOptions.TopLeft);

            var hint = Rect(fl, "Hint line", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(1010, 38), new Vector2(0.5f, 0));
            var pill = hint.gameObject.AddComponent<Image>(); pill.sprite = round; pill.type = Image.Type.Sliced; pill.color = new Color(0.05f, 0.065f, 0.08f, 0.7f); pill.raycastTarget = false;
            hud.hintText = Fill(hint, "Hint", "Mouse  look      Left button  use or drag      Right button  lean in      W / S  rollout lever      Esc  pause", 20, new Color(0.93f, 0.93f, 0.90f, 0.85f), TextAlignmentOptions.Center);

            hud.crosshair = Panel(fl, "Crosshair", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(9, 9), Color.white, dot, new Vector2(0.5f, 0.5f)).GetComponent<Image>();
            var tip = Panel(fl, "Tooltip", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(34, -26), new Vector2(490, 74), Ink, round, new Vector2(0, 1));
            hud.tooltip = tip.gameObject.AddComponent<CanvasGroup>();
            hud.tooltipName = Label(tip, "Name", "", 24, Cream, new Vector2(16, -8), new Vector2(460, 30), TextAlignmentOptions.Left, FontStyles.Bold);
            hud.tooltipHelp = Label(tip, "Help", "", 19, Soft, new Vector2(16, -40), new Vector2(464, 26), TextAlignmentOptions.Left);

            // ---- briefing
            var brief = Panel(go.transform, "Briefing", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(90, 0), new Vector2(720, 800), InkSolid, round, new Vector2(0, 0.5f));
            hud.briefingPanel = brief.gameObject;
            Label(brief, "Title", "Release Captain", 58, Cream, new Vector2(48, -40), new Vector2(620, 70), TextAlignmentOptions.Left, FontStyles.Bold);
            Label(brief, "Sub", "Today: Release 4.2 of the checkout service", 26, Gold, new Vector2(48, -112), new Vector2(620, 34), TextAlignmentOptions.Left);
            Label(brief, "Text", "Bring a new version of the software to every customer, and land it as a stable release. Altitude is how many users have it. Errors are rough weather.", 25, Cream, new Vector2(48, -166), new Vector2(624, 104), TextAlignmentOptions.TopLeft);
            Label(brief, "Steps", "<color=#FFC46B>1</color>   Flip the five checklist switches overhead\n<color=#FFC46B>2</color>   Ease the rollout lever forward to 100%\n<color=#FFC46B>3</color>   Read the dials and fix what goes wrong\n<color=#FFC46B>4</color>   Retire the old version gently to land", 25, Cream, new Vector2(48, -290), new Vector2(624, 160), TextAlignmentOptions.TopLeft).lineSpacing = 18;
            Panel(brief, "Rule", new Vector2(0, 1), new Vector2(0, 1), new Vector2(48, -466), new Vector2(624, 2), new Color(1, 1, 1, 0.14f), null, new Vector2(0, 1));
            Label(brief, "Keys", "Mouse\nHold left button\nRight button\nW / S\nEsc", 23, Gold, new Vector2(48, -486), new Vector2(230, 170), TextAlignmentOptions.TopLeft).lineSpacing = 12;
            Label(brief, "Keys what", "look around\nuse switches, drag levers\nlean in to read\nrollout lever, forward and back\npause", 23, Cream, new Vector2(280, -486), new Vector2(400, 170), TextAlignmentOptions.TopLeft).lineSpacing = 12;
            hud.startButton = Btn(brief, "Take the seat", new Vector2(48, -696), new Vector2(300, 64), true);
            Label(brief, "Enter", "or press Enter", 21, Soft, new Vector2(368, -712), new Vector2(250, 32), TextAlignmentOptions.Left);

            // ---- pause
            var pause = Panel(go.transform, "Pause", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(420, 400), InkSolid, round, new Vector2(0.5f, 0.5f));
            hud.pausePanel = pause.gameObject;
            Label(pause, "Title", "Paused", 44, Cream, new Vector2(50, -34), new Vector2(320, 56), TextAlignmentOptions.Left, FontStyles.Bold);
            hud.resumeButton = Btn(pause, "Resume", new Vector2(50, -114), new Vector2(320, 64), true);
            hud.restartButton = Btn(pause, "Restart", new Vector2(50, -196), new Vector2(320, 64), false);
            hud.quitButton = Btn(pause, "Quit", new Vector2(50, -278), new Vector2(320, 64), false);

            // ---- report
            var rep = Panel(go.transform, "Flight report", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860, 760), InkSolid, round, new Vector2(0.5f, 0.5f));
            hud.reportPanel = rep.gameObject;
            Label(rep, "Small", "Flight report: Release 4.2, checkout service", 23, Soft, new Vector2(54, -38), new Vector2(600, 30), TextAlignmentOptions.Left);
            hud.reportHeading = Label(rep, "Heading", "", 50, Cream, new Vector2(54, -72), new Vector2(620, 64), TextAlignmentOptions.Left, FontStyles.Bold);
            hud.reportGrade = Label(rep, "Grade", "A", 130, Gold, new Vector2(660, -26), new Vector2(150, 140), TextAlignmentOptions.Center, FontStyles.Bold);
            Panel(rep, "Rule", new Vector2(0, 1), new Vector2(0, 1), new Vector2(54, -170), new Vector2(752, 2), new Color(1, 1, 1, 0.14f), null, new Vector2(0, 1));
            hud.reportNames = Label(rep, "Names", "", 26, Soft, new Vector2(54, -192), new Vector2(420, 320), TextAlignmentOptions.TopLeft); hud.reportNames.lineSpacing = 22;
            hud.reportValues = Label(rep, "Values", "", 26, Cream, new Vector2(486, -192), new Vector2(320, 320), TextAlignmentOptions.TopRight, FontStyles.Bold); hud.reportValues.lineSpacing = 22;
            Panel(rep, "Rule", new Vector2(0, 1), new Vector2(0, 1), new Vector2(54, -520), new Vector2(752, 2), new Color(1, 1, 1, 0.14f), null, new Vector2(0, 1));
            hud.reportComment = Label(rep, "Comment", "", 25, Cream, new Vector2(54, -538), new Vector2(752, 70), TextAlignmentOptions.TopLeft);
            hud.reportPay = Label(rep, "Pay", "", 40, Cream, new Vector2(54, -650), new Vector2(330, 60), TextAlignmentOptions.Left, FontStyles.Bold);
            hud.againButton = Btn(rep, "Fly again", new Vector2(396, -648), new Vector2(240, 64), true);
            hud.reportQuitButton = Btn(rep, "Quit", new Vector2(652, -648), new Vector2(154, 64), false);

            hud.pausePanel.SetActive(false); hud.reportPanel.SetActive(false);
            hud.fade.alpha = 0; hud.card.alpha = 0; hud.tooltip.alpha = 0;

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            return hud;
        }

        static Sprite Rounded(string name, int size, float radius)
        {
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Abs(x + 0.5f - size / 2f) - (size / 2f - radius)), dy = Mathf.Max(0, Mathf.Abs(y + 0.5f - size / 2f) - (size / 2f - radius));
                    px[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f));
                }
            Kit.SaveTexture(name, size, size, px, i =>
            {
                i.textureType = TextureImporterType.Sprite; i.spriteImportMode = SpriteImportMode.Single; i.mipmapEnabled = false;
                i.spriteBorder = Vector4.one * (radius + 1); i.alphaIsTransparency = true; i.textureCompression = TextureImporterCompression.Uncompressed;
            });
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{Kit.Folder}/{name}.png");
        }

        static RectTransform Rect(Transform parent, string name, Vector2 min, Vector2 max, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = min; r.anchorMax = max; r.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            r.sizeDelta = size; r.anchoredPosition = pos;
            return r;
        }

        static RectTransform Panel(Transform parent, string name, Vector2 min, Vector2 max, Vector2 pos, Vector2 size, Color c, Sprite s, Vector2? pivot = null)
        {
            var r = Rect(parent, name, min, max, pos, size, pivot);
            var i = r.gameObject.AddComponent<Image>();
            i.color = c; i.sprite = s; if (s == round && s) i.type = Image.Type.Sliced;
            i.raycastTarget = false;
            return r;
        }

        static TextMeshProUGUI Label(RectTransform parent, string name, string text, float size, Color c, Vector2 pos, Vector2 box, TextAlignmentOptions align, FontStyles style = FontStyles.Normal)
        {
            var r = Rect(parent, name, new Vector2(0, 1), new Vector2(0, 1), pos, box, new Vector2(0, 1));
            return Style(r.gameObject.AddComponent<TextMeshProUGUI>(), text, size, c, align, style);
        }

        static TextMeshProUGUI Fill(RectTransform parent, string name, string text, float size, Color c, TextAlignmentOptions align, FontStyles style = FontStyles.Normal)
        {
            var r = Rect(parent, name, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return Style(r.gameObject.AddComponent<TextMeshProUGUI>(), text, size, c, align, style);
        }

        static TextMeshProUGUI Style(TextMeshProUGUI t, string text, float size, Color c, TextAlignmentOptions align, FontStyles style)
        {
            t.text = text; t.fontSize = size; t.color = c; t.alignment = align; t.fontStyle = style; t.raycastTarget = false;
            return t;
        }

        static Button Btn(RectTransform parent, string text, Vector2 pos, Vector2 size, bool primary)
        {
            var r = Panel(parent, "Button " + text, new Vector2(0, 1), new Vector2(0, 1), pos, size, Color.white, round, new Vector2(0, 1));
            var image = r.GetComponent<Image>(); image.raycastTarget = true;
            var b = r.gameObject.AddComponent<Button>();
            var c = b.colors;
            c.normalColor = primary ? new Color(0.93f, 0.62f, 0.24f) : new Color(0.20f, 0.24f, 0.28f);
            c.highlightedColor = primary ? new Color(1f, 0.74f, 0.38f) : new Color(0.28f, 0.33f, 0.38f);
            c.pressedColor = c.normalColor * 0.8f; c.selectedColor = c.normalColor; c.fadeDuration = 0.08f;
            b.colors = c;
            Fill(r, "Text", text, 27, primary ? new Color(0.09f, 0.07f, 0.04f) : Cream, TextAlignmentOptions.Center, FontStyles.Bold);
            return b;
        }
    }
}
