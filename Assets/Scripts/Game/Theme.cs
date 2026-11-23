using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Wujin.Sim;

namespace Wujin
{
    public enum BtnSkin
    {
        Yellow,
        Green,
        Blue,
        Red,
        Mint,
        Purple,
        Gray,
        TabActive,
        TabIdle
    }

    /// <summary>
    /// 《无尽纹章》商业级暗描边 Q 版奇幻战棋色板与贴图缓存。
    /// 对齐参考画风：暖羊皮纸卡片 #FAF3E3 + 天蓝弹窗头 #5B95D1 + 5层高光糖果立体按钮 + 6阶品质斜切槽位。
    /// </summary>
    public static class Theme
    {
        // --- 战场与营地底色 ---
        public static readonly Color MeadowBg = Hex("557536");
        public static readonly Color CampGrass = Hex("4D6E33");
        public static readonly Color GridLine = new Color(0.12f, 0.09f, 0.06f, 0.14f);
        public static readonly Color DeployFill = new Color(0.24f, 0.82f, 0.48f, 0.22f);
        public static readonly Color DeployBorder = new Color(0.92f, 0.96f, 0.72f, 0.78f);
        public static readonly Color ThreatFill = new Color(0.94f, 0.28f, 0.24f, 0.30f);

        // --- UI 面板与羊皮纸层级 ---
        public static readonly Color Panel = Hex("465470");
        public static readonly Color PanelDark = Hex("252B36");
        public static readonly Color DockCharcoal = Hex("231E1B");
        public static readonly Color StoneTray = Hex("B0A798");
        public static readonly Color FooterBlue = Hex("3363A1");
        public static readonly Color HeaderBlue = Hex("5B95D1");
        public static readonly Color Paper = Hex("FAF3E3");
        public static readonly Color PaperWarm = Hex("EFE7D6");
        public static readonly Color Ink = Hex("1E1814");

        // --- 文本层级 ---
        public static readonly Color TextDark = Hex("3E332A");
        public static readonly Color TextBrown = Hex("57493D");
        public static readonly Color TextMuted = Hex("7C6E60");
        public static readonly Color TextOnDark = Hex("FFFDF8");
        public static readonly Color WarnOnDark = Hex("FF9A7A");

        // --- 按钮与属性语义色 ---
        public static readonly Color Primary = Hex("FFCA24");
        public static readonly Color Secondary = Hex("40B2F5");
        public static readonly Color AdTeal = Hex("2ACFA4");
        public static readonly Color Danger = Hex("F0645B");
        public static readonly Color Success = Hex("3DD456");
        public static readonly Color StatGreen = Hex("34C749");
        public static readonly Color StatCyan = Hex("24A8F0");
        public static readonly Color PowerGold = Hex("FFB836");

        // --- 货币与战斗语义色 ---
        public static readonly Color Gold = Hex("FFD23F");
        public static readonly Color Soul = Hex("B448E8");
        public static readonly Color SoulLight = Hex("E2BEFF");
        public static readonly Color Gem = Hex("48C4FF");
        public static readonly Color HpGreen = Hex("4ADE80");
        public static readonly Color HpRed = Hex("EA5246");
        public static readonly Color ShieldCyan = Hex("67E8F9");

        public static Color ClassAccent(UnitClass c)
        {
            switch (c)
            {
                case UnitClass.Sword: return Hex("2B6CDB");
                case UnitClass.Bow: return Hex("2E8B57");
                case UnitClass.Shield: return Hex("64748B");
                case UnitClass.Cavalry: return Hex("F59E0B");
                case UnitClass.Mage: return Hex("0D9488");
                case UnitClass.Healer: return Hex("D97706");
                case UnitClass.Bard: return Hex("E24B6A");
                case UnitClass.Flyer: return Hex("3D5AF1");
                default: return Secondary;
            }
        }

        public static Color RarityColor(HeroRarity r)
        {
            switch (r)
            {
                case HeroRarity.Legend: return Hex("F59E0B");
                case HeroRarity.Epic: return Hex("9333EA");
                default: return Hex("2563EB");
            }
        }

        public static int HeroRarityTier(HeroRarity r)
            => r == HeroRarity.Legend ? 5 : r == HeroRarity.Epic ? 4 : 3;

        public static Color RarityColorInt(int r)
        {
            switch (r)
            {
                case 6:
                case 5: return Hex("E6423A");
                case 4: return Hex("F0A818");
                case 3: return Hex("9333EA");
                case 2: return Hex("2563EB");
                default: return Hex("28A745");
            }
        }

