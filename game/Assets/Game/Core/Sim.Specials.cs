// The special actions of the peoples as commands (DESIGN 11.1), walls and gates. What they do by themselves stands in Sim.Traits.cs, the
// numbers in Rules.Peoples.cs, the contract in docs/CONTRACTS_2.md. OWNER: package 21.
//
// COMMANDS (more exactly than in the contract)
//   RaiseBanner      own people without work within Rules.BannerCall come to it and go along when it moves. Whoever has an order keeps it.
//   PlantTree        costs Rules.SeedWood. The node starts with Amount 10 and grows to 100 in Rules.SeedGrowSeconds.
//   WakeTree         Target = a full-grown tree (Amount 100, otherwise NotReady). Costs what Rules.CostOf(WalkingTree) says.
//   MoveBuilding     Point is taken as near as the building can stand, or Blocked. Count 2 = the whole village of the Gorrak goes along.
//                    A building of the Liraen does not work on its way; one of the Gorrak goes on training, shooting and taking goods.
//   DigTunnel        costs Rules.TunnelWoodPerMetre. Not nearer than Rules.TunnelFromEnemy to a building of the enemy.
//   UsePassage       Target = a passage, or (Dorrim) one of their own finished buildings: in at the nearest building, out at that one.
//                    The events PassageUsed then have the id of the building as B.
//   StampBuilding    within Rules.StampRadius of an own building and not near the enemy.
//   ThrowUnits       everybody except machines, giants and beasts. Only warriors hurt and get glad. The same one again after Rules.ThrowAgainSeconds.
//   BuildWall        a closed line of pieces, no hole at a bend. People who stand in the way step aside. A Gate may be built on a finished wall.
//   ToggleGate       holds a gate open for everybody, or gives it back to itself: then it opens for its own people when no enemy is near.
using System;

namespace CM.Core
{
    internal sealed partial class Sim
    {
        const int PassageMark = FirstNode + Rules.MaxNodes;      // slot number of every passage id: never a unit, building or node

        void Special(Command c)
        {
            switch (c.Type)
            {
                case CommandType.RaiseBanner: RaiseBanner(c); break;
                case CommandType.PlantTree: PlantTree(c); break;
                case CommandType.WakeTree: WakeTree(c); break;
                case CommandType.MoveBuilding: MoveBuilding(c); break;
                case CommandType.SettleBuilding: SettleBuilding(c); break;
                case CommandType.DigTunnel: DigTunnel(c); break;
                case CommandType.UsePassage: UsePassage(c); break;
                case CommandType.PrepareBuilding: PrepareBuilding(c); break;
                case CommandType.StampBuilding: StampBuilding(c); break;
                case CommandType.ThrowUnits: ThrowUnits(c); break;
                case CommandType.BuildWall: BuildWall(c); break;
                case CommandType.ToggleGate: ToggleGate(c); break;
                case CommandType.MissionAct: if (logic == null || !logic.Act(this, c)) Refuse(c, RefuseReason.WrongTarget, c.Point); break;
                default: Refuse(c, RefuseReason.WrongTarget, c.Point); break;
            }
        }

        /// True when the command belongs to the people of this match. Otherwise it is refused.
        bool Of(Race race, Command c) { if (Setup.Race == race) return true; Refuse(c, RefuseReason.NotThisPeople, c.Point); return false; }

        /// A building that takes up its cells. One on its way does not.
        bool Standing(int b) => BM[b].Used && B[b].Motion != BuildingMotion.Walking;

        /// Finished and at work. A house of the Liraen does nothing while it is on its way, one on the back of a beast does.
        bool Works(int b) => BM[b].Used && B[b].BuildProgress >= 1 && (B[b].Motion == BuildingMotion.Fixed || Rules.Of(B[b].Kind).Walk == BuildingWalk.Always);

        /// What the cells of a building become: closed for all, a gate, or open (farms, and gates that stand open).
        byte ShutOf(int b)
        {
            BuildingRole role = Rules.Of(B[b].Kind).Role;
            bool enemy = B[b].Team == Team.Enemy;
            if (role == BuildingRole.Farm) return 0;
            if (role == BuildingRole.Gate && B[b].BuildProgress >= 1) return B[b].GateOpen ? (byte)0 : enemy ? Ground.EnemyGate : Ground.OwnGate;
            return enemy ? (byte)3 : (byte)2;
        }

