using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Wujin.Sim;

namespace Wujin
{
    /// <summary>
    /// 《无尽纹章》全套商业级弹窗（全机型自适应·大字号舒展版）：
    /// 全部弹窗尺寸自动适配安全区高度，并将属性、战技、任务、祈愿与巡逻字号全面提升至 18–32px。
    /// </summary>
    public static class HubModals
    {
        public static void OpenHeroDetailModal(HubScreen hub, HeroId heroId)
        {
            var s = Profile.S;
            var hd = SrpgCatalog.Hero(heroId);
            int idx = (int)heroId;
            bool owned = s.HeroStar[idx] > 0;
            int lv = Mathf.Max(1, s.HeroLv[idx]);
            int star = Mathf.Max(1, s.HeroStar[idx]);

            UiKit.OpenStandardModal(
                $"{hd.Name} · {hd.Title}",
                new Vector2(702f, 1084f),
                "ui_stage_sanctuary",
                228f,
                out var stage,
                out var body,
                () => hub.Rebuild());

            float bh = body.sizeDelta.y;
            float topY = bh * 0.5f;

            // --- 1. 圣殿石柱聚光舞台展示 ---
            UiKit.RawBox(stage, new Vector2(162f, 46f), new Vector2(0f, -82f), Color.white, ArtCache.SoftShadow, "HeroShadow");
            var heroImg = UiKit.Icon(stage, hd.Art, new Vector2(172f, 172f), new Vector2(0f, 10f), owned ? Color.white : new Color(0.35f, 0.38f, 0.44f, 0.92f));
            heroImg.gameObject.AddComponent<CampBobFx>();

            var plate = UiKit.Icon(stage, "ui_nameplate_brown", new Vector2(256f, 46f), new Vector2(0f, -84f));
            plate.preserveAspect = false;
            string starMarks = owned ? new string('★', star) : "未招募";
            UiKit.Label(plate.transform, $"{SrpgCatalog.ClassName(hd.Class)} · {Theme.RarityLabel(hd.Rarity)} {starMarks}", 19, Color.white, Vector2.zero, new Vector2(238f, 38f), TextAnchor.MiddleCenter, true, true);

            if (owned)
            {
                bool inSquad = s.Squad.Contains(idx);
                UiKit.GlossyBtn(stage, inSquad ? "移出编队" : "加入编队", new Vector2(156f, 50f), new Vector2(-242f, 70f), inSquad ? BtnSkin.Blue : BtnSkin.Green, () =>
                {
                    SrpgMeta.ToggleSquadHero(s, heroId);
                    Profile.Save();
                    OpenHeroDetailModal(hub, heroId);
                }, 20);

                if (lv > 1)
                {
                    UiKit.GlossyBtn(stage, "无损重置", new Vector2(156f, 50f), new Vector2(242f, 70f), BtnSkin.Red, () =>
                    {
                        if (SrpgMeta.ResetHeroLevel(s, heroId, out int rs, out int rg))
                        {
                            SrpgAudio.Play("sfx_soul_gain");
                            Profile.Save();
                            UiKit.Toast($"重置成功！100%退还魂晶 +{rs}、金币 +{rg}");
                            OpenHeroDetailModal(hub, heroId);
                        }
                    }, 20);
                }
            }

            // --- 2. 等级与碎片进度横条 ---
            int needShard = owned ? SrpgMeta.ShardNeedForNextStar(star) : 10;
            UiKit.Label(body, owned ? $"<color=#28B846>{star}星</color>  Lv.{lv}/30   (移动{hd.BaseMov} · 射程{hd.BaseRng})" : "集齐 10 枚英雄纹章碎片即可招募", 21, Theme.TextDark, new Vector2(-86f, topY - 24f), new Vector2(468f, 32f), TextAnchor.MiddleLeft, true, false);
            UiKit.Label(body, star >= 5 ? "已满星" : $"{s.HeroShards[idx]}/{needShard}", 21, Theme.TextBrown, new Vector2(252f, topY - 24f), new Vector2(140f, 32f), TextAnchor.MiddleRight, true, false);
            float shRatio = star >= 5 ? 1f : Mathf.Clamp01(s.HeroShards[idx] / (float)Mathf.Max(1, needShard));
            UiKit.ProgressBar(body, new Vector2(648f, 24f), new Vector2(0f, topY - 56f), shRatio, Theme.StatCyan);

            // --- 3. 左右双栏晋升前后属性对比 ---
            var bal = SrpgBalance.Current;
            int curHp = Mathf.RoundToInt(hd.BaseHp * (1f + bal.HeroLevelHpGrowth * (lv - 1)) * bal.StarStatMul[star]);
            int curAtk = Mathf.RoundToInt(hd.BaseAtk * (1f + bal.HeroLevelAtkGrowth * (lv - 1)) * bal.StarStatMul[star]);
            int nxtLv = Mathf.Min(30, lv + 1);
            int nxtStar = (s.HeroShards[idx] >= needShard && star < 5) ? star + 1 : star;
            int nxtHp = Mathf.RoundToInt(hd.BaseHp * (1f + bal.HeroLevelHpGrowth * (nxtLv - 1)) * bal.StarStatMul[nxtStar]);
            int nxtAtk = Mathf.RoundToInt(hd.BaseAtk * (1f + bal.HeroLevelAtkGrowth * (nxtLv - 1)) * bal.StarStatMul[nxtStar]);

            float colY = topY - 208f;
            var leftCol = UiKit.ParchmentCard(body, new Vector2(308f, 252f), new Vector2(-170f, colY), "CurCol");
            UiKit.SectionBanner(leftCol, $"当前 Lv.{lv}", new Vector2(284f, 40f), new Vector2(0f, 90f), false, 20);
            UiKit.StatRow(leftCol, "ui_stat_atk", "攻击", curAtk.ToString(), new Vector2(280f, 42f), new Vector2(0f, 38f), Theme.StatCyan);
            UiKit.StatRow(leftCol, "ui_stat_def", "护甲", hd.BaseDef.ToString(), new Vector2(280f, 42f), new Vector2(0f, -8f), Theme.StatCyan);
            UiKit.StatRow(leftCol, "ui_stat_hp", "生命", curHp.ToString(), new Vector2(280f, 42f), new Vector2(0f, -54f), Theme.StatCyan);
            UiKit.StatRow(leftCol, "ui_stat_spd", "速度", hd.BaseSpd.ToString(), new Vector2(280f, 42f), new Vector2(0f, -100f), Theme.StatCyan);

            var rightCol = UiKit.ParchmentCard(body, new Vector2(308f, 252f), new Vector2(170f, colY), "NxtCol");
            string nxtHead = nxtStar > star ? $"升至 ★{nxtStar}" : $"下一级 Lv.{nxtLv}";
            UiKit.SectionBanner(rightCol, nxtHead, new Vector2(284f, 40f), new Vector2(0f, 90f), true, 20);
            UiKit.StatRow(rightCol, "ui_stat_atk", "攻击", nxtAtk.ToString(), new Vector2(280f, 42f), new Vector2(0f, 38f), Theme.StatGreen, nxtAtk > curAtk);
            UiKit.StatRow(rightCol, "ui_stat_def", "护甲", (hd.BaseDef + (nxtStar > star ? 4 : 1)).ToString(), new Vector2(280f, 42f), new Vector2(0f, -8f), Theme.StatGreen, true);
            UiKit.StatRow(rightCol, "ui_stat_hp", "生命", nxtHp.ToString(), new Vector2(280f, 42f), new Vector2(0f, -54f), Theme.StatGreen, nxtHp > curHp);
            UiKit.StatRow(rightCol, "ui_stat_spd", "速度", hd.BaseSpd.ToString(), new Vector2(280f, 42f), new Vector2(0f, -100f), Theme.TextDark);

            UiKit.Icon(body, "ui_chevron_double", new Vector2(56f, 42f), new Vector2(0f, colY + 90f));

            // --- 4. 招牌战技、觉醒奥义与星级质变卷轴卡 ---
            float skY = colY - 246f;
            var skBox = UiKit.TaskCard(body, new Vector2(648f, 214f), new Vector2(0f, skY), "SkillBox");
            UiKit.RaritySlot(skBox, 3, hd.SkillIcon, new Vector2(62f, 62f), new Vector2(-276f, 62f));
            UiKit.Label(skBox, $"【战技·{hd.SkillName}】(CD:{hd.SkillCd})：{hd.SkillDesc}", 18, Theme.TextDark, new Vector2(24f, 62f), new Vector2(516f, 54f), TextAnchor.MiddleLeft, true, false);

            UiKit.RaritySlot(skBox, 5, hd.UltIcon, new Vector2(62f, 62f), new Vector2(-276f, -4f));
            UiKit.Label(skBox, $"【奥义·{hd.UltName}】：{hd.UltDesc}", 18, Theme.Hex("7E22CE"), new Vector2(24f, -4f), new Vector2(516f, 54f), TextAnchor.MiddleLeft, true, false);

            int nextTraitStar = Mathf.Clamp(owned ? star + 1 : 1, 1, 5);
            string traitLine = star >= 5
                ? $"★5 觉醒已满：{hd.StarDescs[4]}"
                : $"★{nextTraitStar} 突破预告：{hd.StarDescs[nextTraitStar - 1]}";
            UiKit.SubRowBox(skBox, new Vector2(616f, 46f), new Vector2(0f, -70f), "StarTrait");
            UiKit.Label(skBox, traitLine, 18, Theme.Hex("B45309"), new Vector2(0f, -70f), new Vector2(596f, 40f), TextAnchor.MiddleCenter, true, false);

            // --- 5. 底部消耗胶囊 + 升级/升星按钮 ---
            float botBtnY = -bh * 0.5f + 54f;
            if (!owned)
            {
                bool canSummon = s.HeroShards[idx] >= 10;
                UiKit.GlossyBtn(body, canSummon ? "合成招募英雄 (10碎片)" : "前往【圣殿祈愿】获取", new Vector2(468f, 80f), new Vector2(0f, botBtnY + 14f), canSummon ? BtnSkin.Yellow : BtnSkin.Blue, () =>
                {
                    if (canSummon)
                    {
                        s.HeroShards[idx] -= 10;
                        SrpgMeta.GrantHeroOrShards(s, heroId);
                        SrpgAudio.Play("sfx_unlock");
                        Profile.Save();
                        OpenHeroDetailModal(hub, heroId);
                    }
                    else
                    {
                        UiKit.Clear(UiKit.ModalRoot);
                        hub.JumpToTab(0);
                    }
                }, 25, null, canSummon);
                return;
            }

            int soulCost = SrpgMeta.LevelUpSoulCost(lv);
            int goldCost = SrpgMeta.LevelUpGoldCost(lv);
            float pillY = botBtnY + 72f;
            UiKit.CurrencyPill(body, "ic_soul", $"{s.Soul}/{soulCost}", new Vector2(-232f, pillY), 160f);
            UiKit.CurrencyPill(body, "ic_gold", $"{FormatShort(s.Gold)}/{goldCost}", new Vector2(-60f, pillY), 164f);
            UiKit.CurrencyPill(body, "ic_scroll", $"碎片 {s.HeroShards[idx]}/{needShard}", new Vector2(182f, pillY), 252f);

            bool canLv = lv < 30 && s.Soul >= soulCost && s.Gold >= goldCost;
            UiKit.GlossyBtn(body, lv >= 30 ? "已达满级" : "提升等级", new Vector2(308f, 78f), new Vector2(-164f, botBtnY), lv >= 30 ? BtnSkin.Gray : BtnSkin.Yellow, () =>
            {
                if (SrpgMeta.LevelUpHero(s, heroId))
                {
                    SrpgAudio.Play("sfx_levelup");
                    Profile.Save();
                    OpenHeroDetailModal(hub, heroId);
                }
                else UiKit.Toast("魂晶或金币不足！通关章节或领取巡逻箱可快速获取");
            }, 26, null, canLv);

            bool canStar = star < 5 && s.HeroShards[idx] >= needShard;
            UiKit.GlossyBtn(body, star >= 5 ? "★5 已满阶" : "升星突破", new Vector2(308f, 78f), new Vector2(164f, botBtnY), star >= 5 ? BtnSkin.Gray : (canStar ? BtnSkin.Green : BtnSkin.Blue), () =>
            {
                if (SrpgMeta.StarUpHero(s, heroId))
                {
                    SrpgAudio.Play("sfx_emblem_awaken");
                    Profile.Save();
                    UiKit.Toast($"★ 突破成功：{hd.Name} 晋升至 ★{s.HeroStar[idx]}！");
                    OpenHeroDetailModal(hub, heroId);
                }
                else UiKit.Toast("英雄碎片不足，可在圣殿祈愿或信物工坊半价兑换！");
            }, 26, null, canStar);
        }

