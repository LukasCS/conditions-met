// What each people does with the hands (DESIGN.md 11.1): the gesture arrives as the right command, only for the people that can do it,
// and it does not arrive when it should not.
using System.Linq;
using CM.Battle;
using CM.Contracts;
using CM.Core;
using NUnit.Framework;
using UnityEngine;

namespace CM.Tests.BattleTests
{
    public class PeopleTests
    {
        BattleDriver d;
        [TearDown] public void End() { d?.Dispose(); d = null; }

        void Begin(string mission)
        {
            d = new BattleDriver(life: 2, mission: mission); d.Frames(5);
            SimDev.AddResources(d.Sim, 2000);
            d.Seen.Clear();
        }

        // ---- Hearthfolk ----

        [Test]
        public void BannerIsRaisedMovedAndTakenDown()
        {
            Begin("hearth.1");
            V2 a = d.Open(16), b = new V2(a.X + 9, a.Z);
            d.Hands.Banner = d.World(a); d.Frames(5);
            Assert.IsTrue(d.Sim.Player.BannerUp);
            Assert.Less((d.Sim.Player.Banner - a).Length, 0.1f);
            Assert.AreEqual(1, d.All(CommandType.RaiseBanner).Length, "a still hand sends it once");
            d.Hands.Banner = d.World(b); d.Seconds(0.5f);
            Assert.Less((d.Sim.Player.Banner - b).Length, 0.1f);
            d.Hands.Banner = null; d.Frames(5);
            Assert.IsFalse(d.Sim.Player.BannerUp);
            Assert.Contains("banner.raise", d.Audio.Played);
        }

        [Test]
        public void BannerFromTheHallStaysPlanted()
        {
            Begin("hearth.1");
            OpenPanel();
            V2 to = d.Open(18);
            d.Pinch(d.Right, d.Stage.Panel.ItemOf("The banner")); d.Point(d.Right, to); d.Frames(3); d.Up(d.Right); d.Seconds(1);
            Assert.IsTrue(d.Sim.Player.BannerUp);
            Assert.Less((d.Sim.Player.Banner - to).Length, 1);
            OpenPanel();
            d.Pinch(d.Right, d.Stage.Panel.ItemOf("The banner")); d.Up(d.Right); d.Frames(6);
            Assert.IsFalse(d.Sim.Player.BannerUp);
        }

        void OpenPanel()
        {
            d.Point(d.Right, d.World(d.Hall) + Vector3.up); d.Frames(1); d.Down(d.Right); d.Frames(1); d.Up(d.Right); d.Frames(20);
            Assert.IsTrue(d.Stage.Panel.IsOpen);
        }

        // ---- nobody does what belongs to another people ----

        [TestCase("hearth.1")] [TestCase("liraen.1")] [TestCase("dorrim.1")] [TestCase("gorrak.1")]
        public void GesturesOfOtherPeoplesDoNothing(string mission)
        {
            Begin(mission);
            Race race = d.Sim.Setup.Race;
            V2 p = d.Open(20); NodeState tree = d.NearestTree(d.Hall);
            if (race != Race.Hearthfolk) { d.Hands.Banner = d.World(p); d.Frames(10); d.Hands.Banner = null; d.Frames(3); }
            if (race != Race.Liraen) { d.Hands.Seed = d.World(p); d.Frames(10); d.Hands.Seed = null; d.Hands.Pull = d.World(tree.Pos); d.Frames(3); }
            if (race != Race.Dorrim)
            {
                d.Hands.Finger = d.World(p); d.Frames(3); d.Hands.Finger = d.World(new V2(p.X + 20, p.Z)); d.Frames(5); d.Hands.Finger = null; d.Frames(20);
                d.Hands.Stamp = d.World(p); d.Frames(3);
            }
            d.Frames(10);
            Assert.IsEmpty(string.Join(", ", d.Seen.Select(c => c.Type)));
        }

        // ---- Liraen ----

        [Test]
        public void SeedsBecomeTrees()
        {
            Begin("liraen.1");
            V2 a = d.Open(18, 9), b = new V2(a.X + 5, a.Z);
            int wood = d.Sim.Player.Wood;
            d.Hands.Seed = d.World(a); d.Seconds(1);
            Assert.AreEqual(1, d.All(CommandType.PlantTree).Length, "one tree at one place");
            Assert.AreEqual(wood - Rules.SeedWood, d.Sim.Player.Wood);
            d.Hands.Seed = d.World(b); d.Seconds(0.6f); d.Hands.Seed = null; d.Frames(6);
            Assert.AreEqual(2, d.All(CommandType.PlantTree).Length);
            Assert.AreEqual(2, d.Sim.Nodes.Count(n => n.Kind == ResourceKind.Wood && ((n.Pos - a).Length < 1 || (n.Pos - b).Length < 1)));
            Assert.Contains("tree.plant", d.Audio.Played);
        }

