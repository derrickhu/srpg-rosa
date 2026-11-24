using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Wujin.Sim;

namespace Wujin
{
    /// <summary>
    /// 《无尽纹章》王城营地与 5-Tab 商业级主界面（全机型自适应·大字号舒展版）：
    /// 1. 远景森林暗角景深 + 中景暖光石坛与英雄阵列 + 前景高对比羊皮纸控制台，三层视觉彻底分离；
    /// 2. 全量适配窄长全面屏与微信右上胶囊安全区，所有元素严格收拢于 [-351, +351] 安全区内；
    /// 3. 英雄名册、圣印矩阵、学院与图鉴全面改为大尺寸少格分页卡片，字号放大至 18–32px，告别拥挤小字。
    /// </summary>
    public sealed class HubScreen : MonoBehaviour
    {
        RectTransform _root, _topBar, _pageArea, _tabBar;
        int _tab = 2; // 默认【出征】主营地
        int _heroFilterClass = -1;
        int _heroPage = 0;
        int _gearSubTab = 0; // 0=锻造台, 1=纹章圣印, 2=誓约战旗, 3=战术学院
        int _selectedSocket = 0;
        int _sealPage = 0;
        int _acadPage = 0;
        int _trialSubTab = 0; // 0=三大试炼, 1=魔物图鉴, 2=地形图鉴
        int _codexPage = 0;
        float _secTick;

        Action _onEnterCampaign;
        Action<BattleMode> _onEnterTrial;

        static readonly EnemyId[] ChapterBossIds =
        {
            EnemyId.BossBloodfang,
            EnemyId.BossMossking,
            EnemyId.BossCastellan,
            EnemyId.BossMirequeen,
            EnemyId.BossDrakelord,
            EnemyId.BossRitespeaker,
            EnemyId.BossMistlord,
            EnemyId.BossAfterbell
        };

