using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The rest of the ground floor: walls, doors, hall, living room with kitchen, lamps, security cameras.
// Seen from above (north, the garden, is +z):
//
//        window                    back door
//   +------====------+------------------==--+   z =  2.25
//   |  office        |  living room         |
//   |                |  and kitchen         |
//   +---==-----------+                      |   z = -2.25
//   |  hall         ==                      |
//   +---------==-----+------=======---------+   z = -4.1
//          front door     window
//  x=-2.5           2.5                    8
public static partial class SceneBuilder
{
    const float South = -4.1f, East = 8f, Split = 2.57f, HallTop = -2.39f;
    const int GunmanLayer = 8, DoorLayer = 9, PlayerWallLayer = 10, CameraLookLayer = 11;

    static readonly List<Light> lamps = new List<Light>();
    static readonly List<Renderer> bulbs = new List<Renderer>();
    static House house;
    static Door frontDoor, backDoor, officeDoor;
    static AmmoTin tin;

    // ---------- walls ----------

    /// <summary>One straight wall. Each gap is (from, to, bottom, top) and leaves room for a door or a window.</summary>
    static void Wall(Transform s, string name, bool alongX, float at, float from, float to, float thick, string mat, params Vector4[] gaps)
    {
        const float top = H + 0.1f;
        void Piece(float a, float b, float y0, float y1)
        {
            if (b - a < 0.01f || y1 - y0 < 0.01f) return;
            Vector3 size = alongX ? V(b - a, y1 - y0, thick) : V(thick, y1 - y0, b - a);
            Vector3 pos = alongX ? V((a + b) / 2, (y0 + y1) / 2, at) : V(at, (y0 + y1) / 2, (a + b) / 2);
            Transform t = Box(name, s, pos, size, mat, 0.001f);
            Solid(t, Vector3.zero, size);
        }
        float x = from;
        foreach (Vector4 g in gaps)
        {
            Piece(x, g.x, 0, top);
            Piece(g.x, g.y, 0, g.z);
            Piece(g.x, g.y, g.w, top);
            x = g.y;
        }
        Piece(x, to, 0, top);
    }

