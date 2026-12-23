using UnityEngine;

public enum FieldWork { Plough, Seed, Harvest }

/// <summary>
/// The field itself. It keeps two pictures of the same ground:
///  - cells (0.5 m squares) used for percentages, rules and the minimap;
///  - a fine texture (5 cm pixels) that the Farm/Field shader turns into visible furrows and stripes.
/// Implements call Work() every physics step with the strip they just passed over.
/// </summary>
[ExecuteAlways, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class FieldGrid : MonoBehaviour
{
    public const float CellSize = 0.5f;
    const int PixelsPerMetre = 20;

    [Header("Furrows")]
    [SerializeField] float furrowSpacing = 0.5f;
    [SerializeField, Range(0f, 1f)] float furrowStrength = 0.85f;
    [SerializeField] float seedRowSpacing = 1.1f;

    [Header("Straight driving")]
    [Tooltip("Heading error, in degrees, at which a cell counts as completely crooked.")]
    [SerializeField] float crookedAngle = 20f;

    static readonly int MapId = Shader.PropertyToID("_FieldMap");
    static readonly int RectId = Shader.PropertyToID("_FieldRect");
    static readonly int TexelId = Shader.PropertyToID("_FieldMapTexel");

    int cellsX, cellsZ, texW, texH;
    bool[] ploughed, seeded, harvested;
    Color32[] pixels;
    Texture2D map, miniMap;
    Color32[] miniPixels;
    Mesh mesh;
    bool mapDirty, miniDirty;
    float straightSum;
    int straightCount;

    public int CellCount => cellsX * cellsZ;
    public int PloughedCells { get; private set; }
    public int SeededCells { get; private set; }
    public float PloughedFraction => (float)PloughedCells / CellCount;
    public float SeededFraction => (float)SeededCells / CellCount;
    /// <summary>1 = every pass was parallel to the field edges.</summary>
    public float Straightness => straightCount == 0 ? 1f : straightSum / straightCount;
    public Texture2D MiniMap => miniMap;

    void OnEnable()
    {
        ResetField();
    }

    void OnDisable()
    {
        DestroyImmediate(map);
        DestroyImmediate(miniMap);
        DestroyImmediate(mesh);
    }

    void ResetField()
    {
        Rect f = FarmLayout.Field;
        cellsX = Mathf.RoundToInt(f.width / CellSize);
        cellsZ = Mathf.RoundToInt(f.height / CellSize);
        texW = Mathf.RoundToInt(f.width * PixelsPerMetre);
        texH = Mathf.RoundToInt(f.height * PixelsPerMetre);
        ploughed = new bool[cellsX * cellsZ];
        seeded = new bool[cellsX * cellsZ];
        harvested = new bool[cellsX * cellsZ];
        PloughedCells = SeededCells = straightCount = 0;
        straightSum = 0f;

        map = new Texture2D(texW, texH, TextureFormat.RGBA32, true, true)
        { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 8, hideFlags = HideFlags.HideAndDontSave };
        pixels = new Color32[texW * texH];
        for (int y = 0; y < texH; y++)
            for (int x = 0; x < texW; x++)
            {
                float lump = Mathf.PerlinNoise(x * 0.06f, y * 0.06f) * 0.6f + Mathf.PerlinNoise(x * 0.2f + 50f, y * 0.2f) * 0.4f;
                pixels[y * texW + x] = new Color32(0, (byte)(105 + 45 * lump), 128, 0);
            }
        miniMap = new Texture2D(cellsX, cellsZ, TextureFormat.RGBA32, false)
        { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
        miniPixels = new Color32[cellsX * cellsZ];
        mapDirty = miniDirty = true;
        Upload();

        mesh = BuildGridMesh(f);
        GetComponent<MeshFilter>().sharedMesh = mesh;
        Shader.SetGlobalTexture(MapId, map);
        Shader.SetGlobalVector(RectId, new Vector4(f.xMin, f.yMin, f.width, f.height));
        Shader.SetGlobalVector(TexelId, new Vector4(1f / texW, 1f / texH, texW, texH));
    }

    void LateUpdate()
    {
        if (mapDirty || miniDirty) Upload();
    }

    /// <summary>
    /// Works the ground in a strip centred on 'centre' and returns how many cells changed.
    /// Seeding only takes on ploughed ground; harvesting only on seeded ground.
    /// </summary>
    public int Work(FieldWork work, Vector3 centre, Vector3 forward, float width, float length)
    {
        Rect f = FarmLayout.Field;
        Vector2 c = new Vector2(centre.x, centre.z);
        Vector2 fwd = new Vector2(forward.x, forward.z).normalized;
        Vector2 right = new Vector2(fwd.y, -fwd.x);
        float reach = Mathf.Abs(right.x) * width * 0.5f + Mathf.Abs(fwd.x) * length * 0.5f + 0.1f;
        float reachZ = Mathf.Abs(right.y) * width * 0.5f + Mathf.Abs(fwd.y) * length * 0.5f + 0.1f;
        if (c.x + reach < f.xMin || c.x - reach > f.xMax || c.y + reachZ < f.yMin || c.y - reachZ > f.yMax) return 0;

        PaintStrip(work, c, fwd, right, width, length, reach, reachZ);

        int changed = 0;
        int x0 = Mathf.Max(0, Mathf.FloorToInt((c.x - reach - f.xMin) / CellSize)), x1 = Mathf.Min(cellsX - 1, Mathf.FloorToInt((c.x + reach - f.xMin) / CellSize));
        int z0 = Mathf.Max(0, Mathf.FloorToInt((c.y - reachZ - f.yMin) / CellSize)), z1 = Mathf.Min(cellsZ - 1, Mathf.FloorToInt((c.y + reachZ - f.yMin) / CellSize));
        for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                Vector2 d = new Vector2(f.xMin + (x + 0.5f) * CellSize, f.yMin + (z + 0.5f) * CellSize) - c;
                if (Mathf.Abs(Vector2.Dot(d, right)) > width * 0.5f || Mathf.Abs(Vector2.Dot(d, fwd)) > length * 0.5f) continue;
                if (WorkCell(work, z * cellsX + x)) changed++;
            }

        if (changed > 0)
        {
            // Angle between our heading and the nearest field edge direction, 0 to 45 degrees.
            float angle = Mathf.Repeat(Mathf.Atan2(fwd.x, fwd.y) * Mathf.Rad2Deg, 90f);
            angle = Mathf.Min(angle, 90f - angle);
            straightSum += Mathf.Clamp01(1f - angle / crookedAngle) * changed;
            straightCount += changed;
            miniDirty = true;
        }
        return changed;
    }

    bool WorkCell(FieldWork work, int i)
    {
        switch (work)
        {
            case FieldWork.Plough:
                if (seeded[i] && !harvested[i]) { seeded[i] = false; SeededCells--; }   // ploughing up a planted crop
                if (ploughed[i]) return false;
                ploughed[i] = true;
                PloughedCells++;
                return true;
            case FieldWork.Seed:
                if (!ploughed[i] || seeded[i]) return false;
                seeded[i] = true;
                SeededCells++;
                return true;
            default:
                if (!seeded[i] || harvested[i]) return false;
                harvested[i] = true;
                return true;
        }
    }

    void PaintStrip(FieldWork work, Vector2 c, Vector2 fwd, Vector2 right, float width, float length, float reach, float reachZ)
    {
        Rect f = FarmLayout.Field;
        int x0 = Mathf.Max(0, (int)((c.x - reach - f.xMin) * PixelsPerMetre)), x1 = Mathf.Min(texW - 1, (int)((c.x + reach - f.xMin) * PixelsPerMetre));
        int y0 = Mathf.Max(0, (int)((c.y - reachZ - f.yMin) * PixelsPerMetre)), y1 = Mathf.Min(texH - 1, (int)((c.y + reachZ - f.yMin) * PixelsPerMetre));
        // Light when driving east or north, dark when driving back: this is what makes the stripes.
        float tone = 0.5f + 0.42f * Mathf.Clamp((fwd.x + fwd.y * 0.6f) * 1.6f, -1f, 1f);

        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                Vector2 d = new Vector2(f.xMin + (x + 0.5f) / PixelsPerMetre, f.yMin + (y + 0.5f) / PixelsPerMetre) - c;
                float u = Vector2.Dot(d, right);
                if (Mathf.Abs(u) > width * 0.5f || Mathf.Abs(Vector2.Dot(d, fwd)) > length * 0.5f) continue;

                int i = y * texW + x;
                Color32 p = pixels[i];
                float clod = Mathf.PerlinNoise(x * 0.23f, y * 0.23f) - 0.5f;
                if (work == FieldWork.Plough)
                {
                    // An uneven saw-tooth: steep on one side, laid over on the other, like a turned furrow.
                    float phase = Mathf.Repeat(u / furrowSpacing, 1f);
                    float ridge = phase < 0.35f ? phase / 0.35f : 1f - (phase - 0.35f) / 0.65f;
                    ridge = Mathf.SmoothStep(0f, 1f, ridge);
                    float height = 0.5f + ((ridge - 0.45f) * furrowStrength + clod * 0.38f) * 0.95f;
                    p = new Color32(255, ToByte(height), ToByte(tone + clod * 0.1f), 0);
                }
                else if (work == FieldWork.Seed)
                {
                    if (p.r < 128) continue;
                    // Flattened bed with a small ridge along each planted row.
                    float row = Mathf.Abs(Mathf.Repeat(u / seedRowSpacing + 0.0f, 1f) - 0.5f) * seedRowSpacing;
                    float ridge = Mathf.Exp(-row * row / 0.02f);
                    p.g = ToByte(0.40f + ridge * 0.34f + clod * 0.22f);
                    p.b = ToByte(tone + clod * 0.1f);
                    p.a = 128;
                }
                else
                {
                    if (p.a < 100) continue;
                    p.b = ToByte(tone + clod * 0.1f);
                    p.a = 255;
                }
                pixels[i] = p;
            }
        mapDirty = true;
    }

    static byte ToByte(float v) => (byte)(Mathf.Clamp01(v) * 255f);

    void Upload()
    {
        if (mapDirty)
        {
            map.SetPixels32(pixels);
            map.Apply(true);
            mapDirty = false;
        }
        if (miniDirty)
        {
            for (int i = 0; i < miniPixels.Length; i++)
                miniPixels[i] = harvested[i] ? new Color32(214, 178, 104, 255)
                              : seeded[i] ? new Color32(96, 176, 158, 255)
                              : ploughed[i] ? new Color32(112, 72, 46, 255)
                              : new Color32(104, 122, 62, 255);
            miniMap.SetPixels32(miniPixels);
            miniMap.Apply(false);
            miniDirty = false;
        }
    }

    public static bool Contains(Vector3 p, float margin = 0f)
    {
        Rect f = FarmLayout.Field;
        return p.x > f.xMin - margin && p.x < f.xMax + margin && p.z > f.yMin - margin && p.z < f.yMax + margin;
    }

    public bool IsPloughed(Vector3 p) => Contains(p) && ploughed[CellIndex(p)];
    public bool IsSeeded(Vector3 p) => Contains(p) && seeded[CellIndex(p)];

    int CellIndex(Vector3 p)
    {
        Rect f = FarmLayout.Field;
        int x = Mathf.Clamp((int)((p.x - f.xMin) / CellSize), 0, cellsX - 1);
        int z = Mathf.Clamp((int)((p.z - f.yMin) / CellSize), 0, cellsZ - 1);
        return z * cellsX + x;
    }

    /// <summary>A flat 10 cm grid; the shader lifts its vertices to form the furrows.</summary>
    static Mesh BuildGridMesh(Rect f)
    {
        const float step = 0.1f;
        int nx = Mathf.RoundToInt(f.width / step), nz = Mathf.RoundToInt(f.height / step);
        var verts = new Vector3[(nx + 1) * (nz + 1)];
        var normals = new Vector3[verts.Length];
        for (int z = 0; z <= nz; z++)
            for (int x = 0; x <= nx; x++)
            {
                verts[z * (nx + 1) + x] = new Vector3(f.xMin + x * step, 0f, f.yMin + z * step);
                normals[z * (nx + 1) + x] = Vector3.up;
            }
        var tris = new int[nx * nz * 6];
        int t = 0;
        for (int z = 0; z < nz; z++)
            for (int x = 0; x < nx; x++)
            {
                int a = z * (nx + 1) + x, b = a + nx + 1;
                tris[t++] = a; tris[t++] = b; tris[t++] = a + 1;
                tris[t++] = a + 1; tris[t++] = b; tris[t++] = b + 1;
            }
        var m = new Mesh { name = "Field grid", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, hideFlags = HideFlags.HideAndDontSave };
        m.vertices = verts;
        m.normals = normals;
        m.triangles = tris;
        m.bounds = new Bounds(new Vector3(f.center.x, 0f, f.center.y), new Vector3(f.width, 1f, f.height));
        return m;
    }
}
