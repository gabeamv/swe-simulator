using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

// The lodge: ground floor, cellar, doors, machines and furniture. All sizes are in metres.
// +z is north. The front door is on the south side (-z), the back door north, the patio door west, the cellar hatch east.
// Ground floor: x -6.5 to 6.5, z -4.5 to 4.5, floor at y = 0. Cellar floor at y = -2.9.
public static partial class SceneBuilder
{
    const float Cellar = -2.9f, T = 0.16f, Top = 2.6f;
    static Transform house;

    struct Hole { public float from, to, bottom, top; public Hole(float f, float t, float b, float tp) { from = f; to = t; bottom = b; top = tp; } }

    static readonly List<Light> houseLights = new List<Light>();
    static readonly List<Renderer> bulbs = new List<Renderer>();
    static readonly List<Interactable> usable = new List<Interactable>();
    static readonly List<AmmoPickup> pickups = new List<AmmoPickup>();

    /// <summary>A box with a collider whose texture lines up with its neighbours.</summary>
    static Transform Block(string name, Transform parent, Vector3 centre, Vector3 size, string mat, bool solid = true)
    {
        Transform t = Put(name, parent, MeshFactory.Slab(size, centre), mat, centre);
        if (solid) t.gameObject.AddComponent<BoxCollider>().size = size;
        return t;
    }

    /// <summary>A straight wall along x or z with door and window holes cut out of it.</summary>
    static void Wall(string name, bool alongX, float at, float from, float to, float y0, float y1, string mat, params Hole[] holes)
    {
        void Piece(float a, float b, float lo, float hi)
        {
            if (b - a < 0.01f || hi - lo < 0.01f) return;
            Vector3 c = alongX ? V((a + b) / 2, (lo + hi) / 2, at) : V(at, (lo + hi) / 2, (a + b) / 2);
            Block(name, house, c, alongX ? V(b - a, hi - lo, T) : V(T, hi - lo, b - a), mat);
        }
        float done = from;
        foreach (Hole h in holes)
        {
            Piece(done, h.from, y0, y1);
            Piece(h.from, h.to, y0, y0 + h.bottom);
            Piece(h.from, h.to, y0 + h.top, y1);
            done = h.to;
            // A wooden frame around the hole.
            float mid = (h.from + h.to) / 2, wide = h.to - h.from, high = h.top - h.bottom, my = y0 + (h.bottom + h.top) / 2;
            Vector3 P(float along, float y) => alongX ? V(along, y, at) : V(at, y, along);
            Vector3 S(float along, float y) => alongX ? V(along, y, T + 0.07f) : V(T + 0.07f, y, along);
            Box("Frame", house, P(h.from - 0.03f, my), S(0.1f, high), "Trim"); Box("Frame", house, P(h.to + 0.03f, my), S(0.1f, high), "Trim");
            if (y1 - y0 - h.top > 0.05f) Box("Frame", house, P(mid, y0 + h.top + 0.04f), S(wide + 0.16f, 0.1f), "Trim");
            if (h.bottom > 0) Box("Frame", house, P(mid, y0 + h.bottom - 0.02f), S(wide + 0.2f, 0.07f), "Trim");
        }
        Piece(done, to, y0, y1);
    }

    static Hole Door(float centre, float width = 1.0f) => new Hole(centre - width / 2, centre + width / 2, 0, 2.1f);

    // Glass and iron bars: you can see and shoot out, nobody can climb in.
    static void Window(bool alongX, float at, float from, float to, float bottom, float top)
    {
        float w = to - from, h = top - bottom;
        Vector3 c = alongX ? V((from + to) / 2, (bottom + top) / 2, at) : V(at, (bottom + top) / 2, (from + to) / 2);
        Transform t = Group("Barred window", house, c, alongX ? 0 : 90);
        Put("Glass", t, MeshFactory.Box(V(w, h, 0.01f), 0.001f), "Glass", V(0, 0, 0), default, false);
        int bars = Mathf.RoundToInt(w / 0.24f);
        for (int i = 1; i < bars; i++) Cyl("Bar", t, V(-w / 2 + w * i / bars, -h / 2, 0), 0.011f, h, "GunMetal", default, 8);
        Box("Cross bar", t, V(0, 0, 0), V(w, 0.03f, 0.02f), "GunMetal");
        Transform wall = Group("Player only", t, Vector3.zero);
        Solid(wall, Vector3.zero, V(w, h, 0.1f));
        wall.gameObject.layer = PlayerOnly;
    }

    static void BuildHouse()
    {
        houseLights.Clear(); bulbs.Clear(); usable.Clear(); pickups.Clear();
        house = Group("Lodge", null, Vector3.zero);
        const string P = "WallPlanks", C = "Concrete";

        // Ground floor slab, with a hole for the cellar stairs. Its underside is the cellar ceiling.
        Block("Floor west", house, V(-3.9f, -0.125f, 0), V(5.2f, 0.25f, 9), "Floor");
        Block("Floor hall", house, V(-0.65f, -0.125f, -1.8f), V(1.3f, 0.25f, 5.4f), "Floor");
        Block("Floor east", house, V(3.25f, -0.125f, 0), V(6.5f, 0.25f, 9), "Floor");
        Block("Kitchen tiles", house, V(3.9f, 0.004f, 1.95f), V(5.1f, 0.008f, 5.0f), "Tiles", false);
        Block("Ceiling", house, V(0, Top + 0.06f, 0), V(13.1f, 0.12f, 9.1f), "Ceiling");
        for (int i = 0; i < 6; i++) Box("Beam", house, V(-5.2f + i * 2.1f, Top - 0.07f, 0), V(0.14f, 0.16f, 8.9f), "Trim");

        Wall("Front wall", true, -4.5f, -6.58f, 6.58f, 0, Top, P, new Hole(-4.8f, -3.0f, 0.9f, 2.0f), Door(0, 1.1f), new Hole(3.2f, 4.6f, 1.05f, 2.0f));
        Wall("Back wall", true, 4.5f, -6.58f, 6.58f, 0, Top, P, new Hole(1.9f, 3.2f, 1.1f, 2.0f), Door(4.55f, 1.1f));
        Wall("West wall", false, -6.5f, -4.42f, 4.42f, 0, Top, P, Door(0, 1.6f));
        Wall("East wall", false, 6.5f, -4.42f, 4.42f, 0, Top, P, new Hole(1.4f, 2.9f, 1.1f, 2.0f));
        Window(true, -4.5f, -4.8f, -3.0f, 0.9f, 2.0f); Window(true, -4.5f, 3.2f, 4.6f, 1.05f, 2.0f);
        Window(true, 4.5f, 1.9f, 3.2f, 1.1f, 2.0f); Window(false, 6.5f, 1.4f, 2.9f, 1.1f, 2.0f);
        Wall("Living room wall", false, -1.38f, -4.42f, 4.42f, 0, Top, P, Door(-1.35f, 1.1f));
        Wall("Hall east wall", false, 1.3f, -4.42f, 0.82f, 0, Top, P, Door(-1.65f), Door(0.2f));
        Wall("Hall partition", true, -2.5f, -1.3f, 1.22f, 0, Top, P, Door(0));
        Wall("Kitchen wall", true, -0.6f, 1.38f, 6.42f, 0, Top, P, Door(5.5f, 1.1f));
        Wall("Pantry end", true, 0.9f, 0.0f, 1.38f, 0, Top, P);
        Wall("Stair wall", false, 0.08f, 0.98f, 4.42f, -0.25f, Top, P);
        Block("Stair wall below", house, V(-1.38f, -0.125f, 2.7f), V(T, 0.25f, 3.6f), P);

        // Cellar.
        Block("Cellar floor", house, V(0.2f, Cellar - 0.1f, 1.4f), V(12.8f, 0.2f, 10.2f), "ConcreteFloor");
        Wall("Cellar west", false, -6f, -3.58f, 6.38f, Cellar, -0.25f, C);
        Wall("Cellar south", true, -3.5f, -5.92f, 6.08f, Cellar, -0.25f, C);
        Wall("Cellar north", true, 6.3f, -5.92f, 6.08f, Cellar, -0.25f, C);
        Wall("Cellar east", false, 6f, -3.42f, 6.22f, Cellar, -0.25f, C, new Hole(-2.35f, -1.25f, 0, 2.25f));
        Wall("Control room wall", false, -1.4f, -3.42f, 4.37f, Cellar, -0.25f, C, Door(-2.2f));
        Wall("Laundry wall", true, 1.4f, -5.92f, -1.48f, Cellar, -0.25f, C, Door(-4.9f));
        Wall("Passage wall", true, 4.45f, -5.92f, 5.92f, Cellar, -0.25f, C, Door(-3.6f), new Hole(-1.32f, 0.0f, 0, 2.65f), Door(3.1f, 1.2f));
        Wall("Stair side", false, 0.08f, 0.9f, 4.37f, Cellar, -0.25f, C);
        Wall("Stair back", true, 0.95f, -1.32f, 0.16f, Cellar, -0.25f, C);
        Block("Passage ceiling", house, V(0, -0.27f, 5.4f), V(12, 0.03f, 1.8f), C, false);

        BuildRoof();
        StairTrap stairs = BuildStairs();
        BuildZones();
        stairs.zone = zone["stairs"];
        BuildEntries();
        BuildMachines(stairs);
        FurnishUpstairs();
        FurnishCellar();
        BuildSecurityCameras();
        PlayerOnlyWalls();

        game.pickups = pickups.ToArray();
    }

