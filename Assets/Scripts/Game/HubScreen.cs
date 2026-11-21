using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Wujin.Sim;

namespace Wujin
{
    /// <summary>
    /// 《无尽纹章》王城 5-Tab 主界面（严格采用 mvpTheme 米白纸卡 + 冷蓝灰底框 + 粗黑墨边视觉体系）：
    /// 底部 5 大导航：【招募】 / 【英雄】 / 【出征】 / 【战备】 / 【试炼】。
    /// </summary>
    public sealed class HubScreen : MonoBehaviour
    {
        RectTransform _root, _topBar, _pageArea, _tabBar;
        int _tab = 2; // 默认【出征】
        int _heroFilterClass = -1;
        int _heroPage = 0;
        int _gearSubTab = 0; // 0=锻造开箱, 1=24孔圣印, 2=誓约战旗, 3=战术学院
        int _selectedSocket = 0;
        int _trialSubTab = 0; // 0=挑战副本, 1=魔物图鉴, 2=地形图鉴
        int _codexPage = 0;
        float _secTick;

        Action _onEnterCampaign;
        Action<BattleMode> _onEnterTrial;

        public static HubScreen Open(Transform parent, Action onEnterCampaign, Action<BattleMode> onEnterTrial)
        {
            var go = new GameObject("HubScreen");
            var h = go.AddComponent<HubScreen>();
            h._onEnterCampaign = onEnterCampaign;
            h._onEnterTrial = onEnterTrial;
            h._root = UiKit.MakeRect(parent, "Hub");
            UiKit.Stretch(h._root);
            SrpgAudio.PlayBgm("hub");
            h.Rebuild();
            return h;
        }

        void Update()
        {
            _secTick += Time.unscaledDeltaTime;
            if (_secTick >= 1f)
            {
                _secTick = 0f;
                Profile.Tick();
            }
        }

        public void Rebuild()
        {
            UiKit.Clear(_root);
            var s = Profile.S;
            SrpgMeta.Normalize(s);

            // 背景按当前页签切换：招募用圣殿底图，其余用清爽原版草地树冠底图
            string bgKey = _tab == 0 ? "recruit_bg" : ("battle_ch" + Mathf.Clamp(s.SelectedChapter, 1, 8));
            UiKit.CoverBg(_root, bgKey, Theme.MeadowBg);

            float topPad = UiKit.SafeTopPad();
            float botPad = UiKit.SafeBottomPad();

            // 1. 顶部资源与快捷功能栏
            _topBar = UiKit.MakeRect(_root, "TopBar");
            _topBar.anchorMin = new Vector2(0f, 1f);
            _topBar.anchorMax = new Vector2(1f, 1f);
            _topBar.pivot = new Vector2(0.5f, 1f);
            _topBar.sizeDelta = new Vector2(0f, 152f);
            _topBar.anchoredPosition = new Vector2(0f, -topPad);
            BuildTopHeader(s);

            // 2. 中部主内容区
            _pageArea = UiKit.MakeRect(_root, "PageArea");
            UiKit.Stretch(_pageArea, 0f, 128f + botPad, 0f, 156f + topPad);
            switch (_tab)
            {
                case 0: BuildRecruitTab(s); break;
                case 1: BuildRosterTab(s); break;
                case 2: BuildAdventureTab(s); break;
                case 3: BuildWarGearTab(s); break;
                case 4: BuildTrialsTab(s); break;
            }

            // 3. 底部 mvpTheme 冷蓝灰 5-Tab 导航栏
            _tabBar = UiKit.MakeRect(_root, "TabBar");
            _tabBar.anchorMin = new Vector2(0f, 0f);
            _tabBar.anchorMax = new Vector2(1f, 0f);
            _tabBar.pivot = new Vector2(0.5f, 0f);
            _tabBar.sizeDelta = new Vector2(0f, 122f + botPad);
            _tabBar.anchoredPosition = Vector2.zero;
            BuildBottomTabBar(botPad);
        }

        void BuildTopHeader(SaveData s)
        {
            var bar = UiKit.InkCard(_topBar, new Vector2(722f, 68f), new Vector2(0f, -38f), Theme.Panel, "ResBar");
            ResPill(bar, "ic_gold", FormatNum(s.Gold), new Vector2(-264f, 0f), Theme.Gold);
            ResPill(bar, "ic_soul", FormatNum(s.Soul), new Vector2(-92f, 0f), Theme.SoulLight);
            ResPill(bar, "ic_gem", FormatNum(s.Gem), new Vector2(82f, 0f), Theme.Gem);

            var stamPill = UiKit.InkCard(bar, new Vector2(158f, 46f), new Vector2(262f, 0f), Theme.PanelDark, "Stam");
            UiKit.Label(stamPill, $"体力 {s.Stamina}/{SrpgMeta.StaminaMax}", 17, Theme.Paper, new Vector2(-14f, 0f), new Vector2(120f, 36f), TextAnchor.MiddleCenter, true);
            UiKit.StickerBtn(stamPill, "+", new Vector2(34f, 34f), new Vector2(56f, 0f), Theme.AdTeal, () =>
            {
                Profile.WatchRewardedAd("add_stamina", () =>
                {
                    s.Stamina += 25;
                    Profile.Save();
                    UiKit.Toast("已补充 25 点出征体力！");
                    Rebuild();
                });
            }, 22);

            // 第二排：总战力徽章 + 巡逻箱 / 七日礼 / 日常 / 战区榜 / GM
            var row2 = UiKit.MakeRect(_topBar, "QuickRow");
            row2.anchoredPosition = new Vector2(0f, -110f);
            row2.sizeDelta = new Vector2(722f, 58f);

            var pwr = UiKit.InkCard(row2, new Vector2(204f, 48f), new Vector2(-258f, 0f), Theme.Paper, "Power");
            UiKit.Label(pwr, $"军团战力 {SrpgMeta.CalcTotalPower(s)}", 19, Theme.Ink, Vector2.zero, new Vector2(194f, 40f), TextAnchor.MiddleCenter, true);

            var pat = SrpgMeta.CalcPatrolPreview(s, Profile.Now);
            UiKit.StickerBtn(row2, pat.Hours >= 1 ? $"巡逻({pat.Hours}h)!" : "巡逻箱", new Vector2(120f, 46f), new Vector2(-84f, 0f), pat.Hours >= 1 ? Theme.Primary : Theme.Secondary, () => HubModals.OpenPatrolModal(this), 18);
            UiKit.StickerBtn(row2, !s.SignClaimedToday ? "七日礼!" : "七日礼", new Vector2(110f, 46f), new Vector2(40f, 0f), !s.SignClaimedToday ? Theme.Primary : Theme.Secondary, () => HubModals.OpenSevenDayModal(this), 18);
            UiKit.StickerBtn(row2, "日常", new Vector2(88f, 46f), new Vector2(148f, 0f), Theme.Secondary, () => HubModals.OpenDailyModal(this), 18);
            UiKit.StickerBtn(row2, "排行", new Vector2(88f, 46f), new Vector2(244f, 0f), Theme.Secondary, () => HubModals.OpenRankModal(this), 18);
            UiKit.StickerBtn(row2, "GM", new Vector2(64f, 46f), new Vector2(328f, 0f), Theme.PanelDark, () => HubModals.OpenGmModal(this), 17);
        }

