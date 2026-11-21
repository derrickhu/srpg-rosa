using UnityEngine;
using UnityEngine.UI;

namespace Wujin
{
    /// <summary>1080x1920 启动封面页（与 build_srpg_art.py 生成的 loading.jpg 进度槽严格对齐）。</summary>
    public sealed class LoadingView : MonoBehaviour
    {
        const float ArtW = 1080f, ArtH = 1920f;
        const float BarW = 632f, BarH = 20f, BarBottom = 315f;

        RectTransform _root, _stage, _fill;
        Text _status;

        public static LoadingView Show()
        {
            var go = new GameObject("LoadingView");
            var v = go.AddComponent<LoadingView>();
            v.Build();
            return v;
        }

        void Build()
        {
            _root = UiKit.MakeRect(UiKit.ToastRoot, "Loading");
            UiKit.Stretch(_root);
            var bgMask = UiKit.RawBox(_root, Vector2.zero, Vector2.zero, Theme.PanelDark, ArtCache.White, "bg");
            UiKit.Stretch(bgMask.rectTransform);
            bgMask.raycastTarget = true;

            _stage = UiKit.MakeRect(_root, "Stage");
            _stage.sizeDelta = new Vector2(ArtW, ArtH);
            var img = _stage.gameObject.AddComponent<Image>();
            img.sprite = ArtCache.Get("loading");
            img.raycastTarget = false;

            var barSlot = UiKit.MakeRect(_stage, "BarSlot");
            barSlot.anchorMin = barSlot.anchorMax = new Vector2(0.5f, 0f);
            barSlot.sizeDelta = new Vector2(BarW, BarH);
            barSlot.anchoredPosition = new Vector2(0f, BarBottom);

            var fillImg = UiKit.RawBox(barSlot, new Vector2(0f, BarH), Vector2.zero, Theme.Primary, ArtCache.Rounded, "Fill");
            _fill = fillImg.rectTransform;
            _fill.anchorMin = _fill.anchorMax = new Vector2(0f, 0.5f);
            _fill.pivot = new Vector2(0f, 0.5f);
            _fill.anchoredPosition = Vector2.zero;

            _status = UiKit.Label(_stage, "正在整备纹章棋盘...", 26, Theme.Paper, new Vector2(0f, BarBottom + 40f), new Vector2(640f, 36f), TextAnchor.MiddleCenter, true, true);
            _status.rectTransform.anchorMin = _status.rectTransform.anchorMax = new Vector2(0.5f, 0f);

            Fit();
            SetProgress(0.15f);
        }

        void Update() => Fit();

        void Fit()
        {
            if (_root == null || _stage == null) return;
            var sz = _root.rect.size;
            if (sz.x < 1f || sz.y < 1f) return;
            float k = Mathf.Max(sz.x / ArtW, sz.y / ArtH);
            _stage.localScale = new Vector3(k, k, 1f);
        }

        public void SetProgress(float p, string msg = null)
        {
            if (_fill != null)
                _fill.sizeDelta = new Vector2(BarW * Mathf.Clamp01(p), BarH);
            if (!string.IsNullOrEmpty(msg) && _status != null)
                _status.text = msg;
        }

        public void Close()
        {
            if (_root != null) Destroy(_root.gameObject);
            Destroy(gameObject);
        }
    }
}
