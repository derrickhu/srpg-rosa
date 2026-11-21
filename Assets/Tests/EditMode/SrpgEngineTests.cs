using System.Linq;
using NUnit.Framework;
using Wujin.Sim;

namespace Wujin.Tests
{
    public class SrpgEngineTests
    {
        static StageBlueprint EmptyTestArena(int w = 6, int h = 8, TerrainTile[] terrains = null, EnemySpawn[] foes = null)
        {
            return new StageBlueprint
            {
                Name = "测试棋盘",
                Width = w,
                Height = h,
                DeployRows = 3,
                GoldReward = 20,
                Terrains = terrains ?? new TerrainTile[0],
                Enemies = foes ?? new[] { new EnemySpawn(EnemyId.Slime, 2, 6) }
            };
        }

        [Test]
        public void DeployPlacementSwapCapAndTerrainTicketWork()
        {
            var lo = new ArmyLoadout
            {
                MaxDeploy = 3,
                Bench = new[] { HeroId.Ray, HeroId.Hill, HeroId.Gron, HeroId.Mir }
            };
            lo.TerrainTickets[(int)TerrainId.High] = 2;

            var b = new SrpgBattle(1, EmptyTestArena(), lo);
            Assert.AreEqual(BattlePhase.Deploy, b.Phase);
            Assert.AreEqual(3, b.DeployedPlayerCount(), "自动布阵默认上满 MaxDeploy 人数");

            // 移动与互换站位
            var rayUnit = b.Units.First(u => u.IsHero && u.HeroId == HeroId.Ray);
            var targetCell = new Cell(0, 0);
            Assert.IsTrue(b.PlaceOrMoveHero(HeroId.Ray, targetCell));
            Assert.AreEqual(targetCell, rayUnit.Pos);

            // 超出上限的新英雄放到空位被拒绝，放到已有英雄格可替换
            Cell emptyDeploy = new Cell(5, 0);
            if (b.UnitAt(emptyDeploy) != null) b.RemoveDeployedHero(emptyDeploy);
            if (b.DeployedPlayerCount() == 3)
                Assert.IsFalse(b.PlaceOrMoveHero(HeroId.Mir, emptyDeploy), "满编时不可在空位超额部署第4人");
            Assert.IsTrue(b.PlaceOrMoveHero(HeroId.Mir, targetCell), "拖到已上阵英雄格可直接替换出战");

            // 铺设高地地形券改造战场
            var midPlain = new Cell(2, 3);
            Assert.AreEqual(TerrainId.Plain, b.GetTerrain(midPlain));
            Assert.IsTrue(b.PlaceTerrainTicket(TerrainId.High, midPlain));
            Assert.AreEqual(TerrainId.High, b.GetTerrain(midPlain));
            Assert.AreEqual(1, b.TicketsLeft[(int)TerrainId.High]);
        }

        [Test]
        public void ClassCounterTriangleAndTerrainSingleVerbsHold()
        {
            var b = new SrpgBattle(2, EmptyTestArena(6, 8, new[]
            {
                new TerrainTile(TerrainId.High, 2, 1),
                new TerrainTile(TerrainId.Forest, 2, 2),
                new TerrainTile(TerrainId.Wall, 2, 4)
            }), new ArmyLoadout());

            // 骑 → 剑 → 弓 → 骑 三角克制 + 法师破重盾 + 弓克飞骑
            Assert.Greater(b.ClassCounterMul(UnitClass.Cavalry, UnitClass.Sword), 1.25f);
            Assert.Greater(b.ClassCounterMul(UnitClass.Sword, UnitClass.Bow), 1.25f);
            Assert.Greater(b.ClassCounterMul(UnitClass.Bow, UnitClass.Cavalry), 1.25f);
            Assert.Less(b.ClassCounterMul(UnitClass.Sword, UnitClass.Cavalry), 0.85f);
            Assert.Greater(b.ClassCounterMul(UnitClass.Mage, UnitClass.Shield), 1.25f);
            Assert.Greater(b.ClassCounterMul(UnitClass.Bow, UnitClass.Flyer), 1.25f);

            // 城墙阻断普通弓手视线，但飞骑可飞越城墙与绝壁
            Assert.IsFalse(b.HasLineOfSight(new Cell(2, 1), new Cell(2, 6), 5));
            Assert.IsFalse(b.CanStandOn(new Cell(2, 4), isFlying: false));
            Assert.IsTrue(b.CanStandOn(new Cell(2, 4), isFlying: true));
        }

