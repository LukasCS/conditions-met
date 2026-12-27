// The campaigns: names and the missions that exist now. The names are the owner's and stay as they are. Read by the choice of the
// campaign (package 26). Which missions there are comes from MissionBook.
using System.Collections.Generic;

namespace CM.Core
{
    public sealed class CampaignInfo
    {
        public string Id, Name; public Race Race;
        public int Missions;                     // how many the finished game will have
        /// The missions that can be played now, in their order. Empty = "later".
        public IReadOnlyList<MissionData> Playable
        {
            get
            {
                var list = new List<MissionData>();
                if (Id == "everbanner") return list;      // the last campaign comes later. It shares its people with the first one
                foreach (var m in MissionBook.All) if (m.Race == Race) list.Add(m);
                list.Sort((a, b) => a.Number.CompareTo(b.Number));
                return list;
            }
        }
    }

    public static class Campaigns
    {
        public static readonly CampaignInfo[] All =
        {
            new CampaignInfo { Id = "harvest", Name = "The Last Light", Race = Race.Hearthfolk, Missions = 6 },
            new CampaignInfo { Id = "wood", Name = "Roots of Sorrow", Race = Race.Liraen, Missions = 6 },
            new CampaignInfo { Id = "copper", Name = "Under the Grey Peaks", Race = Race.Dorrim, Missions = 6 },
            new CampaignInfo { Id = "road", Name = "The Long Road South", Race = Race.Gorrak, Missions = 6 },
            new CampaignInfo { Id = "everbanner", Name = "The Everbanner", Race = Race.Hearthfolk, Missions = 6 }
        };

        public static CampaignInfo Of(Race race) { foreach (var c in All) if (c.Race == race) return c; return All[0]; }
    }
}
