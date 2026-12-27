// A simple player made of rules: gathers, builds, defends, attacks. It uses commands only, like a hand. It plays every people, with the
// special actions of that people, on every land where a Hall stands and something must be broken.
// It is there for the balance tests and for script runs. It is not an enemy of the player. OWNER: package 21.
//
//   new SimBot()          the player of the first build: never leaves age 1, no special action of the Hearthfolk. The tests of the first valley use it.
//   SimBot.For(race)      a player for this people, with the settings that were found with the tables in BalanceTests.cs
//   GrowTo = 4            goes through the ages as far as the mission allows: siege, gate, wonder, legend
using System;
using System.Collections.Generic;

namespace CM.Core
{
    /// Plays the player's side with commands only. Call Think once before each Step.
    public sealed class SimBot : IBot
    {
        /// Settings for tests: how many villagers it wants, with how many soldiers it attacks and pays for the Banner Age,
        /// steps between two thoughts (a person is much slower than 10), and whether the hero helps.
        public int Villagers = 20, AttackWith = 27, AgeWith = 99, Every = 10;
        public bool UsePowers = true;
        /// The last age it wants, beyond the Banner Age that AgeWith decides, and whether it uses the banner, tunnels, stamps, throws, trees and carts.
        public int GrowTo = 2;
        public bool UseSpecials = true;

        readonly List<UnitState> workers = new List<UnitState>(), soldiers = new List<UnitState>(), enemies = new List<UnitState>(), helpers = new List<UnitState>();
        readonly Dictionary<int, UnitState> unitById = new Dictionary<int, UnitState>();
        readonly Dictionary<int, NodeState> nodeById = new Dictionary<int, NodeState>();
        readonly Dictionary<int, BuildingState> buildingById = new Dictionary<int, BuildingState>();
        readonly int[] at = new int[5];
        BuildingState hall, target;
        bool attacking, tutorial;
        ISim sim;

        // the people and the place, looked up once
        bool ready;
        Race race;
        UnitKind worker, foot, ranged;
        BuildingKind house, store, farm, barracks, range;
        V2 home, camp, before;
        int sx = 1, sz = 1;                      // which way the middle of the land lies from home
        V2 stampAt; bool stampAsked;             // Dorrim: where the building that is being made ready shall stand

        public static SimBot For(Race race)
        {
            switch (race)
            {
                case Race.Liraen: return new SimBot { Villagers = 20, AttackWith = 25 };
                case Race.Dorrim: return new SimBot { Villagers = 17, AttackWith = 22 };
                case Race.Gorrak: return new SimBot { Villagers = 19, AttackWith = 22 };
                default: return new SimBot();
            }
        }

        public void Think(ISim s)
        {
            if (s.Tick % Every != 0 || s.Result != MatchResult.Running) return;
            sim = s;
            if (!ready) Learn();
            Look();
            if (hall == null) return;
            if (!tutorial && s.Time >= 90) { tutorial = true; s.Enqueue(new Command { Type = CommandType.TutorialDone }); }
            Economy();
            if (s.Tick % (Every * 2) == 0) Army();
            if (UsePowers) Powers();
            if (UseSpecials) Specials();
        }

        void Learn()
        {
            ready = true;
            race = sim.Setup.Race;
            worker = Peoples.Unit(race, UnitRole.Worker); foot = Peoples.Unit(race, UnitRole.Foot); ranged = Peoples.Unit(race, UnitRole.Ranged);
            house = Kind(BuildingRole.House); store = Kind(BuildingRole.Store); farm = Kind(BuildingRole.Farm); barracks = Kind(BuildingRole.Barracks); range = Kind(BuildingRole.Range);
            home = sim.Mission.Home;
            sx = home.X > 128 ? -1 : 1; sz = home.Z > 128 ? -1 : 1;
            camp = At(16, 24);
        }

        BuildingKind Kind(BuildingRole role) => Peoples.Building(race, role);
        /// A place seen from the Hall: the first number towards the middle of the land in the east or west, the second in the north or south.
        V2 At(float x, float z) => new V2(home.X + x * sx, home.Z + z * sz);
        bool FirstLand => sim.Setup.ValleyId == "hearthmere";

