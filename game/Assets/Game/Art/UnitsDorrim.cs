// The Dorrim: short and broad, copper beards, hands of stone. Miners and smiths.
using UnityEngine;
using static CM.Art.Num;

namespace CM.Art
{
    internal static partial class Units
    {
        static readonly Color Copper = P.Hex(0xC8703A), CopperLight = P.Hex(0xE09A5A), StoneHand = P.Hex(0x8A8F98), Iron = P.Hex(0x7E8694), Ember = P.Hex(0xFF9A3C);

        static Doll Short(int style) => new Doll { Style = style, Size = 1.0f, Hip = 0.50f, ShoulderY = 0.93f, NeckY = 0.965f, ShoulderX = 0.285f, HipX = 0.130f, Arm = 0.48f, Depth = 0.84f, HandSize = 1.55f, HairColour = Copper, HairGroup = 0 };

        /// Beard in two braids with rings of gold; it reaches the belt.
        static void Braids(Doll d, Color hair, float length = 0.30f, int braids = 2)
        {
            var k = d.K; d.HairColour = hair; d.Beard(0.12f, 1.15f); Vector3 m = d.HeadMid; d.Part(Head, V(0, d.NeckY, 0));
            for (int b = 0; b < braids; b++)
            {
                float x = braids == 1 ? 0 : (b - 0.5f * (braids - 1)) * 0.15f; Vector3 a = m + V(x * 0.8f, -0.20f, 0.165f), c = m + V(x, -0.22f - length, 0.225f); Color paint = hair;
                for (int s = 0; s < 3; s++) { var way = new Vector3[11]; for (int i = 0; i < 11; i++) { float t = i / 10f, w = (t * 3 + s / 3f) * Mathf.PI * 2; way[i] = Vector3.Lerp(a, c, t) + V(Mathf.Cos(w) * 0.022f, 0, Mathf.Sin(w) * 0.017f) * (1 - 0.35f * t); } d.UseHair(0.9f + 0.12f * s); k.Tube(way, t => 0.026f * (1.02f - 0.45f * t), 6); }
                d.Use(P.Gold, 0, 0.7f); using (k.At(Vector3.Lerp(a, c, 0.90f), V(-14, 0, 0))) k.Turn(9, 0.022f, -0.02f, 0.034f, -0.014f, 0.034f, 0.014f, 0.022f, 0.02f); d.UseHair(1.1f); k.Ball(c + V(0, -0.015f, 0.005f), V(0.026f, 0.036f, 0.024f), 8, 5);
            }
        }

        static void DorrimBody(Doll d, bool mail, Color? sleeve = null)
        {
            var k = d.K; d.Legs(P.Hex(0x4E4640), 0, P.LeatherDark, 0.108f); d.Torso(Color.white, Team, 0.262f, 1.10f); if (mail) d.SkirtCloth(P.SteelDark, 0, 0.17f, 0.265f, 0.310f, 12); d.SkirtCloth(Color.white, Team, 0.25f, 0.268f, 0.340f, 9, Color.white, Trim, 0.2f);
            d.Belt(P.LeatherDark, 0.288f, false, 0.085f); d.Part(Body); d.Use(P.Gold, 0, 0.7f); k.Plate2(V(0, d.Hip + 0.088f, 0.285f), Kit.Pts(0, 0.068f, 0.058f, 0.034f, 0.058f, -0.034f, 0, -0.068f, -0.058f, -0.034f, -0.058f, 0.034f), 0.035f, 0.013f); d.Use(Ember, 0, 0, 0.8f); k.Ball(V(0, d.Hip + 0.088f, 0.303f), V(0.022f, 0.022f, 0.012f), 8, 5);
            d.Arms(sleeve ?? (mail ? P.SteelDark : P.Cream), 0, mail ? Iron : P.Leather, 0, StoneHand, 0, 0.088f, mail ? 0.45f : 0, mail ? 0.65f : 0);
            // The stone climbs from the hands up the wrists.
            for (int s = -1; s <= 1; s += 2) { d.Part(s < 0 ? ForeL : ForeR, d.Elbow(s), d.Shoulder(s)); d.Use(P.Mul(StoneHand, 0.9f)); k.As(Matter.Stone); k.Lump(d.Hand(s) + V(0, 0.105f, 0), V(0.078f, 0.050f, 0.080f), 1, 0.16f, 4 + s, true); d.Use(Ember, 0, 0, 0.7f); for (int i = 0; i < 3; i++) k.Box(d.Hand(s) + V(s * 0.082f, 0.075f + i * 0.026f, (i - 1) * 0.022f), V(0.012f, 0.016f, 0.024f), 0.003f); }
            d.Face(P.Hex(0xE0A684), 0, 0.212f, true, 0, 0.75f, P.Hex(0x4A6A7A), 1.55f); k.As(Matter.Skin); d.Brows(6, 1.7f);
        }

        static void IronCap(Doll d, Color metal, bool horns, bool lamp)
        {
            var k = d.K; Helmet(d, metal, 0.65f, CopperLight, 0, 0.240f, false, !lamp); Vector3 m = d.HeadMid; d.Part(Head, V(0, d.NeckY, 0));
            if (lamp) { d.Use(CopperLight, 0, 0.6f); using (k.At(m + V(0, 0.125f, 0.225f), V(76, 0, 0))) k.Turn(12, 0.030f, -0.02f, 0.058f, 0.0f, 0.066f, 0.045f, 0.050f, 0.05f, 0.044f, 0.03f); d.Use(P.Hex(0xFFD27A), 0, 0, 1); k.Ball(m + V(0, 0.132f, 0.250f), V(0.040f, 0.040f, 0.030f), 10, 6); }
            if (horns) for (int s = -1; s <= 1; s += 2) { d.Use(P.Bone); k.Tube(new[] { m + V(s * 0.215f, 0.09f, -0.01f), m + V(s * 0.300f, 0.115f, -0.005f), m + V(s * 0.355f, 0.195f, 0.02f), m + V(s * 0.345f, 0.295f, 0.05f) }, t => 0.050f * (1.05f - t), 9); d.Use(CopperLight, 0, 0.6f); using (k.At(m + V(s * 0.228f, 0.092f, -0.01f), V(0, 0, -s * 78))) k.Turn(10, 0.050f, -0.012f, 0.062f, 0, 0.050f, 0.022f); }
        }

