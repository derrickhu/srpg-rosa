using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Wujin.Sim;

namespace Wujin
{
    /// <summary>
    /// 《无尽纹章》正俯视 6×8 / 7×9 战棋战场视图：
    /// 涵盖【战前布阵 + 铺设地形券 + 敌军威胁/克制预览】、【CTB 行动条自动交锋 + 集火/奥义/药剂三大微操】、
    /// 以及【战后纹章三选一 / 行商营地 / 纹章圣泉 / 整章星级结算】。
    /// </summary>
    public sealed class BattleStageView : MonoBehaviour
    {
        RectTransform _root;
        RectTransform _boardRect;
        RectTransform _gridLayer, _terrainLayer, _overlayLayer, _unitLayer, _fxLayer;
        RectTransform _topHud, _bottomHud, _potionBar, _ctbBar;

        BattleMode _mode;
        SrpgBattle _battle;
        int _endlessWave = 1;
        float _cellSize;
        Vector2 _gridOrigin;

        HeroId? _selectedDeployHero;
        TerrainId? _selectedTicketKind;
        string _inspectedEnemyUid;

        readonly Dictionary<string, SrpgPuppet> _puppets = new Dictionary<string, SrpgPuppet>();
        bool _playingCombatLoop;
        Action _onExitToHub;

        public static BattleStageView OpenCampaign(Transform parent, Action onExitToHub)
        {
            var go = new GameObject("BattleStageView");
            var v = go.AddComponent<BattleStageView>();
            v._mode = BattleMode.Campaign;
            v._onExitToHub = onExitToHub;
            v.InitRoot(parent);
            v.LoadCurrentRunNode();
            return v;
        }

        public static BattleStageView OpenTrial(Transform parent, BattleMode trialMode, Action onExitToHub)
        {
            var go = new GameObject("BattleStageView");
            var v = go.AddComponent<BattleStageView>();
            v._mode = trialMode;
            v._onExitToHub = onExitToHub;
            v.InitRoot(parent);
            v.StartTrialBattle();
            return v;
        }

        void InitRoot(Transform parent)
        {
            _root = UiKit.MakeRect(parent, "BattleScreen");
            UiKit.Stretch(_root);
        }

        void LoadCurrentRunNode()
        {
            StopAllCoroutines();
            _playingCombatLoop = false;
            UiKit.Clear(_root);
            UiKit.Clear(UiKit.ModalRoot);
            _puppets.Clear();

            var s = Profile.S;
            if (s.Run == null || !s.Run.Active)
            {
                ExitToHub();
                return;
            }

            if (s.Run.PendingLootChoices != null && s.Run.PendingLootChoices.Count > 0)
            {
                BuildChapterBackdrop(SrpgCatalog.Chapter(s.Run.Chapter));
                ShowLootChoiceModal();
                return;
            }

            var ch = SrpgCatalog.Chapter(s.Run.Chapter);
            var node = ch.Nodes[Mathf.Clamp(s.Run.NodeIndex, 0, ch.Nodes.Length - 1)];

            if (node.Kind == NodeKind.CampShop)
            {
                BuildCampShopScreen(ch);
                return;
            }
            if (node.Kind == NodeKind.SpringEvent)
            {
                BuildSpringEventScreen(ch);
                return;
            }

            _battle = SrpgMeta.CreateBattleForCurrentNode(s, Environment.TickCount);
            SrpgAudio.PlayBgm("deploy");
            BuildChessboardScene(ch.BattleBg, Theme.Hex(ch.GroundHex), $"{ch.Name} · {node.Name}");
        }

        void StartTrialBattle()
        {
            StopAllCoroutines();
            _playingCombatLoop = false;
            UiKit.Clear(_root);
            UiKit.Clear(UiKit.ModalRoot);
            _puppets.Clear();

            var s = Profile.S;
            var lo = SrpgMeta.BuildArmyLoadout(s, includeActiveRun: false);
            lo.Potions[(int)PotionId.HealFlask] = 1;
            lo.Potions[(int)PotionId.WarHorn] = 1;
            lo.TerrainTickets[(int)TerrainId.High] = 1;
            lo.TerrainTickets[(int)TerrainId.Forest] = 1;

            StageBlueprint bp;
            string bg = "battle_ch1";
            string title;
            float scale = 1f + SrpgMeta.TotalClearedChapters(s) * 0.25f;

            if (_mode == BattleMode.Endless)
            {
                _endlessWave = 1;
                title = "无尽纹章试炼 · 第 1 波";
                bp = new StageBlueprint
                {
                    Name = title, Width = 6, Height = 8, DeployRows = 3, GoldReward = 30,
                    Terrains = new[] { new TerrainTile(TerrainId.High, 1, 2), new TerrainTile(TerrainId.High, 4, 2), new TerrainTile(TerrainId.Forest, 2, 4), new TerrainTile(TerrainId.Forest, 3, 4) },
                    Enemies = new[] { new EnemySpawn(EnemyId.Slime, 1, 6), new EnemySpawn(EnemyId.Wolf, 3, 6), new EnemySpawn(EnemyId.Spore, 4, 6) }
                };
                scale = 0.90f;
            }
            else if (_mode == BattleMode.Hunt)
            {
                title = "草原围猎 · 狼王突围";
                bg = "battle_ch2";
                bp = new StageBlueprint
                {
                    Name = title, Width = 6, Height = 8, DeployRows = 3, GoldReward = 50,
                    Terrains = new[] { new TerrainTile(TerrainId.High, 1, 2), new TerrainTile(TerrainId.High, 4, 2), new TerrainTile(TerrainId.Forest, 2, 3), new TerrainTile(TerrainId.Forest, 3, 3) },
                    Enemies = new[] { new EnemySpawn(EnemyId.EliteBoar, 2, 6), new EnemySpawn(EnemyId.Wolf, 0, 6), new EnemySpawn(EnemyId.Wolf, 5, 6), new EnemySpawn(EnemyId.Panther, 3, 5) }
                };
            }
            else
            {
                title = "首领连战 · 龙王讨伐";
                bg = "battle_ch5";
                bp = new StageBlueprint
                {
                    Name = title, Width = 7, Height = 9, DeployRows = 3, GoldReward = 80,
                    Terrains = new[] { new TerrainTile(TerrainId.High, 1, 2), new TerrainTile(TerrainId.High, 5, 2), new TerrainTile(TerrainId.Blood, 3, 4) },
                    Enemies = new[] { new EnemySpawn(EnemyId.BossDrakelord, 3, 7), new EnemySpawn(EnemyId.BossBloodfang, 1, 6), new EnemySpawn(EnemyId.Wyrm, 5, 6) }
                };
            }

            _battle = new SrpgBattle(Environment.TickCount, bp, lo, scale) { AutoUlt = s.AutoUlt == 1 };
            SrpgAudio.PlayBgm("deploy");
            BuildChessboardScene(bg, Theme.MeadowBg, title);
        }

        // ==================== 构建正俯视棋盘与阶段 HUD ====================

