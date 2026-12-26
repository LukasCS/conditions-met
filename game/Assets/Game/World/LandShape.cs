// The form of the land: heights, water level, and the colours painted on it. No game objects here.
// Inside the play area (0..256) the heights are those of IValleyMap, only the river bed is made by this class.
// Outside: steep wooded hills, foothills, and two ranges of mountains (180 to 420 m high) on every side.
using CM.Core;
using UnityEngine;

namespace CM.World
{
    internal sealed class LandShape
    {
        public const float Area = 256, Highest = 420;

        public readonly IValleyMap Map;
        public readonly ValleyLook Look;
        readonly ValleyMap valley;              // null = a map without water, for example in a test
        readonly int seed;

        // river
        readonly float[] px = System.Array.Empty<float>(), pz = System.Array.Empty<float>(), along = System.Array.Empty<float>();
        public readonly float RiverHalfWidth;
        readonly Circle lake;
        public const float WaterLevel = ValleyMap.WaterLevel;
        public bool HasRiver => px.Length > 1;
        public bool HasLake => lake.R > 0;
        public Circle Lake => lake;
        public ValleyData Data => valley?.Data;
        public float RiverLength => HasRiver ? along[along.Length - 1] : 0;

        // bridge
        readonly bool hasBridge;
        readonly Vector2 bridgePos, bridgeAcross, bridgeSide;   // across = over the river, side = along the river
        readonly float bridgeA, bridgeB;                        // heights of the two ends
        public const float BridgeHalfLength = 10.5f, BridgeHalfWidth = 6.1f;

        // A match wraps the land of its valley, because buildings close cells. Behind it is the ValleyMap with river and lake.
        static ValleyMap LandOf(IValleyMap map, string valleyId)
        {
            if (map is ValleyMap own) return own;
            ValleyMap land;
            try { land = ValleyData.MapOf(valleyId); } catch (System.ArgumentException) { return null; }
            return SameHeights(map, land) ? land : null;
        }

        public static bool SameHeights(IValleyMap a, IValleyMap b)
        {
            for (int i = 0; i < 16; i++)
            {
                float x = Area * Noise.Pick(i, 1), z = Area * Noise.Pick(i, 2);
                if (Mathf.Abs(a.HeightAt(x, z) - b.HeightAt(x, z)) > 0.001f) return false;
            }
            return true;
        }

        public LandShape(IValleyMap map, ValleyLook look, string valleyId = "")
        {
            Map = map; Look = look; seed = look.Seed;
            valley = LandOf(map, valleyId);
            if (valley == null) return;
            var line = valley.RiverLine;
            px = new float[line.Count]; pz = new float[line.Count]; along = new float[line.Count];
            for (int i = 0; i < line.Count; i++)
            {
                px[i] = line[i].X; pz[i] = line[i].Z;
                if (i > 0) along[i] = along[i - 1] + (line[i] - line[i - 1]).Length;
            }
            RiverHalfWidth = valley.Data.RiverHalfWidth;
            lake = valley.Data.Lake;
            var c = valley.Data.Crossings[(int)WaveWay.Bridge];
            hasBridge = true;
            bridgePos = new Vector2(c.X, c.Z);
            RiverDistance(c.X, c.Z, out float s);
            bridgeSide = Direction(s, 9);
            bridgeAcross = new Vector2(-bridgeSide.y, bridgeSide.x);
            Vector2 a = bridgePos - bridgeAcross * BridgeHalfLength, b = bridgePos + bridgeAcross * BridgeHalfLength;
            bridgeA = valley.GroundBelow(a.x, a.y) + 0.05f; bridgeB = valley.GroundBelow(b.x, b.y) + 0.05f;
        }

        // ---------- river ----------

        public Vector2 RiverPoint(float s)
        {
            int i = 0;
            while (i < along.Length - 2 && along[i + 1] < s) i++;
            float t = Mathf.Clamp01((s - along[i]) / (along[i + 1] - along[i]));
            return new Vector2(px[i] + (px[i + 1] - px[i]) * t, pz[i] + (pz[i + 1] - pz[i]) * t);
        }

