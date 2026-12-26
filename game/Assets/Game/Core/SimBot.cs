// A simple player made of rules: gathers, builds, defends, attacks the totem. It uses commands only, like a hand.
// It is there for the balance tests and for script runs. It is not an enemy of the player.
using System;
using System.Collections.Generic;

namespace CM.Core
{
    /// Plays the player's side with commands only. Call Think once before each Step.
    public sealed class SimBot
    {
        /// Settings for tests: how many villagers it wants, with how many soldiers it attacks and pays for the Banner Age,
        /// steps between two thoughts (a person is much slower than 10), and whether the hero helps.
        public int Villagers = 20, AttackWith = 27, AgeWith = 99, Every = 10;
        public bool UsePowers = true;

        static readonly V2 Camp = new V2(76, 84), BeforeTotem = new V2(191, 191);

        readonly List<UnitState> workers = new List<UnitState>(), soldiers = new List<UnitState>(), enemies = new List<UnitState>();
        readonly Dictionary<int, UnitState> unitById = new Dictionary<int, UnitState>();
        readonly Dictionary<int, NodeState> nodeById = new Dictionary<int, NodeState>();
        readonly Dictionary<int, BuildingState> buildingById = new Dictionary<int, BuildingState>();
        readonly int[] at = new int[4];
        BuildingState hall, totem;
        bool attacking, tutorial;
        ISim sim;

        public void Think(ISim s)
        {
            if (s.Tick % Every != 0 || s.Result != MatchResult.Running) return;
            sim = s;
            Look();
            if (hall == null) return;
            if (!tutorial && s.Time >= 90) { tutorial = true; s.Enqueue(new Command { Type = CommandType.TutorialDone }); }
            Economy();
            if (s.Tick % (Every * 2) == 0) Army();
            if (UsePowers) Powers();
        }

        void Look()
        {
            workers.Clear(); soldiers.Clear(); enemies.Clear(); unitById.Clear(); nodeById.Clear(); buildingById.Clear();
            hall = totem = null;
            foreach (var u in sim.Units)
            {
                if (u.Hp <= 0) continue;
                unitById[u.Id] = u;
                if (u.Team == Team.Enemy) enemies.Add(u); else if (u.Kind == UnitKind.Villager) workers.Add(u); else soldiers.Add(u);
            }
            foreach (var b in sim.Buildings)
            {
                buildingById[b.Id] = b;
                if (b.Kind == BuildingKind.Hall) hall = b;
                if (b.Kind == BuildingKind.WarTotem) totem = b;
            }
            foreach (var n in sim.Nodes) nodeById[n.Id] = n;
        }

        static float Distance(V2 a, V2 b) => (a - b).Length;
        int Count(BuildingKind kind, bool finished = false) { int n = 0; foreach (var b in sim.Buildings) if (b.Team == Team.Player && b.Kind == kind && (!finished || b.BuildProgress >= 1)) n++; return n; }
        int Queued() { int n = 0; foreach (var b in sim.Buildings) if (b.Team == Team.Player) n += b.QueueLength; return n; }

        // ---------------------------------------------------------------- economy

        ResourceKind WorkOf(UnitState u)
        {
            if (nodeById.TryGetValue(u.TargetId, out var n)) return n.Kind;
            return buildingById.TryGetValue(u.TargetId, out var b) && b.Kind == BuildingKind.Farm && b.BuildProgress >= 1 ? ResourceKind.Food : ResourceKind.None;
        }

