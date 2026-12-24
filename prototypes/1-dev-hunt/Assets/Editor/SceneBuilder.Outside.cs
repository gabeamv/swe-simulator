using System.Collections.Generic;
using UnityEngine;

// The garden behind the house, the street in front of it, the rain, the floodlights and the sprinklers.
public static partial class SceneBuilder
{
    const float Ground = -0.06f;

    static void BuildOutside()
    {
        Transform g = Group("Outside", null, V(0, Ground, 0));
        Put("Lawn", g, MeshFactory.Plane(60, 60, 1f / 30), "Lawn", V(0, 0, 0), default, false);
        Solid(g, V(0, -0.5f, 0), V(60, 1, 60));
        Put("Grass behind", g, MeshFactory.Grass("near", 15, 9, 36000, 0.06f, 5), "Grass", V(1f, 0, D + 0.3f), default, false);
        Transform front = Put("Grass in front", g, MeshFactory.Grass("front", 19, 10, 26000, 0.055f, 9), "Grass", V(2.4f, 0, South - 1.2f), V(0, 180, 0), false);
        front.name = "Grass in front";

        // Paths, porch and street.
        for (int i = 0; i < 9; i++) Box("Paving", g, V(1f + 0.05f * Mathf.Sin(i * 2f), 0.012f, -5.4f - i * 1.05f), V(1.05f, 0.05f, 0.95f), "Stone", 0.02f, V(0, Mathf.Sin(i * 5f) * 2, 0));
        for (int i = 0; i < 15; i++) Box("Paving", g, V(-2.4f + i * 0.72f, 0.012f, 3.3f + 0.06f * Mathf.Sin(i * 1.9f)), V(0.62f, 0.05f, 0.62f), "Stone", 0.02f, V(0, Mathf.Sin(i * 3f) * 4, 0));
        Box("Porch step", g, V(1f, 0.03f, -4.75f), V(1.9f, 0.06f, 1.0f), "Stone", 0.01f); Box("Back step", g, V(6.9f, 0.03f, 2.9f), V(1.5f, 0.06f, 0.9f), "Stone", 0.01f);
        Box("Porch roof", g, V(1f, 2.42f, -4.8f), V(2.1f, 0.08f, 1.15f), "Roof", 0.02f); foreach (float x in new[] { 0.05f, 1.95f }) Box("Porch post", g, V(x, 1.2f, -5.28f), V(0.09f, 2.4f, 0.09f), "Trim", 0.01f);
        Box("Road", g, V(0, 0.01f, -19.5f), V(60, 0.04f, 5), "Road", 0.01f); Box("Kerb", g, V(0, 0.05f, -16.95f), V(60, 0.12f, 0.2f), "Stone", 0.02f);

        // Garage on the east side: the only way to the garden is around the west side.
        Transform garage = Box("Garage", g, V(10.2f, 1.25f, -0.9f), V(3.9f, 2.5f, 6.4f), "Siding", 0.01f);
        Solid(garage, Vector3.zero, V(4.0f, 2.5f, 6.4f));
        Box("Garage roof", g, V(10.2f, 2.56f, -0.9f), V(4.2f, 0.12f, 6.8f), "Roof", 0.02f); Box("Garage door", g, V(10.2f, 1.05f, -4.13f), V(2.7f, 2.1f, 0.05f), "DoorPaint", 0.01f);

        Fence(g, V(-7f, 0, 12), V(-7f, 0, -16.5f)); Fence(g, V(12.2f, 0, -16.5f), V(12.2f, 0, -4f)); Fence(g, V(12.2f, 0, 2.2f), V(12.2f, 0, 12));
        Border(g, V(0, 1, 11.6f), V(40, 3, 0.4f)); Border(g, V(0, 1, -17.6f), V(40, 3, 0.4f)); Border(g, V(-7.1f, 1, 0), V(0.3f, 3, 40)); Border(g, V(12.3f, 1, 0), V(0.3f, 3, 40));

        // Hedge across the back, made of overlapping balls, and trees behind it.
        var balls = new List<Vector4>();
        for (int i = 0; i < 22; i++) balls.Add(new Vector4(-8f + i, 0.75f + 0.1f * Mathf.Sin(i * 2.3f), 0.15f * Mathf.Sin(i * 1.7f), 0.85f));
        Box("Hedge core", g, V(2.5f, 0.6f, 12.1f), V(22, 1.3f, 0.9f), "HedgeCore", 0.2f);
        Put("Hedge", g, MeshFactory.Leaves("hedge", balls.ToArray(), 15000, 0.13f, 3, V(1, 1.05f, 0.8f)), "HedgeLeaf", V(0, 0, 12.1f));
        Tree(g, V(-4.6f, 0, 9.8f), 1.35f, 11); Tree(g, V(4.6f, 0, 10.6f), 1.5f, 23); Tree(g, V(9.8f, 0, 9.5f), 1.6f, 59); Tree(g, V(-5.4f, 0, -9.5f), 1.6f, 31); Tree(g, V(9.5f, 0, -10.5f), 1.7f, 47);

        // Garden shed.
        Transform s = Group("Shed", g, V(-1.7f, 0, 9.8f), 195);
        Box("Walls", s, V(0, 0.95f, 0), V(1.9f, 1.9f, 1.4f), "ShedWood", 0.01f); Solid(s, V(0, 1, 0), V(2, 2, 1.6f));
        for (int i = 0; i < 10; i++) Box("Board", s, V(-0.86f + i * 0.19f, 0.95f, 0.705f), V(0.17f, 1.86f, 0.02f), "ShedWood", 0.004f);
        Box("Door", s, V(0.25f, 0.85f, 0.725f), V(0.75f, 1.6f, 0.03f), "Trim", 0.01f);
        Box("Roof", s, V(0, 2.12f, 0.42f), V(2.2f, 0.06f, 1.05f), "Roof", 0.01f, V(26, 0, 0)); Box("Roof", s, V(0, 2.12f, -0.42f), V(2.2f, 0.06f, 1.05f), "Roof", 0.01f, V(-26, 0, 0));

        StreetThings(g);
        BuildRain(g);

        // Floodlights under the eaves. They are off until the computer switches them on.
        house.floodlights = new[] { Flood(g, V(-0.6f, 2.6f, -4.7f), V(0.4f, -0.55f, -1)), Flood(g, V(6.6f, 2.6f, -4.7f), V(-0.4f, -0.6f, -1)), Flood(g, V(-2.0f, 2.6f, 2.85f), V(0.1f, -0.55f, 1)), Flood(g, V(5.2f, 2.6f, 2.85f), V(0.2f, -0.6f, 1)) };

        house.sprinklers = new[] { Sprinkler(g, V(1.5f, 0, 4.6f)), Sprinkler(g, V(5.6f, 0, 4.6f)) };
        house.sprinklerSpeaker = sound.sprinklerSpeaker = Speaker(g, V(3.5f, 0.3f, 4.6f), 2.5f, 16);
        sound.sirenSpeaker = Speaker(g, V(-6f, 1, -18), 8f, 60);
    }

