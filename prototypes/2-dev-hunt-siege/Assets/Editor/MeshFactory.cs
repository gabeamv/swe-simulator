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

    static void AddLeaf(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t, Vector3 c, Vector3 dir, Vector3 side, float size, Vector3 normal, float shade, float wide = 0.28f)
    {
        int q = v.Count;
        v.Add(c - dir * size * 0.5f); v.Add(c - side * size * wide); v.Add(c + dir * size * 0.5f); v.Add(c + side * size * wide);
        for (int i = 0; i < 4; i++) { n.Add(normal); uv.Add(new Vector2(shade * 0.98f + 0.01f, 0.5f)); }
        t.AddRange(new[] { q, q + 1, q + 2, q, q + 2, q + 3 });
    }

    /// <summary>A plain box whose texture is laid out in world metres, so planks line up between wall pieces.</summary>
    public static Mesh Slab(Vector3 size, Vector3 centre)
    {
        string key = $"slab {size.x:0.###} {size.y:0.###} {size.z:0.###} at {centre.x:0.###} {centre.y:0.###} {centre.z:0.###}";
        if (cache.TryGetValue(key, out Mesh m)) return m;
        Vector3 h = size / 2;
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        for (int axis = 0; axis < 3; axis++)
            for (int side = -1; side <= 1; side += 2)
            {
                int a = (axis + 1) % 3, b = (axis + 2) % 3, q = v.Count;
                for (int i = 0; i < 4; i++)
                {
                    Vector3 p = Vector3.zero;
                    p[axis] = side * h[axis]; p[a] = i < 2 ? -h[a] : h[a]; p[b] = i % 2 == 0 ? -h[b] : h[b];
                    Vector3 w = p + centre, normal = Vector3.zero;
                    normal[axis] = side;
                    v.Add(p); n.Add(normal);
                    uv.Add(axis == 0 ? new Vector2(w.z, w.y) : axis == 1 ? new Vector2(w.x, w.z) : new Vector2(w.x, w.y));
                }
                if (side > 0) t.AddRange(new[] { q, q + 2, q + 3, q, q + 3, q + 1 });
                else t.AddRange(new[] { q, q + 3, q + 2, q, q + 1, q + 3 });
            }
        return Store(key, v, n, uv, t);
    }

    /// <summary>The triangle of wall under a pitched roof, facing both ways along x.</summary>
    public static Mesh Gable(float width, float height)
    {
        string key = $"gable {width} {height}";
        if (cache.TryGetValue(key, out Mesh m)) return m;
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>();
        for (int side = -1; side <= 1; side += 2)
            foreach (Vector3 p in new[] { new Vector3(0, 0, -width / 2), new Vector3(0, height, 0), new Vector3(0, 0, width / 2) })
            { v.Add(p + Vector3.right * side * 0.05f); n.Add(Vector3.right * side); uv.Add(new Vector2(p.z, p.y)); }
        return Store(key, v, n, uv, new List<int> { 0, 2, 1, 3, 4, 5 });
    }

    /// <summary>A tall fir: rings of drooping branches with a bare lower trunk (the trunk is a separate mesh).</summary>
    public static Mesh Fir(string key, float height, float radius, int seed)
    {
        key = "fir " + key;
        if (cache.TryGetValue(key, out Mesh m)) return m;
        var rng = new System.Random(seed);
        float R() => (float)rng.NextDouble();
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        const int rings = 15;
        for (int ring = 0; ring < rings; ring++)
        {
            float k = ring / (float)(rings - 1), y = Mathf.Lerp(height * 0.2f, height * 0.99f, k), reach = radius * Mathf.Pow(1 - k, 0.8f) + 0.18f;
            int branches = Mathf.RoundToInt(Mathf.Lerp(11, 5, k));
            for (int b = 0; b < branches; b++)
            {
                float a = (b + R() * 0.7f) * Mathf.PI * 2 / branches + ring * 1.3f, len = reach * (0.65f + 0.5f * R());
                Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), side = new Vector3(-dir.z, 0, dir.x), from = Vector3.up * (y + R() * 0.3f);
                Vector3 tip = from + dir * len + Vector3.down * len * (0.35f + 0.2f * R());
                // Each branch is a fan of thin needles bunches along a spine.
                const int bunches = 13;
                for (int c = 0; c < bunches; c++)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float f = (c + 0.6f) / bunches;
                        Vector3 p = Vector3.Lerp(from, tip, f);
                        Vector3 needle = (dir * 0.8f + side * s * 0.8f + Vector3.down * 0.45f).normalized;
                        AddLeaf(v, n, uv, t, p + needle * len * 0.16f, needle, Vector3.Cross(needle, Vector3.up).normalized, len * 0.32f * (1.15f - f * 0.5f), (dir + Vector3.up * 0.6f).normalized, R() * 0.8f, 0.075f);
                    }
            }
        }
        return Store(key, v, n, uv, t);
    }
}
