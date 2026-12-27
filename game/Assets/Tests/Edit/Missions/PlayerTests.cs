// Can each mission be won, and does it matter what one does: an automatic player finishes it, and doing nothing loses. OWNER: package 22.
using System;
using System.Linq;
using System.Text;
using CM.Core;
using CM.Missions;
using NUnit.Framework;

namespace CM.Tests.MissionTests
{
    public class PlayerTests
    {
        internal static readonly string[] Ids = { "hearth.1", "hearth.2", "liraen.1", "liraen.2", "dorrim.1", "dorrim.2", "gorrak.1", "gorrak.2" };
        const float Limit = 30 * 60;

        internal static ISim Make(string id, GiftKind gift = GiftKind.None, int seed = 7) =>
            SimFactory.Create(new MatchSetup { MissionId = id, Race = MissionBook.Of(id).Race, Gift = gift, Seed = seed, WavesWaitForTutorial = id == "hearth.1" });

        internal static string Line(ISim s, MissionPlayer bot)
        {
            int workers = s.Units.Count(u => u.Team == Team.Player && Rules.Of(u.Kind).Class == UnitClass.Worker), all = s.Units.Count(u => u.Team == Team.Player);
            BuildingState hall = s.Buildings.FirstOrDefault(b => b.Team == Team.Player && Rules.Of(b.Kind).Role == BuildingRole.Hall);
            return $"{s.Time / 60:0.0} min: {workers} workers, {all - workers} others, {s.Units.Count(u => u.Team == Team.Enemy)} enemies, hall {hall?.Hp:0}, level {s.Player.HeroLevel}, F{s.Player.Food} W{s.Player.Wood} G{s.Player.Gold}, "
                + $"work {string.Join("/", s.Units.Where(u => u.Team == Team.Player && Rules.Of(u.Kind).Class == UnitClass.Worker).GroupBy(u => u.Activity).Select(g => g.Key + ":" + g.Count()))}, "
                + $"pop {s.Player.Population}/{s.Player.PopulationCap}, goals {string.Join(" ", s.Goals.Select(g => g.Have + (g.Done ? "+" : g.Failed ? "x" : "")))}, {bot?.Doing}";
        }

        internal static (ISim sim, string log) Play(string id, GiftKind gift = GiftKind.None, int seed = 7, MissionPlayer bot = null, float every = 60)
        {
            ISim s = Make(id, gift, seed);
            bot ??= new MissionPlayer();
            var log = new StringBuilder();
            while (s.Result == MatchResult.Running && s.Time < Limit)
            {
                bot.Think(s); s.Step();
                if (s.Tick % (int)(every * Rules.StepsPerSecond) == 0) log.AppendLine(Line(s, bot));
            }
            log.AppendLine($"{id} {gift} seed {seed}: {s.Result} after {s.Time / 60:0.0} minutes");
            return (s, log.ToString());
        }

        [TestCaseSource(nameof(Ids))]
        public void AnAutomaticPlayerWins(string id)
        {
            var (s, log) = Play(id);
            TestContext.WriteLine(Line(s, null));
            Assert.AreEqual(MatchResult.Won, s.Result, log);
            for (int i = 0; i < s.Goals.Count; i++) if (!s.Mission.Goals[i].Optional) Assert.IsTrue(s.Goals[i].Done, "goal " + i + " is open after the victory");
        }

        [TestCaseSource(nameof(Ids))]
        public void DoingNothingLoses(string id)
        {
            ISim s = Make(id);
            while (s.Result == MatchResult.Running && s.Time < Limit) s.Step();
            TestContext.WriteLine($"{id}: {s.Result} after {s.Time / 60:0.0} minutes");
            Assert.AreEqual(MatchResult.Lost, s.Result);
        }

        static string Short(ISim s) => $"{(s.Result == MatchResult.Won ? "won " : s.Result == MatchResult.Lost ? "LOST" : "open")} {s.Time / 60:00.0}";