    static void BuildShell()
    {
        Transform s = Group("Shell", room, Vector3.zero);
        const float midX = (-2.5f + East) / 2, wide = East + 2.5f, midZ = (South + D) / 2, deep = D - South;
        Transform floor = Put("Floor", s, MeshFactory.Box(V(wide + 0.28f, 0.1f, deep + 0.28f), 0.001f), "Floor", V(midX, -0.05f, midZ));
        Solid(floor, V(0, -0.2f, 0), V(wide + 0.28f, 0.5f, deep + 0.28f));
        Put("Ceiling", s, MeshFactory.Box(V(wide + 0.2f, 0.06f, deep + 0.2f), 0.001f), "Ceiling", V(midX, H + 0.03f, midZ));
        Put("Roof slab", s, MeshFactory.Box(V(wide + 1.1f, 0.16f, deep + 1.1f), 0.02f), "Roof", V(midX, H + 0.19f, midZ));

        Vector4 officeWindow = new Vector4(WinL, WinR, WinB, WinT), livingWindow = new Vector4(4.4f, 6f, 0.72f, 2.05f);
        Vector4 front = new Vector4(0.55f, 1.45f, 0, 2.06f), back = new Vector4(6.45f, 7.35f, 0, 2.06f), office = new Vector4(-1.35f, -0.45f, 0, 2.06f), arch = new Vector4(-3.75f, -2.75f, 0, 2.2f);

        // Outside walls have two layers: paint inside, boards outside.
        Wall(s, "Office north", true, D + 0.035f, -2.57f, Split, 0.07f, "Wall", officeWindow);
        Wall(s, "Living north", true, D + 0.035f, Split, East + 0.07f, 0.07f, "WallLiving", back);
        Wall(s, "Boards north", true, D + 0.105f, -2.64f, East + 0.14f, 0.07f, "Siding", officeWindow, back);
        Wall(s, "Hall south", true, South - 0.035f, -2.57f, Split, 0.07f, "WallHall", front);
        Wall(s, "Living south", true, South - 0.035f, Split, East + 0.07f, 0.07f, "WallLiving", livingWindow);
        Wall(s, "Boards south", true, South - 0.105f, -2.64f, East + 0.14f, 0.07f, "Siding", front, livingWindow);
        Wall(s, "Office west", false, -2.535f, HallTop, D, 0.07f, "Wall");
        Wall(s, "Hall west", false, -2.535f, South, HallTop, 0.07f, "WallHall");
        Wall(s, "Boards west", false, -2.605f, South - 0.14f, D + 0.14f, 0.07f, "Siding");
        Wall(s, "Living east", false, East + 0.035f, South, D, 0.07f, "WallLiving");
        Wall(s, "Boards east", false, East + 0.105f, South - 0.14f, D + 0.14f, 0.07f, "Siding");
        // Inside walls.
        Wall(s, "Office south", true, -2.285f, -2.5f, 2.5f, 0.07f, "Wall", office);
        Wall(s, "Hall north", true, -2.355f, -2.5f, 2.5f, 0.07f, "WallHall", office);
        Wall(s, "Office east", false, 2.535f, HallTop, D, 0.07f, "Wall");
        Wall(s, "Hall east", false, 2.535f, South, HallTop, 0.07f, "WallHall", arch);
        Wall(s, "Living west", false, 2.605f, South, D, 0.07f, "WallLiving", arch);

        // Painted panelling in the office, with a rail, skirting and a ceiling trim.
        Panelling(s, V(-2.5f, 0, 0), 90, 2 * D); Panelling(s, V(2.5f, 0, 0), -90, 2 * D); Panelling(s, V(0, 0, D), 180, 5);
        Panelling(s, V(-1.965f, 0, -D), 0, 1.07f); Panelling(s, V(1.065f, 0, -D), 0, 2.87f);
        // Plain skirting everywhere else.
        Skirting(s, true, HallTop, -2.5f, -1.45f, -1); Skirting(s, true, HallTop, -0.35f, 2.5f, -1); Skirting(s, true, South, -2.5f, 0.45f, 1); Skirting(s, true, South, 1.55f, 2.5f, 1);
        Skirting(s, false, -2.5f, South, HallTop, 1); Skirting(s, true, South, 2.64f, East, 1); Skirting(s, true, D, 2.64f, 6.35f, -1); Skirting(s, true, D, 7.45f, East, -1);
        Skirting(s, false, 2.64f, -2.65f, D, 1); Skirting(s, false, East, South, D, -1);
        foreach (float x in new[] { 2.485f, 2.655f })
        {
            Box("Arch side", s, V(x, 1.1f, -3.79f), V(0.02f, 2.2f, 0.08f), "Trim", 0.004f); Box("Arch side", s, V(x, 1.1f, -2.71f), V(0.02f, 2.2f, 0.08f), "Trim", 0.004f); Box("Arch top", s, V(x, 2.24f, -3.25f), V(0.02f, 0.08f, 1.16f), "Trim", 0.004f);
        }

        WindowFrame(s, "Office window", V((WinL + WinR) / 2, (WinB + WinT) / 2, D + 0.05f), 0, WinR - WinL, WinT - WinB, 4);
        float mid = (WinL + WinR) / 2;
        Put("Curtain rod", s, MeshFactory.Cylinder(0.012f, 3.3f, 12), "Brass", V(mid - 1.65f, 2.36f, D - 0.13f), V(0, 0, -90));
        Put("Curtain left", s, MeshFactory.Curtain("left", 0.52f, 2.22f, 6), "Curtain", V(WinL - 0.16f, 0.12f, D - 0.13f));
        Put("Curtain right", s, MeshFactory.Curtain("right", 0.52f, 2.22f, 6), "Curtain", V(WinR + 0.16f, 0.12f, D - 0.13f));

        // Invisible walls that only stop the player: the garden is not part of the game.
        PlayerWall(s, V(1f, 1.2f, South - 0.35f), V(1.4f, 2.6f, 0.2f)); PlayerWall(s, V(6.9f, 1.2f, D + 0.35f), V(1.4f, 2.6f, 0.2f)); PlayerWall(s, V(mid, 1.6f, D + 0.1f), V(2.6f, 1.6f, 0.2f)); PlayerWall(s, V(5.2f, 1.2f, South - 0.35f), V(2f, 2.6f, 0.2f));
    }

    static void PlayerWall(Transform s, Vector3 pos, Vector3 size)
    {
        Transform t = Group("Player stops here", s, pos);
        t.gameObject.layer = PlayerWallLayer;
        Solid(t, Vector3.zero, size);
    }

    static void Skirting(Transform s, bool alongX, float at, float from, float to, int side) =>
        Box("Skirting", s, alongX ? V((from + to) / 2, 0.055f, at + side * 0.01f) : V(at + side * 0.01f, 0.055f, (from + to) / 2), alongX ? V(to - from, 0.11f, 0.02f) : V(0.02f, 0.11f, to - from), "Trim", 0.005f);

