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
        Color c = Color.Lerp(new Color(0.33f, 0.27f, 0.215f), new Color(0.58f, 0.49f, 0.40f), g);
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

    // ---------- outside ----------

    /// <summary>A night sky: nearly black, with the moon behind thin cloud. The horizon matches the fog colour.</summary>
    public static Texture2D NightSky(Color fog, Vector2 moon) => Paint("NightSky", 2048, 1024, (u, v) =>
    {
        float up = (v - 0.5f) * 2;
        Color c = Color.Lerp(fog, new Color(0.030f, 0.040f, 0.062f), Mathf.Clamp01(up * 1.6f));
        float wrap = Mathf.Clamp01((u - 0.85f) / 0.15f), y = 0.9f / (Mathf.Max(up, 0) + 0.25f);
        float cloud = Mathf.Lerp(Fbm(u * 8, y * 2.2f, 5), Fbm(u * 8 - 8, y * 2.2f, 5), wrap);
        float d = new Vector2((u - moon.x) * 2 * Mathf.Cos(up * 1.2f), (v - moon.y)).magnitude;
        float veil = Mathf.SmoothStep(1, 0.25f, (cloud - 0.42f) / 0.25f);
        c += new Color(0.34f, 0.42f, 0.52f) * (Mathf.Exp(-d * 13) * (0.35f + 0.65f * veil) * 0.8f);
        c += new Color(0.05f, 0.06f, 0.075f) * (1 - veil) * Mathf.Clamp01(up * 3) * 0.6f;
        if (d < 0.0125f) c = Color.Lerp(c, new Color(0.95f, 0.97f, 1f), 0.45f + 0.55f * veil);
        return Opaque(c);
    }, i => { i.wrapMode = TextureWrapMode.Repeat; i.mipmapEnabled = false; });

    public static Texture2D ForestFloor() => Paint("ForestFloor", 1024, 1024, (u, v) =>
    {
        float big = Fbm(u * 5, v * 5, 4), fine = Fbm(u * 70, v * 70, 3);
        Color c = Color.Lerp(new Color(0.15f, 0.13f, 0.10f), new Color(0.22f, 0.25f, 0.15f), Mathf.Clamp01((big - 0.35f) * 3));
        return Opaque(c * (0.55f + 0.95f * fine));
    }, i => i.wrapMode = TextureWrapMode.Mirror);
    public static Texture2D ForestBumps() => Bumps("ForestBumps", 512, 3f, (u, v) => Fbm(u * 40, v * 40, 4));

    public static Texture2D Tiles() => Paint("Tiles", 512, 512, (u, v) =>
    {
        float x = Mathf.Repeat(u * 4, 1), y = Mathf.Repeat(v * 4, 1), gap = Mathf.Min(Mathf.Min(x, 1 - x), Mathf.Min(y, 1 - y));
        bool dark = (Mathf.FloorToInt(u * 4) + Mathf.FloorToInt(v * 4)) % 2 == 0;
        Color c = dark ? new Color(0.30f, 0.34f, 0.33f) : new Color(0.66f, 0.64f, 0.57f);
        return Opaque(c * (gap < 0.02f ? 0.45f : 0.8f + 0.25f * Fbm(u * 18, v * 18, 3)));
    });

    public static Texture2D Concrete() => Paint("Concrete", 1024, 1024, (u, v) =>
    {
        float stain = Fbm(u * 4 + 3, v * 4, 5), grit = Fbm(u * 60, v * 60, 3);
        float g = 0.52f + 0.35f * stain + 0.18f * (grit - 0.5f);
        return new Color(g, g * 0.985f, g * 0.95f);
    }, i => i.wrapMode = TextureWrapMode.Mirror);
    public static Texture2D RidgeBumps() => Bumps("RidgeBumps", 256, 6f, (u, v) => 0.25f + 0.25f * Mathf.Sin(v * Mathf.PI * 2 * 8));

    public static Texture2D Greens(string name, Color dark, Color light) =>
        Paint(name, 64, 4, (u, v) => Opaque(Color.Lerp(dark, light, u)), i => { i.wrapMode = TextureWrapMode.Clamp; i.mipmapEnabled = false; i.textureCompression = TextureImporterCompression.Uncompressed; });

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
    public static Texture2D SoftDot() => Paint("SoftDot", 64, 64, (u, v) =>
        new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - new Vector2(u - 0.5f, v - 0.5f).magnitude * 2), 2)), i => i.alphaIsTransparency = true);
}