        public static void OpenGearDetailModal(HubScreen hub, int slotIdx)
        {
            var s = Profile.S;
            var eq = s.EquippedGears[slotIdx];
            int lv = s.GearForgeLv[slotIdx];
            int cap = SrpgMeta.ForgeCap(s);
            bool hasEq = eq != null && eq.Rarity > 0;
            int r = hasEq ? eq.Rarity : 1;

            UiKit.Clear(UiKit.ModalRoot);
            var mask = UiKit.RawBox(UiKit.ModalRoot, Vector2.zero, Vector2.zero, new Color(0.05f, 0.07f, 0.10f, 0.78f), ArtCache.White, "GearMask");
            UiKit.Stretch(mask.rectTransform);
            UiKit.TapArea(mask.rectTransform, () => { UiKit.Clear(UiKit.ModalRoot); hub.Rebuild(); }, "");

            var card = UiKit.ParchmentCard(mask.transform, new Vector2(648f, 796f), Vector2.zero, "GearDetailCard");
            card.GetComponent<Image>().raycastTarget = true;
            UiKit.CloseCircleBtn(card, new Vector2(296f, 372f), () => { UiKit.Clear(UiKit.ModalRoot); hub.Rebuild(); }, 68f);

            UiKit.RaritySlot(card, hasEq ? r + 1 : 1, SrpgMeta.EquipSlotIcons[slotIdx], new Vector2(136f, 136f), new Vector2(-204f, 266f), $"+{lv}级", SrpgMeta.EquipSlotNames[slotIdx], grayOut: !hasEq);

            string title = hasEq ? $"{Theme.GearRarityLabel(r)}·统帅{SrpgMeta.EquipSlotNames[slotIdx]}" : $"未铸造 [{SrpgMeta.EquipSlotNames[slotIdx]}]";
            int score = (hasEq ? Mathf.RoundToInt(eq.MainPct * 1200f + r * 65f) : 0) + lv * 35;
            UiKit.Label(card, title, 28, Theme.RarityColorInt(r), new Vector2(56f, 300f), new Vector2(360f, 40f), TextAnchor.MiddleLeft, true, true);
            UiKit.Icon(card, "ui_nav_battle", new Vector2(44f, 44f), new Vector2(-96f, 240f));
            UiKit.Label(card, $"战力 {score}", 32, Theme.Hex("E86A33"), new Vector2(36f, 240f), new Vector2(240f, 46f), TextAnchor.MiddleLeft, true, true);

            UiKit.SectionBanner(card, "基础与锻造属性", new Vector2(576f, 44f), new Vector2(0f, 154f), false, 22);
            float mainPct = hasEq ? eq.MainPct * 100f : 0f;
            float forgePct = lv * 2.5f;
            UiKit.StatRow(card, "ui_stat_atk", "装备主属性", $"+{mainPct:0.1}%", new Vector2(572f, 48f), new Vector2(0f, 94f), Theme.TextDark);
            UiKit.StatRow(card, "ui_stat_def", "槽位锻造增幅", $"+{forgePct:0.1}%", new Vector2(572f, 48f), new Vector2(0f, 38f), Theme.StatGreen);
            UiKit.StatRow(card, "ui_stat_hp", "强化等级上限", $"Lv.{lv} / {cap}", new Vector2(572f, 48f), new Vector2(0f, -18f), Theme.TextDark);

            UiKit.SectionBanner(card, "战棋特殊词条", new Vector2(576f, 44f), new Vector2(0f, -88f), true, 22);
            string subStr = hasEq ? SrpgMeta.SealStatText((SealStat)eq.SubKind, eq.SubVal) : "开启战备秘匣穿戴装备后激活专属词条";
            UiKit.SubRowBox(card, new Vector2(572f, 58f), new Vector2(0f, -150f), "SpecRow");
            UiKit.Label(card, subStr, 23, hasEq ? Theme.StatGreen : Theme.TextMuted, new Vector2(0f, -150f), new Vector2(540f, 50f), TextAnchor.MiddleCenter, true, hasEq);

            int ironCost = SrpgMeta.ForgeIronCost(lv);
            int goldCost = SrpgMeta.ForgeGoldCost(lv);
            UiKit.CurrencyPill(card, "ic_eq_sword", $"铁矿 {s.Iron}/{ironCost}", new Vector2(-128f, -234f), 228f);
            UiKit.CurrencyPill(card, "ic_gold", $"金币 {FormatShort(s.Gold)}/{goldCost}", new Vector2(128f, -234f), 228f);

            bool maxed = lv >= cap;
            bool canForge = !maxed && s.Iron >= ironCost && s.Gold >= goldCost;
            UiKit.GlossyBtn(card, maxed ? "已达当前章节上限" : "锻造强化 +1级", new Vector2(396f, 82f), new Vector2(0f, -320f), maxed ? BtnSkin.Gray : BtnSkin.Yellow, () =>
            {
                if (SrpgMeta.ForgeGearSlot(s, slotIdx))
                {
                    SrpgAudio.Play("sfx_levelup");
                    Profile.Save();
                    OpenGearDetailModal(hub, slotIdx);
                }
                else UiKit.Toast("锻造铁矿或金币不足，熔炼多余战备可获大量铁矿！");
            }, 26, null, canForge);
        }

