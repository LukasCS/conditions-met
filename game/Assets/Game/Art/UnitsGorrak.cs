// More of the Gorrak people: herders, drummers, throwers of rocks, and the beasts of their herds. The raiders of the first valley are in Units.cs.
using UnityEngine;
using static CM.Art.Num;

namespace CM.Art
{
    internal static partial class Units
    {
        static readonly Color Slate = P.Hex(0x707A86), Hide = P.Hex(0x5A4C50), Shag = P.Hex(0x4E4248), Violet = P.Hex(0xE07BFF);

        /// Leaner than a raider, a hood of fur, a crook and a bell for the herd.
        public static Model Herder(string id)
        {
            var d = new Doll { Style = WorkTool, Size = 1.04f, Hip = 0.70f, ShoulderY = 1.18f, NeckY = 1.20f, ShoulderX = 0.27f, HipX = 0.125f, Arm = 0.54f, HandSize = 1.28f, Flesh = P.Hex(0x84909A), FleshGroup = 0, HairColour = P.Hex(0x2A2428), HairGroup = 0 }; var k = d.K;
            d.Legs(Hide, 0, P.Hex(0x3E343A), 0.090f); d.Torso(P.Hex(0x7A6A60), 0, 0.232f, 1.05f, 0, true, Matter.Leather); d.SkirtCloth(Color.white, Team, 0.34f, 0.232f, 0.315f, 9, P.Hex(0x6E6258)); d.Belt(P.Hex(0x3A3036), 0.250f, true); d.Arms(P.Hex(0x7A6A60), 0, d.Flesh, 0, d.Flesh, 0, 0.075f, 0, 0, false);
            for (int s = -1; s <= 1; s += 2) { d.Part(s < 0 ? ForeL : ForeR, d.Elbow(s), d.Shoulder(s)); d.Use(P.Hex(0x8A7C66)); k.As(Matter.Cloth); for (int i = 0; i < 4; i++) k.Turn1(d.Hand(s) + V(0, 0.095f + i * 0.034f, 0), 10, 0.048f, -0.004f, 0.064f, 0.006f, 0.064f, 0.022f, 0.050f, 0.034f); }
            d.Face(d.Flesh, 0, 0.215f, true, 0.55f, 0.6f, P.Hex(0xC9A0FF), 1.4f); d.Brows(-4, 1.4f); d.Use(P.Bone); for (int s = -1; s <= 1; s += 2) k.Tube(new[] { d.HeadMid + V(s * 0.055f, -0.105f, 0.185f), d.HeadMid + V(s * 0.066f, -0.065f, 0.212f), d.HeadMid + V(s * 0.062f, -0.025f, 0.208f) }, t => 0.016f * (1.05f - t), 6);
            // Hood of shaggy fur with two small horns.
            d.Part(Head, V(0, d.NeckY, 0)); d.Use(P.Hex(0x8E7E70)); k.As(Matter.Fur); Vector3 m = d.HeadMid; d.Mold(w => { Vector3 p = w - m; float s = Sdf.Egg(p, V(0, 0.035f, -0.035f), V(0.242f, 0.240f, 0.240f)); s = Sdf.Join(s, Sdf.Egg(p, V(0, -0.20f, -0.03f), V(0.210f, 0.10f, 0.185f)), 0.08f); s = Sdf.Cut(s, Sdf.Egg(p, V(0, -0.045f, 0.175f), V(0.165f, 0.210f, 0.190f)), 0.02f); return Sdf.Cut(s, Sdf.Egg(p, V(0, -0.03f, 0.0f), V(0.195f, 0.21f, 0.195f)), 0.01f); }, m + V(-0.29f, -0.33f, -0.31f), m + V(0.29f, 0.31f, 0.22f), 0.030f);
            for (int i = 0; i < 26; i++) { float yaw = 40 + i * 280f / 25; Vector3 o = Polar(yaw, 1); d.Use(i % 3 == 0 ? P.Hex(0xA89888) : P.Hex(0x7E6E62)); k.As(Matter.Fur); using (k.At(m + V(o.x * 0.205f, -0.215f + 0.03f * (i % 2), o.z * 0.180f - 0.02f), Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(136, 0, 0))) k.Turn(4, 0.042f, -0.04f, 0.036f, 0.05f, 0, 0.17f); } d.Use(P.Bone); for (int s = -1; s <= 1; s += 2) k.Tube(new[] { m + V(s * 0.13f, 0.215f, -0.01f), m + V(s * 0.185f, 0.275f, -0.01f), m + V(s * 0.190f, 0.355f, 0.02f) }, t => 0.036f * (1.05f - t), 7);
            Vector3 h = d.Hand(1); d.InHand(1); d.Use(P.WoodDark); k.As(Matter.Bark); k.Tube(new[] { h + V(0, -0.52f, 0), h + V(0, 0, 0), h + V(0, 0.66f, 0), h + V(0, 0.86f, -0.02f), h + V(0, 0.97f, 0.08f), h + V(0, 0.93f, 0.21f), h + V(0, 0.80f, 0.22f) }, t => 0.024f, 8); d.Use(P.Gold, 0, 0.6f); k.Turn1(h + V(0, 0.66f, 0.22f), 10, 0.040f, 0, 0.044f, 0.008f, 0.028f, 0.055f, 0.012f, 0.075f, 0, 0.08f); d.Use(P.Leather); k.Tube(0.006f, 4, h + V(0, 0.81f, 0.22f), h + V(0, 0.735f, 0.22f));
            Vector3 load = V(0, d.ShoulderY - 0.17f, 0.42f); d.Part(Bundle, load); d.Use(P.Hex(0x8E7E70)); k.As(Matter.Fur); using (k.At(load, V(0, 0, 90))) k.Turn(14, 0, -0.27f, 0.12f, -0.265f, 0.155f, -0.22f, 0.16f, 0, 0.155f, 0.22f, 0.12f, 0.265f, 0, 0.27f); d.Use(P.Leather); foreach (float x in new[] { -0.13f, 0.13f }) using (k.At(load + V(x, 0, 0), V(0, 0, 90))) k.Turn(14, 0.15f, -0.018f, 0.174f, -0.012f, 0.174f, 0.012f, 0.15f, 0.018f); return d.Done(id);
        }