    static void BuildRoof()
    {
        const float rise = 2.6f, half = 5.3f;
        float slope = Mathf.Atan2(rise, half) * Mathf.Rad2Deg, length = Mathf.Sqrt(rise * rise + half * half) + 0.1f;
        for (int s = -1; s <= 1; s += 2)
            Box("Roof", house, V(0, Top + 0.1f + rise / 2, s * half / 2), V(14.4f, 0.14f, length), "Roof", 0.02f, V(s * slope, 0, 0));
        foreach (float x in new[] { -6.5f, 6.5f }) Put("Gable", house, MeshFactory.Gable(9.1f, rise * 4.55f / half), "WallPlanks", V(x, Top + 0.1f, 0));
        Block("Chimney", house, V(-5.6f, 4.4f, -2.6f), V(0.7f, 3.8f, 0.7f), "Concrete", false);

        // Porch.
        Block("Porch deck", house, V(0, 0.01f, -5.4f), V(3.4f, 0.02f, 1.7f), "Floor", false);
        Box("Porch roof", house, V(0, 2.62f, -5.5f), V(3.8f, 0.1f, 2.2f), "Roof", 0.02f, V(-9, 0, 0));
        foreach (float x in new[] { -1.6f, 1.6f }) { Transform p = Box("Porch post", house, V(x, 1.22f, -6.2f), V(0.13f, 2.45f, 0.13f), "Trim"); Solid(p, Vector3.zero, V(0.13f, 2.45f, 0.13f)); }
        Bulkhead("Porch lamp", V(0.95f, 2.25f, -4.68f), V(0, 0, -1), new Color(1f, 0.80f, 0.55f), 9f, 15f);
        Bulkhead("Back lamp", V(3.7f, 2.3f, 4.66f), V(0, 0, 1), new Color(0.72f, 0.86f, 1f), 8f, 15f);
        Bulkhead("Patio lamp", V(-6.66f, 2.35f, 1.2f), V(-1, 0, 0), new Color(1f, 0.80f, 0.55f), 8f, 15f);
        Bulkhead("Hatch lamp", V(6.66f, 2.3f, -0.6f), V(1, 0, 0), new Color(0.72f, 0.86f, 1f), 8f, 15f);
    }

    static void Bulkhead(string name, Vector3 pos, Vector3 way, Color color, float power, float range)
    {
        Transform t = Group(name, house, pos);
        t.rotation = Quaternion.LookRotation(way);
        Put("Base", t, MeshFactory.Cylinder(0.09f, 0.04f, 16), "GunMetal", V(0, 0, 0), V(90, 0, 0));
        bulbs.Add(Put("Bulb", t, MeshFactory.Box(V(0.09f, 0.09f, 0.08f), 0.04f), "Bulb", V(0, 0, 0.07f), default, false).GetComponent<Renderer>());
        houseLights.Add(Lamp("Light", t, V(0, 0, 0.25f), LightType.Point, color, power, range));
    }

    static Light Ceiling(string name, Vector3 pos, Color color, float power, float range, bool shadows, string bulb = "Bulb")
    {
        Transform t = Group(name, house, pos);
        Cyl("Cord", t, V(0, 0.12f, 0), 0.006f, 0.4f, "Black", default, 6);
        Put("Shade", t, MeshFactory.Lathe("lamp shade", 24, new Vector2(0.17f, 0), new Vector2(0.05f, 0.11f), new Vector2(0.02f, 0.14f)), "GunMetal", Vector3.zero, default, false);
        bulbs.Add(Put("Bulb", t, MeshFactory.Box(Vector3.one * 0.07f, 0.034f), bulb, V(0, 0.02f, 0), default, false).GetComponent<Renderer>());
        Light l = Lamp("Light", t, V(0, -0.08f, 0), LightType.Point, color, power, range, shadows);
        houseLights.Add(l);
        return l;
    }

    // ---------- stairs and hatch ----------

    static StairTrap BuildStairs()
    {
        Transform s = Group("Cellar stairs", house, Vector3.zero);
        float run = 3.6f, drop = -Cellar, len = Mathf.Sqrt(run * run + drop * drop), slope = Mathf.Atan2(drop, run) * Mathf.Rad2Deg;
        // People walk on this invisible ramp; the treads are only for the eye.
        Transform ramp = Group("Ramp", s, V(-0.66f, 0, 0.9f));
        ramp.localRotation = Quaternion.Euler(slope, 0, 0);
        Solid(ramp, V(0, -0.1f, len / 2), V(1.32f, 0.2f, len));
        const int steps = 14;
        var treads = new Transform[steps];
        for (int i = 0; i < steps; i++)
            treads[i] = Box("Tread " + (i + 1), s, V(-0.66f, -(i + 0.6f) * drop / steps, 0.9f + (i + 0.5f) * run / steps), V(1.26f, 0.045f, run / steps + 0.03f), "Wood");
        foreach (float x in new[] { -1.29f, -0.03f })
            Box("Stringer", s, V(x, Cellar / 2 - 0.09f, 2.7f), V(0.05f, 0.26f, len), "Trim", 0.006f, V(slope, 0, 0));
        Put("Handrail", s, MeshFactory.Tube("stair rail", 0.024f, 8, V(-0.06f, 0.9f, 1.0f), V(-0.06f, Cellar + 0.95f, 4.4f)), "Wood", Vector3.zero);
        var trap = s.gameObject.AddComponent<StairTrap>();
        trap.treads = treads;
        trap.bottom = Group("Bottom", s, V(-0.66f, Cellar, 5.3f));
        return trap;
    }

    // ---------- rooms the sensors know ----------

    static readonly Dictionary<string, Zone> zone = new Dictionary<string, Zone>();

