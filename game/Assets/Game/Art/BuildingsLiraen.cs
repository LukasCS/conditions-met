// The buildings of the Liraen: they are grown, not built. a = look 1..3: green and young, larger with blossoms, old with golden leaves and light in the bark.
using System;
using UnityEngine;
using static CM.Art.Num;

namespace CM.Art
{
    internal static partial class Buildings
    {
        static readonly Color LBark = P.Hex(0x8A6642), LBarkDark = P.Hex(0x5C4330), LMoss = P.Hex(0x5C8038), LGlow = P.Hex(0xC8FF7A), LCloth = P.Hex(0xE3D9A8);
        static Color L1(int a) => a == 3 ? P.Hex(0xD08F34) : a == 2 ? P.Hex(0x5F9A40) : P.Hex(0x6FA03E);
        static Color L2(int a) => a == 3 ? P.Hex(0xEBC24E) : a == 2 ? P.Hex(0xF2A4B8) : P.Hex(0xA9C24E);
        static Color L0(int a) => a == 3 ? P.Hex(0x7E8A3A) : P.Hex(0x3E6A34);

        /// A trunk with roots. way = middle line from the ground up; r0, r1 = radius below and above.
        static void Trunk(Kit k, Vector3[] way, float r0, float r1, int roots, float reach, int seed, float step, Color? bark = null, Func<Vector3, float, float> carve = null)
        {
            Color c = bark ?? LBark, dark = P.Mul(c, 0.66f); Vector3 lo = way[0], hi = way[0]; foreach (Vector3 w in way) { lo = Vector3.Min(lo, w); hi = Vector3.Max(hi, w); } Vector3 foot = way[0]; k.Use(c); k.As(Matter.Bark); float grow = Mathf.Max(r0, reach);
            Mold(k, p =>
            {
                float d = 1e3f; for (int i = 0; i + 1 < way.Length; i++) { float t0 = (float)i / (way.Length - 1), t1 = (i + 1f) / (way.Length - 1); d = i == 0 ? Sdf.Rod(p, way[i], way[i + 1], Lerp(r0, r1, t0), Lerp(r0, r1, t1)) : Sdf.Join(d, Sdf.Rod(p, way[i], way[i + 1], Lerp(r0, r1, t0), Lerp(r0, r1, t1)), r1 * 0.5f); }
                if (p.y < foot.y + r0 * 2.2f) for (int i = 0; i < roots; i++) { Vector3 o = Polar(i * 360f / roots + seed * 23, 1); float l = reach * (0.8f + 0.35f * Hash(i, seed)); d = Sdf.Join(d, Sdf.Join(Sdf.Rod(p, foot + o * r0 * 0.5f + V(0, r0 * 0.95f, 0), foot + o * (r0 + (l - r0) * 0.45f) + V(0, r0 * 0.26f, 0), r0 * 0.42f, r0 * 0.27f), Sdf.Rod(p, foot + o * (r0 + (l - r0) * 0.45f) + V(0, r0 * 0.26f, 0), foot + o * l + V(0, -0.02f, 0), r0 * 0.27f, r0 * 0.08f), r0 * 0.1f), r0 * 0.38f); }
                d += Bark(p - foot, r0 * 0.055f, 7, 1.6f / r0); return carve == null ? d : carve(p, d);
            }, V(lo.x - grow * 1.25f, foot.y - 0.12f, lo.z - grow * 1.25f), V(hi.x + grow * 1.25f, hi.y + r1 * 1.3f, hi.z + grow * 1.25f), step, (p, n) => P.Mul(P.Mix(c, dark, 0.5f + 0.5f * Mathf.Sin(Mathf.Atan2(p.x - foot.x, p.z - foot.z) * 7 + (p.y - foot.y) * 1.6f / r0 + 1.3f * Mathf.Sin((p.y - foot.y) * 0.9f))), 0.86f + 0.2f * Mathf.Clamp01((p.y - foot.y) / (r0 * 3))));
        }

        static void Bough(Kit k, float r0, float r1, params Vector3[] way) { k.Use(LBark); k.As(Matter.Bark); k.Tube(way, t => Lerp(r0, r1, t) * (1 + 0.06f * Mathf.Sin(t * 17)), 8); }

        /// Roof of large leaves in rings, like the scales of a cone.
        static void LeafRoof(Kit k, Vector3 at, float r, float h, int rings, int a, int seed, float open = 0)
        {
            using (k.At(at))
            {
                k.Use(P.Mul(L0(a), 0.8f)); k.As(Matter.Leaf); k.Turn(16, r * 0.92f, 0.02f, r * 0.62f, h * 0.42f, r * 0.24f, h * 0.80f, 0, h);
                for (int i = 0; i < rings; i++)
                {
                    float t = (float)i / rings, q = r * (1.06f - t * 0.98f), y = h * Mathf.Pow(t, 0.86f) - 0.03f * h; int n = Mathf.Max(5, Mathf.RoundToInt(15 * (1 - t * 0.68f))); float slope = Mathf.Atan2(h * 0.9f, r) * Mathf.Rad2Deg, len = Mathf.Sqrt(r * r + h * h) / rings * 1.75f;
                    for (int j = 0; j < n; j++)
                    {
                        float yaw = (j + 0.5f * (i % 2)) * 360f / n + 6 * Hash(j, i, seed); k.Use(P.Mix(Tint(L1(a), L2(a), Hash(j, i, seed + 1) * (a == 2 ? 0.38f : 0.8f)), L0(a), 0.35f * (1 - t))); k.As(Matter.Leaf);
                        // The leaf hangs: base up at the next ring, tip out and down.
                        Vector3 top = Polar(yaw, Mathf.Max(0.02f, q - Mathf.Cos(slope * Mathf.Deg2Rad) * len * 0.72f), y + Mathf.Sin(slope * Mathf.Deg2Rad) * len * 0.78f + 0.05f * r); Leaf(k, top, Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(90 + slope * 0.86f + 6 * Hash(j, i, 3), 0, 0), len * (1.0f + 0.12f * Hash(j, i, 5)), 2 * Mathf.PI * q / n * 1.45f + 0.05f, -0.14f);
                    }
                }
                k.Use(a == 3 ? P.Gold : LBark, a == 3 ? 0.6f : 0); k.Tube(new[] { V(0, h * 0.90f, 0), V(0.02f * r, h * 1.08f, 0), V(0.10f * r, h * 1.22f, 0.03f * r), V(0.06f * r, h * 1.30f, 0.09f * r) }, t => r * 0.055f * (1.1f - t), 6);
            }
        }

