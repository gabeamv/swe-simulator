using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Menu  Prototype > Build Windows Player.  Also used from the command line.</summary>
public static class BuildTool
{
    [MenuItem("Prototype/Build Windows Player")]
    public static void BuildWindows()
    {
        PlayerSettings.productName = "ServerFarm";
        PlayerSettings.companyName = "Prototype";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1600;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        PlayerSettings.SplashScreen.show = false;

        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = "Builds/Windows/ServerFarm.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        });
        Debug.Log("Build " + report.summary.result + ", " + report.summary.totalSize / 1000000 + " MB, errors " + report.summary.totalErrors);
        if (report.summary.result != BuildResult.Succeeded && Application.isBatchMode) EditorApplication.Exit(1);
    }

    public static void RebuildAndBuild()
    {
        SceneBuilder.RebuildScene();
        BuildWindows();
    }
}