        void Look()
        {
            workers.Clear(); soldiers.Clear(); enemies.Clear(); helpers.Clear(); unitById.Clear(); nodeById.Clear(); buildingById.Clear();
            hall = target = null;
            foreach (var u in sim.Units)
            {
                if (u.Hp <= 0) continue;
                unitById[u.Id] = u;
                if (u.Team == Team.Enemy) enemies.Add(u); else if (u.Team != Team.Player) continue;
                else if (u.Kind == worker) workers.Add(u); else if (u.Kind == UnitKind.OreCart || u.Kind == UnitKind.TradeCart || u.Kind == UnitKind.HerdBeast) helpers.Add(u); else soldiers.Add(u);
            }
            MissionData mission = sim.Mission;
            bool has = mission.WinBuilding >= 0;
            foreach (var b in sim.Buildings)
            {
                buildingById[b.Id] = b;
                if (b.Team == Team.Player && Rules.Of(b.Kind).Role == BuildingRole.Hall) hall = b;
                if (b.Team == Team.Enemy && has && b.Kind == mission.Buildings[mission.WinBuilding].Kind && Distance(b.Pos, mission.Buildings[mission.WinBuilding].Pos) < 1) target = b;
            }
            if (target == null && hall != null)      // no single building decides: the nearest one of the enemy
                foreach (var b in sim.Buildings) if (b.Team == Team.Enemy && (target == null || Distance(b.Pos, hall.Pos) < Distance(target.Pos, hall.Pos))) target = b;
            if (target != null) before = new V2(target.Pos.X - 9 * (target.Pos.X > home.X ? 1 : -1), target.Pos.Z - 9 * (target.Pos.Z > home.Z ? 1 : -1));
            foreach (var n in sim.Nodes) nodeById[n.Id] = n;
        }

        static float Distance(V2 a, V2 b) => (a - b).Length;
        int Count(BuildingKind kind, bool finished = false) { int n = 0; foreach (var b in sim.Buildings) if (b.Team == Team.Player && b.Kind == kind && (!finished || b.BuildProgress >= 1)) n++; return n; }
        int Count(UnitKind kind) { int n = 0; foreach (var u in sim.Units) if (u.Team == Team.Player && u.Hp > 0 && u.Kind == kind) n++; return n; }
        int Queued() { int n = 0; foreach (var b in sim.Buildings) if (b.Team == Team.Player) n += b.QueueLength; return n; }
        bool Pays(UnitKind kind, int spareFood = 0)
        {
            TeamState p = sim.Player;
            return p.Food >= sim.CostOf(kind, ResourceKind.Food) + spareFood && p.Wood >= sim.CostOf(kind, ResourceKind.Wood) && p.Gold >= sim.CostOf(kind, ResourceKind.Gold) && p.Stone >= sim.CostOf(kind, ResourceKind.Stone);
        }
        bool Ripe(NodeState n) => n.Amount > 0 && (race != Race.Liraen || n.Kind != ResourceKind.Wood || n.Amount >= Rules.TreeWood);

        // ---------------------------------------------------------------- economy

        ResourceKind WorkOf(UnitState u)
        {
            if (nodeById.TryGetValue(u.TargetId, out var n)) return n.Kind;
            return buildingById.TryGetValue(u.TargetId, out var b) && b.Kind == farm && b.BuildProgress >= 1 ? ResourceKind.Food : ResourceKind.None;
        }

