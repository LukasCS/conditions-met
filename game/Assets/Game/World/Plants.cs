// Everything green that is not a resource: the woods outside the play area, grass, ferns, reeds and flowers.
// Pen of CM/Foliage: x = 1 / metres of the paint, y = shift, z = layer of the paint (-1 none), w = metres in the wind. More: x = light through, y = carries snow, z = blade.
using CM.Core;
using UnityEngine;

namespace CM.World
{
    internal static class Plants
    {
        static Color Hex(int rgb) => MeshBuilder.Hex(rgb);
        static readonly Color[] Petal = { Hex(0xF6F0E2), Hex(0xF2C14E), Hex(0xE0605A), Hex(0xB98AE6), Hex(0xF6F0E2) };
        static MeshBuilder New() => new MeshBuilder { Rich = true };

        // ---------- woods ----------

        public static void Woods(LandShape land, Store store, Workshop shop)
        {
            var parent = store.Group("Woods");
            var material = store.Material("CM/Foliage");
            material.SetFloat("_Frost", land.Climate.Frost);
            float wide = land.Climate.Tree == Species.Giant ? 1.35f : 1;
            Band(land, shop, parent, material, 3, 50, 5.2f * wide, 0, 89);
            Band(land, shop, parent, material, 50, 230, 9.8f * wide, 1, 358);
            Band(land, shop, parent, material, 230, 860, 23.5f, 2, 659);
        }

        // Trees between two distances from the play area. detail: 0 = near, 2 = far.
        static void Band(LandShape land, Workshop shop, Transform parent, Material material, float from, float to, float gap, int detail, float tile)
        {
            float low = -to, high = LandShape.Area + to;
            int tiles = Mathf.RoundToInt((high - low) / tile);
            for (int tz = 0; tz < tiles; tz++)
                for (int tx = 0; tx < tiles; tx++)
                {
                    int x0 = Mathf.CeilToInt((low + tx * tile) / gap), x1 = Mathf.CeilToInt((low + (tx + 1) * tile) / gap);
                    int z0 = Mathf.CeilToInt((low + tz * tile) / gap), z1 = Mathf.CeilToInt((low + (tz + 1) * tile) / gap);
                    shop.Add("Wood " + detail, material, parent, detail == 0, New(), m =>
                    {
                        for (int iz = z0; iz < z1; iz++)
                            for (int ix = x0; ix < x1; ix++)
                            {
                                int seed = ix * 733 + iz * 1291 + detail * 77;
                                float x = (ix + Noise.Pick(seed, 1) * 0.8f) * gap, z = (iz + Noise.Pick(seed, 2) * 0.8f) * gap, e = LandShape.Outside(x, z);
                                if (e < from || e >= to || Noise.Pick(seed, 3) > land.Forest(x, z) * 1.05f) continue;
                                float y = land.Height(x, z);
                                if (y > land.Climate.TreeLine - 14 + 30 * Noise.Pick(seed, 4) || y < LandShape.WaterLevel + 0.2f) continue;           // the tree line
                                if (detail < 2 && Mathf.Abs(land.Height(x + 1.5f, z) - y) + Mathf.Abs(land.Height(x, z + 1.5f) - y) > 2.6f) continue;     // no tree on a wall of rock
                                Tree(land.Climate, m, new Vector3(x, y - 0.3f, z), seed, detail, detail == 0 && e > 15 ? 1 : detail, z, e);
                            }
                    });
                }
        }

        static void Tree(ClimateLook look, MeshBuilder m, Vector3 foot, int seed, int band, int detail, float z, float e)
        {
            float size = Mathf.Lerp(0.78f, 1.32f, Noise.Pick(seed, 5)) * look.TreeSize * (band == 0 ? 1 : band == 1 ? 1.16f : 2.05f), turn = Noise.Pick(seed, 6) * 6;
            float pines = look.Pines >= 1 || look.Pines <= 0 ? look.Pines : Mathf.Clamp01(look.Pines + (foot.y - 12) / 40 + (z - 128) / 900);
            if (Noise.Pick(seed, 8) < look.DeadPart) { Dead(look, m, foot, size, turn, seed, detail); return; }
            if (Noise.Pick(seed, 7) < pines) { Pine(look, m, foot, size, turn, seed, detail); return; }
            switch (look.Tree)
            {
                case Species.Acacia: Acacia(look, m, foot, size, turn, seed, detail); break;
                case Species.Giant when Noise.Pick(seed, 9) < 0.55f: Giant(look, m, foot, size * Mathf.Lerp(0.8f, 1.15f, Noise.Step(4, 60, e)), turn, seed, detail); break;
                default: Broad(look, m, foot, size, turn, seed, detail); break;
            }
        }

