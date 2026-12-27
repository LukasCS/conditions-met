// What each command does. Every refusal is an event with a reason.
using System;

namespace CM.Core
{
    internal sealed partial class Sim
    {
        void Refuse(Command c, RefuseReason reason, V2 pos) =>
            Emit(SimEventType.Refused, (int)c.Type, c.Units.Length > 0 ? c.Units[0] : c.Target, pos, default, 0, reason);

        /// Own unit that can take an order now.
        int OwnUnit(int id) { int s = UnitSlot(id); return s >= 0 && U[s].Team == Team.Player && U[s].Hp > 0 && !U[s].Below && U[s].Height <= 0 ? s : -1; }

        void Run(Command c)
        {
            switch (c.Type)
            {
                case CommandType.Move:
                case CommandType.AttackMove:
                case CommandType.Path: Walk(c); break;
                case CommandType.WorkAt: WorkAt(c); break;
                case CommandType.Build: Build(c); break;
                case CommandType.Train: Train(c); break;
                case CommandType.CancelTrain: CancelTrain(c); break;
                case CommandType.AdvanceAge: AdvanceAge(c); break;
                case CommandType.Lift: Lift(c); break;
                case CommandType.Drop: Drop(c); break;
                case CommandType.CastWind:
                case CommandType.CastHeal:
                case CommandType.CastMeteor: Cast(c); break;
                case CommandType.Stop:
                    foreach (int id in c.Units) { int s = OwnUnit(id); if (s >= 0 && U[s].Activity != Activity.Held) GiveJob(s, Job.None); }
                    break;
                case CommandType.SetRally:
                {
                    int b = OwnBuilding(c.Target);
                    if (b < 0) { Refuse(c, RefuseReason.WrongTarget, c.Point); break; }
                    B[b].Rally = Inside(c.Point);
                    int n = NodeNear(c.Point, 2.5f);
                    BM[b].RallyNode = n < 0 ? 0 : Nd[n].Id;
                    break;
                }
                case CommandType.TutorialDone: StartWaveClock(); break;
                default: Special(c); break;      // Sim.Specials.cs
            }
        }

        static V2 Inside(V2 p) => new V2(Math.Max(1, Math.Min(255, p.X)), Math.Max(1, Math.Min(255, p.Z)));
        int OwnBuilding(int id) { int s = BuildingSlot(id); return s >= 0 && B[s].Team == Team.Player ? s : -1; }

        /// A new order: forgets the old one.
        void GiveJob(int slot, Job job, int target = 0)
        {
            ref UnitMind m = ref M[slot];
            m.Job = job; m.Target = target; m.SavedJob = Job.None; m.SavedTarget = 0; m.EndTarget = 0; m.Enemy = 0; m.LastHitBy = 0; m.Delivering = false; m.Hungry = false;
            m.PathCount = 0; m.PathIndex = 0; m.Loop = false; m.Stuck = 0; m.NextLeft = 0; m.Load = 0; m.Passage = 0; m.PassageFrom = 0; m.PassageBack = false; m.Blocker = 0;
            m.Post = m.Goal = m.GroupGoal = U[slot].Pos;
        }

        // ---------------------------------------------------------------- walking

