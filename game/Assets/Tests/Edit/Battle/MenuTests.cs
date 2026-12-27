// The menu in the war, what a mission says, the lessons after a save, and the raiders who run away after the victory.
using System.Linq;
using CM.Battle;
using CM.Contracts;
using CM.Core;
using NUnit.Framework;
using UnityEngine;

namespace CM.Tests.BattleTests
{
    public class MenuTests
    {
        BattleDriver d;
        [TearDown] public void End() { d?.Dispose(); d = null; }
        void Begin(string mission = "hearth.1", int life = 2) { d = new BattleDriver(life: life, mission: mission); d.Frames(5); d.Seen.Clear(); }
        FakeFlow Flow => (FakeFlow)d.S.Flow;

        void Menu() { d.Hands.MenuDown = true; d.Frames(1); d.Frames(12); }

        void Touch(string name, float along = 0)
        {
            Assert.IsTrue(d.Stage.Menu.Find(name, out Vector3 at, along), name + " is not in the menu");
            d.Point(d.Right, at); d.Right.PinchPoint = d.Eyes; d.Frames(1); d.Down(d.Right); d.Frames(1); d.Up(d.Right); d.Frames(1);
        }

        [Test]
        public void TheWarStandsStillWhileTheMenuIsOpen()
        {
            Begin();
            int tick = d.Sim.Tick; Menu();
            Assert.IsTrue(d.Stage.MenuOpen);
            d.Seconds(2);
            Assert.LessOrEqual(d.Sim.Tick - tick, 1);
            tick = d.Sim.Tick;
            Touch("Go on"); Assert.IsFalse(d.Stage.MenuOpen);
            d.Seconds(1);
            Assert.Greater(d.Sim.Tick, tick + 15);
            Menu(); Assert.IsTrue(d.Stage.MenuOpen); d.Hands.MenuDown = true; d.Frames(1); Assert.IsFalse(d.Stage.MenuOpen, "the same button closes it");
        }

        [Test]
        public void HandsDoNothingElseInTheMenu()
        {
            Begin();
            UnitState v = d.First(UnitKind.Villager);
            d.Point(d.Right, d.World(v.Pos) + Vector3.up * 0.9f); d.Frames(1); d.Down(d.Right); d.Frames(8);
            Assert.AreEqual(Activity.Held, d.Unit(v.Id).Activity);
            Menu();
            Assert.AreEqual(CommandType.Drop, d.Stage.LastCommand.Type, "the menu puts back what the hand holds");
            d.Up(d.Right); d.Frames(2); d.Seen.Clear(); Command before = d.Stage.LastCommand;
            d.Point(d.Right, d.World(d.Hall)); d.Down(d.Right); d.Hands.Wind = Vector3.right; d.Frames(2); d.Up(d.Right); d.Frames(2);
            Assert.AreSame(before, d.Stage.LastCommand);
            Assert.IsFalse(d.Stage.Panel.IsOpen);
        }

        [Test]
        public void SavesAndAsksTwiceBeforeItLeaves()
        {
            Begin(); Menu();
            Touch("Save");
            CollectionAssert.AreEqual(new[] { "save" }, Flow.Calls);
            Assert.AreEqual("Saved", d.Stage.Menu.Note);
            Assert.Contains("menu.save", d.Audio.Played);
            Flow.CanSave = false; Touch("Save");
            Assert.AreEqual("It could not be saved", d.Stage.Menu.Note);
            Flow.Calls.Clear();
            Touch("Begin again"); Touch("Leave");
            Assert.IsEmpty(Flow.Calls, "one touch is not enough, and two different lines are not twice the same");
            Touch("Leave");
            CollectionAssert.AreEqual(new[] { "leave" }, Flow.Calls);
            Assert.IsFalse(d.Stage.MenuOpen);
            Menu(); Touch("Begin again"); d.Seconds(5); Touch("Begin again");
            Assert.AreEqual(1, Flow.Calls.Count, "after some seconds it asks again");
            Touch("Begin again");
            Assert.AreEqual("restart", Flow.Calls.Last());
        }

