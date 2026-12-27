// FIRST VERSION of these models, kept as it was. In the game: ArtStore.Create("first." + id). The new version is Nature.cs.
// Trees, rocks, animals, clouds. At most 400 triangles each, because the valley has hundreds of them.
using UnityEngine;
using static CM.Art.Num;

namespace CM.Art.First
{
    internal static class Nature
    {
        static Model Done(string id, Kit k, float shade = 0.9f, bool ground = true) { k.Darken(shade, ground, 26, 0.45f); return new Model(id, k); }

        // Leaves in big soft lumps: dark and cool below, warm and light on top.
        static void Leaves(Kit k, Vector3 at, Vector3 r, int seed, Color low, Color high, int detail = 1)
        {
            int first = k.Pos.Count;
            k.Use(Color.white); k.Bend = p => Mathf.Max(0, p.y - 1.2f) * 0.045f; k.Lump(at, r, detail, 0.26f, seed, false, 2.1f); k.Bend = null;
            for (int i = first; i < k.Pos.Count; i++)
            {
                float t = Mathf.Clamp01((k.Pos[i].y - at.y) / r.y * 0.5f + 0.5f + 0.18f * Noise(k.Pos[i] * 1.7f));
                Color c = P.Mix(low, high, t * t * (3 - 2 * t)); c.a = 1; k.Col[i] = c;
            }
        }

        static void Trunk(Kit k, float h, float r, Color c, int seed)
        {
            k.Use(c);
            float a = Hash(seed) * 6.28f, lean = 0.12f * h;
            k.Tube(new[] { V(0, -0.15f, 0), V(0, 0.18f, 0), V(Mathf.Sin(a) * lean * 0.4f, h * 0.5f, Mathf.Cos(a) * lean * 0.4f), V(Mathf.Sin(a) * lean, h, Mathf.Cos(a) * lean) }, t => r * (t < 0.1f ? 1.9f : Lerp(1.15f, 0.7f, t)), 6, t => P.Mul(c, 0.75f + 0.4f * t), 1, default, false);
            for (int i = 0; i < 3; i++) { Vector3 o = Polar(i * 120 + seed * 40, 1); k.Tube(new[] { o * r * 0.6f + V(0, 0.28f, 0), o * r * 2.4f + V(0, -0.05f, 0) }, t => r * 0.55f * (1.1f - t * 0.6f), 4, null, 1, default, false); }
        }

        public static Model TreeA(string id)
        {
            // Broad old tree: three crowns.
            var k = new Kit { Grain = 1.4f };
            Trunk(k, 1.9f, 0.30f, P.Hex(0x7A5236), 1);
            Color lo = P.Hex(0x2B6240), hi = P.Hex(0x93BE50);
            Leaves(k, V(0.15f, 2.85f, 0.05f), V(1.50f, 1.05f, 1.40f), 1, lo, hi);
            Leaves(k, V(-1.10f, 2.45f, -0.45f), V(0.90f, 0.72f, 0.85f), 2, lo, P.Hex(0x7DAE48));
            Leaves(k, V(0.95f, 2.50f, 0.75f), V(0.85f, 0.68f, 0.80f), 4, lo, P.Hex(0x86B54A));
            Leaves(k, V(-0.10f, 3.75f, -0.20f), V(0.95f, 0.72f, 0.90f), 3, P.Hex(0x4B8442), P.Hex(0xAED05C));
            return Done(id, k);
        }

        public static Model TreeB(string id)
        {
            // Slim birch-like tree with a pale trunk and yellow-green leaves.
            var k = new Kit { Grain = 1.4f };
            Trunk(k, 2.6f, 0.18f, P.Hex(0xD9CBB2), 2);
            k.Use(P.Hex(0x4A3A34)); for (int i = 0; i < 4; i++) using (k.At(V(0.02f, 0.7f + i * 0.5f, 0), V(0, i * 110, 0))) k.Box(V(0, 0, -0.155f), V(0.12f, 0.05f, 0.03f));
            Color lo = P.Hex(0x3F7A3C), hi = P.Hex(0xA9C44E);
            Leaves(k, V(0.20f, 3.05f, 0.10f), V(1.05f, 1.15f, 1.05f), 5, lo, hi);
            Leaves(k, V(0.15f, 4.20f, 0.25f), V(0.78f, 0.90f, 0.78f), 6, P.Hex(0x5F9440), P.Hex(0xC3D160));
            Leaves(k, V(-0.60f, 2.40f, -0.35f), V(0.62f, 0.55f, 0.62f), 7, lo, hi);
            Leaves(k, V(0.80f, 2.35f, 0.55f), V(0.55f, 0.48f, 0.55f), 8, lo, hi);
            return Done(id, k);
        }

