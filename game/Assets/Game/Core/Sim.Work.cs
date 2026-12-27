// Economy: gathering, bringing home, building, training, ages.
using System;

namespace CM.Core
{
    internal sealed partial class Sim
    {
        const float DeliverGap = 1.7f, BuildGap = 1.9f;

        bool FarmTaken(int farm, int byOtherThan)
        {
            int w = UnitSlot(BM[farm].Worker);
            return w >= 0 && U[w].Id != byOtherThan && U[w].Hp > 0 && (M[w].Job == Job.Gather && M[w].Target == B[farm].Id || M[w].Job == Job.Flee && M[w].SavedTarget == B[farm].Id);
        }

        int FindFarm(V2 p, int unitId)
        {
            int best = -1;
            float bestD = Rules.FindWorkRadius;
            for (int i = 0; i < BM.Length; i++)
            {
                if (!BM[i].Used || B[i].Team != Team.Player || !IsFarm(B[i].Kind) || B[i].BuildProgress < 1) continue;
                float d = (B[i].Pos - p).Length;
                if (d >= bestD || FarmTaken(i, unitId)) continue;
                bestD = d; best = i;
            }
            return best;
        }

        /// Nearest thing of this kind. Every villager who is already there makes it count as 2 m farther away.
        int FindNode(int unit, V2 p, ResourceKind kind)
        {
            int best = -1;
            float bestScore = float.MaxValue;
            for (int n = 0; n < nodeCount; n++)
            {
                if (Nd[n].Kind != kind || !Ripe(n)) continue;
                float score = (Nd[n].Pos - p).Length;
                if (score > Rules.FindWorkRadius || score >= bestScore) continue;
                for (int i = 0; i < M.Length; i++) if (i != unit && M[i].Used && M[i].Job == Job.Gather && M[i].Target == Nd[n].Id) score += 2;
                if (score >= bestScore) continue;
                bestScore = score; best = n;
            }
            return best;
        }

        void DecideGather(int i, ref UnitMind m)
        {
            var u = U[i];
            if (m.Delivering) { GoAndDeliver(i, ref m); return; }
            int n = NodeSlot(m.Target), farm = n >= 0 ? -1 : BuildingSlot(m.Target);
            if (n >= 0 && Nd[n].Amount > 0)
            {
                float d = (Nd[n].Pos - u.Pos).Length, reach = NodeRadius(Nd[n].Kind) + 1.4f;
                m.Hungry = false;
                if (d <= reach || d <= reach + 1.5f && m.Stuck > 0.3f) { m.Working = Working.Gather; m.Place = Nd[n].Pos; }
                else WantPlace(ref m, Nd[n].Pos, Nd[n].Pos);
                return;
            }
            if (farm >= 0 && B[farm].Team == Team.Player && B[farm].BuildProgress >= 1 && !FarmTaken(farm, u.Id))
            {
                BM[farm].Worker = u.Id;
                m.Hungry = false;
                if ((B[farm].Pos - u.Pos).Length <= 2.2f) m.Working = Working.Gather;
                else WantPlace(ref m, B[farm].Pos, B[farm].Pos);
                return;
            }

            // The tree has fallen: look for the same kind near it.
            ResourceKind kind = n >= 0 ? Nd[n].Kind : ResourceKind.Food;
            if (m.Hungry && (tick + i) % 20 != 0) return;
            V2 from = n >= 0 ? Nd[n].Pos : u.Pos;
            int next = FindNode(i, from, kind);
            if (next < 0 && (u.Pos - from).Length > 5) next = FindNode(i, u.Pos, kind);
            int nextFarm = next < 0 && kind == ResourceKind.Food ? FindFarm(u.Pos, u.Id) : -1;
            if (next >= 0 || nextFarm >= 0)
            {
                m.Target = next >= 0 ? Nd[next].Id : B[nextFarm].Id;
                if (nextFarm >= 0) BM[nextFarm].Worker = u.Id;
                m.Load = 0; m.Stuck = 0; m.NextLeft = 0; m.Hungry = false;
                return;
            }
            if (u.CarryAmount > 0) { m.Delivering = true; return; }
            m.Hungry = true;      // sits down and waves; looks again every second
        }

        void GoAndDeliver(int i, ref UnitMind m)
        {
            int best = -1;
            float bestD = float.MaxValue;
            for (int b = 0; b < BM.Length; b++)
            {
                if (B[b].Team != Team.Player || !Works(b) || !Rules.Of(B[b].Kind).DropPoint) continue;
                float d = Gap(U[i].Pos, b);
                if (d < bestD) { bestD = d; best = b; }
            }
            if (best < 0) return;
            if (bestD <= DeliverGap || bestD <= DeliverGap + 1.5f && m.Stuck > 0.5f) m.Working = Working.Deliver;
            else WantBuilding(i, ref m, best);
        }

