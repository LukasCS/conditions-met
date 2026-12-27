// What is special in each mission: storms, trees that take root, alarm, the deep hall, yards, glass, villagers who run away. OWNER: package 22.
using System;
using System.Collections.Generic;
using System.Linq;
using CM.Core;
using CM.Missions;
using NUnit.Framework;

namespace CM.Tests.MissionTests
{
    public class SpecialTests
    {
        static readonly string[] New = PlayerTests.Ids.Where(id => id != "hearth.1").ToArray();

        static ISim Make(string id) => PlayerTests.Make(id);
        static IMissionHost Host(ISim s) => (IMissionHost)s;

        /// Runs and gives all events back. each = something that is done before every step.
        static List<SimEvent> Run(ISim s, float seconds, Action each = null)
        {
            var all = new List<SimEvent>();
            for (int i = (int)(seconds * Rules.StepsPerSecond); i > 0; i--) { each?.Invoke(); s.Step(); s.DrainEvents(all); }
            return all;
        }

        static UnitState[] Own(ISim s, UnitKind kind) => s.Units.Where(u => u.Team == Team.Player && u.Hp > 0 && u.Kind == kind).ToArray();
        static float Distance(V2 a, V2 b) => (a - b).Length;
        static bool Sign(List<SimEvent> events, int number) => events.Any(e => e.Type == SimEventType.MissionSign && e.A == number);
        static void NoEnemies(ISim s) { foreach (var u in s.Units.ToArray()) if (u.Team == Team.Enemy) Host(s).Remove(u.Id); }

        // ---------------------------------------------------------------- all missions

        /// Plays the whole mission: hints, goals and signs come, both later anchors are set, and from each anchor a second life can win.
        [TestCaseSource(nameof(New))]
        public void HintsGoalsAndSecondLives(string id)
        {
            ISim s = Make(id);
            var bot = new MissionPlayer();
            var hints = new HashSet<int>();
            var lives = new Dictionary<int, ISim>();
            var events = new List<SimEvent>();
            while (s.Result == MatchResult.Running && s.Time < 1800)
            {
                events.Clear();
                bot.Think(s); s.Step(); s.DrainEvents(events);
                foreach (SimEvent e in events)
                    if (e.Type == SimEventType.Hint) hints.Add(e.A); else if (e.Type == SimEventType.AnchorSet) lives[e.A] = s.Copy();
            }
            Assert.AreEqual(MatchResult.Won, s.Result);
            Assert.IsTrue(hints.Contains(0), "the first hint is missing");
            Assert.GreaterOrEqual(hints.Count, 2, "hints");
            CollectionAssert.IsSubsetOf(hints, Enumerable.Range(0, s.Mission.Hints.Length));
            TestContext.WriteLine($"{id}: hints {string.Join(" ", hints.OrderBy(h => h))} of {s.Mission.Hints.Length}, anchors {string.Join(" ", lives.Keys.OrderBy(k => k))}");
            CollectionAssert.Contains(lives.Keys, 1);
            if (s.Mission.HasHall == false || id == "gorrak.1") Assert.GreaterOrEqual(lives.Count, 2, "no moment to return to on the way");
            foreach (var life in lives)
            {
                ISim again = life.Value;
                if (life.Key == 1) continue;                    // that is the start
                var second = new MissionPlayer();
                while (again.Result == MatchResult.Running && again.Time < 2100) { second.Think(again); again.Step(); }
                Assert.AreEqual(MatchResult.Won, again.Result, "from anchor " + life.Key + ", lost at " + again.Time);
            }
        }

        // ---------------------------------------------------------------- hearth.2

        [Test]
        public void TheStormHurtsOnlyWhoIsNotNearAHut()
        {
            ISim s = Make("hearth.2");
            NoEnemies(s);
            var people = Own(s, UnitKind.Villager);
            people[0].Pos = WhitePass.Huts[0] + new V2(7, 0);
            int warm = people[0].Id, cold = people[1].Id;
            float full = people[0].MaxHp;
            var events = Run(s, WhitePass.FirstStorm - 1);
            Assert.IsTrue(Sign(events, MissionSigns.Storm), "no warning before the storm");
            Assert.AreEqual(full, Host(s).Unit(cold).Hp, "nobody is hurt before the storm");
            NoEnemies(s);
            Run(s, 21);
            Assert.AreEqual(full, Host(s).Unit(warm).Hp);
            Assert.Less(Host(s).Unit(cold).Hp, full - 5);
            Assert.AreEqual(WeatherKind.Storm, s.Weather);
        }

