// liraen.1 "The Walking Wood": the forest has to go. Trees are pulled up and led over the river to a new grove, where they put down
// their roots again; at last the Heart tree itself gets up and walks there. An old tree is held by raiders and joins whoever frees it.
using CM.Core;

namespace CM.Missions
{
    public static class WalkingWood
    {
        public static readonly V2 Home = new V2(58, 62), Grove = new V2(196, 190), Elder = new V2(204, 118), Ford = new V2(130, 128);
        public const float GroveRadius = 17;

        public static ValleyData Valley() => new ValleyData
        {
            Id = "walkingwood", Climate = Climate.DeepForest,
            Hall = Home, HallRally = new V2(66, 70), Shrine = new V2(28, 108), Totem = new V2(210, 60), CampGate = new V2(200, 70),
            Gold = new[] { new V2(90, 60), new V2(150, 190) }, Stone = new[] { new V2(40, 28) },
            River = new[] { new V2(0, 220), new V2(80, 180), new V2(130, 128), new V2(170, 80), new V2(256, 0) },
            RiverFrom = new[] { new V2(-420, 360) }, RiverTo = new[] { new V2(420, -160) },
            HasBridge = false, Crossings = new[] { new Circle(130, 128, 8), new Circle(80, 180, 7) },
            Forests = new[] { new Forest(40, 88, 15, 60), new Forest(92, 92, 18, 80), new Forest(96, 28, 16, 60), new Forest(160, 150, 14, 46), new Forest(226, 130, 16, 60), new Forest(30, 170, 15, 50), new Forest(66, 138, 12, 40), new Forest(238, 214, 14, 40), new Forest(150, 36, 12, 30) },
            Berries = new[] { new Circle(40, 44, 4.5f), new Circle(76, 104, 4.5f) },
            Hills = new[] { new Hill(196, 190, 30, 3), new Hill(28, 108, 22, 6) }
        };

        public static MissionData Mission() => new MissionData
        {
            Id = "liraen.1", ValleyId = "walkingwood", Number = 1, Race = Race.Liraen, EnemyRace = Race.Gorrak,
            NameId = "mission.liraen.1.name", IntroId = "mission.liraen.1.intro",
            Home = Home, Rally = new V2(66, 70), WorkersAt = new V2(62, 74), SoldiersAt = new V2(72, 62), HeroAt = new V2(70, 70),
            Workers = 5, Food = 250, Wood = 300, Gold = 150,
            Units = new[]
            {
                new StartUnit { Kind = UnitKind.ElderTree, Team = Team.Neutral, Pos = Elder },
                new StartUnit { Kind = UnitKind.GorrakWarrior, Team = Team.Enemy, Pos = new V2(198, 112), Count = 3, Order = MissionOrder.Guard },
                new StartUnit { Kind = UnitKind.Slinger, Team = Team.Enemy, Pos = new V2(210, 110), Count = 2, Order = MissionOrder.Guard }
            },
            WavesFrom = new V2(224, 74), FleeTo = new V2(244, 60),
            Waves = new[]
            {
                new WaveInfo { Time = 240, Units = ValleyData.Raiders(skrit: 3), Ways = new[] { (WaveWay)0 } },
                new WaveInfo { Time = 400, Units = ValleyData.Raiders(skrit: 4, slinger: 1), Ways = new[] { (WaveWay)0 } },
                new WaveInfo { Time = 560, Units = ValleyData.Raiders(gorrak: 3, slinger: 2), Ways = new[] { (WaveWay)0 } },
                new WaveInfo { Time = 720, Units = ValleyData.Raiders(gorrak: 4, slinger: 3), Ways = new[] { (WaveWay)0, (WaveWay)1 } },
                new WaveInfo { Time = 880, Units = ValleyData.Raiders(gorrak: 5, slinger: 3, fang: 2, troll: 1), Ways = new[] { (WaveWay)0 } }
            },
            LaterEvery = 140, LaterWave = 4, Hour = 1,
            Goals = new[]
            {
                new GoalData { TextId = "mission.liraen.1.goal.0", Need = 8 },
                new GoalData { TextId = "mission.liraen.1.goal.1" },
                new GoalData { TextId = "mission.liraen.1.goal.2", Optional = true }
            },
            Hints = new[] { "mission.liraen.1.hint.0", "mission.liraen.1.hint.1", "mission.liraen.1.hint.2", "mission.liraen.1.hint.3" },
            Logic = () => new Logic()
        };

