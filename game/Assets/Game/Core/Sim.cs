// The simulation: state, one step, copy and hash. Plain C#, 20 steps per second, no clock, no memory made during a step.
// DESIGN.md sections 6, 7, 8.3, 9 and 15.6. The other parts are in Sim.*.cs.
using System;
using System.Collections.Generic;

namespace CM.Core
{
    internal enum Job : byte { None, Move, AttackMove, Path, Attack, Gather, Build, Deliver, Flee, Raid, Guard, RunAway }
    internal enum Working : byte { No, Gather, Build, Deliver, Fight }

    /// Everything about a unit that is not in UnitState. Only values, so that one assignment copies all of it.
    internal struct UnitMind
    {
        public bool Used, Loop, FreePop, Delivering, Wants, Hungry, PushWet, WillRise, Moved;
        public Job Job, SavedJob;
        public Working Working;
        public int Target, SavedTarget, EndTarget;      // what the job is about; the job to go back to; the order at the end of a path
        public V2 Goal, GroupGoal, Offset, Post;        // own place, common place of the group, difference of the two, place to guard
        public int PathCount, PathIndex;
        public int Enemy, LastHitBy, LastHitTick;
        public float Cooldown, Stun, Landing, NoLift, Dying, Load, Stuck;
        public V2 Place, PushStep;                      // Place: where it was lifted; while it works, the thing it works on
        public int PushSteps;
        public int Wave, Stage; public WaveWay Way;
        public V2 Want, Next, NextGoal; public int WantCell, NextLeft;
    }

    internal struct BuildingMind
    {
        public bool Used;
        public int Queue, Worker, RallyNode;
        public float TrainLeft, ArrowLeft;
        public int Builders;
    }

    internal struct Shot { public int Target, From; public float Left, Damage; }
    internal struct Stone { public float Left; public V2 Pos; }

    internal sealed partial class Sim : ISim
    {
        const float Dt = Rules.StepSeconds;
        const int SlotBits = 1024, FirstBuilding = Rules.MaxUnits, FirstNode = Rules.MaxUnits + Rules.MaxBuildings;
        const int MaxShots = 256, MaxStones = 4, EventLimit = 4096, G = 32;

        internal readonly UnitState[] U = new UnitState[Rules.MaxUnits];
        internal readonly UnitMind[] M = new UnitMind[Rules.MaxUnits];
        internal readonly BuildingState[] B = new BuildingState[Rules.MaxBuildings];
        internal readonly BuildingMind[] BM = new BuildingMind[Rules.MaxBuildings];
        internal readonly NodeState[] Nd = new NodeState[Rules.MaxNodes];
        readonly V2[] paths = new V2[Rules.MaxUnits * Rules.MaxPath];
        readonly UnitKind[] queues = new UnitKind[Rules.MaxBuildings * Rules.MaxQueue];
        readonly Shot[] shots = new Shot[MaxShots];
        readonly Stone[] stones = new Stone[MaxStones];
        int shotCount, stoneCount, nodeCount, serial, unitCursor, buildingCursor;

        readonly List<UnitState> units = new List<UnitState>(Rules.MaxUnits);
        readonly List<BuildingState> buildings = new List<BuildingState>(Rules.MaxBuildings);
        readonly List<NodeState> nodes = new List<NodeState>(Rules.MaxNodes);
        readonly List<SimEvent> events = new List<SimEvent>(EventLimit);
        readonly Queue<Command> commands = new Queue<Command>(64);

        internal readonly Ground Ground;
        readonly ValleyData valley;
        readonly short[] nodeAt = new short[Ground.Count];      // slot + 1 of the living node in a cell
        readonly SimMap map;

        // match
        int tick;
        uint random;
        int hallId, totemId;
        internal int WaveStart = -1, NextWave = 1;             // tick at which the clock of the waves began; number of the next wave
        internal int ClockShift;                               // steps that the developer key moved the clock forward
        bool hornBlown, wave4Beaten;
        float healLeft; V2 healPos;
        float avatarLeft;

        // working memory of one step, never part of the state
        readonly short[] gridHead = new short[G * G], gridNext = new short[Rules.MaxUnits];
        readonly byte[] attackers = new byte[Rules.MaxUnits];