        public static HubScreen Open(Transform parent, Action onEnterCampaign, Action<BattleMode> onEnterTrial)
        {
            var go = new GameObject("HubScreen", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var h = go.AddComponent<HubScreen>();
            h._onEnterCampaign = onEnterCampaign;
            h._onEnterTrial = onEnterTrial;
            h._root = (RectTransform)go.transform;
            UiKit.Stretch(h._root);
            SrpgAudio.PlayBgm("hub");
            h.Rebuild();
            return h;
        }

        public void JumpToTab(int tabIdx, int subIdx = 0)
        {
            _tab = Mathf.Clamp(tabIdx, 0, 4);
            if (_tab == 3) _gearSubTab = subIdx;
            if (_tab == 4) _trialSubTab = subIdx;
            Rebuild();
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

            // 远景层：景深调色森林营地底图 + 四周暗角压暗层
            UiKit.CoverBg(_root, "ui_camp_hub_bg", Theme.CampGrass, edgeVignetteAlpha: _tab == 2 ? 0.62f : 0.78f, topShadeAlpha: 0.66f);
            if (_tab != 2)
            {
                var dim = UiKit.RawBox(_root, Vector2.zero, Vector2.zero, new Color(0.08f, 0.11f, 0.16f, 0.78f), ArtCache.White, "TabBackdropDim");
                UiKit.Stretch(dim.rectTransform);
            }

            float topPad = UiKit.SafeTopPad();
            float botPad = UiKit.SafeBottomPad();
            float topBarH = 98f;
            float navBarH = 128f;
            float pageTop = topPad + topBarH + 4f;
            float pageBot = (_tab == 2 ? navBarH : navBarH + 14f) + botPad;
            float pageH = Mathf.Max(940f, UiKit.CanvasHeight - pageTop - pageBot);

            // 1. 顶部清爽单排统帅信息 + 核心双货币（整体位于刘海与微信胶囊下方，100% 零遮挡）
            _topBar = UiKit.MakeRect(_root, "TopBar");
            _topBar.anchorMin = new Vector2(0f, 1f);
            _topBar.anchorMax = new Vector2(1f, 1f);
            _topBar.pivot = new Vector2(0.5f, 1f);
            _topBar.sizeDelta = new Vector2(0f, topBarH);
            _topBar.anchoredPosition = new Vector2(0f, -topPad);
            BuildTopHeader(s);

            // 2. 中部核心内容区
            _pageArea = UiKit.MakeRect(_root, "PageArea");
            UiKit.Stretch(_pageArea, 0f, pageBot, 0f, pageTop);
            switch (_tab)
            {
                case 0: BuildRecruitTab(s, pageH); break;
                case 1: BuildRosterTab(s, pageH); break;
                case 2: BuildAdventureTab(s, pageH); break;
                case 3: BuildWarGearTab(s, pageH); break;
                case 4: BuildTrialsTab(s, pageH); break;
            }

            // 3. 底部深炭 5-Tab 浮雕徽章导航栏
            _tabBar = UiKit.MakeRect(_root, "TabBar");
            _tabBar.anchorMin = new Vector2(0f, 0f);
            _tabBar.anchorMax = new Vector2(1f, 0f);
            _tabBar.pivot = new Vector2(0.5f, 0f);
            _tabBar.sizeDelta = new Vector2(0f, navBarH + botPad);
            _tabBar.anchoredPosition = Vector2.zero;
            BuildBottomTabBar(s, botPad);
        }

        void BuildTopHeader(SaveData s)
        {
            // 左侧：统帅头像框 (左边缘 -302 - 45 = -347 >= -351) + 称号 + 战力飘带
            var avFrame = UiKit.Icon(_topBar, "ui_avatar_frame", new Vector2(90f, 90f), new Vector2(-302f, 0f));
            string leaderArt = SrpgMeta.IsOwned(s, HeroId.Rosa)
                ? "hero_rosa"
                : (s.Squad.Count > 0 ? SrpgCatalog.Hero((HeroId)s.Squad[0]).Art : "hero_ray");
            UiKit.Icon(avFrame.transform, leaderArt, new Vector2(68f, 68f), new Vector2(0f, 2f));
            var gearIc = UiKit.Icon(avFrame.transform, "ui_side_gear", new Vector2(32f, 32f), new Vector2(-28f, -28f));
            UiKit.TapArea(avFrame.rectTransform, () => HubModals.OpenGmModal(this));
            UiKit.TapArea(gearIc.rectTransform, () => HubModals.OpenGmModal(this));

            int power = SrpgMeta.CalcTotalPower(s);
            var honor = SrpgMeta.HonorTitle(RankService.MyRank, SrpgMeta.TotalStarsEarned(s), power);
            var nameLbl = UiKit.Label(_topBar, honor.Title, 23, Color.white, new Vector2(-246f, 22f), new Vector2(220f, 32f), TextAnchor.MiddleLeft, true, true);
            nameLbl.rectTransform.pivot = new Vector2(0f, 0.5f);

            var pwrRib = UiKit.Icon(_topBar, "ui_power_ribbon", new Vector2(198f, 44f), new Vector2(-146f, -20f));
            pwrRib.preserveAspect = false;
            UiKit.Icon(pwrRib.transform, "ui_nav_battle", new Vector2(34f, 34f), new Vector2(-76f, 1f));
            var pwrLbl = UiKit.Label(pwrRib.transform, power.ToString(), 24, Theme.PowerGold, new Vector2(-48f, 0f), new Vector2(140f, 36f), TextAnchor.MiddleLeft, true, true);
            pwrLbl.rectTransform.pivot = new Vector2(0f, 0.5f);

            // 右侧：清爽单排大字号核心双货币（星钻 + 金币，右边缘 +258 + 86 = +344 <= +351，绝不拥挤！）
            UiKit.CurrencyPill(_topBar, "ic_gem", FormatNum(s.Gem), new Vector2(76f, 0f), 170f, () =>
            {
                _tab = 4; _trialSubTab = 1; Rebuild();
            });
            UiKit.CurrencyPill(_topBar, "ic_gold", FormatNum(s.Gold), new Vector2(258f, 0f), 170f, () => HubModals.OpenPatrolModal(this));
        }

        // ==================== Tab 2: 分层实景森林营地舞台 + 舒展大字号出征控制台 ====================

        void BuildAdventureTab(SaveData s, float pageH)
        {
            int chIdx = Mathf.Clamp(s.SelectedChapter, 1, SrpgCatalog.ChapterCount);
            var diff = (Difficulty)Mathf.Clamp(s.SelectedDiff, 0, 2);
            var ch = SrpgCatalog.Chapter(chIdx);
            int stars = SrpgMeta.GetChapterStars(s, chIdx, diff);

            float consoleH = 516f;
            float stageH = Mathf.Max(460f, pageH - consoleH);

            // --- A. 上半区：自适应高度实景营地舞台（远景压暗、中景聚光突出 Boss 与英雄阵列） ---
            var campStage = UiKit.MakeRect(_pageArea, "CampDiorama");
            campStage.anchorMin = new Vector2(0.5f, 1f);
            campStage.anchorMax = new Vector2(0.5f, 1f);
            campStage.pivot = new Vector2(0.5f, 0.5f);
            campStage.sizeDelta = new Vector2(750f, stageH);
            campStage.anchoredPosition = new Vector2(0f, -stageH * 0.5f);

            // 舞台中央暖金聚光氛围层，让首领与出战英雄从森林背景中彻底跳脱出来
            UiKit.RawBox(campStage, new Vector2(540f, 380f), new Vector2(0f, -24f), new Color(1f, 0.90f, 0.58f, 0.16f), ArtCache.RadialGlow, "PlazaSpotlight");

            float plaqueY = stageH * 0.5f - 54f;
            UiKit.WingedPlaque(campStage, ch.Name, new Vector2(0f, plaqueY), new Vector2(432f, 92f), 28);
            for (int st = 0; st < 3; st++)
            {
                bool lit = st < stars;
                UiKit.Icon(campStage, lit ? "chapter_star_on" : "chapter_star_off", new Vector2(36f, 36f), new Vector2(-46f + st * 46f, plaqueY - 52f), lit ? Theme.Gold : new Color(0.65f, 0.70f, 0.78f, 0.85f));
            }

            UiKit.GlossyBtn(campStage, "◀", new Vector2(68f, 62f), new Vector2(-264f, plaqueY), BtnSkin.Blue, () =>
            {
                s.SelectedChapter = chIdx <= 1 ? SrpgCatalog.ChapterCount : chIdx - 1;
                Profile.Save();
                Rebuild();
            }, 26);

            UiKit.GlossyBtn(campStage, "▶", new Vector2(68f, 62f), new Vector2(264f, plaqueY), BtnSkin.Blue, () =>
            {
                s.SelectedChapter = chIdx >= SrpgCatalog.ChapterCount ? 1 : chIdx + 1;
                Profile.Save();
                Rebuild();
            }, 26);

            // 镇守首领雕像（带绯红首领底座光环 + 清晰首领铭牌，去掉遮脸的省略号小气泡）
            var bossDef = SrpgCatalog.Enemy(ChapterBossIds[chIdx - 1]);
            float bossY = stageH * 0.145f;
            UiKit.RawBox(campStage, new Vector2(180f, 64f), new Vector2(0f, bossY - 68f), new Color(0.95f, 0.30f, 0.25f, 0.38f), ArtCache.Ring, "BossRing");
            UiKit.RawBox(campStage, new Vector2(168f, 52f), new Vector2(0f, bossY - 68f), Color.white, ArtCache.SoftShadow, "BossShadow");
            var bossImg = UiKit.Icon(campStage, bossDef.Art, new Vector2(178f, 178f), new Vector2(0f, bossY));
            bossImg.gameObject.AddComponent<CampBobFx>().ScaleY = 0.024f;

            var bossTag = UiKit.SlicedBox(campStage, "ui_9s_dark_pill", new Vector2(198f, 30f), new Vector2(0f, bossY - 78f), Color.white, "BossTag");
            UiKit.Label(bossTag.transform, $"首领 · {bossDef.Name}", 17, Theme.Gold, Vector2.zero, new Vector2(186f, 26f), TextAnchor.MiddleCenter, true, true);
            UiKit.TapArea(bossImg.rectTransform, () => UiKit.Toast($"章节首领【{bossDef.Name}】：{bossDef.Desc}"));

            // 石板广场出战英雄阵列（放大角色尺寸至 130px，脚底加翠金阵营光环与 19px 清晰铭牌）
            int sqCnt = Mathf.Min(6, s.Squad.Count);
            float heroBaseY = -stageH * 0.23f + (sqCnt > 3 ? 34f : 0f);
            float heroSz = sqCnt <= 3 ? 130f : 110f;
            for (int i = 0; i < sqCnt; i++)
            {
                var hd = SrpgCatalog.Hero((HeroId)s.Squad[i]);
                int hIdx = (int)hd.Id;
                int row = i / 3;
                int col = i % 3;
                int colsInRow = row == 0 ? Mathf.Min(3, sqCnt) : (sqCnt - 3);
                float hx = -(colsInRow - 1) * 88f + col * 176f;
                float hy = heroBaseY - row * 114f;

                UiKit.RawBox(campStage, new Vector2(108f, 40f), new Vector2(hx, hy - 50f), new Color(0.32f, 0.88f, 0.98f, 0.40f), ArtCache.Ring, "AllyRing");
                UiKit.RawBox(campStage, new Vector2(102f, 34f), new Vector2(hx, hy - 50f), Color.white, ArtCache.SoftShadow, "HShadow");
                var hIcon = UiKit.Icon(campStage, hd.Art, new Vector2(heroSz, heroSz), new Vector2(hx, hy));
                hIcon.gameObject.AddComponent<CampBobFx>();

                var tag = UiKit.SlicedBox(campStage, "ui_9s_dark_pill", new Vector2(126f, 32f), new Vector2(hx, hy - 62f), Color.white, "HTag");
                UiKit.Label(tag.transform, $"{hd.Name} ★{s.HeroStar[hIdx]}", 19, Color.white, Vector2.zero, new Vector2(118f, 28f), TextAnchor.MiddleCenter, true, true);

                var capHero = hd.Id;
                UiKit.TapArea(hIcon.rectTransform, () => HubModals.OpenHeroDetailModal(this, capHero));
            }

            // 左右两侧带深色圆章底座的悬浮功能入口（严格收在 x = ±294，外边缘 ±346 <= ±351，彻底不裁边、不与树干糊在一起！）
            var pat = SrpgMeta.CalcPatrolPreview(s, Profile.Now);
            SideFloatingIcon(campStage, "ui_side_patrol", pat.Hours >= 1 ? $"巡逻{pat.Hours}h" : "巡逻箱", new Vector2(-294f, stageH * 0.14f), pat.Hours >= 1, () => HubModals.OpenPatrolModal(this));
            SideFloatingIcon(campStage, "ui_side_gift", "七日礼", new Vector2(-294f, -stageH * 0.08f), !s.SignClaimedToday, () => HubModals.OpenSevenDayModal(this));
            SideFloatingIcon(campStage, "ui_side_quest", "军令状", new Vector2(-294f, -stageH * 0.30f), HasClaimableDaily(s), () => HubModals.OpenDailyModal(this));

            SideFloatingIcon(campStage, "ui_side_rank", "荣耀榜", new Vector2(294f, stageH * 0.14f), s.RankLikesToday < 3, () => HubModals.OpenRankModal(this));
            SideFloatingIcon(campStage, "ui_side_codex", "全图鉴", new Vector2(294f, -stageH * 0.08f), HasClaimableCodex(s), () => JumpToTab(4, 1));
            SideFloatingIcon(campStage, "ic_potion_heal", $"体力{s.Stamina}", new Vector2(294f, -stageH * 0.30f), s.Stamina < 15, () =>
            {
                Profile.WatchRewardedAd("add_stamina", () =>
                {
                    s.Stamina += 25;
                    Profile.Save();
                    UiKit.Toast("已补充 25 点出征体力！");
                    Rebuild();
                });
            });

            // --- B. 下半区：前景高对比出征控制台（顶部投影分隔条 + 钢蓝状态栏 + 羊皮纸主卡 + 巨型出征按钮） ---
            var console = UiKit.MakeRect(_pageArea, "BottomConsole");
            console.anchorMin = new Vector2(0f, 0f);
            console.anchorMax = new Vector2(1f, 0f);
            console.pivot = new Vector2(0.5f, 0.5f);
            console.sizeDelta = new Vector2(0f, consoleH);
            console.anchoredPosition = new Vector2(0f, consoleH * 0.5f);

            var topShadow = UiKit.RawBox(console, new Vector2(750f, 36f), new Vector2(0f, consoleH * 0.5f + 16f), new Color(0.04f, 0.06f, 0.05f, 0.65f), ArtCache.BottomGradient, "ConsoleDropShadow");
            topShadow.type = Image.Type.Simple;

            // 钢蓝金属分隔进度条（严格内缩边距，左端 -334 绝不切字！）
            var metalBar = UiKit.SlicedBox(console, "ui_9s_metal_bar", new Vector2(750f, 58f), new Vector2(0f, 229f), Color.white, "MetalStrip").rectTransform;
            int totalStars = SrpgMeta.TotalStarsEarned(s);
            var sqLbl = UiKit.Label(metalBar, $"编队 {s.Squad.Count}/{SrpgMeta.MaxDeployCap(s)}", 22, Color.white, new Vector2(-334f, 0f), new Vector2(150f, 44f), TextAnchor.MiddleLeft, true, true);
            sqLbl.rectTransform.pivot = new Vector2(0f, 0.5f);

            UiKit.ProgressBar(metalBar, new Vector2(276f, 28f), new Vector2(-14f, 0f), Mathf.Clamp01(totalStars / 72f), Theme.StatCyan, $"战役总星 {totalStars} / 72★");
            UiKit.GlossyBtn(metalBar, "战术学院", new Vector2(146f, 44f), new Vector2(268f, 0f), BtnSkin.Yellow, () => JumpToTab(3, 3), 20, null, s.TomePage >= 4);

            // 暖石色底盘
            var stoneTray = UiKit.SlicedBox(console, "ui_9s_tray_stone", new Vector2(750f, 458f), new Vector2(0f, -29f), Color.white, "StoneTray").rectTransform;

            // 羊皮纸镶边章节节点与奖励主卡（左右留出 22px 呼吸边距：706px 宽）
            var card = UiKit.ParchmentCard(stoneTray, new Vector2(706f, 334f), new Vector2(0f, 50f), "ChapterMainCard");

            // 1) 普通 / 精英 / 噩梦三难度大页签
            string[] diffNames = { "普通模式", "精英模式", "噩梦模式" };
            for (int d = 0; d < 3; d++)
            {
                bool on = (int)diff == d;
                int capD = d;
                UiKit.GlossyBtn(card, diffNames[d], new Vector2(208f, 50f), new Vector2(-216f + d * 216f, 126f), on ? BtnSkin.TabActive : BtnSkin.TabIdle, () =>
                {
                    s.SelectedDiff = capD;
                    Profile.Save();
                    Rebuild();
                }, 22);
            }

            // 2) 7节点行军路线图（放大槽位与节点名称字号）
            UiKit.RawBox(card, new Vector2(576f, 8f), new Vector2(0f, 38f), Theme.Hex("C5B395"), ArtCache.White, "RouteTrack");
            bool hasActiveThisCh = s.Run != null && s.Run.Active && s.Run.Chapter == chIdx && s.Run.Diff == (int)diff;
            float stepX = 576f / Mathf.Max(1, ch.Nodes.Length - 1);
            for (int i = 0; i < ch.Nodes.Length; i++)
            {
                float nx = -288f + i * stepX;
                bool cur = hasActiveThisCh && s.Run.NodeIndex == i;
                bool done = hasActiveThisCh && i < s.Run.NodeIndex;
                var nk = ch.Nodes[i].Kind;
                int slotR = cur ? 5 : done ? 2 : (nk == NodeKind.Boss ? 6 : nk == NodeKind.Elite ? 4 : 1);
                string nIcon = nk == NodeKind.Boss ? "node_boss"
                    : nk == NodeKind.Elite ? "en_elite_boar"
                    : nk == NodeKind.CampShop ? "ui_side_shop"
                    : nk == NodeKind.SpringEvent ? "ter_blood"
                    : "node_battle";
                string nTxt = nk == NodeKind.Boss ? "首领"
                    : nk == NodeKind.Elite ? "精英"
                    : nk == NodeKind.CampShop ? "商队"
                    : nk == NodeKind.SpringEvent ? "圣泉"
                    : $"第{i + 1}战";
                UiKit.RaritySlot(card, slotR, nIcon, new Vector2(cur ? 86f : 78f, cur ? 86f : 78f), new Vector2(nx, 40f), done ? "✓" : null);
                UiKit.Label(card, nTxt, 17, cur ? Theme.Hex("B45309") : Theme.TextDark, new Vector2(nx, -16f), new Vector2(92f, 26f), TextAnchor.MiddleCenter, true, false);
            }

            // 3) 首通与三星扫荡掉落品质框预览
            var rewardRow = UiKit.SubRowBox(card, new Vector2(660f, 108f), new Vector2(0f, -96f), "RewardPreview");
            UiKit.Label(rewardRow, $"本章首通奖励\n<size=17><color=#7C6E60>满3★解锁扫荡</color></size>", 22, Theme.TextDark, new Vector2(-216f, 0f), new Vector2(198f, 84f), TextAnchor.MiddleLeft, true, false);

            UiKit.RaritySlot(rewardRow, 4, "ic_soul", new Vector2(86f, 86f), new Vector2(-50f, 0f), $"+{ch.FirstClearSoul}", "魂晶");
            UiKit.RaritySlot(rewardRow, 3, "ic_gem", new Vector2(86f, 86f), new Vector2(46f, 0f), $"+{ch.FirstClearGem}", "星钻");
            UiKit.RaritySlot(rewardRow, 5, "ui_crest_chest", new Vector2(86f, 86f), new Vector2(142f, 0f), "+3", "宝箱");
            if (diff == Difficulty.Normal && ch.UnlockHero.HasValue)
            {
                var uh = SrpgCatalog.Hero(ch.UnlockHero.Value);
                bool got = SrpgMeta.IsOwned(s, ch.UnlockHero.Value);
                UiKit.RaritySlot(rewardRow, 5, uh.Art, new Vector2(86f, 86f), new Vector2(238f, 0f), got ? "已入队" : uh.Name, "英雄", () => HubModals.OpenHeroDetailModal(this, uh.Id));
            }
            else
            {
                UiKit.RaritySlot(rewardRow, 4, "ic_tome", new Vector2(86f, 86f), new Vector2(238f, 0f), "+2", "秘典");
            }

            // 底部操作栏（严格对齐左右 24px 安全内边距：[-351, +351]）
            BuildTaskTrackerPill(stoneTray, s, new Vector2(-212f, -172f));

            bool unlocked = SrpgMeta.IsChapterUnlocked(s, chIdx, diff);
            if (s.Run != null && s.Run.Active)
            {
                var runCh = SrpgCatalog.Chapter(s.Run.Chapter);
                UiKit.GlossyBtn(stoneTray, $"继续征战 ({s.Run.NodeIndex + 1}/{runCh.Nodes.Length})", new Vector2(284f, 86f), new Vector2(74f, -172f), BtnSkin.Yellow, () =>
                {
                    _onEnterCampaign?.Invoke();
                }, 25, "ui_nav_battle");

                UiKit.GlossyBtn(stoneTray, "重开", new Vector2(120f, 86f), new Vector2(288f, -172f), BtnSkin.Red, () =>
                {
                    s.Run.Active = false;
                    Profile.Save();
                    Rebuild();
                }, 24);
            }
            else if (!unlocked)
            {
                UiKit.GlossyBtn(stoneTray, "通关前置章节解锁", new Vector2(414f, 86f), new Vector2(142f, -172f), BtnSkin.Gray, () =>
                {
                    UiKit.Toast("请先通关上一章或前置难度以解锁本区域！");
                }, 25);
            }
            else
            {
                bool canSweep = stars >= 3;
                float mainW = canSweep ? 272f : 414f;
                float mainX = canSweep ? 70f : 142f;
                UiKit.GlossyBtn(stoneTray, $"开始出征 (-{SrpgMeta.BattleStaminaCost}体)", new Vector2(mainW, 88f), new Vector2(mainX, -172f), BtnSkin.Yellow, () =>
                {
                    if (SrpgMeta.StartChapterRun(s, chIdx, diff, new Wujin.Sim.Rng(Environment.TickCount)))
                    {
                        Profile.Save();
                        _onEnterCampaign?.Invoke();
                    }
                    else UiKit.Toast("体力不足！点击右侧体力徽章可立即免费补充");
                }, 27, "ui_nav_battle");

                if (canSweep)
                {
                    UiKit.GlossyBtn(stoneTray, "扫荡", new Vector2(132f, 88f), new Vector2(282f, -172f), BtnSkin.Mint, () =>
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
                    }, 25);
                }
            }
        }

