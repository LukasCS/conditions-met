// Missions as data, and the small piece of code that a mission may have. Second build, package 20. Only the lead changes this file.
// The missions themselves stand in Core/Missions (assembly CM.Missions). hearth.1, the first valley, stands in ValleyData.cs.
using System;
using System.Collections.Generic;

namespace CM.Core
{
    // ---------------------------------------------------------------- what a mission is

    public struct StartUnit
    {
        public UnitKind Kind; public Team Team; public V2 Pos; public int Count;      // Count more than 1: a block of people around Pos
        public MissionOrder Order; public V2 To;          // To: where the order goes. Not given = its own place
    }

    public struct StartBuilding { public BuildingKind Kind; public Team Team; public V2 Pos; public int QuarterTurns; }

    public struct StartPassage { public V2 A, B; public Team Team; }

    /// What a unit that is not led by the player does by itself.
    public enum MissionOrder
    {
        None = 0,          // stands, defends itself
        Guard = 1,         // stays near its place, comes back to it
        Raid = 2,          // goes to the Hall of the player and breaks what is in its way
        March = 3,         // goes to a point and fights on the way
        Walk = 4,          // goes to a point and does not fight
        Attack = 5,        // one target
        Leave = 6          // goes to a point and is gone there (event UnitLeft)
    }

    public sealed class GoalData
    {
        public string TextId;            // MissionBook.Text
        public int Need = 1;             // how many: 40 villagers, 3 rings ... Shown as "12 of 40" when more than 1
        public bool Optional;            // not needed to win
        public bool Secret;              // not shown before it is done
    }

    public sealed class GoalState
    {
        public int Have; public bool Done, Failed, Shown = true;
    }

    /// One mission. Nothing here is changed during a match.
    public sealed class MissionData
    {
        public string Id;                        // "hearth.1", "hearth.2", "liraen.1" ... Peoples.MissionId(race, number)
        public string ValleyId;                  // the land: ValleyData
        public int Number = 1;                   // 1 or 2 in its campaign
        public Race Race, EnemyRace = Race.Gorrak;
        public string NameId = "", IntroId = ""; // texts: name of the mission, one or two sentences before it

        // the player at the start. Minus 1 = the normal number of Rules
        public int Food = -1, Wood = -1, Gold = -1, Stone = 0, Age = 1, LastAge = 2;
        public V2 Home;                          // where the view of the player begins, normally the Hall
        public bool HasHall = true;              // the Hall of his people stands at Home. When it falls, he dies
        public V2 Rally;
        public int Workers = 3, Soldiers = 2;    // Legion's Call: 8 and 4 instead of Soldiers. 0 soldiers and no Hall: the gift gives them all the same
        public V2 WorkersAt, SoldiersAt, HeroAt;

        // everything else that stands there
        public StartBuilding[] Buildings = Array.Empty<StartBuilding>();
        public StartUnit[] Units = Array.Empty<StartUnit>();
        public StartPassage[] Passages = Array.Empty<StartPassage>();

        // the enemy
        public int WinBuilding = -1;             // index in Buildings: when it falls the player has won. -1 = the logic decides
        public UnitKind[] Garrison = Array.Empty<UnitKind>();       // in a ring of 9 m around GarrisonAt
        public V2 GarrisonAt, WavesFrom, FleeTo = new V2(236, 244); // after the victory the enemies run to FleeTo
        public WaveInfo[] Waves = Array.Empty<WaveInfo>();          // the clock starts with TutorialDone or after Rules.TutorialLimit
        public float LaterEvery;                 // 0 = no waves after the last one of the table
        public int LaterWave;

        public GoalData[] Goals = Array.Empty<GoalData>();
        public string[] Hints = Array.Empty<string>();              // text ids. IMissionHost.Hint(index)
        public WeatherKind Weather = WeatherKind.Clear; public float WeatherAmount; public float Hour = 1;

        /// Makes the logic. Null = the mission has only its data (hearth.1).
        public Func<MissionLogic> Logic;
    }

    // ---------------------------------------------------------------- the code of a mission

    /// Rules that data cannot say. It has NO FIELDS OF ITS OWN: everything it remembers stands in host.Numbers and host.Values,
    /// because Return by Death copies it, the save file keeps it and the hash covers it. A test finds fields.
    public abstract class MissionLogic
    {
        /// Once, when everything of the data stands there.
        public virtual void Begin(IMissionHost host) { }
        /// Every step (20 in a second), before the units decide. Look at expensive things only every 10th or 20th step.
        public virtual void Step(IMissionHost host) { }
        /// Every event of the simulation, in the step in which it happens.
        public virtual void Event(IMissionHost host, in SimEvent e) { }
        /// Command MissionAct: something that only this mission knows. False = it is refused.
        public virtual bool Act(IMissionHost host, Command command) => false;
    }

