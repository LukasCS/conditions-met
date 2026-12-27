// What units want, and how they walk: targets, jobs, ways, pushing each other apart.
using System;

namespace CM.Core
{
    internal sealed partial class Sim
    {
        // ---------------------------------------------------------------- finding neighbours, 8 m cells

        void BuildGrid()
        {
            Array.Fill(gridHead, (short)-1);
            Array.Clear(attackers, 0, attackers.Length);
            for (int i = M.Length - 1; i >= 0; i--)
            {
                if (!CanBeHit(i)) continue;
                int c = GridCell(U[i].Pos);
                gridNext[i] = gridHead[c]; gridHead[c] = (short)i;
                int e = UnitSlot(M[i].Enemy);
                if (e >= 0 && attackers[e] < 255) attackers[e]++;
            }
        }

        static int GridCell(V2 p) => Math.Max(0, Math.Min(G - 1, (int)(p.Z / 8))) * G + Math.Max(0, Math.Min(G - 1, (int)(p.X / 8)));

        /// Nearest enemy of unit i within the radius that lies inside the circle (leash). Targets that already have many attackers count as farther away.
        int FindEnemy(int i, float radius, V2 leashFrom, float leash)
        {
            V2 p = U[i].Pos;
            Team team = U[i].Team;
            if (team == Team.Neutral) return -1;
            bool melee = Rules.Of(U[i].Kind).Range <= 0;
            int own = UnitSlot(M[i].Enemy), best = -1;
            float bestScore = float.MaxValue;
            int x0 = Math.Max(0, (int)((p.X - radius) / 8)), x1 = Math.Min(G - 1, (int)((p.X + radius) / 8));
            int z0 = Math.Max(0, (int)((p.Z - radius) / 8)), z1 = Math.Min(G - 1, (int)((p.Z + radius) / 8));
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    for (int j = gridHead[z * G + x]; j >= 0; j = gridNext[j])
                    {
                        if (U[j].Team == team || U[j].Team == Team.Neutral || !CanBeHit(j)) continue;
                        float d = (U[j].Pos - p).Length;
                        if (U[j].Hidden && d > Rules.SpotRadius) continue;
                        if (d > radius || (U[j].Pos - leashFrom).Length > leash) continue;
                        float score = d;
                        if (melee)
                        {
                            int room = Rules.Of(U[j].Kind).Class == UnitClass.Giant ? 7 : 3, others = attackers[j] - (j == own ? 1 : 0);
                            if (others > room) score += (others - room) * 2.5f;
                        }
                        if (j == own) score -= 1.5f;      // does not change the target all the time
                        if (score >= bestScore) continue;
                        if (melee && d > 3 && !Ground.LineOpen(p, U[j].Pos, true)) continue;      // on the other side of the river
                        bestScore = score; best = j;
                    }
            return best;
        }

        /// walls = only walls and gates, otherwise everything but them: nobody breaks a whole wall because it is there.
        int FindEnemyBuilding(int i, float radius, bool walls = false)
        {
            int best = -1;
            float bestD = radius;
            for (int b = 0; b < BM.Length; b++)
            {
                if (!BM[b].Used || B[b].Team == U[i].Team || B[b].Team == Team.Neutral) continue;
                BuildingRole role = Rules.Of(B[b].Kind).Role;
                if ((role == BuildingRole.Wall || role == BuildingRole.Gate) != walls) continue;
                float d = Gap(U[i].Pos, b);
                if (d >= bestD) continue;
                bestD = d; best = b;
            }
            return best;
        }

        /// The piece of a wall that stands on the way of this unit, a few steps before it. -1 = none.
        int WallInWay(int i)
        {
            if (M[i].WantCell == 0 || FindEnemyBuilding(i, 6, true) < 0) return -1;
            int goal = Ground.Building[M[i].WantCell] != 0 ? M[i].WantCell : Ground.NearestOpen(M[i].WantCell), c = Ground.CellOf(U[i].Pos);
            int f = Ground.Field(goal, U[i].Team == Team.Enemy ? Ground.Raider : Ground.Breaking, tick);
            for (int k = 0; k < 4 && f >= 0; k++)
            {
                c = Ground.Down(f, c);
                if (c < 0) return -1;
                int b = Ground.Building[c] - 1;
                if (b < 0 || Ground.Shut[c] == 0) continue;
                BuildingRole role = Rules.Of(B[b].Kind).Role;
                return B[b].Team != U[i].Team && (role == BuildingRole.Wall || role == BuildingRole.Gate) ? b : -1;
            }
            return -1;
        }

