// dorrim.1 "Copperdeep": two maps in one, above and below. The deep hall lies behind closed rock in the north-east of the same plane.
// Only passages lead there: two old ones of the land, and those that the player digs. The raiders use the old ones too: they come out
// of the western one in waves, and later also out of the eastern one. Miners are held prisoner in the deep hall.
using CM.Core;

namespace CM.Missions
{
    public static class CopperDeep
    {
        public static readonly V2 Home = new V2(56, 56), Deep = new V2(204, 200), Prison = new V2(228, 232);
        /// The two old ways: above, below.
        public static readonly V2 WestAbove = new V2(112, 150), WestBelow = new V2(158, 206), EastAbove = new V2(204, 104), EastBelow = new V2(216, 152);

        public static ValleyData Valley() => new ValleyData
        {
            Id = "copperdeep", Climate = Climate.CopperMountain,
            Hall = Home, HallRally = new V2(64, 64), Shrine = new V2(24, 92), Totem = Deep, CampGate = new V2(192, 190),
            Gold = new[] { new V2(86, 50), new V2(150, 60), new V2(176, 226) }, Stone = new[] { new V2(50, 86), new V2(120, 96), new V2(234, 176) },
            Forests = new[] { new Forest(30, 40, 12, 40), new Forest(110, 34, 13, 40), new Forest(60, 130, 14, 44) },
            Berries = new[] { new Circle(74, 32, 4.5f), new Circle(84, 84, 4.5f) },
            Hills = new[] { new Hill(90, 100, 30, 6), new Hill(24, 92, 20, 6) },
            // the wall between above and below: from the northern edge to the eastern edge without a gap
            Ridges = new[] { new Ridge(128, 256, 134, 176, 7, 20), new Ridge(134, 176, 178, 132, 8, 22), new Ridge(178, 132, 256, 126, 7, 20) },
            Caves = new[] { new Circle(196, 194, 62) },
            Rocks = new[] { new Circle(174, 184, 4), new Circle(212, 226, 5) }
        };

        public static MissionData Mission() => new MissionData
        {
            Id = "dorrim.1", ValleyId = "copperdeep", Number = 1, Race = Race.Dorrim, EnemyRace = Race.Gorrak,
            NameId = "mission.dorrim.1.name", IntroId = "mission.dorrim.1.intro",
            Home = Home, Rally = new V2(64, 64), WorkersAt = new V2(60, 68), SoldiersAt = new V2(70, 56), HeroAt = new V2(66, 66),
            Workers = 5, Food = 300, Wood = 300, Gold = 150, Stone = 100, LastAge = 3,
            Buildings = new[]
            {
                new StartBuilding { Kind = BuildingKind.WarTotem, Team = Team.Enemy, Pos = Deep },
                new StartBuilding { Kind = BuildingKind.EnemyHut, Team = Team.Enemy, Pos = new V2(188, 212) },
                new StartBuilding { Kind = BuildingKind.EnemyHut, Team = Team.Enemy, Pos = new V2(220, 194) }
            },
            Units = new[]
            {
                new StartUnit { Kind = UnitKind.Miner, Team = Team.Neutral, Pos = Prison, Count = 5 },
                new StartUnit { Kind = UnitKind.Skrit, Team = Team.Enemy, Pos = new V2(222, 226), Count = 3, Order = MissionOrder.Guard }
            },
            Passages = new[] { new StartPassage { A = WestAbove, B = WestBelow, Team = Team.Neutral }, new StartPassage { A = EastAbove, B = EastBelow, Team = Team.Neutral } },
            WinBuilding = 0, GarrisonAt = Deep, Garrison = ValleyData.Raiders(gorrak: 4, slinger: 3), WavesFrom = new V2(108, 154), FleeTo = new V2(248, 248),
            Waves = new[]
            {
                new WaveInfo { Time = 240, Units = ValleyData.Raiders(skrit: 4) },
                new WaveInfo { Time = 420, Units = ValleyData.Raiders(skrit: 5, slinger: 2) },
                new WaveInfo { Time = 600, Units = ValleyData.Raiders(gorrak: 3, slinger: 2) },
                new WaveInfo { Time = 780, Units = ValleyData.Raiders(gorrak: 4, slinger: 3) },
                new WaveInfo { Time = 960, Units = ValleyData.Raiders(gorrak: 5, slinger: 4, troll: 1) }
            },
            LaterEvery = 160, LaterWave = 4,
            Goals = new[] { new GoalData { TextId = "mission.dorrim.1.goal.0" }, new GoalData { TextId = "mission.dorrim.1.goal.1", Optional = true } },
            Hints = new[] { "mission.dorrim.1.hint.0", "mission.dorrim.1.hint.1", "mission.dorrim.1.hint.2", "mission.dorrim.1.hint.3" },
            Logic = () => new Logic()
        };

        sealed class Logic : MissionLogic
        {
            const int East = 0;                     // host.Numbers: how many groups have come out of the eastern way
            const float EastFirst = 690, EastEvery = 200, Warning = 20;

            public override void Step(IMissionHost h)
            {
                int tick = h.Sim.Tick;
                if (tick == 40) Tools.HintOnce(h, 0);
                if (h.Sim.Time > 260) Tools.HintOnce(h, 1);
                if (tick % 20 == 5 && !h.Sim.Goals[1].Done && Tools.Join(h, Prison, 8) > 0) h.SetGoal(1, 1);
                if (tick % 20 == 9) EasternWay(h);
                if (tick % 20 == 13 && Tools.Nearest(h, Deep, Team.Player, 50) != null) Tools.HintOnce(h, 3);
                Tools.ShowPlace(h, 0, Deep, 6);
            }

            static void EasternWay(IMissionHost h)
            {
                float due = EastFirst + EastEvery * h.Numbers[East], time = h.Sim.Time;
                if (time >= due - Warning && time < due - Warning + 1) { h.Sign(MissionSigns.Danger, EastAbove, Warning); Tools.HintOnce(h, 2); }
                if (time < due) return;
                h.Numbers[East]++;
                Tools.Send(h, UnitKind.FangRider, 2 + h.Numbers[East], EastAbove + new V2(-4, -4), MissionOrder.Raid);
            }

            public override void Event(IMissionHost h, in SimEvent e) { if (e.Type == SimEventType.Won) h.SetGoal(0, 1); }
        }
    }
}