    static Transform WindowFrame(Transform s, string name, Vector3 pos, float turn, float ww, float wh, int posts)
    {
        Transform w = Group(name, s, pos, turn);         // local -z is the room side
        Box("Top", w, V(0, wh / 2 - 0.03f, 0), V(ww, 0.06f, 0.08f), "Trim"); Box("Bottom", w, V(0, -wh / 2 + 0.03f, 0), V(ww, 0.06f, 0.08f), "Trim");
        for (int i = 0; i < posts; i++) Box("Post", w, V(Mathf.Lerp(-ww / 2 + 0.03f, ww / 2 - 0.03f, i / (posts - 1f)), 0, 0), V(0.055f, wh, 0.07f), "Trim");
        Box("Sill", w, V(0, -wh / 2 - 0.012f, -0.065f), V(ww + 0.02f, 0.03f, 0.14f), "Trim", 0.01f);
        Box("Casing top", w, V(0, wh / 2 + 0.045f, -0.055f), V(ww + 0.2f, 0.09f, 0.025f), "Trim");
        Box("Casing left", w, V(-ww / 2 - 0.045f, 0, -0.055f), V(0.09f, wh + 0.02f, 0.025f), "Trim"); Box("Casing right", w, V(ww / 2 + 0.045f, 0, -0.055f), V(0.09f, wh + 0.02f, 0.025f), "Trim");
        return w;
    }

    // ---------- doors and the breakable window ----------

    static Door MakeDoor(Transform s, string label, Vector3 pos, float openAngle, bool exterior)
    {
        Transform d = Group(label, s, pos);
        const float w = 0.9f, h = 2.06f;
        foreach (float side in new[] { -0.085f, 0.085f })
        {
            Box("Frame top", d, V(0, h + 0.03f, side), V(w + 0.16f, 0.1f, 0.03f), "Trim"); Box("Frame l", d, V(-w / 2 - 0.03f, h / 2, side), V(0.1f, h, 0.03f), "Trim"); Box("Frame r", d, V(w / 2 + 0.03f, h / 2, side), V(0.1f, h, 0.03f), "Trim");
        }
        Transform hinge = Group("Hinge", d, V(-w / 2 + 0.01f, 0, 0));
        string mat = exterior ? "DoorPaint" : "Trim";
        Transform leaf = Box("Leaf", hinge, V(w / 2 - 0.01f, h / 2, 0), V(w - 0.03f, h - 0.02f, 0.05f), mat);
        foreach (float z in new[] { -0.028f, 0.028f })
        {
            foreach (float y in new[] { -0.5f, 0.4f }) foreach (float x in new[] { -0.19f, 0.19f }) Box("Panel", leaf, V(x, y, z), V(0.28f, y < 0 ? 0.66f : 0.82f, 0.012f), mat, 0.005f);
            Put("Handle", leaf, MeshFactory.Lathe("handle", 20, V2(0, 0), V2(0.026f, 0), V2(0.026f, 0.006f), V2(0.01f, 0.01f), V2(0.01f, 0.035f), V2(0.026f, 0.045f), V2(0.028f, 0.06f), V2(0, 0.07f)), "Brass", V(0.36f, -0.03f, z), V(z < 0 ? -90 : 90, 0, 0));
        }
        leaf.gameObject.layer = DoorLayer;
        Solid(leaf, Vector3.zero, V(w, h, 0.07f));

        Door door = d.gameObject.AddComponent<Door>();
        door.game = game; door.label = label; door.exterior = exterior; door.hinge = hinge; door.openAngle = openAngle;
        door.leafCollider = leaf.GetComponent<Collider>();
        door.speaker = Speaker(d, V(0, 1, 0), 1.2f, 18);
        door.focusPoint = Group("Focus", d, V(0.2f, 1.1f, 0));
        if (exterior)
        {
            door.blocker = d.gameObject.AddComponent<NavMeshObstacle>();
            door.blocker.shape = NavMeshObstacleShape.Box; door.blocker.center = V(0, 1, 0); door.blocker.size = V(1f, 2, 0.2f); door.blocker.carving = true; door.blocker.carveOnlyStationary = false;
            Transform box = Box("Smart lock", leaf, V(0.36f, 0.12f, pos.z < 0 ? 0.04f : -0.04f), V(0.07f, 0.15f, 0.035f), "Black", 0.008f);
            door.lockLight = Box("Lock light", box, V(0, 0.045f, pos.z < 0 ? 0.019f : -0.019f), V(0.03f, 0.012f, 0.004f), "LedReady", 0.001f).GetComponent<Renderer>();
            door.lockArmedLook = M("LedReady"); door.lockDeadLook = M("LedDead");
        }
        return door;
    }

