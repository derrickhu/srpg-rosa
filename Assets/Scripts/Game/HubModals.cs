using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Wujin.Sim;

namespace Wujin
{
    /// <summary>大厅全部弹窗（英雄详情/升星/无损重置、抽卡十连揭晓、离线巡逻箱、七日庆典、日常活跃、战区云排行榜、GM 调试台）。</summary>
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

            UiKit.OpenModalMask($"{hd.Name} · {hd.Title}", new Vector2(704f, 980f), out var body, () => hub.Rebuild());

            // 顶部英雄立绘与面板总览
            var head = UiKit.InkCard(body, new Vector2(640f, 196f), new Vector2(0f, 326f), Theme.PaperWarm, "Head");
            UiKit.Icon(head, hd.Art, new Vector2(156f, 156f), new Vector2(-218f, 4f));

            var bal = SrpgBalance.Current;
            int hp = Mathf.RoundToInt(hd.BaseHp * (1f + bal.HeroLevelHpGrowth * (lv - 1)) * bal.StarStatMul[star]);
            int atk = Mathf.RoundToInt(hd.BaseAtk * (1f + bal.HeroLevelAtkGrowth * (lv - 1)) * bal.StarStatMul[star]);
            string statStr = $"职业：{SrpgCatalog.ClassName(hd.Class)}（{Theme.RarityLabel(hd.Rarity)}）   等级：Lv.{lv}/30   星级：{new string('★', star)}\n" +
                             $"生命：{hp}   攻击：{atk}   护甲：{hd.BaseDef}   先攻速度：{hd.BaseSpd}\n" +
                             $"移动力：{hd.BaseMov} 格   攻击射程：{hd.BaseRng} 格   碎片：{s.HeroShards[idx]}/{SrpgMeta.ShardNeedForNextStar(star)}";
            UiKit.Label(head, statStr, 18, Theme.Ink, new Vector2(56f, 16f), new Vector2(396f, 138f), TextAnchor.MiddleLeft, true);

            // 招牌战技 & 本命觉醒奥义双卡片
            var skCard = UiKit.InkCard(body, new Vector2(640f, 146f), new Vector2(0f, 142f), Theme.PaperWarm, "SkillInfo");
            UiKit.Icon(skCard, hd.SkillIcon, new Vector2(56f, 56f), new Vector2(-276f, 32f));
            UiKit.Label(skCard, $"【战技】{hd.SkillName}（冷却{hd.SkillCd}回合）：{hd.SkillDesc}", 16, Theme.Ink, new Vector2(22f, 34f), new Vector2(516f, 54f), TextAnchor.MiddleLeft, true);
            UiKit.Icon(skCard, hd.UltIcon, new Vector2(56f, 56f), new Vector2(-276f, -34f));
            UiKit.Label(skCard, $"【觉醒奥义】{hd.UltName}：{hd.UltDesc}", 16, Theme.Hex("9333EA"), new Vector2(22f, -34f), new Vector2(516f, 54f), TextAnchor.MiddleLeft, true);

            // 星级质变与里程碑天赋一览
            var traitBox = UiKit.InkCard(body, new Vector2(640f, 246f), new Vector2(0f, -68f), Theme.PaperWarm, "Traits");
            var lines = new System.Text.StringBuilder();
            for (int st = 1; st <= 5; st++)
            {
                string col = star >= st ? "#15803D" : "#6E6A63";
                lines.AppendLine($"<color={col}>★{st}：{hd.StarDescs[st - 1]}</color>");
            }
            int[] tLvs = { 5, 10, 15, 20 };
            for (int t = 0; t < 4; t++)
            {
                string col = lv >= tLvs[t] ? "#1D4ED8" : "#6E6A63";
                lines.Append($"<color={col}>Lv.{tLvs[t]} {hd.TalentNames[t]}:{hd.TalentDescs[t]}</color>   ");
                if (t == 1) lines.AppendLine();
            }
            UiKit.Label(traitBox, lines.ToString(), 15, Theme.Ink, Vector2.zero, new Vector2(612f, 224f), TextAnchor.MiddleLeft, false);