        void Economy()
        {
            TeamState p = sim.Player;
            Array.Clear(at, 0, 4);
            foreach (var w in workers) at[(int)WorkOf(w)]++;
            int barracks = Count(BuildingKind.Barracks), ready = Count(BuildingKind.Barracks, true);

            if (hall.QueueLength == 0 && workers.Count < Villagers && p.Food >= 50 && p.Population < p.PopulationCap)
                sim.Enqueue(new Command { Type = CommandType.Train, Unit = UnitKind.Villager, Target = hall.Id });

            // What the next purchases need: food for people, wood first for the village, gold for swords.
            bool saving = p.Age == 1 && p.AgeProgress == 0 && soldiers.Count >= AgeWith && ready >= 1 && Count(BuildingKind.Storehouse, true) >= 1;
            float food = p.Age == 1 ? 0.6f : 0.42f, wood = p.Age == 1 ? 0.18f : 0.26f, gold = p.Age == 1 ? 0.22f : 0.32f;
            if (workers.Count < 8) { food = 0.7f; wood = 0.3f; gold = 0; }
            else if (ready == 0) { food = 0.6f; wood = 0.4f; gold = 0; }
            if (p.Wood > 250) wood = 0.04f;
            if (p.Gold > 120) gold = 0.04f;
            if (p.Food > 500) food = 0.3f;

            bool danger = false;
            foreach (var e in enemies) if (Distance(e.Pos, hall.Pos) < 40) danger = true;
            foreach (var w in workers)
            {
                if (w.Activity != Activity.Idle || w.TargetId != 0 || danger && Distance(w.Pos, hall.Pos) < 14) continue;
                Send(w, Poorest(food, wood, gold));
                return;
            }
            // one villager changes his work when a kind has far too many
            if (sim.Tick % (Every * 4) == 0 && workers.Count > 5)
            {
                ResourceKind less = Poorest(food, wood, gold);
                foreach (var w in workers)
                {
                    ResourceKind now = WorkOf(w);
                    if (now == ResourceKind.None || now == less || w.CarryAmount > 0) continue;
                    float share = (now == ResourceKind.Food ? food : now == ResourceKind.Wood ? wood : gold) / (food + wood + gold);
                    if (at[(int)now] <= share * workers.Count + 1.5f) continue;
                    Send(w, less);
                    break;
                }
            }

            // building sites without a builder, and the Hall after a fight
            foreach (var b in sim.Buildings)
            {
                if (b.Team != Team.Player || b.BuildProgress >= 1 && (danger || b.Hp >= b.MaxHp * (b.Kind == BuildingKind.Hall ? 0.8f : 0.5f))) continue;
                int here = 0;
                foreach (var w in workers) if (w.TargetId == b.Id) here++;
                if (here >= (b.Kind == BuildingKind.Hall ? 3 : 1)) continue;
                var helper = Nearest(workers, b.Pos, b.Id);
                if (helper != null) { sim.Enqueue(new Command { Type = CommandType.WorkAt, Units = new[] { helper.Id }, Target = b.Id }); return; }
            }

            int cap = p.PopulationCap, soon = cap;
            foreach (var b in sim.Buildings) if (b.Kind == BuildingKind.House && b.BuildProgress < 1) soon += 5;
            int farms = Count(BuildingKind.Farm), berries = 0;
            foreach (var n in sim.Nodes) if (n.Kind == ResourceKind.Food && NearDrop(n.Pos)) berries += n.Amount;
            if (p.Population + Queued() + 4 >= soon && soon < Rules.PopLimit) Place(BuildingKind.House, new V2(46, 58), 1);
            else if (Count(BuildingKind.Storehouse) == 0 && workers.Count >= 5) Place(BuildingKind.Storehouse, new V2(47, 81), 1);
            else if (barracks == 0 && workers.Count >= 7) Place(BuildingKind.Barracks, new V2(79, 65), 2);
            else if (berries < 250 && farms < Math.Min(13, workers.Count * 2 / 3) && farms < 2 + at[(int)ResourceKind.Food]) Place(BuildingKind.Farm, new V2(60, 50), 1);
            else if (berries < 350 && Count(BuildingKind.Storehouse) == 1 && workers.Count >= 10) Place(BuildingKind.Storehouse, new V2(69, 101), 1);
            else if (barracks < 2 && workers.Count >= 13 && p.Food > 150) Place(BuildingKind.Barracks, new V2(79, 53), 2);
            else if (p.Age == 2 && Count(BuildingKind.ArcheryRange) < 2) Place(BuildingKind.ArcheryRange, new V2(93, 65), 2);

            if (saving && p.Food >= Rules.BannerAgeFood) { sim.Enqueue(new Command { Type = CommandType.AdvanceAge }); return; }
            if (saving && !danger) return;
            foreach (var b in sim.Buildings)
            {
                if (b.BuildProgress < 1 || b.QueueLength >= 2 || p.Population + Queued() >= cap) continue;
                UnitKind kind;
                if (b.Kind == BuildingKind.ArcheryRange) kind = UnitKind.Archer;
                else if (b.Kind == BuildingKind.Barracks) kind = p.Age == 2 && p.Gold < 65 ? UnitKind.Spearman : UnitKind.Swordsman;
                else continue;
                int spare = b.Kind == BuildingKind.Barracks && workers.Count < 8 ? 50 : 0;
                if (p.Food < sim.CostOf(kind, ResourceKind.Food) + spare || p.Wood < sim.CostOf(kind, ResourceKind.Wood) || p.Gold < sim.CostOf(kind, ResourceKind.Gold)) continue;
                sim.Enqueue(new Command { Type = CommandType.SetRally, Target = b.Id, Point = Camp });
                sim.Enqueue(new Command { Type = CommandType.Train, Unit = kind, Target = b.Id });
                break;
            }
        }