        [Test]
        public void SeedsDoNotFallOnHousesTreesOrWithoutWood()
        {
            Begin("liraen.1");
            d.Hands.Seed = d.World(d.Hall); d.Seconds(0.5f); d.Hands.Seed = d.World(d.NearestTree(d.Hall).Pos); d.Seconds(0.5f);
            d.Hands.Seed = null; d.Frames(5);
            Assert.AreEqual(0, d.All(CommandType.PlantTree).Length);
            d.Sim.Player.Wood = 0;
            V2 a = d.Open(18, 9);
            d.Hands.Seed = d.World(a); d.Seconds(0.5f);
            StringAssert.Contains("wood", d.Note(Side.Right));
            d.Hands.Seed = d.World(new V2(a.X + 6, a.Z)); d.Seconds(1);
            Assert.AreEqual(1, d.Audio.Played.Count(s => s == "ui.refuse"), "it is said once for each handful");
        }

        [Test]
        public void ATreeThatIsPulledUpWalks()
        {
            Begin("liraen.1");
            NodeState tree = d.NearestTree(d.Hall);
            int before = d.Sim.Units.Count(u => u.Kind == UnitKind.WalkingTree);
            d.Hands.Pull = d.World(new V2(tree.Pos.X + 1, tree.Pos.Z)); d.Frames(1);
            Assert.AreEqual(CommandType.WakeTree, d.Stage.LastCommand.Type);
            d.Frames(8);
            Assert.AreEqual(before + 1, d.Sim.Units.Count(u => u.Kind == UnitKind.WalkingTree), "refused: " + d.Stage.LastRefusal);
            Assert.Contains("tree.wake", d.Audio.Played);
        }

        [Test]
        public void ASeedlingIsTooYoungAndAnEmptyPullDoesNothing()
        {
            Begin("liraen.1");
            V2 a = d.Open(18, 9);
            d.Hands.Pull = d.World(a); d.Frames(5);
            Assert.AreEqual(0, d.Seen.Count);
            d.Hands.Seed = d.World(a); d.Frames(5); d.Hands.Seed = null; d.Frames(10);
            d.Hands.Pull = d.World(a); d.Frames(6);
            Assert.AreEqual(RefuseReason.NotReady, d.Stage.LastRefusal);
            Assert.AreEqual("Still growing", d.Note(Side.Right));
        }

        [Test]
        public void AHouseThatIsPulledUpAsksForItsWay()
        {
            Begin("liraen.1");
            V2 to = d.Open(26, 9);
            d.Hands.Pull = d.World(d.Hall); d.Frames(2);
            Assert.AreEqual(LandTool.What.Lead, d.Stage.Tool.Now);
            d.Point(d.Right, to); d.Frames(3); d.Down(d.Right); d.Frames(3); d.Up(d.Right); d.Frames(6);
            Assert.AreEqual(CommandType.MoveBuilding, d.Stage.LastCommand.Type);
            Assert.AreEqual(LandTool.What.None, d.Stage.Tool.Now);
            V2 from = d.Hall;
            d.Stage.Speed = 8; d.Seconds(3);
            Assert.Greater((d.Hall - from).Length, 3, "the Heart tree did not walk");
            BuildingView v = d.Stage.Field.Buildings.FindRole(BuildingRole.Hall, Team.Player);
            Assert.Less((v.At - d.World(d.Hall)).magnitude, 3, "it is drawn at another place");
        }

        // ---- buildings that walk, by a pinch ----

        [TestCase("liraen.1")] [TestCase("gorrak.1")]
        public void ABuildingIsLedOrOpened(string mission)
        {
            Begin(mission);
            V2 to = d.Open(28, 9);
            d.Point(d.Right, d.World(d.Hall) + Vector3.up); d.Frames(1); d.Down(d.Right); d.Frames(2); d.Up(d.Right); d.Frames(20);
            Assert.IsTrue(d.Stage.Panel.IsOpen, "a short pinch opens it");
            Assert.AreEqual(0, d.All(CommandType.MoveBuilding).Length);
            d.Stage.Panel.Close();
            d.Point(d.Right, d.World(d.Hall) + Vector3.up); d.Frames(1); d.Down(d.Right); d.Frames(2); d.Point(d.Right, to); d.Frames(3); d.Up(d.Right); d.Frames(8);
            Assert.AreEqual(1, d.All(CommandType.MoveBuilding).Length);
            Assert.AreNotEqual(BuildingMotion.Fixed, d.Stage.Field.Buildings.FindRole(BuildingRole.Hall, Team.Player).Motion);
        }

