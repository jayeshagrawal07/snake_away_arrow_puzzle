#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SnakeEscape.Application;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Compilation;
using UnityEngine;

namespace SnakeEscape.Editor
{
    /// <summary>
    /// Automatically detects imported Firebase Analytics, Firebase Crashlytics, and AppLovin MAX SDKs
    /// (whether installed via .unitypackage or UPM tarballs), maintains scripting define symbols safely,
    /// and provides a setup checklist under Tools > Snake Puzzle > Analytics &amp; AppLovin MAX Setup.
    /// </summary>
    [InitializeOnLoad]
    public sealed class SdkIntegrationWindow : EditorWindow
    {
        private const string FirebaseAnalyticsDefine = "FIREBASE_ANALYTICS_ENABLED";
        private const string FirebaseCrashlyticsDefine = "FIREBASE_CRASHLYTICS_ENABLED";
        private const string AppLovinMaxDefine = "APPLOVIN_MAX_ENABLED";

        private const string ConfigAssetFolder = "Assets/Resources";
        private const string ConfigAssetPath = "Assets/Resources/MonetizationSdkConfig.asset";
        private const string GoogleServicesJsonPath = "Assets/google-services.json";

        private static readonly string[] ManagedDefines =
        {
            FirebaseAnalyticsDefine,
            FirebaseCrashlyticsDefine,
            AppLovinMaxDefine
        };

        private Vector2 scrollPos;

        static SdkIntegrationWindow()
        {
            EditorApplication.delayCall += SyncScriptingDefines;
        }

        [MenuItem("Tools/Snake Puzzle/Analytics & AppLovin MAX Setup")]
        public static void OpenWindow()
        {
            SdkIntegrationWindow win = GetWindow<SdkIntegrationWindow>("Analytics & MAX Setup");
            win.minSize = new Vector2(480f, 440f);
            win.Show();
        }

        public static void SyncScriptingDefines()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
                return;

            DetectInstalledSdks(out bool hasFirebaseAnalytics, out bool hasFirebaseCrashlytics, out bool hasAppLovinMax);

            ApplyDefinesToTarget(NamedBuildTarget.Android, hasFirebaseAnalytics, hasFirebaseCrashlytics, hasAppLovinMax);
            ApplyDefinesToTarget(NamedBuildTarget.Standalone, hasFirebaseAnalytics, hasFirebaseCrashlytics, hasAppLovinMax);
        }

        private static void DetectInstalledSdks(
            out bool hasFirebaseAnalytics,
            out bool hasFirebaseCrashlytics,
            out bool hasAppLovinMax)
        {
            hasFirebaseAnalytics = HasLoadedType("Firebase.Analytics.FirebaseAnalytics");
            hasFirebaseCrashlytics = HasLoadedType("Firebase.Crashlytics.Crashlytics");
            hasAppLovinMax = HasLoadedType("MaxSdk") && HasLoadedType("MaxSdkCallbacks");
        }

        private static bool HasLoadedType(string fullTypeName)
        {
            UnityEditor.Compilation.Assembly[] unityAssemblies = CompilationPipeline.GetAssemblies();
            var candidateAssemblyNames = new HashSet<string>(StringComparer.Ordinal)
            {
                "Assembly-CSharp",
                "Firebase.Analytics",
                "Firebase.Crashlytics",
                "MaxSdk.Scripts"
            };

            for (int i = 0; i < unityAssemblies.Length; i++)
            {
                UnityEditor.Compilation.Assembly asm = unityAssemblies[i];
                if (asm == null)
                    continue;

                if (!string.IsNullOrEmpty(asm.name))
                    candidateAssemblyNames.Add(asm.name);

                if (asm.compiledAssemblyReferences != null)
                {
                    for (int r = 0; r < asm.compiledAssemblyReferences.Length; r++)
                    {
                        string refName = Path.GetFileNameWithoutExtension(asm.compiledAssemblyReferences[r]);
                        if (!string.IsNullOrEmpty(refName))
                            candidateAssemblyNames.Add(refName);
                    }
                }
            }

            foreach (string asmName in candidateAssemblyNames)
            {
                if (Type.GetType($"{fullTypeName}, {asmName}", throwOnError: false) != null)
                    return true;
            }
            return false;
        }

        private static void ApplyDefinesToTarget(
            NamedBuildTarget target,
            bool hasFirebaseAnalytics,
            bool hasFirebaseCrashlytics,
            bool hasAppLovinMax)
        {
            string raw = PlayerSettings.GetScriptingDefineSymbols(target) ?? string.Empty;
            var current = raw
                .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => !string.IsNullOrEmpty(s))
                .ToList();

            var updated = new List<string>(current.Count + ManagedDefines.Length);
            foreach (string symbol in current)
            {
                if (!ManagedDefines.Contains(symbol, StringComparer.Ordinal))
                    updated.Add(symbol);
            }

            if (hasFirebaseAnalytics) updated.Add(FirebaseAnalyticsDefine);
            if (hasFirebaseCrashlytics) updated.Add(FirebaseCrashlyticsDefine);
            if (hasAppLovinMax) updated.Add(AppLovinMaxDefine);

