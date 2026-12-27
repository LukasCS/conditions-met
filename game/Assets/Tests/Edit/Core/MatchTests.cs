// The whole match: the same commands give the same match, copies are exact, waves, anchors, the end, and the time of a step.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using CM.Core;
using NUnit.Framework;

namespace CM.Tests.CoreTests
{
    public class MatchTests
    {
        [Test]
        public void SameCommandsSameHash()
        {
            ISim a = T.Sim(GiftKind.OathOfRebirth), b = T.Sim(GiftKind.OathOfRebirth);
            SimBot x = new SimBot(), y = new SimBot();
            for (int i = 0; i < 6000; i++)
            {
                x.Think(a); a.Step(); y.Think(b); b.Step();
                if (i % 100 == 0) Assert.AreEqual(a.StateHash(), b.StateHash(), "step " + i);
            }
            Assert.AreEqual(a.StateHash(), b.StateHash());
            var other = SimFactory.Create(new MatchSetup { Seed = 8, Gift = GiftKind.OathOfRebirth });
            Assert.AreNotEqual(other.StateHash(), T.Sim(GiftKind.OathOfRebirth).StateHash());
        }

        [Test]
        public void CopyIsExact()
        {
            // In the middle of a fight, with arrows in the air, a meteor on its way, queues, paths and a held villager.
            var a = SimFactory.Create(new MatchSetup { Gift = GiftKind.OathOfRebirth, HeroLevel = 3, HeroXp = 120, WavesWaitForTutorial = false });
            var bot = new SimBot { UsePowers = false };
            for (int i = 0; i < 9000; i++) { bot.Think(a); a.Step(); }
            for (int i = 0; i < 12; i++) { T.Spawn(a, UnitKind.Slinger, new V2(104 + i, 84)); T.Spawn(a, UnitKind.Archer, new V2(104 + i, 96)); }
            a.Enqueue(new Command { Type = CommandType.CastHeal, Point = new V2(108, 96) });
            a.Enqueue(new Command { Type = CommandType.CastWind, Point = new V2(108, 92), Direction = new V2(0, -1) });
            T.Run(a, 1.5f);
            a.Enqueue(new Command { Type = CommandType.CastMeteor, Point = new V2(108, 84) });
            T.Order(a, CommandType.Lift, T.First(a, UnitKind.Villager).Id);
            T.Run(a, 0.3f);
            a.Enqueue(new Command { Type = CommandType.Train, Unit = UnitKind.Villager });

            ISim b = a.Copy();
            Same(a, b, "sim", new HashSet<object>(Ref.One));
            ulong before = b.StateHash();
            Assert.AreEqual(a.StateHash(), before);
            for (int i = 0; i < 200; i++) a.Step();
            Assert.AreEqual(before, b.StateHash(), "running the original changed the copy");
            for (int i = 0; i < 200; i++) b.Step();
            Assert.AreEqual(a.StateHash(), b.StateHash());

            // the same commands for 2,000 steps
            SimBot x = new SimBot(), y = new SimBot();
            for (int i = 0; i < 2000; i++)
            {
                x.Think(a); a.Step(); y.Think(b); b.Step();
                if (i % 50 == 0) Assert.AreEqual(a.StateHash(), b.StateHash(), "step " + i);
            }
            Assert.AreEqual(a.StateHash(), b.StateHash());
        }

        sealed class Ref : IEqualityComparer<object>
        {
            public static readonly Ref One = new Ref();
            bool IEqualityComparer<object>.Equals(object a, object b) => ReferenceEquals(a, b);
            int IEqualityComparer<object>.GetHashCode(object o) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o);
        }

        internal static void SameState(ISim a, ISim b) => Same(a, b, "sim", new HashSet<object>(Ref.One));

