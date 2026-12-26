// River, lake, bridge and the signs of the fords.
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.World
{
    internal static class Waters
    {
        const float Shown = 6.4f;       // from the middle of the river to the line where the water meets the bank

        public static void Build(LandShape land, Store store)
        {
            if (!land.HasRiver) return;
            var parent = store.Group("Water");
            River(land, store, parent);
            Lake(land, store, parent);
            Bridge(land, store);
            Fords(land, store);
        }

        static void River(LandShape land, Store store, Transform parent)
        {
            var material = store.Material(ShaderNames.Water, " river");
            material.SetColor("_Color", new Color(0.16f, 0.42f, 0.55f)); material.SetColor("_FoamColor", new Color(0.86f, 0.96f, 1f)); material.SetFloat("_FlowSpeed", 1.4f);
            float[] across = { -1.6f, -1, -0.6f, 0, 0.6f, 1, 1.6f };
            const float step = 3;
            // pieces of about 120 m, so that only the visible part is drawn
            float end = 0;
            while (end < land.RiverLength && !Mouth(land, end)) end += 2;
            for (float from = 0; from < end; from += 120)
            {
                var m = new MeshBuilder();
                int rows = 0;
                float to = Mathf.Min(from + 120, end);
                for (float s = from; ; s = Mathf.Min(s + step, to))
                {
                    Vector2 p = land.RiverPoint(s), d = land.Direction(s, 7), side = new Vector2(d.y, -d.x);
                    foreach (float a in across)
                    {
                        Vector2 q = p + side * (a * Shown);
                        float u = Mathf.Clamp01(0.5f + 0.5f * a);
                        if (Mathf.Abs(a) >= 1)      // no foam where the bank has ended and the lake begins
                            u = Mathf.Lerp(u, 0.5f + 0.2f * Mathf.Sign(a), Mathf.Clamp01((LandShape.WaterLevel - land.Height(q.x, q.y) - 0.2f) * 2));
                        m.Corner(new Vector3(q.x, LandShape.WaterLevel, q.y), Vector3.up, Color.white, new Vector2(u, s));
                    }
                    if (rows++ > 0)
                        for (int k = 0; k < across.Length - 1; k++)
                        {
                            int b = (rows - 2) * across.Length + k, c = b + across.Length;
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
            Vector2 p = land.RiverPoint(s), d = land.Direction(s, 7), side = new Vector2(d.y, -d.x) * (Shown + 4);
            return land.Height(p.x + side.x, p.y + side.y) < LandShape.WaterLevel - 0.3f && land.Height(p.x - side.x, p.y - side.y) < LandShape.WaterLevel - 0.3f;
        }

        static void Lake(LandShape land, Store store, Transform parent)
        {
            if (!land.HasLake) return;
            var material = store.Material(ShaderNames.Water, " lake");
            material.SetColor("_Color", new Color(0.16f, 0.42f, 0.55f)); material.SetColor("_FoamColor", new Color(0.86f, 0.96f, 1f)); material.SetFloat("_FlowSpeed", 0.3f);
            // A net of 5 m squares wherever there is water below. uv.x is 0 at the shore, where the shader paints foam.
            const float cell = 5;
            var m = new MeshBuilder();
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
                    if (LandShape.Outside(x0 + x * cell, z0 + z * cell) < 12) continue;         // there it is the river
                    m.Triangle(Corner(a), Corner(c), Corner(b)); m.Triangle(Corner(b), Corner(c), Corner(d));
                }
            store.Show(m.ToMesh("Lake"), material, parent, false);

            int Corner(int i)
            {
                if (index[i] > 0) return index[i] - 1;
                float x = x0 + i % (n + 1) * cell, z = z0 + i / (n + 1) * cell;
                float across = 0.22f + 0.56f * Mathf.PingPong(x + 0.4f * z, 40) / 40;
                int made = m.Corner(new Vector3(x, LandShape.WaterLevel - 0.03f, z), Vector3.up, Color.white, new Vector2(across * Mathf.Clamp01(deep[i] / 1.1f), z * 0.8f - 0.3f * x));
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
            var m = new MeshBuilder();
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
            store.Show(m.ToMesh("Bridge"), store.Material(ShaderNames.Painted), store.Group("Crossings"), true);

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
            var m = new MeshBuilder();
            Color wood = MeshBuilder.Hex(0x7A4A2B), cloth = MeshBuilder.Hex(0xC8402F);
            for (int f = 1; f < land.Data.Crossings.Length; f++)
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
                    m.Lump(new Vector3(p.x, land.Height(p.x, p.y) + 0.06f, p.y), new Vector3(size, 0.24f + size * 0.2f, size * 0.85f), MeshBuilder.Times(c, 0.6f), c, false, 0.18f, i * 7 + f);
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
            store.Show(m.ToMesh("Fords"), store.Material(ShaderNames.Painted), store.Group("Fords"), true);
            Shallows(land, store);
        }

        // Light water over the sand of a ford, with foam where the river gets deep again: here one can walk.
        static void Shallows(LandShape land, Store store)
        {
            var material = store.Material(ShaderNames.Water, " ford");
            material.SetColor("_Color", new Color(0.36f, 0.58f, 0.57f)); material.SetColor("_FoamColor", new Color(0.86f, 0.96f, 1f)); material.SetFloat("_FlowSpeed", 1.8f);
            var m = new MeshBuilder();
            const int rows = 16, columns = 12;
            const float reach = 7.5f;
            for (int f = 1; f < land.Data.Crossings.Length; f++)
            {
                Circle ford = land.Data.Crossings[f];
                land.RiverDistance(ford.X, ford.Z, out float s);
                int first = m.Points.Count;
                for (int r = 0; r <= rows; r++)
                    for (int k = 0; k <= columns; k++)
                    {
                        float a = Mathf.Lerp(-1.25f, 1.25f, k / (float)columns), v = Mathf.Lerp(-1, 1, r / (float)rows);
                        float at = s + v * reach * Mathf.Lerp(0.7f, 1.2f, Noise.At(a * 6.4f + 50 * Mathf.Sign(v), f * 30, 2.6f, 77));
                        Vector2 d = land.Direction(at, 7), q = land.RiverPoint(at) + new Vector2(d.y, -d.x) * (a * Shown);
                        float bank = Mathf.Clamp(Mathf.Min(1 - Mathf.Abs(a), (1 - Mathf.Abs(v)) * 2.4f), 0, 0.42f);
                        m.Corner(new Vector3(q.x, LandShape.WaterLevel + 0.03f, q.y), Vector3.up, Color.white, new Vector2(bank * 0.5f, at));
                    }
                for (int r = 0; r < rows; r++)
                    for (int k = 0; k < columns; k++)
                    {
                        int b = first + r * (columns + 1) + k, c = b + columns + 1;
                        m.Triangle(b, b + 1, c); m.Triangle(b + 1, c + 1, c);
                    }
            }
            Upwards(m);
            store.Show(m.ToMesh("Shallows"), material, store.Group("Shallows"), false);
        }
    }
}
