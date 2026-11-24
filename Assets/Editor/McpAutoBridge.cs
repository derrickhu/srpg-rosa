using System;
using System.Reflection;
using MCPForUnity.Editor.Services;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Wujin.EditorTools
{
    /// <summary>
    /// 编辑器打开时自动连接本机 Unity MCP (http://127.0.0.1:8080/mcp)，
    /// 打开主场景并将 GameView 预设为竖屏手机分辨率（900x1950, 19.5:9），便于 MCP 实机测试与截图。
    /// </summary>
    [InitializeOnLoad]
    public static class McpAutoBridge
    {
        static McpAutoBridge()
        {
            if (Application.isBatchMode) return;

            EditorPrefs.SetBool("MCPForUnity.UseHttpTransport", true);
            EditorPrefs.SetString("MCPForUnity.HttpTransportScope", "local");
            EditorPrefs.SetString("MCPForUnity.HttpUrl", "http://127.0.0.1:8080");
            EditorPrefs.SetBool("MCPForUnity.AutoStartOnLoad", true);
            EditorPrefs.SetBool("MCPForUnity.ResumeHttpAfterReload", true);
            EditorPrefs.SetBool("MCPForUnity.SetupDismissed", true);
            EditorPrefs.SetBool("MCPForUnity.SetupCompleted", true);
            EditorPrefs.SetBool("MCPForUnity.LogRecordEnabled", true);

            EditorApplication.delayCall += InitializeEditorForMcp;
        }

        [MenuItem("无尽纹章/连接 Unity MCP 并切换手机视图")]
        public static async void ConnectNow()
        {
            EnsureMainSceneLoaded();
            EnsurePhoneGameView(900, 1950, "Phone 900x1950");
            try
            {
                if (!MCPServiceLocator.Bridge.IsRunning)
                {
                    bool ok = await MCPServiceLocator.Bridge.StartAsync();
                    Debug.Log("[McpAutoBridge] MCP Bridge 连接结果: " + ok);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[McpAutoBridge] MCP Bridge 启动异常: " + e.Message);
            }
        }

        static async void InitializeEditorForMcp()
        {
            if (Application.isBatchMode) return;
            if (!EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EnsureMainSceneLoaded();
                EnsurePhoneGameView(900, 1950, "Phone 900x1950");
            }
            try
            {
                if (!MCPServiceLocator.Bridge.IsRunning)
                {
                    await MCPServiceLocator.Bridge.StartAsync();
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[McpAutoBridge] 自动连接 MCP 异常: " + e.Message);
            }
        }

        static void EnsureMainSceneLoaded()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            const string mainScenePath = "Assets/Scenes/Main.scene";
            var active = SceneManager.GetActiveScene();
            if (active.path != mainScenePath && System.IO.File.Exists(mainScenePath))
            {
                EditorSceneManager.OpenScene(mainScenePath, OpenSceneMode.Single);
            }
        }

        public static void EnsurePhoneGameView(int width, int height, string label)
        {
            try
            {
                var asm = typeof(Editor).Assembly;
                var sizesType = asm.GetType("UnityEditor.GameViewSizes");
                var singleType = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
                var instanceProp = singleType.GetProperty("instance");
                var sizesInstance = instanceProp?.GetValue(null);
                var currentGroup = sizesType?.GetProperty("currentGroup")?.GetValue(sizesInstance);
                if (currentGroup == null) return;

                var groupType = currentGroup.GetType();
                int totalCount = (int)groupType.GetMethod("GetTotalCount").Invoke(currentGroup, null);
                var getGameViewSize = groupType.GetMethod("GetGameViewSize");
                int targetIndex = -1;

                for (int i = 0; i < totalCount; i++)
                {
                    var gvs = getGameViewSize.Invoke(currentGroup, new object[] { i });
                    var gvsType = gvs.GetType();
                    int w = (int)gvsType.GetProperty("width").GetValue(gvs);
                    int h = (int)gvsType.GetProperty("height").GetValue(gvs);
                    if (w == width && h == height)
                    {
                        targetIndex = i;
                        break;
                    }
                }

                if (targetIndex < 0)
                {
                    var sizeTypeEnum = asm.GetType("UnityEditor.GameViewSizeType");
                    var fixedRes = Enum.Parse(sizeTypeEnum, "FixedResolution");
                    var gvsType = asm.GetType("UnityEditor.GameViewSize");
                    object newSize = null;
                    foreach (var ctor in gvsType.GetConstructors())
                    {
                        var ps = ctor.GetParameters();
                        if (ps.Length == 4 && ps[1].ParameterType == typeof(int) && ps[2].ParameterType == typeof(int) && ps[3].ParameterType == typeof(string))
                        {
                            newSize = ctor.Invoke(new object[] { fixedRes, width, height, label });
                            break;
                        }
                    }
                    if (newSize != null)
                    {
                        groupType.GetMethod("AddCustomSize").Invoke(currentGroup, new[] { newSize });
                        targetIndex = (int)groupType.GetMethod("GetTotalCount").Invoke(currentGroup, null) - 1;
                    }
                }

                var gvType = asm.GetType("UnityEditor.GameView");
                if (gvType != null && targetIndex >= 0)
                {
                    var gvWin = EditorWindow.GetWindow(gvType, false, null, false);
                    var selProp = gvType.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    selProp?.SetValue(gvWin, targetIndex);
                    var scaleField = gvType.GetField("m_defaultScale", BindingFlags.Instance | BindingFlags.NonPublic);
                    if (scaleField != null)
                    {
                        float defScale = (float)scaleField.GetValue(gvWin);
                        var setZoom = gvType.GetMethod("SnapZoom", BindingFlags.Instance | BindingFlags.NonPublic);
                        setZoom?.Invoke(gvWin, new object[] { defScale });
                    }
                    gvWin.Repaint();
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[McpAutoBridge] 设置 GameView 分辨率异常: " + e.Message);
            }
        }
    }
}
