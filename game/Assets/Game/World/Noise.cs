// Smooth noise that is the same on every computer. No Unity call, no memory.
using System.Runtime.CompilerServices;
using UnityEngine;

namespace CM.World
{
    internal static class Noise
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static float Corner(int x, int z, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + z * 668265263 + seed * 974634777);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) * (1f / 65535f);
            }
        }

        /// 0..1. Size = metres from one hill to the next.
        public static float At(float x, float z, float size, int seed)
        {
            x /= size; z /= size;
            int ix = Mathf.FloorToInt(x), iz = Mathf.FloorToInt(z);
            float fx = x - ix, fz = z - iz;
            fx = fx * fx * fx * (fx * (fx * 6 - 15) + 10); fz = fz * fz * fz * (fz * (fz * 6 - 15) + 10);
            float a = Corner(ix, iz, seed), b = Corner(ix + 1, iz, seed), c = Corner(ix, iz + 1, seed), d = Corner(ix + 1, iz + 1, seed);
            return a + (b - a) * fx + (c + (d - c) * fx - a - (b - a) * fx) * fz;
        }

        /// Several sizes on top of each other, 0..1.
        public static float Sum(float x, float z, float size, int octaves, int seed)
        {
            float sum = 0, weight = 0, a = 1;
            for (int i = 0; i < octaves; i++)
            {
                sum += a * At(x, z, size, seed + i * 19);
                weight += a; a *= 0.5f; size *= 0.47f;
                float t = x * 0.8f - z * 0.6f; z = x * 0.6f + z * 0.8f; x = t;      // turned, so that no lattice shows
            }
            return sum / weight;
        }

        /// Sharp crests like mountains, 0..1.
        public static float Ridge(float x, float z, float size, int octaves, int seed)
        {
            float sum = 0, weight = 0, a = 1, carry = 1;
            for (int i = 0; i < octaves; i++)
            {
                float v = At(x, z, size, seed + i * 23) * 2 - 1, r = 1.06f - Mathf.Sqrt(v * v + 0.0036f);      // a crest, not a needle
                r *= r;
                sum += a * r * carry; weight += a;
                carry = Mathf.Clamp01(r * 1.6f); a *= 0.5f; size *= 0.48f;
                float t = x * 0.8f - z * 0.6f; z = x * 0.6f + z * 0.8f; x = t;
            }
            return sum / weight;
        }

        /// 0..1 from two whole numbers, for places and sizes of things.
        public static float Pick(int a, int b) => Corner(a, b, 7919);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float Step(float from, float to, float x)
        {
            float t = Mathf.Clamp01((x - from) / (to - from));
            return t * t * (3 - 2 * t);
        }
    }
}
