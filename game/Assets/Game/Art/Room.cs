// The bedroom of the hero: small, dark, full of things that can be touched. The desk stands at +Z, the door is at -Z.
using UnityEngine;
using static CM.Art.Num;

namespace CM.Art
{
    internal static class Room
    {
        const float W = 1.6f, D = 1.8f, H = 2.5f;                    // half width, half depth, height
        const float WinX = -0.86f, WinY = 1.48f, WinW = 0.96f, WinH = 1.02f;
        static readonly Color Wall = P.Hex(0x767A9C), WallDark = P.Hex(0x5D618A), Trim = P.Hex(0xC9BFB0), Plastic = P.Hex(0x33323E), PlasticLight = P.Hex(0x55546A), Paper = P.Hex(0xEFE6D2);

        static Kit New(float grain = 5) => new Kit { Grain = grain, Indoors = true, Relief = 0.30f };
        static Model Done(string id, Kit k, float shade = 1, bool ground = true) { k.Darken(shade, ground, 40, 0.42f); return new Model(id, k); }
        static float R(int a, int b = 0) => Hash(a, b, 7);

        // Soft shade painted on walls, floor and ceiling. The other parts get theirs from Kit.Darken.
        static float Shade(Vector3 p)
        {
            float s = 1;
            void Corner(float far, float reach, float deep) => s *= 1 - deep * Mathf.Pow(Mathf.Clamp01(1 - far / reach), 1.6f);
            bool floor = p.y < 0.01f, ceiling = p.y > H - 0.01f;
            if (!floor) Corner(p.y, 0.55f, 0.40f);
            if (!ceiling) Corner(H - p.y, 0.40f, 0.30f);
            if (Mathf.Abs(p.x) < W - 0.01f) Corner(W - Mathf.Abs(p.x), 0.45f, 0.36f);
            if (Mathf.Abs(p.z) < D - 0.01f) Corner(D - Mathf.Abs(p.z), 0.45f, 0.36f);
            // Under and behind the furniture: middle, half size, strength.
            void Under(float x, float z, float hx, float hz, float top, float deep)
            {
                float dx = Mathf.Max(0, Mathf.Abs(p.x - x) - hx), dz = Mathf.Max(0, Mathf.Abs(p.z - z) - hz), dy = Mathf.Max(0, p.y - top);
                s *= 1 - deep * (1 - Ease((float)System.Math.Sqrt(dx * dx + dz * dz + dy * dy) / 0.30f));
            }
            Under(-1.10f, -0.74f, 0.40f, 0.90f, 0.40f, 0.62f); Under(0.45f, 1.55f, 0.60f, 0.22f, 0.60f, 0.42f); Under(1.44f, 0.36f, 0.10f, 0.40f, 1.75f, 0.62f); Under(1.20f, -1.55f, 0.20f, 0.18f, 0.80f, 0.62f); Under(0.45f, 0.66f, 0.10f, 0.10f, 0.2f, 0.35f);
            return s;
        }

        // Part of a wall, seen from the room. Wallpaper with soft stripes. place = turns the wall into the room.
        static void WallPart(Kit k, Quaternion turn, Vector3 at, float x0, float x1, float y0, float y1)
        {
            int nx = Mathf.Max(1, Mathf.CeilToInt((x1 - x0) / 0.15f)), ny = Mathf.Max(1, Mathf.CeilToInt((y1 - y0) / 0.16f));
            using (k.At(at, turn)) k.Sheet(nx, ny, (u, v) => V(Lerp(x0, x1, u), Lerp(y0, y1, v), 0), false, (u, v) =>
            {
                Vector3 p = V(Lerp(x0, x1, u), Lerp(y0, y1, v), 0);
                int stripe = Mathf.FloorToInt(p.x / 0.30f + 100.5f) & 1;
                return P.Mul(P.Mix(Wall, WallDark, stripe * 0.6f), Shade(at + turn * p));
            });
        }

        // Walls, floor and ceiling.
        static void Rooms(Kit k)
        {
            for (int i = 0; i < 12; i++)
            {
                float x = -W + (i + 0.5f) * 2 * W / 12, cut = Lerp(-0.9f, 0.9f, R(i, 1));
                for (int part = 0; part < 2; part++)
                {
                    float z0 = part == 0 ? -D : cut, z1 = part == 0 ? cut : D;
                    Color c = P.Mul(P.Mix(P.Hex(0x8A5C3C), P.Hex(0x6B4430), R(i, 2 + part)), 1.05f); int n = Mathf.Max(2, Mathf.CeilToInt((z1 - z0) / 0.15f));
                    k.Sheet(1, n, (u, v) => V(x + (u - 0.5f) * (2 * W / 12 - 0.008f), 0, Lerp(z0, z1, v)), false, (u, v) => P.Mul(c, Shade(V(x + (u - 0.5f) * 0.26f, 0, Lerp(z0, z1, v)))));
                }
            }
            k.Use(P.Black); k.Sheet(1, 1, (u, v) => V((u - 0.5f) * 2 * W, -0.006f, (v - 0.5f) * 2 * D), false);
            float l = WinX - WinW / 2, r = WinX + WinW / 2, b = WinY - WinH / 2, t = WinY + WinH / 2;
            Quaternion q = Quaternion.identity; Vector3 at = V(0, 0, D);
            WallPart(k, q, at, -W, l, 0, H); WallPart(k, q, at, r, W, 0, H); WallPart(k, q, at, l, r, 0, b); WallPart(k, q, at, l, r, t, H);
            WallPart(k, Quaternion.Euler(0, 90, 0), V(W, 0, 0), -D, D, 0, H); WallPart(k, Quaternion.Euler(0, -90, 0), V(-W, 0, 0), -D, D, 0, H); WallPart(k, Quaternion.Euler(0, 180, 0), V(0, 0, -D), -W, W, 0, H);
            k.Sheet(16, 18, (u, v) => V((u - 0.5f) * 2 * W, H, (0.5f - v) * 2 * D), false, (u, v) => P.Mul(P.Hex(0x9391AC), Shade(V((u - 0.5f) * 2 * W, H, (0.5f - v) * 2 * D))));
        }