        public static string RarityLabel(HeroRarity r)
            => r == HeroRarity.Legend ? "传说" : r == HeroRarity.Epic ? "史诗" : "稀有";

        public static string GearRarityLabel(int r)
        {
            switch (r)
            {
                case 5: return "神话";
                case 4: return "传说";
                case 3: return "史诗";
                case 2: return "精良";
                default: return "优秀";
            }
        }

        public static Color Shade(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
        public static Color WithA(this Color c, float a) => new Color(c.r, c.g, c.b, a);

        public static Color Hex(string hex)
        {
            if (string.IsNullOrEmpty(hex)) return Color.white;
            if (hex[0] == '#') hex = hex.Substring(1);
            if (hex.Length < 6) return Color.white;
            byte r = byte.Parse(hex.Substring(0, 2), NumberStyles.HexNumber);
            byte g = byte.Parse(hex.Substring(2, 2), NumberStyles.HexNumber);
            byte b = byte.Parse(hex.Substring(4, 2), NumberStyles.HexNumber);
            byte a = hex.Length >= 8 ? byte.Parse(hex.Substring(6, 2), NumberStyles.HexNumber) : (byte)255;
            return new Color32(r, g, b, a);
        }
    }

    /// <summary>美术贴图与 9 宫格商业皮肤缓存。</summary>
    public static class ArtCache
    {
        static readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, Sprite> _sliced = new Dictionary<string, Sprite>();
        static Sprite _white, _roundFill, _inkCard, _stickerBtn, _circle, _softShadow;
        static Sprite _topGrad, _botGrad, _radialGlow, _ring, _vignette;

        public static Sprite White => _white ? _white : (_white = MakeSolid());
        public static Sprite Rounded => _roundFill ? _roundFill : (_roundFill = MakeNineSlice(64, 18, Color.white, Color.clear, 0, Color.clear, 0));
        public static Sprite Circle => _circle ? _circle : (_circle = MakeCircle(64, Color.white));
        public static Sprite SoftShadow => _softShadow ? _softShadow : (_softShadow = MakeOvalShadow(80));
        public static Sprite TopGradient => _topGrad ? _topGrad : (_topGrad = MakeVerticalGradient(64, topOpaque: true));
        public static Sprite BottomGradient => _botGrad ? _botGrad : (_botGrad = MakeVerticalGradient(64, topOpaque: false));
        public static Sprite RadialGlow => _radialGlow ? _radialGlow : (_radialGlow = MakeRadialGlow(96));
        public static Sprite Ring => _ring ? _ring : (_ring = MakeRing(80, 0.72f, 0.96f));
        public static Sprite Vignette => _vignette ? _vignette : (_vignette = MakeEdgeVignette(128));
        public static Sprite InkCard => _inkCard ? _inkCard : (_inkCard = MakeNineSlice(72, 18, Color.white, Theme.Ink, 4, Color.clear, 0));
        public static Sprite StickerBox => _stickerBtn ? _stickerBtn : (_stickerBtn = MakeNineSlice(80, 20, Color.white, Theme.Ink, 4, Theme.Paper, 3));

