// The people of the Hearthfolk and the raiders from the north. A unit is one mesh; CMUnitPose.hlsl turns its parts. The body kit is in UnitBody.cs,
// the other peoples are in UnitsLiraen.cs, UnitsDorrim.cs and UnitsGorrak.cs. The first versions are kept in First/FirstUnits.cs.
using UnityEngine;
using static CM.Art.Num;

namespace CM.Art
{
    internal static partial class Units
    {
        // More parts of CMUnitPose.hlsl: a wheel turns while the unit moves, an arm of a machine throws, a log goes back and forth.
        const int Wheel = 24, Throw = 25, Ram = 26;
        const int Machine = 6;

        // ---- the Hearthfolk ----

        public static Model Villager(string id, bool child = false)
        {
            var d = new Doll { Style = WorkTool };
            if (child) { d.Size = 0.62f; d.Hip = 0.60f; d.ShoulderY = 0.98f; d.NeckY = 1.04f; d.ShoulderX = 0.20f; d.Arm = 0.42f; d.HipX = 0.09f; }
            var k = d.K; Color linen = P.Hex(0xE2CFA6);
            d.Legs(P.Hex(0x6E5A48), 0, P.Leather, 0.078f);
            d.Torso(linen, 0, child ? 0.18f : 0.205f, 1.08f, 0, true, Matter.Cloth);
            d.SkirtCloth(Color.white, Team, child ? 0.20f : 0.27f, child ? 0.175f : 0.215f, child ? 0.24f : 0.29f, 9, P.Hex(0xE2CFA6));
            d.Belt(P.LeatherDark, child ? 0.185f : 0.22f, !child);
            // Bib of the apron with two straps, and a neckerchief in the colour of the side.
            d.Part(Body); d.Use(Color.white, Team); float y = d.Hip + 0.25f, w = child ? 0.10f : 0.115f, z = child ? 0.145f : 0.162f, back = child ? -0.13f : -0.155f;
            k.Sheet(8, 6, (u, v) => { float x = Lerp(-1, 1, u) * w * (1.06f - 0.22f * v); return V(x, d.Hip + 0.08f + v * 0.27f, z + 0.014f * Mathf.Sin(v * 3.1f) + 0.006f * Mathf.Sin(u * 14) * (1 - v) - x * x * 1.6f); });
            d.Use(P.Leather); for (int s = -1; s <= 1; s += 2) k.Tube(new[] { V(s * w * 0.76f, d.Hip + 0.33f, z - 0.005f), V(s * w * 0.95f, d.ShoulderY + 0.03f, 0.085f), V(s * w * 0.95f, d.ShoulderY + 0.075f, 0), V(s * w * 0.7f, d.ShoulderY + 0.01f, back * 0.72f), V(-s * w * 0.3f, y, back) }, t => 0.018f, 6, null, 0.45f);
            d.Arms(linen, 0, linen, 0, Color.white, Skin, 0.062f); for (int s = -1; s <= 1; s += 2) { d.Part(s < 0 ? ForeL : ForeR, d.Elbow(s), d.Shoulder(s)); }
            d.Face(Color.white, Skin, child ? 0.222f : 0.215f, true, 0, 0, child ? P.Hex(0x3E5C38) : (Color?)null, child ? 0.7f : 1.1f); d.Brows(-6);
            if (child)
            {
                d.HairCap(0.240f, 0.36f);
                d.Part(Head, V(0, d.NeckY, 0)); d.UseHair(); for (int i = 0; i < 3; i++) k.Tube(new[] { d.HeadMid + V(-0.02f + i * 0.02f, 0.21f, -0.03f), d.HeadMid + V(-0.04f + i * 0.04f, 0.29f, -0.04f), d.HeadMid + V(-0.09f + i * 0.085f, 0.33f + (i == 1 ? 0.03f : 0), -0.02f) }, t => 0.026f * (1.05f - t), 6);
                return d.Done(id);
            }
            d.HairCap(0.228f, 0.37f);
            // Straw hat with a band in the colour of the side; single straws stand off the rim.
            using (k.At(d.HeadMid + V(0, 0.095f, -0.015f), V(-9, 0, 3)))
            {
                d.Use(P.Thatch); k.Turn(22, 0.20f, -0.012f, 0.30f, -0.036f, 0.372f, -0.050f, 0.385f, -0.036f, 0.30f, -0.008f, 0.222f, 0.022f, 0.205f, 0.060f, 0.188f, 0.125f, 0.140f, 0.165f, 0.07f, 0.183f, 0, 0.186f);
                for (int i = 0; i < 14; i++) using (k.At(Polar(i * 25.7f + Hash(i, 3) * 14, 0.37f, -0.043f), V(0, i * 25.7f, 0))) using (k.At(default, V(96 + Hash(i, 4) * 22, 0, Hash(i, 5) * 50 - 25))) k.Turn(3, 0.009f, 0, 0, 0.045f + 0.03f * Hash(i, 6));
                d.Use(Color.white, Team); k.Turn(18, 0.214f, 0.028f, 0.224f, 0.034f, 0.216f, 0.074f, 0.202f, 0.080f); k.Box(V(0.20f, 0.052f, 0.06f), V(0.03f, 0.05f, 0.07f), 0.012f);
            }
            // Tool: axe on one side, pick on the other.
            Vector3 h = d.Hand(1); d.InHand(1); Pole(d, h, 0.18f, 0.62f, 0.022f, P.WoodLight, false);
            d.Use(P.LeatherDark); for (int i = 0; i < 3; i++) k.Turn1(h + V(0, 0.44f + i * 0.026f, 0), 8, 0.021f, 0, 0.030f, 0.008f, 0.021f, 0.018f);
            d.Use(P.Steel, 0, 0.7f);
            using (k.At(h + V(0, 0.55f, 0), V(0, 90, 0)))
            {
                k.Plate(Kit.Pts(-0.03f, -0.045f, -0.03f, 0.05f, -0.09f, 0.065f, -0.165f, 0.125f, -0.195f, 0.06f, -0.200f, -0.01f, -0.185f, -0.08f, -0.150f, -0.125f, -0.09f, -0.055f), 0.048f, 0.019f, q => P.Mul(P.Steel, q.x < -0.16f ? 1.35f : 0.85f));
                k.Tube(new[] { V(0.02f, 0.005f, 0), V(0.11f, 0.012f, 0), V(0.215f, -0.035f, 0) }, t => 0.030f * (1.05f - t * 0.9f), 7); k.Box(V(0, 0.002f, 0), V(0.075f, 0.095f, 0.062f), 0.018f);
            }
            // The load: sack and logs, seen only while carrying.
            Vector3 load = V(0, d.ShoulderY - 0.16f, 0.42f); d.Part(Bundle, load);
            d.Use(P.Cream); k.Lump(load + V(0.0f, 0.0f, 0.02f), V(0.17f, 0.18f, 0.15f), 2, 0.12f, 4); k.Turn1(load + V(0, 0.15f, 0.02f), 9, 0.05f, 0, 0.040f, 0.03f, 0.085f, 0.075f, 0.03f, 0.06f); d.Use(P.Leather); k.Turn1(load + V(0, 0.17f, 0.02f), 9, 0.04f, 0, 0.056f, 0.01f, 0.04f, 0.022f);
            for (int i = 0; i < 3; i++) { Vector3 a = load + V(-0.27f, 0.13f + (i == 1 ? 0.08f : 0), -0.03f + i * 0.055f), b = a + V(0.54f, 0.02f, 0); d.Use(P.Wood); k.As(Matter.Bark); k.Cylinder(a, b, 0.046f, 0.044f, 9, 0.010f); d.Use(P.WoodLight); k.Cylinder(a - V(0.004f, 0, 0), a, 0.034f, 0.034f, 9); k.Cylinder(b, b + V(0.004f, 0, 0), 0.034f, 0.034f, 9); }
            return d.Done(id);
        }

        static void SoldierBase(Doll d, bool mail, float ears = -1)
        {
            d.Legs(P.Hex(0x5B4A44), 0, P.LeatherDark);
            d.Torso(Color.white, Team, 0.22f);
            if (mail) { d.SkirtCloth(P.SteelDark, 0, 0.21f, 0.212f, 0.255f, 12); }
            d.SkirtCloth(Color.white, Team, mail ? 0.30f : 0.30f, mail ? 0.216f : 0.21f, 0.285f, 10, Color.white, Trim, 0.25f);
            d.Belt(P.LeatherDark, 0.222f, true);
            Color arm = mail ? P.SteelDark : P.Cream;
            d.Arms(arm, 0, mail ? P.Steel : P.Leather, 0, Color.white, Skin, 0.07f, mail ? 0.45f : 0, mail ? 0.6f : 0);
            // Collar and a strap over the chest.
            d.Part(Body); d.Use(mail ? P.SteelDark : P.Leather, 0, mail ? 0.5f : 0); using (d.K.At(V(0, d.NeckY - 0.075f, 0), Quaternion.identity, V(1, 1, 0.84f))) d.K.Turn(16, 0.20f, -0.045f, 0.205f, -0.02f, 0.150f, 0.030f, 0.118f, 0.062f, 0.100f, 0.064f);
            d.Use(P.Leather); d.K.Tube(new[] { V(-0.150f, 1.235f, 0.045f), V(-0.090f, 1.13f, 0.155f), V(0.02f, 0.98f, 0.178f), V(0.140f, 0.83f, 0.130f) }, t => 0.024f, 6, null, 0.40f, Vector3.forward);
            d.Face(Color.white, Skin, 0.215f, true, ears); d.Brows(10);
        }

        public static Model Swordsman(string id)
        {
            var d = new Doll { Style = Sword }; var k = d.K;
            SoldierBase(d, true); d.Pads(P.Steel, 0, 0.125f, 0.7f, P.Gold); Helmet(d, P.Steel, 0.8f, Color.white, Trim);
            for (int s = -1; s <= 1; s += 2) { d.Part(s < 0 ? ShinL : ShinR, d.Knee(s), d.HipAt(s)); d.Use(P.Steel, 0, 0.7f); k.Ball(d.Knee(s) + V(0, -0.015f, 0.055f), V(0.070f, 0.075f, 0.050f), 10, 6); using (k.At(V(d.Knee(s).x, 0.235f, 0.062f), V(-3, 0, 0))) k.Plate(Kit.Pts(-0.055f, 0.09f, -0.05f, -0.04f, 0, -0.10f, 0.05f, -0.04f, 0.055f, 0.09f), 0.035f, 0.014f); }
            d.InHand(1); Blade(d, d.Hand(1), 0.68f, 0.088f, P.Steel); d.RoundShield(Color.white, Team, P.Steel);
            return d.Done(id);
        }

        public static Model Spearman(string id)
        {
            var d = new Doll { Style = Spear }; var k = d.K;
            SoldierBase(d, false, 0); d.HairCap(0.228f, 0.38f);
            // Padded coat: lines of stitches, small shoulder pieces of leather.
            d.Pads(P.Leather, 0, 0.108f, 0, P.LeatherDark);
            // Broad kettle hat.
            d.Part(Head, V(0, d.NeckY, 0));
            using (k.At(d.HeadMid + V(0, 0.07f, -0.01f), V(-6, 0, 0)))
            {
                d.Use(P.Steel, 0, 0.75f); k.Turn(22, 0.215f, 0.0f, 0.29f, -0.028f, 0.340f, -0.045f, 0.350f, -0.030f, 0.29f, -0.004f, 0.232f, 0.030f, 0.226f, 0.075f, 0.196f, 0.140f, 0.130f, 0.190f, 0.06f, 0.212f, 0, 0.218f);
                d.Use(Color.white, Trim, 0.5f); k.Turn(20, 0.226f, 0.034f, 0.240f, 0.040f, 0.236f, 0.062f, 0.222f, 0.068f); d.Use(P.Steel, 0, 0.75f); k.Tube(new[] { V(0, 0.07f, 0.230f), V(0, 0.16f, 0.170f), V(0, 0.225f, 0), V(0, 0.16f, -0.170f), V(0, 0.07f, -0.230f) }, t => 0.014f, 6);
            }
            d.Use(P.LeatherDark); for (int s = -1; s <= 1; s += 2) k.Tube(new[] { d.HeadMid + V(s * 0.205f, 0.06f, 0.03f), d.HeadMid + V(s * 0.165f, -0.10f, 0.06f), d.HeadMid + V(s * 0.03f, -0.205f, 0.105f) }, t => 0.012f, 5, null, 0.6f);
            Vector3 h = d.Hand(1); d.InHand(1); Pole(d, h, 0.70f, 1.18f, 0.022f, P.WoodLight); d.Use(P.SteelDark, 0, 0.6f); k.Turn1(h + V(0, -0.74f, 0), 8, 0, -0.03f, 0.018f, 0.02f, 0.026f, 0.07f, 0.020f, 0.08f);
            Point(d, h + V(0, 1.15f, 0), 0.34f, 0.15f, P.Steel); Pennon(d, h + V(0, 1.06f, 0), 0.34f, 0.22f);
            // Long shield with a boss, a rim of iron and the stripe of the side.
            d.InHand(-1);
            using (k.At(d.Hand(-1) + V(-0.085f, 0.02f, 0.02f), V(0, 90, 0)))
            {
                Vector2[] kite = Kit.Pts(-0.13f, 0.345f, 0, 0.365f, 0.13f, 0.345f, 0.205f, 0.27f, 0.215f, 0.10f, 0.185f, -0.10f, 0.11f, -0.29f, 0, -0.43f, -0.11f, -0.29f, -0.185f, -0.10f, -0.215f, 0.10f, -0.205f, 0.27f), inner = System.Array.ConvertAll(kite, q => new Vector2(q.x * 0.88f, q.y * 0.91f));
                d.Use(P.SteelDark, 0, 0.6f); k.Plate(kite, 0.036f, 0.014f); d.Use(Color.white, Team); k.As(Matter.Wood); k.Plate(inner, 0.058f, 0.012f);
                d.Use(Color.white, Trim, 0.4f); k.Plate(Kit.Pts(-0.028f, 0.30f, 0.028f, 0.30f, 0.028f, -0.33f, 0, -0.37f, -0.028f, -0.33f), 0.070f, 0.010f); k.Plate(Kit.Pts(-0.17f, 0.115f, 0.17f, 0.115f, 0.165f, 0.055f, -0.165f, 0.055f), 0.070f, 0.010f);
                using (k.At(V(0, 0.085f, -0.030f), V(-90, 0, 0))) k.Turn(14, 0.078f, 0, 0.074f, 0.022f, 0.045f, 0.045f, 0, 0.055f);
            }
            return d.Done(id);
        }

