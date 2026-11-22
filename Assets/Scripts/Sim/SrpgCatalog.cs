using System;
using System.Collections.Generic;

namespace Wujin.Sim
{
    public sealed class TerrainSpec
    {
        public TerrainId Id;
        public string Name;
        public string Art;
        public int MoveCost;
        public bool Passable;
        public bool FlyerPassable;
        public bool BlocksSight;
        public bool BlocksSkill;
        public string Badge;
        public string Desc;
    }

    public sealed class HeroDef
    {
        public HeroId Id;
        public string Name;
        public string Title;
        public string Art;
        public HeroRarity Rarity;
        public UnitClass Class;

        public int BaseHp;
        public int BaseAtk;
        public int BaseDef;
        public int BaseSpd;
        public int BaseMov;
        public int BaseRng;
        public float BaseCrit;

        public string SkillName;
        public string SkillIcon;
        public string SkillSfx;
        public int SkillCd;
        public SkillShape SkillShape;
        public float SkillCoef;
        public ElementKind Element;
        public int SkillKnock;
        public StatusKind? SkillStatus;
        public int StatusRounds;
        public string SkillDesc;

        public string UltName;
        public string UltIcon;
        public SkillShape UltShape;
        public float UltCoef;
        public int UltKnock;
        public StatusKind? UltStatus;
        public string UltDesc;

        public string[] StarDescs;
        public string[] TalentNames;
        public string[] TalentDescs;
    }

    public sealed class EnemyDef
    {
        public EnemyId Id;
        public string Name;
        public string Title;
        public string Art;
        public UnitClass Class;
        public bool IsElite;
        public bool IsBoss;
        public bool IsFlying;

        public int BaseHp;
        public int BaseAtk;
        public int BaseDef;
        public int BaseSpd;
        public int BaseMov;
        public int BaseRng;
        public float PhysResist; // 严格 <= 0.45f
        public float MagResist;  // 严格 <= 0.45f

        public string SkillName;
        public int SkillCd;
        public SkillShape SkillShape;
        public float SkillCoef;
        public ElementKind Element;
        public int SkillKnock;
        public StatusKind? SkillStatus;
        public string Desc;
    }

    public sealed class RunModDef
    {
        public string Id;
        public string Name;
        public string Icon;
        public HeroRarity Rarity;
        public SynergyKind Synergy;
        public HeroId? ExclusiveHero;
        public float SkillDmgAdd;
        public float BasicDmgAdd;
        public float CritAdd;
        public int ExtraKnock;
        public int CdReduce;
        public float Lifesteal;
        public StatusKind? ExtraStatus;
        public bool ExpandShape;
        public string Desc;
    }

    public sealed class PotionDef
    {
        public PotionId Id;
        public string Name;
        public string Icon;
        public int ShopPrice;
        public string Desc;
    }

    public struct EnemySpawn
    {
        public EnemyId Enemy;
        public int X;
        public int Y;
        public EnemySpawn(EnemyId e, int x, int y) { Enemy = e; X = x; Y = y; }
    }

    public struct TerrainTile
    {
        public TerrainId Kind;
        public int X;
        public int Y;
        public TerrainTile(TerrainId k, int x, int y) { Kind = k; X = x; Y = y; }
    }

    public sealed class StageBlueprint
    {
        public string Name;
        public int Width;
        public int Height;
        public int DeployRows;
        public TerrainTile[] Terrains;
        public EnemySpawn[] Enemies;
        public int GoldReward;
    }

    public sealed class ChapterNodeDef
    {
        public NodeKind Kind;
        public string Name;
        public StageBlueprint Stage;
        public float NodeScale = 1f;
    }

    public sealed class ChapterDef
    {
        public int Index; // 1..8
        public string Id;
        public string Name;
        public string Subtitle;
        public string BattleBg;
        public string ThemeHex;
        public string GroundHex;
        public int MaxDeathsForStar;
        public int MaxRoundsForStar;
        public int FirstClearSoul;
        public int FirstClearGem;
        public HeroId? UnlockHero;
        public TerrainId[] ShopTerrains;
        public ChapterNodeDef[] Nodes;
    }

    public static class SrpgCatalog
    {
        public const int HeroCount = 20;
        public const int EnemyCount = 32;
        public const int ChapterCount = 8;

        public static readonly TerrainSpec[] Terrains = BuildTerrains();
        public static readonly HeroDef[] Heroes = BuildHeroes();
        public static readonly EnemyDef[] Enemies = BuildEnemies();
        public static readonly RunModDef[] RunMods = BuildRunMods();
        public static readonly PotionDef[] Potions = BuildPotions();
        public static readonly ChapterDef[] Chapters = BuildChapters();

        public static TerrainSpec Terrain(TerrainId id) => Terrains[(int)id];
        public static HeroDef Hero(HeroId id) => Heroes[(int)id];
        public static EnemyDef Enemy(EnemyId id) => Enemies[(int)id];
        public static PotionDef Potion(PotionId id) => Potions[(int)id];
        public static ChapterDef Chapter(int index1Based)
            => Chapters[Math.Max(0, Math.Min(Chapters.Length - 1, index1Based - 1))];

        public static RunModDef FindMod(string id)
        {
            for (int i = 0; i < RunMods.Length; i++)
                if (RunMods[i].Id == id) return RunMods[i];
            return RunMods[0];
        }

        public static string ClassName(UnitClass c)
        {
            switch (c)
            {
                case UnitClass.Sword: return "剑士";
                case UnitClass.Bow: return "弓手";
                case UnitClass.Shield: return "盾卫";
                case UnitClass.Cavalry: return "骑兵";
                case UnitClass.Mage: return "法师";
                case UnitClass.Healer: return "祭司";
                case UnitClass.Bard: return "伶人";
                case UnitClass.Flyer: return "飞骑";
                default: return "战士";
            }
        }

        public static string SynergyName(SynergyKind s)
        {
            switch (s)
            {
                case SynergyKind.VanguardCharge: return "破阵冲锋";
                case SynergyKind.FlankPack: return "夹击猎群";
                case SynergyKind.IronBastion: return "铁壁圣盾";
                case SynergyKind.ElementalCataclysm: return "元素灾变";
                case SynergyKind.StarlightEncore: return "星辉再动";
                default: return "纹章共鸣";
            }
        }

        public static string SynergyDesc(SynergyKind s)
        {
            switch (s)
            {
                case SynergyKind.VanguardCharge:
                    return "(2) 每移动1格增伤+6%，撞墙伤害+35%\n(4) 每移动1格增伤+12%，撞墙必冰冻眩晕1回合";
                case SynergyKind.FlankPack:
                    return "(2) 夹击与协战伤害+25%，暴击率+10%\n(4) 夹击与协战伤害+55%，击杀回复25点奥义能量";
                case SynergyKind.IronBastion:
                    return "(2) 开局全队获18%最大生命护盾，森林/护卫减伤+10%\n(4) 开局获35%护盾，近战受击反弹30%伤害";
                case SynergyKind.ElementalCataclysm:
                    return "(2) 元素技能与持续伤害+25%\n(4) 元素技能伤害+50%，命中额外施加灼烧或破甲";
                case SynergyKind.StarlightEncore:
                    return "(2) 全员开局奥义能量+25\n(4) 开局能量+45，任意友军施放奥义使全队战技CD-1";
                default:
                    return "";
            }
        }

        static TerrainSpec[] BuildTerrains() => new[]
        {
            new TerrainSpec { Id = TerrainId.Plain, Name = "平原", Art = "", MoveCost = 1, Passable = true, FlyerPassable = true, Badge = "", Desc = "开阔平地，通行无消耗。" },
            new TerrainSpec { Id = TerrainId.High, Name = "高地", Art = "ter_high", MoveCost = 1, Passable = true, FlyerPassable = true, Badge = "攻+25%", Desc = "居高临下，站立其上造成的所有伤害 +25%。" },
            new TerrainSpec { Id = TerrainId.Forest, Name = "森林", Art = "ter_forest", MoveCost = 1, Passable = true, FlyerPassable = true, Badge = "承-25%", Desc = "树冠掩护受到的伤害 -25%；遇火焰技能会被点燃成燃烧格。" },
            new TerrainSpec { Id = TerrainId.River, Name = "河流", Art = "ter_river", MoveCost = 2, Passable = true, FlyerPassable = true, Badge = "攻-20%", Desc = "涉水行军移动消耗 2 点，站在水中造成伤害 -20%（飞骑不受限）。" },
            new TerrainSpec { Id = TerrainId.Wall, Name = "城墙", Art = "ter_wall", MoveCost = 99, Passable = false, FlyerPassable = true, BlocksSight = true, Badge = "阻挡", Desc = "阻挡地面通行与远程箭矢视线；击退敌人撞墙触发崩裂伤害与眩晕。" },
            new TerrainSpec { Id = TerrainId.Swamp, Name = "毒沼", Art = "ter_swamp", MoveCost = 2, Passable = true, FlyerPassable = true, Badge = "毒伤", Desc = "泥泞消耗 2 点移动，地面单位轮到行动时损失 6% 最大生命。" },
            new TerrainSpec { Id = TerrainId.Abyss, Name = "绝壁", Art = "ter_abyss", MoveCost = 99, Passable = false, FlyerPassable = true, Badge = "深渊", Desc = "地面不可通行（飞骑可越），不挡远程射击，击退撞崖触发额外崩裂。" },
            new TerrainSpec { Id = TerrainId.Blood, Name = "血池", Art = "ter_blood", MoveCost = 1, Passable = true, FlyerPassable = true, Badge = "回血", Desc = "古老圣泉，站立其上的单位每次行动回复 8% 最大生命。" },
            new TerrainSpec { Id = TerrainId.Mist, Name = "浓雾", Art = "ter_mist", MoveCost = 1, Passable = true, FlyerPassable = true, BlocksSight = true, Badge = "障目", Desc = "迷雾遮蔽视线，阻断超过 1 格的远程攻击瞄准。" },
            new TerrainSpec { Id = TerrainId.Hush, Name = "静域", Art = "ter_hush", MoveCost = 1, Passable = true, FlyerPassable = true, BlocksSkill = true, Badge = "禁招", Desc = "静默法阵，站立其上时无法释放常规冷却战技（普攻与奥义可用）。" },
            new TerrainSpec { Id = TerrainId.Burning, Name = "燃烧", Art = "ter_burning", MoveCost = 1, Passable = true, FlyerPassable = true, Badge = "灼烧", Desc = "烈焰林地，地面单位行动时损失 10% 最大生命，持续 2 轮后化为平地。" },
            new TerrainSpec { Id = TerrainId.Lever, Name = "机关", Art = "ter_lever", MoveCost = 1, Passable = true, FlyerPassable = true, Badge = "开闸", Desc = "我方单位踏上后立即拉动机关，永久开启本关全部闭合闸门。" },
            new TerrainSpec { Id = TerrainId.GateClosed, Name = "闸门", Art = "ter_gate", MoveCost = 99, Passable = false, FlyerPassable = true, BlocksSight = true, Badge = "锁闭", Desc = "坚固铁闸，阻挡通行与视线，需踩踏机关开启。" },
        };

