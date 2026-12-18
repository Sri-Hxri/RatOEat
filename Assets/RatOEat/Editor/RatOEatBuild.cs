using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RatOEat.EditorTools
{
    /// <summary>One-click builds for itch.io: RatOEat > Build Web (itch.io) / Build Windows / Build Both.</summary>
    public static class RatOEatBuild
    {
        const string Scene = "Assets/RatOEat/Scenes/RatOEat.unity";
        const string Icon = "Assets/RatOEat/Branding/icon.png";
        public const string Version = "2.0.0";

        [MenuItem("RatOEat/Build Web (itch.io)", priority = 1)]
        public static void BuildWeb() => Build(BuildTarget.WebGL);

        [MenuItem("RatOEat/Build Windows", priority = 2)]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64);

        [MenuItem("RatOEat/Build Both", priority = 3)]
        public static void BuildBoth()
        {
            if (Build(BuildTarget.WebGL)) Build(BuildTarget.StandaloneWindows64);
        }

        [MenuItem("RatOEat/Open Builds Folder", priority = 20)]
        public static void OpenFolder()
        {
            Directory.CreateDirectory("Builds");
            EditorUtility.RevealInFinder(Path.GetFullPath("Builds"));
        }

        static void Common()
        {
            PlayerSettings.companyName = "Sri-Hxri";
            PlayerSettings.productName = "rat O eat";
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.runInBackground = false;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Icon);
            if (icon != null)
            {
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
                PlayerSettings.SetIcons(NamedBuildTarget.Standalone, new[] { icon }, IconKind.Any);
            }

            // Shaders that the game only looks up by name at runtime must be included explicitly.
            AlwaysInclude("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            AlwaysInclude("Universal Render Pipeline/2D/Sprite-Lit-Default");
            AlwaysInclude("TextMeshPro/Mobile/Distance Field");
            AlwaysInclude("TextMeshPro/Distance Field");

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
        }

        static void AlwaysInclude(string shaderName)
        {
            var shader = Shader.Find(shaderName);
            if (shader == null) { Debug.LogWarning("[RatOEat] Shader not found: " + shaderName); return; }
            var gs = AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/GraphicsSettings.asset");
            var so = new SerializedObject(gs);
            var arr = so.FindProperty("m_AlwaysIncludedShaders");
            for (int i = 0; i < arr.arraySize; i++)
                if (arr.GetArrayElementAtIndex(i).objectReferenceValue == shader) return;
            arr.InsertArrayElementAtIndex(arr.arraySize);
            arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = shader;
            so.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
        }

        static bool Build(BuildTarget target)
        {
            Directory.CreateDirectory("Builds");
            Common();
            string path;
            var group = BuildPipeline.GetBuildTargetGroup(target);
            if (target == BuildTarget.WebGL)
            {
                PlayerSettings.WebGL.template = "PROJECT:RatOEat";
                // itch.io serves files without Content-Encoding headers, so use gzip + JS decompression fallback.
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
                PlayerSettings.WebGL.decompressionFallback = true;
                PlayerSettings.WebGL.dataCaching = true;
                PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
                PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Low);
                path = "Builds/Web";
            }
            else
            {
                PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.Low);
                path = "Builds/Windows/RatOEat.exe";
            }

            if (Directory.Exists(target == BuildTarget.WebGL ? "Builds/Web" : "Builds/Windows"))
                Directory.Delete(target == BuildTarget.WebGL ? "Builds/Web" : "Builds/Windows", true);

            if (EditorUserBuildSettings.activeBuildTarget != target)
                EditorUserBuildSettings.SwitchActiveBuildTarget(group, target);

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                locationPathName = path,
                target = target,
                targetGroup = group,
                options = BuildOptions.None
            });
            var s = report.summary;
            string msg = $"[RatOEat] {target} build {s.result}: {s.totalSize / (1024f * 1024f):0.0} MB, {s.totalErrors} errors, {s.totalTime.TotalSeconds:0}s -> {Path.GetFullPath(path)}";
            File.WriteAllText($"Builds/last_build_{target}.txt", msg);
            if (s.result == BuildResult.Succeeded) Debug.Log(msg); else Debug.LogError(msg);
            return s.result == BuildResult.Succeeded;
        }
    }
}