        public static Model Archer(string id)
        {
            var d = new Doll { Style = Bow }; var k = d.K; Color green = P.Hex(0x6B7A3E);
            d.Legs(P.Hex(0x5A5238), 0, P.Leather, 0.075f); d.Torso(green, 0, 0.20f, 1, 0, true, Matter.Cloth); d.SkirtCloth(green, 0, 0.26f, 0.20f, 0.265f, 9, P.LeatherDark); d.Belt(P.LeatherDark, 0.208f, true);
            d.Arms(green, 0, P.Leather, 0, Color.white, Skin, 0.062f); d.Face(Color.white, Skin, 0.215f, true, -1, 0, P.Hex(0x3E6A3A)); d.Brows(0); d.HairCap(0.224f, 0.33f);
            // Hood in the colour of the side, with a tip that hangs back, and a collar with a jagged edge.
            d.Part(Head, V(0, d.NeckY, 0)); d.Use(Color.white, Team); Vector3 m = d.HeadMid; Color paint = Color.white;
            d.Mold(w =>
            {
                Vector3 p = w - m; float s = Sdf.Egg(p, V(0, 0.03f, -0.03f), V(0.238f, 0.245f, 0.245f)); s = Sdf.Join(s, Sdf.Rod(p, V(0, 0.16f, -0.13f), V(0.02f, 0.13f, -0.37f), 0.12f, 0.022f), 0.08f); s = Sdf.Join(s, Sdf.Egg(p, V(0, -0.20f, -0.02f), V(0.185f, 0.10f, 0.165f)), 0.08f);
                s = Sdf.Cut(s, Sdf.Egg(p, V(0, -0.035f, 0.185f), V(0.150f, 0.205f, 0.180f)), 0.02f); s = Sdf.Cut(s, Sdf.Egg(p, V(0, -0.04f, 0.0f), V(0.185f, 0.21f, 0.19f)), 0.01f); return s + 0.004f * Mathf.Sin(p.y * 40 + p.z * 26);
            }, m + V(-0.28f, -0.32f, -0.42f), m + V(0.28f, 0.31f, 0.25f), 0.025f);
            d.Part(Body); d.Use(Color.white, Team); using (k.At(V(0, 0, 0), Quaternion.identity, V(1, 1, 0.86f))) k.Sheet(40, 3, (u, v) => { float jag = v < 0.01f ? 0.045f * Mathf.Abs(Mathf.Sin(u * 11 * Mathf.PI)) : 0, r = Lerp(0.305f, 0.135f, Mathf.Pow(v, 0.75f)) * (1 + 0.03f * Mathf.Sin(u * 44)); return Polar(-u * 360, r, Lerp(1.075f + jag, 1.315f, v)); });
            d.Use(P.Gold, 0, 0.6f); k.Ball(V(0, 1.245f, 0.185f), V(0.030f, 0.030f, 0.016f), 10, 5);
            d.Cloak(Color.white, Team, 0.52f, 0.17f, 0.25f, 0, false);
            // Bow with a grip and curled ends, string and one arrow in the left hand; quiver on the back.
            Vector3 h = d.Hand(-1); d.InHand(-1); d.Use(P.Wood); var arc = new Vector3[13]; for (int i = 0; i < 13; i++) { float t = i / 6f - 1, end = Mathf.Max(0, Mathf.Abs(t) - 0.8f) * 0.55f; arc[i] = h + V(0, t * 0.62f, 0.07f - 0.24f * t * t + end); }
            k.Tube(arc, t => 0.012f + 0.016f * Mathf.Sin(t * Mathf.PI), 8, null, 1, Vector3.right); d.Use(P.LeatherDark); k.Tube(0.034f, 8, h + V(0, -0.06f, 0.068f), h + V(0, 0.06f, 0.068f));
            d.Use(P.Cream); k.As(Matter.None); k.Box(h + V(0, 0, -0.150f), V(0.007f, 1.18f, 0.007f));
            d.Part(Body);
            using (k.At(V(0.09f, 1.08f, -0.225f), V(-12, 0, -24)))
            {
                d.Use(P.Leather); k.Turn(12, 0, -0.25f, 0.058f, -0.245f, 0.066f, -0.10f, 0.080f, 0.16f, 0.060f, 0.16f); d.Use(P.LeatherDark); k.Turn(12, 0.076f, 0.12f, 0.090f, 0.125f, 0.092f, 0.165f, 0.078f, 0.17f); k.Turn(12, 0.060f, -0.20f, 0.072f, -0.195f, 0.074f, -0.17f, 0.062f, -0.165f);
                for (int i = 0; i < 5; i++) { Vector3 a = Polar(i * 72, 0.036f, 0.18f); d.Use(P.WoodLight); k.Cylinder(a, a + V(0, 0.09f, 0), 0.007f, 0.007f, 5); d.Use(i % 2 == 0 ? P.White : P.Red); for (int q = 0; q < 3; q++) using (k.At(a + V(0, 0.05f, 0), V(0, q * 120, 0))) k.Plate(Kit.Pts(0.004f, 0, 0.026f, 0.02f, 0.026f, 0.07f, 0.004f, 0.085f), 0.006f); }
            }
            d.Use(P.LeatherDark); k.Tube(new[] { V(0.16f, 1.235f, 0.03f), V(0.09f, 1.13f, 0.150f), V(-0.03f, 0.98f, 0.165f), V(-0.14f, 0.84f, 0.115f) }, t => 0.020f, 6, null, 0.4f, Vector3.forward);
            return d.Done(id);
        }

        // ---- horses and what is like them ----

        static readonly Vector3 HorseNeck = V(0, 1.16f, 0.50f);

        /// Horse, stag: four legs with hooves, neck and head, mane and tail. slim: 0 heavy horse, 1 stag.
        static void Steed(Doll d, Color coat, Color mane, Color sock, float slim = 0)
        {
            var k = d.K; float w = 1 - 0.20f * slim; Color belly = P.Mix(coat, P.Cream, 0.30f + 0.3f * slim);
            d.Part(Animal); d.Use(coat); k.As(Matter.Fur);
            d.Mold(p =>
            {
                float s = Sdf.Egg(p, V(0, 1.03f + 0.03f * slim, -0.02f), V(0.292f * w, 0.285f * w, 0.56f)); s = Sdf.Join(s, Sdf.Egg(p, V(0, 1.05f, 0.42f), V(0.262f * w, 0.305f * w, 0.262f)), 0.10f); s = Sdf.Join(s, Sdf.Egg(p, V(0, 1.075f, -0.46f), V(0.300f * w, 0.290f * w, 0.285f)), 0.10f);
                return Sdf.Join(s, Sdf.Rod(p, V(0, 1.12f, 0.42f), V(0, 1.30f, 0.56f), 0.20f * w, 0.17f * w), 0.08f);
            }, V(-0.36f, 0.66f, -0.80f), V(0.36f, 1.48f, 0.76f), 0.042f, (p, n) => P.Mix(coat, belly, Mathf.Clamp01(-n.y * 1.2f - 0.1f)));
            for (int i = 0; i < 4; i++)
            {
                int leg = i < 2 ? i : i + 2; float s = i % 2 == 0 ? -1 : 1; bool hind = i >= 2; Vector3 j = V(s * (hind ? 0.18f : 0.17f) * w, hind ? 0.94f : 0.92f, hind ? -0.45f : 0.42f); float t = 1 - 0.28f * slim;
                Vector3 knee = V(j.x, hind ? 0.50f : 0.50f, j.z + (hind ? -0.085f : 0.025f)), foot = V(j.x, 0.13f, j.z + (hind ? -0.03f : 0.0f));
                d.Part(Paw + leg, j); d.Use(coat); k.As(Matter.Fur);
                d.Mold(p =>
                {
                    float a = Sdf.Join(Sdf.Rod(p, j + V(0, hind ? 0.02f : 0.04f, 0), knee, (hind ? 0.150f : 0.122f) * w, 0.064f * t), Sdf.Rod(p, knee, foot, 0.058f * t, 0.048f * t), 0.03f);
                    a = Sdf.Join(a, Sdf.Ball(p, knee, 0.068f * t), 0.02f); return Sdf.Join(a, Sdf.Rod(p, foot, V(foot.x, 0.09f, foot.z + 0.03f), 0.058f * t, 0.062f * t), 0.02f);
                }, V(j.x - 0.19f, 0.03f, j.z - 0.24f), V(j.x + 0.19f, 1.14f, j.z + 0.20f), 0.033f, (p, n) => P.Mix(coat, sock, Mathf.Clamp01((0.30f - p.y) * 7)));
                d.Use(P.Hex(0x3A2E28), 0, 0.15f); k.As(Matter.Paint); k.Turn1(V(foot.x, 0, foot.z + 0.045f), 12, 0, 0, 0.086f * t, 0, 0.082f * t, 0.05f, 0.064f * t, 0.09f, 0.05f, 0.095f);
                if (slim < 0.5f) { d.Use(sock); k.As(Matter.Fur); for (int q = 0; q < 7; q++) using (k.At(V(foot.x, 0.165f, foot.z + 0.01f), V(0, q * 51, 0))) using (k.At(V(0, 0, 0.045f), V(158, 0, 0))) k.Turn(4, 0.030f, 0, 0.022f, 0.05f, 0, 0.12f); }
            }
            Vector3 neck = HorseNeck; d.Part(Neck, neck); d.Use(coat); k.As(Matter.Fur);
            d.Mold(w0 =>
            {
                Vector3 p = w0 - neck; p.x /= 0.88f; float s = Sdf.Rod(p, V(0, -0.10f, -0.08f), V(0, 0.44f, 0.20f), 0.205f * w, 0.112f * w); s = Sdf.Join(s, Sdf.Rod(p, V(0, 0.47f, 0.20f), V(0, 0.27f, 0.53f), 0.116f, 0.066f), 0.05f);
                s = Sdf.Join(s, Sdf.Ball(p, V(0, 0.385f, 0.245f), 0.115f), 0.04f); s = Sdf.Join(s, Sdf.Ball(p, V(0, 0.250f, 0.565f), 0.070f), 0.03f); float ax = Mathf.Abs(p.x); s = Sdf.Join(s, Sdf.Ball(V(ax, p.y, p.z), V(0.040f, 0.272f, 0.598f), 0.027f), 0.02f);
                s = Sdf.Join(s, Sdf.Ball(V(ax, p.y, p.z), V(0.080f, 0.462f, 0.315f), 0.040f), 0.025f); return Sdf.Cut(s, Sdf.Rod(V(ax, p.y, p.z), V(0, 0.205f, 0.600f), V(0.062f, 0.225f, 0.520f), 0.007f, 0.005f), 0.010f) * 0.9f;
            }, neck + V(-0.22f, -0.32f, -0.28f), neck + V(0.22f, 0.64f, 0.68f), 0.032f, (p, n) => P.Mix(coat, P.Mix(P.Cream, P.Hex(0x6E5048), 0.45f), Mathf.Clamp01((p.z - neck.z - 0.50f) * 9)));
            for (int s = -1; s <= 1; s += 2)
            {
                d.Use(coat); k.As(Matter.Fur); using (k.At(neck + V(s * 0.072f, 0.575f, 0.17f), V(10, s * 20, -s * (14 + 30 * slim)))) k.Plate(Kit.Pts(-0.036f, -0.03f, -0.046f, 0.05f, 0, 0.15f + 0.04f * slim, 0.046f, 0.05f, 0.036f, -0.03f), 0.045f, 0.020f);
                k.Keep = 6; d.Use(P.Hex(0x1E1410), 0, 0.6f); k.As(Matter.None); k.Ball(neck + V(s * 0.108f, 0.462f, 0.335f), 0.026f, 9, 6); d.Use(Color.white, 0, 0, 0.8f); k.Ball(neck + V(s * 0.128f, 0.474f, 0.345f), 0.006f, 5, 3); k.Keep = 1; d.Use(P.Hex(0x2A1A18)); k.Ball(neck + V(s * 0.052f, 0.276f, 0.618f), V(0.012f, 0.016f, 0.012f), 6, 4);
            }
            if (slim > 0.5f) { d.Part(Tail, V(0, 1.16f, -0.72f)); d.Use(P.Mix(coat, P.Cream, 0.7f)); k.As(Matter.Fur); k.Ball(V(0, 1.10f, -0.76f), V(0.055f, 0.12f, 0.055f), 9, 6); return; }
            // Mane of single locks that fall to one side, forelock, tail.
            d.Use(mane); k.As(Matter.Fur);
            for (int i = 0; i < 10; i++) { float t = i / 9f; Vector3 a = neck + Vector3.Lerp(V(0, 0.585f, 0.13f), V(0, 0.10f, -0.20f), t); k.Tube(new[] { a, a + V(0.075f, 0.005f, -0.015f), a + V(0.145f, -0.10f, 0.01f), a + V(0.150f, -0.23f - 0.05f * Hash(i, 2), 0.03f * Hash(i, 3)) }, q => 0.046f * (1.08f - q * q), 6, q => P.Mul(mane, 0.85f + 0.4f * Hash(i, 7)), 0.55f, Vector3.forward); }
            k.Tube(new[] { neck + V(0, 0.60f, 0.16f), neck + V(0.02f, 0.59f, 0.29f), neck + V(0.01f, 0.48f, 0.375f) }, t => 0.044f * (1.06f - t), 6, null, 0.6f);
            d.Part(Tail, V(0, 1.18f, -0.70f)); d.Use(mane); k.As(Matter.Fur);
            for (int i = 0; i < 5; i++) { float o = (i - 2) * 0.032f; k.Tube(new[] { V(o * 0.3f, 1.18f, -0.70f), V(o * 0.8f, 1.13f, -0.84f), V(o * 1.4f, 0.86f, -0.90f - 0.02f * (i % 2)), V(o * 1.7f, 0.50f + 0.05f * Hash(i, 4), -0.84f + 0.03f * (i % 2)) }, t => 0.030f + 0.034f * Mathf.Sin(t * 2.7f) - 0.024f * t, 6, t => P.Mul(mane, 0.85f + 0.35f * Hash(i, 8))); }
        }

        static void Bridle(Doll d, Color leather)
        {
            var k = d.K; Vector3 n = HorseNeck; d.Part(Neck, n); d.Use(leather);
            void Strap(Vector3 a, Vector3 b, Vector3 c, float r = 0.011f) { k.Tube(new[] { a, Vector3.Lerp(a, b, 0.5f) + (b - Vector3.Lerp(a, c, 0.5f)) * 0.25f, b, Vector3.Lerp(b, c, 0.5f) + (b - Vector3.Lerp(a, c, 0.5f)) * 0.25f, c }, t => r, 6, null, 0.6f); }
            for (int s = -1; s <= 1; s += 2) { Strap(n + V(0, 0.415f, 0.478f), n + V(s * 0.085f, 0.335f, 0.455f), n + V(0, 0.215f, 0.44f)); Strap(n + V(s * 0.084f, 0.330f, 0.455f), n + V(s * 0.115f, 0.42f, 0.235f), n + V(0, 0.580f, 0.15f)); k.Tube(new[] { n + V(s * 0.082f, 0.270f, 0.48f), n + V(s * 0.17f, 0.16f, 0.20f), n + V(s * 0.12f, 0.20f, -0.20f), n + V(0.10f, 0.27f, -0.33f) }, t => 0.009f, 5); }
            d.Use(P.Gold, 0, 0.6f); for (int s = -1; s <= 1; s += 2) k.Ball(n + V(s * 0.090f, 0.325f, 0.458f), 0.018f, 8, 5);
        }

        /// The blanket under the saddle, in the colour of the side, with a golden edge, and the saddle.
        static void Saddle(Doll d, float w = 1, float y = 0, bool longCloth = false)
        {
            var k = d.K; d.Part(Animal); float reach = longCloth ? 128 : 112;
            for (int pass = 0; pass < 2; pass++)
            {
                if (pass == 0) d.Use(Color.white, Team); else d.Use(Color.white, Trim, 0.35f); float more = pass * 0.007f, span = pass == 0 ? 1 : 1;
                Vector3 F(float u, float v) { float a = Lerp(-reach, reach, 1 - u) * span * Mathf.Deg2Rad, low = Mathf.Max(0, Mathf.Abs(a) - 1.45f); return V(Mathf.Sin(a) * (0.325f + more) * w + Mathf.Sign(a) * low * 0.03f, 1.015f + y + Mathf.Cos(a) * (0.325f + more) - low * (longCloth ? 0.30f : 0.08f), Lerp(-0.46f, 0.26f, 1 - v) + 0.012f * Mathf.Sin(u * 30) * low); }
                if (pass == 0) k.Sheet(20, 6, F); else { k.Sheet(20, 1, (u, v) => F(u, v * 0.08f), false); k.Sheet(20, 1, (u, v) => F(u, 0.92f + v * 0.08f), false); k.Sheet(1, 6, (u, v) => F(u * 0.05f, v), false); k.Sheet(1, 6, (u, v) => F(0.95f + u * 0.05f, v), false); }
            }
            d.Use(P.Leather); d.Mold(p => { float s = Sdf.Egg(p, V(0, 1.345f + y, -0.07f), V(0.165f * w, 0.062f, 0.235f)); s = Sdf.Join(s, Sdf.Rod(p, V(-0.10f * w, 1.41f + y, -0.27f), V(0.10f * w, 1.41f + y, -0.27f), 0.040f, 0.040f), 0.05f); return Sdf.Join(s, Sdf.Rod(p, V(0, 1.36f + y, 0.12f), V(0, 1.45f + y, 0.15f), 0.045f, 0.034f), 0.05f); }, V(-0.24f, 1.24f + y, -0.36f), V(0.24f, 1.52f + y, 0.22f), 0.030f);
            d.Use(P.LeatherDark); k.Tube(new[] { V(-0.30f * w, 1.18f + y, -0.02f), V(-0.335f * w, 1.0f + y, 0), V(-0.27f * w, 0.82f + y, 0), V(0, 0.715f + y, 0), V(0.27f * w, 0.82f + y, 0), V(0.335f * w, 1.0f + y, 0), V(0.30f * w, 1.18f + y, -0.02f) }, t => 0.020f, 6, null, 0.6f, Vector3.forward);
        }

        /// Legs of a rider: they hang at the sides and do not walk.
        static void RiderLegs(Doll d, Color trousers, Color boots, float shine = 0, float w = 1, float y = 0)
        {
            var k = d.K;
            for (int i = -1; i <= 1; i += 2)
            {
                int s = i; Vector3 hip = V(s * 0.12f, 1.38f + y, -0.03f), knee = V(s * 0.375f * w, 1.05f + y, 0.19f), foot = V(s * 0.395f * w, 0.70f + y, 0.08f); d.Part(s < 0 ? LegL : LegR, hip); d.Use(trousers);
                d.Mold(p => Sdf.Rod(p, hip, knee, 0.108f, 0.082f) + 0.005f * Mathf.Sin(p.y * 60 + p.x * 20), Vector3.Min(hip, knee) - V(1, 1, 1) * 0.14f, Vector3.Max(hip, knee) + V(1, 1, 1) * 0.14f, 0.030f);
                d.Use(boots, 0, shine); d.Mold(p => { float a = Sdf.Rod(p, knee + V(0, -0.02f, 0), foot, 0.086f, 0.062f); return Sdf.Join(a, Sdf.Egg(p, foot + V(0, -0.045f, 0.065f), V(0.056f, 0.050f, 0.115f)), 0.04f); }, foot - V(0.12f, 0.13f, 0.11f), knee + V(0.12f, 0.12f, 0.14f), 0.026f);
                d.Use(P.SteelDark, 0, 0.6f); k.Tube(new[] { foot + V(-s * 0.07f, 0.02f, 0.08f), foot + V(-s * 0.065f, -0.095f, 0.08f), foot + V(s * 0.065f, -0.095f, 0.08f), foot + V(s * 0.07f, 0.02f, 0.08f), foot + V(0, 0.10f, 0.08f), foot + V(-s * 0.07f, 0.02f, 0.08f) }, t => 0.010f, 5);
            }
        }