        static HeroDef[] BuildHeroes() => new[]
        {
            // ==================== 稀有 (6) ====================
            new HeroDef
            {
                Id = HeroId.Ray, Name = "雷恩", Title = "苍蓝剑卫", Art = "hero_ray", Rarity = HeroRarity.Rare, Class = UnitClass.Sword,
                BaseHp = 320, BaseAtk = 64, BaseDef = 18, BaseSpd = 11, BaseMov = 3, BaseRng = 1, BaseCrit = 0.10f,
                SkillName = "旋风斩", SkillIcon = "ic_eq_sword", SkillSfx = "sfx_skill_whirl", SkillCd = 2, SkillShape = SkillShape.Around8, SkillCoef = 1.35f, Element = ElementKind.Physical,
                SkillStatus = StatusKind.Bleed, StatusRounds = 2, SkillDesc = "挥舞巨剑横扫周围8格敌军，造成135%伤害并附加2回合流血。",
                UltName = "苍星剑阵", UltIcon = "emblem_ic_bloodblade", UltShape = SkillShape.Cross5, UltCoef = 2.45f, UltKnock = 1, UltStatus = StatusKind.ArmorBreak,
                UltDesc = "召唤圣剑轰击目标十字5格，造成245%伤害、击退1格并破甲。",
                StarDescs = new[] { "解锁招牌战技「旋风斩」", "旋风斩伤害系数提升至155%", "夹击敌军时自身暴击率额外+20%", "苍星剑阵伤害提升30%并回复25%生命", "击杀敌军后立即回复35点奥义能量" },
                TalentNames = new[] { "重剑磨砺", "苍蓝战意", "破阵回旋", "无双剑心" },
                TalentDescs = new[] { "基础攻击与生命 +10%", "开局初始奥义能量 +20", "旋风斩命中2名以上敌人时自身减伤25%", "对生命低于50%的目标伤害 +25%" }
            },
            new HeroDef
            {
                Id = HeroId.Hill, Name = "希尔", Title = "翠风游侠", Art = "hero_hill", Rarity = HeroRarity.Rare, Class = UnitClass.Bow,
                BaseHp = 225, BaseAtk = 72, BaseDef = 10, BaseSpd = 14, BaseMov = 3, BaseRng = 3, BaseCrit = 0.15f,
                SkillName = "穿透箭", SkillIcon = "emblem_ic_windbow", SkillSfx = "sfx_skill_pierce", SkillCd = 2, SkillShape = SkillShape.LinePierce, SkillCoef = 1.42f, Element = ElementKind.Physical,
                SkillDesc = "射出疾风利箭贯穿直线3格敌军，造成142%物理伤害。",
                UltName = "翠林万箭雨", UltIcon = "emblem_ic_windboots", UltShape = SkillShape.Cross5, UltCoef = 2.30f, UltStatus = StatusKind.SpdDown,
                UltDesc = "向目标区域倾泻箭雨，对十字5格造成230%伤害并降低速度。",
                StarDescs = new[] { "解锁「穿透箭」", "站在高地或森林时暴击率+15%", "解锁【同袍协战】：友军近战命中射程内敌人时追射1箭", "万箭雨范围与暴伤提升25%", "同袍协战伤害提升至65%攻击力" },
                TalentNames = new[] { "鹰眼校准", "风羽轻弓", "穿云劲矢", "林地猎神" },
                TalentDescs = new[] { "暴击率 +8%", "先攻速度 +2", "穿透箭每多命中1人伤害 +15%", "高地增伤效果额外 +15%" }
            },
            new HeroDef
            {
                Id = HeroId.Gron, Name = "格隆", Title = "圣十字盾卫", Art = "hero_gron", Rarity = HeroRarity.Rare, Class = UnitClass.Shield,
                BaseHp = 460, BaseAtk = 46, BaseDef = 30, BaseSpd = 8, BaseMov = 2, BaseRng = 1, BaseCrit = 0.05f,
                SkillName = "震地盾击", SkillIcon = "ic_eq_shield", SkillSfx = "sfx_skill_bash", SkillCd = 2, SkillShape = SkillShape.Single, SkillCoef = 1.45f, Element = ElementKind.Physical,
                SkillKnock = 1, SkillStatus = StatusKind.AtkDown, StatusRounds = 2, SkillDesc = "猛砸单体敌军造成145%伤害，将其击退1格并削弱攻击。",
                UltName = "不灭圣十字", UltIcon = "emblem_ic_sunshield", UltShape = SkillShape.GlobalAllies, UltCoef = 0.32f, UltStatus = StatusKind.Guard,
                UltDesc = "全军套上相当于格隆32%最大生命的护盾，并获得2回合30%减伤。",
                StarDescs = new[] { "十字邻格友军遇近战时自动触发【护卫援护】", "护卫挡刀时自身额外减伤提升至40%", "震地盾击击退距离提升至2格，更容易触发撞墙", "不灭圣十字护盾量提升至45%", "每轮首次护卫挡刀后反击目标100%伤害" },
                TalentNames = new[] { "厚重塔盾", "钢铁壁垒", "不动如山", "圣堂守护" },
                TalentDescs = new[] { "最大生命 +15%", "护甲 +20%", "开局自身自带20%最大生命护盾", "邻格友军受到的范围伤害降低15%" }
            },
            new HeroDef
            {
                Id = HeroId.Mir, Name = "弥尔", Title = "晨曦司祭", Art = "hero_mir", Rarity = HeroRarity.Rare, Class = UnitClass.Healer,
                BaseHp = 260, BaseAtk = 58, BaseDef = 14, BaseSpd = 10, BaseMov = 3, BaseRng = 2, BaseCrit = 0.06f,
                SkillName = "圣光祈愈", SkillIcon = "emblem_ic_chalice", SkillSfx = "sfx_skill_heal_touch", SkillCd = 2, SkillShape = SkillShape.LowestAlly, SkillCoef = 1.65f, Element = ElementKind.Holy,
                SkillStatus = StatusKind.AtkUp, StatusRounds = 2, SkillDesc = "为生命最低的友军回复165%攻击力的生命，并提升其攻击2回合。",
                UltName = "晨曦圣咏", UltIcon = "emblem_ic_sunshield", UltShape = SkillShape.GlobalAllies, UltCoef = 1.85f, UltStatus = StatusKind.Guard,
                UltDesc = "沐浴全场友军，全员回复185%攻击力生命、净除减益并获减伤。",
                StarDescs = new[] { "普攻与祈愈附带温暖微光", "圣光祈愈同时为目标套上15%生命护盾", "每轮结束自动为周围十字友军微回10%生命", "晨曦圣咏治疗量提升30%并为全队+15能量", "首次有友军濒死时自动降下圣光免死1次" },
                TalentNames = new[] { "虔诚祝福", "圣耀权杖", "净世甘霖", "太阳神恩" },
                TalentDescs = new[] { "治疗效果 +15%", "最大生命与攻击 +10%", "圣光祈愈冷却上限优化，溢出一半转护盾", "全队处于血池或护盾下攻击 +15%" }
            },
            new HeroDef
            {
                Id = HeroId.Torun, Name = "托伦", Title = "铜鬃轻骑", Art = "hero_torun", Rarity = HeroRarity.Rare, Class = UnitClass.Cavalry,
                BaseHp = 305, BaseAtk = 66, BaseDef = 16, BaseSpd = 13, BaseMov = 4, BaseRng = 1, BaseCrit = 0.12f,
                SkillName = "野猪突刺", SkillIcon = "emblem_ic_firelance", SkillSfx = "sfx_skill_lance_thrust", SkillCd = 2, SkillShape = SkillShape.Single, SkillCoef = 1.50f, Element = ElementKind.Physical,
                SkillKnock = 1, SkillDesc = "策马猛冲单体敌军造成150%伤害并击退1格，吃满骑兵移动冲锋加成。",
                UltName = "奔雷踏阵", UltIcon = "emblem_ic_hammer", UltShape = SkillShape.LinePierce, UltCoef = 2.35f, UltKnock = 1, UltStatus = StatusKind.Freeze,
                UltDesc = "铁蹄贯穿前方直线敌军造成235%伤害并震晕首名目标。",
                StarDescs = new[] { "每移动1格本回伤害+8%", "冲锋每格加成提升至+12%", "击退撞墙崩裂伤害提升50%", "奔雷踏阵暴击率+25%", "首回合移动力额外 +1" },
                TalentNames = new[] { "轻骑马术", "獠牙枪尖", "破围疾驰", "荒原先锋" },
                TalentDescs = new[] { "先攻速度 +2", "攻击力 +12%", "对弓手与法师伤害额外 +20%", "每场战斗首次冲锋必定暴击" }
            },
            new HeroDef
            {
                Id = HeroId.Linyu, Name = "林羽", Title = "白鸮飞骑", Art = "hero_linyu", Rarity = HeroRarity.Rare, Class = UnitClass.Flyer,
                BaseHp = 265, BaseAtk = 68, BaseDef = 13, BaseSpd = 15, BaseMov = 4, BaseRng = 1, BaseCrit = 0.14f,
                SkillName = "疾风掠袭", SkillIcon = "emblem_ic_windboots", SkillSfx = "sfx_skill_swoop", SkillCd = 2, SkillShape = SkillShape.Single, SkillCoef = 1.55f, Element = ElementKind.Physical,
                SkillStatus = StatusKind.SpdUp, StatusRounds = 2, SkillDesc = "无视地形俯冲敌军后排，造成155%伤害并提升自身速度。",
                UltName = "白鸮风暴", UltIcon = "emblem_ic_daggers", UltShape = SkillShape.Around8, UltCoef = 2.25f, UltKnock = 1,
                UltDesc = "振翼卷起羽刃风暴，对周围8格造成225%伤害并吹退1格。",
                StarDescs = new[] { "飞骑无视河流/城墙/绝壁阻挡", "攻击远程敌军时伤害+20%", "闪避地面陷阱与毒沼燃烧扣血", "白鸮风暴命中后获30%减伤护盾", "击杀后排单位立即刷新疾风掠袭冷却" },
                TalentNames = new[] { "乘风展翼", "锐羽标枪", "高空侦察", "苍穹猎手" },
                TalentDescs = new[] { "先攻速度 +3", "暴击率 +10%", "夹击加成翻倍", "对无护甲后排暴伤 +35%" }
            },

            // ==================== 史诗 (8) ====================
            new HeroDef
            {
                Id = HeroId.Lance, Name = "岚骑", Title = "耀金枪骑", Art = "hero_lance", Rarity = HeroRarity.Epic, Class = UnitClass.Cavalry,
                BaseHp = 355, BaseAtk = 76, BaseDef = 20, BaseSpd = 14, BaseMov = 4, BaseRng = 1, BaseCrit = 0.15f,
                SkillName = "螺旋破阵枪", SkillIcon = "emblem_ic_firelance", SkillSfx = "sfx_skill_lance_thrust", SkillCd = 2, SkillShape = SkillShape.LinePierce, SkillCoef = 1.58f, Element = ElementKind.Physical,
                SkillKnock = 1, SkillStatus = StatusKind.ArmorBreak, StatusRounds = 2, SkillDesc = "白马银枪贯穿直线3格，造成158%伤害、击退1格并施加破甲。",
                UltName = "黄金狮王冲锋", UltIcon = "ic_eq_helm", UltShape = SkillShape.Cross5, UltCoef = 2.65f, UltKnock = 2,
                UltDesc = "化作金色流光轰击十字区域，造成265%伤害并强力击退2格。",
                StarDescs = new[] { "冲锋贯穿直线并破甲", "每移动1格技能伤害额外+10%", "攻击破甲目标时吸血25%", "黄金狮王冲锋撞墙伤害翻倍", "开局自带40点奥义能量与先攻+3" },
                TalentNames = new[] { "皇家骑术", "螺旋枪芒", "耀金铁蹄", "破军枪神" },
                TalentDescs = new[] { "攻击与生命 +12%", "克制剑士倍率额外 +20%", "释放战技后获得20%最大生命护盾", "本回合移动≥3格时暴击率 +30%" }
            },
            new HeroDef
            {
                Id = HeroId.Aoli, Name = "奥莉", Title = "赤炎魔女", Art = "hero_aoli", Rarity = HeroRarity.Epic, Class = UnitClass.Mage,
                BaseHp = 240, BaseAtk = 84, BaseDef = 11, BaseSpd = 12, BaseMov = 3, BaseRng = 3, BaseCrit = 0.14f,
                SkillName = "红莲炎爆", SkillIcon = "emblem_ic_fireball", SkillSfx = "sfx_skill_ember", SkillCd = 2, SkillShape = SkillShape.Cross5, SkillCoef = 1.48f, Element = ElementKind.Fire,
                SkillStatus = StatusKind.Burn, StatusRounds = 2, SkillDesc = "轰炸目标十字5格造成148%火伤与灼烧，并直接点燃范围内森林格！",
                UltName = "日冕天火流星", UltIcon = "emblem_ic_tome", UltShape = SkillShape.GlobalFoes, UltCoef = 2.15f, UltStatus = StatusKind.Burn,
                UltDesc = "召唤天火席卷全场敌军，造成215%火焰伤害并引燃全部森林掩体。",
                StarDescs = new[] { "红莲炎爆可点燃森林化作火海", "对重甲盾卫与灼烧目标伤害+25%", "敌军在燃烧格或灼烧下阵亡时奥莉回能+20", "天火流星系数提升至250%", "每轮首次施法暴伤 +45%" },
                TalentNames = new[] { "星火魔典", "烈焰侵蚀", "森林纵火", "红莲大魔导" },
                TalentDescs = new[] { "法术攻击 +15%", "灼烧每回合伤害提高35%", "点燃地形时自身攻击永久 +8%（最多3层）", "无视敌方20%法术抗性" }
            },
            new HeroDef
            {
                Id = HeroId.Floe, Name = "芙洛", Title = "凛冬霜语", Art = "hero_floe", Rarity = HeroRarity.Epic, Class = UnitClass.Mage,
                BaseHp = 250, BaseAtk = 80, BaseDef = 13, BaseSpd = 11, BaseMov = 3, BaseRng = 3, BaseCrit = 0.12f,
                SkillName = "极寒霜环", SkillIcon = "emblem_ic_frost", SkillSfx = "sfx_skill_frost_ring", SkillCd = 3, SkillShape = SkillShape.Cross5, SkillCoef = 1.40f, Element = ElementKind.Frost,
                SkillStatus = StatusKind.Freeze, StatusRounds = 1, SkillDesc = "在目标十字5格凝结寒霜，造成140%冰伤，中心目标直接冰冻1回合！",
                UltName = "绝对零度冰封", UltIcon = "icon_potion_draught", UltShape = SkillShape.GlobalFoes, UltCoef = 2.05f, UltStatus = StatusKind.Freeze,
                UltDesc = "冰封整个棋盘，对全体敌军造成205%伤害并高概率冻结行动。",
                StarDescs = new[] { "霜环精准冻结中心强敌", "对减速或冰冻敌军伤害+30%", "极寒霜环冷却缩减至2回合", "绝对零度对精英与首领额外附带破甲", "开局自动对最近敌军挂1层霜缓减速" },
                TalentNames = new[] { "冰晶权杖", "寒霜刺骨", "凛冬屏障", "极北女王" },
                TalentDescs = new[] { "攻击力 +12%", "先攻速度 +2", "自身受到远程伤害 -25%", "冰系技能暴击率 +20%" }
            },
            new HeroDef
            {
                Id = HeroId.Luoling, Name = "洛铃", Title = "月铃咒弓", Art = "hero_luoling", Rarity = HeroRarity.Epic, Class = UnitClass.Bow,
                BaseHp = 255, BaseAtk = 74, BaseDef = 12, BaseSpd = 15, BaseMov = 3, BaseRng = 3, BaseCrit = 0.16f,
                SkillName = "破甲咒矢", SkillIcon = "emblem_ic_windbow", SkillSfx = "sfx_skill_hex_mark", SkillCd = 2, SkillShape = SkillShape.Cross5, SkillCoef = 1.32f, Element = ElementKind.Venom,
                SkillStatus = StatusKind.ArmorBreak, StatusRounds = 2, SkillDesc = "射出月铃咒箭波及十字5格，造成132%伤害并全体挂2回合破甲与中毒。",
                UltName = "幽月镇魂铃", UltIcon = "emblem_ic_daggers", UltShape = SkillShape.GlobalFoes, UltCoef = 2.00f, UltStatus = StatusKind.AtkDown,
                UltDesc = "月铃齐鸣震慑全场敌军，造成200%伤害并大幅削弱敌军攻击与护甲。",
                StarDescs = new[] { "群体破甲放大全队输出", "破甲目标受全队攻击时暴击率+15%", "解锁【同袍协战】且协战附带中毒", "幽月镇魂铃额外吸取每名敌人10点能量", "集火目标承受伤害额外 +20%" },
                TalentNames = new[] { "弦月银铃", "蚀骨咒文", "追魂冷箭", "夜猎统领" },
                TalentDescs = new[] { "先攻速度 +3", "中毒持续伤害 +35%", "协战射程覆盖全图集火目标", "全队对破甲敌军伤害 +15%" }
            },
            new HeroDef
            {
                Id = HeroId.Kelan, Name = "珂兰", Title = "铁钟重卫", Art = "hero_kelan", Rarity = HeroRarity.Epic, Class = UnitClass.Shield,
                BaseHp = 520, BaseAtk = 50, BaseDef = 35, BaseSpd = 7, BaseMov = 2, BaseRng = 1, BaseCrit = 0.05f,
                SkillName = "不动盾墙", SkillIcon = "ic_eq_shield", SkillSfx = "sfx_skill_shield_wall", SkillCd = 2, SkillShape = SkillShape.Around8, SkillCoef = 1.25f, Element = ElementKind.Physical,
                SkillKnock = 1, SkillStatus = StatusKind.Guard, StatusRounds = 2, SkillDesc = "古钟轰鸣震退周围8格敌军造成125%伤害，自身与邻格友军减伤35%。",
                UltName = "王城铜墙铁壁", UltIcon = "emblem_ic_sunshield", UltShape = SkillShape.GlobalAllies, UltCoef = 0.40f, UltStatus = StatusKind.Guard,
                UltDesc = "敲响镇城巨钟，全队获得珂兰40%最大生命护盾并震晕近身敌军。",
                StarDescs = new[] { "邻格护卫挡刀并群震周围敌军", "最大生命提升20%，护卫范围扩至周围8格", "受到攻击时回复自身5%生命", "铜墙铁壁护盾存在期间全队免控", "开局直接释放一次无消耗小护盾保护前排" },
                TalentNames = new[] { "玄铁城垛", "古钟回响", "荆棘重甲", "不破要塞" },
                TalentDescs = new[] { "生命与护甲 +15%", "森林与高地上减伤再 +15%", "近战受击反弹35%自身护甲伤害", "友军无人阵亡时全队攻击 +12%" }
            },
            new HeroDef
            {
                Id = HeroId.Qingxian, Name = "青弦", Title = "绯羽伶人", Art = "hero_qingxian", Rarity = HeroRarity.Epic, Class = UnitClass.Bard,
                BaseHp = 265, BaseAtk = 60, BaseDef = 13, BaseSpd = 16, BaseMov = 3, BaseRng = 2, BaseCrit = 0.10f,
                SkillName = "绯羽再舞", SkillIcon = "emblem_ic_harp", SkillSfx = "sfx_skill_encore", SkillCd = 2, SkillShape = SkillShape.HighestAlly, SkillCoef = 1.20f, Element = ElementKind.Holy,
                SkillStatus = StatusKind.AtkUp, StatusRounds = 2, SkillDesc = "奏响霓裳曲，令我方攻击最高的另一名主力【立即再动一回合】并加攻25%！",
                UltName = "百鸟朝凤曲", UltIcon = "ic_potion_rage", UltShape = SkillShape.GlobalAllies, UltCoef = 1.35f, UltStatus = StatusKind.SpdUp,
                UltDesc = "仙乐贯通棋盘，全队立即回复35点奥义能量、攻击与速度大幅提升！",
                StarDescs = new[] { "核心战略神技：赋予主力立刻再动", "被再舞的友军本回合暴击率+25%", "青弦十字邻格友军常驻速度+2", "百鸟朝凤曲额外缩减全队战技1回合CD", "开局首回合绯羽再舞无冷却直接可用" },
                TalentNames = new[] { "翡翠琵琶", "急管繁弦", "绯绸舞步", "天籁知音" },
                TalentDescs = new[] { "先攻速度 +3（抢在主力后立刻再舞）", "最大生命 +15%", "再舞同时为目标回复20%生命", "全队释放奥义伤害 +20%" }
            },
            new HeroDef
            {
                Id = HeroId.Yuan, Name = "阿鸢", Title = "苍穹狮鹫骑", Art = "hero_yuan", Rarity = HeroRarity.Epic, Class = UnitClass.Flyer,
                BaseHp = 325, BaseAtk = 78, BaseDef = 17, BaseSpd = 15, BaseMov = 4, BaseRng = 1, BaseCrit = 0.18f,
                SkillName = "苍穹俯冲", SkillIcon = "emblem_ic_windboots", SkillSfx = "sfx_skill_swoop", SkillCd = 2, SkillShape = SkillShape.Cross5, SkillCoef = 1.52f, Element = ElementKind.Physical,
                SkillKnock = 1, SkillDesc = "狮鹫高空猛扑目标十字区域，造成152%伤害并震散阵型击退1格。",
                UltName = "雷霆裂空戟", UltIcon = "emblem_ic_firelance", UltShape = SkillShape.GlobalFoes, UltCoef = 2.25f, UltStatus = StatusKind.ArmorBreak,
                UltDesc = "狮鹫翱翔天际投下雷戟，轰击全体敌军造成225%伤害并破甲。",
                StarDescs = new[] { "跨墙越河直切敌军后排", "每越过1格障碍或敌军暴伤+20%", "俯冲命中单人时伤害额外提高35%", "雷霆裂空戟对精英/首领必定暴击", "击杀任意敌人后立即获得25%闪护盾并再移2格" },
                TalentNames = new[] { "狮鹫铁翼", "双叉风暴戟", "高空制霸", "苍穹女武" },
                TalentDescs = new[] { "攻击力 +14%", "暴击率 +12%", "无视高地仰攻劣势且自身视为高地", "开局首击伤害 +40%" }
            },
            new HeroDef
            {
                Id = HeroId.Baron, Name = "巴隆", Title = "熔岩狂锤", Art = "hero_baron", Rarity = HeroRarity.Epic, Class = UnitClass.Sword,
                BaseHp = 390, BaseAtk = 80, BaseDef = 22, BaseSpd = 10, BaseMov = 3, BaseRng = 1, BaseCrit = 0.15f,
                SkillName = "裂岩重锤", SkillIcon = "emblem_ic_hammer", SkillSfx = "sfx_skill_bash", SkillCd = 2, SkillShape = SkillShape.RowSweep, SkillCoef = 1.62f, Element = ElementKind.Fire,
                SkillKnock = 2, SkillDesc = "挥动火山巨锤横扫前方3格，造成162%火焰物理伤害并猛烈击退2格！",
                UltName = "大地崩裂击", UltIcon = "emblem_ic_fireball", UltShape = SkillShape.Around8, UltCoef = 2.75f, UltKnock = 2, UltStatus = StatusKind.Freeze,
                UltDesc = "巨锤砸穿棋盘，对周围8格造成275%毁灭伤害，击退撞墙必眩晕。",
                StarDescs = new[] { "2格超强击退，撞墙崩裂制造机", "触发撞墙崩裂时伤害翻倍", "生命每降低10%，自身攻击提升6%", "大地崩裂击附带30%吸血", "濒死时触发狂怒，恢复40%生命并满能量（每战1次）" },
                TalentNames = new[] { "蛮族血统", "火山重铁", "碎墙巨力", "狂战霸主" },
                TalentDescs = new[] { "生命与攻击 +12%", "击退碰撞伤害 +45%", "攻击带护盾或盾卫目标伤害 +35%", "暴击伤害 +40%" }
            },

            // ==================== 传说 (6) ====================
            new HeroDef
            {
                Id = HeroId.Rosa, Name = "罗莎", Title = "纹章圣裁统帅", Art = "hero_rosa", Rarity = HeroRarity.Legend, Class = UnitClass.Sword,
                BaseHp = 430, BaseAtk = 96, BaseDef = 26, BaseSpd = 14, BaseMov = 3, BaseRng = 1, BaseCrit = 0.20f,
                SkillName = "圣翼十字斩", SkillIcon = "ic_eq_sword", SkillSfx = "sfx_emblem_awaken", SkillCd = 2, SkillShape = SkillShape.Cross5, SkillCoef = 1.72f, Element = ElementKind.Holy,
                SkillStatus = StatusKind.ArmorBreak, StatusRounds = 2, SkillDesc = "圣剑挥出耀金十字剑芒，对十字5格造成172%神圣伤害并施加破甲，同时鼓舞全军。",
                UltName = "无尽纹章·圣裁", UltIcon = "emblem_ic_sunshield", UltShape = SkillShape.GlobalFoes, UltCoef = 2.85f, UltKnock = 1, UltStatus = StatusKind.ArmorBreak,
                UltDesc = "展开统帅圣域裁决全图敌军，造成285%神圣伤害，并为全体友军提升25%攻击！",
                StarDescs = new[] { "统帅光环：在场时全队造成伤害+12%", "圣翼十字斩额外为自身与邻格友军回血15%", "友军触发夹击时罗莎自动降下一道圣光追击", "无尽纹章·圣裁伤害提升至330%且开局自带50能量", "每场战斗首次释放奥义后立即获得额外行动回合！" },
                TalentNames = new[] { "王女誓约", "破晓圣剑", "纹章共鸣", "不朽统帅" },
                TalentDescs = new[] { "全属性 +12%", "全队克制增伤额外 +15%", "暴击率 +15%，暴伤 +30%", "在场时全军承伤降低 15%" }
            },
            new HeroDef
            {
                Id = HeroId.Ailin, Name = "艾琳", Title = "星穹神射", Art = "hero_ailin", Rarity = HeroRarity.Legend, Class = UnitClass.Bow,
                BaseHp = 300, BaseAtk = 104, BaseDef = 15, BaseSpd = 16, BaseMov = 3, BaseRng = 4, BaseCrit = 0.24f,
                SkillName = "星陨贯日箭", SkillIcon = "emblem_ic_windbow", SkillSfx = "sfx_skill_pierce", SkillCd = 2, SkillShape = SkillShape.LinePierce, SkillCoef = 1.80f, Element = ElementKind.Holy,
                SkillDesc = "4格超远射程无视城墙遮挡！射出星光神箭贯穿整列造成180%高爆伤害。",
                UltName = "苍穹星雨裁决", UltIcon = "emblem_ic_tome", UltShape = SkillShape.GlobalFoes, UltCoef = 2.65f, UltStatus = StatusKind.SpdDown,
                UltDesc = "群星坠落精准打击全场每一名敌人，造成265%伤害，对集火目标额外增伤50%！",
                StarDescs = new[] { "4格超远射程且普攻/战技无视障碍遮挡", "全图任意友军近战攻击时艾琳必触发【星光协战】", "距离目标越远伤害越高（每格+10%）", "苍穹星雨必定暴击", "击杀敌军立即返还50点能量并重置战技冷却" },
                TalentNames = new[] { "精灵星冠", "无视遮蔽", "千里追星", "群星主宰" },
                TalentDescs = new[] { "暴击率 +15%", "攻击力 +16%", "同袍协战可触发暴击且系数+25%", "高地上暴击伤害 +50%" }
            },
            new HeroDef
            {
                Id = HeroId.Caesar, Name = "凯撒", Title = "龙血黄金骑", Art = "hero_caesar", Rarity = HeroRarity.Legend, Class = UnitClass.Cavalry,
                BaseHp = 450, BaseAtk = 98, BaseDef = 25, BaseSpd = 15, BaseMov = 4, BaseRng = 1, BaseCrit = 0.18f,
                SkillName = "黄金龙枪破", SkillIcon = "emblem_ic_firelance", SkillSfx = "sfx_skill_lance_thrust", SkillCd = 2, SkillShape = SkillShape.LinePierce, SkillCoef = 1.78f, Element = ElementKind.Physical,
                SkillKnock = 2, SkillDesc = "黄金狮骑咆哮突击，对直线敌军造成178%伤害并强退2格，自身获20%护盾。",
                UltName = "王权铁骑踏乾坤", UltIcon = "ic_eq_helm", UltShape = SkillShape.GlobalFoes, UltCoef = 2.75f, UltKnock = 2, UltStatus = StatusKind.Freeze,
                UltDesc = "召唤黄金骑兵幻影横扫全盘，造成275%伤害并将敌群全部推撞后墙！",
                StarDescs = new[] { "每移动1格增伤+12%，无视敌军ZOC卡位", "撞墙崩裂触发范围震荡波及周围敌人", "每次冲锋后获得25%减伤与回血", "王权铁骑伤害提升至320%", "开局首回合移动力+2且首次冲锋伤害翻倍！" },
                TalentNames = new[] { "狮心金甲", "龙血沸腾", "破阵王权", "万骑之王" },
                TalentDescs = new[] { "生命与攻击 +14%", "冲锋每格增伤再 +5%", "对满血敌人必定暴击", "击杀目标后立即获得再动（每2回合1次）" }
            },
            new HeroDef
            {
                Id = HeroId.Vera, Name = "维拉", Title = "冰火大魔导", Art = "hero_vera", Rarity = HeroRarity.Legend, Class = UnitClass.Mage,
                BaseHp = 295, BaseAtk = 108, BaseDef = 15, BaseSpd = 13, BaseMov = 3, BaseRng = 3, BaseCrit = 0.20f,
                SkillName = "冰火双生环", SkillIcon = "emblem_ic_fireball", SkillSfx = "sfx_skill_fire", SkillCd = 2, SkillShape = SkillShape.Cross5, SkillCoef = 1.75f, Element = ElementKind.Fire,
                SkillStatus = StatusKind.Burn, StatusRounds = 2, SkillDesc = "冰火双球交汇轰炸十字5格，造成175%元素伤害，同时施加灼烧与减速并引燃森林！",
                UltName = "万象星陨大灾变", UltIcon = "emblem_ic_frost", UltShape = SkillShape.GlobalFoes, UltCoef = 2.95f, UltStatus = StatusKind.Freeze,
                UltDesc = "引动冰火双极星陨轰击全图敌军，造成295%巨额元素伤害并冻结敌阵！",
                StarDescs = new[] { "冰火同源：对任何抗性敌军均取弱点结算", "敌军身上每有1种负面状态，维拉对其伤害+20%", "冰火双生环波及范围扩展至周围9格", "万象大灾变对首领额外追加100%单体轰击", "施放奥义后立即免费连发一次冰火双生环！" },
                TalentNames = new[] { "双极星杖", "元素洪流", "奥术穿透", "真理魔神" },
                TalentDescs = new[] { "法术攻击 +18%", "开局奥义能量 +30", "无视敌方30%抗性", "元素暴击伤害 +45%" }
            },
            new HeroDef
            {
                Id = HeroId.Sera, Name = "塞拉", Title = "圣盾女武神", Art = "hero_sera", Rarity = HeroRarity.Legend, Class = UnitClass.Shield,
                BaseHp = 610, BaseAtk = 68, BaseDef = 42, BaseSpd = 10, BaseMov = 3, BaseRng = 1, BaseCrit = 0.10f,
                SkillName = "烈阳神盾裁决", SkillIcon = "emblem_ic_sunshield", SkillSfx = "sfx_skill_holy", SkillCd = 2, SkillShape = SkillShape.Cross5, SkillCoef = 1.50f, Element = ElementKind.Holy,
                SkillKnock = 1, SkillStatus = StatusKind.Guard, StatusRounds = 2, SkillDesc = "神盾迸发烈阳冲击十字5格造成150%伤害，并为全队附加20%最大生命圣盾！",
                UltName = "女武神不朽神域", UltIcon = "ic_eq_shield", UltShape = SkillShape.GlobalAllies, UltCoef = 0.50f, UltStatus = StatusKind.Guard,
                UltDesc = "展开黄金羽翼庇护全军，赋予塞拉50%最大生命巨额护盾、40%减伤并反震全图敌军！",
                StarDescs = new[] { "2格大范围护卫！同时拦截近战与远程攻击", "护卫时减伤45%并将伤害50%反弹给攻击者", "移动力为3格，突破传统重盾短腿限制", "不朽神域持续期间全队攻击力+25%", "塞拉自身拥有一次浴火重生（阵亡原地半血复活）" },
                TalentNames = new[] { "烈阳神盾", "白翼圣铠", "天界守护", "不朽女武神" },
                TalentDescs = new[] { "最大生命 +20%", "护甲 +25%", "全队护盾厚度提升 +25%", "每轮开始为全队最低血友军套15%护盾" }
            },
            new HeroDef
            {
                Id = HeroId.Luna, Name = "露娜", Title = "月咏圣女", Art = "hero_luna", Rarity = HeroRarity.Legend, Class = UnitClass.Bard,
                BaseHp = 330, BaseAtk = 78, BaseDef = 18, BaseSpd = 17, BaseMov = 3, BaseRng = 3, BaseCrit = 0.14f,
                SkillName = "月华圣咏曲", SkillIcon = "emblem_ic_harp", SkillSfx = "sfx_skill_encore", SkillCd = 2, SkillShape = SkillShape.HighestAlly, SkillCoef = 1.45f, Element = ElementKind.Holy,
                SkillStatus = StatusKind.AtkUp, StatusRounds = 2, SkillDesc = "弹奏弯月竖琴，为全队回血并令我方最高攻英雄【立即再动一回合】且暴伤+35%！",
                UltName = "永恒月神赞歌", UltIcon = "emblem_ic_chalice", UltShape = SkillShape.GlobalAllies, UltCoef = 2.20f, UltStatus = StatusKind.AtkUp,
                UltDesc = "月华普照全盘：全队回满大额生命、奥义能量+45，若本战有阵亡友军则圣光复苏1人！",
                StarDescs = new[] { "兼具全队群疗与主力立即再动的至高辅助", "月华圣咏同时为主力充能30点", "露娜在场时全队每回合自动回复8%生命", "永恒月神赞歌复苏友军恢复60%生命与满能量", "开局首回合直接令最高攻友军攻击+30%并先攻置顶！" },
                TalentNames = new[] { "新月金琴", "月光庇佑", "星月流转", "月神化身" },
                TalentDescs = new[] { "先攻速度 +4", "治疗与护盾效果 +25%", "开局初始奥义能量 +35", "全队奥义伤害与再动伤害 +25%" }
            }
        };

