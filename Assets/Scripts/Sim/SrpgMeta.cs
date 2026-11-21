using System;
using System.Collections.Generic;

namespace Wujin.Sim
{
    [Serializable]
    public sealed class GearItem
    {
        public int Slot;        // 0..5 对应 EquipSlot
        public int Rarity;      // 1=绿, 2=蓝, 3=紫, 4=橙, 5=红
        public int Tier;        // 阶数 1..10
        public float MainPct;   // 主属性百分比加成
        public int SubKind;     // 副词条 SealStat 枚举值
        public float SubVal;    // 副词条数值
    }

    [Serializable]
    public sealed class SealItem
    {
        public int Uid;
        public int Rarity;      // 1=普通, 2=稀有, 3=史诗, 4=传说, 5=神话
        public int Stat;        // SealStat 枚举值
        public float Value;
    }

    [Serializable]
    public sealed class BannerAffix
    {
        public int Stat;        // BannerStat 枚举值
        public int Rarity;      // 1..5
        public float Value;
        public bool Locked;
    }

    [Serializable]
    public sealed class CampOffer
    {
        public int Kind;        // 0=地形券, 1=战术药剂, 2=全队修整回血+能量
        public int ItemId;
        public int Price;
        public bool Sold;
    }

    [Serializable]
    public sealed class ChapterRunData
    {
        public bool Active;
        public int Chapter;     // 1..8
        public int Diff;        // 0..2
        public int NodeIndex;   // 0..Nodes.Length-1
        public int RunGold;
        public int TotalDeaths;
        public int TotalRounds;
        public List<string> ModIds = new List<string>();
        public List<string> PendingLootChoices = new List<string>();
        public List<CampOffer> ShopOffers = new List<CampOffer>();
        public float[] HeroHpRatio = new float[SrpgCatalog.HeroCount];
        public int[] HeroEnergy = new int[SrpgCatalog.HeroCount];
        public int[] Tickets = new int[13];
        public int[] Potions = new int[4];
    }

    [Serializable]
    public sealed class SaveData
    {
        public int Version = 1;
        public string PlayerName = "纹章统帅";
        public int DayIndex;
        public long LastStaminaTs;
        public long PatrolLastTs;

        // 核心货币与物资
        public int Gold = 600;
        public int Soul = 45;
        public int Gem = 480;
        public int Scroll = 5;
        public int Iron = 60;
        public int SealDust = 30;
        public int BannerLock = 4;
        public int TomePage = 8;
        public int Stamina = 60;
        public int EquipBoxes = 3;

        // 20 英雄养成
        public int[] HeroLv = new int[SrpgCatalog.HeroCount];
        public int[] HeroStar = new int[SrpgCatalog.HeroCount];
        public int[] HeroShards = new int[SrpgCatalog.HeroCount];
        public List<int> Squad = new List<int>();

        // 圣殿祈愿
        public int WishHero = (int)HeroId.Rosa;
        public int PullTotal;
        public int PityCount;
        public bool FirstLegendGot;
        public int RecruitCredits;
        public int FreePullToday;
        public int[] WeeklyShardBought = new int[SrpgCatalog.HeroCount];

        // 6 槽军团战备锻造与开箱
        public int[] GearForgeLv = new int[6];
        public GearItem[] EquippedGears = new GearItem[6];
        public GearItem PendingGear;
        public bool HasPendingGear;
        public int AutoMeltMaxRarity = 1;
        public int ChestLevel = 1;
        public int ChestOpenedCount;

        // 24 孔圣印矩阵
        public SealItem[] SocketSeals = new SealItem[24];
        public List<SealItem> BagSeals = new List<SealItem>();
        public int NextSealUid = 100;

        // 誓约战旗 & 皇家战术学院
        public int BannerTier = 1;
        public BannerAffix[] BannerAffixes = new BannerAffix[4];
        public int[] TechLv = new int[8];

        // 战役进度与断点续战
        public int SelectedChapter = 1;
        public int SelectedDiff = 0;
        public int[] ClearedChapterByDiff = new int[3]; // [Normal, Elite, Nightmare]
        public int[] ChapterStars = new int[24];        // diff * 8 + (ch - 1)
        public bool[] StarBoxClaimed = new bool[24];
        public ChapterRunData Run = new ChapterRunData();

        // 试炼、巡逻、七日庆典、任务、图鉴、排行
        public int EndlessBestWave;
        public int SignDays = 1;
        public bool SignClaimedToday;
        public int[] DailyProg = new int[6];
        public bool[] DailyClaimed = new bool[6];
        public bool[] SeenEnemies = new bool[SrpgCatalog.EnemyCount];
        public bool[] CodexClaimed = new bool[SrpgCatalog.EnemyCount];
        public bool[] SeenTerrains = new bool[13];
        public bool[] TerrainCodexClaimed = new bool[13];
        public bool[] RankMilestoneClaimed = new bool[8];
        public int RankLikesToday;

        // 设置
        public int Sound = 1;
        public int Music = 1;
        public int SpeedMode = 1; // 1, 2, 3
        public int AutoUlt = 0;
    }

    public struct PullResult
    {
        public HeroId Hero;
        public bool IsNew;
        public int ShardsConverted;
    }

    public static class SrpgMeta
    {
        public const int StaminaMax = 60;
        public const int BattleStaminaCost = 5;
        public const int SweepStaminaCost = 5;
        public const int CreditsPerPull = 10;
        public const int WeeklyHalfCap = 15;

        public static readonly HeroId[] Starters = { HeroId.Ray, HeroId.Hill, HeroId.Gron };

        public static readonly string[] EquipSlotNames =
        {
            "破晓圣剑", "圣堂塔盾", "疾风战靴", "星辉徽戒", "统帅战盔", "秘林披风"
        };

        public static readonly string[] EquipSlotIcons =
        {
            "ic_eq_sword", "ic_eq_shield", "ic_eq_boots", "ic_eq_ring", "ic_eq_helm", "ic_eq_cloak"
        };

        public static readonly string[] TechNames =
        {
            "军团扩编", "沙盘先机", "兵种专精", "包夹战法", "疾行军令", "战地军需", "纹章充能", "王城巡逻"
        };

        public static readonly int[] TechMaxLv = { 3, 3, 5, 5, 5, 5, 5, 5 };

        public static SaveData NewSave(long nowUnixSec)
        {
            var s = new SaveData
            {
                LastStaminaTs = nowUnixSec,
                PatrolLastTs = nowUnixSec - 3600 * 2 // 新档自带 2 小时巡逻箱可体验领取
            };
            foreach (var h in Starters)
            {
                int idx = (int)h;
                s.HeroLv[idx] = 1;
                s.HeroStar[idx] = 1;
                s.Squad.Add(idx);
            }
            // 默认赠送高地、森林基础图鉴可见与 2 枚新手圣印
            s.SeenTerrains[(int)TerrainId.High] = true;
            s.SeenTerrains[(int)TerrainId.Forest] = true;
            s.SeenEnemies[(int)EnemyId.Slime] = true;

            Normalize(s);
            return s;
        }

