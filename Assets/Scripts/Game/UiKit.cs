using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Wujin
{
    /// <summary>
    /// 《无尽纹章》商业级 UGUI 组件库：
    /// 封装羊皮纸镶边大卡、天蓝高光弹窗、双翼绯红铭牌、5层糖果立体按钮、6阶品质斜切槽位、四维圆章属性行与全遮罩插画舞台。
    /// </summary>
    public static class UiKit
    {
        public const float DesignW = 750f;
        public const float DesignH = 1334f;

        public static Canvas Canvas { get; private set; }
        public static RectTransform Root { get; private set; }
        public static RectTransform ModalRoot { get; private set; }
        public static RectTransform ToastRoot { get; private set; }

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

            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(DesignW, DesignH);
            scaler.matchWidthOrHeight = 0.5f;
            cgo.AddComponent<GraphicRaycaster>();

            Root = MakeRect(cgo.transform, "Root");
            Stretch(Root);

            ModalRoot = MakeRect(cgo.transform, "Modals");
            Stretch(ModalRoot);

            ToastRoot = MakeRect(cgo.transform, "Toasts");
            Stretch(ToastRoot);
        }

        public static float SafeTopPad()
        {
            var sa = Screen.safeArea;
            if (Screen.height <= 0) return 14f;
            float ratio = (Screen.height - sa.yMax) / Screen.height;
            return Mathf.Clamp(ratio * DesignH, 10f, 72f);
        }

        public static float SafeBottomPad()
        {
            var sa = Screen.safeArea;
            if (Screen.height <= 0) return 8f;
            float ratio = sa.yMin / Screen.height;
            return Mathf.Clamp(ratio * DesignH, 6f, 40f);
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

        /// <summary>向后兼容旧 InkCard 调用，同时自动映射至新版精致 9 宫格。</summary>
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

        /// <summary>全屏等比铺满（Cover，绝不留黑边/绿边）的背景图。</summary>
        public static Image CoverBg(Transform parent, string artKey, Color fallbackColor)
        {
            var holder = MakeRect(parent, "CoverBg");
            Stretch(holder);
            holder.gameObject.AddComponent<RectMask2D>();

            var artRt = MakeRect(holder, "Art");
            artRt.anchorMin = artRt.anchorMax = new Vector2(0.5f, 0.5f);
            var img = artRt.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            var sp = ArtCache.Get(artKey);
            if (sp != null)
            {
                img.sprite = sp;
                float sw = sp.rect.width, sh = sp.rect.height;
                float scale = Mathf.Max((DesignW + 90f) / sw, (DesignH + 260f) / sh);
                artRt.sizeDelta = new Vector2(sw * scale, sh * scale);
            }
            else
            {
                img.sprite = ArtCache.White;
                img.color = fallbackColor;
                artRt.sizeDelta = new Vector2(DesignW + 100f, DesignH + 300f);
            }
            return img;
        }

        /// <summary>固定尺寸视窗内等比裁切铺满（Cover-Fit，彻底杜绝参考图1中的左右空白边！）。</summary>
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
                float scale = Mathf.Max((innerSz.x + 6f) / sw, (innerSz.y + 6f) / sh);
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

        /// <summary>高清描边投影字：当 outline=true 时叠加双层描边与微立体下投影，复刻参考图2–11粗黑描边字感。</summary>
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
                float d = fontSize >= 34 ? 2.6f : (fontSize >= 22 ? 2.1f : 1.7f);
                ol.effectDistance = new Vector2(d, -d);

                var sh = rt.gameObject.AddComponent<Shadow>();
                sh.effectColor = new Color(0.08f, 0.06f, 0.05f, 0.85f);
                sh.effectDistance = new Vector2(0f, -d * 1.35f);
            }
            return t;
        }

        /// <summary>双翼绯红大铭牌（参考图7/9 顶部「锻造台」「翅膀」）。</summary>
        public static RectTransform WingedPlaque(Transform parent, string title, Vector2 pos, Vector2? size = null, int fontSize = 27)
        {
            Vector2 sz = size ?? new Vector2(360f, 88f);
            var img = Icon(parent, "ui_plaque_winged", sz, pos);
            img.preserveAspect = false;
            Label(img.transform, title, fontSize, Color.white, new Vector2(0f, 3f), new Vector2(sz.x - 110f, sz.y - 12f), TextAnchor.MiddleCenter, true, true);
            return img.rectTransform;
        }

        /// <summary>金色/淡紫分组横幅条（参考图3/9/10/11「◆ 基础属性 ◆」「◆ 特殊属性 ◆」）。</summary>
        public static RectTransform SectionBanner(Transform parent, string title, Vector2 size, Vector2 pos, bool lavender = false, int fontSize = 20)
        {
            var box = SlicedBox(parent, lavender ? "ui_9s_sec_lavender" : "ui_9s_sec_gold", size, pos, Color.white, "Sec_" + title);
            Color tc = lavender ? Theme.Hex("694B96") : Theme.Hex("856E38");
            Label(box.transform, $"◆   {title}   ◆", fontSize, tc, Vector2.zero, size - new Vector2(16f, 4f), TextAnchor.MiddleCenter, true, false);
            return box.rectTransform;
        }

        /// <summary>四维圆章属性条（参考图2/3/10/11：左圆章 + 属性名 + 右侧粗描边数值 + 可选绿色上升箭头）。</summary>
        public static RectTransform StatRow(
            Transform parent, string statIconKey, string statName, string valText,
            Vector2 size, Vector2 pos, Color? valColor = null, bool showUpArrow = false)
        {
            var row = SubRowBox(parent, size, pos, "Stat_" + statName);
            float leftX = -size.x * 0.5f + 26f;
            if (!string.IsNullOrEmpty(statIconKey))
            {
                Icon(row, statIconKey, new Vector2(34f, 34f), new Vector2(leftX, 0f));
                Label(row, statName, 19, Theme.TextBrown, new Vector2(leftX + 26f, 0f), new Vector2(120f, size.y), TextAnchor.MiddleLeft, true, false)
                    .rectTransform.pivot = new Vector2(0f, 0.5f);
            }
            else
            {
                Label(row, statName, 19, Theme.TextBrown, new Vector2(-size.x * 0.5f + 16f, 0f), new Vector2(150f, size.y), TextAnchor.MiddleLeft, true, false)
                    .rectTransform.pivot = new Vector2(0f, 0.5f);
            }

            float rightPad = showUpArrow ? 42f : 16f;
            int valFs = valText != null && valText.Length >= 7 ? 19 : 22;
            var valLbl = Label(row, valText, valFs, valColor ?? Color.white, new Vector2(size.x * 0.5f - rightPad, 0f), new Vector2(Mathf.Max(160f, size.x - 168f), size.y), TextAnchor.MiddleRight, true, true);
            valLbl.rectTransform.pivot = new Vector2(1f, 0.5f);

            if (showUpArrow)
                Icon(row, "ui_arrow_up", new Vector2(26f, 26f), new Vector2(size.x * 0.5f - 22f, 0f));
            return row;
        }

        /// <summary>6阶品质斜切高光槽位框（参考图2/5/8/11 底部装备格、掉落格、英雄格）。</summary>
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
                Icon(rt, iconKey, size * 0.74f, new Vector2(0f, 3f), grayOut ? new Color(0.32f, 0.35f, 0.40f, 0.9f) : Color.white);
            }

            if (!string.IsNullOrEmpty(topLeftBadge))
            {
                var tag = SlicedBox(rt, "ui_9s_dark_pill", new Vector2(Mathf.Min(size.x * 0.58f, 66f), 22f), new Vector2(-size.x * 0.5f + 33f, size.y * 0.5f - 14f), Color.white, "Tag");
                Label(tag.transform, topLeftBadge, 12, Color.white, Vector2.zero, tag.rectTransform.sizeDelta, TextAnchor.MiddleCenter, true, true);
            }

            if (!string.IsNullOrEmpty(bottomRightText))
            {
                var bl = Label(rt, bottomRightText, size.x >= 110f ? 17 : 14, Color.white, new Vector2(size.x * 0.5f - 10f, -size.y * 0.5f + 16f), new Vector2(size.x - 14f, 24f), TextAnchor.MiddleRight, true, true);
                bl.rectTransform.pivot = new Vector2(1f, 0.5f);
            }

            if (redDot)
                RedDot(rt, new Vector2(size.x * 0.5f - 8f, size.y * 0.5f - 8f), 22f);

            if (onClick != null)
                TapArea(rt, onClick);
            return rt;
        }

        /// <summary>手绘竖版塔罗纹章大卡（用于战斗三选一圣坛：皇冠圆章 + 腰封铭牌 + 羊皮纸卷轴描述）。</summary>
        public static RectTransform TarotEmblemCard(
            Transform parent, int modRarity1To3, string iconKey, string title,
            string synergyTag, string desc, string footerTag,
            Vector2 size, Vector2 pos, float dealDelay, Action onClick)
        {
            var rt = MakeRect(parent, "Tarot_" + title);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;

            RawBox(rt, new Vector2(size.x * 0.84f, size.y * 0.88f), new Vector2(0f, -12f), new Color(0f, 0f, 0f, 0.44f), ArtCache.Rounded, "Shadow");

            var frame = Icon(rt, ArtCache.TarotKeyForRarity(modRarity1To3), size, Vector2.zero);
            frame.preserveAspect = false;
            frame.raycastTarget = true;

            Color glowCol = modRarity1To3 >= 3
                ? new Color(1f, 0.82f, 0.28f, 0.26f)
                : (modRarity1To3 == 2 ? new Color(0.76f, 0.48f, 1f, 0.24f) : new Color(0.38f, 0.72f, 1f, 0.22f));
            RawBox(rt, new Vector2(size.x * 0.44f, size.x * 0.44f), new Vector2(0f, size.y * 0.145f), glowCol, ArtCache.Circle, "MedallionGlow");

            if (!string.IsNullOrEmpty(iconKey))
            {
                var ic = Icon(rt, iconKey, new Vector2(size.x * 0.42f, size.x * 0.42f), new Vector2(0f, size.y * 0.145f));
                ic.gameObject.AddComponent<CampBobFx>().ScaleY = 0.024f;
            }

            int titleFs = !string.IsNullOrEmpty(title) && title.Length >= 7 ? 17 : 20;
            Label(rt, title, titleFs, Color.white, new Vector2(0f, -size.y * 0.041f), new Vector2(size.x * 0.72f, 34f), TextAnchor.MiddleCenter, true, true);

            if (!string.IsNullOrEmpty(synergyTag))
            {
                Color synCol = modRarity1To3 >= 3 ? Theme.Hex("B45309") : Theme.Hex("6D28D9");
                Label(rt, synergyTag, 14, synCol, new Vector2(0f, -size.y * 0.132f), new Vector2(size.x * 0.62f, 24f), TextAnchor.MiddleCenter, true, false);
            }

            var descLbl = Label(rt, desc, 15, Theme.TextDark, new Vector2(0f, -size.y * 0.256f), new Vector2(size.x * 0.58f, size.y * 0.19f), TextAnchor.MiddleCenter, true, false);
            descLbl.lineSpacing = 1.08f;

            if (!string.IsNullOrEmpty(footerTag))
            {
                Color footCol = modRarity1To3 >= 3 ? Theme.Hex("C2410C") : modRarity1To3 == 2 ? Theme.Hex("7E22CE") : Theme.Hex("1D4ED8");
                Label(rt, footerTag, 13, footCol, new Vector2(0f, -size.y * 0.362f), new Vector2(size.x * 0.62f, 22f), TextAnchor.MiddleCenter, true, false);
            }

            if (onClick != null)
                TapArea(rt, onClick, "sfx_emblem_inscribe");

            if (Application.isPlaying)
                rt.gameObject.AddComponent<TarotDealFx>().Init(dealDelay);
            return rt;
        }

        /// <summary>手绘 TCG 英雄肖像立绘卡（上窗二头身立绘 + 下窗内置羊皮纸铭牌与碎片条，彻底消除多层框嵌套）。</summary>
        public static RectTransform HeroPortraitCard(
            Transform parent, Wujin.Sim.HeroRarity rarity, string heroArt,
            string classTag, string rightBadge, bool rightBadgeGreen,
            string nameLine, string subLine, float shardRatio,
            Vector2 size, Vector2 pos, bool owned, bool redDot, Action onClick)
        {
            var rt = MakeRect(parent, "HeroCard_" + heroArt);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;

            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = ArtCache.Get(ArtCache.HeroCardKeyForRarity(rarity)) ?? ArtCache.InkCard;
            bg.preserveAspect = false;
            bg.color = owned ? Color.white : new Color(0.74f, 0.77f, 0.82f, 1f);
            bg.raycastTarget = onClick != null;

            RawBox(rt, new Vector2(size.x * 0.44f, size.x * 0.14f), new Vector2(0f, -size.y * 0.12f), Color.white, ArtCache.SoftShadow, "Shadow");
            var hImg = Icon(rt, heroArt, new Vector2(size.x * 0.58f, size.x * 0.58f), new Vector2(0f, size.y * 0.105f),
                owned ? Color.white : new Color(0.32f, 0.35f, 0.42f, 0.92f));
            if (owned) hImg.gameObject.AddComponent<CampBobFx>().ScaleY = 0.022f;

            if (!string.IsNullOrEmpty(classTag))
            {
                var cTag = SlicedBox(rt, "ui_9s_dark_pill", new Vector2(56f, 23f), new Vector2(-size.x * 0.26f, size.y * 0.355f), Color.white, "ClassTag");
                Label(cTag.transform, classTag, 13, Color.white, Vector2.zero, new Vector2(50f, 20f), TextAnchor.MiddleCenter, true, true);
            }

            if (!string.IsNullOrEmpty(rightBadge))
            {
                var rTag = SlicedBox(rt, rightBadgeGreen ? "ui_9s_btn_green" : "ui_9s_dark_pill", new Vector2(62f, 24f), new Vector2(size.x * 0.25f, size.y * 0.355f), Color.white, "RightTag");
                Label(rTag.transform, rightBadge, 13, Color.white, Vector2.zero, new Vector2(56f, 20f), TextAnchor.MiddleCenter, true, true);
            }

            Label(rt, nameLine, 17, Theme.TextDark, new Vector2(0f, -size.y * 0.292f), new Vector2(size.x * 0.74f, 24f), TextAnchor.MiddleCenter, true, false);
            ProgressBar(rt, new Vector2(size.x * 0.70f, 18f), new Vector2(0f, -size.y * 0.378f), shardRatio, redDot ? Theme.Success : Theme.StatCyan, subLine);

            if (redDot)
                RedDot(rt, new Vector2(size.x * 0.43f, size.y * 0.43f), 24f);

            if (onClick != null)
                TapArea(rt, onClick);
            return rt;
        }

        /// <summary>商业级 5 层糖果高光立体按钮（参考图2/3/4/8/9/10）。</summary>
        public static Button GlossyBtn(
            Transform parent, string label, Vector2 size, Vector2 pos,
            BtnSkin skin, Action onClick, int fontSize = 24, string iconKey = null, bool redDot = false)
        {
            var img = SlicedBox(parent, ArtCache.BtnSkinKey(skin), size, pos, Color.white, "Btn_" + label);
            img.raycastTarget = true;

            float yOff = 2f; // 视觉居中在按钮上半亮面（避开底部 8px 立体厚边）
            if (!string.IsNullOrEmpty(iconKey) && ArtCache.Get(iconKey) != null)
            {
                float icSz = Mathf.Min(size.y * 0.54f, 38f);
                Icon(img.transform, iconKey, new Vector2(icSz, icSz), new Vector2(-size.x * 0.27f, yOff));
                Label(img.transform, label, fontSize, Color.white, new Vector2(icSz * 0.30f, yOff), size - new Vector2(icSz + 16f, 8f), TextAnchor.MiddleCenter, true, true);
            }
            else
            {
                Color tc = skin == BtnSkin.TabIdle ? Theme.Hex("E8DFD5") : Color.white;
                Label(img.transform, label, fontSize, tc, new Vector2(0f, yOff), size - new Vector2(14f, 8f), TextAnchor.MiddleCenter, true, true);
            }

            if (redDot)
                RedDot(img.rectTransform, new Vector2(size.x * 0.5f - 12f, size.y * 0.5f - 10f), 22f);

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

        /// <summary>向后兼容 StickerBtn 并自动路由到商业级 5 层立体按钮皮肤。</summary>
        public static Button StickerBtn(
            Transform parent, string label, Vector2 size, Vector2 pos,
            Color fill, Action onClick, int fontSize = 24, string iconKey = null)
        {
            BtnSkin skin = BtnSkin.Blue;
            if (ColorDist(fill, Theme.Primary) < 0.25f) skin = BtnSkin.Yellow;
            else if (ColorDist(fill, Theme.Success) < 0.30f) skin = BtnSkin.Green;
            else if (ColorDist(fill, Theme.AdTeal) < 0.30f) skin = BtnSkin.Mint;
            else if (ColorDist(fill, Theme.Danger) < 0.30f) skin = BtnSkin.Red;
            else if (ColorDist(fill, Theme.PanelDark) < 0.25f) skin = BtnSkin.Gray;
            return GlossyBtn(parent, label, size, pos, skin, onClick, fontSize, iconKey);
        }

        public static Button CloseCircleBtn(Transform parent, Vector2 pos, Action onClick, float sz = 66f)
        {
            var img = Icon(parent, "ui_btn_close", new Vector2(sz, sz), pos);
            img.raycastTarget = true;
            return TapArea(img.rectTransform, onClick);
        }

        public static Button BackCircleBtn(Transform parent, Vector2 pos, Action onClick, float sz = 72f)
        {
            var img = Icon(parent, "ui_btn_back", new Vector2(sz, sz), pos);
            img.raycastTarget = true;
            return TapArea(img.rectTransform, onClick);
        }

        public static Image RedDot(Transform parent, Vector2 pos, float sz = 24f)
            => Icon(parent, "ui_red_dot", new Vector2(sz, sz), pos);

        public static RectTransform SpeechBubble(Transform parent, string text, Vector2 pos, Vector2? size = null, Action onTap = null)
        {
            Vector2 sz = size ?? new Vector2(210f, 68f);
            var img = Icon(parent, "ui_speech_bubble", sz, pos);
            img.preserveAspect = false;
            Label(img.transform, text, 17, Theme.TextDark, new Vector2(0f, 7f), new Vector2(sz.x - 22f, sz.y - 22f), TextAnchor.MiddleCenter, true, false);
            if (onTap != null) TapArea(img.rectTransform, onTap);
            return img.rectTransform;
        }

        /// <summary>半透明深炭货币胶囊（参考图4/5/10/11：左侧溢出货币大图标 + 可选绿色加号 + 右侧粗白数值）。</summary>
        public static RectTransform CurrencyPill(Transform parent, string iconKey, string valText, Vector2 pos, float width = 148f, Action onPlus = null)
        {
            var pill = SlicedBox(parent, "ui_9s_dark_pill", new Vector2(width, 42f), pos, Color.white, "Cur_" + iconKey);
            Icon(pill.transform, iconKey, new Vector2(44f, 44f), new Vector2(-width * 0.5f + 12f, 1f));
            if (onPlus != null)
            {
                var pl = Icon(pill.transform, "ui_plus_green", new Vector2(24f, 24f), new Vector2(-width * 0.5f + 30f, -10f));
                TapArea(pl.rectTransform, onPlus);
                TapArea(pill.rectTransform, onPlus);
            }
            Label(pill.transform, valText, 20, Color.white, new Vector2(14f, 0f), new Vector2(width - 44f, 38f), TextAnchor.MiddleCenter, true, true);
            return pill.rectTransform;
        }

        /// <summary>轻量点击热区（带按压缩放动效）。</summary>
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
                Label(bg.transform, centerText, Mathf.Max(14, Mathf.RoundToInt(size.y * 0.68f)), Color.white, Vector2.zero, size, TextAnchor.MiddleCenter, true, true);
            return (bg.rectTransform, fill.rectTransform);
        }

        /// <summary>
        /// 参考图3 & 图10 商业标准弹窗：
        /// 天蓝色高光顶栏 + 右上角红圆关闭键 + 可选暗黑圣殿/聚光舞台插画区 + 暖奶油内容区。
        /// </summary>
        public static RectTransform OpenStandardModal(
            string title, Vector2 boxSize, string stageBgKey, float stageHeight,
            out RectTransform stageRoot, out RectTransform content, Action onClose = null)
        {
            Clear(ModalRoot);
            var mask = RawBox(ModalRoot, Vector2.zero, Vector2.zero, new Color(0.05f, 0.07f, 0.10f, 0.76f), ArtCache.White, "ModalMask");
            Stretch(mask.rectTransform);
            mask.raycastTarget = true;

            var shellImg = SlicedBox(mask.transform, "ui_9s_modal_shell", boxSize, Vector2.zero, Color.white, "ModalShell");
            shellImg.raycastTarget = true;
            var shell = shellImg.rectTransform;

            // 顶部天蓝高光横栏（参考图3/10）
            float headerH = 74f;
            var header = SlicedBox(shell, "ui_9s_header_blue", new Vector2(boxSize.x - 4f, headerH), new Vector2(0f, boxSize.y * 0.5f - headerH * 0.5f - 2f), Color.white, "BlueHeader");
            Label(header.transform, title, 30, Color.white, new Vector2(0f, 2f), new Vector2(boxSize.x - 140f, 56f), TextAnchor.MiddleCenter, true, true);

            if (onClose != null)
            {
                CloseCircleBtn(shell, new Vector2(boxSize.x * 0.5f - 30f, boxSize.y * 0.5f - 32f), () =>
                {
                    Clear(ModalRoot);
                    onClose();
                }, 66f);
            }

            float usedTop = headerH + 4f;
            if (!string.IsNullOrEmpty(stageBgKey) && stageHeight > 20f)
            {
                stageRoot = CoverFrame(shell, stageBgKey, new Vector2(boxSize.x - 16f, stageHeight),
                    new Vector2(0f, boxSize.y * 0.5f - usedTop - stageHeight * 0.5f), Theme.Hex("1D3549"), false, "ModalStage");
                var divLine = RawBox(shell, new Vector2(boxSize.x - 14f, 4f), new Vector2(0f, boxSize.y * 0.5f - usedTop - stageHeight), Theme.Ink, ArtCache.White, "StageDiv");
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
            var card = SlicedBox(ToastRoot, "ui_9s_dark_pill", new Vector2(560f, 62f), new Vector2(0f, 250f), Color.white, "Toast").rectTransform;
            Label(card, message, 23, Color.white, Vector2.zero, new Vector2(530f, 54f), TextAnchor.MiddleCenter, true, true);
            card.gameObject.AddComponent<ToastFloatFx>();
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

    /// <summary>营地与展台棋子轻柔呼吸浮动组件。</summary>
    public sealed class CampBobFx : MonoBehaviour
    {
        public float Speed = 2.6f;
        public float ScaleY = 0.035f;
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
            if (_t > 1.0f) _cg.alpha = Mathf.Clamp01(1f - (_t - 1.0f) / 0.45f);
            if (_t >= 1.45f) Destroy(gameObject);
        }
    }

    /// <summary>三选一塔罗纹章卡错峰翻牌弹出动效。</summary>
    public sealed class TarotDealFx : MonoBehaviour
    {
        float _delay;
        float _t;
        CanvasGroup _cg;

        public void Init(float delay)
        {
            _delay = delay;
            _cg = gameObject.GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
            _cg.alpha = 0f;
            transform.localScale = new Vector3(0.76f, 0.76f, 1f);
        }

        void Update()
        {
            _t += Time.unscaledDeltaTime;
            if (_t < _delay) return;
            float u = Mathf.Clamp01((_t - _delay) / 0.24f);
            _cg.alpha = Mathf.Clamp01(u * 1.4f);
            float overshoot = 1f + Mathf.Sin(u * Mathf.PI) * 0.06f * (1f - u * 0.5f);
            float sc = Mathf.Lerp(0.76f, 1f, u) * overshoot;
            transform.localScale = new Vector3(sc, sc, 1f);
            if (u >= 1f)
            {
                transform.localScale = Vector3.one;
                _cg.alpha = 1f;
                Destroy(this);
            }
        }
    }
}