        ResourceKind Poorest(float food, float wood, float gold)
        {
            float f = (at[1] + 0.5f) / Math.Max(0.01f, food), w = (at[2] + 0.5f) / Math.Max(0.01f, wood), g = (at[3] + 0.5f) / Math.Max(0.01f, gold);
            return g < f && g < w ? ResourceKind.Gold : w < f ? ResourceKind.Wood : ResourceKind.Food;
        }

        bool NearDrop(V2 p)
        {
            foreach (var b in sim.Buildings) if (b.BuildProgress >= 1 && (b.Kind == BuildingKind.Hall || b.Kind == BuildingKind.Storehouse) && Distance(b.Pos, p) < (b.Kind == BuildingKind.Hall ? 32 : 15)) return true;
            return false;
        }

        void Send(UnitState w, ResourceKind kind)
        {
            int target = 0;
            float best = 75;
            foreach (var n in sim.Nodes)
            {
                if (n.Kind != kind || n.Amount <= 0) continue;
                float d = Distance(n.Pos, hall.Pos) + 0.3f * Distance(n.Pos, w.Pos);
                foreach (var o in workers) if (o.TargetId == n.Id) d += 3;
                if (d < best && (kind != ResourceKind.Food || NearDrop(n.Pos))) { best = d; target = n.Id; }
            }
            if (kind == ResourceKind.Food && target == 0)
                foreach (var b in sim.Buildings)
                {
                    if (b.Kind != BuildingKind.Farm || b.BuildProgress < 1) continue;
                    bool taken = false;
                    foreach (var o in workers) if (o.TargetId == b.Id) taken = true;
                    if (!taken) { target = b.Id; break; }
                }
            if (target == 0 && kind != ResourceKind.Wood) { Send(w, ResourceKind.Wood); return; }
            if (target != 0) sim.Enqueue(new Command { Type = CommandType.WorkAt, Units = new[] { w.Id }, Target = target });
        }

        UnitState Nearest(List<UnitState> from, V2 p, int notWorkingAt)
        {
            UnitState best = null;
            foreach (var u in from)
                if (u.TargetId != notWorkingAt && u.Activity != Activity.Held && u.Activity != Activity.Build && (best == null || Distance(u.Pos, p) < Distance(best.Pos, p))) best = u;
            return best;
        }

        void Place(BuildingKind kind, V2 wish, int builders)
        {
            if (sim.Player.Wood < sim.CostOf(kind, ResourceKind.Wood) || sim.Player.Gold < sim.CostOf(kind, ResourceKind.Gold)) return;
            // rings around the wished place, with a lane left free around it
            for (int r = 0; r <= 14; r++)
                for (int z = -r; z <= r; z++)
                    for (int x = -r; x <= r; x++)
                    {
                        if (Math.Max(Math.Abs(x), Math.Abs(z)) != r) continue;
                        V2 p = Rules.Snap(kind, wish + new V2(x * 2, z * 2));
                        if (!sim.Map.CanPlace(kind, p, 0) || kind != BuildingKind.Farm && !HasLane(kind, p)) continue;
                        var team = new List<int>();
                        var free = new List<UnitState>(workers);
                        while (team.Count < builders && free.Count > 0)
                        {
                            var w = Nearest(free, p, -1);
                            if (w == null) break;
                            team.Add(w.Id); free.Remove(w);
                        }
                        sim.Enqueue(new Command { Type = CommandType.Build, Building = kind, Point = p, Units = team.ToArray() });
                        return;
                    }
        }

        bool HasLane(BuildingKind kind, V2 p)
        {
            float half = Rules.Of(kind).Size / 2 + 3;
            foreach (var b in sim.Buildings)
            {
                if (b.Kind == BuildingKind.Farm) continue;
                float other = Rules.Of(b.Kind).Size / 2;
                if (Math.Abs(b.Pos.X - p.X) < half + other && Math.Abs(b.Pos.Z - p.Z) < half + other) return false;
            }
            foreach (var n in sim.Nodes) if (n.Amount > 0 && Math.Abs(n.Pos.X - p.X) < half && Math.Abs(n.Pos.Z - p.Z) < half) return false;
            return true;
        }

        // ---------------------------------------------------------------- army