    static void Border(Transform g, Vector3 pos, Vector3 size) => Solid(Group("Edge of the world", g, pos), Vector3.zero, size);

    static void Fence(Transform g, Vector3 from, Vector3 to)
    {
        float length = (to - from).magnitude;
        int panels = Mathf.RoundToInt(length / 2f);
        float turn = Quaternion.LookRotation(to - from).eulerAngles.y;
        for (int i = 0; i < panels; i++)
        {
            Transform p = Group("Fence", g, Vector3.Lerp(from, to, (i + 0.5f) / panels), turn);
            float len = length / panels;
            Box("Boards", p, V(0, 0.9f, 0), V(0.05f, 1.7f, len), "FenceWood", 0.004f); Box("Post", p, V(0, 0.95f, len / 2), V(0.11f, 1.95f, 0.11f), "FenceWood", 0.01f);
            foreach (float y in new[] { 0.45f, 1.35f }) foreach (float x in new[] { -0.04f, 0.04f }) Box("Rail", p, V(x, y, 0), V(0.04f, 0.09f, len), "FenceWood", 0.006f);
        }
    }

    static void StreetThings(Transform g)
    {
        Transform lamp = Group("Street lamp", g, V(4.8f, 0, -16.2f));
        Cyl("Post", lamp, Vector3.zero, 0.06f, 4.6f, "Black"); Box("Head", lamp, V(0, 4.62f, 0.35f), V(0.2f, 0.09f, 0.7f), "Black", 0.02f); Box("Glass", lamp, V(0, 4.565f, 0.45f), V(0.15f, 0.02f, 0.4f), "StreetGlow", 0.004f);
        Light l = Lamp("Light", lamp, V(0, 4.5f, 0.45f), LightType.Spot, new Color(1f, 0.62f, 0.28f), 34f, 13f);
        l.transform.localRotation = Quaternion.Euler(82, 0, 0); l.spotAngle = 118; l.innerSpotAngle = 30;

        // The car they came in.
        Transform car = Group("Dark car", g, V(-3.2f, 0, -18.6f), 90);
        Box("Body", car, V(0, 0.55f, 0), V(1.75f, 0.6f, 4.3f), "CarPaint", 0.16f); Box("Cabin", car, V(0, 1.05f, -0.2f), V(1.5f, 0.6f, 2.2f), "ScreenOff", 0.2f);
        foreach (float x in new[] { -0.85f, 0.65f }) foreach (float z in new[] { -1.35f, 1.35f }) Put("Wheel", car, MeshFactory.Cylinder(0.33f, 0.2f, 24, 0.03f), "Black", V(x, 0.33f, z), V(0, 0, -90));
        foreach (float x in new[] { -0.6f, 0.6f }) Box("Tail light", car, V(x, 0.68f, -2.14f), V(0.3f, 0.1f, 0.04f), "LedDead", 0.01f);
    }