        static void ResPill(Transform parent, string icon, string val, Vector2 pos, Color txtCol)
        {
            var pill = UiKit.InkCard(parent, new Vector2(162f, 46f), pos, Theme.PanelDark, "Pill_" + icon);
            UiKit.Icon(pill, icon, new Vector2(34f, 34f), new Vector2(-56f, 0f));
            UiKit.Label(pill, val, 20, txtCol, new Vector2(14f, 0f), new Vector2(112f, 38f), TextAnchor.MiddleCenter, true, true);
        }

        // ==================== Tab 0: 圣殿祈愿招募 + 心愿单 + 半价碎片店 ====================

        void BuildRecruitTab(SaveData s)
        {
            var topCard = UiKit.InkCard(_pageArea, new Vector2(704f, 470f), new Vector2(0f, 205f), Theme.Panel.WithA(0.94f), "RecruitMain");
            UiKit.Label(topCard, "圣殿纹章祈愿", 32, Theme.Primary, new Vector2(0f, 196f), new Vector2(420f, 44f), TextAnchor.MiddleCenter, true, true);

            int pityCap = s.FirstLegendGot ? SrpgBalance.Current.NormalLegendPity : SrpgBalance.Current.FirstLegendPity;
            int leftPity = Mathf.Max(1, pityCap - s.PityCount);
            string pityNote = s.FirstLegendGot
                ? $"再祈愿 {leftPity} 次必得【传说英雄】  |  祈愿券：{s.Scroll}"
                : $"★新手破冰福利：再祈愿 {leftPity} 次必得首张【传说英雄】！ | 祈愿券：{s.Scroll}";
            UiKit.Label(topCard, pityNote, 19, Theme.Paper, new Vector2(0f, 152f), new Vector2(660f, 32f), TextAnchor.MiddleCenter, true);

            // 心愿传说英雄选择展示
            var wishDef = SrpgCatalog.Hero((HeroId)Mathf.Clamp(s.WishHero, 14, 19));
            var wishCard = UiKit.InkCard(topCard, new Vector2(648f, 178f), new Vector2(0f, 34f), Theme.Paper, "WishBox");
            UiKit.Icon(wishCard, wishDef.Art, new Vector2(138f, 138f), new Vector2(-232f, 0f));
            UiKit.Label(wishCard, $"当前心愿传说：{wishDef.Name}（{wishDef.Title}）", 23, Theme.Ink, new Vector2(42f, 48f), new Vector2(410f, 34f), TextAnchor.MiddleLeft, true);
            UiKit.Label(wishCard, $"出橙时 55% 概率定向命中！\n奥义：{wishDef.UltDesc}", 17, Theme.TextMuted, new Vector2(42f, -4f), new Vector2(410f, 68f), TextAnchor.MiddleLeft, false);
            UiKit.StickerBtn(wishCard, "切换心愿", new Vector2(148f, 44f), new Vector2(228f, -54f), Theme.Secondary, () =>
            {
                s.WishHero = s.WishHero >= 19 ? 14 : s.WishHero + 1;
                Profile.Save();
                Rebuild();
            }, 19);

            // 免费/激励单抽 + 祈愿1次 + 祈愿10次
            UiKit.StickerBtn(topCard, s.FreePullToday > 0 ? "今日免费祈愿" : "视频免费祈愿", new Vector2(198f, 68f), new Vector2(-222f, -138f), Theme.AdTeal, () =>
            {
                if (s.FreePullToday > 0)
                {
                    DoRecruit(1, true);
                }
                else
                {
                    Profile.WatchRewardedAd("free_recruit", () => DoRecruit(1, true));
                }
            }, 21);

            string oneLabel = s.Scroll >= 1 ? "祈愿1次 (1券)" : $"祈愿1次 ({SrpgBalance.Current.SinglePullGem}钻)";
            UiKit.StickerBtn(topCard, oneLabel, new Vector2(198f, 68f), new Vector2(-4f, -138f), Theme.Secondary, () => DoRecruit(1, false), 20);

            string tenLabel = s.Scroll >= 10 ? "十连祈愿 (10券)" : $"十连祈愿 ({SrpgBalance.Current.TenPullGem}钻)";
            UiKit.StickerBtn(topCard, tenLabel, new Vector2(222f, 68f), new Vector2(218f, -138f), Theme.Primary, () => DoRecruit(10, false), 21);

            // 下半区：祈愿积分半价碎片兑换店
            var shopShell = UiKit.InkCard(_pageArea, new Vector2(704f, 380f), new Vector2(0f, -245f), Theme.Paper, "CreditShop");
            UiKit.Label(shopShell, $"圣殿信物工坊（当前积分：{s.RecruitCredits} · 每周前15片半价）", 21, Theme.Ink, new Vector2(0f, 156f), new Vector2(650f, 32f), TextAnchor.MiddleCenter, true);

            var owned = new List<HeroId>();
            for (int i = 0; i < SrpgCatalog.HeroCount; i++)
                if (s.HeroStar[i] > 0) owned.Add((HeroId)i);

            int cnt = Mathf.Min(6, owned.Count);
            for (int i = 0; i < cnt; i++)
            {
                var h = owned[i];
                var hd = SrpgCatalog.Hero(h);
                float ox = -216f + (i % 3) * 216f;
                float oy = i < 3 ? 52f : -92f;
                var item = UiKit.InkCard(shopShell, new Vector2(202f, 132f), new Vector2(ox, oy), Theme.PaperWarm, "Ex_" + h);
                UiKit.Icon(item, hd.Art, new Vector2(64f, 64f), new Vector2(-56f, 14f));
                int unitPrice = SrpgMeta.ShardCreditPrice(s, h);
                UiKit.Label(item, $"{hd.Name}碎片×5\n<size=15>拥有:{s.HeroShards[(int)h]}</size>", 17, Theme.Ink, new Vector2(28f, 18f), new Vector2(118f, 52f), TextAnchor.MiddleLeft, true);

                var capH = h;
                UiKit.StickerBtn(item, $"{unitPrice * 5}积分", new Vector2(158f, 38f), new Vector2(0f, -40f), Theme.Primary, () =>
                {
                    if (SrpgMeta.ExchangeShardWithCredits(s, capH, 5))
                    {
                        SrpgAudio.Play("sfx_buy");
                        Profile.Save();
                        UiKit.Toast($"兑换成功：{hd.Name}碎片 +5！");
                        Rebuild();
                    }
                    else UiKit.Toast("祈愿积分不足，祈愿抽卡可获积分");
                }, 17);
            }
        }

