// Stone and glass of the land: crags on the walls of a pass, boulders, crystals and lamps in a cave, blocks of glass, the city of glass.
// Inside the play area something stands only where the rules have rock (ValleyData.Ridges and Rocks) or deep water: nobody stumbles over a picture.
using CM.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace CM.World
{
    internal static class Rocks
    {
        static readonly int CaveId = Shader.PropertyToID("_CMCave");
        static readonly Vector4[] caves = new Vector4[4];
        public const int LampsInEachCave = 6;

        public static void Build(LandShape land, Store store, Workshop shop)
        {
            var look = land.Climate; var parent = store.Group("Rocks");
            var stone = store.Material("CM/Stone"); stone.SetFloat("_Frost", look.Frost);
            Color colour = look.Rock.Linear;
            shop.Add("Boulders", stone, parent, false, MeshBuilder.Stone(look.Rock.Paint, look.Rock.Paint == Paint.Strata ? 7 : 5), m => Boulders(land, m, colour));
            bool glass = look.Climate == CM.Core.Climate.GlassEdge;
            if (land.Data != null)
            {
                shop.Add("Crags", stone, parent, true, MeshBuilder.Stone(look.Rock.Paint, look.Rock.Paint == Paint.Strata ? 7 : 5), m => Crags(land, m, colour, !glass));
                WallShadow(land, store, parent);
                if (glass) shop.Add("Glass blocks", stone, parent, true, MeshBuilder.Stone(Paint.Glass, 6, 0.10f, 0.9f), m => { int i = 0; foreach (var c in land.Data.Rocks) Cluster(land, m, c.X, c.Z, c.R, 13, MeshBuilder.Hex(0x6F8296), MeshBuilder.Hex(0xD4E4F2), i++ * 71, 1.5f); });
                if (land.Caves.Length > 0)
                {
                    shop.Add("Crystals", stone, parent, false, MeshBuilder.Stone(Paint.Glass, 4, 1.1f, 0.8f), m => Crystals(land, m));
                    foreach (var c in land.Caves) { Roof(land, store, parent, c); Lamps(land, store, c); }
                }
            }
            if (glass) shop.Add("City of glass", stone, parent, false, MeshBuilder.Stone(Paint.Glass, 60, 0.30f, 0.95f), m => City(land, m));
            Use(land);
        }

        /// Tells the shaders where it is dark.
        public static void Use(LandShape land)
        {
            for (int i = 0; i < caves.Length; i++) caves[i] = i < land.Caves.Length ? new Vector4(land.Caves[i].X, land.Caves[i].Z, land.Caves[i].R, 1) : Vector4.zero;
            Shader.SetGlobalVectorArray(CaveId, caves);
        }

        public static void Clear() { System.Array.Clear(caves, 0, caves.Length); Shader.SetGlobalVectorArray(CaveId, caves); }

        static void Stone(LandShape land, MeshBuilder m, float x, float z, float size, float high, Color c, int seed, float sink = 0.25f)
        {
            float y = land.Height(x, z);
            m.Boulder(new Vector3(x, y + high * (0.5f - sink), z), new Vector3(size, high, size * Mathf.Lerp(0.75f, 1.1f, Noise.Pick(seed, 5))), Quaternion.Euler((Noise.Pick(seed, 6) - 0.5f) * 34, Noise.Pick(seed, 7) * 360, (Noise.Pick(seed, 8) - 0.5f) * 34),
                c * Mathf.Lerp(0.85f, 1.15f, Noise.Pick(seed, 9)), size > 1.9f, 0.24f, seed);
        }

        // Blocks that belong to the wall: long ones along its crest in groups, with gaps where the bare wall shows, and some that break out of its side.
        static void Crags(LandShape land, MeshBuilder m, Color c, bool rocks)
        {
            int k = 0;
            foreach (var r in land.Data.Ridges)
            {
                Vector2 a = new Vector2(r.A.X, r.A.Z), b = new Vector2(r.B.X, r.B.Z), way = (b - a).normalized, side = new Vector2(-way.y, way.x); float length = (b - a).magnitude, yaw = -Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
                void Block(float at, float off, float thick, float high, float longer, float sink, int seed)
                {
                    Vector2 p = a + way * Mathf.Clamp(at, 0, length) + side * off; if (p.x < 0.5f || p.y < 0.5f || p.x > 255.5f || p.y > 255.5f) return;
                    m.Boulder(new Vector3(p.x, land.Height(p.x, p.y) + high * (0.5f - sink), p.y), new Vector3(thick * longer, high, thick),
                        Quaternion.Euler((Noise.Pick(seed, 6) - 0.5f) * 12, yaw + (Noise.Pick(seed, 7) - 0.5f) * 22, (Noise.Pick(seed, 8) - 0.5f) * 16), c * Mathf.Lerp(0.88f, 1.10f, Noise.Pick(seed, 9)), true, 0.20f, seed);
                }
                for (float s = 0; s <= length; s += r.HalfWidth * 0.62f)
                {
                    int seed = ++k * 37; float group = Noise.At(a.x + way.x * s, a.y + way.y * s, 19, 63);
                    if (group > 0.40f)
                    {
                        float thick = r.HalfWidth * Mathf.Lerp(0.34f, 0.52f, Noise.Pick(seed, 2)), high = thick * Mathf.Lerp(0.8f, 2.4f, Noise.Step(0.40f, 0.85f, group)) * Mathf.Lerp(0.8f, 1.25f, Noise.Pick(seed, 10));
                        Block(s, (Noise.Pick(seed, 3) - 0.5f) * (r.HalfWidth - thick * 1.25f), thick, high, Mathf.Lerp(1.1f, 1.8f, Noise.Pick(seed, 4)), 0.12f, seed);
                    }
                    for (int left = -1; left <= 1; left += 2)
                    {
                        int own = seed + left * 11; if (Noise.Pick(own, 1) > 0.42f) continue;
                        float thick = r.HalfWidth * Mathf.Lerp(0.20f, 0.32f, Noise.Pick(own, 2));
                        Block(s, left * (r.HalfWidth - thick * 1.25f) * Mathf.Lerp(0.55f, 0.82f, Noise.Pick(own, 3)), thick, thick * Mathf.Lerp(1.4f, 2.6f, Noise.Pick(own, 10)), Mathf.Lerp(1.0f, 1.6f, Noise.Pick(own, 4)), 0.38f, own);
                    }
                }
            }
            if (!rocks) return;
            foreach (var r in land.Data.Rocks)
                for (int i = 0; i < 5; i++)
                {
                    int seed = ++k * 41; float size = r.R * Mathf.Lerp(0.30f, 0.46f, Noise.Pick(seed, 2)), a = i * 1.5f + seed, off = i == 0 ? 0 : r.R - size * 1.2f;
                    Stone(land, m, r.X + Mathf.Cos(a) * off, r.Z + Mathf.Sin(a) * off, i == 0 ? r.R * 0.56f : size, (i == 0 ? r.R * 1.1f : size * 1.2f) * Mathf.Lerp(0.9f, 1.4f, Noise.Pick(seed, 10)), c, seed, i == 0 ? 0.12f : 0.32f);
                }
        }

        // The ground throws no shadow, that would cost too much. The walls of a pass do, with this simple form that nobody sees.
        static void WallShadow(LandShape land, Store store, Transform parent)
        {
            if (land.Data.Ridges.Length == 0) return;
            var m = new MeshBuilder();
            foreach (var r in land.Data.Ridges)
            {
                Vector2 a = new Vector2(r.A.X, r.A.Z), b = new Vector2(r.B.X, r.B.Z), way = (b - a).normalized, side = new Vector2(-way.y, way.x); float length = (b - a).magnitude; int steps = Mathf.Max(1, Mathf.CeilToInt(length / 5)), first = m.Points.Count;
                for (int i = 0; i <= steps; i++)
                    foreach (float o in new[] { -0.78f, -0.40f, 0.40f, 0.78f })
                    {
                        Vector2 p = a + way * (length * i / steps) + side * (o * r.HalfWidth);
                        m.Corner(new Vector3(p.x, land.Height(p.x, p.y) - 0.7f, p.y), Vector3.up, Color.white);
                    }
                for (int i = 0; i < steps; i++) for (int k = 0; k < 3; k++) { int q = first + i * 4 + k; m.Triangle(q, q + 1, q + 4); m.Triangle(q + 1, q + 5, q + 4); m.Triangle(q, q + 4, q + 1); m.Triangle(q + 1, q + 4, q + 5); }
            }
            store.Show(m.ToMesh("Wall shadow"), store.Material("CM/Foliage", " roof"), parent, true).shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }
        static void Boulders(LandShape land, MeshBuilder m, Color c)
        {
            for (int i = 0; i < 160; i++)
            {
                int seed = i * 53 + 7; float a = Noise.Pick(seed, 1) * Mathf.PI * 2, d = 150 + 190 * Noise.Pick(seed, 2), x = 128 + Mathf.Cos(a) * d, z = 128 + Mathf.Sin(a) * d;
                if (LandShape.Outside(x, z) < 4 || land.RoadDistance(x, z) < 5 || land.Height(x, z) < LandShape.WaterLevel) continue;
                bool taken = false; foreach (var f in land.Look.Fields) taken |= Mathf.Abs(x - f.Pos.X) < f.HalfX + 3 && Mathf.Abs(z - f.Pos.Z) < f.HalfZ + 3; foreach (var t in land.Look.Things) taken |= Mathf.Abs(x - t.X) < 7 && Mathf.Abs(z - t.Z) < 7;
                if (taken) continue;
                for (int k = 0; k < 1 + (i % 3); k++) { float size = Mathf.Lerp(0.6f, 2.6f, Noise.Pick(seed + k, 3)) / (1 + k * 0.7f); Stone(land, m, x + k * 2.1f * Mathf.Cos(a * 5 + k), z + k * 1.8f * Mathf.Sin(a * 5 + k), size, size * Mathf.Lerp(0.8f, 1.5f, Noise.Pick(seed + k, 4)), c, seed + k); }
            }
            if (!land.HasRiver) return;
            for (int i = 0; i < 46; i++)            // in the deep water and on the edge of it, never at a crossing
            {
                float s = land.RiverLength * Noise.Pick(i, 81); Vector2 p = land.RiverPoint(s), d = land.Direction(s, 5); float off = (Noise.Pick(i, 82) * 2 - 1) * land.RiverHalfWidth * 0.8f; p += new Vector2(d.y, -d.x) * off;
                if (land.FordAmount(p.x, p.y) > 0 || land.OnBridge(p.x, p.y, out _) || LandShape.Outside(p.x, p.y) > 160) continue;
                bool near = false; foreach (var o in land.Data.Crossings) near |= o.DistanceTo(p.x, p.y) < o.R + 5; if (near || land.LakeDistance(p.x, p.y) < 4) continue;
                float size = Mathf.Lerp(0.5f, 1.3f, Noise.Pick(i, 83));
                m.Boulder(new Vector3(p.x, LandShape.WaterLevel - 0.1f, p.y), new Vector3(size, size * 0.75f, size * 0.8f), Quaternion.Euler(0, i * 47, 0), c * 0.8f, size > 0.9f, 0.2f, i * 19);
            }
        }

        // Several prisms that lean away from each other.
        static void Cluster(LandShape land, MeshBuilder m, float x, float z, float radius, int count, Color low, Color high, int seed, float tall = 1)
        {
            for (int i = 0; i < count; i++)
            {
                float a = i * 2.4f + seed, off = i == 0 ? 0 : radius * 0.62f * Mathf.Sqrt(i / (float)count), px = x + Mathf.Cos(a) * off, pz = z + Mathf.Sin(a) * off, thick = radius * Mathf.Lerp(0.13f, 0.24f, Noise.Pick(seed + i, 2)) * (i == 0 ? 1.4f : 1);
                Vector3 up = new Vector3(Mathf.Cos(a) * 0.42f * off / radius, 1, Mathf.Sin(a) * 0.42f * off / radius).normalized;
                float h = radius * tall * Mathf.Lerp(0.55f, 1.25f, Noise.Pick(seed + i, 3)) * (1.25f - 0.7f * off / radius);
                m.Prism(new Vector3(px, land.Height(px, pz) - 0.25f * h, pz), up, thick, h * 1.25f, 5 + (i & 1), low, Color.Lerp(high, low, 0.3f * Noise.Pick(seed + i, 4)), a);
            }
        }

        // The places of the lights in a cave: in the rock of its wall or beside the play area, never where people walk.
        static bool LampPlace(LandShape land, Circle c, int i, out Vector2 place)
        {
            place = default; int k = 0;
            foreach (var r in land.Data.Rocks) if (c.DistanceTo(r.X, r.Z) < c.R) { if (k++ == i) { place = new Vector2(r.X, r.Z); return true; } }
            float a = (i - k) * Mathf.PI * 2 / (LampsInEachCave - k) + 0.6f; var o = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            for (float d = c.R * 0.4f; d < c.R + 26; d += 1)
            {
                Vector2 p = new Vector2(c.X, c.Z) + o * d;
                if (land.RockAt(p.x, p.y) > 0.9f || LandShape.Outside(p.x, p.y) > 2) { place = p; return true; }
            }
            return false;
        }

        static readonly Color[] Shine = { MeshBuilder.Hex(0x35D6C4), MeshBuilder.Hex(0xFF9A3C), MeshBuilder.Hex(0x5AA8FF) };

        static void Crystals(LandShape land, MeshBuilder m)
        {
            foreach (var c in land.Caves)
            {
                for (int i = 0; i < LampsInEachCave; i++)
                    if (LampPlace(land, c, i, out Vector2 p)) Cluster(land, m, p.x, p.y, 3.0f, 9, Shine[i % 2] * 0.35f, Shine[i % 2], i * 97, 1.3f);
                for (int i = 0; i < 70; i++)       // small ones all along the walls
                {
                    float a = i * 2.39996f; var o = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    for (float d = c.R * 0.5f; d < c.R + 20; d += 0.8f)
                    {
                        Vector2 p = new Vector2(c.X, c.Z) + o * d; if (land.RockAt(p.x, p.y) < 0.8f && LandShape.Outside(p.x, p.y) < 1.5f) continue;
                        p += o * Noise.Pick(i, 91) * 3; Cluster(land, m, p.x, p.y, Mathf.Lerp(0.6f, 1.5f, Noise.Pick(i, 92)), 4, Shine[i % 3] * 0.3f, Shine[i % 3], i * 31, 1.4f); break;
                    }
                }
            }
        }

        static void Lamps(LandShape land, Store store, Circle c)
        {
            var parent = store.Group("Cave lights");
            for (int i = 0; i < LampsInEachCave; i++)
            {
                if (!LampPlace(land, c, i, out Vector2 p)) continue;
                Vector2 inward = (new Vector2(c.X, c.Z) - p).normalized * 6; var go = new GameObject("Light"); go.transform.SetParent(parent, false);
                go.transform.position = new Vector3(p.x + inward.x, land.Height(p.x + inward.x, p.y + inward.y) + 8, p.y + inward.y);
                var l = go.AddComponent<Light>(); l.type = LightType.Point; l.shadows = LightShadows.None; l.range = 46; l.intensity = 95; l.color = i % 2 == 0 ? ClimateLook.Rgb(0x74EFE0) : ClimateLook.Rgb(0xFFB870);
            }
            var middle = new GameObject("Light"); middle.transform.SetParent(parent, false); middle.transform.position = new Vector3(c.X, land.Height(c.X, c.Z) + 16, c.Z);
            var big = middle.AddComponent<Light>(); big.type = LightType.Point; big.shadows = LightShadows.None; big.range = 78; big.intensity = 150; big.color = ClimateLook.Rgb(0xC8B4A0);
        }

        // The roof is there only for the light: it throws its shadow on people and houses in the cave. The giant looks through it.
        static void Roof(LandShape land, Store store, Transform parent, Circle c)
        {
            var m = new MeshBuilder(); const int sides = 30; float r = c.R - 3, top = land.Height(c.X, c.Z) + 26;
            int middle = m.Corner(new Vector3(c.X, top + 4, c.Z), Vector3.up, Color.white);
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2 / sides, x = c.X + Mathf.Cos(a) * r, z = c.Z + Mathf.Sin(a) * r;
                m.Corner(new Vector3(x, top, z), Vector3.up, Color.white); m.Corner(new Vector3(x, land.Height(x, z) + 1, z), Vector3.up, Color.white);
            }
            for (int i = 0; i < sides; i++) { int a = 1 + i * 2, b = 1 + (i + 1) % sides * 2; m.Triangle(middle, b, a); m.Triangle(a, b, a + 1); m.Triangle(b, b + 1, a + 1); }
            var roof = store.Show(m.ToMesh("Cave roof"), store.Material("CM/Foliage", " roof"), parent, true); roof.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }

        // The city that the Fading took: north of the edge, in front of the mountains. Streets, houses, high towers with steps, and one crown in
        // the middle. All of it is glass, and at night there is still light in it.
        static void City(LandShape land, MeshBuilder m)
        {
            Color low = MeshBuilder.Hex(0x4A5870), high = MeshBuilder.Hex(0xC2D6EE), warm = MeshBuilder.Hex(0xC2AEDC); const float cx = 170, cz = 660, block = 46;
            Vector3 up = Vector3.up;
            void Tower(float x, float z, float wide, float h, int steps, int sides, float turn, Color top)
            {
                float y = land.Height(x, z); if (Mathf.Abs(land.Height(x + 16, z) - y) + Mathf.Abs(land.Height(x, z + 16) - y) > 17) return;      // no house on a wall of rock
                y -= 24; h += 24; float at = 0;
                for (int s = 0; s < steps; s++)
                {
                    float part = s == steps - 1 ? h - at : h * (0.50f - 0.12f * s), w = wide * (1 - 0.27f * s);
                    m.Prism(new Vector3(x, y + at, z), up, w, part, sides, Color.Lerp(low, top, s * 0.25f), top, turn, s == steps - 1 ? Mathf.Lerp(0.30f, 0.62f, Noise.Pick((int)x, 5)) : 0.05f); at += part * 0.95f;
                }
            }
            for (int iz = -6; iz <= 6; iz++)
                for (int ix = -11; ix <= 11; ix++)
                {
                    int seed = ix * 57 + iz * 131 + 9000; float far = Mathf.Sqrt(ix * ix / 121f + iz * iz / 36f); if (far > 1.05f || ix == 0 && iz < 0 || Noise.Pick(seed, 1) > 1.12f - 0.45f * far) continue;
                    float heart = Mathf.Clamp01(1 - far), x = cx + ix * block + (Noise.Pick(seed, 2) - 0.5f) * 10, z = cz + iz * block + (Noise.Pick(seed, 3) - 0.5f) * 10;
                    Color top = Color.Lerp(high, warm, Noise.Pick(seed, 4) * 0.7f); bool tall = Noise.Pick(seed, 5) < 0.16f + 0.5f * heart;
                    if (tall) Tower(x, z, Mathf.Lerp(11, 17, Noise.Pick(seed, 6)), 48 + 150 * heart * Mathf.Lerp(0.55f, 1.15f, Noise.Pick(seed, 7)), 3, 4 + (seed & 1) * 2, 0.785f, top);
                    else for (int k = 0; k < 3; k++) { float a = k * 2.1f + seed; Tower(x + Mathf.Cos(a) * 12, z + Mathf.Sin(a) * 12, Mathf.Lerp(6, 10, Noise.Pick(seed, 8 + k)), Mathf.Lerp(14, 38, Noise.Pick(seed, 11 + k)) * (0.8f + 0.7f * heart), 1, 4, 0.785f, top); }
                }
            Tower(cx, cz, 34, 300, 4, 8, 0.39f, Color.Lerp(high, Color.white, 0.4f));
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3 + 0.3f; Tower(cx + Mathf.Cos(a) * 58, cz + Mathf.Sin(a) * 58, 15, 190 + 24 * (i & 1), 3, 6, a, Color.Lerp(high, warm, 0.5f)); }
        }
    }
}