    static void BuildDoors()
    {
        Transform s = Group("Doors", room, Vector3.zero);
        officeDoor = MakeDoor(s, "Office door", V(-0.9f, 0, -2.32f), -100, false);
        frontDoor = MakeDoor(s, "Front door", V(1f, 0, South - 0.07f), -96, true);
        backDoor = MakeDoor(s, "Back door", V(6.9f, 0, D + 0.07f), 96, true);

        const float ww = 1.6f, wh = 1.33f;
        Transform w = WindowFrame(s, "Living room window", V(5.2f, 0.72f + wh / 2, South - 0.05f), 180, ww, wh, 3);
        var b = w.gameObject.AddComponent<BreakableWindow>();
        b.game = game;
        b.speaker = Speaker(w, Vector3.zero, 1.4f, 20);
        b.glass = Put("Glass", w, MeshFactory.Box(V(ww - 0.05f, wh - 0.1f, 0.006f), 0.001f), "Glass", Vector3.zero, default, false).gameObject;
        Transform cracks = Group("Cracks", w, V(0.3f, 0.1f, 0));
        for (int i = 0; i < 9; i++) { float a = i * 40 + i % 3 * 9, len = 0.12f + i * 37 % 20 * 0.01f; Box("Crack", cracks, Quaternion.Euler(0, 0, a) * V(len / 2, 0, 0), V(len, 0.003f, 0.009f), "Paper", 0.001f, V(0, 0, a)); }
        b.cracks = cracks.gameObject;
        cracks.gameObject.SetActive(false);
        Transform shards = Group("Shards", w, Vector3.zero);
        for (int i = 0; i < 16; i++) Box("Shard", shards, V(-0.7f + i * 29 % 15 * 0.1f, -0.72f - wh / 2 + 0.008f, -0.2f - i * 13 % 7 * 0.09f), V(0.05f + i % 4 * 0.02f, 0.004f, 0.04f + i % 3 * 0.02f), "Glass", 0.001f, V(0, i * 47, 0));
        b.shards = shards.gameObject;
        shards.gameObject.SetActive(false);
        Transform pane = Group("Pane", w, Vector3.zero);
        pane.gameObject.layer = PlayerWallLayer;
        Solid(pane, Vector3.zero, V(ww, wh, 0.04f));
        b.paneCollider = pane.GetComponent<Collider>();
        foreach (float x in new[] { 4.28f, 6.12f }) Put("Curtain", s, MeshFactory.Curtain("living", 0.42f, 2.1f, 5), "CurtainDark", V(x, 0.14f, South + 0.14f));

        house = system.AddComponent<House>();
        house.game = game; game.house = house;
        house.frontDoor = frontDoor; house.backDoor = backDoor; house.officeDoor = officeDoor;
        Transform e = Group("Ways in", null, Vector3.zero);
        house.entries = new[]
        {
            NewEntry(e, EntryKind.FrontDoor, "front door", V(1.2f, 0, -16.5f), V(1f, 0, -4.8f), V(1f, 0, -3.3f), frontDoor, null),
            NewEntry(e, EntryKind.BackDoor, "back door", V(-5.2f, 0, -15.5f), V(6.9f, 0, 2.98f), V(6.9f, 0, 1.5f), backDoor, null),
            NewEntry(e, EntryKind.LivingWindow, "living room window", V(4.2f, 0, -16.5f), V(5.2f, 0, -4.75f), V(5.2f, 0, -3.35f), null, b)
        };
        Transform[] Spots(string name, params Vector3[] at) { var list = new Transform[at.Length]; for (int i = 0; i < at.Length; i++) list[i] = Group(name + " " + (i + 1), e, at[i]); return list; }
        house.hallSpots = Spots("Hall search spot", V(-1.6f, 0, -3.3f), V(1.8f, 0, -3.2f));
        house.livingSpots = Spots("Living room search spot", V(3.8f, 0, -2.9f), V(6.6f, 0, -2.3f), V(6.5f, 0, 0.8f));
        house.officeSpots = Spots("Office search spot", V(-0.8f, 0, -1.3f), V(0.6f, 0, -0.4f));

        house.machines = new[]
        {
            NewMachine(Machine.BoltFront, "Bolt front door", "throws him back off the lock", 16, 9), NewMachine(Machine.BoltBack, "Bolt back door", "throws him back off the lock", 16, 9),
            NewMachine(Machine.Floodlights, "Floodlights", "blind everyone outside", 18, 24), NewMachine(Machine.Sprinkler, "Garden sprinkler", "stops them behind the house", 9, 20),
            NewMachine(Machine.Radio, "Living room radio", "lures them there from inside", 14, 28), NewMachine(Machine.Vacuum, "Robot vacuum", "trips the nearest one inside", 12, 26),
            NewMachine(Machine.Lights, "House lights", "off: they see less, so do you", 0, 0.5f)
        };
    }

    static House.Entry NewEntry(Transform e, EntryKind kind, string label, Vector3 spawn, Vector3 outside, Vector3 inside, Door door, BreakableWindow window) => new House.Entry
    {
        kind = kind, label = label, door = door, window = window, spawn = Group(label + ": arrives", e, spawn), outside = Group(label + ": outside", e, outside), inside = Group(label + ": inside", e, inside)
    };

