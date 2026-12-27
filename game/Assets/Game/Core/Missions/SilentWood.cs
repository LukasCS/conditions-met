// liraen.2 "The Silent Wood": a much stronger army searches the wood at night. Under the trees nobody sees the Liraen. Four groups walk
// always the same rounds: watch them, then go from forest to forest. When one of them sees somebody, those who are near come too.
// At sunrise the army finds everybody who is still in the wood. No soldiers of their own: those would jump at every patrol by themselves.
using CM.Core;

namespace CM.Missions
{
    public static class SilentWood
    {
        public static readonly V2 West = new V2(26, 128), East = new V2(236, 118);
        public const float EastRadius = 12, SunriseAt = 660, SunriseHint = 510;

        public static ValleyData Valley() => new ValleyData
        {
            Id = "silentwood", Climate = Climate.DeepForest,
            Hall = West, HallRally = new V2(30, 128), Shrine = new V2(20, 88), Totem = new V2(128, 220), CampGate = new V2(128, 200),
            Forests = new[] { new Forest(30, 128, 14, 50), new Forest(66, 100, 14, 60), new Forest(100, 132, 14, 60), new Forest(134, 98, 14, 60), new Forest(168, 130, 14, 60),
                new Forest(202, 104, 14, 50), new Forest(80, 60, 13, 40), new Forest(150, 176, 14, 40) },
            Hills = new[] { new Hill(118, 60, 28, 5), new Hill(190, 180, 30, 6) },
            Lake = new Circle(70, 190, 24), Rocks = new[] { new Circle(40, 62, 5), new Circle(178, 52, 6), new Circle(232, 60, 4), new Circle(112, 214, 5), new Circle(210, 206, 6), new Circle(146, 128, 3) }
        };

        /// The rounds of the four groups. A point is reached, then they stand for a moment, then they go on; after the last one comes the first.
        public static readonly V2[][] Rounds =
        {
            new[] { new V2(62, 146), new V2(78, 152), new V2(84, 120), new V2(60, 116) },
            new[] { new V2(98, 104), new V2(110, 72), new V2(96, 34), new V2(104, 80) },
            new[] { new V2(120, 122), new V2(134, 156), new V2(118, 176), new V2(136, 132) },
            new[] { new V2(184, 116), new V2(190, 148), new V2(214, 158), new V2(216, 130), new V2(190, 80) }
        };
        static readonly UnitKind[] Kinds = { UnitKind.GorrakWarrior, UnitKind.FangRider, UnitKind.GorrakWarrior, UnitKind.Troll };
        static readonly int[] Sizes = { 4, 4, 5, 2 };

        static StartUnit[] Groups()
        {
            var list = new StartUnit[Kinds.Length];
            for (int i = 0; i < list.Length; i++) list[i] = new StartUnit { Kind = Kinds[i], Team = Team.Enemy, Pos = Rounds[i][i == 0 ? 1 : 0], Count = Sizes[i] };
            return list;
        }

        public static MissionData Mission() => new MissionData
        {
            Id = "liraen.2", ValleyId = "silentwood", Number = 2, Race = Race.Liraen, EnemyRace = Race.Gorrak,
            NameId = "mission.liraen.2.name", IntroId = "mission.liraen.2.intro",
            Home = West, Rally = new V2(30, 128), HasHall = false, Workers = 14, Soldiers = 0, Food = 0, Wood = 60, Gold = 0, LastAge = 1,
            WorkersAt = new V2(18, 134), SoldiersAt = new V2(34, 124), HeroAt = new V2(28, 122), WavesFrom = new V2(128, 236), FleeTo = new V2(128, 246),
            Units = Groups(),
            Weather = WeatherKind.Fog, WeatherAmount = 0.45f, Hour = 4,
            Goals = new[]
            {
                new GoalData { TextId = "mission.liraen.2.goal.0", Need = 8 },
                new GoalData { TextId = "mission.last", Secret = true },
                new GoalData { TextId = "mission.liraen.2.goal.2", Need = 14, Optional = true },
                new GoalData { TextId = "mission.liraen.2.goal.3", Optional = true }
            },
            Hints = new[] { "mission.liraen.2.hint.0", "mission.liraen.2.hint.1", "mission.liraen.2.hint.2", "mission.liraen.2.hint.3", "mission.last.hint" },
            Logic = () => new Logic()
        };