        public static void OpenPullResultsModal(List<PullResult> results)
        {
            UiKit.OpenStandardModal(
                "圣殿纹章降临",
                new Vector2(702f, 860f),
                "ui_stage_radial",
                168f,
                out var stage,
                out var body,
                () => { });

            UiKit.Icon(stage, "ui_crest_wings", new Vector2(180f, 136f), Vector2.zero);

            int count = results.Count;
            if (count == 1)
            {
                var r = results[0];
                var hd = SrpgCatalog.Hero(r.Hero);
                string tag = r.IsNew ? "★ 新英雄入队！" : $"转化碎片 +{r.ShardsConverted}";
                UiKit.HeroPortraitCard(
                    body,
                    hd.Rarity,
                    hd.Art,
                    SrpgCatalog.ClassName(hd.Class),
                    Theme.RarityLabel(hd.Rarity),
                    r.IsNew,
                    $"{hd.Name} · {hd.Title}",
                    tag,
                    1f,
                    new Vector2(256f, 326f),
                    new Vector2(0f, 62f),
                    true,
                    r.IsNew,
                    null);
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    var r = results[i];
                    var hd = SrpgCatalog.Hero(r.Hero);
                    float cx = -252f + (i % 5) * 126f;
                    float cy = 136f - (i / 5) * 198f;
                    var miniCard = UiKit.TaskCard(body, new Vector2(118f, 168f), new Vector2(cx, cy), "Pull_" + i);
                    UiKit.RawBox(miniCard, new Vector2(104f, 96f), new Vector2(0f, 26f), Theme.RaritySoftBg(hd.Rarity), ArtCache.Rounded, "Win");
                    UiKit.RawBox(miniCard, new Vector2(96f, 5f), new Vector2(0f, 70f), Theme.RarityColor(hd.Rarity), ArtCache.Rounded, "Bar");
                    UiKit.Icon(miniCard, hd.Art, new Vector2(78f, 78f), new Vector2(0f, 22f));
                    string sub = r.IsNew ? "<color=#16A34A>新英雄!</color>" : $"+{r.ShardsConverted}片";
                    UiKit.Label(miniCard, $"{hd.Name}\n<size=15>{sub}</size>", 17, Theme.TextDark, new Vector2(0f, -50f), new Vector2(108f, 44f), TextAnchor.MiddleCenter, true, false);
                }
            }