        /// Distance from a point to the wall of a building, 0 inside.
        float Gap(V2 p, int building)
        {
            float half = Rules.Of(B[building].Kind).Size / 2;
            float x = Math.Max(0, Math.Abs(p.X - B[building].Pos.X) - half), z = Math.Max(0, Math.Abs(p.Z - B[building].Pos.Z) - half);
            return (float)Math.Sqrt(x * x + z * z);
        }

        /// The nearest point outside the wall.
        V2 AtWall(V2 p, int building)
        {
            float half = Rules.Of(B[building].Kind).Size / 2 + 0.7f;
            V2 c = B[building].Pos;
            float x = Math.Max(-half, Math.Min(half, p.X - c.X)), z = Math.Max(-half, Math.Min(half, p.Z - c.Z));
            if (Math.Abs(x) < half && Math.Abs(z) < half) { if (Math.Abs(x) > Math.Abs(z)) x = x < 0 ? -half : half; else z = z < 0 ? -half : half; }
            return new V2(c.X + x, c.Z + z);
        }

        // ---------------------------------------------------------------- what each unit wants

        void StepTargets()
        {
            for (int b = 0; b < BM.Length; b++) BM[b].Builders = 0;
            for (int i = 0; i < M.Length; i++)
            {
                if (!M[i].Used) continue;
                ref UnitMind m = ref M[i];
                m.Wants = false; m.Working = Working.No; m.Moved = false;
                if (m.NoLift > 0) m.NoLift -= Dt;
                if (U[i].Hp <= 0 || U[i].Activity == Activity.Held || U[i].Below || U[i].Height > 0) continue;
                if (m.PushSteps > 0) continue;
                if (m.Stun > 0) { m.Stun -= Dt; continue; }
                if (m.Landing > 0) { m.Landing -= Dt; continue; }
                Decide(i, ref m);
                if (m.Working == Working.Build)
                {
                    int b = BuildingSlot(m.Target);
                    if (BM[b].Builders >= Rules.MaxBuilders) m.Working = Working.No; else BM[b].Builders++;
                }
            }
        }

        void WantPlace(ref UnitMind m, V2 own, V2 group)
        {
            m.Wants = true; m.Want = own; m.WantCell = Ground.CellOf(group);
        }

        void WantBuilding(int i, ref UnitMind m, int b) => WantPlace(ref m, AtWall(U[i].Pos, b), B[b].Pos);