        sealed class Logic : ArriveLogic
        {
            // host.Numbers: 2 = tick of the last alarm, 3 = moments, 4 = sunrise, 5 = groups of hunters, 8 to 11 = next point of each group,
            // 12 to 15 = tick at which it goes on, 16 to 31 = ids of the units, group after group
            const int AlarmAt = 2, Moment = 3, Sunrise = 4, Hunts = 5, Next = 8, GoOn = 12, First = 16;
            const float AlarmSeconds = 14, Hear = 48;

            protected override V2 Place => East;
            protected override float Radius => EastRadius;
            protected override bool Counts(UnitState u) => u.Kind != UnitKind.WalkingTree && u.Kind != UnitKind.Avatar;
            protected override int LastHint => 4;

            public override void Begin(IMissionHost h)
            {
                int n = First;
                var units = h.Sim.Units;
                for (int i = 0; i < units.Count && n < 32; i++) if (units[i].Team == Team.Enemy) h.Numbers[n++] = units[i].Id;
                h.Numbers[Next] = 2;
                for (int g = 1; g < Rounds.Length; g++) h.Numbers[Next + g] = 1;
            }

            public override void Step(IMissionHost h)
            {
                int tick = h.Sim.Tick;
                var units = h.Sim.Units;
                if (tick == 40) Tools.HintOnce(h, 0);
                if (tick == 20 * 20) Tools.HintOnce(h, 1);
                if (tick % 20 == 3)
                {
                    Moments(h, Arrive(h));
                    if (h.Sim.Result != MatchResult.Running) return;
                    if (h.Sim.Goals[1].Done && !h.Sim.Goals[3].Failed) h.SetGoal(3, 1);      // nobody has seen them
                }
                if (tick % 10 == 0) { Alarm(h); if (h.Numbers[Sunrise] == 0) Walk(h); }
                if (tick % 20 == 7) Light(h);
                ShowPlace(h);
                // With Divine Bulwark the wood itself protects those who hide in it. There are no buildings here that it could make strong.
                if (tick % 40 == 0 && h.Sim.Setup.Gift == GiftKind.DivineBulwark)
                    for (int i = 0; i < units.Count; i++) if (Tools.Lives(units[i], Team.Player) && units[i].Hidden) units[i].Hp = System.Math.Min(units[i].MaxHp, units[i].Hp + 2);
                // Hands of Plenty: more seeds for new trees to hide under.
                if (tick == 1 && h.Sim.Setup.Gift == GiftKind.HandsOfPlenty) h.Sim.Player.Wood *= 2;
            }

            static void Moments(IMissionHost h, int alive)
            {
                int now = h.Numbers[Moment];
                if (now > 1 || h.Numbers[Saved] + alive < 10 || h.Sim.Tick - h.Numbers[AlarmAt] < 400 && h.Numbers[AlarmAt] > 0) return;
                int there = 0;
                var units = h.Sim.Units;
                for (int i = 0; i < units.Count; i++) if (Tools.Lives(units[i], Team.Player) && units[i].Hidden && units[i].Pos.X > (now == 0 ? 84 : 152)) there++;
                if (there < 8) return;
                h.Numbers[Moment] = now + 1;
                h.SetAnchor(now + 2);
            }

            static UnitState Member(IMissionHost h, int group, int i)
            {
                int n = First + i;
                for (int g = 0; g < group; g++) n += Sizes[g];
                UnitState u = h.Unit(h.Numbers[n]);
                return u != null && u.Hp > 0 ? u : null;
            }