        public static Model Miner(string id)
        {
            var d = Short(WorkTool); var k = d.K; DorrimBody(d, false); IronCap(d, P.Hex(0x9A7248), false, true); Braids(d, Copper, 0.16f, 1); d.HairCap(0.224f, 0.38f);
            // Leather apron with pockets.
            d.Part(Body); d.Use(P.Leather); k.Sheet(8, 6, (u, v) => { float x = Lerp(-0.155f, 0.155f, u) * (1.1f - 0.35f * v); return V(x, d.Hip + 0.13f + v * 0.25f, 0.262f + 0.018f * Mathf.Sin(v * 3) - x * x * 1.6f); });
            Vector3 h = d.Hand(1); d.InHand(1); Pole(d, h, 0.20f, 0.56f, 0.027f, P.WoodLight, false); d.Use(Iron, 0, 0.6f); k.Tube(new[] { h + V(0, 0.36f, 0.33f), h + V(0, 0.47f, 0.17f), h + V(0, 0.50f, 0), h + V(0, 0.47f, -0.17f), h + V(0, 0.36f, -0.33f) }, t => 0.012f + 0.036f * Mathf.Sin(t * Mathf.PI), 8); k.Box(h + V(0, 0.495f, 0), V(0.095f, 0.095f, 0.115f), 0.022f); d.Use(CopperLight, 0, 0.6f); k.Turn1(h + V(0, 0.40f, 0), 9, 0.026f, 0, 0.038f, 0.006f, 0.038f, 0.03f, 0.026f, 0.036f);
            // A box of ore on the arms.
            Vector3 load = V(0, d.ShoulderY - 0.13f, 0.44f); d.Part(Bundle, load); d.Use(P.Wood); k.Box(load, V(0.44f, 0.20f, 0.28f), 0.02f, 1.08f, 1.08f); d.Use(Iron, 0, 0.6f); for (int s = -1; s <= 1; s += 2) k.Box(load + V(s * 0.15f, 0, 0), V(0.045f, 0.225f, 0.315f), 0.008f); for (int i = 0; i < 7; i++) { bool gold = i % 3 == 0; d.Use(gold ? P.Gold : P.Rock, 0, gold ? 0.7f : 0); k.Lump(load + V(-0.15f + 0.10f * (i % 4), 0.11f + (i > 3 ? 0.06f : 0), (i / 4 - 0.5f) * 0.11f), Vector3.one * (0.070f + 0.015f * Hash(i, 2)), 1, 0.22f, i + 2, true); }
            return d.Done(id);
        }

        public static Model AxeGuard(string id)
        {
            var d = Short(Sword); var k = d.K; DorrimBody(d, true); d.Pads(Iron, 0, 0.150f, 0.65f, CopperLight); IronCap(d, Iron, true, false); Braids(d, Copper, 0.24f); Vector3 h = d.Hand(1); d.InHand(1);
            Pole(d, h, 0.20f, 0.58f, 0.027f, P.WoodDark); using (k.At(h + V(0, 0.45f, 0), V(0, 90, 0))) for (int s = -1; s <= 1; s += 2) { d.Use(Iron, 0, 0.75f); var half = Kit.Pts(0.02f, -0.065f, 0.02f, 0.065f, 0.09f, 0.07f, 0.17f, 0.135f, 0.215f, 0.09f, 0.230f, 0, 0.215f, -0.09f, 0.17f, -0.135f, 0.09f, -0.07f); if (s < 0) { half = System.Array.ConvertAll(half, q => new Vector2(-q.x, q.y)); System.Array.Reverse(half); } k.Plate(half, 0.055f, 0.022f, q => P.Mul(Iron, Mathf.Abs(q.x) > 0.18f ? 1.45f : 0.9f)); }
            d.Use(CopperLight, 0, 0.7f); k.Box(h + V(0, 0.45f, 0), V(0.075f, 0.12f, 0.075f), 0.02f); k.Turn1(h + V(0, 0.56f, 0), 8, 0.026f, -0.02f, 0.034f, 0, 0, 0.075f);
            d.RoundShield(Color.white, Team, Iron, 0.29f, false); d.InHand(-1); using (k.At(d.Hand(-1) + V(-0.125f, 0.04f, 0.02f), V(0, 90, 0))) { d.Use(CopperLight, 0, 0.6f); for (int i = 0; i < 6; i++) using (k.At(default, Quaternion.Euler(0, 0, i * 60))) k.Plate2(V(0, 0.165f, 0.0f), Kit.Pts(-0.020f, -0.06f, 0, -0.085f, 0.020f, -0.06f, 0.020f, 0.05f, 0, 0.075f, -0.020f, 0.05f), 0.030f, 0.008f); } return d.Done(id);
        }

        public static Model PikeGuard(string id)
        {
            var d = Short(Spear); var k = d.K; DorrimBody(d, true); d.Pads(Iron, 0, 0.140f, 0.65f, CopperLight); IronCap(d, Iron, false, false); Braids(d, P.Hex(0xA8522C), 0.22f, 1); Vector3 h = d.Hand(1); d.InHand(1);
            Pole(d, h, 0.42f, 1.50f, 0.027f, P.WoodDark); d.Use(CopperLight, 0, 0.6f); for (int i = 0; i < 3; i++) k.Turn1(h + V(0, 0.5f + i * 0.35f, 0), 9, 0.026f, 0, 0.036f, 0.006f, 0.036f, 0.026f, 0.026f, 0.032f); Point(d, h + V(0, 1.48f, 0), 0.36f, 0.11f, Iron); d.Use(Iron, 0, 0.7f); using (k.At(h + V(0, 1.45f, 0), V(0, 90, 0))) k.Tube(new[] { V(-0.02f, 0, 0), V(-0.10f, 0.0f, 0), V(-0.16f, -0.06f, 0), V(-0.17f, -0.13f, 0) }, t => 0.024f * (1.05f - t), 7);
            // Tower shield: iron plates on a wooden body, high as the chin.
            d.InHand(-1); using (k.At(d.Hand(-1) + V(-0.10f, 0.05f, 0.04f), V(0, 90, 0)))
            {
                Vector2[] s = Kit.Pts(-0.21f, 0.36f, -0.14f, 0.43f, 0.14f, 0.43f, 0.21f, 0.36f, 0.21f, -0.36f, 0.14f, -0.43f, -0.14f, -0.43f, -0.21f, -0.36f); d.Use(Iron, 0, 0.6f); k.Plate(s, 0.045f, 0.018f); d.Use(Color.white, Team); k.As(Matter.Wood); k.Plate(System.Array.ConvertAll(s, q => new Vector2(q.x * 0.82f, q.y * 0.89f)), 0.066f, 0.012f);
                d.Use(CopperLight, 0, 0.65f); foreach (float y in new[] { -0.22f, 0.22f }) k.Box(V(0, y, -0.034f), V(0.36f, 0.05f, 0.022f), 0.006f); k.Plate2(V(0, 0, -0.038f), Kit.Pts(0, 0.13f, 0.105f, 0.065f, 0.105f, -0.065f, 0, -0.13f, -0.105f, -0.065f, -0.105f, 0.065f), 0.035f, 0.014f); d.Use(Ember, 0, 0, 0.8f); k.Ball(V(0, 0, -0.056f), V(0.034f, 0.034f, 0.018f), 9, 5);
            }
            return d.Done(id);
        }