        public static void Normalize(SaveData s)
        {
            if (s == null) return;
            s.HeroLv = Resize(s.HeroLv, SrpgCatalog.HeroCount);
            s.HeroStar = Resize(s.HeroStar, SrpgCatalog.HeroCount);
            s.HeroShards = Resize(s.HeroShards, SrpgCatalog.HeroCount);
            s.WeeklyShardBought = Resize(s.WeeklyShardBought, SrpgCatalog.HeroCount);
            s.GearForgeLv = Resize(s.GearForgeLv, 6);
            s.EquippedGears = ResizeObj(s.EquippedGears, 6);
            s.SocketSeals = ResizeObj(s.SocketSeals, 24);
            if (s.BagSeals == null) s.BagSeals = new List<SealItem>();
            if (s.BannerAffixes == null || s.BannerAffixes.Length != 4)
            {
                s.BannerAffixes = new BannerAffix[4];
                for (int i = 0; i < 4; i++)
                    s.BannerAffixes[i] = new BannerAffix { Stat = i % 7, Rarity = 1, Value = 0.04f };
            }
            else
            {
                for (int i = 0; i < 4; i++)
                    if (s.BannerAffixes[i] == null || s.BannerAffixes[i].Rarity <= 0)
                        s.BannerAffixes[i] = new BannerAffix { Stat = i % 7, Rarity = 1, Value = 0.04f };
            }
            s.TechLv = Resize(s.TechLv, 8);
            s.ClearedChapterByDiff = Resize(s.ClearedChapterByDiff, 3);
            s.ChapterStars = Resize(s.ChapterStars, 24);
            s.StarBoxClaimed = ResizeBool(s.StarBoxClaimed, 24);
            s.DailyProg = Resize(s.DailyProg, 6);
            s.DailyClaimed = ResizeBool(s.DailyClaimed, 6);
            s.SeenEnemies = ResizeBool(s.SeenEnemies, SrpgCatalog.EnemyCount);
            s.CodexClaimed = ResizeBool(s.CodexClaimed, SrpgCatalog.EnemyCount);
            s.SeenTerrains = ResizeBool(s.SeenTerrains, 13);
            s.TerrainCodexClaimed = ResizeBool(s.TerrainCodexClaimed, 13);
            s.RankMilestoneClaimed = ResizeBool(s.RankMilestoneClaimed, 8);

            if (s.Squad == null) s.Squad = new List<int>();
            foreach (var st in Starters)
            {
                int idx = (int)st;
                if (s.HeroStar[idx] <= 0) { s.HeroStar[idx] = 1; s.HeroLv[idx] = 1; }
            }
            s.Squad.RemoveAll(id => id < 0 || id >= SrpgCatalog.HeroCount || s.HeroStar[id] <= 0);
            if (s.Squad.Count == 0)
                foreach (var st in Starters) s.Squad.Add((int)st);

            int cap = MaxDeployCap(s);
            while (s.Squad.Count > cap) s.Squad.RemoveAt(s.Squad.Count - 1);
            // 自动补位已拥有英雄
            if (s.Squad.Count < cap)
            {
                for (int i = 0; i < SrpgCatalog.HeroCount && s.Squad.Count < cap; i++)
                    if (s.HeroStar[i] > 0 && !s.Squad.Contains(i)) s.Squad.Add(i);
            }

            if (s.Run == null) s.Run = new ChapterRunData();
            s.Run.HeroHpRatio = ResizeFloat(s.Run.HeroHpRatio, SrpgCatalog.HeroCount, 1f);
            s.Run.HeroEnergy = Resize(s.Run.HeroEnergy, SrpgCatalog.HeroCount);
            s.Run.Tickets = Resize(s.Run.Tickets, 13);
            s.Run.Potions = Resize(s.Run.Potions, 4);
            if (s.Run.ModIds == null) s.Run.ModIds = new List<string>();
            if (s.Run.PendingLootChoices == null) s.Run.PendingLootChoices = new List<string>();
            if (s.Run.ShopOffers == null) s.Run.ShopOffers = new List<CampOffer>();
            if (s.SelectedChapter < 1 || s.SelectedChapter > SrpgCatalog.ChapterCount) s.SelectedChapter = 1;
            if (s.SpeedMode < 1 || s.SpeedMode > 3) s.SpeedMode = 1;
        }

        public static void RollDay(SaveData s, int todayIndex)
        {
            if (s.DayIndex == todayIndex) return;
            bool wasInit = s.DayIndex > 0;
            if (wasInit && todayIndex > s.DayIndex && s.SignClaimedToday && s.SignDays < 7)
                s.SignDays++;
            s.DayIndex = todayIndex;
            s.SignClaimedToday = false;
            s.FreePullToday = 1;
            s.RankLikesToday = 0;
            Array.Clear(s.DailyProg, 0, s.DailyProg.Length);
            Array.Clear(s.DailyClaimed, 0, s.DailyClaimed.Length);
            if (todayIndex % 7 == 0)
                Array.Clear(s.WeeklyShardBought, 0, s.WeeklyShardBought.Length);
        }

        public static void RegenStamina(SaveData s, long nowSec)
        {
            if (s.LastStaminaTs <= 0) { s.LastStaminaTs = nowSec; return; }
            if (s.Stamina >= StaminaMax) { s.LastStaminaTs = nowSec; return; }
            long elapsed = nowSec - s.LastStaminaTs;
            if (elapsed >= 300)
            {
                int add = (int)(elapsed / 300);
                s.Stamina = Math.Min(StaminaMax, s.Stamina + add);
                s.LastStaminaTs += add * 300L;
            }
        }

        // ==================== 1. 英雄养成、升星与 100% 免费无损重置 ====================

        public static bool IsOwned(SaveData s, HeroId h) => s.HeroStar[(int)h] > 0;

        public static int MaxDeployCap(SaveData s) => Math.Min(6, 3 + Math.Max(0, Math.Min(3, s.TechLv[(int)TechKind.DeployCap])));

        public static int LevelUpSoulCost(int curLv) => 5 + curLv * 4 + (curLv / 5) * 8;
        public static int LevelUpGoldCost(int curLv) => 50 + curLv * 45;

        public static bool LevelUpHero(SaveData s, HeroId h)
        {
            int idx = (int)h;
            if (s.HeroStar[idx] <= 0 || s.HeroLv[idx] >= 30) return false;
            int soulCost = LevelUpSoulCost(s.HeroLv[idx]);
            int goldCost = LevelUpGoldCost(s.HeroLv[idx]);
            if (s.Soul < soulCost || s.Gold < goldCost) return false;

            s.Soul -= soulCost;
            s.Gold -= goldCost;
            s.HeroLv[idx]++;
            s.DailyProg[1]++;
            return true;
        }

        public static int ShardNeedForNextStar(int curStar)
        {
            var arr = SrpgBalance.Current.StarShardNeed;
            return curStar >= 1 && curStar < 5 ? arr[curStar] : 0;
        }

        public static bool StarUpHero(SaveData s, HeroId h)
        {
            int idx = (int)h;
            int st = s.HeroStar[idx];
            if (st <= 0 || st >= 5) return false;
            int need = ShardNeedForNextStar(st);
            if (s.HeroShards[idx] < need) return false;
            s.HeroShards[idx] -= need;
            s.HeroStar[idx]++;
            s.DailyProg[1]++;
            return true;
        }

        /// <summary>100% 免费无损重置英雄等级，全额退还已投入的全部魂晶与金币！</summary>
        public static bool ResetHeroLevel(SaveData s, HeroId h, out int refundSoul, out int refundGold)
        {
            refundSoul = 0;
            refundGold = 0;
            int idx = (int)h;
            int lv = s.HeroLv[idx];
            if (s.HeroStar[idx] <= 0 || lv <= 1) return false;
            for (int k = 1; k < lv; k++)
            {
                refundSoul += LevelUpSoulCost(k);
                refundGold += LevelUpGoldCost(k);
            }
            s.HeroLv[idx] = 1;
            s.Soul += refundSoul;
            s.Gold += refundGold;
            return true;
        }

        public static bool ToggleSquadHero(SaveData s, HeroId h)
        {
            int idx = (int)h;
            if (s.HeroStar[idx] <= 0) return false;
            if (s.Squad.Contains(idx))
            {
                if (s.Squad.Count <= 1) return false;
                s.Squad.Remove(idx);
                return true;
            }
            if (s.Squad.Count >= MaxDeployCap(s))
                s.Squad.RemoveAt(s.Squad.Count - 1);
            s.Squad.Add(idx);
            return true;
        }

        // ==================== 2. 圣殿祈愿抽卡、心愿保底与半价碎片店 ====================

