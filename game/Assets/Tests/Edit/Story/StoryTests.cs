using System.Collections.Generic;
using System.Linq;
using CM.Contracts;
using CM.Core;
using CM.Story;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using Range = NUnit.Framework.RangeAttribute;

namespace CM.Tests.StoryTests
{
    public class StoryTests
    {
        StoryBot bot;
        IReadOnlyList<IStage> stages;
        HashSet<GameObject> before;

        [SetUp]
        public void Begin()
        {
            before = new HashSet<GameObject>(Roots());
            bot = new StoryBot();
            stages = StoryStages.Create();
        }

        [TearDown]
        public void End()
        {
            bot.Close();
            foreach (var go in Roots()) if (!before.Contains(go)) Object.DestroyImmediate(go);
        }

        static IEnumerable<GameObject> Roots() => UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
        IStage Stage(string id) => stages.First(x => x.Id == id);

        // ---------------------------------------------------------------- words

        /// Typed again from the messages of the owner. Only "X game" and "X name" have become the name of the game.
        [TestCase("screen.title", "the strongest Everbanner Gamer")]
        [TestCase("thought.0", "is this how everything's going to end")]
        [TestCase("thought.1", "damn Im dying and all I can think about is how I would have liked to play the latest Update of Everbanner")]
        [TestCase("thought.2", "I guess I will never have a girlfriend or contribute to society, but I dont regret a moment")]
        [TestCase("letters.1", "conditions met")]
        [TestCase("letters.2", "You have been selected to participate in the Everbanner Update")]
        [TestCase("goddess.owner", "Hero, please save our dear people and children, The humanity of this world and universe depend in you")]
        // His facts in normal speech, the wording he said yes to on 2026-12-25.
        [TestCase("g.level", "You are level 1, and you can control troops.")]
        [TestCase("g.dying", "This world is dying, and the people here need help.")]
        [TestCase("g.gods", "We gods cannot interfere directly. So we sent many \"players\" to save it.")]
        [TestCase("g.failed", "But everyone has failed.")]
        [TestCase("g.chosen", "And you have been selected, for your crazy skills in the game, to save it.")]
        [TestCase("g.gift", "As a present, please choose your gift.")]
        [TestCase("g.after", "You control the troops, and you watch from above.")]
        public void OwnerLinesExact(string id, string words)
        {
            string line = StoryText.Get(id);
            Assert.AreEqual(words.Length, line.Length);
            for (int i = 0; i < words.Length; i++) Assert.AreEqual(words[i], line[i], id + " letter " + i);
        }

        [Test]
        public void GiftsAreTheOwnersList()
        {
            var effects = new Dictionary<GiftKind, string>
            {
                { GiftKind.StormSovereign, "wind recharges 3 times faster and pushes twice as far" }, { GiftKind.HandsOfPlenty, "workers gather twice as fast" },
                { GiftKind.LegionsCall, "you start with 8 soldiers and 4 archers" }, { GiftKind.DivineBulwark, "buildings have 3 times the health and your hall shoots 3 times harder" },
                { GiftKind.AvatarOfWar, "a hero unit that grows with your level" }, { GiftKind.ChronoVeil, "all enemies move and attack 35% slower" },
                { GiftKind.OathOfRebirth, "fallen soldiers rise again at your hall, once each" }
            };
            Assert.AreEqual(7, GiftText.All.Count);
            foreach (var g in GiftText.All) Assert.AreEqual(effects[g.Kind] + ".", g.Effect.ToLowerInvariant());
        }

        // ---------------------------------------------------------------- the whole story

