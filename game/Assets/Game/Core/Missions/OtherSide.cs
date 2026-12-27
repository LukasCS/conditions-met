// gorrak.2 "The Other Side": the first valley, seen by those who came from the north. The land is that of hearth.1, and the village stands
// where the player had his own. It lives: villagers walk between their fields, and as long as the barracks and the range stand, new
// soldiers come out of them. Villagers run away from an attack; who lets them go has done the harder and the better thing.
using CM.Core;

namespace CM.Missions
{
    public static class OtherSide
    {
        public static readonly V2 Camp = new V2(200, 200), Hall = new V2(60, 60);

        public static MissionData Mission() => new MissionData
        {
            Id = "gorrak.2", ValleyId = "hearthmere", Number = 2, Race = Race.Gorrak, EnemyRace = Race.Hearthfolk,
            NameId = "mission.gorrak.2.name", IntroId = "mission.gorrak.2.intro",
            Home = Camp, Rally = new V2(188, 188), WorkersAt = new V2(176, 204), SoldiersAt = new V2(186, 182), HeroAt = new V2(184, 190),
            Workers = 5, Soldiers = 4, Food = 300, Wood = 250, Gold = 150, LastAge = 3,
            Buildings = new[]
            {
                new StartBuilding { Kind = BuildingKind.Hall, Team = Team.Enemy, Pos = Hall },
                new StartBuilding { Kind = BuildingKind.Barracks, Team = Team.Enemy, Pos = new V2(80, 66) },
                new StartBuilding { Kind = BuildingKind.ArcheryRange, Team = Team.Enemy, Pos = new V2(58, 84) },
                new StartBuilding { Kind = BuildingKind.House, Team = Team.Enemy, Pos = new V2(45, 57) },
                new StartBuilding { Kind = BuildingKind.House, Team = Team.Enemy, Pos = new V2(75, 47) },
                new StartBuilding { Kind = BuildingKind.Storehouse, Team = Team.Enemy, Pos = new V2(47, 77) },
                new StartBuilding { Kind = BuildingKind.Farm, Team = Team.Enemy, Pos = new V2(60, 46) },
                new StartBuilding { Kind = BuildingKind.Farm, Team = Team.Enemy, Pos = new V2(48, 44) },
                new StartBuilding { Kind = BuildingKind.Watchtower, Team = Team.Enemy, Pos = new V2(88, 94) },
                new StartBuilding { Kind = BuildingKind.BeastHut, Team = Team.Player, Pos = new V2(187, 207) }
            },
            Units = new[] { new StartUnit { Kind = UnitKind.Villager, Team = Team.Enemy, Pos = new V2(52, 50), Count = 6 } },
            WinBuilding = 0, GarrisonAt = new V2(82, 84), FleeTo = new V2(8, 8),
            Garrison = new[] { UnitKind.Swordsman, UnitKind.Swordsman, UnitKind.Swordsman, UnitKind.Archer, UnitKind.Archer },
            WavesFrom = new V2(92, 100),
            Waves = new[]
            {
                new WaveInfo { Time = 270, Units = Of(UnitKind.Swordsman, 3), Ways = new[] { WaveWay.Bridge } },
                new WaveInfo { Time = 450, Units = Of(UnitKind.Swordsman, 3, UnitKind.Archer, 2), Ways = new[] { WaveWay.WestFord } },
                new WaveInfo { Time = 630, Units = Of(UnitKind.Rider, 4, UnitKind.Archer, 2), Ways = new[] { WaveWay.EastFord } },
                new WaveInfo { Time = 810, Units = Of(UnitKind.Swordsman, 5, UnitKind.Archer, 4), Ways = new[] { WaveWay.Bridge } },
                new WaveInfo { Time = 990, Units = Of(UnitKind.Swordsman, 5, UnitKind.Archer, 4, UnitKind.Knight, 2, UnitKind.Ram, 1), Ways = new[] { WaveWay.Bridge, WaveWay.WestFord } }
            },
            LaterEvery = 150, LaterWave = 4,
            Goals = new[] { new GoalData { TextId = "mission.gorrak.2.goal.0" }, new GoalData { TextId = "mission.gorrak.2.goal.1", Optional = true } },
            Hints = new[] { "mission.gorrak.2.hint.0", "mission.gorrak.2.hint.1", "mission.gorrak.2.hint.2" },
            Logic = () => new Logic()
        };

