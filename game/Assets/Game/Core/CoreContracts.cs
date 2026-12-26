// Assets/Game/Core/CoreContracts.cs  (assembly CM.Core, no UnityEngine, C# 9)
// Left out by decision of the lead: DeathRule. Return by Death is always on.
using System;
using System.Collections.Generic;

namespace CM.Core
{
    public enum Team { Neutral = 0, Player = 1, Enemy = 2 }
    public enum Race { Hearthfolk = 0, Liraen = 1, Dorrim = 2, Gorrak = 3 }
    public enum ResourceKind { None = 0, Food = 1, Wood = 2, Gold = 3 }
    public enum UnitKind { Villager = 0, Swordsman = 1, Spearman = 2, Archer = 3, Rider = 4, Avatar = 5,
                           Skrit = 20, Slinger = 21, GorrakWarrior = 22, FangRider = 23, Troll = 24 }
    public enum BuildingKind { Hall = 0, House = 1, Storehouse = 2, Farm = 3, Barracks = 4, ArcheryRange = 5,
                               Stable = 6, Watchtower = 7, WarTotem = 20, EnemyHut = 21 }
    public enum PowerKind { Wind = 0, Heal = 1, Meteor = 2 }
    public enum GiftKind { None = 0, StormSovereign = 1, HandsOfPlenty = 2, LegionsCall = 3, DivineBulwark = 4,
                           AvatarOfWar = 5, ChronoVeil = 6, OathOfRebirth = 7 }
    public enum MatchResult { Running = 0, Won = 1, Lost = 2 }
    public enum Activity { Idle = 0, Walk = 1, Gather = 2, Carry = 3, Build = 4, Attack = 5, Held = 6, Stunned = 7, Dying = 8 }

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
        public string ValleyId = "hearthmere";
        public Race Race = Race.Hearthfolk;
        public GiftKind Gift = GiftKind.None;
        public int Seed = 7;
        public int HeroLevel = 1;      // kept between lives
        public int HeroXp = 0;
        public int Life = 1;           // 1 = first life inside the game
        public bool WavesWaitForTutorial = true;
    }

    public enum CommandType { Move, AttackMove, Path, WorkAt, Build, Train, CancelTrain, AdvanceAge, Lift, Drop,
                              CastWind, CastHeal, CastMeteor, Stop, SetRally, TutorialDone }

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
    }

    public sealed class BuildingState
    {
        public int Id; public BuildingKind Kind; public Team Team;
        public V2 Pos; public int QuarterTurns;
        public float Hp, MaxHp, BuildProgress;   // 0..1, 1 = finished
        public UnitKind Training; public int QueueLength; public float TrainProgress;
        public V2 Rally;
    }

    public sealed class NodeState { public int Id; public ResourceKind Kind; public V2 Pos; public int Amount; }

    public sealed class TeamState
    {
        public int Food, Wood, Gold, Population, PopulationCap, Age = 1;
        public float AgeProgress;                // 0 = not researching
        public int HeroLevel = 1, HeroXp, HeroXpForNext;
        public readonly float[] CooldownLeft = new float[3];   // index = PowerKind
        public readonly float[] CooldownFull = new float[3];
        public readonly bool[] PowerUnlocked = new bool[3];
    }

    public enum SimEventType { UnitSpawned, UnitDied, UnitReborn, UnitHit, ProjectileFired, BuildingPlaced, BuildingDone,
                               BuildingDestroyed, AnchorSet, ResourceDelivered, AgeReached, LevelUp, PowerCast, WaveStarted, Refused, Won, Lost }
    public enum RefuseReason { None, NotEnoughFood, NotEnoughWood, NotEnoughGold, PopulationFull, Cooldown, Locked,
                               Blocked, WrongTarget, NeedsAge, TooCloseToEnemy }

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
