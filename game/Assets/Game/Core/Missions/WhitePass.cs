// hearth.2 "The White Pass": 40 villagers over a snow pass, no base. The road goes east, back to the west and then north, from hut to hut.
// Snow storms come and go: who is not near a hut then loses health; near a hut people get warm again. Raiders come after the people
// from behind, others wait on the road, and in the middle snow slides from the rock on whoever walks under it.
using System;
using CM.Core;

namespace CM.Missions
{
    public static class WhitePass
    {
        public static readonly V2 Start = new V2(30, 32), Beyond = new V2(216, 228), SlideAt = new V2(172, 108);
        public const float BeyondRadius = 14, HutWarm = 13, HutWarmBulwark = 21;
        public const float FirstStorm = 95, StormEvery = 115, StormLasts = 36, StormWarning = 15, SlideAfter = 9, SlideFrom = 9;      // seconds until the snow falls; metres

        /// The six huts of the road, in its order. They belong to nobody.
        public static readonly V2[] Huts = { new V2(87, 45), new V2(163, 47), new V2(211, 101), new V2(137, 115), new V2(59, 149), new V2(145, 205) };

        public static ValleyData Valley() => new ValleyData
        {
            Id = "whitepass", Climate = Climate.SnowPass,
            Hall = Start, HallRally = new V2(38, 38), Shrine = new V2(20, 54), Totem = new V2(200, 214), CampGate = new V2(190, 206),
            // The river comes from the western rocks and goes under the bridge.
            River = new[] { new V2(0, 196), new V2(60, 184), new V2(108, 176), new V2(170, 186), new V2(256, 178) },
            RiverFrom = new[] { new V2(-500, 330) }, RiverTo = new[] { new V2(420, 170) },
            RiverHalfWidth = 4, Crossings = new[] { new Circle(108, 176, 7) },
            Ridges = new[]
            {
                new Ridge(0, 78, 96, 76, 8, 19), new Ridge(96, 76, 172, 84, 8, 21),          // the southern wall. The way round it is in the east
                new Ridge(256, 148, 176, 142, 8, 20), new Ridge(176, 142, 92, 142, 7, 18),   // the northern wall. The way round it is in the west
                new Ridge(120, 256, 112, 214, 7, 18), new Ridge(180, 256, 190, 240, 5, 14)
            },
            Rocks = new[] { new Circle(120, 30, 4), new Circle(232, 70, 6), new Circle(196, 126, 4), new Circle(108, 104, 4), new Circle(24, 120, 7), new Circle(168, 214, 4) },
            Forests = new[] { new Forest(60, 20, 11, 26), new Forest(130, 56, 10, 24), new Forest(226, 34, 14, 34), new Forest(84, 116, 11, 26), new Forest(32, 148, 12, 28), new Forest(76, 214, 16, 44), new Forest(226, 200, 12, 26) },
            Hills = new[] { new Hill(200, 60, 30, 5), new Hill(150, 116, 26, 4), new Hill(58, 160, 22, 3), new Hill(150, 214, 30, 5) },
            Berries = new[] { new Circle(44, 54, 4.5f) }
        };

