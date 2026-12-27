// Numbers of the second build: ages 3 and 4, walls, siege, and the three other peoples (DESIGN 11.1).
// The numbers of the first valley in Rules.cs stay as they are. How these numbers were found: the tables in Tests/Edit/Core/BalanceTests.cs.
//
// WHAT EACH PEOPLE DOES DIFFERENTLY (code: Sim.Specials.cs and Sim.Traits.cs)
//   Hearthfolk  farms, houses, and trade carts that bring gold from a market to the Hall: the longer the way, the more. Near the raised banner, near the
//               Bannerlord, and everywhere once the Everbanner stands, they take 10 % less damage. Whoever has nothing to do goes to the banner.
//   Liraen      never fell a tree: a grower takes wood from a living one, and it stays. A seed needs 90 s to grow (NodeState.Amount 10 to 100). A grove
//               gives more with trees around it. A full-grown tree can be pulled up and fights. Under trees nobody sees them, and their first
//               blow from there is stronger. Their buildings heal slowly and can walk; on the way they do not work.
//   Dorrim      good miners, poor woodcutters. Nobody works in a food cellar: ore carts bring the food up from there. A building is made ready in
//               the hand and stamped into the ground, near one that stands. All their buildings are joined by tunnels (UsePassage with a building).
//   Gorrak      take food, wood and gold from everything they beat. Herd beasts feed them without work and walk along. All their houses stand on
//               beasts and work while they walk. Thrown warriors hurt whoever they land on, and are glad for a while: they hit harder. Drums make them faster.
//   Wonders (age 4): Everbanner = the banner everywhere. Mother Tree = everything heals. Deep Crown = miners and carts bring more. Sky Totem = the drums everywhere.
using System;

namespace CM.Core
{
    public static partial class Rules
    {
        // new goods
        public const int StoneRock = 800;
        public const float GatherStone = 0.36f;

        // Hearthfolk
        public const float BannerRadius = 12, BannerArmour = 0.1f;      // so much less damage near the banner
        public const float BannerCall = 24, BannerLeash = 18;           // from so far they come to it, and so far they fight away from it
        public const float CartWait = 3, CartGoldPerMetre = 0.36f;      // seconds at each end of the way of a trade cart
        public const int CartGoldLeast = 5;

        // Liraen
        public const int SeedWood = 5;                                  // price of a seed
        public const float SeedGrowSeconds = 90;                        // ... until it is a tree to pull up
        public const int SeedSteps = 10;                                // it grows in so many steps
        public const float HideRadius = 4, SpotRadius = 3;              // so near to a tree they are hidden; so near an enemy sees them all the same
        public const float HideAgainSeconds = 4, AmbushDamage = 1.5f;   // after a fight; first blow out of hiding
        public const float GroveTree = 0.04f, GroveRadius = 9; public const int GroveTrees = 6;      // each tree near a grove gives so much more
        public const float RootSeconds = 6, RootWalkSpeed = 1.4f, LivingWallHeal = 1.5f;             // health in a second
        public const float WakeSeconds = 3;                             // a tree that was pulled up needs so long until it walks

        // Dorrim
        public const float TunnelDigSpeed = 2, TunnelWalkSpeed = 6, TunnelMin = 8, TunnelMax = 90;     // metres in a second
        public const float TunnelWoodPerMetre = 0.5f, TunnelFromEnemy = 10;
        public const int MaxPassages = 24;
        public const float StampRadius = 45;                            // so near to an own building
        public const int CellarCarts = 2, CartFood = 12;                // carts for each cellar, food in one load
        public const float CellarSeconds = 16;                          // to fill a cart

