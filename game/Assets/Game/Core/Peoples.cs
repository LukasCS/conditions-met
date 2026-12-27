// Which units and buildings belong to which people, what each one is for, and what it is called. Second build, package 20.
// The numbers (cost, health, speed ...) stand in Rules.cs and Rules.Peoples.cs. Only the lead changes this file.
using System;
using System.Collections.Generic;

namespace CM.Core
{
    /// What a unit is for. Two peoples have the same role in different forms.
    public enum UnitRole { Worker, Foot, Spear, Ranged, Mounted, Heavy, Siege, Support, Cart, Legend, Hero, Raider, Beast }
    public enum BuildingRole { Hall, House, Store, Farm, Barracks, Range, Stable, Tower, Wall, Gate, Siege, Market, Wonder, Camp, Totem }

    public sealed class UnitInfo { public UnitKind Kind; public Race Race; public UnitRole Role; public string Name, ArtId; }

    public sealed class BuildingInfo
    {
        public BuildingKind Kind; public Race Race; public BuildingRole Role;
        public string Name, Gives;               // Gives: one short line for the building palm
        public string ArtId;                     // without ".1" and ".2"
    }

    public static class Peoples
    {
        public static readonly IReadOnlyList<Race> All = new[] { Race.Hearthfolk, Race.Liraen, Race.Dorrim, Race.Gorrak };
        static readonly string[] Prefix = { "hearth", "liraen", "dorrim", "gorrak" };       // index = Race

        /// "hearth.1" to "gorrak.2"
        public static string MissionId(Race race, int number) => Prefix[(int)race] + "." + number;
        public static string Id(Race race) => Prefix[(int)race];

        static readonly List<UnitInfo> units = new List<UnitInfo>();
        static readonly List<BuildingInfo> buildings = new List<BuildingInfo>();
        static readonly UnitInfo[] unitOf = new UnitInfo[Rules.UnitKinds];
        static readonly BuildingInfo[] buildingOf = new BuildingInfo[Rules.BuildingKinds];

