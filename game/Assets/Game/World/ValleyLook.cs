// What a valley shows beside its rules: roads, the hamlet, fields, sheep, smoke. Everything with a rule comes from the simulation:
// heights, river, lake and crossings from ValleyMap, trees and gold from NodeState, buildings from the battle.
// Hearthmere is made by hand. For every other valley the look comes from its data: roads are found from place to place, never through rock or water.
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
        public ClimateLook Climate = ClimateLook.Of(CM.Core.Climate.Meadow);
        public V2[][] Roads = System.Array.Empty<V2[]>();
        public Spot Village, Camp;                          // Radius 0 = none
        public Spot[] Flat = System.Array.Empty<Spot>();    // outside the play area, no hills there
        public Field[] Fields = System.Array.Empty<Field>();
        public Thing[] Things = System.Array.Empty<Thing>();
        public Spot[] Sheep = System.Array.Empty<Spot>();
        public Spot[] Children = System.Array.Empty<Spot>();
        public Thing[] Smoke = System.Array.Empty<Thing>();  // Id "village" or "camp", Scale = size

        public static ValleyLook For(string valleyId, ValleyMap map = null)
        {
            if (valleyId == "hearthmere") return Hearthmere();
            var look = new ValleyLook { Seed = Hash(valleyId) };
            if (map == null) return look;
            var d = map.Data;
            look.Climate = ClimateLook.Of(d.Climate);
            look.Village = new Spot(d.Hall.X, d.Hall.Z, 11);
            look.Camp = new Spot(d.Totem.X, d.Totem.Z, d.Caves.Length > 0 ? 18 : 24);
            var roads = new List<V2[]>();
            void Road(V2 from, V2 to) { var r = Way(map, from, to, look.Seed + roads.Count); if (r != null) roads.Add(r); }
            Road(d.HallRally, d.CampGate);
            if (d.Gold.Length > 0) Road(d.HallRally, d.Gold[0]);
            foreach (var c in d.Crossings) if (c.R > 0 && roads.Count < 5) Road(d.HallRally, c.Centre);
            look.Roads = roads.ToArray();
            look.Things = Leftovers(map, look);
            return look;
        }

        // Things of travellers around the play area: they tell what kind of land this is. Never inside the play area.
        static Thing[] Leftovers(ValleyMap map, ValleyLook look)
        {
            string[] ids;
            switch (map.Data.Climate)
            {
                case CM.Core.Climate.CopperMountain: ids = new[] { "prop.minecart", "prop.lantern", "prop.cart" }; break;
                case CM.Core.Climate.Steppe: ids = new[] { "prop.tent", "prop.bones", "prop.cart" }; break;
                case CM.Core.Climate.GlassEdge: ids = new[] { "prop.bones", "prop.cart", "prop.glasshouse" }; break;
                case CM.Core.Climate.DeepForest: ids = new[] { "prop.lantern", "nature.log", "nature.stump" }; break;
                default: ids = new[] { "prop.cart", "prop.fence", "prop.tent" }; break;
            }
            var list = new List<Thing>();
            for (int i = 0; i < 40 && list.Count < 9; i++)
            {
                float a = Noise.Pick(look.Seed + i, 3) * 4, t = Noise.Pick(look.Seed + i, 4) * 256, off = 7 + 14 * Noise.Pick(look.Seed + i, 5);
                float x = a < 1 ? -off : a < 2 ? 256 + off : t, z = a < 1 || a < 2 ? t : a < 3 ? -off : 256 + off;
                if (map.HasRiver && map.DistanceToRiver(x, z) < 16 || map.HasLake && map.Data.Lake.DistanceTo(x, z) < map.Data.Lake.R + 12) continue;
                bool near = false; foreach (var o in list) near |= (o.X - x) * (o.X - x) + (o.Z - z) * (o.Z - z) < 400;
                foreach (var r in map.Data.Ridges) near |= r.DistanceTo(x, z) < r.HalfWidth + 8;
                if (!near) list.Add(new Thing(ids[i % ids.Length], x, z, Noise.Pick(look.Seed + i, 6) * 360));
            }
            return list.ToArray();
        }

        static int Hash(string text)
        {
            int h = 17;
            foreach (char c in text ?? "") h = h * 31 + c;
            return h & 0xffff;
        }

        /// The path that people would walk: short, but not straight. Null when there is none (a cave, another side of a wall).
        static V2[] Way(ValleyMap map, V2 from, V2 to, int seed)
        {
            const int n = 64; const float cell = 4;
            int Cell(V2 p) => System.Math.Max(0, System.Math.Min(n - 1, (int)(p.Z / cell))) * n + System.Math.Max(0, System.Math.Min(n - 1, (int)(p.X / cell)));
            V2 At(int c) => new V2((c % n + 0.5f) * cell, (c / n + 0.5f) * cell);
            var cost = new float[n * n]; var best = new float[n * n]; var before = new int[n * n];
            for (int i = 0; i < cost.Length; i++)
            {
                V2 p = At(i); bool free = map.Walkable(p) && map.Walkable(new V2(p.X - 1.5f, p.Z)) && map.Walkable(new V2(p.X + 1.5f, p.Z)) && map.Walkable(new V2(p.X, p.Z - 1.5f)) && map.Walkable(new V2(p.X, p.Z + 1.5f));
                cost[i] = free ? 0.6f + 1.8f * Noise.Sum(p.X, p.Z, 30, 2, seed) : 1e6f; best[i] = 1e9f; before[i] = -1;
            }
            int start = Cell(from), end = Cell(to);
            var open = new SortedSet<(float, int)>(); best[start] = 0; open.Add((0, start));
            while (open.Count > 0)
            {
                var (d, c) = open.Min; open.Remove((d, c));
                if (c == end) break;
                for (int k = 0; k < 9; k++)
                {
                    int dx = k % 3 - 1, dz = k / 3 - 1, x = c % n + dx, z = c / n + dz;
                    if (k == 4 || x < 0 || z < 0 || x >= n || z >= n) continue;
                    int to2 = z * n + x; if (cost[to2] > 1e5f) continue;
                    float next = d + cost[to2] * (dx != 0 && dz != 0 ? 1.414f : 1);
                    if (next >= best[to2]) continue;
                    open.Remove((best[to2], to2)); best[to2] = next; before[to2] = c; open.Add((next, to2));
                }
            }
            if (before[end] < 0) return null;
            var cells = new List<V2>(); for (int c = end; c >= 0; c = before[c]) cells.Add(At(c));
            cells.Reverse(); cells[0] = from; cells[cells.Count - 1] = to;
            // every third point is enough, and corners become round
            var line = new List<V2> { cells[0] };
            for (int i = 3; i < cells.Count - 2; i += 3) line.Add((cells[i - 1] + cells[i] + cells[i + 1]) * (1f / 3));
            line.Add(cells[cells.Count - 1]);
            return line.ToArray();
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
