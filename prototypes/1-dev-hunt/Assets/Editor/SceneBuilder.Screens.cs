using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

// Everything flat: the programs on the monitor, the messages on the second one, the HUD and the menus.
// Positions are in pixels from the top-left corner of the parent, like in most paint programs.
public static partial class SceneBuilder
{
    static readonly Color Ink = Hex("#0b1311"), Panel = Hex("#14201c"), PanelLight = Hex("#24352f"), Cream = Hex("#d3ded5"), Soft = Hex("#85998f"), Amber = Hex("#ffbd5c"), Leaf = Hex("#78e199"), Alarm = Hex("#ff6152");

    // ---------- helpers ----------

    static RectTransform Area(string name, Transform parent, float x, float y, float w, float h)
    {
        var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
        r.anchoredPosition = new Vector2(x, -y);
        r.sizeDelta = new Vector2(w, h);
        return r;
    }

    static Image Fill(string name, Transform parent, float x, float y, float w, float h, Color color, float corner = 0)
    {
        Image i = Area(name, parent, x, y, w, h).gameObject.AddComponent<Image>();
        i.color = color;
        i.raycastTarget = false;
        if (corner > 0) { i.sprite = panelSprite; i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 17f / corner; }
        return i;
    }

    static Image Bar(string name, Transform parent, float x, float y, float w, float h, Color color)
    {
        Fill(name + " back", parent, x, y, w, h, new Color(1, 1, 1, 0.12f));
        Image i = Fill(name, parent, x, y, w, h, color);
        i.sprite = squareSprite;
        i.type = Image.Type.Filled;
        i.fillMethod = Image.FillMethod.Horizontal;
        return i;
    }

    static TextMeshProUGUI Label(string name, Transform parent, float x, float y, float w, float h, string text, float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.TopLeft, TMP_FontAsset font = null, bool wrap = false)
    {
        var t = Area(name, parent, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        if (align == default) align = TextAlignmentOptions.TopLeft;
        t.font = font ?? uiFont;
        t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
        t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }

    static Button Push(string name, Transform parent, float x, float y, float w, float h, Color color, string text, float size, Color textColor, out TextMeshProUGUI label)
    {
        Image i = Fill(name, parent, x, y, w, h, color, 9);
        i.raycastTarget = true;
        Button b = i.gameObject.AddComponent<Button>();
        ColorBlock c = b.colors;
        c.normalColor = new Color(0.88f, 0.88f, 0.88f); c.highlightedColor = Color.white; c.pressedColor = new Color(0.7f, 0.7f, 0.7f); c.selectedColor = c.normalColor; c.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.7f); c.fadeDuration = 0.06f;
        b.colors = c;
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        label = Label("Label", i.transform, 0, 0, w, h, text, size, textColor, TextAlignmentOptions.Center, uiBold);
        return b;
    }