        /// Direction of the river, smoothed over the corners.
        public Vector2 Direction(float s, float over) =>
            (RiverPoint(Mathf.Min(RiverLength, s + over)) - RiverPoint(Mathf.Max(0, s - over))).normalized;

        public float RiverDistance(float x, float z, out float s)
        {
            float best = float.MaxValue; s = 0;
            for (int i = 0; i + 1 < px.Length; i++)
            {
                float dx = px[i + 1] - px[i], dz = pz[i + 1] - pz[i];
                float t = Mathf.Clamp01(((x - px[i]) * dx + (z - pz[i]) * dz) / (dx * dx + dz * dz));
                float ex = x - px[i] - dx * t, ez = z - pz[i] - dz * t, d = ex * ex + ez * ez;
                if (d < best) { best = d; s = along[i] + (along[i + 1] - along[i]) * t; }
            }
            return Mathf.Sqrt(best);
        }

        /// 1 in the middle of a ford, 0 away from it.
        public float FordAmount(float x, float z)
        {
            float amount = 0;
            for (int i = 1; HasRiver && i < valley.Data.Crossings.Length; i++)
            {
                var c = valley.Data.Crossings[i];
                amount = Mathf.Max(amount, 1 - Noise.Step(c.R - 0.5f, c.R + 3f, c.DistanceTo(x, z)));
            }
            return amount;
        }

        // ---------- heights ----------

