// All buildings. Door at -Z. ".1" = Hearth Age (thatch, wood), ".2" = Banner Age (tiles, stone, banners).
using System;
using UnityEngine;
using static CM.Art.Num;

namespace CM.Art
{
    internal static partial class Buildings
    {
        internal static Kit New(float grain = 0.8f) => new Kit { Grain = grain };
        static float R(int a, int b = 0, int c = 0) => Hash(a, b, c);
        internal static readonly Color WindowLight = P.Hex(0xFFC25E), Stone = P.Hex(0xA39A8C), StoneDark = P.Hex(0x7B7470);

        // ---- parts ----

        /// Roof tile or bundle of straw: only the sides that can be seen. 8 triangles. Lies in X and Z, thick to +Y, open edge at -Z.
        internal static void Shingle(Kit k, Vector3 c, float w, float l, float h, float lift)
        {
            float x = w * 0.5f, z = l * 0.5f;
            Vector3 a = c + V(-x, 0, -z), b = c + V(x, 0, -z), a1 = c + V(-x, h, -z), b1 = c + V(x, h, -z), a2 = c + V(-x, lift, z), b2 = c + V(x, lift, z), a3 = c + V(-x, 0, z), b3 = c + V(x, 0, z);
            Color main = k.Paint;
            void Face(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 n, float s0, float s1)
            { int i = k.Vert(p0, n, P.Mul(main, s0)); k.Vert(p1, n, P.Mul(main, s0)); k.Vert(p2, n, P.Mul(main, s1)); k.Vert(p3, n, P.Mul(main, s1)); k.Quad(i, i + 3, i + 2, i + 1); }
            Face(a1, b1, b2, a2, V(0, 1, -0.05f), 1.12f, 0.80f);
            Face(a, b, b1, a1, V(0, 0.25f, -1), 0.70f, 1.0f);
            Face(a3, a, a1, a2, V(-1, 0.2f, 0), 0.75f, 0.85f);
            Face(b, b3, b2, b1, V(1, 0.2f, 0), 0.75f, 0.85f);
        }

        /// Thick layers of straw with a ragged lower edge. Lies in X and Z like a Shingle, lower edge at z = 0.
        internal static void Straw(Kit k, float width, float slope, int layers, int seed, Color main)
        {
            int cols = Mathf.Clamp((int)(width / 0.34f), 8, 30);
            // Profile of one layer: under the edge, the edge, half way up.
            var z = new float[layers * 3 + 1]; var h = new float[z.Length]; var edge = new int[z.Length];
            for (int r = 0; r < layers; r++)
            {
                float l = slope / layers;
                z[r * 3] = r * l + 0.04f; h[r * 3] = r == 0 ? -0.10f : 0.20f; edge[r * 3] = 1;
                z[r * 3 + 1] = r * l - 0.10f; h[r * 3 + 1] = 0.36f; edge[r * 3 + 1] = 2;
                z[r * 3 + 2] = (r + 0.55f) * l; h[r * 3 + 2] = 0.34f; edge[r * 3 + 2] = 0;
            }
            z[z.Length - 1] = slope; h[h.Length - 1] = 0.24f;
            for (int i = 0; i < cols * 2; i++) { float x = (R(i, seed, 11) - 0.5f) * width * 0.97f; int r = i % layers; k.Use(P.Mix(main, i % 3 == 0 ? P.ThatchDark : P.Hex(0xE6C67A), 0.5f * R(i, seed, 12))); using (k.At(V(x, 0.20f, r * slope / layers + 0.02f), V(-96 - 16 * R(i, seed, 13), 0, 30 * R(i, seed, 14) - 15))) k.Turn(4, 0.055f, -0.16f, 0.045f, 0.06f, 0, 0.24f + 0.14f * R(i, seed, 15)); }
            k.Use(main);
            k.Sheet(cols + 2, z.Length - 1, (u, v) =>
            {
                int c = Mathf.RoundToInt(u * (cols + 2)), i = Mathf.RoundToInt(v * (z.Length - 1));
                bool end = c == 0 || c == cols + 2;
                float x = (Mathf.Clamp(c - 1, 0, cols) / (float)cols - 0.5f) * width + (end ? (c == 0 ? 0.05f : -0.05f) : 0);
                float ragged = edge[i] > 0 ? (R(c, seed, i / 3) - 0.6f) * 0.26f : 0;
                return V(x, end ? -0.10f : h[i] + (R(c, seed + 7, i) - 0.5f) * 0.05f, z[i] + ragged);
            }, false, (u, v) =>
            {
                int c = Mathf.RoundToInt(u * (cols + 2)), i = Mathf.RoundToInt(v * (z.Length - 1));
                float w = R(c, seed + 3, i / 3);
                Color straw = P.Mix(main, w > 0.5f ? P.Hex(0xE6C67A) : P.ThatchDark, Mathf.Abs(w - 0.5f) * 1.1f);
                return P.Mul(straw, edge[i] == 1 ? 0.50f : edge[i] == 2 ? 1.12f : 0.86f);
            });
        }

        /// Roof with two sides, ridge along X. eave = height of the lower edge, span over Z.
        internal static void Gable(Kit k, float length, float span, float eave, float rise, float over, bool tiles, int rows, int cols, int seed, Color? colour = null)
        {
            float half = span * 0.5f + over, drop = rise * over / (span * 0.5f);
            float slope = Mathf.Sqrt(half * half + (rise + drop) * (rise + drop)), angle = Mathf.Atan2(rise + drop, half) * Mathf.Rad2Deg;
            Color main = colour ?? (tiles ? Rich ? Slate : P.Tile : P.Thatch), lightTile = Rich ? P.Hex(0x7F95AC) : P.Hex(0xD9824E), darkTile = Rich ? SlateDark : P.Hex(0x7E3128); int first = k.Pos.Count; Matrix4x4 here = k.Here, back = here.inverse;
            for (int side = 0; side < 2; side++)
                using (k.At(V(0, eave - drop, 0), V(0, side * 180, 0)))
                using (k.At(V(0, 0, -half), V(-angle, 0, 0)))
                {
                    // Boards under the cover close every gap.
                    k.Use(P.WoodDark); for (int b = 0; b < 8; b++) k.Box(V((b - 3.5f) * (length + over * 1.5f) / 8, -0.13f, slope * 0.5f), V((length + over * 1.5f) / 8 + 0.01f, 0.12f, slope));
                    if (!tiles) { Straw(k, length + over * 2, slope, Mathf.Max(3, rows - 1), seed + side, main); continue; }
                    for (int r = 0; r < rows; r++)
                    {
                        float l = slope / rows, z = (r + 0.5f) * l;
                        for (int c = 0; c < cols; c++)
                        {
                            float w = (length + over * 2) / cols, x = (c + 0.5f - cols * 0.5f) * w;
                            float v = R(c * 7 + r, seed, side);
                            k.Use(P.Mul(P.Mix(main, v > 0.8f ? lightTile : darkTile, Mathf.Abs(v - 0.5f) * 0.7f), 0.92f + v * 0.16f)); if (Rich) k.As(Matter.Stone);
                            Shingle(k, V(x + (r % 2 - 0.5f) * w * 0.16f, 0.02f, z - 0.05f * l), w * 0.95f, l * 1.25f, 0.16f + 0.06f * v, 0.05f);
                        }
                    }
                }
            float top = eave + rise;
            if (tiles) { if (Rich) k.Use(P.Gold, 0.6f); else k.Use(P.Hex(0x8E3A2A)); int n = Mathf.Max(3, cols / 2 + 1); for (int i = 0; i < n; i++) using (k.At(V((i + 0.5f - n * 0.5f) * (length + over * 2) / n, top + 0.10f, 0), V(0, 0, 90))) k.Turn(7, 0, -0.5f * (length + over * 2) / n, 0.20f, -0.5f * (length + over * 2) / n, 0.24f, 0.5f * (length + over * 2) / n, 0, 0.5f * (length + over * 2) / n); }
            else
            {
                k.Use(P.Hex(0xB98840)); k.Tube(new[] { V(-length * 0.5f - over * 1.1f, top + 0.16f, 0), V(0, top + 0.12f, 0), V(length * 0.5f + over * 1.1f, top + 0.16f, 0) }, t => 0.27f, 7);
                k.Use(P.Wood); for (int i = -1; i <= 1; i++) k.Beam(V(i * length * 0.36f - 0.25f, top + 0.42f, -0.30f), V(i * length * 0.36f + 0.25f, top + 0.30f, 0.36f), 0.09f, 0.09f);
            }
            // Old roofs sag in the middle and lift their ends.
            for (int i = first; i < k.Pos.Count; i++) { Vector3 q = back.MultiplyPoint3x4(k.Pos[i]); float t = Mathf.Clamp01(Mathf.Abs(q.x) / (length * 0.5f + over)); q.y += (t * t - 0.55f) * Mathf.Min(0.30f, length * 0.035f); k.Pos[i] = here.MultiplyPoint3x4(q); }
        }

        /// The two triangle walls under a roof with the ridge along X.
        internal static void GableWalls(Kit k, float length, float span, float y, float rise, Color c)
        {
            k.Use(c);
            for (int s = -1; s <= 1; s += 2) using (k.At(V(s * length * 0.5f, y, 0), V(0, 90, 0))) k.Plate(Kit.Pts(-span * 0.5f, -0.05f, 0, rise - 0.05f, span * 0.5f, -0.05f), 0.24f);
        }