        void DoRecruit(int count, bool free)
        {
            var res = SrpgMeta.Recruit(Profile.S, count, free, new Wujin.Sim.Rng(Environment.TickCount));
            if (res.Count == 0)
            {
                UiKit.Toast("祈愿券或星钻不足！通关章节、图鉴与七日礼可领大量星钻");
                return;
            }
            SrpgAudio.Play("sfx_reveal");
            Profile.Save();
            Rebuild();
            HubModals.OpenPullResultsModal(res);
        }

        // ==================== Tab 1: 20 英雄名册、升星突破与无损重置 ====================

        void BuildRosterTab(SaveData s)
        {
            var shell = UiKit.InkCard(_pageArea, new Vector2(708f, 880f), Vector2.zero, Theme.Paper, "RosterPaper");
            UiKit.Label(shell, $"我的战棋名册（上阵编队 {s.Squad.Count}/{SrpgMeta.MaxDeployCap(s)} 人）", 24, Theme.Ink, new Vector2(-110f, 404f), new Vector2(440f, 36f), TextAnchor.MiddleLeft, true);

            // 职业筛选条
            string[] filters = { "全部", "剑士", "弓手", "盾卫", "骑兵", "法师", "辅助" };
            for (int i = 0; i < filters.Length; i++)
            {
                int fVal = i - 1;
                bool on = _heroFilterClass == fVal;
                int cap = fVal;
                UiKit.StickerBtn(shell, filters[i], new Vector2(90f, 40f), new Vector2(-294f + i * 98f, 352f), on ? Theme.Primary : Theme.Secondary, () =>
                {
                    _heroFilterClass = cap;
                    _heroPage = 0;
                    Rebuild();
                }, 17);
            }

            var filtered = new List<HeroDef>();
            foreach (var h in SrpgCatalog.Heroes)
            {
                if (_heroFilterClass < 0) filtered.Add(h);
                else if (_heroFilterClass == 5 && (h.Class == UnitClass.Healer || h.Class == UnitClass.Bard || h.Class == UnitClass.Flyer)) filtered.Add(h);
                else if ((int)h.Class == _heroFilterClass) filtered.Add(h);
            }

            // 已拥有排前面，再按品阶降序
            filtered.Sort((a, b) =>
            {
                int oa = s.HeroStar[(int)a.Id] > 0 ? 1 : 0;
                int ob = s.HeroStar[(int)b.Id] > 0 ? 1 : 0;
                if (oa != ob) return ob.CompareTo(oa);
                if (a.Rarity != b.Rarity) return b.Rarity.CompareTo(a.Rarity);
                return a.Id.CompareTo(b.Id);
            });

            int perPage = 9;
            int maxPage = Mathf.Max(0, (filtered.Count - 1) / perPage);
            _heroPage = Mathf.Clamp(_heroPage, 0, maxPage);
            int start = _heroPage * perPage;

            for (int slot = 0; slot < perPage && start + slot < filtered.Count; slot++)
            {
                var hd = filtered[start + slot];
                int idx = (int)hd.Id;
                bool owned = s.HeroStar[idx] > 0;
                bool inSquad = s.Squad.Contains(idx);

                float cx = -216f + (slot % 3) * 216f;
                float cy = 196f - (slot / 3) * 218f;
                var card = UiKit.InkCard(shell, new Vector2(204f, 204f), new Vector2(cx, cy), owned ? Theme.PaperWarm : Theme.Hex("E5E7EB"), "Hero_" + hd.Id);

                // 顶部职业与品质彩条
                var topBand = UiKit.RawBox(card, new Vector2(194f, 28f), new Vector2(0f, 82f), Theme.RarityColor(hd.Rarity), ArtCache.Rounded, "Band");
                UiKit.Label(topBand.transform, $"{SrpgCatalog.ClassName(hd.Class)} · {Theme.RarityLabel(hd.Rarity)}", 15, Theme.Paper, Vector2.zero, new Vector2(188f, 26f));

                UiKit.Icon(card, hd.Art, new Vector2(108f, 108f), new Vector2(0f, 12f), owned ? Color.white : new Color(0.32f, 0.35f, 0.40f, 0.85f));

                if (inSquad)
                {
                    var sq = UiKit.RawBox(card, new Vector2(56f, 24f), new Vector2(64f, 52f), Theme.Success, ArtCache.Rounded, "Sq");
                    UiKit.Label(sq.transform, "出战", 14, Theme.Paper, Vector2.zero, new Vector2(54f, 22f));
                }

                string botLine = owned
                    ? $"{hd.Name} Lv.{s.HeroLv[idx]} {new string('★', s.HeroStar[idx])}"
                    : $"{hd.Name} (碎片 {s.HeroShards[idx]}/10)";
                UiKit.Label(card, botLine, 16, Theme.Ink, new Vector2(0f, -66f), new Vector2(194f, 26f), TextAnchor.MiddleCenter, true);

                var capHero = hd.Id;
                UiKit.TapArea(card, () => HubModals.OpenHeroDetailModal(this, capHero));
            }

            if (maxPage > 0)
            {
                UiKit.StickerBtn(shell, "上一页", new Vector2(140f, 46f), new Vector2(-140f, -396f), Theme.Secondary, () => { _heroPage = Mathf.Max(0, _heroPage - 1); Rebuild(); }, 19);
                UiKit.Label(shell, $"{_heroPage + 1} / {maxPage + 1}", 20, Theme.Ink, new Vector2(0f, -396f), new Vector2(100f, 36f));
                UiKit.StickerBtn(shell, "下一页", new Vector2(140f, 46f), new Vector2(140f, -396f), Theme.Secondary, () => { _heroPage = Mathf.Min(maxPage, _heroPage + 1); Rebuild(); }, 19);
            }
        }

        // ==================== Tab 2: 8 章大地图出征、三阶难度与节点预览 ====================