        void BuildTaskTrackerPill(Transform parent, SaveData s, Vector2 pos)
        {
            (string Name, int Need, int Gem)[] tasks =
            {
                ("战棋获胜2场", 2, 40),
                ("养成英雄1次", 1, 30),
                ("圣殿祈愿1次", 1, 40),
                ("锻造战备1次", 1, 30),
                ("领离线巡逻箱", 1, 40)
            };
            int pick = 0;
            for (int i = 0; i < tasks.Length; i++)
            {
                if (!s.DailyClaimed[i]) { pick = i; break; }
            }
            var tk = tasks[pick];
            int p = Mathf.Min(s.DailyProg[pick], tk.Need);
            bool ready = p >= tk.Need && !s.DailyClaimed[pick];

            var box = UiKit.TaskCard(parent, new Vector2(272f, 86f), pos, "QuestTracker");
            UiKit.RaritySlot(box, ready ? 5 : 3, "ic_gem", new Vector2(68f, 68f), new Vector2(-94f, 2f), $"+{tk.Gem}");
            UiKit.Label(box, tk.Name, 20, Theme.TextDark, new Vector2(32f, 16f), new Vector2(174f, 28f), TextAnchor.MiddleLeft, true, false);
            string progCol = ready ? "#28B846" : "#D9534F";
            UiKit.Label(box, ready ? $"<color={progCol}>点击领钻!</color>" : $"<color={progCol}>进度 {p}/{tk.Need}</color>", 19, Theme.TextDark, new Vector2(32f, -16f), new Vector2(174f, 26f), TextAnchor.MiddleLeft, true, false);
            if (ready) UiKit.RedDot(box, new Vector2(124f, 32f));
            UiKit.TapArea(box, () => HubModals.OpenDailyModal(this));
        }

        static void SideFloatingIcon(Transform parent, string iconKey, string label, Vector2 pos, bool redDot, Action onClick)
        {
            var rt = UiKit.MakeRect(parent, "Side_" + label);
            rt.sizeDelta = new Vector2(100f, 108f);
            rt.anchoredPosition = pos;

            // 半透明深炭圆盘衬底：彻底把悬浮图标与森林树干/石头背景隔离开，不再糊成一团
            UiKit.RawBox(rt, new Vector2(82f, 82f), new Vector2(0f, 14f), new Color(0.08f, 0.12f, 0.09f, 0.72f), ArtCache.Circle, "MedallionBg");
            UiKit.RawBox(rt, new Vector2(86f, 86f), new Vector2(0f, 14f), new Color(1f, 0.88f, 0.52f, 0.28f), ArtCache.Ring, "MedallionRim");

            UiKit.Icon(rt, iconKey, new Vector2(68f, 68f), new Vector2(0f, 16f));
            var pill = UiKit.SlicedBox(rt, "ui_9s_dark_pill", new Vector2(98f, 28f), new Vector2(0f, -34f), Color.white, "LblBg");
            UiKit.Label(pill.transform, label, 18, Color.white, Vector2.zero, new Vector2(92f, 26f), TextAnchor.MiddleCenter, true, true);
            if (redDot) UiKit.RedDot(rt, new Vector2(32f, 44f));
            UiKit.TapArea(rt, onClick);
        }

        // ==================== Tab 0: 圣殿祈愿舞台 + 信物商坊（自适应高度 + 大字号商品卡） ====================