    static Zone AddZone(string name, Vector3 min, Vector3 max, Vector3 search)
    {
        var z = Group("Zone " + name, house, (min + max) / 2).gameObject.AddComponent<Zone>();
        z.game = game; z.displayName = name;
        z.bounds.SetMinMax(min, max);
        z.basement = min.y < -1;
        z.searchSpot = Group("Search spot", z.transform, search - z.transform.position);
        zone[name] = z;
        return z;
    }

    static void BuildZones()
    {
        zone.Clear();
        AddZone("front hall", V(-1.3f, 0, -4.6f), V(1.3f, 2.6f, -2.5f), V(0, 0, -3.5f));
        AddZone("hall", V(-1.3f, 0, -2.5f), V(1.3f, 2.6f, 0.9f), V(0, 0, -0.8f));
        AddZone("living room", V(-6.6f, 0, -4.5f), V(-1.38f, 2.6f, 4.5f), V(-3.6f, 0, -0.9f));
        AddZone("kitchen", V(1.3f, 0, -0.6f), V(6.5f, 2.6f, 4.6f), V(4.9f, 0, 1.6f));
        AddZone("utility room", V(1.3f, 0, -4.5f), V(6.5f, 2.6f, -0.6f), V(3.4f, 0, -2.2f));
        AddZone("stairs", V(-1.35f, Cellar, 0.9f), V(0.05f, 1.6f, 4.5f), V(-0.66f, Cellar, 5.3f));
        AddZone("cellar passage", V(-6, Cellar, 4.5f), V(6, -0.25f, 6.3f), V(1.4f, Cellar, 5.4f));
        AddZone("cellar store", V(-1.4f, Cellar, -3.5f), V(6.2f, -0.25f, 4.45f), V(3.2f, Cellar, -1.6f));
        AddZone("laundry", V(-6, Cellar, 1.4f), V(-1.4f, -0.25f, 4.45f), V(-3.6f, Cellar, 2.8f));
        AddZone("control room", V(-6, Cellar, -3.5f), V(-1.4f, -0.25f, 1.4f), V(-3.2f, Cellar, -0.6f));
        var all = new List<Zone>(zone.Values);
        game.zones = all.ToArray();
        game.searchZones = new[] { zone["hall"], zone["living room"], zone["kitchen"], zone["utility room"], zone["cellar store"], zone["laundry"], zone["control room"] };
    }

    // ---------- outside doors and shutters ----------

    static Entry AddEntry(string name, Side side, Vector3 pos, float turn, float width, bool twoLeaves)
    {
        Transform t = Group(name, house, pos, turn);          // local +z points into the house
        var e = t.gameObject.AddComponent<Entry>();
        e.game = game; e.side = side; e.displayName = name;
        e.outsideSpot = Group("Outside spot", t, V(0, 0, -1.0f));
        e.insideSpot = Group("Inside spot", t, V(0, 0, 1.2f));
        float leaf = twoLeaves ? width / 2 : width;
        e.leafA = Leaf(t, V(-width / 2, 0, 0), leaf - 0.01f, 1, "DoorWood");
        e.openTurnA = V(0, -105, 0);
        if (twoLeaves) { e.leafB = Leaf(t, V(width / 2, 0, 0), leaf - 0.01f, -1, "DoorWood"); e.openTurnB = V(0, 105, 0); }
        e.blocker = Blocker(t, V(0, 1, 0), V(width + 0.3f, 2, 0.7f));
        e.doorCollider = MovingWall("Door collider", t, V(0, 1.05f, 0), V(width, 2.1f, 0.08f));

        Transform s = Group(name + " shutter", t, V(0, 0, -0.17f));
        Box("Housing", s, V(0, 2.2f, 0), V(width + 0.3f, 0.24f, 0.2f), "GunMetal", 0.03f);
        foreach (float x in new[] { -width / 2 - 0.05f, width / 2 + 0.05f }) Box("Rail", s, V(x, 1.05f, 0), V(0.07f, 2.1f, 0.08f), "GunMetal");
        Transform curtain = Group("Curtain", s, V(0, 2.1f, 0));
        Put("Slats", curtain, MeshFactory.Slab(V(width + 0.04f, 2.1f, 0.03f), V(0, -1.05f, 0)), "Shutter", V(0, -1.05f, 0));
        e.shutterCollider = MovingWall("Shutter collider", s, V(0, 1.05f, 0), V(width, 2.1f, 0.05f));
        var shutter = s.gameObject.AddComponent<Shutter>();
        shutter.curtain = curtain;
        e.shutter = shutter;
        return e;
    }

    static Transform Leaf(Transform parent, Vector3 hinge, float width, int way, string mat)
    {
        Transform h = Group("Hinge", parent, hinge);
        Box("Leaf", h, V(way * width / 2, 1.04f, 0), V(width, 2.06f, 0.055f), mat, 0.008f);
        foreach (float y in new[] { 0.52f, 1.5f }) foreach (float z in new[] { -0.03f, 0.03f })
            Box("Panel", h, V(way * width / 2, y, z), V(width - 0.26f, 0.72f, 0.02f), mat, 0.012f);
        foreach (float z in new[] { -0.06f, 0.06f }) Box("Handle", h, V(way * (width - 0.09f), 1.0f, z), V(0.03f, 0.16f, 0.03f), "Steel", 0.01f);
        return h;
    }

    static NavMeshObstacle Blocker(Transform parent, Vector3 centre, Vector3 size)
    {
        var o = Group("Route blocker", parent, Vector3.zero).gameObject.AddComponent<NavMeshObstacle>();
        o.shape = NavMeshObstacleShape.Box; o.center = centre; o.size = size;
        o.carving = true; o.carveOnlyStationary = false;
        return o;
    }

    static Collider MovingWall(string name, Transform parent, Vector3 centre, Vector3 size)
    {
        var c = Group(name, parent, centre).gameObject.AddComponent<BoxCollider>();
        c.size = size;
        c.gameObject.layer = Moving;
        return c;
    }

    static void BuildEntries()
    {
        Entry front = AddEntry("Front door", Side.Front, V(0, 0, -4.5f), 0, 1.1f, false);
        Entry back = AddEntry("Back door", Side.Back, V(4.55f, 0, 4.5f), 180, 1.1f, false);
        Entry patio = AddEntry("Patio door", Side.Patio, V(-6.5f, 0, 0), 90, 1.6f, true);
        patio.doorSeconds = 4;

        // Cellar hatch: steps going down from the east side, under two sloping doors.
        Transform t = Group("Cellar hatch", house, V(8.9f, 0, -1.8f));
        var hatch = t.gameObject.AddComponent<Entry>();
        hatch.game = game; hatch.side = Side.Hatch; hatch.displayName = "Cellar hatch";
        hatch.doorSeconds = 16;
        hatch.outsideSpot = Group("Outside spot", t, V(1.6f, 0, 0));
        hatch.insideSpot = Group("Inside spot", t, V(4.6f - 8.9f, Cellar, 0));
        foreach (int side in new[] { -1, 1 })
        {
            Transform h = Group("Hinge", t, V(-0.85f, 0.07f, side * 0.6f));
            Box("Leaf", h, V(0, 0, -side * 0.3f), V(3.1f, 0.05f, 0.59f), "PaleWood", 0.01f);
            for (int i = -1; i <= 1; i++) Box("Batten", h, V(i * 1.1f, 0.035f, -side * 0.3f), V(0.1f, 0.03f, 0.5f), "GunMetal");
            if (side < 0) { hatch.leafA = h; hatch.openTurnA = V(-125, 0, 0); } else { hatch.leafB = h; hatch.openTurnB = V(125, 0, 0); }
        }
        hatch.blocker = Blocker(t, V(0.1f, -0.4f, 0), V(1.2f, 1.6f, 1.4f));
        hatch.doorCollider = MovingWall("Door collider", t, V(-0.85f, 0.05f, 0), V(3.1f, 0.08f, 1.2f));
        float run = 3.6f, len = Mathf.Sqrt(run * run + Cellar * Cellar), slope = Mathf.Atan2(-Cellar, run) * Mathf.Rad2Deg;
        Transform ramp = Group("Ramp", house, V(9.6f, 0, -1.8f), -90);
        ramp.localRotation = Quaternion.Euler(slope, -90, 0);
        Solid(ramp, V(0, -0.1f, len / 2), V(1.2f, 0.2f, len));
        for (int i = 0; i < 14; i++) Block("Hatch step", house, V(9.6f - (i + 0.5f) * run / 14, -(i + 1f) * -Cellar / 14 + 0.01f, -1.8f), V(run / 14, -Cellar / 14, 1.2f), "Concrete", false);
        foreach (float z in new[] { -2.48f, -1.12f }) Block("Hatch side", house, V(7.8f, Cellar / 2 - 0.13f, z), V(3.6f, -Cellar + 0.1f, T), "Concrete");
        Block("Hatch end", house, V(9.68f, -0.6f, -1.8f), V(T, 0.9f, 1.5f), "Concrete", false);
        foreach (float z in new[] { -2.47f, -1.13f }) Box("Hatch kerb", house, V(8.05f, 0.03f, z), V(3.2f, 0.12f, 0.14f), "Concrete", 0.02f);

        game.entries = new[] { front, back, patio, hatch };
        game.spawnPoints = new[]
        {
            Group("Spawn front", house, V(1, 0, -25)), Group("Spawn back", house, V(4, 0, 25)),
            Group("Spawn patio", house, V(-26, 0, 1)), Group("Spawn hatch", house, V(25, 0, -4))
        };
    }

