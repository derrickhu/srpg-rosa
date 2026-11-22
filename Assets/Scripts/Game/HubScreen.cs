using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Wujin.Sim;

namespace Wujin
{
    /// <summary>
    /// 《无尽纹章》王城营地与 5-Tab 商业级主界面：
    /// 严格对齐参考画风（手绘森林营地舞台 + 侧边悬浮手绘图标 + 钢蓝金属进度条 + 暖石底盘/羊皮纸镶边卡 + 5层高光立体按钮 + 底部浮雕徽章栏）。
    /// </summary>
    public sealed class HubScreen : MonoBehaviour
    {
        RectTransform _root, _topBar, _pageArea, _tabBar;
        int _tab = 2; // 默认【出征】主营地
        int _heroFilterClass = -1;
        int _heroPage = 0;
        int _gearSubTab = 0; // 0=锻造台, 1=纹章圣印, 2=誓约战旗, 3=战术学院
        int _selectedSocket = 0;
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

            // 全屏手绘森林营地底图（出征用营地实景，其他页叠加柔和暗角衬底）
            UiKit.CoverBg(_root, "ui_camp_hub_bg", Theme.CampGrass);
            if (_tab != 2)
            {
                var dim = UiKit.RawBox(_root, Vector2.zero, Vector2.zero, new Color(0.10f, 0.13f, 0.18f, 0.45f), ArtCache.White, "TabBackdropDim");
                UiKit.Stretch(dim.rectTransform);
            }

            float topPad = UiKit.SafeTopPad();
            float botPad = UiKit.SafeBottomPad();

            // 1. 顶部统帅头像战力飘带 + 右侧紧凑货币胶囊组（预留微信右上胶囊安全区）
            _topBar = UiKit.MakeRect(_root, "TopBar");
            _topBar.anchorMin = new Vector2(0f, 1f);
            _topBar.anchorMax = new Vector2(1f, 1f);
            _topBar.pivot = new Vector2(0.5f, 1f);
            _topBar.sizeDelta = new Vector2(0f, 108f);
            _topBar.anchoredPosition = new Vector2(0f, -topPad);
            BuildTopHeader(s);

            // 2. 中部核心内容区
            _pageArea = UiKit.MakeRect(_root, "PageArea");
            UiKit.Stretch(_pageArea, 0f, 116f + botPad, 0f, 110f + topPad);
            switch (_tab)
            {
                case 0: BuildRecruitTab(s); break;
                case 1: BuildRosterTab(s); break;
                case 2: BuildAdventureTab(s); break;
                case 3: BuildWarGearTab(s); break;
                case 4: BuildTrialsTab(s); break;
            }

            // 3. 底部深炭木纹 5-Tab 浮雕徽章导航栏
            _tabBar = UiKit.MakeRect(_root, "TabBar");
            _tabBar.anchorMin = new Vector2(0f, 0f);
            _tabBar.anchorMax = new Vector2(1f, 0f);
            _tabBar.pivot = new Vector2(0.5f, 0f);
            _tabBar.sizeDelta = new Vector2(0f, 116f + botPad);
            _tabBar.anchoredPosition = Vector2.zero;
            BuildBottomTabBar(s, botPad);
        }

        void BuildTopHeader(SaveData s)
        {
            // _topBar 高度 108，子物体默认锚点 (0.5, 0.5) 位于顶栏垂直中线
            var avFrame = UiKit.Icon(_topBar, "ui_avatar_frame", new Vector2(88f, 88f), new Vector2(-316f, 2f));
            string leaderArt = SrpgMeta.IsOwned(s, HeroId.Rosa)
                ? "hero_rosa"
                : (s.Squad.Count > 0 ? SrpgCatalog.Hero((HeroId)s.Squad[0]).Art : "hero_ray");
            UiKit.Icon(avFrame.transform, leaderArt, new Vector2(66f, 66f), new Vector2(0f, 2f));
            var gearIc = UiKit.Icon(avFrame.transform, "ui_side_gear", new Vector2(30f, 30f), new Vector2(-28f, -28f));
            UiKit.TapArea(avFrame.rectTransform, () => HubModals.OpenGmModal(this));
            UiKit.TapArea(gearIc.rectTransform, () => HubModals.OpenGmModal(this));

            int power = SrpgMeta.CalcTotalPower(s);
            var honor = SrpgMeta.HonorTitle(RankService.MyRank, SrpgMeta.TotalStarsEarned(s), power);
            var nameLbl = UiKit.Label(_topBar, honor.Title, 21, Color.white, new Vector2(-262f, 24f), new Vector2(210f, 30f), TextAnchor.MiddleLeft, true, true);
            nameLbl.rectTransform.pivot = new Vector2(0f, 0.5f);

            var pwrRib = UiKit.Icon(_topBar, "ui_power_ribbon", new Vector2(186f, 40f), new Vector2(-170f, -16f));
            pwrRib.preserveAspect = false;
            UiKit.Icon(pwrRib.transform, "ui_nav_battle", new Vector2(32f, 32f), new Vector2(-72f, 1f));
            var pwrLbl = UiKit.Label(pwrRib.transform, power.ToString(), 22, Theme.PowerGold, new Vector2(-46f, 0f), new Vector2(130f, 34f), TextAnchor.MiddleLeft, true, true);
            pwrLbl.rectTransform.pivot = new Vector2(0f, 0.5f);

            // 右侧紧凑双排半透明深炭货币胶囊（右侧预留 105px 避开微信胶囊按钮）
            UiKit.CurrencyPill(_topBar, "ic_gem", FormatNum(s.Gem), new Vector2(46f, 24f), 136f, () =>
            {
                _tab = 4; _trialSubTab = 1; Rebuild();
            });
            UiKit.CurrencyPill(_topBar, "ic_gold", FormatNum(s.Gold), new Vector2(194f, 24f), 136f, () => HubModals.OpenPatrolModal(this));

            UiKit.CurrencyPill(_topBar, "ic_soul", FormatNum(s.Soul), new Vector2(46f, -22f), 136f);
            UiKit.CurrencyPill(_topBar, "ic_potion_heal", $"{s.Stamina}/{SrpgMeta.StaminaMax}", new Vector2(194f, -22f), 136f, () =>
            {
                Profile.WatchRewardedAd("add_stamina", () =>
                {
                    s.Stamina += 25;
                    Profile.Save();
                    UiKit.Toast("已补充 25 点出征体力！");
                    Rebuild();
                });
            });
        }

        // ==================== Tab 2: 实景森林营地舞台 + 下半区出征控制台（对标参考图5 & 图11） ====================