        /// Round wall of woven rods between living posts, door to -Z.
        static void WovenWall(Kit k, Vector3 at, float r, float h, int a, float doorDeg = 40)
        {
            using (k.At(at))
            {
                k.Use(P.Mix(P.Thatch, LBark, 0.35f)); k.As(Matter.Straw); int n = 26; k.Sheet(n, 6, (u, v) => { float ang = Lerp(180 + doorDeg * 0.5f, 540 - doorDeg * 0.5f, 1 - u); return Polar(ang, r * (1 + 0.035f * Mathf.Sin(ang * 0.35f + v * 19)) * (1 + 0.05f * Mathf.Sin(v * 3.1f)), v * h); });
                int posts = 9; for (int i = 0; i <= posts; i++) { float ang = Lerp(180 + doorDeg * 0.5f, 540 - doorDeg * 0.5f, (float)i / posts); Bough(k, 0.13f, 0.085f, Polar(ang, r * 1.10f, -0.05f), Polar(ang + 3, r * 1.06f, h * 0.5f), Polar(ang, r * 1.0f, h * 1.03f)); }
                for (int i = 0; i < 4; i++) { float ang = 65 + i * 78; if (Mathf.Abs(Mathf.DeltaAngle(ang, 180)) < 45) continue; k.Use(a == 3 ? LGlow : WindowLight, 0, 0.8f); using (k.At(Polar(ang, r * 1.04f, h * 0.58f), V(0, ang, 0))) { k.Ball(default, V(0.24f, 0.32f, 0.06f), 10, 6); k.Use(LBarkDark); k.As(Matter.Bark); var ring = new Vector3[11]; for (int j = 0; j < 11; j++) ring[j] = V(Mathf.Sin(j * 36 * Mathf.Deg2Rad) * 0.27f, Mathf.Cos(j * 36 * Mathf.Deg2Rad) * 0.36f, 0.05f); k.Tube(ring, t => 0.045f, 5); } }
            }
        }

        /// Door in the shape of a leaf, light behind it. Looks to -Z.
        static void LeafDoor(Kit k, Vector3 at, float w, float h, int a)
        {
            using (k.At(at)) { k.Use(a == 3 ? LGlow : WindowLight, 0, 0.75f); k.Plate(Kit.Pts(-w * 0.44f, 0, -w * 0.5f, h * 0.45f, -w * 0.3f, h * 0.78f, 0, h, w * 0.3f, h * 0.78f, w * 0.5f, h * 0.45f, w * 0.44f, 0), 0.10f, 0.02f); for (int s = -1; s <= 1; s += 2) { Bough(k, w * 0.10f, w * 0.055f, V(s * w * 0.56f, -0.05f, -0.03f), V(s * w * 0.60f, h * 0.45f, -0.05f), V(s * w * 0.36f, h * 0.83f, -0.05f), V(-s * w * 0.05f, h * 1.07f, -0.05f)); k.Use(P.Mul(LBark, 1.1f)); k.As(Matter.Wood); k.Plate2(V(s * w * 0.25f, 0.02f, -0.07f), Kit.Pts(-w * 0.17f, 0, -w * 0.20f, h * 0.44f, s < 0 ? -w * 0.06f : -w * 0.20f, h * 0.74f, s < 0 ? w * 0.20f : w * 0.06f, h * 0.74f, w * 0.20f, h * 0.44f, w * 0.17f, 0), 0.06f, 0.02f); } }
        }
        static void Plate2(this Kit k, Vector3 at, Vector2[] outline, float thick, float bevel) { using (k.At(at)) k.Plate(outline, thick, bevel); }

        static void Mushrooms(Kit k, Vector3 at, float s, int n, int seed, Color cap, bool glow = false) { for (int i = 0; i < n; i++) { Vector3 p = at + Polar(i * 137 + seed * 40, s * (0.25f + 0.55f * Hash(i, seed))); float h = s * (0.5f + 0.8f * Hash(i, seed, 2)), r = h * 0.55f; k.Use(P.Cream); k.As(Matter.Skin); k.Tube(new[] { p, p + V(0.05f * s, h * 0.5f, 0), p + V(0, h, 0) }, t => h * 0.13f, 6); k.Use(glow ? P.Mix(cap, LGlow, 0.3f) : cap, 0.1f, glow ? 0.6f : 0); k.As(Matter.Skin); k.Turn1(p + V(0, h * 0.86f, 0), 10, h * 0.12f, h * 0.02f, r, 0, r * 0.96f, h * 0.16f, r * 0.6f, h * 0.38f, 0, h * 0.48f); } }
        static void Ferns(Kit k, Vector3 at, float s, int n, int seed, Color c) { k.Bend = p => Mathf.Max(0, p.y - at.y) * 0.18f; for (int i = 0; i < n; i++) { k.Use(P.Mul(c, 0.85f + 0.35f * Hash(i, seed))); k.As(Matter.Leaf); Leaf(k, at, Quaternion.Euler(0, i * 360f / n + 30 * Hash(i, seed, 2), 0) * Quaternion.Euler(30 + 30 * Hash(i, seed, 3), 0, 0), s * (0.8f + 0.4f * Hash(i, seed, 4)), s * 0.28f, 0.45f); } k.Bend = null; }
        static void Garden(Kit k, float r, int a, int seed) { for (int i = 0; i < 5 + a; i++) { float ang = i * 360f / (5 + a) + 25 + seed * 31; if (Mathf.Abs(Mathf.DeltaAngle(ang, 180)) < 24) continue; Vector3 p = Polar(ang, r); if (i % 2 == 0) Ferns(k, p, 0.65f, 7, i + seed, L0(a)); else Mushrooms(k, p, 0.42f, 3, i + seed, a == 3 ? P.Hex(0x7AC8D8) : P.Hex(0xC8643A), a == 3); } }
        /// Long flag of silk that hangs from a bough.
        static void Silk(Kit k, Vector3 top, float w, float l, float yaw = 0) { k.Bend = p => Mathf.Clamp01((top.y - p.y) / l) * 0.18f; using (k.At(top, V(0, yaw, 0))) { Cloth(k, P.Red, () => k.Sheet(5, 8, (u, v) => V((u - 0.5f) * w * (0.55f + 0.45f * v), -(1 - v) * l - (v < 0.01f ? -0.18f * l * Mathf.Abs(u * 2 - 1) : 0), 0.08f * Mathf.Sin(v * 6 + u * 2)))); k.Use(LGlow, 0, 0.6f); for (int s = -1; s <= 1; s += 2) k.Plate2(V(0, -l * 0.36f, s * 0.05f + 0.05f * Mathf.Sin(0.64f * 6)), Kit.Pts(0, -w * 0.30f, -w * 0.16f, 0, 0, w * 0.30f, w * 0.16f, 0), 0.02f, 0.005f); } k.Bend = null; }

        // ---- the kinds ----

