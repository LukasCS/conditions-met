// Trees with leaves that lie over each other, chiselled rocks, ore, crystals, glass of the Fading, small plants. The first versions: First/FirstNature.cs.
// CM.World joins trees, bushes, ferns, mushrooms and grass to large meshes without detail levels, so these stay small (Recipes.Limit).
using System;
using UnityEngine;
using static CM.Art.Num;

namespace CM.Art
{
    internal static partial class Nature
    {
        static readonly Color BarkBrown = P.Hex(0x7A5236), Moss = P.Hex(0x7FA050); internal static Color MossGreen => Moss;

        /// One soft crown: a dark core and leaves like scales, dark and cool below, warm and light above. all = middle and half height of the whole tree top.
        static void Tuft(Kit k, Vector3 at, Vector3 r, int seed, Color low, Color high, int leaves, Vector2 all, float size = 1, float droop = 0.34f, bool thin = false)
        {
            Func<Vector3, float> old = k.Bend; k.Bend = p => Mathf.Max(0, p.y - 1.2f) * 0.045f;
            Color Of(float y, float v) { float t = Mathf.Clamp01((y - all.x) / all.y * 0.5f + 0.5f + 0.24f * (v - 0.5f)); return P.Mix(low, high, t * t * (3 - 2 * t)); }
            if (!thin) { k.Use(P.Mul(Of(at.y - r.y * 0.4f, 0.4f), 0.66f)); k.As(Matter.Leaf); k.Lump(at, r * 0.90f, 0, 0.12f, seed, false, 2); }
            float len = (r.x + r.y + r.z) / 3 * Mathf.Sqrt(15f / leaves) * 1.16f * size;
            for (int i = 0; i < leaves; i++)
            {
                float y = 1 - 1.60f * (i + 0.35f) / leaves, q = Mathf.Sqrt(Mathf.Max(0, 1 - y * y)), g = i * 2.39996f + seed * 1.7f; Vector3 d = V(Mathf.Cos(g) * q, y, Mathf.Sin(g) * q), nor = V(d.x / r.x, d.y / r.y, d.z / r.z).normalized;
                Vector3 down = V(d.x * 0.7f, -1, d.z * 0.7f) + V(Hash(i, seed) - 0.5f, 0, Hash(i, seed, 6) - 0.5f) * 0.9f; down = (down - nor * Vector3.Dot(down, nor)).normalized; Vector3 tip = (down + nor * droop).normalized, p = at + Vector3.Scale(d, r);
                k.Use(Of(p.y, Hash(i, seed, 2))); k.As(Matter.Leaf); Blade(k, p * 1f - down * len * 0.42f, Quaternion.LookRotation(-(nor - tip * Vector3.Dot(nor, tip)).normalized, tip), len * (0.88f + 0.3f * Hash(i, seed, 3)), len * 0.64f, thin);
            }
            k.Bend = old;
        }

        /// One leaf or one bunch of leaves: 4 triangles, outside at -Z.
        static void Blade(Kit k, Vector3 at, Quaternion turn, float length, float width, bool both = false)
        {
            Color c = k.Paint, light = P.Mul(c, 1.18f), dark = P.Mul(c, 0.70f); using (k.At(at, turn)) for (int side = 0; side < (both ? 2 : 1); side++)
            {
                float f = side == 0 ? 1 : -1; Vector3 n = V(0, 0.15f * f, -f), nl = V(-0.45f * f, 0.1f * f, -f), nr = V(0.45f * f, 0.1f * f, -f);
                int b = k.Vert(default, n, dark), m = k.Vert(V(0, length * 0.55f, -length * 0.08f), n, c), l = k.Vert(V(-width * 0.5f, length * 0.42f, length * 0.06f), nl, c), r = k.Vert(V(width * 0.5f, length * 0.42f, length * 0.06f), nr, c), t = k.Vert(V(0, length, length * 0.07f), n, light);
                if (side == 0) { k.Tri(b, l, m); k.Tri(b, m, r); k.Tri(l, t, m); k.Tri(m, t, r); } else { k.Tri(b, m, l); k.Tri(b, r, m); k.Tri(l, m, t); k.Tri(m, r, t); }
            }
        }

        static void Stem(Kit k, Color c, float r0, float r1, int roots, int seed, params Vector3[] way)
        {
            k.Use(c); k.As(Matter.Bark); k.Tube(way, t => Lerp(r0, r1, t) * (1 + 0.75f * Mathf.Pow(1 - t, 9)), 7, t => P.Mul(c, 0.72f + 0.40f * t), 1, default, false);
            for (int i = 0; i < roots; i++) { Vector3 o = Polar(i * 360f / roots + seed * 40, 1); k.Tube(new[] { way[0] + o * r0 * 0.5f + V(0, r0 * 1.7f, 0), way[0] + o * r0 * 1.7f + V(0, r0 * 0.55f, 0), way[0] + o * r0 * 3.0f - V(0, 0.08f, 0) }, t => r0 * 0.55f * (1.1f - t * 0.75f), 5, t => P.Mul(c, 0.85f - 0.2f * t), 1, default, false); }
        }
        static void Branch(Kit k, Color c, float r0, float r1, params Vector3[] way) { k.Use(c); k.As(Matter.Bark); k.Tube(way, t => Lerp(r0, r1, t), 5, null, 1, default, false); }

