using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// Builds the whole scene from code: menu Prototype > Rebuild Scene.
/// WARNING: rebuilding replaces Assets/Scenes/Main.unity, so changes made by hand in the scene are lost.
/// This file holds the shared helpers and the overall order. The other SceneBuilder files hold the content: Office, House, Outside, People, Screens.
/// </summary>
public static partial class SceneBuilder
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static TMP_FontAsset codeFont, uiFont, uiBold;
    static Sprite panelSprite, squareSprite, circleSprite, edgeSprite;

    [MenuItem("Prototype/Rebuild Scene")]
    public static void Rebuild()
    {
        AssetDatabase.DeleteAsset("Assets/Generated");
        foreach (string f in new[] { "Textures", "Materials", "Fonts" }) Directory.CreateDirectory("Assets/Generated/" + f);
        AssetDatabase.Refresh();
        MeshFactory.Begin("Assets/Generated/Meshes.asset");
        mats.Clear(); lamps.Clear(); bulbs.Clear();
        NameLayers();

        MakeFonts();
        MakeMaterials();
        TuneRenderPipeline();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        BuildAll();
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("Prototype scene rebuilt.");
    }

    // Gives our layer numbers a readable name in the Inspector.
    static void NameLayers()
    {
        var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = tags.FindProperty("layers");
        layers.GetArrayElementAtIndex(GunmanLayer).stringValue = "Gunman";
        layers.GetArrayElementAtIndex(DoorLayer).stringValue = "Doors";
        layers.GetArrayElementAtIndex(PlayerWallLayer).stringValue = "Player Wall";
        layers.GetArrayElementAtIndex(CameraLookLayer).stringValue = "Camera Look";
        tags.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- fonts ----------

    static void MakeFonts()
    {
        codeFont = MakeFont("Assets/Fonts/RobotoMono-Regular.ttf", "Code");
        uiFont = MakeFont("Assets/Fonts/Inter-Regular.ttf", "Text");
        uiBold = MakeFont("Assets/Fonts/Inter-SemiBold.ttf", "Bold");
    }

    static TMP_FontAsset MakeFont(string ttf, string name)
    {
        var font = AssetDatabase.LoadAssetAtPath<Font>(ttf);
        TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(font, 72, 8, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
        string letters = "";
        for (char c = ' '; c <= '~'; c++) letters += c;
        letters += "·…—–•×";
        asset.TryAddCharacters(letters, out string missing);
        if (!string.IsNullOrEmpty(missing)) Debug.LogWarning(name + " font lacks: " + missing);
        asset.atlasPopulationMode = AtlasPopulationMode.Static;      // everything it needs is baked in now
        asset.name = name;
        AssetDatabase.CreateAsset(asset, "Assets/Generated/Fonts/" + name + ".asset");
        asset.atlasTexture.name = name + " Atlas";
        AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
        asset.material.name = name + " Material";
        AssetDatabase.AddObjectToAsset(asset.material, asset);
        EditorUtility.SetDirty(asset);
        return asset;
    }

    // ---------- materials ----------

    static Color Hex(string hex) { ColorUtility.TryParseHtmlString(hex, out Color c); return c; }

    static Material Mat(string name, Color color, float smooth = 0.3f, float metal = 0, Texture2D map = null, Vector2? tile = null, Texture2D bumps = null, float bump = 1f, Color? glow = null, bool bothSides = false)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metal);
        if (map != null) m.SetTexture("_BaseMap", map);
        if (bumps != null) { m.SetTexture("_BumpMap", bumps); m.SetFloat("_BumpScale", bump); m.EnableKeyword("_NORMALMAP"); }
        m.SetTextureScale("_BaseMap", tile ?? Vector2.one);
        if (glow.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", glow.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
        }
        if (bothSides) { m.SetFloat("_Cull", 0); m.doubleSidedGI = true; }
        return Keep(m);
    }

    static Material Keep(Material m)
    {
        AssetDatabase.CreateAsset(m, "Assets/Generated/Materials/" + m.name + ".mat");
        mats[m.name] = m;
        return m;
    }

    static Material M(string name) => mats[name];

    static void MakeMaterials()
    {
        Texture2D fabric = TextureFactory.Fabric(), fabricN = TextureFactory.FabricBumps(), plaster = TextureFactory.Plaster(), plasterN = TextureFactory.PlasterBumps();
        Texture2D walnut = TextureFactory.Wood("Walnut", Hex("#4a2c1a"), Hex("#8a5a38"), 3), oak = TextureFactory.Wood("Oak", Hex("#a5774a"), Hex("#d2a878"), 9);

        Mat("Floor", Color.white, 0.42f, 0, TextureFactory.Floor(), Vector2.one * 0.8f, TextureFactory.FloorBumps(), 0.8f);
        Mat("Wall", Hex("#f6ecd9"), 0.08f, 0, plaster, Vector2.one * 0.7f, plasterN, 0.14f);
        Mat("Panelling", Hex("#93a892"), 0.3f, 0, plaster, Vector2.one * 0.7f);
        Mat("Ceiling", Hex("#f7f1e6"), 0.05f, 0, plaster, Vector2.one * 0.5f, plasterN, 0.3f);
        Mat("Trim", Hex("#f5efe2"), 0.38f);
        Mat("Walnut", Color.white, 0.42f, 0, walnut, new Vector2(1f, 1.6f));
        Mat("Oak", Color.white, 0.35f, 0, oak, new Vector2(1f, 1.6f));
        Mat("Rug", Color.white, 0.02f, 0, TextureFactory.Rug(), null, fabricN, 0.8f);
        Mat("Curtain", Hex("#8d8472"), 0.05f, 0, fabric, Vector2.one * 3, fabricN, 0.4f, null, true); Mat("CurtainDark", Hex("#5a3b36"), 0.05f, 0, fabric, Vector2.one * 3, fabricN, 0.4f, null, true);
        Mat("WallHall", Hex("#b9b29b"), 0.08f, 0, plaster, Vector2.one * 0.7f, plasterN, 0.14f); Mat("WallLiving", Hex("#8fa0a3"), 0.08f, 0, plaster, Vector2.one * 0.7f, plasterN, 0.14f);
        Mat("Siding", Hex("#8b9495"), 0.15f, 0, plaster, Vector2.one, null); Mat("DoorPaint", Hex("#3f5a57"), 0.4f); Mat("Kitchen", Hex("#6f837b"), 0.35f); Mat("Sofa", Hex("#54606b"), 0.08f, 0, fabric, Vector2.one * 5, fabricN, 0.7f); Mat("Runner", Hex("#6b3f36"), 0.03f, 0, fabric, Vector2.one * 6, fabricN, 0.8f);
        Mat("Stone", Hex("#7c7d7a"), 0.45f, 0, plaster, Vector2.one * 2, plasterN, 1.2f); Mat("Road", Hex("#33363a"), 0.62f, 0, plaster, Vector2.one, plasterN, 1.5f); Mat("FenceWood", Hex("#6a5a48"), 0.2f, 0, oak, Vector2.one); Mat("CarPaint", Hex("#14171c"), 0.85f, 0.3f); Mat("ScreenOff", Hex("#08090a"), 0.88f);
        Mat("GangCoat", Hex("#30333a"), 0.3f, 0, fabric, Vector2.one * 5, fabricN, 0.7f); Mat("GangTrousers", Hex("#26272c"), 0.12f, 0, fabric, Vector2.one * 5, fabricN, 0.6f); Mat("Mask", Hex("#ddd6c6"), 0.35f); Mat("Skin", Hex("#b98767"), 0.35f); Mat("GunMetal", Hex("#3b3e42"), 0.6f, 0.7f);
        Mat("ChairFabric", Hex("#56655f"), 0.08f, 0, fabric, Vector2.one * 5, fabricN, 0.7f);
        Mat("Armchair", Hex("#b8673c"), 0.08f, 0, fabric, Vector2.one * 4, fabricN, 0.7f);
        Mat("Cushion", Hex("#e3cfa4"), 0.05f, 0, fabric, Vector2.one * 5, fabricN, 0.7f);
        Mat("DeskMat", Hex("#39434a"), 0.12f, 0, fabric, Vector2.one * 8, fabricN, 0.5f);
        Mat("Black", Hex("#1c1d1f"), 0.45f);
        Mat("SoftBlack", Hex("#2a2b2d"), 0.25f);
        Mat("Grey", Hex("#8d9092"), 0.4f);
        Mat("Steel", Hex("#c9cbcc"), 0.72f, 0.9f);
        Mat("Brass", Hex("#c9a05a"), 0.65f, 0.9f);
        Mat("White", Hex("#efece4"), 0.45f);
        Mat("Ceramic", Hex("#e9e0cf"), 0.75f);
        Mat("CeramicBlue", Hex("#3c6472"), 0.75f);
        Mat("Terracotta", Hex("#b5653f"), 0.15f, 0, plaster);
        Mat("Soil", Hex("#3a281b"), 0.05f);
        Mat("Coffee", Hex("#2b150a"), 0.8f);
        Mat("Red", Hex("#a83c2e"), 0.55f);
        Mat("Paper", Hex("#f6efdd"), 0.05f);
        Mat("NoteYellow", Hex("#f2d368"), 0.05f); Mat("NotePink", Hex("#e79a8f"), 0.05f); Mat("NoteBlue", Hex("#9cc4cf"), 0.05f);
        Mat("Cork", Hex("#bf9160"), 0.05f, 0, plaster, Vector2.one * 3, plasterN, 1.5f);
        Mat("CapCream", Hex("#f1e6cc"), 0.42f); Mat("CapGreen", Hex("#4f8a78"), 0.42f); Mat("CapOrange", Hex("#e07a3c"), 0.42f); Mat("BoardWood", Color.white, 0.5f, 0, walnut, new Vector2(2, 4));
        Mat("Shade", Hex("#f7dfb2"), 0.05f, 0, fabric, Vector2.one * 4, null, 1, new Color(1.9f, 1.0f, 0.42f), true); Mat("ShadeOff", Hex("#9c8f78"), 0.05f, 0, fabric, Vector2.one * 4, null, 1, null, true);
        Mat("Bulb", Color.white, 0.1f, 0, null, null, null, 1, new Color(5f, 3.4f, 1.9f)); Mat("StreetGlow", Color.white, 0.1f, 0, null, null, null, 1, new Color(9f, 4.6f, 1.6f)); Mat("TorchGlow", Color.white, 0.1f, 0, null, null, null, 1, new Color(14f, 15f, 17f)); Mat("LedDead", Hex("#552222"), 0.5f, 0, null, null, null, 1, new Color(3.2f, 0.25f, 0.15f)); Mat("SightDot", Color.white, 0.2f, 0, null, null, null, 1, new Color(0.9f, 1.3f, 0.7f));
        Mat("LedBusy", Hex("#665533"), 0.5f, 0, null, null, null, 1, new Color(3f, 1.4f, 0.2f));
        Mat("LedReady", Hex("#337744"), 0.5f, 0, null, null, null, 1, new Color(0.4f, 3f, 0.8f));
        string[] books = { "#7c2f28", "#2f4f5c", "#c79a4a", "#48613f", "#d8ccb0", "#8a4f2d", "#3a3550", "#b9593a" };
        for (int i = 0; i < books.Length; i++) Mat("Book" + i, Hex(books[i]), 0.25f, 0, fabric, Vector2.one * 3);
        for (int i = 0; i < 3; i++) Mat("Picture" + i, Color.white, 0.2f, 0, TextureFactory.Picture(i));

        Texture2D house = TextureFactory.Greens("LeafHouse", Hex("#1f3d22"), Hex("#6f9c4e")), tree = TextureFactory.Greens("LeafTree", Hex("#2c4a1a"), Hex("#9cb548")), hedge = TextureFactory.Greens("LeafHedge", Hex("#1d3a1a"), Hex("#648c3a")), grass = TextureFactory.Greens("LeafGrass", Hex("#2f5316"), Hex("#93b545"));
        Mat("PlantLeaf", Color.white, 0.4f, 0, house, null, null, 1, null, true);
        Mat("TreeLeaf", Hex("#a8b8a8"), 0.25f, 0, tree, null, null, 1, null, true);
        Mat("HedgeLeaf", Hex("#a8b8a8"), 0.25f, 0, hedge, null, null, 1, null, true);
        Mat("Grass", Hex("#8c9c8c"), 0.2f, 0, grass, null, null, 1, null, true);
        Mat("Lawn", Hex("#7c877c"), 0.25f, 0, TextureFactory.Lawn());
        Mat("Bark", Hex("#5f4a37"), 0.05f, 0, plaster, Vector2.one * 4, plasterN, 2);
        Mat("ShedWood", Hex("#b4cdcb"), 0.1f, 0, plaster, new Vector2(1, 2)); Mat("HedgeCore", Hex("#2b4a22"), 0.02f, 0, plaster, Vector2.one); Mat("Roof", Hex("#6b4a3e"), 0.1f, 0, plaster, Vector2.one * 3, plasterN, 1.5f);

        var sky = new Material(Shader.Find("Skybox/Panoramic")) { name = "Sky" };
        sky.SetTexture("_MainTex", TextureFactory.Sky());
        sky.SetFloat("_Exposure", 1f);
        Keep(sky);

        Texture2D dot = TextureFactory.SoftDot();
        Keep(Particle("Dust", dot, new Color(0.35f, 0.33f, 0.30f, 0.6f)));
        Keep(Particle("Rain", dot, new Color(0.42f, 0.52f, 0.66f, 0.34f)));
        Keep(Particle("Flash", dot, new Color(9f, 5.5f, 2.2f, 1f)));
        Keep(Particle("BulletHole", dot, new Color(0.01f, 0.01f, 0.01f, 1f)));
        var glass = Particle("Glass", null, new Color(0.35f, 0.45f, 0.55f, 0.10f));
        Keep(glass);

        panelSprite = TextureFactory.RoundedPanel();
        squareSprite = TextureFactory.Square();
        circleSprite = TextureFactory.Circle();
        edgeSprite = TextureFactory.DarkEdges();
    }

    static Material Particle(string name, Texture2D dot, Color color)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = name };
        if (dot != null) m.SetTexture("_BaseMap", dot);
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Surface", 1);
        m.SetFloat("_ZWrite", 0);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        return m;
    }

    static void TuneRenderPipeline()
    {
        var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
        asset.msaaSampleCount = 4;
        asset.shadowDistance = 30f;
        asset.additionalLightsShadowmapResolution = 4096;
        asset.mainLightShadowmapResolution = 4096;
        asset.supportsCameraOpaqueTexture = false;
        EditorUtility.SetDirty(asset);
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath("Assets/Settings/PC_Renderer.asset"))
        {
            if (o == null || o.name != "ScreenSpaceAmbientOcclusion") continue;
            var s = new SerializedObject(o);
            s.FindProperty("m_Settings.Intensity").floatValue = 0.65f;
            s.FindProperty("m_Settings.Radius").floatValue = 0.22f;
            s.FindProperty("m_Settings.DirectLightingStrength").floatValue = 0.2f;
            s.FindProperty("m_Settings.Samples").intValue = 0;           // 0 is "High"
            s.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    // ---------- placing objects ----------

    static Transform Group(string name, Transform parent, Vector3 pos, float turn = 0)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        t.localRotation = Quaternion.Euler(0, turn, 0);
        return t;
    }

    static Transform Put(string name, Transform parent, Mesh mesh, string mat, Vector3 pos, Vector3 turn = default, bool shadows = true)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = turn;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = M(mat);
        r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return go.transform;
    }

    static Transform Box(string name, Transform parent, Vector3 pos, Vector3 size, string mat, float bevel = 0.006f, Vector3 turn = default)
        => Put(name, parent, MeshFactory.Box(size, bevel), mat, pos, turn);

    static Transform Cyl(string name, Transform parent, Vector3 pos, float radius, float height, string mat, Vector3 turn = default, int sides = 24)
        => Put(name, parent, MeshFactory.Cylinder(radius, height, sides), mat, pos, turn);

    static void Solid(Transform on, Vector3 centre, Vector3 size)
    {
        var c = on.gameObject.AddComponent<BoxCollider>();
        c.center = centre;
        c.size = size;
    }

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static Light Lamp(string name, Transform parent, Vector3 pos, LightType type, Color color, float intensity, float range, bool shadows = false)
    {
        var l = Group(name, parent, pos).gameObject.AddComponent<Light>();
        l.type = type; l.color = color; l.intensity = intensity; l.range = range;
        l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        l.gameObject.AddComponent<UniversalAdditionalLightData>();
        return l;
    }

    // ---------- everything, in order ----------

    static Transform room;
    static GameObject system;
    static GameManager game;
    static GameAudio sound;
    static PlayerController player;
    static DeskSeat seat;

    static void BuildAll()
    {
        room = Group("House", null, Vector3.zero);
        system = new GameObject("Game");
        game = system.AddComponent<GameManager>();
        sound = system.AddComponent<GameAudio>();
        sound.game = game;
        game.sound = sound;

        BuildPlayer();
        BuildShell();
        BuildDoors();
        BuildLight();
        BuildDesk();
        BuildOfficeFurniture();
        BuildHall();
        BuildLiving();
        BuildOutside();
        BuildCameras();
        BuildLook();
        game.pistol = BuildPistol();
        Gunman template = BuildGunman();
        BuildNight(template);
        game.computer = BuildMonitorScreen();
        game.computer.messages = BuildMessagesScreen();
        game.hud = BuildHud();
        game.computer.game = game;

        house.lamps = lamps.ToArray(); house.lampShades = bulbs.ToArray(); house.shadeOn = M("Shade"); house.shadeOff = M("ShadeOff");
        sound.creakSpeaker = Speaker(room, V(0, 2.4f, 0), 1.2f, 14);
        player.interactables = new List<Interactable> { seat, officeDoor, frontDoor, backDoor, tin };

        var events = new GameObject("EventSystem").AddComponent<EventSystem>();
        events.sendNavigationEvents = false;           // otherwise Enter would press the last clicked button again
        events.gameObject.AddComponent<InputSystemUIInputModule>();

        var robot = new GameObject("AutoPlayer (test only)").AddComponent<AutoPlayer>();
        robot.game = game;
    }

    // The timetable of the night. After building, it can be changed on the Game object under Night Director.
    static void BuildNight(Gunman template)
    {
        var n = system.AddComponent<NightDirector>();
        game.night = n;
        n.game = game; n.gunmanTemplate = template; n.tin = tin;
        NightDirector.Arrival A(EntryKind e, float t) => new NightDirector.Arrival { entry = e, afterSeconds = t };
        NightDirector.TaskEvent T(TaskKind k, float t, EntryKind d = EntryKind.FrontDoor) => new NightDirector.TaskEvent { task = k, afterSeconds = t, door = d };
        n.waves = new[]
        {
            new NightDirector.Wave { warning = "WAVE 1  A car stopped outside.", gunmen = new[] { A(EntryKind.FrontDoor, 2) }, trouble = new[] { T(TaskKind.Trace, 12) } },
            new NightDirector.Wave { warning = "WAVE 2  Two of them, splitting up.", gunmen = new[] { A(EntryKind.BackDoor, 2), A(EntryKind.FrontDoor, 26) }, trouble = new[] { T(TaskKind.Lock, 8, EntryKind.BackDoor), T(TaskKind.Breaker, 40) } },
            new NightDirector.Wave { warning = "WAVE 3  They are coming from every side.", gunmen = new[] { A(EntryKind.LivingWindow, 2), A(EntryKind.FrontDoor, 24), A(EntryKind.BackDoor, 40) }, trouble = new[] { T(TaskKind.Trace, 10), T(TaskKind.Breaker, 32), T(TaskKind.Lock, 52, EntryKind.FrontDoor) } }
        };
    }

    static void BuildPlayer()
    {
        var go = new GameObject("Player") { layer = 2 };     // "Ignore Raycast": the floor map must not see the player as furniture
        go.transform.SetPositionAndRotation(V(-0.75f, 0, -1.5f), Quaternion.Euler(0, 16, 0));
        var body = go.AddComponent<CharacterController>();
        body.height = 1.7f; body.radius = 0.22f; body.center = V(0, 0.87f, 0); body.stepOffset = 0.1f;
        player = go.AddComponent<PlayerController>();
        player.game = game;
        game.player = player;

        var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        cam.transform.SetPositionAndRotation(go.transform.position + Vector3.up * 1.62f, go.transform.rotation);
        cam.nearClipPlane = 0.03f; cam.farClipPlane = 120; cam.fieldOfView = 62;
        cam.gameObject.AddComponent<AudioListener>();
        var data = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
        data.renderPostProcessing = true;
        data.dithering = true;
        player.view = cam;
    }

    // ---------- light and colour ----------

    static void BuildLight()
    {
        Transform lights = Group("Lights", null, Vector3.zero);
        // The moon stands over the garden and shines in through the office window.
        Light moon = Lamp("Moon", lights, V(0, 5, 0), LightType.Directional, new Color(0.56f, 0.70f, 1f), 0.75f, 10, true);
        moon.transform.rotation = Quaternion.LookRotation(V(0.38f, -0.62f, -0.70f));
        RenderSettings.sun = moon;
        var weather = system.AddComponent<Weather>();
        weather.game = game; weather.moon = moon;

        RenderSettings.skybox = M("Sky");
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.130f, 0.165f, 0.235f);
        RenderSettings.ambientEquatorColor = new Color(0.100f, 0.120f, 0.165f);
        RenderSettings.ambientGroundColor = new Color(0.065f, 0.068f, 0.080f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.035f;
        RenderSettings.fogColor = new Color(0.030f, 0.040f, 0.056f);

        var probe = Group("Reflections", lights, V(2.7f, 1.4f, -0.9f)).gameObject.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Realtime;
        probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
        probe.size = V(11f, 2.8f, 6.6f);
        probe.resolution = 128;
        probe.intensity = 0.6f;
    }

    static void FadeInOut(ParticleSystem p, float alpha)
    {
        var over = p.colorOverLifetime;
        over.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(alpha, 0.15f), new GradientAlphaKey(0, 1) });
        over.color = g;
    }

    static T Add<T>(VolumeProfile p) where T : VolumeComponent
    {
        T c = p.Add<T>();
        c.name = typeof(T).Name;
        AssetDatabase.AddObjectToAsset(c, p);
        return c;
    }

    static Volume MakeVolume(string name, float priority, float weight, out VolumeProfile profile)
    {
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, "Assets/Generated/" + name + ".asset");
        var v = new GameObject(name).AddComponent<Volume>();
        v.isGlobal = true; v.priority = priority; v.weight = weight; v.sharedProfile = profile;
        return v;
    }

    static void BuildLook()
    {
        MakeVolume("Look", 0, 1, out VolumeProfile look);
        Add<Tonemapping>(look).mode.Override(TonemappingMode.ACES);
        var bloom = Add<Bloom>(look); bloom.threshold.Override(1.05f); bloom.intensity.Override(0.45f); bloom.scatter.Override(0.68f);
        var color = Add<ColorAdjustments>(look); color.postExposure.Override(0.55f); color.contrast.Override(4f); color.saturation.Override(-14f);
        // Lifts only the darkest greys, so walls and door frames stay visible in the gloom.
        var gamma = Add<LiftGammaGain>(look); gamma.gamma.Override(new Vector4(0.96f, 1f, 1.06f, 0.10f));
        var vig = Add<Vignette>(look); vig.intensity.Override(0.27f); vig.smoothness.Override(0.5f);
        var grain = Add<FilmGrain>(look); grain.type.Override(FilmGrainLookup.Thin2); grain.intensity.Override(0.22f); grain.response.Override(0.7f);

        // The security cameras have their own look: night vision, nearly without colour.
        Volume cctvLook = MakeVolume("Look of the cameras", 0, 1, out VolumeProfile cams);
        cctvLook.gameObject.layer = CameraLookLayer;
        Add<Tonemapping>(cams).mode.Override(TonemappingMode.Neutral);
        var cc = Add<ColorAdjustments>(cams); cc.postExposure.Override(2.4f); cc.contrast.Override(12f); cc.saturation.Override(-85f); cc.colorFilter.Override(new Color(0.80f, 1f, 0.88f));
        var cg = Add<FilmGrain>(cams); cg.type.Override(FilmGrainLookup.Medium3); cg.intensity.Override(0.55f);
        var cv = Add<Vignette>(cams); cv.intensity.Override(0.34f);
    }
}