        void BuildAdventureTab(SaveData s)
        {
            int chIdx = Mathf.Clamp(s.SelectedChapter, 1, SrpgCatalog.ChapterCount);
            var diff = (Difficulty)Mathf.Clamp(s.SelectedDiff, 0, 2);
            var ch = SrpgCatalog.Chapter(chIdx);

            // 章节大卡片（高度还原并升级原版 06_adventure.jpg 构图！）
            var mainCard = UiKit.InkCard(_pageArea, new Vector2(676f, 540f), new Vector2(0f, 150f), Theme.Panel, "ChapterCard");

            // 章节地图预览窗
            var artFrame = UiKit.InkCard(mainCard, new Vector2(636f, 224f), new Vector2(0f, 118f), Theme.Hex(ch.GroundHex), "ArtFrame");
            artFrame.gameObject.AddComponent<RectMask2D>();
            var mapPreview = UiKit.Icon(artFrame, ch.BattleBg, new Vector2(640f, 640f), Vector2.zero);
            mapPreview.preserveAspect = true;

            // 顶部悬浮章节铭牌
            var plaque = UiKit.InkCard(mainCard, new Vector2(360f, 62f), new Vector2(0f, 258f), Theme.PanelDark, "Plaque");
            UiKit.Label(plaque, ch.Name, 28, Theme.Paper, Vector2.zero, new Vector2(340f, 54f), TextAnchor.MiddleCenter, true, true);

            // 左右翻章箭头按钮
            UiKit.StickerBtn(_pageArea, "◀", new Vector2(64f, 64f), new Vector2(-334f, 180f), Theme.PanelDark, () =>
            {
                s.SelectedChapter = chIdx <= 1 ? SrpgCatalog.ChapterCount : chIdx - 1;
                Profile.Save();
                Rebuild();
            }, 26);

            UiKit.StickerBtn(_pageArea, "▶", new Vector2(64f, 64f), new Vector2(334f, 180f), Theme.PanelDark, () =>
            {
                s.SelectedChapter = chIdx >= SrpgCatalog.ChapterCount ? 1 : chIdx + 1;
                Profile.Save();
                Rebuild();
            }, 26);

            // 普通 / 精英 / 噩梦三难度切换
            string[] diffNames = { "普通模式", "精英模式", "噩梦模式" };
            for (int d = 0; d < 3; d++)
            {
                bool on = (int)diff == d;
                int capD = d;
                UiKit.StickerBtn(mainCard, diffNames[d], new Vector2(186f, 44f), new Vector2(-204f + d * 204f, -24f), on ? Theme.Primary : Theme.Secondary, () =>
                {
                    s.SelectedDiff = capD;
                    Profile.Save();
                    Rebuild();
                }, 19);
            }

            // 出战小队预览小人 + 章节战术说明 + 星级进度
            int stars = SrpgMeta.GetChapterStars(s, chIdx, diff);
            string starStr = new string('★', stars) + new string('☆', 3 - stars);
            UiKit.Label(mainCard, $"{starStr}   {ch.Subtitle}", 20, Theme.Paper, new Vector2(0f, -86f), new Vector2(620f, 52f));

            string rewardLine = $"首通奖励：魂晶 +{ch.FirstClearSoul}  ·  星钻 +{ch.FirstClearGem}  ·  战备宝箱 +3";
            if (diff == Difficulty.Normal && ch.UnlockHero.HasValue && !SrpgMeta.IsOwned(s, ch.UnlockHero.Value))
                rewardLine += $"  ·  解锁英雄【{SrpgCatalog.Hero(ch.UnlockHero.Value).Name}】";
            UiKit.Label(mainCard, rewardLine, 18, Theme.SoulLight, new Vector2(0f, -138f), new Vector2(626f, 34f), TextAnchor.MiddleCenter, true);

            // 当前编队小人站台展示
            float sx = -(s.Squad.Count - 1) * 44f;
            for (int i = 0; i < s.Squad.Count; i++)
            {
                var hd = SrpgCatalog.Hero((HeroId)s.Squad[i]);
                UiKit.Icon(mainCard, hd.Art, new Vector2(68f, 68f), new Vector2(sx + i * 88f, -206f));
            }

            // 章节 7 节点路线预览条
            var nodeBar = UiKit.InkCard(_pageArea, new Vector2(676f, 94f), new Vector2(0f, -184f), Theme.PanelDark, "NodesBar");
            bool hasActiveThisCh = s.Run != null && s.Run.Active && s.Run.Chapter == chIdx && s.Run.Diff == (int)diff;
            float stepX = 580f / Mathf.Max(1, ch.Nodes.Length - 1);
            for (int i = 0; i < ch.Nodes.Length; i++)
            {
                float nx = -290f + i * stepX;
                bool cur = hasActiveThisCh && s.Run.NodeIndex == i;
                bool done = hasActiveThisCh && i < s.Run.NodeIndex;
                Color c = cur ? Theme.Primary : done ? Theme.Success : Theme.Secondary;
                var nBox = UiKit.InkCard(nodeBar, new Vector2(72f, 52f), new Vector2(nx, 6f), c, "N" + i);
                string label = ch.Nodes[i].Kind == NodeKind.Boss ? "BOSS"
                    : ch.Nodes[i].Kind == NodeKind.Elite ? "精英"
                    : ch.Nodes[i].Kind == NodeKind.CampShop ? "补给"
                    : ch.Nodes[i].Kind == NodeKind.SpringEvent ? "圣泉"
                    : $"{i + 1}";
                UiKit.Label(nBox, label, 16, cur ? Theme.Ink : Theme.Paper, Vector2.zero, new Vector2(68f, 44f), TextAnchor.MiddleCenter, true);
            }

            // 出征 / 继续征战 / 三星扫荡主按钮
            bool unlocked = SrpgMeta.IsChapterUnlocked(s, chIdx, diff);
            if (s.Run != null && s.Run.Active)
            {
                var runCh = SrpgCatalog.Chapter(s.Run.Chapter);
                UiKit.StickerBtn(_pageArea, $"继续征战（{runCh.Name.Substring(0, 3)} 节点 {s.Run.NodeIndex + 1}/{runCh.Nodes.Length}）", new Vector2(456f, 78f), new Vector2(-104f, -318f), Theme.Primary, () =>
                {
                    _onEnterCampaign?.Invoke();
                }, 23);

                UiKit.StickerBtn(_pageArea, "放弃重开", new Vector2(194f, 78f), new Vector2(236f, -318f), Theme.Danger, () =>
                {
                    s.Run.Active = false;
                    Profile.Save();
                    Rebuild();
                }, 22);
            }
            else if (!unlocked)
            {
                UiKit.StickerBtn(_pageArea, "需先通关前置章节/难度解锁", new Vector2(560f, 78f), new Vector2(0f, -318f), Theme.Secondary, () =>
                {
                    UiKit.Toast("请先通关上一章或前置难度以解锁本区域！");
                }, 24);
            }
            else
            {
                bool canSweep = stars >= 3;
                float mainW = canSweep ? 430f : 580f;
                float mainX = canSweep ? -116f : 0f;
                UiKit.StickerBtn(_pageArea, $"开始出征 (-{SrpgMeta.BattleStaminaCost}体力)", new Vector2(mainW, 78f), new Vector2(mainX, -318f), Theme.Primary, () =>
                {
                    if (SrpgMeta.StartChapterRun(s, chIdx, diff, new Wujin.Sim.Rng(Environment.TickCount)))
                    {
                        Profile.Save();
                        _onEnterCampaign?.Invoke();
                    }
                    else UiKit.Toast("体力不足！点击顶栏体力 [+] 可立即补充");
                }, 27);

                if (canSweep)
                {
                    UiKit.StickerBtn(_pageArea, "三星扫荡", new Vector2(214f, 78f), new Vector2(222f, -318f), Theme.AdTeal, () =>
                    {
                        var sum = SrpgMeta.SweepChapter(s, chIdx, diff, new Wujin.Sim.Rng(Environment.TickCount));
                        if (sum.ChapterFinished)
                        {
                            SrpgAudio.Play("sfx_sweep");
                            Profile.Save();
                            UiKit.Toast($"扫荡完成！金币+{sum.GoldGain} 魂晶+{sum.SoulGain} 宝箱+{sum.BoxesGain}");
                            Rebuild();
                        }
                        else UiKit.Toast("体力不足，无法扫荡");
                    }, 24);
                }
            }
        }