    static House.MachineSetup NewMachine(Machine m, string label, string effect, float cost, float cooldown) => new House.MachineSetup { machine = m, label = label, effect = effect, cost = cost, cooldown = cooldown };

    // ---------- hall ----------

    static void BuildHall()
    {
        Transform h = Group("Hall", room, Vector3.zero);
        Box("Runner", h, V(0.2f, 0.006f, -3.25f), V(4f, 0.012f, 0.75f), "Runner", 0.004f);
        // Coats.
        Box("Coat rail", h, V(-1.7f, 1.7f, South + 0.02f), V(1f, 0.09f, 0.03f), "Walnut");
        for (int i = 0; i < 3; i++)
        {
            float x = -2.05f + i * 0.35f;
            Put("Hook", h, MeshFactory.Cylinder(0.01f, 0.07f, 10), "Brass", V(x, 1.68f, South + 0.03f), V(90, 0, 0));
            if (i < 2) Put("Coat", h, MeshFactory.Curtain("coat" + i, 0.3f, 0.95f, 3), i == 0 ? "ChairFabric" : "Black", V(x, 0.72f, South + 0.11f));
        }
        Transform bench = Group("Shoe bench", h, V(-1.7f, 0, South + 0.17f));
        Box("Seat", bench, V(0, 0.4f, 0), V(1f, 0.04f, 0.3f), "Oak", 0.008f);
        foreach (float x in new[] { -0.46f, 0.46f }) Box("Side", bench, V(x, 0.2f, 0), V(0.03f, 0.4f, 0.28f), "Oak");
        foreach (float x in new[] { -0.25f, 0.02f, 0.27f }) foreach (float o in new[] { -0.05f, 0.05f }) Box("Shoe", bench, V(x + o, 0.045f, 0.01f), V(0.075f, 0.08f, 0.25f), "SoftBlack", 0.03f);
        Solid(bench, V(0, 0.22f, 0), V(1f, 0.44f, 0.3f));
        // Fuse box.
        Transform fuse = Group("Fuse box", h, V(-2.5f, 1.5f, -3.0f), 90);
        Box("Case", fuse, V(0, 0, 0.04f), V(0.34f, 0.46f, 0.08f), "Grey", 0.01f); Box("Door", fuse, V(0, 0, 0.083f), V(0.3f, 0.42f, 0.01f), "White", 0.004f);
        for (int i = 0; i < 3; i++) Box("Light", fuse, V(-0.08f + i * 0.08f, 0.15f, 0.09f), V(0.014f, 0.014f, 0.004f), "LedReady", 0.001f);
        Picture(h, V(0.2f, 1.6f, HallTop), 0, 0, 0.36f, 0.45f, "Black"); Picture(h, V(0.75f, 1.6f, HallTop), 0, 2, 0.36f, 0.45f, "Black");

        // Wall lamp.
        Transform lamp = Group("Wall lamp", h, V(1.55f, 1.85f, HallTop - 0.02f));
        Box("Plate", lamp, Vector3.zero, V(0.09f, 0.16f, 0.03f), "Brass");
        bulbs.Add(Put("Shade", lamp, MeshFactory.Lathe("sconce", 28, V2(0.075f, 0), V2(0.055f, 0.15f)), "Shade", V(0, -0.02f, -0.11f), default, false).GetComponent<Renderer>());
        lamps.Add(Lamp("Light", lamp, V(0, 0.02f, -0.16f), LightType.Point, new Color(1f, 0.68f, 0.38f), 1.1f, 5f, true));

        // Robot vacuum in its dock.
        Box("Dock", h, V(-2.42f, 0.06f, -3.62f), V(0.1f, 0.12f, 0.2f), "Black", 0.01f);
        Transform v = Group("Robot vacuum", h, V(-2.18f, 0.005f, -3.62f), 90);
        Cyl("Body", v, V(0, 0.012f, 0), 0.165f, 0.075f, "White"); Cyl("Top", v, V(0, 0.085f, 0), 0.06f, 0.018f, "SoftBlack"); Box("Bumper", v, V(0, 0.045f, 0.155f), V(0.2f, 0.045f, 0.03f), "Black", 0.01f);
        var agent = v.gameObject.AddComponent<NavMeshAgent>();
        agent.radius = 0.17f; agent.height = 0.2f; agent.speed = 2.4f; agent.angularSpeed = 500; agent.acceleration = 9; agent.enabled = false; agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
        var vac = v.gameObject.AddComponent<RobotVacuum>();
        vac.game = game;
        vac.motor = sound.vacuumSpeaker = Speaker(v, V(0, 0.1f, 0), 1f, 12);
        vac.beacon = Lamp("Beacon", v, V(0, 0.18f, 0), LightType.Point, new Color(0.4f, 0.8f, 1f), 0.5f, 1.6f);
        house.vacuum = vac;
    }