        public static List<PullResult> Recruit(SaveData s, int count, bool freeAdOrDaily, Rng rng)
        {
            var res = new List<PullResult>();
            var bal = SrpgBalance.Current;

            if (!freeAdOrDaily)
            {
                if (s.Scroll >= count)
                {
                    s.Scroll -= count;
                }
                else
                {
                    int needScroll = count - s.Scroll;
                    int gemCost = count == 10 && s.Scroll == 0 ? bal.TenPullGem : needScroll * bal.SinglePullGem;
                    if (s.Gem < gemCost) return res;
                    s.Scroll = 0;
                    s.Gem -= gemCost;
                }
            }
            else if (s.FreePullToday > 0)
            {
                s.FreePullToday = 0;
            }

            for (int i = 0; i < count; i++)
            {
                s.PullTotal++;
                s.PityCount++;
                s.RecruitCredits += CreditsPerPull;
                s.DailyProg[2]++;

                int pityCap = s.FirstLegendGot ? bal.NormalLegendPity : bal.FirstLegendPity;
                HeroRarity targetRarity;
                if (s.PityCount >= pityCap || rng.Chance(bal.LegendRate))
                {
                    targetRarity = HeroRarity.Legend;
                    s.PityCount = 0;
                    s.FirstLegendGot = true;
                }
                else if ((i == 9 && count == 10 && !res.Exists(x => SrpgCatalog.Hero(x.Hero).Rarity >= HeroRarity.Epic)) || rng.Chance(bal.EpicRate))
                {
                    targetRarity = HeroRarity.Epic;
                }
                else
                {
                    targetRarity = HeroRarity.Rare;
                }

                HeroId picked = PickHeroByRarity(s, targetRarity, rng);
                res.Add(GrantHeroOrShards(s, picked, targetRarity == HeroRarity.Legend ? 20 : targetRarity == HeroRarity.Epic ? 12 : 8));
            }
            return res;
        }

        static HeroId PickHeroByRarity(SaveData s, HeroRarity rarity, Rng rng)
        {
            if (rarity == HeroRarity.Legend && s.WishHero >= 0 && s.WishHero < SrpgCatalog.HeroCount)
            {
                var wish = (HeroId)s.WishHero;
                if (SrpgCatalog.Hero(wish).Rarity == HeroRarity.Legend && rng.Chance(0.55f))
                    return wish;
            }
            var pool = new List<HeroId>();
            for (int i = 0; i < SrpgCatalog.HeroCount; i++)
                if (SrpgCatalog.Heroes[i].Rarity == rarity)
                    pool.Add((HeroId)i);
            return pool[rng.Range(0, pool.Count)];
        }

        public static PullResult GrantHeroOrShards(SaveData s, HeroId h, int dupShards = 10)
        {
            int idx = (int)h;
            if (s.HeroStar[idx] <= 0)
            {
                s.HeroStar[idx] = 1;
                s.HeroLv[idx] = 1;
                if (s.Squad.Count < MaxDeployCap(s) && !s.Squad.Contains(idx))
                    s.Squad.Add(idx);
                return new PullResult { Hero = h, IsNew = true, ShardsConverted = 0 };
            }
            s.HeroShards[idx] += dupShards;
            return new PullResult { Hero = h, IsNew = false, ShardsConverted = dupShards };
        }

        public static int ShardCreditPrice(SaveData s, HeroId h)
        {
            var r = SrpgCatalog.Hero(h).Rarity;
            int baseCost = r == HeroRarity.Legend ? 40 : r == HeroRarity.Epic ? 24 : 12;
            return s.WeeklyShardBought[(int)h] < WeeklyHalfCap ? baseCost / 2 : baseCost;
        }

        public static bool ExchangeShardWithCredits(SaveData s, HeroId h, int count = 5)
        {
            int idx = (int)h;
            if (s.HeroStar[idx] <= 0) return false;
            int total = 0;
            for (int i = 0; i < count; i++)
            {
                int r = SrpgCatalog.Hero(h).Rarity == HeroRarity.Legend ? 40 : SrpgCatalog.Hero(h).Rarity == HeroRarity.Epic ? 24 : 12;
                total += (s.WeeklyShardBought[idx] + i < WeeklyHalfCap) ? r / 2 : r;
            }
            if (s.RecruitCredits < total) return false;
            s.RecruitCredits -= total;
            s.WeeklyShardBought[idx] += count;
            s.HeroShards[idx] += count;
            return true;
        }

        // ==================== 3. 6 部位军团战备锻造与宝箱开箱熔炼 ====================

        public static int ForgeCap(SaveData s) => 5 + TotalClearedChapters(s) * 4;
        public static int ForgeIronCost(int lv) => 8 + lv * 5;
        public static int ForgeGoldCost(int lv) => 80 + lv * 55;

        public static bool ForgeGearSlot(SaveData s, int slot)
        {
            if (slot < 0 || slot >= 6) return false;
            int lv = s.GearForgeLv[slot];
            if (lv >= ForgeCap(s)) return false;
            int iron = ForgeIronCost(lv), gold = ForgeGoldCost(lv);
            if (s.Iron < iron || s.Gold < gold) return false;
            s.Iron -= iron;
            s.Gold -= gold;
            s.GearForgeLv[slot]++;
            s.DailyProg[3]++;
            return true;
        }

        public static bool OpenEquipBox(SaveData s, Rng rng)
        {
            if (s.EquipBoxes <= 0 || s.HasPendingGear) return false;
            s.EquipBoxes--;
            s.ChestOpenedCount++;
            if (s.ChestOpenedCount % 12 == 0 && s.ChestLevel < 10) s.ChestLevel++;

            int slot = rng.Range(0, 6);
            float roll = rng.NextF() + s.ChestLevel * 0.03f;
            int rarity = roll > 0.96f ? 5 : roll > 0.82f ? 4 : roll > 0.55f ? 3 : roll > 0.25f ? 2 : 1;
            int tier = Math.Max(1, TotalClearedChapters(s) + 1);
            float mainPct = (0.04f + rarity * 0.035f) * (1f + (tier - 1) * 0.14f);
            int subKind = rng.Range(2, 10);
            float subVal = 0.03f + rarity * 0.022f;

            var item = new GearItem { Slot = slot, Rarity = rarity, Tier = tier, MainPct = mainPct, SubKind = subKind, SubVal = subVal };
            var cur = s.EquippedGears[slot];

            // 若开启低品质自动熔炼且明显弱于当前穿戴，直接熔炼成铁矿与金币
            if (cur != null && cur.Rarity > 0 && rarity <= s.AutoMeltMaxRarity && item.MainPct <= cur.MainPct)
            {
                s.Iron += 6 * rarity;
                s.Gold += 45 * rarity;
                return true;
            }

            s.PendingGear = item;
            s.HasPendingGear = true;
            return true;
        }

        public static void AcceptPendingGear(SaveData s)
        {
            if (!s.HasPendingGear || s.PendingGear == null) return;
            var old = s.EquippedGears[s.PendingGear.Slot];
            s.EquippedGears[s.PendingGear.Slot] = s.PendingGear;
            s.PendingGear = null;
            s.HasPendingGear = false;
            if (old != null && old.Rarity > 0)
            {
                s.Iron += 5 * old.Rarity;
                s.Gold += 35 * old.Rarity;
            }
        }

        public static void MeltPendingGear(SaveData s)
        {
            if (!s.HasPendingGear || s.PendingGear == null) return;
            int r = Math.Max(1, s.PendingGear.Rarity);
            s.Iron += 6 * r;
            s.Gold += 45 * r;
            s.PendingGear = null;
            s.HasPendingGear = false;
        }

        // ==================== 4. 24 孔圣印镶嵌、五合一升阶与洗炼 ====================

        public static SealItem CreateRandomSeal(SaveData s, int rarity, Rng rng)
        {
            int r = Math.Max(1, Math.Min(5, rarity));
            int stat = rng.Range(0, 10);
            float val = BaseSealVal((SealStat)stat) * (0.75f + r * 0.42f);
            return new SealItem { Uid = s.NextSealUid++, Rarity = r, Stat = stat, Value = val };
        }

        static float BaseSealVal(SealStat st)
        {
            switch (st)
            {
                case SealStat.InitEnergy: return 6f;
                case SealStat.HighGroundDmg:
                case SealStat.FlankDmg:
                case SealStat.BossDmg: return 0.06f;
                case SealStat.ChargePerCell: return 0.025f;
                default: return 0.045f;
            }
        }