        void Walk(Command c)
        {
            int count = 0;
            V2 from = default;
            foreach (int id in c.Units) { int s = OwnUnit(id); if (s >= 0 && U[s].Activity != Activity.Held) { count++; from += U[s].Pos; } }
            bool path = c.Type == CommandType.Path;
            if (count == 0 || path && c.Path.Length == 0) { Refuse(c, RefuseReason.WrongTarget, c.Point); return; }
            from *= 1f / count;

            // Long lines are thinned out to 32 points; the last point always stays.
            int points = path ? Math.Min(Rules.MaxPath, c.Path.Length) : 1;
            V2 first = path ? c.Path[0] : c.Point, dir = first - from;
            if (path && c.Path.Length > 1 && dir.Length < 4) dir = c.Path[1] - c.Path[0];
            dir = dir.Length > 0.1f ? dir * (1 / dir.Length) : new V2(0, 1);
            var right = new V2(dir.Z, -dir.X);
            int rows = Math.Max(1, (int)Math.Round(Math.Sqrt(count * 0.6))), columns = (count + rows - 1) / rows, i = 0;
            foreach (int id in c.Units)
            {
                int s = OwnUnit(id);
                if (s < 0 || U[s].Activity == Activity.Held) continue;
                GiveJob(s, path ? Job.Path : c.Type == CommandType.Move ? Job.Move : Job.AttackMove);
                ref UnitMind m = ref M[s];
                float side = (i % columns - (Math.Min(columns, count - i / columns * columns) - 1) * 0.5f) * 1.7f, back = -(i / columns) * 1.7f;
                V2 offset = right * side + dir * back;
                i++;
                for (int k = 0; k < points; k++)
                    paths[s * Rules.MaxPath + k] = path ? c.Path[points < 2 ? 0 : (int)((long)k * (c.Path.Length - 1) / (points - 1))] : c.Point;
                m.PathCount = points; m.Loop = path && c.Loop; m.EndTarget = path ? c.Target : 0;
                m.Offset = offset;
                SetPathGoal(s);
            }
        }

        void SetPathGoal(int slot)
        {
            ref UnitMind m = ref M[slot];
            V2 g = Inside(paths[slot * Rules.MaxPath + m.PathIndex]);
            int cell = Ground.CellOf(g), open = Ground.NearestOpen(cell);
            if (open != cell) g = Ground.Middle(open);
            V2 own = Inside(g + m.Offset);
            m.GroupGoal = g;
            m.Goal = Ground.Open(own) && Ground.LineOpen(g, own) ? own : g;
            m.NextLeft = 0; m.Stuck = 0;
        }

        // ---------------------------------------------------------------- work

        void WorkAt(Command c)
        {
            bool any = false;
            V2 pos = c.Point;
            foreach (int id in c.Units)
            {
                int s = OwnUnit(id);
                if (s < 0 || U[s].Activity == Activity.Held) continue;
                pos = U[s].Pos;
                if (GiveWork(s, c.Target)) any = true;
            }
            if (!any) Refuse(c, RefuseReason.WrongTarget, pos);
        }

        /// Gives the job that belongs to the target. False = this unit can do nothing there.
        bool GiveWork(int slot, int target)
        {
            bool villager = Worker(U[slot].Kind);
            int e = UnitSlot(target);
            if (e >= 0)
            {
                if (U[e].Team != Team.Enemy || U[e].Hp <= 0 || !Fights(U[slot].Kind)) return false;
                GiveJob(slot, Job.Attack, target);
                M[slot].Enemy = target;
                return true;
            }
            int n = NodeSlot(target);
            if (n >= 0)
            {
                if (!villager || !Ripe(n)) return false;
                GiveJob(slot, Job.Gather, target);
                return true;
            }
            int b = BuildingSlot(target);
            if (b < 0) return false;
            if (B[b].Team == Team.Enemy) { if (!Fights(U[slot].Kind)) return false; GiveJob(slot, Job.Attack, target); M[slot].Enemy = target; return true; }
            if (B[b].Kind == BuildingKind.Market && U[slot].Kind == UnitKind.TradeCart || B[b].Kind == BuildingKind.FoodCellar && U[slot].Kind == UnitKind.OreCart && CellarFree(b, slot))
            {
                if (B[b].BuildProgress < 1) return false;
                GiveJob(slot, Job.Haul, target);
                return true;
            }
            if (!villager) return false;
            if (B[b].BuildProgress < 1 || B[b].Hp < B[b].MaxHp) { GiveJob(slot, Job.Build, target); return true; }
            if (IsFarm(B[b].Kind))
            {
                if (FarmTaken(b, U[slot].Id)) { b = FindFarm(U[slot].Pos, U[slot].Id); if (b < 0) return false; }
                GiveJob(slot, Job.Gather, B[b].Id);
                BM[b].Worker = U[slot].Id;
                return true;
            }
            if (Rules.Of(B[b].Kind).DropPoint && U[slot].CarryAmount > 0) { GiveJob(slot, Job.Deliver, target); return true; }
            return false;
        }