    // ---------- living room and kitchen ----------

    static void BuildLiving()
    {
        Transform l = Group("Living room", room, Vector3.zero);
        Box("Rug", l, V(4.35f, 0.006f, 0.95f), V(2.6f, 0.012f, 2.1f), "Runner", 0.004f);

        Transform sofa = Group("Sofa", l, V(5.35f, 0, 0.95f), -90);
        Box("Base", sofa, V(0, 0.24f, 0), V(1.95f, 0.26f, 0.8f), "Sofa", 0.05f); Box("Back", sofa, V(0, 0.58f, -0.33f), V(1.95f, 0.52f, 0.2f), "Sofa", 0.08f, V(-8, 0, 0));
        foreach (float x in new[] { -0.93f, 0.93f }) Box("Arm", sofa, V(x, 0.38f, 0), V(0.17f, 0.46f, 0.82f), "Sofa", 0.07f);
        foreach (float x in new[] { -0.43f, 0.43f }) Box("Cushion", sofa, V(x, 0.42f, 0.05f), V(0.82f, 0.15f, 0.62f), "Sofa", 0.06f);
        Box("Pillow", sofa, V(-0.6f, 0.62f, -0.14f), V(0.4f, 0.38f, 0.13f), "Cushion", 0.06f, V(-18, 10, 5));
        Solid(sofa, V(0, 0.42f, -0.02f), V(2.05f, 0.84f, 0.85f));

        Transform tv = Group("TV", l, V(2.86f, 0, 0.95f), 90);
        Box("Bench", tv, V(0, 0.24f, 0), V(1.5f, 0.36f, 0.38f), "Walnut", 0.01f); Box("Screen", tv, V(0, 0.84f, -0.05f), V(1.15f, 0.66f, 0.04f), "ScreenOff", 0.008f); Box("Foot", tv, V(0, 0.46f, -0.05f), V(0.3f, 0.09f, 0.18f), "Black");
        Solid(tv, V(0, 0.45f, 0), V(1.5f, 0.9f, 0.42f));
        Transform table = Group("Coffee table", l, V(4.15f, 0, 0.95f));
        Box("Top", table, V(0, 0.38f, 0), V(0.55f, 0.04f, 1f), "Oak", 0.01f); foreach (float x in new[] { -0.22f, 0.22f }) foreach (float z in new[] { -0.43f, 0.43f }) Box("Leg", table, V(x, 0.18f, z), V(0.04f, 0.36f, 0.04f), "Black");
        Box("Book", table, V(0.05f, 0.415f, 0.2f), V(0.16f, 0.03f, 0.22f), "Book0", 0.003f, V(0, 20, 0));
        Solid(table, V(0, 0.21f, 0), V(0.55f, 0.42f, 1f));

        // Sideboard with the radio.
        Transform side = Group("Sideboard", l, V(2.85f, 0, -1.75f), 90);
        Box("Body", side, V(0, 0.42f, 0), V(1.1f, 0.68f, 0.38f), "Walnut", 0.01f);
        foreach (float x in new[] { -0.27f, 0.27f }) { Box("Front", side, V(x, 0.42f, 0.195f), V(0.51f, 0.62f, 0.015f), "Oak", 0.004f); Cyl("Knob", side, V(x * 0.25f, 0.45f, 0.2f), 0.011f, 0.02f, "Brass", V(90, 0, 0)); }
        foreach (float x in new[] { -0.5f, 0.5f }) Box("Leg", side, V(x, 0.05f, 0), V(0.04f, 0.1f, 0.3f), "Black");
        Solid(side, V(0, 0.45f, 0), V(1.1f, 0.9f, 0.4f));
        Transform r = Group("Radio", side, V(-0.2f, 0.76f, 0));
        Box("Body", r, V(0, 0.09f, 0), V(0.30f, 0.17f, 0.11f), "Oak", 0.018f); Box("Speaker cloth", r, V(-0.05f, 0.09f, 0.056f), V(0.17f, 0.13f, 0.006f), "Cushion", 0.003f);
        foreach (float y in new[] { 0.055f, 0.12f }) Put("Dial", r, MeshFactory.Cylinder(0.019f, 0.014f, 24), "Brass", V(0.095f, y, 0.054f), V(90, 0, 0));
        house.radioSpeaker = sound.radioSpeaker = Speaker(r, V(0, 0.09f, 0.08f), 1.6f, 16);
        house.radioSpot = Group("Radio spot", l, V(3.75f, 0, -1.7f));

        // Dining table.
        Transform d = Group("Dining table", l, V(5.05f, 0, -1.25f));
        Box("Top", d, V(0, 0.73f, 0), V(1.15f, 0.04f, 0.75f), "Oak", 0.01f); foreach (float x in new[] { -0.5f, 0.5f }) foreach (float z in new[] { -0.3f, 0.3f }) Box("Leg", d, V(x, 0.36f, z), V(0.05f, 0.72f, 0.05f), "Oak");
        Solid(d, V(0, 0.38f, 0), V(1.15f, 0.76f, 0.75f));
        WoodChair(d, V(-0.1f, 0, 0.55f), 170); WoodChair(d, V(0.15f, 0, -0.58f), 12);
        Cyl("Bowl", d, V(0.1f, 0.75f, 0), 0.13f, 0.06f, "CeramicBlue");

        // Kitchen along the east wall. Local +z points into the room.
        Transform k = Group("Kitchen", l, V(East - 0.3f, 0, -1.75f), -90);
        Box("Cabinets", k, V(0, 0.46f, 0), V(4.1f, 0.78f, 0.58f), "Kitchen", 0.004f); Box("Plinth", k, V(0, 0.05f, -0.03f), V(4.1f, 0.1f, 0.5f), "Black", 0.002f); Box("Counter", k, V(0, 0.875f, 0.01f), V(4.14f, 0.04f, 0.62f), "Oak", 0.006f);
        for (int i = 0; i < 7; i++) { Box("Front", k, V(-1.76f + i * 0.587f, 0.46f, 0.296f), V(0.57f, 0.75f, 0.018f), "Kitchen", 0.004f); Box("Pull", k, V(-1.76f + i * 0.587f, 0.78f, 0.315f), V(0.16f, 0.014f, 0.02f), "Brass", 0.004f); }
        for (int i = 0; i < 4; i++) Box("Wall cupboard", k, V(-1.3f + i * 0.72f, 1.82f, -0.13f), V(0.70f, 0.62f, 0.32f), "Kitchen", 0.004f);
        Box("Sink", k, V(-0.9f, 0.892f, 0.02f), V(0.5f, 0.012f, 0.38f), "Steel", 0.004f); Put("Tap", k, MeshFactory.Tube("tap", 0.012f, 10, V(0, 0, 0), V(0, 0.2f, 0), V(0, 0.27f, 0.05f), V(0, 0.27f, 0.13f), V(0, 0.22f, 0.15f)), "Steel", V(-0.9f, 0.9f, -0.2f));
        Box("Hob", k, V(1.2f, 0.898f, 0.02f), V(0.56f, 0.01f, 0.48f), "ScreenOff", 0.003f);
        Cyl("Pan", k, V(1.3f, 0.905f, 0.1f), 0.11f, 0.06f, "Black"); Box("Knife block", k, V(0.65f, 0.98f, -0.15f), V(0.1f, 0.2f, 0.14f), "Walnut", 0.01f, V(-12, 0, 0));
        Solid(k, V(0, 0.46f, 0), V(4.14f, 0.92f, 0.62f));
        Lamp("Cupboard light", k, V(0.1f, 1.48f, 0.1f), LightType.Spot, new Color(1f, 0.8f, 0.55f), 2.2f, 2.2f);
        Light under = k.Find("Cupboard light").GetComponent<Light>();
        under.transform.localRotation = Quaternion.Euler(80, 0, 0); under.spotAngle = 120; under.innerSpotAngle = 40;
        lamps.Add(under);
        bulbs.Add(Box("Light strip", k, V(-0.2f, 1.5f, -0.05f), V(1.6f, 0.012f, 0.03f), "Shade", 0.003f).GetComponent<Renderer>());

        Transform t = Group("Bread tin", k, V(0.12f, 0.895f, 0.05f));
        Box("Tin", t, V(0, 0.085f, 0), V(0.32f, 0.17f, 0.2f), "Red", 0.02f); Box("Smart lock", t, V(0, 0.12f, 0.104f), V(0.05f, 0.05f, 0.012f), "Black", 0.003f);
        tin = t.gameObject.AddComponent<AmmoTin>();
        tin.game = game; tin.lid = Box("Lid", t, V(0, 0.18f, 0), V(0.33f, 0.03f, 0.21f), "White", 0.01f); tin.focusPoint = Group("Focus", t, V(0, 0.1f, 0));

        Transform f = Group("Fridge", l, V(East - 0.34f, 0, 0.72f), -90);
        Box("Body", f, V(0, 0.93f, 0), V(0.66f, 1.84f, 0.62f), "White", 0.02f); Box("Gap", f, V(0, 1.25f, 0.311f), V(0.66f, 0.012f, 0.004f), "Black", 0.001f); foreach (float y in new[] { 1.0f, 1.42f }) Box("Handle", f, V(-0.27f, y, 0.335f), V(0.022f, 0.3f, 0.03f), "Steel", 0.008f);
        Solid(f, V(0, 0.95f, 0), V(0.68f, 1.9f, 0.64f));

        // Floor lamp in the corner by the TV.
        Transform fl = Group("Living room lamp", l, V(3.0f, 0, 2.0f));
        Cyl("Base", fl, Vector3.zero, 0.13f, 0.022f, "Black"); Cyl("Pole", fl, V(0, 0.02f, 0), 0.011f, 1.42f, "Brass");
        bulbs.Add(Put("Shade", fl, MeshFactory.Lathe("floor shade", 36, V2(0.19f, 0), V2(0.14f, 0.24f)), "Shade", V(0, 1.34f, 0), default, false).GetComponent<Renderer>());
        lamps.Add(Lamp("Light", fl, V(0.1f, 1.44f, -0.1f), LightType.Point, new Color(1f, 0.66f, 0.36f), 1.5f, 6.5f, true));
        Solid(fl, V(0, 0.5f, 0), V(0.2f, 1, 0.2f));
        Picture(l, V(2.64f, 1.6f, -1.75f), -90, 1, 0.5f, 0.62f, "Walnut");
        Transform plant = PottedPlant(l, V(6.05f, 0, 2.0f), "floor", 0.15f, 0.28f, "Ceramic", 34, 0.85f, 0.055f, 1.25f);
        Solid(plant, V(0, 0.3f, 0), V(0.3f, 0.6f, 0.3f));
    }

