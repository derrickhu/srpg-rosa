using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Wujin.Sim;

namespace Wujin
{
    /// <summary>
    /// 2D 战棋高辨识度灵动棋子组件：
    /// 新增脚底阵营光环（我方翠蓝/满能金环 · 敌方绯红威胁环），彻底区分友军、敌军与地形障碍；
    /// 布阵阶段自动隐藏头顶琐碎数字防重叠，交锋阶段展示加粗高对比血盾能量条与大号飘字。
    /// </summary>
    public sealed class SrpgPuppet : MonoBehaviour
    {
        public string Uid { get; private set; }
        public Faction Faction { get; private set; }
        public Cell GridPos { get; set; }

        RectTransform _rt;
        RectTransform _shadowRt;
        Image _ringImg;
        RectTransform _bodyRt;
        Image _bodyImg;
        RectTransform _hpFill, _shieldFill, _energyFill;
        RectTransform _focusMark;
        Text _hpTxt;

        float _phaseOffset;
        float _facingSign = 1f;
        float _flashTimer;
        bool _animating;
        bool _showHpNumber = true;

        public RectTransform Rect => _rt;

        public static SrpgPuppet Create(Transform boardLayer, BoardUnit u, Vector2 anchoredPos, float cellSize, bool showHpNumber, System.Action onTap)
        {
            var rt = UiKit.MakeRect(boardLayer, "Unit_" + u.Uid);
            rt.sizeDelta = new Vector2(cellSize, cellSize);
            rt.anchoredPosition = anchoredPos;

            var p = rt.gameObject.AddComponent<SrpgPuppet>();
            p._rt = rt;
            p.Uid = u.Uid;
            p.Faction = u.Faction;
            p.GridPos = u.Pos;
            p._showHpNumber = showHpNumber;
            p._phaseOffset = Random.Range(0f, 6.28f);
            p.BuildVisual(u, cellSize, onTap);
            return p;
        }

