using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

// The office: desk, computer, bookshelf and reading corner, plus props that other rooms use too. All sizes are in metres.
// The office is 5 m wide (x), 4.5 m deep (z) and 2.6 m high. The desk stands under the window on the +z wall.
public static partial class SceneBuilder
{
    const float W = 2.5f, D = 2.25f, H = 2.6f, DeskTop = 0.74f;
    const float WinL = -1.3f, WinR = 1.15f, WinB = 0.94f, WinT = 2.16f;

    static Vector2 V2(float x, float y) => new Vector2(x, y);

    static void Panelling(Transform s, Vector3 pos, float turn, float width)
    {
        Transform p = Group("Panelling", s, pos, turn);          // local +z points into the room
        Box("Board", p, V(0, 0.45f, 0.006f), V(width, 0.9f, 0.012f), "Panelling", 0.001f);
        Box("Rail", p, V(0, 0.905f, 0.016f), V(width, 0.035f, 0.034f), "Panelling", 0.01f);
        Box("Skirting", p, V(0, 0.06f, 0.014f), V(width, 0.12f, 0.026f), "Panelling", 0.008f);
        int n = Mathf.RoundToInt(width / 0.42f);
        for (int i = 0; i <= n; i++) Box("Batten", p, V(Mathf.Lerp(-width / 2 + 0.03f, width / 2 - 0.03f, i / (float)n), 0.5f, 0.012f), V(0.05f, 0.78f, 0.02f), "Panelling", 0.005f);
        Box("Ceiling trim", p, V(0, H - 0.035f, 0.025f), V(width, 0.07f, 0.05f), "Trim", 0.02f);
    }

    // ---------- the desk ----------