        // ---------------------------------------------------------------- building and training

        internal bool CanPlace(BuildingKind kind, V2 p, int quarterTurns)
        {
            if (!Room(kind, p, -1)) return false;
            p = Rules.Snap(kind, p);
            float half = Rules.Of(kind).Size / 2;
            if (Rules.Of(kind).Role == BuildingRole.Gate) return true;      // people step aside, as for a wall
            for (int i = 0; i < M.Length; i++)
                if (CanBeHit(i) && Math.Abs(U[i].Pos.X - p.X) < half + 0.3f && Math.Abs(U[i].Pos.Z - p.Z) < half + 0.3f) return false;
            return true;
        }

        /// The land and the houses leave room. People are not looked at. except = a building that does not count, because it is the one that moves.
        /// A gate may stand where only own walls are.
        bool Room(BuildingKind kind, V2 p, int except)
        {
            if (!Rules.Exists(kind) || !Ground.Land.CanPlace(kind, p, 0)) return false;
            p = Rules.Snap(kind, p);
            float half = Rules.Of(kind).Size / 2;
            bool gate = Rules.Of(kind).Role == BuildingRole.Gate;
            for (int z = (int)((p.Z - half) / 2); z < (int)((p.Z + half) / 2); z++)
                for (int x = (int)((p.X - half) / 2); x < (int)((p.X + half) / 2); x++)
                {
                    int c = z * Ground.N + x, b = Ground.Building[c] - 1;
                    if (nodeAt[c] != 0) return false;
                    if (b >= 0 && (b == except || gate && B[b].Team == Team.Player && Rules.Of(B[b].Kind).Role == BuildingRole.Wall)) continue;
                    if (b >= 0 || Ground.Shut[c] != 0) return false;
                }
            return true;
        }

        /// Buildings of another people can not be built. Something that a mission gives (Buildable, race of nobody) can.
        bool MayBuild(BuildingKind kind) => Peoples.Of(kind) is BuildingInfo i && i.Race == Setup.Race;

        void Build(Command c)
        {
            if (!Rules.Exists(c.Building) || !Rules.Of(c.Building).Buildable) { Refuse(c, RefuseReason.WrongTarget, c.Point); return; }
            BuildingRule r = Rules.Of(c.Building);
            var why = !MayBuild(c.Building) ? RefuseReason.NotThisPeople : Player.Age < r.Age ? RefuseReason.NeedsAge : !CanPlace(c.Building, c.Point, c.QuarterTurns) || buildings.Count >= Rules.MaxBuildings ? RefuseReason.Blocked
                : Player.Food < r.Food ? RefuseReason.NotEnoughFood : Player.Wood < r.Wood ? RefuseReason.NotEnoughWood : Player.Gold < r.Gold ? RefuseReason.NotEnoughGold
                : Player.Stone < r.Stone ? RefuseReason.NotEnoughStone : RefuseReason.None;
            if (why != RefuseReason.None) { Refuse(c, why, c.Point); return; }
            Player.Food -= r.Food; Player.Wood -= r.Wood; Player.Gold -= r.Gold; Player.Stone -= r.Stone;
            MakeRoomForGate(c.Building, Rules.Snap(c.Building, c.Point));
            var b = AddBuilding(c.Building, Team.Player, Rules.Snap(c.Building, c.Point), c.QuarterTurns, 0);
            Emit(SimEventType.BuildingPlaced, b.Id, (int)b.Kind, b.Pos);
            foreach (int id in c.Units)
            {
                int s = OwnUnit(id);
                if (s < 0 || !Worker(U[s].Kind) || U[s].Activity == Activity.Held) continue;
                Job before = M[s].Job; int work = M[s].Target;
                GiveJob(s, Job.Build, b.Id);
                if (before == Job.Gather) { M[s].SavedJob = before; M[s].SavedTarget = work; }      // goes back to it afterwards
            }
        }