        public static Model Bolter(string id)
        {
            var d = Short(Bow); var k = d.K; DorrimBody(d, false, P.Hex(0x5E5248)); d.Pads(P.Leather, 0, 0.125f, 0, CopperLight); IronCap(d, P.Hex(0x9A7248), false, false); Braids(d, P.Hex(0xD98A4A), 0.18f, 1); Vector3 h = d.Hand(-1); d.InHand(-1);
            // Crossbow: stock along Z, bow along X, crank, bolt with an iron tip.
            d.Use(P.Wood); k.Beam(h + V(0, 0.07f, -0.38f), h + V(0, 0.075f, 0.34f), 0.065f, 0.075f, 0.018f); k.Box(h + V(0, 0.02f, -0.33f), V(0.055f, 0.15f, 0.12f), 0.02f); k.Cylinder(h + V(0, -0.06f, 0), h + V(0, 0.05f, 0), 0.022f, 0.026f, 8); d.Use(Iron, 0, 0.65f); k.Tube(new[] { h + V(-0.42f, 0.085f, 0.10f), h + V(-0.30f, 0.085f, 0.23f), h + V(-0.14f, 0.085f, 0.30f), h + V(0, 0.085f, 0.32f), h + V(0.14f, 0.085f, 0.30f), h + V(0.30f, 0.085f, 0.23f), h + V(0.42f, 0.085f, 0.10f) }, t => 0.012f + 0.020f * Mathf.Sin(t * Mathf.PI), 7);
            d.Use(P.Cream); k.As(Matter.None); for (int s = -1; s <= 1; s += 2) k.Beam(h + V(s * 0.415f, 0.09f, 0.10f), h + V(0, 0.115f, -0.10f), 0.009f, 0.009f, 0.002f); d.Use(CopperLight, 0, 0.6f); k.Box(h + V(0, 0.08f, 0.27f), V(0.10f, 0.095f, 0.06f), 0.015f); k.Turn1(h + V(0, 0.115f, -0.10f), 10, 0, -0.01f, 0.035f, -0.008f, 0.035f, 0.012f, 0, 0.015f); d.Use(P.WoodLight); k.Cylinder(h + V(0, 0.128f, -0.09f), h + V(0, 0.128f, 0.36f), 0.012f, 0.012f, 6); d.Use(Iron, 0, 0.7f); using (k.At(h + V(0, 0.128f, 0.35f), V(90, 0, 0))) k.Turn(7, 0.012f, -0.01f, 0.026f, 0.01f, 0, 0.10f);
            // Bolts in a box at the back.
            d.Part(Body); using (k.At(V(0.05f, d.ShoulderY - 0.13f, -0.29f), V(-8, 0, -12))) { d.Use(P.Leather); k.Box(default, V(0.21f, 0.28f, 0.12f), 0.025f); d.Use(CopperLight, 0, 0.6f); k.Box(V(0, 0.09f, 0), V(0.225f, 0.035f, 0.135f), 0.008f); for (int i = 0; i < 6; i++) { Vector3 a = V(-0.065f + 0.065f * (i % 3), 0.13f, -0.025f + 0.05f * (i / 3)); d.Use(P.WoodLight); k.Cylinder(a, a + V(0, 0.09f, 0), 0.010f, 0.010f, 5); d.Use(Color.white, Team); k.Box(a + V(0, 0.07f, 0), V(0.034f, 0.055f, 0.006f), 0.002f); } } return d.Done(id);
        }

        // ---- heavy animals: boar, herd beast, thunderhorn ----

