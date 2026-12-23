using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ReleaseCaptain.EditorTools
{
    /// <summary>Builds everything outside the windows: sky, valley, river, villages, runway and clouds.</summary>
    public static class WorldBuilder
    {
        const float L = 4000f;          // one tile repeats every 4 km
        const float HalfWidth = 6000f;
        const int Seed = 11;

        static Material land, lampWhite, lampAmber, lampGreen, lampRed;
        static readonly List<Vector4> trees = new List<Vector4>(); // x, z, height, colour seed

        public static WorldScroller Build(FlightDirector director, Vector3 eye)
        {
            trees.Clear();
            var root = Kit.Node(null, "World").transform;
            var scroller = root.gameObject.AddComponent<WorldScroller>();
            scroller.director = director;
            scroller.tileLength = L;
            var pivot = Kit.Node(root, "Tilt pivot (pilot's eye)", eye).transform;
            scroller.tiltPivot = pivot;
            var ground = Kit.Node(pivot, "Ground", new Vector3(0, -4.4f, 0)).transform;
            scroller.ground = ground;

            PlaceTrees();
            land = Kit.Custom("Landscape", "Prototype/Landscape");
            land.SetTexture("_BaseMap", FieldTexture());
            land.SetTexture("_DetailMap", DetailTexture());
            lampWhite = Kit.Unlit("Lamp white", new Color(4.5f, 3.9f, 2.9f));
            lampAmber = Kit.Unlit("Lamp amber", new Color(4.5f, 1.8f, 0.3f));
            lampGreen = Kit.Unlit("Lamp green", new Color(0.4f, 4f, 1.2f));
            lampRed = Kit.Unlit("Lamp red", new Color(4.5f, 0.35f, 0.2f));

            Kit.Shape(pivot, "Sky", SkyDome(), Kit.Custom("Sky", "Prototype/Sky"), Vector3.zero, default, false);
            Kit.Shape(ground, "Far mountains", FarRidge(), land, Vector3.zero, default, false);

            Mesh terrain = Terrain(), growth = Trees(), water = River(), houses = Villages();
            scroller.tiles = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                var tile = Kit.Node(ground, "Valley tile " + (i + 1), new Vector3(0, 0, (i - 1) * L)).transform;
                Kit.Shape(tile, "Terrain", terrain, land, Vector3.zero, default, false);
                Kit.Shape(tile, "Trees", growth, land, Vector3.zero, default, false);
                Kit.Shape(tile, "River", water, land, Vector3.zero, default, false);
                Kit.Shape(tile, "Villages", houses, land, Vector3.zero, default, false);
                scroller.tiles[i] = tile;
            }
            scroller.airport = Airport(ground);
            scroller.airport.localPosition = new Vector3(0, 0, -140);
            Clouds(scroller, ground, pivot);
            return scroller;
        }

        // --------------------------------------------------------------- terrain

        static float N(float x, float z, float scale, int seed)
        {
            int period = Mathf.RoundToInt(L / scale);
            return Kit.Tile(x / scale, z / scale, period, seed);
        }

        static float Fbm(float x, float z, float scale, int octaves, int seed)
        {
            float sum = 0, amp = 0.5f, total = 0;
            for (int i = 0; i < octaves; i++) { sum += amp * N(x, z, scale, seed + i); total += amp; amp *= 0.5f; scale *= 0.5f; }
            return sum / total;
        }

        static float RiverX(float z) => -640f + 190f * Mathf.Sin(z / L * Mathf.PI * 2) + 70f * Mathf.Sin(z / L * Mathf.PI * 6 + 1f);

        static float Height(float x, float z)
        {
            float ax = Mathf.Abs(x);
            float river = Mathf.Clamp01((Mathf.Abs(x - RiverX(z)) - 60f) / 260f);
            float gentle = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(260, 1300, ax)) * 42f * Fbm(x, z, 500, 3, Seed) * river;
            float m = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1500, 5000, ax));
            float ridge = 1f - Mathf.Abs(Fbm(x, z, 2000, 6, Seed + 40) * 2f - 1f);
            return gentle + m * (120f + 900f * ridge * ridge);
        }

        static Color WildColor(float h, float slope, float noise)
        {
            Color forest = new Color(0.075f, 0.13f, 0.06f), heath = new Color(0.20f, 0.20f, 0.10f), rock = new Color(0.27f, 0.24f, 0.23f), snow = new Color(0.86f, 0.84f, 0.86f);
            Color c = Color.Lerp(forest, heath, Mathf.InverseLerp(260, 520, h + noise * 260));
            c = Color.Lerp(c, rock, Mathf.Max(Mathf.InverseLerp(0.75f, 1.1f, slope), Mathf.InverseLerp(480, 640, h + noise * 120)));
            c = Color.Lerp(c, snow, Mathf.InverseLerp(640, 740, h + noise * 160) * Mathf.InverseLerp(1.3f, 0.7f, slope));
            c.a = 1;
            return c;
        }

        static Mesh Terrain()
        {
            const float cell = 50f;
            int nx = Mathf.RoundToInt(HalfWidth * 2 / cell), nz = Mathf.RoundToInt(L / cell);
            var b = new LandMesh();
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float x = -HalfWidth + i * cell, z = j * cell, h = Height(x, z);
                    float dx = (Height(x + 25, z) - Height(x - 25, z)) / 50f, dz = (Height(x, z + 25) - Height(x, z - 25)) / 50f;
                    float slope = Mathf.Sqrt(dx * dx + dz * dz);
                    float wild = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(45, 130, h));
                    b.Add(new Vector3(x, h, z), new Vector3(-dx, 1, -dz).normalized, WildColor(h, slope, N(x, z, 200, 77) - 0.5f), new Vector2(x / L, z / L), wild, 0);
                }
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    int a = j * (nx + 1) + i, c = a + nx + 1;
                    b.t.AddRange(new[] { a, c, a + 1, a + 1, c, c + 1 });
                }
            return b.Save("Terrain");
        }

        static Mesh River()
        {
            var b = new LandMesh();
            const int n = 100;
            for (int i = 0; i <= n; i++)
            {
                float z = i * L / n, x = RiverX(z), w = 24f + 9f * Mathf.Sin(z / L * Mathf.PI * 8);
                b.Add(new Vector3(x - w, 0.9f, z), Vector3.up, Color.blue, new Vector2((x - w) / L, z / L), 1, 1);
                b.Add(new Vector3(x + w, 0.9f, z), Vector3.up, Color.blue, new Vector2((x + w) / L, z / L), 1, 1);
            }
            for (int i = 0; i < n; i++) { int a = i * 2; b.t.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 }); }
            return b.Save("River");
        }

        static Mesh FarRidge()
        {
            var b = new LandMesh();
            const int n = 260, rows = 9;
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.Lerp(-135, 135, i / (float)n) * Mathf.Deg2Rad;
                float peak = 260 + 760 * Mathf.Pow(Kit.TileFbm(i / 260f, 0.3f, 12, 5, 5), 1.4f);
                for (int r = 0; r < rows; r++)
                {
                    float f = r / (rows - 1f);
                    float rough = (Kit.Hash(i, r, 9) - 0.5f) * 420 * f;
                    float radius = 7600 + 1700 * f + rough;
                    float h = peak * Mathf.Pow(f, 1.25f) - 30;
                    b.Add(new Vector3(Mathf.Sin(a) * radius, h, Mathf.Cos(a) * radius), Vector3.up, WildColor(h, 0.8f, Kit.Hash(i, r, 3) - 0.5f), Vector2.zero, 1, 0);
                }
            }
            for (int i = 0; i < n; i++)
                for (int r = 0; r < rows - 1; r++) { int a = i * rows + r, c = a + rows; b.t.AddRange(new[] { a, a + 1, c, c, a + 1, c + 1 }); }
            b.SmoothNormals();
            return b.Save("Far ridge");
        }

        // ------------------------------------------------------- trees and houses

        static float Forest(float x, float z) => Fbm(x, z, 500, 4, Seed + 90) - 0.3f * Mathf.InverseLerp(330, 200, Mathf.Abs(x)); // keep the airfield clear

        static void PlaceTrees()
        {
            var rng = new System.Random(5);
            float R() => (float)rng.NextDouble();
            int guard = 0;
            while (trees.Count < 5200 && guard++ < 200000)
            {
                float x = (R() - 0.5f) * L * 0.98f, z = R() * L;
                if (Mathf.Abs(x) < 175 || Mathf.Abs(x - RiverX(z)) < 45 || NearVillage(x, z, 60)) continue;
                float f = Forest(x, z);
                // Dense in woods, sparse along field edges.
                bool wood = f > 0.60f;
                bool hedge = HedgeDistance(x, z) < 5f && R() < 0.35f;
                if (!wood && !hedge && R() > 0.012f) continue;
                trees.Add(new Vector4(x, z, 9 + 9 * R(), wood ? R() * 0.6f : 0.5f + R() * 0.5f));
            }
        }

        static Mesh Trees()
        {
            var b = new LandMesh();
            foreach (var t in trees)
            {
                var p = new Vector3(t.x, Height(t.x, t.y) - 0.3f, t.y);
                bool conifer = t.w < 0.55f;
                Color c = conifer ? Color.Lerp(new Color(0.05f, 0.10f, 0.05f), new Color(0.09f, 0.16f, 0.06f), t.w * 1.8f)
                                  : Color.Lerp(new Color(0.15f, 0.19f, 0.06f), new Color(0.32f, 0.20f, 0.06f), (t.w - 0.55f) * 2.2f);
                if (conifer)
                {
                    b.Cone(p + Vector3.up * t.z * 0.12f, t.z * 0.27f, t.z * 0.6f, 6, c);
                    b.Cone(p + Vector3.up * t.z * 0.45f, t.z * 0.19f, t.z * 0.55f, 6, c * 1.12f);
                }
                else
                {
                    b.Cone(p, t.z * 0.05f, t.z * 0.5f, 4, new Color(0.12f, 0.08f, 0.05f));
                    b.Blob(p + Vector3.up * t.z * 0.55f, t.z * 0.33f, c);
                }
            }
            return b.Save("Trees");
        }

        static readonly Vector2[] villages = { new Vector2(520, 700), new Vector2(-330, 2150), new Vector2(760, 3100), new Vector2(-1150, 900) };

        static bool NearVillage(float x, float z, float r)
        {
            foreach (var v in villages) if ((new Vector2(x, z) - v).magnitude < r) return true;
            return false;
        }

        static Mesh Villages()
        {
            var b = new LandMesh();
            var rng = new System.Random(21);
            float R() => (float)rng.NextDouble();
            Color[] roofs = { new Color(0.36f, 0.13f, 0.08f), new Color(0.26f, 0.14f, 0.10f), new Color(0.20f, 0.20f, 0.22f) };
            Color[] walls = { new Color(0.78f, 0.74f, 0.66f), new Color(0.70f, 0.62f, 0.50f), new Color(0.82f, 0.80f, 0.77f) };
            foreach (var v in villages)
            {
                for (int i = 0; i < 26; i++)
                {
                    float a = R() * 6.283f, d = 20 + R() * 120;
                    float x = v.x + Mathf.Cos(a) * d * 1.5f, z = v.y + Mathf.Sin(a) * d;
                    if (Mathf.Abs(x) < 190 || Mathf.Abs(x - RiverX(z)) < 50) continue;
                    var p = new Vector3(x, Height(x, z) - 0.4f, z);
                    b.House(p, 8 + 5 * R(), 7 + 2 * R(), 3.6f + 2.4f * R(), R() * 180, walls[rng.Next(3)], roofs[rng.Next(3)]);
                }
                // A church gives each village a landmark.
                if (Mathf.Abs(v.x) > 210)
                {
                    var c = new Vector3(v.x, Height(v.x, v.y) - 0.4f, v.y);
                    b.House(c, 20, 10, 8, 20, walls[2], roofs[2]);
                    b.Box(c + new Vector3(-11, 10, 0), new Vector3(6, 20, 6), 20, walls[2]);
                    b.Cone(c + new Vector3(-11, 20, 0), 4.6f, 13, 4, roofs[2]);
                }
            }
            return b.Save("Villages");
        }

        // -------------------------------------------------------------- textures

        /// <summary>Distance in metres to the nearest field boundary, plus that field's id.</summary>
        static float FieldCell(float x, float z, out int id)
        {
            x = Mathf.Repeat(x, L); z = Mathf.Repeat(z, L);
            float wx = x + (N(x, z, 400, 301) - 0.5f) * 90f, wz = z + (N(x, z, 400, 302) - 0.5f) * 90f;
            const float cw = 250f, ch = 200f;
            int i = Mathf.FloorToInt(wx / cw), j = Mathf.FloorToInt(wz / ch), ni = Mathf.RoundToInt(L / cw), nj = Mathf.RoundToInt(L / ch);
            float fx = wx - i * cw, fz = wz - j * ch;
            i = ((i % ni) + ni) % ni; j = ((j % nj) + nj) % nj;
            float edge = Mathf.Min(Mathf.Min(fx, cw - fx), Mathf.Min(fz, ch - fz));
            id = i * 97 + j * 13;
            float split = Kit.Hash(i, j, 8);
            if (split < 0.35f) { edge = Mathf.Min(edge, Mathf.Abs(fx - cw * 0.5f)); if (fx > cw * 0.5f) id += 5001; }
            else if (split < 0.7f) { edge = Mathf.Min(edge, Mathf.Abs(fz - ch * 0.5f)); if (fz > ch * 0.5f) id += 7001; }
            return edge;
        }

        static float HedgeDistance(float x, float z) => FieldCell(x, z, out _);

        static Texture2D FieldTexture()
        {
            const int S = 2048;
            var px = new Color[S * S];
            Color[] crops =
            {
                new Color(0.42f, 0.45f, 0.20f), new Color(0.34f, 0.43f, 0.18f), new Color(0.66f, 0.55f, 0.29f), new Color(0.72f, 0.62f, 0.36f),
                new Color(0.27f, 0.37f, 0.16f), new Color(0.44f, 0.33f, 0.22f), new Color(0.50f, 0.50f, 0.25f), new Color(0.36f, 0.27f, 0.19f),
            };
            System.Threading.Tasks.Parallel.For(0, S, y =>
            {
                for (int x = 0; x < S; x++)
                {
                    float mx = (x + 0.5f) / S * L, mz = (y + 0.5f) / S * L;
                    float edge = FieldCell(mx, mz, out int id);
                    Color c = crops[(int)(Kit.Hash(id, 1, 2) * crops.Length)] * (0.88f + 0.24f * Kit.Hash(id, 3, 4));
                    // Tractor lines run a different way in each field.
                    float ang = Kit.Hash(id, 5, 6) * 3.14f;
                    float line = Mathf.Sin((mx * Mathf.Cos(ang) + mz * Mathf.Sin(ang)) * 0.42f);
                    c *= 1f + 0.05f * line + 0.22f * (Fbm(mx, mz, 100, 4, 60) - 0.5f);
                    Color green = new Color(0.17f, 0.25f, 0.11f);
                    c = Color.Lerp(green, c, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.5f, 6.5f, edge + Kit.Hash(x, y, 1) * 2)));
                    float tx = mx > L / 2 ? mx - L : mx; // trees sit in the central repeat, -2000..2000
                    float f = Forest(tx, mz) + (Kit.Hash(x, y, 7) - 0.5f) * 0.02f;
                    c = Color.Lerp(c, new Color(0.13f, 0.20f, 0.09f) * (0.85f + 0.3f * Kit.Hash(x, y, 2)), Mathf.InverseLerp(0.585f, 0.60f, f));
                    // A pale lane winding down each side of the valley.
                    float lane = Mathf.Abs(tx - (430 + 60 * Mathf.Sin(mz / L * 6.2832f * 2)));
                    lane = Mathf.Min(lane, Mathf.Abs(tx - (-300 + 40 * Mathf.Sin(mz / L * 6.2832f * 3))));
                    c = Color.Lerp(new Color(0.52f, 0.48f, 0.42f), c, Mathf.InverseLerp(2.5f, 4.5f, lane));
                    c.a = 1;
                    px[y * S + x] = c;
                }
            });
            // Long dawn shadows under each tree.
            Vector2 away = new Vector2(0.62f, -0.78f).normalized;
            foreach (var t in trees)
            {
                int steps = 9;
                for (int k = 0; k < steps; k++)
                {
                    Vector2 p = new Vector2(t.x, t.y) + away * (k * t.z * 0.24f);
                    float r = t.z * 0.24f * (1f - 0.5f * k / steps);
                    int cx = Mathf.RoundToInt(Mathf.Repeat(p.x, L) / L * S), cy = Mathf.RoundToInt(Mathf.Repeat(p.y, L) / L * S), pr = Mathf.CeilToInt(r / L * S);
                    for (int dy = -pr; dy <= pr; dy++)
                        for (int dx = -pr; dx <= pr; dx++)
                        {
                            if (dx * dx + dy * dy > pr * pr) continue;
                            int q = (((cy + dy) % S + S) % S) * S + (((cx + dx) % S + S) % S);
                            px[q] = new Color(px[q].r * 0.84f, px[q].g * 0.86f, px[q].b * 0.92f, 1);
                        }
                }
            }
            return Kit.SaveTexture("Fields", S, S, px, i => { i.wrapMode = TextureWrapMode.Repeat; i.anisoLevel = 9; i.mipmapEnabled = true; i.textureCompression = TextureImporterCompression.CompressedHQ; });
        }

        static Texture2D DetailTexture()
        {
            const int S = 256;
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float v = Kit.TileFbm(x / (float)S, y / (float)S, 8, 5, 3);
                    v = Mathf.Clamp01((v - 0.5f) * 1.7f + 0.5f);
                    px[y * S + x] = new Color(v, v, v, 1);
                }
            return Kit.SaveTexture("Detail", S, S, px, i => { i.wrapMode = TextureWrapMode.Repeat; i.anisoLevel = 9; i.sRGBTexture = false; });
        }

        static Texture2D CloudTexture(int variant)
        {
            const int S = 512;
            var rng = new System.Random(100 + variant);
            float R() => (float)rng.NextDouble();
            var puffs = new List<Vector4>();
            for (int i = 0; i < 34; i++)
            {
                float a = (R() * 2 - 1), x = a * 0.34f, top = (1 - a * a) * 0.30f;
                puffs.Add(new Vector4(0.5f + x, 0.36f + R() * top, 0, 0.055f + 0.085f * R() * (1.15f - Mathf.Abs(a))));
            }
            var px = new Color[S * S];
            System.Threading.Tasks.Parallel.For(0, S, y =>
            {
                for (int x = 0; x < S; x++)
                {
                    float u = (x + 0.5f) / S, v = (y + 0.5f) / S;
                    float n1 = Kit.TileFbm(u, v, 6, 6, 200 + variant) - 0.5f, n2 = Kit.TileFbm(u, v, 6, 6, 300 + variant) - 0.5f;
                    float pu = u + n1 * 0.13f, pv = v + n2 * 0.13f;
                    float clearness = 1, light = 0, weight = 1e-4f;
                    foreach (var p in puffs)
                    {
                        float dx = pu - p.x, dy = pv - p.y, d = Mathf.Sqrt(dx * dx + dy * dy) / p.w;
                        if (d > 1.35f) continue;
                        float a = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.35f, 0.35f, d));
                        clearness *= 1 - a * 0.8f;
                        float l = 0.5f + 0.5f * Mathf.Clamp((dy * 0.8f - dx * 0.55f) / p.w, -1, 1);
                        light += l * a; weight += a;
                    }
                    float alpha = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.06f, 0.85f, 1 - clearness));
                    float shade = light / weight * 0.6f + Mathf.InverseLerp(0.26f, 0.66f, v) * 0.5f + n1 * 0.25f;
                    float border = Mathf.Clamp01(Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v)) * 14);
                    px[y * S + x] = new Color(Mathf.Clamp01(shade), 0, 0, alpha * border);
                }
            });
            return Kit.SaveTexture("Cloud" + variant, S, S, px, i => { i.wrapMode = TextureWrapMode.Clamp; i.sRGBTexture = false; i.alphaIsTransparency = false; });
        }

        // ---------------------------------------------------------------- clouds

        static void Clouds(WorldScroller s, Transform ground, Transform pivot)
        {
            var quad = new Mesh();
            quad.vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f) };
            quad.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
            quad.triangles = new[] { 0, 2, 1, 1, 2, 3 };
            Kit.Save("Cloud card", quad);
            quad.bounds = new Bounds(Vector3.zero, Vector3.one * 2f); // the shader turns it, so leave room

            var fair = new Material[3]; var storm = new Material[3];
            for (int i = 0; i < 3; i++)
            {
                var tex = CloudTexture(i);
                fair[i] = Kit.Custom("Cloud fair " + i, "Prototype/Cloud");
                fair[i].SetTexture("_BaseMap", tex); fair[i].SetFloat("_Opacity", 0.92f); fair[i].SetFloat("_NearFade", 500);
                storm[i] = Kit.Custom("Cloud storm " + i, "Prototype/Cloud");
                storm[i].SetTexture("_BaseMap", tex); storm[i].SetFloat("_Opacity", 0.8f); storm[i].SetFloat("_StormOnly", 1); storm[i].SetFloat("_NearFade", 90);
            }
            var rng = new System.Random(3);
            float R() => (float)rng.NextDouble();
            var fairRoot = Kit.Node(ground, "Fair-weather clouds").transform;
            s.fairClouds = new Transform[44];
            for (int i = 0; i < s.fairClouds.Length; i++)
            {
                float side = R() < 0.5f ? -1 : 1, w = 500 + 900 * R();
                var c = Kit.Shape(fairRoot, "Cloud", quad, fair[i % 3], new Vector3(side * (450 + 5200 * Mathf.Pow(R(), 1.3f)), 560 + 480 * R(), -1500 + 10500 * R()), default, false);
                c.transform.localScale = new Vector3(w, w * (0.55f + 0.2f * R()), 1);
                s.fairClouds[i] = c.transform;
            }
            var stormRoot = Kit.Node(pivot, "Storm clouds (appear with errors)").transform;
            s.stormClouds = new Transform[36];
            for (int i = 0; i < s.stormClouds.Length; i++)
            {
                float w = 90 + 170 * R();
                var c = Kit.Shape(stormRoot, "Storm cloud", quad, storm[i % 3], new Vector3((R() - 0.5f) * 420, (R() - 0.5f) * 130, 20 + 880 * R()), default, false);
                c.transform.localScale = new Vector3(w, w * 0.65f, 1);
                s.stormClouds[i] = c.transform;
            }
        }

        static Mesh SkyDome()
        {
            var m = new Mesh();
            var v = new List<Vector3>(); var t = new List<int>();
            const int a = 48, r = 32;
            for (int j = 0; j <= r; j++)
                for (int i = 0; i <= a; i++)
                {
                    float el = Mathf.Lerp(-40, 90, j / (float)r) * Mathf.Deg2Rad, az = i / (float)a * 6.28318f;
                    v.Add(new Vector3(Mathf.Cos(el) * Mathf.Sin(az), Mathf.Sin(el), Mathf.Cos(el) * Mathf.Cos(az)) * 11000f);
                }
            for (int j = 0; j < r; j++)
                for (int i = 0; i < a; i++) { int q = j * (a + 1) + i, p = q + a + 1; t.AddRange(new[] { q, p, q + 1, q + 1, p, p + 1 }); }
            m.SetVertices(v); m.SetTriangles(t, 0);
            return Kit.Save("Sky dome", m);
        }

        // --------------------------------------------------------------- airport

        static Transform Airport(Transform ground)
        {
            var root = Kit.Node(ground, "Airport").transform;
            var b = new LandMesh();
            Color grass = new Color(0.27f, 0.32f, 0.14f, 1), tar = new Color(0.085f, 0.087f, 0.095f, 0.45f), concrete = new Color(0.34f, 0.33f, 0.31f, 0.35f), paint = new Color(0.80f, 0.79f, 0.75f, 0.3f);
            const float len = 2600, w = 23;
            b.Flat(-95, -480, 160, len + 200, 0.15f, grass);
            b.Flat(-w - 5, -60, w + 5, len + 60, 0.27f, concrete);
            b.Flat(-w, 0, w, len, 0.33f, tar);
            b.Flat(70, 250, 82, len - 250, 0.27f, tar);              // taxiway
            for (int i = 0; i < 4; i++) b.Flat(w, 260 + i * 690, 72, 278 + i * 690, 0.26f, tar);
            b.Flat(82, 300, 150, 900, 0.26f, concrete);               // parking
            for (float z = 90; z < len - 60; z += 60) b.Flat(-0.5f, z, 0.5f, z + 32, 0.40f, paint);
            b.Flat(-w + 1.2f, 6, -w + 2.1f, len - 6, 0.40f, paint); b.Flat(w - 2.1f, 6, w - 1.2f, len - 6, 0.40f, paint);
            foreach (float z in new[] { 8f, len - 40 })
                for (int i = 0; i < 6; i++) { float x = 3 + i * 3f; b.Flat(x, z, x + 1.7f, z + 32, 0.40f, paint); b.Flat(-x - 1.7f, z, -x, z + 32, 0.40f, paint); }
            foreach (float z in new[] { 380f, len - 440 }) { b.Flat(6, z, 13, z + 48, 0.40f, paint); b.Flat(-13, z, -6, z + 48, 0.40f, paint); }
            foreach (float z in new[] { 200f, 560f, 740f }) for (int i = 0; i < 2; i++) { float x = 8 + i * 3; b.Flat(x, z, x + 1.8f, z + 24, 0.40f, paint); b.Flat(-x - 1.8f, z, -x, z + 24, 0.40f, paint); }

            // Hangars, sheds and the control tower.
            Color steel = new Color(0.46f, 0.50f, 0.53f), cream = new Color(0.66f, 0.62f, 0.53f), dark = new Color(0.10f, 0.12f, 0.15f), red = new Color(0.42f, 0.13f, 0.09f);
            for (int i = 0; i < 4; i++)
            {
                float z = 380 + i * 120;
                b.Box(new Vector3(178, 6, z), new Vector3(46, 12, 74), 0, i % 2 == 0 ? steel : cream);
                b.Roof(new Vector3(178, 12, z), 48, 76, 7, i % 2 == 0 ? red : steel);
                b.Box(new Vector3(154.7f, 4.6f, z), new Vector3(0.8f, 9, 48), 0, dark);
                for (int k = 0; k < 5; k++) b.Box(new Vector3(154.2f, 4.6f, z - 19.2f + k * 9.6f), new Vector3(0.6f, 8.6f, 0.5f), 0, steel);
            }
            Vector3 tower = new Vector3(118, 0, 960);
            b.Box(tower + Vector3.up * 4, new Vector3(30, 8, 18), 0, cream);
            b.Box(tower + Vector3.up * 15, new Vector3(8, 30, 8), 0, cream);
            b.Box(tower + Vector3.up * 32, new Vector3(13, 5, 13), 0, new Color(0.16f, 0.24f, 0.28f));
            b.Box(tower + Vector3.up * 35, new Vector3(15, 1.2f, 15), 0, red);
            // Fuel truck, cars and two parked light aircraft.
            for (int i = 0; i < 9; i++) { float z = 930 + i * 7; Color c = Color.HSVToRGB(Kit.Hash(i, 1, 1), 0.4f, 0.45f); b.Box(new Vector3(146, 1.1f, z), new Vector3(4.4f, 1.1f, 1.9f), 0, c); b.Box(new Vector3(146, 1.9f, z), new Vector3(2.2f, 0.7f, 1.7f), 0, dark); }
            for (int i = 0; i < 3; i++)
            {
                var p = new Vector3(118, 0, 350 + i * 60); Color body = new Color(0.8f, 0.8f, 0.78f);
                b.Box(p + Vector3.up * 1.9f, new Vector3(9, 1.5f, 1.4f), 0, body); b.Box(p + new Vector3(-0.8f, 2.9f, 0), new Vector3(1.7f, 0.2f, 13), 0, body);
                b.Box(p + new Vector3(4.1f, 3, 0), new Vector3(1, 2.2f, 0.2f), 0, red); b.Box(p + new Vector3(4.1f, 2.4f, 0), new Vector3(1, 0.15f, 4), 0, body);
                b.Box(p + new Vector3(-0.6f, 0.7f, 1), new Vector3(0.4f, 1.3f, 0.2f), 0, dark); b.Box(p + new Vector3(-0.6f, 0.7f, -1), new Vector3(0.4f, 1.3f, 0.2f), 0, dark);
            }
            Kit.Shape(root, "Runway and buildings", b.Save("Airport"), land, Vector3.zero, default, false);

            void Lamps(string name, Material m, IEnumerable<Vector3> at, float size)
            {
                var q = new LandMesh();
                foreach (var p in at) q.Box(p, new Vector3(size, size, size), 0, Color.white);
                Kit.Shape(root, name, q.Save(name), m, Vector3.zero, default, false);
            }
            var white = new List<Vector3>(); var green = new List<Vector3>(); var red2 = new List<Vector3>(); var amber = new List<Vector3>();
            for (float z = 0; z <= len; z += 60) { (z > len - 600 ? amber : white).Add(new Vector3(-w - 2, 0.7f, z)); (z > len - 600 ? amber : white).Add(new Vector3(w + 2, 0.7f, z)); }
            for (int i = -7; i <= 7; i++) { green.Add(new Vector3(i * 3.2f, 0.7f, -4)); red2.Add(new Vector3(i * 3.2f, 0.7f, len + 4)); }
            for (float z = -40; z >= -460; z -= 30) for (int i = -1; i <= 1; i++) white.Add(new Vector3(i * 2.5f, 1.2f, z));
            for (int i = -5; i <= 5; i++) white.Add(new Vector3(i * 3f, 1.2f, -300));
            red2.Add(tower + Vector3.up * 37); red2.Add(new Vector3(-32, 0.8f, 330)); red2.Add(new Vector3(-36, 0.8f, 330));
            white.Add(new Vector3(-40, 0.8f, 330)); white.Add(new Vector3(-44, 0.8f, 330));
            Lamps("Lights white", lampWhite, white, 0.8f); Lamps("Lights green", lampGreen, green, 0.8f);
            Lamps("Lights red", lampRed, red2, 0.8f); Lamps("Lights amber", lampAmber, amber, 0.8f);
            return root;
        }

        // ----------------------------------------------------------- mesh helper

        /// <summary>Collects low-poly landscape geometry with the extra data the Landscape shader wants.</summary>
        class LandMesh
        {
            readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            readonly List<Color> c = new List<Color>();
            readonly List<Vector2> uv = new List<Vector2>(), uv2 = new List<Vector2>();
            public readonly List<int> t = new List<int>();

            public void Add(Vector3 p, Vector3 normal, Color color, Vector2 tex, float wild, float water)
            { v.Add(p); n.Add(normal); c.Add(color); uv.Add(tex); uv2.Add(new Vector2(wild, water)); }

            void Face(Color color, params Vector3[] p)
            {
                Vector3 normal = Vector3.Cross(p[1] - p[0], p[2] - p[0]).normalized;
                int s = v.Count;
                foreach (var q in p) Add(q, normal, color, new Vector2(q.x / L, q.z / L), 1, 0);
                for (int i = 1; i < p.Length - 1; i++) t.AddRange(new[] { s, s + i, s + i + 1 });
            }

            static Color Solid(Color color) { color.a = 0.25f; return color; }

            public void Flat(float x0, float z0, float x1, float z1, float y, Color color)
                => Face(color, new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0));

            public void Cone(Vector3 p, float r, float h, int sides, Color color)
            {
                for (int i = 0; i < sides; i++)
                {
                    float a = i * 6.28318f / sides, b = (i + 1) * 6.28318f / sides;
                    Face(Solid(color), p + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), p + Vector3.up * h, p + new Vector3(Mathf.Cos(b) * r, 0, Mathf.Sin(b) * r));
                }
            }

            public void Blob(Vector3 p, float r, Color color)
            {
                const int k = 6;
                float[] el = { -60, -5, 45, 90 };
                for (int j = 0; j < 3; j++)
                    for (int i = 0; i < k; i++)
                    {
                        Vector3 P(int ii, int jj) { float a = (ii + jj * 0.5f) * 6.28318f / k, e = el[jj] * Mathf.Deg2Rad; return p + new Vector3(Mathf.Cos(a) * Mathf.Cos(e), Mathf.Sin(e) * 1.1f, Mathf.Sin(a) * Mathf.Cos(e)) * r; }
                        Face(Solid(color), P(i, j), P(i, j + 1), P(i + 1, j));
                        if (j < 2) Face(Solid(color), P(i + 1, j), P(i, j + 1), P(i + 1, j + 1));
                    }
            }

            public void Box(Vector3 p, Vector3 size, float yaw, Color color)
            {
                var q = Quaternion.Euler(0, yaw, 0); Vector3 h = size * 0.5f;
                Vector3 C(float x, float y, float z) => p + q * new Vector3(x * h.x, y * h.y, z * h.z);
                color = Solid(color);
                Face(color, C(-1, 1, -1), C(-1, 1, 1), C(1, 1, 1), C(1, 1, -1));
                Face(color, C(-1, -1, -1), C(-1, 1, -1), C(1, 1, -1), C(1, -1, -1));
                Face(color, C(1, -1, 1), C(1, 1, 1), C(-1, 1, 1), C(-1, -1, 1));
                Face(color, C(-1, -1, 1), C(-1, 1, 1), C(-1, 1, -1), C(-1, -1, -1));
                Face(color, C(1, -1, -1), C(1, 1, -1), C(1, 1, 1), C(1, -1, 1));
            }

            /// <summary>Gable roof, ridge along z, sitting on point p.</summary>
            public void Roof(Vector3 p, float wx, float wz, float h, Color color, float yaw = 0)
            {
                var q = Quaternion.Euler(0, yaw, 0);
                Vector3 C(float x, float y, float z) => p + q * new Vector3(x * wx / 2, y * h, z * wz / 2);
                color = Solid(color);
                Face(color, C(-1, 0, -1), C(-1, 0, 1), C(0, 1, 1), C(0, 1, -1));
                Face(color, C(1, 0, 1), C(1, 0, -1), C(0, 1, -1), C(0, 1, 1));
                Face(color, C(-1, 0, -1), C(0, 1, -1), C(1, 0, -1));
                Face(color, C(1, 0, 1), C(0, 1, 1), C(-1, 0, 1));
            }

            public void House(Vector3 p, float length, float width, float height, float yaw, Color wall, Color roof)
            {
                Box(p + Vector3.up * height / 2, new Vector3(width, height, length), yaw, wall);
                Roof(p + Vector3.up * height, width * 1.12f, length * 1.06f, width * 0.45f, roof, yaw);
                var q = Quaternion.Euler(0, yaw, 0);
                Box(p + q * new Vector3(width * 0.2f, height + width * 0.42f, length * 0.25f), new Vector3(0.9f, 2.2f, 0.9f), yaw, roof * 0.8f);
                // Dark windows on both long sides.
                for (int i = -1; i <= 1; i++)
                    Box(p + q * new Vector3(0, height * 0.55f, i * length * 0.28f), new Vector3(width + 0.15f, 1.2f, 1.1f), yaw, new Color(0.10f, 0.11f, 0.13f));
            }

            public void SmoothNormals()
            {
                var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals();
                n.Clear(); n.AddRange(m.normals);
                Object.DestroyImmediate(m);
            }

            public Mesh Save(string name)
            {
                var m = new Mesh { indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetUVs(0, uv); m.SetUVs(1, uv2); m.SetTriangles(t, 0);
                return Kit.Save(name, m);
            }
        }
    }
}
