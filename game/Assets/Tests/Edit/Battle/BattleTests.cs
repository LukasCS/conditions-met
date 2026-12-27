// What the hands do must arrive as the right command, and what the war does must be seen (DESIGN.md 5, 8.3, 9).
using System.Linq;
using CM.Battle;
using CM.Contracts;
using CM.Core;
using NUnit.Framework;
using UnityEngine;

namespace CM.Tests.BattleTests
{
    public class BattleTests
    {
        BattleDriver d;
        [SetUp] public void Begin() { d = new BattleDriver(); d.Frames(5); }
        [TearDown] public void End() { d?.Dispose(); d = null; }

        void Fresh(GiftKind gift) { d.Dispose(); d = new BattleDriver(gift); d.Frames(5); }

        void Lift(UnitState u)
        {
            d.Point(d.Right, d.World(u.Pos) + Vector3.up * 0.9f); d.Frames(1);
            d.Down(d.Right); d.Frames(8);
        }

        [Test]
        public void StepsTheSimulation()
        {
            int before = d.Sim.Tick;
            d.Stage.Tick(0.11f);
            Assert.That(d.Sim.Tick - before, Is.InRange(2, 3));
        }

        [Test]
        public void WatchingChangesNothing()
        {
            d.Dispose(); d = new BattleDriver(life: 2);       // the tutorial of the first life calls the villagers
            var plain = SimFactory.Create(new MatchSetup { Life = 2 });
            d.Seconds(40);
            while (plain.Tick < d.Sim.Tick) plain.Step();
            Assert.AreEqual(plain.StateHash(), d.Sim.StateHash(), "the battle changed the war without a command");
        }

        [Test]
        public void EveryUnitAndBuildingIsShown()
        {
            d.Seconds(3);
            var views = d.Stage.Field.Units.All.Where(v => v.Alive).ToList();
            Assert.AreEqual(d.Sim.Units.Count(u => u.Activity != Activity.Dying), views.Count);
            foreach (var u in d.Sim.Units)
                Assert.Less((d.Stage.Field.Units.Find(u.Id).Shown - d.World(u.Pos)).magnitude, 0.7f, u.Kind + " is drawn at another place");
            Assert.AreEqual(d.Sim.Buildings.Count, d.Stage.Field.Buildings.All.Count);
        }

        [Test]
        public void LiftedVillagerGoesToTheTree()
        {
            UnitState v = d.First(UnitKind.Villager);
            int id = v.Id;
            Lift(v);
            Assert.AreEqual(CommandType.Lift, d.Stage.LastCommand.Type);
            Assert.AreEqual(id, d.Stage.LastCommand.Units[0]);
            Assert.AreEqual(Activity.Held, d.Unit(id).Activity);
            UnitView view = d.Stage.Field.Units.Find(id);
            d.Frames(20);
            Assert.Less(Vector3.Distance(view.Top, d.Right.PinchPoint), 0.6f, "the unit does not hang at the fingers");

            NodeState tree = d.NearestTree(v.Pos);
            d.Point(d.Right, d.World(tree.Pos) + Vector3.up); d.Frames(3);
            d.Up(d.Right); d.Frames(1);
            Assert.AreEqual(CommandType.Drop, d.Stage.LastCommand.Type);
            tree = d.Sim.Nodes.FirstOrDefault(n => n.Id == d.Stage.LastCommand.Target);       // another tree may stand before it
            Assert.IsTrue(tree != null && tree.Kind == ResourceKind.Wood, "no tree");
            d.Seconds(3);
            Assert.AreEqual(Activity.Gather, d.Unit(id).Activity);
            Assert.AreEqual(tree.Id, d.Unit(id).TargetId);
            Assert.Less((view.Shown - d.World(d.Unit(id).Pos)).magnitude, 0.5f, "the unit did not land");
        }

        [Test]
        public void FingersTakeTheUnitNextToThem()
        {
            // Tracked hand right at the head of the villager, ray to the sky.
            UnitState v = d.First(UnitKind.Villager);
            d.Right.Source = HandSourceKind.TrackedHand;
            d.Right.PinchPoint = d.World(v.Pos) + new Vector3(1.0f, 1.8f, 0);
            d.Right.Palm = new Pose(d.Right.PinchPoint - Vector3.forward * 3, Quaternion.identity);
            d.Down(d.Right); d.Frames(6);
            Assert.AreEqual(Activity.Held, d.Unit(v.Id).Activity);
            // Fingers open one metre over the grass 5 m away: she stands there.
            V2 to = new V2(v.Pos.X + 5, v.Pos.Z - 3);
            d.Right.PinchPoint = d.World(to) + Vector3.up;
            d.Frames(2); d.Up(d.Right); d.Frames(8);
            Assert.Less((d.Unit(v.Id).Pos - to).Length, 1.5f);
        }

