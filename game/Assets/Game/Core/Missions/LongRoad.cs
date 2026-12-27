// gorrak.1 "The Long Road": the base never stops walking. From the north a line of glass comes; what it reaches breaks. The road goes
// south, around two walls of rock, and through the fence of the Hearthfolk. What they have in their stores is worth taking.
using System;
using CM.Core;

namespace CM.Missions
{
    public static class LongRoad
    {
        public static readonly V2 North = new V2(128, 220), South = new V2(150, 26);
        public const float Fence = 103;                          // z of the fence
        public const float SouthRadius = 16, GlassWaits = 70, GlassSpeed = 0.3f;        // seconds, metres in a second

        /// The points at which the road turns. A beast walks straight from one to the next.
        public static readonly V2[] Road = { new V2(196, 196), new V2(202, 158), new V2(76, 132), new V2(60, 98), new V2(108, 62), South };
        /// The three stores of the Hearthfolk.
        public static readonly V2[] Stores = { new V2(229, 181), new V2(27, 137), new V2(127, 81) };

        public static ValleyData Valley() => new ValleyData
        {
            Id = "longroad", Climate = Climate.GlassEdge,
            Hall = North, HallRally = new V2(140, 208), Shrine = new V2(84, 238), Totem = new V2(212, 60), CampGate = new V2(200, 62),
            Gold = new[] { new V2(100, 208), new V2(150, 120) }, Stone = new[] { new V2(222, 206), new V2(118, 124) },
            Forests = new[] { new Forest(70, 200, 13, 36), new Forest(236, 150, 13, 36), new Forest(120, 142, 10, 24), new Forest(30, 90, 13, 36), new Forest(196, 40, 14, 40) },
            Berries = new[] { new Circle(160, 206, 4.5f), new Circle(178, 142, 4.5f), new Circle(82, 72, 4.5f) },
            Hills = new[] { new Hill(40, 50, 34, 5), new Hill(216, 100, 30, 6) },
            Ridges = new[] { new Ridge(0, 176, 164, 172, 7, 17), new Ridge(256, 112, 100, 104, 7, 17), new Ridge(0, 106, 38, 102, 6, 15) },
            Rocks = new[] { new Circle(40, 226, 9), new Circle(236, 232, 9), new Circle(150, 154, 4), new Circle(150, 60, 4) }
        };