    static void BuildDesk()
    {
        Transform desk = Group("Desk", room, V(0, 0, 1.80f));
        Box("Top", desk, V(0, DeskTop - 0.02f, 0), V(1.9f, 0.04f, 0.8f), "Walnut", 0.008f);
        foreach (float x in new[] { -0.88f, 0.88f }) foreach (float z in new[] { -0.33f, 0.33f }) Box("Leg", desk, V(x, 0.35f, z), V(0.05f, 0.7f, 0.05f), "Black", 0.006f);
        Box("Crossbar", desk, V(0, 0.62f, 0.33f), V(1.72f, 0.05f, 0.025f), "Black");
        Transform drawers = Group("Drawers", desk, V(0.62f, 0, 0.02f));
        Box("Body", drawers, V(0, 0.36f, 0), V(0.42f, 0.66f, 0.6f), "Walnut", 0.006f);
        for (int i = 0; i < 3; i++)
        {
            Box("Drawer", drawers, V(0, 0.15f + i * 0.21f, -0.305f), V(0.385f, 0.195f, 0.02f), "Oak", 0.004f);
            Box("Pull", drawers, V(0, 0.17f + i * 0.21f, -0.325f), V(0.12f, 0.012f, 0.018f), "Brass", 0.004f);
        }
        Solid(desk, V(0, 0.4f, 0), V(1.9f, 0.8f, 0.8f));

        Transform top = Group("On the desk", desk, V(0, DeskTop, 0));
        Box("Desk mat", top, V(0.04f, 0.0015f, -0.06f), V(0.86f, 0.003f, 0.30f), "DeskMat", 0.0014f);

        // Main monitor. The picture itself is added in SceneBuilder.Screens.cs.
        Transform mon = Group("Monitor", top, V(0, 0, 0.18f));
        Box("Panel", mon, V(0, 0.285f, 0.018f), V(0.786f, 0.455f, 0.03f), "Black", 0.006f);
        Box("Back", mon, V(0, 0.27f, 0.045f), V(0.42f, 0.26f, 0.045f), "SoftBlack", 0.018f);
        Box("Neck", mon, V(0, 0.15f, 0.085f), V(0.055f, 0.29f, 0.022f), "Steel", 0.006f);
        Box("Foot", mon, V(0, 0.006f, 0.08f), V(0.27f, 0.012f, 0.17f), "Steel", 0.005f);
        BuildSecondMonitorBody(top);
        BuildKeyboard(top);

        // Mouse.
        Transform mouse = Group("Mouse", top, V(0.33f, 0.003f, 0.0f));
        Put("Shell", mouse, MeshFactory.Box(V(0.06f, 0.034f, 0.102f), 0.0165f), "White", V(0, 0.017f, 0));
        Put("Wheel", mouse, MeshFactory.Cylinder(0.008f, 0.007f, 16), "SoftBlack", V(-0.0035f, 0.03f, 0.028f), V(0, 0, -90));
        player.deskMouse = mouse;

        // Desk lamp on the left.
        Transform lamp = Group("Desk lamp", top, V(-0.74f, 0, 0.17f), 40);
        Cyl("Base", lamp, Vector3.zero, 0.075f, 0.018f, "Brass");
        Put("Arm", lamp, MeshFactory.Tube("lamp arm", 0.007f, 10, V(0, 0.015f, 0), V(0, 0.14f, 0.012f), V(0, 0.27f, 0.02f), V(0, 0.36f, 0f), V(0, 0.41f, -0.05f), V(0, 0.42f, -0.11f), V(0, 0.40f, -0.15f)), "Brass", Vector3.zero);
        Transform head = Put("Shade", lamp, MeshFactory.Lathe("lamp shade", 32, V2(0.085f, 0), V2(0.075f, 0.03f), V2(0.04f, 0.072f), V2(0.018f, 0.085f), V2(0, 0.087f)), "CeramicBlue", V(0, 0.325f, -0.165f), V(-14, 0, 0));
        Put("Shade inside", head, MeshFactory.Lathe("lamp shade in", 32, V2(0, 0.08f), V2(0.036f, 0.068f), V2(0.072f, 0.028f), V2(0.083f, 0)), "White", Vector3.zero, default, false);
        Put("Bulb", head, MeshFactory.Lathe("bulb", 16, V2(0, 0), V2(0.018f, 0.008f), V2(0.024f, 0.024f), V2(0.012f, 0.05f), V2(0, 0.055f)), "Bulb", V(0, 0.012f, 0), default, false);
        bulbs.Add(head.Find("Bulb").GetComponent<Renderer>());
        Light ll = Lamp("Light", head, V(0, 0.005f, 0), LightType.Spot, new Color(1f, 0.76f, 0.46f), 2.2f, 1.6f, true);
        ll.transform.localRotation = Quaternion.Euler(90, 0, 0); ll.spotAngle = 105; ll.innerSpotAngle = 40;
        lamps.Add(ll);

        // Small things.
        Transform cup = Group("Pencil cup", top, V(-0.55f, 0, 0.24f));
        Put("Cup", cup, MeshFactory.Lathe("pencil cup", 24, V2(0, 0), V2(0.036f, 0), V2(0.038f, 0.004f), V2(0.038f, 0.095f), V2(0.034f, 0.095f), V2(0.034f, 0.01f), V2(0, 0.01f)), "Terracotta", Vector3.zero);
        string[] pens = { "Red", "CapGreen", "NoteYellow", "Black", "CapOrange" };
        for (int i = 0; i < pens.Length; i++) Put("Pen", cup, MeshFactory.Cylinder(0.0038f, 0.16f, 8), pens[i], V(Mathf.Cos(i * 1.3f) * 0.016f, 0.012f, Mathf.Sin(i * 1.3f) * 0.016f), V(Mathf.Sin(i * 1.3f) * 9, 0, -Mathf.Cos(i * 1.3f) * 9));
        Transform pad = Group("Notebook", top, V(-0.56f, 0, -0.17f), 14);
        Box("Cover", pad, V(0, 0.006f, 0), V(0.15f, 0.012f, 0.21f), "Book1", 0.003f); Box("Pages", pad, V(0.002f, 0.0065f, 0), V(0.15f, 0.009f, 0.204f), "Paper", 0.001f);
        Put("Pencil", pad, MeshFactory.Cylinder(0.0036f, 0.16f, 6), "NoteYellow", V(-0.03f, 0.0155f, -0.07f), V(78, 24, 0));
        Transform plant = PottedPlant(top, V(0.80f, 0, 0.22f), "desk", 0.055f, 0.085f, "Ceramic", 16, 0.15f, 0.017f, 1.1f);
        plant.name = "Desk plant";

        // Cold coffee.
        Mug(top, V(-0.43f, 0, 0.05f), -120, 0.05f);

        // Computer under the desk.
        Transform pc = Group("Computer", desk, V(-0.60f, 0, 0.05f));
        Box("Case", pc, V(0, 0.235f, 0), V(0.2f, 0.43f, 0.42f), "SoftBlack", 0.012f);
        Box("Front", pc, V(0, 0.235f, -0.213f), V(0.18f, 0.40f, 0.008f), "Black", 0.004f);
        Put("Power light", pc, MeshFactory.Cylinder(0.006f, 0.004f, 16), "LedReady", V(0.06f, 0.40f, -0.217f), V(-90, 0, 0), false);
        foreach (float x in new[] { -0.07f, 0.07f }) foreach (float z in new[] { -0.17f, 0.17f }) Cyl("Foot", pc, V(x, 0, z), 0.015f, 0.022f, "Black");
        sound.computerSpeaker = Speaker(pc, V(0, 0.2f, -0.2f), 0.6f, 5);

        // Chair, with one pose for sitting and one for when you get up.
        player.chairTucked = Group("Chair spot (sitting)", room, V(0, 0, 0.86f));
        player.chairPulledOut = Group("Chair spot (standing)", room, V(-0.22f, 0, 0.80f), 38);
        Transform chair = Group("Chair", room, V(-0.22f, 0, 0.80f), 38);
        for (int i = 0; i < 5; i++)
        {
            Transform arm = Group("Foot", chair, V(0, 0.075f, 0), i * 72);
            Box("Bar", arm, V(0, 0, 0.14f), V(0.045f, 0.028f, 0.27f), "Black", 0.01f, V(5, 0, 0));
            Put("Wheel", arm, MeshFactory.Cylinder(0.028f, 0.04f, 18, 0.008f), "SoftBlack", V(-0.02f, -0.045f, 0.265f), V(0, 0, -90));
        }
        Cyl("Post", chair, V(0, 0.07f, 0), 0.026f, 0.34f, "Steel"); Cyl("Hub", chair, V(0, 0.05f, 0), 0.05f, 0.06f, "Black");
        Box("Seat", chair, V(0, 0.455f, 0), V(0.49f, 0.085f, 0.47f), "ChairFabric", 0.038f); Box("Seat base", chair, V(0, 0.41f, 0), V(0.34f, 0.03f, 0.32f), "Black");
        Box("Spine", chair, V(0, 0.60f, -0.245f), V(0.06f, 0.36f, 0.022f), "Black", 0.008f, V(-7, 0, 0));
        Box("Back", chair, V(0, 0.82f, -0.245f), V(0.45f, 0.50f, 0.07f), "ChairFabric", 0.034f, V(-8, 0, 0));
        foreach (float x in new[] { -0.265f, 0.265f })
        {
            Box("Arm post", chair, V(x, 0.55f, -0.03f), V(0.022f, 0.2f, 0.04f), "Black");
            Box("Arm rest", chair, V(x, 0.655f, 0f), V(0.055f, 0.026f, 0.24f), "SoftBlack", 0.012f);
        }
        player.chair = chair;
        seat = chair.gameObject.AddComponent<DeskSeat>();
        seat.focusPoint = Group("Seat focus", desk, V(0, 1.0f, 0f));

        // Where the eyes go. The camera looks slightly down so the keyboard is in view.
        player.seatView = Group("Seat view", room, V(0.07f, 1.125f, 1.05f)); player.seatView.localRotation = Quaternion.Euler(8.6f, 3f, 0);
        // Standing up turns you round to face the office door.
        player.standSpot = Group("Stand spot", room, V(0.55f, 0, 0.55f), 208);
    }