        /// Plaster box with a wooden frame. Middle at 0, floor at y.
        internal static void Framed(Kit k, float w, float d, float y, float h, Color wall, Color wood, int across = 2, bool braces = true)
        {
            k.Use(wall); k.Box(V(0, y + h * 0.5f, 0), V(w, h, d));
            float t = 0.24f;
            k.Use(wood);
            for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) k.Box(V(sx * w * 0.5f, y + h * 0.5f, sz * d * 0.5f), V(t * 1.35f, h, t * 1.35f), 0.05f);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(V(0, y + h - t * 0.5f, s * (d * 0.5f + 0.03f)), V(w, t, t)); k.Box(V(s * (w * 0.5f + 0.03f), y + h - t * 0.5f, 0), V(t, t, d));
                for (int i = 1; i < across; i++) k.Box(V(w * ((float)i / across - 0.5f), y + h * 0.5f, s * (d * 0.5f + 0.02f)), V(t * 0.8f, h, t * 0.8f));
                if (!braces) continue;
                k.Beam(V(-w * 0.5f, y + 0.1f, s * (d * 0.5f + 0.04f)), V(-w * 0.5f + w / across * 0.8f, y + h - 0.2f, s * (d * 0.5f + 0.04f)), 0.16f, 0.12f);
                k.Beam(V(w * 0.5f, y + 0.1f, s * (d * 0.5f + 0.04f)), V(w * 0.5f - w / across * 0.8f, y + h - 0.2f, s * (d * 0.5f + 0.04f)), 0.16f, 0.12f);
                k.Beam(V(s * (w * 0.5f + 0.04f), y + 0.1f, -d * 0.5f), V(s * (w * 0.5f + 0.04f), y + h - 0.2f, 0), 0.12f, 0.16f);
                k.Beam(V(s * (w * 0.5f + 0.04f), y + 0.1f, d * 0.5f), V(s * (w * 0.5f + 0.04f), y + h - 0.2f, 0), 0.12f, 0.16f);
            }
        }

        /// Foundation: a dark core with single stones in front.
        internal static void StoneBase(Kit k, float w, float d, float h, int seed, int perSide = 5)
        {
            k.Use(StoneDark); k.Box(V(0, h * 0.5f - 0.1f, 0), V(w, h, d));
            for (int side = 0; side < 4; side++)
                using (k.At(default, V(0, side * 90, 0)))
                {
                    float len = side % 2 == 0 ? w : d, off = side % 2 == 0 ? d : w, x = -len * 0.5f;
                    for (int i = 0; i < perSide; i++)
                    {
                        float next = i == perSide - 1 ? len * 0.5f : -len * 0.5f + len * (i + 0.7f + 0.6f * R(seed, side, i)) / perSide;
                        float v = R(seed + 9, side, i);
                        k.Use(P.Mix(StoneDark, P.Hex(0xBDB3A0), v));
                        using (k.At(V((x + next) * 0.5f, h * (0.44f + 0.08f * v), -off * 0.5f), V(6 * R(seed, i, side) - 3, 8 * R(seed, i, side + 5) - 4, 5 * R(seed, i, side + 9) - 2.5f))) k.Box(default, V(next - x - 0.03f, h * (0.94f + 0.18f * v), 0.42f), Mathf.Min(0.15f, h * 0.24f));
                        x = next;
                    }
                }
        }

        internal static void Window(Kit k, Vector3 at, float yaw, float w = 0.8f, float h = 0.9f, bool shutters = true)
        {
            using (k.At(at, V(0, yaw, 0)))
            {
                k.Use(WindowLight, 0, 0.75f); k.Box(V(0, 0, 0), V(w, h, 0.12f));
                k.Use(P.WoodDark);
                k.Keep = 4; k.Box(V(0, 0, -0.07f), V(0.07f, h, 0.06f)); k.Box(V(0, 0.05f, -0.07f), V(w, 0.07f, 0.06f)); k.Keep = 1;
                k.Use(P.WoodLight); k.Box(V(0, -h * 0.5f - 0.05f, -0.10f), V(w + 0.34f, 0.12f, 0.26f)); k.Box(V(0, h * 0.5f + 0.05f, -0.06f), V(w + 0.24f, 0.12f, 0.16f));
                if (!shutters) return;
                k.Use(P.Hex(0x9B3A2E)); for (int s = -1; s <= 1; s += 2) using (k.At(V(s * (w * 0.5f + 0.20f), 0, -0.10f), V(0, s * 16, 0))) k.Box(default, V(0.36f, h, 0.07f), 0.02f);
            }
        }

        internal static void Door(Kit k, Vector3 at, float w, float h, bool two = false)
        {
            using (k.At(at))
            {
                k.Use(P.WoodDark); k.Box(V(0, h * 0.5f, 0), V(w + 0.34f, h + 0.18f, 0.24f), 0.05f);
                int n = two ? 6 : 4;
                for (int i = 0; i < n; i++) { k.Use(P.Mul(P.Wood, 0.9f + 0.35f * R(i, 5))); k.Box(V((i + 0.5f - n * 0.5f) * w / n, h * 0.5f - 0.02f, -0.10f), V(w / n - 0.03f, h - 0.06f, 0.14f)); }
                k.Use(P.SteelDark, 0.5f); for (int j = 0; j < 2; j++) k.Box(V(0, h * (0.24f + 0.5f * j), -0.18f), V(w * 0.94f, 0.10f, 0.05f));
                k.Use(P.Gold, 0.7f); k.Ball(V(two ? 0.14f : w * 0.32f, h * 0.48f, -0.23f), 0.075f, 6, 4);
            }
        }

        /// Long cloth on a crossbar, red with a gold sun.
        internal static void Banner(Kit k, Vector3 top, float w, float l, float yaw = 0, bool enemy = false)
        {
            using (k.At(top, V(0, yaw, 0)))
            {
                k.Use(P.WoodDark); k.Cylinder(V(-w * 0.62f, 0, 0), V(w * 0.62f, 0, 0), 0.055f, 0.055f, 5);
                Color c = enemy ? P.Enemy : P.Red;
                k.Bend = p => 0;
                k.Group = 1; k.Use(c); k.As(Matter.Cloth); k.Sheet(8, 6, (u, v) => V((u - 0.5f) * w, -l * (1 - v) + (v < 0.01f ? (Mathf.Abs(u - 0.5f) * 2) * l * 0.16f - l * 0.06f : 0), 0.05f * Mathf.Sin(u * 7 + v * 4) * (1 - v)), true, (u, v) => P.Mul(c, 0.72f + 0.42f * v));
                k.Group = 0; k.Use(P.Gold, 0.65f); for (int s = -1; s <= 1; s += 2) k.Ball(V(s * w * 0.63f, 0, 0), 0.085f, 7, 5);
                k.Use(enemy ? P.Bone : P.Gold, 0.4f); if (enemy) { for (int s = -1; s <= 1; s += 2) using (k.At(V(0, -l * 0.42f, s * 0.06f), V(s * 90, 0, 0))) k.Turn(8, w * 0.20f, 0, w * 0.20f, 0.02f, 0, 0.03f); }
                else for (int s = 0; s < 2; s++) Sun(k, V(0, -l * 0.42f, s == 0 ? -0.05f : 0.05f), w * 0.34f, s * 180);
                k.Bend = null;
            }
        }

        internal static void Flag(Kit k, Vector3 foot, float pole, float w, float h, Color c)
        {
            k.Use(P.WoodDark); k.Cylinder(foot, foot + V(0, pole, 0), 0.07f, 0.045f, 5);
            k.Use(P.Gold, 0.7f); k.Ball(foot + V(0, pole + 0.06f, 0), 0.11f, 6, 4);
            k.Group = 1; k.Use(c); k.As(Matter.Cloth);
            k.Bend = p => Mathf.Clamp01((p - foot).x / w) * 0.35f;
            k.Sheet(9, 4, (u, v) => foot + V(0.05f + u * w, pole - 0.12f - (1 - v) * h * (1 - 0.25f * u), 0.10f * Mathf.Sin(u * 6)), true, (u, v) => P.Mul(c, 0.8f + 0.3f * v));
            k.Bend = null; k.Group = 0;
        }

        internal static void Barrel(Kit k, Vector3 at, float r = 0.34f, float h = 0.85f)
        {
            using (k.At(at))
            {
                k.Use(P.Wood); k.Turn(14, 0, 0, r * 0.84f, 0, r * 0.97f, h * 0.28f, r, h * 0.5f, r * 0.97f, h * 0.72f, r * 0.84f, h, r * 0.74f, h, r * 0.72f, h - 0.06f, 0, h - 0.06f);
                k.Use(P.SteelDark, 0.4f); k.Turn(14, r * 0.92f, h * 0.17f, r * 0.98f, h * 0.18f, r * 1.01f, h * 0.29f, r * 0.95f, h * 0.30f); k.Turn(14, r * 0.95f, h * 0.70f, r * 1.01f, h * 0.71f, r * 0.98f, h * 0.82f, r * 0.92f, h * 0.83f);
            }
        }

        internal static void Crate(Kit k, Vector3 at, float s, float yaw)
        {
            using (k.At(at + V(0, s * 0.5f, 0), V(0, yaw, 0))) { k.Use(P.WoodLight); k.Box(default, V(s, s, s) * 0.94f); k.Use(P.Wood); for (int i = -1; i <= 1; i += 2) { k.Box(V(0, i * s * 0.44f, 0), V(s, s * 0.14f, s)); } k.Beam(V(-s * 0.42f, -s * 0.4f, -s * 0.48f), V(s * 0.42f, s * 0.4f, -s * 0.48f), 0.10f, 0.05f); }
        }

        internal static void Sack(Kit k, Vector3 at, float s, int seed) { k.Use(P.Mix(P.Cream, P.Thatch, R(seed))); using (k.At(at)) k.Turn(7, 0, 0, s * 0.8f, 0, s, s * 0.45f, s * 0.75f, s * 1.1f, s * 0.22f, s * 1.35f, s * 0.36f, s * 1.6f, 0, s * 1.5f); }

        internal static void Logs(Kit k, Vector3 at, float len, int bottom, float r, float yaw)
        {
            using (k.At(at, V(0, yaw, 0)))
                for (int row = 0; row < bottom; row++)
                    for (int i = 0; i < bottom - row; i++)
                    {
                        Vector3 c = V(0, r + row * r * 1.72f, (i - (bottom - row - 1) * 0.5f) * r * 2.02f);
                        k.Use(P.Mix(P.Wood, P.WoodDark, R(row, i))); k.Tube(new[] { c + V(-len * 0.5f, 0, 0), c + V(len * 0.5f, 0, 0) }, t => r, 6, null, 1, default, false);
                        k.Use(P.Hex(0xD9AE73)); for (int s = -1; s <= 1; s += 2) using (k.At(c + V(s * len * 0.5f, 0, 0), V(0, 0, -s * 90))) k.Turn(6, r * 0.99f, 0, 0, 0.02f);
                    }
        }

        internal static void Fence(Kit k, Vector3 a, Vector3 b, int posts, float h = 1.0f)
        {
            Vector3 d = (b - a) / (posts - 1);
            k.Use(P.WoodLight);
            for (int i = 0; i < posts; i++) { Vector3 p = a + d * i; k.Box(p + V(0, h * 0.5f, 0), V(0.17f, h * (0.95f + 0.12f * R(i, posts)), 0.17f), 0.04f); }
            for (int j = 0; j < 2; j++) k.Beam(a + V(0, h * (0.42f + 0.38f * j), 0), b + V(0, h * (0.45f + 0.36f * j), 0), 0.08f, 0.13f);
        }

        internal static void Chimney(Kit k, Vector3 at, float h, float w = 0.8f)
        {
            k.Use(Stone); k.Box(at + V(0, h * 0.5f, 0), V(w, h, w), 0.08f, 0.85f, 0.85f);
            k.Use(StoneDark); k.Box(at + V(0, h, 0), V(w * 1.08f, 0.22f, w * 1.08f), 0.06f); k.Box(at + V(0, h + 0.18f, 0), V(w * 0.6f, 0.22f, w * 0.6f));
        }

        internal static void Torch(Kit k, Vector3 at, bool enemy = false)
        {
            k.Use(P.WoodDark); k.Cylinder(at, at + V(0, 1.5f, 0), 0.06f, 0.075f, 5);
            k.Use(P.SteelDark, 0.4f); using (k.At(at + V(0, 1.45f, 0))) k.Turn(6, 0.08f, 0, 0.17f, 0.18f, 0.12f, 0.20f);
            k.Use(enemy ? P.Enemy : P.Hex(0xFF9A3A), 0, 1); k.Bend = p => Mathf.Max(0, p.y - at.y - 1.6f) * 0.3f;
            using (k.At(at + V(0, 1.6f, 0))) k.Turn(5, 0.06f, 0, 0.13f, 0.10f, 0.08f, 0.26f, 0, 0.46f); k.Bend = null;
        }

        // ---- the village ----

        public static Model Hall(string id, bool late)
        {
            var k = New(0.6f);
            StoneBase(k, 10.6f, 9.0f, 0.9f, 3, 6);
            // Great hall, front gable to -Z.
            using (k.At(V(0, 0, 0.5f), V(0, 90, 0)))
            {
                Framed(k, 7.6f, 7.4f, 0.9f, late ? 3.5f : 3.0f, late ? P.Hex(0xEADDBC) : P.Plaster, P.WoodDark, 3);
                float y = late ? 4.4f : 3.9f;
                GableWalls(k, 7.4f, 7.4f, y, 3.7f, late ? P.Hex(0xEADDBC) : P.Plaster);
                Gable(k, 7.8f, 7.4f, y, 3.8f, 0.75f, late, late ? 6 : 5, late ? 7 : 5, 1);
            }
            float eave = late ? 4.4f : 3.9f;
            // Side wings with low roofs.
            for (int s = -1; s <= 1; s += 2)
                using (k.At(V(s * 4.55f, 0, 0.9f), V(0, -s * 90, 0)))
                {
                    k.Use(P.Plaster); k.Box(V(0, 1.75f, 0), V(5.4f, 1.8f, 1.6f)); k.Use(P.WoodDark); for (int i = -1; i <= 1; i++) k.Box(V(i * 2.6f, 1.75f, -0.8f), V(0.26f, 1.8f, 0.24f));
                    using (k.At(V(0, 2.48f, -1.25f), V(-27, 0, 0)))
                    {
                        k.Use(P.WoodDark); k.Box(V(0, -0.02f, 1.1f), V(5.7f, 0.12f, 2.2f));
                        if (!late) Straw(k, 6.0f, 2.3f, 2, s + 5, P.Thatch);
                        else for (int r = 0; r < 2; r++) for (int c = 0; c < 6; c++) { float v = R(c, s + 5, r); k.Use(Rich ? P.Mix(Slate, SlateDark, v * 0.5f) : P.Mix(P.Tile, P.Hex(0x7E3128), v * 0.5f)); if (Rich) k.As(Matter.Stone); Shingle(k, V((c - 2.5f) * 1.0f, 0.02f, 0.55f + r * 1.1f), 0.95f, 1.35f, 0.18f + 0.06f * v, 0.05f); }
                    }
                    Window(k, V(-1.3f, 1.85f, -0.82f), 0, 0.7f, 0.7f, false); Window(k, V(1.3f, 1.85f, -0.82f), 0, 0.7f, 0.7f, false);
                }
            // Door, steps, round window, crossed beams on the gable.
            Door(k, V(0, 0.9f, -3.36f), 2.0f, 2.5f, true);
            for (int i = 0; i < 3; i++) { k.Use(P.Mix(Stone, P.Hex(0xBDB3A0), i * 0.3f)); k.Box(V(0, 0.15f + i * 0.28f, -4.75f + i * 0.34f), V(3.6f - i * 0.3f, 0.30f, 1.1f), 0.08f); }
            using (k.At(V(0, eave + 1.35f, -3.36f), V(-90, 0, 0))) { k.Use(P.WoodDark); k.Turn(12, 0.60f, 0.0f, 0.86f, 0.03f, 0.86f, 0.20f, 0.60f, 0.24f); k.Use(P.Hex(0xFF9A5A), 0, 0.85f); k.Turn(12, 0.62f, 0.10f, 0, 0.12f); k.Use(P.WoodDark); k.Keep = 4; k.Box(V(0, 0.17f, 0), V(1.3f, 0.08f, 0.09f)); k.Box(V(0, 0.17f, 0), V(0.09f, 0.08f, 1.3f)); k.Keep = 1; }
            foreach (float z in new[] { -4.15f, 5.15f })
                for (int s = -1; s <= 1; s += 2) { k.Use(late ? P.GoldDark : P.Wood, late ? 0.5f : 0); k.Beam(V(-s * 0.55f, eave + 3.2f, z), V(s * 1.05f, eave + 5.1f, z), 0.24f, 0.18f, 0.05f, 0.7f); k.Tube(new[] { V(s * 1.02f, eave + 5.0f, z), V(s * 1.30f, eave + 5.25f, z), V(s * 1.62f, eave + 5.10f, z) }, t => 0.15f * (1.15f - t), 5); }
            Chimney(k, V(2.0f, eave + 1.2f, 2.4f), 3.2f, 1.0f);
            Banner(k, V(-2.55f, eave + 0.05f, -3.55f), 1.15f, 2.6f); Banner(k, V(2.55f, eave + 0.05f, -3.55f), 1.15f, 2.6f);
            Torch(k, V(-1.75f, 0.9f, -4.05f)); Torch(k, V(1.75f, 0.9f, -4.05f));
            Barrel(k, V(-4.6f, 0, -4.3f), 0.42f, 1.0f); Barrel(k, V(-3.8f, 0, -4.8f), 0.38f, 0.9f); Sack(k, V(-5.3f, 0, -3.9f), 0.42f, 2);
            if (late)
            {
                // Bell tower on the ridge and two high flags.
                k.Use(P.Hex(0xEADDBC)); k.Box(V(0, eave + 4.3f, 0.6f), V(1.5f, 1.6f, 1.5f)); k.Use(P.WoodDark);
                for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) k.Box(V(sx * 0.72f, eave + 5.4f, 0.6f + sz * 0.72f), V(0.2f, 1.2f, 0.2f));
                k.Use(P.Gold, 0.8f); using (k.At(V(0, eave + 5.2f, 0.6f))) k.Turn(8, 0.42f, 0, 0.30f, 0.20f, 0.24f, 0.52f, 0, 0.62f);
                k.Use(Rich ? Slate : P.Tile); using (k.At(V(0, eave + 5.95f, 0.6f), V(0, 45, 0))) k.Turn(4, 0, 0, 1.45f, 0, 0.55f, 0.75f, 0, 2.1f);
                Flag(k, V(-4.6f, 0, 4.0f), 8.6f, 2.2f, 1.2f, P.Red); Flag(k, V(4.6f, 0, -3.6f), 7.4f, 2.0f, 1.1f, P.Red);
            }
            else { Logs(k, V(4.7f, 0, -4.3f), 1.6f, 3, 0.20f, 15); Flag(k, V(0, eave + 3.7f, 4.9f), 2.6f, 1.6f, 0.9f, P.Red); }
            // Hearth with the heart of the hero, in front of the hall.
            k.Use(StoneDark); using (k.At(V(3.35f, 0, -4.75f))) { k.Turn(9, 0, 0, 0.62f, 0, 0.74f, 0.42f, 0.70f, 0.62f, 0.48f, 0.62f, 0.40f, 0.42f, 0, 0.42f); }
            var m = Done(id, k);
            var h = New(0); h.Use(P.Hex(0xFF2E22), 0, 1); h.Lump(default, V(0.30f, 0.34f, 0.28f), 1, 0.16f, 5);
            h.Layer = 1; h.Use(new Color(0.9f, 0.10f, 0.05f), 0, 0.55f); h.Ball(default, 0.62f, 10, 6);
            m.Add(new Model("heart", h), V(3.35f, 0.88f, -4.75f));
            return m;
        }

        public static Model House(string id, bool late)
        {
            var k = New(0.9f);
            StoneBase(k, 4.9f, 4.3f, 0.45f, 7, 4);
            if (!late)
            {
                Framed(k, 4.6f, 4.0f, 0.45f, 2.1f, P.Plaster, P.Wood, 2);
                GableWalls(k, 4.4f, 4.0f, 2.55f, 2.4f, P.Plaster);
                Gable(k, 4.6f, 4.0f, 2.55f, 2.5f, 0.55f, false, 5, 5, 2);
                Chimney(k, V(1.5f, 2.6f, 0.9f), 2.6f, 0.62f);
            }
            else
            {
                k.Use(Stone); k.Box(V(0, 1.30f, 0), V(4.4f, 1.8f, 3.8f), 0.08f);
                using (k.At(V(0, 0, 0))) Framed(k, 4.8f, 4.2f, 2.1f, 1.5f, P.Hex(0xEADDBC), P.WoodDark, 3);
                k.Use(P.WoodDark); for (int i = -2; i <= 2; i++) k.Box(V(i * 1.05f, 2.02f, 0), V(0.2f, 0.2f, 4.6f));
                GableWalls(k, 4.6f, 4.2f, 3.6f, 2.3f, P.Hex(0xEADDBC));
                Gable(k, 4.8f, 4.2f, 3.6f, 2.4f, 0.45f, true, 5, 6, 2);
                Chimney(k, V(1.5f, 3.6f, 0.9f), 2.7f, 0.62f);
                Window(k, V(-1.2f, 2.85f, -2.13f), 0, 0.7f, 0.75f); Window(k, V(1.2f, 2.85f, -2.13f), 0, 0.7f, 0.75f);
                Banner(k, V(0, 3.25f, -2.28f), 0.62f, 1.2f);
            }
            float front = late ? -1.92f : -2.02f;
            Door(k, V(-0.75f, 0.45f, front), 0.95f, 1.6f);
            Window(k, V(1.15f, 1.45f, front - 0.02f), 0, 0.85f, 0.8f); Window(k, V(late ? -2.24f : -2.33f, 1.45f, 0), 90, 0.8f, 0.8f);
            // Flower box, step, barrel, wood pile: somebody lives here.
            k.Use(P.Wood); k.Box(V(1.15f, 0.88f, front - 0.22f), V(1.1f, 0.22f, 0.3f)); 
            for (int i = 0; i < 4; i++) { k.Use(i % 2 == 0 ? P.Hex(0xE8554A) : P.Hex(0xF6D55C)); k.Lump(V(0.78f + i * 0.25f, 1.06f, front - 0.24f), Vector3.one * 0.12f, 0, 0.2f, i); }
            k.Use(Stone); k.Box(V(-0.75f, 0.16f, front - 0.55f), V(1.3f, 0.32f, 0.8f), 0.08f);
            Barrel(k, V(-2.0f, 0, front - 0.45f), 0.30f, 0.75f);
            Logs(k, V(2.72f, 0, 0.7f), 1.5f, 3, 0.14f, 90);
            return Done(id, k);
        }

        public static Model Storehouse(string id, bool late)
        {
            var k = New(0.9f);
            k.Use(P.WoodLight); for (int i = 0; i < 6; i++) { k.Paint = P.Mul(P.WoodLight, 0.85f + 0.3f * R(i, 3)); k.Box(V((i - 2.5f) * 0.86f, 0.38f, 0), V(0.82f, 0.16f, 4.4f)); }
            k.Use(late ? Stone : P.WoodDark); for (int sx = -1; sx <= 1; sx++) for (int sz = -1; sz <= 1; sz += 2) k.Box(V(sx * 2.2f, 0.16f, sz * 1.8f), V(0.5f, 0.36f, 0.5f), 0.06f);
            k.Use(P.Wood); for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) { k.Box(V(sx * 2.35f, 1.65f, sz * 2.0f), V(0.28f, 2.5f, 0.28f), 0.06f); k.Beam(V(sx * 2.35f, 2.2f, sz * 2.0f), V(sx * 1.6f, 2.9f, sz * 2.0f), 0.15f, 0.15f); }
            k.Box(V(0, 2.85f, -2.0f), V(5.0f, 0.24f, 0.24f)); k.Box(V(0, 2.85f, 2.0f), V(5.0f, 0.24f, 0.24f));
            // Back wall of planks.
            for (int i = 0; i < 7; i++) { k.Use(P.Mul(P.Wood, 0.8f + 0.4f * R(i, 8))); k.Box(V((i - 3) * 0.68f, 1.6f, 1.95f), V(0.64f, 2.3f, 0.12f)); }
            GableWalls(k, 4.6f, 4.0f, 2.95f, 1.75f, late ? P.Hex(0xEADDBC) : P.WoodLight);
            Gable(k, 4.8f, 4.0f, 2.95f, 1.85f, 0.6f, late, late ? 4 : 4, late ? 7 : 5, 4);
            Barrel(k, V(-1.8f, 0.46f, 1.1f), 0.36f, 0.9f); Barrel(k, V(-1.0f, 0.46f, 1.3f), 0.36f, 0.9f); Barrel(k, V(-1.45f, 0.46f, 0.4f), 0.34f, 0.85f);
            Crate(k, V(1.6f, 0.46f, 1.1f), 0.95f, 8); Crate(k, V(0.7f, 0.46f, 1.35f), 0.75f, -12); Crate(k, V(1.55f, 1.41f, 1.15f), 0.65f, 24);
            Sack(k, V(-1.9f, 0.46f, -0.7f), 0.38f, 1); Sack(k, V(-1.3f, 0.46f, -1.0f), 0.36f, 2); Sack(k, V(1.75f, 0.46f, -0.5f), 0.40f, 3);
            Logs(k, V(2.62f, 0, -0.2f), 2.4f, 3, 0.19f, 90);
            k.Use(P.Gold, 0.9f); using (k.At(V(0.65f, 0.46f, -0.7f))) { k.Lump(V(0, 0.12f, 0), V(0.34f, 0.24f, 0.30f), 1, 0.3f, 7, true, 2.4f); }
            if (late) Banner(k, V(0, 2.75f, -2.2f), 0.9f, 0.95f);
            return Done(id, k);
        }

        public static Model Farm(string id, bool late)
        {
            var k = New(1.0f);
            // Soil with six ridges, wheat on four, cabbages on two.
            k.Use(P.Soil); k.Box(V(0, 0.05f, 0), V(7.4f, 0.14f, 7.4f), 0.05f);
            for (int r = 0; r < 6; r++)
            {
                float z = (r - 2.5f) * 1.15f;
                k.Use(P.Mul(P.Soil, 1.15f)); k.Tube(new[] { V(-3.5f, 0.08f, z), V(3.5f, 0.08f, z) }, t => 0.40f, 6, null, 0.55f, default, false);
                bool cabbage = r == 1 || r == 4;
                for (int i = 0; i < (cabbage ? 8 : 11); i++)
                {
                    float x = cabbage ? (i - 3.5f) * 0.86f : (i - 5) * 0.64f, v = R(r, i);
                    if (cabbage) { k.Use(P.Mix(P.Hex(0x7FB552), P.Hex(0x4E8A44), v)); k.Lump(V(x, 0.36f, z), V(0.26f, 0.20f, 0.26f), 0, 0.15f, i + r); continue; }
                    k.Use(P.Mix(P.Hex(0xE7C04F), P.Hex(0xC99A35), v)); k.Bottom = 0.55f;
                    k.Bend = p => Mathf.Max(0, p.y - 0.4f) * 0.45f;
                    float h = 0.95f + 0.25f * v;
                    using (k.At(V(x, 0.2f, z + (v - 0.5f) * 0.2f), V((v - 0.5f) * 14, v * 90, 0))) k.Turn(4, 0.14f, 0, 0.24f, h * 0.62f, 0.27f, h * 0.80f, 0, h);
                    k.Bend = null; k.Bottom = 0.78f;
                }
            }
            if (late) { for (int s = 0; s < 4; s++) using (k.At(default, V(0, s * 90, 0))) for (int i = 0; i < 6; i++) { if (s == 0 && (i == 2 || i == 3)) continue; float v = R(s, i, 4); k.Use(P.Mix(StoneDark, P.Hex(0xBDB3A0), v)); k.Box(V((i - 2.5f) * 1.27f, 0.25f, -3.82f), V(1.2f, 0.5f + 0.1f * v, 0.34f), 0.10f); } }
            else
            {
                Fence(k, V(-3.85f, 0, -3.85f), V(-1.1f, 0, -3.85f), 3); Fence(k, V(1.1f, 0, -3.85f), V(3.85f, 0, -3.85f), 3);
                Fence(k, V(-3.85f, 0, -3.85f), V(-3.85f, 0, 3.85f), 5); Fence(k, V(3.85f, 0, -3.85f), V(3.85f, 0, 3.85f), 5); Fence(k, V(-3.85f, 0, 3.85f), V(3.85f, 0, 3.85f), 5);
            }
            // Scarecrow with a red scarf.
            using (k.At(V(1.6f, 0.1f, 0.0f), V(0, 12, 0)))
            {
                k.Use(P.Wood); k.Cylinder(default, V(0, 1.9f, 0), 0.06f, 0.05f, 5); k.Beam(V(-0.75f, 1.45f, 0), V(0.75f, 1.40f, 0), 0.08f, 0.08f);
                k.Use(P.Fill); k.Turn(7, 0.34f, 0.75f, 0.26f, 1.1f, 0.24f, 1.5f, 0, 1.6f); k.Cylinder(V(-0.65f, 1.45f, 0), V(0.65f, 1.41f, 0), 0.13f, 0.13f, 5);
                k.Use(P.Cream); k.Ball(V(0, 1.86f, 0), 0.23f, 8, 5); k.Use(P.Red); k.Turn(7, 0.20f, 1.60f, 0.24f, 1.68f, 0.17f, 1.75f);
                k.Use(P.Thatch); using (k.At(V(0, 1.98f, 0), V(-6, 0, 5))) k.Turn(8, 0.2f, 0, 0.42f, -0.02f, 0.2f, 0.06f, 0.12f, 0.30f, 0, 0.34f);
            }
            return Done(id, k, 0.8f);
        }

        internal static void Palisade(Kit k, Vector3 a, Vector3 b, int n, float h, Color c, int seed = 0)
        {
            for (int i = 0; i < n; i++)
            {
                float v = R(i, seed, 6); Vector3 p = Vector3.Lerp(a, b, n == 1 ? 0 : (float)i / (n - 1));
                k.Use(P.Mul(c, 0.8f + 0.4f * v)); using (k.At(p, V((v - 0.5f) * 5, v * 360, (v - 0.5f) * 5))) k.Turn(6, 0.23f, 0, 0.22f, h * (0.86f + 0.10f * v), 0, h * (1.04f + 0.10f * v));
            }
            k.Use(P.WoodDark); Vector3 up = V(0, h * 0.6f, 0); k.Beam(a + up, b + up, 0.12f, 0.5f);
        }

        internal static void Shield(Kit k, Vector3 at, float r, Color c, float yaw = 0)
        {
            using (k.At(at, V(-90, yaw, 0), null)) { k.Use(c); k.Keep = 3; k.Turn(16, r * 0.94f, 0, r * 0.94f, 0.04f, r * 0.5f, 0.11f, 0, 0.14f); k.Keep = 1; k.Use(P.Steel, 0.6f); k.Turn(16, r * 1.05f, 0, r * 1.06f, 0.05f, r * 1.0f, 0.075f, r * 0.90f, 0.06f); k.Ball(V(0, 0.13f, 0), V(r * 0.26f, r * 0.2f, r * 0.26f), 6, 4); }
        }

        public static Model Barracks(string id, bool late)
        {
            var k = New(0.7f);
            k.Use(P.Hex(0x8C6A48)); k.Box(V(0, 0.02f, 0), V(9.4f, 0.10f, 9.4f), 0.04f);      // trodden yard
            // Long house at the back.
            using (k.At(V(0, 0, 2.3f)))
            {
                StoneBase(k, 8.8f, 4.2f, 0.5f, 5, 5);
                Framed(k, 8.4f, 3.8f, 0.5f, 2.30f, late ? P.Hex(0xEADDBC) : P.WoodLight, P.WoodDark, 4, late);
                GableWalls(k, 8.2f, 3.8f, 3.1f, 2.3f, late ? P.Hex(0xEADDBC) : P.WoodLight);
                Gable(k, 8.6f, 3.8f, 3.1f, 2.4f, 0.55f, late, late ? 4 : 4, late ? 9 : 6, 6);
                Door(k, V(0, 0.5f, -1.98f), 1.5f, 1.95f, true);
                for (int s = -1; s <= 1; s += 2) { Shield(k, V(s * 1.75f, 2.0f, -2.12f), 0.50f, s < 0 ? P.Red : P.GoldDark); Shield(k, V(s * 3.1f, 2.0f, -2.12f), 0.50f, s < 0 ? P.GoldDark : P.Red); }
            }
            // Crossed swords over the door: you see at once what this house is for.
            for (int s = -1; s <= 1; s += 2) using (k.At(V(0, 6.35f, 2.3f), V(0, 0, s * 38), Vector3.one * 1.15f)) { k.Use(P.Steel, 0.8f); k.Plate(Kit.Pts(-0.12f, -0.6f, -0.12f, 0.95f, 0, 1.25f, 0.12f, 0.95f, 0.12f, -0.6f), 0.10f, 0.04f); k.Use(P.Gold, 0.6f); k.Box(V(0, -0.66f, 0), V(0.62f, 0.14f, 0.16f)); k.Use(P.LeatherDark); k.Box(V(0, -0.95f, 0), V(0.13f, 0.5f, 0.13f)); }
            Palisade(k, V(-4.6f, 0, -4.4f), V(-4.6f, 0, 0.0f), 9, 1.9f, P.Wood, 1); Palisade(k, V(4.6f, 0, -4.4f), V(4.6f, 0, 0.0f), 9, 1.9f, P.Wood, 2);
            Palisade(k, V(-4.4f, 0, -4.6f), V(-1.6f, 0, -4.6f), 6, 1.9f, P.Wood, 3); Palisade(k, V(1.6f, 0, -4.6f), V(4.4f, 0, -4.6f), 6, 1.9f, P.Wood, 4);
            // Training yard: two practice figures, a rack of spears.
            for (int s = -1; s <= 1; s += 2)
                using (k.At(V(s * 2.7f, 0.05f, -2.3f), V(0, s * 20, 0)))
                {
                    k.Use(P.Wood); k.Cylinder(default, V(0, 2.0f, 0), 0.10f, 0.09f, 6); k.Beam(V(-0.7f, 1.35f, 0), V(0.7f, 1.35f, 0), 0.10f, 0.10f);
                    k.Use(P.Thatch); k.Turn(8, 0, 0.62f, 0.28f, 0.65f, 0.33f, 1.1f, 0.26f, 1.55f, 0, 1.62f); k.Ball(V(0, 1.85f, 0), 0.22f, 7, 5); Shield(k, V(-0.62f, 1.35f, -0.10f), 0.30f, P.WoodDark);
                }
            k.Use(P.WoodDark); k.Box(V(0, 0.95f, -3.7f), V(1.9f, 0.10f, 0.12f)); for (int s = -1; s <= 1; s += 2) k.Box(V(s * 0.85f, 0.5f, -3.7f), V(0.12f, 1.0f, 0.12f));
            for (int i = 0; i < 4; i++) { float x = (i - 1.5f) * 0.42f; k.Use(P.WoodLight); k.Cylinder(V(x, 0.05f, -3.95f), V(x, 2.1f, -3.55f), 0.03f, 0.03f, 4); k.Use(P.Steel, 0.8f); using (k.At(V(x, 2.05f, -3.56f), V(11, 0, 0))) k.Turn(4, 0.08f, 0, 0, 0.36f); }
            if (late) { Flag(k, V(-4.6f, 0, 4.4f), 7.2f, 1.9f, 1.1f, P.Red); Flag(k, V(4.6f, 0, 4.4f), 7.2f, 1.9f, 1.1f, P.Red); } else Flag(k, V(-4.5f, 0, 4.4f), 6.0f, 1.7f, 0.9f, P.Red);
            return Done(id, k);
        }

        internal static void Target(Kit k, Vector3 at, float yaw, float r = 0.85f)
        {
            using (k.At(at, V(0, yaw, 0)))
            {
                k.Use(P.Wood); k.Beam(V(-0.55f, 0, 0.1f), V(-0.12f, 1.9f, 0.05f), 0.10f, 0.10f); k.Beam(V(0.55f, 0, 0.1f), V(0.12f, 1.9f, 0.05f), 0.10f, 0.10f); k.Beam(V(0, 0, 0.9f), V(0, 1.75f, 0.1f), 0.10f, 0.10f);
                using (k.At(V(0, 1.25f, 0), V(-82, 0, 0)))
                {
                    k.Use(P.Thatch); k.Turn(14, 0, -0.16f, r, -0.16f, r * 1.03f, 0, r * 0.95f, 0.10f, r * 0.80f, 0.12f);
                    Color[] c = { P.White, P.Red, P.White, P.Red };
                    for (int i = 0; i < 4; i++) { k.Use(c[i]); float o = r * (0.80f - i * 0.2f); k.Turn(14, o, 0.12f + i * 0.008f, o - r * 0.2f, 0.128f + i * 0.008f); }
                }
                k.Use(P.WoodLight); k.Cylinder(V(0.10f, 1.35f, -0.12f), V(0.22f, 1.55f, -0.75f), 0.022f, 0.022f, 4); k.Use(P.White); using (k.At(V(0.21f, 1.53f, -0.70f), V(-73, 11, 0))) k.Box(default, V(0.12f, 0.20f, 0.012f));
            }
        }

        public static Model Range(string id, bool late)
        {
            var k = New(0.7f);
            k.Use(P.Hex(0x8FA35A)); k.Box(V(0, 0.02f, 0), V(9.4f, 0.10f, 9.4f), 0.04f);
            // Open shelter for the archers on the left, targets on the right: you read the shooting line at once.
            using (k.At(V(-3.1f, 0, 0), V(0, 90, 0)))
            {
                k.Use(P.WoodLight); for (int i = 0; i < 4; i++) { k.Paint = P.Mul(P.WoodLight, 0.85f + 0.3f * R(i, 13)); k.Box(V(0, 0.24f, (i - 1.5f) * 0.75f), V(8.2f, 0.16f, 0.71f)); }
                k.Use(late ? P.WoodDark : P.Wood); for (int i = 0; i < 4; i++) for (int s = -1; s <= 1; s += 2) k.Box(V((i - 1.5f) * 2.6f, 1.6f, s * 1.4f), V(0.26f, 2.7f, 0.26f), 0.05f);
                k.Box(V(0, 2.85f, -1.4f), V(8.4f, 0.22f, 0.22f)); k.Box(V(0, 2.85f, 1.4f), V(8.4f, 0.22f, 0.22f)); k.Box(V(0, 0.95f, 1.4f), V(8.0f, 0.16f, 0.12f));
                GableWalls(k, 8.0f, 2.8f, 2.95f, 1.35f, late ? P.Hex(0xEADDBC) : P.WoodLight);
                Gable(k, 8.4f, 2.8f, 2.95f, 1.5f, 0.55f, late, 3, late ? 9 : 6, 8);
                // Bows on the back wall.
                k.Use(P.WoodDark); k.Box(V(0, 1.75f, -1.35f), V(5.2f, 0.12f, 0.10f));
                for (int i = 0; i < 4; i++) { var arc = new Vector3[6]; for (int j = 0; j < 6; j++) { float t = j / 2.5f - 1; arc[j] = V((i - 1.5f) * 1.2f - 0.28f * (1 - t * t), 1.65f + t * 0.75f, -1.24f); } k.Use(P.Hex(0x9A5A30)); k.Tube(arc, t => 0.03f + 0.03f * Mathf.Sin(t * 3.14f), 4); k.Use(P.Cream); k.Box(V((i - 1.5f) * 1.2f, 1.65f, -1.24f), V(0.018f, 1.5f, 0.018f)); }
            }
            Target(k, V(3.7f, 0.06f, -2.9f), 90); Target(k, V(3.9f, 0.06f, 0), 90); Target(k, V(3.7f, 0.06f, 2.9f), 90);
            Fence(k, V(-1.0f, 0, 4.4f), V(4.5f, 0, 4.4f), 4); Fence(k, V(-1.0f, 0, -4.4f), V(4.5f, 0, -4.4f), 4);
            using (k.At(V(-0.9f, 0.06f, 2.4f))) { k.Use(P.Leather); k.Turn(8, 0, 0, 0.26f, 0, 0.32f, 0.75f, 0.24f, 0.75f, 0, 0.65f); for (int i = 0; i < 6; i++) { Vector3 o = Polar(i * 60, 0.15f, 1.15f); k.Use(P.WoodLight); k.Cylinder(V(o.x, 0.5f, o.z), o, 0.02f, 0.02f, 3); k.Use(i % 2 == 0 ? P.White : P.Red); k.Box(o, V(0.09f, 0.20f, 0.02f)); } }
            Flag(k, V(-4.5f, 0, late ? -4.4f : 4.4f), 6.4f, 1.8f, 1.0f, P.Red);
            if (late) Flag(k, V(-4.5f, 0, 4.4f), 6.4f, 1.8f, 1.0f, P.Red);
            return Done(id, k);
        }

        public static Model Stable(string id, bool late)
        {
            var k = New(0.7f);
            k.Use(P.Hex(0x9A7A4E)); k.Box(V(0, 0.02f, 0), V(9.4f, 0.10f, 9.4f), 0.04f);
            using (k.At(V(0, 0, 2.2f)))
            {
                k.Use(late ? P.Hex(0xEADDBC) : P.WoodLight); k.Box(V(0, 1.75f, 1.0f), V(8.6f, 3.0f, 2.4f)); k.Use(P.Hex(0x3A2A24)); k.Box(V(0, 1.6f, -0.24f), V(8.2f, 2.6f, 0.10f));
                k.Use(P.WoodDark); for (int i = 0; i < 5; i++) k.Box(V((i - 2) * 2.12f, 1.7f, -1.5f), V(0.30f, 3.1f, 0.30f), 0.06f); for (int i = 0; i < 5; i++) k.Box(V((i - 2) * 2.12f, 1.2f, -0.8f), V(0.12f, 2.0f, 1.3f));
                k.Box(V(0, 3.2f, -1.5f), V(8.9f, 0.26f, 0.26f));
                for (int i = 0; i < 4; i++) { k.Use(P.Mul(P.Red, 0.9f)); k.Box(V((i - 1.5f) * 2.12f, 0.80f, -1.52f), V(1.75f, 1.15f, 0.12f), 0.03f); k.Use(P.Cream); k.Beam(V((i - 1.5f) * 2.12f - 0.75f, 0.35f, -1.60f), V((i - 1.5f) * 2.12f + 0.75f, 1.25f, -1.60f), 0.12f, 0.05f); }
                GableWalls(k, 8.4f, 4.4f, 3.25f, 2.1f, late ? P.Hex(0xEADDBC) : P.WoodLight);
                Gable(k, 8.8f, 4.4f, 3.25f, 2.2f, 0.55f, late, 4, late ? 9 : 6, 11);
                // Horses look out of two boxes.
                foreach (int i in new[] { 0, 2 })
                {
                    Vector3 n = V((i - 1.5f) * 2.12f, 1.45f, -1.0f); Color c = i == 0 ? P.Hex(0x8A5230) : P.Hex(0xC9B08A);
                    k.Use(c); k.Tube(new[] { n + V(0, -0.2f, 0.25f), n + V(0, 0.35f, -0.25f), n + V(0, 0.62f, -0.42f) }, t => Lerp(0.30f, 0.19f, t), 7); k.Tube(new[] { n + V(0, 0.68f, -0.32f), n + V(0, 0.60f, -0.62f), n + V(0, 0.34f, -1.0f) }, t => Lerp(0.21f, 0.13f, t), 7);
                    k.Use(P.Black); for (int s = -1; s <= 1; s += 2) { k.Ball(n + V(s * 0.17f, 0.64f, -0.62f), 0.035f, 4, 3); } k.Use(c); for (int s = -1; s <= 1; s += 2) using (k.At(n + V(s * 0.11f, 0.86f, -0.32f))) k.Turn(4, 0.07f, 0, 0, 0.2f);
                    k.Use(P.Hex(0x3A2118)); k.Tube(new[] { n + V(0, 0.92f, -0.36f), n + V(0, 0.70f, -0.08f), n + V(0, 0.25f, 0.10f) }, t => 0.08f, 4, null, 0.5f, Vector3.right);
                }
            }
            // Horse shoe over the middle, paddock, hay, trough.
            k.Use(P.Gold, 0.7f); { var arc = new Vector3[8]; for (int j = 0; j < 8; j++) { float a = Mathf.Lerp(-140, 140, j / 7f) * Mathf.Deg2Rad; arc[j] = V(Mathf.Sin(a) * 0.72f, 6.45f + Mathf.Cos(a) * 0.80f, 2.2f); } k.Tube(arc, t => 0.17f, 5, null, 1, Vector3.forward); }
            Fence(k, V(-4.5f, 0, -4.4f), V(-4.5f, 0, 0.2f), 3, 1.2f); Fence(k, V(4.5f, 0, -4.4f), V(4.5f, 0, 0.2f), 3, 1.2f); Fence(k, V(-4.5f, 0, -4.4f), V(-1.3f, 0, -4.4f), 3, 1.2f); Fence(k, V(1.3f, 0, -4.4f), V(4.5f, 0, -4.4f), 3, 1.2f);
            k.Use(P.Hex(0xE0BC5E)); k.Lump(V(3.2f, 0.42f, -1.2f), V(1.0f, 0.75f, 0.9f), 1, 0.22f, 4); using (k.At(V(-3.4f, 0.42f, -0.9f), V(0, 25, 90))) k.Turn(9, 0, -0.5f, 0.55f, -0.5f, 0.55f, 0.5f, 0, 0.5f);
            k.Use(P.Wood); k.Box(V(-1.6f, 0.35f, -3.4f), V(2.0f, 0.55f, 0.75f), 0.05f); k.Use(P.Hex(0x5E9CC0), 0.6f); k.Box(V(-1.6f, 0.60f, -3.4f), V(1.75f, 0.08f, 0.52f));
            Flag(k, V(4.5f, 0, 4.5f), late ? 7.0f : 6.0f, 1.8f, 1.0f, P.Red); if (late) Flag(k, V(-4.5f, 0, 4.5f), 7.0f, 1.8f, 1.0f, P.Red);
            return Done(id, k);
        }

        public static Model Tower(string id, bool late)
        {
            var k = New(0.9f);
            StoneBase(k, 3.7f, 3.7f, 0.9f, 12, 3);
            if (late)
            {
                k.Use(Stone); k.Box(V(0, 3.4f, 0), V(3.1f, 5.4f, 3.1f), 0.16f, 0.86f, 0.86f);
                for (int side = 0; side < 4; side++) using (k.At(default, V(0, side * 90, 0))) for (int i = 0; i < 6; i++) { float v = R(side, i, 21); k.Use(P.Mix(StoneDark, P.Hex(0xC2B8A4), v)); float y = 1.3f + i * 0.8f, w = 1.55f - (y / 6.1f) * 0.2f; k.Box(V((v - 0.5f) * 1.9f, y, -w), V(0.75f + 0.3f * v, 0.42f, 0.18f), 0.06f); }
            }
            else
            {
                k.Use(P.Wood);
                for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) k.Beam(V(sx * 1.55f, 0.6f, sz * 1.55f), V(sx * 1.3f, 6.2f, sz * 1.3f), 0.36f, 0.36f, 0.07f);
                for (int side = 0; side < 4; side++) using (k.At(default, V(0, side * 90, 0))) { k.Beam(V(-1.5f, 1.0f, -1.5f), V(1.38f, 3.4f, -1.42f), 0.16f, 0.16f); k.Beam(V(1.38f, 3.6f, -1.42f), V(-1.3f, 6.0f, -1.32f), 0.16f, 0.16f); k.Box(V(0, 3.5f, -1.42f), V(2.9f, 0.20f, 0.20f)); }
                k.Use(P.WoodLight); for (int s = -1; s <= 1; s += 2) k.Beam(V(s * 0.28f, 0.6f, -1.75f), V(s * 0.28f, 6.3f, -1.45f), 0.08f, 0.08f); for (int i = 0; i < 9; i++) k.Box(V(0, 1.0f + i * 0.6f, -1.74f + i * 0.032f), V(0.6f, 0.07f, 0.08f));
            }
            // Platform with a parapet, roof, bell and flag.
            k.Use(P.WoodDark); k.Box(V(0, 6.15f, 0), V(3.9f, 0.30f, 3.9f), 0.06f);
            for (int side = 0; side < 4; side++) using (k.At(default, V(0, side * 90, 0))) for (int i = 0; i < 4; i++) { k.Use(late ? P.Mix(Stone, StoneDark, R(side, i, 30)) : P.Mul(P.WoodLight, 0.85f + 0.3f * R(side, i, 30))); k.Box(V((i - 1.5f) * 0.98f, 6.75f - (i % 2) * 0.12f, -1.85f), V(late ? 0.72f : 0.88f, 1.0f, 0.22f), late ? 0.06f : 0.03f); }
            k.Use(P.Wood); for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) k.Box(V(sx * 1.55f, 7.5f, sz * 1.55f), V(0.22f, 2.6f, 0.22f));
            for (int side = 0; side < 4; side++)
                using (k.At(V(0, 8.6f, 0), V(0, side * 90, 0)))
                {
                    k.Use(P.WoodDark); int a = k.Vert(V(-2.1f, 0, -2.1f), V(0, 0.6f, -0.8f), k.Paint); k.Vert(V(2.1f, 0, -2.1f), V(0, 0.6f, -0.8f), k.Paint); k.Vert(V(0, 2.3f, 0), V(0, 0.6f, -0.8f), k.Paint); k.Tri(a, a + 2, a + 1);
                    using (k.At(V(0, 0, -2.2f), V(-46, 0, 0)))
                        for (int r = 0; r < 4; r++) { int n = 5 - r; for (int c = 0; c < n; c++) { float v = R(r * 5 + c, side, 33), w = 0.92f; k.Use(late ? P.Mix(TileNow, P.Hex(0x7E3128), v * 0.6f) : P.Mix(P.Thatch, P.ThatchDark, v * 0.6f)); Shingle(k, V((c - (n - 1) * 0.5f) * w, 0, 0.35f + r * 0.76f), w * 0.98f, 1.0f, 0.18f + 0.05f * v, 0.05f); } }
                }
            Flag(k, V(0, 10.6f, 0), 1.9f, 1.5f, 0.85f, P.Red);
            k.Use(P.Gold, 0.8f); using (k.At(V(0, 7.6f, 0))) k.Turn(8, 0.36f, 0, 0.26f, 0.18f, 0.2f, 0.44f, 0, 0.52f);
            if (late) { Banner(k, V(0, 5.9f, -1.62f), 0.95f, 2.4f); Banner(k, V(0, 5.9f, 1.62f), 0.95f, 2.4f); }
            Torch(k, V(1.75f, 6.2f, -1.75f));
            return Done(id, k);
        }

        // ---- the raiders ----

        internal static void Tusk(Kit k, Vector3 foot, float yaw, float h, float r)
        {
            using (k.At(foot, V(0, yaw, 0))) { k.Use(P.Bone, 0.15f); k.Tube(new[] { V(0, -0.2f, 0), V(0, h * 0.35f, -h * 0.13f), V(0, h * 0.75f, -h * 0.06f), V(0, h, h * 0.18f) }, t => r * (1.06f - t), 6, t => P.Mix(P.Hex(0x8F7F66), P.Bone, t * 1.3f)); }
        }

        internal static void Glass(Kit k, Vector3 at, float h, int n, int seed)
        {
            // Grey glass: where the Fading has eaten the land.
            for (int i = 0; i < n; i++)
            {
                float v = R(i, seed, 50); k.Use(P.Mix(P.Fading, P.White, v * 0.5f), 0.9f);
                using (k.At(at + Polar(i * 137, 0.2f + 0.5f * v, -0.1f), V(28 * v, i * 137, 0))) k.Turn(5, 0.13f + 0.12f * v, 0, 0.17f + 0.12f * v, h * 0.55f * (0.6f + v), 0, h * (0.6f + v));
            }
        }

        public static Model Totem(string id)
        {
            var k = New(0.8f);
            Color wood = P.Hex(0x4A3340), dark = P.Hex(0x30222E), violet = P.Hex(0xC65CFF);
            // Mound with a ring of tusks.
            k.Use(P.Hex(0x5C5358)); k.Turn(12, 2.9f, 0, 2.6f, 0.30f, 1.8f, 0.62f, 0, 0.72f);
            for (int i = 0; i < 7; i++) Tusk(k, Polar(i * 360f / 7 + 25, 2.45f, 0.15f), i * 360f / 7 + 25 + 180, 2.3f + 0.5f * R(i, 40), 0.26f);
            // Pillar with three faces, each one angrier.
            float[] y = { 0.6f, 2.75f, 4.75f }, size = { 1.12f, 1.0f, 0.90f };
            for (int f = 0; f < 3; f++)
                using (k.At(V(0, y[f], 0), V(0, f == 1 ? 14 : f == 2 ? -9 : 0, 0), Vector3.one * size[f]))
                {
                    k.Use(P.Mix(wood, dark, f * 0.2f)); k.Box(V(0, 1.0f, 0), V(1.75f, 2.0f, 1.6f), 0.28f, 0.94f, 0.94f);
                    k.Use(P.Mix(wood, P.EnemyDark, 0.35f)); k.Box(V(0, 1.46f, -0.82f), V(1.85f, 0.34f, 0.5f), 0.12f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        using (k.At(V(s * 0.42f, 1.55f, -0.98f), V(0, 0, s * 20))) k.Box(default, V(0.66f, 0.20f, 0.3f), 0.06f);
                        k.Use(violet, 0, 1); k.Ball(V(s * 0.40f, 1.18f, -0.80f), V(0.20f, 0.15f, 0.10f), 7, 4);
                        k.Use(P.Mix(wood, P.EnemyDark, 0.35f));
                    }
                    k.Use(wood); k.Box(V(0, 1.02f, -0.92f), V(0.34f, 0.52f, 0.42f), 0.12f, 0.6f, 0.7f);
                    k.Use(dark); k.Box(V(0, 0.46f, -0.80f), V(1.25f, 0.46f, 0.14f), 0.05f);
                    k.Use(P.Bone); for (int i = 0; i < 4; i++) using (k.At(V((i - 1.5f) * 0.31f, i % 3 == 0 ? 0.26f : 0.66f, -0.90f), V(i % 3 == 0 ? 0 : 180, 0, 0))) k.Turn(4, 0.09f, 0, 0, i % 3 == 0 ? 0.42f : 0.26f);
                }
            // Wings of planks, horns, crown of fire, cloth, chains of skull charms.
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 3; i++) { k.Use(P.Mix(P.EnemyDark, P.Enemy, i * 0.3f)); using (k.At(V(s * 0.8f, 5.0f + i * 0.34f, 0.1f), V(0, 0, -s * (72 - i * 17)))) k.Box(V(0, 1.0f - i * 0.1f, 0), V(0.42f, 2.0f - i * 0.2f, 0.14f), 0.05f, 0.55f); }
                k.Use(P.Bone); k.Tube(new[] { V(s * 0.6f, 6.45f, 0), V(s * 1.25f, 6.75f, -0.1f), V(s * 1.5f, 7.5f, -0.25f), V(s * 1.15f, 8.2f, -0.35f) }, t => 0.24f * (1.05f - t), 6, t => P.Mix(P.Hex(0x7A6A58), P.Bone, t));
                Banner(k, V(s * 1.75f, 4.9f, -0.35f), 0.75f, 2.1f, 0, true);
            }
            k.Use(P.SteelDark, 0.4f); using (k.At(V(0, 6.55f, 0))) k.Turn(8, 0, 0, 0.45f, 0, 0.62f, 0.32f, 0.5f, 0.36f, 0, 0.30f);
            k.Use(violet, 0, 1); k.Bend = p => Mathf.Max(0, p.y - 6.9f) * 0.2f; for (int i = 0; i < 5; i++) using (k.At(V(0, 6.82f, 0) + Polar(i * 72, i == 0 ? 0 : 0.26f), V(0, i * 50, 0))) k.Turn(5, 0.12f, 0, 0.20f, 0.18f, 0.12f, 0.52f, 0, 0.75f + 0.35f * R(i, 41)); k.Bend = null;
            Glass(k, V(2.0f, 0.3f, -1.6f), 1.1f, 4, 1); Glass(k, V(-2.1f, 0.3f, 1.2f), 1.3f, 4, 2);
            Torch(k, V(-1.7f, 0.5f, -2.0f), true); Torch(k, V(1.2f, 0.5f, -2.3f), true);
            return Done(id, k);
        }

        public static Model Hut(string id)
        {
            var k = New(0.8f);
            Color hide = P.Hex(0x8A6F62), hideDark = P.Hex(0x5A4550);
            k.Use(P.Hex(0x5C5358)); k.Turn(12, 2.9f, 0, 2.75f, 0.12f, 0, 0.16f);
            // Tent of hides over tusks. The front stays open.
            k.Sheet(14, 5, (u, v) =>
            {
                float a = Lerp(208, 512, 1 - u), fold = 0.10f * Mathf.Cos(u * Mathf.PI * 14) * (1 - v * 0.7f), r = Lerp(2.45f, 0.42f, Mathf.Pow(v, 0.80f)) + fold;
                return Polar(a, r, 0.1f + 3.5f * v);
            }, true, (u, v) => P.Mul(P.Mix(hide, hideDark, ((int)(u * 6.99f) % 2) * 0.6f), 0.7f + 0.45f * v));
            foreach (float a in new[] { 146f, 214f, 62f, 298f, 0f }) Tusk(k, Polar(a, 2.62f, 0), a + 180, 2.7f, 0.21f);
            for (int i = 0; i < 6; i++) { k.Use(P.WoodDark); Vector3 o = Polar(i * 60 + 10, 1); k.Beam(o * 0.55f + V(0, 3.2f, 0), o * -0.42f + V(0, 4.5f + 0.4f * R(i, 44), 0), 0.12f, 0.12f, 0, 0.6f); }
            // Violet cloth over the opening, dark inside, a warm-wrong light.
            k.Use(P.Hex(0x1E1620)); k.Ball(V(0, 0.9f, 0.3f), V(1.5f, 1.4f, 1.2f), 8, 5);
            k.Use(P.Hex(0xC65CFF), 0, 0.9f); k.Ball(V(0, 0.75f, -0.95f), V(0.24f, 0.24f, 0.14f), 7, 5);
            k.Use(P.Enemy); k.Sheet(5, 2, (u, v) => V((u - 0.5f) * 2.3f, 2.25f - 0.75f * (1 - v) - 0.25f * Mathf.Abs(Mathf.Sin(u * 9.4f)) * (1 - v), -1.95f + 0.45f * v), true, (u, v) => P.Mul(P.Enemy, 0.6f + 0.4f * v));
            // Skull of a big animal over the door.
            using (k.At(V(0, 2.55f, -1.72f), V(-18, 0, 0))) { k.Use(P.Bone); k.Ball(default, V(0.36f, 0.30f, 0.30f), 8, 5); k.Box(V(0, -0.26f, -0.16f), V(0.36f, 0.42f, 0.30f), 0.08f, 1.2f); k.Use(P.Black); for (int s = -1; s <= 1; s += 2) k.Ball(V(s * 0.15f, -0.02f, -0.26f), V(0.09f, 0.10f, 0.07f), 6, 4); k.Use(P.Bone); for (int s = -1; s <= 1; s += 2) k.Tube(new[] { V(s * 0.28f, 0.12f, 0), V(s * 0.72f, 0.22f, 0), V(s * 0.95f, 0.62f, 0) }, t => 0.11f * (1.05f - t), 5); }
            // Pot on a fire, bones, fence of spikes.
            using (k.At(V(1.75f, 0.1f, -2.0f))) { k.Use(P.Hex(0x3A3640), 0.5f); k.Turn(9, 0, 0.32f, 0.30f, 0.34f, 0.46f, 0.62f, 0.40f, 0.92f, 0.46f, 0.98f, 0.34f, 0.96f, 0, 0.84f); k.Use(P.Hex(0x9BE05A), 0, 0.8f); k.Turn(9, 0.36f, 0.90f, 0, 0.93f); k.Use(P.WoodDark); for (int i = 0; i < 4; i++) k.Beam(Polar(i * 90 + 45, 0.55f), Polar(i * 90 + 225, 0.12f, 0.2f), 0.12f, 0.12f); k.Use(P.Fire, 0, 1); for (int i = 0; i < 4; i++) using (k.At(Polar(i * 90, 0.24f, 0.08f))) k.Turn(4, 0.09f, 0, 0.10f, 0.12f, 0, 0.36f); }
            for (int i = 0; i < 4; i++) { k.Use(P.WoodDark); Vector3 o = Polar(232 + i * 12, 2.75f); using (k.At(o, V(-24, 232 + i * 12, 0))) k.Turn(5, 0.12f, 0, 0.11f, 1.1f, 0, 1.5f); }
            Glass(k, V(-1.9f, 0.05f, 1.9f), 0.8f, 3, 5);
            return Done(id, k);
        }

        // ---- while it is built, and when it has fallen ----

        public static Model Site(string id, float size)
        {
            var k = New(0.9f); float h = size * 0.5f - 0.3f; int n = size > 7 ? 3 : 2;
            k.Use(P.Hex(0x8C6A48)); k.Box(V(0, 0.02f, 0), V(size - 0.4f, 0.12f, size - 0.4f), 0.05f);
            for (int side = 0; side < 4; side++)
                using (k.At(default, V(0, side * 90, 0)))
                {
                    for (int i = 0; i < n; i++) { float x = -h + 2 * h * i / n; k.Use(P.WoodLight); k.Box(V(x, 1.3f, -h), V(0.20f, 2.6f + 0.4f * R(side, i, 60), 0.20f), 0.04f); }
                    k.Use(P.Wood); k.Beam(V(-h, 2.0f, -h - 0.05f), V(h, 2.0f, -h - 0.05f), 0.12f, 0.16f); if (side != 0) { k.Beam(V(-h, 0.95f, -h - 0.05f), V(h, 0.95f, -h - 0.05f), 0.12f, 0.16f); k.Beam(V(-h, 0.2f, -h), V(-h + size * 0.3f, 2.0f, -h), 0.10f, 0.10f); }
                }
            k.Use(P.WoodLight); for (int i = 0; i < 4; i++) { k.Paint = P.Mul(P.WoodLight, 0.8f + 0.4f * R(i, 61)); k.Box(V(-h * 0.35f, 2.12f, -h * 0.9f + i * 0.36f + 0.1f), V(h * 1.3f, 0.08f, 0.32f)); }
            Logs(k, V(h * 0.35f, 0.08f, h * 0.35f), Mathf.Min(2.4f, size * 0.32f), 3, 0.17f, 20); Crate(k, V(-h * 0.45f, 0.08f, h * 0.4f), 0.7f, 15);
            for (int i = 0; i < 5; i++) { k.Use(P.Mix(StoneDark, P.Hex(0xBDB3A0), R(i, 62))); k.Box(V(h * 0.4f + (i % 3 - 1) * 0.45f, 0.22f + (i / 3) * 0.28f, -h * 0.35f), V(0.42f, 0.28f, 0.34f), 0.06f); }
            return Done(id, k, 0.8f);
        }

        public static Model Rubble(string id, float size)
        {
            var k = New(0.9f); float h = size * 0.5f - 0.6f;
            k.Use(P.Hex(0x4A3F3C)); k.Turn(11, h * 1.05f, 0, h * 0.85f, 0.12f, h * 0.4f, 0.35f, 0, 0.42f);
            for (int i = 0; i < 16; i++) { float v = R(i, 70), r = h * Mathf.Sqrt(R(i, 71)); k.Use(P.Mul(P.Mix(StoneDark, P.Hex(0xBDB3A0), v), 0.75f)); k.Lump(Polar(i * 137, r, 0.15f + 0.4f * (1 - r / h)), Vector3.one * (0.22f + 0.32f * v), 0, 0.25f, i, true); }
            for (int i = 0; i < 12; i++) { float v = R(i, 72); Vector3 o = Polar(i * 97, h * 0.75f * R(i, 73), 0.25f); k.Use(P.Mix(P.Hex(0x2A2224), P.WoodDark, v)); k.Beam(o, o + V((v - 0.5f) * size * 0.35f, 0.5f + size * 0.12f * R(i, 74), (R(i, 75) - 0.5f) * size * 0.35f), 0.22f, 0.22f, 0.04f); }
            k.Use(P.Hex(0xFF7A2E), 0, 0.9f); for (int i = 0; i < 6; i++) k.Lump(Polar(i * 61, h * 0.5f * R(i, 76), 0.38f), Vector3.one * 0.10f, 0, 0.3f, i);
            return Done(id, k);
        }
    }
}