        public static string SealStatText(SealStat st, float val)
        {
            switch (st)
            {
                case SealStat.AtkPct: return $"全军攻击 +{val * 100f:0.#}%";
                case SealStat.HpPct: return $"全军生命 +{val * 100f:0.#}%";
                case SealStat.HighGroundDmg: return $"高地增伤 +{val * 100f:0.#}%";
                case SealStat.ForestMitigate: return $"森林免伤 +{val * 100f:0.#}%";
                case SealStat.ChargePerCell: return $"冲锋每格 +{val * 100f:0.#}%";
                case SealStat.FlankDmg: return $"夹击协战 +{val * 100f:0.#}%";
                case SealStat.InitEnergy: return $"初始能量 +{(int)Math.Round(val)}";
                case SealStat.KillHealPct: return $"击杀回血 +{val * 100f:0.#}%";
                case SealStat.BossDmg: return $"首领增伤 +{val * 100f:0.#}%";
                case SealStat.CritRate: return $"全军暴击 +{val * 100f:0.#}%";
                default: return $"战力加成 +{val * 100f:0.#}%";
            }
        }

        public static bool EquipSealFromBag(SaveData s, int bagIdx, int socketIdx)
        {
            if (bagIdx < 0 || bagIdx >= s.BagSeals.Count || socketIdx < 0 || socketIdx >= 24) return false;
            var item = s.BagSeals[bagIdx];
            s.BagSeals.RemoveAt(bagIdx);
            var old = s.SocketSeals[socketIdx];
            if (old != null && old.Rarity > 0) s.BagSeals.Add(old);
            s.SocketSeals[socketIdx] = item;
            return true;
        }

        public static int MergeBagSealsFiveInOne(SaveData s, Rng rng)
        {
            int merged = 0;
            for (int r = 1; r <= 4; r++)
            {
                while (true)
                {
                    var indices = new List<int>();
                    for (int i = 0; i < s.BagSeals.Count && indices.Count < 5; i++)
                        if (s.BagSeals[i].Rarity == r) indices.Add(i);
                    if (indices.Count < 5) break;
                    for (int k = indices.Count - 1; k >= 0; k--)
                        s.BagSeals.RemoveAt(indices[k]);
                    s.BagSeals.Add(CreateRandomSeal(s, r + 1, rng));
                    merged++;
                }
            }
            return merged;
        }

        public static bool ReforgeSocketSeal(SaveData s, int socketIdx, Rng rng)
        {
            if (socketIdx < 0 || socketIdx >= 24) return false;
            var cur = s.SocketSeals[socketIdx];
            if (cur == null || cur.Rarity <= 0) return false;
            int cost = 10 * cur.Rarity;
            if (s.SealDust < cost) return false;
            s.SealDust -= cost;
            int nextStat = (cur.Stat + rng.Range(1, 9)) % 10;
            cur.Stat = nextStat;
            cur.Value = BaseSealVal((SealStat)nextStat) * (0.75f + cur.Rarity * 0.42f);
            return true;
        }

        // ==================== 5. 誓约战旗锁定洗炼 & 皇家战术学院 ====================

        public static string BannerStatText(BannerStat st, float val)
        {
            switch (st)
            {
                case BannerStat.AllAtkPct: return $"战旗攻击 +{val * 100f:0.#}%";
                case BannerStat.AllHpPct: return $"战旗生命 +{val * 100f:0.#}%";
                case BannerStat.CritDmg: return $"暴击伤害 +{val * 100f:0.#}%";
                case BannerStat.CounterBonus: return $"克制增伤 +{val * 100f:0.#}%";
                case BannerStat.SkillDmg: return $"战技威力 +{val * 100f:0.#}%";
                case BannerStat.UltDmg: return $"奥义威力 +{val * 100f:0.#}%";
                case BannerStat.DamageReduce: return $"全队免伤 +{val * 100f:0.#}%";
                default: return $"战旗加成 +{val * 100f:0.#}%";
            }
        }

        public static bool UpgradeBannerTier(SaveData s)
        {
            if (s.BannerTier >= 5) return false;
            int soulCost = 35 * s.BannerTier;
            int goldCost = 300 * s.BannerTier;
            if (s.Soul < soulCost || s.Gold < goldCost) return false;
            s.Soul -= soulCost;
            s.Gold -= goldCost;
            s.BannerTier++;
            return true;
        }

        public static bool RerollBanner(SaveData s, Rng rng)
        {
            int lockedCount = 0;
            for (int i = 0; i < 4; i++) if (s.BannerAffixes[i].Locked) lockedCount++;
            if (lockedCount >= 4) return false;
            int goldCost = 120;
            if (s.Gold < goldCost || s.BannerLock < lockedCount) return false;

            s.Gold -= goldCost;
            s.BannerLock -= lockedCount;
            for (int i = 0; i < 4; i++)
            {
                if (s.BannerAffixes[i].Locked) continue;
                int rar = Math.Min(5, 1 + rng.Range(0, s.BannerTier + 1));
                int st = rng.Range(0, 7);
                s.BannerAffixes[i].Rarity = rar;
                s.BannerAffixes[i].Stat = st;
                s.BannerAffixes[i].Value = 0.03f + rar * 0.028f;
            }
            return true;
        }

        public static int TechCostPage(TechKind k, int curLv) => (k == TechKind.DeployCap ? 4 : 2) + curLv * 3;
        public static int TechCostGold(TechKind k, int curLv) => (k == TechKind.DeployCap ? 260 : 140) + curLv * 180;

        public static string TechDesc(TechKind k, int lv)
        {
            switch (k)
            {
                case TechKind.DeployCap: return $"棋盘最大上阵人数：{3 + lv} 人（上限 6 人）";
                case TechKind.StartTickets: return $"每章开局赠送随机地形券 +{lv} 张";
                case TechKind.CounterMastery: return $"兵种克制增伤额外 +{lv * 6}%";
                case TechKind.FlankMastery: return $"夹击与同袍协战增伤 +{lv * 7}%";
                case TechKind.MarchSpeed: return $"全军先攻速度 +{lv}";
                case TechKind.CampFund: return $"每章开局营地金币 +{lv * 15}";
                case TechKind.EmblemCharge: return $"全军开局初始奥义能量 +{lv * 8}";
                case TechKind.PatrolYield: return $"王城离线巡逻产出 +{lv * 12}%";
                default: return "";
            }
        }

        public static bool UpgradeTech(SaveData s, TechKind k)
        {
            int idx = (int)k;
            int lv = s.TechLv[idx];
            if (lv >= TechMaxLv[idx]) return false;
            int page = TechCostPage(k, lv), gold = TechCostGold(k, lv);
            if (s.TomePage < page || s.Gold < gold) return false;
            s.TomePage -= page;
            s.Gold -= gold;
            s.TechLv[idx]++;
            Normalize(s);
            return true;
        }

        // ==================== 6. 构建军团战斗载荷与总战力计算 ====================