        public MatchSetup Setup { get; private set; }
        public int Tick => tick;
        public float Time => tick * Dt;
        public MatchResult Result { get; private set; }
        public TeamState Player { get; } = new TeamState();
        public IReadOnlyList<UnitState> Units => units;
        public IReadOnlyList<BuildingState> Buildings => buildings;
        public IReadOnlyList<NodeState> Nodes => nodes;
        public IValleyMap Map => map;

        // ---------------------------------------------------------------- start

        Sim(ValleyMap land)
        {
            Ground = new Ground(land);
            valley = land.Data;
            map = new SimMap(this);
            for (int i = 0; i < U.Length; i++) U[i] = new UnitState();
            for (int i = 0; i < B.Length; i++) B[i] = new BuildingState();
            for (int i = 0; i < Nd.Length; i++) Nd[i] = new NodeState();
        }

        public Sim(MatchSetup setup) : this(ValleyData.MapOf(setup.ValleyId))
        {
            Setup = CopyOf(setup);
            random = (uint)setup.Seed * 2654435761u ^ 0x9E3779B9u;
            if (random == 0) random = 1;
            Player.Food = Rules.StartFood; Player.Wood = Rules.StartWood; Player.Gold = Rules.StartGold;
            Player.HeroLevel = Math.Max(1, Math.Min(Rules.MaxLevel, setup.HeroLevel));
            Player.HeroXp = Math.Max(setup.HeroXp, Rules.XpForLevel(Player.HeroLevel));
            UpdateHero();

            PlaceNodes();
            hallId = AddBuilding(BuildingKind.Hall, Team.Player, valley.Hall, 0, 1).Id;
            B[BuildingSlot(hallId)].Rally = valley.HallRally;
            totemId = AddBuilding(BuildingKind.WarTotem, Team.Enemy, valley.Totem, 0, 1).Id;
            foreach (var h in valley.Huts) AddBuilding(BuildingKind.EnemyHut, Team.Enemy, h, 0, 1);

            for (int i = 0; i < Rules.StartVillagers; i++) AddUnit(UnitKind.Villager, Team.Player, new V2(63 + i * 2.5f, 71));
            bool legion = setup.Gift == GiftKind.LegionsCall;
            int swords = legion ? Rules.LegionSwordsmen : Rules.StartSwordsmen, archers = legion ? Rules.LegionArchers : 0;
            for (int i = 0; i < swords + archers; i++)
            {
                int s = AddUnit(i < swords ? UnitKind.Swordsman : UnitKind.Archer, Team.Player, new V2(73 + i / 4 * 2, 60 + i % 4 * 2));
                if (s >= 0) M[s].FreePop = i >= Rules.StartSwordsmen;
            }
            if (setup.Gift == GiftKind.AvatarOfWar) AddUnit(UnitKind.Avatar, Team.Player, new V2(70, 68));

            for (int i = 0; i < valley.Garrison.Length; i++)
            {
                double a = i * 2 * Math.PI / valley.Garrison.Length;
                int s = AddUnit(valley.Garrison[i], Team.Enemy, valley.Totem + new V2((float)Math.Cos(a) * 9, (float)Math.Sin(a) * 9));
                if (s >= 0) M[s].Job = Job.Guard;
            }
            CountPopulation();
            events.Clear();      // what is there at the start is not news
        }