        public static MissionData Mission() => new MissionData
        {
            Id = "hearth.2", ValleyId = "whitepass", Number = 2, Race = Race.Hearthfolk, EnemyRace = Race.Gorrak,
            NameId = "mission.hearth.2.name", IntroId = "mission.hearth.2.intro",
            Home = Start, Rally = new V2(38, 38), HasHall = false, Workers = 40, Soldiers = 6, Food = 0, Wood = 0, Gold = 0, LastAge = 1,
            WorkersAt = new V2(14, 38), SoldiersAt = new V2(46, 32), HeroAt = new V2(44, 42),
            Buildings = Array.ConvertAll(Huts, p => new StartBuilding { Kind = BuildingKind.House, Team = Team.Neutral, Pos = p }),
            Units = new[]
            {
                // travellers who could not go on alone: they join whoever reaches their hut
                new StartUnit { Kind = UnitKind.Archer, Team = Team.Neutral, Pos = new V2(217, 105), Count = 3 },
                new StartUnit { Kind = UnitKind.Spearman, Team = Team.Neutral, Pos = new V2(53, 154), Count = 3 },
                // those who wait on the road
                new StartUnit { Kind = UnitKind.GorrakWarrior, Team = Team.Enemy, Pos = new V2(206, 74), Count = 2, Order = MissionOrder.Guard },
                new StartUnit { Kind = UnitKind.GorrakWarrior, Team = Team.Enemy, Pos = new V2(116, 122), Count = 2, Order = MissionOrder.Guard },
                new StartUnit { Kind = UnitKind.Slinger, Team = Team.Enemy, Pos = new V2(114, 114), Count = 2, Order = MissionOrder.Guard },
                new StartUnit { Kind = UnitKind.GorrakWarrior, Team = Team.Enemy, Pos = new V2(108, 192), Count = 3, Order = MissionOrder.Guard },
                new StartUnit { Kind = UnitKind.Troll, Team = Team.Enemy, Pos = new V2(192, 212), Count = 1, Order = MissionOrder.Guard }
            },
            WavesFrom = new V2(10, 12), FleeTo = new V2(8, 8), Weather = WeatherKind.Snow, WeatherAmount = 0.35f, Hour = 1,
            Goals = new[]
            {
                new GoalData { TextId = "mission.hearth.2.goal.0", Need = 30 },
                new GoalData { TextId = "mission.last", Secret = true },
                new GoalData { TextId = "mission.hearth.2.goal.2", Need = 40, Optional = true }
            },
            Hints = new[] { "mission.hearth.2.hint.0", "mission.hearth.2.hint.1", "mission.hearth.2.hint.2", "mission.hearth.2.hint.3", "mission.last.hint" },
            Logic = () => new Logic()
        };

        /// Seconds since the last storm began; negative before the first one.
        public static float StormClock(float time) => time < FirstStorm ? time - FirstStorm : (time - FirstStorm) % StormEvery;
        public static bool IsStorm(float time) { float c = StormClock(time); return c >= 0 && c < StormLasts; }
        /// Seconds until the next storm begins, 0 while one blows.
        public static float ToStorm(float time) => IsStorm(time) ? 0 : time < FirstStorm ? FirstStorm - time : StormEvery - StormClock(time);

        sealed class Logic : ArriveLogic
        {
            const int Hunts = 2, Slide = 3, Moment = 4;       // host.Numbers. Slide: the tick at which the snow falls, -1 = it has fallen

            protected override V2 Place => Beyond;
            protected override float Radius => BeyondRadius;
            protected override bool Counts(UnitState u) => u.Kind == UnitKind.Villager;
            protected override int LastHint => 4;

            static bool Hunter(UnitKind k) => k == UnitKind.Skrit || k == UnitKind.FangRider;

            public override void Step(IMissionHost h)
            {
                int tick = h.Sim.Tick;
                if (tick == 40) Tools.HintOnce(h, 0);
                if (tick % 20 == 0) Storm(h);
                if (tick % 20 == 3) Moments(h, Arrive(h));
                if (h.Sim.Result != MatchResult.Running) return;
                if (tick % 20 == 7) Behind(h);
                if (tick % 5 == 0) Snow(h);
                if (tick % 20 == 11) { Tools.Join(h, Huts[2], 10); Tools.Join(h, Huts[4], 10); }
                if (tick % 60 == 0) Tools.Hunt(h, Hunter);
                ShowPlace(h);
            }

            /// Moments to return to: at the hut in the west, and behind the bridge. Not when it is nearly lost.
            static void Moments(IMissionHost h, int alive)
            {
                int now = h.Numbers[Moment], spare = h.Numbers[Saved] + alive - h.Sim.Mission.Goals[0].Need;
                if (now > 1 || spare < 3) return;
                int there = 0;
                var units = h.Sim.Units;
                for (int i = 0; i < units.Count; i++)
                    if (Tools.Lives(units[i], Team.Player) && units[i].Kind == UnitKind.Villager && (now == 0 ? units[i].Pos.X < 84 && units[i].Pos.Z > 100 : units[i].Pos.Z > 184)) there++;
                if (there < 15) return;
                h.Numbers[Moment] = now + 1;
                h.SetAnchor(now + 2);
            }

