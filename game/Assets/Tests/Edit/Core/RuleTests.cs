// The rules of DESIGN.md 6 and 7, one test for each line of the table in 17.2.
using System;
using System.Collections.Generic;
using CM.Core;
using NUnit.Framework;

namespace CM.Tests.CoreTests
{
    public class EconomyTests
    {
        [Test]
        public void StartIsAsWritten()
        {
            var s = T.Sim();
            Assert.AreEqual((200, 200, 100), (s.Player.Food, s.Player.Wood, s.Player.Gold));
            Assert.AreEqual((3, 2, 6, 4, 1), (T.Count(s, UnitKind.Villager), T.Count(s, UnitKind.Swordsman), T.Count(s, UnitKind.GorrakWarrior), T.Count(s, UnitKind.Slinger), T.Count(s, UnitKind.Troll)));
            Assert.AreEqual((5, 10), (s.Player.Population, s.Player.PopulationCap));
            int wood = 0, food = 0, gold = 0;
            foreach (var n in s.Nodes) if (n.Kind == ResourceKind.Wood) wood++; else if (n.Kind == ResourceKind.Food) food++; else gold++;
            Assert.AreEqual((230, 12, 3), (wood, food, gold));
            foreach (var n in s.Nodes) Assert.IsTrue(s.Map.Walkable(n.Pos), "a tree stands in the water or in a building");
        }

        [Test]
        public void VillagerDeliversWood()
        {
            var s = T.Sim();
            int v = T.First(s, UnitKind.Villager).Id;
            var tree = T.Node(s, ResourceKind.Wood, new V2(60, 60));
            T.Lift(s, v);
            T.Drop(s, v, tree.Pos, tree.Id);
            Assert.IsTrue(T.RunUntil(s, 90, () => s.Player.Wood == 210), "wood " + s.Player.Wood);
            Assert.AreEqual(90, tree.Amount);
            var e = T.Find(s, SimEventType.ResourceDelivered);
            Assert.AreEqual((v, (int)ResourceKind.Wood, 10f), (e.A, e.B, e.Value));
            Assert.IsTrue(T.RunUntil(s, 30, () => T.Unit(s, v).Activity == Activity.Gather), "she does not go back");
            Assert.AreEqual(tree.Id, T.Unit(s, v).TargetId);
        }

        [Test]
        public void DroppedWithoutTargetTakesWhatLiesThere()
        {
            var s = T.Sim();
            int v = T.First(s, UnitKind.Villager).Id;
            var bush = T.Node(s, ResourceKind.Food, new V2(60, 60));
            T.Lift(s, v);
            T.Drop(s, v, bush.Pos + new V2(1, 0));
            T.Run(s, 3);
            Assert.AreEqual((Activity.Gather, bush.Id), (T.Unit(s, v).Activity, T.Unit(s, v).TargetId));
        }

        [Test]
        public void VillagerFindsNextTree()
        {
            var s = T.Sim();
            int v = T.First(s, UnitKind.Villager).Id;
            var tree = T.Node(s, ResourceKind.Wood, new V2(60, 60));
            tree.Amount = 13;
            T.Order(s, CommandType.WorkAt, v, tree.Id);
            Assert.IsTrue(T.RunUntil(s, 240, () => s.Player.Wood >= 230), "wood " + s.Player.Wood);
            Assert.AreEqual(0, tree.Amount);
            int next = T.Unit(s, v).TargetId;
            Assert.AreNotEqual(tree.Id, next);
            foreach (var n in s.Nodes) if (n.Id == next) Assert.LessOrEqual((n.Pos - tree.Pos).Length, 20);
        }

        [Test]
        public void EveryKindIsGatheredAtItsSpeed([Values] ResourceKind kind)
        {
            if (kind == ResourceKind.None || kind == ResourceKind.Stone) return;      // no stone in Hearthmere: SecondBuildTests
            var s = T.Sim();
            int v = T.First(s, UnitKind.Villager).Id;
            T.Order(s, CommandType.WorkAt, v, T.Node(s, kind, new V2(60, 60)).Id);
            Assert.IsTrue(T.RunUntil(s, 60, () => T.Unit(s, v).Activity == Activity.Gather));
            int start = s.Tick;
            Assert.IsTrue(T.RunUntil(s, 60, () => T.Unit(s, v).CarryAmount == 10));
            float rate = kind == ResourceKind.Wood ? 0.39f : kind == ResourceKind.Gold ? 0.38f : 0.31f;
            Assert.AreEqual(10 / rate, (s.Tick - start) * 0.05f, 0.2f);
        }

        [Test]
        public void FarmFeedsOneVillagerWithoutEnd()
        {
            var s = T.Sim();
            var ids = new List<int>();
            foreach (var u in s.Units) if (u.Kind == UnitKind.Villager) ids.Add(u.Id);
            Assert.AreEqual(RefuseReason.None, T.Try(s, new Command { Type = CommandType.Build, Building = BuildingKind.Farm, Point = new V2(60, 50), Units = new[] { ids[0] } }));
            Assert.IsTrue(T.RunUntil(s, 60, () => s.Player.Food >= 210), "the builder does not work on his farm");
            int farm = T.Building(s, BuildingKind.Farm).Id;
            Assert.AreEqual(RefuseReason.WrongTarget, T.Try(s, new Command { Type = CommandType.WorkAt, Units = new[] { ids[1] }, Target = farm }), "two on one farm");
            int before = s.Player.Food;
            T.Run(s, 120);
            Assert.That(s.Player.Food - before, Is.InRange(20, 39));      // 120 s x 0.32 = 38 without walking
        }