        [Test]
        public void TheWholeTribeWalks()
        {
            Begin("gorrak.1");
            int hut = SimDev.Build(d.Sim, BuildingKind.BeastHut, Team.Player, d.FreePlace(BuildingKind.BeastHut)); d.Frames(5);
            OpenPanel();
            d.Pinch(d.Right, d.Stage.Panel.ItemOf("All together")); d.Point(d.Right, d.Open(34, 9)); d.Frames(3); d.Up(d.Right); d.Frames(8);
            Assert.AreEqual(2, d.All(CommandType.MoveBuilding).Single().Count);
            Assert.AreNotEqual(BuildingMotion.Fixed, d.Sim.Buildings.First(b => b.Id == hut).Motion);
        }

        [Test]
        public void HousesOfTheHearthfolkStay()
        {
            Begin("hearth.1");
            d.Point(d.Right, d.World(d.Hall) + Vector3.up); d.Frames(1); d.Down(d.Right); d.Frames(2); d.Point(d.Right, d.Open(28, 9)); d.Frames(3); d.Up(d.Right); d.Frames(8);
            Assert.AreEqual(0, d.All(CommandType.MoveBuilding).Length);
        }

        // ---- Dorrim ----

        void Finger(V2 a, V2 b)
        {
            for (int i = 0; i <= 20; i++) { d.Hands.Finger = d.World(a + (b - a) * (i / 20f)); d.Frames(1); }
            d.Hands.Finger = null; d.Frames(12);
        }

        V2 Line(V2 a, float length)
        {
            for (float t = 0; t < 6.28f; t += 0.2f) { var b = new V2(a.X + Mathf.Cos(t) * length, a.Z + Mathf.Sin(t) * length); if (d.IsOpen(b, 3)) return b; }
            throw new System.Exception("no end for the line");
        }

        [Test]
        public void AFingerDigsATunnelAndUnitsWalkThroughIt()
        {
            Begin("dorrim.1");
            V2 a = d.Open(16, 3), b = Line(a, 26);
            int ways = d.Sim.Passages.Count;
            Finger(a, b);
            Assert.AreEqual(1, d.All(CommandType.DigTunnel).Length);
            Assert.AreEqual(ways + 1, d.Sim.Passages.Count, "refused: " + d.Stage.LastRefusal);
            PassageState way = d.Sim.Passages.Last();
            d.Stage.Speed = 8; for (int i = 0; i < 1200 && way.Progress < 1; i++) d.Frames(1); d.Stage.Speed = 1;
            Assert.AreEqual(1, way.Progress);
            Assert.Contains("tunnel.open", d.Audio.Played);
            Assert.Greater(d.Stage.Passages.Shown, 0);

            int id = SimDev.Spawn(d.Sim, UnitKind.Axeguard, Team.Player, new V2(a.X + 1, a.Z + 1)); d.Frames(3);
            d.Stage.Field.Units.Find(id).Selected = true; d.Stage.Field.Selected.Add(id);
            d.Draw(d.Unit(id).Pos, a);
            Assert.AreEqual(CommandType.UsePassage, d.Stage.LastCommand.Type);
            Assert.AreEqual(way.Id, d.Stage.LastCommand.Target);
            bool below = false;
            d.Stage.Speed = 4; for (int i = 0; i < 1200 && !(below && !d.Unit(id).Below); i++) { d.Frames(1); below |= d.Unit(id).Below; } d.Stage.Speed = 1;
            Assert.IsTrue(below);
            Assert.Less((d.Unit(id).Pos - b).Length, 6, "he did not come out at the other end");
        }

        [Test]
        public void ShortLinesDigNothing()
        {
            Begin("dorrim.1");
            V2 a = d.Open(16, 3);
            Finger(a, new V2(a.X + 0.5f, a.Z));
            Assert.AreEqual("", d.Note(Side.Right), "a touch is no line");
            Finger(a, Line(a, 6));
            Assert.AreEqual("Too short", d.Note(Side.Right));
            Assert.AreEqual(0, d.All(CommandType.DigTunnel).Length);
        }