        void Decide(int i, ref UnitMind m)
        {
            var u = U[i];
            if (m.Job == Job.RunAway)
            {
                WantPlace(ref m, m.Goal, m.GroupGoal);
                if ((u.Pos - m.Goal).Length < 6) { m.Used = false; units.Remove(u); }      // gone beyond the hills
                return;
            }
            if (m.Job == Job.Leave)
            {
                WantPlace(ref m, m.Goal, m.GroupGoal);
                if ((u.Pos - m.Goal).Length < 4) { Emit(SimEventType.UnitLeft, u.Id, (int)u.Kind, u.Pos); m.Used = false; units.Remove(u); }
                return;
            }
            bool worker = Worker(u.Kind);
            if (!worker || m.Job == Job.Attack) { if (Fights(u.Kind) && Fighting(i, ref m)) return; }
            else if (u.Team == Team.Player && m.LastHitBy != 0 && m.Job != Job.Flee && m.LastHitTick >= tick - 1)
            {
                m.LastHitBy = 0;
                m.SavedJob = m.Job == Job.Build || m.Job == Job.Gather ? m.Job : Job.None; m.SavedTarget = m.Target;
                m.Job = Job.Flee; m.Stuck = 0; m.NextLeft = 0;
            }

            switch (m.Job)
            {
                case Job.None:
                    // back to the place it guards
                    if (!worker && (u.Pos - m.Post).Length > 3 && m.Stuck < 2) WantPlace(ref m, m.Post, m.Post);
                    else if (!Fights(u.Kind)) FindOwnWork(i);
                    break;

                case Job.Follow: DecideFollow(i, ref m); break;
                case Job.Haul: DecideHaul(i, ref m); break;
                case Job.Graze: DecideGraze(i, ref m); break;

                case Job.March:
                case Job.Move:
                case Job.AttackMove:
                case Job.Path:
                {
                    float d = (u.Pos - m.Goal).Length;
                    bool last = m.PathIndex + 1 >= m.PathCount;
                    // On the way a point counts as reached early; at the end a crowd may make it impossible to stand on the exact place.
                    bool there = d < (last ? 0.35f : 2.5f) || m.Stuck > 0.8f && d < 4 || m.Stuck > 6;
                    if (!there) { WantPlace(ref m, m.Goal, m.GroupGoal); break; }
                    if (last && !m.Loop)
                    {
                        int end = m.EndTarget;
                        GiveJob(i, Job.None);
                        if (end != 0) GiveWork(i, end);
                        break;
                    }
                    m.PathIndex = last ? 0 : m.PathIndex + 1;
                    SetPathGoal(i);
                    WantPlace(ref m, m.Goal, m.GroupGoal);
                    break;
                }

                case Job.Attack: GiveJob(i, Job.None); break;      // the target is gone
                case Job.Gather: DecideGather(i, ref m); break;
                case Job.Build: DecideBuild(i, ref m); break;
                case Job.Deliver:
                    if (u.CarryAmount <= 0) GiveJob(i, Job.None); else GoAndDeliver(i, ref m);
                    break;

                case Job.Flee:
                {
                    int hall = BuildingSlot(hallId);
                    if (hall >= 0 && Gap(u.Pos, hall) > 2.5f && m.Stuck < 3) WantBuilding(i, ref m, hall);
                    else if (tick - m.LastHitTick > 60 && FindEnemy(i, Rules.SeeRadius, u.Pos, Rules.SeeRadius) < 0)
                    {
                        Job job = m.SavedJob; int target = m.SavedTarget;
                        GiveJob(i, job, target);
                    }
                    break;
                }

                case Job.Raid:
                {
                    Circle crossing = (int)m.Way < valley.Crossings.Length ? valley.Crossings[(int)m.Way] : default;
                    if (m.Stage == 0 && valley.Crossings.Length == 0) m.Stage = 1;
                    if (m.Stage == 0)
                    {
                        if (crossing.DistanceTo(u.Pos.X, u.Pos.Z) < crossing.R || crossing.DistanceTo(u.Pos.X, u.Pos.Z) < crossing.R + 5 && m.Stuck > 1) m.Stage = 1;
                        else { WantPlace(ref m, crossing.Centre, crossing.Centre); break; }
                    }
                    int hall = BuildingSlot(hallId);
                    if (hall >= 0) WantBuilding(i, ref m, hall); else if ((u.Pos - mission.Home).Length > 3) WantPlace(ref m, mission.Home, mission.Home);
                    break;
                }

                case Job.Guard:
                    if ((u.Pos - m.Post).Length > 1.5f && m.Stuck < 2) WantPlace(ref m, m.Post, m.Post);
                    break;
            }
        }

        // ---------------------------------------------------------------- fighting: choosing and approaching