        // ==================== Tab 3: 军团战备（6槽锻造开箱 / 24孔圣印 / 誓约战旗 / 皇家学院） ====================

        void BuildWarGearTab(SaveData s)
        {
            var shell = UiKit.InkCard(_pageArea, new Vector2(708f, 880f), Vector2.zero, Theme.Paper, "WarGearShell");

            string[] subs = { "战备与开箱", "24孔圣印", "誓约战旗", "战术学院" };
            for (int i = 0; i < 4; i++)
            {
                bool on = _gearSubTab == i;
                int cap = i;
                UiKit.StickerBtn(shell, subs[i], new Vector2(162f, 48f), new Vector2(-249f + i * 166f, 396f), on ? Theme.Primary : Theme.Secondary, () =>
                {
                    _gearSubTab = cap;
                    Rebuild();
                }, 20);
            }

            var content = UiKit.MakeRect(shell, "SubContent");
            content.sizeDelta = new Vector2(676f, 770f);
            content.anchoredPosition = new Vector2(0f, -32f);

            switch (_gearSubTab)
            {
                case 0: BuildForgeAndChestSub(content, s); break;
                case 1: BuildSealsSub(content, s); break;
                case 2: BuildBannerSub(content, s); break;
                case 3: BuildAcademySub(content, s); break;
            }
        }

        void BuildForgeAndChestSub(RectTransform root, SaveData s)
        {
            UiKit.Label(root, $"锻造铁矿：{s.Iron}   |   强化上限：Lv.{SrpgMeta.ForgeCap(s)}", 19, Theme.TextMuted, new Vector2(0f, 356f), new Vector2(620f, 28f));

            // 6 槽军团战备网格
            for (int i = 0; i < 6; i++)
            {
                float gx = -212f + (i % 3) * 212f;
                float gy = 228f - (i / 3) * 192f;
                var eq = s.EquippedGears[i];
                int r = eq != null && eq.Rarity > 0 ? eq.Rarity : 1;
                var card = UiKit.InkCard(root, new Vector2(202f, 178f), new Vector2(gx, gy), Theme.PaperWarm, "Slot_" + i);

                var tag = UiKit.RawBox(card, new Vector2(190f, 26f), new Vector2(0f, 68f), Theme.RarityColorInt(r), ArtCache.Rounded, "T");
                UiKit.Label(tag.transform, $"{SrpgMeta.EquipSlotNames[i]} · +{s.GearForgeLv[i]}", 15, Theme.Paper, Vector2.zero, new Vector2(186f, 24f));

                UiKit.Icon(card, SrpgMeta.EquipSlotIcons[i], new Vector2(68f, 68f), new Vector2(-52f, 6f));
                string eqDesc = eq != null && eq.Rarity > 0
                    ? $"{Theme.GearRarityLabel(eq.Rarity)}\n主属性+{eq.MainPct * 100f:0.#}%"
                    : "未穿戴\n开箱获取";
                UiKit.Label(card, eqDesc, 15, Theme.Ink, new Vector2(36f, 8f), new Vector2(110f, 56f), TextAnchor.MiddleLeft, true);

                int lv = s.GearForgeLv[i];
                int capSlot = i;
                UiKit.StickerBtn(card, $"锻造 ({SrpgMeta.ForgeIronCost(lv)}矿)", new Vector2(174f, 38f), new Vector2(0f, -60f), Theme.Secondary, () =>
                {
                    if (SrpgMeta.ForgeGearSlot(s, capSlot))
                    {
                        SrpgAudio.Play("sfx_levelup");
                        Profile.Save();
                        Rebuild();
                    }
                    else UiKit.Toast("铁矿/金币不足或已达当前章节强化上限");
                }, 16);
            }

            // 底部战备宝箱开箱对比台
            var chestBox = UiKit.InkCard(root, new Vector2(648f, 268f), new Vector2(0f, -222f), Theme.Panel, "ChestStage");
            if (s.HasPendingGear && s.PendingGear != null)
            {
                var pg = s.PendingGear;
                var cur = s.EquippedGears[pg.Slot];
                string curInfo = cur != null && cur.Rarity > 0 ? $"当前：{Theme.GearRarityLabel(cur.Rarity)} +{cur.MainPct * 100f:0.1}%" : "当前：空槽";
                string newInfo = $"新开出：【{Theme.GearRarityLabel(pg.Rarity)}·{SrpgMeta.EquipSlotNames[pg.Slot]}】 主属性+{pg.MainPct * 100f:0.1}%  ({SrpgMeta.SealStatText((SealStat)pg.SubKind, pg.SubVal)})";

                UiKit.Icon(chestBox, SrpgMeta.EquipSlotIcons[pg.Slot], new Vector2(92f, 92f), new Vector2(-248f, 32f));
                UiKit.Label(chestBox, newInfo, 20, Theme.Primary, new Vector2(42f, 58f), new Vector2(460f, 56f), TextAnchor.MiddleLeft, true);
                UiKit.Label(chestBox, curInfo, 18, Theme.Paper, new Vector2(42f, 6f), new Vector2(460f, 32f), TextAnchor.MiddleLeft, false);

                UiKit.StickerBtn(chestBox, "熔炼换铁矿", new Vector2(230f, 58f), new Vector2(-130f, -78f), Theme.Danger, () =>
                {
                    SrpgMeta.MeltPendingGear(s);
                    Profile.Save();
                    Rebuild();
                }, 22);

                UiKit.StickerBtn(chestBox, "穿戴替换 ↑", new Vector2(270f, 58f), new Vector2(150f, -78f), Theme.Primary, () =>
                {
                    SrpgAudio.Play("sfx_equip");
                    SrpgMeta.AcceptPendingGear(s);
                    Profile.Save();
                    Rebuild();
                }, 23);
            }
            else
            {
                UiKit.Icon(chestBox, "ic_chest", new Vector2(108f, 108f), new Vector2(-220f, 18f));
                UiKit.Label(chestBox, $"军团战备宝箱 Lv.{s.ChestLevel}（剩余：{s.EquipBoxes} 个）\n开启必出 6 部位高阶词条战备，淘汰旧装熔炼铁矿！", 20, Theme.Paper, new Vector2(56f, 38f), new Vector2(420f, 76f), TextAnchor.MiddleLeft, true);

                UiKit.StickerBtn(chestBox, s.EquipBoxes > 0 ? $"开启战备宝箱 ({s.EquipBoxes})" : "免费领2个宝箱", new Vector2(360f, 66f), new Vector2(56f, -68f), s.EquipBoxes > 0 ? Theme.Primary : Theme.AdTeal, () =>
                {
                    if (s.EquipBoxes > 0)
                    {
                        SrpgAudio.Play("ui_open");
                        SrpgMeta.OpenEquipBox(s, new Wujin.Sim.Rng(Environment.TickCount));
                        Profile.Save();
                        Rebuild();
                    }
                    else
                    {
                        Profile.WatchRewardedAd("free_boxes", () =>
                        {
                            s.EquipBoxes += 2;
                            Profile.Save();
                            UiKit.Toast("已领取 2 个军团战备宝箱！");
                            Rebuild();
                        });
                    }
                }, 24);
            }
        }

