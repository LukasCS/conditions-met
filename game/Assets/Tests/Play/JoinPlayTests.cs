// Everything together (package 28): the automatic player wins all eight missions in the real game with everything shown, one of them after a
// death, one of them after a restart of the program; every people with its buildings, units and hands; the time of a picture in every land.
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CM.App;
using CM.Contracts;
using CM.Core;
using CM.Save;
using CM.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CM.Tests.PlayTests
{
    public class JoinPlayTests : PlayBase
    {
        const float Fast = 24;                   // 16 steps in a picture, the most that the war does
        string folder, file;

        [SetUp]
        public void Folder()
        {
            folder = Path.Combine(Path.GetTempPath(), "cm-join-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            file = Path.Combine(folder, "save.bin");
        }

        [TearDown]
        public void Away() { if (App != null) App.Flow?.Keeper.Flush(); if (Directory.Exists(folder)) Directory.Delete(folder, true); }

        IEnumerator Boot(bool early = false)
        {
            if (App != null) { App.Flow.Keeper.Flush(); App.Battle.Clear(); }
            yield return Start("", "", HandMode.Script, file, early);
        }

        void Write(GiftKind gift, params string[] won)
        {
            var save = new SaveGame { StageId = StageIds.Between, StoryDone = true, Run = new RunState { Gift = gift, HeroLevel = 1, Life = 1 } };
            foreach (string id in won) save.Progress.AddWin(id, 1, 700);
            save.Run.MissionId = won.Last();
            Assert.IsTrue(new SaveStore(file).Write(save));
        }

        SaveGame OnDisk() { App.Flow.Keeper.Flush(); return new SaveStore(file).Read(out _); }
        void Clean() => Assert.IsEmpty(Bad, string.Join("\n", Bad));

        /// From the title over the choice and the arrival into the war, as a person goes.
        IEnumerator ToTheWar(string mission)
        {
            Write(GiftKind.LegionsCall, "hearth.1", "liraen.1", "dorrim.1", "gorrak.1");
            yield return Boot();
            yield return Do(Bot.Play(StageIds.Title, 1, "missions"));
            yield return Do(Bot.Play(StageIds.Missions, 1, mission));
            yield return Do(Bot.Play(StoryStages.Arrive));
            Assert.AreEqual(StageIds.Battle, App.StageId); Assert.AreEqual(mission, Sim.Setup.MissionId);
            yield return Wait(1);
        }

        /// The victory, the evening after it, and what is kept.
        IEnumerator Evening(string mission)
        {
            yield return Do(Bot.Until(() => App.StageId != StageIds.Battle, 40, "the evening of " + mission));
            Assert.AreEqual(mission == "hearth.1" ? StageIds.End : StoryStages.Won, App.StageId);
            yield return Wait(4);
            App.SavePicture("join-" + mission + "-won", 1280, 720);
            NoMagenta(App.Services.Rig.Camera, "the evening of " + mission);
            yield return Do(Bot.Play(App.StageId));
            Assert.AreEqual(StageIds.Between, App.StageId);
            Assert.IsTrue(OnDisk().Progress.HasWon(mission));
        }

        void MustBeWon() => Assert.AreEqual(MatchResult.Won, Sim.Result, $"{Sim.Mission.Id} at {Sim.Time / 60:0.0} min, {Bot.Doing}, goals {string.Join(" ", Sim.Goals.Select(g => g.Have + (g.Done ? "!" : "")))}");

        [UnityTest, Timeout(1500000)]
        public IEnumerator TheAutomaticPlayerWins([Values("hearth.1", "hearth.2", "liraen.1", "liraen.2", "dorrim.1", "dorrim.2", "gorrak.1", "gorrak.2")] string mission)
        {
            DeleteOldShots("join-" + mission + "-");
            yield return ToTheWar(mission);
            App.SavePicture("join-" + mission + "-begin", 1280, 720);
            float real = Time.realtimeSinceStartup;
            yield return Do(Bot.Auto(3600, Fast, null, mission == "liraen.2" ? 40 : mission.EndsWith("1") && mission != "gorrak.1" ? 240 : 100, "join-" + mission));
            Debug.Log($"CM JOIN {mission} {Sim.Result} after {Sim.Time / 60:0.0} min of war, {Time.realtimeSinceStartup - real:0} s real, moments {string.Join(" ", App.Battle.AnchorNumbers)}");
            MustBeWon();
            yield return Evening(mission);
            Clean();
        }

        /// He leads the war well, then nobody does anything until his side has fallen by itself. He takes an earlier moment and wins from there.
        [UnityTest, Timeout(1500000)]
        public IEnumerator OneIsWonAfterADeath()
        {
            const string mission = "liraen.1";
            DeleteOldShots("join-death-");
            yield return ToTheWar(mission);
            yield return Do(Bot.Auto(420, Fast));
            Assert.AreEqual(MatchResult.Running, Sim.Result);
            int moments = App.Battle.Anchors.Count;
            Assert.Greater(moments, 0);
            yield return Do(Bot.Idle(5400, Fast, () => App.Returning != null));
            Debug.Log($"CM JOIN nobody led: {Sim.Result} at {Sim.Time / 60:0.0} min");
            yield return Do(Bot.Until(() => App.Returning != null, 30, "the dark after the fall"));
            int last = App.Battle.Anchors.Count;
            float then = App.Battle.Anchors[last - 1].Time;
            yield return Do(Bot.Until(() => StoryStages.TryGetTarget("anchor." + last, out _), 60, "the lights"));
            yield return Wait(1);
            App.SavePicture("join-death-dark", 1280, 720);
            yield return Do(Bot.Touch("anchor." + last, 0.6f));
            yield return Do(Bot.Until(() => App.Returning == null, 30, "back"));
            Assert.AreEqual(2, App.Services.Run.Life); Assert.AreEqual(2, Sim.Setup.Life);
            Assert.AreEqual(then, Sim.Time, 2f, "not the chosen moment");
            yield return Wait(2);
            App.SavePicture("join-death-back", 1280, 720);
            yield return Do(Bot.Auto(5400, Fast));
            MustBeWon();
            yield return Evening(mission);
            Assert.AreEqual(2, OnDisk().Run.Life);
            Clean();
        }

        /// In the middle of a war: save, a new start of the program, go on from the title at once, win.
        [UnityTest, Timeout(1500000)]
        public IEnumerator OneIsWonAfterARestart()
        {
            const string mission = "gorrak.1";
            yield return ToTheWar(mission);
            yield return Do(Bot.Auto(200, Fast));
            Assert.AreEqual(MatchResult.Running, Sim.Result);
            Assert.IsTrue(App.Services.Flow.Save());
            ulong hash = Sim.StateHash(); float time = Sim.Time;
            yield return Boot(true);
            Assert.AreEqual(StageIds.Title, App.StageId);
            yield return Do(Bot.Play(StageIds.Title));
            Assert.AreEqual(StageIds.Battle, App.StageId); Assert.AreEqual(mission, Sim.Setup.MissionId);
            if (!((IArtReady)App.Services.Art).Ready) { Assert.AreEqual(hash, Sim.StateHash(), "the war must wait in the dark"); Debug.Log("CM JOIN the war waited for the models"); }
            Assert.That(Sim.Time, Is.InRange(time, time + 1));
            yield return Models();
            yield return Wait(1.5f);
            App.SavePicture("join-restart-goes-on", 1280, 720);
            yield return Do(Bot.Auto(5400, Fast));
            MustBeWon();
            yield return Evening(mission);
            Clean();
        }

        // ---------------------------------------------------------------- every people, building and unit

        IEnumerator Stand(string mission)
        {
            yield return Start(StageIds.Title);
            yield return Models();
            App.Services.Run.Gift = GiftKind.LegionsCall;
            App.Services.Flow.Play(mission);                    // sets the people too, as the choice at the shrine does
            yield return Do(Bot.Until(() => App.StageId == StoryStages.Arrive, 20, "the arrival"));
            yield return Do(Bot.Play(StoryStages.Arrive));
            Assert.AreEqual(MissionBook.Of(mission).Race, Sim.Setup.Race);
            yield return Wait(1.5f);
        }

        /// Open ground with nothing tall near it and nothing between it and a person who stands south of it.
        V2 Open(V2 near, float free, List<V2> taken)
        {
            for (float r = 0; r < 110; r += 3)
                for (float a = 0; a < 6.28f; a += 0.25f)
                {
                    var p = new V2(near.X + Mathf.Cos(a) * r, near.Z + Mathf.Sin(a) * r);
                    if (p.X < 24 || p.Z < 30 || p.X > Rules.MapSize - 24 || p.Z > Rules.MapSize - 24) continue;
                    var south = new V2(p.X, p.Z - free * 0.7f);
                    if (!Sim.Map.CanPlace(BuildingKind.House, p, 0) || !Sim.Map.Walkable(south)) continue;
                    if (Sim.Nodes.Any(n => (n.Pos - p).Length < free || (n.Pos - south).Length < free)) continue;
                    if (Sim.Buildings.Any(b => (b.Pos - p).Length < free || (b.Pos - south).Length < free) || taken.Any(b => (b - p).Length < 5)) continue;
                    return p;
                }
            return Bot.FreePlace(BuildingKind.House, near);
        }

        /// From the height of a person, so that nothing small stays hidden.
        IEnumerator Close(V2 at, float back)
        {
            Vector3 p = App.Services.World.ToWorld(new V2(at.X, at.Z - back));
            App.Services.Rig.Blink(p, 0, ViewLevel.Human);
            yield return Wait(0.6f);
        }

        [UnityTest, Timeout(Limit)]
        public IEnumerator PicturesOfEveryBuildingAndUnit([Values(Race.Hearthfolk, Race.Liraen, Race.Dorrim, Race.Gorrak)] Race race)
        {
            string name = "every-" + Peoples.Id(race) + "-";
            DeleteOldShots(name);
            yield return Stand(Peoples.MissionId(race, 1));
            SimDev.AddResources(Sim, 5000);
            Sim.Player.Age = 4;
            var built = new List<(BuildingKind Kind, V2 At)>(); var taken = new List<V2>();
            foreach (BuildingInfo b in Peoples.Buildings.Where(b => b.Race == race && Rules.Exists(b.Kind) && b.Kind != BuildingKind.EnemyHut && b.Kind != BuildingKind.WarTotem))
            {
                BuildingState there = Sim.Buildings.FirstOrDefault(x => x.Kind == b.Kind && x.Team == Team.Player);
                V2 at = there?.Pos ?? Bot.FreePlace(b.Kind, Open(Sim.Heart, 13, taken));
                if (there == null) Assert.Greater(SimDev.Build(Sim, b.Kind, Team.Player, at), 0, b.Kind + " was not built");
                built.Add((b.Kind, at));
                yield return null;
            }
            yield return Wait(1);
            foreach (var (kind, at) in built)
            {
                V2 now = Sim.Buildings.Where(x => x.Kind == kind && x.Team == Team.Player).OrderBy(x => (x.Pos - at).Length).First().Pos;
                yield return Bot.View(now, ViewLevel.Near);
                yield return Wait(0.3f);
                App.SavePicture(name + "b-" + kind, 640, 480);
            }
            yield return Bot.View(Sim.Heart);
            yield return Wait(0.5f);
            App.SavePicture(name + "village", 1280, 720);
            NoMagenta(App.Services.Rig.Camera, "the village of " + race);
            foreach (UnitInfo u in Peoples.Units.Where(u => u.Race == race && Rules.Exists(u.Kind)))
            {
                V2 place = Open(new V2(Sim.Heart.X + 20, Sim.Heart.Z - 20), 9, taken);
                taken.Add(place);
                int id = SimDev.Spawn(Sim, u.Kind, Team.Player, place);
                Assert.Greater(id, 0, u.Kind + " has no room");
                yield return null; yield return null;
                UnitState s = Sim.Units.First(x => x.Id == id);
                float back = u.Role == UnitRole.Legend || u.Role == UnitRole.Siege || u.Role == UnitRole.Heavy ? 7.5f : 3.6f;
                yield return Close(s.Pos, back);
                App.SavePicture(name + "u-" + u.Kind, 640, 480);
            }
            Clean();
        }

        // ---------------------------------------------------------------- what the peoples do with their hands, in the real game

        [UnityTest, Timeout(Limit)]
        public IEnumerator HandsOfTheHearthfolk()
        {
            yield return Stand("hearth.1");
            V2 at = Bot.FreePlace(BuildingKind.Barracks, new V2(Sim.Heart.X + 16, Sim.Heart.Z - 14));
            yield return Bot.View(at);
            bool up = false;
            yield return Do(Bot.HoldBanner(at, 3, () => { up = Sim.Player.BannerUp; App.SavePicture("hands-hearth-banner", 1280, 720); }));
            Assert.IsTrue(up, "the banner is not up");
            yield return Wait(0.5f);
            Assert.IsFalse(Sim.Player.BannerUp, "it stays up after the hand is down");
            Clean();
        }

        [UnityTest, Timeout(Limit)]
        public IEnumerator HandsOfTheLiraen()
        {
            yield return Stand("liraen.1");
            SimDev.AddResources(Sim, 1000);
            V2 at = Bot.FreePlace(BuildingKind.Nest, new V2(Sim.Heart.X + 14, Sim.Heart.Z - 14));
            yield return Bot.View(at);
            int trees = Sim.Nodes.Count(n => n.Kind == ResourceKind.Wood);
            yield return Do(Bot.Sow(at));
            Assert.Greater(Sim.Nodes.Count(n => n.Kind == ResourceKind.Wood), trees, "nothing was planted: " + App.Battle.LastRefusal);
            App.SavePicture("hands-liraen-seed", 1280, 720);
            NodeState tree = Bot.Tree(Sim.Heart);
            yield return Bot.View(tree.Pos);
            int walking = Sim.Units.Count(u => u.Kind == UnitKind.WalkingTree);
            yield return Do(Bot.PullUp(tree.Pos));
            App.SavePicture("hands-liraen-pull", 1280, 720);
            yield return Do(Bot.Until(() => Sim.Units.Count(u => u.Kind == UnitKind.WalkingTree) > walking, 10, "a tree that wakes, refusal " + App.Battle.LastRefusal));
            yield return Wait(1.5f);
            App.SavePicture("hands-liraen-awake", 1280, 720);
            // The heart tree gets up on its roots and walks.
            V2 home = Sim.Heart, to = Bot.FreePlace(BuildingKind.HeartTree, new V2(home.X + 14, home.Z - 10));
            yield return Bot.View(home);
            yield return Do(Bot.PullUp(home));
            yield return Do(Bot.LeadTo(to));
            App.Battle.Speed = 4;
            yield return Do(Bot.Until(() => (Sim.Heart - home).Length > 4, 60, "a heart tree that walks, refusal " + App.Battle.LastRefusal));
            App.Battle.Speed = 1;
            yield return Wait(0.5f);
            App.SavePicture("hands-liraen-heart-tree-walks", 1280, 720);
            Clean();
        }

        [UnityTest, Timeout(Limit)]
        public IEnumerator HandsOfTheDorrim()
        {
            yield return Stand("dorrim.1");
            SimDev.AddResources(Sim, 1000);
            V2 at = Bot.FreePlace(BuildingKind.Burrow, new V2(Sim.Heart.X + 12, Sim.Heart.Z - 12));
            yield return Bot.View(at);
            yield return Do(Bot.Prepare(BuildingKind.Burrow));
            App.Battle.Speed = 8;
            yield return Do(Bot.Until(() => Sim.Player.PrepareProgress >= 1, 60, "the building in the hand, refusal " + App.Battle.LastRefusal));
            App.Battle.Speed = 1;
            int burrows = Sim.Buildings.Count(b => b.Kind == BuildingKind.Burrow);
            at = Bot.FreePlace(BuildingKind.Burrow, at);
            yield return Do(Bot.Stamp(at));
            App.SavePicture("hands-dorrim-stamp", 1280, 720);
            yield return Wait(0.5f);
            Assert.AreEqual(burrows + 1, Sim.Buildings.Count(b => b.Kind == BuildingKind.Burrow), "nothing was stamped: " + App.Battle.LastRefusal);
            int before = Sim.Passages.Count;
            V2 a = Bot.FreePlace(BuildingKind.Burrow, new V2(Sim.Heart.X - 14, Sim.Heart.Z - 12));
            for (float t = 0; t < 6.2f && Sim.Passages.Count == before; t += 0.5f)
            {
                var b = new V2(a.X + Mathf.Cos(t) * 22, a.Z + Mathf.Sin(t) * 22);
                if (!Sim.Map.Walkable(b)) continue;
                yield return Bot.View((a + b) * 0.5f);
                yield return Do(Bot.Dig(a, b));
            }
            Assert.Greater(Sim.Passages.Count, before, "no tunnel: " + App.Battle.LastRefusal);
            App.SavePicture("hands-dorrim-tunnel", 1280, 720);
            Clean();
        }

        [UnityTest, Timeout(Limit)]
        public IEnumerator HandsOfTheGorrak()
        {
            yield return Stand("gorrak.1");
            V2 at = Bot.FreePlace(BuildingKind.WarPit, new V2(Sim.Heart.X + 14, Sim.Heart.Z - 14));
            for (int i = 0; i < 5; i++) SimDev.Spawn(Sim, UnitKind.GorrakWarrior, Team.Player, new V2(at.X + i % 3 * 2, at.Z + i / 3 * 2));
            yield return Bot.View(at);
            yield return Wait(0.5f);
            V2 to = Bot.FreePlace(BuildingKind.BeastHut, new V2(at.X + 18, at.Z + 4));
            yield return Do(Bot.Throw(UnitKind.GorrakWarrior, to));
            yield return Do(Bot.Until(() => Sim.Units.Any(u => u.Activity == Activity.Thrown), 3, "warriors in the air, refusal " + App.Battle.LastRefusal));
            yield return Wait(0.4f);
            App.SavePicture("hands-gorrak-throw", 1280, 720);
            Assert.Greater(Sim.Units.Count(u => u.Activity == Activity.Thrown), 1, "the others do not jump after him");
            yield return Do(Bot.Until(() => Sim.Units.All(u => u.Activity != Activity.Thrown), 10, "they land"));
            Clean();
        }

        // ---------------------------------------------------------------- many at once

        [UnityTest, Timeout(Limit)]
        public IEnumerator FrameTimeWith160([Values("hearth.1", "liraen.1", "dorrim.1", "gorrak.1")] string mission)
        {
            yield return Stand(mission);
            Bot.Crowd(160);
            Assert.GreaterOrEqual(Sim.Units.Count, 150);
            yield return Bot.View(Bot.Middle());
            yield return Wait(0.5f);
            App.SavePicture("crowd-" + mission, 1280, 720);
            Time.captureDeltaTime = 0;
            string said = "";
            yield return Do(Bot.Measure("frame-" + mission, 200, s => said = s));
            Debug.Log(said);
            Assert.GreaterOrEqual(Sim.Units.Count, 110, "too many fell while it was measured");
            Clean();
        }
    }
}
