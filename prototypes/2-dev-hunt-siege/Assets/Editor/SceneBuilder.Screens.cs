using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Everything flat: the two computer screens, the HUD and the menus.
// Positions are in pixels from the top-left corner of the parent, like in most paint programs.
public static partial class SceneBuilder
{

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

    // ---------- the computer desk ----------

    static HouseScreen houseScreen;
    static readonly Color Back = Hex("#0b1210"), Line = Hex("#17231f"), Text1 = Hex("#d9e8de"), Text2 = Hex("#8fb7a0"), Orange = Hex("#ffb05a");

    static void BuildComputer()
    {
        Transform d = Group("Control desk", house, V(-3.7f, Cellar, -3.02f), 180);       // local +z points at the wall behind the monitors
        Table2(d);
        Transform left = Monitor(d, V(-0.345f, 1.09f, 0.10f), -9), right = Monitor(d, V(0.345f, 1.09f, 0.10f), 9);

        // Keyboard, mouse, mug, notes, radio scanner.
        Box("Keyboard", d, V(-0.05f, 0.765f, -0.24f), V(0.44f, 0.022f, 0.14f), "SoftBlack", 0.006f);
        for (int r = 0; r < 4; r++) for (int k = 0; k < 13; k++) Box("Key", d, V(-0.05f + (k - 6) * 0.032f, 0.781f, -0.195f - r * 0.031f), V(0.027f, 0.012f, 0.026f), (r * 13 + k) % 17 == 3 ? "Yellow" : "Grey", 0.003f);
        Box("Mouse", d, V(0.31f, 0.772f, -0.25f), V(0.06f, 0.034f, 0.1f), "SoftBlack", 0.016f);
        Cyl("Mug", d, V(-0.62f, 0.752f, -0.12f), 0.04f, 0.095f, "Red");
        Box("Scanner", d, V(0.80f, 0.80f, 0.14f), V(0.2f, 0.10f, 0.14f), "GunMetal", 0.01f, V(0, 18, 0));
        Put("Aerial", d, MeshFactory.Tube("aerial", 0.003f, 5, V(0.86f, 0.84f, 0.15f), V(0.92f, 1.36f, 0.17f)), "Steel", Vector3.zero);
        Box("Notes", d, V(-0.45f, 0.754f, -0.27f), V(0.15f, 0.004f, 0.21f), "Paper", 0.001f, V(0, 12, 0));

        // Chair.
        Transform chair = Group("Desk chair", house, Vector3.zero);
        Box("Seat", chair, V(0, 0.47f, 0), V(0.5f, 0.09f, 0.48f), "SoftBlack", 0.04f); Box("Back", chair, V(0, 0.82f, -0.25f), V(0.46f, 0.56f, 0.08f), "SoftBlack", 0.035f, V(-8, 0, 0));
        Cyl("Post", chair, V(0, 0.08f, 0), 0.028f, 0.36f, "Steel");
        for (int i = 0; i < 5; i++) Box("Foot", chair, Quaternion.Euler(0, i * 72, 0) * V(0, 0.07f, 0.16f), V(0.045f, 0.03f, 0.32f), "Black", 0.01f, V(0, i * 72, 0));
        player.chair = chair;
        player.chairTucked = Group("Chair tucked", d, V(0, 0, -0.62f)); player.chairPulledOut = Group("Chair pulled out", d, V(0.35f, 0, -0.95f), 28);
        player.seatView = Group("Seat view", d, V(0.045f, 1.11f, -0.80f));
        player.standSpot = Group("Stand spot", d, V(0, 0, -1.55f), 180);
        chair.SetPositionAndRotation(player.chairPulledOut.position, player.chairPulledOut.rotation);
        Transform seat = Group("Seat", d, V(0, 0.95f, -0.3f));
        var s = seat.gameObject.AddComponent<DeskSeat>();
        s.focusPoint = seat;
        usable.Add(s);
        player.interactables = usable.ToArray();

        // The monitors are the main light in the room.
        Light glow = Lamp("Monitor glow", d, V(0, 1.15f, -0.12f), LightType.Spot, new Color(0.62f, 0.95f, 0.82f), 6f, 6.5f, true);
        glow.transform.localRotation = Quaternion.Euler(12, 180, 0); glow.spotAngle = 140; glow.innerSpotAngle = 50;
        houseLights.Add(glow);
        game.power.houseLights = houseLights.ToArray();
        game.power.bulbs = bulbs.ToArray(); game.power.deadBulb = M("ScreenOff");
        sound.computerSpeaker = Speaker(d, V(0.7f, 0.4f, 0), 7);

        BuildTaskScreen(left);
        BuildHouseScreen(right);
    }