        [Test]
        public void ShieldCoverFlankingAssistCollisionFireTerrainAndEncoreWork()
        {
            var lo = new ArmyLoadout
            {
                MaxDeploy = 5,
                Bench = new[] { HeroId.Ray, HeroId.Hill, HeroId.Gron, HeroId.Aoli, HeroId.Qingxian }
            };
            lo.HeroStar[(int)HeroId.Hill] = 3;      // 解锁同袍协战
            lo.HeroStar[(int)HeroId.Gron] = 3;      // 2格击退震地盾击
            lo.HeroStar[(int)HeroId.Qingxian] = 5;  // 开局再舞无CD

            var arena = EmptyTestArena(6, 8,
                new[]
                {
                    new TerrainTile(TerrainId.Forest, 2, 4),
                    new TerrainTile(TerrainId.Wall, 3, 6),
                    new TerrainTile(TerrainId.GateClosed, 1, 5),
                    new TerrainTile(TerrainId.Lever, 0, 2)
                },
                new[]
                {
                    new EnemySpawn(EnemyId.Slime, 2, 4),
                    new EnemySpawn(EnemyId.Turtle, 3, 5)
                });

            var b = new SrpgBattle(7, arena, lo, 3.0f);
            b.Units.RemoveAll(u => u.Faction == Faction.Player);
            b.PlaceOrMoveHero(HeroId.Ray, new Cell(2, 2));
            b.PlaceOrMoveHero(HeroId.Hill, new Cell(1, 2));
            b.PlaceOrMoveHero(HeroId.Gron, new Cell(3, 2));
            b.PlaceOrMoveHero(HeroId.Aoli, new Cell(4, 2));
            b.PlaceOrMoveHero(HeroId.Qingxian, new Cell(4, 1));
            Assert.IsTrue(b.StartCombat());

            // 1. 机关开闸验证：让雷恩移动到 (0,2) 机关格
            var ray = b.Units.First(u => u.IsHero && u.HeroId == HeroId.Ray);
            ray.Pos = new Cell(0, 1);
            ray.Gauge = 200f;
            b.Events.Clear();
            b.ExecuteNextTurn();
            Assert.AreEqual(TerrainId.Plain, b.GetTerrain(new Cell(1, 5)), "踩踏机关后全场闭合闸门应立即开启为平地");
            Assert.IsTrue(b.Events.Any(e => e.Type == SrpgEventType.GateOpened));

            // 2. 青弦「绯羽再舞」令最高攻主力立即插队再动
            var qx = b.Units.First(u => u.IsHero && u.HeroId == HeroId.Qingxian);
            qx.SkillCd = 0;
            qx.Gauge = 200f;
            b.Events.Clear();
            b.ExecuteNextTurn();
            Assert.IsTrue(b.Events.Any(e => e.Type == SrpgEventType.EncoreTurn), "青弦释放绯羽再舞赋予主力立即再动");

            // 3. 奥莉「红莲炎爆」点燃森林转化为燃烧格（配合集火锁定史莱姆，覆盖法师默认优先轰盾卫的权重）
            var aoli = b.Units.First(u => u.IsHero && u.HeroId == HeroId.Aoli);
            var slime = b.Units.First(u => u.Faction == Faction.Enemy && u.EnemyId == EnemyId.Slime);
            slime.MaxHp = 9999;
            slime.Hp = 9999;
            slime.Pos = new Cell(2, 4);
            ray.Pos = new Cell(0, 1);
            aoli.Pos = new Cell(2, 2);
            aoli.SkillCd = 0;
            aoli.Gauge = 250f;
            b.ToggleFocusTarget(slime.Uid);
            b.Events.Clear();
            b.ExecuteNextTurn();
            b.ToggleFocusTarget(slime.Uid); // 解除集火
            Assert.AreEqual(TerrainId.Burning, b.GetTerrain(new Cell(2, 4)), "火焰战技命中森林格应点燃转化为燃烧格");

            // 4. 格隆击退撞墙崩裂 + 希尔同袍协战追击
            var gron = b.Units.First(u => u.IsHero && u.HeroId == HeroId.Gron);
            var hill = b.Units.First(u => u.IsHero && u.HeroId == HeroId.Hill);
            var turtle = b.Units.First(u => u.Faction == Faction.Enemy && u.EnemyId == EnemyId.Turtle);
            turtle.Hp = 9999;
            turtle.MaxHp = 9999;
            turtle.Pos = new Cell(3, 5); // 北侧 (3,6) 是城墙 Wall！
            slime.Pos = new Cell(0, 7);
            aoli.Pos = new Cell(0, 0);
            gron.Pos = new Cell(3, 4);
            hill.Pos = new Cell(3, 2);   // 距离 (3,5) 恰好 3 格射程内！
            gron.SkillCd = 0;
            gron.Gauge = 300f;
            b.Events.Clear();
            b.ExecuteNextTurn();
            Assert.IsTrue(b.Events.Any(e => e.Type == SrpgEventType.WallCollision), "击退敌军撞上后方城墙触发撞墙崩裂");
            Assert.IsTrue(b.Events.Any(e => e.Type == SrpgEventType.AssistAttack && e.ActorUid == hill.Uid), "★3希尔对友军近战攻击目标触发同袍协战追射");

            // 5. 盾卫邻格护卫挡刀：血牙狼近战攻击希尔时，十字邻格格隆自动挡刀！
            ray.Pos = new Cell(0, 0);
            aoli.Pos = new Cell(0, 7);
            qx.Pos = new Cell(5, 0);
            gron.Pos = new Cell(2, 2);
            hill.Pos = new Cell(3, 2);
            hill.Hp = 20;
            slime.Statuses.Clear();
            slime.Hp = 500;
            slime.Pos = new Cell(3, 3);
            slime.Gauge = 350f;
            b.Events.Clear();
            b.ExecuteNextTurn();
            Assert.IsTrue(b.Events.Any(e => e.Type == SrpgEventType.ShieldCover && e.ActorUid == gron.Uid), "盾卫自动替十字邻格脆皮队友拦截近战攻击");
        }