        public static Model Shell(string id)
        {
            var k = New(4);
            using (k.At(V(0, 0, D)))
            {
                // Depth of the window hole.
                float l = WinX - WinW / 2, r = WinX + WinW / 2, b = WinY - WinH / 2, t = WinY + WinH / 2;
                k.Use(Trim); k.Box(V(l, WinY, 0.07f), V(0.02f, WinH, 0.16f)); k.Box(V(r, WinY, 0.07f), V(0.02f, WinH, 0.16f)); k.Box(V(WinX, t, 0.07f), V(WinW, 0.02f, 0.16f)); k.Box(V(WinX, b, 0.05f), V(WinW, 0.02f, 0.2f));
            }
            // Skirting and a moulding under the ceiling.
            k.Use(Trim);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(V(s * (W - 0.012f), 0.055f, 0), V(0.024f, 0.11f, 2 * D), 0.008f); k.Box(V(0, 0.055f, D - 0.012f), V(2 * W, 0.11f, 0.024f), 0.008f);
                k.Box(V(s * (W - 0.02f), H - 0.03f, 0), V(0.05f, 0.06f, 2 * D), 0.015f); k.Box(V(0, H - 0.03f, s * (D - 0.02f)), V(2 * W, 0.06f, 0.05f), 0.015f);
            }
            k.Box(V(-0.90f, 0.055f, -D + 0.012f), V(1.4f, 0.11f, 0.024f), 0.008f); k.Box(V(1.2f, 0.055f, -D + 0.012f), V(0.8f, 0.11f, 0.024f), 0.008f);
            // Closed door with four panels, frame, handle, a jacket on the hook.
            using (k.At(V(0.30f, 0, -D), V(0, 180, 0)))
            {
                k.Use(Trim); k.Box(V(-0.48f, 1.03f, -0.02f), V(0.09f, 2.08f, 0.06f), 0.012f); k.Box(V(0.48f, 1.03f, -0.02f), V(0.09f, 2.08f, 0.06f), 0.012f); k.Box(V(0, 2.09f, -0.02f), V(1.05f, 0.09f, 0.06f), 0.012f);
                Color door = P.Hex(0xB7A58E); k.Use(door); k.Box(V(0, 1.02f, -0.012f), V(0.87f, 2.04f, 0.03f));
                for (int i = 0; i < 4; i++) { Vector3 c = V((i % 2 - 0.5f) * 0.40f, i < 2 ? 0.55f : 1.48f, -0.03f); k.Use(P.Mul(door, 0.72f)); k.Box(c, V(0.32f, i < 2 ? 0.72f : 0.84f, 0.012f)); k.Use(P.Mul(door, 1.05f)); k.Box(c + V(0, 0, -0.008f), V(0.26f, i < 2 ? 0.66f : 0.78f, 0.02f), 0.009f); }
                k.Use(P.Hex(0xC7A15A), 0.8f); k.Cylinder(V(-0.36f, 1.02f, -0.03f), V(-0.36f, 1.02f, -0.085f), 0.012f, 0.012f, 8); k.Tube(0.011f, 8, V(-0.365f, 1.02f, -0.085f), V(-0.30f, 1.02f, -0.088f), V(-0.24f, 1.015f, -0.085f));
                k.Ball(V(0.02f, 1.86f, -0.045f), 0.018f, 8, 5);
                k.Use(P.Hex(0x3E4664)); k.Sheet(10, 8, (u, v) => { float w = Lerp(0.30f, 0.10f, v * v), f = Mathf.Sin(u * 15) * 0.014f; return V(0.02f + (u - 0.5f) * w * 1.35f, Lerp(1.02f, 1.84f, v), -0.055f - 0.045f * Mathf.Sin(u * 3.14f) - f); }, true, (u, v) => P.Mul(P.Hex(0x3E4664), 0.8f + 0.3f * Mathf.Sin(u * 15)));
                k.Tube(new[] { V(-0.06f, 1.72f, -0.08f), V(-0.17f, 1.45f, -0.085f), V(-0.18f, 1.10f, -0.07f) }, t => Lerp(0.050f, 0.040f, t), 8); k.Tube(new[] { V(0.10f, 1.72f, -0.08f), V(0.21f, 1.45f, -0.085f), V(0.22f, 1.10f, -0.07f) }, t => Lerp(0.050f, 0.040f, t), 8);
            }
            // Round rug, worn in the middle.
            using (k.At(V(0.25f, 0.004f, 0.35f)))
                for (int r = 0; r < 5; r++) { Color c = P.Hex(new uint[] { 0x7A4B57, 0xA9826A, 0x54506E, 0xA9826A, 0x7A4B57 }[r]); k.Use(c); float a = 0.68f - r * 0.13f; k.Turn(28, a, 0.002f * r, a - 0.01f, 0.008f + 0.001f * r, a - 0.13f < 0.05f ? 0 : a - 0.13f, 0.008f + 0.001f * r); }
            // Three posters of the game over the desk and the bed: he never took them down.
            Poster(k, V(-W + 0.006f, 1.62f, -0.60f), -90, 0.52f, 0.72f, 0); Poster(k, V(-W + 0.006f, 1.52f, 0.10f), -90, 0.38f, 0.52f, 1); Poster(k, V(0.42f, 1.86f, D - 0.006f), 0, 0.60f, 0.42f, 2);
            // Socket strip and cables under the desk.
            k.Use(Paper); k.Box(V(-0.18f, 0.03f, 1.58f), V(0.30f, 0.045f, 0.06f), 0.012f); k.Use(P.Black); for (int i = 0; i < 4; i++) k.Cylinder(V(-0.28f + i * 0.065f, 0.052f, 1.58f), V(-0.28f + i * 0.065f, 0.056f, 1.58f), 0.02f, 0.02f, 8);
            k.Tube(0.006f, 5, V(-0.12f, 0.06f, 1.58f), V(0.0f, 0.10f, 1.62f), V(0.2f, 0.02f, 1.66f), V(0.42f, 0.10f, 1.70f), V(0.45f, 0.70f, 1.74f)); k.Tube(0.006f, 5, V(-0.25f, 0.05f, 1.58f), V(-0.4f, 0.01f, 1.55f), V(-0.55f, 0.01f, 1.68f), V(-0.60f, 0.25f, 1.785f));
            // Computer under the desk: the hum of the room.
            using (k.At(V(0.92f, 0, 1.46f)))
            {
                k.Use(Plastic); k.Box(V(0, 0.235f, 0), V(0.20f, 0.44f, 0.44f), 0.014f); k.Use(PlasticLight, 0.3f); k.Box(V(0, 0.235f, -0.222f), V(0.17f, 0.40f, 0.012f), 0.005f);
                k.Use(P.Hex(0x4FA8FF), 0, 1); k.Box(V(0, 0.40f, -0.231f), V(0.10f, 0.006f, 0.004f)); k.Turn2(V(0, 0.17f, -0.229f), V(90, 0, 0), 20, 0.052f, 0, 0.056f, -0.004f, 0.052f, -0.008f);
                k.Use(P.Black); k.Turn2(V(0, 0.17f, -0.229f), V(-90, 0, 0), 16, 0.050f, 0.001f, 0, 0.001f);
            }
            var m = Done(id, k, 0.9f, false);
            Rooms(k);
            m.After = go => go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;       // the walls have one side; light from outside must stay outside

            void Spot(string name, float x, float y, float z, float yaw, float pitch = 0, float roll = 0) => m.Spot("spot." + name, V(x, y, z), V(pitch, yaw, roll));
            Spot("room.bed", -1.10f, 0, -0.74f, 0); Spot("room.desk", 0.45f, 0, 1.42f, 180); Spot("room.chair", 0.45f, 0, 0.66f, 0);
            Spot("room.monitor", 0.45f, 0.75f, 1.60f, 180); Spot("room.keyboard", 0.40f, 0.75f, 1.27f, 180); Spot("room.mouse", 0.76f, 0.75f, 1.27f, 176); Spot("room.lamp", 1.00f, 0.75f, 1.60f, 205);
            Spot("room.shelf", 1.44f, 0, 0.36f, -90); Spot("room.window", WinX, WinY, D, 180); Spot("room.calendar", 1.28f, 1.52f, D, 180);
            Spot("room.photo", 1.38f, 1.165f, 0.36f, -98); Spot("room.letter", 1.37f, 0.795f, 0.40f, -82); Spot("room.fridge", 1.20f, 0, -1.48f, 0);
            // Ten years: six boxes, twelve cans.
            Spot("room.pizzabox.1", -0.40f, 0, 0.80f, 12); Spot("room.pizzabox.2", -0.39f, 0.045f, 0.81f, 31); Spot("room.pizzabox.3", -0.41f, 0.09f, 0.79f, 4); Spot("room.pizzabox.4", 1.10f, 0, -0.42f, -20); Spot("room.pizzabox.5", 1.12f, 0.045f, -0.40f, 8); Spot("room.pizzabox.6", -0.40f, 0.135f, 0.80f, 50);
            Spot("room.can.1", -0.12f, 0.75f, 1.62f, 0); Spot("room.can.2", -0.03f, 0.75f, 1.66f, 70); Spot("room.can.3", -0.14f, 0.75f, 1.50f, 200); Spot("room.can.4", 0.06f, 0.75f, 1.60f, 120); Spot("room.can.5", -0.06f, 0.872f, 1.64f, 30); Spot("room.can.6", 1.06f, 0.75f, 1.30f, 20);
            Spot("room.can.7", -0.52f, 0, 1.22f, 0); Spot("room.can.8", -0.36f, 0.033f, 1.32f, 30, 90); Spot("room.can.9", 1.12f, 0.033f, 0.92f, -60, 90); Spot("room.can.10", -0.62f, 0, 1.10f, 80); Spot("room.can.11", 0.02f, 0.033f, 0.30f, 110, 90); Spot("room.can.12", -0.13f, 0.75f, 1.38f, 10);
            return m;
        }

        static void Turn2(this Kit k, Vector3 at, Vector3 turn, int sides, params float[] profile) { using (k.At(at, turn)) k.Turn(sides, profile); }