        void BuildVisual(BoardUnit u, float cellSize, System.Action onTap)
        {
            float scaleMul = u.IsBoss ? 1.30f : u.IsElite ? 1.14f : 1.04f;
            float spriteSz = cellSize * 1.02f * scaleMul;

            // 1. 地面阵营光环 + 椭圆软阴影（一眼区分我方蓝金环 / 敌方绯红环 / 地形）
            Color baseRingCol = u.Faction == Faction.Player
                ? new Color(0.24f, 0.86f, 1f, 0.62f)
                : new Color(0.98f, 0.28f, 0.26f, 0.58f);
            _ringImg = UiKit.RawBox(_rt, new Vector2(cellSize * 0.78f, cellSize * 0.34f), new Vector2(0f, -cellSize * 0.30f), baseRingCol, ArtCache.Ring, "FactionRing");

            var shImg = UiKit.RawBox(_rt, new Vector2(cellSize * 0.70f * scaleMul, cellSize * 0.30f * scaleMul), new Vector2(0f, -cellSize * 0.30f), Color.white, ArtCache.SoftShadow, "Shadow");
            _shadowRt = shImg.rectTransform;

            // 2. 角色精修 2D 立绘
            _bodyRt = UiKit.MakeRect(_rt, "Body");
            _bodyRt.pivot = new Vector2(0.5f, 0.06f);
            _bodyRt.sizeDelta = new Vector2(spriteSz, spriteSz);
            _bodyRt.anchoredPosition = new Vector2(0f, -cellSize * 0.33f);

            _bodyImg = _bodyRt.gameObject.AddComponent<Image>();
            _bodyImg.sprite = ArtCache.Get(u.Art) ?? ArtCache.Circle;
            _bodyImg.preserveAspect = true;
            _bodyImg.raycastTarget = false;

            // 3. 头顶加粗高对比血盾能量条
            float barW = cellSize * (u.IsBoss ? 0.94f : 0.82f);
            float barY = cellSize * (u.IsBoss ? 0.58f : 0.46f);
            float barH = u.Faction == Faction.Player ? 17f : 13f;
            var barBg = UiKit.RawBox(_rt, new Vector2(barW + 4f, barH), new Vector2(0f, barY), Theme.Ink, ArtCache.Rounded, "HpBg");

            Color hpCol = u.Faction == Faction.Player ? Theme.HpGreen : Theme.HpRed;
            float hpStripH = u.Faction == Faction.Player ? 8f : 9f;
            float hpOffY = u.Faction == Faction.Player ? 2.5f : 0f;
            var hpImg = UiKit.RawBox(barBg.transform, new Vector2(barW, hpStripH), new Vector2(0f, hpOffY), hpCol, ArtCache.White, "HpFill");
            _hpFill = hpImg.rectTransform;
            _hpFill.anchorMin = _hpFill.anchorMax = new Vector2(0f, 0.5f);
            _hpFill.pivot = new Vector2(0f, 0.5f);
            _hpFill.anchoredPosition = new Vector2(2f, hpOffY);

            var shBar = UiKit.RawBox(barBg.transform, new Vector2(0f, hpStripH), Vector2.zero, Theme.ShieldCyan, ArtCache.White, "ShieldFill");
            _shieldFill = shBar.rectTransform;
            _shieldFill.anchorMin = _shieldFill.anchorMax = new Vector2(0f, 0.5f);
            _shieldFill.pivot = new Vector2(0f, 0.5f);
            _shieldFill.anchoredPosition = new Vector2(2f, hpOffY);

            if (u.Faction == Faction.Player)
            {
                var enImg = UiKit.RawBox(barBg.transform, new Vector2(barW, 4f), Vector2.zero, Theme.Gold, ArtCache.White, "EnFill");
                _energyFill = enImg.rectTransform;
                _energyFill.anchorMin = _energyFill.anchorMax = new Vector2(0f, 0.5f);
                _energyFill.pivot = new Vector2(0f, 0.5f);
                _energyFill.anchoredPosition = new Vector2(2f, -4f);
            }

            // 职业色圆点徽记
            var pip = UiKit.RawBox(barBg.transform, new Vector2(16f, 16f), new Vector2(-barW * 0.5f - 5f, 0f), Theme.Ink, ArtCache.Circle, "ClassPip");
            UiKit.RawBox(pip.transform, new Vector2(11f, 11f), Vector2.zero, Theme.ClassAccent(u.Class), ArtCache.Circle, "Dot");

            _hpTxt = UiKit.Label(barBg.transform, u.Hp.ToString(), 16, Theme.Paper, new Vector2(0f, 15f), new Vector2(110f, 22f), TextAnchor.MiddleCenter, true, true);
            _hpTxt.gameObject.SetActive(_showHpNumber);

            // 4. 集火锁定红准星
            var focusImg = UiKit.RawBox(_rt, new Vector2(cellSize * 0.90f, cellSize * 0.44f), new Vector2(0f, -cellSize * 0.26f), Theme.Danger, ArtCache.Ring, "Focus");
            _focusMark = focusImg.rectTransform;
            var fPill = UiKit.SlicedBox(_focusMark, "ui_9s_btn_red", new Vector2(68f, 26f), new Vector2(0f, cellSize * 0.58f), Color.white, "FocusTag");
            UiKit.Label(fPill.transform, "集火", 16, Color.white, Vector2.zero, new Vector2(62f, 22f), TextAnchor.MiddleCenter, true, true);
            _focusMark.gameObject.SetActive(false);

            UiKit.TapArea(_rt, onTap, "ui_click");
            SyncBars(u.Hp, u.MaxHp, u.Shield, u.Energy, false);
        }

        public void SetShowHpNumber(bool show)
        {
            _showHpNumber = show;
            if (_hpTxt != null) _hpTxt.gameObject.SetActive(show);
        }

        public void SyncBars(int hp, int maxHp, int shield, int energy, bool isFocused)
        {
            float barW = ((RectTransform)_hpFill.parent).sizeDelta.x - 4f;
            float hpStripH = Faction == Faction.Player ? 8f : 9f;
            float hpR = Mathf.Clamp01(hp / (float)Mathf.Max(1, maxHp));
            _hpFill.sizeDelta = new Vector2(barW * hpR, hpStripH);

            float shR = Mathf.Clamp01(shield / (float)Mathf.Max(1, maxHp));
            _shieldFill.sizeDelta = new Vector2(barW * shR, hpStripH);

            if (_energyFill != null)
                _energyFill.sizeDelta = new Vector2(barW * Mathf.Clamp01(energy / 100f), 4f);

            if (_ringImg != null && Faction == Faction.Player)
            {
                _ringImg.color = energy >= 100
                    ? new Color(1f, 0.84f, 0.22f, 0.82f)
                    : new Color(0.24f, 0.86f, 1f, 0.62f);
            }

            if (_hpTxt != null)
            {
                _hpTxt.gameObject.SetActive(_showHpNumber);
                _hpTxt.text = shield > 0 ? $"{Mathf.Max(0, hp)}+{shield}" : Mathf.Max(0, hp).ToString();
            }
            if (_focusMark != null)
                _focusMark.gameObject.SetActive(isFocused);
        }

        void Update()
        {
            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                _bodyImg.color = _flashTimer > 0f ? new Color(1f, 0.45f, 0.45f, 1f) : Color.white;
            }

