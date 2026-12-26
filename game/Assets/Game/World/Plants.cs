// Everything green that is not a resource: the woods outside the play area, grass, reeds and flowers.
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.World
{
    internal static class Plants
    {
        static Color Hex(int rgb) => MeshBuilder.Hex(rgb);
        static readonly Color[] Leaf = { Hex(0x5E9A48), Hex(0x78AC4C), Hex(0x4C8A4C), Hex(0x6B9F46), Hex(0x86A84A), Hex(0x568F4E) };
        static readonly Color[] Pine = { Hex(0x3F7A50), Hex(0x4A8656), Hex(0x357048) };
        static readonly Color[] Petal = { Hex(0xF6F0E2), Hex(0xF2C14E), Hex(0xE0605A), Hex(0xB98AE6), Hex(0xF6F0E2) };
        static readonly Color Bark = Hex(0x6B4630);

        // ---------- woods ----------

        public static void Woods(LandShape land, Store store)
        {
            var parent = store.Group("Woods");
            var material = store.Material(ShaderNames.Painted);
            Band(land, store, parent, material, 3, 30, 4.9f, 0, 106);
            Band(land, store, parent, material, 30, 62, 5.4f, 1, 127);
            Band(land, store, parent, material, 62, 230, 8.5f, 2, 180);
            Band(land, store, parent, material, 230, 860, 20, 3, 480);
        }

        // Trees between two distances from the play area. detail: 0 = near, 3 = far.
        static void Band(LandShape land, Store store, Transform parent, Material material, float from, float to, float gap, int detail, float tile)
        {
            float low = -to, high = LandShape.Area + to;
            int tiles = Mathf.CeilToInt((high - low) / tile);
            for (int tz = 0; tz < tiles; tz++)
                for (int tx = 0; tx < tiles; tx++)
                {
                    var m = new MeshBuilder();
                    int x0 = Mathf.CeilToInt((low + tx * tile) / gap), x1 = Mathf.CeilToInt((low + (tx + 1) * tile) / gap);
                    int z0 = Mathf.CeilToInt((low + tz * tile) / gap), z1 = Mathf.CeilToInt((low + (tz + 1) * tile) / gap);
                    for (int iz = z0; iz < z1; iz++)
                        for (int ix = x0; ix < x1; ix++)
                        {
                            int seed = ix * 733 + iz * 1291 + detail * 77;
                            float x = (ix + Noise.Pick(seed, 1) * 0.8f) * gap, z = (iz + Noise.Pick(seed, 2) * 0.8f) * gap, e = LandShape.Outside(x, z);
                            if (e < from || e >= to || Noise.Pick(seed, 3) > land.Forest(x, z) * 1.05f) continue;
                            float y = land.Height(x, z);
                            if (y > 118 + 30 * Noise.Pick(seed, 4)) continue;           // the tree line
                            Tree(m, new Vector3(x, y - 0.3f, z), seed, detail, y, z);
                        }
                    if (m.Triangles.Count > 0) store.Show(m.ToMesh("Wood " + detail), material, parent, detail == 0);
                }
        }

        static void Tree(MeshBuilder m, Vector3 foot, int seed, int detail, float height, float z)
        {
            float size = Mathf.Lerp(0.8f, 1.3f, Noise.Pick(seed, 5)) * (detail < 2 ? 1 : detail == 2 ? 1.15f : 1.9f), turn = Noise.Pick(seed, 6) * 6;
            float north = Mathf.Clamp01((height - 12) / 40 + (z - 128) / 900 + 0.25f);
            if (Noise.Pick(seed, 7) < north)
            {
                Color c = Pine[seed % 3 < 0 ? 0 : seed % 3], dark = MeshBuilder.Times(c, 0.45f), light = MeshBuilder.Times(c, 1.25f);
                int sides = detail == 0 ? 7 : detail < 3 ? 5 : 4;
                float h = 8.2f * size;
                if (detail < 2) m.Cone(foot, 0.45f * size, 2.4f * size, 4, Bark, Bark, turn);
                m.Cone(foot + Vector3.up * h * 0.14f, 2.35f * size, h * 0.52f, sides, dark, Color.Lerp(c, light, 0.3f), turn);
                m.Cone(foot + Vector3.up * h * 0.38f, 1.75f * size, h * 0.42f, sides, dark, Color.Lerp(c, light, 0.6f), turn + 0.4f);
                if (detail < 3) m.Cone(foot + Vector3.up * h * 0.62f, 1.15f * size, h * 0.38f, sides, c, light, turn + 0.8f);
            }
            else
            {
                Color c = Leaf[(seed & 0x7fffffff) % 6], dark = MeshBuilder.Times(c, 0.42f), light = MeshBuilder.Times(c, 1.22f);
                if (detail < 2) m.Cone(foot, 0.5f * size, 5f * size, 4, MeshBuilder.Times(Bark, 0.7f), Bark, turn);
                m.Lump(foot + new Vector3(0, 4.7f * size, 0), new Vector3(2.35f, 2.35f, 2.35f) * size, dark, light, detail == 0, 0.13f, seed);
                if (detail < 3) m.Lump(foot + new Vector3(Mathf.Cos(turn) * 1.2f, 6.2f, Mathf.Sin(turn) * 1.2f) * size, new Vector3(1.55f, 1.4f, 1.55f) * size, Color.Lerp(dark, c, 0.5f), light, false, 0.12f, seed + 5);
            }
        }

        // ---------- grass ----------

        /// Blades with CM/Land: alpha 0 at the foot and 1 at the tip, so that the shader can bend them.
        public static void Grass(LandShape land, Store store)
        {
            var parent = store.Group("Grass");
            var material = store.Material(ShaderNames.Land);
            const float tile = 80, gap = 2.35f;
            for (float tz = -32; tz < 288; tz += tile)
                for (float tx = -32; tx < 288; tx += tile)
                {
                    var m = new MeshBuilder();
                    for (int iz = Mathf.CeilToInt(tz / gap); iz * gap < tz + tile; iz++)
                        for (int ix = Mathf.CeilToInt(tx / gap); ix * gap < tx + tile; ix++)
                        {
                            int seed = ix * 947 + iz * 1613;
                            float x = (ix + Noise.Pick(seed, 1)) * gap, z = (iz + Noise.Pick(seed, 2)) * gap;
                            Tuft(land, m, x, z, seed);
                        }
                    if (m.Triangles.Count > 0) store.Show(m.ToMesh("Grass"), material, parent, false);
                }

            // The hero stands at the shrine at human size, so the grass there is thick and fine.
            if (land.Data == null) return;
            V2 shrine = land.Data.Shrine;
            var close = new MeshBuilder();
            for (int i = 0; i < 2600; i++)
            {
                float a = i * 2.39996f, r = 3.8f + 15 * Mathf.Sqrt(i / 2600f), x = shrine.X + Mathf.Cos(a) * r, z = shrine.Z + Mathf.Sin(a) * r, y = land.Height(x, z);
                if (land.RoadDistance(x, z) < 1.6f) continue;
                Color ground = land.Colour(x, z, y, 1, 0, true), tip = Color.Lerp(MeshBuilder.Times(ground, 1.35f), Hex(0xC9D66B), 0.2f);
                float high = Mathf.Lerp(0.12f, 0.34f, Noise.Pick(i, 71));
                for (int k = 0; k < 3; k++) Blade(close, x, y - 0.02f, z, i * 7 + k * 31, high * (1 - k * 0.2f), 0.016f, ground, tip, 0.28f);
                if (i % 23 == 0) Head(close, x, y - 0.02f, z, i * 7, high, Petal[i % 5], 0.28f, 0.035f);
            }
            store.Show(close.ToMesh("Grass at the shrine"), material, parent, false);
        }

        static void Tuft(LandShape land, MeshBuilder m, float x, float z, int seed)
        {
            if (land.Data != null && (new V2(x, z) - land.Data.Shrine).Length < 19) return;      // finer grass grows there
            float y = land.Height(x, z);
            bool wet = false;
            if (land.HasRiver)
            {
                float d = land.RiverDistance(x, z, out _);
                wet = d < 8.4f && d > 5.6f && land.FordAmount(x, z) < 0.05f && !land.OnBridge(x, z, out _);
                if (!wet && d < 8) return;
            }
            if (y < LandShape.WaterLevel - 0.3f) return;
            Color ground = land.Colour(x, z, y, 1, 0, true);
            if (wet)
            {
                if (Noise.At(x, z, 11, 3) < 0.52f) return;                              // reeds stand in groups
                for (int k = 0; k < 4; k++) Blade(m, x, y - 0.1f, z, seed + k * 31, Mathf.Lerp(1.1f, 2f, Noise.Pick(seed, k + 40)), 0.11f, Hex(0x4F7A46), Hex(0xB7B45C));
                return;
            }
            if (Noise.Pick(seed, 9) > ground.a * (0.25f + 0.8f * Noise.At(x, z, 14, 21))) return;
            bool flowers = Noise.At(x, z, 17, 33) > 0.66f;
            Color foot = MeshBuilder.Times(ground, 0.85f), tip = Color.Lerp(MeshBuilder.Times(ground, 1.45f), Hex(0xC9D66B), 0.25f);
            for (int k = 0; k < 3; k++)
            {
                bool petal = flowers && k < 2;
                float high = Mathf.Lerp(0.38f, 0.85f, Noise.Pick(seed, k + 50));
                Blade(m, x, y - 0.04f, z, seed + k * 31, high, 0.075f, foot, petal ? Color.Lerp(ground, Petal[(seed & 0xffff) % 5], 0.12f) : tip);
                if (petal) Head(m, x, y - 0.04f, z, seed + k * 31, high, Petal[(seed & 0xffff) % 5]);
            }
        }

        static Vector3 Tip(float x, float y, float z, int seed, float high, float wild, out float ox, out float oz)
        {
            ox = (Noise.Pick(seed, 11) - 0.5f) * wild; oz = (Noise.Pick(seed, 12) - 0.5f) * wild;
            return new Vector3(x + ox * 1.5f, y + high, z + oz * 1.5f);
        }

        // Three-sided, so it is seen from everywhere with three triangles.
        static void Blade(MeshBuilder m, float x, float y, float z, int seed, float high, float wide, Color foot, Color tip, float wild = 0.9f)
        {
            Vector3 top = Tip(x, y, z, seed, high, wild, out float ox, out float oz);
            foot.a = 0; tip.a = 1;
            int first = m.Points.Count;
            float turn = Noise.Pick(seed, 13) * 6;
            for (int i = 0; i < 3; i++)
            {
                float a = turn + i * Mathf.PI * 2 / 3;
                m.Corner(new Vector3(x + ox + Mathf.Cos(a) * wide, y, z + oz + Mathf.Sin(a) * wide), Vector3.up, foot);
            }
            int t = m.Corner(top, Vector3.up, tip);
            for (int i = 0; i < 3; i++) m.Triangle(first + (i + 1) % 3, first + i, t);
        }

        static void Head(MeshBuilder m, float x, float y, float z, int seed, float high, Color petal, float wild = 0.9f, float size = 0.12f)
        {
            Vector3 top = Tip(x, y, z, seed, high, wild, out _, out _);
            petal.a = 1;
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