        [Test]
        public void CostsArePaidOnce()
        {
            var s = T.Sim();
            int hall = T.Building(s, BuildingKind.Hall).Id;
            s.Enqueue(new Command { Type = CommandType.Train, Unit = UnitKind.Villager, Target = hall });
            s.Enqueue(new Command { Type = CommandType.Build, Building = BuildingKind.House, Point = new V2(80, 60) });
            s.Step();
            Assert.AreEqual((150, 170, 100), (s.Player.Food, s.Player.Wood, s.Player.Gold));
            T.Run(s, 24.8f);
            Assert.AreEqual(3, T.Count(s, UnitKind.Villager));
            T.Run(s, 0.4f);
            Assert.AreEqual(4, T.Count(s, UnitKind.Villager));
            Assert.AreEqual((150, 170, 100), (s.Player.Food, s.Player.Wood, s.Player.Gold));
            s.Enqueue(new Command { Type = CommandType.Train, Unit = UnitKind.Villager, Target = hall, Count = 2 });
            s.Step();
            Assert.AreEqual((50, 2), (s.Player.Food, T.Building(s, hall).QueueLength));
            s.Enqueue(new Command { Type = CommandType.CancelTrain, Target = hall });
            s.Step();
            Assert.AreEqual((100, 1), (s.Player.Food, T.Building(s, hall).QueueLength));
        }

        [Test]
        public void BuildingTakesItsTime([Values(1, 3)] int builders)
        {
            var s = T.Sim();
            var ids = new List<int>();
            foreach (var u in s.Units) if (u.Kind == UnitKind.Villager && ids.Count < builders) ids.Add(u.Id);
            s.Enqueue(new Command { Type = CommandType.Build, Building = BuildingKind.Barracks, Point = new V2(81, 77), Units = ids.ToArray() });
            s.Step();
            var b = T.Building(s, BuildingKind.Barracks);
            Assert.Less(b.Hp, b.MaxHp * 0.2f);
            Assert.IsFalse(s.Map.Walkable(b.Pos));
            Assert.IsTrue(T.RunUntil(s, 20, () => { int n = 0; foreach (int id in ids) if (T.Unit(s, id).Activity == Activity.Build) n++; return n == builders; }));
            float from = b.BuildProgress;
            int tick = s.Tick;
            Assert.IsTrue(T.RunUntil(s, 60, () => b.BuildProgress >= 1));
            Assert.AreEqual((1 - from) * 45 / (1 + 0.5f * (builders - 1)), (s.Tick - tick) * 0.05f, 0.3f);
            Assert.AreEqual(1200, b.Hp, 0.5f);
        }

        [Test]
        public void VillagersRepair()
        {
            var s = T.Sim();
            var hall = T.Building(s, BuildingKind.Hall);
            hall.Hp = 2000;
            int v = T.First(s, UnitKind.Villager).Id;
            T.Lift(s, v);
            T.Drop(s, v, hall.Pos, hall.Id);
            Assert.IsTrue(s.Map.Walkable(T.Unit(s, v).Pos), "she stands inside the wall");
            Assert.IsTrue(T.RunUntil(s, 40, () => hall.Hp >= 2400), "hp " + hall.Hp);
        }

        [Test]
        public void RefusedWithReason()
        {
            var seen = new HashSet<RefuseReason>();
            void Expect(RefuseReason reason, ISim s, Command c) { Assert.AreEqual(reason, T.Try(s, c)); seen.Add(reason); }

            var a = T.Sim();
            int hall = T.Building(a, BuildingKind.Hall).Id, man = T.First(a, UnitKind.Swordsman).Id;
            var villager = new Command { Type = CommandType.Train, Unit = UnitKind.Villager, Target = hall };
            a.Player.Food = 49; Expect(RefuseReason.NotEnoughFood, a, villager);
            a.Player.Wood = 29; Expect(RefuseReason.NotEnoughWood, a, new Command { Type = CommandType.Build, Building = BuildingKind.House, Point = new V2(80, 60) });
            a.Player.Food = 1000; a.Player.Wood = 1000; a.Player.Gold = 19;
            int barracks = SimDev.Build(a, BuildingKind.Barracks, Team.Player, new V2(81, 77));
            Expect(RefuseReason.NotEnoughGold, a, new Command { Type = CommandType.Train, Unit = UnitKind.Swordsman, Target = barracks });
            Expect(RefuseReason.NeedsAge, a, new Command { Type = CommandType.Train, Unit = UnitKind.Spearman, Target = barracks });
            Expect(RefuseReason.NeedsAge, a, new Command { Type = CommandType.Build, Building = BuildingKind.Watchtower, Point = new V2(80, 60) });
            Expect(RefuseReason.Blocked, a, new Command { Type = CommandType.Build, Building = BuildingKind.House, Point = new V2(60, 60) });
            Expect(RefuseReason.Locked, a, new Command { Type = CommandType.CastMeteor, Point = new V2(60, 60) });
            Expect(RefuseReason.Locked, a, new Command { Type = CommandType.AdvanceAge });
            Expect(RefuseReason.WrongTarget, a, new Command { Type = CommandType.WorkAt, Units = new[] { man }, Target = a.Nodes[5].Id });
            var wind = new Command { Type = CommandType.CastWind, Point = T.Field, Direction = new V2(1, 0) };
            Expect(RefuseReason.None, a, wind);
            Expect(RefuseReason.Cooldown, a, wind);
            for (int i = 0; i < 5; i++) Expect(RefuseReason.None, a, villager);
            Expect(RefuseReason.PopulationFull, a, new Command { Type = CommandType.Train, Unit = UnitKind.Villager, Target = 0 }.Also(c => { a.Player.Food = 999; SimDev.Spawn(a, UnitKind.Swordsman, Team.Player, new V2(75, 75)); c.Target = hall; c.Type = CommandType.CancelTrain; }).Also(c => { T.Try(a, c); c.Type = CommandType.Train; }));
            T.Lift(a, man);
            Expect(RefuseReason.TooCloseToEnemy, a, new Command { Type = CommandType.Drop, Units = new[] { man }, Point = new V2(180, 196) });

            Expect(RefuseReason.NotThisPeople, a, new Command { Type = CommandType.Build, Building = BuildingKind.Nest, Point = new V2(80, 60) });
            a.Player.Age = 4; a.Player.Food = a.Player.Wood = a.Player.Gold = 5000; a.Player.Stone = 0;
            Expect(RefuseReason.NotEnoughStone, a, new Command { Type = CommandType.Build, Building = BuildingKind.Wall, Point = new V2(80, 60) });
            Expect(RefuseReason.NotReady, SimFactory.Create(new MatchSetup { Race = Race.Dorrim }), new Command { Type = CommandType.StampBuilding, Point = new V2(80, 60) });

            foreach (RefuseReason r in Enum.GetValues(typeof(RefuseReason))) Assert.Contains(r, new List<RefuseReason>(seen));
        }