        /// Trunk and legs of a heavy animal. half = half size of the trunk, at = its middle, leg = thickness of a leg.
        static void Heavy4(Doll d, Color coat, Color belly, Vector3 at, Vector3 half, float leg, float hump, Matter skin, float bristle, float splay = 0.62f)
        {
            var k = d.K; d.Part(Animal); d.Use(coat); k.As(skin); float step = half.z * 0.085f;
            d.Mold(p => { Vector3 q = p - at; float a = Sdf.Egg(q, V(0, 0, 0), half); a = Sdf.Join(a, Sdf.Egg(q, V(0, half.y * (0.18f + hump), half.z * 0.42f), V(half.x * 0.98f, half.y * 0.95f, half.z * 0.50f)), half.y * 0.35f); a = Sdf.Join(a, Sdf.Egg(q, V(0, half.y * 0.08f, -half.z * 0.55f), V(half.x * 0.94f, half.y * 0.88f, half.z * 0.42f)), half.y * 0.35f); return a + half.y * 0.018f * Noise(q * (5 / half.y)); }, at - V(half.x * 1.35f, half.y * 1.35f, half.z * 1.22f), at + V(half.x * 1.35f, half.y * (1.6f + hump), half.z * 1.22f), step, (p, n) => P.Mix(coat, belly, Mathf.Clamp01(-n.y * 1.3f)));
            for (int i = 0; i < 4; i++)
            {
                float s = i % 2 == 0 ? -1 : 1; bool hind = i >= 2; Vector3 j = V(s * half.x * splay, at.y - half.y * 0.15f, at.z + (hind ? -0.62f : 0.60f) * half.z), kn = V(j.x + s * leg * 0.10f, j.y * 0.48f, j.z + (hind ? -leg * 0.45f : leg * 0.20f)), f = V(kn.x, leg * 0.42f, j.z + (hind ? -leg * 0.1f : leg * 0.1f)); d.Part(Paw + (i < 2 ? i : i + 2), j); d.Use(coat); k.As(skin);
                d.Mold(p => { float a = Sdf.Join(Sdf.Rod(p, j, kn, leg * 1.40f, leg * 0.86f), Sdf.Rod(p, kn, f, leg * 0.84f, leg * 0.78f), leg * 0.4f); a = Sdf.Join(a, Sdf.Egg(p, V(f.x, leg * 0.28f, f.z + leg * 0.22f), V(leg * 0.98f, leg * 0.55f, leg * 1.10f)), leg * 0.35f); return Mathf.Max(a, 0.003f - p.y); }, V(j.x - leg * 1.8f, -leg * 0.1f, j.z - leg * 2.1f), V(j.x + leg * 1.8f, j.y + leg * 1.7f, j.z + leg * 2.0f), leg * 0.30f, (p, n) => P.Mul(coat, Lerp(0.72f, 1, p.y / j.y)));
                d.Use(P.Mix(P.Bone, coat, 0.35f)); for (int t = -1; t <= 1; t++) k.Ball(V(f.x + t * leg * 0.52f, leg * 0.20f, f.z + leg * (1.12f - 0.12f * Mathf.Abs(t))), V(leg * 0.27f, leg * 0.24f, leg * 0.24f), 7, 4, 0.05f, 1);
            }
            if (bristle <= 0) return; d.Part(Animal); d.Use(P.Mul(coat, 0.6f)); k.As(Matter.Fur); for (int i = 0; i < 24; i++) { int row = i % 3 - 1; float t = (i / 3) / 7f, z = Lerp(0.85f, -0.95f, t), y = Mathf.Sqrt(Mathf.Max(0, 1 - z * z * 0.8f)); using (k.At(at + V(row * half.x * 0.20f, half.y * (y + (hump + 0.10f) * Mathf.Clamp01(z * 1.4f + 0.3f)), z * half.z), V(-46 - 14 * Hash(i, 5), 0, -row * 22))) k.Turn(4, bristle * 0.26f, -bristle * 0.2f, bristle * 0.22f, bristle * 0.4f, 0, bristle * (0.9f + 0.5f * Hash(i, 6))); }
        }

        /// Boar. y = how far everything is lifted for a larger one.
        static void Boar(Doll d, Color coat, bool armour)
        {
            var k = d.K; Vector3 at = V(0, 0.74f, -0.05f); Heavy4(d, coat, P.Mix(coat, P.Cream, 0.3f), at, V(0.33f, 0.34f, 0.66f), 0.105f, 0.14f, Matter.Fur, 0.20f); Vector3 n = V(0, 0.80f, 0.48f); d.Part(Neck, n); d.Use(coat); k.As(Matter.Fur); Color snout = P.Mix(coat, P.Hex(0xC08878), 0.65f);
            d.Mold(w => { Vector3 p = w - n; Vector3 q = V(Mathf.Abs(p.x), p.y, p.z); float a = Sdf.Egg(p, V(0, 0.02f, 0.14f), V(0.265f, 0.275f, 0.32f)); a = Sdf.Join(a, Sdf.Rod(p, V(0, -0.04f, 0.32f), V(0, -0.12f, 0.62f), 0.170f, 0.105f), 0.07f); a = Sdf.Join(a, Sdf.Egg(p, V(0, -0.125f, 0.665f), V(0.115f, 0.095f, 0.035f)), 0.02f); a = Sdf.Cut(a, Sdf.Ball(q, V(0.042f, -0.12f, 0.705f), 0.022f), 0.01f); a = Sdf.Join(a, Sdf.Rod(q, V(0.07f, 0.155f, 0.36f), V(0.17f, 0.150f, 0.25f), 0.045f, 0.04f), 0.03f); return Sdf.Cut(a, Sdf.Rod(q, V(0, -0.205f, 0.60f), V(0.10f, -0.16f, 0.40f), 0.012f, 0.010f), 0.012f); }, n + V(-0.32f, -0.32f, -0.24f), n + V(0.32f, 0.34f, 0.74f), 0.040f, (p, c) => P.Mix(coat, snout, Mathf.Clamp01((p.z - n.z - 0.54f) * 10)));
            for (int s = -1; s <= 1; s += 2)
            {
                d.Use(P.Bone); k.Tube(new[] { n + V(s * 0.095f, -0.165f, 0.52f), n + V(s * 0.165f, -0.175f, 0.585f), n + V(s * 0.195f, -0.09f, 0.635f), n + V(s * 0.170f, 0.02f, 0.625f) }, t => 0.036f * (1.05f - t), 8); k.Keep = 6; d.Use(P.Hex(0x1E1410), 0, 0.6f); k.As(Matter.None); k.Ball(n + V(s * 0.150f, 0.090f, 0.385f), 0.028f, 8, 6); k.Keep = 1;
                d.Use(coat); k.As(Matter.Fur); using (k.At(n + V(s * 0.155f, 0.215f, 0.12f), V(16, s * 24, -s * 34))) k.Plate(Kit.Pts(-0.05f, -0.03f, -0.065f, 0.07f, 0, 0.20f, 0.06f, 0.07f, 0.05f, -0.03f), 0.045f, 0.020f);
            }
            d.Part(Tail, V(0, 0.86f, -0.70f)); d.Use(P.Mul(coat, 0.8f)); k.As(Matter.Fur); k.Tube(new[] { V(0, 0.84f, -0.68f), V(0.03f, 0.92f, -0.78f), V(0.07f, 0.86f, -0.83f), V(0.03f, 0.79f, -0.81f) }, t => 0.024f * (1.05f - 0.5f * t), 6); if (!armour) return;
            d.Part(Neck, n); d.Use(Iron, 0, 0.7f); using (k.At(n + V(0, 0.185f, 0.40f), V(64, 0, 0))) k.Plate(Kit.Pts(-0.10f, 0.20f, -0.12f, 0.03f, -0.075f, -0.17f, 0, -0.22f, 0.075f, -0.17f, 0.12f, 0.03f, 0.10f, 0.20f), 0.055f, 0.022f); d.Use(CopperLight, 0, 0.6f); using (k.At(n + V(0, 0.19f, 0.42f), V(-30, 0, 0))) k.Turn(9, 0.045f, -0.02f, 0.030f, 0.06f, 0, 0.17f);
        }

