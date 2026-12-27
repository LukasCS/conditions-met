// What every people can do and nobody else, every rule and every refusal (DESIGN 11.1). OWNER: package 21.
using System;
using System.Collections.Generic;
using System.Linq;
using CM.Core;
using NUnit.Framework;

namespace CM.Tests.CoreTests
{
    public class PeopleTests
    {
        /// The first valley with stone and all four ages. Only for tests, under its own id.
        internal const string Land = "test.ages";

        static TItem Clone<TItem>(TItem from) where TItem : new()
        {
            var to = new TItem();
            foreach (var f in typeof(TItem).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public)) f.SetValue(to, f.GetValue(from));
            return to;
        }

        internal static void MakeLand()
        {
            if (MissionBook.Has(Land)) return;
            ValleyData v = Clone(MissionBook.Valley("hearthmere"));
            v.Id = Land; v.Gold = v.Gold.Append(new V2(106, 96)).ToArray(); v.Stone = new[] { new V2(94, 100), new V2(40, 70) };
            MissionBook.Add(v);
            MissionData m = Clone(MissionBook.Of("hearth.1"));
            m.Id = Land; m.ValleyId = Land; m.LastAge = 4;
            MissionBook.Add(m);
        }

        /// A match in which everything is there: age 4, a full store, and no wave for a long time.
        static ISim Rich(Race race, GiftKind gift = GiftKind.None, int age = 4)
        {
            MakeLand();
            ISim s = SimFactory.Create(new MatchSetup { MissionId = Land, Race = race, Gift = gift });
            s.Player.Age = age; Fill(s);
            return s;
        }

        static void Fill(ISim s) => s.Player.Food = s.Player.Wood = s.Player.Gold = s.Player.Stone = 5000;
        static RefuseReason Try(ISim s, CommandType type, int target = 0, V2 point = default, int count = 1, params int[] units) =>
            T.Try(s, new Command { Type = type, Target = target, Point = point, Count = count, Units = units });
        static int Own(ISim s, UnitKind kind, V2 p) => SimDev.Spawn(s, kind, Team.Player, p);
        static int Foe(ISim s, UnitKind kind, V2 p) => SimDev.Spawn(s, kind, Team.Enemy, p);
        static int House(ISim s, BuildingRole role, V2 p) { int id = SimDev.Build(s, Peoples.Building(s.Setup.Race, role), Team.Player, p); Assert.AreNotEqual(0, id, role.ToString()); return id; }
        static UnitState U(ISim s, int id) => T.Unit(s, id);
        static BuildingState B(ISim s, int id) => T.Building(s, id);
        static BuildingState Hall(ISim s) => s.Buildings.First(b => b.Team == Team.Player && Rules.Of(b.Kind).Role == BuildingRole.Hall);
        static readonly V2 Open = new V2(120, 70);

        // ---------------------------------------------------------------- Hearthfolk

        [Test]
        public void TheBannerCallsAndLeadsAndLetsGo()
        {
            ISim s = Rich(Race.Hearthfolk);
            int a = Own(s, UnitKind.Swordsman, new V2(110, 70)), busy = Own(s, UnitKind.Swordsman, new V2(110, 74)), far = Own(s, UnitKind.Swordsman, new V2(70, 40));
            T.Order(s, CommandType.Move, busy, 0, new V2(150, 50));
            Assert.AreEqual(RefuseReason.None, Try(s, CommandType.RaiseBanner, 0, Open, 1));
            T.Run(s, 8);
            Assert.Less((U(s, a).Pos - Open).Length, 5, "he did not come");
            Assert.Greater((U(s, busy).Pos - Open).Length, 15, "who has an order keeps it");
            Assert.Less((U(s, far).Pos - new V2(70, 40)).Length, 4, "too far away to see it");
            for (int i = 0; i < 20; i++) { Try(s, CommandType.RaiseBanner, 0, Open + new V2(0, -i), 1); T.Run(s, 0.5f); }
            T.Run(s, 4);
            Assert.Less((U(s, a).Pos - s.Player.Banner).Length, 5, "he did not go along");
            V2 last = U(s, a).Pos;
            Try(s, CommandType.RaiseBanner, 0, Open, 0);
            T.Run(s, 5);
            Assert.IsFalse(s.Player.BannerUp); Assert.Less((U(s, a).Pos - last).Length, 4, "with the banner down they stay");
        }

        [Test]
        public void NearTheBannerTheyTakeLessDamage()
        {
            float Lost(Action<ISim> before)
            {
                ISim s = Rich(Race.Hearthfolk);
                int a = Own(s, UnitKind.Swordsman, Open);
                before(s); T.Run(s, 1);
                float hp = U(s, a).Hp;
                ((IMissionHost)s).Damage(a, 20);
                return hp - U(s, a).Hp;
            }
            Assert.AreEqual(20, Lost(s => { }), 0.01f);
            Assert.AreEqual(18, Lost(s => Try(s, CommandType.RaiseBanner, 0, Open + new V2(6, 0), 1)), 0.01f);
            Assert.AreEqual(20, Lost(s => Try(s, CommandType.RaiseBanner, 0, Open + new V2(30, 0), 1)), 0.01f);
            Assert.AreEqual(18, Lost(s => Own(s, UnitKind.Bannerlord, Open + new V2(5, 0))), 0.01f);
            Assert.AreEqual(18, Lost(s => House(s, BuildingRole.Wonder, new V2(80, 40))), 0.01f, "the Everbanner is the banner everywhere");
        }

        [Test]
        public void ATradeCartBringsMoreFromFartherAway()
        {
            float Gold(V2 place)
            {
                ISim s = Rich(Race.Hearthfolk);
                int market = House(s, BuildingRole.Market, place), cart = Own(s, UnitKind.TradeCart, place + new V2(8, 0));
                s.Player.Gold = 0;
                Assert.IsTrue(T.RunUntil(s, 200, () => s.Player.Gold > 0), "no gold from " + place.X);
                Assert.AreEqual(market, U(s, cart).TargetId);
                return s.Player.Gold;
            }
            float near = Gold(new V2(84, 50)), far = Gold(new V2(136, 50));
            Assert.Greater(near, 4); Assert.Greater(far, near * 2.5f);
        }

