using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Everything flat: the desktop on the monitor, the bug watcher, the HUD and the menus.
// Positions are in pixels from the top-left corner of the parent, like in most paint programs.
public static partial class SceneBuilder
{
    static readonly Color Ink = Hex("#36423f"), Panel = Hex("#475652"), PanelLight = Hex("#5b6c67"), Cream = Hex("#f3ead6"), Soft = Hex("#a9b5ac"), Amber = Hex("#ffc55c"), Leaf = Hex("#85d980");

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

    static Image[] Stars(Transform parent, float x, float y, float size, float gap)
    {
        var stars = new Image[5];
        for (int i = 0; i < 5; i++)
        {
            Image s = Fill("Star " + (i + 1), parent, x + size / 2 + i * (size + gap), y + size / 2, size, size, new Color(1, 1, 1, 0.12f));
            s.rectTransform.pivot = Vector2.one * 0.5f;
            s.sprite = starSprite;
            stars[i] = s;
        }
        return stars;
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

    static EditorScreen BuildMonitorScreen(out DesktopScreen desktop)
    {
        Transform monitor = GameObject.Find("Room/Desk/On the desk/Monitor").transform;
        RectTransform s = WorldScreen("Screen", monitor, V(0, 0.285f, 0.0015f), 1280, 720, 0.762f, Ink);
        desktop = s.gameObject.AddComponent<DesktopScreen>();
        desktop.game = game;

        // The bar along the top.
        Fill("Top bar", s, 0, 0, 1280, 46, Hex("#28312f"));
        Fill("Logo", s, 18, 15, 16, 16, Amber, 5);
        Label("Name", s, 44, 0, 300, 46, "Homestead OS", 19, Cream, TextAlignmentOptions.Left, uiBold);
        desktop.moneyText = Label("Money", s, 960, 0, 300, 46, "$0", 23, Leaf, TextAlignmentOptions.Right, uiBold);
        desktop.keysText = Label("Keys", s, 300, 0, 780, 46, "", 17.5f, Hex("#c4cdc5"), TextAlignmentOptions.Left);
        RectTransform tabs = Area("Tabs", s, 250, 0, 500, 46);
        desktop.tabs = tabs.gameObject;
        desktop.jobsTab = Push("Jobs tab", tabs, 0, 6, 130, 34, Color.white, "Job board", 18, Cream, out _);
        desktop.gearTab = Push("Gear tab", tabs, 140, 6, 130, 34, Color.white, "Desk gear", 18, Cream, out _);

        desktop.jobPage = BuildJobPage(s, desktop);
        EditorScreen editor = BuildEditorPage(s);
        desktop.editorPage = editor.gameObject;
        desktop.gearPage = BuildGearPage(s, desktop);
        desktop.invoicePage = BuildInvoicePage(s, desktop);
        desktop.dayPage = BuildDayPage(s, desktop);

        // In the editor only the job board shows; the game switches pages by itself.
        desktop.editorPage.SetActive(false); desktop.gearPage.SetActive(false); desktop.invoicePage.SetActive(false); desktop.dayPage.SetActive(false);
        return editor;
    }

    static GameObject BuildJobPage(Transform s, DesktopScreen d)
    {
        RectTransform p = Area("Job board page", s, 0, 46, 1280, 674);
        Label("Heading", p, 60, 36, 900, 50, "Pick a job", 38, Cream, default, uiBold);
        Label("Sub", p, 60, 88, 1100, 34, "Every client has a messy file. Tidy it, test it, ship it.", 22, Soft);
        d.cards = new DesktopScreen.JobCard[3];
        for (int i = 0; i < 3; i++)
        {
            Contract c = game.contracts[i];
            Image card = Fill("Job " + (i + 1), p, 60 + i * 393, 146, 374, 470, Panel, 14);
            Transform t = card.transform;
            Fill("Accent", t, 26, 28, 44, 5, new[] { Leaf, Amber, Hex("#ff8f6b") }[i]);
            var j = new DesktopScreen.JobCard
            {
                size = Label("Size", t, 26, 46, 330, 26, c.size, 18, Soft),
                title = Label("Title", t, 26, 74, 326, 70, c.title, 28, Cream, default, uiBold, true),
                client = Label("Client", t, 26, 148, 326, 28, c.client, 20, Amber),
                blurb = Label("Blurb", t, 26, 186, 322, 110, c.blurb, 20, Hex("#d3dad2"), default, null, true)
            };
            Label("Pay label", t, 26, 306, 140, 24, "Pays", 17, Soft); Label("Time label", t, 196, 306, 160, 24, "Time budget", 17, Soft);
            j.pay = Label("Pay", t, 26, 328, 150, 44, "$" + c.pay, 34, Leaf, default, uiBold);
            j.time = Label("Time", t, 196, 328, 150, 44, "", 34, Cream, default, uiBold);
            j.accept = Push("Accept", t, 26, 392, 322, 52, Amber, "Open the file", 21, Ink, out j.acceptLabel);
            Image done = Fill("Done", t, 26, 392, 322, 52, PanelLight, 9);
            Label("Done label", done.transform, 16, 0, 100, 52, "Shipped", 19, Cream, TextAlignmentOptions.Left, uiBold);
            j.stars = Stars(done.transform, 136, 12, 28, 6);
            j.doneOverlay = done.gameObject;
            done.gameObject.SetActive(false);
            d.cards[i] = j;
        }
        return p.gameObject;
    }

    static GameObject BuildGearPage(Transform s, DesktopScreen d)
    {
        RectTransform p = Area("Gear page", s, 0, 46, 1280, 674);
        Label("Heading", p, 60, 36, 900, 50, "Desk gear", 38, Cream, default, uiBold);
        Label("Sub", p, 60, 88, 1100, 34, "Delivered straight to your desk.", 22, Soft);
        d.keyboardCard = GearCard(p, 60, "Mechanical keyboard", "Type 60% faster. Walnut case, cream caps, and a very good clack.", 0);
        d.monitorCard = GearCard(p, 650, "Second monitor", "Runs a bug watcher: chimes when a bug lands, lists every one, and marks them on the overview strip.", 1);
        return p.gameObject;
    }

    static DesktopScreen.GearCard GearCard(Transform p, float x, string title, string text, int kind)
    {
        Image card = Fill(title, p, x, 146, 570, 430, Panel, 14);
        Transform t = card.transform;
        Image art = Fill("Art", t, 26, 26, 518, 150, PanelLight, 10);
        if (kind == 0)
        {
            for (int r = 0; r < 4; r++) for (int k = 0; k < 11 - r; k++)
                    Fill("Key", art.transform, 104 + r * 9 + k * 28, 20 + r * 28, 24, 24, r == 0 && k == 0 || r == 2 && k == 8 ? Hex("#e07a3c") : k == 0 ? Hex("#4f8a78") : Hex("#f1e6cc"), 5);
        }
        else
        {
            Fill("Big", art.transform, 130, 26, 170, 98, Ink, 6); Fill("Small", art.transform, 316, 26, 62, 98, Ink, 6);
            for (int i = 0; i < 5; i++) { Fill("Line", art.transform, 144, 40 + i * 15, 60 + i * 37 % 70, 6, i == 2 ? Hex("#ff6b5c") : Leaf); if (i < 3) Fill("Bug", art.transform, 326, 40 + i * 18, 40, 9, Hex("#ff6b5c"), 3); }
        }
        Label("Title", t, 28, 196, 510, 40, title, 28, Cream, default, uiBold);
        Label("Text", t, 28, 238, 510, 90, text, 21, Hex("#d3dad2"), default, null, true);
        var g = new DesktopScreen.GearCard();
        g.buy = Push("Buy", t, 28, 350, 514, 54, Amber, "Buy", 21, Ink, out g.label);
        return g;
    }

    static GameObject BuildInvoicePage(Transform s, DesktopScreen d)
    {
        RectTransform p = Area("Invoice page", s, 0, 46, 1280, 674);
        Image paper = Fill("Paper", p, 250, 30, 780, 614, Hex("#ebe2cd"), 10);
        Transform t = paper.transform;
        Color dark = Hex("#2a2621"), faded = Hex("#6d6353");
        Label("Word", t, 50, 34, 400, 60, "Invoice", 46, dark, default, uiBold);
        d.invoiceTitle = Label("Job", t, 330, 40, 400, 32, "", 23, dark, TextAlignmentOptions.TopRight, uiBold);
        d.invoiceClient = Label("Client", t, 330, 70, 400, 30, "", 19, faded, TextAlignmentOptions.TopRight);
        Fill("Line", t, 50, 114, 680, 2, dark);
        d.invoiceLabels = Label("Labels", t, 50, 134, 220, 180, "", 23, dark);
        d.invoiceNotes = Label("Notes", t, 270, 134, 300, 180, "", 23, faded);
        d.invoiceAmounts = Label("Amounts", t, 560, 134, 170, 180, "", 23, dark, TextAlignmentOptions.TopRight, uiBold);
        foreach (TextMeshProUGUI l in new[] { d.invoiceLabels, d.invoiceNotes, d.invoiceAmounts }) l.lineSpacing = 34;
        Fill("Line", t, 50, 322, 680, 2, dark);
        Label("Total label", t, 50, 340, 300, 60, "Total", 32, dark, default, uiBold);
        d.invoiceTotal = Label("Total", t, 380, 330, 350, 64, "$0", 50, Hex("#2f7a3e"), TextAlignmentOptions.TopRight, uiBold);
        Image strip = Fill("Grade", t, 50, 412, 680, 84, dark, 10);
        d.invoiceStars = Stars(strip.transform, 190, 14, 54, 8);
        d.invoiceComment = Label("Comment", t, 50, 506, 680, 34, "", 20, faded, TextAlignmentOptions.Center);
        d.nextButton = Push("Next", t, 400, 546, 330, 50, Hex("#3b7a4a"), "Next job", 21, Color.white, out d.nextLabel);
        d.invoiceGearButton = Push("Gear", t, 50, 546, 330, 50, Hex("#c9bb9c"), "Look at desk gear", 21, dark, out _);
        return p.gameObject;
    }

    static GameObject BuildDayPage(Transform s, DesktopScreen d)
    {
        RectTransform p = Area("Day done page", s, 0, 46, 1280, 674);
        Label("Heading", p, 0, 70, 1280, 70, "That's the day done", 52, Cream, TextAlignmentOptions.Top, uiBold);
        d.dayTotal = Label("Total", p, 0, 146, 1280, 50, "", 34, Leaf, TextAlignmentOptions.Top, uiBold);
        d.dayStars = Stars(p, 470, 216, 60, 10);
        d.dayText = Label("Jobs", p, 0, 312, 1280, 150, "", 25, Hex("#d3dad2"), TextAlignmentOptions.Top);
        d.dayText.lineSpacing = 30;
        d.newDayButton = Push("New day", p, 490, 500, 300, 58, Amber, "Start a new day", 22, Ink, out _);
        return p.gameObject;
    }

    // ---------- the code editor ----------

    static EditorScreen BuildEditorPage(Transform s)
    {
        RectTransform p = Area("Editor page", s, 0, 46, 1280, 674);
        var e = p.gameObject.AddComponent<EditorScreen>();
        e.game = game;
        const float codeW = 880, rowH = 31, top = 38;
        const int visible = 20;
        e.rowHeight = rowH; e.visibleRows = visible;

        Fill("File tab", p, 0, 0, codeW, top, Hex("#2d3735"));
        Fill("Tab", p, 14, 5, 230, top - 5, Ink, 7);
        e.fileName = Label("File name", p, 32, 2, 200, top, "file.js", 18, Cream, TextAlignmentOptions.Left, codeFont);

        // Clipped area with the rows. The background catches the mouse wheel.
        RectTransform clip = Area("Code area", p, 0, top, codeW, visible * rowH + 8);
        clip.gameObject.AddComponent<RectMask2D>();
        Image catcher = Fill("Background", clip, 0, 0, codeW, visible * rowH + 8, Ink);
        catcher.raycastTarget = true;
        e.rowHolder = Area("Rows", clip, 0, 4, codeW, visible * rowH);
        e.rows = new CodeRow[visible + 1];
        for (int i = 0; i < e.rows.Length; i++)
        {
            Image bg = Fill("Row " + i, e.rowHolder, 0, i * rowH, codeW, rowH, Color.clear);
            bg.raycastTarget = true;
            var r = bg.gameObject.AddComponent<CodeRow>();
            r.editor = e;
            r.background = bg;
            r.flashBar = Fill("Flash", bg.transform, 0, 0, codeW, rowH, Color.clear);
            r.number = Label("Number", bg.transform, 0, 0, 50, rowH, (i + 1).ToString(), 17, Soft, TextAlignmentOptions.Right, codeFont);
            r.code = Label("Code", bg.transform, 68, 0, codeW - 70, rowH, "", 22.5f, Color.white, TextAlignmentOptions.Left, codeFont);
            r.code.richText = false;
            var q = Area("Squiggle", bg.transform, 68, rowH - 8, 100, 9).gameObject.AddComponent<RawImage>();
            q.texture = squiggle; q.raycastTarget = false; q.gameObject.SetActive(false);
            r.squiggle = q;
            e.rows[i] = r;
        }
        Image caret = Fill("Caret", e.rowHolder, 68, 3, 3, rowH - 6, Amber);
        e.caret = caret.rectTransform;

        // Overview strip: the whole file from above.
        Fill("Strip back", p, codeW, 0, 84, 674, Hex("#2d3735"));
        RectTransform strip = Area("Overview", p, codeW + 10, top + 6, 64, 616);
        e.overview = strip.gameObject.AddComponent<RawImage>();
        e.overview.raycastTarget = false;
        Image window = Fill("You are here", strip, 0, 0, 64, 100, new Color(1, 1, 1, 0.07f));
        window.rectTransform.anchorMin = new Vector2(0, 1); window.rectTransform.anchorMax = new Vector2(1, 1);
        e.overviewWindow = window.rectTransform;

        // Side panel.
        const float sx = codeW + 84, sw = 1280 - sx;
        Fill("Side", p, sx, 0, sw, 674, Panel);
        Transform side = Area("Side panel", p, sx + 20, 0, sw - 40, 674);
        const float w = sw - 40;
        e.jobTitle = Label("Job", side, 0, 18, w, 32, "", 22, Cream, default, uiBold);
        e.clientName = Label("Client", side, 0, 46, w, 26, "", 17, Soft);
        Label("Tidy label", side, 0, 88, 100, 24, "Tidy", 17, Soft);
        e.tidyText = Label("Tidy", side, 0, 80, w, 34, "0%", 25, Leaf, TextAlignmentOptions.TopRight, uiBold);
        e.tidyBar = Bar("Tidy bar", side, 0, 114, w, 9, Leaf);
        Label("Time label", side, 0, 142, 100, 24, "Time left", 17, Soft);
        e.timeText = Label("Time", side, 0, 134, w, 34, "0:00", 25, Color.white, TextAlignmentOptions.TopRight, uiBold);
        e.timeBar = Bar("Time bar", side, 0, 168, w, 9, Hex("#8cc0f2"));

        Label("Tests label", side, 0, 200, 100, 26, "Tests", 19, Cream, default, uiBold);
        RectTransform testBar = Area("Test progress", side, 70, 211, w - 70, 6);
        e.testBar = Bar("Progress", testBar, 0, 0, w - 70, 6, Amber);
        e.testBarHolder = testBar.gameObject;
        e.testRows = new TestRow[7];
        for (int i = 0; i < 7; i++)
        {
            Image bg = Fill("Test " + (i + 1), side, 0, 230 + i * 34, w, 31, new Color(1, 1, 1, 0.04f), 6);
            bg.raycastTarget = true;
            var r = bg.gameObject.AddComponent<TestRow>();
            r.background = bg;
            r.dot = Fill("Dot", bg.transform, 10, 10.5f, 10, 10, Soft); r.dot.sprite = circleSprite;
            r.label = Label("Label", bg.transform, 28, 0, 180, 31, "test", 15.5f, Cream, TextAlignmentOptions.Left);
            r.result = Label("Result", bg.transform, 0, 0, w - 8, 31, "", 15, Leaf, TextAlignmentOptions.Right, uiBold);
            e.testRows[i] = r;
        }
        e.statusText = Label("Status", side, 0, 478, w, 60, "", 17.5f, Soft, TextAlignmentOptions.BottomLeft, null, true);
        e.testButton = Push("Run tests", side, 0, 550, w, 48, Hex("#4f7fa6"), "Run tests", 19, Color.white, out e.testLabel);
        e.shipButton = Push("Ship", side, 0, 608, w, 48, Leaf, "Ship it", 19, Color.white, out e.shipLabel);
        return e;
    }

    // ---------- second monitor, 420 x 740 ----------

    static BugWatchScreen BuildSecondScreen(EditorScreen editor)
    {
        RectTransform s = WorldScreen("Screen", game.secondMonitor.transform, V(0, 0.285f, 0.0035f), 420, 740, 0.246f, Ink);
        var b = s.gameObject.AddComponent<BugWatchScreen>();
        b.game = game; b.editor = editor;
        Fill("Top bar", s, 0, 0, 420, 64, Hex("#28312f"));
        Label("Name", s, 24, 0, 370, 64, "Bug watch", 30, Cream, TextAlignmentOptions.Left, uiBold);
        b.headline = Label("Headline", s, 24, 84, 370, 60, "No bugs", 44, Leaf, TextAlignmentOptions.TopLeft, uiBold);
        b.rows = new Button[6]; b.labels = new TextMeshProUGUI[6];
        for (int i = 0; i < 6; i++)
        {
            b.rows[i] = Push("Bug " + (i + 1), s, 20, 160 + i * 94, 380, 84, Hex("#5a2f2b"), "", 28, Cream, out TextMeshProUGUI l);
            l.alignment = TextAlignmentOptions.Left; l.font = uiFont; l.overflowMode = TextOverflowModes.Ellipsis;
            l.rectTransform.anchoredPosition = new Vector2(20, 0); l.rectTransform.sizeDelta = new Vector2(345, 84);
            b.labels[i] = l;
        }
        return b;
    }

    // ---------- HUD and menus, 1600 x 900 ----------

    static RectTransform Anchored(RectTransform r, Vector2 corner, Vector2 offset)
    {
        r.anchorMin = r.anchorMax = r.pivot = corner;
        r.anchoredPosition = offset;
        return r;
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
        h.game = game; h.coffee = coffee; h.tiredLook = tiredVolume; h.deskLook = deskVolume;
        Color glass = new Color(0.09f, 0.11f, 0.10f, 0.78f);

        RectTransform play = Area("Play", go.transform, 0, 0, 0, 0);
        Stretch(play);
        h.playPanel = play.gameObject;

        Image money = Fill("Money", play, 0, 0, 130, 46, glass, 12);
        Anchored(money.rectTransform, new Vector2(1, 1), new Vector2(-24, -20));
        h.moneyText = Label("Amount", money.transform, 0, 0, 130, 46, "$0", 25, Leaf, TextAlignmentOptions.Center, uiBold);

        Image focus = Fill("Focus", play, 0, 0, 200, 54, glass, 12);
        Anchored(focus.rectTransform, new Vector2(0, 1), new Vector2(24, -20));
        h.focusText = Label("Label", focus.transform, 16, 8, 200, 24, "Focus", 17, Cream, TextAlignmentOptions.TopLeft, uiBold);
        h.focusBar = Bar("Bar", focus.transform, 16, 34, 168, 8, Leaf);

        Image job = Fill("Open job", play, 0, 0, 290, 62, glass, 12);
        Anchored(job.rectTransform, new Vector2(0, 1), new Vector2(24, -84));
        h.jobName = Label("Name", job.transform, 16, 9, 260, 24, "", 18, Cream, TextAlignmentOptions.TopLeft, uiBold);
        h.jobInfo = Label("Info", job.transform, 16, 33, 260, 24, "", 16, Hex("#c4cdc5"));
        h.jobPanel = job.gameObject;
        job.gameObject.SetActive(false);

        Image prompt = Fill("Prompt", play, 0, 0, 300, 48, glass, 12);
        Anchored(prompt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -120));
        h.promptText = Label("Text", prompt.transform, 0, 0, 300, 48, "", 21, Cream, TextAlignmentOptions.Center, uiFont);
        h.promptPanel = prompt.gameObject;
        prompt.gameObject.SetActive(false);

        Image cross = Fill("Crosshair", play, 0, 0, 6, 6, new Color(1, 1, 1, 0.75f));
        cross.sprite = circleSprite;
        Anchored(cross.rectTransform, Vector2.one * 0.5f, Vector2.zero);
        h.crosshair = cross.gameObject;

        h.moneyPanel = money.gameObject;
        Image hint = Fill("Hint", play, 0, 0, 900, 34, new Color(0.09f, 0.11f, 0.10f, 0.62f), 10);
        Anchored(hint.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 14));
        h.hintPanel = hint.gameObject;
        h.hintText = Label("Text", hint.transform, 0, 0, 900, 34, "", 16.5f, Cream, TextAlignmentOptions.Center);

