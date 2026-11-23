using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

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
                EnsureWxAssembliesLoaded();
                EnsureConfig();
                object result = Invoke("WeChatWASM.WXConvertCore", "DoExport", new object[] { true });
                bool ok = result != null && result.ToString() == "SUCCEED";
                Debug.Log("[微信] 转换结果：" + (result ?? "未找到转换接口"));
                bool exported = ok && Directory.Exists(Path.Combine(ProjectRoot, "wechat-minigame", "minigame"));
                if (exported)
                {
                    CopyLoadingCover();
                    RunPostProcessScript();
                    VerifyExportOutput();
                }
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

        static void EnsureWxAssembliesLoaded()
        {
            foreach (var name in new[] { "Wx", "WxEditor", "wx-editor" })
            {
                try { Assembly.Load(name); } catch { }
            }
        }

        static void EnsureConfig()
        {
            var config = Invoke("WeChatWASM.UnityUtil", "GetEditorConf", Array.Empty<object>()) as ScriptableObject;
            if (config == null)
                config = AssetDatabase.LoadAssetAtPath<ScriptableObject>(ConfigPath);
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

        static void RunPostProcessScript()
        {
            string scriptPath = Path.Combine(ProjectRoot, "tools", "postprocess_wechat.mjs");
            if (!File.Exists(scriptPath))
                throw new Exception("缺少微信后置修复脚本: " + scriptPath);

            string nodeBin = FindNodeBinary();
            var psi = new ProcessStartInfo
            {
                FileName = nodeBin,
                Arguments = "\"" + scriptPath + "\"",
                WorkingDirectory = ProjectRoot,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };

            using (var proc = Process.Start(psi))
            {
                string stdout = proc.StandardOutput.ReadToEnd();
                string stderr = proc.StandardError.ReadToEnd();
                proc.WaitForExit();
                if (!string.IsNullOrEmpty(stdout)) Debug.Log(stdout.Trim());
                if (proc.ExitCode != 0)
                    throw new Exception("postprocess_wechat.mjs 执行失败 (code=" + proc.ExitCode + "): " + stderr);
            }
        }

        static string FindNodeBinary()
        {
            string[] candidates =
            {
                "/opt/homebrew/bin/node",
                "/usr/local/bin/node",
                "/usr/bin/node",
            };
            foreach (var c in candidates)
            {
                if (File.Exists(c)) return c;
            }
            return "node";
        }

        static void VerifyExportOutput()
        {
            string minigameDir = Path.Combine(ProjectRoot, "wechat-minigame", "minigame");
            string gameJsPath = Path.Combine(minigameDir, "game.js");
            if (!File.Exists(gameJsPath))
                throw new Exception("缺少导出入口 game.js: " + gameJsPath);

            string gameJs = File.ReadAllText(gameJsPath);
            string codeMd5 = MatchField(gameJs, "CODE_FILE_MD5");
            string dataMd5 = MatchField(gameJs, "DATA_FILE_MD5");
            string dataCdn = MatchField(gameJs, "DATA_CDN");

            if (string.IsNullOrEmpty(codeMd5) || codeMd5.StartsWith("$"))
                throw new Exception("game.js CODE_FILE_MD5 未替换: " + codeMd5);
            if (string.IsNullOrEmpty(dataMd5) || dataMd5.StartsWith("$"))
                throw new Exception("game.js DATA_FILE_MD5 未替换: " + dataMd5);
            if (string.IsNullOrEmpty(dataCdn) || dataCdn.StartsWith("$"))
                throw new Exception("game.js DATA_CDN 未替换: " + dataCdn);

            string wasmBrPath = Path.Combine(minigameDir, "wasmcode", codeMd5 + ".webgl.wasm.code.unityweb.wasm.br");
            var fi = new FileInfo(wasmBrPath);
            if (!fi.Exists || fi.Length <= 0)
                throw new Exception("wasmcode 分包缺少有效 .wasm.br 文件: " + wasmBrPath);

            Debug.Log($"[微信] 导出产物校验通过: CODE_MD5={codeMd5}, DATA_MD5={dataMd5}, WASM_SIZE={fi.Length}B");
        }

        static string MatchField(string content, string key)
        {
            var m = Regex.Match(content, key + @"\s*:\s*'([^']*)'");
            return m.Success ? m.Groups[1].Value : string.Empty;
        }

        static void ActivateWeChat()
        {
            if (Enum.TryParse<BuildTarget>("WeixinMiniGame", out var target))
            {
                if (EditorUserBuildSettings.activeBuildTarget != target)
                {
                    Enum.TryParse<BuildTargetGroup>("WeixinMiniGame", out var group);
                    EditorUserBuildSettings.SwitchActiveBuildTarget(group, target);
                }
                var miniGameType = typeof(PlayerSettings).GetNestedType("MiniGame", BindingFlags.Public | BindingFlags.NonPublic);
                var setSub = miniGameType?.GetMethod("SetActiveSubplatformNoRefresh", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                setSub?.Invoke(null, new object[] { 1 });
                return;
            }
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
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