        // ---------------------------------------------------------------- Liraen

        [Test]
        public void NoTreeOfTheLiraenGetsLess()
        {
            ISim s = Rich(Race.Liraen);
            NodeState tree = T.Node(s, ResourceKind.Wood, new V2(50, 85));
            House(s, BuildingRole.Store, new V2(62, 88));
            int worker = s.Units.First(u => u.Kind == UnitKind.Grower).Id;
            s.Player.Wood = 0;
            Assert.AreEqual(RefuseReason.None, Try(s, CommandType.WorkAt, tree.Id, default, 1, worker));
            Assert.IsTrue(T.RunUntil(s, 120, () => s.Player.Wood >= 20));
            Assert.AreEqual(Rules.TreeWood, tree.Amount);
        }

        [Test]
        public void ASeedGrowsBeforeItCanBeUsed()
        {
            ISim s = Rich(Race.Liraen);
            var at = new V2(81, 61);
            Assert.AreEqual(RefuseReason.None, Try(s, CommandType.PlantTree, 0, at));
            Assert.AreEqual(5000 - Rules.SeedWood, s.Player.Wood);
            Assert.AreEqual(RefuseReason.Blocked, Try(s, CommandType.PlantTree, 0, at), "there is a tree already");
            NodeState tree = T.Node(s, ResourceKind.Wood, at);
            int worker = s.Units.First(u => u.Kind == UnitKind.Grower).Id;
            Assert.AreEqual(RefuseReason.WrongTarget, Try(s, CommandType.WorkAt, tree.Id, default, 1, worker), "too young for wood");
            Assert.AreEqual(RefuseReason.NotReady, Try(s, CommandType.WakeTree, tree.Id));
            T.Run(s, Rules.SeedGrowSeconds + 1);
            Assert.AreEqual(Rules.TreeWood, tree.Amount);
            s.Player.Food = 10;
            Assert.AreEqual(RefuseReason.NotEnoughFood, Try(s, CommandType.WakeTree, tree.Id));
            Fill(s);
            Assert.AreEqual(RefuseReason.None, Try(s, CommandType.WakeTree, tree.Id));
            Assert.AreEqual(0, tree.Amount); Assert.AreEqual(5000 - Rules.Of(UnitKind.WalkingTree).Food, s.Player.Food);
            Assert.AreEqual(1, T.Count(s, UnitKind.WalkingTree));
            s.Player.Wood = 0;
            Assert.AreEqual(RefuseReason.NotEnoughWood, Try(s, CommandType.PlantTree, 0, new V2(85, 61)));
        }

        [Test]
        public void WhereAWakingTreeStoodTheWayIsFree()
        {
            ISim s = Rich(Race.Liraen);
            NodeState tree = T.Node(s, ResourceKind.Wood, new V2(50, 85));
            Assert.AreEqual(RefuseReason.None, Try(s, CommandType.WakeTree, tree.Id));
            int id = T.First(s, UnitKind.WalkingTree).Id;
            T.Order(s, CommandType.Move, id, 0, new V2(70, 85));
            Assert.IsTrue(T.RunUntil(s, 60, () => (U(s, id).Pos - new V2(70, 85)).Length < 4), "it stands still");
        }

        [Test]
        public void UnderTreesNobodySeesThemBeforeTheirFirstBlow()
        {
            ISim s = Rich(Race.Liraen);
            V2 wood = s.Nodes.Where(n => n.Kind == ResourceKind.Wood).Select(n => n.Pos).OrderBy(p => (p - new V2(100, 42)).Length).First();
            int archer = Own(s, UnitKind.Longbow, wood + new V2(0, 2));
            T.Run(s, 1);
            Assert.IsTrue(U(s, archer).Hidden, "not hidden under a tree"); Assert.AreEqual(Activity.Hide, U(s, archer).Activity);
            int enemy = Foe(s, UnitKind.GorrakWarrior, U(s, archer).Pos + new V2(0, 12));
            ((IMissionHost)s).Order(enemy, MissionOrder.Guard, U(s, enemy).Pos);
            float hp = U(s, archer).Hp, full = U(s, enemy).Hp;
            Assert.IsTrue(T.RunUntil(s, 10, () => U(s, enemy).Hp < full), "the archer does not shoot");
            float first = full - U(s, enemy).Hp;
            Assert.IsFalse(U(s, archer).Hidden, "the shot shows him");
            float then = U(s, enemy).Hp;
            Assert.IsTrue(T.RunUntil(s, 10, () => U(s, enemy).Hp < then));
            Assert.Greater(first, (then - U(s, enemy).Hp) * 1.2f, "the first blow is stronger");

            ISim t = Rich(Race.Liraen);      // an enemy walks by: he sees them only from very near
            int still = Own(t, UnitKind.Grower, wood + new V2(0, 2));
            T.Run(t, 1);
            int by = Foe(t, UnitKind.GorrakWarrior, U(t, still).Pos + new V2(0, 8));
            T.Run(t, 6);
            Assert.AreEqual(U(t, still).MaxHp, U(t, still).Hp, 0.01f, "seen from 8 m");
            Assert.AreEqual(0, U(t, by).TargetId);
            int open = Own(t, UnitKind.Grower, U(t, by).Pos + new V2(0, 6));
            Assert.IsTrue(T.RunUntil(t, 10, () => U(t, open) == null || U(t, open).Hp < U(t, open).MaxHp), "in the open he sees them");
        }