        /// True when the unit is busy with an enemy in this step.
        bool Fighting(int i, ref UnitMind m)
        {
            var u = U[i];
            bool order = m.Job == Job.Attack;
            if (m.Job == Job.Move) { m.Enemy = 0; return false; }
            if (order) m.Enemy = m.Target;
            // An order to attack something behind a wall: first the wall.
            if (m.Blocker != 0 && BuildingSlot(m.Blocker) < 0) m.Blocker = 0;
            if (order && m.Blocker == 0 && m.Stuck > 1.5f && WallInWay(i) is int wall && wall >= 0 && B[wall].Id != m.Target) m.Blocker = B[wall].Id;
            if (order && m.Blocker != 0) m.Enemy = m.Blocker;

            int e = UnitSlot(m.Enemy), b = e >= 0 ? -1 : BuildingSlot(m.Enemy);
            bool valid = e >= 0 ? CanBeHit(e) && U[e].Team != u.Team : b >= 0;
            if (!valid) { e = b = -1; m.Enemy = 0; if (order) { m.Job = Job.None; m.Post = u.Pos; m.Target = 0; order = false; } }

            if (!order && (!valid || (tick + i) % 5 == 0))
            {
                bool player = u.Team == Team.Player, raid = m.Job == Job.Raid, guard = m.Job == Job.Guard, follow = m.Job == Job.Follow, machine = IsMachine(u.Kind);
                float radius = raid ? Rules.RaidUnitRadius : Math.Max(Rules.SeeRadius, Rules.Of(u.Kind).Range), leash = guard ? Rules.GuardRadius : follow ? Rules.BannerLeash : m.Job == Job.None ? Rules.ChaseRadius : 60;
                V2 from = guard || follow ? m.GroupGoal : m.Job == Job.None ? m.Post : u.Pos;
                int found = machine ? -1 : FindEnemy(i, radius, from, leash);      // machines look only for walls and houses
                if (found < 0 && m.LastHitBy != 0 && !machine)      // shot at from farther away
                {
                    int a = UnitSlot(m.LastHitBy);
                    if (a >= 0 && CanBeHit(a) && tick - m.LastHitTick < 100 && (U[a].Pos - from).Length <= leash && (U[a].Pos - u.Pos).Length < 24
                        && (Rules.Of(u.Kind).Range > 0 || Ground.LineOpen(u.Pos, U[a].Pos, true))) found = a;
                }
                if (found >= 0) { m.Enemy = U[found].Id; e = found; b = -1; }
                else
                {
                    float far = machine ? Rules.Of(u.Kind).Range : 0;
                    int h = raid || m.Job == Job.March && !player ? FindEnemyBuilding(i, Math.Max(far, Rules.RaidBuildingRadius)) : player ? FindEnemyBuilding(i, Math.Max(far, m.Job == Job.None ? 6 : 10)) : -1;
                    if (h < 0) h = machine ? FindEnemyBuilding(i, far, true) : raid || player || m.Job == Job.March ? WallInWay(i) : -1;
                    if (h >= 0 && b >= 0 && Gap(u.Pos, b) < Gap(u.Pos, h) + 2) h = b;      // stays with the wall it is breaking
                    m.Enemy = h >= 0 ? B[h].Id : 0; e = -1; b = h;
                }
            }
            if (m.Enemy == 0) return false;

            float range = Rules.Of(u.Kind).Range, own = Rules.Of(u.Kind).Radius;
            if (e >= 0)
            {
                float reach = Reach(u.Kind, U[e].Kind);
                if ((U[e].Pos - u.Pos).Length <= reach) m.Working = Working.Fight;
                else WantPlace(ref m, U[e].Pos, U[e].Pos);
            }
            else if (Gap(u.Pos, b) <= (range > 0 ? range : own + 0.9f + (m.Stuck > 0.5f ? 1.5f : 0))) m.Working = Working.Fight;      // in a crowd the arm is longer
            else WantBuilding(i, ref m, b);
            if (m.Wants && m.Stuck > 3 && !order) { m.Enemy = 0; m.Stuck = 0; m.Wants = false; return false; }
            return true;
        }

        static float Reach(UnitKind a, UnitKind b)
        {
            ref readonly var r = ref Rules.Of(a);
            return (r.Range > 0 ? r.Range : r.Radius + 0.7f) + Rules.Of(b).Radius;
        }

        // ---------------------------------------------------------------- walking