        void BuildChapterBackdrop(ChapterDef ch)
        {
            UiKit.CoverBg(_root, ch.BattleBg, Theme.Hex(ch.GroundHex));
        }

        void BuildChessboardScene(string bgArt, Color groundFallback, string headerTitle)
        {
            UiKit.CoverBg(_root, bgArt, groundFallback);

            float topPad = UiKit.SafeTopPad();
            float botPad = UiKit.SafeBottomPad();

            // 棋盘居中容器
            _boardRect = UiKit.MakeRect(_root, "Chessboard");
            float maxBoardW = 684f;
            float maxBoardH = 770f;
            _cellSize = Mathf.Floor(Mathf.Min(maxBoardW / _battle.Width, maxBoardH / _battle.Height));
            float bw = _cellSize * _battle.Width;
            float bh = _cellSize * _battle.Height;
            _boardRect.sizeDelta = new Vector2(bw, bh);
            _boardRect.anchoredPosition = new Vector2(0f, 42f);
            _gridOrigin = new Vector2(-bw * 0.5f + _cellSize * 0.5f, -bh * 0.5f + _cellSize * 0.5f);

            _gridLayer = UiKit.MakeRect(_boardRect, "GridCells");
            UiKit.Stretch(_gridLayer);
            _terrainLayer = UiKit.MakeRect(_boardRect, "Terrains");
            UiKit.Stretch(_terrainLayer);
            _overlayLayer = UiKit.MakeRect(_boardRect, "Overlays");
            UiKit.Stretch(_overlayLayer);
            _unitLayer = UiKit.MakeRect(_boardRect, "Units");
            UiKit.Stretch(_unitLayer);
            _fxLayer = UiKit.MakeRect(_boardRect, "Vfx");
            UiKit.Stretch(_fxLayer);

            _topHud = UiKit.MakeRect(_root, "TopHud");
            _topHud.anchorMin = new Vector2(0f, 1f);
            _topHud.anchorMax = new Vector2(1f, 1f);
            _topHud.pivot = new Vector2(0.5f, 1f);
            _topHud.sizeDelta = new Vector2(0f, 175f);
            _topHud.anchoredPosition = new Vector2(0f, -topPad);

            _bottomHud = UiKit.MakeRect(_root, "BottomHud");
            _bottomHud.anchorMin = new Vector2(0f, 0f);
            _bottomHud.anchorMax = new Vector2(1f, 0f);
            _bottomHud.pivot = new Vector2(0.5f, 0f);
            _bottomHud.sizeDelta = new Vector2(0f, 290f);
            _bottomHud.anchoredPosition = new Vector2(0f, botPad);

            _selectedDeployHero = _battle.Loadout.Bench.Length > 0 ? _battle.Loadout.Bench[0] : (HeroId?)null;
            _selectedTicketKind = null;
            _inspectedEnemyUid = null;

            RefreshBoardStaticLayers();
            RebuildAllPuppets();
            RefreshHudForPhase(headerTitle);
        }

        Vector2 CellToPos(Cell c) => _gridOrigin + new Vector2(c.X * _cellSize, c.Y * _cellSize);

        void RefreshBoardStaticLayers()
        {
            UiKit.Clear(_gridLayer);
            UiKit.Clear(_terrainLayer);
            UiKit.Clear(_overlayLayer);

            HashSet<Cell> threatSet = null;
            if (!string.IsNullOrEmpty(_inspectedEnemyUid))
                threatSet = new HashSet<Cell>(_battle.GetEnemyThreatCells(_inspectedEnemyUid));

            for (int y = 0; y < _battle.Height; y++)
            {
                for (int x = 0; x < _battle.Width; x++)
                {
                    var cell = new Cell(x, y);
                    Vector2 pos = CellToPos(cell);

                    // 棋盘浅网格线与布阵高亮
                    bool isDeploy = _battle.Phase == BattlePhase.Deploy && _battle.IsDeployCell(cell);
                    Color cellCol = isDeploy ? Theme.DeployFill : ((x + y) % 2 == 0 ? new Color(1f, 1f, 1f, 0.08f) : new Color(0f, 0f, 0f, 0.05f));
                    var tile = UiKit.RawBox(_gridLayer, new Vector2(_cellSize - 3f, _cellSize - 3f), pos, cellCol, ArtCache.Rounded, $"C_{x}_{y}");
                    if (isDeploy)
                        UiKit.RawBox(tile.transform, new Vector2(_cellSize - 7f, _cellSize - 7f), Vector2.zero, Theme.DeployBorder.WithA(0.24f), ArtCache.Rounded, "b");

                    var captured = cell;
                    UiKit.TapArea(tile.rectTransform, () => OnCellClicked(captured), "");

                    // 敌方首轮攻击威胁红格预览
                    if (threatSet != null && threatSet.Contains(cell))
                        UiKit.RawBox(_overlayLayer, new Vector2(_cellSize - 6f, _cellSize - 6f), pos, Theme.ThreatFill, ArtCache.Rounded, "Threat");

                    // 无黑边地形贴纸 + 规则角标
                    var tid = _battle.GetTerrain(cell);
                    if (tid != TerrainId.Plain)
                    {
                        var spec = SrpgCatalog.Terrain(tid);
                        if (!string.IsNullOrEmpty(spec.Art))
                            UiKit.Icon(_terrainLayer, spec.Art, new Vector2(_cellSize * 0.94f, _cellSize * 0.94f), pos);
                        if (!string.IsNullOrEmpty(spec.Badge))
                        {
                            var badge = UiKit.RawBox(_terrainLayer, new Vector2(68f, 22f), pos + new Vector2(0f, -_cellSize * 0.34f), Theme.Ink.WithA(0.82f), ArtCache.Rounded, "Badge");
                            Color bCol = (tid == TerrainId.High || tid == TerrainId.Forest || tid == TerrainId.Blood || tid == TerrainId.Lever) ? Theme.Primary : Theme.WarnOnDark;
                            UiKit.Label(badge.transform, spec.Badge, 14, bCol, Vector2.zero, new Vector2(66f, 20f), TextAnchor.MiddleCenter, true);
                        }
                    }
                }
            }

            // 布阵期绘制克制优势提示角标
            if (_battle.Phase == BattlePhase.Deploy)
            {
                var links = _battle.GetCounterPreviewLinks();
                foreach (var lk in links)
                {
                    Vector2 p = CellToPos(lk.Ally.Pos) + new Vector2(_cellSize * 0.30f, _cellSize * 0.28f);
                    var tag = UiKit.RawBox(_overlayLayer, new Vector2(54f, 22f), p, lk.Advantage ? Theme.Success : Theme.Danger, ArtCache.Rounded, "Cnt");
                    UiKit.Label(tag.transform, lk.Advantage ? "克制↑" : "被克↓", 13, Theme.Paper, Vector2.zero, new Vector2(52f, 20f), TextAnchor.MiddleCenter, true);
                }
            }
        }

