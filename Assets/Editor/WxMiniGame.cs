using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Wujin.EditorTools
{
    /// <summary>命令行或菜单一键导出微信小游戏（wechat-minigame/minigame）。</summary>
    public static class WxMiniGame
    {
        const string ConfigPath = "Assets/WX-WASM-SDK-V2/Editor/MiniGameConfig.asset";

        [MenuItem("无尽纹章/导出微信小游戏")]
        public static void Export()
        {
            int code = 1;
            try
            {
                ProjectSetup.SyncAllAssets();
                ActivateWeChat();
                EnsureConfig();
                object result = Invoke("WeChatWASM.WXConvertCore", "DoExport", new object[] { true });
                bool ok = result != null && result.ToString() == "SUCCEED";
                Debug.Log("[微信] 转换结果：" + (result ?? "未找到转换接口"));
                bool exported = ok && Directory.Exists(Path.Combine(ProjectRoot, "wechat-minigame", "minigame"));
                if (exported) CopyLoadingCover();
                code = exported ? 0 : 1;
            }
            catch (Exception e)
            {
                Debug.LogError("[微信] 导出失败：" + e);
            }
            if (Application.isBatchMode)
                EditorApplication.Exit(code);
        }

        static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        static void EnsureConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<ScriptableObject>(ConfigPath);
            if (config == null) throw new Exception("缺少 " + ConfigPath);
            var so = new SerializedObject(config);
            Set(so, "ProjectConf.projectName", CloudConfig.GameName);
            Set(so, "ProjectConf.Appid", CloudConfig.AppId);
            Set(so, "ProjectConf.CDN", CloudConfig.AssetCdn);
            Set(so, "ProjectConf.relativeDST", "wechat-minigame");
            Set(so, "ProjectConf.DST", Path.Combine(ProjectRoot, "wechat-minigame"));
            Set(so, "ProjectConf.assetLoadType", 0);
            Set(so, "ProjectConf.compressDataPackage", false);
            Set(so, "ProjectConf.Orientation", 0);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
        }

        static void CopyLoadingCover()
        {
            string src = Path.Combine(ProjectRoot, "Assets", "Resources", "Art", "loading.jpg");
            string dst = Path.Combine(ProjectRoot, "wechat-minigame", "minigame", "images", "background.jpg");
            if (File.Exists(src) && Directory.Exists(Path.GetDirectoryName(dst)))
                File.Copy(src, dst, true);
        }

        static void ActivateWeChat()
        {
            if (Enum.TryParse<BuildTarget>("WeixinMiniGame", out var target) && EditorUserBuildSettings.activeBuildTarget != target)
            {
                Enum.TryParse<BuildTargetGroup>("WeixinMiniGame", out var group);
                EditorUserBuildSettings.SwitchActiveBuildTarget(group, target);
            }
            else if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
            }
        }

        static void Set(SerializedObject so, string path, string v) { var p = so.FindProperty(path); if (p != null) p.stringValue = v; }
        static void Set(SerializedObject so, string path, int v) { var p = so.FindProperty(path); if (p != null) p.intValue = v; }
        static void Set(SerializedObject so, string path, bool v) { var p = so.FindProperty(path); if (p != null) p.boolValue = v; }

        static object Invoke(string typeName, string method, object[] args)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType(typeName);
                var m = t?.GetMethod(method, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                if (m != null) return m.Invoke(null, args);
            }
            return null;
        }
    }
}
