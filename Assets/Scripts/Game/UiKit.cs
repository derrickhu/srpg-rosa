using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Wujin
{
    /// <summary>统一 UGUI 构建器：严格封装 mvpTheme 纸感卡片、蓝灰外壳、粗墨边贴纸按钮与自适应安全区。</summary>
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
            if (Screen.height <= 0) return 16f;
            float ratio = (Screen.height - sa.yMax) / Screen.height;
            return Mathf.Clamp(ratio * DesignH, 12f, 76f);
        }

        public static float SafeBottomPad()
        {
            var sa = Screen.safeArea;
            if (Screen.height <= 0) return 8f;
            float ratio = sa.yMin / Screen.height;
            return Mathf.Clamp(ratio * DesignH, 6f, 44f);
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
                UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }

        public static Image RawBox(Transform parent, Vector2 size, Vector2 pos, Color col, Sprite sp = null, string name = "box")
        {
            var rt = MakeRect(parent, name);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sp ?? ArtCache.Rounded;
            img.type = img.sprite == ArtCache.Rounded || img.sprite == ArtCache.InkCard || img.sprite == ArtCache.StickerBox
                ? Image.Type.Sliced
                : Image.Type.Simple;
            img.color = col;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>构建带 #1A1410 粗黑墨边的圆角卡片（如米白纸卡 Theme.Paper 或冷蓝灰底框 Theme.Panel）。</summary>
        public static RectTransform InkCard(Transform parent, Vector2 size, Vector2 pos, Color fillColor, string name = "card")
        {
            var outer = RawBox(parent, size, pos, Theme.Ink, ArtCache.Rounded, name);
            var inner = RawBox(outer.transform, size - new Vector2(6f, 6f), new Vector2(0f, 1f), fillColor, ArtCache.Rounded, "fill");
            inner.rectTransform.localScale = Vector3.one;
            return outer.rectTransform;
        }

        /// <summary>构建全屏等比铺满（Cover）的背景图。</summary>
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
                float scale = Mathf.Max((DesignW + 80f) / sw, (DesignH + 220f) / sh);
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
            t.raycastTarget = false;
            if (outline)
            {
                var ol = rt.gameObject.AddComponent<Outline>();
                ol.effectColor = Theme.Ink;
                ol.effectDistance = new Vector2(2f, -2f);
            }
            return t;
        }

        /// <summary>构建 mvpTheme 标志性立体贴纸按钮（外衬 2px 米白圈 + 3px 粗墨边 + 下沿立体阴影 + 按压缩放）。</summary>
        public static Button StickerBtn(
            Transform parent, string label, Vector2 size, Vector2 pos,
            Color fill, Action onClick, int fontSize = 26, string iconKey = null)
        {
            var halo = RawBox(parent, size + new Vector2(6f, 6f), pos, Theme.Paper, ArtCache.Rounded, "btn_" + label);
            halo.raycastTarget = true;
            var ink = RawBox(halo.transform, size, Vector2.zero, Theme.Ink, ArtCache.Rounded, "ink");
            var lip = RawBox(ink.transform, size - new Vector2(6f, 6f), new Vector2(0f, -1.5f), Theme.Shade(fill, 0.76f), ArtCache.Rounded, "lip");
            var body = RawBox(ink.transform, size - new Vector2(6f, 11f), new Vector2(0f, 2f), fill, ArtCache.Rounded, "body");

            Color txtCol = (fill == Theme.Primary || fill == Theme.Paper) ? Theme.Ink : Theme.TextOnDark;
            bool needOutline = txtCol == Theme.TextOnDark;

            if (!string.IsNullOrEmpty(iconKey) && ArtCache.Get(iconKey) != null)
            {
                float icSz = Mathf.Min(size.y * 0.56f, 38f);
                Icon(body.transform, iconKey, new Vector2(icSz, icSz), new Vector2(-size.x * 0.24f, 0f));
                Label(body.transform, label, fontSize, txtCol, new Vector2(icSz * 0.35f, 0f), size - new Vector2(icSz + 14f, 4f), TextAnchor.MiddleCenter, true, needOutline);
            }
            else
            {
                Label(body.transform, label, fontSize, txtCol, Vector2.zero, size - new Vector2(12f, 4f), TextAnchor.MiddleCenter, true, needOutline);
            }

            var btn = halo.gameObject.AddComponent<Button>();
            btn.targetGraphic = halo;
            var cb = btn.colors;
            cb.pressedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            btn.colors = cb;
            btn.onClick.AddListener(() =>
            {
                SrpgAudio.Play("ui_click", 0.65f);
                onClick?.Invoke();
            });
            halo.gameObject.AddComponent<PressScaleFx>();
            return btn;
        }

        /// <summary>轻量扁平点击区（用于卡片本身点击）。</summary>
        public static Button TapArea(RectTransform target, Action onClick, string sfx = "ui_click")
        {
            var img = target.GetComponent<Image>();
            if (img == null)
            {
                img = target.gameObject.AddComponent<Image>();
                img.color = Color.clear;
            }
            img.raycastTarget = true;
            var btn = target.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() =>
            {
                if (!string.IsNullOrEmpty(sfx)) SrpgAudio.Play(sfx, 0.6f);
                onClick?.Invoke();
            });
            target.gameObject.AddComponent<PressScaleFx>();
            return btn;
        }

        public static (RectTransform Bg, RectTransform Fill) ProgressBar(
            Transform parent, Vector2 size, Vector2 pos, float ratio, Color fillColor)
        {
            var bg = RawBox(parent, size, pos, Theme.Ink, ArtCache.Rounded, "bar");
            var slot = RawBox(bg.transform, size - new Vector2(4f, 4f), Vector2.zero, Theme.Hex("232A38"), ArtCache.Rounded, "slot");
            var fill = RawBox(slot.transform, new Vector2(Mathf.Max(0f, (size.x - 4f) * Mathf.Clamp01(ratio)), size.y - 4f), Vector2.zero, fillColor, ArtCache.Rounded, "fill");
            fill.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            fill.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            fill.rectTransform.pivot = new Vector2(0f, 0.5f);
            fill.rectTransform.anchoredPosition = Vector2.zero;
            return (bg.rectTransform, fill.rectTransform);
        }

        public static RectTransform OpenModalMask(string title, Vector2 boxSize, out RectTransform content, Action onClose = null)
        {
            Clear(ModalRoot);
            var mask = RawBox(ModalRoot, Vector2.zero, Vector2.zero, new Color(0.06f, 0.08f, 0.12f, 0.72f), ArtCache.White, "ModalMask");
            Stretch(mask.rectTransform);
            mask.raycastTarget = true;

            var shell = InkCard(mask.transform, boxSize, Vector2.zero, Theme.Panel, "ModalShell");
            // 顶部标题飘带
            var header = InkCard(shell, new Vector2(Mathf.Min(boxSize.x - 90f, 420f), 62f), new Vector2(0f, boxSize.y * 0.5f - 6f), Theme.Primary, "Header");
            Label(header, title, 30, Theme.Ink, Vector2.zero, new Vector2(380f, 54f), TextAnchor.MiddleCenter, true);

            if (onClose != null)
            {
                StickerBtn(shell, "×", new Vector2(56f, 56f), new Vector2(boxSize.x * 0.5f - 36f, boxSize.y * 0.5f - 36f), Theme.Danger, () =>
                {
                    Clear(ModalRoot);
                    onClose();
                }, 32);
            }

            var paper = InkCard(shell, boxSize - new Vector2(28f, 82f), new Vector2(0f, -24f), Theme.Paper, "BodyPaper");
            content = MakeRect(paper, "Content");
            Stretch(content, 14f, 14f, 14f, 14f);
            return mask.rectTransform;
        }

        public static void Toast(string message)
        {
            if (ToastRoot == null || string.IsNullOrEmpty(message)) return;
            var card = InkCard(ToastRoot, new Vector2(540f, 64f), new Vector2(0f, 240f), Theme.Ink.WithA(0.92f), "Toast");
            Label(card, message, 24, Theme.Paper, Vector2.zero, new Vector2(510f, 56f), TextAnchor.MiddleCenter, true);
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
}