        public static Model TreeA(string id)
        {
            // Broad old tree: five crowns on strong boughs.
            var k = new Kit { Grain = 1.4f }; Stem(k, BarkBrown, 0.27f, 0.20f, 4, 1, V(0, -0.15f, 0), V(0.05f, 0.7f, 0), V(-0.08f, 1.5f, 0.05f), V(0.08f, 2.5f, 0)); for (int i = 0; i < 3; i++) { Vector3 o = Polar(i * 120 + 40, 1); Branch(k, BarkBrown, 0.13f, 0.06f, V(-0.05f, 1.45f + 0.1f * i, 0.03f), V(0, 2.0f, 0) + o * 0.55f, V(0, 2.4f, 0) + o * 1.0f); }
            Color lo = P.Hex(0x2B6240), hi = P.Hex(0xA0C850); Vector2 all = new Vector2(2.95f, 1.35f);
            Tuft(k, V(0.10f, 3.45f, 0), V(1.15f, 0.90f, 1.10f), 1, lo, hi, 26, all); Tuft(k, V(-1.10f, 2.60f, -0.45f), V(0.92f, 0.70f, 0.88f), 2, lo, hi, 18, all); Tuft(k, V(1.05f, 2.65f, 0.55f), V(0.95f, 0.72f, 0.90f), 4, lo, hi, 18, all); Tuft(k, V(-0.15f, 2.55f, 1.05f), V(0.85f, 0.66f, 0.80f), 6, lo, hi, 16, all); Tuft(k, V(0.35f, 2.60f, -1.05f), V(0.85f, 0.66f, 0.80f), 7, lo, hi, 16, all);
            return Done(id, k, 0.7f);
        }

        public static Model TreeB(string id)
        {
            // Slim birch-like tree with a pale trunk and yellow-green leaves.
            Color pale = P.Hex(0xDDD0B8); var k = new Kit { Grain = 1.4f }; Stem(k, pale, 0.16f, 0.09f, 3, 2, V(0, -0.15f, 0), V(0.03f, 1.0f, 0), V(0.16f, 2.2f, 0.06f), V(0.12f, 3.6f, 0.14f)); k.Use(P.Hex(0x4A3A34)); k.As(Matter.Bark); for (int i = 0; i < 5; i++) using (k.At(V(0.02f + 0.02f * i, 0.55f + i * 0.42f, 0), V(0, i * 110, 0))) k.Box(V(0, 0, -0.145f), V(0.13f, 0.05f, 0.03f));
            Color lo = P.Hex(0x3F7A3C), hi = P.Hex(0xBFD058); Vector2 all = new Vector2(3.4f, 1.7f);
            Tuft(k, V(0.15f, 4.35f, 0.20f), V(0.74f, 0.88f, 0.74f), 6, lo, hi, 20, all); Tuft(k, V(0.30f, 3.35f, 0.15f), V(0.98f, 0.82f, 0.95f), 5, lo, hi, 22, all); Tuft(k, V(-0.62f, 2.70f, -0.35f), V(0.68f, 0.58f, 0.66f), 7, lo, hi, 14, all); Tuft(k, V(0.80f, 2.45f, 0.45f), V(0.60f, 0.50f, 0.58f), 8, lo, hi, 13, all); Tuft(k, V(-0.05f, 2.55f, 0.72f), V(0.52f, 0.44f, 0.50f), 9, lo, hi, 11, all);
            Branch(k, pale, 0.07f, 0.03f, V(0.08f, 1.7f, 0.03f), V(-0.3f, 2.2f, -0.18f), V(-0.55f, 2.6f, -0.3f)); return Done(id, k, 0.7f);
        }

        static void Needles(Kit k, float h, float r, int rings, Color low, Color high, float snow, int seed, float foot)
        {
            k.Bend = p => Mathf.Max(0, p.y - 1.2f) * 0.03f;
            for (int i = 0; i < rings; i++)
            {
                float t = (float)i / rings, q = r * (1 - t * 0.86f), y = foot + (h - foot) * Mathf.Pow(t, 0.92f), deep = (h - foot) / rings * 1.55f; int n = Mathf.Max(5, Mathf.RoundToInt(11 - 6 * t)); Color c = P.Mix(low, high, t);
                k.Use(P.Mul(c, 0.55f)); k.As(Matter.Leaf); using (k.At(V(0, y, 0))) k.Turn(6, q * 0.66f, -0.02f, 0.03f, deep * 0.95f);
                for (int j = 0; j < n; j++)
                {
                    float yaw = (j + 0.5f * (i % 2)) * 360f / n + 14 * Hash(j, i, seed), len = Mathf.Sqrt(q * q + deep * deep * 0.55f) * (0.98f + 0.18f * Hash(j, i, 3)); Vector3 top = Polar(yaw, q * 0.10f, y + deep * 0.72f), tip = Polar(yaw, q * 1.08f, y - deep * 0.10f - 0.05f * r); Vector3 way = (tip - top).normalized, o = Polar(yaw, 1), nor = (Vector3.up * 0.8f + o * 0.6f); nor = (nor - way * Vector3.Dot(nor, way)).normalized;
                    bool white = snow > 0 && Hash(j, i, 8) < snow; k.Use(white ? P.Hex(0xE8EEF6) : P.Mul(c, 0.86f + 0.32f * Hash(j, i, seed + 1))); k.As(white ? Matter.None : Matter.Leaf); Blade(k, top, Quaternion.LookRotation(-nor, way), len, 2 * Mathf.PI * q / n * 1.25f + 0.05f);
                }
            }
            k.Bend = null;
        }

