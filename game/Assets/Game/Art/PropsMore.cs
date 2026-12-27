// Props of the second build: what is held, thrown and passed through, and the things that stand in the other lands. The first props: Props.cs.
using System;
using UnityEngine;
using static CM.Art.Num;

namespace CM.Art
{
    internal static partial class Props
    {
        // ---- in the hand and flying (to +Z) ----

        /// A seed of the Liraen, 0.3 m: a warm light in a shell with two first leaves.
        public static Model Seed(string id)
        {
            var k = new Kit { Grain = 6 }; k.Use(P.Hex(0x8A5C36), 0.2f); k.As(Matter.Bark); for (int i = 0; i < 5; i++) using (k.At(default, V(0, i * 72, 0))) k.Sheet(3, 6, (u, v) => { float a = (u - 0.5f) * 58, y = Lerp(-0.13f, 0.10f, v), r = 0.105f * Mathf.Sin(Mathf.Clamp01(v * 0.80f + 0.05f) * Mathf.PI); return Polar(a, r + 0.012f * Mathf.Cos(a * 0.05f), y); }); k.Use(P.Hex(0xD8FF8A), 0, 1); k.Ball(default, V(0.082f, 0.115f, 0.082f), 12, 8); for (int s = -1; s <= 1; s += 2) { k.Use(P.Hex(0x8FC24A)); k.As(Matter.Leaf); Buildings.Leaf(k, V(0, 0.095f, 0), Quaternion.Euler(0, s * 90, 0) * Quaternion.Euler(38, 0, 0), 0.17f, 0.085f, 0.3f); } k.Use(P.Hex(0x6C8A3C)); k.Cylinder(V(0, 0.08f, 0), V(0, 0.125f, 0), 0.012f, 0.010f, 6); k.Layer = 4; k.Use(P.Hex(0xB8FF6A), 0, 0.35f); k.Ball(default, 0.24f, 12, 8); return new Model(id, k);
        }
        public static Model Boulder(string id) { var k = new Kit { Grain = 1.6f }; k.Use(P.Hex(0x8C847C)); Nature.Boulder(k, default, V(0.44f, 0.40f, 0.42f), 5, 0.20f); return new Model(id, k); }
        public static Model Bolt(string id) { var k = new Kit { Bottom = 0.9f, Grain = 3 }; k.Use(P.Hex(0x7A5236)); k.As(Matter.Wood); k.Tube(0.028f, 7, V(0, 0, -0.60f), V(0, 0, 0.42f)); k.Use(P.Hex(0xC4713C), 0.7f); k.As(Matter.Metal); using (k.At(V(0, 0, 0.38f), V(90, 0, 0))) { k.Turn(4, 0.030f, -0.03f, 0.085f, 0.04f, 0.055f, 0.14f, 0, 0.36f); k.Turn(8, 0.028f, -0.10f, 0.042f, -0.09f, 0.042f, -0.03f, 0.028f, -0.02f); } for (int i = 0; i < 3; i++) { k.Use(P.SteelDark, 0.5f); k.As(Matter.Metal); using (k.At(V(0, 0, -0.45f), V(0, 0, i * 120))) using (k.At(default, V(0, 90, 0))) k.Plate(Kit.Pts(0.18f, 0.02f, 0.13f, 0.12f, -0.04f, 0.12f, -0.17f, 0.02f), 0.014f, 0.005f); } return new Model(id, k); }
        public static Model Thorn(string id) { var k = new Kit { Bottom = 0.9f, Grain = 4 }; k.Use(P.Hex(0x7A4A40)); k.As(Matter.Bark); k.Tube(new[] { V(0, 0.01f, -0.34f), V(0.02f, -0.01f, -0.10f), V(-0.01f, 0.01f, 0.15f), V(0, 0, 0.42f) }, t => 0.036f * Mathf.Sin(0.5f + 2.6f * t) + 0.002f, 7, t => P.Mix(P.Hex(0x5C8038), P.Hex(0xE0B890), t)); for (int i = 0; i < 3; i++) { k.Use(P.Mix(P.Hex(0x6FA03E), P.Hex(0xA9C24E), i * 0.4f)); k.As(Matter.Leaf); using (k.At(V(0, 0, -0.24f), V(0, 0, i * 120))) Buildings.Leaf(k, V(0, 0.02f, 0), Quaternion.Euler(-68, 0, 0), 0.20f, 0.075f, 0.1f); } return new Model(id, k); }