        [Test]
        public void PlacementRules()
        {
            var s = T.Sim();
            bool Can(BuildingKind k, float x, float z) => s.Map.CanPlace(k, new V2(x, z), 0);
            Assert.IsTrue(Can(BuildingKind.House, 80, 60));
            Assert.IsFalse(Can(BuildingKind.House, 60, 60), "on the Hall");
            Assert.IsFalse(Can(BuildingKind.House, 88, 80), "on gold");
            Assert.IsFalse(Can(BuildingKind.House, 82, 150), "in the river");
            Assert.IsFalse(Can(BuildingKind.House, 60, 165), "in the ford");
            Assert.IsFalse(Can(BuildingKind.House, 110, 130), "on the bridge");
            Assert.IsFalse(Can(BuildingKind.Barracks, 40, 124), "on the steep hill");
            Assert.IsFalse(Can(BuildingKind.House, 30, 118), "on the shrine");
            Assert.IsFalse(Can(BuildingKind.House, 1, 1), "over the edge");
            Assert.IsFalse(Can(BuildingKind.House, -500, 60), "far outside");
            Assert.IsFalse(s.Map.CanPlace(BuildingKind.House, T.First(s, UnitKind.Swordsman).Pos, 0), "on a person");
            V2 snapped = Rules.Snap(BuildingKind.House, new V2(80, 60));
            Assert.AreEqual((1f, 1f), (snapped.X % 2, snapped.Z % 2));
            s.Enqueue(new Command { Type = CommandType.Build, Building = BuildingKind.House, Point = new V2(80, 60) });
            s.Step();
            Assert.IsFalse(Can(BuildingKind.House, 80, 60), "on a building site");
        }

        [Test]
        public void PopulationLimit()
        {
            var s = T.Sim();
            SimDev.AddResources(s, 5000);
            int hall = T.Building(s, BuildingKind.Hall).Id;
            for (int i = 0; i < 40; i++) { s.Enqueue(new Command { Type = CommandType.Train, Unit = UnitKind.Villager, Target = hall }); T.Run(s, 6); }
            Assert.AreEqual((10, 10), (s.Player.Population, s.Player.PopulationCap));
            for (int i = 0; i < 12; i++) SimDev.Build(s, BuildingKind.House, Team.Player, new V2(103 + i % 6 * 8, 61 + i / 6 * 8));
            s.Step();
            Assert.AreEqual(60, s.Player.PopulationCap);
        }

        [Test]
        public void AgeNeedsTwoBuildings()
        {
            var s = T.Sim();
            var next = new Command { Type = CommandType.AdvanceAge };
            SimDev.AddResources(s, 1000);
            for (int i = 0; i < 2; i++) { SimDev.Build(s, BuildingKind.House, Team.Player, new V2(103 + i * 8, 61)); SimDev.Build(s, BuildingKind.Barracks, Team.Player, new V2(105 + i * 12, 75)); }
            SimDev.Build(s, BuildingKind.Farm, Team.Player, new V2(60, 40));
            Assert.AreEqual(RefuseReason.Locked, T.Try(s, next), "houses, farms and two barracks are not two kinds");
            SimDev.Build(s, BuildingKind.Storehouse, Team.Player, new V2(81, 41));
            int food = s.Player.Food;
            Assert.AreEqual(RefuseReason.None, T.Try(s, next));
            Assert.AreEqual(food - 500, s.Player.Food);
            Assert.AreEqual(RefuseReason.WrongTarget, T.Try(s, next), "twice at the same time");
            T.Run(s, 59);
            Assert.AreEqual(1, s.Player.Age);
            T.Run(s, 1.2f);
            Assert.AreEqual((2, 0f), (s.Player.Age, s.Player.AgeProgress));
            Assert.AreEqual(2, T.Find(s, SimEventType.AgeReached).A);
            Assert.AreEqual(RefuseReason.None, T.Try(s, new Command { Type = CommandType.Build, Building = BuildingKind.Watchtower, Point = new V2(80, 60) }));
        }