        public static Model Pine(string id)
        {
            var k = new Kit { Grain = 1.4f };
            Trunk(k, 1.4f, 0.20f, P.Hex(0x5E3E2C), 3);
            k.Bend = p => Mathf.Max(0, p.y - 1.2f) * 0.03f;
            for (int i = 0; i < 4; i++)
            {
                float y = 0.95f + i * 1.12f, r = 1.55f - i * 0.36f, h = 1.75f - i * 0.12f;
                Color c = P.Mix(P.Hex(0x1F5148), P.Hex(0x4E9366), i / 3f);
                using (k.At(V(0, y, 0), V((i % 2 - 0.5f) * 5, i * 37, 0)))
                    k.Sheet(9, 2, (u, v) => { float zig = 1 + (v < 0.2f ? 0.20f * ((int)(u * 9 + 0.5f) % 2 * 2 - 1) * (u > 0.99f || u < 0.01f ? 0 : 1) : 0); return Polar(-360 * u, r * zig * Lerp(1, 0.02f, Mathf.Pow(v, 0.85f)), v * h - (v < 0.2f ? 0.10f : 0)); }, false, (u, v) => P.Mul(P.Mix(c, P.Hex(0xA9D178), v < 0.2f ? 0.38f : 0), 0.72f + 0.45f * v));
                k.Use(P.Hex(0x16382F)); using (k.At(V(0, y + 0.02f, 0))) k.Turn(8, 0, 0.35f, r * 0.8f, 0.05f);      // dark underside
                
            }
            k.Bend = null;
            return Done(id, k, 0.7f);
        }

        public static Model Bush(string id)
        {
            var k = new Kit { Grain = 2 };
            k.Bend = null;
            Color lo = P.Hex(0x2E6238), hi = P.Hex(0x7FAE48);
            Leaves(k, V(0, 0.55f, 0), V(0.95f, 0.70f, 0.85f), 11, lo, hi); Leaves(k, V(0.60f, 0.40f, 0.35f), V(0.55f, 0.48f, 0.55f), 12, lo, hi);
            for (int i = 0; i < 9; i++)
            {
                // On the skin of the bush, more at the top.
                float up = 0.15f + 0.75f * Hash(i, 3); Vector3 o = Polar(i * 137, Mathf.Sqrt(1 - up * up), up);
                k.Use(i % 3 == 0 ? P.Hex(0xF04A62) : P.Hex(0xC72645), 0.7f); k.Lump(V(o.x * 0.98f, 0.55f + o.y * 0.74f, o.z * 0.88f), Vector3.one * 0.165f, 0, 0, 1);
            }
            return Done(id, k);
        }

        public static Model GoldRock(string id)
        {
            var k = new Kit { Grain = 1.6f };
            k.Use(P.Hex(0x7F776F)); k.Lump(V(0, 0.42f, 0), V(1.15f, 0.85f, 1.0f), 1, 0.30f, 21, true, 1.8f, 0.55f);
            k.Use(P.Hex(0x6A625F)); k.Lump(V(0.85f, 0.25f, -0.45f), V(0.60f, 0.48f, 0.55f), 0, 0.25f, 22, true); k.Lump(V(-0.80f, 0.22f, 0.55f), V(0.55f, 0.42f, 0.50f), 0, 0.25f, 23, true);
            for (int i = 0; i < 9; i++)
            {
                float v = Hash(i, 24), up = 0.30f + 0.65f * Hash(i, 25); Vector3 o = Polar(i * 137 + 20, Mathf.Sqrt(1 - up * up), up);
                k.Use(P.Mix(P.Gold, P.Hex(0xFFE28A), v), 0.95f);
                using (k.At(V(o.x * 1.05f, 0.42f + o.y * 0.78f, o.z * 0.92f), Quaternion.FromToRotation(Vector3.up, o + V(0, 0.35f, 0)))) k.Turn(5, 0.13f, -0.15f, 0.24f, 0.12f, 0.17f, 0.34f, 0, 0.48f + 0.12f * v);
            }
            return Done(id, k);
        }

        public static Model Rock(string id)
        {
            var k = new Kit { Grain = 1.4f };
            k.Use(P.Rock); k.Lump(V(0, 0.42f, 0), V(1.0f, 0.80f, 0.85f), 1, 0.30f, 31, true, 1.7f, 0.6f);
            k.Use(P.Hex(0x7A746E)); k.Lump(V(0.80f, 0.18f, 0.35f), V(0.45f, 0.36f, 0.42f), 0, 0.2f, 32, true);
            k.Use(P.Hex(0x7FA050)); k.Lump(V(-0.10f, 0.98f, 0.0f), V(0.60f, 0.14f, 0.50f), 1, 0.35f, 33, false, 2.4f);
            return Done(id, k);
        }

