// The painted textures, made in code while the game starts. Every picture is painted like a painter does it: many dabs of a brush, one over
// the other, each with its own tone, a light and a dark side and a little height. All pictures join at their edges.
//   red: tone (0.5 = the colour stays as it is), green and blue: slope of the surface along u and v, alpha: cold (0) to warm (1)
using System;
using System.Threading.Tasks;
using UnityEngine;

namespace CM.Art
{
    internal static class Paintbox
    {
        public const int Size = 512, Layers = 14;            // one for each Matter from Paint on
        const int Mask = Size - 1;

        sealed class Canvas
        {
            public readonly float[] Tone = new float[Size * Size], High = new float[Size * Size], Warm = new float[Size * Size];
            readonly int seed; int dabs;

            public Canvas(int s, float tone = 0.5f) { seed = s; for (int i = 0; i < Tone.Length; i++) { Tone[i] = tone; Warm[i] = 0.5f; } }

            /// 0..1, the next number of chance.
            public float Next() => Num.Hash(++dabs, seed, 977);
            public float Range(float a, float b) => a + (b - a) * Next();

            /// Soft noise that joins at the edges. period = cells over the picture. -1..1
            public float Noise(float u, float v, int pu, int pv, int s)
            {
                float x = u * pu, y = v * pv; int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y); float fx = Num.Ease(x - ix), fy = Num.Ease(y - iy);
                int x0 = Wrap(ix, pu), x1 = Wrap(ix + 1, pu), y0 = Wrap(iy, pv), y1 = Wrap(iy + 1, pv);
                return Num.Lerp(Num.Lerp(Num.Hash(x0, y0, s + seed), Num.Hash(x1, y0, s + seed), fx), Num.Lerp(Num.Hash(x0, y1, s + seed), Num.Hash(x1, y1, s + seed), fx), fy) * 2 - 1;
            }
            static int Wrap(int i, int n) { i %= n; return i < 0 ? i + n : i; }

            public void Each(Action<int, float, float> f) { for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++) f(y * Size + x, (x + 0.5f) / Size, (y + 0.5f) / Size); }