        [Test]
        public void TrainedPeopleGoToTheRally()
        {
            var s = T.Sim();
            SimDev.AddResources(s, 1000);
            int hall = T.Building(s, BuildingKind.Hall).Id, b = SimDev.Build(s, BuildingKind.Barracks, Team.Player, new V2(81, 77));
            var bush = T.Node(s, ResourceKind.Food, new V2(60, 60));
            s.Enqueue(new Command { Type = CommandType.SetRally, Target = hall, Point = bush.Pos });
            s.Enqueue(new Command { Type = CommandType.SetRally, Target = b, Point = new V2(100, 90) });
            s.Enqueue(new Command { Type = CommandType.Train, Unit = UnitKind.Villager, Target = hall });
            s.Enqueue(new Command { Type = CommandType.Train, Unit = UnitKind.Swordsman });      // finds the barracks itself
            T.Run(s, 45);
            Assert.AreEqual((Activity.Gather, bush.Id), (s.Units[s.Units.Count - 1].Activity, s.Units[s.Units.Count - 1].TargetId));
            Assert.Less((s.Units[s.Units.Count - 2].Pos - new V2(100, 90)).Length, 5);
        }
    }

    internal static class Fluent { public static T2 Also<T2>(this T2 x, Action<T2> f) { f(x); return x; } }

    public class FightTests
    {
        static (int a, int b) Battle(UnitKind a, UnitKind b)
        {
            // The second side gets the team of the raiders, so that both sides fight by themselves.
            var s = T.Sim();
            var first = new List<int>();
            var second = new List<int>();
            for (int i = 0; i < 10; i++)
            {
                first.Add(SimDev.Spawn(s, a, Team.Player, new V2(118 + i * 1.6f, 76)));
                second.Add(SimDev.Spawn(s, b, Team.Enemy, new V2(118 + i * 1.6f, 46)));
            }
            s.Enqueue(new Command { Type = CommandType.AttackMove, Units = first.ToArray(), Point = new V2(125, 46) });
            int Alive(List<int> ids) { int n = 0; foreach (int id in ids) { var u = T.Unit(s, id); if (u != null && u.Hp > 0) n++; } return n; }
            T.RunUntil(s, 140, () => Alive(first) == 0 || Alive(second) == 0);
            return (Alive(first), Alive(second));
        }

        static void Beats(UnitKind strong, UnitKind weak)
        {
            var (a, b) = Battle(strong, weak);
            Assert.IsTrue(a > 0 && b == 0, $"{strong} attacks {weak}: {a} against {b} left");
            var (c, d) = Battle(weak, strong);
            Assert.IsTrue(d > 0 && c == 0, $"{weak} attacks {strong}: {c} against {d} left");
            TestContext.WriteLine($"{strong} against {weak}: {a} and {d} of 10 left");
        }

        [Test] public void SpearBeatsRider() => Beats(UnitKind.Spearman, UnitKind.Rider);
        [Test] public void RiderBeatsArcher() => Beats(UnitKind.Rider, UnitKind.Archer);
        [Test] public void ArcherBeatsSpear() => Beats(UnitKind.Archer, UnitKind.Spearman);

        [Test]
        public void DamageFollowsTheTable()
        {
            float Hit(UnitKind a, UnitKind b, V2 pa, V2 pb)
            {
                var s = T.Sim();
                int x = SimDev.Spawn(s, a, Team.Player, pa), y = SimDev.Spawn(s, b, Team.Enemy, pb);
                T.Order(s, CommandType.WorkAt, x, y);
                float damage = 0;
                T.RunUntil(s, 6, () => { foreach (var e in T.Drain(s)) if (e.Type == SimEventType.UnitHit && e.A == y && damage == 0) damage = e.Value; return damage > 0; });
                return damage;
            }
            V2 p = T.Field, q = T.Field + new V2(1.4f, 0);
            Assert.AreEqual(4, Hit(UnitKind.Swordsman, UnitKind.Skrit, p, q));
            Assert.AreEqual(3, Hit(UnitKind.Swordsman, UnitKind.GorrakWarrior, p, q));
            Assert.AreEqual(18, Hit(UnitKind.Spearman, UnitKind.FangRider, p, q));
            Assert.AreEqual(1, Hit(UnitKind.Archer, UnitKind.Troll, p, T.Field + new V2(12, 0)));
            Assert.AreEqual(1, Hit(UnitKind.Villager, UnitKind.Troll, p, T.Field + new V2(2, 0)));
            // From the hill at (142, 58), 5 m high, an arrow does 25 % more.
            Assert.AreEqual(5, Hit(UnitKind.Archer, UnitKind.Skrit, new V2(142, 58), new V2(142, 74)));
        }

        [Test]
        public void SoldiersDefendThemselvesAndReturn()
        {
            var s = T.Sim();
            int man = T.Spawn(s, UnitKind.Swordsman, T.Field), enemy = T.Spawn(s, UnitKind.Skrit, T.Field + new V2(10, 0));
            Assert.IsTrue(T.RunUntil(s, 40, () => T.Unit(s, enemy) == null));
            T.Run(s, 8);
            Assert.Less((T.Unit(s, man).Pos - T.Field).Length, 4);
        }

        [Test]
        public void MoveDoesNotFightButPathDoes()
        {
            foreach (var type in new[] { CommandType.Move, CommandType.Path })
            {
                var s = T.Sim();
                int man = T.Spawn(s, UnitKind.Swordsman, new V2(110, 92)), enemy = T.Spawn(s, UnitKind.Skrit, new V2(122, 88));
                s.Enqueue(new Command { Type = type, Units = new[] { man }, Point = new V2(135, 92), Path = new[] { new V2(120, 92), new V2(135, 92) } });
                T.Run(s, 6);
                var u = T.Unit(s, man);
                if (type == CommandType.Move) Assert.Greater(u.Pos.X, 125); else Assert.AreEqual(Activity.Attack, u.Activity);
                T.Run(s, 40);
                Assert.Less((T.Unit(s, man).Pos - new V2(135, 92)).Length, 5, type + " does not arrive");
            }
        }

