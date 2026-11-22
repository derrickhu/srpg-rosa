using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Wujin.Sim;

namespace Wujin
{
    /// <summary>
    /// 《无尽纹章》正俯视 6×8 / 7×9 战棋战场视图（商业级 UI 焕新版）：
    /// 涵盖【战前布阵 + 铺设地形券 + 克制/威胁预览】、【CTB 行动条交锋 + 集火/奥义/药剂三大微操】、
    /// 以及对齐参考图4/6/8的【商队补给站】、【双翼皇冠胜利结算】与【碎冠号角战败提升引导】。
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
        string _lastStageBossArt = "boss_bloodfang";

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
            CacheBossArt();
            SrpgAudio.PlayBgm("deploy");
            BuildChessboardScene(ch.BattleBg, Theme.Hex(ch.GroundHex), $"{ch.Name.Substring(0, Mathf.Min(3, ch.Name.Length))} · {node.Name}");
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
                title = "无尽试炼 · 第1波";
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
                title = "草原围猎 · 狼王";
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
                title = "双首领讨伐连战";
                bg = "battle_ch5";
                bp = new StageBlueprint
                {
                    Name = title, Width = 7, Height = 9, DeployRows = 3, GoldReward = 80,
                    Terrains = new[] { new TerrainTile(TerrainId.High, 1, 2), new TerrainTile(TerrainId.High, 5, 2), new TerrainTile(TerrainId.Blood, 3, 4) },
                    Enemies = new[] { new EnemySpawn(EnemyId.BossDrakelord, 3, 7), new EnemySpawn(EnemyId.BossBloodfang, 1, 6), new EnemySpawn(EnemyId.Wyrm, 5, 6) }
                };
            }

            _battle = new SrpgBattle(Environment.TickCount, bp, lo, scale) { AutoUlt = s.AutoUlt == 1 };
            CacheBossArt();
            SrpgAudio.PlayBgm("deploy");
            BuildChessboardScene(bg, Theme.MeadowBg, title);
        }

        void CacheBossArt()
        {
            _lastStageBossArt = "boss_bloodfang";
            if (_battle == null) return;
            foreach (var u in _battle.Units)
            {
                if (u.Faction == Faction.Enemy)
                {
                    _lastStageBossArt = u.Art;
                    if (u.IsBoss || u.IsElite) break;
                }
            }
        }

        // ==================== 正俯视棋盘与阶段 HUD ====================

        void BuildChapterBackdrop(ChapterDef ch)
        {
            UiKit.CoverBg(_root, ch.BattleBg, Theme.Hex(ch.GroundHex));
        }

        void BuildChessboardScene(string bgArt, Color groundFallback, string headerTitle)
        {
            UiKit.CoverBg(_root, bgArt, groundFallback);

            float topPad = UiKit.SafeTopPad();
            float botPad = UiKit.SafeBottomPad();

            _boardRect = UiKit.MakeRect(_root, "Chessboard");
            float maxBoardW = 684f;
            float maxBoardH = 744f;
            _cellSize = Mathf.Floor(Mathf.Min(maxBoardW / _battle.Width, maxBoardH / _battle.Height));
            float bw = _cellSize * _battle.Width;
            float bh = _cellSize * _battle.Height;
            _boardRect.sizeDelta = new Vector2(bw, bh);
            _boardRect.anchoredPosition = new Vector2(0f, 54f);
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
            _topHud.sizeDelta = new Vector2(0f, 156f);
            _topHud.anchoredPosition = new Vector2(0f, -topPad);

            _bottomHud = UiKit.MakeRect(_root, "BottomHud");
            _bottomHud.anchorMin = new Vector2(0f, 0f);
            _bottomHud.anchorMax = new Vector2(1f, 0f);
            _bottomHud.pivot = new Vector2(0.5f, 0f);
            _bottomHud.sizeDelta = new Vector2(0f, 296f + botPad);
            _bottomHud.anchoredPosition = Vector2.zero;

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

                    bool isDeploy = _battle.Phase == BattlePhase.Deploy && _battle.IsDeployCell(cell);
                    Color cellCol = isDeploy ? Theme.DeployFill : ((x + y) % 2 == 0 ? new Color(1f, 1f, 1f, 0.09f) : new Color(0f, 0f, 0f, 0.06f));
                    var tile = UiKit.RawBox(_gridLayer, new Vector2(_cellSize - 3f, _cellSize - 3f), pos, cellCol, ArtCache.Rounded, $"C_{x}_{y}");
                    if (isDeploy)
                        UiKit.RawBox(tile.transform, new Vector2(_cellSize - 7f, _cellSize - 7f), Vector2.zero, Theme.DeployBorder.WithA(0.28f), ArtCache.Rounded, "b");

                    var captured = cell;
                    UiKit.TapArea(tile.rectTransform, () => OnCellClicked(captured), "");

                    if (threatSet != null && threatSet.Contains(cell))
                        UiKit.RawBox(_overlayLayer, new Vector2(_cellSize - 6f, _cellSize - 6f), pos, Theme.ThreatFill, ArtCache.Rounded, "Threat");

                    var tid = _battle.GetTerrain(cell);
                    if (tid != TerrainId.Plain)
                    {
                        var spec = SrpgCatalog.Terrain(tid);
                        if (!string.IsNullOrEmpty(spec.Art))
                            UiKit.Icon(_terrainLayer, spec.Art, new Vector2(_cellSize * 0.94f, _cellSize * 0.94f), pos);
                        if (!string.IsNullOrEmpty(spec.Badge))
                        {
                            var badge = UiKit.SlicedBox(_terrainLayer, "ui_9s_dark_pill", new Vector2(72f, 24f), pos + new Vector2(0f, -_cellSize * 0.34f), Color.white, "Badge");
                            Color bCol = (tid == TerrainId.High || tid == TerrainId.Forest || tid == TerrainId.Blood || tid == TerrainId.Lever) ? Theme.Gold : Theme.WarnOnDark;
                            UiKit.Label(badge.transform, spec.Badge, 13, bCol, Vector2.zero, new Vector2(68f, 20f), TextAnchor.MiddleCenter, true, true);
                        }
                    }
                }
            }

            if (_battle.Phase == BattlePhase.Deploy)
            {
                UiKit.Clear(_fxLayer);
                var links = _battle.GetCounterPreviewLinks();
                foreach (var lk in links)
                {
                    Vector2 p = CellToPos(lk.Ally.Pos) + new Vector2(_cellSize * 0.24f, -_cellSize * 0.34f);
                    var tag = UiKit.SlicedBox(_fxLayer, lk.Advantage ? "ui_9s_btn_green" : "ui_9s_btn_red", new Vector2(58f, 26f), p, Color.white, "Cnt");
                    UiKit.Label(tag.transform, lk.Advantage ? "克制↑" : "被克↓", 13, Color.white, Vector2.zero, new Vector2(54f, 22f), TextAnchor.MiddleCenter, true, true);
                }
            }
        }

        void RebuildAllPuppets()
        {
            UiKit.Clear(_unitLayer);
            _puppets.Clear();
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

        // ==================== 顶部与底部精致战术台 HUD ====================

        string _cachedTitle = "";

        void RefreshHudForPhase(string titleOverride)
        {
            if (!string.IsNullOrEmpty(titleOverride)) _cachedTitle = titleOverride;
            UiKit.Clear(_topHud);
            UiKit.Clear(_bottomHud);

            // _topHud 高度 156，子物体默认中心锚点位于 -78px 处
            UiKit.BackCircleBtn(_topHud, new Vector2(-324f, 32f), ExitToHub, 64f);
            UiKit.WingedPlaque(_topHud, _cachedTitle, new Vector2(-38f, 34f), new Vector2(396f, 76f), 23);

            string roundStr = _battle.Phase == BattlePhase.Deploy
                ? $"战前布阵 ({_battle.DeployedPlayerCount()}/{_battle.Loadout.MaxDeploy}人)"
                : (_mode == BattleMode.Endless ? $"第 {_endlessWave} 波 · 回合 {_battle.Round}" : $"第 {_battle.Round}/{SrpgBalance.Current.MaxBattleRounds} 回合");
            var subPill = UiKit.SlicedBox(_topHud, "ui_9s_dark_pill", new Vector2(280f, 32f), new Vector2(-38f, -20f), Color.white, "PhasePill");
            UiKit.Label(subPill.transform, roundStr, 16, Theme.Gold, Vector2.zero, new Vector2(266f, 28f), TextAnchor.MiddleCenter, true, true);

            int spd = Profile.S.SpeedMode;
            UiKit.GlossyBtn(_topHud, $"x{spd}", new Vector2(72f, 52f), new Vector2(204f, 32f), BtnSkin.Blue, () =>
            {
                Profile.S.SpeedMode = Profile.S.SpeedMode >= 3 ? 1 : Profile.S.SpeedMode + 1;
                Profile.Save();
                RefreshHudForPhase(null);
            }, 22);

            bool autoU = Profile.S.AutoUlt == 1;
            UiKit.GlossyBtn(_topHud, autoU ? "自动奥义" : "手动奥义", new Vector2(114f, 52f), new Vector2(304f, 32f), autoU ? BtnSkin.Green : BtnSkin.Gray, () =>
            {
                Profile.S.AutoUlt = Profile.S.AutoUlt == 1 ? 0 : 1;
                _battle.AutoUlt = Profile.S.AutoUlt == 1;
                Profile.Save();
                RefreshHudForPhase(null);
            }, 17);

            float botPad = UiKit.SafeBottomPad();
            if (_battle.Phase == BattlePhase.Deploy)
                BuildDeployBottomHud(botPad);
            else
                BuildCombatBottomHud(botPad);
        }

        void BuildDeployBottomHud(float botPad)
        {
            var tray = UiKit.SlicedBox(_bottomHud, "ui_9s_tray_stone", new Vector2(750f, 296f + botPad), Vector2.zero, Color.white, "DeployTray").rectTransform;
            float baseY = botPad * 0.5f;

            // 1. 地形改造券工具带
            var ticketBar = UiKit.SlicedBox(tray, "ui_9s_dark_pill", new Vector2(722f, 56f), new Vector2(0f, baseY + 108f), Color.white, "TicketBar").rectTransform;
            UiKit.Label(ticketBar, "地形券:", 17, Theme.Gold, new Vector2(-310f, 0f), new Vector2(80f, 40f), TextAnchor.MiddleLeft, true, true);

            TerrainId[] showTers = { TerrainId.High, TerrainId.Forest, TerrainId.Wall, TerrainId.Blood };
            for (int i = 0; i < showTers.Length; i++)
            {
                var tk = showTers[i];
                int cnt = _battle.TicketsLeft[(int)tk];
                bool sel = _selectedTicketKind == tk;
                BtnSkin sk = sel ? BtnSkin.Yellow : (cnt > 0 ? BtnSkin.Blue : BtnSkin.Gray);
                UiKit.GlossyBtn(ticketBar, $"{SrpgCatalog.Terrain(tk).Name}×{cnt}", new Vector2(114f, 44f), new Vector2(-194f + i * 120f, 0f), sk, () =>
                {
                    if (cnt <= 0) { UiKit.Toast("可在行商营地购买或点右侧免费领高地券"); return; }
                    _selectedTicketKind = _selectedTicketKind == tk ? (TerrainId?)null : tk;
                    RefreshHudForPhase(null);
                }, 16);
            }

            UiKit.GlossyBtn(ticketBar, "+高地券", new Vector2(112f, 44f), new Vector2(292f, 0f), BtnSkin.Green, () =>
            {
                Profile.WatchRewardedAd("deploy_ticket", () =>
                {
                    _battle.GrantBonusTicket(TerrainId.High, 1);
                    _selectedTicketKind = TerrainId.High;
                    UiKit.Toast("获得高地券×1！点击棋盘平地即可铺设");
                    RefreshHudForPhase(null);
                });
            }, 16);

            // 2. 羊皮纸出战英雄手牌栏（6阶品质框）
            var bench = UiKit.ParchmentCard(tray, new Vector2(722f, 124f), new Vector2(0f, baseY + 8f), "HeroBench");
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

                var capH = hid;
                int rar = sel ? 5 : Theme.HeroRarityTier(hdef.Rarity);
                UiKit.RaritySlot(
                    bench,
                    rar,
                    hdef.Art,
                    new Vector2(sel ? 102f : 94f, sel ? 102f : 94f),
                    new Vector2(startX + i * 112f, 2f),
                    $"{hdef.Name}★{Profile.S.HeroStar[(int)hid]}",
                    deployed ? "已上" : null,
                    () =>
                    {
                        _selectedTicketKind = null;
                        _selectedDeployHero = capH;
                        RefreshHudForPhase(null);
                    });
            }

            // 3. 推荐布阵 & 开始战斗大按钮
            UiKit.GlossyBtn(tray, "推荐布阵", new Vector2(226f, 70f), new Vector2(-232f, baseY - 96f), BtnSkin.Blue, () =>
            {
                _battle.AutoDeployOptimal();
                RefreshBoardStaticLayers();
                RebuildAllPuppets();
                RefreshHudForPhase(null);
            }, 24);

            UiKit.GlossyBtn(tray, "开始战斗 ▶", new Vector2(448f, 72f), new Vector2(120f, baseY - 96f), BtnSkin.Yellow, BeginCombatClicked, 28);
        }

        void BuildCombatBottomHud(float botPad)
        {
            // 右侧悬浮战术秘药栏
            if (_potionBar != null) Destroy(_potionBar.gameObject);
            _potionBar = UiKit.SlicedBox(_root, "ui_9s_dark_pill", new Vector2(102f, 304f), new Vector2(316f, 108f), Color.white, "PotionBelt").rectTransform;
            UiKit.Label(_potionBar, "秘药", 17, Theme.Gold, new Vector2(0f, 130f), new Vector2(88f, 24f), TextAnchor.MiddleCenter, true, true);
            for (int i = 0; i < 4; i++)
            {
                var pid = (PotionId)i;
                var pdef = SrpgCatalog.Potion(pid);
                int cnt = _battle.PotionsLeft[i];
                UiKit.GlossyBtn(_potionBar, $"{pdef.Name.Substring(0, 2)}×{cnt}", new Vector2(86f, 54f), new Vector2(0f, 76f - i * 64f), cnt > 0 ? BtnSkin.Mint : BtnSkin.Gray, () =>
                {
                    if (_battle.TryUsePotion(pid))
                    {
                        SrpgAudio.Play("sfx_potion");
                        Profile.Save();
                        SyncAllPuppetBars();
                        UiKit.Toast($"已施放【{pdef.Name}】！");
                        RefreshCombatDynamicHud();
                    }
                    else UiKit.Toast("该战术秘药已耗尽，可在行商营地补充");
                }, 15);
            }

            var tray = UiKit.SlicedBox(_bottomHud, "ui_9s_tray_stone", new Vector2(750f, 238f + botPad), new Vector2(0f, -29f), Color.white, "CombatTray").rectTransform;
            float baseY = botPad * 0.5f;

            // 英雄觉醒奥义品质头像栏
            var ultCard = UiKit.ParchmentCard(tray, new Vector2(722f, 132f), new Vector2(0f, baseY + 42f), "UltStrip");
            UiKit.Label(ultCard, "点敌军挂【集火】 · 满100%点英雄放【觉醒奥义】", 15, Theme.TextMuted, new Vector2(0f, 48f), new Vector2(660f, 22f), TextAnchor.MiddleCenter, true, false);

            var players = _battle.Units.FindAll(u => u.IsHero);
            float sx = -(players.Count - 1) * 56f;
            for (int i = 0; i < players.Count; i++)
            {
                var u = players[i];
                bool ready = u.Alive && u.Energy >= 100;
                int rar = !u.Alive ? 1 : ready ? 5 : 3;
                string sub = !u.Alive ? "阵亡" : ready ? "释放!" : $"{u.Energy}%";
                var uid = u.Uid;
                UiKit.RaritySlot(
                    ultCard,
                    rar,
                    u.Art,
                    new Vector2(ready ? 94f : 86f, ready ? 90f : 84f),
                    new Vector2(sx + i * 112f, -10f),
                    sub,
                    null,
                    () => CastHeroUltFromUi(uid),
                    grayOut: !u.Alive,
                    redDot: ready);
            }

            // 底部 CTB 速度行动序条
            _ctbBar = UiKit.SlicedBox(tray, "ui_9s_dark_pill", new Vector2(722f, 66f), new Vector2(0f, baseY - 68f), Color.white, "CtbQueue").rectTransform;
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
            UiKit.Label(_ctbBar, "行动序", 17, Theme.Gold, new Vector2(-306f, 0f), new Vector2(76f, 48f), TextAnchor.MiddleCenter, true, true);
            var queue = _battle.GetTurnQueue(8);
            for (int i = 0; i < queue.Count; i++)
            {
                var u = _battle.FindUnit(queue[i]);
                if (u == null) continue;
                int rar = i == 0 ? 5 : (u.Faction == Faction.Player ? 3 : 6);
                float sz = i == 0 ? 58f : 48f;
                UiKit.RaritySlot(_ctbBar, rar, u.Art, new Vector2(sz, sz), new Vector2(-226f + i * 74f, 0f));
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

        // ==================== 自动战棋事件演出主循环 ====================

        void BeginCombatClicked()
        {
            if (_potionBar != null) Destroy(_potionBar.gameObject);
            if (!_battle.StartCombat()) return;
            UiKit.Clear(_fxLayer);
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
                                SrpgVfx.SpawnFloatNumber(_fxLayer, CellToPos(ev.From) + new Vector2(0f, 36f), "「" + ev.Label + "」", Theme.Gold, 24);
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
                        Color dCol = ev.IsCrit ? Theme.Gold : Theme.HpRed;
                        SrpgVfx.SpawnFloatNumber(_fxLayer, CellToPos(ev.To), prefix + ev.Value, dCol, ev.IsCrit ? 30 : 25);
                        if (!string.IsNullOrEmpty(ev.Note))
                            SrpgVfx.SpawnFloatNumber(_fxLayer, CellToPos(ev.To) + new Vector2(0f, 28f), ev.Note, Color.white, 18);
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
                        SrpgVfx.SpawnFloatNumber(_fxLayer, CellToPos(ev.To) + new Vector2(0f, 34f), "撞墙崩裂!", Theme.Gold, 24);
                        StartCoroutine(ShakeBoard(10f, 0.16f));
                        break;

                    case SrpgEventType.TerrainChange:
                    case SrpgEventType.GateOpened:
                        SrpgAudio.Play(ev.Type == SrpgEventType.GateOpened ? "sfx_gate" : "sfx_ignite", 0.75f);
                        RefreshBoardStaticLayers();
                        if (!string.IsNullOrEmpty(ev.Label))
                            SrpgVfx.SpawnFloatNumber(_fxLayer, CellToPos(ev.To) + new Vector2(0f, 24f), ev.Label, Theme.Gold, 20);
                        break;

                    case SrpgEventType.EncoreTurn:
                        SrpgAudio.Play("sfx_skill_encore", 0.8f);
                        SrpgVfx.SpawnFloatNumber(_fxLayer, CellToPos(ev.To) + new Vector2(0f, 34f), "再舞·立即再动!", Theme.SoulLight, 23);
                        break;

                    case SrpgEventType.BannerRescue:
                        SrpgVfx.SpawnFloatNumber(_fxLayer, CellToPos(ev.To) + new Vector2(0f, 36f), ev.Label, Theme.Gold, 24);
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
            Vector2 basePos = new Vector2(0f, 54f);
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                _boardRect.anchoredPosition = basePos + UnityEngine.Random.insideUnitCircle * amp * (1f - t / dur);
                yield return null;
            }
            _boardRect.anchoredPosition = basePos;
        }

        // ==================== 战后结算、纹章三选一、商队补给与圣泉（对标参考图4 / 图6 / 图8） ====================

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
                        foreach (var u in _battle.Units)
                            if (u.Alive && u.Faction == Faction.Player)
                                u.Hp = Mathf.Min(u.MaxHp, u.Hp + Mathf.RoundToInt(u.MaxHp * 0.30f));
                        _battle.SpawnEndlessWave(_endlessWave);
                        CacheBossArt();
                        RebuildAllPuppets();
                        RefreshHudForPhase($"无尽试炼 · 第{_endlessWave}波");
                        StartCoroutine(CombatLoopRoutine());
                        return;
                    }

                    SrpgAudio.Play("sfx_victory");
                    int gemWin = _mode == BattleMode.BossRush ? 120 : 80;
                    s.Gem += gemWin;
                    s.Soul += 35;
                    s.EquipBoxes += 2;
                    Profile.Save();
                    ShowGrandVictoryOverlay(3, new List<(int Rar, string Ic, string Txt)>
                    {
                        (3, "ic_gem", $"+{gemWin}"),
                        (4, "ic_soul", "+35"),
                        (5, "ui_crest_chest", "+2")
                    }, null);
                }
                else
                {
                    SrpgAudio.Play("sfx_defeat");
                    ShowDefeatModal();
                }
                return;
            }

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
            UiKit.OpenStandardModal(
                "纹章圣坛 · 三选一铭刻",
                new Vector2(696f, 890f),
                "ui_stage_sanctuary",
                148f,
                out var stage,
                out var body);

            UiKit.Icon(stage, "ui_crest_wings", new Vector2(156f, 118f), Vector2.zero);
            UiKit.SectionBanner(body, "同流派凑齐 2 / 4 枚激活强力棋盘共鸣", new Vector2(636f, 38f), new Vector2(0f, 286f), false, 18);

            for (int i = 0; i < choices.Count; i++)
            {
                var m = SrpgCatalog.FindMod(choices[i]);
                int curSyn = 0;
                foreach (var id in s.Run.ModIds)
                    if (SrpgCatalog.FindMod(id).Synergy == m.Synergy) curSyn++;

                float y = 166f - i * 168f;
                var card = UiKit.TaskCard(body, new Vector2(638f, 154f), new Vector2(0f, y), "Mod_" + i);
                UiKit.RaritySlot(card, Theme.HeroRarityTier(m.Rarity), m.Icon, new Vector2(96f, 96f), new Vector2(-248f, 4f), Theme.RarityLabel(m.Rarity));
                UiKit.Label(card, $"{m.Name}   <color=#2563EB>【{SrpgCatalog.SynergyName(m.Synergy)} {curSyn + 1}/4】</color>", 22, Theme.TextDark, new Vector2(44f, 36f), new Vector2(448f, 32f), TextAnchor.MiddleLeft, true, false);
                UiKit.Label(card, m.Desc, 18, Theme.TextBrown, new Vector2(44f, -18f), new Vector2(448f, 64f), TextAnchor.MiddleLeft, false, false);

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

            UiKit.GlossyBtn(body, "重随词条", new Vector2(266f, 70f), new Vector2(-168f, -264f), BtnSkin.Blue, () =>
            {
                Profile.WatchRewardedAd("loot_reroll", () =>
                {
                    SrpgMeta.RollRunLootChoices(s, new Wujin.Sim.Rng(Environment.TickCount), boostRarity: true);
                    Profile.Save();
                    ShowLootChoiceModal();
                });
            }, 23);

            UiKit.GlossyBtn(body, "全收三枚纹章!", new Vector2(316f, 70f), new Vector2(142f, -264f), BtnSkin.Yellow, () =>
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
            }, 24, null, true);
        }

        /// <summary>对标参考图4「日常商店」：顶部晴空商队横幅 + 钢蓝分隔栏 + 上白下棕特惠商品竖卡 + 底部蓝栏与红圆返回键。</summary>
        void BuildCampShopScreen(ChapterDef ch)
        {
            SrpgAudio.PlayBgm("shop");
            var s = Profile.S;
            float topPad = UiKit.SafeTopPad();
            float botPad = UiKit.SafeBottomPad();

            var bg = UiKit.RawBox(_root, Vector2.zero, Vector2.zero, Theme.Hex("D6DCE8"), ArtCache.White, "ShopBg");
            UiKit.Stretch(bg.rectTransform);

            // 1. 顶部晴空商队插画横幅
            var topBanner = UiKit.CoverFrame(_root, "ui_stage_shop_banner", new Vector2(750f, 300f + topPad), new Vector2(0f, 0f), Theme.Hex("7EC8F8"), false, "CampTopBanner");
            topBanner.anchorMin = new Vector2(0.5f, 1f);
            topBanner.anchorMax = new Vector2(0.5f, 1f);
            topBanner.pivot = new Vector2(0.5f, 1f);
            topBanner.anchoredPosition = Vector2.zero;

            UiKit.Label(topBanner, "行商补给站", 44, Color.white, new Vector2(-176f, 46f), new Vector2(340f, 58f), TextAnchor.MiddleLeft, true, true);
            UiKit.Label(topBanner, $"{ch.Name} · 战前特惠", 22, Theme.Gold, new Vector2(-176f, -8f), new Vector2(340f, 34f), TextAnchor.MiddleLeft, true, true);
            UiKit.CurrencyPill(topBanner, "ic_gold", $"营地金币 {s.Run.RunGold}", new Vector2(-212f, -66f), 236f);

            var div = UiKit.SlicedBox(_root, "ui_9s_metal_bar", new Vector2(750f, 32f), Vector2.zero, Color.white, "Div").rectTransform;
            div.anchorMin = new Vector2(0.5f, 1f);
            div.anchorMax = new Vector2(0.5f, 1f);
            div.anchoredPosition = new Vector2(0f, -300f - topPad);

            // 2. 中部 2×2 上奶油下棕金商品竖卡
            var mid = UiKit.MakeRect(_root, "OffersGrid");
            UiKit.Stretch(mid, 0f, 128f + botPad, 0f, 326f + topPad);

            for (int i = 0; i < s.Run.ShopOffers.Count; i++)
            {
                var of = s.Run.ShopOffers[i];
                float ox = (i % 2 == 0) ? -174f : 174f;
                float oy = (i < 2) ? 168f : -148f;

                var card = UiKit.SlicedBox(mid, "ui_9s_merch_card", new Vector2(316f, 286f), new Vector2(ox, oy), Color.white, "Offer_" + i).rectTransform;
                string itemName = of.Kind == 0 ? (SrpgCatalog.Terrain((TerrainId)of.ItemId).Name + "改造券") : SrpgCatalog.Potion((PotionId)of.ItemId).Name;
                string itemIcon = of.Kind == 0 ? SrpgCatalog.Terrain((TerrainId)of.ItemId).Art : SrpgCatalog.Potion((PotionId)of.ItemId).Icon;
                string itemDesc = of.Kind == 0 ? SrpgCatalog.Terrain((TerrainId)of.ItemId).Desc : SrpgCatalog.Potion((PotionId)of.ItemId).Desc;

                UiKit.RaritySlot(card, of.Kind == 0 ? 3 : 4, itemIcon, new Vector2(106f, 106f), new Vector2(0f, 68f), "×1");
                UiKit.Label(card, itemName, 23, Theme.TextDark, new Vector2(0f, -6f), new Vector2(288f, 32f), TextAnchor.MiddleCenter, true, false);
                UiKit.Label(card, itemDesc, 15, Theme.TextMuted, new Vector2(0f, -44f), new Vector2(284f, 44f), TextAnchor.MiddleCenter, false, false);

                if (!of.Sold && i == 0)
                {
                    var disc = UiKit.Icon(card, "ui_discount_tag", new Vector2(62f, 62f), new Vector2(124f, 110f));
                    UiKit.Label(disc.transform, "特惠", 16, Color.white, Vector2.zero, new Vector2(54f, 32f), TextAnchor.MiddleCenter, true, true);
                }

                UiKit.Icon(card, "ic_gold", new Vector2(36f, 36f), new Vector2(-64f, -102f));
                UiKit.Label(card, of.Sold ? "已售罄" : of.Price.ToString(), 26, of.Sold ? Theme.TextMuted : Theme.Hex("D93829"), new Vector2(18f, -102f), new Vector2(160f, 36f), TextAnchor.MiddleCenter, true, !of.Sold);

                int cap = i;
                UiKit.TapArea(card, () =>
                {
                    if (SrpgMeta.BuyCampOffer(s, cap))
                    {
                        SrpgAudio.Play("sfx_buy");
                        Profile.Save();
                        LoadCurrentRunNode();
                    }
                    else if (!of.Sold) UiKit.Toast("营地金币不足");
                });
            }

            // 3. 底部深海蓝底栏 + 左下角橙红圆返回键 + 中右金色整装出发键
            var footer = UiKit.RawBox(_root, Vector2.zero, Vector2.zero, Theme.FooterBlue, ArtCache.White, "ShopFooter").rectTransform;
            footer.anchorMin = new Vector2(0f, 0f);
            footer.anchorMax = new Vector2(1f, 0f);
            footer.pivot = new Vector2(0.5f, 0f);
            footer.sizeDelta = new Vector2(0f, 118f + botPad);
            footer.anchoredPosition = Vector2.zero;
            UiKit.RawBox(footer, new Vector2(750f, 4f), new Vector2(0f, (118f + botPad) * 0.5f - 2f), Theme.Ink, ArtCache.White, "Line");

            UiKit.BackCircleBtn(footer, new Vector2(-310f, 2f), ExitToHub, 76f);
            UiKit.GlossyBtn(footer, "整装出发 → 下一节点", new Vector2(460f, 78f), new Vector2(48f, 2f), BtnSkin.Yellow, () =>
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
            UiKit.OpenStandardModal(
                "奇遇 · 远古纹章圣泉",
                new Vector2(660f, 640f),
                "ui_stage_radial",
                196f,
                out var stage,
                out var body);

            UiKit.Icon(stage, "ter_blood", new Vector2(138f, 138f), Vector2.zero).gameObject.AddComponent<CampBobFx>();
            UiKit.SectionBanner(body, "全军沐浴远古圣泉 · 状态全满", new Vector2(588f, 40f), new Vector2(0f, 128f), false, 19);
            UiKit.Label(body, "全体出战英雄生命值 100% 恢复、奥义能量 +40，\n并额外获赐一次高阶战棋纹章三选一铭刻！", 21, Theme.TextDark, new Vector2(0f, 22f), new Vector2(560f, 96f), TextAnchor.MiddleCenter, true, false);

            UiKit.GlossyBtn(body, "饮泉受赐", new Vector2(340f, 76f), new Vector2(0f, -118f), BtnSkin.Yellow, () =>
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
            var loots = new List<(int Rar, string Ic, string Txt)>
            {
                (3, "ic_gold", $"+{sum.GoldGain}"),
                (4, "ic_soul", $"+{sum.SoulGain}"),
                (4, "ic_gem", $"+{sum.GemGain}"),
                (5, "ui_crest_chest", $"+{sum.BoxesGain}")
            };
            if (sum.UnlockedHero.HasValue)
            {
                var uh = SrpgCatalog.Hero(sum.UnlockedHero.Value);
                loots.Add((5, uh.Art, uh.Name));
            }
            string note = sum.StarsEarned >= 3 ? "★ 达成三星评价，本章【一键扫荡】已开启！" : "达成 0 阵亡并在限定回合内获胜可拿满 3★";
            ShowGrandVictoryOverlay(sum.StarsEarned, loots, note);
        }

        /// <summary>完全对标参考图8「胜利」：金色双翼皇冠绯红丝带 + 统帅VS首领对决框 + 品质战利品格 + 黄/青双大按钮。</summary>
        void ShowGrandVictoryOverlay(int starsEarned, List<(int Rar, string Ic, string Txt)> loots, string extraNote)
        {
            UiKit.Clear(UiKit.ModalRoot);
            var mask = UiKit.RawBox(UiKit.ModalRoot, Vector2.zero, Vector2.zero, new Color(0.04f, 0.06f, 0.09f, 0.86f), ArtCache.White, "VictoryOverlay").rectTransform;
            UiKit.Stretch(mask);

            // 1. 金翼皇冠绯红丝带横幅 + 巨型描边「胜 利」
            var rib = UiKit.Icon(mask, "ui_victory_header", new Vector2(586f, 266f), new Vector2(0f, 344f));
            UiKit.Label(rib.transform, "胜 利", 58, Color.white, new Vector2(0f, -38f), new Vector2(360f, 78f), TextAnchor.MiddleCenter, true, true);

            // 2. 三星评价徽章（金星点亮）
            for (int i = 0; i < 3; i++)
            {
                bool lit = i < starsEarned;
                UiKit.Icon(mask, lit ? "chapter_star_on" : "chapter_star_off", new Vector2(54f, 54f), new Vector2(-68f + i * 68f, 186f), lit ? Theme.Gold : new Color(0.55f, 0.60f, 0.68f, 0.75f));
            }

            // 3. 统帅 VS 章节首领交锋头像对决（还原参考图8 中部对决区）
            var s = Profile.S;
            string myArt = s.Squad.Count > 0 ? SrpgCatalog.Hero((HeroId)s.Squad[0]).Art : "hero_ray";
            var leftAv = UiKit.Icon(mask, "ui_avatar_frame", new Vector2(124f, 124f), new Vector2(-168f, 68f));
            UiKit.Icon(leftAv.transform, myArt, new Vector2(92f, 92f), new Vector2(0f, 2f));
            UiKit.Label(mask, "纹章军团", 20, Color.white, new Vector2(-168f, -14f), new Vector2(160f, 28f), TextAnchor.MiddleCenter, true, true);

            UiKit.Label(mask, "战", 42, Theme.PowerGold, new Vector2(0f, 68f), new Vector2(90f, 56f), TextAnchor.MiddleCenter, true, true);

            UiKit.RaritySlot(mask, 6, _lastStageBossArt, new Vector2(124f, 124f), new Vector2(168f, 68f), "击溃!");
            UiKit.Label(mask, "敌方主将", 20, Theme.HpRed, new Vector2(168f, -14f), new Vector2(160f, 28f), TextAnchor.MiddleCenter, true, true);

            // 4. 金色分割线 + 奖励标题 + 品质战利品方格
            UiKit.RawBox(mask, new Vector2(580f, 2f), new Vector2(0f, -66f), Theme.Gold.WithA(0.55f), ArtCache.White, "GoldLine");
            UiKit.Label(mask, "奖励", 28, Theme.Gold, new Vector2(0f, -104f), new Vector2(200f, 38f), TextAnchor.MiddleCenter, true, true);

            float lx0 = -(loots.Count - 1) * 64f;
            for (int i = 0; i < loots.Count; i++)
            {
                var lt = loots[i];
                UiKit.RaritySlot(mask, lt.Rar, lt.Ic, new Vector2(112f, 112f), new Vector2(lx0 + i * 128f, -198f), lt.Txt);
            }

            if (!string.IsNullOrEmpty(extraNote))
                UiKit.Label(mask, extraNote, 19, Theme.HpGreen, new Vector2(0f, -284f), new Vector2(620f, 32f), TextAnchor.MiddleCenter, true, true);

            // 5. 参考图8 标志性左黄「分享/再战」+ 右薄荷青「确定」双大按钮
            UiKit.GlossyBtn(mask, "炫耀战绩", new Vector2(248f, 78f), new Vector2(-142f, -372f), BtnSkin.Yellow, () =>
            {
                Profile.ShareWithFriend("victory_share", () =>
                {
                    Profile.S.Gem += 20;
                    Profile.Save();
                    UiKit.Toast("分享战报成功！获赠星钻 +20");
                });
            }, 26);

            UiKit.GlossyBtn(mask, "确 定", new Vector2(248f, 78f), new Vector2(142f, -372f), BtnSkin.Mint, () =>
            {
                UiKit.Clear(UiKit.ModalRoot);
                ExitToHub();
            }, 26);
        }

        /// <summary>完全对标参考图6「挑战失败」：碎裂银冠号角蓝灰丝带 + 可通过以下方式提升战力 + 蓝石引导卡 + 空白关闭。</summary>
        void ShowDefeatModal()
        {
            UiKit.Clear(UiKit.ModalRoot);
            var mask = UiKit.RawBox(UiKit.ModalRoot, Vector2.zero, Vector2.zero, new Color(0.04f, 0.06f, 0.09f, 0.88f), ArtCache.White, "DefeatOverlay").rectTransform;
            UiKit.Stretch(mask);
            UiKit.TapArea(mask, () =>
            {
                UiKit.Clear(UiKit.ModalRoot);
                ExitToHub();
            }, "");

            // 1. 碎裂银冠双号角灰蓝横幅 + 粗描边「挑战失败」
            var rib = UiKit.Icon(mask, "ui_defeat_header", new Vector2(586f, 266f), new Vector2(0f, 352f));
            UiKit.Label(rib.transform, "挑战失败", 50, Color.white, new Vector2(0f, -40f), new Vector2(360f, 72f), TextAnchor.MiddleCenter, true, true);

            UiKit.Label(mask, "可通过以下方式提升战力", 22, Color.white, new Vector2(0f, 178f), new Vector2(460f, 34f), TextAnchor.MiddleCenter, true, true);

            // 2. 三张参考图6 同款蓝石镶边提升引导卡
            DefeatGuideCard(mask, new Vector2(0f, 88f), "ui_nav_forge", "开启秘匣并穿戴更高品质统帅战备", () =>
            {
                UiKit.Clear(UiKit.ModalRoot);
                if (GameApp.Instance != null) GameApp.Instance.EnterHubAtTab(3, 0);
                else ExitToHub();
            });

            DefeatGuideCard(mask, new Vector2(0f, -34f), "ui_nav_heroes", "提升战棋英雄等级与升星突破机制", () =>
            {
                UiKit.Clear(UiKit.ModalRoot);
                if (GameApp.Instance != null) GameApp.Instance.EnterHubAtTab(1, 0);
                else ExitToHub();
            });

            if (_mode == BattleMode.Campaign && Profile.S.Run != null && Profile.S.Run.Active)
            {
                DefeatGuideCard(mask, new Vector2(0f, -156f), "ter_blood", "全军满血满奥义能量立即重战本关!", () =>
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
                });
            }

            // 3. 重新布阵与返回王城按钮 + 点击空白关闭提示
            if (_mode == BattleMode.Campaign && Profile.S.Run != null && Profile.S.Run.Active)
            {
                UiKit.GlossyBtn(mask, "重新调整布阵", new Vector2(266f, 74f), new Vector2(-148f, -288f), BtnSkin.Blue, () =>
                {
                    UiKit.Clear(UiKit.ModalRoot);
                    LoadCurrentRunNode();
                }, 23);

                UiKit.GlossyBtn(mask, "返回王城营地", new Vector2(266f, 74f), new Vector2(148f, -288f), BtnSkin.Yellow, () =>
                {
                    UiKit.Clear(UiKit.ModalRoot);
                    ExitToHub();
                }, 23);
            }

            UiKit.Label(mask, "点击空白区域关闭", 20, Color.white.WithA(0.85f), new Vector2(0f, -384f), new Vector2(360f, 32f), TextAnchor.MiddleCenter, true, true);
        }

        static void DefeatGuideCard(Transform parent, Vector2 pos, string iconKey, string text, Action onClick)
        {
            var box = UiKit.SlicedBox(parent, "ui_9s_guide_blue", new Vector2(596f, 106f), pos, Color.white, "Guide_" + iconKey).rectTransform;
            UiKit.RaritySlot(box, 5, iconKey, new Vector2(82f, 82f), new Vector2(-232f, 2f));
            UiKit.Label(box, text, 22, Color.white, new Vector2(36f, 2f), new Vector2(420f, 64f), TextAnchor.MiddleLeft, true, true);
            UiKit.TapArea(box, onClick);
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