        [Test]
        public void HousesOfTheLiraenHealAndRestOnTheWay()
        {
            ISim s = Rich(Race.Liraen);
            int school = House(s, BuildingRole.Barracks, new V2(90, 60));
            BuildingState b = B(s, school);
            b.Hp -= 100;
            T.Run(s, 10);
            Assert.AreEqual(b.MaxHp - 100 + 10 * Rules.LivingWallHeal, b.Hp, 1);
            Assert.AreEqual(RefuseReason.None, T.Try(s, new Command { Type = CommandType.Train, Unit = UnitKind.Bladedancer, Target = school }));
            V2 old = b.Pos;
            Assert.AreEqual(RefuseReason.None, Try(s, CommandType.MoveBuilding, school, old + new V2(24, 0)));
            Assert.IsTrue(T.RunUntil(s, 20, () => b.Motion == BuildingMotion.Walking));
            float part = b.TrainProgress;
            T.Run(s, 5);
            Assert.AreEqual(part, b.TrainProgress, 0.001f, "it trains while it walks");
            Assert.IsTrue(s.Map.CanPlace(BuildingKind.Nest, old, 0), "its old place is not free");
            Assert.AreEqual(RefuseReason.None, Try(s, CommandType.SettleBuilding, school));
            Assert.IsTrue(T.RunUntil(s, 20, () => b.Motion == BuildingMotion.Fixed), "it does not settle");
            Assert.That((b.Pos - old).Length, Is.InRange(4f, 16f));
            int before = T.Count(s, UnitKind.Bladedancer);
            Assert.IsTrue(T.RunUntil(s, 40, () => T.Count(s, UnitKind.Bladedancer) > before), "it does not go on training");
            Assert.AreEqual(RefuseReason.NotThisPeople, Try(s, CommandType.MoveBuilding, House(s, BuildingRole.Farm, new V2(60, 40)), new V2(70, 40)), "a grove stays");
        }

        [Test]
        public void AHouseWalksAroundWaterAndRock()
        {
            ISim s = Rich(Race.Liraen);
            int school = House(s, BuildingRole.Barracks, new V2(120, 100));
            BuildingState b = B(s, school);
            Assert.AreEqual(RefuseReason.None, Try(s, CommandType.MoveBuilding, school, new V2(140, 130)));      // over the bridge
            bool wet = false;
            Assert.IsTrue(T.RunUntil(s, 200, () => { wet |= !s.Map.Walkable(b.Pos) && b.Motion == BuildingMotion.Walking && Ground(s, b.Pos); return b.Motion == BuildingMotion.Fixed; }), $"it never comes there: {b.Motion} at {b.Pos.X:0.0}, {b.Pos.Z:0.0}");
            Assert.IsFalse(wet, "it walked through the river");
            Assert.Less((b.Pos - new V2(140, 130)).Length, 8);
        }
        static bool Ground(ISim s, V2 p) => ValleyData.MapOf(s.Setup.ValleyId).IsWater(p);

        // ---------------------------------------------------------------- Dorrim

        [Test]
        public void CartsBringTheFoodOutOfACellar()
        {
            ISim s = Rich(Race.Dorrim);
            int cellar = House(s, BuildingRole.Farm, new V2(84, 60)), miner = s.Units.First(u => u.Kind == UnitKind.Miner).Id;
            Assert.AreEqual(RefuseReason.WrongTarget, Try(s, CommandType.WorkAt, cellar, default, 1, miner), "nobody works in a cellar");
            int[] carts = { Own(s, UnitKind.OreCart, new V2(90, 70)), Own(s, UnitKind.OreCart, new V2(92, 70)), Own(s, UnitKind.OreCart, new V2(94, 70)) };
            s.Player.Food = 0;
            T.Run(s, 5);
            Assert.AreEqual(Rules.CellarCarts, carts.Count(c => U(s, c).TargetId == cellar), "two carts for each cellar");
            Assert.IsTrue(T.RunUntil(s, 60, () => s.Player.Food >= Rules.CartFood * 2), "no food, " + s.Player.Food);
        }

        [Test]
        public void TunnelsHaveAPriceAndLimits()
        {
            ISim s = Rich(Race.Dorrim);
            RefuseReason Dig(V2 a, V2 b) => T.Try(s, new Command { Type = CommandType.DigTunnel, Path = new[] { a, b } });
            Assert.AreEqual(RefuseReason.Blocked, Dig(new V2(80, 60), new V2(84, 60)), "too short");
            Assert.AreEqual(RefuseReason.Blocked, Dig(new V2(20, 20), new V2(180, 60)), "too long");
            Assert.AreEqual(RefuseReason.TooCloseToEnemy, Dig(new V2(150, 190), new V2(193, 200)), "into the camp");
            s.Player.Wood = 5;
            Assert.AreEqual(RefuseReason.NotEnoughWood, Dig(new V2(80, 60), new V2(120, 60)));
            s.Player.Wood = 100;
            Assert.AreEqual(RefuseReason.None, Dig(new V2(80, 60), new V2(120, 60)));
            Assert.AreEqual(100 - 20, s.Player.Wood);
            int id = s.Passages[0].Id;
            int man = s.Units.First(u => u.Kind == UnitKind.Axeguard).Id;
            Assert.AreEqual(RefuseReason.NotReady, Try(s, CommandType.UsePassage, id, default, 1, man), "not dug yet");
        }

        [Test]
        public void AllHousesOfTheDorrimAreJoinedUnderTheGround()
        {
            ISim s = Rich(Race.Dorrim);
            int far = House(s, BuildingRole.Barracks, new V2(150, 60)), man = s.Units.First(u => u.Kind == UnitKind.Axeguard).Id;
            T.Drain(s);
            Assert.AreEqual(RefuseReason.None, Try(s, CommandType.UsePassage, far, default, 1, man));
            Assert.IsTrue(T.RunUntil(s, 20, () => U(s, man).Below), "he does not go in");
            int enemy = Foe(s, UnitKind.GorrakWarrior, U(s, man).Pos + new V2(3, 0));
            ((IMissionHost)s).Order(enemy, MissionOrder.Guard, U(s, enemy).Pos);
            T.Run(s, 2); Assert.AreNotEqual(man, U(s, enemy).TargetId, "seen below the ground");
            Assert.IsTrue(T.RunUntil(s, 25, () => !U(s, man).Below), "he does not come out");
            Assert.Less((U(s, man).Pos - B(s, far).Pos).Length, 12);
            int wall = SimDev.Build(s, BuildingKind.StoneWall, Team.Player, new V2(100, 44));
            Assert.AreEqual(RefuseReason.WrongTarget, Try(s, CommandType.UsePassage, wall, default, 1, man), "a wall is no door");
        }