        public static Model Pine(string id) { var k = new Kit { Grain = 1.4f }; Stem(k, P.Hex(0x5E3E2C), 0.20f, 0.05f, 4, 3, V(0, -0.15f, 0), V(0, 1.2f, 0), V(0.04f, 3.2f, 0), V(0, 5.6f, 0)); Needles(k, 5.95f, 1.62f, 7, P.Hex(0x1F5148), P.Hex(0x5C9E68), 0, 4, 0.75f); return Done(id, k, 0.55f); }
        public static Model SnowTree(string id) { var k = new Kit { Grain = 1.4f }; Stem(k, P.Hex(0x5A443A), 0.21f, 0.05f, 4, 5, V(0, -0.15f, 0), V(0.04f, 1.2f, 0), V(-0.03f, 3.0f, 0), V(0, 5.0f, 0)); Needles(k, 5.4f, 1.72f, 6, P.Hex(0x2B5A58), P.Hex(0x5E8E84), 0.5f, 9, 0.62f); k.Use(P.Hex(0xE8EEF6)); k.Lump(V(0, 0.02f, 0), V(0.85f, 0.16f, 0.80f), 1, 0.2f, 4); return Done(id, k, 0.55f); }

        /// Tree of the deep forest: three men can not reach round it.
        public static Model GiantTree(string id)
        {
            var k = new Kit { Grain = 1.0f }; Color bark = P.Hex(0x6A4C38); Stem(k, bark, 0.62f, 0.36f, 6, 4, V(0, -0.2f, 0), V(0.14f, 1.6f, 0.05f), V(-0.12f, 3.6f, 0), V(0.05f, 6.0f, 0)); for (int i = 0; i < 4; i++) { Vector3 o = Polar(i * 90 + 30, 1); Branch(k, bark, 0.24f, 0.10f, V(0, 4.3f + 0.3f * i, 0), V(0, 5.1f + 0.3f * i, 0) + o * 1.1f, V(0, 5.6f + 0.3f * i, 0) + o * 1.9f); }
            Color lo = P.Hex(0x1F5238), hi = P.Hex(0x84B84A); Vector2 all = new Vector2(6.4f, 1.9f); Tuft(k, V(0, 7.4f, 0), V(1.95f, 1.20f, 1.90f), 1, lo, hi, 34, all); for (int i = 0; i < 4; i++) { Vector3 o = Polar(i * 90 + 30, 1.85f); Tuft(k, V(o.x, 5.9f + 0.3f * i, o.z), V(1.40f, 0.92f, 1.35f), i + 3, lo, hi, 22, all); }
            for (int i = 0; i < 4; i++) { k.Use(P.Mix(Moss, P.Hex(0x5C8038), Hash(i))); k.As(Matter.Leaf); k.Lump(Polar(i * 97, 0.70f, 0.55f + 0.75f * i), V(0.30f, 0.14f, 0.26f), 0, 0.2f, i); } k.Use(P.Hex(0xC8643A)); k.As(Matter.Skin); for (int i = 0; i < 3; i++) using (k.At(Polar(200 + 9 * i, 0.66f, 0.9f + 0.28f * i), V(12, 200 + 9 * i, 0))) k.Turn(6, 0.05f, -0.04f, 0.22f, 0, 0, 0.10f); return Done(id, k, 0.7f);
        }

        public static Model DeadTree(string id)
        {
            var k = new Kit { Grain = 1.4f }; Color c = P.Hex(0x9A9088); Stem(k, c, 0.26f, 0.05f, 4, 2, V(0, -0.15f, 0), V(0.12f, 1.1f, 0.05f), V(-0.14f, 2.3f, 0), V(0.22f, 3.6f, 0.12f), V(0.10f, 4.4f, 0.30f)); for (int i = 0; i < 6; i++) { float yaw = i * 137 + 20, y = 1.5f + 0.42f * i, l = 1.35f - 0.14f * i; Vector3 o = Polar(yaw, 1), s = V(-0.05f + 0.02f * i, y, 0.03f * i), e = s + o * l + V(0, 0.75f, 0); Branch(k, P.Mul(c, 0.95f), 0.10f - 0.01f * i, 0.025f, s, s + o * l * 0.5f + V(0, 0.16f, 0), e); Branch(k, P.Mul(c, 0.9f), 0.045f, 0.012f, s + o * l * 0.5f + V(0, 0.18f, 0), s + Polar(yaw + 40, l * 0.85f, 0.35f), s + Polar(yaw + 50, l * 1.0f, 0.85f)); }
            k.Use(P.Hex(0x3A302C)); k.As(Matter.Bark); k.Ball(V(0.02f, 1.25f, -0.24f), V(0.10f, 0.16f, 0.05f), 7, 5); return Done(id, k, 0.8f);
        }