        void Army()
        {
            UnitState threat = null;
            foreach (var e in enemies)
                if (Distance(e.Pos, hall.Pos) < 80 && (threat == null || Distance(e.Pos, hall.Pos) < Distance(threat.Pos, hall.Pos))) threat = e;

            // It leaves after it has beaten something at home, not into the arms of a new wave.
            if (!attacking && threat == null && (soldiers.Count >= AttackWith || sim.Player.Population >= Rules.PopLimit - 1)) attacking = true;
            if (attacking && soldiers.Count < 7) attacking = false;

            var go = new List<int>();
            if (threat != null)
            {
                foreach (var s in soldiers) if ((!attacking || Distance(s.Pos, hall.Pos) < 60) && Free(s) && Distance(s.Pos, threat.Pos) > 6) go.Add(s.Id);
                if (go.Count > 0) sim.Enqueue(new Command { Type = CommandType.AttackMove, Units = go.ToArray(), Point = threat.Pos });
                if (!attacking) return;
                go.Clear();
            }
            if (!attacking)
            {
                foreach (var s in soldiers) if (s.Activity == Activity.Idle && Distance(s.Pos, Camp) > 16) go.Add(s.Id);
                if (go.Count > 0) sim.Enqueue(new Command { Type = CommandType.AttackMove, Units = go.ToArray(), Point = Camp });
                return;
            }

            // Gathers in front of the bridge, then goes on together.
            bool guards = false;
            foreach (var e in enemies) if (Distance(e.Pos, BeforeTotem) < 34) guards = true;
            var hit = new List<int>();
            foreach (var s in soldiers)
            {
                if (threat != null && Distance(s.Pos, hall.Pos) < 60 || s.Activity == Activity.Attack || s.Activity == Activity.Held) continue;
                bool near = Distance(s.Pos, BeforeTotem) < 24;
                if (near && !guards && s.TargetId != totem?.Id) hit.Add(s.Id);
                else if (!near && s.Activity == Activity.Idle) go.Add(s.Id);
            }
            if (hit.Count > 0 && totem != null) sim.Enqueue(new Command { Type = CommandType.WorkAt, Units = hit.ToArray(), Target = totem.Id });
            if (go.Count > 0)
                sim.Enqueue(new Command { Type = CommandType.Path, Units = go.ToArray(), Path = Distance(First(go).Pos, hall.Pos) < 85 ? new[] { new V2(105, 123), new V2(116, 137), BeforeTotem } : new[] { BeforeTotem } });
        }

        UnitState First(List<int> ids) => unitById[ids[0]];
        static bool Free(UnitState s) => s.Activity == Activity.Idle || s.Activity == Activity.Walk && s.TargetId == 0;

        // ---------------------------------------------------------------- the hero's hands

        void Powers()
        {
            TeamState p = sim.Player;
            if (p.CooldownLeft[0] <= 0) ThrowWind();
            if (p.PowerUnlocked[1] && p.CooldownLeft[1] <= 0)
                foreach (var s in soldiers)
                {
                    int hurt = 0;
                    foreach (var o in soldiers) if (o.Hp < o.MaxHp * 0.7f && Distance(o.Pos, s.Pos) < 5) hurt++;
                    if (hurt >= 3) { sim.Enqueue(new Command { Type = CommandType.CastHeal, Point = s.Pos }); break; }
                }
            if (p.PowerUnlocked[2] && p.CooldownLeft[2] <= 0)
            {
                foreach (var e in enemies)
                {
                    int near = 0;
                    foreach (var o in enemies) if (Distance(o.Pos, e.Pos) < 4) near += o.Kind == UnitKind.Troll ? 3 : 1;
                    if (near < 4 || !(attacking || Distance(e.Pos, hall.Pos) < 60)) continue;
                    sim.Enqueue(new Command { Type = CommandType.CastMeteor, Point = e.Pos });
                    return;
                }
                if (attacking && totem != null && enemies.Count < 3) sim.Enqueue(new Command { Type = CommandType.CastMeteor, Point = totem.Pos });
            }
        }

        void ThrowWind()
        {
            foreach (var s in sim.Units)
            {
                if (s.Team != Team.Player || s.Hp <= 0) continue;
                V2 sum = default;
                int n = 0;
                foreach (var e in enemies)
                    if (e.Activity != Activity.Stunned && Distance(e.Pos, s.Pos) < 7) { sum += e.Pos - s.Pos; n++; }
                if (n < (s.Kind == UnitKind.Villager ? 1 : 2) || sum.Length < 0.1f) continue;
                V2 dir = sum * (1 / sum.Length);
                sim.Enqueue(new Command { Type = CommandType.CastWind, Point = s.Pos - dir * 4, Direction = dir });
                return;
            }
        }
    }
}