        void RebuildAllPuppets()
        {
            UiKit.Clear(_unitLayer);
            _puppets.Clear();
            // 按 Y 从北到南排序生成，保证南侧前排自然遮挡北侧
            var sorted = new List<BoardUnit>(_battle.Units);
            sorted.Sort((a, b) => b.Pos.Y.CompareTo(a.Pos.Y));

            foreach (var u in sorted)
            {
                if (!u.Alive) continue;
                var uid = u.Uid;
                var pup = SrpgPuppet.Create(_unitLayer, u, CellToPos(u.Pos), _cellSize, () => OnUnitClicked(uid));
                pup.SyncBars(u.Hp, u.MaxHp, u.Shield, u.Energy, _battle.FocusEnemyUid == u.Uid);
                _puppets[u.Uid] = pup;
            }
        }

        void SortPuppetsByDepth()
        {
            var list = new List<SrpgPuppet>(_puppets.Values);
            list.Sort((a, b) => b.Rect.anchoredPosition.y.CompareTo(a.Rect.anchoredPosition.y));
            for (int i = 0; i < list.Count; i++)
                list[i].Rect.SetSiblingIndex(i);
        }

        void OnCellClicked(Cell c)
        {
            if (_battle.Phase != BattlePhase.Deploy) return;

            if (_selectedTicketKind.HasValue)
            {
                var tk = _selectedTicketKind.Value;
                if (_battle.PlaceTerrainTicket(tk, c))
                {
                    SrpgAudio.Play("sfx_place_high");
                    Profile.Save();
                    if (_battle.TicketsLeft[(int)tk] <= 0) _selectedTicketKind = null;
                    RefreshBoardStaticLayers();
                    RefreshHudForPhase(null);
                }
                else
                {
                    UiKit.Toast("请点击空旷平地格铺设地形券");
                }
                return;
            }

            if (_selectedDeployHero.HasValue && _battle.IsDeployCell(c))
            {
                if (_battle.PlaceOrMoveHero(_selectedDeployHero.Value, c))
                {
                    SrpgAudio.Play("sfx_deploy");
                    RefreshBoardStaticLayers();
                    RebuildAllPuppets();
                    RefreshHudForPhase(null);
                }
                else
                {
                    UiKit.Toast($"已达当前上阵上限 ({_battle.Loadout.MaxDeploy} 人)，可在【战备-战术学院】扩编！");
                }
            }
        }

        void OnUnitClicked(string uid)
        {
            var u = _battle.FindUnit(uid);
            if (u == null || !u.Alive) return;

            if (_battle.Phase == BattlePhase.Deploy)
            {
                if (u.Faction == Faction.Player)
                {
                    if (_selectedDeployHero.HasValue && _selectedDeployHero.Value != u.HeroId)
                    {
                        _battle.PlaceOrMoveHero(_selectedDeployHero.Value, u.Pos);
                        SrpgAudio.Play("sfx_deploy");
                    }
                    else
                    {
                        _selectedDeployHero = u.HeroId;
                        UiKit.Toast($"已选中 {u.Name}，点击绿色布阵格可调换站位");
                    }
                    RefreshBoardStaticLayers();
                    RebuildAllPuppets();
                    RefreshHudForPhase(null);
                }
                else
                {
                    _inspectedEnemyUid = _inspectedEnemyUid == uid ? null : uid;
                    RefreshBoardStaticLayers();
                    var edef = SrpgCatalog.Enemy(u.EnemyId);
                    UiKit.Toast($"{u.Name} ({SrpgCatalog.ClassName(u.Class)}) 血:{u.Hp} 攻:{u.Atk} · {edef.Desc}");
                }
                return;
            }

            if (_battle.Phase == BattlePhase.Combat)
            {
                if (u.Faction == Faction.Enemy)
                {
                    _battle.ToggleFocusTarget(u.Uid);
                    SrpgAudio.Play("ui_click");
                    SyncAllPuppetBars();
                    UiKit.Toast(_battle.FocusEnemyUid == u.Uid ? $"已标记集火：{u.Name}！" : "已取消集火标记");
                }
                else if (u.Energy >= 100)
                {
                    CastHeroUltFromUi(u.Uid);
                }
            }
        }

        // ==================== 顶部与底部阶段 HUD ====================

        string _cachedTitle = "";

        void RefreshHudForPhase(string titleOverride)
        {
            if (!string.IsNullOrEmpty(titleOverride)) _cachedTitle = titleOverride;
            UiKit.Clear(_topHud);
            UiKit.Clear(_bottomHud);

            // 顶部主信息栏
            var topBar = UiKit.InkCard(_topHud, new Vector2(714f, 68f), new Vector2(0f, -38f), Theme.Panel, "TopBar");
            UiKit.StickerBtn(topBar, "撤退", new Vector2(96f, 48f), new Vector2(-296f, 0f), Theme.Danger, ExitToHub, 22);

            string roundStr = _battle.Phase == BattlePhase.Deploy
                ? $"布阵阶段 ({_battle.DeployedPlayerCount()}/{_battle.Loadout.MaxDeploy})"
                : (_mode == BattleMode.Endless ? $"第 {_endlessWave} 波 · 回合 {_battle.Round}" : $"第 {_battle.Round}/{SrpgBalance.Current.MaxBattleRounds} 回合");
            UiKit.Label(topBar, $"{_cachedTitle}\n<size=18>{roundStr}</size>", 22, Theme.Paper, new Vector2(-24f, 0f), new Vector2(400f, 58f), TextAnchor.MiddleCenter, true, true);

            // 倍速按钮与自动奥义按钮
            int spd = Profile.S.SpeedMode;
            UiKit.StickerBtn(topBar, $"x{spd}", new Vector2(76f, 48f), new Vector2(212f, 0f), Theme.Secondary, () =>
            {
                Profile.S.SpeedMode = Profile.S.SpeedMode >= 3 ? 1 : Profile.S.SpeedMode + 1;
                Profile.Save();
                RefreshHudForPhase(null);
            }, 22);

            bool autoU = Profile.S.AutoUlt == 1;
            UiKit.StickerBtn(topBar, autoU ? "自动大招" : "手动大招", new Vector2(108f, 48f), new Vector2(304f, 0f), autoU ? Theme.Success : Theme.Secondary, () =>
            {
                Profile.S.AutoUlt = Profile.S.AutoUlt == 1 ? 0 : 1;
                _battle.AutoUlt = Profile.S.AutoUlt == 1;
                Profile.Save();
                RefreshHudForPhase(null);
            }, 19);

            // 章节节点进度指示条
            if (_mode == BattleMode.Campaign && Profile.S.Run != null && Profile.S.Run.Active)
            {
                var ch = SrpgCatalog.Chapter(Profile.S.Run.Chapter);
                var strip = UiKit.InkCard(_topHud, new Vector2(680f, 44f), new Vector2(0f, -102f), Theme.PanelDark, "NodeStrip");
                float stepX = 600f / Mathf.Max(1, ch.Nodes.Length - 1);
                for (int i = 0; i < ch.Nodes.Length; i++)
                {
                    float nx = -300f + i * stepX;
                    bool cur = i == Profile.S.Run.NodeIndex;
                    bool passed = i < Profile.S.Run.NodeIndex;
                    Color nc = cur ? Theme.Primary : passed ? Theme.Success : Theme.Secondary;
                    var dot = UiKit.RawBox(strip, new Vector2(cur ? 76f : 64f, 30f), new Vector2(nx, 0f), nc, ArtCache.Rounded, "N" + i);
                    string shortName = ch.Nodes[i].Kind == NodeKind.Boss ? "首领"
                        : ch.Nodes[i].Kind == NodeKind.Elite ? "精英"
                        : ch.Nodes[i].Kind == NodeKind.CampShop ? "营地"
                        : ch.Nodes[i].Kind == NodeKind.SpringEvent ? "圣泉"
                        : $"战{i + 1}";
                    UiKit.Label(dot.transform, shortName, 15, cur ? Theme.Ink : Theme.Paper, Vector2.zero, new Vector2(72f, 28f), TextAnchor.MiddleCenter, true);
                }
            }

            if (_battle.Phase == BattlePhase.Deploy)
                BuildDeployBottomHud();
            else
                BuildCombatBottomHud();
        }

