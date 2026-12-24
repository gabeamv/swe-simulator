using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The player with pistol, torch and tablet, and the two kinds of gunmen (saved as prefabs in Assets/Generated).
public static partial class SceneBuilder
{
    static void BuildPlayer()
    {
        var go = new GameObject("Player") { layer = PlayerLayer };
        go.transform.SetPositionAndRotation(V(-3.3f, Cellar, -0.2f), Quaternion.Euler(0, 180, 0));
        var body = go.AddComponent<CharacterController>();
        body.height = 1.7f; body.radius = 0.24f; body.center = V(0, 0.87f, 0); body.stepOffset = 0.2f; body.slopeLimit = 50;
        player = go.AddComponent<PlayerController>();
        player.game = game;
        game.player = player;

        var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        cam.transform.SetPositionAndRotation(go.transform.position + Vector3.up * 1.62f, go.transform.rotation);
        cam.nearClipPlane = 0.03f; cam.farClipPlane = 90; cam.fieldOfView = 66;
        cam.gameObject.AddComponent<AudioListener>();
        var data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true; data.dithering = true;
        data.volumeLayerMask = 1 << 0;
        player.view = cam;

        Transform eye = cam.transform;
        Light torch = Lamp("Torch", eye, V(0.16f, -0.12f, 0.1f), LightType.Spot, new Color(1f, 0.95f, 0.84f), 17, 18, true);
        torch.spotAngle = 58; torch.innerSpotAngle = 22; torch.enabled = false;
        torch.GetComponent<UniversalAdditionalLightData>().renderingLayers = TorchLit;
        player.torch = torch;
        // Just enough light to see your own hands.
        Lamp("Hand light", eye, V(-0.1f, 0.12f, 0.12f), LightType.Point, new Color(0.7f, 0.8f, 1f), 0.035f, 0.9f);

        BuildPistol(eye);
        BuildTablet(eye);
    }

    static Transform Pose(string name, Transform parent, Vector3 pos, Vector3 turn) { Transform t = Group(name, parent, pos); t.localEulerAngles = turn; return t; }

    static void BuildPistol(Transform eye)
    {
        var p = player.gameObject.AddComponent<Pistol>();
        player.pistol = p;
        p.game = game; p.player = player;
        p.hipPose = Pose("Pistol at hip", eye, V(0.17f, -0.17f, 0.42f), V(0, -2, 0));
        p.aimPose = Pose("Pistol aimed", eye, V(0, -0.0915f, 0.36f), Vector3.zero);
        p.loweredPose = Pose("Pistol lowered", eye, V(0.2f, -0.34f, 0.34f), V(38, -12, 8));
        Transform m = Group("Pistol", eye, p.hipPose.localPosition);
        p.model = m;
        // The barrel is at y = 0.04 and the sights at y = 0.0915.
        Transform slide = p.slide = Group("Slide", m, Vector3.zero);
        Box("Slide body", slide, V(0, 0.052f, 0.02f), V(0.027f, 0.034f, 0.19f), "GunMetal", 0.005f);
        for (int i = 0; i < 5; i++) Box("Groove", slide, V(0, 0.052f, -0.066f + i * 0.007f), V(0.0282f, 0.024f, 0.0025f), "Black", 0.0005f);
        Box("Front sight", slide, V(0, 0.077f, 0.105f), V(0.0035f, 0.0165f, 0.007f), "Black", 0.001f);
        Box("Front dot", slide, V(0, 0.082f, 0.1012f), V(0.0022f, 0.0022f, 0.0008f), "LampOn", 0.0003f);
        foreach (int s in new[] { -1, 1 }) Box("Rear sight", slide, V(s * 0.0072f, 0.076f, -0.066f), V(0.0062f, 0.0145f, 0.008f), "Black", 0.001f);
        Cyl("Barrel", m, V(0, 0.052f, 0.105f), 0.0072f, 0.018f, "Black", V(90, 0, 0), 14);
        Box("Frame", m, V(0, 0.026f, 0.025f), V(0.024f, 0.022f, 0.165f), "Black", 0.004f);
        Box("Grip", m, V(0, -0.028f, -0.052f), V(0.026f, 0.105f, 0.046f), "Black", 0.008f, V(14, 0, 0));
        Put("Trigger guard", m, MeshFactory.Tube("trigger guard", 0.003f, 6, V(0, 0.016f, 0.02f), V(0, -0.012f, 0.016f), V(0, -0.016f, -0.008f), V(0, -0.006f, -0.026f)), "Black", Vector3.zero);
        Hand(m, V(0.004f, -0.032f, -0.052f), 1);
        Hand(m, V(-0.018f, -0.046f, -0.030f), -1);
        p.flash = Lamp("Muzzle flash", m, V(0, 0.06f, 0.24f), LightType.Point, new Color(1f, 0.72f, 0.36f), 5, 11);
        p.flash.enabled = false;
        p.smoke = Burst("Smoke", m, "Smoke", 0.05f, 0.14f, 0.5f, 0.8f, -0.03f);
        p.smoke.transform.localPosition = V(0, 0.052f, 0.13f);
        SetLayer(m, InHand);
        SkipTorch(m);
        p.wallDust = Burst("Wall dust", null, "Dust", 0.02f, 0.06f, 1.4f, 0.5f, 0.6f);
        p.hitPuff = Burst("Cloth puff", null, "Smoke", 0.05f, 0.16f, 0.9f, 0.45f, 0.1f);
    }