        public static Model Rider(string id)
        {
            var d = new Doll { Style = Spear + Rides, Hip = 1.27f, ShoulderY = 1.73f, NeckY = 1.80f }; var k = d.K;
            Steed(d, P.Hex(0x8A5230), P.Hex(0x3A2118), P.Cream); Bridle(d, P.LeatherDark); Saddle(d); RiderLegs(d, P.Hex(0x5B4A44), P.LeatherDark);
            d.Torso(Color.white, Team, 0.20f); d.Belt(P.LeatherDark, 0.205f); d.Arms(P.SteelDark, 0, P.Leather, 0, Color.white, Skin, 0.062f, 0.45f); d.Pads(P.Steel, 0, 0.112f, 0.7f, P.Gold);
            d.Face(Color.white, Skin, 0.205f, true, -1); d.Brows(6);
            // Helmet with a long plume.
            Helmet(d, P.Steel, 0.8f, Color.white, Trim, 0.232f, false); d.Use(Color.white, Team); k.As(Matter.Fur); Vector3 m = d.HeadMid;
            for (int i = -2; i <= 2; i++) k.Tube(new[] { m + V(0, 0.25f, 0.02f), m + V(i * 0.018f, 0.375f, -0.08f), m + V(i * 0.034f, 0.345f, -0.25f), m + V(i * 0.045f, 0.13f - Mathf.Abs(i) * 0.03f, -0.36f), m + V(i * 0.050f, -0.02f, -0.36f) }, t => 0.020f + 0.030f * Mathf.Sin(t * 2.7f), 6);
            Vector3 h = d.Hand(1); d.InHand(1); Pole(d, h, 0.55f, 1.20f, 0.022f, P.WoodLight); Point(d, h + V(0, 1.18f, 0), 0.28f, 0.11f, P.Steel); Pennon(d, h + V(0, 1.10f, 0), 0.38f, 0.24f);
            d.Cloak(Color.white, Team, 0.46f, 0.16f, 0.23f);
            return d.Done(id);
        }

        /// Gift 5: a suit of plate with light inside.
        public static Model Avatar(string id) => Plated(id, false);

        /// Hero of the fourth age: carries the Everbanner on his back.
        public static Model Bannerlord(string id) => Plated(id, true);

        static Model Plated(string id, bool lord)
        {
            var d = new Doll { Style = Sword, Size = lord ? 1.30f : 1.38f, ShoulderX = 0.30f, HipX = 0.13f, HandSize = 1.25f }; var k = d.K;
            Color plate = lord ? P.Hex(0xC9CED8) : P.Hex(0xE9E2D2), light = P.Hex(0xFFC45A), gold = P.Gold;
            d.Legs(P.SteelDark, 0, plate, 0.105f, 0.8f, false);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 kn = d.Knee(s); d.Part(s < 0 ? ShinL : ShinR, kn, d.HipAt(s)); d.Use(gold, 0, 0.8f);
                k.Ball(kn + V(0, 0, 0.060f), V(0.098f, 0.108f, 0.072f), 14, 8); using (k.At(kn + V(0, 0.02f, 0.125f), V(-20, 0, 0))) k.Turn(8, 0.030f, 0, 0.020f, 0.05f, 0, 0.12f); k.Turn1(V(kn.x, 0.125f, 0.0f), 14, 0.080f, 0, 0.104f, 0.008f, 0.104f, 0.028f, 0.080f, 0.036f);
                d.Use(plate, 0, 0.85f); using (k.At(V(kn.x, 0.245f, 0.088f), V(-4, 0, 0))) k.Plate(Kit.Pts(-0.068f, 0.10f, -0.060f, -0.06f, 0, -0.135f, 0.060f, -0.06f, 0.068f, 0.10f), 0.050f, 0.022f); if (!lord) { d.Use(light, 0, 0, 1); k.Box(V(kn.x, 0.235f, 0.116f), V(0.020f, 0.17f, 0.02f), 0.006f); }
                d.Part(s < 0 ? LegL : LegR, d.HipAt(s)); d.Use(plate, 0, 0.8f); using (k.At(Vector3.Lerp(kn, d.HipAt(s), 0.45f) + V(s * 0.012f, 0, 0.072f), V(4, 0, 0))) k.Plate(Kit.Pts(-0.088f, 0.12f, -0.075f, -0.10f, 0, -0.13f, 0.075f, -0.10f, 0.088f, 0.12f), 0.075f, 0.034f);
            }
            d.Torso(plate, 0, 0.27f, 0.90f, 0.85f, false);
            // Chest plate in two halves with a burning line, bands of gold.
            d.Part(Body); d.Use(plate, 0, 0.85f);
            d.Mold(p => { Vector3 q = V(Mathf.Abs(p.x), p.y, p.z); float a = Sdf.Egg(q, V(0.110f, 1.06f, 0.085f), V(0.165f, 0.150f, 0.135f)); a = Sdf.Join(a, Sdf.Egg(q, V(0.04f, 0.90f, 0.075f), V(0.150f, 0.085f, 0.115f)), 0.012f); return Sdf.Cut(a, Sdf.Rod(q, V(0, 1.20f, 0.23f), V(0, 0.84f, 0.23f), 0.018f, 0.018f), 0.012f); }, V(-0.31f, 0.78f, -0.02f), V(0.31f, 1.24f, 0.26f), 0.026f);
            if (!lord) { d.Use(light, 0, 0, 1); k.Plate2(V(0, 1.03f, 0.205f), Kit.Pts(0, 0.10f, 0.035f, 0, 0, -0.17f, -0.035f, 0), 0.04f, 0.01f); }
            else { d.Use(gold, 0, 0.8f); k.Plate2(V(0, 1.05f, 0.222f), Kit.Pts(0, 0.12f, 0.024f, 0.035f, 0.10f, 0.02f, 0.030f, -0.015f, 0.05f, -0.10f, 0, -0.045f, -0.05f, -0.10f, -0.030f, -0.015f, -0.10f, 0.02f, -0.024f, 0.035f), 0.036f, 0.012f); }
            d.Use(gold, 0, 0.8f); using (k.At(V(0, 1.215f, 0), Quaternion.identity, V(1, 1, 0.78f))) k.Turn(22, 0.23f, -0.04f, 0.262f, -0.02f, 0.255f, 0.01f, 0.200f, 0.05f, 0.170f, 0.10f, 0.150f, 0.10f);
            d.SkirtCloth(Color.white, Team, 0.36f, 0.235f, 0.325f, 14, Color.white, Trim); d.Belt(P.GoldDark, 0.250f, false, 0.07f);
            for (int i = 0; i < 6; i++) for (int row = 0; row < 2; row++) using (k.At(Vector3.zero, V(0, i * 60 + 30, 0))) { d.Part(Skirt, V(0, d.Hip + 0.06f, 0)); d.Use(row == 0 ? P.Mul(plate, 0.85f) : plate, 0, 0.8f); using (k.At(V(0, d.Hip + 0.0f - 0.085f * (1 - row), 0.232f + 0.012f * (1 - row)), V(-14, 0, 0))) k.Plate(Kit.Pts(-0.078f, 0.07f, -0.085f, -0.05f, 0, -0.085f, 0.085f, -0.05f, 0.078f, 0.07f), 0.034f, 0.014f); }
            d.Arms(P.SteelDark, 0, plate, 0, P.SteelDark, 0, 0.085f, 0.6f, 0.85f); d.Pads(plate, 0, 0.190f, 0.85f, gold);
            if (!lord) for (int s = -1; s <= 1; s += 2) { d.Part(s < 0 ? ArmL : ArmR, d.Shoulder(s)); d.Use(gold, 0, 0.8f); using (k.At(d.Shoulder(s) + V(s * 0.025f, 0, 0), V(0, 0, -s * 22))) k.Tube(new[] { V(s * 0.05f, 0.13f, 0), V(s * 0.115f, 0.23f, -0.02f), V(s * 0.125f, 0.33f, -0.05f), V(s * 0.09f, 0.42f, -0.09f) }, t => 0.040f * (1.04f - t), 9); }
            d.Cloak(Color.white, Team, lord ? 0.92f : 1.02f, 0.25f, 0.42f, 0.135f); Vector3 m = d.HeadMid;
            if (lord)
            {
                // An open helmet with a crown, a grey beard: a man who has carried the banner for a long time.
                d.HairColour = P.Hex(0xB9B2A8); d.HairGroup = 0; d.Face(Color.white, Skin, 0.215f, true, -1, 0.5f); d.Brows(12, 1.3f); d.Beard(0.13f); Helmet(d, plate, 0.85f, gold, 0, 0.243f, false);
                d.Use(gold, 0, 0.8f); using (k.At(m + V(0, 0.075f, -0.012f), V(-7, 0, 0))) for (int i = 0; i < 8; i++) using (k.At(default, V(0, i * 45, 0))) k.Plate2(V(0, 0, 0.262f), Kit.Pts(-0.045f, 0, -0.030f, 0.05f, 0, i % 2 == 0 ? 0.15f : 0.10f, 0.030f, 0.05f, 0.045f, 0), 0.022f, 0.008f);
                // The banner on his back.
                d.Part(Body); d.Use(P.WoodDark); k.Cylinder(V(0.10f, 0.80f, -0.235f), V(0.10f, 2.62f, -0.30f), 0.026f, 0.022f, 8); d.Use(gold, 0, 0.8f); k.Beam(V(-0.30f, 2.46f, -0.29f), V(0.50f, 2.46f, -0.29f), 0.034f, 0.034f, 0.010f); Point(d, V(0.10f, 2.60f, -0.30f), 0.24f, 0.12f, gold);
                for (int s = 0; s < 2; s++) k.Ball(V(-0.30f + s * 0.80f, 2.46f, -0.29f), 0.034f, 9, 6);
                Vector3 Cloth(float u, float v) => V(Lerp(-0.27f, 0.47f, u), 2.44f - (1 - v) * (0.88f + 0.10f * Mathf.Cos(u * Mathf.PI * 4)), -0.29f - 0.035f * Mathf.Sin(u * 9 + v * 3) * (1 - v) - 0.10f * (1 - v));
                d.Use(Color.white, Team); k.Sheet(16, 8, (u, v) => Cloth(u, v)); d.Use(gold, 0, 0.5f); k.As(Matter.Cloth);
                for (int f = -1; f <= 1; f += 2) { k.Sheet(16, 1, (u, v) => Cloth(f > 0 ? u : 1 - u, v * 0.07f) + V(0, 0, f * -0.006f), false); for (int i = 0; i < 8; i++) { float a0 = i * 45, a1 = a0 + 22, r = i % 2 == 0 ? 0.24f : 0.15f; Vector3 S(float a, float q) { Vector3 p = Cloth(Mathf.Clamp01(0.5f + Mathf.Sin(a * Mathf.Deg2Rad) * q * 1.3f), Mathf.Clamp01(0.58f + Mathf.Cos(a * Mathf.Deg2Rad) * q)); p.z -= f * 0.008f; return p; } int x = k.Vert(S(0, 0), V(0, 0, -f), gold), y = k.Vert(S(a0 - 22, 0.085f), V(0, 0, -f), gold), z = k.Vert(S(a0, r), V(0, 0, -f), gold), w = k.Vert(S(a1, 0.085f), V(0, 0, -f), gold); if (f > 0) { k.Tri(x, y, z); k.Tri(x, z, w); } else { k.Tri(x, z, y); k.Tri(x, w, z); } } }
            }
            else
            {
                // Helmet: no face, only light behind the slit. Two wings of feathers.
                d.Part(Head, V(0, d.NeckY, 0)); d.Use(P.SteelDark, 0, 0.6f); k.Cylinder(V(0, d.NeckY - 0.05f, 0), V(0, d.NeckY + 0.08f, 0), 0.10f, 0.10f, 14); d.Use(plate, 0, 0.9f);
                d.Mold(w => { Vector3 p = w - m; float a = Sdf.Egg(p, V(0, 0.02f, 0), V(0.208f, 0.235f, 0.222f)); a = Sdf.Join(a, Sdf.Rod(p, V(0, -0.02f, 0.10f), V(0, -0.17f, 0.115f), 0.125f, 0.075f), 0.06f); a = Sdf.Join(a, Sdf.Rod(p, V(0, 0.10f, 0.205f), V(0, -0.17f, 0.215f), 0.022f, 0.016f), 0.03f); a = Mathf.Max(a, -(p.y + 0.205f)); Vector3 q = V(Mathf.Abs(p.x), p.y, p.z); a = Sdf.Cut(a, Sdf.Box(q, V(0.085f, 0.028f, 0.21f), Quaternion.Euler(0, 0, 9), V(0.066f, 0.021f, 0.085f), 0.012f), 0.006f); for (int i = 0; i < 3; i++) a = Sdf.Cut(a, Sdf.Rod(q, V(0.045f + i * 0.030f, -0.075f, 0.24f - i * 0.02f), V(0.042f + i * 0.026f, -0.135f, 0.24f - i * 0.02f), 0.0085f, 0.0085f), 0.005f); return a; }, m + V(-0.25f, -0.24f, -0.26f), m + V(0.25f, 0.29f, 0.28f), 0.021f);
                d.Use(light, 0, 0, 1); k.Box(m + V(0, 0.028f, 0.135f), V(0.27f, 0.060f, 0.06f), 0.012f); k.Box(m + V(0, -0.10f, 0.150f), V(0.20f, 0.075f, 0.05f), 0.01f);
                d.Use(gold, 0, 0.8f); k.Tube(new[] { m + V(0, 0.09f, 0.225f), m + V(0, 0.21f, 0.15f), m + V(0, 0.272f, 0), m + V(0, 0.18f, -0.17f), m + V(0, 0.02f, -0.225f) }, t => 0.024f, 8); using (k.At(m + V(0, 0.082f, 0), Quaternion.identity, V(0.95f, 1, 1.01f))) k.Turn(22, 0.206f, -0.012f, 0.224f, -0.006f, 0.224f, 0.012f, 0.206f, 0.018f);
                for (int s = -1; s <= 1; s += 2) { k.Ball(m + V(s * 0.208f, 0.07f, 0), V(0.026f, 0.048f, 0.048f), 10, 6); for (int f = 0; f < 5; f++) using (k.At(m + V(s * 0.215f, 0.075f + f * 0.008f, -0.005f - f * 0.014f), V(-14 - f * 17, s * 12, -s * (20 + f * 4)))) { d.Use(f % 2 == 0 ? P.White : plate, 0, 0.4f); k.Plate(Kit.Pts(-0.010f, 0, -0.034f, 0.10f, -0.036f, 0.24f - f * 0.028f, 0, 0.36f - f * 0.045f, 0.030f, 0.24f - f * 0.028f, 0.030f, 0.10f, 0.010f, 0), 0.018f, 0.007f); } }
            }
            Vector3 h = d.Hand(1); d.InHand(1); Blade(d, h, 0.98f, 0.135f, lord ? P.Steel : P.White); if (!lord) { d.Use(light, 0, 0, 1); k.Box(h + V(0, 0.52f, 0), V(0.044f, 0.66f, 0.024f), 0.006f); }
            d.RoundShield(Color.white, Team, gold, 0.34f); return d.Done(id);
        }