        sealed class Logic : MissionLogic
        {
            const int Rooted = 0, Moment = 1;       // host.Numbers

            public override void Step(IMissionHost h)
            {
                int tick = h.Sim.Tick;
                if (tick == 40) Tools.HintOnce(h, 0);
                if (tick % 10 == 0) PutDownRoots(h);
                if (tick % 20 == 5) TheHeart(h);
                if (tick % 20 == 9 && !h.Sim.Goals[2].Done)
                {
                    if (Tools.Join(h, Elder, 8) > 0) h.SetGoal(2, 1);
                    else if (h.Sim.Time > 150) Tools.HintOnce(h, 2);
                }
                if (Tools.Every(h, 1)) h.SetHour(System.Math.Min(3, 1 + h.Sim.Time / 500));      // from the morning to the evening
                Tools.ShowPlace(h, 0, Grove, GroveRadius);
                if (h.Sim.Goals[0].Done) Tools.ShowPlace(h, 1, Grove, GroveRadius);
            }

            /// A tree that has come to the grove becomes part of the new forest.
            static void PutDownRoots(IMissionHost h)
            {
                var units = h.Sim.Units;
                for (int i = 0; i < units.Count; i++)
                {
                    UnitState u = units[i];
                    if (!Tools.Lives(u, Team.Player) || u.Kind != UnitKind.WalkingTree || !Tools.Free(u) || Tools.Distance(u.Pos, Grove) > GroveRadius) continue;
                    if (!Soil(h, u.Pos, out V2 place)) return;
                    h.Remove(u.Id);
                    // The seed of the Liraen is the only way to a new tree in the simulation. The mission pays for it.
                    h.Sim.Player.Wood += Rules.SeedWood;
                    h.Sim.Enqueue(new Command { Type = CommandType.PlantTree, Point = place });
                    int n = ++h.Numbers[Rooted];
                    h.SetGoal(0, n);
                    h.Sign(MissionSigns.Rooted, place, n);
                    if (n == 1) Tools.HintOnce(h, 1);
                    if (n == 4 && h.Numbers[Moment] == 0) { h.Numbers[Moment] = 1; h.SetAnchor(3); }
                    return;        // one at a time, so that two never want the same place
                }
            }

            /// A free cell near p. The middle stays free for the Heart tree.
            static bool Soil(IMissionHost h, V2 p, out V2 place)
            {
                for (int r = 0; r <= 7; r++)
                    for (int z = -r; z <= r; z++)
                        for (int x = -r; x <= r; x++)
                        {
                            if (System.Math.Max(System.Math.Abs(x), System.Math.Abs(z)) != r) continue;
                            place = new V2(((int)(p.X / 2) + x) * 2 + 1, ((int)(p.Z / 2) + z) * 2 + 1);
                            float d = Tools.Distance(place, Grove);
                            if (d < 11 || d > GroveRadius + 4 || !h.Sim.Map.Walkable(place) || NodeAt(h, place)) continue;
                            return true;
                        }
                place = default;
                return false;
            }

            static bool NodeAt(IMissionHost h, V2 p)
            {
                var nodes = h.Sim.Nodes;
                for (int i = 0; i < nodes.Count; i++) if (nodes[i].Amount > 0 && (int)(nodes[i].Pos.X / 2) == (int)(p.X / 2) && (int)(nodes[i].Pos.Z / 2) == (int)(p.Z / 2)) return true;
                return false;
            }

            static void TheHeart(IMissionHost h)
            {
                BuildingState hall = h.Building(h.HallId);
                if (hall == null) return;
                h.SetGoal(1, hall.Motion == BuildingMotion.Fixed && Tools.Distance(hall.Pos, Grove) <= GroveRadius ? 1 : 0);
                if (h.Sim.Goals[0].Done) Tools.HintOnce(h, 3);
            }

            /// Whoever pulls a tree of the new grove up again takes it away from the count.
            public override void Event(IMissionHost h, in SimEvent e)
            {
                if (e.Type == SimEventType.TreeWoke && h.Numbers[Rooted] > 0 && Tools.Distance(e.Pos, Grove) <= GroveRadius + 6) h.SetGoal(0, --h.Numbers[Rooted]);
            }
        }
    }
}