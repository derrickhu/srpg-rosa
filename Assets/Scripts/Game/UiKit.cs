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
    /// 《无尽纹章》扁平清爽 2D 矢量 UGUI 组件库：
    /// 1. 竖屏锁定 750 宽度等比缩放 + 微信小游戏刘海/胶囊安全区自动避让；
    /// 2. 全面采用 2px 细墨线 + 纯平暖米白/灰钢蓝/天蓝矢量色块，摒弃厚重 3D 凹凸框；
    /// 3. 浅色卡片正文一律去描边清爽深棕字，深色/彩色按钮采用利落细描边白字，呼吸感十足。
    /// </summary>
    public static class UiKit
    {
        public const float DesignW = 750f;
        public const float DesignH = 1334f;

        public const float SafeMarginX = 24f;
        public const float SafeContentW = DesignW - SafeMarginX * 2f; // 702f

        public static Canvas Canvas { get; private set; }
        public static CanvasScaler Scaler { get; private set; }
        public static RectTransform Root { get; private set; }
        public static RectTransform ModalRoot { get; private set; }
        public static RectTransform ToastRoot { get; private set; }
        public static Vector2Int? OverrideViewport;

        static int ViewW
        {
            get
            {
                if (OverrideViewport.HasValue) return OverrideViewport.Value.x;
                if (Canvas != null && Canvas.pixelRect.width > 16f) return Mathf.RoundToInt(Canvas.pixelRect.width);
                return Screen.width;
            }
        }

        static int ViewH
        {
            get
            {
                if (OverrideViewport.HasValue) return OverrideViewport.Value.y;
                if (Canvas != null && Canvas.pixelRect.height > 16f) return Mathf.RoundToInt(Canvas.pixelRect.height);
                return Screen.height;
            }
        }

        public static void Init(Transform parent)
        {
            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem");
                es.transform.SetParent(parent, false);
                es.AddComponent<EventSystem>();
                var sim = es.AddComponent<StandaloneInputModule>();
                sim.forceModuleActive = true;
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

            if (ViewW > 0 && ViewH / (float)ViewW >= 1.90f)
                return 148f;

            return 22f;
        }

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
                return 42f;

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

        public static RectTransform WoodBoard(Transform parent, Vector2 size, Vector2 pos, string name = "FlatSheetCard")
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
            var inner = RawBox(outer.transform, size - new Vector2(5f, 5f), Vector2.zero, fillColor, ArtCache.Rounded, "fill");
            inner.rectTransform.localScale = Vector3.one;
            return outer.rectTransform;
        }

        static float ColorDist(Color a, Color b)
            => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);

        /// <summary>
        /// 全屏等比铺满整张手绘场景图（支持 bottomInset 将战场中心对齐在底栏上方，完整呈现四周树木/城墙自然边界）。
        /// </summary>
        public static Image CoverBg(Transform parent, string artKey, Color fallbackColor, float edgeVignetteAlpha = 0.16f, float topShadeAlpha = 0.28f, float bottomInset = 0f)
        {
            var holder = MakeRect(parent, "CoverBg");
            Stretch(holder);
            holder.gameObject.AddComponent<RectMask2D>();

            float targetW = CanvasWidth + 12f;
            float visibleH = Mathf.Max(680f, CanvasHeight - bottomInset);
            float targetH = visibleH + 16f;

            var artRt = MakeRect(holder, "Art");
            artRt.anchorMin = artRt.anchorMax = new Vector2(0.5f, 0.5f);
            artRt.anchoredPosition = new Vector2(0f, bottomInset * 0.5f);
            var img = artRt.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            var sp = ArtCache.Get(artKey);
            if (sp != null)
            {
                img.sprite = sp;
                img.color = Theme.SceneCalmTint;
                float sw = sp.rect.width, sh = sp.rect.height;
                float scale = Mathf.Max(targetW / sw, targetH / sh);
                artRt.sizeDelta = new Vector2(sw * scale, sh * scale);
            }
            else
            {
                img.sprite = ArtCache.White;
                img.color = fallbackColor;
                artRt.sizeDelta = new Vector2(targetW, CanvasHeight + 20f);
                artRt.anchoredPosition = Vector2.zero;
            }

            if (bottomInset > 1f)
            {
                var baseFill = RawBox(holder, new Vector2(targetW, bottomInset + 24f), new Vector2(0f, -CanvasHeight * 0.5f + bottomInset * 0.5f), fallbackColor, ArtCache.White, "BottomBase");
                baseFill.transform.SetAsFirstSibling();
            }

            if (edgeVignetteAlpha > 0.01f)
            {
                var vig = RawBox(holder, Vector2.zero, Vector2.zero, new Color(1f, 1f, 1f, edgeVignetteAlpha), ArtCache.Vignette, "DepthVignette");
                vig.type = Image.Type.Simple;
                Stretch(vig.rectTransform);
            }

            if (topShadeAlpha > 0.01f)
            {
                var topShade = RawBox(holder, new Vector2(0f, 240f), Vector2.zero, new Color(0.06f, 0.09f, 0.08f, topShadeAlpha), ArtCache.TopGradient, "TopHudShade");
                topShade.type = Image.Type.Simple;
                topShade.rectTransform.anchorMin = new Vector2(0f, 1f);
                topShade.rectTransform.anchorMax = new Vector2(1f, 1f);
                topShade.rectTransform.pivot = new Vector2(0.5f, 1f);
                topShade.rectTransform.anchoredPosition = Vector2.zero;
            }

            return img;
        }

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
                innerSz = size - new Vector2(5f, 5f);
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

        /// <summary>扁平清爽字体：浅色卡片无描边，深色/彩色底使用干净利落的细描边（去掉笨重黑投影）。</summary>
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
                float d = fontSize >= 32 ? 2.1f : (fontSize >= 22 ? 1.7f : 1.4f);
                ol.effectDistance = new Vector2(d, -d);
            }
            return t;
        }

        /// <summary>扁平清爽章节/页面标题条（替代厚重双翼立体铭牌，开阔不压抑）。</summary>
        public static RectTransform WingedPlaque(Transform parent, string title, Vector2 pos, Vector2? size = null, int fontSize = 27)
        {
            Vector2 sz = size ?? new Vector2(360f, 64f);
            sz.y = Mathf.Min(sz.y, 68f);
            var bar = SlicedBox(parent, "ui_9s_btn_blue", sz, pos, Color.white, "TitlePill");
            bar.color = Color.white;
            // 用清爽深钢蓝扁平胶囊承载页面/章节大标题
            bar.sprite = ArtCache.GetSliced("ui_9s_guide_blue");

            float maxTextW = sz.x - 36f;
            int fitFs = fontSize;
            if (!string.IsNullOrEmpty(title))
            {
                int estFit = Mathf.FloorToInt(maxTextW / Mathf.Max(4f, title.Length * 0.96f));
                fitFs = Mathf.Clamp(Mathf.Min(fontSize, estFit), 18, fontSize);
            }
            var lbl = Label(bar.transform, $"◆  {title}  ◆", fitFs, Color.white, new Vector2(0f, 1f), new Vector2(maxTextW, sz.y - 8f), TextAnchor.MiddleCenter, true, true);
            lbl.horizontalOverflow = HorizontalWrapMode.Overflow;
            return bar.rectTransform;
        }

        /// <summary>淡柠檬黄 / 淡薰衣草紫 扁平分组横幅条（对齐参考图角色晋升/装备详情）。</summary>
        public static RectTransform SectionBanner(Transform parent, string title, Vector2 size, Vector2 pos, bool lavender = false, int fontSize = 21)
        {
            var box = SlicedBox(parent, lavender ? "ui_9s_sec_lavender" : "ui_9s_sec_gold", size, pos, Color.white, "Sec_" + title);
            Color tc = lavender ? Theme.Hex("655285") : Theme.Hex("7A6B3E");
            Label(box.transform, $"◆  {title}  ◆", fontSize, tc, Vector2.zero, size - new Vector2(16f, 4f), TextAnchor.MiddleCenter, true, false);
            return box.rectTransform;
        }

        /// <summary>扁平无框暖沙属性行（对齐参考图：左侧清爽棕字 + 右侧清晰语义色数字）。</summary>
        public static RectTransform StatRow(
            Transform parent, string statIconKey, string statName, string valText,
            Vector2 size, Vector2 pos, Color? valColor = null, bool showUpArrow = false)
        {
            var row = SubRowBox(parent, size, pos, "Stat_" + statName);
            float leftX = -size.x * 0.5f + 26f;
            if (!string.IsNullOrEmpty(statIconKey))
            {
                Icon(row, statIconKey, new Vector2(34f, 34f), new Vector2(leftX, 0f));
                Label(row, statName, 20, Theme.TextBrown, new Vector2(leftX + 26f, 0f), new Vector2(146f, size.y), TextAnchor.MiddleLeft, true, false)
                    .rectTransform.pivot = new Vector2(0f, 0.5f);
            }
            else
            {
                Label(row, statName, 20, Theme.TextBrown, new Vector2(-size.x * 0.5f + 16f, 0f), new Vector2(160f, size.y), TextAnchor.MiddleLeft, true, false)
                    .rectTransform.pivot = new Vector2(0f, 0.5f);
            }

            float rightPad = showUpArrow ? 42f : 16f;
            int valFs = valText != null && valText.Length >= 8 ? 20 : 23;
            Color vc = valColor ?? Theme.TextDark;
            bool needOutline = ColorDist(vc, Color.white) < 0.12f || vc.g > 0.6f || vc.b > 0.6f;
            var valLbl = Label(row, valText, valFs, vc, new Vector2(size.x * 0.5f - rightPad, 0f), new Vector2(Mathf.Max(150f, size.x - 160f), size.y), TextAnchor.MiddleRight, true, needOutline);
            valLbl.rectTransform.pivot = new Vector2(1f, 0.5f);

            if (showUpArrow)
                Icon(row, "ui_arrow_up", new Vector2(24f, 24f), new Vector2(size.x * 0.5f - 20f, 0f));
            return row;
        }

        /// <summary>扁平清爽 6 阶品质圆角槽位框（九宫格无损缩放，细描边 + 纯平品质底色）。</summary>
        public static RectTransform RaritySlot(
            Transform parent, int rarity1To6, string iconKey, Vector2 size, Vector2 pos,
            string bottomRightText = null, string topLeftBadge = null, Action onClick = null,
            bool grayOut = false, bool redDot = false)
        {
            var rt = MakeRect(parent, "Slot_" + iconKey);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;

            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = ArtCache.GetFlatSlot(grayOut ? 1 : rarity1To6);
            bg.type = Image.Type.Sliced;
            bg.color = grayOut ? new Color(0.82f, 0.84f, 0.87f, 1f) : Color.white;
            bg.raycastTarget = onClick != null;

            if (!string.IsNullOrEmpty(iconKey))
            {
                Icon(rt, iconKey, size * 0.72f, new Vector2(0f, 3f), grayOut ? new Color(0.45f, 0.48f, 0.52f, 0.88f) : Color.white);
            }

            if (!string.IsNullOrEmpty(topLeftBadge))
            {
                float bw = Mathf.Clamp(topLeftBadge.Length * 16f + 14f, 44f, size.x - 10f);
                var tag = SlicedBox(rt, "ui_9s_card_pill", new Vector2(bw, 22f), new Vector2(-size.x * 0.5f + bw * 0.5f + 5f, size.y * 0.5f - 14f), Color.white, "Tag");
                Label(tag.transform, topLeftBadge, 14, Color.white, Vector2.zero, tag.rectTransform.sizeDelta, TextAnchor.MiddleCenter, true, false);
            }

            if (!string.IsNullOrEmpty(bottomRightText))
            {
                int bfs = size.x >= 100f ? 19 : (size.x >= 80f ? 17 : 15);
                var bl = Label(rt, bottomRightText, bfs, Color.white, new Vector2(size.x * 0.5f - 7f, -size.y * 0.5f + 15f), new Vector2(size.x - 10f, 24f), TextAnchor.MiddleRight, true, true);
                bl.rectTransform.pivot = new Vector2(1f, 0.5f);
            }

            if (redDot)
                RedDot(rt, new Vector2(size.x * 0.5f - 6f, size.y * 0.5f - 6f), 22f);

            if (onClick != null)
                TapArea(rt, onClick);
            return rt;
        }

        /// <summary>
        /// 扁平舒展 2D 三选一纹章大卡（彻底取代厚重哥特恶魔翼立体塔罗框！）：
        /// 纯平品质色顶栏 + 柔和圆章衬底大图标 + 流派浅色标签 + 宽敞暖沙说明框 + 扁平铭刻底栏。
        /// </summary>
        public static RectTransform TarotEmblemCard(
            Transform parent, int modRarity1To3, string iconKey, string title,
            string synergyTag, string desc, string footerTag,
            Vector2 size, Vector2 pos, float dealDelay, Action onClick)
        {
            var rt = SlicedBox(parent, "ui_9s_modal_shell", size, pos, Color.white, "EmblemCard_" + title).rectTransform;
            rt.GetComponent<Image>().raycastTarget = true;

            string capHex = modRarity1To3 >= 3 ? "F2B82E" : (modRarity1To3 == 2 ? "9E63EB" : "4B9EEB");
            Color softTint = modRarity1To3 >= 3 ? Theme.Hex("FDF2D2") : (modRarity1To3 == 2 ? Theme.Hex("F1E7FC") : Theme.Hex("E5F1FC"));
            BtnSkin footSkin = modRarity1To3 >= 3 ? BtnSkin.Yellow : (modRarity1To3 == 2 ? BtnSkin.Purple : BtnSkin.Blue);

            // 1. 顶部纯平品质色标题栏
            float headerH = 58f;
            var header = RawBox(rt, new Vector2(size.x - 6f, headerH), new Vector2(0f, size.y * 0.5f - headerH * 0.5f - 3f), Color.white, ArtCache.GetTopCap(capHex, 18f), "CardHeader");
            header.type = Image.Type.Sliced;
            int titleFs = !string.IsNullOrEmpty(title) && title.Length >= 6 ? 20 : 23;
            Label(header.transform, title, titleFs, Color.white, new Vector2(0f, 1f), new Vector2(size.x - 20f, 44f), TextAnchor.MiddleCenter, true, true);

            // 2. 中上部清爽正圆双层徽章衬底 + 大纹章图标
            float medY = size.y * 0.175f;
            RawBox(rt, new Vector2(118f, 118f), new Vector2(0f, medY), Theme.Hex(capHex).WithA(0.28f), ArtCache.Circle, "MedallionRim");
            RawBox(rt, new Vector2(108f, 108f), new Vector2(0f, medY), softTint, ArtCache.Circle, "MedallionBg");
            if (!string.IsNullOrEmpty(iconKey))
            {
                var ic = Icon(rt, iconKey, new Vector2(84f, 84f), new Vector2(0f, medY));
                ic.gameObject.AddComponent<CampBobFx>().ScaleY = 0.022f;
            }

            // 3. 流派共鸣浅色标签条
            if (!string.IsNullOrEmpty(synergyTag))
            {
                var synBox = SlicedBox(rt, modRarity1To3 >= 3 ? "ui_9s_sec_gold" : "ui_9s_sec_lavender", new Vector2(size.x - 28f, 34f), new Vector2(0f, -size.y * 0.02f), Color.white, "SynPill");
                Color synCol = modRarity1To3 >= 3 ? Theme.Hex("7A6324") : Theme.Hex("624B86");
                Label(synBox.transform, synergyTag, 17, synCol, Vector2.zero, new Vector2(size.x - 36f, 30f), TextAnchor.MiddleCenter, true, false);
            }

            // 4. 宽敞暖沙词条正文框（占满卡宽 88%，绝不挤在窄缝里！）
            var descBox = SubRowBox(rt, new Vector2(size.x - 24f, 128f), new Vector2(0f, -size.y * 0.215f), "DescBox");
            var descLbl = Label(descBox, desc, 18, Theme.TextDark, Vector2.zero, new Vector2(size.x - 42f, 114f), TextAnchor.MiddleCenter, true, false);
            descLbl.lineSpacing = 1.18f;

            // 5. 底部扁平品质操作胶囊
            if (!string.IsNullOrEmpty(footerTag))
            {
                var foot = SlicedBox(rt, ArtCache.BtnSkinKey(footSkin), new Vector2(size.x - 32f, 44f), new Vector2(0f, -size.y * 0.415f), Color.white, "FootBtn");
                Label(foot.transform, footerTag, 17, Color.white, new Vector2(0f, 1f), new Vector2(size.x - 42f, 36f), TextAnchor.MiddleCenter, true, true);
            }

            if (onClick != null)
                TapArea(rt, onClick, "sfx_emblem_inscribe");

            if (Application.isPlaying)
                rt.gameObject.AddComponent<TarotDealFx>().Init(dealDelay);
            return rt;
        }

        /// <summary>扁平舒展 2D 英雄肖像立绘卡（柔和品质色立绘窗 + 干净白米底 + 清晰碎片进度条）。</summary>
        public static RectTransform HeroPortraitCard(
            Transform parent, Wujin.Sim.HeroRarity rarity, string heroArt,
            string classTag, string rightBadge, bool rightBadgeGreen,
            string nameLine, string subLine, float shardRatio,
            Vector2 size, Vector2 pos, bool owned, bool redDot, Action onClick,
            string levelCornerTag = null)
        {
            var rt = TaskCard(parent, size, pos, "HeroCard_" + heroArt);
            rt.GetComponent<Image>().raycastTarget = onClick != null;

            // 上半部柔和品质浅色立绘窗
            float winW = size.x - 18f;
            float winH = size.y * 0.58f;
            float winY = size.y * 0.5f - winH * 0.5f - 9f;
            Color winCol = owned ? Theme.RaritySoftBg(rarity) : Theme.Hex("E6E9EE");
            var win = RawBox(rt, new Vector2(winW, winH), new Vector2(0f, winY), winCol, ArtCache.Rounded, "PortraitWin").rectTransform;

            // 顶部细品质色横条点缀
            RawBox(win, new Vector2(winW - 8f, 6f), new Vector2(0f, winH * 0.5f - 4f), owned ? Theme.RarityColor(rarity) : Theme.Hex("9EA9B5"), ArtCache.Rounded, "RarityBar");

            RawBox(win, new Vector2(size.x * 0.48f, size.x * 0.14f), new Vector2(0f, -winH * 0.34f), Color.white, ArtCache.SoftShadow, "Shadow");
            float spSz = Mathf.Min(winW * 0.72f, winH * 0.80f);
            var hImg = Icon(win, heroArt, new Vector2(spSz, spSz), new Vector2(0f, -4f),
                owned ? Color.white : new Color(0.45f, 0.48f, 0.54f, 0.88f));
            if (owned) hImg.gameObject.AddComponent<CampBobFx>().ScaleY = 0.020f;

            if (!string.IsNullOrEmpty(classTag))
            {
                var cTag = SlicedBox(win, "ui_9s_card_pill", new Vector2(58f, 24f), new Vector2(-winW * 0.5f + 35f, winH * 0.5f - 20f), Color.white, "ClassTag");
                Label(cTag.transform, classTag, 15, Color.white, Vector2.zero, new Vector2(54f, 22f), TextAnchor.MiddleCenter, true, false);
            }

            if (!string.IsNullOrEmpty(rightBadge))
            {
                var rTag = SlicedBox(win, rightBadgeGreen ? "ui_9s_btn_green" : "ui_9s_card_pill", new Vector2(66f, 25f), new Vector2(winW * 0.5f - 38f, winH * 0.5f - 20f), Color.white, "RightTag");
                Label(rTag.transform, rightBadge, 15, Color.white, Vector2.zero, new Vector2(60f, 22f), TextAnchor.MiddleCenter, true, rightBadgeGreen);
            }

            if (!string.IsNullOrEmpty(levelCornerTag))
            {
                var lvTag = SlicedBox(win, "ui_9s_card_pill", new Vector2(62f, 23f), new Vector2(winW * 0.5f - 36f, -winH * 0.5f + 16f), Color.white, "LvTag");
                Label(lvTag.transform, levelCornerTag, 14, Theme.Gold, Vector2.zero, new Vector2(58f, 20f), TextAnchor.MiddleCenter, true, false);
            }

            float botAreaTop = winY - winH * 0.5f;
            Label(rt, nameLine, 21, Theme.TextDark, new Vector2(0f, botAreaTop - 24f), new Vector2(size.x - 16f, 30f), TextAnchor.MiddleCenter, true, false);
            ProgressBar(rt, new Vector2(size.x - 28f, 24f), new Vector2(0f, -size.y * 0.5f + 26f), shardRatio, redDot ? Theme.Success : Theme.StatCyan, subLine);

            if (redDot)
                RedDot(rt, new Vector2(size.x * 0.5f - 8f, size.y * 0.5f - 8f), 24f);

            if (onClick != null)
                TapArea(rt, onClick);
            return rt;
        }

        /// <summary>扁平 2D 纯色按钮（2px 细墨边 + 1.8px 白内边 + 纯平色彩 + 3px 平底边，零立体浮雕感）。</summary>
        public static Button GlossyBtn(
            Transform parent, string label, Vector2 size, Vector2 pos,
            BtnSkin skin, Action onClick, int fontSize = 26, string iconKey = null, bool redDot = false)
        {
            var img = SlicedBox(parent, ArtCache.BtnSkinKey(skin), size, pos, Color.white, "Btn_" + label);
            img.raycastTarget = true;

            bool isFlatTab = skin == BtnSkin.TabIdle || skin == BtnSkin.TabActive;
            Color tc = skin == BtnSkin.TabIdle ? Theme.Hex("6B5E52")
                : (skin == BtnSkin.TabActive ? Theme.Hex("47330E") : Color.white);
            bool useOutline = !isFlatTab;

            float yOff = 1f;
            if (!string.IsNullOrEmpty(iconKey) && ArtCache.Get(iconKey) != null)
            {
                float icSz = Mathf.Min(size.y * 0.52f, 38f);
                Icon(img.transform, iconKey, new Vector2(icSz, icSz), new Vector2(-size.x * 0.28f, yOff));
                Label(img.transform, label, fontSize, tc, new Vector2(icSz * 0.28f, yOff), size - new Vector2(icSz + 16f, 8f), TextAnchor.MiddleCenter, true, useOutline);
            }
            else
            {
                Label(img.transform, label, fontSize, tc, new Vector2(0f, yOff), size - new Vector2(14f, 8f), TextAnchor.MiddleCenter, true, useOutline);
            }

            if (redDot)
                RedDot(img.rectTransform, new Vector2(size.x * 0.5f - 10f, size.y * 0.5f - 8f), 22f);

            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.pressedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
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

        public static Button CloseCircleBtn(Transform parent, Vector2 pos, Action onClick, float sz = 62f)
        {
            var rt = MakeRect(parent, "BtnClose");
            rt.sizeDelta = new Vector2(sz, sz);
            rt.anchoredPosition = pos;
            RawBox(rt, new Vector2(sz, sz), Vector2.zero, Theme.Ink, ArtCache.Circle, "Rim");
            RawBox(rt, new Vector2(sz - 5f, sz - 5f), Vector2.zero, Theme.Hex("F2665E"), ArtCache.Circle, "Fill");
            Label(rt, "✕", Mathf.RoundToInt(sz * 0.46f), Color.white, new Vector2(0f, 1f), new Vector2(sz, sz), TextAnchor.MiddleCenter, true, true);
            return TapArea(rt, onClick);
        }

        public static Button BackCircleBtn(Transform parent, Vector2 pos, Action onClick, float sz = 64f)
        {
            var rt = MakeRect(parent, "BtnBack");
            rt.sizeDelta = new Vector2(sz, sz);
            rt.anchoredPosition = pos;
            RawBox(rt, new Vector2(sz, sz), Vector2.zero, Theme.Ink, ArtCache.Circle, "Rim");
            RawBox(rt, new Vector2(sz - 5f, sz - 5f), Vector2.zero, Theme.Hex("F2665E"), ArtCache.Circle, "Fill");
            Label(rt, "◀", Mathf.RoundToInt(sz * 0.40f), Color.white, new Vector2(-2f, 1f), new Vector2(sz, sz), TextAnchor.MiddleCenter, true, true);
            return TapArea(rt, onClick);
        }

        public static Image RedDot(Transform parent, Vector2 pos, float sz = 22f)
        {
            var rim = RawBox(parent, new Vector2(sz, sz), pos, Theme.Ink, ArtCache.Circle, "RedDot");
            RawBox(rim.transform, new Vector2(sz - 4f, sz - 4f), Vector2.zero, Theme.Hex("F43F3B"), ArtCache.Circle, "Core");
            return rim;
        }

        public static RectTransform SpeechBubble(Transform parent, string text, Vector2 pos, Vector2? size = null, Action onTap = null)
        {
            Vector2 sz = size ?? new Vector2(228f, 68f);
            var box = TaskCard(parent, sz, pos, "Bubble");
            Label(box, text, 19, Theme.TextDark, Vector2.zero, sz - new Vector2(20f, 12f), TextAnchor.MiddleCenter, true, false);
            if (onTap != null) TapArea(box, onTap);
            return box;
        }

        /// <summary>扁平半透明深炭货币条（对齐参考图右上角清爽扁平胶囊，去除厚金属圆管）。</summary>
        public static RectTransform CurrencyPill(Transform parent, string iconKey, string valText, Vector2 pos, float width = 160f, Action onPlus = null)
        {
            var pill = SlicedBox(parent, "ui_9s_dark_pill", new Vector2(width, 44f), pos, Color.white, "Cur_" + iconKey);
            Icon(pill.transform, iconKey, new Vector2(42f, 42f), new Vector2(-width * 0.5f + 12f, 1f));
            if (onPlus != null)
            {
                var pl = Icon(pill.transform, "ui_plus_green", new Vector2(24f, 24f), new Vector2(width * 0.5f - 14f, 0f));
                TapArea(pl.rectTransform, onPlus);
                TapArea(pill.rectTransform, onPlus);
                Label(pill.transform, valText, 21, Color.white, new Vector2(2f, 0f), new Vector2(width - 62f, 38f), TextAnchor.MiddleCenter, true, true);
            }
            else
            {
                Label(pill.transform, valText, 21, Color.white, new Vector2(12f, 0f), new Vector2(width - 44f, 38f), TextAnchor.MiddleCenter, true, true);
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
            var bg = RawBox(parent, size, pos, Theme.Hex("59524B"), ArtCache.Rounded, "bar");
            var fill = RawBox(bg.transform, new Vector2(Mathf.Max(0f, (size.x - 4f) * Mathf.Clamp01(ratio)), size.y - 4f), Vector2.zero, fillColor, ArtCache.Rounded, "fill");
            fill.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            fill.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            fill.rectTransform.pivot = new Vector2(0f, 0.5f);
            fill.rectTransform.anchoredPosition = new Vector2(2f, 0f);
            if (!string.IsNullOrEmpty(centerText))
                Label(bg.transform, centerText, Mathf.Max(15, Mathf.RoundToInt(size.y * 0.68f)), Color.white, Vector2.zero, size, TextAnchor.MiddleCenter, true, true);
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

            var mask = RawBox(ModalRoot, Vector2.zero, Vector2.zero, new Color(0.06f, 0.08f, 0.12f, 0.72f), ArtCache.White, "ModalMask");
            Stretch(mask.rectTransform);
            mask.raycastTarget = true;

            float yCenterShift = -(SafeTopPad() - SafeBottomPad()) * 0.25f;
            var shellImg = SlicedBox(mask.transform, "ui_9s_modal_shell", boxSize, new Vector2(0f, yCenterShift), Color.white, "ModalShell");
            shellImg.raycastTarget = true;
            var shell = shellImg.rectTransform;

            float headerH = 76f;
            var header = SlicedBox(shell, "ui_9s_header_blue", new Vector2(boxSize.x - 6f, headerH), new Vector2(0f, boxSize.y * 0.5f - headerH * 0.5f - 3f), Color.white, "BlueHeader");
            Label(header.transform, title, 30, Color.white, new Vector2(0f, 1f), new Vector2(boxSize.x - 148f, 56f), TextAnchor.MiddleCenter, true, true);

            if (onClose != null)
            {
                CloseCircleBtn(shell, new Vector2(boxSize.x * 0.5f - 34f, boxSize.y * 0.5f - 38f), () =>
                {
                    Clear(ModalRoot);
                    onClose();
                }, 58f);
            }

            float usedTop = headerH + 3f;
            if (!string.IsNullOrEmpty(stageBgKey) && stageHeight > 20f)
            {
                stageRoot = CoverFrame(shell, stageBgKey, new Vector2(boxSize.x - 10f, stageHeight),
                    new Vector2(0f, boxSize.y * 0.5f - usedTop - stageHeight * 0.5f), Theme.Hex("233C54"), false, "ModalStage");
                RawBox(shell, new Vector2(boxSize.x - 10f, 2f), new Vector2(0f, boxSize.y * 0.5f - usedTop - stageHeight), Theme.SoftBorder, ArtCache.White, "StageDiv");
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
            var card = SlicedBox(ToastRoot, "ui_9s_dark_pill", new Vector2(600f, 64f), new Vector2(0f, 220f), Color.white, "Toast").rectTransform;
            Label(card, message, 24, Color.white, Vector2.zero, new Vector2(568f, 54f), TextAnchor.MiddleCenter, true, true);
            card.gameObject.AddComponent<ToastFloatFx>();
        }
    }

    public sealed class CanvasAspectWatcher : MonoBehaviour
    {
        int _lastW, _lastH;

        void Update()
        {
            int cw = UiKit.Canvas != null && UiKit.Canvas.pixelRect.width > 16f ? Mathf.RoundToInt(UiKit.Canvas.pixelRect.width) : Screen.width;
            int ch = UiKit.Canvas != null && UiKit.Canvas.pixelRect.height > 16f ? Mathf.RoundToInt(UiKit.Canvas.pixelRect.height) : Screen.height;
            if (cw == _lastW && ch == _lastH) return;
            bool hadPrev = _lastW > 0 && _lastH > 0;
            _lastW = cw;
            _lastH = ch;
            if (UiKit.Scaler != null)
                UiKit.Scaler.matchWidthOrHeight = UiKit.CalcMatchFactor();
            if (hadPrev && GameApp.Instance != null)
                GameApp.Instance.NotifyViewportChanged();
        }
    }

    public sealed class PressScaleFx : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        Vector3 _baseScale = Vector3.one;
        bool _inited;

        void Capture() { if (!_inited) { _baseScale = transform.localScale; _inited = true; } }
        public void OnPointerDown(PointerEventData eventData) { Capture(); transform.localScale = _baseScale * 0.95f; }
        public void OnPointerUp(PointerEventData eventData) { Capture(); transform.localScale = _baseScale; }
        public void OnPointerExit(PointerEventData eventData) { Capture(); transform.localScale = _baseScale; }
    }

    public sealed class CampBobFx : MonoBehaviour
    {
        public float Speed = 2.5f;
        public float ScaleY = 0.028f;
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
            transform.localScale = new Vector3(0.84f, 0.84f, 1f);
        }

        void Update()
        {
            var cg = EnsureCg();
            _t += Time.unscaledDeltaTime;
            if (_t < _delay) return;
            float u = Mathf.Clamp01((_t - _delay) / 0.22f);
            cg.alpha = Mathf.Clamp01(u * 1.4f);
            float overshoot = 1f + Mathf.Sin(u * Mathf.PI) * 0.04f * (1f - u * 0.5f);
            float sc = Mathf.Lerp(0.84f, 1f, u) * overshoot;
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