        static EnemyDef[] BuildEnemies() => new[]
        {
            // 普通魔物 (20)
            new EnemyDef { Id = EnemyId.Slime, Name = "黏泥怪", Title = "草原水滴", Art = "en_slime", Class = UnitClass.Sword, BaseHp = 150, BaseAtk = 32, BaseDef = 6, BaseSpd = 8, BaseMov = 2, BaseRng = 1, Desc = "成群出没的青色软泥怪，行动迟缓但黏性十足。" },
            new EnemyDef { Id = EnemyId.Spore, Name = "孢子菇", Title = "喷毒菌伞", Art = "en_spore", Class = UnitClass.Bow, BaseHp = 125, BaseAtk = 36, BaseDef = 5, BaseSpd = 9, BaseMov = 2, BaseRng = 2, SkillName = "毒雾喷射", SkillCd = 3, SkillShape = SkillShape.Single, SkillCoef = 1.25f, Element = ElementKind.Venom, SkillStatus = StatusKind.Poison, Desc = "远程喷吐麻痹孢子，小心后排脆皮被集火。" },
            new EnemyDef { Id = EnemyId.Wolf, Name = "血牙狼", Title = "疾风恶犬", Art = "en_wolf", Class = UnitClass.Cavalry, BaseHp = 140, BaseAtk = 38, BaseDef = 6, BaseSpd = 13, BaseMov = 4, BaseRng = 1, Desc = "高移速四足掠食者，擅长绕过前排突袭弓手。" },
            new EnemyDef { Id = EnemyId.Turtle, Name = "岩甲龟", Title = "厚壳重兽", Art = "en_turtle", Class = UnitClass.Shield, BaseHp = 235, BaseAtk = 28, BaseDef = 20, BaseSpd = 6, BaseMov = 2, BaseRng = 1, PhysResist = 0.35f, Desc = "坚硬岩壳减免35%物理伤害，适合用法师击破。" },
            new EnemyDef { Id = EnemyId.Panther, Name = "影叶豹", Title = "密林潜猎者", Art = "en_panther", Class = UnitClass.Cavalry, BaseHp = 155, BaseAtk = 42, BaseDef = 8, BaseSpd = 14, BaseMov = 4, BaseRng = 1, Desc = "借助森林掩护高速突袭的林地猎豹。" },
            new EnemyDef { Id = EnemyId.Dartbug, Name = "毒针虫", Title = "腐叶甲虫", Art = "en_dartbug", Class = UnitClass.Bow, BaseHp = 135, BaseAtk = 39, BaseDef = 8, BaseSpd = 11, BaseMov = 3, BaseRng = 3, SkillName = "蚀甲毒刺", SkillCd = 3, SkillShape = SkillShape.Single, SkillCoef = 1.3f, Element = ElementKind.Venom, SkillStatus = StatusKind.ArmorBreak, Desc = "尾刺可远距射出腐蚀毒针削弱护甲。" },
            new EnemyDef { Id = EnemyId.Vine, Name = "荆棘茧", Title = "噬人藤蔓", Art = "en_vine", Class = UnitClass.Shield, BaseHp = 220, BaseAtk = 34, BaseDef = 16, BaseSpd = 7, BaseMov = 2, BaseRng = 1, PhysResist = 0.20f, Desc = "盘踞林道的荆棘魔植，惧怕火焰灼烧。" },
            new EnemyDef { Id = EnemyId.Gargoyle, Name = "石像鬼", Title = "城垛恶魔", Art = "en_gargoyle", Class = UnitClass.Flyer, IsFlying = true, BaseHp = 165, BaseAtk = 40, BaseDef = 14, BaseSpd = 12, BaseMov = 4, BaseRng = 1, PhysResist = 0.25f, Desc = "飞越要塞城墙的石翼魔像，弓手对其有克制奇效。" },
            new EnemyDef { Id = EnemyId.Ballista, Name = "重弩车", Title = "守城机关", Art = "en_ballista", Class = UnitClass.Bow, BaseHp = 190, BaseAtk = 48, BaseDef = 12, BaseSpd = 7, BaseMov = 1, BaseRng = 4, SkillName = "穿城巨矢", SkillCd = 3, SkillShape = SkillShape.LinePierce, SkillCoef = 1.45f, Desc = "4格超远射程攻城弩，需派骑兵或飞骑尽早拔除。" },
            new EnemyDef { Id = EnemyId.Gator, Name = "沼泽鳄", Title = "泥潭凶兽", Art = "en_gator", Class = UnitClass.Sword, BaseHp = 210, BaseAtk = 44, BaseDef = 15, BaseSpd = 9, BaseMov = 3, BaseRng = 1, SkillName = "死亡撕咬", SkillCd = 3, SkillShape = SkillShape.Single, SkillCoef = 1.40f, SkillStatus = StatusKind.Bleed, Desc = "在河流与毒沼中如履平地的凶猛巨鳄。" },
            new EnemyDef { Id = EnemyId.Bat, Name = "熔火蝠", Title = "赤翼火蝠", Art = "en_bat", Class = UnitClass.Flyer, IsFlying = true, BaseHp = 145, BaseAtk = 43, BaseDef = 7, BaseSpd = 15, BaseMov = 4, BaseRng = 1, Element = ElementKind.Fire, Desc = "双翼燃火的洞窟飞蝠，无视绝壁地形高速袭扰。" },
            new EnemyDef { Id = EnemyId.Wyrm, Name = "赤鳞龙蜥", Title = "龙岭幼裔", Art = "en_wyrm", Class = UnitClass.Sword, BaseHp = 205, BaseAtk = 46, BaseDef = 16, BaseSpd = 11, BaseMov = 3, BaseRng = 1, MagResist = 0.20f, SkillName = "炽热吐息", SkillCd = 3, SkillShape = SkillShape.RowSweep, SkillCoef = 1.35f, Element = ElementKind.Fire, Desc = "喷吐扇形火息的龙血亚种。" },
            new EnemyDef { Id = EnemyId.Magma, Name = "熔核岩灵", Title = "赤岩魔像", Art = "en_magma", Class = UnitClass.Shield, BaseHp = 265, BaseAtk = 40, BaseDef = 24, BaseSpd = 6, BaseMov = 2, BaseRng = 1, PhysResist = 0.40f, Element = ElementKind.Fire, Desc = "黑曜石包裹熔岩核心，物抗极高，宜用法术击碎。" },
            new EnemyDef { Id = EnemyId.Cultist, Name = "血祭巫徒", Title = "暗月萨满", Art = "en_cultist", Class = UnitClass.Mage, BaseHp = 155, BaseAtk = 48, BaseDef = 9, BaseSpd = 11, BaseMov = 3, BaseRng = 3, MagResist = 0.25f, SkillName = "鲜血诅咒", SkillCd = 3, SkillShape = SkillShape.Cross5, SkillCoef = 1.30f, Element = ElementKind.Venom, Desc = "远距施放暗血咒文的祭坛巫师。" },
            new EnemyDef { Id = EnemyId.Gorecrow, Name = "血羽鸦", Title = "凶兆魔禽", Art = "en_gorecrow", Class = UnitClass.Flyer, IsFlying = true, BaseHp = 155, BaseAtk = 45, BaseDef = 8, BaseSpd = 15, BaseMov = 4, BaseRng = 1, Desc = "盘旋于血月祭坛上空的凶戾魔鸦。" },
            new EnemyDef { Id = EnemyId.Bonepup, Name = "骸骨猎犬", Title = "亡灵战犬", Art = "en_bonepup", Class = UnitClass.Cavalry, BaseHp = 170, BaseAtk = 47, BaseDef = 10, BaseSpd = 14, BaseMov = 4, BaseRng = 1, Desc = "不知疲倦冲锋撕咬的骸骨魔犬。" },
            new EnemyDef { Id = EnemyId.Misthoof, Name = "迷雾战鹿", Title = "幻角灵兽", Art = "en_misthoof", Class = UnitClass.Cavalry, BaseHp = 195, BaseAtk = 46, BaseDef = 14, BaseSpd = 13, BaseMov = 4, BaseRng = 1, MagResist = 0.30f, SkillName = "霜角冲撞", SkillCd = 3, SkillShape = SkillShape.Single, SkillCoef = 1.40f, SkillKnock = 1, Desc = "穿梭于浓雾回廊的灵鹿，鹿角冲撞可击退目标。" },
            new EnemyDef { Id = EnemyId.Bellshell, Name = "古钟蟹", Title = "铜钟寄居兽", Art = "en_bellshell", Class = UnitClass.Shield, BaseHp = 275, BaseAtk = 38, BaseDef = 26, BaseSpd = 7, BaseMov = 2, BaseRng = 1, PhysResist = 0.42f, MagResist = 0.15f, Desc = "背负古铜巨钟的重甲异兽，能承受大量物理火力。" },
            new EnemyDef { Id = EnemyId.Silverheron, Name = "银羽鹭", Title = "穿雾灵禽", Art = "en_silverheron", Class = UnitClass.Flyer, IsFlying = true, BaseHp = 168, BaseAtk = 49, BaseDef = 10, BaseSpd = 16, BaseMov = 4, BaseRng = 2, Desc = "目光穿透迷雾的高速飞禽。" },
            new EnemyDef { Id = EnemyId.Hushshell, Name = "静默石偶", Title = "封魔古碑", Art = "en_hushshell", Class = UnitClass.Mage, BaseHp = 225, BaseAtk = 46, BaseDef = 18, BaseSpd = 9, BaseMov = 2, BaseRng = 3, MagResist = 0.35f, SkillName = "静默脉冲", SkillCd = 3, SkillShape = SkillShape.Cross5, SkillCoef = 1.32f, SkillStatus = StatusKind.AtkDown, Desc = "静钟井守护石偶，脉冲会压制我方火力。" },

            // 章节精英 (4)
            new EnemyDef { Id = EnemyId.EliteBoar, Name = "狂牙野猪王", Title = "草原霸主·精英", Art = "en_elite_boar", Class = UnitClass.Cavalry, IsElite = true, BaseHp = 420, BaseAtk = 54, BaseDef = 18, BaseSpd = 12, BaseMov = 4, BaseRng = 1, SkillName = "蛮猪破阵冲", SkillCd = 2, SkillShape = SkillShape.LinePierce, SkillCoef = 1.50f, SkillKnock = 1, Desc = "披甲巨型野猪王，直线猛冲可撞飞整列前排。" },
            new EnemyDef { Id = EnemyId.EliteEnt, Name = "腐木古树卫", Title = "密林守卫·精英", Art = "en_elite_ent", Class = UnitClass.Shield, IsElite = true, BaseHp = 500, BaseAtk = 50, BaseDef = 24, BaseSpd = 8, BaseMov = 2, BaseRng = 1, PhysResist = 0.30f, SkillName = "缠根震击", SkillCd = 3, SkillShape = SkillShape.Around8, SkillCoef = 1.38f, SkillStatus = StatusKind.SpdDown, Desc = "盘根巨木守卫，震击周围敌军并迟缓步伐。" },
            new EnemyDef { Id = EnemyId.EliteRam, Name = "破城铁槌兽", Title = "要塞重兽·精英", Art = "en_elite_ram", Class = UnitClass.Shield, IsElite = true, BaseHp = 540, BaseAtk = 56, BaseDef = 28, BaseSpd = 9, BaseMov = 3, BaseRng = 1, PhysResist = 0.38f, SkillName = "铁角崩城", SkillCd = 2, SkillShape = SkillShape.RowSweep, SkillCoef = 1.50f, SkillKnock = 2, Desc = "重铁覆甲的攻城巨兽，横扫击退威力惊人。" },
            new EnemyDef { Id = EnemyId.EliteDrake, Name = "赤翼双足龙", Title = "龙岭飞统·精英", Art = "en_elite_drake", Class = UnitClass.Flyer, IsElite = true, IsFlying = true, BaseHp = 460, BaseAtk = 62, BaseDef = 18, BaseSpd = 14, BaseMov = 4, BaseRng = 2, Element = ElementKind.Fire, SkillName = "爆炎俯冲", SkillCd = 2, SkillShape = SkillShape.Cross5, SkillCoef = 1.48f, SkillStatus = StatusKind.Burn, Desc = "喷吐爆炎的飞龙精英，点燃森林并威胁后排。" },

            // 8 章守关首领 (8)
            new EnemyDef { Id = EnemyId.BossBloodfang, Name = "血牙酋长", Title = "第1章首领", Art = "boss_bloodfang", Class = UnitClass.Sword, IsBoss = true, BaseHp = 680, BaseAtk = 58, BaseDef = 20, BaseSpd = 11, BaseMov = 3, BaseRng = 1, SkillName = "裂地战斧斩", SkillCd = 3, SkillShape = SkillShape.Cross5, SkillCoef = 1.52f, SkillKnock = 1, SkillStatus = StatusKind.ArmorBreak, Desc = "统领草原群狼的兽人酋长，巨斧重劈十字区域并击退敌军。" },
            new EnemyDef { Id = EnemyId.BossMossking, Name = "密林古树王", Title = "第2章首领", Art = "boss_mossking", Class = UnitClass.Shield, IsBoss = true, BaseHp = 780, BaseAtk = 56, BaseDef = 24, BaseSpd = 9, BaseMov = 2, BaseRng = 2, PhysResist = 0.30f, SkillName = "万森荆棘怒", SkillCd = 3, SkillShape = SkillShape.Cross5, SkillCoef = 1.48f, Element = ElementKind.Venom, SkillStatus = StatusKind.Poison, Desc = "古老树王召唤荆棘毒刺轰击区域，火焰是它的天敌。" },
            new EnemyDef { Id = EnemyId.BossCastellan, Name = "铁壁督军", Title = "第3章首领", Art = "boss_castellan", Class = UnitClass.Shield, IsBoss = true, BaseHp = 860, BaseAtk = 62, BaseDef = 30, BaseSpd = 10, BaseMov = 3, BaseRng = 1, PhysResist = 0.40f, SkillName = "双锤震城击", SkillCd = 3, SkillShape = SkillShape.Around8, SkillCoef = 1.58f, SkillKnock = 2, SkillStatus = StatusKind.Freeze, Desc = "镇守石垣要塞的黑铁督军，双锤旋击将近身者撞向石墙。" },
            new EnemyDef { Id = EnemyId.BossMirequeen, Name = "毒沼蛇后", Title = "第4章首领", Art = "boss_mirequeen", Class = UnitClass.Mage, IsBoss = true, BaseHp = 820, BaseAtk = 66, BaseDef = 20, BaseSpd = 13, BaseMov = 3, BaseRng = 3, MagResist = 0.30f, SkillName = "紫瘴蚀魂潮", SkillCd = 3, SkillShape = SkillShape.GlobalFoes, SkillCoef = 1.32f, Element = ElementKind.Venom, SkillStatus = StatusKind.Poison, Desc = "盘踞毒沼深处的娜迦女王，掀起全屏瘴气持续侵蚀生命。" },
            new EnemyDef { Id = EnemyId.BossDrakelord, Name = "黑曜炎龙王", Title = "第5章首领", Art = "boss_drakelord", Class = UnitClass.Flyer, IsBoss = true, IsFlying = true, BaseHp = 940, BaseAtk = 72, BaseDef = 26, BaseSpd = 13, BaseMov = 3, BaseRng = 2, PhysResist = 0.25f, MagResist = 0.25f, SkillName = "灭世龙息灾变", SkillCd = 3, SkillShape = SkillShape.Cross5, SkillCoef = 1.68f, Element = ElementKind.Fire, SkillStatus = StatusKind.Burn, Desc = "龙岭绝巅的霸主，炽金龙息焚尽十字范围一切掩体。" },
            new EnemyDef { Id = EnemyId.BossRitespeaker, Name = "血月大祭主", Title = "第6章首领", Art = "boss_ritespeaker", Class = UnitClass.Mage, IsBoss = true, BaseHp = 920, BaseAtk = 74, BaseDef = 22, BaseSpd = 14, BaseMov = 3, BaseRng = 3, MagResist = 0.35f, SkillName = "血月圣杯虹吸", SkillCd = 3, SkillShape = SkillShape.Cross5, SkillCoef = 1.55f, Element = ElementKind.Venom, SkillStatus = StatusKind.AtkDown, Desc = "高举血月圣杯汲取生命，需争夺血池圣泉切断其续航。" },
            new EnemyDef { Id = EnemyId.BossMistlord, Name = "雾钟守墓王", Title = "第7章首领", Art = "boss_mistlord", Class = UnitClass.Cavalry, IsBoss = true, BaseHp = 1020, BaseAtk = 76, BaseDef = 30, BaseSpd = 12, BaseMov = 3, BaseRng = 2, PhysResist = 0.35f, SkillName = "镇魂丧钟轰鸣", SkillCd = 3, SkillShape = SkillShape.Around8, SkillCoef = 1.65f, SkillKnock = 2, SkillStatus = StatusKind.SpdDown, Desc = "肩扛巨型古钟的银甲冥王，钟声穿透浓雾震退八方。" },
            new EnemyDef { Id = EnemyId.BossAfterbell, Name = "星渊余钟主宰", Title = "第8章终焉首领", Art = "boss_afterbell", Class = UnitClass.Mage, IsBoss = true, IsFlying = true, BaseHp = 1150, BaseAtk = 82, BaseDef = 30, BaseSpd = 15, BaseMov = 3, BaseRng = 3, PhysResist = 0.30f, MagResist = 0.30f, SkillName = "万籁俱寂·终响", SkillCd = 3, SkillShape = SkillShape.GlobalFoes, SkillCoef = 1.48f, Element = ElementKind.Holy, SkillStatus = StatusKind.Freeze, Desc = "静钟井深处的星渊神像，对踏入静域的目标触发冰封禁锢。" }
        };

