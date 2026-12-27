// The later buildings of the Hearthfolk: wall, gate, workshop, market and the Everbanner. a = look 1..3 (wood, stone, slate and gold).
using System;
using UnityEngine;
using static CM.Art.Num;

namespace CM.Art
{
    internal static partial class Buildings
    {
        static Color RoofA(int a) => a == 3 ? Slate : P.Tile;

        /// One piece of wall, 2 m along X.
        public static Model Wall(string id, int a)
        {
            var k = New(1.1f);
            if (a == 1)
            {
                k.Use(P.Soil); k.Lump(V(0, 0.02f, 0), V(1.02f, 0.26f, 0.55f), 2, 0.2f, 3); for (int i = 0; i < 5; i++) { float x = -0.8f + i * 0.4f, h = 2.25f + 0.22f * Hash(i, 3); k.Use(P.Mix(P.Wood, P.WoodLight, Hash(i, 5))); k.As(Matter.Bark); using (k.At(V(x, 0, 0.03f * (i % 2)), V(0, i * 40, 0))) k.Turn(9, 0.205f, -0.05f, 0.200f, h * 0.5f, 0.190f, h - 0.34f, 0.045f, h, 0, h + 0.01f); }
                k.Use(P.WoodDark); foreach (float y in new[] { 0.75f, 1.65f }) { k.Beam(V(-1, y, -0.20f), V(1, y, -0.20f), 0.13f, 0.12f, 0.02f); k.Beam(V(-1, y, 0.22f), V(1, y, 0.22f), 0.13f, 0.12f, 0.02f); } k.Use(P.Cream); k.As(Matter.Straw); for (int i = 0; i < 2; i++) k.Box(V(-0.4f + i * 0.8f, 1.65f, 0), V(0.10f, 0.20f, 0.56f), 0.03f); return Done(id, k, 1, 0);
            }
            float top = a == 2 ? 2.35f : 2.75f; Color c0 = a == 2 ? Stone : Pale, c1 = a == 2 ? StoneDark : Stone; k.Use(P.Mul(c1, 0.6f)); k.As(Matter.Stone); k.Box(V(0, top * 0.5f, 0), V(2, top, 0.62f));
            int rows = a == 2 ? 5 : 6; for (int side = -1; side <= 1; side += 2) for (int r = 0; r < rows; r++) { float h = top / rows, x = -1; int n = 3; for (int i = 0; i < n; i++) { float next = i == n - 1 ? 1 : -1 + 2 * (i + 0.72f + 0.5f * Hash(r, side, i)) / n; if (i == 0 && r % 2 == 1) next -= 0.18f; k.Use(P.Mix(c0, c1, Hash(r * 5 + i, side, 4))); k.As(Matter.Stone); k.Box(V((x + next) * 0.5f, (r + 0.5f) * h, side * (0.34f + 0.02f * Hash(i, r, side))), V(next - x - 0.035f, h - 0.035f, 0.20f), 0.055f); x = next; } }
            k.Use(c0); k.As(Matter.Stone); k.Box(V(0, top + 0.06f, 0), V(2, 0.16f, 0.98f), 0.04f); for (int side = -1; side <= 1; side += 2) Merlons(k, V(-1, top + 0.12f, side * 0.38f), V(1, top + 0.12f, side * 0.38f), 2, a == 2 ? 0.46f : 0.55f, 0.24f, c0, 5 + side); if (a == 3) { k.Use(P.Gold, 0.6f); for (int s = -1; s <= 1; s += 2) k.Box(V(0, top - 0.10f, s * 0.47f), V(2, 0.09f, 0.05f), 0.01f); } return Done(id, k, 1, 0);
        }

