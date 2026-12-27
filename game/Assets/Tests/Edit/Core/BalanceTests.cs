// No people is much stronger than another. The automatic player leads each people in the first valley, armies of the same price fight each
// other, and every people can be the enemy. The tables (Explicit, only with tools/check.ps1 -Core -Filter Table) are for tuning.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using CM.Core;
using NUnit.Framework;

namespace CM.Tests.CoreTests
{
    public class BalanceTests
    {
        const int Limit = 25 * 60 * Rules.StepsPerSecond;

        internal static string Line(ISim s)
        {
            Race race = s.Setup.Race;
            string units = string.Join(" ", s.Units.Where(u => u.Team == Team.Player && u.Hp > 0).GroupBy(u => u.Kind).OrderBy(g => g.Key).Select(g => g.Count() + " " + g.Key));
            string houses = string.Join(" ", s.Buildings.Where(b => b.Team == Team.Player).GroupBy(b => b.Kind).OrderBy(g => g.Key).Select(g => g.Count() + " " + g.Key));
            var hall = s.Buildings.FirstOrDefault(b => b.Team == Team.Player && Rules.Of(b.Kind).Role == BuildingRole.Hall);
            return $"  {s.Time / 60:0} min: age {s.Player.Age}, F{s.Player.Food} W{s.Player.Wood} G{s.Player.Gold} S{s.Player.Stone}, pop {s.Player.Population}/{s.Player.PopulationCap}, level {s.Player.HeroLevel}, hall {hall?.Hp:0}, {s.Units.Count(u => u.Team == Team.Enemy)} enemies | {units} | {houses}";
        }

        internal static (ISim sim, string log) Play(MatchSetup setup, SimBot bot, int limit = Limit, int lines = 2400)
        {
            ISim s = SimFactory.Create(setup);
            var log = new StringBuilder();
            while (s.Result == MatchResult.Running && s.Tick < limit)
            {
                bot.Think(s);
                s.Step();
                if (s.Tick % 200 == 0) T.Drain(s);
                if (s.Tick % lines == 0) log.AppendLine(Line(s));
            }
            log.AppendLine($"  {setup.Race} {setup.Gift}: {s.Result} after {s.Time / 60:0.0} minutes");
            return (s, log.ToString());
        }

        // ---------------------------------------------------------------- each people in the first valley

        [Test]
        public void EveryPeopleWinsWithEveryGift([Values(Race.Liraen, Race.Dorrim, Race.Gorrak)] Race race, [Values] GiftKind gift)
        {
            var (s, log) = Play(new MatchSetup { Race = race, Gift = gift }, SimBot.For(race));
            TestContext.WriteLine($"{s.Result} after {s.Time / 60:0.0} minutes");
            Assert.AreEqual(MatchResult.Won, s.Result, log);
            Assert.That(s.Time / 60, Is.InRange(10f, 25f), log);
        }

        [Test]
        public void EveryPeopleNeedsAboutTheSameTime()
        {
            var time = new Dictionary<Race, float>();
            foreach (Race race in Peoples.All)
            {
                float sum = 0;
                for (int seed = 11; seed <= 13; seed++) sum += Play(new MatchSetup { Race = race, Seed = seed }, SimBot.For(race)).sim.Time / 60;
                time[race] = sum / 3;
            }
            float all = time.Values.Average();
            TestContext.WriteLine(string.Join(", ", time.Select(t => $"{t.Key} {t.Value:0.0}")) + $" minutes, average {all:0.0}");
            foreach (var t in time) Assert.That(t.Value / all, Is.InRange(0.82f, 1.18f), t.Key.ToString());
        }

        // ---------------------------------------------------------------- armies of the same price

        /// How dear something is. Gold and stone lie farther away than food and wood.
        internal static float Price(UnitKind k) { UnitRule r = Rules.Of(k); return r.Food + r.Wood + 1.2f * r.Gold + 1.3f * r.Stone; }

        /// A mixed army for this price: foot, spears (Gorrak: skrit), ranged, mounted.
        internal static List<UnitKind> Army(Race race, float price, int age)
        {
            var kinds = new List<UnitKind> { Peoples.Unit(race, UnitRole.Foot) };
            if (age >= 2)
            {
                kinds.Add(race == Race.Gorrak ? UnitKind.Skrit : Peoples.Unit(race, UnitRole.Spear));
                kinds.Add(Peoples.Unit(race, UnitRole.Ranged)); kinds.Add(Peoples.Unit(race, UnitRole.Mounted));
            }
            var list = new List<UnitKind>();
            var paid = new float[kinds.Count];
            while (true)
            {
                int next = Array.IndexOf(paid, paid.Min());
                price -= Price(kinds[next]); paid[next] += Price(kinds[next]);
                if (price < 0) return list;
                list.Add(kinds[next]);
            }
        }

