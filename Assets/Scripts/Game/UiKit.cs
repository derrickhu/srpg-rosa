#if (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || TUANJIE_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN) && !UNITY_EDITOR
#define WUJIN_WX_RUNTIME
#endif
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if WUJIN_WX_RUNTIME
using WeChatWASM;
#endif

namespace Wujin
{
    /// <summary>
    /// 《无尽纹章》全机型自适应 UGUI 组件库：
    /// 1. 竖屏锁定宽度等比缩放（MatchWidth = 0），彻底根除窄长全面屏（19.5:9 / 20:9）左右裁切超出问题；
    /// 2. 原生接入微信小游戏 WindowInfo + MenuButton 胶囊矩形，自动避让刘海/灵动岛与右上角胶囊按钮；
    /// 3. 全面放大字号、间距与暗角景深遮罩，让【远景场景 · 中景角色棋盘 · 前景羊皮纸UI】三层分明。
    /// </summary>
    public static class UiKit
    {
        public const float DesignW = 750f;
        public const float DesignH = 1334f;

        /// <summary>安全左右内边距（所有靠边 UI 控制在 [-351, +351] 内，绝不贴边裁切）。</summary>
        public const float SafeMarginX = 24f;
        public const float SafeContentW = DesignW - SafeMarginX * 2f; // 702f

        public static Canvas Canvas { get; private set; }
        public static CanvasScaler Scaler { get; private set; }
        public static RectTransform Root { get; private set; }
        public static RectTransform ModalRoot { get; private set; }
        public static RectTransform ToastRoot { get; private set; }
        public static Vector2Int? OverrideViewport;

        static int ViewW => OverrideViewport.HasValue ? OverrideViewport.Value.x : Screen.width;
        static int ViewH => OverrideViewport.HasValue ? OverrideViewport.Value.y : Screen.height;

        public static void Init(Transform parent)
        {
            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem");
                es.transform.SetParent(parent, false);
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            var cgo = new GameObject("Canvas");
            cgo.transform.SetParent(parent, false);
            Canvas = cgo.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 10;

            Scaler = cgo.AddComponent<CanvasScaler>();
            Scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            Scaler.referenceResolution = new Vector2(DesignW, DesignH);
            Scaler.matchWidthOrHeight = CalcMatchFactor();
            cgo.AddComponent<GraphicRaycaster>();
            cgo.AddComponent<CanvasAspectWatcher>();

            Root = MakeRect(cgo.transform, "Root");
            Stretch(Root);

            ModalRoot = MakeRect(cgo.transform, "Modals");
            Stretch(ModalRoot);

            ToastRoot = MakeRect(cgo.transform, "Toasts");
            Stretch(ToastRoot);

            Canvas.ForceUpdateCanvases();
        }

        internal static float CalcMatchFactor()
        {
            if (ViewW <= 0 || ViewH <= 0) return 0f;
            float aspect = ViewW / (float)ViewH;
            // 所有手机竖屏（含 9:16、18:9、19.5:9、21:9）一律 100% 锁定 750 宽度，绝不裁切左右边缘；
            // 仅在平板或宽窗口（aspect > 0.64）时按高度匹配防止纵向溢出。
            return aspect > 0.64f ? 1f : 0f;
        }

        public static float CanvasWidth
        {
            get
            {
                if (ViewW <= 0 || ViewH <= 0) return DesignW;
                float aspect = ViewW / (float)ViewH;
                return aspect > 0.64f ? DesignH * aspect : DesignW;
            }
        }

        public static float CanvasHeight
        {
            get
            {
                if (ViewW <= 0 || ViewH <= 0) return DesignH;
                float aspect = ViewW / (float)ViewH;
                return aspect > 0.64f ? DesignH : (DesignW / Mathf.Max(0.35f, aspect));
            }
        }

        /// <summary>顶部安全净空（自动避开手机刘海/灵动岛以及微信小游戏右上角胶囊按钮）。</summary>
        public static float SafeTopPad()
        {
#if WUJIN_WX_RUNTIME
            try
            {
                var win = WX.GetWindowInfo();
                var menu = WX.GetMenuButtonBoundingClientRect();
                float winW = win != null && win.windowWidth > 0 ? (float)win.windowWidth : 390f;
                float k = CanvasWidth / Mathf.Max(1f, winW);

                float safeTop = 0f;
                if (win != null)
                {
                    if (win.safeArea != null && win.safeArea.top > 0)
                        safeTop = (float)win.safeArea.top * k + 8f;
                    else if (win.statusBarHeight > 0)
                        safeTop = (float)win.statusBarHeight * k + 12f;
                }

                float menuBot = (menu != null && menu.bottom > 0) ? ((float)menu.bottom * k + 10f) : 0f;
                float pad = Mathf.Max(safeTop, menuBot);
                if (pad > 12f)
                    return Mathf.Clamp(pad, 72f, 188f);
            }
            catch { }
#endif
            float ch = CanvasHeight;
            var sa = Screen.safeArea;
            if (!OverrideViewport.HasValue && Screen.height > 0 && sa.yMax < Screen.height - 2f)
            {
                float ratio = (Screen.height - sa.yMax) / Screen.height;
                return Mathf.Clamp(ratio * ch + 18f, 24f, 184f);
            }

            // 在编辑器或模拟器下遇到全面屏比例（>= 18.5:9）时，自动预留真实刘海+胶囊安全高度
            if (ViewW > 0 && ViewH / (float)ViewW >= 1.90f)
                return 152f;

            return 22f;
        }

