// Assets/Game/Contracts/Ids.cs
// The names that more than one package uses. Taken from DESIGN.md 3, 12.3 and 12.4. Only the lead changes this file.
using System.Collections.Generic;
using CM.Core;

namespace CM.Contracts
{
    /// Order of play. StoryStages.Create() returns all of them except S12. CM.App puts BattleStage (S12) between S11 and S13.
    /// S10 is the choice of race: four banners, one can be taken, the other three are marked "later".
    public static class StageIds
    {
        public const string Fitting = "S0", Room = "S1", TenYears = "S2", Update = "S3", Drink = "S4", HeartAttack = "S5",
            Dark = "S6", Letters = "S7", Goddess = "S8", Gifts = "S9", Race = "S10", AboveTheWorld = "S11",
            Battle = "S12", End = "S13", Return = "RETURN";

        public static readonly IReadOnlyList<string> Story = new[]
            { Fitting, Room, TenYears, Update, Drink, HeartAttack, Dark, Letters, Goddess, Gifts, Race, AboveTheWorld, End };
    }

    /// Model ids for IArt.Create. Every building has ".1" (Hearth Age) and ".2" (Banner Age), also when both look the same.
    /// Hands: the created object has 26 child objects (at any depth) with the names of HandJoint. HandView moves them.
    public static class ArtIds
    {
        public const string HandLeft = "hand.left", HandRight = "hand.right";

        /// Hand of the hero with the look of a gift. GiftKind.None gives the plain hand.
        public static string Hand(Side side, GiftKind gift)
        {
            string id = side == Side.Left ? HandLeft : HandRight;
            return gift == GiftKind.None ? id : id + ".gift" + (int)gift;
        }

        /// See-through hand that shows a gesture (S8 and the tutorial).
        public static string GhostHand(Side side) => (side == Side.Left ? HandLeft : HandRight) + ".ghost";

        public static string Gift(GiftKind gift) => "gift." + (int)gift;

        public static string Unit(UnitKind kind)
        {
            switch (kind)
            {
                case UnitKind.Villager: return "unit.villager";
                case UnitKind.Swordsman: return "unit.swordsman";
                case UnitKind.Spearman: return "unit.spearman";
                case UnitKind.Archer: return "unit.archer";
                case UnitKind.Rider: return "unit.rider";
                case UnitKind.Avatar: return "unit.avatar";
                case UnitKind.Skrit: return "unit.skrit";
                case UnitKind.Slinger: return "unit.slinger";
                case UnitKind.GorrakWarrior: return "unit.gorrak";
                case UnitKind.FangRider: return "unit.fangrider";
                case UnitKind.Troll: return "unit.troll";
                default: return "unit.unknown";
            }
        }

        public static string Building(BuildingKind kind, int age)
        {
            string name;
            switch (kind)
            {
                case BuildingKind.Hall: name = "hall"; break;
                case BuildingKind.House: name = "house"; break;
                case BuildingKind.Storehouse: name = "storehouse"; break;
                case BuildingKind.Farm: name = "farm"; break;
                case BuildingKind.Barracks: name = "barracks"; break;
                case BuildingKind.ArcheryRange: name = "range"; break;
                case BuildingKind.Stable: name = "stable"; break;
                case BuildingKind.Watchtower: name = "tower"; break;
                case BuildingKind.WarTotem: name = "totem"; break;
                case BuildingKind.EnemyHut: name = "hut"; break;
                default: name = "unknown"; break;
            }
            return "building." + name + (age >= 2 ? ".2" : ".1");
        }

        public static readonly IReadOnlyList<string> All = MakeAll();

        static List<string> MakeAll()
        {
            var ids = new List<string>();
            foreach (UnitKind k in System.Enum.GetValues(typeof(UnitKind))) ids.Add(Unit(k));
            foreach (BuildingKind k in System.Enum.GetValues(typeof(BuildingKind))) { ids.Add(Building(k, 1)); ids.Add(Building(k, 2)); }
            ids.AddRange(new[]
            {
                "nature.tree.a", "nature.tree.b", "nature.tree.pine", "nature.bush", "nature.gold", "nature.rock",
                "nature.sheep", "nature.bird", "nature.cloud",
                "room.shell", "room.bed", "room.desk", "room.chair", "room.monitor", "room.mouse", "room.keyboard", "room.lamp",
                "room.shelf", "room.window", "room.photo", "room.letter", "room.calendar", "room.fridge", "room.can", "room.pizzabox",
                "goddess.ysmere", "shrine.stone", "shrine.banner"
            });
            for (int g = 1; g <= 7; g++) ids.Add(Gift((GiftKind)g));
            foreach (Side side in new[] { Side.Left, Side.Right })
            {
                for (int g = 0; g <= 7; g++) ids.Add(Hand(side, (GiftKind)g));
                ids.Add(GhostHand(side));
            }
            return ids;
        }
    }

    /// Sound ids for IGameAudio.Play and SetLoop.
    public static class SoundIds
    {
        /// Not a sound: SetLoop(Muffled, true, amount) makes everything sound as if it were under water (S5).
        /// SetLoop(Muffled, false) ends it.
        public const string Muffled = "mix.muffled";

        public static readonly IReadOnlyList<string> All = new[]
        {
            "ui.hover", "ui.pick", "ui.drop", "ui.refuse", "ui.path",
            "room.rain", "room.hum", "room.click", "room.fridge", "room.can", "room.heart", "room.breath", "room.fall",
            "letters.tone", "letters.tick",
            "unit.hello", "unit.lift", "unit.job", "unit.fall",
            "hit.blade", "hit.arrow", "hit.stone",
            "work.wood", "work.gold", "work.food", "work.build",
            "building.done", "building.fall",
            "horn.enemy", "horn.age",
            "power.wind", "power.heal", "power.meteor",
            "level.up", "win", "lose", "amb.valley", "amb.river"
        };
    }
}