        public static ArmyLoadout BuildArmyLoadout(SaveData s, bool includeActiveRun = false)
        {
            Normalize(s);
            var lo = new ArmyLoadout
            {
                MaxDeploy = MaxDeployCap(s),
                HeroLv = (int[])s.HeroLv.Clone(),
                HeroStar = (int[])s.HeroStar.Clone()
            };

            var bench = new List<HeroId>();
            foreach (var id in s.Squad)
                if (id >= 0 && id < SrpgCatalog.HeroCount && s.HeroStar[id] > 0)
                    bench.Add((HeroId)id);
            lo.Bench = bench.ToArray();

            // 6 槽锻造与穿戴词条
            for (int i = 0; i < 6; i++)
            {
                int flv = s.GearForgeLv[i];
                if (i == 0 || i == 3 || i == 5) lo.GlobalAtkPct += flv * 0.028f;
                else lo.GlobalHpPct += flv * 0.032f;
                if (i == 1 || i == 4) lo.GlobalDefPct += flv * 0.03f;
                if (i == 2) lo.BonusSpd += flv / 4;

                var g = s.EquippedGears[i];
                if (g != null && g.Rarity > 0)
                {
                    if (i == 0 || i == 3 || i == 5) lo.GlobalAtkPct += g.MainPct;
                    else lo.GlobalHpPct += g.MainPct;
                    ApplySealStatToLoadout(lo, (SealStat)g.SubKind, g.SubVal);
                }
            }

            // 24 孔圣印
            for (int i = 0; i < 24; i++)
            {
                var seal = s.SocketSeals[i];
                if (seal != null && seal.Rarity > 0)
                    ApplySealStatToLoadout(lo, (SealStat)seal.Stat, seal.Value);
            }

            // 誓约战旗
            lo.HasBannerRescue = s.BannerTier >= 2;
            lo.GlobalAtkPct += (s.BannerTier - 1) * 0.04f;
            lo.GlobalHpPct += (s.BannerTier - 1) * 0.04f;
            for (int i = 0; i < 4; i++)
            {
                var af = s.BannerAffixes[i];
                if (af == null) continue;
                switch ((BannerStat)af.Stat)
                {
                    case BannerStat.AllAtkPct: lo.GlobalAtkPct += af.Value; break;
                    case BannerStat.AllHpPct: lo.GlobalHpPct += af.Value; break;
                    case BannerStat.CritDmg: lo.BonusCritDmg += af.Value; break;
                    case BannerStat.CounterBonus: lo.CounterBonusAdd += af.Value; break;
                    case BannerStat.SkillDmg: lo.SkillDmgAdd += af.Value; break;
                    case BannerStat.UltDmg: lo.UltDmgAdd += af.Value; break;
                    case BannerStat.DamageReduce: lo.DamageReduceAdd += af.Value * 0.6f; break;
                }
            }

            // 皇家战术学院科技
            lo.CounterBonusAdd += s.TechLv[(int)TechKind.CounterMastery] * 0.06f;
            lo.FlankDmgAdd += s.TechLv[(int)TechKind.FlankMastery] * 0.07f;
            lo.BonusSpd += s.TechLv[(int)TechKind.MarchSpeed];
            lo.InitEnergyAdd += s.TechLv[(int)TechKind.EmblemCharge] * 8;

            // 单局章节 Run 继承
            if (includeActiveRun && s.Run != null && s.Run.Active)
            {
                lo.RunModIds.AddRange(s.Run.ModIds);
                for (int i = 0; i < SrpgCatalog.HeroCount; i++)
                {
                    lo.CarryHpRatio[(HeroId)i] = s.Run.HeroHpRatio[i] > 0f ? s.Run.HeroHpRatio[i] : 1f;
                    lo.CarryEnergy[(HeroId)i] = s.Run.HeroEnergy[i];
                }
                Array.Copy(s.Run.Tickets, lo.TerrainTickets, Math.Min(lo.TerrainTickets.Length, s.Run.Tickets.Length));
                Array.Copy(s.Run.Potions, lo.Potions, Math.Min(lo.Potions.Length, s.Run.Potions.Length));
            }
            return lo;
        }

        static void ApplySealStatToLoadout(ArmyLoadout lo, SealStat st, float val)
        {
            switch (st)
            {
                case SealStat.AtkPct: lo.GlobalAtkPct += val; break;
                case SealStat.HpPct: lo.GlobalHpPct += val; break;
                case SealStat.HighGroundDmg: lo.HighGroundAdd += val; break;
                case SealStat.ForestMitigate: lo.ForestMitigateAdd += val; break;
                case SealStat.ChargePerCell: lo.ChargePerCellAdd += val; break;
                case SealStat.FlankDmg: lo.FlankDmgAdd += val; break;
                case SealStat.InitEnergy: lo.InitEnergyAdd += (int)Math.Round(val); break;
                case SealStat.KillHealPct: lo.KillHealPct += val; break;
                case SealStat.BossDmg: lo.BossDmgAdd += val; break;
                case SealStat.CritRate: lo.BonusCrit += val; break;
            }
        }

        public static int CalcTotalPower(SaveData s)
        {
            var lo = BuildArmyLoadout(s, false);
            var bal = SrpgBalance.Current;
            double sum = 0;
            foreach (var h in lo.Bench)
            {
                var def = SrpgCatalog.Hero(h);
                int lv = Math.Max(1, lo.HeroLv[(int)h]);
                int star = Math.Max(1, lo.HeroStar[(int)h]);
                double hp = def.BaseHp * (1.0 + bal.HeroLevelHpGrowth * (lv - 1)) * bal.StarStatMul[star] * (1.0 + lo.GlobalHpPct);
                double atk = def.BaseAtk * (1.0 + bal.HeroLevelAtkGrowth * (lv - 1)) * bal.StarStatMul[star] * (1.0 + lo.GlobalAtkPct);
                double mult = 1.0 + lo.BonusCrit * 0.6 + lo.SkillDmgAdd * 0.4 + lo.CounterBonusAdd * 0.3 + lo.FlankDmgAdd * 0.3;
                sum += (hp * 0.35 + atk * 4.2 + (def.BaseSpd + lo.BonusSpd) * 12.0) * mult;
            }
            return Math.Max(100, (int)Math.Round(sum));
        }

        // ==================== 7. 章节节点推进制（开始、节点战斗、纹章三选一、营地、扫荡） ====================

        public static bool IsChapterUnlocked(SaveData s, int chapter1Based, Difficulty diff)
        {
            if (diff == Difficulty.Normal)
                return chapter1Based <= 1 || s.ClearedChapterByDiff[0] >= chapter1Based - 1;
            if (diff == Difficulty.Elite)
                return s.ClearedChapterByDiff[0] >= chapter1Based && (chapter1Based <= 1 || s.ClearedChapterByDiff[1] >= chapter1Based - 1);
            return s.ClearedChapterByDiff[1] >= chapter1Based && (chapter1Based <= 1 || s.ClearedChapterByDiff[2] >= chapter1Based - 1);
        }

        public static int GetChapterStars(SaveData s, int chapter1Based, Difficulty diff)
            => s.ChapterStars[(int)diff * 8 + (chapter1Based - 1)];

        public static float CalcChapterNodeScale(int chapter1Based, Difficulty diff, float nodeScale)
        {
            var bal = SrpgBalance.Current;
            float baseScale = bal.ChapterEnemyScale[Math.Max(0, Math.Min(7, chapter1Based - 1))];
            float diffMul = diff == Difficulty.Nightmare ? bal.NightmareDifficultyMul : diff == Difficulty.Elite ? bal.EliteDifficultyMul : 1f;
            return baseScale * diffMul * nodeScale;
        }

        public static bool StartChapterRun(SaveData s, int chapter1Based, Difficulty diff, Rng rng)
        {
            Normalize(s);
            if (!IsChapterUnlocked(s, chapter1Based, diff)) return false;
            if (s.Stamina < BattleStaminaCost) return false;
            s.Stamina -= BattleStaminaCost;

            var ch = SrpgCatalog.Chapter(chapter1Based);
            var run = new ChapterRunData
            {
                Active = true,
                Chapter = chapter1Based,
                Diff = (int)diff,
                NodeIndex = 0,
                RunGold = 25 + s.TechLv[(int)TechKind.CampFund] * 15,
                HeroHpRatio = new float[SrpgCatalog.HeroCount],
                HeroEnergy = new int[SrpgCatalog.HeroCount],
                Tickets = new int[13],
                Potions = new int[4]
            };
            for (int i = 0; i < SrpgCatalog.HeroCount; i++)
            {
                run.HeroHpRatio[i] = 1f;
                run.HeroEnergy[i] = Math.Min(100, s.TechLv[(int)TechKind.EmblemCharge] * 8);
            }

            // 开局保底赠送 1 张本章核心地形券 + 战术学院额外赠送 + 1 瓶圣愈药剂
            run.Tickets[(int)ch.ShopTerrains[0]] += 1;
            int bonusTickets = s.TechLv[(int)TechKind.StartTickets];
            for (int i = 0; i < bonusTickets; i++)
                run.Tickets[(int)ch.ShopTerrains[rng.Range(0, ch.ShopTerrains.Length)]]++;
            run.Potions[(int)PotionId.HealFlask] = 1;

            s.Run = run;
            s.SelectedChapter = chapter1Based;
            s.SelectedDiff = (int)diff;
            return true;
        }

