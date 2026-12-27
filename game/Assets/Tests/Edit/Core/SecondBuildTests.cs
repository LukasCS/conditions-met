// What package 20 added to the rules: peoples as data, special commands, the save of a simulation. OWNER: package 21.
using System;
using System.Linq;
using CM.Core;
using NUnit.Framework;

namespace CM.Tests.CoreTests
{
    public class SecondBuildTests
    {
        static ISim Make(Race race) => SimFactory.Create(new MatchSetup { Race = race, WavesWaitForTutorial = false });
        static int[] Ids(ISim s, Func<UnitState, bool> who) => s.Units.Where(u => u.Team == Team.Player && who(u)).Select(u => u.Id).ToArray();

        [Test]
        public void EveryKindIsInTheListsAndHasRules()
        {
            foreach (UnitKind k in Enum.GetValues(typeof(UnitKind))) { Assert.IsNotNull(Peoples.Of(k), k.ToString()); Assert.IsTrue(Rules.Exists(k), k.ToString()); Assert.Greater(Rules.Of(k).Hp, 0, k.ToString()); }
            foreach (BuildingKind k in Enum.GetValues(typeof(BuildingKind))) { Assert.IsNotNull(Peoples.Of(k), k.ToString()); Assert.IsTrue(Rules.Exists(k), k.ToString()); Assert.Greater(Rules.Of(k).Hp, 0, k.ToString()); }
        }

        [Test]
        public void EveryPeopleStartsAndTrains([Values] Race race)
        {
            ISim s = Make(race);
            UnitKind worker = Peoples.Unit(race, UnitRole.Worker);
            Assert.AreEqual(3, Ids(s, u => u.Kind == worker).Length);
            BuildingState hall = s.Buildings.First(b => b.Team == Team.Player && b.Kind == Peoples.Building(race, BuildingRole.Hall));
            s.Player.Food = 500;
            Assert.AreEqual(RefuseReason.None, T.Try(s, new Command { Type = CommandType.Train, Unit = worker, Target = hall.Id }));
            Assert.IsTrue(T.RunUntil(s, 60, () => Ids(s, u => u.Kind == worker).Length == 4));
        }

        [Test]
        public void SaveGoesOnInTheSameWay([Values] Race race)
        {
            ISim s = Make(race);
            T.Run(s, 330);
            ISim t = SimSave.Read(SimSave.Unpack(SimSave.Pack(SimSave.Write(s))));
            Assert.AreEqual(s.StateHash(), t.StateHash());
            for (int i = 0; i < 2000; i++) { s.Step(); t.Step(); }
            Assert.AreEqual(s.StateHash(), t.StateHash());
        }

        [Test]
        public void DamagedAndOldSavesAreRefused()
        {
            byte[] good = SimSave.Write(Make(Race.Hearthfolk));
            Assert.Catch(() => SimSave.Read(good.Take(good.Length / 2).ToArray()));
            Assert.Catch(() => SimSave.Read(new byte[40]));
            byte[] old = (byte[])good.Clone(); old[4] = 99;
            Assert.AreEqual(99, Assert.Throws<OldSaveException>(() => SimSave.Read(old)).Version);
        }

        [Test]
        public void SpecialsOfTheLiraen()
        {
            ISim s = Make(Race.Liraen);
            s.Player.Wood = 500;
            int trees = s.Nodes.Count(n => n.Kind == ResourceKind.Wood && n.Amount > 0);
            Assert.AreEqual(RefuseReason.None, T.Try(s, new Command { Type = CommandType.PlantTree, Point = new V2(80, 60) }));
            NodeState tree = s.Nodes.First(n => n.Kind == ResourceKind.Wood && n.Amount > 0 && (n.Pos - new V2(80, 60)).Length < 2);
            Assert.AreEqual(trees + 1, s.Nodes.Count(n => n.Kind == ResourceKind.Wood && n.Amount > 0));
            Assert.AreEqual(RefuseReason.NotReady, T.Try(s, new Command { Type = CommandType.WakeTree, Target = tree.Id }), "a seed is not a tree yet");
            T.Run(s, 91);
            Assert.AreEqual(Rules.TreeWood, tree.Amount);
            s.Player.Food = 500;
            Assert.AreEqual(RefuseReason.None, T.Try(s, new Command { Type = CommandType.WakeTree, Target = tree.Id }));
            Assert.AreEqual(1, Ids(s, u => u.Kind == UnitKind.WalkingTree).Length);
            BuildingState hall = s.Buildings.First(b => b.Team == Team.Player);
            V2 before = hall.Pos;
            Assert.AreEqual(RefuseReason.None, T.Try(s, new Command { Type = CommandType.MoveBuilding, Target = hall.Id, Point = new V2(80, 50) }));
            Assert.IsTrue(T.RunUntil(s, 240, () => hall.Motion == BuildingMotion.Fixed && (hall.Pos - before).Length > 8), "the Hall did not walk and settle, " + hall.Motion);
        }