        [Test]
        public void APushAtTheBeginningOfALineIsWind()
        {
            Begin("dorrim.1");
            V2 a = d.Open(16, 3);
            d.Point(d.Right, a); d.Right.Pose = PowerPose.OpenPalm; d.Hands.Finger = d.World(a); d.Frames(3);
            d.Hands.Wind = Vector3.right; d.Frames(1);
            Assert.AreEqual(CommandType.CastWind, d.Stage.LastCommand.Type);
            d.Hands.Finger = null; d.Frames(12);
            Assert.AreEqual(0, d.All(CommandType.DigTunnel).Length);
        }

        void Prepare(BuildingKind kind)
        {
            d.Hands.BuildPalmOpen = true; d.Frames(20);
            Item item = d.Stage.Palm.ItemOf(kind.ToString());
            Assert.IsNotNull(item, kind + " is not in the palm");
            d.Pinch(d.Right, item); d.Up(d.Right); d.Hands.BuildPalmOpen = false; d.Seconds(0.5f);
        }

        [Test]
        public void ABuildingIsMadeInTheHandAndStampedIntoTheGround()
        {
            Begin("dorrim.1");
            V2 at = d.FreePlace(BuildingKind.Burrow);
            Prepare(BuildingKind.Burrow);
            Assert.IsTrue(d.Sim.Player.Preparing);
            d.Hands.Stamp = d.World(at); d.Frames(3);
            Assert.AreEqual(0, d.All(CommandType.StampBuilding).Length, "it is not ready");
            d.Stage.Speed = 8; for (int i = 0; i < 1200 && d.Sim.Player.PrepareProgress < 1; i++) d.Frames(1); d.Stage.Speed = 1;
            int before = d.Sim.Buildings.Count;
            d.Hands.Stamp = d.World(at); d.Hands.Meteor = d.World(at); d.Frames(6);       // even if both arrive, it is one stamp and no meteor
            Assert.AreEqual(1, d.All(CommandType.StampBuilding).Length);
            Assert.AreEqual(0, d.All(CommandType.CastMeteor).Length);
            Assert.AreEqual(before + 1, d.Sim.Buildings.Count, "refused: " + d.Stage.LastRefusal);
            Assert.AreEqual(1, d.Sim.Buildings.Last().BuildProgress);
            Assert.Contains("building.stamp", d.Audio.Played);
        }

        [Test]
        public void ThePreparedBuildingCanBeCarriedOrGivenBack()
        {
            Begin("dorrim.1");
            int wood = d.Sim.Player.Wood, stone = d.Sim.Player.Stone;
            Prepare(BuildingKind.Burrow);
            Assert.Less(d.Sim.Player.Wood + d.Sim.Player.Stone, wood + stone);
            Prepare(BuildingKind.Burrow);
            Assert.IsFalse(d.Sim.Player.Preparing);
            Assert.AreEqual(wood + stone, d.Sim.Player.Wood + d.Sim.Player.Stone);
            Prepare(BuildingKind.Burrow);
            d.Stage.Speed = 8; for (int i = 0; i < 1200 && d.Sim.Player.PrepareProgress < 1; i++) d.Frames(1); d.Stage.Speed = 1; d.Frames(5);
            V2 at = d.FreePlace(BuildingKind.Burrow);
            d.Pinch(d.Right, d.Stage.Palm.ItemOf("ready"));
            Assert.IsTrue(d.Stage.Palm.Carrying);
            d.Point(d.Right, at); d.Frames(4); d.Up(d.Right); d.Frames(6);
            Assert.AreEqual(1, d.All(CommandType.StampBuilding).Length);
            Assert.IsFalse(d.Sim.Player.Preparing);
        }

        [Test]
        public void AWallGoesFromPointToPoint()
        {
            Begin("dorrim.1");
            d.Sim.Player.Age = 3;
            V2 a = d.Open(18, 4), b = Line(a, 12);
            d.Hands.BuildPalmOpen = true; d.Frames(20);
            d.Pinch(d.Right, d.Stage.Palm.ItemOf("StoneWall")); d.Hands.BuildPalmOpen = false;
            Assert.AreEqual(LandTool.What.Wall, d.Stage.Tool.Now);
            d.Point(d.Right, a); d.Frames(3); d.Up(d.Right); d.Frames(3);
            Assert.AreEqual(0, d.All(CommandType.BuildWall).Length, "one end is no wall");
            d.Point(d.Right, b); d.Frames(3); d.Down(d.Right); d.Frames(3); d.Up(d.Right); d.Frames(6);
            Assert.AreEqual(1, d.All(CommandType.BuildWall).Length);
            Assert.Greater(d.Sim.Buildings.Count(w => w.Kind == BuildingKind.StoneWall && w.Team == Team.Player), 3, "refused: " + d.Stage.LastRefusal);
            d.Hands.ClearSelectionDown = true; d.Frames(2);
            Assert.AreEqual(LandTool.What.None, d.Stage.Tool.Now);
        }