        [Test]
        public void SettingsAreChangedAndKept()
        {
            Begin(); Menu(); Touch("Settings");
            GameSettings g = d.S.Settings;
            Assert.IsTrue(d.Stage.Menu.InSettings);
            Touch("Music", 0.004f); Assert.Less(g.MusicVolume, 0.05f);
            Touch("Music", 0.108f); Assert.Greater(g.MusicVolume, 0.95f);
            Assert.AreEqual(2, Flow.Calls.Count(c => c == "settings"));
            bool seated = g.Seated; Touch("Seated"); Assert.AreNotEqual(seated, g.Seated);
            int turn = g.SnapDegrees; Touch("Turn by"); Assert.AreNotEqual(turn, g.SnapDegrees);
            for (int i = 0; i < 4; i++) { Touch("Turn by"); Assert.That(g.SnapDegrees, Is.InRange(15, 60)); }
            Touch("Land height", 0.108f); Assert.AreEqual(0.4f, g.LandHeightOffset, 0.02f);
            Assert.AreEqual("+40 cm", d.Stage.Menu.ValueOf("Land height"));
            Touch("Back"); Assert.IsFalse(d.Stage.Menu.InSettings);
            // Pull a slider: it follows the hand and says it once.
            Touch("Settings"); Flow.Calls.Clear();
            d.Stage.Menu.Find("Sound", out Vector3 a, 0.02f); d.Stage.Menu.Find("Sound", out Vector3 b, 0.09f);
            d.Point(d.Right, a); d.Right.PinchPoint = d.Eyes; d.Frames(1); d.Down(d.Right); d.Frames(1); float low = g.Volume;
            d.Point(d.Right, b); d.Right.PinchPoint = d.Eyes; d.Frames(3); Assert.Greater(g.Volume, low + 0.4f); Assert.IsEmpty(Flow.Calls);
            d.Up(d.Right); d.Frames(1); Assert.AreEqual(1, Flow.Calls.Count);
        }

        [Test]
        public void WithoutAFlowTheMenuHasNoSave()
        {
            Begin(); d.S.Flow = null; Menu();
            Assert.IsFalse(d.Stage.Menu.Find("Save", out _)); Assert.IsFalse(d.Stage.Menu.Find("Leave", out _));
            Touch("Settings"); Touch("Seated"); Touch("Back"); Touch("Go on");
            Assert.IsFalse(d.Stage.MenuOpen);
        }

        // ---- lessons ----

        [Test]
        public void LessonsCanBeSkippedAndBeginAgainAfterASave()
        {
            Begin("hearth.1", 1);
            Assert.AreEqual(1, d.Stage.TutorialStep);
            BattleSnapshot shot = d.Stage.Snapshot();
            Menu(); Touch("Skip the lessons"); d.Frames(6);
            Assert.AreEqual(0, d.Stage.TutorialStep);
            CollectionAssert.AreEqual(new[] { 1 }, d.Stage.AnchorNumbers, "the war begins as after the last lesson");
            BattleSnapshot later = d.Stage.Snapshot();
            d.Dispose();

            Services s = Fakes.Make(); s.Run.Resume = shot;
            d = new BattleDriver(services: s); d.Stage.MakePictures = false; d.Frames(3);
            Assert.AreEqual(1, d.Stage.TutorialStep, "without the lessons the raiders would never come");
            d.Dispose();

            s = Fakes.Make(); s.Run.Resume = later;
            d = new BattleDriver(services: s); d.Frames(3);
            Assert.AreEqual(0, d.Stage.TutorialStep);
            Menu(); Assert.IsFalse(d.Stage.Menu.Find("Skip the lessons", out _));
        }

        // ---- the mission speaks ----

        [Test]
        public void AMissionSaysItsNameGoalsAndHints()
        {
            Begin("liraen.1", 1);
            Assert.AreEqual(GameText.Get("mission.liraen.1.name"), d.Stage.Board.Title);
            StringAssert.Contains(GameText.Get("mission.liraen.1.goal.0"), d.Stage.Wrist.GoalsShown);
            StringAssert.DoesNotContain("[", d.Stage.Wrist.GoalsShown);
            d.Stage.Board.Clear(); d.Stage.Board.Hint(0); d.Frames(2);
            StringAssert.Contains("Close your hand around a tree", d.Stage.Board.Line.Replace("\n", " "));
            Assert.Contains("goal.hint", d.Audio.Played);
        }

