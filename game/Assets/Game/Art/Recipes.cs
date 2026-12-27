// The list of all ids and who builds them.
using System;
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.Art
{
    internal static class Recipes
    {
        public const int Banners = 7;

        /// Kinds with fixed violet cloth: the raiders. The other units take the colour of their side.
        public static bool IsEnemy(string id) => id == "unit.skrit" || id == "unit.slinger" || id == "unit.gorrak" || id == "unit.fangrider" || id == "unit.troll" || id == "unit.herder" || id == "unit.drummer" || id == "unit.rockthrower" || id == "unit.herdbeast" || id == "unit.thunderhorn";

        /// Triangles at most, DESIGN.md 12.3. The room has 60,000 for everything together and stays below it without help.
        public static int Limit(string id)
        {
            if (Large(id)) return 6000;
            if (id == "unit.avatar" || id == "unit.troll") return 5000;
            if (id.StartsWith("unit.") || id == "prop.straw") return 3600;
            if (id.StartsWith("building.wall.") || id.StartsWith("building.thornwall.") || id.StartsWith("building.stonewall.") || id.StartsWith("building.spikewall.")) return 1400;      // many of them stand in a row
            if (id.StartsWith("building.") || id == "prop.mill") return 7000;
            if (id == "nature.tree.giant") return 900;
            if (id.StartsWith("nature.tree")) return 620;                  // joined by CM.World: no detail levels, hundreds of them
            if (id == "nature.bush" || id == "nature.bush.dry" || id == "nature.fern" || id == "nature.mushroom") return 400;
            if (id == "nature.gold" || id == "nature.stone" || id == "nature.rock" || id == "nature.sheep" || id == "nature.crystal" || id.StartsWith("nature.glass")) return 900;
            if (id.StartsWith("nature.")) return 400;
            if (id == "prop.bones" || id == "prop.tent" || id == "prop.glasshouse" || id == "passage.mouth") return 5000;
            if (id.StartsWith("room.")) return int.MaxValue;
            if (id == "goddess.ysmere") return 25000;
            if (id.StartsWith("hand.")) return 10000;                       // two of them, nearer to the eyes than anything else
            if (id == "shrine.floor") return 6000;
            return 3000;
        }

        /// Machines, riders and giants: many parts or a large size, and never many of them in one picture.
        static bool Large(string id) => id == "unit.knight" || id == "unit.ram" || id == "unit.trebuchet" || id == "unit.tradecart" || id == "unit.bannerlord" || id == "unit.stagrider" || id == "unit.walkingtree" || id == "unit.rootram" || id == "unit.eldertree"
            || id == "unit.boarrider" || id == "unit.stonecaster" || id == "unit.orecart" || id == "unit.stonegiant" || id == "unit.herdbeast" || id == "unit.thunderhorn";

        /// Lists of fewer triangles for far away. Null = none.
        static int[] Steps(string id)
        {
            if (id.StartsWith("first.") || id.StartsWith("room.") || id.StartsWith("hand.") || id.StartsWith("goddess.") || id == "nature.cloud" || id.StartsWith("prop.smoke") || Joined(id)) return null;
            if (id.StartsWith("unit.") || id == "beast.giant") { int full = Limit(id); return new[] { full * 40 / 100, full * 17 / 100, full * 7 / 100 }; }
            if (id.StartsWith("building.")) { int full = Limit(id); return new[] { full * 45 / 100, full * 20 / 100, full * 8 / 100 }; }
            return new[] { Limit(id) * 45 / 100, Limit(id) * 18 / 100 };
        }

        /// Trees and bushes stand by the thousand: CM.World joins their meshes.
        static bool Joined(string id) => id.StartsWith("nature.tree") || id == "nature.bush" || id == "nature.bush.dry" || id == "nature.fern" || id == "nature.mushroom" || id == "nature.grass" || id == "nature.flowers" || id == "nature.reed";

        /// The last steps for every model: inside its limit, then the lists for far away.
        public static Model Finish(string id, Model m)
        {
            m = Slim.Fit(m, Limit(id), Care(id)); m.Joined = Joined(id);
            int[] steps = Steps(id); if (steps != null && id.StartsWith("building.")) { float small = Mathf.Min(1, m.Triangles / (float)Limit(id)); for (int i = 0; i < steps.Length; i++) steps[i] = (int)(steps[i] * small); }      // a hut needs even less from far away
            return steps == null ? m : Slim.Steps(m, steps);
        }

        /// Where a model needs its small parts most. Null = everywhere the same.
        public static Func<Vector3, float> Care(string id)
        {
            // The front of the skirt keeps every row: standing it is almost flat, but kneeling it bends over the knee.
            if (id == "goddess.ysmere") return p => p.y > 0.10f && p.y < 1.45f && p.z > 0.03f && Mathf.Abs(p.x) < p.z * 0.95f ? 100 : p.z > 0.05f && Mathf.Abs(p.x) < 0.095f && Mathf.Abs(p.y - Goddess.EyeStand) < 0.040f ? 100 : p.y > 2.30f && p.z > 0.02f && Mathf.Abs(p.x) < 0.10f ? 7 : p.y > 2.25f ? 3 : Mathf.Abs(p.x) > 0.30f && p.y > 1.05f && p.y < 1.45f && p.z > -0.05f ? 3.5f : 1;      // face, head, hands
            return null;
        }

        static void Ages(ArtStore a, string kind, Func<string, int, Model> make, bool hearth = false) { for (int i = 1; i <= 3; i++) { int age = i; string id = "building." + kind + "." + age; Func<Model> one = () => make(id, age); a.Add(id, hearth && age == 3 ? Buildings.Third(one) : one); } }

        public static void AddAll(ArtStore a)
        {
            a.Add("unit.villager", () => Units.Villager("unit.villager"));
            a.Add("unit.swordsman", () => Units.Swordsman("unit.swordsman"));
            a.Add("unit.spearman", () => Units.Spearman("unit.spearman"));
            a.Add("unit.archer", () => Units.Archer("unit.archer"));
            a.Add("unit.rider", () => Units.Rider("unit.rider"));
            a.Add("unit.avatar", () => Units.Avatar("unit.avatar"));
            a.Add("unit.skrit", () => Units.Skrit("unit.skrit"));
            a.Add("unit.slinger", () => Units.Slinger("unit.slinger"));
            a.Add("unit.gorrak", () => Units.Gorrak("unit.gorrak"));
            a.Add("unit.fangrider", () => Units.FangRider("unit.fangrider"));
            a.Add("unit.troll", () => Units.Troll("unit.troll"));
            a.Add("unit.child", () => Units.Villager("unit.child", true));
            a.Add("prop.straw", () => Units.Straw("prop.straw"));
            a.Add("unit.knight", () => Units.Knight("unit.knight"));
            a.Add("unit.ram", () => Units.RamCart("unit.ram"));
            a.Add("unit.trebuchet", () => Units.Trebuchet("unit.trebuchet"));
            a.Add("unit.tradecart", () => Units.TradeCart("unit.tradecart"));
            a.Add("unit.bannerlord", () => Units.Bannerlord("unit.bannerlord"));
            a.Add("unit.grower", () => Units.Grower("unit.grower"));
            a.Add("unit.bladedancer", () => Units.BladeDancer("unit.bladedancer"));
            a.Add("unit.thornspear", () => Units.ThornSpear("unit.thornspear"));
            a.Add("unit.longbow", () => Units.Longbow("unit.longbow"));
            a.Add("unit.stagrider", () => Units.StagRider("unit.stagrider"));
            a.Add("unit.walkingtree", () => Units.WalkingTree("unit.walkingtree"));
            a.Add("unit.rootram", () => Units.RootRam("unit.rootram"));
            a.Add("unit.eldertree", () => Units.ElderTree("unit.eldertree"));
            a.Add("unit.miner", () => Units.Miner("unit.miner"));
            a.Add("unit.axeguard", () => Units.AxeGuard("unit.axeguard"));
            a.Add("unit.pikeguard", () => Units.PikeGuard("unit.pikeguard"));
            a.Add("unit.bolter", () => Units.Bolter("unit.bolter"));
            a.Add("unit.boarrider", () => Units.BoarRider("unit.boarrider"));
            a.Add("unit.stonecaster", () => Units.StoneCaster("unit.stonecaster"));
            a.Add("unit.orecart", () => Units.OreCart("unit.orecart"));
            a.Add("unit.stonegiant", () => Units.StoneGiant("unit.stonegiant"));
            a.Add("unit.herder", () => Units.Herder("unit.herder"));
            a.Add("unit.drummer", () => Units.Drummer("unit.drummer"));
            a.Add("unit.rockthrower", () => Units.RockThrower("unit.rockthrower"));
            a.Add("unit.herdbeast", () => Units.HerdBeast("unit.herdbeast"));
            a.Add("unit.thunderhorn", () => Units.ThunderHorn("unit.thunderhorn"));
            // buildings: ".1" Hearth Age, ".2" Banner Age
            foreach (bool late in new[] { false, true })
            {
                bool l = late; string n = late ? ".2" : ".1";
                a.Add("building.hall" + n, () => Buildings.Hall("building.hall" + n, l));
                a.Add("building.house" + n, () => Buildings.House("building.house" + n, l));
                a.Add("building.storehouse" + n, () => Buildings.Storehouse("building.storehouse" + n, l));
                a.Add("building.farm" + n, () => Buildings.Farm("building.farm" + n, l));
                a.Add("building.barracks" + n, () => Buildings.Barracks("building.barracks" + n, l));
                a.Add("building.range" + n, () => Buildings.Range("building.range" + n, l));
                a.Add("building.stable" + n, () => Buildings.Stable("building.stable" + n, l));
                a.Add("building.tower" + n, () => Buildings.Tower("building.tower" + n, l));
                a.Add("building.totem" + n, () => Buildings.Totem("building.totem" + n));
                a.Add("building.hut" + n, () => Buildings.Hut("building.hut" + n));
            }
            // The third look of the first ten, and the later buildings of the Hearthfolk.
            foreach (var old in new (string, Func<string, bool, Model>)[] { ("hall", Buildings.Hall), ("house", Buildings.House), ("storehouse", Buildings.Storehouse), ("farm", Buildings.Farm), ("barracks", Buildings.Barracks), ("range", Buildings.Range), ("stable", Buildings.Stable), ("tower", Buildings.Tower), ("totem", (id, late) => Buildings.Totem(id)), ("hut", (id, late) => Buildings.Hut(id)) })
            {
                string id = "building." + old.Item1 + ".3"; var make = old.Item2; a.Add(id, Buildings.Third(() => make(id, true)));
            }
            Ages(a, "wall", Buildings.Wall, true); Ages(a, "gate", Buildings.Gate, true); Ages(a, "workshop", Buildings.Workshop, true); Ages(a, "market", Buildings.Market, true); Ages(a, "everbanner", Buildings.Everbanner, true);
            Ages(a, "hearttree", Buildings.HeartTree); Ages(a, "nest", Buildings.Nest); Ages(a, "rootstore", Buildings.RootStore); Ages(a, "grove", Buildings.Grove); Ages(a, "bladeglade", Buildings.BladeGlade); Ages(a, "bowtree", Buildings.BowTree); Ages(a, "stagglade", Buildings.StagGlade);
            Ages(a, "thorntower", Buildings.ThornTower); Ages(a, "thornwall", Buildings.ThornWall); Ages(a, "thorngate", Buildings.ThornGate); Ages(a, "eldercircle", Buildings.ElderCircle); Ages(a, "mothertree", Buildings.MotherTree); a.Add("root.feet", () => Buildings.RootFeet("root.feet"));
            Ages(a, "stonehall", Buildings.StoneHall);
            Ages(a, "burrow", Buildings.Burrow);
            Ages(a, "depot", Buildings.Depot);
            Ages(a, "foodcellar", Buildings.FoodCellar);
            Ages(a, "axehall", Buildings.AxeHall);
            Ages(a, "boltworks", Buildings.BoltWorks);
            Ages(a, "boaryard", Buildings.BoarYard);
            Ages(a, "stonetower", Buildings.StoneTower);
            Ages(a, "stonewall", Buildings.StoneWall);
            Ages(a, "stonegate", Buildings.StoneGate);
            Ages(a, "siegeforge", Buildings.SiegeForge);
            Ages(a, "deepcrown", Buildings.DeepCrown);
            Ages(a, "beasthall", Buildings.BeastHall);
            Ages(a, "beasthut", Buildings.BeastHut);
            Ages(a, "beaststore", Buildings.BeastStore);
            Ages(a, "herdpen", Buildings.HerdPen);
            Ages(a, "warpit", Buildings.WarPit);
            Ages(a, "slingpit", Buildings.SlingPit);
            Ages(a, "fangden", Buildings.FangDen);
            Ages(a, "skulltower", Buildings.SkullTower);
            Ages(a, "spikewall", Buildings.SpikeWall);
            Ages(a, "spikegate", Buildings.SpikeGate);
            Ages(a, "drumyard", Buildings.DrumYard);
            Ages(a, "skytotem", Buildings.SkyTotem);
            a.Add("beast.giant", () => Units.GiantBeast("beast.giant"));
            foreach (int size in new[] { 2, 4, 6, 8, 10, 12 })
            {
                int s = size;
                a.Add("building.site." + s, () => Buildings.Site("building.site." + s, s));
                a.Add("building.rubble." + s, () => Buildings.Rubble("building.rubble." + s, s));
            }
            a.Add("nature.tree.a", () => Nature.TreeA("nature.tree.a"));
            a.Add("nature.tree.b", () => Nature.TreeB("nature.tree.b"));
            a.Add("nature.tree.pine", () => Nature.Pine("nature.tree.pine"));
            a.Add("nature.tree.snow", () => Nature.SnowTree("nature.tree.snow"));
            a.Add("nature.tree.giant", () => Nature.GiantTree("nature.tree.giant"));
            a.Add("nature.tree.dead", () => Nature.DeadTree("nature.tree.dead"));
            a.Add("nature.tree.glass", () => Nature.GlassTree("nature.tree.glass"));
            a.Add("nature.bush.dry", () => Nature.DryBush("nature.bush.dry"));
            a.Add("nature.stone", () => Nature.StoneNode("nature.stone"));
            a.Add("nature.crystal", () => Nature.Crystal("nature.crystal"));
            a.Add("nature.glass.a", () => Nature.Glass("nature.glass.a", false));
            a.Add("nature.glass.b", () => Nature.Glass("nature.glass.b", true));
            a.Add("nature.icicle", () => Nature.Icicle("nature.icicle"));
            a.Add("nature.fern", () => Nature.Fern("nature.fern"));
            a.Add("nature.mushroom", () => Nature.Mushroom("nature.mushroom"));
            a.Add("nature.seedling", () => Nature.Seedling("nature.seedling"));
            a.Add("nature.bush", () => Nature.Bush("nature.bush"));
            a.Add("nature.gold", () => Nature.GoldRock("nature.gold"));
            a.Add("nature.rock", () => Nature.Rock("nature.rock"));
            a.Add("nature.sheep", () => Nature.Sheep("nature.sheep"));
            a.Add("nature.bird", () => Nature.Bird("nature.bird"));
            a.Add("nature.cloud", () => Nature.Cloud("nature.cloud"));
            a.Add("nature.stump", () => Nature.Stump("nature.stump"));
            a.Add("nature.log", () => Nature.Log("nature.log"));
            a.Add("nature.grass", () => Nature.GrassTuft("nature.grass", 0));
            a.Add("nature.flowers", () => Nature.GrassTuft("nature.flowers", 1));
            a.Add("nature.reed", () => Nature.GrassTuft("nature.reed", 2));
            a.Add("room.shell", () => Room.Shell("room.shell"));
            a.Add("room.bed", () => Room.Bed("room.bed"));
            a.Add("room.desk", () => Room.Desk("room.desk"));
            a.Add("room.chair", () => Room.Chair("room.chair"));
            a.Add("room.monitor", () => Room.Monitor("room.monitor"));
            a.Add("room.mouse", () => Room.Mouse("room.mouse"));
            a.Add("room.keyboard", () => Room.Keyboard("room.keyboard"));
            a.Add("room.lamp", () => Room.Lamp("room.lamp"));
            a.Add("room.shelf", () => Room.Shelf("room.shelf"));
            a.Add("room.window", () => Room.Window("room.window"));
            a.Add("room.photo", () => Room.Photo("room.photo"));
            a.Add("room.letter", () => Room.Letter("room.letter"));
            a.Add("room.calendar", () => Room.Calendar("room.calendar"));
            a.Add("room.fridge", () => Room.Fridge("room.fridge"));
            a.Add("room.can", () => Room.Can("room.can"));
            a.Add("room.pizzabox", () => Room.PizzaBox("room.pizzabox"));
            foreach (Side side in new[] { Side.Left, Side.Right })
            {
                Side s = side; string hand = side == Side.Left ? ArtIds.HandLeft : ArtIds.HandRight;
                a.Add(hand, () => Hands.Make(hand, s, Hands.Look.Plain));
                for (int gift = 1; gift <= 7; gift++) { string id = hand + ".gift" + gift; var look = (Hands.Look)gift; a.Add(id, () => Hands.Make(id, s, look)); }
                a.Add(hand + ".ghost", () => Hands.Make(hand + ".ghost", s, Hands.Look.Ghost));
            }
            a.Add("goddess.ysmere", () => Goddess.Make("goddess.ysmere"));
            a.Add("shrine.stone", () => Shrine.Stone("shrine.stone"));
            a.Add("shrine.floor", () => Shrine.Floor("shrine.floor"));
            a.Add("shrine.arch", () => Shrine.Arch("shrine.arch"));
            a.Add("shrine.banner", () => Shrine.Banner("shrine.banner", 0));          // Create gives shrine.banner.1 .. 7 in turn
            for (int i = 1; i <= Banners; i++) { int n = i; string id = "shrine.banner." + n; a.Add(id, () => Shrine.Banner(id, n - 1)); }
            for (int i = 1; i <= 7; i++) { int n = i; string id = "gift." + n; a.Add(id, () => Shrine.Gift(id, n)); }
            a.Add("prop.arrow", () => Props.Arrow("prop.arrow"));
            a.Add("prop.slingstone", () => Props.SlingStone("prop.slingstone"));
            a.Add("prop.meteor", () => Props.Meteor("prop.meteor"));
            a.Add("prop.mill", () => Props.Mill("prop.mill"));
            a.Add("prop.washing", () => Props.Washing("prop.washing"));
            a.Add("prop.fence", () => Props.Fence("prop.fence"));
            a.Add("prop.cart", () => Props.Cart("prop.cart"));
            a.Add("prop.well", () => Props.Well("prop.well"));
            a.Add("prop.campfire", () => Props.Campfire("prop.campfire"));
            a.Add("prop.seed", () => Props.Seed("prop.seed"));
            a.Add("prop.boulder", () => Props.Boulder("prop.boulder"));
            a.Add("prop.bolt", () => Props.Bolt("prop.bolt"));
            a.Add("prop.thorn", () => Props.Thorn("prop.thorn"));
            a.Add("prop.banner", () => Props.BannerPole("prop.banner"));
            a.Add("prop.gateleaf", () => Props.GateLeaf("prop.gateleaf"));
            a.Add("passage.mouth", () => Props.Mouth("passage.mouth"));
            a.Add("prop.lantern", () => Props.Lantern("prop.lantern"));
            a.Add("prop.minecart", () => Props.MineCart("prop.minecart"));
            a.Add("prop.bones", () => Props.Bones("prop.bones"));
            a.Add("prop.tent", () => Props.TentOld("prop.tent"));
            a.Add("prop.glasshouse", () => Props.GlassHouse("prop.glasshouse"));
            a.Add("campaign.stone", () => Props.CampaignStone("campaign.stone"));
            a.Add("menu.stone", () => Props.MenuStone("menu.stone"));
            a.Add("prop.smoke", () => Props.Smoke("prop.smoke", P.Hex(0xC9C4C6), P.Hex(0xEDEBF0)));
            a.Add("prop.smoke.dark", () => Props.Smoke("prop.smoke.dark", P.Hex(0x3A3236), P.Hex(0x6E666E)));
        }
    }
}