            // ---- the storms: cold and warm

            static void Storm(IMissionHost h)
            {
                float time = h.Sim.Time, to = ToStorm(time);
                bool storm = IsStorm(time);
                if (storm) h.SetWeather(WeatherKind.Storm, 1);
                else h.SetWeather(WeatherKind.Snow, to > StormWarning ? 0.35f : 0.85f - 0.5f * to / StormWarning);
                if (!storm && to <= StormWarning && to > StormWarning - 1) { h.Sign(MissionSigns.Storm, h.Sim.Heart, to); Tools.HintOnce(h, 1); }
                h.SetHour(Math.Min(3, 1 + time / 420));

                if (!Tools.Every(h, 2)) return;
                GiftKind gift = h.Sim.Setup.Gift;
                // Two gifts are about workers and buildings. There is no base here, so they help against the cold.
                float warm = gift == GiftKind.DivineBulwark ? HutWarmBulwark : HutWarm, cold = gift == GiftKind.HandsOfPlenty ? 0.5f : 1;
                var units = h.Sim.Units;
                for (int i = units.Count - 1; i >= 0; i--)
                {
                    UnitState u = units[i];
                    if (!Tools.Lives(u, Team.Player) || u.Activity == Activity.Held) continue;
                    bool fire = false;
                    foreach (V2 hut in Huts) if (Tools.Distance(hut, u.Pos) <= warm) fire = true;
                    if (fire) u.Hp = Math.Min(u.MaxHp, u.Hp + 1.5f);
                    else if (storm) h.Damage(u.Id, cold);
                }
            }

            // ---- those who come after the people

            static readonly V2[] Behinds = { new V2(8, 10), new V2(248, 62), new V2(6, 112) };

            static void Behind(IMissionHost h)
            {
                int n = h.Numbers[Hunts];
                if (h.Sim.Time < 75 + 54 * n) return;
                h.Numbers[Hunts] = n + 1;
                int from = Behinds.Length - 1;                  // the last villager says where "behind" is
                var units = h.Sim.Units;
                for (int i = 0; i < units.Count; i++) if (Tools.Lives(units[i], Team.Player) && units[i].Kind == UnitKind.Villager) from = Math.Min(from, Part(units[i].Pos));
                while (from > 0 && Tools.Nearest(h, Behinds[from], Team.Player, 45) != null) from--;
                V2 at = Behinds[from];
                Tools.Send(h, UnitKind.Skrit, 2 + n / 3, at, MissionOrder.March, h.Sim.Heart);
                if (n >= 4) Tools.Send(h, UnitKind.FangRider, (n - 1) / 3, at + new V2(4, 6), MissionOrder.March, h.Sim.Heart);
                h.Sign(MissionSigns.Danger, at, 0);
                Tools.HintOnce(h, 2);
            }

            /// The part of the road: 0 the south, 1 the middle, 2 the west and beyond.
            static int Part(V2 p) => p.Z < 88 ? 0 : p.Z < 134 && p.X > 84 ? 1 : 2;

            // ---- the snow slide. It takes everybody, also the raiders

            static void Snow(IMissionHost h)
            {
                int at = h.Numbers[Slide], tick = h.Sim.Tick;
                if (at < 0) return;
                if (at == 0)
                {
                    if (Tools.Nearest(h, SlideAt, Team.Player, SlideFrom) == null) return;
                    h.Numbers[Slide] = tick + (int)(SlideAfter * Rules.StepsPerSecond);
                    h.Sign(MissionSigns.Slide, SlideAt, SlideAfter);
                    Tools.HintOnce(h, 3);
                    return;
                }
                if (tick < at) return;
                h.Numbers[Slide] = -1;
                h.Sign(MissionSigns.Slide, SlideAt, 0);
                var units = h.Sim.Units;
                for (int i = units.Count - 1; i >= 0; i--)
                    if (units[i].Hp > 0 && units[i].Activity != Activity.Held && Tools.Distance(units[i].Pos, SlideAt) <= MissionSigns.SlideRadius) h.Damage(units[i].Id, 60);
            }
        }
    }
}