        void Train(Command c)
        {
            if (!Rules.Exists(c.Unit) || !Rules.Of(c.Unit).Trainable) { Refuse(c, RefuseReason.WrongTarget, c.Point); return; }
            UnitRule r = Rules.Of(c.Unit);
            int n = Math.Max(1, Math.Min(Rules.MaxQueue, c.Count));
            for (int k = 0; k < n; k++)
            {
                int b = c.Target != 0 ? OwnBuilding(c.Target) : BestTrainer(r.From);
                V2 pos = b >= 0 ? B[b].Pos : c.Point;
                RefuseReason why = Player.Age < r.Age ? RefuseReason.NeedsAge
                    : b < 0 || B[b].Kind != r.From || B[b].BuildProgress < 1 ? RefuseReason.WrongTarget
                    : BM[b].Queue >= Rules.MaxQueue ? RefuseReason.Blocked
                    : Player.Food < r.Food ? RefuseReason.NotEnoughFood : Player.Wood < r.Wood ? RefuseReason.NotEnoughWood : Player.Gold < r.Gold ? RefuseReason.NotEnoughGold
                    : Player.Stone < r.Stone ? RefuseReason.NotEnoughStone
                    : PopulationWithQueues() + r.Pop > Player.PopulationCap ? RefuseReason.PopulationFull : RefuseReason.None;
                if (why != RefuseReason.None) { if (k == 0) Refuse(c, why, pos); return; }
                Player.Food -= r.Food; Player.Wood -= r.Wood; Player.Gold -= r.Gold; Player.Stone -= r.Stone;
                if (BM[b].Queue == 0) BM[b].TrainLeft = r.TrainSeconds;
                queues[b * Rules.MaxQueue + BM[b].Queue++] = c.Unit;
                ShowQueue(b);
            }
        }

        int BestTrainer(BuildingKind kind)
        {
            int best = -1;
            for (int i = 0; i < BM.Length; i++)
                if (BM[i].Used && B[i].Team == Team.Player && B[i].Kind == kind && B[i].BuildProgress >= 1 && (best < 0 || BM[i].Queue < BM[best].Queue)) best = i;
            return best;
        }

        int PopulationWithQueues()
        {
            CountPopulation();
            int n = Player.Population;
            for (int i = 0; i < BM.Length; i++)
                if (BM[i].Used) for (int k = 0; k < BM[i].Queue; k++) n += Rules.Of(queues[i * Rules.MaxQueue + k]).Pop;
            return n;
        }

        void ShowQueue(int slot)
        {
            B[slot].QueueLength = BM[slot].Queue;
            if (BM[slot].Queue == 0) { B[slot].TrainProgress = 0; return; }
            B[slot].Training = queues[slot * Rules.MaxQueue];
            B[slot].TrainProgress = 1 - BM[slot].TrainLeft / Rules.Of(B[slot].Training).TrainSeconds;
        }

        void CancelTrain(Command c)
        {
            int b = OwnBuilding(c.Target);
            if (b < 0 || BM[b].Queue == 0) { Refuse(c, RefuseReason.WrongTarget, c.Point); return; }
            UnitRule r = Rules.Of(queues[b * Rules.MaxQueue + --BM[b].Queue]);
            Player.Food += r.Food; Player.Wood += r.Wood; Player.Gold += r.Gold; Player.Stone += r.Stone;
            ShowQueue(b);
        }

        void AdvanceAge(Command c)
        {
            V2 hall = Heart;
            AgeRule next = Rules.AgeCost(Player.Age + 1);
            if (Player.Age >= mission.LastAge || Player.AgeProgress > 0) { Refuse(c, RefuseReason.WrongTarget, hall); return; }
            if (!ReadyForNextAge()) { Refuse(c, RefuseReason.Locked, hall); return; }
            if (Player.Food < next.Food) { Refuse(c, RefuseReason.NotEnoughFood, hall); return; }
            if (Player.Gold < next.Gold) { Refuse(c, RefuseReason.NotEnoughGold, hall); return; }
            Player.Food -= next.Food; Player.Gold -= next.Gold;
            Player.AgeProgress = 0.0001f;
        }