        // Forests and berries lie at the same places in every match, whatever the seed is.
        void PlaceNodes()
        {
            uint own = 0x51ED270Bu;
            float Next01() { own ^= own << 13; own ^= own >> 17; own ^= own << 5; return (own & 0xFFFFFF) / (float)0x1000000; }
            void Add(ResourceKind kind, V2 p, int amount)
            {
                var n = Nd[nodeCount];
                n.Id = ++serial * SlotBits + FirstNode + nodeCount;
                n.Kind = kind; n.Pos = p; n.Amount = amount;
                nodeAt[Ground.CellOf(p)] = (short)(++nodeCount);
                nodes.Add(n);
            }
            bool Free(V2 p) => Ground.Land.Walkable(p) && nodeAt[Ground.CellOf(p)] == 0;

            foreach (var g in valley.Gold) Add(ResourceKind.Gold, g, Rules.GoldRock);
            foreach (var c in valley.Berries)
                for (int i = 0; i < 6; i++)
                    Add(ResourceKind.Food, c.Centre + new V2((float)Math.Cos(i * Math.PI / 3), (float)Math.Sin(i * Math.PI / 3)) * (c.R * (0.85f + 0.3f * Next01())), Rules.BushFood);
            foreach (var f in valley.Forests)
                for (int placed = 0, tries = 0; placed < f.Trees && tries < 20000; tries++)
                {
                    float a = Next01() * 6.2831853f, r = f.Area.R * (float)Math.Sqrt(Next01());
                    var cell = Ground.Middle(Ground.CellOf(f.Area.Centre + new V2((float)Math.Cos(a) * r, (float)Math.Sin(a) * r)));
                    var p = cell + new V2(Next01() - 0.5f, Next01() - 0.5f);
                    if (!Free(p) || (p - valley.Shrine).Length < 11 || (p - f.Area.Centre).Length > f.Area.R) continue;
                    Add(ResourceKind.Wood, p, Rules.TreeWood);
                    placed++;
                }
        }

        // ---------------------------------------------------------------- one step

        public void Enqueue(Command command) { if (command != null) commands.Enqueue(CopyOf(command)); }

        public void Step()
        {
            if (Result == MatchResult.Lost) return;
            Ground.NewStep();
            while (commands.Count > 0) Run(commands.Dequeue());
            StepWaves();
            BuildGrid();
            StepPowers();
            StepTargets();
            StepMovement();
            StepWork();
            StepFights();
            StepDeaths();
            StepTraining();
            StepAges();
            CountPopulation();
            StepVictory();
            StepActivities();
            tick++;
        }

        void StepVictory()
        {
            if (Result != MatchResult.Running) return;
            // The Hall first: when both fall in the same step, the hero is dead.
            if (BuildingSlot(hallId) < 0) { Result = MatchResult.Lost; Emit(SimEventType.Lost, hallId, 0, valley.Hall); }
            else if (BuildingSlot(totemId) < 0)
            {
                Result = MatchResult.Won;
                Emit(SimEventType.Won, totemId, 0, valley.Totem);
                for (int i = 0; i < M.Length; i++)
                    if (M[i].Used && U[i].Team == Team.Enemy) { M[i].Job = Job.RunAway; M[i].Enemy = 0; M[i].Goal = new V2(236, 244); M[i].GroupGoal = M[i].Goal; }
            }
        }

        // ---------------------------------------------------------------- events, chance, ids

        void Emit(SimEventType type, int a, int b, V2 pos, V2 pos2 = default, float value = 0, RefuseReason reason = RefuseReason.None)
        {
            if (events.Count >= EventLimit) events.RemoveRange(0, EventLimit / 4);     // nobody reads them: forget the oldest
            events.Add(new SimEvent { Type = type, A = a, B = b, Pos = pos, Pos2 = pos2, Value = value, Reason = reason });
        }

        public void DrainEvents(List<SimEvent> into) { into.AddRange(events); events.Clear(); }

        float Random01() { random ^= random << 13; random ^= random >> 17; random ^= random << 5; return (random & 0xFFFFFF) / (float)0x1000000; }

        internal int UnitSlot(int id) { int s = id & (SlotBits - 1); return id > 0 && s < FirstBuilding && M[s].Used && U[s].Id == id ? s : -1; }
        internal int BuildingSlot(int id) { int s = (id & (SlotBits - 1)) - FirstBuilding; return id > 0 && s >= 0 && s < B.Length && BM[s].Used && B[s].Id == id ? s : -1; }
        internal int NodeSlot(int id) { int s = (id & (SlotBits - 1)) - FirstNode; return id > 0 && s >= 0 && s < nodeCount && Nd[s].Id == id ? s : -1; }

        bool Alive(int slot) => M[slot].Used && U[slot].Hp > 0;
        bool CanBeHit(int slot) => Alive(slot) && U[slot].Activity != Activity.Held;

        // ---------------------------------------------------------------- making and removing