        [Test]
        public void TheSnowFallsOnWhoStays()
        {
            ISim s = Make("hearth.2");
            NoEnemies(s);
            var people = Own(s, UnitKind.Villager);
            int stays = people[0].Id, goes = people[1].Id;
            people[0].Pos = WhitePass.SlideAt; people[1].Pos = WhitePass.SlideAt + new V2(2, 0);
            var events = Run(s, 1.5f);
            Assert.IsTrue(Sign(events, MissionSigns.Slide));
            s.Enqueue(new Command { Type = CommandType.Move, Units = new[] { goes }, Point = WhitePass.SlideAt + new V2(24, -4) });
            Run(s, WhitePass.SlideAfter + 0.5f);
            Assert.IsTrue(Host(s).Unit(stays) == null || Host(s).Unit(stays).Hp <= 0);
            Assert.Greater(Host(s).Unit(goes).Hp, 0, "after the warning there is time to go away");
        }

        [Test]
        public void TravellersJoinAtTheirHut()
        {
            ISim s = Make("hearth.2");
            int before = Own(s, UnitKind.Archer).Length;
            foreach (var u in Own(s, UnitKind.Swordsman)) u.Pos = WhitePass.Huts[2] + new V2(5, 5);
            Assert.IsTrue(Sign(Run(s, 3), MissionSigns.Joined));
            Assert.AreEqual(before + 3, Own(s, UnitKind.Archer).Length);
        }

        // ---------------------------------------------------------------- liraen.1

        [Test]
        public void ATreeTakesRootInTheGroveAndCounts()
        {
            ISim s = Make("liraen.1");
            NoEnemies(s);
            int nodes = s.Nodes.Count(n => n.Amount > 0), wood = s.Player.Wood;
            Host(s).Spawn(UnitKind.WalkingTree, Team.Player, WalkingWood.Grove + new V2(12, 0));
            var events = Run(s, 3);
            Assert.AreEqual(1, s.Goals[0].Have);
            Assert.IsTrue(Sign(events, MissionSigns.Rooted));
            Assert.AreEqual(nodes + 1, s.Nodes.Count(n => n.Amount > 0), "a new tree stands there");
            Assert.AreEqual(wood, s.Player.Wood, "the mission pays for the seed");
            Assert.IsEmpty(Own(s, UnitKind.WalkingTree));
        }

        [Test]
        public void TheOldTreeHelpsWhoFreesIt()
        {
            ISim s = Make("liraen.1");
            foreach (var u in s.Units) if (u.Team == Team.Player && u.Kind == UnitKind.Bladedancer) u.Pos = WalkingWood.Elder + new V2(4, 0);
            Run(s, 1);
            Assert.IsEmpty(Own(s, UnitKind.ElderTree), "its guards still live");
            NoEnemies(s);
            Run(s, 2);
            Assert.AreEqual(1, Own(s, UnitKind.ElderTree).Length);
            Assert.IsTrue(s.Goals[2].Done);
        }

        // ---------------------------------------------------------------- liraen.2

        [Test]
        public void WhoWalksStraightThroughIsSeen()
        {
            ISim s = Make("liraen.2");
            var all = s.Units.Where(u => u.Team == Team.Player).Select(u => u.Id).ToArray();
            s.Enqueue(new Command { Type = CommandType.Move, Units = all, Point = SilentWood.East });
            var events = Run(s, 150);
            Assert.IsTrue(Sign(events, MissionSigns.Alarm));
            Assert.IsTrue(s.Goals[3].Failed, "nobody sees you");
            Assert.Less(s.Units.Count(u => u.Team == Team.Player && u.Hp > 0) + s.Goals[0].Have, 14, "it costs lives");
        }

        [Test]
        public void ThePatrolsKeepTheirRoundsAndFindNobodyUnderTheTrees()
        {
            ISim s = Make("liraen.2");
            var start = s.Units.Where(u => u.Team == Team.Enemy).ToDictionary(u => u.Id, u => u.Pos);
            var far = new Dictionary<int, float>();
            var events = Run(s, 300, () => { foreach (var u in s.Units) if (start.TryGetValue(u.Id, out V2 p)) far[u.Id] = Math.Max(far.TryGetValue(u.Id, out float f) ? f : 0, Distance(u.Pos, p)); });
            foreach (var e in events) if (e.Type == SimEventType.MissionSign && e.A == MissionSigns.Alarm) TestContext.WriteLine($"alarm at {e.Pos.X:0}, {e.Pos.Z:0}");
            Assert.IsFalse(Sign(events, MissionSigns.Alarm), "they were found while they stood still under the trees");
            Assert.AreEqual(start.Count, far.Values.Count(f => f > 15), "a patrol stands still");
        }

        // ---------------------------------------------------------------- dorrim.1

        [Test]
        public void TheMinersJoinWhenTheirGuardsAreBeaten()
        {
            ISim s = Make("dorrim.1");
            int miners = Own(s, UnitKind.Miner).Length;
            Own(s, UnitKind.Miner)[0].Pos = CopperDeep.Prison + new V2(-3, 0);
            NoEnemies(s);
            Run(s, 2);
            Assert.AreEqual(miners + 5, Own(s, UnitKind.Miner).Length);
            Assert.IsTrue(s.Goals[1].Done);
        }

