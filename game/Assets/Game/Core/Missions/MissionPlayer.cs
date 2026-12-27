// An automatic player for every mission. It uses commands only, like a hand, and sees only what a player sees. It is there for the balance
// tests and for script runs of the finished game (IBot.Think once before each step), not as an enemy of the player.
// This file has what all missions share: looking, leading an army along a way, the powers of the hero. MissionPlayer.Village.cs keeps a
// village, MissionPlayer.Plans.cs has the plan for each mission.
using System;
using System.Collections.Generic;
using CM.Core;

namespace CM.Missions
{
    public sealed partial class MissionPlayer : IBot
    {
        /// Steps between two thoughts. 20 = one in a second; a person is slower. UsePowers: whether the hero helps with wind, healing and meteor.
        public int Every = 20;
        public bool UsePowers = true;

        ISim sim;
        int last;                                        // tick of the last thought
        SimBot first;                                    // hearth.1 has its own player since the first build
        Race race;
        readonly List<UnitState> workers = new List<UnitState>(), fighters = new List<UnitState>(), trees = new List<UnitState>(), enemies = new List<UnitState>();
        readonly List<BuildingState> own = new List<BuildingState>(), theirs = new List<BuildingState>();
        BuildingState hall;

        /// What the player is doing, for the log of a test.
        public string Doing { get; private set; } = "";

        public void Think(ISim s)
        {
            if (s.Result != MatchResult.Running) return;
            if (s.Mission.Id == "hearth.1") { (first == null || s.Tick < last ? first = new SimBot { UsePowers = UsePowers, Every = Every / 20 * 10 } : first).Think(s); last = s.Tick; return; }
            if (s.Tick % Every != 0) return;
            sim = s; race = s.Setup.Race;
            Look();
            // A new player in the middle of a match, or Return by Death: he looks where his people are.
            if (last == 0 || s.Tick < last) { army.Clear(); stop = 0; since = s.Tick; moving = stamping = false; slideSeen = 0; leg = StartLeg(); }
            last = s.Tick;
            switch (s.Mission.Id)
            {
                case "hearth.2": OverThePass(); break;
                case "liraen.1": MoveTheWood(); break;
                case "liraen.2": ThroughTheWood(); break;
                case "dorrim.1": IntoTheDeep(); break;
                case "dorrim.2": BreakTheRings(); break;
                case "gorrak.1": DownTheRoad(); break;
                case "gorrak.2": TakeTheVillage(); break;
                default: KeepVillage(18); Lead(Array.Empty<Stop>(), 99, 0); break;
            }
            if (UsePowers) Powers();
        }

        void Look()
        {
            workers.Clear(); fighters.Clear(); trees.Clear(); enemies.Clear(); own.Clear(); theirs.Clear();
            hall = null;
            foreach (UnitState u in sim.Units)
            {
                if (u.Hp <= 0) continue;
                if (u.Team == Team.Enemy) { if (!u.Hidden) enemies.Add(u); }
                else if (u.Team != Team.Player) continue;
                else if (Tools.Worker(u.Kind)) workers.Add(u);
                else if (u.Kind == UnitKind.WalkingTree) trees.Add(u);
                else if (Rules.Of(u.Kind).Attack > 0) fighters.Add(u);
            }
            foreach (BuildingState b in sim.Buildings)
            {
                if (b.Team == Team.Enemy) theirs.Add(b);
                if (b.Team != Team.Player) continue;
                own.Add(b);
                if (Rules.Of(b.Kind).Role == BuildingRole.Hall) hall = b;
            }
        }

        // ---------------------------------------------------------------- small things

        static float Distance(V2 a, V2 b) => (a - b).Length;
        static bool Idle(UnitState u) => (u.Activity == Activity.Idle || u.Activity == Activity.Hide || u.Activity == Activity.Cheer) && !u.Below && u.Height <= 0;

        UnitState NearestEnemy(V2 p, float radius)
        {
            UnitState best = null;
            foreach (UnitState e in enemies) { float d = Distance(e.Pos, p); if (d < radius) { radius = d; best = e; } }
            return best;
        }

