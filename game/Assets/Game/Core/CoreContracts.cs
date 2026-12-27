// Assets/Game/Core/CoreContracts.cs  (assembly CM.Core, no UnityEngine, C# 9)
// Left out by decision of the lead: DeathRule. Return by Death is always on.
// Second build: four peoples, missions, special actions. What each command and event means stands in Rules.cs (first build) and in
// docs/CONTRACTS_2.md (second build). Missions: MissionContracts.cs. Peoples: Peoples.cs. Saving: StateArchive.cs, SimSave.cs.
// Numbers of enum values never change and are never used twice: they stand in save files.
using System;
using System.Collections.Generic;

namespace CM.Core
{
    public enum Team { Neutral = 0, Player = 1, Enemy = 2 }
    public enum Race { Hearthfolk = 0, Liraen = 1, Dorrim = 2, Gorrak = 3 }
    public enum ResourceKind { None = 0, Food = 1, Wood = 2, Gold = 3, Stone = 4 }      // Stone: from age 3, for walls and siege
    public enum UnitKind
    {
        // Hearthfolk. The Avatar (gift 5) belongs to every people
        Villager = 0, Swordsman = 1, Spearman = 2, Archer = 3, Rider = 4, Avatar = 5, Knight = 6, Ram = 7, Trebuchet = 8, TradeCart = 9, Bannerlord = 10,
        // Gorrak. 20 to 24 are the raiders of the first valley
        Skrit = 20, Slinger = 21, GorrakWarrior = 22, FangRider = 23, Troll = 24, Herder = 25, Drummer = 26, RockThrower = 27, HerdBeast = 28, Thunderhorn = 29,
        // Liraen
        Grower = 30, Bladedancer = 31, Thornspear = 32, Longbow = 33, StagRider = 34, WalkingTree = 35, RootRam = 36, ElderTree = 37,
        // Dorrim
        Miner = 40, Axeguard = 41, Pikeguard = 42, Bolter = 43, BoarRider = 44, StoneCaster = 45, OreCart = 46, StoneGiant = 47
    }

    public enum BuildingKind
    {
        // Hearthfolk
        Hall = 0, House = 1, Storehouse = 2, Farm = 3, Barracks = 4, ArcheryRange = 5, Stable = 6, Watchtower = 7,
        Wall = 8, Gate = 9, SiegeWorkshop = 10, Market = 11, Everbanner = 12,
        // Gorrak. 20 and 21 are the enemy camp of the first valley
        WarTotem = 20, EnemyHut = 21,
        BeastHall = 22, BeastHut = 23, BeastStore = 24, HerdPen = 25, WarPit = 26, SlingPit = 27, FangDen = 28, SkullTower = 29,
        SpikeWall = 30, SpikeGate = 31, DrumYard = 32, SkyTotem = 33,
        // Liraen
        HeartTree = 40, Nest = 41, RootStore = 42, Grove = 43, BladeGlade = 44, BowTree = 45, StagGlade = 46, ThornTower = 47,
        ThornWall = 48, ThornGate = 49, ElderCircle = 50, MotherTree = 51,
        // Dorrim
        StoneHall = 60, Burrow = 61, Depot = 62, FoodCellar = 63, AxeHall = 64, BoltWorks = 65, BoarYard = 66, StoneTower = 67,
        StoneWall = 68, StoneGate = 69, SiegeForge = 70, DeepCrown = 71
    }

    /// Hearth Age, Banner Age, Stone Crown Age, Everbanner Age.
    public static class Ages { public const int Hearth = 1, Banner = 2, StoneCrown = 3, Everbanner = 4; }