        void Economy()
        {
            TeamState p = sim.Player;
            Array.Clear(at, 0, at.Length);
            foreach (var w in workers) at[(int)WorkOf(w)]++;
            int schools = Count(barracks), ready = Count(barracks, true);
            bool carts = race == Race.Dorrim;                      // nobody works in their food cellars

            if (hall.QueueLength == 0 && workers.Count < Villagers && p.Food >= 50 && p.Population < p.PopulationCap)
                sim.Enqueue(new Command { Type = CommandType.Train, Unit = worker, Target = hall.Id });

            int berries = 0;
            foreach (var n in sim.Nodes) if (n.Kind == ResourceKind.Food && NearDrop(n.Pos)) berries += n.Amount;

            // What the next purchases need: food for people, wood first for the village, gold for swords.
            bool saving = p.AgeProgress == 0 && p.Age < Math.Min(sim.Mission.LastAge, p.Age == 1 ? 2 : GrowTo) && soldiers.Count >= (p.Age == 1 ? AgeWith : 12) && ready >= 1 && Count(store, true) >= 1 && (p.Age < 3 || Count(Peoples.Unit(race, UnitRole.Siege)) > 0);
            float food = p.Age == 1 ? 0.6f : 0.42f, wood = p.Age == 1 ? 0.18f : 0.26f, gold = p.Age == 1 ? 0.22f : 0.32f, stone = 0;
            if (workers.Count < 8) { food = 0.7f; wood = 0.3f; gold = 0; }
            else if (ready == 0) { food = 0.6f; wood = 0.4f; gold = 0; }
            if (carts)
            {
                // the miners bring wood and gold, and food only as long as there are berries
                if (berries < 40) food = 0;
                else if (workers.Count >= 8) food = 0.25f;
                if (workers.Count >= 8) { wood = 0.35f; gold = ready == 0 ? 0.15f : 0.4f; }
            }
            if (p.Age >= 3) { gold = 0.36f; if (p.Stone < 450) stone = 0.14f; }
            if (p.Wood > 250) wood = 0.04f;
            if (p.Gold > (GrowTo > 2 ? 1000 : 120)) gold = 0.04f;
            if (p.Food > 500 && food > 0) food = 0.3f;

            bool danger = false;
            foreach (var e in enemies) if (Distance(e.Pos, hall.Pos) < 40) danger = true;
            foreach (var w in workers)
            {
                if (w.Activity != Activity.Idle && w.Activity != Activity.Hide || w.TargetId != 0 || danger && Distance(w.Pos, hall.Pos) < 14) continue;
                if (Send(w, Poorest(food, wood, gold, stone)) || GrowTo <= 2) return;
                break;
            }
            // one villager changes his work when a kind has far too many
            if (sim.Tick % (Every * 4) == 0 && workers.Count > 5)
            {
                ResourceKind less = Poorest(food, wood, gold, stone);
                foreach (var w in workers)
                {
                    ResourceKind now = WorkOf(w);
                    if (now == ResourceKind.None || now == less || w.CarryAmount > 0) continue;
                    float share = (now == ResourceKind.Food ? food : now == ResourceKind.Wood ? wood : now == ResourceKind.Stone ? stone : gold) / (food + wood + gold + stone);
                    if (at[(int)now] <= share * workers.Count + 1.5f) continue;
                    Send(w, less);
                    break;
                }
            }

            // building sites without a builder, and the Hall after a fight
            foreach (var b in sim.Buildings)
            {
                bool isHall = b == hall;
                if (b.Team != Team.Player || b.BuildProgress >= 1 && (danger || b.Hp >= b.MaxHp * (isHall ? 0.8f : 0.5f))) continue;
                int here = 0;
                foreach (var w in workers) if (w.TargetId == b.Id) here++;
                if (here >= (isHall ? 3 : 1)) continue;
                var helper = Nearest(workers, b.Pos, b.Id);
                if (helper != null) { sim.Enqueue(new Command { Type = CommandType.WorkAt, Units = new[] { helper.Id }, Target = b.Id }); return; }
            }

            int cap = p.PopulationCap, soon = cap, farms = Count(farm), carters = Count(UnitKind.OreCart), wanted = Math.Min(10, workers.Count - 5);
            foreach (var b in sim.Buildings) if (b.Kind == house && b.Team == Team.Player && b.BuildProgress < 1) soon += 5;
            if (p.Population + Queued() + 4 >= soon && soon < Rules.PopLimit) Place(house, At(-14, -2), 1);
            else if (Count(store) == 0 && workers.Count >= 5) Place(store, StoreWish(true), 1);
            else if (carts && farms == 0 && Count(store, true) > 0) Place(farm, At(0, -10), 1);
            else if (schools == 0 && workers.Count >= 7) Place(barracks, At(19, 5), 2);
            else if (carts && farms * Rules.CellarCarts < wanted && carters >= farms * Rules.CellarCarts - 1) Place(farm, At(0, -10), 1);
            else if (!carts && berries < 250 && farms < Math.Min(13, workers.Count * 2 / 3) && farms < 2 + at[(int)ResourceKind.Food]) Place(farm, At(0, -10), 1);
            else if (berries < 350 && Count(store) == 1 && workers.Count >= 10) Place(store, StoreWish(false), 1);
            else if (schools < 2 && workers.Count >= 13 && p.Food > 150) Place(barracks, At(19, -7), 2);
            else if (p.Age >= 2 && Count(range) < 2) Place(range, At(33, 5), 2);
            else if (GrowTo > 2 && p.Age >= 2) PlaceLater(p);

            if (saving && p.Food >= Rules.AgeCost(p.Age + 1).Food && p.Gold >= Rules.AgeCost(p.Age + 1).Gold) { sim.Enqueue(new Command { Type = CommandType.AdvanceAge }); return; }
            if (carts && carters < Math.Min(wanted, Count(farm, true) * Rules.CellarCarts)) Carts();
            if (saving && !danger) return;
            if (GrowTo > 3 && p.Age >= 4 && !danger && Count(Kind(BuildingRole.Wonder)) == 0) return;      // first the wonder
            foreach (var b in sim.Buildings)
            {
                if (b.Team != Team.Player || b.BuildProgress < 1 || b.QueueLength >= 2 || p.Population + Queued() >= cap) continue;
                if (!Choose(b, p, out UnitKind kind)) continue;
                // keeps room for machines and for the legend
                if (GrowTo > 2 && p.Age >= 2 && (b.Kind == barracks || b.Kind == range) && p.Population + Queued() >= Rules.PopLimit - 14) continue;
                UnitKind legend = Peoples.Unit(race, UnitRole.Legend);
                if (GrowTo > 3 && p.Age >= 3 && kind != legend && Count(legend) == 0 && (p.Population + 2 * Queued() + Rules.Of(kind).Pop > Rules.PopLimit - 5
                    || p.Age >= 4 && p.Gold < sim.CostOf(legend, ResourceKind.Gold) + sim.CostOf(kind, ResourceKind.Gold))) continue;
                int spare = b.Kind == barracks && workers.Count < 8 ? 50 : 0;
                if (!Pays(kind, spare)) continue;
                sim.Enqueue(new Command { Type = CommandType.SetRally, Target = b.Id, Point = camp });
                sim.Enqueue(new Command { Type = CommandType.Train, Unit = kind, Target = b.Id });
                break;
            }
        }