        [Test]
        public void ClosedPathIsAPatrol()
        {
            var s = T.Sim();
            int man = T.Spawn(s, UnitKind.Swordsman, new V2(110, 92));
            s.Enqueue(new Command { Type = CommandType.Path, Units = new[] { man }, Loop = true, Path = new[] { new V2(110, 92), new V2(122, 92), new V2(122, 80) } });
            int turns = 0; bool far = false;
            for (int i = 0; i < 1600; i++)
            {
                s.Step();
                var p = T.Unit(s, man).Pos;
                if ((p - new V2(122, 80)).Length < 3) far = true;
                if (far && (p - new V2(110, 92)).Length < 3) { turns++; far = false; }
            }
            Assert.GreaterOrEqual(turns, 4);
        }

        [Test]
        public void PathEndsWithAnAttack()
        {
            var s = T.Sim();
            int man = T.Spawn(s, UnitKind.Swordsman, new V2(110, 92)), hut = SimDev.Build(s, BuildingKind.EnemyHut, Team.Enemy, new V2(141, 81));
            s.Enqueue(new Command { Type = CommandType.Path, Units = new[] { man }, Target = hut, Path = new[] { new V2(120, 92), new V2(130, 88) } });
            T.Run(s, 14);
            Assert.Less(T.Building(s, hut).Hp, 400);
        }

        [Test]
        public void VillagersRunToTheHallAndComeBack()
        {
            var s = T.Sim();
            int v = T.First(s, UnitKind.Villager).Id;
            var bush = T.Node(s, ResourceKind.Food, new V2(38, 38));
            T.Order(s, CommandType.WorkAt, v, bush.Id);
            Assert.IsTrue(T.RunUntil(s, 40, () => T.Unit(s, v).Activity == Activity.Gather));
            int skrit = T.Spawn(s, UnitKind.Skrit, T.Unit(s, v).Pos + new V2(-2, 0));
            Assert.IsTrue(T.RunUntil(s, 20, () => { var p = T.Unit(s, v).Pos; return p.X > 51 && p.Z > 45 || p.Z > 51 && p.X > 45; }), "she does not run");
            Assert.IsTrue(T.RunUntil(s, 60, () => T.Unit(s, skrit) == null), "the arrows of the Hall do not hit");
            Assert.IsTrue(T.RunUntil(s, 60, () => T.Unit(s, v).Activity == Activity.Gather), "she does not go back to work");
        }

        [Test]
        public void TowerAndHallShoot()
        {
            var s = T.Sim();
            SimDev.Build(s, BuildingKind.Watchtower, Team.Player, new V2(120, 92));
            int troll = T.Spawn(s, UnitKind.Troll, new V2(120, 112));
            T.Run(s, 4);
            Assert.AreEqual(350 - 2 * 3, T.Unit(s, troll).Hp, 3.1f);
            Assert.AreEqual(SimEventType.ProjectileFired, T.Find(s, SimEventType.ProjectileFired).Type);
        }

        // ---------------------------------------------------------------- powers

        static ISim WithEnemy(UnitKind kind, V2 at, out int id, GiftKind gift = GiftKind.None, int level = 1) { var s = T.Sim(gift, level); id = T.Spawn(s, kind, at); return s; }
        static Command Blow(V2 from, V2 dir) => new Command { Type = CommandType.CastWind, Point = from, Direction = dir };

        [Test]
        public void WindPushes8AndStuns()
        {
            var s = WithEnemy(UnitKind.GorrakWarrior, T.Field, out int id);
            s.Enqueue(Blow(T.Field - new V2(5, 0), new V2(1, 0)));
            T.Run(s, 0.4f);
            var u = T.Unit(s, id);
            Assert.AreEqual(8, u.Pos.X - T.Field.X, 0.01f);
            Assert.AreEqual(50, u.Hp);
            Assert.AreEqual(Activity.Stunned, u.Activity);
            T.Run(s, 0.9f);
            Assert.AreEqual(Activity.Stunned, u.Activity);
            T.Run(s, 0.3f);
            Assert.AreNotEqual(Activity.Stunned, u.Activity);

            var far = WithEnemy(UnitKind.Skrit, T.Field, out int out1);
            int side = T.Spawn(far, UnitKind.Skrit, T.Field + new V2(-5, 6)), behind = T.Spawn(far, UnitKind.Skrit, T.Field + new V2(-12, 0));
            far.Enqueue(Blow(T.Field - new V2(9, 0), new V2(1, 0)));
            far.Step();
            Assert.AreEqual((20f, 25f, 25f), (T.Unit(far, out1).Hp, T.Unit(far, side).Hp, T.Unit(far, behind).Hp), "in the cone, beside it, behind it");
        }

        [Test]
        public void WindMovesTrollsLittleAndStopsAtWalls()
        {
            var s = WithEnemy(UnitKind.Troll, T.Field, out int id);
            s.Enqueue(Blow(T.Field - new V2(5, 0), new V2(1, 0)));
            T.Run(s, 0.5f);
            Assert.AreEqual(2, T.Unit(s, id).Pos.X - T.Field.X, 0.01f);

            var w = WithEnemy(UnitKind.Skrit, new V2(75, 58), out int skrit);
            w.Enqueue(Blow(new V2(80, 58), new V2(-1, 0)));
            T.Run(w, 0.5f);
            Assert.That(T.Unit(w, skrit).Pos.X, Is.InRange(66f, 68.01f), "it flew into the Hall");
        }