        // Printed picture: a hero, a dragon, the seven gods. Only big shapes, seen from the chair.
        static void Poster(Kit k, Vector3 at, float yaw, float w, float h, int kind)
        {
            using (k.At(at, V(0, yaw, kind == 1 ? 2.5f : -1)))
            {
                Color lo = P.Hex(kind == 0 ? 0x2A2350u : kind == 1 ? 0x5A2438u : 0x17355Eu), hi = P.Hex(kind == 0 ? 0xE08A5Au : kind == 1 ? 0xF2B45Eu : 0xE9C56Au);
                k.Use(Paper); k.Box(V(0, 0, 0), V(w, h, 0.003f));
                k.Sheet(6, 8, (u, v) => V((u - 0.5f) * (w - 0.03f), (v - 0.5f) * (h - 0.03f), -0.003f), false, (u, v) => P.Mix(lo, hi, Mathf.Pow(Mathf.Max(0, 1 - (new Vector2((u - 0.5f) * w, (v - 0.45f) * h)).magnitude / (0.55f * h)), 1.5f)));
                using (k.At(V(0, 0, -0.004f), Vector3.zero, V(w, h, 1)))
                {
                    // hills in three depths
                    for (int i = 0; i < 3; i++) { k.Use(P.Mix(P.Hex(0x3A5A6E), P.Black, 0.25f + i * 0.25f)); float y = -0.12f - i * 0.10f; k.Plate(Kit.Pts(-0.47f, -0.47f, -0.47f, y, -0.25f, y + 0.12f - i * 0.05f, -0.02f, y - 0.02f, 0.20f, y + 0.15f * (i % 2), 0.47f, y + 0.02f, 0.47f, -0.47f), 0.0008f * (i + 1)); }
                    k.Use(P.Black);
                    if (kind == 0) { k.Plate(Kit.Pts(-0.10f, -0.30f, -0.07f, 0.0f, -0.14f, 0.03f, -0.10f, 0.10f, -0.03f, 0.11f, -0.045f, 0.17f, 0, 0.21f, 0.045f, 0.17f, 0.03f, 0.11f, 0.10f, 0.10f, 0.14f, 0.03f, 0.07f, 0.0f, 0.13f, -0.30f), 0.004f); k.Use(P.Hex(0xFFE7A8), 0, 0.3f); k.Plate(Kit.Pts(0.115f, 0.06f, 0.13f, 0.38f, 0.145f, 0.42f, 0.16f, 0.38f, 0.15f, 0.06f), 0.005f); }
                    if (kind == 1) k.Plate(Kit.Pts(-0.40f, 0.18f, -0.18f, 0.22f, -0.05f, 0.08f, 0.0f, 0.14f, 0.10f, 0.12f, 0.06f, 0.05f, 0.18f, 0.20f, 0.42f, 0.24f, 0.24f, 0.10f, 0.22f, -0.02f, 0.08f, -0.03f, 0.0f, -0.16f, -0.02f, -0.02f, -0.20f, 0.05f), 0.004f);
                    if (kind == 2) for (int i = 0; i < 7; i++) { float x = (i - 3) * 0.115f, y = -0.05f + 0.07f * Mathf.Cos((i - 3) * 0.5f); k.Use(P.Black); k.Plate(Kit.Pts(x - 0.035f, -0.22f, x - 0.028f, y, x + 0.028f, y, x + 0.035f, -0.22f), 0.004f); k.Use(P.Hex(0xFFE7A8), 0, 0.3f); using (k.At(V(x, y + 0.10f, 0), V(0, 0, i * 25))) k.Plate(Kit.Pts(-0.022f, 0, 0, 0.05f, 0.022f, 0, 0, -0.05f), 0.005f); }
                }
                k.Use(P.Hex(0xE8DFA8)); for (int s = -1; s <= 1; s += 2) using (k.At(V(s * w * 0.5f, h * 0.49f, -0.003f), V(0, 0, -s * 40))) k.Box(default, V(0.06f, 0.022f, 0.002f));
            }
        }

        public static Model Bed(string id)
        {
            // Head at -Z, 0.96 x 2.0 m. Not made for a long time.
            var k = New(5); Color wood = P.Hex(0x6E4631);
            k.Use(wood);
            k.Box(V(0, 0.46f, -0.99f), V(0.98f, 0.92f, 0.06f), 0.025f); k.Box(V(0, 0.30f, 0.99f), V(0.98f, 0.60f, 0.06f), 0.025f);
            for (int s = -1; s <= 1; s += 2) k.Box(V(s * 0.46f, 0.26f, 0), V(0.05f, 0.18f, 1.94f), 0.015f);
            for (int i = 0; i < 3; i++) { k.Use(P.Mul(wood, 0.8f)); k.Box(V((i - 1) * 0.28f, 0.62f, -0.955f), V(0.22f, 0.44f, 0.02f), 0.01f); }
            k.Use(P.Hex(0xD8D2CC)); k.Box(V(0, 0.42f, 0), V(0.88f, 0.20f, 1.88f), 0.07f);
            k.Use(P.Hex(0xEDE6DE)); using (k.At(V(-0.03f, 0.56f, -0.72f), V(-9, 7, 0))) { k.Ball(V(0, 0.02f, 0), V(0.32f, 0.085f, 0.20f), 18, 10); }
            // Blanket: a cloth that was thrown back, with real folds.
            Color blue = P.Hex(0x4B5A8C), check = P.Hex(0x8792B8);
            k.Sheet(26, 34, (u, v) =>
            {
                float x = (u - 0.5f) * 1.16f, z = Lerp(0.98f, -0.32f + 0.18f * Mathf.Sin(u * 5), v), over = Mathf.Max(0, Mathf.Abs(x) - 0.45f);
                float fold = 0.028f * Noise(V(x * 5, 1, z * 4)) + 0.020f * Noise(V(x * 11, 4, z * 7)) + 0.05f * Ease((v - 0.8f) * 5) * (0.6f + 0.4f * Mathf.Sin(u * 11));
                return V(Mathf.Clamp(x, -0.475f, 0.475f) + Mathf.Sign(x) * 0.012f * Mathf.Sin(z * 17) * (over > 0 ? 1 : 0), Mathf.Max(0.585f + fold, 0.540f) - over * 1.9f, z);
            }, true, (u, v) => { bool a = Mathf.Repeat(u * 6, 1) < 0.18f, b = Mathf.Repeat(v * 8, 1) < 0.18f; return a && b ? P.Mix(blue, check, 1) : a || b ? P.Mix(blue, check, 0.5f) : blue; });
            // Clothes, a pad, a sock.
            k.Use(P.Hex(0x3A3844)); k.Lump(V(0.14f, 0.645f, 0.55f), V(0.24f, 0.07f, 0.17f), 2, 0.45f, 3, false, 3.2f); k.Use(P.Hex(0x9C4A46)); k.Lump(V(-0.14f, 0.625f, 0.68f), V(0.17f, 0.05f, 0.14f), 2, 0.45f, 9, false, 3.4f);
            return Done(id, k);
        }