    // The player has nowhere to run: the woods are full of them.
    static void PlayerOnlyWalls()
    {
        Transform w = Group("Player stays inside", house, Vector3.zero);
        Solid(w, V(0, 1.2f, -4.5f), V(1.2f, 2.6f, 0.2f));
        Solid(w, V(4.55f, 1.2f, 4.5f), V(1.2f, 2.6f, 0.2f));
        Solid(w, V(-6.5f, 1.2f, 0), V(0.2f, 2.6f, 1.8f));
        Solid(w, V(6.05f, -1.6f, -1.8f), V(0.2f, 2.8f, 1.3f));
        w.gameObject.layer = PlayerOnly;
    }

    // ---------- machines ----------

    static T Setup<T>(T m, MachineId id, string name, Circuit circuit, float cooldown) where T : Machine
    {
        m.game = game; m.id = id; m.displayName = name; m.circuit = circuit; m.cooldown = cooldown;
        return m;
    }

    static void BuildMachines(StairTrap stairs)
    {
        // The slamming door in the hall. Local +z points back towards the front door, the way it throws people.
        Transform d = Group("Slam door", house, V(0, 0, -2.5f), 180);
        SlamDoor slam = Setup(d.gameObject.AddComponent<SlamDoor>(), MachineId.SlamDoor, "Slam door", Circuit.SlamDoor, 14);
        slam.hinge = Leaf(d, V(-0.5f, 0, 0), 0.99f, 1, "DoorWood");
        Box("Plate", slam.hinge, V(0.5f, 1.05f, 0), V(0.9f, 0.5f, 0.075f), "GunMetal");
        Box("Motor", d, V(0, 2.2f, -0.14f), V(0.7f, 0.12f, 0.12f), "GunMetal", 0.02f);
        slam.blocker = Blocker(d, V(0, 1, 0), V(1.3f, 2, 0.6f));
        slam.leaf = MovingWall("Leaf collider", d, V(0, 1.05f, 0), V(1, 2.1f, 0.08f));
        slam.doorway = new Bounds(V(0, 1.2f, -2.6f), V(1.3f, 2.6f, 1.5f));

        // Living room: strobe lamps on stands, and the TV.
        Transform st = Group("Strobe lamps", house, Vector3.zero);
        Strobe strobe = Setup(st.gameObject.AddComponent<Strobe>(), MachineId.Strobe, "Strobe lamps", Circuit.Strobe, 16);
        strobe.zone = zone["living room"];
        strobe.lamps = new[] { WorkLamp(st, V(-6.05f, 0, -3.2f), V(-3.5f, 1.2f, 0.4f)), WorkLamp(st, V(-1.85f, 0, 4.0f), V(-4.0f, 1.2f, 0.2f)) };

        Transform tvStand = Group("Television", house, V(-4.1f, 0, 4.12f));
        Solid(tvStand, V(0, 0.3f, 0), V(1.7f, 0.6f, 0.45f));
        Box("Cabinet", tvStand, V(0, 0.28f, 0), V(1.7f, 0.5f, 0.44f), "Wood", 0.015f);
        Box("Set", tvStand, V(0, 0.97f, 0.05f), V(1.2f, 0.72f, 0.07f), "Black", 0.015f);
        Television tv = Setup(tvStand.gameObject.AddComponent<Television>(), MachineId.Television, "TV lure", Circuit.Television, 22);
        tv.screen = Put("Screen", tvStand, MeshFactory.Sheet(1.12f, 0.64f), "ScreenOff", V(0, 0.97f, 0.012f), default, false).GetComponent<Renderer>();
        tv.screenOn = M("ScreenOn"); tv.screenOff = M("ScreenOff");
        tv.glow = Lamp("Glow", tvStand, V(0, 1.0f, -0.5f), LightType.Point, new Color(0.55f, 0.72f, 1f), 0, 6);
        tv.speaker = Speaker(tvStand, V(0, 1, 0), 20);
        tv.lureSpot = Group("Lure spot", tvStand, V(0, 0, -1.5f));
        tv.zone = zone["living room"];
        game.television = tv;

        // Kitchen: sprinklers above, live floor below.
        Transform k = Group("Kitchen sprinklers", house, V(3.9f, 0, 1.95f));
        Sprinklers sprinklers = Setup(k.gameObject.AddComponent<Sprinklers>(), MachineId.Sprinklers, "Sprinklers", Circuit.Kitchen, 18);
        sprinklers.zone = zone["kitchen"];
        Put("Pipe", k, MeshFactory.Tube("sprinkler pipe", 0.025f, 8, V(-2.4f, 2.42f, 0), V(2.5f, 2.42f, 0)), "Red", Vector3.zero);
        sprinklers.sprays = new[] { Spray(k, V(-1.3f, 2.36f, 0)), Spray(k, V(1.3f, 2.36f, 0)) };
        sprinklers.hiss = Speaker(k, V(0, 1.5f, 0), 14);
        Transform puddle = Put("Puddle", k, MeshFactory.Plane(5.0f, 4.9f), "Water", V(0, 0.014f, 0), default, false);
        sprinklers.puddle = puddle.GetComponent<Renderer>();
        sprinklers.puddle.enabled = false;
        LiveFloor live = Setup(Group("Live floor", house, V(3.9f, 0, 1.95f)).gameObject.AddComponent<LiveFloor>(), MachineId.LiveFloor, "Live floor", Circuit.Kitchen, 15);
        live.zone = zone["kitchen"]; live.water = sprinklers;
        live.sparks = Lamp("Sparks", live.transform, V(0, 0.35f, 0), LightType.Point, new Color(0.55f, 0.75f, 1f), 0, 6);

        Setup(stairs, MachineId.Stairs, "Drop stairs", Circuit.Stairs, 24);
        Shutter sf = Setup(game.EntryAt(Side.Front).shutter, MachineId.ShutterFront, "Front shutter", Circuit.ShutterFront, 1);
        Shutter sb = Setup(game.EntryAt(Side.Back).shutter, MachineId.ShutterBack, "Back shutter", Circuit.ShutterBack, 1);
        Shutter sp = Setup(game.EntryAt(Side.Patio).shutter, MachineId.ShutterPatio, "Patio shutter", Circuit.ShutterPatio, 1);
        game.machines = new Machine[] { slam, strobe, tv, stairs, sprinklers, live, sf, sb, sp };
        sound.tvSpeaker = tv.speaker; sound.sprinklerSpeaker = sprinklers.hiss;

        // The generator that feeds it all.
        Transform g = Group("Generator", house, V(5.7f, 0, -3.7f));
        Solid(g, V(0, 0.45f, 0), V(1.1f, 0.9f, 0.75f));
        Box("Engine", g, V(0.05f, 0.44f, 0), V(0.8f, 0.5f, 0.5f), "Red", 0.05f);
        Box("Tank", g, V(0, 0.79f, 0), V(0.9f, 0.16f, 0.56f), "SoftBlack", 0.05f);
        foreach (float x in new[] { -0.5f, 0.5f }) foreach (float z in new[] { -0.32f, 0.32f }) Box("Frame", g, V(x, 0.45f, z), V(0.04f, 0.9f, 0.04f), "Steel", 0.015f);
        foreach (float z in new[] { -0.32f, 0.32f }) Box("Frame", g, V(0, 0.9f, z), V(1.04f, 0.04f, 0.04f), "Steel", 0.015f);
        Box("Panel", g, V(-0.3f, 0.52f, 0.29f), V(0.34f, 0.3f, 0.06f), "Grey", 0.01f);
        var gen = g.gameObject.AddComponent<Generator>();
        gen.game = game;
        gen.lamp = Put("Lamp", g, MeshFactory.Box(Vector3.one * 0.05f, 0.02f), "LampOn", V(-0.3f, 0.6f, 0.33f), default, false).GetComponent<Renderer>();
        gen.lampOn = M("LampOn"); gen.lampOff = M("LampOff");
        gen.motor = Speaker(g, V(0, 0.6f, 0), 11);
        gen.focusPoint = Group("Focus", g, V(-0.2f, 0.7f, 0.2f));
        // Runs on its own battery, so it can be found in the dark.
        Lamp("Beacon", g, V(-0.3f, 0.75f, 0.5f), LightType.Point, new Color(1f, 0.4f, 0.25f), 0.35f, 2.6f);
        sound.generatorSpeaker = gen.motor;
        usable.Add(gen);

        var grid = game.gameObject.AddComponent<PowerGrid>();
        grid.game = game;
        PowerGrid.Line L(string n, Circuit c, int cost, bool on = false) => new PowerGrid.Line { name = n, circuit = c, cost = cost, on = on };
        grid.lines = new[]
        {
            L("Cameras", Circuit.Cameras, 1, true), L("Slam door, front hall", Circuit.SlamDoor, 1, true), L("Strobe lamps, living room", Circuit.Strobe, 1), L("TV lure, living room", Circuit.Television, 1),
            L("Drop stairs", Circuit.Stairs, 2), L("Kitchen water + live floor", Circuit.Kitchen, 2), L("Front shutter", Circuit.ShutterFront, 1), L("Back shutter", Circuit.ShutterBack, 1), L("Patio shutter", Circuit.ShutterPatio, 1)
        };
        game.power = grid;

        var auto = game.gameObject.AddComponent<Automation>();
        auto.game = game; auto.water = sprinklers;
        Automation.TriggerBlock Tr(string label, string z, bool wet = false) => new Automation.TriggerBlock { label = label, zone = zone[z], wetFloor = wet };
        auto.triggers = new[] { Tr("motion in front hall", "front hall"), Tr("motion in living room", "living room"), Tr("motion in kitchen", "kitchen"), Tr("someone on wet floor", "kitchen", true), Tr("motion on stairs", "stairs"), Tr("motion in cellar store", "cellar store") };
        Automation.ActionBlock Ac(string label, Machine m) => new Automation.ActionBlock { label = label, machine = m };
        auto.actions = new[] { Ac("slam hall door", slam), Ac("pulse strobe lamps", strobe), Ac("turn TV on", tv), Ac("start sprinklers", sprinklers), Ac("electrify floor", live), Ac("drop the stairs", stairs) };
        game.automation = auto;
        game.repair = game.gameObject.AddComponent<CameraRepair>(); game.repair.game = game;
        game.radio = game.gameObject.AddComponent<RadioTap>(); game.radio.game = game;
    }

