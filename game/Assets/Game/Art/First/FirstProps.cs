// FIRST VERSION of these models, kept as it was. In the game: ArtStore.Create("first." + id). The new version is Props.cs.
// Things of the valley that no rule needs: they make it look lived in. And everything that flies.
using UnityEngine;
using static CM.Art.Num;

namespace CM.Art.First
{
    internal static class Props
    {
        static float R(int a, int b = 0) => Hash(a, b, 23);

        // ---- flying, all to +Z ----

        public static Model Arrow(string id)
        {
            var k = new Kit { Bottom = 0.9f }; k.Use(P.Hex(0xB98A50)); k.Tube(0.014f, 5, V(0, 0, -0.42f), V(0, 0, 0.36f));
            k.Use(P.Steel, 0.8f); using (k.At(V(0, 0, 0.35f), V(90, 0, 0))) k.Turn(4, 0.016f, 0, 0.040f, 0.02f, 0, 0.14f);
            for (int i = 0; i < 3; i++) { k.Use(i == 0 ? P.Red : P.Cream); using (k.At(V(0, 0, -0.33f), V(0, 0, i * 120))) k.Sheet(1, 1, (u, v) => V(0, 0.012f + 0.058f * v, Lerp(-0.13f - 0.05f * v, 0.10f - 0.07f * v, u))); }
            return new Model(id, k);
        }

        public static Model SlingStone(string id) { var k = new Kit { Grain = 8 }; k.Use(P.Hex(0x8F8790)); k.Lump(default, V(0.095f, 0.085f, 0.105f), 1, 0.25f, 7, true); return new Model(id, k); }

        public static Model Meteor(string id)
        {
            var k = new Kit { Grain = 3 };
            var g = Kit.Lines(-0.60f, 0.60f, 0.064f);
            k.Clay(p => p.magnitude - 0.47f + 0.10f * Noise(p * 3.4f) + 0.035f * Noise(p * 8), g, g, g, (p, n) =>
            {   // Dark crust with glowing cracks, white-hot in front.
                float crack = Ease(1 - Mathf.Abs(Noise(p * 4.6f + V(3, 3, 3)) - 0.5f) * 9), front = Ease(p.z * 2.4f - 0.15f), hot = Mathf.Max(crack, front); k.Emit = hot;
                return P.Mix(P.Mix(P.Hex(0x3A2A2E), P.Hex(0xF0561E), Mathf.Clamp01(hot * 1.6f)), P.Hex(0xFFD98A), Mathf.Clamp01(hot * 1.7f - 0.75f));
            });
            k.Emit = 0;
            // Fire that streams back.
            for (int i = 0; i < 3; i++)
            {
                float s = 1 - i * 0.24f; k.Layer = i < 2 ? 3 : 1; k.Use(P.Hex(new uint[] { 0xFF5A1E, 0xFF8A2E, 0xFFD27A }[i]), 0, 0.35f + 0.1f * i);
                int first = k.Uv.Count; using (k.At(V(0, 0, 0.45f * s), V(-90, 0, 0))) k.Turn(new[] { new Vector2(0.001f, 0), new Vector2(0.42f * s, 0.10f), new Vector2(0.62f * s, 0.40f), new Vector2(0.55f * s, 0.95f), new Vector2(0.32f * s, 1.9f * s), new Vector2(0.001f, 3.0f * s) }, 22);
                for (int q = first; q < k.Uv.Count; q++) k.Uv[q] = new Vector2(k.Uv[q].x * 4, k.Uv[q].y);
            }
            k.Layer = 4; k.Use(P.Hex(0xFF7A2A), 0, 0.62f); k.Ball(default, 1.35f, 14, 9);
            return new Model(id, k);
        }

        // ---- in the valley ----

