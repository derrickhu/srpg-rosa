using System;
using System.Collections.Generic;

namespace Wujin.Sim
{
    /// <summary>局外养成与单局构筑折算后的军团战斗载荷，由 SrpgMeta.BuildArmyLoadout 统一生成。</summary>
    public sealed class ArmyLoadout
    {
        public int MaxDeploy = 3;
        public HeroId[] Bench = { HeroId.Ray, HeroId.Hill, HeroId.Gron };
        public int[] HeroLv = new int[SrpgCatalog.HeroCount];
        public int[] HeroStar = new int[SrpgCatalog.HeroCount];

        // 军团全局战备/圣印/战旗/科技加成
        public float GlobalAtkPct;
        public float GlobalHpPct;
        public float GlobalDefPct;
        public int BonusSpd;
        public float BonusCrit;
        public float BonusCritDmg;
        public float CounterBonusAdd;
        public float HighGroundAdd;
        public float ForestMitigateAdd;
        public float ChargePerCellAdd;
        public float FlankDmgAdd;
        public float SkillDmgAdd;
        public float UltDmgAdd;
        public float BossDmgAdd;
        public float DamageReduceAdd;
        public float KillHealPct;
        public int InitEnergyAdd;
        public bool HasBannerRescue;

        // 单局章节节点继承状态
        public Dictionary<HeroId, float> CarryHpRatio = new Dictionary<HeroId, float>();
        public Dictionary<HeroId, int> CarryEnergy = new Dictionary<HeroId, int>();
        public List<string> RunModIds = new List<string>();
        public int[] TerrainTickets = new int[13];
        public int[] Potions = new int[4];
    }

    public sealed class ActiveStatus
    {
        public StatusKind Kind;
        public int Rounds;
        public float Value;
    }

    public sealed class BoardUnit
    {
        public string Uid;
        public Faction Faction;
        public bool IsHero;
        public HeroId HeroId;
        public EnemyId EnemyId;
        public string Name;
        public string Art;
        public UnitClass Class;
        public bool IsFlying;
        public bool IsElite;
        public bool IsBoss;
        public int Star = 1;
        public int Level = 1;

        public Cell Pos;
        public int MaxHp;
        public int Hp;
        public int Shield;
        public int Atk;
        public int Def;
        public int Spd;
        public int Mov;
        public int Rng;
        public float Crit;
        public float PhysResist;
        public float MagResist;

        public string SkillName;
        public string SkillSfx;
        public int SkillMaxCd;
        public int SkillCd;
        public SkillShape SkillShape;
        public float SkillCoef;
        public ElementKind Element;
        public int SkillKnock;
        public StatusKind? SkillStatus;
        public float Lifesteal;

        public string UltName;
        public SkillShape UltShape;
        public float UltCoef;
        public int UltKnock;
        public StatusKind? UltStatus;

        public float Gauge;
        public int Energy;
        public int TurnsTaken;
        public bool ReviveUsed;
        public bool MirSaveUsed;
        public List<ActiveStatus> Statuses = new List<ActiveStatus>();

        public bool Alive => Hp > 0;
    }

    /// <summary>《无尽纹章》正统 6×8 / 7×9 网格战棋核心引擎（战前布阵 + 地形互动 + CTB 速度条自动交锋 + 战中三大微操）。</summary>
    public sealed class SrpgBattle
    {
        public readonly int Width;
        public readonly int Height;
        public readonly int DeployRows;
        public readonly Rng Rng;
        public readonly ArmyLoadout Loadout;
        public readonly StageBlueprint Blueprint;

        public BattlePhase Phase { get; private set; } = BattlePhase.Deploy;
        public bool AutoUlt = false;
        public string FocusEnemyUid { get; private set; }
        public int Round { get; private set; } = 1;
        public int TotalActions { get; private set; }
        public int PlayerDeaths { get; private set; }
        public int EnemyKills { get; private set; }
        public bool BannerRescueUsed { get; private set; }

        readonly TerrainId[,] _terrain;
        readonly int[,] _burnTimer;
        readonly int[] _synergyCounts = new int[5];

        public readonly List<BoardUnit> Units = new List<BoardUnit>();
        public readonly List<SrpgEvent> Events = new List<SrpgEvent>();
        public readonly int[] TicketsLeft = new int[13];
        public readonly int[] PotionsLeft = new int[4];

        int _uidSeq = 1;

        public SrpgBattle(int seed, StageBlueprint stage, ArmyLoadout loadout, float enemyStatScale = 1f)
        {
            Rng = new Rng(seed);
            Blueprint = stage;
            Loadout = loadout ?? new ArmyLoadout();
            Width = Math.Max(5, stage.Width);
            Height = Math.Max(7, stage.Height);
            DeployRows = Math.Max(2, Math.Min(4, stage.DeployRows));

            _terrain = new TerrainId[Width, Height];
            _burnTimer = new int[Width, Height];
            if (stage.Terrains != null)
            {
                foreach (var t in stage.Terrains)
                    if (InBounds(new Cell(t.X, t.Y)))
                    {
                        _terrain[t.X, t.Y] = t.Kind;
                        if (t.Kind == TerrainId.Burning) _burnTimer[t.X, t.Y] = 2;
                    }
            }

            if (Loadout.TerrainTickets != null)
                for (int i = 0; i < Math.Min(TicketsLeft.Length, Loadout.TerrainTickets.Length); i++)
                    TicketsLeft[i] = Loadout.TerrainTickets[i];
            if (Loadout.Potions != null)
                for (int i = 0; i < Math.Min(PotionsLeft.Length, Loadout.Potions.Length); i++)
                    PotionsLeft[i] = Loadout.Potions[i];

            CountSynergies();
            SpawnEnemies(stage.Enemies, enemyStatScale);
            AutoDeployOptimal();
        }

        void CountSynergies()
        {
            Array.Clear(_synergyCounts, 0, _synergyCounts.Length);
            if (Loadout.RunModIds == null) return;
            foreach (var id in Loadout.RunModIds)
            {
                var m = SrpgCatalog.FindMod(id);
                if (m != null) _synergyCounts[(int)m.Synergy]++;
            }
        }

        public int SynergyCount(SynergyKind k) => _synergyCounts[(int)k];

        public bool InBounds(Cell c) => c.X >= 0 && c.X < Width && c.Y >= 0 && c.Y < Height;
        public TerrainId GetTerrain(Cell c) => InBounds(c) ? _terrain[c.X, c.Y] : TerrainId.Plain;
        public bool IsDeployCell(Cell c) => InBounds(c) && c.Y < DeployRows && CanStandOn(c, false);

        public bool CanStandOn(Cell c, bool isFlying)
        {
            if (!InBounds(c)) return false;
            var spec = SrpgCatalog.Terrain(_terrain[c.X, c.Y]);
            return isFlying ? spec.FlyerPassable : spec.Passable;
        }

        public BoardUnit UnitAt(Cell c)
        {
            for (int i = 0; i < Units.Count; i++)
                if (Units[i].Alive && Units[i].Pos == c) return Units[i];
            return null;
        }

        public BoardUnit FindUnit(string uid)
        {
            if (string.IsNullOrEmpty(uid)) return null;
            for (int i = 0; i < Units.Count; i++)
                if (Units[i].Uid == uid) return Units[i];
            return null;
        }

        public int DeployedPlayerCount()
        {
            int n = 0;
            for (int i = 0; i < Units.Count; i++)
                if (Units[i].Alive && Units[i].Faction == Faction.Player) n++;
            return n;
        }

        // ==================== 阶段一：战前策略布阵与地形券 ====================

        public bool PlaceOrMoveHero(HeroId hero, Cell dst)
        {
            if (Phase != BattlePhase.Deploy || !IsDeployCell(dst)) return false;
            BoardUnit existing = null;
            for (int i = 0; i < Units.Count; i++)
                if (Units[i].Alive && Units[i].Faction == Faction.Player && Units[i].HeroId == hero)
                    existing = Units[i];

            var occupant = UnitAt(dst);
            if (occupant != null && occupant.Faction != Faction.Player) return false;

            if (existing != null)
            {
                if (occupant != null && occupant != existing)
                {
                    occupant.Pos = existing.Pos;
                    existing.Pos = dst;
                    return true;
                }
                existing.Pos = dst;
                return true;
            }

            if (occupant != null)
            {
                Units.Remove(occupant);
            }
            else if (DeployedPlayerCount() >= Loadout.MaxDeploy)
            {
                return false;
            }

            Units.Add(CreateHeroUnit(hero, dst));
            return true;
        }

        public bool RemoveDeployedHero(Cell c)
        {
            if (Phase != BattlePhase.Deploy) return false;
            var u = UnitAt(c);
            if (u == null || u.Faction != Faction.Player) return false;
            if (DeployedPlayerCount() <= 1) return false; // 至少保留 1 名出战英雄
            Units.Remove(u);
            return true;
        }

        public bool PlaceTerrainTicket(TerrainId kind, Cell dst)
        {
            if (Phase != BattlePhase.Deploy) return false;
            int idx = (int)kind;
            if (idx <= 0 || idx >= TicketsLeft.Length || TicketsLeft[idx] <= 0) return false;
            if (!InBounds(dst) || dst.Y >= Height - 1) return false;
            if (_terrain[dst.X, dst.Y] != TerrainId.Plain) return false;
            if (!SrpgCatalog.Terrain(kind).Passable && UnitAt(dst) != null) return false;

            TicketsLeft[idx]--;
            if (Loadout.TerrainTickets != null && idx < Loadout.TerrainTickets.Length && Loadout.TerrainTickets[idx] > 0)
                Loadout.TerrainTickets[idx]--;

            var prev = _terrain[dst.X, dst.Y];
            _terrain[dst.X, dst.Y] = kind;
            Events.Add(new SrpgEvent { Type = SrpgEventType.TerrainChange, To = dst, TerrainFrom = prev, TerrainTo = kind, Label = SrpgCatalog.Terrain(kind).Name });
            return true;
        }

        public void GrantBonusTicket(TerrainId kind, int amount = 1)
        {
            int idx = (int)kind;
            if (idx > 0 && idx < TicketsLeft.Length) TicketsLeft[idx] += amount;
        }

