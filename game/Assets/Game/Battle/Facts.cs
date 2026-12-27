// What the battle needs to know about kinds of units and buildings for showing them (sizes, words, who is a worker).
// Names and roles come from CM.Core.Peoples, numbers from CM.Core.Rules, costs from the simulation. Nothing here names the kinds of one people
// where a role is enough.
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.Battle
{
    internal static class Facts
    {
        static readonly Dictionary<BuildingKind, UnitKind[]> trained = new Dictionary<BuildingKind, UnitKind[]>();

        /// What this people can build up to the last age of the mission, in the order of the palm.
        public static List<BuildingKind> Buildable(Race race, int lastAge)
        {
            List<BuildingKind> all = Peoples.BuiltBy(race);
            all.RemoveAll(k => Rules.Of(k).Age > lastAge);
            return all;
        }

        public static UnitKind[] Trains(BuildingKind kind)
        {
            if (!trained.TryGetValue(kind, out UnitKind[] list)) trained[kind] = list = Peoples.TrainedAt(kind).ToArray();
            return list;
        }

        public static int AgeOf(BuildingKind kind) => Rules.Of(kind).Age;
        public static int AgeOf(UnitKind kind) => Rules.Of(kind).Age;
        /// Side length on the ground in metres.
        public static float SizeOf(BuildingKind kind) => Rules.Of(kind).Size;

        public static BuildingRole RoleOf(BuildingKind kind) => Peoples.Of(kind)?.Role ?? BuildingRole.House;
        public static UnitRole RoleOf(UnitKind kind) => Peoples.Of(kind)?.Role ?? UnitRole.Foot;
        public static Race RaceOf(BuildingKind kind) => Peoples.Of(kind)?.Race ?? Race.Hearthfolk;
        public static Race RaceOf(UnitKind kind) => Peoples.Of(kind)?.Race ?? Race.Hearthfolk;
        public static bool Is(BuildingKind kind, BuildingRole role) => RoleOf(kind) == role;
        public static bool Walks(BuildingKind kind) => Rules.Of(kind).Walk != BuildingWalk.Never;

        public static string NameOf(BuildingKind kind) => Peoples.Of(kind)?.Name ?? kind.ToString();
        public static string NameOf(UnitKind kind) => Peoples.Of(kind)?.Name ?? kind.ToString();
        public static string NameOf(ResourceKind kind) => kind == ResourceKind.None ? "" : kind.ToString();
        public static string NameOfAge(int age) => Rules.AgeCost(age).Name ?? "";

        public static bool Worker(UnitKind kind) => RoleOf(kind) == UnitRole.Worker;
        /// Carts and herd beasts do their work alone: a sweep does not take them.
        public static bool Alone(UnitKind kind) { UnitRole r = RoleOf(kind); return r == UnitRole.Cart || r == UnitRole.Beast; }
        public static bool Soldier(UnitKind kind) => !Worker(kind) && !Alone(kind);
        public static bool Mounted(UnitKind kind) => RoleOf(kind) == UnitRole.Mounted || kind == UnitKind.Knight;
        /// Machines, giants and trees: heavy steps, and nobody throws them far.
        public static bool Big(UnitKind kind) => Rules.Exists(kind) && Rules.Of(kind).Radius >= 1.35f;

        public static float HeightOf(UnitKind kind)
        {
            switch (kind)
            {
                case UnitKind.Troll: return 4.5f;
                case UnitKind.Rider: case UnitKind.Knight: case UnitKind.StagRider: return 2.5f;
                case UnitKind.FangRider: case UnitKind.BoarRider: return 2.2f;
                case UnitKind.Avatar: case UnitKind.Bannerlord: return 2.8f;
                case UnitKind.Skrit: case UnitKind.Slinger: return 1.1f;
                case UnitKind.GorrakWarrior: case UnitKind.Herder: case UnitKind.Drummer: return 2.1f;
                case UnitKind.Grower: case UnitKind.Bladedancer: case UnitKind.Thornspear: case UnitKind.Longbow: return 2.1f;
                case UnitKind.Miner: case UnitKind.Axeguard: case UnitKind.Pikeguard: case UnitKind.Bolter: return 1.4f;
                case UnitKind.WalkingTree: return 5;
                case UnitKind.ElderTree: return 7;
                case UnitKind.StoneGiant: return 6;
                case UnitKind.Thunderhorn: return 4.5f;
                case UnitKind.Ram: case UnitKind.RootRam: case UnitKind.TradeCart: return 2.4f;
                case UnitKind.OreCart: case UnitKind.HerdBeast: return 1.7f;
                case UnitKind.Trebuchet: case UnitKind.StoneCaster: case UnitKind.RockThrower: return 3.6f;
                default: return 1.8f;
            }
        }

        public static float FootRing(UnitKind kind)
        {
            if (kind == UnitKind.Troll) return 2.4f;
            if (kind == UnitKind.Avatar) return 1.5f;
            float r = Rules.Exists(kind) ? Rules.Of(kind).Radius : 0.6f;
            return r <= 0.6f ? 1.05f : r <= 1 ? 1.6f : r * 1.55f;
        }

        /// Seconds between two hits. The picture of a hit is played once in this time.
        public static float HitEvery(UnitKind kind) => Rules.Exists(kind) ? Rules.Of(kind).Every : 2;

        /// What flies when this unit shoots.
        public static Missile Shoots(UnitKind kind)
        {
            switch (RoleOf(kind))
            {
                case UnitRole.Siege: case UnitRole.Heavy: case UnitRole.Legend: return Missile.Boulder;
                default: return OfRace(RaceOf(kind));
            }
        }
        public static Missile Shoots(BuildingKind kind) => OfRace(RaceOf(kind));
        static Missile OfRace(Race race) => race == Race.Gorrak ? Missile.Stone : race == Race.Dorrim ? Missile.Bolt : race == Race.Liraen ? Missile.Thorn : Missile.Arrow;

        public static string HitSound(UnitKind by, bool building)
        {
            UnitRole role = RoleOf(by);
            if (role == UnitRole.Siege || role == UnitRole.Legend) return "hit.siege";
            if (role == UnitRole.Ranged) return RaceOf(by) == Race.Hearthfolk || RaceOf(by) == Race.Liraen ? "hit.arrow" : RaceOf(by) == Race.Dorrim ? "hit.bolt" : "hit.stone";
            return role == UnitRole.Heavy && by != UnitKind.Knight || building ? "hit.stone" : "hit.blade";
        }

        public static string Say(RefuseReason reason)
        {
            switch (reason)
            {
                case RefuseReason.NotEnoughFood: return "Not enough food";
                case RefuseReason.NotEnoughWood: return "Not enough wood";
                case RefuseReason.NotEnoughGold: return "Not enough gold";
                case RefuseReason.NotEnoughStone: return "Not enough stone";
                case RefuseReason.PopulationFull: return "Build more houses";
                case RefuseReason.Cooldown: return "Not ready yet";
                case RefuseReason.NotReady: return "Not ready yet";
                case RefuseReason.Locked: return "Not learned yet";
                case RefuseReason.Blocked: return "No place here";
                case RefuseReason.WrongTarget: return "Not possible";
                case RefuseReason.NeedsAge: return "Needs a later age";
                case RefuseReason.TooCloseToEnemy: return "Enemy too near";
                case RefuseReason.NotThisPeople: return "Your people do not do this";
                default: return "Not possible";
            }
        }
        public static string NeedsAge(int age) => "Needs " + NameOfAge(age);
    }

    internal enum Missile { Arrow, Stone, Bolt, Thorn, Boulder }

    /// Colours of DESIGN.md 12.2.
    internal static class Paint
    {
        public static readonly Color32 Gold = new Color32(0xF2, 0xC1, 0x4E, 255), Warm = new Color32(0xFF, 0xB4, 0x5E, 255), Wood = new Color32(0x7A, 0x4A, 0x2B, 255),
            Wind = new Color32(0xBF, 0xF4, 0xFF, 255), Fire = new Color32(0xFF, 0x6A, 0x2A, 255), Heal = new Color32(0x6B, 0xFF, 0x8F, 255),
            Enemy = new Color32(0xB2, 0x3A, 0xE0, 255), Grey = new Color32(0xA9, 0xAF, 0xB5, 255), Night = new Color32(0x2A, 0x23, 0x50, 255),
            Red = new Color32(0xE0, 0x3A, 0x30, 255), Cold = new Color32(0x58, 0xA8, 0xFF, 255), White = new Color32(255, 250, 240, 255),
            Straw = new Color32(0xD9, 0xB2, 0x5C, 255), Dust = new Color32(0xB8, 0xA0, 0x7C, 255), Smoke = new Color32(0x8A, 0x86, 0x90, 255),
            Soft = new Color32(0xDD, 0xE2, 0xEC, 255),      // quiet words
            Leaf = new Color32(0x9F, 0xD8, 0x5E, 255), Copper = new Color32(0xE2, 0x8A, 0x4C, 255), Stone = new Color32(0xB9, 0xC2, 0xCC, 255), Snow = new Color32(0xF2, 0xF7, 0xFF, 255);

        public static Color32 Of(PowerKind power) => power == PowerKind.Wind ? Wind : power == PowerKind.Heal ? Heal : Fire;
        public static Color32 Of(ResourceKind kind) => kind == ResourceKind.Gold ? Gold : kind == ResourceKind.Wood ? new Color32(0xC9, 0x8A, 0x52, 255) : kind == ResourceKind.Stone ? Stone : new Color32(0xF0, 0x86, 0x6A, 255);

        public static Color32 With(this Color32 c, float alpha) { c.a = (byte)Mathf.Clamp(alpha * 255f, 0, 255); return c; }
    }
}