        public static Model Mill(string id)
        {
            // Stone foot, white tower, turned cap. Sails at -Z where the door is.
            var k = Buildings.New(0.6f); Color wall = P.Hex(0xEFE2C6);
            k.Use(Buildings.StoneDark); k.Turn(14, 2.75f, 0, 2.62f, 1.3f, 2.72f, 1.32f, 2.72f, 1.5f, 2.4f, 1.55f); for (int i = 0; i < 22; i++) { float a = i * 137.5f; Vector3 at = Polar(a, 2.70f, 0.2f + 1.0f * R(i)); k.Use(P.Mix(Buildings.Stone, Buildings.StoneDark, R(i, 2))); using (k.At(at, V(0, a, 0))) k.Box(default, V(0.62f, 0.30f, 0.16f), 0.06f); }
            k.Use(wall); k.Turn(14, 2.40f, 1.5f, 2.12f, 3.6f, 1.78f, 6.2f); k.Use(P.Wood); k.Turn(14, 1.85f, 6.15f, 2.02f, 6.2f, 2.02f, 6.42f, 1.8f, 6.46f); for (int i = 0; i < 7; i++) { float a = i * 360f / 7 + 25; k.Beam(Polar(a, 2.42f, 1.5f), Polar(a, 1.81f, 6.2f), 0.16f, 0.14f); }
            k.Use(P.Tile); for (int r = 0; r < 4; r++) { float y = 6.4f + r * 0.52f, a = 2.12f * Mathf.Cos(r * 0.42f), b = 2.12f * Mathf.Cos((r + 1.25f) * 0.42f); k.Paint = P.Mul(P.Tile, 0.92f + 0.10f * (r % 2)); k.Turn(14, a - 0.10f, y - 0.03f, a, y, b, y + 0.62f); } k.Use(P.Gold, 0.5f); using (k.At(V(0, 8.36f, 0))) k.Turn(8, 0.12f, 0, 0.18f, 0.12f, 0.05f, 0.24f, 0.09f, 0.34f, 0, 0.62f);
            Buildings.Door(k, V(0, 0.05f, -2.66f), 1.15f, 2.15f); for (int i = 0; i < 4; i++) { float a = 180 + new[] { 0, 95, -95, 180 }[i], y = i == 0 ? 3.7f : 3.0f; Buildings.Window(k, Polar(a, Lerp(2.40f, 1.78f, (y + 0.4f - 1.5f) / 4.7f) + 0.03f, y), a + 180, 0.65f, 0.8f, false); }
            for (int i = 0; i < 4; i++) Buildings.Sack(k, V(1.35f + 0.55f * (i % 2), 0, -2.75f - 0.35f * (i / 2)), 0.30f, i); k.Use(P.WoodDark); k.Cylinder(V(0, 6.75f, -1.2f), V(0, 6.75f, -2.52f), 0.17f, 0.15f, 8);
            k.Darken(1, true, 44, 0.42f);
            var m = new Model(id, k); var s = Buildings.New(0.8f); s.Use(P.WoodDark); s.Cylinder(V(0, 0, 0.12f), V(0, 0, -0.22f), 0.26f, 0.22f, 8); s.Use(P.Gold, 0.6f); s.Ball(V(0, 0, -0.24f), 0.12f, 8, 4);
            for (int i = 0; i < 4; i++) using (s.At(default, V(0, 0, i * 90)))
            {
                s.Use(P.Wood); s.Beam(V(0, 0, 0), V(0, 4.25f, 0), 0.13f, 0.11f); for (int b = 0; b < 6; b++) s.Beam(V(-0.10f, 1.15f + b * 0.60f, 0.02f), V(0.92f, 1.15f + b * 0.60f, 0.10f), 0.055f, 0.05f); s.Beam(V(0.90f, 1.10f, 0.10f), V(0.90f, 4.20f, 0.10f), 0.06f, 0.05f);
                s.Use(P.Hex(i % 2 == 0 ? 0xF3E8D0u : 0xC8463Au)); s.Sheet(3, 6, (u, v) => V(Lerp(0.05f, 0.88f, u), Lerp(1.18f, 4.12f, v), -0.03f + 0.10f * u - 0.10f * Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI)));
            }
            s.Darken(0.4f, false, 40, 0.6f); m.Add(new Model("sails", s), V(0, 6.75f, -2.45f));
            return m;
        }