        internal int AddUnit(UnitKind kind, Team team, V2 pos)
        {
            int slot = -1;
            for (int k = 0; k < U.Length && slot < 0; k++) { int s = (unitCursor + k) % U.Length; if (!M[s].Used) slot = s; }
            if (slot < 0) return -1;
            unitCursor = (slot + 1) % U.Length;
            if (!Ground.Open(pos)) pos = Ground.Middle(Ground.NearestOpen(Ground.CellOf(pos)));
            float hp = kind == UnitKind.Avatar ? Rules.AvatarHp(Player.HeroLevel) : Rules.Of(kind).Hp;
            var u = U[slot];
            u.Id = ++serial * SlotBits + slot; u.Kind = kind; u.Team = team; u.Pos = pos; u.FacingDeg = team == Team.Enemy ? 225 : 45;
            u.Hp = u.MaxHp = hp; u.Activity = Activity.Idle; u.TargetId = 0; u.CarryKind = ResourceKind.None; u.CarryAmount = 0; u.Reborn = false;
            M[slot] = new UnitMind { Used = true, Post = pos, Goal = pos, GroupGoal = pos };
            units.Add(u);
            Emit(SimEventType.UnitSpawned, u.Id, (int)kind, pos);
            return slot;
        }

        internal BuildingState AddBuilding(BuildingKind kind, Team team, V2 pos, int quarterTurns, float progress)
        {
            int slot = -1;
            for (int k = 0; k < B.Length && slot < 0; k++) { int s = (buildingCursor + k) % B.Length; if (!BM[s].Used) slot = s; }
            if (slot < 0) return null;
            buildingCursor = (slot + 1) % B.Length;
            float hp = Rules.Of(kind).Hp * (team == Team.Player && Setup.Gift == GiftKind.DivineBulwark ? Rules.BulwarkHealth : 1);
            var b = B[slot];
            b.Id = ++serial * SlotBits + FirstBuilding + slot; b.Kind = kind; b.Team = team; b.Pos = pos; b.QuarterTurns = quarterTurns & 3;
            b.MaxHp = hp; b.Hp = progress >= 1 ? hp : hp * 0.1f; b.BuildProgress = progress;
            b.Training = UnitKind.Villager; b.QueueLength = 0; b.TrainProgress = 0;
            float half = Rules.Of(kind).Size / 2 + 2;
            b.Rally = pos + (pos.X + pos.Z > 200 ? new V2(-half, -half) : new V2(half, half));
            BM[slot] = new BuildingMind { Used = true };
            buildings.Add(b);
            Ground.Put(slot, kind, team, pos, true);
            return b;
        }

        void RemoveBuilding(int slot)
        {
            Ground.Put(slot, B[slot].Kind, B[slot].Team, B[slot].Pos, false);
            buildings.Remove(B[slot]);
            BM[slot] = default;
        }

        void CountPopulation()
        {
            int pop = 0, cap = 0;
            for (int i = 0; i < M.Length; i++)
                if (M[i].Used && U[i].Team == Team.Player && !M[i].FreePop && (U[i].Hp > 0 || M[i].WillRise)) pop += Rules.Of(U[i].Kind).Pop;
            for (int i = 0; i < BM.Length; i++)
                if (BM[i].Used && B[i].Team == Team.Player && B[i].BuildProgress >= 1) cap += Rules.Of(B[i].Kind).PopGives;
            Player.Population = pop;
            Player.PopulationCap = Math.Min(Rules.PopLimit, cap);
        }

        // ---------------------------------------------------------------- copy and hash

        static MatchSetup CopyOf(MatchSetup s) => new MatchSetup { ValleyId = s.ValleyId, Race = s.Race, Gift = s.Gift, Seed = s.Seed, HeroLevel = s.HeroLevel,
            HeroXp = s.HeroXp, Life = s.Life, WavesWaitForTutorial = s.WavesWaitForTutorial };

        static Command CopyOf(Command c) => new Command { Type = c.Type, Units = c.Units == null || c.Units.Length == 0 ? Array.Empty<int>() : (int[])c.Units.Clone(),
            Target = c.Target, Point = c.Point, Direction = c.Direction, Path = c.Path == null || c.Path.Length == 0 ? Array.Empty<V2>() : (V2[])c.Path.Clone(),
            Loop = c.Loop, Unit = c.Unit, Building = c.Building, QuarterTurns = c.QuarterTurns, Count = c.Count };

