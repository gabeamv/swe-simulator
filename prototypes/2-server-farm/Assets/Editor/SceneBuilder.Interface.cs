using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Canvas: heads-up display, intro, pause and summary.
public static partial class SceneBuilder
{
    static readonly Color panelColor = new Color(0.055f, 0.070f, 0.062f, 0.84f), textColor = new Color(0.96f, 0.94f, 0.88f), mutedColor = new Color(0.96f, 0.94f, 0.88f, 0.68f),
        amber = new Color(0.98f, 0.71f, 0.28f), leaf = new Color(0.55f, 0.83f, 0.46f), alarm = new Color(0.95f, 0.38f, 0.28f), rule = new Color(1f, 1f, 1f, 0.14f);
    static readonly Vector2 topLeft = new Vector2(0f, 1f), topRight = new Vector2(1f, 1f), bottomLeft = Vector2.zero, bottomRight = new Vector2(1f, 0f), middle = new Vector2(0.5f, 0.5f);
    static Sprite rounded, pill, mapArrowSprite;

    static RectTransform Node(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Vector2? pivot = null)
    {
        var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = anchor;
        r.pivot = pivot ?? anchor;
        r.sizeDelta = size;
        r.anchoredPosition = position;
        return r;
    }

    static RectTransform Fill(RectTransform r, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(left, bottom);
        r.offsetMax = new Vector2(-right, -top);
        return r;
    }

    static Image Picture(RectTransform r, Color color, Sprite sprite = null, bool blocks = false)
    {
        var i = r.gameObject.AddComponent<Image>();
        i.color = color;
        i.sprite = sprite;
        i.raycastTarget = blocks;
        if (sprite != null && sprite.border != Vector4.zero) i.type = Image.Type.Sliced;
        return i;
    }

    static TextMeshProUGUI Words(string text, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, float points, Color color, TextAlignmentOptions align = TextAlignmentOptions.TopLeft, bool bold = false)
    {
        RectTransform r = Node("Text " + (text.Length > 18 ? text.Substring(0, 18) : text), parent, anchor, position, size);
        var t = r.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = points;
        t.color = color;
        t.alignment = align;
        t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        t.raycastTarget = false;
        return t;
    }

    static Button PushButton(string label, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, bool primary)
    {
        RectTransform r = Node(label, parent, anchor, position, size);
        Image image = Picture(r, Color.white, rounded, true);
        var b = r.gameObject.AddComponent<Button>();
        ColorBlock c = b.colors;
        c.normalColor = primary ? amber : new Color(1f, 1f, 1f, 0.13f);
        c.highlightedColor = primary ? new Color(1f, 0.80f, 0.45f) : new Color(1f, 1f, 1f, 0.24f);
        c.pressedColor = primary ? new Color(0.85f, 0.58f, 0.2f) : new Color(1f, 1f, 1f, 0.32f);
        c.selectedColor = c.normalColor;
        c.fadeDuration = 0.08f;
        b.colors = c;
        b.targetGraphic = image;
        TextMeshProUGUI t = Words(label, r, middle, Vector2.zero, size, 24f, primary ? new Color(0.10f, 0.08f, 0.04f) : textColor, TextAlignmentOptions.Center, true);
        Fill(t.rectTransform);
        return b;
    }

    static RectTransform Panel(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        RectTransform r = Node(name, parent, anchor, position, size);
        Picture(r, panelColor, rounded);
        return r;
    }

