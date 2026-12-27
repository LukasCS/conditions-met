// How each kind of land looks: ground, plants, rock, water, light. Only looks: nothing here changes a rule.
using CM.Core;
using UnityEngine;

namespace CM.World
{
    internal enum Species { Broad, Pine, Giant, Dead, Acacia }

    /// One painted layer of the ground. Tile = metres until the paint repeats.
    internal readonly struct Coat
    {
        public readonly Paint Paint; public readonly Color Colour; public readonly float Gloss, Tile, Slope;
        public Coat(Paint paint, int hex, float tile, float slope = 0.8f, float gloss = 0.5f) { Paint = paint; Colour = ClimateLook.Rgb(hex); Tile = tile; Slope = slope; Gloss = gloss; }
        public Color Linear => Colour.linear;
    }

    internal sealed class ClimateLook
    {
        public static Color Rgb(int hex) => new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f);
        static Color[] Many(params int[] hex) { var c = new Color[hex.Length]; for (int i = 0; i < c.Length; i++) c[i] = Rgb(hex[i]).linear; return c; }

        public Climate Climate;
        // ground
        public Coat Cover, Path, Rock, Floor, Shore;
        public float SnowFrom = 262, SnowTo = 335, SnowFlat = 0.72f;    // heights of the snow line
        public float Frost;                                             // snow that always lies here, 0..1
        public float Wet;                                               // damp ground, 0..1
        public float Hills = 1;                                         // height of the hills around the play area
        public Color Dark = new Color(0.72f, 0.82f, 0.80f), Bright = new Color(1.16f, 1.08f, 0.96f), Dry = new Color(1.32f, 1.04f, 0.72f);     // patches, times the colour of the cover
        // plants
        public float Woods = 0.42f;                                     // 0.3 = woods everywhere, 0.7 = hardly any
        public float Pines = 0.25f;                                     // part of the needle trees
        public Species Tree = Species.Broad;
        public float TreeSize = 1, TreeLine = 130, DeadPart;
        public Color[] Leaf = Many(0x5E9A48, 0x78AC4C, 0x4C8A4C, 0x6B9F46, 0x86A84A, 0x568F4E), Needle = Many(0x3F7A50, 0x4A8656, 0x357048);
        public Color Bark = Rgb(0x6B4630).linear, LeafTint = Color.white;
        public string[] Resource = { "nature.tree.a", "nature.tree.b", "nature.tree.pine" };
        public float GrassMany = 1, GrassLow = 0.26f, GrassHigh = 0.62f, GrassWide = 0.05f, Flowers = 0.66f;
        public Color GrassTip = Rgb(0xC9D66B).linear;
        // water
        public Color Deep = Rgb(0x1E5565), Shallow = Rgb(0x5FA79A); public float Ice;
        // air
        public Color Haze = Color.white, Light = Color.white, SkyTop = Color.white; public float HazeReach = 1, Mist = 0.25f, HighClouds = 0.45f, Clouds = 1, Aurora;
        public Color Motes = Rgb(0xD8F06A); public int MoteKind;        // 0 fireflies at night, 1 pollen and spores also by day, 2 sparkling dust of glass