        public static SrpgBattle CreateBattleForCurrentNode(SaveData s, int seed)
        {
            if (s.Run == null || !s.Run.Active) return null;
            var ch = SrpgCatalog.Chapter(s.Run.Chapter);
            var node = ch.Nodes[Math.Max(0, Math.Min(ch.Nodes.Length - 1, s.Run.NodeIndex))];
            if (node.Stage == null) return null;

            // 记录图鉴可见
            if (node.Stage.Terrains != null)
                foreach (var t in node.Stage.Terrains)
                    s.SeenTerrains[(int)t.Kind] = true;
            if (node.Stage.Enemies != null)
                foreach (var e in node.Stage.Enemies)
                    s.SeenEnemies[(int)e.Enemy] = true;

            var lo = BuildArmyLoadout(s, includeActiveRun: true);
            float scale = CalcChapterNodeScale(s.Run.Chapter, (Difficulty)s.Run.Diff, node.NodeScale);
            var b = new SrpgBattle(seed, node.Stage, lo, scale)
            {
                AutoUlt = s.AutoUlt == 1
            };
            return b;
        }

        public sealed class ChapterClearSummary
        {
            public bool ChapterFinished;
            public bool FirstClear;
            public int StarsEarned;
            public int GoldGain;
            public int SoulGain;
            public int GemGain;
            public int BoxesGain;
            public int TomeGain;
            public HeroId? UnlockedHero;
        }

        public static ChapterClearSummary SettleBattleNode(SaveData s, SrpgBattle b, Rng rng)
        {
            var summary = new ChapterClearSummary();
            if (s.Run == null || !s.Run.Active || b == null) return summary;

            var run = s.Run;
            var ch = SrpgCatalog.Chapter(run.Chapter);
            var node = ch.Nodes[run.NodeIndex];

            // 同步剩余地形券与药剂
            Array.Copy(b.TicketsLeft, run.Tickets, Math.Min(run.Tickets.Length, b.TicketsLeft.Length));
            Array.Copy(b.PotionsLeft, run.Potions, Math.Min(run.Potions.Length, b.PotionsLeft.Length));

            if (b.Phase != BattlePhase.Victory)
            {
                // 失败给予少量安慰金币，允许玩家重新布阵或看激励视频满血重战当前节点！
                s.Gold += 40;
                return summary;
            }

            run.TotalDeaths += b.PlayerDeaths;
            run.TotalRounds += b.Round;
            run.RunGold += node.Stage.GoldReward;
            s.DailyProg[0]++;

            // 存活英雄记录剩余血量并战后自动休整回复 PostNodeHealRatio，阵亡英雄在下一关以 50% 血量重整归队
            float healBack = SrpgBalance.Current.PostNodeHealRatio;
            foreach (var u in b.Units)
            {
                if (!u.IsHero) continue;
                int idx = (int)u.HeroId;
                if (u.Alive)
                {
                    float ratio = u.Hp / (float)Math.Max(1, u.MaxHp);
                    run.HeroHpRatio[idx] = Math.Min(1f, ratio + healBack);
                    run.HeroEnergy[idx] = u.Energy;
                }
                else
                {
                    run.HeroHpRatio[idx] = 0.55f;
                    run.HeroEnergy[idx] = 20;
                }
            }

            // 首领节点通关 -> 整章胜利大结算！
            if (node.Kind == NodeKind.Boss || run.NodeIndex >= ch.Nodes.Length - 1)
            {
                summary.ChapterFinished = true;
                int diff = run.Diff;
                int starKey = diff * 8 + (run.Chapter - 1);
                bool firstClear = s.ClearedChapterByDiff[diff] < run.Chapter;
                summary.FirstClear = firstClear;
                if (firstClear) s.ClearedChapterByDiff[diff] = run.Chapter;

                int stars = 1;
                if (run.TotalDeaths <= ch.MaxDeathsForStar) stars++;
                if (run.TotalRounds <= ch.MaxRoundsForStar) stars++;
                summary.StarsEarned = stars;
                if (stars > s.ChapterStars[starKey]) s.ChapterStars[starKey] = stars;

                float diffRewardMul = diff == 2 ? 1.8f : diff == 1 ? 1.35f : 1f;
                summary.GoldGain = (int)Math.Round((180 + run.Chapter * 95) * diffRewardMul);
                summary.SoulGain = (int)Math.Round((firstClear ? ch.FirstClearSoul : ch.FirstClearSoul * 0.45f) * diffRewardMul);
                summary.GemGain = firstClear ? (int)Math.Round(ch.FirstClearGem * diffRewardMul) : 25;
                summary.BoxesGain = firstClear ? 3 : 2;
                summary.TomeGain = firstClear ? 3 : 1;

                s.Gold += summary.GoldGain;
                s.Soul += summary.SoulGain;
                s.Gem += summary.GemGain;
                s.EquipBoxes += summary.BoxesGain;
                s.TomePage += summary.TomeGain;
                s.Iron += 15 + run.Chapter * 6;
                s.SealDust += 12 + run.Chapter * 4;
                s.BagSeals.Add(CreateRandomSeal(s, Math.Min(4, 1 + (run.Chapter + diff) / 3), rng));

                if (firstClear && diff == 0 && ch.UnlockHero.HasValue && !IsOwned(s, ch.UnlockHero.Value))
                {
                    GrantHeroOrShards(s, ch.UnlockHero.Value);
                    summary.UnlockedHero = ch.UnlockHero.Value;
                }

                run.Active = false;
                if (diff == 0 && run.Chapter < SrpgCatalog.ChapterCount)
                    s.SelectedChapter = run.Chapter + 1;
                return summary;
            }

            // 非末节点：生成战后纹章三选一候选，并推进至下一节点
            RollRunLootChoices(s, rng, node.Kind == NodeKind.Elite);
            AdvanceToNode(s, run.NodeIndex + 1, rng);
            // 每过一节点给少量即时局外奖励正反馈
            s.Gold += 35 + run.Chapter * 12;
            s.Soul += 4 + run.Chapter * 2;
            if (node.Kind == NodeKind.Elite)
            {
                s.EquipBoxes += 1;
                s.BagSeals.Add(CreateRandomSeal(s, Math.Min(4, 1 + run.Chapter / 3), rng));
            }
            return summary;
        }

        public static void RollRunLootChoices(SaveData s, Rng rng, bool boostRarity)
        {
            s.Run.PendingLootChoices.Clear();
            var pool = new List<RunModDef>();
            foreach (var m in SrpgCatalog.RunMods)
            {
                if (m.ExclusiveHero.HasValue && !s.Squad.Contains((int)m.ExclusiveHero.Value))
                    continue;
                if (!boostRarity && m.Rarity == HeroRarity.Legend && !rng.Chance(0.35f))
                    continue;
                pool.Add(m);
            }
            while (s.Run.PendingLootChoices.Count < 3 && pool.Count > 0)
            {
                int idx = rng.Range(0, pool.Count);
                s.Run.PendingLootChoices.Add(pool[idx].Id);
                pool.RemoveAt(idx);
            }
        }

        public static bool ChooseRunLoot(SaveData s, int choiceIndex)
        {
            if (s.Run == null || s.Run.PendingLootChoices.Count == 0) return false;
            int idx = Math.Max(0, Math.Min(s.Run.PendingLootChoices.Count - 1, choiceIndex));
            s.Run.ModIds.Add(s.Run.PendingLootChoices[idx]);
            s.Run.PendingLootChoices.Clear();
            return true;
        }

        /// <summary>激励视频特权：将当前三选一全部收入囊中！</summary>
        public static void TakeAllRunLoot(SaveData s)
        {
            if (s.Run == null || s.Run.PendingLootChoices.Count == 0) return;
            s.Run.ModIds.AddRange(s.Run.PendingLootChoices);
            s.Run.PendingLootChoices.Clear();
        }

        static void AdvanceToNode(SaveData s, int nextNodeIdx, Rng rng)
        {
            var run = s.Run;
            var ch = SrpgCatalog.Chapter(run.Chapter);
            run.NodeIndex = Math.Max(0, Math.Min(ch.Nodes.Length - 1, nextNodeIdx));
            var node = ch.Nodes[run.NodeIndex];
            run.ShopOffers.Clear();

            if (node.Kind == NodeKind.CampShop)
            {
                var t1 = ch.ShopTerrains[0];
                var t2 = ch.ShopTerrains[ch.ShopTerrains.Length > 1 ? 1 : 0];
                run.ShopOffers.Add(new CampOffer { Kind = 0, ItemId = (int)t1, Price = 18 });
                run.ShopOffers.Add(new CampOffer { Kind = 0, ItemId = (int)t2, Price = 20 });
                run.ShopOffers.Add(new CampOffer { Kind = 1, ItemId = (int)PotionId.HealFlask, Price = 24 });
                run.ShopOffers.Add(new CampOffer { Kind = 1, ItemId = rng.Chance(0.5f) ? (int)PotionId.WarHorn : (int)PotionId.AegisOrder, Price = 28 });
            }
        }

