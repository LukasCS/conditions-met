// The Liraen: tall forest people with skin like bark, hair of leaves and antlers of living wood. Their machines are trees that walk.
using UnityEngine;
using static CM.Art.Num;

namespace CM.Art
{
    internal static partial class Units
    {
        static readonly Color Bark1 = P.Hex(0xB58F62), Bark2 = P.Hex(0x7C5C3E), Leaf1 = P.Hex(0x6FA03E), Leaf2 = P.Hex(0xA9C24E), Leaf3 = P.Hex(0xD9973A), LiraenIris = P.Hex(0xE8B040);

        static Doll Tall(int style) => new Doll { Style = style, Size = 1.10f, Hip = 0.84f, ShoulderY = 1.32f, NeckY = 1.40f, ShoulderX = 0.215f, HipX = 0.100f, Arm = 0.58f, HandSize = 1.05f, Flesh = Bark1, FleshGroup = 0, HairColour = Leaf1, HairGroup = 0, HairOf = Matter.Leaf };

        /// One leaf that lies along Y, bent a little.
        static void LeafAt(Kit k, Vector3 at, Quaternion turn, float length, float width)
        {
            Color c = k.Paint; using (k.At(at, turn)) k.Sheet(2, 3, (u, v) => { float w = width * 0.5f * Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp01(v * 0.97f + 0.02f), 0.72f)), x = u * 2 - 1; return V(x * w, v * length, length * (0.16f * v * v) + Mathf.Abs(x) * width * 0.16f); }, true, (u, v) => P.Mul(c, 0.86f + 0.26f * v - (u > 0.4f && u < 0.6f ? 0.10f : 0)));
        }

        /// Antlers with side branches and a few leaves. m = middle of the head.
        static void Antlers(Doll d, Vector3 m, float s, int tines, int leaves, Color wood)
        {
            var k = d.K;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3[] way = { m + V(side * 0.095f, 0.165f, 0.02f), m + V(side * 0.150f, 0.165f + 0.10f * s, -0.01f), m + V(side * (0.150f + 0.13f * s), 0.165f + 0.22f * s, -0.03f), m + V(side * (0.150f + 0.17f * s), 0.165f + 0.37f * s, 0.01f), m + V(side * (0.150f + 0.11f * s), 0.165f + 0.52f * s, 0.07f) };
                d.Use(wood); k.As(Matter.Bark); k.Tube(way, t => 0.034f * (0.7f + 0.3f * s) * (1.06f - 0.85f * t), 8);
                for (int i = 0; i < tines; i++) { float t = (i + 1f) / (tines + 1f); int seg = Mathf.Min(3, (int)(t * 4)); Vector3 a = Vector3.Lerp(way[seg], way[seg + 1], t * 4 - seg), o = V(side * (i % 2 == 0 ? 0.10f : -0.05f), 0.11f, i % 2 == 0 ? 0.05f : 0.09f) * s; k.Tube(new[] { a, a + o * 0.55f, a + o + V(0, 0.05f * s, 0) }, q => 0.021f * (0.7f + 0.3f * s) * (1.05f - q), 6); }
                for (int i = 0; i < leaves; i++) { d.Use(i % 3 == 0 ? Leaf3 : i % 3 == 1 ? Leaf2 : Leaf1); k.As(Matter.Leaf); LeafAt(k, way[1 + i % 4], Quaternion.Euler(-50 + 60 * Hash(i, 3), side * 60 + 90 * Hash(i, 4), side * -40), 0.11f, 0.065f); }
            }
        }

        /// Hair of overlapping leaves that hang to the shoulders.
        static void LeafHair(Doll d, Color a, Color b, float length = 0.16f, int rows = 4)
        {
            var k = d.K; Vector3 m = d.HeadMid; d.Part(Head, V(0, d.NeckY, 0)); d.Use(P.Mul(a, 0.75f)); k.As(Matter.Leaf);
            d.Mold(w => { Vector3 p = w - m; float s = Sdf.Egg(p, V(0, 0.036f, -0.026f), V(0.205f, 0.206f, 0.212f)); return Sdf.Cut(s, Sdf.Egg(p, V(0, -0.075f, 0.185f), V(0.165f, 0.180f, 0.180f)), 0.02f); }, m + V(-0.24f, -0.16f, -0.27f), m + V(0.24f, 0.28f, 0.22f), 0.036f);
            for (int r = 0; r < rows; r++)
            {
                int n = 7 + r * 2; float up = 62 - r * 27;
                for (int i = 0; i < n; i++)
                {
                    float yaw = 360f * (i + 0.5f * (r % 2)) / n; float front = Mathf.Abs(Mathf.DeltaAngle(yaw, 0)); if (front < 28 + r * 12) continue;
                    d.Use(Hash(r, i) < 0.35f ? b : a); k.As(Matter.Leaf); Vector3 o = Quaternion.Euler(-up, yaw, 0) * V(0, 0, 0.212f) + m + V(0, 0.036f, -0.026f);
                    LeafAt(k, o, Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(Lerp(112, 168, r / 3f) + 8 * Hash(i, r), 0, 14 * Hash(i, r, 2) - 7), length * (0.9f + 0.4f * Hash(r, i, 5)), 0.105f);
                }
            }
        }

        /// The body all of them share: long limbs of bark, a tunic of cloth in the colour of the side, a mantle of leaves.
        static void LiraenBody(Doll d, bool armour, float skirt = 0.42f)
        {
            var k = d.K; d.BareLegs(0.066f, 0.92f); d.Torso(Color.white, Team, 0.185f); d.SkirtCloth(Color.white, Team, skirt, 0.185f, 0.265f, 8, P.Hex(0xDCE3B0), 0, 0.55f); d.Belt(Bark2, 0.192f);
            d.Arms(P.Mul(Bark1, 0.95f), 0, Bark1, 0, Bark1, 0, 0.052f, 0, 0, false);
            for (int s = -1; s <= 1; s += 2)
            {
                d.Part(s < 0 ? ForeL : ForeR, d.Elbow(s), d.Shoulder(s)); d.Use(armour ? Bark2 : Leaf1); k.As(armour ? Matter.Bark : Matter.Leaf); Vector3 e = d.Elbow(s), h = d.Hand(s) + V(0, 0.10f, 0);
                for (int i = 0; i < 5; i++) LeafAt(k, Vector3.Lerp(h, e, 0.08f) + Polar(i * 72, 0.040f), Quaternion.Euler(0, i * 72, 0) * Quaternion.Euler(9, 0, 0), 0.20f, 0.075f);
                // A vine round the shin.
                d.Part(s < 0 ? ShinL : ShinR, d.Knee(s), d.HipAt(s)); d.Use(Leaf1); k.As(Matter.Leaf); var vine = new Vector3[9]; for (int i = 0; i < 9; i++) vine[i] = Polar(i * 95, 0.056f + 0.012f * (i / 8f), 0.10f + i * 0.036f) + V(d.Knee(s).x, 0, -0.005f); k.Tube(vine, t => 0.011f, 5); for (int i = 1; i < 8; i += 2) LeafAt(k, vine[i], Quaternion.Euler(40, i * 95, 0), 0.075f, 0.045f);
            }
            // Mantle: two rings of large leaves over the shoulders.
            d.Part(Body); for (int r = 0; r < 2; r++) for (int i = 0; i < 12; i++) { float yaw = i * 30 + r * 15; d.Use(armour ? (Hash(i, r) < 0.4f ? P.Hex(0x4F7A3A) : P.Hex(0x3E6632)) : Hash(i, r) < 0.3f ? Leaf3 : Hash(i, r) < 0.6f ? Leaf2 : Leaf1); k.As(Matter.Leaf); Vector3 o = Polar(yaw, 1); o = V(o.x * (0.125f + 0.05f * (1 - r)), d.ShoulderY + 0.030f + r * 0.045f, o.z * (0.100f + 0.03f * (1 - r))); LeafAt(k, o, Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(122 + 8 * Hash(i, r, 3), 0, 0), 0.205f, 0.13f); }
            d.Face(P.Mix(Bark1, P.Hex(0xD9B98A), 0.5f), 0, 0.200f, true, 0.95f, -0.3f, LiraenIris, 0.8f); d.K.As(Matter.Skin); d.Brows(10, 0.8f);
        }

        public static Model Grower(string id)
        {
            var d = Tall(WorkTool); var k = d.K; LiraenBody(d, false, 0.50f); LeafHair(d, Leaf1, Leaf2); Antlers(d, d.HeadMid, 0.45f, 1, 3, Bark2);
            Vector3 h = d.Hand(1); d.InHand(1); d.Use(P.Wood); k.As(Matter.Bark); k.Tube(new[] { h + V(0.01f, -0.45f, 0), h + V(0, -0.1f, 0.005f), h + V(-0.005f, 0.3f, 0), h + V(0.01f, 0.62f, 0.01f), h + V(0, 0.76f, -0.04f), h + V(0, 0.80f, -0.13f) }, t => 0.022f + 0.008f * t, 8);
            d.Use(P.Hex(0xDDE6C8), 0, 0.55f); k.Tube(new[] { h + V(0, 0.70f, 0.02f), h + V(0, 0.79f, 0.12f), h + V(0, 0.77f, 0.25f), h + V(0, 0.66f, 0.34f), h + V(0, 0.54f, 0.36f) }, t => 0.038f * (1.06f - t), 6, null, 0.35f, Vector3.right);
            d.Use(Leaf2); k.As(Matter.Leaf); for (int i = 0; i < 4; i++) LeafAt(k, h + V(0, 0.60f + 0.05f * i, 0), Quaternion.Euler(50, i * 100, 0), 0.10f, 0.06f);
            // A basket of fruit and wood.
            Vector3 load = V(0, d.ShoulderY - 0.22f, 0.40f); d.Part(Bundle, load); d.Use(P.Hex(0xB98A4E)); k.As(Matter.Straw); k.Turn1(load, 14, 0, -0.13f, 0.14f, -0.13f, 0.185f, 0.06f, 0.20f, 0.075f, 0.165f, 0.08f, 0.14f, 0.0f); for (int i = 0; i < 9; i++) { d.Use(i % 3 == 0 ? P.Red : i % 3 == 1 ? Leaf3 : Leaf2); k.As(Matter.Skin); k.Ball(load + Polar(i * 40 + 10, i < 6 ? 0.10f : 0.035f, i < 6 ? 0.09f : 0.135f), 0.056f, 8, 6); } d.Use(P.Wood); k.As(Matter.Bark); for (int i = 0; i < 2; i++) k.Cylinder(load + V(-0.24f, 0.17f + 0.02f * i, -0.05f + 0.10f * i), load + V(0.24f, 0.20f, -0.03f + 0.08f * i), 0.038f, 0.034f, 8);
            return d.Done(id);
        }

        static void LeafBlade(Doll d, Vector3 h, float length)
        {
            var k = d.K; d.Use(Bark2); k.As(Matter.Bark); k.Tube(new[] { h + V(0, -0.11f, 0.02f), h, h + V(0, 0.10f, 0) }, t => 0.022f, 8); Color edge = P.Hex(0xD8E8C4); d.Use(edge, 0, 0.6f);
            using (k.At(h, V(0, 90, 0))) k.Plate(Kit.Pts(0.02f, 0.09f, -0.045f, 0.17f, -0.085f, 0.09f + length * 0.36f, -0.075f, 0.09f + length * 0.62f, -0.015f, 0.09f + length * 0.86f, 0.075f, 0.09f + length, 0.045f, 0.09f + length * 0.72f, 0.030f, 0.09f + length * 0.40f, 0.045f, 0.16f), 0.028f, 0.013f, q => P.Mix(P.Hex(0x8FB07A), edge, Mathf.Clamp01(-q.x * 14)));
            d.Use(Leaf2); k.As(Matter.Leaf); for (int s = -1; s <= 1; s += 2) LeafAt(k, h + V(0, 0.085f, 0), Quaternion.Euler(s * 70, 0, 0), 0.13f, 0.07f);
        }

        public static Model BladeDancer(string id)
        {
            var d = Tall(Sword); LiraenBody(d, true, 0.36f); LeafHair(d, Leaf3, P.Hex(0xC4622E), 0.17f); Antlers(d, d.HeadMid, 0.70f, 2, 2, Bark2); for (int s = -1; s <= 1; s += 2) { d.InHand(s); LeafBlade(d, d.Hand(s), 0.62f); }
            var k = d.K; for (int s = -1; s <= 1; s += 2) { d.Part(s < 0 ? ArmL : ArmR, d.Shoulder(s)); d.Use(Color.white, Trim, 0.4f); k.Turn1(Vector3.Lerp(d.Shoulder(s), d.Elbow(s), 0.7f), 12, 0.050f, 0, 0.066f, 0.006f, 0.066f, 0.03f, 0.050f, 0.036f); } d.Cloak(Color.white, Team, 0.50f, 0.13f, 0.20f, 0.02f, false); return d.Done(id);
        }

        public static Model ThornSpear(string id)
        {
            var d = Tall(Spear); var k = d.K; LiraenBody(d, true, 0.40f); LeafHair(d, P.Hex(0x4F7A3A), Leaf1, 0.14f); Antlers(d, d.HeadMid, 0.80f, 2, 2, Bark2); Vector3 h = d.Hand(1); d.InHand(1);
            d.Use(P.Wood); k.As(Matter.Bark); var way = new Vector3[10]; for (int i = 0; i < 10; i++) { float t = i / 9f; way[i] = h + V(0.012f * Mathf.Sin(i * 1.9f), Lerp(-0.78f, 1.15f, t), 0.012f * Mathf.Cos(i * 2.3f)); } way[3].x = h.x; way[3].z = h.z; way[4].x = h.x; way[4].z = h.z; k.Tube(way, t => 0.024f, 8);
            d.Use(P.Hex(0x8E3B3B), 0, 0.35f); k.As(Matter.Bark); k.Tube(new[] { h + V(0, 1.08f, 0), h + V(0, 1.28f, 0.01f), h + V(0, 1.56f, 0.03f) }, t => 0.050f * (1.04f - t), 8, t => P.Mix(Bark2, P.Hex(0xC86A4E), t)); for (int i = 0; i < 6; i++) k.Tube(new[] { h + V(0, 0.98f + 0.05f * i, 0), h + V(0, 1.02f + 0.05f * i, 0) + Polar(i * 137, 0.06f), h + V(0, 1.10f + 0.05f * i, 0) + Polar(i * 137, 0.095f) }, t => 0.017f * (1.05f - t), 5);
            // Shield: one large leaf with veins, a rim of wood.
            d.InHand(-1); using (k.At(d.Hand(-1) + V(-0.085f, 0.06f, 0.02f), V(0, 90, 0)))
            {
                Vector2[] shape = Kit.Pts(0, -0.50f, -0.10f, -0.36f, -0.20f, -0.12f, -0.225f, 0.12f, -0.15f, 0.32f, 0, 0.47f, 0.15f, 0.32f, 0.225f, 0.12f, 0.20f, -0.12f, 0.10f, -0.36f); d.Use(Bark2); k.As(Matter.Bark); k.Plate(shape, 0.045f, 0.018f); d.Use(Color.white, Team); k.As(Matter.Leaf); k.Plate(System.Array.ConvertAll(shape, q => q * 0.88f), 0.066f, 0.014f);
                d.Use(Color.white, Trim, 0.3f); k.Tube(0.013f, 5, V(0, -0.40f, -0.036f), V(0, 0.38f, -0.036f)); for (int i = 0; i < 4; i++) for (int s = -1; s <= 1; s += 2) k.Tube(0.008f, 4, V(0, -0.24f + i * 0.14f, -0.036f), V(s * 0.14f, -0.14f + i * 0.135f, -0.034f));
            }
            return d.Done(id);
        }

        public static Model Longbow(string id)
        {
            var d = Tall(Bow); var k = d.K; LiraenBody(d, false, 0.38f); LeafHair(d, Leaf2, Leaf3, 0.20f, 5); Antlers(d, d.HeadMid, 0.55f, 1, 2, Bark2); Vector3 h = d.Hand(-1); d.InHand(-1);
            d.Use(P.Wood); k.As(Matter.Bark); var arc = new Vector3[15]; for (int i = 0; i < 15; i++) { float t = i / 7f - 1, a = Mathf.Abs(t); arc[i] = h + V(0, t * 0.82f, 0.07f - 0.22f * t * t + Mathf.Max(0, a - 0.75f) * 0.62f); } k.Tube(arc, t => 0.012f + 0.018f * Mathf.Sin(t * Mathf.PI), 8); d.Use(Leaf1); k.As(Matter.Leaf); for (int i = 0; i < 8; i++) LeafAt(k, arc[(i * 2 + (i > 3 ? 1 : 0)) % 15], Quaternion.Euler(-40 + 100 * Hash(i, 2), 0, i % 2 == 0 ? 40 : -40), 0.095f, 0.05f);
            d.Use(P.Hex(0xE9F2D0)); k.As(Matter.None); k.Box(h + V(0, 0, -0.150f), V(0.007f, 1.52f, 0.007f)); d.Part(Body); using (k.At(V(0.08f, d.ShoulderY - 0.14f, -0.20f), V(-10, 0, -22))) { d.Use(P.Hex(0xB98A4E)); k.As(Matter.Bark); k.Turn(12, 0, -0.27f, 0.05f, -0.265f, 0.062f, -0.10f, 0.074f, 0.17f, 0.055f, 0.17f); d.Use(Leaf1); k.As(Matter.Leaf); for (int i = 0; i < 5; i++) LeafAt(k, Polar(i * 72, 0.060f, -0.02f), Quaternion.Euler(0, i * 72, 0) * Quaternion.Euler(6, 0, 0), 0.20f, 0.085f); for (int i = 0; i < 5; i++) { Vector3 a = Polar(i * 72, 0.034f, 0.18f); d.Use(P.WoodLight); k.Cylinder(a, a + V(0, 0.10f, 0), 0.007f, 0.007f, 5); d.Use(i % 2 == 0 ? Leaf3 : Leaf2); k.As(Matter.Leaf); for (int q = 0; q < 2; q++) using (k.At(a + V(0, 0.05f, 0), V(0, q * 90, 0))) k.Plate(Kit.Pts(-0.026f, 0.02f, 0, 0, 0.026f, 0.02f, 0.026f, 0.07f, 0, 0.09f, -0.026f, 0.07f), 0.006f); } }
            d.Cloak(Color.white, Team, 0.72f, 0.15f, 0.25f, 0.03f, false); return d.Done(id);
        }

        public static Model StagRider(string id)
        {
            var d = new Doll { Style = Spear + Rides, Size = 1.10f, Hip = 1.27f, ShoulderY = 1.72f, NeckY = 1.79f, ShoulderX = 0.205f, HandSize = 1.0f, Flesh = Bark1, FleshGroup = 0, HairColour = Leaf1, HairGroup = 0, HairOf = Matter.Leaf }; var k = d.K;
            Steed(d, P.Hex(0xA8703C), P.Cream, P.Hex(0x5A3A24), 1); Vector3 n = HorseNeck; d.Part(Neck, n);
            // Ruff of fur on the chest, wide antlers.
            d.Use(P.Hex(0xE8D8B4)); k.As(Matter.Fur); for (int i = 0; i < 16; i++) { float a = -75 + (i % 8) * 21.5f; int r = i / 8; using (k.At(n + V(0, -0.02f - r * 0.10f, 0.02f) + Polar(a, 0.155f + r * 0.02f), V(0, a, 0))) using (k.At(default, V(150, 0, 0))) k.Turn(4, 0.045f, -0.03f, 0.040f, 0.05f, 0, 0.17f); }
            Vector3 top = n + V(0, 0.42f, 0.17f); Antlers(d, top, 1.55f, 4, 5, P.Hex(0x8A6A44)); d.Part(Neck, n); d.Use(Leaf1); k.As(Matter.Leaf); for (int i = 0; i < 11; i++) LeafAt(k, n + V(0, 0.10f + 0.045f * (i % 6), 0) + Polar(i * 33, 0.165f - 0.006f * i), Quaternion.Euler(0, i * 33, 0) * Quaternion.Euler(110, 0, 0), 0.12f, 0.075f);
            Saddle(d, 0.86f, -0.02f); RiderLegs(d, Bark1, Bark2, 0, 0.90f); d.Torso(Color.white, Team, 0.175f); d.Belt(Bark2, 0.182f); d.Arms(Bark1, 0, Bark1, 0, Bark1, 0, 0.050f, 0, 0, false);
            d.Part(Body); for (int i = 0; i < 12; i++) { float yaw = i * 30; d.Use(Hash(i, 1) < 0.4f ? Leaf2 : P.Hex(0x4F7A3A)); k.As(Matter.Leaf); Vector3 o = Polar(yaw, 1); LeafAt(k, V(o.x * 0.15f, d.ShoulderY + 0.045f, o.z * 0.12f), Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(125, 0, 0), 0.19f, 0.125f); }
            d.Face(P.Mix(Bark1, P.Hex(0xD9B98A), 0.5f), 0, 0.195f, true, 0.95f, -0.3f, LiraenIris, 0.8f); d.Brows(10, 0.8f); LeafHair(d, Leaf3, Leaf2, 0.17f); Antlers(d, d.HeadMid, 0.5f, 1, 2, Bark2); d.Cloak(Color.white, Team, 0.50f, 0.14f, 0.24f, 0.02f, false);
            Vector3 h = d.Hand(1); d.InHand(1); d.Use(P.Wood); k.As(Matter.Bark); k.Cylinder(h + V(0, -0.55f, 0), h + V(0, 1.20f, 0), 0.021f, 0.019f, 8); d.Use(P.Hex(0xD8E8C4), 0, 0.6f); using (k.At(h + V(0, 1.12f, 0), V(0, 90, 0))) k.Plate(Kit.Pts(0, 0, -0.06f, 0.10f, -0.05f, 0.22f, 0, 0.40f, 0.05f, 0.22f, 0.06f, 0.10f), 0.03f, 0.013f); Pennon(d, h + V(0, 1.05f, 0), 0.34f, 0.20f); return d.Done(id);
        }

        // ---- trees that walk ----

        /// Clusters of leaves round a middle: a soft core under leaves.
        static void Crown(Doll d, Vector3 at, Vector3 r, Color a, Color b, int seed, int leaves = 26)
        {
            // The same broad leaves as on the buildings of the Liraen: they lie over each other with the tips down.
            var k = d.K; d.Use(a); float keep = k.Keep; k.Keep = 1.4f; Buildings.Crown(k, at, r * 1.32f, a, b, seed, leaves * 3 / 4, 1); k.Keep = keep;
        }

        /// A tree with a face, two legs of roots and long arms of branches. elder: larger crown, moss, glowing sap.
        static Model TreeFolk(string id, bool elder)
        {
            var d = new Doll { Style = Heavy, Size = elder ? 3.35f : 2.35f, Hip = 0.56f, ShoulderY = 1.16f, NeckY = 1.12f, ShoulderX = 0.36f, HipX = 0.17f, Arm = 0.78f }; var k = d.K; k.Grain = elder ? 6.5f : 5; Color bark = elder ? P.Hex(0x6E5A48) : P.Hex(0x86613F), dark = P.Mul(bark, 0.72f), leaf = elder ? P.Hex(0xC98A34) : Leaf1, leafB = elder ? P.Hex(0xE0B84A) : Leaf2, sap = P.Hex(0xBFFF6E);
            d.Part(Body); d.Use(bark); k.As(Matter.Bark); float Ridge(Vector3 p) { float a = Mathf.Atan2(p.x, p.z); return 0.016f * Mathf.Sin(a * 9 + p.y * 5 + 1.4f * Mathf.Sin(p.y * 6)) + 0.010f * Mathf.Sin(a * 17 - p.y * 8); }
            d.Mold(p =>
            {
                float a = Sdf.Egg(p, V(0, 0.92f, -0.02f), V(0.275f, 0.46f, 0.235f)); a = Sdf.Join(a, Sdf.Egg(p, V(0, 0.60f, 0), V(0.265f, 0.17f, 0.215f)), 0.10f); for (int s = -1; s <= 1; s += 2) a = Sdf.Join(a, Sdf.Rod(p, V(s * 0.10f, 1.10f, 0), V(s * 0.36f, 1.18f, 0), 0.16f, 0.115f), 0.09f); a = Sdf.Join(a, Sdf.Rod(p, V(0, 1.2f, -0.05f), V(0.02f, 1.52f, -0.10f), 0.17f, 0.10f), 0.08f);
                // Face in the trunk: brow, nose, deep eyes, a crooked mouth.
                Vector3 q = V(Mathf.Abs(p.x), p.y, p.z); a = Sdf.Join(a, Sdf.Rod(q, V(0.015f, 1.150f, 0.235f), V(0.15f, 1.195f, 0.175f), 0.040f, 0.032f), 0.03f); a = Sdf.Join(a, Sdf.Rod(p, V(0, 1.12f, 0.225f), V(0.005f, 0.985f, 0.295f), 0.026f, 0.044f), 0.03f); a = Sdf.Cut(a, Sdf.Ball(q, V(0.088f, 1.095f, 0.255f), 0.050f), 0.02f); a = Sdf.Cut(a, Sdf.Rod(p, V(-0.12f, 0.895f, 0.245f), V(0.13f, 0.915f, 0.245f), 0.026f, 0.018f), 0.02f); return a + Ridge(p);
            }, V(-0.52f, 0.40f, -0.32f), V(0.52f, 1.66f, 0.38f), 0.040f, (p, n) => P.Mix(bark, dark, 0.5f + 0.5f * Mathf.Sin(Mathf.Atan2(p.x, p.z) * 9 + p.y * 5 + 1.4f * Mathf.Sin(p.y * 6))));
            for (int s = -1; s <= 1; s += 2) { k.Keep = 6; d.Use(sap, 0, 0, 1); k.Ball(V(s * 0.088f, 1.092f, 0.205f), V(0.036f, 0.030f, 0.026f), 10, 6); k.Keep = 1; }
            // Beard of moss, cloth of the side, crown of branches.
            d.Use(elder ? P.Hex(0x7E9A4A) : P.Hex(0x5C8038)); k.As(Matter.Leaf); for (int i = 0; i < 9; i++) { float x = -0.13f + i * 0.0325f; k.Tube(new[] { V(x, 0.865f - 0.01f * Mathf.Abs(i - 4), 0.245f), V(x * 1.05f, 0.78f, 0.275f), V(x * 0.9f, 0.66f - (elder ? 0.12f : 0.02f) + 0.025f * Mathf.Abs(i - 4), 0.265f) }, t => 0.030f * (1.05f - t), 5); }
            for (int i = 0; i < (elder ? 9 : 6); i++) { Vector3 o = Polar(i * (elder ? 40 : 60) + 15, 1); d.Use(bark); k.As(Matter.Bark); k.Tube(new[] { V(0.02f, 1.42f, -0.08f), V(0.02f, 1.56f, -0.08f) + o * 0.13f, V(0, 1.70f + 0.05f * (i % 3), -0.06f) + o * 0.29f, V(0, 1.84f + 0.07f * (i % 3), -0.05f) + o * 0.40f }, t => 0.060f * (1.05f - t * 0.8f), 7); }
            float wide = elder ? 1.25f : 1; for (int i = 0; i < 5; i++) Crown(d, V(0, 1.80f + 0.03f * (i % 2), -0.06f) + Polar(i * 72 + 10, 0.33f * wide), V(0.25f, 0.20f, 0.25f) * wide, leaf, leafB, i + 3, 20); Crown(d, V(0, 2.02f, -0.06f), V(0.32f, 0.25f, 0.32f) * wide, leafB, leaf, 9, 26);
            d.Part(Skirt, V(0, 0.60f, 0)); d.Use(Color.white, Team); k.Sheet(14, 8, (u, v) => { float a = Lerp(-68, 68, 1 - u) * Mathf.Deg2Rad; return V(Mathf.Sin(a) * 0.30f, Lerp(0.27f + 0.04f * Mathf.Abs(Mathf.Sin(u * 12)), 0.68f, v), Mathf.Cos(a) * (0.275f + 0.03f * (1 - v)) + 0.012f * Mathf.Sin(u * 20) * (1 - v)); }); d.Use(Color.white, Trim, 0.2f); k.As(Matter.Straw); var rope = new Vector3[17]; for (int i = 0; i < 17; i++) rope[i] = Vector3.Scale(Polar(i * 22.5f, 1), V(0.310f, 0, 0.270f)) + V(0, 0.68f, 0); k.Tube(rope, t => 0.026f, 6);
            for (int s = -1; s <= 1; s += 2)
            {
                int side = s; Vector3 hip = d.HipAt(s), kn = d.Knee(s); d.Part(s < 0 ? LegL : LegR, hip); d.Use(bark); k.As(Matter.Bark); d.Mold(p => Sdf.Rod(p, kn, hip + V(0, 0.03f, 0), 0.110f, 0.150f) + 0.6f * Ridge(p - V(hip.x, 0, 0)), V(hip.x - 0.20f, 0.16f, -0.20f), V(hip.x + 0.20f, 0.78f, 0.22f), 0.038f); d.Part(s < 0 ? ShinL : ShinR, kn, hip);
                d.Mold(p => { float a = Sdf.Rod(p, V(kn.x, 0.07f, 0), kn, 0.135f, 0.105f) + 0.6f * Ridge(p - V(hip.x, 0, 0)); for (int i = 0; i < 6; i++) { Vector3 o = Polar(i * 60 + 20, 1); a = Sdf.Join(a, Sdf.Rod(p, V(kn.x, 0.10f, 0) + o * 0.08f, V(kn.x, 0.025f, 0) + o * (0.23f + 0.04f * (i % 2)), 0.050f, 0.024f), 0.03f); } return Mathf.Max(a, 0.002f - p.y); }, V(kn.x - 0.30f, -0.02f, -0.30f), V(kn.x + 0.30f, 0.42f, 0.30f), 0.034f); if (elder || s > 0) { d.Use(P.Hex(0x5C8038)); k.As(Matter.Leaf); k.Lump(V(kn.x, 0.17f, 0.085f), V(0.10f, 0.06f, 0.07f), 2, 0.3f, 5 + s); }
                Vector3 sh = d.Shoulder(s), el = d.Elbow(s), h = d.Hand(s); d.Part(s < 0 ? ArmL : ArmR, sh); d.Use(bark); k.As(Matter.Bark); d.Mold(p => Sdf.Join(Sdf.Rod(p, el, sh, 0.085f, 0.125f), Sdf.Ball(p, sh + V(side * 0.03f, 0.03f, 0), 0.14f), 0.05f) + 0.5f * Ridge(p - V(sh.x, 0, 0)), el - V(0.15f, 0.13f, 0.15f), sh + V(0.20f, 0.22f, 0.20f), 0.036f); Crown(d, sh + V(s * 0.05f, 0.16f, -0.02f), V(0.17f, 0.115f, 0.17f), leaf, leafB, 20 + s, 14);
                d.Part(s < 0 ? ForeL : ForeR, el, sh); d.Use(bark); k.As(Matter.Bark); d.Mold(p => { float a = Sdf.Join(Sdf.Rod(p, h + V(0, 0.10f, 0), el, 0.105f, 0.085f), Sdf.Ball(p, h + V(0, 0.05f, 0), 0.115f), 0.04f) + 0.5f * Ridge(p - V(sh.x, 0, 0)); for (int i = 0; i < 4; i++) { Vector3 f0 = h + V(side * 0.03f, 0, (i - 1.5f) * 0.062f), f1 = f0 + V(side * 0.035f, -0.115f, (i - 1.5f) * 0.018f), f2 = f1 + V(-side * 0.05f, -0.095f, 0); a = Sdf.Join(a, Sdf.Join(Sdf.Rod(p, f0, f1, 0.034f, 0.028f), Sdf.Rod(p, f1, f2, 0.028f, 0.013f), 0.01f), 0.02f); } return Sdf.Join(a, Sdf.Join(Sdf.Rod(p, h + V(-side * 0.05f, 0.03f, 0.06f), h + V(-side * 0.11f, -0.05f, 0.09f), 0.036f, 0.028f), Sdf.Rod(p, h + V(-side * 0.11f, -0.05f, 0.09f), h + V(-side * 0.09f, -0.13f, 0.09f), 0.028f, 0.012f), 0.01f), 0.02f); }, h - V(0.20f, 0.26f, 0.20f), el + V(0.17f, 0.14f, 0.17f), 0.030f);
            }
            if (elder)
            {
                // Lanterns of sap between the branches, runes that glow in the bark.
                d.Part(Body); for (int i = 0; i < 6; i++) { Vector3 o = Polar(i * 60 + 30, 0.40f, 1.62f - 0.06f * (i % 2)); d.Use(Bark2); k.Tube(0.006f, 4, o + V(0, 0.16f, 0), o); d.Use(sap, 0, 0, 1); k.Ball(o, V(0.030f, 0.040f, 0.030f), 8, 6); } d.Use(sap, 0, 0, 1); for (int i = 0; i < 5; i++) { float y = 0.80f - i * 0.0f; Vector3 a = V(0.20f - 0.10f * i, y + 0.03f * Mathf.Sin(i * 2.2f), 0); } for (int i = 0; i < 4; i++) k.Lump(V((i < 2 ? -1 : 1) * (0.205f + 0.02f * (i % 2)), 0.80f + 0.13f * (i % 2), 0.155f - 0.02f * (i % 2)), V(0.014f, 0.045f, 0.014f), 1, 0, i);
                // A bird's nest and mushrooms: he is older than the valley.
                Vector3 nest = d.Shoulder(1) + V(0.02f, 0.30f, 0.02f); d.Use(P.Hex(0xA9834E)); k.As(Matter.Straw); k.Turn1(nest, 12, 0, -0.02f, 0.07f, -0.02f, 0.095f, 0.03f, 0.075f, 0.055f, 0.05f, 0.02f, 0, 0.01f); d.Use(P.Hex(0xCFE3E8)); k.As(Matter.Skin); for (int i = 0; i < 3; i++) k.Ball(nest + Polar(i * 120, 0.026f, 0.035f), V(0.020f, 0.027f, 0.020f), 7, 5);
            }
            return d.Done(id, 1);
        }

        public static Model WalkingTree(string id) => TreeFolk(id, false);
        public static Model ElderTree(string id) => TreeFolk(id, true);

        /// A knot of roots on six legs that hits gates with its hard head.
        public static Model RootRam(string id)
        {
            var d = Engine(1, 0.95f); var k = d.K; k.Grain = 2.0f; Color bark = P.Hex(0x7E5B3C), dark = P.Mul(bark, 0.68f); d.Part(Animal); d.Use(bark); k.As(Matter.Bark);
            float Twist(Vector3 p) { float a = Mathf.Atan2(p.x, p.y - 1.0f); return 0.045f * Mathf.Sin(a * 6 + p.z * 4.2f) + 0.02f * Mathf.Sin(a * 13 - p.z * 7); }
            d.Mold(p => { float a = Sdf.Egg(p, V(0, 1.02f, -0.25f), V(0.62f, 0.52f, 1.35f)); a = Sdf.Join(a, Sdf.Egg(p, V(0, 1.18f, -0.75f), V(0.58f, 0.50f, 0.72f)), 0.18f); return a + Twist(p); }, V(-0.80f, 0.36f, -1.80f), V(0.80f, 1.86f, 1.25f), 0.105f, (p, n) => P.Mix(bark, dark, 0.5f + 0.5f * Mathf.Sin(Mathf.Atan2(p.x, p.y - 1.0f) * 6 + p.z * 4.2f)));
            for (int i = 0; i < 6; i++)
            {
                float s = i % 2 == 0 ? -1 : 1; Vector3 j = V(s * 0.48f, 0.92f, 0.62f - (i / 2) * 0.82f), kn = j + V(s * 0.40f, 0.02f, 0.05f), f = V(j.x + s * 0.42f, 0.0f, j.z + 0.02f); d.Part(Paw + i, j); d.Use(bark); k.As(Matter.Bark);
                d.Mold(p => { float a = Sdf.Join(Sdf.Rod(p, j, kn, 0.215f, 0.150f), Sdf.Rod(p, kn, f + V(0, 0.10f, 0), 0.150f, 0.110f), 0.06f) + 0.018f * Mathf.Sin(p.y * 17 + p.z * 9); for (int q = 0; q < 5; q++) { Vector3 o = Polar(q * 72 + 15, 1); a = Sdf.Join(a, Sdf.Rod(p, f + V(0, 0.12f, 0) + o * 0.05f, f + V(0, 0.03f, 0) + o * 0.26f, 0.065f, 0.030f), 0.04f); } return Mathf.Max(a, 0.004f - p.y); }, Vector3.Min(j, f) - V(0.32f, 0.03f, 0.32f), Vector3.Max(j, kn) + V(0.32f, 0.27f, 0.32f), 0.072f);
            }
            // The head: a hard knot with thorns; it goes forward when it strikes.
            Vector3 m = V(0, 0.98f, 1.30f); d.Part(Ram, m); d.Use(dark); k.As(Matter.Bark); d.Mold(w => { Vector3 p = w - m; Vector3 q = V(Mathf.Abs(p.x), p.y, p.z); float a = Sdf.Egg(p, V(0, 0, 0.08f), V(0.46f, 0.42f, 0.46f)); a = Sdf.Join(a, Sdf.Rod(p, V(0, 0.02f, -0.55f), V(0, 0, 0), 0.42f, 0.38f), 0.10f); a = Sdf.Join(a, Sdf.Rod(q, V(0.06f, 0.22f, 0.40f), V(0.30f, 0.27f, 0.24f), 0.10f, 0.085f), 0.06f); a = Sdf.Cut(a, Sdf.Ball(q, V(0.21f, 0.10f, 0.46f), 0.085f), 0.03f); return a + 0.025f * Mathf.Sin(Mathf.Atan2(p.x, p.y) * 8 + p.z * 9); }, m - V(0.62f, 0.56f, 1.05f), m + V(0.62f, 0.58f, 0.70f), 0.070f);
            for (int s = -1; s <= 1; s += 2) { k.Keep = 6; d.Use(P.Hex(0xBFFF6E), 0, 0, 1); k.Ball(m + V(s * 0.205f, 0.10f, 0.385f), V(0.055f, 0.048f, 0.04f), 10, 6); k.Keep = 1; d.Use(P.Hex(0xB79A6A)); k.As(Matter.Bark); k.Tube(new[] { m + V(s * 0.34f, 0.20f, 0.12f), m + V(s * 0.60f, 0.28f, 0.22f), m + V(s * 0.66f, 0.20f, 0.52f), m + V(s * 0.52f, 0.12f, 0.76f) }, t => 0.105f * (1.05f - t), 9); } for (int i = 0; i < 7; i++) using (k.At(m + Quaternion.Euler(0, 0, i * 51) * V(0, 0.24f, 0.40f), Quaternion.Euler(0, 0, i * 51) * Quaternion.Euler(62, 0, 0))) k.Turn(7, 0.065f, -0.04f, 0.048f, 0.07f, 0, 0.22f);
            // Garlands: cloth of the side over the back, moss, small trees and leaves that go on growing.
            d.Part(Animal); d.Use(Color.white, Team); k.Sheet(20, 6, (u, v) => { float a = Lerp(-96, 96, 1 - u) * Mathf.Deg2Rad, low = Mathf.Max(0, Mathf.Abs(a) - 1.1f), z = Lerp(-0.62f, 0.34f, 1 - v), r = Mathf.Sqrt(Mathf.Max(0.1f, 1 - (z + 0.25f) * (z + 0.25f) / 2.1f)); return V(Mathf.Sin(a) * 0.725f * r, 1.10f + Mathf.Cos(a) * 0.660f * r - low * 0.35f - (low > 0.4f ? 0.05f * Mathf.Abs(Mathf.Sin(v * 10)) : 0), z); }); d.Use(Color.white, Trim, 0.3f); for (int e = 0; e < 2; e++) k.Sheet(20, 1, (u, v) => { float a = Lerp(-96, 96, 1 - u) * Mathf.Deg2Rad, low = Mathf.Max(0, Mathf.Abs(a) - 1.1f), z = (e == 0 ? -0.62f : 0.27f) + (1 - v) * 0.07f, r = Mathf.Sqrt(Mathf.Max(0.1f, 1 - (z + 0.25f) * (z + 0.25f) / 2.1f)); return V(Mathf.Sin(a) * 0.735f * r, 1.10f + Mathf.Cos(a) * 0.670f * r - low * 0.35f, z); });
            Vector3[] sprout = { V(0.10f, 1.62f, -0.98f), V(-0.24f, 1.55f, -1.30f), V(0.05f, 1.42f, 0.72f) }; for (int i = 0; i < 3; i++) { d.Use(bark); k.As(Matter.Bark); k.Tube(new[] { sprout[i] - V(0, 0.12f, 0), sprout[i] + V(0.02f, 0.18f, 0), sprout[i] + V(-0.02f, 0.42f - 0.12f * i, 0.03f) }, t => 0.055f * (1.05f - 0.6f * t), 7); Crown(d, sprout[i] + V(-0.02f, 0.50f - 0.13f * i, 0.03f), Vector3.one * (0.31f - 0.055f * i), i == 1 ? Leaf3 : Leaf1, Leaf2, 31 + i, 18); } d.Use(P.Hex(0x5C8038)); k.As(Matter.Leaf); k.Lump(V(-0.34f, 1.36f, -1.0f), V(0.26f, 0.13f, 0.30f), 2, 0.3f, 3); k.Lump(V(0.36f, 1.32f, -1.28f), V(0.20f, 0.12f, 0.22f), 2, 0.3f, 4);
            return d.Done(id, 0.9f);
        }
    }
}