        public static ClimateLook Of(Climate climate)
        {
            switch (climate)
            {
                case Climate.SnowPass: return new ClimateLook
                {
                    Climate = climate, Frost = 0.86f, SnowFrom = -46, SnowTo = 8, SnowFlat = 0.70f, Hills = 1.25f,
                    Cover = new Coat(Paint.Steppe, 0x8A8B6A, 5.2f), Path = new Coat(Paint.Pebbles, 0x8C8278, 4.6f), Rock = new Coat(Paint.Rock, 0x7A8290, 10, 1.1f), Floor = new Coat(Paint.Leaves, 0x5E5648, 5), Shore = new Coat(Paint.Pebbles, 0x848B94, 4.2f),
                    Dark = new Color(0.82f, 0.90f, 1.0f), Bright = new Color(1.06f, 1.06f, 1.06f), Dry = new Color(1.02f, 1.0f, 0.98f),
                    Woods = 0.45f, Pines = 1, Tree = Species.Pine, TreeSize = 1.05f, TreeLine = 105, DeadPart = 0.05f, Needle = Many(0x3A5E50, 0x446A58, 0x32534A), Bark = Rgb(0x54443C).linear,
                    Resource = new[] { "nature.tree.snow", "nature.tree.pine", "nature.tree.snow" }, LeafTint = new Color(0.72f, 0.82f, 0.86f),
                    GrassMany = 0.22f, GrassLow = 0.2f, GrassHigh = 0.5f, Flowers = 2, GrassTip = Rgb(0xC9BF96).linear,
                    Deep = Rgb(0x1C4A66), Shallow = Rgb(0x6FA6B8), Ice = 0.62f,
                    Haze = new Color(0.90f, 0.95f, 1.02f), Light = new Color(0.94f, 0.95f, 0.98f), SkyTop = new Color(0.86f, 0.94f, 1.0f), HazeReach = 0.72f, Mist = 0.4f, HighClouds = 0.6f, Clouds = 0.9f, Aurora = 1, Motes = Rgb(0xBFD8FF), MoteKind = 2
                };
                case Climate.DeepForest: return new ClimateLook
                {
                    Climate = climate, Wet = 0.25f, Hills = 1.1f, SnowFrom = 300, SnowTo = 370,
                    Cover = new Coat(Paint.Grass, 0x567A3C, 5.2f, 0.9f), Path = new Coat(Paint.Dirt, 0x6F5742, 4.8f), Rock = new Coat(Paint.Rock, 0x737A70, 8.5f, 1), Floor = new Coat(Paint.Leaves, 0x7A6440, 4.6f, 1.1f), Shore = new Coat(Paint.Pebbles, 0x6D7166, 4.2f),
                    Dark = new Color(0.62f, 0.78f, 0.72f), Bright = new Color(1.12f, 1.12f, 0.90f), Dry = new Color(1.10f, 1.0f, 0.72f),
                    Woods = 0.24f, Pines = 0.22f, Tree = Species.Giant, TreeSize = 1.15f, TreeLine = 150, Leaf = Many(0x3E7A3E, 0x4E8A44, 0x366C44, 0x5C9444, 0x47803A), Needle = Many(0x2F6244, 0x3A704C, 0x28563E), Bark = Rgb(0x5A4636).linear,
                    Resource = new[] { "nature.tree.a", "nature.tree.giant", "nature.tree.pine" }, LeafTint = new Color(0.74f, 0.86f, 0.76f),
                    GrassMany = 1.0f, GrassLow = 0.2f, GrassHigh = 0.58f, Flowers = 0.74f, GrassTip = Rgb(0x9CC25A).linear,
                    Deep = Rgb(0x17403C), Shallow = Rgb(0x4C7A60),
                    Haze = new Color(0.86f, 1.0f, 0.92f), Light = new Color(1.0f, 0.98f, 0.88f), SkyTop = new Color(0.9f, 1.0f, 0.98f), HazeReach = 0.45f, Mist = 0.85f, HighClouds = 0.5f, Clouds = 0.8f, Motes = Rgb(0xD6F07A), MoteKind = 1
                };
                case Climate.CopperMountain: return new ClimateLook
                {
                    Climate = climate, Hills = 1.35f, SnowFrom = 300, SnowTo = 380,
                    Cover = new Coat(Paint.Steppe, 0xA39158, 5.4f), Path = new Coat(Paint.Dirt, 0xB07F58, 4.8f), Rock = new Coat(Paint.Strata, 0xB9795A, 13, 1.1f, 1), Floor = new Coat(Paint.Leaves, 0x9A6A42, 4.8f), Shore = new Coat(Paint.Pebbles, 0xA58168, 4.4f),
                    Dark = new Color(0.80f, 0.80f, 0.74f), Bright = new Color(1.14f, 1.06f, 0.92f), Dry = new Color(1.18f, 0.96f, 0.76f),
                    Woods = 0.50f, Pines = 0.5f, TreeLine = 120, Leaf = Many(0xB06A34, 0xC4843A, 0x9A5A36, 0xA88A40, 0xBE7038), Needle = Many(0x55693E, 0x647444, 0x4A5E3C), Bark = Rgb(0x6A4A38).linear,
                    Resource = new[] { "nature.tree.a", "nature.tree.b", "nature.tree.pine" }, LeafTint = new Color(1.55f, 0.82f, 0.55f),
                    GrassMany = 0.7f, GrassLow = 0.26f, GrassHigh = 0.6f, Flowers = 0.8f, GrassTip = Rgb(0xDDC276).linear,
                    Deep = Rgb(0x1D5A58), Shallow = Rgb(0x66A894),
                    Haze = new Color(1.05f, 0.99f, 0.93f), Light = new Color(1.0f, 0.97f, 0.92f), HazeReach = 0.9f, Mist = 0.12f, HighClouds = 0.35f, Motes = Rgb(0xFFB45E)
                };
                case Climate.Steppe: return Dry0(climate);
                case Climate.GlassEdge:
                {
                    var look = Dry0(climate);
                    look.Cover = new Coat(Paint.Steppe, 0xAFA474, 5.6f); look.Path = new Coat(Paint.Dirt, 0xA08C74, 4.8f); look.Rock = new Coat(Paint.Rock, 0x8C8E98, 9, 1);
                    look.Woods = 0.60f; look.Tree = Species.Dead; look.DeadPart = 0.6f; look.Leaf = Many(0x8F9A5A, 0x9AA468, 0x7F8C58); look.LeafTint = new Color(1.05f, 0.95f, 0.72f);
                    look.Resource = new[] { "nature.tree.dead", "nature.tree.b", "nature.tree.glass" }; look.GrassMany = 0.9f; look.GrassTip = Rgb(0xDAD2A0).linear;
                    look.Haze = new Color(0.97f, 0.97f, 1.02f); look.SkyTop = new Color(0.9f, 0.9f, 1.0f); look.HazeReach = 0.8f; look.Mist = 0.3f; look.Aurora = 0.6f; look.HighClouds = 0.65f; look.Motes = Rgb(0xC4DCFF); look.MoteKind = 2;
                    return look;
                }
                default: return new ClimateLook
                {
                    Climate = Climate.Meadow,
                    Cover = new Coat(Paint.Grass, 0x719E46, 5.4f), Path = new Coat(Paint.Dirt, 0xAE8A62, 4.8f), Rock = new Coat(Paint.Rock, 0x948C82, 9, 1), Floor = new Coat(Paint.Leaves, 0x6A7440, 4.8f), Shore = new Coat(Paint.Sand, 0xCDB88A, 5.6f)
                };
            }
        }

