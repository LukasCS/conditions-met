// Parts that the buildings of all peoples share, and the third look (".3") of the Hearthfolk. The buildings themselves: Buildings.cs, BuildingsHearth.cs,
// BuildingsLiraen.cs, BuildingsDorrim.cs, BuildingsGorrak.cs. The first versions are kept in First/FirstBuildings.cs.
using System;
using System.Collections.Generic;
using UnityEngine;
using static CM.Art.Num;

namespace CM.Art
{
    internal static partial class Buildings
    {
        /// Age of the building that this thread is making: 3 = slate roofs, walls of stone, gold. Set only by Third.
        [ThreadStatic] static int age;
        static bool Rich => age == 3;
        static Color TileNow => Rich ? Slate : P.Tile;
        internal static readonly Color Slate = P.Hex(0x55687E), SlateDark = P.Hex(0x34435A), Pale = P.Hex(0xD8CDB6);

        /// The third look: the second one with slate and gold, and what Extras adds.
        internal static Func<Model> Third(Func<Model> second) => () => { age = 3; try { return second(); } finally { age = 0; } };

        /// Cloth in the colour of the side: red until the battle says something else (Extra group 1, see CMPainted.shader).
        internal static void Cloth(Kit k, Color c, Action draw) { k.Group = 1; k.Use(c); k.As(Matter.Cloth); draw(); k.Group = 0; }

        internal static void Mold(Kit k, Func<Vector3, float> f, Vector3 lo, Vector3 hi, float step, Func<Vector3, Vector3, Color> colour = null)
        {
            Color paint = k.Paint; float y0 = lo.y, y1 = hi.y;
            k.Clay(f, Kit.Lines(lo.x, hi.x, step), Kit.Lines(lo.y, hi.y, step), Kit.Lines(lo.z, hi.z, step), colour ?? ((p, n) => P.Mul(paint, Lerp(0.84f, 1.06f, Mathf.InverseLerp(y0, y1, p.y)))));
        }

        /// Nothing built by hand is quite straight: points move a little, neighbours together. The ground line stays.
        internal static void Crook(Kit k, float metres, int seed)
        {
            for (int i = 0; i < k.Pos.Count; i++)
            {
                Vector3 p = k.Pos[i], q = p * 0.42f + new Vector3(seed * 3.7f, seed * 1.3f, seed * 7.1f); float up = Mathf.Clamp01(p.y * 0.5f);
                k.Pos[i] = p + new Vector3(Noise(q), 0.7f * Noise(q + new Vector3(31, 0, 0)), Noise(q + new Vector3(0, 0, 57))) * (metres * up);
            }
        }

        static int Seed(string id) { int s = 0; foreach (char c in id) s = s * 31 + c & 0xFFF; return s % 97; }

        /// The last step of every building.
        internal static Model Done(string id, Kit k, float shade = 1, float crook = 0.085f)
        {
            if (Rich) Extras(id, k);
            Crook(k, crook, Seed(id)); k.Darken(shade, true, 60, 0.36f); return new Model(id, k);
        }

        // ---- shared parts ----

        /// Round stone tower or base with courses of single stones.
        internal static void RoundWall(Kit k, Vector3 at, float r0, float r1, float h, int courses, int stones, int seed, Color a, Color b)
        {
            using (k.At(at))
            {
                k.Use(P.Mul(b, 0.7f)); k.As(Matter.Stone); k.Turn(18, r0 * 0.94f, -0.1f, r1 * 0.94f, h);
                for (int c = 0; c < courses; c++)
                    for (int i = 0; i < stones; i++)
                    {
                        float w = 360f / stones, turn = (c % 2) * w * 0.5f + Hash(c, seed) * 6, t0 = (float)c / courses, r = Lerp(r0, r1, t0), v = Hash(i, c, seed);
                        k.Use(P.Mix(a, b, v)); k.As(Matter.Stone); k.Sector(r * 0.80f, r * (0.985f + 0.05f * Hash(i, c, seed + 1)), turn + i * w + 0.9f, turn + (i + 1) * w - 0.9f, h * t0 + 0.015f, h * (t0 + 1f / courses) - 0.015f, 2, 0.045f);
                    }
            }
        }