        /// Town hall, 12 m: an old tree with rooms in its trunk.
        public static Model HeartTree(string id, int a)
        {
            var k = New(0.55f); float h = 6.2f + a * 1.1f; Trunk(k, new[] { V(0, 0, 0.6f), V(0.2f, 2.6f, 0.7f), V(-0.2f, 4.6f, 0.4f), V(0, h, 0.6f) }, 2.15f, 1.15f, 9, 5.0f, 3, 0.36f, null, (p, d) => Sdf.Cut(d, Sdf.Egg(p, V(0, 0.9f, -2.3f), V(1.05f, 2.0f, 1.6f)), 0.25f)); LeafDoor(k, V(0, 0.05f, -1.35f), 1.7f, 2.6f, a);
            for (int i = 0; i < 6; i++) { float yaw = i * 60 + 20; Vector3 o = Polar(yaw, 1); float up = h - 0.8f + 0.5f * (i % 2); Bough(k, 0.62f, 0.18f, V(0, up - 0.8f, 0.6f) + o * 0.6f, V(0, up + 0.4f, 0.6f) + o * 1.9f, V(0, up + 1.3f, 0.6f) + o * 3.3f, V(0, up + 2.3f, 0.6f) + o * 4.0f); Crown(k, V(0, up + 2.3f, 0.6f) + o * 3.5f, V(2.0f, 1.45f, 2.0f), L1(a), L2(a), i + 2, 20, 3, 0.10f); } Crown(k, V(0, h + 3.3f, 0.6f), V(2.9f, 2.0f, 2.9f), L1(a), L2(a), 9, 34, 4, 0.12f);
            // Round windows and a terrace that winds round the trunk.
            for (int i = 0; i < 5 + a; i++) { float ang = 118 + i * 41, y = 2.3f + 0.42f * i; Vector3 p = V(0, y, 0.6f) + Polar(ang, Lerp(2.02f, 1.35f, y / h)); k.Use(a == 3 ? LGlow : WindowLight, 0, 0.8f); k.Ball(p, 0.27f, 10, 7); k.Use(LBarkDark); k.As(Matter.Bark); using (k.At(p, V(0, ang, 0))) using (k.At(V(0, 0, 0.08f), V(90, 0, 0))) k.Turn(12, 0.26f, -0.06f, 0.38f, -0.04f, 0.38f, 0.08f, 0.26f, 0.10f, 0.26f, -0.06f); }
            for (int i = 0; i < 15; i++) { float ang = 150 - i * 21, y = 0.45f + i * 0.23f, r = Lerp(2.55f, 1.95f, i / 15f); k.Use(P.Mul(P.WoodLight, 0.9f + 0.2f * Hash(i, 4))); k.As(Matter.Wood); using (k.At(V(0, y, 0.6f) + Polar(ang, r), V(0, ang, 0))) k.Box(default, V(0.92f, 0.11f, 0.95f), 0.03f); if (i % 3 == 1) { Bough(k, 0.05f, 0.04f, V(0, y, 0.6f) + Polar(ang, r + 0.42f), V(0, y + 0.8f, 0.6f) + Polar(ang, r + 0.46f)); Lamp(k, V(0, y + 0.85f, 0.6f) + Polar(ang, r + 0.46f), 0.02f, 0.11f, a == 3 ? LGlow : WindowLight); } }
            for (int s = -1; s <= 1; s += 2) { Silk(k, V(s * 1.75f, 4.3f, -1.75f), 0.85f, 2.6f); for (int i = 0; i < a; i++) Lamp(k, V(s * (2.6f + 0.7f * i), h + 0.6f - 0.3f * i, -1.6f + 0.6f * i), 1.1f + 0.4f * i, 0.20f, a == 3 ? LGlow : WindowLight); } Garden(k, 5.2f, a, 1); k.Use(StoneDark); k.As(Matter.Stone); k.Turn1(V(3.3f, 0, -4.3f), 11, 0, 0, 0.62f, 0, 0.74f, 0.42f, 0.70f, 0.62f, 0.48f, 0.62f, 0.40f, 0.42f, 0, 0.42f); k.Use(LMoss); k.As(Matter.Leaf); k.Lump(V(3.6f, 0.30f, -4.65f), V(0.40f, 0.2f, 0.32f), 1, 0.3f, 3); if (a == 3) for (int i = 0; i < 5; i++) { k.Use(LGlow, 0, 1); k.Lump(V(0, 1.2f + i * 0.8f, 0.6f) + Polar(200 + 15 * Mathf.Sin(i * 2.0f), Lerp(2.12f, 1.65f, i / 5f)), V(0.05f, 0.34f, 0.05f), 1, 0, i); }
            var m = Done(id, k, 1, 0.05f); Heart(m, V(3.3f, 0.88f, -4.3f)); return m;
        }

        /// House, 6 m: a woven hut that hangs in a bent tree.
        public static Model Nest(string id, int a)
        {
            var k = New(0.9f); k.Use(P.Soil); k.Lump(V(0, -0.05f, 0), V(2.5f, 0.28f, 2.4f), 2, 0.15f, 3); WovenWall(k, V(-0.2f, 0.1f, -0.1f), 1.65f, 1.95f, a); LeafDoor(k, V(-0.2f, 0.12f, -1.72f), 0.95f, 1.75f, a); LeafRoof(k, V(-0.2f, 1.85f, -0.1f), 2.35f, 2.1f, 4, a, 3); Trunk(k, new[] { V(1.75f, 0, 1.55f), V(2.15f, 1.6f, 1.6f), V(1.7f, 3.4f, 1.1f), V(0.6f, 4.6f, 0.4f) }, 0.36f, 0.16f, 5, 0.95f, 5, 0.155f); Crown(k, V(0.7f, 4.85f, 0.5f), V(1.25f, 0.85f, 1.2f), L1(a), L2(a), 6, 22, 4, 0.07f); Lamp(k, V(-1.0f, 1.95f, -2.0f), 0.18f, 0.13f, a == 3 ? LGlow : WindowLight); if (a > 1) { WovenWall(k, V(1.45f, 0.1f, -1.1f), 0.75f, 1.35f, a, 60); LeafRoof(k, V(1.45f, 1.35f, -1.1f), 1.15f, 1.2f, 3, a, 5); Silk(k, V(-1.7f, 2.05f, -1.35f), 0.42f, 1.2f, 35); } Garden(k, 2.45f, a, 2); return Done(id, k);
        }

