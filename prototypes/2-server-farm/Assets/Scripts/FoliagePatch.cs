using System.Collections.Generic;
using UnityEngine;

public enum FoliageKind { Grass, Weeds, Wheat }

/// <summary>
/// Grows a rectangle of grass, weeds or wheat as a single mesh when the scene loads (also in the editor).
/// It is generated rather than saved, because hundreds of thousands of blades would make a huge file.
/// </summary>
[ExecuteAlways, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class FoliagePatch : MonoBehaviour
{
    public FoliageKind kind = FoliageKind.Grass;
    public Rect area = new Rect(0f, 0f, 10f, 10f);
    public float plantsPerSquareMetre = 8f;
    public Vector2 heightRange = new Vector2(0.15f, 0.4f);
    public Color colorA = new Color(0.36f, 0.42f, 0.14f);
    public Color colorB = new Color(0.20f, 0.29f, 0.09f);
    public int seed = 1;

    readonly List<Vector3> verts = new List<Vector3>();
    readonly List<Vector3> normals = new List<Vector3>();
    readonly List<Color32> colors = new List<Color32>();
    readonly List<Vector2> roots = new List<Vector2>();
    readonly List<int> tris = new List<int>();
    System.Random random;
    Mesh mesh;

    static readonly Color[] cableColors =
    {
        new Color(0.05f, 0.05f, 0.06f), new Color(0.05f, 0.05f, 0.06f), new Color(0.45f, 0.44f, 0.40f),
        new Color(0.10f, 0.20f, 0.42f), new Color(0.55f, 0.24f, 0.05f),
    };

    void OnEnable()
    {
        Build();
    }

    void OnDisable()
    {
        DestroyImmediate(mesh);
    }

    float Range(float a, float b) => a + (b - a) * (float)random.NextDouble();

    void Build()
    {
        random = new System.Random(seed);
        int count = Mathf.RoundToInt(area.width * area.height * plantsPerSquareMetre);
        for (int i = 0; i < count; i++)
        {
            float x = Range(area.xMin, area.xMax), z = Range(area.yMin, area.yMax);
            if (kind != FoliageKind.Weeds)
            {
                if (FarmLayout.Track(x, z) > Range(0.1f, 0.5f)) continue;
                Rect f = FarmLayout.Field;
                if (x > f.xMin - 0.1f && x < f.xMax + 0.1f && z > f.yMin - 0.1f && z < f.yMax + 0.1f) continue;
            }
            float clump = Mathf.PerlinNoise(x * 0.35f + 3f, z * 0.35f + 8f);
            var root = new Vector3(x, FarmLayout.Height(x, z), z);
            float height = Mathf.Lerp(heightRange.x, heightRange.y, clump * 0.7f + Range(0f, 0.3f));
            Color color = Color.Lerp(colorB, colorA, Mathf.Clamp01(clump + Range(-0.25f, 0.25f)));

            if (kind == FoliageKind.Grass) Tuft(root, height, color, 4, 0.030f, 0.55f);
            else if (kind == FoliageKind.Wheat) Wheat(root, height, color);
            else Weed(root, height, color);
        }

        mesh = new Mesh { name = kind + " patch", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, hideFlags = HideFlags.HideAndDontSave };
        mesh.SetVertices(verts);
        mesh.SetNormals(normals);
        mesh.SetColors(colors);
        mesh.SetUVs(0, roots);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;
        verts.Clear(); normals.Clear(); colors.Clear(); roots.Clear(); tris.Clear();
    }

    void Vertex(Vector3 p, Vector3 n, Color c, float sway, Vector3 root)
    {
        c.a = sway;
        verts.Add(p);
        normals.Add(n);
        colors.Add(c);
        roots.Add(new Vector2(root.x, root.z));
    }

    /// <summary>A tapering blade made of two segments that leans over.</summary>
    void Blade(Vector3 root, Vector3 offset, Vector3 lean, float height, float width, Color color)
    {
        Vector3 side = Vector3.Cross(Vector3.up, lean.sqrMagnitude < 1e-4f ? Vector3.forward : lean.normalized) * width;
        Vector3 n = (Vector3.up * 1.6f + new Vector3(Range(-1f, 1f), 0f, Range(-1f, 1f)) * 0.5f).normalized;
        Vector3 foot = root + offset;
        Vector3 mid = foot + Vector3.up * height * 0.55f + lean * height * 0.25f;
        Vector3 tip = foot + Vector3.up * height * 0.92f + lean * height * 0.75f;
        int i = verts.Count;
        Vertex(foot - side, n, color * 0.6f, 0f, root);
        Vertex(foot + side, n, color * 0.6f, 0f, root);
        Vertex(mid - side * 0.8f, n, color * 0.85f, 0.45f, root);
        Vertex(mid + side * 0.8f, n, color * 0.85f, 0.45f, root);
        Vertex(tip, n, color * 1.05f, 1f, root);
        tris.Add(i); tris.Add(i + 2); tris.Add(i + 1);
        tris.Add(i + 1); tris.Add(i + 2); tris.Add(i + 3);
        tris.Add(i + 2); tris.Add(i + 4); tris.Add(i + 3);
    }

    void Tuft(Vector3 root, float height, Color color, int blades, float width, float leanAmount)
    {
        for (int b = 0; b < blades; b++)
        {
            float a = Range(0f, Mathf.PI * 2f);
            var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            Blade(root, dir * Range(0.01f, 0.09f), dir * Range(0.15f, leanAmount), height * Range(0.7f, 1.1f), width, color * Range(0.85f, 1.15f));
        }
    }

    void Wheat(Vector3 root, float height, Color color)
    {
        for (int b = 0; b < 3; b++)
        {
            float a = Range(0f, Mathf.PI * 2f);
            var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            float h = height * Range(0.85f, 1.1f);
            Vector3 lean = dir * Range(0.08f, 0.25f), offset = dir * Range(0.02f, 0.14f);
            Blade(root, offset, lean, h, 0.012f, color);
            Diamond(root + offset + Vector3.up * h * 0.93f + lean * h * 0.72f, 0.035f, 0.11f, color * 1.25f, root);   // the ear
        }
    }

    void Weed(Vector3 root, float height, Color color)
    {
        double roll = random.NextDouble();
        if (roll < 0.82)
        {
            Tuft(root, height, color, 6, 0.045f, 0.9f);
        }
        else if (roll < 0.90)
        {
            // Thistle: tall stem, broad leaves, purple head.
            float h = height * 1.35f;
            Blade(root, Vector3.zero, new Vector3(Range(-0.1f, 0.1f), 0f, Range(-0.1f, 0.1f)), h, 0.03f, color * 0.9f);
            Tuft(root, h * 0.6f, color * 0.8f, 5, 0.08f, 1.1f);
            Diamond(root + Vector3.up * h * 0.95f, 0.06f, 0.10f, new Color(0.52f, 0.22f, 0.50f), root);
        }
        else
        {
            Cable(root, height);
        }
    }

    void Diamond(Vector3 c, float r, float h, Color color, Vector3 root)
    {
        for (int k = 0; k < 2; k++)
        {
            Vector3 side = k == 0 ? new Vector3(r, 0f, 0f) : new Vector3(0f, 0f, r);
            int i = verts.Count;
            Vertex(c - Vector3.up * h, Vector3.up, color * 0.8f, 0.9f, root);
            Vertex(c + side, Vector3.up, color, 0.95f, root);
            Vertex(c + Vector3.up * h, Vector3.up, color * 1.1f, 1f, root);
            Vertex(c - side, Vector3.up, color, 0.95f, root);
            tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
            tris.Add(i); tris.Add(i + 2); tris.Add(i + 3);
        }
    }

    /// <summary>Old network cable, looped up through the weeds. This is legacy code after all.</summary>
    void Cable(Vector3 root, float height)
    {
        Color color = cableColors[random.Next(cableColors.Length)];
        float a = Range(0f, Mathf.PI * 2f), length = Range(0.6f, 1.3f), twist = Range(-1.6f, 1.6f);
        const int steps = 9;
        const float r = 0.017f;
        int first = verts.Count;
        for (int s = 0; s <= steps; s++)
        {
            float t = (float)s / steps;
            float ang = a + twist * t * 2f;
            var p = root + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * length * (t - 0.5f)
                  + Vector3.up * (Mathf.Sin(t * Mathf.PI * 2.5f + a) * 0.35f + 0.55f) * height * Mathf.Sin(t * Mathf.PI) * 0.9f;
            for (int k = 0; k < 3; k++)
            {
                float q = k * Mathf.PI * 2f / 3f;
                Vector3 n = new Vector3(Mathf.Cos(q) * Mathf.Sin(ang), Mathf.Sin(q), -Mathf.Cos(q) * Mathf.Cos(ang));
                Vertex(p + n * r, n, color, 0.2f, root);
            }
        }
        for (int s = 0; s < steps; s++)
            for (int k = 0; k < 3; k++)
            {
                int i0 = first + s * 3 + k, i1 = first + s * 3 + (k + 1) % 3;
                tris.Add(i0); tris.Add(i0 + 3); tris.Add(i1);
                tris.Add(i1); tris.Add(i0 + 3); tris.Add(i1 + 3);
            }
    }
}