        [Test]
        public void LostHandPutsTheUnitBack()
        {
            UnitState v = d.First(UnitKind.Swordsman);
            V2 from = v.Pos;
            Lift(v);
            d.Point(d.Right, new V2(d.Hall.X + 25, d.Hall.Z)); d.Frames(3);
            d.Right.Tracked = false; d.Right.PinchHeld = false; d.Frames(30);
            Assert.AreNotEqual(Activity.Held, d.Unit(v.Id).Activity);
            Assert.Less((d.Unit(v.Id).Pos - from).Length, 1.5f);
        }

        [Test]
        public void ACloseHandWithoutOpeningIsNoDrop()
        {
            UnitState v = d.First(UnitKind.Swordsman);
            V2 from = v.Pos;
            Lift(v);
            d.Point(d.Right, new V2(d.Hall.X + 25, d.Hall.Z)); d.Frames(3);
            d.Right.PinchHeld = false; d.Frames(6);       // PinchHeld ends without PinchUp: CM.Player lost the hand
            Assert.Less((d.Unit(v.Id).Pos - from).Length, 1.5f);
        }

        [Test]
        public void DropInTheWaterIsRefusedWithWords()
        {
            UnitState v = d.First(UnitKind.Villager);
            V2 from = v.Pos;
            Lift(v);
            V2 water = new V2(85, 147.5f);
            Assume.That(d.Sim.Map.IsWater(water));
            d.Point(d.Right, water); d.Frames(3); d.Up(d.Right); d.Frames(6);
            Assert.AreEqual(RefuseReason.Blocked, d.Stage.LastRefusal);
            Assert.AreEqual("Not here", d.Note(Side.Right));
            Assert.Contains("ui.refuse", d.Audio.Played);
            Assert.Less((d.Unit(v.Id).Pos - from).Length, 1.5f);
        }

        [Test]
        public void EnemiesAreNotLifted()
        {
            V2 p = new V2(d.Hall.X + 25, d.Hall.Z - 6);
            int id = SimDev.Spawn(d.Sim, UnitKind.Skrit, Team.Enemy, p);
            d.Frames(4);
            d.Point(d.Right, d.World(d.Unit(id).Pos) + Vector3.up * 0.5f); d.Frames(1);
            Command before = d.Stage.LastCommand;
            d.Down(d.Right); d.Frames(4);
            Assert.AreSame(before, d.Stage.LastCommand);
            Assert.AreNotEqual(Activity.Held, d.Unit(id).Activity);
        }

        [Test]
        public void SweepTakesSoldiersBeforeVillagers()
        {
            d.Sweep(d.Sim.Units.Where(u => u.Kind == UnitKind.Villager).Select(u => u.Pos).ToArray());
            Assert.IsTrue(d.Stage.Selected.Count > 0 && d.Stage.Selected.All(i => d.Unit(i).Kind == UnitKind.Villager));
            d.Hands.ClearSelectionDown = true; d.Frames(1);
            Assert.AreEqual(0, d.Stage.Selected.Count);
            d.Sweep(d.Sim.Units.Select(u => u.Pos).ToArray());
            CollectionAssert.AreEquivalent(d.Sim.Units.Where(u => u.Kind == UnitKind.Swordsman).Select(u => u.Id), d.Stage.Selected);
        }

        V2[] Soldiers() => d.Sim.Units.Where(u => u.Kind == UnitKind.Swordsman).Select(u => u.Pos).ToArray();

        [Test]
        public void DrawnLineIsAPath()
        {
            d.Sweep(Soldiers());
            V2 a = new V2(d.Hall.X + 12, d.Hall.Z - 12), b = new V2(d.Hall.X + 45, d.Hall.Z - 14), c = new V2(d.Hall.X + 60, d.Hall.Z - 2);
            d.Draw(a, b, c);
            Command k = d.Stage.LastCommand;
            Assert.AreEqual(CommandType.Path, k.Type);
            Assert.AreEqual(2, k.Units.Length);
            Assert.IsFalse(k.Loop);
            Assert.That(k.Path.Length, Is.InRange(10, 32));
            Assert.Less((k.Path[0] - a).Length, 1.5f); Assert.Less((k.Path[k.Path.Length - 1] - c).Length, 1.5f);
            d.Seconds(25);
            foreach (int id in k.Units) Assert.Less((d.Unit(id).Pos - c).Length, 6, "the soldiers did not arrive");
        }