        public static MissionData Mission() => new MissionData
        {
            Id = "gorrak.1", ValleyId = "longroad", Number = 1, Race = Race.Gorrak, EnemyRace = Race.Hearthfolk,
            NameId = "mission.gorrak.1.name", IntroId = "mission.gorrak.1.intro",
            Home = North, Rally = new V2(140, 208), WorkersAt = new V2(108, 222), SoldiersAt = new V2(142, 206), HeroAt = new V2(136, 202),
            Workers = 5, Soldiers = 8, Food = 500, Wood = 200, Gold = 200,
            WavesFrom = new V2(234, 60), FleeTo = new V2(248, 30),
            Buildings = new[]
            {
                new StartBuilding { Kind = BuildingKind.Storehouse, Team = Team.Enemy, Pos = Stores[0] },
                new StartBuilding { Kind = BuildingKind.Storehouse, Team = Team.Enemy, Pos = Stores[1] },
                new StartBuilding { Kind = BuildingKind.Storehouse, Team = Team.Enemy, Pos = Stores[2] },
                // the fence between the rocks, with its gate and a tower behind it
                new StartBuilding { Kind = BuildingKind.Gate, Team = Team.Enemy, Pos = new V2(69, 103) },
                new StartBuilding { Kind = BuildingKind.Wall, Team = Team.Enemy, Pos = new V2(47, 103) }, new StartBuilding { Kind = BuildingKind.Wall, Team = Team.Enemy, Pos = new V2(49, 103) },
                new StartBuilding { Kind = BuildingKind.Wall, Team = Team.Enemy, Pos = new V2(51, 103) }, new StartBuilding { Kind = BuildingKind.Wall, Team = Team.Enemy, Pos = new V2(53, 103) },
                new StartBuilding { Kind = BuildingKind.Wall, Team = Team.Enemy, Pos = new V2(55, 103) }, new StartBuilding { Kind = BuildingKind.Wall, Team = Team.Enemy, Pos = new V2(57, 103) },
                new StartBuilding { Kind = BuildingKind.Wall, Team = Team.Enemy, Pos = new V2(59, 103) }, new StartBuilding { Kind = BuildingKind.Wall, Team = Team.Enemy, Pos = new V2(61, 103) },
                new StartBuilding { Kind = BuildingKind.Wall, Team = Team.Enemy, Pos = new V2(63, 103) }, new StartBuilding { Kind = BuildingKind.Wall, Team = Team.Enemy, Pos = new V2(65, 103) },
                new StartBuilding { Kind = BuildingKind.Wall, Team = Team.Enemy, Pos = new V2(73, 103) }, new StartBuilding { Kind = BuildingKind.Wall, Team = Team.Enemy, Pos = new V2(75, 103) },
                new StartBuilding { Kind = BuildingKind.Wall, Team = Team.Enemy, Pos = new V2(77, 103) }, new StartBuilding { Kind = BuildingKind.Wall, Team = Team.Enemy, Pos = new V2(79, 103) },
                new StartBuilding { Kind = BuildingKind.Wall, Team = Team.Enemy, Pos = new V2(81, 103) }, new StartBuilding { Kind = BuildingKind.Wall, Team = Team.Enemy, Pos = new V2(83, 103) },
                new StartBuilding { Kind = BuildingKind.Wall, Team = Team.Enemy, Pos = new V2(85, 103) }, new StartBuilding { Kind = BuildingKind.Wall, Team = Team.Enemy, Pos = new V2(87, 103) },
                new StartBuilding { Kind = BuildingKind.Wall, Team = Team.Enemy, Pos = new V2(89, 103) }, new StartBuilding { Kind = BuildingKind.Wall, Team = Team.Enemy, Pos = new V2(91, 103) },
                new StartBuilding { Kind = BuildingKind.Watchtower, Team = Team.Enemy, Pos = new V2(80, 92) },
                // the rest of the tribe, on its own beasts
                new StartBuilding { Kind = BuildingKind.WarPit, Team = Team.Player, Pos = new V2(158, 224) },
                new StartBuilding { Kind = BuildingKind.BeastHut, Team = Team.Player, Pos = new V2(127, 235) },
                new StartBuilding { Kind = BuildingKind.BeastHut, Team = Team.Player, Pos = new V2(145, 237) }
            },
            Units = new[]
            {
                new StartUnit { Kind = UnitKind.Swordsman, Team = Team.Enemy, Pos = new V2(222, 172), Count = 2, Order = MissionOrder.Guard },
                new StartUnit { Kind = UnitKind.Archer, Team = Team.Enemy, Pos = new V2(230, 170), Count = 1, Order = MissionOrder.Guard },
                new StartUnit { Kind = UnitKind.Swordsman, Team = Team.Enemy, Pos = new V2(34, 128), Count = 3, Order = MissionOrder.Guard },
                new StartUnit { Kind = UnitKind.Archer, Team = Team.Enemy, Pos = new V2(74, 94), Count = 3, Order = MissionOrder.Guard },
                new StartUnit { Kind = UnitKind.Spearman, Team = Team.Enemy, Pos = new V2(62, 92), Count = 3, Order = MissionOrder.Guard },
                new StartUnit { Kind = UnitKind.Swordsman, Team = Team.Enemy, Pos = new V2(122, 70), Count = 4, Order = MissionOrder.Guard },
                new StartUnit { Kind = UnitKind.Archer, Team = Team.Enemy, Pos = new V2(134, 68), Count = 2, Order = MissionOrder.Guard }
            },
            Weather = WeatherKind.Ash, WeatherAmount = 0.4f, Hour = 1,
            Goals = new[] { new GoalData { TextId = "mission.gorrak.1.goal.0" }, new GoalData { TextId = "mission.gorrak.1.goal.1", Need = 3, Optional = true } },
            Hints = new[] { "mission.gorrak.1.hint.0", "mission.gorrak.1.hint.1", "mission.gorrak.1.hint.2", "mission.gorrak.1.hint.3" },
            Logic = () => new Logic()
        };

        /// Where the line of glass is at this time, z in metres.
        public static float GlassLine(float time) => 256 - Math.Max(0, time - GlassWaits) * GlassSpeed;

        /// Values[0] = z of the line of glass, in metres. World and Battle read it from the event MissionSign 1 (Pos.Z), once in a second.
        sealed class Logic : MissionLogic
        {
            const int Line = 0;                                  // host.Values
            const float OldGate = 700;
            const int GateAt = 3, Walls = 20;                    // index in Buildings
            const int Taken = 0, Moment = 1, Riders = 2;         // host.Numbers

