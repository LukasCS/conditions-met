// The scenes between the missions with fake hands: title, choice of the mission, evening, arrival, victory (package 26).
using System.Collections.Generic;
using System.Linq;
using CM.Contracts;
using CM.Core;
using CM.Story;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace CM.Tests.StoryTests
{
    public class CampaignSceneTests
    {
        StoryBot bot;
        IReadOnlyList<IStage> stages, later;
        HashSet<GameObject> before;

        [SetUp]
        public void Begin()
        {
            before = new HashSet<GameObject>(Roots());
            bot = new StoryBot();
            stages = StoryStages.Create();
            later = StoryStages.CreateLater();
        }

        [TearDown]
        public void End()
        {
            bot.Close();
            foreach (var go in Roots()) if (!before.Contains(go)) Object.DestroyImmediate(go);
        }

        static IEnumerable<GameObject> Roots() => UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
        IStage Stage(string id) => stages.Concat(later).First(x => x.Id == id);
        CampaignProgress Progress => bot.S.Flow.Progress;
        FakeWorld World => (FakeWorld)bot.S.World;
        static string[] Words() => Object.FindObjectsByType<TextMeshPro>(FindObjectsInactive.Exclude).Select(t => t.text).ToArray();
        void Missions(string id) { bot.S.Run.MissionId = id; bot.S.Run.Race = MissionBook.Of(id).Race; }

        // ---------------------------------------------------------------- words

        [Test]
        public void EverySentenceIsThereAndShort()
        {
            foreach (string id in CampaignText.AllIds)
            {
                string words = GameText.Get(id);
                Assert.Less(words.Length, 95, id);
                Assert.IsFalse(words.Any(c => c > 126), id + " has a letter that the font may not have");
                Assert.IsTrue(id.StartsWith("c.") || id.StartsWith("t."), id);
            }
            foreach (MissionData m in MissionBook.All)
            {
                if (m.Id != "hearth.1") Assert.IsTrue(GameText.Has("c.won." + m.Id), m.Id);
                if (m.Number == 2) Assert.IsTrue(GameText.Has("c.next." + m.Id), m.Id);
                Assert.IsTrue(GameText.Has(m.NameId) && GameText.Has(m.IntroId), m.Id);
            }
        }

        // ---------------------------------------------------------------- title

        [TestCase("continue", Wish.Continue)] [TestCase("missions", Wish.Missions)] [TestCase("begin", Wish.Begin)] [TestCase("settings", Wish.Settings)] [TestCase("quit", Wish.Quit)]
        public void TitleGivesEachWish(string stone, Wish wish)
        {
            StoryStages.Title = new TitleInfo { StoryDone = true, CanContinue = true, Where = "The White Pass, 3:20, life 2" };
            Assert.IsTrue(bot.Play(Stage(StageIds.Title), 1, stone));
            Assert.AreEqual(wish, StoryStages.Choice.Wish);
            Assert.AreEqual(1, bot.Rig.Darkness, "the next scene begins in the dark");
        }

        [Test]
        public void TitleGivesNothingAwayBeforeTheStoryIsDone()
        {
            StoryStages.Title = new TitleInfo { CanContinue = true, Note = "A note." };
            var title = Stage(StageIds.Title);
            bot.Enter(title); bot.Run(2);
            Assert.AreEqual("", World.Shown); Assert.IsNull(GameObject.Find("Shrine"));
            CollectionAssert.AreEquivalent(new[] { "title.continue", "title.begin", "title.settings", "title.quit" }, StoryStages.Targets());
            CollectionAssert.Contains(Words(), "Conditions Met"); CollectionAssert.Contains(Words(), "A note.");
            // "Begin again" is not taken by a short pinch.
            Assert.IsTrue(bot.Take("title.begin", 0.8f)); bot.Run(1);
            Assert.IsFalse(title.Done);
            title.Exit();
            StoryStages.Title = new TitleInfo();
            bot.Enter(title); bot.Run(2);
            CollectionAssert.AreEquivalent(new[] { "title.begin", "title.settings", "title.quit" }, StoryStages.Targets());
        }

        /// A choice waits for him, and the button for skipping does not choose.
        [Test]
        public void ChoicesWait()
        {
            bot.S.Settings.StorySeen = true;
            StoryStages.Title = new TitleInfo { StoryDone = true, CanContinue = true };
            foreach (string id in new[] { StageIds.Title, StageIds.Missions, StageIds.Between })
            {
                var stage = Stage(id);
                bot.Enter(stage); bot.Run(2);
                bot.Hands.SkipHeld = true; bot.Run(1); bot.Hands.SkipHeld = false; bot.Run(60);
                Assert.IsFalse(stage.Done, id); Assert.AreEqual(Wish.None, StoryStages.Choice.Wish);
                stage.Exit();
            }
        }

        // ---------------------------------------------------------------- choice of the mission

        [Test]
        public void EveryMissionThatIsOpenCanBeChosen()
        {
            foreach (Race race in Peoples.All) Progress.AddWin(Peoples.MissionId(race, 1), 1, 100);
            var stage = Stage(StageIds.Missions);
            foreach (MissionData m in MissionBook.All)
            {
                Assert.IsTrue(bot.Play(stage, 1, m.Id), m.Id);
                Assert.AreEqual((Wish.Play, m.Id), (StoryStages.Choice.Wish, StoryStages.Choice.MissionId));
                stage.Exit();
            }
        }

        [Test]
        public void ClosedAndLaterMissionsAreRefused()
        {
            Progress.AddWin("hearth.1", 3, 100);
            var stage = Stage(StageIds.Missions);
            bot.Enter(stage);
            Assert.IsTrue(bot.Take("campaign.everbanner", 1)); Assert.IsFalse(stage.Done);
            Assert.AreEqual(1, bot.Audio.Played.Count(x => x == "ui.refuse"), "the last campaign comes later");
            Assert.IsTrue(bot.Take("campaign.liraen", 0.9f));
            Assert.IsTrue(bot.Take("mission.liraen.2", 1)); bot.Run(1);
            Assert.IsTrue(bot.Take("mission.later.3", 1)); bot.Run(1);
            Assert.IsFalse(stage.Done); Assert.AreEqual(3, bot.Audio.Played.Count(x => x == "ui.refuse"));
            CollectionAssert.Contains(Words(), GameText.Get("t.locked")); Assert.AreEqual(4, Words().Count(x => x == "later"));
            // Back to the banners, and then the campaign where the first mission is won.
            Assert.IsTrue(bot.Take("mission.back", 0.5f));
            Assert.IsTrue(bot.Take("campaign.hearth", 0.9f));
            bot.Until(() => StoryStages.Targets().Contains("mission.hearth.2"), 10);
            CollectionAssert.Contains(Words(), "won, life 3"); CollectionAssert.Contains(Words(), "open");
            Assert.IsTrue(bot.Take("mission.back", 0.5f));
            Assert.IsTrue(bot.Take("mission.back", 0.5f));
            Assert.GreaterOrEqual(bot.Until(() => stage.Done, 10), 0);
            Assert.AreEqual(Wish.Title, StoryStages.Choice.Wish);
        }

        // ---------------------------------------------------------------- the evening after

        [Test]
        public void EveningOffersTheNextMission()
        {
            var stage = Stage(StageIds.Between);
            foreach (Race race in Peoples.All)
            {
                string first = Peoples.MissionId(race, 1), second = Peoples.MissionId(race, 2);
                Missions(first); Progress.AddWin(first, 1, 100);
                bot.Audio.Said.Clear();
                Assert.IsTrue(bot.Play(stage, 1, "next"), first);
                Assert.AreEqual((Wish.Play, second), (StoryStages.Choice.Wish, StoryStages.Choice.MissionId));
                CollectionAssert.AreEqual(new[] { "c.next." + second }, bot.Audio.Said);
                stage.Exit();
                Missions(second); Progress.AddWin(second, 1, 100);
                bot.Audio.Said.Clear();
                bot.Enter(stage); bot.Run(2);
                CollectionAssert.AreEquivalent(new[] { "between.missions", "between.rest" }, StoryStages.Targets());
                CollectionAssert.AreEqual(new[] { race == Peoples.All.Last() ? "c.all" : "c.road" }, bot.Audio.Said);
                stage.Exit();
            }
            Assert.IsTrue(bot.Play(stage, 1, "rest")); Assert.AreEqual(Wish.Quit, StoryStages.Choice.Wish);
        }

        // ---------------------------------------------------------------- arrival and victory

        [Test]
        public void ArrivalShowsTheLandAndItsName()
        {
            var stage = Stage(StoryStages.Arrive);
            foreach (MissionData m in MissionBook.All)
            {
                Missions(m.Id);
                bot.Audio.Said.Clear();
                bot.Enter(stage); bot.Run(1.5f);
                Assert.AreEqual(m.ValleyId, World.Shown); Assert.AreEqual(m.Weather, World.Weather); Assert.AreEqual(m.Hour, World.Day, 0.01f);
                Assert.AreEqual(ViewLevel.Command, bot.Rig.Level);
                CollectionAssert.Contains(Words(), GameText.Get(m.NameId)); CollectionAssert.Contains(Words(), GameText.Get(m.IntroId));
                Assert.GreaterOrEqual(bot.Until(() => stage.Done, 30), 0, m.Id);
                Assert.Less(bot.Age, 14, "nobody waits long for a war he has chosen");
                CollectionAssert.AreEqual(m.HasHall ? new string[0] : new[] { "c.nohall" }, bot.Audio.Said);
                stage.Exit();
                Assert.AreEqual(0, bot.Rig.Darkness);
                Assert.AreEqual(m.ValleyId == "hearthmere", StoryStages.ShrineStands, m.Id);
                Assert.AreEqual(0, Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude).Count(t => t.name.StartsWith("unit.")), "the war shows its own people");
            }
        }

        /// The shrine leaves its grey behind. At the edge of the glass that grey would lie over the village of the player before the war has begun.
        [Test]
        public void TheGreyOfTheShrineStaysThere()
        {
            Missions("gorrak.1");
            World.Fading = 0.6f;
            var stage = Stage(StoryStages.Arrive);
            bot.Enter(stage); bot.Run(0.5f);
            Assert.AreEqual(0, World.Fading);
            stage.Exit();
        }

        [Test]
        public void HousesOfTheGorrakArriveOnTheirBeasts()
        {
            Missions("gorrak.1");
            ISim sim = SimFactory.Create(new MatchSetup { MissionId = "gorrak.1", Race = Race.Gorrak });
            int want = sim.Buildings.Count(b => Rules.Of(b.Kind).Walk == BuildingWalk.Always);
            Assert.Greater(want, 0);
            var stage = Stage(StoryStages.Arrive);
            bot.Enter(stage); bot.Run(0.5f);
            Assert.AreEqual(want, Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude).Count(t => t.name.StartsWith("beast.giant")));
            stage.Exit();
        }

        [Test]
        public void APinchGoesOnAtOnce()
        {
            Missions("dorrim.1");
            var stage = Stage(StoryStages.Arrive);
            bot.Enter(stage); bot.Run(1.5f);
            bot.Right.PinchHeld = true; bot.Tick(); bot.Right.PinchHeld = false;
            Assert.Less(bot.Until(() => stage.Done, 10), 1.5f);
            Assert.IsTrue(stage.Done);
        }

        /// From the banner at the shrine: the same words as before the first valley, then the land of the people, and his heart in its Hall.
        [Test]
        public void ArrivalAfterTheStory()
        {
            Assert.IsTrue(bot.Play(Stage(StageIds.Race), 1, "gorrak")); Stage(StageIds.Race).Exit();
            bot.Audio.Said.Clear();
            StoryStages.FromStory = true;
            var stage = Stage(StoryStages.Arrive);
            Assert.IsTrue(bot.Play(stage)); stage.Exit();
            CollectionAssert.AreEqual(new[] { "g.after", "g.heart" }, bot.Audio.Said);
            Assert.AreEqual(3, bot.Audio.Played.Count(x => x == "room.heart"));
            Assert.AreEqual(MissionBook.Of("gorrak.1").ValleyId, World.Shown);
            Assert.IsNull(GameObject.Find("Shrine"), "the shrine stands only in the first valley");
            Assert.IsTrue(bot.S.Settings.StorySeen);
        }

        [Test]
        public void SkippingTheArrivalStillMakesTheLand()
        {
            bot.S.Settings.StorySeen = true;
            Assert.IsTrue(bot.Play(Stage(StageIds.Race), 1, "liraen")); Stage(StageIds.Race).Exit();
            StoryStages.FromStory = true;
            var stage = Stage(StoryStages.Arrive);
            bot.Enter(stage); bot.Run(0.4f); bot.Hands.SkipHeld = true; bot.Run(0.2f); bot.Hands.SkipHeld = false;
            Assert.IsTrue(stage.Done); stage.Exit();
            Assert.AreEqual(MissionBook.Of("liraen.1").ValleyId, World.Shown); Assert.AreEqual(ViewLevel.Command, bot.Rig.Level); Assert.AreEqual(0, bot.Rig.Darkness);
        }

        [Test]
        public void VictoryShowsTheNumbersAndSheSpeaks()
        {
            var stage = Stage(StoryStages.Won);
            foreach (MissionData m in MissionBook.All.Where(x => x.Id != "hearth.1"))
            {
                Missions(m.Id);
                bot.S.Run.Gift = GiftKind.OathOfRebirth;
                StoryStages.Result = new MissionNumbers { Seconds = 754, Lives = 2, Level = 4, RaidersBeaten = 37 };
                bot.Audio.Said.Clear();
                int waves = World.ColourWaves;
                bot.Rig.Blink(new Vector3(66, 0, 26), 0, ViewLevel.Command);
                bot.Enter(stage);
                Assert.GreaterOrEqual(bot.Until(() => StoryStages.TryGetTarget("won.on", out _), 30), 0, m.Id);
                bot.Run(1);
                foreach (string w in new[] { GameText.Get(m.NameId), "12:34", "37", "4", GiftText.Of(GiftKind.OathOfRebirth).Name }) CollectionAssert.Contains(Words(), w);
                CollectionAssert.AreEqual(new[] { "c.won." + m.Id }, bot.Audio.Said); Assert.AreEqual(waves + 1, World.ColourWaves);
                Assert.IsTrue(bot.Take("won.on", 0.6f)); Assert.GreaterOrEqual(bot.Until(() => stage.Done, 10), 0);
                stage.Exit();
            }
        }

        // ---------------------------------------------------------------- everything

        [Test]
        public void EverySceneStartsAfterEveryOther()
        {
            StoryStages.Title = new TitleInfo { StoryDone = true, CanContinue = true };
            Missions("dorrim.1");
            string[] first = { StageIds.Room, StageIds.Dark, StageIds.Letters, StageIds.Goddess, StageIds.Race, StageIds.Title, StageIds.Missions, StageIds.Between, StoryStages.Arrive, StoryStages.Won };
            foreach (string a in first)
                foreach (IStage b in later)
                {
                    bot.Enter(Stage(a)); bot.Run(0.5f); Stage(a).Exit();
                    StoryStages.Result = null;
                    bot.Enter(b); bot.Run(1.5f);
                    Assert.Less(bot.Rig.Darkness, 0.05f, b.Id + " stays dark after " + a);
                    Assert.IsNull(GameObject.Find("room.monitor"), b.Id + " after " + a);
                    b.Exit();
                }
        }

        [Test]
        public void NothingIsLeft()
        {
            StoryStages.Title = new TitleInfo { StoryDone = true, CanContinue = true };
            Missions("liraen.1"); Progress.AddWin("liraen.1", 1, 1);
            foreach (var (id, choice) in new[] { (StageIds.Title, "missions"), (StageIds.Missions, "liraen.2"), (StoryStages.Arrive, ""), (StoryStages.Won, ""), (StageIds.Between, "next") })
            {
                Assert.IsTrue(bot.Play(Stage(id), 1, choice), id); Stage(id).Exit();
            }
            StoryStages.Clear(bot.S);
            CollectionAssert.IsEmpty(Roots().Where(x => !before.Contains(x) && x.transform != bot.Rig.Root).Select(x => x.name));
            foreach (string sound in bot.Audio.Played) CollectionAssert.Contains(SoundIds.All, sound);
        }
    }
}
