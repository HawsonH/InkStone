using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class InkStoneAndroidBuild
{
    private const string DefaultOutputPath = "Builds/Android/InkStone.apk";

    public static void BuildApk()
    {
        var scenes = EditorBuildSettings.scenes
            .Where(scene => scene.enabled && !string.IsNullOrWhiteSpace(scene.path))
            .Select(scene => scene.path)
            .ToArray();

        if (scenes.Length == 0)
        {
            throw new InvalidOperationException("No enabled scenes were found in EditorBuildSettings.");
        }

        var outputPath = Path.GetFullPath(DefaultOutputPath);
        var outputDirectory = Path.GetDirectoryName(outputPath);
        if (string.IsNullOrEmpty(outputDirectory))
        {
            throw new InvalidOperationException($"Invalid APK output path: {outputPath}");
        }

        Directory.CreateDirectory(outputDirectory);
        if (File.Exists(outputPath))
        {
            File.Delete(outputPath);
        }

        // Batch builds must not inherit stale machine-specific Android tool paths.
        EditorPrefs.SetBool("JdkUseEmbedded", true);
        EditorPrefs.SetBool("SdkUseEmbedded", true);
        EditorPrefs.SetBool("NdkUseEmbedded", true);
        EditorPrefs.SetBool("GradleUseEmbedded", true);

        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.development = false;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

        Debug.Log($"Building InkStone Android APK with {scenes.Length} scenes to {outputPath}");

        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outputPath,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None,
        });

        if (report.summary.result != BuildResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"Android APK build failed: {report.summary.result}, " +
                $"errors={report.summary.totalErrors}, warnings={report.summary.totalWarnings}");
        }

        Debug.Log(
            $"Android APK build succeeded: {outputPath} " +
            $"({report.summary.totalSize} bytes, {report.summary.totalTime}).");
    }
}