        /// <summary>底部安全净空（自动避开全面屏底部小黑条 Home Indicator）。</summary>
        public static float SafeBottomPad()
        {
#if WUJIN_WX_RUNTIME
            try
            {
                var win = WX.GetWindowInfo();
                if (win != null && win.windowWidth > 0 && win.safeArea != null && win.safeArea.bottom > 0)
                {
                    float k = CanvasWidth / (float)win.windowWidth;
                    float inset = Mathf.Max(0f, (float)(win.windowHeight - win.safeArea.bottom)) * k;
                    return Mathf.Clamp(inset, 12f, 68f);
                }
            }
            catch { }
#endif
            float ch = CanvasHeight;
            var sa = Screen.safeArea;
            if (!OverrideViewport.HasValue && Screen.height > 0 && sa.yMin > 2f)
            {
                float ratio = sa.yMin / Screen.height;
                return Mathf.Clamp(ratio * ch, 12f, 64f);
            }

            if (ViewW > 0 && ViewH / (float)ViewW >= 1.90f)
                return 44f;

            return 10f;
        }

        public static RectTransform MakeRect(Transform parent, string name = "rect")
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform rt, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static void Clear(Transform t)
        {
            if (t == null) return;
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var go = t.GetChild(i).gameObject;
                go.SetActive(false);
                if (Application.isPlaying)
                    UnityEngine.Object.Destroy(go);
                else
                    UnityEngine.Object.DestroyImmediate(go);
            }
        }

        public static Image RawBox(Transform parent, Vector2 size, Vector2 pos, Color col, Sprite sp = null, string name = "box")
        {
            var rt = MakeRect(parent, name);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sp ?? ArtCache.Rounded;
            img.type = img.sprite != null && img.sprite.border != Vector4.zero
                ? Image.Type.Sliced
                : Image.Type.Simple;
            img.color = col;
            img.raycastTarget = false;
            return img;
        }

        public static Image SlicedBox(Transform parent, string skinKey, Vector2 size, Vector2 pos, Color? tint = null, string name = null)
        {
            var rt = MakeRect(parent, name ?? skinKey);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = ArtCache.GetSliced(skinKey);
            img.type = Image.Type.Sliced;
            img.color = tint ?? Color.white;
            img.raycastTarget = false;
            return img;
        }

        public static RectTransform WoodBoard(Transform parent, Vector2 size, Vector2 pos, string name = "WoodBoard")
            => SlicedBox(parent, "ui_panel_wood", size, pos, Color.white, name).rectTransform;

        public static RectTransform ParchmentCard(Transform parent, Vector2 size, Vector2 pos, string name = "ParchmentCard")
            => SlicedBox(parent, "ui_9s_parchment", size, pos, Color.white, name).rectTransform;

        public static RectTransform SubRowBox(Transform parent, Vector2 size, Vector2 pos, string name = "SubRow")
            => SlicedBox(parent, "ui_9s_subrow", size, pos, Color.white, name).rectTransform;

        public static RectTransform TaskCard(Transform parent, Vector2 size, Vector2 pos, string name = "TaskCard")
            => SlicedBox(parent, "ui_9s_task_card", size, pos, Color.white, name).rectTransform;

        public static RectTransform InkCard(Transform parent, Vector2 size, Vector2 pos, Color fillColor, string name = "card")
        {
            if (ColorDist(fillColor, Theme.Paper) < 0.08f)
                return ParchmentCard(parent, size, pos, name);
            if (ColorDist(fillColor, Theme.PaperWarm) < 0.08f)
                return TaskCard(parent, size, pos, name);
            var outer = RawBox(parent, size, pos, Theme.Ink, ArtCache.Rounded, name);
            var inner = RawBox(outer.transform, size - new Vector2(6f, 6f), new Vector2(0f, 1f), fillColor, ArtCache.Rounded, "fill");
            inner.rectTransform.localScale = Vector3.one;
            return outer.rectTransform;
        }

