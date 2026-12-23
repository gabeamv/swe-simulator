using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Draws the few textures the farm needs and saves them as PNG assets.</summary>
public static class TextureKit
{
    const string Folder = "Assets/Generated/Textures/";

    public static Texture2D Save(string name, int w, int h, Func<int, int, Color> pixel, Action<TextureImporter> setup)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var c = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) c[y * w + x] = pixel(x, y);
        t.SetPixels(c);
        string path = Folder + name + ".png";
        File.WriteAllBytes(path, t.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.maxTextureSize = 2048;
        setup(importer);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// <summary>Tiling normal map from a height function given in 0 to 1 texture space.</summary>
    public static Texture2D Normal(string name, int size, float strength, Func<float, float, float> height)
    {
        return Save(name, size, size, (x, y) =>
        {
            float e = 1f / size, u = (float)x / size, v = (float)y / size;
            float dx = (height(u + e, v) - height(u - e, v)) * strength, dy = (height(u, v + e) - height(u, v - e)) * strength;
            Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
            return new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
        }, i => { i.textureType = TextureImporterType.NormalMap; i.anisoLevel = 8; });
    }

    /// <summary>Tiling smooth noise.</summary>
    public static float Noise(float u, float v, int cells, int seed)
    {
        u = Mathf.Repeat(u, 1f) * cells;
        v = Mathf.Repeat(v, 1f) * cells;
        int x = (int)u, y = (int)v;
        float fx = u - x, fy = v - y;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        float H(int a, int b)
        {
            a %= cells; b %= cells;
            int n = a * 374761393 + b * 668265263 + seed * 982451653;
            n = (n ^ (n >> 13)) * 1274126177;
            return ((n ^ (n >> 16)) & 0xffff) / 65535f;
        }
        return Mathf.Lerp(Mathf.Lerp(H(x, y), H(x + 1, y), fx), Mathf.Lerp(H(x, y + 1), H(x + 1, y + 1), fx), fy);
    }

    public static float PlankHeight(float u, float v)
    {
        float p = Mathf.Repeat(u * 5f, 1f);
        float gap = Mathf.Min(p, 1f - p) < 0.035f ? 0f : 1f;
        return gap * 0.8f + Noise(u * 6f, v * 0.4f, 16, 3) * 0.12f + Noise(u, v, 32, 9) * 0.05f;
    }

    public static Color PlankColor(float u, float v)
    {
        float board = Mathf.Floor(Mathf.Repeat(u, 1f) * 5f);
        float tone = 0.78f + 0.16f * Mathf.Repeat(board * 0.618f + 0.2f, 1f);
        float grain = Noise(u * 8f, v * 0.5f, 16, 5) * 0.16f + Noise(u, v, 8, 2) * 0.10f;
        float p = Mathf.Repeat(u * 5f, 1f);
        float gap = Mathf.Min(p, 1f - p) < 0.03f ? 0.4f : 1f;
        float g = (tone + grain - 0.1f) * gap;
        return new Color(g, g, g, 1f);
    }

    public static Sprite Rounded(string name, int size, float radius, int border)
    {
        Texture2D t = Save(name, size, size, (x, y) =>
        {
            float dx = Mathf.Max(Mathf.Abs(x + 0.5f - size * 0.5f) - (size * 0.5f - radius), 0f), dy = Mathf.Max(Mathf.Abs(y + 0.5f - size * 0.5f) - (size * 0.5f - radius), 0f);
            float d = Mathf.Sqrt(dx * dx + dy * dy) - radius;
            return new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
        }, i => SpriteSetup(i, border));
        return AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GetAssetPath(t));
    }

    public static Sprite Arrow()
    {
        Texture2D t = Save("Map arrow", 64, 64, (x, y) =>
        {
            float u = Mathf.Abs(x - 31.5f), v = y;
            float edge = (60f - v) * 0.42f;                 // sides
            float notch = 8f + (24f - u) * 0.45f;           // cut-out at the back
            float inside = Mathf.Min(edge - u, v - notch);
            return new Color(1f, 1f, 1f, Mathf.Clamp01(inside + 0.5f));
        }, i => SpriteSetup(i, 0));
        return AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GetAssetPath(t));
    }

    static void SpriteSetup(TextureImporter i, int border)
    {
        i.textureType = TextureImporterType.Sprite;
        i.spriteImportMode = SpriteImportMode.Single;
        i.spriteBorder = Vector4.one * border;
        i.mipmapEnabled = false;
        i.alphaIsTransparency = true;
        i.textureCompression = TextureImporterCompression.Uncompressed;
        i.wrapMode = TextureWrapMode.Clamp;
    }
}