            string currentJoined = string.Join(";", current.Distinct(StringComparer.Ordinal).OrderBy(s => s, StringComparer.Ordinal));
            string updatedJoined = string.Join(";", updated.Distinct(StringComparer.Ordinal).OrderBy(s => s, StringComparer.Ordinal));
            if (string.Equals(currentJoined, updatedJoined, StringComparison.Ordinal))
                return;

            PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", updated.Distinct(StringComparer.Ordinal)));
        }

        private void OnGUI()
        {
            scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

            GUILayout.Space(8f);
            EditorGUILayout.LabelField("Snake Puzzle — Free Analytics & Mediation Stack", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Recommended Free Stack:\n" +
                "• Google Analytics for Firebase + Firebase Crashlytics (unlimited MAUs)\n" +
                "• AppLovin MAX In-App Bidding Mediation + built-in Google UMP Consent Flow (no software fee)\n" +
                "• Winning-bid ILRD revenue automatically forwards from AppLovin MAX into Firebase ad_impression",
                MessageType.Info);

            DetectInstalledSdks(out bool hasFirebaseAnalytics, out bool hasFirebaseCrashlytics, out bool hasAppLovinMax);
            bool hasGoogleServicesJson = File.Exists(GoogleServicesJsonPath);
            MonetizationSdkConfig config = AssetDatabase.LoadAssetAtPath<MonetizationSdkConfig>(ConfigAssetPath);
            string androidPackageId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);

            GUILayout.Space(6f);
            EditorGUILayout.LabelField("1. Android & Firebase Status", EditorStyles.boldLabel);
            DrawStatusRow("Android Package Name", !string.IsNullOrEmpty(androidPackageId), androidPackageId);
            DrawStatusRow("Android Min SDK >= 26", (int)PlayerSettings.Android.minSdkVersion >= 26, PlayerSettings.Android.minSdkVersion.ToString());
            DrawStatusRow("Assets/google-services.json", hasGoogleServicesJson, hasGoogleServicesJson ? "Found" : "Missing — download from Firebase Console");
            DrawStatusRow("Firebase Analytics SDK", hasFirebaseAnalytics, hasFirebaseAnalytics ? FirebaseAnalyticsDefine : "Import FirebaseAnalytics package");
            DrawStatusRow("Firebase Crashlytics SDK", hasFirebaseCrashlytics, hasFirebaseCrashlytics ? FirebaseCrashlyticsDefine : "Import FirebaseCrashlytics package");

            GUILayout.Space(8f);
            EditorGUILayout.LabelField("2. AppLovin MAX Mediation Status", EditorStyles.boldLabel);
            DrawStatusRow("AppLovin MAX Unity Plugin", hasAppLovinMax, hasAppLovinMax ? AppLovinMaxDefine : "Import AppLovin MAX package");
            DrawStatusRow("MonetizationSdkConfig.asset", config != null, config != null ? ConfigAssetPath : "Not created yet");

            if (config != null)
            {
                List<string> issues = config.ValidateForPlatform(RuntimePlatform.Android);
                if (issues.Count > 0)
                {
                    EditorGUILayout.HelpBox(
                        "Config still needs your dashboard keys/IDs:\n• " + string.Join("\n• ", issues),
                        MessageType.Warning);
                }
                else
                {
                    EditorGUILayout.HelpBox("All Android AppLovin MAX & Privacy fields are populated.", MessageType.Info);
                }
            }

            GUILayout.Space(10f);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(config == null ? "Create MonetizationSdkConfig.asset" : "Select MonetizationSdkConfig.asset", GUILayout.Height(30f)))
            {
                SelectOrCreateConfigAsset();
            }
            if (GUILayout.Button("Re-Scan Installed SDKs", GUILayout.Height(30f)))
            {
                SyncScriptingDefines();
                AssetDatabase.Refresh();
            }
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(8f);
            EditorGUILayout.LabelField("3. Free SDK Download Links", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Firebase Console"))
                UnityEngine.Application.OpenURL("https://console.firebase.google.com/");
            if (GUILayout.Button("Firebase Unity SDK Releases"))
                UnityEngine.Application.OpenURL("https://github.com/firebase/firebase-unity-sdk/releases");
            if (GUILayout.Button("AppLovin MAX Unity Releases"))
                UnityEngine.Application.OpenURL("https://github.com/AppLovin/AppLovin-MAX-Unity-Plugin/releases");
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndScrollView();
        }

        private static void DrawStatusRow(string label, bool ok, string detail)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(ok ? "[OK] " + label : "[..] " + label, GUILayout.Width(220f));
            EditorGUILayout.LabelField(detail ?? string.Empty, EditorStyles.wordWrappedLabel);
            EditorGUILayout.EndHorizontal();
        }

        private static void SelectOrCreateConfigAsset()
        {
            if (!AssetDatabase.IsValidFolder(ConfigAssetFolder))
                AssetDatabase.CreateFolder("Assets", "Resources");

            MonetizationSdkConfig asset = AssetDatabase.LoadAssetAtPath<MonetizationSdkConfig>(ConfigAssetPath);
            if (asset == null)
            {
                asset = CreateInstance<MonetizationSdkConfig>();
                AssetDatabase.CreateAsset(asset, ConfigAssetPath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            EditorUtility.FocusProjectWindow();
            Selection.activeObject = asset;
        }
    }
}
#endif