        [Test]
        public void ALongLineStillFits()
        {
            d.Sweep(Soldiers());
            V2 a = new V2(30, 30), b = new V2(120, 30), c = new V2(120, 60), e = new V2(80, 40);
            d.Draw(a, b, c, e);
            Assert.LessOrEqual(d.Stage.LastCommand.Path.Length, Rules.MaxPath);
            V2[] p = d.Stage.LastCommand.Path;
            Assert.Less((p[p.Length - 1] - e).Length, 1.5f);
        }

        [Test]
        public void ClosedLineIsAPatrol()
        {
            d.Sweep(Soldiers());
            V2 h = d.Hall;
            d.Draw(new V2(h.X + 15, h.Z - 15), new V2(h.X + 35, h.Z - 15), new V2(h.X + 35, h.Z - 28), new V2(h.X + 15, h.Z - 28), new V2(h.X + 15, h.Z - 16));
            Assert.AreEqual(CommandType.Path, d.Stage.LastCommand.Type);
            Assert.IsTrue(d.Stage.LastCommand.Loop);
        }

        [Test]
        public void LineToAnEnemyAttacksHim()
        {
            int id = SimDev.Spawn(d.Sim, UnitKind.GorrakWarrior, Team.Enemy, new V2(d.Hall.X + 40, d.Hall.Z - 10));
            d.Frames(4);
            d.Sweep(Soldiers());
            V2 enemy = d.Unit(id).Pos;
            d.Point(d.Right, new V2(d.Hall.X + 12, d.Hall.Z - 14)); d.Frames(1); d.Down(d.Right); d.Frames(1);
            d.Point(d.Right, new V2(d.Hall.X + 26, d.Hall.Z - 13)); d.Frames(2);
            d.Point(d.Right, d.World(d.Unit(id).Pos) + Vector3.up); d.Frames(1);
            d.Up(d.Right); d.Frames(1);
            Assert.AreEqual(CommandType.Path, d.Stage.LastCommand.Type);
            Assert.AreEqual(id, d.Stage.LastCommand.Target);
        }

        [Test]
        public void AShortPinchSendsThem()
        {
            d.Sweep(Soldiers());
            V2 to = new V2(d.Hall.X + 30, d.Hall.Z - 12);
            d.Draw(to);
            Assert.AreEqual(CommandType.AttackMove, d.Stage.LastCommand.Type);
            Assert.Less((d.Stage.LastCommand.Point - to).Length, 1);
        }

        [Test]
        public void TwoPinchesPullTheLandAndDrawNothing()
        {
            d.Sweep(Soldiers());
            Command before = d.Stage.LastCommand;
            d.Point(d.Right, new V2(d.Hall.X + 12, d.Hall.Z - 14)); d.Point(d.Left, new V2(d.Hall.X - 12, d.Hall.Z - 14)); d.Frames(1);
            d.Down(d.Right); d.Frames(3); d.Down(d.Left); d.Frames(2);
            d.Point(d.Right, new V2(d.Hall.X + 12, d.Hall.Z - 30)); d.Frames(3);
            d.Up(d.Right); d.Up(d.Left); d.Frames(2);
            Assert.AreSame(before, d.Stage.LastCommand);
        }

        // ---- building and training ----

        void TakeFromPalm(BuildingKind kind)
        {
            d.Hands.BuildPalmOpen = true; d.Frames(20);
            Assert.IsTrue(d.Stage.Palm.Open);
            Item item = d.Stage.Palm.ItemOf(kind.ToString());
            Assert.IsTrue(item.Active);
            d.Right.Aim = new Ray(d.Eyes, (item.At - d.Eyes).normalized); d.Right.PinchPoint = item.At; d.Frames(2);
            Assert.IsTrue(item.Hovered);
            d.Down(d.Right); d.Frames(1);
            d.Hands.BuildPalmOpen = false;
            Assert.IsTrue(d.Stage.Palm.Carrying);
        }

        [Test]
        public void HouseFromThePalmIsBuilt()
        {
            int wood = d.Sim.Player.Wood;
            d.Seconds(10);                                    // the called villagers have arrived and do not stand in the way
            V2 place = d.FreePlace(BuildingKind.House);
            TakeFromPalm(BuildingKind.House);
            d.Point(d.Right, place); d.Frames(3); d.Up(d.Right); d.Frames(12);
            Command c = d.Stage.LastCommand;
            Assert.AreEqual(CommandType.Build, c.Type);
            Assert.AreEqual(BuildingKind.House, c.Building);
            Assert.AreEqual(2, c.Units.Length, "two villagers go and build");
            Assert.AreEqual(wood - 30, d.Sim.Player.Wood);
            Assert.IsNotNull(d.Stage.Field.Buildings.FindKind(BuildingKind.House, Team.Player));
            d.Seconds(40);
            Assert.AreEqual(1, d.Sim.Buildings.First(b => b.Kind == BuildingKind.House).BuildProgress);
            Assert.Contains("building.done", d.Audio.Played);
        }