        [Test]
        public void AStampedHouseStandsAtOnceAndOnlyNearHome()
        {
            ISim s = Rich(Race.Dorrim);
            RefuseReason Prepare(BuildingKind k, int count = 1) => T.Try(s, new Command { Type = CommandType.PrepareBuilding, Building = k, Count = count });
            Assert.AreEqual(RefuseReason.NotReady, Try(s, CommandType.StampBuilding, 0, new V2(84, 60)));
            Assert.AreEqual(RefuseReason.None, Prepare(BuildingKind.AxeHall));
            int paid = 5000 - s.Player.Wood; Assert.AreEqual(Rules.Of(BuildingKind.AxeHall).Wood, paid);
            Assert.AreEqual(RefuseReason.WrongTarget, Prepare(BuildingKind.Burrow), "one at a time");
            Assert.AreEqual(RefuseReason.None, Prepare(BuildingKind.AxeHall, 0)); Assert.AreEqual(5000, s.Player.Wood, "given back");
            Assert.AreEqual(RefuseReason.NotThisPeople, Prepare(BuildingKind.Barracks));
            Prepare(BuildingKind.AxeHall);
            Assert.IsTrue(T.RunUntil(s, 90, () => s.Player.PrepareProgress >= 1));
            Assert.AreEqual(RefuseReason.Blocked, Try(s, CommandType.StampBuilding, 0, new V2(160, 60)), "too far from home");
            Assert.AreEqual(RefuseReason.TooCloseToEnemy, Try(s, CommandType.StampBuilding, 0, new V2(200, 176)));
            Assert.AreEqual(RefuseReason.None, Try(s, CommandType.StampBuilding, 0, new V2(90, 60)));
            Assert.AreEqual(1, T.Building(s, BuildingKind.AxeHall).BuildProgress); Assert.IsFalse(s.Player.Preparing);
        }

        // ---------------------------------------------------------------- Gorrak

        [Test]
        public void TheGorrakTakeWhatTheyBeat()
        {
            foreach (Race race in new[] { Race.Gorrak, Race.Hearthfolk })
            {
                ISim s = Rich(race);
                int enemy = Foe(s, UnitKind.Bladedancer, Open), house = SimDev.Build(s, BuildingKind.BladeGlade, Team.Enemy, new V2(140, 60)), hall = SimDev.Build(s, BuildingKind.HeartTree, Team.Enemy, new V2(150, 40));
                T.Run(s, 0.1f);
                s.Player.Food = s.Player.Wood = s.Player.Gold = 0;
                ((IMissionHost)s).Damage(enemy, 9999); s.Step();
                UnitRule r = Rules.Of(UnitKind.Bladedancer);
                bool takes = race == Race.Gorrak;
                Assert.AreEqual(takes ? (int)(r.Food * Rules.LootPart) : 0, s.Player.Food); Assert.AreEqual(takes ? (int)(r.Gold * Rules.LootPart) : 0, s.Player.Gold);
                ((IMissionHost)s).Damage(house, 99999); s.Step();
                Assert.AreEqual(takes ? (int)(Rules.Of(BuildingKind.BladeGlade).Wood * Rules.LootBuildingPart) : 0, s.Player.Wood);
                s.Player.Food = 0; ((IMissionHost)s).Damage(hall, 99999); s.Step();
                Assert.AreEqual(takes ? Rules.LootHall : 0, s.Player.Food);
            }
        }

        [Test]
        public void TheHerdFeedsAndTheVillageWalksWhileItWorks()
        {
            ISim s = Rich(Race.Gorrak);
            int pen = House(s, BuildingRole.Farm, new V2(80, 44)), pit = House(s, BuildingRole.Barracks, new V2(84, 66));
            int beast = Own(s, UnitKind.HerdBeast, new V2(88, 50));
            s.Player.Food = 0;
            Assert.IsTrue(T.RunUntil(s, 90, () => s.Player.Food >= 10), "no food from the beast");
            Assert.AreEqual(pen, U(s, beast).TargetId);
            Fill(s);
            BuildingState hall = Hall(s);
            V2 h = hall.Pos, p = B(s, pit).Pos, f = B(s, pen).Pos;
            Assert.AreEqual(RefuseReason.None, T.Try(s, new Command { Type = CommandType.Train, Unit = UnitKind.GorrakWarrior, Target = pit }));
            Assert.AreEqual(RefuseReason.None, Try(s, CommandType.MoveBuilding, hall.Id, h + new V2(30, -10), 2));
            int warriors = T.Count(s, UnitKind.GorrakWarrior);
            Assert.IsTrue(T.RunUntil(s, 40, () => T.Count(s, UnitKind.GorrakWarrior) > warriors), "it does not train on the way");
            Assert.IsTrue(T.RunUntil(s, 120, () => s.Buildings.All(b => b.Motion == BuildingMotion.Fixed)), "they do not arrive");
            Assert.Greater((hall.Pos - h).Length, 20); Assert.Greater((B(s, pit).Pos - p).Length, 14); Assert.Greater((B(s, pen).Pos - f).Length, 14);
            Assert.IsTrue(T.RunUntil(s, 30, () => (U(s, beast).Pos - B(s, pen).Pos).Length < Rules.HerdRadius + 4), "the beast stays behind");
        }

