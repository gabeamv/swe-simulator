using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Menu items for building the Windows version. The Batch methods are for the command line.</summary>
public static class BuildTools
{
    [MenuItem("Prototype/Build Windows Player")]
    public static bool BuildWindows()
    {
        PlayerSettings.productName = "Dev Hunt Siege";
        PlayerSettings.companyName = "Prototypes";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1600;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = "Builds/Windows/DevHuntSiege.exe",
            target = BuildTarget.StandaloneWindows64
        });
        Debug.Log("Build " + report.summary.result + ", errors: " + report.summary.totalErrors);
        return report.summary.result == BuildResult.Succeeded;
    }

    public static void BatchRebuildScene() => SceneBuilder.Rebuild();

    public static void BatchRebuildAndBuild()
    {
        SceneBuilder.Rebuild();
        if (!BuildWindows()) EditorApplication.Exit(2);
    }
}
