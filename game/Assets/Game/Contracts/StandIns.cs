// Until a new model or sound exists, its id shows or plays an old one. So everybody can use the new ids from the first day.
// The own model (Recipes.AddAll) or sound (Synth.Make) of an id always wins: nobody needs to take a line away here.
// Work lists: ArtStore.Borrowed for package 24; for package 27 every id of SoundIds.All that Synth.Make has no case for.
using System.Collections.Generic;
using CM.Core;

namespace CM.Contracts
{
    public static class StandIns
    {
        // These two come first: static fields are made in the order in which they stand here, and MakeArt needs them.
        static readonly HashSet<string> OldUnits = new HashSet<string> { "unit.villager", "unit.swordsman", "unit.spearman", "unit.archer", "unit.rider", "unit.avatar",
            "unit.skrit", "unit.slinger", "unit.gorrak", "unit.fangrider", "unit.troll" };
        static readonly HashSet<string> OldBuildings = new HashSet<string> { "building.hall", "building.house", "building.storehouse", "building.farm", "building.barracks",
            "building.range", "building.stable", "building.tower", "building.totem", "building.hut" };

        static readonly Dictionary<string, string> art = MakeArt(), sound = MakeSound();

        /// The model that is shown for this id as long as it has none, or null for an old id.
        public static string Art(string id) => id != null && art.TryGetValue(id, out string other) ? other : null;
        /// The sound that is played for this id as long as it has none, or null for an old id.
        public static string Sound(string id) => id != null && sound.TryGetValue(id, out string other) ? other : null;

        static string Model(UnitRole role)
        {
            switch (role)
            {
                case UnitRole.Foot: return "unit.swordsman";
                case UnitRole.Spear: return "unit.spearman";
                case UnitRole.Ranged: return "unit.archer";
                case UnitRole.Mounted: case UnitRole.Cart: return "unit.rider";
                case UnitRole.Heavy: case UnitRole.Legend: case UnitRole.Hero: return "unit.avatar";
                case UnitRole.Siege: return "unit.troll";
                case UnitRole.Raider: return "unit.skrit";
                case UnitRole.Beast: return "unit.fangrider";
                default: return "unit.villager";
            }
        }

        static string Model(BuildingRole role)
        {
            switch (role)
            {
                case BuildingRole.Hall: case BuildingRole.Wonder: return "building.hall";
                case BuildingRole.House: return "building.house";
                case BuildingRole.Store: case BuildingRole.Market: return "building.storehouse";
                case BuildingRole.Farm: return "building.farm";
                case BuildingRole.Range: return "building.range";
                case BuildingRole.Stable: return "building.stable";
                case BuildingRole.Tower: case BuildingRole.Wall: case BuildingRole.Gate: return "building.tower";
                case BuildingRole.Camp: return "building.hut";
                case BuildingRole.Totem: return "building.totem";
                default: return "building.barracks";
            }
        }

        static Dictionary<string, string> MakeArt()
        {
            var map = new Dictionary<string, string>();
            foreach (UnitInfo u in Peoples.Units) if (!OldUnits.Contains(u.ArtId)) map[u.ArtId] = Model(u.Role);
            foreach (BuildingInfo b in Peoples.Buildings)
            {
                bool old = OldBuildings.Contains(b.ArtId);
                string other = old ? b.ArtId : Model(b.Role);
                if (!old) { map[b.ArtId + ".1"] = other + ".1"; map[b.ArtId + ".2"] = other + ".2"; }
                map[b.ArtId + ".3"] = other + ".2";
            }
            void Add(string other, params string[] ids) { foreach (string id in ids) map[id] = other; }
            Add("nature.rock", "nature.stone", "nature.crystal", "nature.glass.a", "nature.glass.b", "nature.icicle", "prop.bones");
            Add("nature.bush", "nature.seedling", "nature.bush.dry", "nature.mushroom", "nature.fern");
            Add("nature.tree.pine", "nature.tree.snow", "nature.tree.glass");
            Add("nature.tree.a", "nature.tree.giant");
            Add("nature.tree.b", "nature.tree.dead");
            Add("prop.slingstone", "prop.seed", "prop.boulder");
            Add("prop.arrow", "prop.bolt", "prop.thorn");
            Add("shrine.banner.1", "prop.banner");
            Add("prop.fence", "prop.gateleaf");
            Add("prop.well", "passage.mouth", "prop.lantern");
            Add("nature.log", "root.feet");
            Add("unit.fangrider", "beast.giant");
            Add("building.site.4", "building.site.2");
            Add("building.rubble.4", "building.rubble.2");
            Add("prop.cart", "prop.minecart");
            Add("building.hut.1", "prop.tent", "prop.glasshouse");
            Add("shrine.stone", "campaign.stone");
            Add("room.keyboard", "menu.stone");
            return map;
        }

        static Dictionary<string, string> MakeSound()
        {
            var map = new Dictionary<string, string>();
            void Add(string other, params string[] ids) { foreach (string id in ids) map[id] = other; }
            Add("unit.hello", "unit.hello.liraen", "unit.hello.dorrim", "unit.hello.gorrak");
            Add("hit.stone", "unit.step.big", "hit.siege");
            Add("unit.lift", "unit.thrown");
            Add("unit.fall", "unit.land");
            Add("hit.arrow", "hit.bolt", "hit.thorn");
            Add("work.gold", "work.stone", "tunnel.dig");
            Add("work.food", "work.grow", "work.herd", "tree.plant", "tunnel.walk");
            Add("work.wood", "building.rise", "building.walk", "gate.move", "tree.wake");
            Add("work.build", "wall.build");
            Add("building.done", "building.settle", "tunnel.open", "banner.raise");
            Add("building.fall", "building.stamp", "weather.thunder");
            Add("horn.enemy", "drum.war");
            Add("level.up", "goal.done", "music.title", "music.dark", "music.goddess");
            Add("ui.refuse", "goal.failed");
            Add("letters.tick", "goal.hint", "menu.save");
            Add("ui.pick", "menu.open");
            Add("room.rain", "weather.rain", "weather.storm", "amb.cave");
            Add("amb.valley", "amb.night", "amb.forest", "amb.steppe", "music.hearth.peace", "music.liraen.peace", "music.dorrim.peace", "music.gorrak.peace");
            Add("room.hum", "weather.snow", "amb.snow", "amb.glass", "music.hearth.war", "music.liraen.war", "music.dorrim.war", "music.gorrak.war");
            return map;
        }
    }
}
