// What the battle needs to know about kinds of units and buildings for showing them (sizes, names, where things are trained).
// Numbers of the rules come from CM.Core.Rules, costs from the simulation.
using CM.Core;
using UnityEngine;

namespace CM.Battle
{
    internal static class Facts
    {
        public static readonly BuildingKind[] Buildable =
        {
            BuildingKind.House, BuildingKind.Storehouse, BuildingKind.Farm, BuildingKind.Barracks,
            BuildingKind.ArcheryRange, BuildingKind.Stable, BuildingKind.Watchtower
        };

        static readonly UnitKind[] FromHall = { UnitKind.Villager }, FromBarracks = { UnitKind.Swordsman, UnitKind.Spearman },
            FromRange = { UnitKind.Archer }, FromStable = { UnitKind.Rider }, Nothing = { };

        public static UnitKind[] Trains(BuildingKind kind)
        {
            switch (kind)
            {
                case BuildingKind.Hall: return FromHall;
                case BuildingKind.Barracks: return FromBarracks;
                case BuildingKind.ArcheryRange: return FromRange;
                case BuildingKind.Stable: return FromStable;
                default: return Nothing;
            }
        }

        public static int AgeOf(BuildingKind kind) => Rules.Of(kind).Age;
        public static int AgeOf(UnitKind kind) => Rules.Of(kind).Age;
        /// Side length on the ground in metres.
        public static float SizeOf(BuildingKind kind) => Rules.Of(kind).Size;

        public static string NameOf(BuildingKind kind)
        {
            switch (kind)
            {
                case BuildingKind.ArcheryRange: return "Archery range";
                case BuildingKind.WarTotem: return "War totem";
                case BuildingKind.EnemyHut: return "Enemy hut";
                default: return kind.ToString();
            }
        }

        public static string NameOf(UnitKind kind) => kind == UnitKind.GorrakWarrior ? "Gorrak" : kind == UnitKind.FangRider ? "Fang rider" : kind.ToString();

        public static bool Mounted(UnitKind kind) => kind == UnitKind.Rider || kind == UnitKind.FangRider;
        public static bool Soldier(UnitKind kind) => kind != UnitKind.Villager;

        public static float HeightOf(UnitKind kind)
        {
            switch (kind)
            {
                case UnitKind.Troll: return 4.5f;
                case UnitKind.Rider: return 2.5f;
                case UnitKind.FangRider: return 2.2f;
                case UnitKind.Avatar: return 2.8f;
                case UnitKind.Skrit: case UnitKind.Slinger: return 1.1f;
                case UnitKind.GorrakWarrior: return 2.1f;
                default: return 1.8f;
            }
        }

        public static float FootRing(UnitKind kind) => kind == UnitKind.Troll ? 2.4f : Mounted(kind) ? 1.6f : kind == UnitKind.Avatar ? 1.5f : 1.05f;

        /// Seconds between two hits. The picture of a hit is played once in this time.
        public static float HitEvery(UnitKind kind) => Rules.Exists(kind) ? Rules.Of(kind).Every : 2;

        public static string Say(RefuseReason reason)
        {
            switch (reason)
            {
                case RefuseReason.NotEnoughFood: return "Not enough food";
                case RefuseReason.NotEnoughWood: return "Not enough wood";
                case RefuseReason.NotEnoughGold: return "Not enough gold";
                case RefuseReason.PopulationFull: return "Build more houses";
                case RefuseReason.Cooldown: return "Not ready yet";
                case RefuseReason.Locked: return "Not learned yet";
                case RefuseReason.Blocked: return "No place here";
                case RefuseReason.WrongTarget: return "Not possible";
                case RefuseReason.NeedsAge: return "Needs Banner Age";
                case RefuseReason.TooCloseToEnemy: return "Enemy too near";
                default: return "Not possible";
            }
        }
    }

    /// Colours of DESIGN.md 12.2.
    internal static class Paint
    {
        public static readonly Color32 Gold = new Color32(0xF2, 0xC1, 0x4E, 255), Warm = new Color32(0xFF, 0xB4, 0x5E, 255), Wood = new Color32(0x7A, 0x4A, 0x2B, 255),
            Wind = new Color32(0xBF, 0xF4, 0xFF, 255), Fire = new Color32(0xFF, 0x6A, 0x2A, 255), Heal = new Color32(0x6B, 0xFF, 0x8F, 255),
            Enemy = new Color32(0xB2, 0x3A, 0xE0, 255), Grey = new Color32(0xA9, 0xAF, 0xB5, 255), Night = new Color32(0x2A, 0x23, 0x50, 255),
            Red = new Color32(0xE0, 0x3A, 0x30, 255), Cold = new Color32(0x58, 0xA8, 0xFF, 255), White = new Color32(255, 250, 240, 255),
            Straw = new Color32(0xD9, 0xB2, 0x5C, 255), Dust = new Color32(0xB8, 0xA0, 0x7C, 255), Smoke = new Color32(0x8A, 0x86, 0x90, 255),
            Soft = new Color32(0xDD, 0xE2, 0xEC, 255);      // quiet words

        public static Color32 Of(PowerKind power) => power == PowerKind.Wind ? Wind : power == PowerKind.Heal ? Heal : Fire;
        public static Color32 Of(ResourceKind kind) => kind == ResourceKind.Gold ? Gold : kind == ResourceKind.Wood ? new Color32(0xC9, 0x8A, 0x52, 255) : new Color32(0xF0, 0x86, 0x6A, 255);

        public static Color32 With(this Color32 c, float alpha) { c.a = (byte)Mathf.Clamp(alpha * 255f, 0, 255); return c; }
    }
}
