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

        // Second build. Package 26 makes these scenes in new files of CM.Story. They are not part of Story: that order is the owner's.
        /// The first thing when a save exists: go on, or begin again.
        public const string Title = "TITLE";
        /// Choice of campaign and mission, in the real world at the shrine. Never a map on a table.
        public const string Missions = "MISSIONS";
        /// Between two missions.
        public const string Between = "BETWEEN";
        public static readonly IReadOnlyList<string> Later = new[] { Title, Missions, Between };
    }

    /// Model ids for IArt.Create. An id without an own model gets the model of StandIns, never a magenta box.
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

        public static string Unit(UnitKind kind) => Peoples.Of(kind)?.ArtId ?? "unit.unknown";

        /// Every building has three looks: ".1" Hearth Age, ".2" Banner Age, ".3" Stone Crown and Everbanner Age.
        public static string Building(BuildingKind kind, int age) => (Peoples.Of(kind)?.ArtId ?? "building.unknown") + (age >= 3 ? ".3" : age == 2 ? ".2" : ".1");

        /// New in the second build, beside the units and buildings.
        static readonly string[] New =
        {
            // things of the rules
            "nature.stone", "nature.seedling", "prop.seed", "prop.boulder", "prop.bolt", "prop.thorn", "prop.banner", "prop.gateleaf",
            "passage.mouth",                      // both ends of a tunnel or cave way, 4 m wide, opens towards +Z
            "beast.giant",                        // the great beast that carries a building of the Gorrak on its back. Child "back" = where the building stands
            "root.feet",                          // under a building of the Liraen while it walks
            "building.site.2", "building.rubble.2",
            // landscapes (World asks for them)
            "nature.tree.snow", "nature.tree.giant", "nature.tree.dead", "nature.tree.glass", "nature.bush.dry", "nature.mushroom", "nature.crystal", "nature.glass.a", "nature.glass.b",
            "nature.icicle", "nature.fern", "prop.lantern", "prop.minecart", "prop.bones", "prop.tent", "prop.glasshouse",
            // choice of the mission and the menu in the war
            "campaign.stone",                     // one for each mission, to be touched
            "menu.stone"                          // one for each line of the menu: 0.24 x 0.05 m, the words are put on it
        };

        public static readonly IReadOnlyList<string> All = MakeAll();

        static List<string> MakeAll()
        {
            var ids = new List<string>();
            foreach (UnitKind k in System.Enum.GetValues(typeof(UnitKind))) ids.Add(Unit(k));
            foreach (BuildingKind k in System.Enum.GetValues(typeof(BuildingKind))) { ids.Add(Building(k, 1)); ids.Add(Building(k, 2)); ids.Add(Building(k, 3)); }
            ids.AddRange(new[]
            {
                "nature.tree.a", "nature.tree.b", "nature.tree.pine", "nature.bush", "nature.gold", "nature.rock",
                "nature.sheep", "nature.bird", "nature.cloud",
                "room.shell", "room.bed", "room.desk", "room.chair", "room.monitor", "room.mouse", "room.keyboard", "room.lamp",
                "room.shelf", "room.window", "room.photo", "room.letter", "room.calendar", "room.fridge", "room.can", "room.pizzabox",
                "goddess.ysmere", "shrine.stone", "shrine.banner"
            });
            ids.AddRange(New);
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
            "level.up", "win", "lose", "amb.valley", "amb.river",

            // second build. An id without an own sound gets that of StandIns
            "unit.hello.liraen", "unit.hello.dorrim", "unit.hello.gorrak", "unit.step.big", "unit.thrown", "unit.land",
            "hit.siege", "hit.bolt", "hit.thorn", "work.stone", "work.grow", "work.herd",
            "building.rise", "building.walk", "building.settle", "building.stamp", "wall.build", "gate.move",
            "tree.plant", "tree.wake", "tunnel.dig", "tunnel.open", "tunnel.walk", "banner.raise", "drum.war",
            "goal.done", "goal.failed", "goal.hint", "menu.open", "menu.save",
            "weather.rain", "weather.snow", "weather.storm", "weather.thunder",
            "amb.night", "amb.snow", "amb.forest", "amb.cave", "amb.steppe", "amb.glass",
            "music.title", "music.dark", "music.goddess",
            "music.hearth.peace", "music.hearth.war", "music.liraen.peace", "music.liraen.war",
            "music.dorrim.peace", "music.dorrim.war", "music.gorrak.peace", "music.gorrak.war"
        };

        /// The hello of a people. The Hearthfolk have the old one.
        public static string Hello(Race race) => race == Race.Hearthfolk ? "unit.hello" : "unit.hello." + Peoples.Id(race);
        /// A loop for SetLoop.
        public static string Music(Race race, bool war) => "music." + Peoples.Id(race) + (war ? ".war" : ".peace");
    }
}