    static Transform BuildSecondMonitorBody(Transform top)
    {
        Transform m = Group("Second monitor", top, V(0.555f, 0, 0.12f), 24);
        Box("Panel", m, V(0, 0.285f, 0.018f), V(0.266f, 0.455f, 0.026f), "White", 0.006f);
        Box("Neck", m, V(0, 0.15f, 0.045f), V(0.04f, 0.29f, 0.018f), "Steel", 0.006f);
        Cyl("Foot", m, V(0, 0, 0.05f), 0.095f, 0.012f, "Steel");
        return m;
    }

    // ---------- keyboards ----------

    static void BuildKeyboard(Transform top)
    {
        const float U = 0.0196f;                                // one key width
        float width = 15 * U + 0.014f, depth = 5 * U + 0.014f, baseH = 0.018f, capH = 0.0095f;
        Transform k = Group("Keyboard", top, V(0, 0.003f, 0.012f));
        k.localRotation = Quaternion.Euler(-6, 0, 0);
        Box("Case", k, V(0, baseH / 2, 0), V(width, baseH, depth), "BoardWood", 0.004f);
        Box("Plate", k, V(0, baseH, 0), V(width - 0.012f, 0.002f, depth - 0.012f), "Brass", 0.0009f);
        var caps = new List<KeyboardRig.Cap>();
        // Each entry: label, width in key units. The Input System key is looked up from the label.
        string[][] rows =
        {
            new[] { "esc:1", "1:1", "2:1", "3:1", "4:1", "5:1", "6:1", "7:1", "8:1", "9:1", "0:1", "-:1", "=:1", "del:2" },
            new[] { "tab:1.5", "Q:1", "W:1", "E:1", "R:1", "T:1", "Y:1", "U:1", "I:1", "O:1", "P:1", "[:1", "]:1", "\\:1.5" },
            new[] { "caps:1.75", "A:1", "S:1", "D:1", "F:1", "G:1", "H:1", "J:1", "K:1", "L:1", ";:1", "':1", "enter:2.25" },
            new[] { "shift:2.25", "Z:1", "X:1", "C:1", "V:1", "B:1", "N:1", "M:1", ",:1", ".:1", "/:1", "shift2:2.75" },
            new[] { "ctrl:1.25", "win:1.25", "alt:1.25", "space:6.25", "alt2:1.25", "fn:1.25", "menu:1.25", "ctrl2:1.25" }
        };
        for (int r = 0; r < rows.Length; r++)
        {
            float x = -7.5f * U, z = (2 - r) * U;
            foreach (string entry in rows[r])
            {
                int cut = entry.LastIndexOf(':');
                string label = entry.Substring(0, cut);
                float w = float.Parse(entry.Substring(cut + 1), System.Globalization.CultureInfo.InvariantCulture) * U;
                bool letter = label.Length == 1 && char.IsLetter(label[0]);
                string mat = label == "enter" || label == "esc" ? "CapOrange" : letter || label == "space" || label.Length == 1 ? "CapCream" : "CapGreen";
                Transform cap = Box(label, k, V(x + w / 2, baseH + capH / 2 + 0.004f + (r == 0 ? 0.002f : r == 1 ? 0.001f : 0), z), V(w - 0.0022f, capH, U - 0.0022f), mat, 0.0024f);
                Key key = KeyFor(label);
                if (key != Key.None) caps.Add(new KeyboardRig.Cap { key = key, cap = cap });
                if (label.Length == 1) KeyLabel(cap, label, capH / 2 + 0.0002f, Hex("#1f2926"));
                x += w;
            }
        }
        var rig = k.gameObject.AddComponent<KeyboardRig>();
        rig.player = player;
        rig.caps = caps.ToArray();
        rig.travel = 0.0045f;
    }