        public static Model Desk(string id)
        {
            var k = New(5); Color top = P.Hex(0x9A6A46), leg = P.Hex(0x6E4631);
            k.Use(top); for (int i = 0; i < 3; i++) { k.Paint = P.Mul(top, 0.92f + 0.12f * R(i, 40)); k.Box(V(0, 0.735f, (i - 1) * 0.233f), V(1.40f, 0.03f, 0.231f), 0.006f); }
            k.Use(leg); for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) k.Box(V(sx * 0.655f, 0.36f, sz * 0.30f), V(0.055f, 0.72f, 0.055f), 0.012f, 1.25f, 1.25f);
            k.Box(V(0, 0.665f, -0.31f), V(1.28f, 0.10f, 0.022f)); k.Box(V(0, 0.665f, 0.31f), V(1.28f, 0.10f, 0.022f)); for (int s = -1; s <= 1; s += 2) k.Box(V(s * 0.655f, 0.665f, 0), V(0.022f, 0.10f, 0.58f));
            // Drawer, half open, with a cable that looks out.
            k.Use(P.Mul(top, 0.95f)); k.Box(V(0.34f, 0.655f, 0.335f), V(0.42f, 0.10f, 0.03f), 0.008f); k.Use(P.Hex(0xC7A15A), 0.7f); k.Ball(V(0.34f, 0.655f, 0.362f), 0.014f, 8, 5);
            // Notes on the desk: ten years of tactics.
            k.Use(P.Hex(0xF0D873)); using (k.At(V(0.46f, 0.752f, -0.05f), V(0, 14, 0))) k.Box(default, V(0.076f, 0.004f, 0.076f)); k.Use(P.Hex(0xF2A0A8)); using (k.At(V(0.55f, 0.752f, 0.03f), V(0, -9, 0))) k.Box(default, V(0.076f, 0.004f, 0.076f));
            k.Use(P.Hex(0x4A4858)); k.Box(V(-0.05f, 0.7515f, 0.16f), V(0.86f, 0.003f, 0.30f));        // mouse mat
            return Done(id, k);
        }

        public static Model Chair(string id)
        {
            var k = New(6); Color cloth = P.Hex(0x3F4358), edge = P.Hex(0x8C3A3E);
            k.Use(Plastic, 0.3f);
            for (int i = 0; i < 5; i++) { Vector3 o = Polar(i * 72 + 18, 1); k.Tube(new[] { V(0, 0.115f, 0), o * 0.16f + V(0, 0.105f, 0), o * 0.30f + V(0, 0.075f, 0) }, t => Lerp(0.030f, 0.020f, t), 8); k.Use(P.Black); k.Ball(o * 0.30f + V(0, 0.030f, 0), V(0.030f, 0.030f, 0.024f), 10, 6); k.Use(Plastic, 0.3f); }
            k.Cylinder(V(0, 0.10f, 0), V(0, 0.42f, 0), 0.030f, 0.026f, 12); k.Turn(12, 0.045f, 0.12f, 0.042f, 0.30f, 0.030f, 0.31f);
            k.Box(V(0, 0.425f, 0), V(0.26f, 0.04f, 0.28f), 0.012f);
            k.Use(cloth); k.Box(V(0, 0.480f, 0.02f), V(0.50f, 0.095f, 0.48f), 0.04f, 0.95f, 0.95f); k.Use(edge); for (int s = -1; s <= 1; s += 2) k.Tube(0.026f, 8, V(s * 0.225f, 0.512f, -0.19f), V(s * 0.235f, 0.527f, 0.04f), V(s * 0.215f, 0.515f, 0.23f));
            // Back at -Z: he sits and looks to +Z.
            using (k.At(V(0, 0.55f, -0.235f), V(-9, 0, 0)))
            {
                k.Use(cloth); k.Box(V(0, 0.31f, 0), V(0.44f, 0.62f, 0.085f), 0.035f, 0.82f); k.Use(edge); for (int s = -1; s <= 1; s += 2) k.Tube(0.024f, 8, V(s * 0.215f, 0.05f, 0.03f), V(s * 0.215f, 0.30f, 0.045f), V(s * 0.175f, 0.58f, 0.03f));
                k.Use(cloth); k.Box(V(0, 0.70f, 0.012f), V(0.26f, 0.15f, 0.085f), 0.035f); k.Use(P.Hex(0xB9B2A6)); k.Box(V(0.09f, 0.18f, 0.046f), V(0.10f, 0.05f, 0.004f));        // tape over a crack
                k.Use(Plastic); k.Box(V(0, 0.02f, -0.045f), V(0.08f, 0.24f, 0.03f), 0.01f);
            }
            for (int s = -1; s <= 1; s += 2) { k.Use(Plastic, 0.3f); k.Tube(0.017f, 8, V(s * 0.20f, 0.44f, -0.04f), V(s * 0.285f, 0.46f, -0.04f), V(s * 0.29f, 0.66f, -0.05f)); k.Use(P.Mul(cloth, 0.8f)); k.Box(V(s * 0.285f, 0.685f, 0.01f), V(0.075f, 0.035f, 0.27f), 0.015f); }
            return Done(id, k);
        }

        public static Model Monitor(string id)
        {
            var k = New(0); k.Use(Plastic, 0.25f);
            k.Box(V(0, 0.012f, -0.02f), V(0.24f, 0.018f, 0.19f), 0.008f); k.Box(V(0, 0.15f, -0.055f), V(0.055f, 0.28f, 0.025f), 0.010f);
            const float cy = 0.335f, w = 0.62f, h = 0.35f;
            k.Box(V(0, cy, -0.024f), V(w * 0.7f, h * 0.7f, 0.05f), 0.02f); k.Box(V(0, cy, 0.0f), V(w + 0.024f, h + 0.024f, 0.018f), 0.006f);
            for (int s = -1; s <= 1; s += 2) { k.Box(V(0, cy + s * (h + 0.012f) * 0.5f, 0.012f), V(w + 0.026f, 0.013f, 0.012f), 0.004f); k.Box(V(s * (w + 0.012f) * 0.5f, cy, 0.012f), V(0.013f, h, 0.012f), 0.004f); }
            k.Box(V(0, cy - h * 0.5f - 0.020f, 0.008f), V(w + 0.026f, 0.022f, 0.018f), 0.005f);
            k.Use(P.Hex(0x4FA8FF), 0, 1); k.Box(V(w * 0.46f, cy - h * 0.5f - 0.021f, 0.0185f), V(0.010f, 0.003f, 0.002f));
            // Two notes on the edge.
            k.Use(P.Hex(0xF0D873)); using (k.At(V(-w * 0.5f - 0.012f, cy + 0.10f, 0.021f), V(0, 0, 5))) k.Box(default, V(0.05f, 0.05f, 0.001f)); k.Use(P.Hex(0x9BD8A0)); using (k.At(V(-w * 0.5f - 0.014f, cy + 0.03f, 0.021f), V(0, 0, -7))) k.Box(default, V(0.05f, 0.05f, 0.001f));
            var m = Done(id, k, 0.8f);
            var g = new Kit(); g.Use(P.Hex(0x0B0E1A), 0.15f, 0.15f);
            // Seen from +Z: u runs to the left side of the model, so that a picture is not mirrored for the one who looks at it.
            using (g.At(default, V(0, 180, 0))) g.Sheet(1, 1, (u, v) => V((u - 0.5f) * w, (v - 0.5f) * h, 0), false, (u, v) => P.Hex(0x0B0E1A));
            m.Add(new Model("screen", g), V(0, cy, 0.0105f));
            return m;
        }

        public static Model Keyboard(string id)
        {
            var k = New(0); k.Use(Plastic, 0.15f); k.Box(V(0, 0.010f, 0), V(0.44f, 0.018f, 0.145f), 0.006f);
            float z = 0.052f; k.Emit = 0;
            for (int r = 0; r < 5; r++, z -= 0.0245f)
            {
                float x = -0.205f; int c = 0;
                while (x < 0.20f)
                {
                    float w = r == 0 && c == 3 ? 0.13f : r == 1 && c == 0 ? 0.045f : 0.0205f; if (x + w > 0.2095f) w = 0.2095f - x;
                    bool worn = r > 0 && r < 4 && c > 0 && c < 5;                                  // the keys under the left hand are worn
                    k.Use(worn ? P.Hex(0x8F8D9C) : P.Hex(0x4C4B5B), worn ? 0.6f : 0.2f); k.Box(V(-(x + w * 0.5f), 0.0245f + r * 0.0012f, z), V(w - 0.003f, 0.010f, 0.021f), 0, 0.82f, 0.80f);
                    x += w + 0.0015f; c++;
                }
            }
            k.Use(P.Hex(0x4FA8FF), 0, 1); k.Box(V(0, 0.0195f, 0.0705f), V(0.40f, 0.0015f, 0.002f));
            return Done(id, k, 0.7f);
        }

        public static Model Mouse(string id)
        {
            // Front (cable) at -Z, because the desk is turned to the player and his hand comes from +Z.
            var k = New(0); k.Use(Plastic, 0.45f); k.Ball(V(0, 0.010f, 0), V(0.033f, 0.030f, 0.060f), 20, 12, 0.36f, 1); k.Turn2(V(0, 0, 0), default, 20, 0.030f, 0, 0.0325f, 0.004f, 0.032f, 0.008f);
            Vector3 Over(float x, float z) { float q = 1 - x * x / (0.033f * 0.033f) - z * z / (0.060f * 0.060f); return V(x, 0.0104f + 0.030f * Mathf.Sqrt(Mathf.Max(0, q)), z); }
            k.Use(P.Black); var gap = new Vector3[9]; for (int i = 0; i < 9; i++) gap[i] = Over(0, -0.056f + i * 0.0072f); k.Tube(gap, t => 0.0009f, 4); var side = new Vector3[9]; for (int i = 0; i < 9; i++) side[i] = Over(-0.031f + i * 0.00775f, 0.004f); k.Tube(side, t => 0.0009f, 4);
            k.Use(PlasticLight, 0.3f); using (k.At(V(0, 0.0335f, -0.034f), V(0, 0, 90))) k.Turn(12, 0, -0.0035f, 0.0085f, -0.003f, 0.0085f, 0.003f, 0, 0.0035f);
            k.Use(P.Hex(0x4FA8FF), 0, 1); k.Ball(V(0, 0.0375f, 0.020f), V(0.006f, 0.0030f, 0.008f), 10, 5);
            k.Use(P.Black); k.Tube(0.0024f, 5, V(0, 0.010f, -0.055f), V(0.01f, 0.004f, -0.11f), V(0.05f, 0.003f, -0.18f), V(0.03f, 0.003f, -0.26f));
            return Done(id, k, 0.6f);
        }

        public static Model Lamp(string id)
        {
            var k = New(0); Color c = P.Hex(0xB0533C);
            k.Use(c, 0.5f); k.Turn(24, 0, 0, 0.080f, 0, 0.084f, 0.010f, 0.070f, 0.022f, 0.020f, 0.028f, 0.012f, 0.035f);
            Vector3 a = V(0, 0.03f, 0), b = V(0, 0.22f, -0.07f), d = V(0, 0.36f, 0.05f);
            k.Use(P.Hex(0xC7A15A), 0.8f); k.Tube(0.0065f, 8, a, b); k.Tube(0.0065f, 8, b, d); k.Ball(b, 0.013f, 10, 6); k.Ball(d, 0.012f, 10, 6);
            using (k.At(d, V(28, 0, 0)))
            {
                k.Use(c, 0.5f); k.Turn(24, 0.086f, -0.095f, 0.080f, -0.075f, 0.050f, -0.030f, 0.028f, 0.0f, 0.022f, 0.024f, 0, 0.028f);
                k.Use(P.Hex(0xFFE2B0), 0, 0.85f); k.Turn(24, 0.026f, -0.004f, 0.047f, -0.031f, 0.077f, -0.075f, 0.084f, -0.095f);     // inside of the shade
                k.Use(P.Hex(0xFFF1D0), 0, 1); k.Ball(V(0, -0.055f, 0), V(0.024f, 0.030f, 0.024f), 12, 8);
            }
            var m = Done(id, k, 0.6f);
            Quaternion q = Quaternion.Euler(28, 0, 0);
            m.Spot("bulb", d + q * V(0, -0.105f, 0), V(28, 0, 0));
            return m;
        }

        public static Model Shelf(string id)
        {
            // Boards at 0.40, 0.78, 1.15, 1.52. Front +Z, 0.9 m wide.
            var k = New(5); Color wood = P.Hex(0x7E5238);
            k.Use(wood); for (int s = -1; s <= 1; s += 2) k.Box(V(s * 0.45f, 0.93f, 0), V(0.028f, 1.86f, 0.28f), 0.007f);
            float[] y = { 0.06f, 0.41f, 0.78f, 1.15f, 1.52f, 1.86f };
            foreach (float h in y) k.Box(V(0, h, 0), V(0.90f, 0.026f, 0.28f), 0.006f);
            k.Use(P.Mul(wood, 0.55f)); k.Sheet(4, 8, (u, v) => V((0.5f - u) * 0.90f, 1.86f * v, -0.137f), false);
            // Books and game boxes, not in order. The board with the photo stays almost empty.
            uint[] ink = { 0x8C3A3E, 0x3F5F8A, 0xC79A4A, 0x4E7A5A, 0x6A4A7E, 0xB9B2A6, 0x2F3A55, 0xA85C3A };
            void Books(float yy, float x0, float x1, int seed, float tilt)
            {
                float x = x0; int i = 0;
                while (x < x1)
                {
                    float w = 0.018f + 0.030f * R(i, seed), hh = 0.19f + 0.09f * R(i, seed + 1), dd = 0.15f + 0.05f * R(i, seed + 2); if (x + w > x1) break;
                    k.Use(P.Hex(ink[(int)(R(i, seed + 3) * 7.99f)])); using (k.At(V(x + w * 0.5f, yy + 0.013f, 0.02f), V(0, 0, i == 0 ? tilt : 0))) { k.Box(V(0, hh * 0.5f, 0), V(w, hh, dd), 0.004f); k.Use(P.Hex(0xE3CF9A)); k.Box(V(0, hh * 0.78f, dd * 0.5f), V(w * 0.7f, 0.012f, 0.002f)); k.Box(V(0, hh * 0.22f, dd * 0.5f), V(w * 0.7f, 0.006f, 0.002f)); }
                    x += w + 0.002f + (R(i, seed + 4) > 0.85f ? 0.03f : 0); i++;
                }
            }
            Books(y[1], -0.42f, 0.10f, 3, 9); Books(y[2], -0.43f, -0.16f, 11, 0); Books(y[4], -0.42f, 0.02f, 21, 0); Books(y[0], -0.10f, 0.42f, 31, 7); Books(y[2], 0.24f, 0.43f, 37, 0);
            // A cup won in a tournament, small figures of the game, a robot from his childhood.
            k.Use(P.Hex(0xE2B64A), 0.9f); k.Turn2(V(0.22f, y[4] + 0.013f, 0), default, 14, 0, 0, 0.045f, 0, 0.045f, 0.018f, 0.014f, 0.03f, 0.012f, 0.08f, 0.050f, 0.12f, 0.058f, 0.19f, 0.050f, 0.19f, 0.040f, 0.13f, 0, 0.12f);
            for (int s = -1; s <= 1; s += 2) k.Tube(0.006f, 6, V(0.22f + s * 0.055f, y[4] + 0.19f, 0), V(0.22f + s * 0.095f, y[4] + 0.18f, 0), V(0.22f + s * 0.085f, y[4] + 0.13f, 0), V(0.22f + s * 0.045f, y[4] + 0.125f, 0));
            for (int i = 0; i < 3; i++) using (k.At(V(-0.34f + i * 0.085f, y[3] + 0.013f, 0.02f + 0.02f * (i % 2)), V(0, 20 - i * 15, 0))) { k.Use(P.Black); k.Turn(10, 0, 0, 0.026f, 0, 0.024f, 0.008f, 0, 0.008f); k.Use(P.Hex(new uint[] { 0xB8322A, 0x5E7A9A, 0x6B8A4A }[i])); k.Turn(9, 0.018f, 0.008f, 0.012f, 0.05f, 0.017f, 0.075f, 0, 0.085f); k.Use(P.Skin); k.Ball(V(0, 0.096f, 0), 0.014f, 9, 6); k.Use(P.Steel, 0.7f); k.Beam(V(0.02f, 0.02f, 0.01f), V(0.03f, 0.13f, 0.012f), 0.004f, 0.004f); }
            using (k.At(V(0.02f, y[1] + 0.013f, 0), V(0, -14, 0))) using (k.At(V(0.24f, 0, 0))) { k.Use(P.Hex(0x7F93A8), 0.4f); k.Box(V(0, 0.095f, 0), V(0.085f, 0.09f, 0.06f), 0.010f); k.Box(V(0, 0.172f, 0), V(0.062f, 0.052f, 0.05f), 0.010f); k.Use(P.Hex(0xE2B64A), 0, 0.2f); for (int s = -1; s <= 1; s += 2) { k.Ball(V(s * 0.015f, 0.176f, 0.027f), 0.007f, 8, 5); } k.Use(P.Hex(0xB0533C)); for (int s = -1; s <= 1; s += 2) { k.Box(V(s * 0.024f, 0.026f, 0), V(0.028f, 0.05f, 0.045f), 0.006f); k.Box(V(s * 0.055f, 0.095f, 0.008f), V(0.018f, 0.075f, 0.022f), 0.005f); } }
            k.Use(P.Hex(0x9A7A5A)); k.Box(V(-0.22f, 0.17f, 0.0f), V(0.34f, 0.18f, 0.22f), 0.008f); k.Use(P.Hex(0xD9C9A6)); k.Box(V(-0.22f, 0.262f, 0), V(0.05f, 0.004f, 0.222f));     // carton: things of his parents
            k.Use(P.Hex(0x4E7A5A)); k.Lump(V(0.33f, y[5] + 0.17f, 0), V(0.10f, 0.12f, 0.09f), 2, 0.5f, 5, false, 3.4f); k.Use(P.Hex(0xA8623E)); k.Turn2(V(0.33f, y[5] + 0.013f, 0), default, 14, 0, 0, 0.040f, 0, 0.056f, 0.08f, 0.062f, 0.08f, 0.062f, 0.10f, 0.045f, 0.10f, 0, 0.085f);
            return Done(id, k);
        }

        public static Model Window(string id)
        {
            var k = New(4); Color frame = P.Hex(0xD6CCBC);
            k.Use(frame); float w = WinW, h = WinH;
            for (int s = -1; s <= 1; s += 2) { k.Box(V(s * (w * 0.5f + 0.02f), 0, 0.012f), V(0.085f, h + 0.13f, 0.035f), 0.010f); k.Box(V(0, s * (h * 0.5f + 0.02f), 0.012f), V(w + 0.04f, 0.085f, 0.035f), 0.010f); }
            k.Box(V(0, -h * 0.5f - 0.035f, 0.055f), V(w + 0.20f, 0.030f, 0.13f), 0.010f);            // sill
            k.Box(V(0, 0, -0.045f), V(0.045f, h, 0.035f), 0.008f); k.Box(V(0, 0.16f, -0.045f), V(w, 0.035f, 0.032f), 0.008f); for (int s = -1; s <= 1; s += 2) { k.Box(V(s * (w * 0.5f - 0.02f), 0, -0.045f), V(0.04f, h, 0.035f), 0.008f); k.Box(V(0, s * (h * 0.5f - 0.02f), -0.045f), V(w, 0.04f, 0.035f), 0.008f); }
            k.Use(P.Hex(0xC7A15A), 0.7f); k.Tube(0.006f, 6, V(0.02f, -0.06f, -0.02f), V(0.055f, -0.062f, -0.012f), V(0.095f, -0.066f, -0.016f));
            // Curtains on a rod.
            k.Use(P.Hex(0x4A3A34)); k.Cylinder(V(-w * 0.5f - 0.17f, h * 0.5f + 0.12f, 0.075f), V(w * 0.5f + 0.17f, h * 0.5f + 0.12f, 0.075f), 0.011f, 0.011f, 8); for (int s = -1; s <= 1; s += 2) k.Ball(V(s * (w * 0.5f + 0.18f), h * 0.5f + 0.12f, 0.075f), 0.021f, 10, 6);
            for (int s = -1; s <= 1; s += 2) { int side = s; k.Sheet(22, 8, (u, v) => { float x = (u - 0.5f) * Lerp(0.22f, 0.30f, 1 - v); return V(side * (w * 0.5f + 0.05f) + x, Lerp(-h * 0.5f - 0.14f, h * 0.5f + 0.12f, v), 0.072f + 0.022f * Mathf.Sin(u * 26) * (1 - 0.35f * v)); }, true, (u, v) => P.Mul(P.Hex(0x5A4A6E), 0.85f + 0.22f * Mathf.Sin(u * 26))); }
            // A cactus on the sill. It lived the whole ten years.
            k.Use(P.Hex(0xA8623E)); k.Turn2(V(0.30f, -h * 0.5f - 0.02f, 0.065f), default, 12, 0, 0, 0.026f, 0, 0.034f, 0.05f, 0.028f, 0.05f, 0, 0.044f); k.Use(P.Hex(0x4E8A5A)); k.Ball(V(0.30f, -h * 0.5f + 0.065f, 0.065f), V(0.024f, 0.042f, 0.024f), 10, 8); k.Use(P.Hex(0xE86A8A)); k.Lump(V(0.30f, -h * 0.5f + 0.112f, 0.065f), Vector3.one * 0.010f, 0, 0.2f, 1);
            var m = Done(id, k, 0.9f, false);

            // Outside: night, other houses, a street lamp. Shines by itself, 0.1 m behind the glass and larger than the hole.
            var o = new Kit { Bottom = 1, Top = 1 };
            using (o.At(V(0, 0, -0.16f), V(0, 180, 0)))
            {
                const float ow = 1.5f, oh = 1.4f;
                o.Emit = 0.92f;
                o.Sheet(10, 10, (u, v) => V((u - 0.5f) * ow, (v - 0.5f) * oh, 0), false, (u, v) => { Vector2 d = new Vector2((u - 0.68f) * ow, (v - 0.52f) * oh); return P.Mix(P.Mix(P.Hex(0x20264A), P.Hex(0x0E1330), v), P.Hex(0xB07A48), 0.55f * Mathf.Exp(-d.sqrMagnitude * 9)); });
                for (int i = 0; i < 6; i++) { float x = -0.62f + i * 0.25f, hh = 0.42f + 0.28f * R(i, 60); o.Use(P.Mix(P.Hex(0x141832), P.Hex(0x23294A), R(i, 61)), 0, 0.9f); o.Box(V(x, -0.72f + hh * 0.5f, -0.004f * (i % 2 + 1)), V(0.26f, hh, 0.002f)); for (int j = 0; j < 6; j++) { if (R(i, 70 + j) < 0.55f) continue; o.Use(R(j, 71 + i) > 0.7f ? P.Hex(0x7FA6E8) : P.Hex(0xE8AE5C), 0, 1); o.Box(V(x + (j % 2 - 0.5f) * 0.11f, -0.80f + hh - (j / 2) * 0.10f, -0.012f), V(0.030f, 0.042f, 0.002f)); } }
                o.Use(P.Hex(0x3A3440), 0, 0.9f); o.Box(V(0.27f, -0.30f, -0.016f), V(0.014f, 0.72f, 0.004f)); o.Box(V(0.235f, 0.055f, -0.016f), V(0.08f, 0.012f, 0.004f));
                o.Use(P.Hex(0xFFD79A), 0, 1); o.Ball(V(0.20f, 0.035f, -0.018f), V(0.022f, 0.014f, 0.006f), 10, 6);
            }
            m.Add(new Model("view", o));
            // Drops that run down the glass.
            var r2 = new Kit { Layer = 3 };
            for (int i = 0; i < 44; i++) { float x = (R(i, 80) - 0.5f) * w * 0.94f, y = R(i, 81) * h * 0.55f - 0.02f, l = 0.10f + 0.34f * R(i, 82); float a = 0.10f + 0.12f * R(i, 83); r2.Emit = 1 - a; r2.Sheet(1, 5, (u, v) => V(x + (u - 0.5f) * 0.0045f + 0.004f * Mathf.Sin(v * 9 + i), y + l * (v - 0.5f), -0.065f), true, (u, v) => new Color(0.55f, 0.68f, 0.95f)); }
            for (int i = 0; i < r2.Uv.Count; i++) r2.Uv[i] = new Vector2(r2.Pos[i].x * 9, 1 - r2.Uv[i].y);
            m.Add(new Model("rain", r2));
            return m;
        }

        public static Model Photo(string id)
        {
            // Two adults and a child on a hill in summer. 14 x 18 cm, stands by itself.
            var k = New(0); Color frame = P.Hex(0x8A5A34);
            using (k.At(V(0, 0.004f, 0), V(-10, 0, 0)))
            {
                k.Use(frame, 0.2f); for (int s = -1; s <= 1; s += 2) { k.Box(V(s * 0.079f, 0.10f, 0), V(0.020f, 0.20f, 0.018f), 0.005f); k.Box(V(0, 0.10f + s * 0.091f, 0), V(0.150f, 0.020f, 0.018f), 0.005f); }
                k.Use(P.Hex(0xEDE4D0)); k.Box(V(0, 0.10f, -0.002f), V(0.144f, 0.168f, 0.006f));
                using (k.At(V(0, 0.10f, 0.0022f), V(0, 180, 0)))
                {
                    k.Sheet(6, 8, (u, v) => V((u - 0.5f) * 0.118f, (v - 0.5f) * 0.142f, 0), false, (u, v) => P.Mix(P.Hex(0xF6D8A0), P.Hex(0x86B4D8), Ease(v)));
                    k.Use(P.Hex(0x7EA852)); k.Plate(Kit.Pts(-0.059f, -0.071f, -0.059f, -0.022f, -0.02f, -0.010f, 0.025f, -0.018f, 0.059f, -0.030f, 0.059f, -0.071f), 0.0008f);
                    k.Use(P.Hex(0xFFE9A8), 0, 0.3f); using (k.At(V(0.035f, 0.045f, -0.0006f), V(-90, 0, 0))) k.Turn(12, 0.010f, 0, 0, 0.0004f);
                    void Person(float x, float y, float h, Color cloth, Color hair, bool dress, float hairLong)
                    {
                        k.Use(cloth); k.Plate(dress ? Kit.Pts(x - 0.18f * h, y, x - 0.09f * h, y + 0.62f * h, x + 0.09f * h, y + 0.62f * h, x + 0.18f * h, y) : Kit.Pts(x - 0.12f * h, y, x - 0.13f * h, y + 0.60f * h, x + 0.13f * h, y + 0.60f * h, x + 0.12f * h, y), 0.0024f, 0.0006f);
                        k.Use(hair); k.Ball(V(x, y + 0.80f * h - hairLong * h * 0.10f, -0.0012f), V(0.145f * h, (0.155f + hairLong * 0.10f) * h, 0.0012f), 14, 8);
                        k.Use(P.Skin); k.Ball(V(x, y + 0.775f * h, -0.0022f), V(0.112f * h, 0.125f * h, 0.0015f), 14, 8);
                        k.Use(P.Black); for (int s = -1; s <= 1; s += 2) k.Ball(V(x + s * 0.042f * h, y + 0.785f * h, -0.0036f), V(0.013f * h, 0.018f * h, 0.0005f), 6, 4);
                        k.Use(P.Hex(0xA84A3E)); k.Tube(new[] { V(x - 0.035f * h, y + 0.728f * h, -0.0036f), V(x, y + 0.713f * h, -0.0037f), V(x + 0.035f * h, y + 0.728f * h, -0.0036f) }, t => 0.007f * h, 4);
                    }
                    Person(-0.024f, -0.058f, 0.100f, P.Hex(0x4B6A9A), P.Hex(0x4A3020), false, 0); Person(0.022f, -0.058f, 0.092f, P.Hex(0xC8564A), P.Hex(0x7A4A24), true, 1); Person(-0.001f, -0.064f, 0.060f, P.Hex(0xE8C048), P.Hex(0x5A3820), false, 0);
                }
            }
            k.Use(P.Mul(frame, 0.7f)); k.Beam(V(0, 0.13f, -0.035f), V(0, 0.002f, -0.075f), 0.035f, 0.005f);
            return Done(id, k, 0.35f);
        }

        public static Model Letter(string id)
        {
            // Letter of the school, folded twice, with a red stamp. Lies flat, its lower edge to +Z.
            var k = New(0);
            k.Sheet(8, 15, (u, v) => { float lift = 0.006f + 0.010f * Mathf.Abs(Mathf.Sin(v * 3 * Mathf.PI)) * (v > 0.66f ? 1.6f : 0.6f); return V((0.5f - u) * 0.21f, lift, (0.5f - v) * 0.297f); }, true, (u, v) => P.Mul(Paper, Mathf.Abs(Mathf.Repeat(v * 3 + 0.5f, 1) - 0.5f) < 0.06f ? 0.86f : 1));
            // Shield of the school, lines of text, stamp, signature: thin plates that follow the paper.
            float Y(float z) { float v = 0.5f - z / 0.297f; return 0.0068f + 0.010f * Mathf.Abs(Mathf.Sin(v * 3 * Mathf.PI)) * (v > 0.66f ? 1.6f : 0.6f); }
            void Ink(float x0, float x1, float z, float thick, Color c) { k.Use(c); int n = Mathf.Max(1, (int)((x1 - x0) / 0.04f)); k.Sheet(n, 1, (u, v) => { float zz = z + (0.5f - v) * thick; return V(Lerp(x1, x0, u), Y(zz) + 0.0005f, zz); }, false, (u, v) => c); }
            Color ink = P.Hex(0x3A3A4A);
            Ink(-0.02f, 0.085f, -0.118f, 0.005f, P.Hex(0x2F4A7E)); Ink(-0.02f, 0.050f, -0.108f, 0.003f, ink);
            k.Use(P.Hex(0x2F4A7E)); using (k.At(V(-0.070f, Y(-0.113f) + 0.0015f, -0.113f), V(90, 0, 0))) k.Plate(Kit.Pts(-0.016f, 0.018f, 0.016f, 0.018f, 0.016f, -0.004f, 0, -0.022f, -0.016f, -0.004f), 0.001f);
            Ink(-0.085f, 0.02f, -0.078f, 0.0055f, P.Hex(0x8C2A2A));
            for (int i = 0; i < 11; i++) Ink(-0.085f, i == 4 || i == 10 ? -0.01f + 0.05f * R(i, 90) : 0.078f + 0.008f * R(i, 91), -0.060f + i * 0.0115f, 0.0026f, ink);
            k.Use(P.Hex(0xB8322A)); using (k.At(V(0.052f, Y(0.098f) + 0.0008f, 0.098f), V(0, -14, 0))) { k.Turn(20, 0.024f, 0, 0.024f, 0.0006f, 0.020f, 0.0006f); k.Box(V(0, 0.0004f, 0), V(0.034f, 0.0008f, 0.006f)); }
            k.Use(P.Hex(0x2F4A7E)); var sign = new Vector3[14]; for (int i = 0; i < 14; i++) { float z = 0.105f + 0.007f * Mathf.Sin(i * 1.9f); sign[i] = V(-0.080f + i * 0.0055f, Y(z) + 0.0006f, z); } k.Tube(sign, t => 0.0006f, 3);
            return Done(id, k, 0.2f);
        }

        public static Model Calendar(string id)
        {
            // Ten pages, one over the other. 0.24 x 0.34 m.
            var k = New(0); k.Use(P.Hex(0x7A4A34)); k.Box(V(0, 0.155f, 0.006f), V(0.25f, 0.030f, 0.012f), 0.004f); k.Use(P.Steel, 0.8f);
            for (int i = 0; i < 9; i++) k.Turn2(V((i - 4) * 0.026f, 0.142f, 0.012f), V(0, 0, 90), 10, 0.0050f, -0.0012f, 0.0062f, 0, 0.0050f, 0.0012f);
            k.Use(P.Hex(0xC9BFA8)); k.Box(V(0, -0.015f, 0.0015f), V(0.238f, 0.310f, 0.002f));
            var m = Done(id, k, 0.3f, false);
            uint[] tone = { 0x6A9AC8, 0x86B4D8, 0x8AB86A, 0xE0B050, 0xE08050, 0x9A6AB0, 0xB05A4A, 0x7A8AA0, 0x5A7A9A, 0xC8A070 };
            for (int page = 0; page < 10; page++)
            {
                var g = new Kit(); g.Use(P.Hex(0xF3ECDD)); g.Box(V(0, -0.156f, 0), V(0.236f, 0.312f, 0.0012f));
                Color c = P.Hex(tone[page]);
                using (g.At(V(0, 0, 0.0008f), V(0, 180, 0)))
                {
                    g.Sheet(4, 4, (u, v) => V((u - 0.5f) * 0.216f, -0.135f + v * 0.120f, 0), false, (u, v) => P.Mix(c, P.Hex(0xFBE7C0), v * 0.8f));
                    g.Use(P.Mul(c, 0.45f)); g.Plate(Kit.Pts(-0.108f, -0.135f, -0.108f, -0.100f + 0.03f * R(page, 1), -0.05f, -0.07f + 0.03f * R(page, 2), 0.0f, -0.105f, 0.05f, -0.06f - 0.03f * R(page, 3), 0.108f, -0.09f, 0.108f, -0.135f), 0.0006f);
                    g.Use(P.Hex(0xFFF3D0)); using (g.At(V(0.06f - 0.012f * page, -0.040f, -0.0004f), V(-90, 0, 0))) g.Turn(12, 0.010f, 0, 0, 0.0003f);
                    g.Use(P.Hex(0xB8322A)); g.Box(V(-0.06f, -0.150f, 0), V(0.085f, 0.010f, 0.0006f));
                    for (int d = 0; d < 31; d++) { int q = d + page * 3 % 7; g.Use(q % 7 == 6 ? P.Hex(0xB8322A) : P.Hex(0x4A4A5A)); g.Box(V(-0.096f + q % 7 * 0.032f, -0.172f - q / 7 * 0.024f, 0), V(0.010f, 0.009f, 0.0005f)); }
                    if (page == 0) { g.Use(P.Hex(0xB8322A)); var ring = new Vector3[13]; for (int i = 0; i < 13; i++) ring[i] = V(-0.032f + 0.014f * Mathf.Cos(i * 0.52f), -0.244f + 0.011f * Mathf.Sin(i * 0.52f), -0.0008f); g.Tube(ring, t => 0.0009f, 4); }
                }
                m.Add(new Model("page." + (page + 1), g), V(0, 0.142f, 0.0045f + (9 - page) * 0.0014f));
            }
            return m;
        }

        public static Model Fridge(string id)
        {
            // Small fridge, 0.52 x 0.88 x 0.50. The hinge is at +X: a positive turn of "door" opens it to the front.
            var k = New(3); Color body = P.Hex(0xC9D2D6), rust = P.Hex(0x9A6A4A);
            const float w = 0.52f, h = 0.88f, d = 0.46f, t = 0.035f;
            k.Use(body, 0.35f);
            for (int s = -1; s <= 1; s += 2) k.Box(V(s * (w - t) * 0.5f, 0.03f + h * 0.5f, 0), V(t, h, d), 0.010f);
            k.Box(V(0, 0.03f + h - t * 0.5f, 0), V(w, t, d), 0.010f); k.Box(V(0, 0.03f + t * 0.5f, 0), V(w, t, d), 0.010f); k.Box(V(0, 0.03f + h * 0.5f, -d * 0.5f + 0.01f), V(w - 0.02f, h - 0.02f, 0.02f));
            k.Use(P.Black); for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) k.Cylinder(V(sx * 0.21f, 0, sz * 0.18f), V(sx * 0.21f, 0.035f, sz * 0.18f), 0.018f, 0.018f, 8);
            k.Use(rust); k.Lump(V(0.20f, 0.032f + h, 0.12f), V(0.035f, 0.002f, 0.025f), 1, 0.4f, 3);
            // Things on top: a bowl, an empty pack of noodles.
            k.Use(P.Hex(0x5E7A9A), 0.5f); k.Turn2(V(-0.12f, 0.03f + h, 0.02f), default, 16, 0, 0, 0.035f, 0, 0.040f, 0.008f, 0.075f, 0.055f, 0.070f, 0.055f, 0.034f, 0.014f, 0, 0.012f); k.Use(P.Hex(0xE0A040)); k.Turn2(V(0.12f, 0.03f + h, -0.04f), default, 12, 0, 0, 0.036f, 0, 0.048f, 0.10f, 0.050f, 0.10f, 0.045f, 0.10f, 0.034f, 0.01f); k.Use(P.Hex(0xB8322A)); k.Turn2(V(0.12f, 0.03f + h, -0.04f), default, 12, 0.0402f, 0.03f, 0.0455f, 0.072f);
            var m = Done(id, k, 0.85f);

            var i2 = new Kit { Bottom = 0.92f, Top = 1.04f }; Color ice = P.Hex(0xDDF1FF); i2.Use(P.Mul(ice, 0.72f), 0.1f, 0.35f);
            float iw = w - 2 * t, ih = h - 2 * t, y0 = 0.03f + t;
            i2.Box(V(0, y0 + ih * 0.5f, -d * 0.5f + 0.030f), V(iw, ih, 0.008f)); for (int s = -1; s <= 1; s += 2) i2.Box(V(s * iw * 0.499f, y0 + ih * 0.5f, 0.005f), V(0.006f, ih, d - 0.06f)); i2.Box(V(0, y0 + 0.003f, 0), V(iw, 0.006f, d - 0.06f)); i2.Box(V(0, y0 + ih - 0.003f, 0), V(iw, 0.006f, d - 0.06f));
            i2.Use(P.Hex(0xB9D8EC), 0.7f, 0.4f); for (int s = 0; s < 2; s++) { i2.Box(V(0, 0.36f + s * 0.27f, -0.02f), V(iw, 0.008f, d - 0.12f)); i2.Use(P.Steel, 0.8f, 0.2f); i2.Box(V(0, 0.366f + s * 0.27f, 0.155f), V(iw, 0.012f, 0.006f)); i2.Use(P.Hex(0xB9D8EC), 0.7f, 0.4f); }
            i2.Use(P.White, 0, 1); i2.Box(V(0, y0 + ih - 0.016f, -0.05f), V(0.12f, 0.018f, 0.05f), 0.006f);
            i2.Use(P.Hex(0xE0C050), 0, 0.3f); i2.Turn2(V(-0.15f, 0.072f, -0.05f), default, 12, 0, 0, 0.030f, 0, 0.032f, 0.07f, 0.018f, 0.09f, 0.018f, 0.105f, 0, 0.106f); i2.Use(P.Hex(0xB04A3A), 0, 0.3f); i2.Turn2(V(-0.15f, 0.072f, -0.05f), default, 12, 0.0205f, 0.088f, 0.0205f, 0.112f, 0, 0.113f);       // one old jar
            m.Add(new Model("inside", i2) { Off = true });
            m.Spot("spot.room.can", V(0.05f, 0.364f, 0.06f), V(0, 0, 0));

            var g = New(3); var side = g.At(default, Vector3.zero, V(-1, 1, 1)); g.Use(body, 0.4f); g.Box(V(w * 0.5f, 0.03f + h * 0.5f, 0.022f), V(w, h, 0.044f), 0.014f);
            g.Use(P.Hex(0xE9F4FA), 0.2f); g.Box(V(w * 0.5f, 0.03f + h * 0.5f, -0.004f), V(w - 0.06f, h - 0.06f, 0.012f), 0.004f); g.Use(P.Hex(0xC3DDEB), 0.4f); for (int s = 0; s < 3; s++) g.Box(V(w * 0.5f, 0.16f + s * 0.27f, -0.035f), V(w - 0.10f, 0.045f, 0.055f), 0.008f);
            g.Use(P.Steel, 0.9f); g.Tube(0.0085f, 8, V(w - 0.055f, 0.50f, 0.044f), V(w - 0.055f, 0.51f, 0.078f), V(w - 0.055f, 0.66f, 0.080f), V(w - 0.055f, 0.67f, 0.044f));
            // Magnets, a note, a sticker of the game.
            g.Use(Paper); using (g.At(V(0.17f, 0.70f, 0.0455f), V(0, 0, 4))) g.Box(default, V(0.10f, 0.13f, 0.001f)); g.Use(P.Hex(0xB8322A)); g.Ball(V(0.17f, 0.757f, 0.048f), V(0.011f, 0.011f, 0.006f), 10, 6);
            g.Use(P.Hex(0x4A4A5A)); for (int j = 0; j < 5; j++) g.Box(V(0.165f - 0.004f * (j % 2), 0.735f - j * 0.017f, 0.0464f), V(0.070f - 0.018f * (j % 3), 0.003f, 0.0006f));
            g.Use(P.Hex(0xE2B64A), 0.4f); using (g.At(V(0.36f, 0.33f, 0.0455f), V(0, 0, 12))) g.Plate(Star(5, 0.040f, 0.018f), 0.002f); g.Use(P.Hex(0x3F5F8A)); g.Ball(V(0.30f, 0.80f, 0.046f), V(0.016f, 0.012f, 0.006f), 10, 6);
            side.Dispose();
            g.Darken(0.25f, false, 30, 0.8f);
            var door = m.Add(new Model("door", g), V(w * 0.5f, 0, d * 0.5f + 0.002f));
            door.Spot("handle", V(0.055f - w, 0.585f, 0.082f));
            return m;
        }

        internal static Vector2[] Star(int points, float r, float inner)
        {
            var p = new Vector2[points * 2];
            for (int i = 0; i < p.Length; i++) { float a = Mathf.PI * i / points, q = i % 2 == 0 ? r : inner; p[i] = new Vector2(Mathf.Sin(a) * q, Mathf.Cos(a) * q); }
            return p;
        }

        public static Model Can(string id)
        {
            // Energy drink, 0.25 l: 53 mm wide, 134 mm high. Own brand: a yellow bolt on night blue.
            var k = new Kit { Bottom = 0.95f, Top = 1.05f }; Color blue = P.Hex(0x26306E), metal = P.Hex(0xC9D2DC);
            k.Use(metal, 0.9f); k.Turn(24, 0, 0.004f, 0.019f, 0.002f, 0.021f, 0, 0.0235f, 0.003f, 0.0262f, 0.012f);
            k.Turn(new[] { new Vector2(0.0262f, 0.012f), new Vector2(0.0265f, 0.030f), new Vector2(0.0265f, 0.060f), new Vector2(0.0265f, 0.090f), new Vector2(0.0265f, 0.115f), new Vector2(0.0262f, 0.119f) }, 24, t => P.Mix(blue, P.Hex(0x5A3FA0), t));
            k.Use(P.Hex(0xE2434A), 0.7f); k.Turn(24, 0.02665f, 0.018f, 0.02665f, 0.024f); k.Turn(24, 0.02665f, 0.108f, 0.02665f, 0.111f);
            k.Use(metal, 0.9f); k.Turn(24, 0.0262f, 0.119f, 0.0235f, 0.129f, 0.0240f, 0.132f, 0.0230f, 0.134f, 0.0215f, 0.131f, 0, 0.130f); k.Use(P.Steel, 0.9f); using (k.At(V(0, 0.1318f, 0.006f), Quaternion.identity, V(1, 1, 1.5f))) k.Turn(12, 0.0055f, 0, 0.0075f, 0.0012f, 0.0055f, 0.0018f, 0, 0.0018f);
            k.Use(P.Hex(0xFFD23A), 0.5f, 0.15f);
            var bolt = Kit.Pts(0.004f, 0.030f, -0.011f, -0.003f, -0.002f, -0.003f, -0.006f, -0.030f, 0.011f, 0.006f, 0.002f, 0.006f, 0.010f, 0.030f);
            for (int s = 0; s < 2; s++)
            {
                int first = k.Pos.Count; k.Plate(bolt, 0.0006f);
                for (int i = first; i < k.Pos.Count; i++)          // laid round the can
                {
                    Vector3 p = k.Pos[i], n = k.Nor[i]; float a = s * Mathf.PI - p.x / 0.0268f, r = 0.0268f - p.z;
                    k.Pos[i] = V(Mathf.Sin(a) * r, p.y + 0.066f, Mathf.Cos(a) * r); k.Nor[i] = Quaternion.Euler(0, a * Mathf.Rad2Deg, 0) * V(-n.x, n.y, -n.z);
                }
            }
            return new Model(id, k);
        }

        public static Model PizzaBox(string id)
        {
            var k = New(5); Color card = P.Hex(0xC9A277);
            k.Use(card); k.Box(V(0, 0.020f, 0), V(0.33f, 0.038f, 0.33f), 0.004f); k.Use(P.Mul(card, 1.12f)); k.Box(V(0, 0.0405f, 0), V(0.336f, 0.005f, 0.336f), 0.002f);
            k.Use(P.Hex(0xB8322A)); k.Turn2(V(0, 0.0432f, 0), default, 24, 0.105f, 0, 0.105f, 0.0008f, 0.092f, 0.0008f); using (k.At(V(0, 0.0436f, 0), V(90, 0, 0))) k.Plate(Kit.Pts(-0.055f, 0.045f, 0.055f, 0.045f, 0, -0.065f), 0.001f);
            k.Use(P.Hex(0xE8C86A)); for (int i = 0; i < 4; i++) k.Turn2(V(-0.022f + 0.018f * i, 0.0441f, 0.022f - 0.022f * (i % 3)), default, 10, 0.008f, 0, 0, 0.0005f);
            k.Use(P.Hex(0x8A6A4A)); k.Lump(V(0.10f, 0.0428f, -0.09f), V(0.030f, 0.0008f, 0.022f), 1, 0.5f, 4);        // grease
            return Done(id, k, 0.6f);
        }
    }
}