        /// What this building trains now.
        bool Choose(BuildingState b, TeamState p, out UnitKind kind)
        {
            kind = foot;
            if (b.Kind == range) { kind = ranged; return true; }
            if (b.Kind == barracks)
            {
                if (race == Race.Gorrak) { if (p.Gold < sim.CostOf(foot, ResourceKind.Gold) && p.Gold + 40 < p.Food) kind = UnitKind.Skrit; }
                else if (p.Age >= 2 && p.Gold < 65) kind = Peoples.Unit(race, UnitRole.Spear);
                return true;
            }
            BuildingRole role = Rules.Of(b.Kind).Role;
            if (role == BuildingRole.Stable)
            {
                kind = p.Age >= 3 && race == Race.Hearthfolk ? UnitKind.Knight : Peoples.Unit(race, UnitRole.Mounted);
                return Count(kind) < (GrowTo > 2 && Count(Peoples.Unit(race, UnitRole.Siege)) == 0 ? 3 : 8);      // leaves room for the first machine
            }
            if (role == BuildingRole.Siege)
            {
                if (race == Race.Gorrak && Count(UnitKind.Drummer) == 0) { kind = UnitKind.Drummer; return true; }
                kind = Peoples.Unit(race, UnitRole.Siege);
                if (Count(kind) >= 3) { kind = UnitKind.Troll; return race == Race.Gorrak && Count(UnitKind.Troll) < 3; }
                return true;
            }
            if (role == BuildingRole.Wonder) { kind = Peoples.Unit(race, UnitRole.Legend); return Count(kind) == 0; }
            if (role == BuildingRole.Market && UseSpecials) { kind = UnitKind.TradeCart; return Count(kind) < 5; }
            if (b.Kind == BuildingKind.HerdPen && UseSpecials) { kind = UnitKind.HerdBeast; return workers.Count >= 12 && Count(kind) < 4 && soldiers.Count >= 6; }
            return false;
        }

        void Carts()
        {
            foreach (var b in sim.Buildings)
                if (b.Team == Team.Player && b.Kind == BuildingKind.Depot && b.BuildProgress >= 1 && b.QueueLength == 0 && Pays(UnitKind.OreCart) && sim.Player.Population + Queued() < sim.Player.PopulationCap)
                { sim.Enqueue(new Command { Type = CommandType.Train, Unit = UnitKind.OreCart, Target = b.Id }); return; }
        }

