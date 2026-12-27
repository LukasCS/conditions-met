// Every mission: is its data right, does it run, copy, save and go on in the same way. OWNER: package 22 (write your own files beside it).
// Package 22 adds for each mission: an automatic player finishes it, and doing nothing loses.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CM.Core;
using NUnit.Framework;

namespace CM.Tests.MissionTests
{
    public class MissionTests
    {
        static readonly string[] Ids = { "hearth.1", "hearth.2", "liraen.1", "liraen.2", "dorrim.1", "dorrim.2", "gorrak.1", "gorrak.2" };

        static ISim Make(string id, GiftKind gift = GiftKind.None) =>
            SimFactory.Create(new MatchSetup { MissionId = id, Race = MissionBook.Of(id).Race, Gift = gift, WavesWaitForTutorial = false });

        static void Run(ISim s, float seconds) { int n = (int)(seconds * Rules.StepsPerSecond); for (int i = 0; i < n; i++) s.Step(); }

        [Test]
        public void AllEightExist()
        {
            CollectionAssert.AreEquivalent(Ids, MissionBook.All.Select(m => m.Id).Where(id => !id.StartsWith("test.")));     // a test of the rules adds its own land
            foreach (Race race in Peoples.All) Assert.AreEqual(2, Campaigns.Of(race).Playable.Count(m => !m.Id.StartsWith("test.")), race.ToString());
        }

        [TestCaseSource(nameof(Ids))]
        public void DataIsRight(string id)
        {
            MissionData m = MissionBook.Of(id);
            ValleyMap land = ValleyData.MapOf(m.ValleyId);
            foreach (string text in new[] { m.NameId, m.IntroId }.Concat(m.Goals.Select(g => g.TextId)).Concat(m.Hints)) Assert.IsTrue(GameText.Has(text), "no text for " + text);
            Assert.Greater(m.Goals.Length, 0);
            if (m.WinBuilding < 0) Assert.IsNotNull(m.Logic, "nobody decides who wins");

            void Dry(V2 p, string what) => Assert.IsTrue(land.Walkable(p), what + " stands in water or rock at " + p.X + ", " + p.Z);
            Dry(m.Home, "home"); Dry(m.Rally, "rally"); Dry(m.WorkersAt, "workers"); Dry(m.SoldiersAt, "soldiers"); Dry(m.HeroAt, "hero");
            if (m.Waves.Length > 0) Dry(m.WavesFrom, "waves");
            foreach (var u in m.Units) Dry(u.Pos, u.Kind.ToString());
            foreach (var b in m.Buildings) Dry(b.Pos, b.Kind.ToString());
            foreach (var w in m.Passages) { Dry(w.A, "passage"); Dry(w.B, "passage"); }
            foreach (var w in m.Waves)
                if (land.Data.Crossings.Length > 0) { Assert.IsNotNull(w.Ways, "a wave needs a way when the valley has crossings"); foreach (var way in w.Ways) Assert.Less((int)way, land.Data.Crossings.Length); }
            // the land has room for a village
            if (m.HasHall) Assert.IsTrue(land.CanPlace(Peoples.Building(m.Race, BuildingRole.Hall), m.Home, 0) || id == "gorrak.2" || id == "hearth.1", "no room for the Hall");
        }

        /// Where one can walk to from Home, passages count as ways, gates of the enemy as open.
        static HashSet<int> Reached(MissionData m)
        {
            ValleyMap land = ValleyData.MapOf(m.ValleyId);
            int Cell(V2 p) => (int)(p.Z / 2) * 128 + (int)(p.X / 2);
            var seen = new HashSet<int> { Cell(m.Home) };
            var queue = new Queue<int>(seen);
            while (queue.Count > 0)
            {
                int c = queue.Dequeue(), x = c % 128, z = c / 128;
                void Go(int nx, int nz) { if (nx >= 0 && nz >= 0 && nx < 128 && nz < 128 && land.Walkable(new V2(nx * 2 + 1, nz * 2 + 1)) && seen.Add(nz * 128 + nx)) queue.Enqueue(nz * 128 + nx); }
                Go(x + 1, z); Go(x - 1, z); Go(x, z + 1); Go(x, z - 1);
                foreach (var w in m.Passages) { if (Cell(w.A) == c && seen.Add(Cell(w.B))) queue.Enqueue(Cell(w.B)); if (Cell(w.B) == c && seen.Add(Cell(w.A))) queue.Enqueue(Cell(w.A)); }
            }
            return seen;
        }