            UiKit.GlossyBtn(body, "收入麾下", new Vector2(336f, 80f), new Vector2(0f, -228f), BtnSkin.Yellow, () => UiKit.Clear(UiKit.ModalRoot), 27);
        }

        public static void OpenPatrolModal(HubScreen hub)
        {
            var s = Profile.S;
            var p = SrpgMeta.CalcPatrolPreview(s, Profile.Now);

            UiKit.OpenStandardModal(
                "王城离线巡逻秘匣",
                new Vector2(680f, 710f),
                "ui_stage_radial",
                206f,
                out var stage,
                out var body,
                () => hub.Rebuild());

            var ch = UiKit.Icon(stage, "ui_crest_chest", new Vector2(182f, 168f), new Vector2(0f, -6f));
            ch.gameObject.AddComponent<CampBobFx>().ScaleY = 0.025f;

            UiKit.SectionBanner(body, $"已累计挂机 {p.Hours} 小时（最高累积 8 小时）", new Vector2(604f, 44f), new Vector2(0f, 152f), false, 21);

            int gVal = Mathf.Max(50, p.Gold);
            int sVal = Mathf.Max(8, p.Soul);
            int bVal = Mathf.Max(1, p.Boxes);
            UiKit.RaritySlot(body, 4, "ic_gold", new Vector2(124f, 124f), new Vector2(-168f, 34f), $"+{gVal}", "金币");
            UiKit.RaritySlot(body, 4, "ic_soul", new Vector2(124f, 124f), new Vector2(0f, 34f), $"+{sVal}", "魂晶");
            UiKit.RaritySlot(body, 5, "ui_crest_chest", new Vector2(124f, 124f), new Vector2(168f, 34f), $"+{bVal}", "秘匣");

            UiKit.GlossyBtn(body, "直接领取", new Vector2(268f, 80f), new Vector2(-152f, -132f), BtnSkin.Blue, () =>
            {
                if (p.Gold <= 0) s.PatrolLastTs = Profile.Now - 1800;
                SrpgMeta.ClaimPatrol(s, Profile.Now, false);
                SrpgAudio.Play("sfx_coin");
                Profile.Save();
                UiKit.Clear(UiKit.ModalRoot);
                UiKit.Toast("已领取巡逻物资！");
                hub.Rebuild();
            }, 25);

            UiKit.GlossyBtn(body, "双倍领取!", new Vector2(288f, 80f), new Vector2(146f, -132f), BtnSkin.Yellow, () =>
            {
                Profile.WatchRewardedAd("patrol_2x", () =>
                {
                    if (p.Gold <= 0) s.PatrolLastTs = Profile.Now - 1800;
                    SrpgMeta.ClaimPatrol(s, Profile.Now, true);
                    SrpgAudio.Play("sfx_soul_gain");
                    Profile.Save();
                    UiKit.Clear(UiKit.ModalRoot);
                    UiKit.Toast("双倍巡逻物资已入库！");
                    hub.Rebuild();
                });
            }, 26, null, true);
        }