        void PutOnGround(int b, bool there, bool quiet = false) => Ground.Put(b, B[b].Kind, B[b].Pos, there, ShutOf(b), quiet);

        void StepSpecials()
        {
            if (Player.Preparing && Player.PrepareProgress < 1)
                Player.PrepareProgress = Math.Min(1, Player.PrepareProgress + Dt / Math.Max(1, Rules.Of(Player.Prepared).BuildSeconds));
            for (int i = 0; i < passages.Count; i++)
            {
                PassageState w = passages[i];
                if (w.Progress >= 1) continue;
                w.Progress = Math.Min(1, w.Progress + Dt * Rules.TunnelDigSpeed / Math.Max(1, (w.B - w.A).Length));
                if (w.Progress >= 1) Emit(SimEventType.PassageOpened, w.Id, 0, w.A, w.B);
            }
            for (int b = 0; b < BM.Length; b++) if (BM[b].Used && B[b].Motion != BuildingMotion.Fixed) StepMotion(b);
            if (tick % 5 == 0) StepGates();
            StepTraits();
            for (int i = 0; i < M.Length; i++)
            {
                if (!M[i].Used || U[i].Hp <= 0) continue;
                if (M[i].Passage != 0) StepPassage(i);
                else if (U[i].Height > 0) StepFlight(i);
            }
        }

        // ---------------------------------------------------------------- Hearthfolk: the banner

        /// Point = where the banner is, Count 1 = up, 0 = down. While it is up it may be sent again and again to move it.
        void RaiseBanner(Command c)
        {
            if (!Of(Race.Hearthfolk, c)) return;
            bool was = Player.BannerUp;
            Player.BannerUp = c.Count > 0; Player.Banner = Inside(c.Point);
            if (was != Player.BannerUp) Emit(SimEventType.BannerRaised, Player.BannerUp ? 1 : 0, 0, Player.Banner);
        }

        // ---------------------------------------------------------------- Liraen: seeds and trees

        void PlantTree(Command c)
        {
            if (!Of(Race.Liraen, c)) return;
            V2 p = Inside(c.Point);
            int cell = Ground.CellOf(p);
            RefuseReason why = Ground.Shut[cell] != 0 || Ground.Building[cell] != 0 || nodeAt[cell] != 0 ? RefuseReason.Blocked : Player.Wood < Rules.SeedWood ? RefuseReason.NotEnoughWood : RefuseReason.None;
            int slot = why == RefuseReason.None ? FreeNode() : -1;
            if (why == RefuseReason.None && slot < 0) why = RefuseReason.Blocked;
            if (why != RefuseReason.None) { Refuse(c, why, c.Point); return; }
            Player.Wood -= Rules.SeedWood;
            NodeState n = Nd[slot];
            n.Id = ++serial * SlotBits + FirstNode + slot; n.Kind = ResourceKind.Wood; n.Pos = p; n.Amount = Rules.TreeWood / Rules.SeedSteps;
            nodeAt[cell] = (short)(slot + 1);
            Emit(SimEventType.TreePlanted, n.Id, 0, p);
        }

        /// An empty place in the list of nodes: a new one, or that of a thing that is used up.
        int FreeNode()
        {
            if (nodeCount < Nd.Length) { nodes.Add(Nd[nodeCount]); return nodeCount++; }
            for (int i = 0; i < nodeCount; i++) if (Nd[i].Amount <= 0) return i;
            return -1;
        }