            // 操作按钮组：升级 / 升星 / 上阵下阵 / 100%免费无损重置
            if (!owned)
            {
                UiKit.StickerBtn(body, s.HeroShards[idx] >= 10 ? "合成召唤英雄 (10碎片)" : "前往【招募】或通关主线获取", new Vector2(460f, 66f), new Vector2(0f, -268f), s.HeroShards[idx] >= 10 ? Theme.Primary : Theme.Secondary, () =>
                {
                    if (s.HeroShards[idx] >= 10)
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
                        hub.Rebuild();
                    }
                }, 22);
                return;
            }

            int soulCost = SrpgMeta.LevelUpSoulCost(lv);
            int goldCost = SrpgMeta.LevelUpGoldCost(lv);
            UiKit.StickerBtn(body, lv >= 30 ? "已满级" : $"升级 ({soulCost}魂晶/{goldCost}金)", new Vector2(304f, 64f), new Vector2(-162f, -248f), Theme.Primary, () =>
            {
                if (SrpgMeta.LevelUpHero(s, heroId))
                {
                    SrpgAudio.Play("sfx_levelup");
                    Profile.Save();
                    OpenHeroDetailModal(hub, heroId);
                }
                else UiKit.Toast("魂晶或金币不足！");
            }, 20);

            int needShard = SrpgMeta.ShardNeedForNextStar(star);
            UiKit.StickerBtn(body, star >= 5 ? "已满 ★5" : $"升星突破 ({s.HeroShards[idx]}/{needShard}碎片)", new Vector2(304f, 64f), new Vector2(162f, -248f), (star < 5 && s.HeroShards[idx] >= needShard) ? Theme.Primary : Theme.Secondary, () =>
            {
                if (SrpgMeta.StarUpHero(s, heroId))
                {
                    SrpgAudio.Play("sfx_emblem_awaken");
                    Profile.Save();
                    UiKit.Toast($"★ 突破成功：{hd.Name} 晋升至 ★{s.HeroStar[idx]}！");
                    OpenHeroDetailModal(hub, heroId);
                }
                else UiKit.Toast("英雄碎片不足，可在圣殿祈愿或积分工坊半价兑换");
            }, 19);

            bool inSquad = s.Squad.Contains(idx);
            UiKit.StickerBtn(body, inSquad ? "移出编队" : "加入出战编队", new Vector2(304f, 56f), new Vector2(-162f, -332f), inSquad ? Theme.Secondary : Theme.Success, () =>
            {
                SrpgMeta.ToggleSquadHero(s, heroId);
                Profile.Save();
                OpenHeroDetailModal(hub, heroId);
            }, 20);

            UiKit.StickerBtn(body, "免费无损重置", new Vector2(304f, 56f), new Vector2(162f, -332f), Theme.Danger, () =>
            {
                if (SrpgMeta.ResetHeroLevel(s, heroId, out int rs, out int rg))
                {
                    SrpgAudio.Play("sfx_soul_gain");
                    Profile.Save();
                    UiKit.Toast($"重置成功！100%退还魂晶 +{rs}、金币 +{rg}");
                    OpenHeroDetailModal(hub, heroId);
                }
                else UiKit.Toast("1 级英雄无需重置");
            }, 20);
        }

        public static void OpenPullResultsModal(List<PullResult> results)
        {
            UiKit.OpenModalMask("圣殿祈愿揭晓", new Vector2(696f, 760f), out var body, () => { });
            int count = results.Count;

            if (count == 1)
            {
                var r = results[0];
                var hd = SrpgCatalog.Hero(r.Hero);
                var card = UiKit.InkCard(body, new Vector2(320f, 360f), new Vector2(0f, 45f), Theme.PaperWarm, "Single");
                UiKit.Icon(card, hd.Art, new Vector2(190f, 190f), new Vector2(0f, 36f));
                string tag = r.IsNew ? "★ 新英雄入队！" : $"已拥有 → 转化碎片 +{r.ShardsConverted}";
                UiKit.Label(card, $"{hd.Name} · {Theme.RarityLabel(hd.Rarity)}\n<size=18>{tag}</size>", 24, Theme.RarityColor(hd.Rarity), new Vector2(0f, -110f), new Vector2(290f, 66f), TextAnchor.MiddleCenter, true);
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    var r = results[i];
                    var hd = SrpgCatalog.Hero(r.Hero);
                    float cx = -244f + (i % 5) * 122f;
                    float cy = 128f - (i / 5) * 204f;
                    var card = UiKit.InkCard(body, new Vector2(114f, 184f), new Vector2(cx, cy), Theme.PaperWarm, "P_" + i);
                    var bar = UiKit.RawBox(card, new Vector2(104f, 24f), new Vector2(0f, 72f), Theme.RarityColor(hd.Rarity), ArtCache.Rounded, "B");
                    UiKit.Label(bar.transform, Theme.RarityLabel(hd.Rarity), 13, Theme.Paper, Vector2.zero, new Vector2(100f, 22f));
                    UiKit.Icon(card, hd.Art, new Vector2(82f, 82f), new Vector2(0f, 8f));
                    UiKit.Label(card, r.IsNew ? $"{hd.Name}\n<color=#D97706>NEW!</color>" : $"{hd.Name}\n+{r.ShardsConverted}片", 14, Theme.Ink, new Vector2(0f, -60f), new Vector2(108f, 44f), TextAnchor.MiddleCenter, true);
                }
            }

            UiKit.StickerBtn(body, "收入麾下", new Vector2(280f, 64f), new Vector2(0f, -245f), Theme.Primary, () => UiKit.Clear(UiKit.ModalRoot), 25);
        }

        public static void OpenPatrolModal(HubScreen hub)
        {
            var s = Profile.S;
            var p = SrpgMeta.CalcPatrolPreview(s, Profile.Now);
            UiKit.OpenModalMask("王城离线巡逻宝箱", new Vector2(640f, 540f), out var body, () => hub.Rebuild());
            UiKit.Icon(body, "ic_chest", new Vector2(116f, 116f), new Vector2(0f, 108f));
            UiKit.Label(body, $"已累计巡逻：{p.Hours} 小时（最高累积 8 小时）\n当前可领：金币 +{Mathf.Max(50, p.Gold)}   魂晶 +{Mathf.Max(8, p.Soul)}   宝箱 +{Mathf.Max(1, p.Boxes)}", 21, Theme.Ink, new Vector2(0f, -6f), new Vector2(560f, 90f));

            UiKit.StickerBtn(body, "直接领取", new Vector2(240f, 64f), new Vector2(-140f, -145f), Theme.Secondary, () =>
            {
                if (p.Gold <= 0) s.PatrolLastTs = Profile.Now - 1800;
                SrpgMeta.ClaimPatrol(s, Profile.Now, false);
                SrpgAudio.Play("sfx_coin");
                Profile.Save();
                UiKit.Clear(UiKit.ModalRoot);
                UiKit.Toast("已领取巡逻收益！");
                hub.Rebuild();
            }, 23);

            UiKit.StickerBtn(body, "双倍领取!", new Vector2(260f, 64f), new Vector2(140f, -145f), Theme.Primary, () =>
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
            }, 24);
        }

        public static void OpenSevenDayModal(HubScreen hub)
        {
            var s = Profile.S;
            UiKit.OpenModalMask("七日庆典赠礼", new Vector2(660f, 620f), out var body, () => hub.Rebuild());
            UiKit.Label(body, "次日登录送史诗铁骑【岚骑】，第 7 日直送传说统帅【罗莎】！", 20, Theme.Hex("9333EA"), new Vector2(0f, 198f), new Vector2(580f, 34f), TextAnchor.MiddleCenter, true);

            string[] rewards = { "130钻+1券", "史诗·岚骑", "190钻+3券", "220钻+宝箱", "250钻+秘典", "280钻+圣印", "传说·罗莎!" };
            for (int d = 1; d <= 7; d++)
            {
                float x = d <= 4 ? (-216f + (d - 1) * 144f) : (-144f + (d - 5) * 144f);
                float y = d <= 4 ? 76f : -66f;
                bool cur = d == s.SignDays && !s.SignClaimedToday;
                bool done = d < s.SignDays || (d == s.SignDays && s.SignClaimedToday);
                var box = UiKit.InkCard(body, new Vector2(132f, 118f), new Vector2(x, y), cur ? Theme.Primary : (done ? Theme.Hex("DCFCE7") : Theme.PaperWarm), "Day" + d);
                UiKit.Label(box, $"第 {d} 天\n<size=15>{rewards[d - 1]}</size>\n<size=14>{(done ? "已领" : cur ? "可领!" : "待领")}</size>", 18, Theme.Ink, Vector2.zero, new Vector2(124f, 108f));
            }

            UiKit.StickerBtn(body, s.SignClaimedToday ? "今日已领取" : "领取今日庆典礼", new Vector2(340f, 66f), new Vector2(0f, -198f), s.SignClaimedToday ? Theme.Secondary : Theme.Primary, () =>
            {
                if (SrpgMeta.ClaimSevenDay(s))
                {
                    SrpgAudio.Play("sfx_soul_gain");
                    Profile.Save();
                    UiKit.Toast("七日庆典奖励领取成功！");
                    OpenSevenDayModal(hub);
                }
            }, 24);
        }

        public static void OpenDailyModal(HubScreen hub)
        {
            var s = Profile.S;
            UiKit.OpenModalMask("每日活跃军令", new Vector2(660f, 700f), out var body, () => hub.Rebuild());
            (string Name, int Need, int Gem)[] tasks =
            {
                ("赢取 2 场战棋节点胜利", 2, 40),
                ("升级或升星英雄 1 次", 1, 30),
                ("进行圣殿祈愿 1 次", 1, 40),
                ("锻造军团战备 1 次", 1, 30),
                ("领取王城离线巡逻箱 1 次", 1, 40)
            };

            for (int i = 0; i < tasks.Length; i++)
            {
                var tk = tasks[i];
                int prog = s.DailyProg[i];
                bool done = prog >= tk.Need;
                bool claimed = s.DailyClaimed[i];

                var row = UiKit.InkCard(body, new Vector2(596f, 92f), new Vector2(0f, 198f - i * 104f), Theme.PaperWarm, "Task_" + i);
                UiKit.Label(row, $"{tk.Name} ({Mathf.Min(prog, tk.Need)}/{tk.Need})\n<color=#0284C7>奖励：星钻 +{tk.Gem}  金币 +120</color>", 18, Theme.Ink, new Vector2(-84f, 0f), new Vector2(390f, 68f), TextAnchor.MiddleLeft, true);

                int cap = i;
                UiKit.StickerBtn(row, claimed ? "已领" : (done ? "领取" : "前往"), new Vector2(138f, 48f), new Vector2(204f, 0f), (!claimed && done) ? Theme.Primary : Theme.Secondary, () =>
                {
                    if (!claimed && done)
                    {
                        s.DailyClaimed[cap] = true;
                        s.Gem += tk.Gem;
                        s.Gold += 120;
                        SrpgAudio.Play("sfx_soul_gain");
                        Profile.Save();
                        OpenDailyModal(hub);
                    }
                    else if (!done) UiKit.Clear(UiKit.ModalRoot);
                }, 19);
            }
        }

        public static void OpenRankModal(HubScreen hub)
        {
            var s = Profile.S;
            UiKit.OpenModalMask("战区纹章荣耀榜", new Vector2(676f, 760f), out var body, () => hub.Rebuild());

            var honor = SrpgMeta.HonorTitle(RankService.MyRank, SrpgMeta.TotalStarsEarned(s), SrpgMeta.CalcTotalPower(s));
            UiKit.Label(body, $"我的称号：【{honor.Title}】  |  总星数：{SrpgMeta.TotalStarsEarned(s)}★  |  战力：{SrpgMeta.CalcTotalPower(s)}", 19, Theme.Ink, new Vector2(0f, 272f), new Vector2(616f, 34f), TextAnchor.MiddleCenter, true);

            var listBox = UiKit.MakeRect(body, "Rows");
            listBox.sizeDelta = new Vector2(616f, 440f);
            listBox.anchoredPosition = new Vector2(0f, 22f);

            hub.StartCoroutine(RankService.SubmitAndFetch(hub, "power", () =>
            {
                if (listBox == null) return;
                UiKit.Clear(listBox);
                int cnt = Mathf.Min(5, RankService.CachedRows.Count);
                for (int i = 0; i < cnt; i++)
                {
                    var r = RankService.CachedRows[i];
                    var row = UiKit.InkCard(listBox, new Vector2(604f, 78f), new Vector2(0f, 168f - i * 84f), r.me ? Theme.Hex("FEF3C7") : Theme.PaperWarm, "R" + i);
                    UiKit.Label(row, $"#{i + 1}  {r.name}", 21, Theme.Ink, new Vector2(-148f, 0f), new Vector2(260f, 40f), TextAnchor.MiddleLeft, true);
                    UiKit.Label(row, $"{r.stars}★  |  战力 {r.power}", 19, Theme.TextDark, new Vector2(130f, 0f), new Vector2(260f, 40f), TextAnchor.MiddleRight, true);
                }
            }));

            UiKit.StickerBtn(body, s.RankLikesToday >= 3 ? "今日已点赞领钻" : $"全服点赞领星钻 ({s.RankLikesToday}/3)", new Vector2(360f, 60f), new Vector2(0f, -252f), s.RankLikesToday < 3 ? Theme.Primary : Theme.Secondary, () =>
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
            }, 21);
        }

        public static void OpenGmModal(HubScreen hub)
        {
            var s = Profile.S;
            UiKit.OpenModalMask("开发者 GM 调试台", new Vector2(640f, 600f), out var body, () => hub.Rebuild());

            UiKit.StickerBtn(body, "一键发海量资源 (+5000钻/魂晶/金)", new Vector2(480f, 62f), new Vector2(0f, 145f), Theme.Primary, () =>
            {
                s.Gold += 20000; s.Soul += 2000; s.Gem += 5000; s.Scroll += 20;
                s.Iron += 500; s.TomePage += 60; s.EquipBoxes += 10; s.Stamina = 99;
                Profile.Save();
                UiKit.Toast("已注入测试养成资源！");
                hub.Rebuild();
            }, 21);

            UiKit.StickerBtn(body, "解锁全部 20 位英雄 & 赠送碎片", new Vector2(480f, 62f), new Vector2(0f, 55f), Theme.Success, () =>
            {
                for (int i = 0; i < SrpgCatalog.HeroCount; i++)
                {
                    if (s.HeroStar[i] <= 0) { s.HeroStar[i] = 1; s.HeroLv[i] = 1; }
                    s.HeroShards[i] += 30;
                }
                Profile.Save();
                UiKit.Toast("全 20 位战棋英雄已解锁！");
                hub.Rebuild();
            }, 21);

            UiKit.StickerBtn(body, "解锁全部 8 章 × 三难度关卡", new Vector2(480f, 62f), new Vector2(0f, -35f), Theme.Secondary, () =>
            {
                s.ClearedChapterByDiff[0] = 8;
                s.ClearedChapterByDiff[1] = 8;
                s.ClearedChapterByDiff[2] = 8;
                for (int i = 0; i < s.ChapterStars.Length; i++) s.ChapterStars[i] = 3;
                Profile.Save();
                UiKit.Toast("全部 8 章普通/精英/噩梦与扫荡已开启！");
                hub.Rebuild();
            }, 21);

            UiKit.StickerBtn(body, "清空重置本地存档（回到新手）", new Vector2(480f, 62f), new Vector2(0f, -135f), Theme.Danger, () =>
            {
                Profile.ResetSave();
                UiKit.Clear(UiKit.ModalRoot);
                UiKit.Toast("存档已重置为初始状态");
                hub.Rebuild();
            }, 21);
        }
    }
}