        [Test]
        public void SpecialsOfTheDorrim()
        {
            ISim s = Make(Race.Dorrim);
            s.Player.Food = s.Player.Wood = s.Player.Gold = s.Player.Stone = 2000;
            Assert.AreEqual(RefuseReason.None, T.Try(s, new Command { Type = CommandType.DigTunnel, Path = new[] { new V2(76, 60), new V2(100, 60) } }));
            Assert.IsTrue(T.RunUntil(s, 120, () => s.Passages[0].Progress >= 1));
            int man = Ids(s, u => true)[0];
            Assert.AreEqual(RefuseReason.None, T.Try(s, new Command { Type = CommandType.UsePassage, Target = s.Passages[0].Id, Units = new[] { man } }));
            Assert.IsTrue(T.RunUntil(s, 60, () => T.Unit(s, man).Below), "never went in");
            Assert.IsTrue(T.RunUntil(s, 60, () => !T.Unit(s, man).Below)); Assert.Less((T.Unit(s, man).Pos - new V2(100, 60)).Length, 5);
            BuildingKind house = Peoples.Building(Race.Dorrim, BuildingRole.House);
            Assert.AreEqual(RefuseReason.None, T.Try(s, new Command { Type = CommandType.PrepareBuilding, Building = house }));
            Assert.IsTrue(T.RunUntil(s, 120, () => s.Player.PrepareProgress >= 1));
            Assert.AreEqual(RefuseReason.None, T.Try(s, new Command { Type = CommandType.StampBuilding, Point = new V2(80, 48) }));
            Assert.AreEqual(1, s.Buildings.First(b => b.Kind == house).BuildProgress);
        }

        [Test]
        public void SpecialsOfTheGorrakAndHearthfolk()
        {
            ISim s = Make(Race.Gorrak);
            int[] two = Ids(s, u => true).Take(2).ToArray();
            V2 to = T.Unit(s, two[0]).Pos + new V2(14, 0);
            Assert.AreEqual(RefuseReason.None, T.Try(s, new Command { Type = CommandType.ThrowUnits, Units = two, Point = to }));
            Assert.IsTrue(T.RunUntil(s, 2, () => T.Unit(s, two[0]).Height > 1), "it does not fly");
            Assert.IsTrue(T.RunUntil(s, 10, () => T.Unit(s, two[0]).Height == 0)); Assert.Less((T.Unit(s, two[0]).Pos - to).Length, 5);
            Assert.AreEqual(RefuseReason.NotThisPeople, T.Try(s, new Command { Type = CommandType.RaiseBanner, Point = to }));

            ISim h = Make(Race.Hearthfolk);
            Assert.AreEqual(RefuseReason.None, T.Try(h, new Command { Type = CommandType.RaiseBanner, Point = new V2(70, 70) })); Assert.IsTrue(h.Player.BannerUp);
            h.Player.Age = 4; h.Player.Food = h.Player.Wood = h.Player.Gold = h.Player.Stone = 5000;
            Assert.AreEqual(RefuseReason.None, T.Try(h, new Command { Type = CommandType.BuildWall, Building = BuildingKind.Wall, Path = new[] { new V2(76, 44), new V2(92, 44) } }));
            Assert.Greater(h.Buildings.Count(b => b.Kind == BuildingKind.Wall), 1);
            int gate = SimDev.Build(h, BuildingKind.Gate, Team.Player, new V2(80, 60));
            Assert.AreEqual(RefuseReason.None, T.Try(h, new Command { Type = CommandType.ToggleGate, Target = gate })); Assert.IsTrue(h.Buildings.First(b => b.Id == gate).GateOpen);
        }
    }
}