        // Compares every field, also hidden ones, and finds objects that both share. So a field that is added later and
        // forgotten in Copy makes this test fail. The land and working memory are left out on purpose.
        static void Same(object a, object b, string path, HashSet<object> done)
        {
            if (a == null || b == null) { Assert.AreEqual(a, b, path); return; }
            var type = a.GetType();
            Assert.AreEqual(type, b.GetType(), path);
            if (type.IsPrimitive || type.IsEnum || type == typeof(string)) { Assert.AreEqual(a, b, path); return; }
            if (a is ValleyMap || a is ValleyData || a is MissionData) return;
            if (!type.IsValueType)
            {
                if (!done.Add(a)) return;
                if (!(a is Array empty && empty.Length == 0)) Assert.AreNotSame(a, b, path + " is shared by both");
            }
            if (a is ushort[] ua) { Assert.IsTrue(ua.AsSpan().SequenceEqual((ushort[])b), path); return; }
            if (a is IList la)
            {
                var lb = (IList)b;
                Assert.AreEqual(la.Count, lb.Count, path);
                for (int i = 0; i < la.Count; i++) Same(la[i], lb[i], path + "[" + i + "]", done);
                return;
            }
            if (a is Queue<Command> qa)
            {
                var x = qa.ToArray(); var y = ((Queue<Command>)b).ToArray();
                Assert.AreEqual(x.Length, y.Length, path);
                for (int i = 0; i < x.Length; i++) Same(x[i], y[i], path + "[" + i + "]", done);
                return;
            }
            foreach (var f in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (f.Name == "gridHead" || f.Name == "gridNext" || f.Name == "attackers" || f.Name == "bucket" || f.Name == "next" || f.Name == "before") continue;
                Same(f.GetValue(a), f.GetValue(b), path + "." + f.Name, done);
            }
        }

        // ---------------------------------------------------------------- valley