        static V2 Middle(List<UnitState> list)
        {
            V2 sum = default;
            foreach (UnitState u in list) sum += u.Pos;
            return list.Count == 0 ? sum : sum * (1f / list.Count);
        }

        static int[] Ids(List<UnitState> list) { var ids = new int[list.Count]; for (int i = 0; i < ids.Length; i++) ids[i] = list[i].Id; return ids; }

        void Order(CommandType type, int[] units, V2 point, int target = 0) { if (units.Length > 0) sim.Enqueue(new Command { Type = type, Units = units, Point = point, Target = target }); }

        /// Those of the list who stand still away from p go there, all together.
        void Gather(List<UnitState> list, V2 p, float radius, CommandType type)
        {
            var go = new List<UnitState>();
            foreach (UnitState u in list) if (Idle(u) && Distance(u.Pos, p) > radius) go.Add(u);
            Order(type, Ids(go), p);
        }

        BuildingState Started(int index)
        {
            StartBuilding s = sim.Mission.Buildings[index];
            foreach (BuildingState b in sim.Buildings) if (b.Kind == s.Kind && b.Team == s.Team && Distance(b.Pos, s.Pos) < 2.5f) return b;
            return null;
        }

        // ---------------------------------------------------------------- an army on its way

        /// One part of the way of an army: go to At; or go through a passage; or break a building of the mission.
        struct Stop
        {
            public V2 At; public int Passage, Building;      // numbers in the mission, 0 = none, 1 = the first one
            public static Stop To(float x, float z) => new Stop { At = new V2(x, z) };
            public static Stop To(V2 p) => new Stop { At = p };
            public static Stop Through(int passage) => new Stop { Passage = passage + 1 };
            public static Stop Break(int building) => new Stop { Building = building + 1 };
        }

        readonly HashSet<int> army = new HashSet<int>();
        readonly List<UnitState> outside = new List<UnitState>(), home = new List<UnitState>();
        int stop, since;                                 // since: the tick at which it began with this stop

        /// Fighters defend the Hall. When there are enough of them and nobody attacks, all go along the way together; those who come later stay at home.
        void Lead(Stop[] way, int with, int backBelow, float guard = 62)
        {
            V2 heart = sim.Heart, camp = heart + (sim.Mission.Rally - sim.Mission.Home) * 1.6f;
            outside.Clear(); home.Clear();
            foreach (UnitState f in fighters) if (army.Contains(f.Id)) outside.Add(f); else home.Add(f);
            if (outside.Count < backBelow) { army.Clear(); home.AddRange(outside); outside.Clear(); stop = 0; }

            UnitState threat = NearestEnemy(heart, guard);
            if (threat != null)
            {
                var go = new List<UnitState>();
                foreach (UnitState f in home) if (Tools.Free(f) && Distance(f.Pos, threat.Pos) > 6) go.Add(f);
                Order(CommandType.AttackMove, Ids(go), threat.Pos);
            }
            else Gather(home, camp, 16, CommandType.AttackMove);

            bool full = home.Count >= 8 && sim.Player.Population >= Math.Min(Rules.PopLimit, sim.Player.PopulationCap) - 1 && sim.Player.PopulationCap >= Rules.PopLimit;
            // Those who come later follow as a second group.
            if (threat == null && way.Length > 0 && (outside.Count == 0 && (home.Count >= with || full) || outside.Count > 0 && home.Count >= Math.Max(8, with / 2)))
            {
                if (outside.Count == 0) { stop = 0; since = sim.Tick; }
                foreach (UnitState f in home) army.Add(f.Id);
                outside.AddRange(home);
            }
            Doing = outside.Count == 0 ? "at home" : "army of " + outside.Count + " at stop " + stop;
            if (outside.Count > 0) Advance(way);
        }

