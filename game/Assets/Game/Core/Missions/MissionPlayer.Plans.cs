// The plan of the automatic player for each mission: what a person would do who knows the mission a little.
using System;
using System.Collections.Generic;
using CM.Core;

namespace CM.Missions
{
    public sealed partial class MissionPlayer
    {
        int leg;                                         // hearth.2, liraen.2, gorrak.1: the part of the way that is done
        bool moving;

        int StartLeg()
        {
            switch (sim.Mission.Id)
            {
                case "hearth.2":
                    var pass = new V2[WhitePass.Huts.Length + 2];
                    for (int i = 0; i < pass.Length; i++) pass[i] = PassPoint(i - 1);
                    return Part(Middle(workers), pass);
                case "liraen.2":
                    var wood = new V2[Cover.Length + 2];
                    wood[0] = SilentWood.West; Cover.CopyTo(wood, 1); wood[wood.Length - 1] = SilentWood.East;
                    return Part(Middle(workers), wood);
                case "gorrak.1":
                    var road = new V2[LongRoad.Road.Length + 1];
                    road[0] = LongRoad.North; LongRoad.Road.CopyTo(road, 1);
                    return hall == null ? 0 : Part(hall.Pos, road);
                default: return 0;
            }
        }

        /// On which part of a way somebody is: 0 = between the first and the second point.
        static int Part(V2 p, V2[] way)
        {
            int best = 0;
            float near = float.MaxValue;
            for (int i = 0; i + 1 < way.Length; i++)
            {
                V2 d = way[i + 1] - way[i];
                float t = Math.Max(0, Math.Min(1, ((p.X - way[i].X) * d.X + (p.Z - way[i].Z) * d.Z) / (d.X * d.X + d.Z * d.Z))), far = Distance(p, way[i] + d * t);
                if (far < near + 2) { near = Math.Min(near, far); best = i; }          // at a corner: the part that comes next
            }
            return best;
        }

        // ---------------------------------------------------------------- hearth.2: from hut to hut, soldiers first

        V2 PassPoint(int i) => i < 0 ? WhitePass.Start : i < WhitePass.Huts.Length ? WhitePass.Huts[i] : WhitePass.Beyond;

        int slideSeen;                                   // tick at which the snow began to move, 0 = not yet

        /// The snow slide begins when the first ones walk under it. Everybody who is near goes away to his own side and waits.
        bool AwayFromTheSnow()
        {
            V2 at = WhitePass.SlideAt;
            if (slideSeen == 0)
            {
                foreach (UnitState u in sim.Units) if (Tools.Lives(u, Team.Player) && Distance(u.Pos, at) < WhitePass.SlideFrom) slideSeen = sim.Tick;
                if (slideSeen == 0) return false;
            }
            if (sim.Tick > slideSeen + (WhitePass.SlideAfter + 1) * Rules.StepsPerSecond) return false;
            List<int> east = new List<int>(), west = new List<int>();
            foreach (UnitState u in sim.Units)
                if (Tools.Lives(u, Team.Player) && Distance(u.Pos, at) < 34) (u.Pos.X > at.X ? east : west).Add(u.Id);
            Order(CommandType.Move, east.ToArray(), at + new V2(24, -4));
            Order(CommandType.Move, west.ToArray(), at + new V2(-24, 4));
            Doing = "away from the snow";
            return true;
        }

