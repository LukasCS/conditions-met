// The body of a unit: parts of a person that are sculpted from soft shapes (Kit.Clay) and dressed. Units.cs and the files of the peoples use it.
// Rest pose: standing, arms and legs straight down, tools upright. CMUnitPose.hlsl turns the parts. Front = +Z.
using System;
using UnityEngine;
using static CM.Art.Num;

namespace CM.Art
{
    internal static partial class Units
    {
        // Same numbers as in CMUnitPose.hlsl.
        const int Body = 0, Head = 1, ArmL = 2, ArmR = 3, ForeL = 4, ForeR = 5, LegL = 6, LegR = 7, ShinL = 8, ShinR = 9, ToolR = 10, ToolL = 11,
            Skirt = 12, Animal = 13, Paw = 14, Neck = 20, Bundle = 21, Cape = 22, Tail = 23;
        const int WorkTool = 0, Sword = 1, Spear = 2, Bow = 3, Sling = 4, Heavy = 5, Rides = 8;
        const float Team = 1, Skin = 2, Hair = 3, Trim = 4;

        /// Builds with joints in the size of a person of 1.75 m; everything is scaled together at the end.
        sealed class Doll
        {
            public readonly Kit K = new Kit { Unit = true, Grain = 3.2f };
            public float Size = 1, Hip = 0.74f, ShoulderY = 1.20f, ShoulderX = 0.235f, NeckY = 1.27f, HipX = 0.115f, Arm = 0.50f, Depth = 0.72f, HandSize = 1.12f;
            public int Style;
            /// Naked skin: white with the group Skin takes the skin of the variant, any other colour stays as it is.
            public Color Flesh = Color.white; public float FleshGroup = Skin; public Matter FleshOf = Matter.Skin;
            /// Colour of hair and beard; white with the group Hair takes the hair of the variant.
            public Color HairColour = Color.white; public float HairGroup = Hair; public Matter HairOf = Matter.Fur;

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

            public void Use(Color c, float group = 0, float shine = 0, float emit = 0) { K.Group = group; K.Use(c, shine, emit); }
            public void UseSkin(float tone = 1) { Use(P.Mul(Flesh, tone), FleshGroup); K.As(FleshOf); }
            public void UseHair(float tone = 1) { Use(P.Mul(HairColour, tone), HairGroup); K.As(HairOf); }

            /// Sculpts one piece. The grid goes from lo to hi with this step.
            public void Mold(Func<Vector3, float> f, Vector3 lo, Vector3 hi, float step, Func<Vector3, Vector3, Color> colour = null)
            {
                Color paint = K.Paint; float y0 = lo.y, y1 = hi.y;
                K.Clay(f, Kit.Lines(lo.x, hi.x, step), Kit.Lines(lo.y, hi.y, step), Kit.Lines(lo.z, hi.z, step), colour ?? ((p, n) => P.Mul(paint, Lerp(0.86f, 1.06f, Mathf.InverseLerp(y0, y1, p.y)))));
            }

            public Model Done(string id, float shade = 0.9f)
            {
                K.Darken(shade, true, 44, 0.40f);
                if (Size != 1)
                    for (int i = 0; i < K.Pos.Count; i++)
                    {
                        K.Pos[i] *= Size;
                        Vector4 a = K.JointA[i] * Size, b = K.JointB[i]; float part = b.w; b *= Size; b.w = part;
                        K.JointA[i] = a; K.JointB[i] = b;
                    }
                return new Model(id, K);
            }

            // ---- legs ----

            /// Trousers with folds at the knee, boots with a cuff, a sole and a toe.
            public void Legs(Color trousers, float trouserGroup, Color boots, float thick = 0.085f, float shine = 0, bool cuff = true)
            {
                float t = thick / 0.085f;
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 kn = Knee(s), hp = HipAt(s); int seed = s * 3;
                    Part(s < 0 ? LegL : LegR, hp); Use(trousers, trouserGroup);
                    Mold(p => Sdf.Rod(p, kn + V(0, -0.02f, 0), hp + V(0, 0.02f, 0), thick * 0.94f, thick * 1.20f) + 0.006f * t * Mathf.Sin(p.y * 62 + p.x * 34 + seed) * Mathf.Exp(-Mathf.Abs(p.y - kn.y - 0.04f) * 9),
                        kn - V(thick * 1.5f, 0.12f, thick * 1.5f), hp + V(thick * 1.6f, 0.14f, thick * 1.6f), 0.027f * t);
                    Part(s < 0 ? ShinL : ShinR, kn, hp); Use(boots, 0, shine);
                    float x = kn.x, top = kn.y - 0.05f, w = 0.064f * t;
                    Mold(p =>
                    {
                        float d = Sdf.Rod(p, V(x, 0.11f, 0), V(x, top, 0.008f), thick * 0.78f, thick * 1.00f);
                        d = Sdf.Join(d, Sdf.Egg(p, V(x, 0.052f, 0.072f * t), V(w, 0.060f, 0.108f * t)), 0.05f); d = Sdf.Join(d, Sdf.Egg(p, V(x, 0.045f, -0.026f), V(w * 0.86f, 0.056f, 0.058f * t)), 0.03f);
                        d += 0.004f * Mathf.Sin(p.y * 80 + p.z * 30) * Mathf.Exp(-Mathf.Abs(p.y - 0.15f) * 16);
                        return Mathf.Max(d, 0.004f - p.y);
                    }, V(x - thick * 1.4f, -0.03f, -0.13f * t), V(x + thick * 1.4f, top + thick * 1.2f, 0.215f * t), 0.024f * t, (p, n) => P.Mul(boots, p.y < 0.026f ? 0.42f : Lerp(0.88f, 1.06f, p.y / 0.4f)));
                    if (!cuff) continue;
                    Use(P.Mul(boots, shine > 0 ? 1 : 1.22f), 0, shine);
                    Turn1(K, V(x, top - 0.055f, 0.006f), 12, thick * 1.00f, 0, thick * 1.24f, 0.012f, thick * 1.30f, 0.045f, thick * 1.22f, 0.074f, thick * 0.96f, 0.078f);
                }
            }