        /// Battlements along a line in X.
        internal static void Merlons(Kit k, Vector3 a, Vector3 b, int n, float h, float thick, Color c, int seed)
        {
            Vector3 d = b - a; Quaternion turn = Quaternion.FromToRotation(Vector3.right, d.normalized); float w = d.magnitude / n;
            for (int i = 0; i < n; i++) { k.Use(P.Mul(c, 0.9f + 0.2f * Hash(i, seed))); k.As(Matter.Stone); using (k.At(Vector3.Lerp(a, b, (i + 0.5f) / n), turn)) k.Box(V(0, h * 0.5f, 0), V(w * 0.58f, h * (0.95f + 0.12f * Hash(i, seed, 2)), thick), 0.06f); }
        }

        /// Pointed roof with rows of slates over a round or square body.
        internal static void Spire(Kit k, Vector3 at, float r, float h, int rows, int around, Color a, Color b, bool ball = true)
        {
            using (k.At(at))
            {
                k.Use(P.WoodDark); k.Turn(around, r * 0.97f, -0.06f, r * 0.90f, 0.02f, 0, h * 0.96f);
                for (int row = 0; row < rows; row++)
                {
                    float t = (float)row / rows, t1 = (row + 1.35f) / rows, r0 = r * (1.05f - t) * (1 + 0.10f * (1 - t)), y0 = h * Mathf.Pow(t, 0.92f), r1 = r * Mathf.Max(0.02f, 1.0f - t1), y1 = h * Mathf.Min(1, Mathf.Pow(t1, 0.92f)); int n = Mathf.Max(5, Mathf.RoundToInt(around * (1 - t * 0.7f)));
                    for (int i = 0; i < n; i++)
                    {
                        float w = 360f / n, m = (i + 0.5f * (row % 2)) * w, v = Hash(i, row, 7); k.Use(P.Mix(a, b, v)); k.As(Matter.Stone);
                        Vector3 p0 = Polar(m - w * 0.49f, r0, y0), p1 = Polar(m + w * 0.49f, r0, y0), q0 = Polar(m - w * 0.40f, r1, y1), q1 = Polar(m + w * 0.40f, r1, y1), o = Polar(m, 0.055f * r + 0.03f, 0.05f); Vector3 mid = Polar(m, r0 * 1.04f, y0 - 0.05f * r);
                        Vector3 nn = Vector3.Cross(q0 - p0, p1 - p0).normalized; if (Vector3.Dot(nn, o) < 0) nn = -nn; int s = k.Vert(p0 + o, nn, P.Mul(k.Paint, 1.10f));
                        int s1 = k.Vert(mid + o, nn, P.Mul(k.Paint, 1.18f)), s2 = k.Vert(p1 + o, nn, P.Mul(k.Paint, 1.10f)), s3 = k.Vert(q1, nn, P.Mul(k.Paint, 0.72f)), s4 = k.Vert(q0, nn, P.Mul(k.Paint, 0.72f)); k.Tri(s, s1, s2); k.Tri(s, s2, s3); k.Tri(s, s3, s4);
                        Vector3 low = -Vector3.up; int e = k.Vert(p0, low, P.Mul(k.Paint, 0.5f)), e1 = k.Vert(p1, low, P.Mul(k.Paint, 0.5f)), e2 = k.Vert(p1 + o, low, P.Mul(k.Paint, 0.6f)), e3 = k.Vert(mid + o, low, P.Mul(k.Paint, 0.6f)), e4 = k.Vert(p0 + o, low, P.Mul(k.Paint, 0.6f)); k.Tri(e, e2, e1); k.Tri(e, e3, e2); k.Tri(e, e4, e3);
                    }
                }
                if (ball) { k.Use(P.Gold, 0.75f); k.Turn(9, 0.02f, h * 0.90f, r * 0.13f, h * 0.93f, r * 0.055f, h * 0.99f, r * 0.10f, h * 1.05f, r * 0.03f, h * 1.12f, 0, h * 1.24f); }
            }
        }

