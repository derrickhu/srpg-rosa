using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using Wujin.Sim;

namespace Wujin.Tests
{
    public class SrpgMetaAndBalanceTests
    {
        [Test]
        public void AllArtSpritesAndResistanceRedlinesAreValid()
        {
            Assert.AreEqual(20, SrpgCatalog.Heroes.Length);
            Assert.AreEqual(32, SrpgCatalog.Enemies.Length);
            Assert.AreEqual(8, SrpgCatalog.Chapters.Length);

            foreach (var h in SrpgCatalog.Heroes)
            {
                Assert.IsNotNull(Resources.Load<Sprite>("Art/" + h.Art), "缺少英雄贴图 Art/" + h.Art);
                Assert.IsNotNull(Resources.Load<Sprite>("Art/" + h.SkillIcon), "缺少战技图标 Art/" + h.SkillIcon);
                Assert.IsNotNull(Resources.Load<Sprite>("Art/" + h.UltIcon), "缺少奥义图标 Art/" + h.UltIcon);
                Assert.AreEqual(5, h.StarDescs.Length, h.Name);
                Assert.AreEqual(4, h.TalentNames.Length, h.Name);
            }

            foreach (var m in SrpgCatalog.RunMods)
                Assert.IsNotNull(Resources.Load<Sprite>("Art/" + m.Icon), "缺少纹章图标 Art/" + m.Icon);

            foreach (var e in SrpgCatalog.Enemies)
            {
                Assert.IsNotNull(Resources.Load<Sprite>("Art/" + e.Art), "缺少魔物贴图 Art/" + e.Art);
                Assert.LessOrEqual(e.PhysResist, 0.45f, e.Name + " 物抗超红线");
                Assert.LessOrEqual(e.MagResist, 0.45f, e.Name + " 法抗超红线");
            }

            foreach (var t in SrpgCatalog.Terrains)
            {
                if (!string.IsNullOrEmpty(t.Art))
                    Assert.IsNotNull(Resources.Load<Sprite>("Art/" + t.Art), "缺少地形贴纸 Art/" + t.Art);
            }

            foreach (var ch in SrpgCatalog.Chapters)
                Assert.IsNotNull(Resources.Load<Sprite>("Art/" + ch.BattleBg), "缺少章节地图 Art/" + ch.BattleBg);

            Assert.IsNotNull(Resources.Load<Sprite>("Art/loading"), "缺少启动页 Art/loading");
            Assert.IsNotNull(Resources.Load<Sprite>("Art/logo"), "缺少标题 Art/logo");

            string[] uiKeys =
            {
                "ui_camp_hub_bg", "ui_stage_forge", "ui_stage_sanctuary", "ui_stage_radial", "ui_stage_shop_banner",
                "ui_victory_header", "ui_defeat_header", "ui_plaque_winged", "ui_crest_wings", "ui_crest_banner", "ui_crest_chest",
                "ui_tarot_rare", "ui_tarot_epic", "ui_tarot_legend",
                "ui_herocard_rare", "ui_herocard_epic", "ui_herocard_legend", "ui_panel_wood",
                "ui_9s_parchment", "ui_9s_modal_shell", "ui_9s_header_blue", "ui_9s_merch_card", "ui_9s_tray_stone",
                "ui_9s_btn_yellow", "ui_9s_btn_green", "ui_9s_btn_blue", "ui_9s_btn_red", "ui_9s_btn_mint", "ui_9s_btn_purple", "ui_9s_btn_gray",
                "ui_9s_tab_active", "ui_9s_tab_idle",
                "ui_slot_r1", "ui_slot_r2", "ui_slot_r3", "ui_slot_r4", "ui_slot_r5", "ui_slot_r6",
                "ui_nav_battle", "ui_nav_recruit", "ui_nav_heroes", "ui_nav_forge", "ui_nav_trials",
                "emblem_ic_windboots", "emblem_ic_bloodblade", "emblem_ic_sunshield", "emblem_ic_firelance",
                "emblem_ic_daggers", "emblem_ic_fireball", "emblem_ic_frost", "emblem_ic_harp",
                "emblem_ic_hammer", "emblem_ic_windbow", "emblem_ic_chalice", "emblem_ic_tome"
            };
            foreach (var uk in uiKeys)
                Assert.IsNotNull(Resources.Load<Sprite>("Art/" + uk), "缺少贴图 Art/" + uk);
        }