    public enum PowerKind { Wind = 0, Heal = 1, Meteor = 2 }
    public enum GiftKind { None = 0, StormSovereign = 1, HandsOfPlenty = 2, LegionsCall = 3, DivineBulwark = 4,
                           AvatarOfWar = 5, ChronoVeil = 6, OathOfRebirth = 7 }
    public enum MatchResult { Running = 0, Won = 1, Lost = 2 }
    /// At most 15: the shader of the units has 4 bits for it.
    public enum Activity { Idle = 0, Walk = 1, Gather = 2, Carry = 3, Build = 4, Attack = 5, Held = 6, Stunned = 7, Dying = 8,
                           Thrown = 9, Cheer = 10, Hide = 11 }
    /// Fixed = stands. Rising and Settling: it pulls its roots out or puts them down. Walking = on its way to MoveGoal.
    public enum BuildingMotion { Fixed = 0, Rising = 1, Walking = 2, Settling = 3 }
    public enum WeatherKind { Clear = 0, Rain = 1, Snow = 2, Storm = 3, Fog = 4, Ash = 5 }

    /// Ground position in metres. X = east, Z = north. The play area is 0..256 on both axes.
    public readonly struct V2
    {
        public readonly float X, Z;
        public V2(float x, float z) { X = x; Z = z; }
        public static V2 operator +(V2 a, V2 b) => new V2(a.X + b.X, a.Z + b.Z);
        public static V2 operator -(V2 a, V2 b) => new V2(a.X - b.X, a.Z - b.Z);
        public static V2 operator *(V2 a, float k) => new V2(a.X * k, a.Z * k);
        public float Length => (float)Math.Sqrt(X * X + Z * Z);
    }

    public sealed class MatchSetup
    {
        public string MissionId = "hearth.1";      // MissionBook. An unknown id is an error
        public string ValleyId = "";               // empty = the valley of the mission. The simulation fills it in
        public Race Race = Race.Hearthfolk;
        public GiftKind Gift = GiftKind.None;
        public int Seed = 7;
        public int HeroLevel = 1;      // kept between lives
        public int HeroXp = 0;
        public int Life = 1;           // 1 = first life inside the game
        public bool WavesWaitForTutorial = true;
    }

    public enum CommandType { Move, AttackMove, Path, WorkAt, Build, Train, CancelTrain, AdvanceAge, Lift, Drop,
                              CastWind, CastHeal, CastMeteor, Stop, SetRally, TutorialDone,
                              // second build, docs/CONTRACTS_2.md section 4
                              RaiseBanner, PlantTree, WakeTree, MoveBuilding, SettleBuilding, DigTunnel, UsePassage,
                              PrepareBuilding, StampBuilding, ThrowUnits, BuildWall, ToggleGate, MissionAct }

    /// Every player action becomes one Command. Hands, controllers, mouse, tests and the bot all use this and nothing else.
    public sealed class Command
    {
        public CommandType Type;
        public int[] Units = Array.Empty<int>();
        public int Target;                       // unit, building or resource node id
        public V2 Point;                         // target point, cast origin or build position
        public V2 Direction;                     // wind only, unit length
        public V2[] Path = Array.Empty<V2>();
        public bool Loop;                        // closed path = patrol
        public UnitKind Unit;
        public BuildingKind Building;
        public int QuarterTurns;
        public int Count = 1;
    }

    public sealed class UnitState
    {
        public int Id; public UnitKind Kind; public Team Team;
        public V2 Pos; public float FacingDeg;   // 0 = north, 90 = east
        public float Hp, MaxHp;
        public Activity Activity; public int TargetId;
        public ResourceKind CarryKind; public int CarryAmount;
        public bool Reborn;                      // Oath of Rebirth already used
        public bool Hidden;                      // in a forest, the other side does not see it. Own hidden units are drawn half clear
        public bool Below;                       // on its way through a passage: not drawn, nobody can hit it
        public float Height;                     // metres above the ground while it is Thrown, otherwise 0
    }

    public sealed class BuildingState
    {
        public int Id; public BuildingKind Kind; public Team Team;
        public V2 Pos; public int QuarterTurns;
        public float Hp, MaxHp, BuildProgress;   // 0..1, 1 = finished
        public UnitKind Training; public int QueueLength; public float TrainProgress;
        public V2 Rally;
        public BuildingMotion Motion; public V2 MoveGoal; public float MoveProgress;     // 0..1 of Rising and Settling
        public float FacingDeg;                  // only for buildings that walk; the others use QuarterTurns
        public bool GateOpen;
    }