        void DecideBuild(int i, ref UnitMind m)
        {
            int b = BuildingSlot(m.Target);
            if (b >= 0 && (B[b].BuildProgress < 1 || B[b].Hp < B[b].MaxHp))
            {
                float gap = Gap(U[i].Pos, b);
                if (gap <= BuildGap || gap <= BuildGap + 1.5f && m.Stuck > 0.4f) { m.Working = Working.Build; m.Place = B[b].Pos; }
                else WantBuilding(i, ref m, b);
                return;
            }

            // Finished. A farm keeps its builder; then another site near by; then the work from before.
            Job before = m.SavedJob; int work = m.SavedTarget;
            if (b >= 0 && IsFarm(B[b].Kind) && before != Job.Gather && !FarmTaken(b, U[i].Id)) { GiveJob(i, Job.Gather, B[b].Id); BM[b].Worker = U[i].Id; return; }
            int site = NextSite(i);
            if (site >= 0)
            {
                GiveJob(i, Job.Build, B[site].Id);
                M[i].SavedJob = before; M[i].SavedTarget = work;
                return;
            }
            if (b >= 0 && IsFarm(B[b].Kind) && !FarmTaken(b, U[i].Id)) { GiveJob(i, Job.Gather, B[b].Id); BM[b].Worker = U[i].Id; return; }
            int node = b >= 0 && Rules.Of(B[b].Kind).Role == BuildingRole.Store && before != Job.Gather ? NearestNode(i) : -1;
            if (node >= 0) GiveJob(i, Job.Gather, Nd[node].Id);
            else GiveJob(i, before == Job.Gather ? Job.Gather : Job.None, before == Job.Gather ? work : 0);
        }

        /// The first building site near by. Of the pieces of a wall the nearest one, so that nobody runs up and down along it.
        int NextSite(int i)
        {
            int wall = -1;
            float wallD = Rules.FindWorkRadius;
            for (int k = 0; k < BM.Length; k++)
            {
                if (!BM[k].Used || B[k].Team != Team.Player || B[k].BuildProgress >= 1) continue;
                float d = Gap(U[i].Pos, k);
                if (Rules.Of(B[k].Kind).Role != BuildingRole.Wall) { if (d < Rules.FindWorkRadius) return k; }
                else if (d < wallD) { wallD = d; wall = k; }
            }
            return wall;
        }

        int NearestNode(int i)
        {
            int best = -1;
            float bestD = Rules.FindWorkRadius;
            for (int n = 0; n < nodeCount; n++)
            {
                float d = (Nd[n].Pos - U[i].Pos).Length;
                if (Ripe(n) && d < bestD) { bestD = d; best = n; }
            }
            return best;
        }

        void StepWork()
        {
            for (int i = 0; i < M.Length; i++)
            {
                if (!M[i].Used || M[i].Working == Working.No || M[i].Working == Working.Fight || U[i].Hp <= 0) continue;
                ref UnitMind m = ref M[i];
                if (m.Working == Working.Gather) Gather(i, ref m);
                else if (m.Working == Working.Deliver) Deliver(i, ref m);
                else U[i].FacingDeg = Degrees(m.Place - U[i].Pos);
            }
            for (int b = 0; b < BM.Length; b++)
            {
                if (!BM[b].Used || BM[b].Builders == 0) continue;
                var s = B[b];
                float seconds = Rules.Of(s.Kind).BuildSeconds;
                if (seconds <= 0) seconds = Rules.HallRepairSeconds;
                float part = Dt / seconds * (1 + 0.5f * (BM[b].Builders - 1));
                if (s.BuildProgress >= 1) { s.Hp = Math.Min(s.MaxHp, s.Hp + s.MaxHp * part); continue; }
                s.BuildProgress += part;
                s.Hp = Math.Min(s.MaxHp, s.Hp + s.MaxHp * 0.9f * part);
                if (s.BuildProgress < 0.99999f) continue;
                s.BuildProgress = 1;
                if (s.Hp > s.MaxHp * 0.999f) s.Hp = s.MaxHp;
                if (Rules.Of(s.Kind).Role == BuildingRole.Gate) PutOnGround(b, true);      // from now on it opens
                Emit(SimEventType.BuildingDone, s.Id, (int)s.Kind, s.Pos);
            }
        }