        /// Store, 6 m: a mound held by roots, baskets in front.
        public static Model RootStore(string id, int a)
        {
            var k = New(0.9f); k.Use(LMoss); k.As(Matter.Leaf); Mold(k, p => Sdf.Cut(Sdf.Egg(p, V(0, 0, 0.35f), V(2.45f, 2.25f, 2.2f)), Sdf.Egg(p, V(0, 0.4f, -2.0f), V(1.15f, 1.65f, 1.7f)), 0.2f) + 0.06f * Noise(p * 1.7f), V(-2.7f, -0.05f, -2.1f), V(2.7f, 2.5f, 2.8f), 0.30f, (p, n) => P.Mul(P.Mix(LMoss, P.Hex(0x86A848), 0.5f + 0.5f * Noise(p * 1.5f)), 0.8f + 0.12f * p.y));
            for (int i = 0; i < 7; i++) { float x = -1.9f + i * 0.63f, z = 0.35f; Bough(k, 0.20f, 0.10f, V(x * 1.28f, -0.05f, -1.35f + 0.25f * Mathf.Abs(i - 3)), V(x * 1.02f, 1.35f + 0.25f * (3 - Mathf.Abs(i - 3)), -1.0f + 0.1f * Mathf.Abs(i - 3)), V(x * 0.7f, 2.35f - 0.10f * Mathf.Abs(i - 3), z), V(x * 0.85f, 1.35f, 2.2f), V(x, -0.05f, 2.5f)); }
            k.Use(P.Black); k.As(Matter.None); k.Ball(V(0, 0.8f, -0.35f), V(1.0f, 1.1f, 0.25f), 12, 7); for (int s = -1; s <= 1; s += 2) Bough(k, 0.26f, 0.16f, V(s * 1.15f, -0.05f, -1.75f), V(s * 1.22f, 1.1f, -1.70f), V(s * 0.65f, 1.95f, -1.55f), V(-s * 0.1f, 2.15f, -1.50f));
            for (int i = 0; i < 5; i++) { Vector3 p = V(-1.9f + 0.30f * i + (i > 2 ? 1.9f : 0), 0, -2.25f + 0.2f * (i % 2)); k.Use(P.Hex(0xB98A4E)); k.As(Matter.Straw); k.Turn1(p, 12, 0, 0, 0.24f, 0, 0.33f, 0.36f, 0.35f, 0.40f, 0.28f, 0.40f, 0, 0.32f); for (int q = 0; q < 6; q++) { k.Use(i % 2 == 0 ? (q % 2 == 0 ? P.Red : P.Hex(0xE39A35)) : (q % 2 == 0 ? P.Leaf : P.Hex(0x9A6A3A))); k.As(Matter.Skin); k.Ball(p + Polar(q * 60, q == 5 ? 0 : 0.15f, q == 5 ? 0.48f : 0.42f), 0.115f, 7, 5); } } Logs(k, V(2.1f, 0, -1.6f), 1.2f, 3, 0.13f, 70); Lamp(k, V(0, 2.0f, -1.65f), 0.25f, 0.16f, a == 3 ? LGlow : WindowLight); if (a > 1) { Crown(k, V(0.9f, 2.75f, 0.7f), V(1.05f, 0.8f, 1.05f), L1(a), L2(a), 4, 18, 3, 0.05f); Bough(k, 0.16f, 0.10f, V(0.7f, 1.9f, 0.6f), V(0.95f, 2.7f, 0.7f)); Silk(k, V(-1.55f, 2.15f, -1.45f), 0.45f, 1.3f); } if (a == 3) Mushrooms(k, V(-1.2f, 1.7f, 0.4f), 0.55f, 4, 3, P.Hex(0x7AC8D8), true); Garden(k, 2.6f, a, 4); return Done(id, k);
        }

        /// Farm, 8 m: fruit trees and beds between low hedges.
        public static Model Grove(string id, int a)
        {
            var k = New(0.9f); k.Use(P.Mix(P.Soil, P.GrassDark, 0.35f)); k.Box(V(0, 0.02f, 0), V(7.7f, 0.12f, 7.7f), 0.03f); for (int i = 0; i < 9; i++) { int gx = i % 3 - 1, gz = i / 3 - 1; Vector3 p = V(gx * 2.35f, 0.05f, gz * 2.35f); if ((gx + gz) % 2 == 0) { Trunk(k, new[] { p, p + V(0.10f, 0.65f, 0.05f), p + V(-0.05f, 1.25f, 0) }, 0.17f, 0.10f, 4, 0.42f, i, 0.115f); Crown(k, p + V(0, 1.75f, 0), V(0.86f, 0.66f, 0.86f), L1(a), a == 2 ? L1(1) : L2(a), i + 3, 14, 3, 0.06f, 1); for (int f = 0; f < 6; f++) { k.Use(a == 3 ? P.Gold : f % 2 == 0 ? P.Red : P.Hex(0xE39A35), a == 3 ? 0.6f : 0.15f); k.As(Matter.Skin); k.Ball(p + V(0, 1.62f, 0) + Polar(f * 60 + i * 20, 0.70f, -0.22f + 0.12f * (f % 3)), 0.105f, 7, 5); } } else { for (int r = 0; r < 4; r++) { k.Use(P.Soil); k.Lump(p + V(-0.69f + r * 0.46f, 0.05f, 0), V(0.19f, 0.13f, 0.95f), 1, 0.15f, r); Ferns(k, p + V(-0.69f + r * 0.46f, 0.12f, -0.5f), 0.36f, 5, r, L2(1)); Ferns(k, p + V(-0.69f + r * 0.46f, 0.12f, 0.35f), 0.36f, 5, r + 4, L1(1)); } } }
            for (int side = 0; side < 4; side++) using (k.At(default, V(0, side * 90, 0))) for (int i = 0; i < 9; i++) { if (side == 2 && i > 2 && i < 6) continue; k.Use(P.Mul(L0(a), 0.9f + 0.4f * Hash(i, side))); k.As(Matter.Leaf); k.Lump(V(-3.5f + i * 0.875f, 0.30f, 3.65f), V(0.52f, 0.36f, 0.30f), 1, 0.3f, i + side * 9); } if (a == 3) for (int s = -1; s <= 1; s += 2) { Bough(k, 0.09f, 0.05f, V(s * 1.2f, 0, -3.7f), V(s * 1.35f, 1.2f, -3.7f), V(s * 0.9f, 2.0f, -3.7f)); Lamp(k, V(s * 0.9f, 2.0f, -3.7f), 0.2f, 0.15f, LGlow); } return Done(id, k, 1, 0.03f);
        }

        /// A place under open sky with a ring of boughs: base of the three places where fighters are called.
        static void Glade(Kit k, int a, int seed, float r = 4.6f) { k.Use(P.Mix(P.GrassDark, P.Soil, 0.45f)); k.Turn(28, r, -0.03f, r * 0.96f, 0.07f, r * 0.5f, 0.10f, 0, 0.11f); for (int i = 0; i < 10; i++) { float ang = i * 36; if (Mathf.Abs(Mathf.DeltaAngle(ang, 180)) < 30) continue; k.Use(P.Mix(Stone, LMoss, 0.3f * Hash(i, seed))); k.As(Matter.Stone); k.Lump(Polar(ang + 10, r * 0.97f, 0.12f), V(0.36f, 0.30f, 0.36f), 1, 0.25f, i + seed, true); } Garden(k, r * 0.98f, a, seed); }

        /// Arch of two trees that grow together. Middle at 0, along X.
        static void TreeArch(Kit k, Vector3 at, float half, float h, float r, int a, int seed, float step) { for (int s = -1; s <= 1; s += 2) Trunk(k, new[] { at + V(s * half, 0, 0), at + V(s * half * 1.12f, h * 0.45f, 0), at + V(s * half * 0.62f, h * 0.86f, 0), at + V(-s * half * 0.10f, h, 0) }, r, r * 0.45f, 5, r * 2.5f, seed + s, step); Crown(k, at + V(0, h + r, 0), V(half * 0.75f, r * 2.0f, r * 2.6f), L1(a), L2(a), seed, 22, 4, 0.06f); }