        [Test]
        public void WindIntoWaterHurts()
        {
            // The river runs through (80, 151). South-west of it is dry land.
            var land = ValleyData.MapOf("hearthmere");
            var middle = new V2(85, 147.5f);
            var toRiver = new V2(0.573f, 0.819f);
            V2 bank = middle - toRiver * 8;
            Assert.IsFalse(land.IsWater(bank)); Assert.IsTrue(land.IsWater(middle));
            var s = WithEnemy(UnitKind.GorrakWarrior, bank, out int id);
            int skrit = T.Spawn(s, UnitKind.Skrit, bank + new V2(-0.8f, 0.6f) * 1.5f);
            s.Enqueue(Blow(bank - toRiver * 4, toRiver));
            T.Run(s, 0.5f);
            Assert.AreEqual(10, T.Unit(s, id).Hp, "55 - 5 - 40");
            Assert.AreEqual(0, T.Unit(s, skrit).Hp, "a Skrit drowns");
            T.Run(s, 4);
            Assert.IsTrue(s.Map.Walkable(T.Unit(s, id).Pos), "it does not climb out");
        }

        [Test]
        public void WindLeavesOwnUnitsAlone()
        {
            var s = T.Sim();
            int man = T.Spawn(s, UnitKind.Swordsman, T.Field);
            s.Enqueue(Blow(T.Field - new V2(3, 0), new V2(1, 0)));
            T.Run(s, 1);
            Assert.AreEqual((40f, T.Field.X), (T.Unit(s, man).Hp, T.Unit(s, man).Pos.X));
        }

        [Test]
        public void CooldownsHold()
        {
            var s = T.Sim(level: 3);
            var casts = new[] { Blow(T.Field, new V2(1, 0)), new Command { Type = CommandType.CastHeal, Point = T.Field }, new Command { Type = CommandType.CastMeteor, Point = T.Field } };
            float[] times = { 8, 20, 60 };
            for (int k = 0; k < 3; k++)
            {
                Assert.AreEqual(RefuseReason.None, T.Try(s, casts[k]));
                Assert.AreEqual(times[k], s.Player.CooldownFull[k], 0.001f);
                T.Run(s, times[k] - 0.2f);
                Assert.AreEqual(RefuseReason.Cooldown, T.Try(s, casts[k]));
                T.Run(s, 0.2f);
                Assert.AreEqual(RefuseReason.None, T.Try(s, casts[k]));
                T.Run(s, 5);
            }
        }

        [Test]
        public void HealHelpsOwnUnitsForFourSeconds()
        {
            var s = T.Sim(level: 3);
            int a = T.Spawn(s, UnitKind.Avatar, T.Field), far = T.Spawn(s, UnitKind.Avatar, T.Field + new V2(9, 0));
            T.Unit(s, a).Hp = 100; T.Unit(s, far).Hp = 100;
            s.Enqueue(new Command { Type = CommandType.CastHeal, Point = T.Field });
            T.Run(s, 6);
            Assert.AreEqual((140f, 100f), ((float)Math.Round(T.Unit(s, a).Hp), T.Unit(s, far).Hp));
            T.Run(s, 15);
            s.Enqueue(new Command { Type = CommandType.CastHeal, Point = T.Field });
            T.Run(s, 2);
            s.Enqueue(new Command { Type = CommandType.CastHeal, Count = 0 });      // the hand opens
            T.Run(s, 4);
            Assert.AreEqual(160, T.Unit(s, a).Hp, 1);
        }

        [Test]
        public void MeteorLandsLater()
        {
            var s = T.Sim(level: 3);
            int middle = T.Spawn(s, UnitKind.Troll, T.Field), own = T.Spawn(s, UnitKind.Swordsman, T.Field + new V2(-3, 0)), hut = SimDev.Build(s, BuildingKind.EnemyHut, Team.Enemy, T.Field + new V2(8, 0));
            s.Enqueue(new Command { Type = CommandType.CastMeteor, Point = T.Field });
            T.Run(s, 1.1f);
            Assert.AreEqual(400, T.Building(s, hut).Hp);
            float before = T.Unit(s, middle).Hp;
            T.Run(s, 0.15f);
            Assert.AreEqual(280, T.Building(s, hut).Hp);
            Assert.That(before - T.Unit(s, middle).Hp, Is.InRange(60f, 85f));
            Assert.Greater(T.Unit(s, own).Hp, 10, "own people are not hurt by the meteor");
        }

        [Test]
        public void ExperienceOpensPowers()
        {
            var s = T.Sim();
            Assert.AreEqual((1, true, false, false, 40), (s.Player.HeroLevel, s.Player.PowerUnlocked[0], s.Player.PowerUnlocked[1], s.Player.PowerUnlocked[2], s.Player.HeroXpForNext));
            for (int i = 0; i < 8; i++)
            {
                int id = T.Spawn(s, UnitKind.Skrit, T.Field);
                T.Unit(s, id).Hp = 1;
                T.Run(s, 8.1f);
                s.Enqueue(Blow(T.Unit(s, id).Pos - new V2(3, 0), new V2(1, 0)));
                s.Step();
            }
            Assert.AreEqual((2, 40, true, 120), (s.Player.HeroLevel, s.Player.HeroXp, s.Player.PowerUnlocked[1], s.Player.HeroXpForNext));
            SimDev.GiveXp(s, 5000);
            Assert.AreEqual((5, 0), (s.Player.HeroLevel, s.Player.HeroXpForNext));
        }
    }