        /// Banner that is carried in the hand and put into the ground, 2.4 m. Foot at 0.
        public static Model BannerPole(string id)
        {
            var k = Buildings.New(1.4f); k.Use(P.WoodDark); k.As(Matter.Wood); k.Cylinder(V(0, 0, 0), V(0, 2.2f, 0), 0.036f, 0.028f, 8); k.Use(P.Gold, 0.75f); k.As(Matter.Metal); k.Turn1(V(0, 2.18f, 0), 8, 0.03f, 0, 0.062f, 0.03f, 0.03f, 0.075f, 0.055f, 0.12f, 0, 0.30f); k.Turn1(V(0, -0.02f, 0), 7, 0, -0.10f, 0.045f, 0.06f, 0.036f, 0.12f); k.Beam(V(-0.42f, 2.05f, 0), V(0.42f, 2.05f, 0), 0.045f, 0.045f, 0.012f); for (int s = -1; s <= 1; s += 2) k.Ball(V(s * 0.44f, 2.05f, 0), 0.042f, 8, 5);
            Vector3 On(float u, float v) => V((u - 0.5f) * 0.74f, 2.02f - (1 - v) * (1.02f + 0.16f * Mathf.Cos(u * Mathf.PI * 4)), -0.062f - 0.045f * Mathf.Sin(u * 5 + v * 4) * (1.1f - v)); k.Bend = p => Mathf.Clamp01((2.02f - p.y) / 1.1f) * 0.14f; Buildings.Cloth(k, P.Red, () => k.Sheet(14, 10, On, true, (u, v) => P.Mul(P.Red, 0.82f + 0.26f * v + 0.10f * Mathf.Cos(u * 5 + v * 4)))); for (int f = -1; f <= 1; f += 2) { k.Use(P.Gold, 0.5f); k.As(Matter.Cloth); Vector3 o = V(0, 0, f * 0.012f); k.Sheet(14, 1, (u, v) => On(f > 0 ? 1 - u : u, v * 0.055f) + o, false); } k.Bend = null; Buildings.Sun(k, V(0, 1.55f, -0.10f), 0.24f); Buildings.Sun(k, V(0, 1.55f, 0.035f), 0.20f, 180); return Buildings.Done(id, k, 0.7f, 0);
        }

        /// One leaf of a gate by itself, hinge at 0, 1.65 m to +X.
        public static Model GateLeaf(string id) { var k = Buildings.New(0.9f); Buildings.WoodLeaf(k, 1, 1.65f, 2.95f, 2); return Buildings.Done(id, k, 0.8f, 0); }

        // ---- ways under the ground and through the air ----

        /// Mouth of a tunnel, 4 m wide, opens to +Z. The dark goes down inside.
        public static Model Mouth(string id)
        {
            var k = Buildings.New(0.8f); Color s0 = P.Hex(0x9A8E80), s1 = P.Hex(0x6E645C); k.Use(P.Hex(0x7E6A54)); k.As(Matter.Soil); Mold(k, p => { float a = Sdf.Egg(p, V(0, -0.35f, -1.1f), V(2.85f, 2.75f, 2.4f)) + 0.09f * Noise(p * 1.3f); return Sdf.Cut(a, Sdf.Rod(p, V(0, 0.55f, 2.6f), V(0, 0.45f, -0.7f), 1.42f, 1.30f), 0.12f); }, V(-3.3f, -0.1f, -4.2f), V(3.3f, 2.9f, 1.6f), 0.30f, (p, n) => P.Mul(P.Mix(P.Hex(0x7E6A54), P.Hex(0x7F9A4A), Mathf.Clamp01(n.y * 2 - 0.5f)), 0.75f + 0.12f * p.y));
            for (int i = 0; i < 9; i++) { float a = Lerp(-104, 104, i / 8f) * Mathf.Deg2Rad; k.Use(P.Mix(s0, s1, Hash(i, 3))); k.As(Matter.Stone); if (i == 4) { k.Use(P.Hex(0xC4713C), 0.6f); k.As(Matter.Metal); } using (k.At(V(Mathf.Sin(a) * 1.72f, 0.62f + Mathf.Cos(a) * 1.62f, 0.72f), Quaternion.Euler(0, 0, -Lerp(-104, 104, i / 8f)))) k.Box(default, V(0.74f, 0.52f, 0.95f + 0.12f * Hash(i, 5)), 0.09f); }
            k.Use(P.Black); k.As(Matter.None); using (k.At(V(0, 0.62f, -0.75f), V(90, 0, 0))) k.Turn(16, 1.36f, 0, 0, 0.02f); for (int i = 0; i < 4; i++) { k.Use(P.Mul(P.Mix(s0, s1, 0.5f), 0.85f - 0.17f * i)); k.As(Matter.Stone); k.Box(V(0, 0.05f - 0.03f * i, 0.95f - 0.42f * i), V(2.5f, 0.14f, 0.44f), 0.03f); } for (int s = -1; s <= 1; s += 2) { k.Use(P.WoodDark); k.As(Matter.Wood); k.Box(V(s * 1.22f, 0.85f, 0.18f), V(0.22f, 1.8f, 0.22f), 0.04f); Buildings.Lamp(k, V(s * 1.98f, 1.75f, 1.32f), 0.12f, 0.13f, P.Hex(0xFFC46A)); k.Use(P.SteelDark, 0.5f); k.Tube(new[] { V(s * 1.36f, 1.62f, 0.95f), V(s * 1.72f, 1.88f, 1.22f), V(s * 1.98f, 1.76f, 1.32f) }, t => 0.028f, 5); k.Use(s0); Nature.Boulder(k, V(s * 2.35f, 0.18f, 0.85f), V(0.48f, 0.42f, 0.42f), 5 + s, 0.32f); } k.Use(P.WoodDark); k.As(Matter.Wood); k.Box(V(0, 1.78f, 0.18f), V(2.7f, 0.24f, 0.26f), 0.04f); return Buildings.Done(id, k, 0.9f, 0);
        }
        static void Turn1(this Kit k, Vector3 at, int sides, params float[] profile) { using (k.At(at)) k.Turn(sides, profile); }
        static void Mold(Kit k, Func<Vector3, float> f, Vector3 lo, Vector3 hi, float step, Func<Vector3, Vector3, Color> colour) => Buildings.Mold(k, f, lo, hi, step, colour);