        /// A large raider with a war drum on his belly. The sticks are bones.
        public static Model Drummer(string id)
        {
            var d = Big(Heavy); var k = d.K; GorrakBody(d, P.Hex(0x76707E), P.Hex(0x4B4148), false, 2); d.Part(Body); Vector3 at = V(0, 0.80f, 0.45f); Quaternion lean = Quaternion.Euler(28, 0, 0);
            using (k.At(at, lean))
            {
                d.Use(Color.white, Team); k.As(Matter.Wood); k.Turn(20, 0.20f, -0.20f, 0.285f, -0.19f, 0.315f, 0, 0.285f, 0.17f, 0.27f, 0.18f); d.Use(P.Bone); k.As(Matter.Leather); k.Turn(20, 0.30f, 0.12f, 0.305f, 0.175f, 0.285f, 0.200f, 0, 0.206f); d.Use(P.SteelDark, 0, 0.6f); k.Turn(20, 0.300f, 0.115f, 0.322f, 0.120f, 0.322f, 0.145f, 0.300f, 0.15f); k.Turn(20, 0.278f, -0.17f, 0.306f, -0.165f, 0.306f, -0.135f, 0.285f, -0.13f);
                d.Use(P.Cream); k.As(Matter.Straw); for (int i = 0; i < 12; i++) k.Tube(0.008f, 4, Polar(i * 30, 0.318f, 0.125f), Polar(i * 30 + 15, 0.334f, 0), Polar(i * 30 + 30, 0.302f, -0.145f)); d.Use(P.EnemyDark); k.As(Matter.Cloth); using (k.At(V(0, 0.2065f, 0))) for (int i = 0; i < 3; i++) using (k.At(default, V(0, i * 120, 0))) k.Box(V(0, 0, 0.10f), V(0.05f, 0.006f, 0.14f), 0.002f);
            }
            d.Use(P.Leather); for (int s = -1; s <= 1; s += 2) k.Tube(new[] { V(s * 0.26f, 0.88f, 0.40f), V(s * 0.25f, 1.18f, 0.24f), V(s * 0.20f, 1.35f, 0.02f), V(s * 0.08f, 1.20f, -0.28f) }, t => 0.026f, 6, null, 0.45f); for (int s = -1; s <= 1; s += 2) { Vector3 h = d.Hand(s); d.InHand(s); d.Use(P.Bone); k.Tube(new[] { h + V(0, -0.12f, 0), h, h + V(0, 0.34f, 0) }, t => 0.028f, 8); foreach (float x in new[] { -0.032f, 0.032f }) k.Ball(h + V(0, 0.37f, x), 0.046f, 9, 6); }
            // Bones and small bells on the back.
            d.Part(Body); for (int i = 0; i < 5; i++) { float a = 130 + i * 25; Vector3 o = Polar(a, 0.34f, 1.18f); d.Use(P.WoodDark); k.Tube(0.018f, 6, o, o + V(o.x * 0.35f, 0.42f - 0.05f * Mathf.Abs(i - 2), o.z * 0.35f)); d.Use(i % 2 == 0 ? P.Bone : P.Enemy); k.Lump(o + V(o.x * 0.35f, 0.46f - 0.05f * Mathf.Abs(i - 2), o.z * 0.35f), V(0.055f, 0.065f, 0.055f), 1, 0.1f, i); } return d.Done(id);
        }