    public class GiftTests
    {
        [Test]
        public void GiftStormSovereign()
        {
            var s = T.Sim(GiftKind.StormSovereign);
            int id = T.Spawn(s, UnitKind.GorrakWarrior, T.Field - new V2(10, 0));
            var wind = new Command { Type = CommandType.CastWind, Point = T.Field - new V2(14, 0), Direction = new V2(1, 0) };
            s.Enqueue(wind);
            T.Run(s, 0.4f);
            Assert.AreEqual(16, T.Unit(s, id).Pos.X - T.Field.X + 10, 0.01f);
            Assert.AreEqual(2.667f, s.Player.CooldownFull[0], 0.001f);
            T.Run(s, 2.1f);
            Assert.AreEqual(RefuseReason.Cooldown, T.Try(s, wind));
            T.Run(s, 0.2f);
            Assert.AreEqual(RefuseReason.None, T.Try(s, wind));
        }

        [Test]
        public void GiftHandsOfPlenty()
        {
            float SecondsForTen(GiftKind gift)
            {
                var s = T.Sim(gift);
                int v = T.First(s, UnitKind.Villager).Id;
                T.Order(s, CommandType.WorkAt, v, T.Node(s, ResourceKind.Wood, new V2(60, 60)).Id);
                T.RunUntil(s, 60, () => T.Unit(s, v).Activity == Activity.Gather);
                int start = s.Tick;
                T.RunUntil(s, 60, () => T.Unit(s, v).CarryAmount == 10);
                return (s.Tick - start) * 0.05f;
            }
            Assert.AreEqual(2, SecondsForTen(GiftKind.None) / SecondsForTen(GiftKind.HandsOfPlenty), 0.1f);
        }

        [Test]
        public void GiftLegionsCall()
        {
            var s = T.Sim(GiftKind.LegionsCall);
            Assert.AreEqual((8, 4), (T.Count(s, UnitKind.Swordsman), T.Count(s, UnitKind.Archer)), "8 soldiers and 4 archers in total");
            s.Step();
            Assert.AreEqual(5, s.Player.Population, "the people of the gift need no houses");
        }

        [Test]
        public void GiftDivineBulwark()
        {
            var s = T.Sim(GiftKind.DivineBulwark);
            Assert.AreEqual((7200f, 1200f), (T.Building(s, BuildingKind.Hall).MaxHp, T.Building(s, BuildingKind.WarTotem).MaxHp));
            s.Enqueue(new Command { Type = CommandType.Build, Building = BuildingKind.House, Point = new V2(80, 60), Units = new[] { T.First(s, UnitKind.Villager).Id } });
            T.Run(s, 40);
            Assert.AreEqual((1650f, 1650f), (T.Building(s, BuildingKind.House).MaxHp, T.Building(s, BuildingKind.House).Hp));

            // The Hall shoots 3 times harder: 12 instead of 4, before the armour. The towers do not.
            foreach (var gift in new[] { GiftKind.None, GiftKind.DivineBulwark })
            {
                var g = T.Sim(gift);
                int foe = T.Spawn(g, UnitKind.GorrakWarrior, T.Building(g, BuildingKind.Hall).Pos + new V2(0, 14));
                float full = T.Unit(g, foe).Hp, armor = Rules.Of(UnitKind.GorrakWarrior).ArmourShot;
                T.RunUntil(g, 10, () => T.Unit(g, foe) == null || T.Unit(g, foe).Hp < full);
                Assert.IsNotNull(T.Unit(g, foe));
                float hit = Math.Max(1, (gift == GiftKind.None ? 4 : 12) - armor), lost = full - T.Unit(g, foe).Hp;
                Assert.AreEqual(0, lost % hit, 0.001f, gift + ": one arrow takes " + hit + ", he lost " + lost);
            }
        }

        [Test]
        public void GiftAvatarOfWar()
        {
            var s = T.Sim(GiftKind.AvatarOfWar);
            var a = T.First(s, UnitKind.Avatar);
            Assert.AreEqual((200f, 200f), (a.Hp, a.MaxHp));
            SimDev.GiveXp(s, 40);
            Assert.AreEqual((250f, 250f), (a.Hp, a.MaxHp));
            s.Step();
            Assert.AreEqual(5, s.Player.Population);

            // hits three at once: attack 16 at level 2
            T.Lift(s, a.Id); T.Drop(s, a.Id, T.Field);
            var ids = new List<int>();
            for (int i = 0; i < 4; i++) ids.Add(T.Spawn(s, UnitKind.GorrakWarrior, T.Field + new V2(1.2f, i * 0.7f - 1)));
            T.Run(s, 0.8f);
            int hurt = 0;
            foreach (int id in ids) if (T.Unit(s, id).Hp == 55 - 15) hurt++;
            Assert.AreEqual(3, hurt);

            // falls, and is back after 60 s
            a.Hp = 1;
            Assert.IsTrue(T.RunUntil(s, 20, () => T.Count(s, UnitKind.Avatar) == 0));
            T.Run(s, 59);
            Assert.AreEqual(0, T.Count(s, UnitKind.Avatar));
            T.Run(s, 1.5f);
            Assert.AreEqual(1, T.Count(s, UnitKind.Avatar));
        }

        [Test]
        public void GiftChronoVeil()
        {
            (float way, int hits) Measure(GiftKind gift)
            {
                var s = T.Sim(gift);
                SimDev.NextWaveNow(s);
                s.Step();
                UnitState skrit = T.First(s, UnitKind.Skrit);
                V2 from = skrit.Pos;
                T.Run(s, 10);
                float way = (skrit.Pos - from).Length;
                int g = T.Spawn(s, UnitKind.GorrakWarrior, new V2(60, 68)), hits = 0;
                T.Run(s, 60);
                foreach (var e in T.Drain(s)) if (e.Type == SimEventType.UnitHit && e.B == g) hits++;
                return (way, hits);
            }
            var normal = Measure(GiftKind.None);
            var slow = Measure(GiftKind.ChronoVeil);
            Assert.AreEqual(36, normal.way, 1);
            Assert.AreEqual(0.65f, slow.way / normal.way, 0.02f);
            TestContext.WriteLine($"way {normal.way:0.0} and {slow.way:0.0} m");
        }