        void BuildDeployBottomHud()
        {
            // 1. 地形券工具条 + 视频赠券
            var ticketBar = UiKit.InkCard(_bottomHud, new Vector2(714f, 62f), new Vector2(0f, 232f), Theme.Panel, "TicketBar");
            UiKit.Label(ticketBar, "地形改造:", 18, Theme.Paper, new Vector2(-292f, 0f), new Vector2(100f, 44f), TextAnchor.MiddleLeft, true);

            TerrainId[] showTers = { TerrainId.High, TerrainId.Forest, TerrainId.Wall, TerrainId.Blood };
            for (int i = 0; i < showTers.Length; i++)
            {
                var tk = showTers[i];
                int cnt = _battle.TicketsLeft[(int)tk];
                bool sel = _selectedTicketKind == tk;
                Color c = sel ? Theme.Primary : (cnt > 0 ? Theme.Paper : Theme.Secondary);
                var btn = UiKit.StickerBtn(ticketBar, $"{SrpgCatalog.Terrain(tk).Name}×{cnt}", new Vector2(112f, 44f), new Vector2(-176f + i * 118f, 0f), c, () =>
                {
                    if (cnt <= 0) { UiKit.Toast("可在营地购买或点右侧免费领高地券"); return; }
                    _selectedTicketKind = _selectedTicketKind == tk ? (TerrainId?)null : tk;
                    RefreshHudForPhase(null);
                }, 17);
            }

            UiKit.StickerBtn(ticketBar, "领高地券", new Vector2(114f, 44f), new Vector2(288f, 0f), Theme.AdTeal, () =>
            {
                Profile.WatchRewardedAd("deploy_ticket", () =>
                {
                    _battle.GrantBonusTicket(TerrainId.High, 1);
                    _selectedTicketKind = TerrainId.High;
                    UiKit.Toast("获得高地券×1！点击棋盘平地即可铺设");
                    RefreshHudForPhase(null);
                });
            }, 17);

            // 2. 手牌英雄选阵栏
            var benchCard = UiKit.InkCard(_bottomHud, new Vector2(714f, 114f), new Vector2(0f, 134f), Theme.Paper, "Bench");
            var owned = new List<HeroId>();
            for (int i = 0; i < SrpgCatalog.HeroCount; i++)
                if (Profile.S.HeroStar[i] > 0) owned.Add((HeroId)i);

            int showCount = Mathf.Min(6, owned.Count);
            float startX = -(showCount - 1) * 56f;
            for (int i = 0; i < showCount; i++)
            {
                var hid = owned[i];
                var hdef = SrpgCatalog.Hero(hid);
                bool deployed = _battle.Units.Exists(u => u.Alive && u.Faction == Faction.Player && u.HeroId == hid);
                bool sel = _selectedDeployHero == hid && !_selectedTicketKind.HasValue;

                var slot = UiKit.InkCard(benchCard, new Vector2(104f, 94f), new Vector2(startX + i * 112f, 0f), sel ? Theme.Primary : (deployed ? Theme.Hex("DCFCE7") : Theme.PaperWarm), "H_" + hid);
                UiKit.Icon(slot, hdef.Art, new Vector2(64f, 64f), new Vector2(0f, 10f));
                UiKit.Label(slot, $"{hdef.Name} ★{Profile.S.HeroStar[(int)hid]}", 15, Theme.Ink, new Vector2(0f, -32f), new Vector2(100f, 22f), TextAnchor.MiddleCenter, true);
                if (deployed)
                {
                    var tag = UiKit.RawBox(slot, new Vector2(44f, 20f), new Vector2(26f, 34f), Theme.Success, ArtCache.Rounded, "On");
                    UiKit.Label(tag.transform, "已上", 12, Theme.Paper, Vector2.zero, new Vector2(42f, 18f));
                }

                var capH = hid;
                UiKit.TapArea(slot, () =>
                {
                    _selectedTicketKind = null;
                    _selectedDeployHero = capH;
                    RefreshHudForPhase(null);
                });
            }

            // 3. 底部一键推荐布阵 & 开始战斗大按钮
            UiKit.StickerBtn(_bottomHud, "推荐布阵", new Vector2(210f, 66f), new Vector2(-232f, 38f), Theme.Secondary, () =>
            {
                _battle.AutoDeployOptimal();
                RefreshBoardStaticLayers();
                RebuildAllPuppets();
                RefreshHudForPhase(null);
            }, 25);

            UiKit.StickerBtn(_bottomHud, "开始战斗 ▶", new Vector2(436f, 68f), new Vector2(114f, 38f), Theme.Primary, BeginCombatClicked, 30);
        }