        /// Uses the parts of an animal in CMUnitPose.hlsl, so SetUnitAnimation makes it walk and kick.
        public static Model Sheep(string id)
        {
            var k = new Kit { Grain = 3, Unit = true };
            void Part(int part, Vector3 own) { k.JA = new Vector4(0, 0, 0, 0.5f); k.JB = new Vector4(own.x, own.y, own.z, part); }
            Part(13, default);
            k.Use(P.Hex(0xF3ECDD)); k.Lump(V(0, 0.62f, -0.05f), V(0.36f, 0.33f, 0.47f), 1, 0.20f, 41, false, 3.2f);
            Vector3 neck = V(0, 0.74f, 0.34f); Color face = P.Hex(0x4A3E44);
            Part(20, neck); k.Lump(V(0, 0.90f, 0.40f), V(0.17f, 0.13f, 0.15f), 0, 0.2f, 42);
            k.Use(face); k.Ball(V(0, 0.78f, 0.52f), V(0.135f, 0.155f, 0.21f), 8, 5);
            for (int s = -1; s <= 1; s += 2)
            {
                using (k.At(V(s * 0.14f, 0.84f, 0.42f), V(0, 0, -s * 105))) k.Turn(4, 0.05f, 0, 0.06f, 0.08f, 0, 0.17f);
                k.Use(P.White); k.Ball(V(s * 0.085f, 0.83f, 0.655f), 0.035f, 5, 3); k.Use(P.Black); k.Ball(V(s * 0.09f, 0.83f, 0.685f), 0.018f, 4, 3); k.Use(face);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                k.Use(face); int side = s < 0 ? 0 : 1;
                Part(14 + side, V(s * 0.18f, 0.45f, 0.22f)); k.Cylinder(V(s * 0.18f, 0, 0.24f), V(s * 0.18f, 0.48f, 0.22f), 0.055f, 0.06f, 5);
                Part(18 + side, V(s * 0.18f, 0.45f, -0.30f)); k.Cylinder(V(s * 0.18f, 0, -0.32f), V(s * 0.18f, 0.48f, -0.30f), 0.055f, 0.06f, 5);
            }
            return Done(id, k);
        }

