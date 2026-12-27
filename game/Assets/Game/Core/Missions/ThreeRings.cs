// dorrim.2 "Three Rings": a siege. Three rings of rock around the totem, each with one gate. In each ring stands a yard of the raiders,
// and what comes out against the village depends on the yards that still stand: warriors from the first ring, slingers from the second,
// trolls from the third. The Dorrim may break the gates or go under the rock.
using CM.Core;

namespace CM.Missions
{
    public static class ThreeRings
    {
        public static readonly V2 Home = new V2(40, 44), Middle = new V2(182, 182);
        public static readonly V2[] Gates = { new V2(105, 151), new V2(151, 135), new V2(167, 167) };

        public static ValleyData Valley() => new ValleyData
        {
            Id = "threerings", Climate = Climate.CopperMountain,
            Hall = Home, HallRally = new V2(48, 52), Shrine = new V2(20, 84), Totem = Middle, CampGate = new V2(168, 168),
            Gold = new[] { new V2(70, 40), new V2(96, 48), new V2(40, 110), new V2(120, 60) }, Stone = new[] { new V2(30, 24), new V2(84, 84), new V2(210, 60) },
            Forests = new[] { new Forest(20, 60, 11, 34), new Forest(76, 20, 13, 44), new Forest(60, 160, 14, 44), new Forest(180, 40, 14, 40) },
            Berries = new[] { new Circle(58, 70, 4.5f), new Circle(26, 94, 4.5f) },
            Hills = new[] { new Hill(182, 182, 40, 6), new Hill(20, 84, 20, 5) },
            // Gates (6 m) stand in the gaps.
            Ridges = new[]
            {
                new Ridge(105, 256, 105, 157.5f, 3.5f, 9), new Ridge(105, 144.5f, 105, 105, 3.5f, 9), new Ridge(105, 105, 256, 105, 3.5f, 9),
                new Ridge(134, 256, 134, 135, 3, 9), new Ridge(134, 135, 145, 135, 3, 9), new Ridge(157, 135, 256, 135, 3, 9),
                new Ridge(161, 256, 161, 173, 2.6f, 8), new Ridge(173, 161, 256, 161, 2.6f, 8)
            }
        };

        public static MissionData Mission() => new MissionData
        {
            Id = "dorrim.2", ValleyId = "threerings", Number = 2, Race = Race.Dorrim, EnemyRace = Race.Gorrak,
            NameId = "mission.dorrim.2.name", IntroId = "mission.dorrim.2.intro",
            Home = Home, Rally = new V2(48, 52), WorkersAt = new V2(44, 58), SoldiersAt = new V2(56, 44), HeroAt = new V2(52, 54),
            Workers = 6, Soldiers = 4, Food = 500, Wood = 600, Gold = 500, Stone = 250, Age = 2, LastAge = 3,
            Buildings = new[]
            {
                new StartBuilding { Kind = BuildingKind.WarTotem, Team = Team.Enemy, Pos = Middle },
                new StartBuilding { Kind = BuildingKind.SpikeGate, Team = Team.Enemy, Pos = Gates[0], QuarterTurns = 1 },
                new StartBuilding { Kind = BuildingKind.SpikeGate, Team = Team.Enemy, Pos = Gates[1] },
                new StartBuilding { Kind = BuildingKind.SpikeGate, Team = Team.Enemy, Pos = Gates[2] },
                new StartBuilding { Kind = BuildingKind.WarPit, Team = Team.Enemy, Pos = new V2(120, 194) },
                new StartBuilding { Kind = BuildingKind.SlingPit, Team = Team.Enemy, Pos = new V2(188, 148) },
                new StartBuilding { Kind = BuildingKind.DrumYard, Team = Team.Enemy, Pos = new V2(206, 200) },
                new StartBuilding { Kind = BuildingKind.SkullTower, Team = Team.Enemy, Pos = new V2(120, 164) },
                new StartBuilding { Kind = BuildingKind.SkullTower, Team = Team.Enemy, Pos = new V2(146, 152) },
                new StartBuilding { Kind = BuildingKind.EnemyHut, Team = Team.Enemy, Pos = new V2(176, 206) }
            },
            Units = new[]
            {
                new StartUnit { Kind = UnitKind.Skrit, Team = Team.Enemy, Pos = new V2(116, 156), Count = 4, Order = MissionOrder.Guard },
                new StartUnit { Kind = UnitKind.GorrakWarrior, Team = Team.Enemy, Pos = new V2(150, 148), Count = 3, Order = MissionOrder.Guard }
            },
            WinBuilding = 0, GarrisonAt = Middle, Garrison = ValleyData.Raiders(gorrak: 3, slinger: 2, troll: 1), WavesFrom = new V2(84, 236), FleeTo = new V2(248, 248),
            Waves = new[]
            {
                new WaveInfo { Time = 220, Units = ValleyData.Raiders(skrit: 4) },
                new WaveInfo { Time = 400, Units = ValleyData.Raiders(skrit: 4) },
                new WaveInfo { Time = 580, Units = ValleyData.Raiders(skrit: 4) },
                new WaveInfo { Time = 760, Units = ValleyData.Raiders(skrit: 5) },
                new WaveInfo { Time = 940, Units = ValleyData.Raiders(skrit: 5) }
            },
            LaterEvery = 185, LaterWave = 4, Hour = 1.5f,
            Goals = new[] { new GoalData { TextId = "mission.dorrim.2.goal.0", Need = 3, Optional = true }, new GoalData { TextId = "mission.dorrim.2.goal.1" } },
            Hints = new[] { "mission.dorrim.2.hint.0", "mission.dorrim.2.hint.1", "mission.dorrim.2.hint.2" },
            Logic = () => new Logic()
        };

