// The shrine above the valley: stone floor, broken arch, seven standing stones, seven torn banners, seven gifts.
using System;
using System.Collections.Generic;
using UnityEngine;
using static CM.Art.Num;

namespace CM.Art
{
    internal static class Shrine
    {
        static readonly Color Pale = P.Hex(0xB9AE9C), Dark = P.Hex(0x857D7C), Moss = P.Hex(0x7E9A48), GoldC = P.Hex(0xE8BE5C);
        static Kit New(float grain) => new Kit { Grain = grain, Relief = 0.6f };
        static float R(int a, int b = 0, int c = 0) => Hash(a, b, c + 11);
        static Color Cut(int i, int j) => P.Mul(P.Mix(Pale, Dark, R(i, j) * 0.8f), 0.93f + 0.14f * R(i, j, 1));
        static float MossAt(Vector3 p, float low, float high) => Mathf.Clamp01((low - p.y) / (low - high) + 0.7f * Noise(p * 3.1f));

        // ---- place ----

        public static Model Floor(string id)
        {
            const float top = 0.36f;
            var k = New(1.6f);
            k.Use(P.Hex(0x4E5440)); k.Turn(36, 4.36f, 0, 4.36f, 0.07f, 4.01f, 0.07f, 4.01f, 0.19f, 3.66f, 0.19f, 3.66f, top - 0.025f, 0, top - 0.025f);      // dark joints with moss
            void Ring3(float r0, float r1, int n, float y0, float y1, int seed, int steps, float turn)
            {
                for (int i = 0; i < n; i++)
                {
                    float w = 360f / n, gap = 1.3f / r1; float sink = R(i, seed, 5) > 0.8f ? 0.018f : 0.006f * R(i, seed, 6);
                    k.Use(Cut(i, seed)); k.Sector(r0, r1, turn + i * w + gap, turn + (i + 1) * w - gap, y0, y1 - sink, steps, 0.03f);
                }
            }
            Ring3(0.92f, 1.86f, 9, top - 0.06f, top, 1, 4, 5); Ring3(1.89f, 2.80f, 14, top - 0.06f, top, 2, 3, 17); Ring3(2.83f, 3.72f, 19, top - 0.12f, top, 3, 2, 3);
            Ring3(3.60f, 4.08f, 22, 0.09f, 0.235f, 4, 2, 11); Ring3(3.95f, 4.44f, 24, 0, 0.115f, 5, 2, 2);
            // A sun of gold in the middle.
            k.Use(Cut(3, 9)); k.Turn(28, 0.89f, top - 0.05f, 0.89f, top - 0.02f, 0.87f, top - 0.004f, 0, top - 0.004f);
            k.Use(GoldC, 0.6f); k.Turn(28, 0.80f, top - 0.004f, 0.80f, top, 0.75f, top, 0.75f, top - 0.004f); k.Turn(20, 0.25f, top - 0.004f, 0.25f, top, 0, top);
            for (int i = 0; i < 14; i++) using (k.At(V(0, top - 0.002f, 0), V(0, i * 360f / 14, 0))) using (k.At(default, V(90, 0, 0))) k.Plate(i % 2 == 0 ? Kit.Pts(-0.055f, 0.30f, 0, 0.70f, 0.055f, 0.30f) : Kit.Pts(-0.035f, 0.30f, 0, 0.50f, 0.035f, 0.30f), 0.004f);
            for (int i = 0; i < 26; i++)
            {
                float a = R(i, 20) * 360, r = i < 14 ? 4.38f + 0.1f * R(i, 21) : 3.70f + 0.06f * R(i, 21); Vector3 at = Polar(a, r, i < 14 ? 0 : 0.215f);
                k.Use(P.Mix(Moss, P.Grass, R(i, 22))); k.Lump(at, V(0.13f + 0.10f * R(i, 23), 0.06f, 0.10f), 1, 0.3f, i, false, 2);
            }
            k.Darken(0.7f, true, 60, 0.55f);
            return new Model(id, k);
        }

        public static Model Arch(string id)
        {
            var k = New(1.4f);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 1.32f, y = 0; int n = s < 0 ? 6 : 6;
                k.Use(Cut(s, 30)); k.Box(V(x, 0.11f, 0), V(0.86f, 0.22f, 0.86f), 0.04f); y = 0.22f;
                for (int i = 0; i < n; i++) { float h = 0.40f + 0.06f * R(i, s, 31); k.Use(Cut(i, s + 32)); using (k.At(V(x + 0.012f * (R(i, s, 33) - 0.5f), y + h * 0.5f, 0), V(0, (R(i, s, 34) - 0.5f) * 5, 0))) k.Box(default, V(0.56f - i * 0.008f, h - 0.012f, 0.56f - i * 0.008f), 0.045f); y += h; }
                k.Use(Cut(9, s)); k.Box(V(x, y + 0.09f, 0), V(0.80f, 0.18f, 0.76f), 0.045f);
            }
            // Bow of seven stones; the last two on the right have fallen.
            float baseY = 2.94f;
            for (int i = 0; i < 9; i++)
            {
                float a = -80 + i * 20; if (i == 6 || i == 7) continue; bool key = i == 4;
                using (k.At(V(0, baseY, 0), V(0, 0, -a))) { k.Use(key ? P.Mul(Pale, 1.1f) : Cut(i, 40)); k.Box(V(0, 1.32f, 0), V(0.45f, key ? 0.56f : 0.44f, key ? 0.60f : 0.52f), 0.04f, 1.14f); }
            }
            for (int s = -1; s <= 1; s += 2) using (k.At(V(0, baseY + 1.34f, s * 0.305f), V(0, s < 0 ? 0 : 180, 0))) { k.Use(GoldC, 0.6f, 0.15f); k.Plate(Room.Star(12, 0.15f, 0.085f), 0.02f); k.Use(P.Hex(0xBFF4FF), 0.3f, 0.7f); k.Ball(default, V(0.05f, 0.05f, 0.025f), 10, 5); }
            using (k.At(V(1.95f, 0.20f, -0.55f), V(20, 35, 68))) { k.Use(Cut(6, 40)); k.Box(default, V(0.45f, 0.44f, 0.52f), 0.05f, 1.14f); } using (k.At(V(2.10f, 0.17f, 0.45f), V(-8, 110, 97))) { k.Use(Cut(7, 40)); k.Box(default, V(0.42f, 0.40f, 0.50f), 0.05f, 1.14f); }
            // Ivy on the left pillar and over the bow.
            var vine = new Vector3[16]; for (int i = 0; i < 16; i++) { float t = i / 15f; vine[i] = t < 0.72f ? V(-1.32f + 0.31f * Mathf.Cos(t * 8), 0.1f + t * 3.9f, -0.31f + 0.05f * Mathf.Sin(t * 8)) : V(-1.32f * Mathf.Cos((t - 0.72f) * 4), 2.94f + 1.16f * Mathf.Sin((t - 0.72f) * 4) + 0.35f, -0.28f); }
            k.Use(P.Hex(0x5A4630)); k.Tube(vine, t => Lerp(0.030f, 0.010f, t), 5);
            for (int i = 0; i < 46; i++) { float t = R(i, 50); int q = Mathf.Min(14, (int)(t * 15)); Vector3 at = Vector3.Lerp(vine[q], vine[q + 1], t * 15 - q) + V((R(i, 51) - 0.5f) * 0.34f, (R(i, 52) - 0.5f) * 0.2f, -0.02f - 0.05f * R(i, 53)); k.Use(P.Mix(P.Leaf, P.LeafDark, R(i, 54))); k.Bend = p => 0.02f; using (k.At(at, V(-30 + 40 * R(i, 55), R(i, 56) * 80 - 40, R(i, 57) * 180))) k.Plate(Kit.Pts(0, -0.075f, -0.065f, -0.02f, -0.035f, 0.045f, 0, 0.085f, 0.035f, 0.045f, 0.065f, -0.02f), 0.012f); k.Bend = null; }
            for (int i = 0; i < k.Col.Count; i++) { float moss = MossAt(k.Pos[i], 0.9f, 0) * (k.Nor[i].y > 0.3f ? 1 : 0.5f); if (k.Col[i].a > 0.99f && k.Pos[i].y < 1.2f) k.Col[i] = P.Mix(k.Col[i], P.Mul(Moss, 0.9f), moss * 0.5f); }
            k.Darken(1, true, 60, 0.45f);
            return new Model(id, k);
        }