    /// What the logic of a mission may do. The simulation implements it (Sim.Host.cs).
    public interface IMissionHost
    {
        ISim Sim { get; }
        int[] Numbers { get; }                   // 64, all 0 at the start
        float[] Values { get; }                  // 64
        float Random01();                        // the only chance allowed

        int Spawn(UnitKind kind, Team team, V2 pos);                       // id, 0 = no room
        int SpawnBuilding(BuildingKind kind, Team team, V2 pos, int quarterTurns = 0, float progress = 1);
        int OpenPassage(V2 a, V2 b, Team team);
        void Remove(int id);                                              // unit or building, without death and XP
        void GiveTo(int id, Team team);                                   // changes sides
        void Order(int unit, MissionOrder order, V2 point, int target = 0);
        void Damage(int id, float amount, int from = 0);
        UnitState Unit(int id);                                           // null = gone
        BuildingState Building(int id);
        int StartedBuilding(int index);                                   // id of MissionData.Buildings[index]
        int HallId { get; }

        void SetGoal(int index, int have, bool done = false, bool failed = false);   // done by itself when have reaches Need
        void ShowGoal(int index, bool shown);
        void Hint(int index);                                             // MissionData.Hints
        void Sign(int number, V2 pos, float value = 0);                   // event MissionSign: anything that only this mission shows
        void SetWeather(WeatherKind weather, float amount);
        void SetHour(float hour);
        void SetAnchor(int number);                                       // 1 to 3: a moment to return to
        void StartWaves();
        void Win(V2 pos);                                                 // also happens by itself when all needed goals are done
        void Lose(V2 pos);                                                // the hero dies here
    }

    // ---------------------------------------------------------------- where all missions are

    /// Implemented once in CM.Missions (class CM.Missions.MissionSet).
    public interface IMissionSet
    {
        IEnumerable<ValleyData> Valleys { get; }
        IEnumerable<MissionData> Missions { get; }
        /// Names, goals and hints. Null = unknown.
        string Text(string id);
    }

    public static class MissionBook
    {
        static readonly Dictionary<string, MissionData> missions = new Dictionary<string, MissionData>();
        static readonly Dictionary<string, ValleyData> valleys = new Dictionary<string, ValleyData>();
        static readonly List<MissionData> order = new List<MissionData>();
        static IMissionSet set;

        static MissionBook()
        {
            Add(ValleyData.FirstValley());
            Add(ValleyData.FirstMission());
            // CM.Missions uses CM.Core, so it can not be named here. Without it only the first valley exists.
            var type = Type.GetType("CM.Missions.MissionSet, CM.Missions");
            if (type != null) Use((IMissionSet)Activator.CreateInstance(type));
        }

        /// Takes in all missions of a set. The game does it by itself; a test may give its own.
        public static void Use(IMissionSet missionSet)
        {
            set = missionSet;
            foreach (var v in missionSet.Valleys) Add(v);
            foreach (var m in missionSet.Missions) Add(m);
        }

        /// A new valley or mission, or a new version of one, for tests.
        public static void Add(ValleyData valley) { valleys[valley.Id] = valley; ValleyData.Forget(valley.Id); }

        public static void Add(MissionData mission)
        {
            if (missions.TryGetValue(mission.Id, out var old)) order[order.IndexOf(old)] = mission; else order.Add(mission);
            missions[mission.Id] = mission;
        }

        /// In the order of the campaigns.
        public static IReadOnlyList<MissionData> All => order;
        public static bool Has(string missionId) => missionId != null && missions.ContainsKey(missionId);
        public static MissionData Of(string missionId) =>
            missionId != null && missions.TryGetValue(missionId, out var m) ? m : throw new ArgumentException("There is no mission with the id " + missionId);
        public static bool HasValley(string valleyId) => valleyId != null && valleys.ContainsKey(valleyId);
        public static ValleyData Valley(string valleyId) =>
            valleyId != null && valleys.TryGetValue(valleyId, out var v) ? v : throw new ArgumentException("There is no valley with the id " + valleyId);
        /// Name, goal or hint of a mission. Null = unknown.
        public static string Text(string id) => set?.Text(id);
    }

    // ---------------------------------------------------------------- automatic players

    /// Plays the side of the player with commands only. Call Think once before each Step.
    public interface IBot { void Think(ISim sim); }
}