        /// Throws rocks with both arms. Only the shoulders are protected.
        public static Model RockThrower(string id)
        {
            var d = Big(Sling); d.Size = 1.22f; d.Arm = 0.68f; d.ShoulderX = 0.39f; var k = d.K; GorrakBody(d, P.Hex(0x7A7466), P.Hex(0x54463E), true, 1); Vector3 h = d.Hand(1); d.InHand(1); d.Use(P.Rock); k.Lump(h + V(-0.02f, 0.19f, 0.02f), V(0.21f, 0.20f, 0.20f), 2, 0.22f, 5, true); d.Use(P.RockDark); k.Lump(h + V(0.05f, 0.31f, -0.05f), V(0.10f, 0.09f, 0.10f), 1, 0.2f, 6, true);
            // A net with more rocks on the back.
            d.Part(Body); Vector3 b = V(0.02f, 1.02f, -0.40f); for (int i = 0; i < 6; i++) { d.Use(i % 2 == 0 ? P.Rock : P.RockDark); k.Lump(b + V((i % 2 - 0.5f) * 0.21f, (i / 2 - 1) * 0.17f, -0.02f * (i % 3)), Vector3.one * (0.135f + 0.02f * Hash(i, 2)), 1, 0.2f, i + 9, true); } d.Use(P.Cream); k.As(Matter.Straw); for (int i = 0; i < 5; i++) { float x = -0.22f + i * 0.11f; k.Tube(new[] { b + V(x * 0.6f, 0.34f, 0.12f), b + V(x * 1.15f, 0.14f, -0.15f), b + V(x * 1.15f, -0.14f, -0.16f), b + V(x * 0.6f, -0.34f, 0.08f) }, t => 0.011f, 5); } for (int i = 0; i < 4; i++) { float y = -0.21f + i * 0.14f; k.Tube(new[] { b + V(-0.27f, y, 0.06f), b + V(-0.16f, y, -0.14f), b + V(0, y, -0.185f), b + V(0.16f, y, -0.14f), b + V(0.27f, y, 0.06f) }, t => 0.011f, 5); } return d.Done(id);
        }