        public static Model Stone(string id)
        {
            // Standing stone, 1.1 m, a shallow bowl on top. The place of the gift is on it.
            var k = New(5);
            float F(Vector3 p)
            {
                float t = Mathf.Clamp01(p.y / 1.1f), wx = Lerp(0.215f, 0.150f, t) + 0.010f * Noise(p * 4), wz = Lerp(0.165f, 0.130f, t) + 0.010f * Noise(p * 4 + V(5, 0, 0));
                float round = 0.045f, qx = Mathf.Abs(p.x + 0.012f * Mathf.Sin(p.y * 3)) - wx + round, qz = Mathf.Abs(p.z) - wz + round;
                float d = new Vector2(Mathf.Max(0, qx), Mathf.Max(0, qz)).magnitude + Mathf.Min(0, Mathf.Max(qx, qz)) - round;
                d = -Sdf.Join(-d, -(p.y - 1.092f - 0.006f * Noise(p * 7)), 0.05f); d = Mathf.Max(d, -p.y - 0.02f);
                d = Sdf.Cut(d, Sdf.Egg(p, V(0, 1.115f, 0), V(0.105f, 0.030f, 0.098f)), 0.012f);
                d = Sdf.Cut(d, Sdf.Rod(p, V(0.23f, 0.62f, 0.10f), V(0.10f, 0.80f, 0.20f), 0.030f, 0.030f), 0.02f);            // old damage
                d = Sdf.Cut(d, Sdf.Rod(p, V(-0.25f, 0.33f, 0.05f), V(-0.16f, 0.22f, 0.21f), 0.026f, 0.030f), 0.02f);
                return d + 0.0035f * Noise(p * 19);
            }
            k.Use(Pale, 0.05f);
            k.Clay(F, Kit.Lines(-0.27f, 0.27f, 0.042f), Kit.Lines(-0.06f, 1.16f, y => y > 1.0f ? 0.024f : 0.050f), Kit.Lines(-0.225f, 0.225f, 0.040f), (p, n) =>
            {
                Color c = P.Mul(P.Mix(Pale, Dark, 0.35f + 0.5f * Noise(p * 6)), 0.78f + 0.3f * Mathf.Clamp01(p.y / 1.1f));
                return P.Mix(c, Moss, 0.75f * Ease(MossAt(p, 0.42f, 0)) + 0.35f * Mathf.Clamp01(n.y) * (p.y < 1.0f ? 1 : 0));
            });
            // The sign: a hand below a star, cut in and filled with light.
            float Front(float x, float y) { Vector3 p = V(x, y, 0.3f); for (int i = 0; i < 30; i++) p.z -= F(p) * 0.8f; return p.z; }
            k.Use(P.Hex(0xFFE2A0), 0, 0.85f);
            using (k.At(V(0, 0.90f, Front(0, 0.90f) + 0.001f), V(3, 180, 0))) k.Plate(Room.Star(4, 0.038f, 0.012f), 0.008f);
            void Line(params float[] xy) { var path = new Vector3[xy.Length / 2]; for (int i = 0; i < path.Length; i++) path[i] = V(xy[i * 2], xy[i * 2 + 1], Front(xy[i * 2], xy[i * 2 + 1]) + 0.001f); k.Tube(path, t => 0.0062f, 5); }
            Line(-0.050f, 0.60f, -0.056f, 0.70f, -0.050f, 0.765f); Line(-0.022f, 0.62f, -0.022f, 0.72f, -0.018f, 0.80f); Line(0.008f, 0.62f, 0.010f, 0.72f, 0.012f, 0.80f); Line(0.036f, 0.61f, 0.040f, 0.70f, 0.040f, 0.775f); Line(0.060f, 0.60f, 0.082f, 0.645f, 0.090f, 0.69f); Line(-0.050f, 0.60f, -0.030f, 0.555f, 0.005f, 0.54f, 0.040f, 0.555f, 0.060f, 0.60f);
            // Rim of gold around the bowl.
            k.Use(GoldC, 0.7f); var rim = new Vector3[25]; for (int i = 0; i < 25; i++) { rim[i] = Polar(i * 15, 0.104f, 0); rim[i].z *= 0.94f; rim[i].y = 1.093f; } k.Tube(rim, t => 0.0062f, 5, null, 1, Vector3.up, false);
            for (int i = 0; i < 8; i++) { Vector3 at = Polar(i * 45 + 20 * R(i, 70), 0.24f); at.z *= 0.8f; k.Use(P.Mix(P.Grass, P.GrassDark, R(i, 71))); k.Bend = p => p.y * 0.2f; for (int b2 = 0; b2 < 3; b2++) using (k.At(at, V(0, i * 77 + b2 * 120, 0))) k.Sheet(1, 2, (u, v) => V((u - 0.5f) * 0.020f * (1 - v), v * (0.10f + 0.05f * R(i, b2, 72)), 0.045f * v * v)); k.Bend = null; }
            k.Darken(0.8f, true, 40, 0.5f);
            var m = new Model(id, k);
            m.Spot("spot.gift", V(0, 1.092f, 0));
            return m;
        }