        static float ColorDist(Color a, Color b)
            => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);

        /// <summary>
        /// 全屏等比铺满背景图（动态适配任意长屏高度，并自带四周暗角与顶底景深压暗层，彻底分离背景与角色/UI！）。
        /// </summary>
        public static Image CoverBg(Transform parent, string artKey, Color fallbackColor, float edgeVignetteAlpha = 0.62f, float topShadeAlpha = 0.56f)
        {
            var holder = MakeRect(parent, "CoverBg");
            Stretch(holder);
            holder.gameObject.AddComponent<RectMask2D>();

            float targetW = CanvasWidth + 40f;
            float targetH = Mathf.Max(CanvasHeight + 80f, 1760f);

            var artRt = MakeRect(holder, "Art");
            artRt.anchorMin = artRt.anchorMax = new Vector2(0.5f, 0.5f);
            var img = artRt.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            var sp = ArtCache.Get(artKey);
            if (sp != null)
            {
                img.sprite = sp;
                float sw = sp.rect.width, sh = sp.rect.height;
                float scale = Mathf.Max(targetW / sw, targetH / sh);
                artRt.sizeDelta = new Vector2(sw * scale, sh * scale);
            }
            else
            {
                img.sprite = ArtCache.White;
                img.color = fallbackColor;
                artRt.sizeDelta = new Vector2(targetW, targetH);
            }

            if (edgeVignetteAlpha > 0.01f)
            {
                var vig = RawBox(holder, Vector2.zero, Vector2.zero, new Color(1f, 1f, 1f, edgeVignetteAlpha), ArtCache.Vignette, "DepthVignette");
                vig.type = Image.Type.Simple;
                Stretch(vig.rectTransform);
            }

            if (topShadeAlpha > 0.01f)
            {
                var topShade = RawBox(holder, new Vector2(0f, 310f), Vector2.zero, new Color(0.05f, 0.08f, 0.06f, topShadeAlpha), ArtCache.TopGradient, "TopHudShade");
                topShade.type = Image.Type.Simple;
                topShade.rectTransform.anchorMin = new Vector2(0f, 1f);
                topShade.rectTransform.anchorMax = new Vector2(1f, 1f);
                topShade.rectTransform.pivot = new Vector2(0.5f, 1f);
                topShade.rectTransform.anchoredPosition = Vector2.zero;
            }

            return img;
        }

        /// <summary>固定尺寸视窗内等比裁切铺满（Cover-Fit）。</summary>
        public static RectTransform CoverFrame(Transform parent, string artKey, Vector2 size, Vector2 pos, Color fallbackColor, bool withDarkBorder = false, string name = "StageFrame")
        {
            RectTransform outer = MakeRect(parent, name);
            outer.sizeDelta = size;
            outer.anchoredPosition = pos;

            RectTransform maskBox = outer;
            Vector2 innerSz = size;
            if (withDarkBorder)
            {
                var bd = RawBox(outer, size, Vector2.zero, Theme.Ink, ArtCache.Rounded, "Border");
                innerSz = size - new Vector2(8f, 8f);
                maskBox = MakeRect(bd.transform, "Mask");
                maskBox.sizeDelta = innerSz;
            }
            maskBox.gameObject.AddComponent<RectMask2D>();

            var artRt = MakeRect(maskBox, "CoverArt");
            var img = artRt.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            var sp = ArtCache.Get(artKey);
            if (sp != null)
            {
                img.sprite = sp;
                float sw = sp.rect.width, sh = sp.rect.height;
                float scale = Mathf.Max((innerSz.x + 8f) / sw, (innerSz.y + 8f) / sh);
                artRt.sizeDelta = new Vector2(sw * scale, sh * scale);
            }
            else
            {
                img.sprite = ArtCache.White;
                img.color = fallbackColor;
                artRt.sizeDelta = innerSz;
            }
            return outer;
        }

        public static Image Icon(Transform parent, string artKey, Vector2 size, Vector2 pos, Color? tint = null)
        {
            var rt = MakeRect(parent, "ic_" + artKey);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = ArtCache.Get(artKey) ?? ArtCache.Circle;
            img.preserveAspect = true;
            img.color = tint ?? Color.white;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>高清描边投影字：全面优化字重与墨边厚度，手机小屏清晰锐利。</summary>
        public static Text Label(
            Transform parent, string text, int fontSize, Color color,
            Vector2 pos, Vector2 size, TextAnchor align = TextAnchor.MiddleCenter,
            bool heavy = true, bool outline = false)
        {
            var rt = MakeRect(parent, "txt");
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            var t = rt.gameObject.AddComponent<Text>();
            t.font = heavy ? Fonts.Heavy : Fonts.Bold;
            t.text = text ?? "";
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            t.raycastTarget = false;
            if (outline)
            {
                var ol = rt.gameObject.AddComponent<Outline>();
                ol.effectColor = Theme.Ink;
                float d = fontSize >= 32 ? 2.8f : (fontSize >= 22 ? 2.2f : 1.8f);
                ol.effectDistance = new Vector2(d, -d);

                var sh = rt.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0.06f, 0.05f, 0.04f, 0.88f);
                sh.effectDistance = new Vector2(0f, -d * 1.35f);
            }
            return t;
        }

        /// <summary>双翼绯红大铭牌。</summary>
        public static RectTransform WingedPlaque(Transform parent, string title, Vector2 pos, Vector2? size = null, int fontSize = 29)
        {
            Vector2 sz = size ?? new Vector2(400f, 92f);
            var img = Icon(parent, "ui_plaque_winged", sz, pos);
            img.preserveAspect = false;
            float maxTextW = sz.x - 100f;
            int fitFs = fontSize;
            if (!string.IsNullOrEmpty(title))
            {
                int estFit = Mathf.FloorToInt(maxTextW / Mathf.Max(4f, title.Length * 0.94f));
                fitFs = Mathf.Clamp(Mathf.Min(fontSize, estFit), 18, fontSize);
            }
            var lbl = Label(img.transform, title, fitFs, Color.white, new Vector2(0f, 3f), new Vector2(maxTextW, sz.y - 10f), TextAnchor.MiddleCenter, true, true);
            lbl.horizontalOverflow = HorizontalWrapMode.Overflow;
            return img.rectTransform;
        }

        /// <summary>金色/淡紫分组横幅条。</summary>
        public static RectTransform SectionBanner(Transform parent, string title, Vector2 size, Vector2 pos, bool lavender = false, int fontSize = 22)
        {
            var box = SlicedBox(parent, lavender ? "ui_9s_sec_lavender" : "ui_9s_sec_gold", size, pos, Color.white, "Sec_" + title);
            Color tc = lavender ? Theme.Hex("5E3F8C") : Theme.Hex("78602B");
            Label(box.transform, $"◆  {title}  ◆", fontSize, tc, Vector2.zero, size - new Vector2(16f, 4f), TextAnchor.MiddleCenter, true, false);
            return box.rectTransform;
        }

        /// <summary>四维圆章属性条（大字号高可读版）。</summary>
        public static RectTransform StatRow(
            Transform parent, string statIconKey, string statName, string valText,
            Vector2 size, Vector2 pos, Color? valColor = null, bool showUpArrow = false)
        {
            var row = SubRowBox(parent, size, pos, "Stat_" + statName);
            float leftX = -size.x * 0.5f + 28f;
            if (!string.IsNullOrEmpty(statIconKey))
            {
                Icon(row, statIconKey, new Vector2(38f, 38f), new Vector2(leftX, 0f));
                Label(row, statName, 21, Theme.TextBrown, new Vector2(leftX + 28f, 0f), new Vector2(146f, size.y), TextAnchor.MiddleLeft, true, false)
                    .rectTransform.pivot = new Vector2(0f, 0.5f);
            }
            else
            {
                Label(row, statName, 21, Theme.TextBrown, new Vector2(-size.x * 0.5f + 18f, 0f), new Vector2(160f, size.y), TextAnchor.MiddleLeft, true, false)
                    .rectTransform.pivot = new Vector2(0f, 0.5f);
            }

            float rightPad = showUpArrow ? 46f : 18f;
            int valFs = valText != null && valText.Length >= 8 ? 21 : 24;
            var valLbl = Label(row, valText, valFs, valColor ?? Color.white, new Vector2(size.x * 0.5f - rightPad, 0f), new Vector2(Mathf.Max(160f, size.x - 168f), size.y), TextAnchor.MiddleRight, true, false);
            valLbl.rectTransform.pivot = new Vector2(1f, 0.5f);
            var ol = valLbl.gameObject.AddComponent<Outline>();
            ol.effectColor = Theme.Ink;
            ol.effectDistance = new Vector2(1.7f, -1.7f);
            var sh = valLbl.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0.06f, 0.05f, 0.04f, 0.45f);
            sh.effectDistance = new Vector2(0f, -1.6f);

            if (showUpArrow)
                Icon(row, "ui_arrow_up", new Vector2(28f, 28f), new Vector2(size.x * 0.5f - 22f, 0f));
            return row;
        }

        /// <summary>6阶品质斜切高光槽位框（放大角标与数值字号）。</summary>
        public static RectTransform RaritySlot(
            Transform parent, int rarity1To6, string iconKey, Vector2 size, Vector2 pos,
            string bottomRightText = null, string topLeftBadge = null, Action onClick = null,
            bool grayOut = false, bool redDot = false)
        {
            string slotKey = $"ui_slot_r{Mathf.Clamp(rarity1To6, 1, 6)}";
            var rt = MakeRect(parent, "Slot_" + iconKey);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;

            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = ArtCache.Get(slotKey) ?? ArtCache.InkCard;
            bg.preserveAspect = false;
            bg.color = grayOut ? new Color(0.62f, 0.65f, 0.70f, 1f) : Color.white;
            bg.raycastTarget = onClick != null;

            if (!string.IsNullOrEmpty(iconKey))
            {
                Icon(rt, iconKey, size * 0.74f, new Vector2(0f, 4f), grayOut ? new Color(0.32f, 0.35f, 0.40f, 0.9f) : Color.white);
            }

            if (!string.IsNullOrEmpty(topLeftBadge))
            {
                float bw = Mathf.Clamp(topLeftBadge.Length * 17f + 16f, 52f, size.x - 8f);
                var tag = SlicedBox(rt, "ui_9s_dark_pill", new Vector2(bw, 26f), new Vector2(-size.x * 0.5f + bw * 0.5f + 4f, size.y * 0.5f - 15f), Color.white, "Tag");
                Label(tag.transform, topLeftBadge, 15, Color.white, Vector2.zero, tag.rectTransform.sizeDelta, TextAnchor.MiddleCenter, true, true);
            }

            if (!string.IsNullOrEmpty(bottomRightText))
            {
                int bfs = size.x >= 100f ? 20 : (size.x >= 80f ? 18 : 16);
                var bl = Label(rt, bottomRightText, bfs, Color.white, new Vector2(size.x * 0.5f - 8f, -size.y * 0.5f + 17f), new Vector2(size.x - 10f, 28f), TextAnchor.MiddleRight, true, true);
                bl.rectTransform.pivot = new Vector2(1f, 0.5f);
            }

            if (redDot)
                RedDot(rt, new Vector2(size.x * 0.5f - 8f, size.y * 0.5f - 8f), 24f);

            if (onClick != null)
                TapArea(rt, onClick);
            return rt;
        }

        /// <summary>手绘竖版塔罗纹章大卡（放大标题、流派标签与词条正文）。</summary>
        public static RectTransform TarotEmblemCard(
            Transform parent, int modRarity1To3, string iconKey, string title,
            string synergyTag, string desc, string footerTag,
            Vector2 size, Vector2 pos, float dealDelay, Action onClick)
        {
            var rt = MakeRect(parent, "Tarot_" + title);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;

            RawBox(rt, new Vector2(size.x * 1.04f, size.y * 0.98f), new Vector2(0f, -12f), new Color(0f, 0f, 0f, 0.52f), ArtCache.RadialGlow, "Shadow");

            var frame = Icon(rt, ArtCache.TarotKeyForRarity(modRarity1To3), size, Vector2.zero);
            frame.preserveAspect = false;
            frame.raycastTarget = true;

            Color glowCol = modRarity1To3 >= 3
                ? new Color(1f, 0.84f, 0.30f, 0.32f)
                : (modRarity1To3 == 2 ? new Color(0.78f, 0.50f, 1f, 0.28f) : new Color(0.40f, 0.74f, 1f, 0.26f));
            RawBox(rt, new Vector2(size.x * 0.48f, size.x * 0.48f), new Vector2(0f, size.y * 0.148f), glowCol, ArtCache.RadialGlow, "MedallionGlow");

            if (!string.IsNullOrEmpty(iconKey))
            {
                var ic = Icon(rt, iconKey, new Vector2(size.x * 0.44f, size.x * 0.44f), new Vector2(0f, size.y * 0.148f));
                ic.gameObject.AddComponent<CampBobFx>().ScaleY = 0.024f;
            }

            int titleFs = !string.IsNullOrEmpty(title) && title.Length >= 6 ? 19 : 22;
            Label(rt, title, titleFs, Color.white, new Vector2(0f, -size.y * 0.041f), new Vector2(size.x * 0.74f, 36f), TextAnchor.MiddleCenter, true, true);

            if (!string.IsNullOrEmpty(synergyTag))
            {
                Color synCol = modRarity1To3 >= 3 ? Theme.Hex("B45309") : Theme.Hex("6D28D9");
                Label(rt, synergyTag, 16, synCol, new Vector2(0f, -size.y * 0.130f), new Vector2(size.x * 0.56f, 26f), TextAnchor.MiddleCenter, true, false);
            }

            var descLbl = Label(rt, desc, 16, Theme.TextDark, new Vector2(0f, -size.y * 0.252f), new Vector2(size.x * 0.53f, size.y * 0.21f), TextAnchor.MiddleCenter, true, false);
            descLbl.lineSpacing = 1.08f;

            if (!string.IsNullOrEmpty(footerTag))
            {
                Color footCol = modRarity1To3 >= 3 ? Theme.Hex("C2410C") : modRarity1To3 == 2 ? Theme.Hex("7E22CE") : Theme.Hex("1D4ED8");
                Label(rt, footerTag, 15, footCol, new Vector2(0f, -size.y * 0.364f), new Vector2(size.x * 0.56f, 24f), TextAnchor.MiddleCenter, true, false);
            }

            if (onClick != null)
                TapArea(rt, onClick, "sfx_emblem_inscribe");

            if (Application.isPlaying)
                rt.gameObject.AddComponent<TarotDealFx>().Init(dealDelay);
            return rt;
        }

        /// <summary>手绘 TCG 英雄肖像立绘卡（大立绘、大字号铭牌与清晰进度条）。</summary>
        public static RectTransform HeroPortraitCard(
            Transform parent, Wujin.Sim.HeroRarity rarity, string heroArt,
            string classTag, string rightBadge, bool rightBadgeGreen,
            string nameLine, string subLine, float shardRatio,
            Vector2 size, Vector2 pos, bool owned, bool redDot, Action onClick,
            string levelCornerTag = null)
        {
            var rt = MakeRect(parent, "HeroCard_" + heroArt);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;

            var bg = rt.gameObject.AddComponent<Image>();
            var cardSp = ArtCache.Get(ArtCache.HeroCardKeyForRarity(rarity));
            bg.sprite = cardSp != null ? cardSp : ArtCache.InkCard;
            bg.preserveAspect = false;
            bg.color = owned ? Color.white : new Color(0.74f, 0.77f, 0.82f, 1f);
            bg.raycastTarget = onClick != null;

            RawBox(rt, new Vector2(size.x * 0.48f, size.x * 0.15f), new Vector2(0f, -size.y * 0.11f), Color.white, ArtCache.SoftShadow, "Shadow");
            var hImg = Icon(rt, heroArt, new Vector2(size.x * 0.62f, size.x * 0.62f), new Vector2(0f, size.y * 0.11f),
                owned ? Color.white : new Color(0.32f, 0.35f, 0.42f, 0.92f));
            if (owned) hImg.gameObject.AddComponent<CampBobFx>().ScaleY = 0.022f;

            if (!string.IsNullOrEmpty(classTag))
            {
                var cTag = SlicedBox(rt, "ui_9s_dark_pill", new Vector2(68f, 28f), new Vector2(-size.x * 0.25f, size.y * 0.36f), Color.white, "ClassTag");
                Label(cTag.transform, classTag, 16, Color.white, Vector2.zero, new Vector2(62f, 24f), TextAnchor.MiddleCenter, true, true);
            }

            if (!string.IsNullOrEmpty(rightBadge))
            {
                var rTag = SlicedBox(rt, rightBadgeGreen ? "ui_9s_btn_green" : "ui_9s_dark_pill", new Vector2(74f, 28f), new Vector2(size.x * 0.24f, size.y * 0.36f), Color.white, "RightTag");
                Label(rTag.transform, rightBadge, 16, Color.white, Vector2.zero, new Vector2(68f, 24f), TextAnchor.MiddleCenter, true, true);
            }

            if (!string.IsNullOrEmpty(levelCornerTag))
            {
                var lvTag = SlicedBox(rt, "ui_9s_dark_pill", new Vector2(68f, 26f), new Vector2(size.x * 0.24f, -size.y * 0.145f), Color.white, "LvTag");
                Label(lvTag.transform, levelCornerTag, 15, Theme.Gold, Vector2.zero, new Vector2(62f, 22f), TextAnchor.MiddleCenter, true, true);
            }

            Label(rt, nameLine, 21, Theme.TextDark, new Vector2(0f, -size.y * 0.285f), new Vector2(size.x * 0.84f, 30f), TextAnchor.MiddleCenter, true, false);
            ProgressBar(rt, new Vector2(size.x * 0.78f, 24f), new Vector2(0f, -size.y * 0.382f), shardRatio, redDot ? Theme.Success : Theme.StatCyan, subLine);

            if (redDot)
                RedDot(rt, new Vector2(size.x * 0.43f, size.y * 0.43f), 26f);

            if (onClick != null)
                TapArea(rt, onClick);
            return rt;
        }

        /// <summary>商业级 5 层糖果高光立体按钮。</summary>
        public static Button GlossyBtn(
            Transform parent, string label, Vector2 size, Vector2 pos,
            BtnSkin skin, Action onClick, int fontSize = 26, string iconKey = null, bool redDot = false)
        {
            var img = SlicedBox(parent, ArtCache.BtnSkinKey(skin), size, pos, Color.white, "Btn_" + label);
            img.raycastTarget = true;

            float yOff = 2f;
            if (!string.IsNullOrEmpty(iconKey) && ArtCache.Get(iconKey) != null)
            {
                float icSz = Mathf.Min(size.y * 0.56f, 42f);
                Icon(img.transform, iconKey, new Vector2(icSz, icSz), new Vector2(-size.x * 0.28f, yOff));
                Label(img.transform, label, fontSize, Color.white, new Vector2(icSz * 0.30f, yOff), size - new Vector2(icSz + 16f, 8f), TextAnchor.MiddleCenter, true, true);
            }
            else
            {
                Color tc = skin == BtnSkin.TabIdle ? Theme.Hex("EFE7DC") : Color.white;
                Label(img.transform, label, fontSize, tc, new Vector2(0f, yOff), size - new Vector2(14f, 8f), TextAnchor.MiddleCenter, true, true);
            }

            if (redDot)
                RedDot(img.rectTransform, new Vector2(size.x * 0.5f - 12f, size.y * 0.5f - 10f), 24f);

            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.pressedColor = new Color(0.90f, 0.90f, 0.90f, 1f);
            btn.colors = cb;
            btn.onClick.AddListener(() =>
            {
                SrpgAudio.Play("ui_click", 0.65f);
                onClick?.Invoke();
            });
            img.gameObject.AddComponent<PressScaleFx>();
            return btn;
        }

        public static Button StickerBtn(
            Transform parent, string label, Vector2 size, Vector2 pos,
            Color fill, Action onClick, int fontSize = 26, string iconKey = null)
        {
            BtnSkin skin = BtnSkin.Blue;
            if (ColorDist(fill, Theme.Primary) < 0.25f) skin = BtnSkin.Yellow;
            else if (ColorDist(fill, Theme.Success) < 0.30f) skin = BtnSkin.Green;
            else if (ColorDist(fill, Theme.AdTeal) < 0.30f) skin = BtnSkin.Mint;
            else if (ColorDist(fill, Theme.Danger) < 0.30f) skin = BtnSkin.Red;
            else if (ColorDist(fill, Theme.PanelDark) < 0.25f) skin = BtnSkin.Gray;
            return GlossyBtn(parent, label, size, pos, skin, onClick, fontSize, iconKey);
        }

        public static Button CloseCircleBtn(Transform parent, Vector2 pos, Action onClick, float sz = 70f)
        {
            var img = Icon(parent, "ui_btn_close", new Vector2(sz, sz), pos);
            img.raycastTarget = true;
            return TapArea(img.rectTransform, onClick);
        }

        public static Button BackCircleBtn(Transform parent, Vector2 pos, Action onClick, float sz = 74f)
        {
            var img = Icon(parent, "ui_btn_back", new Vector2(sz, sz), pos);
            img.raycastTarget = true;
            return TapArea(img.rectTransform, onClick);
        }

        public static Image RedDot(Transform parent, Vector2 pos, float sz = 26f)
            => Icon(parent, "ui_red_dot", new Vector2(sz, sz), pos);

        public static RectTransform SpeechBubble(Transform parent, string text, Vector2 pos, Vector2? size = null, Action onTap = null)
        {
            Vector2 sz = size ?? new Vector2(236f, 74f);
            var img = Icon(parent, "ui_speech_bubble", sz, pos);
            img.preserveAspect = false;
            Label(img.transform, text, 19, Theme.TextDark, new Vector2(0f, 7f), new Vector2(sz.x - 24f, sz.y - 22f), TextAnchor.MiddleCenter, true, false);
            if (onTap != null) TapArea(img.rectTransform, onTap);
            return img.rectTransform;
        }

        /// <summary>高对比深炭货币胶囊（大图标 + 大字号）。</summary>
        public static RectTransform CurrencyPill(Transform parent, string iconKey, string valText, Vector2 pos, float width = 160f, Action onPlus = null)
        {
            var pill = SlicedBox(parent, "ui_9s_dark_pill", new Vector2(width, 48f), pos, Color.white, "Cur_" + iconKey);
            Icon(pill.transform, iconKey, new Vector2(48f, 48f), new Vector2(-width * 0.5f + 14f, 1f));
            if (onPlus != null)
            {
                var pl = Icon(pill.transform, "ui_plus_green", new Vector2(28f, 28f), new Vector2(width * 0.5f - 14f, 0f));
                TapArea(pl.rectTransform, onPlus);
                TapArea(pill.rectTransform, onPlus);
                Label(pill.transform, valText, 22, Color.white, new Vector2(2f, 0f), new Vector2(width - 68f, 42f), TextAnchor.MiddleCenter, true, true);
            }
            else
            {
                Label(pill.transform, valText, 22, Color.white, new Vector2(14f, 0f), new Vector2(width - 48f, 42f), TextAnchor.MiddleCenter, true, true);
            }
            return pill.rectTransform;
        }

        public static Button TapArea(RectTransform target, Action onClick, string sfx = "ui_click")
        {
            var img = target.GetComponent<Image>();
            if (img == null)
            {
                img = target.gameObject.AddComponent<Image>();
                img.color = Color.clear;
            }
            img.raycastTarget = true;
            var btn = target.GetComponent<Button>();
            if (btn == null) btn = target.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                if (!string.IsNullOrEmpty(sfx)) SrpgAudio.Play(sfx, 0.6f);
                onClick?.Invoke();
            });
            if (target.GetComponent<PressScaleFx>() == null)
                target.gameObject.AddComponent<PressScaleFx>();
            return btn;
        }

        public static (RectTransform Bg, RectTransform Fill) ProgressBar(
            Transform parent, Vector2 size, Vector2 pos, float ratio, Color fillColor, string centerText = null)
        {
            var bg = RawBox(parent, size, pos, Theme.Ink, ArtCache.Rounded, "bar");
            var slot = RawBox(bg.transform, size - new Vector2(4f, 4f), Vector2.zero, Theme.Hex("57534E"), ArtCache.Rounded, "slot");
            var fill = RawBox(slot.transform, new Vector2(Mathf.Max(0f, (size.x - 4f) * Mathf.Clamp01(ratio)), size.y - 4f), Vector2.zero, fillColor, ArtCache.Rounded, "fill");
            fill.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            fill.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            fill.rectTransform.pivot = new Vector2(0f, 0.5f);
            fill.rectTransform.anchoredPosition = Vector2.zero;
            if (!string.IsNullOrEmpty(centerText))
                Label(bg.transform, centerText, Mathf.Max(16, Mathf.RoundToInt(size.y * 0.72f)), Color.white, Vector2.zero, size, TextAnchor.MiddleCenter, true, true);
            return (bg.rectTransform, fill.rectTransform);
        }

        public static RectTransform OpenStandardModal(
            string title, Vector2 boxSize, string stageBgKey, float stageHeight,
            out RectTransform stageRoot, out RectTransform content, Action onClose = null)
        {
            Clear(ModalRoot);
            float maxModalW = SafeContentW;
            float maxModalH = CanvasHeight - SafeTopPad() - SafeBottomPad() - 24f;
            boxSize.x = Mathf.Min(boxSize.x, maxModalW);
            boxSize.y = Mathf.Min(boxSize.y, Mathf.Max(620f, maxModalH));

            var mask = RawBox(ModalRoot, Vector2.zero, Vector2.zero, new Color(0.04f, 0.06f, 0.10f, 0.80f), ArtCache.White, "ModalMask");
            Stretch(mask.rectTransform);
            mask.raycastTarget = true;

            float yCenterShift = -(SafeTopPad() - SafeBottomPad()) * 0.25f;
            var shellImg = SlicedBox(mask.transform, "ui_9s_modal_shell", boxSize, new Vector2(0f, yCenterShift), Color.white, "ModalShell");
            shellImg.raycastTarget = true;
            var shell = shellImg.rectTransform;

            float headerH = 80f;
            var header = SlicedBox(shell, "ui_9s_header_blue", new Vector2(boxSize.x - 4f, headerH), new Vector2(0f, boxSize.y * 0.5f - headerH * 0.5f - 2f), Color.white, "BlueHeader");
            Label(header.transform, title, 32, Color.white, new Vector2(0f, 2f), new Vector2(boxSize.x - 148f, 60f), TextAnchor.MiddleCenter, true, true);

            if (onClose != null)
            {
                CloseCircleBtn(shell, new Vector2(boxSize.x * 0.5f - 32f, boxSize.y * 0.5f - 34f), () =>
                {
                    Clear(ModalRoot);
                    onClose();
                }, 70f);
            }

            float usedTop = headerH + 4f;
            if (!string.IsNullOrEmpty(stageBgKey) && stageHeight > 20f)
            {
                stageRoot = CoverFrame(shell, stageBgKey, new Vector2(boxSize.x - 16f, stageHeight),
                    new Vector2(0f, boxSize.y * 0.5f - usedTop - stageHeight * 0.5f), Theme.Hex("1D3549"), false, "ModalStage");
                RawBox(shell, new Vector2(boxSize.x - 14f, 4f), new Vector2(0f, boxSize.y * 0.5f - usedTop - stageHeight), Theme.Ink, ArtCache.White, "StageDiv");
                usedTop += stageHeight + 4f;
            }
            else
            {
                stageRoot = null;
            }

            float bodyH = boxSize.y - usedTop - 16f;
            content = MakeRect(shell, "Content");
            content.sizeDelta = new Vector2(boxSize.x - 32f, bodyH);
            content.anchoredPosition = new Vector2(0f, -boxSize.y * 0.5f + 12f + bodyH * 0.5f);
            return mask.rectTransform;
        }

        public static RectTransform OpenModalMask(string title, Vector2 boxSize, out RectTransform content, Action onClose = null)
            => OpenStandardModal(title, boxSize, null, 0f, out _, out content, onClose);

        public static void Toast(string message)
        {
            if (ToastRoot == null || string.IsNullOrEmpty(message)) return;
            var card = SlicedBox(ToastRoot, "ui_9s_dark_pill", new Vector2(620f, 70f), new Vector2(0f, 220f), Color.white, "Toast").rectTransform;
            Label(card, message, 25, Color.white, Vector2.zero, new Vector2(586f, 60f), TextAnchor.MiddleCenter, true, true);
            card.gameObject.AddComponent<ToastFloatFx>();
        }
    }

    public sealed class CanvasAspectWatcher : MonoBehaviour
    {
        int _lastW, _lastH;

        void Update()
        {
            if (Screen.width == _lastW && Screen.height == _lastH) return;
            _lastW = Screen.width;
            _lastH = Screen.height;
            if (UiKit.Scaler != null)
                UiKit.Scaler.matchWidthOrHeight = UiKit.CalcMatchFactor();
        }
    }

    public sealed class PressScaleFx : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        Vector3 _baseScale = Vector3.one;
        bool _inited;

        void Capture() { if (!_inited) { _baseScale = transform.localScale; _inited = true; } }
        public void OnPointerDown(PointerEventData eventData) { Capture(); transform.localScale = _baseScale * 0.94f; }
        public void OnPointerUp(PointerEventData eventData) { Capture(); transform.localScale = _baseScale; }
        public void OnPointerExit(PointerEventData eventData) { Capture(); transform.localScale = _baseScale; }
    }

    public sealed class CampBobFx : MonoBehaviour
    {
        public float Speed = 2.6f;
        public float ScaleY = 0.032f;
        float _phase;
        Vector3 _baseScale;

        void Awake()
        {
            _phase = UnityEngine.Random.Range(0f, 6.28f);
            _baseScale = transform.localScale;
        }

        void Update()
        {
            float s = Mathf.Sin(Time.unscaledTime * Speed + _phase);
            transform.localScale = new Vector3(_baseScale.x * (1f - s * ScaleY * 0.45f), _baseScale.y * (1f + s * ScaleY), 1f);
        }
    }

    public sealed class ToastFloatFx : MonoBehaviour
    {
        float _t;
        RectTransform _rt;
        CanvasGroup _cg;

        void Awake()
        {
            _rt = (RectTransform)transform;
            _cg = gameObject.AddComponent<CanvasGroup>();
            _cg.blocksRaycasts = false;
        }

        void Update()
        {
            _t += Time.unscaledDeltaTime;
            _rt.anchoredPosition += new Vector2(0f, Time.unscaledDeltaTime * 48f);
            if (_t > 1.05f) _cg.alpha = Mathf.Clamp01(1f - (_t - 1.05f) / 0.45f);
            if (_t >= 1.50f) Destroy(gameObject);
        }
    }

    public sealed class TarotDealFx : MonoBehaviour
    {
        float _delay;
        float _t;
        CanvasGroup _cg;

        CanvasGroup EnsureCg()
        {
            if (_cg == null)
            {
                _cg = gameObject.GetComponent<CanvasGroup>();
                if (_cg == null) _cg = gameObject.AddComponent<CanvasGroup>();
            }
            return _cg;
        }

        public void Init(float delay)
        {
            _delay = delay;
            EnsureCg().alpha = 0f;
            transform.localScale = new Vector3(0.76f, 0.76f, 1f);
        }

        void Update()
        {
            var cg = EnsureCg();
            _t += Time.unscaledDeltaTime;
            if (_t < _delay) return;
            float u = Mathf.Clamp01((_t - _delay) / 0.24f);
            cg.alpha = Mathf.Clamp01(u * 1.4f);
            float overshoot = 1f + Mathf.Sin(u * Mathf.PI) * 0.06f * (1f - u * 0.5f);
            float sc = Mathf.Lerp(0.76f, 1f, u) * overshoot;
            transform.localScale = new Vector3(sc, sc, 1f);
            if (u >= 1f)
            {
                transform.localScale = Vector3.one;
                cg.alpha = 1f;
                Destroy(this);
            }
        }
    }
}