        // Gorrak
        public const float BeastWalkSpeed = 1.2f, VillageRadius = 45;   // MoveBuilding with Count 2: everything so near goes along
        public const float ThrowMax = 45, ThrowSpeed = 16, ThrowTop = 9, ThrowDamage = 12, ThrowRadius = 3; public const int ThrowMost = 6;
        public const float ThrowAgainSeconds = 12, GladSeconds = 8, GladDamage = 1.25f;
        public const float LootPart = 0.5f, LootBuildingPart = 0.4f;    // of the price of what they beat
        public const int LootHall = 200;                                // food, wood and gold each
        public const float DrumRadius = 12, DrumSpeed = 1.2f;           // attacks in the same time
        public const float HerdFood = 0.2f, HerdRadius = 9; public const int HerdBeasts = 4;         // food in a second; beasts for each pen

        // wonders
        public const float MotherTreeHeal = 1, CrownGather = 1.4f;

        // siege: machines are made for walls, not for people
        public const float SiegeAgainstUnits = 0.3f;
        // gates: open by themselves for their own people when no enemy is near
        public const float GateOpens = 7, GateFears = 10;

        /// How fast this people gathers. 1 = as the Hearthfolk.
        public static float GatherFactor(Race race, ResourceKind kind)
        {
            if (race == Race.Dorrim) return kind == ResourceKind.Gold || kind == ResourceKind.Stone ? 1.15f : kind == ResourceKind.Wood ? 0.8f : 1;
            if (race == Race.Liraen) return kind == ResourceKind.Gold || kind == ResourceKind.Stone ? 0.9f : 1;
            return 1;
        }

        /// What it costs to come into this age. Seconds 0 = there is no such age.
        public static AgeRule AgeCost(int age)
        {
            switch (age)
            {
                case Ages.Hearth: return new AgeRule { Name = "Hearth Age", Seconds = 0 };
                case Ages.Banner: return new AgeRule { Name = "Banner Age", Food = BannerAgeFood, Seconds = BannerAgeSeconds };
                case Ages.StoneCrown: return new AgeRule { Name = "Stone Crown Age", Food = 800, Gold = 200, Seconds = 160 };
                case Ages.Everbanner: return new AgeRule { Name = "Everbanner Age", Food = 1000, Gold = 800, Seconds = 190 };
                default: return default;
            }
        }

        // ---------------------------------------------------------------- units