        void StepMovement()
        {
            for (int i = 0; i < M.Length; i++)
            {
                if (!M[i].Used || U[i].Hp <= 0 || U[i].Activity == Activity.Held || U[i].Below || U[i].Height > 0) continue;
                ref UnitMind m = ref M[i];
                var u = U[i];
                if (m.PushSteps > 0) { Pushed(i, ref m); continue; }
                if (!m.Wants && m.Stun <= 0 && Ground.Shut[Ground.CellOf(u.Pos)] != 0) WantPlace(ref m, u.Pos, u.Pos);      // climbs out of the water
                V2 step = default;
                float speed = Rules.Of(u.Kind).Speed * Dt * SpeedOf(u.Team);
                if (m.Wants && Route(i, ref m, out V2 way))
                {
                    V2 d = way - u.Pos;
                    float length = d.Length;
                    step = length <= speed ? d : d * (speed / length);
                    if (length > 0.05f) u.FacingDeg = Degrees(d);
                    m.Moved = true;
                }
                V2 apart = m.Working == Working.No || m.Wants ? Apart(i, step) : Apart(i, step) * 0.25f;
                V2 before = u.Pos;
                if (step.X != 0 || step.Z != 0 || apart.X != 0 || apart.Z != 0) u.Pos = Slide(before, before + step + apart);
                if (m.Wants)
                {
                    float done = (u.Pos - before).Length;
                    if (done < speed * 0.35f) m.Stuck += Dt; else m.Stuck = Math.Max(0, m.Stuck - Dt * 2);
                }
                else if (m.Working != Working.No) m.Stuck = 0;
            }
        }

        float SpeedOf(Team team) => team == Team.Enemy && Setup.Gift == GiftKind.ChronoVeil ? Rules.ChronoSpeed : 1;
        static float Degrees(V2 d) { float a = (float)(Math.Atan2(d.X, d.Z) * 180 / Math.PI); return a < 0 ? a + 360 : a; }

        /// The next point to walk to. False = no way at the moment.
        bool Route(int i, ref UnitMind m, out V2 way)
        {
            V2 p = U[i].Pos;
            int cell = Ground.CellOf(p);
            if (Ground.Shut[cell] != 0) { way = Ground.Middle(Ground.NearestOpen(cell)); m.NextLeft = 0; return true; }      // out of the water

            m.NextLeft--;
            if (m.NextLeft > 0 && (m.NextGoal - m.Want).Length < 1 && ((m.Next - p).Length > 0.6f || (m.Next - m.Want).Length < 0.01f)) { way = m.Next; return true; }
            m.NextGoal = m.Want;
            m.NextLeft = 8 + (i & 3);
            way = m.Want;
            if (!Ground.LineOpen(p, m.Want))
            {
                int goal = Ground.Building[m.WantCell] != 0 ? m.WantCell : Ground.NearestOpen(m.WantCell);
                bool enemy = U[i].Team == Team.Enemy;
                int f = Ground.Field(goal, enemy ? Ground.Raider : Ground.Own, tick);
                if (!enemy && f >= 0 && Ground.Distance(f, cell) == Ground.Far) f = Ground.Field(goal, Ground.Breaking, tick);      // behind walls: as far as the wall
                m.NextLeft = f < 0 ? 1 : m.NextLeft;
                if (f < 0 || Ground.Distance(f, cell) == Ground.Far) { m.Next = p; return false; }
                int c = cell, best = -1;
                for (int k = 0; k < 10; k++)
                {
                    c = Ground.Down(f, c);
                    if (c < 0) break;
                    if (Ground.LineOpen(p, Ground.Middle(c))) best = c; else if (k > 0) break;
                }
                if (best < 0) { m.Next = p; m.NextLeft = 2; return false; }
                way = Ground.Middle(best);
            }
            m.Next = way;
            return true;
        }