    static void SkipTorch(Transform t) { foreach (MeshRenderer r in t.GetComponentsInChildren<MeshRenderer>()) r.renderingLayerMask = 1; }

    // A fist and a sleeve that runs off the bottom of the screen.
    static void Hand(Transform parent, Vector3 pos, int side)
    {
        Transform h = Group(side > 0 ? "Right hand" : "Left hand", parent, pos);
        Box("Palm", h, V(side * 0.012f, 0, -0.004f), V(0.034f, 0.082f, 0.05f), "Glove", 0.015f, V(14, 0, 0));
        for (int i = 0; i < 3; i++) Box("Finger", h, V(-side * 0.004f, 0.022f - i * 0.02f, 0.024f - i * 0.004f), V(0.05f, 0.018f, 0.024f), "Glove", 0.0085f);
        Box("Thumb", h, V(-side * 0.014f, 0.034f, 0.0f), V(0.016f, 0.018f, 0.055f), "Glove", 0.0078f);
        Transform arm = Group("Arm", h, V(side * 0.02f, -0.03f, -0.03f));
        arm.localRotation = Quaternion.Euler(-38, -side * 17, 0);
        Put("Cuff", arm, MeshFactory.Cylinder(0.034f, 0.05f, 18, 0.01f), "Sleeve", V(0, 0, 0), V(-90, 0, 0));
        Put("Sleeve", arm, MeshFactory.Lathe("sleeve", 18, new Vector2(0.032f, 0), new Vector2(0.040f, 0.14f), new Vector2(0.046f, 0.42f)), "Sleeve", V(0, 0, -0.03f), V(-90, 0, 0));
    }