        /// How far a point is outside the play area, 0 inside.
        public static float Outside(float x, float z)
        {
            float dx = Mathf.Max(0, Mathf.Max(-x, x - Area)), dz = Mathf.Max(0, Mathf.Max(-z, z - Area));
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        float MapGround(float x, float z) => valley != null ? valley.GroundBelow(x, z) : Map.HeightAt(x, z);

        /// The ground that is drawn. Under the bridge it is the bed of the river.
        public float Height(float x, float z)
        {
            float e = Outside(x, z);
            if (e <= 0) return MapGround(x, z);
            float rx = x - Area / 2, rz = z - Area / 2, r = Mathf.Sqrt(rx * rx + rz * rz);
            float near = 0, wide = Noise.Step(400, 620, r), h = 0;
            if (wide < 1)
            {
                // the shore of the lake is not a perfect circle
                float shore = LakeDistance(x, z);
                if (shore < 60)
                {
                    float k = 26 * Noise.Step(14, 50, e) * (1 - Noise.Step(30, 60, shore));
                    h = MapGround(x + k * (Noise.At(x, z, 48, seed + 5) - 0.5f) * 2, z + k * (Noise.At(x, z, 48, seed + 6) - 0.5f) * 2);
                }
                else h = MapGround(x, z);
                if (valley == null) h += Noise.Step(1, 80, e) * (9 + 26 * Noise.At(x, z, 95, seed + 31));
                float flat = 1;
                foreach (var f in Look.Flat)
                {
                    float dx = x - f.Pos.X, dz = z - f.Pos.Z;
                    flat = Mathf.Min(flat, Noise.Step(f.Radius * 0.7f, f.Radius * 2.9f, Mathf.Sqrt(dx * dx + dz * dz)));
                }
                if (flat < 1) h = Mathf.Lerp(MapGround(Mathf.Clamp(x, 0, Area), Mathf.Clamp(z, 0, Area)) * (1 - 0.5f * Noise.Step(0, 30, e)), h, flat);
                near = h;
            }
            if (wide > 0) h = Mathf.Lerp(near, Mountains(x, z, r), wide);
            if (HasRiver && wide > 0)
            {
                float d = RiverDistance(x, z, out _), half = RiverHalfWidth;
                if (d < half + 9) h = Mathf.Lerp(-1.9f + 1.2f * Noise.Step(half * 0.4f, half, d), h, Noise.Step(half - 0.5f, half + 9, d));
            }
            return h;
        }

        /// Metres to the shore, below 0 in the lake.
        public float LakeDistance(float x, float z) => HasLake ? lake.DistanceTo(x, z) - lake.R : 1e9f;

        // Foothills and two chains of mountains with crests and side valleys. ValleyMap has mountains too, but as smooth rings;
        // the ground near the play area is always the ground of the map.
        float Mountains(float x, float z, float r)
        {
            float river = HasRiver ? RiverDistance(x, z, out _) : 1e9f;
            float open = Noise.Step(8, 90, river);
            float h = 2 + open * (62 * Noise.Sum(x, z, 230, 4, seed + 41) - 10) * (1 - 0.6f * Noise.Step(1250, 1980, r));
            float first = Noise.Step(560, 900, r) * (1 - Noise.Step(1010, 1420, r));
            if (first > 0) h += first * Noise.Step(20, 260, river) * (34 + 300 * Crests(x, z));
            float second = Noise.Step(1250, 1980, r) * (1 - 0.75f * Noise.Step(2450, 3000, r));
            if (second > 0) h += second * (190 + 330 * Noise.Ridge(x, z, 780, 6, seed + 71));
            return Mathf.Min(Mathf.Max(h, 0.5f), Highest - 3 * Noise.At(x, z, 40, 3));
        }

        // The middle of four places, so that a crest never becomes a thin needle.
        float Crests(float x, float z)
        {
            const float apart = 15;
            return 0.25f * (Noise.Ridge(x - apart, z, 520, 5, seed + 61) + Noise.Ridge(x + apart, z, 520, 5, seed + 61)
                + Noise.Ridge(x, z - apart, 520, 5, seed + 61) + Noise.Ridge(x, z + apart, 520, 5, seed + 61));
        }

        /// True on the bridge. Deck = its height there.
        public bool OnBridge(float x, float z, out float deck)
        {
            deck = 0;
            if (!hasBridge) return false;
            Vector2 d = new Vector2(x, z) - bridgePos;
            float u = Vector2.Dot(d, bridgeAcross), v = Vector2.Dot(d, bridgeSide);
            if (Mathf.Abs(u) > BridgeHalfLength || Mathf.Abs(v) > BridgeHalfWidth) return false;
            deck = Deck(u);
            return true;
        }

        public float Deck(float u)
        {
            float t = u / BridgeHalfLength;
            return Mathf.Lerp(bridgeA, bridgeB, t * 0.5f + 0.5f) + 0.85f * (1 - t * t);
        }

        public bool Bridge(out Vector2 pos, out Vector2 across, out Vector2 side)
        {
            pos = bridgePos; across = bridgeAcross; side = bridgeSide;
            return hasBridge;
        }

        /// The height where feet stand: the ground, or the deck of the bridge.
        public float Stand(float x, float z)
        {
            float h = Height(x, z);
            return OnBridge(x, z, out float deck) ? Mathf.Max(h, deck) : h;
        }

        /// The height that a finger or a ray touches: like Stand, but not under water.
        public float Surface(float x, float z)
        {
            float h = Stand(x, z);
            if (h > WaterLevel || !HasRiver) return h;
            return RiverDistance(x, z, out _) < RiverHalfWidth + 6 || LakeDistance(x, z) < 25 ? WaterLevel : h;
        }

        // ---------- colours ----------

        static Color Hex(int rgb) => new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, 1).linear;
        static readonly Color Grass = Hex(0x699B49), GrassLight = Hex(0x80A550), GrassDark = Hex(0x4B7C43), GrassDry = Hex(0xA9A05A), Wood = Hex(0x3C6A3E),
            Floor = Hex(0x557A42), Dirt = Hex(0xA9855C), DirtDark = Hex(0x84623F), Sand = Hex(0xCDB88A), Bed = Hex(0x55705F), Rock = Hex(0x8C857C),
            RockDark = Hex(0x655F6C), RockWarm = Hex(0xA39482), Snow = Hex(0xEEF1F6),
            Wheat = Hex(0xD9B650), Cabbage = Hex(0x7FAE62), Earth = Hex(0x7A573A);

