// The first valley as data: DESIGN.md section 9. Another mission is another ValleyData. Nothing here is changed during a match.
using System;
using System.Collections.Generic;

namespace CM.Core
{
    public enum WaveWay { Bridge = 0, WestFord = 1, EastFord = 2 }

    public readonly struct Circle
    {
        public readonly float X, Z, R;
        public Circle(float x, float z, float r) { X = x; Z = z; R = r; }
        public V2 Centre => new V2(X, Z);
        public float DistanceTo(float x, float z) => (float)Math.Sqrt((x - X) * (x - X) + (z - Z) * (z - Z));
    }

    public readonly struct Hill { public readonly float X, Z, R, H; public Hill(float x, float z, float r, float h) { X = x; Z = z; R = r; H = h; } }
    public readonly struct Forest { public readonly Circle Area; public readonly int Trees; public Forest(float x, float z, float r, int trees) { Area = new Circle(x, z, r); Trees = trees; } }

    public sealed class WaveInfo
    {
        public float Time;                       // seconds on the clock of the waves
        public UnitKind[] Units;
        public WaveWay[] Ways;                   // more than one: the raiders take turns
    }

    public sealed class ValleyData
    {
        public string Id;
        public V2 Hall, HallRally, Shrine, Totem, CampGate;
        public V2[] Huts, Gold, River;
        public Circle[] Berries, Crossings;      // index of Crossings = WaveWay. 6 bushes in each berry circle
        public Forest[] Forests;
        public Hill[] Hills;
        public Circle Lake;
        public float RiverHalfWidth;
        public UnitKind[] Garrison;
        public WaveInfo[] Waves;
        public float LaterEvery;                 // after the last wave of the table this one comes again and again
        public int LaterWave;                    // index in Waves

        static readonly Dictionary<string, ValleyMap> maps = new Dictionary<string, ValleyMap>();

        /// The land of a valley without buildings and people. One object is shared by all matches.
        public static ValleyMap MapOf(string valleyId)
        {
            lock (maps)
            {
                if (maps.TryGetValue(valleyId, out var map)) return map;
                if (valleyId != "hearthmere") throw new ArgumentException("There is no valley with the id " + valleyId);
                return maps[valleyId] = new ValleyMap(Hearthmere());
            }
        }

        static UnitKind[] Raiders(int skrit = 0, int gorrak = 0, int slinger = 0, int fang = 0, int troll = 0)
        {
            var list = new List<UnitKind>();
            void Add(UnitKind k, int n) { for (int i = 0; i < n; i++) list.Add(k); }
            Add(UnitKind.FangRider, fang); Add(UnitKind.GorrakWarrior, gorrak); Add(UnitKind.Skrit, skrit); Add(UnitKind.Slinger, slinger); Add(UnitKind.Troll, troll);
            return list.ToArray();
        }

        static ValleyData Hearthmere() => new ValleyData
        {
            Id = "hearthmere",
            Hall = new V2(60, 60), HallRally = new V2(66, 66), Shrine = new V2(30, 118),
            Totem = new V2(200, 200), CampGate = new V2(187, 184),
            Huts = new[] { new V2(186, 196), new V2(208, 186), new V2(196, 214) },
            Gold = new[] { new V2(88, 80), new V2(165, 125), new V2(175, 215) },
            Berries = new[] { new Circle(42, 42, 4.5f), new Circle(75, 108, 4.5f) },
            Forests = new[] { new Forest(35, 90, 16, 60), new Forest(100, 30, 14, 50), new Forest(150, 165, 18, 70), new Forest(225, 120, 14, 50) },
            River = new[] { new V2(0, 190), new V2(60, 165), new V2(110, 130), new V2(150, 95), new V2(205, 50), new V2(256, 20) },
            RiverHalfWidth = 5,
            Crossings = new[] { new Circle(110, 130, 6), new Circle(60, 165, 7), new Circle(205, 50, 7) },
            Lake = new Circle(400, -60, 130),
            // The shrine hill is from the table. The other three are new: high ground is worth something in a fight (6.2).
            Hills = new[] { new Hill(30, 118, 24, 8), new Hill(142, 58, 26, 5), new Hill(94, 178, 24, 5), new Hill(214, 156, 22, 4.5f) },
            Garrison = Raiders(gorrak: 6, slinger: 4, troll: 1),
            // Waves 4 and 5 are weaker than in DESIGN.md 9 (there 4/4/2 and 6/4/4/1): with the old ones a bot that thinks only
            // every 2 to 4 s won 4 of 10 matches in time, now 7 of 10. Tables for tuning: BotTests.BalanceTable and SlowPlayer.
            Waves = new[]
            {
                new WaveInfo { Time = 240, Units = Raiders(skrit: 3), Ways = new[] { WaveWay.Bridge } },
                new WaveInfo { Time = 420, Units = Raiders(skrit: 5, slinger: 1), Ways = new[] { WaveWay.WestFord } },
                new WaveInfo { Time = 600, Units = Raiders(skrit: 4, gorrak: 3, slinger: 2), Ways = new[] { WaveWay.Bridge } },
                new WaveInfo { Time = 780, Units = Raiders(gorrak: 3, slinger: 3, fang: 2), Ways = new[] { WaveWay.EastFord } },
                new WaveInfo { Time = 960, Units = Raiders(gorrak: 4, slinger: 3, fang: 2, troll: 1), Ways = new[] { WaveWay.Bridge, WaveWay.WestFord } }
            },
            LaterEvery = 150, LaterWave = 3
        };
    }