        /// Shaggy animal of the herds, with a fighting basket and two Skrit on its back.
        public static Model HerdBeast(string id)
        {
            var d = Engine(1, 1.25f); d.Style = Heavy + Rides; var k = d.K; k.Grain = 2.0f; Shaggy(d, P.Hex(0x6A5548), V(0, 1.35f, -0.15f), V(0.62f, 0.66f, 1.12f), 0.235f, 1.42f);
            // Blanket and basket.
            d.Part(Animal); d.Use(Color.white, Team); k.Sheet(20, 6, (u, v) => { float a = Lerp(-104, 104, 1 - u) * Mathf.Deg2Rad, low = Mathf.Max(0, Mathf.Abs(a) - 1.1f), z = Lerp(-0.90f, 0.36f, 1 - v); return V(Mathf.Sin(a) * 0.72f, 1.38f + Mathf.Cos(a) * (0.725f + 0.10f * Mathf.Clamp01(z + 0.3f)) - low * 0.55f - (low > 0.5f ? 0.07f * Mathf.Abs(Mathf.Sin(v * 9)) : 0), z); }); d.Use(P.Hex(0x9A7A4A)); k.As(Matter.Straw); using (k.At(V(0, 2.08f, -0.30f), Quaternion.identity, V(1, 1, 1.25f))) { k.Turn(18, 0.34f, 0, 0.40f, 0.02f, 0.45f, 0.38f, 0.49f, 0.40f, 0.49f, 0.46f, 0.42f, 0.46f, 0.38f, 0.08f, 0, 0.06f); for (int i = 0; i < 12; i++) { Vector3 o = Polar(i * 30, 0.47f, 0.44f); d.Use(P.Bone); using (k.At(o, V(0, i * 30, 0))) using (k.At(default, V(22, 0, 0))) k.Turn(6, 0.030f, 0, 0.022f, 0.10f, 0, 0.24f); } }
            d.Use(P.LeatherDark); foreach (float z in new[] { -0.62f, 0.04f }) k.Tube(new[] { V(-0.40f, 2.14f, z), V(-0.70f, 1.70f, z), V(-0.72f, 1.25f, z), V(-0.40f, 0.76f, z), V(0, 0.66f, z), V(0.40f, 0.76f, z), V(0.72f, 1.25f, z), V(0.70f, 1.70f, z), V(0.40f, 2.14f, z) }, t => 0.034f, 6, null, 0.5f, Vector3.forward); SkritCrew(d, V(-0.15f, 2.30f, -0.14f), 14, 0.72f, true); SkritCrew(d, V(0.17f, 2.30f, -0.48f), -22, 0.70f, false); return d.Done(id, 0.9f);
        }