        public static void OpenSevenDayModal(HubScreen hub)
        {
            var s = Profile.S;
            UiKit.OpenStandardModal(
                "七日庆典豪礼",
                new Vector2(696f, 790f),
                "ui_stage_sanctuary",
                192f,
                out var stage,
                out var body,
                () => hub.Rebuild());

            UiKit.Icon(stage, "hero_rosa", new Vector2(160f, 160f), new Vector2(-176f, -6f)).gameObject.AddComponent<CampBobFx>();
            UiKit.Label(stage, "次日登录送史诗【岚骑】\n第 7 日直送传说统帅【罗莎】！", 23, Theme.Gold, new Vector2(68f, 4f), new Vector2(376f, 88f), TextAnchor.MiddleLeft, true, true);

            (string Ic, string Txt, int Rar)[] items =
            {
                ("ic_gem", "130钻+券", 3),
                ("hero_lance", "史诗·岚骑", 4),
                ("ic_scroll", "190钻+3券", 3),
                ("ui_crest_chest", "220钻+箱", 4),
                ("ic_tome", "250钻+典", 4),
                ("ic_seal", "280钻+印", 4),
                ("hero_rosa", "传说·罗莎", 5)
            };

            for (int d = 1; d <= 7; d++)
            {
                float x = d <= 4 ? (-225f + (d - 1) * 150f) : (-150f + (d - 5) * 150f);
                float y = d <= 4 ? 138f : -28f;
                bool cur = d == s.SignDays && !s.SignClaimedToday;
                bool done = d < s.SignDays || (d == s.SignDays && s.SignClaimedToday);
                var it = items[d - 1];

                var card = UiKit.TaskCard(body, new Vector2(140f, 152f), new Vector2(x, y), "Day_" + d);
                UiKit.RaritySlot(card, it.Rar, it.Ic, new Vector2(84f, 84f), new Vector2(0f, 20f), done ? "已领" : null, $"第{d}天", null, done, cur);
                UiKit.Label(card, it.Txt, 18, cur ? Theme.Hex("B45309") : Theme.TextDark, new Vector2(0f, -46f), new Vector2(132f, 28f), TextAnchor.MiddleCenter, true, false);
            }

            UiKit.GlossyBtn(body, s.SignClaimedToday ? "今日庆典礼已领" : "领取今日庆典礼", new Vector2(384f, 80f), new Vector2(0f, -188f), s.SignClaimedToday ? BtnSkin.Gray : BtnSkin.Yellow, () =>
            {
                if (SrpgMeta.ClaimSevenDay(s))
                {
                    SrpgAudio.Play("sfx_soul_gain");
                    Profile.Save();
                    UiKit.Toast("七日庆典奖励领取成功！");
                    OpenSevenDayModal(hub);
                }
            }, 26, null, !s.SignClaimedToday);
        }