    static Key KeyFor(string label)
    {
        if (label.Length == 1 && char.IsLetter(label[0])) return Key.A + (label[0] - 'A');
        return label switch
        {
            "space" => Key.Space, "enter" => Key.Enter, "tab" => Key.Tab, "esc" => Key.Escape, "del" => Key.Backspace, "shift" => Key.LeftShift, "shift2" => Key.RightShift,
            "1" => Key.Digit1, "2" => Key.Digit2, "3" => Key.Digit3, "4" => Key.Digit4, "5" => Key.Digit5, "6" => Key.Digit6, "7" => Key.Digit7, "8" => Key.Digit8, "9" => Key.Digit9, "0" => Key.Digit0,
            "," => Key.Comma, "." => Key.Period, "/" => Key.Slash, ";" => Key.Semicolon, "ctrl" => Key.LeftCtrl, "alt" => Key.LeftAlt, _ => Key.None
        };
    }

    static void KeyLabel(Transform cap, string text, float height, Color color)
    {
        var go = new GameObject("Label");
        go.transform.SetParent(cap, false);
        go.transform.localPosition = V(-0.0022f, height, 0.0018f);
        go.transform.localRotation = Quaternion.Euler(90, 0, 0);
        var t = go.AddComponent<TextMeshPro>();
        t.font = uiBold; t.text = text; t.fontSize = 0.088f; t.color = color; t.alignment = TextAlignmentOptions.Center;
        t.rectTransform.sizeDelta = new Vector2(0.02f, 0.02f);
        go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    // ---------- reusable props ----------

    static GameObject Mug(Transform parent, Vector3 pos, float turn, float fill)
    {
        Transform m = Group("Mug", parent, pos, turn);
        Put("Cup", m, MeshFactory.Lathe("mug", 32, V2(0, 0), V2(0.034f, 0), V2(0.040f, 0.006f), V2(0.041f, 0.03f), V2(0.041f, 0.090f), V2(0.0395f, 0.092f), V2(0.0375f, 0.090f), V2(0.037f, 0.012f), V2(0, 0.010f)), "CeramicBlue", Vector3.zero);
        var arc = new Vector3[11];
        for (int i = 0; i < arc.Length; i++) { float a = Mathf.Lerp(-100, 100, i / 10f) * Mathf.Deg2Rad; arc[i] = V(0.038f + Mathf.Cos(a) * 0.026f, 0.047f + Mathf.Sin(a) * 0.027f, 0); }
        Put("Handle", m, MeshFactory.Tube("mug handle", 0.0052f, 10, arc), "CeramicBlue", Vector3.zero);
        Put("Coffee", m, MeshFactory.Lathe("coffee", 32, V2(0.0372f, 0), V2(0.0368f, 0.0004f), V2(0, 0.0005f)), "Coffee", V(0, fill, 0), default, false);
        return m.gameObject;
    }

    static Transform PottedPlant(Transform parent, Vector3 pos, string key, float radius, float height, string pot, int leaves, float length, float width, float lift)
    {
        Transform p = Group("Plant", parent, pos);
        Put("Pot", p, MeshFactory.Lathe("pot " + key, 28, V2(0, 0), V2(radius * 0.72f, 0), V2(radius * 0.78f, height * 0.04f), V2(radius * 0.95f, height * 0.8f), V2(radius * 1.05f, height * 0.82f), V2(radius * 1.05f, height), V2(radius * 0.92f, height), V2(radius * 0.9f, height * 0.9f)), pot, Vector3.zero);
        Cyl("Soil", p, V(0, height * 0.86f, 0), radius * 0.92f, height * 0.05f, "Soil");
        Put("Leaves", p, MeshFactory.Plant(key, leaves, length, width, lift, leaves * 7 + key.Length), "PlantLeaf", V(0, height * 0.88f, 0));
        return p;
    }

    static AudioSource Speaker(Transform parent, Vector3 pos, float near, float far)
    {
        var a = Group("Sound", parent, pos).gameObject.AddComponent<AudioSource>();
        a.playOnAwake = false; a.spatialBlend = 1f; a.spread = 25; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = near; a.maxDistance = far; a.dopplerLevel = 0;
        return a;
    }

    static void Picture(Transform parent, Vector3 pos, float turn, int kind, float w, float h, string frame)
    {
        Transform p = Group("Picture", parent, pos, turn);        // faces local -z
        Put("Print", p, MeshFactory.Sheet(w, h), "Picture" + kind, V(0, 0, -0.012f));
        Box("Top", p, V(0, h / 2, -0.012f), V(w + 0.05f, 0.025f, 0.03f), frame, 0.004f); Box("Bottom", p, V(0, -h / 2, -0.012f), V(w + 0.05f, 0.025f, 0.03f), frame, 0.004f);
        Box("Left", p, V(-w / 2 - 0.0125f, 0, -0.012f), V(0.025f, h + 0.02f, 0.03f), frame, 0.004f); Box("Right", p, V(w / 2 + 0.0125f, 0, -0.012f), V(0.025f, h + 0.02f, 0.03f), frame, 0.004f);
    }

    // ---------- the rest of the room ----------

    static void BuildOfficeFurniture()
    {
        Transform f = Group("Furniture", room, Vector3.zero);
        // Rug, a real slab so it has an edge.
        Transform rug = Group("Rug", f, V(0.1f, 0, -0.35f));
        Box("Edge", rug, V(0, 0.005f, 0), V(2.5f, 0.010f, 1.7f), "Cushion", 0.004f);
        Put("Pattern", rug, MeshFactory.Sheet(2.49f, 1.69f), "Rug", V(0, 0.0108f, 0), V(90, 0, 0), false);

        // Bookshelf on the right wall.
        Transform s = Group("Bookshelf", f, V(W - 0.17f, 0, 0.35f), -90);     // local +z points into the room
        const float sw = 1.3f, sh = 1.86f, sd = 0.3f;
        foreach (float x in new[] { -sw / 2, 0f, sw / 2 }) Box("Side", s, V(x, sh / 2, 0), V(0.028f, sh, sd), "Oak", 0.004f);
        Box("Backing", s, V(0, sh / 2, -sd / 2 + 0.008f), V(sw, sh, 0.012f), "Oak", 0.002f);
        float[] shelves = { 0.08f, 0.44f, 0.80f, 1.14f, 1.48f, sh };
        foreach (float y in shelves) Box("Shelf", s, V(0, y, 0), V(sw + 0.028f, 0.026f, sd), "Oak", 0.004f);
        Solid(s, V(0, 1, 0), V(sw, 2, sd));
        var rng = new System.Random(21);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        for (int row = 0; row < 5; row++)
            for (int half = 0; half < 2; half++)
            {
                float x = half == 0 ? -sw / 2 + 0.02f : 0.02f, end = x + sw / 2 - 0.045f, y = shelves[row] + 0.013f;
                if (row == 1 && half == 0) { Box("Storage box", s, V(-0.32f, y + 0.12f, 0.01f), V(0.5f, 0.24f, 0.24f), "Cushion", 0.015f); Box("Box label", s, V(-0.32f, y + 0.13f, 0.131f), V(0.12f, 0.05f, 0.004f), "Paper", 0.001f); continue; }
                if (row == 4 && half == 0) { PottedPlant(s, V(-0.45f, y, 0.02f), "shelf a", 0.06f, 0.1f, "Terracotta", 22, 0.17f, 0.014f, 0.8f); x = -0.30f; }
                float stop = end - R(0.02f, 0.16f);
                while (x < stop)
                {
                    float thick = R(0.018f, 0.045f), tall = R(0.19f, 0.275f), deep = R(0.15f, 0.21f);
                    if (x + thick > end) break;
                    bool lean = x + thick >= stop - 0.02f && rng.NextDouble() < 0.6;
                    Transform b = Box("Book", s, V(x + thick / 2 + (lean ? 0.022f : 0), y + tall / 2, 0.03f), V(thick, tall, deep), "Book" + rng.Next(8), 0.003f, V(0, 0, lean ? 8 : 0));
                    if (rng.NextDouble() < 0.6) Box("Band", b, V(0, tall * 0.28f, 0.0015f), V(thick + 0.0008f, 0.012f, deep), rng.NextDouble() < 0.5 ? "Brass" : "Paper", 0.001f);
                    x += thick + 0.001f;
                }
            }
        PottedPlant(s, V(0.42f, sh + 0.013f, 0), "shelf top", 0.075f, 0.12f, "Ceramic", 30, 0.30f, 0.018f, 0.55f);
        for (int i = 0; i < 3; i++) Box("Flat book", s, V(-0.3f, sh + 0.03f + i * 0.034f, 0), V(0.24f - i * 0.02f, 0.032f, 0.18f), "Book" + (i * 2 + 1), 0.003f, V(0, i * 9 - 6, 0));

        // A small home lab: battery for the house, network switch, file server.
        Transform lab = Group("Home lab", f, V(-W + 0.27f, 0, -0.55f), 90);
        Box("Cabinet", lab, V(0, 0.36f, 0), V(1.15f, 0.72f, 0.44f), "Oak", 0.006f); Box("Counter", lab, V(0, 0.735f, 0.005f), V(1.2f, 0.03f, 0.48f), "Walnut", 0.008f);
        for (int i = 0; i < 2; i++) Box("Cupboard door", lab, V(-0.285f + i * 0.57f, 0.36f, 0.226f), V(0.55f, 0.66f, 0.018f), "Panelling", 0.004f);
        Box("House battery", lab, V(-0.33f, 0.93f, 0), V(0.36f, 0.36f, 0.3f), "White", 0.02f);
        for (int i = 0; i < 4; i++) Box("Charge light", lab, V(-0.42f + i * 0.06f, 0.99f, 0.151f), V(0.04f, 0.012f, 0.004f), "LedReady", 0.001f);
        for (int r = 0; r < 3; r++)
        {
            Box("Rack unit", lab, V(0.2f, 0.80f + r * 0.085f, 0), V(0.46f, 0.075f, 0.32f), r == 1 ? "Black" : "SoftBlack", 0.005f);
            for (int i = 0; i < 6; i++) Box("Light", lab, V(0.03f + i * 0.03f, 0.80f + r * 0.085f, 0.162f), V(0.008f, 0.008f, 0.003f), (i * 7 + r * 3) % 4 == 0 ? "LedBusy" : "LedReady", 0.0005f);
        }
        Solid(lab, V(0, 0.6f, 0), V(1.2f, 1.2f, 0.5f));

        // Reading corner.
        Transform a = Group("Armchair", f, V(1.75f, 0, -1.45f), -40);
        Box("Seat", a, V(0, 0.30f, 0.02f), V(0.62f, 0.20f, 0.66f), "Armchair", 0.05f); Box("Seat cushion", a, V(0, 0.44f, 0.05f), V(0.58f, 0.14f, 0.60f), "Armchair", 0.06f);
        Box("Back", a, V(0, 0.64f, -0.30f), V(0.80f, 0.72f, 0.18f), "Armchair", 0.08f, V(-11, 0, 0));
        foreach (float x in new[] { -0.37f, 0.37f }) Box("Arm", a, V(x, 0.40f, 0.02f), V(0.15f, 0.40f, 0.68f), "Armchair", 0.065f);
        foreach (float x in new[] { -0.32f, 0.32f }) foreach (float z in new[] { -0.27f, 0.29f }) Put("Foot", a, MeshFactory.Lathe("chair foot", 14, V2(0, 0), V2(0.014f, 0), V2(0.024f, 0.21f), V2(0, 0.21f)), "Walnut", V(x, 0, z));
        Box("Cushion", a, V(0.05f, 0.63f, -0.13f), V(0.38f, 0.38f, 0.13f), "Cushion", 0.06f, V(-20, 8, 6));
        Solid(a, V(0, 0.5f, 0), V(0.9f, 1, 0.8f));

        Transform fl = Group("Floor lamp", f, V(2.2f, 0, -0.72f));
        Cyl("Base", fl, Vector3.zero, 0.13f, 0.022f, "Black"); Cyl("Pole", fl, V(0, 0.02f, 0), 0.011f, 1.42f, "Brass");
        Put("Shade", fl, MeshFactory.Lathe("floor shade", 36, V2(0.19f, 0), V2(0.14f, 0.24f)), "ShadeOff", V(0, 1.34f, 0));
        Solid(fl, V(0, 0.5f, 0), V(0.2f, 1, 0.2f));

        // Big plant by the window, small ones on the sill.
        Transform big = PottedPlant(f, V(-2.02f, 0, 1.72f), "floor", 0.17f, 0.32f, "Terracotta", 34, 0.85f, 0.055f, 1.25f);
        Solid(big, V(0, 0.4f, 0), V(0.35f, 0.8f, 0.35f));
        PottedPlant(f, V(-1.05f, WinB + 0.018f, D - 0.03f), "sill a", 0.05f, 0.085f, "Terracotta", 26, 0.13f, 0.012f, 1.2f);
        PottedPlant(f, V(0.97f, WinB + 0.018f, D - 0.03f), "sill b", 0.045f, 0.075f, "CeramicBlue", 14, 0.12f, 0.02f, 1.0f);

        // Pictures and a cork board.
        Picture(f, V(-W, 1.62f, -0.98f), -90, 0, 0.42f, 0.53f, "Oak"); Picture(f, V(-W, 1.66f, -0.42f), -90, 2, 0.32f, 0.40f, "Black");
        Picture(f, V(0.75f, 1.6f, -D), 180, 1, 0.46f, 0.58f, "Walnut");
        Transform board = Group("Cork board", f, V(1.86f, 1.5f, D - 0.012f));
        Box("Cork", board, Vector3.zero, V(0.62f, 0.46f, 0.014f), "Cork", 0.002f);
        foreach (float y in new[] { -0.235f, 0.235f }) Box("Frame", board, V(0, y, -0.004f), V(0.66f, 0.025f, 0.026f), "Oak", 0.004f);
        foreach (float x in new[] { -0.318f, 0.318f }) Box("Frame", board, V(x, 0, -0.004f), V(0.025f, 0.46f, 0.026f), "Oak", 0.004f);
        string[] notes = { "NoteYellow", "NotePink", "NoteBlue", "Paper", "NoteYellow", "NotePink" };
        for (int i = 0; i < 6; i++)
        {
            Vector3 at = V(-0.19f + (i % 3) * 0.19f, i < 3 ? 0.10f : -0.10f, -0.009f);
            Box("Note", board, at, V(0.10f, i == 3 ? 0.14f : 0.10f, 0.0015f), notes[i], 0.0005f, V(0, 0, (i * 37 % 13) - 6));
            Put("Pin", board, MeshFactory.Lathe("pin", 10, V2(0, 0), V2(0.004f, 0), V2(0.0055f, 0.006f), V2(0, 0.009f)), "Red", at + V(0, 0.038f, -0.001f), V(-90, 0, 0), false);
        }

        // Ceiling lamp. It stays off: too bright for tonight.
        Transform pend = Group("Ceiling lamp", f, V(0.1f, H, -0.55f));
        Cyl("Rose", pend, V(0, -0.02f, 0), 0.05f, 0.02f, "Brass"); Cyl("Cord", pend, V(0, -0.15f, 0), 0.003f, 0.14f, "Black", default, 8);
        Put("Shade", pend, MeshFactory.Lathe("pendant", 36, V2(0.20f, 0), V2(0.185f, 0.05f), V2(0.11f, 0.13f), V2(0.03f, 0.165f), V2(0, 0.167f)), "CeramicBlue", V(0, -0.31f, 0));
        Put("Inside", pend, MeshFactory.Lathe("pendant in", 36, V2(0, 0.16f), V2(0.105f, 0.126f), V2(0.18f, 0.048f), V2(0.198f, 0)), "White", V(0, -0.31f, 0));
        sound.windowSpeaker = Speaker(room, V(0, 1.6f, D), 1f, 5);
    }

    // ---------- trees ----------

    static void Tree(Transform g, Vector3 pos, float size, int seed)
    {
        var rng = new System.Random(seed);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        Transform t = Group("Tree", g, pos, R(0, 360));
        t.localScale = Vector3.one * size;
        Put("Trunk", t, MeshFactory.Lathe("trunk" + seed, 12, V2(0.17f, 0), V2(0.11f, 0.25f), V2(0.085f, 1.0f), V2(0.06f, 1.8f), V2(0, 2.3f)), "Bark", Vector3.zero);
        var balls = new List<Vector4>();
        for (int i = 0; i < 9; i++) { float a = i * 2.4f; float r = i < 6 ? 0.55f : 0.2f; balls.Add(new Vector4(Mathf.Cos(a) * r, R(1.45f, 2.0f) + (i >= 6 ? 0.55f : 0), Mathf.Sin(a) * r, R(0.42f, 0.62f))); }
        Put("Crown", t, MeshFactory.Leaves("crown" + seed, balls.ToArray(), 9000, 0.085f, seed, Vector3.one), "TreeLeaf", Vector3.zero);
    }
}