        /// Wings are child objects "wing.l" and "wing.r": CM.World may turn them round Z. Without that the bird sails.
        public static Model Bird(string id)
        {
            var k = new Kit(); Color c = P.Hex(0xE9E4DC), dark = P.Hex(0x5B6478);
            k.Use(c); k.Tube(new[] { V(0, 0, -0.42f), V(0, 0.02f, -0.10f), V(0, 0.03f, 0.16f), V(0, 0.06f, 0.34f), V(0, 0.05f, 0.44f) }, t => 0.025f + 0.115f * Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.8f)) + (t > 0.7f ? 0.02f : 0), 7);
            k.Use(P.Hex(0xF0A030)); using (k.At(V(0, 0.05f, 0.44f), V(90, 0, 0))) k.Turn(4, 0.035f, 0, 0, 0.12f);
            k.Use(dark); k.Sheet(2, 1, (u, v) => V((u - 0.5f) * Lerp(0.30f, 0.10f, v), 0.01f, Lerp(-0.64f, -0.36f, v)));
            var m = Done(id, k, 0.4f, false);
            for (int s = -1; s <= 1; s += 2)
            {
                var w = new Kit(); int side = s;
                w.Use(c); w.Sheet(4, 2, (u, v) => V(side * (side > 0 ? u : 1 - u) * 0.82f, 0.13f * Mathf.Sin((side > 0 ? u : 1 - u) * 2.2f), Lerp(-0.17f, 0.13f, v) * (1 - 0.72f * Mathf.Pow(side > 0 ? u : 1 - u, 2)) - 0.12f * (side > 0 ? u : 1 - u)), true, (u, v) => P.Mix(c, dark, (side > 0 ? u : 1 - u) > 0.7f || v < 0.2f ? 0.75f : 0));
                m.Add(new Model(s < 0 ? "wing.l" : "wing.r", w), V(s * 0.05f, 0.05f, 0.06f));
            }
            return m;
        }

        public static Model Cloud(string id)
        {
            // About 24 m long. Light above, blue shade below, so it also looks right from above.
            var k = new Kit { Bottom = 0.72f, Top = 1.05f };
            k.Use(P.Hex(0xF4F1F2));
            k.Lump(V(0, 0, 0), V(8.0f, 3.4f, 5.2f), 1, 0.22f, 51, false, 1.6f, 0.45f); k.Lump(V(-7.0f, -0.6f, 0.8f), V(5.2f, 2.2f, 3.8f), 1, 0.24f, 52, false, 1.7f, 0.42f);
            k.Lump(V(6.8f, -0.5f, -0.6f), V(5.6f, 2.5f, 4.0f), 1, 0.24f, 53, false, 1.6f, 0.45f); k.Lump(V(1.6f, 2.2f, 0.4f), V(4.6f, 2.8f, 3.6f), 1, 0.22f, 54, false, 1.6f);
            for (int i = 0; i < k.Col.Count; i++) { float t = Mathf.Clamp01(k.Nor[i].y * 0.5f + 0.5f); Color c = P.Mix(P.Hex(0xA9B4D8), P.Hex(0xFFF8EE), t); c.a = 0.62f; k.Col[i] = c; }     // shines a little: light goes through
            return new Model(id, k);
        }

        // ---- more, not in the list of the design ----

        public static Model Stump(string id)
        {
            var k = new Kit { Grain = 2 }; k.Use(P.Hex(0x7A5236)); k.Turn(8, 0.46f, -0.05f, 0.32f, 0.12f, 0.28f, 0.42f); k.Use(P.Hex(0xDDB57C)); k.Turn(8, 0.28f, 0.42f, 0.16f, 0.45f, 0, 0.44f);
            k.Use(P.Hex(0xB98850)); k.Turn(8, 0.19f, 0.442f, 0.15f, 0.452f); return Done(id, k);
        }

        public static Model Log(string id)
        {
            var k = new Kit { Grain = 2 }; k.Use(P.Hex(0x7A5236)); k.Tube(new[] { V(0, 0.22f, -1.4f), V(0.04f, 0.24f, 0), V(0, 0.20f, 1.4f) }, t => 0.22f - 0.05f * t, 7, null, 1, default, false);
            k.Use(P.Hex(0xDDB57C)); using (k.At(V(0, 0.22f, -1.4f), V(-90, 0, 0))) k.Turn(7, 0.215f, 0, 0, 0.02f); using (k.At(V(0, 0.20f, 1.4f), V(90, 0, 0))) k.Turn(7, 0.165f, 0, 0, 0.02f);
            k.Use(P.Hex(0x7A5236)); k.Cylinder(V(0.1f, 0.3f, 0.4f), V(0.38f, 0.55f, 0.55f), 0.06f, 0.035f, 5); return Done(id, k);
        }

        public static Model GrassTuft(string id, int kind)
        {
            var k = new Kit { Bottom = 0.45f, Top = 1.1f }; k.Bend = p => Mathf.Max(0, p.y) * 0.5f;
            int n = kind == 2 ? 7 : 6;
            for (int i = 0; i < n; i++)
            {
                float v = Hash(i, kind, 80), h = kind == 2 ? 1.1f + 0.7f * v : 0.35f + 0.25f * v; Color c = kind == 2 ? P.Hex(0x7E9A48) : P.Mix(P.Grass, P.Hex(0xA9C65A), v);
                using (k.At(Polar(i * 137, 0.10f + 0.16f * v), V(0, i * 137, 0)))
                    k.Sheet(1, 2, (a, b) => V((a - 0.5f) * 0.085f * (1.05f - b), h * b, 0.28f * h * b * b), true, (a, b) => P.Mul(c, 0.55f + 0.6f * b));
                if (kind == 1 && i < 5) { Color f = i % 3 == 0 ? P.Hex(0xF2D34E) : i % 3 == 1 ? P.Hex(0xEDEBF2) : P.Hex(0xC97BD8); Vector3 at = Polar(i * 137, 0.26f + 0.2f * v, 0.36f + 0.2f * v); k.Use(P.Grass); k.Beam(V(at.x, 0, at.z), at, 0.018f, 0.018f); k.Use(f); using (k.At(at)) k.Turn(5, 0, -0.03f, 0.085f, 0.02f, 0.03f, 0.035f, 0, 0.06f); }
                if (kind == 2 && i % 2 == 0) { k.Use(P.Hex(0x7A4A2B)); using (k.At(Polar(i * 137, 0.10f + 0.16f * v) + Polar(i * 137, 0.28f * h, h - 0.05f))) k.Turn(5, 0, -0.02f, 0.045f, 0.02f, 0.045f, 0.24f, 0, 0.30f); }
            }
            return new Model(id, k);
        }
    }
}