        internal static void WoodLeaf(Kit k, float s, float half, float h, int a)
        {
            int n = 5; for (int i = 0; i < n; i++) { k.Use(P.Mul(a == 1 ? P.Wood : P.WoodDark, 0.95f + 0.4f * Hash(i, a))); k.As(Matter.Wood); k.Box(V(s * (i + 0.5f) * half / n, h * 0.5f, 0), V(half / n - 0.02f, h - 0.02f, 0.14f), 0.025f); }
            k.Use(P.SteelDark, 0.55f); foreach (float y in new[] { h * 0.2f, h * 0.55f, h * 0.86f }) for (int side = -1; side <= 1; side += 2) { k.Box(V(s * half * 0.5f, y, side * 0.085f), V(half * 0.96f, 0.13f, 0.04f), 0.01f); for (int i = 0; i < 4; i++) k.Ball(V(s * half * (0.14f + 0.24f * i), y, side * 0.11f), 0.035f, 6, 4); } k.Use(P.Gold, 0.7f); for (int side = -1; side <= 1; side += 2) k.Ball(V(s * half * 0.86f, h * 0.42f, side * 0.13f), 0.075f, 8, 5); if (a == 3) for (int side = -1; side <= 1; side += 2) Sun(k, V(s * half * 0.5f, h * 0.70f, side * 0.10f), 0.30f, side < 0 ? 0 : 180);
        }

        /// 6 m along X, the way goes along Z.
        public static Model Gate(string id, int a)
        {
            var k = New(0.9f); const float half = 1.65f; float h = a == 1 ? 3.0f : 3.3f;
            if (a == 1)
            {
                for (int s = -1; s <= 1; s += 2) { for (int i = 0; i < 4; i++) { k.Use(P.Mix(P.Wood, P.WoodLight, Hash(i, s + 2))); k.As(Matter.Bark); k.Turn1(V(s * (1.95f + 0.62f * (i % 2)), 0, -0.55f + 1.1f * (i / 2)), 9, 0.21f, -0.05f, 0.19f, 4.3f, 0.05f, 4.55f, 0, 4.56f); } k.Use(P.WoodDark); for (int r = 0; r < 6; r++) k.Box(V(s * 2.27f, 0.35f + r * 0.5f, 0), V(1.0f, 0.44f, 0.95f), 0.05f); k.Box(V(s * 2.27f, 3.45f, 0), V(1.35f, 0.14f, 1.55f), 0.03f); Torch(k, V(s * 1.75f, 1.4f, -0.80f)); }
                k.Use(P.Wood); for (int i = 0; i < 2; i++) k.Beam(V(-2.9f, 3.65f + 0.35f * i, -0.35f + 0.7f * i), V(2.9f, 3.65f + 0.35f * i, -0.35f + 0.7f * i), 0.26f, 0.26f, 0.04f); using (k.At(V(0, 4.15f, 0))) Gable(k, 4.9f, 1.9f, 0.0f, 0.95f, 0.35f, false, 3, 5, 7); Banner(k, V(0, 3.75f, -0.62f), 1.0f, 1.3f);
            }
            else
            {
                Color c0 = a == 2 ? Stone : Pale, c1 = a == 2 ? StoneDark : Stone; for (int s = -1; s <= 1; s += 2) { using (k.At(V(s * 2.32f, 0, 0))) { StoneBase(k, 1.42f, 1.9f, 0.6f, 4 + s, 3); for (int r = 0; r < 7; r++) for (int side = 0; side < 4; side++) using (k.At(default, V(0, side * 90, 0))) { float len = side % 2 == 0 ? 1.3f : 1.75f, off = side % 2 == 0 ? 1.75f : 1.3f; for (int i = 0; i < 2; i++) { float cut = (r % 2 == 0 ? 0.12f : -0.12f) * len, x0 = i == 0 ? -len * 0.5f : cut, x1 = i == 0 ? cut : len * 0.5f; k.Use(P.Mix(c0, c1, Hash(r, side, i + s))); k.As(Matter.Stone); k.Box(V((x0 + x1) * 0.5f, 0.85f + r * 0.56f, -off * 0.5f + 0.06f), V(x1 - x0 - 0.04f, 0.52f, 0.24f), 0.06f); } } k.Use(P.Mul(c1, 0.7f)); k.Box(V(0, 2.4f, 0), V(1.2f, 4.2f, 1.62f)); k.Use(c0); k.Box(V(0, 4.52f, 0), V(1.62f, 0.2f, 2.1f), 0.05f); } if (a == 3) Spire(k, V(s * 2.32f, 4.66f, 0), 1.12f, 2.2f, 5, 10, Slate, SlateDark); else { Merlons(k, V(s * 2.32f - 0.75f, 4.6f, -0.95f), V(s * 2.32f + 0.75f, 4.6f, -0.95f), 3, 0.5f, 0.24f, c0, 3); Merlons(k, V(s * 2.32f - 0.75f, 4.6f, 0.95f), V(s * 2.32f + 0.75f, 4.6f, 0.95f), 3, 0.5f, 0.24f, c0, 4); } Torch(k, V(s * 1.78f, 1.6f, -1.05f)); }
                // Arch of wedge stones, room above it.
                for (int i = 0; i < 9; i++) { float t = (i + 0.5f) / 9, ang = Lerp(-90, 90, t) * Mathf.Deg2Rad; k.Use(P.Mix(c0, c1, Hash(i, 8))); k.As(Matter.Stone); using (k.At(V(Mathf.Sin(ang) * 1.86f, 2.05f + Mathf.Cos(ang) * 1.45f, 0), Quaternion.Euler(0, 0, -Lerp(-90, 90, t)))) k.Box(default, V(0.60f, 0.50f, 1.5f), 0.06f); } k.Use(c0); k.As(Matter.Stone); k.Box(V(0, 4.15f, 0), V(3.6f, 0.75f, 1.35f), 0.05f); Merlons(k, V(-1.7f, 4.5f, -0.60f), V(1.7f, 4.5f, -0.60f), 5, 0.5f, 0.22f, c0, 6); Merlons(k, V(-1.7f, 4.5f, 0.60f), V(1.7f, 4.5f, 0.60f), 5, 0.5f, 0.22f, c0, 7); Banner(k, V(0, 4.45f, -0.80f), 1.15f, 1.35f); if (a == 3) Sun(k, V(0, 5.25f, -0.72f), 0.55f);
            }
            var m = Done(id, k, 1, 0.03f); Leaves(m, half, 0.05f, (kit, s) => WoodLeaf(kit, s, half, h - 0.35f, a)); return m;
        }

