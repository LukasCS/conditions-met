// Names and sentences of the seven gifts (the owner's list), as data for every package that shows them.
using System.Collections.Generic;

namespace CM.Core
{
    public sealed class GiftInfo
    {
        public GiftKind Kind;
        public string Name, Effect;
    }

    public static class GiftText
    {
        public static readonly IReadOnlyList<GiftInfo> All = new[]
        {
            new GiftInfo { Kind = GiftKind.StormSovereign, Name = "Storm Sovereign", Effect = "Wind recharges 3 times faster and pushes twice as far." },
            new GiftInfo { Kind = GiftKind.HandsOfPlenty, Name = "Hands of Plenty", Effect = "Workers gather twice as fast." },
            new GiftInfo { Kind = GiftKind.LegionsCall, Name = "Legion's Call", Effect = "You start with 8 soldiers and 4 archers." },
            new GiftInfo { Kind = GiftKind.DivineBulwark, Name = "Divine Bulwark", Effect = "Buildings have 3 times the health and your Hall shoots 3 times harder." },
            new GiftInfo { Kind = GiftKind.AvatarOfWar, Name = "Avatar of War", Effect = "A hero unit that grows with your level." },
            new GiftInfo { Kind = GiftKind.ChronoVeil, Name = "Chrono Veil", Effect = "All enemies move and attack 35% slower." },
            new GiftInfo { Kind = GiftKind.OathOfRebirth, Name = "Oath of Rebirth", Effect = "Fallen soldiers rise again at your Hall, once each." },
        };

        /// Null for GiftKind.None.
        public static GiftInfo Of(GiftKind kind)
        {
            foreach (var g in All) if (g.Kind == kind) return g;
            return null;
        }
    }
}