    static void WoodChair(Transform parent, Vector3 pos, float turn)
    {
        Transform c = Group("Chair", parent, pos, turn);
        Box("Seat", c, V(0, 0.45f, 0), V(0.42f, 0.035f, 0.42f), "Walnut", 0.012f);
        foreach (float x in new[] { -0.18f, 0.18f }) { Box("Leg", c, V(x, 0.22f, 0.18f), V(0.035f, 0.44f, 0.035f), "Walnut"); Box("Back leg", c, V(x, 0.45f, -0.19f), V(0.035f, 0.9f, 0.035f), "Walnut"); }
        foreach (float y in new[] { 0.65f, 0.84f }) Box("Rail", c, V(0, y, -0.19f), V(0.38f, 0.08f, 0.02f), "Walnut");
    }

    // ---------- security cameras ----------

    static SecurityCameras cctv;
    static RenderTexture[] feeds;

    static void BuildCameras()
    {
        Transform c = Group("Security cameras", null, Vector3.zero);
        cctv = c.gameObject.AddComponent<SecurityCameras>();
        cctv.game = game;
        cctv.labels = new[] { "FRONT", "GARDEN", "HALL", "LIVING ROOM" };
        Vector3[] at = { V(3.9f, 2.45f, -4.6f), V(7.95f, 2.5f, 3.1f), V(-2.42f, 2.42f, -2.5f), V(2.74f, 2.42f, -0.9f) };
        Vector3[] to = { V(0.6f, 0.7f, -6.3f), V(3.6f, 0.3f, 4.6f), V(1.6f, 0.7f, -3.5f), V(7f, 0.55f, -0.75f) };
        float[] fov = { 62, 66, 58, 70 };
        cctv.cameras = new Camera[4];
        feeds = new RenderTexture[4];
        for (int i = 0; i < 4; i++)
        {
            Transform t = Group(cctv.labels[i] + " camera", c, at[i]);
            t.rotation = Quaternion.LookRotation(to[i] - at[i]);
            Transform body = Put("Case", t, MeshFactory.Cylinder(0.035f, 0.12f, 20), "White", V(0, 0, -0.13f), V(90, 0, 0)); body.gameObject.layer = 0;
            Cyl("Lens", t, V(0, 0, -0.008f), 0.024f, 0.004f, "Black", V(90, 0, 0)); Box("Red light", t, V(0.02f, 0.022f, -0.006f), V(0.006f, 0.006f, 0.004f), "LedDead", 0.001f);
            var cam = t.gameObject.AddComponent<Camera>();
            cam.fieldOfView = fov[i]; cam.nearClipPlane = 0.06f; cam.farClipPlane = 60;
            feeds[i] = new RenderTexture(640, 360, 24, RenderTextureFormat.ARGB32) { name = "Feed " + (i + 1), antiAliasing = 1 };
            UnityEditor.AssetDatabase.CreateAsset(feeds[i], "Assets/Generated/Feed" + (i + 1) + ".renderTexture");
            cam.targetTexture = feeds[i];
            var data = t.gameObject.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true; data.renderShadows = false; data.volumeLayerMask = 1 << CameraLookLayer; data.volumeTrigger = t;
            cam.enabled = false;
            cctv.cameras[i] = cam;
        }
    }
}