        /// A tree that the Fading took: the leaves are glass.
        public static Model GlassTree(string id)
        {
            var k = new Kit { Grain = 1.4f }; Color c = P.Hex(0x8FA0B4); Stem(k, c, 0.22f, 0.10f, 4, 2, V(0, -0.15f, 0), V(0.05f, 1.0f, 0), V(-0.05f, 2.0f, 0.05f), V(0.05f, 3.2f, 0)); for (int i = 0; i < 4; i++) { Vector3 o = Polar(i * 90 + 20, 1); Branch(k, c, 0.09f, 0.03f, V(0, 1.6f + 0.2f * i, 0), V(0, 2.1f + 0.2f * i, 0) + o * 0.6f, V(0, 2.5f + 0.2f * i, 0) + o * 1.05f); }
            k.Bend = null; for (int i = 0; i < 46; i++) { float y = 1 - 1.45f * (i + 0.5f) / 46, q = Mathf.Sqrt(Mathf.Max(0, 1 - y * y)), g = i * 2.39996f; Vector3 d = V(Mathf.Cos(g) * q, y, Mathf.Sin(g) * q); k.Use(P.Mix(P.Hex(0x9CC8DC), P.Hex(0xE6F6FF), Hash(i, 4)), 0.95f, 0.12f); k.As(Matter.Crystal); using (k.At(V(0, 2.95f, 0) + Vector3.Scale(d, V(1.45f, 1.25f, 1.45f)) * (0.78f + 0.25f * Hash(i, 6)), Quaternion.FromToRotation(Vector3.up, (d + V(0, 0.25f, 0)).normalized) * Quaternion.Euler(0, i * 50, 0))) k.Turn(4, 0, -0.12f, 0.13f + 0.06f * Hash(i, 2), 0.14f, 0, 0.50f + 0.25f * Hash(i, 3)); } return Done(id, k, 0.6f);
        }

        public static Model Bush(string id)
        {
            var k = new Kit { Grain = 2 }; Color lo = P.Hex(0x2E6238), hi = P.Hex(0x8CBC4C); Vector2 all = new Vector2(0.60f, 0.62f); Tuft(k, V(-0.10f, 0.60f, -0.05f), V(0.85f, 0.66f, 0.80f), 11, lo, hi, 24, all, 0.9f); Tuft(k, V(0.62f, 0.40f, 0.35f), V(0.52f, 0.46f, 0.52f), 12, lo, hi, 13, all, 0.95f); Tuft(k, V(-0.45f, 0.36f, 0.55f), V(0.50f, 0.42f, 0.48f), 15, lo, hi, 12, all, 0.95f);
            for (int i = 0; i < 11; i++) { float up = 0.15f + 0.75f * Hash(i, 3); Vector3 o = Polar(i * 137, Mathf.Sqrt(1 - up * up), up); k.Use(i % 3 == 0 ? P.Hex(0xF04A62) : P.Hex(0xC72645), 0.7f); k.As(Matter.Skin); k.Lump(V(-0.10f + o.x * 0.98f, 0.60f + o.y * 0.76f, -0.05f + o.z * 0.94f), Vector3.one * 0.135f, 0, 0, 1); } return Done(id, k, 0.7f);
        }
        public static Model DryBush(string id) { var k = new Kit { Grain = 2 }; k.Bend = p => Mathf.Max(0, p.y) * 0.06f; for (int i = 0; i < 9; i++) { float yaw = i * 137; Vector3 o = Polar(yaw, 1); Color c = P.Mix(P.Hex(0xA88A5A), P.Hex(0x7C6448), Hash(i, 3)); Branch(k, c, 0.045f, 0.012f, o * 0.06f, o * 0.38f + V(0, 0.40f + 0.12f * Hash(i, 2), 0), o * 0.72f + V(0, 0.72f + 0.3f * Hash(i, 5), 0)); for (int j = 0; j < 3; j++) { k.Use(P.Mix(P.Hex(0xC8A860), P.Hex(0xA47C44), Hash(i, j))); k.As(Matter.Leaf); Blade(k, o * (0.40f + 0.14f * j) + V(0, 0.42f + 0.16f * j, 0), Quaternion.Euler(0, yaw + 70 * (j - 1), 0) * Quaternion.Euler(40, 0, 0), 0.24f, 0.13f, true); } } return Done(id, k, 0.6f); }

        // ---- stone ----