        static void Leafy(MeshBuilder m, float tile, int seed, float wind) { m.Pen = new Vector4(1 / tile, Noise.Pick(seed, 31), (int)Paint.Crown, wind); m.More = new Vector4(0.55f, 1, 0, 0); }
        static void Woody(MeshBuilder m, int seed) { m.Pen = new Vector4(1 / 1.6f, Noise.Pick(seed, 32), (int)Paint.Bark, 0); m.More = new Vector4(0, 0.5f, 0, 0); }

        // One bunch of leaves. The light falls on the crown as a whole, so its corners look away from the middle of the crown.
        static void Crown(MeshBuilder m, Vector3 at, Vector3 size, Vector3 heart, Color c, bool fine, int seed)
        {
            int first = m.Points.Count;
            m.Lump(at, size, MeshBuilder.Times(c, 0.62f), MeshBuilder.Times(c, 1.18f), fine, 0.17f, seed);
            for (int i = first; i < m.Points.Count; i++)
            {
                Vector3 p = m.Points[i];
                m.Normals[i] = (m.Normals[i] * 0.55f + (p - heart).normalized * 0.45f + Vector3.up * 0.12f).normalized;
                Color k = m.Colours[i]; k.a = Mathf.Clamp01(0.42f + 0.62f * ((p.y - at.y) / size.y * 0.5f + 0.5f)); m.Colours[i] = k;
            }
        }

        static void Trunk(MeshBuilder m, Vector3 foot, Vector3 top, float wide, float narrow, int sides, Color c, float turn, float flare = 1.7f)
        {
            Vector3 up = (top - foot).normalized, right = Vector3.Cross(up, Mathf.Abs(up.z) > 0.9f ? Vector3.right : Vector3.forward).normalized, forward = Vector3.Cross(right, up);
            int first = m.Points.Count, rings = flare > 1 ? 3 : 2;
            for (int r = 0; r < rings; r++)
            {
                float t = rings == 3 ? r == 0 ? 0 : r == 1 ? 0.13f : 1 : r, radius = r == 0 ? wide * flare : r == rings - 1 ? narrow : wide;
                for (int i = 0; i < sides; i++)
                {
                    float a = turn + i * Mathf.PI * 2 / sides; Vector3 o = right * Mathf.Cos(a) + forward * Mathf.Sin(a);
                    Color k = MeshBuilder.Times(c, 0.75f + 0.3f * t); k.a = 0.6f + 0.4f * Mathf.Min(1, t * 2);
                    m.Corner(Vector3.Lerp(foot, top, t) + o * radius, o, k);
                }
            }
            for (int r = 0; r + 1 < rings; r++)
                for (int i = 0; i < sides; i++)
                {
                    int a = first + r * sides + i, b = first + r * sides + (i + 1) % sides;
                    m.Triangle(a, a + sides, b); m.Triangle(b, a + sides, b + sides);
                }
        }

