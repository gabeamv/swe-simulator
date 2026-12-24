using UnityEngine;
using UnityEngine.AI;

// The gunman (one hidden template that the game copies) and the pistol in the player's hands.
public static partial class SceneBuilder
{
    static Gunman BuildGunman()
    {
        Transform g = Group("Gunman template", null, V(0, 0, -30));
        var man = g.gameObject.AddComponent<Gunman>();
        var agent = g.GetComponent<NavMeshAgent>();
        agent.radius = 0.24f; agent.height = 1.8f; agent.angularSpeed = 420; agent.acceleration = 12; agent.enabled = false;
        var look = man.look = g.gameObject.AddComponent<GunmanLook>();

        Transform root = look.root = Group("Root", g, Vector3.zero);
        Transform torso = look.torso = Group("Torso", root, V(0, 0.93f, 0));
        Box("Hips", root, V(0, 0.93f, 0), V(0.33f, 0.2f, 0.22f), "GangTrousers", 0.07f);
        Box("Chest", torso, V(0, 0.33f, 0), V(0.45f, 0.5f, 0.27f), "GangCoat", 0.1f); Box("Coat tail", torso, V(0, 0.0f, -0.01f), V(0.4f, 0.34f, 0.27f), "GangCoat", 0.07f);
        Box("Belt", torso, V(0, 0.09f, 0), V(0.42f, 0.05f, 0.285f), "Black", 0.02f); Box("Strap", torso, V(0, 0.33f, 0.012f), V(0.05f, 0.5f, 0.27f), "Black", 0.02f, V(0, 0, 32));

        // A dark hood around a plain pale mask, the mark of the Tollmen.
        Transform head = look.head = Group("Head", torso, V(0, 0.62f, 0.01f));
        Put("Hood", head, MeshFactory.Lathe("hood", 24, V2(0.15f, -0.08f), V2(0.145f, 0.02f), V2(0.14f, 0.12f), V2(0.115f, 0.2f), V2(0.06f, 0.25f), V2(0, 0.262f)), "GangCoat", V(0, 0, -0.015f));
        Transform mask = Box("Mask", head, V(0, 0.07f, 0.095f), V(0.175f, 0.235f, 0.1f), "Mask", 0.048f);
        foreach (float x in new[] { -0.038f, 0.038f }) Box("Eye", mask, V(x, 0.03f, 0.047f), V(0.036f, 0.016f, 0.01f), "Black", 0.004f, V(0, 0, x > 0 ? 10 : -10));
        Box("Toll mark", mask, V(0, -0.055f, 0.0475f), V(0.012f, 0.085f, 0.008f), "Red", 0.002f);

        look.leftThigh = Leg(root, -0.095f, out look.leftShin); look.rightThigh = Leg(root, 0.095f, out look.rightShin);
        look.leftArm = Arm(torso, -0.265f); look.rightArm = Arm(torso, 0.265f);

        // Torch in the left hand, pistol in the right. An arm hangs down, so "forward" is down the arm (-y).
        Transform torch = Group("Torch", look.leftArm, V(0, -0.66f, 0.02f)); torch.localRotation = Quaternion.Euler(90, 0, 0);
        Put("Tube", torch, MeshFactory.Cylinder(0.02f, 0.16f, 14), "Black", V(0, 0, -0.08f), V(90, 0, 0)); Put("Glass", torch, MeshFactory.Cylinder(0.021f, 0.006f, 14), "TorchGlow", V(0, 0, 0.081f), V(90, 0, 0), false);
        man.torch = Lamp("Beam", torch, V(0, 0, 0.1f), LightType.Spot, new Color(0.93f, 0.96f, 1f), 26f, 13f, true);
        man.torch.spotAngle = 44; man.torch.innerSpotAngle = 14;
        man.torch.transform.localRotation = Quaternion.Euler(2, -4, 0);
        Lamp("Spill", torch, V(0, 0.05f, 0.05f), LightType.Point, new Color(0.9f, 0.95f, 1f), 0.10f, 1.6f);

        Transform gun = Group("Pistol", look.rightArm, V(0, -0.64f, 0.02f)); gun.localRotation = Quaternion.Euler(90, 0, 0);
        Box("Slide", gun, V(0, 0.045f, 0.06f), V(0.03f, 0.035f, 0.2f), "GunMetal", 0.005f); Box("Grip", gun, V(0, -0.02f, -0.01f), V(0.028f, 0.11f, 0.045f), "Black", 0.008f, V(14, 0, 0));
        look.muzzleFlash = Put("Flash", gun, MeshFactory.Lathe("flash cone", 10, V2(0.01f, 0), V2(0.06f, 0.09f), V2(0, 0.2f)), "Flash", V(0, 0.045f, 0.17f), V(90, 0, 0), false).gameObject;
        look.muzzleLight = Lamp("Flash light", gun, V(0, 0.08f, 0.3f), LightType.Point, new Color(1f, 0.75f, 0.4f), 1.6f, 7f);

        // What bullets hit.
        g.gameObject.layer = GunmanLayer;
        Transform hc = Group("Head hit area", head, V(0, 0.09f, 0.02f)); hc.gameObject.layer = GunmanLayer;
        var hs = hc.gameObject.AddComponent<SphereCollider>(); hs.radius = 0.16f; man.headCollider = hs;
        Transform bc = Group("Body hit area", torso, V(0, 0.2f, 0)); bc.gameObject.layer = GunmanLayer;
        var bs = bc.gameObject.AddComponent<BoxCollider>(); bs.size = V(0.5f, 0.64f, 0.32f);
        Transform lc = Group("Legs hit area", root, V(0, 0.45f, 0)); lc.gameObject.layer = GunmanLayer;
        var ls = lc.gameObject.AddComponent<BoxCollider>(); ls.size = V(0.36f, 0.9f, 0.26f);
        man.bodyColliders = new Collider[] { bs, ls };

        man.eyes = Group("Eyes", g, V(0, 1.62f, 0.12f));
        man.feet = Speaker(g, V(0, 0.1f, 0), 1.3f, 17); man.feet.gameObject.name = "Feet"; man.feetMuffle = man.feet.gameObject.AddComponent<AudioLowPassFilter>();
        man.voice = Speaker(g, V(0, 1.5f, 0), 1.8f, 24); man.voice.gameObject.name = "Voice"; man.voiceMuffle = man.voice.gameObject.AddComponent<AudioLowPassFilter>();
        man.body = g.gameObject.AddComponent<SearchableBody>();
        man.body.game = game; man.body.focusPoint = Group("Pockets", torso, V(0, 0.1f, 0.1f));
        g.gameObject.SetActive(false);
        return man;
    }

