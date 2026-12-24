using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// The woods around the lodge, the rain, and the map the gunmen walk on.
public static partial class SceneBuilder
{
    static void BuildForest()
    {
        Transform f = Group("Woods", null, Vector3.zero);
        // The ground leaves a gap for the house and for the cellar hatch.
        void Ground(float x0, float x1, float z0, float z1) => Block("Ground", f, V((x0 + x1) / 2, -0.125f, (z0 + z1) / 2), V(x1 - x0, 0.25f, z1 - z0), "Ground");
        Ground(-40, -6.5f, -40, 40); Ground(-6.5f, 6.5f, 4.5f, 40); Ground(-6.5f, 6.5f, -40, -4.5f);
        Ground(6.5f, 40, -1.2f, 40); Ground(6.5f, 40, -40, -2.4f); Ground(9.6f, 40, -2.4f, -1.2f);

        var rng = new System.Random(11);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
        var firs = new Mesh[3]; var trunks = new Mesh[3];
        for (int i = 0; i < 3; i++)
        {
            float h = 10 + i * 2.2f;
            firs[i] = MeshFactory.Fir("fir" + i, h, 2.0f + i * 0.25f, 40 + i);
            trunks[i] = MeshFactory.Lathe("trunk" + i, 9, new Vector2(0.30f, -0.1f), new Vector2(0.21f, 0.35f), new Vector2(0.17f, h * 0.45f), new Vector2(0.03f, h));
        }
        var placed = new List<Vector2>();
        for (int tries = 0; tries < 4000 && placed.Count < 150; tries++)
        {
            float a = R(0, Mathf.PI * 2), d = R(11.5f, 36);
            var p = new Vector2(Mathf.Cos(a) * d, Mathf.Sin(a) * d * 0.95f);
            if (Mathf.Abs(p.x) < 9.5f && Mathf.Abs(p.y) < 8.5f) continue;
            // Paths from the trees to each entry stay open.
            if (p.y < 0 && Mathf.Abs(p.x - 0.5f) < 2.3f || p.y > 0 && Mathf.Abs(p.x - 4.4f) < 2f || p.x < 0 && Mathf.Abs(p.y - 0.5f) < 2f || p.x > 0 && Mathf.Abs(p.y + 2.5f) < 2f) continue;
            if (placed.Exists(o => (o - p).magnitude < 2.1f)) continue;
            placed.Add(p);
            int kind = rng.Next(3);
            Transform t = Group("Fir", f, V(p.x, 0, p.y), R(0, 360));
            t.localScale = Vector3.one * R(0.8f, 1.2f);
            Put("Trunk", t, trunks[kind], "Bark", Vector3.zero);
            Put("Branches", t, firs[kind], "Needles", Vector3.zero);
            var c = t.gameObject.AddComponent<CapsuleCollider>(); c.radius = 0.24f; c.height = 6; c.center = V(0, 3, 0);
        }
        for (int i = 0; i < 46; i++)
        {
            float a = R(0, Mathf.PI * 2), d = R(9.5f, 30);
            var p = new Vector2(Mathf.Cos(a) * d, Mathf.Sin(a) * d);
            if (Mathf.Abs(p.x) < 8.5f && Mathf.Abs(p.y) < 7.5f || p.y < 0 && Mathf.Abs(p.x - 0.5f) < 2 || p.y > 0 && Mathf.Abs(p.x - 4.4f) < 2 || Mathf.Abs(p.y) < 5 && Mathf.Abs(p.x) < 14) continue;
            Put("Bush", f, MeshFactory.Leaves("bush" + i % 3, new[] { new Vector4(0, 0.25f, 0, 0.45f), new Vector4(0.35f, 0.2f, 0.1f, 0.32f), new Vector4(-0.3f, 0.18f, -0.1f, 0.3f) }, 260, 0.2f, i % 3, V(1, 0.8f, 1)), "Bush", V(p.x, 0, p.y), V(0, R(0, 360), 0));
        }

        // A wood pile and a chopping block behind the house.
        Transform pile = Group("Wood pile", f, V(-3.4f, 0, 5.0f));
        for (int row = 0; row < 5; row++) for (int i = 0; i < 11 - row; i++) Cyl("Log", pile, V(-1.1f + i * 0.21f + row * 0.1f, 0.1f + row * 0.18f, -0.28f), 0.1f, 0.55f, (row + i) % 3 == 0 ? "Bark" : "PaleWood", V(90, 0, 0), 10);
        Solid(pile, V(0, 0.45f, 0), V(2.4f, 0.9f, 0.6f));
        Transform block = Cyl("Chopping block", f, V(-1.2f, 0, 7.2f), 0.26f, 0.45f, "Bark", default, 14); Solid(block, V(0, 0.22f, 0), V(0.5f, 0.45f, 0.5f));

        // Rain on all four sides of the house, never inside it.
        Rain(f, V(0, 8, -14), V(34, 0.1f, 18)); Rain(f, V(0, 8, 14), V(34, 0.1f, 18)); Rain(f, V(-13, 8, 0), V(12, 0.1f, 10)); Rain(f, V(13, 8, 0), V(12, 0.1f, 10));
    }

    static void Rain(Transform parent, Vector3 pos, Vector3 size)
    {
        var p = Group("Rain", parent, pos).gameObject.AddComponent<ParticleSystem>();
        var main = p.main;
        main.startLifetime = 0.9f; main.startSpeed = 0; main.startSize = 0.022f; main.maxParticles = 2500; main.prewarm = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = p.emission; emission.rateOverTime = size.x * size.z * 2.6f;
        var shape = p.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = size;
        var v = p.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
        v.x = new ParticleSystem.MinMaxCurve(-0.7f, -0.5f); v.y = new ParticleSystem.MinMaxCurve(-9.6f, -8.6f); v.z = new ParticleSystem.MinMaxCurve(0.1f, 0.3f);
        var r = p.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = M("Rain"); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.045f; r.lengthScale = 1;
    }

    // Finds everywhere a gunman can walk and saves it as an asset. Doors that move are left out on purpose: they block the way while the game runs.
    static void BakeWalkableMap()
    {
        Physics.SyncTransforms();
        var sources = new List<NavMeshBuildSource>();
        var area = new Bounds(V(0, 0, 0), V(76, 12, 76));
        NavMeshBuilder.CollectSources(area, 1 << 0, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
        NavMeshBuildSettings s = NavMesh.GetSettingsByID(0);
        s.agentRadius = 0.27f; s.agentHeight = 1.8f; s.agentClimb = 0.22f; s.agentSlope = 45;
        s.overrideVoxelSize = true; s.voxelSize = 0.07f;
        NavMeshData data = NavMeshBuilder.BuildNavMeshData(s, sources, area, Vector3.zero, Quaternion.identity);
        data.name = "WalkableMap";
        UnityEditor.AssetDatabase.CreateAsset(data, "Assets/Generated/WalkableMap.asset");
        game.gameObject.AddComponent<HouseNavMesh>().data = data;
        Debug.Log("Walkable map baked from " + sources.Count + " shapes.");
    }
}