        [Test]
        public void TimeRunsSlowlyWhileThePalmIsOpen()
        {
            d.Hands.BuildPalmOpen = true; d.Frames(5);
            int from = d.Sim.Tick; d.Seconds(5);
            Assert.That(d.Sim.Tick - from, Is.InRange(38, 42));
        }

        [Test]
        public void WrongPlaceSaysWhy()
        {
            TakeFromPalm(BuildingKind.House);
            d.Point(d.Right, new V2(d.Hall.X + 1, d.Hall.Z)); d.Frames(3); d.Up(d.Right); d.Frames(5);
            Assert.AreEqual(RefuseReason.Blocked, d.Stage.LastRefusal);
            Assert.AreEqual("No place here", d.Note(Side.Right));
        }

        [Test]
        public void TowerNeedsTheBannerAge()
        {
            V2 place = d.FreePlace(BuildingKind.Watchtower);
            TakeFromPalm(BuildingKind.Watchtower);
            d.Point(d.Right, place); d.Frames(3); d.Up(d.Right); d.Frames(5);
            Assert.AreEqual(RefuseReason.NeedsAge, d.Stage.LastRefusal);
        }

        void OpenHall()
        {
            d.Point(d.Right, d.World(d.Hall) + Vector3.up * 1); d.Frames(1);
            d.Down(d.Right); d.Frames(1); d.Up(d.Right); d.Frames(20);
            Assert.IsTrue(d.Stage.Panel.IsOpen);
        }

        void Take(Item item) { d.Point(d.Right, item.At); d.Right.PinchPoint = item.At; d.Frames(1); d.Down(d.Right); d.Frames(1); }

        [Test]
        public void FigureAboveTheHallTrainsAVillager()
        {
            OpenHall();
                        Take(d.Stage.Panel.ItemOf("Villager")); d.Up(d.Right); d.Frames(4);
            Assert.AreEqual(CommandType.Train, d.Stage.LastCommand.Type);
            Assert.AreEqual(150, d.Sim.Player.Food);
            d.Seconds(26);
            Assert.AreEqual(4, d.Sim.Units.Count(u => u.Kind == UnitKind.Villager));
        }

        [Test]
        public void BannerAsksForTwoBuildings()
        {
            OpenHall();
                        Take(d.Stage.Panel.ItemOf("Banner Age")); d.Up(d.Right); d.Frames(4);
            Assert.AreEqual(CommandType.AdvanceAge, d.Stage.LastCommand.Type);
            StringAssert.Contains("barracks", d.Note(Side.Right));
        }

        [Test]
        public void FlagMovesTheMeetingPlace()
        {
            OpenHall();
                        V2 to = new V2(d.Hall.X + 20, d.Hall.Z - 16);
            Take(d.Stage.Panel.ItemOf("Meet here")); d.Point(d.Right, to); d.Frames(2); d.Up(d.Right); d.Frames(5);
            Assert.AreEqual(CommandType.SetRally, d.Stage.LastCommand.Type);
            Assert.Less((d.Sim.Buildings.First(b => b.Kind == BuildingKind.Hall).Rally - to).Length, 1);
        }

        // ---- powers ----

        [Test]
        public void WindHitsWhatTheHandCovers()
        {
            V2 p = new V2(d.Hall.X + 34, d.Hall.Z - 12);
            int id = SimDev.Spawn(d.Sim, UnitKind.Skrit, Team.Enemy, p);
            d.Frames(3);
            p = d.Unit(id).Pos;
            d.Point(d.Right, p); d.Right.Pose = PowerPose.OpenPalm; d.Frames(10);
            d.Hands.Wind = Vector3.right; d.Frames(1); d.Right.Pose = PowerPose.None; d.Frames(1);
            Assert.AreEqual(CommandType.CastWind, d.Stage.LastCommand.Type);
            d.Seconds(0.5f);
            Assert.Greater(d.Unit(id).Pos.X - p.X, 5, "the raider was not pushed");
            Assert.AreEqual(Activity.Stunned, d.Unit(id).Activity);
            Assert.Contains("power.wind", d.Audio.Played);
            Assert.AreEqual(1, ((FakeWorld)d.S.World).Gusts);
            Assert.Greater(d.Stage.Field.Effects.AliveSparks, 40);
            d.Hands.Wind = Vector3.right; d.Frames(4);
            Assert.AreEqual("Not ready yet", d.Note(Side.Right));
        }