        [Test]
        public void ThrownWarriorsHurtAndAreGladAndNeedARest()
        {
            ISim s = Rich(Race.Gorrak);
            int a = Own(s, UnitKind.GorrakWarrior, new V2(100, 70)), herder = Own(s, UnitKind.Herder, new V2(100, 74)), troll = Own(s, UnitKind.Troll, new V2(96, 70));
            int enemy = Foe(s, UnitKind.Axeguard, Open);
            ((IMissionHost)s).Order(enemy, MissionOrder.Guard, Open);
            Assert.AreEqual(RefuseReason.WrongTarget, Try(s, CommandType.ThrowUnits, 0, Open, 1, troll), "too heavy");
            T.Drain(s);
            Assert.AreEqual(RefuseReason.None, Try(s, CommandType.ThrowUnits, 0, Open, 1, a, herder));
            Assert.IsTrue(T.RunUntil(s, 5, () => U(s, a).Height == 0));
            Assert.AreEqual(U(s, enemy).MaxHp - Rules.ThrowDamage, U(s, enemy).Hp, 6, "only the warrior hurts");
            Assert.AreEqual(RefuseReason.Cooldown, Try(s, CommandType.ThrowUnits, 0, new V2(100, 70), 1, a));
            T.Run(s, Rules.ThrowAgainSeconds + 1);
            if (U(s, a) != null) Assert.AreEqual(RefuseReason.None, Try(s, CommandType.ThrowUnits, 0, new V2(100, 70), 1, a));
            Assert.AreEqual(RefuseReason.Blocked, Try(s, CommandType.ThrowUnits, 0, new V2(60, 165) + new V2(25, -13), 1, herder), "into the river");
        }

        [Test]
        public void DrumsMakeThemFaster()
        {
            float Dealt(bool drums)
            {
                ISim s = Rich(Race.Gorrak);
                int tower = SimDev.Build(s, BuildingKind.AxeHall, Team.Enemy, new V2(140, 60)), a = Own(s, UnitKind.GorrakWarrior, new V2(131, 60));
                if (drums) Own(s, UnitKind.Drummer, new V2(126, 60));
                Try(s, CommandType.WorkAt, tower, default, 1, a);
                T.Run(s, 60);
                return B(s, tower).MaxHp - B(s, tower).Hp;
            }
            Assert.AreEqual(Rules.DrumSpeed, Dealt(true) / Dealt(false), 0.08f);
        }

        // ---------------------------------------------------------------- walls, gates and machines, for every people

        [Test]
        public void AWallIsClosedAndAGateFitsIn([Values] Race race)
        {
            ISim s = Rich(race);
            BuildingKind wall = Peoples.Building(race, BuildingRole.Wall), gate = Peoples.Building(race, BuildingRole.Gate);
            int worker = s.Units.First(u => u.Kind == Peoples.Unit(race, UnitRole.Worker)).Id;
            Assert.AreEqual(RefuseReason.None, T.Try(s, new Command { Type = CommandType.BuildWall, Building = wall, Units = new[] { worker }, Path = new[] { new V2(84, 50), new V2(100, 56), new V2(100, 70) } }));
            var cells = new HashSet<(int, int)>(s.Buildings.Where(b => b.Kind == wall).Select(b => ((int)(b.Pos.X / 2), (int)(b.Pos.Z / 2))));
            Assert.Greater(cells.Count, 12);
            var seen = new HashSet<(int, int)> { cells.First() };      // every piece touches the next one with a whole side
            var open = new Queue<(int, int)>(seen);
            while (open.Count > 0) { var (x, z) = open.Dequeue(); foreach (var n in new[] { (x + 1, z), (x - 1, z), (x, z + 1), (x, z - 1) }) if (cells.Contains(n) && seen.Add(n)) open.Enqueue(n); }
            Assert.AreEqual(cells.Count, seen.Count, "there is a hole");
            Assert.IsTrue(T.RunUntil(s, 400, () => s.Buildings.Where(b => b.Kind == wall).All(b => b.BuildProgress >= 1)), "one worker does not finish it");
            Assert.AreEqual(RefuseReason.None, T.Try(s, new Command { Type = CommandType.Build, Building = gate, Point = new V2(100, 64), Units = new[] { worker } }), "no gate in the wall");
            Assert.Less(s.Buildings.Count(b => b.Kind == wall), cells.Count);
            Assert.IsTrue(T.RunUntil(s, 120, () => T.Building(s, gate).BuildProgress >= 1));
        }

        /// A wall from the edge of the land to the river, with one gate in it. Everything south of it is safe.
        static int Fence(ISim s, Race race, Team team, bool withGate)
        {
            BuildingKind wall = Peoples.Building(race, BuildingRole.Wall);
            for (int z = 1; z < 110; z += 2)
                if (!(withGate && z > 62 && z < 68)) SimDev.Build(s, wall, team, new V2(131, z));
            return withGate ? SimDev.Build(s, Peoples.Building(race, BuildingRole.Gate), team, new V2(131, 65)) : 0;
        }

        [Test]
        public void AGateOpensForFriendsAndNotForEnemies([Values] Race race)
        {
            ISim s = Rich(race);
            int gate = SimDev.Build(s, Peoples.Building(race, BuildingRole.Gate), Team.Player, new V2(101, 65));
            Assert.AreNotEqual(0, gate);
            int man = Own(s, Peoples.Unit(race, UnitRole.Foot), new V2(91, 65));
            T.Run(s, 2);
            Assert.IsFalse(B(s, gate).GateOpen);
            T.Order(s, CommandType.Move, man, 0, new V2(111, 65));
            Assert.IsTrue(T.RunUntil(s, 12, () => (U(s, man).Pos - new V2(111, 65)).Length < 3), "he does not get through");
            T.Run(s, 5);
            Assert.IsFalse(B(s, gate).GateOpen, "it stays open");
            T.Order(s, CommandType.Lift, man); s.Step();
            int foe = Foe(s, UnitKind.Skrit, new V2(105, 65));
            T.Run(s, 1);
            Assert.IsFalse(B(s, gate).GateOpen, "open for an enemy");
            Assert.AreEqual(RefuseReason.None, Try(s, CommandType.ToggleGate, gate)); Assert.IsTrue(B(s, gate).GateOpen);
            T.Run(s, 1); Assert.IsTrue(B(s, gate).GateOpen, "the player holds it open");
            Assert.AreEqual(RefuseReason.None, Try(s, CommandType.ToggleGate, gate));
            Assert.IsTrue(T.RunUntil(s, 3, () => !B(s, gate).GateOpen));
            Assert.AreEqual(RefuseReason.WrongTarget, Try(s, CommandType.ToggleGate, Hall(s).Id));
        }