        /// Target = a tree. It is gone from the nodes and stands there as a WalkingTree.
        void WakeTree(Command c)
        {
            if (!Of(Race.Liraen, c)) return;
            int n = NodeSlot(c.Target);
            if (n < 0 || Nd[n].Kind != ResourceKind.Wood || Nd[n].Amount <= 0) { Refuse(c, RefuseReason.WrongTarget, c.Point); return; }
            UnitRule r = Rules.Of(UnitKind.WalkingTree);
            RefuseReason why = !Ripe(n) ? RefuseReason.NotReady : Player.Age < r.Age ? RefuseReason.NeedsAge : Player.Food < r.Food ? RefuseReason.NotEnoughFood : Player.Wood < r.Wood ? RefuseReason.NotEnoughWood
                : Player.Gold < r.Gold ? RefuseReason.NotEnoughGold : PopulationWithQueues() + r.Pop > Player.PopulationCap ? RefuseReason.PopulationFull : RefuseReason.None;
            int s = why == RefuseReason.None ? AddUnit(UnitKind.WalkingTree, Team.Player, Nd[n].Pos) : -1;
            if (why == RefuseReason.None && s < 0) why = RefuseReason.PopulationFull;
            if (why != RefuseReason.None) { Refuse(c, why, Nd[n].Pos); return; }
            Player.Food -= r.Food; Player.Wood -= r.Wood; Player.Gold -= r.Gold;
            Nd[n].Amount = 0; nodeAt[Ground.CellOf(Nd[n].Pos)] = 0;
            M[s].Landing = Rules.WakeSeconds;
            Emit(SimEventType.TreeWoke, U[s].Id, Nd[n].Id, U[s].Pos);
        }

        // ---------------------------------------------------------------- buildings that walk

        /// Target = building, Point = where to. Only kinds with Rules.Walk. It first rises, then walks, then settles by itself.
        void MoveBuilding(Command c)
        {
            int b = OwnBuilding(c.Target);
            if (b < 0) { Refuse(c, RefuseReason.WrongTarget, c.Point); return; }
            BuildingWalk walk = Rules.Of(B[b].Kind).Walk;
            if (walk == BuildingWalk.Never || B[b].BuildProgress < 1) { Refuse(c, walk == BuildingWalk.Never ? RefuseReason.NotThisPeople : RefuseReason.NotReady, B[b].Pos); return; }
            V2 from = B[b].Pos;
            if (!SendBuilding(b, c.Point)) { Refuse(c, RefuseReason.Blocked, c.Point); return; }
            if (c.Count < 2 || walk != BuildingWalk.Always) return;
            for (int k = 0; k < BM.Length; k++)
                if (k != b && BM[k].Used && B[k].Team == Team.Player && B[k].BuildProgress >= 1 && Rules.Of(B[k].Kind).Walk == BuildingWalk.Always && (B[k].Pos - from).Length <= Rules.VillageRadius)
                    SendBuilding(k, B[b].MoveGoal + (B[k].Pos - from));
        }

        bool SendBuilding(int b, V2 to)
        {
            V2 goal = Rules.Snap(B[b].Kind, Inside(to));
            if (!FindPlace(B[b].Kind, ref goal, b)) return false;
            B[b].MoveGoal = goal; BM[b].OnWay = false;
            if (B[b].Motion == BuildingMotion.Walking || B[b].Motion == BuildingMotion.Rising) return true;
            B[b].Motion = BuildingMotion.Rising; B[b].MoveProgress = 0;
            return true;
        }

        /// Target = a building on its way. It puts its roots down where it is, or as near as it can.
        void SettleBuilding(Command c)
        {
            int b = OwnBuilding(c.Target);
            if (b < 0 || B[b].Motion != BuildingMotion.Walking) { Refuse(c, RefuseReason.WrongTarget, c.Point); return; }
            B[b].MoveGoal = B[b].Pos; BM[b].OnWay = false;
        }

