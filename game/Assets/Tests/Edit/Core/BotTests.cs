// Balance: the simple bot must be able to win the first valley with every gift, and a player who does nothing must lose.
using System;
using System.Text;
using CM.Core;
using NUnit.Framework;

namespace CM.Tests.CoreTests
{
    public class BotTests
    {
        const int Limit = 25 * 60 * Rules.StepsPerSecond;

        static int Work(ISim s, ResourceKind kind)
        {
            int n = 0;
            foreach (var u in s.Units)
            {
                if (u.TargetId == 0) continue;
                foreach (var d in s.Nodes) if (d.Id == u.TargetId && d.Kind == kind) n++;
                foreach (var b in s.Buildings) if (b.Id == u.TargetId && b.Kind == BuildingKind.Farm && kind == ResourceKind.Food) n++;
            }
            return n;
        }

        internal static string Line(ISim s)
        {
            int workers = 0, soldiers = 0, enemies = 0;
            foreach (var u in s.Units) if (u.Team == Team.Enemy) enemies++; else if (u.Kind == UnitKind.Villager) workers++; else soldiers++;
            float hall = 0;
            foreach (var b in s.Buildings) if (b.Kind == BuildingKind.Hall) hall = b.Hp;
            return $"{s.Time / 60:0} min: {workers} villagers, {soldiers} soldiers, {enemies} enemies, hall {hall:0}, level {s.Player.HeroLevel}, F{s.Player.Food} W{s.Player.Wood} G{s.Player.Gold}, working F{Work(s, ResourceKind.Food)} W{Work(s, ResourceKind.Wood)} G{Work(s, ResourceKind.Gold)}, pop {s.Player.Population}/{s.Player.PopulationCap}, age {s.Player.Age}";
        }

        internal static (ISim sim, string log) Play(GiftKind gift, int seed = 7, SimBot bot = null)
        {
            ISim s = SimFactory.Create(new MatchSetup { Gift = gift, Seed = seed });
            bot ??= new SimBot();
            var log = new StringBuilder();
            while (s.Result == MatchResult.Running && s.Tick < Limit)
            {
                bot.Think(s);
                s.Step();
                if (s.Tick % 2400 == 0) log.AppendLine(Line(s));
            }
            log.AppendLine($"{gift}: {s.Result} after {s.Time / 60:0.0} minutes");
            return (s, log.ToString());
        }

        [Test]
        public void BotWins([Values] GiftKind gift)
        {
            var (s, log) = Play(gift);
            TestContext.WriteLine(Line(s));
            Assert.AreEqual(MatchResult.Won, s.Result, log);
            Assert.That(s.Time / 60, Is.InRange(10f, 25f), log);
        }

#if !UNITY_5_3_OR_NEWER      // Unity runs Explicit tests too when a whole package is tested, and these take a minute. pwsh tools/check.ps1 -Core -Filter BalanceTable
        [Test, Explicit("a table for tuning, not a check")]
        public void SlowPlayer()
        {
            foreach (int every in new[] { 40, 80, 160 }) foreach (bool powers in new[] { true, false })
            {
                var line = new StringBuilder($"a thought every {every / 20} s, powers {powers}:");
                for (int seed = 1; seed <= 5; seed++)
                {
                    var (s, _) = Play(GiftKind.None, seed, new SimBot { Every = every, UsePowers = powers });
                    line.Append($" {(s.Result == MatchResult.Won ? "won " : s.Result == MatchResult.Lost ? "LOST" : "open")} {s.Time / 60:00.0}");
                }
                TestContext.WriteLine(line);
            }
        }

        [Test, Explicit("a table for tuning, not a check")]
        public void BalanceTable()
        {
            foreach (GiftKind gift in Enum.GetValues(typeof(GiftKind)))
            {
                var line = new StringBuilder(gift.ToString().PadRight(16));
                for (int seed = 1; seed <= 5; seed++)
                {
                    var (s, _) = Play(gift, seed);
                    line.Append($" {(s.Result == MatchResult.Won ? "won " : s.Result == MatchResult.Lost ? "LOST" : "open")} {s.Time / 60:00.0}");
                }
                TestContext.WriteLine(line);
            }
        }
#endif

        /// Return by Death from the first fall to the victory: the first life does nothing and loses, the second one starts at anchor 1.
        [Test]
        public void SecondLifeCanWin()
        {
            ISim s = SimFactory.Create(new MatchSetup()), anchor = null;
            while (s.Result == MatchResult.Running)
            {
                s.Step();
                foreach (var e in T.Drain(s)) if (e.Type == SimEventType.AnchorSet && e.A == 1) anchor = s.Copy();
            }
            Assert.AreEqual(MatchResult.Lost, s.Result);
            ISim life = anchor.Copy();
            life.KeepHero(s.Player.HeroLevel, s.Player.HeroXp, 2);
            var bot = new SimBot();
            while (life.Result == MatchResult.Running && life.Tick < anchor.Tick + Limit) { bot.Think(life); life.Step(); }
            TestContext.WriteLine($"fell at {s.Time / 60:0.0} min with level {s.Player.HeroLevel}; second life: {life.Result} at {life.Time / 60:0.0} min");
            Assert.AreEqual(MatchResult.Won, life.Result);
        }

        [Test]
        public void DoingNothingLoses()
        {
            ISim s = SimFactory.Create(new MatchSetup());
            while (s.Result == MatchResult.Running && s.Tick < Limit) s.Step();
            TestContext.WriteLine(Line(s));
            Assert.AreEqual(MatchResult.Lost, s.Result);
        }
    }
}