        [Test]
        public void OnlyTheWaysBelowLeadIntoTheDeepHall()
        {
            // without passages nobody can walk there
            ValleyMap land = ValleyData.MapOf("copperdeep");
            var seen = new HashSet<int> { 28 * 128 + 28 };
            var queue = new Queue<int>(seen);
            while (queue.Count > 0)
            {
                int c = queue.Dequeue();
                foreach (int n in new[] { c - 1, c + 1, c - 128, c + 128 })
                    if (n >= 0 && n < 128 * 128 && Math.Abs(n % 128 - c % 128) <= 1 && land.Walkable(new V2(n % 128 * 2 + 1, n / 128 * 2 + 1)) && seen.Add(n)) queue.Enqueue(n);
            }
            Assert.IsFalse(seen.Contains((int)(CopperDeep.Deep.Z / 2 + 5) * 128 + (int)(CopperDeep.Deep.X / 2 + 5)));
        }

        // ---------------------------------------------------------------- dorrim.2

        [Test]
        public void ABrokenYardSendsNobody()
        {
            int Warriors(bool broken)
            {
                ISim s = Make("dorrim.2");
                if (broken) Host(s).Damage(Host(s).StartedBuilding(4), 1000000);
                NoEnemies(s);
                int most = 0;
                Run(s, 640, () => most = Math.Max(most, s.Units.Count(u => u.Team == Team.Enemy && u.Kind == UnitKind.GorrakWarrior)));
                return most;
            }
            Assert.Greater(Warriors(false), Warriors(true));
        }

        // ---------------------------------------------------------------- gorrak.1

        [Test]
        public void TheGlassBreaksWhatItReaches()
        {
            ISim s = Make("gorrak.1");
            var events = Run(s, 200);
            Assert.IsTrue(Sign(events, MissionSigns.GlassLine));
            float line = events.Last(e => e.Type == SimEventType.MissionSign && e.A == MissionSigns.GlassLine).Pos.Z;
            Assert.AreEqual(LongRoad.GlassLine(200), line, 1);
            Run(s, 60);
            Assert.AreEqual(MatchResult.Lost, s.Result, "the Hall did not move");
        }

        [Test]
        public void TheFenceHoldsTheBeastUntilItsGateIsBroken()
        {
            ISim s = Make("gorrak.1");
            IMissionHost h = Host(s);
            NoEnemies(s);
            h.Building(h.HallId).Pos = new V2(66, 124);
            void South() { if (s.Tick % 100 == 0) s.Enqueue(new Command { Type = CommandType.MoveBuilding, Target = h.HallId, Point = new V2(66, 80) }); if (s.Tick % 20 == 0) NoEnemies(s); }
            Run(s, 60, South);
            Assert.Greater(h.Building(h.HallId).Pos.Z, LongRoad.Fence, "it walked through the fence");
            h.Damage(h.StartedBuilding(3), 1000000);
            Run(s, 60, South);
            Assert.Less(h.Building(h.HallId).Pos.Z, LongRoad.Fence - 6, "the gate is broken and it does not go on");
        }

        [Test]
        public void AStoreGivesItsGoods()
        {
            ISim s = Make("gorrak.1");
            int food = s.Player.Food;
            Host(s).Damage(Host(s).StartedBuilding(0), 1000000);
            Assert.IsTrue(Sign(Run(s, 1), MissionSigns.Loot));
            Assert.Greater(s.Player.Food, food + 200);
            Assert.AreEqual(1, s.Goals[1].Have);
        }

        // ---------------------------------------------------------------- gorrak.2

        [Test]
        public void TheVillagersRunAwayAndLive()
        {
            ISim s = Make("gorrak.2");
            int Villagers() => s.Units.Count(u => u.Team == Team.Enemy && u.Kind == UnitKind.Villager && u.Hp > 0);
            Assert.AreEqual(6, Villagers());
            Run(s, 20);
            var walked = s.Units.Where(u => u.Kind == UnitKind.Villager).Select(u => u.Activity).ToArray();
            Assert.Contains(Activity.Walk, walked, "the village is asleep");
            foreach (var u in s.Units) if (u.Team == Team.Player && u.Kind == UnitKind.GorrakWarrior) u.Pos = new V2(60, 72);
            Run(s, 1);
            foreach (var u in s.Units.ToArray()) if (u.Team == Team.Player && u.Kind == UnitKind.GorrakWarrior) s.Enqueue(new Command { Type = CommandType.Stop, Units = new[] { u.Id } });
            Run(s, 60);
            Assert.Less(Villagers(), 6, "nobody left the valley");
            ISim t = Make("gorrak.2");
            Host(t).Damage(t.Units.First(u => u.Kind == UnitKind.Villager).Id, 1000);
            Run(t, 1);
            Assert.IsTrue(t.Goals[1].Failed, "the harder goal is lost when a villager dies");
        }
    }
}