        public static void OpenDailyModal(HubScreen hub)
        {
            var s = Profile.S;
            UiKit.OpenStandardModal(
                "每日活跃军令",
                new Vector2(696f, 820f),
                null,
                0f,
                out _,
                out var body,
                () => hub.Rebuild());

            (string Name, int Need, int Gem, int JumpTab)[] tasks =
            {
                ("赢取 2 场战棋节点胜利", 2, 40, 2),
                ("升级或升星英雄 1 次", 1, 30, 1),
                ("进行圣殿祈愿 1 次", 1, 40, 0),
                ("锻造军团战备 1 次", 1, 30, 3),
                ("领取离线巡逻秘匣 1 次", 1, 40, 2)
            };

            UiKit.SectionBanner(body, "完成每日军令获赠星钻与军饷", new Vector2(644f, 44f), new Vector2(0f, 318f), false, 21);

            for (int i = 0; i < tasks.Length; i++)
            {
                var tk = tasks[i];
                int prog = Mathf.Min(s.DailyProg[i], tk.Need);
                bool done = prog >= tk.Need;
                bool claimed = s.DailyClaimed[i];

                var row = UiKit.TaskCard(body, new Vector2(644f, 112f), new Vector2(0f, 218f - i * 120f), "Daily_" + i);
                UiKit.RaritySlot(row, 5, "ic_gem", new Vector2(84f, 84f), new Vector2(-260f, 2f), $"+{tk.Gem}");
                UiKit.Label(row, tk.Name, 22, Theme.TextDark, new Vector2(-18f, 24f), new Vector2(336f, 32f), TextAnchor.MiddleLeft, true, false);
                UiKit.ProgressBar(row, new Vector2(316f, 28f), new Vector2(-28f, -20f), prog / (float)tk.Need, done ? Theme.Success : Theme.StatCyan, $"{prog}/{tk.Need}");

                int cap = i;
                if (claimed)
                {
                    UiKit.Label(row, "已领取", 23, Theme.TextMuted, new Vector2(226f, 0f), new Vector2(140f, 44f), TextAnchor.MiddleCenter, true, false);
                }
                else
                {
                    UiKit.GlossyBtn(row, done ? "领取" : "前往", new Vector2(152f, 62f), new Vector2(226f, 2f), done ? BtnSkin.Yellow : BtnSkin.Blue, () =>
                    {
                        if (done)
                        {
                            s.DailyClaimed[cap] = true;
                            s.Gem += tk.Gem;
                            s.Gold += 120;
                            SrpgAudio.Play("sfx_soul_gain");
                            Profile.Save();
                            OpenDailyModal(hub);
                        }
                        else
                        {
                            UiKit.Clear(UiKit.ModalRoot);
                            hub.JumpToTab(tk.JumpTab);
                        }
                    }, 24, null, done);
                }
            }
        }