        [Test]
        public void SubsetFontsCoverAllCodeCharacters()
        {
            var heavy = Resources.Load<Font>("Fonts/Heavy");
            var bold = Resources.Load<Font>("Fonts/Bold");
            Assert.IsNotNull(heavy, "缺 Fonts/Heavy");
            Assert.IsNotNull(bold, "缺 Fonts/Bold");

            var missing = new HashSet<char>();
            string scriptsDir = Path.Combine(Application.dataPath, "Scripts");
            foreach (var file in Directory.GetFiles(scriptsDir, "*.cs", SearchOption.AllDirectories))
            {
                string txt = File.ReadAllText(file);
                foreach (char c in txt)
                {
                    if (c <= 0x7E || char.IsWhiteSpace(c) || char.IsSurrogate(c)) continue;
                    if (!heavy.HasCharacter(c) || !bold.HasCharacter(c)) missing.Add(c);
                }
            }
            Assert.AreEqual(0, missing.Count, "子集字体缺字（需运行 tools/build_font.py）：" + new string(missing.ToArray()));
        }

        [Test]
        public void DeepMetaSystemsRecruitGearSealsBannerAcademyAndLosslessResetWork()
        {
            var s = SrpgMeta.NewSave(10000);
            var rng = new Rng(123);

            // 1. 英雄升级、升星与 100% 免费无损重置
            s.Soul = 500;
            s.Gold = 5000;
            int soulBefore = s.Soul, goldBefore = s.Gold;
            Assert.IsTrue(SrpgMeta.LevelUpHero(s, HeroId.Ray));
            Assert.IsTrue(SrpgMeta.LevelUpHero(s, HeroId.Ray));
            Assert.AreEqual(3, s.HeroLv[(int)HeroId.Ray]);
            Assert.IsTrue(SrpgMeta.ResetHeroLevel(s, HeroId.Ray, out int rs, out int rg));
            Assert.AreEqual(1, s.HeroLv[(int)HeroId.Ray]);
            Assert.AreEqual(soulBefore, s.Soul, "无损重置 100% 退还全部魂晶");
            Assert.AreEqual(goldBefore, s.Gold, "无损重置 100% 退还全部金币");

            s.HeroShards[(int)HeroId.Ray] = 15;
            Assert.IsTrue(SrpgMeta.StarUpHero(s, HeroId.Ray));
            Assert.AreEqual(2, s.HeroStar[(int)HeroId.Ray]);

            // 2. 新手 15 抽必破冰首张传说 + 积分半价换碎片
            s.Gem = 5000;
            s.Scroll = 0;
            bool gotLegend = false;
            for (int i = 0; i < SrpgBalance.Current.FirstLegendPity; i++)
            {
                var pulls = SrpgMeta.Recruit(s, 1, false, rng);
                if (pulls.Any(p => SrpgCatalog.Hero(p.Hero).Rarity == HeroRarity.Legend)) gotLegend = true;
            }
            Assert.IsTrue(gotLegend, "新手前 15 抽必出首张传说英雄");
            Assert.IsTrue(SrpgMeta.ExchangeShardWithCredits(s, HeroId.Ray, 5));

            // 3. 6 槽锻造、战备开箱与 24 孔圣印五合一升阶
            s.Iron = 200;
            int p0 = SrpgMeta.CalcTotalPower(s);
            Assert.IsTrue(SrpgMeta.ForgeGearSlot(s, 0));
            s.EquipBoxes = 2;
            Assert.IsTrue(SrpgMeta.OpenEquipBox(s, rng));
            if (s.HasPendingGear) SrpgMeta.AcceptPendingGear(s);

            for (int i = 0; i < 5; i++) s.BagSeals.Add(new SealItem { Uid = 10 + i, Rarity = 1, Stat = 0, Value = 0.05f });
            Assert.AreEqual(1, SrpgMeta.MergeBagSealsFiveInOne(s, rng));
            Assert.AreEqual(2, s.BagSeals[0].Rarity);
            Assert.IsTrue(SrpgMeta.EquipSealFromBag(s, 0, 0));

            // 4. 誓约战旗锁定洗炼 & 皇家战术学院扩编上阵上限 (3 -> 6)
            Assert.IsTrue(SrpgMeta.UpgradeBannerTier(s));
            s.BannerAffixes[0].Locked = true;
            int lockedStat = s.BannerAffixes[0].Stat;
            Assert.IsTrue(SrpgMeta.RerollBanner(s, rng));
            Assert.AreEqual(lockedStat, s.BannerAffixes[0].Stat, "锁定词条洗炼时不改变");

            s.TomePage = 100;
            s.Gold = 20000;
            Assert.AreEqual(3, SrpgMeta.MaxDeployCap(s));
            Assert.IsTrue(SrpgMeta.UpgradeTech(s, TechKind.DeployCap));
            Assert.AreEqual(4, SrpgMeta.MaxDeployCap(s));
            Assert.Greater(SrpgMeta.CalcTotalPower(s), p0);
        }

