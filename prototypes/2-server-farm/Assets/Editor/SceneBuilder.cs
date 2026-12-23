using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Builds the whole farm: menu  Prototype > Rebuild Scene.
/// It overwrites Assets/Scenes/Main.unity and Assets/Generated, so keep your own additions in another scene
/// or stop using the menu item once you start editing by hand.
/// </summary>
public static partial class SceneBuilder
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    // Direction from the farm to the evening sun: low, in the west-south-west.
    static readonly Vector3 toSun = new Vector3(-0.80f, 0.33f, -0.48f).normalized;

    static Material mPaint, mPaintDark, mCream, mOrange, mGreen, mDark, mTyre, mSteel, mGalvanised, mGlass, mBarnRed, mWhiteWood,
        mWood, mOldWood, mRoof, mConcrete, mWindow, mLamp, mLedGreen, mLedAmber, mRedGlow, mSkin, mHoodie, mJeans, mShell, mBeige, mBlackGlass, mStraw,
        mGround, mField, mWeeds, mGrass, mWheat, mTree, mRack, mSky, mDust, mClod, mMarker;
    static Transform world;

    [MenuItem("Prototype/Rebuild Scene")]
    public static void RebuildScene()
    {
        foreach (string f in new[] { "Meshes", "Textures", "Materials" }) Directory.CreateDirectory("Assets/Generated/" + f);
        AssetDatabase.Refresh();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        world = null;

        MakeMaterials();
        SetupPipeline();
        SetupLight();

        world = new GameObject("Farm").transform;
        BuildGround();
        BuildPlants();
        BuildBuildings();
        BuildFences();
        BuildTrees();

        var game = BuildGame();
        BuildInterface(game);

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("Scene rebuilt: " + ScenePath);
    }

    // ------------------------------------------------------------------ helpers

    static Material Lit(string name, Color color, float smooth = 0.2f, float metal = 0f, Texture2D albedo = null, Texture2D normal = null, float tile = 1f)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metal);
        if (albedo != null) m.SetTexture("_BaseMap", albedo);
        if (normal != null)
        {
            m.SetTexture("_BumpMap", normal);
            m.EnableKeyword("_NORMALMAP");
        }
        m.SetTextureScale("_BaseMap", Vector2.one * tile);
        m.enableInstancing = true;
        return Keep(m, name);
    }

    static Material Glow(string name, Color color, float power)
    {
        Material m = Lit(name, color * 0.5f, 0.4f);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmission;
        m.SetColor("_EmissionColor", color * power);
        return m;
    }

    static Material Keep(Material m, string name)
    {
        m.name = name;
        AssetDatabase.CreateAsset(m, "Assets/Generated/Materials/" + name + ".mat");
        return m;
    }

    static Material Custom(string shader, string name, bool instancing = false)
    {
        Shader s = Shader.Find(shader);
        if (s == null) throw new System.Exception("Shader not found: " + shader);
        return Keep(new Material(s) { enableInstancing = instancing }, name);
    }

    static Transform Empty(string name, Transform parent, Vector3 p = default, float yaw = 0f)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = p;
        t.localRotation = Quaternion.Euler(0f, yaw, 0f);
        return t;
    }

    /// <summary>Fills in a [SerializeField] by name, the same as dragging the reference into the Inspector.</summary>
    static void Set(Object target, string field, object value)
    {
        var so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        if (p == null) throw new System.Exception(target.GetType().Name + " has no field " + field);
        if (value is System.Array list)
        {
            p.arraySize = list.Length;
            for (int i = 0; i < list.Length; i++) Assign(p.GetArrayElementAtIndex(i), list.GetValue(i));
        }
        else Assign(p, value);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Assign(SerializedProperty p, object v)
    {
        switch (v)
        {
            case Object o: p.objectReferenceValue = o; break;
            case float f: p.floatValue = f; break;
            case int i: p.intValue = i; break;
            case bool b: p.boolValue = b; break;
            case string s: p.stringValue = s; break;
            case Color c: p.colorValue = c; break;
            case Vector3 u: p.vector3Value = u; break;
            default: throw new System.Exception("Cannot assign " + v);
        }
    }

    /// <summary>Painted lettering in the world. 'size' is the letter height in metres, roughly.</summary>
    static TextMeshPro Letter(string text, Transform parent, Vector3 p, Quaternion r, float size, Color color, float width = 6f, bool bold = true)
    {
        var go = new GameObject("Text: " + text.Split('\n')[0]);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = p;
        go.transform.localRotation = r;
        var t = go.AddComponent<TextMeshPro>();
        t.text = text;
        t.fontSize = size * 14f;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        t.rectTransform.sizeDelta = new Vector2(width, size * 6f);
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        return t;
    }

    static BoxCollider Solid(string name, Transform parent, Vector3 centre, Vector3 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = centre;
        var c = go.AddComponent<BoxCollider>();
        c.size = size;
        return c;
    }

    // ------------------------------------------------------------------ look

    static void MakeMaterials()
    {
        Texture2D planks = TextureKit.Save("Planks", 512, 512, (x, y) => TextureKit.PlankColor(x / 512f, y / 512f), i => i.anisoLevel = 8);
        Texture2D planksN = TextureKit.Normal("Planks normal", 512, 14f, TextureKit.PlankHeight);
        Texture2D corrugated = TextureKit.Normal("Corrugated normal", 256, 9f, (u, v) => 0.5f + 0.5f * Mathf.Sin(u * Mathf.PI * 2f * 8f));
        Texture2D ribbed = TextureKit.Normal("Ribbed normal", 256, 9f, (u, v) => 0.5f + 0.5f * Mathf.Sin(v * Mathf.PI * 2f * 8f));
        Texture2D worn = TextureKit.Save("Worn", 512, 512, (x, y) =>
        {
            float u = x / 512f, v = y / 512f;
            float g = 0.80f + 0.14f * TextureKit.Noise(u, v, 6, 1) + 0.08f * TextureKit.Noise(u, v, 40, 2) - 0.10f * Mathf.Pow(TextureKit.Noise(u * 3f, v * 0.4f, 24, 4), 4f);
            return new Color(g, g, g, 1f);
        }, i => { });
        Texture2D puff = TextureKit.Save("Puff", 128, 128, (x, y) =>
        {
            float u = x / 127f * 2f - 1f, v = y / 127f * 2f - 1f;
            float r = Mathf.Sqrt(u * u + v * v);
            float n = 0.55f + 0.45f * TextureKit.Noise(x / 128f, y / 128f, 7, 11);
            return new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - r), 1.4f) * n);
        }, i => { i.alphaIsTransparency = true; i.wrapMode = TextureWrapMode.Clamp; });

        mPaint = Lit("Tractor paint", new Color(0.06f, 0.36f, 0.46f), 0.62f, 0.1f);
        mPaintDark = Lit("Tractor dark paint", new Color(0.03f, 0.10f, 0.14f), 0.5f);
        mCream = Lit("Cream paint", new Color(0.82f, 0.76f, 0.62f), 0.5f);
        mOrange = Lit("Implement orange", new Color(0.78f, 0.22f, 0.05f), 0.5f, 0.05f, worn);
        mGreen = Lit("Implement green", new Color(0.17f, 0.40f, 0.18f), 0.5f, 0.05f, worn);
        mDark = Lit("Dark metal", new Color(0.055f, 0.057f, 0.062f), 0.4f, 0.4f);
        mTyre = Lit("Tyre", new Color(0.035f, 0.033f, 0.032f), 0.12f);
        mSteel = Lit("Worked steel", new Color(0.60f, 0.60f, 0.60f), 0.68f, 0.85f);
        mGalvanised = Lit("Galvanised sheet", new Color(0.66f, 0.68f, 0.70f), 0.48f, 0.55f, worn, ribbed);
        mGlass = Glass();
        mBarnRed = Lit("Barn red boards", new Color(0.46f, 0.10f, 0.065f), 0.12f, 0f, planks, planksN, 0.8f);
        mWhiteWood = Lit("White boards", new Color(0.84f, 0.80f, 0.72f), 0.15f, 0f, planks, planksN, 0.8f);
        mWood = Lit("Timber", new Color(0.44f, 0.30f, 0.18f), 0.1f, 0f, planks, planksN, 0.8f);
        mOldWood = Lit("Weathered timber", new Color(0.42f, 0.36f, 0.29f), 0.08f, 0f, planks, planksN, 1.3f);
        mRoof = Lit("Roof sheet", new Color(0.30f, 0.32f, 0.34f), 0.42f, 0.4f, worn, corrugated, 0.7f);
        mConcrete = Lit("Concrete", new Color(0.50f, 0.47f, 0.43f), 0.1f, 0f, worn);
        mWindow = Glow("Lit window", new Color(1f, 0.66f, 0.30f), 1.3f);
        mLamp = Glow("Headlamp", new Color(1f, 0.88f, 0.66f), 1.6f);
        mLedGreen = Glow("Green light", new Color(0.12f, 1f, 0.42f), 1.9f);
        mLedAmber = Glow("Amber light", new Color(1f, 0.50f, 0.08f), 2.0f);
        mRedGlow = Glow("Red light", new Color(1f, 0.08f, 0.04f), 2.4f);
        mSkin = Lit("Skin", new Color(0.62f, 0.42f, 0.30f), 0.25f);
        mHoodie = Lit("Hoodie", new Color(0.36f, 0.37f, 0.40f), 0.05f);
        mJeans = Lit("Jeans", new Color(0.09f, 0.13f, 0.22f), 0.05f);
        mShell = Lit("Bug shell", new Color(0.42f, 0.03f, 0.02f), 0.78f);
        mBeige = Lit("Old beige plastic", new Color(0.62f, 0.56f, 0.42f), 0.25f, 0f, worn);
        mBlackGlass = Lit("Dead screen", new Color(0.02f, 0.03f, 0.03f), 0.85f);
        mStraw = Lit("Straw", new Color(0.72f, 0.55f, 0.26f), 0.05f, 0f, planks, planksN, 3f);

        mSky = Custom("Farm/EveningSky", "Evening sky");
        mSky.SetVector("_SunDir", toSun);
        mGround = Custom("Farm/Ground", "Ground");
        mField = Custom("Farm/Field", "Field soil");
        mWeeds = Custom("Farm/Foliage", "Weeds");
        mWeeds.SetFloat("_InField", 1f);
        mWeeds.SetFloat("_Wind", 0.09f);
        mGrass = Custom("Farm/Foliage", "Grass");
        mGrass.SetFloat("_Wind", 0.05f);
        mWheat = Custom("Farm/Foliage", "Wheat");
        mWheat.SetFloat("_Wind", 0.16f);
        mTree = Custom("Farm/Foliage", "Leaves");
        mTree.SetFloat("_Bend", 0f);
        mTree.SetFloat("_Wind", 0.12f);
        mRack = Custom("Farm/Rack", "Server rack", true);
        mDust = Custom("Farm/SoftParticle", "Dust");
        mDust.SetTexture("_MainTex", puff);
        mClod = Lit("Soil clod", new Color(0.20f, 0.125f, 0.075f), 0.05f);
        mMarker = Glow("Objective marker", new Color(1f, 0.42f, 0.04f), 0.55f);
        EditorUtility.SetDirty(mSky);
    }

    static Material Glass()
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", new Color(0.55f, 0.68f, 0.70f, 0.13f));
        m.SetFloat("_Smoothness", 0.92f);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        m.SetShaderPassEnabled("ShadowCaster", false);
        m.SetShaderPassEnabled("DepthOnly", false);
        return Keep(m, "Cab glass");
    }

    /// <summary>Quality settings in the pipeline assets that came with the project.</summary>
    static void SetupPipeline()
    {
        var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
        Set(pipeline, "m_MSAA", 4);
        Set(pipeline, "m_ShadowDistance", 95f);
        Set(pipeline, "m_MainLightShadowmapResolution", 4096);
        Set(pipeline, "m_Cascade4Split", new Vector3(0.10f, 0.26f, 0.52f));
        Set(pipeline, "m_ShadowDepthBias", 0.6f);
        Set(pipeline, "m_ShadowNormalBias", 0.6f);
        Set(pipeline, "m_RequireOpaqueTexture", false);

        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath("Assets/Settings/PC_Renderer.asset"))
        {
            if (o == null || o.GetType().Name != "ScreenSpaceAmbientOcclusion") continue;
            Set(o, "m_Settings.Intensity", 1.1f);
            Set(o, "m_Settings.Radius", 0.45f);
            Set(o, "m_Settings.DirectLightingStrength", 0.3f);
        }

        PlayerSettings.colorSpace = ColorSpace.Linear;
    }

    static void SetupLight()
    {
        RenderSettings.skybox = mSky;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.72f, 0.82f, 1.0f);
        RenderSettings.ambientEquatorColor = new Color(0.74f, 0.66f, 0.60f);
        RenderSettings.ambientGroundColor = new Color(0.34f, 0.28f, 0.20f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.86f, 0.70f, 0.54f);
        RenderSettings.fogDensity = 0.0042f;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture = ReflectionCube();
        RenderSettings.reflectionIntensity = 0.8f;

        var sun = new GameObject("Evening sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.LookRotation(-toSun);
        sun.color = new Color(1f, 0.83f, 0.62f);
        sun.intensity = 2.6f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.92f;
        RenderSettings.sun = sun;

        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, "Assets/Generated/Evening look.asset");
        T Add<T>() where T : VolumeComponent
        {
            T c = profile.Add<T>(true);
            c.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(c, profile);
            return c;
        }
        Add<Tonemapping>().mode.value = TonemappingMode.ACES;
        var bloom = Add<Bloom>();
        bloom.threshold.value = 1.1f;
        bloom.intensity.value = 0.38f;
        bloom.scatter.value = 0.62f;
        bloom.tint.value = Color.white;
        var grade = Add<ColorAdjustments>();
        grade.postExposure.value = 0.12f;
        grade.contrast.value = 6f;
        grade.saturation.value = 6f;
        grade.colorFilter.value = Color.white;
        grade.hueShift.value = 0f;
        var vignette = Add<Vignette>();
        vignette.intensity.value = 0.20f;
        vignette.smoothness.value = 0.55f;
        vignette.color.value = new Color(0.08f, 0.04f, 0.02f);
        EditorUtility.SetDirty(profile);
        var volume = new GameObject("Colour grading").AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = profile;
    }

    /// <summary>A small hand-made cube map of the evening sky for reflections in paint and glass.</summary>
    static Cubemap ReflectionCube()
    {
        const int n = 64;
        var cube = new Cubemap(n, TextureFormat.RGBAHalf, true);
        Vector3[] f = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        Vector3[] u = { Vector3.back, Vector3.forward, Vector3.right, Vector3.right, Vector3.right, Vector3.left };
        Vector3[] v = { Vector3.down, Vector3.down, Vector3.forward, Vector3.back, Vector3.down, Vector3.down };
        for (int face = 0; face < 6; face++)
        {
            var c = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    Vector3 d = (f[face] + u[face] * ((x + 0.5f) / n * 2f - 1f) + v[face] * ((y + 0.5f) / n * 2f - 1f)).normalized;
                    Color sky = Color.Lerp(new Color(1f, 0.74f, 0.48f), new Color(0.40f, 0.54f, 0.74f), Mathf.SmoothStep(0f, 1f, d.y * 1.6f));
                    Color ground = new Color(0.20f, 0.17f, 0.09f);
                    Color k = Color.Lerp(ground, sky, Mathf.Clamp01(d.y * 12f + 0.5f));
                    k += new Color(1f, 0.62f, 0.3f) * Mathf.Pow(Mathf.Clamp01(Vector3.Dot(d, toSun)), 12f) * 1.2f;
                    c[y * n + x] = k;
                }
            cube.SetPixels(c, (CubemapFace)face);
        }
        cube.Apply(true);
        cube.SmoothEdges();
        AssetDatabase.CreateAsset(cube, "Assets/Generated/Textures/Sky reflection.cubemap");
        return cube;
    }
}