    static AudioSource Speaker(Transform parent, Vector3 pos, float range)
    {
        var a = Group("Speaker", parent, pos).gameObject.AddComponent<AudioSource>();
        a.spatialBlend = 1; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 1; a.maxDistance = range; a.playOnAwake = false; a.dopplerLevel = 0;
        return a;
    }

    static Light WorkLamp(Transform parent, Vector3 pos, Vector3 aim)
    {
        Transform t = Group("Work lamp", parent, pos);
        for (int i = 0; i < 3; i++) Put("Leg", t, MeshFactory.Tube("tripod", 0.014f, 6, V(0, 0.75f, 0), V(0, 0, 0.32f)), "Yellow", Vector3.zero, V(0, i * 120, 0));
        Cyl("Pole", t, V(0, 0.7f, 0), 0.016f, 0.9f, "GunMetal", default, 8);
        Transform head = Group("Head", t, V(0, 1.65f, 0));
        head.rotation = Quaternion.LookRotation(aim - head.position);
        Box("Housing", head, V(0, 0, -0.03f), V(0.32f, 0.24f, 0.09f), "Yellow", 0.02f);
        Box("Glass", head, V(0, 0, 0.02f), V(0.27f, 0.19f, 0.02f), "White", 0.005f);
        Light l = Lamp("Light", head, V(0, 0, 0.12f), LightType.Spot, new Color(0.93f, 0.97f, 1f), 0, 12, true);
        l.spotAngle = 115; l.innerSpotAngle = 60;
        return l;
    }