        void StepMotion(int b)
        {
            BuildingState s = B[b];
            BuildingRule r = Rules.Of(s.Kind);
            float part = r.RootSeconds <= 0 ? 1 : Dt / r.RootSeconds;
            if (s.Motion == BuildingMotion.Rising)
            {
                s.MoveProgress += part;
                if (s.MoveProgress < 1) return;
                PutOnGround(b, false);
                s.Motion = BuildingMotion.Walking; s.MoveProgress = 0;
                Emit(SimEventType.BuildingRose, s.Id, (int)s.Kind, s.Pos);
            }
            else if (s.Motion == BuildingMotion.Walking)
            {
                float step = r.WalkSpeed * Dt;
                V2 old = s.Pos;
                if ((s.MoveGoal - s.Pos).Length > step)
                {
                    int way = BuildingWay(b, out V2 next);
                    if (way == 0) return;                               // the way is not ready yet
                    V2 d = next - s.Pos;
                    if (way > 0 && d.Length > 0.001f)
                    {
                        s.Pos = d.Length <= step ? next : s.Pos + d * (step / d.Length);
                        s.FacingDeg = Degrees(d);
                        s.Rally = Inside(s.Rally + (s.Pos - old));
                        return;
                    }
                }
                V2 place = Rules.Snap(s.Kind, s.Pos);
                if (!FindPlace(s.Kind, ref place, b)) return;           // no room at the moment: waits
                s.Pos = place; s.Rally = Stand(place + new V2(r.Size / 2 + 2, r.Size / 2 + 2));
                BM[b].RallyNode = 0;
                PutOnGround(b, true);
                s.Motion = BuildingMotion.Settling; s.MoveProgress = 0;
            }
            else
            {
                s.MoveProgress += part;
                if (s.MoveProgress < 1) return;
                s.Motion = BuildingMotion.Fixed; s.MoveProgress = 0; s.MoveGoal = s.Pos;
                Emit(SimEventType.BuildingSettled, s.Id, (int)s.Kind, s.Pos);
            }
        }

        /// The next point on the way of a building around water, rock and other houses. 1 = go there, 0 = wait, -1 = there is no way.
        int BuildingWay(int b, out V2 next)
        {
            BuildingState s = B[b];
            ref BuildingMind m = ref BM[b];
            next = m.Way;      // goes on to the point that it has chosen, so that it never turns back and forth at a corner
            if (m.OnWay && (next - s.Pos).Length > 0.01f && Clear(s.Pos, next)) return 1;
            m.OnWay = false;
            next = s.MoveGoal;
            if (Clear(s.Pos, next)) return 1;
            int cell = Ground.CellOf(s.Pos);
            if (Ground.Shut[cell] != 0) { next = Ground.Middle(Ground.NearestOpen(cell)); return 1; }
            int f = Ground.Field(Ground.NearestOpen(Ground.CellOf(next)), s.Team == Team.Enemy ? Ground.Raider : Ground.Own, tick);
            if (f < 0) return 0;
            if (Ground.Distance(f, cell) == Ground.Far) return -1;
            int at = cell, best = -1;
            for (int k = 0; k < 8; k++)
            {
                at = Ground.Down(f, at);
                if (at < 0) break;
                if (Clear(s.Pos, Ground.Middle(at))) best = at; else { if (k == 0) best = (s.Pos - Ground.Middle(cell)).Length > 0.05f ? cell : at; break; }      // around a corner: first into the middle
            }
            if (best < 0) return -1;
            next = m.Way = Ground.Middle(best);
            m.OnWay = true;
            return 1;
        }

        /// Like Ground.LineOpen, but it misses no corner: nothing pushes a house aside when it touches one.
        bool Clear(V2 a, V2 b)
        {
            V2 d = b - a;
            int n = (int)(d.Length * 4) + 1;
            for (int i = 1; i <= n; i++) if (Ground.Shut[Ground.CellOf(a + d * (i / (float)n))] != 0) return false;
            return true;
        }

        /// The nearest place in 20 m where this building may stand. People do not count: they step aside. own = this building itself does not count either.
        bool FindPlace(BuildingKind kind, ref V2 p, int own)
        {
            for (int r = 0; r <= 10; r++)
                for (int z = -r; z <= r; z++)
                    for (int x = -r; x <= r; x++)
                    {
                        if (Math.Max(Math.Abs(x), Math.Abs(z)) != r) continue;
                        V2 q = Rules.Snap(kind, p + new V2(x * 2, z * 2));
                        if (Room(kind, q, own)) { p = q; return true; }
                    }
            return false;
        }

        // ---------------------------------------------------------------- Dorrim: tunnels and stamped buildings