        public static Model BoarRider(string id)
        {
            var d = new Doll { Style = Sword + Rides, Hip = 1.05f, ShoulderY = 1.46f, NeckY = 1.495f, ShoulderX = 0.275f, Arm = 0.47f, Depth = 0.84f, HandSize = 1.5f, HairColour = Copper, HairGroup = 0 }; var k = d.K; Boar(d, P.Hex(0x5E4636), true); Saddle(d, 1.05f, -0.235f); RiderLegs(d, P.Hex(0x4E4640), P.LeatherDark, 0, 1.05f, -0.235f);
            d.Torso(Color.white, Team, 0.250f, 1.08f); d.Belt(P.LeatherDark, 0.272f, false, 0.08f); d.Arms(P.SteelDark, 0, Iron, 0, StoneHand, 0, 0.084f, 0.45f, 0.65f); d.Pads(Iron, 0, 0.142f, 0.65f, CopperLight); d.Face(P.Hex(0xE0A684), 0, 0.205f, true, 0, 0.75f, P.Hex(0x4A6A7A), 1.5f); k.As(Matter.Skin); d.Brows(6, 1.6f); IronCap(d, Iron, true, false); Braids(d, Copper, 0.18f);
            // War hammer.
            Vector3 h = d.Hand(1); d.InHand(1); Pole(d, h, 0.24f, 0.72f, 0.028f, P.WoodDark); d.Use(StoneHand); k.As(Matter.Stone); k.Box(h + V(0, 0.68f, 0), V(0.17f, 0.18f, 0.34f), 0.035f); d.Use(CopperLight, 0, 0.6f); foreach (float z in new[] { -0.10f, 0.10f }) k.Box(h + V(0, 0.68f, z), V(0.185f, 0.195f, 0.04f), 0.01f); d.Use(Ember, 0, 0, 0.8f); for (int s = -1; s <= 1; s += 2) k.Box(h + V(s * 0.086f, 0.68f, 0), V(0.012f, 0.09f, 0.05f), 0.004f); return d.Done(id);
        }

        /// Stone thrower: a short arm on a heavy iron-bound frame, wound up with a wheel.
        public static Model StoneCaster(string id)
        {
            var d = Engine(1, 0.55f); var k = d.K; k.Grain = 2.2f; d.Part(Animal); for (int s = -1; s <= 1; s += 2) { d.Use(P.Wood); k.Beam(V(s * 0.52f, 0.46f, -1.15f), V(s * 0.52f, 0.46f, 1.15f), 0.20f, 0.24f, 0.03f); k.Beam(V(s * 0.52f, 0.52f, 0.05f), V(s * 0.47f, 1.45f, 0.32f), 0.17f, 0.20f, 0.03f); k.Beam(V(s * 0.52f, 0.52f, 0.95f), V(s * 0.47f, 1.36f, 0.42f), 0.12f, 0.13f, 0.02f); d.Use(Iron, 0, 0.65f); foreach (float z in new[] { -1.12f, -0.3f, 1.10f }) k.Box(V(s * 0.52f, 0.46f, z), V(0.235f, 0.275f, 0.10f), 0.015f); k.Box(V(s * 0.47f, 1.42f, 0.33f), V(0.21f, 0.16f, 0.26f), 0.03f); d.Use(CopperLight, 0, 0.6f); using (k.At(V(s * 0.63f, 0.80f, 0.12f), V(0, 0, -s * 90))) k.Turn(14, 0.17f, -0.02f, 0.20f, 0, 0.20f, 0.04f, 0.14f, 0.06f, 0.06f, 0.10f, 0, 0.11f); }
            d.Use(P.Wood); foreach (float z in new[] { -0.95f, 0.95f }) k.Beam(V(-0.55f, 0.46f, z), V(0.55f, 0.46f, z), 0.18f, 0.20f, 0.025f); d.Use(P.LeatherDark); using (k.At(V(0, 1.42f, 0.30f), V(0, 0, 90))) k.Turn(12, 0, -0.44f, 0.10f, -0.43f, 0.12f, -0.2f, 0.12f, 0.2f, 0.10f, 0.43f, 0, 0.44f); d.Use(Color.white, Team); k.Sheet(8, 5, (u, v) => V(Lerp(-0.34f, 0.34f, u), Lerp(0.88f, 1.36f, v) + 0.03f * Mathf.Abs(Mathf.Sin(u * 9)) * (1 - v), 0.455f + 0.03f * Mathf.Sin(u * 12) * (1 - v))); d.Use(Color.white, Trim, 0.4f); k.Plate2(V(0, 1.14f, 0.492f), Kit.Pts(0, 0.12f, 0.10f, 0.06f, 0.10f, -0.06f, 0, -0.12f, -0.10f, -0.06f, -0.10f, 0.06f), 0.02f, 0.006f);
            foreach (float z in new[] { -0.72f, 0.72f }) for (int s = -1; s <= 1; s += 2) CartWheel(d, V(s * 0.74f, 0.36f, z), 0.36f, 0, 0.15f, true); d.Part(Animal); d.Use(P.WoodDark); foreach (float z in new[] { -0.72f, 0.72f }) k.Cylinder(V(-0.8f, 0.36f, z), V(0.8f, 0.36f, z), 0.055f, 0.055f, 8);
            Vector3 pivot = V(0, 0.80f, 0.10f), tip = V(0, 0.98f, -1.10f); d.Part(Throw, pivot); d.Use(P.Wood); k.Beam(pivot + V(0, -0.05f, 0.06f), tip, 0.17f, 0.17f, 0.03f, 0.75f); d.Use(Iron, 0, 0.65f); k.Turn1(tip + V(0, 0.02f, -0.10f), 14, 0.05f, -0.10f, 0.17f, -0.05f, 0.235f, 0.06f, 0.255f, 0.10f, 0.225f, 0.10f, 0.14f, 0.0f, 0, -0.02f); for (int i = 0; i < 3; i++) using (k.At(Vector3.Lerp(pivot, tip, 0.3f + 0.25f * i), Quaternion.LookRotation(tip - pivot))) k.Box(default, V(0.20f, 0.20f, 0.06f), 0.012f); d.Use(P.Rock); k.Lump(tip + V(0, 0.14f, -0.10f), V(0.19f, 0.17f, 0.19f), 2, 0.18f, 7, true); d.Use(Ember, 0, 0, 0.8f); for (int i = 0; i < 4; i++) k.Lump(tip + V(0, 0.16f, -0.10f) + Polar(i * 90 + 20, 0.165f), Vector3.one * 0.034f, 1, 0.1f, i);
            d.Part(Animal); for (int i = 0; i < 4; i++) { d.Use(i % 2 == 0 ? P.Rock : P.RockDark); k.Lump(V(-0.24f + 0.16f * i, 0.66f + (i == 2 ? 0.14f : 0), 0.80f), Vector3.one * 0.13f, 1, 0.2f, 11 + i, true); } for (int s = -1; s <= 1; s += 2) DorrimCrew(d, V(s * 0.34f, 0, -1.62f), s); d.Part(Animal); d.Use(Iron, 0, 0.6f); k.Cylinder(V(-0.66f, 0.80f, -1.20f), V(0.66f, 0.80f, -1.20f), 0.035f, 0.035f, 8); return d.Done(id, 0.8f);
        }

