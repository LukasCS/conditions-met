// The part of the automatic player that keeps a village: work, buildings, new people. It asks by role, so it plays every people.
using System;
using System.Collections.Generic;
using CM.Core;

namespace CM.Missions
{
    public sealed partial class MissionPlayer
    {
        readonly int[] at = new int[5];                  // workers at each kind of goods
        BuildingKind stamp; V2 stampWish; bool stamping;

        BuildingKind Kind(BuildingRole role) => Peoples.Building(race, role);
        int Have(BuildingRole role, bool finished = false) { int n = 0; foreach (BuildingState b in own) if (Rules.Of(b.Kind).Role == role && (!finished || b.BuildProgress >= 1)) n++; return n; }
        int Queued() { int n = 0; foreach (BuildingState b in own) n += b.QueueLength; return n; }
        /// The Liraen take only from a full-grown tree.
        bool Ripe(NodeState n) => n.Amount > 0 && (race != Race.Liraen || n.Kind != ResourceKind.Wood || n.Amount >= Rules.TreeWood);
        static NodeState Node(ISim s, int id) { foreach (NodeState n in s.Nodes) if (n.Id == id) return n; return null; }

        ResourceKind WorkOf(UnitState u)
        {
            if (u.TargetId == 0) return ResourceKind.None;
            NodeState n = Node(sim, u.TargetId);
            if (n != null) return n.Kind;
            foreach (BuildingState b in own) if (b.Id == u.TargetId && Rules.Of(b.Kind).Role == BuildingRole.Farm && b.BuildProgress >= 1) return ResourceKind.Food;
            return ResourceKind.None;
        }

        /// People = how many workers it wants. Yards = how many barracks.
        /// Save: food and wood that it keeps for something else instead of paying fighters with it.
        void KeepVillage(int people, int yards = 2, int saveFood = 0, int saveWood = 0)
        {
            if (hall == null || hall.Motion != BuildingMotion.Fixed) return;
            TeamState p = sim.Player;
            UnitKind worker = Peoples.Unit(race, UnitRole.Worker);
            bool danger = NearestEnemy(hall.Pos, 40) != null;
            Array.Clear(at, 0, at.Length);
            foreach (UnitState w in workers) at[(int)WorkOf(w)]++;
            int ready = Have(BuildingRole.Barracks, true);

            if (hall.QueueLength == 0 && workers.Count < people && Pays(worker, 0) && p.Population < p.PopulationCap) sim.Enqueue(new Command { Type = CommandType.Train, Unit = worker, Target = hall.Id });

            // Nobody works in the food cellars of the Dorrim: carts bring the food up, and the miners pay for the carts.
            bool carts = race == Race.Dorrim;
            int bushes = Bushes();
            float food = 0.58f, wood = 0.2f, gold = 0.22f;
            if (workers.Count < 7) { food = 0.65f; wood = 0.35f; gold = 0; }
            if (carts)
            {
                if (bushes < 40) food = 0;
                else if (workers.Count >= 7) food = 0.25f;
                if (workers.Count >= 7) { wood = 0.35f; gold = 0.35f; }
            }
            if (p.Wood > 260) wood = 0.04f;
            if (p.Gold > 150) gold = 0.04f;
            if (p.Food > 450 && food > 0) food = 0.25f;
            foreach (UnitState w in workers)
                if (Idle(w) && w.TargetId == 0 && !(danger && Distance(w.Pos, hall.Pos) < 14)) { SendToWork(w, Poorest(food, wood, gold)); break; }
            if (sim.Tick % (Every * 4) == 0 && workers.Count > 4)      // one changes his work when a kind has far too many
            {
                ResourceKind less = Poorest(food, wood, gold);
                foreach (UnitState w in workers)
                {
                    ResourceKind now = WorkOf(w);
                    if (now == ResourceKind.None || now == less || w.CarryAmount > 0) continue;
                    float share = (now == ResourceKind.Food ? food : now == ResourceKind.Wood ? wood : now == ResourceKind.Gold ? gold : 0) / (food + wood + gold);
                    if (at[(int)now] <= share * workers.Count + 1.4f) continue;
                    SendToWork(w, less);
                    break;
                }
            }

            Repair(danger);
            Expand(yards, bushes);
            if (carts) Carts();

            foreach (BuildingState b in own)
            {
                if (b.BuildProgress < 1 || b.QueueLength >= 2 || p.Population + Queued() >= p.PopulationCap || !Fighter(b, out UnitKind kind)) continue;
                if (!Pays(kind, saveFood + (workers.Count < 7 ? Rules.Of(worker).Food : 0), saveWood)) continue;
                sim.Enqueue(new Command { Type = CommandType.Train, Unit = kind, Target = b.Id });
                break;
            }
        }

