#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// One-click menu and batchmode entrypoint for building the test Android APK.
/// </summary>
public static class OneClickApkBuilder
{
    private const string OutputApkRelativePath = "Builds/SnakePuzzle_Test.apk";

    [MenuItem("Tools/Build Test APK")]
    public static void BuildAndroidApk()
    {
        EditorUserBuildSettings.buildAppBundle = false;

        string[] scenes = CollectBuildScenes();
        if (scenes.Length == 0)
        {
            const string noScenesMessage = "[OneClickApkBuilder] Build aborted: no enabled or fallback scenes found.";
            Debug.LogError(noScenesMessage);
            throw new BuildFailedException(noScenesMessage);
        }

        string buildsDir = Path.GetDirectoryName(OutputApkRelativePath);
        if (!string.IsNullOrEmpty(buildsDir))
        {
            Directory.CreateDirectory(buildsDir);
        }

        string fullApkPath = Path.GetFullPath(OutputApkRelativePath);
        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutputApkRelativePath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
        {
            string failureDetails = FormatFailureMessage(report);
            Debug.LogError(failureDetails);
            throw new BuildFailedException(failureDetails);
        }

        long apkBytes = File.Exists(fullApkPath) ? new FileInfo(fullApkPath).Length : 0L;
        Debug.Log(
            $"[OneClickApkBuilder] Android APK built successfully: '{fullApkPath}' ({apkBytes} bytes) in {report.summary.totalTime.TotalSeconds:F1}s.");
    }

    private static string[] CollectBuildScenes()
    {
        string[] enabledScenes = EditorBuildSettings.scenes
            .Where(scene => scene != null && scene.enabled && !string.IsNullOrEmpty(scene.path))
            .Select(scene => scene.path)
            .ToArray();
        if (enabledScenes.Length > 0)
        {
            return enabledScenes;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.IsValid() && !string.IsNullOrEmpty(activeScene.path))
        {
            return new[] { activeScene.path };
        }

        const string defaultMainScene = "Assets/snake chain game.unity";
        if (File.Exists(defaultMainScene))
        {
            return new[] { defaultMainScene };
        }

        string[] sceneGuids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets" });
        string fallbackScene = sceneGuids
            .Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(path => !string.IsNullOrEmpty(path) && !path.Contains("_Recovery"));

        return string.IsNullOrEmpty(fallbackScene) ? Array.Empty<string>() : new[] { fallbackScene };
    }

    private static string FormatFailureMessage(BuildReport report)
    {
        StringBuilder sb = new StringBuilder();
        sb.Append($"[OneClickApkBuilder] Build failed with result {report.summary.result} ");
        sb.Append($"({report.summary.totalErrors} error(s), {report.summary.totalWarnings} warning(s)).");

        if (report.steps != null)
        {
            foreach (BuildStep step in report.steps)
            {
                if (step.messages == null) continue;
                foreach (BuildStepMessage msg in step.messages)
                {
                    if (msg.type == LogType.Error || msg.type == LogType.Exception || msg.type == LogType.Assert)
                    {
                        sb.AppendLine();
                        sb.Append($"[{step.name}] {msg.content}");
                    }
                }
            }
        }

        return sb.ToString();
    }
}
#endif