        [Test]
        public void ValleyConnected()
        {
            var land = ValleyData.MapOf("hearthmere");
            bool Reach(params int[] open)
            {
                var seen = new bool[128 * 128];
                var queue = new Queue<int>();
                bool Free(int x, int z)
                {
                    var p = new V2(x * 2 + 1, z * 2 + 1);
                    if (!land.Walkable(p)) return false;
                    if (land.DistanceToRiver(p.X, p.Z) > land.Data.RiverHalfWidth) return true;
                    foreach (int c in open) if (land.Data.Crossings[c].DistanceTo(p.X, p.Z) <= land.Data.Crossings[c].R) return true;
                    return false;
                }
                queue.Enqueue(90 * 128 + 90); seen[90 * 128 + 90] = true;
                while (queue.Count > 0)
                {
                    int c = queue.Dequeue(), x = c % 128, z = c / 128;
                    if (x == 30 && z == 30) return true;
                    for (int k = 0; k < 4; k++)
                    {
                        int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), nz = z + (k == 2 ? 1 : k == 3 ? -1 : 0);
                        if (nx < 0 || nz < 0 || nx > 127 || nz > 127 || seen[nz * 128 + nx] || !Free(nx, nz)) continue;
                        seen[nz * 128 + nx] = true;
                        queue.Enqueue(nz * 128 + nx);
                    }
                }
                return false;
            }
            Assert.IsTrue(Reach(0), "bridge"); Assert.IsTrue(Reach(1), "west ford"); Assert.IsTrue(Reach(2), "east ford");
            Assert.IsFalse(Reach(), "there is a fourth way");
        }

        [Test]
        public void LandGoesToTheHorizon()
        {
            var land = ValleyData.MapOf("hearthmere");
            float highest = 0, lowestPeak = 999, inside = 0;
            for (int d = 0; d < 360; d++)
            {
                float peak = 0;
                for (float r = 700; r <= 2500; r += 20)
                    peak = Math.Max(peak, land.HeightAt(128 + r * (float)Math.Cos(d * Math.PI / 180), 128 + r * (float)Math.Sin(d * Math.PI / 180)));
                highest = Math.Max(highest, peak); lowestPeak = Math.Min(lowestPeak, peak);
            }
            for (int x = 0; x <= 256; x += 2) for (int z = 0; z <= 256; z += 2) inside = Math.Max(inside, land.HeightAt(x, z));
            TestContext.WriteLine($"mountains {lowestPeak:0} to {highest:0} m, highest place in the playable area {inside:0.0} m");
            Assert.GreaterOrEqual(lowestPeak, 180); Assert.LessOrEqual(highest, 420); Assert.LessOrEqual(inside, 8.6f);
            Assert.Greater(land.HeightAt(30, 118), 7); Assert.Less(Math.Abs(land.HeightAt(60, 60)), 0.8f);

            // The land has no steps: a border or a wall would be one.
            for (float x = -300; x < 560; x += 3.7f)
                for (float z = -300; z < 560; z += 3.7f)
                    if (Math.Abs(land.GroundBelow(x + 1, z) - land.GroundBelow(x, z)) > 1.3f) Assert.Fail($"a step at {x:0}, {z:0}: {land.GroundBelow(x, z):0.0} to {land.GroundBelow(x + 1, z):0.0}");
            // Water is lower than its surface, and the fords are shallow.
            for (int x = 1; x < 256; x += 2) for (int z = 1; z < 256; z += 2)
                if (land.IsWater(new V2(x, z)) && land.Data.Crossings[0].DistanceTo(x, z) > 9) Assert.Less(land.HeightAt(x, z), ValleyMap.WaterLevel);
            Assert.That(land.HeightAt(60, 165), Is.InRange(-0.8f, -0.5f));
            Assert.AreEqual(ValleyMap.BridgeDeck, land.HeightAt(110, 130), 0.01f);
        }

        // ---------------------------------------------------------------- waves and anchors

        [Test]
        public void WavesComeAtTheirTime()
        {
            var s = SimFactory.Create(new MatchSetup { WavesWaitForTutorial = false, Gift = GiftKind.DivineBulwark });
            foreach (var u in s.Units) if (u.Team == Team.Player) u.Hp = u.MaxHp = 100000;
            T.Building(s, BuildingKind.Hall).Hp = 1e9f; T.Building(s, BuildingKind.Hall).MaxHp = 1e9f;
            float[] times = { 240, 420, 600, 780, 960, 1110, 1260 };
            var horns = new List<SimEvent>(); var hornTimes = new List<float>(); var spawns = new List<float>();
            while (s.Time < 1280)
            {
                s.Step();
                foreach (var e in T.Drain(s))
                {
                    if (e.Type == SimEventType.WaveStarted) { horns.Add(e); hornTimes.Add(s.Time); }
                    if (e.Type == SimEventType.UnitSpawned && (spawns.Count == 0 || s.Time - spawns[spawns.Count - 1] > 1)) spawns.Add(s.Time);
                }
            }
            Assert.AreEqual(7, horns.Count); Assert.AreEqual(7, spawns.Count);
            for (int i = 0; i < 7; i++)
            {
                Assert.AreEqual(times[i] - 20, hornTimes[i], 0.11f); Assert.AreEqual(times[i], spawns[i], 0.11f);
                Assert.AreEqual((i + 1, 20f), (horns[i].A, horns[i].Value));
            }
            Assert.AreEqual(((int)WaveWay.Bridge, (int)WaveWay.WestFord, (int)WaveWay.Bridge, (int)WaveWay.EastFord), (horns[0].B, horns[1].B, horns[2].B, horns[3].B));
            Assert.AreNotEqual(horns[5].B, horns[6].B, "later waves change their way");
        }

        [Test]
        public void EveryWayLeadsToTheHall()
        {
            var land = ValleyData.MapOf("hearthmere");
            for (int number = 1; number <= 4; number++)
            {
                if (number == 3) continue;
                var s = T.Sim();
                for (int k = 0; k < number; k++) { SimDev.NextWaveNow(s); s.Step(); }
                var crossing = land.Data.Crossings[number == 1 ? 0 : number == 2 ? 1 : 2];
                bool crossed = false;
                bool there = T.RunUntil(s, 200, () =>
                {
                    bool hall = false;
                    foreach (var u in s.Units)
                    {
                        if (u.Team != Team.Enemy) continue;
                        if (crossing.DistanceTo(u.Pos.X, u.Pos.Z) < crossing.R + 1) crossed = true;
                        if ((u.Pos - new V2(60, 60)).Length < 20) hall = true;
                    }
                    return hall && crossed;
                });
                Assert.IsTrue(there, "wave " + number);
            }
        }

        [Test]
        public void TutorialGate()
        {
            var s = T.Sim();
            T.Run(s, 149);
            foreach (var e in T.Drain(s)) Assert.AreNotEqual(SimEventType.AnchorSet, e.Type);
            T.Run(s, 1.2f);
            Assert.AreEqual(1, T.Find(s, SimEventType.AnchorSet).A);
            var early = T.Sim();
            early.Enqueue(new Command { Type = CommandType.TutorialDone });
            early.Step();
            Assert.AreEqual(1, T.Find(early, SimEventType.AnchorSet).A);
            T.Run(early, 219);
            foreach (var e in T.Drain(early)) Assert.AreNotEqual(SimEventType.WaveStarted, e.Type);
            T.Run(early, 1.2f);
            Assert.AreEqual(1, T.Find(early, SimEventType.WaveStarted).A);
        }

        /// Plays with the bot and copies the match at each anchor, as the battle stage does.
        static (ISim sim, List<ISim> anchors) PlayTo(float minutes, GiftKind gift = GiftKind.OathOfRebirth)
        {
            var s = T.Sim(gift);
            var bot = new SimBot();
            var anchors = new List<ISim>();
            while (s.Time < minutes * 60 && s.Result == MatchResult.Running)
            {
                bot.Think(s); s.Step();
                foreach (var e in T.Drain(s)) if (e.Type == SimEventType.AnchorSet) { Assert.AreEqual(anchors.Count == 0 ? 1 : e.A, e.A); anchors.Add(s.Copy()); TestContext.WriteLine($"anchor {e.A} at {s.Time:0} s"); }
            }
            return (s, anchors);
        }

        [Test]
        public void AnchorsAreSet()
        {
            var numbers = new List<int>();
            var s = T.Sim();
            SimDev.AddResources(s, 1000);
            SimDev.Build(s, BuildingKind.Barracks, Team.Player, new V2(105, 75)); SimDev.Build(s, BuildingKind.Storehouse, Team.Player, new V2(81, 41));
            void Look() { foreach (var e in T.Drain(s)) if (e.Type == SimEventType.AnchorSet) numbers.Add(e.A); }
            s.Enqueue(new Command { Type = CommandType.TutorialDone }); s.Step(); Look();
            Assert.AreEqual(new[] { 1 }, numbers.ToArray());
            s.Enqueue(new Command { Type = CommandType.AdvanceAge }); T.Run(s, 59); Look();
            Assert.AreEqual(1, numbers.Count);
            T.Run(s, 2); Look();
            Assert.AreEqual(new[] { 1, 2 }, numbers.ToArray());
            for (int i = 0; i < 4; i++) { SimDev.NextWaveNow(s); s.Step(); }
            Look();
            Assert.AreEqual(2, numbers.Count, "wave 4 is still alive");
            foreach (var u in s.Units) if (u.Team == Team.Enemy && (u.Pos - new V2(200, 200)).Length > 14) u.Hp = 0;
            T.Run(s, 2); Look();
            Assert.AreEqual(new[] { 1, 2, 3 }, numbers.ToArray());
            T.Run(s, 30); Look();
            Assert.AreEqual(3, numbers.Count, "an anchor came twice");
        }

        [Test]
        public void ReturnKeepsHeroOnly()
        {
            var (s, anchors) = PlayTo(14);
            Assert.GreaterOrEqual(anchors.Count, 1);
            Assert.GreaterOrEqual(s.Player.HeroLevel, 2);
            SimDev.Lose(s);
            s.Step();
            Assert.AreEqual(MatchResult.Lost, s.Result);
            int tick = s.Tick;
            s.Step();
            Assert.AreEqual(tick, s.Tick, "after the end the world stands still");

            ISim anchor = anchors[0], life = anchor.Copy();
            life.KeepHero(s.Player.HeroLevel, s.Player.HeroXp, 2);
            Assert.AreEqual((s.Player.HeroLevel, s.Player.HeroXp, GiftKind.OathOfRebirth, 2), (life.Player.HeroLevel, life.Player.HeroXp, life.Setup.Gift, life.Setup.Life));
            Assert.IsTrue(life.Player.PowerUnlocked[1]);
            Assert.AreEqual((anchor.Tick, anchor.Player.Food, anchor.Player.Wood, anchor.Player.Gold, anchor.Player.Age, anchor.Units.Count, anchor.Buildings.Count),
                (life.Tick, life.Player.Food, life.Player.Wood, life.Player.Gold, life.Player.Age, life.Units.Count, life.Buildings.Count));
            for (int i = 0; i < anchor.Units.Count; i++) Assert.AreEqual((anchor.Units[i].Id, anchor.Units[i].Hp, anchor.Units[i].Pos), (life.Units[i].Id, life.Units[i].Hp, life.Units[i].Pos));
            Assert.AreEqual((1, 1), (anchor.Player.HeroLevel, anchor.Setup.Life), "the anchor itself was changed");
            Assert.AreEqual(MatchResult.Running, life.Result);
        }

        [Test]
        public void SameFutureAfterReturn()
        {
            var (_, anchors) = PlayTo(3);
            List<(int, int, float, int)> Future(ISim s, bool play)
            {
                var list = new List<(int, int, float, int)>();
                var bot = new SimBot();
                var hall = T.Building(s, BuildingKind.Hall);
                hall.MaxHp = hall.Hp = 1e9f;
                var totem = T.Building(s, BuildingKind.WarTotem);
                totem.MaxHp = totem.Hp = 1e9f;
                while (s.Time < 1300)
                {
                    if (play) bot.Think(s);
                    s.Step();
                    int raiders = 0;
                    foreach (var e in T.Drain(s))
                    {
                        if (e.Type == SimEventType.WaveStarted) list.Add((e.A, e.B, s.Time, 0));
                        if (e.Type == SimEventType.UnitSpawned && e.B >= (int)UnitKind.Skrit) raiders = raiders * 31 + e.B;
                    }
                    if (raiders != 0) list.Add((0, 0, s.Time, raiders));
                }
                return list;
            }
            ISim a = anchors[0].Copy(), b = anchors[0].Copy();
            b.KeepHero(3, 130, 2);
            var first = Future(a, false);
            Assert.GreaterOrEqual(first.Count, 12);
            Assert.AreEqual(first, Future(b, true), "another way of playing changed the waves");
        }

        [Test]
        public void WinWhenTheTotemFalls()
        {
            var s = T.Sim();
            SimDev.NextWaveNow(s);
            T.Run(s, 2);
            SimDev.Win(s);
            s.Step();
            Assert.AreEqual(MatchResult.Won, s.Result);
            Assert.AreEqual(SimEventType.Won, T.Find(s, SimEventType.Won).Type);
            T.Run(s, 60);
            foreach (var u in s.Units) Assert.AreEqual(Team.Player, u.Team, "raiders are still there");
            Assert.AreEqual(MatchResult.Won, s.Result);
        }

        // ---------------------------------------------------------------- walking and time

        [Test]
        public void NobodyGetsStuck()
        {
            // 40 men walk from the camp side around the river to the village and arrive, also through a row of houses.
            var s = T.Sim();
            for (int i = 0; i < 5; i++) SimDev.Build(s, BuildingKind.House, Team.Player, new V2(83 + i * 6, 101));
            var ids = new List<int>();
            for (int i = 0; i < 40; i++) ids.Add(T.Spawn(s, UnitKind.Swordsman, new V2(130 + i % 8 * 2, 190 + i / 8 * 2)));
            var goal = new V2(92, 90);
            s.Enqueue(new Command { Type = CommandType.Move, Units = ids.ToArray(), Point = goal });
            T.Run(s, 75);
            int there = 0;
            foreach (int id in ids) { var u = T.Unit(s, id); Assert.IsTrue(s.Map.Walkable(u.Pos)); if ((u.Pos - goal).Length < 14) there++; }
            Assert.AreEqual(40, there);
            // and they do not stand inside each other
            int close = 0;
            foreach (int a in ids) foreach (int b in ids) if (a < b && (T.Unit(s, a).Pos - T.Unit(s, b).Pos).Length < 0.8f) close++;
            Assert.LessOrEqual(close, 2);
        }

        static ISim Crowd()
        {
            var s = SimFactory.Create(new MatchSetup { WavesWaitForTutorial = false });
            SimDev.AddResources(s, 3000);
            var own = new List<int>();
            for (int i = 0; i < 20; i++)
            {
                int v = T.Spawn(s, UnitKind.Villager, new V2(50 + i, 74));
                T.Order(s, CommandType.WorkAt, v, T.Node(s, (ResourceKind)(1 + i % 3), new V2(60, 60 + i)).Id);
            }
            for (int i = 0; i < 65; i++) own.Add(T.Spawn(s, (UnitKind)(1 + i % 4), new V2(80 + i % 13 * 2, 96 + i / 13 * 2)));
            for (int i = 0; i < 60; i++) T.Spawn(s, UnitKind.Skrit + i % 5, new V2(150 + i % 12 * 2, 140 + i / 12 * 2));
            s.Enqueue(new Command { Type = CommandType.AttackMove, Units = own.ToArray(), Point = new V2(160, 144) });
            return s;
        }

        [Test]
        public void StepTime()
        {
            // The computer may be busy with other things. So the same match runs four times, and the best time of each step counts.
            const int steps = 1200;
            var best = new double[steps];
            for (int run = 0; run < 4; run++)
            {
                var s = Crowd();
                Assert.GreaterOrEqual(s.Units.Count, 160);
                for (int i = 0; i < steps; i++)
                {
                    if (i % 200 == 100) s.Enqueue(new Command { Type = CommandType.Build, Building = BuildingKind.House, Point = new V2(80 + i / 100 * 8, 50) });      // all ways are made new
                    long t = Stopwatch.GetTimestamp();
                    s.Step();
                    double ms = (Stopwatch.GetTimestamp() - t) * 1000.0 / Stopwatch.Frequency;
                    best[i] = run == 0 ? ms : Math.Min(best[i], ms);
                }
            }
            double sum = 0, worst = 0;
            foreach (double b in best) { sum += b; worst = Math.Max(worst, b); }
            bool unity = Type.GetType("Mono.Runtime") != null;
            TestContext.WriteLine($"160 units: average {sum / steps:0.000} ms, worst {worst:0.000} ms{(unity ? " in the Unity editor" : "")}");
            Assert.Less(sum / steps, unity ? 3 : 1); Assert.Less(worst, unity ? 12 : 4);
        }

        [Test]
        public void StepsMakeNoMemory()
        {
            T.Run(Crowd(), 40);      // everything that .NET makes only once
            var s = Crowd();
            T.Run(s, 5);
            T.Drain(s);
            long before = GC.GetAllocatedBytesForCurrentThread();
            T.Run(s, 30);
            long made = GC.GetAllocatedBytesForCurrentThread() - before;      // Assert makes memory itself, so this comes first
            Assert.AreEqual(0, made, "bytes in 600 steps");
        }

        [Test]
        public void LongMatchStaysSound()
        {
            // 40 minutes without an end: more waves than any player will see. Nothing may break.
            var s = SimFactory.Create(new MatchSetup { WavesWaitForTutorial = false, Gift = GiftKind.LegionsCall });
            var bot = new SimBot { AttackWith = 999 };
            T.Building(s, BuildingKind.Hall).Hp = T.Building(s, BuildingKind.Hall).MaxHp = 1e9f;
            while (s.Time < 2400)
            {
                bot.Think(s); s.Step();
                if (s.Tick % 200 != 0) continue;
                var ids = new HashSet<int>();
                foreach (var u in s.Units)
                {
                    Assert.IsTrue(ids.Add(u.Id));
                    Assert.IsTrue(u.Pos.X >= 0 && u.Pos.X <= 256 && u.Pos.Z >= 0 && u.Pos.Z <= 256 && !float.IsNaN(u.Hp) && u.Hp <= u.MaxHp + 0.01f, $"{u.Kind} at {u.Pos.X}, {u.Pos.Z}, {u.Hp} hp");
                }
                foreach (var b in s.Buildings) Assert.IsTrue(ids.Add(b.Id));
                Assert.IsTrue(s.Player.Food >= 0 && s.Player.Wood >= 0 && s.Player.Gold >= 0);
                Assert.LessOrEqual(s.Player.Population, 60);
            }
        }
    }
}
