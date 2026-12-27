// River, lake, bridge and the signs of the fords.
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.World
{
    internal static class Waters
    {
        // The water reaches this far beyond the deep part. Its depth is known at every corner, so the shader makes the shore line itself.
        const float Bank = 4.2f;

        public static void Build(LandShape land, Store store)
        {
            if (!land.HasRiver && !land.HasLake) return;
            var look = land.Climate; var material = store.Material("CM/River");
            material.SetColor("_Deep", look.Deep); material.SetColor("_Shallow", look.Shallow); material.SetFloat("_Ice", look.Ice);
            var parent = store.Group("Water");
            if (land.HasRiver) { River(land, store, parent, material); Bridge(land, store); Fords(land, store); }
            Lake(land, store, parent, material);
        }

        static MeshBuilder Water() => new MeshBuilder { Rich = true, Precise = true };

        static void River(LandShape land, Store store, Transform parent, Material material)
        {
            const float step = 2.5f; const int columns = 14;
            float shown = land.RiverHalfWidth + Bank, end = 0;
            while (end < land.RiverLength && !Mouth(land, end)) end += 2;
            // pieces of about 220 m, so that only the visible part is drawn
            for (float from = 0; from < end; from += 220)
            {
                var m = Water();
                int rows = 0;
                float to = Mathf.Min(from + 220, end);
                for (float s = from; ; s = Mathf.Min(s + step, to))
                {
                    Vector2 p = land.RiverPoint(s), d = land.Direction(s, 7), side = new Vector2(d.y, -d.x);
                    for (int k = 0; k <= columns; k++)
                    {
                        float a = k / (float)columns * 2 - 1; a = Mathf.Sign(a) * Mathf.Pow(Mathf.Abs(a), 0.8f); Vector2 q = p + side * (a * shown);
                        float ford = land.FordAmount(q.x, q.y);
                        m.Pen = new Vector4(a * shown, s, 0, 0); m.More = new Vector4(LandShape.WaterLevel - land.Height(q.x, q.y), Mathf.Lerp(1.3f, 0.5f, a * a) * (1 + 0.5f * ford), ford, 0);
                        m.Corner(new Vector3(q.x, LandShape.WaterLevel, q.y), Vector3.up, Color.white);
                    }
                    if (rows++ > 0)
                        for (int k = 0; k < columns; k++)
                        {
                            int b = (rows - 2) * (columns + 1) + k, c = b + columns + 1;
                            m.Triangle(b, b + 1, c); m.Triangle(b + 1, c + 1, c);
                        }
                    if (s >= to) break;
                }
                Upwards(m);
                store.Show(m.ToMesh("River"), material, parent, false);
            }
        }

        // The river ends where the lake is wider than the river.
        static bool Mouth(LandShape land, float s)
        {
            float reach = land.RiverHalfWidth + Bank + 1;
            Vector2 p = land.RiverPoint(s), d = land.Direction(s, 7), side = new Vector2(d.y, -d.x) * reach;
            return land.Height(p.x + side.x, p.y + side.y) < LandShape.WaterLevel - 0.3f && land.Height(p.x - side.x, p.y - side.y) < LandShape.WaterLevel - 0.3f;
        }

        static void Lake(LandShape land, Store store, Transform parent, Material material)
        {
            if (!land.HasLake) return;
            // A net of squares wherever there is water below.
            float cell = land.Lake.R > 60 ? 4 : 2;
            var m = Water();
            int n = Mathf.CeilToInt((land.Lake.R + 34) * 2 / cell);
            float x0 = land.Lake.X - n * cell / 2, z0 = land.Lake.Z - n * cell / 2;
            var deep = new float[(n + 1) * (n + 1)];
            var index = new int[deep.Length];
            for (int i = 0; i < deep.Length; i++) deep[i] = LandShape.WaterLevel - land.Height(x0 + i % (n + 1) * cell, z0 + i / (n + 1) * cell);
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    int a = z * (n + 1) + x, b = a + 1, c = a + n + 1, d = c + 1;
                    if (deep[a] <= 0 && deep[b] <= 0 && deep[c] <= 0 && deep[d] <= 0) continue;
                    if (land.HasRiver && LandShape.Outside(x0 + x * cell, z0 + z * cell) < 12 && land.LakeDistance(x0 + x * cell, z0 + z * cell) > 0) continue;         // there it is the river
                    m.Triangle(Corner(a), Corner(c), Corner(b)); m.Triangle(Corner(b), Corner(c), Corner(d));
                }
            if (m.Triangles.Count > 0) store.Show(m.ToMesh("Lake"), material, parent, false);

            int Corner(int i)
            {
                if (index[i] > 0) return index[i] - 1;
                float x = x0 + i % (n + 1) * cell, z = z0 + i / (n + 1) * cell;
                m.Pen = new Vector4(x, z, 0, 0); m.More = new Vector4(deep[i], 0.14f, 0, 0);
                int made = m.Corner(new Vector3(x, LandShape.WaterLevel - 0.03f, z), Vector3.up, Color.white);
                index[i] = made + 1;
                return made;
            }
        }

        static void Upwards(MeshBuilder m)
        {
            for (int i = 0; i < m.Triangles.Count; i += 3)
            {
                int a = m.Triangles[i], b = m.Triangles[i + 1], c = m.Triangles[i + 2];
                if (Vector3.Cross(m.Points[b] - m.Points[a], m.Points[c] - m.Points[a]).y < 0) { m.Triangles[i + 1] = c; m.Triangles[i + 2] = b; }
            }
        }
        static readonly Color Stone = MeshBuilder.Hex(0xA79E92), StoneDark = MeshBuilder.Hex(0x746D70), StoneLight = MeshBuilder.Hex(0xC4B8A4);

        // An old stone bridge with two arches. The road runs over it, the river under it.
        static void Bridge(LandShape land, Store store)
        {
            if (!land.Bridge(out Vector2 at, out Vector2 across, out Vector2 along)) return;
            var m = MeshBuilder.Stone(Paint.Pebbles, 3.2f);
            const float length = LandShape.BridgeHalfLength, half = LandShape.BridgeHalfWidth, wall = 0.45f;
            Vector3 U = new Vector3(across.x, 0, across.y), V = new Vector3(along.x, 0, along.y), O = new Vector3(at.x, 0, at.y);
            Vector3 P(float u, float v, float y) => O + U * u + V * v + Vector3.up * y;
            Color Shade(int a, int b) => Color.Lerp(Stone, Noise.Pick(a, b) > 0.5f ? StoneLight : StoneDark, 0.45f * Noise.Pick(b, a + 5));

            const int nu = 24, nv = 10;
            for (int i = 0; i < nu; i++)
                for (int k = 0; k < nv; k++)
                {
                    float shift = (k & 1) * 0.5f;                      // paving stones, every second row moved
                    float u0 = Mathf.Lerp(-length, length, Mathf.Clamp01((i + shift) / nu)), u1 = Mathf.Lerp(-length, length, Mathf.Clamp01((i + 1 + shift) / nu));
                    if (k % 2 == 1 && i == 0) u0 = -length;
                    float v0 = Mathf.Lerp(-half, half, k / (float)nv), v1 = Mathf.Lerp(-half, half, (k + 1f) / nv);
                    Color c = Color.Lerp(Shade(i, k), MeshBuilder.Hex(0xA9855C), 0.45f * (1 - Mathf.Abs(v0 + v1) / (2 * half)));
                    Upper(m, P(u0, v0, land.Deck(u0)), P(u0, v1, land.Deck(u0)), P(u1, v1, land.Deck(u1)), P(u1, v0, land.Deck(u1)), c);
                }
            foreach (int side in new[] { -1, 1 })
            {
                float outer = side * (half + wall), inner = side * half;
                const int parts = 28;
                for (int i = 0; i < parts; i++)
                {
                    float u0 = Mathf.Lerp(-length - 0.6f, length + 0.6f, i / (float)parts), u1 = Mathf.Lerp(-length - 0.6f, length + 0.6f, (i + 1f) / parts);
                    float d0 = land.Deck(Mathf.Clamp(u0, -length, length)), d1 = land.Deck(Mathf.Clamp(u1, -length, length));
                    float rail = 0.85f + ((i & 1) == 0 ? 0.12f : 0);
                    Color c = Shade(i, side + 40), low = MeshBuilder.Times(c, 0.6f), high = MeshBuilder.Times(c, 1.1f);
                    // outside wall with the arches, inside of the rail, top of the rail
                    Side(m, P(u0, outer, Arch(u0, d0)), P(u0, outer, d0 + rail), P(u1, outer, d1 + rail), P(u1, outer, Arch(u1, d1)), V * side, low, high);
                    Side(m, P(u0, inner, d0 - 0.1f), P(u0, inner, d0 + rail), P(u1, inner, d1 + rail), P(u1, inner, d1 - 0.1f), V * -side, low, high);
                    Upper(m, P(u0, inner, d0 + rail), P(u0, outer, d0 + rail), P(u1, outer, d1 + rail), P(u1, inner, d1 + rail), high);
                }
                foreach (float u in new[] { -length - 0.2f, 0, length + 0.2f })       // posts
                    m.Block(P(u, side * (half + wall * 0.5f), land.Deck(Mathf.Clamp(u, -length, length)) - 1.2f), U * 0.55f, V * 0.55f, 2.5f, StoneDark, StoneLight);
            }
            // under the arches: the vault and the pier in the river
            const int vault = 20;
            for (int i = 0; i < vault; i++)
            {
                float u0 = Mathf.Lerp(-length, length, i / (float)vault), u1 = Mathf.Lerp(-length, length, (i + 1f) / vault);
                Vector3 a = P(u0, -half - wall, Arch(u0, land.Deck(u0))), b = P(u0, half + wall, Arch(u0, land.Deck(u0)));
                Vector3 c = P(u1, half + wall, Arch(u1, land.Deck(u1))), d = P(u1, -half - wall, Arch(u1, land.Deck(u1)));
                Side(m, a, b, c, d, Vector3.down, StoneDark, StoneDark);
            }
            m.Block(P(0, 0, -2.4f), U * 0.8f, V * (half + 1.1f), 2.2f, StoneDark, Stone);
            store.Show(m.ToMesh("Bridge"), Stones(land, store), store.Group("Crossings"), true);

            float Arch(float u, float deck)
            {
                float t = (Mathf.Abs(u) - 4.1f) / 3.3f;                 // the middle of each arch is 4.1 m from the pier
                return Mathf.Abs(t) >= 1 ? -2.4f : Mathf.Lerp(-1.4f, deck - 0.42f, Mathf.Sqrt(1 - t * t));
            }
        }

        static void Upper(MeshBuilder m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color colour) => Side(m, a, b, c, d, Vector3.up, colour, colour);

        /// A face that looks towards a direction, whatever the order of its corners. a and d are its low corners.
        static void Side(MeshBuilder m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 towards, Color low, Color high)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a) + Vector3.Cross(c - a, d - a), towards) >= 0) m.Face(a, b, c, d, low, high);
            else m.Face(d, c, b, a, low, high);
        }

        // Flat stones in the shallow water and two pairs of posts with red cloth, so that a ford is seen from high above.
        static void Fords(LandShape land, Store store)
        {
            if (land.FirstFord >= land.Data.Crossings.Length) return;
            var m = MeshBuilder.Stone(Paint.Pebbles, 3.2f);
            Color wood = MeshBuilder.Hex(0x7A4A2B), cloth = MeshBuilder.Hex(0xC8402F);
            for (int f = land.FirstFord; f < land.Data.Crossings.Length; f++)
            {
                Circle ford = land.Data.Crossings[f];
                land.RiverDistance(ford.X, ford.Z, out float s);
                Vector2 along = land.Direction(s, 8), over = new Vector2(-along.y, along.x);
                for (int i = 0; i < 46; i++)
                {
                    float u = Mathf.Lerp(-5.8f, 5.8f, Noise.Pick(i, f)), v = Mathf.Lerp(-6.4f, 6.4f, Noise.Pick(i, f + 9));
                    if (Mathf.Abs(v) < 2 && i % 3 > 0) continue;        // the way itself is mostly free
                    Vector2 p = new Vector2(ford.X, ford.Z) + over * u + along * v;
                    float size = Mathf.Lerp(0.3f, 0.85f, Noise.Pick(i, f + 17));
                    Color c = Color.Lerp(StoneDark, StoneLight, Noise.Pick(i, f + 23));
                    m.Boulder(new Vector3(p.x, land.Height(p.x, p.y) + 0.06f, p.y), new Vector3(size, 0.24f + size * 0.2f, size * 0.85f), Quaternion.Euler(0, i * 40, 0), c, false, 0.18f, i * 7 + f);
                }
                foreach (int a in new[] { -1, 1 })
                    foreach (int b in new[] { -1, 1 })
                    {
                        Vector2 p = new Vector2(ford.X, ford.Z) + over * (a * 9.5f) + along * (b * 3.6f);
                        var foot = new Vector3(p.x, land.Height(p.x, p.y) - 0.3f, p.y);
                        Vector3 o = new Vector3(over.x, 0, over.y) * 0.13f, l = new Vector3(along.x, 0, along.y) * 0.13f;
                        m.Block(foot, l, o, 3.3f, MeshBuilder.Times(wood, 0.6f), wood);
                        Vector3 top = foot + Vector3.up * 3.1f, out1 = l * 8;
                        m.Face(top, top + out1 * 0.98f - Vector3.up * 0.35f, top + out1 - Vector3.up * 0.75f, top - Vector3.up * 0.95f, cloth, cloth);
                        m.Face(top - Vector3.up * 0.95f, top + out1 - Vector3.up * 0.75f, top + out1 * 0.98f - Vector3.up * 0.35f, top, cloth, cloth);
                    }
            }
            store.Show(m.ToMesh("Fords"), Stones(land, store), store.Group("Fords"), true);
        }

        // The same material as the rocks. The stones of a bridge carry snow like the land.
        static Material Stones(LandShape land, Store store) { var m = store.Material("CM/Stone"); m.SetFloat("_Frost", land.Climate.Frost); return m; }

    }
}
