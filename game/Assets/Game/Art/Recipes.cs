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

        public static bool IsEnemy(string id) => id == "unit.skrit" || id == "unit.slinger" || id == "unit.gorrak" || id == "unit.fangrider" || id == "unit.troll";

        /// Triangles at most, DESIGN.md 12.3. The room has 60,000 for everything together and stays below it without help.
        public static int Limit(string id)
        {
            if (id == "unit.avatar" || id == "unit.troll") return 2000;
            if (id.StartsWith("unit.") || id == "prop.straw") return 900;
            if (id.StartsWith("building.") || id == "prop.mill") return 2500;
            if (id.StartsWith("nature.")) return 400;
            if (id.StartsWith("room.")) return int.MaxValue;
            if (id == "goddess.ysmere") return 25000;
            if (id.StartsWith("hand.") || id == "shrine.floor") return 6000;
            return 3000;
        }

        /// Where a model needs its small parts most. Null = everywhere the same.
        public static Func<Vector3, float> Care(string id)
        {
            // The front of the skirt keeps every row: standing it is almost flat, but kneeling it bends over the knee.
            if (id == "goddess.ysmere") return p => p.y > 0.10f && p.y < 1.45f && p.z > 0.03f && Mathf.Abs(p.x) < p.z * 0.95f ? 100 : p.z > 0.05f && Mathf.Abs(p.x) < 0.095f && Mathf.Abs(p.y - Goddess.EyeStand) < 0.040f ? 100 : p.y > 2.30f && p.z > 0.02f && Mathf.Abs(p.x) < 0.10f ? 7 : p.y > 2.25f ? 3 : Mathf.Abs(p.x) > 0.30f && p.y > 1.05f && p.y < 1.45f && p.z > -0.05f ? 3.5f : 1;      // face, head, hands
            return null;
        }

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
            foreach (int size in new[] { 4, 6, 8, 10, 12 })
            {
                int s = size;
                a.Add("building.site." + s, () => Buildings.Site("building.site." + s, s));
                a.Add("building.rubble." + s, () => Buildings.Rubble("building.rubble." + s, s));
            }
            a.Add("nature.tree.a", () => Nature.TreeA("nature.tree.a"));
            a.Add("nature.tree.b", () => Nature.TreeB("nature.tree.b"));
            a.Add("nature.tree.pine", () => Nature.Pine("nature.tree.pine"));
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
        }
    }
}