        /// <summary>智能推荐布阵：前排顶盾卫/剑士，高地/后排摆弓手/法师/辅助，侧翼摆骑兵/飞骑。</summary>
        public void AutoDeployOptimal()
        {
            if (Phase != BattlePhase.Deploy) return;
            Units.RemoveAll(u => u.Faction == Faction.Player);
            if (Loadout.Bench == null || Loadout.Bench.Length == 0) return;

            int cap = Math.Min(Loadout.MaxDeploy, Loadout.Bench.Length);
            var list = new List<HeroId>(cap);
            for (int i = 0; i < cap; i++) list.Add(Loadout.Bench[i]);

            // 先部署前排近战，再部署后排远程与辅助
            list.Sort((a, b) => FrontPriority(SrpgCatalog.Hero(b).Class).CompareTo(FrontPriority(SrpgCatalog.Hero(a).Class)));

            foreach (var h in list)
            {
                var def = SrpgCatalog.Hero(h);
                bool front = def.Class == UnitClass.Shield || def.Class == UnitClass.Sword || def.Class == UnitClass.Cavalry;
                Cell best = new Cell(-1, -1);
                float bestScore = -999f;

                for (int y = 0; y < DeployRows; y++)
                {
                    for (int x = 0; x < Width; x++)
                    {
                        var c = new Cell(x, y);
                        if (!IsDeployCell(c) || UnitAt(c) != null) continue;
                        float s = 0f;
                        var ter = GetTerrain(c);
                        if (ter == TerrainId.High) s += def.BaseRng >= 2 ? 30f : 15f;
                        if (ter == TerrainId.Forest) s += front ? 22f : 10f;
                        if (front) s += y * 10f - Math.Abs(x - (Width - 1) * 0.5f) * (def.Class == UnitClass.Cavalry ? -4f : 3f);
                        else s += (DeployRows - 1 - y) * 10f;

                        // 克制对位加分
                        for (int i = 0; i < Units.Count; i++)
                        {
                            var foe = Units[i];
                            if (foe.Faction != Faction.Enemy || !foe.Alive) continue;
                            if (Math.Abs(foe.Pos.X - x) <= 1)
                            {
                                float cm = ClassCounterMul(def.Class, foe.Class);
                                if (cm > 1.05f) s += 14f;
                                else if (cm < 0.95f) s -= 10f;
                            }
                        }

                        if (s > bestScore) { bestScore = s; best = c; }
                    }
                }
                if (best.X >= 0) Units.Add(CreateHeroUnit(h, best));
            }
        }

        static int FrontPriority(UnitClass c)
        {
            switch (c)
            {
                case UnitClass.Shield: return 5;
                case UnitClass.Sword: return 4;
                case UnitClass.Cavalry: return 3;
                case UnitClass.Flyer: return 2;
                default: return 1;
            }
        }

        BoardUnit CreateHeroUnit(HeroId h, Cell pos)
        {
            var def = SrpgCatalog.Hero(h);
            var bal = SrpgBalance.Current;
            int idx = (int)h;
            int lv = Math.Max(1, Loadout.HeroLv != null && idx < Loadout.HeroLv.Length && Loadout.HeroLv[idx] > 0 ? Loadout.HeroLv[idx] : 1);
            int star = Math.Max(1, Math.Min(5, Loadout.HeroStar != null && idx < Loadout.HeroStar.Length && Loadout.HeroStar[idx] > 0 ? Loadout.HeroStar[idx] : 1));

            float starMul = bal.StarStatMul[star];
            float lvHpMul = 1f + bal.HeroLevelHpGrowth * (lv - 1);
            float lvAtkMul = 1f + bal.HeroLevelAtkGrowth * (lv - 1);
            float talentStat = lv >= 5 ? 1.12f : 1f;

            int maxHp = Math.Max(50, (int)Math.Round(def.BaseHp * lvHpMul * starMul * talentStat * (1f + Loadout.GlobalHpPct)));
            int atk = Math.Max(10, (int)Math.Round(def.BaseAtk * lvAtkMul * starMul * talentStat * (1f + Loadout.GlobalAtkPct)));
            int armor = Math.Max(2, (int)Math.Round(def.BaseDef * starMul * (1f + Loadout.GlobalDefPct)));
            int spd = def.BaseSpd + Loadout.BonusSpd + (lv >= 10 ? 2 : 0);
            int mov = def.BaseMov;
            float crit = Math.Min(0.85f, def.BaseCrit + Loadout.BonusCrit + (lv >= 15 ? 0.08f : 0f));

            // 折算单局纹章词条
            float skillCoef = def.SkillCoef * (star >= 2 ? 1.15f : 1f) * (1f + Loadout.SkillDmgAdd);
            int skillCd = def.SkillCd;
            int skillKnock = def.SkillKnock + (h == HeroId.Gron && star >= 3 ? 1 : 0);
            var skillShape = def.SkillShape;
            var skillStatus = def.SkillStatus;
            float lifesteal = 0f;

            if (Loadout.RunModIds != null)
            {
                foreach (var mid in Loadout.RunModIds)
                {
                    var m = SrpgCatalog.FindMod(mid);
                    if (m == null) continue;
                    if (m.ExclusiveHero.HasValue && m.ExclusiveHero.Value != h) continue;
                    skillCoef *= 1f + m.SkillDmgAdd;
                    crit = Math.Min(0.90f, crit + m.CritAdd);
                    skillKnock += m.ExtraKnock;
                    skillCd = Math.Max(1, skillCd - m.CdReduce);
                    lifesteal += m.Lifesteal;
                    if (m.ExtraStatus.HasValue && !skillStatus.HasValue) skillStatus = m.ExtraStatus;
                    if (m.ExpandShape && skillShape == SkillShape.Single) skillShape = SkillShape.Cross5;
                }
            }
            if (h == HeroId.Floe && star >= 3) skillCd = Math.Max(2, skillCd - 1);

            float hpRatio = Loadout.CarryHpRatio != null && Loadout.CarryHpRatio.TryGetValue(h, out float r) ? Math.Max(0.25f, Math.Min(1f, r)) : 1f;
            int initEnergy = Loadout.CarryEnergy != null && Loadout.CarryEnergy.TryGetValue(h, out int ce)
                ? ce
                : Math.Min(100, Loadout.InitEnergyAdd + (lv >= 10 && h == HeroId.Ray ? 20 : 0) + (h == HeroId.Rosa && star >= 4 ? 50 : 0));

            return new BoardUnit
            {
                Uid = "P" + (_uidSeq++),
                Faction = Faction.Player,
                IsHero = true,
                HeroId = h,
                Name = def.Name,
                Art = def.Art,
                Class = def.Class,
                IsFlying = def.Class == UnitClass.Flyer,
                Star = star,
                Level = lv,
                Pos = pos,
                MaxHp = maxHp,
                Hp = Math.Max(1, (int)Math.Round(maxHp * hpRatio)),
                Atk = atk,
                Def = armor,
                Spd = spd,
                Mov = mov,
                Rng = def.BaseRng,
                Crit = crit,
                SkillName = def.SkillName,
                SkillSfx = def.SkillSfx,
                SkillMaxCd = skillCd,
                SkillCd = (h == HeroId.Qingxian && star >= 5) ? 0 : 1,
                SkillShape = skillShape,
                SkillCoef = skillCoef,
                Element = def.Element,
                SkillKnock = skillKnock,
                SkillStatus = skillStatus,
                Lifesteal = lifesteal,
                UltName = def.UltName,
                UltShape = def.UltShape,
                UltCoef = def.UltCoef * (star >= 4 ? 1.22f : 1f) * (1f + Loadout.UltDmgAdd),
                UltKnock = def.UltKnock,
                UltStatus = def.UltStatus,
                Energy = Math.Min(100, initEnergy)
            };
        }

        public void SpawnEnemies(EnemySpawn[] spawns, float scale)
        {
            if (spawns == null) return;
            foreach (var sp in spawns)
            {
                var c = new Cell(sp.X, sp.Y);
                if (!InBounds(c)) continue;
                var def = SrpgCatalog.Enemy(sp.Enemy);
                int hp = Math.Max(30, (int)Math.Round(def.BaseHp * scale));
                int atk = Math.Max(8, (int)Math.Round(def.BaseAtk * Math.Pow(scale, 0.96)));
                int arm = Math.Max(2, (int)Math.Round(def.BaseDef * Math.Pow(scale, 0.85)));
                var u = new BoardUnit
                {
                    Uid = "E" + (_uidSeq++),
                    Faction = Faction.Enemy,
                    IsHero = false,
                    EnemyId = sp.Enemy,
                    Name = def.Name,
                    Art = def.Art,
                    Class = def.Class,
                    IsFlying = def.IsFlying,
                    IsElite = def.IsElite,
                    IsBoss = def.IsBoss,
                    Pos = c,
                    MaxHp = hp,
                    Hp = hp,
                    Atk = atk,
                    Def = arm,
                    Spd = def.BaseSpd,
                    Mov = def.BaseMov,
                    Rng = def.BaseRng,
                    Crit = def.IsBoss ? 0.12f : 0.05f,
                    PhysResist = Math.Min(0.45f, def.PhysResist),
                    MagResist = Math.Min(0.45f, def.MagResist),
                    SkillName = def.SkillName,
                    SkillSfx = def.IsBoss ? "sfx_skill_boss" : "sfx_skill_physical",
                    SkillMaxCd = Math.Max(2, def.SkillCd),
                    SkillCd = string.IsNullOrEmpty(def.SkillName) ? 999 : 1,
                    SkillShape = def.SkillShape,
                    SkillCoef = def.SkillCoef > 0 ? def.SkillCoef : 1.3f,
                    Element = def.Element,
                    SkillKnock = def.SkillKnock,
                    SkillStatus = def.SkillStatus
                };
                Units.Add(u);
            }
        }

        public List<(BoardUnit Ally, BoardUnit Foe, bool Advantage)> GetCounterPreviewLinks()
        {
            var res = new List<(BoardUnit, BoardUnit, bool)>();
            for (int i = 0; i < Units.Count; i++)
            {
                var a = Units[i];
                if (!a.Alive || a.Faction != Faction.Player) continue;
                for (int j = 0; j < Units.Count; j++)
                {
                    var b = Units[j];
                    if (!b.Alive || b.Faction != Faction.Enemy) continue;
                    if (Math.Abs(a.Pos.X - b.Pos.X) > 1) continue;
                    float cm = ClassCounterMul(a.Class, b.Class);
                    if (cm > 1.05f) res.Add((a, b, true));
                    else if (cm < 0.95f) res.Add((a, b, false));
                }
            }
            return res;
        }