        public static Model Washing(string id)
        {
            var k = Buildings.New(1.2f); k.Use(P.Wood); for (int s = -1; s <= 1; s += 2) { k.Tube(0.065f, 0.050f, 6, V(s * 2.05f, 0, 0), V(s * 2.0f, 2.15f, 0)); k.Beam(V(s * 2.0f, 1.98f, -0.30f), V(s * 2.0f, 1.98f, 0.30f), 0.07f, 0.07f); k.Beam(V(s * 2.42f, 0.02f, 0), V(s * 2.04f, 1.05f, 0), 0.06f, 0.06f); }
            uint[] cloth = { 0xF4EFE6, 0xC8463A, 0x6E8FC0, 0xF4EFE6, 0xE8C050, 0x8FB46A };
            for (int line = 0; line < 2; line++)
            {
                float z = line == 0 ? -0.26f : 0.26f; float Y(float x) => 1.99f - 0.13f * (1 - x * x / 4); k.Use(P.Cream); var rope = new Vector3[9]; for (int i = 0; i < 9; i++) { float x = -2 + i * 0.5f; rope[i] = V(x, Y(x), z); } k.Tube(rope, t => 0.013f, 4);
                float at = -1.72f; for (int i = 0; i < 5; i++)
                {
                    float w = 0.38f + 0.34f * R(i, line), h = 0.55f + 0.55f * R(i, line + 3), x0 = at; if (x0 + w > 1.75f) break; Color c = P.Hex(cloth[(i * 2 + line * 3) % 6]); k.Use(c); k.Bend = p => Mathf.Clamp01((1.9f - p.y) / 1.1f) * 0.55f;
                    k.Sheet(5, 5, (u, v) => { float x = x0 + w * u; return V(x, Y(x) - h * (1 - v), z + 0.045f * Mathf.Sin(u * 8 + i) * (1 - v)); }, true, (u, v) => P.Mul(c, v < 0.25f && i % 2 == 0 ? 0.78f : 0.95f)); k.Bend = null;
                    k.Use(P.WoodLight); for (int e = 0; e < 2; e++) { float x = x0 + w * (e == 0 ? 0.12f : 0.88f); k.Box(V(x, Y(x), z), V(0.035f, 0.11f, 0.045f)); } at += w + 0.10f;
                }
            }
            k.Use(P.WoodLight); using (k.At(V(-0.6f, 0, -0.85f))) { k.Turn(10, 0.20f, 0, 0.30f, 0.28f, 0.27f, 0.28f, 0.22f, 0.12f, 0, 0.12f); k.Use(P.White); k.Lump(V(0, 0.22f, 0), V(0.22f, 0.12f, 0.20f), 1, 0.4f, 3); k.Use(P.Hex(0x6E8FC0)); k.Lump(V(0.08f, 0.27f, 0.05f), V(0.13f, 0.09f, 0.12f), 1, 0.4f, 5); }
            return Buildings.Done(id, k);
        }

        public static Model Fence(string id) { var k = Buildings.New(1); Buildings.Fence(k, V(-3, 0, 0), V(3, 0, 0), 5, 1.05f); return Buildings.Done(id, k); }

        public static Model Cart(string id)
        {
            var k = Buildings.New(1.1f); k.Use(P.Wood); k.Box(V(0, 0.82f, 0), V(1.30f, 0.10f, 2.30f), 0.03f); for (int s = -1; s <= 1; s += 2) { k.Use(P.Wood); for (int b = 0; b < 2; b++) k.Box(V(s * 0.68f, 1.02f + b * 0.22f, 0), V(0.06f, 0.17f, 2.34f), 0.02f); k.Use(P.WoodDark); for (int p = -1; p <= 1; p++) k.Box(V(s * 0.73f, 1.10f, p * 0.95f), V(0.06f, 0.52f, 0.09f), 0.015f); k.Use(P.Wood); k.Beam(V(s * 0.45f, 0.76f, 1.0f), V(s * 0.36f, 0.30f, 2.75f), 0.10f, 0.10f, 0.02f); }
            k.Use(P.Wood); for (int b = 0; b < 2; b++) k.Box(V(0, 1.02f + b * 0.22f, -1.14f), V(1.30f, 0.17f, 0.06f), 0.02f); k.Use(P.WoodDark); k.Cylinder(V(-0.92f, 0.58f, -0.25f), V(0.92f, 0.58f, -0.25f), 0.06f, 0.06f, 6);
            for (int s = -1; s <= 1; s += 2) using (k.At(V(s * 0.86f, 0.58f, -0.25f), V(0, 0, 90))) { k.Use(P.Hex(0x5E3A24)); k.Turn(16, 0.47f, -0.05f, 0.58f, -0.05f, 0.58f, 0.05f, 0.47f, 0.05f, 0.47f, -0.05f); k.Use(P.WoodLight); for (int i = 0; i < 4; i++) k.Beam(Polar(i * 45, -0.50f), Polar(i * 45, 0.50f), 0.07f, 0.06f); k.Use(P.SteelDark, 0.4f); k.Cylinder(V(0, -0.09f, 0), V(0, 0.09f, 0), 0.10f, 0.10f, 8); }
            k.Use(P.Hex(0xE0B04A)); k.Lump(V(0, 1.22f, -0.10f), V(0.62f, 0.52f, 1.02f), 2, 0.30f, 11, false, 2.6f); k.Use(P.Hex(0xF2CE72)); k.Lump(V(0.12f, 1.55f, -0.35f), V(0.42f, 0.32f, 0.55f), 1, 0.35f, 14, false, 2.6f);
            k.Use(P.Wood); k.Tube(0.026f, 5, V(0.38f, 1.2f, 0.55f), V(0.55f, 2.35f, 0.95f)); k.Use(P.Steel, 0.6f); for (int i = -1; i <= 1; i++) k.Tube(0.014f, 0.008f, 4, V(0.55f, 2.33f, 0.95f), V(0.55f + i * 0.09f, 2.45f, 0.98f), V(0.57f + i * 0.08f, 2.68f, 1.02f));
            return Buildings.Done(id, k);
        }

