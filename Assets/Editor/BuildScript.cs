using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace NaiwaJump.EditorTools
{
    /// <summary>
    /// 建置 Windows 版。
    /// - 在 Unity 裡：上方選單「奶蛙 > 建置 Windows 版」
    /// - GitHub Actions 自動建置會呼叫 BuildWindowsCI
    /// </summary>
    public static class BuildScript
    {
        const string ScenePath = "Assets/Scenes/New Scene.unity";

        [MenuItem("奶蛙/建置 Windows 版")]
        public static void BuildWindowsMenu()
        {
            Build("Builds/Windows/NaiwaJump.exe");
            EditorUtility.RevealInFinder("Builds/Windows/NaiwaJump.exe");
        }

        [MenuItem("奶蛙/開啟遊戲場景 (New Scene)")]
        public static void OpenScene()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
        }

        public static void BuildWindowsCI()
        {
            string path = GetArg("-customBuildPath");
            if (string.IsNullOrEmpty(path)) path = "build/StandaloneWindows64/NaiwaJump.exe";
            if (!path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) path += ".exe";
            Build(path);
        }

        static void Build(string path)
        {
            PlayerSettings.companyName = "Naiwa";
            PlayerSettings.productName = "奶蛙踩雲朵";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 945;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[NaiwaJump] Build result: {report.summary.result}, size {report.summary.totalSize} bytes, path {path}");
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("Build failed: " + report.summary.result);
        }

        static string GetArg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}