        [Test]
        public void RaidersBreakAWallThatIsInTheirWay()
        {
            ISim s = Rich(Race.Hearthfolk);
            Fence(s, Race.Hearthfolk, Team.Player, true);
            int pieces = s.Buildings.Count(b => b.Kind == BuildingKind.Wall);
            var raid = new List<int>();
            for (int i = 0; i < 6; i++) { raid.Add(Foe(s, UnitKind.GorrakWarrior, new V2(150, 60 + i * 2))); ((IMissionHost)s).Order(raid[i], MissionOrder.Raid, default); }
            bool over = T.RunUntil(s, 600, () => raid.Any(r => U(s, r) != null && U(s, r).Pos.X < 125));
            Assert.IsTrue(over, "they stand in front of the wall for ever: " + string.Join(", ", raid.Select(r => U(s, r)).Where(u => u != null).Select(u => $"{u.Pos.X:0} {u.Pos.Z:0} {u.Activity} {u.TargetId}")));
            Assert.Less(s.Buildings.Count(b => b.Kind == BuildingKind.Wall || b.Kind == BuildingKind.Gate), pieces + 1);
        }

        [Test]
        public void ThePlayerBreaksAWallOfTheEnemy([Values] Race race)
        {
            ISim s = Rich(race);
            // a ring around one house
            int house = SimDev.Build(s, BuildingKind.EnemyHut, Team.Enemy, new V2(150, 60));
            for (int k = -11; k <= 11; k += 2) foreach (V2 p in new[] { new V2(150 + k, 49), new V2(150 + k, 71), new V2(139, 60 + k), new V2(161, 60 + k) }) if (s.Map.CanPlace(BuildingKind.SpikeWall, p, 0)) SimDev.Build(s, BuildingKind.SpikeWall, Team.Enemy, p);
            var army = new List<int>();
            for (int i = 0; i < 8; i++) army.Add(Own(s, Peoples.Unit(race, UnitRole.Foot), new V2(122, 53 + i * 2)));
            Assert.AreEqual(RefuseReason.None, Try(s, CommandType.WorkAt, house, default, 1, army.ToArray()));
            Assert.IsTrue(T.RunUntil(s, 300, () => B(s, house) == null), "the house behind the wall stands");
        }

        [Test]
        public void MachinesBreakHousesAndHardlyHurtPeople([Values] Race race)
        {
            ISim s = Rich(race);
            UnitKind kind = Peoples.Unit(race, UnitRole.Siege);
            int machine = Own(s, kind, new V2(120, 60)), house = SimDev.Build(s, BuildingKind.Barracks, Team.Enemy, new V2(145, 60));
            int man = Foe(s, UnitKind.Swordsman, new V2(120, 72));
            ((IMissionHost)s).Order(man, MissionOrder.Guard, U(s, man).Pos);
            Assert.AreEqual(RefuseReason.None, Try(s, CommandType.AttackMove, 0, new V2(135, 60), 1, machine));
            Assert.IsTrue(T.RunUntil(s, 60, () => B(s, house).Hp < B(s, house).MaxHp || U(s, machine) == null));
            Assert.AreNotEqual(null, U(s, machine), "one swordsman broke it before it did anything");
            float hp = B(s, house).Hp; T.Run(s, 20);
            if (U(s, machine) != null) Assert.Greater(hp - (B(s, house)?.Hp ?? 0), 60, "too weak against a house");
        }

        // ---------------------------------------------------------------- ages, wonders, legends

        [Test]
        public void EveryPeopleReachesTheLastAge([Values] Race race)
        {
            MakeLand();
            var bot = SimBot.For(race); bot.GrowTo = 4; bot.AgeWith = 10; bot.AttackWith = 999; bot.Villagers = 26;
            ISim s = SimFactory.Create(new MatchSetup { MissionId = Land, Race = race, Gift = GiftKind.HandsOfPlenty });
            BuildingState hall = Hall(s); hall.Hp = hall.MaxHp = 1e8f;
            BuildingState totem = T.Building(s, BuildingKind.WarTotem); totem.Hp = totem.MaxHp = 1e8f;      // nobody wins before the legend comes
            BuildingKind wonder = Peoples.Building(race, BuildingRole.Wonder);
            UnitKind legend = Peoples.Unit(race, UnitRole.Legend), siege = Peoples.Unit(race, UnitRole.Siege);
            var made = new HashSet<UnitKind>();
            var log = new System.Text.StringBuilder();
            while (s.Time < 60 * 60 && (T.Count(s, legend) == 0 || !made.Contains(siege)))
            {
                bot.Think(s); s.Step();
                if (s.Tick % 100 == 0) { T.Drain(s); foreach (var u in s.Units) if (u.Team == Team.Player) made.Add(u.Kind); }
                if (s.Tick % 4800 == 0) log.AppendLine(BalanceTests.Line(s));
            }
            foreach (var b in s.Buildings) if (b.Team == Team.Player && (b.BuildProgress < 1 || b.Hp < b.MaxHp * 0.5f)) log.AppendLine($"{b.Kind} {b.Id} {b.BuildProgress:0.00} {b.Hp:0}/{b.MaxHp:0} at {b.Pos.X:0} {b.Pos.Z:0}: " + string.Join(", ", s.Units.Where(u => u.TargetId == b.Id).Select(u => $"{u.Kind} {u.Activity} {u.Pos.X:0} {u.Pos.Z:0}")));
            TestContext.WriteLine($"{legend} after {s.Time / 60:0} minutes");
            Assert.AreEqual(4, s.Player.Age, log.ToString());
            Assert.IsTrue(s.Buildings.Any(b => b.Kind == wonder && b.BuildProgress >= 1), log.ToString());
            Assert.IsTrue(made.Contains(siege), "no " + siege + "\n" + log); Assert.Greater(T.Count(s, legend), 0, log.ToString());
        }