        static void OtherPeoples(UnitRule[] r)
        {
            void Is(UnitKind kind, int food, int wood, int gold, int stone, float hp, float attack, float every, float hit, float shot, float range, float speed,
                float train, int pop, UnitClass c, float radius, BuildingKind from, int age, bool siege = false, bool trainable = true) =>
                r[(int)kind] = new UnitRule { Food = food, Wood = wood, Gold = gold, Stone = stone, Hp = hp, Attack = attack, Every = every, ArmourHit = hit, ArmourShot = shot, Range = range,
                    Speed = speed, TrainSeconds = train, Pop = pop, Class = c, Radius = radius, From = from, Age = age, Siege = siege, Trainable = trainable };

            //                            F    W    G    S   HP  att every hit shot rng speed train pop
            // Hearthfolk: good at everything, best at nothing
            Is(UnitKind.Knight,          60,   0,  75,   0, 100, 10, 1.8f,  2,  2,  0, 5.4f, 30, 1, UnitClass.Mounted, 1.0f, BuildingKind.Stable, 3);
            Is(UnitKind.Ram,              0, 160,  75,   0, 175, 30, 4.0f,  0, 20,  0, 1.6f, 36, 3, UnitClass.Siege,   1.6f, BuildingKind.SiegeWorkshop, 3, true);
            Is(UnitKind.Trebuchet,        0, 200, 200,  50, 120, 60, 8.0f,  0,  0, 34, 1.4f, 50, 3, UnitClass.Siege,   1.8f, BuildingKind.SiegeWorkshop, 3, true);
            Is(UnitKind.TradeCart,        0, 100,  50,   0,  70,  0, 2.0f,  0,  0,  0, 3.2f, 30, 1, UnitClass.Support, 1.2f, BuildingKind.Market, 2);
            Is(UnitKind.Bannerlord,     300,   0, 300,   0, 400, 25, 1.6f,  4,  4,  0, 4.0f, 80, 4, UnitClass.Hero,    1.1f, BuildingKind.Everbanner, 4);

            // Liraen: quick, far shots, thin skin
            Is(UnitKind.Grower,          50,   0,   0,   0,  22,  3, 2.0f,  0,  0,  0, 3.2f, 25, 1, UnitClass.Worker,  0.6f, BuildingKind.HeartTree, 1);
            Is(UnitKind.Bladedancer,     50,   0,  20,   0,  36,  4, 1.7f,  0,  1,  0, 4.0f, 21, 1, UnitClass.Foot,    0.6f, BuildingKind.BladeGlade, 1);
            Is(UnitKind.Thornspear,      35,  25,   0,   0,  44,  3, 2.7f,  0,  0,  0, 3.8f, 22, 1, UnitClass.Spear,   0.6f, BuildingKind.BladeGlade, 2);
            Is(UnitKind.Longbow,          0,  30,  45,   0,  30,  4, 2.0f,  0,  0, 19, 3.5f, 31, 1, UnitClass.Ranged,  0.6f, BuildingKind.BowTree, 2);
            Is(UnitKind.StagRider,       80,   0,   0,   0,  45,  4, 1.9f,  0,  2,  0, 6.8f, 30, 1, UnitClass.Mounted, 1.0f, BuildingKind.StagGlade, 2);
            Is(UnitKind.WalkingTree,     70,  50,   0,   0, 170, 10, 2.8f,  1,  4,  0, 2.0f,  0, 2, UnitClass.Giant,   1.4f, BuildingKind.ElderCircle, 1, true, false);     // comes from WakeTree
            Is(UnitKind.RootRam,          0, 180,  60,   0, 190, 30, 4.0f,  0, 20,  0, 1.8f, 36, 3, UnitClass.Siege,   1.6f, BuildingKind.ElderCircle, 3, true);
            Is(UnitKind.ElderTree,      300, 250,  50,   0, 700, 34, 3.0f,  3,  6,  0, 2.2f, 80, 4, UnitClass.Giant,   2.0f, BuildingKind.MotherTree, 4, true);

            // Dorrim: slow, hard to kill, dear, the best machines
            Is(UnitKind.Miner,           50,   0,   0,   0,  30,  4, 2.0f,  0,  0,  0, 2.8f, 25, 1, UnitClass.Worker,  0.6f, BuildingKind.StoneHall, 1);
            Is(UnitKind.Axeguard,        55,   0,  30,   0,  49,  5, 2.1f,  0,  2,  0, 2.8f, 25, 1, UnitClass.Foot,    0.6f, BuildingKind.AxeHall, 1);
            Is(UnitKind.Pikeguard,       40,  35,   0,   0,  52,  3, 3.0f,  0,  1,  0, 2.9f, 24, 1, UnitClass.Spear,   0.6f, BuildingKind.AxeHall, 2);
            Is(UnitKind.Bolter,           0,  35,  60,   0,  34,  7, 3.1f,  0,  1, 15, 2.8f, 32, 1, UnitClass.Ranged,  0.6f, BuildingKind.BoltWorks, 2);
            Is(UnitKind.BoarRider,       90,   0,  10,   0,  55,  4, 2.2f,  0,  2,  0, 5.2f, 32, 1, UnitClass.Mounted, 1.0f, BuildingKind.BoarYard, 2);
            Is(UnitKind.StoneCaster,      0, 180, 170,  40, 140, 65, 7.5f,  0,  4, 36, 1.4f, 48, 3, UnitClass.Siege,   1.8f, BuildingKind.SiegeForge, 3, true);
            Is(UnitKind.OreCart,          0,  60,  15,   0,  80,  0, 2.0f,  0,  1,  0, 3.2f, 22, 1, UnitClass.Support, 1.2f, BuildingKind.Depot, 1);
            Is(UnitKind.StoneGiant,     200,   0, 250, 150, 800, 45, 3.4f,  4,  8,  0, 1.9f, 85, 4, UnitClass.Giant,   2.0f, BuildingKind.DeepCrown, 4, true);

            // Gorrak. The raiders of the first valley keep their fighting numbers. They only get a price and a house, for a player who leads the Gorrak.
            void Price(UnitKind kind, int food, int wood, int gold, float train, int pop, int age, BuildingKind from)
            {
                ref UnitRule u = ref r[(int)kind];
                u.Food = food; u.Wood = wood; u.Gold = gold; u.TrainSeconds = train; u.Pop = pop; u.Age = age; u.From = from; u.Trainable = true;
            }
            Is(UnitKind.Herder,          50,   0,   0,   0,  28,  3, 2.0f,  0,  0,  0, 3.0f, 25, 1, UnitClass.Worker,  0.6f, BuildingKind.BeastHall, 1);
            Price(UnitKind.Skrit, 35, 0, 0, 13, 1, 1, BuildingKind.WarPit);
            Price(UnitKind.GorrakWarrior, 75, 0, 35, 27, 1, 1, BuildingKind.WarPit);
            Price(UnitKind.Slinger, 25, 25, 0, 20, 1, 2, BuildingKind.SlingPit);
            Price(UnitKind.FangRider, 80, 0, 10, 30, 1, 2, BuildingKind.FangDen);
            Price(UnitKind.Troll, 220, 0, 120, 55, 4, 3, BuildingKind.DrumYard);
            Is(UnitKind.Drummer,         50,  20,  20,   0,  50,  0, 2.0f,  0,  1,  0, 3.0f, 26, 1, UnitClass.Support, 0.6f, BuildingKind.DrumYard, 3);
            Is(UnitKind.RockThrower,     60, 100, 160,  30, 170, 45, 6.5f,  0,  4, 28, 1.8f, 48, 3, UnitClass.Siege,   1.7f, BuildingKind.DrumYard, 3, true);
            Is(UnitKind.HerdBeast,       60,   0,   0,   0,  90,  0, 2.0f,  0,  1,  0, 2.4f, 26, 1, UnitClass.Support, 1.2f, BuildingKind.HerdPen, 1);
            Is(UnitKind.Thunderhorn,    400,   0, 200,   0, 650, 32, 2.2f,  3,  4,  0, 4.4f, 80, 4, UnitClass.Giant,   1.9f, BuildingKind.SkyTotem, 4, true);

            // Experience for a player who fights against another people than the raiders: about what a raider of the same price gives.
            for (int k = 0; k < r.Length; k++)
            {
                if (r[k].Hp <= 0 || r[k].Xp != 0 || k == (int)UnitKind.Avatar) continue;
                int price = r[k].Food + r[k].Wood + r[k].Gold + r[k].Stone;
                r[k].Xp = r[k].Class == UnitClass.Worker ? 3 : Math.Max(5, Math.Min(60, price / 7));
            }
        }