        void Gather(int i, ref UnitMind m)
        {
            var u = U[i];
            int n = NodeSlot(m.Target);
            ResourceKind kind = n >= 0 ? Nd[n].Kind : ResourceKind.Food;
            if (n >= 0) { if (Nd[n].Amount <= 0) return; u.FacingDeg = Degrees(Nd[n].Pos - u.Pos); }
            if (u.CarryKind != kind) { u.CarryKind = kind; u.CarryAmount = 0; }      // throws the other goods away
            float rate = n < 0 ? Rules.GatherFarm : kind == ResourceKind.Wood ? Rules.GatherWood : kind == ResourceKind.Gold ? Rules.GatherGold : kind == ResourceKind.Stone ? Rules.GatherStone : Rules.GatherBerries;
            if (Setup.Race != Race.Hearthfolk)
            {
                rate *= Rules.GatherFactor(Setup.Race, kind);
                if (n < 0 && Setup.Race == Race.Liraen) rate *= 1 + Rules.GroveTree * TreesNear(u.Pos, Rules.GroveRadius, Rules.GroveTrees);
                if (wonder && Setup.Race == Race.Dorrim) rate *= Rules.CrownGather;
            }
            if (Setup.Gift == GiftKind.HandsOfPlenty) rate *= Rules.PlentyGather;
            bool stays = Setup.Race == Race.Liraen && kind == ResourceKind.Wood;      // they take from a living tree
            if (u.CarryAmount < Rules.Carry) m.Load += rate * Dt;
            while (m.Load >= 1 && u.CarryAmount < Rules.Carry && (n < 0 || Nd[n].Amount > 0))
            {
                m.Load -= 1;
                u.CarryAmount++;
                if (n >= 0 && !stays && --Nd[n].Amount == 0) nodeAt[Ground.CellOf(Nd[n].Pos)] = 0;
            }
            if (u.CarryAmount >= Rules.Carry) { m.Delivering = true; m.Load = 0; m.Stuck = 0; m.NextLeft = 0; }
        }

        void Deliver(int i, ref UnitMind m)
        {
            var u = U[i];
            if (u.CarryAmount > 0)
            {
                if (u.CarryKind == ResourceKind.Food) Player.Food += u.CarryAmount;
                else if (u.CarryKind == ResourceKind.Wood) Player.Wood += u.CarryAmount;
                else if (u.CarryKind == ResourceKind.Stone) Player.Stone += u.CarryAmount;
                else Player.Gold += u.CarryAmount;
                Emit(SimEventType.ResourceDelivered, u.Id, (int)u.CarryKind, u.Pos, default, u.CarryAmount);
            }
            ResourceKind kind = u.CarryKind;
            u.CarryAmount = 0; u.CarryKind = ResourceKind.None;
            m.Delivering = false; m.Stuck = 0; m.NextLeft = 0;
            if (m.Job != Job.Deliver) return;
            // Dropped on the Hall with full hands: looks for more of the same.
            int n = FindNode(i, u.Pos, kind);
            GiveJob(i, n >= 0 ? Job.Gather : Job.None, n >= 0 ? Nd[n].Id : 0);
        }

        // ---------------------------------------------------------------- training and ages

        void StepTraining()
        {
            for (int b = 0; b < BM.Length; b++)
            {
                if (!BM[b].Used || BM[b].Queue == 0 || !Works(b)) continue;
                BM[b].TrainLeft -= Dt;
                if (BM[b].TrainLeft <= 0.0001f)
                {
                    int first = b * Rules.MaxQueue;
                    UnitKind kind = queues[first];
                    int s = AddUnit(kind, Team.Player, Door(b));
                    if (s < 0) { BM[b].TrainLeft = 1; continue; }
                    for (int k = 1; k < BM[b].Queue; k++) queues[first + k - 1] = queues[first + k];
                    if (--BM[b].Queue > 0) BM[b].TrainLeft = Rules.Of(queues[first]).TrainSeconds;
                    int node = NodeSlot(BM[b].RallyNode);
                    if (Worker(kind) && node >= 0) GiveJob(s, Job.Gather, BM[b].RallyNode);
                    else
                    {
                        GiveJob(s, Worker(kind) ? Job.Move : Job.AttackMove);
                        paths[s * Rules.MaxPath] = B[b].Rally;
                        M[s].PathCount = 1;
                        double a = serial * 2.399;      // not all on one spot
                        M[s].Offset = new V2((float)Math.Cos(a), (float)Math.Sin(a)) * (1 + serial % 3);
                        SetPathGoal(s);
                    }
                }
                ShowQueue(b);
            }
            if (Setup.Gift == GiftKind.AvatarOfWar && avatarLeft > 0)
            {
                avatarLeft -= Dt;
                int hall = BuildingSlot(hallId);
                if (avatarLeft <= 0 && hall >= 0) AddUnit(UnitKind.Avatar, Team.Player, Door(hall));
            }
        }

        /// The open place at the wall that is nearest to the rally point.
        V2 Door(int b)
        {
            V2 p = AtWall(B[b].Rally, b);
            return Ground.Open(p) ? p : Ground.Middle(Ground.NearestOpen(Ground.CellOf(p)));
        }

        void StepAges()
        {
            if (Player.AgeProgress <= 0) return;
            Player.AgeProgress += Dt / Rules.AgeCost(Player.Age + 1).Seconds;
            if (Player.AgeProgress < 1) return;
            Player.AgeProgress = 0;
            Player.Age++;
            Emit(SimEventType.AgeReached, Player.Age, hallId, Heart);
            if (Player.Age == 2) SetAnchor(2);
        }

        void SetAnchor(int number) => Emit(SimEventType.AnchorSet, number, Setup.Life, Heart);
    }
}