        // ---- in the other lands ----

        public static Model Lantern(string id) { var k = Buildings.New(1.3f); k.Use(P.Hex(0x8A8078)); Nature.Boulder(k, V(0, 0.10f, 0), V(0.42f, 0.26f, 0.40f), 4, 0.32f, true); k.Use(P.WoodDark); k.As(Matter.Wood); k.Tube(new[] { V(0, 0, 0), V(0.03f, 1.2f, 0), V(-0.02f, 2.25f, 0), V(-0.25f, 2.65f, 0), V(-0.62f, 2.62f, 0) }, t => 0.075f - 0.03f * t, 8); k.Use(P.SteelDark, 0.5f); k.Tube(0.014f, 5, V(-0.60f, 2.62f, 0), V(-0.60f, 2.42f, 0)); using (k.At(V(-0.60f, 1.92f, 0))) { k.Turn(6, 0, 0, 0.15f, 0.01f, 0.17f, 0.06f, 0.13f, 0.08f); k.Turn(6, 0.13f, 0.38f, 0.21f, 0.39f, 0.08f, 0.50f, 0, 0.53f); for (int i = 0; i < 6; i++) k.Cylinder(Polar(i * 60, 0.145f, 0.06f), Polar(i * 60, 0.145f, 0.40f), 0.013f, 0.013f, 4); k.Use(P.Hex(0xFFC46A), 0, 1); k.Ball(V(0, 0.22f, 0), V(0.105f, 0.14f, 0.105f), 9, 6); k.Layer = 4; k.Use(P.Hex(0xFFA84A), 0, 0.30f); k.Ball(V(0, 0.22f, 0), 0.55f, 12, 8); k.Layer = 0; } return Buildings.Done(id, k); }

        public static Model MineCart(string id) { var k = Buildings.New(1.1f); for (int i = 0; i < 5; i++) { k.Use(P.WoodDark); k.As(Matter.Wood); k.Box(V(-1.3f + i * 0.65f, 0.03f, 0), V(0.20f, 0.10f, 1.15f), 0.02f); } k.Use(P.SteelDark, 0.6f); k.As(Matter.Metal); for (int s = -1; s <= 1; s += 2) k.Box(V(0, 0.11f, s * 0.36f), V(3.2f, 0.09f, 0.08f), 0.02f); using (k.At(V(-0.2f, 0.14f, 0))) Buildings.MineCart(k, 2); k.Use(P.Hex(0x8C7F72)); Nature.Boulder(k, V(1.15f, 0.16f, 0.72f), V(0.36f, 0.30f, 0.32f), 6, 0.33f); k.Use(P.Wood); k.Cylinder(V(0.75f, 0.05f, -0.85f), V(0.95f, 1.05f, -0.70f), 0.035f, 0.03f, 6); k.Use(P.Steel, 0.6f); k.As(Matter.Metal); k.Tube(new[] { V(0.62f, 0.90f, -0.98f), V(0.95f, 1.06f, -0.70f), V(1.20f, 0.92f, -0.42f) }, t => 0.012f + 0.05f * Mathf.Sin(t * Mathf.PI), 5); return Buildings.Done(id, k, 1, 0.02f); }

