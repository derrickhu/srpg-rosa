using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Wujin.Sim;

namespace Wujin
{
    /// <summary>
    /// 《无尽纹章》mvpTheme 2.0 全局锁定色板与程序化高清圆角描边贴图库。
    /// 严格继承美术风格圣经：冷蓝灰外壳 #465470 + 米白纸卡 #FCFCF6 + 近黑墨色描边 #1A1410 + 暖金主按钮 #EEC462。
    /// </summary>
    public static class Theme
    {
        // --- 战场色 ---
        public static readonly Color MeadowBg = Hex("BCE048");
        public static readonly Color GridLine = new Color(0.10f, 0.08f, 0.06f, 0.14f);
        public static readonly Color DeployFill = new Color(0.45f, 0.92f, 0.48f, 0.34f);
        public static readonly Color DeployBorder = new Color(0.16f, 0.62f, 0.22f, 0.85f);
        public static readonly Color ThreatFill = new Color(0.92f, 0.28f, 0.24f, 0.30f);

        // --- UI 外壳与纸张（锁死） ---
        public static readonly Color Panel = Hex("465470");
        public static readonly Color PanelDark = Hex("333F56");
        public static readonly Color Paper = Hex("FCFCF6");
        public static readonly Color PaperWarm = Hex("F4F1E3");
        public static readonly Color Ink = Hex("1A1410");

        // --- 文本层级 ---
        public static readonly Color TextDark = Hex("26221E");
        public static readonly Color TextMuted = Hex("6E6A63");
        public static readonly Color TextOnDark = Hex("FCFCF6");
        public static readonly Color WarnOnDark = Hex("FF9A7A");

        // --- 按钮语义色 ---
        public static readonly Color Primary = Hex("EEC462");
        public static readonly Color Secondary = Hex("54708C");
        public static readonly Color AdTeal = Hex("2F8A7A");
        public static readonly Color Danger = Hex("D2543C");
        public static readonly Color Success = Hex("47A447");

        // --- 货币与战斗语义色（锁死，严禁混用） ---
        public static readonly Color Gold = Hex("EEC446");
        public static readonly Color Soul = Hex("B43CE4");
        public static readonly Color SoulLight = Hex("D8B0FF");
        public static readonly Color Gem = Hex("38BDF8");
        public static readonly Color HpGreen = Hex("4ADE80");
        public static readonly Color HpRed = Hex("E05446");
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

        public static Color RarityColorInt(int r)
        {
            switch (r)
            {
                case 5: return Hex("DC2626");
                case 4: return Hex("F59E0B");
                case 3: return Hex("9333EA");
                case 2: return Hex("2563EB");
                default: return Hex("16A34A");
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
                default: return "普通";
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

    /// <summary>美术贴图与程序化 9 宫格贴纸缓存。</summary>
    public static class ArtCache
    {
        static readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        static Sprite _white, _roundFill, _inkCard, _stickerBtn, _circle, _softShadow;

        public static Sprite White => _white ? _white : (_white = MakeSolid());
        public static Sprite Rounded => _roundFill ? _roundFill : (_roundFill = MakeNineSlice(64, 18, Color.white, Color.clear, 0, Color.clear, 0));
        public static Sprite Circle => _circle ? _circle : (_circle = MakeCircle(64, Color.white));
        public static Sprite SoftShadow => _softShadow ? _softShadow : (_softShadow = MakeOvalShadow(64));

        /// <summary>带 #1A1410 粗黑墨边与圆角的白色内衬卡（可乘任意 Image.color）。</summary>
        public static Sprite InkCard => _inkCard ? _inkCard : (_inkCard = MakeNineSlice(72, 18, Color.white, Theme.Ink, 4, Color.clear, 0));

        /// <summary>带 2px 米白外圈 + 4px 粗墨边 + 圆角的贴纸按钮底图（草地上绝不陷色）。</summary>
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
                    float a = d >= 1f ? 0f : Mathf.Pow(1f - d, 1.4f) * 0.36f;
                    t.SetPixel(x, y, new Color(0.10f, 0.08f, 0.06f, a));
                }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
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