        [Test]
        public void StoryOrder()
        {
            CollectionAssert.AreEqual(StageIds.Story, stages.Select(x => x.Id));
            var seconds = new Dictionary<string, float>();
            foreach (IStage stage in stages)
            {
                Assert.IsTrue(bot.Play(stage), stage.Id + " did not end");
                seconds[stage.Id] = bot.Age;
                stage.Exit();
            }
            // Every line once, in the order of the scenes. g.first belongs to ReturnScene.
            CollectionAssert.AreEqual(new[]
            {
                "n.photo", "n.school", "n.sit", "n.years", "n.health", "n.escape", "n.strongest", "n.update", "n.drink", "n.chest",
                "thought.0", "thought.1", "thought.2", "letters.1", "letters.2",
                "g.wake", "g.level", "g.fading", "g.dying", "g.gods", "g.failed", "g.chosen", "goddess.owner",
                "g.gift", "g.own", "g.return", "g.race", "g.after", "g.heart", "g.won"
            }, bot.Audio.Said);
            foreach (string id in StoryText.AllIds.Where(x => x != "g.first" && x != "letters.3" && !x.StartsWith("screen.") && !x.StartsWith("r."))) CollectionAssert.Contains(bot.Audio.Said, id);
            foreach (string sound in bot.Audio.Played) CollectionAssert.Contains(SoundIds.All, sound);
            Assert.AreEqual(GiftKind.StormSovereign, bot.S.Run.Gift);
            Assert.AreEqual(Race.Hearthfolk, bot.S.Run.Race);
            Assert.IsTrue(bot.S.Settings.StorySeen);
            Debug.Log("CM STORY SECONDS " + string.Join(", ", seconds.Select(x => x.Key + " " + x.Value.ToString("0"))));
        }

        [Test]
        public void EverythingIsTakenAway()
        {
            foreach (IStage stage in stages) { Assert.IsTrue(bot.Play(stage), stage.Id); stage.Exit(); }
            StoryStages.Clear(bot.S);
            var left = Roots().Where(x => !before.Contains(x) && x.transform != bot.Rig.Root).Select(x => x.name).ToArray();
            CollectionAssert.IsEmpty(left);
        }

        /// S1 to S9: the place and the turn of the rig change only in a blink that the player asked for, or in full darkness between two places.
        [Test]
        public void CameraNeverMoves()
        {
            Vector3 at = default; Quaternion turn = default; int blinks = 0; var asked = new List<string>();
            float Time() => bot.Age;
            Vector3 head = bot.Rig.Head.localPosition; Quaternion headTurn = bot.Rig.Head.localRotation;
            float pressed = -9;
            bot.AfterTick = () =>
            {
                if (bot.Right.PinchHeld) pressed = Time();
                if (bot.Rig.Root.position != at || bot.Rig.Root.rotation != turn)
                {
                    Assert.AreEqual(blinks + 1, bot.Rig.Blinks, "moved without a blink in " + bot.Stage.Id);
                    Assert.Less(Time() - pressed, 0.5f, "a blink without the hand of the player in " + bot.Stage.Id + " at " + bot.Age);
                    asked.Add(bot.Stage.Id);
                }
                at = bot.Rig.Root.position; turn = bot.Rig.Root.rotation; blinks = bot.Rig.Blinks;
                Assert.AreEqual(head, bot.Rig.Head.localPosition); Assert.AreEqual(headTurn, bot.Rig.Head.localRotation);
                Assert.AreEqual(1, bot.Rig.Scale);
            };
            foreach (IStage stage in stages.Skip(1).Take(9))
            {
                // Entering a scene may move him, but only in the dark.
                Vector3 was = bot.Rig.Root.position;
                stage.Enter(bot.S);
                if (bot.Rig.Root.position != was && bot.Rig.Darkness < 1)
                    Assert.IsTrue(stage.Id == StageIds.Goddess, "moved in the light at the start of " + stage.Id);     // S8 has its own black veil
                stage.Exit();
                bot.Rig.Blink(was, bot.Rig.Root.eulerAngles.y, ViewLevel.Human);
                bot.Enter(stage);
                at = bot.Rig.Root.position; turn = bot.Rig.Root.rotation; blinks = bot.Rig.Blinks;
                stage.Exit();
                Assert.IsTrue(Watch(stage, () => { at = bot.Rig.Root.position; turn = bot.Rig.Root.rotation; blinks = bot.Rig.Blinks; }), stage.Id);
                stage.Exit();
            }
            CollectionAssert.AreEquivalent(new[] { StageIds.Room, StageIds.Drink }, asked);
        }

        bool Watch(IStage stage, System.Action entered)
        {
            var check = bot.AfterTick;
            bool first = true;
            bot.AfterTick = () => { if (first) { first = false; entered(); } check(); };
            bool ended = bot.Play(stage);
            bot.AfterTick = check;
            return ended;
        }

        // ---------------------------------------------------------------- single scenes

