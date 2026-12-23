using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Small modelling kit: add boxes, cylinders, tubes and lathed shapes, each in the current material,
/// then turn the lot into one mesh asset with a sub-mesh per material.
/// </summary>
public class MeshKit
{
    readonly List<Vector3> verts = new List<Vector3>();
    readonly List<Vector3> normals = new List<Vector3>();
    readonly List<Vector2> uvs = new List<Vector2>();
    readonly List<Color> colors = new List<Color>();
    readonly List<Material> materials = new List<Material>();
    readonly List<List<int>> tris = new List<List<int>>();
    int current;

    public Matrix4x4 M = Matrix4x4.identity;
    /// <summary>Vertex colour, used only by the foliage and rack shaders.</summary>
    public Color Tint = Color.white;
    /// <summary>When set, replaces the UVs (the rack shader stores data there).</summary>
    public Vector2? FixedUv;

    public MeshKit Mat(Material m)
    {
        current = materials.IndexOf(m);
        if (current < 0)
        {
            current = materials.Count;
            materials.Add(m);
            tris.Add(new List<int>());
        }
        return this;
    }

    int V(Vector3 p, Vector3 n)
    {
        Vector3 wn = M.MultiplyVector(n).normalized, wp = M.MultiplyPoint3x4(p);
        verts.Add(wp);
        normals.Add(wn);
        colors.Add(Tint);
        // Box projection in metres, so textures keep one scale everywhere.
        Vector3 a = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
        Vector2 uv = a.x > a.y && a.x > a.z ? new Vector2(p.z, p.y) : a.y > a.z ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y);
        uvs.Add(FixedUv ?? uv);
        return verts.Count - 1;
    }

    /// <summary>Adds a triangle and turns it round if it faces away from its normals.</summary>
    void T(int a, int b, int c)
    {
        Vector3 face = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);
        if (Vector3.Dot(face, normals[a] + normals[b] + normals[c]) < 0f) (b, c) = (c, b);
        var t = tris[current];
        t.Add(a); t.Add(b); t.Add(c);
    }

    void Q(int a, int b, int c, int d)
    {
        T(a, b, c);
        T(a, c, d);
    }

    /// <summary>A box with softened edges.</summary>
    public MeshKit Box(Vector3 centre, Vector3 size, float bevel = 0.02f, Quaternion? rotation = null)
    {
        Matrix4x4 keep = M;
        M *= Matrix4x4.TRS(centre, rotation ?? Quaternion.identity, Vector3.one);
        Vector3 h = size * 0.5f;
        float b = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.8f);
        var id = new int[8, 3];
        for (int i = 0; i < 8; i++)
        {
            var s = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
            for (int axis = 0; axis < 3; axis++)
            {
                Vector3 p = Vector3.Scale(s, h - Vector3.one * b);
                p[axis] = s[axis] * h[axis];
                Vector3 n = Vector3.zero;
                n[axis] = s[axis];
                id[i, axis] = V(p, n);
            }
        }
        int[,] faces = { { 0, 2, 6, 4 }, { 1, 3, 7, 5 }, { 0, 1, 5, 4 }, { 2, 3, 7, 6 }, { 0, 1, 3, 2 }, { 4, 5, 7, 6 } };
        for (int f = 0; f < 6; f++)
        {
            int axis = f / 2;
            Q(id[faces[f, 0], axis], id[faces[f, 1], axis], id[faces[f, 2], axis], id[faces[f, 3], axis]);
        }
        if (b > 0.0005f)
        {
            for (int axis = 0; axis < 3; axis++)
                for (int i = 0; i < 8; i++)
                {
                    int j = i | (1 << axis);
                    if (j == i) continue;
                    int u = (axis + 1) % 3, v = (axis + 2) % 3;
                    Q(id[i, u], id[j, u], id[j, v], id[i, v]);
                }
            for (int i = 0; i < 8; i++) T(id[i, 0], id[i, 1], id[i, 2]);
        }
        M = keep;
        return this;
    }

    /// <summary>A square bar between two points.</summary>
    public MeshKit Bar(Vector3 a, Vector3 b, float thickness, float depth = 0f, float bevel = 0.012f)
    {
        Vector3 d = b - a;
        Vector3 up = Mathf.Abs(d.normalized.y) > 0.95f ? Vector3.forward : Vector3.up;
        return Box((a + b) * 0.5f, new Vector3(thickness, depth <= 0f ? thickness : depth, d.magnitude), bevel, Quaternion.LookRotation(d, up));
    }

    /// <summary>Cylinder or cone between two points.</summary>
    public MeshKit Cyl(Vector3 a, Vector3 b, float ra, float rb = -1f, int sides = 14, bool caps = true)
    {
        if (rb < 0f) rb = ra;
        Vector3 axis = (b - a).normalized;
        Vector3 x = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized, y = Vector3.Cross(axis, x);
        float slope = (ra - rb) / Mathf.Max(0.0001f, (b - a).magnitude);
        int first = verts.Count;
        for (int i = 0; i <= sides; i++)
        {
            float t = i * Mathf.PI * 2f / sides;
            Vector3 r = x * Mathf.Cos(t) + y * Mathf.Sin(t);
            V(a + r * ra, r + axis * slope);
            V(b + r * rb, r + axis * slope);
            if (FixedUv == null)
            {
                float around = (float)i / sides * Mathf.PI * 2f * Mathf.Max(ra, rb);
                uvs[uvs.Count - 2] = new Vector2(around, 0f);
                uvs[uvs.Count - 1] = new Vector2(around, (b - a).magnitude);
            }
        }
        for (int i = 0; i < sides; i++) Q(first + i * 2, first + i * 2 + 1, first + i * 2 + 3, first + i * 2 + 2);
        if (caps)
        {
            Disc(a, -axis, ra, sides);
            Disc(b, axis, rb, sides);
        }
        return this;
    }

    public MeshKit Disc(Vector3 c, Vector3 n, float r, int sides = 20, float inner = 0f)
    {
        if (r < 0.001f) return this;
        n.Normalize();
        Vector3 x = Vector3.Cross(n, Mathf.Abs(n.y) > 0.9f ? Vector3.right : Vector3.up).normalized, y = Vector3.Cross(n, x);
        int first = verts.Count;
        for (int i = 0; i <= sides; i++)
        {
            float t = i * Mathf.PI * 2f / sides;
            Vector3 d = x * Mathf.Cos(t) + y * Mathf.Sin(t);
            V(c + d * inner, n);
            V(c + d * r, n);
        }
        for (int i = 0; i < sides; i++) Q(first + i * 2, first + i * 2 + 1, first + i * 2 + 3, first + i * 2 + 2);
        return this;
    }

    /// <summary>Spins a profile of (radius, position along axis) points round an axis.</summary>
    public MeshKit Lathe(Vector3 centre, Vector3 axis, Vector2[] profile, int sides = 24)
    {
        axis.Normalize();
        Vector3 x = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized, y = Vector3.Cross(axis, x);
        for (int s = 0; s < profile.Length - 1; s++)
        {
            Vector2 p = profile[s], q = profile[s + 1];
            Vector2 d = (q - p).normalized;
            int first = verts.Count;
            for (int i = 0; i <= sides; i++)
            {
                float t = i * Mathf.PI * 2f / sides;
                Vector3 r = x * Mathf.Cos(t) + y * Mathf.Sin(t);
                Vector3 n = r * d.y - axis * d.x;
                V(centre + r * p.x + axis * p.y, n);
                V(centre + r * q.x + axis * q.y, n);
            }
            for (int i = 0; i < sides; i++) Q(first + i * 2, first + i * 2 + 1, first + i * 2 + 3, first + i * 2 + 2);
        }
        return this;
    }

    public MeshKit Tube(Vector3[] path, float radius, int sides = 8)
    {
        Vector3 x = Vector3.zero;
        int first = verts.Count;
        for (int k = 0; k < path.Length; k++)
        {
            Vector3 dir = (path[Mathf.Min(k + 1, path.Length - 1)] - path[Mathf.Max(k - 1, 0)]).normalized;
            if (k == 0) x = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up);
            x = Vector3.ProjectOnPlane(x, dir).normalized;
            Vector3 y = Vector3.Cross(dir, x);
            for (int i = 0; i <= sides; i++)
            {
                float t = i * Mathf.PI * 2f / sides;
                Vector3 r = x * Mathf.Cos(t) + y * Mathf.Sin(t);
                V(path[k] + r * radius, r);
            }
        }
        for (int k = 0; k < path.Length - 1; k++)
            for (int i = 0; i < sides; i++)
            {
                int a = first + k * (sides + 1) + i;
                Q(a, a + 1, a + sides + 2, a + sides + 1);
            }
        return this;
    }

    /// <summary>Smooths a few control points into a curve for Tube().</summary>
    public static Vector3[] Curve(int steps, params Vector3[] p)
    {
        var o = new List<Vector3>();
        for (int s = 0; s < p.Length - 1; s++)
        {
            Vector3 a = p[Mathf.Max(0, s - 1)], b = p[s], c = p[s + 1], d = p[Mathf.Min(p.Length - 1, s + 2)];
            for (int i = 0; i < steps; i++)
            {
                float t = (float)i / steps;
                o.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t));
            }
        }
        o.Add(p[p.Length - 1]);
        return o.ToArray();
    }

    /// <summary>Extrudes a convex outline given in (z, y) from x0 to x1.</summary>
    public MeshKit Extrude(Vector2[] outline, float x0, float x1)
    {
        Vector2 mid = Vector2.zero;
        foreach (var p in outline) mid += p / outline.Length;
        foreach (float x in new[] { x0, x1 })
        {
            Vector3 n = new Vector3(x == Mathf.Min(x0, x1) ? -1 : 1, 0, 0);
            int first = verts.Count;
            foreach (var p in outline) V(new Vector3(x, p.y, p.x), n);
            for (int i = 1; i < outline.Length - 1; i++) T(first, first + i, first + i + 1);
        }
        for (int i = 0; i < outline.Length; i++)
        {
            Vector2 p = outline[i], q = outline[(i + 1) % outline.Length], d = q - p;
            var n = new Vector3(0, -d.x, d.y).normalized;
            Vector2 outward = (p + q) * 0.5f - mid;
            if (n.y * outward.y + n.z * outward.x < 0f) n = -n;
            Q(V(new Vector3(x0, p.y, p.x), n), V(new Vector3(x1, p.y, p.x), n), V(new Vector3(x1, q.y, q.x), n), V(new Vector3(x0, q.y, q.x), n));
        }
        return this;
    }

    /// <summary>The same for an outline in (x, y), extruded along z.</summary>
    public MeshKit Extrude2(Vector2[] outline, float z0, float z1)
    {
        Matrix4x4 keep = M;
        M *= Matrix4x4.Rotate(Quaternion.Euler(0f, 90f, 0f));      // local z becomes world x, local x becomes world -z
        Extrude(outline, -z1, -z0);
        M = keep;
        return this;
    }

    public MeshKit Ellipsoid(Vector3 c, Vector3 r, int rings = 8, int sides = 14)
    {
        int first = verts.Count;
        for (int k = 0; k <= rings; k++)
        {
            float a = Mathf.PI * k / rings;
            for (int i = 0; i <= sides; i++)
            {
                float t = i * Mathf.PI * 2f / sides;
                var n = new Vector3(Mathf.Sin(a) * Mathf.Cos(t), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(t));
                V(c + Vector3.Scale(n, r), new Vector3(n.x / r.x, n.y / r.y, n.z / r.z).normalized);
            }
        }
        for (int k = 0; k < rings; k++)
            for (int i = 0; i < sides; i++)
            {
                int a = first + k * (sides + 1) + i;
                Q(a, a + 1, a + sides + 2, a + sides + 1);
            }
        return this;
    }

    /// <summary>One flat quad with a chosen shading normal.</summary>
    public MeshKit Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
    {
        Q(V(a, n), V(b, n), V(c, n), V(d, n));
        return this;
    }

    public Mesh Build(string name)
    {
        var m = new Mesh { name = name };
        if (verts.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.SetVertices(verts);
        m.SetNormals(normals);
        m.SetUVs(0, uvs);
        m.SetColors(colors);
        m.subMeshCount = tris.Count;
        for (int i = 0; i < tris.Count; i++) m.SetTriangles(tris[i], i);
        m.RecalculateBounds();
        m.RecalculateTangents();
        MeshUtility.SetMeshCompression(m, ModelImporterMeshCompression.Off);
        AssetDatabase.CreateAsset(m, "Assets/Generated/Meshes/" + name + ".asset");
        return m;
    }

    /// <summary>Saves the mesh and puts it in the scene.</summary>
    public GameObject Place(string name, Transform parent, Vector3 localPosition = default, Quaternion? localRotation = null)
    {
        Mesh m = Build(name);
        return Place(name, m, materials.ToArray(), parent, localPosition, localRotation);
    }

    public Material[] Materials => materials.ToArray();

    public static GameObject Place(string name, Mesh mesh, Material[] materials, Transform parent, Vector3 localPosition = default, Quaternion? localRotation = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = localRotation ?? Quaternion.identity;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = materials;
        return go;
    }
}