        public static void OpenRankModal(HubScreen hub)
        {
            var s = Profile.S;
            UiKit.OpenStandardModal(
                "战区纹章荣耀榜",
                new Vector2(696f, 860f),
                "ui_stage_sanctuary",
                168f,
                out var stage,
                out var body,
                () => hub.Rebuild());

            UiKit.Icon(stage, "ui_side_rank", new Vector2(124f, 124f), new Vector2(-214f, 0f));
            var honor = SrpgMeta.HonorTitle(RankService.MyRank, SrpgMeta.TotalStarsEarned(s), SrpgMeta.CalcTotalPower(s));
            UiKit.Label(stage, $"我的称号：【{honor.Title}】\n战役总星数：{SrpgMeta.TotalStarsEarned(s)}★  ·  战力：{SrpgMeta.CalcTotalPower(s)}", 22, Color.white, new Vector2(46f, 0f), new Vector2(432f, 92f), TextAnchor.MiddleLeft, true, true);

            var listBox = UiKit.MakeRect(body, "Rows");
            listBox.sizeDelta = new Vector2(640f, 468f);
            listBox.anchoredPosition = new Vector2(0f, 58f);

            hub.StartCoroutine(RankService.SubmitAndFetch(hub, "power", () =>
            {
                if (listBox == null) return;
                UiKit.Clear(listBox);
                int cnt = Mathf.Min(5, RankService.CachedRows.Count);
                for (int i = 0; i < cnt; i++)
                {
                    var r = RankService.CachedRows[i];
                    var row = UiKit.TaskCard(listBox, new Vector2(632f, 86f), new Vector2(0f, 180f - i * 90f), "R" + i);
                    int rar = i == 0 ? 5 : i == 1 ? 4 : i == 2 ? 3 : 1;
                    UiKit.RaritySlot(row, rar, i < 3 ? "ui_side_rank" : "ui_nav_battle", new Vector2(68f, 68f), new Vector2(-264f, 2f), $"#{i + 1}");
                    UiKit.Label(row, r.me ? $"{r.name} (我)" : r.name, 23, r.me ? Theme.Hex("B45309") : Theme.TextDark, new Vector2(-42f, 2f), new Vector2(280f, 44f), TextAnchor.MiddleLeft, true, false);
                    UiKit.Label(row, $"{r.stars}★   <color=#E86A33>战力 {r.power}</color>", 22, Theme.TextDark, new Vector2(160f, 2f), new Vector2(266f, 44f), TextAnchor.MiddleRight, true, false);
                }
            }));

            bool canLike = s.RankLikesToday < 3;
            UiKit.GlossyBtn(body, !canLike ? "今日已点赞领钻" : $"全服点赞领星钻 ({s.RankLikesToday}/3)", new Vector2(416f, 78f), new Vector2(0f, -234f), canLike ? BtnSkin.Yellow : BtnSkin.Gray, () =>
            {
                if (s.RankLikesToday < 3)
                {
                    s.RankLikesToday++;
                    s.Gem += 25;
                    SrpgAudio.Play("sfx_soul_gain");
                    Profile.Save();
                    UiKit.Toast("点赞成功！星钻 +25");
                    OpenRankModal(hub);
                }
            }, 25, canLike ? "ic_gem" : null, canLike);
        }