        /// A rock with cut faces, as if with a chisel. The size r is a half axis.
        internal static void Boulder(Kit k, Vector3 at, Vector3 r, int seed, float fine = 0.27f, bool moss = false, int cuts = 11)
        {
            var n = new Vector3[cuts]; var d = new float[cuts]; for (int i = 0; i < cuts; i++) { float y = 1 - 1.75f * (i + 0.5f) / cuts, q = Mathf.Sqrt(Mathf.Max(0, 1 - y * y)), g = i * 2.39996f + seed * 1.9f + 0.8f * Hash(i, seed); n[i] = V(Mathf.Cos(g) * q, y, Mathf.Sin(g) * q).normalized; d[i] = 0.56f + 0.27f * Hash(i, seed, 2); }
            Color c = k.Paint; float s = Mathf.Min(r.x, Mathf.Min(r.y, r.z)); k.As(Matter.Stone); var gx = Kit.Lines(at.x - r.x * 1.05f, at.x + r.x * 1.05f, r.x * fine); var gy = Kit.Lines(at.y - r.y * 1.05f, at.y + r.y * 1.05f, r.y * fine); var gz = Kit.Lines(at.z - r.z * 1.05f, at.z + r.z * 1.05f, r.z * fine);
            k.Clay(p => { Vector3 q = V((p.x - at.x) / r.x, (p.y - at.y) / r.y, (p.z - at.z) / r.z); float a = q.magnitude - 0.98f; for (int i = 0; i < cuts; i++) a = -Sdf.Join(-a, -(Vector3.Dot(q, n[i]) - d[i]), 0.022f); return a * s; }, gx, gy, gz, (p, no) => { Color w = P.Mul(c, Lerp(0.74f, 1.10f, Mathf.Clamp01((p.y - at.y) / r.y * 0.5f + 0.5f)) * (0.94f + 0.12f * Hash(Mathf.RoundToInt(no.x * 3) + 7, Mathf.RoundToInt(no.y * 3) + 7, Mathf.RoundToInt(no.z * 3) + 7))); return moss ? P.Mix(w, Moss, Mathf.Clamp01(no.y * 2.6f - 1.5f)) : w; });
        }

        public static Model Rock(string id) { var k = new Kit { Grain = 1.4f }; k.Use(P.Rock); Boulder(k, V(0, 0.45f, 0), V(1.05f, 0.92f, 0.90f), 3, 0.22f, true); k.Use(P.Hex(0x7A746E)); Boulder(k, V(0.88f, 0.20f, 0.40f), V(0.50f, 0.42f, 0.46f), 5, 0.30f, true); k.Use(P.Hex(0x8F877E)); Boulder(k, V(-0.72f, 0.14f, -0.55f), V(0.36f, 0.28f, 0.34f), 7, 0.34f); return Done(id, k); }

        public static Model GoldRock(string id)
        {
            var k = new Kit { Grain = 1.6f }; k.Use(P.Hex(0x7F776F)); Boulder(k, V(0, 0.45f, 0), V(1.15f, 0.92f, 1.0f), 9, 0.22f); k.Use(P.Hex(0x6A625F)); Boulder(k, V(0.90f, 0.24f, -0.45f), V(0.60f, 0.50f, 0.55f), 4, 0.29f); Boulder(k, V(-0.85f, 0.22f, 0.55f), V(0.55f, 0.44f, 0.50f), 6, 0.29f);
            for (int i = 0; i < 13; i++) { float v = Hash(i, 24), up = 0.25f + 0.70f * Hash(i, 25), s = 0.75f + 0.6f * Hash(i, 26); Vector3 o = Polar(i * 137 + 20, Mathf.Sqrt(1 - up * up), up); k.Use(P.Mix(P.Gold, P.Hex(0xFFE28A), v), 0.95f, 0.08f); k.As(Matter.Metal); using (k.At(V(o.x * 0.96f, 0.42f + o.y * 0.76f, o.z * 0.84f), Quaternion.FromToRotation(Vector3.up, o + V(0, 0.35f, 0)) * Quaternion.Euler(0, i * 40, 0))) k.Turn(5, 0.12f * s, -0.16f, 0.21f * s, 0.10f * s, 0.15f * s, 0.30f * s, 0, 0.42f * s); }
            for (int i = 0; i < 6; i++) { k.Use(P.Gold, 0.9f); k.As(Matter.Metal); k.Lump(Polar(i * 61 + 10, 1.25f + 0.2f * Hash(i, 3), 0.06f), Vector3.one * (0.09f + 0.05f * Hash(i, 5)), 0, 0.2f, i, true); } return Done(id, k);
        }