        /// A leaf along +Y, folded in the middle, tip bent forward.
        internal static void Leaf(Kit k, Vector3 at, Quaternion turn, float length, float width, float bend = 0.16f)
        {
            Color c = k.Paint; using (k.At(at, turn)) k.Sheet(2, 3, (u, v) => { float w = width * 0.5f * Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp01(v * 0.97f + 0.02f), 0.72f)), x = u * 2 - 1; return V(x * w, v * length, length * (bend * v * v) + Mathf.Abs(x) * width * 0.16f); }, true, (u, v) => P.Mul(c, 0.86f + 0.26f * v - (u > 0.4f && u < 0.6f ? 0.10f : 0)));
        }

        /// A mass of leaves: soft lumps under leaves that lie over each other like scales, tips down and out. wind = metres it moves; leaves = how many in all.
        /// Two leaf colours. Green and pink are not mixed, that gives grey: a leaf has one or the other.
        internal static Color Tint(Color a, Color b, float t) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.b - b.b) > 0.55f ? t > 0.32f ? b : a : P.Mix(a, b, t);

        internal static void Crown(Kit k, Vector3 at, Vector3 r, Color a, Color b, int seed, int leaves = 30, int lumps = 4, float wind = 0, int detail = 2)
        {
            Func<Vector3, float> old = k.Bend; if (wind > 0) k.Bend = p => wind * Mathf.Clamp01(0.35f + (p - at).magnitude / r.x * 0.65f);
            for (int i = 0; i < lumps; i++)
            {
                Vector3 o = i == 0 ? V(0, 0.18f, 0) : Polar(i * 360f / (lumps - 1) + seed * 40, 0.46f, -0.10f + 0.16f * Hash(i, seed)), mid = at + Vector3.Scale(o, r), size = r * (i == 0 ? 0.74f : 0.58f); Color own = Tint(a, b, Hash(i, seed, 4) * 0.6f);
                k.Use(P.Mul(own, 0.62f)); k.As(Matter.Leaf); k.Lump(mid, size * 0.93f, 1, 0.12f, seed + i * 7, false, 2.3f);
                int n = Mathf.Max(12, leaves * 2 / lumps + (i == 0 ? 8 : 3)); float len = (size.x + size.y) * 0.5f * Mathf.Sqrt(15f / n) * 1.12f;
                for (int l = 0; l < n; l++)
                {
                    float y = 1.0f - 1.62f * (l + 0.3f) / n, q = Mathf.Sqrt(Mathf.Max(0, 1 - y * y)), g = l * 2.39996f + seed + i; Vector3 d = V(Mathf.Cos(g) * q, y, Mathf.Sin(g) * q), nor = V(d.x / size.x, d.y / size.y, d.z / size.z).normalized;
                    Vector3 down = V(d.x * 0.7f, -1, d.z * 0.7f) + V(Hash(l, seed) - 0.5f, 0, Hash(l, seed, 6) - 0.5f) * 0.9f; down = (down - nor * Vector3.Dot(down, nor)).normalized; Vector3 tip = (down + nor * 0.34f).normalized;
                    if (o.sqrMagnitude > 0.1f && Vector3.Dot(d, o.normalized) < -0.75f) continue;      // inside the crown
                    k.Use(P.Mul(Tint(own, l % 3 == 0 ? b : a, 0.55f * Hash(l, seed, 2)), 0.90f + 0.20f * y)); k.As(Matter.Leaf); Scale(k, mid + Vector3.Scale(d, size) * 0.95f - down * len * 0.42f, Quaternion.LookRotation(-(nor - tip * Vector3.Dot(nor, tip)).normalized, tip), len * (0.9f + 0.3f * Hash(l, seed, 3)), len * 0.62f);
                }
            }
            k.Bend = old;
        }

        /// One leaf of a crown, outside at -Z, seen from outside only.
        static void Scale(Kit k, Vector3 at, Quaternion turn, float length, float width)
        {
            Color c = k.Paint, light = P.Mul(c, 1.16f), dark = P.Mul(c, 0.72f); using (k.At(at, turn))
            {
                Vector3 n = V(0, 0.15f, -1), nl = V(-0.45f, 0.1f, -1), nr = V(0.45f, 0.1f, -1); int b = k.Vert(V(0, 0, 0), n, dark), m = k.Vert(V(0, length * 0.55f, -length * 0.07f), n, c), l = k.Vert(V(-width * 0.5f, length * 0.42f, length * 0.05f), nl, c), r = k.Vert(V(width * 0.5f, length * 0.42f, length * 0.05f), nr, c), t = k.Vert(V(0, length, length * 0.06f), n, light);
                k.Tri(b, l, m); k.Tri(b, m, r); k.Tri(l, t, m); k.Tri(m, t, r);
            }
        }

        /// Bark that is twisted round a trunk. axis = middle line, turns = how strongly it winds.
        internal static float Bark(Vector3 p, float deep, float ribs, float turns) { float a = Mathf.Atan2(p.x, p.z); return deep * (Mathf.Sin(a * ribs + p.y * turns + 1.3f * Mathf.Sin(p.y * 0.9f)) + 0.5f * Mathf.Sin(a * (ribs * 2 + 1) - p.y * turns * 1.7f)); }

        /// A glowing lamp that hangs on a thread.
        internal static void Lamp(Kit k, Vector3 top, float thread, float r, Color light) { k.Use(P.WoodDark); k.Tube(0.012f + r * 0.05f, 4, top, top - V(0, thread, 0)); k.Use(light, 0, 1); k.Ball(top - V(0, thread + r, 0), V(r * 0.8f, r, r * 0.8f), 8, 6); k.Use(P.Mul(light, 0.35f)); k.Turn1(top - V(0, thread + r * 0.35f, 0), 8, r * 0.75f, -r * 0.1f, r * 0.45f, r * 0.25f, 0, r * 0.4f); }
        static void Turn1(this Kit k, Vector3 at, int sides, params float[] profile) { using (k.At(at)) k.Turn(sides, profile); }

        /// Two leaves of a gate as children with the hinge at their origin. IArtMotion.SetGate turns them.
        internal static void Leaves(Model gate, float half, float z, Action<Kit, float> draw)
        {
            for (int s = -1; s <= 1; s += 2) { var k = New(0.9f); draw(k, -s); k.Darken(0.8f, false, 30, 0.5f); gate.Add(new Model(s < 0 ? "leaf.l" : "leaf.r", k), V(s * half, 0, z)); }
        }

        /// The heart of the hero in front of a hall.
        internal static void Heart(Model hall, Vector3 at)
        {
            var h = New(0); h.Use(P.Hex(0xFF2E22), 0, 1); h.Lump(default, V(0.30f, 0.34f, 0.28f), 1, 0.16f, 5); h.Layer = 1; h.Use(new Color(0.9f, 0.10f, 0.05f), 0, 0.55f); h.Ball(default, 0.62f, 10, 6); hall.Add(new Model("heart", h), at);
        }

        // ---- the third look of the Hearthfolk ----

        /// Golden sun on a disc, looks to -Z.
        internal static void Sun(Kit k, Vector3 at, float r, float yaw = 0)
        {
            float d = Mathf.Min(1, r / 0.20f); using (k.At(at, V(0, yaw, 0))) { k.Use(P.Gold, 0.75f); using (k.At(default, V(-90, 0, 0))) k.Turn(16, r * 0.40f, -0.02f * d, r * 0.46f, 0.02f * d, r * 0.42f, 0.07f * d, r * 0.2f, 0.10f * d, 0, 0.11f * d); for (int i = 0; i < 8; i++) using (k.At(default, Quaternion.Euler(0, 0, i * 45))) k.Plate(Kit.Pts(-r * 0.12f, r * 0.50f, 0, r * (i % 2 == 0 ? 1.0f : 0.82f), r * 0.12f, r * 0.50f), 0.07f * d, 0.02f * d); }
        }

        static void SmallTower(Kit k, Vector3 at, float r, float h, int seed)
        {
            RoundWall(k, at, r * 1.10f, r, h, Mathf.Max(4, (int)(h / 0.62f)), 9, seed, Pale, Stone); k.Use(Pale); k.As(Matter.Stone); k.Turn1(at + V(0, h - 0.05f, 0), 16, r * 0.9f, -0.12f, r * 1.24f, 0.05f, r * 1.28f, 0.26f, r * 0.8f, 0.28f);
            for (int i = 0; i < 4; i++) { float a = i * 90 + 45; k.Use(WindowLight, 0, 0.75f); using (k.At(at + Polar(a, r * 1.0f, h * 0.72f), V(0, a, 0))) { k.Box(default, V(0.24f, 0.62f, 0.12f), 0.02f); k.Use(StoneDark); k.Box(V(0, 0.38f, 0.02f), V(0.42f, 0.14f, 0.16f), 0.03f); } }
            Spire(k, at + V(0, h + 0.24f, 0), r * 1.38f, r * 2.5f, 5, 11, Slate, SlateDark);
        }

        static void Extras(string id, Kit k)
        {
            string kind = id.Split('.')[1];
            switch (kind)
            {
                case "hall": SmallTower(k, V(-5.0f, 0, -3.0f), 0.95f, 6.6f, 3); SmallTower(k, V(5.0f, 0, 4.4f), 0.95f, 7.4f, 5); Sun(k, V(0, 7.35f, -4.32f), 0.95f); for (int s = -1; s <= 1; s += 2) { k.Use(P.Gold, 0.7f); k.Turn1(V(s * 1.9f, 1.0f, -5.25f), 9, 0.10f, 0, 0.32f, 0.08f, 0.36f, 0.34f, 0.28f, 0.36f, 0.10f, 0.2f); k.Use(P.Hex(0xFFA23A), 0, 1); k.Lump(V(s * 1.9f, 1.42f, -5.25f), V(0.20f, 0.32f, 0.20f), 1, 0.3f, 4 + s); k.Use(Pale); k.Box(V(s * 1.9f, 0.5f, -5.25f), V(0.5f, 1.0f, 0.5f), 0.07f); } break;
                case "house": Sun(k, V(0, 5.1f, -2.62f), 0.42f); Lamp(k, V(-1.05f, 2.55f, -2.45f), 0.18f, 0.15f, WindowLight); Lamp(k, V(1.05f, 2.55f, -2.45f), 0.18f, 0.15f, WindowLight); for (int i = 0; i < 5; i++) { k.Use(i % 2 == 0 ? P.Red : P.Gold); k.As(Matter.Leaf); k.Lump(V(-1.0f + i * 0.5f, 0.62f, -2.55f), Vector3.one * 0.15f, 1, 0.3f, i); } break;
                case "storehouse": Sun(k, V(0, 4.25f, -2.75f), 0.40f); k.Use(P.Gold, 0.7f); for (int i = 0; i < 3; i++) k.Lump(V(1.9f - 0.24f * i, 0.62f + (i == 1 ? 0.18f : 0), -2.35f), Vector3.one * 0.17f, 1, 0.2f, i + 3, true); break;
                case "farm": for (int s = -1; s <= 1; s += 2) { k.Use(Pale); k.Box(V(s * 3.7f, 0.65f, -3.7f), V(0.5f, 1.3f, 0.5f), 0.07f); k.Use(P.Gold, 0.7f); k.Ball(V(s * 3.7f, 1.48f, -3.7f), 0.24f, 10, 7); } Flag(k, V(3.6f, 0, 3.6f), 3.6f, 1.2f, 0.7f, P.Red); break;
                case "barracks": SmallTower(k, V(4.1f, 0, 3.7f), 0.85f, 5.4f, 7); using (k.At(V(0, 4.46f, 1.15f), V(38.4f, 0, 0))) Sun(k, default, 0.62f); break;
                case "range": SmallTower(k, V(-4.0f, 0, 3.8f), 0.80f, 4.8f, 9); break;
                case "stable": SmallTower(k, V(4.0f, 0, 3.9f), 0.80f, 4.8f, 11); break;
                case "tower": Sun(k, V(0, 5.4f, -1.72f), 0.55f); Flag(k, V(0, 9.4f, 0), 2.2f, 1.5f, 0.8f, P.Red); break;
                case "totem": for (int i = 0; i < 6; i++) { k.Use(P.Hex(0xE07BFF), 0, 1); k.Lump(Polar(i * 60, 2.35f, 0.5f), V(0.12f, 0.34f, 0.12f), 1, 0.1f, i, true); } break;
                case "hut": Tusk(k, V(-2.5f, 0, 1.6f), 40, 2.6f, 0.17f); Tusk(k, V(2.5f, 0, 1.6f), -40, 2.6f, 0.17f); Lamp(k, V(0, 3.0f, -2.2f), 0.25f, 0.16f, P.Hex(0xE07BFF)); break;
            }
        }
    }
}