        /// Where rams and trebuchets are built: an open hall with a crane, wheels and beams.
        public static Model Workshop(string id, int a)
        {
            var k = New(0.75f); k.Use(P.Soil); k.Turn(26, 4.9f, -0.02f, 4.7f, 0.05f, 0, 0.07f); StoneBase2(k, V(1.2f, 0, 1.6f), 6.4f, 5.4f, 0.32f, 4);
            using (k.At(V(1.2f, 0, 1.6f)))
            {
                float eave = 3.1f; k.Use(a == 1 ? P.Wood : P.WoodDark); foreach (float x in new[] { -2.8f, 0, 2.8f }) foreach (float z in new[] { -2.3f, 2.3f }) { k.Box(V(x, 1.7f, z), V(0.36f, 3.0f, 0.36f), 0.06f); for (int s = -1; s <= 1; s += 2) if (Mathf.Abs(x + s * 0.9f) < 3.0f) k.Beam(V(x, 2.2f, z), V(x + s * 0.9f, 3.05f, z), 0.18f, 0.18f, 0.03f); } foreach (float z in new[] { -2.3f, 2.3f }) k.Beam(V(-3.1f, eave, z), V(3.1f, eave, z), 0.30f, 0.30f, 0.05f);
                k.Use(a == 1 ? P.WoodLight : a == 2 ? P.Plaster : Pale); for (int i = 0; i < 8; i++) k.Box(V(-2.7f + i * 0.77f, 1.55f, 2.3f), V(0.72f, 2.5f, 0.16f), 0.02f); GableWalls(k, 6.0f, 4.8f, eave + 0.1f, 2.0f, a == 1 ? P.WoodLight : a == 2 ? P.Plaster : Pale); Gable(k, 6.4f, 4.8f, eave + 0.1f, 2.1f, 0.55f, a > 1, 5, 8, 21, RoofA(a) is var rc && a > 1 ? rc : (Color?)null);
                // Half a ram on blocks and a great wheel.
                k.Use(P.Wood); k.As(Matter.Bark); k.Cylinder(V(-1.6f, 1.15f, -0.4f), V(1.6f, 1.15f, -0.4f), 0.28f, 0.26f, 12, 0.04f); k.Use(P.SteelDark, 0.6f); using (k.At(V(-1.65f, 1.15f, -0.4f), V(0, 0, 90))) k.Turn(12, 0.27f, -0.2f, 0.33f, 0, 0.30f, 0.25f, 0, 0.42f); k.Use(P.WoodLight); foreach (float x in new[] { -1.0f, 1.0f }) { k.Beam(V(x - 0.45f, 0.3f, -0.4f), V(x + 0.32f, 1.35f, -0.4f), 0.14f, 0.16f, 0.02f); k.Beam(V(x + 0.45f, 0.3f, -0.4f), V(x - 0.32f, 1.35f, -0.4f), 0.14f, 0.16f, 0.02f); }
            }
            void BigWheel(Vector3 at, float r, Vector3 turn) { using (k.At(at, turn)) { k.Use(P.Wood); k.Turn(20, r * 0.82f, -0.08f, r, -0.09f, r, 0.09f, r * 0.82f, 0.08f, r * 0.82f, -0.08f); for (int i = 0; i < 4; i++) k.Beam(Polar(i * 45, r * 0.85f), Polar(i * 45 + 180, r * 0.85f), 0.12f, 0.10f, 0.02f); k.Use(P.SteelDark, 0.5f); k.Turn(20, r * 0.98f, -0.06f, r * 1.02f, -0.05f, r * 1.02f, 0.05f, r * 0.98f, 0.06f); k.Turn(10, 0, -0.16f, r * 0.18f, -0.15f, r * 0.18f, 0.15f, 0, 0.16f); } }
            BigWheel(V(-2.6f, 0.92f, 0.6f), 0.95f, V(0, 25, 78)); BigWheel(V(-3.4f, 0.12f, -1.0f), 0.85f, V(4, 0, 3)); BigWheel(V(4.7f, 0.92f, -0.4f), 0.90f, V(0, -10, 78));
            // Crane with a rope and a stone.
            k.Use(P.Wood); k.Beam(V(-3.2f, 0, -3.0f), V(-3.2f, 4.4f, -3.0f), 0.30f, 0.30f, 0.05f, 0.8f); k.Beam(V(-4.1f, 3.6f, -3.0f), V(-0.4f, 5.0f, -3.0f), 0.24f, 0.26f, 0.04f); k.Beam(V(-3.2f, 2.6f, -3.0f), V(-1.6f, 4.4f, -3.0f), 0.17f, 0.17f, 0.03f); k.Use(P.Cream); k.As(Matter.Straw); k.Tube(0.03f, 5, V(-0.5f, 4.9f, -3.0f), V(-0.5f, 1.8f, -3.0f)); k.Use(P.Rock); k.Lump(V(-0.5f, 1.45f, -3.0f), V(0.42f, 0.38f, 0.42f), 2, 0.2f, 4, true); k.Use(P.SteelDark, 0.5f); k.Box(V(-0.5f, 1.45f, -3.0f), V(0.12f, 0.84f, 0.90f), 0.02f);
            Logs(k, V(2.9f, 0.05f, -3.1f), 2.6f, 3, 0.22f, 8); Crate(k, V(1.1f, 0.05f, -3.6f), 0.7f, 20); Barrel(k, V(0.3f, 0.05f, -4.0f), 0.36f, 0.9f); Banner(k, V(-1.5f, 3.2f, -1.02f), 0.9f, 1.8f); Banner(k, V(3.9f, 3.2f, -1.02f), 0.9f, 1.8f); if (a > 1) Chimney(k, V(3.4f, 3.6f, 2.6f), 2.6f, 0.9f); if (a == 3) { SmallTower(k, V(-3.9f, 0, 3.5f), 0.85f, 5.0f, 13); Sun(k, V(1.2f, 4.4f, -1.42f), 0.5f); } return Done(id, k);
        }