        public ISim Copy()
        {
            var s = new Sim(Ground.Land) { Setup = CopyOf(Setup), Result = Result };
            for (int i = 0; i < U.Length; i++)
            {
                UnitState a = U[i], b = s.U[i];
                b.Id = a.Id; b.Kind = a.Kind; b.Team = a.Team; b.Pos = a.Pos; b.FacingDeg = a.FacingDeg; b.Hp = a.Hp; b.MaxHp = a.MaxHp;
                b.Activity = a.Activity; b.TargetId = a.TargetId; b.CarryKind = a.CarryKind; b.CarryAmount = a.CarryAmount; b.Reborn = a.Reborn;
            }
            for (int i = 0; i < B.Length; i++)
            {
                BuildingState a = B[i], b = s.B[i];
                b.Id = a.Id; b.Kind = a.Kind; b.Team = a.Team; b.Pos = a.Pos; b.QuarterTurns = a.QuarterTurns; b.Hp = a.Hp; b.MaxHp = a.MaxHp;
                b.BuildProgress = a.BuildProgress; b.Training = a.Training; b.QueueLength = a.QueueLength; b.TrainProgress = a.TrainProgress; b.Rally = a.Rally;
            }
            for (int i = 0; i < nodeCount; i++) { NodeState a = Nd[i], b = s.Nd[i]; b.Id = a.Id; b.Kind = a.Kind; b.Pos = a.Pos; b.Amount = a.Amount; s.nodes.Add(b); }
            foreach (var u in units) s.units.Add(s.U[u.Id & (SlotBits - 1)]);
            foreach (var b in buildings) s.buildings.Add(s.B[(b.Id & (SlotBits - 1)) - FirstBuilding]);
            Array.Copy(M, s.M, M.Length); Array.Copy(BM, s.BM, BM.Length);
            Array.Copy(paths, s.paths, paths.Length); Array.Copy(queues, s.queues, queues.Length);
            Array.Copy(shots, s.shots, shots.Length); Array.Copy(stones, s.stones, stones.Length);
            Array.Copy(nodeAt, s.nodeAt, nodeAt.Length);
            s.shotCount = shotCount; s.stoneCount = stoneCount; s.nodeCount = nodeCount; s.serial = serial; s.unitCursor = unitCursor; s.buildingCursor = buildingCursor;
            s.Ground.CopyFrom(Ground);
            s.tick = tick; s.random = random; s.hallId = hallId; s.totemId = totemId;
            s.WaveStart = WaveStart; s.NextWave = NextWave; s.ClockShift = ClockShift; s.hornBlown = hornBlown; s.wave4Beaten = wave4Beaten;
            s.healLeft = healLeft; s.healPos = healPos; s.avatarLeft = avatarLeft;
            TeamState p = Player, q = s.Player;
            q.Food = p.Food; q.Wood = p.Wood; q.Gold = p.Gold; q.Population = p.Population; q.PopulationCap = p.PopulationCap; q.Age = p.Age; q.AgeProgress = p.AgeProgress;
            q.HeroLevel = p.HeroLevel; q.HeroXp = p.HeroXp; q.HeroXpForNext = p.HeroXpForNext;
            for (int i = 0; i < 3; i++) { q.CooldownLeft[i] = p.CooldownLeft[i]; q.CooldownFull[i] = p.CooldownFull[i]; q.PowerUnlocked[i] = p.PowerUnlocked[i]; }
            s.events.AddRange(events);
            foreach (var c in commands) s.commands.Enqueue(CopyOf(c));
            return s;
        }

        /// What the hero brings back from death: level, XP and open powers. The rest stays as it was at the anchor.
        public void KeepHero(int level, int xp, int life)
        {
            level = Math.Max(1, Math.Min(Rules.MaxLevel, level));
            Setup.HeroLevel = level; Setup.HeroXp = xp; Setup.Life = life;
            Player.HeroLevel = level; Player.HeroXp = xp;
            UpdateHero();
        }