        /// Heavy rider of the third age: man and horse in steel, with a lance.
        public static Model Knight(string id)
        {
            var d = new Doll { Style = Spear + Rides, Hip = 1.27f, ShoulderY = 1.73f, NeckY = 1.80f, ShoulderX = 0.25f, HandSize = 1.2f }; var k = d.K; Color plate = P.Hex(0xC4CAD6), coat = P.Hex(0x4A3A34);
            Steed(d, coat, P.Hex(0x1E1614), P.Hex(0x8E8478)); Bridle(d, P.LeatherDark); Saddle(d, 1.04f, 0, true); RiderLegs(d, P.SteelDark, plate, 0.8f, 1.05f);
            // Cloth and plates of the horse.
            d.Part(Animal); d.Use(Color.white, Team); k.Sheet(20, 4, (u, v) => { float a = Lerp(-118, 118, 1 - u) * Mathf.Deg2Rad, low = Mathf.Max(0, Mathf.Abs(a) - 1.4f); return V(Mathf.Sin(a) * 0.318f + 0.02f * Mathf.Sin(u * 40) * low, 1.09f + Mathf.Cos(a) * 0.318f - low * 0.50f - 0.02f * Mathf.Cos(u * 40) * (1 - v), -0.42f - 0.34f * Mathf.Sin((1 - v) * 1.5f) + (1 - v) * low * 0.06f); });
            d.Use(plate, 0, 0.8f); for (int i = 0; i < 3; i++) using (k.At(V(0, 1.13f - i * 0.115f, 0.655f - i * 0.012f), V(8, 0, 0))) k.Sheet(10, 2, (u, v) => { float a = Lerp(-62, 62, 1 - u) * Mathf.Deg2Rad; return V(Mathf.Sin(a) * 0.29f, (v - 0.5f) * 0.14f, Mathf.Cos(a) * 0.25f - 0.21f - (v - 0.5f) * 0.05f); });
            Vector3 n = HorseNeck; d.Part(Neck, n); d.Use(plate, 0, 0.85f); using (k.At(n + V(0, 0.445f, 0.400f), V(58, 0, 0))) { k.Plate(Kit.Pts(-0.078f, 0.16f, -0.088f, 0.02f, -0.060f, -0.14f, 0, -0.20f, 0.060f, -0.14f, 0.088f, 0.02f, 0.078f, 0.16f), 0.045f, 0.020f); d.Use(P.Gold, 0, 0.8f); using (k.At(V(0, 0.06f, -0.02f), V(-100, 0, 0))) k.Turn(9, 0.034f, 0, 0.022f, 0.06f, 0, 0.17f); }
            d.Use(plate, 0, 0.75f); for (int i = 0; i < 5; i++) { float t = i / 4f; using (k.At(n + Vector3.Lerp(V(0, 0.50f, 0.075f), V(0, 0.10f, -0.17f), t), V(-52, 0, 0))) k.Sheet(8, 1, (u, v) => { float a = Lerp(-95, 95, 1 - u) * Mathf.Deg2Rad, r = 0.135f + t * 0.055f; return V(Mathf.Sin(a) * r, (v - 0.5f) * 0.13f, -Mathf.Cos(a) * r + 0.06f); }, true); }
            d.Torso(plate, 0, 0.225f, 0.92f, 0.85f, false); d.Part(Body); d.Use(Color.white, Team); k.Sheet(10, 6, (u, v) => { float x = Lerp(-0.125f, 0.125f, u) * (0.9f + 0.3f * v); return V(x, d.Hip - 0.02f + v * 0.40f, 0.170f + 0.030f * Mathf.Sin(v * 2.9f) - x * x * 2.2f); }); d.Use(P.Gold, 0, 0.7f); k.Plate2(V(0, d.Hip + 0.22f, 0.205f), Kit.Pts(0, 0.09f, 0.02f, 0.025f, 0.075f, 0.01f, 0.022f, -0.015f, 0.035f, -0.08f, 0, -0.035f, -0.035f, -0.08f, -0.022f, -0.015f, -0.075f, 0.01f, -0.02f, 0.025f), 0.022f, 0.008f);
            d.Belt(P.LeatherDark, 0.228f); d.Arms(P.SteelDark, 0, plate, 0, P.SteelDark, 0, 0.070f, 0.55f, 0.85f); d.Pads(plate, 0, 0.140f, 0.85f, P.Gold); d.Cloak(Color.white, Team, 0.50f, 0.19f, 0.28f);
            // Closed helmet with a visor, a crest of feathers.
            Vector3 m = d.HeadMid; d.Part(Head, V(0, d.NeckY, 0)); d.Use(P.SteelDark, 0, 0.6f); k.Cylinder(V(0, d.NeckY - 0.05f, 0), V(0, d.NeckY + 0.08f, 0), 0.10f, 0.10f, 12); d.Use(plate, 0, 0.88f);
            d.Mold(w => { Vector3 p = w - m; float a = Sdf.Egg(p, V(0, 0.02f, 0), V(0.200f, 0.222f, 0.212f)); a = Sdf.Join(a, Sdf.Rod(p, V(0, 0.0f, 0.10f), V(0, -0.115f, 0.185f), 0.125f, 0.052f), 0.05f); a = Mathf.Max(a, -(p.y + 0.195f)); Vector3 q = V(Mathf.Abs(p.x), p.y, p.z); a = Sdf.Cut(a, Sdf.Rod(q, V(0, 0.040f, 0.25f), V(0.145f, 0.040f, 0.16f), 0.014f, 0.014f), 0.006f); for (int i = 0; i < 4; i++) a = Sdf.Cut(a, Sdf.Ball(q, V(0.030f + i * 0.022f, -0.075f, 0.235f - i * 0.024f), 0.009f), 0.004f); return a; }, m + V(-0.24f, -0.23f, -0.25f), m + V(0.24f, 0.28f, 0.28f), 0.021f);
            d.Use(P.Black); k.As(Matter.None); k.Ball(m + V(0, 0.01f, 0.02f), V(0.185f, 0.12f, 0.185f), 10, 6); d.Use(P.Gold, 0, 0.8f); using (k.At(m + V(0, 0.072f, 0), V(-3, 0, 0))) k.Turn(20, 0.196f, 0, 0.215f, 0.006f, 0.213f, 0.026f, 0.192f, 0.032f);
            d.Use(Color.white, Team); k.As(Matter.Fur); for (int i = 0; i < 7; i++) { float t = i / 6f; Vector3 a = m + V(0, 0.225f - 0.16f * t * t, 0.10f - 0.30f * t); k.Tube(new[] { a, a + V(0, 0.10f, -0.035f), a + V(0, 0.13f, -0.12f) }, q => 0.036f * (1.05f - q * 0.8f), 6, null, 0.7f); }
            // Lance with a hand guard, long and painted.
            Vector3 h = d.Hand(1); d.InHand(1); d.Use(P.WoodLight); k.Turn1(h, 10, 0, -0.62f, 0.030f, -0.61f, 0.034f, -0.12f, 0.024f, -0.07f, 0.024f, 0.07f, 0.040f, 0.12f, 0.028f, 0.9f, 0.016f, 1.62f);
            d.Use(Color.white, Team); for (int i = 0; i < 4; i++) k.Turn1(h + V(0, 0.30f + i * 0.32f, 0), 10, 0.030f - i * 0.003f, 0, 0.0385f - i * 0.004f, 0.01f, 0.036f - i * 0.004f, 0.13f, 0.028f - i * 0.003f, 0.14f); d.Use(plate, 0, 0.85f); k.Turn1(h, 14, 0.10f, 0.070f, 0.108f, 0.075f, 0.065f, 0.135f, 0.036f, 0.20f); k.Turn1(h + V(0, 1.60f, 0), 9, 0.022f, 0, 0.028f, 0.02f, 0, 0.18f); Pennon(d, h + V(0, 1.52f, 0), 0.42f, 0.20f);
            return d.Done(id);
        }

        // ---- machines ----

        static Doll Engine(float size, float hip = 0.5f) => new Doll { Style = Machine + Rides, Size = size, Hip = hip };

        /// Wheel with rim, iron band, hub and spokes, on an axle along X.
        static void CartWheel(Doll d, Vector3 at, float r, int spokes, float wide = 0.075f, bool solid = false, Color? wood = null)
        {
            var k = d.K; Color w = wood ?? P.Wood; d.Part(Wheel, at);
            using (k.At(at, V(0, 0, 90)))
            {
                d.Use(w); if (solid) k.Turn(20, 0, -wide * 0.4f, r * 0.84f, -wide * 0.4f, r * 0.9f, -wide * 0.5f, r * 0.96f, -wide * 0.5f, r * 0.96f, wide * 0.5f, r * 0.9f, wide * 0.5f, r * 0.84f, wide * 0.4f, 0, wide * 0.4f);
                else { k.Turn(20, r * 0.80f, -wide * 0.42f, r * 0.96f, -wide * 0.5f, r * 0.96f, wide * 0.5f, r * 0.80f, wide * 0.42f, r * 0.80f, -wide * 0.42f); for (int i = 0; i < spokes; i++) { Vector3 o = Polar(i * 360f / spokes, 1); k.Beam(o * r * 0.12f, o * r * 0.84f, wide * 0.42f, wide * 0.42f, 0.008f, 0.85f); } }
                d.Use(P.SteelDark, 0, 0.55f); k.Turn(20, r * 0.955f, -wide * 0.40f, r, -wide * 0.36f, r, wide * 0.36f, r * 0.955f, wide * 0.40f); if (solid) for (int i = 0; i < 6; i++) k.Ball(Polar(i * 60, r * 0.66f, 0), V(0.022f, wide * 0.50f, 0.022f), 6, 4);
                d.Use(P.Mul(w, 0.8f)); k.Turn(12, 0, -wide * 0.95f, r * 0.13f, -wide * 0.9f, r * 0.19f, -wide * 0.4f, r * 0.19f, wide * 0.4f, r * 0.13f, wide * 0.9f, 0, wide * 0.95f);
            }
        }

        /// A man who pushes: his legs walk like the paws of an animal, the rest leans against the machine.
        static void Pusher(Doll d, Vector3 at, float yaw, Color cloth, float group, int look)
        {
            var k = d.K; var man = new Doll { Style = d.Style, HandSize = 1.15f }; man.Legs(P.Hex(0x5B4A44), 0, P.LeatherDark); int legs = man.K.Pos.Count;
            man.Torso(cloth, group, 0.205f); man.Belt(P.LeatherDark, 0.212f); man.Face(Color.white, Skin); man.Brows(8); int upright = man.K.Pos.Count;
            if (look == 0) man.HairCap(); else { man.HairCap(0.226f, 0.38f); man.Part(Head); man.Use(P.Steel, 0, 0.7f); using (man.K.At(man.HeadMid + V(0, 0.08f, -0.01f), V(-6, 0, 0))) man.K.Turn(18, 0.215f, 0, 0.33f, -0.03f, 0.335f, -0.015f, 0.225f, 0.04f, 0.17f, 0.15f, 0, 0.20f); }
            int arms = man.K.Pos.Count; man.Arms(cloth, group, P.Leather, 0, Color.white, Skin, 0.066f); man.K.Darken(0.7f, true, 30, 0.5f);
            Quaternion lean = Quaternion.Euler(24, 0, 0), all = Quaternion.Euler(0, yaw, 0); Vector3 hips = V(0, man.Hip, 0); int first = k.Pos.Count;
            for (int i = 0; i < man.K.Pos.Count; i++)
            {
                Vector3 p = man.K.Pos[i], n = man.K.Nor[i]; float part = man.K.JointB[i].w - 32 * d.Style; Vector4 a = V(0, 0, 0), b = V(0, 0, 0); b.w = Animal + 32 * d.Style;
                if (i >= arms) { Vector3 sh = man.Shoulder(p.x < 0 ? -1 : 1), el = man.Elbow(p.x < 0 ? -1 : 1); if (part == ForeL || part == ForeR) { Quaternion q = Quaternion.Euler(-28, 0, 0); p = q * (p - el) + el; n = q * n; } Quaternion up = Quaternion.Euler(-72, 0, 0); p = up * (p - sh) + sh; n = up * n; }
                if (i >= legs) { p = lean * (p - hips) + hips; n = lean * n; } else { int side = p.x < 0 ? -1 : 1; Vector3 j = all * man.HipAt(side) + at; b = new Vector4(j.x, j.y, j.z, (side < 0 ? Paw : Paw + 4) + 32 * d.Style); }
                a.w = d.Hip; k.Pos.Add(all * p + at); k.Nor.Add(all * n); k.Col.Add(man.K.Col[i]); k.Uv.Add(man.K.Uv[i]); k.Extra.Add(man.K.Extra[i]); k.Tex.Add(man.K.Tex[i]); k.TexN.Add(man.K.TexN[i]); k.Keeps.Add(1); k.JointA.Add(a); k.JointB.Add(b);
            }
            foreach (int t in man.K.Tris[0]) k.Tris[0].Add(first + t);
        }

        /// Roof of hides over a log with an iron head, on four wheels.
        public static Model RamCart(string id)
        {
            var d = Engine(1, 0.55f); var k = d.K; k.Grain = 2.2f; d.Part(Animal);
            for (int s = -1; s <= 1; s += 2)
            {
                d.Use(P.Wood); k.Beam(V(s * 0.62f, 0.46f, -1.55f), V(s * 0.62f, 0.46f, 1.45f), 0.15f, 0.17f, 0.025f); for (int i = 0; i < 3; i++) { float z = -1.3f + i * 1.25f; k.Beam(V(s * 0.62f, 0.48f, z), V(s * 0.60f, 1.62f, z), 0.13f, 0.13f, 0.022f); k.Beam(V(s * 0.66f, 1.58f, z), V(0, 2.20f, z), 0.11f, 0.11f, 0.02f); d.Use(P.SteelDark, 0, 0.55f); k.Box(V(s * 0.625f, 0.56f, z), V(0.17f, 0.07f, 0.17f), 0.015f); d.Use(P.Wood); }
                // Hides over planks, laid like tiles.
                for (int r = 0; r < 3; r++) for (int c = 0; c < 4; c++) { float z = -1.50f + c * 0.77f, t = r / 3f; Vector3 a = Vector3.Lerp(V(s * 0.92f, 1.42f, 0), V(0, 2.32f, 0), t), b = Vector3.Lerp(V(s * 0.92f, 1.42f, 0), V(0, 2.32f, 0), t + 0.40f); Color hide = P.Mix(P.Leather, Hash(r, c, s) < 0.5f ? P.LeatherDark : P.Hex(0xA88A66), Hash(c, r, s) * 0.8f); d.Use(hide); k.Sheet(6, 4, (u, v) => { Vector3 p = Vector3.Lerp(a, b, v); p.z = z + (s > 0 ? 1 - u : u) * 0.83f - 0.03f; p.y += 0.045f - 0.03f * v + 0.022f * Noise(V(p.x * 6 + r, p.z * 6, c)) + (v == 0 ? -0.03f * Mathf.Abs(Mathf.Sin(u * 7 + c)) : 0); return p; }); }
                d.Use(Color.white, Team); k.Sheet(20, 2, (u, v) => { float z = (s > 0 ? 1 - u : u) * 3.0f - 1.5f; return V(s * (0.93f + 0.012f * Mathf.Sin(z * 14)), 1.44f - (1 - v) * (0.24f + 0.08f * Mathf.Abs(Mathf.Sin(z * 5.2f))), z); });
            }
            d.Use(P.WoodDark); k.Cylinder(V(0, 2.30f, -1.62f), V(0, 2.30f, 1.62f), 0.075f, 0.075f, 9, 0.02f); for (int i = 0; i < 3; i++) k.Beam(V(-0.62f, 1.60f, -1.3f + i * 1.25f), V(0.62f, 1.60f, -1.3f + i * 1.25f), 0.12f, 0.12f, 0.02f); for (int i = 0; i < 2; i++) k.Cylinder(V(-0.86f, 0.38f, -0.95f + i * 1.75f), V(0.86f, 0.38f, -0.95f + i * 1.75f), 0.05f, 0.05f, 8);
            d.Use(P.Gold, 0, 0.7f); for (int e = -1; e <= 1; e += 2) using (k.At(V(0, 2.30f, e * 1.66f), V(e * 90, 0, 0))) k.Turn(9, 0.085f, -0.03f, 0.095f, 0, 0.05f, 0.06f, 0, 0.14f);
            foreach (float z in new[] { -0.95f, 0.80f }) for (int s = -1; s <= 1; s += 2) CartWheel(d, V(s * 0.80f, 0.38f, z), 0.38f, 0, 0.12f, true);
            // The log hangs in ropes and swings.
            d.Part(Ram, V(0, 1.02f, 0)); d.Use(P.Wood); k.As(Matter.Bark); k.Cylinder(V(0, 1.02f, -1.45f), V(0, 1.02f, 1.55f), 0.165f, 0.150f, 14, 0.03f); d.Use(P.SteelDark, 0, 0.6f); foreach (float z in new[] { -1.0f, 0.2f, 1.25f }) using (k.At(V(0, 1.02f, z), V(90, 0, 0))) k.Turn(16, 0.160f, -0.05f, 0.190f, -0.045f, 0.190f, 0.045f, 0.160f, 0.05f);
            d.Use(P.Hex(0x6C7484), 0, 0.65f); d.Mold(p => { Vector3 q = p - V(0, 1.02f, 1.72f); float a = Sdf.Egg(q, V(0, 0.01f, 0), V(0.185f, 0.195f, 0.25f)); a = Sdf.Join(a, Sdf.Rod(q, V(0, -0.02f, 0.15f), V(0, -0.07f, 0.33f), 0.12f, 0.085f), 0.06f); a = Sdf.Join(a, Sdf.Rod(V(Mathf.Abs(q.x), q.y, q.z), V(0.05f, 0.075f, 0.235f), V(0.11f, 0.085f, 0.18f), 0.032f, 0.026f), 0.03f); return Sdf.Cut(a, Sdf.Ball(V(Mathf.Abs(q.x), q.y, q.z), V(0.085f, 0.035f, 0.245f), 0.030f), 0.015f); }, V(-0.26f, 0.76f, 1.42f), V(0.26f, 1.28f, 2.18f), 0.036f);
            for (int s = -1; s <= 1; s += 2) { var horn = new Vector3[8]; for (int i = 0; i < 8; i++) { float a = i * 42 * Mathf.Deg2Rad, r = 0.155f - i * 0.010f; horn[i] = V(s * (0.165f + i * 0.013f), 1.10f + Mathf.Cos(a) * r - 0.02f, 1.68f - Mathf.Sin(a) * r); } d.Use(P.Gold, 0, 0.6f); k.Tube(horn, t => 0.058f * (1.05f - t * 0.85f), 9); }
            d.Use(P.Cream); k.As(Matter.Straw); foreach (float z in new[] { -1.0f, 0.95f }) for (int s = -1; s <= 1; s += 2) k.Tube(0.022f, 6, V(s * 0.16f, 1.02f, z), V(s * 0.10f, 1.30f, z), V(0, 2.12f, z));
            for (int s = -1; s <= 1; s += 2) Pusher(d, V(s * 0.36f, 0, -1.98f), 0, Color.white, Team, s < 0 ? 0 : 1); d.Part(Animal); d.Use(P.WoodDark); k.Cylinder(V(-0.72f, 0.98f, -1.52f), V(0.72f, 0.98f, -1.52f), 0.04f, 0.04f, 8);
            return d.Done(id, 0.8f);
        }

