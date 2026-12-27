// All numbers of the game, and what commands and events mean. DESIGN.md sections 6, 7, 8.3 and 9.
//
// COMMANDS (everything not listed is as the name says)
//   ids           units, buildings and resource nodes share one number range, so Target can be any of them. An id is never used
//                 twice in a match. Always look things up by id: the state objects themselves are used again for new units.
//   Move          walks and does not start fights. AttackMove and Path fight what they meet and then go on.
//   Path          Target != 0: the order at the end of the line is WorkAt(Target). Loop = patrol. At most 32 points.
//   WorkAt        villager: gather, farm, build, repair, bring goods home, attack. Soldier: attack.
//   Build         Point is snapped with Rules.Snap. Units = the builders, may be empty. Paid when it is placed.
//   Train         Target = building, 0 = the best building for this unit. Paid at once. CancelTrain takes the last one back.
//   Lift          the unit stays in Units with Activity.Held and its old Pos. Nobody can hit it.
//   Drop          Target = what it was dropped on. With Target 0 a villager takes the thing that lies at Point.
//                 A refused drop puts the unit back where it was lifted; villagers go on working.
//   CastWind      Point = tip of the cone, Direction = where it blows.
//   CastHeal      starts 4 s of healing at Point. More CastHeal commands while it runs only move the circle. Count = 0 ends it.
//   CastMeteor    lands Rules.MeteorDelay seconds later.
//   TutorialDone  starts the clock of the waves and sets anchor 1. Happens by itself after 150 s.
//
// EVENTS          A                    B                    Pos / Pos2            Value
//   UnitSpawned   unit                 UnitKind             where
//   UnitDied      unit                 UnitKind             where                 1 = it will rise again (Oath of Rebirth)
//   UnitReborn    unit                 UnitKind             where
//   UnitHit       unit or building     attacker, 0 = power  where                 damage
//   ProjectileFired  shooter           target               from / to             flight time in seconds
//   BuildingPlaced, BuildingDone, BuildingDestroyed         building, BuildingKind, where
//   AnchorSet     1, 2 or 3            life                                       call ISim.Copy() now
//   ResourceDelivered  unit            ResourceKind         where                 amount
//   AgeReached    age                  hall
//   LevelUp       new level
//   PowerCast     PowerKind            enemies hit          point / direction     wind: metres of the push, heal and meteor: seconds
//   WaveStarted   number               WaveWay              the crossing          seconds until the raiders set out. Comes once
//                                                                                 for a wave, 20 s before it: this is the horn.
//   Refused       CommandType          Units[0] or Target   where                 Reason says why
//   Won, Lost     building that fell                        where
//
// After Lost the simulation stands still. After Won it goes on: the raiders that are left run away.
using System;

namespace CM.Core
{
    public enum UnitClass { Worker, Foot, Spear, Ranged, Mounted, Giant, Hero, Siege, Support }
    /// How a building walks: never, after it has pulled out its roots (Liraen), or always (on the back of a beast, Gorrak).
    public enum BuildingWalk { Never, Rooted, Always }
    public struct AgeRule { public int Food, Gold; public float Seconds; public string Name; }

    public struct UnitRule
    {
        public int Food, Wood, Gold, Pop, Xp, Age;
        public float Hp, Attack, Every, ArmourHit, ArmourShot, Range, Speed, TrainSeconds, Radius;
        public UnitClass Class;
        public BuildingKind From;
        public bool Trainable, Siege;            // Siege: double damage to buildings instead of half
        public int Stone;
    }

    public struct BuildingRule
    {
        public int Wood, Gold, Age, PopGives, Arrows, Xp;
        public float Hp, BuildSeconds, Size, ArrowDamage, ArrowRange;
        public bool Buildable, DropPoint;
        public int Food, Stone;
        public BuildingRole Role;
        public BuildingWalk Walk; public float WalkSpeed, RootSeconds;
    }