        static UnitKind[] Of(params object[] kindAndCount)
        {
            var list = new System.Collections.Generic.List<UnitKind>();
            for (int i = 0; i < kindAndCount.Length; i += 2) for (int k = 0; k < (int)kindAndCount[i + 1]; k++) list.Add((UnitKind)kindAndCount[i]);
            return list.ToArray();
        }

        static readonly V2[] Fields = { new V2(60, 46), new V2(48, 44), new V2(42, 42), new V2(47, 70), new V2(38, 84), new V2(68, 68), new V2(74, 104) };

        sealed class Logic : MissionLogic
        {
            const int Killed = 0, Trained = 1;                // host.Numbers
            const int HallAt = 0, BarracksAt = 1, RangeAt = 2;   // index in Buildings
            const float TrainEvery = 50, Alarm = 34;
            const int MostSoldiers = 9;

            public override void Step(IMissionHost h)
            {
                int tick = h.Sim.Tick;
                if (tick == 40) Tools.HintOnce(h, 0);
                if (tick % 40 == 5) Village(h);
                if (Tools.Every(h, TrainEvery) && tick > 0) Train(h);
                if (tick % 20 == 9 && Tools.Nearest(h, Hall, Team.Player, 60) != null) Tools.HintOnce(h, 1);
                Tools.ShowPlace(h, 0, Hall, 8);
            }

            /// The villagers go about their day. When fighters come near they run away, out of the valley.
            static void Village(IMissionHost h)
            {
                var units = h.Sim.Units;
                for (int i = 0; i < units.Count; i++)
                {
                    UnitState u = units[i];
                    if (!Tools.Lives(u, Team.Enemy) || u.Kind != UnitKind.Villager) continue;
                    if (Tools.Nearest(h, u.Pos, Team.Player, Alarm) != null) h.Order(u.Id, MissionOrder.Leave, h.Sim.Mission.FleeTo);
                    else if (u.Activity == Activity.Idle && h.Random01() < 0.4f) h.Order(u.Id, MissionOrder.Walk, Fields[(int)(h.Random01() * Fields.Length)] + new V2(h.Random01() * 4 - 2, h.Random01() * 4 - 2));
                }
            }

            static void Train(IMissionHost h)
            {
                if (Tools.Count(h, Team.Enemy, k => k != UnitKind.Villager) >= MostSoldiers + h.Sim.Time / 200) return;
                bool barracks = h.Building(h.StartedBuilding(BarracksAt)) != null, range = h.Building(h.StartedBuilding(RangeAt)) != null;
                int n = h.Numbers[Trained]++;
                UnitKind kind = n % 3 == 2 ? UnitKind.Archer : n % 6 == 4 ? UnitKind.Spearman : UnitKind.Swordsman;
                if (kind == UnitKind.Archer ? !range : !barracks) return;
                Tools.Send(h, kind, 1, kind == UnitKind.Archer ? new V2(66, 88) : new V2(84, 74), MissionOrder.Guard, new V2(82, 84) + new V2(h.Random01() * 10 - 5, h.Random01() * 10 - 5));
            }

            public override void Event(IMissionHost h, in SimEvent e)
            {
                if (e.Type == SimEventType.UnitDied && e.B == (int)UnitKind.Villager) { h.Numbers[Killed]++; h.SetGoal(1, 0, false, true); }
                else if (e.Type == SimEventType.BuildingDestroyed && e.A == h.StartedBuilding(BarracksAt)) Tools.HintOnce(h, 2);
                else if (e.Type == SimEventType.Won) { h.SetGoal(0, 1); if (h.Numbers[Killed] == 0) h.SetGoal(1, 1); }
            }
        }
    }
}