        // ---------------------------------------------------------------- buildings

        static void OtherPeoples(BuildingRule[] r)
        {
            r[(int)BuildingKind.Wall] = new BuildingRule { Stone = 4, Hp = 900, BuildSeconds = 6, Size = 2, Age = 3, Xp = 1, Buildable = true };
            r[(int)BuildingKind.Gate] = new BuildingRule { Stone = 30, Hp = 1400, BuildSeconds = 25, Size = 6, Age = 3, Xp = 15, Buildable = true };
            r[(int)BuildingKind.SiegeWorkshop] = new BuildingRule { Wood = 200, Hp = 1200, BuildSeconds = 45, Size = 10, Age = 3, Buildable = true };
            r[(int)BuildingKind.Market] = new BuildingRule { Wood = 150, Hp = 1000, BuildSeconds = 45, Size = 10, Age = 2, Buildable = true };
            r[(int)BuildingKind.Everbanner] = new BuildingRule { Wood = 600, Gold = 500, Stone = 400, Hp = 3000, BuildSeconds = 200, Size = 12, Age = 4, Buildable = true };

            // The other peoples have the same roles. health, price, time: how much of the Hearthfolk's.
            void People(BuildingWalk walk, float speed, float seconds, float health, float price, float time, params BuildingKind[] k)
            {
                BuildingKind[] models = { BuildingKind.Hall, BuildingKind.House, BuildingKind.Storehouse, BuildingKind.Farm, BuildingKind.Barracks, BuildingKind.ArcheryRange,
                    BuildingKind.Stable, BuildingKind.Watchtower, BuildingKind.Wall, BuildingKind.Gate, BuildingKind.SiegeWorkshop, BuildingKind.Everbanner };
                int Of(int n, float part) => (int)Math.Round(n * part / 5) * 5;
                for (int i = 0; i < models.Length; i++)
                {
                    BuildingRule b = r[(int)models[i]];
                    b.Hp = Of((int)b.Hp, health); b.BuildSeconds *= time;
                    if (i != 8 && i != 9) { b.Wood = Of(b.Wood, price); b.Gold = Of(b.Gold, price); b.Stone = Of(b.Stone, price); }
                    // farms, walls, gates and wonders stay where they are; only the herd of the Gorrak goes along
                    if ((i != 3 || walk == BuildingWalk.Always) && i != 8 && i != 9 && i != 11) { b.Walk = walk; b.WalkSpeed = speed; b.RootSeconds = seconds; }
                    r[(int)k[i]] = b;
                }
            }
            People(BuildingWalk.Rooted, RootWalkSpeed, RootSeconds, 0.9f, 1, 1, BuildingKind.HeartTree, BuildingKind.Nest, BuildingKind.RootStore, BuildingKind.Grove, BuildingKind.BladeGlade,
                BuildingKind.BowTree, BuildingKind.StagGlade, BuildingKind.ThornTower, BuildingKind.ThornWall, BuildingKind.ThornGate, BuildingKind.ElderCircle, BuildingKind.MotherTree);
            People(BuildingWalk.Never, 0, 0, 1.25f, 1.2f, 1.1f, BuildingKind.StoneHall, BuildingKind.Burrow, BuildingKind.Depot, BuildingKind.FoodCellar, BuildingKind.AxeHall,
                BuildingKind.BoltWorks, BuildingKind.BoarYard, BuildingKind.StoneTower, BuildingKind.StoneWall, BuildingKind.StoneGate, BuildingKind.SiegeForge, BuildingKind.DeepCrown);
            People(BuildingWalk.Always, BeastWalkSpeed, 0, 0.85f, 1, 1, BuildingKind.BeastHall, BuildingKind.BeastHut, BuildingKind.BeastStore, BuildingKind.HerdPen, BuildingKind.WarPit,
                BuildingKind.SlingPit, BuildingKind.FangDen, BuildingKind.SkullTower, BuildingKind.SpikeWall, BuildingKind.SpikeGate, BuildingKind.DrumYard, BuildingKind.SkyTotem);

            // Thorns instead of stone: a hedge of the Liraen costs wood, but breaks sooner.
            ref BuildingRule thorn = ref r[(int)BuildingKind.ThornWall]; thorn.Stone = 0; thorn.Wood = 5; thorn.Hp = 700;
            thorn = ref r[(int)BuildingKind.ThornGate]; thorn.Stone = 0; thorn.Wood = 40; thorn.Hp = 1100;
            thorn = ref r[(int)BuildingKind.SpikeWall]; thorn.Stone = 2; thorn.Wood = 3; thorn.Hp = 750;

            for (int k = 0; k < r.Length; k++) if (r[k].Hp > 0 && r[k].Xp == 0 && k != (int)BuildingKind.WarTotem) r[k].Xp = 30;
        }
    }
}