            /// One dab. length and width are half sizes in parts of the picture, angle in degrees from upright. point: 0 = blunt, 1 = pointed at both ends, 2 = pointed at the top only.
            /// side: how much lighter one long side is. dome: height in the middle. shade: dark line beside the dab, so that it lies on top. bristle: stripes of the brush.
            public void Dab(float u, float v, float length, float width, float angle, float tone, float warm, float cover, int point = 0, float side = 0, float dome = 0, float shade = 0, float bristle = 0, float bow = 0)
            {
                float a = angle * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a); float reach = (shade > 0 ? 1.45f : 1.05f) * width + Mathf.Abs(bow) * length;
                float ex = Mathf.Abs(s) * length + Mathf.Abs(c) * reach, ey = Mathf.Abs(c) * length + Mathf.Abs(s) * reach; int id = ++dabs;
                int x0 = (int)Math.Floor((u - ex) * Size), x1 = (int)((u + ex) * Size) + 1, y0 = (int)Math.Floor((v - ey) * Size), y1 = (int)((v + ey) * Size) + 1;
                for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                {
                    float dx = (x + 0.5f) / Size - u, dy = (y + 0.5f) / Size - v, along = (dx * s + dy * c) / length, across = (dx * c - dy * s) / width;
                    if (along < -1 || along > 1) continue;
                    across += bow * (along * along - 0.4f) * length / width;
                    float t = point == 0 ? 1 - 0.35f * along * along * along * along : point == 1 ? Mathf.Sqrt(Mathf.Max(0, 1 - along * along)) * (1 - 0.35f * Mathf.Max(0, along)) : along < -0.4f ? 1 : Mathf.Sqrt(Mathf.Max(0, 1 - (along + 0.4f) / 1.4f));
                    if (t < 0.02f) continue; float b = across / t, off = Mathf.Abs(b); int i = (y & Mask) * Size + (x & Mask);
                    if (off > 1) { if (shade > 0 && off < 1.45f) { float k = 1 - shade * (1 - (off - 1) / 0.45f) * cover; Tone[i] *= k; High[i] *= k; } continue; }
                    float edge = Mathf.Min(1, (1 - off) * width * t * Size * 0.7f) * cover;
                    if (point == 0) edge *= Mathf.Min(1, (1 - Mathf.Abs(along)) * 5);
                    float value = tone + side * b; if (bristle > 0) { float q = b * 6 + 40; int iq = (int)q; value += bristle * (Num.Lerp(Num.Hash(iq, id), Num.Hash(iq + 1, id), q - iq) - 0.5f); }
                    Tone[i] = Num.Lerp(Tone[i], value, edge); Warm[i] = Num.Lerp(Warm[i], warm, edge); if (dome != 0) High[i] = Num.Lerp(High[i], dome * (1 - b * b) + (point == 0 ? 0 : dome * 0.4f * along), edge);
                }
            }

            /// Edges of the dabs become round: without this the light draws dotted lines along them.
            public void Soften()
            {
                var from = (float[])High.Clone();
                for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++)
                {
                    int l = x - 1 & Mask, r = x + 1 & Mask, d = (y - 1 & Mask) * Size, o = y * Size, u = (y + 1 & Mask) * Size;
                    High[o + x] = from[o + x] * 0.25f + (from[o + l] + from[o + r] + from[d + x] + from[u + x]) * 0.125f + (from[d + l] + from[d + r] + from[u + l] + from[u + r]) * 0.0625f;
                }
            }

            /// Cells like cut stone: distance to the edge of the cell in e, number of the cell in id.
            public void Cells(float u, float v, int n, int s, out float e, out int id)
            {
                float x = u * n, y = v * n, f1 = 9, f2 = 9; int ix = (int)x, iy = (int)y; id = 0;
                for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
                {
                    int cx = Wrap(ix + i, n), cy = Wrap(iy + j, n); float px = ix + i + 0.15f + 0.7f * Num.Hash(cx, cy, s), py = iy + j + 0.15f + 0.7f * Num.Hash(cx, cy, s + 1), d = Mathf.Sqrt((px - x) * (px - x) + (py - y) * (py - y));
                    if (d < f1) { f2 = f1; f1 = d; id = cy * n + cx; } else if (d < f2) f2 = d;
                }
                e = f2 - f1;
            }
        }

        static void Paint(Canvas c, Matter m)
        {
            switch (m)
            {
                case Matter.Paint: for (int i = 0; i < 1500; i++) c.Dab(c.Next(), c.Next(), c.Range(0.04f, 0.11f), c.Range(0.012f, 0.03f), c.Range(-35, 35), c.Range(0.40f, 0.60f), c.Range(0.25f, 0.75f), 0.6f, 0, 0.02f, 0.0012f, 0, 0.10f, c.Range(-0.1f, 0.1f)); break;
                case Matter.Wood:
                    for (int i = 0; i < 260; i++) c.Dab(c.Next(), c.Next(), c.Range(0.2f, 0.5f), c.Range(0.02f, 0.05f), c.Range(-2, 2), c.Range(0.38f, 0.60f), c.Range(0.35f, 0.75f), 0.7f, 0, 0.03f, 0.003f, 0, 0.12f, c.Range(-0.02f, 0.02f));
                    for (int i = 0; i < 5; i++)
                    {
                        float u = c.Next(), v = c.Next(), r = c.Range(0.018f, 0.030f);      // knots with rings
                        for (int q = 5; q >= 0; q--) c.Dab(u, v, r * (1 + q * 0.55f), r * (0.55f + q * 0.33f), 0, q % 2 == 0 ? 0.36f : 0.52f, 0.6f, 0.75f, 1, 0, 0.002f * (6 - q), 0);
                        c.Dab(u, v, r * 0.7f, r * 0.45f, 0, 0.24f, 0.5f, 1, 1, 0, -0.004f);
                    }
                    for (int i = 0; i < 170; i++) c.Dab(c.Next(), c.Next(), c.Range(0.06f, 0.24f), c.Range(0.0016f, 0.0042f), c.Range(-3, 3), c.Range(0.20f, 0.32f), 0.45f, 0.75f, 1, 0, -0.006f, 0, 0, c.Range(-0.03f, 0.03f));
                    for (int i = 0; i < 120; i++) c.Dab(c.Next(), c.Next(), c.Range(0.05f, 0.2f), c.Range(0.0016f, 0.004f), c.Range(-3, 3), c.Range(0.64f, 0.74f), 0.7f, 0.6f, 1, 0, 0.005f, 0, 0, c.Range(-0.03f, 0.03f)); break;
                case Matter.Stone:
                    for (int i = 0; i < 700; i++) c.Dab(c.Next(), c.Next(), c.Range(0.03f, 0.11f), c.Range(0.02f, 0.06f), c.Range(0, 180), c.Range(0.40f, 0.60f), c.Range(0.3f, 0.7f), 0.6f, 0, c.Range(-0.05f, 0.05f), 0.006f, 0, 0.05f);
                    c.Each((i, u, v) =>
                    {
                        float bu = u + 0.02f * c.Noise(u, v, 9, 9, 3), bv = v + 0.02f * c.Noise(u, v, 9, 9, 4); c.Cells(bu - Mathf.Floor(bu), bv - Mathf.Floor(bv), 4, 71, out float e, out int id);
                        float t = Num.Hash(id, 5) - 0.5f, crack = 1 - Num.Ease(e / 0.05f), light = Num.Ease((e - 0.04f) / 0.05f) * (1 - Num.Ease((e - 0.10f) / 0.12f));
                        c.Tone[i] += t * 0.10f + light * 0.07f - crack * 0.13f; c.High[i] += Num.Ease(e / 0.22f) * 0.012f; c.Warm[i] += t * 0.4f;
                    });
                    for (int i = 0; i < 170; i++) c.Dab(c.Next(), c.Next(), c.Range(0.004f, 0.012f), c.Range(0.003f, 0.007f), c.Range(0, 180), c.Range(0.36f, 0.44f), 0.5f, 0.6f, 1, 0.05f, -0.002f); break;
                case Matter.Cloth:
                    for (int i = 0; i < 900; i++) c.Dab(c.Next(), c.Next(), c.Range(0.06f, 0.18f), c.Range(0.010f, 0.030f), c.Range(-9, 9), c.Range(0.42f, 0.58f), c.Range(0.35f, 0.65f), 0.5f, 0, 0.03f, 0.004f, 0, 0.05f, c.Range(-0.08f, 0.08f));
                    c.Each((i, u, v) => { float weave = Mathf.Sin(u * 96 * Mathf.PI * 2) * Mathf.Sin(v * 96 * Mathf.PI * 2); c.Tone[i] += 0.018f * weave; c.High[i] += 0.0006f * weave; }); break;
                case Matter.Straw:
                    for (int i = 0; i < c.Tone.Length; i++) c.Tone[i] = 0.28f;
                    for (int i = 0; i < 1700; i++) { float t = c.Next(); c.Dab(c.Next(), c.Next(), c.Range(0.07f, 0.2f), c.Range(0.0035f, 0.0075f), c.Range(-9, 9), 0.36f + 0.30f * t, c.Range(0.35f, 0.85f), 0.95f, 2, 0.05f, 0.006f + 0.004f * t, 0.35f, 0, c.Range(-0.05f, 0.05f)); } break;
                case Matter.Leather:
                    for (int i = 0; i < 900; i++) c.Dab(c.Next(), c.Next(), c.Range(0.02f, 0.07f), c.Range(0.015f, 0.04f), c.Range(0, 180), c.Range(0.42f, 0.58f), c.Range(0.35f, 0.7f), 0.5f, 0, 0.03f, 0.003f, 0, 0.06f);
                    for (int i = 0; i < 260; i++) c.Dab(c.Next(), c.Next(), c.Range(0.02f, 0.06f), c.Range(0.0014f, 0.003f), c.Range(0, 180), c.Range(0.28f, 0.38f), 0.5f, 0.6f, 1, 0, -0.004f, 0, 0, c.Range(-0.2f, 0.2f));
                    for (int i = 0; i < 90; i++) c.Dab(c.Next(), c.Next(), c.Range(0.01f, 0.05f), c.Range(0.0014f, 0.003f), c.Range(0, 180), 0.68f, 0.7f, 0.5f, 1); break;
                case Matter.Metal:
                    for (int i = 0; i < 500; i++) c.Dab(c.Next(), c.Next(), c.Range(0.08f, 0.24f), c.Range(0.006f, 0.022f), c.Range(-14, 14), c.Range(0.41f, 0.60f), c.Range(0.3f, 0.6f), 0.5f, 0, 0.04f, 0.0008f, 0, 0.05f);
                    for (int i = 0; i < 22; i++) c.Dab(c.Next(), c.Next(), c.Range(0.02f, 0.05f), c.Range(0.02f, 0.04f), c.Range(0, 180), 0.48f, 0.45f, 0.4f, 1, 0.06f, -0.0025f);
                    for (int i = 0; i < 110; i++) c.Dab(c.Next(), c.Next(), c.Range(0.01f, 0.06f), c.Range(0.0010f, 0.0024f), c.Range(0, 180), c.Next() < 0.5f ? 0.75f : 0.3f, 0.5f, 0.6f, 1, 0, -0.002f); break;
                case Matter.Skin: for (int i = 0; i < 700; i++) c.Dab(c.Next(), c.Next(), c.Range(0.03f, 0.10f), c.Range(0.02f, 0.05f), c.Range(-60, 60), c.Range(0.455f, 0.54f), c.Range(0.35f, 0.75f), 0.45f, 0, 0.01f, 0.0010f, 0, 0.025f, c.Range(-0.2f, 0.2f)); break;
                case Matter.Leaf:
                    for (int i = 0; i < c.Tone.Length; i++) c.Tone[i] = 0.24f;
                    for (int i = 0; i < 2200; i++) { float t = i / 2200f * 0.7f + 0.3f * c.Next(); c.Dab(c.Next(), c.Next(), c.Range(0.026f, 0.044f), c.Range(0.013f, 0.021f), c.Range(-60, 60) + 180, 0.30f + 0.32f * t, 0.25f + 0.55f * t * c.Next() + 0.1f, 0.97f, 1, 0.07f, 0.010f + 0.006f * t, 0.42f); } break;
                case Matter.Bark:
                    for (int i = 0; i < c.Tone.Length; i++) c.Tone[i] = 0.24f;
                    for (int i = 0; i < 420; i++) c.Dab(c.Next(), c.Next(), c.Range(0.05f, 0.16f), c.Range(0.012f, 0.028f), c.Range(-10, 10), c.Range(0.40f, 0.62f), c.Range(0.3f, 0.75f), 0.92f, 1, 0.09f, 0.018f, 0.5f, 0.12f, c.Range(-0.12f, 0.12f)); break;
                case Matter.Fur:
                    for (int i = 0; i < c.Tone.Length; i++) c.Tone[i] = 0.36f;
                    for (int i = 0; i < 1500; i++) c.Dab(c.Next(), c.Next(), c.Range(0.05f, 0.12f), c.Range(0.006f, 0.015f), 180 + c.Range(-16, 16), c.Range(0.38f, 0.62f), c.Range(0.3f, 0.75f), 0.85f, 2, 0.06f, 0.007f, 0.22f, 0.10f, c.Range(-0.12f, 0.12f)); break;
                case Matter.Plaster:
                    for (int i = 0; i < 900; i++) c.Dab(c.Next(), c.Next(), c.Range(0.04f, 0.14f), c.Range(0.02f, 0.05f), c.Range(0, 180), c.Range(0.43f, 0.57f), c.Range(0.35f, 0.75f), 0.5f, 0, 0.02f, 0.003f, 0, 0.05f, c.Range(-0.3f, 0.3f));
                    for (int i = 0; i < 60; i++) c.Dab(c.Next(), c.Next(), c.Range(0.02f, 0.07f), c.Range(0.0014f, 0.003f), c.Range(0, 180), 0.36f, 0.6f, 0.5f, 1, 0, -0.003f, 0, 0, c.Range(-0.3f, 0.3f)); break;
                case Matter.Crystal:
                    c.Each((i, u, v) => { c.Cells(u, v, 5, 91, out float e, out int id); float t = Num.Hash(id, 8); c.Tone[i] = 0.40f + 0.22f * t + 0.16f * (1 - Num.Ease(e / 0.06f)); c.High[i] = 0.02f * (t - 0.5f) * Num.Ease(e / 0.1f); c.Warm[i] = Num.Hash(id, 9); });
                    for (int i = 0; i < 90; i++) c.Dab(c.Next(), c.Next(), c.Range(0.05f, 0.2f), c.Range(0.002f, 0.010f), c.Range(20, 50), 0.70f, 0.4f, 0.4f, 1); break;
                case Matter.Soil:
                    for (int i = 0; i < 1100; i++) c.Dab(c.Next(), c.Next(), c.Range(0.015f, 0.05f), c.Range(0.012f, 0.03f), c.Range(0, 180), c.Range(0.36f, 0.60f), c.Range(0.35f, 0.75f), 0.8f, 1, 0.05f, 0.012f, 0.25f, 0.05f);
                    for (int i = 0; i < 90; i++) c.Dab(c.Next(), c.Next(), c.Range(0.006f, 0.014f), c.Range(0.005f, 0.011f), c.Range(0, 180), c.Range(0.6f, 0.75f), 0.4f, 1, 1, 0.1f, 0.014f, 0.5f); break;
            }
        }

        /// All pictures as bytes (RGBA), one after the other.
        public static byte[][] Bake()
        {
            var all = new byte[Layers][];
            Parallel.For(0, Layers, new ParallelOptions { MaxDegreeOfParallelism = Mathf.Clamp(Environment.ProcessorCount / 4, 1, 4) }, l =>
            {
                var c = new Canvas(l * 131 + 7); Paint(c, (Matter)(l + 2)); c.Soften();
                // The mean tone is 0.5, so a picture never changes the colour of the whole model.
                double sum = 0; foreach (float t in c.Tone) sum += t; float even = 0.5f / Mathf.Max(0.05f, (float)(sum / c.Tone.Length));
                var b = new byte[Size * Size * 4]; const float steep = Size / 8f;                 // slope -2..2 becomes 0..1
                for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++)
                {
                    int i = y * Size + x; float du = c.High[y * Size + (x + 1 & Mask)] - c.High[y * Size + (x - 1 & Mask)], dv = c.High[(y + 1 & Mask) * Size + x] - c.High[(y - 1 & Mask) * Size + x];
                    b[i * 4] = To(c.Tone[i] * even); b[i * 4 + 1] = To(0.5f + du * steep); b[i * 4 + 2] = To(0.5f + dv * steep); b[i * 4 + 3] = To(c.Warm[i]);
                }
                all[l] = b;
            });
            return all;
        }
        static byte To(float x) => (byte)(Mathf.Clamp01(x) * 255 + 0.5f);
    }
}