    static void Table2(Transform d)
    {
        Box("Top", d, V(0, 0.73f, 0), V(1.9f, 0.04f, 0.8f), "PaleWood", 0.008f);
        foreach (int x in new[] { -1, 1 }) { Box("Leg", d, V(x * 0.88f, 0.355f, 0), V(0.05f, 0.71f, 0.72f), "Trim"); }
        Solid(d, V(0, 0.38f, 0), V(1.9f, 0.76f, 0.8f));
        Box("Computer", d, V(0.62f, 0.24f, 0.1f), V(0.2f, 0.46f, 0.44f), "Black", 0.01f);
        Put("Power light", d, MeshFactory.Box(V(0.01f, 0.01f, 0.006f), 0.002f), "LampOn", V(0.62f, 0.4f, -0.122f), default, false);
    }

    static Transform Monitor(Transform d, Vector3 pos, float turn)
    {
        Transform m = Group("Monitor", d, pos, turn);
        Box("Case", m, V(0, 0, 0.028f), V(0.68f, 0.55f, 0.05f), "Black", 0.012f);
        Box("Back", m, V(0, 0, 0.07f), V(0.4f, 0.32f, 0.06f), "Black", 0.02f);
        Box("Neck", m, V(0, -0.27f, 0.07f), V(0.07f, 0.24f, 0.04f), "SoftBlack"); Box("Foot", m, V(0, -0.345f, 0.04f), V(0.28f, 0.018f, 0.2f), "SoftBlack", 0.008f);
        return m;
    }

    static GameObject DeadScreen(Transform s)
    {
        Image i = Fill("No power", s, 0, 0, 1000, 800, Hex("#020303"));
        Label("Text", i.transform, 0, 300, 1000, 200, "NO POWER\n<size=60%>running on the last of the battery\nrestart the generator: upstairs, utility room\nTab to stand up</size>", 46, Hex("#d8604c"), TextAlignmentOptions.Center, codeFont);
        i.gameObject.SetActive(false);
        return i.gameObject;
    }

    // ---------- left monitor: tools ----------

    static void BuildTaskScreen(Transform monitor)
    {
        RectTransform root = WorldScreen("Tools screen", monitor, V(0, 0, 0.0015f), 1000, 800, 0.65f, Back);
        var ts = root.gameObject.AddComponent<TaskScreen>();
        ts.game = game; game.taskScreen = ts;
        RectTransform s = Area("On", root, 0, 0, 1000, 800);
        ts.liveScreen = s.gameObject; ts.deadScreen = DeadScreen(root);

        Fill("Top bar", s, 0, 0, 1000, 58, Line);
        Label("Name", s, 24, 0, 300, 58, "keep.sh", 30, Orange, TextAlignmentOptions.Left, codeFont);
        ts.clockText = Label("Clock", s, 210, 0, 560, 58, "", 25, Text1, TextAlignmentOptions.Left, uiBold);
        ts.readyButton = Push("Ready", s, 790, 8, 194, 42, Hex("#6d3a1c"), "Ready: attack now", 20, Text1, out _);

        string[] names = { "SCRIPTS", "CAMERAS", "RADIO", "POWER" };
        ts.tabs = new Button[4]; ts.tabLabels = new TextMeshProUGUI[4]; ts.pages = new GameObject[4];
        for (int i = 0; i < 4; i++)
        {
            ts.tabs[i] = Push(names[i] + " tab", s, 16 + i * 244, 70, 236, 50, Color.white, names[i], 25, Text1, out ts.tabLabels[i]);
            ts.pages[i] = Area(names[i], s, 0, 130, 1000, 480).gameObject;
        }
        ScriptsPage(ts, ts.pages[0].transform);
        CamerasPage(ts, ts.pages[1].transform);
        RadioPage(ts, ts.pages[2].transform);
        PowerPage(ts, ts.pages[3].transform);

        Fill("Log back", s, 16, 624, 968, 162, Hex("#070c0b"), 8);
        ts.logText = Label("Log", s, 32, 632, 940, 150, "", 21, Text2, default, codeFont);
        ts.logText.overflowMode = TextOverflowModes.Truncate;
    }