    /// The land itself: heights to the horizon, water, crossings. No buildings and no people.
    public sealed class ValleyMap : IValleyMap
    {
        public const float WaterLevel = -0.5f, BridgeDeck = 0.8f;
        public const int Cells = 128;
        public readonly ValleyData Data;
        internal readonly bool[] Dry = new bool[Cells * Cells];      // cells that can be walked on without buildings
        readonly V2[] river;                                         // longer than in the table: from the mountains to the lake

        public ValleyMap(ValleyData data)
        {
            Data = data;
            var line = new List<V2> { new V2(-760, 420), new V2(-430, 330), new V2(-180, 250) };
            line.AddRange(data.River);
            line.Add(new V2(330, -20));
            river = line.ToArray();
            for (int z = 0; z < Cells; z++)
                for (int x = 0; x < Cells; x++)
                    Dry[z * Cells + x] = !IsWater(new V2(x * 2 + 1, z * 2 + 1));
        }

        /// Middle line of the river, from the mountains in the north-west to the lake in the south-east.
        public IReadOnlyList<V2> RiverLine => river;

        public float DistanceToRiver(float x, float z)
        {
            float best = float.MaxValue;
            for (int i = 0; i + 1 < river.Length; i++)
            {
                float ax = river[i].X, az = river[i].Z, dx = river[i + 1].X - ax, dz = river[i + 1].Z - az;
                float t = ((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz);
                t = t < 0 ? 0 : t > 1 ? 1 : t;
                float ex = x - ax - t * dx, ez = z - az - t * dz, d = ex * ex + ez * ez;
                if (d < best) best = d;
            }
            return (float)Math.Sqrt(best);
        }

        /// Deep water. The fords and the bridge are not deep water.
        public bool IsWater(V2 p)
        {
            if (Data.Lake.DistanceTo(p.X, p.Z) <= Data.Lake.R) return true;
            if (DistanceToRiver(p.X, p.Z) > Data.RiverHalfWidth) return false;
            foreach (var c in Data.Crossings) if (c.DistanceTo(p.X, p.Z) <= c.R) return false;
            return true;
        }

        public bool Walkable(V2 p)
        {
            if (!(p.X >= 0 && p.X < 256 && p.Z >= 0 && p.Z < 256)) return false;
            return Dry[(int)(p.Z / 2) * Cells + (int)(p.X / 2)];
        }

        public bool CanPlace(BuildingKind kind, V2 p, int quarterTurns)
        {
            if (!Rules.Exists(kind)) return false;
            p = Rules.Snap(kind, p);
            float half = Rules.Of(kind).Size / 2, low = float.MaxValue, high = float.MinValue;
            for (float z = p.Z - half; z <= p.Z + half + 0.01f; z += 2)
                for (float x = p.X - half; x <= p.X + half + 0.01f; x += 2)
                {
                    if (x < 0 || z < 0 || x > 256 || z > 256 || DistanceToRiver(x, z) <= Data.RiverHalfWidth) return false;
                    foreach (var c in Data.Crossings) if (c.DistanceTo(x, z) <= c.R + 3) return false;     // a building must not close a crossing
                    if (Data.Lake.DistanceTo(x, z) <= Data.Lake.R) return false;
                    float h = GroundBelow(x, z);
                    low = Math.Min(low, h); high = Math.Max(high, h);
                }
            if (high - low > 1.5f) return false;
            float sx = Math.Max(0, Math.Abs(Data.Shrine.X - p.X) - half), sz = Math.Max(0, Math.Abs(Data.Shrine.Z - p.Z) - half);
            return sx * sx + sz * sz > 7 * 7;
        }

        /// Where feet stand: the ground, and on the bridge its deck.
        public float HeightAt(float x, float z)
        {
            float h = GroundBelow(x, z);
            var b = Data.Crossings[(int)WaveWay.Bridge];
            float d = b.DistanceTo(x, z);
            return d >= b.R + 3 ? h : h + (BridgeDeck - h) * (1 - Smooth(b.R, b.R + 3, d));
        }

        /// The ground, also under the bridge: use this one to draw the river bed there.
        public float GroundBelow(float x, float z)
        {
            float h = 0.5f * (Noise(x / 23f, z / 23f, 1) - 0.5f) + 0.6f * (Noise(x / 61f, z / 61f, 2) - 0.5f);
            foreach (var hill in Data.Hills)
            {
                float d = (float)Math.Sqrt((x - hill.X) * (x - hill.X) + (z - hill.Z) * (z - hill.Z)) / hill.R;
                if (d < 1) h += (hill.H - 0.4f) * (0.5f + 0.5f * (float)Math.Cos(Math.PI * d));
            }

            // Outside: steep hills begin at once, then mountains between 700 and 2500 m from the middle.
            float ox = Math.Max(0, Math.Max(-x, x - 256)), oz = Math.Max(0, Math.Max(-z, z - 256)), outside = (float)Math.Sqrt(ox * ox + oz * oz);
            float river = DistanceToRiver(x, z), lake = Data.Lake.DistanceTo(x, z) - Data.Lake.R;
            if (outside > 0)
            {
                float open = Smooth(6, 60, river) * Smooth(4, 90, lake);
                float cx = x - 128, cz = z - 128, far = (float)Math.Sqrt(cx * cx + cz * cz);
                h += Smooth(0, 90, outside) * open * (9 + 26 * Noise(x / 95f, z / 95f, 3)) * (1 - 0.8f * Smooth(600, 900, far));
                if (far > 450)
                {
                    float angle = (float)Math.Atan2(cz, cx);
                    // three chains behind each other; at least one of them is high in every direction
                    float mountain = 0;
                    for (int i = 0; i < 3; i++)
                    {
                        float middle = 950 + 560 * i + 130 * (float)Math.Sin(angle * (3 + i) + i * 2.1f), width = 300 + 60 * i;
                        float across = 1 - Math.Abs(far - middle) / width;
                        if (across <= 0) continue;
                        float top = 215 + 55 * i + 60 * (float)Math.Sin(angle * (7 + 2 * i) + i) * (0.4f + 0.2f * i);
                        mountain = Math.Max(mountain, top * across * (float)Math.Sqrt(across));
                    }
                    float rough = Ridge(x / 210f, z / 210f, 4) * 0.7f + Ridge(x / 74f, z / 74f, 5) * 0.3f;      // 0..1
                    h += mountain * (0.74f + 0.28f * rough) + 8 * Smooth(450, 700, far) * Noise(x / 60f, z / 60f, 6);
                }
            }

            // river and lake are cut into the land last
            float half = Data.RiverHalfWidth;
            if (river < half + 5)
            {
                float bed = -1.9f + 1.2f * Smooth(half * 0.4f, half, river);      // -0.7 at the edge of the deep water
                for (int ford = 1; ford <= 2; ford++)
                {
                    var c = Data.Crossings[ford];
                    bed = Math.Max(bed, -0.72f + (bed + 0.72f) * Smooth(c.R - 1, c.R + 2, c.DistanceTo(x, z)));
                }
                h = bed + (h - bed) * Smooth(half - 0.5f, half + 5, river);
            }
            if (lake < 12) { float bed = -0.7f - 5 * Smooth(0, 60, -lake); h = bed + (h - bed) * Smooth(0, 12, lake); }
            return h;
        }


        static float Smooth(float a, float b, float v) { float t = (v - a) / (b - a); t = t < 0 ? 0 : t > 1 ? 1 : t; return t * t * (3 - 2 * t); }
        static float Ridge(float x, float z, int seed) => 1 - Math.Abs(2 * Noise(x, z, seed) - 1);

        static float Noise(float x, float z, int seed)
        {
            int ix = (int)Math.Floor(x), iz = (int)Math.Floor(z);
            float fx = x - ix, fz = z - iz;
            fx = fx * fx * (3 - 2 * fx); fz = fz * fz * (3 - 2 * fz);
            float a = Hash(ix, iz, seed), b = Hash(ix + 1, iz, seed), c = Hash(ix, iz + 1, seed), d = Hash(ix + 1, iz + 1, seed);
            return a + (b - a) * fx + (c - a) * fz + (a - b - c + d) * fx * fz;
        }

        static float Hash(int x, int z, int seed)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)z * 668265263u + (uint)seed * 2246822519u;
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0xFFFFFF;
            }
        }
    }
}