        /// A Dorrim who pushes a machine.
        static void DorrimCrew(Doll d, Vector3 at, int s)
        {
            var k = d.K; int j0 = k.JointB.Count; float baseY = 0.965f + 0.225f; Vector3 m = at + V(0, baseY - 0.10f, 0.16f);
            for (int side = -1; side <= 1; side += 2) { Vector3 j = at + V(side * 0.13f, 0.48f, 0); d.Part(side < 0 ? Paw : Paw + 4, j); d.Use(P.Hex(0x4E4640)); k.Tube(0.115f, 0.090f, 9, j, at + V(side * 0.13f, 0.20f, 0.02f)); d.Use(P.LeatherDark); k.Tube(0.092f, 0.080f, 9, at + V(side * 0.13f, 0.24f, 0.02f), at + V(side * 0.13f, 0.06f, 0)); k.Ball(at + V(side * 0.13f, 0.055f, 0.06f), V(0.075f, 0.058f, 0.12f), 9, 6, 0.05f, 1); }
            d.Part(Animal); d.Use(Color.white, Team); d.Mold(w => { Vector3 p = w - at; return Sdf.Join(Sdf.Egg(p, V(0, 0.62f, 0.05f), V(0.27f, 0.24f, 0.23f)), Sdf.Egg(p, V(0, 0.84f, 0.13f), V(0.29f, 0.17f, 0.20f)), 0.10f); }, at + V(-0.34f, 0.34f, -0.24f), at + V(0.34f, 1.06f, 0.40f), 0.055f); d.Use(P.LeatherDark); using (k.At(at + V(0, 0.56f, 0.04f), V(14, 0, 0))) k.Turn(14, 0.25f, 0, 0.285f, 0.01f, 0.285f, 0.07f, 0.25f, 0.08f);
            for (int side = -1; side <= 1; side += 2) { d.Use(P.SteelDark, 0, 0.45f); k.Tube(0.088f, 0.072f, 9, at + V(side * 0.27f, 0.90f, 0.14f), at + V(side * 0.29f, 0.80f, 0.34f), at + V(side * 0.22f, 0.80f, 0.46f)); d.Use(StoneHand); k.As(Matter.Stone); k.Ball(at + V(side * 0.21f, 0.80f, 0.50f), V(0.075f, 0.065f, 0.065f), 9, 6); }
            d.Use(P.Hex(0xE0A684)); k.As(Matter.Skin); k.Ball(m, V(0.185f, 0.20f, 0.19f), 14, 9); k.Ball(m + V(0, -0.02f, 0.20f), V(0.042f, 0.036f, 0.045f), 8, 5); k.Keep = 5; for (int e = -1; e <= 1; e += 2) { d.Use(P.Hex(0xF3EDE2)); k.As(Matter.None); k.Ball(m + V(e * 0.072f, 0.035f, 0.160f), 0.032f, 8, 5); d.Use(P.Black); k.As(Matter.None); k.Ball(m + V(e * 0.070f, 0.035f, 0.184f), 0.015f, 6, 4); } k.Keep = 1;
            d.Use(s < 0 ? Copper : P.Hex(0xA8522C)); k.As(Matter.Fur); d.Mold(w => { Vector3 p = w - m; float a = Sdf.Egg(p, V(0, -0.12f, 0.08f), V(0.165f, 0.09f, 0.125f)); return Sdf.Join(a, Sdf.Rod(p, V(0, -0.15f, 0.12f), V(0, -0.34f, 0.15f), 0.09f, 0.03f), 0.05f) - 0.010f * Mathf.Sin(Mathf.Atan2(p.x, p.z) * 12); }, m + V(-0.21f, -0.42f, -0.08f), m + V(0.21f, 0.02f, 0.26f), 0.036f); d.Use(Iron, 0, 0.65f); using (k.At(m + V(0, 0.02f, -0.01f), V(-6, 0, 0))) k.Turn(16, 0.20f, 0.03f, 0.225f, 0.035f, 0.225f, 0.07f, 0.205f, 0.08f, 0.17f, 0.17f, 0.08f, 0.225f, 0, 0.235f);
        }