        /// How far the neighbours push this unit in this step. Who works stands firm, who walks goes around on the right side.
        V2 Apart(int i, V2 step)
        {
            V2 p = U[i].Pos;
            ref readonly var rule = ref Rules.Of(U[i].Kind);
            bool walks = step.X != 0 || step.Z != 0;
            float ax = 0, az = 0;
            int x0 = Math.Max(0, (int)((p.X - 3.6f) / 8)), x1 = Math.Min(G - 1, (int)((p.X + 3.6f) / 8));
            int z0 = Math.Max(0, (int)((p.Z - 3.6f) / 8)), z1 = Math.Min(G - 1, (int)((p.Z + 3.6f) / 8));
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    for (int j = gridHead[z * G + x]; j >= 0; j = gridNext[j])
                    {
                        if (j == i) continue;
                        float dx = p.X - U[j].Pos.X, dz = p.Z - U[j].Pos.Z, room = rule.Radius + Rules.Of(U[j].Kind).Radius, d2 = dx * dx + dz * dz;
                        if (d2 >= room * room || !CanBeHit(j)) continue;
                        // Villagers squeeze past each other, otherwise a busy storehouse becomes a wall.
                        if (Worker(U[i].Kind) && Worker(U[j].Kind)) { room *= 0.6f; if (d2 >= room * room) continue; }
                        float d = (float)Math.Sqrt(d2);
                        if (d < 0.01f) { double a = i * 2.399; dx = (float)Math.Cos(a); dz = (float)Math.Sin(a); d = 1; d2 = 0; }
                        float over = room - (d2 == 0 ? 0 : d), k = over * (M[j].Working != Working.No ? 0.7f : 0.45f) / d;
                        ax += dx * k; az += dz * k;
                        if (walks && dx * step.X + dz * step.Z < 0)      // the other one is in front
                        {
                            float side = over * 0.6f / Math.Max(0.001f, (float)Math.Sqrt(step.X * step.X + step.Z * step.Z));
                            ax += step.Z * side; az -= step.X * side;
                        }
                    }
            // trunks, bushes and rocks
            int cx = (int)(p.X / 2), cz = (int)(p.Z / 2);
            for (int z = Math.Max(0, cz - 1); z <= Math.Min(Ground.N - 1, cz + 1); z++)
                for (int x = Math.Max(0, cx - 1); x <= Math.Min(Ground.N - 1, cx + 1); x++)
                {
                    int n = nodeAt[z * Ground.N + x] - 1;
                    if (n < 0) continue;
                    float dx = p.X - Nd[n].Pos.X, dz = p.Z - Nd[n].Pos.Z, room = NodeRadius(Nd[n].Kind) + 0.4f, d = (float)Math.Sqrt(dx * dx + dz * dz);
                    if (d >= room) continue;
                    if (d < 0.01f) { dx = 1; dz = 0; d = 1; }
                    float k = (room - d) * 0.5f / d;
                    ax += dx * k; az += dz * k;
                    if (walks) { ax += step.Z * 0.5f; az -= step.X * 0.5f; }
                }
            float length = (float)Math.Sqrt(ax * ax + az * az);
            const float most = 0.16f;
            return length > most ? new V2(ax * most / length, az * most / length) : new V2(ax, az);
        }

        internal static float NodeRadius(ResourceKind kind) => kind == ResourceKind.Gold || kind == ResourceKind.Stone ? 1.3f : kind == ResourceKind.Wood ? 0.4f : 0.7f;

        V2 Slide(V2 from, V2 to)
        {
            to = new V2(Math.Max(0.5f, Math.Min(255.5f, to.X)), Math.Max(0.5f, Math.Min(255.5f, to.Z)));
            if (Ground.Open(to) || !Ground.Open(from)) return to;
            var x = new V2(to.X, from.Z);
            if (Ground.Open(x)) return x;
            var z = new V2(from.X, to.Z);
            return Ground.Open(z) ? z : from;
        }

        /// One step of a throw by the wind.
        void Pushed(int i, ref UnitMind m)
        {
            var u = U[i];
            V2 to = u.Pos + m.PushStep;
            bool outside = !(to.X > 0.5f && to.Z > 0.5f && to.X < 255.5f && to.Z < 255.5f);
            byte shut = outside ? (byte)2 : Ground.Shut[Ground.CellOf(to)];
            if (shut >= 2) m.PushSteps = 0;
            else
            {
                u.Pos = to;
                m.PushSteps--;
                if (shut == 1 && !m.PushWet)
                {
                    m.PushWet = true;
                    m.PushSteps = Math.Min(m.PushSteps, 1);
                    HurtUnit(i, Rules.WindWaterDamage, 0);
                }
            }
            if (m.PushSteps <= 0) { m.Stun = Rules.WindStun; m.PushWet = false; m.NextLeft = 0; }
        }
    }
}