        [Test]
        public void HealWorksOnlyAfterItWasChosen()
        {
            SimDev.GiveXp(d.Sim, 50);
            d.Seconds(0.2f);
            UnitState s = d.First(UnitKind.Swordsman);
            s.Hp = 10;
            d.Right.Source = HandSourceKind.TrackedHand;
            d.Point(d.Right, s.Pos);
            d.Hands.Heal = true; d.Frames(10);
            Assert.IsTrue(d.Stage.LastCommand == null || d.Stage.LastCommand.Type != CommandType.CastHeal);
            d.Stage.Powers.HealChosen = true; d.Seconds(2.2f);
            Assert.AreEqual(CommandType.CastHeal, d.Stage.LastCommand.Type);
            Assert.Greater(d.Unit(s.Id).Hp, 25);
            d.Hands.Heal = false; d.Frames(3);
            Assert.AreEqual(0, d.Stage.LastCommand.Count, "an open hand ends the healing");
            Assert.IsFalse(d.Stage.Powers.HealChosen);
        }

        [Test]
        public void MeteorFallsWhereTheFistMeans()
        {
            SimDev.GiveXp(d.Sim, 150);
            V2 p = new V2(d.Hall.X + 34, d.Hall.Z - 12);
            int id = SimDev.Spawn(d.Sim, UnitKind.Skrit, Team.Enemy, p);
            d.Frames(6);
            d.Point(d.Right, d.Unit(id).Pos); d.Right.Pose = PowerPose.Fist; d.Frames(4);
            d.Hands.Meteor = d.Right.Palm.position; d.Frames(1);
            Assert.AreEqual(CommandType.CastMeteor, d.Stage.LastCommand.Type);
            d.Seconds(2);
            Assert.IsTrue(d.Unit(id) == null || d.Unit(id).Hp <= 0);
            Assert.Contains("power.meteor", d.Audio.Played);
        }

        // ---- Return by Death ----

        [Test]
        public void AnchorsAreKeptAndTheHeroReturns()
        {
            CollectionAssert.AreEqual(new[] { 0 }, d.Stage.AnchorNumbers);
            d.Sim.Enqueue(new Command { Type = CommandType.TutorialDone }); d.Frames(6);
            CollectionAssert.AreEqual(new[] { 1 }, d.Stage.AnchorNumbers);
            ulong atAnchor = d.Stage.Anchors[0].StateHash();
            SimDev.NextWaveNow(d.Sim); d.Stage.Speed = 16; d.Seconds(3.2f); d.Stage.Speed = 1;
            SimDev.GiveXp(d.Sim, 60);
            int xp = d.Sim.Player.HeroXp;
            Assert.IsFalse(d.Stage.LifeEnded);
            SimDev.Lose(d.Sim); d.Frames(8);
            Assert.IsTrue(d.Stage.LifeEnded);
            Assert.AreEqual(0, d.Stage.Memory.PrintsShown, "footprints belong to the next life");
            d.Stage.ReturnTo(0); d.Frames(3);
            Assert.IsFalse(d.Stage.LifeEnded);
            Assert.AreEqual(2, d.Sim.Setup.Life); Assert.AreEqual(2, d.S.Run.Life);
            Assert.AreEqual(xp, d.Sim.Player.HeroXp); Assert.AreEqual(2, d.Sim.Player.HeroLevel);
            Assert.AreEqual(atAnchor, d.Stage.Anchors[0].StateHash(), "the anchor itself was used");
            Assert.Greater(d.Stage.Memory.PrintsShown, 10);
            Assert.IsNotNull(d.Stage.Field.Buildings.FindKind(BuildingKind.Hall, Team.Player));
            Assert.AreEqual(0, d.Stage.TutorialStep);
            d.Seconds(5);
            foreach (var u in d.Sim.Units) Assert.IsNotNull(d.Stage.Field.Units.Find(u.Id));
        }