    public static partial class Rules
    {
        public const int UnitKinds = 48, BuildingKinds = 72;      // one more than the highest number
        public const float StepSeconds = 0.05f;
        public const int StepsPerSecond = 20;
        public const float MapSize = 256, CellSize = 2;
        public const int MaxUnits = 256, MaxBuildings = 128, MaxNodes = 512, MaxPath = 32, MaxQueue = 5;

        // economy (6.1)
        public const int StartFood = 200, StartWood = 200, StartGold = 100, StartVillagers = 3, StartSwordsmen = 2;
        public const int PopLimit = 60, Carry = 10, TreeWood = 100, BushFood = 125, GoldRock = 800;
        public const float GatherFarm = 0.32f, GatherBerries = 0.31f, GatherWood = 0.39f, GatherGold = 0.38f;
        public const float FindWorkRadius = 30;
        public const int MaxBuilders = 5;
        public const float HallRepairSeconds = 120;      // new: the Hall has no build time, so repairing it needs a number

        // ages (6.5)
        public const int BannerAgeFood = 500, LastAge = 2;
        public const float BannerAgeSeconds = 60;

        // fighting
        public const float SeeRadius = 14, RaidUnitRadius = 10, RaidBuildingRadius = 10, ChaseRadius = 20;
        public const float HighGround = 3, HighGroundBonus = 1.25f, BuildingDamage = 0.5f;
        public const float ArrowSpeed = 28, ArrowEvery = 2;
        public const float DyingSeconds = 1.5f, RiseSeconds = 3, RiseHealth = 0.5f;

        // the hero (6.6)
        static readonly int[] LevelXp = { 0, 0, 40, 120, 230, 450 };     // index = level
        public const int MaxLevel = 5;
        public const float WindRange = 14, WindHalfAngle = 30, WindPush = 8, WindPushSeconds = 0.4f, WindDamage = 5,
                           WindStun = 1, WindWaterDamage = 40, WindTroll = 0.25f, WindCooldown = 8;
        public const float HealRadius = 6, HealPerSecond = 10, HealSeconds = 4, HealCooldown = 20;
        public const float MeteorRadius = 6, MeteorDelay = 1.2f, MeteorCentre = 80, MeteorEdge = 30, MeteorBuilding = 120, MeteorCooldown = 60;

        // picking people up (6.7)
        public const float LandingSeconds = 0.5f, NoLiftSeconds = 1, NoDropNearEnemy = 25;

        // gifts (7)
        public const float StormCooldown = 1f / 3, StormPush = 2, PlentyGather = 2, BulwarkHealth = 3, BulwarkHallArrows = 3, ChronoSpeed = 0.65f;
        public const int LegionSwordsmen = 8, LegionArchers = 4;          // in total, not on top of the two from the start
        public const float AvatarReturnSeconds = 60, AvatarReach = 2.6f;
        public const int AvatarTargets = 3;

        // waves (9)
        public const float TutorialLimit = 150, HornBefore = 20, GuardRadius = 30;

        static readonly UnitRule[] unitRules = MakeUnits();
        static readonly BuildingRule[] buildingRules = MakeBuildings();

        public static ref readonly UnitRule Of(UnitKind kind) => ref unitRules[(int)kind];
        public static ref readonly BuildingRule Of(BuildingKind kind) => ref buildingRules[(int)kind];
        public static bool Exists(UnitKind kind) => (uint)kind < (uint)unitRules.Length && unitRules[(int)kind].Hp > 0;
        public static bool Exists(BuildingKind kind) => (uint)kind < (uint)buildingRules.Length && buildingRules[(int)kind].Hp > 0;