        /// Two different finished buildings of this age. The Hall, houses and farms do not count: storehouse and barracks do.
        /// For the last age that is the house of the siege machines and a gate.
        bool ReadyForNextAge()
        {
            int first = -1;
            for (int i = 0; i < BM.Length; i++)
            {
                if (!BM[i].Used || B[i].Team != Team.Player || B[i].BuildProgress < 1) continue;
                BuildingRule r = Rules.Of(B[i].Kind);
                if (r.Age != Player.Age || r.Role == BuildingRole.Hall || r.Role == BuildingRole.House || r.Role == BuildingRole.Farm || r.Role == BuildingRole.Wall) continue;
                if (first < 0) first = i; else if (B[i].Kind != B[first].Kind) return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- picking up (6.7)

        void Lift(Command c)
        {
            foreach (int id in c.Units)
            {
                int s = OwnUnit(id);
                if (s < 0 || U[s].Activity == Activity.Held) { Refuse(c, RefuseReason.WrongTarget, s < 0 ? c.Point : U[s].Pos); continue; }
                if (M[s].NoLift > 0) { Refuse(c, RefuseReason.Cooldown, U[s].Pos); continue; }
                Job job = M[s].Job == Job.Flee ? M[s].SavedJob : M[s].Job;
                int work = M[s].Job == Job.Flee ? M[s].SavedTarget : M[s].Target;
                GiveJob(s, Job.None);
                if (job == Job.Gather || job == Job.Build) { M[s].SavedJob = job; M[s].SavedTarget = work; }      // for a refused drop
                M[s].Place = U[s].Pos;
                M[s].Stun = M[s].Landing = 0; M[s].PushSteps = 0;
                U[s].Activity = Activity.Held; U[s].TargetId = 0;
            }
        }

        void Drop(Command c)
        {
            foreach (int id in c.Units)
            {
                int s = OwnUnit(id);
                if (s < 0 || U[s].Activity != Activity.Held) { Refuse(c, RefuseReason.WrongTarget, c.Point); continue; }
                ref UnitMind m = ref M[s];
                V2 p = c.Point;
                int target = c.Target != 0 ? c.Target : Worker(U[s].Kind) ? WhatLiesAt(p) : 0;
                RefuseReason why = RefuseReason.None;
                bool outside = !(p.X >= 0 && p.Z >= 0 && p.X < 256 && p.Z < 256);
                int cell = outside ? 0 : Ground.CellOf(p), under = outside ? -1 : Ground.Building[cell] - 1;
                if (outside || Ground.Shut[cell] == 1 || Ground.Shut[cell] == Ground.Rock) why = RefuseReason.Blocked;
                else if (NearEnemyBuilding(p, Rules.NoDropNearEnemy)) why = RefuseReason.TooCloseToEnemy;

                U[s].Activity = Activity.Idle;
                m.NoLift = Rules.NoLiftSeconds; m.Landing = Rules.LandingSeconds;
                if (why == RefuseReason.None)
                {
                    bool work = target != 0 && GiveWork(s, target);
                    if (under >= 0 && Rules.Of(B[under].Kind).Role != BuildingRole.Farm && !work) why = RefuseReason.WrongTarget;
                    else if (Ground.Shut[cell] != 0) p = Ground.Middle(Ground.NearestOpen(cell));      // beside the building it works on
                }
                if (why != RefuseReason.None)
                {
                    Refuse(c, why, c.Point);
                    GiveJob(s, m.SavedJob, m.SavedTarget);      // goes on with what it did before
                    p = m.Place;
                    if (!Ground.Open(p)) p = Ground.Middle(Ground.NearestOpen(Ground.CellOf(p)));       // someone built there meanwhile
                }
                m.SavedJob = Job.None; m.SavedTarget = 0;
                U[s].Pos = p;
                m.Post = m.Goal = m.GroupGoal = p;
            }
        }

        bool NearEnemyBuilding(V2 p, float radius)
        {
            for (int i = 0; i < BM.Length; i++) if (BM[i].Used && B[i].Team == Team.Enemy && Gap(p, i) < radius) return true;
            return false;
        }

        int WhatLiesAt(V2 p)
        {
            for (int i = 0; i < M.Length; i++) if (CanBeHit(i) && U[i].Team == Team.Enemy && (U[i].Pos - p).Length < 1.5f) return U[i].Id;
            int n = NodeNear(p, 2.5f);
            if (n >= 0) return Nd[n].Id;
            int b = Ground.Building[Ground.CellOf(p)] - 1;
            return b >= 0 ? B[b].Id : 0;
        }

        int NodeNear(V2 p, float radius)
        {
            int best = -1, cx = (int)(p.X / 2), cz = (int)(p.Z / 2);
            float bestD = radius;
            for (int z = Math.Max(0, cz - 2); z <= Math.Min(Ground.N - 1, cz + 2); z++)
                for (int x = Math.Max(0, cx - 2); x <= Math.Min(Ground.N - 1, cx + 2); x++)
                {
                    int n = nodeAt[z * Ground.N + x] - 1;
                    if (n < 0) continue;
                    float d = (Nd[n].Pos - p).Length;
                    if (d < bestD) { bestD = d; best = n; }
                }
            return best;
        }

        // ---------------------------------------------------------------- powers (6.6)

        void Cast(Command c)
        {
            PowerKind power = c.Type == CommandType.CastWind ? PowerKind.Wind : c.Type == CommandType.CastHeal ? PowerKind.Heal : PowerKind.Meteor;
            int k = (int)power;
            if (power == PowerKind.Heal && healLeft > 0)
            {
                if (c.Count <= 0) healLeft = 0; else healPos = c.Point;
                return;
            }
            if (power == PowerKind.Heal && c.Count <= 0) return;      // the hand was opened after the healing had ended
            if (!Player.PowerUnlocked[k]) { Refuse(c, RefuseReason.Locked, c.Point); return; }
            if (Player.CooldownLeft[k] > 0) { Refuse(c, RefuseReason.Cooldown, c.Point); return; }
            if (power == PowerKind.Wind && c.Direction.Length < 0.01f) { Refuse(c, RefuseReason.WrongTarget, c.Point); return; }
            if (power == PowerKind.Meteor && stoneCount >= MaxStones) { Refuse(c, RefuseReason.Cooldown, c.Point); return; }
            Player.CooldownLeft[k] = Player.CooldownFull[k];
            float effect = Rules.PowerEffect(Player.HeroLevel);
            if (power == PowerKind.Wind)
            {
                V2 dir = c.Direction * (1 / c.Direction.Length);
                float push = Rules.WindPush * effect * (Setup.Gift == GiftKind.StormSovereign ? Rules.StormPush : 1);
                int hit = Wind(c.Point, dir, push, Rules.WindDamage * effect);
                Emit(SimEventType.PowerCast, k, hit, c.Point, dir, push);
            }
            else if (power == PowerKind.Heal)
            {
                healLeft = Rules.HealSeconds; healPos = c.Point;
                Emit(SimEventType.PowerCast, k, 0, c.Point, default, Rules.HealSeconds);
            }
            else
            {
                stones[stoneCount++] = new Stone { Left = Rules.MeteorDelay, Pos = c.Point };
                Emit(SimEventType.PowerCast, k, 0, c.Point, default, Rules.MeteorDelay);
            }
        }

        // ---------------------------------------------------------------- developer keys

        internal void NextWaveNow()
        {
            StartWaveClock();
            int due = (int)Math.Round(WaveTime(NextWave) * Rules.StepsPerSecond), now = tick - WaveStart + ClockShift;
            if (due > now) ClockShift += due - now;
        }

        internal void Topple(bool hall)
        {
            int b = BuildingSlot(hall ? hallId : totemId);
            if (b >= 0) HurtBuilding(b, B[b].Hp + 1, 0); else if (hall) LoseAt(Heart); else if (totemId == 0) WinAt(Heart);
        }
    }
}