            public override void Begin(IMissionHost h)
            {
                h.Values[Line] = 256;
                BuildingState gate = h.Building(h.StartedBuilding(GateAt));
                if (gate != null) gate.Hp = OldGate;             // it has stood there for a long time
            }

            public override void Step(IMissionHost h)
            {
                int tick = h.Sim.Tick;
                if (tick == 40) Tools.HintOnce(h, 0);
                if (tick % 20 == 0) Glass(h);
                if (tick % 20 == 9) TheRoad(h);
                TheFence(h);
                if (tick % 20 == 13) FromTheSouth(h);
                Tools.ShowPlace(h, 0, South, SouthRadius);
            }

            static void Glass(IMissionHost h)
            {
                float line = h.Values[Line] = GlassLine(h.Sim.Time);
                if (line < 256) Tools.HintOnce(h, 1);
                h.Sign(MissionSigns.GlassLine, new V2(128, line));
                h.SetWeather(WeatherKind.Ash, Math.Min(0.9f, 0.4f + h.Sim.Time / 1600));
                h.SetHour(Math.Min(3, 1 + h.Sim.Time / 380));
                var units = h.Sim.Units; var buildings = h.Sim.Buildings;
                for (int i = units.Count - 1; i >= 0; i--) if (units[i].Pos.Z > line && units[i].Hp > 0) h.Damage(units[i].Id, 8);
                for (int i = buildings.Count - 1; i >= 0; i--) if (buildings[i].Pos.Z > line) h.Damage(buildings[i].Id, 60);
            }

            /// Beasts walk over people's huts, but this fence holds them as long as its gate stands. Then they trample what is left of it.
            static void TheFence(IMissionHost h)
            {
                bool closed = h.Building(h.StartedBuilding(GateAt)) != null;
                var buildings = h.Sim.Buildings;
                for (int i = buildings.Count - 1; i >= 0; i--)
                {
                    BuildingState b = buildings[i];
                    if (b.Team != Team.Player || b.Motion != BuildingMotion.Walking) continue;
                    float half = Rules.Of(b.Kind).Size / 2, before = b.Pos.Z - Fence;
                    if (closed)
                    {
                        if (before <= 0 || before > half + 3 || b.MoveGoal.Z > Fence + half + 2) continue;
                        h.Sim.Enqueue(new Command { Type = CommandType.SettleBuilding, Target = b.Id });
                        Tools.HintOnce(h, 3);
                    }
                    else if (Math.Abs(before) < half + 2)
                        for (int k = 0; k < Walls; k++)
                        {
                            BuildingState w = h.Building(h.StartedBuilding(GateAt + 1 + k));
                            if (w != null && Math.Abs(w.Pos.X - b.Pos.X) < half + 1) { h.Damage(w.Id, 100000); return; }      // one in a step; the list has changed now
                        }
                }
            }

            static void TheRoad(IMissionHost h)
            {
                if (h.Building(h.HallId) == null) return;
                V2 heart = h.Sim.Heart;
                if (Tools.Distance(heart, South) < SouthRadius) { h.SetGoal(0, 1); return; }
                int now = h.Numbers[Moment];
                if (now == 0 && heart.Z < 164) { h.Numbers[Moment] = 1; h.SetAnchor(2); }
                if (now == 1 && heart.Z < 96) { h.Numbers[Moment] = 2; h.SetAnchor(3); }
                if (heart.Z < 146) Tools.HintOnce(h, 3);
            }

            /// Riders of the Hearthfolk come against the herd, as soon as it is in their land.
            static void FromTheSouth(IMissionHost h)
            {
                int n = h.Numbers[Riders];
                if (h.Sim.Time < 200 + 130 * n) return;
                h.Numbers[Riders]++;
                V2 at = h.Sim.Heart.Z > 116 ? new V2(246, 126) : h.Sim.Mission.WavesFrom;
                Tools.Send(h, UnitKind.Rider, 2 + n / 2, at, MissionOrder.March, h.Sim.Heart);
                if (n >= 2) Tools.Send(h, UnitKind.Spearman, n / 2, at + new V2(0, 5), MissionOrder.March, h.Sim.Heart);
                h.Sign(MissionSigns.Danger, at, 0);
            }

            public override void Event(IMissionHost h, in SimEvent e)
            {
                if (e.Type != SimEventType.BuildingDestroyed || e.B != (int)BuildingKind.Storehouse || e.Pos.Z > h.Values[Line]) return;
                h.SetGoal(1, ++h.Numbers[Taken]);
                Tools.Loot(h, e.Pos, 250, 80, 100);
                Tools.HintOnce(h, 2);
            }
        }
    }
}