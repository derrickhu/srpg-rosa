using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Wujin.EditorTools
{
    public static class ProjectSetup
    {
        const string ScenePath = "Assets/Scenes/Main.scene";

        [MenuItem("无尽纹章/初始化主场景")]
        public static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory("Assets/Scenes");
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        [MenuItem("无尽纹章/同步默认战棋数值配置")]
        public static void SyncAllAssets()
        {
            EnsureScene();
            SrpgBalanceWindow.SyncDefaultJson();
            AssetDatabase.SaveAssets();
        }

        [MenuItem("无尽纹章/打包 Mac 演示版")]
        public static void BuildMac()
        {
            SyncAllAssets();
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 960;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Build/WujinWenzhang.app",
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None
            });
            Debug.Log($"[构建] 结果 {report.summary.result}，大小 {report.summary.totalSize / 1048576f:0.1} MB");
            if (Application.isBatchMode)
                EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
        }
    }
}