            if (!_animating && _bodyRt != null)
            {
                float s = Mathf.Sin(Time.time * 2.8f + _phaseOffset) * 0.032f;
                _bodyRt.localScale = new Vector3(_facingSign * (1f - s * 0.5f), 1f + s, 1f);
            }

            if (_focusMark != null && _focusMark.gameObject.activeSelf)
            {
                float p = 1f + Mathf.Sin(Time.time * 7f) * 0.07f;
                _focusMark.localScale = new Vector3(p, p, 1f);
            }
        }

        public void TriggerHitFlash()
        {
            _flashTimer = 0.14f;
            if (_bodyImg != null) _bodyImg.color = new Color(1f, 0.35f, 0.35f, 1f);
        }

        public IEnumerator HopTo(Vector2 targetAnchoredPos, float duration)
        {
            _animating = true;
            Vector2 start = _rt.anchoredPosition;
            float dx = targetAnchoredPos.x - start.x;
            if (Mathf.Abs(dx) > 4f) _facingSign = dx >= 0f ? 1f : -1f;

            SrpgVfx.SpawnDust(_rt.parent, start + new Vector2(0f, -20f));
            float t = 0f;
            float arcH = 22f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / Mathf.Max(0.01f, duration));
                Vector2 pos = Vector2.Lerp(start, targetAnchoredPos, u);
                float lift = 4f * u * (1f - u) * arcH;
                _rt.anchoredPosition = pos;
                _bodyRt.anchoredPosition = new Vector2(0f, -_rt.sizeDelta.y * 0.33f + lift);

