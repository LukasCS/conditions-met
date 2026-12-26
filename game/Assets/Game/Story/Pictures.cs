using CM.Core;
using UnityEngine;

namespace CM.Story
{
    /// Small painted pictures of a real valley map, seen from above as in an old strategy game: the game on the computer
    /// in the bedroom (S2) and the memory inside each anchor light (section 8.2).
    internal static class Pictures
    {
        /// Bottom of the picture = z from, top = z to. The colours are the ones of the land, a little deeper.
        public static Texture2D Valley(IValleyMap map, int width, int height, Rect area)
        {
            var pixels = new Color32[width * height];
            Color grass = new Color(0.36f, 0.56f, 0.25f), light = new Color(0.56f, 0.70f, 0.34f), hill = new Color(0.45f, 0.42f, 0.36f),
                water = new Color(0.20f, 0.42f, 0.58f), shore = new Color(0.74f, 0.66f, 0.45f);
            float step = area.width / width;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float wx = area.x + (x + 0.5f) / width * area.width, wz = area.y + (y + 0.5f) / height * area.height;
                    Color c;
                    if (map.IsWater(new V2(wx, wz))) c = water * (0.92f + 0.08f * Mathf.Sin(wx * 0.4f + wz * 0.9f));
                    else
                    {
                        float h = map.HeightAt(wx, wz), slope = (map.HeightAt(wx + step, wz + step) - map.HeightAt(wx - step, wz - step)) / (step * 2);
                        float patch = Mathf.PerlinNoise(wx * 0.045f + 3, wz * 0.045f + 7);
                        c = Color.Lerp(grass, light, Mathf.Round(patch * 5) / 5);
                        c = Color.Lerp(c, hill, Mathf.Clamp01((h - 9) / 14));
                        c *= Mathf.Clamp(1 - slope * 0.9f, 0.6f, 1.35f);
                        bool atWater = map.IsWater(new V2(wx + 3, wz)) || map.IsWater(new V2(wx - 3, wz)) || map.IsWater(new V2(wx, wz + 3)) || map.IsWater(new V2(wx, wz - 3));
                        if (atWater) c = Color.Lerp(c, shore, 0.6f);
                    }
                    c.a = 1;
                    pixels[y * width + x] = c;
                }
            var t = new Texture2D(width, height, TextureFormat.RGBA32, false) { name = "Valley picture", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            t.SetPixels32(pixels);
            t.Apply();
            return t;
        }

        /// The valley at one moment of a battle: forests, buildings and people as small marks.
        public static Texture2D Moment(ISim sim, int size) => Moment(sim, size, size, new Rect(0, 0, 256, 256));

        public static Texture2D Moment(ISim sim, int width, int height, Rect area, bool people = true)
        {
            Texture2D t = Valley(sim.Map, width, height, area);
            float one = width / area.width;
            void Mark(V2 p, float metres, Color c)
            {
                int r = Mathf.Max(0, Mathf.RoundToInt(metres * one / 2)), cx = Mathf.RoundToInt((p.X - area.x) * one), cy = Mathf.RoundToInt((p.Z - area.y) * one);
                for (int y = -r; y <= r; y++)
                    for (int x = -r; x <= r; x++)
                        {
                        if (cx + x < 0 || cx + x >= width || cy + y < 0 || cy + y >= height || x * x + y * y > r * r + 1) continue;
                        Color shade = c * (r < 2 ? 1 : 1 + 0.35f * (y - x) / r);      // light from the upper left
                        shade.a = 1;
                        t.SetPixel(cx + x, cy + y, shade);
                    }
            }
            foreach (var n in sim.Nodes)
                if (n.Amount > 0) Mark(n.Pos, n.Kind == ResourceKind.Wood ? 5.5f : 3, n.Kind == ResourceKind.Wood ? new Color(0.16f, 0.34f, 0.18f) : n.Kind == ResourceKind.Gold ? new Color(0.95f, 0.78f, 0.25f) : new Color(0.75f, 0.25f, 0.30f));
            foreach (var b in sim.Buildings)
                Mark(b.Pos, b.Kind == BuildingKind.Hall ? 14 : 8, b.Team == Team.Enemy ? new Color(0.62f, 0.22f, 0.80f) : new Color(0.86f, 0.30f, 0.22f));
            if (people) foreach (var u in sim.Units)
                Mark(u.Pos, 4, u.Team == Team.Enemy ? new Color(0.85f, 0.45f, 1f) : new Color(1f, 0.90f, 0.55f));
            t.Apply();
            return t;
        }
    }
}