        /// Trebuchet: a frame on wheels, a long arm with a weight box and a sling. The arm is the part Throw.
        public static Model Trebuchet(string id)
        {
            var d = Engine(1, 0.55f); var k = d.K; k.Grain = 2.2f; d.Part(Animal); float axis = 2.30f;
            for (int s = -1; s <= 1; s += 2)
            {
                d.Use(P.Wood); k.Beam(V(s * 0.70f, 0.42f, -1.70f), V(s * 0.70f, 0.42f, 1.60f), 0.18f, 0.20f, 0.03f); k.Beam(V(s * 0.70f, 0.48f, -1.05f), V(s * 0.50f, axis + 0.08f, 0), 0.15f, 0.15f, 0.025f); k.Beam(V(s * 0.70f, 0.48f, 1.05f), V(s * 0.50f, axis + 0.08f, 0), 0.15f, 0.15f, 0.025f); k.Beam(V(s * 0.63f, 1.18f, -0.60f), V(s * 0.63f, 1.18f, 0.60f), 0.11f, 0.11f, 0.02f); k.Beam(V(s * 1.05f, 0.42f, 0), V(s * 0.56f, 1.70f, 0), 0.11f, 0.11f, 0.02f);
                d.Use(P.SteelDark, 0, 0.6f); k.Box(V(s * 0.50f, axis, 0), V(0.18f, 0.26f, 0.26f), 0.03f); foreach (float z in new[] { -1.05f, 1.05f }) k.Box(V(s * 0.70f, 0.55f, z), V(0.22f, 0.10f, 0.24f), 0.02f); d.Use(P.Gold, 0, 0.7f); using (k.At(V(s * 0.60f, axis, 0), V(0, 0, -s * 90))) k.Turn(12, 0.09f, 0, 0.10f, 0.02f, 0.05f, 0.07f, 0, 0.08f);
                d.Use(P.Cream); k.As(Matter.Straw); foreach (float z in new[] { -0.33f, 0.33f }) for (int i = 0; i < 4; i++) k.Turn1(V(s * (0.565f + 0.0f), 1.72f + i * 0.045f, z * (1 - i * 0.03f)), 9, 0.085f, 0, 0.105f, 0.02f, 0.085f, 0.04f);
            }
            d.Use(P.Wood); foreach (float z in new[] { -1.55f, -0.55f, 0.55f, 1.45f }) k.Beam(V(-0.76f, 0.44f, z), V(0.76f, 0.44f, z), 0.16f, 0.16f, 0.025f); d.Use(P.WoodDark); foreach (float z in new[] { -1.15f, 1.10f }) k.Cylinder(V(-0.96f, 0.40f, z), V(0.96f, 0.40f, z), 0.055f, 0.055f, 8);
            foreach (float z in new[] { -1.15f, 1.10f }) for (int s = -1; s <= 1; s += 2) CartWheel(d, V(s * 0.92f, 0.40f, z), 0.40f, 8, 0.11f);
            // Winch, a heap of stones, the flag of the side.
            d.Part(Animal); d.Use(P.WoodLight); k.Cylinder(V(-0.62f, 0.72f, -1.35f), V(0.62f, 0.72f, -1.35f), 0.075f, 0.075f, 10); d.Use(P.Cream); k.As(Matter.Straw); for (int i = 0; i < 7; i++) using (k.At(V(-0.18f + i * 0.06f, 0.72f, -1.35f), V(0, 0, 90))) k.Turn(10, 0.075f, -0.03f, 0.10f, 0, 0.075f, 0.03f); d.Use(P.Wood); for (int s = -1; s <= 1; s += 2) { k.Beam(V(s * 0.62f, 0.45f, -1.35f), V(s * 0.62f, 0.84f, -1.35f), 0.10f, 0.12f, 0.02f); for (int i = 0; i < 4; i++) using (k.At(V(s * 0.74f, 0.72f, -1.35f), V(i * 90, 0, 0))) k.Beam(default, V(0, 0.27f, 0), 0.035f, 0.035f, 0.01f); }
            for (int i = 0; i < 5; i++) { d.Use(i % 2 == 0 ? P.Rock : P.RockDark); k.Lump(V(-0.28f + 0.26f * (i % 3), 0.62f + (i > 2 ? 0.17f : 0), 1.05f + 0.10f * (i % 2)), V(0.15f, 0.14f, 0.15f), 1, 0.2f, i + 3, true); } Pennon(d, V(0.50f, axis + 0.98f, 0), 0.62f, 0.38f); d.Use(P.WoodDark); k.Cylinder(V(0.50f, axis, 0), V(0.50f, axis + 1.02f, 0), 0.025f, 0.020f, 7);
            // The arm points back and down, the box hangs in front.
            Vector3 pivot = V(0, axis, 0), tip = V(0, 0.92f, -2.30f), near = V(0, axis + 0.52f, 0.86f); d.Part(Throw, pivot); d.Use(P.Wood); k.Beam(tip, near, 0.17f, 0.19f, 0.03f, 1.35f); d.Use(P.SteelDark, 0, 0.6f); k.Cylinder(V(-0.55f, axis, 0), V(0.55f, axis, 0), 0.055f, 0.055f, 10); d.Use(P.Cream); k.As(Matter.Straw); for (int i = 0; i < 5; i++) { Vector3 a = Vector3.Lerp(tip, near, 0.16f + i * 0.17f); using (k.At(a, Quaternion.LookRotation(near - tip))) k.Box(default, V(0.215f, 0.235f, 0.075f), 0.03f); }
            d.Use(P.Wood); using (k.At(near + V(0, -0.52f, 0.02f), V(0, 0, 0))) { k.Box(default, V(0.66f, 0.58f, 0.62f), 0.04f, 1.08f, 1.08f); d.Use(P.SteelDark, 0, 0.6f); foreach (float y in new[] { -0.21f, 0.18f }) k.Box(V(0, y, 0), V(0.72f, 0.075f, 0.68f), 0.02f); for (int s = -1; s <= 1; s += 2) k.Beam(V(s * 0.25f, 0.22f, 0), V(s * 0.09f, 0.55f, -0.02f), 0.05f, 0.05f, 0.01f); for (int i = 0; i < 5; i++) { d.Use(i % 2 == 0 ? P.Rock : P.RockDark); k.Lump(V((i % 3 - 1) * 0.2f, 0.30f, (i / 3 - 0.5f) * 0.25f), V(0.14f, 0.11f, 0.14f), 1, 0.2f, i, true); } }
            d.Use(P.Leather); k.Tube(0.018f, 5, tip, V(0.03f, 0.62f, -1.70f), V(0.06f, 0.60f, -0.95f)); k.Tube(0.018f, 5, tip, V(-0.03f, 0.62f, -1.70f), V(-0.06f, 0.60f, -0.95f)); k.Ball(V(0, 0.60f, -0.85f), V(0.17f, 0.10f, 0.17f), 10, 5, 0, 0.6f); d.Use(P.Rock); k.Lump(V(0, 0.69f, -0.85f), V(0.155f, 0.145f, 0.155f), 1, 0.16f, 9, true);
            return d.Done(id, 0.8f);
        }