        bool Pays(UnitKind k, int spareFood, int spareWood = 0)
        {
            TeamState p = sim.Player;
            int wood = sim.CostOf(k, ResourceKind.Wood);
            return p.Food >= sim.CostOf(k, ResourceKind.Food) + spareFood && p.Wood >= wood + (wood > 0 ? spareWood : 0) && p.Gold >= sim.CostOf(k, ResourceKind.Gold) && p.Stone >= sim.CostOf(k, ResourceKind.Stone);
        }

        bool Pays(BuildingKind k)
        {
            TeamState p = sim.Player;
            return p.Food >= sim.CostOf(k, ResourceKind.Food) && p.Wood >= sim.CostOf(k, ResourceKind.Wood) && p.Gold >= sim.CostOf(k, ResourceKind.Gold) && p.Stone >= sim.CostOf(k, ResourceKind.Stone);
        }

        /// The dearest fighter that this building can train now.
        bool Fighter(BuildingState b, out UnitKind kind)
        {
            kind = default;
            BuildingRole role = Rules.Of(b.Kind).Role;
            if (role != BuildingRole.Barracks && role != BuildingRole.Range) return false;
            bool any = false;
            foreach (UnitKind k in Peoples.TrainedAt(b.Kind))
            {
                ref readonly UnitRule r = ref Rules.Of(k);
                if (r.Age > sim.Player.Age || r.Attack <= 0) continue;
                if (!any || Pays(k, 0) && r.Hp > Rules.Of(kind).Hp || !Pays(kind, 0)) { kind = k; any = true; }
            }
            return any;
        }

        ResourceKind Poorest(float food, float wood, float gold)
        {
            float f = (at[1] + 0.5f) / Math.Max(0.01f, food), w = (at[2] + 0.5f) / Math.Max(0.01f, wood), g = (at[3] + 0.5f) / Math.Max(0.01f, gold);
            return g < f && g < w ? ResourceKind.Gold : w < f ? ResourceKind.Wood : ResourceKind.Food;
        }

        bool NearStore(V2 p) { foreach (BuildingState b in own) if (b.BuildProgress >= 1 && Rules.Of(b.Kind).DropPoint && Distance(b.Pos, p) < (b == hall ? 34 : 17)) return true; return false; }

        void SendToWork(UnitState w, ResourceKind kind)
        {
            int target = 0;
            float best = 80;
            foreach (NodeState n in sim.Nodes)
            {
                if (n.Kind != kind || !Ripe(n)) continue;
                float d = Distance(n.Pos, hall.Pos) + 0.3f * Distance(n.Pos, w.Pos);
                if (d >= best) continue;
                foreach (UnitState o in workers) if (o.TargetId == n.Id) d += 3;
                if (d < best && (kind != ResourceKind.Food || NearStore(n.Pos))) { best = d; target = n.Id; }
            }
            if (kind == ResourceKind.Food && target == 0 && race != Race.Dorrim)
                foreach (BuildingState b in own)
                {
                    if (Rules.Of(b.Kind).Role != BuildingRole.Farm || b.BuildProgress < 1) continue;
                    bool taken = false;
                    foreach (UnitState o in workers) if (o.TargetId == b.Id) taken = true;
                    if (!taken) { target = b.Id; break; }
                }
            if (target == 0 && kind != ResourceKind.Wood) { SendToWork(w, ResourceKind.Wood); return; }
            if (target != 0) Order(CommandType.WorkAt, new[] { w.Id }, default, target);
        }