        [Test]
        public void HandGrowsColdBeforeAKnownWave()
        {
            d.Sim.Enqueue(new Command { Type = CommandType.TutorialDone }); d.Frames(6);
            d.Stage.Speed = 16;
            for (int i = 0; i < 4000 && d.Stage.Memory.Seen.Count == 0; i++) { d.Frames(1); Assert.AreEqual(0, d.Stage.Memory.Cold); }
            Assert.AreEqual(1, d.Stage.Memory.Seen.Count);
            float horn = d.Stage.Memory.Seen[0].Horn;
            SimDev.Lose(d.Sim); d.Frames(3);
            d.Stage.ReturnTo(0);
            while (d.Sim.Time < horn - 6) d.Frames(1);
            Assert.AreEqual(0, d.Stage.Memory.Cold);
            d.Stage.Speed = 1;
            while (d.Sim.Time < horn - 0.5f) d.Frames(1);
            Assert.Greater(d.Stage.Memory.Cold, 0.7f);
            FakeHand cold = d.Stage.Memory.ColdSide == Side.Left ? d.Left : d.Right;
            Assert.Greater(cold.Pulses, 0);
        }

        [Test]
        public void ShrineLeavesALife()
        {
            V2 p = ValleyData.MapOf("hearthmere").Data.Shrine;
            d.Point(d.Right, d.World(p) + Vector3.up * 2); d.Frames(2);
            d.Down(d.Right); d.Frames(1); d.Up(d.Right); d.Frames(2);
            Assert.IsFalse(d.Stage.LifeEnded, "one touch is not enough");
            d.Down(d.Right); d.Frames(1); d.Up(d.Right);
            Assert.IsTrue(d.Stage.LifeEnded);
            d.Stage.ReturnTo(0); d.Frames(2);
            Assert.IsFalse(d.Stage.LifeEnded);
        }

        // ---- the rest ----

        [Test]
        public void TutorialGoesStepByStep()
        {
            Assert.AreEqual(1, d.Stage.TutorialStep);
            UnitState v = d.First(UnitKind.Villager);
            Lift(v);
            d.Seconds(1.5f);
            Assert.AreEqual(2, d.Stage.TutorialStep);
            d.Point(d.Right, d.World(d.NearestTree(v.Pos).Pos) + Vector3.up); d.Frames(2); d.Up(d.Right);
            d.Seconds(1.5f);
            Assert.AreEqual(3, d.Stage.TutorialStep);
            for (int i = 0; i < 20; i++) { d.S.Rig.Root.position += new Vector3(0.6f, 0, 0); d.Frames(1); }
            d.Seconds(1.5f);
            Assert.AreEqual(4, d.Stage.TutorialStep);
            V2 place = d.FreePlace(BuildingKind.House);
            TakeFromPalm(BuildingKind.House); d.Point(d.Right, place); d.Frames(3); d.Up(d.Right); d.Seconds(1.6f);
            Assert.AreEqual(5, d.Stage.TutorialStep);
            d.Sweep(Soldiers());
            d.Draw(new V2(d.Hall.X + 12, d.Hall.Z - 14), new V2(d.Hall.X + 30, d.Hall.Z - 14)); d.Seconds(1.5f);
            Assert.AreEqual(6, d.Stage.TutorialStep);
            Assert.AreEqual(3, d.Stage.Tutorial.StrawStanding);
            GameObject straw = GameObject.Find("prop.straw");
            for (int i = 0; i < 6 && d.Stage.TutorialStep == 6; i++)
            {
                straw = GameObject.Find("prop.straw"); if (straw == null) break;
                d.Point(d.Right, straw.transform.position); d.Right.Pose = PowerPose.OpenPalm; d.Frames(5);
                d.Hands.Wind = Vector3.right; d.Frames(1); d.Right.Pose = PowerPose.None; d.Seconds(8.2f);
            }
            Assert.AreEqual(0, d.Stage.TutorialStep);
            CollectionAssert.AreEqual(new[] { 1 }, d.Stage.AnchorNumbers, "the end of the tutorial is the first anchor");
        }

        [Test]
        public void TutorialCountsWhatIsDoneWhileItIsStillPraising()
        {
            Lift(d.First(UnitKind.Villager));
            Assert.AreEqual(1, d.Stage.TutorialStep, "the praise for the first step is still there");
            d.Point(d.Right, d.World(d.NearestTree(d.First(UnitKind.Villager).Pos).Pos) + Vector3.up); d.Frames(2); d.Up(d.Right); d.Frames(3);
            Assert.AreEqual(1, d.Stage.TutorialStep, "too slow for this test");
            d.Seconds(3);
            Assert.AreEqual(3, d.Stage.TutorialStep, "she was already put down at a tree");
        }