        void OverThePass()
        {
            if (AwayFromTheSnow()) return;
            V2 here = PassPoint(leg - 1), next = PassPoint(leg);
            int there = 0;
            foreach (UnitState w in workers) if (Distance(w.Pos, next) < 12) there++;
            if (moving && there >= workers.Count * 0.9f && leg < WhitePass.Huts.Length) { leg++; moving = false; here = PassPoint(leg - 1); next = PassPoint(leg); }

            float time = sim.Time, toStorm = WhitePass.ToStorm(time), walk = Distance(here, next) / 2.4f + 6;
            UnitState near = null;                       // somebody who is a danger for the villagers
            foreach (UnitState w in workers) { UnitState e = NearestEnemy(w.Pos, 24); if (e != null) { near = e; break; } }
            UnitState guard = NearestEnemy(next, 27);
            bool clear = guard == null;
            bool storm = WhitePass.IsStorm(time);
            var front = new List<UnitState>();

            if (near != null && !(moving && storm))      // the nearest fighters, two for each of them, turn back. The others go on
            {
                int many = 1;
                foreach (UnitState e in enemies) if (Distance(e.Pos, near.Pos) < 12) many += 2;
                fighters.Sort((a, b) => Distance(a.Pos, near.Pos).CompareTo(Distance(b.Pos, near.Pos)));
                many = Math.Min(many, fighters.Count);
                var go = new List<UnitState>();
                foreach (UnitState f in fighters.GetRange(0, many)) if (Tools.Free(f) && Distance(f.Pos, near.Pos) > 5) go.Add(f);
                Order(CommandType.AttackMove, Ids(go), near.Pos);
                front.AddRange(fighters.GetRange(many, fighters.Count - many));
            }
            else front.AddRange(fighters);
            if (!storm && (toStorm > walk || guard != null && toStorm > 25) || moving) Gather(front, guard != null && !moving ? guard.Pos : next, guard != null ? 4 : 8, CommandType.AttackMove);
            else foreach (UnitState f in front) if (Idle(f)) { V2 warm = Distance(f.Pos, here) < Distance(f.Pos, next) || leg == 0 ? here : next; if (leg + (warm.X == next.X ? 1 : 0) > 0 && Distance(f.Pos, warm) > 10) Order(CommandType.AttackMove, new[] { f.Id }, warm); }

            if (!moving && !storm && clear && near == null && (toStorm > walk || leg >= WhitePass.Huts.Length)) moving = true;
            if (!moving && leg == 0 && toStorm < 45 && !storm) moving = true;      // the start has no hut: go in any case
            if (moving) Gather(workers, next, 11, CommandType.Move);
            Doing = "leg " + leg + (moving ? " walking" : " waiting") + (storm ? " in the storm" : "");
        }

        // ---------------------------------------------------------------- liraen.1: trees over the ford, then the Heart tree

        void MoveTheWood()
        {
            bool trees8 = sim.Goals[0].Done;
            bool leaves = hall != null && hall.Motion != BuildingMotion.Fixed || trees8;
            ref readonly UnitRule tree = ref Rules.Of(UnitKind.WalkingTree);
            bool pay = !trees8 && fighters.Count >= 6;       // now the trees come first
            if (!leaves) KeepVillage(14, 1, pay ? tree.Food : 0, pay ? tree.Wood : 0);
            Lead(Array.Empty<Stop>(), 99, 0, 80);
            V2 ford = WalkingWood.Ford, grove = WalkingWood.Grove;

            // trees: one after the other out of the wood that is nearest to the ford
            TeamState p = sim.Player;
            bool quiet = NearestEnemy(ford, 45) == null;
            if (!trees8 && fighters.Count >= 5 && trees.Count < 4 && sim.Tick % (Every * 3) == 0 && quiet && p.Population + Queued() + Rules.Of(UnitKind.WalkingTree).Pop <= p.PopulationCap)
            {
                NodeState best = null;
                foreach (NodeState n in sim.Nodes)
                    if (n.Kind == ResourceKind.Wood && n.Amount >= Rules.TreeWood && Distance(n.Pos, grove) > 30 && (best == null || Distance(n.Pos, ford) + Distance(n.Pos, grove) < Distance(best.Pos, ford) + Distance(best.Pos, grove))) best = n;
                if (best != null) sim.Enqueue(new Command { Type = CommandType.WakeTree, Target = best.Id });
            }
            foreach (UnitState t in trees)
                if (Idle(t) && Distance(t.Pos, grove) > WalkingWood.GroveRadius - 3)
                {
                    double a = (t.Id & 15) * 0.4;
                    Order(CommandType.Move, new[] { t.Id }, grove + new V2((float)Math.Cos(a), (float)Math.Sin(a)) * 12);
                }

            if (!trees8 || hall == null || Distance(hall.Pos, grove) <= WalkingWood.GroveRadius - 4 && hall.Motion == BuildingMotion.Fixed) return;
            // the Heart tree. It walks in straight lines: first in front of the ford, then through it, then up to the grove
            V2 to = hall.Pos.X + hall.Pos.Z < 238 ? new V2(116, 114) : hall.Pos.X + hall.Pos.Z < 282 ? new V2(146, 142) : grove;
            if (Distance(hall.Pos, new V2(116, 114)) < 8) to = new V2(146, 142);
            if (hall.Motion == BuildingMotion.Fixed || hall.Motion == BuildingMotion.Walking && Distance(hall.MoveGoal, to) > 3) sim.Enqueue(new Command { Type = CommandType.MoveBuilding, Target = hall.Id, Point = to });
            Doing = "the Heart tree walks at " + (int)hall.Pos.X + ", " + (int)hall.Pos.Z;
        }