        /// Cart full of ore, pulled by a boar.
        public static Model OreCart(string id)
        {
            var d = Engine(1, 0.75f); var k = d.K; k.Grain = 2.2f; Boar(d, P.Hex(0x7A5A42), false); for (int i = 0; i < k.Pos.Count; i++) { k.Pos[i] += V(0, 0, 1.20f); Vector4 b = k.JointB[i]; b.z += 1.20f; k.JointB[i] = b; } d.Part(Animal);
            d.Use(P.Leather); using (k.At(V(0, 0.78f, 1.62f), V(74, 0, 0))) k.Turn(18, 0.335f, -0.05f, 0.40f, -0.02f, 0.40f, 0.04f, 0.345f, 0.07f, 0.335f, -0.05f); d.Use(P.WoodLight); for (int s = -1; s <= 1; s += 2) k.Tube(0.032f, 7, V(s * 0.42f, 0.66f, 0.05f), V(s * 0.43f, 0.74f, 0.8f), V(s * 0.39f, 0.80f, 1.60f));
            d.Use(P.Wood); for (int s = -1; s <= 1; s += 2) for (int r = 0; r < 3; r++) { d.Use(r == 1 ? P.WoodLight : P.Wood); k.Beam(V(s * (0.44f + 0.05f * r), 0.62f + r * 0.17f, -1.28f), V(s * (0.44f + 0.05f * r), 0.62f + r * 0.17f, 0.10f), 0.055f, 0.16f, 0.012f); } for (int e = 0; e < 2; e++) for (int r = 0; r < 3; r++) { d.Use(r == 1 ? P.WoodLight : P.Wood); k.Beam(V(-0.46f - 0.05f * r, 0.62f + r * 0.17f, e == 0 ? -1.28f : 0.10f), V(0.46f + 0.05f * r, 0.62f + r * 0.17f, e == 0 ? -1.28f : 0.10f), 0.055f, 0.16f, 0.012f); } d.Use(P.WoodDark); k.Box(V(0, 0.55f, -0.59f), V(0.92f, 0.08f, 1.38f), 0.015f);
            d.Use(Iron, 0, 0.6f); for (int s = -1; s <= 1; s += 2) foreach (float z in new[] { -1.28f, -0.59f, 0.10f }) k.Beam(V(s * 0.47f, 0.52f, z), V(s * 0.60f, 1.08f, z), 0.06f, 0.075f, 0.012f); d.Use(Color.white, Team); for (int s = -1; s <= 1; s += 2) k.Sheet(8, 3, (u, v) => V(s * (0.595f - 0.05f * (1 - v) + 0.010f * Mathf.Sin(u * 14)), 1.06f - (1 - v) * (0.36f + 0.05f * Mathf.Abs(Mathf.Sin(u * 7))), Lerp(-0.98f, -0.20f, s > 0 ? 1 - u : u)));
            for (int i = 0; i < 16; i++) { int row = i % 4; float z = -1.08f + (i / 4) * 0.33f; bool gold = Hash(i, 3) < 0.45f; d.Use(gold ? P.Gold : Hash(i, 4) < 0.5f ? P.Rock : P.RockDark, 0, gold ? 0.7f : 0); k.Lump(V(-0.30f + row * 0.20f, 1.03f + 0.12f * Mathf.Sin(row * 1.05f) * Mathf.Sin((z + 1.2f) * 2.4f) + 0.03f * Hash(i, 5), z), Vector3.one * (0.135f + 0.05f * Hash(i, 6)), 1, 0.22f, i + 20, true); }
            for (int s = -1; s <= 1; s += 2) CartWheel(d, V(s * 0.68f, 0.46f, -0.60f), 0.46f, 0, 0.12f, true); d.Part(Animal); d.Use(P.WoodDark); k.Cylinder(V(-0.72f, 0.46f, -0.60f), V(0.72f, 0.46f, -0.60f), 0.05f, 0.05f, 8); d.Use(P.WoodDark); k.Cylinder(V(0.50f, 1.05f, 0.10f), V(0.50f, 1.62f, 0.10f), 0.022f, 0.018f, 7); d.Use(CopperLight, 0, 0.6f); k.Turn1(V(0.50f, 1.60f, 0.10f), 8, 0.05f, 0, 0.06f, 0.02f, 0.02f, 0.07f, 0, 0.09f); d.Use(Ember, 0, 0, 1); k.Ball(V(0.50f, 1.55f, 0.10f), V(0.042f, 0.055f, 0.042f), 8, 6); DorrimCrew(d, V(0, 0, -1.80f), 1);
            return d.Done(id, 0.8f);
        }