        public static Model BladeGlade(string id, int a)
        {
            var k = New(0.75f); Glade(k, a, 3); TreeArch(k, V(0, 0, -3.6f), 1.5f, 3.4f, 0.32f, a, 4, 0.20f); LeafRoof(k, V(0, 2.75f, 2.4f), 2.9f, 2.3f, 4, a, 7); for (int i = 0; i < 5; i++) { float ang = i * 72 + 36; Bough(k, 0.22f, 0.14f, V(0, 0, 2.4f) + Polar(ang, 2.25f), V(0, 1.4f, 2.4f) + Polar(ang + 6, 2.35f), V(0, 2.9f, 2.4f) + Polar(ang, 2.0f)); }
            // Blades like leaves stand in a rack and in the ground; wooden posts for the dance.
            for (int i = 0; i < 7; i++) { Vector3 p = V(-1.2f + 0.4f * i, 0.55f, 1.5f); k.Use(P.Hex(0xD8E8C4), 0.6f); k.Plate2(p, Kit.Pts(0, 0, -0.10f, 0.35f, -0.08f, 0.8f, 0.04f, 1.25f, 0.10f, 0.75f, 0.07f, 0.35f), 0.05f, 0.02f); k.Use(LBarkDark); k.As(Matter.Bark); k.Cylinder(p - V(0, 0.22f, 0), p + V(0, 0.03f, 0), 0.04f, 0.05f, 6); } k.Use(LBark); k.As(Matter.Bark); k.Beam(V(-1.5f, 0.55f, 1.62f), V(1.5f, 0.55f, 1.62f), 0.12f, 0.16f, 0.03f); for (int i = 0; i < 3 + a; i++) { float ang = i * 360f / (3 + a) + 20; Vector3 p = V(0, 0, -0.9f) + Polar(ang, 1.75f); Bough(k, 0.17f, 0.15f, p, p + V(0.04f, 0.9f, 0), p + V(0, 1.75f, 0)); k.Use(P.Thatch); k.As(Matter.Straw); k.Turn1(p + V(0, 0.85f, 0), 10, 0.17f, 0, 0.25f, 0.05f, 0.25f, 0.42f, 0.17f, 0.47f); Bough(k, 0.06f, 0.03f, p + V(-0.42f, 1.4f, 0), p + V(0, 1.46f, 0), p + V(0.42f, 1.36f, 0)); }
            for (int s = -1; s <= 1; s += 2) Silk(k, V(s * 2.7f, 3.0f, 0.6f), 0.6f, 2.0f, s * 20); if (a > 1) { Trunk(k, new[] { V(3.5f, 0, 3.2f), V(3.7f, 2.4f, 3.2f), V(3.3f, 4.6f, 3.0f) }, 0.42f, 0.24f, 6, 1.3f, 8, 0.20f); Crown(k, V(3.2f, 5.4f, 3.0f), V(1.7f, 1.25f, 1.7f), L1(a), L2(a), 5, 26, 4, 0.08f); } if (a == 3) for (int i = 0; i < 4; i++) Lamp(k, V(0, 3.0f, 2.4f) + Polar(i * 90 + 45, 2.5f), 0.4f, 0.17f, LGlow); return Done(id, k);
        }

        public static Model BowTree(string id, int a)
        {
            var k = New(0.75f); Glade(k, a, 5); Trunk(k, new[] { V(-1.4f, 0, 1.6f), V(-1.1f, 2.2f, 1.7f), V(-1.6f, 4.6f, 1.5f), V(-1.2f, 6.0f, 1.6f) }, 0.85f, 0.42f, 7, 2.3f, 3, 0.25f); for (int i = 0; i < 4; i++) { Vector3 o = Polar(i * 90 + 30, 1), p = V(-1.3f, 5.6f, 1.6f); Bough(k, 0.25f, 0.10f, p, p + o * 1.0f + V(0, 0.7f, 0), p + o * 1.9f + V(0, 1.1f, 0)); Crown(k, p + o * 1.75f + V(0, 1.25f, 0), V(1.3f, 0.95f, 1.3f), L1(a), L2(a), i + 3, 16, 3, 0.08f); } Crown(k, V(-1.3f, 7.4f, 1.6f), V(1.7f, 1.2f, 1.7f), L1(a), L2(a), 8, 24, 4, 0.10f);
            // Platform for the archers with a rail of boughs and a ladder.
            k.Use(P.WoodLight); for (int i = 0; i < 9; i++) { float x = -1.8f + i * 0.45f; float w = Mathf.Sqrt(Mathf.Max(0.1f, 4.0f - x * x)); k.Box(V(-1.35f + x, 3.35f, 1.6f), V(0.42f, 0.12f, w * 2), 0.03f); } for (int i = 0; i < 12; i++) { Vector3 p = V(-1.35f, 3.4f, 1.6f) + Polar(i * 30, 1.95f), q = V(-1.35f, 3.4f, 1.6f) + Polar(i * 30 + 30, 1.95f); Bough(k, 0.055f, 0.045f, p, p + V(0, 0.85f, 0)); Bough(k, 0.045f, 0.045f, p + V(0, 0.8f, 0), (p + q) * 0.5f + V(0, 0.72f, 0), q + V(0, 0.8f, 0)); } for (int i = 0; i < 4; i++) { Vector3 o = Polar(i * 90, 1); Bough(k, 0.14f, 0.10f, V(-1.3f, 2.1f, 1.6f) + o * 0.5f, V(-1.3f, 3.3f, 1.6f) + o * 1.6f); } k.Use(P.Cream); k.As(Matter.Straw); for (int s = -1; s <= 1; s += 2) k.Tube(0.035f, 5, V(-1.35f + s * 0.24f, 0, -0.9f), V(-1.35f + s * 0.24f, 3.4f, -0.36f)); k.Use(P.Wood); for (int i = 0; i < 8; i++) k.Cylinder(V(-1.62f, 0.4f + i * 0.4f, -0.84f + i * 0.063f), V(-1.08f, 0.4f + i * 0.4f, -0.84f + i * 0.063f), 0.035f, 0.035f, 5);
            for (int i = 0; i < 2 + a; i++) Target(k, V(3.3f - 0.1f * i, 0, -2.6f + i * 1.45f), 250 + i * 14, 0.62f); Silk(k, V(-3.3f, 3.2f, 1.2f), 0.6f, 2.1f, 60); Silk(k, V(-1.35f, 3.25f, -0.45f), 0.7f, 1.6f); Lamp(k, V(0.6f, 3.3f, 0.8f), 0.4f, 0.16f, a == 3 ? LGlow : WindowLight); if (a > 1) { LeafRoof(k, V(2.6f, 1.9f, 3.2f), 1.35f, 1.3f, 3, a, 4); for (int i = 0; i < 4; i++) Bough(k, 0.09f, 0.07f, V(2.6f, 0, 3.2f) + Polar(i * 90 + 45, 1.0f), V(2.6f, 2.0f, 3.2f) + Polar(i * 90 + 45, 0.95f)); } if (a == 3) for (int i = 0; i < 3; i++) Lamp(k, V(-1.3f, 6.2f, 1.6f) + Polar(i * 120, 2.1f), 0.7f, 0.18f, LGlow); return Done(id, k);
        }