    static RectTransform WorldScreen(string name, Transform parent, Vector3 pos, float width, float height, float metresWide, Color back)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = player.view;
        canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1;
        var rect = (RectTransform)go.transform;
        rect.sizeDelta = new Vector2(width, height);
        rect.localScale = Vector3.one * (metresWide / width);
        rect.localPosition = pos;
        go.AddComponent<GraphicRaycaster>();
        Fill("Background", rect, 0, 0, width, height, back);
        return rect;
    }

    // ---------- the main monitor, 1280 x 720 ----------

    static Computer BuildMonitorScreen()
    {
        Transform monitor = GameObject.Find("House/Desk/On the desk/Monitor").transform;
        RectTransform s = WorldScreen("Screen", monitor, V(0, 0.285f, 0.0015f), 1280, 720, 0.762f, Ink);
        var pc = s.gameObject.AddComponent<Computer>();
        pc.game = game;
        pc.mainScreen = s.GetComponent<Canvas>();
        pc.screenOff = Put("Screen off", monitor, MeshFactory.Sheet(0.762f, 0.43f), "ScreenOff", V(0, 0.285f, 0.0010f), default, false).gameObject;
        pc.glow = Lamp("Screen glow", monitor, V(0, 0.32f, -0.06f), LightType.Spot, new Color(0.55f, 0.95f, 0.80f), 1.5f, 3.8f);
        pc.glow.transform.localRotation = Quaternion.Euler(4, 180, 0); pc.glow.spotAngle = 150; pc.glow.innerSpotAngle = 40;

        // The bar along the top.
        Fill("Top bar", s, 0, 0, 1280, 48, Hex("#101b18"));
        pc.clock = Label("Clock", s, 20, 0, 100, 48, "01:00", 25, Cream, TextAlignmentOptions.Left, uiBold);
        pc.ledgerTab = Push("Ledger tab", s, 130, 6, 190, 36, Color.white, "F1  Ledger", 20, Cream, out _);
        pc.houseTab = Push("House tab", s, 330, 6, 260, 36, Color.white, "F2  House and cameras", 20, Cream, out _);
        Label("Leave", s, 612, 0, 260, 48, "Tab  screen off, stand up", 19, Soft, TextAlignmentOptions.Left);
        Label("Battery", s, 890, 0, 80, 48, "Battery", 19, Soft, TextAlignmentOptions.Left);
        pc.batteryBar = Bar("Battery", s, 968, 18, 130, 12, Leaf);
        pc.batteryText = Label("Battery text", s, 1106, 0, 60, 48, "100%", 21, Cream, TextAlignmentOptions.Left, uiBold);
        pc.mainsText = Label("Mains", s, 1160, 0, 104, 48, "charging", 18, Soft, TextAlignmentOptions.Right);

        // The bar along the bottom: what is going wrong right now.
        Fill("Alert bar", s, 0, 648, 1280, 72, Hex("#101b18"));
        pc.calmText = Label("Calm", s, 24, 648, 900, 72, "No alerts.", 20, Soft, TextAlignmentOptions.Left);
        Label("F3", s, 1130, 648, 130, 72, "F3  open alert", 19, Soft, TextAlignmentOptions.Right);
        pc.alertButtons = new Button[3]; pc.alertTexts = new TextMeshProUGUI[3];
        for (int i = 0; i < 3; i++) pc.alertButtons[i] = Push("Alert " + (i + 1), s, 20 + i * 366, 658, 354, 52, Color.white, "", 21, Color.white, out pc.alertTexts[i]);

        RectTransform[] pages = new RectTransform[5];
        string[] names = { "Ledger page", "House page", "Trace page", "Lock page", "Breaker page" };
        for (int i = 0; i < 5; i++) pages[i] = Area(names[i], s, 0, 48, 1280, 600);
        pc.pages = System.Array.ConvertAll(pages, p => p.gameObject);
        pc.ledger = BuildLedgerPage(pages[0]);
        pc.housePage = BuildHousePage(pages[1]);
        pc.trace = BuildTracePage(pages[2]);
        pc.locks = BuildLockPage(pages[3]);
        pc.breaker = BuildBreakerPage(pages[4]);
        for (int i = 1; i < 5; i++) pages[i].gameObject.SetActive(false);
        return pc;
    }

    static LedgerApp BuildLedgerPage(RectTransform p)
    {
        var a = p.gameObject.AddComponent<LedgerApp>();
        a.game = game;
        a.parts = NightText.LedgerParts;
        const int count = 14;
        const float rowH = 40, left = 890;
        a.rows = new TextMeshProUGUI[count]; a.rowBacks = new Image[count];
        for (int i = 0; i < count; i++)
        {
            a.rowBacks[i] = Fill("Row " + (i + 1), p, 0, 18 + i * rowH, left, rowH, Color.clear);
            Label("Number", a.rowBacks[i].transform, 0, 0, 50, rowH, (i + 1).ToString(), 18, Hex("#43544c"), TextAlignmentOptions.Right, codeFont);
            a.rows[i] = Label("Text", a.rowBacks[i].transform, 70, 0, left - 80, rowH, "", 23, Color.white, TextAlignmentOptions.Left, codeFont);
        }
        Image closed = Fill("Sealed", p, 90, 180, 700, 200, Panel, 12);
        a.sealedText = Label("Text", closed.transform, 40, 0, 620, 200, "", 27, Cream, TextAlignmentOptions.Center, null, true);
        a.sealedPanel = closed.gameObject;

        Fill("Side", p, left, 0, 1280 - left, 600, Panel);
        Transform side = Area("Side panel", p, left + 28, 0, 334, 600);
        Label("Heading", side, 0, 26, 334, 34, "Ledger for Wren", 26, Cream, default, uiBold);
        a.partText = Label("Part", side, 0, 74, 200, 30, "Part 1 of 3", 21, Soft);
        a.partDots = new Image[3];
        for (int i = 0; i < 3; i++) { a.partDots[i] = Fill("Dot", side, 238 + i * 34, 78, 22, 22, Soft); a.partDots[i].sprite = circleSprite; }
        a.percentText = Label("Percent", side, 0, 120, 334, 80, "0%", 64, Leaf, default, uiBold);
        a.bar = Bar("Progress", side, 0, 208, 334, 12, Leaf);
        a.statusText = Label("Status", side, 0, 244, 334, 110, "", 21, Cream, default, null, true);
        Label("Rewards", side, 0, 376, 334, 200, "Part 1  opens the bread tin (ammo)\nPart 2  fills the house battery\nPart 3  sends a patrol to you", 19, Soft).lineSpacing = 28;
        return a;
    }

    static HousePage BuildHousePage(RectTransform p)
    {
        var h = p.gameObject.AddComponent<HousePage>();
        h.game = game; h.cameras = cctv;
        h.frames = new Image[4]; h.motionTexts = new TextMeshProUGUI[4]; h.noSignal = new GameObject[4];
        const float w = 442, ht = 249;
        for (int i = 0; i < 4; i++)
        {
            float x = 14 + i % 2 * (w + 14), y = 14 + i / 2 * (ht + 40);
            h.frames[i] = Fill("Frame " + cctv.labels[i], p, x - 4, y - 4, w + 8, ht + 38, PanelLight, 4);
            RawImage feed = Area("Feed " + cctv.labels[i], p, x, y, w, ht).gameObject.AddComponent<RawImage>();
            feed.texture = feeds[i]; feed.raycastTarget = false;
            Label("Name", p, x + 6, y + ht, 260, 32, "CAM " + (i + 1) + "  " + cctv.labels[i], 19, Cream, TextAlignmentOptions.Left, uiBold);
            h.motionTexts[i] = Label("Motion", p, x + w - 166, y + ht, 160, 32, "", 19, Color.white, TextAlignmentOptions.Right, uiBold);
            Image dead = Fill("No signal", p, x, y, w, ht, Hex("#070a09"));
            Label("Text", dead.transform, 0, 0, w, ht, "NO POWER", 30, Alarm, TextAlignmentOptions.Center, uiBold);
            h.noSignal[i] = dead.gameObject;
        }

        const float mx = 936, mw = 330;
        h.rows = new HousePage.MachineRow[house.machines.Length];
        for (int i = 0; i < h.rows.Length; i++)
        {
            House.MachineSetup m = house.machines[i];
            var row = h.rows[i] = new HousePage.MachineRow();
            row.button = Push(m.label, p, mx, 12 + i * 82, mw, 74, Hex("#2b4239"), "", 20, Cream, out TextMeshProUGUI unused);
            Object.DestroyImmediate(unused.gameObject);
            Transform t = row.button.transform;
            row.cooldown = Fill("Cooldown", t, 0, 69, mw, 5, Amber); row.cooldown.sprite = squareSprite; row.cooldown.type = Image.Type.Filled; row.cooldown.fillMethod = Image.FillMethod.Horizontal; row.cooldown.fillAmount = 0;
            Label("Key", t, 14, 0, 26, 70, (i + 1).ToString(), 27, Amber, TextAlignmentOptions.Left, uiBold);
            Label("Name", t, 44, 9, 200, 28, m.label, 21, Cream, TextAlignmentOptions.TopLeft, uiBold);
            Label("Effect", t, 44, 38, 280, 26, m.effect, 17.5f, Soft);
            row.state = Label("State", t, mw - 142, 9, 130, 28, "", 19, Leaf, TextAlignmentOptions.TopRight, uiBold);
        }
        return h;
    }

    static void TaskHeading(RectTransform p, string title, string text)
    {
        Fill("Back", p, 60, 24, 1160, 552, Panel, 14); Fill("Accent", p, 100, 58, 60, 6, Alarm);
        Label("Title", p, 100, 74, 1000, 56, title, 40, Cream, default, uiBold);
        Label("Text", p, 100, 130, 1060, 70, text, 23, Hex("#a9bab0"), default, null, true);
    }

    static TraceTask BuildTracePage(RectTransform p)
    {
        var t = p.gameObject.AddComponent<TraceTask>();
        t.game = game;
        TaskHeading(p, "Someone is tracing you", "Bounce the line through all six relays. Click them from the lowest ping to the highest.");
        t.relays = new Button[6]; t.pings = new TextMeshProUGUI[6];
        for (int i = 0; i < 6; i++) t.relays[i] = Push("Relay " + (i + 1), p, 130 + i % 3 * 350, 210 + i / 3 * 126, 320, 106, Color.white, "0 ms", 38, Color.white, out t.pings[i]);
        t.bar = Bar("Trace", p, 130, 488, 1020, 16, Alarm);
        t.status = Label("Status", p, 130, 514, 1020, 36, "", 23, Alarm, TextAlignmentOptions.TopLeft, uiBold);
        return t;
    }

    static LockTask BuildLockPage(RectTransform p)
    {
        var t = p.gameObject.AddComponent<LockTask>();
        t.game = game;
        TaskHeading(p, "Door lock is dead", "Type the recovery code exactly as shown. One wrong key and it starts over.");
        t.title = Label("Which", p, 100, 206, 1060, 36, "", 24, Amber, default, uiBold);
        Fill("Code back", p, 100, 262, 1080, 150, Ink, 10);
        t.code = Label("Code", p, 100, 262, 1080, 150, "", 88, Cream, TextAlignmentOptions.Center, codeFont);
        t.code.characterSpacing = 22;
        t.note = Label("Note", p, 100, 440, 1060, 40, "", 23, Soft);
        return t;
    }

    static BreakerTask BuildBreakerPage(RectTransform p)
    {
        var t = p.gameObject.AddComponent<BreakerTask>();
        t.game = game;
        TaskHeading(p, "The power is out", "Bring the three phases back. Press Space while the needle is in the green. A miss costs one.");
        t.track = Fill("Track", p, 130, 280, 1020, 84, Ink, 8).rectTransform;
        t.green = Fill("Green", t.track, 300, 0, 170, 84, new Color(0.30f, 0.72f, 0.45f, 0.85f)).rectTransform;
        t.needle = Fill("Needle", t.track, 0, -10, 8, 104, Cream).rectTransform;
        t.phaseLights = new Image[3];
        for (int i = 0; i < 3; i++) t.phaseLights[i] = Fill("Phase " + (i + 1), p, 130 + i * 110, 420, 92, 26, Soft, 6);
        t.note = Label("Note", p, 480, 412, 600, 40, "", 24, Cream, TextAlignmentOptions.Left, uiBold);
        return t;
    }

    // ---------- second monitor, 420 x 740 ----------

    static MessagesScreen BuildMessagesScreen()
    {
        Transform monitor = GameObject.Find("House/Desk/On the desk/Second monitor").transform;
        RectTransform s = WorldScreen("Screen", monitor, V(0, 0.285f, 0.0035f), 420, 740, 0.246f, Ink);
        var m = s.gameObject.AddComponent<MessagesScreen>();
        m.game = game;
        game.computer.sideScreen = s.GetComponent<Canvas>();
        game.computer.sideGlow = Lamp("Side glow", monitor, V(0, 0.3f, -0.05f), LightType.Point, new Color(0.55f, 0.95f, 0.80f), 0.12f, 1.4f);
        Fill("Contact back", s, 14, 14, 392, 330, Panel, 10);
        Label("Contact", s, 34, 28, 350, 40, "Wren", 31, Amber, default, uiBold);
        m.contactText = Label("Message", s, 34, 76, 354, 260, "", 27, Cream, default, null, true);
        Label("House log", s, 34, 366, 350, 40, "House log", 27, Soft, default, uiBold);
        m.logText = Label("Log", s, 34, 408, 366, 324, "", 21.5f, Cream, default, null, true);
        m.logText.overflowMode = TextOverflowModes.Truncate;
        return m;
    }

    // ---------- HUD and menus, 1600 x 900 ----------

    static RectTransform Anchored(RectTransform r, Vector2 corner, Vector2 offset)
    {
        r.anchorMin = r.anchorMax = r.pivot = corner;
        r.anchoredPosition = offset;
        return r;
    }

    static Image FullScreen(string name, Transform parent, Color color)
    {
        Image i = Fill(name, parent, 0, 0, 0, 0, color);
        Stretch(i.rectTransform);
        return i;
    }

    static Hud BuildHud()
    {
        var go = new GameObject("HUD", typeof(RectTransform));
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.matchWidthOrHeight = 1;
        go.AddComponent<GraphicRaycaster>();
        var h = go.AddComponent<Hud>();
        h.game = game;
        h.story = NightText.Story;
        Color glass = new Color(0.02f, 0.03f, 0.03f, 0.62f);
        Vector2 middle = Vector2.one * 0.5f, bottom = new Vector2(0.5f, 0), top = new Vector2(0.5f, 1);

        h.hurtEdge = FullScreen("Hurt", go.transform, Color.clear);
        h.hurtEdge.sprite = edgeSprite;

        RectTransform play = Area("Play", go.transform, 0, 0, 0, 0);
        Stretch(play);
        h.playPanel = play.gameObject;

        h.goalText = Label("Goal", play, 26, 18, 700, 30, "", 19, new Color(0.83f, 0.88f, 0.84f, 0.85f), TextAlignmentOptions.TopLeft, uiBold);
        h.toastText = Label("Toast", play, 0, 0, 1200, 60, "", 34, Cream, TextAlignmentOptions.Center, uiBold);
        Anchored(h.toastText.rectTransform, top, new Vector2(0, -90));

        Image ammo = Fill("Ammo", play, 0, 0, 150, 74, glass, 12);
        Anchored(ammo.rectTransform, new Vector2(1, 0), new Vector2(-26, 24));
        h.ammoText = Label("Loaded", ammo.transform, 14, 0, 60, 74, "6", 50, Cream, TextAlignmentOptions.Left, uiBold);
        h.spareText = Label("Spare", ammo.transform, 70, 8, 66, 66, "+ 3", 25, Soft, TextAlignmentOptions.Right, uiBold);
        h.ammoPanel = ammo.gameObject;

        Image health = Fill("Health", play, 0, 0, 220, 40, glass, 10);
        Anchored(health.rectTransform, new Vector2(1, 0), new Vector2(-26, 106));
        Label("Label", health.transform, 14, 0, 60, 40, "Hurt", 18, Cream, TextAlignmentOptions.Left, uiBold);
        h.healthBar = Bar("Bar", health.transform, 70, 15, 134, 10, Alarm);
        h.healthPanel = health.gameObject;

        Image prompt = Fill("Prompt", play, 0, 0, 480, 46, glass, 12);
        Anchored(prompt.rectTransform, middle, new Vector2(0, -110));
        h.promptText = Label("Text", prompt.transform, 0, 0, 480, 46, "", 21, Cream, TextAlignmentOptions.Center);
        h.promptPanel = prompt.gameObject;

        Image cross = Fill("Crosshair", play, 0, 0, 5, 5, new Color(1, 1, 1, 0.65f));
        cross.sprite = circleSprite;
        Anchored(cross.rectTransform, middle, Vector2.zero);
        h.crosshair = cross.gameObject;

        h.subtitleBack = Fill("Subtitle back", play, 0, 0, 960, 74, Color.clear, 10);
        Anchored(h.subtitleBack.rectTransform, bottom, new Vector2(0, 56));
        h.subtitleText = Label("Subtitle", h.subtitleBack.transform, 24, 0, 912, 74, "", 22, Cream, TextAlignmentOptions.Center, null, true);

        h.hintText = Label("Hint", play, 0, 0, 1100, 30, "", 16.5f, new Color(0.83f, 0.88f, 0.84f, 0.6f), TextAlignmentOptions.Center);
        Anchored(h.hintText.rectTransform, bottom, new Vector2(0, 14));
        h.hintPanel = h.hintText.gameObject;

        h.fade = FullScreen("Fade", go.transform, Color.black);
        h.fade.gameObject.SetActive(false);

        // Title.
        Image title = FullScreen("Title", go.transform, new Color(0.01f, 0.015f, 0.02f, 0.45f));
        h.titlePanel = title.gameObject;
        Transform box = Fill("Box", title.transform, 0, 0, 720, 720, new Color(0.015f, 0.022f, 0.022f, 0.90f), 16).transform;
        Anchored((RectTransform)box, new Vector2(0, 0.5f), new Vector2(70, 0));
        Label("Name", box, 48, 34, 620, 96, "Dev Hunt", 76, Cream, default, uiBold);
        Label("Goal", box, 48, 138, 620, 90, "Send the ledger from your computer. Keep the Tollmen out while you do it. Survive three waves.", 23, Hex("#a9bab0"), default, null, true);
        string[,] controls =
        {
            { "E", "sit at the computer, use doors and things" }, { "Any letters", "decrypt the ledger while you sit" }, { "F1, F2, F3", "ledger, cameras and machines, open an alert" }, { "Tab", "switch the screen off and stand up" },
            { "WASD, mouse", "move and look. Shift runs, C crouches" }, { "Mouse buttons", "right aims, left shoots. R reloads" }, { "F", "torch. It shows you to them too" }
        };
        for (int i = 0; i < controls.GetLength(0); i++)
        {
            Label("Key", box, 48, 246 + i * 37, 170, 32, controls[i, 0], 20, Amber, default, uiBold);
            Label("What", box, 224, 246 + i * 37, 460, 32, controls[i, 1], 20, Cream);
        }
        Label("Tip", box, 48, 524, 620, 90, "They search with torches. Crouched in a dark corner, away from the beam, they can walk right past you. Listen: walls make footsteps sound dull.", 19, Soft, default, null, true);
        h.startButton = Push("Start", box, 48, 624, 260, 58, Amber, "Go home", 24, Ink, out _);

        // Story: text on black.
        Image story = FullScreen("Story", go.transform, Color.black);
        h.storyPanel = story.gameObject;
        h.storyText = Label("Text", story.transform, 0, 0, 1000, 400, "", 33, Hex("#cbd5cd"), TextAlignmentOptions.Center, null, true);
        Anchored(h.storyText.rectTransform, middle, new Vector2(0, 20)); h.storyText.lineSpacing = 14;
        TextMeshProUGUI skip = Label("Skip", story.transform, 0, 0, 700, 30, "Click or Enter: next     Esc: skip", 18, Soft, TextAlignmentOptions.Center);
        Anchored(skip.rectTransform, bottom, new Vector2(0, 40));

        // Result.
        RectTransform result = Area("Result", go.transform, 0, 0, 900, 640);
        Anchored(result, middle, Vector2.zero);
        h.resultPanel = result.gameObject;
        h.resultTitle = Label("Title", result, 0, 30, 900, 90, "", 66, Cream, TextAlignmentOptions.Top, uiBold);
        h.resultLine = Label("Line", result, 60, 130, 780, 70, "", 24, Hex("#a9bab0"), TextAlignmentOptions.Top, null, true);
        h.resultNames = Label("Names", result, 200, 224, 280, 260, "", 24, Soft); h.resultNames.lineSpacing = 24;
        h.resultValues = Label("Values", result, 480, 224, 220, 260, "", 24, Cream, TextAlignmentOptions.TopRight, uiBold); h.resultValues.lineSpacing = 24;
        h.againButton = Push("Again", result, 190, 530, 250, 58, Amber, "Try again", 23, Ink, out _);
        h.leaveButton = Push("Leave", result, 460, 530, 250, 58, PanelLight, "Quit", 23, Cream, out _);

        // Pause.
        Image pause = FullScreen("Pause", go.transform, new Color(0, 0, 0, 0.65f));
        pause.raycastTarget = true;
        Image pbox = Fill("Box", pause.transform, 0, 0, 360, 330, new Color(0.03f, 0.045f, 0.045f, 0.97f), 18);
        Anchored(pbox.rectTransform, middle, Vector2.zero);
        Label("Title", pbox.transform, 0, 28, 360, 50, "Paused", 36, Cream, TextAlignmentOptions.Top, uiBold);
        h.resumeButton = Push("Resume", pbox.transform, 50, 98, 260, 54, Amber, "Resume", 21, Ink, out _);
        h.restartButton = Push("Restart", pbox.transform, 50, 166, 260, 54, PanelLight, "Restart the night", 21, Cream, out _);
        h.quitButton = Push("Quit", pbox.transform, 50, 234, 260, 54, PanelLight, "Quit", 21, Cream, out _);
        h.pausePanel = pause.gameObject;

        // In the editor only the title shows. The Hud script does the same when the game starts.
        story.gameObject.SetActive(false); result.gameObject.SetActive(false); pause.gameObject.SetActive(false);
        return h;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.pivot = Vector2.one * 0.5f;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }
}