        public List<Cell> GetEnemyThreatCells(string enemyUid)
        {
            var res = new List<Cell>();
            var e = FindUnit(enemyUid);
            if (e == null || !e.Alive) return res;
            var reach = GetReachableCells(e);
            var set = new HashSet<Cell>();
            foreach (var rc in reach.Keys)
            {
                set.Add(rc);
                for (int x = 0; x < Width; x++)
                    for (int y = 0; y < Height; y++)
                    {
                        var tc = new Cell(x, y);
                        int d = rc.Dist(tc);
                        if (d >= 1 && d <= e.Rng && HasLineOfSight(rc, tc, e.Rng))
                            set.Add(tc);
                    }
            }
            res.AddRange(set);
            return res;
        }

        // ==================== 阶段二：开战与 CTB 行动条推进 ====================

        public bool StartCombat()
        {
            if (Phase != BattlePhase.Deploy || DeployedPlayerCount() == 0) return false;
            Phase = BattlePhase.Combat;
            Round = 1;
            TotalActions = 0;

            int bastion = SynergyCount(SynergyKind.IronBastion);
            int starEncore = SynergyCount(SynergyKind.StarlightEncore);
            float synShieldPct = bastion >= 4 ? 0.35f : bastion >= 2 ? 0.18f : 0f;
            int synEnergy = starEncore >= 4 ? 45 : starEncore >= 2 ? 25 : 0;

            BoardUnit topCarry = null;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.Alive) continue;
                u.Gauge = u.Spd * 3.2f + Rng.Range(0f, 2f);
                if (u.Faction == Faction.Player)
                {
                    u.Energy = Math.Min(100, u.Energy + synEnergy);
                    float shPct = synShieldPct;
                    if (u.HeroId == HeroId.Gron && u.Level >= 15) shPct += 0.20f;
                    if (u.HeroId == HeroId.Kelan && u.Star >= 5) shPct += 0.15f;
                    if (shPct > 0f) u.Shield += (int)Math.Round(u.MaxHp * shPct);
                    if (topCarry == null || u.Atk > topCarry.Atk) topCarry = u;
                }
            }