    static Transform Leg(Transform root, float x, out Transform shin)
    {
        Transform thigh = Group(x < 0 ? "Left thigh" : "Right thigh", root, V(x, 0.92f, 0));
        Box("Upper", thigh, V(0, -0.21f, 0), V(0.155f, 0.47f, 0.175f), "GangTrousers", 0.06f);
        shin = Group("Shin", thigh, V(0, -0.44f, 0));
        Box("Lower", shin, V(0, -0.2f, 0), V(0.125f, 0.45f, 0.14f), "GangTrousers", 0.05f); Box("Boot", shin, V(0, -0.42f, 0.045f), V(0.115f, 0.115f, 0.28f), "Black", 0.04f);
        return thigh;
    }

    static Transform Arm(Transform torso, float x)
    {
        Transform arm = Group(x < 0 ? "Left arm" : "Right arm", torso, V(x, 0.51f, 0));
        Box("Upper", arm, V(0, -0.13f, 0), V(0.135f, 0.32f, 0.145f), "GangCoat", 0.06f); Box("Lower", arm, V(x < 0 ? 0.02f : -0.02f, -0.4f, 0.01f), V(0.11f, 0.33f, 0.115f), "GangCoat", 0.05f); Box("Glove", arm, V(x < 0 ? 0.02f : -0.02f, -0.6f, 0.015f), V(0.085f, 0.12f, 0.095f), "Black", 0.035f);
        return arm;
    }