                float stretch = u < 0.25f ? 1.12f : u > 0.8f ? 0.90f : 1.04f;
                _bodyRt.localScale = new Vector3(_facingSign * (2f - stretch), stretch, 1f);
                float shScale = 1f - 0.25f * (4f * u * (1f - u));
                _shadowRt.localScale = new Vector3(shScale, shScale, 1f);
                yield return null;
            }

            _rt.anchoredPosition = targetAnchoredPos;
            _bodyRt.anchoredPosition = new Vector2(0f, -_rt.sizeDelta.y * 0.33f);
            _shadowRt.localScale = Vector3.one;
            _bodyRt.localScale = new Vector3(_facingSign, 1f, 1f);
            _animating = false;
        }

        public IEnumerator LungeAttack(Vector2 targetPos, float speedMul, System.Action onImpact)
        {
            _animating = true;
            Vector2 origin = _rt.anchoredPosition;
            Vector2 dir = (targetPos - origin);
            if (Mathf.Abs(dir.x) > 4f) _facingSign = dir.x >= 0f ? 1f : -1f;
            Vector2 norm = dir.sqrMagnitude > 1f ? dir.normalized : Vector2.up;

            Vector2 back = origin - norm * 14f;
            float dur1 = 0.07f / speedMul;
            for (float t = 0; t < dur1; t += Time.deltaTime)
            {
                _rt.anchoredPosition = Vector2.Lerp(origin, back, t / dur1);
                _bodyRt.localScale = new Vector3(_facingSign * 1.08f, 0.92f, 1f);
                yield return null;
            }

            Vector2 thrust = origin + norm * Mathf.Min(48f, dir.magnitude * 0.55f);
            float dur2 = 0.08f / speedMul;
            for (float t = 0; t < dur2; t += Time.deltaTime)
            {
                _rt.anchoredPosition = Vector2.Lerp(back, thrust, t / dur2);
                _bodyRt.localScale = new Vector3(_facingSign * 0.92f, 1.12f, 1f);
                yield return null;
            }

            onImpact?.Invoke();
            yield return new WaitForSeconds(0.042f / speedMul);

            float dur3 = 0.10f / speedMul;
            for (float t = 0; t < dur3; t += Time.deltaTime)
            {
                _rt.anchoredPosition = Vector2.Lerp(thrust, origin, t / dur3);
                yield return null;
            }

            _rt.anchoredPosition = origin;
            _bodyRt.localScale = new Vector3(_facingSign, 1f, 1f);
            _animating = false;
        }

        public IEnumerator SlideTo(Vector2 dst, float dur)
        {
            Vector2 start = _rt.anchoredPosition;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                _rt.anchoredPosition = Vector2.Lerp(start, dst, t / Mathf.Max(0.01f, dur));
                yield return null;
            }
            _rt.anchoredPosition = dst;
        }
    }

    /// <summary>2D 扁平卡通战斗特效与大号飘字池。</summary>
    public static class SrpgVfx
    {
        public static void SpawnDust(Transform parent, Vector2 pos)
        {
            for (int i = -1; i <= 1; i += 2)
            {
                var d = UiKit.RawBox(parent, new Vector2(18f, 18f), pos + new Vector2(i * 10f, 0f), Theme.Paper.WithA(0.84f), ArtCache.Circle, "Dust");
                d.gameObject.AddComponent<SimpleBurstFx>().Setup(new Vector2(i * 22f, 12f), 0.24f, 1.4f);
            }
        }

        public static void SpawnHitImpact(Transform parent, Vector2 pos, ElementKind elem, bool big = false)
        {
            Color col = elem == ElementKind.Fire ? Theme.Hex("F97316")
                : elem == ElementKind.Frost ? Theme.Hex("38BDF8")
                : elem == ElementKind.Venom ? Theme.Hex("A855F7")
                : elem == ElementKind.Holy ? Theme.Hex("FACC15")
                : Theme.Paper;

            float sz = big ? 120f : 78f;
            var ring = UiKit.RawBox(parent, new Vector2(sz, sz), pos, col.WithA(0.88f), ArtCache.Circle, "Impact");
            ring.gameObject.AddComponent<SimpleBurstFx>().Setup(Vector2.zero, 0.25f, 1.65f);

            var core = UiKit.RawBox(parent, new Vector2(sz * 0.55f, sz * 0.55f), pos, Theme.Paper, ArtCache.Circle, "Core");
            core.gameObject.AddComponent<SimpleBurstFx>().Setup(Vector2.zero, 0.18f, 1.3f);
        }

        public static void SpawnFloatNumber(Transform parent, Vector2 pos, string text, Color col, int fontSize = 28)
        {
            var rt = UiKit.MakeRect(parent, "FloatNum");
            rt.anchoredPosition = pos + new Vector2(Random.Range(-10f, 10f), 28f);
            rt.sizeDelta = new Vector2(240f, 48f);
            var lbl = UiKit.Label(rt, text, fontSize, col, Vector2.zero, new Vector2(240f, 48f), TextAnchor.MiddleCenter, true, true);
            lbl.rectTransform.localScale = Vector3.one * 1.14f;
            rt.gameObject.AddComponent<SimpleBurstFx>().Setup(new Vector2(0f, 58f), 0.68f, 1.0f);
        }

        public static void ShowUltimateBanner(Transform parent, string heroArt, string heroName, string ultName, Color classCol)
        {
            var holder = UiKit.MakeRect(parent, "UltCutIn");
            UiKit.Stretch(holder);
            var dim = UiKit.RawBox(holder, Vector2.zero, Vector2.zero, new Color(0.05f, 0.07f, 0.12f, 0.60f), ArtCache.White, "Dim");
            UiKit.Stretch(dim.rectTransform);

            var band = UiKit.InkCard(holder, new Vector2(702f, 152f), new Vector2(0f, 120f), classCol, "Band");
            UiKit.Icon(band, heroArt, new Vector2(162f, 162f), new Vector2(-216f, 12f));
            UiKit.Label(band, heroName + " · 本命觉醒", 25, Theme.Primary, new Vector2(48f, 32f), new Vector2(430f, 36f), TextAnchor.MiddleLeft, true, true);
            UiKit.Label(band, "「" + ultName + "」", 40, Theme.Paper, new Vector2(40f, -18f), new Vector2(450f, 56f), TextAnchor.MiddleLeft, true, true);

            holder.gameObject.AddComponent<SimpleBurstFx>().Setup(Vector2.zero, 0.72f, 1.02f);
        }
    }

    public sealed class SimpleBurstFx : MonoBehaviour
    {
        Vector2 _vel;
        float _dur = 0.3f;
        float _endScale = 1.2f;
        float _t;
        RectTransform _rt;
        CanvasGroup _cg;

        public void Setup(Vector2 vel, float dur, float endScale)
        {
            _vel = vel;
            _dur = Mathf.Max(0.05f, dur);
            _endScale = endScale;
            _rt = (RectTransform)transform;
            _cg = gameObject.AddComponent<CanvasGroup>();
            _cg.blocksRaycasts = false;
        }

        void Update()
        {
            _t += Time.deltaTime;
            float u = Mathf.Clamp01(_t / _dur);
            if (_rt != null)
            {
                _rt.anchoredPosition += _vel * Time.deltaTime;
                float s = Mathf.Lerp(1f, _endScale, u);
                _rt.localScale = new Vector3(s, s, 1f);
            }
            if (_cg != null && u > 0.45f)
                _cg.alpha = 1f - (u - 0.45f) / 0.55f;
            if (_t >= _dur) Destroy(gameObject);
        }
    }
}
