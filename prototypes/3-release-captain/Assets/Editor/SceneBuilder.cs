using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ReleaseCaptain.EditorTools
{
    /// <summary>
    /// Menu: Prototype > Rebuild Scene. Generates every mesh, material and texture, then saves Assets/Scenes/Main.unity.
    /// Hand edits to the scene are lost when you rebuild, so change the builder scripts for anything you want to keep.
    /// </summary>
    public static class SceneBuilder
    {
        public static readonly Vector3 Eye = new Vector3(0, 1.38f, 0);
        public static readonly Vector3 SunDirection = new Vector3(-0.62f, 0.23f, 0.78f).normalized; // same as DawnSky.hlsl
        const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("Prototype/Rebuild Scene")]
        public static void Rebuild()
        {
            TuneRenderer();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Kit.Begin();

            var director = new GameObject("Flight director").AddComponent<FlightDirector>();
            director.checklist = Checklist();
            new GameObject("Sound board").AddComponent<SoundBoard>();

            CockpitBuilder.Build(director);
            var world = WorldBuilder.Build(director, Eye);
            var hud = HudBuilder.Build(director);
            director.hud = hud;

            var camGo = new GameObject("Pilot camera") { tag = "MainCamera" };
            camGo.transform.position = Eye;
            camGo.transform.rotation = Quaternion.Euler(16, 0, 0);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.04f; cam.farClipPlane = 14000; cam.fieldOfView = 54; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            camGo.AddComponent<AudioListener>();
            var extra = cam.GetUniversalAdditionalCameraData();
            extra.renderPostProcessing = true; extra.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var pilot = camGo.AddComponent<PilotCamera>();
            pilot.director = director; pilot.hud = hud; hud.pilot = pilot;

            world.ambience = Lighting();
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.DeleteAsset("Assets/Scenes/SampleScene.unity");
            ApplyPlayerSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("Scene rebuilt.");
        }

        /// <summary>For the command line: -executeMethod ReleaseCaptain.EditorTools.SceneBuilder.RebuildAndBuild</summary>
        public static void RebuildAndBuild() { Rebuild(); BuildPlayer(); }

        [MenuItem("Prototype/Build Windows Player")]
        public static void BuildPlayer()
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, locationPathName = "Builds/Windows/ReleaseCaptain.exe",
                target = BuildTarget.StandaloneWindows64, options = BuildOptions.None,
            });
            Debug.Log($"Build {report.summary.result}: {report.summary.totalErrors} errors, {report.summary.totalSize / 1048576} MB");
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        static void ApplyPlayerSettings()
        {
            PlayerSettings.productName = "ReleaseCaptain";
            PlayerSettings.companyName = "Prototype";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
        }

        static ChecklistItem[] Checklist() => new[]
        {
            new ChecklistItem { title = "Run tests", runSeconds = 3f,
                explanation = "Automatic checks try out the new code before any customer does. They catch the obvious breakages cheaply.",
                ifSkipped = "The tests can only run before take-off. Any bugs they would have caught are now live." },
            new ChecklistItem { title = "Database backup", runSeconds = 3f,
                explanation = "A fresh copy of all customer data. If the release damages anything, this is how you get it back.",
                ifSkipped = "It is too late to save a clean copy now that the new version is writing data." },
            new ChecklistItem { title = "Feature flags", runSeconds = 2f,
                explanation = "A flag is an off-switch for one feature. If that feature misbehaves, you can turn it off without undoing the whole release.",
                ifSkipped = "The features shipped without off-switches, so a bad setting will hit harder." },
            new ChecklistItem { title = "Monitoring", runSeconds = 2f,
                explanation = "Live measurements from every server. Without it, your dials run late and no warning light will come on.",
                ifSkipped = "" },
            new ChecklistItem { title = "Page on-call", runSeconds = 2f,
                explanation = "One engineer is told to stand by. When something breaks, help is minutes away instead of asleep.",
                ifSkipped = "Nobody was told to stand by, so every fix will take longer." },
        };

        // --------------------------------------------------------------- lighting

        static CabinAmbience Lighting()
        {
            var sun = new GameObject("Dawn sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.LookRotation(-SunDirection);
            sun.color = new Color(1f, 0.70f, 0.44f); sun.intensity = 2.6f;
            sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.92f;
            RenderSettings.sun = sun;
            RenderSettings.skybox = null;
            RenderSettings.fog = false; // the landscape shader does its own haze
            var ambience = new GameObject("Cabin ambience").AddComponent<CabinAmbience>();
            ambience.sun = sun; ambience.sunIntensity = sun.intensity;
            ambience.Apply(0f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = CabinReflection();
            RenderSettings.reflectionIntensity = 0.8f;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, Kit.Folder + "/Dawn look.asset");
            T Add<T>() where T : VolumeComponent { var c = profile.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, profile); return c; }
            Add<Tonemapping>().mode.value = TonemappingMode.ACES;
            var bloom = Add<Bloom>(); bloom.threshold.value = 1.1f; bloom.intensity.value = 0.45f; bloom.scatter.value = 0.62f;
            var grade = Add<ColorAdjustments>(); grade.postExposure.value = 0.35f; grade.contrast.value = 6; grade.saturation.value = 4;
            var vig = Add<Vignette>(); vig.intensity.value = 0.20f; vig.smoothness.value = 0.5f;
            var volume = new GameObject("Look (post-processing)").AddComponent<Volume>();
            volume.isGlobal = true; volume.priority = 1; volume.sharedProfile = profile;
            return ambience;
        }

        /// <summary>A small painted cube map: bright windows ahead, dim cabin behind. Metal parts reflect it.</summary>
        static Cubemap CabinReflection()
        {
            const int S = 64;
            var cube = new Cubemap(S, TextureFormat.RGBAHalf, true);
            for (int f = 0; f < 6; f++)
            {
                var px = new Color[S * S];
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float u = (x + 0.5f) / S * 2 - 1, v = 1 - (y + 0.5f) / S * 2;
                        Vector3 d = ((CubemapFace)f switch
                        {
                            CubemapFace.PositiveX => new Vector3(1, v, -u), CubemapFace.NegativeX => new Vector3(-1, v, u),
                            CubemapFace.PositiveY => new Vector3(u, 1, -v), CubemapFace.NegativeY => new Vector3(u, -1, v),
                            CubemapFace.PositiveZ => new Vector3(u, v, 1), _ => new Vector3(-u, v, -1),
                        }).normalized;
                        float window = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-0.12f, 0.0f, d.y)) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.50f, 0.38f, d.y)) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-0.6f, -0.3f, d.z));
                        Color cabin = Color.Lerp(new Color(0.05f, 0.05f, 0.055f), new Color(0.20f, 0.19f, 0.18f), d.y * 0.5f + 0.5f);
                        float sun = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(d, SunDirection)), 24);
                        Color sky = Color.Lerp(new Color(0.55f, 0.55f, 0.68f), new Color(1.0f, 0.70f, 0.45f), d.z * 0.5f + 0.5f) + new Color(3f, 1.9f, 1f) * sun;
                        px[y * S + x] = Color.Lerp(cabin, sky, window);
                    }
                cube.SetPixels(px, (CubemapFace)f);
            }
            cube.Apply(true);
            AssetDatabase.CreateAsset(cube, Kit.Folder + "/Cabin reflection.asset");
            return cube;
        }

        /// <summary>Settings on the render pipeline assets that suit a small, detailed interior.</summary>
        static void TuneRenderer()
        {
            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            var so = new SerializedObject(rp);
            so.FindProperty("m_MSAA").intValue = 4;
            so.FindProperty("m_ShadowDistance").floatValue = 9f;
            so.FindProperty("m_MainLightShadowmapResolution").intValue = 4096;
            so.FindProperty("m_ShadowDepthBias").floatValue = 0.3f;
            so.FindProperty("m_ShadowNormalBias").floatValue = 0.3f;
            so.FindProperty("m_RequireOpaqueTexture").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rp);
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath("Assets/Settings/PC_Renderer.asset").Where(o => o && o.name == "ScreenSpaceAmbientOcclusion"))
            {
                var ao = new SerializedObject(o);
                ao.FindProperty("m_Settings.Intensity").floatValue = 1.6f;
                ao.FindProperty("m_Settings.Radius").floatValue = 0.045f;
                ao.FindProperty("m_Settings.DirectLightingStrength").floatValue = 0.3f;
                ao.FindProperty("m_Settings.Falloff").floatValue = 8f;
                ao.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(o);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