        static Peoples()
        {
            void U(Race r, UnitKind k, UnitRole role, string name, string art) { var i = new UnitInfo { Kind = k, Race = r, Role = role, Name = name, ArtId = "unit." + art }; units.Add(i); unitOf[(int)k] = i; }
            void B(Race r, BuildingKind k, BuildingRole role, string name, string art, string gives) { var i = new BuildingInfo { Kind = k, Race = r, Role = role, Name = name, Gives = gives, ArtId = "building." + art }; buildings.Add(i); buildingOf[(int)k] = i; }

            Race p = Race.Hearthfolk;
            U(p, UnitKind.Villager, UnitRole.Worker, "Villager", "villager");
            U(p, UnitKind.Swordsman, UnitRole.Foot, "Swordsman", "swordsman");
            U(p, UnitKind.Spearman, UnitRole.Spear, "Spearman", "spearman");
            U(p, UnitKind.Archer, UnitRole.Ranged, "Archer", "archer");
            U(p, UnitKind.Rider, UnitRole.Mounted, "Rider", "rider");
            U(p, UnitKind.Knight, UnitRole.Heavy, "Knight", "knight");
            U(p, UnitKind.Ram, UnitRole.Siege, "Ram", "ram");
            U(p, UnitKind.Trebuchet, UnitRole.Siege, "Trebuchet", "trebuchet");
            U(p, UnitKind.TradeCart, UnitRole.Cart, "Trade cart", "tradecart");
            U(p, UnitKind.Bannerlord, UnitRole.Legend, "Bannerlord", "bannerlord");
            U(p, UnitKind.Avatar, UnitRole.Hero, "Avatar", "avatar");
            B(p, BuildingKind.Hall, BuildingRole.Hall, "Hall", "hall", "the heart of the village");
            B(p, BuildingKind.House, BuildingRole.House, "House", "house", "room for 5 more people");
            B(p, BuildingKind.Storehouse, BuildingRole.Store, "Storehouse", "storehouse", "a shorter way for wood, gold and food");
            B(p, BuildingKind.Farm, BuildingRole.Farm, "Farm", "farm", "food without end, one villager");
            B(p, BuildingKind.Barracks, BuildingRole.Barracks, "Barracks", "barracks", "swordsmen, later spearmen");
            B(p, BuildingKind.ArcheryRange, BuildingRole.Range, "Archery range", "range", "archers");
            B(p, BuildingKind.Stable, BuildingRole.Stable, "Stable", "stable", "riders");
            B(p, BuildingKind.Watchtower, BuildingRole.Tower, "Watchtower", "tower", "shoots at raiders");
            B(p, BuildingKind.Wall, BuildingRole.Wall, "Wall", "wall", "nobody walks through it");
            B(p, BuildingKind.Gate, BuildingRole.Gate, "Gate", "gate", "lets your own people through");
            B(p, BuildingKind.SiegeWorkshop, BuildingRole.Siege, "Siege workshop", "workshop", "rams and trebuchets");
            B(p, BuildingKind.Market, BuildingRole.Market, "Market", "market", "trade carts bring gold");
            B(p, BuildingKind.Everbanner, BuildingRole.Wonder, "The Everbanner", "everbanner", "the great banner of the Hearthfolk");

            p = Race.Liraen;
            U(p, UnitKind.Grower, UnitRole.Worker, "Grower", "grower");
            U(p, UnitKind.Bladedancer, UnitRole.Foot, "Bladedancer", "bladedancer");
            U(p, UnitKind.Thornspear, UnitRole.Spear, "Thornspear", "thornspear");
            U(p, UnitKind.Longbow, UnitRole.Ranged, "Longbow", "longbow");
            U(p, UnitKind.StagRider, UnitRole.Mounted, "Stag rider", "stagrider");
            U(p, UnitKind.WalkingTree, UnitRole.Heavy, "Walking tree", "walkingtree");
            U(p, UnitKind.RootRam, UnitRole.Siege, "Root ram", "rootram");
            U(p, UnitKind.ElderTree, UnitRole.Legend, "Elder tree", "eldertree");
            B(p, BuildingKind.HeartTree, BuildingRole.Hall, "Heart tree", "hearttree", "the heart of the forest");
            B(p, BuildingKind.Nest, BuildingRole.House, "Nest", "nest", "room for more people");
            B(p, BuildingKind.RootStore, BuildingRole.Store, "Root store", "rootstore", "a shorter way for all goods");
            B(p, BuildingKind.Grove, BuildingRole.Farm, "Grove", "grove", "food from fruit, one grower");
            B(p, BuildingKind.BladeGlade, BuildingRole.Barracks, "Blade glade", "bladeglade", "bladedancers, later thornspears");
            B(p, BuildingKind.BowTree, BuildingRole.Range, "Bow tree", "bowtree", "longbows");
            B(p, BuildingKind.StagGlade, BuildingRole.Stable, "Stag glade", "stagglade", "stag riders");
            B(p, BuildingKind.ThornTower, BuildingRole.Tower, "Thorn tower", "thorntower", "shoots thorns");
            B(p, BuildingKind.ThornWall, BuildingRole.Wall, "Thorn wall", "thornwall", "nobody walks through it");
            B(p, BuildingKind.ThornGate, BuildingRole.Gate, "Thorn gate", "thorngate", "lets your own people through");
            B(p, BuildingKind.ElderCircle, BuildingRole.Siege, "Elder circle", "eldercircle", "root rams");
            B(p, BuildingKind.MotherTree, BuildingRole.Wonder, "The Mother Tree", "mothertree", "the oldest tree of the Liraen");

            p = Race.Dorrim;
            U(p, UnitKind.Miner, UnitRole.Worker, "Miner", "miner");
            U(p, UnitKind.Axeguard, UnitRole.Foot, "Axeguard", "axeguard");
            U(p, UnitKind.Pikeguard, UnitRole.Spear, "Pikeguard", "pikeguard");
            U(p, UnitKind.Bolter, UnitRole.Ranged, "Bolter", "bolter");
            U(p, UnitKind.BoarRider, UnitRole.Mounted, "Boar rider", "boarrider");
            U(p, UnitKind.StoneCaster, UnitRole.Siege, "Stone caster", "stonecaster");
            U(p, UnitKind.OreCart, UnitRole.Cart, "Ore cart", "orecart");
            U(p, UnitKind.StoneGiant, UnitRole.Legend, "Stone giant", "stonegiant");
            B(p, BuildingKind.StoneHall, BuildingRole.Hall, "Stone hall", "stonehall", "the heart of the mountain");
            B(p, BuildingKind.Burrow, BuildingRole.House, "Burrow", "burrow", "room for more people");
            B(p, BuildingKind.Depot, BuildingRole.Store, "Depot", "depot", "a shorter way for all goods");
            B(p, BuildingKind.FoodCellar, BuildingRole.Farm, "Food cellar", "foodcellar", "food comes in by cart");
            B(p, BuildingKind.AxeHall, BuildingRole.Barracks, "Axe hall", "axehall", "axeguards, later pikeguards");
            B(p, BuildingKind.BoltWorks, BuildingRole.Range, "Bolt works", "boltworks", "bolters");
            B(p, BuildingKind.BoarYard, BuildingRole.Stable, "Boar yard", "boaryard", "boar riders");
            B(p, BuildingKind.StoneTower, BuildingRole.Tower, "Stone tower", "stonetower", "shoots bolts");
            B(p, BuildingKind.StoneWall, BuildingRole.Wall, "Stone wall", "stonewall", "nobody walks through it");
            B(p, BuildingKind.StoneGate, BuildingRole.Gate, "Stone gate", "stonegate", "lets your own people through");
            B(p, BuildingKind.SiegeForge, BuildingRole.Siege, "Siege forge", "siegeforge", "stone casters");
            B(p, BuildingKind.DeepCrown, BuildingRole.Wonder, "The Deep Crown", "deepcrown", "the crown of the mountain");

            p = Race.Gorrak;
            U(p, UnitKind.Herder, UnitRole.Worker, "Herder", "herder");
            U(p, UnitKind.GorrakWarrior, UnitRole.Foot, "Gorrak", "gorrak");
            U(p, UnitKind.Skrit, UnitRole.Raider, "Skrit", "skrit");
            U(p, UnitKind.Slinger, UnitRole.Ranged, "Slinger", "slinger");
            U(p, UnitKind.FangRider, UnitRole.Mounted, "Fang rider", "fangrider");
            U(p, UnitKind.Troll, UnitRole.Heavy, "Troll", "troll");
            U(p, UnitKind.Drummer, UnitRole.Support, "Drummer", "drummer");
            U(p, UnitKind.RockThrower, UnitRole.Siege, "Rock thrower", "rockthrower");
            U(p, UnitKind.HerdBeast, UnitRole.Beast, "Herd beast", "herdbeast");
            U(p, UnitKind.Thunderhorn, UnitRole.Legend, "Thunderhorn", "thunderhorn");
            B(p, BuildingKind.BeastHall, BuildingRole.Hall, "Beast hall", "beasthall", "the heart of the tribe, on the back of a great beast");
            B(p, BuildingKind.BeastHut, BuildingRole.House, "Beast hut", "beasthut", "room for more people");
            B(p, BuildingKind.BeastStore, BuildingRole.Store, "Beast store", "beaststore", "a shorter way for all goods");
            B(p, BuildingKind.HerdPen, BuildingRole.Farm, "Herd pen", "herdpen", "food from the herd, one herder");
            B(p, BuildingKind.WarPit, BuildingRole.Barracks, "War pit", "warpit", "skrit and gorrak");
            B(p, BuildingKind.SlingPit, BuildingRole.Range, "Sling pit", "slingpit", "slingers");
            B(p, BuildingKind.FangDen, BuildingRole.Stable, "Fang den", "fangden", "fang riders");
            B(p, BuildingKind.SkullTower, BuildingRole.Tower, "Skull tower", "skulltower", "throws stones");
            B(p, BuildingKind.SpikeWall, BuildingRole.Wall, "Spike wall", "spikewall", "nobody walks through it");
            B(p, BuildingKind.SpikeGate, BuildingRole.Gate, "Spike gate", "spikegate", "lets your own people through");
            B(p, BuildingKind.DrumYard, BuildingRole.Siege, "Drum yard", "drumyard", "drummers, trolls and rock throwers");
            B(p, BuildingKind.SkyTotem, BuildingRole.Wonder, "The Sky Totem", "skytotem", "all tribes see it");
            B(p, BuildingKind.WarTotem, BuildingRole.Totem, "War totem", "totem", "");
            B(p, BuildingKind.EnemyHut, BuildingRole.Camp, "Enemy hut", "hut", "");
        }