        // Intro.
        Image intro = Fill("Intro", go.transform, 0, 0, 650, 596, new Color(0.10f, 0.125f, 0.115f, 0.93f), 18);
        Anchored(intro.rectTransform, new Vector2(0, 0.5f), new Vector2(70, 0));
        Transform it = intro.transform;
        Label("Title", it, 44, 36, 540, 70, "Freelance Dev", 54, Cream, default, uiBold);
        Label("Goal", it, 44, 114, 530, 120, "Three clients, three messy files, one sunny day.\nTidy the code, fix the bugs, run the tests and ship it before the client gets impatient.", 21, Hex("#d3dad2"), default, null, true);
        string[,] controls =
        {
            { "WASD, mouse", "walk and look around" }, { "E", "sit down, make coffee, use things" }, { "Any letters", "write code while you sit at the desk" },
            { "Click or Enter", "go to a bug (red squiggle), then type to fix it" }, { "F5 and F8", "run the tests, ship the work" }, { "Tab", "stand up from the desk" }
        };
        for (int i = 0; i < 6; i++)
        {
            Label("Key", it, 44, 246 + i * 34, 160, 30, controls[i, 0], 19, Amber, default, uiBold);
            Label("What", it, 206, 246 + i * 34, 390, 30, controls[i, 1], 19, Cream);
        }
        Label("Tip", it, 44, 460, 540, 30, "Typing slower? Your focus is low. Get up and make a coffee.", 18, Soft);
        h.startButton = Push("Start", it, 44, 506, 240, 54, Amber, "Start the day", 22, Ink, out _);
        h.introPanel = intro.gameObject;

        // Pause.
        Image pause = Fill("Pause", go.transform, 0, 0, 0, 0, new Color(0.05f, 0.06f, 0.055f, 0.6f));
        Stretch(pause.rectTransform);
        pause.raycastTarget = true;
        Image box = Fill("Box", pause.transform, 0, 0, 360, 330, new Color(0.10f, 0.125f, 0.115f, 0.97f), 18);
        Anchored(box.rectTransform, Vector2.one * 0.5f, Vector2.zero);
        Label("Title", box.transform, 0, 28, 360, 50, "Paused", 36, Cream, TextAlignmentOptions.Top, uiBold);
        h.resumeButton = Push("Resume", box.transform, 50, 98, 260, 54, Amber, "Resume", 21, Ink, out _);
        h.restartButton = Push("Restart", box.transform, 50, 166, 260, 54, PanelLight, "Restart the day", 21, Cream, out _);
        h.quitButton = Push("Quit", box.transform, 50, 234, 260, 54, PanelLight, "Quit", 21, Cream, out _);
        h.pausePanel = pause.gameObject;
        pause.gameObject.SetActive(false);
        return h;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.pivot = Vector2.one * 0.5f;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }
}
