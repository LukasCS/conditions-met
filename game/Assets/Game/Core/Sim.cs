// The simulation: state, one step, copy and hash. Plain C#, 20 steps per second, no clock, no memory made during a step.
// DESIGN.md sections 6, 7, 8.3, 9 and 15.6. The other parts are in Sim.*.cs. EVERY NEW FIELD needs a line in Sim.State.cs (copy, save, hash).
using System;
using System.Collections.Generic;

namespace CM.Core
{
    /// Follow = with the banner, Haul = a cart on its way, Graze = a herd beast at its pen.
    internal enum Job : byte { None, Move, AttackMove, Path, Attack, Gather, Build, Deliver, Flee, Raid, Guard, RunAway, March, Leave, Follow, Haul, Graze }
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
        public int Passage; public bool PassageBack; public float PassageLeft;      // on its way under the ground: id, from B to A, seconds
        public int PassageFrom;                         // Passage is a building: the building where it goes in
        public int LastFight, Blocker;                  // step + 1 of its last blow or wound; the piece of wall that stands between it and its target
        public float NoThrow, Glad;                     // Gorrak: seconds until it can be thrown again, and seconds of joy after a flight
        public bool Fast;                               // hears the drums
    }

    internal struct BuildingMind
    {
        public bool Used;
        public int Queue, Worker, RallyNode;
        public float TrainLeft, ArrowLeft;
        public int Builders;
        public bool HeldOpen;                           // a gate that the player holds open
        public bool OnWay; public V2 Way;               // a building that walks: the point it goes to now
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
        readonly MissionData mission;
        readonly MissionLogic logic;                            // has no fields, see MissionLogic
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
        WeatherKind weather; float weatherAmount, hour = 1;
        readonly int[] numbers = new int[64]; readonly float[] values = new float[64];      // the memory of the mission
        readonly int[] startedIds;                              // MissionData.Buildings -> id
        readonly List<GoalState> goals = new List<GoalState>();
        readonly List<PassageState> passages = new List<PassageState>();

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
        public MissionData Mission => mission;
        public IReadOnlyList<GoalState> Goals => goals;
        public IReadOnlyList<PassageState> Passages => passages;
        public WeatherKind Weather => weather;
        public float WeatherAmount => weatherAmount;
        public float Hour => hour;
        public V2 Heart { get { int b = BuildingSlot(hallId); return b >= 0 ? B[b].Pos : mission.Home; } }

        // ---------------------------------------------------------------- start

        Sim(MissionData mission, ValleyMap land)
        {
            this.mission = mission;
            logic = mission.Logic?.Invoke();
            startedIds = new int[mission.Buildings.Length];
            for (int i = 0; i < mission.Goals.Length; i++) goals.Add(new GoalState { Shown = !mission.Goals[i].Secret });
            Ground = new Ground(land);
            valley = land.Data;
            map = new SimMap(this);
            for (int i = 0; i < U.Length; i++) U[i] = new UnitState();
            for (int i = 0; i < B.Length; i++) B[i] = new BuildingState();
            for (int i = 0; i < Nd.Length; i++) Nd[i] = new NodeState();
        }

        static string ValleyOf(MatchSetup s) => string.IsNullOrEmpty(s.ValleyId) ? MissionBook.Of(s.MissionId).ValleyId : s.ValleyId;

        public Sim(MatchSetup setup) : this(MissionBook.Of(setup.MissionId), ValleyData.MapOf(ValleyOf(setup)))
        {
            Setup = CopyOf(setup);
            Setup.ValleyId = valley.Id;
            random = (uint)setup.Seed * 2654435761u ^ 0x9E3779B9u;
            if (random == 0) random = 1;
            Player.Food = mission.Food >= 0 ? mission.Food : Rules.StartFood; Player.Wood = mission.Wood >= 0 ? mission.Wood : Rules.StartWood;
            Player.Gold = mission.Gold >= 0 ? mission.Gold : Rules.StartGold; Player.Stone = mission.Stone; Player.Age = mission.Age;
            weather = mission.Weather; weatherAmount = mission.WeatherAmount; hour = mission.Hour;
            Player.HeroLevel = Math.Max(1, Math.Min(Rules.MaxLevel, setup.HeroLevel));
            Player.HeroXp = Math.Max(setup.HeroXp, Rules.XpForLevel(Player.HeroLevel));
            UpdateHero();

            PlaceNodes();
            Race race = setup.Race;
            if (mission.HasHall)
            {
                hallId = AddBuilding(Peoples.Building(race, BuildingRole.Hall), Team.Player, mission.Home, 0, 1).Id;
                B[BuildingSlot(hallId)].Rally = mission.Rally;
            }
            for (int i = 0; i < mission.Buildings.Length; i++)
            {
                StartBuilding b = mission.Buildings[i];
                startedIds[i] = AddBuilding(b.Kind, b.Team, b.Pos, b.QuarterTurns, 1)?.Id ?? 0;
            }
            if (mission.WinBuilding >= 0) totemId = startedIds[mission.WinBuilding];
            foreach (StartPassage w in mission.Passages) OpenPassage(w.A, w.B, w.Team);

            UnitKind worker = Peoples.Unit(race, UnitRole.Worker), foot = Peoples.Unit(race, UnitRole.Foot), ranged = Peoples.Unit(race, UnitRole.Ranged);
            for (int i = 0; i < mission.Workers; i++) AddUnit(worker, Team.Player, new V2(mission.WorkersAt.X + i % 10 * 2.5f, mission.WorkersAt.Z - i / 10 * 2.5f));
            bool legion = setup.Gift == GiftKind.LegionsCall;
            int swords = legion ? Rules.LegionSwordsmen : mission.Soldiers, archers = legion ? Rules.LegionArchers : 0;
            for (int i = 0; i < swords + archers; i++)
            {
                int s = AddUnit(i < swords ? foot : ranged, Team.Player, new V2(mission.SoldiersAt.X + i / 4 * 2, mission.SoldiersAt.Z + i % 4 * 2));
                if (s >= 0) M[s].FreePop = i >= mission.Soldiers;
            }
            if (setup.Gift == GiftKind.AvatarOfWar) AddUnit(UnitKind.Avatar, Team.Player, mission.HeroAt);

            for (int i = 0; i < mission.Garrison.Length; i++)
            {
                double a = i * 2 * Math.PI / mission.Garrison.Length;
                int s = AddUnit(mission.Garrison[i], Team.Enemy, mission.GarrisonAt + new V2((float)Math.Cos(a) * 9, (float)Math.Sin(a) * 9));
                if (s >= 0) { M[s].Job = Job.Guard; M[s].GroupGoal = mission.GarrisonAt; }
            }
            foreach (StartUnit u in mission.Units)
                for (int i = 0, n = Math.Max(1, u.Count), row = (int)Math.Ceiling(Math.Sqrt(n)); i < n; i++)
                {
                    int s = AddUnit(u.Kind, u.Team, u.Pos + new V2((i % row - (row - 1) * 0.5f) * 1.8f, (i / row - (row - 1) * 0.5f) * 1.8f));
                    if (s >= 0 && u.Order != MissionOrder.None) Order(U[s].Id, u.Order, u.To.Length > 0 ? u.To : U[s].Pos);
                }
            CountPopulation();
            logic?.Begin(this);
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
            foreach (var g in valley.Stone) Add(ResourceKind.Stone, g, Rules.StoneRock);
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
            StepMission();
            StepWaves();
            StepSpecials();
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
            if (mission.HasHall && BuildingSlot(hallId) < 0) LoseAt(mission.Home, hallId);
            else if (totemId != 0 && BuildingSlot(totemId) < 0)
            {
                // A mission that is only data: its goals are this building.
                if (logic == null) for (int i = 0; i < goals.Count; i++) if (!mission.Goals[i].Optional) SetGoal(i, mission.Goals[i].Need);
                WinAt(mission.Buildings[mission.WinBuilding].Pos, totemId);
            }
        }

        void LoseAt(V2 pos, int what = 0) { if (Result != MatchResult.Running) return; Result = MatchResult.Lost; Emit(SimEventType.Lost, what, 0, pos); }

        void WinAt(V2 pos, int what = 0)
        {
            if (Result != MatchResult.Running) return;
            Result = MatchResult.Won;
            Emit(SimEventType.Won, what, 0, pos);
            for (int i = 0; i < M.Length; i++)
                if (M[i].Used && U[i].Team == Team.Enemy) { M[i].Job = Job.RunAway; M[i].Enemy = 0; M[i].Goal = mission.FleeTo; M[i].GroupGoal = M[i].Goal; }
        }

        // ---------------------------------------------------------------- events, chance, ids

        void Emit(SimEventType type, int a, int b, V2 pos, V2 pos2 = default, float value = 0, RefuseReason reason = RefuseReason.None)
        {
            if (events.Count >= EventLimit) events.RemoveRange(0, EventLimit / 4);     // nobody reads them: forget the oldest
            events.Add(new SimEvent { Type = type, A = a, B = b, Pos = pos, Pos2 = pos2, Value = value, Reason = reason });
            if (logic != null && !telling) { telling = true; logic.Event(this, events[events.Count - 1]); telling = false; }
        }

        bool telling;      // an event that the logic itself causes is not told to it again

        public void DrainEvents(List<SimEvent> into) { into.AddRange(events); events.Clear(); }

        float Random01() { random ^= random << 13; random ^= random >> 17; random ^= random << 5; return (random & 0xFFFFFF) / (float)0x1000000; }

        internal int UnitSlot(int id) { int s = id & (SlotBits - 1); return id > 0 && s < FirstBuilding && M[s].Used && U[s].Id == id ? s : -1; }
        internal int BuildingSlot(int id) { int s = (id & (SlotBits - 1)) - FirstBuilding; return id > 0 && s >= 0 && s < B.Length && BM[s].Used && B[s].Id == id ? s : -1; }
        internal int NodeSlot(int id) { int s = (id & (SlotBits - 1)) - FirstNode; return id > 0 && s >= 0 && s < nodeCount && Nd[s].Id == id ? s : -1; }

        bool Alive(int slot) => M[slot].Used && U[slot].Hp > 0;
        bool CanBeHit(int slot) => Alive(slot) && U[slot].Activity != Activity.Held && !U[slot].Below && U[slot].Height <= 0;
        static bool Worker(UnitKind kind) => Rules.Of(kind).Class == UnitClass.Worker;
        /// A farm where a worker works. Nobody works in a food cellar: carts bring the food.
        static bool IsFarm(BuildingKind kind) => Rules.Of(kind).Role == BuildingRole.Farm && kind != BuildingKind.FoodCellar;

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
            u.Hidden = u.Below = false; u.Height = 0;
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
            b.Motion = BuildingMotion.Fixed; b.MoveGoal = pos; b.MoveProgress = 0; b.FacingDeg = b.QuarterTurns * 90; b.GateOpen = false;
            float half = Rules.Of(kind).Size / 2 + 2;
            b.Rally = pos + (pos.X + pos.Z > 200 ? new V2(-half, -half) : new V2(half, half));
            BM[slot] = new BuildingMind { Used = true };
            buildings.Add(b);
            PutOnGround(slot, true);
            return b;
        }

        void RemoveBuilding(int slot)
        {
            if (Standing(slot)) PutOnGround(slot, false);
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

        // ---------------------------------------------------------------- copies: Sim.State.cs

        static MatchSetup CopyOf(MatchSetup s) => new MatchSetup { MissionId = s.MissionId, ValleyId = s.ValleyId, Race = s.Race, Gift = s.Gift, Seed = s.Seed, HeroLevel = s.HeroLevel,
            HeroXp = s.HeroXp, Life = s.Life, WavesWaitForTutorial = s.WavesWaitForTutorial };

        static Command CopyOf(Command c) => new Command { Type = c.Type, Units = c.Units == null || c.Units.Length == 0 ? Array.Empty<int>() : (int[])c.Units.Clone(),
            Target = c.Target, Point = c.Point, Direction = c.Direction, Path = c.Path == null || c.Path.Length == 0 ? Array.Empty<V2>() : (V2[])c.Path.Clone(),
            Loop = c.Loop, Unit = c.Unit, Building = c.Building, QuarterTurns = c.QuarterTurns, Count = c.Count };

        /// What the hero brings back from death: level, XP and open powers. The rest stays as it was at the anchor.
        public void KeepHero(int level, int xp, int life)
        {
            level = Math.Max(1, Math.Min(Rules.MaxLevel, level));
            Setup.HeroLevel = level; Setup.HeroXp = xp; Setup.Life = life;
            Player.HeroLevel = level; Player.HeroXp = xp;
            UpdateHero();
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