    static ParticleSystem Burst(string name, Transform parent, string mat, float smallest, float largest, float speed, float life, float gravity)
    {
        var p = Group(name, parent, Vector3.zero).gameObject.AddComponent<ParticleSystem>();
        var main = p.main;
        main.playOnAwake = false; main.loop = false; main.startLifetime = life; main.startSize = new ParticleSystem.MinMaxCurve(smallest, largest);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.3f, speed); main.simulationSpace = ParticleSystemSimulationSpace.World; main.gravityModifier = gravity;
        var emission = p.emission; emission.enabled = false;
        var shape = p.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 28; shape.radius = 0.01f;
        var over = p.colorOverLifetime; over.enabled = true;
        var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
        over.color = g;
        p.GetComponent<ParticleSystemRenderer>().sharedMaterial = M(mat);
        return p;
    }

    static void BuildTablet(Transform eye)
    {
        var tab = player.gameObject.AddComponent<Tablet>();
        player.tablet = tab;
        tab.game = game; tab.player = player;
        tab.upPose = Pose("Tablet up", eye, V(-0.06f, -0.085f, 0.36f), V(12, -7, 2));
        tab.downPose = Pose("Tablet down", eye, V(-0.16f, -0.42f, 0.3f), V(50, 0, 0));
        Transform m = Group("Tablet", eye, tab.downPose.localPosition);
        tab.model = m;
        Box("Case", m, V(0, 0, 0.006f), V(0.27f, 0.18f, 0.012f), "Black", 0.006f);
        Hand(m, V(-0.135f, -0.045f, 0.0f), -1);
        RectTransform s = WorldScreen("Tablet screen", m, V(0, 0, -0.0012f), 640, 410, 0.252f, Hex("#0c1512"));
        Label("Title", s, 24, 12, 400, 40, "keep.sh  mobile", 27, Hex("#8fb7a0"), default, codeFont);
        tab.motionText = Label("Motion", s, 24, 58, 600, 110, "", 32, Color.white, default, uiBold, true);
        tab.machineText = Label("Machines", s, 24, 176, 600, 230, "", 35, Color.white, default, uiFont);
        tab.machineText.lineSpacing = 12;
        tab.glow = Lamp("Glow", m, V(0, 0, -0.15f), LightType.Point, new Color(0.5f, 0.9f, 0.75f), 0.12f, 1.6f);
        tab.glow.enabled = false;
        SetLayer(m, InHand);
        SkipTorch(m);
        m.gameObject.SetActive(false);
    }

    // ---------- gunmen ----------

    static void BuildPeople()
    {
        player.tablet.machines = new[] { game.machines[0], game.machines[1], game.machines[2], game.machines[3] };
        game.gunmanPrefab = BuildGunman("Gunman", false);
        game.leaderPrefab = BuildGunman("Leader", true);
    }

    static Enemy BuildGunman(string name, bool leader)
    {
        var go = new GameObject(name) { layer = EnemyLayer };
        var agent = go.AddComponent<NavMeshAgent>();
        agent.radius = 0.27f; agent.height = 1.8f; agent.speed = 1.5f; agent.acceleration = 9; agent.angularSpeed = 300; agent.stoppingDistance = 0.3f; agent.autoBraking = true;
        var e = go.AddComponent<Enemy>();
        e.agent = agent; e.leader = leader;
        if (leader) { e.health = 200; e.shotDamage = 22; e.reactionSeconds = 0.8f; e.walkSpeed = 1.6f; e.patience = 14; }

        Transform bodyRoot = Group("Body", go.transform, Vector3.zero);
        if (leader) bodyRoot.localScale = Vector3.one * 1.07f;
        var b = bodyRoot.gameObject.AddComponent<EnemyBody>();
        e.body = b; b.enemy = e;
        string coat = leader ? "CoatLight" : "Coat";

        b.hips = Group("Hips", bodyRoot, V(0, 0.93f, 0));
        Box("Pelvis", b.hips, V(0, 0.02f, 0), V(0.34f, 0.2f, 0.23f), "Trousers", 0.08f);
        Transform Leg(int side, out Transform shin)
        {
            Transform thigh = Group("Leg", b.hips, V(side * 0.095f, -0.03f, 0));
            Put("Thigh", thigh, MeshFactory.Lathe("thigh", 14, new Vector2(0.062f, -0.44f), new Vector2(0.088f, -0.1f), new Vector2(0.09f, 0.02f), new Vector2(0.03f, 0.07f)), "Trousers", Vector3.zero);
            shin = Group("Shin", thigh, V(0, -0.43f, 0));
            Put("Calf", shin, MeshFactory.Lathe("calf", 14, new Vector2(0.052f, -0.38f), new Vector2(0.068f, -0.14f), new Vector2(0.063f, 0.02f), new Vector2(0.02f, 0.05f)), "Trousers", Vector3.zero);
            Box("Boot", shin, V(0, -0.40f, 0.045f), V(0.11f, 0.13f, 0.28f), "SoftBlack", 0.04f);
            return thigh;
        }
        b.legLeft = Leg(-1, out b.shinLeft); b.legRight = Leg(1, out b.shinRight);

        b.chest = Group("Chest", b.hips, V(0, 0.06f, 0));
        Put("Torso", b.chest, MeshFactory.Lathe("torso " + leader, 20, new Vector2(0.24f, leader ? -0.42f : -0.22f), new Vector2(0.20f, 0.05f), new Vector2(0.225f, 0.33f), new Vector2(0.20f, 0.46f), new Vector2(0.09f, 0.54f), new Vector2(0.07f, 0.58f)), coat, Vector3.zero).localScale = V(1, 1, 0.72f);
        Box("Zip", b.chest, V(0, 0.2f, 0.158f), V(0.018f, 0.55f, 0.02f), "Black", 0.004f, V(-3, 0, 0));
        Box("Belt", b.chest, V(0, 0.03f, 0), V(0.41f, 0.05f, 0.3f), "SoftBlack", 0.02f);
        if (leader)
        {
            Box("Vest", b.chest, V(0, 0.27f, 0.13f), V(0.33f, 0.36f, 0.08f), "SoftBlack", 0.03f); Box("Vest back", b.chest, V(0, 0.27f, -0.13f), V(0.33f, 0.36f, 0.08f), "SoftBlack", 0.03f);
            for (int i = -1; i <= 1; i++) Box("Pouch", b.chest, V(i * 0.1f, 0.15f, 0.18f), V(0.08f, 0.12f, 0.04f), "GunMetal", 0.012f);
        }
        else Put("Strap", b.chest, MeshFactory.Tube("strap", 0.017f, 6, V(-0.15f, 0.5f, 0.05f), V(-0.06f, 0.36f, 0.168f), V(0.1f, 0.14f, 0.165f), V(0.2f, 0.02f, 0.05f)), "Trousers", Vector3.zero);

        b.head = Group("Head", b.chest, V(0, 0.60f, 0.01f));
        Put("Hood", b.head, MeshFactory.Lathe("hood", 20, new Vector2(0.10f, -0.05f), new Vector2(0.135f, 0.06f), new Vector2(0.138f, 0.15f), new Vector2(0.11f, 0.24f), new Vector2(0.05f, 0.285f), new Vector2(0.001f, 0.292f)), coat, V(0, 0, -0.015f)).localScale = V(0.95f, 1, 1.05f);
        // A rough, carved mask: deep eyes under a brow, a nose ridge, a thin mouth and an old crack.
        Put("Mask", b.head, MeshFactory.Lathe("mask", 24, new Vector2(0.001f, -0.03f), new Vector2(0.055f, -0.01f), new Vector2(0.092f, 0.07f), new Vector2(0.097f, 0.14f), new Vector2(0.075f, 0.2f), new Vector2(0.001f, 0.225f)), leader ? "LeaderMask" : "Mask", V(0, 0, 0.062f)).localScale = V(1, 1, 0.92f);
        foreach (int s in new[] { -1, 1 }) Box("Eye", b.head, V(s * 0.037f, 0.125f, 0.142f), V(0.042f, 0.022f, 0.022f), "Pit", 0.009f, V(0, s * 20, s * 12));
        string face = leader ? "LeaderMask" : "Mask";
        foreach (int s in new[] { -1, 1 }) Box("Brow", b.head, V(s * 0.037f, 0.146f, 0.146f), V(0.056f, 0.012f, 0.026f), face, 0.005f, V(0, s * 20, s * 16));
        Box("Nose", b.head, V(0, 0.098f, 0.150f), V(0.017f, 0.055f, 0.026f), face, 0.007f, V(-8, 0, 0));
        Box("Mouth", b.head, V(0, 0.045f, 0.131f), V(0.052f, 0.007f, 0.016f), "Pit", 0.003f, V(18, 0, 0));
        foreach (int s in new[] { -1, 1 }) Box("Cheek cut", b.head, V(s * 0.047f, 0.075f, 0.134f), V(0.005f, 0.045f, 0.014f), "Black", 0.002f, V(4, s * 28, s * 16));
        Put("Crack", b.head, MeshFactory.Tube("mask crack", 0.0022f, 4, V(0.012f, 0.218f, 0.108f), V(0.022f, 0.195f, 0.133f), V(0.014f, 0.178f, 0.143f), V(0.024f, 0.160f, 0.149f)), "Black", Vector3.zero);
        b.eyes = Group("Eyes", b.head, V(0, 0.12f, 0.12f));

        Transform Arm(int side)
        {
            Transform a = Group(side < 0 ? "Left arm" : "Right arm", b.chest, V(side * 0.235f, 0.42f, 0));
            Put("Upper", a, MeshFactory.Lathe("upper arm", 14, new Vector2(0.050f, -0.30f), new Vector2(0.066f, -0.08f), new Vector2(0.070f, 0.02f), new Vector2(0.025f, 0.075f)), coat, Vector3.zero);
            Put("Lower", a, MeshFactory.Lathe("lower arm", 14, new Vector2(0.040f, -0.56f), new Vector2(0.050f, -0.4f), new Vector2(0.051f, -0.28f), new Vector2(0.02f, -0.25f)), coat, Vector3.zero);
            Box("Glove", a, V(0, -0.6f, 0), V(0.075f, 0.1f, 0.08f), "Black", 0.03f);
            return a;
        }
        b.armLeft = Arm(-1); b.armRight = Arm(1);
        // Pistol in the right hand, torch in the left. "Down the arm" is -y, so it points forward when the arm comes up.
        Box("Pistol", b.armRight, V(0, -0.69f, -0.045f), V(0.03f, 0.19f, 0.036f), "GunMetal", 0.006f);
        Box("Grip", b.armRight, V(0, -0.62f, 0.01f), V(0.028f, 0.045f, 0.1f), "Black", 0.008f);
        e.muzzle = Group("Muzzle", b.armRight, V(0, -0.8f, -0.045f));
        e.muzzle.localRotation = Quaternion.Euler(90, 0, 0);
        Cyl("Torch body", b.armLeft, V(0, -0.76f, 0), 0.02f, 0.17f, "SoftBlack", default, 14);
        Put("Torch glass", b.armLeft, MeshFactory.Cylinder(0.021f, 0.006f, 14), "Bulb", V(0, -0.765f, 0), default, false);
        e.torch = Lamp("Torch light", b.armLeft, V(0, -0.8f, 0), LightType.Spot, leader ? new Color(1f, 0.82f, 0.6f) : new Color(0.93f, 0.96f, 1f), 24, 18, true);
        e.torch.transform.localRotation = Quaternion.Euler(90, 0, 0);
        e.torch.spotAngle = 46; e.torch.innerSpotAngle = 14;
        // A little spill from the torch, so his mask can be made out in the dark.
        Lamp("Torch spill", b.chest, V(0, 0.35f, 0.75f), LightType.Point, new Color(0.9f, 0.94f, 1f), 0.10f, 1.5f).transform.SetParent(e.torch.transform.parent, true);
        e.muzzleFlash = Lamp("Muzzle flash", e.muzzle, V(0, 0, 0.1f), LightType.Point, new Color(1f, 0.72f, 0.36f), 10, 9);
        e.muzzleFlash.enabled = false;
        e.tracer = go.AddComponent<LineRenderer>();
        e.tracer.sharedMaterial = M("Tracer"); e.tracer.startWidth = 0.012f; e.tracer.endWidth = 0.03f; e.tracer.positionCount = 2; e.tracer.enabled = false; e.tracer.shadowCastingMode = ShadowCastingMode.Off;

        // Hit boxes.
        void Hit(Transform on, Vector3 centre, Vector3 size, bool head)
        {
            Transform h = Group(head ? "Head hit box" : "Hit box", on, centre);
            h.gameObject.AddComponent<BoxCollider>().size = size;
            var part = h.gameObject.AddComponent<EnemyPart>(); part.enemy = e; part.head = head;
        }
        Hit(b.head, V(0, 0.11f, 0.03f), V(0.25f, 0.3f, 0.29f), true);
        Hit(b.chest, V(0, 0.22f, 0), V(0.52f, 0.62f, 0.34f), false);
        Hit(b.hips, V(0, -0.45f, 0), V(0.36f, 0.85f, 0.32f), false);
        SetLayer(go.transform, EnemyLayer);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, "Assets/Generated/" + name + ".prefab");
        Object.DestroyImmediate(go);
        return prefab.GetComponent<Enemy>();
    }
}