        /// Path = the line that the finger drew (first and last point count), or Point and Direction as the two ends.
        void DigTunnel(Command c)
        {
            if (!Of(Race.Dorrim, c)) return;
            V2 a = Inside(c.Path.Length > 1 ? c.Path[0] : c.Point), b = Inside(c.Path.Length > 1 ? c.Path[c.Path.Length - 1] : c.Direction);
            float length = (b - a).Length;
            int wood = (int)Math.Ceiling(length * Rules.TunnelWoodPerMetre);
            RefuseReason why = length < Rules.TunnelMin || length > Rules.TunnelMax || !Ground.Land.Walkable(a) || !Ground.Land.Walkable(b) || passages.Count >= Rules.MaxPassages ? RefuseReason.Blocked
                : NearEnemyBuilding(b, Rules.TunnelFromEnemy) || NearEnemyBuilding(a, Rules.TunnelFromEnemy) ? RefuseReason.TooCloseToEnemy
                : Player.Wood < wood ? RefuseReason.NotEnoughWood : RefuseReason.None;
            if (why != RefuseReason.None) { Refuse(c, why, b); return; }
            Player.Wood -= wood;
            passages.Add(new PassageState { Id = ++serial * SlotBits + PassageMark, Team = Team.Player, A = Stand(a), B = Stand(b) });
        }

        PassageState PassageOf(int id) { for (int i = 0; i < passages.Count; i++) if (passages[i].Id == id) return passages[i]; return null; }

        /// Every finished house of the Dorrim is a way into the tunnels between them.
        bool IsDoor(int b)
        {
            if (b < 0 || Setup.Race != Race.Dorrim || B[b].Team != Team.Player || B[b].BuildProgress < 1) return false;
            BuildingRole role = Rules.Of(B[b].Kind).Role;
            return role != BuildingRole.Wall && role != BuildingRole.Gate;
        }

        int NearestDoor(V2 p)
        {
            int best = -1;
            float bestD = float.MaxValue;
            for (int b = 0; b < BM.Length; b++)
            {
                if (!BM[b].Used || !IsDoor(b)) continue;
                float d = Gap(p, b);
                if (d < bestD) { bestD = d; best = b; }
            }
            return best;
        }

        /// Units go to the nearer end, through it, and come out at the other. Target = passage or own building.
        void UsePassage(Command c)
        {
            PassageState w = PassageOf(c.Target);
            int to = w == null ? OwnBuilding(c.Target) : -1;
            if (w == null ? !IsDoor(to) : w.Team == Team.Enemy) { Refuse(c, RefuseReason.WrongTarget, c.Point); return; }
            if (w != null && w.Progress < 1) { Refuse(c, RefuseReason.NotReady, w.A); return; }
            bool any = false;
            foreach (int id in c.Units)
            {
                int s = OwnUnit(id);
                if (s < 0 || U[s].Activity == Activity.Held) continue;
                any = true;
                if (w != null)
                {
                    bool back = (U[s].Pos - w.B).Length < (U[s].Pos - w.A).Length;
                    Order(id, MissionOrder.Walk, back ? w.B : w.A);
                    M[s].Passage = w.Id; M[s].PassageBack = back;
                    continue;
                }
                int from = NearestDoor(U[s].Pos);
                Order(id, MissionOrder.Walk, AtWall(U[s].Pos, from));
                if (from == to) continue;                              // it is there already
                M[s].Passage = B[to].Id; M[s].PassageFrom = B[from].Id;
            }
            if (!any) Refuse(c, RefuseReason.WrongTarget, c.Point);
        }

        void StepPassage(int i)
        {
            ref UnitMind m = ref M[i];
            PassageState w = PassageOf(m.Passage);
            int to = w == null ? BuildingSlot(m.Passage) : -1, from = w == null ? BuildingSlot(m.PassageFrom) : -1;
            if (!U[i].Below)
            {
                if (w == null && (to < 0 || from < 0)) { m.Passage = 0; return; }
                float d = (U[i].Pos - m.GroupGoal).Length;
                if (d > 2.5f && !(m.Stuck > 0.5f && d < 5)) return;
                int passage = m.Passage, door = m.PassageFrom;
                bool back = m.PassageBack;
                GiveJob(i, Job.None);
                m.Passage = passage; m.PassageFrom = door; m.PassageBack = back;
                U[i].Below = true; U[i].Hidden = false;
                if (w != null) w.Inside++;
                m.PassageLeft = (w != null ? (w.B - w.A).Length : (B[to].Pos - B[from].Pos).Length) / Rules.TunnelWalkSpeed;
                Emit(SimEventType.PassageUsed, U[i].Id, m.Passage, U[i].Pos, default, 1);
                return;
            }
            m.PassageLeft -= Dt;
            if (m.PassageLeft > 0) return;
            U[i].Below = false;
            if (w != null) w.Inside--;
            // When the house at the other end has fallen, he comes back where he went in.
            U[i].Pos = w != null ? Stand(m.PassageBack ? w.A : w.B) : to >= 0 ? Door(to) : Stand(U[i].Pos);
            Emit(SimEventType.PassageUsed, U[i].Id, m.Passage, U[i].Pos, default, 0);
            m.Passage = m.PassageFrom = 0; m.PassageBack = false; m.Post = m.Goal = m.GroupGoal = U[i].Pos;
        }