        [Test]
        public void SkyShowsBannersInsteadOfPeople()
        {
            SimDev.Spawn(d.Sim, UnitKind.Skrit, Team.Enemy, new V2(150, 60)); d.Frames(3);
            d.S.Rig.Blink(d.World(new V2(80, 20)), 0, ViewLevel.Sky); d.Seconds(1);
            Assert.GreaterOrEqual(d.Stage.Banners.Shown, 3);        // village, new raider, garrison
            foreach (UnitView v in d.Stage.Field.Units.All) Assert.IsFalse(v.Go.activeSelf);
            d.S.Rig.Blink(d.World(new V2(66, 26)), 0, ViewLevel.Command); d.Seconds(0.5f);
            Assert.AreEqual(0, d.Stage.Banners.Shown);
            Assert.IsTrue(d.Stage.Field.Units.All[0].Go.activeSelf);
        }

        [Test]
        public void WristShowsTheStores()
        {
            d.Seconds(0.5f);
            Assert.IsTrue(d.Stage.Wrist.Open);
            StringAssert.Contains("Food  200", d.Stage.Wrist.Shown);
            StringAssert.Contains("5 / 10", d.Stage.Wrist.Shown);
            // A real hand shows it only when the inside of the wrist is turned to the eyes.
            d.Left.Source = HandSourceKind.TrackedHand;
            Vector3 at = d.Eyes + new Vector3(-0.1f, -0.3f, 0.4f) * d.S.Rig.Scale, to = (d.Eyes - at).normalized;
            d.Left.Palm = new Pose(at, Quaternion.LookRotation(Vector3.Cross(to, Vector3.up), to)); d.Seconds(0.5f);
            Assert.IsFalse(d.Stage.Wrist.Open);
            d.Left.Palm = new Pose(at, Quaternion.LookRotation(Vector3.Cross(to, Vector3.up), -to)); d.Seconds(0.5f);
            Assert.IsTrue(d.Stage.Wrist.Open);
        }

        [Test]
        public void HeartBeatsLouderWhenTheHallIsHurt()
        {
            d.Seconds(3);
            Assert.IsFalse(d.Audio.Played.Contains("room.heart"));
            d.Sim.Buildings.First(b => b.Kind == BuildingKind.Hall).Hp *= 0.6f; d.Seconds(3);
            Assert.Less(d.Stage.Heart.HallPart, 1);
            Assert.Contains("room.heart", d.Audio.Played);
        }

        /// Seen in a picture: a broken yard fell as a pale pink block, because the flash of the last hit never went out.
        [Test]
        public void AFallingBuildingKeepsItsColours()
        {
            var flash = ((FakeArt)d.S.Art).Flash;
            BuildingState totem = d.Sim.Buildings.First(b => b.Kind == BuildingKind.WarTotem);
            BuildingView v = d.Stage.Field.Buildings.Find(totem.Id);
            totem.Hp *= 0.9f; d.Frames(4);
            Assert.Greater(flash[v.Go], 0); Assert.Less(flash[v.Go], 0.5f);
            SimDev.Win(d.Sim); d.Frames(6);
            Assert.IsTrue(v.Falling);
            d.Seconds(0.5f);
            Assert.AreEqual(0, flash[v.Go]);
        }

        [Test]
        public void WonValleyEndsAndStays()
        {
            SimDev.Win(d.Sim); d.Seconds(2);
            Assert.IsFalse(d.Stage.Done);
            d.Seconds(4);
            Assert.IsTrue(d.Stage.Done);
            d.Stage.Exit();
            Assert.AreEqual("hearthmere", ((FakeWorld)d.S.World).Shown);
            Assert.IsNotNull(GameObject.Find("Battle"));
        }

        [Test]
        public void GiftsReachTheSimulation()
        {
            Fresh(GiftKind.LegionsCall);
            Assert.AreEqual(8, d.Stage.Field.Units.All.Count(v => v.Kind == UnitKind.Swordsman));
            Assert.AreEqual(4, d.Stage.Field.Units.All.Count(v => v.Kind == UnitKind.Archer));
            Fresh(GiftKind.AvatarOfWar);
            Assert.AreEqual(1, d.Stage.Field.Units.All.Count(v => v.Kind == UnitKind.Avatar));
        }