        public static void OpenGmModal(HubScreen hub)
        {
            var s = Profile.S;
            UiKit.OpenStandardModal(
                "系统设置与开发调试台",
                new Vector2(664f, 728f),
                null,
                0f,
                out _,
                out var body,
                () => hub.Rebuild());

            UiKit.GlossyBtn(body, s.Music == 1 ? "背景音乐：开启" : "背景音乐：关闭", new Vector2(284f, 68f), new Vector2(-152f, 240f), s.Music == 1 ? BtnSkin.Green : BtnSkin.Gray, () =>
            {
                s.Music = s.Music == 1 ? 0 : 1;
                SrpgAudio.RefreshSettings();
                Profile.Save();
                OpenGmModal(hub);
            }, 23);

            UiKit.GlossyBtn(body, s.Sound == 1 ? "战斗音效：开启" : "战斗音效：关闭", new Vector2(284f, 68f), new Vector2(152f, 240f), s.Sound == 1 ? BtnSkin.Green : BtnSkin.Gray, () =>
            {
                s.Sound = s.Sound == 1 ? 0 : 1;
                SrpgAudio.RefreshSettings();
                Profile.Save();
                OpenGmModal(hub);
            }, 23);

            UiKit.SectionBanner(body, "开发者快捷调试指令", new Vector2(584f, 44f), new Vector2(0f, 156f), true, 21);

            UiKit.GlossyBtn(body, "注入养成资源 (+5000钻/魂晶/金)", new Vector2(536f, 70f), new Vector2(0f, 80f), BtnSkin.Yellow, () =>
            {
                s.Gold += 20000; s.Soul += 2000; s.Gem += 5000; s.Scroll += 20;
                s.Iron += 500; s.TomePage += 60; s.EquipBoxes += 10; s.Stamina = 99;
                Profile.Save();
                UiKit.Toast("已注入测试养成资源！");
                hub.Rebuild();
            }, 23);

            UiKit.GlossyBtn(body, "解锁全部 20 位英雄 & 赠送碎片", new Vector2(536f, 70f), new Vector2(0f, -6f), BtnSkin.Green, () =>
            {
                for (int i = 0; i < SrpgCatalog.HeroCount; i++)
                {
                    if (s.HeroStar[i] <= 0) { s.HeroStar[i] = 1; s.HeroLv[i] = 1; }
                    s.HeroShards[i] += 30;
                }
                Profile.Save();
                UiKit.Toast("全 20 位战棋英雄已解锁！");
                hub.Rebuild();
            }, 23);

            UiKit.GlossyBtn(body, "解锁全部 8 章 × 三难度与扫荡", new Vector2(536f, 70f), new Vector2(0f, -92f), BtnSkin.Blue, () =>
            {
                s.ClearedChapterByDiff[0] = 8;
                s.ClearedChapterByDiff[1] = 8;
                s.ClearedChapterByDiff[2] = 8;
                for (int i = 0; i < s.ChapterStars.Length; i++) s.ChapterStars[i] = 3;
                Profile.Save();
                UiKit.Toast("全部 8 章普通/精英/噩梦与扫荡已开启！");
                hub.Rebuild();
            }, 23);

            UiKit.GlossyBtn(body, "清空重置本地存档（回到新手）", new Vector2(536f, 70f), new Vector2(0f, -188f), BtnSkin.Red, () =>
            {
                Profile.ResetSave();
                UiKit.Clear(UiKit.ModalRoot);
                UiKit.Toast("存档已重置为初始状态");
                hub.Rebuild();
            }, 23);
        }

        static string FormatShort(int n) => n >= 100000 ? $"{n / 10000f:0.#}万" : n.ToString();
    }
}
