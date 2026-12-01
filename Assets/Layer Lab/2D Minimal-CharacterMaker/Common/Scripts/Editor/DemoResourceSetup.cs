using System.IO;
using TMPro;
using UnityEditor;

using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LayerLab.ArtMakerUnity.Editor
{
    /// <summary>Installs missing TMP essentials for a fresh demo project; never overwrites an existing setup.</summary>
    [InitializeOnLoad]
    public static class DemoResourceSetup
    {
        private const string AttemptKey = "LayerLab.CharacterMaker.TMPEssentialsAttempted";
        private static bool importing;

        static DemoResourceSetup()
        {
            EditorSceneManager.sceneOpened += OnSceneOpened;
            EditorApplication.delayCall += CheckOpenDemo;
        }

        private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
            EditorApplication.delayCall += CheckOpenDemo;
        }

        public static bool EssentialsAvailable => Resources.Load<TMP_Settings>("TMP Settings") != null
            && Shader.Find("TextMeshPro/Distance Field") != null;

        [MenuItem("Tools/Layer Lab/Character Maker/Check Demo Resources")]
        public static void CheckFromMenu()
        {
            SessionState.SetBool(AttemptKey, false);
            CheckOpenDemo();
        }

        private static void CheckOpenDemo()
        {
            if (importing || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                return;
            if (Object.FindObjectsOfType<DemoControl>(true).Length == 0 || EssentialsAvailable)
                return;
            if (SessionState.GetBool(AttemptKey, false)) return;
            SessionState.SetBool(AttemptKey, true);

            // Do not replace a purchaser's existing TMP resources or custom settings.
            if (Directory.Exists("Assets/TextMesh Pro"))
            {
                Debug.LogWarning("Character Maker: TMP essentials are incomplete. Use Window > TextMeshPro > Import TMP Essential Resources. Existing resources have not been changed.");
                if (!Application.isBatchMode)
                    EditorApplication.ExecuteMenuItem("Window/TextMeshPro/Import TMP Essential Resources");
                return;
            }

            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(TMP_Text).Assembly);
            string archive = package == null ? null : Path.Combine(package.resolvedPath,
                "Package Resources/TMP Essential Resources.unitypackage");
            if (string.IsNullOrEmpty(archive) || !File.Exists(archive))
            {
                Debug.LogWarning("Character Maker: import TMP Essential Resources from Window > TextMeshPro before running the demo.");
                return;
            }
            importing = true;
            AssetDatabase.importPackageCompleted += OnImported;
            AssetDatabase.importPackageFailed += OnFailed;
            AssetDatabase.importPackageCancelled += OnCancelled;
            Debug.Log("Character Maker: importing Unity's TMP Essential Resources for this fresh project.");
            AssetDatabase.ImportPackage(archive, false);
        }

        private static void Unsubscribe()
        {
            importing = false;
            AssetDatabase.importPackageCompleted -= OnImported;
            AssetDatabase.importPackageFailed -= OnFailed;
            AssetDatabase.importPackageCancelled -= OnCancelled;
        }
        private static void OnImported(string packageName) { Unsubscribe(); }
        private static void OnCancelled(string packageName) { Unsubscribe(); }
        private static void OnFailed(string packageName, string error)
        {
            Unsubscribe();
            Debug.LogWarning("Character Maker: TMP Essentials import failed: " + error);
        }
    }
}
