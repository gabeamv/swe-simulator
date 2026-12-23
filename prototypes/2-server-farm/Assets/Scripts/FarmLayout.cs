using UnityEngine;

/// <summary>
/// Where things are on the farm. Shared by the game, the grass generator and the editor scene builder,
/// so the ground, the grass and the buildings always agree. One unit is one metre; x is east, z is north.
/// </summary>
public static class FarmLayout
{
    public static readonly Rect Field = new Rect(-20f, -10f, 40f, 20f);
    public const float LaneX = 29f;      // centre of the north-south dirt lane beside the field
    public const float RoadZ = -36f;     // centre of the east-west dirt road
    public static readonly Rect ShedYard = new Rect(31f, -13f, 13f, 26f);
    public static readonly Rect SiloYard = new Rect(31f, -29f, 14f, 13f);

    /// <summary>The area drawn into the dirt mask texture.</summary>
    public static readonly Rect MaskArea = new Rect(-118f, -136f, 256f, 256f);

    /// <summary>0 = grass, 1 = bare dirt.</summary>
    public static float Track(float x, float z)
    {
        float lane = z > RoadZ && z < 17f ? Mathf.Abs(x - LaneX) - 2.7f : 99f;
        float road = Mathf.Abs(z - RoadCentre(x)) - 2.6f;
        float yard = Mathf.Min(OutsideRect(ShedYard, x, z), OutsideRect(SiloYard, x, z));
        float gateway = OutsideRect(new Rect(21.5f, -9f, 6f, 18f), x, z) + 0.6f;   // worn headland beside the lane
        float d = Mathf.Min(Mathf.Min(lane, road), Mathf.Min(yard, gateway));
        return Mathf.Clamp01(0.5f - d / 1.4f);
    }

    /// <summary>Wheel ruts, 0 to 1.</summary>
    public static float Rut(float x, float z)
    {
        float lane = z > RoadZ ? Mathf.Abs(Mathf.Abs(x - LaneX) - 0.95f) : 99f;
        float road = Mathf.Abs(Mathf.Abs(z - RoadCentre(x)) - 0.95f);
        return Mathf.Clamp01(1f - Mathf.Min(lane, road) / 0.45f);
    }

    /// <summary>The road is straight past the farm and wanders off into the hills on both sides.</summary>
    public static float RoadCentre(float x)
    {
        float beyond = Mathf.Max(0f, Mathf.Abs(x - 8f) - 45f);
        return RoadZ + Mathf.Sin(beyond * 0.045f) * beyond * 0.16f;
    }

    /// <summary>Ground height: flat where you can drive, rolling hills beyond.</summary>
    public static float Height(float x, float z)
    {
        float dx = Mathf.Max(0f, Mathf.Abs(x - 10f) - 48f);
        float dz = Mathf.Max(0f, Mathf.Abs(z + 10f) - 40f);
        float away = Mathf.Sqrt(dx * dx + dz * dz);
        float rise = Mathf.SmoothStep(0f, 1f, away / 190f);
        float hills = Mathf.PerlinNoise(x * 0.0085f + 40.3f, z * 0.0085f + 11.8f) * 30f
                    + Mathf.PerlinNoise(x * 0.024f + 7.1f, z * 0.024f + 90.2f) * 7f - 6f;
        return rise * hills;
    }

    static float OutsideRect(Rect r, float x, float z)
    {
        float dx = Mathf.Max(r.xMin - x, x - r.xMax);
        float dz = Mathf.Max(r.yMin - z, z - r.yMax);
        return Mathf.Max(dx, dz);
    }
}
