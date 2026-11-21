using System;

namespace Wujin.Sim
{
    /// <summary>《无尽纹章》全量战棋与商业化养成可调数值表（支持 JSON 导入导出与编辑器可视化实时调优）。</summary>
    [Serializable]
    public sealed class SrpgBalanceConfig
    {
        // --- 1. 战棋核心机制乘区 ---
        public float CounterStrongMul = 1.30f;      // 骑→剑→弓→骑 克制倍率
        public float CounterWeakMul = 0.80f;        // 被克制倍率
        public float MageVsShieldMul = 1.30f;       // 法师轰击重甲盾卫额外倍率
        public float HighGroundAtkMul = 1.25f;      // 高地增伤 +25%
        public float ForestDamageTakenMul = 0.75f;  // 森林承伤 -25%
        public float RiverAtkMul = 0.80f;           // 河流攻击 -20%
        public float FlankDmgBonus = 0.25f;         // 双人夹击增伤 +25%
        public float FlankCritBonus = 0.15f;        // 双人夹击额外暴击率 +15%
        public float CavalryChargePerCell = 0.08f;  // 骑兵每移动 1 格冲锋增伤 +8%
        public float ShieldCoverReduce = 0.30f;     // 盾卫邻格援护自身减伤 30%
        public float ArcherAssistCoef = 0.45f;      // ★3+ 弓手同袍协战追击倍率
        public float CollisionBonusCoef = 0.38f;    // 击退撞墙/撞人崩裂伤害倍率
        public float BaseCritDmg = 1.55f;           // 基础暴击伤害倍率
        public int MaxBattleRounds = 18;            // 单场最大大回合上限

        // --- 2. 奥义能量充能节奏 ---
        public int EnergyPerAction = 24;
        public int EnergyPerHitTaken = 14;
        public int EnergyPerKill = 26;

        // --- 3. 英雄等级与升星成长曲线 ---
        public float HeroLevelHpGrowth = 0.085f;    // 每升 1 级基础生命成长 (+8.5%)
        public float HeroLevelAtkGrowth = 0.082f;   // 每升 1 级基础攻击成长 (+8.2%)
        public float[] StarStatMul = { 1.00f, 1.00f, 1.22f, 1.48f, 1.80f, 2.20f }; // ★1~★5 全属性倍率
        public int[] StarShardNeed = { 0, 10, 25, 50, 90 }; // ★1→2, ★2→3, ★3→4, ★4→5 所需碎片

        // --- 4. 8 章 × 3 难度敌人成长锚点 ---
        public float[] ChapterEnemyScale = { 1.00f, 1.48f, 2.22f, 3.30f, 4.85f, 7.60f, 12.60f, 21.50f };
        public float EliteDifficultyMul = 1.45f;
        public float NightmareDifficultyMul = 2.05f;
        public float IntraChapterNodeSlope = 0.09f; // 章内每推进 1 个战斗节点的敌人增幅
        public float PostNodeHealRatio = 0.35f;     // 每节点战后存活英雄自动休整回血比例

        // --- 5. 抽卡与经济投放 ---
        public int SinglePullGem = 160;
        public int TenPullGem = 1500;
        public int FirstLegendPity = 15;            // 新手首张传说 15 抽必出破冰
        public int NormalLegendPity = 40;           // 常规传说保底抽数
        public float LegendRate = 0.045f;
        public float EpicRate = 0.24f;
        public int PatrolCapHours = 8;
        public int PatrolBaseGoldPerHour = 180;
        public int PatrolBaseSoulPerHour = 16;
    }

    public static class SrpgBalance
    {
        public static SrpgBalanceConfig Current { get; private set; } = new SrpgBalanceConfig();

        public static SrpgBalanceConfig CreateDefault() => new SrpgBalanceConfig();

        public static void Apply(SrpgBalanceConfig cfg)
        {
            if (cfg == null) cfg = new SrpgBalanceConfig();
            if (cfg.StarStatMul == null || cfg.StarStatMul.Length < 6)
                cfg.StarStatMul = new SrpgBalanceConfig().StarStatMul;
            if (cfg.StarShardNeed == null || cfg.StarShardNeed.Length < 5)
                cfg.StarShardNeed = new SrpgBalanceConfig().StarShardNeed;
            if (cfg.ChapterEnemyScale == null || cfg.ChapterEnemyScale.Length < 8)
                cfg.ChapterEnemyScale = new SrpgBalanceConfig().ChapterEnemyScale;
            Current = cfg;
        }
    }
}
