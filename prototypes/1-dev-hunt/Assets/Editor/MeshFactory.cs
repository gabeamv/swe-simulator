using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>Makes the 3D shapes for the scene and stores them all in one asset file.</summary>
public static class MeshFactory
{
    static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();
    static string file;

    public static void Begin(string assetPath) { cache.Clear(); file = assetPath; }

    static Mesh Store(string key, List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t)
    {
        var mesh = new Mesh { name = key };
        if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        if (cache.Count == 0) AssetDatabase.CreateAsset(mesh, file); else AssetDatabase.AddObjectToAsset(mesh, file);
        cache[key] = mesh;
        return mesh;
    }

    /// <summary>A box with rounded edges. Texture coordinates are in metres, running along the longer side.</summary>
    public static Mesh Box(Vector3 size, float bevel)
    {
        string key = $"box {size.x:0.####} {size.y:0.####} {size.z:0.####} {bevel:0.####}";
        if (cache.TryGetValue(key, out Mesh m)) return m;
        Vector3 h = size / 2;
        bevel = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.98f);
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        for (int axis = 0; axis < 3; axis++)
            for (int side = -1; side <= 1; side += 2)
            {
                int a = (axis + 1) % 3, b = (axis + 2) % 3;
                float[] ga = Steps(h[a], bevel), gb = Steps(h[b], bevel);
                int first = v.Count;
                foreach (float ca in ga)
                    foreach (float cb in gb)
                    {
                        Vector3 p = Vector3.zero;
                        p[axis] = side * h[axis]; p[a] = ca; p[b] = cb;
                        Vector3 inner = new Vector3(Mathf.Clamp(p.x, -h.x + bevel, h.x - bevel), Mathf.Clamp(p.y, -h.y + bevel, h.y - bevel), Mathf.Clamp(p.z, -h.z + bevel, h.z - bevel));
                        Vector3 normal = (p - inner).normalized;
                        v.Add(inner + normal * bevel); n.Add(normal);
                        uv.Add(size[a] >= size[b] ? new Vector2(ca, cb) : new Vector2(cb, ca));
                    }
                int w = gb.Length;
                for (int i = 0; i < ga.Length - 1; i++)
                    for (int j = 0; j < w - 1; j++)
                    {
                        int q = first + i * w + j;
                        if (side > 0) t.AddRange(new[] { q, q + w, q + w + 1, q, q + w + 1, q + 1 });
                        else t.AddRange(new[] { q, q + w + 1, q + w, q, q + 1, q + w + 1 });
                    }
            }
        return Store(key, v, n, uv, t);
    }

    static float[] Steps(float h, float b) => new[] { -h, -h + b * 0.45f, -h + b, h - b, h - b * 0.45f, h };

    /// <summary>A shape spun on a potter's wheel. Points are (radius, height) from bottom to top along the outside.</summary>
    public static Mesh Lathe(string key, int segments, params Vector2[] p)
    {
        key = "lathe " + key;
        if (cache.TryGetValue(key, out Mesh m)) return m;
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        var normals = new Vector2[p.Length - 1];
        for (int i = 0; i < normals.Length; i++) { Vector2 d = p[i + 1] - p[i]; normals[i] = new Vector2(d.y, -d.x).normalized; }
        float along = 0;
        for (int i = 0; i < normals.Length; i++)
        {
            // Neighbouring faces share a smooth normal unless the corner is sharp.
            Vector2 n0 = i > 0 && Vector2.Angle(normals[i - 1], normals[i]) < 50 ? (normals[i - 1] + normals[i]).normalized : normals[i];
            Vector2 n1 = i < normals.Length - 1 && Vector2.Angle(normals[i + 1], normals[i]) < 50 ? (normals[i + 1] + normals[i]).normalized : normals[i];
            int first = v.Count;
            float length = (p[i + 1] - p[i]).magnitude;
            for (int s = 0; s <= segments; s++)
            {
                float angle = s * Mathf.PI * 2 / segments, c = Mathf.Cos(angle), z = Mathf.Sin(angle);
                v.Add(new Vector3(c * p[i].x, p[i].y, z * p[i].x)); v.Add(new Vector3(c * p[i + 1].x, p[i + 1].y, z * p[i + 1].x));
                n.Add(new Vector3(c * n0.x, n0.y, z * n0.x)); n.Add(new Vector3(c * n1.x, n1.y, z * n1.x));
                float u = s / (float)segments * 2 * Mathf.PI * Mathf.Max(p[i].x, p[i + 1].x);
                uv.Add(new Vector2(u, along)); uv.Add(new Vector2(u, along + length));
            }
            along += length;
            for (int s = 0; s < segments; s++)
            {
                int q = first + s * 2;
                t.AddRange(new[] { q, q + 1, q + 3, q, q + 3, q + 2 });
            }
        }
        return Store(key, v, n, uv, t);
    }

    public static Mesh Cylinder(float r, float h, int seg = 24, float bevel = 0.003f)
    {
        bevel = Mathf.Min(bevel, Mathf.Min(r, h / 2) * 0.9f);
        return Lathe($"cyl {r:0.####} {h:0.####} {seg} {bevel:0.####}", seg, new Vector2(0, 0), new Vector2(r - bevel, 0), new Vector2(r, bevel), new Vector2(r, h - bevel), new Vector2(r - bevel, h), new Vector2(0, h));
    }

    /// <summary>A round pipe that follows a line of points.</summary>
    public static Mesh Tube(string key, float radius, int sides, params Vector3[] path)
    {
        key = "tube " + key;
        if (cache.TryGetValue(key, out Mesh m)) return m;
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        Vector3 up = Mathf.Abs((path[1] - path[0]).normalized.y) > 0.9f ? Vector3.right : Vector3.up;
        for (int i = 0; i < path.Length; i++)
        {
            Vector3 dir = (path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
            Vector3 right = Vector3.Cross(up, dir).normalized; up = Vector3.Cross(dir, right).normalized;
            for (int s = 0; s <= sides; s++)
            {
                float a = s * Mathf.PI * 2 / sides;
                Vector3 o = right * Mathf.Cos(a) + up * Mathf.Sin(a);
                v.Add(path[i] + o * radius); n.Add(o); uv.Add(new Vector2(s / (float)sides, i * 0.1f));
            }
        }
        int w = sides + 1;
        for (int i = 0; i < path.Length - 1; i++)
            for (int s = 0; s < sides; s++) { int q = i * w + s; t.AddRange(new[] { q, q + 1, q + w + 1, q, q + w + 1, q + w }); }
        return Store(key, v, n, uv, t);
    }

    /// <summary>A wavy hanging cloth, seen from both sides.</summary>
    public static Mesh Curtain(string key, float width, float height, int folds)
    {
        key = "curtain " + key;
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        int cols = folds * 10, rows = 8;
        for (int r = 0; r <= rows; r++)
            for (int c = 0; c <= cols; c++)
            {
                float x = c / (float)cols, y = r / (float)rows, a = x * folds * Mathf.PI * 2;
                float depth = Mathf.Lerp(0.045f, 0.028f, y) * (0.8f + 0.2f * Mathf.Sin(c * 0.37f));
                float flare = 1f + (1 - y) * 0.12f;
                v.Add(new Vector3((x - 0.5f) * width * flare, y * height, Mathf.Sin(a) * depth));
                float slope = Mathf.Cos(a) * depth * folds * Mathf.PI * 2 / width;
                n.Add(new Vector3(slope, 0, -1).normalized);
                uv.Add(new Vector2(x * width * 2, y * height));
            }
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++) { int q = r * (cols + 1) + c, w = cols + 1; t.AddRange(new[] { q, q + w, q + w + 1, q, q + w + 1, q + 1 }); }
        return Store(key, v, n, uv, t);
    }

    public static Mesh Plane(float w, float d, float tile = 1f)
    {
        string key = $"plane {w} {d} {tile}";
        if (cache.TryGetValue(key, out Mesh m)) return m;
        return Store(key,
            new List<Vector3> { new Vector3(-w / 2, 0, -d / 2), new Vector3(-w / 2, 0, d / 2), new Vector3(w / 2, 0, d / 2), new Vector3(w / 2, 0, -d / 2) },
            new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.up },
            new List<Vector2> { new Vector2(0, 0), new Vector2(0, d * tile), new Vector2(w * tile, d * tile), new Vector2(w * tile, 0) },
            new List<int> { 0, 1, 2, 0, 2, 3 });
    }

    /// <summary>A picture-shaped sheet facing -z with the whole texture on it.</summary>
    public static Mesh Sheet(float w, float h)
    {
        string key = $"sheet {w} {h}";
        if (cache.TryGetValue(key, out Mesh m)) return m;
        return Store(key,
            new List<Vector3> { new Vector3(-w / 2, -h / 2), new Vector3(-w / 2, h / 2), new Vector3(w / 2, h / 2), new Vector3(w / 2, -h / 2) },
            new List<Vector3> { Vector3.back, Vector3.back, Vector3.back, Vector3.back },
            new List<Vector2> { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) },
            new List<int> { 0, 1, 2, 0, 2, 3 });
    }

    /// <summary>Thousands of small leaves over a few balls: bushes, hedges, tree crowns. uv.x picks a green from a colour strip.</summary>
    public static Mesh Leaves(string key, Vector4[] balls, int count, float leaf, int seed, Vector3 squash)
    {
        key = "leaves " + key;
        var rng = new System.Random(seed);
        float R() => (float)rng.NextDouble();
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        float area = 0;
        foreach (Vector4 b in balls) area += b.w * b.w;
        foreach (Vector4 b in balls)
        {
            int mine = Mathf.CeilToInt(count * b.w * b.w / area);
            for (int i = 0; i < mine; i++)
            {
                float z = R() * 2 - 1, a = R() * Mathf.PI * 2, r = Mathf.Sqrt(1 - z * z);
                Vector3 outDir = new Vector3(r * Mathf.Cos(a), z, r * Mathf.Sin(a));
                float depth = 0.78f + 0.3f * R();
                Vector3 c = (Vector3)b + Vector3.Scale(outDir * b.w * depth, squash);
                Vector3 dir = (outDir * 0.6f + new Vector3(R() - 0.5f, R() - 0.65f, R() - 0.5f) * 1.5f).normalized;
                Vector3 side = Vector3.Cross(dir, new Vector3(R() - 0.5f, R() - 0.5f, R() - 0.5f)).normalized;
                AddLeaf(v, n, uv, t, c, dir, side, leaf * (0.7f + 0.6f * R()), (outDir + Vector3.up * 0.25f).normalized, Mathf.Clamp01((depth - 0.78f) / 0.3f * 0.6f + R() * 0.4f));
            }
        }
        return Store(key, v, n, uv, t);
    }

    static void AddLeaf(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t, Vector3 c, Vector3 dir, Vector3 side, float size, Vector3 normal, float shade)
    {
        int q = v.Count;
        v.Add(c - dir * size * 0.5f); v.Add(c - side * size * 0.28f); v.Add(c + dir * size * 0.5f); v.Add(c + side * size * 0.28f);
        for (int i = 0; i < 4; i++) { n.Add(normal); uv.Add(new Vector2(shade * 0.98f + 0.01f, 0.5f)); }
        t.AddRange(new[] { q, q + 1, q + 2, q, q + 2, q + 3 });
    }

    /// <summary>Grass blades over a rectangle.</summary>
    public static Mesh Grass(string key, float w, float d, int count, float height, int seed)
    {
        var rng = new System.Random(seed);
        float R() => (float)rng.NextDouble();
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        for (int i = 0; i < count; i++)
        {
            float z = R(); z = z * z;                                     // more blades close to the window
            Vector3 p = new Vector3((R() - 0.5f) * w, 0, z * d);
            float a = R() * Mathf.PI, h = height * (0.6f + 0.8f * R()), wide = 0.006f + 0.010f * z;
            Vector3 s = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * wide;
            int q = v.Count;
            v.Add(p - s); v.Add(p + new Vector3((R() - 0.5f) * h * 0.7f, h, (R() - 0.5f) * h * 0.7f)); v.Add(p + s);
            bool stripe = Mathf.FloorToInt((p.x + 100) / 1.1f) % 2 == 0;  // mower stripes
            float shade = (stripe ? 0.62f : 0.30f) + 0.3f * R();
            for (int k = 0; k < 3; k++) { n.Add(new Vector3(0, 1, -0.2f).normalized); uv.Add(new Vector2(shade, 0.5f)); }
            t.AddRange(new[] { q, q + 1, q + 2 });
        }
        return Store("grass " + key, v, n, uv, t);
    }

    /// <summary>House plant leaves: long curved blades that arch out from the middle.</summary>
    public static Mesh Plant(string key, int leaves, float length, float width, float lift, int seed)
    {
        key = "plant " + key;
        if (cache.TryGetValue(key, out Mesh m)) return m;
        var rng = new System.Random(seed);
        float R() => (float)rng.NextDouble();
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        const int cuts = 9;
        for (int i = 0; i < leaves; i++)
        {
            float a = i * 2.4f + R() * 0.5f, len = length * (0.65f + 0.45f * R()), up = lift * (0.55f + 0.75f * R()), shade = 0.2f + 0.7f * R();
            Vector3 outDir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), side = new Vector3(-outDir.z, 0, outDir.x);
            int first = v.Count;
            for (int c = 0; c <= cuts; c++)
            {
                float k = c / (float)cuts;
                float w = width * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Lerp(0.04f, 1f, k), 1.35f))), 0.8f) + 0.0015f;
                Vector3 mid = outDir * (len * k * Mathf.Lerp(0.5f, 1f, k)) + Vector3.up * (len * (up * k * 1.9f - k * k * k * 1.1f * up));
                Vector3 fold = Vector3.up * w * 0.25f;
                Vector3 slope = (Vector3.up + outDir * (k - 0.35f) * 1.2f).normalized;
                v.Add(mid - side * w + fold); v.Add(mid); v.Add(mid + side * w + fold);
                n.Add((slope + side * 0.35f).normalized); n.Add(slope); n.Add((slope - side * 0.35f).normalized);
                uv.Add(new Vector2(shade, 0.5f)); uv.Add(new Vector2(Mathf.Clamp01(shade + 0.12f), 0.5f)); uv.Add(new Vector2(shade, 0.5f));
            }
            for (int c = 0; c < cuts; c++)
                for (int s = 0; s < 2; s++) { int q = first + c * 3 + s; t.AddRange(new[] { q, q + 3, q + 4, q, q + 4, q + 1 }); }
        }
        return Store(key, v, n, uv, t);
    }
}