        [Test]
        public void ACalmFrameTakesNoMemory()
        {
            for (int i = 0; i < 40; i++) SimDev.Spawn(d.Sim, UnitKind.Swordsman, Team.Player, new V2(70 + i % 10 * 2, 36 + i / 10 * 2));
            d.Sweep(Soldiers());
            d.Seconds(4);
            d.Stage.Tick(0.0001f);
            // Without a step of the simulation: this is what each picture costs.
            Field f = d.Stage.Field; const float t = 0.0001f;
            var guilty = new System.Collections.Generic.List<string>();
            // Now and then the editor itself takes memory in between. What a picture really costs comes back every time.
            bool Takes(TestDelegate a) => new UnityEngine.TestTools.Constraints.AllocatingGCMemoryConstraint().ApplyTo(a).IsSuccess;
            void Look(string what, TestDelegate a) { a(); if (Takes(a) && Takes(a) && Takes(a)) guilty.Add(what); }
            Look("units", () => { f.Marks.Clear(); f.Units.Draw(0.5f, t, t); });
            Look("buildings", () => f.Buildings.Draw(0.5f, t, t));
            Look("effects", () => { f.Air.Clear(); f.Effects.Draw(t); });
            Look("send", () => { f.Marks.Send(); f.Air.Send(); });
            Look("hand", () => d.Stage.HandOf(Side.Right).Tick(t));
            Look("wrist", () => d.Stage.Wrist.Tick(t));
            Look("palm", () => d.Stage.Palm.Tick(t));
            Look("panel", () => d.Stage.Panel.Tick(t));
            Look("tool", () => d.Stage.Tool.Tick(t));
            Look("people", () => d.Stage.People.Tick(t, t));
            Look("passages", () => d.Stage.Passages.Tick(t, t));
            Look("board", () => { for (int k = 0; k < 8; k++) d.Stage.Board.Tick(0.1f, t); });
            Look("powers", () => d.Stage.Powers.Tick(t, t, d.Stage.HandOf(Side.Left), d.Stage.HandOf(Side.Right)));
            Look("memory", () => d.Stage.Memory.Tick(t));
            Look("heart", () => d.Stage.Heart.Tick(t));
            Look("tutorial", () => d.Stage.Tutorial.Tick(t));
            Look("banners", () => d.Stage.Banners.Tick(t));
            Look("shrine", () => d.Stage.Shrine.Tick(t));
            Look("capture", () => f.Units.Capture(d.Sim));
            Look("all", () => d.Stage.Tick(t));
            Assert.IsEmpty(string.Join(", ", guilty));
        }

        [Test]
        public void FrameTimeWith160Units()
        {
            for (int i = 0; d.Sim.Units.Count < 160; i++)
                SimDev.Spawn(d.Sim, i % 2 == 0 ? UnitKind.Swordsman : UnitKind.Skrit, i % 2 == 0 ? Team.Player : Team.Enemy, new V2(70 + i % 14 * 3, 30 + i / 14 * 3));
            // The pretended world of the tests looks for the ground in tiny steps, so the hands point at the near ground.
            d.Point(d.Right, new V2(90, 45)); d.Point(d.Left, new V2(60, 45));
            d.Frames(60);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            double worst = 0;
            const int N = 240;
            for (int i = 0; i < N; i++) { double t = clock.Elapsed.TotalMilliseconds; d.Stage.Tick(1f / 90); worst = System.Math.Max(worst, clock.Elapsed.TotalMilliseconds - t); }
            double each = clock.Elapsed.TotalMilliseconds / N;
            Field f = d.Stage.Field;
            void Time(string what, System.Action a) { a(); var c = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 60; i++) a(); Debug.Log("CM BATTLE PART " + what + " " + (c.Elapsed.TotalMilliseconds / 60).ToString("0.000") + " ms"); }
            ISim copy = d.Sim.Copy();
            Time("step", copy.Step);
            Time("capture units", () => f.Units.Capture(d.Sim));
            Time("capture buildings", () => f.Buildings.Capture(d.Sim));
            Time("draw units", () => { f.Marks.Clear(); f.Units.Draw(0.5f, 0.01f, 0.01f); });
            Time("draw buildings", () => f.Buildings.Draw(0.5f, 0.01f, 0.01f));
            Time("effects", () => { f.Air.Clear(); f.Effects.Draw(0.01f); });
            Time("send", () => { f.Marks.Send(); f.Air.Send(); });
            Time("hand", () => d.Stage.HandOf(Side.Right).Tick(0.01f));
            Time("wrist", () => d.Stage.Wrist.Tick(0.01f));
            Time("palm", () => d.Stage.Palm.Tick(0.01f));
            Time("powers", () => d.Stage.Powers.Tick(0.01f, 0.01f, d.Stage.HandOf(Side.Left), d.Stage.HandOf(Side.Right)));
            Time("memory", () => d.Stage.Memory.Tick(0.01f));
            Time("heart", () => d.Stage.Heart.Tick(0.01f));
            Time("tutorial", () => d.Stage.Tutorial.Tick(0.01f));
            Time("banners", () => d.Stage.Banners.Tick(0.01f));
            Debug.Log("CM BATTLE FRAME average " + each.ToString("0.00") + " ms, worst " + worst.ToString("0.00") + " ms, units " + d.Sim.Units.Count);
            Assert.Less(each, 6);
        }
    }
}
