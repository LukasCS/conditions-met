// FIRST VERSION of these models, kept as it was. In the game: ArtStore.Create("first." + id). The new version is Units.cs.
// All units. A unit is one mesh; CMUnitPose.hlsl turns its parts. Rest pose: standing, arms and legs straight down, tools upright.
using UnityEngine;
using static CM.Art.Num;

namespace CM.Art.First
{
    internal static class Units
    {
        // Same numbers as in CMUnitPose.hlsl.
        const int Body = 0, Head = 1, ArmL = 2, ArmR = 3, ForeL = 4, ForeR = 5, LegL = 6, LegR = 7, ShinL = 8, ShinR = 9, ToolR = 10, ToolL = 11,
            Skirt = 12, Animal = 13, Paw = 14, Neck = 20, Bundle = 21, Cape = 22, Tail = 23;
        const int WorkTool = 0, Sword = 1, Spear = 2, Bow = 3, Sling = 4, Heavy = 5, Rides = 8;
        const float Team = 1, Skin = 2, Hair = 3, Trim = 4;

        /// Builds with joints in the size of a person of 1.75 m; everything is scaled together at the end.
        sealed class Doll
        {
            public readonly Kit K = new Kit { Unit = true, Grain = 2.2f };
            public float Size = 1, Hip = 0.74f, ShoulderY = 1.20f, ShoulderX = 0.235f, NeckY = 1.27f, HipX = 0.115f, Arm = 0.50f;
            public int Style;

            public Vector3 Shoulder(int side) => V(ShoulderX * side, ShoulderY, 0);
            public Vector3 Elbow(int side) => Shoulder(side) + V(0, -Arm * 0.5f, 0);
            public Vector3 Hand(int side) => Shoulder(side) + V(0, -Arm, 0);
            public Vector3 HipAt(int side) => V(HipX * side, Hip, 0);
            public Vector3 Knee(int side) => V(HipX * side, Hip * 0.52f, 0.015f);

            public void Part(int part, Vector3 own = default, Vector3 parent = default)
            {
                K.JB = new Vector4(own.x, own.y, own.z, part + 32 * Style);
                K.JA = new Vector4(parent.x, parent.y, parent.z, Hip);
            }

            public void Use(Color c, float group = 0, float shine = 0, float emit = 0) { K.Use(c, shine, emit); K.Group = group; }

            public Model Done(string id, float shade = 0.85f)
            {
                K.Darken(shade, true, 30, 0.5f);
                if (Size != 1)
                    for (int i = 0; i < K.Pos.Count; i++)
                    {
                        K.Pos[i] *= Size;
                        Vector4 a = K.JointA[i] * Size, b = K.JointB[i]; float part = b.w; b *= Size; b.w = part;
                        K.JointA[i] = a; K.JointB[i] = b;
                    }
                return new Model(id, K);
            }

            // ---- parts of a person ----

            public void Legs(Color trousers, float trouserGroup, Color boots, float thick = 0.085f, float shine = 0)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Part(s < 0 ? LegL : LegR, HipAt(s));
                    Use(trousers, trouserGroup);
                    K.Cylinder(Knee(s) + V(0, -0.03f, 0), HipAt(s) + V(0, 0.03f, 0), thick * 0.85f, thick * 1.15f, 6);
                    Part(s < 0 ? ShinL : ShinR, Knee(s), HipAt(s));
                    Use(boots, 0, shine);
                    K.Turn1(V(Knee(s).x, 0, 0.01f), 6, thick * 0.95f, 0.07f, thick * 0.82f, 0.16f, thick * 1.22f, Knee(s).y - 0.09f, thick * 1.22f, Knee(s).y - 0.03f, thick * 0.8f, Knee(s).y + 0.03f);
                    K.Box(V(Knee(s).x, 0.055f, 0.045f), V(0.15f, 0.11f, 0.27f), 0.04f, 0.85f, 0.75f);
                }
            }

            public void Torso(Color c, float group, float wide = 0.215f, float belly = 1, float shine = 0)
            {
                Part(Body);
                Use(c, group, shine);
                using (K.At(default, Quaternion.identity, V(1, 1, 0.72f)))
                    K.Turn(9, 0, Hip - 0.04f, wide * 0.86f * belly, Hip - 0.02f, wide * 0.90f * belly, Hip + 0.10f, wide * 1.04f, Hip + 0.30f, wide * 0.98f, ShoulderY - 0.02f, wide * 0.55f, NeckY - 0.01f, 0, NeckY + 0.01f);
            }

            /// Cloth from the belt to the knees. Open at the bottom, seen from both sides.
            public void SkirtCloth(Color c, float group, float length = 0.30f, float r0 = 0.20f, float r1 = 0.27f, int sides = 10)
            {
                Part(Skirt, V(0, Hip + 0.06f, 0));
                Use(c, group);
                float top = Hip + 0.08f;
                K.Sheet(sides, 2, (u, v) =>
                {
                    float a = 360 * u, r = Lerp(r1, r0, v) * (1 + (v < 0.4f ? 0.06f * ((int)(u * sides + 0.5f) % 2 * 2 - 1) : 0));
                    Vector3 p = Polar(-a, r, top - length * (1 - v)); p.z *= 0.8f; return p;
                });
            }

            public void Belt(Color c, float radius = 0.205f)
            {
                Part(Body); Use(c);
                using (K.At(V(0, Hip + 0.045f, 0), Quaternion.identity, V(1, 1, 0.78f))) K.Turn(9, radius * 0.9f, 0, radius, 0.012f, radius, 0.062f, radius * 0.9f, 0.075f);
                Use(P.Gold, 0, 0.6f);
                K.Box(V(0, Hip + 0.082f, radius * 0.80f), V(0.08f, 0.075f, 0.03f), 0.012f);
            }