    static Light Flood(Transform g, Vector3 pos, Vector3 direction)
    {
        Transform t = Group("Floodlight", g, pos);
        t.rotation = Quaternion.LookRotation(direction);
        Box("Case", t, V(0, 0, -0.04f), V(0.22f, 0.15f, 0.07f), "Black", 0.01f);
        Light l = Lamp("Light", t, V(0, 0, 0.02f), LightType.Spot, new Color(0.9f, 0.95f, 1f), 60f, 16f);
        l.spotAngle = 120; l.innerSpotAngle = 60;
        l.enabled = false;
        return l;
    }

    static ParticleSystem Sprinkler(Transform g, Vector3 pos)
    {
        Transform t = Group("Sprinkler", g, pos);
        Cyl("Post", t, Vector3.zero, 0.02f, 0.22f, "Black"); Cyl("Head", t, V(0, 0.2f, 0), 0.05f, 0.05f, "Brass");
        var p = Group("Water", t, V(0, 0.26f, 0)).gameObject.AddComponent<ParticleSystem>();
        p.transform.localRotation = Quaternion.Euler(-90, 0, 0);
        var main = p.main; main.playOnAwake = false; main.startLifetime = 1.3f; main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 6f); main.startSize = 0.03f; main.gravityModifier = 1f; main.maxParticles = 900;
        var e = p.emission; e.rateOverTime = 480;
        var s = p.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 48; s.radius = 0.03f;
        var r = p.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = M("Rain"); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.05f; r.lengthScale = 1f;
        return p;
    }

    static void BuildRain(Transform g)
    {
        foreach (Vector4 area in new[] { new Vector4(2.7f, 7.6f, 19, 9), new Vector4(2.7f, -10.8f, 19, 11.6f), new Vector4(-4.9f, -1, 3.8f, 8) })
        {
            var p = Group("Rain", g, V(area.x, 6.5f, area.y)).gameObject.AddComponent<ParticleSystem>();
            p.transform.localRotation = Quaternion.Euler(86, 20, 0);
            var main = p.main; main.startLifetime = 0.62f; main.startSpeed = 11f; main.startSize = new ParticleSystem.MinMaxCurve(0.010f, 0.018f); main.maxParticles = 1600; main.prewarm = true;
            var e = p.emission; e.rateOverTime = area.z * area.w * 11;
            var s = p.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = V(area.z, area.w, 0.1f); s.rotation = V(0, 0, 20);
            var r = p.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = M("Rain"); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.035f; r.lengthScale = 1f;
        }
    }
}
