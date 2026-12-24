using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Paints every texture in the scene with maths and saves it as a PNG.</summary>
public static class TextureFactory
{
    public const string Folder = "Assets/Generated/Textures/";

    public static float Fbm(float x, float y, int octaves = 4)
    {
        float sum = 0, size = 0.5f, total = 0;
        for (int i = 0; i < octaves; i++) { sum += Mathf.PerlinNoise(x + i * 17.3f, y + i * 9.1f) * size; total += size; x *= 2.03f; y *= 2.03f; size *= 0.5f; }
        return sum / total;
    }

    static float Hash(int a, int b) { unchecked { uint h = (uint)(a * 374761393 + b * 668265263); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xFFFF) / 65535f; } }

    public static Texture2D Paint(string name, int w, int h, Func<float, float, Color> color, Action<TextureImporter> setup = null)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = color((x + 0.5f) / w, (y + 0.5f) / h);
        tex.SetPixels(px);
        return Save(name, tex, setup);
    }

    static Texture2D Save(string name, Texture2D tex, Action<TextureImporter> setup)
    {
        string path = Folder + name + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.anisoLevel = 8;
        importer.maxTextureSize = 4096;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        setup?.Invoke(importer);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// <summary>Turns a height function into a normal map, so flat surfaces catch the light.</summary>
    public static Texture2D Bumps(string name, int size, float strength, Func<float, float, float> height)
    {
        float e = 1f / size;
        return Paint(name, size, size, (u, v) =>
        {
            float dx = height(Mathf.Repeat(u + e, 1), v) - height(Mathf.Repeat(u - e, 1), v), dy = height(u, Mathf.Repeat(v + e, 1)) - height(u, Mathf.Repeat(v - e, 1));
            Vector3 n = new Vector3(-dx * strength, -dy * strength, 1).normalized;
            return new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f);
        }, i => i.textureType = TextureImporterType.NormalMap);
    }

    // ---------- wood ----------

    static float Grain(float along, float across, int seed)
    {
        float warp = Fbm(along * 1.2f + seed * 3.7f, across * 5f + seed, 3) * 1.1f;
        float rings = Mathf.Abs(Mathf.Sin((across * 9f + warp * 5f) * Mathf.PI));
        float fine = Fbm(along * 6f + seed, across * 190f, 2);
        return Mathf.Clamp01(rings * 0.35f + fine * 0.65f);
    }

    const int PlankRows = 8;
    static void Plank(float u, float v, out int row, out int board, out float edge, out float along)
    {
        row = Mathf.FloorToInt(v * PlankRows);
        along = Mathf.Repeat(u * 2f + Hash(row, 3), 2f);
        board = Mathf.FloorToInt(along);
        float across = v * PlankRows - row, end = along - board;
        edge = Mathf.Min(Mathf.Min(across, 1 - across) / PlankRows, Mathf.Min(end, 1 - end) / 2f);
    }

    public static Texture2D Floor() => Paint("Floor", 1024, 1024, (u, v) =>
    {
        Plank(u, v, out int row, out int board, out float edge, out float along);
        float g = Grain(u * 2, v, row * 7 + board * 13);
        Color c = Color.Lerp(new Color(0.40f, 0.255f, 0.15f), new Color(0.66f, 0.46f, 0.29f), g);
        c *= 0.86f + 0.26f * Hash(row, board + 11);
        return Opaque(c * Mathf.Lerp(0.35f, 1, Mathf.Clamp01(edge / 0.0028f)));
    });

    public static Texture2D FloorBumps() => Bumps("FloorBumps", 1024, 5f, (u, v) =>
    {
        Plank(u, v, out int row, out int board, out float edge, out _);
        return Mathf.Clamp01(edge / 0.004f) * 0.35f + Grain(u * 2, v, row * 7 + board * 13) * 0.05f;
    });

    public static Texture2D Wood(string name, Color dark, Color light, int seed) =>
        Paint(name, 1024, 512, (u, v) => Opaque(Color.Lerp(dark, light, Grain(u * 1.5f, v * 0.8f, seed))), i => i.wrapMode = TextureWrapMode.Mirror);

    public static Color Opaque(Color c) { c.a = 1; return c; }

    // ---------- soft things ----------

    static float Weave(float u, float v, float threads)
    {
        float a = Mathf.Abs(Mathf.Sin(u * threads * Mathf.PI)), b = Mathf.Abs(Mathf.Sin(v * threads * Mathf.PI));
        bool over = (Mathf.FloorToInt(u * threads) + Mathf.FloorToInt(v * threads)) % 2 == 0;
        return over ? a : b;
    }

    public static Texture2D Fabric() => Paint("Fabric", 512, 512, (u, v) =>
    {
        float w = 0.72f + 0.22f * Weave(u, v, 64) + 0.1f * (Fbm(u * 8, v * 8) - 0.5f);
        return new Color(w, w, w);
    });
    public static Texture2D FabricBumps() => Bumps("FabricBumps", 512, 1.6f, (u, v) => Weave(u, v, 64));

    public static Texture2D Plaster() => Paint("Plaster", 512, 512, (u, v) => { float g = 0.93f + 0.07f * Fbm(u * 6, v * 6, 5); return new Color(g, g, g); });
    public static Texture2D PlasterBumps() => Bumps("PlasterBumps", 512, 1.1f, (u, v) => Fbm(u * 26, v * 26, 4));

    public static Texture2D Rug() => Paint("Rug", 1024, 720, (u, v) =>
    {
        Color cream = new Color(0.80f, 0.72f, 0.58f), rust = new Color(0.62f, 0.25f, 0.16f), navy = new Color(0.13f, 0.19f, 0.27f), gold = new Color(0.78f, 0.52f, 0.22f);
        float x = Mathf.Abs(u - 0.5f) * 2, y = Mathf.Abs(v - 0.5f) * 2;
        float edge = Mathf.Min((1 - x) * 1.42f, 1 - y);
        Color c;
        if (edge < 0.045f) c = navy;
        else if (edge < 0.07f) c = gold;
        else if (edge < 0.2f) c = Mathf.Repeat((x > y ? v * 22 : u * 31), 1) < 0.5f == edge < 0.135f ? rust : cream;
        else if (edge < 0.225f) c = navy;
        else
        {
            float d = Mathf.Repeat(u * 7, 1) - 0.5f, e = Mathf.Repeat(v * 5, 1) - 0.5f, diamond = Mathf.Abs(d) + Mathf.Abs(e);
            c = diamond < 0.12f ? gold : diamond < 0.26f ? navy : diamond < 0.34f ? cream : diamond > 0.9f ? gold : rust;
        }
        return Opaque(c * (0.78f + 0.3f * Weave(u, v, 180) * 0.6f + 0.18f * Fbm(u * 5, v * 5)));
    });

    // ---------- outside ----------

    public static Texture2D Sky() => Paint("Sky", 4096, 2048, (u, v) =>
    {
        float up = (v - 0.5f) * 2;
        Color c = Color.Lerp(new Color(1f, 0.86f, 0.68f), new Color(0.50f, 0.69f, 0.88f), Mathf.Pow(Mathf.Clamp01(up * 2.2f), 0.55f));
        c = Color.Lerp(c, new Color(0.24f, 0.46f, 0.74f), Mathf.Clamp01(up * 1.1f));
        if (up > 0.02f)
        {
            // Two samples blended so the picture joins up behind you.
            float x = u * 9, y = 0.9f / (up + 0.25f), k = Mathf.Clamp01((u - 0.85f) / 0.15f);
            float cloud = Mathf.Lerp(Fbm(x, y * 2.4f, 5), Fbm(x - 9, y * 2.4f, 5), k);
            float a = Mathf.SmoothStep(0, 1, (cloud - 0.50f) / 0.2f) * Mathf.Clamp01(up * 8) * 0.85f;
            c = Color.Lerp(c, new Color(1f, 0.95f, 0.88f), a);
        }
        // Soft blue hills along the horizon.
        float hills = 0.015f + 0.04f * Mathf.PerlinNoise(Mathf.PingPong(u * 2, 1) * 7, 4.2f) + 0.012f * Mathf.PerlinNoise(Mathf.PingPong(u * 2, 1) * 40, 1);
        Color hill = Color.Lerp(new Color(0.52f, 0.60f, 0.40f), new Color(0.70f, 0.74f, 0.66f), Mathf.Clamp01(up / hills));
        c = Color.Lerp(hill, c, Mathf.Clamp01((up - hills) / 0.003f + 0.5f));
        return Opaque(c);
    }, i => { i.wrapMode = TextureWrapMode.Repeat; i.mipmapEnabled = false; });

    public static Texture2D Lawn() => Paint("Lawn", 1024, 1024, (u, v) =>
    {
        bool stripe = Mathf.FloorToInt((u * 30 - 15 + 100) / 1.1f) % 2 == 0;
        Color c = stripe ? new Color(0.36f, 0.52f, 0.17f) : new Color(0.25f, 0.41f, 0.12f);
        return Opaque(c * (0.75f + 0.5f * Fbm(u * 90, v * 90, 3)));
    });

    public static Texture2D Greens(string name, Color dark, Color light) =>
        Paint(name, 64, 4, (u, v) => Opaque(Color.Lerp(dark, light, u)), i => { i.wrapMode = TextureWrapMode.Clamp; i.mipmapEnabled = false; i.textureCompression = TextureImporterCompression.Uncompressed; });

    // ---------- pictures for the walls ----------

    public static Texture2D Picture(int kind) => Paint("Picture" + kind, 512, 640, (u, v) =>
    {
        if (u < 0.09f || u > 0.91f || v < 0.075f || v > 0.925f) return new Color(0.93f, 0.90f, 0.84f);
        float n = 0.93f + 0.1f * Fbm(u * 14, v * 14);
        if (kind == 0)       // sun over hills
        {
            Color c = Color.Lerp(new Color(0.94f, 0.72f, 0.46f), new Color(0.93f, 0.86f, 0.72f), v);
            if (new Vector2((u - 0.62f), (v - 0.66f) * 1.25f).magnitude < 0.13f) c = new Color(0.82f, 0.33f, 0.18f);
            for (int i = 0; i < 4; i++) if (v < 0.52f - i * 0.1f + 0.1f * Mathf.Sin(u * (4 + i) + i * 2.1f)) c = Color.Lerp(new Color(0.55f, 0.62f, 0.52f), new Color(0.12f, 0.25f, 0.24f), i / 3f);
            return Opaque(c * n);
        }
        if (kind == 1)       // stacked shapes
        {
            Color c = new Color(0.88f, 0.82f, 0.71f);
            if (new Vector2(u - 0.42f, (v - 0.62f) * 1.25f).magnitude < 0.2f) c = new Color(0.17f, 0.34f, 0.37f);
            if (new Vector2(u - 0.62f, (v - 0.42f) * 1.25f).magnitude < 0.17f && v < 0.42f) c = new Color(0.80f, 0.44f, 0.24f);
            if (Mathf.Abs(u - 0.5f) < 0.28f && Mathf.Abs(v - 0.235f) < 0.018f) c = new Color(0.2f, 0.17f, 0.15f);
            return Opaque(c * n);
        }
        Color b = new Color(0.20f, 0.32f, 0.29f);  // a fern
        float stem = 0.5f + 0.05f * Mathf.Sin(v * 3);
        float reach = 0.30f * Mathf.Sin(Mathf.Clamp01((v - 0.12f) / 0.76f) * Mathf.PI * 0.95f + 0.1f);
        float d = Mathf.Abs(u - stem), wave = Mathf.Repeat((v - d * 0.75f) * 15f, 1f);
        if (d < 0.006f && v > 0.12f && v < 0.88f || d < reach && wave < 0.55f * (1 - d / Mathf.Max(reach, 0.01f)) + 0.12f && v > 0.14f) b = new Color(0.86f, 0.84f, 0.68f);
        return Opaque(b * n);
    });

    // ---------- interface shapes ----------

    static void AsSprite(TextureImporter i, float border)
    {
        i.textureType = TextureImporterType.Sprite;
        i.spriteImportMode = SpriteImportMode.Single;
        i.spriteBorder = Vector4.one * border;
        i.alphaIsTransparency = true;
        i.mipmapEnabled = true;
        i.textureCompression = TextureImporterCompression.Uncompressed;
        i.wrapMode = TextureWrapMode.Clamp;
    }

    static Sprite SpriteFrom(string name, int size, float border, Func<float, float, float> alpha)
    {
        Paint(name, size, size, (u, v) => new Color(1, 1, 1, Mathf.Clamp01(alpha(u, v))), i => AsSprite(i, border));
        return AssetDatabase.LoadAssetAtPath<Sprite>(Folder + name + ".png");
    }

    public static Sprite RoundedPanel() => SpriteFrom("Panel", 64, 20, (u, v) =>
    {
        Vector2 q = new Vector2(Mathf.Abs(u - 0.5f), Mathf.Abs(v - 0.5f)) * 64 - Vector2.one * (32 - 17);
        return 16.5f - Vector2.Max(q, Vector2.zero).magnitude;
    });
    public static Sprite Square() => SpriteFrom("Square", 8, 0, (u, v) => 1f);
    public static Sprite Circle() => SpriteFrom("Circle", 64, 0, (u, v) => 31f - new Vector2(u - 0.5f, v - 0.5f).magnitude * 64);
    public static Sprite Star() => SpriteFrom("Star", 128, 0, (u, v) =>
    {
        float x = u - 0.5f, y = v - 0.47f, a = Mathf.Repeat(Mathf.Atan2(x, y), Mathf.PI * 0.4f) - Mathf.PI * 0.2f;
        a = Mathf.PI * 0.2f - Mathf.Abs(a);
        Vector2 p = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * new Vector2(x, y).magnitude, tip = new Vector2(0, 0.49f), dip = new Vector2(Mathf.Sin(Mathf.PI * 0.2f), Mathf.Cos(Mathf.PI * 0.2f)) * 0.23f;
        Vector2 e = dip - tip, normal = new Vector2(-e.y, e.x).normalized;
        return Vector2.Dot(p - tip, normal) * Mathf.Sign(Vector2.Dot(-tip, normal)) * 128 + 0.5f;
    });
    public static Texture2D Squiggle() => Paint("Squiggle", 64, 32, (u, v) =>
        new Color(1, 1, 1, Mathf.Clamp01(5.5f - Mathf.Abs(v - 0.5f - 0.28f * Mathf.Sin(u * Mathf.PI * 2)) * 32 * 0.72f)),
        i => { i.wrapMode = TextureWrapMode.Repeat; i.alphaIsTransparency = true; i.textureCompression = TextureImporterCompression.Uncompressed; });
    public static Texture2D SoftDot() => Paint("SoftDot", 64, 64, (u, v) =>
        new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - new Vector2(u - 0.5f, v - 0.5f).magnitude * 2), 2)), i => i.alphaIsTransparency = true);
}