        /// Cart of the merchant: one horse, a round cover, chests and sacks, the merchant on the seat.
        public static Model TradeCart(string id)
        {
            var d = new Doll { Style = Machine + Rides, Hip = 1.12f, ShoulderY = 1.58f, NeckY = 1.65f }; var k = d.K; Steed(d, P.Hex(0xB08A5A), P.Hex(0xE2CFA6), P.Cream); Bridle(d, P.LeatherDark);
            int horse = k.Pos.Count; for (int i = 0; i < horse; i++) { k.Pos[i] += V(0, 0, 1.45f); Vector4 b = k.JointB[i]; b.z += 1.45f; k.JointB[i] = b; }
            d.Part(Animal); d.Use(P.WoodLight); for (int s = -1; s <= 1; s += 2) { k.Tube(0.032f, 7, V(s * 0.42f, 0.80f, 0.35f), V(s * 0.41f, 0.98f, 1.1f), V(s * 0.34f, 1.05f, 1.9f)); d.Use(P.LeatherDark); k.Tube(0.022f, 6, V(s * 0.34f, 1.05f, 1.86f), V(s * 0.22f, 1.24f, 1.88f), V(0, 1.31f, 1.86f)); d.Use(P.WoodLight); } d.Use(P.Leather); using (k.At(V(0, 1.13f, 1.93f), V(68, 0, 0))) k.Turn(16, 0.22f, -0.05f, 0.29f, -0.02f, 0.29f, 0.04f, 0.23f, 0.07f, 0.22f, -0.05f);
            d.Use(P.Wood); k.Box(V(0, 0.70f, -0.75f), V(1.02f, 0.10f, 1.95f), 0.02f); for (int s = -1; s <= 1; s += 2) for (int r = 0; r < 2; r++) { d.Use(r == 0 ? P.Wood : P.WoodLight); k.Box(V(s * 0.53f, 0.83f + r * 0.17f, -0.75f), V(0.05f, 0.155f, 1.98f), 0.014f); } d.Use(P.WoodDark); for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 4; i++) k.Beam(V(s * 0.565f, 0.68f, -1.65f + i * 0.60f), V(s * 0.575f, 1.10f, -1.65f + i * 0.60f), 0.055f, 0.06f, 0.012f); k.Cylinder(V(-0.72f, 0.50f, -0.78f), V(0.72f, 0.50f, -0.78f), 0.045f, 0.045f, 8);
            for (int s = -1; s <= 1; s += 2) CartWheel(d, V(s * 0.70f, 0.50f, -0.78f), 0.50f, 10, 0.085f, false, P.WoodLight); d.Part(Animal);
            // Cover on hoops, open at both ends, with stripes of the side.
            d.Use(P.Cream); k.Sheet(18, 9, (u, v) => { float a = Lerp(-98, 98, 1 - u) * Mathf.Deg2Rad, sag = 0.03f * Mathf.Abs(Mathf.Sin(v * Mathf.PI * 3)); return V(Mathf.Sin(a) * (0.57f - sag), 1.20f + Mathf.Cos(a) * (0.68f - sag), Lerp(-1.76f, -0.14f, 1 - v)); }, true, (u, v) => P.Mul(P.Cream, 0.92f + 0.14f * Mathf.Abs(Mathf.Cos(v * Mathf.PI * 3)))); d.Use(Color.white, Team); for (int i = 0; i < 2; i++) { float z = i == 0 ? -1.70f : -0.34f; k.Sheet(18, 1, (u, v) => { float a = Lerp(-98, 98, 1 - u) * Mathf.Deg2Rad; return V(Mathf.Sin(a) * 0.585f, 1.20f + Mathf.Cos(a) * 0.695f, z + (1 - v) * 0.16f); }); }
            d.Use(P.WoodDark); for (int i = 0; i < 4; i++) { var arc = new Vector3[11]; for (int q = 0; q < 11; q++) { float a = Lerp(-100, 100, q / 10f) * Mathf.Deg2Rad; arc[q] = V(Mathf.Sin(a) * 0.565f, 1.20f + Mathf.Cos(a) * 0.672f, -1.74f + i * 0.53f); } k.Tube(arc, t => 0.020f, 5); }
            d.Use(P.Wood); k.Box(V(-0.18f, 0.93f, -1.52f), V(0.46f, 0.34f, 0.36f), 0.03f); d.Use(P.Gold, 0, 0.65f); k.Box(V(-0.18f, 0.93f, -1.52f), V(0.10f, 0.355f, 0.375f), 0.01f); d.Use(P.Cream); k.Lump(V(0.25f, 0.92f, -1.48f), V(0.18f, 0.20f, 0.17f), 2, 0.12f, 3); d.Use(P.RedDark); using (k.At(V(-0.05f, 1.16f, -1.45f), V(0, 12, 90))) k.Cylinder(V(0, -0.33f, 0), V(0, 0.33f, 0), 0.085f, 0.085f, 12, 0.015f); d.Use(P.Hex(0x3F6E8C)); k.As(Matter.Cloth); using (k.At(V(0.0f, 1.13f, -1.28f), V(0, -8, 90))) k.Cylinder(V(0, -0.33f, 0), V(0, 0.33f, 0), 0.075f, 0.075f, 12, 0.015f);
            d.Use(P.SteelDark, 0, 0.4f); k.Tube(0.010f, 5, V(0.50f, 1.40f, -0.12f), V(0.60f, 1.44f, 0.02f), V(0.60f, 1.36f, 0.05f)); d.Use(P.Hex(0xFFC45A), 0, 0, 1); k.Ball(V(0.60f, 1.24f, 0.05f), V(0.045f, 0.06f, 0.045f), 8, 5); d.Use(P.Gold, 0, 0.7f); k.Turn1(V(0.60f, 1.29f, 0.05f), 8, 0.07f, 0, 0.055f, 0.03f, 0.015f, 0.06f); k.Turn1(V(0.60f, 1.16f, 0.05f), 8, 0.045f, 0, 0.065f, 0.015f, 0.045f, 0.03f);
            // The merchant.
            d.Use(P.Wood); k.Box(V(0, 1.06f, 0.02f), V(0.92f, 0.07f, 0.36f), 0.02f); for (int s = -1; s <= 1; s += 2) { Vector3 a = V(s * 0.11f, 1.16f, 0.02f), b = V(s * 0.15f, 1.14f, 0.36f), c = V(s * 0.15f, 0.80f, 0.40f); d.Use(P.Hex(0x5B4A44)); k.Tube(0.092f, 0.075f, 9, a, b); d.Use(P.LeatherDark); k.Tube(0.074f, 0.060f, 9, b, c); k.Ball(c + V(0, -0.03f, 0.06f), V(0.055f, 0.05f, 0.11f), 9, 6); }
            d.Torso(Color.white, Team, 0.23f, 1.22f); d.Belt(P.Leather, 0.262f, true); d.Arms(Color.white, Team, P.Cream, 0, Color.white, Skin, 0.072f); d.Face(Color.white, Skin, 0.215f, true, 0, 0, null, 1.35f); d.Brows(-8); d.HairCap(0.228f, 0.37f); d.Beard(0.06f); Vector3 m = d.HeadMid; d.Part(Head, V(0, d.NeckY, 0)); d.Use(Color.white, Team); using (k.At(m + V(0.01f, 0.10f, -0.02f), V(-10, 0, 10))) { k.Turn(18, 0.20f, -0.01f, 0.245f, 0.0f, 0.265f, 0.05f, 0.235f, 0.105f, 0.12f, 0.135f, 0, 0.14f); d.Use(P.Gold, 0, 0.6f); k.Turn(18, 0.215f, -0.012f, 0.238f, -0.006f, 0.236f, 0.022f, 0.215f, 0.026f); d.Use(P.White); k.As(Matter.Fur); k.Tube(new[] { V(-0.20f, 0.04f, 0.05f), V(-0.30f, 0.18f, -0.02f), V(-0.27f, 0.30f, -0.14f), V(-0.17f, 0.31f, -0.24f) }, t => 0.018f + 0.032f * Mathf.Sin(t * 2.8f), 6, null, 0.5f); }
            return d.Done(id, 0.8f);
        }

        // ---- raiders from the north ----

        // Knee-high cave folk: big ears, lantern eyes, a pot as helmet. Drawn larger than knee-high so that a hand can see them.
        static void SkritBody(Doll d, Color skin, bool pot)
        {
            var k = d.K; d.Flesh = skin; d.FleshGroup = 0; d.HandSize = 1.0f; d.BareLegs(0.060f, 0.88f, 0.030f); d.Torso(P.Hex(0x5E5360), 0, 0.19f, 1.2f, 0, true, Matter.Leather);
            d.SkirtCloth(Color.white, Team, 0.18f, 0.20f, 0.25f, 9, null, 0, 0); d.Belt(P.Hex(0x3A3036), 0.232f); d.Arms(skin, 0, skin, 0, skin, 0, 0.050f, 0, 0, false); for (int s = -1; s <= 1; s += 2) { Vector3 w = d.Hand(s) + V(0, 0.09f, 0); d.Part(s < 0 ? ForeL : ForeR, d.Elbow(s), d.Shoulder(s)); d.Use(P.Hex(0x8A7C66)); k.As(Matter.Cloth); for (int i = 0; i < 3; i++) k.Turn1(w + V(0, i * 0.034f, 0), 9, 0.034f, -0.004f, 0.046f, 0.006f, 0.046f, 0.022f, 0.036f, 0.034f); }
            Vector3 m = d.HeadMid + V(0, 0.02f, 0.03f); SkritHead(d, m, 1, skin); if (!pot) return; d.Use(P.Hex(0x4A4650), 0, 0.55f);
            using (k.At(m + V(0, 0.095f, -0.03f), V(-10, 0, 9)))
            {
                k.Turn(20, 0.250f, -0.01f, 0.282f, -0.004f, 0.284f, 0.022f, 0.258f, 0.034f, 0.262f, 0.10f, 0.255f, 0.165f, 0.215f, 0.215f, 0.12f, 0.238f, 0, 0.243f); k.Tube(new[] { V(-0.05f, 0.23f, 0), V(-0.045f, 0.275f, 0), V(0, 0.30f, 0), V(0.045f, 0.275f, 0), V(0.05f, 0.23f, 0) }, t => 0.014f, 6);
                for (int s = -1; s <= 1; s += 2) k.Tube(new[] { V(s * 0.255f, 0.13f, -0.03f), V(s * 0.31f, 0.13f, -0.025f), V(s * 0.31f, 0.09f, 0.025f), V(s * 0.255f, 0.09f, 0.03f) }, t => 0.012f, 5); d.Use(P.Hex(0x8A5A34), 0, 0.5f); k.Box(V(-0.10f, 0.12f, 0.232f), V(0.10f, 0.075f, 0.03f), 0.01f);
            }
        }

        /// Head of a Skrit: wide mouth with teeth, big ears with holes, eyes that shine.
        static void SkritHead(Doll d, Vector3 m, float q, Color skin)
        {
            var k = d.K; d.Part(Head, V(0, d.NeckY, 0)); d.Use(skin); k.As(Matter.Skin); Color inner = P.Mix(skin, P.Hex(0xA05A68), 0.6f), dark = P.Mix(skin, P.EnemyDark, 0.45f);
            d.Mold(w =>
            {
                Vector3 p = (w - m) / q; p.x = Mathf.Abs(p.x); float a = Sdf.Egg(p, V(0, 0.015f, -0.01f), V(0.262f, 0.205f, 0.222f)); a = Sdf.Join(a, Sdf.Egg(p, V(0, -0.095f, 0.110f), V(0.198f, 0.088f, 0.142f)), 0.05f); a = Sdf.Join(a, Sdf.Rod(p, V(0.04f, 0.115f, 0.185f), V(0.175f, 0.085f, 0.145f), 0.030f, 0.026f), 0.035f);
                a = Sdf.Cut(a, Sdf.Ball(p, V(0.104f, 0.030f, 0.235f), 0.056f), 0.02f); a = Sdf.Join(a, Sdf.Rod(p, V(0, 0.03f, 0.205f), V(0, -0.045f, 0.275f), 0.020f, 0.032f), 0.025f); a = Sdf.Cut(a, Sdf.Rod(p, V(0, -0.125f, 0.270f), V(0.155f, -0.070f, 0.170f), 0.013f, 0.010f), 0.012f);
                Vector3 e0 = V(0.215f, 0.035f, -0.03f), e1 = V(0.555f, 0.140f, -0.145f); float t = Mathf.Clamp01(Vector3.Dot(p - e0, e1 - e0) / (e1 - e0).sqrMagnitude); Vector3 o = p - e0 - (e1 - e0) * t; o.z *= 2.1f; float r = 0.105f * Mathf.Sqrt(Mathf.Max(0, 1 - t)) * Mathf.Min(1, 0.55f + 1.9f * t); a = Sdf.Join(a, (o.magnitude - r) * 0.42f, 0.02f); Vector3 i0 = V(0.27f, 0.045f, 0.01f); a = Sdf.Cut(a, Sdf.Egg(p, i0 + V(0.055f, 0.015f, 0.0f), V(0.085f, 0.045f, 0.022f)), 0.015f);
                return Sdf.Join(a, Sdf.Rod(p, V(0, -0.24f, -0.03f), V(0, -0.1f, -0.03f), 0.075f, 0.075f), 0.04f) * q;
            }, m + V(-0.60f, -0.26f, -0.25f) * q, m + V(0.60f, 0.24f, 0.33f) * q, 0.0265f * q, (w, n) => { Vector3 p = (w - m) / q; float x = Mathf.Abs(p.x); Color c = P.Mix(skin, inner, x > 0.25f && n.z > 0.35f ? 0.7f : 0); c = P.Mix(c, dark, Mathf.Clamp01((x - 0.42f) * 5)); return P.Mul(c, p.y < -0.11f && n.y < 0 ? 0.8f : 0.95f + 0.4f * Mathf.Max(0, p.y)); });
            k.Keep = 6; for (int s = -1; s <= 1; s += 2)
            {
                d.Use(P.Hex(0xFFD24A), 0, 0, 1); k.Ball(m + V(s * 0.104f, 0.032f, 0.190f) * q, V(0.055f, 0.055f, 0.046f) * q, 12, 7); d.Use(P.Black); k.As(Matter.None); k.Ball(m + V(s * 0.100f, 0.030f, 0.226f) * q, V(0.014f, 0.036f, 0.014f) * q, 7, 5);
                d.Use(P.Bone); for (int i = 0; i < 3; i++) using (k.At(m + V(s * (0.035f + i * 0.045f), -0.122f + i * 0.014f, 0.262f - i * 0.024f) * q, V(i == 1 ? -8 : 172, 0, 0))) k.Turn(5, 0.015f * q, 0, 0.011f * q, 0.02f * q, 0, (i == 1 ? 0.070f : 0.038f) * q);
            }
            k.Keep = 1;
        }

        static Doll Small(int style) => new Doll { Style = style, Size = 0.74f, Hip = 0.46f, ShoulderY = 0.86f, NeckY = 0.90f, ShoulderX = 0.225f, HipX = 0.11f, Arm = 0.52f };
        static readonly Color SkritSkin = P.Hex(0x7E8F86);

        public static Model Skrit(string id)
        {
            var d = Small(Sword); var k = d.K; SkritBody(d, SkritSkin, true); Vector3 h = d.Hand(1); d.InHand(1);
            d.Use(P.WoodDark); k.Cylinder(h + V(0, -0.10f, 0), h + V(0, 0.16f, 0), 0.024f, 0.026f, 8, 0.006f); d.Use(P.Hex(0x8A7C66)); k.As(Matter.Cloth); for (int i = 0; i < 3; i++) k.Turn1(h + V(0, 0.075f + i * 0.024f, 0), 8, 0.024f, 0, 0.034f, 0.010f, 0.024f, 0.022f);
            d.Use(P.SteelDark, 0, 0.6f); using (k.At(h, V(0, 90, 0))) k.Plate(Kit.Pts(-0.03f, 0.12f, -0.085f, 0.20f, -0.12f, 0.30f, -0.085f, 0.36f, -0.125f, 0.42f, -0.10f, 0.50f, -0.17f, 0.64f, -0.06f, 0.655f, 0.02f, 0.60f, 0.055f, 0.48f, 0.06f, 0.36f, 0.03f, 0.12f), 0.035f, 0.015f, q => P.Mul(P.SteelDark, q.x < -0.08f ? 1.5f : 0.9f));
            // A lid as shield.
            d.RoundShield(P.WoodDark, 0, P.SteelDark, 0.21f, false); return d.Done(id);
        }

        public static Model Slinger(string id)
        {
            var d = Small(Sling); d.ShoulderX = 0.19f; d.Size = 0.80f; var k = d.K; Color skin = P.Hex(0x93997A); SkritBody(d, skin, false);
            // Headscarf instead of the pot, bag with stones.
            d.Part(Head, V(0, d.NeckY, 0)); d.Use(Color.white, Team); Vector3 m = d.HeadMid + V(0, 0.02f, 0.03f);
            d.Mold(w => { Vector3 p = w - m; float a = Sdf.Egg(p, V(0, 0.025f, -0.015f), V(0.276f, 0.222f, 0.238f)) + 0.006f * Mathf.Sin(p.x * 30 + p.y * 34); a = Sdf.Cut(a, (p.y - 0.095f - p.z * 0.36f) * 0.92f, 0.02f); return Sdf.Join(a, Sdf.Ball(p, V(0.05f, 0.045f, -0.255f), 0.050f), 0.02f); }, m + V(-0.31f, -0.08f, -0.33f), m + V(0.31f, 0.28f, 0.26f), 0.025f);
            for (int i = 0; i < 2; i++) k.Tube(new[] { m + V(0.05f, 0.05f, -0.27f), m + V(0.09f - i * 0.10f, -0.05f, -0.35f), m + V(0.12f - i * 0.16f, -0.20f - i * 0.04f, -0.37f) }, t => 0.042f, 6, null, 0.35f);
            d.Part(Body); d.Use(P.Leather); d.Mold(p => Sdf.Join(Sdf.Egg(p, V(-0.215f, 0.50f, 0.04f), V(0.085f, 0.110f, 0.100f)), Sdf.Rod(p, V(-0.21f, 0.59f, 0), V(-0.21f, 0.59f, 0.08f), 0.040f, 0.040f), 0.03f), V(-0.33f, 0.36f, -0.10f), V(-0.10f, 0.66f, 0.18f), 0.026f); d.Use(P.LeatherDark); k.Tube(new[] { V(-0.20f, 0.58f, 0.10f), V(-0.02f, 0.74f, 0.17f), V(0.15f, 0.89f, 0.08f), V(0.14f, 0.90f, -0.06f), V(-0.04f, 0.74f, -0.17f), V(-0.20f, 0.58f, -0.05f) }, t => 0.016f, 6, null, 0.5f);
            d.Use(P.Rock); for (int i = 0; i < 3; i++) k.Lump(V(-0.23f + i * 0.02f, 0.625f, 0.00f + i * 0.04f), Vector3.one * 0.036f, 1, 0.2f, 1 + i, true);
            Vector3 h = d.Hand(1); d.InHand(1); d.Use(P.Leather); for (int s = -1; s <= 1; s += 2) k.Tube(new[] { h, h + V(s * 0.035f, 0.18f, s * 0.02f), h + V(s * 0.045f, 0.38f, s * 0.015f), h + V(s * 0.035f, 0.53f, 0) }, t => 0.011f, 6);
            k.Ball(h + V(0, 0.55f, 0), V(0.080f, 0.048f, 0.062f), 12, 5, 0.42f, 1); d.Use(P.Rock); k.Lump(h + V(0, 0.572f, 0), Vector3.one * 0.052f, 1, 0.2f, 2, true); return d.Done(id);
        }

        /// Heavy folk: wide back, long arms, tusks. Used for the Gorrak and their relatives.
        static void GorrakBody(Doll d, Color skin, Color dark, bool plate, int horns)
        {
            var k = d.K; d.Flesh = skin; d.FleshGroup = 0; d.HandSize = 1.55f; d.Legs(dark, 0, P.Mul(dark, 0.8f), 0.115f, 0, false); for (int s = -1; s <= 1; s += 2) { d.Part(s < 0 ? ShinL : ShinR, d.Knee(s), d.HipAt(s)); d.Use(P.Hex(0x6E6258)); k.As(Matter.Fur); for (int i = 0; i < 12; i++) using (k.At(V(d.Knee(s).x, d.Knee(s).y - 0.02f, 0.01f), V(0, i * 30, 0))) using (k.At(V(0, 0, 0.09f), V(152, 0, 0))) k.Turn(4, 0.034f, -0.02f, 0.030f, 0.05f, 0, 0.14f); }
            d.Part(Body); d.UseSkin(); Vector3 b = V(0, d.Hip, 0); float wide = d.ShoulderX * 0.92f;
            d.Mold(p =>
            {
                Vector3 q = V(Mathf.Abs(p.x), p.y, p.z); float a = Sdf.Egg(q, V(0, 0.88f, 0.015f), V(wide * 0.86f, 0.235f, 0.245f)); a = Sdf.Join(a, Sdf.Egg(q, V(0.115f, 1.075f, 0.060f), V(0.185f, 0.150f, 0.165f)), 0.05f); a = Sdf.Join(a, Sdf.Egg(q, V(0.09f, 1.13f, -0.085f), V(0.250f, 0.215f, 0.215f)), 0.09f); a = Sdf.Join(a, Sdf.Egg(q, V(0.12f, 1.27f, -0.03f), V(0.150f, 0.090f, 0.120f)), 0.06f);
                a = Sdf.Cut(a, Sdf.Rod(q, V(0, 0.98f, 0.245f), V(0, 0.72f, 0.275f), 0.010f, 0.010f), 0.02f); return Sdf.Cut(a, Sdf.Rod(q, V(0, 0.905f, 0.262f), V(0.10f, 0.915f, 0.245f), 0.006f, 0.006f), 0.02f);
            }, V(-0.44f, 0.60f, -0.36f), V(0.44f, 1.42f, 0.32f), 0.040f, (p, n) => P.Mul(P.Mix(skin, P.Mix(skin, P.Cream, 0.35f), n.z > 0.3f && p.y < 1.0f ? 0.5f : 0), 0.82f + 0.25f * Mathf.InverseLerp(0.6f, 1.4f, p.y)));
            d.SkirtCloth(Color.white, Team, 0.32f, 0.29f, 0.36f, 10); d.Use(P.Hex(0x6E6258)); k.As(Matter.Fur); for (int i = 0; i < 18; i++) using (k.At(V(0, d.Hip + 0.075f, 0), V(0, i * 20, 0))) using (k.At(V(0, 0, 0.255f * (0.82f + 0.2f * Mathf.Abs(Mathf.Sin(i * 20 * Mathf.Deg2Rad)))), V(160, 0, Hash(i, 9) * 20 - 10))) k.Turn(4, 0.050f, -0.02f, 0.042f, 0.07f, 0, 0.17f + 0.05f * Hash(i, 8)); d.Belt(P.Hex(0x2E2430), 0.312f, false, 0.075f);
            d.Arms(skin, 0, skin, 0, skin, 0, 0.105f, 0, 0, false);
            for (int s = -1; s <= 1; s += 2) { Vector3 w = d.Hand(s) + V(0, 0.115f, 0); d.Part(s < 0 ? ForeL : ForeR, d.Elbow(s), d.Shoulder(s)); d.Use(dark); k.As(Matter.Leather); k.Turn1(w, 14, 0.075f, 0, 0.108f, 0.01f, 0.122f, 0.10f, 0.095f, 0.115f); d.Use(P.SteelDark, 0, 0.55f); for (int i = 0; i < 6; i++) using (k.At(w + V(0, 0.055f, 0), V(0, i * 60, 0))) using (k.At(V(0, 0, 0.108f), V(90, 0, 0))) k.Turn(6, 0.020f, 0, 0, 0.055f); }
            if (plate)
            {
                // Bone plate on the left shoulder with spikes: the skull of a beast.
                d.Part(ArmL, d.Shoulder(-1)); d.Use(P.Bone); k.As(Matter.Skin);
                using (k.At(d.Shoulder(-1) + V(-0.03f, 0.01f, 0), V(0, 0, 24)))
                {
                    d.Mold(p => { float a = Sdf.Egg(p, V(0, 0.03f, -0.02f), V(0.215f, 0.180f, 0.235f)); a = Sdf.Join(a, Sdf.Rod(p, V(-0.02f, 0.05f, 0.14f), V(-0.03f, 0.0f, 0.30f), 0.10f, 0.065f), 0.05f); a = Sdf.Cut(a, Sdf.Egg(p, V(0, -0.06f, -0.02f), V(0.185f, 0.18f, 0.205f)), 0.015f); foreach (float x in new[] { -0.10f, 0.055f }) a = Sdf.Cut(a, Sdf.Ball(p, V(x, 0.115f, 0.175f), 0.040f), 0.015f); return Mathf.Max(a, -0.05f - p.y); }, V(-0.27f, -0.10f, -0.30f), V(0.27f, 0.25f, 0.40f), 0.030f);
                    for (int i = -1; i <= 1; i++) using (k.At(V(-0.07f, 0.17f - Mathf.Abs(i) * 0.02f, i * 0.12f - 0.04f), V(i * 22, 0, 26))) k.Turn(8, 0.045f, -0.02f, 0.034f, 0.08f, 0.016f, 0.17f, 0, 0.23f);
                }
                d.Use(dark); k.As(Matter.Leather); d.Part(Body); k.Tube(new[] { V(-0.30f, 1.24f, 0.10f), V(-0.10f, 1.09f, 0.245f), V(0.14f, 0.90f, 0.255f), V(0.27f, 0.76f, 0.14f) }, t => 0.030f, 6, null, 0.45f, Vector3.forward);
            }
            // Head: low, in front of the shoulders. Heavy jaw, tusks.
            Vector3 neck = V(0, d.NeckY, 0.10f), m = V(0, d.NeckY + 0.15f, 0.20f); d.Part(Head, neck); d.UseSkin();
            d.Mold(w =>
            {
                Vector3 p = w - m; p.x = Mathf.Abs(p.x); float a = Sdf.Egg(p, V(0, 0.02f, -0.02f), V(0.192f, 0.192f, 0.202f)); a = Sdf.Join(a, Sdf.Egg(p, V(0, -0.110f, 0.085f), V(0.178f, 0.092f, 0.130f)), 0.05f); a = Sdf.Join(a, Sdf.Ball(p, V(0.125f, -0.105f, 0.045f), 0.070f), 0.03f); a = Sdf.Join(a, Sdf.Rod(p, V(0.02f, 0.062f, 0.186f), V(0.135f, 0.080f, 0.130f), 0.034f, 0.028f), 0.03f);
                a = Sdf.Cut(a, Sdf.Egg(p, V(0.078f, 0.012f, 0.212f), V(0.045f, 0.030f, 0.045f)), 0.018f); a = Sdf.Join(a, Sdf.Rod(p, V(0, 0.03f, 0.185f), V(0, -0.030f, 0.210f), 0.022f, 0.038f), 0.025f); a = Sdf.Cut(a, Sdf.Ball(p, V(0.022f, -0.046f, 0.240f), 0.012f), 0.008f); a = Sdf.Cut(a, Sdf.Rod(p, V(0, -0.092f, 0.225f), V(0.115f, -0.080f, 0.165f), 0.010f, 0.008f), 0.012f);
                a = Sdf.Join(a, Sdf.Rod(p, V(0.175f, 0.0f, -0.02f), V(0.265f, 0.025f, -0.065f), 0.040f, 0.012f), 0.02f); return Sdf.Join(a, Sdf.Rod(p, V(0, -0.12f, -0.16f), V(0, -0.03f, -0.08f), 0.17f, 0.15f), 0.06f);
            }, m + V(-0.31f, -0.30f, -0.36f), m + V(0.31f, 0.25f, 0.27f), 0.026f, (p, n) => P.Mul(skin, p.y < m.y - 0.13f ? 0.85f : 1.05f)); d.Eyes(m, 1, P.Hex(0xE07BFF), true, 0.076f, 0.014f, 0.160f, 0.85f);
            d.Use(P.Bone); for (int s = -1; s <= 1; s += 2) k.Tube(new[] { m + V(s * 0.095f, -0.10f, 0.180f), m + V(s * 0.115f, -0.055f, 0.222f), m + V(s * 0.108f, 0.02f, 0.225f), m + V(s * 0.092f, 0.055f, 0.205f) }, t => 0.028f * (1.05f - t), 8);
            Color root = P.Hex(0x6E5D55); if (horns > 0) for (int s = -1; s <= 1; s += 2) { bool broken = horns == 1 && s < 0; Vector3[] way = { m + V(s * 0.13f, 0.12f, -0.01f), m + V(s * 0.24f, 0.150f, 0.0f), m + V(s * 0.335f, 0.225f, 0.045f), m + V(s * 0.375f, 0.335f, 0.115f), m + V(s * 0.345f, 0.450f, 0.195f) }; if (broken) way = new[] { way[0], Vector3.Lerp(way[0], way[1], 0.6f), way[1] + V(s * 0.02f, 0.01f, 0) }; d.Use(P.Bone); k.Tube(way, t => 0.072f * (broken ? 1.04f - t * 0.25f : 1.04f - t) + 0.004f * Mathf.Sin(t * (broken ? 12 : 34)), 9, t => P.Mix(root, P.Bone, broken ? t * 0.4f : t)); }
        }

        static Doll Big(int style) => new Doll { Style = style, Size = 1.12f, Hip = 0.66f, ShoulderY = 1.20f, NeckY = 1.18f, ShoulderX = 0.36f, HipX = 0.16f, Arm = 0.62f };

        /// Broad, slate-grey, one broken horn, bone shoulder plate.
        public static Model Gorrak(string id)
        {
            var d = Big(Heavy); var k = d.K; GorrakBody(d, P.Hex(0x66707E), P.Hex(0x4B4148), true, 1);
            // Mane of black hair down the back, a band of teeth.
            d.Part(Head, V(0, d.NeckY, 0.10f)); d.Use(P.Hex(0x1E1A22)); k.As(Matter.Fur); for (int i = 0; i < 8; i++) { float t = i / 7f; Vector3 a = V(0, 1.53f - 0.06f * t, 0.26f - 0.30f * t); k.Tube(new[] { a, a + V((i % 2 - 0.5f) * 0.05f, 0.10f - 0.04f * t, -0.05f), a + V((i % 2 - 0.5f) * 0.10f, 0.05f - 0.12f * t, -0.17f) }, q => 0.050f * (1.06f - q), 6); }
            d.Part(Body); d.Use(P.Bone); for (int i = 0; i < 7; i++) { float a = (i - 3) * 17; using (k.At(V(Mathf.Sin(a * Mathf.Deg2Rad) * 0.25f, 1.155f - 0.07f * Mathf.Cos(a * Mathf.Deg2Rad * 1.4f), 0.055f + Mathf.Cos(a * Mathf.Deg2Rad) * 0.175f), V(168, a, 0))) k.Turn(6, 0.018f, 0, 0.014f, 0.03f, 0, 0.085f); }
            // Axe of black stone on a thick shaft.
            Vector3 h = d.Hand(1); d.InHand(1); Pole(d, h, 0.30f, 0.76f, 0.036f, P.WoodDark); d.Use(P.Hex(0x4A4456), 0, 0.3f); k.As(Matter.Stone);
            using (k.At(h + V(0, 0.60f, 0), V(0, 90, 0))) { k.Plate(Kit.Pts(0.03f, -0.10f, 0.03f, 0.10f, -0.10f, 0.12f, -0.20f, 0.19f, -0.285f, 0.245f, -0.320f, 0.15f, -0.350f, 0.02f, -0.325f, -0.12f, -0.27f, -0.215f, -0.19f, -0.14f, -0.10f, -0.09f), 0.095f, 0.042f, q => P.Mul(P.Hex(0x4A4456), q.x < -0.27f ? 1.7f : 0.95f)); k.Tube(new[] { V(0.02f, 0, 0), V(0.12f, 0.01f, 0), V(0.21f, 0.05f, 0) }, t => 0.055f * (1.05f - t), 7); }
            d.Use(P.Leather); for (int i = 0; i < 5; i++) k.Turn1(h + V(0, 0.50f + i * 0.042f, 0), 9, 0.040f, 0, 0.060f, 0.012f, 0.058f, 0.030f, 0.040f, 0.040f); return d.Done(id);
        }

        /// A Skrit on a low, six-legged moor beast.
        public static Model FangRider(string id)
        {
            var d = new Doll { Style = Spear + Rides, Hip = 1.08f, ShoulderY = 1.37f, NeckY = 1.40f, ShoulderX = 0.17f, Arm = 0.40f, HandSize = 0.85f, Flesh = SkritSkin, FleshGroup = 0 }; var k = d.K;
            Color hide = P.Hex(0x4C4A3C), belly = P.Hex(0x8B8464), moss = P.Hex(0x5E6B3A); d.Part(Animal); d.Use(hide); k.As(Matter.Leather);
            d.Mold(p => { float a = Sdf.Egg(p, V(0, 0.76f, 0.30f), V(0.300f, 0.290f, 0.42f)); a = Sdf.Join(a, Sdf.Egg(p, V(0, 0.72f, -0.35f), V(0.270f, 0.255f, 0.46f)), 0.12f); a = Sdf.Join(a, Sdf.Rod(p, V(0, 0.72f, -0.62f), V(0, 0.67f, -0.92f), 0.20f, 0.11f), 0.08f); for (int i = 0; i < 7; i++) a = Sdf.Join(a, Sdf.Ball(p, V(0, 1.01f - Mathf.Abs(i - 2) * 0.028f, 0.50f - i * 0.19f), 0.045f), 0.05f); return a + 0.006f * Noise(p * 14); }, V(-0.38f, 0.38f, -1.08f), V(0.38f, 1.14f, 0.80f), 0.046f, (p, n) => P.Mix(hide, belly, Mathf.Clamp01(-n.y * 1.3f)));
            d.Use(moss); k.As(Matter.Fur); for (int i = 0; i < 15; i++) { int row = i % 3 - 1; float z = 0.55f - i / 3 * 0.30f; using (k.At(V(row * 0.10f, 1.00f - Mathf.Abs(z - 0.1f) * 0.10f - Mathf.Abs(row) * 0.03f, z), V(-48 - Hash(i, 3) * 16, 0, -row * 26))) k.Turn(5, 0.050f, -0.04f, 0.042f, 0.06f, 0, 0.17f + (row == 0 ? 0.09f : 0)); }
            for (int i = 0; i < 6; i++)
            {
                float s = i % 2 == 0 ? -1 : 1; Vector3 j = V(s * 0.22f, 0.66f, 0.48f - (i / 2) * 0.52f), kn = j + V(s * 0.155f, -0.20f, 0.06f), f = j + V(s * 0.115f, -0.58f, 0.0f); d.Part(Paw + i, j); d.Use(hide); k.As(Matter.Leather);
                d.Mold(p => { float a = Sdf.Join(Sdf.Rod(p, j + V(0, 0.05f, 0), kn, 0.130f, 0.085f), Sdf.Rod(p, kn, f, 0.080f, 0.058f), 0.03f); a = Sdf.Join(a, Sdf.Egg(p, f + V(0, -0.015f, 0.05f), V(0.075f, 0.052f, 0.10f)), 0.03f); for (int q = -1; q <= 1; q++) a = Sdf.Join(a, Sdf.Rod(p, f + V(q * 0.042f, -0.03f, 0.08f), f + V(q * 0.055f, -0.035f, 0.15f), 0.032f, 0.026f), 0.012f); return Mathf.Max(a, 0.004f - p.y); }, Vector3.Min(j, f) - V(0.17f, 0.11f, 0.17f), Vector3.Max(j, kn) + V(0.15f, 0.20f, 0.24f), 0.034f);
                d.Use(P.Bone); for (int q = -1; q <= 1; q++) using (k.At(f + V(q * 0.055f, -0.035f, 0.165f), V(104, 0, 0))) k.Turn(6, 0.018f, 0, 0, 0.065f);
            }
            Vector3 n0 = V(0, 0.80f, 0.58f); d.Part(Neck, n0); d.Use(hide); k.As(Matter.Leather);
            d.Mold(w => { Vector3 p = w - n0; p.x = Mathf.Abs(p.x); float a = Sdf.Rod(p, V(0, -0.02f, -0.06f), V(0, 0.08f, 0.22f), 0.250f, 0.190f); a = Sdf.Join(a, Sdf.Rod(p, V(0, 0.09f, 0.28f), V(0, 0.01f, 0.66f), 0.175f, 0.105f), 0.05f); a = Sdf.Join(a, Sdf.Rod(p, V(0.05f, 0.215f, 0.42f), V(0.13f, 0.20f, 0.27f), 0.042f, 0.048f), 0.04f); a = Sdf.Join(a, Sdf.Ball(p, V(0.045f, 0.055f, 0.72f), 0.040f), 0.03f); a = Sdf.Cut(a, Sdf.Ball(p, V(0.045f, 0.075f, 0.760f), 0.015f), 0.01f); a = Sdf.Cut(a, Sdf.Box(p, V(0, -0.075f, 0.66f), Quaternion.Euler(6, 0, 0), V(0.20f, 0.012f, 0.24f), 0.01f), 0.015f); return Sdf.Join(a, Sdf.Rod(p, V(0, -0.13f, 0.20f), V(0, -0.125f, 0.60f), 0.105f, 0.070f), 0.03f); }, n0 + V(-0.29f, -0.32f, -0.34f), n0 + V(0.29f, 0.32f, 0.81f), 0.036f, (p, n) => P.Mix(hide, belly, Mathf.Clamp01(-n.y * 1.2f + (p.z - n0.z > 0.55f ? 0.35f : 0))));
            for (int s = -1; s <= 1; s += 2)
            {
                d.Use(P.Bone); k.Tube(new[] { n0 + V(s * 0.095f, -0.02f, 0.62f), n0 + V(s * 0.125f, -0.12f, 0.67f), n0 + V(s * 0.115f, -0.25f, 0.64f), n0 + V(s * 0.10f, -0.32f, 0.58f) }, t => 0.036f * (1.05f - t), 8); for (int i = 0; i < 3; i++) using (k.At(n0 + V(s * (0.088f + i * 0.012f), -0.085f, 0.56f - i * 0.075f), V(i % 2 == 0 ? 0 : 180, 0, 0))) k.Turn(5, 0.017f, -0.01f, 0, 0.055f);
                k.Keep = 6; d.Use(P.Hex(0xE07BFF), 0, 0, 1); k.Ball(n0 + V(s * 0.132f, 0.150f, 0.395f), V(0.026f, 0.030f, 0.036f), 9, 5); k.Keep = 1; d.Use(hide); k.As(Matter.Leather); using (k.At(n0 + V(s * 0.15f, 0.20f, 0.16f), V(-30, s * 30, -s * 58))) k.Plate(Kit.Pts(-0.04f, 0, -0.055f, 0.09f, 0, 0.22f, 0.05f, 0.08f, 0.04f, 0), 0.035f, 0.015f);
            }
            d.Part(Tail, V(0, 0.70f, -0.90f)); d.Use(hide); k.As(Matter.Leather); k.Tube(new[] { V(0, 0.68f, -0.85f), V(0, 0.64f, -1.04f), V(0, 0.56f, -1.22f), V(0, 0.46f, -1.40f) }, t => 0.115f * (1.05f - t), 9); d.Use(P.Bone); for (int i = 0; i < 3; i++) using (k.At(V(0, 0.735f - i * 0.075f, -0.98f - i * 0.13f), V(-50, 0, 0))) k.Turn(5, 0.024f, -0.02f, 0, 0.10f - i * 0.02f);
            // Saddle cloth, then the small rider.
            d.Part(Animal); d.Use(Color.white, Team); k.Sheet(16, 4, (u, v) => { float a = Lerp(-104, 104, 1 - u) * Mathf.Deg2Rad, low = Mathf.Max(0, Mathf.Abs(a) - 1.2f); return V(Mathf.Sin(a) * 0.345f, 0.765f + Mathf.Cos(a) * 0.330f - low * 0.18f - (low > 0.3f ? 0.05f * Mathf.Abs(Mathf.Sin(v * 9)) : 0), Lerp(-0.32f, 0.27f, 1 - v)); }); d.Use(P.Leather); d.Mold(p => Sdf.Join(Sdf.Egg(p, V(0, 1.10f, -0.03f), V(0.17f, 0.050f, 0.21f)), Sdf.Rod(p, V(-0.08f, 1.15f, -0.21f), V(0.08f, 1.15f, -0.21f), 0.035f, 0.035f), 0.04f), V(-0.23f, 1.00f, -0.30f), V(0.23f, 1.24f, 0.22f), 0.032f);
            for (int s = -1; s <= 1; s += 2) { Vector3 hip = V(s * 0.08f, 1.14f, 0), kn = V(s * 0.36f, 0.98f, 0.15f), f = V(s * 0.40f, 0.76f, 0.05f); d.Part(s < 0 ? LegL : LegR, hip); d.UseSkin(); d.Mold(p => { float a = Sdf.Join(Sdf.Rod(p, hip, kn, 0.062f, 0.050f), Sdf.Rod(p, kn, f, 0.050f, 0.040f), 0.02f); return Sdf.Join(a, Sdf.Egg(p, f + V(0, -0.02f, 0.05f), V(0.042f, 0.032f, 0.095f)), 0.02f); }, Vector3.Min(hip, f) - V(0.09f, 0.09f, 0.09f), Vector3.Max(hip, kn) + V(0.09f, 0.09f, 0.08f), 0.024f); }
            d.Torso(P.Hex(0x5E5360), 0, 0.165f, 1.1f, 0, true, Matter.Leather); d.Belt(P.Hex(0x3A3036), 0.185f); d.Arms(SkritSkin, 0, SkritSkin, 0, SkritSkin, 0, 0.045f, 0, 0, false); Vector3 m = V(0, 1.57f, 0.03f); SkritHead(d, m, 0.76f, SkritSkin);
            d.Use(P.Bone); d.Mold(w => { Vector3 p = w - m; float a = Sdf.Egg(p, V(0, 0.05f, -0.025f), V(0.212f, 0.155f, 0.180f)); a = Sdf.Cut(a, (p.y - 0.060f - p.z * 0.2f) * 0.95f, 0.015f); return a; }, m + V(-0.24f, 0.00f, -0.23f), m + V(0.24f, 0.24f, 0.19f), 0.024f); for (int s = -1; s <= 1; s += 2) k.Tube(new[] { m + V(s * 0.11f, 0.15f, -0.01f), m + V(s * 0.19f, 0.22f, -0.02f), m + V(s * 0.215f, 0.31f, -0.01f), m + V(s * 0.17f, 0.40f, 0.02f) }, t => 0.034f * (1.04f - t), 7);
            Vector3 h = d.Hand(1); d.InHand(1); Pole(d, h, 0.45f, 0.95f, 0.019f, P.WoodDark); d.Use(P.Bone); using (k.At(h + V(0, 0.92f, 0), V(0, 90, 0))) k.Plate(Kit.Pts(-0.02f, 0, -0.055f, 0.06f, -0.040f, 0.16f, 0, 0.32f, 0.030f, 0.16f, 0.055f, 0.06f, 0.02f, 0), 0.040f, 0.017f); d.Use(P.Leather); for (int i = 0; i < 3; i++) k.Turn1(h + V(0, 0.88f + i * 0.026f, 0), 7, 0.019f, 0, 0.030f, 0.010f, 0.019f, 0.022f); Pennon(d, h + V(0, 0.86f, 0), 0.26f, 0.20f); return d.Done(id);
        }

        /// 4.5 m of moss and river stone, with a tree root in both hands.
        public static Model Troll(string id)
        {
            var d = new Doll { Style = Heavy, Size = 2.75f, Hip = 0.56f, ShoulderY = 1.16f, NeckY = 1.14f, ShoulderX = 0.44f, HipX = 0.20f, Arm = 0.78f }; var k = d.K; k.Grain = 6;
            Color stone = P.Hex(0x7E8582), dark = P.Hex(0x565E60), moss = P.Hex(0x5C8038), mossLight = P.Hex(0x84A548);
            void Stone(Vector3 at, Vector3 r, int seed, int detail = 2) { d.Use(seed % 3 == 0 ? dark : stone); k.As(Matter.Stone); k.Lump(at, r, Mathf.Max(2, detail), 0.26f, seed, false, 1.7f); }
            void Moss(Vector3 at, Vector3 r, int seed) { d.Use(seed % 2 == 0 ? moss : mossLight); k.As(Matter.Leaf); k.Lump(at, r, 2, 0.36f, seed, false, 2.4f); }
            d.Part(Body);
            Stone(V(0, 0.80f, -0.02f), V(0.39f, 0.32f, 0.30f), 1); Stone(V(0, 1.08f, -0.06f), V(0.47f, 0.27f, 0.33f), 4); Stone(V(0, 0.62f, 0.02f), V(0.31f, 0.17f, 0.26f), 3); for (int s = -1; s <= 1; s += 2) { Stone(V(s * 0.17f, 1.02f, 0.17f), V(0.21f, 0.17f, 0.13f), 60 + s); Stone(V(s * 0.11f, 0.80f, 0.22f), V(0.13f, 0.10f, 0.08f), 63 + s); }
            Moss(V(0, 1.23f, -0.15f), V(0.44f, 0.16f, 0.28f), 6); Moss(V(-0.17f, 0.93f, -0.24f), V(0.20f, 0.22f, 0.12f), 7); Moss(V(0.22f, 0.72f, -0.18f), V(0.13f, 0.14f, 0.12f), 9);
            // Ferns, mushrooms and a bird nest on the back: he has been standing still for a long time.
            for (int f = 0; f < 3; f++) { Vector3 at = V(0.20f - f * 0.17f, 1.34f - (f == 2 ? 0.02f : 0), -0.16f - f * 0.05f); d.Use(f == 1 ? moss : mossLight); k.As(Matter.Leaf); for (int i = 0; i < 7; i++) using (k.At(at, V(0, i * 51 + f * 20, 0))) k.Tube(new[] { V(0, 0, 0), V(0, 0.11f, 0.05f), V(0, 0.16f, 0.13f), V(0, 0.13f, 0.20f) }, t => 0.030f * Mathf.Sin(0.4f + t * 2.7f), 4, null, 0.25f, Vector3.up); }
            for (int i = 0; i < 5; i++) { Vector3 at = V(-0.30f + 0.05f * (i % 3), 1.10f + 0.055f * i, -0.24f - 0.02f * (i % 2)); using (k.At(at, V(-50, -20, 0))) { d.Use(P.Cream); k.Cylinder(default, V(0, 0.05f, 0), 0.014f, 0.011f, 6); d.Use(P.Hex(0xC8643A)); k.As(Matter.Skin); k.Turn1(V(0, 0.042f, 0), 9, 0.018f, 0, 0.040f, 0.004f, 0.034f, 0.022f, 0, 0.034f); } }
            for (int s = -1; s <= 1; s += 2)
            {
                d.Part(s < 0 ? LegL : LegR, d.HipAt(s)); Stone(d.HipAt(s) + V(0, -0.10f, 0), V(0.175f, 0.20f, 0.18f), 10 + s); d.Part(s < 0 ? ShinL : ShinR, d.Knee(s), d.HipAt(s)); Stone(V(d.HipX * s, 0.15f, 0.01f), V(0.160f, 0.16f, 0.165f), 14 + s); Stone(V(d.HipX * s, 0.055f, 0.07f), V(0.165f, 0.075f, 0.18f), 18 + s); for (int i = -1; i <= 1; i++) Stone(V(d.HipX * s + i * 0.09f, 0.045f, 0.23f), V(0.052f, 0.048f, 0.062f), 70 + i + s * 4); Moss(V(d.HipX * s, 0.27f, 0.07f), V(0.13f, 0.055f, 0.10f), 81 + s);
                d.Part(s < 0 ? ArmL : ArmR, d.Shoulder(s)); Stone(d.Shoulder(s) + V(s * 0.03f, -0.03f, 0), V(0.20f, 0.20f, 0.20f), 21 + s); Stone(d.Shoulder(s) + V(s * 0.02f, -0.24f, 0), V(0.13f, 0.19f, 0.14f), 25 + s); Moss(d.Shoulder(s) + V(s * 0.04f, 0.10f, -0.02f), V(0.18f, 0.11f, 0.17f), 28 + s);
                d.Part(s < 0 ? ForeL : ForeR, d.Elbow(s), d.Shoulder(s)); Stone(d.Elbow(s) + V(s * 0.02f, -0.15f, 0), V(0.155f, 0.21f, 0.16f), 32 + s); d.Use(stone); k.As(Matter.Stone); d.Fist(d.Hand(s), s, 2.7f); if (s < 0) Stone(d.Hand(s), V(0.125f, 0.095f, 0.125f), 91);
            }
            Vector3 m = V(0, 1.20f, 0.28f); d.Part(Head, V(0, d.NeckY, 0.12f)); d.Use(stone); k.As(Matter.Stone);
            d.Mold(w => { Vector3 p = w - m; p.x = Mathf.Abs(p.x); float a = Sdf.Egg(p, V(0, 0.03f, -0.02f), V(0.200f, 0.180f, 0.185f)); a = Sdf.Join(a, Sdf.Egg(p, V(0, -0.115f, 0.060f), V(0.205f, 0.100f, 0.165f)), 0.03f); a = Sdf.Join(a, Sdf.Rod(p, V(0, 0.072f, 0.170f), V(0.150f, 0.090f, 0.115f), 0.050f, 0.040f), 0.02f); a = Sdf.Join(a, Sdf.Rod(p, V(0, 0.04f, 0.175f), V(0, -0.045f, 0.225f), 0.030f, 0.056f), 0.02f); a = Sdf.Cut(a, Sdf.Ball(p, V(0.088f, 0.018f, 0.205f), 0.040f), 0.012f); a = Sdf.Cut(a, Sdf.Rod(p, V(0, -0.105f, 0.245f), V(0.15f, -0.085f, 0.15f), 0.013f, 0.010f), 0.010f); a = Sdf.Join(a, Sdf.Egg(p, V(0.205f, 0.00f, -0.03f), V(0.05f, 0.075f, 0.055f)), 0.02f); return a + 0.010f * Noise(p * 16) + 0.006f * Noise(p * 33); }, m + V(-0.29f, -0.25f, -0.24f), m + V(0.29f, 0.25f, 0.32f), 0.024f, (p, n) => P.Mul(P.Mix(stone, dark, 0.5f + 0.5f * Noise(p * 9)), 1.05f));
            Moss(m + V(0, 0.175f, -0.04f), V(0.19f, 0.085f, 0.18f), 45); Moss(m + V(0, -0.195f, 0.11f), V(0.12f, 0.075f, 0.075f), 46); for (int s = -1; s <= 1; s += 2) { k.Keep = 6; d.Use(P.Hex(0xB9FF6A), 0, 0, 1); k.Ball(m + V(s * 0.087f, 0.018f, 0.170f), V(0.030f, 0.026f, 0.024f), 10, 6); k.Keep = 1; d.Use(P.Bone); k.Tube(new[] { m + V(s * 0.105f, -0.115f, 0.185f), m + V(s * 0.120f, -0.06f, 0.215f), m + V(s * 0.112f, 0.0f, 0.215f) }, t => 0.028f * (1.05f - t), 7); }
            // Rope with a cloth of the raiders round the belly, and a skull.
            d.Part(Skirt, V(0, 0.60f, 0)); d.Use(Color.white, Team); k.Sheet(12, 8, (u, v) => V(Lerp(0.17f, -0.17f, 1 - u) * Lerp(0.78f, 1, v), Lerp(0.24f + 0.03f * Mathf.Abs(Mathf.Sin(u * 14)), 0.60f, v), 0.300f + 0.018f * Mathf.Sin(u * 15) * (1 - v) - 0.02f * v)); d.Use(P.Cream); k.As(Matter.Straw); var rope = new Vector3[17]; for (int i = 0; i < 17; i++) rope[i] = Vector3.Scale(Polar(i * 22.5f, 1, 0), V(0.345f, 0, 0.300f)) + V(0, 0.605f + 0.012f * Mathf.Sin(i * 1.6f), 0.01f); k.Tube(rope, t => 0.024f, 7);
            // The root: thick, crooked, with broken roots at the end.
            Vector3 h = d.Hand(1); d.InHand(1); d.Use(P.Wood); k.As(Matter.Bark); k.Tube(new[] { h + V(0, -0.24f, 0), h + V(0.01f, -0.05f, 0.005f), h + V(0.005f, 0.15f, 0.01f), h + V(-0.025f, 0.38f, 0.03f), h + V(0.01f, 0.58f, 0.02f), h + V(0.03f, 0.76f, 0), h + V(0, 0.96f, 0.02f) }, t => Lerp(0.045f, 0.125f, t) * (1 + 0.10f * Mathf.Sin(t * 21)), 12, t => P.Mix(P.WoodDark, P.Wood, t));
            for (int i = 0; i < 7; i++) { Vector3 o = Polar(i * 51 + 20, 1); d.Use(P.Wood); k.As(Matter.Bark); k.Tube(new[] { h + V(0, 0.84f, 0) + o * 0.05f, h + V(0, 0.95f + 0.03f * (i % 2), 0) + o * 0.15f, h + V(0, 1.00f + 0.05f * (i % 3), 0) + o * 0.23f, h + V(0, 1.02f + 0.09f * (i % 3), 0) + o * 0.31f }, t => 0.050f * (1.08f - t), 7); } Moss(h + V(0.02f, 0.72f, 0.09f), V(0.08f, 0.11f, 0.06f), 90);
            return d.Done(id, 1);
        }

        /// Straw figure on a pole for the tutorial. Not animated, no team.
        public static Model Straw(string id)
        {
            var k = new Kit { Grain = 3.2f }; k.Bend = p => Mathf.Max(0, p.y - 0.3f) * 0.05f; k.Use(P.Wood); k.Cylinder(V(0, 0, 0), V(0, 1.3f, 0), 0.045f, 0.04f, 9); k.Beam(V(-0.62f, 1.20f, 0), V(0.62f, 1.16f, 0), 0.06f, 0.06f, 0.015f); k.Use(P.Soil); k.Lump(V(0, 0.01f, 0), V(0.16f, 0.06f, 0.16f), 1, 0.3f, 2);
            k.Use(P.Thatch); k.Turn(18, 0, 0.52f, 0.20f, 0.50f, 0.165f, 0.62f, 0.215f, 0.72f, 0.240f, 0.90f, 0.232f, 1.08f, 0.16f, 1.24f, 0, 1.30f);
            void Tuft(Vector3 at, Vector3 way, int n, float r, float len) { for (int i = 0; i < n; i++) using (k.At(at, Quaternion.FromToRotation(Vector3.up, way) * Quaternion.Euler(0, i * 360f / n, 0))) using (k.At(V(0, 0, r * 0.7f), V(14 + 26 * Hash(i, n), 0, Hash(i, n, 3) * 24 - 12))) k.Turn(4, 0.020f, -0.03f, 0.016f, len * 0.5f, 0, len * (0.75f + 0.5f * Hash(i, n, 5))); }
            for (int s = -1; s <= 1; s += 2) { k.Tube(new[] { V(s * 0.12f, 1.19f, 0), V(s * 0.36f, 1.155f, 0.005f), V(s * 0.60f, 1.15f, 0) }, t => 0.115f - 0.02f * t + 0.008f * Mathf.Sin(t * 20), 11); Tuft(V(s * 0.60f, 1.15f, 0), V(s, -0.1f, 0), 13, 0.09f, 0.20f); } Tuft(V(0, 0.55f, 0), Vector3.down, 20, 0.20f, 0.22f); Tuft(V(0, 1.30f, 0), Vector3.down, 12, 0.13f, 0.12f);
            k.Use(P.Cream); k.As(Matter.Straw); for (int s = -1; s <= 1; s += 2) using (k.At(V(s * 0.55f, 1.15f, 0), V(0, 0, 90))) k.Turn(12, 0.09f, -0.02f, 0.115f, 0, 0.09f, 0.02f);
            // Old coat of a raider, open in front, with a patch.
            k.Use(P.EnemyDark); k.Sheet(26, 7, (u, v) => { float a = Lerp(28, 332, 1 - u), r = Lerp(0.285f, 0.225f, v) * (1 + 0.05f * Mathf.Sin(u * 50) * (1 - v)); Vector3 p = Polar(a, r, Lerp(0.66f - 0.05f * Mathf.Abs(Mathf.Sin(u * 21)), 1.20f, v)); return p; }); k.Use(P.Enemy); k.Box(V(-0.17f, 0.93f, 0.185f), V(0.10f, 0.11f, 0.02f), 0.006f); k.Use(P.Leather); k.Turn1(V(0, 0.80f, 0), 18, 0.24f, 0, 0.268f, 0.008f, 0.268f, 0.05f, 0.24f, 0.058f);
            k.Use(P.Cream); k.Lump(V(0, 1.50f, 0), V(0.20f, 0.21f, 0.20f), 2, 0.07f, 3); k.Use(P.Black); k.As(Matter.None); for (int s = -1; s <= 1; s += 2) using (k.At(V(s * 0.075f, 1.53f, 0.190f), V(0, s * 18, 45))) { k.Box(default, V(0.085f, 0.018f, 0.02f), 0.006f); k.Box(default, V(0.018f, 0.085f, 0.02f), 0.006f); } k.Tube(new[] { V(-0.085f, 1.415f, 0.175f), V(-0.03f, 1.395f, 0.200f), V(0.03f, 1.405f, 0.200f), V(0.085f, 1.44f, 0.172f) }, t => 0.008f, 5); for (int i = 0; i < 5; i++) k.Box(V(-0.06f + i * 0.03f, 1.408f + 0.003f * i, 0.196f - 0.004f * Mathf.Abs(i - 2)), V(0.006f, 0.032f, 0.02f), 0.002f);
            k.Use(P.EnemyDark); using (k.At(V(0, 1.62f, 0), V(-6, 0, 8))) { k.Turn(20, 0.19f, 0, 0.27f, -0.012f, 0.285f, 0.006f, 0.21f, 0.035f, 0.165f, 0.11f, 0.11f, 0.19f, 0.045f, 0.26f, 0, 0.275f); k.Use(P.Leather); k.Turn(18, 0.196f, 0.03f, 0.206f, 0.036f, 0.188f, 0.072f, 0.176f, 0.076f); }
            k.Darken(0.9f, true, 44); return new Model(id, k);
        }
    }
}