    /// A way under the ground: a tunnel of the Dorrim or a cave of the land. Whoever goes in at one end comes out at the other.
    public sealed class PassageState
    {
        public int Id; public Team Team;         // Neutral = everybody may use it
        public V2 A, B; public float Progress;   // 1 = open
        public int Inside;                       // how many are on their way
    }

    public sealed class NodeState { public int Id; public ResourceKind Kind; public V2 Pos; public int Amount; }

    public sealed class TeamState
    {
        public int Food, Wood, Gold, Population, PopulationCap, Age = 1, Stone;
        public float AgeProgress;                // 0 = not researching
        public int HeroLevel = 1, HeroXp, HeroXpForNext;
        public readonly float[] CooldownLeft = new float[3];   // index = PowerKind
        public readonly float[] CooldownFull = new float[3];
        public readonly bool[] PowerUnlocked = new bool[3];
        public bool BannerUp; public V2 Banner;                          // Hearthfolk: the banner in the hand of the hero
        public bool Preparing; public BuildingKind Prepared; public float PrepareProgress;   // Dorrim: 1 = ready to be stamped into the ground
    }

    public enum SimEventType { UnitSpawned, UnitDied, UnitReborn, UnitHit, ProjectileFired, BuildingPlaced, BuildingDone,
                               BuildingDestroyed, AnchorSet, ResourceDelivered, AgeReached, LevelUp, PowerCast, WaveStarted, Refused, Won, Lost,
                               // second build, docs/CONTRACTS_2.md section 5
                               Hint, GoalChanged, TreePlanted, TreeWoke, BuildingRose, BuildingSettled, PassageOpened, PassageUsed, BuildingStamped,
                               UnitsThrown, UnitLanded, BannerRaised, GateMoved, WeatherChanged, UnitLeft, MissionSign }
    public enum RefuseReason { None, NotEnoughFood, NotEnoughWood, NotEnoughGold, PopulationFull, Cooldown, Locked,
                               Blocked, WrongTarget, NeedsAge, TooCloseToEnemy,
                               NotEnoughStone, NotThisPeople, NotReady }

    public struct SimEvent
    {
        public SimEventType Type; public int A, B; public V2 Pos, Pos2; public float Value; public RefuseReason Reason;
    }

    public interface IValleyMap
    {
        float HeightAt(float x, float z);        // metres, also valid outside 0..256 (the land goes on to the horizon)
        bool Walkable(V2 p);
        bool IsWater(V2 p);
        bool CanPlace(BuildingKind kind, V2 p, int quarterTurns);
    }

    public interface ISim
    {
        MatchSetup Setup { get; }
        int Tick { get; }
        float Time { get; }                      // seconds
        MatchResult Result { get; }
        TeamState Player { get; }
        IReadOnlyList<UnitState> Units { get; }
        IReadOnlyList<BuildingState> Buildings { get; }
        IReadOnlyList<NodeState> Nodes { get; }
        IValleyMap Map { get; }
        MissionData Mission { get; }
        IReadOnlyList<GoalState> Goals { get; }  // same order as Mission.Goals
        IReadOnlyList<PassageState> Passages { get; }
        WeatherKind Weather { get; }
        float WeatherAmount { get; }             // 0..1
        float Hour { get; }                      // 0 = sunrise, 1 = morning, 2 = midday, 3 = evening, 4 = night
        V2 Heart { get; }                        // where the Hall stands now (it may walk). Without a Hall: Mission.Home
        void Enqueue(Command command);
        void Step();                             // advances exactly 0.05 s
        void DrainEvents(List<SimEvent> into);
        int CostOf(UnitKind kind, ResourceKind resource);
        int CostOf(BuildingKind kind, ResourceKind resource);
        ulong StateHash();                       // same setup + same commands = same hash
        ISim Copy();                             // full, independent copy: the anchors of Return by Death
        void KeepHero(int level, int xp, int life);   // called on the copy after a return
    }
}