        // ---- the banners of the seven who failed ----

        public static Model Banner(string id, int n)
        {
            var k = New(2.4f); Color main = P.Mix(P.Hex(new uint[] { 0x4E7A96, 0x5E7A3C, 0x8E3A34, 0x8A8272, 0x6A6E84, 0x9A7A3A, 0x8A4A2E }[n]), P.Hex(0x8A8078), 0.35f), sign = P.Mix(P.Hex(0xE6D3A0), P.Hex(0x9A9286), 0.2f);
            float lean = (R(n, 80) - 0.5f) * 13, back = (R(n, 81) - 0.5f) * 10, high = 2.35f + 0.65f * R(n, 82); bool broken = n % 2 == 1;
            // Stones that hold the pole.
            for (int i = 0; i < 6; i++) { k.Use(Cut(i, n + 60)); Vector3 at = Polar(i * 60 + 20 * R(i, n), 0.20f, 0.05f); k.Lump(at, V(0.14f, 0.11f, 0.12f), 0, 0.25f, i + n * 9, true); }
            using (k.At(default, V(back, 0, lean)))
            {
                k.Use(P.Hex(0x6A5040)); k.Tube(new[] { V(0, -0.1f, 0), V(0.012f, 1.1f, 0.01f), V(-0.008f, 2.0f, 0), V(0, high, 0) }, t => Lerp(0.040f, 0.031f, t), 7);
                if (broken) for (int i = 0; i < 4; i++) using (k.At(Polar(i * 90, 0.015f, high), V(R(i, n) * 24 - 12, 0, R(i, n, 2) * 24 - 12))) { k.Use(P.Hex(0xA8845E)); k.Turn(4, 0.017f, -0.02f, 0, 0.09f + 0.12f * R(i, n, 3)); }
                else { k.Use(P.Mix(GoldC, P.Hex(0x6A6050), 0.45f), 0.4f); k.Turn2(V(0, high, 0), 8, 0.030f, 0, 0.050f, 0.05f, 0.022f, 0.10f, 0, 0.26f); }
                // Bar that carries the cloth; on some it hangs down on one side.
                float hang = n == 2 || n == 5 ? 17 : n == 3 ? -9 : 0, barY = high - 0.22f;
                using (k.At(V(0, barY, 0.05f), V(0, 0, hang)))
                {
                    k.Use(P.Hex(0x5E4636)); k.Tube(0.021f, 6, V(-0.46f, 0, 0), V(0.46f, 0, 0)); k.Use(P.Hex(0xB9A27A)); for (int i = 0; i < 3; i++) k.Turn2(V((i - 1) * 0.015f, -0.03f, -0.03f), 6, 0.05f, 0.02f * i, 0.052f, 0.02f * i + 0.012f);
                }
                Quaternion q = Quaternion.Euler(0, 0, hang); float wide = 0.80f, len = Mathf.Min(1.55f, barY - 0.35f);
                k.Bend = p => Mathf.Clamp01((barY - p.y) / len) * 0.28f;
                // Torn strips of the same cloth, each with its own length.
                float[] cuts = { 0, 0.21f + 0.05f * R(n, 84), 0.47f + 0.06f * R(n, 85), 0.72f + 0.05f * R(n, 86), 1 };
                for (int s = 0; s < 4; s++)
                {
                    if ((n * 3 + s) % 11 == 4) continue; float l = len * (0.62f + 0.38f * R(s, n, 87)), split = 0.45f + 0.35f * R(s, n, 88);
                    int nu = 4, nv = 15, strip = s; float u0 = cuts[s], u1 = cuts[s + 1];
                    // Place on the cloth: x 0..1 over the whole width, down 0..1 from the bar to the end of this strip.
                    Vector3 Cloth(float x, float down, float tear, float more)
                    {
                        float apart = Mathf.Max(0, down - split) * (strip - 1.5f) * 0.10f; x = Mathf.Lerp(x, (u0 + u1) * 0.5f, Mathf.Max(0, down - split) * 0.16f);
                        return V(0, barY, 0.05f) + q * V((0.5f - x) * wide, 0, 0) + V(-apart, -l * down * (1 - tear), 0.024f + 0.045f * Mathf.Sin(x * 8 + down * 3 + n) * down + 0.03f * down + more);
                    }
                    Color Old(Color c, float x, float down) => P.Mul(P.Mix(c, P.Hex(0x57504E), 0.45f * Ease((down - 0.5f) * 2) + 0.12f * Noise(V(x * 7, down * 9, n))), 0.94f);
                    k.Sheet(nu, nv, (u, v) => Cloth(Lerp(u0, u1, u), 1 - v, v < 0.01f ? 0.16f * R(Mathf.RoundToInt(u * nu), strip, n) : 0, 0), true, (u, v) => { float x = Lerp(u0, u1, u); return Old(l * (1 - v) < 0.07f || Mathf.Abs(x - 0.5f) * wide > wide * 0.5f - 0.03f ? P.Mix(main, sign, 0.45f) : main, x, 1 - v); });
                    // The sign is sewn on: its edge is followed inside each small square, so that it stays sharp.
                    bool In(Vector2 a) => Sign(n, (a.x - 0.5f) * wide / 0.27f, (len * 0.44f - a.y * l) / 0.27f);
                    int nx = Mathf.CeilToInt((u1 - u0) * wide / 0.030f), ny = 22; var ring = new List<Vector2>();
                    for (int cx = 0; cx < nx; cx++) for (int cy = 0; cy < ny; cy++)
                    {
                        float xa = Lerp(u0, u1, cx / (float)nx), xb = Lerp(u0, u1, (cx + 1f) / nx), ya = (len * 0.44f - 0.32f + 0.64f * cy / ny) / l, yb = (len * 0.44f - 0.32f + 0.64f * (cy + 1) / ny) / l; if (yb > 0.86f || ya < 0) continue;
                        var corner = new[] { new Vector2(xa, ya), new Vector2(xb, ya), new Vector2(xb, yb), new Vector2(xa, yb) }; ring.Clear();
                        for (int e = 0; e < 4; e++)
                        {
                            Vector2 a = corner[e], b2 = corner[(e + 1) % 4]; bool ia = In(a), ib = In(b2); if (ia) ring.Add(a); if (ia == ib) continue;
                            for (int h = 0; h < 7; h++) { Vector2 m2 = (a + b2) * 0.5f; if (In(m2) == ia) a = m2; else b2 = m2; } ring.Add((a + b2) * 0.5f);
                        }
                        if (ring.Count < 3) continue; int first = -1;
                        foreach (Vector2 a in ring) { Vector3 no = Vector3.Cross(Cloth(a.x + 0.01f, a.y, 0, 0) - Cloth(a.x - 0.01f, a.y, 0, 0), Cloth(a.x, a.y + 0.01f, 0, 0) - Cloth(a.x, a.y - 0.01f, 0, 0)).normalized; if (no.z < 0) no = -no; int at = k.Vert(Cloth(a.x, a.y, 0, 0.006f), no, Old(sign, a.x, a.y)); if (first < 0) first = at; }
                        for (int t = 1; t + 1 < ring.Count; t++) k.Tri(first, first + t, first + t + 1);
                    }
                }
                k.Bend = null;
            }
            k.Use(P.Mix(Moss, P.Grass, 0.4f)); for (int i = 0; i < 5; i++) k.Lump(Polar(i * 72 + 10, 0.27f), V(0.12f, 0.05f, 0.09f), 0, 0.2f, i);
            k.Darken(0.7f, true, 40, 0.5f);
            return new Model(id, k);
        }