        [Test]
        public void DarkIsDark()
        {
            Assert.IsTrue(bot.Play(Stage(StageIds.HeartAttack)));
            Stage(StageIds.HeartAttack).Exit();
            bot.Audio.Said.Clear(); bot.Audio.Played.Clear();
            var dark = Stage(StageIds.Dark);
            bot.Enter(dark);
            float seconds = 0;
            while (!dark.Done && bot.Age < 60)
            {
                bot.Tick();
                Assert.IsNotNull(GameObject.Find("room.monitor"), "it gets dark while he thinks: the room is there");
                Assert.AreEqual(0, bot.Rig.Darkness, "the caption must be readable");
                seconds = bot.Age;
            }
            Assert.That(seconds, Is.InRange(17f, 32f));
            CollectionAssert.AreEqual(new[] { "thought.0", "thought.1", "thought.2" }, bot.Audio.Said);
            Assert.AreEqual("room.heart", bot.Audio.Played.Last(), "the last heartbeat");
            CollectionAssert.DoesNotContain(bot.Audio.Loops.Keys, "room.rain");
            dark.Exit();
            var seen = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude).Where(r => r.enabled && !before.Contains(r.transform.root.gameObject)).Select(r => r.name).ToArray();
            CollectionAssert.IsEmpty(seen, "after S6");
            Assert.AreEqual(CameraClearFlags.SolidColor, bot.Rig.Camera.clearFlags);
            Assert.AreEqual(Color.black, bot.Rig.Camera.backgroundColor);
            CollectionAssert.IsEmpty(bot.Audio.Loops.Keys, "a sound runs in the dark");
            Assert.AreEqual(0, bot.Rig.Darkness);
        }

        [Test]
        public void LettersShowTheExactWords()
        {
            var letters = Stage(StageIds.Letters);
            bot.Enter(letters);
            Assert.AreEqual(0, bot.Audio.Said.Count);
            bot.Run(13);
            var shown = Object.FindObjectsByType<TextMeshPro>(FindObjectsInactive.Exclude).Where(t => t.maxVisibleCharacters >= t.text.Length).Select(t => t.text).ToArray();
            CollectionAssert.AreEquivalent(new[] { "conditions met", "You have been selected to participate in the Everbanner Update", "Player Level 1. Loading world: Orrenhal..." }, shown);
            Assert.AreEqual("letters.tone", bot.Audio.Played[0]);
            CollectionAssert.Contains(bot.Audio.Played, "level.up", "the second sound");
            CollectionAssert.AreEqual(new[] { "letters.1", "letters.2" }, bot.Audio.Said);
            Assert.GreaterOrEqual(bot.Until(() => letters.Done, 20), 0);
        }

        [Test]
        public void HeartAttackInOrder()
        {
            Assert.IsTrue(bot.Play(Stage(StageIds.Drink)));
            Stage(StageIds.Drink).Exit();
            var heart = Stage(StageIds.HeartAttack);
            Vector3 at = bot.Rig.Root.position; Quaternion turn = bot.Rig.Root.rotation;
            bot.Audio.Played.Clear();
            bot.Enter(heart);
            Assert.AreEqual(at, bot.Rig.Root.position);
            Assert.Greater(bot.Until(() => bot.Audio.Played.Contains("room.heart"), 5), 1.8f);
            Assert.AreEqual(1, bot.Right.Pulses > 0 ? 1 : 0);
            Assert.Greater(bot.Until(() => bot.Audio.Played.Count(x => x == "room.heart") == 2, 5), 1.5f, "after the first beat there is nothing for a moment");
            Assert.IsTrue(bot.Until(() => heart.Done, 30) >= 0);
            Assert.AreEqual(at, bot.Rig.Root.position); Assert.AreEqual(turn, bot.Rig.Root.rotation);
            var played = bot.Audio.Played;
            CollectionAssert.Contains(played, "room.can"); CollectionAssert.Contains(played, "room.breath");
            Assert.AreEqual(2, played.Count(x => x == "room.fall"), "knees, then the floor");
            Assert.Greater(played.IndexOf("room.fall"), played.IndexOf("room.can"));
            Assert.AreEqual("room.fall", played.Last());
            Assert.AreEqual(0, bot.Rig.Darkness, "it gets dark in S6, not before");
            CollectionAssert.AreEqual(new[] { "n.chest" }, bot.Audio.Said);
            Assert.That(bot.Age, Is.InRange(9.5f, 13f));
            heart.Exit();
            Assert.IsNotNull(GameObject.Find("room.monitor"), "the room stays for S6");
            CollectionAssert.Contains(bot.Audio.Loops.Keys, "room.rain");
        }