    static void ScriptsPage(TaskScreen ts, Transform p)
    {
        Automation a = game.automation;
        Label("Help", p, 24, 2, 960, 30, "Pick a rule, snap in a trigger and an action, then deploy. The machine needs power too.", 20.5f, Text2);
        ts.ruleButtons = new Button[3]; ts.ruleTexts = new TextMeshProUGUI[3]; ts.ruleNotes = new TextMeshProUGUI[3]; ts.uploadBars = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            Button b = ts.ruleButtons[i] = Push("Rule " + (i + 1), p, 16 + i * 326, 38, 316, 134, Color.white, "", 20, Text1, out _);
            Label("Number", b.transform, 14, 8, 60, 26, "rule " + (i + 1), 18, Text2, default, codeFont);
            ts.ruleTexts[i] = Label("Rule", b.transform, 14, 32, 300, 60, "", 21, Text1, default, codeFont);
            ts.ruleNotes[i] = Label("Note", b.transform, 14, 92, 296, 26, "", 17.5f, Text2);
            ts.uploadBars[i] = Bar("Upload", b.transform, 14, 120, 288, 6, Hex("#73f29e"));
        }
        Label("Triggers", p, 24, 184, 300, 28, "TRIGGERS", 20, Hex("#ffc169"), default, uiBold);
        Label("Actions", p, 350, 184, 300, 28, "ACTIONS", 20, Hex("#7fd8ff"), default, uiBold);
        ts.triggerButtons = new Button[a.triggers.Length]; ts.actionButtons = new Button[a.actions.Length];
        for (int i = 0; i < a.triggers.Length; i++) ts.triggerButtons[i] = Push("Trigger " + a.triggers[i].label, p, 16, 214 + i * 44, 316, 38, Hex("#43351c"), a.triggers[i].label, 20, Hex("#ffd9a0"), out _);
        for (int i = 0; i < a.actions.Length; i++) ts.actionButtons[i] = Push("Action " + a.actions[i].label, p, 342, 214 + i * 44, 316, 38, Hex("#1b3947"), a.actions[i].label, 20, Hex("#bfeaff"), out _);
        ts.deployButton = Push("Deploy", p, 684, 214, 300, 70, Hex("#2c6b48"), "Deploy rule", 26, Text1, out _);
        Label("Tip", p, 688, 300, 296, 170, "Rules can feed each other: water first, then the floor.\n\nAfter every wave the rules have to be deployed again.", 19.5f, Text2, default, null, true);
    }

    static void CamerasPage(TaskScreen ts, Transform p)
    {
        ts.repairTitle = Label("Title", p, 24, 6, 950, 40, "", 28, Orange, default, uiBold);
        ts.repairNote = Label("Note", p, 24, 46, 950, 64, "", 21, Text2);
        RectTransform dump = Area("Dump", p, 0, 120, 1000, 340);
        ts.dump = dump.gameObject;
        int n = CameraRepair.Rows * CameraRepair.Columns;
        ts.byteButtons = new Button[n]; ts.byteLabels = new TextMeshProUGUI[n];
        for (int r = 0; r < CameraRepair.Rows; r++)
        {
            Label("Address", dump, 28, r * 82, 120, 72, "0x" + (0x40 + r * 8).ToString("X4"), 24, Text2, TextAlignmentOptions.Left, codeFont);
            for (int c = 0; c < CameraRepair.Columns; c++)
            {
                int i = r * CameraRepair.Columns + c;
                ts.byteButtons[i] = Push("Byte " + r + " " + c, dump, 160 + c * 102, r * 82, 94, 72, Line, "00", 34, Text1, out ts.byteLabels[i]);
                ts.byteLabels[i].font = codeFont;
            }
        }
    }

    static void RadioPage(TaskScreen ts, Transform p)
    {
        Label("Title", p, 24, 6, 700, 40, "Listen in on the gang's radio", 28, Orange, default, uiBold);
        ts.frequencyText = Label("Frequency", p, 640, 0, 336, 60, "", 40, Text1, TextAlignmentOptions.TopRight, codeFont);
        for (int i = 0; i <= 50; i++) Fill("Mark", p, 40 + i * 18.4f, i % 5 == 0 ? 74 : 84, 2, i % 5 == 0 ? 24 : 14, Text2);
        for (int i = 0; i <= 5; i++) Label("Number", p, i * 184, 50, 80, 26, (140 + i * 2).ToString(), 18, Text2, TextAlignmentOptions.Top, codeFont);
        Image track = Fill("Dial", p, 40, 106, 920, 40, Line, 10);
        track.raycastTarget = true;
        var slider = track.gameObject.AddComponent<Slider>();
        slider.navigation = new Navigation { mode = Navigation.Mode.None };
        Image knob = Fill("Needle", track.transform, 0, 0, 22, 52, Orange, 8);
        knob.raycastTarget = true;
        knob.rectTransform.pivot = Vector2.one * 0.5f; knob.rectTransform.anchorMin = new Vector2(0, 0.5f); knob.rectTransform.anchorMax = new Vector2(0, 0.5f); knob.rectTransform.anchoredPosition = Vector2.zero;
        slider.handleRect = knob.rectTransform; slider.targetGraphic = knob; slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 140; slider.maxValue = 150; slider.value = 141;
        ts.dial = slider;
        Label("Signal", p, 40, 168, 120, 30, "Signal", 21, Text2, default, uiBold); ts.signalBar = Bar("Signal", p, 160, 172, 800, 20, Orange);
        Label("Decoded", p, 40, 206, 120, 30, "Decoded", 21, Text2, default, uiBold); ts.decodeBar = Bar("Decoded", p, 160, 210, 800, 20, Hex("#73f29e"));
        Fill("Message back", p, 24, 250, 952, 154, Hex("#070c0b"), 8);
        ts.messageText = Label("Message", p, 44, 264, 912, 130, "", 28, Text1, default, codeFont, true);
        ts.radioNote = Label("Note", p, 40, 418, 920, 34, "", 23, Text1, default, uiBold);
    }

    static void PowerPage(TaskScreen ts, Transform p)
    {
        PowerGrid g = game.power;
        ts.powerNote = Label("Note", p, 24, 4, 960, 34, "", 23, Text1, default, uiBold);
        ts.loadCells = new Image[g.capacity];
        for (int i = 0; i < g.capacity; i++) ts.loadCells[i] = Fill("Load " + (i + 1), p, 24 + i * 159, 42, 150, 22, Text2, 5);
        int n = g.lines.Length;
        ts.circuitButtons = new Button[n]; ts.circuitTexts = new TextMeshProUGUI[n]; ts.circuitLamps = new Image[n];
        for (int i = 0; i < n; i++)
        {
            float x = 16 + i % 2 * 488, y = 80 + i / 2 * 78;
            Button b = ts.circuitButtons[i] = Push("Circuit " + g.lines[i].name, p, x, y, 478, 68, Color.white, "", 23, Text1, out ts.circuitTexts[i]);
            ts.circuitTexts[i].alignment = TextAlignmentOptions.Left;
            ts.circuitTexts[i].rectTransform.anchoredPosition = new Vector2(56, 0); ts.circuitTexts[i].rectTransform.sizeDelta = new Vector2(416, 68);
            ts.circuitLamps[i] = Fill("Lamp", b.transform, 20, 24, 20, 20, Text2);
            ts.circuitLamps[i].sprite = circleSprite;
        }
        Label("Tip", p, 520, 80 + 4 * 78, 460, 70, "A shutter opens if it loses power. If every way in is shut, they cut through one or use the cellar hatch.", 19.5f, Text2, default, null, true);
    }

    // ---------- right monitor: cameras and machines ----------

    static RawImage Picture(string name, Transform parent, float x, float y, float w, float h)
    {
        var r = Area(name, parent, x, y, w, h).gameObject.AddComponent<RawImage>();
        r.raycastTarget = false;
        return r;
    }

    static void BuildHouseScreen(Transform monitor)
    {
        RectTransform root = WorldScreen("House screen", monitor, V(0, 0, 0.0015f), 1000, 800, 0.65f, Back);
        var h = houseScreen = root.gameObject.AddComponent<HouseScreen>();
        h.game = game;
        RectTransform s = Area("On", root, 0, 0, 1000, 800);
        h.liveScreen = s.gameObject; h.deadScreen = DeadScreen(root);

        h.mainPicture = Picture("Main picture", s, 12, 12, 976, 468);
        h.noSignal = Label("No signal", s, 12, 12, 976, 468, "", 42, Hex("#a8503f"), TextAlignmentOptions.Center, codeFont);
        Fill("Label back", s, 24, 22, 330, 38, new Color(0, 0, 0, 0.55f), 6);
        h.mainLabel = Label("Label", s, 38, 22, 320, 38, "", 23, Text1, TextAlignmentOptions.Left, codeFont);

        int n = game.cameras.feeds.Length;
        h.feedButtons = new Button[n]; h.feedPictures = new RawImage[n]; h.feedFrames = new Image[n]; h.feedLabels = new TextMeshProUGUI[n];
        for (int i = 0; i < n; i++)
        {
            h.feedButtons[i] = Push("Feed " + (i + 1), s, 12 + i * 122.5f, 488, 118, 74, Color.white, "", 16, Text1, out _);
            h.feedFrames[i] = h.feedButtons[i].image;
            h.feedPictures[i] = Picture("Picture", h.feedButtons[i].transform, 4, 4, 110, 66);
            h.feedLabels[i] = Label("Number", h.feedButtons[i].transform, 9, 5, 106, 24, "", 17, Text1, default, uiBold);
        }
        h.feedZones = new[] { null, null, null, null, zone["hall"], zone["living room"], zone["kitchen"], zone["cellar passage"] };
        h.feedEntries = new[] { game.EntryAt(Side.Front), game.EntryAt(Side.Back), game.EntryAt(Side.Patio), game.EntryAt(Side.Hatch), null, null, null, null };

        int m = game.machines.Length;
        h.machineButtons = new Button[m]; h.machineNames = new TextMeshProUGUI[m]; h.machineStates = new TextMeshProUGUI[m];
        for (int i = 0; i < m; i++)
        {
            Button b = h.machineButtons[i] = Push("Machine " + game.machines[i].displayName, s, 12 + i % 3 * 327, 574 + i / 3 * 74, 321, 68, Color.white, "", 20, Text1, out _);
            h.machineNames[i] = Label("Name", b.transform, 14, 8, 300, 30, "", 23, Text1, default, uiBold);
            h.machineStates[i] = Label("State", b.transform, 34, 38, 280, 26, "", 18.5f, Text2, default, codeFont);
        }
    }

    // ---------- HUD and menus, 1600 x 900 ----------

    static RectTransform Anchored(RectTransform r, Vector2 corner, Vector2 offset)
    {
        r.anchorMin = r.anchorMax = r.pivot = corner;
        r.anchoredPosition = offset;
        return r;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.pivot = Vector2.one * 0.5f;
        r.offsetMin = r.offsetMax = Vector2.zero;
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
        h.game = game; h.hurtLook = hurtVolume;
        Color glass = new Color(0.02f, 0.03f, 0.03f, 0.55f);
        Vector2 middle = Vector2.one * 0.5f;

        RectTransform play = Area("Play", go.transform, 0, 0, 0, 0);
        Stretch(play);
        h.playPanel = play.gameObject;

        RectTransform foot = Area("On foot", play, 0, 0, 0, 0);
        Stretch(foot);
        h.footPanel = foot.gameObject;
        h.waveText = Label("Wave", foot, 0, 0, 420, 60, "", 21, Text1, default, uiBold);
        Anchored(h.waveText.rectTransform, new Vector2(0, 1), new Vector2(28, -22));
        h.ammoText = Label("Ammo", foot, 0, 0, 300, 60, "", 46, Text1, TextAlignmentOptions.BottomRight, uiBold);
        Anchored(h.ammoText.rectTransform, new Vector2(1, 0), new Vector2(-34, 44));
        RectTransform health = Anchored(Area("Health", foot, 0, 0, 230, 30), new Vector2(0, 0), new Vector2(28, 52));
        h.healthBar = Bar("Health", health, 0, 14, 230, 7, Text1);

        h.crosshair = new RectTransform[4];
        for (int i = 0; i < 4; i++)
        {
            Image c = Fill("Crosshair " + i, foot, 0, 0, i < 2 ? 9 : 2, i < 2 ? 2 : 9, new Color(1, 1, 1, 0.7f));
            h.crosshair[i] = Anchored(c.rectTransform, middle, Vector2.zero);
        }
        h.hitMark = Fill("Hit mark", foot, 0, 0, 9, 9, new Color(1f, 0.55f, 0.35f, 0.95f));
        h.hitMark.sprite = circleSprite; Anchored(h.hitMark.rectTransform, middle, Vector2.zero);
        h.hurtArrow = Fill("Hurt arrow", foot, 0, 0, 90, 8, Color.red, 4); Anchored(h.hurtArrow.rectTransform, middle, Vector2.zero);

        Image prompt = Fill("Prompt", foot, 0, 0, 420, 48, glass, 10);
        Anchored(prompt.rectTransform, middle, new Vector2(0, -120));
        h.promptText = Label("Text", prompt.transform, 0, 0, 420, 46, "", 22, Text1, TextAlignmentOptions.Center);
        h.holdBar = Fill("Hold", prompt.transform, 0, 44, 420, 4, Orange);
        h.holdBar.sprite = squareSprite; h.holdBar.type = Image.Type.Filled; h.holdBar.fillMethod = Image.FillMethod.Horizontal; h.holdBar.fillAmount = 0;
        h.promptPanel = prompt.gameObject;

        h.messageText = Label("Message", play, 0, 0, 1100, 60, "", 27, Hex("#f2e6cf"), TextAlignmentOptions.Center, uiBold);
        Anchored(h.messageText.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -22));
        Image hint = Fill("Hint", play, 0, 0, 1080, 30, glass, 8);
        Anchored(hint.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 8));
        h.hintPanel = hint.gameObject;
        h.hintText = Label("Text", hint.transform, 0, 0, 1080, 30, "", 16.5f, Hex("#b9c8bf"), TextAlignmentOptions.Center);

        // Opening: text over black.
        Image opening = Fill("Opening", go.transform, 0, 0, 0, 0, Color.black);
        Stretch(opening.rectTransform);
        h.openingText = Label("Text", opening.transform, 0, 0, 900, 420, "", 30, Hex("#cfd8d2"), TextAlignmentOptions.Left, codeFont, true);
        h.openingText.lineSpacing = 18;
        Anchored(h.openingText.rectTransform, middle, new Vector2(0, 20));
        TextMeshProUGUI skip = Label("Skip", opening.transform, 0, 0, 600, 30, "Click for the next page     Space to skip", 18, Hex("#5f7a6c"), TextAlignmentOptions.Center);
        Anchored(skip.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 34));
        h.openingPanel = opening.gameObject;
        opening.gameObject.SetActive(false);
        h.opening = new[]
        {
            "For six years you wrote software for the Lantern Office.\n\nLedgers that balanced. Doors that locked. You never asked who they were locking out.",
            "VOICEMAIL, 21:47\n\n\"It's the Tallow Crew. They came in through the loading bay, they had masks on, they... nobody's answering. If you're hearing this, you're what's left. Don't go to the police. Don't go home.\"",
            "You went home.\n\nA lodge, nine miles up a forest road. You rebuilt it yourself: shutters, cameras, motors, one old generator, all of it wired to a computer in the cellar.",
            "One pistol. Ten rounds.\n\nHeadlights are coming up the forest road."
        };

        // Title.
        Image title = Fill("Title", go.transform, 0, 0, 0, 0, new Color(0.01f, 0.015f, 0.015f, 0.955f));
        Stretch(title.rectTransform);
        RectTransform tt = Anchored(Area("Box", title.transform, 0, 0, 780, 700), middle, Vector2.zero);
        Label("Name", tt, 0, 0, 780, 90, "DEV HUNT", 76, Text1, default, uiBold);
        Label("Name 2", tt, 4, 82, 780, 50, "SIEGE", 40, Hex("#d0583c"), default, uiBold).characterSpacing = 38;
        Label("Goal", tt, 2, 150, 760, 100, "Survive three waves. Before each one, prepare the house from the cellar computer and search it for bullets. Leave them one way in, and make it the wrong one.", 23, Hex("#b9c8bf"), default, null, true);
        string[,] controls =
        {
            { "WASD, mouse", "move and look.  Shift runs (loud), C crouches (quiet)" }, { "E", "sit at the computer, pick up bullets, restart the generator" }, { "Mouse, 1 to 9", "at the computer: use the tools, start machines.  Tab stands up" },
            { "Q", "tablet: motion alerts and four machines, away from the desk" }, { "Mouse buttons, R", "shoot, aim, reload.  Aim for the mask" }, { "F", "torch.  It helps you see, and helps them see you" }
        };
        for (int i = 0; i < 6; i++)
        {
            Label("Key", tt, 2, 268 + i * 38, 210, 32, controls[i, 0], 20, Orange, default, uiBold);
            Label("What", tt, 214, 268 + i * 38, 560, 32, controls[i, 1], 20, Text1);
        }
        Label("Note", tt, 2, 510, 760, 50, "Best with headphones. The strobe lamps pulse slowly; turn away if bright light bothers you.", 17, Hex("#7f948a"), default, null, true);
        h.startButton = Push("Start", tt, 0, 560, 240, 58, Hex("#a8452e"), "Start the night", 24, Color.white, out _);
        h.titlePanel = title.gameObject;

        // Pause.
        Image pause = Fill("Pause", go.transform, 0, 0, 0, 0, new Color(0, 0, 0, 0.7f));
        Stretch(pause.rectTransform); pause.raycastTarget = true;
        RectTransform box = Anchored(Area("Box", pause.transform, 0, 0, 360, 330), middle, Vector2.zero);
        Label("Title", box, 0, 20, 360, 50, "Paused", 40, Text1, TextAlignmentOptions.Top, uiBold);
        h.resumeButton = Push("Resume", box, 50, 98, 260, 54, Hex("#a8452e"), "Resume", 22, Color.white, out _);
        h.pauseRestartButton = Push("Restart", box, 50, 166, 260, 54, Hex("#26352f"), "Restart the night", 22, Text1, out _);
        h.pauseQuitButton = Push("Quit", box, 50, 234, 260, 54, Hex("#26352f"), "Quit", 22, Text1, out _);
        h.pausePanel = pause.gameObject; pause.gameObject.SetActive(false);

        // Result.
        Image result = Fill("Result", go.transform, 0, 0, 0, 0, new Color(0.01f, 0.012f, 0.012f, 0.86f));
        Stretch(result.rectTransform); result.raycastTarget = true;
        RectTransform rb = Anchored(Area("Box", result.transform, 0, 0, 760, 560), middle, Vector2.zero);
        h.resultTitle = Label("Title", rb, 0, 0, 760, 80, "", 60, Text1, default, uiBold);
        h.resultLine = Label("Line", rb, 2, 88, 740, 80, "", 23, Hex("#b9c8bf"), default, null, true);
        h.resultStats = Label("Stats", rb, 2, 190, 640, 260, "", 24, Text1); h.resultStats.lineSpacing = 22;
        h.againButton = Push("Again", rb, 0, 470, 240, 58, Hex("#a8452e"), "Try again", 24, Color.white, out _);
        h.quitButton = Push("Quit", rb, 256, 470, 160, 58, Hex("#26352f"), "Quit", 24, Text1, out _);
        h.resultPanel = result.gameObject; result.gameObject.SetActive(false);
        return h;
    }
}