        [Test]
        public void WondersOfTheOtherPeoples()
        {
            ISim s = Rich(Race.Liraen);
            int a = Own(s, UnitKind.Bladedancer, Open); House(s, BuildingRole.Wonder, new V2(84, 50));
            T.Run(s, 1); U(s, a).Hp = 5; T.Run(s, 10);
            Assert.AreEqual(5 + 10 * Rules.MotherTreeHeal, U(s, a).Hp, 0.6f);
            Assert.AreEqual(0, Rules.Of(UnitKind.Bladedancer).Food - s.CostOf(UnitKind.Bladedancer, ResourceKind.Food));

            float Gold(bool crown)
            {
                ISim d = Rich(Race.Dorrim);
                if (crown) House(d, BuildingRole.Wonder, new V2(60, 34));
                House(d, BuildingRole.Store, new V2(88, 70));
                NodeState rock = T.Node(d, ResourceKind.Gold, new V2(88, 80));
                Try(d, CommandType.WorkAt, rock.Id, default, 1, d.Units.Where(u => u.Kind == UnitKind.Miner).Select(u => u.Id).ToArray());
                d.Player.Gold = 0; T.Run(d, 150);
                return d.Player.Gold;
            }
            Assert.Greater(Gold(true), Gold(false) * 1.15f);
        }

        [Test]
        public void AgesHaveAnEndAndAPrice([Values] Race race)
        {
            ISim s = Rich(race, GiftKind.None, 1);
            for (int age = 2; age <= 4; age++)
            {
                AgeRule rule = Rules.AgeCost(age);
                if (age == 2) { House(s, BuildingRole.Store, new V2(84, 44)); House(s, BuildingRole.Barracks, new V2(84, 60)); }
                if (age == 3) { Assert.AreNotEqual(RefuseReason.None, Try(s, CommandType.AdvanceAge), "the houses of age 2 are missing"); House(s, BuildingRole.Range, new V2(100, 60)); House(s, BuildingRole.Stable, new V2(100, 44)); }
                if (age == 4) { House(s, BuildingRole.Siege, new V2(116, 60)); House(s, BuildingRole.Gate, new V2(117, 45)); }
                Fill(s);
                Assert.AreEqual(RefuseReason.None, Try(s, CommandType.AdvanceAge), "age " + age);
                Assert.AreEqual(5000 - rule.Food, s.Player.Food);
                Assert.IsTrue(T.RunUntil(s, rule.Seconds + 5, () => s.Player.Age == age));
            }
            Assert.AreNotEqual(RefuseReason.None, Try(s, CommandType.AdvanceAge), "there is no fifth age");
        }

        // ---------------------------------------------------------------- the gifts

        [Test]
        public void TheOathBringsBackSoldiersOfEveryPeople([Values] Race race)
        {
            ISim s = Rich(race, GiftKind.OathOfRebirth);
            UnitKind foot = Peoples.Unit(race, UnitRole.Foot);
            int a = Own(s, foot, Open), before = T.Count(s, foot);
            ((IMissionHost)s).Damage(a, 9999); T.Run(s, 15);
            Assert.AreEqual(before, T.Count(s, foot), foot + " did not come back");
            UnitKind machine = Peoples.Unit(race, UnitRole.Siege);
            int m = Own(s, machine, Open);
            ((IMissionHost)s).Damage(m, 9999); T.Run(s, 15);
            Assert.AreEqual(0, T.Count(s, machine), "a machine does not live");
        }

        [Test]
        public void OtherPeoplesAreRefused()
        {
            var own = new Dictionary<CommandType, Race> { [CommandType.RaiseBanner] = Race.Hearthfolk, [CommandType.PlantTree] = Race.Liraen, [CommandType.WakeTree] = Race.Liraen, [CommandType.DigTunnel] = Race.Dorrim,
                [CommandType.PrepareBuilding] = Race.Dorrim, [CommandType.StampBuilding] = Race.Dorrim, [CommandType.ThrowUnits] = Race.Gorrak };
            foreach (Race race in Peoples.All)
            {
                ISim s = Rich(race);
                foreach (var pair in own) if (pair.Value != race) Assert.AreEqual(RefuseReason.NotThisPeople, Try(s, pair.Key, 0, Open), race + " " + pair.Key);
                if (race == Race.Hearthfolk || race == Race.Dorrim) Assert.AreEqual(RefuseReason.NotThisPeople, Try(s, CommandType.MoveBuilding, Hall(s).Id, Open));
            }
        }

        // ---------------------------------------------------------------- the enemy can be any people

        [Test]
        public void TheEnemyCanBeAnyPeople([Values] Race own, [Values] Race enemy)
        {
            MakeLand();
            ISim s = SimFactory.Create(new MatchSetup { MissionId = Land, Race = own });
            var host = (IMissionHost)s;
            V2 at = new V2(120, 50);
            int tower = SimDev.Build(s, Peoples.Building(enemy, BuildingRole.Tower), Team.Enemy, new V2(150, 50));
            var raid = new List<int>();
            foreach (var role in new[] { UnitRole.Foot, UnitRole.Ranged, UnitRole.Mounted, UnitRole.Siege })
                for (int i = 0; i < (role == UnitRole.Siege ? 1 : 3); i++) { raid.Add(Foe(s, Peoples.Unit(enemy, role), at + new V2(i * 2, (int)role))); host.Order(raid[raid.Count - 1], MissionOrder.Raid, default); }
            float hall = Hall(s).MaxHp;
            Assert.IsTrue(T.RunUntil(s, 240, () => s.Result == MatchResult.Lost || Hall(s).Hp < hall), "they do not reach the Hall");
            int xp = s.Player.HeroXp;
            host.Damage(raid.First(r => U(s, r) != null), 99999); s.Step();
            Assert.Greater(s.Player.HeroXp, xp, "no experience for " + enemy);
            Assert.IsNotNull(B(s, tower));
        }

        // ---------------------------------------------------------------- Return by Death needs this

        /// Ten minutes of a rich match with everything of the people in motion.
        static ISim Busy(Race race, int steps, out SimBot bot)
        {
            ISim s = Rich(race, GiftKind.OathOfRebirth);
            bot = SimBot.For(race); bot.GrowTo = 4; bot.Villagers = 26;
            for (int i = 0; i < steps; i++) { bot.Think(s); s.Step(); if (i % 400 == 0) { Fill(s); T.Drain(s); } if (i % 1500 == 1499) SimDev.NextWaveNow(s); Special(s, i); }
            return s;
        }