        [Test]
        public void SixClicksAreTenYears()
        {
            var years = Stage(StageIds.TenYears);
            bot.Enter(years);
            for (int i = 0; i < 5; i++) Assert.IsTrue(bot.Click());
            bot.Run(4);
            CollectionAssert.DoesNotContain(bot.Audio.Said, "n.strongest");
            Assert.IsTrue(bot.Click());
            Assert.IsTrue(bot.Until(() => years.Done, 40) >= 0);
            CollectionAssert.AreEqual(new[] { "n.years", "n.health", "n.escape", "n.strongest" }, bot.Audio.Said);
            Assert.IsTrue(Object.FindObjectsByType<TextMeshPro>(FindObjectsInactive.Exclude).Any(t => t.text == "1"), "rank 1");
            Assert.IsTrue(Object.FindObjectsByType<TextMeshPro>(FindObjectsInactive.Exclude).Any(t => t.text == StoryText.Get("screen.title")), "his title");
            Assert.AreEqual(6, bot.Audio.Played.Count(x => x == "room.click"));
        }

        /// The slowest change of light in S2 is 0.8 s from one end to the other. No flicker, no flash.
        [Test]
        public void NoFlashInTheRoom()
        {
            var last = new Dictionary<Light, float>();
            bot.AfterTick = () =>
            {
                foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
                {
                    if (last.TryGetValue(l, out float was)) Assert.Less(Mathf.Abs(l.intensity - was) / StoryBot.Dt, 2.6f, l.name + " in " + bot.Stage.Id);
                    last[l] = l.intensity;
                }
            };
            foreach (string id in new[] { StageIds.Room, StageIds.TenYears, StageIds.Update }) { Assert.IsTrue(bot.Play(Stage(id)), id); Stage(id).Exit(); }
        }

        /// Without any hand these scenes go on by themselves. Getting up, the gift and the people stay his own decision.
        [Test]
        public void NobodyGetsStuck()
        {
            foreach (string id in new[] { StageIds.Room, StageIds.TenYears, StageIds.Update, StageIds.HeartAttack, StageIds.Dark, StageIds.Letters, StageIds.Goddess, StageIds.AboveTheWorld, StageIds.End })
            {
                bot.Enter(Stage(id));
                Assert.GreaterOrEqual(bot.Until(() => Stage(id).Done, 240), 0, id);
                Stage(id).Exit();
            }
            foreach (string id in new[] { StageIds.Fitting, StageIds.Drink, StageIds.Gifts, StageIds.Race })
            {
                bot.Enter(Stage(id));
                Assert.Less(bot.Until(() => Stage(id).Done, 120), 0, id + " must wait for him");
                Stage(id).Exit();
            }
        }

        /// Seated and tired: after a while any closing of the hand is enough to get the drink.
        [Test]
        public void DrinkWithAnyPinch()
        {
            var drink = Stage(StageIds.Drink);
            bot.Enter(drink);
            for (int i = 0; i < 12 && !drink.Done; i++) { bot.Run(14); bot.Right.PinchHeld = true; bot.Tick(); bot.Right.PinchHeld = false; bot.Tick(); }
            Assert.IsTrue(drink.Done);
        }

        [Test]
        public void EverythingAlsoWithTheRay()
        {
            var room = Stage(StageIds.Room);
            bot.Enter(room);
            Assert.IsTrue(bot.Point("room.photo", 0.5f)); Assert.IsTrue(bot.Point("room.letter", 0.5f)); Assert.IsTrue(bot.Point("room.desk", 0.6f));
            Assert.GreaterOrEqual(bot.Until(() => room.Done, 20), 0);
            Assert.Less(bot.Age, 80);
            room.Exit();
            var gifts = Stage(StageIds.Gifts);
            bot.Enter(gifts);
            Assert.IsTrue(bot.Point("gift.5", 1.7f));
            Assert.GreaterOrEqual(bot.Until(() => gifts.Done, 60), 0);
            Assert.AreEqual(GiftKind.AvatarOfWar, bot.S.Run.Gift);
        }