        static void StoneBase2(Kit k, Vector3 at, float w, float d, float h, int seed) { using (k.At(at)) StoneBase(k, w, d, h, seed, 6); }

        /// Striped cloth over four posts with goods under it.
        static void Stall(Kit k, Vector3 at, float yaw, Color stripe, int goods, int a)
        {
            using (k.At(at, V(0, yaw, 0)))
            {
                k.Use(a == 1 ? P.WoodLight : P.WoodDark); for (int sx = -1; sx <= 1; sx += 2) { k.Box(V(sx * 1.05f, 1.15f, -0.7f), V(0.13f, 2.3f, 0.13f), 0.03f); k.Box(V(sx * 1.05f, 1.35f, 0.7f), V(0.13f, 2.7f, 0.13f), 0.03f); } k.Use(P.Wood); k.Box(V(0, 0.45f, -0.55f), V(2.2f, 0.85f, 0.55f), 0.04f); k.Use(P.WoodLight); k.Box(V(0, 0.92f, -0.58f), V(2.4f, 0.10f, 0.75f), 0.025f);
                for (int i = 0; i < 6; i++) { Color c = i % 2 == 0 ? stripe : P.Cream; k.Group = i % 2 == 0 && stripe.Equals(P.Red) ? 1 : 0; k.Use(c); k.As(Matter.Cloth); float x0 = -1.25f + i * 2.5f / 6, x1 = x0 + 2.5f / 6; k.Sheet(2, 6, (u, v) => { float z = Lerp(-1.25f, 0.85f, v), y = 2.32f + 0.42f * v + 0.05f * Mathf.Sin(v * Mathf.PI * 2) - (v < 0.01f ? 0.26f - 0.10f * Mathf.Abs(u - 0.5f) : 0); return V(Lerp(x0, x1, u), y, v < 0.01f ? -1.27f : z); }); k.Group = 0; }
                for (int i = 0; i < 8; i++) { float x = -0.95f + 0.27f * i; Vector3 p = V(x, 1.05f, -0.68f + 0.16f * (i % 2)); switch (goods) { case 0: k.Use(i % 3 == 0 ? P.Red : i % 3 == 1 ? P.Hex(0xE39A35) : P.Leaf); k.As(Matter.Skin); k.Ball(p, 0.11f, 8, 6); break; case 1: k.Use(P.Mix(P.Thatch, P.Leather, Hash(i, 3))); k.As(Matter.Skin); k.Ball(p + V(0, 0.01f, 0), V(0.14f, 0.10f, 0.10f), 8, 6); break; case 2: k.Use(i % 2 == 0 ? P.Hex(0x3F6E8C) : i % 4 == 1 ? P.Gold : P.Hex(0x8E3B5A)); k.As(Matter.Cloth); using (k.At(p, V(90, 0, 0))) k.Cylinder(V(0, -0.22f, 0), V(0, 0.22f, 0), 0.085f, 0.085f, 9, 0.02f); break; default: k.Use(i % 2 == 0 ? P.Hex(0xB0643C) : P.Hex(0x7E8FA0), 0.2f); k.As(Matter.Paint); k.Turn1(p - V(0, 0.10f, 0), 10, 0.06f, 0, 0.11f, 0.09f, 0.09f, 0.18f, 0.045f, 0.22f, 0.065f, 0.27f, 0, 0.26f); break; } }
                Sack(k, V(-1.25f, 0, -1.05f), 0.30f, goods + 2); if (goods % 2 == 0) Crate(k, V(1.3f, 0, -1.0f), 0.5f, 14); else Barrel(k, V(1.35f, 0, -1.0f), 0.28f, 0.7f);
            }
        }