        public static bool BuyCampOffer(SaveData s, int offerIdx)
        {
            if (s.Run == null || !s.Run.Active) return false;
            if (offerIdx < 0 || offerIdx >= s.Run.ShopOffers.Count) return false;
            var of = s.Run.ShopOffers[offerIdx];
            if (of.Sold || s.Run.RunGold < of.Price) return false;
            s.Run.RunGold -= of.Price;
            of.Sold = true;
            if (of.Kind == 0) s.Run.Tickets[of.ItemId]++;
            else if (of.Kind == 1) s.Run.Potions[of.ItemId]++;
            return true;
        }

        public static void FinishNonBattleNode(SaveData s, Rng rng)
        {
            if (s.Run == null || !s.Run.Active) return;
            var ch = SrpgCatalog.Chapter(s.Run.Chapter);
            var node = ch.Nodes[s.Run.NodeIndex];
            if (node.Kind == NodeKind.SpringEvent)
            {
                for (int i = 0; i < SrpgCatalog.HeroCount; i++)
                {
                    s.Run.HeroHpRatio[i] = 1f;
                    s.Run.HeroEnergy[i] = Math.Min(100, s.Run.HeroEnergy[i] + 40);
                }
                RollRunLootChoices(s, rng, boostRarity: true);
            }
            AdvanceToNode(s, s.Run.NodeIndex + 1, rng);
        }

        /// <summary>三星通关后的章节支持一键快速扫荡，立即发放全章养成资源。</summary>
        public static ChapterClearSummary SweepChapter(SaveData s, int chapter1Based, Difficulty diff, Rng rng)
        {
            var sum = new ChapterClearSummary();
            if (GetChapterStars(s, chapter1Based, diff) < 3 || s.Stamina < SweepStaminaCost)
                return sum;
            s.Stamina -= SweepStaminaCost;
            var ch = SrpgCatalog.Chapter(chapter1Based);
            float mul = diff == Difficulty.Nightmare ? 1.8f : diff == Difficulty.Elite ? 1.35f : 1f;
            sum.ChapterFinished = true;
            sum.StarsEarned = 3;
            sum.GoldGain = (int)Math.Round((220 + chapter1Based * 105) * mul);
            sum.SoulGain = (int)Math.Round(ch.FirstClearSoul * 0.55f * mul);
            sum.GemGain = 30;
            sum.BoxesGain = 2;
            sum.TomeGain = 1;

            s.Gold += sum.GoldGain;
            s.Soul += sum.SoulGain;
            s.Gem += sum.GemGain;
            s.EquipBoxes += sum.BoxesGain;
            s.TomePage += sum.TomeGain;
            s.Iron += 18 + chapter1Based * 6;
            s.BagSeals.Add(CreateRandomSeal(s, Math.Min(4, 1 + (chapter1Based + (int)diff) / 3), rng));
            s.DailyProg[0] += 2;
            return sum;
        }

        // ==================== 8. 挂机巡逻、七日签到、日常、图鉴与荣耀称号 ====================

        public static (int Hours, int Gold, int Soul, int Boxes) CalcPatrolPreview(SaveData s, long nowSec)
        {
            var bal = SrpgBalance.Current;
            long sec = Math.Max(0, nowSec - s.PatrolLastTs);
            float hoursF = Math.Min(bal.PatrolCapHours, sec / 3600f);
            float yieldMul = (1f + TotalClearedChapters(s) * 0.22f) * (1f + s.TechLv[(int)TechKind.PatrolYield] * 0.12f);
            int gold = (int)Math.Round(hoursF * bal.PatrolBaseGoldPerHour * yieldMul);
            int soul = (int)Math.Round(hoursF * bal.PatrolBaseSoulPerHour * yieldMul);
            int boxes = (int)(hoursF / 2.5f);
            return ((int)Math.Floor(hoursF), gold, soul, boxes);
        }

        public static bool ClaimPatrol(SaveData s, long nowSec, bool doubleByAd)
        {
            var p = CalcPatrolPreview(s, nowSec);
            if (p.Gold <= 0 && p.Soul <= 0) return false;
            int k = doubleByAd ? 2 : 1;
            s.Gold += p.Gold * k;
            s.Soul += p.Soul * k;
            s.EquipBoxes += Math.Max(1, p.Boxes) * k;
            s.PatrolLastTs = nowSec;
            s.DailyProg[4]++;
            return true;
        }

        public static bool ClaimSevenDay(SaveData s)
        {
            if (s.SignClaimedToday || s.SignDays > 7) return false;
            s.SignClaimedToday = true;
            int d = s.SignDays;
            s.Gem += 100 + d * 30;
            s.Scroll += d == 7 ? 5 : d == 3 ? 3 : 1;
            if (d == 2 && !IsOwned(s, HeroId.Lance)) GrantHeroOrShards(s, HeroId.Lance);
            if (d == 7) GrantHeroOrShards(s, HeroId.Rosa, 20);
            return true;
        }

        public static bool ClaimEnemyCodex(SaveData s, EnemyId id)
        {
            int idx = (int)id;
            if (!s.SeenEnemies[idx] || s.CodexClaimed[idx]) return false;
            s.CodexClaimed[idx] = true;
            var def = SrpgCatalog.Enemy(id);
            s.Gem += def.IsBoss ? 60 : def.IsElite ? 40 : 20;
            return true;
        }

        public static bool ClaimTerrainCodex(SaveData s, TerrainId id)
        {
            int idx = (int)id;
            if (idx <= 0 || !s.SeenTerrains[idx] || s.TerrainCodexClaimed[idx]) return false;
            s.TerrainCodexClaimed[idx] = true;
            s.Gem += 30;
            return true;
        }

        public static int TotalClearedChapters(SaveData s)
            => s.ClearedChapterByDiff[0] + s.ClearedChapterByDiff[1] + s.ClearedChapterByDiff[2];

        public static int TotalStarsEarned(SaveData s)
        {
            int sum = 0;
            for (int i = 0; i < s.ChapterStars.Length; i++) sum += s.ChapterStars[i];
            return sum;
        }

        public static (string Title, int Tier) HonorTitle(int rank, int totalStars, int power)
        {
            if (rank == 1 && totalStars >= 12) return ("纹章至尊", 1);
            if (rank <= 3 && totalStars >= 6) return ("圣殿统帅", 2);
            if (rank <= 10 || power >= 5000) return ("破晓骑士", 3);
            return ("新锐团长", 0);
        }

        // ==================== 9. 自动化平衡验算基准存档与整章模拟器 ====================