            public void Arms(Color sleeve, float sleeveGroup, Color fore, float foreGroup, Color hand, float handGroup, float thick = 0.068f, float shine = 0, float foreShine = 0)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 sh = Shoulder(s), el = Elbow(s), ha = Hand(s);
                    Part(s < 0 ? ArmL : ArmR, sh);
                    Use(sleeve, sleeveGroup, shine);
                    K.Ball(sh + V(s * 0.005f, 0, 0), V(thick * 1.35f, thick * 1.3f, thick * 1.35f), 7, 4);
                    K.Cylinder(el + V(0, -0.02f, 0), sh, thick * 0.95f, thick * 1.15f, 6);
                    Part(s < 0 ? ForeL : ForeR, el, sh);
                    Use(fore, foreGroup, foreShine);
                    K.Turn1(V(el.x, 0, 0), 6, thick * 0.80f, ha.y + 0.05f, thick * 1.12f, ha.y + 0.12f, thick * 0.92f, el.y + 0.02f, 0, el.y + 0.05f);
                    Use(hand, handGroup);
                    K.Ball(ha, V(0.062f, 0.075f, 0.068f), 7, 4);
                }
            }

            public Vector3 HeadMid => V(0, NeckY + 0.225f, 0.02f);

            public void Face(Color skin, float group, float r = 0.215f, bool nose = true)
            {
                Part(Head, V(0, NeckY, 0));
                Use(skin, group);
                K.Cylinder(V(0, NeckY - 0.05f, 0), V(0, NeckY + 0.08f, 0.01f), 0.085f, 0.08f, 6);
                K.Ball(HeadMid, V(r * 0.94f, r, r * 0.95f), 10, 7);
                if (nose) K.Ball(HeadMid + V(0, -0.03f, r * 0.96f), V(0.034f, 0.038f, 0.036f), 5, 3);
                Use(P.Black, 0, 0.5f); K.Keep = 6;
                for (int s = -1; s <= 1; s += 2) K.Ball(HeadMid + V(s * 0.078f, 0.022f, r * 0.900f), V(0.024f, 0.036f, 0.018f), 6, 3);
                K.Keep = 1;
            }

            public void Brows(float tilt = 0)
            {
                Use(Color.white, Hair);
                for (int s = -1; s <= 1; s += 2) using (K.At(HeadMid + V(s * 0.078f, 0.078f, 0.186f), V(-18, s * 18, s * tilt))) K.Box(default, V(0.075f, 0.022f, 0.02f));
            }

            /// Hair or a close cap: the upper part of a slightly larger head, open in front.
            public void HairCap(float r = 0.235f, float low = 0.36f)
            {
                Part(Head, V(0, NeckY, 0)); Use(Color.white, Hair);
                using (K.At(HeadMid + V(0, 0.012f, -0.025f), V(-22, 0, 0))) K.Ball(default, V(r, r, r), 9, 5, low, 1);
            }

            public void Beard(float length = 0.20f)
            {
                Part(Head, V(0, NeckY, 0)); Use(Color.white, Hair);
                K.Ball(HeadMid + V(0, -0.115f, 0.075f), V(0.165f, length * 0.62f, 0.13f), 8, 5);
            }

            public void Pads(Color c, float group, float r, float shine)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Part(s < 0 ? ArmL : ArmR, Shoulder(s)); Use(c, group, shine);
                    using (K.At(Shoulder(s) + V(s * 0.025f, 0.0f, 0), V(0, 0, -s * 22))) K.Ball(default, V(r, r * 0.95f, r * 1.05f), 8, 4, 0.42f, 1);
                }
            }

            public void Cloak(Color c, float group, float length = 0.85f, float w0 = 0.20f, float w1 = 0.33f, float back = 0)
            {
                Part(Cape, V(0, ShoulderY + 0.03f, -0.13f)); Use(c, group);
                float top = ShoulderY + 0.04f;
                K.Sheet(5, 4, (u, v) => V(Lerp(-1, 1, 1 - u) * Lerp(w1, w0, v), top - length * (1 - v), -0.155f - back * (1 - Mathf.Pow(v, 6)) - 0.05f * (1 - v) - 0.03f * Mathf.Sin(u * Mathf.PI * 5) * (1 - v) + 0.05f * Mathf.Pow(Mathf.Abs(u * 2 - 1), 2)));
            }

            // ---- things in the hands. Grip at the hand, upright along Y ----

            public void InHand(int side) => Part(side < 0 ? ToolL : ToolR, Hand(side), Shoulder(side));

            public void RoundShield(Color face, float group, Color rim, float r = 0.27f)
            {
                InHand(-1);
                using (K.At(Hand(-1) + V(-0.075f, 0.04f, 0.02f), V(0, 0, 90)))
                {
                    Use(face, group); K.Turn(12, 0, 0, r * 0.93f, 0.0f, r * 0.95f, 0.02f, r * 0.55f, 0.055f, 0, 0.07f);
                    Use(rim, 0, 0.5f); K.Turn(12, r * 0.92f, -0.012f, r * 1.04f, 0, r * 1.04f, 0.03f, r * 0.90f, 0.045f);
                    K.Ball(V(0, 0.06f, 0), V(0.075f, 0.055f, 0.075f), 8, 3, 0.45f, 1);
                }
            }
        }

        // Turned part at a place, for shorter lines above.
        static void Turn1(this Kit k, Vector3 at, int sides, params float[] profile) { using (k.At(at)) k.Turn(sides, profile); }

        static void Blade(Doll d, Vector3 hand, float length, float width, Color steel)
        {
            var k = d.K;
            d.Use(P.LeatherDark); k.Cylinder(hand + V(0, -0.09f, 0), hand + V(0, 0.07f, 0), 0.022f, 0.022f, 5);
            d.Use(P.Gold, 0, 0.6f); k.Box(hand + V(0, 0.085f, 0), V(0.05f, 0.045f, 0.22f), 0.014f); k.Ball(hand + V(0, -0.105f, 0), 0.034f, 6, 3);
            d.Use(steel, 0, 0.85f);
            float w = width * 0.5f, y0 = 0.10f, y1 = 0.10f + length;
            using (k.At(hand, V(0, 90, 0))) k.Plate(Kit.Pts(-w, y0, -w * 1.08f, y1 * 0.8f, 0, y1, w * 1.08f, y1 * 0.8f, w, y0), 0.034f, 0.016f, q => P.Mul(steel, 0.85f + 0.35f * q.y / y1));
        }

        static void Pole(Doll d, Vector3 hand, float down, float up, float r, Color c) { d.Use(c); d.K.Cylinder(hand + V(0, -down, 0), hand + V(0, up, 0), r, r, 5); }

        // ---- the Hearthfolk ----

        public static Model Villager(string id, bool child = false)
        {
            var d = new Doll { Style = WorkTool };
            if (child) { d.Size = 0.62f; d.Hip = 0.60f; d.ShoulderY = 0.98f; d.NeckY = 1.04f; d.ShoulderX = 0.20f; d.Arm = 0.42f; d.HipX = 0.09f; }
            var k = d.K;
            Color linen = P.Hex(0xE2CFA6);
            d.Legs(P.Hex(0x6E5A48), 0, P.Leather, 0.078f);
            d.Torso(linen, 0, child ? 0.18f : 0.205f, 1.08f);
            d.SkirtCloth(Color.white, Team, child ? 0.20f : 0.27f, child ? 0.175f : 0.215f, child ? 0.24f : 0.29f, 9);
            d.Belt(P.LeatherDark, child ? 0.185f : 0.22f);
            // Apron strap and bib in the colour of the side.
            d.Part(Body); d.Use(Color.white, Team);
            k.Box(V(0, d.Hip + 0.25f, child ? 0.128f : 0.148f), V(0.22f, 0.24f, 0.05f), 0.02f, 0.8f);
            d.Arms(linen, 0, linen, 0, Color.white, Skin, 0.062f);
            d.Face(Color.white, Skin, child ? 0.222f : 0.215f);
            d.Brows(-6);
            if (child)
            {
                d.HairCap(0.24f, 0.34f);
                d.Part(Head, V(0, d.NeckY, 0)); d.Use(Color.white, Hair);
                k.Lump(d.HeadMid + V(0.02f, 0.225f, -0.05f), V(0.09f, 0.07f, 0.09f), 0, 0.2f, 3);
                return d.Done(id);
            }
            d.HairCap(0.228f, 0.40f);
            // Straw hat with a red band.
            using (k.At(d.HeadMid + V(0, 0.095f, -0.015f), V(-9, 0, 3)))
            {
                d.Use(P.Thatch); k.Turn(11, 0.20f, -0.012f, 0.355f, -0.045f, 0.375f, -0.025f, 0.21f, 0.03f, 0.19f, 0.12f, 0.12f, 0.17f, 0, 0.175f);
                d.Use(Color.white, Team); k.Turn(9, 0.216f, 0.028f, 0.205f, 0.075f);
            }
            // Tool: axe on one side, pick on the other.
            Vector3 h = d.Hand(1);
            d.InHand(1); Pole(d, h, 0.16f, 0.62f, 0.021f, P.WoodLight);
            d.Use(P.Steel, 0, 0.7f);
            using (k.At(h + V(0, 0.55f, 0), V(0, 90, 0)))
            {
                k.Plate(Kit.Pts(-0.03f, -0.05f, -0.03f, 0.05f, -0.16f, 0.11f, -0.185f, 0, -0.16f, -0.11f), 0.045f, 0.016f);
                k.Plate(Kit.Pts(0.03f, -0.035f, 0.20f, -0.03f, 0.03f, 0.04f), 0.04f, 0.014f);
            }
            // The load: sack and logs, seen only while carrying.
            Vector3 load = V(0, d.ShoulderY - 0.16f, 0.42f);
            d.Part(Bundle, load);
            d.Use(P.Cream); k.Ball(load + V(0.0f, 0.0f, 0.02f), V(0.17f, 0.18f, 0.15f), 8, 5);
            d.Use(P.Wood); k.Cylinder(load + V(-0.27f, 0.13f, 0.02f), load + V(0.27f, 0.15f, 0.02f), 0.06f, 0.06f, 6);
            return d.Done(id);
        }

        static void SoldierBase(Doll d, bool mail)
        {
            d.Legs(P.Hex(0x5B4A44), 0, P.LeatherDark);
            d.Torso(Color.white, Team, 0.22f);
            d.SkirtCloth(Color.white, Team, 0.30f, 0.21f, 0.28f);
            d.Belt(P.LeatherDark, 0.222f);
            Color arm = mail ? P.SteelDark : P.Cream;
            d.Arms(arm, 0, P.Leather, 0, Color.white, Skin, 0.07f, mail ? 0.45f : 0);
            d.Face(Color.white, Skin);
            d.Brows(10);
        }

        public static Model Swordsman(string id)
        {
            var d = new Doll { Style = Sword }; var k = d.K;
            SoldierBase(d, true);
            d.Pads(P.Steel, 0, 0.125f, 0.7f);
            // Round helmet with a nose guard and a gold ridge.
            d.Part(Head, V(0, d.NeckY, 0)); d.Use(P.Steel, 0, 0.8f);
            using (k.At(d.HeadMid + V(0, 0.0f, -0.012f), V(-7, 0, 0)))
            {
                k.Turn(10, 0.243f, 0.035f, 0.262f, 0.045f, 0.258f, 0.085f, 0.236f, 0.095f, 0.20f, 0.185f, 0.10f, 0.262f, 0, 0.285f);
                k.Box(V(0, -0.012f, 0.232f), V(0.044f, 0.15f, 0.03f), 0.01f);
                d.Use(Color.white, Trim, 0.5f);
                k.Tube(new[] { V(0, 0.09f, 0.245f), V(0, 0.215f, 0.175f), V(0, 0.295f, 0), V(0, 0.215f, -0.175f), V(0, 0.09f, -0.245f) }, t => 0.024f, 4);
            }
            d.InHand(1); Blade(d, d.Hand(1), 0.68f, 0.085f, P.Steel);
            d.RoundShield(Color.white, Team, P.Steel);
            return d.Done(id);
        }

        public static Model Spearman(string id)
        {
            var d = new Doll { Style = Spear }; var k = d.K;
            SoldierBase(d, false);
            // Broad kettle hat.
            d.Part(Head, V(0, d.NeckY, 0)); d.Use(P.Steel, 0, 0.75f);
            using (k.At(d.HeadMid + V(0, 0.07f, -0.01f), V(-6, 0, 0))) k.Turn(11, 0.215f, 0.0f, 0.335f, -0.035f, 0.345f, -0.015f, 0.225f, 0.045f, 0.205f, 0.12f, 0.12f, 0.19f, 0, 0.21f);
            Vector3 h = d.Hand(1);
            d.InHand(1); Pole(d, h, 0.70f, 1.18f, 0.021f, P.WoodLight);
            d.Use(P.Steel, 0, 0.85f);
            using (k.At(h + V(0, 1.14f, 0), V(0, 90, 0))) k.Plate(Kit.Pts(-0.025f, 0, -0.075f, 0.09f, 0, 0.34f, 0.075f, 0.09f, 0.025f, 0), 0.034f, 0.016f);
            // Small flag under the point.
            d.Use(Color.white, Team);
            k.Sheet(3, 1, (u, v) => h + V(0.02f * Mathf.Sin(u * 5), 1.10f - (1 - v) * Lerp(0.20f, 0.05f, u), -0.02f - u * 0.30f));
            // Long shield.
            d.InHand(-1);
            using (k.At(d.Hand(-1) + V(-0.08f, 0.02f, 0.02f), V(0, 90, 0)))
            {
                d.Use(P.WoodLight); k.Plate(Kit.Pts(-0.20f, 0.30f, 0, 0.34f, 0.20f, 0.30f, 0.20f, -0.12f, 0, -0.40f, -0.20f, -0.12f), 0.05f, 0.022f);
                d.Use(Color.white, Team); k.Plate(Kit.Pts(-0.05f, 0.27f, 0.05f, 0.27f, 0.05f, 0.03f, 0.05f, -0.24f, -0.05f, -0.24f), 0.075f, 0.01f);
                k.Box(V(0, 0.08f, 0), V(0.32f, 0.08f, 0.07f), 0.01f);
            }
            return d.Done(id);
        }

        public static Model Archer(string id)
        {
            var d = new Doll { Style = Bow }; var k = d.K;
            d.Legs(P.Hex(0x5A5238), 0, P.Leather, 0.075f);
            d.Torso(P.Hex(0x6B7A3E), 0, 0.20f);
            d.SkirtCloth(P.Hex(0x6B7A3E), 0, 0.26f, 0.20f, 0.26f, 9);
            d.Belt(P.LeatherDark, 0.208f);
            d.Arms(P.Hex(0x6B7A3E), 0, P.Leather, 0, Color.white, Skin, 0.062f);
            d.Face(Color.white, Skin); d.Brows(0);
            // Hood in the colour of the side, with a tip that hangs back, and a collar.
            d.Part(Head, V(0, d.NeckY, 0)); d.Use(Color.white, Team);
            using (k.At(d.HeadMid + V(0, 0.01f, -0.02f), V(-40, 0, 0))) k.Turn(10, 0.225f, -0.06f, 0.25f, -0.02f, 0.245f, 0.08f, 0.18f, 0.20f, 0.07f, 0.31f, 0, 0.42f);
            d.Part(Body); k.Turn(10, 0.29f, 1.10f, 0.285f, 1.14f, 0.18f, 1.27f, 0.13f, 1.31f);
            d.Cloak(Color.white, Team, 0.50f, 0.17f, 0.24f);
            // Bow, string and one arrow in the left hand; quiver on the back.
            Vector3 h = d.Hand(-1);
            d.InHand(-1); d.Use(P.Wood);
            var arc = new Vector3[7];
            for (int i = 0; i < 7; i++) { float t = i / 3f - 1; arc[i] = h + V(0, t * 0.62f, 0.07f - 0.24f * t * t); }
            k.Tube(arc, t => 0.013f + 0.016f * Mathf.Sin(t * Mathf.PI), 5, null, 1, Vector3.right);
            d.Use(P.Cream); k.Box(h + V(0, 0, -0.165f), V(0.008f, 1.22f, 0.008f));
            d.Part(Body);
            using (k.At(V(0.09f, 1.08f, -0.215f), V(-12, 0, -24)))
            {
                d.Use(P.Leather); k.Turn(7, 0, -0.24f, 0.062f, -0.235f, 0.078f, 0.16f, 0.055f, 0.16f);
                for (int i = 0; i < 4; i++) { d.Use(i % 2 == 0 ? P.White : P.Red); k.Box(V((i % 2 - 0.5f) * 0.055f, 0.23f, (i / 2 - 0.5f) * 0.05f), V(0.034f, 0.12f, 0.008f)); }
            }
            return d.Done(id);
        }

        public static Model Rider(string id)
        {
            var d = new Doll { Style = Spear + Rides, Hip = 1.27f, ShoulderY = 1.73f, NeckY = 1.80f }; var k = d.K;
            Color coat = P.Hex(0x8A5230), mane = P.Hex(0x3A2118);
            // Horse: heavy and round.
            d.Part(Animal); d.Use(coat);
            k.Tube(new[] { V(0, 0.98f, -0.62f), V(0, 1.03f, -0.35f), V(0, 0.99f, 0.05f), V(0, 1.03f, 0.40f), V(0, 1.10f, 0.58f) }, t => 0.20f + 0.115f * Mathf.Sin(Mathf.PI * (0.15f + t * 0.72f)), 9, t => coat);
            Vector3[] paws = { V(-0.17f, 0.92f, 0.42f), V(0.17f, 0.92f, 0.42f), default, default, V(-0.18f, 0.94f, -0.45f), V(0.18f, 0.94f, -0.45f) };
            for (int i = 0; i < 6; i++)
            {
                if (i == 2 || i == 3) continue;
                d.Part(Paw + i, paws[i]); d.Use(coat);
                k.Turn1(V(paws[i].x, 0, paws[i].z), 6, 0.062f, 0.13f, 0.058f, 0.40f, 0.10f, 0.72f, 0.125f, 0.98f);
                d.Use(P.Cream); k.Turn1(V(paws[i].x, 0, paws[i].z), 6, 0, 0, 0.095f, 0, 0.085f, 0.09f, 0.062f, 0.20f);
            }
            Vector3 neck = V(0, 1.16f, 0.50f);
            d.Part(Neck, neck); d.Use(coat);
            k.Tube(new[] { neck + V(0, -0.10f, -0.08f), neck + V(0, 0.18f, 0.12f), neck + V(0, 0.42f, 0.22f) }, t => Lerp(0.20f, 0.125f, t), 8, t => coat, 0.85f);
            k.Tube(new[] { neck + V(0, 0.46f, 0.14f), neck + V(0, 0.42f, 0.32f), neck + V(0, 0.27f, 0.56f) }, t => Lerp(0.145f, 0.085f, t), 8, t => P.Mix(coat, P.Cream, t > 0.7f ? 0.5f : 0));
            d.Use(mane); k.Tube(new[] { neck + V(0, 0.60f, 0.20f), neck + V(0, 0.46f, 0.06f), neck + V(0, 0.22f, -0.05f), neck + V(0, 0.0f, -0.16f) }, t => 0.05f + 0.06f * Mathf.Sin(t * 3.1f), 5, null, 0.45f, Vector3.right);
            d.Use(coat); for (int s = -1; s <= 1; s += 2) using (k.At(neck + V(s * 0.075f, 0.60f, 0.17f), V(8, 0, -s * 12))) k.Turn(4, 0.042f, -0.03f, 0, 0.12f);
            d.Use(P.Black, 0, 0.6f); for (int s = -1; s <= 1; s += 2) k.Ball(neck + V(s * 0.115f, 0.43f, 0.33f), 0.024f, 5, 3);
            d.Use(P.LeatherDark); k.Box(neck + V(0, 0.315f, 0.47f), V(0.23f, 0.03f, 0.21f));
            d.Part(Tail, V(0, 1.12f, -0.66f)); d.Use(mane);
            k.Tube(new[] { V(0, 1.12f, -0.62f), V(0, 1.02f, -0.78f), V(0, 0.72f, -0.82f), V(0, 0.48f, -0.78f) }, t => 0.035f + 0.05f * Mathf.Sin(t * 2.9f), 5);
            // Blanket in the colour of the side, saddle.
            d.Part(Animal); d.Use(Color.white, Team);
            k.Sheet(8, 2, (u, v) => { float a = Lerp(-118, 118, 1 - u); return V(Mathf.Sin(a * Mathf.Deg2Rad) * 0.345f, 1.005f + Mathf.Cos(a * Mathf.Deg2Rad) * 0.335f, Lerp(-0.42f, 0.30f, 1 - v)); }, true, (u, v) => Color.white * (Mathf.Abs(u - 0.5f) > 0.44f ? 0.6f : 1));
            d.Use(P.LeatherDark); k.Box(V(0, 1.345f, -0.06f), V(0.28f, 0.10f, 0.42f), 0.04f);
            // The rider. His legs hang at the sides and do not walk.
            for (int s = -1; s <= 1; s += 2)
            {
                d.Part(s < 0 ? LegL : LegR, V(s * 0.12f, 1.35f, 0)); d.Use(P.Hex(0x5B4A44));
                k.Cylinder(V(s * 0.37f, 1.03f, 0.18f), V(s * 0.13f, 1.37f, -0.02f), 0.075f, 0.105f, 6);
                d.Use(P.LeatherDark); k.Cylinder(V(s * 0.39f, 0.70f, 0.08f), V(s * 0.37f, 1.05f, 0.18f), 0.065f, 0.082f, 6);
                k.Box(V(s * 0.39f, 0.66f, 0.13f), V(0.12f, 0.10f, 0.25f), 0.035f);
            }
            d.Torso(Color.white, Team, 0.20f);
            d.Arms(P.SteelDark, 0, P.Leather, 0, Color.white, Skin, 0.062f, 0.45f);
            d.Face(Color.white, Skin, 0.205f, false);
            // Helmet with a long plume.
            d.Use(P.Steel, 0, 0.8f);
            using (k.At(d.HeadMid + V(0, 0.0f, -0.012f), V(-7, 0, 0))) k.Turn(9, 0.228f, 0.03f, 0.25f, 0.04f, 0.245f, 0.08f, 0.19f, 0.18f, 0.05f, 0.28f, 0, 0.30f);
            d.Use(Color.white, Team);
            k.Tube(new[] { d.HeadMid + V(0, 0.27f, 0), d.HeadMid + V(0, 0.37f, -0.10f), d.HeadMid + V(0, 0.30f, -0.27f), d.HeadMid + V(0, 0.10f, -0.36f) }, t => 0.03f + 0.05f * Mathf.Sin(t * 2.6f), 5);
            Vector3 h = d.Hand(1);
            d.InHand(1); Pole(d, h, 0.55f, 1.20f, 0.021f, P.WoodLight);
            d.Use(P.Steel, 0, 0.85f); using (k.At(h + V(0, 1.18f, 0), V(0, 90, 0))) k.Plate(Kit.Pts(-0.05f, 0, 0, 0.26f, 0.05f, 0), 0.034f, 0.012f);
            d.Use(Color.white, Team); k.Sheet(3, 1, (u, v) => h + V(0.02f * Mathf.Sin(u * 5), 1.14f - (1 - v) * Lerp(0.22f, 0.05f, u), -0.02f - u * 0.34f));
            return d.Done(id);
        }

        /// Gift 5: a suit of plate with light inside.
        public static Model Avatar(string id)
        {
            var d = new Doll { Style = Sword, Size = 1.38f, ShoulderX = 0.30f, HipX = 0.13f }; var k = d.K;
            Color plate = P.Hex(0xE9E2D2), light = P.Hex(0xFFC45A);
            d.Legs(P.SteelDark, 0, plate, 0.105f, 0.8f);
            for (int s = -1; s <= 1; s += 2)
            {
                d.Part(s < 0 ? ShinL : ShinR, d.Knee(s), d.HipAt(s)); d.Use(P.Gold, 0, 0.8f);
                k.Ball(d.Knee(s) + V(0, 0, 0.075f), V(0.09f, 0.10f, 0.06f), 8, 5);
                d.Use(light, 0, 0, 1); k.Box(V(d.Knee(s).x, 0.24f, 0.118f), V(0.022f, 0.20f, 0.02f), 0.006f);
            }
            d.Torso(plate, 0, 0.27f, 0.92f, 0.85f);
            // Chest plate with a burning line, ribs of gold.
            d.Part(Body);
            d.Use(plate, 0, 0.85f); k.Ball(V(-0.115f, 1.05f, 0.105f), V(0.15f, 0.13f, 0.11f), 10, 6); k.Ball(V(0.115f, 1.05f, 0.105f), V(0.15f, 0.13f, 0.11f), 10, 6);
            d.Use(light, 0, 0, 1); k.Plate2(V(0, 1.03f, 0.205f), Kit.Pts(0, 0.10f, 0.035f, 0, 0, -0.17f, -0.035f, 0), 0.04f, 0.01f);
            d.Use(P.Gold, 0, 0.8f);
            using (k.At(V(0, 1.215f, 0), Quaternion.identity, V(1, 1, 0.72f))) k.Turn(14, 0.23f, -0.03f, 0.25f, 0, 0.21f, 0.06f, 0.16f, 0.07f);
            d.SkirtCloth(Color.white, Team, 0.36f, 0.235f, 0.32f, 14);
            d.Belt(P.GoldDark, 0.245f);
            for (int i = 0; i < 6; i++) using (k.At(Vector3.zero, V(0, i * 60 + 30, 0))) { d.Part(Skirt, V(0, d.Hip + 0.06f, 0)); d.Use(plate, 0, 0.8f); using (k.At(V(0, d.Hip - 0.04f, 0.225f), V(-14, 0, 0))) k.Box(default, V(0.15f, 0.20f, 0.035f), 0.015f, 0.8f); }
            d.Arms(P.SteelDark, 0, plate, 0, P.SteelDark, 0, 0.085f, 0.6f, 0.85f);
            d.Pads(plate, 0, 0.185f, 0.85f);
            for (int s = -1; s <= 1; s += 2)
            {
                d.Part(s < 0 ? ArmL : ArmR, d.Shoulder(s)); d.Use(P.Gold, 0, 0.8f);
                using (k.At(d.Shoulder(s) + V(s * 0.025f, 0, 0), V(0, 0, -s * 22)))
                {
                    k.Turn(12, 0.185f, -0.035f, 0.205f, -0.02f, 0.195f, 0.02f, 0.175f, 0.03f);
                    k.Tube(new[] { V(s * 0.06f, 0.14f, 0), V(s * 0.12f, 0.24f, -0.02f), V(s * 0.12f, 0.36f, -0.06f) }, t => 0.035f * (1.05f - t), 6);
                }
            }
            d.Cloak(Color.white, Team, 1.02f, 0.25f, 0.42f, 0.135f);
            // Helmet: no face, only light behind the slit. Two wings.
            d.Part(Head, V(0, d.NeckY, 0));
            d.Use(P.SteelDark, 0, 0.6f); k.Cylinder(V(0, d.NeckY - 0.05f, 0), V(0, d.NeckY + 0.08f, 0), 0.10f, 0.10f, 8);
            d.Use(plate, 0, 0.9f); Vector3 m = d.HeadMid;
            using (k.At(m, V(0, 0, 0), V(0.94f, 1, 1.02f))) k.Turn(14, 0.14f, -0.20f, 0.185f, -0.18f, 0.215f, -0.05f, 0.218f, 0.06f, 0.18f, 0.17f, 0.09f, 0.235f, 0, 0.25f);
            d.Use(light, 0, 0, 1); k.Box(m + V(0, 0.022f, 0.196f), V(0.26f, 0.042f, 0.07f), 0.012f); k.Box(m + V(0, -0.07f, 0.207f), V(0.03f, 0.15f, 0.045f), 0.01f);
            d.Use(P.Gold, 0, 0.8f);
            k.Tube(new[] { m + V(0, 0.09f, 0.225f), m + V(0, 0.21f, 0.15f), m + V(0, 0.27f, 0), m + V(0, 0.17f, -0.17f) }, t => 0.028f, 5);
            for (int s = -1; s <= 1; s += 2)
                for (int f = 0; f < 3; f++)
                    using (k.At(m + V(s * 0.20f, 0.06f + f * 0.02f, -0.02f - f * 0.02f), V(-28 - f * 20, s * 14, -s * (14 + f * 5)))) k.Turn(4, 0.012f, 0, 0.042f, 0.09f, 0.03f, 0.22f - f * 0.03f, 0, 0.33f - f * 0.05f);
            // Great sword with a burning middle.
            Vector3 h = d.Hand(1); d.InHand(1); Blade(d, h, 0.98f, 0.13f, P.White);
            d.Use(light, 0, 0, 1); k.Box(h + V(0, 0.52f, 0), V(0.044f, 0.66f, 0.024f), 0.006f);
            d.RoundShield(Color.white, Team, P.Gold, 0.34f);
            return d.Done(id);
        }

        static void Plate2(this Kit k, Vector3 at, Vector2[] outline, float thick, float bevel) { using (k.At(at)) k.Plate(outline, thick, bevel); }

        // ---- raiders from the north ----

        // Knee-high cave folk: big ears, lantern eyes, a pot as helmet. Drawn larger than knee-high so that a hand can see them.
        static void SkritBody(Doll d, Color skin, bool pot)
        {
            var k = d.K;
            d.Legs(skin, 0, P.Hex(0x4A4048), 0.06f);
            d.Torso(P.Hex(0x5E5360), 0, 0.19f, 1.2f);
            d.SkirtCloth(Color.white, Team, 0.18f, 0.20f, 0.25f, 9);
            d.Arms(skin, 0, skin, 0, skin, 0, 0.05f);
            d.Part(Head, V(0, d.NeckY, 0)); d.Use(skin);
            Vector3 m = d.HeadMid + V(0, 0.02f, 0.03f);
            k.Ball(m, V(0.27f, 0.225f, 0.235f), 10, 7);
            k.Ball(m + V(0, -0.075f, 0.14f), V(0.20f, 0.10f, 0.13f), 8, 4);
            for (int s = -1; s <= 1; s += 2)
            {
                d.Use(skin);
                using (k.At(m + V(s * 0.23f, 0.03f, -0.02f), V(0, 0, -s * 72))) k.Tube(new[] { V(0, 0, 0), V(0, 0.16f, -0.03f), V(s * -0.03f, 0.36f, -0.10f) }, t => 0.085f * (1.02f - t), 5, t => P.Mix(skin, P.EnemyDark, t * 0.6f), 0.4f, Vector3.forward);
                d.Use(P.Hex(0xFFD24A), 0, 0, 1); k.Ball(m + V(s * 0.105f, 0.035f, 0.195f), V(0.060f, 0.066f, 0.035f), 8, 4);
                d.Use(P.Black); k.Ball(m + V(s * 0.10f, 0.03f, 0.226f), V(0.018f, 0.036f, 0.012f), 5, 3);
                d.Use(P.Bone); using (k.At(m + V(s * 0.085f, -0.10f, 0.255f), V(-14, 0, 0))) k.Turn(4, 0.02f, 0, 0, 0.075f);
            }
            if (!pot) return;
            d.Use(P.Hex(0x4A4650), 0, 0.55f);
            using (k.At(m + V(0, 0.095f, -0.03f), V(-10, 0, 9)))
            {
                k.Turn(10, 0.262f, -0.01f, 0.275f, 0.015f, 0.262f, 0.04f, 0.25f, 0.06f, 0.255f, 0.16f, 0.20f, 0.225f, 0, 0.235f);
                k.Tube(new[] { V(-0.05f, 0.23f, 0), V(-0.03f, 0.29f, 0), V(0.03f, 0.29f, 0), V(0.05f, 0.23f, 0) }, t => 0.014f, 4);
            }
        }

        static Doll Small(int style) => new Doll { Style = style, Size = 0.74f, Hip = 0.46f, ShoulderY = 0.86f, NeckY = 0.90f, ShoulderX = 0.225f, HipX = 0.11f, Arm = 0.52f };
        static readonly Color SkritSkin = P.Hex(0x7E8F86);

        public static Model Skrit(string id)
        {
            var d = Small(Sword); var k = d.K;
            SkritBody(d, SkritSkin, true);
            Vector3 h = d.Hand(1); d.InHand(1);
            d.Use(P.WoodDark); k.Cylinder(h + V(0, -0.10f, 0), h + V(0, 0.16f, 0), 0.024f, 0.024f, 5);
            d.Use(P.SteelDark, 0, 0.6f); using (k.At(h, V(0, 90, 0))) k.Plate(Kit.Pts(-0.03f, 0.12f, -0.12f, 0.30f, -0.10f, 0.50f, -0.17f, 0.64f, 0.02f, 0.60f, 0.06f, 0.36f, 0.03f, 0.12f), 0.035f, 0.014f);
            // A lid as shield.
            d.RoundShield(P.WoodDark, 0, P.SteelDark, 0.21f);
            return d.Done(id);
        }

        public static Model Slinger(string id)
        {
            var d = Small(Sling); d.ShoulderX = 0.19f; d.Size = 0.80f; var k = d.K;
            SkritBody(d, P.Hex(0x93997A), false);
            // Headscarf instead of the pot, bag with stones.
            d.Part(Head, V(0, d.NeckY, 0)); d.Use(Color.white, Team); Vector3 m = d.HeadMid + V(0, 0.02f, 0.03f);
            using (k.At(m + V(0, 0.01f, -0.015f), V(-16, 0, 0))) k.Ball(default, V(0.285f, 0.245f, 0.25f), 10, 4, 0.52f, 1);
            k.Tube(new[] { m + V(0.03f, 0.06f, -0.24f), m + V(0.07f, -0.04f, -0.33f), m + V(0.05f, -0.18f, -0.36f) }, t => 0.04f, 4, null, 0.4f);
            d.Part(Body); d.Use(P.Leather); k.Ball(V(-0.20f, 0.50f, 0.03f), V(0.09f, 0.11f, 0.10f), 7, 5);
            d.Use(P.Rock); k.Lump(V(-0.20f, 0.60f, 0.04f), Vector3.one * 0.055f, 0, 0.2f, 1, true);
            Vector3 h = d.Hand(1); d.InHand(1);
            d.Use(P.Leather);
            k.Tube(0.012f, 4, h, h + V(0.03f, 0.25f, 0.02f), h + V(0.02f, 0.52f, 0)); k.Tube(0.012f, 4, h, h + V(-0.03f, 0.25f, -0.02f), h + V(-0.02f, 0.52f, 0));
            k.Ball(h + V(0, 0.55f, 0), V(0.075f, 0.05f, 0.06f), 6, 4);
            d.Use(P.Rock); k.Lump(h + V(0, 0.575f, 0), Vector3.one * 0.05f, 0, 0.2f, 2, true);
            return d.Done(id);
        }

        /// Broad, slate-grey, one broken horn, bone shoulder plate.
        public static Model Gorrak(string id)
        {
            var d = new Doll { Style = Heavy, Size = 1.12f, Hip = 0.66f, ShoulderY = 1.20f, NeckY = 1.18f, ShoulderX = 0.36f, HipX = 0.16f, Arm = 0.62f }; var k = d.K;
            Color skin = P.Hex(0x66707E);
            d.Legs(P.Hex(0x4B4148), 0, P.Hex(0x3C3038), 0.115f);
            d.Torso(skin, 0, 0.33f, 0.88f);
            d.Part(Body); d.Use(skin);
            k.Ball(V(0, 1.10f, -0.06f), V(0.35f, 0.21f, 0.24f), 10, 6);          // hunched back
            d.SkirtCloth(Color.white, Team, 0.32f, 0.29f, 0.35f, 10);
            d.Belt(P.Hex(0x2E2430), 0.305f);
            d.Arms(skin, 0, skin, 0, skin, 0, 0.105f);
            for (int s = -1; s <= 1; s += 2) { d.Part(s < 0 ? ForeL : ForeR, d.Elbow(s), d.Shoulder(s)); d.Use(P.Hex(0x3C3038)); k.Turn1(V(d.Shoulder(s).x, 0, 0), 7, 0.10f, d.Hand(s).y + 0.09f, 0.125f, d.Hand(s).y + 0.11f, 0.125f, d.Hand(s).y + 0.2f, 0.10f, d.Hand(s).y + 0.22f); }
            // Bone plate on the left shoulder with three spikes.
            d.Part(ArmL, d.Shoulder(-1)); d.Use(P.Bone, 0, 0.2f);
            using (k.At(d.Shoulder(-1) + V(-0.03f, 0.01f, 0), V(0, 0, 24)))
            {
                k.Ball(default, V(0.21f, 0.19f, 0.23f), 9, 4, 0.45f, 1);
                for (int i = -1; i <= 1; i++) using (k.At(V(-0.05f, 0.15f, i * 0.12f), V(i * 22, 0, 22))) k.Turn(5, 0.045f, 0, 0, 0.19f);
            }
            // Head: low, in front of the shoulders. Heavy jaw, tusks, one whole and one broken horn.
            Vector3 neck = V(0, d.NeckY, 0.10f), m = V(0, 1.33f, 0.20f);
            d.Part(Head, neck); d.Use(skin);
            k.Ball(m, V(0.20f, 0.20f, 0.20f), 10, 6);
            k.Box(m + V(0, -0.10f, 0.085f), V(0.32f, 0.17f, 0.23f), 0.06f, 0.85f);
            k.Box(m + V(0, 0.065f, 0.165f), V(0.30f, 0.065f, 0.09f), 0.025f);
            for (int s = -1; s <= 1; s += 2)
            {
                d.Use(P.Hex(0xE07BFF), 0, 0, 1); k.Ball(m + V(s * 0.078f, 0.018f, 0.182f), V(0.030f, 0.022f, 0.02f), 6, 3);
                d.Use(P.Bone); using (k.At(m + V(s * 0.105f, -0.065f, 0.20f), V(-10, 0, -s * 14))) k.Turn(5, 0.030f, 0, 0, 0.12f);
            }
            d.Use(P.Bone);
            k.Tube(new[] { m + V(0.14f, 0.12f, 0), m + V(0.30f, 0.17f, 0.02f), m + V(0.38f, 0.32f, 0.10f), m + V(0.34f, 0.45f, 0.20f) }, t => 0.068f * (1.04f - t), 6, t => P.Mix(P.Hex(0x6E5D55), P.Bone, t));
            k.Tube(new[] { m + V(-0.14f, 0.12f, 0), m + V(-0.27f, 0.16f, 0.02f) }, t => 0.068f * (1.04f - t * 0.25f), 6, t => P.Mix(P.Hex(0x6E5D55), P.Bone, t));
            // Axe of black stone on a thick shaft.
            Vector3 h = d.Hand(1); d.InHand(1); Pole(d, h, 0.30f, 0.72f, 0.034f, P.WoodDark);
            d.Use(P.Hex(0x4A4456), 0, 0.5f);
            using (k.At(h + V(0, 0.60f, 0), V(0, 90, 0))) k.Plate(Kit.Pts(0.03f, -0.10f, 0.03f, 0.10f, -0.10f, 0.12f, -0.27f, 0.23f, -0.33f, 0.02f, -0.27f, -0.20f, -0.10f, -0.09f), 0.085f, 0.035f);
            d.Use(P.Leather); k.Turn1(h, 6, 0.045f, 0.50f, 0.055f, 0.52f, 0.055f, 0.68f, 0.045f, 0.70f);
            return d.Done(id);
        }

        /// A Skrit on a low, six-legged moor beast.
        public static Model FangRider(string id)
        {
            var d = new Doll { Style = Spear + Rides, Hip = 1.08f, ShoulderY = 1.37f, NeckY = 1.40f, ShoulderX = 0.17f, Arm = 0.40f }; var k = d.K;
            Color hide = P.Hex(0x4C4A3C), belly = P.Hex(0x8B8464), moss = P.Hex(0x5E6B3A);
            d.Part(Animal); d.Use(hide);
            k.Tube(new[] { V(0, 0.66f, -0.90f), V(0, 0.74f, -0.60f), V(0, 0.76f, -0.10f), V(0, 0.78f, 0.35f), V(0, 0.76f, 0.62f) }, t => 0.17f + 0.17f * Mathf.Sin(Mathf.PI * (0.12f + t * 0.75f)), 9, t => hide, 0.9f);
            d.Use(moss); for (int i = 0; i < 5; i++) using (k.At(V(0, 1.02f - Mathf.Abs(i - 2.2f) * 0.035f, 0.42f - i * 0.29f), V(-34, 0, 0))) k.Turn(4, 0.075f, -0.05f, 0, 0.20f);
            for (int i = 0; i < 6; i++)
            {
                float side = i % 2 == 0 ? -1 : 1; Vector3 j = V(side * 0.22f, 0.66f, 0.48f - (i / 2) * 0.52f);
                d.Part(Paw + i, j); d.Use(hide);
                k.Tube(new[] { j + V(0, 0.06f, 0), j + V(side * 0.13f, -0.20f, 0.05f), j + V(side * 0.10f, -0.56f, 0) }, t => Lerp(0.125f, 0.065f, t), 6);
                k.Box(j + V(side * 0.10f, -0.61f, 0.05f), V(0.17f, 0.10f, 0.24f), 0.035f, 0.8f, 0.8f);
            }
            Vector3 n = V(0, 0.80f, 0.58f);
            d.Part(Neck, n); d.Use(hide);
            k.Tube(new[] { n + V(0, 0, -0.05f), n + V(0, 0.10f, 0.22f), n + V(0, 0.06f, 0.50f), n + V(0, -0.02f, 0.72f) }, t => Lerp(0.24f, 0.13f, t), 8, t => P.Mix(hide, belly, t > 0.8f ? 0.5f : 0), 0.8f);
            k.Box(n + V(0, -0.13f, 0.47f), V(0.27f, 0.09f, 0.46f), 0.035f, 1, 0.8f);
            for (int s = -1; s <= 1; s += 2)
            {
                d.Use(P.Bone); using (k.At(n + V(s * 0.115f, -0.03f, 0.68f), V(170, 0, s * 6))) k.Turn(5, 0.036f, 0, 0, 0.26f);
                using (k.At(n + V(s * 0.09f, -0.10f, 0.50f), V(-10, 0, 0))) k.Turn(4, 0.022f, 0, 0, 0.09f);
                d.Use(P.Hex(0xE07BFF), 0, 0, 1); k.Ball(n + V(s * 0.135f, 0.15f, 0.36f), V(0.026f, 0.030f, 0.036f), 6, 3);
            }
            d.Part(Tail, V(0, 0.70f, -0.90f)); d.Use(hide); k.Tube(new[] { V(0, 0.68f, -0.85f), V(0, 0.60f, -1.12f), V(0, 0.46f, -1.36f) }, t => 0.10f * (1.05f - t), 5);
            // Saddle cloth, then the small rider.
            d.Part(Animal); d.Use(Color.white, Team);
            k.Sheet(6, 1, (u, v) => { float a = Lerp(-100, 100, 1 - u); return V(Mathf.Sin(a * Mathf.Deg2Rad) * 0.36f, 0.77f + Mathf.Cos(a * Mathf.Deg2Rad) * 0.325f, Lerp(-0.30f, 0.26f, 1 - v)); });
            for (int s = -1; s <= 1; s += 2)
            {
                d.Part(s < 0 ? LegL : LegR, V(s * 0.10f, 1.10f, 0)); d.Use(SkritSkin);
                k.Tube(0.055f, 0.045f, 5, V(s * 0.08f, 1.12f, 0), V(s * 0.34f, 0.98f, 0.14f), V(s * 0.38f, 0.78f, 0.05f));
                k.Box(V(s * 0.38f, 0.75f, 0.09f), V(0.09f, 0.07f, 0.17f), 0.02f);
            }
            d.Torso(P.Hex(0x5E5360), 0, 0.165f, 1.1f);
            d.Arms(SkritSkin, 0, SkritSkin, 0, SkritSkin, 0, 0.045f);
            Vector3 m = V(0, 1.57f, 0.03f);
            d.Part(Head, V(0, d.NeckY, 0)); d.Use(SkritSkin); k.Ball(m, V(0.20f, 0.17f, 0.18f), 8, 5);
            for (int s = -1; s <= 1; s += 2)
            {
                d.Use(SkritSkin); using (k.At(m + V(s * 0.17f, 0.02f, -0.02f), V(0, 0, -s * 72))) k.Tube(new[] { V(0, 0, 0), V(0, 0.27f, -0.08f) }, t => 0.065f * (1.02f - t), 4, null, 0.4f, Vector3.forward);
                d.Use(P.Hex(0xFFD24A), 0, 0, 1); k.Ball(m + V(s * 0.08f, 0.02f, 0.15f), V(0.045f, 0.050f, 0.028f), 7, 3);
            }
            d.Use(P.Bone, 0, 0.2f); using (k.At(m + V(0, 0.05f, -0.02f), V(-10, 0, 0))) k.Turn(8, 0.205f, 0, 0.20f, 0.05f, 0.13f, 0.14f, 0, 0.17f);
            for (int s = -1; s <= 1; s += 2) k.Tube(new[] { m + V(s * 0.10f, 0.14f, 0), m + V(s * 0.20f, 0.26f, -0.02f), m + V(s * 0.17f, 0.38f, 0) }, t => 0.03f * (1.03f - t), 4);
            Vector3 h = d.Hand(1); d.InHand(1); Pole(d, h, 0.45f, 0.95f, 0.019f, P.WoodDark);
            d.Use(P.Bone); using (k.At(h + V(0, 0.92f, 0), V(0, 90, 0))) k.Plate(Kit.Pts(-0.05f, 0, 0, 0.30f, 0.05f, 0), 0.04f, 0.014f);
            return d.Done(id);
        }

        /// 4.5 m of moss and river stone, with a tree root in both hands.
        public static Model Troll(string id)
        {
            var d = new Doll { Style = Heavy, Size = 2.75f, Hip = 0.56f, ShoulderY = 1.16f, NeckY = 1.14f, ShoulderX = 0.44f, HipX = 0.20f, Arm = 0.78f }; var k = d.K;
            k.Grain = 3;
            Color stone = P.Hex(0x7E8582), dark = P.Hex(0x565E60), moss = P.Hex(0x5C8038), mossLight = P.Hex(0x84A548);
            void Stone(Vector3 at, Vector3 r, int seed, int detail = 1) { d.Use(seed % 3 == 0 ? dark : stone); k.Lump(at, r, detail, 0.24f, seed, true, 1.4f); }
            void Moss(Vector3 at, Vector3 r, int seed) { d.Use(seed % 2 == 0 ? moss : mossLight); k.Lump(at, r, 1, 0.32f, seed, false, 2.2f); }
            d.Part(Body);
            Stone(V(0, 0.80f, -0.02f), V(0.39f, 0.32f, 0.30f), 1, 1);
            Stone(V(0, 1.08f, -0.06f), V(0.47f, 0.27f, 0.33f), 4, 1);
            Stone(V(0, 0.62f, 0.02f), V(0.31f, 0.17f, 0.26f), 3);
            Moss(V(0, 1.23f, -0.15f), V(0.44f, 0.16f, 0.28f), 6); Moss(V(-0.17f, 0.93f, -0.24f), V(0.20f, 0.22f, 0.12f), 7);
            // Two small ferns on the back and a bird nest: he has been standing still for a long time.
            d.Use(mossLight); for (int i = 0; i < 5; i++) using (k.At(V(0.16f, 1.33f, -0.18f), V(0, i * 72, 0))) using (k.At(default, V(38, 0, 0))) k.Plate(Kit.Pts(-0.012f, 0, -0.045f, 0.10f, 0, 0.25f, 0.045f, 0.10f, 0.012f, 0), 0.012f, 0.004f);
            for (int s = -1; s <= 1; s += 2)
            {
                d.Part(s < 0 ? LegL : LegR, d.HipAt(s)); Stone(d.HipAt(s) + V(0, -0.10f, 0), V(0.175f, 0.20f, 0.18f), 10 + s);
                d.Part(s < 0 ? ShinL : ShinR, d.Knee(s), d.HipAt(s)); Stone(V(d.HipX * s, 0.13f, 0.02f), V(0.165f, 0.17f, 0.17f), 14 + s); Stone(V(d.HipX * s, 0.055f, 0.10f), V(0.17f, 0.075f, 0.20f), 18 + s, 0);
                d.Part(s < 0 ? ArmL : ArmR, d.Shoulder(s)); Stone(d.Shoulder(s) + V(s * 0.03f, -0.03f, 0), V(0.20f, 0.20f, 0.20f), 21 + s); Stone(d.Shoulder(s) + V(s * 0.02f, -0.24f, 0), V(0.13f, 0.19f, 0.14f), 25 + s, 0);
                Moss(d.Shoulder(s) + V(s * 0.04f, 0.10f, -0.02f), V(0.18f, 0.11f, 0.17f), 28 + s);
                d.Part(s < 0 ? ForeL : ForeR, d.Elbow(s), d.Shoulder(s)); Stone(d.Elbow(s) + V(s * 0.02f, -0.17f, 0), V(0.165f, 0.22f, 0.17f), 32 + s); Stone(d.Hand(s) + V(0, -0.01f, 0.03f), V(0.14f, 0.12f, 0.14f), 36 + s, 1);
            }
            Vector3 m = V(0, 1.20f, 0.28f);
            d.Part(Head, V(0, d.NeckY, 0.12f));
            Stone(m, V(0.20f, 0.20f, 0.19f), 40); Stone(m + V(0, -0.12f, 0.05f), V(0.21f, 0.11f, 0.19f), 42); Stone(m + V(0, 0.075f, 0.13f), V(0.19f, 0.055f, 0.09f), 43, 0); Stone(m + V(0, 0.0f, 0.20f), V(0.05f, 0.075f, 0.06f), 44, 0);
            Moss(m + V(0, 0.16f, -0.03f), V(0.19f, 0.10f, 0.18f), 45);
            for (int s = -1; s <= 1; s += 2)
            {
                d.Use(P.Hex(0xB9FF6A), 0, 0, 1); k.Ball(m + V(s * 0.085f, 0.022f, 0.175f), V(0.030f, 0.024f, 0.022f), 7, 4);
                d.Use(P.Bone); using (k.At(m + V(s * 0.10f, -0.075f, 0.215f), V(-6, 0, -s * 12))) k.Turn(5, 0.030f, 0, 0, 0.10f);
            }
            // Rope with a cloth of the raiders round the belly.
            d.Part(Skirt, V(0, 0.60f, 0)); d.Use(Color.white, Team);
            k.Sheet(4, 3, (u, v) => V(Lerp(0.15f, -0.15f, u) * Lerp(0.75f, 1, v), Lerp(0.24f, 0.58f, v), 0.275f + 0.02f * Mathf.Sin(u * 9)));
            // The root: thick, crooked, with broken roots at the end.
            Vector3 h = d.Hand(1); d.InHand(1);
            k.Tube(new[] { h + V(0, -0.20f, 0), h + V(0.01f, 0.10f, 0.01f), h + V(-0.02f, 0.40f, 0.03f), h + V(0.03f, 0.72f, 0), h + V(0, 0.95f, 0.02f) }, t => Lerp(0.045f, 0.12f, t), 8, t => P.Mix(P.WoodDark, P.Wood, t));
            for (int i = 0; i < 5; i++) { Vector3 o = Polar(i * 72 + 20, 1); d.Use(P.Wood); k.Tube(new[] { h + V(0, 0.86f, 0) + o * 0.05f, h + V(0, 0.98f + 0.03f * (i % 2), 0) + o * 0.17f, h + V(0, 1.02f + 0.07f * (i % 3), 0) + o * 0.27f }, t => 0.045f * (1.1f - t), 5); }
            return d.Done(id, 1);
        }

        /// Straw figure on a pole for the tutorial. Not animated, no team.
        public static Model Straw(string id)
        {
            var k = new Kit { Grain = 3 };
            k.Bend = p => Mathf.Max(0, p.y - 0.3f) * 0.05f;
            k.Use(P.Wood); k.Cylinder(V(0, 0, 0), V(0, 1.3f, 0), 0.045f, 0.04f, 6); k.Beam(V(-0.62f, 1.20f, 0), V(0.62f, 1.16f, 0), 0.06f, 0.06f, 0.015f);
            k.Use(P.Thatch);
            k.Turn(10, 0, 0.52f, 0.20f, 0.50f, 0.17f, 0.62f, 0.235f, 0.85f, 0.23f, 1.10f, 0.13f, 1.28f, 0, 1.30f);
            for (int s = -1; s <= 1; s += 2) { k.Cylinder(V(s * 0.18f, 1.17f, 0), V(s * 0.60f, 1.15f, 0), 0.10f, 0.12f, 7); for (int i = 0; i < 5; i++) using (k.At(V(s * 0.60f, 1.15f, 0), V(i * 72, 0, -s * 78))) k.Turn(3, 0.03f, 0, 0, 0.20f); }
            k.Use(P.EnemyDark); k.Turn(10, 0.215f, 0.79f, 0.25f, 0.80f, 0.25f, 0.88f, 0.225f, 0.90f);
            k.Use(P.Cream); k.Ball(V(0, 1.50f, 0), V(0.20f, 0.21f, 0.20f), 10, 7);
            k.Use(P.Black); for (int s = -1; s <= 1; s += 2) { using (k.At(V(s * 0.07f, 1.53f, 0.19f), V(0, 0, 45))) { k.Box(default, V(0.07f, 0.018f, 0.02f)); k.Box(default, V(0.018f, 0.07f, 0.02f)); } }
            k.Use(P.EnemyDark); using (k.At(V(0, 1.62f, 0), V(-6, 0, 8))) k.Turn(9, 0.19f, 0, 0.25f, 0.0f, 0.235f, 0.03f, 0.16f, 0.10f, 0.05f, 0.27f, 0, 0.30f);
            k.Darken();
            return new Model(id, k);
        }
    }
}