        static void Special(ISim s, int i)
        {
            if (i % 300 != 299) return;
            BuildingState hall = Hall(s);
            int[] some = s.Units.Where(u => u.Team == Team.Player && u.Hp > 0).Take(4).Select(u => u.Id).ToArray();
            switch (s.Setup.Race)
            {
                case Race.Hearthfolk: s.Enqueue(new Command { Type = CommandType.RaiseBanner, Point = hall.Pos + new V2(20, 5), Count = i % 600 < 300 ? 1 : 0 }); break;
                case Race.Liraen:
                    s.Enqueue(new Command { Type = CommandType.PlantTree, Point = hall.Pos + new V2(25 + i / 300 * 3, 15) });
                    s.Enqueue(new Command { Type = CommandType.MoveBuilding, Target = s.Buildings.Last(b => b.Team == Team.Player).Id, Point = hall.Pos + new V2(40, -10) }); break;
                case Race.Dorrim:
                    s.Enqueue(new Command { Type = CommandType.DigTunnel, Path = new[] { hall.Pos + new V2(20, i / 300 * 2), hall.Pos + new V2(50, i / 300 * 2) } });
                    s.Enqueue(new Command { Type = CommandType.UsePassage, Units = some, Target = s.Buildings.Last(b => b.Team == Team.Player).Id }); break;
                default:
                    s.Enqueue(new Command { Type = CommandType.ThrowUnits, Units = some, Point = hall.Pos + new V2(30, 0) });
                    s.Enqueue(new Command { Type = CommandType.MoveBuilding, Target = hall.Id, Count = 2, Point = hall.Pos + new V2(i % 600 < 300 ? 12 : -12, 4) }); break;
            }
        }

        [Test]
        public void ACopyOfEveryPeopleGoesOnInTheSameWay([Values] Race race)
        {
            foreach (int steps in new[] { 1500, 6010, 12005 })
            {
                ISim a = Busy(race, steps, out _);
                ISim b = a.Copy(), c = SimSave.Read(SimSave.Unpack(SimSave.Pack(SimSave.Write(a))));
                MatchTests.SameState(a, b);
                Assert.AreEqual(a.StateHash(), b.StateHash()); Assert.AreEqual(a.StateHash(), c.StateHash());
                SimBot x = SimBot.For(race), y = SimBot.For(race), z = SimBot.For(race);
                for (int i = 0; i < 2000; i++)
                {
                    x.Think(a); a.Step(); y.Think(b); b.Step(); z.Think(c); c.Step();
                    Special(a, i); Special(b, i); Special(c, i);
                    if (i % 50 != 0) continue;
                    Assert.AreEqual(a.StateHash(), b.StateHash(), "copy, step " + i); Assert.AreEqual(a.StateHash(), c.StateHash(), "save, step " + i);
                }
            }
        }

        [Test]
        public void StepsOfEveryPeopleMakeNoMemory([Values] Race race)
        {
            T.Run(Busy(race, 4000, out _), 40);
            ISim s = Busy(race, 4000, out _);
            for (int i = 0; i < 30; i++) { Own(s, Peoples.Unit(race, UnitRole.Foot), new V2(110 + i % 6, 60 + i / 6)); Foe(s, UnitKind.GorrakWarrior, new V2(126 + i % 6, 60 + i / 6)); }
            T.Run(s, 3); T.Drain(s);
            long before = GC.GetAllocatedBytesForCurrentThread();
            T.Run(s, 20);
            long made = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0, made, "bytes in 400 steps");
        }

        [Test]
        public void StepsOfEveryPeopleAreShort([Values] Race race)
        {
            ISim s = Busy(race, 6000, out _);
            for (int i = 0; i < 60; i++) { Own(s, Peoples.Unit(race, i % 3 == 0 ? UnitRole.Ranged : UnitRole.Foot), new V2(110 + i % 10, 60 + i / 10)); Foe(s, Peoples.Unit(Race.Liraen, i % 3 == 0 ? UnitRole.Ranged : UnitRole.Foot), new V2(130 + i % 10, 60 + i / 10)); }
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 400; i++) { Special(s, i); s.Step(); }
            double average = watch.Elapsed.TotalMilliseconds / 400;
            TestContext.WriteLine($"{s.Units.Count} units, {s.Buildings.Count} buildings: average {average:0.000} ms");
            Assert.Less(average, 1.5);
        }

        [Test]
        public void ALongMatchOfEveryPeopleStaysSound([Values] Race race)
        {
            ISim s = Rich(race, GiftKind.LegionsCall);
            var bot = SimBot.For(race); bot.AttackWith = 999; bot.GrowTo = 4;
            BuildingState hall = Hall(s); hall.Hp = hall.MaxHp = 1e9f;
            BuildingState totem = T.Building(s, BuildingKind.WarTotem); totem.Hp = totem.MaxHp = 1e9f;
            for (int i = 0; i < 40 * 60 * Rules.StepsPerSecond; i++)
            {
                bot.Think(s); s.Step(); Special(s, i);
                if (s.Tick % 200 != 0) continue;
                T.Drain(s);
                var ids = new HashSet<int>();
                foreach (var u in s.Units)
                {
                    Assert.IsTrue(ids.Add(u.Id));
                    Assert.IsTrue(u.Pos.X >= 0 && u.Pos.X <= 256 && u.Pos.Z >= 0 && u.Pos.Z <= 256 && !float.IsNaN(u.Hp) && u.Hp <= u.MaxHp + 0.01f, $"{u.Kind} at {u.Pos.X}, {u.Pos.Z}, {u.Hp} hp");
                }
                foreach (var b in s.Buildings) { Assert.IsTrue(ids.Add(b.Id)); Assert.IsTrue(b.Pos.X > 0 && b.Pos.X < 256 && b.Pos.Z > 0 && b.Pos.Z < 256); }
                Assert.IsTrue(s.Player.Food >= 0 && s.Player.Wood >= 0 && s.Player.Gold >= 0 && s.Player.Stone >= 0);
                Assert.LessOrEqual(s.Player.Population, 60 + Rules.LegionSwordsmen + Rules.LegionArchers);
            }
        }
    }
}