        /// <summary>生成推进至第 chapter1Based 章标准进度时的期望养成档位（供数值中心与单测回归校准）。</summary>
        public static SaveData ExpectedSaveForChapter(int chapter1Based, Difficulty diff = Difficulty.Normal)
        {
            var s = NewSave(10000);
            int step = (chapter1Based - 1) + (int)diff * 4;
            int targetLv = Math.Min(30, 1 + step * 3);
            int targetStar = Math.Min(5, 1 + step / 3);
            int deployTech = step >= 6 ? 3 : step >= 3 ? 2 : step >= 1 ? 1 : 0;
            s.TechLv[(int)TechKind.DeployCap] = deployTech;
            s.TechLv[(int)TechKind.CounterMastery] = Math.Min(5, step / 2);
            s.TechLv[(int)TechKind.FlankMastery] = Math.Min(5, step / 2);
            s.TechLv[(int)TechKind.MarchSpeed] = Math.Min(5, step / 3);
            s.TechLv[(int)TechKind.EmblemCharge] = Math.Min(5, step / 2);

            // 解锁对应进度英雄
            var rosterOrder = new[]
            {
                HeroId.Ray, HeroId.Hill, HeroId.Gron, HeroId.Mir, HeroId.Aoli, HeroId.Lance,
                HeroId.Floe, HeroId.Qingxian, HeroId.Rosa, HeroId.Ailin, HeroId.Sera
            };
            int unlockCount = Math.Min(rosterOrder.Length, 3 + step);
            s.Squad.Clear();
            for (int i = 0; i < unlockCount; i++)
            {
                int idx = (int)rosterOrder[i];
                s.HeroLv[idx] = targetLv;
                s.HeroStar[idx] = targetStar;
                if (s.Squad.Count < 3 + deployTech) s.Squad.Add(idx);
            }

            int gearLv = step * 3;
            for (int i = 0; i < 6; i++)
            {
                s.GearForgeLv[i] = gearLv;
                if (step >= 1)
                {
                    int rar = Math.Min(5, 1 + step / 2);
                    s.EquippedGears[i] = new GearItem { Slot = i, Rarity = rar, Tier = Math.Max(1, step), MainPct = 0.04f + step * 0.035f, SubKind = 2 + (i % 6), SubVal = 0.04f };
                }
            }
            for (int i = 0; i < Math.Min(24, step * 3); i++)
                s.SocketSeals[i] = new SealItem { Uid = 200 + i, Rarity = Math.Min(5, 1 + step / 3), Stat = i % 10, Value = 0.05f + step * 0.01f };

            s.BannerTier = Math.Min(5, 1 + step / 3);
            s.ClearedChapterByDiff[0] = Math.Max(0, chapter1Based - 1);
            if (diff >= Difficulty.Elite) { s.ClearedChapterByDiff[0] = 8; s.ClearedChapterByDiff[1] = Math.Max(0, chapter1Based - 1); }
            if (diff >= Difficulty.Nightmare) { s.ClearedChapterByDiff[1] = 8; s.ClearedChapterByDiff[2] = Math.Max(0, chapter1Based - 1); }
            Normalize(s);
            return s;
        }

        /// <summary>自动化整章节点推进模拟：返回是否通关 Boss 以及总阵亡、总回合。</summary>
        public static (bool Cleared, int Deaths, int Rounds, int NodesWon) SimulateChapterRun(
            int seed, SaveData baseSave, int chapter1Based, Difficulty diff, bool useMicro = true)
        {
            var json = FakeCloneSave(baseSave);
            json.Stamina = 60;
            json.ClearedChapterByDiff[0] = Math.Max(json.ClearedChapterByDiff[0], chapter1Based - 1);
            if (diff >= Difficulty.Elite) { json.ClearedChapterByDiff[0] = 8; json.ClearedChapterByDiff[1] = Math.Max(json.ClearedChapterByDiff[1], chapter1Based - 1); }
            if (diff >= Difficulty.Nightmare) { json.ClearedChapterByDiff[1] = 8; json.ClearedChapterByDiff[2] = Math.Max(json.ClearedChapterByDiff[2], chapter1Based - 1); }

            var rng = new Rng(seed);
            if (!StartChapterRun(json, chapter1Based, diff, rng))
                return (false, 0, 0, 0);

            int nodesWon = 0;
            int safety = 0;
            while (json.Run.Active && safety++ < 20)
            {
                if (json.Run.PendingLootChoices.Count > 0)
                    ChooseRunLoot(json, 0);

                var ch = SrpgCatalog.Chapter(json.Run.Chapter);
                var node = ch.Nodes[json.Run.NodeIndex];
                if (node.Kind == NodeKind.CampShop)
                {
                    for (int i = 0; i < json.Run.ShopOffers.Count; i++)
                        BuyCampOffer(json, i);
                    FinishNonBattleNode(json, rng);
                    continue;
                }
                if (node.Kind == NodeKind.SpringEvent)
                {
                    FinishNonBattleNode(json, rng);
                    continue;
                }

                var b = CreateBattleForCurrentNode(json, seed * 31 + safety);
                b.AutoUlt = useMicro;
                // 布阵前自动铺设手头的高地/森林地形券
                if (useMicro)
                {
                    for (int x = 1; x < b.Width - 1; x++)
                        if (b.GetTerrain(new Cell(x, 1)) == TerrainId.Plain)
                            if (!b.PlaceTerrainTicket(TerrainId.High, new Cell(x, 1)))
                                b.PlaceTerrainTicket(TerrainId.Forest, new Cell(x, 2));
                }
                b.AutoDeployOptimal();
                b.StartCombat();

                int stepGuard = 0;
                while (b.Phase == BattlePhase.Combat && stepGuard++ < 300)
                {
                    if (useMicro)
                    {
                        foreach (var u in b.Units)
                            if (u.Alive && u.Faction == Faction.Player && u.Hp < u.MaxHp * 0.48f)
                            {
                                if (!b.TryUsePotion(PotionId.HealFlask))
                                    b.TryUsePotion(PotionId.AegisOrder);
                                break;
                            }
                    }
                    b.ExecuteNextTurn();
                    b.Events.Clear();
                }

                if (b.Phase != BattlePhase.Victory)
                    return (false, json.Run.TotalDeaths + b.PlayerDeaths, json.Run.TotalRounds + b.Round, nodesWon);

                nodesWon++;
                var res = SettleBattleNode(json, b, rng);
                if (res.ChapterFinished)
                    return (true, json.Run.TotalDeaths, json.Run.TotalRounds, nodesWon);
            }
            return (false, json.Run.TotalDeaths, json.Run.TotalRounds, nodesWon);
        }

        static SaveData FakeCloneSave(SaveData src)
        {
            var d = new SaveData
            {
                Gold = src.Gold, Soul = src.Soul, Gem = src.Gem, Scroll = src.Scroll,
                Iron = src.Iron, SealDust = src.SealDust, BannerLock = src.BannerLock, TomePage = src.TomePage,
                Stamina = src.Stamina, EquipBoxes = src.EquipBoxes, BannerTier = src.BannerTier,
                HeroLv = (int[])src.HeroLv.Clone(),
                HeroStar = (int[])src.HeroStar.Clone(),
                HeroShards = (int[])src.HeroShards.Clone(),
                Squad = new List<int>(src.Squad),
                GearForgeLv = (int[])src.GearForgeLv.Clone(),
                EquippedGears = (GearItem[])src.EquippedGears.Clone(),
                SocketSeals = (SealItem[])src.SocketSeals.Clone(),
                TechLv = (int[])src.TechLv.Clone(),
                ClearedChapterByDiff = (int[])src.ClearedChapterByDiff.Clone(),
                ChapterStars = (int[])src.ChapterStars.Clone()
            };
            for (int i = 0; i < 4; i++)
                if (src.BannerAffixes != null && i < src.BannerAffixes.Length && src.BannerAffixes[i] != null)
                    d.BannerAffixes[i] = new BannerAffix { Stat = src.BannerAffixes[i].Stat, Rarity = src.BannerAffixes[i].Rarity, Value = src.BannerAffixes[i].Value, Locked = src.BannerAffixes[i].Locked };
            Normalize(d);
            return d;
        }

        static int[] Resize(int[] arr, int len)
        {
            if (arr != null && arr.Length == len) return arr;
            var res = new int[len];
            if (arr != null) Array.Copy(arr, res, Math.Min(arr.Length, len));
            return res;
        }

        static bool[] ResizeBool(bool[] arr, int len)
        {
            if (arr != null && arr.Length == len) return arr;
            var res = new bool[len];
            if (arr != null) Array.Copy(arr, res, Math.Min(arr.Length, len));
            return res;
        }

        static float[] ResizeFloat(float[] arr, int len, float defVal)
        {
            if (arr != null && arr.Length == len) return arr;
            var res = new float[len];
            for (int i = 0; i < len; i++) res[i] = defVal;
            if (arr != null) Array.Copy(arr, res, Math.Min(arr.Length, len));
            return res;
        }

        static T[] ResizeObj<T>(T[] arr, int len)
        {
            if (arr != null && arr.Length == len) return arr;
            var res = new T[len];
            if (arr != null) Array.Copy(arr, res, Math.Min(arr.Length, len));
            return res;
        }
    }
}