        public static Model Market(string id, int a)
        {
            var k = New(0.8f); k.Use(a == 1 ? P.Soil : P.Mix(Stone, P.Soil, 0.2f)); k.Turn(28, 4.95f, -0.02f, 4.75f, 0.06f, 0, 0.08f); if (a > 1) for (int r = 0; r < 4; r++) for (int i = 0; i < 9 + r * 6; i++) { float w = 360f / (9 + r * 6), v = Hash(i, r, 3); k.Use(P.Mix(a == 3 ? Pale : Stone, StoneDark, v * 0.7f)); k.As(Matter.Stone); k.Sector(1.35f + r * 0.86f, 2.17f + r * 0.86f, i * w + 0.8f, (i + 1) * w - 0.8f, 0.02f, 0.10f + 0.03f * v, 2, 0.03f); }
            Stall(k, V(-3.0f, 0.06f, 1.9f), 122, P.Red, 0, a); Stall(k, V(3.0f, 0.06f, 1.9f), -122, P.Hex(0x3F6E8C), 1, a); Stall(k, V(0, 0.06f, 3.35f), 180, P.Hex(0x4F7A3A), 2, a); Stall(k, V(-3.2f, 0.06f, -1.7f), 62, P.Hex(0xD08A2E), 3, a); if (a > 1) Stall(k, V(3.2f, 0.06f, -1.7f), -62, P.Red, 0, a); else { Crate(k, V(3.0f, 0.06f, -1.7f), 0.8f, 12); Crate(k, V(2.2f, 0.06f, -2.1f), 0.6f, 40); Sack(k, V(3.6f, 0.06f, -2.6f), 0.42f, 5); }
            // The middle: a well of the first look becomes a fountain.
            Color c0 = a == 3 ? Pale : Stone; RoundWall(k, V(0, 0.05f, 0), 1.10f, 1.05f, 0.62f, 2, 10, 5, c0, StoneDark); k.Use(P.Hex(0x4FA3C8), 0.8f); k.As(Matter.None); k.Turn1(V(0, 0.50f, 0), 16, 0, 0, 0.92f, 0); if (a == 1) { k.Use(P.Wood); for (int s = -1; s <= 1; s += 2) k.Box(V(s * 0.95f, 1.35f, 0), V(0.16f, 1.8f, 0.16f), 0.03f); k.Cylinder(V(-1.0f, 1.9f, 0), V(1.0f, 1.9f, 0), 0.08f, 0.08f, 8); using (k.At(V(0, 2.2f, 0))) Gable(k, 2.2f, 1.5f, 0, 0.7f, 0.2f, false, 3, 5, 4); }
            else { k.Use(c0); k.As(Matter.Stone); k.Turn1(V(0, 0.4f, 0), 14, 0.34f, 0, 0.22f, 0.5f, 0.20f, 1.1f, 0.62f, 1.35f, 0.66f, 1.45f, 0.5f, 1.45f, 0.15f, 1.35f, 0.13f, 1.9f, 0, 1.95f); k.Use(P.Gold, 0.75f); k.Lump(V(0, 2.55f, 0), V(0.26f, 0.30f, 0.26f), 1, 0, 3); Sun(k, V(0, 2.55f, 0), 0.60f); k.Use(P.Hex(0x8CCBE4), 0.8f, 0.8f); k.As(Matter.None); for (int i = 0; i < 6; i++) { Vector3 o = Polar(i * 60, 1); k.Tube(new[] { V(0, 1.84f, 0) + o * 0.6f, V(0, 1.78f, 0) + o * 0.76f, V(0, 1.2f, 0) + o * 0.86f, V(0, 0.52f, 0) + o * 0.88f }, t => 0.035f + 0.02f * t, 5); } }
            // Lines of small flags between high poles.
            for (int i = 0; i < 4; i++) { Vector3 p0 = Polar(45 + i * 90, 4.3f), p1 = Polar(135 + i * 90, 4.3f); k.Use(P.WoodDark); k.Cylinder(p0, p0 + V(0, 4.2f, 0), 0.085f, 0.06f, 7); k.Use(P.Gold, 0.7f); k.Ball(p0 + V(0, 4.28f, 0), 0.13f, 8, 5); if (i == 2) continue; Vector3 At(float t) => Vector3.Lerp(p0, p1, t) + V(0, 4.1f - 1.0f * Mathf.Sin(t * Mathf.PI), 0); k.Use(P.Cream); k.Tube(new[] { At(0), At(0.25f), At(0.5f), At(0.75f), At(1) }, t => 0.018f, 4); for (int f = 1; f < 9; f++) { Vector3 q = At(f / 9f), side = (p1 - p0).normalized * 0.17f; k.Group = f % 2; k.Use(f % 2 == 1 ? P.Red : P.Gold); k.As(Matter.Cloth); k.Bend = z => 0.05f; k.Sheet(1, 1, (u, v) => q + side * (u * 2 - 1) * v - V(0, (1 - v) * 0.42f, 0)); k.Bend = null; k.Group = 0; } }
            if (a == 3) for (int i = 0; i < 4; i++) { Vector3 p = Polar(45 + i * 90, 4.3f, 3.4f); Lamp(k, p + V(0.22f, 0.5f, 0), 0.2f, 0.17f, WindowLight); } return Done(id, k);
        }