        public static Sprite Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (_sprites.TryGetValue(key, out var sp) && sp != null) return sp;
            sp = Resources.Load<Sprite>("Art/" + key);
            if (sp == null)
            {
                var tex = Resources.Load<Texture2D>("Art/" + key);
                if (tex != null)
                    sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), Mathf.Max(tex.width, tex.height));
            }
            _sprites[key] = sp;
            return sp;
        }

        public static Sprite GetSliced(string key)
        {
            if (string.IsNullOrEmpty(key)) return Rounded;
            if (_sliced.TryGetValue(key, out var sp) && sp != null) return sp;

            Vector4 border = DefaultBorderFor(key);
            var raw = Resources.Load<Sprite>("Art/" + key);
            if (raw != null)
            {
                if (raw.border != Vector4.zero && Mathf.Abs(raw.pixelsPerUnit - 100f) < 1f)
                {
                    sp = raw;
                }
                else
                {
                    var tex = raw.texture;
                    sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
                }
            }
            else
            {
                var tex = Resources.Load<Texture2D>("Art/" + key);
                if (tex != null)
                    sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            }

            if (sp == null) sp = Rounded;
            _sliced[key] = sp;
            return sp;
        }

        public static string SlotKeyForGearRarity(int gearRarity1To5)
        {
            switch (Mathf.Clamp(gearRarity1To5, 0, 5))
            {
                case 0: return "ui_slot_r1";
                case 1: return "ui_slot_r2";
                case 2: return "ui_slot_r3";
                case 3: return "ui_slot_r4";
                case 4: return "ui_slot_r5";
                default: return "ui_slot_r6";
            }
        }

        public static string SlotKeyForHeroRarity(HeroRarity r)
            => r == HeroRarity.Legend ? "ui_slot_r5" : r == HeroRarity.Epic ? "ui_slot_r4" : "ui_slot_r3";

        public static string HeroCardKeyForRarity(HeroRarity r)
            => r == HeroRarity.Legend ? "ui_herocard_legend" : r == HeroRarity.Epic ? "ui_herocard_epic" : "ui_herocard_rare";

        public static string TarotKeyForRarity(int modRarity1To3)
            => modRarity1To3 >= 3 ? "ui_tarot_legend" : modRarity1To3 == 2 ? "ui_tarot_epic" : "ui_tarot_rare";

        public static string BtnSkinKey(BtnSkin skin)
        {
            switch (skin)
            {
                case BtnSkin.Yellow: return "ui_9s_btn_yellow";
                case BtnSkin.Green: return "ui_9s_btn_green";
                case BtnSkin.Blue: return "ui_9s_btn_blue";
                case BtnSkin.Red: return "ui_9s_btn_red";
                case BtnSkin.Mint: return "ui_9s_btn_mint";
                case BtnSkin.Purple: return "ui_9s_btn_purple";
                case BtnSkin.TabActive: return "ui_9s_tab_active";
                case BtnSkin.TabIdle: return "ui_9s_tab_idle";
                default: return "ui_9s_btn_gray";
            }
        }

        static Vector4 DefaultBorderFor(string stem)
        {
            if (stem == "ui_panel_wood") return new Vector4(56, 56, 56, 56);
            if (stem == "ui_9s_parchment") return new Vector4(34, 38, 34, 34);
            if (stem == "ui_9s_modal_shell") return new Vector4(30, 32, 30, 30);
            if (stem == "ui_9s_header_blue") return new Vector4(38, 22, 38, 22);
            if (stem == "ui_9s_subrow") return new Vector4(18, 18, 18, 18);
            if (stem == "ui_9s_task_card") return new Vector4(22, 24, 22, 22);
            if (stem == "ui_9s_sec_gold" || stem == "ui_9s_sec_lavender") return new Vector4(18, 18, 18, 18);
            if (stem == "ui_9s_tray_stone") return new Vector4(36, 36, 36, 36);
            if (stem == "ui_9s_metal_bar") return new Vector4(26, 10, 26, 10);
            if (stem == "ui_9s_dark_pill") return new Vector4(28, 16, 28, 16);
            if (stem == "ui_9s_guide_blue") return new Vector4(28, 24, 28, 24);
            if (stem == "ui_9s_merch_card") return new Vector4(28, 66, 28, 28);
            if (stem == "ui_9s_board_frame") return new Vector4(44, 44, 44, 44);
            if (stem.StartsWith("ui_tile_")) return new Vector4(16, 16, 16, 16);
            if (stem.StartsWith("ui_9s_tab_")) return new Vector4(26, 18, 26, 18);
            if (stem.StartsWith("ui_9s_btn_")) return new Vector4(36, 18, 24, 20);
            return new Vector4(20, 20, 20, 20);
        }

        static Sprite MakeSolid()
        {
            var t = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[16];
            for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite MakeNineSlice(int size, float radius, Color fill, Color inkColor, float inkW, Color haloColor, float haloW)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float half = size * 0.5f;
            float outerR = radius;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - half) - (half - outerR - 1f));
                    float dy = Mathf.Max(0f, Mathf.Abs(y + 0.5f - half) - (half - outerR - 1f));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) - outerR;

                    Color col = Color.clear;
                    if (dist <= 0.5f)
                    {
                        float dIn = -dist;
                        if (haloW > 0f && dIn < haloW)
                            col = haloColor;
                        else if (inkW > 0f && dIn < haloW + inkW)
                            col = inkColor;
                        else
                            col = fill;
                        col.a *= Mathf.Clamp01(0.5f - dist);
                    }
                    t.SetPixel(x, y, col);
                }
            }
            t.Apply();
            float b = Mathf.Ceil(outerR + haloW + inkW + 2f);
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        static Sprite MakeCircle(int size, Color col)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float r = size * 0.5f - 1f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size * 0.5f, size * 0.5f));
                    float a = Mathf.Clamp01(r - d + 0.5f);
                    t.SetPixel(x, y, new Color(col.r, col.g, col.b, a));
                }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        static Sprite MakeOvalShadow(int size)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - size * 0.5f) / (size * 0.45f);
                    float ny = (y + 0.5f - size * 0.5f) / (size * 0.24f);
                    float d = nx * nx + ny * ny;
                    float a = d >= 1f ? 0f : Mathf.Pow(1f - d, 1.35f) * 0.52f;
                    t.SetPixel(x, y, new Color(0.05f, 0.04f, 0.03f, a));
                }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        static Sprite MakeVerticalGradient(int h, bool topOpaque)
        {
            var t = new Texture2D(4, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < h; y++)
            {
                float u = y / (float)(h - 1);
                float a = topOpaque ? Mathf.Pow(u, 1.55f) : Mathf.Pow(1f - u, 1.55f);
                var col = new Color(1f, 1f, 1f, a);
                for (int x = 0; x < 4; x++) t.SetPixel(x, y, col);
            }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, 4, h), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite MakeRadialGlow(int size)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / half;
                    float a = d >= 1f ? 0f : Mathf.Pow(1f - d, 1.85f);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        static Sprite MakeRing(int size, float innerRatio, float outerRatio)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - half) / half;
                    float ny = (y + 0.5f - half) / (half * 0.48f);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = 0f;
                    if (r >= innerRatio - 0.06f && r <= outerRatio + 0.06f)
                    {
                        float inEdge = Mathf.Clamp01((r - (innerRatio - 0.06f)) / 0.06f);
                        float outEdge = Mathf.Clamp01(((outerRatio + 0.06f) - r) / 0.06f);
                        a = inEdge * outEdge;
                    }
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        static Sprite MakeEdgeVignette(int size)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f - half) / (half * 0.92f);
                    float ny = (y + 0.5f - half) / (half * 0.92f);
                    float d = Mathf.Sqrt(nx * nx * 1.15f + ny * ny * 0.95f);
                    float a = Mathf.Clamp01((d - 0.52f) / 0.62f);
                    a = a * a * 0.88f;
                    t.SetPixel(x, y, new Color(0.05f, 0.08f, 0.05f, a));
                }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }

    public static class Fonts
    {
        static Font _heavy, _bold, _brush, _number;
        public static Font Heavy => _heavy ? _heavy : (_heavy = Load("Fonts/Heavy"));
        public static Font Bold => _bold ? _bold : (_bold = Load("Fonts/Bold"));
        public static Font Display => _brush ? _brush : (_brush = Load("Fonts/Brush"));
        public static Font Number => _number ? _number : (_number = Load("Fonts/Number"));

        static Font Load(string path)
        {
            var f = Resources.Load<Font>(path);
            return f != null ? f : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
    }

    public static class SrpgAudio
    {
        static AudioSource _bgm, _sfx;
        static readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        static string _curBgm = "";

        public static void Init(GameObject host)
        {
            _bgm = host.AddComponent<AudioSource>();
            _bgm.loop = true;
            _bgm.volume = 0.38f;
            _sfx = host.AddComponent<AudioSource>();
            _sfx.volume = 0.72f;
        }

        public static void RefreshSettings()
        {
            if (_bgm != null) _bgm.mute = Profile.S != null && Profile.S.Music == 0;
            if (_sfx != null) _sfx.mute = Profile.S != null && Profile.S.Sound == 0;
        }

        public static void PlayBgm(string name)
        {
            if (_bgm == null || string.IsNullOrEmpty(name) || _curBgm == name) return;
            RefreshSettings();
            var clip = LoadClip("Audio/bgm/" + name);
            if (clip == null) return;
            _curBgm = name;
            _bgm.clip = clip;
            _bgm.Play();
        }

        public static void Play(string sfxName, float vol = 0.85f)
        {
            if (_sfx == null || string.IsNullOrEmpty(sfxName)) return;
            RefreshSettings();
            if (_sfx.mute) return;
            var clip = LoadClip("Audio/sfx/" + sfxName);
            if (clip != null) _sfx.PlayOneShot(clip, vol);
        }

        static AudioClip LoadClip(string path)
        {
            if (_clips.TryGetValue(path, out var c)) return c;
            c = Resources.Load<AudioClip>(path);
            _clips[path] = c;
            return c;
        }
    }
}