        /// Ribs, spine and skull of a beast that was larger than a house.
        public static Model Bones(string id) { var k = Buildings.New(0.9f); Color c = P.Hex(0xE6DCC4), old = P.Hex(0xB8A88C); for (int i = 0; i < 6; i++) { float z = -1.6f + i * 0.80f, h = 2.5f - 0.24f * Mathf.Abs(i - 2) - 0.10f * i; for (int s = -1; s <= 1; s += 2) { if (i == 4 && s > 0) continue; k.Use(P.Mix(c, old, Hash(i, s + 2))); k.As(Matter.Skin); k.Tube(new[] { V(s * 0.12f, h * 0.86f, z), V(s * h * 0.42f, h, z + 0.05f), V(s * h * 0.60f, h * 0.55f, z + 0.12f), V(s * h * 0.46f, -0.1f, z + 0.10f) }, t => 0.145f * (1.08f - 0.75f * t), 8); } k.Use(P.Mix(c, old, 0.3f)); k.As(Matter.Skin); using (k.At(V(0, h * 0.86f, z), V(90, 0, 0))) k.Turn(8, 0.10f, -0.30f, 0.20f, -0.20f, 0.13f, 0, 0.20f, 0.20f, 0.10f, 0.30f); using (k.At(V(0, h * 0.86f + 0.12f, z))) k.Turn(4, 0.09f, 0, 0, 0.42f); } Buildings.Skull(k, V(0.25f, 0.62f, -3.0f), 1.55f, 1, -14); for (int i = 0; i < 4; i++) { k.Use(P.Hex(0x8AA04C)); k.As(Matter.Leaf); for (int j = 0; j < 5; j++) Buildings.Leaf(k, Polar(i * 95 + 30, 1.5f), Quaternion.Euler(0, j * 72, 0) * Quaternion.Euler(24, 0, 0), 0.45f, 0.08f, 0.35f); } return Buildings.Done(id, k, 1, 0.03f); }

        public static Model TentOld(string id) { var k = Buildings.New(1.0f); Buildings.Tent(k, V(0, 0, 0.1f), 1.7f, 2.7f, 1, 6, 0.1f); Buildings.Fire1(k, V(0.9f, 0, -2.1f), 0.85f, 1); k.Use(P.Wood); k.As(Matter.Bark); k.Cylinder(V(-0.6f, 0.20f, -2.4f), V(-1.6f, 0.20f, -1.7f), 0.19f, 0.18f, 9, 0.03f); Buildings.Sack(k, V(1.75f, 0, -0.9f), 0.32f, 4); return Buildings.Done(id, k, 1, 0.05f); }

        /// A house at the edge of the Fading: half of it is already glass, its light still burns.
        public static Model GlassHouse(string id)
        {
            var m = Buildings.House(id, false); var k = m.Kit; Color a = P.Hex(0x8FA8BC), b = P.Hex(0xE2F2FA); for (int i = 0; i < k.Pos.Count; i++) { Vector3 p = k.Pos[i]; float t = Mathf.Clamp01((p.x + 0.45f * p.y - 0.6f + 0.9f * Noise(p * 0.9f)) * 1.1f); if (t <= 0) continue; Color c = k.Col[i]; float g = c.r * 0.35f + c.g * 0.5f + c.b * 0.15f; Color n = P.Mix(c, P.Mul(P.Mix(a, b, Mathf.Clamp01(g * 1.4f)), 1.05f), t); n.a = Lerp(c.a, 0.93f, t); k.Col[i] = n; Vector4 e = k.Extra[i]; e.x = Lerp(e.x, 0.95f, t); k.Extra[i] = e; Vector4 q = k.Tex[i]; if (t > 0.5f && q.w > 1.5f) q.w = (int)Matter.Crystal; k.Tex[i] = q; }
            for (int i = 0; i < 12; i++) { float x = 1.0f + 1.9f * Hash(i, 3), z = -2.4f + 4.8f * Hash(i, 4); k.Use(P.Mix(a, b, Hash(i, 5)), 0.95f, 0.08f); k.As(Matter.Crystal); using (k.At(V(x + 0.6f, 0, z), Quaternion.Euler(18 * Hash(i, 6) - 9, i * 40, -24 * Hash(i, 7)))) k.Turn(5, 0.14f, -0.1f, 0.19f, 0.5f, 0.12f, 0.8f, 0, 1.0f + 0.9f * Hash(i, 8)); } return m;
        }