        /// Building = what. It is paid now and made ready in the hand (TeamState.Prepared, PrepareProgress). Count = 0 gives it back.
        void PrepareBuilding(Command c)
        {
            if (!Of(Race.Dorrim, c)) return;
            if (c.Count <= 0)
            {
                if (!Player.Preparing) return;
                BuildingRule old = Rules.Of(Player.Prepared);
                Player.Food += old.Food; Player.Wood += old.Wood; Player.Gold += old.Gold; Player.Stone += old.Stone;
                Player.Preparing = false; Player.PrepareProgress = 0;
                return;
            }
            if (Player.Preparing || !Rules.Exists(c.Building) || !Rules.Of(c.Building).Buildable) { Refuse(c, RefuseReason.WrongTarget, c.Point); return; }
            BuildingRule r = Rules.Of(c.Building);
            RefuseReason why = !MayBuild(c.Building) ? RefuseReason.NotThisPeople : Player.Age < r.Age ? RefuseReason.NeedsAge : Pays(r);
            if (why != RefuseReason.None) { Refuse(c, why, c.Point); return; }
            Pay(r);
            Player.Preparing = true; Player.Prepared = c.Building; Player.PrepareProgress = 0;
        }

        RefuseReason Pays(in BuildingRule r) => Player.Food < r.Food ? RefuseReason.NotEnoughFood : Player.Wood < r.Wood ? RefuseReason.NotEnoughWood
            : Player.Gold < r.Gold ? RefuseReason.NotEnoughGold : Player.Stone < r.Stone ? RefuseReason.NotEnoughStone : RefuseReason.None;

        void Pay(in BuildingRule r) { Player.Food -= r.Food; Player.Wood -= r.Wood; Player.Gold -= r.Gold; Player.Stone -= r.Stone; }

        /// The fist comes down at Point: the prepared building stands there, finished.
        void StampBuilding(Command c)
        {
            if (!Of(Race.Dorrim, c)) return;
            if (!Player.Preparing || Player.PrepareProgress < 1) { Refuse(c, RefuseReason.NotReady, c.Point); return; }
            if (!CanPlace(Player.Prepared, c.Point, c.QuarterTurns) || buildings.Count >= Rules.MaxBuildings) { Refuse(c, RefuseReason.Blocked, c.Point); return; }
            if (NearEnemyBuilding(c.Point, Rules.NoDropNearEnemy)) { Refuse(c, RefuseReason.TooCloseToEnemy, c.Point); return; }
            bool any = false, near = false;
            for (int k = 0; k < BM.Length && !near; k++)
                if (BM[k].Used && B[k].Team == Team.Player && B[k].BuildProgress >= 1) { any = true; near = Gap(c.Point, k) <= Rules.StampRadius; }
            if (any && !near) { Refuse(c, RefuseReason.Blocked, c.Point); return; }
            V2 at = Rules.Snap(Player.Prepared, c.Point);
            MakeRoomForGate(Player.Prepared, at);
            BuildingState b = AddBuilding(Player.Prepared, Team.Player, at, c.QuarterTurns, 1);
            Player.Preparing = false; Player.PrepareProgress = 0;
            Emit(SimEventType.BuildingStamped, b.Id, (int)b.Kind, b.Pos);
        }

        // ---------------------------------------------------------------- Gorrak: throwing warriors