        /// How dense a wood is, 0..1. The trees outside the play area and the colour of the ground both follow it.
        public float Forest(float x, float z)
        {
            float e = Outside(x, z);
            if (e <= 0) return 0;
            float n = Noise.Sum(x, z, 150, 3, seed + 91);
            float f = Noise.Step(0.42f, 0.56f, n + 0.24f * (1 - Noise.Step(20, 95, e)));
            float begin = 2 + 30 * Noise.Step(0.35f, 0.8f, Noise.At(x, z, 38, seed + 93));     // the edge of the wood is never a straight line
            f *= Noise.Step(begin, begin + 5, e);
            if (HasRiver)
            {
                f *= Noise.Step(RiverHalfWidth + 7, RiverHalfWidth + 17, RiverDistance(x, z, out _)) * Noise.Step(18, 40, LakeDistance(x, z));
            }
            foreach (var spot in Look.Flat)
            {
                float dx = x - spot.Pos.X, dz = z - spot.Pos.Z;
                f *= Noise.Step(spot.Radius * 0.9f, spot.Radius * 1.25f, Mathf.Sqrt(dx * dx + dz * dz));
            }
            foreach (var spot in Look.Sheep)
            {
                float dx = x - spot.Pos.X, dz = z - spot.Pos.Z;
                f *= Noise.Step(spot.Radius + 3, spot.Radius + 8, Mathf.Sqrt(dx * dx + dz * dz));
            }
            foreach (var field in Look.Fields)
                if (Mathf.Abs(x - field.Pos.X) < field.HalfX + 5 && Mathf.Abs(z - field.Pos.Z) < field.HalfZ + 5) return 0;
            foreach (var thing in Look.Things)
                if (Mathf.Abs(x - thing.X) < 8 && Mathf.Abs(z - thing.Z) < 8) return 0;
            if (RoadDistance(x, z) < 5) f = 0;
            return f;
        }

        /// 1 in the woods of the play area, whose trees are resources.
        float UnderTrees(float x, float z)
        {
            if (valley == null) return 0;
            float under = 0;
            foreach (var f in valley.Data.Forests) under = Mathf.Max(under, 1 - Noise.Step(f.Area.R - 3, f.Area.R + 4, f.Area.DistanceTo(x, z) + 5 * (Noise.At(x, z, 9, seed + 17) - 0.5f)));
            return under;
        }