        void BuildSealsSub(RectTransform root, SaveData s)
        {
            UiKit.Label(root, $"24孔纹章圣印矩阵（圣印粉尘：{s.SealDust} · 背包圣印：{s.BagSeals.Count}）", 20, Theme.Ink, new Vector2(0f, 356f), new Vector2(640f, 30f), TextAnchor.MiddleCenter, true);

            // 6列×4行 = 24 孔位
            for (int i = 0; i < 24; i++)
            {
                float sx = -265f + (i % 6) * 106f;
                float sy = 262f - (i / 6) * 96f;
                var seal = s.SocketSeals[i];
                bool has = seal != null && seal.Rarity > 0;
                bool sel = _selectedSocket == i;
                Color bg = sel ? Theme.Primary : (has ? Theme.RarityColorInt(seal.Rarity) : Theme.Hex("CBD5E1"));
                var box = UiKit.InkCard(root, new Vector2(96f, 84f), new Vector2(sx, sy), bg, "Sock_" + i);
                if (has)
                {
                    UiKit.Icon(box, "ic_seal", new Vector2(40f, 40f), new Vector2(0f, 14f));
                    UiKit.Label(box, SrpgMeta.SealStatText((SealStat)seal.Stat, seal.Value).Substring(0, 4), 13, sel ? Theme.Ink : Theme.Paper, new Vector2(0f, -24f), new Vector2(90f, 22f), TextAnchor.MiddleCenter, true);
                }
                else
                {
                    UiKit.Label(box, $"孔{i + 1}", 15, Theme.TextMuted, Vector2.zero, new Vector2(80f, 28f));
                }

                int cap = i;
                UiKit.TapArea(box, () => { _selectedSocket = cap; Rebuild(); });
            }

            // 当前选中孔位操作台 + 背包圣印一键镶嵌/合成
            var curSeal = s.SocketSeals[_selectedSocket];
            var detail = UiKit.InkCard(root, new Vector2(648f, 236f), new Vector2(0f, -236f), Theme.PaperWarm, "SealDetail");
            string curTxt = (curSeal != null && curSeal.Rarity > 0)
                ? $"选中孔位 #{_selectedSocket + 1}：【{Theme.GearRarityLabel(curSeal.Rarity)}圣印】 {SrpgMeta.SealStatText((SealStat)curSeal.Stat, curSeal.Value)}"
                : $"选中孔位 #{_selectedSocket + 1}：空置中（点击下方将背包最高阶圣印镶入此孔）";
            UiKit.Label(detail, curTxt, 19, Theme.Ink, new Vector2(0f, 76f), new Vector2(610f, 38f), TextAnchor.MiddleCenter, true);

            UiKit.StickerBtn(detail, "镶嵌背包圣印", new Vector2(196f, 56f), new Vector2(-206f, -6f), Theme.Primary, () =>
            {
                if (s.BagSeals.Count == 0) { UiKit.Toast("背包暂无圣印，通关章节或扫荡可获圣印"); return; }
                s.BagSeals.Sort((a, b) => b.Rarity.CompareTo(a.Rarity));
                SrpgMeta.EquipSealFromBag(s, 0, _selectedSocket);
                SrpgAudio.Play("sfx_emblem_inscribe");
                Profile.Save();
                Rebuild();
            }, 19);

            UiKit.StickerBtn(detail, "五合一升阶", new Vector2(190f, 56f), new Vector2(0f, -6f), Theme.Secondary, () =>
            {
                int m = SrpgMeta.MergeBagSealsFiveInOne(s, new Wujin.Sim.Rng(Environment.TickCount));
                if (m > 0) { SrpgAudio.Play("sfx_levelup"); Profile.Save(); UiKit.Toast($"已合成升阶 {m} 枚高阶圣印！"); Rebuild(); }
                else UiKit.Toast("背包内同品质满 5 枚即可自动升阶");
            }, 19);

            UiKit.StickerBtn(detail, "粉尘洗炼词条", new Vector2(196f, 56f), new Vector2(206f, -6f), Theme.AdTeal, () =>
            {
                if (SrpgMeta.ReforgeSocketSeal(s, _selectedSocket, new Wujin.Sim.Rng(Environment.TickCount)))
                {
                    SrpgAudio.Play("sfx_emblem_inscribe");
                    Profile.Save();
                    Rebuild();
                }
                else UiKit.Toast("需先镶嵌圣印且拥有足够圣印粉尘");
            }, 19);

            UiKit.Label(detail, "提示：高地增伤、森林免伤、冲锋加成、初始能量等圣印词条在全模式战棋实时生效！", 16, Theme.TextMuted, new Vector2(0f, -78f), new Vector2(610f, 30f));
        }

        void BuildBannerSub(RectTransform root, SaveData s)
        {
            var top = UiKit.InkCard(root, new Vector2(644f, 186f), new Vector2(0f, 265f), Theme.Panel, "BannerHead");
            UiKit.Icon(top, "ic_banner", new Vector2(104f, 104f), new Vector2(-244f, 0f));
            UiKit.Label(top, $"誓约战旗 · 第 {s.BannerTier} 阶（锁词晶石：{s.BannerLock}）", 24, Theme.Primary, new Vector2(36f, 44f), new Vector2(460f, 34f), TextAnchor.MiddleLeft, true);
            string passive = s.BannerTier >= 2 ? "已激活【战旗庇护】：每战首次我方濒死自动免死并套25%护盾！" : "升至第 2 阶解锁【战旗濒死免死护盾】特权！";
            UiKit.Label(top, passive, 18, Theme.Paper, new Vector2(36f, -4f), new Vector2(460f, 44f), TextAnchor.MiddleLeft, false);

            UiKit.StickerBtn(top, s.BannerTier >= 5 ? "已满阶" : $"晋升旗阶 ({35 * s.BannerTier}魂晶)", new Vector2(230f, 44f), new Vector2(165f, -56f), Theme.Primary, () =>
            {
                if (SrpgMeta.UpgradeBannerTier(s)) { SrpgAudio.Play("sfx_levelup"); Profile.Save(); Rebuild(); }
                else UiKit.Toast("魂晶或金币不足，或已达最高旗阶");
            }, 18);

            for (int i = 0; i < 4; i++)
            {
                var af = s.BannerAffixes[i];
                var row = UiKit.InkCard(root, new Vector2(644f, 88f), new Vector2(0f, 102f - i * 100f), Theme.PaperWarm, "Af_" + i);
                var badge = UiKit.RawBox(row, new Vector2(88f, 42f), new Vector2(-258f, 0f), Theme.RarityColorInt(af.Rarity), ArtCache.Rounded, "R");
                UiKit.Label(badge.transform, Theme.GearRarityLabel(af.Rarity), 18, Theme.Paper, Vector2.zero, new Vector2(84f, 36f));
                UiKit.Label(row, SrpgMeta.BannerStatText((BannerStat)af.Stat, af.Value), 23, Theme.Ink, new Vector2(-10f, 0f), new Vector2(340f, 42f), TextAnchor.MiddleLeft, true);

                int cap = i;
                UiKit.StickerBtn(row, af.Locked ? "已锁定" : "未锁定", new Vector2(132f, 46f), new Vector2(236f, 0f), af.Locked ? Theme.Danger : Theme.Secondary, () =>
                {
                    af.Locked = !af.Locked;
                    Profile.Save();
                    Rebuild();
                }, 18);
            }

            UiKit.StickerBtn(root, "洗炼未锁定词条 (120金币)", new Vector2(380f, 66f), new Vector2(0f, -315f), Theme.Primary, () =>
            {
                if (SrpgMeta.RerollBanner(s, new Wujin.Sim.Rng(Environment.TickCount)))
                {
                    SrpgAudio.Play("sfx_emblem_inscribe");
                    Profile.Save();
                    Rebuild();
                }
                else UiKit.Toast("金币/锁词晶石不足，或不能同时锁定全部4条");
            }, 24);
        }