        void Repair(bool danger)
        {
            foreach (BuildingState b in own)
            {
                bool site = b.BuildProgress < 1;
                if (!site && (danger || b.Hp >= b.MaxHp * (b == hall ? 0.8f : 0.5f)) || b.Motion != BuildingMotion.Fixed) continue;
                int here = 0;
                foreach (UnitState w in workers) if (w.TargetId == b.Id) here++;
                if (here >= (b == hall ? 3 : 1)) continue;
                UnitState helper = NearestWorker(b.Pos, b.Id);
                if (helper != null) { Order(CommandType.WorkAt, new[] { helper.Id }, default, b.Id); return; }
            }
        }

        UnitState NearestWorker(V2 p, int notAt)
        {
            UnitState best = null;
            foreach (UnitState w in workers)
                if (w.TargetId != notAt && w.Activity != Activity.Held && w.Activity != Activity.Build && (best == null || Distance(w.Pos, p) < Distance(best.Pos, p))) best = w;
            return best;
        }

        // ---------------------------------------------------------------- new buildings

        int Bushes() { int n = 0; foreach (NodeState b in sim.Nodes) if (b.Kind == ResourceKind.Food && b.Amount > 0 && NearStore(b.Pos)) n += b.Amount; return n; }
        int Carters() { int n = 0; foreach (UnitState u in sim.Units) if (u.Team == Team.Player && u.Hp > 0 && u.Kind == UnitKind.OreCart) n++; return n; }
        int CartsWanted => sim.Player.Food > 300 ? 0 : Math.Min(10, workers.Count - 4);

        void Carts()
        {
            if (Carters() >= Math.Min(CartsWanted, Have(BuildingRole.Farm, true) * Rules.CellarCarts) || !Pays(UnitKind.OreCart, 0) || sim.Player.Population + Queued() >= sim.Player.PopulationCap) return;
            foreach (BuildingState b in own)
                if (b.Kind == Rules.Of(UnitKind.OreCart).From && b.BuildProgress >= 1 && b.QueueLength == 0) { sim.Enqueue(new Command { Type = CommandType.Train, Unit = UnitKind.OreCart, Target = b.Id }); return; }
        }

        void Expand(int yards, int bushes)
        {
            TeamState p = sim.Player;
            if (race == Race.Dorrim && p.Preparing)          // the building is made ready in the hand, then it is stamped into the ground
            {
                if (p.PrepareProgress < 1) return;
                if (Room(p.Prepared, stamping ? stampWish : hall.Pos, out V2 spot)) sim.Enqueue(new Command { Type = CommandType.StampBuilding, Point = spot });
                else sim.Enqueue(new Command { Type = CommandType.PrepareBuilding, Count = 0 });        // no place for it: give it back
                stamping = false;
                return;
            }
            int soon = p.PopulationCap, farms = Have(BuildingRole.Farm);
            bool carts = race == Race.Dorrim;
            foreach (BuildingState b in own) if (b.BuildProgress < 1) soon += Rules.Of(b.Kind).PopGives;
            V2 heart = hall.Pos, front = sim.Mission.Rally - sim.Mission.Home;
            front = front * (1 / Math.Max(1, front.Length));
            var side = new V2(front.Z, -front.X);
            if (p.Population + Queued() + 4 >= soon && soon < Rules.PopLimit) Place(BuildingRole.House, heart - front * 14 - side * 8, 1);
            else if (Have(BuildingRole.Store) == 0 && workers.Count >= 5) Place(BuildingRole.Store, NearWood(), 1);
            else if (Have(BuildingRole.Barracks) == 0 && workers.Count >= 6) Place(BuildingRole.Barracks, heart + front * 18 + side * 8, 2);
            else if (carts && farms * Rules.CellarCarts < CartsWanted && Carters() >= farms * Rules.CellarCarts - 1) Place(BuildingRole.Farm, heart - front * 12 + side * 8, 1);
            else if (!carts && bushes < 250 && farms < Math.Min(12, workers.Count * 2 / 3) && farms < 2 + at[(int)ResourceKind.Food]) Place(BuildingRole.Farm, heart - front * 12 + side * 8, 1);
            else if (Have(BuildingRole.Barracks) < yards && workers.Count >= 12 && p.Food > 150) Place(BuildingRole.Barracks, heart + front * 18 - side * 10, 2);
            else if (p.Age >= 2 && Have(BuildingRole.Range) < 1 && workers.Count >= 9) Place(BuildingRole.Range, heart + front * 26, 2);
        }

