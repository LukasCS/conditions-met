// The painted surfaces of all lands: grass, rock, snow, leaves ... made in code once, when the first valley is shown.
// Two texture arrays with 16 layers of 512 x 512 that repeat without a seam:
//   _CMGroundTint   rgb = colour / 2 around 0.5 (the colour itself comes from the climate), a = height of the paint
//   _CMGroundShape  rg = slope, b = shade in the hollows, a = gloss
// Real textures are smoothed by the graphics card in the distance; noise made in a shader flickers in a headset.
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace CM.World
{
    /// Layers of the arrays. The numbers stand in CMWorld.hlsl too.
    internal enum Paint { Grass = 0, Dirt = 1, Rock = 2, Leaves = 3, Sand = 4, Snow = 5, Steppe = 6, Moss = 7, Strata = 8, Glass = 9, Pebbles = 10, Crown = 11, Ripples = 12, Ice = 13, Noise = 14, Bark = 15 }

    internal static class Painter
    {
        public const int Size = 512, Layers = 16;
        static Texture2DArray tint, shape;
        static readonly int TintId = Shader.PropertyToID("_CMGroundTint"), ShapeId = Shader.PropertyToID("_CMGroundShape");

        public static float Seconds { get; private set; }

        /// Makes the textures when they are not there, and gives them to all shaders.
        public static void Use()
        {
            if (!SystemInfo.supports2DArrayTextures) return;      // the start test runs without a graphics card
            if (tint == null || shape == null) Make();
            Shader.SetGlobalTexture(TintId, tint); Shader.SetGlobalTexture(ShapeId, shape);
        }

        static Texture2DArray Array(string name) => new Texture2DArray(Size, Size, Layers, TextureFormat.RGBA32, true, true)
            { name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8, hideFlags = HideFlags.HideAndDontSave };

        static void Make()
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            tint = Array("Ground tint"); shape = Array("Ground shape");
            var raw = new NativeArray<float4>[Layers]; var gloss = new NativeArray<float>[Layers];
            var colours = new NativeArray<Color32>[Layers]; var slopes = new NativeArray<Color32>[Layers];
            var jobs = new NativeArray<JobHandle>(Layers, Allocator.TempJob);
            for (int i = 0; i < Layers; i++)
            {
                raw[i] = new NativeArray<float4>(Size * Size, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
                gloss[i] = new NativeArray<float>(Size * Size, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
                colours[i] = new NativeArray<Color32>(Size * Size, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
                slopes[i] = new NativeArray<Color32>(Size * Size, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
                var first = new PaintJob { Layer = i, Raw = raw[i], Gloss = gloss[i] }.Schedule(Size, 16);
                jobs[i] = new ShapeJob { Layer = i, Raw = raw[i], Gloss = gloss[i], Colours = colours[i], Slopes = slopes[i] }.Schedule(Size, 16, first);
            }
            JobHandle.CompleteAll(jobs);
            for (int i = 0; i < Layers; i++)
            {
                tint.SetPixelData(colours[i], 0, i); shape.SetPixelData(slopes[i], 0, i);
                raw[i].Dispose(); gloss[i].Dispose(); colours[i].Dispose(); slopes[i].Dispose();
            }
            jobs.Dispose();
            tint.Apply(true, true); shape.Apply(true, true);
            Seconds = (float)clock.Elapsed.TotalSeconds;
        }

        // ---------- small tools; every one repeats after "period" cells ----------

        static float Hash(int2 c, int seed)
        {
            uint h = (uint)(c.x * 374761393 + c.y * 668265263 + seed * 974634777);
            h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16;
            return (h & 0xffffff) * (1f / 16777215f);
        }

        static int2 Wrap(int2 c, int period) => ((c % period) + period) % period;

        static float Smooth(float2 p, int period, int seed)
        {
            int2 i = (int2)math.floor(p); float2 f = p - i; f = f * f * f * (f * (f * 6 - 15) + 10);
            int2 a = Wrap(i, period), b = Wrap(i + 1, period);
            return math.lerp(math.lerp(Hash(a, seed), Hash(new int2(b.x, a.y), seed), f.x), math.lerp(Hash(new int2(a.x, b.y), seed), Hash(b, seed), f.x), f.y);
        }

        static float Streaks(float2 uv, int2 period, int seed)
        {
            float2 p = uv * period; int2 i = (int2)math.floor(p); float2 f = p - i; f = f * f * (3 - 2 * f);
            int2 a = ((i % period) + period) % period, b = (((i + 1) % period) + period) % period;
            return math.lerp(math.lerp(Hash(a, seed), Hash(new int2(b.x, a.y), seed), f.x), math.lerp(Hash(new int2(a.x, b.y), seed), Hash(b, seed), f.x), f.y);
        }

        static float Sum(float2 uv, int period, int octaves, int seed)
        {
            float sum = 0, weight = 0, a = 1;
            for (int i = 0; i < octaves; i++) { sum += a * Smooth(uv * period, period, seed + i * 17); weight += a; a *= 0.5f; period *= 2; }
            return sum / weight;
        }

        /// Cells: x = distance to the border between two cells, y = distance to the middle, zw = middle. id = number of the cell.
        static float4 Cells(float2 p, int period, float wild, int seed, out float id)
        {
            int2 i = (int2)math.floor(p); float best = 9, second = 9; float2 middle = 0; id = 0;
            for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                {
                    int2 c = i + new int2(x, y), w = Wrap(c, period);
                    float2 at = (float2)c + 0.5f + (new float2(Hash(w, seed), Hash(w, seed + 1)) - 0.5f) * wild;
                    float d = math.length(p - at);
                    if (d < best) { second = best; best = d; middle = at; id = Hash(w, seed + 2); } else if (d < second) second = d;
                }
            return new float4(second - best, best, middle);
        }

        struct Dab { public float Height, Id, Along, Across; }

        /// Brush dabs that lie over each other like leaves or tiles. Angle in radians, wild 0..1 turns them.
        static Dab Dabs(float2 p, int period, float longer, float wider, float angle, float wild, int seed)
        {
            int2 i = (int2)math.floor(p); var top = new Dab { Height = 0 };
            for (int y = -2; y <= 2; y++)
                for (int x = -2; x <= 2; x++)
                {
                    int2 c = i + new int2(x, y), w = Wrap(c, period);
                    float2 at = (float2)c + new float2(Hash(w, seed), Hash(w, seed + 1));
                    float a = angle + (Hash(w, seed + 2) - 0.5f) * wild * 6.283f;
                    math.sincos(a, out float s, out float k);
                    float2 d = p - at; float along = (d.x * k + d.y * s) / longer, across = (d.y * k - d.x * s) / (wider * (1 - 0.45f * math.clamp(along, -1, 1)));
                    float e = along * along + across * across;
                    if (e >= 1) continue;
                    float h = 0.62f * Hash(w, seed + 3) + 0.38f * (1 - e);
                    if (h > top.Height) { top.Height = h; top.Id = Hash(w, seed + 4); top.Along = along * 0.5f + 0.5f; top.Across = across; }
                }
            return top;
        }

        static float Soft(float a, float b, float v) => math.smoothstep(a, b, v);

        static float2 Lean(float id, int seed) => new float2(Hash(new int2((int)(id * 4096), 1), seed), Hash(new int2((int)(id * 4096), 2), seed)) - 0.5f;

        // ---------- the layers ----------

        /// rgb = colour around 1, w = height 0..1.
        static float4 Eval(int layer, float2 uv, out float gloss)
        {
            gloss = 0.05f;
            float soft = Sum(uv, 4, 4, 5 + layer * 31);
            switch ((Paint)layer)
            {
                case Paint.Grass:
                {
                    // short blades in two sizes; light tips, dark and cooler where one looks between them
                    Dab a = Dabs(uv * 26, 26, 1.35f, 0.34f, 1.35f, 0.34f, 3), b = Dabs(uv * 15 + 0.4f, 15, 1.2f, 0.40f, 1.8f, 0.5f, 9);
                    bool small = a.Height * 0.86f > b.Height * 0.9f - 0.12f;
                    float h = math.saturate(math.max(a.Height * 0.86f, b.Height * 0.9f - 0.12f) * 0.8f + soft * 0.25f), id = small ? a.Id : b.Id, up = small ? a.Along : b.Along;
                    float light = 0.66f + 0.50f * h + 0.16f * up;
                    return new float4(light * (0.96f + 0.16f * id), light, light * (0.98f - 0.22f * id * h), h);
                }
                case Paint.Steppe:
                {
                    Dab a = Dabs(uv * 24, 24, 1.7f, 0.26f, 1.1f, 0.16f, 13), b = Dabs(uv * 13, 13, 1.6f, 0.30f, 1.4f, 0.24f, 19);
                    float h = math.saturate(math.max(a.Height, b.Height * 0.95f - 0.08f)), light = 0.60f + 0.55f * h + 0.14f * a.Along;
                    float bare = Soft(0.60f, 0.75f, Sum(uv, 6, 3, 77)) * 0.7f;       // earth between the tufts
                    h *= 1 - bare; light = math.lerp(light, 0.72f, bare);
                    return new float4(light * (1.0f + 0.05f * a.Id), light * (0.98f - 0.04f * bare), light * (0.95f - 0.12f * a.Id), h);
                }
                case Paint.Dirt:
                {
                    float4 c = Cells(uv * 20, 20, 0.9f, 23, out float id); float small = Sum(uv, 16, 3, 29);
                    float stone = id > 0.72f ? 1 - Soft(0.20f, 0.36f, c.y) : 0, h = 0.35f * soft + 0.25f * small + 0.5f * stone;
                    float light = 0.80f + 0.32f * soft + 0.18f * (small - 0.5f) + 0.24f * stone * (0.5f + id - 0.72f);
                    return new float4(light, light * math.lerp(0.99f, 1.03f, stone), light * math.lerp(0.96f, 1.16f, stone), h);
                }
                case Paint.Rock:
                {
                    // Broken faces that lean to different sides, with dark cracks and light edges
                    float2 bend = (new float2(Sum(uv, 6, 3, 41), Sum(uv, 6, 3, 43)) - 0.5f) * 0.12f;
                    float2 ua = (uv + bend) * 6, ub = (uv + bend * 0.5f) * 15;
                    float4 a = Cells(ua, 6, 0.95f, 47, out float ia), b = Cells(ub, 15, 0.95f, 53, out float ib);
                    float crack = 1 - Soft(0.0f, 0.10f, a.x), fine = 1 - Soft(0.0f, 0.12f, b.x), edge = (1 - Soft(0.12f, 0.26f, a.x)) * (1 - crack);
                    float h = math.saturate(0.52f + 0.35f * (ia - 0.5f) + math.dot(ua - a.zw, Lean(ia, 3)) * 0.8f + math.dot(ub - b.zw, Lean(ib, 5)) * 0.20f + 0.16f * (soft - 0.5f) - 0.40f * crack - 0.10f * fine);
                    float run = 0.6f * Streaks(uv + bend * 0.7f, new int2(22, 3), 57) + 0.4f * Streaks(uv + bend * 0.4f, new int2(46, 7), 59);
                    h = math.saturate(h + 0.30f * (run - 0.5f) + 0.22f * crack);
                    float light = 0.90f + 0.26f * (ia - 0.5f) + 0.12f * (ib - 0.5f) + 0.26f * (soft - 0.5f) + 0.34f * (run - 0.5f) + 0.08f * edge - 0.16f * crack - 0.05f * fine;
                    gloss = 0.12f;
                    return new float4(light * (1 + 0.05f * (ib - 0.5f)), light, light * (1.03f - 0.06f * edge + 0.10f * crack), h);
                }
                case Paint.Strata:
                {
                    // Layers of rock that lie on each other; v is the height on a wall
                    float bend = (Sum(uv, 4, 4, 61) - 0.5f) * 0.10f, y = (uv.y + bend) * 9, row = math.floor(y), in01 = y - row;
                    int r = (((int)row % 9) + 9) % 9;
                    float id = Hash(new int2(r, 7), 67), step = Soft(0, 0.10f, in01) * (1 - Soft(0.72f, 1.0f, in01));
                    float4 c = Cells(uv * 7, 7, 0.9f, 71, out float ic); float crack = 1 - Soft(0, 0.08f, c.x);
                    float h = math.saturate(0.25f + 0.55f * step * (0.6f + 0.6f * id) + 0.25f * soft - 0.25f * crack * step);
                    float light = 0.70f + 0.30f * step + 0.26f * (id - 0.5f) + 0.22f * (soft - 0.5f) - 0.26f * crack + 0.10f * (ic - 0.5f);
                    float green = Soft(0.58f, 0.78f, Sum(uv, 5, 3, 73)) * (1 - step * 0.5f);      // old copper turns green
                    gloss = 0.22f;
                    return new float4(light * math.lerp(1.06f, 0.52f, green), light * math.lerp(0.98f, 1.20f, green), light * math.lerp(0.92f, 1.30f, green), h);
                }
                case Paint.Leaves:
                {
                    Dab a = Dabs(uv * 22, 22, 0.95f, 0.46f, 0, 1, 83), b = Dabs(uv * 12, 12, 0.9f, 0.45f, 0, 1, 89);
                    bool big = b.Height * 0.9f > a.Height; float h = math.saturate(math.max(a.Height, b.Height * 0.9f)), id = big ? b.Id : a.Id, rib = 1 - Soft(0.02f, 0.14f, math.abs(big ? b.Across : a.Across));
                    float light = 0.58f + 0.62f * h + 0.10f * rib;
                    float3 c = id < 0.35f ? new float3(0.90f, 1.04f, 0.78f) : id < 0.70f ? new float3(1.16f, 0.98f, 0.76f) : new float3(1.34f, 0.86f, 0.55f);
                    return new float4(c * light, h * 0.8f);
                }
                case Paint.Sand:
                {
                    float wave = math.sin((uv.y * 11 + 1.3f * Sum(uv, 3, 3, 97)) * 6.2832f) * 0.5f + 0.5f; float4 c = Cells(uv * 26, 26, 0.95f, 101, out float id);
                    float stone = id > 0.88f ? 1 - Soft(0.18f, 0.34f, c.y) : 0, h = 0.25f * wave + 0.35f * soft + 0.45f * stone, light = 0.90f + 0.10f * wave + 0.16f * (soft - 0.5f) - 0.16f * stone;
                    return new float4(light, light, light * math.lerp(1, 1.12f, stone), h);
                }
                case Paint.Snow:
                {
                    float wind = math.sin((uv.x * 5 + uv.y * 3 + 1.6f * Sum(uv, 3, 4, 103)) * 6.2832f) * 0.5f + 0.5f, grain = Sum(uv, 48, 2, 107);
                    float h = math.saturate(0.55f * soft + 0.30f * wind * wind + 0.06f * grain), light = 0.93f + 0.10f * h + 0.03f * (grain - 0.5f);
                    gloss = 0.30f;
                    return new float4(light * (0.985f + 0.02f * h), light, light * (1.03f - 0.03f * h), h);
                }
                case Paint.Moss:
                {
                    float4 a = Cells(uv * 17, 17, 0.95f, 109, out float ia), b = Cells(uv * 38, 38, 0.95f, 113, out float ib);
                    float h = math.saturate(0.62f * math.sqrt(math.saturate(1 - a.y * a.y * 1.6f)) + 0.22f * (1 - b.y) + 0.22f * soft), light = 0.58f + 0.60f * h + 0.10f * (ib - 0.5f);
                    return new float4(light * (0.92f + 0.24f * ia), light, light * (0.94f - 0.1f * ia), h);
                }
                case Paint.Glass:
                {
                    // Flat splinters, each leans its own way; the border shines
                    float4 a = Cells(uv * 9, 9, 1, 127, out float ia);
                    float line = 1 - Soft(0, 0.045f, a.x), h = math.saturate(0.5f + 0.4f * (ia - 0.5f) + math.dot(uv * 9 - a.zw, Lean(ia, 7)) * 1.1f - 0.2f * line), light = 0.80f + 0.34f * ia + 0.55f * line;
                    gloss = 0.95f;
                    return new float4(light * 0.97f, light, light * 1.05f, h);
                }
                case Paint.Pebbles:
                {
                    float4 a = Cells(uv * 13, 13, 0.85f, 131, out float ia); float round = math.sqrt(math.saturate(1 - a.y * a.y * 1.9f)), gap = 1 - Soft(0.02f, 0.16f, a.x);
                    float h = math.saturate(round * (0.65f + 0.4f * ia) - 0.5f * gap), light = 0.62f + 0.40f * h + 0.34f * (ia - 0.5f) + 0.10f * soft - 0.28f * gap;
                    gloss = 0.15f;
                    return new float4(light * (1.02f + 0.08f * (ia - 0.5f)), light, light * (1 - 0.10f * (ia - 0.5f)), h);
                }
                case Paint.Crown:
                {
                    // Bunches of leaves on the crown of a tree
                    Dab a = Dabs(uv * 13, 13, 0.92f, 0.60f, 0.8f, 0.55f, 137), b = Dabs(uv * 25, 25, 0.95f, 0.55f, 0.8f, 0.9f, 139);
                    float h = math.saturate(0.72f * a.Height + 0.36f * b.Height), light = 0.50f + 0.72f * h + 0.10f * a.Along;
                    return new float4(light * (0.94f + 0.20f * a.Id * h), light, light * (0.96f - 0.18f * a.Id * h), h);
                }
                case Paint.Bark:
                {
                    float x = uv.x * 9 + Sum(uv, 5, 3, 149) * 1.4f, column = math.floor(x), rib = math.abs(x - column - 0.5f) * 2, id = Hash(new int2((((int)column % 9) + 9) % 9, 3), 151);
                    float h = math.saturate(0.75f * math.sqrt(math.saturate(1 - rib * rib * 0.95f)) * (0.7f + 0.3f * id) + 0.3f * (soft - 0.3f)), light = 0.60f + 0.55f * h + 0.14f * (id - 0.5f);
                    return new float4(light, light * 0.98f, light * 0.95f, h);
                }
                case Paint.Ice:
                {
                    float2 bend = (new float2(Sum(uv, 5, 2, 157), Sum(uv, 5, 2, 163)) - 0.5f) * 0.14f; float4 a = Cells((uv + bend) * 5, 5, 1, 167, out float ia), b = Cells((uv - bend) * 11, 11, 1, 173, out _);
                    float crack = math.max(1 - Soft(0, 0.05f, a.x), 0.55f * (1 - Soft(0, 0.05f, b.x))), h = math.saturate(0.5f + 0.3f * (soft - 0.5f) + 0.10f * ia - 0.12f * crack), light = 0.86f + 0.20f * soft + 0.34f * crack;
                    gloss = 0.8f;
                    return new float4(light * 0.94f, light, light * 1.05f, h);
                }
                case Paint.Ripples:
                {
                    // Small waves from several sides
                    float h = 0, w = 0, bend = 1.6f * Sum(uv, 4, 2, 181);
                    for (int i = 0; i < 9; i++)
                    {
                        float2 k = new float2(math.round((Hash(new int2(i, 1), 179) - 0.5f) * (8 + i * 3)), 3 + i * 2 - math.floor(Hash(new int2(i, 2), 179) * 4)); float a = 1f / (1.5f + i * 0.5f);
                        h += a * math.sin(6.2832f * (math.dot(uv, k) + Hash(new int2(i, 3), 179)) + bend); w += a;
                    }
                    h = h / w * 0.5f + 0.5f; h *= h;
                    return new float4(1, 1, 1, math.saturate(h * 1.2f));
                }
                default:        // four soft noises for clouds, mist and patches: they are kept as numbers and not as colours
                    gloss = Sum(uv, 7, 4, 191);
                    return new float4(Sum(uv, 3, 6, 193) * 2, Sum(uv, 5, 5, 197) * 2, Sum(uv, 12, 4, 199) * 2, Sum(uv, 2, 7, 211));
            }
        }

        /// How strong the slopes of a layer are.
        static float Relief(int layer)
        {
            switch ((Paint)layer)
            {
                case Paint.Rock: return 7.0f;
                case Paint.Strata: return 5.0f;
                case Paint.Snow: return 4.0f;
                case Paint.Sand: return 3.0f;
                case Paint.Glass: return 9.0f;
                case Paint.Pebbles: return 5.0f;
                case Paint.Crown: return 5.0f;
                case Paint.Ripples: return 9.0f;
                case Paint.Ice: return 5.0f;
                case Paint.Bark: return 5.0f;
                case Paint.Dirt: return 3.5f;
                default: return 3.6f;
            }
        }

        [BurstCompile(CompileSynchronously = true, FloatMode = FloatMode.Fast)]
        struct PaintJob : IJobParallelFor
        {
            public int Layer;
            [NativeDisableParallelForRestriction, WriteOnly] public NativeArray<float4> Raw;
            [NativeDisableParallelForRestriction, WriteOnly] public NativeArray<float> Gloss;
            public void Execute(int y)
            {
                for (int x = 0; x < Size; x++)
                {
                    Raw[y * Size + x] = Eval(Layer, new float2(x + 0.5f, y + 0.5f) / Size, out float gloss);
                    Gloss[y * Size + x] = gloss;
                }
            }
        }

        [BurstCompile(CompileSynchronously = true, FloatMode = FloatMode.Fast)]
        struct ShapeJob : IJobParallelFor
        {
            public int Layer;
            [ReadOnly] public NativeArray<float4> Raw; [ReadOnly] public NativeArray<float> Gloss;
            [NativeDisableParallelForRestriction, WriteOnly] public NativeArray<Color32> Colours, Slopes;
            float H(int x, int y) => Raw[(y & (Size - 1)) * Size + (x & (Size - 1))].w;

            public void Execute(int y)
            {
                float relief = Relief(Layer);
                for (int x = 0; x < Size; x++)
                {
                    int i = y * Size + x;
                    float4 c = Raw[i];
                    float2 slope = new float2(H(x - 1, y) - H(x + 1, y) + 0.5f * (H(x - 3, y) - H(x + 3, y)), H(x, y - 1) - H(x, y + 1) + 0.5f * (H(x, y - 3) - H(x, y + 3))) * relief * 0.5f;
                    slope /= math.sqrt(1 + math.lengthsq(slope));
                    // deeper than the places around it: less light from the sky
                    float around = 0;
                    for (int k = 1; k <= 3; k++) { int s = k * 4; around += H(x + s, y) + H(x - s, y) + H(x, y + s) + H(x, y - s); }
                    float shade = math.saturate(1 - 1.4f * math.max(0, around / 12 - c.w));
                    Colours[i] = Pack(new float4(c.xyz * 0.5f, c.w));
                    Slopes[i] = Pack(new float4(slope * 0.5f + 0.5f, shade, Gloss[i]));
                }
            }

            static Color32 Pack(float4 v) { v = math.saturate(v) * 255 + 0.5f; return new Color32((byte)v.x, (byte)v.y, (byte)v.z, (byte)v.w); }
        }
    }
}