        void BuildRecruitTab(SaveData s, float pageH)
        {
            float shopH = Mathf.Clamp(pageH * 0.50f, 516f, 570f);
            float stageH = Mathf.Max(430f, pageH - shopH - 18f);
            float topY = pageH * 0.5f - stageH * 0.5f - 4f;
            float botY = -pageH * 0.5f + shopH * 0.5f + 4f;

            var stageCard = UiKit.CoverFrame(_pageArea, "ui_stage_sanctuary", new Vector2(702f, stageH), new Vector2(0f, topY), Theme.Hex("1F324A"), true, "RecruitStage");
            UiKit.WingedPlaque(stageCard, "圣殿纹章祈愿", new Vector2(0f, stageH * 0.5f - 48f), new Vector2(410f, 88f), 28);

            int pityCap = s.FirstLegendGot ? SrpgBalance.Current.NormalLegendPity : SrpgBalance.Current.FirstLegendPity;
            int leftPity = Mathf.Max(1, pityCap - s.PityCount);
            string pityStr = s.FirstLegendGot
                ? $"再祈愿 <color=#FFD23F>{leftPity}</color> 次必出【传说英雄】  ·  祈愿券：{s.Scroll}"
                : $"★新手福利：再祈愿 <color=#FFD23F>{leftPity}</color> 次必出【传说英雄】 · 券：{s.Scroll}";
            var pityPill = UiKit.SlicedBox(stageCard, "ui_9s_dark_pill", new Vector2(636f, 42f), new Vector2(0f, stageH * 0.5f - 108f), Color.white, "PityPill");
            UiKit.Label(pityPill.transform, pityStr, 20, Color.white, Vector2.zero, new Vector2(616f, 36f), TextAnchor.MiddleCenter, true, true);

            var wishDef = SrpgCatalog.Hero((HeroId)Mathf.Clamp(s.WishHero, 14, 19));
            UiKit.RawBox(stageCard, new Vector2(158f, 46f), new Vector2(-190f, -58f), Color.white, ArtCache.SoftShadow, "WishShadow");
            var wishImg = UiKit.Icon(stageCard, wishDef.Art, new Vector2(168f, 168f), new Vector2(-190f, 18f));
            wishImg.gameObject.AddComponent<CampBobFx>();
            var wishPlate = UiKit.Icon(stageCard, "ui_nameplate_brown", new Vector2(216f, 46f), new Vector2(-190f, -72f));
            wishPlate.preserveAspect = false;
            UiKit.Label(wishPlate.transform, $"心愿 · {wishDef.Name}", 20, Color.white, Vector2.zero, new Vector2(198f, 38f), TextAnchor.MiddleCenter, true, true);

            var wishInfo = UiKit.SlicedBox(stageCard, "ui_9s_dark_pill", new Vector2(412f, 186f), new Vector2(118f, 8f), Color.white, "WishInfo");
            UiKit.Label(wishInfo.transform, $"定向心愿：{wishDef.Name}（{wishDef.Title}）", 21, Theme.Gold, new Vector2(0f, 60f), new Vector2(382f, 30f), TextAnchor.MiddleLeft, true, true);
            UiKit.Label(wishInfo.transform, $"传说降临时 55% 概率定向必得！\n奥义：{wishDef.UltDesc}", 17, Color.white, new Vector2(0f, 8f), new Vector2(382f, 70f), TextAnchor.UpperLeft, false, false);
            UiKit.GlossyBtn(wishInfo.transform, "切换心愿", new Vector2(168f, 44f), new Vector2(106f, -62f), BtnSkin.Blue, () =>
            {
                s.WishHero = s.WishHero >= 19 ? 14 : s.WishHero + 1;
                Profile.Save();
                Rebuild();
            }, 19);

            float btnY = -stageH * 0.5f + 50f;
            UiKit.GlossyBtn(stageCard, s.FreePullToday > 0 ? "今日免费" : "免费祈愿", new Vector2(196f, 76f), new Vector2(-224f, btnY), BtnSkin.Green, () =>
            {
                if (s.FreePullToday > 0) DoRecruit(1, true);
                else Profile.WatchRewardedAd("free_recruit", () => DoRecruit(1, true));
            }, 23, null, s.FreePullToday > 0);

            string oneTxt = s.Scroll >= 1 ? "单抽 (1券)" : $"单抽 ({SrpgBalance.Current.SinglePullGem})";
            UiKit.GlossyBtn(stageCard, oneTxt, new Vector2(202f, 76f), new Vector2(-12f, btnY), BtnSkin.Blue, () => DoRecruit(1, false), 22, s.Scroll >= 1 ? "ic_scroll" : "ic_gem");

            string tenTxt = s.Scroll >= 10 ? "十连 (10券)" : $"十连 ({SrpgBalance.Current.TenPullGem})";
            UiKit.GlossyBtn(stageCard, tenTxt, new Vector2(232f, 78f), new Vector2(218f, btnY), BtnSkin.Yellow, () => DoRecruit(10, false), 23, s.Scroll >= 10 ? "ic_scroll" : "ic_gem");

            // 下半区：信物工坊（3×2 满编 6 格商业商店卡：英雄碎片 + 战备物资，饱满不空旷）
            var shopShell = UiKit.WoodBoard(_pageArea, new Vector2(702f, shopH), new Vector2(0f, botY), "CreditShopShell");
            float shopBanY = shopH * 0.5f - 82f;
            var shopBanner = UiKit.CoverFrame(shopShell, "ui_stage_shop_banner", new Vector2(636f, 96f), new Vector2(0f, shopBanY), Theme.Hex("7EC8F8"), true, "ShopBanner");
            UiKit.RawBox(shopBanner, new Vector2(360f, 88f), new Vector2(-134f, 0f), new Color(0.05f, 0.12f, 0.22f, 0.45f), ArtCache.Rounded, "BannerLeftDim");
            UiKit.Label(shopBanner, "圣殿信物工坊", 28, Color.white, new Vector2(-156f, 18f), new Vector2(290f, 38f), TextAnchor.MiddleLeft, true, true);
            var credPill = UiKit.SlicedBox(shopBanner, "ui_9s_dark_pill", new Vector2(308f, 34f), new Vector2(-148f, -20f), Color.white, "CredPill");
            UiKit.Label(credPill.transform, $"祈愿积分：{s.RecruitCredits}  (碎片半价)", 17, Theme.Gold, Vector2.zero, new Vector2(294f, 28f), TextAnchor.MiddleCenter, true, true);

            var owned = new List<HeroId>();
            for (int i = 0; i < SrpgCatalog.HeroCount; i++)
                if (s.HeroStar[i] > 0) owned.Add((HeroId)i);
            owned.Sort((a, b) => SrpgCatalog.Hero(b).Rarity.CompareTo(SrpgCatalog.Hero(a).Rarity));

            float row1Y = shopBanY - 144f;
            float row2Y = row1Y - 178f;

            int shardSlots = Mathf.Min(3, owned.Count);
            for (int i = 0; i < shardSlots; i++)
            {
                var h = owned[i];
                var hd = SrpgCatalog.Hero(h);
                bool halfActive = s.WeeklyShardBought[(int)h] < 15;
                float ox = -208f + i * 208f;

                var mCard = UiKit.SlicedBox(shopShell, "ui_9s_merch_card", new Vector2(198f, 166f), new Vector2(ox, row1Y), Color.white, "Merch_" + h).rectTransform;
                UiKit.RaritySlot(mCard, Theme.HeroRarityTier(hd.Rarity), hd.Art, new Vector2(72f, 72f), new Vector2(0f, 38f), "×5");
                UiKit.Label(mCard, $"{hd.Name}碎片", 19, Theme.TextDark, new Vector2(0f, -10f), new Vector2(182f, 26f), TextAnchor.MiddleCenter, true, false);

                if (halfActive)
                {
                    var disc = UiKit.Icon(mCard, "ui_discount_tag", new Vector2(54f, 54f), new Vector2(72f, 58f));
                    UiKit.Label(disc.transform, "半价", 16, Color.white, Vector2.zero, new Vector2(48f, 30f), TextAnchor.MiddleCenter, true, true);
                }

                int totalCost = SrpgMeta.ShardCreditPrice(s, h) * 5;
                UiKit.Icon(mCard, "ic_scroll", new Vector2(28f, 28f), new Vector2(-50f, -54f));
                UiKit.Label(mCard, $"{totalCost} 积分", 21, Theme.Hex("D93829"), new Vector2(14f, -54f), new Vector2(132f, 32f), TextAnchor.MiddleCenter, true, true);

                var capH = h;
                UiKit.TapArea(mCard, () =>
                {
                    if (SrpgMeta.ExchangeShardWithCredits(s, capH, 5))
                    {
                        SrpgAudio.Play("sfx_buy");
                        Profile.Save();
                        UiKit.Toast($"兑换成功：{hd.Name}碎片 +5！");
                        Rebuild();
                    }
                    else UiKit.Toast("祈愿积分不足，进行圣殿祈愿可获赠积分！");
                });
            }

            (string Title, string Icon, int Rar, string Badge, int Cost, Action Grant)[] supplyOffers =
            {
                ("战备秘匣", "ui_crest_chest", 5, "×2", 25, () => { s.EquipBoxes += 2; UiKit.Toast("兑换成功：军团战备秘匣 +2！"); }),
                ("圣印粉尘袋", "ui_crest_wings", 4, "+45", 20, () => { s.SealDust += 45; UiKit.Toast("兑换成功：圣印粉尘 +45！"); }),
                ("战术秘典残页", "ic_tome", 4, "+4", 20, () => { s.TomePage += 4; UiKit.Toast("兑换成功：战术秘典残页 +4！"); })
            };
            for (int j = 0; j < 3; j++)
            {
                var sp = supplyOffers[j];
                float ox = -208f + j * 208f;
                var mCard = UiKit.SlicedBox(shopShell, "ui_9s_merch_card", new Vector2(198f, 166f), new Vector2(ox, row2Y), Color.white, "Supply_" + j).rectTransform;
                UiKit.RaritySlot(mCard, sp.Rar, sp.Icon, new Vector2(72f, 72f), new Vector2(0f, 38f), sp.Badge);
                UiKit.Label(mCard, sp.Title, 19, Theme.TextDark, new Vector2(0f, -10f), new Vector2(182f, 26f), TextAnchor.MiddleCenter, true, false);
                UiKit.Icon(mCard, "ic_scroll", new Vector2(28f, 28f), new Vector2(-50f, -54f));
                UiKit.Label(mCard, $"{sp.Cost} 积分", 21, Theme.Hex("D93829"), new Vector2(14f, -54f), new Vector2(132f, 32f), TextAnchor.MiddleCenter, true, true);

                int cost = sp.Cost;
                var grant = sp.Grant;
                UiKit.TapArea(mCard, () =>
                {
                    if (s.RecruitCredits >= cost)
                    {
                        s.RecruitCredits -= cost;
                        SrpgAudio.Play("sfx_buy");
                        grant();
                        Profile.Save();
                        Rebuild();
                    }
                    else UiKit.Toast("祈愿积分不足，进行圣殿祈愿可获赠积分！");
                });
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

        // ==================== Tab 1: 20 英雄战棋名册（改为 3列×2行=6张巨幅肖像卡/页，彻底告别拥挤！） ====================

        void BuildRosterTab(SaveData s, float pageH)
        {
            float topTitleY = pageH * 0.5f - 48f;
            UiKit.WingedPlaque(_pageArea, "战棋英雄名册", new Vector2(-118f, topTitleY), new Vector2(392f, 88f), 28);
            var sqPill = UiKit.SlicedBox(_pageArea, "ui_9s_dark_pill", new Vector2(238f, 48f), new Vector2(218f, topTitleY), Color.white, "SqCap");
            UiKit.Label(sqPill.transform, $"编队 {s.Squad.Count}/{SrpgMeta.MaxDeployCap(s)} · 魂晶 {FormatNum(s.Soul)}", 19, Theme.Gold, Vector2.zero, new Vector2(224f, 40f), TextAnchor.MiddleCenter, true, true);

            float boardH = Mathf.Max(820f, pageH - 108f);
            var shell = UiKit.WoodBoard(_pageArea, new Vector2(702f, boardH), new Vector2(0f, -48f), "RosterBoard");

            string[] filters = { "全部", "剑士", "弓手", "盾卫", "骑兵", "法师", "辅助" };
            for (int i = 0; i < filters.Length; i++)
            {
                int fVal = i - 1;
                bool on = _heroFilterClass == fVal;
                int cap = fVal;
                UiKit.GlossyBtn(shell, filters[i], new Vector2(88f, 48f), new Vector2(-270f + i * 90f, boardH * 0.5f - 66f), on ? BtnSkin.TabActive : BtnSkin.TabIdle, () =>
                {
                    _heroFilterClass = cap;
                    _heroPage = 0;
                    Rebuild();
                }, 19);
            }

            var filtered = new List<HeroDef>();
            foreach (var h in SrpgCatalog.Heroes)
            {
                if (_heroFilterClass < 0) filtered.Add(h);
                else if (_heroFilterClass == 5 && (h.Class == UnitClass.Healer || h.Class == UnitClass.Bard || h.Class == UnitClass.Flyer)) filtered.Add(h);
                else if ((int)h.Class == _heroFilterClass) filtered.Add(h);
            }

            filtered.Sort((a, b) =>
            {
                int oa = s.HeroStar[(int)a.Id] > 0 ? 1 : 0;
                int ob = s.HeroStar[(int)b.Id] > 0 ? 1 : 0;
                if (oa != ob) return ob.CompareTo(oa);
                if (a.Rarity != b.Rarity) return b.Rarity.CompareTo(a.Rarity);
                return a.Id.CompareTo(b.Id);
            });

            // 改为每页 6 张巨幅立绘卡（3列 × 2行），立绘、字号与进度条全面放大！
            int perPage = 6;
            int maxPage = Mathf.Max(0, (filtered.Count - 1) / perPage);
            _heroPage = Mathf.Clamp(_heroPage, 0, maxPage);
            int start = _heroPage * perPage;

            float cardH = Mathf.Clamp((boardH - 220f) * 0.48f, 296f, 356f);
            float rowGap = cardH + 22f;

            for (int slot = 0; slot < perPage && start + slot < filtered.Count; slot++)
            {
                var hd = filtered[start + slot];
                int idx = (int)hd.Id;
                bool owned = s.HeroStar[idx] > 0;
                bool inSquad = s.Squad.Contains(idx);
                int star = s.HeroStar[idx];
                int needShard = owned ? SrpgMeta.ShardNeedForNextStar(star) : 10;
                bool canStarOrSummon = (!owned && s.HeroShards[idx] >= 10) || (owned && star < 5 && s.HeroShards[idx] >= needShard);

                float cx = -210f + (slot % 3) * 210f;
                float cy = (rowGap * 0.5f + 12f) - (slot / 3) * rowGap;

                string rightTag = inSquad ? "出战" : (owned ? $"Lv.{s.HeroLv[idx]}" : null);
                string lvCorner = (inSquad && owned) ? $"Lv.{s.HeroLv[idx]}" : null;
                string nameLine = owned
                    ? $"{hd.Name} <color=#D97706>{new string('★', star)}</color>"
                    : $"{hd.Name} <color=#7C6E60>·{Theme.RarityLabel(hd.Rarity)}</color>";
                float ratio = star >= 5 ? 1f : Mathf.Clamp01(s.HeroShards[idx] / (float)Mathf.Max(1, needShard));
                string barStr = !owned
                    ? $"招募 {s.HeroShards[idx]}/10"
                    : (star >= 5 ? "★5 已满阶" : $"碎片 {s.HeroShards[idx]}/{needShard}");

                var capHero = hd.Id;
                UiKit.HeroPortraitCard(
                    shell,
                    hd.Rarity,
                    hd.Art,
                    SrpgCatalog.ClassName(hd.Class),
                    rightTag,
                    inSquad,
                    nameLine,
                    barStr,
                    ratio,
                    new Vector2(204f, cardH),
                    new Vector2(cx, cy),
                    owned,
                    canStarOrSummon,
                    () => HubModals.OpenHeroDetailModal(this, capHero),
                    lvCorner);
            }

            float pagerY = -boardH * 0.5f + 58f;
            UiKit.GlossyBtn(shell, "◀ 上一页", new Vector2(174f, 54f), new Vector2(-176f, pagerY), BtnSkin.Blue, () => { _heroPage = Mathf.Max(0, _heroPage - 1); Rebuild(); }, 21);
            UiKit.Label(shell, $"第 {_heroPage + 1} / {maxPage + 1} 页", 23, Theme.TextDark, new Vector2(0f, pagerY), new Vector2(160f, 40f), TextAnchor.MiddleCenter, true, false);
            UiKit.GlossyBtn(shell, "下一页 ▶", new Vector2(174f, 54f), new Vector2(176f, pagerY), BtnSkin.Blue, () => { _heroPage = Mathf.Min(maxPage, _heroPage + 1); Rebuild(); }, 21);
        }

        // ==================== Tab 3: 军团战备（大尺寸槽位、12孔/页圣印、2×2学院研习卡） ====================

        void BuildWarGearTab(SaveData s, float pageH)
        {
            float subBarH = 76f;
            float bodyH = pageH - subBarH - 8f;
            var content = UiKit.MakeRect(_pageArea, "WarGearBody");
            UiKit.Stretch(content, 0f, subBarH + 8f, 0f, 0f);

            switch (_gearSubTab)
            {
                case 0: BuildForgeAndChestSub(content, s, bodyH); break;
                case 1: BuildSealsSub(content, s, bodyH); break;
                case 2: BuildBannerSub(content, s, bodyH); break;
                case 3: BuildAcademySub(content, s, bodyH); break;
            }

            var subBar = UiKit.MakeRect(_pageArea, "GearSubTabs");
            subBar.anchorMin = new Vector2(0f, 0f);
            subBar.anchorMax = new Vector2(1f, 0f);
            subBar.pivot = new Vector2(0.5f, 0f);
            subBar.sizeDelta = new Vector2(0f, subBarH);
            subBar.anchoredPosition = Vector2.zero;

            string[] subs = { "锻造开箱", "纹章圣印", "誓约战旗", "战术学院" };
            for (int i = 0; i < 4; i++)
            {
                bool on = _gearSubTab == i;
                int cap = i;
                bool dot = (i == 0 && s.EquipBoxes > 0) || (i == 1 && s.BagSeals.Count > 0) || (i == 3 && s.TomePage >= 4);
                UiKit.GlossyBtn(subBar, subs[i], new Vector2(168f, 60f), new Vector2(-261f + i * 174f, 0f), on ? BtnSkin.TabActive : BtnSkin.TabIdle, () =>
                {
                    _gearSubTab = cap;
                    Rebuild();
                }, 21, null, dot);
            }
        }

        void BuildForgeAndChestSub(RectTransform root, SaveData s, float bodyH)
        {
            float stageH = 382f;
            float stageY = bodyH * 0.5f - stageH * 0.5f - 4f;
            var forgeStage = UiKit.CoverFrame(root, "ui_stage_forge", new Vector2(702f, stageH), new Vector2(0f, stageY), Theme.Hex("3D291C"), true, "ForgeStage");
            UiKit.WingedPlaque(forgeStage, "统帅锻造台", new Vector2(0f, 146f), new Vector2(376f, 86f), 28);

            var ironPill = UiKit.SlicedBox(forgeStage, "ui_9s_dark_pill", new Vector2(356f, 38f), new Vector2(0f, -154f), Color.white, "IronInfo");
            UiKit.Label(ironPill.transform, $"锻造铁矿：{s.Iron}  ·  上限 Lv.{SrpgMeta.ForgeCap(s)}", 19, Theme.Gold, Vector2.zero, new Vector2(340f, 32f), TextAnchor.MiddleCenter, true, true);

            for (int i = 0; i < 6; i++)
            {
                float gx = i < 3 ? -266f : 266f;
                float gy = 76f - (i % 3) * 108f;
                var eq = s.EquippedGears[i];
                int r = eq != null && eq.Rarity > 0 ? eq.Rarity + 1 : 1;
                int lv = s.GearForgeLv[i];
                int capSlot = i;
                bool canForge = lv < SrpgMeta.ForgeCap(s) && s.Iron >= SrpgMeta.ForgeIronCost(lv) && s.Gold >= SrpgMeta.ForgeGoldCost(lv);

                UiKit.RaritySlot(
                    forgeStage,
                    r,
                    SrpgMeta.EquipSlotIcons[i],
                    new Vector2(102f, 102f),
                    new Vector2(gx, gy),
                    $"+{lv}级",
                    SrpgMeta.EquipSlotNames[i],
                    () => HubModals.OpenGearDetailModal(this, capSlot),
                    grayOut: eq == null || eq.Rarity <= 0,
                    redDot: canForge);
            }

            float lowerH = bodyH - stageH - 18f;
            float lowerCenterY = -bodyH * 0.5f + lowerH * 0.5f + 4f;

            if (s.HasPendingGear && s.PendingGear != null)
            {
                var pg = s.PendingGear;
                var cur = s.EquippedGears[pg.Slot];
                int fLv = s.GearForgeLv[pg.Slot];

                var oldCard = UiKit.ParchmentCard(root, new Vector2(702f, 218f), new Vector2(0f, lowerCenterY + 148f), "OldGearCard");
                UiKit.SectionBanner(oldCard, "已穿戴战备", new Vector2(644f, 40f), new Vector2(0f, 76f), false, 21);
                int oldR = cur != null && cur.Rarity > 0 ? cur.Rarity + 1 : 1;
                UiKit.RaritySlot(oldCard, oldR, SrpgMeta.EquipSlotIcons[pg.Slot], new Vector2(110f, 110f), new Vector2(-244f, -20f), $"+{fLv}级", SrpgMeta.EquipSlotNames[pg.Slot], grayOut: cur == null || cur.Rarity <= 0);

                string oldTitle = cur != null && cur.Rarity > 0
                    ? $"{Theme.GearRarityLabel(cur.Rarity)}·{SrpgMeta.EquipSlotNames[pg.Slot]}"
                    : $"未穿戴 [{SrpgMeta.EquipSlotNames[pg.Slot]}]";
                int oldScore = cur != null && cur.Rarity > 0 ? Mathf.RoundToInt(cur.MainPct * 1200f + cur.Rarity * 65f) : 0;
                UiKit.Label(oldCard, $"{oldTitle}   <color=#34C749>战力 {oldScore}</color>", 22, Theme.TextDark, new Vector2(56f, 30f), new Vector2(448f, 32f), TextAnchor.MiddleLeft, true, false);
                UiKit.StatRow(oldCard, "ui_stat_atk", "主属性加成", cur != null && cur.Rarity > 0 ? $"+{cur.MainPct * 100f:0.1}%" : "+0%", new Vector2(448f, 42f), new Vector2(56f, -14f), Color.white);
                UiKit.StatRow(oldCard, "ui_stat_spd", "附魔词条", cur != null && cur.Rarity > 0 ? SrpgMeta.SealStatText((SealStat)cur.SubKind, cur.SubVal) : "无词条", new Vector2(448f, 42f), new Vector2(56f, -62f), Color.white);

                var newCard = UiKit.ParchmentCard(root, new Vector2(702f, 218f), new Vector2(0f, lowerCenterY - 78f), "NewGearCard");
                UiKit.SectionBanner(newCard, "新开出战备", new Vector2(644f, 40f), new Vector2(0f, 76f), true, 21);
                UiKit.RaritySlot(newCard, pg.Rarity + 1, SrpgMeta.EquipSlotIcons[pg.Slot], new Vector2(110f, 110f), new Vector2(-244f, -20f), $"+{fLv}级", SrpgMeta.EquipSlotNames[pg.Slot]);

                int newScore = Mathf.RoundToInt(pg.MainPct * 1200f + pg.Rarity * 65f);
                bool better = newScore > oldScore;
                UiKit.Label(newCard, $"{Theme.GearRarityLabel(pg.Rarity)}·{SrpgMeta.EquipSlotNames[pg.Slot]}   <color=#28B846>战力 {newScore}{(better ? " ↑" : "")}</color>", 22, Theme.TextDark, new Vector2(56f, 30f), new Vector2(448f, 32f), TextAnchor.MiddleLeft, true, false);
                UiKit.StatRow(newCard, "ui_stat_atk", "主属性加成", $"+{pg.MainPct * 100f:0.1}%", new Vector2(448f, 42f), new Vector2(56f, -14f), better ? Theme.StatGreen : Color.white, better);
                UiKit.StatRow(newCard, "ui_stat_spd", "附魔词条", SrpgMeta.SealStatText((SealStat)pg.SubKind, pg.SubVal), new Vector2(448f, 42f), new Vector2(56f, -62f), Theme.StatCyan, better);

                UiKit.GlossyBtn(root, $"熔炼 (+{4 + pg.Rarity * 3}铁矿)", new Vector2(304f, 80f), new Vector2(-168f, lowerCenterY - 238f), BtnSkin.Red, () =>
                {
                    SrpgMeta.MeltPendingGear(s);
                    Profile.Save();
                    Rebuild();
                }, 25);

                UiKit.GlossyBtn(root, "替换穿戴", new Vector2(304f, 80f), new Vector2(168f, lowerCenterY - 238f), BtnSkin.Green, () =>
                {
                    SrpgAudio.Play("sfx_equip");
                    SrpgMeta.AcceptPendingGear(s);
                    Profile.Save();
                    Rebuild();
                }, 27);
            }
            else
            {
                float panelH = Mathf.Max(490f, lowerH);
                var boxPanel = UiKit.WoodBoard(root, new Vector2(702f, panelH), new Vector2(0f, lowerCenterY), "ChestWorkshop");
                UiKit.SectionBanner(boxPanel, "军团战备秘匣 · 开箱铸装", new Vector2(616f, 44f), new Vector2(0f, panelH * 0.5f - 66f), false, 22);

                var chestImg = UiKit.Icon(boxPanel, "ui_crest_chest", new Vector2(182f, 168f), new Vector2(-190f, 48f));
                chestImg.gameObject.AddComponent<CampBobFx>().ScaleY = 0.025f;

                var lo = SrpgMeta.BuildArmyLoadout(s, false);
                UiKit.StatRow(boxPanel, "ui_stat_atk", "军团攻击", $"+{Mathf.RoundToInt(lo.GlobalAtkPct * 100f)}%", new Vector2(376f, 46f), new Vector2(108f, 110f), Theme.StatGreen);
                UiKit.StatRow(boxPanel, "ui_stat_hp", "军团生命", $"+{Mathf.RoundToInt(lo.GlobalHpPct * 100f)}%", new Vector2(376f, 46f), new Vector2(108f, 54f), Theme.StatGreen);
                UiKit.StatRow(boxPanel, "ui_stat_def", "军团护甲", $"+{Mathf.RoundToInt(lo.GlobalDefPct * 100f)}%", new Vector2(376f, 46f), new Vector2(108f, -2f), Theme.StatCyan);

                UiKit.Label(boxPanel, $"秘匣等级 Lv.{s.ChestLevel}（累计开箱自动升级，高品传说/神话率飙升！）\n点击上方任意部位装备可查看详情并强化等级。", 19, Theme.TextBrown, new Vector2(0f, -78f), new Vector2(616f, 64f), TextAnchor.MiddleCenter, false, false);

                UiKit.GlossyBtn(boxPanel, s.EquipBoxes > 0 ? $"开启战备秘匣 (剩 {s.EquipBoxes})" : "免费补领 2 个秘匣", new Vector2(452f, 84f), new Vector2(0f, -172f), s.EquipBoxes > 0 ? BtnSkin.Yellow : BtnSkin.Green, () =>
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
                            UiKit.Toast("已补领 2 个军团战备秘匣！");
                            Rebuild();
                        });
                    }
                }, 26, "ic_chest", s.EquipBoxes > 0);
            }
        }

        void BuildSealsSub(RectTransform root, SaveData s, float bodyH)
        {
            float stageH = 248f;
            float stageY = bodyH * 0.5f - stageH * 0.5f - 4f;
            var stage = UiKit.CoverFrame(root, "ui_stage_radial", new Vector2(702f, stageH), new Vector2(0f, stageY), Theme.Hex("194859"), true, "SealStage");
            UiKit.WingedPlaque(stage, "纹章圣印盘", new Vector2(0f, 82f), new Vector2(360f, 82f), 27);
            var wingIc = UiKit.Icon(stage, "ui_crest_wings", new Vector2(176f, 132f), new Vector2(0f, -10f));
            wingIc.gameObject.AddComponent<CampBobFx>();
            var infoPill = UiKit.SlicedBox(stage, "ui_9s_dark_pill", new Vector2(468f, 38f), new Vector2(0f, -96f), Color.white, "DustPill");
            UiKit.Label(infoPill.transform, $"圣印粉尘：{s.SealDust}   ·   待镶圣印：{s.BagSeals.Count} 枚", 19, Theme.Gold, Vector2.zero, new Vector2(448f, 32f), TextAnchor.MiddleCenter, true, true);

            float cardH = Mathf.Max(610f, bodyH - stageH - 18f);
            float cardY = -bodyH * 0.5f + cardH * 0.5f + 4f;
            var card = UiKit.ParchmentCard(root, new Vector2(702f, cardH), new Vector2(0f, cardY), "SealMatrixCard");

            // 分两页展示（每页 4列×3行 = 12枚大尺寸圣印格，彻底告别密密麻麻的24小格！）
            _sealPage = Mathf.Clamp(_sealPage, 0, 1);
            UiKit.GlossyBtn(card, "外环 1-12孔", new Vector2(216f, 48f), new Vector2(-124f, cardH * 0.5f - 48f), _sealPage == 0 ? BtnSkin.TabActive : BtnSkin.TabIdle, () =>
            {
                _sealPage = 0;
                if (_selectedSocket >= 12) _selectedSocket = 0;
                Rebuild();
            }, 21);
            UiKit.GlossyBtn(card, "内环 13-24孔", new Vector2(216f, 48f), new Vector2(124f, cardH * 0.5f - 48f), _sealPage == 1 ? BtnSkin.TabActive : BtnSkin.TabIdle, () =>
            {
                _sealPage = 1;
                if (_selectedSocket < 12) _selectedSocket = 12;
                Rebuild();
            }, 21);

            float slotRowStep = Mathf.Clamp((cardH - 290f) / 3f, 108f, 136f);
            int baseIdx = _sealPage * 12;
            for (int slot = 0; slot < 12; slot++)
            {
                int i = baseIdx + slot;
                float sx = -231f + (slot % 4) * 154f;
                float sy = (cardH * 0.5f - 140f) - (slot / 4) * slotRowStep;
                var seal = s.SocketSeals[i];
                bool has = seal != null && seal.Rarity > 0;
                bool sel = _selectedSocket == i;
                int cap = i;
                UiKit.RaritySlot(
                    card,
                    has ? seal.Rarity + 1 : 1,
                    has ? "ic_seal" : null,
                    new Vector2(sel ? 142f : 134f, sel ? 102f : 96f),
                    new Vector2(sx, sy),
                    has ? SrpgMeta.SealStatText((SealStat)seal.Stat, seal.Value) : $"孔位 {i + 1}",
                    sel ? "当前" : null,
                    () => { _selectedSocket = cap; Rebuild(); },
                    grayOut: !has);
            }

            var curSeal = s.SocketSeals[_selectedSocket];
            float infoY = -cardH * 0.5f + 148f;
            string curTxt = (curSeal != null && curSeal.Rarity > 0)
                ? $"孔位 #{_selectedSocket + 1}：【{Theme.GearRarityLabel(curSeal.Rarity)}圣印】 {SrpgMeta.SealStatText((SealStat)curSeal.Stat, curSeal.Value)}"
                : $"孔位 #{_selectedSocket + 1} 空置（点击下方【镶嵌】自动装入最高品圣印）";
            UiKit.SubRowBox(card, new Vector2(648f, 54f), new Vector2(0f, infoY), "CurSealRow");
            UiKit.Label(card, curTxt, 21, Theme.TextDark, new Vector2(0f, infoY), new Vector2(620f, 46f), TextAnchor.MiddleCenter, true, false);

            float actY = -cardH * 0.5f + 64f;
            UiKit.GlossyBtn(card, "镶嵌圣印", new Vector2(204f, 68f), new Vector2(-216f, actY), BtnSkin.Yellow, () =>
            {
                if (s.BagSeals.Count == 0) { UiKit.Toast("背包暂无圣印，通关章节或扫荡可获圣印"); return; }
                s.BagSeals.Sort((a, b) => b.Rarity.CompareTo(a.Rarity));
                SrpgMeta.EquipSealFromBag(s, 0, _selectedSocket);
                SrpgAudio.Play("sfx_emblem_inscribe");
                Profile.Save();
                Rebuild();
            }, 22, null, s.BagSeals.Count > 0);

            UiKit.GlossyBtn(card, "五合一升阶", new Vector2(204f, 68f), new Vector2(0f, actY), BtnSkin.Blue, () =>
            {
                int m = SrpgMeta.MergeBagSealsFiveInOne(s, new Wujin.Sim.Rng(Environment.TickCount));
                if (m > 0) { SrpgAudio.Play("sfx_levelup"); Profile.Save(); UiKit.Toast($"已合成升阶 {m} 枚高阶圣印！"); Rebuild(); }
                else UiKit.Toast("背包内同品质满 5 枚即可自动升阶");
            }, 22);

            UiKit.GlossyBtn(card, "粉尘洗炼", new Vector2(204f, 68f), new Vector2(216f, actY), BtnSkin.Mint, () =>
            {
                if (SrpgMeta.ReforgeSocketSeal(s, _selectedSocket, new Wujin.Sim.Rng(Environment.TickCount)))
                {
                    SrpgAudio.Play("sfx_emblem_inscribe");
                    Profile.Save();
                    Rebuild();
                }
                else UiKit.Toast("需先镶嵌圣印且拥有足够圣印粉尘");
            }, 22);
        }

        void BuildBannerSub(RectTransform root, SaveData s, float bodyH)
        {
            float stageH = 316f;
            float stageY = bodyH * 0.5f - stageH * 0.5f - 4f;
            var stage = UiKit.CoverFrame(root, "ui_stage_radial", new Vector2(702f, stageH), new Vector2(0f, stageY), Theme.Hex("194859"), true, "BannerStage");
            UiKit.WingedPlaque(stage, "誓约战旗", new Vector2(0f, 114f), new Vector2(356f, 82f), 27);

            var plate = UiKit.Icon(stage, "ui_nameplate_brown", new Vector2(214f, 46f), new Vector2(0f, 48f));
            plate.preserveAspect = false;
            UiKit.Label(plate.transform, $"誓约第 {s.BannerTier} 阶", 21, Color.white, Vector2.zero, new Vector2(194f, 38f), TextAnchor.MiddleCenter, true, true);

            var banIc = UiKit.Icon(stage, "ui_crest_banner", new Vector2(174f, 180f), new Vector2(0f, -44f));
            banIc.gameObject.AddComponent<CampBobFx>().ScaleY = 0.025f;

            UiKit.GlossyBtn(stage, s.BannerTier >= 5 ? "已满阶" : $"升阶 ({35 * s.BannerTier}魂)", new Vector2(186f, 56f), new Vector2(236f, -110f), s.BannerTier >= 5 ? BtnSkin.Gray : BtnSkin.Green, () =>
            {
                if (SrpgMeta.UpgradeBannerTier(s)) { SrpgAudio.Play("sfx_levelup"); Profile.Save(); Rebuild(); }
                else UiKit.Toast("魂晶或金币不足，或已达最高旗阶");
            }, 20);

            var lockPill = UiKit.SlicedBox(stage, "ui_9s_dark_pill", new Vector2(228f, 38f), new Vector2(-216f, -114f), Color.white, "LockStone");
            UiKit.Label(lockPill.transform, $"锁词晶石：{s.BannerLock}", 19, Theme.Gold, Vector2.zero, new Vector2(210f, 32f), TextAnchor.MiddleCenter, true, true);

            float cardH = Mathf.Max(570f, bodyH - stageH - 18f);
            float cardY = -bodyH * 0.5f + cardH * 0.5f + 4f;
            var card = UiKit.ParchmentCard(root, new Vector2(702f, cardH), new Vector2(0f, cardY), "BannerCard");
            string passive = s.BannerTier >= 2 ? "已激活：每战首次我方濒死免死并套25%护盾" : "升至第 2 阶解锁【全队濒死免死护盾】特权";
            UiKit.SectionBanner(card, passive, new Vector2(648f, 44f), new Vector2(0f, cardH * 0.5f - 48f), true, 19);

            for (int i = 0; i < 4; i++)
            {
                var af = s.BannerAffixes[i];
                var row = UiKit.TaskCard(card, new Vector2(648f, 92f), new Vector2(0f, (cardH * 0.5f - 134f) - i * 100f), "Af_" + i);
                UiKit.RaritySlot(row, af.Rarity + 1, "ic_banner", new Vector2(74f, 74f), new Vector2(-270f, 2f), Theme.GearRarityLabel(af.Rarity));
                UiKit.Label(row, SrpgMeta.BannerStatText((BannerStat)af.Stat, af.Value), 24, Theme.TextDark, new Vector2(-10f, 2f), new Vector2(360f, 48f), TextAnchor.MiddleLeft, true, false);

                UiKit.GlossyBtn(row, af.Locked ? "已锁定" : "未锁定", new Vector2(146f, 54f), new Vector2(234f, 2f), af.Locked ? BtnSkin.Red : BtnSkin.Blue, () =>
                {
                    af.Locked = !af.Locked;
                    Profile.Save();
                    Rebuild();
                }, 20, af.Locked ? "icon_lock" : null);
            }

            UiKit.GlossyBtn(card, "洗炼未锁定词条 (120金币)", new Vector2(440f, 80f), new Vector2(0f, -cardH * 0.5f + 64f), BtnSkin.Yellow, () =>
            {
                if (SrpgMeta.RerollBanner(s, new Wujin.Sim.Rng(Environment.TickCount)))
                {
                    SrpgAudio.Play("sfx_emblem_inscribe");
                    Profile.Save();
                    Rebuild();
                }
                else UiKit.Toast("金币/锁词晶石不足，或不能同时锁定全部4条");
            }, 25);
        }

        void BuildAcademySub(RectTransform root, SaveData s, float bodyH)
        {
            float stageH = 200f;
            float stageY = bodyH * 0.5f - stageH * 0.5f - 4f;
            var stage = UiKit.CoverFrame(root, "ui_stage_sanctuary", new Vector2(702f, stageH), new Vector2(0f, stageY), Theme.Hex("1F324A"), true, "AcadStage");
            UiKit.WingedPlaque(stage, "皇家战术学院", new Vector2(0f, 48f), new Vector2(392f, 84f), 27);
            var tomePill = UiKit.SlicedBox(stage, "ui_9s_dark_pill", new Vector2(396f, 40f), new Vector2(0f, -52f), Color.white, "TomePill");
            UiKit.Label(tomePill.transform, $"战术秘典：{s.TomePage} 卷  ·  通关主线掉落", 20, Theme.Gold, Vector2.zero, new Vector2(376f, 34f), TextAnchor.MiddleCenter, true, true);

            float cardH = Mathf.Max(660f, bodyH - stageH - 18f);
            float cardY = -bodyH * 0.5f + cardH * 0.5f + 4f;
            var card = UiKit.ParchmentCard(root, new Vector2(702f, cardH), new Vector2(0f, cardY), "AcadCard");

            // 每页 4 项大卡片（2列 × 2行），字号清晰舒展
            _acadPage = Mathf.Clamp(_acadPage, 0, 1);
            int st = _acadPage * 4;
            for (int slot = 0; slot < 4 && st + slot < 8; slot++)
            {
                int i = st + slot;
                var kind = (TechKind)i;
                int lv = s.TechLv[i];
                int max = SrpgMeta.TechMaxLv[i];
                float tx = (slot % 2 == 0) ? -164f : 164f;
                float ty = (cardH * 0.5f - 156f) - (slot / 2) * 246f;

                var item = UiKit.TaskCard(card, new Vector2(316f, 224f), new Vector2(tx, ty), "Tech_" + i);
                UiKit.RaritySlot(item, i == 0 ? 5 : 3, i == 0 ? "ui_nav_battle" : "ic_tome", new Vector2(80f, 80f), new Vector2(-104f, 52f), $"{lv}/{max}");
                UiKit.Label(item, SrpgMeta.TechNames[i], 23, Theme.TextDark, new Vector2(34f, 66f), new Vector2(186f, 32f), TextAnchor.MiddleLeft, true, false);
                UiKit.Label(item, SrpgMeta.TechDesc(kind, lv), 18, Theme.TextBrown, new Vector2(0f, -2f), new Vector2(284f, 58f), TextAnchor.MiddleLeft, false, false);

                bool maxed = lv >= max;
                int needP = SrpgMeta.TechCostPage(kind, lv);
                int needG = SrpgMeta.TechCostGold(kind, lv);
                bool canUp = !maxed && s.TomePage >= needP && s.Gold >= needG;
                string btnTxt = maxed ? "已研习满级" : $"研习 ({needP}典/{needG}金)";
                var capK = kind;
                UiKit.GlossyBtn(item, btnTxt, new Vector2(284f, 56f), new Vector2(0f, -72f), maxed ? BtnSkin.Gray : (canUp ? BtnSkin.Yellow : BtnSkin.Blue), () =>
                {
                    if (SrpgMeta.UpgradeTech(s, capK))
                    {
                        SrpgAudio.Play("sfx_levelup");
                        Profile.Save();
                        UiKit.Toast($"研习成功：{SrpgMeta.TechNames[(int)capK]} 提升！");
                        Rebuild();
                    }
                    else if (!maxed) UiKit.Toast("战术秘典或金币不足！通关主线章节可获秘典");
                }, 20, null, canUp);
            }

            float pagerY = -cardH * 0.5f + 56f;
            UiKit.GlossyBtn(card, "◀ 核心编制篇", new Vector2(204f, 52f), new Vector2(-160f, pagerY), _acadPage == 0 ? BtnSkin.TabActive : BtnSkin.TabIdle, () => { _acadPage = 0; Rebuild(); }, 20);
            UiKit.GlossyBtn(card, "进阶战术篇 ▶", new Vector2(204f, 52f), new Vector2(160f, pagerY), _acadPage == 1 ? BtnSkin.TabActive : BtnSkin.TabIdle, () => { _acadPage = 1; Rebuild(); }, 20);
        }

        // ==================== Tab 4: 荣耀试炼场 & 大卡片魔物/地形图鉴 ====================

        void BuildTrialsTab(SaveData s, float pageH)
        {
            float subBarH = 76f;
            float bodyH = pageH - subBarH - 8f;
            var content = UiKit.MakeRect(_pageArea, "TrialsBody");
            UiKit.Stretch(content, 0f, subBarH + 8f, 0f, 0f);

            float topPlaqueY = bodyH * 0.5f - 48f;

            if (_trialSubTab == 0)
            {
                UiKit.WingedPlaque(content, "荣耀试炼场", new Vector2(0f, topPlaqueY), new Vector2(376f, 88f), 28);

                float gap = Mathf.Clamp((bodyH - 130f) / 3f, 276f, 308f);
                float firstY = topPlaqueY - 76f - gap * 0.5f + 18f;

                TrialBannerCard(content, new Vector2(0f, firstY), "battle_ch6", "boss_drakelord", "无尽纹章试炼塔",
                    $"波次死战到底，每破一波自动回血强化！\n最高纪录：第 {s.EndlessBestWave} 波",
                    ("ic_soul", "魂晶"), ("ui_crest_chest", "秘匣"), "挑战试炼", () => _onEnterTrial?.Invoke(BattleMode.Endless));

                TrialBannerCard(content, new Vector2(0f, firstY - gap), "battle_ch2", "en_elite_boar", "草原围猎 · 突击",
                    "群狼与狂牙野猪王围攻，善用高地与骑兵克制斩首！",
                    ("ic_gem", "+80钻"), ("ui_crest_chest", "+2箱"), "出征围猎", () => _onEnterTrial?.Invoke(BattleMode.Hunt));

                TrialBannerCard(content, new Vector2(0f, firstY - gap * 2f), "battle_ch5", "boss_afterbell", "双首领讨伐战",
                    "直面双首领高压棋盘，检验护卫挡刀与奥义配合！",
                    ("ic_gem", "+120钻"), ("ic_soul", "+35魂"), "讨伐首领", () => _onEnterTrial?.Invoke(BattleMode.BossRush));
            }
            else if (_trialSubTab == 1)
            {
                UiKit.WingedPlaque(content, "魔物讨伐图鉴", new Vector2(0f, topPlaqueY), new Vector2(392f, 88f), 28);
                float cardH = Mathf.Max(760f, bodyH - 108f);
                var card = UiKit.ParchmentCard(content, new Vector2(702f, cardH), new Vector2(0f, -44f), "MonsterCodex");

                // 改为每页 4 张巨幅魔物档案卡（2×2），图标大、说明字号 18px 清晰易读！
                int perPage = 4;
                int maxP = (SrpgCatalog.EnemyCount - 1) / perPage;
                _codexPage = Mathf.Clamp(_codexPage, 0, maxP);
                int st = _codexPage * perPage;

                for (int i = 0; i < perPage && st + i < SrpgCatalog.EnemyCount; i++)
                {
                    var ed = SrpgCatalog.Enemies[st + i];
                    int idx = (int)ed.Id;
                    bool seen = s.SeenEnemies[idx];
                    bool claimed = s.CodexClaimed[idx];

                    float cx = (i % 2 == 0) ? -164f : 164f;
                    float ty = (cardH * 0.5f - 178f) - (i / 2) * 292f;
                    var item = UiKit.TaskCard(card, new Vector2(316f, 268f), new Vector2(cx, ty), "En_" + idx);
                    int r = ed.IsBoss ? 6 : ed.IsElite ? 4 : 2;
                    UiKit.RaritySlot(item, r, ed.Art, new Vector2(96f, 96f), new Vector2(-94f, 66f), SrpgCatalog.ClassName(ed.Class), null, null, !seen);

                    UiKit.Label(item, seen ? ed.Name : "？？？(未遭遇)", 22, Theme.TextDark, new Vector2(52f, 76f), new Vector2(176f, 32f), TextAnchor.MiddleLeft, true, false);
                    UiKit.Label(item, seen ? ed.Desc : "在战役或试炼中遭遇该魔物后解锁图鉴星钻", 18, Theme.TextBrown, new Vector2(0f, -6f), new Vector2(284f, 68f), TextAnchor.MiddleLeft, false, false);

                    var capId = ed.Id;
                    int gem = ed.IsBoss ? 60 : ed.IsElite ? 40 : 20;
                    bool canClaim = seen && !claimed;
                    string bTxt = !seen ? "尚未遭遇" : claimed ? "已领星钻" : $"领取 +{gem}钻";
                    UiKit.GlossyBtn(item, bTxt, new Vector2(284f, 56f), new Vector2(0f, -92f), canClaim ? BtnSkin.Yellow : BtnSkin.Gray, () =>
                    {
                        if (SrpgMeta.ClaimEnemyCodex(s, capId))
                        {
                            SrpgAudio.Play("sfx_soul_gain");
                            Profile.Save();
                            UiKit.Toast($"图鉴奖励：星钻 +{gem}！");
                            Rebuild();
                        }
                    }, 21, canClaim ? "ic_gem" : null, canClaim);
                }

                float pagerY = -cardH * 0.5f + 56f;
                UiKit.GlossyBtn(card, "◀ 上一页", new Vector2(172f, 54f), new Vector2(-172f, pagerY), BtnSkin.Blue, () => { _codexPage = Mathf.Max(0, _codexPage - 1); Rebuild(); }, 21);
                UiKit.Label(card, $"{_codexPage + 1} / {maxP + 1}", 23, Theme.TextDark, new Vector2(0f, pagerY), new Vector2(140f, 40f));
                UiKit.GlossyBtn(card, "下一页 ▶", new Vector2(172f, 54f), new Vector2(172f, pagerY), BtnSkin.Blue, () => { _codexPage = Mathf.Min(maxP, _codexPage + 1); Rebuild(); }, 21);
            }
            else
            {
                UiKit.WingedPlaque(content, "棋盘地形图鉴", new Vector2(0f, topPlaqueY), new Vector2(392f, 88f), 28);
                float cardH = Mathf.Max(760f, bodyH - 108f);
                var card = UiKit.ParchmentCard(content, new Vector2(702f, cardH), new Vector2(0f, -44f), "TerrainCodex");

                // 改为每页 6 张大地形卡（2列 × 3行），字号放大！
                int perPage = 6;
                int maxP = (12 - 1) / perPage;
                _codexPage = Mathf.Clamp(_codexPage, 0, maxP);
                int st = _codexPage * perPage + 1;

                for (int slot = 0; slot < perPage && st + slot <= 12; slot++)
                {
                    int i = st + slot;
                    var td = SrpgCatalog.Terrains[i];
                    bool seen = s.SeenTerrains[i];
                    bool claimed = s.TerrainCodexClaimed[i];
                    bool canClaim = seen && !claimed;

                    float cx = (slot % 2 == 0) ? -164f : 164f;
                    float cy = (cardH * 0.5f - 138f) - (slot / 2) * 208f;
                    var item = UiKit.TaskCard(card, new Vector2(316f, 194f), new Vector2(cx, cy), "Ter_" + i);
                    UiKit.RaritySlot(item, 3, td.Art, new Vector2(80f, 80f), new Vector2(-104f, 38f));
                    UiKit.Label(item, $"{td.Name}  <size=17><color=#2563EB>{td.Badge}</color></size>", 21, Theme.TextDark, new Vector2(34f, 58f), new Vector2(188f, 30f), TextAnchor.MiddleLeft, true, false);
                    UiKit.Label(item, td.Desc, 17, Theme.TextBrown, new Vector2(34f, 14f), new Vector2(188f, 52f), TextAnchor.MiddleLeft, false, false);

                    var capT = td.Id;
                    UiKit.GlossyBtn(item, !seen ? "未发现" : claimed ? "已领取" : "领取 +30钻", new Vector2(284f, 48f), new Vector2(0f, -62f), canClaim ? BtnSkin.Yellow : BtnSkin.Gray, () =>
                    {
                        if (SrpgMeta.ClaimTerrainCodex(s, capT))
                        {
                            SrpgAudio.Play("sfx_soul_gain");
                            Profile.Save();
                            UiKit.Toast("地形图鉴奖励：星钻 +30！");
                            Rebuild();
                        }
                    }, 19, null, canClaim);
                }

                float pagerY = -cardH * 0.5f + 54f;
                UiKit.GlossyBtn(card, "◀ 第 1 页", new Vector2(184f, 52f), new Vector2(-150f, pagerY), _codexPage == 0 ? BtnSkin.TabActive : BtnSkin.TabIdle, () => { _codexPage = 0; Rebuild(); }, 20);
                UiKit.GlossyBtn(card, "第 2 页 ▶", new Vector2(184f, 52f), new Vector2(150f, pagerY), _codexPage == 1 ? BtnSkin.TabActive : BtnSkin.TabIdle, () => { _codexPage = 1; Rebuild(); }, 20);
            }

            var subBar = UiKit.MakeRect(_pageArea, "TrialSubTabs");
            subBar.anchorMin = new Vector2(0f, 0f);
            subBar.anchorMax = new Vector2(1f, 0f);
            subBar.pivot = new Vector2(0.5f, 0f);
            subBar.sizeDelta = new Vector2(0f, subBarH);
            subBar.anchoredPosition = Vector2.zero;

            string[] subs = { "三大试炼", "魔物图鉴", "地形图鉴" };
            for (int i = 0; i < 3; i++)
            {
                bool on = _trialSubTab == i;
                int cap = i;
                bool dot = (i == 1 && HasClaimableEnemyCodex(s)) || (i == 2 && HasClaimableTerrainCodex(s));
                UiKit.GlossyBtn(subBar, subs[i], new Vector2(220f, 60f), new Vector2(-234f + i * 234f, 0f), on ? BtnSkin.TabActive : BtnSkin.TabIdle, () =>
                {
                    _trialSubTab = cap;
                    _codexPage = 0;
                    Rebuild();
                }, 22, null, dot);
            }
        }

        static void TrialBannerCard(
            Transform parent, Vector2 pos, string bgKey, string bossArt, string title, string desc,
            (string Ic, string Txt) r1, (string Ic, string Txt) r2, string btnLabel, Action onGo)
        {
            var frame = UiKit.CoverFrame(parent, bgKey, new Vector2(702f, 266f), pos, Theme.CampGrass, true, "Trial_" + title);
            UiKit.RawBox(frame, new Vector2(694f, 258f), Vector2.zero, new Color(0.06f, 0.09f, 0.14f, 0.68f), ArtCache.Rounded, "Shade");

            var boss = UiKit.Icon(frame, bossArt, new Vector2(168f, 168f), new Vector2(-248f, -2f));
            boss.gameObject.AddComponent<CampBobFx>().ScaleY = 0.025f;

            UiKit.Label(frame, title, 30, Theme.Gold, new Vector2(72f, 84f), new Vector2(424f, 40f), TextAnchor.MiddleLeft, true, true);
            UiKit.Label(frame, desc, 19, Color.white, new Vector2(72f, 24f), new Vector2(424f, 66f), TextAnchor.MiddleLeft, true, true);

            UiKit.RaritySlot(frame, 4, r1.Ic, new Vector2(78f, 78f), new Vector2(-102f, -68f), r1.Txt);
            UiKit.RaritySlot(frame, 5, r2.Ic, new Vector2(78f, 78f), new Vector2(-12f, -68f), r2.Txt);

            UiKit.GlossyBtn(frame, btnLabel, new Vector2(224f, 72f), new Vector2(202f, -68f), BtnSkin.Yellow, onGo, 25);
        }

        // ==================== 底部深炭 5-Tab 浮雕徽章导航栏（大图标 + 24px 大字号） ====================

        void BuildBottomTabBar(SaveData s, float botPad)
        {
            var bg = UiKit.RawBox(_tabBar, Vector2.zero, Vector2.zero, Theme.DockCharcoal, ArtCache.White, "NavBg");
            UiKit.Stretch(bg.rectTransform);

            var topInk = UiKit.RawBox(_tabBar, new Vector2(750f, 5f), Vector2.zero, Theme.Ink, ArtCache.White, "TopInk");
            topInk.rectTransform.anchorMin = new Vector2(0f, 1f);
            topInk.rectTransform.anchorMax = new Vector2(1f, 1f);
            topInk.rectTransform.anchoredPosition = new Vector2(0f, -2f);

            var topRim = UiKit.RawBox(_tabBar, new Vector2(750f, 3f), Vector2.zero, Theme.Hex("5E5146"), ArtCache.White, "TopRim");
            topRim.rectTransform.anchorMin = new Vector2(0f, 1f);
            topRim.rectTransform.anchorMax = new Vector2(1f, 1f);
            topRim.rectTransform.anchoredPosition = new Vector2(0f, -6f);

            (string Label, string Icon, bool Dot)[] tabs =
            {
                ("招募", "ui_nav_recruit", s.FreePullToday > 0),
                ("英雄", "ui_nav_heroes", HasUpgradeableHero(s)),
                ("出征", "ui_nav_battle", false),
                ("战备", "ui_nav_forge", s.EquipBoxes > 0 || s.HasPendingGear),
                ("试炼", "ui_nav_trials", HasClaimableCodex(s))
            };

            for (int i = 0; i < 5; i++)
            {
                bool active = _tab == i;
                bool isCenter = i == 2;
                float x = -280f + i * 140f;
                float y = botPad * 0.5f + (isCenter ? 10f : 4f) + (active ? 6f : 0f);

                var slot = UiKit.MakeRect(_tabBar, "NavTab_" + i);
                slot.sizeDelta = new Vector2(136f, isCenter ? 128f : 116f);
                slot.anchoredPosition = new Vector2(x, y);

                if (active)
                {
                    UiKit.RawBox(slot, new Vector2(isCenter ? 122f : 108f, isCenter ? 90f : 82f), new Vector2(0f, 14f), new Color(1f, 0.84f, 0.28f, 0.25f), ArtCache.Rounded, "ActiveGlow");
                }

                float icSz = isCenter ? (active ? 104f : 92f) : (active ? 84f : 76f);
                UiKit.Icon(slot, tabs[i].Icon, new Vector2(icSz, icSz), new Vector2(0f, isCenter ? 18f : 16f));
                UiKit.Label(slot, tabs[i].Label, active ? 24 : 21, active ? Theme.Gold : Theme.Hex("EFE6DA"), new Vector2(0f, -36f), new Vector2(132f, 32f), TextAnchor.MiddleCenter, true, true);

                if (tabs[i].Dot)
                    UiKit.RedDot(slot, new Vector2(40f, 48f));

                int cap = i;
                UiKit.TapArea(slot, () =>
                {
                    if (_tab == cap) return;
                    SrpgAudio.Play("ui_tab");
                    _tab = cap;
                    Rebuild();
                }, "");
            }
        }

        static bool HasClaimableDaily(SaveData s)
        {
            int[] needs = { 2, 1, 1, 1, 1 };
            for (int i = 0; i < needs.Length; i++)
                if (!s.DailyClaimed[i] && s.DailyProg[i] >= needs[i]) return true;
            return false;
        }

        static bool HasClaimableEnemyCodex(SaveData s)
        {
            for (int i = 0; i < SrpgCatalog.EnemyCount; i++)
                if (s.SeenEnemies[i] && !s.CodexClaimed[i]) return true;
            return false;
        }

        static bool HasClaimableTerrainCodex(SaveData s)
        {
            for (int i = 1; i <= 12; i++)
                if (s.SeenTerrains[i] && !s.TerrainCodexClaimed[i]) return true;
            return false;
        }

        static bool HasClaimableCodex(SaveData s) => HasClaimableEnemyCodex(s) || HasClaimableTerrainCodex(s);

        static bool HasUpgradeableHero(SaveData s)
        {
            for (int i = 0; i < SrpgCatalog.HeroCount; i++)
            {
                if (s.HeroStar[i] == 0 && s.HeroShards[i] >= 10) return true;
                if (s.HeroStar[i] > 0 && s.HeroStar[i] < 5 && s.HeroShards[i] >= SrpgMeta.ShardNeedForNextStar(s.HeroStar[i])) return true;
            }
            return false;
        }

        static string FormatNum(int n) => n >= 100000 ? $"{n / 10000f:0.#}万" : n.ToString();
    }
}