        [Test]
        public void GiftOathOfRebirth()
        {
            var s = T.Sim(GiftKind.OathOfRebirth);
            int man = T.Spawn(s, UnitKind.Swordsman, T.Field), v = T.Spawn(s, UnitKind.Villager, T.Field + new V2(0, 30));
            void Kill(int id) { T.Unit(s, id).Hp = 1; int e = T.Spawn(s, UnitKind.Skrit, T.Unit(s, id).Pos + new V2(1, 0)); T.RunUntil(s, 5, () => T.Unit(s, id).Hp <= 0); T.Unit(s, e).Hp = 0.5f; }
            Kill(man);
            Assert.AreEqual((0f, Activity.Dying), (T.Unit(s, man).Hp, T.Unit(s, man).Activity));
            T.Run(s, 2.8f);
            Assert.AreEqual(0, T.Unit(s, man).Hp);
            T.Run(s, 0.3f);
            Assert.AreEqual((20f, true), (T.Unit(s, man).Hp, T.Unit(s, man).Reborn));
            Assert.AreEqual(man, T.Find(s, SimEventType.UnitReborn).A);
            Assert.Less((T.Unit(s, man).Pos - T.Building(s, BuildingKind.Hall).Pos).Length, 14, "he rises at the Hall");
            T.Run(s, 6);
            Kill(man);
            T.Run(s, 5);
            Assert.IsNull(T.Unit(s, man), "it rose twice");
            Kill(v);
            T.Run(s, 5);
            Assert.IsNull(T.Unit(s, v), "villagers do not rise");
        }
    }

    public class LiftTests
    {
        [Test]
        public void LiftedUnitCannotBeHit()
        {
            var s = T.Sim();
            int man = T.Spawn(s, UnitKind.Swordsman, T.Field), e = T.Spawn(s, UnitKind.Slinger, T.Field + new V2(8, 0));
            T.RunUntil(s, 5, () => T.Unit(s, man).Hp < 40);
            T.Lift(s, man);
            float hp = T.Unit(s, man).Hp;
            T.Run(s, 10);
            Assert.AreEqual((hp, Activity.Held), (T.Unit(s, man).Hp, T.Unit(s, man).Activity));
            T.Drop(s, man, T.Field + new V2(7, 0), e);
            Assert.AreEqual(RefuseReason.Cooldown, T.Try(s, new Command { Type = CommandType.Lift, Units = new[] { man } }), "again within a second");
            T.Run(s, 0.3f);
            Assert.AreEqual(22, T.Unit(s, e).Hp, "it fights before it has landed");
            T.Run(s, 1);
            Assert.Less(T.Unit(s, e).Hp, 22);
            Assert.AreEqual(RefuseReason.WrongTarget, T.Try(s, new Command { Type = CommandType.Lift, Units = new[] { e } }), "enemies cannot be lifted");
        }

        static void Returns(V2 to, RefuseReason why, int target = 0)
        {
            var s = T.Sim();
            var u = T.First(s, UnitKind.Swordsman);
            V2 old = u.Pos;
            T.Lift(s, u.Id);
            Assert.AreEqual(why, T.Try(s, new Command { Type = CommandType.Drop, Units = new[] { u.Id }, Point = to, Target = target }));
            Assert.AreEqual(0, (u.Pos - old).Length, 0.3f);
            Assert.AreNotEqual(Activity.Held, u.Activity);
        }

        [Test] public void DropInWaterReturns() => Returns(new V2(85, 147.5f), RefuseReason.Blocked);
        [Test] public void DropNearCampReturns() => Returns(new V2(176, 180), RefuseReason.TooCloseToEnemy);
        [Test] public void DropOnTheHallReturns() => Returns(new V2(60, 60), RefuseReason.WrongTarget);
        [Test] public void DropOutsideReturns() => Returns(new V2(-40, 60), RefuseReason.Blocked);

        [Test]
        public void RefusedDropGoesOnWorking()
        {
            var s = T.Sim();
            int v = T.First(s, UnitKind.Villager).Id;
            var bush = T.Node(s, ResourceKind.Food, new V2(60, 60));
            T.Order(s, CommandType.WorkAt, v, bush.Id);
            Assert.IsTrue(T.RunUntil(s, 30, () => T.Unit(s, v).Activity == Activity.Gather));
            T.Lift(s, v);
            Assert.AreEqual(RefuseReason.Blocked, T.Try(s, new Command { Type = CommandType.Drop, Units = new[] { v }, Point = new V2(85, 147.5f) }));
            T.Run(s, 3);
            Assert.AreEqual((Activity.Gather, bush.Id), (T.Unit(s, v).Activity, T.Unit(s, v).TargetId));
        }

        [Test]
        public void DropOnEmptyGroundStaysThere()
        {
            var s = T.Sim();
            var u = T.First(s, UnitKind.Villager);
            T.Lift(s, u.Id);
            T.Drop(s, u.Id, T.Field);
            T.Run(s, 5);
            Assert.AreEqual((T.Field.X, T.Field.Z, Activity.Idle), (u.Pos.X, u.Pos.Z, u.Activity));
        }
    }
}