        void BuildCombatBottomHud()
        {
            // 1. 右侧快捷战术药剂带
            _potionBar = UiKit.InkCard(_root, new Vector2(96f, 310f), new Vector2(318f, 90f), Theme.Panel.WithA(0.92f), "PotionBelt");
            UiKit.Label(_potionBar, "药剂", 17, Theme.Primary, new Vector2(0f, 134f), new Vector2(88f, 24f), TextAnchor.MiddleCenter, true);
            for (int i = 0; i < 4; i++)
            {
                var pid = (PotionId)i;
                var pdef = SrpgCatalog.Potion(pid);
                int cnt = _battle.PotionsLeft[i];
                var btn = UiKit.StickerBtn(_potionBar, $"{pdef.Name.Substring(0, 2)}×{cnt}", new Vector2(82f, 56f), new Vector2(0f, 82f - i * 66f), cnt > 0 ? Theme.Paper : Theme.Secondary, () =>
                {
                    if (_battle.TryUsePotion(pid))
                    {
                        SrpgAudio.Play("sfx_potion");
                        Profile.Save();
                        SyncAllPuppetBars();
                        UiKit.Toast($"已施放【{pdef.Name}】！");
                        RefreshCombatDynamicHud();
                    }
                    else UiKit.Toast("该战术药剂已用完，可在营地补充");
                }, 16);
            }

            // 2. 英雄本命觉醒奥义头像栏（满能高亮金框可手点释放！）
            var ultStrip = UiKit.InkCard(_bottomHud, new Vector2(714f, 128f), new Vector2(0f, 146f), Theme.Panel, "UltStrip");
            UiKit.Label(ultStrip, "点击敌军可挂【集火】 · 能量100%点击头像放【觉醒奥义】", 16, Theme.Paper, new Vector2(0f, 48f), new Vector2(680f, 24f), TextAnchor.MiddleCenter, false);

            var players = _battle.Units.FindAll(u => u.IsHero);
            float sx = -(players.Count - 1) * 56f;
            for (int i = 0; i < players.Count; i++)
            {
                var u = players[i];
                bool ready = u.Alive && u.Energy >= 100;
                Color cardCol = !u.Alive ? Theme.Hex("4B5563") : ready ? Theme.Primary : Theme.Paper;
                var card = UiKit.InkCard(ultStrip, new Vector2(104f, 84f), new Vector2(sx + i * 112f, -10f), cardCol, "U_" + u.Uid);
                UiKit.Icon(card, u.Art, new Vector2(56f, 56f), new Vector2(0f, 10f), u.Alive ? Color.white : new Color(0.4f, 0.4f, 0.4f, 0.8f));
                string sub = !u.Alive ? "阵亡" : ready ? "释放奥义!" : $"{u.Energy}%";
                UiKit.Label(card, sub, 15, ready ? Theme.Danger : Theme.Ink, new Vector2(0f, -28f), new Vector2(98f, 22f), TextAnchor.MiddleCenter, true);

                var uid = u.Uid;
                UiKit.TapArea(card, () => CastHeroUltFromUi(uid), "sfx_emblem_awaken");
            }

            // 3. 底部 CTB 实时速度行动序队列条
            _ctbBar = UiKit.InkCard(_bottomHud, new Vector2(714f, 68f), new Vector2(0f, 40f), Theme.PanelDark, "CtbQueue");
            RefreshCtbQueueBar();
        }

        void RefreshCombatDynamicHud()
        {
            if (_potionBar != null) Destroy(_potionBar.gameObject);
            RefreshHudForPhase(null);
        }

        void RefreshCtbQueueBar()
        {
            if (_ctbBar == null) return;
            UiKit.Clear(_ctbBar);
            UiKit.Label(_ctbBar, "行动条", 17, Theme.Primary, new Vector2(-306f, 0f), new Vector2(76f, 48f), TextAnchor.MiddleCenter, true);
            var queue = _battle.GetTurnQueue(8);
            for (int i = 0; i < queue.Count; i++)
            {
                var u = _battle.FindUnit(queue[i]);
                if (u == null) continue;
                Color frameCol = u.Faction == Faction.Player ? Theme.Hex("3B82F6") : Theme.HpRed;
                var chip = UiKit.InkCard(_ctbBar, new Vector2(i == 0 ? 64f : 54f, i == 0 ? 54f : 46f), new Vector2(-228f + i * 74f, 0f), frameCol, "Q" + i);
                UiKit.Icon(chip, u.Art, new Vector2(42f, 42f), Vector2.zero);
            }
        }

        void CastHeroUltFromUi(string uid)
        {
            if (!_battle.CanCastUltimate(uid))
            {
                UiKit.Toast("奥义能量尚未蓄满（需100%）");
                return;
            }
            _battle.Events.Clear();
            if (_battle.TryCastUltimate(uid))
            {
                SrpgAudio.Play("sfx_emblem_awaken");
                StartCoroutine(PlayPendingBattleEvents());
                RefreshCombatDynamicHud();
            }
        }

        void SyncAllPuppetBars()
        {
            foreach (var u in _battle.Units)
                if (_puppets.TryGetValue(u.Uid, out var p))
                    p.SyncBars(u.Hp, u.MaxHp, u.Shield, u.Energy, _battle.FocusEnemyUid == u.Uid);
        }

        // ==================== 自动战棋事件化演出主循环 ====================

        void BeginCombatClicked()
        {
            if (_potionBar != null) Destroy(_potionBar.gameObject);
            if (!_battle.StartCombat()) return;
            SrpgAudio.Play("sfx_deploy");
            SrpgAudio.PlayBgm("battle");
            RefreshBoardStaticLayers();
            SyncAllPuppetBars();
            RefreshHudForPhase(null);
            if (!_playingCombatLoop)
                StartCoroutine(CombatLoopRoutine());
        }

        IEnumerator CombatLoopRoutine()
        {
            _playingCombatLoop = true;
            yield return new WaitForSeconds(0.22f);

            while (_battle.Phase == BattlePhase.Combat)
            {
                _battle.Events.Clear();
                bool acted = _battle.ExecuteNextTurn();
                RefreshCtbQueueBar();
                yield return PlayPendingBattleEvents();

                RefreshHudForPhase(null);
                if (!acted || _battle.Phase != BattlePhase.Combat) break;

                float spdMul = Mathf.Max(1f, Profile.S.SpeedMode);
                yield return new WaitForSeconds(0.10f / spdMul);
            }

            _playingCombatLoop = false;
            if (_potionBar != null) Destroy(_potionBar.gameObject);
            yield return new WaitForSeconds(0.25f);
            OnBattleFinished();
        }

