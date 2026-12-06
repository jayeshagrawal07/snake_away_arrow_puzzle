using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SnakeEscape.Editor.Validation
{
    /// <summary>
    /// Batchmode entrypoint for building the standalone release-configured Android APK.
    /// </summary>
    public static class AndroidReleaseBuild
    {
        public static void BuildLatestApk()
        {
            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                throw new BuildFailedException("No enabled scenes found in EditorBuildSettings.");
            }

            string outputDirectory = Path.Combine(Directory.GetCurrentDirectory(), "Builds", "Android");
            Directory.CreateDirectory(outputDirectory);
            string outputPath = Path.Combine(outputDirectory, "SnakePuzzle_Latest.apk");

            EditorUserBuildSettings.buildAppBundle = false;

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            });

            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new BuildFailedException(
                    $"AndroidReleaseBuild failed with result {report.summary.result} " +
                    $"({report.summary.totalErrors} errors, {report.summary.totalWarnings} warnings).");
            }

            long byteCount = File.Exists(outputPath) ? new FileInfo(outputPath).Length : 0L;
            Debug.Log($"[AndroidReleaseBuild] Built APK at '{outputPath}' ({byteCount} bytes) in {report.summary.totalTime.TotalSeconds:F1}s.");
        }
    }
}