        // The sign of each of the seven gifts as a simple shape. x, y about -1..1.
        static bool Sign(int n, float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x);
            switch (n)
            {
                case 0: return r < 1.05f && Mathf.Repeat(r * 1.9f - a / (2 * Mathf.PI), 1) < 0.42f;                                                     // storm
                case 1: return y > -1 && y < 1 && (Mathf.Abs(x) < 0.10f || y > -0.6f && Mathf.Abs(Mathf.Abs(x) - 0.36f - 0.28f * Mathf.Sin(y * 3)) < 0.17f);   // ear of grain
                case 2: return Mathf.Abs(x) < 0.95f && Mathf.Repeat(y - Mathf.Abs(x) * 0.8f, 0.62f) < 0.27f && y < 1.1f && y > -0.9f;                    // ranks
                case 3: return Mathf.Abs(x) < 0.85f && y > -0.95f && y < 0.95f && !(Mathf.Abs(x) < 0.36f && y < 0.30f + (0.36f - Mathf.Abs(x)) * 0.4f) && !(y > 0.65f && Mathf.Repeat(x + 0.14f, 0.56f) > 0.30f);   // gate
                case 4: return y < 0.36f && y > -1.15f && Mathf.Abs(x) < Mathf.Min(0.17f, (y + 1.15f) * 0.45f) || Mathf.Abs(y - 0.46f) < 0.10f && Mathf.Abs(x) < 0.52f || y > 0.5f && y < 0.86f && Mathf.Abs(x) < 0.09f || x * x + (y - 0.97f) * (y - 0.97f) < 0.030f;   // sword, point down
                case 5: return Mathf.Abs(y) < 0.98f && Mathf.Abs(x) < 0.16f + 0.68f * Mathf.Abs(y);                                                       // hourglass
                default: return y > -0.95f && y < 1.15f && Mathf.Abs(x + 0.12f * Mathf.Sin(y * 4)) < 0.72f * Mathf.Sqrt(Mathf.Max(0, (y + 0.95f) * 0.9f)) * (1.15f - y) * 0.62f;       // flame
            }
        }

        static void Turn2(this Kit k, Vector3 at, int sides, params float[] profile) { using (k.At(at)) k.Turn(sides, profile); }

        // ---- the gifts ----

        static Model Halo(string name, float r, Color c, float weak = 0.55f) { var k = new Kit { Bottom = 1, Top = 1, Layer = 4 }; k.Use(c, 0, weak); k.Ball(default, r, 14, 9); return new Model(name, k); }
        static Transform Child(GameObject go, string n) => go.transform.Find(n);

        public static Model Gift(string id, int n)
        {
            switch (n) { case 1: return Storm(id); case 2: return Bowl(id); case 3: return Horn(id); case 4: return Gate(id); case 5: return Helmet(id); case 6: return Hourglass(id); default: return Candle(id); }
        }

        static Model Storm(string id)
        {
            var k = New(0); k.Use(P.Hex(0x5E4030), 0.2f); k.Turn(28, 0, 0, 0.084f, 0, 0.092f, 0.008f, 0.092f, 0.018f, 0.080f, 0.026f, 0, 0.026f);
            k.Use(GoldC, 0.9f); k.Turn(28, 0.0925f, 0.010f, 0.0955f, 0.013f, 0.0925f, 0.016f); k.Turn(28, 0.080f, 0.026f, 0.080f, 0.031f, 0.072f, 0.031f, 0.072f, 0.026f); k.Turn2(V(0, 0.232f, 0), 14, 0.013f, 0, 0.018f, 0.006f, 0.008f, 0.012f, 0.012f, 0.020f, 0, 0.030f);
            k.Use(P.Hex(0x3F5A3E)); k.Lump(V(0, 0.027f, 0), V(0.068f, 0.012f, 0.066f), 1, 0.3f, 4, false, 3); k.Use(P.Hex(0xE8DEC8)); k.Box(V(0.030f, 0.043f, 0.016f), V(0.012f, 0.014f, 0.012f), 0, 0.9f); k.Use(P.Tile); k.Box(V(0.030f, 0.053f, 0.016f), V(0.016f, 0.009f, 0.016f), 0, 0.05f, 1);      // a tiny house below the storm
            k.Darken(0.6f, true, 30, 0.6f);
            k.Layer = 2; k.Use(P.Hex(0xBFEFFF), 0, 0.15f); k.Turn(28, 0.076f, 0.030f, 0.0765f, 0.100f, 0.076f, 0.150f, 0.066f, 0.192f, 0.044f, 0.220f, 0.016f, 0.233f, 0, 0.234f);
            var m = new Model(id, k);
            var s = new Kit { Grain = 0 };
            for (int i = 0; i < 9; i++) { s.Use(P.Mix(P.Hex(0x3E4A78), P.Hex(0x8FA6D8), R(i, 100))); s.Lump(Polar(i * 40, 0.030f + 0.014f * R(i, 101), 0.165f + 0.022f * R(i, 102)), V(0.026f, 0.017f, 0.024f), 1, 0.25f, i, false, 2.4f); }
            for (int i = 0; i < 4; i++) { s.Layer = 3; s.Use(P.Wind, 0, 0.15f); float a0 = i * 90; s.Sheet(26, 1, (u, v) => { float y = Lerp(0.045f, 0.165f, u), r = 0.006f + 0.045f * Mathf.Pow(u, 1.5f), a = a0 + u * 520; return Polar(a, r, y + (v - 0.5f) * 0.013f); }); for (int q = s.Uv.Count - 27 * 4; q < s.Uv.Count; q++) s.Uv[q] = new Vector2(s.Uv[q].y, s.Uv[q].x); s.Layer = 0; s.Use(P.Hex(0xE6FBFF), 0, 0.8f); s.Tube(Path(20, u => Polar(a0 + 20 + u * 500, 0.006f + 0.044f * Mathf.Pow(u, 1.5f), Lerp(0.048f, 0.160f, u))), t => 0.0011f * Mathf.Sin(t * 3.0f + 0.1f), 4); }
            m.Add(new Model("storm", s));
            var b = new Kit { Bottom = 1, Top = 1 }; b.Use(P.Hex(0xFFF6C8), 0, 1); b.Plate(Kit.Pts(0.002f, 0.158f, -0.012f, 0.112f, -0.002f, 0.114f, -0.008f, 0.066f, 0.014f, 0.124f, 0.004f, 0.121f, 0.012f, 0.158f), 0.002f); m.Add(new Model("bolt", b)); m.Add(Halo("light", 0.085f, P.Hex(0x9FD8FF), 0.62f), V(0, 0.13f, 0));
            m.After = go => { Transform storm = Child(go, "storm"), bolt = Child(go, "bolt"), light = Child(go, "light"); Mover.On(go, t => { storm.localRotation = Quaternion.Euler(0, t * 95, 0); float q = Mathf.Repeat(t, 2.7f); bool on = q < 0.09f || q > 0.17f && q < 0.27f; bolt.localScale = on ? Vector3.one : Vector3.one * 0.001f; bolt.localRotation = Quaternion.Euler(0, Mathf.Floor(t / 2.7f) * 137, 0); light.localScale = Vector3.one * (on ? 1.1f : 0.72f + 0.06f * Mathf.Sin(t * 3)); }); };
            return m;
        }

        static Vector3[] Path(int n, Func<float, Vector3> f) { var p = new Vector3[n]; for (int i = 0; i < n; i++) p[i] = f(i / (n - 1f)); return p; }

        static Kit Kernel() { var g = New(0); g.Use(P.Hex(0xF0B84A), 0.2f, 0.1f); g.Ball(default, V(0.0042f, 0.0040f, 0.0075f), 6, 4); return g; }

        static Model Bowl(string id)
        {
            var k = New(20); k.Use(P.Hex(0x8A5632), 0.25f); k.Turn(28, 0, 0, 0.042f, 0, 0.044f, 0.010f, 0.036f, 0.016f, 0.066f, 0.032f, 0.092f, 0.060f, 0.100f, 0.090f, 0.097f, 0.094f, 0.091f, 0.090f, 0.080f, 0.062f);
            k.Use(GoldC, 0.8f); k.Turn(28, 0.0935f, 0.060f, 0.0985f, 0.066f, 0.1005f, 0.074f, 0.0985f, 0.076f); k.Use(P.Hex(0x5E7A3C), 0.2f); for (int i = 0; i < 12; i++) using (k.At(Polar(i * 30, 0.0835f, 0.050f), V(35, i * 30, 45))) k.Box(default, V(0.010f, 0.010f, 0.004f));
            k.Use(P.Hex(0xD99A34)); k.Ball(V(0, 0.070f, 0), V(0.090f, 0.062f, 0.090f), 20, 8, 0.52f, 1);
            for (int i = 0; i < 120; i++) { float a = i * 137.5f, r = 0.088f * Mathf.Sqrt(i / 120f), y = 0.070f + 0.062f * Mathf.Sqrt(Mathf.Max(0, 1 - r * r / 0.0081f)); k.Use(P.Mix(P.Hex(0xF2C25A), P.Hex(0xC98428), R(i, 110)), 0.2f); using (k.At(Polar(a, r, y), V(R(i, 111) * 60 - 30, R(i, 112) * 360, 0))) k.Lump(default, V(0.0042f, 0.0040f, 0.0078f), 0, 0, 1); }
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60 + 15; Vector3 foot = Polar(a, 0.030f, 0.10f), top = Polar(a, 0.070f + 0.02f * (i % 2), 0.205f + 0.030f * R(i, 113)), mid = Vector3.Lerp(foot, top, 0.5f) + V(0, 0.018f, 0); k.Use(P.Hex(0xB8A04A)); var stem = new[] { foot, mid, top }; k.Tube(stem, t => 0.0018f, 4);
                Vector3 way = (top - mid).normalized; for (int g = 0; g < 7; g++) { k.Use(P.Mix(P.Hex(0xF2C25A), P.Hex(0xD79A34), R(i, g, 114))); using (k.At(top - way * (0.040f - g * 0.0068f) + Quaternion.AngleAxis(g * 180 + 40, way) * Vector3.Cross(way, V(0.3f, 0, 1)).normalized * 0.0052f, Quaternion.LookRotation(way))) k.Lump(default, V(0.0040f, 0.0040f, 0.0078f), 0, 0, 1); }
            }
            k.Darken(0.7f, true, 30, 0.55f);
            var m = new Model(id, k); for (int i = 0; i < 9; i++) m.Add(new Model("grain." + i, Kernel()));
            m.After = go =>
            {
                var g = new Transform[9]; for (int i = 0; i < 9; i++) g[i] = Child(go, "grain." + i);
                Mover.On(go, t =>
                {   // Grains well up in the middle, roll over the rim and fall. The bowl never gets emptier.
                    for (int i = 0; i < 9; i++)
                    {
                        float q = Mathf.Repeat(t * 0.32f + i / 9f, 1), a = i * 40 * 7 + Mathf.Floor(t * 0.32f + i / 9f) * 97; Vector3 p;
                        if (q < 0.62f) { float r = 0.104f * Mathf.Pow(q / 0.62f, 1.3f); p = Polar(a, r, 0.078f + 0.062f * Mathf.Sqrt(Mathf.Max(0, 1 - r * r / 0.0110f))); } else { float f = (q - 0.62f) / 0.38f; p = Polar(a, 0.104f + 0.022f * f, 0.090f - 0.088f * f * f); }
                        g[i].localPosition = p; g[i].localRotation = Quaternion.Euler(q * 900, a, 0); g[i].localScale = Vector3.one * Mathf.Clamp01(Mathf.Min(q * 12, (1 - q) * 14));
                    }
                });
            };
            return m;
        }

        static Model Horn(string id)
        {
            var k = New(24); Vector3[] line = Path(18, u => { float a = Lerp(-2.55f, 0.42f, u); return V(Mathf.Cos(a) * 0.088f, 0.138f + Mathf.Sin(a) * 0.088f + 0.018f * u, 0.010f * Mathf.Sin(u * 3)); });
            Color horn = P.Hex(0xE6D3A8); k.Use(horn, 0.45f); k.Tube(line, t => Lerp(0.0085f, 0.040f, Mathf.Pow(t, 1.35f)), 14, t => t < 0.12f ? P.Hex(0x4A3428) : P.Mix(P.Hex(0x7A5638), horn, Ease((t - 0.1f) * 1.7f)), 1, default, false);
            void Ring2(float t, float more, float half) { float s = t * 17; int i = Mathf.Min(16, (int)s); Vector3 c = Vector3.Lerp(line[i], line[i + 1], s - i), way = (line[i + 1] - line[i]).normalized; float r = Lerp(0.0085f, 0.040f, Mathf.Pow(t, 1.35f)) + more; using (k.At(c, Quaternion.FromToRotation(Vector3.up, way))) k.Turn(16, r - 0.004f, -half, r, -half * 0.6f, r + 0.0012f, 0, r, half * 0.6f, r - 0.004f, half); }
            k.Use(GoldC, 0.9f); Ring2(0.03f, 0.0040f, 0.007f); Ring2(0.36f, 0.0022f, 0.006f); Ring2(0.66f, 0.0024f, 0.008f); Ring2(0.99f, 0.0050f, 0.007f);
            { Vector3 way = (line[17] - line[16]).normalized; using (k.At(line[17] - way * 0.012f, Quaternion.FromToRotation(Vector3.up, way))) { k.Use(P.Hex(0x4A2A1E)); k.Turn(14, 0.041f, 0.011f, 0.022f, -0.016f, 0, -0.022f); } }
            // Red cord with tassels and a small stand.
            k.Use(P.Red); k.Tube(Path(12, u => Vector3.Lerp(line[6], line[11], u) + V(0, -0.055f * Mathf.Sin(u * Mathf.PI), 0.020f)), t => 0.0036f, 5); for (int s = 0; s < 2; s++) { Vector3 a = line[s == 0 ? 6 : 11] + V(0, -0.012f, 0.026f); float g = s == 0 ? 0.55f : 1; k.Tube(0.0032f, 4, a, a + V(0, -0.022f * g, 0.003f)); k.Tube(0.0050f, 0.0095f, 6, a + V(0, -0.022f * g, 0.003f), a + V(0, -0.048f * g, 0.004f)); }
            k.Use(P.Hex(0x5E4030), 0.15f); k.Box(V(0, 0.007f, 0), V(0.150f, 0.014f, 0.070f), 0.004f); for (int s = -1; s <= 1; s += 2) { k.Beam(V(s * 0.040f, 0.010f, 0), V(s * 0.040f, 0.062f, 0), 0.014f, 0.020f, 0.003f); k.Beam(V(s * 0.040f, 0.055f, -0.014f), V(s * 0.040f, 0.078f, -0.024f), 0.012f, 0.008f); k.Beam(V(s * 0.040f, 0.055f, 0.014f), V(s * 0.040f, 0.078f, 0.024f), 0.012f, 0.008f); }
            k.Darken(0.7f, true, 34, 0.55f);
            var m = new Model(id, k); Vector3 end = line[17], dir = (line[17] - line[15]).normalized;
            for (int i = 0; i < 3; i++) { var w = new Kit { Bottom = 1, Top = 1, Layer = 1 }; w.Use(P.Hex(0xFFB06A), 0, 0.45f); w.Turn(28, 0.042f, 0, 0.0445f, 0.0015f, 0.042f, 0.003f, 0.0395f, 0.0015f, 0.042f, 0); m.Add(new Model("call." + i, w) { }, end, default).Rot = Quaternion.FromToRotation(Vector3.up, dir); }
            m.After = go => { var w = new Transform[3]; for (int i = 0; i < 3; i++) w[i] = Child(go, "call." + i); Mover.On(go, t => { for (int i = 0; i < 3; i++) { float q = Mathf.Repeat(t / 2.6f - i * 0.12f, 1), on = q < 0.5f ? 1 : 0.0001f; w[i].localPosition = end + dir * (q * 0.13f); w[i].localScale = V(1 + q * 1.5f, 1 - q * 1.9f > 0.05f ? 1 - q * 1.9f : 0.05f, 1 + q * 1.5f) * on; } }); };
            return m;
        }

        static Model Gate(string id)
        {
            var k = New(22); int c = 0;
            k.Use(Cut(1, 120)); k.Box(V(0, 0.010f, 0), V(0.215f, 0.020f, 0.110f), 0.005f);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 0.074f; for (int i = 0; i < 6; i++) { k.Use(P.Mul(Cut(i + c, s + 121), 1.05f)); k.Box(V(x, 0.034f + i * 0.0275f, 0), V(0.060f - (i % 2) * 0.002f, 0.0265f, 0.074f - (i % 2) * 0.002f), 0.004f); }
                k.Use(Cut(3, s + 130)); k.Box(V(x, 0.190f, 0), V(0.072f, 0.014f, 0.086f), 0.004f); for (int i = 0; i < 6; i++) { k.Use(Cut(i, s + 131)); k.Box(V(x + (i % 3 - 1) * 0.026f, 0.206f, i < 3 ? -0.033f : 0.033f), V(0.017f, 0.020f, 0.017f), 0.003f); }
                k.Use(P.Hex(0xFFD27A), 0, 1); k.Box(V(x, 0.140f, 0.0375f), V(0.009f, 0.022f, 0.002f)); k.Box(V(x, 0.140f, -0.0375f), V(0.009f, 0.022f, 0.002f)); k.Use(P.Red); k.Box(V(x, 0.088f, 0.0385f), V(0.022f, 0.046f, 0.002f)); k.Use(GoldC, 0.6f); using (k.At(V(x, 0.092f, 0.0400f))) k.Plate(Room.Star(4, 0.008f, 0.003f), 0.001f);
            }
            for (int i = 0; i < 5; i++) { float a = -72 + i * 36; using (k.At(V(0, 0.108f, 0), V(0, 0, -a))) { k.Use(i == 2 ? GoldC : Cut(i, 134), i == 2 ? 0.6f : 0); k.Box(V(0, 0.049f, 0), V(0.029f, 0.021f, 0.060f), 0.003f, 1.25f); } } k.Use(Cut(5, 135)); k.Box(V(0, 0.176f, 0), V(0.100f, 0.016f, 0.056f), 0.003f); for (int i = 0; i < 3; i++) k.Box(V((i - 1) * 0.030f, 0.191f, 0.018f), V(0.017f, 0.016f, 0.014f), 0.002f);
            k.Use(P.Hex(0x6A4630)); for (int s = -1; s <= 1; s += 2) using (k.At(V(s * 0.042f, 0.062f, 0.030f), V(0, s * 62, 0))) { k.Box(V(-s * 0.018f, 0, 0), V(0.036f, 0.082f, 0.006f), 0.002f); k.Use(P.SteelDark, 0.6f); for (int i = -1; i <= 1; i += 2) k.Box(V(-s * 0.018f, i * 0.024f, 0), V(0.034f, 0.006f, 0.008f)); k.Use(P.Hex(0x6A4630)); }
            k.Darken(0.9f, true, 34, 0.45f);
            var m = new Model(id, k); var g = new Kit { Bottom = 1, Top = 1 }; g.Use(P.Hex(0xFFE7A8), 0, 1); g.Plate(Arched(0.034f, 0.062f), 0.004f); var l = m.Add(new Model("inside", g), V(0, 0.022f, 0)); m.Add(Halo("light", 0.092f, P.Hex(0xFFC45A), 0.55f), V(0, 0.082f, 0));
            m.After = go => { Transform h = Child(go, "light"); Mover.On(go, t => h.localScale = Vector3.one * (1 + 0.10f * Mathf.Sin(t * 1.6f))); };
            return m;
        }

        static Vector2[] Arched(float half, float straight) { var p = new Vector2[11]; p[0] = new Vector2(half, 0); for (int i = 0; i < 9; i++) { float a = i * Mathf.PI / 8; p[1 + i] = new Vector2(Mathf.Cos(a) * half, straight + Mathf.Sin(a) * half); } p[10] = new Vector2(-half, 0); return p; }

        static Model Helmet(string id)
        {
            var k = New(0); Color steel = P.Hex(0xB4BCC9);
            k.Use(P.Hex(0x5E4030), 0.15f); k.Turn(20, 0, 0, 0.060f, 0, 0.064f, 0.006f, 0.058f, 0.014f, 0.020f, 0.018f, 0.016f, 0.060f, 0, 0.060f);
            // Bowl, face plate, neck guard: one clay form with slits cut out.
            float F(Vector3 p)
            {
                float d = Sdf.Egg(p, V(0, 0.142f, -0.004f), V(0.070f, 0.076f, 0.082f)); d = Sdf.Join(d, Sdf.Egg(p, V(0, 0.092f, 0.008f), V(0.058f, 0.062f, 0.070f)), 0.030f); d = Mathf.Max(d, 0.042f + 0.020f * Mathf.Clamp01(p.z / 0.06f) - p.y - 0.018f * Mathf.Clamp01(-p.z / 0.05f));
                return d;
            }
            k.Use(steel, 0.9f); k.Clay(F, Kit.Lines(-0.084f, 0.084f, 0.0098f), Kit.Lines(0.016f, 0.230f, 0.0098f), Kit.Lines(-0.096f, 0.096f, 0.0098f), (p, n) => P.Mul(steel, 0.80f + 0.28f * Mathf.Clamp01((p.y - 0.05f) / 0.15f)));
            Vector3 Face(float x, float y, float more) { Vector3 p = V(x, y, 0.12f); for (int i = 0; i < 40; i++) p.z -= F(p) * 0.8f; p.z += more; return p; }
            // Slits: a dark edge and behind it the light. They lie on the steel, so their edge is clean.
            for (int layer = 0; layer < 2; layer++)
            {
                float g = layer == 0 ? 0.0032f : 0, more = 0.0008f + 0.0008f * layer; if (layer == 0) k.Use(P.Hex(0x4A3A34), 0.4f); else k.Use(P.Hex(0xFFD27A), 0, 1);
                k.Sheet(18, 2, (u, v) => { float x = Lerp(1, -1, u) * (0.047f + g), a = Mathf.Abs(x), half = (0.0082f + g) * Mathf.Sqrt(Mathf.Max(0.05f, 1 - Mathf.Pow(a / (0.0475f + g), 6))); return Face(x, 0.130f - a * 0.12f + (v - 0.5f) * 2 * half, more); });
                k.Sheet(2, 10, (u, v) => Face(Lerp(1, -1, u) * (0.0056f + g) * (0.7f + 0.3f * v), Lerp(0.064f - g, 0.124f, v), more));
                for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 4; i++) { float x0 = s * (0.021f + (i % 2) * 0.009f), y0 = 0.100f - i * 0.0085f; k.Sheet(3, 3, (u, v) => Face(x0 + (0.5f - u) * 2 * (0.0024f + g * 0.5f), y0 + (v - 0.5f) * 2 * (0.0024f + g * 0.5f), more)); }
            }
            // Gold: brow, middle ridge, rivets. Red crest.
            k.Use(GoldC, 0.9f); k.Tube(Path(25, u => { float a = Lerp(-Mathf.PI, Mathf.PI, u); return V(Mathf.Sin(a) * 0.0703f, 0.146f + 0.006f * Mathf.Cos(a), Mathf.Cos(a) * 0.0825f - 0.004f); }), t => 0.0036f, 6); k.Tube(Path(14, u => { float a = Lerp(0.05f, 2.7f, u); return V(0, 0.142f + Mathf.Sin(a) * 0.0775f, Mathf.Cos(a) * 0.0835f - 0.004f); }), t => 0.0048f, 6); for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 3; i++) k.Ball(V(s * (0.0585f - i * 0.003f), 0.100f - i * 0.018f, 0.030f), 0.0034f, 6, 4);
            k.Use(P.Hex(0xC23A2E)); k.Sheet(14, 4, (u, v) => { float a = Lerp(0.30f, 2.95f, u), r = 0.083f + v * (0.040f + 0.012f * Mathf.Sin(u * 3.1f)); return V(0.003f * Mathf.Sin(u * 30) * v, 0.142f + Mathf.Sin(a) * r * 0.95f, Mathf.Cos(a) * r - 0.004f - 0.022f * v * u); }, true, (u, v) => P.Mul(P.Hex(0xC23A2E), 0.7f + 0.45f * v + 0.12f * Mathf.Sin(u * 40)));
            k.Darken(0.5f, true, 34, 0.6f);
            var m = new Model(id, k); m.Add(Halo("light", 0.075f, P.Hex(0xFFB84A), 0.50f), V(0, 0.122f, 0.060f));
            m.After = go => { Transform h = Child(go, "light"); Mover.On(go, t => h.localScale = Vector3.one * (0.92f + 0.12f * Mathf.Sin(t * 2.1f) + 0.05f * Noise(V(t * 4, 0, 0)))); };
            return m;
        }

        static Model Hourglass(string id)
        {
            var k = New(20); Color wood = P.Hex(0x5E3A2A);
            for (int s = 0; s < 2; s++) using (k.At(V(0, s == 0 ? 0 : 0.250f, 0), Quaternion.identity, V(1, s == 0 ? 1 : -1, 1))) { k.Use(wood, 0.3f); k.Turn(24, 0, 0, 0.066f, 0, 0.070f, 0.005f, 0.070f, 0.012f, 0.060f, 0.018f, 0, 0.018f); k.Use(GoldC, 0.9f); k.Turn(24, 0.0702f, 0.006f, 0.0728f, 0.0085f, 0.0702f, 0.011f); k.Turn(24, 0.050f, 0.018f, 0.050f, 0.023f, 0.043f, 0.025f); }
            for (int i = 0; i < 4; i++) using (k.At(Polar(i * 90 + 45, 0.057f))) { k.Use(GoldC, 0.8f); k.Turn(8, 0.0045f, 0.016f, 0.0052f, 0.022f, 0.0036f, 0.045f, 0.0036f, 0.110f, 0.0072f, 0.125f, 0.0036f, 0.140f, 0.0036f, 0.205f, 0.0052f, 0.228f, 0.0045f, 0.234f); }
            k.Darken(0.6f, true, 30, 0.6f);
            float G(float y) { float t = Mathf.Abs(y - 0.125f) / 0.102f; return Mathf.Max(0.0042f, 0.046f * Mathf.Pow(Mathf.Sin(Mathf.Clamp01(t) * 2.25f + 0.02f), 0.95f) * (t > 0.92f ? 0.96f : 1)); }
            var glass = new Vector2[27]; for (int i = 0; i < 27; i++) { float y = Lerp(0.024f, 0.226f, i / 26f); glass[i] = new Vector2(G(y) + 0.0015f, y); }
            k.Layer = 2; k.Use(P.Hex(0xCFEFFF), 0, 0.2f); k.Turn(glass, 24);
            var m = new Model(id, k); Color sand = P.Hex(0xF2C04E);
            Kit Sand(bool top)
            {   // Fills one bulb. The scale of Y shows how much is in it, from the flat end.
                var q = new Kit { Bottom = 1, Top = 1 }; q.Use(sand, 0.2f, 0.45f); var p = new Vector2[10]; for (int i = 0; i < 10; i++) { float y = Lerp(0.0245f, 0.112f, i / 9f); p[i] = new Vector2(i == 9 ? 0 : G(y) * 0.95f, y - 0.0245f); }
                using (q.At(default, Quaternion.identity, V(1, top ? -1 : 1, 1))) q.Turn(p, 18, t => P.Mix(P.Hex(0xE09A34), P.Hex(0xFFD878), t)); return q;
            }
            m.Add(new Model("low", Sand(false)), V(0, 0.0245f, 0)); m.Add(new Model("high", Sand(true)), V(0, 0.2255f, 0));
            for (int i = 0; i < 10; i++) { var g = new Kit(); g.Use(P.Hex(0xFFDF8A), 0, 0.8f); g.Lump(default, Vector3.one * 0.0021f, 0, 0, 1); m.Add(new Model("grain." + i, g)); }
            m.Add(Halo("light", 0.070f, P.Hex(0xFFC94E), 0.72f), V(0, 0.125f, 0));
            m.After = go =>
            {
                Transform low = Child(go, "low"), high = Child(go, "high"); var g = new Transform[10]; for (int i = 0; i < 10; i++) g[i] = Child(go, "grain." + i);
                Mover.On(go, t =>
                {   // The sand runs upward for ten seconds, then it is still, then it begins again.
                    float q = Mathf.Repeat(t, 13), f = q < 11 ? Ease(q / 11) : Ease((13 - q) / 2); bool runs = q < 11 && f > 0.01f && f < 0.99f;
                    low.localScale = V(1, 1 - 0.86f * f, 1); high.localScale = V(1, 0.14f + 0.86f * f, 1);
                    for (int i = 0; i < 10; i++) { float r = Mathf.Repeat(t * 0.55f + i * 0.1f, 1), y = Lerp(0.055f, 0.195f, r), w = Mathf.Max(0, Mathf.Abs(y - 0.125f) - 0.015f) * 0.12f; g[i].localPosition = V(Mathf.Sin(i * 2.4f) * w, y, Mathf.Cos(i * 2.4f) * w); g[i].localScale = Vector3.one * (runs ? 1 : 0.001f); }
                });
            };
            return m;
        }

        static Model Candle(string id)
        {
            var k = New(20); Color wax = P.Hex(0xF1E2C4);
            k.Use(P.Hex(0xB98A3E), 0.8f); k.Turn(26, 0, 0, 0.050f, 0, 0.078f, 0.010f, 0.082f, 0.020f, 0.078f, 0.021f, 0.070f, 0.012f, 0.040f, 0.009f, 0.036f, 0.012f, 0.034f, 0.034f, 0.029f, 0.034f, 0.029f, 0.016f); k.Tube(Path(12, u => { float a = Lerp(-2.5f, 2.5f, u); return V(0.098f + Mathf.Cos(a) * 0.022f, 0.022f + Mathf.Sin(a) * 0.018f, 0); }), t => 0.0040f, 6);
            float F(Vector3 p) { float a = Mathf.Atan2(p.x, p.z), r = new Vector2(p.x, p.z).magnitude, d = Mathf.Max(r - 0.0262f - 0.0014f * Noise(V(a * 1.5f, p.y * 30, 0)), Mathf.Max(0.016f - p.y, p.y - 0.158f - 0.007f * Mathf.Sin(a + 0.6f) - 0.004f * Mathf.Sin(a * 3))); for (int i = 0; i < 6; i++) { float q = i * 63 + 14 * R(i, 140), l = 0.030f + 0.070f * R(i, 141); d = Sdf.Join(d, Sdf.Rod(p, Polar(q, 0.0262f, 0.152f), Polar(q, 0.0278f, 0.152f - l), 0.0042f, 0.0062f), 0.006f); } return Sdf.Cut(d, Sdf.Egg(p, V(0, 0.164f, 0), V(0.020f, 0.014f, 0.020f)), 0.005f); }
            k.Use(wax, 0.35f); k.Clay(F, Kit.Lines(-0.042f, 0.042f, 0.0066f), Kit.Lines(0.008f, 0.176f, 0.0088f), Kit.Lines(-0.042f, 0.042f, 0.0066f), (p, n) => { k.Emit = 0.28f * Ease((p.y - 0.09f) / 0.07f); return P.Mix(P.Hex(0xDCC49A), P.Hex(0xFFE2B0), Ease(p.y / 0.16f)); });
            k.Use(P.Hex(0x2A2020)); k.Tube(0.0016f, 5, V(0, 0.150f, 0), V(0.0005f, 0.160f, 0), V(0.002f, 0.170f, 0)); k.Darken(0.7f, true, 34, 0.55f);
            var m = new Model(id, k); m.Add(new Model("flame", Fire.Flame(0.066f, 0.0145f)) { After = go => Fire.Burn(go, 1, true) }, V(0.002f, 0.168f, 0));
            var ember = new Kit(); ember.Use(P.Fire, 0, 1); ember.Ball(default, 0.0026f, 6, 4); m.Add(new Model("ember", ember), V(0.002f, 0.171f, 0));
            return m;
        }
    }
}
