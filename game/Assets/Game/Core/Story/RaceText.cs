// The four races and their first campaign for the choice at the shrine (S10). A race can be led when its first mission exists.
// Names and words from docs/STORY_SCRIPT.md 1.2.
using System.Collections.Generic;

namespace CM.Core
{
    public sealed class RaceInfo
    {
        public Race Race;
        public string Name, Kind, People, Campaign;
        /// The first mission of its campaign is there. FirstValley = the land of that mission, null when there is none yet.
        public bool Playable => MissionBook.Has(Peoples.MissionId(Race, 1));
        public string FirstValley => Playable ? MissionBook.Of(Peoples.MissionId(Race, 1)).ValleyId : null;
        public string ClothHex, SignHex;      // colours of the banner
    }

    public static class RaceText
    {
        public const string Later = "later";

        public static readonly IReadOnlyList<RaceInfo> All = new[]
        {
            new RaceInfo { Race = Race.Hearthfolk, Name = "Hearthfolk", Kind = "Humans", People = "Balanced humans.",
                Campaign = "The Last Light", ClothHex = "#B4322E", SignHex = "#F2C14E" },
            new RaceInfo { Race = Race.Liraen, Name = "Liraen", Kind = "Forest elves", People = "Fast forest folk. Long-range archers, fragile melee.",
                Campaign = "Roots of Sorrow", ClothHex = "#3E7A46", SignHex = "#D8E6A0" },
            new RaceInfo { Race = Race.Dorrim, Name = "Dorrim", Kind = "Mountain dwarves", People = "Tough and slow. Heavy armor, rich gold mining.",
                Campaign = "Under the Grey Peaks", ClothHex = "#3B5C8C", SignHex = "#D88A4A" },
            new RaceInfo { Race = Race.Gorrak, Name = "Gorrak", Kind = "Raiders from the north", People = "They carry their villages with them.",
                Campaign = "The Long Road South", ClothHex = "#5A3A78", SignHex = "#C9BFA6" },
        };

        public static RaceInfo Of(Race race)
        {
            foreach (var r in All) if (r.Race == race) return r;
            return All[0];
        }
    }
}