        /// In the real game the war runs for some moments before anybody gives an order. pwsh tools/check.ps1 -Missions -Filter LateStart
        [TestCaseSource(nameof(Ids)), Explicit("a table for tuning, not a check")]
        public void LateStart(string id)
        {
            var text = new StringBuilder(id);
            foreach (GiftKind gift in new[] { GiftKind.None, GiftKind.LegionsCall })
            {
                text.Append($"\n  {gift,-12}");
                foreach (int steps in new[] { 0, 7, 20, 33, 47, 60, 85, 110, 150, 200, 300 })
                {
                    ISim s = Make(id, gift);
                    for (int i = 0; i < steps; i++) s.Step();
                    var bot = new MissionPlayer();
                    while (s.Result == MatchResult.Running && s.Time < Limit) { bot.Think(s); s.Step(); }
                    text.Append($" {steps}: {Short(s)}");
                }
            }
            string folder = Environment.GetEnvironmentVariable("CM_PLANS");
            if (!string.IsNullOrEmpty(folder)) System.IO.File.WriteAllText(System.IO.Path.Combine(folder, id + ".late"), text.ToString());
            TestContext.WriteLine(text);
        }

        [TestCaseSource(nameof(Ids)), Explicit("shows a whole match, for tuning")]
        public void Watch(string id)
        {
            string Set(string name, string normal) => Environment.GetEnvironmentVariable(name) ?? normal;
            var bot = new MissionPlayer { Every = int.Parse(Set("CM_EVERY", "20")), UsePowers = Set("CM_POWERS", "1") == "1" };
            string log = Play(id, (GiftKind)int.Parse(Set("CM_GIFT", "0")), int.Parse(Set("CM_SEED", "7")), bot, float.Parse(Set("CM_LINES", "20"))).log, folder = Environment.GetEnvironmentVariable("CM_PLANS");      // a folder for files, otherwise the console
            if (string.IsNullOrEmpty(folder)) TestContext.WriteLine(log); else System.IO.File.WriteAllText(System.IO.Path.Combine(folder, id + ".txt"), log);
        }

#if !UNITY_5_3_OR_NEWER      // these take half a minute, so only the quick check runs them: pwsh tools/check.ps1 -Missions
        [TestCaseSource(nameof(Ids))]
        public void EveryGiftCanWin(string id)
        {
            foreach (GiftKind gift in Enum.GetValues(typeof(GiftKind)))
            {
                var (s, log) = Play(id, gift, 3);
                Assert.AreEqual(MatchResult.Won, s.Result, log);
            }
        }

        /// Somebody who decides something only every three seconds.
        [TestCaseSource(nameof(Ids))]
        public void ASlowPlayerCanWin(string id)
        {
            var (s, log) = Play(id, bot: new MissionPlayer { Every = 60 });
            Assert.AreEqual(MatchResult.Won, s.Result, log);
        }

        // pwsh tools/check.ps1 -Missions -Filter BalanceTable
        [TestCaseSource(nameof(Ids)), Explicit("a table for tuning, not a check")]
        public void BalanceTable(string id)
        {
            var text = new StringBuilder(id);
            foreach (GiftKind gift in Enum.GetValues(typeof(GiftKind)))
            {
                text.Append($"\n  {gift,-16}");
                for (int seed = 1; seed <= 3; seed++) { var (s, _) = Play(id, gift, seed); text.Append($" {Short(s)}"); }
            }
            foreach (int every in new[] { 60, 120 }) foreach (bool powers in new[] { true, false })
            {
                text.Append($"\n  a thought every {every / 20} s, powers {powers}:");
                for (int seed = 1; seed <= 3; seed++) { var (s, _) = Play(id, GiftKind.None, seed, new MissionPlayer { Every = every, UsePowers = powers }); text.Append($" {Short(s)}"); }
            }
            string folder = Environment.GetEnvironmentVariable("CM_PLANS");      // a folder for files, otherwise only the console
            if (!string.IsNullOrEmpty(folder)) System.IO.File.WriteAllText(System.IO.Path.Combine(folder, id + ".table"), text.ToString());
            TestContext.WriteLine(text);
        }
#endif
    }
}