        public static Model StagGlade(string id, int a)
        {
            var k = New(0.75f); Glade(k, a, 7); TreeArch(k, V(0, 0, -3.9f), 1.4f, 3.0f, 0.28f, a, 6, 0.19f);
            // Antlers over the arch: here the stags come home.
            for (int s = -1; s <= 1; s += 2) { k.Use(P.Bone); Vector3 b = V(s * 0.25f, 3.35f, -4.1f); k.Tube(new[] { b, b + V(s * 0.6f, 0.45f, -0.1f), b + V(s * 0.95f, 1.1f, 0), b + V(s * 0.75f, 1.75f, 0.1f) }, t => 0.10f * (1.1f - t), 7); for (int i = 0; i < 3; i++) k.Tube(new[] { b + V(s * (0.5f + 0.2f * i), 0.4f + 0.35f * i, -0.05f), b + V(s * (0.6f + 0.35f * i), 0.75f + 0.45f * i, 0.18f) }, t => 0.06f * (1.1f - t), 6); }
            // Shelter: a long roof of leaves on boughs, hay and a trough.
            for (int i = 0; i < 3; i++) LeafRoof(k, V(-2.2f + 2.2f * i, 2.15f + 0.12f * (i % 2), 2.7f), 1.75f, 1.5f, 3, a, i + 2); for (int i = 0; i < 4; i++) for (int z = 0; z < 2; z++) Bough(k, 0.15f, 0.10f, V(-3.2f + 2.13f * i, 0, 1.7f + 2.0f * z), V(-3.1f + 2.1f * i, 1.2f, 1.75f + 1.95f * z), V(-3.0f + 2.0f * i, 2.45f, 1.9f + 1.7f * z)); k.Use(P.Thatch); k.As(Matter.Straw); k.Lump(V(-1.6f, 0.4f, 2.9f), V(0.85f, 0.55f, 0.7f), 2, 0.2f, 3); k.Lump(V(1.7f, 0.32f, 3.0f), V(0.7f, 0.45f, 0.6f), 2, 0.2f, 5); k.Use(LBark); k.As(Matter.Bark); k.Box(V(2.4f, 0.30f, -0.6f), V(0.75f, 0.55f, 1.9f), 0.14f); k.Use(P.Hex(0x4FA3C8), 0.8f); k.As(Matter.None); k.Box(V(2.4f, 0.54f, -0.6f), V(0.52f, 0.06f, 1.6f), 0.01f);
            for (int i = 0; i < 12; i++) { float ang = i * 30; if (Mathf.Abs(Mathf.DeltaAngle(ang, 180)) < 25 || Mathf.Abs(Mathf.DeltaAngle(ang, 0)) < 50) continue; Vector3 p = Polar(ang, 4.35f), q = Polar(ang + 30, 4.35f); Bough(k, 0.09f, 0.07f, p, p + V(0, 1.15f, 0)); if (Mathf.Abs(Mathf.DeltaAngle(ang + 30, 180)) < 25) continue; Bough(k, 0.06f, 0.05f, p + V(0, 0.95f, 0), (p + q) * 0.5f + V(0, 0.75f, 0), q + V(0, 0.95f, 0)); Bough(k, 0.05f, 0.05f, p + V(0, 0.55f, 0), (p + q) * 0.5f + V(0, 0.35f, 0), q + V(0, 0.55f, 0)); } for (int s = -1; s <= 1; s += 2) Silk(k, V(s * 1.9f, 2.6f, -3.9f), 0.5f, 1.7f); if (a > 1) { Trunk(k, new[] { V(-3.7f, 0, -0.6f), V(-3.9f, 2.0f, -0.6f), V(-3.5f, 4.0f, -0.5f) }, 0.40f, 0.22f, 6, 1.2f, 8, 0.19f); Crown(k, V(-3.4f, 4.7f, -0.5f), V(1.5f, 1.1f, 1.5f), L1(a), L2(a), 5, 24, 4, 0.08f); } if (a == 3) for (int i = 0; i < 4; i++) Lamp(k, V(-3.0f + 2.0f * i, 2.4f, 1.7f), 0.2f, 0.15f, LGlow); return Done(id, k);
        }

        static void Thorns(Kit k, Vector3[] way, float r, int n, int seed, Color c) { k.Use(c); k.As(Matter.Bark); k.Tube(way, t => r * (1.05f - 0.55f * t), 7); for (int i = 0; i < n; i++) { float t = (i + 0.5f) / n * (way.Length - 1); int s = Mathf.Min(way.Length - 2, (int)t); Vector3 p = Vector3.Lerp(way[s], way[s + 1], t - s), o = Quaternion.AngleAxis(i * 137 + seed * 50, way[s + 1] - way[s]) * Vector3.Cross(way[s + 1] - way[s], V(0.3f, 0.2f, 1)).normalized; k.Use(P.Mix(c, P.Hex(0xD8B08A), 0.5f)); k.Tube(new[] { p + o * r * 0.5f, p + o * r * 2.0f + V(0, r * 0.4f, 0), p + o * r * 3.2f + V(0, r * 1.2f, 0) }, q => r * 0.42f * (1.05f - q), 5); } }

        /// Tower, 4 m: a trunk that winds up to a place for archers.
        public static Model ThornTower(string id, int a)
        {
            var k = New(0.8f); float h = 5.0f + 0.7f * a; Trunk(k, new[] { V(0, 0, 0), V(0.35f, 1.7f, 0.1f), V(-0.25f, 3.4f, 0), V(0, h, 0) }, 0.82f, 0.62f, 7, 1.75f, 3, 0.235f); Color thorn = P.Hex(0x7A4A40); for (int i = 0; i < 3; i++) { var way = new Vector3[9]; for (int j = 0; j < 9; j++) { float t = j / 8f; way[j] = Polar(i * 120 + t * 300, Lerp(1.45f, 0.86f, t), h * 0.95f * t) + V(0.35f * Mathf.Sin(t * 3.1f) * (1 - t), 0, 0); } Thorns(k, way, 0.15f, 9, i, thorn); }
            k.Use(LBark); k.As(Matter.Bark); k.Turn1(V(0, h - 0.55f, 0), 14, 0.55f, -0.2f, 1.45f, 0.45f, 1.62f, 0.62f, 1.55f, 0.72f, 0, 0.72f); for (int i = 0; i < 9; i++) { float ang = i * 40; if (Mathf.Abs(Mathf.DeltaAngle(ang, 180)) < 8) continue; k.Use(P.Mix(LBark, thorn, 0.4f)); k.As(Matter.Bark); k.Tube(new[] { V(0, h + 0.05f, 0) + Polar(ang, 1.45f), V(0, h + 0.55f, 0) + Polar(ang + 4, 1.72f), V(0, h + 1.05f, 0) + Polar(ang, 1.60f) }, t => 0.15f * (1.08f - 0.8f * t), 6); }
            for (int i = 0; i < 4; i++) Bough(k, 0.11f, 0.08f, V(0, h + 0.1f, 0) + Polar(i * 90 + 45, 1.15f), V(0, h + 1.0f, 0) + Polar(i * 90 + 48, 1.22f), V(0, h + 1.95f, 0) + Polar(i * 90 + 45, 1.0f)); LeafRoof(k, V(0, h + 1.75f, 0), 1.75f, 1.75f, 4, a, 5); LeafDoor(k, V(0, 0.05f, -0.98f), 0.62f, 1.3f, a); Silk(k, V(0, h - 0.1f, -1.62f), 0.65f, 2.1f); Lamp(k, V(0, h + 1.9f, 0), 0.3f, 0.2f, a == 3 ? LGlow : WindowLight); if (a > 1) for (int i = 0; i < 3; i++) Crown(k, V(0, 1.9f + i * 1.1f, 0) + Polar(i * 130 + 60, 1.05f), V(0.55f, 0.40f, 0.55f), L1(a), L2(a), i + 4, 10, 2, 0.04f, 1); if (a == 3) for (int i = 0; i < 4; i++) { k.Use(LGlow, 0, 1); k.Lump(V(0, 1.3f + i * 0.9f, 0) + Polar(160 + 30 * i, 0.80f), V(0.05f, 0.26f, 0.05f), 1, 0, i); } return Done(id, k, 1, 0.05f);
        }