        IEnumerator PlayPendingBattleEvents()
        {
            var evs = new List<SrpgEvent>(_battle.Events);
            _battle.Events.Clear();
            float spdMul = Mathf.Max(1f, Profile.S.SpeedMode);

            for (int i = 0; i < evs.Count; i++)
            {
                var ev = evs[i];
                switch (ev.Type)
                {
                    case SrpgEventType.MoveStep:
                        if (_puppets.TryGetValue(ev.ActorUid, out var mover))
                        {
                            SrpgAudio.Play("sfx_step", 0.45f);
                            mover.GridPos = ev.To;
                            yield return mover.HopTo(CellToPos(ev.To), 0.10f / spdMul);
                            SortPuppetsByDepth();
                        }
                        break;

                    case SrpgEventType.BasicAttack:
                    case SrpgEventType.SkillCast:
                    case SrpgEventType.AssistAttack:
                        if (_puppets.TryGetValue(ev.ActorUid, out var atkPup))
                        {
                            Vector2 dstPos = CellToPos(ev.To);
                            if (ev.Type == SrpgEventType.SkillCast)
                            {
                                SrpgVfx.SpawnFloatNumber(_fxLayer, CellToPos(ev.From) + new Vector2(0f, 36f), "「" + ev.Label + "」", Theme.Primary, 24);
                                var casterUnit = _battle.FindUnit(ev.ActorUid);
                                SrpgAudio.Play(casterUnit != null && !string.IsNullOrEmpty(casterUnit.SkillSfx) ? casterUnit.SkillSfx : "sfx_hit_melee");
                            }
                            else
                            {
                                SrpgAudio.Play(ev.Type == SrpgEventType.AssistAttack ? "sfx_hit_arrow" : "sfx_hit_melee", 0.65f);
                                if (ev.Type == SrpgEventType.AssistAttack)
                                    SrpgVfx.SpawnFloatNumber(_fxLayer, CellToPos(ev.From) + new Vector2(0f, 28f), "同袍协战!", Theme.Gem, 20);
                            }

                            yield return atkPup.LungeAttack(dstPos, spdMul, () =>
                            {
                                if (ev.AreaCells != null && ev.AreaCells.Count > 1)
                                {
                                    foreach (var ac in ev.AreaCells)
                                        if (ac.Dist(ev.To) <= 2)
                                            SrpgVfx.SpawnHitImpact(_fxLayer, CellToPos(ac), ev.Element, false);
                                }
                                else
                                {
                                    SrpgVfx.SpawnHitImpact(_fxLayer, dstPos, ev.Element, ev.Type == SrpgEventType.SkillCast);
                                }
                            });
                        }
                        break;

                    case SrpgEventType.UltCast:
                    {
                        var cu = _battle.FindUnit(ev.ActorUid);
                        if (cu != null)
                            SrpgVfx.ShowUltimateBanner(_fxLayer, cu.Art, cu.Name, ev.Label, Theme.ClassAccent(cu.Class));
                        SrpgVfx.SpawnHitImpact(_fxLayer, CellToPos(ev.To), ev.Element, true);
                        yield return new WaitForSeconds(0.45f / spdMul);
                        break;
                    }

                    case SrpgEventType.ShieldCover:
                        SrpgAudio.Play("sfx_skill_shield_wall", 0.7f);
                        SrpgVfx.SpawnFloatNumber(_fxLayer, CellToPos(ev.From) + new Vector2(0f, 24f), "护卫挡刀!", Theme.ShieldCyan, 22);
                        break;

                    case SrpgEventType.DamageHit:
                        if (_puppets.TryGetValue(ev.TargetUid, out var vicPup))
                        {
                            vicPup.TriggerHitFlash();
                            var tu = _battle.FindUnit(ev.TargetUid);
                            if (tu != null) vicPup.SyncBars(ev.HpAfter, tu.MaxHp, ev.ShieldAfter, tu.Energy, _battle.FocusEnemyUid == tu.Uid);
                        }
                        string prefix = ev.IsCrit ? "暴击 -" : "-";
                        Color dCol = ev.IsCrit ? Theme.Primary : Theme.HpRed;
                        SrpgVfx.SpawnFloatNumber(_fxLayer, CellToPos(ev.To), prefix + ev.Value, dCol, ev.IsCrit ? 30 : 25);
                        if (!string.IsNullOrEmpty(ev.Note))
                            SrpgVfx.SpawnFloatNumber(_fxLayer, CellToPos(ev.To) + new Vector2(0f, 28f), ev.Note, Theme.Paper, 18);
                        break;

                    case SrpgEventType.Heal:
                        if (_puppets.TryGetValue(ev.TargetUid, out var healPup))
                        {
                            var hu = _battle.FindUnit(ev.TargetUid);
                            if (hu != null) healPup.SyncBars(ev.HpAfter, hu.MaxHp, hu.Shield, hu.Energy, false);
                        }
                        else
                        {
                            RebuildAllPuppets();
                        }
                        SrpgAudio.Play("sfx_heal", 0.55f);
                        SrpgVfx.SpawnFloatNumber(_fxLayer, CellToPos(ev.To), "+" + ev.Value, Theme.HpGreen, 24);
                        break;

                    case SrpgEventType.PushSlide:
                        if (_puppets.TryGetValue(ev.TargetUid, out var pushed))
                        {
                            pushed.GridPos = ev.To;
                            yield return pushed.SlideTo(CellToPos(ev.To), 0.09f / spdMul);
                        }
                        break;

                    case SrpgEventType.WallCollision:
                        SrpgAudio.Play("sfx_skill_bash", 0.85f);
                        SrpgVfx.SpawnFloatNumber(_fxLayer, CellToPos(ev.To) + new Vector2(0f, 34f), "撞墙崩裂!", Theme.Primary, 24);
                        StartCoroutine(ShakeBoard(10f, 0.16f));
                        break;

                    case SrpgEventType.TerrainChange:
                    case SrpgEventType.GateOpened:
                        SrpgAudio.Play(ev.Type == SrpgEventType.GateOpened ? "sfx_gate" : "sfx_ignite", 0.75f);
                        RefreshBoardStaticLayers();
                        if (!string.IsNullOrEmpty(ev.Label))
                            SrpgVfx.SpawnFloatNumber(_fxLayer, CellToPos(ev.To) + new Vector2(0f, 24f), ev.Label, Theme.Primary, 20);
                        break;

                    case SrpgEventType.EncoreTurn:
                        SrpgAudio.Play("sfx_skill_encore", 0.8f);
                        SrpgVfx.SpawnFloatNumber(_fxLayer, CellToPos(ev.To) + new Vector2(0f, 34f), "再舞·立即再动!", Theme.SoulLight, 23);
                        break;

                    case SrpgEventType.BannerRescue:
                        SrpgVfx.SpawnFloatNumber(_fxLayer, CellToPos(ev.To) + new Vector2(0f, 36f), ev.Label, Theme.Primary, 24);
                        SyncAllPuppetBars();
                        break;

                    case SrpgEventType.UnitDeath:
                        SrpgAudio.Play("sfx_death", 0.65f);
                        if (_puppets.TryGetValue(ev.TargetUid, out var deadPup))
                        {
                            SrpgVfx.SpawnDust(_fxLayer, CellToPos(ev.To));
                            Destroy(deadPup.gameObject);
                            _puppets.Remove(ev.TargetUid);
                        }
                        break;
                }
            }
            SyncAllPuppetBars();
        }

        IEnumerator ShakeBoard(float amp, float dur)
        {
            if (_boardRect == null) yield break;
            Vector2 basePos = new Vector2(0f, 42f);
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                _boardRect.anchoredPosition = basePos + UnityEngine.Random.insideUnitCircle * amp * (1f - t / dur);
                yield return null;
            }
            _boardRect.anchoredPosition = basePos;
        }

        // ==================== 战后结算、纹章三选一、营地商店与圣泉奇遇 ====================