        /// Ages 2 to 4: what the next age needs, then machines, a gate and the wonder.
        void PlaceLater(TeamState p)
        {
            if (FarGold() is NodeState rock && Distance(rock.Pos, hall.Pos) > 75 && !NearDrop(rock.Pos))
            {
                bool planned = p.Preparing && p.Prepared == store;
                foreach (var b in sim.Buildings) if (b.Kind == store && b.Team == Team.Player && Distance(b.Pos, rock.Pos) < 15) planned = true;
                V2 d = hall.Pos - rock.Pos;
                if (!planned) { Place(store, rock.Pos + d * (7 / d.Length), 3); return; }
            }
            if (Count(Kind(BuildingRole.Stable)) == 0) { Place(Kind(BuildingRole.Stable), At(33, -9), 2); return; }
            if (race == Race.Hearthfolk && UseSpecials && Count(BuildingKind.Market) == 0) { Place(BuildingKind.Market, At(40, -30), 2); return; }
            if (p.Age < 3) return;
            if (Count(Kind(BuildingRole.Siege)) == 0) { Place(Kind(BuildingRole.Siege), At(-4, 34), 3); return; }
            if (Count(Kind(BuildingRole.Gate)) == 0) { Place(Kind(BuildingRole.Gate), At(22, 22), 2); return; }
            if (p.Age >= 4 && Count(Kind(BuildingRole.Wonder)) == 0) Place(Kind(BuildingRole.Wonder), At(-10, -26), 5);
        }

        /// The first store near trees, the second near berries, or gold when there are none.
        V2 StoreWish(bool first)
        {
            if (FirstLand && sx > 0) return first ? At(-13, 21) : At(9, 41);
            NodeState best = null;
            foreach (var kind in first ? new[] { ResourceKind.Wood } : new[] { ResourceKind.Food, ResourceKind.Gold })
            {
                foreach (var n in sim.Nodes)
                    if (n.Kind == kind && n.Amount > 0 && Distance(n.Pos, hall.Pos) > (first ? 14 : 18) && (first || !NearDrop(n.Pos)) && (best == null || Distance(n.Pos, hall.Pos) < Distance(best.Pos, hall.Pos))) best = n;
                if (best != null) break;
            }
            if (best == null) return At(9, 41);
            V2 d = hall.Pos - best.Pos;
            return best.Pos + d * (8 / d.Length);
        }

        ResourceKind Poorest(float food, float wood, float gold, float stone)
        {
            float f = (at[1] + 0.5f) / Math.Max(0.01f, food), w = (at[2] + 0.5f) / Math.Max(0.01f, wood), g = (at[3] + 0.5f) / Math.Max(0.01f, gold), s = stone <= 0 ? float.MaxValue : (at[4] + 0.5f) / stone;
            if (s < f && s < w && s < g) return ResourceKind.Stone;
            return g < f && g < w ? ResourceKind.Gold : w < f ? ResourceKind.Wood : ResourceKind.Food;
        }

        bool NearDrop(V2 p)
        {
            foreach (var b in sim.Buildings) if (b.Team == Team.Player && b.BuildProgress >= 1 && (b == hall || b.Kind == store) && Distance(b.Pos, p) < (b == hall ? 32 : 15)) return true;
            return false;
        }

        /// False = there is nothing left for him.
        bool Send(UnitState w, ResourceKind kind)
        {
            int target = 0;
            float best = kind == ResourceKind.Stone ? 120 : 75;
            foreach (var n in sim.Nodes)
            {
                if (n.Kind != kind || !Ripe(n)) continue;
                float d = Distance(n.Pos, hall.Pos) + 0.3f * Distance(n.Pos, w.Pos);
                foreach (var o in workers) if (o.TargetId == n.Id) d += 3;
                if (d < best && (kind != ResourceKind.Food || NearDrop(n.Pos))) { best = d; target = n.Id; }
            }
            if (kind == ResourceKind.Food && target == 0 && race != Race.Dorrim)
                foreach (var b in sim.Buildings)
                {
                    if (b.Team != Team.Player || b.Kind != farm || b.BuildProgress < 1) continue;
                    bool taken = false;
                    foreach (var o in workers) if (o.TargetId == b.Id) taken = true;
                    if (!taken) { target = b.Id; break; }
                }
            if (target == 0 && kind == ResourceKind.Gold && GrowTo > 2 && FarGold() is NodeState rock) target = rock.Id;
            if (target == 0 && kind != ResourceKind.Wood) return Send(w, ResourceKind.Wood);
            if (target != 0) sim.Enqueue(new Command { Type = CommandType.WorkAt, Units = new[] { w.Id }, Target = target });
            return target != 0;
        }