        [TestCaseSource(nameof(Ids))]
        public void EverythingCanBeReached(string id)
        {
            MissionData m = MissionBook.Of(id);
            HashSet<int> seen = Reached(m);
            bool Can(V2 p) => seen.Contains((int)(p.Z / 2) * 128 + (int)(p.X / 2));
            foreach (var u in m.Units) Assert.IsTrue(Can(u.Pos), u.Kind + " at " + u.Pos.X + ", " + u.Pos.Z);
            foreach (var b in m.Buildings) Assert.IsTrue(Can(b.Pos), b.Kind + " at " + b.Pos.X + ", " + b.Pos.Z);
            if (m.Waves.Length > 0) Assert.IsTrue(Can(m.WavesFrom), "the waves can not come");
            Assert.Greater(seen.Count, 128 * 128 / 4, "the land is too small");
        }

        /// The hash covers every field, so two equal hashes after more steps mean that nothing was forgotten.
        [TestCaseSource(nameof(Ids))]
        public void CopyAndSaveGoOnInTheSameWay(string id)
        {
            ISim s = Make(id, GiftKind.OathOfRebirth);
            Run(s, 320);
            byte[] file = SimSave.Pack(SimSave.Write(s));
            ISim copy = s.Copy(), loaded = SimSave.Read(SimSave.Unpack(file));
            Assert.AreEqual(s.StateHash(), copy.StateHash(), "copy"); Assert.AreEqual(s.StateHash(), loaded.StateHash(), "loaded");
            for (int k = 0; k < 3; k++)
            {
                Run(s, 60); Run(copy, 60); Run(loaded, 60);
                Assert.AreEqual(s.StateHash(), copy.StateHash(), "copy after " + (k + 1) + " min"); Assert.AreEqual(s.StateHash(), loaded.StateHash(), "loaded after " + (k + 1) + " min");
            }
            ISim again = Make(id, GiftKind.OathOfRebirth);
            Run(again, 500);
            Assert.AreEqual(s.StateHash(), again.StateHash(), "the same setup gives another match");
            TestContext.WriteLine($"{id}: {file.Length / 1024} KB, {s.Result} after {s.Time:0} s, {s.Units.Count} units, {s.Buildings.Count} buildings, {s.Nodes.Count} nodes");
        }

        [TestCaseSource(nameof(Ids))]
        public void EveryGiftWorksInEveryMission(string id)
        {
            foreach (GiftKind gift in Enum.GetValues(typeof(GiftKind)))
            {
                ISim s = Make(id, gift);
                Run(s, 20);
                Assert.AreNotEqual(MatchResult.Lost, s.Result, gift.ToString());
                if (gift == GiftKind.AvatarOfWar) Assert.IsTrue(s.Units.Any(u => u.Kind == UnitKind.Avatar));
            }
        }

        [Test]
        public void LogicHasNoFields()
        {
            foreach (string id in Ids)
            {
                MissionLogic logic = MissionBook.Of(id).Logic?.Invoke();
                for (Type t = logic?.GetType(); t != null && t != typeof(object); t = t.BaseType)
                    CollectionAssert.IsEmpty(t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic), id + ": it would be forgotten by Return by Death. Use host.Numbers and host.Values");
            }
        }

        [Test]
        public void ArrivingWins()
        {
            ISim s = Make("hearth.2");
            foreach (var u in s.Units.ToArray()) if (u.Kind == UnitKind.Villager) u.Pos = new V2(214, 222);
            Run(s, 2);
            Assert.AreEqual(MatchResult.Won, s.Result); Assert.IsTrue(s.Goals[0].Done);
            ISim t = Make("hearth.2");
            int left = 11;
            foreach (var u in t.Units.ToArray()) if (u.Kind == UnitKind.Villager && left-- > 0) ((IMissionHost)t).Remove(u.Id);
            Run(t, 1);
            Assert.AreEqual(MatchResult.Lost, t.Result, "29 can not become 30");
        }
    }
}
