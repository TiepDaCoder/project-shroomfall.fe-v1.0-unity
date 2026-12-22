using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// Command-line Windows build, run by publish.ps1 in the build repo:
/// Unity.exe -batchmode -quit -projectPath <project> -executeMethod BuildScript.BuildWindows -buildPath <folder>
public static class BuildScript
{
    #region Attributes
    #endregion

    #region Properties
    #endregion

    #region Methods
    public static void BuildWindows()
    {
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-buildPath");
        if (i < 0 || i + 1 >= args.Length)
        {
            Debug.LogError("BuildScript: missing -buildPath <folder>");
            EditorApplication.Exit(1);
            return;
        }

        // Same version as the itch push, so Application.version shows what players downloaded
        // Not "-version": Unity.exe takes that as "print the editor version and quit" and never builds
        int v = Array.IndexOf(args, "-buildVersion");
        if (v >= 0 && v + 1 < args.Length)
            PlayerSettings.bundleVersion = args[v + 1];

        var options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = System.IO.Path.Combine(args[i + 1], $"{PlayerSettings.productName}.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        var report = BuildPipeline.BuildPlayer(options);
        Debug.Log($"BuildScript: {report.summary.result}, {report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalErrors} errors");

        // Batch mode would otherwise exit 0 even when the build failed
        EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
    #endregion
}