        static RunModDef[] BuildRunMods() => new[]
        {
            // 通用流派纹章 (20) — 全面使用高精度手绘 2D 纹章图标 emblem_ic_*
            new RunModDef { Id = "mod_charge_edge", Name = "破阵锋刃", Icon = "emblem_ic_firelance", Rarity = HeroRarity.Rare, Synergy = SynergyKind.VanguardCharge, SkillDmgAdd = 0.25f, Desc = "招牌战技伤害 +25%（【破阵冲锋】流派）" },
            new RunModDef { Id = "mod_charge_slam", Name = "崩城巨力", Icon = "emblem_ic_hammer", Rarity = HeroRarity.Epic, Synergy = SynergyKind.VanguardCharge, ExtraKnock = 1, SkillDmgAdd = 0.18f, Desc = "战技额外附带击退 +1 格，伤害 +18%" },
            new RunModDef { Id = "mod_charge_trample", Name = "疾驰铁蹄", Icon = "emblem_ic_windboots", Rarity = HeroRarity.Rare, Synergy = SynergyKind.VanguardCharge, BasicDmgAdd = 0.30f, Desc = "普攻与冲锋伤害 +30%" },
            new RunModDef { Id = "mod_charge_rout", Name = "势不可挡", Icon = "emblem_ic_firelance", Rarity = HeroRarity.Legend, Synergy = SynergyKind.VanguardCharge, SkillDmgAdd = 0.42f, CritAdd = 0.15f, Desc = "战技伤害 +42%，暴击率 +15%" },

            new RunModDef { Id = "mod_flank_sharp", Name = "猎群利爪", Icon = "emblem_ic_daggers", Rarity = HeroRarity.Rare, Synergy = SynergyKind.FlankPack, CritAdd = 0.16f, BasicDmgAdd = 0.20f, Desc = "暴击率 +16%，普攻与协战伤害 +20%" },
            new RunModDef { Id = "mod_flank_exec", Name = "弱点处决", Icon = "emblem_ic_windbow", Rarity = HeroRarity.Epic, Synergy = SynergyKind.FlankPack, SkillDmgAdd = 0.32f, ExtraStatus = StatusKind.ArmorBreak, Desc = "战技伤害 +32%，命中额外施加破甲" },
            new RunModDef { Id = "mod_flank_siphon", Name = "嗜血追猎", Icon = "emblem_ic_bloodblade", Rarity = HeroRarity.Epic, Synergy = SynergyKind.FlankPack, Lifesteal = 0.25f, BasicDmgAdd = 0.22f, Desc = "攻击附带 25% 生命汲取，普攻伤害 +22%" },
            new RunModDef { Id = "mod_flank_crit", Name = "致命包抄", Icon = "emblem_ic_daggers", Rarity = HeroRarity.Legend, Synergy = SynergyKind.FlankPack, CritAdd = 0.25f, SkillDmgAdd = 0.35f, Desc = "暴击率 +25%，战技伤害 +35%" },

            new RunModDef { Id = "mod_iron_guard", Name = "坚毅圣纹", Icon = "emblem_ic_sunshield", Rarity = HeroRarity.Rare, Synergy = SynergyKind.IronBastion, Lifesteal = 0.18f, SkillDmgAdd = 0.20f, Desc = "攻击回复18%伤害生命，战技效果 +20%" },
            new RunModDef { Id = "mod_iron_mend", Name = "生机复苏", Icon = "emblem_ic_chalice", Rarity = HeroRarity.Rare, Synergy = SynergyKind.IronBastion, SkillDmgAdd = 0.28f, Desc = "治疗、护盾与战技威力 +28%" },
            new RunModDef { Id = "mod_iron_bless", Name = "不动祝福", Icon = "emblem_ic_sunshield", Rarity = HeroRarity.Epic, Synergy = SynergyKind.IronBastion, CdReduce = 1, SkillDmgAdd = 0.15f, Desc = "招牌战技冷却 -1 回合（最低1回合），威力 +15%" },
            new RunModDef { Id = "mod_iron_relent", Name = "钢铁反击", Icon = "emblem_ic_hammer", Rarity = HeroRarity.Legend, Synergy = SynergyKind.IronBastion, SkillDmgAdd = 0.40f, Lifesteal = 0.25f, Desc = "战技威力 +40%，附带 25% 生命汲取" },

            new RunModDef { Id = "mod_elem_venom", Name = "蚀骨淬毒", Icon = "emblem_ic_chalice", Rarity = HeroRarity.Rare, Synergy = SynergyKind.ElementalCataclysm, ExtraStatus = StatusKind.Poison, SkillDmgAdd = 0.20f, Desc = "战技附带2回合中毒，伤害 +20%" },
            new RunModDef { Id = "mod_elem_burn", Name = "爆裂余烬", Icon = "emblem_ic_fireball", Rarity = HeroRarity.Epic, Synergy = SynergyKind.ElementalCataclysm, ExtraStatus = StatusKind.Burn, SkillDmgAdd = 0.28f, Desc = "战技附带2回合烈焰灼烧，伤害 +28%" },
            new RunModDef { Id = "mod_elem_wide", Name = "奥术扩散", Icon = "emblem_ic_tome", Rarity = HeroRarity.Legend, Synergy = SynergyKind.ElementalCataclysm, ExpandShape = true, SkillDmgAdd = 0.30f, Desc = "单体战技扩为十字范围，范围战技伤害 +30%" },
            new RunModDef { Id = "mod_elem_splash", Name = "寒霜迟滞", Icon = "emblem_ic_frost", Rarity = HeroRarity.Rare, Synergy = SynergyKind.ElementalCataclysm, ExtraStatus = StatusKind.SpdDown, SkillDmgAdd = 0.22f, Desc = "战技命中使目标速度降低2回合，伤害 +22%" },

            new RunModDef { Id = "mod_star_haste", Name = "星轨急速", Icon = "emblem_ic_windboots", Rarity = HeroRarity.Epic, Synergy = SynergyKind.StarlightEncore, CdReduce = 1, CritAdd = 0.10f, Desc = "招牌战技冷却 -1 回合，暴击率 +10%" },
            new RunModDef { Id = "mod_star_siphon", Name = "虹吸星芒", Icon = "emblem_ic_bloodblade", Rarity = HeroRarity.Rare, Synergy = SynergyKind.StarlightEncore, Lifesteal = 0.20f, CritAdd = 0.12f, Desc = "生命汲取 +20%，暴击率 +12%" },
            new RunModDef { Id = "mod_star_last", Name = "余音不绝", Icon = "emblem_ic_harp", Rarity = HeroRarity.Epic, Synergy = SynergyKind.StarlightEncore, SkillDmgAdd = 0.32f, Desc = "战技与奥义伤害 +32%" },
            new RunModDef { Id = "mod_star_sig", Name = "天命觉醒", Icon = "emblem_ic_tome", Rarity = HeroRarity.Legend, Synergy = SynergyKind.StarlightEncore, CdReduce = 1, SkillDmgAdd = 0.38f, Desc = "战技冷却 -1 回合，战技与奥义伤害 +38%" },

            // 英雄专属质变纹章 (10)
            new RunModDef { Id = "ex_ray_storm", Name = "雷恩·剑刃风暴", Icon = "ic_eq_sword", Rarity = HeroRarity.Legend, Synergy = SynergyKind.FlankPack, ExclusiveHero = HeroId.Ray, SkillDmgAdd = 0.45f, Lifesteal = 0.25f, Desc = "【雷恩专属】旋风斩伤害+45%并汲取25%生命" },
            new RunModDef { Id = "ex_hill_ricochet", Name = "希尔·穿林神矢", Icon = "emblem_ic_windbow", Rarity = HeroRarity.Legend, Synergy = SynergyKind.FlankPack, ExclusiveHero = HeroId.Hill, ExpandShape = true, CritAdd = 0.25f, SkillDmgAdd = 0.35f, Desc = "【希尔专属】穿透箭暴击率+25%，伤害+35%并波及邻格" },
            new RunModDef { Id = "ex_gron_quake", Name = "格隆·裂地圣盾", Icon = "emblem_ic_sunshield", Rarity = HeroRarity.Legend, Synergy = SynergyKind.IronBastion, ExclusiveHero = HeroId.Gron, ExpandShape = true, ExtraKnock = 1, SkillDmgAdd = 0.35f, Desc = "【格隆专属】震地盾击扩为十字5格并额外击退1格" },
            new RunModDef { Id = "ex_lance_dragon", Name = "岚骑·破军龙骑", Icon = "emblem_ic_firelance", Rarity = HeroRarity.Legend, Synergy = SynergyKind.VanguardCharge, ExclusiveHero = HeroId.Lance, SkillDmgAdd = 0.48f, ExtraKnock = 1, Desc = "【岚骑专属】螺旋破阵枪伤害+48%，击退再+1格" },
            new RunModDef { Id = "ex_aoli_sun", Name = "奥莉·红莲劫火", Icon = "emblem_ic_fireball", Rarity = HeroRarity.Legend, Synergy = SynergyKind.ElementalCataclysm, ExclusiveHero = HeroId.Aoli, SkillDmgAdd = 0.45f, CdReduce = 1, Desc = "【奥莉专属】红莲炎爆冷却-1回合，伤害+45%" },
            new RunModDef { Id = "ex_qingxian_twin", Name = "青弦·双凤齐鸣", Icon = "emblem_ic_harp", Rarity = HeroRarity.Legend, Synergy = SynergyKind.StarlightEncore, ExclusiveHero = HeroId.Qingxian, CdReduce = 1, SkillDmgAdd = 0.35f, Desc = "【青弦专属】绯羽再舞冷却-1回合，被再舞友军攻暴大增" },
            new RunModDef { Id = "ex_rosa_judgment", Name = "罗莎·王女圣裁", Icon = "ic_eq_sword", Rarity = HeroRarity.Legend, Synergy = SynergyKind.StarlightEncore, ExclusiveHero = HeroId.Rosa, SkillDmgAdd = 0.50f, CritAdd = 0.20f, Desc = "【罗莎专属】圣翼十字斩伤害+50%，暴击率+20%" },
            new RunModDef { Id = "ex_ailin_star", Name = "艾琳·银河坠落", Icon = "emblem_ic_windbow", Rarity = HeroRarity.Legend, Synergy = SynergyKind.FlankPack, ExclusiveHero = HeroId.Ailin, ExpandShape = true, SkillDmgAdd = 0.48f, Desc = "【艾琳专属】星陨贯日箭扩域轰炸，伤害+48%" },
            new RunModDef { Id = "ex_caesar_king", Name = "凯撒·狮王霸业", Icon = "ic_eq_helm", Rarity = HeroRarity.Legend, Synergy = SynergyKind.VanguardCharge, ExclusiveHero = HeroId.Caesar, SkillDmgAdd = 0.50f, Lifesteal = 0.25f, Desc = "【凯撒专属】黄金龙枪破伤害+50%并附带25%吸血" },
            new RunModDef { Id = "ex_vera_cosmos", Name = "维拉·冰火创世", Icon = "emblem_ic_tome", Rarity = HeroRarity.Legend, Synergy = SynergyKind.ElementalCataclysm, ExclusiveHero = HeroId.Vera, CdReduce = 1, SkillDmgAdd = 0.48f, ExtraStatus = StatusKind.Freeze, Desc = "【维拉专属】冰火双生环冷却-1且附带冻结控制" },
        };