        /// Units = who flies (at most Rules.ThrowMost), Point = where they come down. They may be held in the hand or stand on the ground.
        void ThrowUnits(Command c)
        {
            if (!Of(Race.Gorrak, c)) return;
            V2 to = Inside(c.Point), from = default;
            byte shut = Ground.Shut[Ground.CellOf(to)];
            if (shut == 1 || shut == Ground.Rock) { Refuse(c, RefuseReason.Blocked, to); return; }
            int n = 0, first = 0;
            bool tired = false;
            foreach (int id in c.Units)
            {
                int s = OwnUnit(id);
                if (s < 0 || n >= Rules.ThrowMost || !CanFly(U[s].Kind)) continue;
                if (M[s].NoThrow > 0) { tired = true; continue; }
                V2 d = to - U[s].Pos;
                V2 goal = Stand((d.Length > Rules.ThrowMax ? U[s].Pos + d * (Rules.ThrowMax / d.Length) : to) + new V2((n % 3 - 1) * 1.4f, (n / 3) * 1.4f));
                from = U[s].Pos;
                GiveJob(s, Job.None);
                M[s].Place = from; M[s].Goal = goal; M[s].Load = Math.Max(0.4f, (goal - from).Length / Rules.ThrowSpeed);     // Load = seconds of the flight
                M[s].Landing = 0; M[s].Stun = 0; M[s].PushSteps = 0; M[s].NoThrow = Rules.ThrowAgainSeconds;
                U[s].Height = 0.01f; U[s].Activity = Activity.Thrown; U[s].TargetId = 0; U[s].FacingDeg = Degrees(d);
                if (n++ == 0) first = id;
            }
            if (n == 0) Refuse(c, tired ? RefuseReason.Cooldown : RefuseReason.WrongTarget, to); else Emit(SimEventType.UnitsThrown, n, first, from, to);
        }

        static bool CanFly(UnitKind kind)
        {
            UnitClass c = Rules.Of(kind).Class;
            return c != UnitClass.Siege && c != UnitClass.Giant && kind != UnitKind.HerdBeast;
        }

        void StepFlight(int i)
        {
            ref UnitMind m = ref M[i];
            m.Stuck += Dt / Math.Max(0.4f, m.Load);      // 0 to 1 on the way
            if (m.Stuck < 1)
            {
                U[i].Pos = m.Place + (m.Goal - m.Place) * m.Stuck;
                U[i].Height = Math.Max(0.01f, 4 * Rules.ThrowTop * m.Stuck * (1 - m.Stuck));
                return;
            }
            V2 p = Stand(m.Goal);
            U[i].Pos = p; U[i].Height = 0;
            GiveJob(i, Job.None);
            m.Landing = Rules.LandingSeconds;
            int hit = 0;
            if (!Worker(U[i].Kind))
            {
                m.Glad = Rules.GladSeconds;
                for (int j = 0; j < M.Length; j++)
                    if (CanBeHit(j) && U[j].Team == Team.Enemy && (U[j].Pos - p).Length <= Rules.ThrowRadius) { HurtUnit(j, Rules.ThrowDamage, U[i].Id); hit++; }
            }
            Emit(SimEventType.UnitLanded, U[i].Id, hit, p);
        }

        // ---------------------------------------------------------------- walls and gates, for every people

        /// Path = the line of the wall, Building = the wall of the people, Units = builders. Places as many pieces as fit and can be paid.
        void BuildWall(Command c)
        {
            if (!Rules.Exists(c.Building) || Rules.Of(c.Building).Role != BuildingRole.Wall || c.Path.Length < 2) { Refuse(c, RefuseReason.WrongTarget, c.Point); return; }
            BuildingRule r = Rules.Of(c.Building);
            RefuseReason why = !MayBuild(c.Building) ? RefuseReason.NotThisPeople : Player.Age < r.Age ? RefuseReason.NeedsAge : Pays(r);
            int first = 0;
            for (int k = 0; k + 1 < c.Path.Length && why == RefuseReason.None; k++)
            {
                V2 a = Inside(c.Path[k]), b = Inside(c.Path[k + 1]);
                int x = (int)(a.X / 2), z = (int)(a.Z / 2), ex = (int)(b.X / 2), ez = (int)(b.Z / 2);
                int dx = Math.Abs(ex - x), dz = Math.Abs(ez - z), sx = ex > x ? 1 : -1, sz = ez > z ? 1 : -1, lean = dx - dz;
                // from cell to cell, never diagonally: nobody slips through at a corner
                while (true)
                {
                    why = Piece(c.Building, r, new V2(x * 2 + 1, z * 2 + 1), ref first);
                    if (why != RefuseReason.None || x == ex && z == ez) break;
                    if (x != ex && (z == ez || lean >= 0)) { x += sx; lean -= 2 * dz; } else { z += sz; lean += 2 * dx; }
                }
            }
            if (first == 0) { Refuse(c, why == RefuseReason.None ? RefuseReason.Blocked : why, c.Path[0]); return; }
            foreach (int id in c.Units) { int s = OwnUnit(id); if (s >= 0 && Worker(U[s].Kind) && U[s].Activity != Activity.Held) GiveJob(s, Job.Build, first); }
        }

