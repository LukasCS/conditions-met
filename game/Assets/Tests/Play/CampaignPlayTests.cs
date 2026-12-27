// The way through the campaigns in the real game: title, choice, arrival, war, victory, saving and going on (package 26).
// Every test has a save file of its own in the temporary folder. The save of the player is never read and never written.
using System.Collections;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CM.Contracts;
using CM.Core;
using CM.Save;
using CM.Story;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace CM.Tests.PlayTests
{
    public class CampaignPlayTests : PlayBase
    {
        string folder, file;

        [SetUp]
        public void Folder()
        {
            folder = Path.Combine(Path.GetTempPath(), "cm-campaign-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            file = Path.Combine(folder, "save.bin");
        }

        [TearDown]
        public void Away() { if (App != null) App.Flow?.Keeper.Flush(); if (Directory.Exists(folder)) Directory.Delete(folder, true); }

        /// Starts the program with the file of this test, as if it had been closed before.
        IEnumerator Boot()
        {
            if (App != null) { App.Flow.Keeper.Flush(); App.Battle.Clear(); }
            yield return Start("", "", HandMode.Script, file);
        }

        void Write(string stage, bool done, params string[] won)
        {
            var save = new SaveGame { StageId = stage, StoryDone = done, Run = new RunState { Gift = GiftKind.LegionsCall, HeroLevel = 3, HeroXp = 40, Life = 2 } };
            foreach (string id in won) save.Progress.AddWin(id, 2, 700);
            if (won.Length > 0) save.Run.MissionId = won.Last();
            Assert.IsTrue(new SaveStore(file).Write(save));
        }

        SaveGame OnDisk(out SaveState state) { App.Flow.Keeper.Flush(); return new SaveStore(file).Read(out state); }
        static bool Seen(string words) => Object.FindObjectsByType<TextMeshPro>(FindObjectsInactive.Exclude).Any(t => t.text.Contains(words));
        IEnumerator At(string stage, float limit = 40) => Do(Bot.Until(() => App.StageId == stage, limit, "scene " + stage));
        void Clean() => Assert.IsEmpty(Bad, string.Join("\n", Bad));

        // ---------------------------------------------------------------- the start of the game

        [UnityTest, Timeout(Limit)]
        public IEnumerator WithoutASaveItBeginsAsBefore()
        {
            yield return Boot();
            Assert.AreEqual(StageIds.Fitting, App.StageId);
            Assert.IsFalse(File.Exists(file));
            yield return Do(Bot.Play(StageIds.Fitting));
            Assert.AreEqual(StageIds.Room, OnDisk(out _).StageId, "the story is kept from its first room on");
            // The next start goes on in the story, and the title gives nothing away.
            App.GoTo(StageIds.Gifts); yield return null;
            yield return Boot();
            Assert.AreEqual(StageIds.Title, App.StageId);
            yield return Do(Bot.Until(() => StoryStages.TryGetTarget("title.continue", out _), 10, "go on"));
            CollectionAssert.DoesNotContain(StoryStages.Targets(), "title.missions");
            yield return Do(Bot.Play(StageIds.Title));
            Assert.AreEqual(StageIds.Gifts, App.StageId);
            Clean();
        }

        [UnityTest, Timeout(Limit)]
        public IEnumerator ADamagedSaveNeverBreaksTheStart()
        {
            foreach (int kind in new[] { 0, 1, 2 })
            {
                File.WriteAllBytes(file, kind == 0 ? new byte[0] : kind == 1 ? new byte[] { 1, 2, 3 } : Enumerable.Range(0, 5000).Select(i => (byte)(i * 7)).ToArray());
                LogAssert.Expect(LogType.Warning, new Regex("CM SAVE save.bin can not be used"));
                yield return Boot();
                Assert.AreEqual(StageIds.Title, App.StageId);
                yield return Do(Bot.Until(() => StoryStages.TryGetTarget("title.begin", out _), 10, "begin"));
                Assert.IsTrue(Seen(GameText.Get("t.damaged")), "he is told");
                CollectionAssert.DoesNotContain(StoryStages.Targets(), "title.continue");
                Assert.IsTrue(File.Exists(file + ".damaged"), "the file is kept");
                yield return Do(Bot.Play(StageIds.Title, 1, "begin"));
                Assert.AreEqual(StageIds.Fitting, App.StageId);
            }
            // Only the newest one is damaged: the one before it is used.
            Write(StageIds.Between, true, "hearth.1"); Write(StageIds.Between, true, "hearth.1", "hearth.2");
            File.WriteAllBytes(file, new byte[] { 9 });
            LogAssert.Expect(LogType.Warning, new Regex("CM SAVE save.bin can not be used"));
            yield return Boot();
            Assert.IsTrue(App.Flow.CanContinue); Assert.IsTrue(App.Flow.Progress.HasWon("hearth.1")); Assert.IsFalse(App.Flow.Progress.HasWon("hearth.2"));
            Bad.RemoveAll(x => x.Contains("CM SAVE")); Clean();
        }

        [UnityTest, Timeout(Limit)]
        public IEnumerator BeginAgainKeepsTheOldSaveUntilTheChoice()
        {
            Write(StageIds.Between, true, "hearth.1");
            yield return Boot();
            yield return Do(Bot.Play(StageIds.Title, 1, "begin"));
            yield return Do(Bot.Play(StageIds.Fitting));
            Assert.AreEqual(GiftKind.None, App.Services.Run.Gift); Assert.AreEqual(1, App.Services.Run.HeroLevel);
            yield return Wait(2);
            Assert.AreEqual(StageIds.Between, OnDisk(out _).StageId, "a new beginning must not take the finished story away");
            App.GoTo(StageIds.Race);
            yield return Do(Bot.Play(StageIds.Race, 1, "dorrim"));
            SaveGame now = OnDisk(out _);
            Assert.AreEqual((StoryStages.Arrive, "dorrim.1"), (now.StageId, now.Run.MissionId));
            Assert.IsTrue(now.Progress.HasWon("hearth.1"), "what was won stays won");
            Clean();
        }

        [UnityTest, Timeout(Limit)]
        public IEnumerator SettingsFromTheTitleComeBackToIt()
        {
            Write(StageIds.Between, true, "hearth.1");
            yield return Boot();
            yield return Do(Bot.Play(StageIds.Title, 1, "settings"));
            Assert.AreEqual(StageIds.Fitting, App.StageId);
            yield return Do(Bot.Play(StageIds.Fitting));
            Assert.AreEqual(StageIds.Title, App.StageId);
            yield return Do(Bot.Play(StageIds.Title, 1, "quit"));
            Assert.IsTrue(App.Ended);
            Clean();
        }

        // ---------------------------------------------------------------- all peoples

        /// From the banner at the shrine into the first valley of each people.
        [UnityTest, Timeout(Limit)]
        public IEnumerator EveryBannerOpensItsPeople([Values(Race.Hearthfolk, Race.Liraen, Race.Dorrim, Race.Gorrak)] Race race)
        {
            yield return Start(StageIds.Race);
            App.Services.Run.Gift = GiftKind.StormSovereign;
            yield return Do(Bot.Play(StageIds.Race, 1, race.ToString().ToLowerInvariant()));
            Assert.AreEqual(race == Race.Hearthfolk ? StageIds.AboveTheWorld : StoryStages.Arrive, App.StageId);
            yield return Do(Bot.Play(App.StageId));
            Assert.AreEqual(StageIds.Battle, App.StageId);
            Assert.AreEqual(race, Sim.Setup.Race); Assert.AreEqual(Peoples.MissionId(race, 1), Sim.Setup.MissionId);
            yield return Wait(3);
            Assert.AreEqual(MatchResult.Running, Sim.Result);
            Assert.IsTrue(App.Services.Settings.StorySeen);
            NoMagenta(App.Services.Rig.Camera, "the war of " + race);
            App.SavePicture("campaign-war-" + race, 1280, 720);
            Clean();
        }

        [UnityTest, Timeout(Limit)]
        public IEnumerator EveryMissionFromTheChoiceToTheEveningAfter()
        {
            Write(StageIds.Between, true, "hearth.1", "liraen.1", "dorrim.1", "gorrak.1");
            yield return Boot();
            yield return Do(Bot.Play(StageIds.Title, 1, "missions"));
            foreach (MissionData m in MissionBook.All)
            {
                if (App.StageId == StageIds.Between) yield return Do(Bot.Play(StageIds.Between, 1, "missions"));
                Assert.AreEqual(StageIds.Missions, App.StageId);
                yield return Do(Bot.Play(StageIds.Missions, 1, Peoples.Id(m.Race) + "." + m.Number));
                Assert.AreEqual(StoryStages.Arrive, App.StageId); Assert.AreEqual(m.Id, App.Services.Run.MissionId);
                yield return Do(Bot.Play(StoryStages.Arrive));
                Assert.AreEqual(StageIds.Battle, App.StageId); Assert.AreEqual(m.Id, Sim.Setup.MissionId);
                Assert.AreEqual(1, Sim.Setup.Life); Assert.GreaterOrEqual(Sim.Setup.HeroLevel, 3); Assert.AreEqual(GiftKind.LegionsCall, Sim.Setup.Gift);
                yield return Wait(1);
                SimDev.Win(Sim);
                yield return Do(Bot.Until(() => App.StageId != StageIds.Battle, 30, "the end of " + m.Id));
                Assert.IsTrue(App.Flow.Progress.HasWon(m.Id));
                Assert.AreEqual(m.Id == "hearth.1" ? StageIds.End : StoryStages.Won, App.StageId);
                yield return Do(Bot.Play(App.StageId));
                Assert.AreEqual(StageIds.Between, App.StageId);
            }
            Assert.AreEqual(MissionBook.All.Count, OnDisk(out _).Progress.Won.Count);
            Clean();
        }

        // ---------------------------------------------------------------- saving in a valley

        [UnityTest, Timeout(Limit)]
        public IEnumerator GoesOnInTheMiddleOfAValley()
        {
            Write(StageIds.Between, true, "hearth.1", "liraen.1");
            foreach (string mission in new[] { "hearth.1", "liraen.1" })
            {
                yield return Boot();
                App.Services.Flow.Play(mission); yield return null; yield return null;
                yield return At(StageIds.Battle);
                yield return Wait(3);
                for (int i = 0; i < 200; i++) Sim.Step();
                yield return Wait(1);
                Assert.IsTrue(App.Services.Flow.CanSave);
                Assert.IsTrue(App.Services.Flow.Save());
                Debug.Log($"CM SAVE first {App.Flow.Keeper.Milliseconds:0} ms");
                for (int i = 0; i < 3; i++) { Assert.IsTrue(App.Services.Flow.Save()); Debug.Log($"CM SAVE once more {App.Flow.Keeper.Milliseconds:0} ms"); }
                var hash = Sim.StateHash(); float time = Sim.Time;
                var numbers = App.Battle.AnchorNumbers.ToArray(); var hashes = App.Battle.Anchors.Select(a => a.StateHash()).ToArray();
                Debug.Log($"CM SAVE in {mission}: {new FileInfo(file).Length / 1024} KB, {App.Flow.Keeper.Milliseconds:0} ms in the background, {numbers.Length} moments");
                BattleSnapshot kept = new SaveStore(file).Read(out _).Battle;
                Assert.AreEqual(hash, kept.Now.StateHash(), "the file holds exactly this war");
                foreach (BattleMoment m in kept.Moments)
                {
                    var picture = new Texture2D(2, 2);
                    Assert.IsTrue(m.Picture != null && picture.LoadImage(m.Picture), "a moment has lost its picture");
                    // The right way up: the land below is not the sky above.
                    Color32[] was = App.Battle.AnchorPictures[0].GetPixels32(), now = picture.GetPixels32();
                    Assert.AreEqual(was.Length, now.Length); Assert.AreEqual(was[300], now[300]); Assert.AreEqual(was[was.Length - 300], now[now.Length - 300]);
                    Object.DestroyImmediate(picture);
                }

                yield return Boot();
                Assert.AreEqual(StageIds.Title, App.StageId);
                Assert.IsTrue(App.Flow.CanContinue);
                yield return Do(Bot.Play(StageIds.Title));
                Assert.AreEqual(StageIds.Battle, App.StageId); Assert.AreEqual(mission, Sim.Setup.MissionId);
                Assert.GreaterOrEqual(Sim.Time, time); Assert.Less(Sim.Time - time, 1f);
                CollectionAssert.AreEqual(numbers, App.Battle.AnchorNumbers); CollectionAssert.AreEqual(hashes, App.Battle.Anchors.Select(a => a.StateHash()));
                Assert.AreEqual(mission == "hearth.1", StoryStages.ShrineStands);
                yield return Wait(2);
                Assert.AreEqual(ViewLevel.Command, App.Services.Rig.Level);
                NoMagenta(App.Services.Rig.Camera, "the war after going on");
                IsLight("the war after going on");
                App.SavePicture("campaign-goes-on-" + mission, 1280, 720);
                SimDev.Win(Sim);
                yield return Do(Bot.Until(() => App.StageId != StageIds.Battle, 30, "the end"));
                yield return Do(Bot.Play(App.StageId));
                Assert.AreEqual(StageIds.Between, App.StageId);
            }
            Clean();
        }

        void IsLight(string where)
        {
            Texture2D shot = Shots.Take(App.Services.Rig.Camera, 160, 90);
            double mean = shot.GetPixels32().Average(p => (p.r + p.g + p.b) / 3.0);
            Object.DestroyImmediate(shot);
            Assert.Greater(mean, 25, "it stays dark: " + where);
        }

        static ISim Match(int steps)
        {
            var s = SimFactory.Create(new MatchSetup { Gift = GiftKind.LegionsCall, WavesWaitForTutorial = false });
            for (int i = 0; i < steps; i++) s.Step();
            return s;
        }

        /// Three moments are kept over a restart, and he can return to each of them after it. A death counts, also when the program is closed in the dark.
        [UnityTest, Timeout(Limit)]
        public IEnumerator ThreeMomentsAndADeathAreKept()
        {
            var war = new BattleSnapshot { Now = Match(5000), EnemiesBeaten = 4, UnitsLost = 1 };
            for (int i = 1; i <= 3; i++) war.Moments.Add(new BattleMoment { Sim = Match(i * 1200), Number = i });
            Assert.IsTrue(new SaveStore(file).Write(new SaveGame { StageId = StageIds.Battle, StoryDone = true, Run = new RunState { Gift = GiftKind.LegionsCall }, Battle = war }));
            yield return Boot();
            yield return Do(Bot.Play(StageIds.Title));
            Assert.AreEqual(StageIds.Battle, App.StageId);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, App.Battle.AnchorNumbers); Assert.AreEqual(4, App.Battle.EnemiesBeaten);
            yield return Wait(1);
            SimDev.Lose(Sim);
            yield return Do(Bot.Until(() => App.Returning != null, 20, "the dark"));
            Assert.IsFalse(App.Services.Flow.CanSave);
            SaveGame dead = OnDisk(out SaveState state);
            Assert.AreEqual(SaveState.Good, state); Assert.AreEqual(2, dead.Run.Life); Assert.AreEqual(3, dead.Battle.Moments.Count); Assert.AreEqual(2, dead.Battle.Now.Setup.Life);
            yield return Boot();
            yield return Do(Bot.Play(StageIds.Title));
            Assert.AreEqual((StageIds.Battle, 2, 3), (App.StageId, Sim.Setup.Life, App.Battle.Anchors.Count));
            yield return Wait(1);
            // The war may have set one of its moments again while it went on, so the list of now counts.
            Debug.Log("CM MOMENTS " + string.Join(", ", App.Battle.AnchorNumbers.Zip(App.Battle.Anchors, (n, a) => n + " at " + a.Time)));
            float first = App.Battle.Anchors[0].Time;
            SimDev.Lose(Sim);
            yield return Do(Bot.Touch("anchor.1", 0.6f));
            yield return Do(Bot.Until(() => App.Returning == null, 30, "back"));
            Assert.AreEqual(3, App.Services.Run.Life);
            Assert.That(Sim.Time, Is.InRange(first, first + 2));
            Clean();
        }

        [UnityTest, Timeout(Limit)]
        public IEnumerator ItSavesByItselfAndTheMenuWorks()
        {
            Write(StageIds.Between, true, "hearth.1", "gorrak.1");
            yield return Boot();
            App.Services.Flow.Play("gorrak.1"); yield return null; yield return null;
            yield return At(StageIds.Battle);
            for (float until = Time.realtimeSinceStartup + 20; Time.realtimeSinceStartup < until && OnDisk(out _).Battle == null;) yield return null;
            Assert.IsNotNull(OnDisk(out _).Battle, "nobody asked, and it was not saved");
            Debug.Log($"CM SAVE by itself took {App.Flow.FrameMilliseconds:0.0} ms from the frame");
            App.Flow.SaveSoon();
            Debug.Log($"CM SAVE again took {App.Flow.FrameMilliseconds:0.0} ms from the frame");
            yield return Wait(2);
            float time = Sim.Time;
            App.Services.Flow.Leave(); yield return null; yield return null;
            Assert.AreEqual(StageIds.Title, App.StageId);
            Assert.GreaterOrEqual(OnDisk(out _).Battle.Now.Time, time);
            yield return Do(Bot.Until(() => StoryStages.TryGetTarget("title.continue", out _), 10, "go on"));
            Assert.IsTrue(Seen("The Long Road"), "the title says where he was");
            // Looking at the missions and coming back must not cost him the war.
            yield return Do(Bot.Play(StageIds.Title, 1, "missions"));
            yield return Do(Bot.Play(StageIds.Missions, 1, "back"));
            Assert.IsNotNull(OnDisk(out _).Battle);
            App.Services.Flow.Continue(); yield return null; yield return null;
            Assert.AreEqual(StageIds.Battle, App.StageId); Assert.GreaterOrEqual(Sim.Time, time);
            yield return Wait(1);
            App.Services.Flow.Restart(); yield return null; yield return null;
            yield return At(StageIds.Battle);
            Assert.Less(Sim.Time, 3); Assert.AreEqual("gorrak.1", Sim.Setup.MissionId);
            // Closed at the moment of the victory: the win is kept.
            SimDev.Win(Sim); yield return Wait(0.5f);
            SaveGame won = OnDisk(out _);
            Assert.IsTrue(won.Progress.HasWon("gorrak.1")); Assert.IsNull(won.Battle);
            Assert.IsFalse(App.Services.Flow.CanSave);
            Clean();
        }
    }
}