        void BuildAcademySub(RectTransform root, SaveData s)
        {
            UiKit.Label(root, $"皇家战术学院（当前拥有战术秘典：{s.TomePage} 卷）", 21, Theme.Ink, new Vector2(0f, 356f), new Vector2(620f, 32f), TextAnchor.MiddleCenter, true);

            for (int i = 0; i < 8; i++)
            {
                var kind = (TechKind)i;
                int lv = s.TechLv[i];
                int max = SrpgMeta.TechMaxLv[i];
                float tx = (i % 2 == 0) ? -164f : 164f;
                float ty = 248f - (i / 2) * 168f;

                var card = UiKit.InkCard(root, new Vector2(316f, 152f), new Vector2(tx, ty), i == 0 ? Theme.Hex("FEF3C7") : Theme.PaperWarm, "Tech_" + i);
                UiKit.Icon(card, i == 0 ? "ic_banner" : "ic_tome", new Vector2(54f, 54f), new Vector2(-118f, 34f));
                UiKit.Label(card, $"{SrpgMeta.TechNames[i]} Lv.{lv}/{max}", 20, Theme.Ink, new Vector2(22f, 42f), new Vector2(210f, 30f), TextAnchor.MiddleLeft, true);
                UiKit.Label(card, SrpgMeta.TechDesc(kind, lv), 15, Theme.TextDark, new Vector2(0f, -2f), new Vector2(288f, 44f), TextAnchor.MiddleLeft, false);

                bool maxed = lv >= max;
                string btnTxt = maxed ? "已满级" : $"研习 ({SrpgMeta.TechCostPage(kind, lv)}秘典/{SrpgMeta.TechCostGold(kind, lv)}金)";
                var capK = kind;
                UiKit.StickerBtn(card, btnTxt, new Vector2(268f, 38f), new Vector2(0f, -50f), maxed ? Theme.Secondary : Theme.Primary, () =>
                {
                    if (SrpgMeta.UpgradeTech(s, capK))
                    {
                        SrpgAudio.Play("sfx_levelup");
                        Profile.Save();
                        UiKit.Toast($"研习成功：{SrpgMeta.TechNames[(int)capK]} 提升！");
                        Rebuild();
                    }
                    else if (!maxed) UiKit.Toast("战术秘典或金币不足！通关主线章节可获战术秘典");
                }, 16);
            }
        }

        // ==================== Tab 4: 试炼副玩法 & 魔物/地形图鉴领钻 ====================