            // 露娜 ★5 开局祝福最高攻主力先攻置顶
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.Alive && u.Faction == Faction.Player && u.HeroId == HeroId.Luna && u.Star >= 5 && topCarry != null)
                {
                    AddStatus(topCarry, StatusKind.AtkUp, 2, 0.30f);
                    topCarry.Gauge = 99f;
                }
            }
            return true;
        }

        /// <summary>预测接下来 count 个行动单位的 UID 序列（供底部 CTB 速度行动条展示）。</summary>
        public List<string> GetTurnQueue(int count = 8)
        {
            var res = new List<string>(count);
            var alive = new List<(string Uid, float G, int Spd)>();
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (u.Alive) alive.Add((u.Uid, u.Gauge, EffectiveSpd(u)));
            }
            if (alive.Count == 0) return res;

            for (int step = 0; step < count; step++)
            {
                int bestIdx = -1;
                float minTicks = float.MaxValue;
                for (int i = 0; i < alive.Count; i++)
                {
                    float spd = Math.Max(4, alive[i].Spd);
                    float ticks = Math.Max(0f, (100f - alive[i].G) / spd);
                    bool better = ticks < minTicks - 1e-4f
                        || (Math.Abs(ticks - minTicks) <= 1e-4f && bestIdx >= 0
                            && (alive[i].G > alive[bestIdx].G + 1e-3f
                                || (Math.Abs(alive[i].G - alive[bestIdx].G) <= 1e-3f && alive[i].Spd > alive[bestIdx].Spd)));
                    if (better)
                    {
                        minTicks = ticks;
                        bestIdx = i;
                    }
                }
                if (bestIdx < 0) break;
                for (int i = 0; i < alive.Count; i++)
                {
                    var item = alive[i];
                    float ng = item.G + minTicks * Math.Max(4, item.Spd);
                    if (i == bestIdx) ng -= 100f;
                    alive[i] = (item.Uid, ng, item.Spd);
                }
                res.Add(alive[bestIdx].Uid);
            }
            return res;
        }

        // ==================== 战中三大玩家轻操作 ====================

        public bool ToggleFocusTarget(string enemyUid)
        {
            if (Phase != BattlePhase.Combat) return false;
            var e = FindUnit(enemyUid);
            if (e == null || !e.Alive || e.Faction != Faction.Enemy)
            {
                FocusEnemyUid = null;
                return false;
            }
            FocusEnemyUid = FocusEnemyUid == enemyUid ? null : enemyUid;
            Events.Add(new SrpgEvent { Type = SrpgEventType.FocusChanged, TargetUid = FocusEnemyUid, To = e.Pos, Label = "集火锁定" });
            return true;
        }

        public bool CanCastUltimate(string allyUid)
        {
            if (Phase != BattlePhase.Combat) return false;
            var u = FindUnit(allyUid);
            return u != null && u.Alive && u.Faction == Faction.Player && u.Energy >= 100;
        }

        public bool TryCastUltimate(string allyUid)
        {
            if (!CanCastUltimate(allyUid)) return false;
            var u = FindUnit(allyUid);
            u.Energy = 0;
            CastUltimateInternal(u);
            CheckBattleEnd();
            return true;
        }

        public bool TryUsePotion(PotionId id)
        {
            if (Phase != BattlePhase.Combat) return false;
            int idx = (int)id;
            if (idx < 0 || idx >= PotionsLeft.Length || PotionsLeft[idx] <= 0) return false;

            PotionsLeft[idx]--;
            if (Loadout.Potions != null && idx < Loadout.Potions.Length && Loadout.Potions[idx] > 0)
                Loadout.Potions[idx]--;

            var pdef = SrpgCatalog.Potion(id);
            Events.Add(new SrpgEvent { Type = SrpgEventType.PotionUsed, Label = pdef.Name });

            switch (id)
            {
                case PotionId.HealFlask:
                    foreach (var u in Units)
                        if (u.Alive && u.Faction == Faction.Player)
                        {
                            CleanseDebuffs(u);
                            ApplyHeal(u, (int)Math.Round(u.MaxHp * 0.35f), "圣愈药剂");
                        }
                    break;
                case PotionId.WarHorn:
                    foreach (var u in Units)
                        if (u.Alive && u.Faction == Faction.Player)
                        {
                            AddStatus(u, StatusKind.AtkUp, 2, 0.28f);
                            AddStatus(u, StatusKind.SpdUp, 2, 3f);
                            Events.Add(new SrpgEvent { Type = SrpgEventType.StatusNote, TargetUid = u.Uid, To = u.Pos, Label = "狂战鼓舞" });
                        }
                    break;
                case PotionId.FrostBomb:
                    foreach (var u in Units)
                        if (u.Alive && u.Faction == Faction.Enemy)
                        {
                            AddStatus(u, StatusKind.SpdDown, 2, 3f);
                            AddStatus(u, StatusKind.ArmorBreak, 2, 0.25f);
                            Events.Add(new SrpgEvent { Type = SrpgEventType.StatusNote, TargetUid = u.Uid, To = u.Pos, Label = "霜缚破甲" });
                        }
                    break;
                case PotionId.AegisOrder:
                    foreach (var u in Units)
                        if (u.Alive && u.Faction == Faction.Player)
                        {
                            u.Shield += (int)Math.Round(u.MaxHp * 0.28f);
                            AddStatus(u, StatusKind.Guard, 2, 0.25f);
                            Events.Add(new SrpgEvent { Type = SrpgEventType.StatusNote, TargetUid = u.Uid, To = u.Pos, ShieldAfter = u.Shield, Label = "圣盾敕令" });
                        }
                    break;
            }
            return true;
        }

        // ==================== 单单位完整回合推演 ====================

        public bool ExecuteNextTurn()
        {
            if (Phase != BattlePhase.Combat) return false;
            if (CheckBattleEnd()) return false;

            // 推进全体 CTB 槽直至最快者 >= 100
            BoardUnit actor = null;
            float minTicks = float.MaxValue;
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.Alive) continue;
                float spd = Math.Max(4, EffectiveSpd(u));
                float ticks = Math.Max(0f, (100f - u.Gauge) / spd);
                bool better = ticks < minTicks - 1e-4f
                    || (Math.Abs(ticks - minTicks) <= 1e-4f && actor != null
                        && (u.Gauge > actor.Gauge + 1e-3f
                            || (Math.Abs(u.Gauge - actor.Gauge) <= 1e-3f && EffectiveSpd(u) > EffectiveSpd(actor))));
                if (better)
                {
                    minTicks = ticks;
                    actor = u;
                }
            }
            if (actor == null) return false;

            for (int i = 0; i < Units.Count; i++)
                if (Units[i].Alive)
                    Units[i].Gauge += minTicks * Math.Max(4, EffectiveSpd(Units[i]));

            actor.Gauge = Math.Max(0f, actor.Gauge - 100f);
            TotalActions++;
            int aliveCount = Math.Max(3, Units.FindAll(x => x.Alive).Count);
            int newRound = 1 + TotalActions / aliveCount;
            if (newRound > Round)
            {
                Round = newRound;
                TickBurningTiles();
                if (Round > SrpgBalance.Current.MaxBattleRounds)
                {
                    Phase = BattlePhase.Defeat;
                    Events.Add(new SrpgEvent { Type = SrpgEventType.BattleEnded, Label = "回合耗尽" });
                    return false;
                }
            }

            RunSingleUnitTurn(actor);
            CheckBattleEnd();
            return true;
        }

        void TickBurningTiles()
        {
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                    if (_terrain[x, y] == TerrainId.Burning)
                    {
                        _burnTimer[x, y]--;
                        if (_burnTimer[x, y] <= 0)
                        {
                            _terrain[x, y] = TerrainId.Plain;
                            Events.Add(new SrpgEvent { Type = SrpgEventType.TerrainChange, To = new Cell(x, y), TerrainFrom = TerrainId.Burning, TerrainTo = TerrainId.Plain, Label = "余烬熄灭" });
                        }
                    }
        }

        void RunSingleUnitTurn(BoardUnit u)
        {
            if (!u.Alive) return;
            u.TurnsTaken++;
            if (u.SkillCd > 0) u.SkillCd--;
            Events.Add(new SrpgEvent { Type = SrpgEventType.TurnStart, ActorUid = u.Uid, From = u.Pos, Label = u.Name });

            // 1. 地形与持续状态结算
            ApplyTurnStartTerrainAndDots(u);
            if (!u.Alive || CheckBattleEnd()) return;

            // 露娜 ★3 在场回血光环
            if (u.Faction == Faction.Player && HasAliveHeroWithStar(HeroId.Luna, 3) && u.Hp < u.MaxHp)
                ApplyHeal(u, Math.Max(1, (int)Math.Round(u.MaxHp * 0.08f)), "月华续航");

            // 2. 冰冻/眩晕跳过出手判定
            if (ConsumeFreeze(u))
            {
                Events.Add(new SrpgEvent { Type = SrpgEventType.StatusNote, TargetUid = u.Uid, To = u.Pos, Label = "冰封停滞" });
                DecayStatuses(u);
                return;
            }

            // 3. 自动奥义模式下满能优先开大
            if (AutoUlt && u.Faction == Faction.Player && u.Energy >= 100)
            {
                u.Energy = 0;
                CastUltimateInternal(u);
                if (CheckBattleEnd()) return;
            }

            // 4. 智能寻路决策与移动
            var reach = GetReachableCells(u);
            ChooseBestMoveAndTarget(u, reach, out Cell moveDst, out BoardUnit target, out bool useSkill);

            int movedCells = u.Pos.Dist(moveDst);
            if (moveDst != u.Pos)
            {
                var path = ReconstructPath(u.Pos, moveDst, reach);
                for (int i = 1; i < path.Count; i++)
                {
                    var prev = u.Pos;
                    u.Pos = path[i];
                    Events.Add(new SrpgEvent { Type = SrpgEventType.MoveStep, ActorUid = u.Uid, From = prev, To = u.Pos });
                    if (u.Faction == Faction.Player && GetTerrain(u.Pos) == TerrainId.Lever)
                        OpenAllGates(u);
                }
            }

            // 5. 执行战技或普攻
            if (target != null && target.Alive)
            {
                if (useSkill) ExecuteSkill(u, target, movedCells);
                else ExecuteBasicAttack(u, target, movedCells);
            }

            // 弥尔 ★3 回合末邻格微疗
            if (u.Alive && u.Faction == Faction.Player && u.HeroId == HeroId.Mir && u.Star >= 3)
            {
                foreach (var d in Cell.Dirs4)
                {
                    var ally = UnitAt(new Cell(u.Pos.X + d.X, u.Pos.Y + d.Y));
                    if (ally != null && ally.Faction == Faction.Player && ally.Hp < ally.MaxHp)
                        ApplyHeal(ally, Math.Max(1, (int)Math.Round(ally.MaxHp * 0.10f)), "圣光余晖");
                }
            }

            if (u.Faction == Faction.Player)
                u.Energy = Math.Min(100, u.Energy + SrpgBalance.Current.EnergyPerAction);

            DecayStatuses(u);
        }

        void OpenAllGates(BoardUnit opener)
        {
            _terrain[opener.Pos.X, opener.Pos.Y] = TerrainId.Plain;
            bool openedAny = false;
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                    if (_terrain[x, y] == TerrainId.GateClosed)
                    {
                        _terrain[x, y] = TerrainId.Plain;
                        openedAny = true;
                    }
            if (openedAny)
                Events.Add(new SrpgEvent { Type = SrpgEventType.GateOpened, ActorUid = opener.Uid, To = opener.Pos, Label = "铁闸开启！" });
        }

        void ApplyTurnStartTerrainAndDots(BoardUnit u)
        {
            var ter = GetTerrain(u.Pos);
            bool skipTrap = u.IsFlying && u.IsHero && u.HeroId == HeroId.Linyu && u.Star >= 3;
            if (ter == TerrainId.Blood && u.Hp < u.MaxHp)
                ApplyHeal(u, Math.Max(1, (int)Math.Round(u.MaxHp * 0.08f)), "血池圣泉");
            else if (ter == TerrainId.Swamp && !u.IsFlying && !skipTrap)
                ApplyRawDamage(null, u, Math.Max(2, (int)Math.Round(u.MaxHp * 0.06f)), ElementKind.Venom, "毒沼侵蚀");
            else if (ter == TerrainId.Burning && !u.IsFlying && !skipTrap)
                ApplyRawDamage(null, u, Math.Max(3, (int)Math.Round(u.MaxHp * 0.10f)), ElementKind.Fire, "烈焰林地");

            if (!u.Alive) return;
            float elemMul = SynergyCount(SynergyKind.ElementalCataclysm) >= 2 ? 1.30f : 1f;
            for (int i = 0; i < u.Statuses.Count; i++)
            {
                var st = u.Statuses[i];
                if (st.Kind == StatusKind.Burn || st.Kind == StatusKind.Poison || st.Kind == StatusKind.Bleed)
                {
                    int dmg = Math.Max(2, (int)Math.Round(st.Value * elemMul));
                    string lbl = st.Kind == StatusKind.Burn ? "灼烧" : st.Kind == StatusKind.Poison ? "中毒" : "流血";
                    ApplyRawDamage(null, u, dmg, st.Kind == StatusKind.Burn ? ElementKind.Fire : ElementKind.Venom, lbl);
                    if (!u.Alive) return;
                }
            }
        }

        // ==================== BFS / Dijkstra 寻路与智能战棋 AI ====================

        readonly Dictionary<Cell, Cell> _lastParents = new Dictionary<Cell, Cell>();

        public Dictionary<Cell, (int Cost, Cell Parent)> GetReachableCells(BoardUnit u)
        {
            int maxMov = u.Mov;
            if (u.TurnsTaken <= 1 && u.IsHero)
            {
                if (u.HeroId == HeroId.Torun && u.Star >= 5) maxMov += 1;
                if (u.HeroId == HeroId.Caesar && u.Star >= 5) maxMov += 2;
            }

            _lastParents.Clear();
            var best = new Dictionary<Cell, (int Cost, Cell Parent)>();
            var pq = new List<(Cell Pos, int Cost)> { (u.Pos, 0) };
            best[u.Pos] = (0, u.Pos);
            _lastParents[u.Pos] = u.Pos;

            while (pq.Count > 0)
            {
                pq.Sort((a, b) => a.Cost.CompareTo(b.Cost));
                var cur = pq[0];
                pq.RemoveAt(0);
                if (cur.Cost > best[cur.Pos].Cost) continue;

                foreach (var d in Cell.Dirs4)
                {
                    var nxt = new Cell(cur.Pos.X + d.X, cur.Pos.Y + d.Y);
                    if (!CanStandOn(nxt, u.IsFlying)) continue;
                    var occ = UnitAt(nxt);
                    // 敌方单位阻挡穿过（飞骑与凯撒可穿阵），但终点不可停在任何其他活人脚下
                    if (occ != null && occ.Faction != u.Faction && !u.IsFlying && !(u.IsHero && u.HeroId == HeroId.Caesar))
                        continue;

                    int stepCost = u.IsFlying ? 1 : Math.Max(1, SrpgCatalog.Terrain(GetTerrain(nxt)).MoveCost);
                    int nc = cur.Cost + stepCost;
                    if (nc > maxMov) continue;
                    if (!best.TryGetValue(nxt, out var old) || nc < old.Cost)
                    {
                        best[nxt] = (nc, cur.Pos);
                        _lastParents[nxt] = cur.Pos;
                        pq.Add((nxt, nc));
                    }
                }
            }

            // 剔除有其他单位占据的落点（保留自己原位，但 _lastParents 完整保留穿过友军的路径父节点）
            var occupied = new List<Cell>();
            foreach (var kv in best)
                if (kv.Key != u.Pos && UnitAt(kv.Key) != null)
                    occupied.Add(kv.Key);
            foreach (var oc in occupied) best.Remove(oc);
            return best;
        }

        List<Cell> ReconstructPath(Cell start, Cell end, Dictionary<Cell, (int Cost, Cell Parent)> reach)
        {
            var path = new List<Cell>();
            var cur = end;
            int guard = 0;
            while (cur != start && guard++ < 32)
            {
                path.Add(cur);
                if (_lastParents.TryGetValue(cur, out var p)) cur = p;
                else if (reach.TryGetValue(cur, out var rp)) cur = rp.Parent;
                else break;
            }
            path.Add(start);
            path.Reverse();
            return path;
        }

        public bool HasLineOfSight(Cell from, Cell to, int rng, BoardUnit caster = null)
        {
            if (from.Dist(to) <= 1) return true;
            if (caster != null && caster.IsHero && caster.HeroId == HeroId.Ailin) return true; // 艾琳无视遮蔽
            if (GetTerrain(to) == TerrainId.Mist || GetTerrain(from) == TerrainId.Mist) return false;

            int steps = Math.Max(Math.Abs(to.X - from.X), Math.Abs(to.Y - from.Y));
            for (int s = 1; s < steps; s++)
            {
                int mx = (int)Math.Round(from.X + (to.X - from.X) * (s / (float)steps));
                int my = (int)Math.Round(from.Y + (to.Y - from.Y) * (s / (float)steps));
                var c = new Cell(mx, my);
                if (c != from && c != to && SrpgCatalog.Terrain(GetTerrain(c)).BlocksSight)
                    return false;
            }
            return true;
        }

        void ChooseBestMoveAndTarget(
            BoardUnit u,
            Dictionary<Cell, (int Cost, Cell Parent)> reach,
            out Cell bestCell,
            out BoardUnit bestTarget,
            out bool useSkill)
        {
            bestCell = u.Pos;
            bestTarget = null;
            useSkill = false;

            bool canSkillBase = !string.IsNullOrEmpty(u.SkillName) && u.SkillCd <= 0;

            // 祭司与伶人优先支援友军
            if (u.Class == UnitClass.Healer || u.Class == UnitClass.Bard)
            {
                BoardUnit supportTarget = PickSupportTarget(u);
                if (supportTarget != null && canSkillBase)
                {
                    float bestSupScore = -9999f;
                    foreach (var kv in reach)
                    {
                        var c = kv.Key;
                        if (SrpgCatalog.Terrain(GetTerrain(c)).BlocksSkill) continue;
                        float s = EvaluateCellSafetyAndTerrain(u, c);
                        s -= c.Dist(supportTarget.Pos) * 2.5f;
                        if (s > bestSupScore) { bestSupScore = s; bestCell = c; }
                    }
                    if (!SrpgCatalog.Terrain(GetTerrain(bestCell)).BlocksSkill)
                    {
                        bestTarget = supportTarget;
                        useSkill = true;
                        return;
                    }
                }
            }

            // 评估所有可达格 + 攻击目标组合
            float bestScore = -99999f;
            foreach (var kv in reach)
            {
                var c = kv.Key;
                float cellBase = EvaluateCellSafetyAndTerrain(u, c);
                // 若有闭合闸门且我方可踩机关，给机关极高优先级
                if (u.Faction == Faction.Player && GetTerrain(c) == TerrainId.Lever && HasClosedGate())
                    cellBase += 120f;

                bool skillAllowedHere = canSkillBase && !SrpgCatalog.Terrain(GetTerrain(c)).BlocksSkill;
                bool foundAttackable = false;

                for (int i = 0; i < Units.Count; i++)
                {
                    var foe = Units[i];
                    if (!foe.Alive || foe.Faction == u.Faction) continue;
                    int d = c.Dist(foe.Pos);
                    int maxR = skillAllowedHere && (u.SkillShape == SkillShape.GlobalFoes) ? 99 : u.Rng;
                    if (skillAllowedHere && u.SkillShape == SkillShape.LinePierce) maxR = Math.Max(maxR, 3);
                    if (d < 1 || d > maxR) continue;
                    if (maxR < 50 && !HasLineOfSight(c, foe.Pos, maxR, u)) continue;

                    foundAttackable = true;
                    float s = cellBase + 55f;
                    if (u.Faction == Faction.Player && !string.IsNullOrEmpty(FocusEnemyUid) && foe.Uid == FocusEnemyUid)
                        s += 90f; // 集火令最高索敌权重！

                    float cm = ClassCounterMul(u.Class, foe.Class);
                    if (cm > 1.05f) s += 26f;
                    else if (cm < 0.95f) s -= 12f;

                    if (IsFlankedFrom(c, foe, u)) s += 24f;
                    if (u.Class == UnitClass.Cavalry) s += u.Pos.Dist(c) * 9f;
                    if (u.Class == UnitClass.Flyer && foe.Rng >= 2) s += 28f; // 飞骑优先切后排远程
                    s += (1f - foe.Hp / (float)Math.Max(1, foe.MaxHp)) * 32f; // 优先收割残血

                    if (s > bestScore)
                    {
                        bestScore = s;
                        bestCell = c;
                        bestTarget = foe;
                        useSkill = skillAllowedHere;
                    }
                }

                // 若当前格打不到任何人，向最近敌人（或集火目标）推进
                if (!foundAttackable)
                {
                    int minDist = 999;
                    for (int i = 0; i < Units.Count; i++)
                    {
                        var foe = Units[i];
                        if (!foe.Alive || foe.Faction == u.Faction) continue;
                        int d = c.Dist(foe.Pos);
                        if (u.Faction == Faction.Player && foe.Uid == FocusEnemyUid) d = Math.Max(0, d - 3);
                        if (d < minDist) minDist = d;
                    }
                    float approachScore = cellBase - minDist * 10f;
                    if (approachScore > bestScore)
                    {
                        bestScore = approachScore;
                        bestCell = c;
                        bestTarget = null;
                        useSkill = false;
                    }
                }
            }
        }

        bool HasClosedGate()
        {
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                    if (_terrain[x, y] == TerrainId.GateClosed) return true;
            return false;
        }

        float EvaluateCellSafetyAndTerrain(BoardUnit u, Cell c)
        {
            float s = 0f;
            var ter = GetTerrain(c);
            if (ter == TerrainId.High) s += 18f;
            else if (ter == TerrainId.Forest) s += 14f;
            else if (ter == TerrainId.Blood && u.Hp < u.MaxHp * 0.9f) s += 22f;
            else if (ter == TerrainId.Swamp && !u.IsFlying) s -= 16f;
            else if (ter == TerrainId.Burning && !u.IsFlying) s -= 28f;
            else if (ter == TerrainId.River && !u.IsFlying) s -= 10f;

            // 盾卫倾向站在脆皮队友邻格提供护卫
            if (u.Class == UnitClass.Shield)
            {
                foreach (var d in Cell.Dirs4)
                {
                    var ally = UnitAt(new Cell(c.X + d.X, c.Y + d.Y));
                    if (ally != null && ally != u && ally.Faction == u.Faction && ally.Rng >= 2)
                        s += 14f;
                }
            }
            return s;
        }

        BoardUnit PickSupportTarget(BoardUnit caster)
        {
            if (caster.Class == UnitClass.Bard)
            {
                BoardUnit bestCarry = null;
                for (int i = 0; i < Units.Count; i++)
                {
                    var a = Units[i];
                    if (!a.Alive || a.Faction != caster.Faction || a == caster || a.Class == UnitClass.Bard) continue;
                    if (bestCarry == null || a.Atk > bestCarry.Atk) bestCarry = a;
                }
                return bestCarry;
            }

            BoardUnit lowest = null;
            float minRatio = 2f;
            for (int i = 0; i < Units.Count; i++)
            {
                var a = Units[i];
                if (!a.Alive || a.Faction != caster.Faction) continue;
                float r = a.Hp / (float)Math.Max(1, a.MaxHp);
                if (r < minRatio) { minRatio = r; lowest = a; }
            }
            return minRatio < 0.92f ? lowest : null;
        }

        // ==================== 普攻、战技、奥义、护卫、夹击、协战、击退撞墙 ====================

        void ExecuteBasicAttack(BoardUnit attacker, BoardUnit target, int movedCells)
        {
            BoardUnit realTarget = TryTriggerShieldCover(attacker, target);
            Events.Add(new SrpgEvent
            {
                Type = SrpgEventType.BasicAttack,
                ActorUid = attacker.Uid,
                TargetUid = realTarget.Uid,
                From = attacker.Pos,
                To = realTarget.Pos,
                Element = attacker.Element,
                Label = "普攻"
            });

            DealCombatHit(attacker, realTarget, 1.0f, movedCells, 0, null, isBasic: true);
            if (attacker.Faction == Faction.Player && attacker.Rng == 1 && realTarget.Alive)
                TryTriggerArcherAssist(attacker, realTarget);
        }

        void ExecuteSkill(BoardUnit caster, BoardUnit primaryTarget, int movedCells)
        {
            caster.SkillCd = caster.SkillMaxCd;

            // 伶人「再舞」与祭司「祈愈」走友方支援分支
            if (caster.SkillShape == SkillShape.HighestAlly && primaryTarget.Faction == caster.Faction)
            {
                Events.Add(new SrpgEvent { Type = SrpgEventType.SkillCast, ActorUid = caster.Uid, TargetUid = primaryTarget.Uid, From = caster.Pos, To = primaryTarget.Pos, Label = caster.SkillName, Element = ElementKind.Holy });
                AddStatus(primaryTarget, StatusKind.AtkUp, 2, 0.25f);
                if (caster.HeroId == HeroId.Luna)
                {
                    foreach (var a in Units)
                        if (a.Alive && a.Faction == caster.Faction)
                            ApplyHeal(a, (int)Math.Round(caster.Atk * 1.15f), caster.SkillName);
                    if (caster.Star >= 2) primaryTarget.Energy = Math.Min(100, primaryTarget.Energy + 30);
                }
                // 赋予目标立即插队再动！
                primaryTarget.Gauge = 105f;
                Events.Add(new SrpgEvent { Type = SrpgEventType.EncoreTurn, ActorUid = caster.Uid, TargetUid = primaryTarget.Uid, To = primaryTarget.Pos, Label = "再舞·立即再动！" });
                return;
            }

            if (caster.SkillShape == SkillShape.LowestAlly && primaryTarget.Faction == caster.Faction)
            {
                Events.Add(new SrpgEvent { Type = SrpgEventType.SkillCast, ActorUid = caster.Uid, TargetUid = primaryTarget.Uid, From = caster.Pos, To = primaryTarget.Pos, Label = caster.SkillName, Element = ElementKind.Holy });
                int heal = (int)Math.Round(EffectiveAtk(caster) * caster.SkillCoef);
                ApplyHeal(primaryTarget, heal, caster.SkillName);
                AddStatus(primaryTarget, StatusKind.AtkUp, 2, 0.20f);
                if (caster.HeroId == HeroId.Mir && caster.Star >= 2)
                    primaryTarget.Shield += (int)Math.Round(primaryTarget.MaxHp * 0.15f);
                return;
            }

            var cells = ResolveShapeCells(caster.SkillShape, caster.Pos, primaryTarget.Pos);
            Events.Add(new SrpgEvent
            {
                Type = SrpgEventType.SkillCast,
                ActorUid = caster.Uid,
                TargetUid = primaryTarget.Uid,
                From = caster.Pos,
                To = primaryTarget.Pos,
                AreaCells = cells,
                Element = caster.Element,
                Label = caster.SkillName
            });

            // 火焰技能点燃作用范围内的森林格！
            if (caster.Element == ElementKind.Fire)
                IgniteForestInCells(cells);

            // 塞拉 / 珂兰 战技附带友军护盾减伤
            if (caster.IsHero && caster.HeroId == HeroId.Sera)
            {
                foreach (var a in Units)
                    if (a.Alive && a.Faction == caster.Faction)
                        a.Shield += (int)Math.Round(a.MaxHp * 0.20f);
            }
            else if (caster.IsHero && caster.HeroId == HeroId.Kelan)
            {
                AddStatus(caster, StatusKind.Guard, 2, 0.35f);
            }

            var hitTargets = CollectFoesInCells(caster.Faction, cells, primaryTarget);
            for (int i = 0; i < hitTargets.Count; i++)
            {
                var victim = hitTargets[i];
                if (i == 0 && hitTargets.Count == 1 && caster.Rng == 1)
                    victim = TryTriggerShieldCover(caster, victim);
                DealCombatHit(caster, victim, caster.SkillCoef, movedCells, caster.SkillKnock, caster.SkillStatus, isBasic: false);
            }

            if (caster.Faction == Faction.Player && caster.Rng == 1 && primaryTarget.Alive)
                TryTriggerArcherAssist(caster, primaryTarget);
        }

        void CastUltimateInternal(BoardUnit caster)
        {
            // 全局友军型奥义（格隆、弥尔、珂兰、青弦、塞拉、露娜）
            if (caster.UltShape == SkillShape.GlobalAllies)
            {
                Events.Add(new SrpgEvent { Type = SrpgEventType.UltCast, ActorUid = caster.Uid, From = caster.Pos, To = caster.Pos, Label = caster.UltName, Element = ElementKind.Holy });
                foreach (var a in Units)
                {
                    if (!a.Alive && caster.HeroId == HeroId.Luna)
                    {
                        // 露娜圣光复苏 1 名阵亡友军！
                        a.Hp = (int)Math.Round(a.MaxHp * (caster.Star >= 4 ? 0.60f : 0.40f));
                        a.Energy = caster.Star >= 4 ? 100 : 50;
                        Events.Add(new SrpgEvent { Type = SrpgEventType.Heal, TargetUid = a.Uid, To = a.Pos, Value = a.Hp, HpAfter = a.Hp, Label = "月神复苏！" });
                        continue;
                    }
                    if (!a.Alive || a.Faction != caster.Faction) continue;

                    if (caster.HeroId == HeroId.Gron || caster.HeroId == HeroId.Kelan || caster.HeroId == HeroId.Sera)
                    {
                        int sh = (int)Math.Round(caster.MaxHp * caster.UltCoef);
                        a.Shield += sh;
                        AddStatus(a, StatusKind.Guard, 2, 0.32f);
                        Events.Add(new SrpgEvent { Type = SrpgEventType.StatusNote, TargetUid = a.Uid, To = a.Pos, ShieldAfter = a.Shield, Label = "圣盾加护" });
                    }
                    else if (caster.HeroId == HeroId.Qingxian)
                    {
                        a.Energy = Math.Min(100, a.Energy + 35);
                        AddStatus(a, StatusKind.AtkUp, 2, 0.30f);
                        AddStatus(a, StatusKind.SpdUp, 2, 3f);
                        if (caster.Star >= 4 && a.SkillCd > 0) a.SkillCd--;
                    }
                    else
                    {
                        CleanseDebuffs(a);
                        ApplyHeal(a, (int)Math.Round(EffectiveAtk(caster) * caster.UltCoef), caster.UltName);
                        if (caster.HeroId == HeroId.Luna) a.Energy = Math.Min(100, a.Energy + 45);
                    }
                }
            }
            else
            {
                // 进攻型奥义：锁定集火敌军或敌群最密集中心
                BoardUnit centerFoe = FindUnit(FocusEnemyUid);
                if (centerFoe == null || !centerFoe.Alive)
                {
                    for (int i = 0; i < Units.Count; i++)
                        if (Units[i].Alive && Units[i].Faction != caster.Faction)
                            if (centerFoe == null || Units[i].IsBoss || Units[i].Hp > centerFoe.Hp)
                                centerFoe = Units[i];
                }
                if (centerFoe != null)
                {
                    var cells = ResolveShapeCells(caster.UltShape, caster.Pos, centerFoe.Pos);
                    Events.Add(new SrpgEvent { Type = SrpgEventType.UltCast, ActorUid = caster.Uid, TargetUid = centerFoe.Uid, From = caster.Pos, To = centerFoe.Pos, AreaCells = cells, Element = caster.Element, Label = caster.UltName });
                    if (caster.Element == ElementKind.Fire) IgniteForestInCells(cells);

                    var victims = CollectFoesInCells(caster.Faction, cells, centerFoe);
                    foreach (var v in victims)
                    {
                        float extra = (caster.HeroId == HeroId.Ailin && v.Uid == FocusEnemyUid) ? 1.50f : 1f;
                        DealCombatHit(caster, v, caster.UltCoef * extra, 2, caster.UltKnock, caster.UltStatus, isBasic: false);
                    }

                    if (caster.HeroId == HeroId.Rosa)
                    {
                        foreach (var a in Units)
                            if (a.Alive && a.Faction == Faction.Player)
                                AddStatus(a, StatusKind.AtkUp, 2, 0.25f);
                        if (caster.Star >= 5 && !caster.ReviveUsed)
                        {
                            caster.ReviveUsed = true;
                            caster.Gauge = 105f;
                        }
                    }
                }
            }

            // 星辉再动 4 件套共鸣：任意友军释放奥义，全队战技 CD -1
            if (SynergyCount(SynergyKind.StarlightEncore) >= 4)
            {
                foreach (var a in Units)
                    if (a.Alive && a.Faction == Faction.Player && a.SkillCd > 0) a.SkillCd--;
            }
        }

        BoardUnit TryTriggerShieldCover(BoardUnit attacker, BoardUnit originalTarget)
        {
            if (originalTarget.Class == UnitClass.Shield) return originalTarget;
            for (int i = 0; i < Units.Count; i++)
            {
                var guard = Units[i];
                if (!guard.Alive || guard.Faction != originalTarget.Faction || guard == originalTarget || guard.Class != UnitClass.Shield)
                    continue;
                int coverDist = (guard.IsHero && guard.HeroId == HeroId.Sera) ? 2 : (guard.IsHero && guard.HeroId == HeroId.Kelan && guard.Star >= 2 ? 1 : 1);
                bool canCover = guard.IsHero && guard.HeroId == HeroId.Sera
                    ? guard.Pos.Dist(originalTarget.Pos) <= coverDist
                    : (guard.IsHero && guard.HeroId == HeroId.Kelan && guard.Star >= 2 ? guard.Pos.Chebyshev(originalTarget.Pos) <= 1 : guard.Pos.Dist(originalTarget.Pos) == 1 && attacker.Rng == 1);
                if (canCover)
                {
                    Events.Add(new SrpgEvent { Type = SrpgEventType.ShieldCover, ActorUid = guard.Uid, TargetUid = originalTarget.Uid, From = guard.Pos, To = originalTarget.Pos, Label = "护卫援护！" });
                    return guard;
                }
            }
            return originalTarget;
        }

        void TryTriggerArcherAssist(BoardUnit meleeAttacker, BoardUnit target)
        {
            for (int i = 0; i < Units.Count; i++)
            {
                var archer = Units[i];
                if (!archer.Alive || archer.Faction != meleeAttacker.Faction || archer == meleeAttacker || archer.Class != UnitClass.Bow)
                    continue;
                bool unlocked = (archer.HeroId == HeroId.Ailin && archer.Star >= 2) || (archer.Star >= 3);
                if (!unlocked) continue;
                int d = archer.Pos.Dist(target.Pos);
                if (d > archer.Rng && !(archer.HeroId == HeroId.Ailin && archer.Star >= 2)) continue;
                if (!HasLineOfSight(archer.Pos, target.Pos, archer.Rng, archer)) continue;

                Events.Add(new SrpgEvent { Type = SrpgEventType.AssistAttack, ActorUid = archer.Uid, TargetUid = target.Uid, From = archer.Pos, To = target.Pos, Label = "同袍协战！" });
                float assistCoef = SrpgBalance.Current.ArcherAssistCoef * (1f + Loadout.FlankDmgAdd + (SynergyCount(SynergyKind.FlankPack) >= 2 ? 0.25f : 0f));
                if (archer.HeroId == HeroId.Hill && archer.Star >= 5) assistCoef = Math.Max(assistCoef, 0.65f);
                DealCombatHit(archer, target, assistCoef, 0, 0, archer.HeroId == HeroId.Luoling ? StatusKind.Poison : (StatusKind?)null, isBasic: true, isAssist: true);
                if (!target.Alive) break;
            }
        }

        bool IsFlankedFrom(Cell attackerPos, BoardUnit target, BoardUnit attacker)
        {
            foreach (var d in Cell.Dirs4)
            {
                var c = new Cell(target.Pos.X + d.X, target.Pos.Y + d.Y);
                if (c == attackerPos) continue;
                var ally = UnitAt(c);
                if (ally != null && ally != attacker && ally.Alive && ally.Faction == attacker.Faction)
                    return true;
            }
            return false;
        }

        public float ClassCounterMul(UnitClass atkClass, UnitClass defClass)
        {
            var bal = SrpgBalance.Current;
            float strong = bal.CounterStrongMul + (Loadout != null ? Loadout.CounterBonusAdd : 0f);
            if ((atkClass == UnitClass.Cavalry && defClass == UnitClass.Sword) ||
                (atkClass == UnitClass.Sword && defClass == UnitClass.Bow) ||
                (atkClass == UnitClass.Bow && defClass == UnitClass.Cavalry) ||
                (atkClass == UnitClass.Bow && defClass == UnitClass.Flyer))
                return strong;

            if ((atkClass == UnitClass.Sword && defClass == UnitClass.Cavalry) ||
                (atkClass == UnitClass.Bow && defClass == UnitClass.Sword) ||
                (atkClass == UnitClass.Cavalry && defClass == UnitClass.Bow))
                return bal.CounterWeakMul;

            if (atkClass == UnitClass.Mage && defClass == UnitClass.Shield)
                return bal.MageVsShieldMul;

            return 1f;
        }

        void DealCombatHit(
            BoardUnit attacker,
            BoardUnit target,
            float coef,
            int movedCells,
            int knockCells,
            StatusKind? applyStatus,
            bool isBasic,
            bool isAssist = false)
        {
            if (!target.Alive) return;
            var bal = SrpgBalance.Current;

            float atkVal = EffectiveAtk(attacker);
            float cm = ClassCounterMul(attacker.Class, target.Class);

            // 攻击方地形与被动加成
            float terAtk = 1f;
            var atkTer = GetTerrain(attacker.Pos);
            string note = "";
            if (atkTer == TerrainId.High)
            {
                terAtk *= bal.HighGroundAtkMul + (attacker.Faction == Faction.Player ? Loadout.HighGroundAdd : 0f);
                note = "高地+" + (int)Math.Round((terAtk - 1f) * 100f) + "%";
            }
            else if (atkTer == TerrainId.River && !attacker.IsFlying)
            {
                terAtk *= bal.RiverAtkMul;
                note = "涉水-20%";
            }

            // 森林与护卫减伤
            float terDef = 1f;
            if (GetTerrain(target.Pos) == TerrainId.Forest)
            {
                terDef *= Math.Max(0.45f, bal.ForestDamageTakenMul - (target.Faction == Faction.Player ? Loadout.ForestMitigateAdd : 0f));
                if (string.IsNullOrEmpty(note)) note = "森林-25%";
            }

            // 夹击判定
            bool flanked = !isAssist && IsFlankedFrom(attacker.Pos, target, attacker);
            float flankMul = 1f;
            if (flanked)
            {
                flankMul += bal.FlankDmgBonus + (attacker.Faction == Faction.Player ? Loadout.FlankDmgAdd : 0f) + (SynergyCount(SynergyKind.FlankPack) >= 2 ? 0.25f : 0f);
                note = "夹击+" + (int)Math.Round((flankMul - 1f) * 100f) + "%";
            }

            // 骑兵移动冲锋加成
            float chargeMul = 1f;
            if (attacker.Class == UnitClass.Cavalry && movedCells > 0)
            {
                float perCell = bal.CavalryChargePerCell + (attacker.Faction == Faction.Player ? Loadout.ChargePerCellAdd : 0f) + (SynergyCount(SynergyKind.VanguardCharge) >= 2 ? 0.06f : 0f);
                chargeMul += movedCells * perCell;
                if (string.IsNullOrEmpty(note) && movedCells >= 2) note = $"冲锋+{Math.Round((chargeMul - 1f) * 100f)}%";
            }

            // 罗莎统帅在场光环
            float auraMul = 1f;
            if (attacker.Faction == Faction.Player && HasAliveHeroWithStar(HeroId.Rosa, 1)) auraMul *= 1.12f;
            if (attacker.Faction == Faction.Player && (target.IsElite || target.IsBoss)) auraMul *= 1f + Loadout.BossDmgAdd;
            if (target.Faction == Faction.Player) auraMul *= Math.Max(0.5f, 1f - Loadout.DamageReduceAdd);

            // 抗性与破甲
            bool isMagic = attacker.Class == UnitClass.Mage || attacker.Element == ElementKind.Fire || attacker.Element == ElementKind.Frost || attacker.Element == ElementKind.Holy;
            float resist = isMagic ? target.MagResist : target.PhysResist;
            if (attacker.IsHero && attacker.HeroId == HeroId.Vera) resist = Math.Min(target.PhysResist, target.MagResist) * 0.5f;
            float armorMit = target.Def / (target.Def + 95f);
            float statusDefMul = 1f;
            foreach (var st in target.Statuses)
            {
                if (st.Kind == StatusKind.Guard) statusDefMul *= 1f - st.Value;
                else if (st.Kind == StatusKind.ArmorBreak) statusDefMul *= 1.25f;
            }
            if (target.Class == UnitClass.Shield && target.Faction == Faction.Player && attacker.Faction == Faction.Enemy)
                statusDefMul *= 1f - bal.ShieldCoverReduce;

            // 暴击结算
            float critChance = attacker.Crit + (flanked ? bal.FlankCritBonus : 0f);
            bool isCrit = Rng.Chance(critChance);
            float critMul = isCrit ? (bal.BaseCritDmg + (attacker.Faction == Faction.Player ? Loadout.BonusCritDmg : 0f)) : 1f;

            float raw = atkVal * coef * cm * terAtk * terDef * flankMul * chargeMul * auraMul * statusDefMul * (1f - resist) * (1f - armorMit * 0.55f) * critMul;
            int finalDmg = Math.Max(2, (int)Math.Round(raw));

            ApplyDamageAndRecord(attacker, target, finalDmg, isCrit, flanked, cm > 1.05f, cm < 0.95f, note, attacker.Element);

            // 生命汲取
            if (attacker.Alive && attacker.Lifesteal > 0f)
                ApplyHeal(attacker, Math.Max(1, (int)Math.Round(finalDmg * attacker.Lifesteal)), "生命汲取");

            // 铁壁圣盾 4 件套反伤
            if (target.Alive && target.Faction == Faction.Player && attacker.Rng == 1 && SynergyCount(SynergyKind.IronBastion) >= 4)
                ApplyRawDamage(target, attacker, Math.Max(2, (int)Math.Round(finalDmg * 0.30f)), ElementKind.Physical, "荆棘反震");

            // 附加状态
            if (target.Alive && applyStatus.HasValue)
            {
                float val = (applyStatus.Value == StatusKind.Burn || applyStatus.Value == StatusKind.Poison || applyStatus.Value == StatusKind.Bleed)
                    ? atkVal * 0.32f : 0.25f;
                int dur = applyStatus.Value == StatusKind.Freeze ? 1 : 2;
                AddStatus(target, applyStatus.Value, dur, val);
            }

            // 击退与撞墙/撞崖/撞人崩裂！
            if (target.Alive && knockCells > 0 && !target.IsBoss)
                ApplyKnockback(attacker, target, knockCells);
        }

        void ApplyKnockback(BoardUnit attacker, BoardUnit target, int dist)
        {
            int dx = Math.Sign(target.Pos.X - attacker.Pos.X);
            int dy = Math.Sign(target.Pos.Y - attacker.Pos.Y);
            if (dx == 0 && dy == 0) dy = attacker.Faction == Faction.Player ? 1 : -1;
            if (Math.Abs(dx) > 0 && Math.Abs(dy) > 0) dx = 0; // 正交直线推开可读性最清晰

            Cell start = target.Pos;
            bool collided = false;
            for (int step = 0; step < dist; step++)
            {
                var nxt = new Cell(target.Pos.X + dx, target.Pos.Y + dy);
                if (!InBounds(nxt) || !CanStandOn(nxt, target.IsFlying) || UnitAt(nxt) != null)
                {
                    collided = true;
                    break;
                }
                target.Pos = nxt;
            }

            if (target.Pos != start)
                Events.Add(new SrpgEvent { Type = SrpgEventType.PushSlide, ActorUid = attacker.Uid, TargetUid = target.Uid, From = start, To = target.Pos });

            if (collided)
            {
                float colCoef = SrpgBalance.Current.CollisionBonusCoef * (SynergyCount(SynergyKind.VanguardCharge) >= 2 ? 1.35f : 1f);
                if (attacker.IsHero && attacker.HeroId == HeroId.Baron && attacker.Star >= 2) colCoef *= 1.8f;
                int colDmg = Math.Max(5, (int)Math.Round(EffectiveAtk(attacker) * colCoef));
                AddStatus(target, StatusKind.Freeze, 1, 1f);
                Events.Add(new SrpgEvent { Type = SrpgEventType.WallCollision, ActorUid = attacker.Uid, TargetUid = target.Uid, To = target.Pos, Value = colDmg, Label = "撞墙崩裂！" });
                ApplyRawDamage(attacker, target, colDmg, ElementKind.Physical, "撞墙崩裂");
            }
        }

        void IgniteForestInCells(List<Cell> cells)
        {
            if (cells == null) return;
            foreach (var c in cells)
            {
                if (InBounds(c) && _terrain[c.X, c.Y] == TerrainId.Forest)
                {
                    _terrain[c.X, c.Y] = TerrainId.Burning;
                    _burnTimer[c.X, c.Y] = 2;
                    Events.Add(new SrpgEvent { Type = SrpgEventType.TerrainChange, To = c, TerrainFrom = TerrainId.Forest, TerrainTo = TerrainId.Burning, Label = "引燃森林！" });
                }
            }
        }

        void ApplyDamageAndRecord(
            BoardUnit attacker, BoardUnit target, int dmg,
            bool isCrit, bool isFlank, bool isCounter, bool isWeak, string note, ElementKind elem)
        {
            SubtractHpWithShieldAndSaves(attacker, target, dmg);
            Events.Add(new SrpgEvent
            {
                Type = SrpgEventType.DamageHit,
                ActorUid = attacker?.Uid,
                TargetUid = target.Uid,
                From = attacker != null ? attacker.Pos : target.Pos,
                To = target.Pos,
                Value = dmg,
                HpAfter = target.Hp,
                ShieldAfter = target.Shield,
                IsCrit = isCrit,
                IsFlank = isFlank,
                IsCounter = isCounter,
                IsWeakCounter = isWeak,
                Note = note,
                Element = elem
            });

            if (target.Alive && target.Faction == Faction.Player)
                target.Energy = Math.Min(100, target.Energy + SrpgBalance.Current.EnergyPerHitTaken);

            if (!target.Alive) HandleUnitDeath(attacker, target);
        }

        void ApplyRawDamage(BoardUnit source, BoardUnit target, int dmg, ElementKind elem, string label)
        {
            SubtractHpWithShieldAndSaves(source, target, dmg);
            Events.Add(new SrpgEvent
            {
                Type = SrpgEventType.DamageHit,
                ActorUid = source?.Uid,
                TargetUid = target.Uid,
                To = target.Pos,
                Value = dmg,
                HpAfter = target.Hp,
                ShieldAfter = target.Shield,
                Note = label,
                Element = elem
            });
            if (!target.Alive) HandleUnitDeath(source, target);
        }

        void SubtractHpWithShieldAndSaves(BoardUnit source, BoardUnit target, int dmg)
        {
            int left = dmg;
            if (target.Shield > 0)
            {
                int absorb = Math.Min(target.Shield, left);
                target.Shield -= absorb;
                left -= absorb;
            }
            target.Hp -= left;

            // 誓约战旗全队濒死庇护（每战 1 次）
            if (target.Hp <= 0 && target.Faction == Faction.Player && Loadout.HasBannerRescue && !BannerRescueUsed)
            {
                BannerRescueUsed = true;
                target.Hp = Math.Max(1, (int)Math.Round(target.MaxHp * 0.25f));
                target.Shield += (int)Math.Round(target.MaxHp * 0.25f);
                Events.Add(new SrpgEvent { Type = SrpgEventType.BannerRescue, TargetUid = target.Uid, To = target.Pos, HpAfter = target.Hp, ShieldAfter = target.Shield, Label = "誓约战旗庇护！" });
                return;
            }

            // 巴隆 ★5 / 塞拉 ★5 自身不屈复活
            if (target.Hp <= 0 && target.IsHero && !target.ReviveUsed &&
                ((target.HeroId == HeroId.Baron && target.Star >= 5) || (target.HeroId == HeroId.Sera && target.Star >= 5)))
            {
                target.ReviveUsed = true;
                target.Hp = (int)Math.Round(target.MaxHp * 0.45f);
                target.Energy = 100;
                Events.Add(new SrpgEvent { Type = SrpgEventType.BannerRescue, TargetUid = target.Uid, To = target.Pos, HpAfter = target.Hp, Label = "不屈觉醒！" });
            }
        }

        void HandleUnitDeath(BoardUnit killer, BoardUnit dead)
        {
            dead.Hp = 0;
            if (dead.Uid == FocusEnemyUid) FocusEnemyUid = null;
            if (dead.Faction == Faction.Player) PlayerDeaths++;
            else EnemyKills++;

            Events.Add(new SrpgEvent { Type = SrpgEventType.UnitDeath, ActorUid = killer?.Uid, TargetUid = dead.Uid, To = dead.Pos, Label = dead.Name });

            if (killer != null && killer.Alive && killer.Faction == Faction.Player)
            {
                int gain = SrpgBalance.Current.EnergyPerKill + (SynergyCount(SynergyKind.FlankPack) >= 4 ? 25 : 0);
                if (killer.HeroId == HeroId.Ray && killer.Star >= 5) gain += 35;
                killer.Energy = Math.Min(100, killer.Energy + gain);

                if (Loadout.KillHealPct > 0f)
                    ApplyHeal(killer, Math.Max(1, (int)Math.Round(killer.MaxHp * Loadout.KillHealPct)), "凯旋回血");

                if (killer.HeroId == HeroId.Linyu && killer.Star >= 5) killer.SkillCd = 0;
            }
        }

        void ApplyHeal(BoardUnit target, int amount, string label)
        {
            if (!target.Alive || amount <= 0) return;
            target.Hp = Math.Min(target.MaxHp, target.Hp + amount);
            Events.Add(new SrpgEvent { Type = SrpgEventType.Heal, TargetUid = target.Uid, To = target.Pos, Value = amount, HpAfter = target.Hp, Label = label });
        }

        List<Cell> ResolveShapeCells(SkillShape shape, Cell casterPos, Cell aimPos)
        {
            var res = new List<Cell>();
            switch (shape)
            {
                case SkillShape.Single:
                    res.Add(aimPos);
                    break;
                case SkillShape.Cross5:
                    res.Add(aimPos);
                    foreach (var d in Cell.Dirs4)
                    {
                        var c = new Cell(aimPos.X + d.X, aimPos.Y + d.Y);
                        if (InBounds(c)) res.Add(c);
                    }
                    break;
                case SkillShape.Around8:
                    foreach (var d in Cell.Dirs8)
                    {
                        var c = new Cell(casterPos.X + d.X, casterPos.Y + d.Y);
                        if (InBounds(c)) res.Add(c);
                    }
                    break;
                case SkillShape.LinePierce:
                {
                    int dx = Math.Sign(aimPos.X - casterPos.X);
                    int dy = Math.Sign(aimPos.Y - casterPos.Y);
                    if (dx == 0 && dy == 0) dy = 1;
                    if (Math.Abs(dx) > Math.Abs(dy)) dy = 0; else dx = 0;
                    for (int k = 1; k <= 4; k++)
                    {
                        var c = new Cell(casterPos.X + dx * k, casterPos.Y + dy * k);
                        if (!InBounds(c)) break;
                        res.Add(c);
                        if (SrpgCatalog.Terrain(GetTerrain(c)).BlocksSight) break;
                    }
                    if (!res.Contains(aimPos)) res.Add(aimPos);
                    break;
                }
                case SkillShape.RowSweep:
                    for (int ox = -1; ox <= 1; ox++)
                    {
                        var c = new Cell(aimPos.X + ox, aimPos.Y);
                        if (InBounds(c)) res.Add(c);
                    }
                    break;
                case SkillShape.GlobalFoes:
                    for (int x = 0; x < Width; x++)
                        for (int y = 0; y < Height; y++)
                            res.Add(new Cell(x, y));
                    break;
            }
            return res;
        }

        List<BoardUnit> CollectFoesInCells(Faction casterFaction, List<Cell> cells, BoardUnit ensurePrimary)
        {
            var res = new List<BoardUnit>();
            if (ensurePrimary != null && ensurePrimary.Alive && ensurePrimary.Faction != casterFaction)
                res.Add(ensurePrimary);
            for (int i = 0; i < Units.Count; i++)
            {
                var u = Units[i];
                if (!u.Alive || u.Faction == casterFaction || res.Contains(u)) continue;
                if (cells.Contains(u.Pos)) res.Add(u);
            }
            return res;
        }

        int EffectiveAtk(BoardUnit u)
        {
            float m = 1f;
            foreach (var st in u.Statuses)
            {
                if (st.Kind == StatusKind.AtkUp) m += st.Value;
                else if (st.Kind == StatusKind.AtkDown) m -= st.Value;
            }
            if (u.IsHero && u.HeroId == HeroId.Baron && u.Star >= 3)
                m += (1f - u.Hp / (float)Math.Max(1, u.MaxHp)) * 0.45f;
            return Math.Max(4, (int)Math.Round(u.Atk * Math.Max(0.45f, m)));
        }

        public int EffectiveSpd(BoardUnit u)
        {
            float s = u.Spd;
            foreach (var st in u.Statuses)
            {
                if (st.Kind == StatusKind.SpdUp) s += st.Value;
                else if (st.Kind == StatusKind.SpdDown) s -= st.Value;
            }
            // 青弦 ★3 十字邻格攻速/速度光环
            if (u.Faction == Faction.Player)
            {
                foreach (var d in Cell.Dirs4)
                {
                    var adj = UnitAt(new Cell(u.Pos.X + d.X, u.Pos.Y + d.Y));
                    if (adj != null && adj.Faction == Faction.Player && adj.HeroId == HeroId.Qingxian && adj.Star >= 3)
                        s += 2f;
                }
            }
            return Math.Max(4, (int)Math.Round(s));
        }

        bool HasAliveHeroWithStar(HeroId h, int minStar)
        {
            for (int i = 0; i < Units.Count; i++)
                if (Units[i].Alive && Units[i].Faction == Faction.Player && Units[i].HeroId == h && Units[i].Star >= minStar)
                    return true;
            return false;
        }

        static void AddStatus(BoardUnit u, StatusKind k, int rounds, float val)
        {
            for (int i = 0; i < u.Statuses.Count; i++)
                if (u.Statuses[i].Kind == k)
                {
                    u.Statuses[i].Rounds = Math.Max(u.Statuses[i].Rounds, rounds);
                    u.Statuses[i].Value = Math.Max(u.Statuses[i].Value, val);
                    return;
                }
            u.Statuses.Add(new ActiveStatus { Kind = k, Rounds = rounds, Value = val });
        }

        static void CleanseDebuffs(BoardUnit u)
        {
            u.Statuses.RemoveAll(s => s.Kind == StatusKind.AtkDown || s.Kind == StatusKind.SpdDown ||
                                      s.Kind == StatusKind.Burn || s.Kind == StatusKind.Poison ||
                                      s.Kind == StatusKind.Bleed || s.Kind == StatusKind.Freeze ||
                                      s.Kind == StatusKind.ArmorBreak);
        }

        static bool ConsumeFreeze(BoardUnit u)
        {
            for (int i = 0; i < u.Statuses.Count; i++)
                if (u.Statuses[i].Kind == StatusKind.Freeze)
                {
                    u.Statuses[i].Rounds--;
                    if (u.Statuses[i].Rounds <= 0) u.Statuses.RemoveAt(i);
                    return true;
                }
            return false;
        }

        static void DecayStatuses(BoardUnit u)
        {
            for (int i = u.Statuses.Count - 1; i >= 0; i--)
            {
                if (u.Statuses[i].Kind == StatusKind.Freeze) continue;
                u.Statuses[i].Rounds--;
                if (u.Statuses[i].Rounds <= 0) u.Statuses.RemoveAt(i);
            }
        }

        public bool CheckBattleEnd()
        {
            if (Phase != BattlePhase.Combat) return Phase == BattlePhase.Victory || Phase == BattlePhase.Defeat;
            bool anyPlayer = false, anyEnemy = false;
            for (int i = 0; i < Units.Count; i++)
            {
                if (!Units[i].Alive) continue;
                if (Units[i].Faction == Faction.Player) anyPlayer = true;
                else anyEnemy = true;
            }
            if (!anyEnemy)
            {
                Phase = BattlePhase.Victory;
                Events.Add(new SrpgEvent { Type = SrpgEventType.BattleEnded, Label = "战斗胜利" });
                return true;
            }
            if (!anyPlayer)
            {
                Phase = BattlePhase.Defeat;
                Events.Add(new SrpgEvent { Type = SrpgEventType.BattleEnded, Label = "全军覆没" });
                return true;
            }
            return false;
        }

        /// <summary>无尽试炼动态补刷下一波魔物。</summary>
        public void SpawnEndlessWave(int wave)
        {
            Phase = BattlePhase.Combat;
            Round = 1;
            TotalActions = 0;
            float scale = 0.85f * (float)Math.Pow(1.20, wave - 1);
            int count = Math.Min(6, 3 + wave / 2);
            var spawns = new List<EnemySpawn>();
            bool bossWave = wave % 5 == 0;
            for (int i = 0; i < count; i++)
            {
                int x = (i * 2 + wave) % Width;
                int y = Height - 1 - (i % 2);
                EnemyId eid = (bossWave && i == 0)
                    ? (EnemyId)((int)EnemyId.BossBloodfang + ((wave / 5 - 1) % 8))
                    : (EnemyId)((wave * 3 + i * 5) % 20);
                spawns.Add(new EnemySpawn(eid, x, y));
            }
            SpawnEnemies(spawns.ToArray(), scale);
            Events.Add(new SrpgEvent { Type = SrpgEventType.WaveSpawn, Value = wave, Label = $"第 {wave} 波来袭！" });
        }
    }
}