        /// One piece of wall. Where it can not stand there is something else in the way: that is no reason to stop.
        RefuseReason Piece(BuildingKind kind, in BuildingRule r, V2 p, ref int first)
        {
            if (buildings.Count >= Rules.MaxBuildings) return RefuseReason.Blocked;
            if (!Room(kind, p, -1)) return RefuseReason.None;
            RefuseReason why = Pays(r);
            if (why != RefuseReason.None) return why;
            Pay(r);
            BuildingState b = AddBuilding(kind, Team.Player, p, 0, 0);
            Emit(SimEventType.BuildingPlaced, b.Id, (int)b.Kind, b.Pos);
            if (first == 0) first = b.Id;
            return RefuseReason.None;
        }

        /// A gate takes the place of the pieces of wall under it.
        void MakeRoomForGate(BuildingKind kind, V2 p)
        {
            if (Rules.Of(kind).Role != BuildingRole.Gate) return;
            float half = Rules.Of(kind).Size / 2;
            for (int k = 0; k < BM.Length; k++)
                if (BM[k].Used && B[k].Team == Team.Player && Rules.Of(B[k].Kind).Role == BuildingRole.Wall && Math.Abs(B[k].Pos.X - p.X) < half && Math.Abs(B[k].Pos.Z - p.Z) < half) RemoveBuilding(k);
        }

        /// Target = gate.
        void ToggleGate(Command c)
        {
            int b = OwnBuilding(c.Target);
            if (b < 0 || Rules.Of(B[b].Kind).Role != BuildingRole.Gate || B[b].BuildProgress < 1) { Refuse(c, RefuseReason.WrongTarget, c.Point); return; }
            BM[b].HeldOpen = !BM[b].HeldOpen;
            MoveGate(b, BM[b].HeldOpen, false);
        }

        void MoveGate(int b, bool open, bool quiet)
        {
            bool news = B[b].GateOpen != open;
            B[b].GateOpen = open;
            PutOnGround(b, true, quiet);
            if (news) Emit(SimEventType.GateMoved, B[b].Id, open ? 1 : 0, B[b].Pos);
        }

        void StepGates()
        {
            for (int b = 0; b < BM.Length; b++)
            {
                if (!BM[b].Used || B[b].BuildProgress < 1 || Rules.Of(B[b].Kind).Role != BuildingRole.Gate) continue;
                bool friend = false, foe = false, inside = false;
                float half = Rules.Of(B[b].Kind).Size / 2 + 0.6f;
                for (int i = 0; i < M.Length; i++)
                {
                    if (!CanBeHit(i)) continue;
                    V2 d = U[i].Pos - B[b].Pos;
                    if (Math.Abs(d.X) < half && Math.Abs(d.Z) < half) inside = true;
                    if (U[i].Team == B[b].Team) { if (M[i].Wants && d.Length < Rules.GateOpens) friend = true; }
                    else if (U[i].Team != Team.Neutral && !U[i].Hidden && d.Length < Rules.GateFears) foe = true;
                }
                bool open = BM[b].HeldOpen || friend && !foe || B[b].GateOpen && inside;      // it does not close on somebody
                if (open != B[b].GateOpen) MoveGate(b, open, true);
            }
        }
    }
}