        // ---------------------------------------------------------------- liraen.2: from forest to forest, when nobody will see it

        static readonly V2[] Cover = { new V2(66, 100), new V2(100, 132), new V2(134, 98), new V2(168, 130), new V2(202, 104) };

        void ThroughTheWood()
        {
            var all = new List<UnitState>(workers); all.AddRange(fighters);
            V2 next = leg < Cover.Length ? Cover[leg] : SilentWood.East;
            if (moving)
            {
                int there = 0;
                foreach (UnitState u in all) if (Distance(u.Pos, next) < 9) there++;
                if (there >= all.Count * 0.9f && leg < Cover.Length) { leg++; moving = false; }
                else Gather(all, next, 6, CommandType.Move);
                Doing = "leg " + leg + " walking";
                return;
            }
            Doing = "leg " + leg + " waiting";
            if (sim.Time < 12 || sim.Tick % (Every * 2) != 0) return;
            // A person watches the rounds and guesses. This player plays the next seconds in its head.
            var go = new Command { Type = CommandType.Move, Units = Ids(all), Point = next };
            bool late = sim.Time > SilentWood.SunriseAt - 60;
            // They have been found, and the soldiers are too few: whoever stays under the trees now is lost.
            int hunters = 0;
            foreach (UnitState e in enemies) if (e.TargetId != 0 && Distance(e.Pos, Middle(all)) < 26) hunters += Rules.Of(e.Kind).Class == UnitClass.Giant ? 4 : 1;
            bool found = hunters > 0 && fighters.Count < hunters * 2;
            if (!late && !found && !Unseen(go, Distance(Middle(all), next) / Rules.Of(Peoples.Unit(race, UnitRole.Worker)).Speed + 9)) return;
            sim.Enqueue(go);
            moving = true;
        }

        bool Unseen(Command c, float seconds)
        {
            ISim dream = sim.Copy();
            dream.Enqueue(c);
            for (int i = (int)(seconds * Rules.StepsPerSecond); i > 0; i--)
            {
                dream.Step();
                if (dream.Result == MatchResult.Lost) return false;
                if (i % 10 == 0) foreach (UnitState u in dream.Units) if (u.Team == Team.Enemy && u.Hp > 0 && u.TargetId != 0) return false;
            }
            return true;
        }

        // ---------------------------------------------------------------- dorrim.1: through the old way, to the prison, to the totem

        static readonly Stop[] Below = { Stop.To(102, 142), Stop.Through(0), Stop.To(168, 208), Stop.To(196, 214), Stop.To(CopperDeep.Prison), Stop.Break(0) };
        void IntoTheDeep() { KeepVillage(18); Lead(Below, 20, 5); }

        // ---------------------------------------------------------------- dorrim.2: gate, yard, gate, yard, gate, totem

        static readonly Stop[] Siege = { Stop.To(88, 150), Stop.Break(1), Stop.To(118, 160), Stop.Break(4), Stop.To(148, 118), Stop.Break(2), Stop.To(150, 148), Stop.Break(5), Stop.Break(3), Stop.Break(0) };
        void BreakTheRings() { KeepVillage(20); Lead(Siege, 22, 6); }

        // ---------------------------------------------------------------- gorrak.2: over the bridge, tower, barracks, Hall

        static readonly Stop[] ToTheVillage = { Stop.To(122, 142), Stop.To(100, 112), Stop.Break(8), Stop.Break(1), Stop.Break(0) };
        void TakeTheVillage() { KeepVillage(18); Lead(ToTheVillage, 24, 6); }

        // ---------------------------------------------------------------- gorrak.1: warriors first, the beasts behind them

