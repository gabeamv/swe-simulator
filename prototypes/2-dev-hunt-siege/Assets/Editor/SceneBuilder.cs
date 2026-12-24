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
/// This file holds the shared helpers and the overall order. See SceneBuilder.Room.cs and SceneBuilder.Screens.cs for the content.
/// </summary>
public static partial class SceneBuilder
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static TMP_FontAsset codeFont, uiFont, uiBold;
    static Sprite panelSprite, squareSprite, circleSprite, starSprite;
    static Texture2D squiggle;

    [MenuItem("Prototype/Rebuild Scene")]
    public static void Rebuild()
    {
        AssetDatabase.DeleteAsset("Assets/Generated");
        foreach (string f in new[] { "Textures", "Materials", "Fonts" }) Directory.CreateDirectory("Assets/Generated/" + f);
        AssetDatabase.Refresh();
        MeshFactory.Begin("Assets/Generated/Meshes.asset");
        mats.Clear();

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
        Mat("Curtain", Hex("#f3e6cd"), 0.05f, 0, fabric, Vector2.one * 3, fabricN, 0.4f, new Color(0.26f, 0.19f, 0.11f), true);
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
        Mat("CapLight", Hex("#d9d5ca"), 0.3f); Mat("CapGrey", Hex("#a9a89f"), 0.3f); Mat("BoardGrey", Hex("#bdb9ad"), 0.35f);
        Mat("CapCream", Hex("#f1e6cc"), 0.42f); Mat("CapGreen", Hex("#4f8a78"), 0.42f); Mat("CapOrange", Hex("#e07a3c"), 0.42f); Mat("BoardWood", Color.white, 0.5f, 0, walnut, new Vector2(2, 4));
        Mat("Shade", Hex("#f7dfb2"), 0.05f, 0, fabric, Vector2.one * 4, null, 1, new Color(1.25f, 0.72f, 0.34f), true);
        Mat("Bulb", Color.white, 0.1f, 0, null, null, null, 1, new Color(5f, 3.4f, 1.9f));
        Mat("LedIdle", Hex("#335544"), 0.5f, 0, null, null, null, 1, new Color(0.15f, 0.5f, 0.25f));
        Mat("LedBusy", Hex("#665533"), 0.5f, 0, null, null, null, 1, new Color(3f, 1.4f, 0.2f));
        Mat("LedReady", Hex("#337744"), 0.5f, 0, null, null, null, 1, new Color(0.4f, 3f, 0.8f));
        string[] books = { "#7c2f28", "#2f4f5c", "#c79a4a", "#48613f", "#d8ccb0", "#8a4f2d", "#3a3550", "#b9593a" };
        for (int i = 0; i < books.Length; i++) Mat("Book" + i, Hex(books[i]), 0.25f, 0, fabric, Vector2.one * 3);
        for (int i = 0; i < 3; i++) Mat("Picture" + i, Color.white, 0.2f, 0, TextureFactory.Picture(i));

        Texture2D house = TextureFactory.Greens("LeafHouse", Hex("#1f3d22"), Hex("#6f9c4e")), tree = TextureFactory.Greens("LeafTree", Hex("#2c4a1a"), Hex("#9cb548")), hedge = TextureFactory.Greens("LeafHedge", Hex("#1d3a1a"), Hex("#648c3a")), grass = TextureFactory.Greens("LeafGrass", Hex("#2f5316"), Hex("#93b545"));
        Mat("PlantLeaf", Color.white, 0.4f, 0, house, null, null, 1, null, true);
        Mat("TreeLeaf", Color.white, 0.1f, 0, tree, null, null, 1, new Color(0.09f, 0.12f, 0.025f), true);
        Mat("HedgeLeaf", Color.white, 0.1f, 0, hedge, null, null, 1, new Color(0.045f, 0.07f, 0.02f), true);
        Mat("Grass", Color.white, 0.1f, 0, grass, null, null, 1, new Color(0.05f, 0.075f, 0.01f), true);
        Mat("Blossom", Hex("#f2b9a6"), 0.1f, 0, null, null, null, 1, null, true); Mat("BlossomGold", Hex("#f0c04a"), 0.1f, 0, null, null, null, 1, null, true);
        Mat("Lawn", Color.white, 0.02f, 0, TextureFactory.Lawn());
        Mat("Bark", Hex("#5f4a37"), 0.05f, 0, plaster, Vector2.one * 4, plasterN, 2);
        Mat("ShedWood", Hex("#b4cdcb"), 0.1f, 0, plaster, new Vector2(1, 2), null, 1, new Color(0.05f, 0.075f, 0.075f)); Mat("HedgeCore", Hex("#2b4a22"), 0.02f, 0, plaster, Vector2.one, null, 1, new Color(0.018f, 0.035f, 0.01f)); Mat("Roof", Hex("#6b4a3e"), 0.1f, 0, plaster, Vector2.one * 3, plasterN, 1.5f);

        var sky = new Material(Shader.Find("Skybox/Panoramic")) { name = "Sky" };
        sky.SetTexture("_MainTex", TextureFactory.Sky());
        sky.SetFloat("_Exposure", 1.25f);
        Keep(sky);

        Texture2D dot = TextureFactory.SoftDot();
        Keep(Particle("Dust", dot, new Color(1f, 0.9f, 0.7f, 0.5f)));
        Keep(Particle("Steam", dot, new Color(1f, 1f, 1f, 0.05f)));

        panelSprite = TextureFactory.RoundedPanel();
        squareSprite = TextureFactory.Square();
        circleSprite = TextureFactory.Circle();
        starSprite = TextureFactory.Star();
        squiggle = TextureFactory.Squiggle();
    }

    static Material Particle(string name, Texture2D dot, Color color)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = name };
        m.SetTexture("_BaseMap", dot);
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
        asset.shadowDistance = 28f;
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
    static GameManager game;
    static GameAudio sound;
    static PlayerController player;
    static CoffeeMachine coffee;
    static DeskSeat seat;
    static Radio radio;
    static Volume tiredVolume, deskVolume;

    static void BuildAll()
    {
        room = Group("Room", null, Vector3.zero);
        var system = new GameObject("Game");
        game = system.AddComponent<GameManager>();
        game.contracts = ContractLibrary.CreateDefaults();
        sound = system.AddComponent<GameAudio>();
        game.sound = sound;

        BuildPlayer();
        BuildShell();
        BuildLight();
        BuildGarden();
        BuildDesk();
        BuildFurniture();
        BuildCoffeeCorner();
        BuildLook();
        EditorScreen editor = BuildMonitorScreen(out DesktopScreen desktop);
        BugWatchScreen bugWatch = BuildSecondScreen(editor);
        Hud hud = BuildHud();

        var typing = system.AddComponent<TypingInput>();
        typing.game = game; typing.editor = editor;
        player.interactables = new Interactable[] { seat, coffee, radio };
        player.coffee = coffee;

        var events = new GameObject("EventSystem").AddComponent<EventSystem>();
        events.sendNavigationEvents = false;           // otherwise Enter would press the last clicked button again
        events.gameObject.AddComponent<InputSystemUIInputModule>();

        var robot = new GameObject("AutoPlayer (test only)").AddComponent<AutoPlayer>();
        robot.game = game; robot.hud = hud; robot.desktop = desktop; robot.editor = editor; robot.bugWatch = bugWatch;
        robot.coffee = coffee; robot.seat = seat; robot.radio = radio;
    }

    static void BuildPlayer()
    {
        var go = new GameObject("Player");
        go.transform.SetPositionAndRotation(V(0.75f, 0, -1.45f), Quaternion.Euler(0, -17, 0));
        var body = go.AddComponent<CharacterController>();
        body.height = 1.7f; body.radius = 0.22f; body.center = V(0, 0.87f, 0); body.stepOffset = 0.1f;
        player = go.AddComponent<PlayerController>();
        player.game = game;
        game.player = player;

        var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        cam.transform.SetPositionAndRotation(go.transform.position + Vector3.up * 1.62f, go.transform.rotation);
        cam.nearClipPlane = 0.03f; cam.farClipPlane = 300; cam.fieldOfView = 62;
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
        Light sun = Lamp("Sun", lights, V(0, 5, 0), LightType.Directional, new Color(1f, 0.80f, 0.55f), 4.2f, 10, true);
        sun.transform.rotation = Quaternion.LookRotation(V(0.42f, -0.48f, -0.77f));
        sun.shadowStrength = 1f;
        RenderSettings.sun = sun;

        // Cheap stand-ins for daylight bouncing around the room.
        Light window = Lamp("Window daylight", lights, V(-0.1f, 1.75f, 2.15f), LightType.Spot, new Color(0.92f, 0.93f, 1f), 9f, 7);
        window.transform.rotation = Quaternion.LookRotation(V(0, -0.35f, -1)); window.spotAngle = 150; window.innerSpotAngle = 60;
        Lamp("Sun bounce", lights, V(0.5f, 0.45f, 0.2f), LightType.Point, new Color(1f, 0.74f, 0.48f), 1.5f, 4.5f);
        Lamp("Ceiling bounce", lights, V(0.3f, 1.5f, -0.9f), LightType.Point, new Color(1f, 0.90f, 0.78f), 0.9f, 5f);

        RenderSettings.skybox = M("Sky");
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.66f, 0.66f, 0.68f);
        RenderSettings.ambientEquatorColor = new Color(0.60f, 0.56f, 0.50f);
        RenderSettings.ambientGroundColor = new Color(0.42f, 0.34f, 0.26f);
        RenderSettings.fog = false;

        var probe = Group("Reflections", lights, V(0, 1.4f, 0)).gameObject.AddComponent<ReflectionProbe>();
        probe.mode = ReflectionProbeMode.Realtime;
        probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
        probe.boxProjection = true;
        probe.size = V(5.2f, 2.8f, 4.8f);
        probe.resolution = 256;
        probe.intensity = 0.8f;

        // Dust in the sunlight.
        var dust = Group("Dust", lights, V(0.3f, 1.2f, 0.0f)).gameObject.AddComponent<ParticleSystem>();
        var main = dust.main;
        main.startLifetime = 9f; main.startSpeed = 0.015f; main.startSize = new ParticleSystem.MinMaxCurve(0.003f, 0.007f); main.maxParticles = 120; main.prewarm = true;
        var emission = dust.emission; emission.rateOverTime = 11;
        var shape = dust.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = V(2.6f, 1.6f, 1.9f);
        var noise = dust.noise; noise.enabled = true; noise.strength = 0.03f; noise.frequency = 0.4f;
        FadeInOut(dust, 0.7f);
        dust.GetComponent<ParticleSystemRenderer>().sharedMaterial = M("Dust");
    }

    static void FadeInOut(ParticleSystem p, float alpha)
    {
        var over = p.colorOverLifetime;
        over.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(alpha, 0.3f), new GradientAlphaKey(0, 1) });
        over.color = g;
    }

    static void Steam(Transform parent, Vector3 pos)
    {
        var p = Group("Steam", parent, pos).gameObject.AddComponent<ParticleSystem>();
        p.transform.localRotation = Quaternion.Euler(-90, 0, 0);
        var main = p.main;
        main.startLifetime = 2.2f; main.startSpeed = 0.05f; main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f); main.maxParticles = 40;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = p.emission; emission.rateOverTime = 9;
        var shape = p.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 6; shape.radius = 0.018f;
        var size = p.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0.5f, 1, 2f));
        FadeInOut(p, 1f);
        p.GetComponent<ParticleSystemRenderer>().sharedMaterial = M("Steam");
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
        var bloom = Add<Bloom>(look); bloom.threshold.Override(1.15f); bloom.intensity.Override(0.28f); bloom.scatter.Override(0.62f);
        var color = Add<ColorAdjustments>(look); color.postExposure.Override(0.25f); color.contrast.Override(6f); color.saturation.Override(6f);
        var white = Add<WhiteBalance>(look); white.temperature.Override(3f);
        var vig = Add<Vignette>(look); vig.intensity.Override(0.18f); vig.smoothness.Override(0.5f);

        // Blurs the garden softly while you sit at the screen.
        deskVolume = MakeVolume("Look at desk", 1, 0, out VolumeProfile desk);
        var dof = Add<DepthOfField>(desk); dof.mode.Override(DepthOfFieldMode.Gaussian); dof.gaussianStart.Override(1.7f); dof.gaussianEnd.Override(6f); dof.gaussianMaxRadius.Override(1f);

        tiredVolume = MakeVolume("Look when tired", 2, 0, out VolumeProfile tired);
        var tv = Add<Vignette>(tired); tv.intensity.Override(0.33f); tv.smoothness.Override(0.6f);
        var tc = Add<ColorAdjustments>(tired); tc.saturation.Override(-45f); tc.postExposure.Override(0.3f);
    }
}