        void OnBattleFinished()
        {
            var s = Profile.S;
            var rng = new Wujin.Sim.Rng(Environment.TickCount);

            if (_mode != BattleMode.Campaign)
            {
                if (_battle.Phase == BattlePhase.Victory)
                {
                    if (_mode == BattleMode.Endless)
                    {
                        if (_endlessWave > s.EndlessBestWave) s.EndlessBestWave = _endlessWave;
                        s.Gold += 45 + _endlessWave * 15;
                        s.Soul += 6 + _endlessWave * 2;
                        if (_endlessWave % 3 == 0) s.EquipBoxes++;
                        Profile.Save();
                        _endlessWave++;
                        // 每波恢复 30% 血量并直接刷下一波
                        foreach (var u in _battle.Units)
                            if (u.Alive && u.Faction == Faction.Player)
                                u.Hp = Mathf.Min(u.MaxHp, u.Hp + Mathf.RoundToInt(u.MaxHp * 0.30f));
                        _battle.SpawnEndlessWave(_endlessWave);
                        RebuildAllPuppets();
                        RefreshHudForPhase($"无尽纹章试炼 · 第 {_endlessWave} 波");
                        StartCoroutine(CombatLoopRoutine());
                        return;
                    }

                    SrpgAudio.Play("sfx_victory");
                    s.Gem += _mode == BattleMode.BossRush ? 120 : 80;
                    s.Soul += 35;
                    s.EquipBoxes += 2;
                    Profile.Save();
                    ShowSimpleResultModal("试炼大捷！", $"赢得星钻 +{(_mode == BattleMode.BossRush ? 120 : 80)}  魂晶 +35  战备宝箱 +2", ExitToHub);
                }
                else
                {
                    SrpgAudio.Play("sfx_defeat");
                    string msg = _mode == BattleMode.Endless
                        ? $"本次坚守至第 {_endlessWave} 波（最高纪录：第 {s.EndlessBestWave} 波）"
                        : "试炼惜败，强化英雄与军团战备后再来挑战！";
                    ShowSimpleResultModal("试炼结束", msg, ExitToHub);
                }
                return;
            }

            // 主线章节节点结算
            if (_battle.Phase != BattlePhase.Victory)
            {
                SrpgAudio.Play("sfx_defeat");
                ShowDefeatModal();
                return;
            }

            SrpgAudio.Play("sfx_victory");
            var clearSum = SrpgMeta.SettleBattleNode(s, _battle, rng);
            Profile.Save();

            if (clearSum.ChapterFinished)
                ShowChapterClearModal(clearSum);
            else
                LoadCurrentRunNode();
        }

        void ShowLootChoiceModal()
        {
            var s = Profile.S;
            var choices = s.Run.PendingLootChoices;
            UiKit.OpenModalMask("选择战棋纹章强化", new Vector2(704f, 820f), out var body);

            UiKit.Label(body, "每枚纹章在本章全程生效，凑齐 2 / 4 枚同流派激活棋盘共鸣！", 20, Theme.TextMuted, new Vector2(0f, 318f), new Vector2(640f, 34f));

            for (int i = 0; i < choices.Count; i++)
            {
                var m = SrpgCatalog.FindMod(choices[i]);
                int curSyn = 0;
                foreach (var id in s.Run.ModIds)
                    if (SrpgCatalog.FindMod(id).Synergy == m.Synergy) curSyn++;

                float y = 175f - i * 176f;
                var card = UiKit.InkCard(body, new Vector2(636f, 158f), new Vector2(0f, y), Theme.PaperWarm, "Mod_" + i);
                var rTag = UiKit.RawBox(card, new Vector2(88f, 32f), new Vector2(-258f, 52f), Theme.RarityColor(m.Rarity), ArtCache.Rounded, "R");
                UiKit.Label(rTag.transform, Theme.RarityLabel(m.Rarity), 16, Theme.Paper, Vector2.zero, new Vector2(84f, 28f));

                UiKit.Icon(card, m.Icon, new Vector2(82f, 82f), new Vector2(-248f, -12f));
                UiKit.Label(card, $"{m.Name}  <color=#2563EB>【{SrpgCatalog.SynergyName(m.Synergy)} {curSyn + 1}/4】</color>", 23, Theme.Ink, new Vector2(36f, 36f), new Vector2(450f, 34f), TextAnchor.MiddleLeft, true);
                UiKit.Label(card, m.Desc, 19, Theme.TextDark, new Vector2(36f, -18f), new Vector2(450f, 68f), TextAnchor.MiddleLeft, false);

                int capIdx = i;
                UiKit.TapArea(card, () =>
                {
                    SrpgAudio.Play("sfx_emblem_inscribe");
                    SrpgMeta.ChooseRunLoot(s, capIdx);
                    Profile.Save();
                    UiKit.Clear(UiKit.ModalRoot);
                    LoadCurrentRunNode();
                });
            }

            UiKit.StickerBtn(body, "免费重随词条", new Vector2(260f, 62f), new Vector2(-165f, -310f), Theme.Secondary, () =>
            {
                Profile.WatchRewardedAd("loot_reroll", () =>
                {
                    SrpgMeta.RollRunLootChoices(s, new Wujin.Sim.Rng(Environment.TickCount), boostRarity: true);
                    Profile.Save();
                    ShowLootChoiceModal();
                });
            }, 22);

            UiKit.StickerBtn(body, "激励全收三枚!", new Vector2(310f, 62f), new Vector2(145f, -310f), Theme.Primary, () =>
            {
                Profile.WatchRewardedAd("loot_take_all", () =>
                {
                    SrpgAudio.Play("sfx_emblem_awaken");
                    SrpgMeta.TakeAllRunLoot(s);
                    Profile.Save();
                    UiKit.Clear(UiKit.ModalRoot);
                    UiKit.Toast("已将三枚战棋纹章全部铭刻入阵！");
                    LoadCurrentRunNode();
                });
            }, 23);
        }