        [TestCase("hearth.2", "amb.snow")] [TestCase("liraen.1", "amb.forest")] [TestCase("dorrim.1", "amb.cave")] [TestCase("gorrak.1", "amb.glass")]
        public void EveryLandHasItsAirAndMusic(string mission, string air)
        {
            Begin(mission); d.Seconds(1);
            Assert.IsTrue(d.Audio.Loops.ContainsKey(air) || d.Audio.Loops.ContainsKey("amb.night"), string.Join(", ", d.Audio.Loops.Keys));
            Assert.IsFalse(d.Audio.Loops.ContainsKey("amb.valley"));
            d.Stage.Clear();
            Assert.IsFalse(d.Audio.Loops.Keys.Any(k => k.StartsWith("weather.") || k == air), "it goes on after the war");
        }

        [Test]
        public void SignsOfTheMissionAreShown()
        {
            Begin("hearth.2");
            d.Stage.Board.Clear();
            var p = new V2(60, 60);
            void Sign(int number, float value) => d.Stage.Board.MissionSign(new SimEvent { Type = SimEventType.MissionSign, A = number, Pos = p, Value = value });
            Sign(MissionSigns.Slide, 4); d.Frames(3); Assert.Contains("weather.thunder", d.Audio.Played);
            Sign(MissionSigns.Slide, 0); d.Frames(3); Assert.Contains("building.fall", d.Audio.Played);
            Sign(MissionSigns.Danger, 6); d.Frames(3); Assert.Contains("horn.enemy", d.Audio.Played);
            Sign(MissionSigns.Joined, 6); d.Frames(3); Assert.AreEqual("6 more are with you", d.Stage.Board.Line);
            Sign(MissionSigns.GoalPlace, 9); Sign(MissionSigns.Alarm, 0); Sign(MissionSigns.Loot, 50); Sign(MissionSigns.Rooted, 1); Sign(MissionSigns.Storm, 20);
            Sign(MissionSigns.GlassLine, 0); d.Seconds(2);
            Assert.AreEqual(60, d.Stage.Board.Glass, 0.5f);
        }

        // ---- after the victory ----

        [Test]
        public void RaidersRunAwayAfterTheVictory()
        {
            Begin("hearth.1");
            for (int i = 0; i < 5; i++) SimDev.Spawn(d.Sim, UnitKind.Skrit, Team.Enemy, new V2(d.Hall.X + 40 + i * 2, d.Hall.Z + 5));
            d.Frames(5);
            SimDev.Win(d.Sim); d.Seconds(6);
            Assert.IsTrue(d.Stage.Done);
            d.Stage.Exit();
            Aftermath after = d.Stage.Aftermath;
            Assert.IsNotNull(after);
            int left = after.RaidersLeft; Assert.Greater(left, 0, "nobody is left to run");
            int tick = d.Sim.Tick;
            for (int i = 0; i < 200 * 30 && after.RaidersLeft > 0; i++) after.Step(1f / 30);
            Assert.AreEqual(0, after.RaidersLeft, "raiders stay in the won valley");
            Assert.Greater(d.Sim.Tick, tick);
            Assert.AreEqual(0, d.Stage.Field.Units.All.Count(v => v.Team == Team.Enemy && v.Alive), "their figures are still there");
            d.Stage.Paused = true; tick = d.Sim.Tick; after.Step(1); Assert.AreEqual(tick, d.Sim.Tick, "the headset is away");
            d.Stage.Clear();
            Assert.IsTrue(after == null, "it goes on after the scene");
        }

        [Test]
        public void ALostWarHasNoAftermath()
        {
            Begin(); SimDev.Lose(d.Sim); d.Frames(5); d.Stage.Exit();
            Assert.IsNull(d.Stage.Aftermath);
        }
    }
}