        static void Broad(ClimateLook look, MeshBuilder m, Vector3 foot, float size, float turn, int seed, int detail)
        {
            Color c = look.Leaf[(int)(Noise.Pick(seed, 9) * 0.999f * look.Leaf.Length)] * Mathf.Lerp(0.85f, 1.15f, Noise.Pick(seed, 10));
            var side = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn));
            Vector3 heart = foot + Vector3.up * 5.0f * size;
            if (detail < 2) { Woody(m, seed); Trunk(m, foot, foot + Vector3.up * 4.4f * size + side * 0.3f * size, 0.30f * size, 0.18f * size, detail == 0 ? 6 : 3, look.Bark, turn, detail == 0 ? 1.7f : 1); }
            Leafy(m, 3.4f * (detail == 2 ? 2.2f : 1), seed, 0.10f * size);
            Crown(m, foot + new Vector3(0, 4.9f, 0) * size, new Vector3(2.35f, 2.0f, 2.35f) * size, heart, c, detail == 0, seed);
            if (detail == 2) return;
            Crown(m, foot + (side * 1.35f + Vector3.up * 5.9f) * size, new Vector3(1.6f, 1.35f, 1.6f) * size, heart, c * 1.06f, false, seed + 5);
            if (detail == 0) Crown(m, foot + (side * -1.3f + Vector3.up * 4.1f + new Vector3(-side.z, 0, side.x) * 0.9f) * size, new Vector3(1.5f, 1.15f, 1.5f) * size, heart, c * 0.92f, false, seed + 9);
        }

        static void Pine(ClimateLook look, MeshBuilder m, Vector3 foot, float size, float turn, int seed, int detail)
        {
            Color c = look.Needle[(int)(Noise.Pick(seed, 9) * 0.999f * look.Needle.Length)] * Mathf.Lerp(0.85f, 1.15f, Noise.Pick(seed, 10));
            float h = 9.4f * size, slim = Mathf.Lerp(0.85f, 1.1f, Noise.Pick(seed, 11));
            if (detail == 0) { Woody(m, seed); Trunk(m, foot, foot + Vector3.up * h * 0.5f, 0.26f * size, 0.14f * size, 5, look.Bark, turn, 1); }
            int tiers = detail == 0 ? 5 : detail == 1 ? 3 : 2, sides = detail == 0 ? 7 : detail == 1 ? 5 : 3;
            Leafy(m, detail == 2 ? 6 : 2.8f, seed, 0.09f * size);
            for (int k = 0; k < tiers; k++)
            {
                float t = k / (float)tiers, radius = 2.35f * size * slim * (1 - 0.80f * t), at = h * (0.13f + 0.70f * t), high = h * (0.98f - 0.13f) / tiers * (k == tiers - 1 ? 1.35f : 1.75f);
                int first = m.Points.Count;
                for (int i = 0; i < sides * 2; i++)
                {
                    bool twig = (i & 1) == 0; float a = turn + k * 0.7f + i * Mathf.PI / sides, r = radius * (twig ? 1 + 0.16f * (Noise.Pick(seed + k, i) - 0.5f) : detail == 2 ? 0.8f : 0.60f);
                    var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Color l = MeshBuilder.Times(c, twig ? 1.12f : 0.72f); l.a = twig ? 0.95f : 0.55f;
                    m.Corner(foot + o * r + Vector3.up * (at - (twig ? 0.16f * radius : 0)), (o + Vector3.up * 0.75f).normalized, l);
                }
                Color tip = MeshBuilder.Times(c, 0.95f); tip.a = k == tiers - 1 ? 1 : 0.5f;
                int top = m.Corner(foot + Vector3.up * (at + high), Vector3.up, tip);
                for (int i = 0; i < sides * 2; i++) m.Triangle(first + (i + 1) % (sides * 2), first + i, top);
            }
        }

        // The old trees of the deep forest: a trunk like a tower, roots, and the crown far above.
        static void Giant(ClimateLook look, MeshBuilder m, Vector3 foot, float size, float turn, int seed, int detail)
        {
            Color c = look.Leaf[(int)(Noise.Pick(seed, 9) * 0.999f * look.Leaf.Length)] * Mathf.Lerp(0.8f, 1.05f, Noise.Pick(seed, 10));
            float h = 17 * size; var side = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn)); var other = new Vector3(-side.z, 0, side.x);
            Woody(m, seed);
            Trunk(m, foot, foot + Vector3.up * h * 0.8f + side * 0.6f * size, 0.95f * size, 0.5f * size, detail == 0 ? 8 : detail == 1 ? 4 : 3, look.Bark, turn, detail == 0 ? 1.9f : 1);
            if (detail == 0)
                for (int i = 0; i < 4; i++)         // roots and two big branches
                {
                    float a = turn + i * 1.57f + 0.4f; var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    if (i < 2) Trunk(m, foot + o * 0.7f * size + Vector3.up * 1.2f * size, foot + o * 2.9f * size - Vector3.up * 0.1f, 0.34f * size, 0.10f * size, 4, look.Bark, a, 1);
                    else Trunk(m, foot + Vector3.up * h * 0.52f, foot + o * 3.4f * size + Vector3.up * h * 0.74f, 0.30f * size, 0.15f * size, 4, look.Bark, a, 1);
                }
            Leafy(m, 4.6f * (detail == 2 ? 2 : 1), seed, 0.16f * size);
            Vector3 heart = foot + Vector3.up * h * 0.82f;
            Crown(m, foot + Vector3.up * h * 0.92f, new Vector3(4.2f, 2.9f, 4.2f) * size, heart, c * 1.05f, detail == 0, seed);
            Crown(m, foot + side * 3.1f * size + Vector3.up * h * 0.78f, new Vector3(3.1f, 2.0f, 3.1f) * size, heart, c, false, seed + 3);
            if (detail < 2) Crown(m, foot - side * 2.7f * size + other * 1.6f * size + Vector3.up * h * 0.72f, new Vector3(3.0f, 1.9f, 3.0f) * size, heart, c * 0.93f, false, seed + 5);
            if (detail == 0) Crown(m, foot - side * 0.8f * size - other * 3.0f * size + Vector3.up * h * 0.80f, new Vector3(2.7f, 1.8f, 2.7f) * size, heart, c * 0.98f, false, seed + 7);
        }

        static void Acacia(ClimateLook look, MeshBuilder m, Vector3 foot, float size, float turn, int seed, int detail)
        {
            Color c = look.Leaf[(int)(Noise.Pick(seed, 9) * 0.999f * look.Leaf.Length)] * Mathf.Lerp(0.85f, 1.15f, Noise.Pick(seed, 10));
            var side = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn)); Vector3 fork = foot + (Vector3.up * 2.4f + side * 0.5f) * size, a = foot + (Vector3.up * 4.9f + side * 1.9f) * size, b = foot + (Vector3.up * 5.5f - side * 1.5f) * size;
            Woody(m, seed);
            Trunk(m, foot, fork, 0.27f * size, 0.2f * size, detail == 0 ? 5 : 3, look.Bark, turn);
            if (detail < 2) { Trunk(m, fork, a, 0.17f * size, 0.09f * size, detail == 0 ? 4 : 3, look.Bark, turn, 1); Trunk(m, fork, b, 0.17f * size, 0.09f * size, detail == 0 ? 4 : 3, look.Bark, turn, 1); }
            Leafy(m, 3.2f, seed, 0.10f * size);
            Vector3 heart = foot + Vector3.up * 3 * size;
            Crown(m, a, new Vector3(2.6f, 0.75f, 2.4f) * size, heart, c, detail == 0, seed);
            Crown(m, b, new Vector3(2.8f, 0.85f, 2.6f) * size, heart, c * 1.05f, detail == 0, seed + 3);
        }

        static void Dead(ClimateLook look, MeshBuilder m, Vector3 foot, float size, float turn, int seed, int detail)
        {
            Color c = Color.Lerp(look.Bark, Hex(0x9A9088), 0.55f); Woody(m, seed);
            Vector3 top = foot + new Vector3(Mathf.Cos(turn) * 0.9f, 6.2f, Mathf.Sin(turn) * 0.9f) * size;
            Trunk(m, foot, top, 0.26f * size, 0.04f * size, detail == 0 ? 5 : 3, c, turn, detail == 2 ? 1 : 1.7f);
            int arms = detail == 0 ? 6 : detail == 1 ? 3 : 1;
            for (int i = 0; i < arms; i++)
            {
                float t = 0.38f + 0.5f * i / arms, a = turn + i * 2.4f; Vector3 from = Vector3.Lerp(foot, top, t), way = new Vector3(Mathf.Cos(a), 0.75f, Mathf.Sin(a)) * (2.5f * (1.15f - t) * size);
                Trunk(m, from, from + way, 0.10f * size, 0.02f * size, 3, c, a, 1);
                if (detail == 0) Trunk(m, from + way * 0.55f, from + way * 0.7f + new Vector3(Mathf.Cos(a + 1), 1.2f, Mathf.Sin(a + 1)) * 0.7f * size, 0.05f * size, 0.012f, 3, c, a, 1);
            }
        }

        // ---------- grass ----------

        /// Blades are one triangle each. Tufts stand where the ground says so; the paint of the ground has the same colour.
        public static void Grass(LandShape land, Store store, Workshop shop)
        {
            var parent = store.Group("Grass");
            var material = store.Material("CM/Foliage", " grass");
            material.SetFloat("_Frost", land.Climate.Frost * 0.4f);
            const float from = -40, tile = 112;
            float gap = 1.85f / Mathf.Sqrt(Mathf.Clamp(land.Climate.GrassMany, 0.2f, 1.25f));
            for (int tz = 0; tz < 3; tz++)
                for (int tx = 0; tx < 3; tx++)
                {
                    float x0 = from + tx * tile, z0 = from + tz * tile;
                    shop.Add("Grass", material, parent, false, New(), m =>
                    {
                        for (int iz = Mathf.CeilToInt(z0 / gap); iz * gap < z0 + tile; iz++)
                            for (int ix = Mathf.CeilToInt(x0 / gap); ix * gap < x0 + tile; ix++)
                            {
                                int seed = ix * 947 + iz * 1613;
                                Tuft(land, m, (ix + Noise.Pick(seed, 1)) * gap, (iz + Noise.Pick(seed, 2)) * gap, seed);
                            }
                    });
                }

            // The hero stands at the shrine at human size, so the grass there is thick and fine.
            if (land.Data == null) return;
            V2 shrine = land.Data.Shrine;
            shop.Add("Grass at the shrine", material, parent, false, New(), m =>
            {
                float many = Mathf.Clamp(land.Climate.GrassMany, 0.35f, 1);
                for (int i = 0; i < 5200; i++)
                {
                    float a = i * 2.39996f, r = 3.8f + 15 * Mathf.Sqrt(i / 5200f), x = shrine.X + Mathf.Cos(a) * r, z = shrine.Z + Mathf.Sin(a) * r, y = land.Height(x, z);
                    if (land.RoadDistance(x, z) < 1.6f || Noise.Pick(i, 70) > many) continue;
                    var s = land.Ground(x, z, y, 1, 0, true); if (s.Rock > 0.4f) continue;
                    Color ground = land.CoverColour(s), tip = Color.Lerp(MeshBuilder.Times(ground, 1.45f), land.Climate.GrassTip, 0.25f);
                    float high = Mathf.Lerp(0.12f, 0.36f, Noise.Pick(i, 71));
                    for (int k = 0; k < 4; k++) Blade(m, x, y - 0.02f, z, i * 7 + k * 31, high * (1 - k * 0.14f), 0.013f, ground * 0.8f, tip, 0.30f);
                    if (i % 31 == 0 && land.Climate.Flowers < 1) Head(m, x, y - 0.02f, z, i * 7, high, Petal[i % 5], 0.30f, 0.032f);
                }
            });
        }

        static void Tuft(LandShape land, MeshBuilder m, float x, float z, int seed)
        {
            if (land.Data != null && (new V2(x, z) - land.Data.Shrine).Length < 19) return;      // finer grass grows there
            var look = land.Climate;
            float y = land.Height(x, z);
            if (y < LandShape.WaterLevel - 0.3f && (land.HasRiver || land.HasLake)) return;
            if (land.HasRiver)
            {
                float d = land.RiverDistance(x, z, out _), half = land.RiverHalfWidth;
                if (d < half + 3.4f && d > half + 0.6f && land.FordAmount(x, z) < 0.05f && !land.OnBridge(x, z, out _) && look.Frost < 0.5f)
                {
                    if (Noise.At(x, z, 11, 3) < 0.50f) return;                              // reeds stand in groups
                    for (int k = 0; k < 5; k++) Blade(m, x, y - 0.1f, z, seed + k * 31, Mathf.Lerp(1.0f, 2f, Noise.Pick(seed, k + 40)), 0.06f, Hex(0x4F7A46), Hex(0xB7B45C), 1.1f);
                    return;
                }
                if (d < half + 3) return;
            }
            float ny = 1.5f / Mathf.Sqrt(2.25f + Sq(land.Height(x + 1.5f, z) - y) + Sq(land.Height(x, z + 1.5f) - y));
            var s = land.Ground(x, z, y, ny, 0, true);
            float fern = look.Climate == CM.Core.Climate.DeepForest ? s.Floor : 0;
            if (Noise.Pick(seed, 9) > Mathf.Max(s.Grass, fern * 0.45f) * (0.28f + 0.95f * Noise.At(x, z, 14, 21))) return;
            Color ground = land.CoverColour(s);
            if (fern > 0.4f)        // ferns under the old trees
            {
                Color low = Hex(0x33552C), high = Color.Lerp(Hex(0x6E9C46), Hex(0x4E8440), Noise.Pick(seed, 14));
                for (int k = 0; k < 6; k++) Leaf(m, new Vector3(x, y - 0.05f, z), k * 1.05f + Noise.Pick(seed, 13) * 6, Mathf.Lerp(0.6f, 1.15f, Noise.Pick(seed, k + 15)), low, high);
                return;
            }
            bool flowers = Noise.At(x, z, 17, 33) > look.Flowers;
            Color foot = MeshBuilder.Times(ground, 0.72f), tip = Color.Lerp(MeshBuilder.Times(ground, 1.40f), look.GrassTip, 0.32f);
            int blades = flowers ? 4 : 3;
            for (int k = 0; k < blades; k++)
            {
                bool petal = flowers && k < 2;
                float high = Mathf.Lerp(look.GrassLow, look.GrassHigh, Noise.Pick(seed, k + 50) * (0.5f + 0.5f * Noise.At(x, z, 23, 41)));
                Blade(m, x, y - 0.04f, z, seed + k * 31, high, look.GrassWide * (0.8f + 0.5f * Noise.Pick(seed, k + 60)), foot, petal ? Color.Lerp(ground, Petal[(seed & 0xffff) % 5], 0.12f) : tip, 0.95f);
                if (petal) Head(m, x, y - 0.04f, z, seed + k * 31, high, Petal[(seed & 0xffff) % 5], 0.95f);
            }
        }

        static float Sq(float v) => v * v;

        static Vector3 Tip(float x, float y, float z, int seed, float high, float wild, out float ox, out float oz)
        {
            ox = (Noise.Pick(seed, 11) - 0.5f) * wild; oz = (Noise.Pick(seed, 12) - 0.5f) * wild;
            return new Vector3(x + ox * 1.5f, y + high, z + oz * 1.5f);
        }

        static void Blade(MeshBuilder m, float x, float y, float z, int seed, float high, float wide, Color foot, Color tip, float wild)
        {
            Vector3 top = Tip(x, y, z, seed, high, wild, out float ox, out float oz);
            foot.a = 0.55f; tip.a = 1;
            float turn = Noise.Pick(seed, 13) * 6; var side = new Vector3(Mathf.Cos(turn) * wide, 0, Mathf.Sin(turn) * wide);
            Vector3 n = new Vector3(-side.z, wide * 2.2f, side.x).normalized;         // looks up more than to the side: it is lit like the ground
            m.Pen = new Vector4(0, 0, -1, 0); m.More = new Vector4(0.45f, 0.4f, 1, 0);
            int a = m.Corner(new Vector3(x + ox, y, z + oz) - side, n, foot), b = m.Corner(new Vector3(x + ox, y, z + oz) + side, n, foot);
            m.Pen = new Vector4(0, 0, -1, high * 0.55f);
            m.Triangle(a, m.Corner(top, n, tip), b);
        }

        // A leaf of a fern: rises, then hangs over. Two triangles.
        static void Leaf(MeshBuilder m, Vector3 foot, float a, float length, Color low, Color high)
        {
            var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var side = new Vector3(-o.z, 0, o.x) * (0.17f * length); low.a = 0.5f; high.a = 1;
            Vector3 middle = foot + (o * 0.55f + Vector3.up * 0.55f) * length, end = foot + (o * 1.15f + Vector3.up * 0.32f) * length, n = (Vector3.up + o * 0.3f).normalized;
            m.Pen = new Vector4(0, 0, -1, 0); m.More = new Vector4(0.5f, 0.5f, 0, 0); int f = m.Corner(foot, n, low);
            m.Pen = new Vector4(0, 0, -1, 0.12f * length); int l = m.Corner(middle - side, n, high), r = m.Corner(middle + side, n, high * 0.9f), t = m.Corner(end, n, high);
            m.Triangle(f, l, r); m.Triangle(l, t, r);
        }

        static void Head(MeshBuilder m, float x, float y, float z, int seed, float high, Color petal, float wild, float size = 0.10f)
        {
            Vector3 top = Tip(x, y, z, seed, high, wild, out _, out _);
            petal.a = 1; m.Pen = new Vector4(0, 0, -1, high * 0.55f); m.More = new Vector4(0.3f, 0.2f, 0, 0);
            int first = m.Points.Count;
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2;
                m.Corner(top + new Vector3(Mathf.Cos(a) * size, size * 0.2f, Mathf.Sin(a) * size), Vector3.up, petal);
            }
            m.Triangle(first, first + 2, first + 1); m.Triangle(first, first + 3, first + 2);
        }
    }
}
