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
    /// 《无尽纹章》扁平清爽 2D 矢量色板与四层全局色彩体系：
    /// 第 1 层（远景自然场景）：柔和低对比草木石地底色，绝不喧宾夺主；
    /// 第 2 层（冷调结构分隔）：灰钢蓝分隔带 #6783A4 + 清爽天蓝弹窗头 #5EA2E5 + 深炭底栏 #2B2725；
    /// 第 3 层（前景扁平卡片）：暖米白主卡 #FAF7F0 + 暖沙底盘 #EAE2D2 + 无框浅沙属性条 #EFE9DC；
    /// 第 4 层（视觉焦点与文字）：明黄主操作按钮 #FFCC22 + 浅卡无描边深棕字 #3A312A。
    /// </summary>
    public static class Theme
    {
        // --- 第 1 层：自然场景与轻量战斗提示色 ---
        public static readonly Color MeadowBg = Hex("6D9644");
        public static readonly Color CampGrass = Hex("5E823C");
        public static readonly Color SceneCalmTint = new Color(0.93f, 0.95f, 0.90f, 1f);
        public static readonly Color GridLine = new Color(1f, 1f, 1f, 0f);
        public static readonly Color DeployFill = new Color(0.94f, 1.00f, 0.92f, 0.14f);
        public static readonly Color DeployBorder = new Color(0.96f, 1.00f, 0.88f, 0.58f);
        public static readonly Color ThreatFill = new Color(0.96f, 0.34f, 0.30f, 0.28f);

        // --- 第 2 层：冷调结构分隔与深炭导航 ---
        public static readonly Color Panel = Hex("6783A4");
        public static readonly Color PanelDark = Hex("2E3440");
        public static readonly Color DockCharcoal = Hex("2B2725");
        public static readonly Color SlateBar = Hex("6783A4");
        public static readonly Color StoneTray = Hex("EAE2D2");
        public static readonly Color SheetSand = Hex("EAE2D2");
        public static readonly Color FooterBlue = Hex("5279A8");
        public static readonly Color HeaderBlue = Hex("5EA2E5");

        // --- 第 3 层：扁平暖米白卡片与柔和内块 ---
        public static readonly Color Paper = Hex("FAF7F0");
        public static readonly Color PaperBright = Hex("FDFBF6");
        public static readonly Color PaperWarm = Hex("F2ECE0");
        public static readonly Color PaperSub = Hex("EFE9DC");
        public static readonly Color SoftBorder = Hex("CFC5B2");
        public static readonly Color Ink = Hex("252220");
        public static readonly Color PastelLemon = Hex("F3EBB4");
        public static readonly Color PastelLilac = Hex("DBC7FA");
        public static readonly Color DarkPill = new Color(0.14f, 0.16f, 0.17f, 0.72f);

        // --- 第 4 层：文本层级与高辨识焦点按钮色 ---
        public static readonly Color TextDark = Hex("382F28");
        public static readonly Color TextBrown = Hex("63564A");
        public static readonly Color TextMuted = Hex("8A7D70");
        public static readonly Color TextOnDark = Hex("FFFDF9");
        public static readonly Color WarnOnDark = Hex("FF9E80");

        public static readonly Color Primary = Hex("FFCC22");
        public static readonly Color Secondary = Hex("46A6F5");
        public static readonly Color AdTeal = Hex("2BCDB0");
        public static readonly Color Danger = Hex("F26A63");
        public static readonly Color Success = Hex("38CC6B");
        public static readonly Color StatGreen = Hex("2BB84C");
        public static readonly Color StatCyan = Hex("229CE8");
        public static readonly Color PowerGold = Hex("FFC436");

        // --- 货币与战斗血条语义色 ---
        public static readonly Color Gold = Hex("FFD23F");
        public static readonly Color Soul = Hex("A855F7");
        public static readonly Color SoulLight = Hex("E9D5FF");
        public static readonly Color Gem = Hex("48C4FF");
        public static readonly Color HpGreen = Hex("4ADE80");
        public static readonly Color HpRed = Hex("F0564A");
        public static readonly Color ShieldCyan = Hex("67E8F9");

        public static Color ClassAccent(UnitClass c)
        {
            switch (c)
            {
                case UnitClass.Sword: return Hex("3B82F6");
                case UnitClass.Bow: return Hex("34B368");
                case UnitClass.Shield: return Hex("64748B");
                case UnitClass.Cavalry: return Hex("F59E0B");
                case UnitClass.Mage: return Hex("14B8A6");
                case UnitClass.Healer: return Hex("EAB308");
                case UnitClass.Bard: return Hex("EC4899");
                case UnitClass.Flyer: return Hex("6366F1");
                default: return Secondary;
            }
        }

        public static Color RarityColor(HeroRarity r)
        {
            switch (r)
            {
                case HeroRarity.Legend: return Hex("F2B82E");
                case HeroRarity.Epic: return Hex("9E63EB");
                default: return Hex("4B9EEB");
            }
        }

        public static Color RaritySoftBg(HeroRarity r)
        {
            switch (r)
            {
                case HeroRarity.Legend: return Hex("FBF1D4");
                case HeroRarity.Epic: return Hex("F1E8FC");
                default: return Hex("E6F1FC");
            }
        }

        public static int HeroRarityTier(HeroRarity r)
            => r == HeroRarity.Legend ? 5 : r == HeroRarity.Epic ? 4 : 3;

        public static Color RarityColorInt(int r)
        {
            switch (r)
            {
                case 6:
                case 5: return Hex("E8554E");
                case 4: return Hex("E59A18");
                case 3: return Hex("8E4AE6");
                case 2: return Hex("3282E6");
                default: return Hex("30A852");
            }
        }

        public static Color SlotFillForTier(int tier1To6)
        {
            switch (Mathf.Clamp(tier1To6, 1, 6))
            {
                case 1: return Hex("9EA9B5");
                case 2: return Hex("64C773");
                case 3: return Hex("58ACF0");
                case 4: return Hex("A66EEB");
                case 5: return Hex("F2BC38");
                default: return Hex("EE655D");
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

    /// <summary>
    /// 扁平清爽 2D 矢量九宫格皮肤与美术贴图缓存。
    /// 彻底摒弃厚重 3D 浮雕/木框/金属管，统一使用 2px 细墨线 + 纯平柔和色块 + 极简 3px 底边厚度。
    /// </summary>
    public static class ArtCache
    {
        static readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, Sprite> _sliced = new Dictionary<string, Sprite>();
        static readonly Dictionary<int, Sprite> _flatSlots = new Dictionary<int, Sprite>();
        static readonly Dictionary<BtnSkin, Sprite> _flatBtns = new Dictionary<BtnSkin, Sprite>();
        static readonly Dictionary<string, Sprite> _topCaps = new Dictionary<string, Sprite>();

        static Sprite _white, _roundFill, _inkCard, _stickerBtn, _circle, _softShadow;
        static Sprite _topGrad, _botGrad, _radialGlow, _ring, _vignette;
        static Sprite _deployZoneCell;

        public static Sprite White => _white ? _white : (_white = MakeSolid());
        public static Sprite Rounded => _roundFill ? _roundFill : (_roundFill = MakeFlatBox(96, 18f, Color.white, Color.clear, 0f, Color.clear, 0f, Color.clear, 0f));
        public static Sprite Circle => _circle ? _circle : (_circle = MakeCircle(64, Color.white));
        public static Sprite SoftShadow => _softShadow ? _softShadow : (_softShadow = MakeOvalShadow(80));
        public static Sprite TopGradient => _topGrad ? _topGrad : (_topGrad = MakeVerticalGradient(64, topOpaque: true));
        public static Sprite BottomGradient => _botGrad ? _botGrad : (_botGrad = MakeVerticalGradient(64, topOpaque: false));
        public static Sprite RadialGlow => _radialGlow ? _radialGlow : (_radialGlow = MakeRadialGlow(96));
        public static Sprite Ring => _ring ? _ring : (_ring = MakeRing(80, 0.76f, 0.95f));
        public static Sprite Vignette => _vignette ? _vignette : (_vignette = MakeEdgeVignette(128));
        public static Sprite InkCard => _inkCard ? _inkCard : (_inkCard = GetSliced("ui_9s_parchment"));
        public static Sprite StickerBox => _stickerBtn ? _stickerBtn : (_stickerBtn = GetSliced("ui_9s_task_card"));
        public static Sprite DeployZoneCell => _deployZoneCell ? _deployZoneCell : (_deployZoneCell = MakeFlatBox(96, 14f, Theme.DeployFill, Theme.DeployBorder, 2.0f, Color.clear, 0f, Color.clear, 0f));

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

        public static Sprite GetFlatSlot(int tier1To6)
        {
            int k = Mathf.Clamp(tier1To6, 1, 6);
            if (_flatSlots.TryGetValue(k, out var sp) && sp != null) return sp;
            Color fill = Theme.SlotFillForTier(k);
            Color lip = Theme.Shade(fill, 0.84f);
            sp = MakeFlatBox(112, 16f, fill, Theme.Ink, 2.2f, new Color(1f, 1f, 1f, 0.72f), 1.5f, lip, 3.0f);
            _flatSlots[k] = sp;
            return sp;
        }

        public static Sprite GetFlatBtn(BtnSkin skin)
        {
            if (_flatBtns.TryGetValue(skin, out var sp) && sp != null) return sp;
            switch (skin)
            {
                case BtnSkin.Yellow:
                    sp = MakeFlatBox(112, 16f, Theme.Hex("FFCC22"), Theme.Ink, 2.2f, Theme.Hex("FFFDF8"), 1.8f, Theme.Hex("E3A90E"), 3.5f);
                    break;
                case BtnSkin.Green:
                    sp = MakeFlatBox(112, 16f, Theme.Hex("38CC6B"), Theme.Ink, 2.2f, Theme.Hex("FFFDF8"), 1.8f, Theme.Hex("23A851"), 3.5f);
                    break;
                case BtnSkin.Blue:
                    sp = MakeFlatBox(112, 16f, Theme.Hex("48A8F6"), Theme.Ink, 2.2f, Theme.Hex("FFFDF8"), 1.8f, Theme.Hex("2A86D4"), 3.5f);
                    break;
                case BtnSkin.Red:
                    sp = MakeFlatBox(112, 16f, Theme.Hex("F26A63"), Theme.Ink, 2.2f, Theme.Hex("FFFDF8"), 1.8f, Theme.Hex("CE4942"), 3.5f);
                    break;
                case BtnSkin.Mint:
                    sp = MakeFlatBox(112, 16f, Theme.Hex("2ACDB0"), Theme.Ink, 2.2f, Theme.Hex("FFFDF8"), 1.8f, Theme.Hex("19A68D"), 3.5f);
                    break;
                case BtnSkin.Purple:
                    sp = MakeFlatBox(112, 16f, Theme.Hex("9F68F0"), Theme.Ink, 2.2f, Theme.Hex("FFFDF8"), 1.8f, Theme.Hex("7D46CE"), 3.5f);
                    break;
                case BtnSkin.TabActive:
                    sp = MakeFlatBox(104, 14f, Theme.Hex("F6CF58"), Theme.Ink, 2.0f, Theme.Hex("FFFDF8"), 1.5f, Theme.Hex("DFB234"), 2.8f);
                    break;
                case BtnSkin.TabIdle:
                    sp = MakeFlatBox(104, 14f, Theme.Hex("E4DDD0"), Theme.Hex("BFB5A2"), 1.8f, Color.clear, 0f, Theme.Hex("D2C9B8"), 2.0f);
                    break;
                default:
                    sp = MakeFlatBox(112, 16f, Theme.Hex("B6BDC7"), Theme.Ink, 2.2f, Theme.Hex("F5F7FA"), 1.6f, Theme.Hex("969EA9"), 3.2f);
                    break;
            }
            _flatBtns[skin] = sp;
            return sp;
        }

        public static Sprite GetTopCap(string hexColor, float radius = 16f)
        {
            string key = hexColor + "_" + Mathf.RoundToInt(radius);
            if (_topCaps.TryGetValue(key, out var sp) && sp != null) return sp;
            sp = MakeTopCap(112, radius, Theme.Hex(hexColor));
            _topCaps[key] = sp;
            return sp;
        }

        public static Sprite GetSliced(string key)
        {
            if (string.IsNullOrEmpty(key)) return Rounded;
            if (_sliced.TryGetValue(key, out var sp) && sp != null) return sp;

            // 全量路由到清爽扁平 2D 矢量九宫格皮肤，彻底消除厚重 3D 凹凸框感
            if (key.StartsWith("ui_9s_btn_") || key.StartsWith("ui_9s_tab_"))
            {
                sp = GetFlatBtn(ParseBtnSkin(key));
            }
            else if (key == "ui_panel_wood")
            {
                sp = MakeFlatBox(128, 22f, Theme.Hex("F4EEE2"), Theme.Ink, 2.2f, Theme.Hex("FFFDF9"), 2.0f, Theme.Hex("DFD6C5"), 3.5f);
            }
            else if (key == "ui_9s_parchment")
            {
                sp = MakeFlatBox(120, 18f, Theme.Paper, Theme.SoftBorder, 1.8f, Theme.Hex("FFFDF9"), 1.5f, Theme.Hex("E3DBCB"), 2.5f);
            }
            else if (key == "ui_9s_modal_shell")
            {
                sp = MakeFlatBox(128, 22f, Theme.Paper, Theme.Ink, 2.4f, Theme.Hex("FFFDF9"), 2.0f, Theme.Hex("E2DAC9"), 3.5f);
            }
            else if (key == "ui_9s_header_blue")
            {
                sp = MakeTopCap(120, 20f, Theme.HeaderBlue);
            }
            else if (key == "ui_9s_subrow")
            {
                sp = MakeFlatBox(96, 11f, Theme.PaperSub, Color.clear, 0f, Color.clear, 0f, Color.clear, 0f);
            }
            else if (key == "ui_9s_task_card" || key == "ui_9s_merch_card")
            {
                sp = MakeFlatBox(112, 16f, Theme.PaperBright, Theme.Hex("38332E"), 2.0f, Color.clear, 0f, Theme.Hex("E2DAC9"), 3.0f);
            }
            else if (key == "ui_9s_sec_gold")
            {
                sp = MakeFlatBox(96, 12f, Theme.PastelLemon, Theme.Hex("DFD496"), 1.4f, Color.clear, 0f, Color.clear, 0f);
            }
            else if (key == "ui_9s_sec_lavender")
            {
                sp = MakeFlatBox(96, 12f, Theme.PastelLilac, Theme.Hex("C5AEEF"), 1.4f, Color.clear, 0f, Color.clear, 0f);
            }
            else if (key == "ui_9s_tray_stone")
            {
                sp = MakeFlatTopSheet(112, Theme.SheetSand, Theme.Ink, 2.0f);
            }
            else if (key == "ui_9s_metal_bar")
            {
                sp = MakeFlatBar(96, Theme.SlateBar, Theme.Ink, 2.2f);
            }
            else if (key == "ui_9s_dark_pill")
            {
                sp = MakeFlatBox(96, 13f, Theme.DarkPill, new Color(0.08f, 0.09f, 0.10f, 0.82f), 1.6f, Color.clear, 0f, Color.clear, 0f);
            }
            else if (key == "ui_9s_card_pill")
            {
                sp = MakeFlatBox(96, 10f, Theme.Hex("4A4540"), Color.clear, 0f, Color.clear, 0f, Color.clear, 0f);
            }
            else if (key == "ui_9s_guide_blue")
            {
                sp = MakeFlatBox(112, 16f, Theme.Hex("6D8BC9"), Theme.Hex("B8CCF2"), 2.0f, Color.clear, 0f, Theme.Hex("5572B0"), 3.0f);
            }
            else
            {
                var raw = Resources.Load<Sprite>("Art/" + key);
                if (raw != null)
                {
                    var tex = raw.texture;
                    sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(20, 20, 20, 20));
                }
            }

            if (sp == null) sp = Rounded;
            _sliced[key] = sp;
            return sp;
        }

        static BtnSkin ParseBtnSkin(string key)
        {
            if (key.EndsWith("yellow")) return BtnSkin.Yellow;
            if (key.EndsWith("green")) return BtnSkin.Green;
            if (key.EndsWith("blue")) return BtnSkin.Blue;
            if (key.EndsWith("red")) return BtnSkin.Red;
            if (key.EndsWith("mint")) return BtnSkin.Mint;
            if (key.EndsWith("purple")) return BtnSkin.Purple;
            if (key.EndsWith("active")) return BtnSkin.TabActive;
            if (key.EndsWith("idle")) return BtnSkin.TabIdle;
            return BtnSkin.Gray;
        }

        public static string SlotKeyForGearRarity(int gearRarity1To5)
            => $"ui_slot_r{Mathf.Clamp(gearRarity1To5 + 1, 1, 6)}";

        public static string SlotKeyForHeroRarity(HeroRarity r)
            => r == HeroRarity.Legend ? "ui_slot_r5" : r == HeroRarity.Epic ? "ui_slot_r4" : "ui_slot_r3";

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

        static Sprite MakeSolid()
        {
            var t = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[16];
            for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255);
            t.SetPixels32(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite MakeFlatBox(
            int size, float radius, Color fill,
            Color borderCol, float borderW,
            Color innerRimCol, float innerRimW,
            Color bottomLipCol, float bottomLipH)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float half = size * 0.5f;
            float r = Mathf.Min(radius, half - 2f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - half) - (half - r - 1f));
                    float dy = Mathf.Max(0f, Mathf.Abs(y + 0.5f - half) - (half - r - 1f));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) - r;

                    Color col = Color.clear;
                    if (dist <= 0.6f)
                    {
                        float dIn = -dist;
                        if (borderW > 0f && dIn < borderW)
                        {
                            col = borderCol;
                        }
                        else if (innerRimW > 0f && dIn < borderW + innerRimW)
                        {
                            col = innerRimCol;
                        }
                        else if (bottomLipH > 0f && y < borderW + innerRimW + bottomLipH + 1f && y >= borderW + innerRimW)
                        {
                            col = bottomLipCol;
                        }
                        else
                        {
                            col = fill;
                        }
                        col.a *= Mathf.Clamp01(0.6f - dist);
                    }
                    t.SetPixel(x, y, col);
                }
            }
            t.Apply();
            float b = Mathf.Ceil(r + borderW + innerRimW + bottomLipH + 4f);
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        static Sprite MakeTopCap(int size, float radius, Color fill)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            float half = size * 0.5f;
            float r = Mathf.Min(radius, half - 3f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist;
                    if (y >= half)
                    {
                        float dx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - half) - (half - r - 1f));
                        float dy = Mathf.Max(0f, (y + 0.5f - half) - (half - r - 1f));
                        dist = Mathf.Sqrt(dx * dx + dy * dy) - r;
                    }
                    else
                    {
                        float dx = Mathf.Abs(x + 0.5f - half) - (half - 1f);
                        dist = dx;
                    }

                    Color col = Color.clear;
                    if (dist <= 0.6f)
                    {
                        col = y < 2 ? new Color(1f, 1f, 1f, 0.85f) : fill;
                        col.a *= Mathf.Clamp01(0.6f - dist);
                    }
                    t.SetPixel(x, y, col);
                }
            }
            t.Apply();
            float b = Mathf.Ceil(r + 4f);
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, 6f, b, b));
        }

        static Sprite MakeFlatBar(int size, Color fill, Color lineCol, float lineH)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Color topHi = new Color(Mathf.Min(1f, fill.r + 0.08f), Mathf.Min(1f, fill.g + 0.08f), Mathf.Min(1f, fill.b + 0.08f), 1f);
            for (int y = 0; y < size; y++)
            {
                Color c = fill;
                if (y < lineH || y >= size - lineH) c = lineCol;
                else if (y >= size - lineH - 2f) c = topHi;
                for (int x = 0; x < size; x++) t.SetPixel(x, y, c);
            }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(8f, 8f, 8f, 8f));
        }

        static Sprite MakeFlatTopSheet(int size, Color fill, Color topLineCol, float lineH)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            for (int y = 0; y < size; y++)
            {
                Color c = y >= size - lineH ? topLineCol : fill;
                for (int x = 0; x < size; x++) t.SetPixel(x, y, c);
            }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(8f, 8f, 8f, 8f));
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
                    float a = d >= 1f ? 0f : Mathf.Pow(1f - d, 1.45f) * 0.36f;
                    t.SetPixel(x, y, new Color(0.06f, 0.07f, 0.05f, a));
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
                float a = topOpaque ? Mathf.Pow(u, 1.7f) : Mathf.Pow(1f - u, 1.7f);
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
                    float ny = (y + 0.5f - half) / (half * 0.46f);
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = 0f;
                    if (r >= innerRatio - 0.05f && r <= outerRatio + 0.05f)
                    {
                        float inEdge = Mathf.Clamp01((r - (innerRatio - 0.05f)) / 0.05f);
                        float outEdge = Mathf.Clamp01(((outerRatio + 0.05f) - r) / 0.05f);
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
                    float nx = (x + 0.5f - half) / (half * 0.94f);
                    float ny = (y + 0.5f - half) / (half * 0.94f);
                    float d = Mathf.Sqrt(nx * nx * 1.12f + ny * ny * 0.92f);
                    float a = Mathf.Clamp01((d - 0.62f) / 0.58f);
                    a = a * a * 0.55f;
                    t.SetPixel(x, y, new Color(0.06f, 0.09f, 0.06f, a));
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