        void BuildCampShopScreen(ChapterDef ch)
        {
            SrpgAudio.PlayBgm("shop");
            UiKit.CoverBg(_root, "camp_bg", Theme.MeadowBg);
            var s = Profile.S;

            var panel = UiKit.InkCard(_root, new Vector2(696f, 840f), new Vector2(0f, -60f), Theme.Panel, "ShopPanel");
            UiKit.Label(panel, $"{ch.Name} · 行商营地", 30, Theme.Primary, new Vector2(0f, 372f), new Vector2(520f, 44f), TextAnchor.MiddleCenter, true, true);
            UiKit.Label(panel, $"当前营地金币：{s.Run.RunGold}", 24, Theme.Paper, new Vector2(0f, 324f), new Vector2(420f, 34f), TextAnchor.MiddleCenter, true);

            var paper = UiKit.InkCard(panel, new Vector2(656f, 560f), new Vector2(0f, 12f), Theme.Paper, "Offers");
            for (int i = 0; i < s.Run.ShopOffers.Count; i++)
            {
                var of = s.Run.ShopOffers[i];
                float ox = (i % 2 == 0) ? -156f : 156f;
                float oy = (i < 2) ? 132f : -122f;
                var card = UiKit.InkCard(paper, new Vector2(292f, 232f), new Vector2(ox, oy), Theme.PaperWarm, "Of_" + i);

                string itemName = of.Kind == 0 ? (SrpgCatalog.Terrain((TerrainId)of.ItemId).Name + "券") : SrpgCatalog.Potion((PotionId)of.ItemId).Name;
                string itemIcon = of.Kind == 0 ? SrpgCatalog.Terrain((TerrainId)of.ItemId).Art : SrpgCatalog.Potion((PotionId)of.ItemId).Icon;
                string itemDesc = of.Kind == 0 ? SrpgCatalog.Terrain((TerrainId)of.ItemId).Desc : SrpgCatalog.Potion((PotionId)of.ItemId).Desc;

                UiKit.Icon(card, itemIcon, new Vector2(76f, 76f), new Vector2(0f, 56f));
                UiKit.Label(card, itemName, 22, Theme.Ink, new Vector2(0f, -2f), new Vector2(268f, 30f), TextAnchor.MiddleCenter, true);
                UiKit.Label(card, itemDesc, 15, Theme.TextMuted, new Vector2(0f, -42f), new Vector2(264f, 48f), TextAnchor.MiddleCenter, false);

                int cap = i;
                UiKit.StickerBtn(card, of.Sold ? "已购入" : $"{of.Price} 金币", new Vector2(180f, 44f), new Vector2(0f, -88f), of.Sold ? Theme.Secondary : Theme.Primary, () =>
                {
                    if (SrpgMeta.BuyCampOffer(s, cap))
                    {
                        SrpgAudio.Play("sfx_buy");
                        Profile.Save();
                        LoadCurrentRunNode();
                    }
                    else if (!of.Sold) UiKit.Toast("营地金币不足");
                }, 19);
            }

            UiKit.StickerBtn(panel, "整装出发 → 下一节点", new Vector2(440f, 68f), new Vector2(0f, -342f), Theme.Primary, () =>
            {
                SrpgMeta.FinishNonBattleNode(s, new Wujin.Sim.Rng(Environment.TickCount));
                Profile.Save();
                LoadCurrentRunNode();
            }, 26);
        }

        void BuildSpringEventScreen(ChapterDef ch)
        {
            UiKit.CoverBg(_root, ch.BattleBg, Theme.Hex(ch.GroundHex));
            var s = Profile.S;
            UiKit.OpenModalMask("奇遇 · 纹章圣泉", new Vector2(660f, 540f), out var body);
            UiKit.Icon(body, "ter_blood", new Vector2(118f, 118f), new Vector2(0f, 110f));
            UiKit.Label(body, "全军沐浴远古圣泉！\n全体英雄生命 100% 恢复、奥义能量 +40，\n并额外获赐一次高阶战棋纹章三选一！", 23, Theme.TextDark, new Vector2(0f, -12f), new Vector2(560f, 120f));
            UiKit.StickerBtn(body, "饮泉受赐", new Vector2(320f, 66f), new Vector2(0f, -155f), Theme.Primary, () =>
            {
                SrpgAudio.Play("sfx_heal");
                SrpgMeta.FinishNonBattleNode(s, new Wujin.Sim.Rng(Environment.TickCount));
                Profile.Save();
                UiKit.Clear(UiKit.ModalRoot);
                LoadCurrentRunNode();
            }, 26);
        }

        void ShowChapterClearModal(SrpgMeta.ChapterClearSummary sum)
        {
            UiKit.OpenModalMask("章节战役大捷！", new Vector2(670f, 660f), out var body);
            string stars = new string('★', sum.StarsEarned) + new string('☆', 3 - sum.StarsEarned);
            UiKit.Label(body, stars, 54, Theme.Primary, new Vector2(0f, 195f), new Vector2(420f, 68f), TextAnchor.MiddleCenter, true, true);

            string detail = $"金币 +{sum.GoldGain}    魂晶 +{sum.SoulGain}    星钻 +{sum.GemGain}\n战备宝箱 +{sum.BoxesGain}    战术秘典 +{sum.TomeGain}";
            if (sum.UnlockedHero.HasValue)
                detail += $"\n\n<color=#D97706>★ 新英雄入队：{SrpgCatalog.Hero(sum.UnlockedHero.Value).Name}！</color>";
            if (sum.StarsEarned >= 3)
                detail += "\n<color=#16A34A>已达成三星评价，解锁本章一键扫荡！</color>";

            UiKit.Label(body, detail, 23, Theme.TextDark, new Vector2(0f, 35f), new Vector2(580f, 200f));
            UiKit.StickerBtn(body, "凯旋返回王城", new Vector2(340f, 68f), new Vector2(0f, -195f), Theme.Primary, () =>
            {
                UiKit.Clear(UiKit.ModalRoot);
                ExitToHub();
            }, 26);
        }

        void ShowDefeatModal()
        {
            UiKit.OpenModalMask("战线失守", new Vector2(660f, 560f), out var body);
            UiKit.Label(body, "针对敌军兵种调整布阵站位与高地/森林地形，\n或强化英雄星级与军团战备即可轻松破敌！", 22, Theme.TextDark, new Vector2(0f, 88f), new Vector2(560f, 110f));

            UiKit.StickerBtn(body, "重新调整布阵", new Vector2(260f, 64f), new Vector2(-150f, -45f), Theme.Secondary, () =>
            {
                UiKit.Clear(UiKit.ModalRoot);
                LoadCurrentRunNode();
            }, 23);

            UiKit.StickerBtn(body, "满血满能重战!", new Vector2(280f, 64f), new Vector2(145f, -45f), Theme.AdTeal, () =>
            {
                Profile.WatchRewardedAd("revive_retry", () =>
                {
                    var s = Profile.S;
                    for (int i = 0; i < SrpgCatalog.HeroCount; i++)
                    {
                        s.Run.HeroHpRatio[i] = 1f;
                        s.Run.HeroEnergy[i] = 100;
                    }
                    Profile.Save();
                    UiKit.Clear(UiKit.ModalRoot);
                    LoadCurrentRunNode();
                });
            }, 23);

            UiKit.StickerBtn(body, "返回王城养成", new Vector2(300f, 58f), new Vector2(0f, -155f), Theme.Primary, () =>
            {
                UiKit.Clear(UiKit.ModalRoot);
                ExitToHub();
            }, 23);
        }

        void ShowSimpleResultModal(string title, string desc, Action onOk)
        {
            UiKit.OpenModalMask(title, new Vector2(640f, 460f), out var body);
            UiKit.Label(body, desc, 24, Theme.TextDark, new Vector2(0f, 40f), new Vector2(540f, 140f));
            UiKit.StickerBtn(body, "确定", new Vector2(260f, 64f), new Vector2(0f, -125f), Theme.Primary, () =>
            {
                UiKit.Clear(UiKit.ModalRoot);
                onOk?.Invoke();
            }, 26);
        }

        void ExitToHub()
        {
            StopAllCoroutines();
            UiKit.Clear(UiKit.ModalRoot);
            if (_root != null) Destroy(_root.gameObject);
            _onExitToHub?.Invoke();
            Destroy(gameObject);
        }
    }
}