        public static IReadOnlyList<UnitInfo> Units => units;
        public static IReadOnlyList<BuildingInfo> Buildings => buildings;
        public static UnitInfo Of(UnitKind kind) => (uint)kind < (uint)unitOf.Length ? unitOf[(int)kind] : null;
        public static BuildingInfo Of(BuildingKind kind) => (uint)kind < (uint)buildingOf.Length ? buildingOf[(int)kind] : null;

        /// The first unit of this people with this role. False = this people has none.
        public static bool TryUnit(Race race, UnitRole role, out UnitKind kind)
        {
            foreach (var u in units) if (u.Race == race && u.Role == role) { kind = u.Kind; return true; }
            kind = default; return false;
        }

        public static bool TryBuilding(Race race, BuildingRole role, out BuildingKind kind)
        {
            foreach (var b in buildings) if (b.Race == race && b.Role == role) { kind = b.Kind; return true; }
            kind = default; return false;
        }

        public static UnitKind Unit(Race race, UnitRole role) => TryUnit(race, role, out var k) ? k : throw new ArgumentException(race + " has no " + role);
        public static BuildingKind Building(Race race, BuildingRole role) => TryBuilding(race, role, out var k) ? k : throw new ArgumentException(race + " has no " + role);

        /// The units that come out of this building, in the order of their age.
        public static List<UnitKind> TrainedAt(BuildingKind building)
        {
            var list = new List<UnitKind>();
            foreach (var u in units) if (Rules.Exists(u.Kind) && Rules.Of(u.Kind).Trainable && Rules.Of(u.Kind).From == building) list.Add(u.Kind);
            return list;
        }

        /// What this people can build, in the order of the palm.
        public static List<BuildingKind> BuiltBy(Race race)
        {
            var list = new List<BuildingKind>();
            foreach (var b in buildings) if (b.Race == race && Rules.Exists(b.Kind) && Rules.Of(b.Kind).Buildable) list.Add(b.Kind);
            return list;
        }
    }
}