        V2 NearWood()
        {
            V2 best = hall.Pos;
            float d = float.MaxValue;
            foreach (NodeState n in sim.Nodes) if (n.Kind == ResourceKind.Wood && n.Amount > 0 && Distance(n.Pos, hall.Pos) < d) { d = Distance(n.Pos, hall.Pos); best = n.Pos; }
            return best + (hall.Pos - best) * (6 / Math.Max(6, d));
        }

        void Place(BuildingRole role, V2 wish, int builders)
        {
            if (!Peoples.TryBuilding(race, role, out BuildingKind kind) || !Rules.Exists(kind) || !Pays(kind) || Rules.Of(kind).Age > sim.Player.Age) return;
            if (race == Race.Dorrim)
            {
                stamp = kind; stampWish = wish; stamping = true;
                sim.Enqueue(new Command { Type = CommandType.PrepareBuilding, Building = stamp });
                return;
            }
            if (!Room(kind, wish, out V2 spot)) return;
            var team = new List<int>();
            for (int i = 0; i < builders; i++)
            {
                UnitState best = null;
                foreach (UnitState w in workers) if (!team.Contains(w.Id) && w.Activity != Activity.Held && w.Activity != Activity.Build && (best == null || Distance(w.Pos, spot) < Distance(best.Pos, spot))) best = w;
                if (best != null) team.Add(best.Id);
            }
            sim.Enqueue(new Command { Type = CommandType.Build, Building = kind, Point = spot, Units = team.ToArray() });
        }

        /// The nearest free place, with a lane around it so that people can walk.
        bool Room(BuildingKind kind, V2 wish, out V2 spot)
        {
            for (int r = 0; r <= 16; r++)
                for (int z = -r; z <= r; z++)
                    for (int x = -r; x <= r; x++)
                    {
                        if (Math.Max(Math.Abs(x), Math.Abs(z)) != r) continue;
                        spot = Rules.Snap(kind, wish + new V2(x * 2, z * 2));
                        if (race == Race.Dorrim && !NearOwn(spot)) continue;
                        if (sim.Map.CanPlace(kind, spot, 0) && (Rules.Of(kind).Role == BuildingRole.Farm || Lane(kind, spot))) return true;
                    }
            spot = default;
            return false;
        }

        bool NearOwn(V2 p) { foreach (BuildingState b in own) if (b.BuildProgress >= 1 && Distance(b.Pos, p) < Rules.StampRadius - 6) return true; return false; }

        bool Lane(BuildingKind kind, V2 p)
        {
            float half = Rules.Of(kind).Size / 2 + 3;
            foreach (BuildingState b in sim.Buildings)
            {
                float other = Rules.Of(b.Kind).Size / 2;
                if (Rules.Of(b.Kind).Role != BuildingRole.Farm && Math.Abs(b.Pos.X - p.X) < half + other && Math.Abs(b.Pos.Z - p.Z) < half + other) return false;
            }
            foreach (NodeState n in sim.Nodes) if (n.Amount > 0 && Math.Abs(n.Pos.X - p.X) < half && Math.Abs(n.Pos.Z - p.Z) < half) return false;
            return true;
        }
    }
}