        sealed class Logic : MissionLogic
        {
            const int Rings = 0, Due = 1, Wave = 2;             // host.Numbers. Due: the tick at which the next wave sets out, 0 = none
            const int FirstGate = 1, FirstYard = 4;             // index in Buildings

            public override void Step(IMissionHost h)
            {
                int tick = h.Sim.Tick;
                if (tick == 40) Tools.HintOnce(h, 0);
                if (h.Sim.Time > 200) Tools.HintOnce(h, 1);
                if (h.Numbers[Due] > 0 && tick >= h.Numbers[Due]) { h.Numbers[Due] = 0; FromTheYards(h, h.Numbers[Wave]); }
                Tools.ShowPlace(h, 1, Middle, 6);
            }

            bool Stands(IMissionHost h, int index) => h.Building(h.StartedBuilding(index)) != null;

            /// Each yard that still stands sends its own people with the wave.
            void FromTheYards(IMissionHost h, int wave)
            {
                V2 at = h.Sim.Mission.WavesFrom + new V2(0, 9);
                int more = System.Math.Min(wave, 6);
                if (Stands(h, FirstYard)) Tools.Send(h, UnitKind.GorrakWarrior, more / 2 + 1, at, MissionOrder.Raid);
                if (Stands(h, FirstYard + 1) && wave >= 2) Tools.Send(h, UnitKind.Slinger, more / 2 + 1, at + new V2(-9, 0), MissionOrder.Raid);
                if (Stands(h, FirstYard + 2) && wave >= 4) Tools.Send(h, UnitKind.Troll, wave >= 7 ? 2 : 1, at + new V2(9, 0), MissionOrder.Raid);
            }

            public override void Event(IMissionHost h, in SimEvent e)
            {
                if (e.Type == SimEventType.Won) h.SetGoal(1, 1);
                else if (e.Type == SimEventType.WaveStarted) { h.Numbers[Wave] = e.A; h.Numbers[Due] = h.Sim.Tick + (int)(e.Value * Rules.StepsPerSecond) + 1; }
                else if (e.Type == SimEventType.BuildingDestroyed)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        if (h.StartedBuilding(FirstGate + i) == e.A) h.SetGoal(0, ++h.Numbers[Rings]);
                        if (h.StartedBuilding(FirstYard + i) == e.A) Tools.HintOnce(h, 2);
                    }
                }
            }
        }
    }
}