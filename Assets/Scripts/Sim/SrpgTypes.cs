using System;
using System.Collections.Generic;

namespace Wujin.Sim
{
    /// <summary>确定性伪随机数生成器（xorshift32），保证战棋推演与自动化测试 100% 可复现。</summary>
    public sealed class Rng
    {
        uint _s;
        public Rng(int seed) => _s = (uint)(seed == 0 ? 0x6D2B79F5 : seed);

        public uint NextU()
        {
            uint x = _s;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            return _s = x == 0 ? 0x9E3779B9u : x;
        }

        public float NextF() => (NextU() & 0xFFFFFF) / (float)0x1000000;
        public int Range(int minInclusive, int maxExclusive)
            => maxExclusive <= minInclusive ? minInclusive : minInclusive + (int)(NextU() % (uint)(maxExclusive - minInclusive));
        public float Range(float min, float max) => min + (max - min) * NextF();
        public bool Chance(float p) => p > 0f && (p >= 1f || NextF() < p);

        public T Pick<T>(IList<T> list) => list[Range(0, list.Count)];
    }

    /// <summary>战棋网格整数坐标：原点 (0,0) 为棋盘左下角（南侧我方底线），Y 向上递增指向北侧敌军。</summary>
    [Serializable]
    public struct Cell : IEquatable<Cell>
    {
        public int X;
        public int Y;

        public Cell(int x, int y) { X = x; Y = y; }
        public int Dist(Cell o) => Math.Abs(X - o.X) + Math.Abs(Y - o.Y);
        public int Chebyshev(Cell o) => Math.Max(Math.Abs(X - o.X), Math.Abs(Y - o.Y));
        public bool Equals(Cell o) => X == o.X && Y == o.Y;
        public override bool Equals(object obj) => obj is Cell c && Equals(c);
        public override int GetHashCode() => (X * 397) ^ Y;
        public static bool operator ==(Cell a, Cell b) => a.X == b.X && a.Y == b.Y;
        public static bool operator !=(Cell a, Cell b) => !a.Equals(b);
        public override string ToString() => $"({X},{Y})";

        public static readonly Cell[] Dirs4 =
        {
            new Cell(0, 1), new Cell(0, -1), new Cell(-1, 0), new Cell(1, 0)
        };

        public static readonly Cell[] Dirs8 =
        {
            new Cell(0, 1), new Cell(0, -1), new Cell(-1, 0), new Cell(1, 0),
            new Cell(-1, 1), new Cell(1, 1), new Cell(-1, -1), new Cell(1, -1)
        };
    }

    public enum Faction { Player = 0, Enemy = 1 }

    /// <summary>8 大战棋职业。骑→剑→弓→骑 构成核心三角克制；法师破重盾，飞骑无视地面阻挡，伶人赋予再舞。</summary>
    public enum UnitClass
    {
        Sword = 0,
        Bow = 1,
        Shield = 2,
        Cavalry = 3,
        Mage = 4,
        Healer = 5,
        Bard = 6,
        Flyer = 7
    }

    public enum HeroRarity { Rare = 2, Epic = 3, Legend = 4 }

    /// <summary>20 位可招募战棋英雄（枚举值固定作为存档下标）。</summary>
    public enum HeroId
    {
        // 稀有 (蓝 · 6)
        Ray = 0,        // 雷恩 · 剑士
        Hill = 1,       // 希尔 · 弓手
        Gron = 2,       // 格隆 · 盾卫
        Mir = 3,        // 弥尔 · 祭司
        Torun = 4,      // 托伦 · 轻骑
        Linyu = 5,      // 林羽 · 飞骑

        // 史诗 (紫 · 8)
        Lance = 6,      // 岚骑 · 铁骑
        Aoli = 7,       // 奥莉 · 火法
        Floe = 8,       // 芙洛 · 冰法
        Luoling = 9,    // 洛铃 · 控弓
        Kelan = 10,     // 珂兰 · 重盾
        Qingxian = 11,  // 青弦 · 伶人
        Yuan = 12,      // 阿鸢 · 苍穹飞骑
        Baron = 13,     // 巴隆 · 狂锤剑士

        // 传说 (橙 · 6)
        Rosa = 14,      // 罗莎 · 圣裁统帅
        Ailin = 15,     // 艾琳 · 星穹神射
        Caesar = 16,    // 凯撒 · 龙血重骑
        Vera = 17,      // 维拉 · 元素魔导
        Sera = 18,      // 塞拉 · 圣盾女武神
        Luna = 19       // 露娜 · 月咏圣女
    }