        [Test]
        public void PhotoGoesBackSlowly()
        {
            var room = Stage(StageIds.Room);
            bot.Enter(room);
            Vector3 home = default;
            bot.Until(() => StoryStages.TryGetTarget("room.photo", out home), 20);
            bot.HandTo(home); bot.Tick();
            bot.Right.PinchHeld = true; bot.Tick();
            for (int i = 0; i < 20; i++) { bot.HandTo(home + Vector3.back * 0.02f * i); bot.Tick(); }
            StoryStages.TryGetTarget("room.photo", out Vector3 away);
            Assert.Greater(Vector3.Distance(home, away), 0.3f);
            bot.Right.PinchHeld = false; bot.Tick(); bot.Rest(); bot.Tick();
            StoryStages.TryGetTarget("room.photo", out Vector3 soon);
            Assert.Greater(Vector3.Distance(home, soon), 0.2f, "it jumped back");
            bot.Run(1.6f);
            StoryStages.TryGetTarget("room.photo", out Vector3 end);
            Assert.Less(Vector3.Distance(home, end), 0.001f);
        }

        /// Every mesh that the story builds has the channel for "moves in the wind", with zeros. Without it the shaders move it like a tree.
        [Test]
        public void OwnMeshesDoNotMoveInTheWind()
        {
            int seen = 0;
            foreach (string id in new[] { StageIds.Fitting, StageIds.TenYears, StageIds.Gifts, StageIds.Race })
            {
                bot.Enter(Stage(id)); bot.Run(8);
                foreach (var f in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
                {
                    var r = f.GetComponent<MeshRenderer>();
                    if (r == null || r.sharedMaterial == null || !r.sharedMaterial.name.StartsWith("Story") || r.sharedMaterial.name == "Story picture" || f.sharedMesh.vertexCount == 0) continue;
                    var wind = new List<Vector4>();
                    f.sharedMesh.GetUVs(3, wind);
                    Assert.AreEqual(f.sharedMesh.vertexCount, wind.Count, f.name);
                    Assert.IsTrue(wind.All(x => x == Vector4.zero), f.name);
                    seen++;
                }
                Stage(id).Exit();
            }
            Assert.Greater(seen, 10);
        }

        // ---------------------------------------------------------------- shrine

        [Test]
        public void EachGiftCanBeTaken([Range(1, 7)] int gift)
        {
            var stage = Stage(StageIds.Gifts);
            Assert.IsTrue(bot.Play(stage, gift));
            Assert.AreEqual((GiftKind)gift, bot.S.Run.Gift);
            CollectionAssert.AreEqual(new[] { "g.gift", "g.own", "g.return" }, bot.Audio.Said);
            Assert.AreEqual(2, bot.Audio.Played.Count(x => x == "room.heart"), "the ring beats twice");
        }

        [Test]
        public void LettingGoCancelsTheGift()
        {
            var stage = Stage(StageIds.Gifts);
            bot.Enter(stage);
            Assert.IsTrue(bot.Take("gift.3", 1.2f));
            bot.Run(3);
            Assert.AreEqual(GiftKind.None, bot.S.Run.Gift);
            Assert.IsTrue(bot.Take("gift.6", 1.6f));
            bot.Until(() => stage.Done, 60);
            Assert.AreEqual(GiftKind.ChronoVeil, bot.S.Run.Gift);
        }

        /// Every demonstration runs to its end without an error and lasts about four seconds.
        [Test]
        public void DemonstrationsRun([Range(1, 7)] int gift)
        {
            var stage = Stage(StageIds.Gifts);
            bot.Enter(stage);
            Assert.IsTrue(bot.Take("gift." + gift, 0.1f));
            Assert.IsNotNull(GameObject.Find("Demonstration"));
            float seconds = bot.Until(() => GameObject.Find("Demonstration") == null, 12);
            Assert.Greater(seconds, 3); Assert.Less(seconds, 7.5f);
        }

        /// Each banner can be taken with one second of the hand, and leads to the first mission of its people.
        [Test]
        public void EachPeopleCanBeTaken([Values] Race race)
        {
            var stage = Stage(StageIds.Race);
            bot.Enter(stage);
            string id = "race." + race.ToString().ToLowerInvariant();
            Assert.IsTrue(bot.Take(id, 0.6f), id);
            bot.Run(1);
            Assert.IsFalse(stage.Done, "letting go early takes nothing");
            Assert.AreEqual(0, Object.FindObjectsByType<TextMeshPro>(FindObjectsInactive.Exclude).Count(t => t.text == "later"));
            foreach (RaceInfo r in RaceText.All)
                foreach (string words in new[] { r.Name, r.Kind, r.Campaign })
                    Assert.AreEqual(1, Object.FindObjectsByType<TextMeshPro>(FindObjectsInactive.Exclude).Count(t => t.text == words), words);
            Assert.IsTrue(bot.Take(id, 1.2f));
            Assert.GreaterOrEqual(bot.Until(() => stage.Done, 10), 0);
            Assert.AreEqual(race, bot.S.Run.Race);
            Assert.AreEqual(Peoples.MissionId(race, 1), bot.S.Run.MissionId);
            Assert.AreEqual(0, bot.Audio.Played.Count(x => x == "ui.refuse"));
        }

        [Test]
        public void FirstOrderIsFollowed()
        {
            var stage = Stage(StageIds.Goddess);
            bot.Enter(stage);
            bot.Until(() => bot.Audio.Said.Contains("g.level"), 60);
            bot.Run(6);
            var soldiers = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude).Where(t => t.name == "unit.swordsman" && t.parent.name == "Shrine" && Vector3.Distance(t.position, new Vector3(36, 0, 110)) < 9).ToArray();
            Assert.GreaterOrEqual(soldiers.Length, 6);
            Vector3 Mean() => soldiers.Aggregate(Vector3.zero, (a, t) => a + t.position) / soldiers.Length;
            Vector3 from = Mean();
            bot.DrawLine(new Vector2(37, 110), new Vector2(48, 119));
            bot.Run(12);
            Vector3 to = Mean();
            Assert.Greater(Vector3.Distance(from, to), 6, "they did not walk");
            Assert.Less(Vector2.Distance(new Vector2(to.x, to.z), new Vector2(48, 119)), 4);
            CollectionAssert.Contains(bot.Audio.Played, "unit.job");
        }

