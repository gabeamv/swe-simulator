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
/// This file holds the shared helpers and the overall order. See SceneBuilder.House.cs, SceneBuilder.Forest.cs, SceneBuilder.People.cs and SceneBuilder.Screens.cs for the content.
/// </summary>
public static partial class SceneBuilder
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static TMP_FontAsset codeFont, uiFont, uiBold;
    static Sprite panelSprite, squareSprite, circleSprite;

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
        NameLayers();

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

    static readonly Color FogColor = new Color(0.040f, 0.052f, 0.064f);

    static void MakeMaterials()
    {
        Texture2D fabric = TextureFactory.Fabric(), fabricN = TextureFactory.FabricBumps(), plaster = TextureFactory.Plaster(), plasterN = TextureFactory.PlasterBumps();
        Texture2D planks = TextureFactory.Floor(), planksN = TextureFactory.FloorBumps(), concrete = TextureFactory.Concrete();
        Texture2D wood = TextureFactory.Wood("Wood", Hex("#46331f"), Hex("#80644a"), 3);
        Texture2D ridges = TextureFactory.RidgeBumps();

        Mat("Floor", Hex("#b0a498"), 0.42f, 0, planks, Vector2.one * 0.8f, planksN, 0.9f);
        Mat("WallPlanks", Hex("#a5a39c"), 0.15f, 0, planks, Vector2.one * 0.62f, planksN, 1f);
        Mat("Ceiling", Hex("#86827b"), 0.1f, 0, planks, Vector2.one * 0.62f, planksN, 1f);
        Mat("Concrete", Hex("#8b8d8a"), 0.12f, 0, concrete, Vector2.one * 0.35f, plasterN, 0.7f);
        Mat("ConcreteFloor", Hex("#77787a"), 0.35f, 0, concrete, Vector2.one * 0.35f, plasterN, 0.4f);
        Mat("Tiles", Color.white, 0.55f, 0, TextureFactory.Tiles(), Vector2.one * 0.5f);
        Mat("Ground", Color.white, 0.12f, 0, TextureFactory.ForestFloor(), Vector2.one * 0.16f, TextureFactory.ForestBumps(), 1f);
        Mat("Trim", Hex("#8a7f74"), 0.3f, 0, wood, Vector2.one);
        Mat("Wood", Color.white, 0.35f, 0, wood, new Vector2(1f, 1.6f));
        Mat("DoorWood", Hex("#a59a8c"), 0.3f, 0, wood, new Vector2(1.4f, 2.2f));
        Mat("PaleWood", Hex("#c4ab8b"), 0.2f, 0, planks, Vector2.one, planksN, 0.6f);
        Mat("Roof", Hex("#33302f"), 0.2f, 0, plaster, Vector2.one * 3, plasterN, 1.5f);
        Mat("Shutter", Hex("#878d90"), 0.55f, 0.7f, null, Vector2.one * 1.4f, ridges, 1.2f);
        Mat("Black", Hex("#1c1d1f"), 0.45f);
        Mat("Pit", Hex("#070707"), 0f);
        Mat("SoftBlack", Hex("#2a2b2d"), 0.25f);
        Mat("Grey", Hex("#75797b"), 0.4f);
        Mat("Steel", Hex("#aeb2b4"), 0.68f, 0.9f);
        Mat("GunMetal", Hex("#3b3f44"), 0.62f, 0.75f);
        Mat("Brass", Hex("#d3a552"), 0.65f, 0.9f, null, null, null, 1, new Color(0.10f, 0.07f, 0.02f));
        Mat("White", Hex("#cfcdc6"), 0.45f);
        Mat("Red", Hex("#8f3328"), 0.5f);
        Mat("Green", Hex("#46614f"), 0.4f);
        Mat("Yellow", Hex("#b8922f"), 0.4f);
        Mat("Paper", Hex("#d9d2bf"), 0.05f);
        Mat("Sofa", Hex("#5a4a44"), 0.05f, 0, fabric, Vector2.one * 4, fabricN, 0.8f);
        Mat("Rug", Hex("#6b3a33"), 0.02f, 0, fabric, Vector2.one * 3, fabricN, 1f);
        Mat("Blanket", Hex("#4b5a66"), 0.02f, 0, fabric, Vector2.one * 4, fabricN, 1f);
        Mat("Sleeve", Hex("#39424b"), 0.05f);
        Mat("Glove", Hex("#2f2a26"), 0.35f);
        string[] books = { "#5c2b26", "#2b4450", "#8a6c38", "#3a4c34", "#8d8470" };
        for (int i = 0; i < books.Length; i++) Mat("Book" + i, Hex(books[i]), 0.2f);

        // The Tallow Crew: dark coats, waxy blank masks.
        Mat("Coat", Hex("#23252a"), 0.12f, 0, fabric, Vector2.one * 6, fabricN, 0.8f);
        Mat("CoatLight", Hex("#383a3e"), 0.2f, 0, fabric, Vector2.one * 6, fabricN, 0.8f);
        Mat("Trousers", Hex("#1d2024"), 0.08f, 0, fabric, Vector2.one * 6);
        Mat("Mask", Hex("#6d6552"), 0.18f, 0, concrete, Vector2.one * 5, plasterN, 1.3f, new Color(0.008f, 0.007f, 0.005f));
        Mat("LeaderMask", Hex("#7d2b1e"), 0.2f, 0, concrete, Vector2.one * 5, plasterN, 1.3f, new Color(0.012f, 0.004f, 0.002f));

        Mat("Bulb", Color.white, 0.1f, 0, null, null, null, 1, new Color(4f, 2.6f, 1.3f));
        Mat("BulbRed", Hex("#aa3322"), 0.1f, 0, null, null, null, 1, new Color(3f, 0.35f, 0.15f));
        Mat("Shade", Hex("#c7a26c"), 0.05f, 0, fabric, Vector2.one * 4, null, 1, new Color(0.7f, 0.36f, 0.13f), true);
        Mat("LampOn", Hex("#337744"), 0.5f, 0, null, null, null, 1, new Color(0.4f, 3f, 0.8f));
        Mat("LampOff", Hex("#772222"), 0.5f, 0, null, null, null, 1, new Color(3f, 0.3f, 0.15f));
        Mat("ScreenOff", Hex("#0d0f10"), 0.8f);
        Mat("ScreenOn", Hex("#223344"), 0.3f, 0, null, null, null, 1, new Color(1.3f, 1.9f, 2.7f));
        Mat("Embers", Hex("#441100"), 0.1f, 0, null, null, null, 1, new Color(2.2f, 0.6f, 0.12f));

        Mat("Bark", Hex("#57493c"), 0.05f, 0, plaster, Vector2.one * 3, plasterN, 2);
        Mat("Needles", Color.white, 0.12f, 0, TextureFactory.Greens("Needles", Hex("#131d17"), Hex("#33463a")), null, null, 1, null, true);
        Mat("Bush", Color.white, 0.12f, 0, TextureFactory.Greens("Bush", Hex("#151f14"), Hex("#3b4c2e")), null, null, 1, null, true);

        // The moon in the sky picture sits where the moon light comes from.
        var sky = new Material(Shader.Find("Skybox/Panoramic")) { name = "Sky" };
        sky.SetTexture("_MainTex", TextureFactory.NightSky(FogColor, new Vector2(0.905f, 0.73f)));
        sky.SetFloat("_Exposure", 1f);
        Keep(sky);

        Texture2D dot = TextureFactory.SoftDot();
        Keep(Particle("Rain", dot, new Color(0.62f, 0.72f, 0.82f, 0.20f)));
        Keep(Particle("Spray", dot, new Color(0.75f, 0.85f, 0.95f, 0.28f)));
        Keep(Particle("Smoke", dot, new Color(0.8f, 0.8f, 0.8f, 0.10f)));
        Keep(Particle("Dust", dot, new Color(0.65f, 0.6f, 0.52f, 0.5f)));
        Keep(Particle("Tracer", dot, new Color(1.6f, 1.2f, 0.6f, 0.8f)));
        Material glass = Particle("Glass", null, new Color(0.35f, 0.45f, 0.55f, 0.10f)); Keep(glass);
        // Water is a thin, very shiny see-through layer.
        Material water = Mat("Water", new Color(0.25f, 0.33f, 0.38f, 0.45f), 0.96f);
        water.SetFloat("_Surface", 1); water.SetFloat("_ZWrite", 0);
        water.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); water.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        water.SetOverrideTag("RenderType", "Transparent"); water.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); water.renderQueue = (int)RenderQueue.Transparent;

        panelSprite = TextureFactory.RoundedPanel();
        squareSprite = TextureFactory.Square();
        circleSprite = TextureFactory.Circle();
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
        asset.shadowDistance = 34f;
        asset.mainLightShadowmapResolution = 4096;
        asset.supportsCameraOpaqueTexture = false;
        var pipeline = new SerializedObject(asset);
        pipeline.FindProperty("m_SupportsLightLayers").boolValue = true;      // lets the torch skip the player's own hands
        pipeline.FindProperty("m_AdditionalLightsShadowmapResolution").intValue = 4096;      // many lamps and torches cast shadows
        pipeline.ApplyModifiedPropertiesWithoutUndo();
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
        r.renderingLayerMask = 1 | TorchLit;
        r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return go.transform;
    }

    const uint TorchLit = 4;          // light layer for everything the player's torch can shine on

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

    static Volume MakeVolume(string name, float priority, float weight, int layer, out VolumeProfile profile)
    {
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, "Assets/Generated/" + name + ".asset");
        var v = new GameObject(name) { layer = layer }.AddComponent<Volume>();
        v.isGlobal = true; v.priority = priority; v.weight = weight; v.sharedProfile = profile;
        return v;
    }

    static T Add<T>(VolumeProfile p) where T : VolumeComponent
    {
        T c = p.Add<T>();
        c.name = typeof(T).Name;
        AssetDatabase.AddObjectToAsset(c, p);
        return c;
    }

    // ---------- layers ----------

    const int PlayerOnly = 8, EnemyLayer = 9, PlayerLayer = 10, Moving = 11, Security = 12, InHand = 13;

    static void NameLayers()
    {
        var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = tags.FindProperty("layers");
        layers.GetArrayElementAtIndex(PlayerOnly).stringValue = "Player only wall";
        layers.GetArrayElementAtIndex(EnemyLayer).stringValue = "Enemy";
        layers.GetArrayElementAtIndex(PlayerLayer).stringValue = "Player";
        layers.GetArrayElementAtIndex(Moving).stringValue = "Moving door";
        layers.GetArrayElementAtIndex(Security).stringValue = "Security camera look";
        layers.GetArrayElementAtIndex(InHand).stringValue = "In hand";
        tags.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetLayer(Transform t, int layer) { foreach (Transform c in t.GetComponentsInChildren<Transform>(true)) c.gameObject.layer = layer; }

    // ---------- everything, in order ----------

    static GameManager game;
    static GameAudio sound;
    static PlayerController player;

    static void BuildAll()
    {
        var system = new GameObject("Game");
        game = system.AddComponent<GameManager>();
        sound = system.AddComponent<GameAudio>();
        game.sound = sound; sound.game = game;
        game.sightBlockers = 1 << 0 | 1 << Moving;
        game.bulletTargets = 1 << 0 | 1 << Moving | 1 << EnemyLayer;
        game.waves = new[]
        {
            new GameManager.Wave { prepareSeconds = 85, squads = new[] { 2 }, brokenCameras = 1, bulletsHidden = 2 },
            new GameManager.Wave { prepareSeconds = 70, squads = new[] { 2, 2 }, brokenCameras = 2, bulletsHidden = 2 },
            new GameManager.Wave { prepareSeconds = 75, squads = new[] { 2, 2 }, leader = true, blackoutAfter = 16, brokenCameras = 2, bulletsHidden = 2 }
        };

        BuildPlayer();
        BuildHouse();
        BuildForest();
        BuildLook();
        BuildPeople();
        BuildComputer();
        Hud hud = BuildHud();
        BakeWalkableMap();

        var events = new GameObject("EventSystem").AddComponent<EventSystem>();
        events.sendNavigationEvents = false;           // otherwise Enter would press the last clicked button again
        events.gameObject.AddComponent<InputSystemUIInputModule>();

        var robot = new GameObject("AutoPlayer (test only)").AddComponent<AutoPlayer>();
        robot.game = game; robot.hud = hud; robot.house = houseScreen;
    }

    // ---------- light and colour ----------

    static Volume hurtVolume;

    static void BuildLook()
    {
        Light moon = Lamp("Moon", null, V(0, 12, 0), LightType.Directional, new Color(0.56f, 0.70f, 0.95f), 0.75f, 10, true);
        moon.transform.rotation = Quaternion.LookRotation(V(0.62f, -0.66f, 0.42f));
        RenderSettings.sun = moon;
        RenderSettings.skybox = M("Sky");
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.19f, 0.225f, 0.285f);
        RenderSettings.ambientEquatorColor = new Color(0.150f, 0.172f, 0.205f);
        RenderSettings.ambientGroundColor = new Color(0.100f, 0.105f, 0.118f);
        RenderSettings.reflectionIntensity = 0.4f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.042f;
        RenderSettings.fogColor = FogColor;

        MakeVolume("Look", 0, 1, 0, out VolumeProfile look);
        Add<Tonemapping>(look).mode.Override(TonemappingMode.ACES);
        var bloom = Add<Bloom>(look); bloom.threshold.Override(1.0f); bloom.intensity.Override(0.5f); bloom.scatter.Override(0.68f);
        var color = Add<ColorAdjustments>(look); color.postExposure.Override(0.95f); color.contrast.Override(4f); color.saturation.Override(-14f);
        var vig = Add<Vignette>(look); vig.intensity.Override(0.26f); vig.smoothness.Override(0.5f);
        var grain = Add<FilmGrain>(look); grain.type.Override(FilmGrainLookup.Thin1); grain.intensity.Override(0.22f);

        hurtVolume = MakeVolume("Look when hurt", 2, 0, 0, out VolumeProfile hurt);
        var hv = Add<Vignette>(hurt); hv.intensity.Override(0.5f); hv.smoothness.Override(0.55f); hv.color.Override(new Color(0.35f, 0.02f, 0.01f));
        var hc = Add<ColorAdjustments>(hurt); hc.saturation.Override(-70f);

        // Security cameras see in the dark: brighter, almost no colour, grainy.
        MakeVolume("Look of security cameras", 0, 1, Security, out VolumeProfile cam);
        Add<Tonemapping>(cam).mode.Override(TonemappingMode.Neutral);
        var cc = Add<ColorAdjustments>(cam); cc.postExposure.Override(1.9f); cc.contrast.Override(18f); cc.saturation.Override(-78f); cc.colorFilter.Override(new Color(0.80f, 1f, 0.88f));
        var cg = Add<FilmGrain>(cam); cg.type.Override(FilmGrainLookup.Medium3); cg.intensity.Override(0.55f);
        var cv = Add<Vignette>(cam); cv.intensity.Override(0.3f);
    }
}