        /// What is left of each side, as a part of its price. Nobody uses a special action or a power.
        internal static (float a, float b) Fight(Race ra, List<UnitKind> a, List<UnitKind> b)
        {
            ISim s = SimFactory.Create(new MatchSetup { Race = ra });
            var ids = new[] { new List<int>(), new List<int>() };
            foreach (var side in new[] { 0, 1 })
            {
                var army = (side == 0 ? a : b).OrderBy(k => Rules.Of(k).Range).ToList();
                for (int i = 0; i < army.Count; i++)
                    ids[side].Add(SimDev.Spawn(s, army[i], side == 0 ? Team.Player : Team.Enemy, new V2(114 + i % 8 * 2, side == 0 ? 76 - i / 8 * 2 : 44 + i / 8 * 2)));
            }
            s.Enqueue(new Command { Type = CommandType.AttackMove, Units = ids[0].ToArray(), Point = new V2(121, 44) });
            foreach (int id in ids[1]) ((IMissionHost)s).Order(id, MissionOrder.March, new V2(121, 76));
            float Left(int side) => ids[side].Select(id => T.Unit(s, id)).Where(u => u != null && u.Hp > 0).Sum(u => Price(u.Kind) * u.Hp / u.MaxHp);
            T.RunUntil(s, 150, () => Left(0) == 0 || Left(1) == 0);
            return (Left(0) / a.Sum(Price), Left(1) / b.Sum(Price));
        }

        /// Above 0 = the first people is stronger, 1 = it loses nothing. Both sides of the field are played.
        internal static float Better(Race a, Race b, float price, int age)
        {
            var (x, y) = Fight(a, Army(a, price, age), Army(b, price, age));
            var (v, w) = Fight(b, Army(b, price, age), Army(a, price, age));
            return (x - y + w - v) / 2;
        }

        [Test]
        public void ArmiesOfTheSamePriceAreAboutEqual([Values(1, 2)] int age)
        {
            foreach (Race a in Peoples.All)
            {
                float sum = 0;
                foreach (float price in new[] { 600f, 800f, 1000f, 1200f, 1400f }) foreach (Race b in Peoples.All) if (a != b) sum += Better(a, b, price, age);
                TestContext.WriteLine($"{a}: {sum / 15:+0.00;-0.00}");
                Assert.That(sum / 15, Is.InRange(-0.3f, 0.3f), a + " in age " + age);
            }
        }

#if !UNITY_5_3_OR_NEWER
        [Test, Explicit("a table for tuning, not a check")]
        public void FightTable()
        {
            foreach (int age in new[] { 1, 2 }) foreach (float price in new[] { 600f, 1400f })
            {
                TestContext.WriteLine($"age {age}, {price:0} for each side. Above 0: the people of the line is stronger");
                foreach (Race a in Peoples.All) TestContext.WriteLine("  " + a.ToString().PadRight(12) + string.Join("  ", Peoples.All.Select(b => (a == b ? 0 : Better(a, b, price, age)).ToString("+0.00;-0.00; 0.00"))));
            }
        }

        [Test, Explicit("a table for tuning, not a check")]
        public void PeopleTable()
        {
            foreach (int every in new[] { 10, 60 }) foreach (Race race in Peoples.All)
            {
                var line = new StringBuilder($"a thought every {every / 20f:0.0} s, {race.ToString().PadRight(11)}");
                float sum = 0;
                for (int seed = 1; seed <= 6; seed++)
                {
                    SimBot bot = SimBot.For(race); bot.Every = every;
                    var (s, _) = Play(new MatchSetup { Race = race, Seed = seed }, bot);
                    line.Append($" {(s.Result == MatchResult.Won ? "won " : s.Result == MatchResult.Lost ? "LOST" : "open")} {s.Time / 60:00.0}"); sum += s.Time / 60;
                }
                TestContext.WriteLine(line + $"   average {sum / 6:0.0}");
            }
        }

        [Test, Explicit("a table for tuning, not a check")]
        public void OneMatchTable([Values] Race race) { var (_, log) = Play(new MatchSetup { Race = race }, SimBot.For(race)); TestContext.WriteLine(log); }
#endif
    }
}