        /// The wonder of the Hearthfolk: a banner as high as a tower over steps, four fires and stone lions.
        public static Model Everbanner(string id, int a)
        {
            var k = New(0.55f); Color c0 = a == 1 ? Stone : Pale, c1 = a == 1 ? StoneDark : Stone; for (int s = 0; s < 4; s++) { float r = 5.8f - s * 0.95f; for (int i = 0; i < 20 - s * 3; i++) { float w = 360f / (20 - s * 3); k.Use(P.Mix(c0, c1, Hash(i, s, 6))); k.As(Matter.Stone); k.Sector(r - 1.3f, r, i * w + 0.5f, (i + 1) * w - 0.5f, s * 0.42f - 0.05f, (s + 1) * 0.42f, 2, 0.07f); } } k.Use(c1); k.As(Matter.Stone); k.Turn1(V(0, 1.6f, 0), 24, 1.9f, 0.05f, 0, 0.10f);
            RoundWall(k, V(0, 1.6f, 0), 1.65f, 1.15f, 4.0f, 8, 10, 3, c0, c1); k.Use(c0); k.As(Matter.Stone); k.Turn1(V(0, 5.5f, 0), 20, 1.1f, 0, 1.55f, 0.18f, 1.60f, 0.45f, 1.2f, 0.50f, 0.6f, 0.55f); Merlons8(k, V(0, 5.95f, 0), 1.42f, c0); Door(k, V(0, 1.6f, -1.62f), 1.1f, 1.9f, true); Sun(k, V(0, 4.55f, -1.36f), 0.62f);
            for (int i = 0; i < 4; i++) { float yaw = 45 + i * 90; Vector3 p = Polar(yaw, 4.05f, 0.84f); k.Use(c0); k.As(Matter.Stone); k.Box(p + V(0, 0.55f, 0), V(0.95f, 1.1f, 0.95f), 0.10f, 0.86f, 0.86f); using (k.At(p + V(0, 1.1f, 0), V(0, yaw, 0))) { k.Use(P.Mix(c0, P.Gold, a == 3 ? 0.9f : 0.15f), a == 3 ? 0.6f : 0); if (a < 3) k.As(Matter.Stone); Lion(k); } Vector3 f = Polar(i * 90 + 90, 4.7f, 0.42f); k.Use(P.SteelDark, 0.5f); k.Turn1(f, 10, 0.30f, 0, 0.10f, 0.15f, 0.09f, 1.0f, 0.42f, 1.25f, 0.46f, 1.42f, 0.36f, 1.42f, 0, 1.25f); k.Use(P.Hex(0xFFA23A), 0, 1); k.Lump(f + V(0, 1.72f, 0), V(0.28f, 0.48f, 0.28f), 2, 0.35f, 5 + i); k.Use(P.Hex(0xFFE08A), 0, 1); k.Lump(f + V(0, 1.62f, 0), V(0.16f, 0.30f, 0.16f), 1, 0.2f, 8 + i); }
            // The pole and the banner. Threads of light hold the cloth: it is much larger than wind could carry.
            k.Use(P.WoodDark); k.Cylinder(V(0, 5.9f, 0), V(0, 15.6f, 0), 0.24f, 0.15f, 12); k.Use(P.Gold, 0.75f); for (int i = 0; i < 4; i++) k.Turn1(V(0, 7.0f + i * 2.5f, 0), 12, 0.20f, 0, 0.32f, 0.06f, 0.32f, 0.20f, 0.18f, 0.26f); k.Beam(V(-0.6f, 15.0f, 0), V(4.4f, 15.0f, 0), 0.20f, 0.20f, 0.05f); k.Ball(V(4.45f, 15.0f, 0), 0.26f, 10, 7); k.Turn1(V(0, 15.5f, 0), 12, 0.18f, 0, 0.46f, 0.22f, 0.20f, 0.52f, 0.13f, 0.9f, 0, 1.5f); Sun(k, V(0, 16.5f, -0.05f), 0.8f);
            Func<Vector3, float> wind = p => Mathf.Clamp01((14.9f - p.y) / 8) * 0.45f; Vector3 Big(float u, float v) => V(0.22f + u * 4.0f, 14.92f - (1 - v) * (7.4f + 0.9f * Mathf.Cos(u * Mathf.PI * 4)), 0.42f * Mathf.Sin(u * 5.2f + v * 3.4f) * (1 - v * 0.9f)); k.Bend = wind; Cloth(k, P.Red, () => k.Sheet(20, 14, (u, v) => Big(u, v), true, (u, v) => P.Mul(P.Red, 0.80f + 0.30f * v + 0.14f * Mathf.Cos(u * 5.2f + v * 3.4f)))); k.Use(P.Gold, 0.5f); k.As(Matter.Cloth); for (int f = -1; f <= 1; f += 2) { Vector3 o = V(0, 0, f * 0.03f); k.Sheet(20, 1, (u, v) => Big(f > 0 ? 1 - u : u, v * 0.05f) + o, false); k.Sheet(1, 14, (u, v) => Big(0.97f + (f > 0 ? 1 - u : u) * 0.03f, v) + o, false); Vector3 mid = V(0.5f, 0.60f, 0); for (int i = 0; i < 12; i++) { float w0 = i * 30, len = i % 2 == 0 ? 0.36f : 0.25f; Vector3 S(float ang, float r) => Big(mid.x + Mathf.Sin(ang * Mathf.Deg2Rad) * r, mid.y + Mathf.Cos(ang * Mathf.Deg2Rad) * r * 0.54f) + o * 1.3f; int c = k.Vert(S(0, 0), V(0, 0, f), P.Gold), p0 = k.Vert(S(w0 - 15, 0.14f), V(0, 0, f), P.Gold), p1 = k.Vert(S(w0, len), V(0, 0, f), P.Gold), p2 = k.Vert(S(w0 + 15, 0.14f), V(0, 0, f), P.Gold); if (f < 0) { k.Tri(c, p0, p1); k.Tri(c, p1, p2); } else { k.Tri(c, p1, p0); k.Tri(c, p2, p1); } } } k.Bend = null;
            k.Use(P.Cream); k.As(Matter.Straw); for (int i = 0; i < 4; i++) k.Tube(0.03f, 4, V(0, 14.6f, 0), Polar(45 + i * 90, 4.05f, 2.4f)); if (a > 1) for (int s = -1; s <= 1; s += 2) Banner(k, V(s * 0.95f, 5.2f, -1.32f), 0.55f, 2.2f); if (a == 3) for (int i = 0; i < 6; i++) { k.Use(P.Hex(0xFFD27A), 0, 1); k.Lump(Polar(i * 60 + 30, 1.95f, 2.0f), V(0.10f, 0.22f, 0.10f), 1, 0, i, true); } return Done(id, k, 1, 0.04f);
        }

