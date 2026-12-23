using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Ground, plants, buildings, fences and trees.
public static partial class SceneBuilder
{
    static void BuildGround()
    {
        Rect area = FarmLayout.MaskArea;
        Texture2D mask = TextureKit.Save("Track mask", 1024, 1024, (x, y) =>
        {
            float wx = area.xMin + (x + 0.5f) / 1024f * area.width, wz = area.yMin + (y + 0.5f) / 1024f * area.height;
            return new Color(FarmLayout.Track(wx, wz), FarmLayout.Rut(wx, wz), 0f, 1f);
        }, i => { i.sRGBTexture = false; i.wrapMode = TextureWrapMode.Clamp; i.anisoLevel = 8; i.textureCompression = TextureImporterCompression.CompressedHQ; });
        mGround.SetTexture("_TrackMask", mask);
        mGround.SetVector("_MaskRect", new Vector4(area.xMin, area.yMin, area.width, area.height));

        // Fine squares near the farm, wide ones in the hills.
        float[] Axis(float centre)
        {
            var a = new List<float>();
            for (float d = 0f, step = 2f; d < 520f; d += step)
            {
                if (d > 60f) step *= 1.12f;
                a.Add(centre + d);
                if (d > 0f) a.Add(centre - d);
            }
            a.Sort();
            return a.ToArray();
        }
        float[] xs = Axis(10f), zs = Axis(-10f);
        var verts = new Vector3[xs.Length * zs.Length];
        var tris = new List<int>();
        Rect field = FarmLayout.Field;
        for (int z = 0; z < zs.Length; z++)
            for (int x = 0; x < xs.Length; x++)
            {
                float y = FarmLayout.Height(xs[x], zs[z]);
                // Dip under the field so that furrows never poke through.
                if (xs[x] > field.xMin + 0.5f && xs[x] < field.xMax - 0.5f && zs[z] > field.yMin + 0.5f && zs[z] < field.yMax - 0.5f) y -= 1.2f;
                verts[z * xs.Length + x] = new Vector3(xs[x], y, zs[z]);
                if (x == 0 || z == 0) continue;
                int i = z * xs.Length + x, w = xs.Length;
                tris.AddRange(new[] { i - w - 1, i - 1, i, i - w - 1, i, i - w });
            }
        var mesh = new Mesh { name = "Ground", vertices = verts };
        mesh.SetTriangles(tris, 0);
        var normals = new Vector3[verts.Length];
        for (int i = 0; i < verts.Length; i++)
        {
            float x = verts[i].x, z = verts[i].z;
            normals[i] = new Vector3(FarmLayout.Height(x - 1f, z) - FarmLayout.Height(x + 1f, z), 2f, FarmLayout.Height(x, z - 1f) - FarmLayout.Height(x, z + 1f)).normalized;
        }
        mesh.normals = normals;
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, "Assets/Generated/Meshes/Ground.asset");
        MeshKit.Place("Ground", mesh, new[] { mGround }, world);
    }

    static void Patch(string name, FoliageKind kind, Material m, Rect area, float density, float low, float high, Color a, Color b, int seed, bool shadows)
    {
        var go = new GameObject(name);
        go.transform.SetParent(world.Find("Plants"), false);
        go.SetActive(false);
        go.AddComponent<MeshFilter>();
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        var p = go.AddComponent<FoliagePatch>();
        p.kind = kind;
        p.area = area;
        p.plantsPerSquareMetre = density;
        p.heightRange = new Vector2(low, high);
        p.colorA = a;
        p.colorB = b;
        p.seed = seed;
        go.SetActive(true);
    }

    static void BuildPlants()
    {
        Empty("Plants", world);
        Rect f = FarmLayout.Field;
        for (int i = 0; i < 4; i++)
            Patch("Weeds " + (i + 1), FoliageKind.Weeds, mWeeds, new Rect(f.xMin + 0.1f + i * 9.95f, f.yMin + 0.15f, 9.95f, f.height - 0.3f),
                13f, 0.32f, 0.95f, new Color(0.40f, 0.43f, 0.14f), new Color(0.20f, 0.28f, 0.09f), 100 + i, true);

        Color grassA = new Color(0.36f, 0.41f, 0.14f), grassB = new Color(0.24f, 0.32f, 0.10f);
        int seed = 1;
        for (float x = -34f; x < 47f; x += 27f)
            for (float z = -42f; z < 21f; z += 21f)
                Patch("Grass", FoliageKind.Grass, mGrass, new Rect(x, z, 27f, 21f), 12f, 0.08f, 0.30f, grassA, grassB, seed++, false);
        // Longer, thinner grass outside the fences.
        Rect[] outside = { new Rect(-60f, -62f, 26f, 90f), new Rect(47f, -62f, 24f, 90f), new Rect(-34f, -44.5f, 81f, 2.5f) };
        foreach (Rect r in outside)
            Patch("Rough grass", FoliageKind.Grass, mGrass, r, 3f, 0.2f, 0.6f, new Color(0.50f, 0.47f, 0.19f), grassB, seed++, false);

        Color wheatA = new Color(0.80f, 0.60f, 0.25f), wheatB = new Color(0.62f, 0.44f, 0.16f);
        for (int i = 0; i < 3; i++)
        {
            Patch("Neighbour's wheat, north", FoliageKind.Wheat, mWheat, new Rect(-34f + i * 26f, 21.5f, 26f, 24f), 9f, 0.75f, 1.05f, wheatA, wheatB, 200 + i, true);
            Patch("Neighbour's wheat, south", FoliageKind.Wheat, mWheat, new Rect(-34f + i * 27f, -62f, 27f, 17.5f), 8f, 0.75f, 1.05f, wheatA, wheatB, 300 + i, true);
        }
    }

    // ------------------------------------------------------------------ buildings

    static readonly Color ink = new Color(0.10f, 0.08f, 0.06f), chalk = new Color(0.90f, 0.86f, 0.76f);
    static readonly Quaternion facingWest = Quaternion.Euler(0f, 90f, 0f);   // text you read while looking east

    static void BuildBuildings()
    {
        Transform t = Empty("Buildings", world);
        BuildShed(t);
        BuildDataBarn(t);
        BuildBarn(t);
        BuildHouse(t);
        BuildWindPump(t);
        BuildSmallThings(t);
    }

    /// <summary>Open-fronted machinery shed. Its three bays face the lane.</summary>
    static void BuildShed(Transform parent)
    {
        Transform t = Empty("Machinery shed", parent, new Vector3(0f, 0f, 0f));
        const float front = 33.6f, back = 43f, half = 12.8f, hf = 5.0f, hb = 3.7f;
        var k = new MeshKit();
        k.Mat(mConcrete).Box(new Vector3((front + back) * 0.5f, 0.0f, 0f), new Vector3(back - front + 0.8f, 0.12f, half * 2f + 0.8f), 0.03f);
        float[] posts = { -12.6f, -4.15f, 4.15f, 12.6f };
        k.Mat(mWood);
        foreach (float z in posts)
        {
            k.Box(new Vector3(front, hf * 0.5f, z), new Vector3(0.3f, hf, 0.3f), 0.03f);
            k.Box(new Vector3(back, hb * 0.5f, z), new Vector3(0.3f, hb, 0.3f), 0.03f);
            k.Bar(new Vector3(front, hf - 0.15f, z), new Vector3(back, hb - 0.15f, z), 0.2f, 0.32f);
            k.Bar(new Vector3(front + 0.05f, 3.6f, z), new Vector3(front + 1.5f, 4.65f, z), 0.14f);
            if (z < 12f) k.Bar(new Vector3(front, 3.7f, z), new Vector3(front, 4.6f, z + 1.0f), 0.14f);
            if (z > -12f) k.Bar(new Vector3(front, 3.7f, z), new Vector3(front, 4.6f, z - 1.0f), 0.14f);
        }
        k.Box(new Vector3(front, hf - 0.35f, 0f), new Vector3(0.24f, 0.5f, half * 2f), 0.03f);
        for (int i = 1; i < 6; i++)
        {
            float u = i / 6f;
            k.Box(new Vector3(Mathf.Lerp(front, back, u), Mathf.Lerp(hf, hb, u) + 0.04f, 0f), new Vector3(0.12f, 0.16f, half * 2f), 0.01f);
        }
        k.Mat(mWood);
        k.Box(new Vector3(back + 0.1f, hb * 0.5f, 0f), new Vector3(0.12f, hb, half * 2f), 0.01f);
        foreach (float z in new[] { -half, half })
            k.Extrude2(new[] { new Vector2(front, 0f), new Vector2(back, 0f), new Vector2(back, hb), new Vector2(front, hf) }, z - 0.06f, z + 0.06f);
        k.Mat(mRoof);
        var slope = Quaternion.Euler(0f, 0f, -Mathf.Atan2(hf - hb, back - front) * Mathf.Rad2Deg);
        k.Box(new Vector3((front + back) * 0.5f - 0.2f, (hf + hb) * 0.5f + 0.17f, 0f), new Vector3(back - front + 1.8f, 0.09f, half * 2f + 1.2f), 0.01f, slope);
        // Work lamps under the beam.
        for (int i = -1; i <= 1; i++)
        {
            k.Mat(mDark).Cyl(new Vector3(front + 0.6f, 4.5f, i * 8.3f), new Vector3(front + 0.6f, 4.3f, i * 8.3f), 0.08f, 0.26f);
            k.Mat(mLamp).Disc(new Vector3(front + 0.6f, 4.295f, i * 8.3f), Vector3.down, 0.22f);
        }
        k.Place("Shed", t);
        string[] names = { "REFACTOR PLOUGH", "DEPLOY SEEDER", "HARVESTER" };
        var signs = new MeshKit().Mat(mWhiteWood);
        for (int i = 0; i < 3; i++)
        {
            float z = (i - 1) * 8.3f;
            signs.Box(new Vector3(front - 0.2f, hf - 0.36f, z), new Vector3(0.07f, 0.62f, 4.8f), 0.02f);
            Letter(names[i], t, new Vector3(front - 0.245f, hf - 0.36f, z), facingWest, 0.30f, ink);
        }
        signs.Place("Bay signs", t);
        Solid("Shed collider", t, new Vector3(38.4f, 2.6f, 0f), new Vector3(10.2f, 5.2f, 26.8f));
    }

    /// <summary>Two silos, a bucket elevator and the intake grate in the lane.</summary>
    static void BuildDataBarn(Transform parent)
    {
        Transform t = Empty("Data barn", parent);
        var k = new MeshKit();
        Vector3[] silos = { new Vector3(39f, 0f, -19.6f), new Vector3(39f, 0f, -25.8f) };
        foreach (Vector3 s in silos)
        {
            k.Mat(mConcrete).Cyl(s, s + Vector3.up * 0.35f, 2.9f, 2.9f, 32);
            k.Mat(mGalvanised).Cyl(s + Vector3.up * 0.35f, s + Vector3.up * 9.6f, 2.6f, 2.6f, 40, false);
            k.Cyl(s + Vector3.up * 9.6f, s + Vector3.up * 11.2f, 2.75f, 0.45f, 32);
            k.Mat(mDark).Cyl(s + Vector3.up * 11.1f, s + Vector3.up * 11.6f, 0.45f, 0.45f, 16);
            for (int i = 1; i < 6; i++) k.Mat(mSteel).Lathe(s + Vector3.up * (0.35f + i * 1.55f), Vector3.up, new[] { new Vector2(2.6f, -0.05f), new Vector2(2.66f, -0.03f), new Vector2(2.66f, 0.03f), new Vector2(2.6f, 0.05f) }, 40);
            // Status lights round the eaves: it is a data centre after all.
            for (int i = 0; i < 26; i++)
            {
                float a = i * Mathf.PI * 2f / 26f;
                k.Mat(i % 5 == 2 ? mLedAmber : mLedGreen).Box(s + new Vector3(Mathf.Cos(a) * 2.63f, 9.2f, Mathf.Sin(a) * 2.63f), new Vector3(0.09f, 0.09f, 0.09f), 0.01f);
            }
            // Ladder on the lane side.
            for (int i = 0; i < 2; i++) k.Mat(mSteel).Bar(s + new Vector3(-1.45f, 0.4f, 2.25f + i * 0.0f) + new Vector3(-0.0f, 0f, i * 0.42f), s + new Vector3(-1.45f, 9.6f, 2.25f + i * 0.42f), 0.05f);
            for (float y = 0.7f; y < 9.5f; y += 0.42f) k.Bar(s + new Vector3(-1.45f, y, 2.25f), s + new Vector3(-1.45f, y, 2.67f), 0.035f);
        }

        // Elevator leg and its down-pipes.
        Vector3 leg = new Vector3(35.0f, 0f, -22.7f);
        k.Mat(mGalvanised).Box(leg + Vector3.up * 6.4f, new Vector3(0.55f, 12.8f, 0.8f), 0.03f);
        k.Mat(mGreen).Box(leg + Vector3.up * 12.9f, new Vector3(0.95f, 0.9f, 1.2f), 0.12f);
        k.Box(leg + Vector3.up * 0.6f, new Vector3(1.0f, 1.2f, 1.3f), 0.08f);
        foreach (Vector3 s in silos) k.Mat(mGalvanised).Cyl(leg + Vector3.up * 12.7f, s + Vector3.up * 11.4f, 0.17f, 0.17f, 12);
        for (float y = 2f; y < 12f; y += 2.5f) k.Mat(mSteel).Box(leg + Vector3.up * y, new Vector3(0.62f, 0.09f, 0.87f), 0.01f);

        // Covered trench from the grate, and the grate itself.
        k.Mat(mConcrete).Box(new Vector3(32.9f, 0.04f, -22.7f), new Vector3(4.4f, 0.16f, 1.3f), 0.03f);
        k.Box(new Vector3(29f, 0.0f, -22.7f), new Vector3(4.6f, 0.07f, 3.4f), 0.02f);
        k.Mat(mDark).Box(new Vector3(29f, 0.02f, -22.7f), new Vector3(3.6f, 0.06f, 2.5f), 0.01f);
        k.Mat(mSteel);
        for (int i = 0; i < 17; i++) k.Box(new Vector3(27.3f + i * 0.2125f, 0.055f, -22.7f), new Vector3(0.05f, 0.05f, 2.5f), 0.01f);
        k.Mat(mOrange);
        foreach (float z in new[] { -24.6f, -20.8f })
            foreach (float x in new[] { 26.2f, 32.0f })
                k.Cyl(new Vector3(x, 0f, z), new Vector3(x, 0.95f, z), 0.09f, 0.09f, 12);

        // Row of cooling units.
        for (int i = 0; i < 3; i++)
        {
            var c = new Vector3(35.4f, 0.75f, -27.6f + i * 1.5f);
            k.Mat(mCream).Box(c, new Vector3(0.9f, 1.4f, 1.3f), 0.06f);
            k.Mat(mDark).Disc(c + new Vector3(-0.455f, 0.05f, 0f), Vector3.left, 0.50f, 24);
            var fan = new MeshKit().Mat(mSteel);
            for (int b = 0; b < 5; b++)
            {
                fan.M = Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, b * 72f));
                fan.Box(new Vector3(0f, 0.25f, 0f), new Vector3(0.17f, 0.42f, 0.015f), 0.004f, Quaternion.Euler(0f, 28f, 0f));
            }
            GameObject blades = fan.Place("Cooling fan " + i, t, c + new Vector3(-0.48f, 0.05f, 0f), Quaternion.Euler(0f, 90f, 0f));
            Set(blades.AddComponent<Spinner>(), "degreesPerSecond", 420f + i * 60f);
            k.Mat(mLedGreen).Box(c + new Vector3(-0.46f, 0.60f, 0.52f), new Vector3(0.03f, 0.05f, 0.09f), 0.005f);
        }

        // Level gauge frame on the lane side of the north silo.
        k.Mat(mDark).Box(new Vector3(36.32f, 4.6f, -19.6f), new Vector3(0.12f, 7.2f, 0.9f), 0.03f);
        k.Mat(mSteel);
        for (int i = 0; i <= 10; i++) k.Box(new Vector3(36.24f, 1.2f + i * 0.68f, -19.98f), new Vector3(0.03f, 0.03f, 0.12f), 0.005f);
        k.Mat(mWhiteWood).Box(new Vector3(36.35f, 8.75f, -25.8f), new Vector3(0.08f, 0.0f + 0.9f, 3.9f), 0.03f);
        k.Place("Silos", t);
        Letter("DATA BARN", t, new Vector3(36.29f, 8.75f, -25.8f), facingWest, 0.44f, ink);

        var level = new MeshKit().Mat(mLedGreen).Box(new Vector3(0f, 3.4f, 0f), new Vector3(0.05f, 6.8f, 0.42f), 0.0f);
        level.Place("Silo level", t, new Vector3(36.25f, 1.2f, -19.55f));

        Solid("Silo collider", t, new Vector3(38.3f, 3f, -22.7f), new Vector3(8.4f, 6f, 12.5f));
        Empty("Intake pit", t, new Vector3(29f, 0f, -22.7f));
    }

    static void BuildBarn(Transform parent)
    {
        Transform t = Empty("Red barn", parent, new Vector3(58f, 0f, 9f));
        var k = new MeshKit();
        const float w = 6.5f, len = 9.5f;
        // The gable end faces the farm: x runs along the building.
        Vector2[] gable = { new Vector2(-w, 0f), new Vector2(w, 0f), new Vector2(w, 5.2f), new Vector2(4.1f, 8.4f), new Vector2(0f, 10.2f), new Vector2(-4.1f, 8.4f), new Vector2(-w, 5.2f) };
        k.Mat(mBarnRed).Extrude(gable, -len, len);
        k.Mat(mRoof);
        void Slab(Vector2 a, Vector2 b)
        {
            Vector2 d = b - a, n = new Vector2(-d.y, d.x).normalized;
            if (n.y < 0f) n = -n;
            Vector2 m = (a + b) * 0.5f + n * 0.09f;
            k.Box(new Vector3(0f, m.y, m.x), new Vector3(len * 2f + 1f, 0.12f, d.magnitude + 0.25f), 0.01f, Quaternion.Euler(-Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, 0f, 0f));
        }
        Slab(new Vector2(-w - 0.35f, 4.75f), new Vector2(-4.1f, 8.4f));
        Slab(new Vector2(-4.1f, 8.4f), new Vector2(0f, 10.2f));
        Slab(new Vector2(0f, 10.2f), new Vector2(4.1f, 8.4f));
        Slab(new Vector2(4.1f, 8.4f), new Vector2(w + 0.35f, 4.75f));
        // Doors with crossed braces, loft hatch and white trim on the west gable.
        float f = -len - 0.05f;
        k.Mat(mWhiteWood);
        foreach (float s in new[] { -1f, 1f })
        {
            k.Mat(mBarnRed).Box(new Vector3(f, 2.05f, s * 1.55f), new Vector3(0.12f, 4.0f, 3.0f), 0.02f);
            k.Mat(mWhiteWood);
            k.Box(new Vector3(f - 0.08f, 4.0f, s * 1.55f), new Vector3(0.07f, 0.2f, 3.05f), 0.01f);
            k.Box(new Vector3(f - 0.08f, 0.15f, s * 1.55f), new Vector3(0.07f, 0.2f, 3.05f), 0.01f);
            k.Box(new Vector3(f - 0.08f, 2.05f, s * 0.12f), new Vector3(0.07f, 4.0f, 0.18f), 0.01f);
            k.Box(new Vector3(f - 0.08f, 2.05f, s * 2.98f), new Vector3(0.07f, 4.0f, 0.18f), 0.01f);
            k.Bar(new Vector3(f - 0.08f, 0.2f, s * 0.2f), new Vector3(f - 0.08f, 3.95f, s * 2.9f), 0.07f, 0.18f);
            k.Bar(new Vector3(f - 0.08f, 3.95f, s * 0.2f), new Vector3(f - 0.08f, 0.2f, s * 2.9f), 0.07f, 0.18f);
            k.Box(new Vector3(-len, 2.6f, s * w), new Vector3(0.22f, 5.2f, 0.22f), 0.02f);
            k.Bar(new Vector3(-len - 0.05f, 5.2f, s * w), new Vector3(-len - 0.05f, 8.35f, s * 4.1f), 0.12f, 0.24f);
            k.Bar(new Vector3(-len - 0.05f, 8.35f, s * 4.1f), new Vector3(-len - 0.05f, 10.15f, 0f), 0.12f, 0.24f);
        }
        k.Mat(mWindow).Box(new Vector3(f, 6.6f, 0f), new Vector3(0.05f, 1.3f, 1.5f), 0.0f);
        k.Mat(mWhiteWood);
        k.Box(new Vector3(f - 0.04f, 6.6f, 0f), new Vector3(0.08f, 1.3f, 0.09f), 0.01f);
        k.Box(new Vector3(f - 0.04f, 6.6f, 0f), new Vector3(0.08f, 0.09f, 1.5f), 0.01f);
        foreach (float y in new[] { 5.9f, 7.3f }) k.Box(new Vector3(f - 0.04f, y, 0f), new Vector3(0.1f, 0.15f, 1.8f), 0.01f);
        foreach (float z in new[] { -0.82f, 0.82f }) k.Box(new Vector3(f - 0.04f, 6.6f, z), new Vector3(0.1f, 1.5f, 0.15f), 0.01f);
        k.Place("Barn", t);
        Letter("HOPPER & SONS\nMANAGED FIELDS", t, new Vector3(f - 0.12f, 5.0f, 0f), facingWest, 0.36f, chalk, 9f);
    }

    static void BuildHouse(Transform parent)
    {
        Transform t = Empty("Farmhouse", parent, new Vector3(62f, 0f, -20f));
        var k = new MeshKit();
        k.Mat(mWhiteWood).Extrude(new[] { new Vector2(-4f, 0f), new Vector2(4f, 0f), new Vector2(4f, 4.6f), new Vector2(0f, 7.6f), new Vector2(-4f, 4.6f) }, -5.5f, 5.5f);
        k.Mat(mRoof);
        foreach (float s in new[] { -1f, 1f })
            k.Box(new Vector3(0f, 6.1f, s * 2.2f), new Vector3(12f, 0.14f, 5.7f), 0.01f, Quaternion.Euler(s * 36.9f, 0f, 0f));
        k.Mat(mConcrete).Box(new Vector3(2.8f, 7.4f, 1.2f), new Vector3(0.8f, 2.4f, 0.8f), 0.03f);
        foreach (float z in new[] { -2.2f, 2.2f })
            foreach (float y in new[] { 1.6f, 3.9f })
            {
                k.Mat(mWhiteWood).Box(new Vector3(-5.53f, y, z), new Vector3(0.1f, 1.45f, 1.15f), 0.02f);
                k.Mat(mWindow).Box(new Vector3(-5.57f, y, z), new Vector3(0.06f, 1.2f, 0.9f), 0f);
                k.Mat(mWhiteWood).Box(new Vector3(-5.6f, y, z), new Vector3(0.06f, 0.06f, 0.9f), 0f);
            }
        k.Mat(mPaint).Box(new Vector3(-5.55f, 1.05f, 0f), new Vector3(0.1f, 2.1f, 1.0f), 0.02f);
        k.Mat(mWood).Box(new Vector3(-6.6f, 0.15f, 0f), new Vector3(2.4f, 0.3f, 8f), 0.03f);
        k.Mat(mRoof).Box(new Vector3(-6.6f, 2.85f, 0f), new Vector3(2.7f, 0.1f, 8.3f), 0.01f, Quaternion.Euler(0f, 0f, 7f));
        k.Mat(mWhiteWood);
        for (int i = 0; i < 4; i++) k.Box(new Vector3(-7.6f, 1.45f, -3.8f + i * 2.53f), new Vector3(0.14f, 2.6f, 0.14f), 0.02f);
        k.Place("House", t);
    }

    static void BuildWindPump(Transform parent)
    {
        Transform t = Empty("Wind pump", parent, new Vector3(-38f, 0f, 15f));
        var k = new MeshKit().Mat(mGalvanised);
        for (int c = 0; c < 4; c++)
        {
            float sx = c < 2 ? -1f : 1f, sz = c % 2 == 0 ? -1f : 1f, nx = c == 0 || c == 1 ? -1f : 1f;
            k.Bar(new Vector3(sx * 1.3f, 0f, sz * 1.3f), new Vector3(sx * 0.18f, 10f, sz * 0.18f), 0.09f);
            for (int s = 0; s < 5; s++)
            {
                float a = 1.3f - s * 0.224f, b = a - 0.224f;
                k.Bar(new Vector3(nx * a, s * 2f, -a), new Vector3(nx * b, s * 2f + 2f, b), 0.04f);
                k.Bar(new Vector3(-a, s * 2f + 1f, nx * a), new Vector3(a, s * 2f + 1f, nx * a), 0.04f);
                k.Bar(new Vector3(nx * a, s * 2f + 1f, -a), new Vector3(nx * a, s * 2f + 1f, a), 0.04f);
            }
        }
        k.Box(new Vector3(0f, 10.2f, 0f), new Vector3(0.4f, 0.4f, 0.9f), 0.05f);
        k.Mat(mBarnRed).Box(new Vector3(0f, 10.3f, -2.1f), new Vector3(0.04f, 0.9f, 1.5f), 0.01f);
        k.Mat(mSteel).Bar(new Vector3(0f, 10.25f, -0.3f), new Vector3(0f, 10.25f, -1.6f), 0.06f);
        k.Place("Tower", t, default, Quaternion.Euler(0f, 125f, 0f));
        var w = new MeshKit().Mat(mSteel);
        for (int i = 0; i < 16; i++)
        {
            w.M = Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, i * 22.5f));
            w.Box(new Vector3(0f, 1.15f, 0f), new Vector3(0.26f, 1.1f, 0.02f), 0.004f, Quaternion.Euler(0f, 30f, 0f));
        }
        w.M = Matrix4x4.identity;
        w.Lathe(Vector3.zero, Vector3.forward, new[] { new Vector2(0.95f, -0.02f), new Vector2(0.99f, 0f), new Vector2(0.95f, 0.02f) }, 32);
        w.Cyl(new Vector3(0f, 0f, -0.3f), new Vector3(0f, 0f, 0.12f), 0.12f);
        GameObject wheel = w.Place("Wind wheel", t, Quaternion.Euler(0f, 125f, 0f) * new Vector3(0f, 10.2f, 0.6f), Quaternion.Euler(0f, 125f, 0f));
        Set(wheel.AddComponent<Spinner>(), "degreesPerSecond", 48f);
    }

    static void BuildSmallThings(Transform parent)
    {
        Transform t = Empty("Yard", parent);
        var k = new MeshKit();

        // Water tank on legs, labelled for what it holds.
        var tank = new Vector3(49.5f, 0f, -8f);
        foreach (float x in new[] { -1.3f, 1.3f })
            foreach (float z in new[] { -1.3f, 1.3f })
                k.Mat(mWood).Box(tank + new Vector3(x, 2.4f, z), new Vector3(0.25f, 4.8f, 0.25f), 0.02f);
        k.Box(tank + Vector3.up * 4.85f, new Vector3(3.7f, 0.2f, 3.7f), 0.02f);
        k.Mat(mOldWood).Cyl(tank + Vector3.up * 4.95f, tank + Vector3.up * 7.7f, 1.75f, 1.6f, 28);
        k.Mat(mRoof).Cyl(tank + Vector3.up * 7.7f, tank + Vector3.up * 8.8f, 1.85f, 0.05f, 28);
        k.Mat(mSteel);
        foreach (float y in new[] { 5.4f, 6.3f, 7.2f }) k.Lathe(tank + Vector3.up * y, Vector3.up, new[] { new Vector2(1.70f, -0.04f), new Vector2(1.745f, 0f), new Vector2(1.70f, 0.04f) }, 28);
        Letter("CACHE", t, tank + new Vector3(-1.80f, 6.75f, 0f), facingWest, 0.5f, chalk);

        // Bales, stacked by the shed.
        void Bale(Vector3 c, Quaternion r)
        {
            Vector3 axis = r * Vector3.forward * 0.6f;
            k.Mat(mStraw).Cyl(c - axis, c + axis, 0.75f, 0.75f, 24);
        }
        for (int i = 0; i < 4; i++) Bale(new Vector3(35.2f + i * 1.52f, 0.75f, 15.6f), Quaternion.identity);
        for (int i = 0; i < 3; i++) Bale(new Vector3(35.96f + i * 1.52f, 2.06f, 15.6f), Quaternion.identity);
        k.Mat(mOldWood).Box(new Vector3(34.0f, 0.75f, 14.9f), new Vector3(0.1f, 1.5f, 0.1f), 0.01f);
        k.Mat(mWhiteWood).Box(new Vector3(33.95f, 1.4f, 14.9f), new Vector3(0.05f, 0.62f, 1.7f), 0.01f);
        Letter("OFF-SITE\nBACKUPS", t, new Vector3(33.92f, 1.4f, 14.9f), facingWest, 0.17f, ink);

        // Field sign at the gateway, read from the lane.
        var sign = new Vector3(24.4f, 0f, -17.6f);
        k.Mat(mOldWood);
        k.Box(sign + new Vector3(-1.1f, 0.95f, 0f), new Vector3(0.12f, 1.9f, 0.12f), 0.01f);
        k.Box(sign + new Vector3(1.1f, 0.95f, 0f), new Vector3(0.12f, 1.9f, 0.12f), 0.01f);
        k.Mat(mWhiteWood).Box(sign + new Vector3(0f, 1.45f, -0.08f), new Vector3(2.7f, 1.15f, 0.06f), 0.02f);
        Letter("FIELD 7", t, sign + new Vector3(0f, 1.72f, -0.12f), Quaternion.identity, 0.27f, ink);
        Letter("payments-monolith\nlast ploughed 2009", t, sign + new Vector3(0f, 1.27f, -0.12f), Quaternion.identity, 0.145f, ink, 6f, false);

        // Poles along the road, strung with network cable.
        Vector3 previous = Vector3.zero;
        for (int i = 0; i < 9; i++)
        {
            float x = -92f + i * 24f, z = FarmLayout.RoadCentre(x) - 4.2f;
            var p = new Vector3(x, FarmLayout.Height(x, z), z);
            k.Mat(mOldWood).Cyl(p, p + Vector3.up * 7.6f, 0.15f, 0.11f, 10);
            k.Box(p + Vector3.up * 7.0f, new Vector3(0.12f, 0.14f, 2.2f), 0.01f);
            k.Mat(mConcrete);
            foreach (float o in new[] { -0.95f, 0f, 0.95f }) k.Cyl(p + new Vector3(0f, 7.07f, o), p + new Vector3(0f, 7.25f, o), 0.05f, 0.04f, 8);
            if (i > 0)
                foreach (float o in new[] { -0.95f, 0f, 0.95f })
                {
                    Vector3 a = previous + new Vector3(0f, 7.25f, o), b = p + new Vector3(0f, 7.25f, o);
                    k.Mat(mDark).Tube(MeshKit.Curve(4, a, (a + b) * 0.5f + Vector3.down * 1.0f, b), 0.02f, 4);
                }
            previous = p;
        }
        k.Place("Yard things", t);
    }

    static void BuildFences()
    {
        Transform t = Empty("Fences", world);
        var k = new MeshKit().Mat(mOldWood);
        var random = new System.Random(4);
        void Run(Vector2 a, Vector2 b)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / 2.6f));
            for (int i = 0; i <= n; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, (float)i / n);
                float lean = ((float)random.NextDouble() - 0.5f) * 5f;
                k.Box(new Vector3(p.x, 0.62f, p.y), new Vector3(0.13f, 1.3f, 0.13f), 0.015f, Quaternion.Euler(lean, random.Next(20), lean * 0.6f));
                if (i == n) break;
                Vector2 q = Vector2.Lerp(a, b, (float)(i + 1) / n);
                foreach (float y in new[] { 0.45f, 0.80f, 1.13f })
                {
                    float s = ((float)random.NextDouble() - 0.5f) * 0.07f;
                    k.Bar(new Vector3(p.x, y + s, p.y), new Vector3(q.x, y - s, q.y), 0.045f, 0.12f, 0.008f);
                }
            }
        }
        void Gate(Vector3 a, Vector3 b)
        {
            k.Mat(mGalvanised);
            for (int i = 0; i < 5; i++) k.Cyl(a + Vector3.up * (0.3f + i * 0.22f), b + Vector3.up * (0.3f + i * 0.22f), 0.025f, 0.025f, 6);
            k.Cyl(a + Vector3.up * 0.25f, a + Vector3.up * 1.25f, 0.035f, 0.035f, 6);
            k.Cyl(b + Vector3.up * 0.25f, b + Vector3.up * 1.25f, 0.035f, 0.035f, 6);
            k.Bar(a + Vector3.up * 0.3f, b + Vector3.up * 1.18f, 0.03f);
            k.Mat(mOldWood);
        }
        const float w = -33f, e = 46f, n = 20f, s = -41f, r = FarmLayout.RoadZ;
        Run(new Vector2(w, r + 3f), new Vector2(w, n));
        Run(new Vector2(w, n), new Vector2(e, n));
        Run(new Vector2(e, n), new Vector2(e, r + 3f));
        Run(new Vector2(e, r - 3f), new Vector2(e, s));
        Run(new Vector2(e, s), new Vector2(w, s));
        Run(new Vector2(w, s), new Vector2(w, r - 3f));
        Gate(new Vector3(w, 0f, r - 3f), new Vector3(w, 0f, r + 3f));
        Gate(new Vector3(e, 0f, r - 3f), new Vector3(e, 0f, r + 3f));
        k.Place("Post and rail", t);
        Solid("West", t, new Vector3(w - 0.4f, 1f, -10f), new Vector3(1f, 3f, 64f));
        Solid("East", t, new Vector3(e + 0.4f, 1f, -10f), new Vector3(1f, 3f, 64f));
        Solid("North", t, new Vector3(6f, 1f, n + 0.4f), new Vector3(84f, 3f, 1f));
        Solid("South", t, new Vector3(6f, 1f, s - 0.4f), new Vector3(84f, 3f, 1f));
    }

    // ------------------------------------------------------------------ trees

    /// <summary>A trunk with a few boughs and a crown made of many small leaf cards, shaded as if it were round.</summary>
    static Mesh TreeMesh(string name, int seed, float height, float spread, int leaves, Color light, Color dark)
    {
        var random = new System.Random(seed);
        float R(float a, float b) => a + (b - a) * (float)random.NextDouble();
        var k = new MeshKit().Mat(mTree);
        k.FixedUv = Vector2.zero;
        k.Tint = new Color(0.17f, 0.12f, 0.08f, 0f);
        float trunk = height * 0.36f;
        k.Tube(MeshKit.Curve(3, new Vector3(0f, -0.4f, 0f), new Vector3(R(-0.1f, 0.1f), trunk * 0.6f, R(-0.1f, 0.1f)), new Vector3(R(-0.3f, 0.3f), trunk * 1.5f, R(-0.3f, 0.3f))), height * 0.026f, 7);

        int blobs = 9;
        var centres = new Vector3[blobs];
        var radii = new float[blobs];
        for (int i = 0; i < blobs; i++)
        {
            float a = i * 2.4f + R(0f, 0.7f), out_ = i == 0 ? 0f : R(0.35f, 0.72f) * spread;
            float y = Mathf.Lerp(0.42f, 0.86f, i == 0 ? 1f : R(0f, 1f)) * height;
            centres[i] = new Vector3(Mathf.Cos(a) * out_, y, Mathf.Sin(a) * out_);
            radii[i] = R(0.42f, 0.62f) * spread;
            k.Tint = new Color(0.17f, 0.12f, 0.08f, 0f);
            k.Tube(new[] { new Vector3(0f, trunk * R(0.7f, 1.2f), 0f), centres[i] }, height * 0.010f, 5);
        }
        Vector3 middle = new Vector3(0f, height * 0.58f, 0f);
        for (int i = 0; i < leaves; i++)
        {
            int b = random.Next(blobs);
            Vector3 d = new Vector3(R(-1f, 1f), R(-1f, 1f), R(-1f, 1f)).normalized;
            Vector3 p = centres[b] + Vector3.Scale(d, new Vector3(1f, 0.78f, 1f)) * radii[b] * R(0.72f, 1.04f);
            Vector3 n = ((p - middle).normalized * 0.7f + d * 0.6f + Vector3.up * 0.25f).normalized;
            float s = R(0.16f, 0.34f) * Mathf.Lerp(0.8f, 1.2f, spread / 3f);
            Quaternion q = Quaternion.LookRotation(d + new Vector3(R(-0.8f, 0.8f), R(-0.8f, 0.8f), R(-0.8f, 0.8f)), Vector3.up) * Quaternion.Euler(0f, 0f, R(0f, 360f));
            // Darker low down and inside, lighter on top.
            float up = Mathf.InverseLerp(height * 0.3f, height, p.y) * 0.7f + d.y * 0.2f + R(-0.1f, 0.25f);
            Color c = Color.Lerp(dark, light, up);
            c.a = 0.8f;
            k.Tint = c;
            k.Quad(p + q * new Vector3(-s, 0f, 0f), p + q * new Vector3(0f, -s * 0.55f, 0f), p + q * new Vector3(s, 0f, 0f), p + q * new Vector3(0f, s * 0.55f, 0f), n);
        }
        return k.Build(name);
    }

    static void BuildTrees()
    {
        Transform t = Empty("Trees", world);
        Mesh[] kinds =
        {
            TreeMesh("Tree oak", 1, 8.5f, 3.4f, 1500, new Color(0.42f, 0.44f, 0.13f), new Color(0.12f, 0.17f, 0.05f)),
            TreeMesh("Tree ash", 2, 10f, 2.8f, 1400, new Color(0.36f, 0.43f, 0.15f), new Color(0.10f, 0.17f, 0.06f)),
            TreeMesh("Tree autumn", 3, 7.5f, 2.9f, 1300, new Color(0.62f, 0.42f, 0.12f), new Color(0.24f, 0.17f, 0.05f)),
            TreeMesh("Bush", 4, 2.6f, 1.7f, 600, new Color(0.38f, 0.42f, 0.14f), new Color(0.13f, 0.18f, 0.06f)),
        };
        var random = new System.Random(9);
        float R(float a, float b) => a + (b - a) * (float)random.NextDouble();
        void Tree(float x, float z, int kind, float size)
        {
            if (FarmLayout.Track(x, z) > 0f) return;
            GameObject go = MeshKit.Place(kinds[kind].name, kinds[kind], new[] { mTree }, t, new Vector3(x, FarmLayout.Height(x, z) - 0.1f, z), Quaternion.Euler(0f, R(0f, 360f), 0f));
            go.transform.localScale = new Vector3(size * R(0.9f, 1.1f), size, size * R(0.9f, 1.1f));
        }
        // Hedgerow along the west side and behind the wheat, a few by the house, clumps on the hills.
        for (float z = -30f; z < 46f; z += R(4f, 8f)) Tree(R(-44f, -37f), z, random.Next(3), R(0.8f, 1.25f));
        for (float x = -36f; x < 75f; x += R(4.5f, 9f)) Tree(x, R(47f, 52f), random.Next(3), R(0.8f, 1.3f));
        for (float x = -36f; x < 75f; x += R(6f, 13f)) Tree(x, R(-69f, -64f), random.Next(3), R(0.8f, 1.2f));
        for (float z = -34f; z < 40f; z += R(3f, 7f)) Tree(R(-36.5f, -35f), z, 3, R(0.6f, 1.1f));
        Tree(52f, -28f, 0, 1.1f);
        Tree(55f, -10f, 1, 1.0f);
        Tree(70f, -8f, 0, 1.2f);
        Tree(68f, 22f, 2, 1.1f);
        Tree(50f, 24f, 1, 1.0f);
        Tree(-29.5f, 17.5f, 2, 0.9f);
        Tree(22.5f, 18.2f, 3, 0.8f);
        Tree(44f, 17.8f, 3, 0.9f);
        for (int clump = 0; clump < 34; clump++)
        {
            float a = R(0f, Mathf.PI * 2f), d = R(95f, 300f);
            float cx = 10f + Mathf.Cos(a) * d, cz = -10f + Mathf.Sin(a) * d;
            int n = random.Next(3, 8);
            for (int i = 0; i < n; i++) Tree(cx + R(-13f, 13f), cz + R(-9f, 9f), random.Next(3), R(0.9f, 1.6f));
        }
    }
}