        public static Model Well(string id)
        {
            var k = Buildings.New(1.1f); k.Use(P.Hex(0x4E4848)); k.Turn(14, 0.98f, 0, 0.98f, 0.70f, 0.72f, 0.70f, 0.72f, 0.12f); for (int r = 0; r < 3; r++) for (int i = 0; i < 11; i++) { float a = (i + r * 0.5f) * 360f / 11; k.Use(P.Mix(Buildings.Stone, Buildings.StoneDark, R(i, r))); using (k.At(Polar(a, 0.94f, 0.13f + r * 0.255f), V(0, a, 0))) k.Box(default, V(0.52f, 0.235f, 0.30f), 0.06f); }
            k.Use(P.Hex(0x5FA8C8), 0.9f); k.Turn(14, 0.74f, 0.42f, 0, 0.42f); k.Use(P.Wood); for (int s = -1; s <= 1; s += 2) k.Box(V(s * 0.95f, 1.42f, 0), V(0.16f, 1.85f, 0.16f), 0.03f); k.Use(P.WoodDark); k.Cylinder(V(-1.05f, 1.72f, 0), V(1.12f, 1.72f, 0), 0.085f, 0.085f, 8); k.Tube(0.025f, 5, V(1.12f, 1.72f, 0), V(1.20f, 1.72f, 0), V(1.20f, 1.48f, 0.05f), V(1.36f, 1.48f, 0.05f)); k.Use(P.Cream); for (int i = 0; i < 5; i++) k.Turn2(V(0.05f, 1.72f, 0), i); k.Tube(0.018f, 4, V(0.05f, 1.66f, -0.09f), V(0.05f, 1.02f, -0.09f));
            using (k.At(V(0.05f, 0.76f, -0.09f))) { k.Use(P.WoodLight); k.Turn(9, 0.12f, 0, 0.165f, 0.26f, 0.14f, 0.26f, 0.12f, 0.20f, 0, 0.20f); k.Use(P.SteelDark, 0.4f); k.Turn(9, 0.147f, 0.10f, 0.156f, 0.13f); }
            Buildings.Gable(k, 2.35f, 1.7f, 2.25f, 0.75f, 0.22f, true, 3, 6, 3); return Buildings.Done(id, k);
        }

        // One winding of the rope.
        static void Turn2(this Kit k, Vector3 at, int i) { using (k.At(at + V((i - 2) * 0.05f, 0, 0), V(0, 0, 90))) k.Turn(8, 0.083f, -0.024f, 0.106f, 0, 0.083f, 0.024f); }

        public static Model Campfire(string id)
        {
            var k = Buildings.New(1.4f); k.Use(P.Hex(0x3A3032)); k.Turn(14, 0.62f, 0, 0.55f, 0.04f, 0, 0.06f); for (int i = 0; i < 9; i++) { k.Use(P.Mix(Buildings.Stone, Buildings.StoneDark, R(i, 5))); k.Lump(Polar(i * 40, 0.62f, 0.07f), V(0.17f, 0.13f, 0.14f), 0, 0.3f, i, true); }
            for (int i = 0; i < 5; i++) { k.Use(P.WoodDark); Vector3 a = Polar(i * 72, 0.46f, 0.06f), b = Polar(i * 72 + 170, 0.07f, 0.42f); k.Tube(0.068f, 0.052f, 6, a, b); k.Use(P.Hex(0xFF7A2A), 0, 0.9f); k.Lump(Vector3.Lerp(a, b, 0.72f) + V(0, 0.02f, 0), V(0.06f, 0.045f, 0.06f), 0, 0.3f, i); }
            k.Use(P.Wood); for (int s = -1; s <= 1; s += 2) using (k.At(V(s * 1.35f, 0.20f, 0.25f), V(0, 12 * s, 0))) { k.Cylinder(V(0, 0, -0.55f), V(0, 0, 0.55f), 0.20f, 0.19f, 8); k.Use(P.WoodLight); k.Cylinder(V(0, 0, -0.565f), V(0, 0, -0.55f), 0.165f, 0.165f, 8); k.Use(P.Wood); }
            var m = Buildings.Done(id, k); m.Add(new Model("flame", Fire.Flame(0.95f, 0.26f)) { After = go => Fire.Burn(go, 1, false) }, V(0, 0.10f, 0)); return m;
        }
    }
}