        // ---- the stones for words ----

        /// Standing stone of the campaign map, 1.0 m. The face for the picture looks to -Z.
        public static Model CampaignStone(string id) { var k = Buildings.New(2.4f); Color c = P.Hex(0xB9B0A2); k.Use(c); k.As(Matter.Stone); Mold(k, p => { float a = Sdf.Join(Sdf.Box(p, V(0, 0.44f, 0), Quaternion.identity, V(0.27f, 0.40f, 0.085f), 0.05f), Sdf.Egg(p, V(0, 0.80f, 0), V(0.30f, 0.22f, 0.125f)), 0.06f); a = Mathf.Max(a, -(p.z + 0.112f)); return Sdf.Cut(a, Sdf.Box(p, V(0, 0.55f, -0.125f), Quaternion.identity, V(0.205f, 0.29f, 0.022f), 0.02f), 0.008f) + 0.006f * Noise(p * 9); }, V(-0.38f, -0.03f, -0.17f), V(0.38f, 1.08f, 0.17f), 0.042f, (p, n) => P.Mul(P.Mix(c, Nature.MossGreen, Mathf.Clamp01(n.y * 1.6f - 0.8f + 0.5f * Noise(p * 7))), 0.80f + 0.22f * p.y)); k.Use(P.Hex(0xA39A8C)); k.As(Matter.Stone); k.Box(V(0, 0.045f, 0), V(0.78f, 0.13f, 0.42f), 0.035f); k.Use(P.Hex(0x7E766C)); k.As(Matter.Stone); k.Box(V(0, 0.50f, -0.108f), V(0.40f, 0.56f, 0.022f), 0.006f); k.Use(P.Gold, 0.7f); k.As(Matter.Metal); for (int s = -1; s <= 1; s += 2) { k.Box(V(s * 0.208f, 0.50f, -0.114f), V(0.016f, 0.592f, 0.026f), 0.005f); k.Box(V(0, 0.50f + s * 0.288f, -0.114f), V(0.40f, 0.016f, 0.026f), 0.005f); } k.Keep = 6; Buildings.Sun(k, V(0, 0.90f, -0.122f), 0.082f); k.Keep = 1; return Buildings.Done(id, k, 0.7f, 0); }

        /// Slab under a line of the menu, 0.24 x 0.05 m. Words are put on its -Z side.
        public static Model MenuStone(string id) { var k = Buildings.New(6); Color c = P.Hex(0x6E675F); k.Use(c); k.As(Matter.Stone); k.Box(default, V(0.240f, 0.050f, 0.016f), 0.006f); k.Use(P.Mul(c, 0.72f)); k.As(Matter.Stone); k.Box(V(0, 0, -0.0072f), V(0.214f, 0.036f, 0.004f), 0.0018f); k.Use(P.Gold, 0.7f); k.As(Matter.Metal); for (int s = -1; s <= 1; s += 2) { using (k.At(V(s * 0.1135f, 0, -0.0085f), V(-90, 0, 0))) k.Turn(4, 0.0062f, 0, 0, 0.004f); } return new Model(id, k); }

        // ---- smoke ----

        /// Smoke over a chimney or a fire: thin veils that wind upwards and come apart (CMSmoke.shader), not balls. 3.2 m high, foot at 0. Moves by itself.
        public static Model Smoke(string id, Color low, Color high)
        {
            var k = new Kit { Grain = 0 }; k.Layer = 5; for (int s = 0; s < 3; s++) { const int rows = 14; for (int r = 0; r <= rows; r++) for (int e = -1; e <= 1; e += 2) { float t = (float)r / rows; Color c = P.Mix(low, high, t); k.Use(c); k.Emit = 0; float w = Lerp(0.16f, 0.95f, Mathf.Pow(t, 0.75f)); k.Vert(V(0, 3.2f * t, 0), V(e * w, s * 0.37f + 0.1f, 0), new Color(c.r, c.g, c.b, 1), new Vector2(e * 0.5f + 0.5f, t)); } int first = k.Pos.Count - (rows + 1) * 2; for (int r = 0; r < rows; r++) { int a = first + r * 2; k.Tri(a, a + 2, a + 1); k.Tri(a + 1, a + 2, a + 3); } } return new Model(id, k);
        }
    }
}