        /// The next rock when the one at home is empty.
        NodeState FarGold()
        {
            NodeState best = null;
            foreach (var n in sim.Nodes) if (n.Kind == ResourceKind.Gold && n.Amount > 0 && (best == null || Distance(n.Pos, hall.Pos) < Distance(best.Pos, hall.Pos))) best = n;
            return best;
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
            TeamState t = sim.Player;
            if (t.Preparing && t.Prepared == kind) return;      // it is on its way
            if (t.Wood < sim.CostOf(kind, ResourceKind.Wood) || t.Gold < sim.CostOf(kind, ResourceKind.Gold) || t.Food < sim.CostOf(kind, ResourceKind.Food) || t.Stone < sim.CostOf(kind, ResourceKind.Stone)) return;
            if (race == Race.Dorrim && UseSpecials && !t.Preparing)
            {
                stampAt = wish; stampAsked = true;
                sim.Enqueue(new Command { Type = CommandType.PrepareBuilding, Building = kind });
                return;
            }
            if (!FreePlace(kind, wish, out V2 p)) return;
            var team = new List<int>();
            var free = new List<UnitState>(workers);
            while (team.Count < builders && free.Count > 0)
            {
                var w = Nearest(free, p, -1);
                if (w == null) break;
                team.Add(w.Id); free.Remove(w);
            }
            sim.Enqueue(new Command { Type = CommandType.Build, Building = kind, Point = p, Units = team.ToArray() });
        }

        /// Rings around the wished place, with a lane left free around it.
        bool FreePlace(BuildingKind kind, V2 wish, out V2 p)
        {
            for (int r = 0; r <= 14; r++)
                for (int z = -r; z <= r; z++)
                    for (int x = -r; x <= r; x++)
                    {
                        if (Math.Max(Math.Abs(x), Math.Abs(z)) != r) continue;
                        p = Rules.Snap(kind, wish + new V2(x * 2, z * 2));
                        if (sim.Map.CanPlace(kind, p, 0) && (kind == farm || HasLane(kind, p))) return true;
                    }
            p = default;
            return false;
        }

        bool HasLane(BuildingKind kind, V2 p)
        {
            float half = Rules.Of(kind).Size / 2 + 3;
            foreach (var b in sim.Buildings)
            {
                if (b.Kind == farm) continue;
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
                foreach (var s in soldiers) if (Rests(s) && Distance(s.Pos, camp) > 16) go.Add(s.Id);
                if (go.Count > 0) sim.Enqueue(new Command { Type = CommandType.AttackMove, Units = go.ToArray(), Point = camp });
                return;
            }
            if (target == null) return;

            // Gathers in front of the bridge, then goes on together.
            bool guards = false;
            foreach (var e in enemies) if (Distance(e.Pos, before) < 34) guards = true;
            var hit = new List<int>();
            foreach (var s in soldiers)
            {
                if (threat != null && Distance(s.Pos, hall.Pos) < 60 || s.Activity == Activity.Attack || s.Activity == Activity.Held) continue;
                bool near = Distance(s.Pos, before) < 24;
                if (near && !guards && s.TargetId != target.Id && Rules.Of(s.Kind).Attack > 0) hit.Add(s.Id);
                else if (!near && Rests(s)) go.Add(s.Id);
            }
            if (hit.Count > 0) sim.Enqueue(new Command { Type = CommandType.WorkAt, Units = hit.ToArray(), Target = target.Id });
            if (go.Count > 0)
                sim.Enqueue(new Command { Type = CommandType.Path, Units = go.ToArray(), Path = FirstLand && Distance(First(go).Pos, hall.Pos) < 85
                    ? sx > 0 ? new[] { new V2(105, 123), new V2(116, 137), before } : new[] { new V2(116, 137), new V2(105, 123), before } : new[] { before } });
        }

