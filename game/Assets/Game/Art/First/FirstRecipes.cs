// The models of the first published version, kept as they were. IArt.Create("first." + old id) shows one; nothing in the game uses them.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CM.Art.First
{
    internal static class FirstRecipes
    {
        public const string Prefix = "first.";
        static readonly Dictionary<string, Lazy<Model>> all = MakeAll();
        public static IEnumerable<string> Ids => all.Keys;

        /// Null for an unknown id.
        public static Model Find(string id) => id != null && all.TryGetValue(id, out var m) ? m.Value : null;

        /// The limits of triangles they were made for.
        static int Limit(string id) => id == "unit.avatar" || id == "unit.troll" ? 2000 : id.StartsWith("unit.") || id == "prop.straw" ? 900 : id.StartsWith("building.") || id == "prop.mill" ? 2500 : id.StartsWith("nature.") ? 400 : 3000;

        static Dictionary<string, Lazy<Model>> MakeAll()
        {
            var map = new Dictionary<string, Lazy<Model>>();
            void Add(string id, Func<Model> recipe) => map[Prefix + id] = new Lazy<Model>(() =>
            {
                Model m = Slim.Fit(recipe(), Limit(id), null);
                Kit k = m.Kit; if (k != null) for (int i = 0; i < k.Tex.Count; i++) { Vector4 t = k.Tex[i]; t.w = 0; k.Tex[i] = t; }      // no painted material: the first look
                return m;
            }, true);
            Add("unit.villager", () => Units.Villager("unit.villager")); Add("unit.swordsman", () => Units.Swordsman("unit.swordsman")); Add("unit.spearman", () => Units.Spearman("unit.spearman")); Add("unit.archer", () => Units.Archer("unit.archer"));
            Add("unit.rider", () => Units.Rider("unit.rider")); Add("unit.avatar", () => Units.Avatar("unit.avatar")); Add("unit.skrit", () => Units.Skrit("unit.skrit")); Add("unit.slinger", () => Units.Slinger("unit.slinger"));
            Add("unit.gorrak", () => Units.Gorrak("unit.gorrak")); Add("unit.fangrider", () => Units.FangRider("unit.fangrider")); Add("unit.troll", () => Units.Troll("unit.troll")); Add("unit.child", () => Units.Villager("unit.child", true)); Add("prop.straw", () => Units.Straw("prop.straw"));
            foreach (bool late in new[] { false, true })
            {
                bool l = late; string n = late ? ".2" : ".1";
                Add("building.hall" + n, () => Buildings.Hall("building.hall" + n, l)); Add("building.house" + n, () => Buildings.House("building.house" + n, l)); Add("building.storehouse" + n, () => Buildings.Storehouse("building.storehouse" + n, l));
                Add("building.farm" + n, () => Buildings.Farm("building.farm" + n, l)); Add("building.barracks" + n, () => Buildings.Barracks("building.barracks" + n, l)); Add("building.range" + n, () => Buildings.Range("building.range" + n, l));
                Add("building.stable" + n, () => Buildings.Stable("building.stable" + n, l)); Add("building.tower" + n, () => Buildings.Tower("building.tower" + n, l));
            }
            Add("building.totem.1", () => Buildings.Totem("building.totem.1")); Add("building.hut.1", () => Buildings.Hut("building.hut.1"));
            foreach (int size in new[] { 4, 6, 8, 10, 12 }) { int s = size; Add("building.site." + s, () => Buildings.Site("building.site." + s, s)); Add("building.rubble." + s, () => Buildings.Rubble("building.rubble." + s, s)); }
            Add("nature.tree.a", () => Nature.TreeA("nature.tree.a")); Add("nature.tree.b", () => Nature.TreeB("nature.tree.b")); Add("nature.tree.pine", () => Nature.Pine("nature.tree.pine")); Add("nature.bush", () => Nature.Bush("nature.bush"));
            Add("nature.gold", () => Nature.GoldRock("nature.gold")); Add("nature.rock", () => Nature.Rock("nature.rock")); Add("nature.sheep", () => Nature.Sheep("nature.sheep")); Add("nature.bird", () => Nature.Bird("nature.bird")); Add("nature.cloud", () => Nature.Cloud("nature.cloud"));
            Add("nature.stump", () => Nature.Stump("nature.stump")); Add("nature.log", () => Nature.Log("nature.log")); Add("nature.grass", () => Nature.GrassTuft("nature.grass", 0)); Add("nature.flowers", () => Nature.GrassTuft("nature.flowers", 1)); Add("nature.reed", () => Nature.GrassTuft("nature.reed", 2));
            Add("prop.arrow", () => Props.Arrow("prop.arrow")); Add("prop.slingstone", () => Props.SlingStone("prop.slingstone")); Add("prop.meteor", () => Props.Meteor("prop.meteor")); Add("prop.mill", () => Props.Mill("prop.mill")); Add("prop.washing", () => Props.Washing("prop.washing"));
            Add("prop.fence", () => Props.Fence("prop.fence")); Add("prop.cart", () => Props.Cart("prop.cart")); Add("prop.well", () => Props.Well("prop.well")); Add("prop.campfire", () => Props.Campfire("prop.campfire"));
            return map;
        }
    }
}