        static UnitRule[] MakeUnits()
        {
            var r = new UnitRule[UnitKinds];
            void Own(UnitKind k, int food, int wood, int gold, float hp, float attack, float every, float hit, float shot, float range,
                     float speed, float train, int pop, UnitClass c, float radius, BuildingKind from, int age) =>
                r[(int)k] = new UnitRule { Food = food, Wood = wood, Gold = gold, Hp = hp, Attack = attack, Every = every, ArmourHit = hit, ArmourShot = shot,
                    Range = range, Speed = speed, TrainSeconds = train, Pop = pop, Class = c, Radius = radius, From = from, Age = age, Trainable = k != UnitKind.Avatar };
            void Raider(UnitKind k, float hp, float attack, float every, float hit, float shot, float range, float speed, UnitClass c, float radius, int xp) =>
                r[(int)k] = new UnitRule { Hp = hp, Attack = attack, Every = every, ArmourHit = hit, ArmourShot = shot, Range = range, Speed = speed, Class = c,
                    Radius = radius, Xp = xp, Age = 1 };

            //                       F   W   G   HP  att every hit shot range speed train pop
            Own(UnitKind.Villager,  50,  0,  0,  25,  3, 2.0f, 0, 0,  0, 3.0f, 25, 1, UnitClass.Worker,  0.6f, BuildingKind.Hall, 1);
            Own(UnitKind.Swordsman, 50,  0, 20,  40,  4, 2.0f, 0, 1,  0, 3.2f, 21, 1, UnitClass.Foot,    0.6f, BuildingKind.Barracks, 1);
            Own(UnitKind.Spearman,  35, 25,  0,  45,  3, 3.0f, 0, 0,  0, 3.4f, 22, 1, UnitClass.Spear,   0.6f, BuildingKind.Barracks, 2);
            Own(UnitKind.Archer,     0, 25, 45,  30,  4, 2.0f, 0, 0, 16, 3.2f, 30, 1, UnitClass.Ranged,  0.6f, BuildingKind.ArcheryRange, 2);
            Own(UnitKind.Rider,     80,  0,  0,  45,  3, 2.0f, 0, 2,  0, 6.0f, 30, 1, UnitClass.Mounted, 1.0f, BuildingKind.Stable, 2);
            Own(UnitKind.Avatar,     0,  0,  0, 200, 12, 1.5f, 2, 2,  0, 3.4f,  0, 0, UnitClass.Hero,    0.8f, BuildingKind.Hall, 1);
            Raider(UnitKind.Skrit,          25,  3, 1.6f, 0, 0,  0, 3.6f, UnitClass.Foot,    0.6f,  5);
            Raider(UnitKind.Slinger,        22,  3, 2.2f, 0, 0, 14, 3.4f, UnitClass.Ranged,  0.6f,  8);
            Raider(UnitKind.GorrakWarrior,  55,  6, 2.0f, 1, 1,  0, 2.8f, UnitClass.Foot,    0.6f, 12);
            Raider(UnitKind.FangRider,      50,  5, 1.8f, 0, 1,  0, 5.5f, UnitClass.Mounted, 1.0f, 15);
            Raider(UnitKind.Troll,         350, 25, 3.0f, 2, 3,  0, 1.8f, UnitClass.Giant,   1.8f, 60);
            r[(int)UnitKind.Troll].Siege = true;
            OtherPeoples(r);
            return r;
        }

        static BuildingRule[] MakeBuildings()
        {
            var r = new BuildingRule[BuildingKinds];
            r[(int)BuildingKind.Hall] = new BuildingRule { Hp = 2400, Size = 12, Age = 1, PopGives = 10, DropPoint = true, Arrows = 3, ArrowDamage = 4, ArrowRange = 18 };
            r[(int)BuildingKind.House] = new BuildingRule { Wood = 30, Hp = 550, BuildSeconds = 25, Size = 6, Age = 1, PopGives = 5, Buildable = true };
            r[(int)BuildingKind.Storehouse] = new BuildingRule { Wood = 60, Hp = 600, BuildSeconds = 30, Size = 6, Age = 1, DropPoint = true, Buildable = true };
            r[(int)BuildingKind.Farm] = new BuildingRule { Wood = 60, Hp = 300, BuildSeconds = 15, Size = 8, Age = 1, Buildable = true };
            r[(int)BuildingKind.Barracks] = new BuildingRule { Wood = 120, Hp = 1200, BuildSeconds = 45, Size = 10, Age = 1, Buildable = true };
            r[(int)BuildingKind.ArcheryRange] = new BuildingRule { Wood = 120, Hp = 1100, BuildSeconds = 45, Size = 10, Age = 2, Buildable = true };
            r[(int)BuildingKind.Stable] = new BuildingRule { Wood = 120, Hp = 1100, BuildSeconds = 45, Size = 10, Age = 2, Buildable = true };
            r[(int)BuildingKind.Watchtower] = new BuildingRule { Wood = 75, Gold = 50, Hp = 800, BuildSeconds = 40, Size = 4, Age = 2, Arrows = 1, ArrowDamage = 6, ArrowRange = 24, Buildable = true };
            r[(int)BuildingKind.WarTotem] = new BuildingRule { Hp = 1200, Size = 6, Age = 1 };
            r[(int)BuildingKind.EnemyHut] = new BuildingRule { Hp = 400, Size = 6, Age = 1, Xp = 30 };
            OtherPeoples(r);
            foreach (var b in Peoples.Buildings) r[(int)b.Kind].Role = b.Role;
            return r;
        }