    static void BuildInterface(GameRefs game)
    {
        rounded = TextureKit.Rounded("Rounded panel", 64, 14f, 20);
        pill = TextureKit.Rounded("Bar", 16, 4f, 6);
        mapArrowSprite = TextureKit.Arrow();

        var canvasObject = new GameObject("Interface", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        var hud = canvasObject.AddComponent<Hud>();
        Transform root = canvasObject.transform;

        BuildPlayPanels(hud, root);

        // Fade used while swapping implements.
        RectTransform fade = Fill(Node("Fade", root, middle, Vector2.zero, Vector2.zero));
        Picture(fade, new Color(0.02f, 0.02f, 0.015f, 1f));
        var fadeGroup = fade.gameObject.AddComponent<CanvasGroup>();
        fadeGroup.alpha = 0f;
        fadeGroup.blocksRaycasts = false;
        Set(hud, "fade", fadeGroup);

        BuildIntro(hud, root);
        BuildPause(hud, root);
        BuildSummary(hud, root);
        Set(hud, "goodColor", leaf);
        Set(hud, "badColor", alarm);

        var events = new GameObject("EventSystem", typeof(EventSystem));
        events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        Set(game.director, "hud", hud);
        game.hud = hud;
    }

    static void BuildPlayPanels(Hud hud, Transform root)
    {
        RectTransform play = Fill(Node("While playing", root, middle, Vector2.zero, Vector2.zero));

        // Contract, top left.
        RectTransform c = Panel("Contract", play, topLeft, new Vector2(32f, -32f), new Vector2(500f, 292f));
        Words("CONTRACT 07    FIELD 7, PAYMENTS-MONOLITH", c, topLeft, new Vector2(24f, -20f), new Vector2(452f, 24f), 16f, amber, TextAlignmentOptions.TopLeft, true);
        Set(hud, "objective", Words("Objective", c, topLeft, new Vector2(24f, -46f), new Vector2(460f, 38f), 29f, textColor, TextAlignmentOptions.TopLeft, true));
        Set(hud, "objectiveDetail", Words("Detail", c, topLeft, new Vector2(24f, -86f), new Vector2(452f, 52f), 19f, mutedColor));
        Picture(Node("Rule", c, topLeft, new Vector2(24f, -148f), new Vector2(452f, 1.5f)), rule);
        string[] jobs = { "Ploughed", "Deployed", "Harvested" };
        var percents = new Object[3];
        var bars = new Object[3];
        for (int i = 0; i < 3; i++)
        {
            float y = -166f - i * 38f;
            Words(jobs[i], c, topLeft, new Vector2(24f, y), new Vector2(120f, 26f), 20f, textColor);
            RectTransform back = Node("Bar", c, topLeft, new Vector2(146f, y - 8f), new Vector2(250f, 9f));
            Picture(back, new Color(1f, 1f, 1f, 0.15f), pill);
            RectTransform fill = Fill(Node("Fill", back, middle, Vector2.zero, Vector2.zero));
            Picture(fill, leaf, pill);
            bars[i] = fill;
            percents[i] = Words("0%", c, topLeft, new Vector2(406f, y), new Vector2(70f, 26f), 20f, textColor, TextAlignmentOptions.TopRight, true);
        }
        Set(hud, "jobPercents", percents);
        Set(hud, "jobBars", bars);

        // Figures, top right.
        RectTransform f = Panel("Figures", play, topRight, new Vector2(-32f, -32f), new Vector2(300f, 144f));
        string[] labels = { "Time", "Requests served", "Straight rows" }, fields = { "clock", "requests", "straightness" };
        for (int i = 0; i < 3; i++)
        {
            Words(labels[i], f, topLeft, new Vector2(24f, -20f - i * 37f), new Vector2(170f, 28f), 20f, mutedColor);
            Set(hud, fields[i], Words("0", f, topRight, new Vector2(-24f, -19f - i * 37f), new Vector2(120f, 28f), 22f, textColor, TextAlignmentOptions.TopRight, true));
        }

        // Tractor, bottom right.
        RectTransform d = Panel("Tractor", play, bottomRight, new Vector2(-32f, 72f), new Vector2(400f, 168f));
        Set(hud, "speed", Words("0", d, topLeft, new Vector2(20f, -14f), new Vector2(96f, 76f), 66f, textColor, TextAlignmentOptions.TopRight, true));
        Words("km/h", d, topLeft, new Vector2(124f, -56f), new Vector2(70f, 28f), 20f, mutedColor);
        RectTransform g = Node("Gear", d, topRight, new Vector2(-24f, -24f), new Vector2(46f, 46f));
        Picture(g, new Color(1f, 1f, 1f, 0.13f), rounded);
        TextMeshProUGUI gear = Words("N", g, middle, Vector2.zero, new Vector2(46f, 46f), 26f, textColor, TextAlignmentOptions.Center, true);
        Set(hud, "gear", gear);
        Words("Gear", d, topRight, new Vector2(-82f, -36f), new Vector2(60f, 26f), 18f, mutedColor, TextAlignmentOptions.TopRight);
        Picture(Node("Rule", d, topLeft, new Vector2(24f, -92f), new Vector2(352f, 1.5f)), rule);
        Set(hud, "implementName", Words("No implement", d, topLeft, new Vector2(24f, -103f), new Vector2(230f, 28f), 21f, textColor, TextAlignmentOptions.TopLeft, true));
        Set(hud, "implementState", Words("", d, topRight, new Vector2(-24f, -104f), new Vector2(210f, 28f), 19f, mutedColor, TextAlignmentOptions.TopRight));
        Set(hud, "load", Words("", d, topLeft, new Vector2(24f, -131f), new Vector2(352f, 26f), 18f, mutedColor));

        // Field map, bottom left.
        RectTransform m = Panel("Field map", play, bottomLeft, new Vector2(32f, 72f), new Vector2(376f, 208f));
        RectTransform mapRect = Node("Map", m, middle, Vector2.zero, new Vector2(336f, 168f));
        var raw = mapRect.gameObject.AddComponent<RawImage>();
        raw.raycastTarget = false;
        Set(hud, "map", raw);
        var bugDots = new Object[5];
        for (int i = 0; i < 5; i++)
        {
            RectTransform dot = Node("Bug", mapRect, middle, Vector2.zero, new Vector2(15f, 15f), middle);
            dot.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Picture(dot, alarm, pill);
            bugDots[i] = dot;
        }
        Set(hud, "mapBugs", bugDots);
        RectTransform arrow = Node("Tractor", mapRect, middle, Vector2.zero, new Vector2(26f, 26f), middle);
        Picture(arrow, Color.white, mapArrowSprite);
        Set(hud, "mapArrow", arrow);

        // Prompt, bottom centre. The panel fits its text.
        RectTransform p = Node("Prompt", play, new Vector2(0.5f, 0f), new Vector2(0f, 84f), new Vector2(400f, 58f));
        Picture(p, panelColor, rounded);
        var layout = p.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(28, 28, 14, 14);
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = layout.childControlHeight = true;
        var fit = p.gameObject.AddComponent<ContentSizeFitter>();
        fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        TextMeshProUGUI promptText = Words("Prompt", p, middle, Vector2.zero, new Vector2(300f, 30f), 25f, textColor, TextAlignmentOptions.Center);
        promptText.textWrappingMode = TextWrappingModes.NoWrap;
        Set(hud, "promptPanel", p.gameObject);
        Set(hud, "prompt", promptText);

        // Short messages, top centre.
        RectTransform t = Node("Message", play, new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(560f, 54f));
        Picture(t, panelColor, rounded);
        var group = t.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        var toastLayout = t.gameObject.AddComponent<HorizontalLayoutGroup>();
        toastLayout.padding = new RectOffset(20, 26, 13, 13);
        toastLayout.spacing = 14f;
        toastLayout.childAlignment = TextAnchor.MiddleLeft;
        toastLayout.childForceExpandWidth = false;
        toastLayout.childControlWidth = toastLayout.childControlHeight = true;
        var toastFit = t.gameObject.AddComponent<ContentSizeFitter>();
        toastFit.horizontalFit = toastFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        RectTransform stripe = Node("Stripe", t, middle, Vector2.zero, new Vector2(7f, 26f));
        var stripeSize = stripe.gameObject.AddComponent<LayoutElement>();
        stripeSize.preferredWidth = 7f;
        stripeSize.preferredHeight = 26f;
        Set(hud, "toastStripe", Picture(stripe, leaf, pill));
        TextMeshProUGUI toastText = Words("Message", t, middle, Vector2.zero, new Vector2(500f, 28f), 21f, textColor, TextAlignmentOptions.Left);
        toastText.textWrappingMode = TextWrappingModes.NoWrap;
        Set(hud, "toast", toastText);
        Set(hud, "toastGroup", group);

        // Control line along the bottom.
        RectTransform line = Node("Controls", play, new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(1240f, 36f));
        Picture(line, new Color(panelColor.r, panelColor.g, panelColor.b, 0.6f), rounded);
        TextMeshProUGUI hint = Words("<b>W S</b>  drive      <b>A D</b>  steer      <b>F</b>  lower or raise      <b>E</b>  attach, unload      <b>C</b>  cab view      <b>Mouse</b>  look      <b>H</b>  horn      <b>R</b>  back to lane      <b>Esc</b>  pause",
            line, middle, Vector2.zero, new Vector2(1240f, 36f), 17f, textColor, TextAlignmentOptions.Center);
        hint.textWrappingMode = TextWrappingModes.NoWrap;
        Set(hud, "playPanels", play.gameObject);
    }

    static void BuildIntro(Hud hud, Transform root)
    {
        RectTransform p = Panel("Intro", root, new Vector2(0f, 0.5f), new Vector2(72f, 0f), new Vector2(660f, 850f));
        p.GetComponent<Image>().color = new Color(panelColor.r, panelColor.g, panelColor.b, 0.92f);
        Words("CONTRACT 07", p, topLeft, new Vector2(48f, -44f), new Vector2(560f, 28f), 20f, amber, TextAlignmentOptions.TopLeft, true);
        Words("Server Farm", p, topLeft, new Vector2(46f, -70f), new Vector2(580f, 84f), 68f, textColor, TextAlignmentOptions.TopLeft, true);
        Words("Field 7 has been growing legacy code since 2009. Plough it under, deploy a crop of servers, harvest them when their lights turn green, and haul the load to the data barn.",
            p, topLeft, new Vector2(48f, -168f), new Vector2(564f, 120f), 23f, textColor);
        Words("You are paid for requests served, with a bonus for straight rows and finishing on time. Keep an eye out for bugs: drive close to clear them. The job takes about five minutes.",
            p, topLeft, new Vector2(48f, -290f), new Vector2(564f, 100f), 20f, mutedColor);
        Picture(Node("Rule", p, topLeft, new Vector2(48f, -408f), new Vector2(564f, 1.5f)), rule);
        string[] keys = { "W  S", "A  D", "F", "E", "C", "Mouse", "R", "Esc" };
        string[] does = { "Drive, brake and reverse", "Steer", "Lower or raise the implement", "Attach at the shed, unload at the data barn", "Switch between chase and cab view", "Look around", "Put the tractor back on the lane if stuck", "Pause" };
        for (int i = 0; i < keys.Length; i++)
        {
            Words(keys[i], p, topLeft, new Vector2(48f, -430f - i * 36f), new Vector2(110f, 30f), 21f, amber, TextAlignmentOptions.TopLeft, true);
            Words(does[i], p, topLeft, new Vector2(168f, -430f - i * 36f), new Vector2(450f, 30f), 21f, textColor);
        }
        Set(hud, "startButton", PushButton("Start work", p, bottomLeft, new Vector2(48f, 44f), new Vector2(260f, 64f), true));
        Words("or press Enter", p, bottomLeft, new Vector2(330f, 60f), new Vector2(240f, 30f), 20f, mutedColor);
        Set(hud, "introPanel", p.gameObject);
    }

    static RectTransform Overlay(string name, Transform root)
    {
        RectTransform r = Fill(Node(name, root, middle, Vector2.zero, Vector2.zero));
        Picture(r, new Color(0.03f, 0.03f, 0.02f, 0.45f), null, true);
        return r;
    }

    static void BuildPause(Hud hud, Transform root)
    {
        RectTransform o = Overlay("Pause", root);
        RectTransform p = Panel("Panel", o, middle, Vector2.zero, new Vector2(440f, 470f));
        p.GetComponent<Image>().color = new Color(panelColor.r, panelColor.g, panelColor.b, 0.95f);
        Words("Paused", p, topLeft, new Vector2(40f, -34f), new Vector2(360f, 56f), 42f, textColor, TextAlignmentOptions.TopLeft, true);
        string[] labels = { "Resume", "Hand in the contract now", "Restart", "Quit" }, fields = { "resumeButton", "handInButton", "restartButton", "quitButton" };
        for (int i = 0; i < 4; i++) Set(hud, fields[i], PushButton(labels[i], p, topLeft, new Vector2(40f, -112f - i * 80f), new Vector2(360f, 64f), i == 0));
        Set(hud, "pausePanel", o.gameObject);
        o.gameObject.SetActive(false);
    }

    static void BuildSummary(Hud hud, Transform root)
    {
        RectTransform o = Overlay("Summary", root);
        RectTransform p = Panel("Panel", o, middle, Vector2.zero, new Vector2(980f, 640f));
        p.GetComponent<Image>().color = new Color(panelColor.r, panelColor.g, panelColor.b, 0.95f);
        Words("CONTRACT 07 COMPLETE", p, topLeft, new Vector2(52f, -44f), new Vector2(500f, 28f), 20f, amber, TextAlignmentOptions.TopLeft, true);
        Set(hud, "verdictText", Words("Verdict", p, topLeft, new Vector2(52f, -76f), new Vector2(660f, 84f), 30f, textColor, TextAlignmentOptions.TopLeft, true));
        RectTransform badge = Node("Grade", p, topRight, new Vector2(-52f, -44f), new Vector2(150f, 130f));
        Picture(badge, amber, rounded);
        Set(hud, "gradeText", Words("A", badge, middle, Vector2.zero, new Vector2(150f, 130f), 84f, new Color(0.10f, 0.08f, 0.04f), TextAlignmentOptions.Center, true));

        TextMeshProUGUI Column(string text, Vector2 at, float width, Color color, TextAlignmentOptions align, bool bold)
        {
            TextMeshProUGUI t = Words(text, p, topLeft, at, new Vector2(width, 270f), 23f, color, align, bold);
            t.lineSpacing = 42f;
            return t;
        }
        Picture(Node("Rule", p, topLeft, new Vector2(52f, -200f), new Vector2(876f, 1.5f)), rule);
        Column("Field deployed\nYield delivered\nStraight rows\nTime\nBugs cleared\nRequests served", new Vector2(52f, -226f), 240f, mutedColor, TextAlignmentOptions.TopLeft, false);
        Set(hud, "summaryValues", Column("0", new Vector2(262f, -226f), 180f, textColor, TextAlignmentOptions.TopRight, true));
        Set(hud, "payLabels", Column("Requests, $0.50 per 1,000\nStraight rows bonus\nOn-time bonus", new Vector2(520f, -226f), 300f, mutedColor, TextAlignmentOptions.TopLeft, false));
        Set(hud, "payValues", Column("0", new Vector2(788f, -226f), 140f, textColor, TextAlignmentOptions.TopRight, true));
        Picture(Node("Rule", p, topLeft, new Vector2(520f, -366f), new Vector2(408f, 1.5f)), rule);
        Words("Paid", p, topLeft, new Vector2(520f, -388f), new Vector2(160f, 60f), 28f, textColor, TextAlignmentOptions.TopLeft, true);
        Set(hud, "payTotal", Words("$0", p, topLeft, new Vector2(648f, -376f), new Vector2(280f, 64f), 48f, amber, TextAlignmentOptions.TopRight, true));
        Set(hud, "againButton", PushButton("Work it again", p, bottomLeft, new Vector2(52f, 44f), new Vector2(280f, 64f), true));
        Set(hud, "summaryQuitButton", PushButton("Quit", p, bottomLeft, new Vector2(352f, 44f), new Vector2(160f, 64f), false));
        Set(hud, "summaryPanel", o.gameObject);
        o.gameObject.SetActive(false);
    }
}