        void BuildTrialsTab(SaveData s)
        {
            var shell = UiKit.InkCard(_pageArea, new Vector2(708f, 880f), Vector2.zero, Theme.Paper, "TrialsShell");
            string[] subs = { "三大试炼副本", "魔物图鉴领钻", "地形图鉴领钻" };
            for (int i = 0; i < 3; i++)
            {
                bool on = _trialSubTab == i;
                int cap = i;
                UiKit.StickerBtn(shell, subs[i], new Vector2(214f, 48f), new Vector2(-224f + i * 224f, 396f), on ? Theme.Primary : Theme.Secondary, () =>
                {
                    _trialSubTab = cap;
                    _codexPage = 0;
                    Rebuild();
                }, 20);
            }

            var content = UiKit.MakeRect(shell, "TrialBody");
            content.sizeDelta = new Vector2(676f, 770f);
            content.anchoredPosition = new Vector2(0f, -32f);

            if (_trialSubTab == 0)
            {
                TrialEntryCard(content, new Vector2(0f, 230f), "boss_drakelord", "无尽纹章试炼塔",
                    $"同图波次死战到底，每破一波自动回血并强化！\n历史最高纪录：第 {s.EndlessBestWave} 波  |  掉落：魂晶、金币、战备宝箱",
                    "挑战无尽塔", () => _onEnterTrial?.Invoke(BattleMode.Endless));

                TrialEntryCard(content, new Vector2(0f, 0f), "en_elite_boar", "草原围猎 · 机动突击",
                    "高速群狼与狂牙野猪王围攻，善用高地与骑兵克制先斩头领！\n通关奖励：星钻 +80  ·  魂晶 +35  ·  战备宝箱 +2",
                    "出征围猎", () => _onEnterTrial?.Invoke(BattleMode.Hunt));

                TrialEntryCard(content, new Vector2(0f, -230f), "boss_afterbell", "首领讨伐连战",
                    "直面双首领同场高压棋盘，检验护卫挡刀、再舞与觉醒奥义配合！\n通关奖励：星钻 +120  ·  魂晶 +35  ·  战备宝箱 +2",
                    "讨伐首领", () => _onEnterTrial?.Invoke(BattleMode.BossRush));
            }
            else if (_trialSubTab == 1)
            {
                int perPage = 8;
                int maxP = (SrpgCatalog.EnemyCount - 1) / perPage;
                _codexPage = Mathf.Clamp(_codexPage, 0, maxP);
                int st = _codexPage * perPage;

                for (int i = 0; i < perPage && st + i < SrpgCatalog.EnemyCount; i++)
                {
                    var ed = SrpgCatalog.Enemies[st + i];
                    int idx = (int)ed.Id;
                    bool seen = s.SeenEnemies[idx];
                    bool claimed = s.CodexClaimed[idx];

                    float cx = (i % 2 == 0) ? -162f : 162f;
                    float cy = 262f - (i / 2) * 162f;
                    var card = UiKit.InkCard(content, new Vector2(314f, 148f), new Vector2(cx, cy), Theme.PaperWarm, "En_" + idx);
                    UiKit.Icon(card, ed.Art, new Vector2(78f, 78f), new Vector2(-106f, 12f), seen ? Color.white : new Color(0.15f, 0.15f, 0.18f, 0.9f));
                    UiKit.Label(card, seen ? $"{ed.Name} ({SrpgCatalog.ClassName(ed.Class)})" : "？？？ (未遭遇)", 19, Theme.Ink, new Vector2(28f, 42f), new Vector2(198f, 28f), TextAnchor.MiddleLeft, true);
                    UiKit.Label(card, seen ? ed.Desc : "在主线战役或无尽试炼遭遇后解锁", 14, Theme.TextMuted, new Vector2(28f, 2f), new Vector2(198f, 48f), TextAnchor.MiddleLeft, false);

                    var capId = ed.Id;
                    int gem = ed.IsBoss ? 60 : ed.IsElite ? 40 : 20;
                    string bTxt = !seen ? "未解锁" : claimed ? "已领星钻" : $"领 +{gem}星钻!";
                    UiKit.StickerBtn(card, bTxt, new Vector2(180f, 34f), new Vector2(30f, -48f), (seen && !claimed) ? Theme.Primary : Theme.Secondary, () =>
                    {
                        if (SrpgMeta.ClaimEnemyCodex(s, capId))
                        {
                            SrpgAudio.Play("sfx_soul_gain");
                            Profile.Save();
                            UiKit.Toast($"图鉴奖励：星钻 +{gem}！");
                            Rebuild();
                        }
                    }, 15);
                }

                UiKit.StickerBtn(content, "上一页", new Vector2(140f, 46f), new Vector2(-140f, -352f), Theme.Secondary, () => { _codexPage = Mathf.Max(0, _codexPage - 1); Rebuild(); }, 18);
                UiKit.Label(content, $"{_codexPage + 1}/{maxP + 1}", 20, Theme.Ink, new Vector2(0f, -352f), new Vector2(100f, 36f));
                UiKit.StickerBtn(content, "下一页", new Vector2(140f, 46f), new Vector2(140f, -352f), Theme.Secondary, () => { _codexPage = Mathf.Min(maxP, _codexPage + 1); Rebuild(); }, 18);
            }
            else
            {
                for (int i = 1; i <= 12; i++)
                {
                    var td = SrpgCatalog.Terrains[i];
                    bool seen = s.SeenTerrains[i];
                    bool claimed = s.TerrainCodexClaimed[i];

                    float cx = -214f + ((i - 1) % 3) * 214f;
                    float cy = 258f - ((i - 1) / 3) * 176f;
                    var card = UiKit.InkCard(content, new Vector2(204f, 162f), new Vector2(cx, cy), Theme.PaperWarm, "Ter_" + i);
                    UiKit.Icon(card, td.Art, new Vector2(58f, 58f), new Vector2(-60f, 34f));
                    UiKit.Label(card, $"{td.Name}\n<size=14>{td.Badge}</size>", 19, Theme.Ink, new Vector2(28f, 36f), new Vector2(116f, 48f), TextAnchor.MiddleLeft, true);
                    UiKit.Label(card, td.Desc, 13, Theme.TextMuted, new Vector2(0f, -12f), new Vector2(188f, 44f), TextAnchor.MiddleLeft, false);

                    var capT = td.Id;
                    UiKit.StickerBtn(card, !seen ? "未发现" : claimed ? "已领取" : "领+30钻", new Vector2(156f, 32f), new Vector2(0f, -56f), (seen && !claimed) ? Theme.Primary : Theme.Secondary, () =>
                    {
                        if (SrpgMeta.ClaimTerrainCodex(s, capT))
                        {
                            SrpgAudio.Play("sfx_soul_gain");
                            Profile.Save();
                            UiKit.Toast("地形图鉴奖励：星钻 +30！");
                            Rebuild();
                        }
                    }, 15);
                }
            }
        }

        static void TrialEntryCard(Transform parent, Vector2 pos, string art, string title, string desc, string btnText, Action onGo)
        {
            var card = UiKit.InkCard(parent, new Vector2(644f, 204f), pos, Theme.Panel, "Trial_" + title);
            UiKit.Icon(card, art, new Vector2(132f, 132f), new Vector2(-236f, 8f));
            UiKit.Label(card, title, 26, Theme.Primary, new Vector2(44f, 58f), new Vector2(430f, 36f), TextAnchor.MiddleLeft, true, true);
            UiKit.Label(card, desc, 17, Theme.Paper, new Vector2(44f, 2f), new Vector2(430f, 68f), TextAnchor.MiddleLeft, false);
            UiKit.StickerBtn(card, btnText, new Vector2(204f, 52f), new Vector2(196f, -62f), Theme.Primary, onGo, 21);
        }

        // ==================== 底部 5-Tab 导航栏 ====================

        void BuildBottomTabBar(float botPad)
        {
            var bg = UiKit.RawBox(_tabBar, Vector2.zero, Vector2.zero, Theme.PanelDark, ArtCache.White, "NavBg");
            UiKit.Stretch(bg.rectTransform);
            var topLine = UiKit.RawBox(_tabBar, new Vector2(750f, 5f), new Vector2(0f, 60f + botPad * 0.5f), Theme.Ink, ArtCache.White, "Line");
            topLine.rectTransform.anchorMin = new Vector2(0f, 1f);
            topLine.rectTransform.anchorMax = new Vector2(1f, 1f);
            topLine.rectTransform.anchoredPosition = new Vector2(0f, -2f);

            (string Label, string Icon)[] tabs =
            {
                ("招募", "tab_recruit"),
                ("英雄", "tab_roster"),
                ("出征", "tab_adventure"),
                ("战备", "ic_eq_sword"),
                ("试炼", "tab_challenge")
            };

            for (int i = 0; i < 5; i++)
            {
                bool active = _tab == i;
                float x = -296f + i * 148f;
                float y = botPad * 0.5f + (active ? 14f : 2f);
                Vector2 sz = active ? new Vector2(142f, 114f) : new Vector2(134f, 96f);
                Color fill = active ? Theme.Primary : Theme.Panel;

                var card = UiKit.InkCard(_tabBar, sz, new Vector2(x, y), fill, "Tab_" + i);
                UiKit.Icon(card, tabs[i].Icon, new Vector2(active ? 52f : 44f, active ? 52f : 44f), new Vector2(0f, 16f));
                UiKit.Label(card, tabs[i].Label, active ? 23 : 20, active ? Theme.Ink : Theme.Paper, new Vector2(0f, -30f), new Vector2(124f, 30f), TextAnchor.MiddleCenter, true);

                int cap = i;
                UiKit.TapArea(card, () =>
                {
                    if (_tab == cap) return;
                    SrpgAudio.Play("ui_tab");
                    _tab = cap;
                    Rebuild();
                }, "");
            }
        }

        static string FormatNum(int n) => n >= 100000 ? $"{n / 10000f:0.#}万" : n.ToString();
    }
}