        [Test]
        public void EightChapterCampaignProgressionAndDifficultyGateHold()
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== SRPG 8-CHAPTER BALANCE TELEMETRY ===");

            // 1. 纯 1 级新档能顺畅通关第 1 章建立战棋正反馈，但直接硬闯第 3 章必卡关促养成
            var fresh = SrpgMeta.NewSave(10000);
            int freshCh1Wins = 0, freshCh3Wins = 0;
            for (int seed = 1; seed <= 8; seed++)
            {
                if (SrpgMeta.SimulateChapterRun(seed * 13, fresh, 1, Difficulty.Normal, true).Cleared) freshCh1Wins++;
                if (SrpgMeta.SimulateChapterRun(seed * 13, fresh, 3, Difficulty.Normal, true).Cleared) freshCh3Wins++;
            }
            sb.AppendLine($"Fresh Save Ch.1 Wins = {freshCh1Wins}/8  |  Fresh Save Ch.3 Wins = {freshCh3Wins}/8");
            Assert.GreaterOrEqual(freshCh1Wins, 6, "新手初始阵容按正确战棋策略应稳过第1章");
            Assert.LessOrEqual(freshCh3Wins, 2, "不做局外养成直接跨章挑战第3章应受阻");

            // 2. 标准局外养成推进 1~8 章胜率健康，落后 3 章养成明显受阻
            foreach (int ch in new[] { 1, 2, 4, 6, 8 })
            {
                var expSave = SrpgMeta.ExpectedSaveForChapter(ch, Difficulty.Normal);
                int expWins = 0, lagWins = 0;
                for (int seed = 1; seed <= 8; seed++)
                {
                    if (SrpgMeta.SimulateChapterRun(seed * 19 + ch, expSave, ch, Difficulty.Normal, true).Cleared) expWins++;
                    if (ch >= 4)
                    {
                        var lagSave = SrpgMeta.ExpectedSaveForChapter(ch - 3, Difficulty.Normal);
                        if (SrpgMeta.SimulateChapterRun(seed * 19 + ch, lagSave, ch, Difficulty.Normal, true).Cleared) lagWins++;
                    }
                }
                sb.AppendLine($"Chapter {ch}: Power={SrpgMeta.CalcTotalPower(expSave),5} | ExpWins={expWins}/8 | Lag3Wins={(ch >= 4 ? lagWins.ToString() : "-")}/8");
                Assert.GreaterOrEqual(expWins, 5, $"第{ch}章在标准养成下应保持健康通关率");
                if (ch >= 4)
                    Assert.LessOrEqual(lagWins, 3, $"第{ch}章落后3章养成应明显感受到养成需求");
            }
            Debug.Log(sb.ToString());
        }
    }
}
