// What a part is made of. Every point carries its place in the material (metres along the part x the size of the pattern) and the kind of
// material, so the painted textures of Paintbox.cs lie on it without seams, move with bent parts, and the grain of wood follows the beam.
using System.Collections.Generic;
using UnityEngine;

namespace CM.Art
{
    /// 0 = nothing, 1 is not used (a mesh without these numbers may show it). The number - 2 is the layer of the picture.
    internal enum Matter { None = 0, Paint = 2, Wood, Stone, Cloth, Straw, Leather, Metal, Skin, Leaf, Bark, Fur, Plaster, Crystal, Soil }

    internal sealed partial class Kit
    {
        /// xyz place in the material, w kind (Matter) + 0 to 0.4 for a flatter relief.
        public readonly List<Vector4> Tex = new List<Vector4>();
        /// Direction of the surface in the space of the material.
        public readonly List<Vector3> TexN = new List<Vector3>();
        /// Smaller index lists of the same points for far away, one list for each layer. Made by Slim.
        public readonly List<List<int>[]> Far = new List<List<int>[]>();

        Matter now = Matter.Paint;
        Vector3 size = Vector3.one, shift, ownP, ownN;
        int turn, pieces; bool own;

        /// 1 = the full depth of the material, 0 = flat. Furniture is smooth and is seen from close by.
        public float Relief = 1;
        /// Things of a modern room: wood, cloth, metal and paint, never bark, soil or leaves.
        public bool Indoors;

        /// Says what the brush paints with, until the next Use.
        public Kit As(Matter matter) { now = matter; return this; }
        public Matter Now => now;
        /// The place where the kit builds at this moment.
        public Matrix4x4 Here => m;

        /// Material in two numbers for meshes that are joined by CM.World, which keeps only one pair: x = 100 x kind + place, y = place.
        public List<Vector2> Packed()
        {
            var to = new List<Vector2>(Tex.Count);
            for (int i = 0; i < Tex.Count; i++)
            {
                Vector4 t = Tex[i]; float u = t.x * 0.8f + t.z * 0.6f, v = t.y + (t.z - t.x) * 0.5f;       // looked at from a corner, so that no side is a stripe
                to.Add(new Vector2(t.w < 1.5f ? 0 : Mathf.Round(t.w) * 100 + Mathf.Clamp(u, -40, 40), v));
            }
            return to;
        }

        static float Len(in Matrix4x4 t, int c) { Vector4 v = t.GetColumn(c); return new Vector3(v.x, v.y, v.z).magnitude; }

        // A new piece starts at another place of the picture. axis = the long side: 0 Y, 1 X, 2 Z.
        void Piece(int axis = 0) { pieces++; turn = axis; shift = new Vector3(Num.Hash(pieces, 11), Num.Hash(pieces, 23), Num.Hash(pieces, 37)); }
        void On(Vector3 p, Vector3 n) { own = true; ownP = p; ownN = n; }
        void Off() => own = false;

        void Matters(Vector3 p, Vector3 n)
        {
            if (own) { p = ownP; n = ownN; }
            else
            {
                p = Vector3.Scale(p, size); n = new Vector3(n.x / Mathf.Max(size.x, 1e-6f), n.y / Mathf.Max(size.y, 1e-6f), n.z / Mathf.Max(size.z, 1e-6f)).normalized;
                if (turn == 1) { p = new Vector3(p.y, p.x, p.z); n = new Vector3(n.y, n.x, n.z); }
                else if (turn == 2) { p = new Vector3(p.x, p.z, p.y); n = new Vector3(n.x, n.z, n.y); }
            }
            bool none = Grain <= 0 || Emit > 0.9f || Layer != 0;
            p = p * (Grain * 0.25f) + shift;
            Tex.Add(new Vector4(p.x, p.y, p.z, none ? 0 : (int)now + 0.4f * (1 - Relief))); TexN.Add(n.sqrMagnitude > 0.01f ? n : Vector3.up);
        }

        // The palette says what a colour is made of. Lighter and darker mixes of a colour keep its material.
        static readonly (Color, Matter)[] Palette =
        {
            (P.Wood, Matter.Wood), (P.WoodDark, Matter.Wood), (P.WoodLight, Matter.Wood), (P.Thatch, Matter.Straw), (P.ThatchDark, Matter.Straw), (P.Rock, Matter.Stone), (P.RockDark, Matter.Stone),
            (P.Plaster, Matter.Plaster), (P.Cream, Matter.Cloth), (P.Leather, Matter.Leather), (P.LeatherDark, Matter.Leather), (P.Leaf, Matter.Leaf), (P.LeafDark, Matter.Leaf), (P.Pine, Matter.Leaf),
            (P.Grass, Matter.Leaf), (P.GrassDark, Matter.Leaf), (P.Red, Matter.Cloth), (P.RedDark, Matter.Cloth), (P.Tile, Matter.Plaster), (P.Skin, Matter.Skin), (P.SkinDark, Matter.Skin), (P.Hair, Matter.Fur),
            (P.Soil, Matter.Soil), (P.Bone, Matter.Skin), (P.Enemy, Matter.Cloth), (P.EnemyDark, Matter.Cloth), (P.White, Matter.Plaster),
        };

        Matter Choose(Color c, float shine, float emit)
        {
            if (emit > 0.5f) return Matter.None;
            if (Group == 1) return Matter.Cloth; if (Group == 2) return Matter.Skin; if (Group == 3) return Matter.Fur;
            if (shine >= 0.45f) return Matter.Metal;
            float sum = Mathf.Max(c.r + c.g + c.b, 1e-4f), best = 0.012f; Matter found = Matter.Paint;
            foreach (var (p, what) in Palette)
            {
                float s = p.r + p.g + p.b, r = c.r / sum - p.r / s, g = c.g / sum - p.g / s, b = c.b / sum - p.b / s, k = Mathf.Log(sum / s);
                float d = r * r + g * g + b * b + 0.002f * k * k;
                if (d < best) { best = d; found = what; }
            }
            if (Indoors) return found == Matter.Leather || found == Matter.Soil || found == Matter.Bark || found == Matter.Wood ? Matter.Wood : found == Matter.Cloth ? Matter.Cloth : Matter.Paint;
            return found;
        }
    }
}