        /// Wall piece, 2 m: a hedge of thorns.
        public static Model ThornWall(string id, int a)
        {
            var k = New(1.1f); float h = 1.9f + 0.28f * a; Color thorn = P.Hex(0x7A4A40); k.Use(P.Mul(L0(a), 0.8f)); k.As(Matter.Leaf); for (int i = 0; i < 3; i++) k.Lump(V(-0.66f + 0.66f * i, h * 0.45f, 0), V(0.50f, h * 0.48f, 0.42f), 1, 0.25f, i + 4); for (int i = 0; i < 4; i++) { float x = -0.75f + 0.5f * i, s = i % 2 == 0 ? 1 : -1; Thorns(k, new[] { V(x, 0, -0.25f * s), V(x + 0.30f, h * 0.35f, 0.38f * s), V(x - 0.12f, h * 0.70f, -0.34f * s), V(x + 0.18f, h * 1.10f, 0.12f * s) }, 0.12f, 5, i, thorn); } for (int i = 0; i < 9 + a * 2; i++) { k.Use(P.Mix(L1(a), L2(a), Hash(i, 3))); k.As(Matter.Leaf); float s = i % 2 == 0 ? 1 : -1; Leaf(k, V(-0.95f + 1.9f * Hash(i, 4), h * (0.25f + 0.65f * Hash(i, 5)), 0.36f * s), Quaternion.Euler(s * (40 + 30 * Hash(i, 6)), 60 * Hash(i, 7) - 30, 0), 0.34f, 0.2f); } if (a == 3) { k.Use(LGlow, 0, 1); for (int i = 0; i < 3; i++) k.Ball(V(-0.6f + i * 0.6f, h * 0.75f, i % 2 == 0 ? -0.46f : 0.46f), 0.06f, 6, 5); } return Done(id, k, 1, 0);
        }

        public static Model ThornGate(string id, int a)
        {
            var k = New(0.9f); Color thorn = P.Hex(0x7A4A40); for (int s = -1; s <= 1; s += 2) { Trunk(k, new[] { V(s * 2.25f, 0, 0), V(s * 2.45f, 1.7f, 0.05f), V(s * 2.0f, 3.4f, 0), V(s * 0.4f, 4.5f, 0) }, 0.62f, 0.26f, 6, 0.75f, 4 + s, 0.23f); var way = new Vector3[8]; for (int j = 0; j < 8; j++) { float t = j / 7f; way[j] = V(s * (2.3f + 0.12f * Mathf.Sin(t * 3)), 0, 0) + Polar(t * 420 * s, 0.75f - 0.15f * t, 3.4f * t); } Thorns(k, way, 0.12f, 8, s + 3, thorn); Lamp(k, V(s * 1.55f, 3.55f, -0.45f), 0.25f, 0.17f, a == 3 ? LGlow : WindowLight); } Crown(k, V(0, 4.75f, 0), V(2.3f, 0.95f, 1.0f), L1(a), L2(a), 7, 34, 5, 0.06f); for (int s = -1; s <= 1; s += 2) Crown(k, V(s * 2.35f, 4.1f, 0), V(0.95f, 0.75f, 0.85f), L1(a), L2(a), 11 + s, 16, 3, 0.05f); Silk(k, V(0, 4.15f, -0.55f), 0.8f, 1.2f);
            var m = Done(id, k, 1, 0.03f); Leaves(m, 1.62f, 0, (kit, s) => { for (int i = 0; i < 5; i++) { float x = s * (0.17f + i * 0.33f); kit.Use(P.Mul(LBark, 0.85f + 0.4f * Hash(i, 4))); kit.As(Matter.Bark); kit.Tube(new[] { V(x, 0.05f, 0), V(x + 0.03f, 1.4f, 0.03f), V(x - 0.02f, 2.65f + 0.35f * Mathf.Sin(i * 0.62f), 0) }, t => 0.155f * (1.05f - 0.35f * t), 7); } for (int j = 0; j < 3; j++) { kit.Use(thorn); kit.As(Matter.Bark); kit.Tube(new[] { V(s * 0.05f, 0.5f + j * 0.9f, -0.16f), V(s * 0.8f, 0.75f + j * 0.9f, -0.19f), V(s * 1.58f, 0.45f + j * 0.9f, -0.16f) }, t => 0.07f, 6); for (int i = 0; i < 4; i++) { kit.Use(P.Mix(thorn, P.Hex(0xD8B08A), 0.5f)); kit.Tube(new[] { V(s * (0.3f + 0.36f * i), 0.62f + j * 0.9f, -0.18f), V(s * (0.32f + 0.36f * i), 0.70f + j * 0.9f, -0.44f) }, t => 0.05f * (1.05f - t), 5); } } if (a == 3) { kit.Use(LGlow, 0, 1); kit.Ball(V(s * 0.8f, 1.7f, -0.20f), V(0.14f, 0.24f, 0.05f), 8, 6); } }); return m;
        }