        static PotionDef[] BuildPotions() => new[]
        {
            new PotionDef { Id = PotionId.HealFlask, Name = "圣愈药剂", Icon = "ic_potion_heal", ShopPrice = 28, Desc = "战中即时使用：全队回复35%最大生命并驱散负面状态。" },
            new PotionDef { Id = PotionId.WarHorn, Name = "狂战号角", Icon = "ic_potion_rage", ShopPrice = 32, Desc = "战中即时使用：全队攻击+28%、速度+3，持续2回合。" },
            new PotionDef { Id = PotionId.FrostBomb, Name = "霜缚冰瓶", Icon = "icon_potion_slow", ShopPrice = 30, Desc = "战中即时使用：全体敌军速度-3并施加2回合破甲。" },
            new PotionDef { Id = PotionId.AegisOrder, Name = "圣盾敕令", Icon = "icon_potion_draught", ShopPrice = 35, Desc = "战中即时使用：全队获得28%最大生命护盾与25%减伤。" },
        };

        static ChapterDef[] BuildChapters()
        {
            return new[]
            {
                MakeChapter(1, "ch1_grassland", "第1章 · 翠风草原", "高地仰攻与森林掩护，击溃血牙狼群前哨。", "battle_ch1", "4A7C2C", "BCE048", 1, 28, 35, 120, HeroId.Mir,
                    new[] { TerrainId.High, TerrainId.Forest },
                    Stage("草原前哨", 6, 8, 3, 18,
                        new[] { new TerrainTile(TerrainId.High, 1, 3), new TerrainTile(TerrainId.High, 4, 3), new TerrainTile(TerrainId.Forest, 2, 4), new TerrainTile(TerrainId.Forest, 3, 4) },
                        new[] { new EnemySpawn(EnemyId.Slime, 1, 5), new EnemySpawn(EnemyId.Slime, 4, 5), new EnemySpawn(EnemyId.Spore, 2, 6) }),
                    Stage("狼群突袭", 6, 8, 3, 22,
                        new[] { new TerrainTile(TerrainId.High, 2, 2), new TerrainTile(TerrainId.Forest, 1, 4), new TerrainTile(TerrainId.Forest, 4, 4), new TerrainTile(TerrainId.Wall, 3, 4) },
                        new[] { new EnemySpawn(EnemyId.Wolf, 0, 6), new EnemySpawn(EnemyId.Wolf, 5, 6), new EnemySpawn(EnemyId.Slime, 2, 5), new EnemySpawn(EnemyId.Turtle, 3, 5) }),
                    Stage("野猪领地·精英", 6, 8, 3, 30,
                        new[] { new TerrainTile(TerrainId.High, 1, 2), new TerrainTile(TerrainId.High, 4, 2), new TerrainTile(TerrainId.Wall, 2, 4), new TerrainTile(TerrainId.Forest, 3, 3) },
                        new[] { new EnemySpawn(EnemyId.EliteBoar, 2, 6), new EnemySpawn(EnemyId.Spore, 1, 6), new EnemySpawn(EnemyId.Wolf, 4, 5) }),
                    Stage("血牙王帐·首领", 6, 8, 3, 45,
                        new[] { new TerrainTile(TerrainId.High, 1, 2), new TerrainTile(TerrainId.High, 4, 2), new TerrainTile(TerrainId.Forest, 2, 3), new TerrainTile(TerrainId.Forest, 3, 3), new TerrainTile(TerrainId.Wall, 0, 4), new TerrainTile(TerrainId.Wall, 5, 4) },
                        new[] { new EnemySpawn(EnemyId.BossBloodfang, 3, 6), new EnemySpawn(EnemyId.Wolf, 1, 6), new EnemySpawn(EnemyId.Spore, 4, 6), new EnemySpawn(EnemyId.Turtle, 2, 5) })),

                MakeChapter(2, "ch2_forest", "第2章 · 翡翠密林", "林海伏兵与毒刺暗箭，烈焰可焚毁敌军掩体。", "battle_ch2", "2E6F40", "9ED24C", 1, 30, 50, 150, HeroId.Aoli,
                    new[] { TerrainId.Forest, TerrainId.High, TerrainId.Wall },
                    Stage("林荫暗哨", 6, 8, 3, 22,
                        new[] { new TerrainTile(TerrainId.Forest, 1, 3), new TerrainTile(TerrainId.Forest, 2, 4), new TerrainTile(TerrainId.Forest, 4, 4), new TerrainTile(TerrainId.High, 3, 2) },
                        new[] { new EnemySpawn(EnemyId.Panther, 1, 6), new EnemySpawn(EnemyId.Dartbug, 3, 6), new EnemySpawn(EnemyId.Vine, 2, 5), new EnemySpawn(EnemyId.Spore, 4, 6) }),
                    Stage("荆棘迷径", 6, 8, 3, 26,
                        new[] { new TerrainTile(TerrainId.Forest, 1, 4), new TerrainTile(TerrainId.Forest, 2, 4), new TerrainTile(TerrainId.Forest, 3, 4), new TerrainTile(TerrainId.High, 0, 2), new TerrainTile(TerrainId.High, 5, 2) },
                        new[] { new EnemySpawn(EnemyId.Vine, 2, 5), new EnemySpawn(EnemyId.Vine, 3, 5), new EnemySpawn(EnemyId.Panther, 0, 6), new EnemySpawn(EnemyId.Dartbug, 4, 6) }),
                    Stage("古树禁地·精英", 6, 8, 3, 34,
                        new[] { new TerrainTile(TerrainId.Forest, 2, 4), new TerrainTile(TerrainId.Forest, 3, 4), new TerrainTile(TerrainId.High, 1, 2), new TerrainTile(TerrainId.Wall, 4, 3) },
                        new[] { new EnemySpawn(EnemyId.EliteEnt, 2, 6), new EnemySpawn(EnemyId.Dartbug, 1, 7), new EnemySpawn(EnemyId.Dartbug, 4, 7), new EnemySpawn(EnemyId.Panther, 5, 5) }),
                    Stage("万森王座·首领", 6, 8, 3, 50,
                        new[] { new TerrainTile(TerrainId.Forest, 1, 5), new TerrainTile(TerrainId.Forest, 2, 5), new TerrainTile(TerrainId.Forest, 3, 5), new TerrainTile(TerrainId.Forest, 4, 5), new TerrainTile(TerrainId.High, 1, 2), new TerrainTile(TerrainId.High, 4, 2) },
                        new[] { new EnemySpawn(EnemyId.BossMossking, 2, 6), new EnemySpawn(EnemyId.Vine, 1, 5), new EnemySpawn(EnemyId.Vine, 4, 5), new EnemySpawn(EnemyId.Dartbug, 3, 7) })),

                MakeChapter(3, "ch3_fortress", "第3章 · 断壁要塞", "城墙阻断箭矢，踩踏机关开启铁闸包抄重弩！", "battle_ch3", "64748B", "EAD2A2", 1, 32, 70, 180, HeroId.Floe,
                    new[] { TerrainId.High, TerrainId.Wall, TerrainId.Forest },
                    Stage("外城石垣", 6, 8, 3, 25,
                        new[] { new TerrainTile(TerrainId.Wall, 1, 4), new TerrainTile(TerrainId.Wall, 2, 4), new TerrainTile(TerrainId.High, 4, 3), new TerrainTile(TerrainId.High, 0, 2) },
                        new[] { new EnemySpawn(EnemyId.Turtle, 3, 5), new EnemySpawn(EnemyId.Ballista, 1, 6), new EnemySpawn(EnemyId.Gargoyle, 4, 6), new EnemySpawn(EnemyId.Wolf, 5, 5) }),
                    Stage("铁闸瓮城", 6, 8, 3, 28,
                        new[] { new TerrainTile(TerrainId.Wall, 0, 4), new TerrainTile(TerrainId.Wall, 1, 4), new TerrainTile(TerrainId.GateClosed, 2, 4), new TerrainTile(TerrainId.GateClosed, 3, 4), new TerrainTile(TerrainId.Wall, 4, 4), new TerrainTile(TerrainId.Lever, 5, 3), new TerrainTile(TerrainId.High, 2, 2) },
                        new[] { new EnemySpawn(EnemyId.Ballista, 2, 6), new EnemySpawn(EnemyId.Ballista, 3, 6), new EnemySpawn(EnemyId.Gargoyle, 1, 6), new EnemySpawn(EnemyId.Turtle, 5, 5) }),
                    Stage("破城铁兽·精英", 6, 8, 3, 38,
                        new[] { new TerrainTile(TerrainId.Wall, 1, 4), new TerrainTile(TerrainId.Wall, 4, 4), new TerrainTile(TerrainId.High, 2, 2), new TerrainTile(TerrainId.High, 3, 2) },
                        new[] { new EnemySpawn(EnemyId.EliteRam, 2, 6), new EnemySpawn(EnemyId.Gargoyle, 0, 6), new EnemySpawn(EnemyId.Gargoyle, 5, 6), new EnemySpawn(EnemyId.Ballista, 3, 7) }),
                    Stage("黑铁中枢·首领", 7, 9, 3, 55,
                        new[] { new TerrainTile(TerrainId.Wall, 1, 5), new TerrainTile(TerrainId.GateClosed, 3, 5), new TerrainTile(TerrainId.Wall, 5, 5), new TerrainTile(TerrainId.Lever, 0, 3), new TerrainTile(TerrainId.High, 2, 2), new TerrainTile(TerrainId.High, 4, 2) },
                        new[] { new EnemySpawn(EnemyId.BossCastellan, 3, 7), new EnemySpawn(EnemyId.Ballista, 1, 7), new EnemySpawn(EnemyId.Ballista, 5, 7), new EnemySpawn(EnemyId.Turtle, 2, 6), new EnemySpawn(EnemyId.Gargoyle, 4, 6) })),

                MakeChapter(4, "ch4_swamp", "第4章 · 幽光毒沼", "河水迟滞与泥潭扣血，飞骑与高地是破局关键。", "battle_ch4", "4D7C0F", "B6CE66", 1, 34, 90, 200, HeroId.Lance,
                    new[] { TerrainId.High, TerrainId.Forest, TerrainId.Blood },
                    Stage("浅滩渡口", 6, 8, 3, 26,
                        new[] { new TerrainTile(TerrainId.River, 0, 4), new TerrainTile(TerrainId.River, 1, 4), new TerrainTile(TerrainId.River, 4, 4), new TerrainTile(TerrainId.River, 5, 4), new TerrainTile(TerrainId.High, 2, 3) },
                        new[] { new EnemySpawn(EnemyId.Gator, 2, 5), new EnemySpawn(EnemyId.Gator, 3, 5), new EnemySpawn(EnemyId.Dartbug, 1, 6), new EnemySpawn(EnemyId.Spore, 4, 6) }),
                    Stage("腐泥深潭", 6, 8, 3, 30,
                        new[] { new TerrainTile(TerrainId.Swamp, 1, 4), new TerrainTile(TerrainId.Swamp, 2, 4), new TerrainTile(TerrainId.Swamp, 3, 4), new TerrainTile(TerrainId.Forest, 0, 3), new TerrainTile(TerrainId.High, 4, 2) },
                        new[] { new EnemySpawn(EnemyId.Gator, 1, 5), new EnemySpawn(EnemyId.Vine, 3, 5), new EnemySpawn(EnemyId.Cultist, 2, 6), new EnemySpawn(EnemyId.Dartbug, 4, 6) }),
                    Stage("瘴林巨鳄·精英", 6, 8, 3, 40,
                        new[] { new TerrainTile(TerrainId.Swamp, 2, 4), new TerrainTile(TerrainId.River, 3, 4), new TerrainTile(TerrainId.High, 1, 2), new TerrainTile(TerrainId.High, 4, 2) },
                        new[] { new EnemySpawn(EnemyId.EliteEnt, 2, 6), new EnemySpawn(EnemyId.Gator, 1, 5), new EnemySpawn(EnemyId.Gator, 4, 5), new EnemySpawn(EnemyId.Cultist, 3, 7) }),
                    Stage("蛇后巢穴·首领", 7, 9, 3, 60,
                        new[] { new TerrainTile(TerrainId.Swamp, 2, 4), new TerrainTile(TerrainId.Swamp, 4, 4), new TerrainTile(TerrainId.River, 1, 5), new TerrainTile(TerrainId.River, 5, 5), new TerrainTile(TerrainId.High, 1, 2), new TerrainTile(TerrainId.High, 5, 2), new TerrainTile(TerrainId.Forest, 3, 3) },
                        new[] { new EnemySpawn(EnemyId.BossMirequeen, 3, 7), new EnemySpawn(EnemyId.Gator, 2, 6), new EnemySpawn(EnemyId.Gator, 4, 6), new EnemySpawn(EnemyId.Dartbug, 1, 7), new EnemySpawn(EnemyId.Cultist, 5, 7) })),

                MakeChapter(5, "ch5_dragon", "第5章 · 赤岩龙岭", "绝壁断路却不挡飞矢，击退敌军撞崖决战炎龙王！", "battle_ch5", "C2410C", "E6BA8A", 1, 34, 120, 240, HeroId.Yuan,
                    new[] { TerrainId.High, TerrainId.Wall, TerrainId.Blood },
                    Stage("赤岩栈道", 7, 9, 3, 30,
                        new[] { new TerrainTile(TerrainId.Abyss, 2, 4), new TerrainTile(TerrainId.Abyss, 4, 4), new TerrainTile(TerrainId.High, 1, 2), new TerrainTile(TerrainId.High, 5, 2) },
                        new[] { new EnemySpawn(EnemyId.Bat, 1, 6), new EnemySpawn(EnemyId.Bat, 5, 6), new EnemySpawn(EnemyId.Wyrm, 3, 6), new EnemySpawn(EnemyId.Magma, 3, 5) }),
                    Stage("熔火裂谷", 7, 9, 3, 34,
                        new[] { new TerrainTile(TerrainId.Abyss, 1, 4), new TerrainTile(TerrainId.Burning, 3, 4), new TerrainTile(TerrainId.Abyss, 5, 4), new TerrainTile(TerrainId.High, 2, 2), new TerrainTile(TerrainId.High, 4, 2) },
                        new[] { new EnemySpawn(EnemyId.Magma, 2, 5), new EnemySpawn(EnemyId.Magma, 4, 5), new EnemySpawn(EnemyId.Wyrm, 1, 7), new EnemySpawn(EnemyId.Wyrm, 5, 7), new EnemySpawn(EnemyId.Bat, 3, 7) }),
                    Stage("双足炎龙·精英", 7, 9, 3, 44,
                        new[] { new TerrainTile(TerrainId.Abyss, 2, 5), new TerrainTile(TerrainId.Abyss, 4, 5), new TerrainTile(TerrainId.High, 1, 2), new TerrainTile(TerrainId.High, 3, 2), new TerrainTile(TerrainId.High, 5, 2) },
                        new[] { new EnemySpawn(EnemyId.EliteDrake, 3, 7), new EnemySpawn(EnemyId.Bat, 1, 6), new EnemySpawn(EnemyId.Bat, 5, 6), new EnemySpawn(EnemyId.Magma, 3, 5) }),
                    Stage("龙岭绝巅·首领", 7, 9, 3, 68,
                        new[] { new TerrainTile(TerrainId.Abyss, 1, 5), new TerrainTile(TerrainId.Abyss, 5, 5), new TerrainTile(TerrainId.High, 2, 2), new TerrainTile(TerrainId.High, 4, 2), new TerrainTile(TerrainId.Forest, 3, 3) },
                        new[] { new EnemySpawn(EnemyId.BossDrakelord, 3, 7), new EnemySpawn(EnemyId.Wyrm, 2, 6), new EnemySpawn(EnemyId.Wyrm, 4, 6), new EnemySpawn(EnemyId.Bat, 0, 7), new EnemySpawn(EnemyId.Bat, 6, 7) })),

                MakeChapter(6, "ch6_altar", "第6章 · 血月祭坛", "圣泉血池敌我共争，抢占泉眼瓦解大祭主续航。", "battle_ch6", "9F1239", "EAD6D8", 1, 36, 155, 260, HeroId.Qingxian,
                    new[] { TerrainId.Blood, TerrainId.High, TerrainId.Wall },
                    Stage("绯石长阶", 7, 9, 3, 32,
                        new[] { new TerrainTile(TerrainId.Blood, 3, 4), new TerrainTile(TerrainId.High, 1, 3), new TerrainTile(TerrainId.High, 5, 3) },
                        new[] { new EnemySpawn(EnemyId.Bonepup, 2, 6), new EnemySpawn(EnemyId.Bonepup, 4, 6), new EnemySpawn(EnemyId.Cultist, 3, 7), new EnemySpawn(EnemyId.Gorecrow, 1, 7) }),
                    Stage("双泉回廊", 7, 9, 3, 36,
                        new[] { new TerrainTile(TerrainId.Blood, 2, 4), new TerrainTile(TerrainId.Blood, 4, 4), new TerrainTile(TerrainId.Wall, 3, 4), new TerrainTile(TerrainId.High, 1, 2), new TerrainTile(TerrainId.High, 5, 2) },
                        new[] { new EnemySpawn(EnemyId.Cultist, 2, 7), new EnemySpawn(EnemyId.Cultist, 4, 7), new EnemySpawn(EnemyId.Bonepup, 1, 6), new EnemySpawn(EnemyId.Bonepup, 5, 6), new EnemySpawn(EnemyId.Gorecrow, 3, 6) }),
                    Stage("祭坛血卫·精英", 7, 9, 3, 46,
                        new[] { new TerrainTile(TerrainId.Blood, 3, 4), new TerrainTile(TerrainId.Wall, 1, 4), new TerrainTile(TerrainId.Wall, 5, 4), new TerrainTile(TerrainId.High, 2, 2), new TerrainTile(TerrainId.High, 4, 2) },
                        new[] { new EnemySpawn(EnemyId.EliteRam, 3, 6), new EnemySpawn(EnemyId.Cultist, 1, 7), new EnemySpawn(EnemyId.Cultist, 5, 7), new EnemySpawn(EnemyId.Gorecrow, 2, 7), new EnemySpawn(EnemyId.Gorecrow, 4, 7) }),
                    Stage("血月圣殿·首领", 7, 9, 3, 72,
                        new[] { new TerrainTile(TerrainId.Blood, 2, 4), new TerrainTile(TerrainId.Blood, 4, 4), new TerrainTile(TerrainId.High, 1, 2), new TerrainTile(TerrainId.High, 5, 2), new TerrainTile(TerrainId.Forest, 3, 3) },
                        new[] { new EnemySpawn(EnemyId.BossRitespeaker, 3, 7), new EnemySpawn(EnemyId.Cultist, 1, 7), new EnemySpawn(EnemyId.Cultist, 5, 7), new EnemySpawn(EnemyId.Bonepup, 2, 6), new EnemySpawn(EnemyId.Bonepup, 4, 6) })),

                MakeChapter(7, "ch7_mist", "第7章 · 雾钟古迹", "浓雾阻断远程瞄准，近战突进揭开守墓王真容。", "battle_ch7", "475569", "D4E2EE", 1, 36, 195, 280, HeroId.Kelan,
                    new[] { TerrainId.Mist, TerrainId.High, TerrainId.Blood },
                    Stage("雾锁前庭", 7, 9, 3, 35,
                        new[] { new TerrainTile(TerrainId.Mist, 2, 4), new TerrainTile(TerrainId.Mist, 3, 4), new TerrainTile(TerrainId.Mist, 4, 4), new TerrainTile(TerrainId.High, 1, 2), new TerrainTile(TerrainId.High, 5, 2) },
                        new[] { new EnemySpawn(EnemyId.Misthoof, 2, 6), new EnemySpawn(EnemyId.Misthoof, 4, 6), new EnemySpawn(EnemyId.Silverheron, 1, 7), new EnemySpawn(EnemyId.Bellshell, 3, 5) }),
                    Stage("钟楼残垣", 7, 9, 3, 38,
                        new[] { new TerrainTile(TerrainId.Mist, 1, 4), new TerrainTile(TerrainId.Mist, 5, 4), new TerrainTile(TerrainId.Wall, 3, 4), new TerrainTile(TerrainId.High, 2, 2), new TerrainTile(TerrainId.High, 4, 2) },
                        new[] { new EnemySpawn(EnemyId.Bellshell, 2, 5), new EnemySpawn(EnemyId.Bellshell, 4, 5), new EnemySpawn(EnemyId.Silverheron, 1, 7), new EnemySpawn(EnemyId.Silverheron, 5, 7), new EnemySpawn(EnemyId.Misthoof, 3, 6) }),
                    Stage("迷雾龙影·精英", 7, 9, 3, 48,
                        new[] { new TerrainTile(TerrainId.Mist, 2, 4), new TerrainTile(TerrainId.Mist, 4, 4), new TerrainTile(TerrainId.Blood, 3, 3), new TerrainTile(TerrainId.High, 1, 2), new TerrainTile(TerrainId.High, 5, 2) },
                        new[] { new EnemySpawn(EnemyId.EliteDrake, 3, 7), new EnemySpawn(EnemyId.Misthoof, 1, 6), new EnemySpawn(EnemyId.Misthoof, 5, 6), new EnemySpawn(EnemyId.Bellshell, 3, 5) }),
                    Stage("古钟冥殿·首领", 7, 9, 3, 76,
                        new[] { new TerrainTile(TerrainId.Mist, 2, 5), new TerrainTile(TerrainId.Mist, 4, 5), new TerrainTile(TerrainId.High, 1, 2), new TerrainTile(TerrainId.High, 5, 2), new TerrainTile(TerrainId.Blood, 3, 3) },
                        new[] { new EnemySpawn(EnemyId.BossMistlord, 3, 7), new EnemySpawn(EnemyId.Bellshell, 2, 6), new EnemySpawn(EnemyId.Bellshell, 4, 6), new EnemySpawn(EnemyId.Silverheron, 0, 7), new EnemySpawn(EnemyId.Silverheron, 6, 7) })),

                MakeChapter(8, "ch8_hush", "第8章 · 星辉静井", "静域封禁常规战技，善用走位与本命奥义决战终焉！", "battle_ch8", "4338CA", "E0E4F5", 1, 38, 250, 320, HeroId.Rosa,
                    new[] { TerrainId.High, TerrainId.Blood, TerrainId.Forest },
                    Stage("静默井沿", 7, 9, 3, 38,
                        new[] { new TerrainTile(TerrainId.Hush, 2, 4), new TerrainTile(TerrainId.Hush, 4, 4), new TerrainTile(TerrainId.High, 1, 2), new TerrainTile(TerrainId.High, 5, 2) },
                        new[] { new EnemySpawn(EnemyId.Hushshell, 2, 6), new EnemySpawn(EnemyId.Hushshell, 4, 6), new EnemySpawn(EnemyId.Silverheron, 3, 7), new EnemySpawn(EnemyId.Bellshell, 3, 5) }),
                    Stage("星轨回环", 7, 9, 3, 42,
                        new[] { new TerrainTile(TerrainId.Hush, 1, 4), new TerrainTile(TerrainId.Blood, 3, 4), new TerrainTile(TerrainId.Hush, 5, 4), new TerrainTile(TerrainId.High, 2, 2), new TerrainTile(TerrainId.High, 4, 2) },
                        new[] { new EnemySpawn(EnemyId.Hushshell, 1, 7), new EnemySpawn(EnemyId.Hushshell, 5, 7), new EnemySpawn(EnemyId.Misthoof, 2, 6), new EnemySpawn(EnemyId.Misthoof, 4, 6), new EnemySpawn(EnemyId.Cultist, 3, 7) }),
                    Stage("守井双卫·精英", 7, 9, 3, 52,
                        new[] { new TerrainTile(TerrainId.Hush, 2, 4), new TerrainTile(TerrainId.Hush, 4, 4), new TerrainTile(TerrainId.High, 1, 2), new TerrainTile(TerrainId.High, 3, 2), new TerrainTile(TerrainId.High, 5, 2) },
                        new[] { new EnemySpawn(EnemyId.EliteRam, 2, 6), new EnemySpawn(EnemyId.EliteDrake, 4, 7), new EnemySpawn(EnemyId.Hushshell, 3, 7), new EnemySpawn(EnemyId.Silverheron, 0, 6), new EnemySpawn(EnemyId.Silverheron, 6, 6) }),
                    Stage("星渊圣井·终焉首领", 7, 9, 3, 88,
                        new[] { new TerrainTile(TerrainId.Hush, 2, 5), new TerrainTile(TerrainId.Hush, 4, 5), new TerrainTile(TerrainId.Blood, 3, 4), new TerrainTile(TerrainId.High, 1, 2), new TerrainTile(TerrainId.High, 5, 2), new TerrainTile(TerrainId.Forest, 3, 2) },
                        new[] { new EnemySpawn(EnemyId.BossAfterbell, 3, 7), new EnemySpawn(EnemyId.Hushshell, 1, 7), new EnemySpawn(EnemyId.Hushshell, 5, 7), new EnemySpawn(EnemyId.Bellshell, 2, 6), new EnemySpawn(EnemyId.Bellshell, 4, 6) }))
            };
        }