        /// Body, legs, head with bent horns, tail and long hair of the shaggy beasts. at, half = middle and half size of the trunk.
        static void Shaggy(Doll d, Color coat, Vector3 at, Vector3 half, float leg, float neck)
        {
            var k = d.K; Heavy4(d, coat, P.Mul(coat, 0.8f), at, half, leg, 0.20f, Matter.Fur, 0);
            // Long hair hangs from the flanks in locks.
            d.Part(Animal); for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 13; i++) { float z = at.z + (0.98f - i * 0.152f) * half.z, r = Mathf.Sqrt(Mathf.Max(0.05f, 1 - Mathf.Pow((z - at.z + 0.1f) / (1.116f * half.z), 2))); Color c = P.Mul(coat, 0.75f + 0.45f * Hash(i, s + 3)); d.Use(c); k.As(Matter.Fur); k.Tube(new[] { V(s * 0.92f * half.x * r, at.y + 0.07f, z), V(s * 1.13f * half.x * r, at.y - 0.25f, z - 0.02f), V(s * 1.065f * half.x * r, at.y - 0.59f - 0.08f * Hash(i, 7), z - 0.05f) }, t => 0.115f * (1.05f - t * t), 6, null, 0.55f, Vector3.forward); }
            Vector3 n = V(0, neck, at.z + 0.90f * half.z); d.Part(Neck, n); d.Use(coat); k.As(Matter.Fur); Color face = P.Mix(coat, P.Hex(0x3A3034), 0.6f); d.Mold(w => { Vector3 p = w - n, q = V(Mathf.Abs(p.x), p.y, p.z); float a = Sdf.Egg(p, V(0, 0.02f, 0.18f), V(0.44f, 0.46f, 0.46f)); a = Sdf.Join(a, Sdf.Rod(p, V(0, -0.12f, 0.48f), V(0, -0.36f, 0.74f), 0.27f, 0.185f), 0.12f); a = Sdf.Join(a, Sdf.Rod(q, V(0.05f, 0.12f, 0.60f), V(0.27f, 0.10f, 0.46f), 0.075f, 0.065f), 0.05f); a = Sdf.Cut(a, Sdf.Ball(q, V(0.085f, -0.38f, 0.92f), 0.038f), 0.02f); return Sdf.Cut(a, Sdf.Rod(q, V(0, -0.50f, 0.86f), V(0.17f, -0.44f, 0.68f), 0.018f, 0.014f), 0.02f); }, n + V(-0.54f, -0.64f, -0.36f), n + V(0.54f, 0.56f, 1.02f), 0.066f, (p, c) => P.Mix(coat, face, Mathf.Clamp01((p.z - n.z - 0.45f) * 4)));
            for (int s = -1; s <= 1; s += 2)
            {
                d.Use(P.Bone); Color root = P.Hex(0x5E4E48); k.Tube(new[] { n + V(s * 0.30f, 0.20f, 0.30f), n + V(s * 0.62f, 0.12f, 0.30f), n + V(s * 0.86f, -0.08f, 0.44f), n + V(s * 0.84f, -0.20f, 0.74f), n + V(s * 0.66f, -0.10f, 0.96f) }, t => 0.135f * (1.05f - t) + 0.005f * Mathf.Sin(t * 60), 10, t => P.Mix(root, P.Bone, t * 1.4f)); k.Keep = 6; d.Use(Violet, 0, 0, 1); k.Ball(n + V(s * 0.205f, 0.015f, 0.605f), V(0.036f, 0.032f, 0.036f), 9, 6); k.Keep = 1; d.Use(coat); k.As(Matter.Fur); using (k.At(n + V(s * 0.36f, 0.06f, 0.20f), V(20, 0, -s * 112))) k.Plate(Kit.Pts(-0.07f, 0, -0.10f, 0.14f, 0, 0.34f, 0.10f, 0.14f, 0.07f, 0), 0.06f, 0.027f);
            }
            d.Use(P.Mul(coat, 0.72f)); k.As(Matter.Fur); for (int i = 0; i < 9; i++) { float x = -0.24f + i * 0.06f; k.Tube(new[] { n + V(x, 0.40f, 0.34f), n + V(x * 1.1f, 0.34f, 0.56f), n + V(x * 1.15f, 0.12f + 0.05f * Hash(i, 3), 0.72f) }, t => 0.060f * (1.05f - t), 5); } for (int i = 0; i < 7; i++) { float x = -0.15f + i * 0.05f; k.Tube(new[] { n + V(x, -0.42f, 0.55f), n + V(x * 1.1f, -0.62f, 0.58f), n + V(x * 0.8f, -0.82f + 0.06f * Hash(i, 2), 0.54f) }, t => 0.050f * (1.05f - t), 5); }
            Vector3 b = V(0, at.y - 1.35f, at.z - half.z + 1.27f); d.Part(Tail, V(0, 1.55f, -1.22f) + b); k.Tube(new[] { b + V(0, 1.55f, -1.18f), b + V(0, 1.35f, -1.36f), b + V(0, 0.95f, -1.40f) }, t => 0.055f - 0.02f * t, 7); k.Tube(new[] { b + V(0, 1.02f, -1.40f), b + V(0, 0.80f, -1.42f), b + V(0, 0.58f, -1.38f) }, t => 0.075f * Mathf.Sin(0.5f + t * 2.6f), 6);
        }