    /// <summary>32 种奇幻魔物、精英与 8 章守关首领。</summary>
    public enum EnemyId
    {
        // 普通魔物 (20)
        Slime = 0,
        Spore = 1,
        Wolf = 2,
        Turtle = 3,
        Panther = 4,
        Dartbug = 5,
        Vine = 6,
        Gargoyle = 7,
        Ballista = 8,
        Gator = 9,
        Bat = 10,
        Wyrm = 11,
        Magma = 12,
        Cultist = 13,
        Gorecrow = 14,
        Bonepup = 15,
        Misthoof = 16,
        Bellshell = 17,
        Silverheron = 18,
        Hushshell = 19,

        // 章节精英 (4)
        EliteBoar = 20,
        EliteEnt = 21,
        EliteRam = 22,
        EliteDrake = 23,

        // 8 章守关首领 (8)
        BossBloodfang = 24,
        BossMossking = 25,
        BossCastellan = 26,
        BossMirequeen = 27,
        BossDrakelord = 28,
        BossRitespeaker = 29,
        BossMistlord = 30,
        BossAfterbell = 31
    }

    /// <summary>12 种确定性单动词战棋地形。</summary>
    public enum TerrainId
    {
        Plain = 0,      // 平原：无修正，直接透出章节俯视底图
        High = 1,       // 高地：造成伤害 +25%
        Forest = 2,     // 森林：受到伤害 -25%（遇火转化为燃烧格）
        River = 3,      // 河流：移动消耗 2，造成伤害 -20%
        Wall = 4,       // 城墙：不可通行、阻断远程视线、可作为击退撞墙桩
        Swamp = 5,      // 沼泽：移动消耗 2，轮到行动时损失 6% 最大生命
        Abyss = 6,      // 绝壁：地面不可通行（飞骑可越），不挡远程，可触发撞崖崩裂
        Blood = 7,      // 圣泉血池：轮到行动时回复 8% 最大生命
        Mist = 8,       // 浓雾：阻断超过 1 格的远程瞄准
        Hush = 9,       // 静域：站在其上无法施放小技能（普攻与奥义不受限）
        Burning = 10,   // 燃烧：轮到行动时损失 10% 最大生命，持续 2 轮后化为平地
        Lever = 11,     // 机关：任意我方踩上后永久开启全场闭合闸门
        GateClosed = 12 // 闭合闸门：等同城墙，机关触发后开启为平地
    }

    public enum ElementKind { Physical = 0, Fire = 1, Frost = 2, Venom = 3, Holy = 4 }

    public enum SkillShape
    {
        Single = 0,       // 单体目标
        Cross5 = 1,       // 目标中心十字 5 格
        Around8 = 2,      // 自身周围 8 格旋风/霜环
        LinePierce = 3,   // 直线贯穿 3~4 格
        RowSweep = 4,     // 横排 3 格扫击
        LowestAlly = 5,   // 生命比例最低的友军（或周围友军）
        HighestAlly = 6,  // 攻击力最高的另一名友军（再舞等）
        GlobalAllies = 7, // 全场友军
        GlobalFoes = 8    // 全场敌军
    }

    public enum StatusKind
    {
        AtkUp = 0,
        AtkDown = 1,
        SpdUp = 2,
        SpdDown = 3,
        Guard = 4,      // 比例减伤
        Burn = 5,       // 灼烧持续伤害
        Poison = 6,     // 中毒持续伤害
        Bleed = 7,      // 流血持续伤害
        Freeze = 8,     // 冰冻/眩晕：跳过下一次出手
        ArmorBreak = 9  // 破甲：受到伤害增加 25%
    }

    /// <summary>局内五大棋盘流派共鸣（集齐 2 / 4 枚同流派纹章激活全局战棋被动）。</summary>
    public enum SynergyKind
    {
        VanguardCharge = 0, // 破阵冲锋：移动增伤与撞墙眩晕崩裂强化
        FlankPack = 1,      // 夹击猎群：夹击与同袍协战强化，击杀回能提速
        IronBastion = 2,    // 铁壁圣盾：森林与护卫减伤强化，开局全军护盾与反伤
        ElementalCataclysm = 3, // 元素灾变：灼烧/中毒/冰冻持续伤害提高，引燃扩散
        StarlightEncore = 4 // 星辉再动：初始奥义能量提高，施放奥义缩减全队战技冷却
    }