            /// Somebody who fights has seen somebody. Everyone who hears it comes.
            static void Alarm(IMissionHost h)
            {
                UnitState seen = null;
                var units = h.Sim.Units;
                for (int i = 0; i < units.Count && seen == null; i++)
                    if (Tools.Lives(units[i], Team.Enemy) && units[i].TargetId != 0) seen = h.Unit(units[i].TargetId);
                if (seen == null) return;
                int tick = h.Sim.Tick;
                bool news = h.Numbers[AlarmAt] == 0 || tick - h.Numbers[AlarmAt] > AlarmSeconds * Rules.StepsPerSecond;
                h.Numbers[AlarmAt] = tick;
                if (!news) return;
                h.Sign(MissionSigns.Alarm, seen.Pos);
                h.SetGoal(3, 0, false, true);
                Tools.HintOnce(h, 2);
                for (int i = 0; i < units.Count; i++)
                    if (Tools.Lives(units[i], Team.Enemy) && Tools.Free(units[i]) && Tools.Distance(units[i].Pos, seen.Pos) < Hear) h.Order(units[i].Id, MissionOrder.March, seen.Pos);
            }

            static void Walk(IMissionHost h)
            {
                int tick = h.Sim.Tick;
                bool alarm = h.Numbers[AlarmAt] > 0 && tick - h.Numbers[AlarmAt] < AlarmSeconds * Rules.StepsPerSecond;
                for (int g = 0; g < Rounds.Length; g++)
                {
                    V2 goal = Rounds[g][h.Numbers[Next + g]];
                    int alive = 0, there = 0;
                    for (int i = 0; i < Sizes[g]; i++) { UnitState u = Member(h, g, i); if (u == null) continue; alive++; if (Tools.Distance(u.Pos, goal) < 6) there++; }
                    if (alive == 0) continue;
                    if (there == alive && !alarm)
                    {
                        if (h.Numbers[GoOn + g] == 0) h.Numbers[GoOn + g] = tick + 5 * Rules.StepsPerSecond;
                        if (tick < h.Numbers[GoOn + g]) continue;
                        h.Numbers[GoOn + g] = 0;
                        h.Numbers[Next + g] = (h.Numbers[Next + g] + 1) % Rounds[g].Length;
                        goal = Rounds[g][h.Numbers[Next + g]];
                    }
                    for (int i = 0; i < Sizes[g]; i++)
                    {
                        UnitState u = Member(h, g, i);
                        if (u == null || u.TargetId != 0 || u.Activity != Activity.Idle || alarm && Tools.Distance(u.Pos, goal) > 6) continue;
                        V2 own = goal + new V2(i % 2 * 2.4f - 1.2f, i / 2 * 2.4f - 1.2f);
                        if (Tools.Distance(u.Pos, own) > 2.5f) h.Order(u.Id, MissionOrder.March, own);
                    }
                }
            }

            /// Night, first light, sunrise.
            static void Light(IMissionHost h)
            {
                float time = h.Sim.Time;
                if (time >= SunriseHint) Tools.HintOnce(h, 3);
                if (time < SunriseAt) { h.SetWeather(WeatherKind.Fog, 0.45f); return; }
                if (h.Numbers[Sunrise] == 0) { h.Numbers[Sunrise] = 1; h.SetHour(0); h.SetWeather(WeatherKind.Clear, 0); }
                // Now they go through every forest. An order to attack also finds those who hide.
                if (time >= SunriseAt + 40 * h.Numbers[Hunts] && h.Numbers[Hunts] < 8)
                {
                    h.Numbers[Hunts]++;
                    Tools.Send(h, UnitKind.FangRider, 4, new V2(8, 60), MissionOrder.None);
                    Tools.Send(h, UnitKind.GorrakWarrior, 4, new V2(128, 236), MissionOrder.None);
                }
                var units = h.Sim.Units;
                for (int i = 0; i < units.Count; i++)
                {
                    UnitState u = units[i];
                    if (!Tools.Lives(u, Team.Enemy) || u.TargetId != 0) continue;
                    UnitState prey = null;
                    float best = float.MaxValue;
                    for (int k = 0; k < units.Count; k++)
                    {
                        UnitState p = units[k];
                        if (!Tools.Lives(p, Team.Player) || p.Activity == Activity.Held) continue;
                        float d = Tools.Distance(p.Pos, u.Pos);
                        if (d < best) { best = d; prey = p; }
                    }
                    if (prey != null) h.Order(u.Id, MissionOrder.Attack, prey.Pos, prey.Id);
                }
            }
        }
    }
}