        [Test]
        public void PlayerLiveMicroControlsFocusUltimateAndPotionsWork()
        {
            var lo = new ArmyLoadout
            {
                MaxDeploy = 3,
                Bench = new[] { HeroId.Ray, HeroId.Hill, HeroId.Mir }
            };
            lo.Potions[(int)PotionId.HealFlask] = 1;
            lo.Potions[(int)PotionId.WarHorn] = 1;

            var b = new SrpgBattle(9, EmptyTestArena(6, 8, null, new[]
            {
                new EnemySpawn(EnemyId.Slime, 1, 5),
                new EnemySpawn(EnemyId.Spore, 4, 5)
            }), lo, 2.0f);
            b.StartCombat();

            var spore = b.Units.First(u => u.Faction == Faction.Enemy && u.EnemyId == EnemyId.Spore);
            Assert.IsTrue(b.ToggleFocusTarget(spore.Uid));
            Assert.AreEqual(spore.Uid, b.FocusEnemyUid);

            var ray = b.Units.First(u => u.IsHero && u.HeroId == HeroId.Ray);
            ray.Hp = ray.MaxHp / 2;
            Assert.IsTrue(b.TryUsePotion(PotionId.HealFlask));
            Assert.Greater(ray.Hp, ray.MaxHp / 2);
            Assert.IsTrue(b.TryUsePotion(PotionId.WarHorn));

            ray.Energy = 100;
            Assert.IsTrue(b.CanCastUltimate(ray.Uid));
            Assert.IsTrue(b.TryCastUltimate(ray.Uid));
            Assert.AreEqual(0, ray.Energy);
            Assert.IsTrue(b.Events.Any(e => e.Type == SrpgEventType.UltCast));
        }
    }
}