        /// Good stone for building: pale slabs that already lie in layers, some are cut.
        public static Model StoneNode(string id)
        {
            var k = new Kit { Grain = 1.5f }; Color a = P.Hex(0xC2BCAE), b = P.Hex(0x9C9A98); k.Use(b); Boulder(k, V(-0.15f, 0.40f, 0.20f), V(1.10f, 0.95f, 0.85f), 12, 0.23f); k.Use(a); Boulder(k, V(0.55f, 0.55f, 0.30f), V(0.60f, 1.05f, 0.55f), 15, 0.24f); k.Use(P.Mix(a, b, 0.4f)); Boulder(k, V(-0.85f, 0.28f, -0.25f), V(0.50f, 0.55f, 0.45f), 17, 0.28f);
            for (int i = 0; i < 5; i++) { k.Use(P.Mix(a, P.Hex(0xDAD4C6), Hash(i, 3))); k.As(Matter.Stone); using (k.At(V(new[] { -0.35f, 0.25f, 0.80f, -0.05f, 0.45f }[i], i < 3 ? 0.16f : 0.46f, i < 3 ? -0.85f + 0.08f * i : -0.80f), V(0, new[] { 6, -9, 20, 3, -14 }[i], 0))) k.Box(default, V(0.54f, 0.30f, 0.38f), 0.05f); } k.Use(P.WoodDark); k.As(Matter.Wood); k.Cylinder(V(1.02f, 0.05f, -0.55f), V(0.86f, 0.95f, -0.40f), 0.035f, 0.030f, 6); k.Use(P.Steel, 0.6f); k.As(Matter.Metal); k.Tube(new[] { V(0.62f, 0.80f, -0.52f), V(0.85f, 0.96f, -0.40f), V(1.08f, 0.88f, -0.24f) }, t => 0.012f + 0.05f * Mathf.Sin(t * Mathf.PI), 5); return Done(id, k);
        }

        static void Spikes(Kit k, Color a, Color b, int n, float s, int seed, float glow, Matter m, float wide = 1) { for (int i = 0; i < n; i++) { float v = Hash(i, seed), out1 = i == 0 ? 0 : 0.30f + 0.35f * Hash(i, seed, 2), h = s * (i == 0 ? 1.7f : 0.7f + 0.8f * v), r = s * wide * (i == 0 ? 0.27f : 0.13f + 0.10f * v); Vector3 o = Polar(i * 137 + seed * 20, 1); k.Use(P.Mix(a, b, Hash(i, seed, 3)), 0.95f, glow); k.As(m); using (k.At(o * out1 * s, Quaternion.FromToRotation(Vector3.up, (Vector3.up + o * (i == 0 ? 0.05f : 0.55f + 0.3f * v)).normalized) * Quaternion.Euler(0, i * 33, 0))) k.Turn(6, r * 0.75f, -0.1f * s, r, h * 0.55f, r * 0.72f, h * 0.80f, 0, h); } }
        public static Model Crystal(string id) { var k = new Kit { Grain = 1.5f }; k.Use(P.RockDark); Boulder(k, V(0, 0.06f, 0), V(0.80f, 0.28f, 0.70f), 4, 0.30f); Spikes(k, P.Hex(0x4AB4E0), P.Hex(0xA6E8FF), 8, 0.85f, 3, 0.45f, Matter.Crystal); return Done(id, k, 0.6f); }
        public static Model Glass(string id, bool second) { var k = new Kit { Grain = 1.5f }; if (second) { for (int i = 0; i < 6; i++) { Vector3 o = Polar(i * 137, 0.55f + 0.5f * Hash(i, 3)); k.Use(P.Mix(P.Hex(0x9FB6C6), P.Hex(0xE0F0F8), Hash(i, 4)), 0.95f, 0.06f); k.As(Matter.Crystal); using (k.At(o, Quaternion.Euler(16 * Hash(i, 5) - 8, i * 50, 24 * Hash(i, 6) - 12))) { float h = 1.2f + 1.5f * Hash(i, 7); k.Plate(Kit.Pts(-0.42f, -0.1f, 0.38f, -0.1f, 0.30f, h * 0.62f, 0.05f, h, -0.22f, h * 0.74f), 0.09f, 0.035f); } } } else Spikes(k, P.Hex(0x9FB6C6), P.Hex(0xE6F4FA), 9, 1.15f, 7, 0.08f, Matter.Crystal, 0.9f); k.Use(P.Hex(0xA8A8B0)); for (int i = 0; i < 5; i++) { k.As(Matter.Stone); k.Lump(Polar(i * 75, 0.8f, 0.04f), V(0.20f, 0.10f, 0.18f), 0, 0.2f, i, true); } return Done(id, k, 0.6f); }
        public static Model Icicle(string id) { var k = new Kit { Grain = 1.5f }; for (int i = 0; i < 9; i++) { float x = -0.8f + 0.2f * i, h = 0.45f + 0.95f * Hash(i, 4); k.Use(P.Mix(P.Hex(0xA8D4EE), P.Hex(0xEAF8FF), Hash(i, 2)), 0.95f, 0.10f); k.As(Matter.Crystal); using (k.At(V(x, 0, 0.09f * (i % 3 - 1)), V(180, 0, 0))) k.Turn(6, 0.13f, -0.05f, 0.11f, h * 0.25f, 0.05f, h * 0.7f, 0, h); } k.Use(P.Hex(0xF2F7FC)); k.Lump(V(0, 0.05f, 0), V(1.0f, 0.13f, 0.28f), 1, 0.2f, 4); return Done(id, k, 0.5f, false); }

        // ---- small plants ----