        public ulong StateHash()
        {
            ulong h = 14695981039346656037UL;
            void I(int v) { h = (h ^ (uint)v) * 1099511628211UL; }
            void F(float v) { I(BitConverter.SingleToInt32Bits(v)); }
            void P(V2 v) { F(v.X); F(v.Z); }
            void T(bool v) { I(v ? 1 : 0); }

            I(tick); I((int)random); I((int)Result); I(serial); I(unitCursor); I(buildingCursor); I(hallId); I(totemId);
            I(WaveStart); I(NextWave); I(ClockShift); T(hornBlown); T(wave4Beaten); F(healLeft); P(healPos); F(avatarLeft); I(Ground.Version);
            I((int)Setup.Gift); I(Setup.Life);
            I(Player.Food); I(Player.Wood); I(Player.Gold); I(Player.Population); I(Player.PopulationCap); I(Player.Age); F(Player.AgeProgress);
            I(Player.HeroLevel); I(Player.HeroXp);
            for (int i = 0; i < 3; i++) { F(Player.CooldownLeft[i]); F(Player.CooldownFull[i]); T(Player.PowerUnlocked[i]); }
            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i];
                int s = u.Id & (SlotBits - 1);
                ref UnitMind m = ref M[s];
                I(u.Id); I((int)u.Kind); I((int)u.Team); P(u.Pos); F(u.FacingDeg); F(u.Hp); F(u.MaxHp); I((int)u.Activity); I(u.TargetId);
                I((int)u.CarryKind); I(u.CarryAmount); T(u.Reborn);
                I((int)m.Job); I((int)m.SavedJob); I((int)m.Working); I(m.Target); I(m.SavedTarget); I(m.EndTarget); P(m.Goal); P(m.GroupGoal); P(m.Offset); P(m.Post);
                I(m.PathCount); I(m.PathIndex); I(m.Enemy); I(m.LastHitBy); I(m.LastHitTick);
                F(m.Cooldown); F(m.Stun); F(m.Landing); F(m.NoLift); F(m.Dying); F(m.Load); F(m.Stuck); P(m.Place); P(m.PushStep); I(m.PushSteps);
                I(m.Wave); I(m.Stage); I((int)m.Way); P(m.Want); P(m.Next); P(m.NextGoal); I(m.WantCell); I(m.NextLeft);
                I((m.Loop ? 1 : 0) | (m.FreePop ? 2 : 0) | (m.Delivering ? 4 : 0) | (m.Wants ? 8 : 0) | (m.Hungry ? 16 : 0) | (m.PushWet ? 32 : 0) | (m.WillRise ? 64 : 0)
                    | (m.Moved ? 128 : 0));
                for (int k = 0; k < m.PathCount; k++) P(paths[s * Rules.MaxPath + k]);
            }
            for (int i = 0; i < buildings.Count; i++)
            {
                var b = buildings[i];
                int s = (b.Id & (SlotBits - 1)) - FirstBuilding;
                ref BuildingMind m = ref BM[s];
                I(b.Id); I((int)b.Kind); P(b.Pos); I(b.QuarterTurns); F(b.Hp); F(b.MaxHp); F(b.BuildProgress); P(b.Rally); F(b.TrainProgress);
                I(m.Queue); I(m.Worker); I(m.RallyNode); F(m.TrainLeft); F(m.ArrowLeft);
                for (int k = 0; k < m.Queue; k++) I((int)queues[s * Rules.MaxQueue + k]);
            }
            for (int i = 0; i < nodeCount; i++) I(Nd[i].Amount);
            for (int i = 0; i < shotCount; i++) { I(shots[i].Target); I(shots[i].From); F(shots[i].Left); F(shots[i].Damage); }
            for (int i = 0; i < stoneCount; i++) { F(stones[i].Left); P(stones[i].Pos); }
            I(commands.Count);
            return h;
        }

        public int CostOf(UnitKind kind, ResourceKind resource) => Rules.CostOf(kind, resource);
        public int CostOf(BuildingKind kind, ResourceKind resource) => Rules.CostOf(kind, resource);

        /// The land with the buildings, people and trees of this match.
        sealed class SimMap : IValleyMap
        {
            readonly Sim sim;
            public SimMap(Sim sim) { this.sim = sim; }
            public float HeightAt(float x, float z) => sim.Ground.Land.HeightAt(x, z);
            public bool IsWater(V2 p) => sim.Ground.Land.IsWater(p);
            public bool Walkable(V2 p) => sim.Ground.Open(p);
            public bool CanPlace(BuildingKind kind, V2 p, int quarterTurns) => sim.CanPlace(kind, p, quarterTurns);
        }
    }
}