        [Test]
        public void APinchOpensAndClosesAGate()
        {
            Begin("dorrim.1");
            V2 p = d.Open(26, 7);
            int id = SimDev.Build(d.Sim, BuildingKind.StoneGate, Team.Player, p); d.Frames(5);
            bool open = d.Sim.Buildings.First(b => b.Id == id).GateOpen;
            d.Point(d.Right, d.World(p) + Vector3.up * 2); d.Frames(1); d.Down(d.Right); d.Frames(1); d.Up(d.Right); d.Frames(6);
            Assert.AreEqual(CommandType.ToggleGate, d.Stage.LastCommand.Type);
            Assert.AreNotEqual(open, d.Sim.Buildings.First(b => b.Id == id).GateOpen);
        }

        // ---- Gorrak ----

        int[] Warriors(int n, out V2 at)
        {
            at = d.Open(16, 4);
            var ids = new int[n];
            for (int i = 0; i < n; i++) ids[i] = SimDev.Spawn(d.Sim, UnitKind.GorrakWarrior, Team.Player, new V2(at.X + i % 3 * 1.5f, at.Z + i / 3 * 1.5f));
            d.Frames(3);
            foreach (int id in ids) { d.Stage.Field.Units.Find(id).Selected = true; d.Stage.Field.Selected.Add(id); }
            return ids;
        }

        void Take(int id) { d.Point(d.Right, d.World(d.Unit(id).Pos) + Vector3.up * 0.9f); d.Frames(1); d.Down(d.Right); d.Frames(8); Assert.AreEqual(Activity.Held, d.Unit(id).Activity); }

        [Test]
        public void ThrownWarriorsFlyTogether()
        {
            Begin("gorrak.1");
            int[] ids = Warriors(8, out V2 at);
            Take(ids[0]);
            d.Hands.Throw = new Vector3(2.4f, 0.6f, 0); d.Frames(1);        // the pinch may still be held (mouse)
            Command c = d.Stage.LastCommand;
            Assert.AreEqual(CommandType.ThrowUnits, c.Type);
            Assert.AreEqual(ids[0], c.Units[0]);
            Assert.AreEqual(Rules.ThrowMost, c.Units.Length);
            Assert.LessOrEqual((c.Point - at).Length, Rules.ThrowMax + 0.1f);
            d.Up(d.Right); d.Frames(6);
            Assert.AreEqual(0, d.All(CommandType.Drop).Length);
            Assert.AreEqual(Activity.Thrown, d.Unit(ids[0]).Activity, "refused: " + d.Stage.LastRefusal);
            d.Seconds(4);
            Assert.Greater(d.Unit(ids[0]).Pos.X - at.X, 5);
            Assert.Contains("unit.land", d.Audio.Played);
        }

        [Test]
        public void ASlowHandPutsHimDown()
        {
            Begin("gorrak.1");
            int[] ids = Warriors(1, out V2 at);
            Take(ids[0]);
            d.Point(d.Right, new V2(at.X, at.Z)); d.Frames(3); d.Up(d.Right); d.Frames(6);
            Assert.AreEqual(0, d.All(CommandType.ThrowUnits).Length);
            Assert.AreEqual(1, d.All(CommandType.Drop).Length);
        }

        [Test]
        public void WhoMayNotFlyDoesNotHangInTheAir()
        {
            Begin("gorrak.1");
            int[] ids = Warriors(1, out V2 at);
            Take(ids[0]); d.Hands.Throw = new Vector3(1.5f, 0.6f, 0); d.Frames(1); d.Up(d.Right); d.Seconds(3.5f);
            Take(ids[0]); d.Hands.Throw = new Vector3(1.5f, 0.6f, 0); d.Frames(1); d.Up(d.Right); d.Seconds(1);
            Assert.AreEqual(2, d.All(CommandType.ThrowUnits).Length);
            Assert.AreEqual(RefuseReason.Cooldown, d.Stage.LastRefusal);
            Assert.AreNotEqual(Activity.Held, d.Unit(ids[0]).Activity);
        }

        [Test]
        public void NobodyThrowsTheHearthfolk()
        {
            Begin("hearth.1");
            int id = d.First(UnitKind.Swordsman).Id;
            Take(id); d.Hands.Throw = new Vector3(3, 1, 0); d.Frames(2);
            Assert.AreEqual(0, d.All(CommandType.ThrowUnits).Length);
            Assert.AreEqual(Activity.Held, d.Unit(id).Activity);
        }
    }
}
