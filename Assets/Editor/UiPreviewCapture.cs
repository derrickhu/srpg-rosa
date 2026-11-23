using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Wujin.Sim;

namespace Wujin.EditorTools
{
    /// <summary>
    /// 真实 19.5:9 全面屏手机（1170×2532，模拟 iPhone 刘海/灵动岛 + 微信胶囊位置）离屏渲染截图验收工具。
    /// </summary>
    public static class UiPreviewCapture
    {
        const int W = 900;
        const int H = 1950; // 严格等于 390×844 (19.5:9) 全面屏真机比例！
        const string OutDir = "/Users/rosa/.gemini/antigravity/brain/da755057-81c0-4374-a39d-f6830262ec85";

        [MenuItem("无尽纹章/截图验收全面屏UI")]
        public static void CaptureAll()
        {
            int exitCode = 1;
            GameObject rootHost = null;
            RenderTexture rt = null;
            try
            {
                ProjectSetup.SyncAllAssets();
                AssetDatabase.Refresh();

                UiKit.OverrideViewport = new Vector2Int(W, H);
                Profile.Load();
                Profile.ResetSave();

                rootHost = new GameObject("PreviewCaptureHost");
                var camGo = new GameObject("PreviewCam");
                camGo.transform.SetParent(rootHost.transform, false);
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 5f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Theme.PanelDark;

                rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32);
                cam.targetTexture = rt;

                UiKit.Init(rootHost.transform);
                UiKit.Canvas.renderMode = RenderMode.ScreenSpaceCamera;
                UiKit.Canvas.worldCamera = cam;
                UiKit.Canvas.planeDistance = 1f;
                UiKit.Scaler.matchWidthOrHeight = 0f;

                // 1. 主营地（出征 Tab 2）— 含模拟灵动岛与微信胶囊叠层核验
                var hub = HubScreen.Open(UiKit.Root, null, null);
                Snap(cam, rt, "round3_phone_camp.png", drawSimOverlay: true);

                // 2. 英雄名册（6大卡分页 Tab 1）
                hub.JumpToTab(1, 0);
                Snap(cam, rt, "round3_phone_roster.png", drawSimOverlay: true);

                // 3. 英雄详情弹窗
                HubModals.OpenHeroDetailModal(hub, HeroId.Ray);
                Snap(cam, rt, "round3_phone_hero_modal.png", drawSimOverlay: true);
                UiKit.Clear(UiKit.ModalRoot);

                // 4. 战备锻造与圣印 12孔大格
                hub.JumpToTab(3, 1);
                Snap(cam, rt, "round3_phone_seals.png", drawSimOverlay: true);

                UnityEngine.Object.DestroyImmediate(hub.gameObject);

                // 5. 战棋棋盘（战前布阵 + 黄铜橡木沙盘外框 + 实体格 + 阵营光环）
                SrpgMeta.StartChapterRun(Profile.S, 1, Difficulty.Normal, new Rng(12345));
                var battle = BattleStageView.OpenCampaign(UiKit.Root, null);
                Snap(cam, rt, "round3_phone_battle_deploy.png", drawSimOverlay: true);

                // 6. 纹章圣坛三选一塔罗大卡
                SrpgMeta.RollRunLootChoices(Profile.S, new Rng(67890), true);
                UnityEngine.Object.DestroyImmediate(battle.gameObject);
                var battleLoot = BattleStageView.OpenCampaign(UiKit.Root, null);
                // TarotDealFx 在非 PlayMode 下保持默认缩放 Vector3.one，直接渲染
                Snap(cam, rt, "round3_phone_tarot_loot.png", drawSimOverlay: true);
                UnityEngine.Object.DestroyImmediate(battleLoot.gameObject);

                Debug.Log("[PreviewCapture] 6 张 19.5:9 全面屏验收截图生成成功！");
                exitCode = 0;
            }
            catch (Exception e)
            {
                Debug.LogError("[PreviewCapture] 失败: " + e);
            }
            finally
            {
                UiKit.OverrideViewport = null;
                if (rt != null) rt.Release();
                if (rootHost != null) UnityEngine.Object.DestroyImmediate(rootHost);
            }

            if (Application.isBatchMode)
                EditorApplication.Exit(exitCode);
        }

        static void Snap(Camera cam, RenderTexture rt, string fileName, bool drawSimOverlay)
        {
            Canvas.ForceUpdateCanvases();
            cam.Render();

            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;

            if (drawSimOverlay)
                DrawSimulatorNotchAndCapsule(tex);

            Directory.CreateDirectory(OutDir);
            File.WriteAllBytes(Path.Combine(OutDir, fileName), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        /// <summary>在验收图上叠加半透明真实比例的 iPhone 顶部刘海框与微信右上角胶囊框，直观验证 0 遮挡！</summary>
        static void DrawSimulatorNotchAndCapsule(Texture2D tex)
        {
            // 900×1950 对应 390×845 pt (2.3077 px/pt)
            // 顶部刘海/灵动岛区域: x ∈ [270, 630], y_from_top ∈ [0, 96]
            FillRoundedBar(tex, 285, H - 94, 330, 76, new Color(0.03f, 0.03f, 0.03f, 0.92f));
            // 微信右上胶囊 ••• | ◎: right=24px, width=200px, top=110px..184px (即 y ∈ [H-184, H-110])
            FillRoundedBar(tex, W - 224, H - 178, 200, 72, new Color(0.08f, 0.10f, 0.10f, 0.72f));
            // 底部 Home Indicator 小黑条
            FillRoundedBar(tex, 300, 18, 300, 12, new Color(1f, 1f, 1f, 0.55f));
            tex.Apply();
        }

        static void FillRoundedBar(Texture2D tex, int x0, int y0, int w, int h, Color col)
        {
            float r = h * 0.5f;
            for (int y = Mathf.Max(0, y0); y < Mathf.Min(H, y0 + h); y++)
            {
                for (int x = Mathf.Max(0, x0); x < Mathf.Min(W, x0 + w); x++)
                {
                    float lx = x - x0 + 0.5f;
                    float ly = y - y0 + 0.5f;
                    float cx = Mathf.Clamp(lx, r, w - r);
                    float d = Vector2.Distance(new Vector2(lx, ly), new Vector2(cx, r));
                    if (d <= r)
                    {
                        Color bg = tex.GetPixel(x, y);
                        tex.SetPixel(x, y, Color.Lerp(bg, new Color(col.r, col.g, col.b, 1f), col.a));
                    }
                }
            }
        }
    }
}
