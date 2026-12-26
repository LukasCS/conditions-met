// What a valley shows beside its rules: roads, the hamlet, fields, sheep, smoke. Everything with a rule comes from the simulation:
// heights, river, lake and crossings from ValleyMap, trees and gold from NodeState, buildings from the battle.
using System.Collections.Generic;
using CM.Core;

namespace CM.World
{
    /// A round place that is kept flat or is painted in its own way.
    internal readonly struct Spot
    {
        public readonly V2 Pos; public readonly float Radius;
        public Spot(float x, float z, float radius) { Pos = new V2(x, z); Radius = radius; }
    }

    internal readonly struct Field
    {
        public readonly V2 Pos; public readonly float HalfX, HalfZ; public readonly int Crop; public readonly bool Rows90;
        public Field(float x, float z, float halfX, float halfZ, int crop, bool rows90) { Pos = new V2(x, z); HalfX = halfX; HalfZ = halfZ; Crop = crop; Rows90 = rows90; }
    }

    internal readonly struct Thing
    {
        public readonly string Id; public readonly float X, Z, Yaw, Scale;
        public Thing(string id, float x, float z, float yaw, float scale = 1f) { Id = id; X = x; Z = z; Yaw = yaw; Scale = scale; }
    }

    internal sealed class ValleyLook
    {
        public int Seed = 1;
        public V2[][] Roads = System.Array.Empty<V2[]>();
        public Spot Village, Camp;                          // Radius 0 = none
        public Spot[] Flat = System.Array.Empty<Spot>();    // outside the play area, no hills there
        public Field[] Fields = System.Array.Empty<Field>();
        public Thing[] Things = System.Array.Empty<Thing>();
        public Spot[] Sheep = System.Array.Empty<Spot>();
        public Spot[] Children = System.Array.Empty<Spot>();
        public Thing[] Smoke = System.Array.Empty<Thing>();  // Id "village" or "camp", Scale = size

        public static ValleyLook For(string valleyId) =>
            valleyId == "hearthmere" ? Hearthmere() : new ValleyLook { Seed = Hash(valleyId) };

        static int Hash(string text)
        {
            int h = 17;
            foreach (char c in text ?? "") h = h * 31 + c;
            return h & 0xffff;
        }

        static ValleyLook Hearthmere() => new ValleyLook
        {
            Seed = 11,
            Roads = new[]
            {
                new[] { new V2(66, 66), new V2(78, 90), new V2(98, 113), new V2(110, 130), new V2(122, 146), new V2(150, 176), new V2(186, 188), new V2(200, 200) },
                new[] { new V2(66, 66), new V2(56, 96), new V2(52, 128), new V2(56, 152), new V2(60, 165), new V2(66, 180), new V2(100, 196), new V2(150, 206), new V2(186, 200) },
                new[] { new V2(66, 66), new V2(110, 58), new V2(160, 42), new V2(194, 38), new V2(205, 50), new V2(214, 62), new V2(222, 96), new V2(208, 150), new V2(200, 186) },
                new[] { new V2(60, 60), new V2(48, 92), new V2(34, 110) },
                new[] { new V2(66, 66), new V2(60, 34), new V2(56, 2), new V2(52, -22), new V2(30, -40), new V2(-20, -90), new V2(-160, -190), new V2(-420, -330) }
            },
            Village = new Spot(62, 62, 17),
            Camp = new Spot(198, 200, 34),
            Flat = new[] { new Spot(48, -34, 34), new Spot(-34, 52, 22), new Spot(118, -26, 24), new Spot(-6, -62, 26) },
            Fields = new[]
            {
                new Field(88, -28, 11, 8, 0, false), new Field(88, -48, 11, 9, 1, false), new Field(112, -30, 9, 13, 2, true),
                new Field(-8, -52, 12, 8, 1, true), new Field(-10, -74, 13, 10, 0, true), new Field(12, -72, 7, 11, 2, false), new Field(134, -24, 9, 9, 0, true)
            },
            Things = new[]
            {
                new Thing("prop.mill", -32, 54, 100), new Thing("building.house.1", -26, 38, -60),
                new Thing("building.house.1", 36, -26, 30), new Thing("building.house.1", 62, -24, -25), new Thing("building.house.1", 32, -46, 80),
                new Thing("building.house.1", 58, -48, 180), new Thing("building.storehouse.1", 45, -56, 165), new Thing("building.house.1", 104, -10, 10),
                new Thing("prop.washing", 46, -22, 20), new Thing("prop.washing", 66, -36, 95), new Thing("prop.washing", -20, 44, 60),
                new Thing("prop.well", 47, -36, 0), new Thing("prop.cart", 55, -34, 140), new Thing("prop.cart", 98, -18, 40),
                new Thing("prop.fence", 20, -26, 0), new Thing("prop.fence", 100, -40, 90), new Thing("prop.fence", 122, -14, 0), new Thing("prop.fence", 74, -18, 0)
            },
            Sheep = new[] { new Spot(122, -20, 8), new Spot(-34, 70, 9), new Spot(18, -22, 7) },
            Children = new[] { new Spot(50, -30, 5), new Spot(-22, 48, 4) },
            Smoke = new[]
            {
                new Thing("village", 36.5f, -26, 0), new Thing("village", 58, -48, 0), new Thing("village", -26, 38, 0),
                new Thing("camp", 192, 206, 0, 1.7f), new Thing("camp", 208, 194, 0, 1.4f)
            }
        };
    }
}
