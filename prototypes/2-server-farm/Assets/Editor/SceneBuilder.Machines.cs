using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;

// The tractor, its implements, the bugs and the game objects that run the contract.
public static partial class SceneBuilder
{
    class GameRefs
    {
        public GameDirector director;
        public Hud hud;
        public FollowCamera camera;
    }

    static GameRefs BuildGame()
    {
        // Field and crop.
        var fieldObject = new GameObject("Field");
        fieldObject.transform.SetParent(world, false);
        fieldObject.AddComponent<MeshFilter>();
        fieldObject.AddComponent<MeshRenderer>().sharedMaterial = mField;
        var field = fieldObject.AddComponent<FieldGrid>();

        TractorController tractor = BuildTractor(out Transform cabSeat);

        var crop = new GameObject("Crop").AddComponent<RackCrop>();
        Set(crop, "rackMesh", RackMesh());
        Set(crop, "rackMaterial", mRack);
        Set(crop, "tractor", tractor);

        Transform machines = Empty("Implements", null);
        Transform bays = Empty("Bay stops", world);
        Transform[] stops = new Transform[3];
        for (int i = 0; i < 3; i++) stops[i] = Empty("Bay " + (i + 1), bays, new Vector3(FarmLayout.LaneX, 0f, (i - 1) * 8.3f));
        var plough = BuildPlough(machines, stops[0]);
        var seeder = BuildSeeder(machines, stops[1]);
        var harvester = BuildHarvester(machines, stops[2]);
        foreach (Implement i in new Implement[] { plough, seeder, harvester })
        {
            Set(i, "field", field);
            Set(i, "crop", crop);
        }

        BugSwarm bugs = BuildBugs(crop, tractor);
        BuildJunk(field, tractor);

        // Camera.
        var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = cameraObject.AddComponent<Camera>();
        cam.farClipPlane = 900f;
        cam.fieldOfView = 55f;
        var data = cameraObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        data.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        cameraObject.AddComponent<AudioListener>();
        var follow = cameraObject.AddComponent<FollowCamera>();
        Set(follow, "tractor", tractor);
        Set(follow, "cabSeat", cabSeat);
        cameraObject.transform.position = tractor.transform.position + new Vector3(0f, 4.6f, -9f);
        cameraObject.transform.rotation = Quaternion.Euler(17f, 0f, 0f);

        // Objective marker: a slow-turning arrow above the next stop.
        Transform marker = Empty("Objective marker", null, stops[0].position + Vector3.up * 3.6f);
        new MeshKit().Mat(mMarker).Cyl(new Vector3(0f, 0.95f, 0f), new Vector3(0f, 0f, 0f), 0.48f, 0.01f, 4)
            .Cyl(new Vector3(0f, 1.12f, 0f), new Vector3(0f, 1.0f, 0f), 0.48f, 0.48f, 4).Place("Marker arrow", marker);

        // Director and sound.
        var gameObject = new GameObject("Game");
        var input = gameObject.AddComponent<TractorInput>();
        var director = gameObject.AddComponent<GameDirector>();
        var sound = gameObject.AddComponent<FarmAudio>();
        Set(sound, "tractor", tractor);
        Set(sound, "game", director);
        Set(sound, "followCamera", follow);
        Set(director, "input", input);
        Set(director, "tractor", tractor);
        Set(director, "followCamera", follow);
        Set(director, "field", field);
        Set(director, "crop", crop);
        Set(director, "bugs", bugs);
        Set(director, "plough", plough);
        Set(director, "seeder", seeder);
        Set(director, "harvester", harvester);
        Set(director, "intakePit", GameObject.Find("Intake pit").transform);
        Set(director, "siloLevel", GameObject.Find("Silo level").transform);
        Set(director, "marker", marker);
        Set(director, "sound", sound);
        return new GameRefs { director = director, camera = follow };
    }

    // ------------------------------------------------------------------ tractor