        void BuildAdventureTab(SaveData s)
        {
            int chIdx = Mathf.Clamp(s.SelectedChapter, 1, SrpgCatalog.ChapterCount);
            var diff = (Difficulty)Mathf.Clamp(s.SelectedDiff, 0, 2);
            var ch = SrpgCatalog.Chapter(chIdx);
            int stars = SrpgMeta.GetChapterStars(s, chIdx, diff);

            // --- A. 上半区：实景森林战棋营地舞台（pivot 保持中心 (0.5,0.5)，子物体坐标以舞台中心为原点） ---
            var campStage = UiKit.MakeRect(_pageArea, "CampDiorama");
            campStage.anchorMin = new Vector2(0.5f, 1f);
            campStage.anchorMax = new Vector2(0.5f, 1f);
            campStage.pivot = new Vector2(0.5f, 0.5f);
            campStage.sizeDelta = new Vector2(750f, 576f);
            campStage.anchoredPosition = new Vector2(0f, -288f);

            // 顶部双翼绯红章节铭牌 + 左右切章圆钮 + 三星徽章
            UiKit.WingedPlaque(campStage, ch.Name, new Vector2(0f, 234f), new Vector2(416f, 90f), 26);
            for (int st = 0; st < 3; st++)
            {
                bool lit = st < stars;
                UiKit.Icon(campStage, lit ? "chapter_star_on" : "chapter_star_off", new Vector2(32f, 32f), new Vector2(-40f + st * 40f, 182f), lit ? Theme.Gold : new Color(0.65f, 0.70f, 0.78f, 0.85f));
            }

            UiKit.GlossyBtn(campStage, "◀", new Vector2(60f, 58f), new Vector2(-244f, 234f), BtnSkin.Blue, () =>
            {
                s.SelectedChapter = chIdx <= 1 ? SrpgCatalog.ChapterCount : chIdx - 1;
                Profile.Save();
                Rebuild();
            }, 24);

            UiKit.GlossyBtn(campStage, "▶", new Vector2(60f, 58f), new Vector2(244f, 234f), BtnSkin.Blue, () =>
            {
                s.SelectedChapter = chIdx >= SrpgCatalog.ChapterCount ? 1 : chIdx + 1;
                Profile.Save();
                Rebuild();
            }, 24);

            // 远古石坛镇守首领雕像/实景棋子 + 挑衅气泡（对标参考图5/11 三头魔龙石坛）
            var bossDef = SrpgCatalog.Enemy(ChapterBossIds[chIdx - 1]);
            UiKit.RawBox(campStage, new Vector2(148f, 44f), new Vector2(0f, -18f), Color.white, ArtCache.SoftShadow, "BossShadow");
            var bossImg = UiKit.Icon(campStage, bossDef.Art, new Vector2(166f, 166f), new Vector2(0f, 52f));
            bossImg.gameObject.AddComponent<CampBobFx>().ScaleY = 0.025f;
            UiKit.TapArea(bossImg.rectTransform, () =>
            {
                UiKit.Toast($"章节首领【{bossDef.Name}】：{bossDef.Desc}");
            });

            string bubbleLine = ch.Subtitle.Length > 13 ? ch.Subtitle.Substring(0, 13) + "…" : ch.Subtitle;
            UiKit.SpeechBubble(campStage, bubbleLine, new Vector2(0f, 134f), new Vector2(256f, 60f));

            // 石板广场出战军团二头身棋子阵列
            int sqCnt = Mathf.Min(6, s.Squad.Count);
            for (int i = 0; i < sqCnt; i++)
            {
                var hd = SrpgCatalog.Hero((HeroId)s.Squad[i]);
                int hIdx = (int)hd.Id;
                int row = i / 3;
                int col = i % 3;
                int colsInRow = row == 0 ? Mathf.Min(3, sqCnt) : (sqCnt - 3);
                float hx = -(colsInRow - 1) * 76f + col * 152f;
                float hy = -104f - row * 94f;

                UiKit.RawBox(campStage, new Vector2(82f, 26f), new Vector2(hx, hy - 42f), Color.white, ArtCache.SoftShadow, "HShadow");
                var hIcon = UiKit.Icon(campStage, hd.Art, new Vector2(104f, 104f), new Vector2(hx, hy));
                hIcon.gameObject.AddComponent<CampBobFx>();

                var tag = UiKit.SlicedBox(campStage, "ui_9s_dark_pill", new Vector2(96f, 24f), new Vector2(hx, hy - 50f), Color.white, "HTag");
                UiKit.Label(tag.transform, $"{hd.Name}★{s.HeroStar[hIdx]}", 13, Color.white, Vector2.zero, new Vector2(92f, 22f), TextAnchor.MiddleCenter, true, true);

                var capHero = hd.Id;
                UiKit.TapArea(hIcon.rectTransform, () => HubModals.OpenHeroDetailModal(this, capHero));
            }

            var pat = SrpgMeta.CalcPatrolPreview(s, Profile.Now);
            if (pat.Hours >= 1)
            {
                UiKit.SpeechBubble(campStage, $"可领{pat.Hours}h巡逻奖", new Vector2(168f, -44f), new Vector2(182f, 58f), () => HubModals.OpenPatrolModal(this));
            }

            // 左右两侧悬浮手绘功能图标列（对标参考图5/11 左侧礼包/右侧商店菜单）
            SideFloatingIcon(campStage, "ui_side_patrol", pat.Hours >= 1 ? $"巡逻{pat.Hours}h" : "巡逻箱", new Vector2(-312f, 118f), pat.Hours >= 1, () => HubModals.OpenPatrolModal(this));
            SideFloatingIcon(campStage, "ui_side_gift", "七日庆典", new Vector2(-312f, 2f), !s.SignClaimedToday, () => HubModals.OpenSevenDayModal(this));
            SideFloatingIcon(campStage, "ui_side_quest", "日常军令", new Vector2(-312f, -114f), HasClaimableDaily(s), () => HubModals.OpenDailyModal(this));

            SideFloatingIcon(campStage, "ui_side_rank", "荣耀排行", new Vector2(312f, 118f), s.RankLikesToday < 3, () => HubModals.OpenRankModal(this));
            SideFloatingIcon(campStage, "ui_side_codex", "图鉴领钻", new Vector2(312f, 2f), HasClaimableCodex(s), () => JumpToTab(4, 1));
            SideFloatingIcon(campStage, "ui_side_shop", "信物商坊", new Vector2(312f, -114f), s.FreePullToday > 0, () => JumpToTab(0));

            // --- B. 下半区：钢蓝金属进度横条 + 暖石底盘出征控制台（贴底对齐，零缝隙衔接底部导航栏） ---
            var console = UiKit.MakeRect(_pageArea, "BottomConsole");
            console.anchorMin = new Vector2(0f, 0f);
            console.anchorMax = new Vector2(1f, 0f);
            console.pivot = new Vector2(0.5f, 0.5f);
            console.sizeDelta = new Vector2(0f, 514f);
            console.anchoredPosition = new Vector2(0f, 257f);

            // 钢蓝金属分隔进度条（位于 console 顶端：+203 .. +257）
            var metalBar = UiKit.SlicedBox(console, "ui_9s_metal_bar", new Vector2(750f, 54f), new Vector2(0f, 230f), Color.white, "MetalStrip").rectTransform;
            int totalStars = SrpgMeta.TotalStarsEarned(s);
            UiKit.Label(metalBar, $"军团编制 {s.Squad.Count}/{SrpgMeta.MaxDeployCap(s)}", 19, Color.white, new Vector2(-262f, 0f), new Vector2(180f, 40f), TextAnchor.MiddleLeft, true, true);
            UiKit.ProgressBar(metalBar, new Vector2(280f, 24f), new Vector2(-12f, 0f), Mathf.Clamp01(totalStars / 72f), Theme.StatCyan, $"战役星数 {totalStars} / 72★");
            UiKit.GlossyBtn(metalBar, "战术学院", new Vector2(132f, 40f), new Vector2(272f, 0f), BtnSkin.Yellow, () => JumpToTab(3, 3), 18, null, s.TomePage >= 4);

            // 暖石色底盘（紧贴底部：-257 .. +203）
            var stoneTray = UiKit.SlicedBox(console, "ui_9s_tray_stone", new Vector2(750f, 460f), new Vector2(0f, -27f), Color.white, "StoneTray").rectTransform;

            // 羊皮纸镶边章节节点与奖励主卡
            var card = UiKit.ParchmentCard(stoneTray, new Vector2(716f, 344f), new Vector2(0f, 48f), "ChapterMainCard");

            // 1) 普通 / 精英 / 噩梦三难度页签
            string[] diffNames = { "普通模式", "精英模式", "噩梦模式" };
            for (int d = 0; d < 3; d++)
            {
                bool on = (int)diff == d;
                int capD = d;
                UiKit.GlossyBtn(card, diffNames[d], new Vector2(212f, 46f), new Vector2(-220f + d * 220f, 132f), on ? BtnSkin.TabActive : BtnSkin.TabIdle, () =>
                {
                    s.SelectedDiff = capD;
                    Profile.Save();
                    Rebuild();
                }, 19);
            }

            // 2) 7节点行军路线图（带图标的品质槽位风格）
            UiKit.RawBox(card, new Vector2(590f, 6f), new Vector2(0f, 46f), Theme.Hex("C9B99E"), ArtCache.White, "RouteTrack");
            bool hasActiveThisCh = s.Run != null && s.Run.Active && s.Run.Chapter == chIdx && s.Run.Diff == (int)diff;
            float stepX = 594f / Mathf.Max(1, ch.Nodes.Length - 1);
            for (int i = 0; i < ch.Nodes.Length; i++)
            {
                float nx = -297f + i * stepX;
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
                var nSlot = UiKit.RaritySlot(card, slotR, nIcon, new Vector2(cur ? 84f : 76f, cur ? 84f : 76f), new Vector2(nx, 46f), done ? "✓" : null);
                UiKit.Label(card, nTxt, 15, cur ? Theme.Hex("B45309") : Theme.TextBrown, new Vector2(nx, -8f), new Vector2(88f, 24f), TextAnchor.MiddleCenter, true, false);
            }

            // 3) 首通与三星扫荡掉落品质框预览
            var rewardRow = UiKit.SubRowBox(card, new Vector2(668f, 108f), new Vector2(0f, -92f), "RewardPreview");
            UiKit.Label(rewardRow, $"首通与星级奖励\n<size=15><color=#7C6E60>满3★解锁一键扫荡</color></size>", 19, Theme.TextDark, new Vector2(-214f, 0f), new Vector2(204f, 82f), TextAnchor.MiddleLeft, true, false);

            UiKit.RaritySlot(rewardRow, 4, "ic_soul", new Vector2(82f, 82f), new Vector2(-46f, 0f), $"+{ch.FirstClearSoul}", "魂晶");
            UiKit.RaritySlot(rewardRow, 3, "ic_gem", new Vector2(82f, 82f), new Vector2(48f, 0f), $"+{ch.FirstClearGem}", "星钻");
            UiKit.RaritySlot(rewardRow, 5, "ui_crest_chest", new Vector2(82f, 82f), new Vector2(142f, 0f), "+3", "宝箱");
            if (diff == Difficulty.Normal && ch.UnlockHero.HasValue)
            {
                var uh = SrpgCatalog.Hero(ch.UnlockHero.Value);
                bool got = SrpgMeta.IsOwned(s, ch.UnlockHero.Value);
                UiKit.RaritySlot(rewardRow, 5, uh.Art, new Vector2(82f, 82f), new Vector2(236f, 0f), got ? "已入队" : uh.Name, "新英雄", () => HubModals.OpenHeroDetailModal(this, uh.Id));
            }
            else
            {
                UiKit.RaritySlot(rewardRow, 4, "ic_tome", new Vector2(82f, 82f), new Vector2(236f, 0f), "+2", "秘典");
            }

            // 底部左：日常军令追踪胶囊（对标参考图5/11 左下任务框） + 底部右：巨型糖果金出征主按钮
            BuildTaskTrackerPill(stoneTray, s, new Vector2(-222f, -176f));

            bool unlocked = SrpgMeta.IsChapterUnlocked(s, chIdx, diff);
            if (s.Run != null && s.Run.Active)
            {
                var runCh = SrpgCatalog.Chapter(s.Run.Chapter);
                UiKit.GlossyBtn(stoneTray, $"继续征战 ({s.Run.NodeIndex + 1}/{runCh.Nodes.Length})", new Vector2(292f, 82f), new Vector2(72f, -176f), BtnSkin.Yellow, () =>
                {
                    _onEnterCampaign?.Invoke();
                }, 23, "ui_nav_battle");

                UiKit.GlossyBtn(stoneTray, "重开", new Vector2(118f, 82f), new Vector2(290f, -176f), BtnSkin.Red, () =>
                {
                    s.Run.Active = false;
                    Profile.Save();
                    Rebuild();
                }, 22);
            }
            else if (!unlocked)
            {
                UiKit.GlossyBtn(stoneTray, "通关前置章节解锁", new Vector2(422f, 82f), new Vector2(140f, -176f), BtnSkin.Gray, () =>
                {
                    UiKit.Toast("请先通关上一章或前置难度以解锁本区域！");
                }, 23);
            }
            else
            {
                bool canSweep = stars >= 3;
                float mainW = canSweep ? 276f : 422f;
                float mainX = canSweep ? 66f : 140f;
                UiKit.GlossyBtn(stoneTray, $"开始出征 (-{SrpgMeta.BattleStaminaCost}体)", new Vector2(mainW, 82f), new Vector2(mainX, -176f), BtnSkin.Yellow, () =>
                {
                    if (SrpgMeta.StartChapterRun(s, chIdx, diff, new Wujin.Sim.Rng(Environment.TickCount)))
                    {
                        Profile.Save();
                        _onEnterCampaign?.Invoke();
                    }
                    else UiKit.Toast("体力不足！点击顶栏体力 [+] 可立即补充");
                }, 24, "ui_nav_battle");

                if (canSweep)
                {
                    UiKit.GlossyBtn(stoneTray, "扫荡", new Vector2(134f, 82f), new Vector2(282f, -176f), BtnSkin.Mint, () =>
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
                    }, 23);
                }
            }
        }

        void BuildTaskTrackerPill(Transform parent, SaveData s, Vector2 pos)
        {
            (string Name, int Need, int Gem)[] tasks =
            {
                ("赢取2场战棋胜利", 2, 40),
                ("升级或升星英雄", 1, 30),
                ("圣殿祈愿1次", 1, 40),
                ("锻造军团战备1次", 1, 30),
                ("领取离线巡逻箱", 1, 40)
            };
            int pick = 0;
            for (int i = 0; i < tasks.Length; i++)
            {
                if (!s.DailyClaimed[i]) { pick = i; break; }
            }
            var tk = tasks[pick];
            int p = Mathf.Min(s.DailyProg[pick], tk.Need);
            bool ready = p >= tk.Need && !s.DailyClaimed[pick];

            var box = UiKit.TaskCard(parent, new Vector2(256f, 78f), pos, "QuestTracker");
            UiKit.RaritySlot(box, ready ? 5 : 3, "ic_gem", new Vector2(62f, 62f), new Vector2(-90f, 2f), $"+{tk.Gem}");
            UiKit.Label(box, tk.Name, 16, Theme.TextDark, new Vector2(28f, 14f), new Vector2(166f, 24f), TextAnchor.MiddleLeft, true, false);
            string progCol = ready ? "#28B846" : "#D9534F";
            UiKit.Label(box, ready ? $"<color={progCol}>可领星钻 ({p}/{tk.Need})</color>" : $"<color={progCol}>{p}/{tk.Need}</color>", 17, Theme.TextDark, new Vector2(28f, -14f), new Vector2(166f, 24f), TextAnchor.MiddleLeft, true, false);
            if (ready) UiKit.RedDot(box, new Vector2(118f, 28f));
            UiKit.TapArea(box, () => HubModals.OpenDailyModal(this));
        }

        static void SideFloatingIcon(Transform parent, string iconKey, string label, Vector2 pos, bool redDot, Action onClick)
        {
            var rt = UiKit.MakeRect(parent, "Side_" + label);
            rt.sizeDelta = new Vector2(96f, 102f);
            rt.anchoredPosition = pos;
            UiKit.Icon(rt, iconKey, new Vector2(74f, 74f), new Vector2(0f, 12f));
            UiKit.Label(rt, label, 17, Color.white, new Vector2(0f, -34f), new Vector2(108f, 26f), TextAnchor.MiddleCenter, true, true);
            if (redDot) UiKit.RedDot(rt, new Vector2(28f, 38f));
            UiKit.TapArea(rt, onClick);
        }

        // ==================== Tab 0: 圣殿祈愿舞台 + 商队风格积分信物工坊（对标参考图4 & 图9） ====================

        void BuildRecruitTab(SaveData s)
        {
            // 上半区：暗蓝圣殿星辉舞台
            var stageCard = UiKit.CoverFrame(_pageArea, "ui_stage_sanctuary", new Vector2(716f, 476f), new Vector2(0f, 268f), Theme.Hex("1F324A"), true, "RecruitStage");
            UiKit.WingedPlaque(stageCard, "圣殿纹章祈愿", new Vector2(0f, 196f), new Vector2(396f, 86f), 26);

            int pityCap = s.FirstLegendGot ? SrpgBalance.Current.NormalLegendPity : SrpgBalance.Current.FirstLegendPity;
            int leftPity = Mathf.Max(1, pityCap - s.PityCount);
            string pityStr = s.FirstLegendGot
                ? $"再祈愿 <color=#FFD23F>{leftPity}</color> 次必出【传说英雄】  ·  祈愿券：{s.Scroll}"
                : $"★新手破冰：再祈愿 <color=#FFD23F>{leftPity}</color> 次必出首名【传说英雄】 · 券：{s.Scroll}";
            var pityPill = UiKit.SlicedBox(stageCard, "ui_9s_dark_pill", new Vector2(616f, 38f), new Vector2(0f, 134f), Color.white, "PityPill");
            UiKit.Label(pityPill.transform, pityStr, 18, Color.white, Vector2.zero, new Vector2(596f, 34f), TextAnchor.MiddleCenter, true, true);

            // 心愿传说英雄聚光展示台 + 切换心愿
            var wishDef = SrpgCatalog.Hero((HeroId)Mathf.Clamp(s.WishHero, 14, 19));
            UiKit.RawBox(stageCard, new Vector2(156f, 46f), new Vector2(-156f, -68f), Color.white, ArtCache.SoftShadow, "WishShadow");
            var wishImg = UiKit.Icon(stageCard, wishDef.Art, new Vector2(168f, 168f), new Vector2(-156f, 16f));
            wishImg.gameObject.AddComponent<CampBobFx>();
            var wishPlate = UiKit.Icon(stageCard, "ui_nameplate_brown", new Vector2(212f, 46f), new Vector2(-156f, -78f));
            wishPlate.preserveAspect = false;
            UiKit.Label(wishPlate.transform, $"心愿·{wishDef.Name}", 19, Color.white, Vector2.zero, new Vector2(190f, 38f), TextAnchor.MiddleCenter, true, true);

            var wishInfo = UiKit.SlicedBox(stageCard, "ui_9s_dark_pill", new Vector2(364f, 168f), new Vector2(132f, 10f), Color.white, "WishInfo");
            UiKit.Label(wishInfo.transform, $"定向心愿：{wishDef.Name}（{wishDef.Title}）", 20, Theme.Gold, new Vector2(0f, 52f), new Vector2(336f, 28f), TextAnchor.MiddleLeft, true, true);
            UiKit.Label(wishInfo.transform, $"出传说时 55% 概率定向降临！\n觉醒奥义：{wishDef.UltDesc}", 16, Color.white, new Vector2(0f, -2f), new Vector2(336f, 68f), TextAnchor.MiddleLeft, false, false);
            UiKit.GlossyBtn(wishInfo.transform, "切换心愿英雄", new Vector2(176f, 44f), new Vector2(82f, -54f), BtnSkin.Blue, () =>
            {
                s.WishHero = s.WishHero >= 19 ? 14 : s.WishHero + 1;
                Profile.Save();
                Rebuild();
            }, 17);

            // 三大高光立体召唤按钮
            UiKit.GlossyBtn(stageCard, s.FreePullToday > 0 ? "今日免费祈愿" : "视频免费祈愿", new Vector2(206f, 72f), new Vector2(-224f, -172f), BtnSkin.Green, () =>
            {
                if (s.FreePullToday > 0) DoRecruit(1, true);
                else Profile.WatchRewardedAd("free_recruit", () => DoRecruit(1, true));
            }, 20, null, s.FreePullToday > 0);

            string oneTxt = s.Scroll >= 1 ? "祈愿1次 (1券)" : $"祈愿1次 ({SrpgBalance.Current.SinglePullGem})";
            UiKit.GlossyBtn(stageCard, oneTxt, new Vector2(204f, 72f), new Vector2(-6f, -172f), BtnSkin.Blue, () => DoRecruit(1, false), 19, s.Scroll >= 1 ? "ic_scroll" : "ic_gem");

            string tenTxt = s.Scroll >= 10 ? "十连祈愿 (10券)" : $"十连 ({SrpgBalance.Current.TenPullGem})";
            UiKit.GlossyBtn(stageCard, tenTxt, new Vector2(226f, 74f), new Vector2(220f, -172f), BtnSkin.Yellow, () => DoRecruit(10, false), 21, s.Scroll >= 10 ? "ic_scroll" : "ic_gem");

            // 下半区：参考图4 商队横幅 + 3列上白下棕商品竖卡（带红色「半价」花章）
            var shopShell = UiKit.ParchmentCard(_pageArea, new Vector2(716f, 520f), new Vector2(0f, -252f), "CreditShopShell");
            var shopBanner = UiKit.CoverFrame(shopShell, "ui_stage_shop_banner", new Vector2(684f, 118f), new Vector2(0f, 184f), Theme.Hex("7EC8F8"), true, "ShopBanner");
            UiKit.Label(shopBanner, "圣殿信物工坊", 30, Color.white, new Vector2(-168f, 22f), new Vector2(310f, 42f), TextAnchor.MiddleLeft, true, true);
            var credPill = UiKit.SlicedBox(shopBanner, "ui_9s_dark_pill", new Vector2(308f, 36f), new Vector2(-164f, -24f), Color.white, "CredPill");
            UiKit.Label(credPill.transform, $"祈愿积分：{s.RecruitCredits}  (每位前15片半价)", 16, Theme.Gold, Vector2.zero, new Vector2(292f, 30f), TextAnchor.MiddleCenter, true, true);

            var owned = new List<HeroId>();
            for (int i = 0; i < SrpgCatalog.HeroCount; i++)
                if (s.HeroStar[i] > 0) owned.Add((HeroId)i);
            owned.Sort((a, b) => SrpgCatalog.Hero(b).Rarity.CompareTo(SrpgCatalog.Hero(a).Rarity));

            int cnt = Mathf.Min(6, owned.Count);
            for (int i = 0; i < cnt; i++)
            {
                var h = owned[i];
                var hd = SrpgCatalog.Hero(h);
                bool halfActive = s.WeeklyShardBought[(int)h] < 15;
                float ox = -216f + (i % 3) * 216f;
                float oy = i < 3 ? 28f : -154f;

                var mCard = UiKit.SlicedBox(shopShell, "ui_9s_merch_card", new Vector2(204f, 172f), new Vector2(ox, oy), Color.white, "Merch_" + h).rectTransform;
                UiKit.RaritySlot(mCard, Theme.HeroRarityTier(hd.Rarity), hd.Art, new Vector2(78f, 78f), new Vector2(0f, 34f), "×5");
                UiKit.Label(mCard, $"{hd.Name}碎片 (有{s.HeroShards[(int)h]})", 16, Theme.TextDark, new Vector2(0f, -18f), new Vector2(188f, 24f), TextAnchor.MiddleCenter, true, false);

                if (halfActive)
                {
                    var disc = UiKit.Icon(mCard, "ui_discount_tag", new Vector2(54f, 54f), new Vector2(76f, 62f));
                    UiKit.Label(disc.transform, "半价", 15, Color.white, Vector2.zero, new Vector2(48f, 30f), TextAnchor.MiddleCenter, true, true);
                }

                int totalCost = SrpgMeta.ShardCreditPrice(s, h) * 5;
                UiKit.Icon(mCard, "ic_scroll", new Vector2(30f, 30f), new Vector2(-46f, -58f));
                UiKit.Label(mCard, $"{totalCost} 积分", 20, Theme.Hex("D93829"), new Vector2(16f, -58f), new Vector2(128f, 32f), TextAnchor.MiddleCenter, true, true);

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

        // ==================== Tab 1: 20 英雄战棋名册（6阶品质框 + 碎片进度条 + 晋升弹窗） ====================

        void BuildRosterTab(SaveData s)
        {
            UiKit.WingedPlaque(_pageArea, "战棋英雄名册", new Vector2(-90f, 492f), new Vector2(380f, 84f), 26);
            var sqPill = UiKit.SlicedBox(_pageArea, "ui_9s_dark_pill", new Vector2(216f, 44f), new Vector2(228f, 492f), Color.white, "SqCap");
            UiKit.Label(sqPill.transform, $"出战编队 {s.Squad.Count}/{SrpgMeta.MaxDeployCap(s)} 人", 19, Theme.Gold, Vector2.zero, new Vector2(200f, 38f), TextAnchor.MiddleCenter, true, true);

            var shell = UiKit.ParchmentCard(_pageArea, new Vector2(716f, 944f), new Vector2(0f, -34f), "RosterPaper");

            string[] filters = { "全部", "剑士", "弓手", "盾卫", "骑兵", "法师", "辅助" };
            for (int i = 0; i < filters.Length; i++)
            {
                int fVal = i - 1;
                bool on = _heroFilterClass == fVal;
                int cap = fVal;
                UiKit.GlossyBtn(shell, filters[i], new Vector2(92f, 44f), new Vector2(-294f + i * 98f, 418f), on ? BtnSkin.TabActive : BtnSkin.TabIdle, () =>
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
                int star = s.HeroStar[idx];
                int needShard = owned ? SrpgMeta.ShardNeedForNextStar(star) : 10;
                bool canStarOrSummon = (!owned && s.HeroShards[idx] >= 10) || (owned && star < 5 && s.HeroShards[idx] >= needShard);

                float cx = -218f + (slot % 3) * 218f;
                float cy = 228f - (slot / 3) * 256f;
                var card = UiKit.TaskCard(shell, new Vector2(208f, 242f), new Vector2(cx, cy), "Hero_" + hd.Id);

                var capHero = hd.Id;
                UiKit.RaritySlot(
                    card,
                    Theme.HeroRarityTier(hd.Rarity),
                    hd.Art,
                    new Vector2(122f, 122f),
                    new Vector2(0f, 40f),
                    owned ? $"Lv.{s.HeroLv[idx]}" : "未招募",
                    SrpgCatalog.ClassName(hd.Class),
                    () => HubModals.OpenHeroDetailModal(this, capHero),
                    grayOut: !owned,
                    redDot: canStarOrSummon);

                if (inSquad)
                {
                    var sq = UiKit.SlicedBox(card, "ui_9s_btn_green", new Vector2(64f, 28f), new Vector2(62f, 92f), Color.white, "InSq");
                    UiKit.Label(sq.transform, "出战", 14, Color.white, Vector2.zero, new Vector2(58f, 24f), TextAnchor.MiddleCenter, true, true);
                }

                string starsTxt = owned ? new string('★', star) : Theme.RarityLabel(hd.Rarity);
                UiKit.Label(card, $"{hd.Name}  <color=#D97706>{starsTxt}</color>", 18, Theme.TextDark, new Vector2(0f, -44f), new Vector2(196f, 26f), TextAnchor.MiddleCenter, true, false);

                float ratio = star >= 5 ? 1f : Mathf.Clamp01(s.HeroShards[idx] / (float)Mathf.Max(1, needShard));
                string barStr = star >= 5 ? "★5 已满阶" : $"碎片 {s.HeroShards[idx]}/{needShard}";
                UiKit.ProgressBar(card, new Vector2(182f, 24f), new Vector2(0f, -82f), ratio, canStarOrSummon ? Theme.Success : Theme.StatCyan, barStr);

                UiKit.TapArea(card, () => HubModals.OpenHeroDetailModal(this, capHero));
            }

            if (maxPage > 0)
            {
                UiKit.GlossyBtn(shell, "◀ 上一页", new Vector2(154f, 50f), new Vector2(-156f, -424f), BtnSkin.Blue, () => { _heroPage = Mathf.Max(0, _heroPage - 1); Rebuild(); }, 19);
                UiKit.Label(shell, $"{_heroPage + 1} / {maxPage + 1}", 22, Theme.TextDark, new Vector2(0f, -424f), new Vector2(110f, 38f), TextAnchor.MiddleCenter, true, false);
                UiKit.GlossyBtn(shell, "下一页 ▶", new Vector2(154f, 50f), new Vector2(156f, -424f), BtnSkin.Blue, () => { _heroPage = Mathf.Min(maxPage, _heroPage + 1); Rebuild(); }, 19);
            }
        }

        // ==================== Tab 3: 军团战备（熔炉锻造台 / 24孔圣印 / 誓约战旗 / 战术学院 — 对标参考图2/7/9/11） ====================

        void BuildWarGearTab(SaveData s)
        {
            var content = UiKit.MakeRect(_pageArea, "WarGearBody");
            UiKit.Stretch(content, 0f, 76f, 0f, 0f);

            switch (_gearSubTab)
            {
                case 0: BuildForgeAndChestSub(content, s); break;
                case 1: BuildSealsSub(content, s); break;
                case 2: BuildBannerSub(content, s); break;
                case 3: BuildAcademySub(content, s); break;
            }

            // 底部子页签栏（对标参考图4 底部棕/金切换签）
            var subBar = UiKit.MakeRect(_pageArea, "GearSubTabs");
            subBar.anchorMin = new Vector2(0f, 0f);
            subBar.anchorMax = new Vector2(1f, 0f);
            subBar.pivot = new Vector2(0.5f, 0f);
            subBar.sizeDelta = new Vector2(0f, 72f);
            subBar.anchoredPosition = Vector2.zero;

            string[] subs = { "锻造开箱", "纹章圣印", "誓约战旗", "战术学院" };
            for (int i = 0; i < 4; i++)
            {
                bool on = _gearSubTab == i;
                int cap = i;
                bool dot = (i == 0 && s.EquipBoxes > 0) || (i == 1 && s.BagSeals.Count > 0) || (i == 3 && s.TomePage >= 4);
                UiKit.GlossyBtn(subBar, subs[i], new Vector2(170f, 56f), new Vector2(-264f + i * 176f, 0f), on ? BtnSkin.TabActive : BtnSkin.TabIdle, () =>
                {
                    _gearSubTab = cap;
                    Rebuild();
                }, 20, null, dot);
            }
        }

        void BuildForgeAndChestSub(RectTransform root, SaveData s)
        {
            // 上半区：参考图7 铁匠熔炉实景舞台 + 左右两侧环绕 6 部位品质装备格
            var forgeStage = UiKit.CoverFrame(root, "ui_stage_forge", new Vector2(716f, 376f), new Vector2(0f, 304f), Theme.Hex("3D291C"), true, "ForgeStage");
            UiKit.WingedPlaque(forgeStage, "统帅锻造台", new Vector2(0f, 148f), new Vector2(360f, 82f), 26);

            var ironPill = UiKit.SlicedBox(forgeStage, "ui_9s_dark_pill", new Vector2(316f, 34f), new Vector2(0f, -156f), Color.white, "IronInfo");
            UiKit.Label(ironPill.transform, $"锻造铁矿：{s.Iron}  ·  强化上限 Lv.{SrpgMeta.ForgeCap(s)}", 16, Theme.Gold, Vector2.zero, new Vector2(300f, 30f), TextAnchor.MiddleCenter, true, true);

            for (int i = 0; i < 6; i++)
            {
                float gx = i < 3 ? -274f : 274f;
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
                    new Vector2(98f, 98f),
                    new Vector2(gx, gy),
                    $"+{lv}级",
                    SrpgMeta.EquipSlotNames[i],
                    () => HubModals.OpenGearDetailModal(this, capSlot),
                    grayOut: eq == null || eq.Rarity <= 0,
                    redDot: canForge);
            }

            // 下半区：开启宝箱台 或 参考图2 上下双羊皮纸新旧装备对比卡！
            if (s.HasPendingGear && s.PendingGear != null)
            {
                var pg = s.PendingGear;
                var cur = s.EquippedGears[pg.Slot];
                int fLv = s.GearForgeLv[pg.Slot];

                // 1) 已穿戴装备羊皮纸卡（参考图2 上卡）
                var oldCard = UiKit.ParchmentCard(root, new Vector2(708f, 214f), new Vector2(0f, -8f), "OldGearCard");
                UiKit.SectionBanner(oldCard, "已穿戴战备", new Vector2(648f, 38f), new Vector2(0f, 74f), false, 19);
                int oldR = cur != null && cur.Rarity > 0 ? cur.Rarity + 1 : 1;
                UiKit.RaritySlot(oldCard, oldR, SrpgMeta.EquipSlotIcons[pg.Slot], new Vector2(106f, 106f), new Vector2(-248f, -20f), $"+{fLv}级", SrpgMeta.EquipSlotNames[pg.Slot], grayOut: cur == null || cur.Rarity <= 0);

                string oldTitle = cur != null && cur.Rarity > 0
                    ? $"{Theme.GearRarityLabel(cur.Rarity)}·{SrpgMeta.EquipSlotNames[pg.Slot]}"
                    : $"未穿戴 [{SrpgMeta.EquipSlotNames[pg.Slot]}]";
                int oldScore = cur != null && cur.Rarity > 0 ? Mathf.RoundToInt(cur.MainPct * 1200f + cur.Rarity * 65f) : 0;
                UiKit.Label(oldCard, $"{oldTitle}   <color=#34C749>战力 {oldScore}</color>", 20, Theme.TextDark, new Vector2(52f, 28f), new Vector2(456f, 28f), TextAnchor.MiddleLeft, true, false);
                UiKit.StatRow(oldCard, "ui_stat_atk", "主属性加成", cur != null && cur.Rarity > 0 ? $"+{cur.MainPct * 100f:0.1}%" : "+0%", new Vector2(456f, 40f), new Vector2(56f, -14f), Color.white);
                UiKit.StatRow(oldCard, "ui_stat_spd", "附魔词条", cur != null && cur.Rarity > 0 ? SrpgMeta.SealStatText((SealStat)cur.SubKind, cur.SubVal) : "无词条", new Vector2(456f, 40f), new Vector2(56f, -60f), Color.white);

                // 2) 新锻造战备羊皮纸卡（参考图2 下卡，带绿色上升箭头）
                var newCard = UiKit.ParchmentCard(root, new Vector2(708f, 214f), new Vector2(0f, -230f), "NewGearCard");
                UiKit.SectionBanner(newCard, "新开出战备", new Vector2(648f, 38f), new Vector2(0f, 74f), true, 19);
                UiKit.RaritySlot(newCard, pg.Rarity + 1, SrpgMeta.EquipSlotIcons[pg.Slot], new Vector2(106f, 106f), new Vector2(-248f, -20f), $"+{fLv}级", SrpgMeta.EquipSlotNames[pg.Slot]);

                int newScore = Mathf.RoundToInt(pg.MainPct * 1200f + pg.Rarity * 65f);
                bool better = newScore > oldScore;
                UiKit.Label(newCard, $"{Theme.GearRarityLabel(pg.Rarity)}·{SrpgMeta.EquipSlotNames[pg.Slot]}   <color=#28B846>战力 {newScore}{(better ? " ↑" : "")}</color>", 20, Theme.TextDark, new Vector2(52f, 28f), new Vector2(456f, 28f), TextAnchor.MiddleLeft, true, false);
                UiKit.StatRow(newCard, "ui_stat_atk", "主属性加成", $"+{pg.MainPct * 100f:0.1}%", new Vector2(456f, 40f), new Vector2(56f, -14f), better ? Theme.StatGreen : Color.white, better);
                UiKit.StatRow(newCard, "ui_stat_spd", "附魔词条", SrpgMeta.SealStatText((SealStat)pg.SubKind, pg.SubVal), new Vector2(456f, 40f), new Vector2(56f, -60f), Theme.StatCyan, better);

                // 底部红/绿双大按钮（还原参考图2「取消/熔炼」「替换」）
                UiKit.GlossyBtn(root, $"熔炼 (+{4 + pg.Rarity * 3}铁矿)", new Vector2(286f, 76f), new Vector2(-162f, -396f), BtnSkin.Red, () =>
                {
                    SrpgMeta.MeltPendingGear(s);
                    Profile.Save();
                    Rebuild();
                }, 23);

                UiKit.GlossyBtn(root, "替换穿戴", new Vector2(286f, 76f), new Vector2(162f, -396f), BtnSkin.Green, () =>
                {
                    SrpgAudio.Play("sfx_equip");
                    SrpgMeta.AcceptPendingGear(s);
                    Profile.Save();
                    Rebuild();
                }, 25);
            }
            else
            {
                var boxPanel = UiKit.ParchmentCard(root, new Vector2(716f, 520f), new Vector2(0f, -184f), "ChestWorkshop");
                UiKit.SectionBanner(boxPanel, "军团战备秘匣 · 开箱铸装", new Vector2(656f, 42f), new Vector2(0f, 206f), false, 20);

                var chestImg = UiKit.Icon(boxPanel, "ui_crest_chest", new Vector2(182f, 168f), new Vector2(-198f, 56f));
                chestImg.gameObject.AddComponent<CampBobFx>().ScaleY = 0.025f;

                var lo = SrpgMeta.BuildArmyLoadout(s, false);
                UiKit.StatRow(boxPanel, "ui_stat_atk", "军团全局攻击", $"+{Mathf.RoundToInt(lo.GlobalAtkPct * 100f)}%", new Vector2(396f, 44f), new Vector2(118f, 122f), Theme.StatGreen);
                UiKit.StatRow(boxPanel, "ui_stat_hp", "军团全局生命", $"+{Mathf.RoundToInt(lo.GlobalHpPct * 100f)}%", new Vector2(396f, 44f), new Vector2(118f, 68f), Theme.StatGreen);
                UiKit.StatRow(boxPanel, "ui_stat_def", "军团全局护甲", $"+{Mathf.RoundToInt(lo.GlobalDefPct * 100f)}%", new Vector2(396f, 44f), new Vector2(118f, 14f), Theme.StatCyan);

                UiKit.Label(boxPanel, $"秘匣等级 Lv.{s.ChestLevel}（开箱累计自动升级，高品传说/神话率飙升！）\n点击上方任意部位图标可查看详情与消耗铁矿强化。", 17, Theme.TextMuted, new Vector2(0f, -68f), new Vector2(640f, 54f), TextAnchor.MiddleCenter, false, false);

                UiKit.GlossyBtn(boxPanel, s.EquipBoxes > 0 ? $"开启战备秘匣 (剩余 {s.EquipBoxes})" : "免费补领 2 个战备秘匣", new Vector2(436f, 82f), new Vector2(0f, -168f), s.EquipBoxes > 0 ? BtnSkin.Yellow : BtnSkin.Green, () =>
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
                }, 25, "ic_chest", s.EquipBoxes > 0);
            }
        }

        void BuildSealsSub(RectTransform root, SaveData s)
        {
            // 上半区：参考图9 青蓝放射光束舞台 + 圣印神翼徽章
            var stage = UiKit.CoverFrame(root, "ui_stage_radial", new Vector2(716f, 276f), new Vector2(0f, 354f), Theme.Hex("194859"), true, "SealStage");
            UiKit.WingedPlaque(stage, "纹章圣印", new Vector2(0f, 96f), new Vector2(340f, 80f), 26);
            var wingIc = UiKit.Icon(stage, "ui_crest_wings", new Vector2(196f, 148f), new Vector2(0f, -8f));
            wingIc.gameObject.AddComponent<CampBobFx>();
            var infoPill = UiKit.SlicedBox(stage, "ui_9s_dark_pill", new Vector2(420f, 34f), new Vector2(0f, -106f), Color.white, "DustPill");
            UiKit.Label(infoPill.transform, $"圣印粉尘：{s.SealDust}   ·   背包待镶圣印：{s.BagSeals.Count} 枚", 16, Theme.Gold, Vector2.zero, new Vector2(400f, 30f), TextAnchor.MiddleCenter, true, true);

            // 下半区：24孔品质矩阵 + 词条操作羊皮纸台
            var card = UiKit.ParchmentCard(root, new Vector2(716f, 646f), new Vector2(0f, -120f), "SealMatrixCard");
            for (int i = 0; i < 24; i++)
            {
                float sx = -268f + (i % 6) * 107f;
                float sy = 242f - (i / 6) * 92f;
                var seal = s.SocketSeals[i];
                bool has = seal != null && seal.Rarity > 0;
                bool sel = _selectedSocket == i;
                int cap = i;
                var slot = UiKit.RaritySlot(
                    card,
                    has ? seal.Rarity + 1 : 1,
                    has ? "ic_seal" : null,
                    new Vector2(sel ? 98f : 90f, sel ? 86f : 80f),
                    new Vector2(sx, sy),
                    has ? SrpgMeta.SealStatText((SealStat)seal.Stat, seal.Value).Substring(0, 4) : $"孔{i + 1}",
                    sel ? "选中" : null,
                    () => { _selectedSocket = cap; Rebuild(); },
                    grayOut: !has);
            }

            var curSeal = s.SocketSeals[_selectedSocket];
            UiKit.SectionBanner(card, $"孔位 #{_selectedSocket + 1} 圣印共鸣词条", new Vector2(656f, 38f), new Vector2(0f, -132f), true, 18);
            string curTxt = (curSeal != null && curSeal.Rarity > 0)
                ? $"【{Theme.GearRarityLabel(curSeal.Rarity)}圣印】  {SrpgMeta.SealStatText((SealStat)curSeal.Stat, curSeal.Value)}"
                : "当前孔位空置（点击下方按钮可将背包最高品质圣印镶入）";
            UiKit.SubRowBox(card, new Vector2(656f, 48f), new Vector2(0f, -184f), "CurSealRow");
            UiKit.Label(card, curTxt, 20, Theme.TextDark, new Vector2(0f, -184f), new Vector2(620f, 42f), TextAnchor.MiddleCenter, true, false);

            UiKit.GlossyBtn(card, "镶嵌圣印", new Vector2(204f, 64f), new Vector2(-218f, -258f), BtnSkin.Yellow, () =>
            {
                if (s.BagSeals.Count == 0) { UiKit.Toast("背包暂无圣印，通关章节或扫荡可获圣印"); return; }
                s.BagSeals.Sort((a, b) => b.Rarity.CompareTo(a.Rarity));
                SrpgMeta.EquipSealFromBag(s, 0, _selectedSocket);
                SrpgAudio.Play("sfx_emblem_inscribe");
                Profile.Save();
                Rebuild();
            }, 21, null, s.BagSeals.Count > 0);

            UiKit.GlossyBtn(card, "五合一升阶", new Vector2(204f, 64f), new Vector2(0f, -258f), BtnSkin.Blue, () =>
            {
                int m = SrpgMeta.MergeBagSealsFiveInOne(s, new Wujin.Sim.Rng(Environment.TickCount));
                if (m > 0) { SrpgAudio.Play("sfx_levelup"); Profile.Save(); UiKit.Toast($"已合成升阶 {m} 枚高阶圣印！"); Rebuild(); }
                else UiKit.Toast("背包内同品质满 5 枚即可自动升阶");
            }, 21);

            UiKit.GlossyBtn(card, "粉尘洗炼", new Vector2(204f, 64f), new Vector2(218f, -258f), BtnSkin.Mint, () =>
            {
                if (SrpgMeta.ReforgeSocketSeal(s, _selectedSocket, new Wujin.Sim.Rng(Environment.TickCount)))
                {
                    SrpgAudio.Play("sfx_emblem_inscribe");
                    Profile.Save();
                    Rebuild();
                }
                else UiKit.Toast("需先镶嵌圣印且拥有足够圣印粉尘");
            }, 21);
        }

        void BuildBannerSub(RectTransform root, SaveData s)
        {
            // 对标参考图9：顶部青蓝放射聚光舞台 + 双翼战旗 + 木纹阶位铭牌 + 右下绿色晋升按钮
            var stage = UiKit.CoverFrame(root, "ui_stage_radial", new Vector2(716f, 336f), new Vector2(0f, 324f), Theme.Hex("194859"), true, "BannerStage");
            UiKit.WingedPlaque(stage, "誓约战旗", new Vector2(0f, 124f), new Vector2(340f, 80f), 26);

            var plate = UiKit.Icon(stage, "ui_nameplate_brown", new Vector2(198f, 44f), new Vector2(0f, 58f));
            plate.preserveAspect = false;
            UiKit.Label(plate.transform, $"誓约第 {s.BannerTier} 阶", 19, Color.white, Vector2.zero, new Vector2(180f, 36f), TextAnchor.MiddleCenter, true, true);

            var banIc = UiKit.Icon(stage, "ui_crest_banner", new Vector2(180f, 188f), new Vector2(0f, -40f));
            banIc.gameObject.AddComponent<CampBobFx>().ScaleY = 0.025f;

            UiKit.GlossyBtn(stage, s.BannerTier >= 5 ? "已满阶" : $"升阶 ({35 * s.BannerTier}魂)", new Vector2(174f, 52f), new Vector2(246f, -118f), s.BannerTier >= 5 ? BtnSkin.Gray : BtnSkin.Green, () =>
            {
                if (SrpgMeta.UpgradeBannerTier(s)) { SrpgAudio.Play("sfx_levelup"); Profile.Save(); Rebuild(); }
                else UiKit.Toast("魂晶或金币不足，或已达最高旗阶");
            }, 18);

            var lockPill = UiKit.SlicedBox(stage, "ui_9s_dark_pill", new Vector2(216f, 34f), new Vector2(-224f, -126f), Color.white, "LockStone");
            UiKit.Label(lockPill.transform, $"锁词晶石：{s.BannerLock}", 16, Theme.Gold, Vector2.zero, new Vector2(198f, 30f), TextAnchor.MiddleCenter, true, true);

            // 下半区：羊皮纸词条锁定洗炼台
            var card = UiKit.ParchmentCard(root, new Vector2(716f, 586f), new Vector2(0f, -150f), "BannerCard");
            string passive = s.BannerTier >= 2 ? "已激活【战旗庇护】：每战首次我方濒死免死并套25%护盾" : "提示：升至第 2 阶解锁【全队濒死免死护盾】特权";
            UiKit.SectionBanner(card, passive, new Vector2(656f, 40f), new Vector2(0f, 240f), true, 17);

            for (int i = 0; i < 4; i++)
            {
                var af = s.BannerAffixes[i];
                var row = UiKit.TaskCard(card, new Vector2(656f, 88f), new Vector2(0f, 146f - i * 98f), "Af_" + i);
                UiKit.RaritySlot(row, af.Rarity + 1, "ic_banner", new Vector2(68f, 68f), new Vector2(-276f, 2f), Theme.GearRarityLabel(af.Rarity));
                UiKit.Label(row, SrpgMeta.BannerStatText((BannerStat)af.Stat, af.Value), 22, Theme.TextDark, new Vector2(-12f, 2f), new Vector2(360f, 44f), TextAnchor.MiddleLeft, true, false);

                int cap = i;
                UiKit.GlossyBtn(row, af.Locked ? "已锁定" : "未锁定", new Vector2(138f, 50f), new Vector2(238f, 2f), af.Locked ? BtnSkin.Red : BtnSkin.Blue, () =>
                {
                    af.Locked = !af.Locked;
                    Profile.Save();
                    Rebuild();
                }, 18, af.Locked ? "icon_lock" : null);
            }

            UiKit.GlossyBtn(card, "洗炼未锁定词条 (120金币)", new Vector2(416f, 76f), new Vector2(0f, -226f), BtnSkin.Yellow, () =>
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
            var stage = UiKit.CoverFrame(root, "ui_stage_sanctuary", new Vector2(716f, 204f), new Vector2(0f, 390f), Theme.Hex("1F324A"), true, "AcadStage");
            UiKit.WingedPlaque(stage, "皇家战术学院", new Vector2(0f, 52f), new Vector2(380f, 82f), 26);
            var tomePill = UiKit.SlicedBox(stage, "ui_9s_dark_pill", new Vector2(340f, 36f), new Vector2(0f, -54f), Color.white, "TomePill");
            UiKit.Label(tomePill.transform, $"当前战术秘典：{s.TomePage} 卷  ·  通关主线掉落", 17, Theme.Gold, Vector2.zero, new Vector2(320f, 30f), TextAnchor.MiddleCenter, true, true);

            var card = UiKit.ParchmentCard(root, new Vector2(716f, 720f), new Vector2(0f, -84f), "AcadCard");
            for (int i = 0; i < 8; i++)
            {
                var kind = (TechKind)i;
                int lv = s.TechLv[i];
                int max = SrpgMeta.TechMaxLv[i];
                float tx = (i % 2 == 0) ? -166f : 166f;
                float ty = 252f - (i / 2) * 168f;

                var item = UiKit.TaskCard(card, new Vector2(322f, 156f), new Vector2(tx, ty), "Tech_" + i);
                UiKit.RaritySlot(item, i == 0 ? 5 : 3, i == 0 ? "ui_nav_battle" : "ic_tome", new Vector2(64f, 64f), new Vector2(-116f, 36f), $"{lv}/{max}");
                UiKit.Label(item, SrpgMeta.TechNames[i], 20, Theme.TextDark, new Vector2(24f, 48f), new Vector2(198f, 28f), TextAnchor.MiddleLeft, true, false);
                UiKit.Label(item, SrpgMeta.TechDesc(kind, lv), 14, Theme.TextMuted, new Vector2(24f, 14f), new Vector2(198f, 38f), TextAnchor.MiddleLeft, false, false);

                bool maxed = lv >= max;
                int needP = SrpgMeta.TechCostPage(kind, lv);
                int needG = SrpgMeta.TechCostGold(kind, lv);
                bool canUp = !maxed && s.TomePage >= needP && s.Gold >= needG;
                string btnTxt = maxed ? "已研习满级" : $"研习 ({needP}秘典/{needG}金)";
                var capK = kind;
                UiKit.GlossyBtn(item, btnTxt, new Vector2(286f, 44f), new Vector2(0f, -48f), maxed ? BtnSkin.Gray : (canUp ? BtnSkin.Yellow : BtnSkin.Blue), () =>
                {
                    if (SrpgMeta.UpgradeTech(s, capK))
                    {
                        SrpgAudio.Play("sfx_levelup");
                        Profile.Save();
                        UiKit.Toast($"研习成功：{SrpgMeta.TechNames[(int)capK]} 提升！");
                        Rebuild();
                    }
                    else if (!maxed) UiKit.Toast("战术秘典或金币不足！通关主线章节可获秘典");
                }, 16, null, canUp);
            }
        }

        // ==================== Tab 4: 荣耀试炼场 & 魔物/地形全图鉴 ====================

        void BuildTrialsTab(SaveData s)
        {
            var content = UiKit.MakeRect(_pageArea, "TrialsBody");
            UiKit.Stretch(content, 0f, 76f, 0f, 0f);

            if (_trialSubTab == 0)
            {
                UiKit.WingedPlaque(content, "荣耀试炼场", new Vector2(0f, 456f), new Vector2(360f, 84f), 26);

                TrialBannerCard(content, new Vector2(0f, 244f), "battle_ch6", "boss_drakelord", "无尽纹章试炼塔",
                    $"波次死战到底，每破一波自动回血强化！\n最高纪录：第 {s.EndlessBestWave} 波",
                    ("ic_soul", "魂晶"), ("ui_crest_chest", "秘匣"), "挑战试炼塔", () => _onEnterTrial?.Invoke(BattleMode.Endless));

                TrialBannerCard(content, new Vector2(0f, -46f), "battle_ch2", "en_elite_boar", "草原围猎 · 机动突击",
                    "群狼与狂牙野猪王围攻，善用高地与骑兵克制斩首！",
                    ("ic_gem", "+80钻"), ("ui_crest_chest", "+2箱"), "出征围猎", () => _onEnterTrial?.Invoke(BattleMode.Hunt));

                TrialBannerCard(content, new Vector2(0f, -336f), "battle_ch5", "boss_afterbell", "王座双首领讨伐",
                    "直面双首领高压棋盘，检验护卫挡刀、再舞与奥义配合！",
                    ("ic_gem", "+120钻"), ("ic_soul", "+35魂"), "讨伐首领", () => _onEnterTrial?.Invoke(BattleMode.BossRush));
            }
            else if (_trialSubTab == 1)
            {
                UiKit.WingedPlaque(content, "魔物讨伐图鉴", new Vector2(0f, 456f), new Vector2(370f, 84f), 26);
                var card = UiKit.ParchmentCard(content, new Vector2(716f, 888f), new Vector2(0f, -36f), "MonsterCodex");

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

                    float cx = (i % 2 == 0) ? -166f : 166f;
                    float ty = 294f - (i / 2) * 184f;
                    var item = UiKit.TaskCard(card, new Vector2(322f, 172f), new Vector2(cx, ty), "En_" + idx);
                    int r = ed.IsBoss ? 6 : ed.IsElite ? 4 : 2;
                    UiKit.RaritySlot(item, r, ed.Art, new Vector2(88f, 88f), new Vector2(-106f, 24f), SrpgCatalog.ClassName(ed.Class), null, null, !seen);

                    UiKit.Label(item, seen ? ed.Name : "？？？(未遭遇)", 19, Theme.TextDark, new Vector2(34f, 52f), new Vector2(182f, 26f), TextAnchor.MiddleLeft, true, false);
                    UiKit.Label(item, seen ? ed.Desc : "在战役或试炼中遭遇后解锁图鉴", 13, Theme.TextMuted, new Vector2(34f, 10f), new Vector2(182f, 52f), TextAnchor.MiddleLeft, false, false);

                    var capId = ed.Id;
                    int gem = ed.IsBoss ? 60 : ed.IsElite ? 40 : 20;
                    bool canClaim = seen && !claimed;
                    string bTxt = !seen ? "未遭遇" : claimed ? "已领星钻" : $"领取 +{gem}钻";
                    UiKit.GlossyBtn(item, bTxt, new Vector2(286f, 42f), new Vector2(0f, -56f), canClaim ? BtnSkin.Yellow : BtnSkin.Gray, () =>
                    {
                        if (SrpgMeta.ClaimEnemyCodex(s, capId))
                        {
                            SrpgAudio.Play("sfx_soul_gain");
                            Profile.Save();
                            UiKit.Toast($"图鉴奖励：星钻 +{gem}！");
                            Rebuild();
                        }
                    }, 16, canClaim ? "ic_gem" : null, canClaim);
                }

                UiKit.GlossyBtn(card, "◀ 上一页", new Vector2(150f, 48f), new Vector2(-150f, -396f), BtnSkin.Blue, () => { _codexPage = Mathf.Max(0, _codexPage - 1); Rebuild(); }, 18);
                UiKit.Label(card, $"{_codexPage + 1} / {maxP + 1}", 21, Theme.TextDark, new Vector2(0f, -396f), new Vector2(110f, 36f));
                UiKit.GlossyBtn(card, "下一页 ▶", new Vector2(150f, 48f), new Vector2(150f, -396f), BtnSkin.Blue, () => { _codexPage = Mathf.Min(maxP, _codexPage + 1); Rebuild(); }, 18);
            }
            else
            {
                UiKit.WingedPlaque(content, "棋盘地形图鉴", new Vector2(0f, 456f), new Vector2(370f, 84f), 26);
                var card = UiKit.ParchmentCard(content, new Vector2(716f, 888f), new Vector2(0f, -36f), "TerrainCodex");

                for (int i = 1; i <= 12; i++)
                {
                    var td = SrpgCatalog.Terrains[i];
                    bool seen = s.SeenTerrains[i];
                    bool claimed = s.TerrainCodexClaimed[i];
                    bool canClaim = seen && !claimed;

                    float cx = -218f + ((i - 1) % 3) * 218f;
                    float cy = 304f - ((i - 1) / 3) * 204f;
                    var item = UiKit.TaskCard(card, new Vector2(208f, 192f), new Vector2(cx, cy), "Ter_" + i);
                    UiKit.RaritySlot(item, 3, td.Art, new Vector2(68f, 68f), new Vector2(-60f, 46f));
                    UiKit.Label(item, $"{td.Name}\n<size=14><color=#2563EB>{td.Badge}</color></size>", 18, Theme.TextDark, new Vector2(32f, 46f), new Vector2(114f, 52f), TextAnchor.MiddleLeft, true, false);
                    UiKit.Label(item, td.Desc, 13, Theme.TextMuted, new Vector2(0f, -6f), new Vector2(188f, 42f), TextAnchor.MiddleLeft, false, false);

                    var capT = td.Id;
                    UiKit.GlossyBtn(item, !seen ? "未发现" : claimed ? "已领取" : "领 +30钻", new Vector2(176f, 38f), new Vector2(0f, -64f), canClaim ? BtnSkin.Yellow : BtnSkin.Gray, () =>
                    {
                        if (SrpgMeta.ClaimTerrainCodex(s, capT))
                        {
                            SrpgAudio.Play("sfx_soul_gain");
                            Profile.Save();
                            UiKit.Toast("地形图鉴奖励：星钻 +30！");
                            Rebuild();
                        }
                    }, 15, null, canClaim);
                }
            }

            var subBar = UiKit.MakeRect(_pageArea, "TrialSubTabs");
            subBar.anchorMin = new Vector2(0f, 0f);
            subBar.anchorMax = new Vector2(1f, 0f);
            subBar.pivot = new Vector2(0.5f, 0f);
            subBar.sizeDelta = new Vector2(0f, 72f);
            subBar.anchoredPosition = Vector2.zero;

            string[] subs = { "三大试炼副本", "魔物图鉴领钻", "地形图鉴领钻" };
            for (int i = 0; i < 3; i++)
            {
                bool on = _trialSubTab == i;
                int cap = i;
                bool dot = (i == 1 && HasClaimableEnemyCodex(s)) || (i == 2 && HasClaimableTerrainCodex(s));
                UiKit.GlossyBtn(subBar, subs[i], new Vector2(224f, 56f), new Vector2(-236f + i * 236f, 0f), on ? BtnSkin.TabActive : BtnSkin.TabIdle, () =>
                {
                    _trialSubTab = cap;
                    _codexPage = 0;
                    Rebuild();
                }, 20, null, dot);
            }
        }

        static void TrialBannerCard(
            Transform parent, Vector2 pos, string bgKey, string bossArt, string title, string desc,
            (string Ic, string Txt) r1, (string Ic, string Txt) r2, string btnLabel, Action onGo)
        {
            var frame = UiKit.CoverFrame(parent, bgKey, new Vector2(712f, 268f), pos, Theme.CampGrass, true, "Trial_" + title);
            var shade = UiKit.RawBox(frame, new Vector2(704f, 260f), Vector2.zero, new Color(0.08f, 0.11f, 0.16f, 0.62f), ArtCache.Rounded, "Shade");

            var boss = UiKit.Icon(frame, bossArt, new Vector2(174f, 174f), new Vector2(-246f, -4f));
            boss.gameObject.AddComponent<CampBobFx>().ScaleY = 0.025f;

            UiKit.Label(frame, title, 28, Theme.Gold, new Vector2(54f, 84f), new Vector2(440f, 38f), TextAnchor.MiddleLeft, true, true);
            UiKit.Label(frame, desc, 17, Color.white, new Vector2(54f, 26f), new Vector2(440f, 62f), TextAnchor.MiddleLeft, true, true);

            UiKit.RaritySlot(frame, 4, r1.Ic, new Vector2(72f, 72f), new Vector2(-118f, -66f), r1.Txt);
            UiKit.RaritySlot(frame, 5, r2.Ic, new Vector2(72f, 72f), new Vector2(-34f, -66f), r2.Txt);

            UiKit.GlossyBtn(frame, btnLabel, new Vector2(218f, 68f), new Vector2(198f, -66f), BtnSkin.Yellow, onGo, 23);
        }

        // ==================== 底部深炭木纹 5-Tab 浮雕徽章导航栏（对标参考图5 & 图11） ====================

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
                float x = -296f + i * 148f;
                float y = botPad * 0.5f + (isCenter ? 16f : 4f) + (active ? 8f : 0f);

                var slot = UiKit.MakeRect(_tabBar, "NavTab_" + i);
                slot.sizeDelta = new Vector2(142f, isCenter ? 132f : 112f);
                slot.anchoredPosition = new Vector2(x, y);

                if (active)
                {
                    var glow = UiKit.RawBox(slot, new Vector2(isCenter ? 128f : 108f, isCenter ? 94f : 82f), new Vector2(0f, 14f), new Color(1f, 0.82f, 0.25f, 0.22f), ArtCache.Rounded, "ActiveGlow");
                }

                float icSz = isCenter ? (active ? 114f : 104f) : (active ? 84f : 74f);
                UiKit.Icon(slot, tabs[i].Icon, new Vector2(icSz, icSz), new Vector2(0f, isCenter ? 22f : 18f));
                UiKit.Label(slot, tabs[i].Label, active ? 23 : 20, active ? Theme.Gold : Theme.Hex("E7DED2"), new Vector2(0f, -34f), new Vector2(130f, 30f), TextAnchor.MiddleCenter, true, true);

                if (tabs[i].Dot)
                    UiKit.RedDot(slot, new Vector2(38f, 46f));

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