        public float RoadDistance(float x, float z)
        {
            float best = 1e9f;
            foreach (var road in Look.Roads)
                for (int i = 0; i + 1 < road.Length; i++)
                {
                    float ax = road[i].X, az = road[i].Z, dx = road[i + 1].X - ax, dz = road[i + 1].Z - az;
                    float t = Mathf.Clamp01(((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz));
                    float ex = x - ax - dx * t, ez = z - az - dz * t;
                    best = Mathf.Min(best, ex * ex + ez * ez);
                }
            return Mathf.Sqrt(best);
        }

        static float Around(Spot spot, float x, float z, float soft)
        {
            if (spot.Radius <= 0) return 0;
            float dx = x - spot.Pos.X, dz = z - spot.Pos.Z;
            return 1 - Noise.Step(spot.Radius - soft, spot.Radius + soft, Mathf.Sqrt(dx * dx + dz * dz));
        }

        /// Colour as linear numbers. Hollow = above 0 in dips, below 0 on crests. Alpha = how much grass grows here.
        public Color Colour(float x, float z, float h, float normalY, float hollow, bool fine)
        {
            float e = Outside(x, z), big = Noise.Sum(x, z, 46, 3, seed + 7), small = fine ? Noise.Sum(x, z, 5.5f, 2, seed + 8) : 0.5f;
            Color c = Color.Lerp(GrassDark, Grass, Noise.Step(0.25f, 0.5f, big));
            c = Color.Lerp(c, GrassLight, Noise.Step(0.5f, 0.78f, big) * 0.8f);
            c = Color.Lerp(c, GrassDry, Noise.Step(0.6f, 0.85f, Noise.At(x, z, 85, seed + 9)) * 0.45f);
            float grass = 1;

            if (e > 6)
            {
                float forest = e < 1700 ? Forest(x, z) : 0;
                c = Color.Lerp(c, Wood, forest * (fine ? 0.75f : 0.95f));
                grass *= 1 - forest;
            }
            float under = UnderTrees(x, z);
            c = Color.Lerp(c, Floor, under * 0.9f); grass *= 1 - 0.75f * under;

            float d = 1e9f;
            if (HasRiver)
            {
                d = RiverDistance(x, z, out _);
                float half = RiverHalfWidth, shore = 1 - Noise.Step(half * 1.25f, half * 1.85f, d + (small - 0.5f) * 4);
                c = Color.Lerp(c, Sand, shore * 0.85f); grass *= 1 - shore;
                float wet = 1 - Noise.Step(half * 0.75f, half * 1.1f, d);
                c = Color.Lerp(c, Bed, wet * (1 - 0.65f * FordAmount(x, z)));
                float toLake = LakeDistance(x, z);
                if (toLake < 40)
                {
                    float beach = (1 - Noise.Step(0.1f, 1.6f, h + small * 0.5f)) * (1 - Noise.Step(6, 30, toLake + 22 * (big - 0.5f)));
                    c = Color.Lerp(c, Sand, beach * 0.85f); grass *= 1 - beach;
                    c = Color.Lerp(c, Bed, 1 - Noise.Step(-1.6f, -0.5f, h));
                }
            }

            if (fine || e < 420)
            {
                float road = 1 - Noise.Step(0.9f, 2.3f, RoadDistance(x, z) + (small - 0.5f) * 1.5f);
                road = Mathf.Max(road, Around(Look.Village, x, z, 7) * Noise.Step(0.3f, 0.62f, small * 0.7f + big * 0.4f) * 0.85f);
                if (d < RiverHalfWidth) road = 0;
                c = Color.Lerp(c, Color.Lerp(DirtDark, Dirt, small), road * 0.85f); grass *= 1 - road;

                grass *= 1 - Around(Look.Camp, x, z, 9) * 0.8f;     // the ash itself is painted by CM/Land, so that the victory can take it away

                foreach (var f in Look.Fields)
                {
                    float ax = Mathf.Abs(x - f.Pos.X), az = Mathf.Abs(z - f.Pos.Z);
                    if (ax > f.HalfX || az > f.HalfZ) continue;
                    float row = Mathf.PingPong(f.Rows90 ? x : z, 2) * 0.5f;
                    c = Color.Lerp(Earth, f.Crop == 0 ? Wheat : f.Crop == 1 ? Cabbage : GrassDark, f.Crop == 0 ? 0.7f + 0.3f * row : f.Crop == 1 ? row : 0.7f * row);
                    grass = 0;
                }
            }

            // steep = rock, high = snow
            float r = Mathf.Sqrt((x - 128) * (x - 128) + (z - 128) * (z - 128)), far = Noise.Step(500, 800, r);
            float bare = Noise.Step(Mathf.Lerp(0.80f, 0.90f, far), Mathf.Lerp(0.66f, 0.74f, far), normalY + (1 - far) * (0.02f + 0.3f * (small - 0.5f)));
            float high = Noise.Step(120, 205, h + 46 * (big - 0.5f));
            if (far > 0) bare = Mathf.Max(bare, high * far);
            if (bare > 0)
            {
                float layer = Noise.At(x * 0.3f + z * 0.2f, h, 26, seed + 13);
                Color rock = Color.Lerp(Color.Lerp(RockDark, Rock, 0.35f + 0.65f * layer), RockWarm, 0.45f * big);
                c = Color.Lerp(c, rock, bare); grass *= 1 - bare;
            }
            float snow = Noise.Step(262, 335, h + 120 * (big - 0.5f)) * Noise.Step(0.6f, 0.84f, normalY);
            if (snow > 0) { c = Color.Lerp(c, Snow, snow); grass *= 1 - snow; }

            // painted light: dips are darker and cooler, crests lighter; small brush marks
            float shade = Mathf.Clamp(hollow, -1, 1);
            float brush = 0.92f + 0.16f * small;
            float light = brush * (shade > 0 ? 1 - 0.34f * shade : 1 - 0.14f * shade);
            c = new Color(c.r * light, c.g * light, c.b * Mathf.Lerp(light, 1, 0.25f), Mathf.Clamp01(grass));
            return c;
        }
    }
}