        public static Model Fern(string id) { var k = new Kit { Bottom = 0.5f, Top = 1.1f, Grain = 2 }; k.Bend = p => Mathf.Max(0, p.y) * 0.25f; for (int i = 0; i < 9; i++) { float l = 0.75f + 0.3f * Hash(i, 3); Color c = P.Mix(P.Hex(0x3E7A3A), P.Hex(0x8CB84C), Hash(i, 4)); using (k.At(default, V(0, i * 40 + 12 * Hash(i, 5), 0))) { Vector3 At(float t) => V(0, l * (0.95f * t - 0.62f * t * t), l * (0.18f * t + 0.86f * t * t)); for (int j = 1; j < 6; j++) for (int s = -1; s <= 1; s += 2) { float t = j / 6f; k.Use(P.Mul(c, 0.7f + 0.5f * t)); k.As(Matter.Leaf); Vector3 p = At(t), e = p + V(s * 0.26f * l * Mathf.Sin(t * 2.6f + 0.3f), -0.02f, 0.10f * l); int a = k.Vert(p - V(0, 0, 0.06f * l), Vector3.up, k.Paint), b = k.Vert(p + V(0, 0, 0.07f * l), Vector3.up, k.Paint), d = k.Vert(e, V(s * 0.3f, 1, 0), P.Mul(k.Paint, 1.15f)); k.Tri(a, s > 0 ? b : d, s > 0 ? d : b); int a2 = k.Vert(p - V(0, 0, 0.06f * l), Vector3.down, P.Mul(k.Paint, 0.7f)), b2 = k.Vert(p + V(0, 0, 0.07f * l), Vector3.down, P.Mul(k.Paint, 0.7f)), d2 = k.Vert(e, Vector3.down, P.Mul(k.Paint, 0.8f)); k.Tri(a2, s > 0 ? d2 : b2, s > 0 ? b2 : d2); } } } return new Model(id, k); }
        public static Model Mushroom(string id) { var k = new Kit { Grain = 3 }; for (int i = 0; i < 5; i++) { Vector3 p = Polar(i * 137, i == 0 ? 0 : 0.24f + 0.14f * Hash(i, 3)); float h = i == 0 ? 0.46f : 0.16f + 0.20f * Hash(i, 4), r = h * 0.62f; k.Use(P.Cream); k.As(Matter.Skin); k.Tube(new[] { p - V(0, 0.05f, 0), p + V(0.02f, h * 0.5f, 0), p + V(0, h, 0) }, t => h * (0.17f - 0.05f * t), 6, null, 1, default, false); k.Use(P.Hex(0xC2402E), 0.25f); k.As(Matter.Skin); using (k.At(p + V(0, h * 0.86f, 0), V(6 * Hash(i, 5), 0, 8 * Hash(i, 6) - 4))) { k.Turn(9, h * 0.12f, h * 0.04f, r, -0.02f * h, r * 0.94f, h * 0.18f, r * 0.55f, h * 0.40f, 0, h * 0.48f); k.Use(P.Cream); for (int d = 0; d < (i == 0 ? 6 : 3); d++) k.Lump(Polar(d * 137, r * (0.25f + 0.11f * d), h * (0.45f - 0.055f * d)), V(h * 0.07f, h * 0.03f, h * 0.07f), 0, 0, d); } } return Done(id, k, 0.7f); }
        public static Model Seedling(string id) { var k = new Kit { Grain = 2.4f }; k.Use(P.Soil); k.As(Matter.Soil); k.Lump(V(0, 0.02f, 0), V(0.42f, 0.16f, 0.40f), 1, 0.2f, 3); k.Bend = p => Mathf.Max(0, p.y - 0.1f) * 0.12f; Branch(k, P.Hex(0x6C8A3C), 0.045f, 0.025f, V(0, 0.05f, 0), V(0.03f, 0.35f, 0), V(-0.02f, 0.68f, 0.02f)); for (int i = 0; i < 6; i++) { k.Use(P.Mix(P.Hex(0x7CB03E), P.Hex(0xC4DA62), i / 5f)); k.As(Matter.Leaf); Blade(k, V(0, 0.28f + 0.08f * i, 0), Quaternion.Euler(0, i * 137, 0) * Quaternion.Euler(58 - 7 * i, 0, 0), 0.40f - 0.03f * i, 0.22f, true); } k.Bend = null; k.Use(P.Hex(0xC8FF7A), 0, 1); for (int i = 0; i < 3; i++) k.Ball(Polar(i * 120, 0.24f, 0.55f + 0.1f * i), 0.022f, 5, 3); return Done(id, k, 0.6f); }