            /// Naked feet with three toes, for wild folk and stone.
            public void BareLegs(float thick, float foot = 1, float claws = 0)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 kn = Knee(s), hp = HipAt(s); float x = kn.x; Color c = Flesh;
                    Part(s < 0 ? LegL : LegR, hp); UseSkin(0.95f);
                    Mold(p => Sdf.Join(Sdf.Rod(p, kn + V(0, -0.01f, 0), hp, thick * 0.80f, thick * 1.15f), Sdf.Egg(p, Vector3.Lerp(kn, hp, 0.55f) + V(s * 0.01f, 0, 0.01f), V(thick * 1.2f, (hp - kn).magnitude * 0.45f, thick * 1.25f)), 0.03f), kn - V(1, 0, 1) * thick * 1.7f - V(0, thick * 1.2f, 0), hp + V(1.7f, 1.5f, 1.7f) * thick, thick * 0.31f);
                    Part(s < 0 ? ShinL : ShinR, kn, hp); UseSkin(0.92f);
                    Mold(p =>
                    {
                        float d = Sdf.Rod(p, V(x, 0.09f, -0.01f), kn + V(0, 0, 0.004f), thick * 0.62f, thick * 0.86f); d = Sdf.Join(d, Sdf.Egg(p, V(x, kn.y * 0.66f, -thick * 0.35f), V(thick * 0.72f, kn.y * 0.26f, thick * 0.75f)), 0.03f);
                        d = Sdf.Join(d, Sdf.Rod(p, V(x, 0.045f, -0.01f), V(x + s * 0.008f, 0.036f, 0.085f * foot), 0.046f * foot, 0.050f * foot), 0.035f);
                        for (int i = -1; i <= 1; i++) d = Sdf.Join(d, Sdf.Rod(p, V(x + i * 0.036f * foot, 0.032f, 0.09f * foot), V(x + i * 0.046f * foot, 0.024f, 0.155f * foot), 0.026f * foot, 0.022f * foot), 0.012f);
                        return Mathf.Max(d, 0.003f - p.y);
                    }, V(x - 0.12f * foot - thick * 0.4f, -0.02f, -thick * 1.4f - 0.02f), V(x + 0.12f * foot + thick * 0.4f, kn.y + thick * 1.1f, 0.20f * foot), 0.021f * Mathf.Max(1, foot * 0.9f));
                    if (claws <= 0) continue;
                    Use(P.Bone); for (int i = -1; i <= 1; i++) using (K.At(V(x + i * 0.046f * foot, 0.026f, 0.160f * foot), V(78, 0, 0))) K.Turn(6, 0.015f * foot, 0, 0.011f * foot, claws * 0.5f, 0, claws);
                }
            }

            // ---- the trunk ----

            /// Chest, belly and hips in one skin, with folds where the belt pulls the cloth together.
            public void Torso(Color c, float group, float wide = 0.215f, float belly = 1, float shine = 0, bool folds = true, Matter? of = null)
            {
                Part(Body); Use(c, group, shine); if (of.HasValue) K.As(of.Value); float dz = Depth, top = ShoulderY, h = ShoulderY - Hip;
                Mold(p =>
                {
                    float d = Sdf.Egg(p, V(0, Hip + h * 0.74f, 0), V(wide * 1.06f, h * 0.40f, wide * dz * 1.06f));
                    d = Sdf.Join(d, Sdf.Egg(p, V(0, Hip + h * 0.22f, 0.012f), V(wide * 0.92f * belly, h * 0.40f, wide * dz * 0.98f * belly)), 0.12f);
                    d = Sdf.Join(d, Sdf.Egg(p, V(0, Hip - 0.01f, 0), V(wide * 0.94f * belly, 0.085f, wide * dz * 0.96f * belly)), 0.08f);
                    d = Sdf.Join(d, Sdf.Rod(p, V(-ShoulderX * 0.80f, top - 0.005f, 0), V(ShoulderX * 0.80f, top - 0.005f, 0), 0.072f, 0.072f), 0.10f);
                    if (folds) { float a = Mathf.Atan2(p.x, p.z), low = Mathf.Exp(-Mathf.Abs(p.y - Hip - 0.12f) * 9); d += 0.008f * low * Mathf.Sin(a * 11 + p.y * 9) + 0.004f * Mathf.Sin(p.y * 38 + a * 3) * low; }
                    return d;
                }, V(-wide * 1.35f - 0.05f, Hip - 0.12f, -wide * dz * 1.4f - 0.02f), V(wide * 1.35f + 0.05f, top + 0.13f, wide * dz * 1.4f + 0.03f), 0.030f * Mathf.Max(1, wide / 0.24f));
            }

            /// Cloth from the belt to the knees, with folds and a hem. Open at the bottom, seen from both sides.
            public void SkirtCloth(Color c, float group, float length = 0.30f, float r0 = 0.20f, float r1 = 0.27f, int sides = 10, Color? hem = null, float hemGroup = 0, float split = 0)
            {
                Part(Skirt, V(0, Hip + 0.06f, 0)); Use(c, group);
                float top = Hip + 0.08f; int folds = sides - 1; Color paint = K.Paint;
                Vector3 At(float u, float v, float more)
                {
                    float a = 360 * u, down = 1 - v, wave = Mathf.Sin(u * folds * Mathf.PI * 2) + 0.35f * Mathf.Sin(u * (folds * 2 + 3) * Mathf.PI * 2 + 1), r = Lerp(r1, r0, Mathf.Pow(v, 0.8f)) * (1 + 0.075f * wave * down) + more;
                    Vector3 p = Polar(-a, r, top - length * down * (1 + 0.03f * wave)); p.z *= Depth + 0.08f; if (split > 0) p.y += split * length * Mathf.Exp(-p.x * p.x * 260) * down * (p.z > 0 ? 1 : 0); return p;
                }
                K.Sheet(sides * 4, 4, (u, v) => At(u, v, 0), true, (u, v) => P.Mul(paint, (0.80f + 0.26f * v) * (1 + 0.13f * Mathf.Sin(u * folds * Mathf.PI * 2) * (1 - v))));
                if (hem.HasValue) { Use(hem.Value, hemGroup, hemGroup == Trim ? 0.35f : 0); K.Sheet(sides * 4, 1, (u, v) => At(u, 0.02f + v * 0.13f, 0.006f), false); }
            }

            public void Belt(Color c, float radius = 0.205f, bool pouch = false, float height = 0.055f)
            {
                Part(Body); Use(c); float y = Hip + 0.045f;
                using (K.At(V(0, y, 0), Quaternion.identity, V(1, 1, Depth + 0.05f))) K.Turn(18, radius * 0.93f, 0, radius * 1.02f, 0.008f, radius * 1.04f, height * 0.5f, radius * 1.02f, height - 0.008f, radius * 0.93f, height);
                Use(P.Gold, 0, 0.6f); float z = radius * 1.04f * (Depth + 0.05f) + 0.004f;
                Vector3[] f = { V(-0.036f, y - 0.008f, z), V(-0.036f, y + height + 0.008f, z), V(0.036f, y + height + 0.008f, z), V(0.036f, y - 0.008f, z), V(-0.036f, y - 0.008f, z) };
                for (int i = 0; i < 4; i++) K.Beam(f[i], f[i + 1], 0.017f, 0.020f, 0.006f); K.Beam(V(-0.03f, y + height * 0.5f, z + 0.005f), V(0.03f, y + height * 0.5f, z + 0.005f), 0.010f, 0.012f, 0.004f);
                if (!pouch) return;
                Use(P.Mul(P.Leather, 0.9f)); using (K.At(V(radius * 0.72f, y - 0.03f, z * 0.72f), V(0, 42, 0))) { K.Box(default, V(0.095f, 0.10f, 0.055f), 0.022f, 0.9f); Use(P.LeatherDark); K.Box(V(0, 0.026f, 0.012f), V(0.10f, 0.052f, 0.050f), 0.016f); Use(P.Gold, 0, 0.6f); K.Ball(V(0, 0.008f, 0.040f), 0.010f, 6, 4); }
            }

            // ---- arms and hands ----

            public void Arms(Color sleeve, float sleeveGroup, Color fore, float foreGroup, Color hand, float handGroup, float thick = 0.068f, float shine = 0, float foreShine = 0, bool cuff = true)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 sh = Shoulder(s), el = Elbow(s), ha = Hand(s); int seed = s * 5;
                    Part(s < 0 ? ArmL : ArmR, sh); Use(sleeve, sleeveGroup, shine); if (sleeveGroup == FleshGroup && sleeve.Equals(Flesh)) K.As(FleshOf);
                    Mold(p =>
                    {
                        float d = Sdf.Rod(p, el + V(0, -0.012f, 0), sh, thick * 0.94f, thick * 1.18f); d = Sdf.Join(d, Sdf.Ball(p, sh + V(-s * 0.01f, 0.004f, 0), thick * 1.32f), 0.03f);
                        return d + thick * 0.065f * Mathf.Sin((p.y - el.y) * 4.6f / thick + p.x * 22 + seed) * Mathf.Exp(-Mathf.Abs(p.y - el.y - thick * 0.6f) * 0.8f / thick);
                    }, el - V(thick * 1.6f, thick * 1.5f, thick * 1.6f), sh + V(1, 1, 1) * thick * 1.7f, thick * 0.34f);
                    Part(s < 0 ? ForeL : ForeR, el, sh); Use(fore, foreGroup, foreShine); if (foreGroup == FleshGroup && fore.Equals(Flesh)) K.As(FleshOf);
                    Vector3 wrist = ha + V(0, 0.070f * HandSize, 0);
                    Mold(p => Sdf.Join(Sdf.Rod(p, wrist, el, thick * 0.66f, thick * 0.92f), Sdf.Egg(p, Vector3.Lerp(wrist, el, 0.62f), V(thick * 0.98f, (el - wrist).magnitude * 0.42f, thick * 1.0f)), 0.03f), wrist - V(thick * 1.4f, thick * 1.0f, thick * 1.4f), el + V(1, 0.9f, 1) * thick * 1.4f, thick * 0.34f);
                    if (cuff)
                    {
                        Use(P.Mul(fore, foreShine > 0 ? 0.86f : 0.74f), foreGroup, foreShine);
                        Turn1(K, wrist + V(0, 0.004f, 0), 10, thick * 0.60f, 0, thick * 0.92f, 0.006f, thick * 0.96f, 0.030f, thick * 0.74f, 0.038f); Turn1(K, Vector3.Lerp(wrist, el, 0.66f), 10, thick * 0.94f, 0, thick * 1.09f, 0.006f, thick * 1.09f, 0.022f, thick * 0.94f, 0.028f);
                    }
                    Use(hand, handGroup); if (handGroup == Skin || hand.r == Flesh.r && hand.g == Flesh.g) K.As(FleshOf);
                    Fist(ha, s, HandSize);
                }
            }

            /// A closed hand. The fingers go round the Z axis: with the arm bent forward a tool in it stands upright.
            public void Fist(Vector3 at, int s, float k)
            {
                Color paint = K.Paint;
                float F(Vector3 p)
                {
                    p = (p - at) / k; float d = Sdf.Egg(p, V(s * 0.016f, 0.022f, 0), V(0.028f, 0.042f, 0.047f)); d = Sdf.Join(d, Sdf.Rod(p, V(s * 0.004f, 0.045f, 0), V(0, 0.085f, 0), 0.031f, 0.033f), 0.02f); float fingers = 1;
                    for (int i = 0; i < 4; i++)
                    {
                        float z = (i - 1.5f) * 0.0245f, r = i == 0 ? 0.0128f : 0.0142f; Vector3 a = V(s * 0.033f, 0.004f, z), b = V(s * 0.026f, -0.032f, z), c = V(-s * 0.010f, -0.042f, z), e = V(-s * 0.034f, -0.016f, z);
                        fingers = Mathf.Min(fingers, Sdf.Join(Sdf.Rod(p, a, b, r * 1.08f, r), Sdf.Join(Sdf.Rod(p, b, c, r, r), Sdf.Rod(p, c, e, r, r * 0.92f), 0.004f), 0.004f));
                    }
                    d = Sdf.Join(d, fingers, 0.007f); return k * Sdf.Join(d, Sdf.Join(Sdf.Rod(p, V(0, 0.030f, 0.036f), V(-s * 0.026f, 0.010f, 0.056f), 0.018f, 0.0155f), Sdf.Rod(p, V(-s * 0.026f, 0.010f, 0.056f), V(-s * 0.030f, -0.022f, 0.050f), 0.0155f, 0.0135f), 0.006f), 0.010f);
                }
                Mold(F, at - V(0.062f, 0.070f, 0.078f) * k, at + V(0.062f, 0.105f, 0.086f) * k, 0.0125f * k, (p, n) => P.Mul(paint, 0.80f + 0.28f * Mathf.Clamp01(((p.y - at.y) / k + 0.055f) / 0.10f)));
            }

            // ---- the head ----

            public Vector3 HeadMid => V(0, NeckY + 0.225f, 0.02f);

            /// ears: 0 round, 1 long and pointed, -1 none (under a helmet). heavy: how strong jaw and brow are.
            public void Face(Color skin, float group, float r = 0.215f, bool nose = true, float ears = 0, float heavy = 0, Color? iris = null, float noseSize = 1, bool glow = false)
            {
                Part(Head, V(0, NeckY, 0)); Use(skin, group); if (group == Skin || skin.r == Flesh.r) K.As(FleshOf);
                Vector3 m = HeadMid; float k = r / 0.215f; Color paint = K.Paint, eyes = iris ?? P.Hex(0x4A2C18);
                float F(Vector3 w)
                {
                    Vector3 p = (w - m) / k; p.x = Mathf.Abs(p.x);
                    float d = Sdf.Egg(p, V(0, 0.026f, -0.014f), V(0.196f, 0.200f, 0.202f));
                    d = Sdf.Join(d, Sdf.Egg(p, V(0, -0.082f, 0.052f), V(0.142f + 0.030f * heavy, 0.128f, 0.136f)), 0.07f); d = Sdf.Join(d, Sdf.Ball(p, V(0, -0.172f, 0.120f), 0.040f + 0.016f * heavy), 0.055f);
                    d = Sdf.Join(d, Sdf.Ball(p, V(0.084f, -0.052f, 0.126f), 0.052f), 0.045f);                                                                  // cheeks
                    d = Sdf.Cut(d, Sdf.Egg(p, V(0.078f, 0.016f, 0.214f), V(0.046f, 0.034f, 0.040f)), 0.026f);                                                 // the eyes lie deep
                    d = Sdf.Join(d, Sdf.Rod(p, V(0.030f, 0.064f, 0.184f), V(0.112f, 0.062f, 0.150f), 0.018f + 0.010f * heavy, 0.015f + 0.008f * heavy), 0.030f);
                    if (nose) { d = Sdf.Join(d, Sdf.Rod(p, V(0, 0.040f, 0.186f), V(0, -0.034f, 0.214f + 0.018f * noseSize), 0.013f, 0.025f * noseSize), 0.022f); d = Sdf.Join(d, Sdf.Ball(p, V(0.021f * noseSize, -0.043f, 0.204f), 0.0155f * noseSize), 0.012f); }
                    d = Sdf.Cut(d, Sdf.Rod(p, V(0, -0.103f, 0.206f), V(0.052f, -0.095f, 0.176f), 0.0075f, 0.004f), 0.012f); d = Sdf.Join(d, Sdf.Rod(p, V(0, -0.120f, 0.178f), V(0.030f, -0.116f, 0.166f), 0.016f, 0.010f), 0.014f);
                    if (ears == 0) { d = Sdf.Join(d, Sdf.Egg(p, V(0.202f, 0.000f, -0.012f), V(0.020f, 0.052f, 0.036f)), 0.016f); d = Sdf.Cut(d, Sdf.Egg(p, V(0.226f, 0.004f, 0.000f), V(0.014f, 0.032f, 0.020f)), 0.010f); }
                    else if (ears > 0) { Vector3 a = V(0.180f, 0.000f, -0.010f), b = V(0.180f + 0.16f * ears, 0.070f * ears, -0.075f * ears); float t = Mathf.Clamp01(Vector3.Dot(p - a, b - a) / (b - a).sqrMagnitude); Vector3 q = p - a - (b - a) * t; q.z *= 2.3f; q.y *= 0.92f; d = Sdf.Join(d, (q.magnitude - 0.050f * Mathf.Sqrt(Mathf.Max(0, 1 - t)) * (0.7f + 0.9f * t)) * 0.45f, 0.012f); }
                    d = Sdf.Join(d, Sdf.Rod(p, V(0, -0.29f, -0.030f), V(0, -0.10f, -0.012f), 0.086f + 0.02f * heavy, 0.080f + 0.02f * heavy), 0.04f);
                    return d * k;
                }
                Color red = new Color(1.10f, 0.72f, 0.66f), lip = new Color(0.86f, 0.46f, 0.42f);
                K.Keep = 2.4f; Mold(F, m + V(-0.245f - Mathf.Max(0, ears) * 0.17f, -0.31f, -0.235f) * k, m + V(0.245f + Mathf.Max(0, ears) * 0.17f, 0.245f + Mathf.Max(0, ears - 0.8f) * 0.1f, 0.262f) * k, 0.0205f * k, (w, n) =>
                {
                    Vector3 p = (w - m) / k; p.x = Mathf.Abs(p.x); float G(Vector3 c, float q) => Mathf.Exp(-(p - c).sqrMagnitude / (q * q));
                    Color c = P.Mix(Color.white, red, 0.60f * G(V(0.096f, -0.045f, 0.165f), 0.052f) + 0.40f * G(V(0, -0.036f, 0.235f), 0.035f) + (ears >= 0 ? 0.5f * G(V(0.225f, 0, 0), 0.05f) : 0));
                    c = P.Mix(c, lip, 0.75f * Mathf.Exp(-Mathf.Pow((p.y + 0.108f) / 0.013f, 2) - Mathf.Pow(p.x / 0.046f, 4)) * (p.z > 0.1f ? 1 : 0)); c = P.Mul(c, 1 - 0.34f * G(V(0.078f, 0.016f, 0.186f), 0.036f) - (p.y < -0.17f && p.z < 0.12f ? 0.16f : 0));
                    return new Color(paint.r * c.r, paint.g * c.g, paint.b * c.b, 1);
                });
                K.Keep = 1; Eyes(m, k, eyes, glow);
            }

            public void Eyes(Vector3 m, float k, Color iris, bool glow = false, float apart = 0.077f, float up = 0.014f, float front = 0.160f, float size = 1)
            {
                float keep = K.Keep; K.Keep = 8;
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 e = m + V(s * apart, up, front) * k; float r = 0.0335f * k * size;
                    if (glow) { Use(iris, 0, 0, 1); K.Ball(e, V(r * 1.1f, r * 0.95f, r), 10, 6); continue; }
                    Use(P.Hex(0xF3EDE2), 0, 0.2f); K.As(Matter.None); K.Ball(e, r, 10, 6);
                    Use(iris, 0, 0.3f); K.As(Matter.None); K.Ball(e + V(-s * 0.003f, -0.001f, 0.0165f) * k, V(0.0195f, 0.0215f, 0.0190f) * k * size, 9, 5);
                    Use(P.Black, 0, 0.3f); K.As(Matter.None); K.Ball(e + V(-s * 0.0035f, -0.001f, 0.0245f) * k, V(0.0115f, 0.0135f, 0.0125f) * k * size, 7, 4);
                    Use(Color.white, 0, 0, 0.8f); K.Ball(e + V(-0.007f, 0.009f, 0.0345f) * k, 0.0045f * k * size, 5, 3);
                }
                K.Keep = keep;
            }

            public void Brows(float tilt = 0, float thick = 1)
            {
                Part(Head, V(0, NeckY, 0)); UseHair(0.9f); Vector3 m = HeadMid; K.Keep = 3;
                for (int s = -1; s <= 1; s += 2) K.Tube(new[] { m + V(s * 0.030f, 0.062f - tilt * 0.0012f, 0.205f), m + V(s * 0.075f, 0.078f, 0.194f), m + V(s * 0.118f, 0.060f + tilt * 0.0010f, 0.158f) }, t => (0.0135f - 0.006f * t) * thick, 6, null, 0.7f);
                K.Keep = 1;
            }

            // Thick locks of hair: deep lines that run from the crown down.
            static float Locks(Vector3 p, float n, float deep) { float a = Mathf.Atan2(p.x, p.z - 0.02f); return deep * (Mathf.Abs(Mathf.Sin(a * n * 0.5f + p.y * 7 + 0.7f * Mathf.Sin(p.y * 17))) - 0.6f); }

            /// Hair: thick locks over the skull, open in front. low is kept from the first version: how far it comes down (0.34 far, 0.40 less).
            public void HairCap(float r = 0.235f, float low = 0.36f, float back = 0)
            {
                Part(Head, V(0, NeckY, 0)); UseHair(); Vector3 m = HeadMid; float k = (r - 0.012f) / 0.223f, down = -0.10f - (0.40f - low) * 1.6f - back; Color paint = K.Paint;
                Mold(w =>
                {
                    Vector3 p = (w - m) / k; float d = Sdf.Egg(p, V(0, 0.034f, -0.022f), V(0.216f, 0.216f, 0.222f)); if (back > 0) d = Sdf.Join(d, Sdf.Rod(p, V(0, 0, -0.10f), V(0, down * 0.86f, -0.12f), 0.15f, 0.10f), 0.06f);
                    d -= Locks(p, 13, 0.013f); d = Sdf.Cut(d, Sdf.Egg(p, V(0, -0.085f, 0.185f), V(0.166f, 0.186f + 0.02f * Mathf.Sin(p.x * 46), 0.175f)), 0.018f);
                    return Sdf.Cut(d, (p.y - down - 0.012f * Mathf.Sin(p.x * 60)) * 0.9f + Mathf.Max(0, p.z) * 0.5f, 0.02f) * k;
                }, m + V(-0.25f, down - 0.05f, -0.27f) * k, m + V(0.25f, 0.285f, 0.235f) * k, 0.0235f * k, (w, n) => { float l = Locks((w - m) / k, 13, 1); return P.Mul(paint, 0.80f + 0.50f * (l + 0.6f)); });
            }

            public void Beard(float length = 0.20f, float wide = 1, bool moustache = true)
            {
                Part(Head, V(0, NeckY, 0)); UseHair(); Vector3 m = HeadMid; Color paint = K.Paint;
                Mold(w =>
                {
                    Vector3 p = w - m; float d = Sdf.Egg(p, V(0, -0.115f, 0.070f), V(0.158f * wide, 0.085f, 0.118f)); d = Sdf.Join(d, Sdf.Rod(p, V(0, -0.14f, 0.115f), V(0, -0.14f - length, 0.125f), 0.092f * wide, 0.024f), 0.05f); d -= Locks(p + V(0, 0, 0.02f), 14, 0.012f);
                    d = Sdf.Cut(d, Sdf.Egg(p, V(0, -0.098f, 0.205f), V(0.052f, 0.014f, 0.055f)), 0.014f); return Sdf.Cut(d, -(p.y + 0.052f) * 0.9f + Mathf.Max(0, Mathf.Abs(p.x) - 0.11f) * -1.6f, 0.02f) * 0.9f;
                }, m + V(-0.20f * Mathf.Max(1, wide), -0.20f - length, -0.08f), m + V(0.20f * Mathf.Max(1, wide), 0.04f, 0.27f), 0.023f, (w, n) => P.Mul(paint, 0.80f + 0.50f * (Locks(w - m + V(0, 0, 0.02f), 14, 1) + 0.6f)));
                if (moustache) for (int s = -1; s <= 1; s += 2) K.Tube(new[] { m + V(s * 0.004f, -0.068f, 0.222f), m + V(s * 0.050f, -0.082f, 0.208f), m + V(s * 0.098f, -0.118f, 0.172f) }, t => 0.024f * (1.08f - t * 0.85f), 7);
            }

            // ---- armour and cloth ----

            /// Shoulder plates in two layers with a rolled edge.
            public void Pads(Color c, float group, float r, float shine, Color? rim = null)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Part(s < 0 ? ArmL : ArmR, Shoulder(s));
                    using (K.At(Shoulder(s) + V(s * 0.022f, 0.0f, 0), V(0, 0, -s * 24)))
                        for (int l = 1; l >= 0; l--)
                        {
                            Use(P.Mul(c, 1 - l * 0.10f), group, shine); float q = r * (1 - l * 0.02f), y = -l * r * 0.42f;
                            K.Turn(14, q * 1.03f, y - q * 0.22f, q * 1.00f, y + q * 0.05f, q * 0.86f, y + q * 0.50f, q * 0.52f, y + q * 0.84f, 0, y + q * 0.97f);
                            Use(rim ?? P.Mul(c, 1.15f), rim.HasValue ? 0 : group, Mathf.Max(shine, 0.5f)); K.Turn(14, q * 1.00f, y - q * 0.25f, q * 1.09f, y - q * 0.23f, q * 1.10f, y - q * 0.14f, q * 1.02f, y - q * 0.10f);
                        }
                }
            }

            public void Cloak(Color c, float group, float length = 0.85f, float w0 = 0.20f, float w1 = 0.33f, float back = 0, bool collar = true)
            {
                Part(Cape, V(0, ShoulderY + 0.03f, -0.13f)); Use(c, group); Color paint = K.Paint;
                float top = ShoulderY + 0.04f;
                K.Sheet(16, 7, (u, v) => V(Lerp(-1, 1, 1 - u) * Lerp(w1, w0, v), top - length * (1 - v) * (1 + 0.025f * Mathf.Sin(u * 19)), -0.155f - back * (1 - Mathf.Pow(v, 6)) - 0.05f * (1 - v) - 0.042f * Mathf.Sin(u * Mathf.PI * 5) * (1 - v * 0.8f) + 0.06f * Mathf.Pow(Mathf.Abs(u * 2 - 1), 2)), true, (u, v) => P.Mul(paint, (0.76f + 0.3f * v) * (1 - 0.15f * Mathf.Sin(u * Mathf.PI * 5) * (1 - v * 0.8f))));
                if (!collar) return;
                Part(Body); Use(P.Mul(c, 0.92f), group);
                K.Tube(new[] { V(-w0 * 0.95f, top - 0.005f, -0.05f), V(-w0 * 0.55f, top + 0.045f, -0.115f), V(0, top + 0.055f, -0.135f), V(w0 * 0.55f, top + 0.045f, -0.115f), V(w0 * 0.95f, top - 0.005f, -0.05f) }, t => 0.034f, 8);
            }

            // ---- things in the hands. Grip at the hand, upright along Y ----

            public void InHand(int side) => Part(side < 0 ? ToolL : ToolR, Hand(side), Shoulder(side));

            public void RoundShield(Color face, float group, Color rim, float r = 0.27f, bool star = true)
            {
                InHand(-1);
                using (K.At(Hand(-1) + V(-0.080f, 0.04f, 0.02f), V(0, 0, 90)))
                {
                    Use(face, group); K.As(Matter.Wood); K.Turn(20, 0, -0.004f, r * 0.93f, 0.0f, r * 0.95f, 0.02f, r * 0.72f, 0.043f, r * 0.40f, 0.060f, 0, 0.066f);
                    Use(rim, 0, 0.55f); K.Turn(20, r * 0.90f, -0.012f, r * 1.02f, -0.008f, r * 1.06f, 0.012f, r * 1.02f, 0.034f, r * 0.89f, 0.040f);
                    K.Turn(14, r * 0.34f, 0.052f, r * 0.33f, 0.072f, r * 0.24f, 0.080f, r * 0.22f, 0.100f, r * 0.12f, 0.124f, 0, 0.130f);
                    for (int i = 0; i < 8; i++) K.Ball(Polar(i * 45 + 22, r * 0.965f, 0.034f), V(0.012f, 0.009f, 0.012f), 6, 3, 0.5f, 1);
                    if (star) for (int i = 0; i < 4; i++) using (K.At(V(0, 0.036f, 0), V(0, i * 90, 0))) using (K.At(V(0, 0, r * 0.62f), V(14, 0, 0))) K.Box(default, V(0.022f, 0.020f, r * 0.52f), 0.006f);
                }
            }
        }

        // Turned part at a place, for shorter lines above.
        static void Turn1(this Kit k, Vector3 at, int sides, params float[] profile) { using (k.At(at)) k.Turn(sides, profile); }
        static void Plate2(this Kit k, Vector3 at, Vector2[] outline, float thick, float bevel) { using (k.At(at)) k.Plate(outline, thick, bevel); }

        /// Sword: grip with a leather winding, guard with knobs, blade with a groove.
        static void Blade(Doll d, Vector3 hand, float length, float width, Color steel, Color? guard = null)
        {
            var k = d.K; Color gold = guard ?? P.Gold;
            d.Use(P.LeatherDark); k.Cylinder(hand + V(0, -0.09f, 0), hand + V(0, 0.07f, 0), 0.021f, 0.023f, 8); for (int i = 0; i < 4; i++) k.Turn1(hand + V(0, -0.075f + i * 0.038f, 0), 8, 0.020f, 0, 0.0275f, 0.006f, 0.020f, 0.014f);
            d.Use(gold, 0, 0.65f); k.Tube(new[] { hand + V(0, 0.105f, -0.13f), hand + V(0, 0.088f, -0.06f), hand + V(0, 0.083f, 0), hand + V(0, 0.088f, 0.06f), hand + V(0, 0.105f, 0.13f) }, t => 0.017f + 0.010f * Mathf.Pow(Mathf.Abs(t * 2 - 1), 4), 8); k.Ball(hand + V(0, -0.110f, 0), 0.034f, 10, 6); k.Box(hand + V(0, 0.090f, 0), V(0.050f, 0.050f, 0.070f), 0.016f);
            d.Use(steel, 0, 0.85f); float w = width * 0.5f, y0 = 0.10f, y1 = 0.10f + length;
            using (k.At(hand, V(0, 90, 0)))
            {
                k.Plate(Kit.Pts(-w, y0, -w * 1.06f, y1 * 0.80f, -w * 0.62f, y1 * 0.93f, 0, y1, w * 0.62f, y1 * 0.93f, w * 1.06f, y1 * 0.80f, w, y0), 0.032f, 0.015f, q => P.Mul(steel, 0.85f + 0.35f * q.y / y1));
                d.Use(P.Mul(steel, 0.62f), 0, 0.6f); k.Box(V(0, y0 + length * 0.34f, 0), V(width * 0.16f, length * 0.62f, 0.0345f), 0.003f);
            }
        }

        static void Pole(Doll d, Vector3 hand, float down, float up, float r, Color c, bool winding = true)
        {
            d.Use(c); d.K.Cylinder(hand + V(0, -down, 0), hand + V(0, up, 0), r, r * 0.94f, 8, r * 0.3f);
            if (winding) { d.Use(P.LeatherDark); d.K.Turn1(hand, 8, r * 0.9f, -0.075f, r * 1.25f, -0.070f, r * 1.25f, 0.070f, r * 0.9f, 0.075f); }
        }

        /// A leaf-shaped point with a middle rib and a socket.
        static void Point(Doll d, Vector3 at, float length, float width, Color steel, float shine = 0.85f)
        {
            var k = d.K; d.Use(P.Mul(steel, 0.8f), 0, shine * 0.8f); k.Turn1(at, 9, 0.030f, -0.10f, 0.034f, -0.09f, 0.026f, 0.02f, 0.012f, length * 0.4f);
            d.Use(steel, 0, shine); float w = width * 0.5f;
            using (k.At(at, V(0, 90, 0))) k.Plate(Kit.Pts(-w * 0.25f, 0, -w * 0.86f, length * 0.16f, -w, length * 0.30f, -w * 0.62f, length * 0.62f, 0, length, w * 0.62f, length * 0.62f, w, length * 0.30f, w * 0.86f, length * 0.16f, w * 0.25f, 0), 0.034f, 0.016f);
        }

        /// A small flag that flies back from a pole.
        static void Pennon(Doll d, Vector3 at, float length, float high, float group = Team, Color? c = null)
        {
            d.Use(c ?? Color.white, group); Color paint = d.K.Paint;
            d.K.Sheet(8, 3, (u, v) => at + V(0.028f * Mathf.Sin(u * 7) * u, -(1 - v) * Lerp(high, high * 0.30f, u) - 0.05f * u, -0.02f - u * length), true, (u, v) => P.Mul(paint, 0.92f + 0.18f * Mathf.Cos(u * 7)));
        }

        /// Helmet bowl with rim, ribs and rivets. Built round the middle of the head.
        static void Helmet(Doll d, Color steel, float shine, Color rib, float ribGroup, float r = 0.243f, bool noseGuard = true, bool cheeks = true)
        {
            var k = d.K; Vector3 m = d.HeadMid; d.Part(Head, V(0, d.NeckY, 0)); float q = r / 0.243f;
            using (k.At(m + V(0, 0.0f, -0.012f), Quaternion.Euler(-7, 0, 0), V(q, q, q)))
            {
                d.Use(steel, 0, shine); k.Turn(20, 0.236f, 0.040f, 0.240f, 0.090f, 0.228f, 0.150f, 0.196f, 0.207f, 0.142f, 0.250f, 0.070f, 0.276f, 0, 0.284f);
                d.Use(rib, ribGroup, 0.55f); k.Turn(20, 0.234f, 0.026f, 0.262f, 0.030f, 0.266f, 0.058f, 0.258f, 0.084f, 0.236f, 0.090f);
                k.Tube(new[] { V(0, 0.09f, 0.246f), V(0, 0.180f, 0.215f), V(0, 0.252f, 0.140f), V(0, 0.290f, 0), V(0, 0.252f, -0.140f), V(0, 0.180f, -0.215f), V(0, 0.09f, -0.246f) }, t => 0.021f, 6);
                d.Use(steel, 0, shine); for (int i = 0; i < 12; i++) k.Ball(Polar(i * 30 + 15, 0.264f, 0.057f), 0.011f, 6, 3);
                if (noseGuard) k.Plate2(V(0, 0, 0.252f), Kit.Pts(-0.022f, 0.06f, -0.018f, -0.02f, -0.027f, -0.085f, 0, -0.10f, 0.027f, -0.085f, 0.018f, -0.02f, 0.022f, 0.06f), 0.026f, 0.009f);
                if (cheeks) for (int s = -1; s <= 1; s += 2) using (k.At(V(s * 0.212f, -0.035f, 0.070f), V(0, s * 68, 0))) k.Plate(Kit.Pts(-0.062f, 0.085f, -0.055f, -0.05f, -0.010f, -0.120f, 0.040f, -0.075f, 0.050f, 0.02f, 0.062f, 0.085f), 0.026f, 0.010f);
            }
        }
    }
}