        static StageBlueprint Stage(string name, int w, int h, int deployRows, int gold, TerrainTile[] ter, EnemySpawn[] foes)
            => new StageBlueprint { Name = name, Width = w, Height = h, DeployRows = deployRows, GoldReward = gold, Terrains = ter, Enemies = foes };

        static ChapterDef MakeChapter(
            int idx, string id, string name, string sub, string bg, string themeHex, string groundHex,
            int maxDeaths, int maxRounds, int soul, int gem, HeroId? unlock, TerrainId[] shopTer,
            StageBlueprint b1, StageBlueprint b2, StageBlueprint elite, StageBlueprint boss)
        {
            return new ChapterDef
            {
                Index = idx, Id = id, Name = name, Subtitle = sub, BattleBg = bg, ThemeHex = themeHex, GroundHex = groundHex,
                MaxDeathsForStar = maxDeaths, MaxRoundsForStar = maxRounds, FirstClearSoul = soul, FirstClearGem = gem,
                UnlockHero = unlock, ShopTerrains = shopTer,
                Nodes = new[]
                {
                    new ChapterNodeDef { Kind = NodeKind.Battle, Name = b1.Name, Stage = b1, NodeScale = 1.00f },
                    new ChapterNodeDef { Kind = NodeKind.Battle, Name = b2.Name, Stage = b2, NodeScale = 1.08f },
                    new ChapterNodeDef { Kind = NodeKind.CampShop, Name = "行商营地" },
                    new ChapterNodeDef { Kind = NodeKind.Elite, Name = elite.Name, Stage = elite, NodeScale = 1.18f },
                    new ChapterNodeDef { Kind = NodeKind.SpringEvent, Name = "纹章圣泉" },
                    new ChapterNodeDef { Kind = NodeKind.CampShop, Name = "战前军需" },
                    new ChapterNodeDef { Kind = NodeKind.Boss, Name = boss.Name, Stage = boss, NodeScale = 1.28f }
                }
            };
        }
    }
}