        /// A giant of blocks that the Dorrim woke with fire: runes and joints glow.
        public static Model StoneGiant(string id)
        {
            var d = new Doll { Style = Heavy, Size = 3.0f, Hip = 0.54f, ShoulderY = 1.16f, NeckY = 1.16f, ShoulderX = 0.44f, HipX = 0.20f, Arm = 0.76f }; var k = d.K; k.Grain = 6; Color stone = P.Hex(0x8A8B8E), dark = P.Hex(0x5C5F66), glow = Ember;
            void Block(Vector3 at, Vector3 size, Vector3 turn, float tone = 1, float round = 0.045f) { using (k.At(at, turn)) { d.Use(P.Mul(stone, tone)); k.As(Matter.Stone); Color c = P.Mul(stone, tone); d.Mold(p => Sdf.Box(p, Vector3.zero, Quaternion.identity, size * 0.5f - Vector3.one * round * 0.6f, round) + 0.012f * Noise(p * 13 + at * 5) + 0.006f * Noise(p * 31), size * -0.5f - Vector3.one * 0.05f, size * 0.5f + Vector3.one * 0.05f, Mathf.Max(0.026f, Mathf.Max(size.x, size.y, size.z) * 0.105f), (p, n) => P.Mul(P.Mix(c, dark, 0.35f + 0.35f * Noise(p * 7 + at)), Lerp(0.9f, 1.08f, 0.5f + p.y))); } }
            void Heart(Vector3 at, float r) { d.Use(glow, 0, 0, 1); k.Ball(at, r, 10, 6); } void Rune(Vector3 at, Vector3 turn, int kind, float s) { d.Use(glow, 0, 0, 1); using (k.At(at, turn)) { k.Box(V(0, 0, 0), V(0.020f, 0.13f, 0.016f) * s, 0.003f); k.Box(V(0.028f, 0.035f, 0) * s, V(0.055f, 0.018f, 0.016f) * s, 0.003f); if (kind % 2 == 0) k.Box(V(-0.028f, -0.030f, 0) * s, V(0.055f, 0.018f, 0.016f) * s, 0.003f); else k.Box(V(0.028f, -0.045f, 0) * s, V(0.055f, 0.018f, 0.016f) * s, 0.003f); } }
            d.Part(Body); Heart(V(0, 0.76f, 0.02f), 0.20f); Block(V(0, 1.03f, -0.02f), V(0.80f, 0.42f, 0.52f), V(4, 0, 0)); Block(V(-0.18f, 1.06f, 0.235f), V(0.33f, 0.30f, 0.14f), V(-4, -8, 3), 1.08f); Block(V(0.18f, 1.06f, 0.235f), V(0.33f, 0.30f, 0.14f), V(-4, 8, -3), 1.08f); Block(V(0, 0.76f, -0.01f), V(0.50f, 0.21f, 0.40f), V(0, 0, 2), 0.85f); Block(V(0, 0.575f, 0), V(0.52f, 0.17f, 0.40f), V(0, 0, 0), 0.95f); Rune(V(-0.18f, 1.06f, 0.312f), V(-4, 180 - 8, 0), 0, 1.3f); Rune(V(0.18f, 1.06f, 0.312f), V(-4, 180 + 8, 0), 1, 1.3f); Block(V(0, 1.24f, -0.16f), V(0.52f, 0.15f, 0.26f), V(-14, 0, 0), 0.92f);
            // Forge on his back: a chimney with embers.
            d.Use(Iron, 0, 0.55f); k.Turn1(V(0.14f, 1.22f, -0.22f), 14, 0.105f, 0, 0.115f, 0.02f, 0.085f, 0.06f, 0.075f, 0.24f, 0.098f, 0.26f, 0.098f, 0.30f, 0.070f, 0.30f, 0.062f, 0.22f); d.Use(glow, 0, 0, 1); k.Lump(V(0.14f, 1.475f, -0.22f), V(0.068f, 0.030f, 0.068f), 1, 0.3f, 2);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 hip = d.HipAt(s), kn = d.Knee(s), sh = d.Shoulder(s), el = d.Elbow(s), h = d.Hand(s); d.Part(s < 0 ? LegL : LegR, hip); Heart(hip + V(0, -0.05f, 0), 0.10f); Block(hip + V(0, -0.13f, 0), V(0.23f, 0.19f, 0.25f), V(0, s * 6, 0), 0.92f); d.Part(s < 0 ? ShinL : ShinR, kn, hip); Heart(kn + V(0, 0.01f, 0), 0.085f); Block(V(kn.x, 0.165f, 0.0f), V(0.27f, 0.20f, 0.29f), V(0, s * 4, 0)); Block(V(kn.x, 0.050f, 0.06f), V(0.32f, 0.105f, 0.42f), V(0, s * 7, 0), 0.88f); Rune(V(kn.x, 0.165f, 0.152f), V(0, 180, 0), s + 1, 0.9f);
                d.Part(s < 0 ? ArmL : ArmR, sh); Heart(sh + V(s * 0.03f, -0.09f, 0), 0.110f); Block(sh + V(s * 0.03f, 0.04f, 0), V(0.35f, 0.30f, 0.40f), V(0, 0, -s * 10), 1.04f); Block(sh + V(s * 0.03f, -0.225f, 0), V(0.25f, 0.27f, 0.27f), V(0, 0, s * 3), 0.85f); d.Use(CopperLight, 0, 0.6f); using (k.At(sh + V(s * 0.05f, 0.05f, 0), V(0, 0, -s * 10))) { k.Box(V(-s * 0.02f, 0.0f, 0), V(0.365f, 0.055f, 0.425f), 0.012f); for (int i = -1; i <= 1; i++) k.Ball(V(s * 0.18f, 0.0f, i * 0.12f), 0.020f, 7, 4); }
                d.Part(s < 0 ? ForeL : ForeR, el, sh); Heart(el + V(s * 0.02f, 0, 0), 0.105f); Block(el + V(s * 0.02f, -0.165f, 0), V(0.30f, 0.31f, 0.32f), V(0, 0, 0)); Rune(el + V(s * 0.178f, -0.16f, 0), V(0, -s * 90, 0), s, 1.0f); d.Use(P.Mul(stone, 0.95f)); k.As(Matter.Stone); d.Fist(h, s, 2.9f);
            }
            Vector3 m = V(0, 1.27f, 0.17f); d.Part(Head, V(0, d.NeckY, 0.06f)); d.Use(stone); k.As(Matter.Stone); d.Mold(w => { Vector3 p = w - m, q = V(Mathf.Abs(p.x), p.y, p.z); float a = Sdf.Box(p, V(0, 0.02f, -0.01f), Quaternion.identity, V(0.145f, 0.125f, 0.135f), 0.05f); a = Sdf.Join(a, Sdf.Box(p, V(0, -0.115f, 0.055f), Quaternion.identity, V(0.145f, 0.050f, 0.130f), 0.035f), 0.02f); a = Sdf.Join(a, Sdf.Box(p, V(0, 0.085f, 0.140f), Quaternion.identity, V(0.150f, 0.022f, 0.045f), 0.02f), 0.02f); a = Sdf.Join(a, Sdf.Box(p, V(0, -0.005f, 0.165f), Quaternion.identity, V(0.028f, 0.055f, 0.035f), 0.018f), 0.015f); a = Sdf.Cut(a, Sdf.Box(q, V(0.082f, 0.030f, 0.185f), Quaternion.identity, V(0.040f, 0.020f, 0.04f), 0.008f), 0.008f); a = Sdf.Cut(a, Sdf.Box(p, V(0, -0.075f, 0.19f), Quaternion.identity, V(0.12f, 0.004f, 0.07f), 0.004f), 0.008f); return a + 0.006f * Noise(p * 22); }, m + V(-0.24f, -0.24f, -0.24f), m + V(0.24f, 0.24f, 0.25f), 0.024f, (p, n) => P.Mix(stone, dark, 0.3f + 0.4f * Noise(p * 9)));
            d.Use(glow, 0, 0, 1); for (int s = -1; s <= 1; s += 2) k.Box(m + V(s * 0.082f, 0.030f, 0.140f), V(0.075f, 0.040f, 0.03f), 0.006f); d.Use(Copper); k.As(Matter.Metal); for (int i = 0; i < 7; i++) { float x = -0.12f + i * 0.04f; k.Tube(new[] { m + V(x, -0.16f, 0.165f), m + V(x * 1.02f, -0.24f, 0.185f), m + V(x * 0.8f, -0.36f + 0.03f * Mathf.Abs(i - 3), 0.180f) }, t => 0.030f * (1.05f - 0.8f * t), 6); }
            d.Part(Skirt, V(0, 0.58f, 0)); d.Use(Color.white, Team); k.Sheet(10, 7, (u, v) => V(Lerp(-0.17f, 0.17f, u) * Lerp(0.88f, 1, v), Lerp(0.20f + 0.03f * Mathf.Abs(Mathf.Sin(u * 10)), 0.57f, v), 0.225f + 0.014f * Mathf.Sin(u * 14) * (1 - v))); d.Use(Color.white, Trim, 0.4f); k.Plate2(V(0, 0.40f, 0.252f), Kit.Pts(0, 0.085f, 0.07f, 0.042f, 0.07f, -0.042f, 0, -0.085f, -0.07f, -0.042f, -0.07f, 0.042f), 0.014f, 0.004f); d.Use(CopperLight, 0, 0.6f); k.Box(V(0, 0.585f, 0.0f), V(0.55f, 0.055f, 0.43f), 0.015f);
            return d.Done(id, 1);
        }
    }
}