        /// Where the trees are woken, 10 m: standing stones round a pool of sap.
        public static Model ElderCircle(string id, int a)
        {
            var k = New(0.75f); Glade(k, a, 9); for (int i = 0; i < 7; i++) { float ang = i * 51.4f + 25; if (Mathf.Abs(Mathf.DeltaAngle(ang, 180)) < 20) continue; Vector3 p = Polar(ang, 3.45f); float h = 2.2f + 0.8f * Hash(i, 3) + 0.25f * a; k.Use(P.Mix(Stone, StoneDark, Hash(i, 4))); k.As(Matter.Stone); using (k.At(p, V(4 * Hash(i, 5) - 2, ang, 6 * Hash(i, 6) - 3))) { Color c = k.Paint; Mold(k, q => Sdf.Box(q, V(0, h * 0.5f, 0), Quaternion.identity, V(0.34f, h * 0.5f - 0.15f, 0.20f), 0.16f) + 0.05f * Noise(q * 2.3f), V(-0.62f, -0.1f, -0.48f), V(0.62f, h + 0.15f, 0.48f), 0.17f, (q, n) => P.Mix(c, LMoss, Mathf.Clamp01(n.y * 0.9f + 0.5f * Noise(q * 2)) * 0.8f)); k.Use(LGlow, 0, 1); k.Box(V(0, h * 0.62f, -0.375f), V(0.07f, 0.55f, 0.05f), 0.015f); k.Box(V(0.10f, h * 0.70f, -0.375f), V(0.20f, 0.07f, 0.05f), 0.015f); k.Box(V(-0.10f, h * 0.55f, -0.375f), V(0.20f, 0.07f, 0.05f), 0.015f); } }
            // The great stump with the pool, and a sapling that is just waking.
            Trunk(k, new[] { V(0, 0, 0.5f), V(0, 0.55f, 0.5f), V(0, 1.0f, 0.5f) }, 1.45f, 1.25f, 9, 2.6f, 5, 0.25f, null, (p, d) => Sdf.Cut(Mathf.Max(d, p.y - 1.15f - 0.10f * Mathf.Sin(Mathf.Atan2(p.x, p.z - 0.5f) * 7)), Sdf.Egg(p, V(0, 1.35f, 0.5f), V(1.05f, 0.62f, 1.05f)), 0.08f)); k.Use(LGlow, 0, 1); k.Turn1(V(0, 0.92f, 0.5f), 16, 0.98f, 0, 0, 0.02f); for (int i = 0; i < 6; i++) k.Ball(V(0, 1.2f + 0.35f * i, 0.5f) + Polar(i * 130, 0.55f - 0.06f * i), 0.07f - 0.006f * i, 7, 5); for (int s = -1; s <= 1; s += 2) { Trunk(k, new[] { V(s * 2.9f, 0, 2.7f), V(s * 3.2f, 1.9f, 2.8f), V(s * 2.2f, 3.9f, 2.5f), V(s * 0.9f, 4.9f, 2.0f) }, 0.44f, 0.16f, 6, 1.3f, 6 + s, 0.20f); Crown(k, V(s * 1.6f, 4.9f, 2.2f), V(1.6f, 1.05f, 1.45f), L1(a), L2(a), 12 + s, 22, 4, 0.08f); Silk(k, V(s * 2.3f, 3.6f, 2.0f), 0.6f, 1.9f, s * 25); } if (a > 1) Crown(k, V(0, 5.6f, 2.1f), V(1.7f, 1.1f, 1.4f), L1(a), L2(a), 15, 22, 4, 0.08f); if (a == 3) for (int i = 0; i < 4; i++) Lamp(k, V(-1.5f + i, 4.6f, 1.6f), 0.5f + 0.2f * (i % 2), 0.18f, LGlow); return Done(id, k);
        }

        /// The wonder, 12 m: the first tree. Its crown is a hill of light.
        public static Model MotherTree(string id, int a)
        {
            var k = New(0.45f); Trunk(k, new[] { V(0, 0, 0), V(0.5f, 3.4f, 0), V(-0.45f, 6.8f, 0.2f), V(0.1f, 10.0f, 0) }, 2.5f, 1.35f, 10, 5.9f, 4, 0.44f, P.Hex(0xC9B79A), (p, d) => Sdf.Cut(d, Sdf.Egg(p, V(0, 1.2f, -2.6f), V(1.15f, 2.7f, 1.7f)), 0.3f)); LeafDoor(k, V(0, 0.05f, -1.65f), 1.9f, 3.4f, 3);
            for (int i = 0; i < 8; i++) { Vector3 o = Polar(i * 45 + 12, 1); float up = 8.4f + 0.8f * (i % 2); k.Use(P.Hex(0xC9B79A)); k.As(Matter.Bark); k.Tube(new[] { V(0, up, 0) + o * 0.7f, V(0, up + 1.6f, 0) + o * 2.4f, V(0, up + 2.6f, 0) + o * 4.0f, V(0, up + 3.6f, 0) + o * 4.9f }, t => Lerp(0.66f, 0.2f, t), 8); Crown(k, V(0, up + 3.5f, 0) + o * 4.1f, V(2.35f, 1.7f, 2.35f), L1(a), L2(a), i + 2, 18, 3, 0.14f); Vector3 l = V(0, up + 1.9f, 0) + o * 3.7f; Lamp(k, l, 1.3f + 0.9f * (i % 3), 0.26f, i % 2 == 0 ? LGlow : WindowLight); if (i % 2 == 0) Silk(k, V(0, up + 1.2f, 0) + o * 2.6f, 0.9f, 3.6f, i * 45 + 12); } Crown(k, V(0, 13.6f, 0), V(3.7f, 2.6f, 3.7f), L1(a), L2(a), 21, 40, 5, 0.16f);
            for (int i = 0; i < 16; i++) { float t = i / 15f; Vector3 p = V(0.3f * Mathf.Sin(t * 5), 1.0f + t * 6.6f, 0) + Polar(200 + t * 560, Lerp(2.62f, 1.85f, t)); k.Use(LGlow, 0, 1); k.Lump(p, V(0.09f, 0.32f, 0.09f), 1, 0, i); } for (int i = 0; i < 9; i++) { float ang = i * 40 + 20; if (Mathf.Abs(Mathf.DeltaAngle(ang, 180)) < 22) continue; Vector3 p = Polar(ang, 5.45f); k.Use(P.Mix(Pale, LMoss, 0.25f * Hash(i, 2))); k.As(Matter.Stone); k.Lump(p + V(0, 0.55f, 0), V(0.36f, 0.95f, 0.30f), 1, 0.2f, i, true); k.Use(LGlow, 0, 1); k.Ball(p + V(0, 1.55f, 0), 0.13f, 8, 6); } Garden(k, 4.9f, 3, 11); if (a > 1) for (int i = 0; i < 12; i++) { Vector3 o = Polar(i * 137, 2.0f + 3.0f * Hash(i, 2), 9.5f + 5 * Hash(i, 3)); k.Use(P.White, 0, 0.8f); k.Lump(o, V(0.10f, 0.05f, 0.10f), 1, 0, i); } return Done(id, k, 1, 0.05f);
        }

        /// Roots under a building that walks. The battle scales them to the building.
        public static Model RootFeet(string id)
        {
            var k = New(0.7f); k.Use(LBark); k.As(Matter.Bark); Color c = LBark, dark = LBarkDark; Mold(k, p => { float d = Sdf.Egg(p, V(0, 1.75f, 0), V(2.0f, 0.62f, 2.0f)); for (int i = 0; i < 9; i++) { Vector3 o = Polar(i * 40 + 10, 1); float far = 2.3f + 0.45f * (i % 2); d = Sdf.Join(d, Sdf.Join(Sdf.Rod(p, V(0, 1.75f, 0) + o * 1.1f, V(0, 1.55f, 0) + o * far, 0.42f, 0.32f), Sdf.Rod(p, V(0, 1.55f, 0) + o * far, V(0, 0.05f, 0) + o * (far + 0.35f), 0.32f, 0.15f), 0.18f), 0.28f); } return d + Bark(p, 0.05f, 9, 0.8f); }, V(-3.5f, -0.15f, -3.5f), V(3.5f, 2.5f, 3.5f), 0.27f, (p, n) => P.Mul(P.Mix(c, dark, 0.5f + 0.5f * Mathf.Sin(Mathf.Atan2(p.x, p.z) * 9 + p.y)), 0.72f + 0.16f * p.y)); for (int i = 0; i < 9; i++) { k.Use(LMoss); k.As(Matter.Leaf); if (i % 3 == 0) k.Lump(Polar(i * 40 + 10, 2.2f, 1.85f), V(0.42f, 0.20f, 0.36f), 1, 0.3f, i); k.Use(P.Soil); k.Lump(Polar(i * 40 + 10, 2.75f, 0.10f), V(0.26f, 0.14f, 0.26f), 1, 0.3f, i); } return Done(id, k, 1, 0);
        }
    }
}