    static Pistol BuildPistol()
    {
        Transform eye = player.view.transform;
        var p = player.gameObject.AddComponent<Pistol>();
        p.game = game;
        Transform m = p.model = Group("Pistol", eye, V(0.13f, -0.14f, 0.33f));
        p.hipPose = Group("Pose: hip", eye, V(0.115f, -0.135f, 0.33f)); p.hipPose.localRotation = Quaternion.Euler(-1, -4, 0);
        p.aimPose = Group("Pose: aiming", eye, V(0, -0.0675f, 0.29f));
        p.loweredPose = Group("Pose: lowered", eye, V(0.16f, -0.38f, 0.2f)); p.loweredPose.localRotation = Quaternion.Euler(45, -10, 0);

        // Frame, grip and trigger.
        Box("Frame", m, V(0, 0.018f, 0.045f), V(0.024f, 0.022f, 0.15f), "Black", 0.004f); Box("Grip", m, V(0, -0.045f, -0.02f), V(0.027f, 0.11f, 0.05f), "SoftBlack", 0.009f, V(14, 0, 0));
        Box("Guard", m, V(0, -0.022f, 0.045f), V(0.008f, 0.005f, 0.055f), "Black", 0.002f); Box("Guard front", m, V(0, -0.006f, 0.07f), V(0.008f, 0.032f, 0.006f), "Black", 0.002f); Box("Trigger", m, V(0, -0.004f, 0.04f), V(0.006f, 0.022f, 0.006f), "Steel", 0.002f, V(-12, 0, 0));
        p.magazine = Group("Magazine", m, Vector3.zero); Box("Base", p.magazine, V(0, -0.103f, -0.034f), V(0.026f, 0.012f, 0.052f), "Black", 0.004f, V(14, 0, 0)); Box("Body", p.magazine, V(0, -0.055f, -0.022f), V(0.018f, 0.09f, 0.034f), "GunMetal", 0.004f, V(14, 0, 0));
        // Slide and sights. The rear notch and the front post line up in the middle of the screen when you aim.
        p.slide = Group("Slide", m, Vector3.zero);
        Box("Slide", p.slide, V(0, 0.043f, 0.04f), V(0.027f, 0.030f, 0.185f), "GunMetal", 0.005f); for (int i = 0; i < 6; i++) Box("Groove", p.slide, V(0, 0.043f, -0.040f + i * 0.007f), V(0.0285f, 0.022f, 0.003f), "Black", 0.001f);
        foreach (float x in new[] { -0.0075f, 0.0075f }) { Box("Rear sight", p.slide, V(x, 0.0625f, -0.042f), V(0.0065f, 0.010f, 0.008f), "Black", 0.001f); Box("Dot", p.slide, V(x, 0.0635f, -0.0465f), V(0.0024f, 0.0024f, 0.001f), "SightDot", 0.0004f); }
        Box("Front sight", p.slide, V(0, 0.0625f, 0.122f), V(0.0045f, 0.010f, 0.006f), "Black", 0.001f); Box("Dot", p.slide, V(0, 0.0645f, 0.1185f), V(0.003f, 0.003f, 0.001f), "SightDot", 0.0005f);

        // Hands and sleeves.
        Transform right = Group("Right hand", m, V(0.004f, -0.045f, -0.022f)); right.localRotation = Quaternion.Euler(14, 0, 0);
        Box("Palm", right, V(0.010f, 0, -0.010f), V(0.048f, 0.082f, 0.058f), "Skin", 0.018f);
        for (int i = 0; i < 3; i++) Box("Finger", right, V(-0.004f, 0.018f - i * 0.021f, 0.030f), V(0.050f, 0.019f, 0.026f), "Skin", 0.009f);
        Box("Thumb", right, V(-0.018f, 0.036f, 0.002f), V(0.018f, 0.018f, 0.058f), "Skin", 0.008f); Box("Index", right, V(0.016f, 0.044f, 0.048f), V(0.015f, 0.016f, 0.062f), "Skin", 0.007f, V(8, 0, 0));
        Put("Sleeve", right, MeshFactory.Lathe("sleeve", 18, V2(0.034f, 0), V2(0.040f, 0.03f), V2(0.052f, 0.34f)), "ChairFabric", V(0.012f, -0.028f, -0.03f), V(-112, -12, 0));
        Transform left = Group("Left hand", m, V(-0.012f, -0.052f, 0.004f)); left.localRotation = Quaternion.Euler(14, 0, 0);
        Box("Palm", left, V(-0.018f, -0.004f, 0.006f), V(0.030f, 0.074f, 0.066f), "Skin", 0.014f); for (int i = 0; i < 3; i++) Box("Finger", left, V(0.012f, 0.010f - i * 0.021f, 0.044f), V(0.062f, 0.019f, 0.022f), "Skin", 0.009f);
        Put("Sleeve", left, MeshFactory.Lathe("sleeve", 18, V2(0.034f, 0), V2(0.040f, 0.03f), V2(0.052f, 0.34f)), "ChairFabric", V(-0.03f, -0.03f, -0.02f), V(-118, 34, 0));

        p.muzzleFlash = Put("Flash", m, MeshFactory.Sheet(0.10f, 0.10f), "Flash", V(0, 0.043f, 0.18f), default, false).gameObject;
        p.muzzleLight = Lamp("Flash light", m, V(0, 0.06f, 0.35f), LightType.Point, new Color(1f, 0.72f, 0.38f), 4f, 8f);
        foreach (Renderer r in m.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // Used for every shot: a dark hole and a puff of dust.
        Transform hole = Put("Bullet hole template", null, MeshFactory.Sheet(0.05f, 0.05f), "BulletHole", V(0, -5, 0), default, false);
        p.bulletHole = hole.gameObject;
        var dust = Group("Bullet dust", null, V(0, -5, 0)).gameObject.AddComponent<ParticleSystem>();
        var main = dust.main; main.playOnAwake = false; main.loop = false; main.startLifetime = 0.7f; main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.8f); main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.10f); main.simulationSpace = ParticleSystemSimulationSpace.World; main.gravityModifier = 0.15f;
        var e = dust.emission; e.enabled = false;
        var s = dust.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 28; s.radius = 0.01f;
        FadeInOut(dust, 0.7f);
        dust.GetComponent<ParticleSystemRenderer>().sharedMaterial = M("Dust");
        p.dust = dust;

        player.torch = Lamp("Torch", eye, V(-0.15f, -0.12f, 0.1f), LightType.Spot, new Color(1f, 0.93f, 0.8f), 16f, 11f, true);
        player.torch.spotAngle = 46; player.torch.innerSpotAngle = 12;
        player.torch.enabled = false;
        return p;
    }
}