        UnitState First(List<int> ids) => unitById[ids[0]];
        static bool Rests(UnitState s) => s.Activity == Activity.Idle || s.Activity == Activity.Hide || s.Activity == Activity.Cheer;
        static bool Free(UnitState s) => Rests(s) || s.Activity == Activity.Walk && s.TargetId == 0;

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
                if (attacking && target != null && enemies.Count < 3) sim.Enqueue(new Command { Type = CommandType.CastMeteor, Point = target.Pos });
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
                if (n < (s.Kind == worker ? 1 : 2) || sum.Length < 0.1f) continue;
                V2 dir = sum * (1 / sum.Length);
                sim.Enqueue(new Command { Type = CommandType.CastWind, Point = s.Pos - dir * 4, Direction = dir });
                return;
            }
        }

        // ---------------------------------------------------------------- what only this people can do

        void Specials()
        {
            TeamState p = sim.Player;
            if (race == Race.Hearthfolk) { if (p.Age >= 3) Banner(p); }
            else if (race == Race.Liraen) { if (sim.Tick % (Every * 6) == 0) Wood(p); }
            else if (race == Race.Dorrim) Stamp(p);
            else if (sim.Tick % (Every * 2) == 0) Throw();
        }

        /// Over the soldiers that fight, down when nobody does.
        void Banner(TeamState p)
        {
            V2 sum = default;
            int n = 0;
            foreach (var s in soldiers) if (s.Activity == Activity.Attack) { sum += s.Pos; n++; }
            if (n >= 3) sim.Enqueue(new Command { Type = CommandType.RaiseBanner, Point = sum * (1f / n), Count = 1 });
            else if (p.BannerUp) sim.Enqueue(new Command { Type = CommandType.RaiseBanner, Point = p.Banner, Count = 0 });
        }

        /// Trees around the groves, and one walking tree for every four soldiers.
        void Wood(TeamState p)
        {
            int trees = Count(UnitKind.WalkingTree);
            if (Count(barracks, true) > 0 && soldiers.Count >= 6 && trees * 5 < soldiers.Count && Pays(UnitKind.WalkingTree) && p.Population + Queued() + 2 <= p.PopulationCap)
            {
                NodeState best = null;
                foreach (var n in sim.Nodes)
                {
                    if (n.Kind != ResourceKind.Wood || !Ripe(n)) continue;
                    bool used = false;
                    foreach (var w in workers) if (w.TargetId == n.Id) used = true;
                    if (!used && (best == null || Distance(n.Pos, camp) < Distance(best.Pos, camp))) best = n;
                }
                if (best != null) sim.Enqueue(new Command { Type = CommandType.WakeTree, Target = best.Id });
                return;
            }
            if (p.Wood < 60) return;
            foreach (var b in sim.Buildings)
            {
                if (b.Team != Team.Player || b.Kind != farm || b.BuildProgress < 1) continue;
                int near = 0;
                foreach (var n in sim.Nodes) if (n.Kind == ResourceKind.Wood && n.Amount > 0 && Distance(n.Pos, b.Pos) < Rules.GroveRadius - 1) near++;
                if (near >= Rules.GroveTrees) continue;
                double a = near * Math.PI / 3 + b.Id;
                sim.Enqueue(new Command { Type = CommandType.PlantTree, Point = b.Pos + new V2((float)Math.Cos(a), (float)Math.Sin(a)) * 6.5f });
                return;
            }
        }

        void Stamp(TeamState p)
        {
            if (!p.Preparing || p.PrepareProgress < 1) return;
            if (FreePlace(p.Prepared, stampAsked ? stampAt : home, out V2 at)) sim.Enqueue(new Command { Type = CommandType.StampBuilding, Point = at });
            else sim.Enqueue(new Command { Type = CommandType.PrepareBuilding, Count = 0 });
        }

        /// Six warriors into the thickest crowd that others are already fighting.
        void Throw()
        {
            UnitState best = null;
            int most = 2;
            foreach (var e in enemies)
            {
                int crowd = 0, own = 0;
                foreach (var o in enemies) if (Distance(o.Pos, e.Pos) < Rules.ThrowRadius) crowd++;
                foreach (var s in soldiers) if (Distance(s.Pos, e.Pos) < Rules.ThrowMax) own++;
                if (crowd > most && own >= 5) { most = crowd; best = e; }
            }
            if (best == null) return;
            var fly = new List<int>();
            foreach (var s in soldiers)
                if (fly.Count < Rules.ThrowMost && (s.Kind == foot || s.Kind == UnitKind.Skrit) && s.Activity != Activity.Thrown && s.Activity != Activity.Attack && Distance(s.Pos, best.Pos) < Rules.ThrowMax && Distance(s.Pos, best.Pos) > 6) fly.Add(s.Id);
            if (fly.Count >= 3) sim.Enqueue(new Command { Type = CommandType.ThrowUnits, Units = fly.ToArray(), Point = best.Pos });
        }
    }
}