    static ParticleSystem Spray(Transform parent, Vector3 pos)
    {
        var p = Group("Spray", parent, pos).gameObject.AddComponent<ParticleSystem>();
        p.transform.localRotation = Quaternion.Euler(90, 0, 0);
        var main = p.main;
        main.playOnAwake = false; main.startLifetime = 0.75f; main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 3.6f); main.startSize = 0.028f; main.maxParticles = 900; main.gravityModifier = 0.45f;
        var emission = p.emission; emission.rateOverTime = 700;
        var shape = p.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 42; shape.radius = 0.05f;
        var r = p.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = M("Spray"); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.05f; r.lengthScale = 1.5f;
        return p;
    }

    // ---------- furniture ----------

    static void Bullets(string place, Vector3 pos)
    {
        Transform t = Group("Bullets in " + place, house, pos);
        var a = t.gameObject.AddComponent<AmmoPickup>();
        a.game = game; a.place = place;
        a.focusPoint = Group("Focus", t, V(0, 0.05f, 0));
        Transform m = Group("Model", t, Vector3.zero);
        for (int i = 0; i < 3; i++)
        {
            Transform b = Group("Round", m, V((i - 1) * 0.028f, 0, i % 2 * 0.02f));
            Cyl("Case", b, Vector3.zero, 0.0095f, 0.036f, "Brass", default, 12);
            Put("Tip", b, MeshFactory.Lathe("bullet tip", 12, new Vector2(0.0088f, 0), new Vector2(0.0075f, 0.010f), new Vector2(0.001f, 0.018f)), "Steel", V(0, 0.036f, 0));
        }
        Box("Box", m, V(0.09f, 0.02f, 0.01f), V(0.075f, 0.04f, 0.055f), "Red", 0.004f);
        // A faint glint, so they can be spotted in the dark.
        Lamp("Glint", m, V(0, 0.12f, 0), LightType.Point, new Color(1f, 0.75f, 0.4f), 0.06f, 0.6f);
        a.model = m.gameObject;
        usable.Add(a); pickups.Add(a);
    }

    static Transform Table(string name, Vector3 pos, Vector3 size, string mat, float turn = 0)
    {
        Transform t = Group(name, house, pos, turn);
        Box("Top", t, V(0, size.y - 0.02f, 0), V(size.x, 0.045f, size.z), mat, 0.01f);
        foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 })
            Box("Leg", t, V(x * (size.x / 2 - 0.06f), size.y / 2 - 0.02f, z * (size.z / 2 - 0.06f)), V(0.06f, size.y - 0.04f, 0.06f), "Trim");
        Solid(t, V(0, size.y / 2, 0), size);
        return t;
    }

    static Transform Shelves(string name, Vector3 pos, float turn, float width, float height, int levels, int seed, bool books)
    {
        var rng = new System.Random(seed);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
        Transform t = Group(name, house, pos, turn);
        const float deep = 0.32f;
        foreach (int s in new[] { -1, 1 }) Box("Side", t, V(s * width / 2, height / 2, 0), V(0.035f, height, deep), books ? "Wood" : "GunMetal");
        for (int i = 0; i < levels; i++)
        {
            float y = 0.12f + i * (height - 0.16f) / (levels - 1);
            Box("Shelf", t, V(0, y, 0), V(width, 0.03f, deep), books ? "Wood" : "PaleWood");
            if (i == levels - 1) continue;
            float space = (height - 0.16f) / (levels - 1) - 0.06f;
            for (float x = -width / 2 + 0.06f; x < width / 2 - 0.12f;)
            {
                if (books)
                {
                    float w = R(0.025f, 0.055f), h = Mathf.Min(space, R(0.19f, 0.28f));
                    if (R(0, 1) < 0.85f) Box("Book", t, V(x + w / 2, y + 0.015f + h / 2, R(-0.02f, 0.03f)), V(w, h, 0.19f), "Book" + rng.Next(5), 0.004f);
                    x += w + 0.003f;
                }
                else
                {
                    float w = R(0.12f, 0.3f), h = Mathf.Min(space, R(0.12f, 0.3f));
                    int kind = rng.Next(4);
                    if (kind == 0) Cyl("Tin", t, V(x + 0.07f, y + 0.015f, 0), 0.06f, h * 0.8f, rng.Next(2) == 0 ? "Steel" : "Green", default, 16);
                    else if (kind < 3) Box("Carton", t, V(x + w / 2, y + 0.015f + h / 2, R(-0.03f, 0.03f)), V(w, h, 0.22f), kind == 1 ? "PaleWood" : "Grey", 0.008f, V(0, R(-6, 6), 0));
                    x += w + 0.05f;
                }
            }
        }
        Solid(t, V(0, height / 2, 0), V(width, height, deep));
        return t;
    }

    static void Chair(Vector3 pos, float turn)
    {
        Transform t = Group("Chair", house, pos, turn);
        Box("Seat", t, V(0, 0.45f, 0), V(0.42f, 0.04f, 0.42f), "Wood");
        foreach (int x in new[] { -1, 1 }) { Box("Leg", t, V(x * 0.18f, 0.22f, 0.18f), V(0.04f, 0.44f, 0.04f), "Wood"); Box("Post", t, V(x * 0.18f, 0.47f, -0.18f), V(0.04f, 0.94f, 0.04f), "Wood"); }
        for (int i = 0; i < 3; i++) Box("Slat", t, V(0, 0.6f + i * 0.14f, -0.18f), V(0.36f, 0.07f, 0.02f), "Wood");
        Solid(t, V(0, 0.3f, 0), V(0.42f, 0.6f, 0.42f));
    }

    static void FurnishUpstairs()
    {
        // Front hall and hall.
        Transform coats = Group("Coat rack", house, V(-1.24f, 1.65f, -3.6f), 90);
        Box("Board", coats, V(0, 0, 0), V(1.0f, 0.1f, 0.03f), "Wood");
        for (int i = 0; i < 4; i++) Box("Hook", coats, V(-0.36f + i * 0.24f, -0.02f, 0.05f), V(0.02f, 0.05f, 0.08f), "Steel");
        Box("Coat", coats, V(-0.36f, -0.45f, 0.09f), V(0.34f, 0.85f, 0.1f), "Blanket", 0.05f, V(3, 0, 2));
        Box("Coat", coats, V(0.12f, -0.4f, 0.09f), V(0.3f, 0.75f, 0.09f), "Sofa", 0.04f, V(3, 0, -2));
        Table("Hall table", V(1.02f, 0, -3.6f), V(0.34f, 0.78f, 0.8f), "Wood");
        Bullets("hall table", V(1.02f, 0.785f, -3.7f));
        Block("Hall rug", house, V(-0.1f, 0.006f, -1.1f), V(0.9f, 0.012f, 2.0f), "Rug", false);
        Ceiling("Front hall lamp", V(0, 2.2f, -3.5f), new Color(1f, 0.82f, 0.60f), 2.2f, 4.5f, true);
        Ceiling("Hall lamp", V(0.2f, 2.2f, -0.4f), new Color(1f, 0.82f, 0.60f), 2.0f, 5f, true);

        // Living room.
        Block("Rug", house, V(-4.0f, 0.007f, 1.6f), V(3.2f, 0.014f, 2.4f), "Rug", false);
        Transform sofa = Group("Sofa", house, V(-4.1f, 0, 0.95f));
        Box("Base", sofa, V(0, 0.24f, 0), V(1.9f, 0.3f, 0.8f), "Sofa", 0.06f);
        Box("Back", sofa, V(0, 0.55f, -0.33f), V(1.9f, 0.6f, 0.2f), "Sofa", 0.08f);
        foreach (int s in new[] { -1, 1 }) { Box("Arm", sofa, V(s * 0.93f, 0.4f, 0), V(0.18f, 0.42f, 0.82f), "Sofa", 0.07f); Box("Cushion", sofa, V(s * 0.43f, 0.45f, 0.05f), V(0.82f, 0.16f, 0.62f), "Sofa", 0.06f); }
        Box("Blanket", sofa, V(0.6f, 0.62f, -0.2f), V(0.6f, 0.5f, 0.34f), "Blanket", 0.09f, V(-6, 4, 3));
        Solid(sofa, V(0, 0.4f, 0), V(2.05f, 0.8f, 0.85f));
        Transform coffee = Table("Coffee table", V(-2.35f, 0, 1.9f), V(0.6f, 0.42f, 0.9f), "Wood");
        Bullets("coffee table", V(-2.35f, 0.425f, 1.8f));
        Box("Magazine", coffee, V(0.05f, 0.45f, 0.25f), V(0.21f, 0.008f, 0.28f), "Paper", 0.002f, V(0, 24, 0));
        Shelves("Bookcase", V(-1.65f, 0, 3.2f), -90, 1.1f, 1.95f, 6, 4, true);
        Shelves("Bookcase", V(-5.4f, 0, -4.22f), 0, 0.9f, 1.95f, 6, 9, true);
        Transform stove = Group("Wood stove", house, V(-5.95f, 0, -2.2f), 90);
        Box("Body", stove, V(0, 0.5f, 0), V(0.62f, 0.62f, 0.5f), "SoftBlack", 0.03f); Box("Top", stove, V(0, 0.83f, 0), V(0.7f, 0.05f, 0.58f), "GunMetal", 0.01f);
        foreach (int s in new[] { -1, 1 }) Box("Foot", stove, V(s * 0.24f, 0.1f, 0), V(0.06f, 0.2f, 0.4f), "GunMetal");
        Box("Window", stove, V(0, 0.52f, 0.252f), V(0.38f, 0.28f, 0.015f), "Embers", 0.005f);
        Cyl("Pipe", stove, V(0, 0.85f, -0.1f), 0.07f, 1.8f, "GunMetal", default, 16);
        Solid(stove, V(0, 0.6f, 0), V(0.7f, 1.2f, 0.58f));
        Light embers = Lamp("Ember light", stove, V(0, 0.55f, 0.6f), LightType.Point, new Color(1f, 0.60f, 0.32f), 2.2f, 4.5f);
        embers.transform.SetParent(house, true);
        Transform lamp = Group("Floor lamp", house, V(-2.0f, 0, -3.95f));
        Cyl("Foot", lamp, Vector3.zero, 0.15f, 0.03f, "GunMetal"); Cyl("Pole", lamp, V(0, 0.03f, 0), 0.012f, 1.35f, "GunMetal", default, 8);
        bulbs.Add(Put("Shade", lamp, MeshFactory.Lathe("floor lamp shade", 28, new Vector2(0.2f, 1.33f), new Vector2(0.13f, 1.62f)), "Shade", Vector3.zero, default, false).GetComponent<Renderer>());
        houseLights.Add(Lamp("Light", lamp, V(0, 1.45f, 0.02f), LightType.Point, new Color(1f, 0.80f, 0.56f), 8f, 10f, true));
        Bullets("bookcase", V(-5.4f, 1.96f, -4.2f) + V(0, 0.005f, 0));

        // Kitchen.
        Counter(V(2.35f, 0, 4.1f), 0, 1.8f, true); Counter(V(6.1f, 0, 2.3f), 90, 2.6f, false);
        Box("Fridge", house, V(6.05f, 0.9f, 0.5f), V(0.7f, 1.8f, 0.66f), "White", 0.04f).gameObject.AddComponent<BoxCollider>();
        Box("Fridge gap", house, V(5.695f, 1.25f, 0.5f), V(0.012f, 0.014f, 0.64f), "Black", 0.001f);
        foreach (float y in new[] { 1.45f, 0.95f }) Box("Fridge handle", house, V(5.68f, y, 0.25f), V(0.03f, 0.3f, 0.025f), "Steel", 0.01f);
        Table("Kitchen table", V(3.35f, 0, 1.75f), V(1.2f, 0.75f, 0.75f), "Wood");
        Chair(V(3.1f, 0, 2.45f), 184); Chair(V(3.6f, 0, 1.02f), -14);
        Bullets("kitchen table", V(3.6f, 0.755f, 1.85f));
        Bullets("kitchen counter", V(6.0f, 0.925f, 2.9f));
        Cyl("Mug", house, V(3.0f, 0.75f, 1.6f), 0.04f, 0.09f, "White");
        Ceiling("Kitchen lamp", V(3.35f, 1.95f, 1.75f), new Color(1f, 0.86f, 0.66f), 3.2f, 5.5f, true);
        Shelves("Pantry shelves", V(0.7f, 0, 4.2f), 180, 0.95f, 1.9f, 5, 12, false);

        // Utility room.
        Table("Workbench", V(3.6f, 0, -4.05f), V(1.9f, 0.88f, 0.6f), "PaleWood");
        Box("Toolbox", house, V(4.2f, 0.97f, -4.1f), V(0.42f, 0.18f, 0.22f), "Red", 0.02f);
        Box("Vice", house, V(2.95f, 0.95f, -3.9f), V(0.14f, 0.14f, 0.2f), "GunMetal", 0.02f);
        Bullets("workbench", V(3.55f, 0.885f, -3.95f));
        Shelves("Utility shelves", V(3.0f, 0, -0.85f), 180, 1.6f, 1.9f, 5, 21, false);
        Transform cans = Group("Fuel cans", house, V(6.15f, 0, -2.6f), 14);
        Box("Can", cans, V(0, 0.22f, 0), V(0.32f, 0.42f, 0.18f), "Green", 0.03f); Box("Can", cans, V(0.02f, 0.22f, 0.27f), V(0.32f, 0.42f, 0.18f), "Red", 0.03f, V(0, 8, 0));
        Ceiling("Utility lamp", V(3.9f, 2.2f, -2.5f), new Color(0.85f, 0.92f, 1f), 2.6f, 5f, true);
        Put("Cable", house, MeshFactory.Tube("generator cable", 0.018f, 6, V(5.1f, 0.03f, -3.7f), V(4.4f, 0.02f, -3.2f), V(3.0f, 0.02f, -3.4f), V(1.9f, 0.02f, -2.9f), V(1.5f, 0.02f, -2.6f)), "Black", Vector3.zero);
    }

    static void Counter(Vector3 pos, float turn, float width, bool sink)
    {
        Transform t = Group("Counter", house, pos, turn);
        Box("Cupboards", t, V(0, 0.45f, 0), V(width, 0.86f, 0.56f), "Green", 0.01f);
        Box("Top", t, V(0, 0.9f, 0), V(width + 0.04f, 0.04f, 0.62f), "Wood", 0.008f);
        int doors = Mathf.RoundToInt(width / 0.55f);
        for (int i = 0; i < doors; i++)
        {
            float x = -width / 2 + width * (i + 0.5f) / doors;
            Box("Door", t, V(x, 0.46f, -0.285f), V(width / doors - 0.04f, 0.7f, 0.02f), "Green", 0.008f);
            Box("Knob", t, V(x + width / doors / 2 - 0.08f, 0.62f, -0.305f), Vector3.one * 0.025f, "Brass", 0.011f);
        }
        if (sink)
        {
            Box("Basin", t, V(0, 0.915f, 0), V(0.5f, 0.02f, 0.38f), "Steel", 0.008f); Box("Basin inside", t, V(0, 0.924f, 0), V(0.42f, 0.01f, 0.3f), "GunMetal", 0.004f);
            Put("Tap", t, MeshFactory.Tube("tap", 0.012f, 8, V(0, 0.92f, 0.22f), V(0, 1.14f, 0.22f), V(0, 1.18f, 0.16f), V(0, 1.14f, 0.08f)), "Steel", Vector3.zero);
        }
        else
        {
            Box("Hob", t, V(-0.5f, 0.925f, 0), V(0.56f, 0.012f, 0.48f), "Black", 0.004f);
            Cyl("Pot", t, V(-0.62f, 0.93f, 0.08f), 0.1f, 0.13f, "Steel");
        }
        Solid(t, V(0, 0.46f, 0), V(width, 0.92f, 0.6f));
    }

    static void FurnishCellar()
    {
        Transform c = house;
        // Store.
        Shelves("Rack", V(1.7f, Cellar, -3.2f), 0, 2.2f, 2.1f, 5, 31, false);
        Shelves("Rack", V(5.68f, Cellar, 1.6f), -90, 2.6f, 2.1f, 5, 37, false);
        Shelves("Rack", V(0.36f, Cellar, 2.4f), 90, 1.6f, 2.1f, 5, 43, false);
        Crate(V(4.9f, Cellar, 3.7f), 0.8f, 8); Crate(V(4.85f, Cellar + 0.8f, 3.72f), 0.55f, -14); Crate(V(4.1f, Cellar, -3.0f), 0.7f, 5);
        for (int i = 0; i < 2; i++) { Transform b = Cyl("Drum", c, V(5.45f, Cellar, 0.0f - i * 0.65f + 0.1f), 0.29f, 0.88f, i == 0 ? "Blanket" : "Red"); b.gameObject.AddComponent<CapsuleCollider>(); }
        Bullets("crate", V(4.1f, Cellar + 0.705f, -2.95f));
        Ceiling("Store lamp", V(3.0f, -0.75f, -0.9f), new Color(1f, 0.84f, 0.62f), 3.2f, 5.5f, true);

        // Passage.
        Ceiling("Passage lamp", V(-0.66f, -0.72f, 5.5f), new Color(1f, 0.52f, 0.38f), 2.6f, 6f, true, "BulbRed");
        Put("Pipes", c, MeshFactory.Tube("passage pipe", 0.05f, 10, V(-5.9f, -0.55f, 6.1f), V(5.9f, -0.55f, 6.1f)), "GunMetal", Vector3.zero);
        Put("Pipes", c, MeshFactory.Tube("passage pipe 2", 0.035f, 10, V(-5.9f, -0.72f, 6.14f), V(5.9f, -0.72f, 6.14f)), "Brass", Vector3.zero);

        // Laundry.
        Transform washer = Box("Washing machine", c, V(-2.0f, Cellar + 0.43f, 4.0f), V(0.6f, 0.86f, 0.6f), "White", 0.03f);
        washer.gameObject.AddComponent<BoxCollider>();
        Put("Door", washer, MeshFactory.Cylinder(0.19f, 0.03f, 28), "GunMetal", V(0, 0.02f, -0.3f), V(-90, 0, 0));
        Bullets("washing machine", V(-2.05f, Cellar + 0.865f, 3.9f));
        Transform boiler = Cyl("Boiler", c, V(-5.5f, Cellar, 4.0f), 0.3f, 1.7f, "Grey", default, 28); boiler.gameObject.AddComponent<CapsuleCollider>();
        Put("Boiler pipe", c, MeshFactory.Tube("boiler pipe", 0.03f, 8, V(-5.5f, Cellar + 1.7f, 4.0f), V(-5.5f, -0.35f, 4.0f)), "Brass", Vector3.zero);
        Put("Line", c, MeshFactory.Tube("washing line", 0.005f, 5, V(-5.9f, -0.75f, 2.4f), V(-3.7f, -0.82f, 2.45f), V(-1.5f, -0.75f, 2.5f)), "White", Vector3.zero);
        Box("Sheet", c, V(-2.6f, -1.4f, 2.48f), V(1.0f, 1.15f, 0.02f), "Blanket", 0.008f);
        Ceiling("Laundry lamp", V(-3.8f, -0.75f, 3.2f), new Color(0.80f, 0.90f, 1f), 2.0f, 5f, true);

        // Control room: rack, mattress, shelves. The desk is built with the computer.
        Transform rack = Group("Server rack", c, V(-5.55f, Cellar, -2.95f), 0);
        Box("Case", rack, V(0, 0.95f, 0), V(0.62f, 1.9f, 0.7f), "SoftBlack", 0.015f);
        for (int i = 0; i < 9; i++)
        {
            Box("Unit", rack, V(0, 0.2f + i * 0.19f, 0.352f), V(0.52f, 0.16f, 0.02f), i % 3 == 1 ? "GunMetal" : "Black", 0.005f);
            for (int k = 0; k < 4; k++) if ((i * 5 + k * 3) % 4 != 0) Put("Light", rack, MeshFactory.Box(V(0.012f, 0.012f, 0.006f), 0.002f), (i + k) % 5 == 0 ? "LampOff" : "LampOn", V(0.2f - k * 0.03f, 0.24f + i * 0.19f, 0.365f), default, false);
        }
        Solid(rack, V(0, 0.95f, 0), V(0.62f, 1.9f, 0.7f));
        Transform bed = Group("Mattress", c, V(-2.2f, Cellar, 0.75f), 90);
        Box("Mattress", bed, V(0, 0.09f, 0), V(0.85f, 0.17f, 1.4f), "White", 0.05f); Box("Blanket", bed, V(0.05f, 0.19f, -0.2f), V(0.88f, 0.08f, 0.95f), "Blanket", 0.035f, V(0, 4, 0)); Box("Pillow", bed, V(0, 0.21f, 0.52f), V(0.5f, 0.1f, 0.28f), "Paper", 0.045f);
        Shelves("Parts shelf", V(-5.72f, Cellar, -0.4f), 90, 1.3f, 1.8f, 5, 55, false);
        Bullets("parts shelf", V(-5.7f, Cellar + 1.785f, -0.35f) + V(0, 0.03f, 0));
        Put("Cables", c, MeshFactory.Tube("rack cables", 0.03f, 8, V(-5.55f, Cellar + 1.9f, -3.1f), V(-5.5f, -0.45f, -3.2f), V(-4.6f, -0.42f, -3.36f), V(-3.7f, -0.5f, -3.38f), V(-3.65f, Cellar + 1.2f, -3.36f)), "Black", Vector3.zero);
        Ceiling("Control room lamp", V(-3.4f, -0.8f, -0.6f), new Color(1f, 0.86f, 0.68f), 4.5f, 7f, true);
    }

    static void Crate(Vector3 pos, float size, float turn)
    {
        Transform t = Group("Crate", house, pos, turn);
        Box("Body", t, V(0, size / 2, 0), Vector3.one * (size - 0.04f), "PaleWood", 0.005f);
        foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) Box("Post", t, V(x, 0, z) * (size / 2 - 0.03f) + V(0, size / 2, 0), V(0.07f, size, 0.07f), "PaleWood");
        Solid(t, V(0, size / 2, 0), Vector3.one * size);
    }

    // ---------- security cameras ----------

    static void BuildSecurityCameras()
    {
        var cams = game.gameObject.AddComponent<SecurityCameras>();
        cams.game = game;
        var feeds = new List<SecurityCameras.Feed>();
        void Add(string name, Vector3 pos, Vector3 look, float fov)
        {
            Transform t = Group("Camera " + (feeds.Count + 1) + " " + name, house, pos);
            t.rotation = Quaternion.LookRotation(look - pos);
            Box("Body", t, V(0, 0, -0.09f), V(0.07f, 0.07f, 0.16f), "White", 0.015f);
            Put("Red light", t, MeshFactory.Box(Vector3.one * 0.012f, 0.005f), "LampOff", V(0.022f, 0.022f, 0.0f), default, false);
            var c = Group("Eye", t, V(0, 0, 0.03f)).gameObject.AddComponent<Camera>();
            c.fieldOfView = fov; c.nearClipPlane = 0.05f; c.farClipPlane = 60; c.enabled = false; c.depth = -5;
            c.cullingMask = ~(1 << InHand | 1 << 5);
            var data = c.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.volumeLayerMask = 1 << Security;
            feeds.Add(new SecurityCameras.Feed { name = name, camera = c });
        }
        Add("Front yard", V(3.6f, 2.9f, -4.85f), V(0.2f, 0.4f, -11f), 62);
        Add("Back yard", V(1.6f, 2.9f, 4.85f), V(4.6f, 0.4f, 10.5f), 62);
        Add("West side", V(-6.85f, 2.9f, -3.6f), V(-10.0f, 0.4f, 1.2f), 62);
        Add("Cellar hatch", V(6.85f, 2.9f, 1.6f), V(10.2f, 0.2f, -2.6f), 62);
        Add("Hall", V(0.9f, 2.36f, 0.7f), V(-0.35f, 0.7f, -3.2f), 72);
        Add("Living room", V(-1.6f, 2.35f, 2.2f), V(-4.7f, 0.6f, -1.4f), 76);
        Add("Kitchen", V(1.5f, 2.35f, -0.4f), V(4.6f, 0.5f, 3.2f), 72);
        Add("Cellar passage", V(5.7f, -0.62f, 4.8f), V(-1.5f, -2.2f, 5.5f), 60);
        cams.feeds = feeds.ToArray();
        game.cameras = cams;
    }
}