        void Advance(Stop[] way)
        {
            Stop s = way[Math.Min(stop, way.Length - 1)];
            if (s.Building > 0)
            {
                BuildingState b = Started(s.Building - 1);
                if (b == null) { Next(way); return; }
                var hit = new List<UnitState>();
                foreach (UnitState f in outside)
                    if (f.TargetId != b.Id && Tools.Free(f) && NearestEnemy(f.Pos, 15) == null) hit.Add(f);
                Order(CommandType.WorkAt, Ids(hit), default, b.Id);
                return;
            }
            int there = 0;
            if (s.Passage > 0)
            {
                PassageState w = sim.Passages[s.Passage - 1];
                var go = new List<UnitState>();
                foreach (UnitState f in outside)
                    if (f.Below) continue;
                    else if (Distance(f.Pos, w.B) < 45 && Distance(f.Pos, w.B) < Distance(f.Pos, w.A)) there++;
                    else if (Idle(f)) go.Add(f);
                Order(CommandType.UsePassage, Ids(go), w.A, w.Id);
            }
            else
            {
                foreach (UnitState f in outside) if (Distance(f.Pos, s.At) < 13) there++;
                Gather(outside, s.At, 9, CommandType.AttackMove);
            }
            bool fight = NearestEnemy(Middle(outside), 20) != null;
            int waited = sim.Tick - since;                 // somebody may be stuck, or come from far
            if (!fight && (there >= outside.Count * 0.85f || there >= outside.Count * 0.5f && waited > 40 * Rules.StepsPerSecond || waited > 120 * Rules.StepsPerSecond && there > 5)) Next(way);
        }

        void Next(Stop[] way) { if (stop < way.Length - 1) { stop++; since = sim.Tick; } }

        // ---------------------------------------------------------------- the hands of the hero

        void Powers()
        {
            TeamState p = sim.Player;
            if (p.CooldownLeft[(int)PowerKind.Wind] <= 0) ThrowWind();
            if (p.PowerUnlocked[(int)PowerKind.Heal] && p.CooldownLeft[(int)PowerKind.Heal] <= 0)
                foreach (UnitState s in fighters)
                {
                    int hurt = 0;
                    foreach (UnitState o in fighters) if (o.Hp < o.MaxHp * 0.7f && Distance(o.Pos, s.Pos) < 5) hurt++;
                    if (hurt >= 3) { sim.Enqueue(new Command { Type = CommandType.CastHeal, Point = s.Pos }); break; }
                }
            if (!p.PowerUnlocked[(int)PowerKind.Meteor] || p.CooldownLeft[(int)PowerKind.Meteor] > 0) return;
            foreach (UnitState e in enemies)
            {
                if (!SomebodyNear(e.Pos, 26)) continue;
                int near = 0;
                foreach (UnitState o in enemies) if (Distance(o.Pos, e.Pos) < 4) near += Rules.Of(o.Kind).Class == UnitClass.Giant ? 3 : 1;
                if (near >= 3) { sim.Enqueue(new Command { Type = CommandType.CastMeteor, Point = e.Pos }); return; }
            }
            if (outside.Count > 0 && stop < 100)
                foreach (BuildingState b in theirs)
                    if (Rules.Of(b.Kind).Hp >= 600 && Distance(b.Pos, Middle(outside)) < 12) { sim.Enqueue(new Command { Type = CommandType.CastMeteor, Point = b.Pos }); return; }
        }

        bool SomebodyNear(V2 p, float radius) { foreach (UnitState f in fighters) if (Distance(f.Pos, p) < radius) return true; foreach (UnitState w in workers) if (Distance(w.Pos, p) < radius) return true; return false; }

        void ThrowWind()
        {
            foreach (UnitState s in sim.Units)
            {
                if (!Tools.Lives(s, Team.Player) || s.Hidden) continue;
                V2 sum = default;
                int n = 0;
                foreach (UnitState e in enemies)
                    if (e.Activity != Activity.Stunned && Distance(e.Pos, s.Pos) < 7) { sum += e.Pos - s.Pos; n++; }
                if (n < (Tools.Worker(s.Kind) ? 1 : 2) || sum.Length < 0.1f) continue;
                V2 dir = sum * (1 / sum.Length);
                sim.Enqueue(new Command { Type = CommandType.CastWind, Point = s.Pos - dir * 4, Direction = dir });
                return;
            }
        }
    }
}