        /// The beast that carries a house of the Gorrak: broad, low and slow. "back" = where the house stands. The battle scales it to the house.
        public static Model GiantBeast(string id)
        {
            var d = Engine(1, 1.0f); d.Style = Heavy + Rides; var k = d.K; k.Grain = 1.3f; Color coat = P.Hex(0x5E4C50); Shaggy(d, coat, V(0, 1.02f, -0.15f), V(0.84f, 0.56f, 1.24f), 0.27f, 1.02f);
            // Second hair row, moss and shells: this one is very old.
            d.Part(Animal); for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 12; i++) { float z = 0.95f - i * 0.18f; d.Use(P.Mul(coat, 0.95f + 0.45f * Hash(i, s + 5))); k.As(Matter.Fur); float r = Mathf.Sqrt(Mathf.Max(0.05f, 1 - Mathf.Pow((z + 0.15f) / 1.40f, 2))); k.Tube(new[] { V(s * 0.62f * r, 1.40f, z), V(s * 0.90f * r, 1.16f, z), V(s * 0.98f * r, 0.84f - 0.06f * Hash(i, 9), z - 0.04f) }, t => 0.12f * (1.05f - t * t), 6, null, 0.5f, Vector3.forward); }
            // Cloth in the colour of the side, straps, and a floor of planks for the house.
            d.Use(Color.white, Team); k.As(Matter.Cloth); k.Sheet(20, 6, (u, v) => { float a = Lerp(-104, 104, 1 - u) * Mathf.Deg2Rad, low = Mathf.Max(0, Mathf.Abs(a) - 1.1f), z = Lerp(-1.12f, 0.72f, 1 - v); return V(Mathf.Sin(a) * 0.98f, 1.06f + Mathf.Cos(a) * (0.66f + 0.06f * Mathf.Clamp01(z + 0.3f)) - low * 0.45f - (low > 0.5f ? 0.08f * Mathf.Abs(Mathf.Sin(v * 9)) : 0), z); });
            d.Use(P.LeatherDark); foreach (float z in new[] { -0.80f, 0.42f }) k.Tube(new[] { V(-0.62f, 1.72f, z), V(-0.96f, 1.32f, z), V(-0.98f, 0.92f, z), V(-0.56f, 0.48f, z), V(0, 0.38f, z), V(0.56f, 0.48f, z), V(0.98f, 0.92f, z), V(0.96f, 1.32f, z), V(0.62f, 1.72f, z) }, t => 0.050f, 6, null, 0.5f, Vector3.forward);
            for (int i = 0; i < 7; i++) { d.Use(P.Mix(P.Hex(0x6A4C3A), P.Hex(0x8A6A4C), Hash(i, 3))); k.As(Matter.Wood); k.Box(V(0, 1.84f, -1.05f + 0.29f * i), V(1.72f - 0.22f * Mathf.Abs(i - 3) * 0.6f, 0.09f, 0.27f), 0.025f); } d.Use(P.Hex(0x46332B)); k.As(Matter.Bark); for (int s = -1; s <= 1; s += 2) k.Box(V(s * 0.58f, 1.76f, -0.18f), V(0.16f, 0.15f, 1.95f), 0.03f);
            var m = d.Done(id, 0.9f); m.Tight = true; m.Spot("back", V(0, 1.885f, -0.18f)); return m;
        }

        /// A Skrit who stands in a basket: head, chest, arms and a spear.
        static void SkritCrew(Doll d, Vector3 at, float yaw, float s, bool spear)
        {
            var k = d.K; float ny = d.NeckY; Quaternion q = Quaternion.Euler(0, yaw, 0); using (k.At(at, q)) { d.Part(Animal); d.Use(P.Hex(0x5E5360)); k.As(Matter.Leather); d.Mold(p => Sdf.Egg(p, V(0, 0.12f, 0), V(0.17f, 0.24f, 0.13f) * s / 0.72f), V(-0.24f, -0.18f, -0.20f), V(0.24f, 0.42f, 0.20f), 0.048f); for (int i = -1; i <= 1; i += 2) { d.Use(SkritSkin); k.As(Matter.Skin); Vector3 hand = i > 0 && spear ? V(0.24f, 0.22f, 0.18f) : V(i * 0.22f, 0.20f, 0.24f); k.Tube(0.050f, 0.040f, 8, V(i * 0.15f, 0.27f, 0), V(i * 0.25f, 0.15f, 0.06f), hand); k.Ball(hand, 0.052f, 8, 6); } if (spear) { d.Use(P.WoodDark); k.Cylinder(V(0.24f, -0.25f, 0.14f), V(0.24f, 1.05f, 0.24f), 0.020f, 0.018f, 7); d.Use(P.Bone); k.Turn1(V(0.24f, 1.02f, 0.238f), 7, 0.03f, 0, 0.05f, 0.06f, 0, 0.26f); } SkritHead(d, V(0, 0.48f, 0.05f), s, spear ? SkritSkin : P.Hex(0x93997A)); }
            // SkritHead makes the part Head of a rider; here the heads belong to the animal.
            for (int i = 0; i < k.JointB.Count; i++) if (Mathf.Abs(k.JointB[i].w - (Head + 32 * d.Style)) < 0.1f) { k.JointB[i] = new Vector4(0, 0, 0, Animal + 32 * d.Style); k.JointA[i] = new Vector4(0, 0, 0, d.Hip); }
        }

        /// Legend of the herds: three horns, plates of slate, light that runs over its back.
        public static Model ThunderHorn(string id)
        {
            var d = Engine(1, 1.75f); d.Style = Heavy + Rides; var k = d.K; k.Grain = 1.7f; Color hide = P.Hex(0x5C6270), belly = P.Hex(0x8A8790), plate = P.Hex(0x3E4152), light = P.Hex(0xB48CFF); Vector3 at = V(0, 1.90f, -0.25f); Heavy4(d, hide, belly, at, V(0.92f, 0.90f, 1.65f), 0.36f, 0.16f, Matter.Leather, 0); d.Part(Animal);
            for (int i = 0; i < 9; i++) { float t = i / 8f, z = Lerp(1.05f, -1.95f, t), y = 2.98f - 1.0f * Mathf.Pow(Mathf.Abs(t - 0.34f), 1.7f) * 1.6f, s = Lerp(1, 0.55f, Mathf.Abs(t - 0.35f) * 1.5f); for (int side = -1; side <= 1; side += 2) using (k.At(V(side * 0.20f, y, z), V(-16, side * 10, -side * 26))) { d.Use(P.Mul(plate, 1 + 0.25f * Hash(i, side + 2))); k.As(Matter.Stone); k.Plate(Kit.Pts(-0.05f, -0.24f, -0.075f, 0.05f, -0.035f, 0.42f * s + 0.1f, 0, 0.62f * s + 0.1f, 0.05f, 0.40f * s + 0.1f, 0.08f, 0.04f, 0.05f, -0.24f), 0.40f * s, 0.055f); d.Use(light, 0, 0, 1); k.Box(V(0, 0.16f * s, 0), V(0.012f, 0.14f, 0.42f * s), 0.004f); } }
            for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 4; i++) { d.Use(P.Mul(plate, 0.95f + 0.3f * Hash(i, s + 4))); k.As(Matter.Stone); using (k.At(V(s * (0.90f - 0.05f * Mathf.Abs(i - 1.5f)), 2.12f - 0.05f * (i % 2), 0.75f - i * 0.62f), V(0, 0, -s * 12))) k.Lump(default, V(0.13f, 0.34f, 0.30f), 1, 0.12f, i + s + 3, true); }
            // Neck, head with a shield of bone and three horns.
            Vector3 n = V(0, 2.02f, 1.20f); d.Part(Neck, n); d.Use(hide); k.As(Matter.Leather); d.Mold(w => { Vector3 p = w - n, q = V(Mathf.Abs(p.x), p.y, p.z); float a = Sdf.Rod(p, V(0, 0, -0.25f), V(0, 0.02f, 0.45f), 0.66f, 0.50f); a = Sdf.Join(a, Sdf.Rod(p, V(0, -0.05f, 0.55f), V(0, -0.38f, 1.25f), 0.42f, 0.24f), 0.15f); a = Sdf.Join(a, Sdf.Rod(q, V(0.10f, 0.22f, 0.86f), V(0.34f, 0.18f, 0.62f), 0.10f, 0.10f), 0.07f); a = Sdf.Cut(a, Sdf.Ball(q, V(0.11f, -0.34f, 1.50f), 0.045f), 0.03f); return Sdf.Cut(a, Sdf.Rod(q, V(0, -0.60f, 1.36f), V(0.24f, -0.42f, 0.96f), 0.022f, 0.018f), 0.03f); }, n + V(-0.80f, -0.90f, -0.95f), n + V(0.80f, 0.80f, 1.60f), 0.095f, (p, c) => P.Mix(hide, belly, Mathf.Clamp01(-c.y * 1.2f)));
            d.Use(P.Mix(P.Bone, plate, 0.25f)); k.As(Matter.Skin); using (k.At(n + V(0, 0.34f, 0.40f), V(-30, 0, 0))) k.Plate(Kit.Pts(-0.42f, -0.30f, -0.72f, 0.02f, -0.80f, 0.40f, -0.52f, 0.66f, -0.26f, 0.62f, 0, 0.82f, 0.26f, 0.62f, 0.52f, 0.66f, 0.80f, 0.40f, 0.72f, 0.02f, 0.42f, -0.30f), 0.15f, 0.065f, q => P.Mix(P.Mix(P.Bone, plate, 0.35f), P.Bone, q.magnitude)); d.Use(light, 0, 0, 1); using (k.At(n + V(0, 0.34f, 0.40f), V(-30, 0, 0))) for (int i = 0; i < 5; i++) { float a = (i - 2) * 34; k.Box(Quaternion.Euler(0, 0, -a) * V(0, 0.48f, 0.078f), V(0.05f, 0.10f, 0.02f), 0.01f); }
            for (int s = -1; s <= 1; s += 2) { d.Use(P.Bone); k.Tube(new[] { n + V(s * 0.27f, 0.26f, 0.66f), n + V(s * 0.38f, 0.52f, 0.98f), n + V(s * 0.40f, 0.66f, 1.42f), n + V(s * 0.33f, 0.70f, 1.88f) }, t => 0.135f * (1.05f - t), 10, t => P.Mix(P.Hex(0x4A4048), P.Bone, t * 1.6f)); k.Keep = 6; d.Use(light, 0, 0, 1); k.Ball(n + V(s * 0.330f, 0.075f, 0.825f), V(0.050f, 0.048f, 0.055f), 9, 6); k.Keep = 1; } d.Use(P.Bone); k.Tube(new[] { n + V(0, -0.06f, 1.20f), n + V(0, 0.18f, 1.36f), n + V(0, 0.48f, 1.40f) }, t => 0.115f * (1.05f - t), 9, t => P.Mix(P.Hex(0x4A4048), P.Bone, t * 1.6f));
            d.Part(Tail, V(0, 1.95f, -1.75f)); d.Use(hide); k.As(Matter.Leather); k.Tube(new[] { V(0, 2.0f, -1.70f), V(0, 1.80f, -2.15f), V(0, 1.45f, -2.55f), V(0, 1.20f, -2.95f) }, t => 0.30f * (1.05f - 0.75f * t), 10); d.Use(plate); k.As(Matter.Stone); k.Lump(V(0, 1.16f, -3.02f), V(0.24f, 0.21f, 0.27f), 1, 0.2f, 4, true); d.Use(light, 0, 0, 1); for (int i = 0; i < 5; i++) k.Ball(V(0, 1.16f, -3.02f) + Quaternion.Euler(0, 0, i * 72) * V(0, 0.19f, 0), 0.032f, 6, 4);
            d.Part(Animal); d.Use(Color.white, Team); for (int s = -1; s <= 1; s += 2) k.Sheet(10, 6, (u, v) => { float z = Lerp(-0.85f, 0.15f, s > 0 ? 1 - u : u); return V(s * (0.70f + 0.30f * Mathf.Sin((1 - v) * 1.45f) + 0.012f * Mathf.Sin(u * 16) * (1 - v)), 2.66f - (1 - v) * (1.22f + 0.10f * Mathf.Abs(Mathf.Sin(u * 9.4f))), z); }); d.Use(P.LeatherDark); foreach (float z in new[] { -0.80f, 0.10f }) k.Tube(new[] { V(-0.74f, 2.60f, z), V(-0.99f, 1.95f, z), V(-0.66f, 1.12f, z), V(0, 0.93f, z), V(0.66f, 1.12f, z), V(0.99f, 1.95f, z), V(0.74f, 2.60f, z) }, t => 0.045f, 6, null, 0.5f, Vector3.forward);
            return d.Done(id, 0.9f);
        }
    }
}