        /// Total XP at which this level begins. 0 for a level above the last one.
        public static int XpForLevel(int level) => level >= 1 && level <= MaxLevel ? LevelXp[level] : 0;
        public static int LevelForXp(int xp) { int l = 1; while (l < MaxLevel && xp >= LevelXp[l + 1]) l++; return l; }
        public static int LevelOf(PowerKind power) => power == PowerKind.Wind ? 1 : power == PowerKind.Heal ? 2 : 3;
        public static float PowerEffect(int level) => level >= 5 ? 1.3f : level == 4 ? 1.15f : 1f;
        public static float AvatarHp(int level) => 150 + 50 * level;
        public static float AvatarAttack(int level) => 8 + 4 * level;

        public static float CooldownOf(PowerKind power, GiftKind gift)
        {
            if (power == PowerKind.Heal) return HealCooldown;
            if (power == PowerKind.Meteor) return MeteorCooldown;
            return gift == GiftKind.StormSovereign ? WindCooldown * StormCooldown : WindCooldown;
        }

        public static int CostOf(UnitKind kind, ResourceKind resource)
        {
            if (!Exists(kind)) return 0;
            ref readonly var r = ref Of(kind);
            return resource == ResourceKind.Food ? r.Food : resource == ResourceKind.Wood ? r.Wood : resource == ResourceKind.Gold ? r.Gold : resource == ResourceKind.Stone ? r.Stone : 0;
        }

        public static int CostOf(BuildingKind kind, ResourceKind resource)
        {
            if (!Exists(kind)) return 0;
            ref readonly var r = ref Of(kind);
            return resource == ResourceKind.Food ? r.Food : resource == ResourceKind.Wood ? r.Wood : resource == ResourceKind.Gold ? r.Gold : resource == ResourceKind.Stone ? r.Stone : 0;
        }

        public static float AttackBonus(UnitKind attacker, UnitKind target)
        {
            UnitClass c = Of(target).Class, own = Of(attacker).Class;
            if (attacker < UnitKind.Skrit || attacker > UnitKind.Troll)      // the raiders of the first valley have no bonus
            {
                if (own == UnitClass.Spear && c == UnitClass.Mounted) return 15;
                if (own == UnitClass.Ranged && c == UnitClass.Spear) return 3;
                if (own == UnitClass.Mounted && c == UnitClass.Ranged) return 3;
            }
            return 0;
        }

        /// Where a building stands when it is placed at p: its walls lie on the 2 m grid. Use it for the ghost in the hand too.
        public static V2 Snap(BuildingKind kind, V2 p)
        {
            bool odd = ((int)Math.Round(Of(kind).Size / CellSize) & 1) == 1;
            float S(float v) => odd ? (float)Math.Floor(v / CellSize) * CellSize + 1 : (float)Math.Floor(v / CellSize + 0.5f) * CellSize;
            return new V2(S(p.X), S(p.Z));
        }
    }
}
