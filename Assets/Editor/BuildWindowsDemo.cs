#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildWindowsDemo
{
    private const string OutputDirectory = "Builds/WindowsDemo";
    private const string OutputExe = "GunsmithSimulatorDemo.exe";

    [MenuItem("Clanker Studios/Build Windows 5-Night Demo")]
    public static void BuildFromMenu()
    {
        BuildDemo(false);
    }

    public static void BuildFromCommandLine()
    {
        bool ok = BuildDemo(true);
        if (!ok)
            EditorApplication.Exit(1);
    }

    private static bool BuildDemo(bool commandLine)
    {
        RunRules.IsDemoMode = true;

        string[] scenes = EnabledScenePaths();
        if (scenes.Length == 0)
        {
            Debug.LogError("No enabled scenes in Editor Build Settings.");
            return false;
        }

        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string outputDir = Path.Combine(projectRoot, OutputDirectory);
        Directory.CreateDirectory(outputDir);
        string location = Path.Combine(outputDir, OutputExe);

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = location,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        bool succeeded = report != null && report.summary.result == BuildResult.Succeeded;
        if (succeeded)
            Debug.Log("Windows 5-night demo built: " + location);
        else
            Debug.LogError("Windows 5-night demo build failed.");

        if (commandLine && !succeeded)
            return false;
        return succeeded;
    }

    private static string[] EnabledScenePaths()
    {
        var scenes = EditorBuildSettings.scenes;
        int count = 0;
        for (int i = 0; i < scenes.Length; i++)
            if (scenes[i] != null && scenes[i].enabled) count++;

        var paths = new string[count];
        int index = 0;
        for (int i = 0; i < scenes.Length; i++)
        {
            if (scenes[i] == null || !scenes[i].enabled) continue;
            paths[index++] = scenes[i].path;
        }
        return paths;
    }
}
#endif