        public static Model Stump(string id) { var k = new Kit { Grain = 2 }; Color c = BarkBrown; k.Use(c); k.As(Matter.Bark); k.Turn(11, 0.40f, -0.05f, 0.31f, 0.14f, 0.28f, 0.42f, 0.25f, 0.45f); for (int i = 0; i < 5; i++) { Vector3 o = Polar(i * 72 + 15, 1); k.Tube(new[] { o * 0.18f + V(0, 0.26f, 0), o * 0.42f + V(0, 0.10f, 0), o * 0.72f - V(0, 0.06f, 0) }, t => 0.115f * (1.1f - 0.8f * t), 6, null, 1, default, false); } k.Use(P.Hex(0xDDB57C)); k.As(Matter.Wood); k.Turn(11, 0.25f, 0.445f, 0.16f, 0.462f, 0, 0.455f); k.Use(P.Hex(0xB98850)); k.Turn(11, 0.19f, 0.455f, 0.155f, 0.468f); k.Turn(9, 0.10f, 0.460f, 0.07f, 0.470f); k.Use(P.Hex(0xDDB57C)); using (k.At(V(0.12f, 0.44f, 0.08f), V(8, 20, -14))) k.Turn(3, 0.06f, 0, 0, 0.16f); return Done(id, k); }
        public static Model Log(string id) { var k = new Kit { Grain = 2 }; k.Use(BarkBrown); k.As(Matter.Bark); k.Tube(new[] { V(0, 0.22f, -1.4f), V(0.04f, 0.25f, -0.4f), V(0.05f, 0.24f, 0.5f), V(0, 0.20f, 1.4f) }, t => 0.225f - 0.05f * t + 0.012f * Mathf.Sin(t * 21), 9, null, 1, default, false); k.Use(P.Hex(0xDDB57C)); k.As(Matter.Wood); using (k.At(V(0, 0.22f, -1.4f), V(-90, 0, 0))) { k.Turn(9, 0.222f, -0.01f, 0.20f, 0.03f, 0, 0.02f); k.Use(P.Hex(0xB98850)); k.Turn(9, 0.13f, 0.024f, 0.10f, 0.034f); } k.Use(P.Hex(0xDDB57C)); using (k.At(V(0, 0.20f, 1.4f), V(90, 0, 0))) k.Turn(9, 0.172f, -0.01f, 0.15f, 0.03f, 0, 0.02f); Branch(k, BarkBrown, 0.065f, 0.035f, V(0.1f, 0.3f, 0.4f), V(0.38f, 0.55f, 0.55f)); k.Use(Moss); k.As(Matter.Leaf); k.Lump(V(0.02f, 0.42f, -0.55f), V(0.17f, 0.07f, 0.42f), 1, 0.3f, 3); k.Lump(V(-0.10f, 0.36f, 0.70f), V(0.12f, 0.07f, 0.24f), 0, 0.3f, 5); return Done(id, k); }

        /// Uses the parts of an animal in CMUnitPose.hlsl, so SetUnitAnimation makes it walk and kick.
        public static Model Sheep(string id)
        {
            var k = new Kit { Grain = 3, Unit = true }; void Part(int part, Vector3 own) { k.JA = new Vector4(0, 0, 0, 0.5f); k.JB = new Vector4(own.x, own.y, own.z, part); } Color wool = P.Hex(0xF3ECDD), face = P.Hex(0x4A3E44); Part(13, default); k.Use(wool); k.As(Matter.Fur); k.Lump(V(0, 0.62f, -0.05f), V(0.33f, 0.30f, 0.44f), 1, 0.05f, 41);
            for (int i = 0; i < 26; i++) { float y = 1 - 1.70f * (i + 0.5f) / 26, q = Mathf.Sqrt(Mathf.Max(0, 1 - y * y)), g = i * 2.39996f; k.Use(P.Mul(wool, 0.90f + 0.12f * Hash(i, 2))); k.As(Matter.Fur); k.Lump(V(Mathf.Cos(g) * q * 0.31f, 0.62f + y * 0.27f, -0.05f + Mathf.Sin(g) * q * 0.42f), Vector3.one * 0.115f, 0, 0, i); }
            Vector3 neck = V(0, 0.74f, 0.34f); Part(20, neck); k.Use(wool); k.As(Matter.Fur); k.Lump(V(0, 0.93f, 0.42f), V(0.15f, 0.10f, 0.13f), 1, 0.2f, 42); k.Use(face); k.As(Matter.Skin); k.Ball(V(0, 0.80f, 0.50f), V(0.130f, 0.140f, 0.16f), 9, 6); k.Ball(V(0, 0.745f, 0.63f), V(0.088f, 0.080f, 0.10f), 8, 5);
            for (int s = -1; s <= 1; s += 2) { k.Use(face); k.As(Matter.Skin); using (k.At(V(s * 0.12f, 0.87f, 0.44f), V(0, 0, -s * 108))) k.Turn(5, 0.035f, 0, 0.058f, 0.07f, 0, 0.17f); k.Use(P.White); k.Ball(V(s * 0.088f, 0.84f, 0.615f), 0.034f, 7, 5); k.Use(P.Black, 0.8f); k.Ball(V(s * 0.094f, 0.838f, 0.638f), 0.019f, 6, 4); k.Use(face); int side = s < 0 ? 0 : 1; k.As(Matter.Skin); Part(14 + side, V(s * 0.18f, 0.45f, 0.22f)); k.Cylinder(V(s * 0.18f, 0, 0.24f), V(s * 0.18f, 0.48f, 0.22f), 0.050f, 0.062f, 7); Part(18 + side, V(s * 0.18f, 0.45f, -0.30f)); k.Cylinder(V(s * 0.18f, 0, -0.32f), V(s * 0.18f, 0.48f, -0.30f), 0.050f, 0.062f, 7); Part(20, neck); }
            return Done(id, k);
        }
    }
}