        static ClimateLook Dry0(Climate climate) => new ClimateLook
        {
            Climate = climate, Hills = 0.42f,
            Cover = new Coat(Paint.Steppe, 0xC2A65C, 5.6f), Path = new Coat(Paint.Dirt, 0xB59064, 4.8f), Rock = new Coat(Paint.Rock, 0xA6927A, 9, 1), Floor = new Coat(Paint.Leaves, 0x96844C, 4.8f), Shore = new Coat(Paint.Sand, 0xD0BA8C, 5.6f),
            Dark = new Color(0.84f, 0.88f, 0.78f), Bright = new Color(1.14f, 1.08f, 0.96f), Dry = new Color(1.12f, 0.98f, 0.80f),
            Woods = 0.66f, Pines = 0, Tree = Species.Acacia, TreeSize = 1.05f, Leaf = Many(0x8E9A48, 0x9CA650, 0x7C8C44), LeafTint = new Color(1.05f, 0.95f, 0.70f), Bark = Rgb(0x6E5644).linear,
            Resource = new[] { "nature.tree.b", "nature.tree.dead", "nature.tree.a" },
            GrassMany = 1.6f, GrassLow = 0.4f, GrassHigh = 1.05f, GrassWide = 0.045f, Flowers = 0.85f, GrassTip = Rgb(0xEAD58C).linear,
            Deep = Rgb(0x2A5A5C), Shallow = Rgb(0x7FA88E), Haze = new Color(1.05f, 1.0f, 0.92f), Light = new Color(1, 0.97f, 0.9f), HazeReach = 1.1f, Mist = 0.08f, HighClouds = 0.55f, Clouds = 0.7f, Motes = Rgb(0xFFE29A), MoteKind = 1
        };
    }
}