        [Test]
        public void AboveTheSameValley()
        {
            var above = Stage(StageIds.AboveTheWorld);
            bot.Enter(above);
            Assert.AreEqual(ViewLevel.Human, bot.Rig.Level);
            Assert.GreaterOrEqual(bot.Until(() => bot.Rig.Level == ViewLevel.Command, 20), 0);
            Assert.AreEqual("hearthmere", ((FakeWorld)bot.S.World).Shown);
            Assert.IsTrue(bot.Take("above.village"));
            Assert.GreaterOrEqual(bot.Until(() => above.Done, 10), 0);
            above.Exit();
            Assert.AreEqual("hearthmere", ((FakeWorld)bot.S.World).Shown, "the battle begins in the same valley");
            Assert.AreEqual(ViewLevel.Command, bot.Rig.Level);
            Assert.IsNotNull(GameObject.Find("Shrine"), "the shrine stays");
            Assert.AreEqual(0, Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude).Count(t => t.name.StartsWith("unit.")), "the battle shows its own people");
        }

        [Test]
        public void EndShowsTheNumbers()
        {
            var end = Stage(StageIds.End);
            bot.S.Run.Life = 3; bot.S.Run.Gift = GiftKind.ChronoVeil;
            StoryStages.Result = new MissionNumbers { Seconds = 1031, Lives = 3, Level = 4, RaidersBeaten = 41 };
            bot.Enter(end);
            Vector3 p = default;
            Assert.GreaterOrEqual(bot.Until(() => StoryStages.TryGetTarget("end.rest", out p), 60), 0);
            var texts = Object.FindObjectsByType<TextMeshPro>(FindObjectsInactive.Exclude).Select(t => t.text).ToArray();
            foreach (string t in new[] { "17:11", "3", "4", "41", "Chrono Veil", "VICTORY", "Enemies defeated" }) CollectionAssert.Contains(texts, t);
            Assert.AreEqual(1, ((FakeWorld)bot.S.World).ColourWaves);
            CollectionAssert.Contains(bot.Audio.Said, "g.won");
        }

        // ---------------------------------------------------------------- skipping

        [Test]
        public void SkipOnlyWhatWasSeen()
        {
            var room = Stage(StageIds.Room);
            bot.Enter(room);
            bot.Run(1); bot.Hands.SkipHeld = true; bot.Run(1);
            Assert.IsFalse(room.Done, "the first time nothing is skipped");
            bot.Hands.SkipHeld = false; bot.S.Settings.StorySeen = true;
            bot.Run(0.5f); bot.Hands.SkipHeld = true; bot.Run(0.5f);
            Assert.IsTrue(room.Done);
            room.Exit();
            // Still held: the next scene is not skipped with the same press.
            var years = Stage(StageIds.TenYears);
            bot.Enter(years); bot.Run(1);
            Assert.IsFalse(years.Done);
        }

        [Test]
        public void EverySkipLeavesTheNextSceneComplete()
        {
            bot.S.Settings.StorySeen = true;
            foreach (IStage stage in stages.Skip(1))
            {
                bot.Enter(stage);
                bot.Hands.SkipHeld = false; bot.Run(0.4f);
                bot.Hands.SkipHeld = true; bot.Run(0.2f); bot.Hands.SkipHeld = false;
                if (stage.Id == StageIds.Gifts)
                {
                    Assert.IsFalse(stage.Done, "the gift must be chosen");
                    Assert.IsTrue(bot.Take("gift.2", 1.7f, 2), "the choice is there at once");
                    bot.Until(() => stage.Done, 60);
                }
                if (stage.Id == StageIds.Race)
                {
                    Assert.IsFalse(stage.Done, "the people must be chosen");
                    Assert.IsTrue(bot.Take("race.hearthfolk", 1.2f, 2), "the choice is there at once");
                    bot.Until(() => stage.Done, 60);
                }
                Assert.IsTrue(stage.Done, stage.Id);
                stage.Exit();
            }
            Assert.AreEqual(GiftKind.HandsOfPlenty, bot.S.Run.Gift);
        }

        [Test]
        public void EverySceneCanStartAlone([Values("S0", "S1", "S2", "S3", "S4", "S5", "S6", "S7", "S8", "S9", "S10", "S11", "S13")] string id)
        {
            Assert.IsTrue(bot.Play(Stage(id)), id);
        }

        // ---------------------------------------------------------------- return by death

        [Test]
        public void ReturnTakesTheChosenAnchor([Range(1, 3)] int number)
        {
            int mask = bot.Rig.Camera.cullingMask;
            var scene = new ReturnScene(3, 1);
            bot.Enter(scene);
            Vector3 at = bot.Rig.Root.position;
            Assert.IsTrue(bot.Take("anchor." + number, 0.6f, 20));
            Assert.GreaterOrEqual(bot.Until(() => scene.Done, 5), 0);
            Assert.AreEqual(number - 1, scene.Chosen);
            Assert.LessOrEqual(scene.SecondsWithoutChoice, 11, "12 s at most from the fall to being back");
            Assert.AreEqual(at, bot.Rig.Root.position);
            CollectionAssert.AreEqual(new[] { "letters.1" }, bot.Audio.Said);
            scene.Exit();
            CollectionAssert.AreEqual(new[] { "letters.1", "g.first" }, bot.Audio.Said);
            Assert.AreEqual(mask, bot.Rig.Camera.cullingMask);
            Assert.AreEqual(0, bot.Rig.Darkness);
            CollectionAssert.Contains(bot.Audio.Played, "letters.tone");
        }

        [Test]
        public void ThirdDeathIsShort()
        {
            var scene = new ReturnScene(2, 3);
            bot.Enter(scene);
            Assert.IsTrue(bot.Take("anchor.1", 0.5f, 20));
            Assert.GreaterOrEqual(bot.Until(() => scene.Done, 5), 0);
            Assert.LessOrEqual(scene.SecondsWithoutChoice, 5.4f, "6 s from the third death on");
            scene.Exit();
            CollectionAssert.AreEqual(new[] { "letters.1" }, bot.Audio.Said, "she says it only once");
        }

        [Test]
        public void ReturnWithRealAnchors()
        {
            ISim sim = SimFactory.Create(new MatchSetup());
            for (int i = 0; i < 40; i++) sim.Step();
            var scene = new ReturnScene(1, 1) { Moments = new[] { sim.Copy() }, Hall = new Vector3(60, 3, 60) };
            bot.Rig.Blink(new Vector3(66, 0, 26), 0, ViewLevel.Command);
            bot.Enter(scene);
            Assert.GreaterOrEqual(bot.Until(() => scene.Done, 90), 0, "nobody stays in the dark for ever");
            Assert.AreEqual(0, scene.Chosen);
            scene.Exit();
        }
    }
}