    public enum PotionId
    {
        HealFlask = 0,  // 圣愈药剂：全队回复 35% 最大生命并清除负面状态
        WarHorn = 1,    // 狂战号角：全队攻击 +28%、速度 +3，持续 2 轮
        FrostBomb = 2,  // 霜缚冰瓶：全体敌军速度 -3 并附带破甲 2 轮
        AegisOrder = 3  // 圣盾敕令：全队获得 28% 最大生命护盾与 25% 减伤 2 轮
    }

    public enum NodeKind
    {
        Battle = 0,
        Elite = 1,
        CampShop = 2,
        SpringEvent = 3,
        Boss = 4
    }

    public enum Difficulty { Normal = 0, Elite = 1, Nightmare = 2 }

    public enum BattleMode { Campaign = 0, Endless = 1, Hunt = 2, BossRush = 3 }

    /// <summary>6 部位军团共享战备。</summary>
    public enum EquipSlot
    {
        Sword = 0,  // 圣剑：攻击 + 暴击
        Shield = 1, // 塔盾：生命 + 护甲
        Boots = 2,  // 疾风战靴：生命 + 先攻速度
        Ring = 3,   // 纹章徽戒：攻击 + 暴伤
        Helm = 4,   // 统帅战盔：生命 + 护卫减伤
        Cloak = 5   // 秘林披风：攻击 + 地形精通
    }

    /// <summary>24 孔纹章圣印词条类型（全战棋专属机制乘区）。</summary>
    public enum SealStat
    {
        AtkPct = 0,        // 全军攻击百分比
        HpPct = 1,         // 全军生命百分比
        HighGroundDmg = 2, // 高地增伤加成
        ForestMitigate = 3,// 森林与掩体减伤加成
        ChargePerCell = 4, // 骑兵/突进每移动 1 格额外增伤
        FlankDmg = 5,      // 夹击与协战增伤
        InitEnergy = 6,    // 开局初始奥义能量
        KillHealPct = 7,   // 击杀回复最大生命百分比
        BossDmg = 8,       // 对精英与首领增伤
        CritRate = 9       // 全军暴击率
    }

    /// <summary>誓约战旗词条类型。</summary>
    public enum BannerStat
    {
        AllAtkPct = 0,
        AllHpPct = 1,
        CritDmg = 2,
        CounterBonus = 3,
        SkillDmg = 4,
        UltDmg = 5,
        DamageReduce = 6
    }

    /// <summary>皇家战术学院 8 项永久军团科技。</summary>
    public enum TechKind
    {
        DeployCap = 0,      // 军团扩编：最大上阵人数 3 → 4 → 5 → 6
        StartTickets = 1,   // 沙盘先机：每章开局赠送随机地形券
        CounterMastery = 2, // 兵种克制：三角克制增伤额外提高
        FlankMastery = 3,   // 包夹战术：夹击与同袍协战伤害提高
        MarchSpeed = 4,     // 疾行先攻：我方全员先攻速度提高
        CampFund = 5,       // 军需后勤：每章开局初始营地金币增加
        EmblemCharge = 6,   // 纹章充能：我方全员开局初始奥义能量增加
        PatrolYield = 7     // 王城巡逻：离线挂机巡逻魂晶与金币产出提高
    }

    public enum BattlePhase
    {
        Deploy = 0,
        Combat = 1,
        Victory = 2,
        Defeat = 3
    }

    public enum SrpgEventType
    {
        TurnStart = 0,
        MoveStep = 1,
        BasicAttack = 2,
        SkillCast = 3,
        UltCast = 4,
        AssistAttack = 5,
        ShieldCover = 6,
        DamageHit = 7,
        Heal = 8,
        StatusNote = 9,
        PushSlide = 10,
        WallCollision = 11,
        TerrainChange = 12,
        GateOpened = 13,
        EncoreTurn = 14,
        PotionUsed = 15,
        FocusChanged = 16,
        BannerRescue = 17,
        UnitDeath = 18,
        WaveSpawn = 19,
        BattleEnded = 20
    }

    /// <summary>战棋表现层消费的完整因果事件，支持流畅跃步走格、突刺顿帧、护卫挡刀、撞墙崩裂与奥义演出。</summary>
    public sealed class SrpgEvent
    {
        public SrpgEventType Type;
        public string ActorUid;
        public string TargetUid;
        public string HelperUid;
        public Cell From;
        public Cell To;
        public List<Cell> AreaCells;
        public int Value;
        public int HpAfter;
        public int ShieldAfter;
        public bool IsCrit;
        public bool IsFlank;
        public bool IsCounter;
        public bool IsWeakCounter;
        public string Label;
        public string Note;
        public ElementKind Element;
        public TerrainId TerrainFrom;
        public TerrainId TerrainTo;
    }
}
