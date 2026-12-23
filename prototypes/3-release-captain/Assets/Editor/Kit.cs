using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace ReleaseCaptain.EditorTools
{
    /// <summary>
    /// Building blocks for the scene builder: bevelled boxes, turned (lathe) shapes, tubes, text and materials.
    /// Every mesh and texture is saved under Assets/Generated so the scene can be opened and edited normally.
    /// </summary>
    public static class Kit
    {
        public const string Folder = "Assets/Generated";
        const string MeshFile = Folder + "/Meshes.asset";

        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static Object meshRoot;

        public static void Begin()
        {
            meshes.Clear();
            AssetDatabase.DeleteAsset(Folder);
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            meshRoot = new Mesh { name = "Meshes" };
            AssetDatabase.CreateAsset(meshRoot, MeshFile);
        }

        public static Mesh Save(string key, Mesh m)
        {
            m.name = key;
            m.RecalculateBounds();
            AssetDatabase.AddObjectToAsset(m, MeshFile);
            meshes[key] = m;
            return m;
        }

        // --------------------------------------------------------------- objects

        public static GameObject Node(Transform parent, string name, Vector3 pos = default, Vector3 euler = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            return go;
        }

        public static GameObject Shape(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Vector3 euler = default, bool shadows = true)
        {
            var go = Node(parent, name, pos, euler);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        public static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, float bevel, Material mat, Vector3 euler = default)
            => Shape(parent, name, BoxMesh(size, bevel), mat, pos, euler);

        /// <summary>A round part whose axis points toward the viewer (local -Z), base at the given position.</summary>
        public static GameObject Round(Transform parent, string name, Vector3 pos, Material mat, Vector3 euler, params Vector2[] profile)
            => Shape(parent, name, LatheMesh(profile, 40), mat, pos, euler);

        /// <summary>A plain cylinder with softened rims, along local -Z.</summary>
        public static GameObject Peg(Transform parent, string name, Vector3 pos, float radius, float height, Material mat, Vector3 euler = default)
        {
            float b = Mathf.Min(radius, height) * 0.18f;
            return Round(parent, name, pos, mat, euler, new Vector2(radius, 0), new Vector2(radius, height - b),
                new Vector2(radius - b * 0.3f, height - b * 0.3f), new Vector2(radius - b, height), new Vector2(0, height));
        }

        public static TextMeshPro Text(Transform parent, string text, Vector3 pos, float emHeight, Color color,
            float width = 0.3f, TextAlignmentOptions align = TextAlignmentOptions.Center, float height = 0.1f, FontStyles style = FontStyles.Normal, Vector3 euler = default)
        {
            var go = new GameObject("Text " + (text.Length > 18 ? text.Substring(0, 18) : text).Replace('\n', ' '));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshPro>();
            t.rectTransform.sizeDelta = new Vector2(width, height);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            t.text = text; t.fontSize = emHeight * 10f; t.color = color; t.alignment = align; t.fontStyle = style;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return t;
        }

        // ---------------------------------------------------------------- meshes

        public static Mesh BoxMesh(Vector3 size, float bevel)
        {
            bevel = Mathf.Min(bevel, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.5f);
            string key = $"Box {size.x:0.####}x{size.y:0.####}x{size.z:0.####} r{bevel:0.####}";
            if (meshes.TryGetValue(key, out var cached)) return cached;

            const int seg = 3;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            Vector3 h = size * 0.5f;
            float[] Lattice(float half)
            {
                var a = new float[(seg + 1) * 2];
                for (int i = 0; i <= seg; i++) { a[i] = -half + bevel * i / seg; a[a.Length - 1 - i] = half - bevel * i / seg; }
                return a;
            }
            for (int face = 0; face < 6; face++)
            {
                int axis = face / 2, u = (axis + 1) % 3, w = (axis + 2) % 3;
                float sign = face % 2 == 0 ? 1 : -1;
                var lu = Lattice(h[u]); var lw = Lattice(h[w]);
                int start = v.Count, count = lu.Length;
                for (int i = 0; i < count; i++)
                    for (int j = 0; j < count; j++)
                    {
                        Vector3 p = Vector3.zero;
                        p[axis] = sign * h[axis]; p[u] = lu[i]; p[w] = lw[j];
                        Vector3 inner = new Vector3(Mathf.Clamp(p.x, -h.x + bevel, h.x - bevel), Mathf.Clamp(p.y, -h.y + bevel, h.y - bevel), Mathf.Clamp(p.z, -h.z + bevel, h.z - bevel));
                        Vector3 normal = bevel > 1e-6f ? (p - inner).normalized : Vector3.zero;
                        if (bevel <= 1e-6f) normal[axis] = sign;
                        v.Add(inner + normal * bevel); n.Add(normal); uv.Add(new Vector2(lu[i], lw[j]) * 4f);
                    }
                for (int i = 0; i < count - 1; i++)
                    for (int j = 0; j < count - 1; j++)
                    {
                        int a = start + i * count + j, b = a + count;
                        if (sign > 0) t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                        else t.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                    }
            }
            var m = new Mesh();
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateTangents();
            return Save(key, m);
        }

        /// <summary>Spin a profile (radius, height) around the axis. Sharp corners stay sharp.</summary>
        public static Mesh LatheMesh(Vector2[] profile, int sides)
        {
            string key = "Lathe " + sides;
            foreach (var p in profile) key += $" {p.x:0.####},{p.y:0.####}";
            if (meshes.TryGetValue(key, out var cached)) return cached;

            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int s = 0; s < profile.Length - 1; s++)
            {
                Vector2 a = profile[s], b = profile[s + 1], d = (b - a).normalized;
                Vector2 nn = new Vector2(d.y, -d.x);
                int start = v.Count;
                for (int i = 0; i <= sides; i++)
                {
                    float ang = i / (float)sides * Mathf.PI * 2f, c = Mathf.Cos(ang), sn = Mathf.Sin(ang);
                    v.Add(new Vector3(a.x * c, a.x * sn, -a.y)); v.Add(new Vector3(b.x * c, b.x * sn, -b.y));
                    var normal = new Vector3(nn.x * c, nn.x * sn, -nn.y);
                    n.Add(normal); n.Add(normal);
                    uv.Add(new Vector2(ang * a.x, a.y) * 4f); uv.Add(new Vector2(ang * b.x, b.y + b.x) * 4f);
                }
                for (int i = 0; i < sides; i++)
                {
                    int q = start + i * 2;
                    t.AddRange(new[] { q, q + 1, q + 2, q + 2, q + 1, q + 3 });
                }
            }
            var m = new Mesh();
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            FixWinding(m);
            m.RecalculateTangents();
            return Save(key, m);
        }

        /// <summary>Make every triangle face the way its normals point.</summary>
        static void FixWinding(Mesh m)
        {
            var v = m.vertices; var n = m.normals; var t = m.triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 g = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                if (Vector3.Dot(g, n[t[i]] + n[t[i + 1]] + n[t[i + 2]]) < 0) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
            }
            m.triangles = t;
        }

        /// <summary>Flat ring segment facing the viewer. Angles in degrees, clockwise from straight up.</summary>
        public static Mesh ArcMesh(float inner, float outer, float from, float to)
        {
            string key = $"Arc {inner:0.####} {outer:0.####} {from:0.#} {to:0.#}";
            if (meshes.TryGetValue(key, out var cached)) return cached;
            int seg = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(to - from) / 4f));
            var q = new FlatMesh();
            for (int i = 0; i < seg; i++)
            {
                Vector2 a = Dir(Mathf.Lerp(from, to, i / (float)seg)), b = Dir(Mathf.Lerp(from, to, (i + 1f) / seg));
                q.Quad(a * inner, a * outer, b * outer, b * inner);
            }
            return Save(key, q.Build());
        }

        public static Vector2 Dir(float clockwiseDegrees)
        {
            float r = clockwiseDegrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(r), Mathf.Cos(r));
        }

        /// <summary>Collects flat quads that all face the viewer (-Z).</summary>
        public class FlatMesh
        {
            readonly List<Vector3> v = new List<Vector3>(); readonly List<int> t = new List<int>();
            public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
            {
                int s = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                float area = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                if (area < 0) t.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3 });
                else t.AddRange(new[] { s, s + 2, s + 1, s, s + 3, s + 2 });
            }
            public void Line(Vector2 a, Vector2 b, float width)
            {
                Vector2 d = (b - a).normalized, o = new Vector2(-d.y, d.x) * width * 0.5f;
                Quad(a - o, a + o, b + o, b - o);
            }
            public Mesh Build()
            {
                var m = new Mesh();
                m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals();
                return m;
            }
        }

        /// <summary>Round tube through the given points.</summary>
        public static Mesh TubeMesh(string key, Vector3[] path, float radius, int sides = 14)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            Vector3 side = Vector3.right;
            for (int i = 0; i < path.Length; i++)
            {
                Vector3 dir = (path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                side = Vector3.ProjectOnPlane(Mathf.Abs(Vector3.Dot(side, dir)) > 0.95f ? Vector3.up : side, dir).normalized;
                Vector3 up = Vector3.Cross(dir, side);
                for (int s = 0; s <= sides; s++)
                {
                    float a = s / (float)sides * Mathf.PI * 2;
                    Vector3 nn = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                    v.Add(path[i] + nn * radius); n.Add(nn); uv.Add(new Vector2(a * radius, i * 0.1f) * 4f);
                }
            }
            for (int i = 0; i < path.Length - 1; i++)
                for (int s = 0; s < sides; s++)
                {
                    int a = i * (sides + 1) + s, b = a + sides + 1;
                    t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
            var m = new Mesh();
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            FixWinding(m);
            m.RecalculateTangents();
            return Save(key, m);
        }

        // ------------------------------------------------------------- materials

        public static Material Lit(string name, Color color, float smoothness, float metallic = 0f, Texture2D normal = null, float bump = 1f, Color? emission = null)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            if (normal) { m.SetTexture("_BumpMap", normal); m.SetFloat("_BumpScale", bump); m.EnableKeyword("_NORMALMAP"); }
            // Emission stays switched on so controls can glow when the player looks at them.
            m.EnableKeyword("_EMISSION");
            // (Pure black would make Unity strip the feature from the material, hence the tiny value.)
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
            m.SetColor("_EmissionColor", emission ?? new Color(0.0015f, 0.0015f, 0.0015f));
            var saved = SaveMaterial(name, m);
            if (!saved.IsKeywordEnabled("_EMISSION")) throw new System.Exception(name + " lost its emission setting, so lamps would stay dark.");
            return saved;
        }

        public static Material Unlit(string name, Color color)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            m.SetColor("_BaseColor", color);
            return SaveMaterial(name, m);
        }

        public static Material Custom(string name, string shader)
        {
            var s = Shader.Find(shader);
            if (!s) throw new System.Exception("Missing shader " + shader);
            return SaveMaterial(name, new Material(s));
        }

        static Material SaveMaterial(string name, Material m)
        {
            Directory.CreateDirectory(Folder + "/Materials");
            AssetDatabase.CreateAsset(m, $"{Folder}/Materials/{name}.mat");
            return m;
        }

        // -------------------------------------------------------------- textures

        public static Texture2D SaveTexture(string name, int width, int height, Color[] pixels, System.Action<TextureImporter> setup)
        {
            var t = new Texture2D(width, height, TextureFormat.RGBA32, false);
            t.SetPixels(pixels);
            t.Apply();
            string path = $"{Folder}/{name}.png";
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.maxTextureSize = 4096;
            setup(importer);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Noise that repeats exactly every `period` cells.</summary>
        public static float Tile(float x, float y, int period, int seed = 0)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float H(int a, int b) => Hash(((a % period) + period) % period, ((b % period) + period) % period, seed);
            return Mathf.Lerp(Mathf.Lerp(H(xi, yi), H(xi + 1, yi), fx), Mathf.Lerp(H(xi, yi + 1), H(xi + 1, yi + 1), fx), fy);
        }

        public static float TileFbm(float u, float v, int period, int octaves, int seed = 0)
        {
            float sum = 0, amp = 0.5f, total = 0;
            for (int i = 0; i < octaves; i++) { sum += amp * Tile(u * period, v * period, period, seed + i * 31); total += amp; period *= 2; amp *= 0.5f; }
            return sum / total;
        }

        public static float Hash(int a, int b, int c)
        {
            unchecked
            {
                uint h = (uint)(a * 374761393 + b * 668265263 + c * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }
    }
}