        static void Merlons8(Kit k, Vector3 at, float r, Color c) { for (int i = 0; i < 9; i++) { k.Use(P.Mul(c, 0.92f + 0.16f * Hash(i, 2))); k.As(Matter.Stone); using (k.At(at, V(0, i * 40, 0))) k.Box(V(0, 0.28f, r), V(0.55f, 0.6f, 0.26f), 0.06f); } }

        /// A lion of stone that lies down and looks to +Z.
        static void Lion(Kit k)
        {
            Color c = k.Paint; Matter m = k.Now; Mold(k, p => { Vector3 q = V(Mathf.Abs(p.x), p.y, p.z); float a = Sdf.Egg(p, V(0, 0.32f, -0.08f), V(0.26f, 0.27f, 0.46f)); a = Sdf.Join(a, Sdf.Egg(p, V(0, 0.68f, 0.26f), V(0.31f, 0.33f, 0.25f)) + 0.018f * Mathf.Sin(Mathf.Atan2(p.x, p.y - 0.68f) * 12), 0.10f); a = Sdf.Join(a, Sdf.Egg(p, V(0, 0.70f, 0.42f), V(0.18f, 0.20f, 0.15f)), 0.04f); a = Sdf.Join(a, Sdf.Egg(p, V(0, 0.63f, 0.55f), V(0.105f, 0.085f, 0.10f)), 0.04f); a = Sdf.Cut(a, Sdf.Ball(q, V(0.075f, 0.76f, 0.57f), 0.032f), 0.02f); a = Sdf.Join(a, Sdf.Rod(q, V(0.17f, 0.12f, 0.12f), V(0.17f, 0.07f, 0.60f), 0.11f, 0.095f), 0.06f); return Sdf.Join(a, Sdf.Egg(q, V(0.24f, 0.20f, -0.36f), V(0.13f, 0.20f, 0.24f)), 0.08f); }, V(-0.44f, -0.06f, -0.68f), V(0.44f, 1.08f, 0.78f), 0.075f, (p, n) => P.Mul(c, 0.85f + 0.2f * p.y)); k.As(m);
        }
    }
}