        void DownTheRoad()
        {
            if (hall == null) return;
            V2[] road = LongRoad.Road;
            while (leg < road.Length - 1 && Distance(hall.Pos, road[leg]) < 9) leg++;
            V2 next = road[leg];
            bool closed = leg == 3 && GateStands();
            if (closed) enemies.RemoveAll(e => e.Pos.Z < LongRoad.Fence && Distance(e.Pos, hall.Pos) > 20);       // nobody can walk to them
            UnitState near = NearestEnemy(hall.Pos, 30) ?? NearestEnemy(next, 26);
            // the store on the way, and the gate of the fence
            BuildingState wall = null;
            foreach (BuildingState b in theirs)
            {
                BuildingRole role = Rules.Of(b.Kind).Role;
                if (role == BuildingRole.Wall && leg != 3) continue;
                if (role == BuildingRole.Store && (Distance(b.Pos, hall.Pos) > 60 || fighters.Count < 8 || b.Pos.Z > LongRoad.GlassLine(sim.Time) - 14) || role == BuildingRole.Tower && Distance(b.Pos, hall.Pos) > 40 || Distance(b.Pos, hall.Pos) > 80) continue;
                if (role == BuildingRole.Wall) { if (Have(BuildingRole.Hall) == 0 || Math.Abs(b.Pos.X - road[3].X) > 5) continue; }
                if (wall == null || Distance(b.Pos, Middle(fighters)) < Distance(wall.Pos, Middle(fighters))) wall = b;
            }
            if (near != null)
            {
                var go = new List<UnitState>();
                foreach (UnitState f in fighters) if (Tools.Free(f) && Distance(f.Pos, near.Pos) > 6) go.Add(f);
                Order(CommandType.AttackMove, Ids(go), near.Pos);
            }
            else if (wall != null)
            {
                var go = new List<UnitState>();
                foreach (UnitState f in fighters) if (Tools.Free(f) && f.TargetId != wall.Id) go.Add(f);
                Order(CommandType.WorkAt, Ids(go), default, wall.Id);
            }
            else Gather(fighters, hall.Pos + (next - hall.Pos) * 0.5f, 14, CommandType.AttackMove);

            if (closed && Distance(hall.Pos, new V2(70, 112)) < 45) OverTheFence();
            // The beasts walk when the road before them is free, or when they must.
            float line = LongRoad.GlassLine(sim.Time);
            bool free = NearestEnemy(next, 26) == null && near == null, fence = closed;
            bool go2 = line - hall.Pos.Z < 34 || free && !fence;
            foreach (BuildingState b in own)
            {
                V2 to = b == hall ? next : next + (b.Pos.Z > hall.Pos.Z ? new V2(0, 14) : new V2(14, 4));
                if (go2) { if (Distance(b.Pos, to) > 6 && Distance(b.MoveGoal, to) > 3) sim.Enqueue(new Command { Type = CommandType.MoveBuilding, Target = b.Id, Point = to }); }
                else if (b.Motion == BuildingMotion.Walking && Distance(b.MoveGoal, b.Pos) > 3 && !fence) sim.Enqueue(new Command { Type = CommandType.SettleBuilding, Target = b.Id });
            }
            foreach (UnitState w in workers) if (Idle(w) && Distance(w.Pos, hall.Pos) > 12) Order(CommandType.Move, new[] { w.Id }, hall.Pos + new V2(8, -8));

            foreach (BuildingState b in own)
                if (b.QueueLength < 2 && sim.Player.Population + Queued() < sim.Player.PopulationCap && Fighter(b, out UnitKind kind) && Pays(kind, 0))
                {
                    sim.Enqueue(new Command { Type = CommandType.SetRally, Target = b.Id, Point = hall.Pos + new V2(9, -9) });
                    sim.Enqueue(new Command { Type = CommandType.Train, Unit = kind, Target = b.Id });
                }
            Doing = "leg " + leg + (go2 ? " walking" : " waiting") + ", heart at " + (int)hall.Pos.X + ", " + (int)hall.Pos.Z + ", glass at " + (int)line;
        }

        /// Six warriors at once behind the fence, onto the archers.
        void OverTheFence()
        {
            UnitState goal = null;
            foreach (UnitState e in sim.Units) if (e.Team == Team.Enemy && e.Hp > 0 && e.Pos.Z < LongRoad.Fence && Math.Abs(e.Pos.X - 69) < 22 && (goal == null || Rules.Of(e.Kind).Range > Rules.Of(goal.Kind).Range)) goal = e;
            if (goal == null) return;
            var fly = new List<int>();
            foreach (UnitState f in fighters) if (fly.Count < Rules.ThrowMost && f.Height <= 0 && f.Pos.Z > LongRoad.Fence && Distance(f.Pos, goal.Pos) < Rules.ThrowMax - 3) fly.Add(f.Id);
            if (fly.Count >= 4) sim.Enqueue(new Command { Type = CommandType.ThrowUnits, Units = fly.ToArray(), Point = goal.Pos });
        }

        bool GateStands() { foreach (BuildingState b in theirs) if (Rules.Of(b.Kind).Role == BuildingRole.Gate) return true; return false; }
    }
}