    static void Wheel(MeshKit k, float radius, float width, int lugs, float rim)
    {
        float w = width * 0.5f;
        k.Mat(mTyre).Lathe(Vector3.zero, Vector3.right, new[]
        {
            new Vector2(rim, -w * 0.80f), new Vector2(radius * 0.86f, -w), new Vector2(radius * 0.95f, -w * 0.86f), new Vector2(radius * 0.97f, 0f),
            new Vector2(radius * 0.95f, w * 0.86f), new Vector2(radius * 0.86f, w), new Vector2(rim, w * 0.80f),
        }, 32);
        for (int i = 0; i < lugs; i++)
            foreach (float s in new[] { -1f, 1f })
            {
                float a = (i + (s > 0f ? 0.5f : 0f)) * 360f / lugs;
                k.M = Matrix4x4.Rotate(Quaternion.Euler(a, 0f, 0f));
                k.Box(new Vector3(s * w * 0.47f, radius * 0.965f, 0f), new Vector3(w * 1.0f, radius * 0.075f, radius * 0.085f), 0.012f, Quaternion.Euler(0f, s * 32f, 0f));
            }
        k.M = Matrix4x4.identity;
        k.Mat(mCream).Lathe(Vector3.zero, Vector3.right, new[]
        {
            new Vector2(rim * 0.30f, -w * 0.25f), new Vector2(rim * 0.78f, -w * 0.32f), new Vector2(rim * 0.9f, -w * 0.72f), new Vector2(rim * 1.03f, -w * 0.82f),
        }, 28);
        k.Lathe(Vector3.zero, Vector3.right, new[]
        {
            new Vector2(rim * 1.03f, w * 0.82f), new Vector2(rim * 0.9f, w * 0.72f), new Vector2(rim * 0.78f, w * 0.32f), new Vector2(rim * 0.30f, w * 0.25f),
        }, 28);
        k.Mat(mDark).Cyl(new Vector3(-w * 0.5f, 0f, 0f), new Vector3(w * 0.5f, 0f, 0f), rim * 0.30f, rim * 0.30f, 16);
        k.Mat(mSteel);
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4f;
            var p = new Vector3(0f, Mathf.Cos(a), Mathf.Sin(a)) * rim * 0.48f;
            k.Cyl(p - Vector3.right * w * 0.42f, p + Vector3.right * w * 0.42f, 0.02f, 0.02f, 6);
        }
    }

    static TractorController BuildTractor(out Transform cabSeat)
    {
        var root = new GameObject("Tractor");
        root.transform.position = new Vector3(FarmLayout.LaneX, 0f, -31f);
        root.layer = 2;       // Ignore Raycast, so the camera does not collide with it
        var rb = root.AddComponent<Rigidbody>();
        rb.mass = 4000f;
        rb.useGravity = false;
        rb.linearDamping = 0f;
        rb.angularDamping = 0f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        var box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 1.2f, 1.25f);
        box.size = new Vector3(2.2f, 1.8f, 4.5f);
        box.sharedMaterial = Slippery();

        var tractor = root.AddComponent<TractorController>();
        Transform body = Empty("Body", root.transform, new Vector3(0f, 0.8f, 0.6f));
        var b = new MeshKit { M = Matrix4x4.Translate(new Vector3(0f, -0.8f, -0.6f)) };

        // Chassis and nose.
        b.Mat(mDark).Box(new Vector3(0f, 0.86f, 1.35f), new Vector3(0.52f, 0.44f, 3.5f), 0.05f);
        b.Cyl(new Vector3(-0.82f, 0.86f, 0f), new Vector3(0.82f, 0.86f, 0f), 0.15f, 0.15f, 14);
        b.Box(new Vector3(0f, 0.60f, 2.45f), new Vector3(1.3f, 0.15f, 0.2f), 0.04f);
        b.Mat(mPaint).Extrude(new[] { new Vector2(0.75f, 1.02f), new Vector2(3.18f, 1.02f), new Vector2(3.26f, 1.22f), new Vector2(3.18f, 1.58f), new Vector2(3.02f, 1.66f), new Vector2(0.75f, 1.80f) }, -0.40f, 0.40f);
        b.Extrude(new[] { new Vector2(0.75f, 1.76f), new Vector2(3.05f, 1.62f), new Vector2(2.95f, 1.72f), new Vector2(2.7f, 1.78f), new Vector2(0.75f, 1.90f) }, -0.32f, 0.32f);
        b.Mat(mCream).Box(new Vector3(0f, 1.62f, 1.85f), new Vector3(0.825f, 0.055f, 2.2f), 0.01f, Quaternion.Euler(3.4f, 0f, 0f));
        b.Mat(mDark).Box(new Vector3(0f, 1.30f, 3.235f), new Vector3(0.62f, 0.44f, 0.05f), 0.015f);
        for (int i = 0; i < 6; i++) b.Mat(mSteel).Box(new Vector3(0f, 1.13f + i * 0.068f, 3.265f), new Vector3(0.58f, 0.014f, 0.02f), 0.004f);
        foreach (float s in new[] { -1f, 1f })
        {
            b.Mat(mDark).Box(new Vector3(s * 0.30f, 1.53f, 3.19f), new Vector3(0.19f, 0.13f, 0.06f), 0.02f);
            b.Mat(mLamp).Box(new Vector3(s * 0.30f, 1.53f, 3.215f), new Vector3(0.14f, 0.085f, 0.05f), 0.015f);
            b.Mat(mDark);
            for (int i = 0; i < 5; i++) b.Box(new Vector3(s * 0.402f, 1.30f, 2.35f + i * 0.14f), new Vector3(0.02f, 0.26f, 0.07f), 0.006f);
        }
        // Front weights.
        for (int i = 0; i < 6; i++) b.Mat(mPaintDark).Box(new Vector3(-0.30f + i * 0.12f, 0.82f, 3.36f), new Vector3(0.10f, 0.40f, 0.26f), 0.03f);

        // Cab floor, posts, roof, glass.
        b.Mat(mDark).Box(new Vector3(0f, 1.12f, 0.05f), new Vector3(1.36f, 0.14f, 1.5f), 0.03f);
        b.Mat(mPaint).Box(new Vector3(0f, 1.34f, -0.62f), new Vector3(1.40f, 0.42f, 0.14f), 0.04f);
        Vector3 fl = new Vector3(0.62f, 1.2f, 0.78f), ft = new Vector3(0.60f, 2.72f, 0.60f), rl = new Vector3(0.68f, 1.2f, -0.64f), rt = new Vector3(0.62f, 2.72f, -0.58f);
        Vector3 X(Vector3 v, float s) => new Vector3(v.x * s, v.y, v.z);
        foreach (float s in new[] { -1f, 1f })
        {
            b.Mat(mDark);
            b.Bar(X(fl, s), X(ft, s), 0.055f, 0.07f);
            b.Bar(X(rl, s), X(rt, s), 0.07f, 0.09f);
            b.Bar(new Vector3(s * 0.66f, 1.2f, 0.02f), new Vector3(s * 0.62f, 2.72f, 0.0f), 0.045f, 0.05f);
            b.Bar(X(fl, s), X(rl, s), 0.05f, 0.06f);
            // Mirrors and steps.
            b.Bar(new Vector3(s * 0.62f, 2.35f, 0.66f), new Vector3(s * 1.0f, 2.35f, 0.84f), 0.025f);
            b.Box(new Vector3(s * 1.02f, 2.18f, 0.85f), new Vector3(0.20f, 0.36f, 0.05f), 0.03f);
            b.Mat(mGlass).Box(new Vector3(s * 1.02f, 2.18f, 0.82f), new Vector3(0.16f, 0.31f, 0.01f), 0f);
            b.Mat(mDark);
            for (int i = 0; i < 3; i++) b.Box(new Vector3(s * 0.80f, 0.42f + i * 0.25f, 1.02f), new Vector3(0.34f, 0.045f, 0.26f), 0.01f);
            b.Bar(new Vector3(s * 0.66f, 0.40f, 1.12f), new Vector3(s * 0.66f, 1.1f, 1.05f), 0.04f);
            // Side glass.
            b.Mat(mGlass).Quad(X(fl, s), X(rl, s), X(rt, s), X(ft, s), new Vector3(s, 0f, 0f));
        }
        b.Mat(mGlass).Quad(X(fl, -1f), X(fl, 1f), X(ft, 1f), X(ft, -1f), new Vector3(0f, 0.1f, 1f));
        b.Quad(new Vector3(-0.66f, 1.55f, -0.63f), new Vector3(0.66f, 1.55f, -0.63f), X(rt, 1f), X(rt, -1f), new Vector3(0f, 0f, -1f));
        b.Mat(mCream).Box(new Vector3(0f, 2.82f, 0.0f), new Vector3(1.50f, 0.20f, 1.62f), 0.08f);
        b.Box(new Vector3(0f, 2.93f, 0.0f), new Vector3(1.10f, 0.12f, 1.20f), 0.05f);
        foreach (float s in new[] { -0.5f, 0.5f })
        {
            b.Mat(mDark).Box(new Vector3(s, 2.80f, 0.82f), new Vector3(0.22f, 0.10f, 0.05f), 0.02f);
            b.Mat(mLamp).Box(new Vector3(s, 2.80f, 0.84f), new Vector3(0.18f, 0.065f, 0.03f), 0.01f);
        }
        b.Mat(mDark).Cyl(new Vector3(0.52f, 2.92f, -0.55f), new Vector3(0.52f, 3.0f, -0.55f), 0.07f, 0.07f, 12);
        b.Mat(mLedAmber).Cyl(new Vector3(0.52f, 3.0f, -0.55f), new Vector3(0.52f, 3.13f, -0.55f), 0.06f, 0.045f, 12);

        // Rear fenders: arcs over the wheels.
        foreach (float s in new[] { -1f, 1f })
        {
            b.Mat(mPaint);
            for (int i = 0; i < 9; i++)
            {
                float a0 = Mathf.Lerp(-20f, 118f, i / 9f) * Mathf.Deg2Rad, a1 = Mathf.Lerp(-20f, 118f, (i + 1) / 9f) * Mathf.Deg2Rad;
                const float r = 1.02f;
                var p0 = new Vector3(s * 0.98f, 0.86f + Mathf.Sin(a0 + 0.6f) * r, Mathf.Cos(a0 + 0.6f) * r);
                var p1 = new Vector3(s * 0.98f, 0.86f + Mathf.Sin(a1 + 0.6f) * r, Mathf.Cos(a1 + 0.6f) * r);
                Vector3 d = p1 - p0;
                b.Box((p0 + p1) * 0.5f, new Vector3(0.62f, 0.05f, d.magnitude + 0.03f), 0.015f, Quaternion.LookRotation(d, new Vector3(0f, p0.y - 0.86f, p0.z)));
            }
            b.Mat(mRedGlow).Box(new Vector3(s * 1.12f, 1.50f, -0.86f), new Vector3(0.16f, 0.09f, 0.05f), 0.01f);
        }

        // Exhaust and air intake.
        b.Mat(mDark).Cyl(new Vector3(0.46f, 1.1f, 1.02f), new Vector3(0.46f, 1.9f, 1.02f), 0.09f, 0.09f, 14);
        b.Mat(mSteel).Cyl(new Vector3(0.46f, 1.9f, 1.02f), new Vector3(0.46f, 2.95f, 1.02f), 0.045f, 0.045f, 12);
        b.Tube(MeshKit.Curve(4, new Vector3(0.46f, 2.93f, 1.02f), new Vector3(0.46f, 3.02f, 1.0f), new Vector3(0.46f, 3.08f, 0.92f)), 0.045f, 10);

        // Hitch arms and drawbar.
        b.Mat(mDark);
        foreach (float s in new[] { -0.36f, 0.36f })
        {
            b.Bar(new Vector3(s, 0.66f, -0.2f), new Vector3(s * 1.1f, 0.62f, -1.15f), 0.07f);
            b.Bar(new Vector3(s, 1.15f, -0.45f), new Vector3(s * 1.05f, 0.66f, -0.85f), 0.045f);
        }
        b.Bar(new Vector3(0f, 1.05f, -0.4f), new Vector3(0f, 1.0f, -1.12f), 0.055f);
        b.Bar(new Vector3(0f, 0.52f, 0f), new Vector3(0f, 0.50f, -1.2f), 0.10f, 0.06f);

        // Seat, dashboard and the engineer.
        b.Mat(mDark).Box(new Vector3(0f, 1.42f, -0.22f), new Vector3(0.50f, 0.14f, 0.48f), 0.05f);
        b.Box(new Vector3(0f, 1.78f, -0.46f), new Vector3(0.48f, 0.66f, 0.12f), 0.05f);
        b.Box(new Vector3(0f, 1.45f, 0.66f), new Vector3(0.72f, 0.46f, 0.18f), 0.05f);
        b.Mat(mPaintDark).Box(new Vector3(0.45f, 1.88f, 0.52f), new Vector3(0.24f, 0.17f, 0.03f), 0.012f, Quaternion.Euler(0f, 30f, 0f));
        b.Mat(mLedGreen);
        for (int i = 0; i < 4; i++) b.Box(new Vector3(0.45f, 1.93f - i * 0.03f, 0.50f) + new Vector3(i % 2 * 0.012f, 0f, 0f), new Vector3(0.10f - i % 3 * 0.02f, 0.007f, 0.004f), 0f, Quaternion.Euler(0f, 30f, 0f));
        b.Mat(mJeans).Tube(MeshKit.Curve(3, new Vector3(-0.12f, 1.52f, -0.22f), new Vector3(-0.15f, 1.56f, 0.18f), new Vector3(-0.15f, 1.22f, 0.36f)), 0.085f, 8);
        b.Tube(MeshKit.Curve(3, new Vector3(0.12f, 1.52f, -0.22f), new Vector3(0.15f, 1.56f, 0.18f), new Vector3(0.15f, 1.22f, 0.36f)), 0.085f, 8);
        b.Mat(mHoodie).Ellipsoid(new Vector3(0f, 1.80f, -0.24f), new Vector3(0.22f, 0.34f, 0.16f), 10, 16);
        b.Ellipsoid(new Vector3(0f, 2.07f, -0.33f), new Vector3(0.15f, 0.10f, 0.10f));
        foreach (float s in new[] { -1f, 1f })
        {
            b.Mat(mHoodie).Tube(MeshKit.Curve(4, new Vector3(s * 0.20f, 1.98f, -0.24f), new Vector3(s * 0.28f, 1.76f, -0.05f), new Vector3(s * 0.17f, 1.80f, 0.27f)), 0.062f, 8);
            b.Mat(mSkin).Ellipsoid(new Vector3(s * 0.16f, 1.81f, 0.31f), new Vector3(0.045f, 0.045f, 0.055f), 6, 8);
        }
        b.Mat(mSkin).Cyl(new Vector3(0f, 2.05f, -0.24f), new Vector3(0f, 2.18f, -0.23f), 0.055f, 0.055f, 10);
        b.Ellipsoid(new Vector3(0f, 2.28f, -0.22f), new Vector3(0.095f, 0.125f, 0.11f));
        b.Mat(mOrange).Ellipsoid(new Vector3(0f, 2.33f, -0.23f), new Vector3(0.105f, 0.095f, 0.12f));
        b.Box(new Vector3(0f, 2.33f, -0.10f), new Vector3(0.15f, 0.015f, 0.14f), 0.006f, Quaternion.Euler(8f, 0f, 0f));
        b.Mat(mDark).Tube(MeshKit.Curve(4, new Vector3(-0.115f, 2.28f, -0.22f), new Vector3(0f, 2.44f, -0.22f), new Vector3(0.115f, 2.28f, -0.22f)), 0.014f, 6);
        foreach (float s in new[] { -1f, 1f }) b.Ellipsoid(new Vector3(s * 0.112f, 2.27f, -0.22f), new Vector3(0.025f, 0.045f, 0.04f), 6, 8);
        b.Place("Tractor body", body);
        Letter("COMMIT 240", body, new Vector3(-0.415f, 0.62f, 0.75f), Quaternion.Euler(0f, 90f, 0f), 0.13f, chalk, 2f);
        Letter("COMMIT 240", body, new Vector3(0.415f, 0.62f, 0.75f), Quaternion.Euler(0f, -90f, 0f), 0.13f, chalk, 2f);

        // Steering wheel turns about its tilted column.
        Transform column = Empty("Steering column", body, new Vector3(0f, 0.98f, -0.24f));
        column.localRotation = Quaternion.Euler(32f, 0f, 0f);
        var sw = new MeshKit().Mat(mDark);
        var ring = new Vector3[25];
        for (int i = 0; i < 25; i++) ring[i] = new Vector3(Mathf.Cos(i * Mathf.PI / 12f), Mathf.Sin(i * Mathf.PI / 12f), 0f) * 0.19f;
        sw.Tube(ring, 0.016f, 8).Bar(new Vector3(-0.18f, 0f, 0f), new Vector3(0.18f, 0f, 0f), 0.022f).Bar(new Vector3(0f, -0.18f, 0f), new Vector3(0f, 0f, 0f), 0.022f);
        GameObject steering = sw.Place("Steering wheel", column);

        // Wheels.
        var rearKit = new MeshKit();
        Wheel(rearKit, 0.86f, 0.52f, 20, 0.50f);
        Mesh rearMesh = rearKit.Build("Rear wheel");
        var frontKit = new MeshKit();
        Wheel(frontKit, 0.58f, 0.40f, 17, 0.32f);
        Mesh frontMesh = frontKit.Build("Front wheel");
        var rear = new Transform[2];
        var front = new Transform[2];
        var steer = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? -1f : 1f;
            rear[i] = MeshKit.Place("Rear wheel " + (i + 1), rearMesh, rearKit.Materials, root.transform, new Vector3(s * 0.98f, 0.86f, 0f)).transform;
            steer[i] = Empty("Front hub " + (i + 1), root.transform, new Vector3(s * 0.84f, 0.58f, 2.45f));
            front[i] = MeshKit.Place("Front wheel " + (i + 1), frontMesh, frontKit.Materials, steer[i]).transform;
        }

        cabSeat = Empty("Cab view", body, new Vector3(0f, 1.60f, -0.62f));
        cabSeat.localRotation = Quaternion.Euler(12f, 0f, 0f);

        ParticleSystem dust = Puffs("Wheel dust", root.transform, new Vector3(0f, 0.15f, -0.6f), new Vector3(2.2f, 0.1f, 0.4f), new Color(0.72f, 0.58f, 0.42f, 0.20f), 1.0f, 2.6f, 2.4f, 0.5f);
        ParticleSystem smoke = Puffs("Exhaust", body, new Vector3(0.46f, 2.30f, 0.30f), Vector3.one * 0.03f, new Color(0.20f, 0.19f, 0.19f, 0.22f), 0.14f, 0.65f, 1.1f, 1.5f);

        Set(tractor, "body", body);
        Set(tractor, "frontSteer", steer);
        Set(tractor, "frontWheels", front);
        Set(tractor, "rearWheels", rear);
        Set(tractor, "steeringWheel", steering.transform);
        Set(tractor, "rearHitch", Empty("Rear hitch", root.transform));
        Set(tractor, "frontHitch", Empty("Front hitch", root.transform));
        Set(tractor, "wheelDust", dust);
        Set(tractor, "exhaust", smoke);
        return tractor;
    }

    static PhysicsMaterial Slippery()
    {
        var m = new PhysicsMaterial("Slides along walls")
        { dynamicFriction = 0.05f, staticFriction = 0.05f, bounciness = 0f, frictionCombine = PhysicsMaterialCombine.Minimum };
        AssetDatabase.CreateAsset(m, "Assets/Generated/Materials/Slides along walls.physicMaterial");
        return m;
    }

    // ------------------------------------------------------------------ particles

    static ParticleSystem Puffs(string name, Transform parent, Vector3 p, Vector3 box, Color color, float startSize, float endSize, float life, float rise)
    {
        Transform t = Empty(name, parent, p);
        var ps = t.gameObject.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
        main.startSpeed = 0.1f;
        main.startSize = new ParticleSystem.MinMaxCurve(startSize * 0.7f, startSize * 1.2f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.startColor = color;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 400;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = box;
        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(0.2f, 0.9f);        // the evening breeze
        velocity.y = new ParticleSystem.MinMaxCurve(rise * 0.4f, rise);
        velocity.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.4f);
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, startSize / endSize, 1f, 1f));
        main.startSizeMultiplier = endSize;
        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.45f, 0.5f), new GradientAlphaKey(0f, 1f) });
        fade.color = g;
        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mDust;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return ps;
    }

    static ParticleSystem Clods(string name, Transform parent, Vector3 p, Vector3 box, Mesh mesh, Material m, float rate, float size, float up)
    {
        Transform t = Empty(name, parent, p);
        var ps = t.gameObject.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.4f, size * 1.4f);
        main.startRotation3D = true;
        main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.gravityModifier = 1.1f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 500;
        var emission = ps.emission;
        emission.rateOverTime = rate;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = box;
        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.6f, 1.6f);
        velocity.y = new ParticleSystem.MinMaxCurve(up * 0.4f, up);
        velocity.z = new ParticleSystem.MinMaxCurve(0.3f, 2.4f);
        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Mesh;
        r.mesh = mesh;
        r.sharedMaterial = m;
        return ps;
    }

    static Mesh clodMesh;
    static Mesh ClodMesh() => clodMesh != null ? clodMesh : clodMesh = new MeshKit().Mat(mClod).Ellipsoid(Vector3.zero, new Vector3(0.5f, 0.38f, 0.44f), 4, 6).Build("Clod");

    // ------------------------------------------------------------------ implements
    // They are modelled in tractor space: origin on the ground under the rear axle, z forward.

    static T StartImplement<T>(string name, Transform parent, Transform bay, Vector3 parkedAt, out Transform moving) where T : Implement
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(parkedAt, Quaternion.Euler(0f, -90f, 0f));     // nose to the lane
        moving = Empty("Moving frame", go.transform);
        var i = go.AddComponent<T>();
        i.displayName = name;
        i.bay = bay;
        Set(i, "moving", moving);
        return i;
    }

    static void Headstock(MeshKit k, Material paint)
    {
        k.Mat(paint);
        foreach (float s in new[] { -0.38f, 0.38f })
        {
            k.Bar(new Vector3(s, 0.55f, -1.2f), new Vector3(s * 0.15f, 1.35f, -1.3f), 0.09f, 0.12f);
            k.Bar(new Vector3(s, 0.75f, -1.2f), new Vector3(s, 0.80f, -1.9f), 0.09f, 0.12f);
            k.Bar(new Vector3(s * 0.15f, 1.30f, -1.3f), new Vector3(s, 0.84f, -2.0f), 0.05f);
        }
        k.Bar(new Vector3(-0.42f, 0.62f, -1.2f), new Vector3(0.42f, 0.62f, -1.2f), 0.10f);
    }

    static Plough BuildPlough(Transform parent, Transform bay)
    {
        var plough = StartImplement<Plough>("Refactor plough", parent, bay, new Vector3(34.5f, 0.06f, bay.position.z), out Transform moving);
        plough.workingVerb = "Refactoring";
        var k = new MeshKit();
        Headstock(k, mOrange);
        k.Mat(mOrange);
        k.Box(new Vector3(0f, 0.84f, -1.95f), new Vector3(4.3f, 0.15f, 0.15f), 0.02f);
        k.Box(new Vector3(0f, 0.84f, -2.55f), new Vector3(4.3f, 0.15f, 0.15f), 0.02f);
        foreach (float x in new[] { -1.9f, -0.95f, 0f, 0.95f, 1.9f }) k.Box(new Vector3(x, 0.84f, -2.25f), new Vector3(0.10f, 0.12f, 0.6f), 0.02f);
        for (int i = 0; i < 9; i++)
        {
            float x = -2f + i * 0.5f, z = i % 2 == 0 ? -1.95f : -2.55f;
            k.Mat(mDark).Bar(new Vector3(x, 0.84f, z), new Vector3(x, 0.30f, z - 0.10f), 0.05f, 0.11f);
            // Curved mouldboard: strips that twist over as they rise.
            Vector3 a0 = default, b0 = default;
            for (int s = 0; s <= 5; s++)
            {
                float u = s / 5f, twist = Mathf.Lerp(-10f, 62f, u * u) * Mathf.Deg2Rad;
                var a = new Vector3(x - 0.12f + 0.05f * u + Mathf.Sin(twist) * 0.10f, -0.06f + u * 0.40f, z + 0.16f - u * 0.10f);
                var b = new Vector3(x + 0.14f + Mathf.Sin(twist) * 0.24f, -0.06f + u * 0.42f, z - 0.24f - u * 0.12f);
                if (s > 0)
                {
                    Vector3 n = Vector3.Cross(b - a, a - a0).normalized;
                    k.Mat(s < 2 ? mSteel : mOrange).Quad(a0, b0, b, a, n);
                    k.Quad(a0 - n * 0.015f, b0 - n * 0.015f, b - n * 0.015f, a - n * 0.015f, -n);
                }
                a0 = a;
                b0 = b;
            }
        }
        k.Mat(mOrange);
        foreach (float s in new[] { -1f, 1f })
        {
            k.Bar(new Vector3(s * 2.05f, 0.84f, -2.55f), new Vector3(s * 2.05f, 0.22f, -3.1f), 0.06f, 0.10f);
            k.Box(new Vector3(s * 2.17f, 0.98f, -2.55f), new Vector3(0.05f, 0.36f, 0.32f), 0.01f);
            k.Mat(mRedGlow).Box(new Vector3(s * 2.17f, 1.08f, -2.72f), new Vector3(0.10f, 0.08f, 0.03f), 0.005f);
            k.Mat(mOrange);
        }
        k.Place("Plough frame", moving);
        // Crumbler roller behind.
        var r = new MeshKit().Mat(mDark).Cyl(new Vector3(-2.03f, 0f, 0f), new Vector3(2.03f, 0f, 0f), 0.035f, 0.035f, 8);
        for (int i = 0; i < 9; i++)
        {
            float a = i * Mathf.PI * 2f / 9f;
            r.Bar(new Vector3(-2.0f, Mathf.Sin(a) * 0.2f, Mathf.Cos(a) * 0.2f), new Vector3(2.0f, Mathf.Sin(a + 0.5f) * 0.2f, Mathf.Cos(a + 0.5f) * 0.2f), 0.028f);
        }
        foreach (float x in new[] { -2f, -1f, 0f, 1f, 2f }) r.Cyl(new Vector3(x - 0.01f, 0f, 0f), new Vector3(x + 0.01f, 0f, 0f), 0.19f, 0.19f, 18);
        r.Place("Crumbler", moving, new Vector3(0f, 0.24f, -3.1f));

        Letter("REFACTOR 9", moving, new Vector3(0f, 0.86f, -2.635f), Quaternion.identity, 0.10f, chalk, 2f);
        var clods = Clods("Soil", plough.transform, new Vector3(0f, 0.12f, -2.7f), new Vector3(4.2f, 0.05f, 0.5f), ClodMesh(), mClod, 130f, 0.10f, 2.2f);
        var dust = Puffs("Soil dust", plough.transform, new Vector3(0f, 0.2f, -3.0f), new Vector3(4.2f, 0.1f, 0.4f), new Color(0.50f, 0.37f, 0.26f, 0.17f), 0.7f, 2.4f, 2.2f, 0.7f);
        var e = dust.emission;
        e.rateOverTime = 20f;
        Set(plough, "workParticles", new[] { clods, dust });
        return plough;
    }

    static Seeder BuildSeeder(Transform parent, Transform bay)
    {
        var seeder = StartImplement<Seeder>("Deploy seeder", parent, bay, new Vector3(34.5f, 0.06f, bay.position.z), out Transform moving);
        seeder.workingVerb = "Deploying";
        var k = new MeshKit();
        Headstock(k, mGreen);
        k.Mat(mGreen).Box(new Vector3(0f, 0.84f, -1.95f), new Vector3(4.3f, 0.16f, 0.16f), 0.02f);
        for (int i = 0; i < 4; i++)
        {
            float x = (i - 1.5f) * 1.1f;
            // Hopper: wide at the top, funnel below, small servers showing at the brim.
            k.Mat(mGreen).Extrude(new[] { new Vector2(-1.85f, 1.12f), new Vector2(-2.45f, 1.12f), new Vector2(-2.62f, 1.62f), new Vector2(-1.68f, 1.62f) }, x - 0.42f, x + 0.42f);
            k.Mat(mCream).Box(new Vector3(x, 1.65f, -2.15f), new Vector3(0.94f, 0.07f, 1.04f), 0.02f);
            k.Mat(mDark).Box(new Vector3(x, 1.67f, -2.15f), new Vector3(0.78f, 0.05f, 0.86f), 0.0f);
            for (int s = 0; s < 6; s++)
            {
                var p = new Vector3(x - 0.24f + s % 3 * 0.24f, 1.74f, -2.36f + s / 3 * 0.40f);
                k.Mat(mGalvanised).Box(p, new Vector3(0.19f, 0.13f, 0.30f), 0.015f, Quaternion.Euler(0f, s * 7f - 15f, 0f));
                k.Mat(s % 2 == 0 ? mLedAmber : mLedGreen).Box(p + new Vector3(0f, 0.01f, -0.155f), new Vector3(0.07f, 0.025f, 0.01f), 0f, Quaternion.Euler(0f, s * 7f - 15f, 0f));
            }
            k.Mat(mDark).Cyl(new Vector3(x, 1.14f, -2.15f), new Vector3(x, 0.72f, -2.3f), 0.20f, 0.09f, 14);
            k.Cyl(new Vector3(x, 0.74f, -2.29f), new Vector3(x, 0.10f, -2.5f), 0.075f, 0.075f, 12);
            // Row unit: arms, opening discs, press wheel.
            k.Mat(mGreen).Bar(new Vector3(x - 0.14f, 0.80f, -1.95f), new Vector3(x - 0.14f, 0.46f, -2.75f), 0.045f, 0.09f);
            k.Bar(new Vector3(x + 0.14f, 0.80f, -1.95f), new Vector3(x + 0.14f, 0.46f, -2.75f), 0.045f, 0.09f);
            foreach (float s in new[] { -1f, 1f })
            {
                k.Mat(mSteel).Cyl(new Vector3(x + s * 0.05f, 0.18f, -2.28f), new Vector3(x + s * 0.062f, 0.18f, -2.28f), 0.22f, 0.22f, 22);
                k.Mat(mTyre).Cyl(new Vector3(x + s * 0.09f - 0.04f, 0.19f, -2.88f), new Vector3(x + s * 0.09f + 0.04f, 0.19f, -2.88f), 0.19f, 0.19f, 20);
            }
            k.Mat(mGreen).Bar(new Vector3(x - 0.14f, 0.47f, -2.75f), new Vector3(x - 0.17f, 0.19f, -2.88f), 0.04f);
            k.Bar(new Vector3(x + 0.14f, 0.47f, -2.75f), new Vector3(x + 0.17f, 0.19f, -2.88f), 0.04f);
        }
        k.Mat(mDark).Box(new Vector3(0f, 1.05f, -2.0f), new Vector3(4.1f, 0.06f, 0.2f), 0.01f);
        k.Place("Seeder frame", moving);
        Letter("DEPLOY 4-ROW", moving, new Vector3(0f, 1.38f, -2.575f), Quaternion.Euler(-18f, 0f, 0f), 0.13f, chalk, 3f);
        var dust = Puffs("Soil dust", seeder.transform, new Vector3(0f, 0.15f, -2.9f), new Vector3(4.0f, 0.1f, 0.3f), new Color(0.50f, 0.37f, 0.26f, 0.13f), 0.6f, 1.9f, 1.8f, 0.5f);
        var e = dust.emission;
        e.rateOverTime = 14f;
        Set(seeder, "workParticles", new[] { dust });
        return seeder;
    }

    static Harvester BuildHarvester(Transform parent, Transform bay)
    {
        float z = bay.position.z;
        var h = StartImplement<Harvester>("Harvester", parent, bay, new Vector3(39.6f, 0.06f, z + 1.9f), out Transform moving);
        h.workingVerb = "Harvesting";
        Set(h, "mountsInFront", true);
        Set(h, "workOffset", 4.3f);
        Set(h, "width", 4.4f);
        Set(h, "raisedHeight", 0.42f);
        Set(h, "raisedTilt", -3f);

        // Header.
        var k = new MeshKit();
        k.Mat(mCream);
        k.Extrude(new[] { new Vector2(3.75f, 0.10f), new Vector2(4.75f, 0.05f), new Vector2(4.75f, 0.09f), new Vector2(3.80f, 0.16f) }, -2.3f, 2.3f);
        k.Extrude(new[] { new Vector2(3.70f, 0.10f), new Vector2(3.78f, 0.10f), new Vector2(3.66f, 1.15f), new Vector2(3.58f, 1.15f) }, -2.3f, 2.3f);
        k.Mat(mDark).Box(new Vector3(0f, 1.17f, 3.62f), new Vector3(4.6f, 0.12f, 0.14f), 0.02f);
        k.Mat(mSteel).Cyl(new Vector3(-2.25f, 0.32f, 4.02f), new Vector3(2.25f, 0.32f, 4.02f), 0.09f, 0.09f, 14);
        for (int i = 0; i < 34; i++)
        {
            // Auger flights that feed towards the middle.
            float x = -2.2f + i * 0.133f;
            k.Cyl(new Vector3(x, 0.32f, 4.02f), new Vector3(x + 0.02f, 0.32f, 4.02f), 0.21f, 0.21f, 12);
        }
        for (int i = 0; i < 23; i++) k.Bar(new Vector3(-2.2f + i * 0.2f, 0.07f, 4.72f), new Vector3(-2.2f + i * 0.2f, 0.06f, 4.95f), 0.035f, 0.02f);
        foreach (float s in new[] { -1f, 1f })
        {
            k.Mat(mOrange).Extrude(new[] { new Vector2(3.6f, 0.05f), new Vector2(4.85f, 0.03f), new Vector2(5.3f, 0.10f), new Vector2(4.6f, 0.70f), new Vector2(3.6f, 1.12f) }, s * 2.32f - 0.05f, s * 2.32f + 0.05f);
            k.Mat(mDark).Bar(new Vector3(s * 2.22f, 1.1f, 3.65f), new Vector3(s * 2.22f, 0.95f, 4.40f), 0.07f, 0.10f);
            k.Bar(new Vector3(s * 0.45f, 0.75f, 3.62f), new Vector3(s * 0.32f, 0.75f, 2.95f), 0.10f, 0.14f);
        }
        k.Mat(mOrange).Box(new Vector3(0.78f, 0.78f, 3.42f), new Vector3(0.62f, 0.66f, 0.50f), 0.06f);
        k.Place("Header", moving);
        Letter("HARVEST 440", moving, new Vector3(-0.9f, 0.74f, 3.60f), Quaternion.identity, 0.15f, ink, 3f);

        Transform reelPivot = Empty("Reel", moving, new Vector3(0f, 0.95f, 4.40f));
        var r = new MeshKit().Mat(mDark).Cyl(new Vector3(-2.2f, 0f, 0f), new Vector3(2.2f, 0f, 0f), 0.05f, 0.05f, 10);
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.PI / 3f;
            var o = new Vector3(0f, Mathf.Sin(a), Mathf.Cos(a)) * 0.5f;
            r.Mat(mOrange).Bar(o + Vector3.left * 2.18f, o + Vector3.right * 2.18f, 0.05f);
            foreach (float x in new[] { -2.15f, 0f, 2.15f }) r.Mat(mDark).Bar(new Vector3(x, 0f, 0f), new Vector3(x, o.y, o.z), 0.03f);
            r.Mat(mSteel);
            for (int t = 0; t < 15; t++) r.Bar(o + Vector3.right * (-2.1f + t * 0.3f), o * 1.26f + Vector3.right * (-2.1f + t * 0.3f), 0.015f);
        }
        r.Place("Reel bats", reelPivot);

        // Chute: up the right side of the bonnet, over the cab and down into the trailer.
        var c = new MeshKit().Mat(mGalvanised);
        Vector3[] path = MeshKit.Curve(6, new Vector3(0.80f, 0.95f, 3.40f), new Vector3(1.18f, 1.75f, 3.0f), new Vector3(1.26f, 2.75f, 1.9f), new Vector3(1.10f, 3.40f, 0.3f), new Vector3(0.65f, 3.55f, -1.2f), new Vector3(0.22f, 3.35f, -2.3f), new Vector3(0.08f, 2.95f, -2.75f));
        c.Tube(path, 0.23f, 16);
        c.Mat(mOrange);
        for (int i = 3; i < path.Length; i += 6)
        {
            Vector3 d = (path[Mathf.Min(i + 1, path.Length - 1)] - path[i - 1]).normalized;
            c.Cyl(path[i] - d * 0.04f, path[i] + d * 0.04f, 0.27f, 0.27f, 16);
        }
        c.Mat(mDark).Cyl(path[path.Length - 1], path[path.Length - 1] + new Vector3(-0.01f, -0.12f, -0.1f), 0.24f, 0.30f, 16, false);
        c.Bar(new Vector3(0.85f, 1.2f, 0.95f), new Vector3(1.2f, 3.1f, 1.05f), 0.06f);
        c.Place("Chute", h.transform);

        // Trailer.
        Transform trailer = Empty("Trailer", parent, new Vector3(39.4f, 0.06f, z - 2.3f), -90f);
        var f = new MeshKit().Mat(mDark);
        foreach (float s in new[] { -0.5f, 0.5f })
        {
            f.Box(new Vector3(s, 0.86f, 0.2f), new Vector3(0.12f, 0.18f, 4.4f), 0.02f);
            f.Bar(new Vector3(s, 0.80f, 2.3f), new Vector3(0f, 0.55f, 3.85f), 0.10f, 0.12f);
        }
        f.Cyl(new Vector3(0f, 0.55f, 3.75f), new Vector3(0f, 0.55f, 3.95f), 0.10f, 0.10f, 12);
        foreach (float a in new[] { -0.62f, 0.62f }) f.Cyl(new Vector3(-1.0f, 0.5f, a), new Vector3(1.0f, 0.5f, a), 0.07f, 0.07f, 10);
        f.Mat(mSteel).Cyl(new Vector3(0f, 0.75f, 1.9f), new Vector3(0f, 1.0f, 1.0f), 0.08f, 0.08f, 10);
        f.Place("Trailer frame", trailer);
        var wheelKit = new MeshKit();
        Wheel(wheelKit, 0.5f, 0.36f, 18, 0.28f);
        Mesh wheelMesh = wheelKit.Build("Trailer wheel");
        var wheels = new List<Transform>();
        foreach (float a in new[] { -0.62f, 0.62f })
            foreach (float s in new[] { -0.98f, 0.98f })
                wheels.Add(MeshKit.Place("Trailer wheel", wheelMesh, wheelKit.Materials, trailer, new Vector3(s, 0.5f, a)).transform);

        Transform bed = Empty("Bed", trailer, new Vector3(0f, 1.08f, -2.15f));
        var t2 = new MeshKit().Mat(mGreen);
        t2.Box(new Vector3(0f, 0f, 2.2f), new Vector3(2.40f, 0.10f, 4.5f), 0.02f);
        foreach (float s in new[] { -1f, 1f })
        {
            t2.Mat(mGreen).Box(new Vector3(s * 1.17f, 0.62f, 2.2f), new Vector3(0.06f, 1.20f, 4.5f), 0.015f);
            for (int i = 0; i < 7; i++) t2.Box(new Vector3(s * 1.22f, 0.62f, 0.12f + i * 0.69f), new Vector3(0.07f, 1.22f, 0.10f), 0.015f);
            t2.Mat(mCream).Box(new Vector3(s * 1.19f, 1.25f, 2.2f), new Vector3(0.13f, 0.08f, 4.55f), 0.02f);
        }
        t2.Mat(mGreen).Box(new Vector3(0f, 0.68f, 4.42f), new Vector3(2.40f, 1.34f, 0.07f), 0.02f);
        t2.Box(new Vector3(0f, 0.17f, -0.02f), new Vector3(2.34f, 0.28f, 0.06f), 0.015f);
        t2.Mat(mRedGlow).Box(new Vector3(-0.95f, 0.02f, -0.07f), new Vector3(0.20f, 0.08f, 0.03f), 0.005f);
        t2.Box(new Vector3(0.95f, 0.02f, -0.07f), new Vector3(0.20f, 0.08f, 0.03f), 0.005f);
        t2.Place("Trailer bed", bed);
        Letter("LOAD BALANCER", bed, new Vector3(-1.262f, 0.70f, 2.2f), Quaternion.Euler(0f, 90f, 0f), 0.24f, chalk, 4f);
        Letter("LOAD BALANCER", bed, new Vector3(1.262f, 0.70f, 2.2f), Quaternion.Euler(0f, -90f, 0f), 0.24f, chalk, 4f);

        var dust = Puffs("Chaff", h.transform, new Vector3(0f, 0.4f, 4.2f), new Vector3(4.2f, 0.2f, 0.5f), new Color(0.78f, 0.66f, 0.46f, 0.12f), 0.5f, 1.9f, 1.5f, 0.8f);
        var e = dust.emission;
        e.rateOverTime = 16f;
        Set(h, "workParticles", new[] { dust });
        Set(h, "reel", reelPivot);
        Set(h, "intake", Empty("Intake", moving, new Vector3(0.78f, 0.55f, 3.75f)));
        Set(h, "spout", Empty("Spout", h.transform, new Vector3(0.06f, 2.85f, -2.85f)));
        Set(h, "trailer", trailer);
        Set(h, "bed", bed);
        Set(h, "trailerWheels", wheels.ToArray());
        return h;
    }

    // ------------------------------------------------------------------ crop, bugs, junk

    /// <summary>A half-size server rack. Alpha below 0.5 marks LEDs for the shader; uv.x = 1 rides on top as it grows.</summary>
    static Mesh RackMesh()
    {
        const float h = 1.25f, w = 0.50f, d = 0.44f;
        var frame = new Color(0.16f, 0.18f, 0.20f, 1f);
        var casing = new Color(0.52f, 0.55f, 0.58f, 1f);
        var random = new System.Random(3);
        var k = new MeshKit().Mat(mRack);
        k.FixedUv = Vector2.zero;
        k.Tint = frame;
        foreach (float x in new[] { -1f, 1f })
            foreach (float z in new[] { -1f, 1f })
                k.Box(new Vector3(x * (w - 0.04f) * 0.5f, h * 0.5f, z * (d - 0.04f) * 0.5f), new Vector3(0.045f, h, 0.045f), 0f);
        k.Box(new Vector3(0f, 0.04f, 0f), new Vector3(w + 0.06f, 0.09f, d + 0.06f), 0.012f);
        const int units = 7;
        for (int u = 0; u < units; u++)
        {
            float y = 0.10f + (u + 0.5f) * (h - 0.14f) / units;
            k.FixedUv = Vector2.zero;
            k.Tint = casing * (0.86f + 0.14f * (u % 3)) + new Color(0, 0, 0, 1f);
            k.Box(new Vector3(0f, y, 0f), new Vector3(w - 0.03f, 0.132f, d - 0.02f), 0.008f);
            foreach (float s in new[] { -1f, 1f })
            {
                float z = s * (d * 0.5f - 0.008f);
                k.FixedUv = Vector2.zero;
                k.Tint = new Color(0.07f, 0.08f, 0.09f, 1f);
                k.Box(new Vector3(0f, y, z), new Vector3(w - 0.08f, 0.092f, 0.006f), 0f);
                k.Tint = casing * 0.7f + new Color(0, 0, 0, 1f);
                for (int g = 0; g < 3; g++) k.Box(new Vector3(-0.13f + g * 0.075f, y, z + s * 0.004f), new Vector3(0.055f, 0.06f, 0.006f), 0f);
                k.Tint = new Color(1f, 1f, 1f, 0f);
                for (int l = 0; l < 3; l++)
                {
                    k.FixedUv = new Vector2(0f, (float)random.NextDouble());
                    k.Box(new Vector3(0.10f + l * 0.042f, y + 0.018f, z + s * 0.006f), new Vector3(0.026f, 0.032f, 0.008f), 0f);
                }
                k.FixedUv = new Vector2(0f, (float)random.NextDouble());
                k.Box(new Vector3(0.142f, y - 0.026f, z + s * 0.006f), new Vector3(0.11f, 0.014f, 0.008f), 0f);
            }
        }
        // Lid, which stays on top while the rack grows, and a cable down the side.
        k.FixedUv = new Vector2(1f, 0f);
        k.Tint = new Color(0.34f, 0.37f, 0.40f, 1f);
        k.Box(new Vector3(0f, h + 0.015f, 0f), new Vector3(w + 0.03f, 0.05f, d + 0.03f), 0.012f);
        k.FixedUv = Vector2.zero;
        k.Tint = new Color(0.12f, 0.30f, 0.55f, 1f);
        k.Tube(MeshKit.Curve(3, new Vector3(0.262f, h * 0.9f, 0.06f), new Vector3(0.30f, h * 0.5f, 0.02f), new Vector3(0.27f, 0.12f, 0.08f), new Vector3(0.42f, 0.01f, 0.16f)), 0.012f, 5);
        return k.Build("Server rack");
    }

    static BugSwarm BuildBugs(RackCrop crop, TractorController tractor)
    {
        var swarm = new GameObject("Bugs").AddComponent<BugSwarm>();
        var k = new MeshKit();
        k.Mat(mShell).Ellipsoid(new Vector3(0f, 0.17f, -0.03f), new Vector3(0.18f, 0.14f, 0.25f), 10, 18);
        k.Mat(mDark).Ellipsoid(new Vector3(0f, 0.15f, 0.24f), new Vector3(0.11f, 0.09f, 0.10f));
        k.Box(new Vector3(0f, 0.305f, -0.05f), new Vector3(0.012f, 0.012f, 0.40f), 0f);
        foreach (var s in new[] { new Vector3(0.09f, 0.275f, 0.06f), new Vector3(-0.09f, 0.275f, 0.06f), new Vector3(0.10f, 0.265f, -0.12f), new Vector3(-0.10f, 0.265f, -0.12f) })
            k.Ellipsoid(s, new Vector3(0.038f, 0.02f, 0.045f), 6, 10);
        foreach (float s in new[] { -1f, 1f })
        {
            for (int i = 0; i < 3; i++)
            {
                float z = 0.12f - i * 0.14f;
                k.Tube(MeshKit.Curve(3, new Vector3(s * 0.12f, 0.12f, z), new Vector3(s * 0.25f, 0.20f, z * 1.4f), new Vector3(s * 0.31f, 0.0f, z * 1.9f)), 0.013f, 5);
            }
            k.Tube(MeshKit.Curve(3, new Vector3(s * 0.04f, 0.20f, 0.30f), new Vector3(s * 0.09f, 0.32f, 0.40f), new Vector3(s * 0.15f, 0.33f, 0.50f)), 0.008f, 5);
        }
        // A small red lozenge above it, so it can be found across the field.
        k.Mat(mRedGlow).Cyl(new Vector3(0f, 0.78f, 0f), new Vector3(0f, 0.92f, 0f), 0.005f, 0.10f, 4, false).Cyl(new Vector3(0f, 0.92f, 0f), new Vector3(0f, 1.06f, 0f), 0.10f, 0.005f, 4, false);
        Mesh mesh = k.Build("Bug");
        var bodies = new Transform[5];
        for (int i = 0; i < bodies.Length; i++) bodies[i] = MeshKit.Place("Bug " + (i + 1), mesh, k.Materials, swarm.transform).transform;
        Set(swarm, "crop", crop);
        Set(swarm, "tractor", tractor);
        Set(swarm, "bugBodies", bodies);
        return swarm;
    }

    /// <summary>What was left behind in the weeds.</summary>
    static void BuildJunk(FieldGrid field, TractorController tractor)
    {
        Transform t = Empty("Legacy junk", world);
        string[] notes = { "// TODO: remove\n(2011)", "DO NOT TOUCH", "temp_fix_FINAL_v2", "here be globals", "works.\nno idea why", "deprecated\nsince v1.2", "utils_old_2", "ask Dave", "if (true)", "legacy/legacy" };
        Vector2[] at = { new Vector2(17f, -6.2f), new Vector2(11.5f, 2f), new Vector2(14.5f, 7.5f), new Vector2(4f, -8f), new Vector2(2f, 4.5f), new Vector2(-4f, -2f), new Vector2(-7f, 7.8f), new Vector2(-11f, -6.5f), new Vector2(-14.5f, 2.6f), new Vector2(8f, -3.4f) };
        var post = new MeshKit();
        post.Mat(mOldWood).Box(new Vector3(0f, 0.55f, 0.03f), new Vector3(0.08f, 1.2f, 0.06f), 0.01f);
        post.Mat(mWhiteWood).Box(new Vector3(0f, 1.08f, 0f), new Vector3(1.35f, 0.50f, 0.035f), 0.01f);
        Mesh board = post.Build("Junk sign");
        for (int i = 0; i < notes.Length; i++)
        {
            // Most face the lane, where the player first sees them.
            GameObject s = MeshKit.Place("Sign: " + notes[i].Split('\n')[0], board, post.Materials, t, new Vector3(at[i].x, 0f, at[i].y), Quaternion.Euler(i * 17 % 7 - 3, -90f + (i * 37 % 50) - 25f, i * 23 % 11 - 5));
            Letter(notes[i], s.transform, new Vector3(0f, 1.08f, -0.022f), Quaternion.identity, notes[i].Contains("\n") ? 0.13f : 0.15f, ink, 1.3f).enableAutoSizing = false;
            AddJunk(s, field, tractor, true);
        }
        var box = new MeshKit();
        box.Mat(mBeige).Box(new Vector3(0f, 0.09f, 0f), new Vector3(0.46f, 0.18f, 0.44f), 0.015f);
        box.Box(new Vector3(0f, 0.40f, 0.02f), new Vector3(0.42f, 0.40f, 0.36f), 0.03f);
        box.Box(new Vector3(0f, 0.40f, 0.24f), new Vector3(0.28f, 0.28f, 0.14f), 0.04f);
        box.Mat(mBlackGlass).Box(new Vector3(0f, 0.42f, -0.165f), new Vector3(0.32f, 0.27f, 0.02f), 0.01f);
        box.Mat(mDark).Box(new Vector3(0.10f, 0.10f, -0.222f), new Vector3(0.16f, 0.025f, 0.01f), 0f);
        Mesh computer = box.Build("Old computer");
        Vector2[] spots = { new Vector2(18f, 1f), new Vector2(13f, -7.8f), new Vector2(6.5f, 7f), new Vector2(-1f, -6f), new Vector2(-9.5f, 1f), new Vector2(-16f, -3f), new Vector2(18.4f, 6f), new Vector2(18.6f, -3f) };
        for (int i = 0; i < spots.Length; i++)
        {
            GameObject g = MeshKit.Place("Old computer", computer, box.Materials, t, new Vector3(spots[i].x, 0.02f, spots[i].y), Quaternion.Euler(i * 29 % 13 - 6, -90f + i * 47 % 90 - 45, i * 31 % 15 - 7));
            g.transform.localScale = Vector3.one * 1.35f;
            AddJunk(g, field, tractor, false);
        }
    }

    static void AddJunk(GameObject go, FieldGrid field, TractorController tractor, bool topples)
    {
        var j = go.AddComponent<LegacyJunk>();
        Set(j, "field", field);
        Set(j, "tractor", tractor);
        Set(j, "topples", topples);
    }
}
