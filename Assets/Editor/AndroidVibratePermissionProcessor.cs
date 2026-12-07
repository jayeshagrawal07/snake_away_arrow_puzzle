#if UNITY_EDITOR && UNITY_ANDROID
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor.Android;
using UnityEngine;

namespace SnakeEscape.Editor
{
    /// <summary>
    /// Ensures generated Android Gradle manifests declare android.permission.VIBRATE even when
    /// runtime vibration uses AndroidJNI Vibrator/VibrationEffect APIs instead of Handheld.Vibrate().
    /// </summary>
    public sealed class AndroidVibratePermissionProcessor : IPostGenerateGradleAndroidProject
    {
        private const string VibratePermission = "android.permission.VIBRATE";

        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            if (string.IsNullOrEmpty(path))
                return;

            string[] candidateManifests =
            {
                Path.Combine(path, "src", "main", "AndroidManifest.xml"),
                Path.Combine(path, "unityLibrary", "src", "main", "AndroidManifest.xml")
            };

            foreach (string manifestPath in candidateManifests.Distinct())
            {
                if (!File.Exists(manifestPath))
                    continue;

                EnsureVibratePermission(manifestPath);
            }
        }

        private static void EnsureVibratePermission(string manifestPath)
        {
            XDocument doc = XDocument.Load(manifestPath);
            XElement root = doc.Root;
            if (root == null)
                return;

            XNamespace androidNs = "http://schemas.android.com/apk/res/android";
            bool alreadyDeclared = root
                .Elements("uses-permission")
                .Any(elem => string.Equals(
                    (string)elem.Attribute(androidNs + "name"),
                    VibratePermission,
                    System.StringComparison.Ordinal));

            if (alreadyDeclared)
                return;

            XElement vibrateNode = new XElement(
                "uses-permission",
                new XAttribute(androidNs + "name", VibratePermission));

            XElement lastPermission = root.Elements("uses-permission").LastOrDefault();
            if (lastPermission != null)
                lastPermission.AddAfterSelf(vibrateNode);
            else
                root.AddFirst(vibrateNode);

            doc.Save(manifestPath);
            Debug.Log($"[AndroidVibratePermissionProcessor] Added {VibratePermission} to '{manifestPath}'.");
        }
    }
}
#endif
