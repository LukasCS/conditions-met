// Ysmere, 2.6 m tall: robe, hair with small lights, calm face, forearms that turn to grey glass, seven lights behind her.
// The skin of the face is clay (Kit.Clay), the rest are sheets and tubes. Bones have no turn in the rest pose, so every angle is easy to read.
using System;
using System.Collections.Generic;
using CM.Core;
using UnityEngine;
using static CM.Art.Num;

namespace CM.Art
{
    internal static class Goddess
    {
        public const float EyeStand = 2.42f, EyeKneel = 1.45f, HandSize = 1.42f;
        public const int Chains = 9, Links = 5, Ring = 8, CracksPerArm = 9;
        public static readonly Vector3 Hips = V(0, 1.38f, 0), Spine = V(0, 1.55f, 0), Chest = V(0, 1.80f, -0.01f), Neck = V(0, 2.12f, -0.03f), Head = V(0, 2.26f, -0.03f), Eye = V(0.0455f, EyeStand, 0.074f), Mouth = V(0, 2.332f, 0.125f);
        const float EyeR = 0.0325f;

        /// Place of a point of the rest pose, seen from the bone of the head.
        public static Vector3 HeadTo(Vector3 p) => p - Head;
        public static Vector3 Shoulder(int s) => V(s * 0.215f, 2.005f, -0.03f);
        public static Vector3 Elbow(int s) => V(s * 0.330f, 1.635f, -0.05f);
        public static Vector3 WristAt(int s) => V(s * 0.375f, 1.310f, 0.03f);
        public static Quaternion HandRest(int s) => Quaternion.LookRotation(WristAt(s) - Elbow(s), V(s, 0, 0));

        public static Vector3 HemAt(int i) => Polar(i * 360f / Ring, 0.42f, 0.02f);
        public static Vector3 MidAt(int i) => Polar(i * 360f / Ring, 0.31f, 0.72f);

        // ---- robe ----

        // height, half width, half depth, how far the middle lies in front
        static readonly float[] Cut =
        {
            0.012f,0.490f,0.500f,-0.04f, 0.16f,0.440f,0.450f,-0.04f, 0.40f,0.385f,0.390f,-0.035f, 0.72f,0.325f,0.325f,-0.02f, 1.05f,0.272f,0.262f,-0.01f, 1.30f,0.238f,0.215f,-0.012f, 1.46f,0.190f,0.160f,-0.004f,
            1.56f,0.172f,0.140f,0, 1.68f,0.184f,0.152f,0.002f, 1.80f,0.204f,0.165f,0, 1.92f,0.214f,0.150f,-0.012f, 2.015f,0.200f,0.120f,-0.026f, 2.085f,0.146f,0.096f,-0.032f, 2.135f,0.092f,0.082f,-0.034f, 2.19f,0.074f,0.074f,-0.034f
        };

        static float At(float y, int column)
        {
            int n = Cut.Length / 4, i = 0; while (i < n - 2 && y > Cut[(i + 1) * 4]) i++;
            float t = Mathf.Clamp01((y - Cut[i * 4]) / (Cut[i * 4 + 4] - Cut[i * 4]));
            float a = Cut[Mathf.Max(0, i - 1) * 4 + column], b = Cut[i * 4 + column], c = Cut[i * 4 + 4 + column], d = Cut[Mathf.Min(n - 1, i + 2) * 4 + column];
            return 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
        }

        // Surface of the robe. deg 0 = front. more = distance above the cloth.
        static Vector3 Robe(float deg, float y, float more)
        {
            float a = deg * Mathf.Deg2Rad, sin = Mathf.Sin(a), cos = Mathf.Cos(a);
            float loose = Mathf.Clamp01((1.42f - y) / 1.42f);
            float fold = (Mathf.Sin(a * 11 + 0.6f + 0.9f * Mathf.Sin(y * 2.1f)) * 0.6f + Mathf.Sin(a * 17 - y * 1.3f) * 0.4f) * 0.034f * Mathf.Pow(loose, 0.8f) + 0.004f * Mathf.Sin(a * 14 + y * 9) * Mathf.Clamp01(1 - Mathf.Abs(y - 1.62f) * 4);
            float bust = 0;
            if (y > 1.62f && y < 2.0f) for (int s = -1; s <= 1; s += 2) { float dx = (deg - s * 27) / 27, dy = (y - 1.80f) / 0.085f; bust += 0.030f * Mathf.Exp(-(dx * dx + dy * dy)); }
            float w = At(y, 1) + fold + more, d = At(y, 2) + fold + more + bust;
            return V(sin * w, y, cos * d + At(y, 3));
        }

        static readonly Color Ivory = P.Hex(0xF3E7D2), Dusk = P.Hex(0x39477F), DuskLight = P.Hex(0x7C88C0), GoldTrim = P.Hex(0xE8BE5C), SkinC = P.Hex(0xEBC3A6), HairRoot = P.Hex(0x3C4384), HairMid = P.Hex(0x6E86D0), HairTip = P.Hex(0xD3ECFF);

        static Color RobeColour(float deg, float y)
        {
            Color c = P.Mix(Dusk, Ivory, Ease((y - 0.05f) / 0.95f));
            float a = deg * Mathf.Deg2Rad, fold = Mathf.Sin(a * 11 + 0.6f + 0.9f * Mathf.Sin(y * 2.1f));
            c = P.Mix(c, P.Mul(P.Mix(c, Dusk, 0.35f), 0.72f), Mathf.Clamp01(-fold) * 0.62f * Mathf.Clamp01((1.45f - y) * 1.6f));
            return P.Mix(c, P.Mul(c, 0.8f), Mathf.Clamp01(1 - Mathf.Abs(y - 1.50f) / 0.12f) * 0.5f);
        }

        // ---- weights ----

        sealed class Rig
        {
            public readonly List<Bone> Bones = new List<Bone>();
            public int this[string n] => Bones.FindIndex(b => b.Name == n);
            public int Add(string name, string parent, Vector3 at) { Bones.Add(new Bone { Name = name, Parent = parent == null ? -1 : this[parent], Pos = at }); return Bones.Count - 1; }
        }

        static BoneWeight One(int a) => new BoneWeight { boneIndex0 = a, weight0 = 1 };
        static BoneWeight Two(int a, int b, float t) => new BoneWeight { boneIndex0 = a, weight0 = 1 - t, boneIndex1 = b, weight1 = t };

        // ---- the hair ----

        // Middle line of one of the nine bundles that the hair hangs on. 0..6 = back from her left to her right, 7 and 8 = in front of the shoulders.
        public static Vector3 ChainAt(int c, float t)
        {
            if (c >= 7)
            {
                float s = c == 7 ? -1 : 1;
                Vector3[] f = { V(s * 0.104f, 2.50f, 0.028f), V(s * 0.146f, 2.26f, 0.030f), V(s * 0.165f, 2.05f, 0.115f), V(s * 0.155f, 1.86f, 0.215f), V(s * 0.170f, 1.66f, 0.245f) };
                return Curve(f, t);
            }
            float x = (c - 3) / 3f, back = 1 - 0.35f * x * x;
            Vector3[] p = { V(x * 0.125f, 2.47f, -0.09f - 0.05f * back), V(x * 0.200f, 2.16f, -0.12f - 0.10f * back), V(x * 0.290f, 1.80f, -0.15f - 0.15f * back), V(x * 0.390f, 1.42f, -0.17f - 0.21f * back), V(x * 0.560f, 1.08f, -0.19f - 0.26f * back) };
            return Curve(p, t);
        }

        static Vector3 Curve(Vector3[] p, float t)
        {
            float f = Mathf.Clamp01(t) * (p.Length - 1); int i = Mathf.Min(p.Length - 2, (int)f); f -= i;
            Vector3 a = p[Math.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Math.Min(p.Length - 1, i + 2)];
            return 0.5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f * f * f);
        }

        // ---- the face ----

        static float Skull(Vector3 p)
        {
            p.x = Mathf.Abs(p.x); p.y -= EyeStand;                       // both sides are the same, 0 = height of the eyes
            float d = Sdf.Egg(p, V(0, 0.046f, -0.018f), V(0.116f, 0.138f, 0.134f));
            d = Sdf.Join(d, Sdf.Egg(p, V(0, -0.040f, 0.030f), V(0.090f, 0.108f, 0.084f)), 0.040f);
            d = Sdf.Join(d, Sdf.Egg(p, V(0, -0.128f, 0.074f), V(0.029f, 0.022f, 0.026f)), 0.050f);          // chin
            d = Sdf.Join(d, Sdf.Ball(p, V(0.050f, -0.044f, 0.070f), 0.036f), 0.030f);                      // cheek
            d = Sdf.Cut(d, Sdf.Egg(p, V(0.046f, 0.000f, 0.124f), V(0.034f, 0.020f, 0.026f)), 0.022f);      // place of the eye
            d = Sdf.Join(d, Sdf.Rod(p, V(0.012f, 0.026f, 0.108f), V(0.062f, 0.030f, 0.088f), 0.010f, 0.008f), 0.018f);     // brow
            d = Sdf.Join(d, Sdf.Rod(p, V(0, 0.012f, 0.108f), V(0, -0.044f, 0.131f), 0.0065f, 0.0088f), 0.014f);            // nose
            d = Sdf.Join(d, Sdf.Ball(p, V(0, -0.0475f, 0.1335f), 0.0098f), 0.006f);
            d = Sdf.Join(d, Sdf.Ball(p, V(0.0098f, -0.0510f, 0.1225f), 0.0062f), 0.006f);
            d = Sdf.Join(d, Sdf.Egg(p, V(0, -0.0800f, 0.1105f), V(0.026f, 0.0085f, 0.0115f)), 0.012f);     // lips
            d = Sdf.Join(d, Sdf.Egg(p, V(0, -0.0955f, 0.1090f), V(0.021f, 0.0085f, 0.0120f)), 0.010f);
            d = Sdf.Join(d, Sdf.Egg(p, V(0.114f, -0.014f, -0.012f), V(0.011f, 0.031f, 0.019f)), 0.008f);     // ear
            d = Sdf.Join(d, Sdf.Rod(p, V(0, -0.10f, -0.030f), V(0, -0.33f, -0.045f), 0.0530f, 0.0640f), 0.040f);         // neck
            return Sdf.Join(d, Sdf.Egg(p, V(0.055f, -0.395f, -0.03f), V(0.135f, 0.045f, 0.068f)), 0.05f);  // shoulders under the collar
        }

        static Vector3 OnFace(float x, float y, float more = 0)
        {
            Vector3 p = V(x, y, 0.20f); for (int i = 0; i < 40; i++) p.z -= Skull(p) * 0.85f; p.z += more; return p;
        }

        // ---- everything together ----

        public static Model Make(string id)
        {
            var k = new Kit { Grain = 9 };
            var rig = new Rig();
            rig.Add("Root", null, default); int hips = rig.Add("Hips", "Root", Hips), spine = rig.Add("Spine", "Hips", Spine), chest = rig.Add("Chest", "Spine", Chest), neck = rig.Add("Neck", "Chest", Neck), head = rig.Add("Head", "Neck", Head);
            int jaw = rig.Add("Jaw", "Head", V(0, 2.37f, 0.02f)), mouth = rig.Add("Mouth", "Head", Mouth);
            var eye = new int[2]; var lid = new int[2]; var upper = new int[2]; var fore = new int[2]; var hand = new int[2];
            for (int i = 0; i < 2; i++)
            {
                int s = i * 2 - 1; string n = i == 0 ? "L" : "R"; Vector3 e = V(s * Eye.x, Eye.y, Eye.z);
                eye[i] = rig.Add("Eye" + n, "Head", e); lid[i] = rig.Add("Lid" + n, "Head", e);
                upper[i] = rig.Add("UpperArm" + n, "Chest", Shoulder(s)); fore[i] = rig.Add("ForeArm" + n, "UpperArm" + n, Elbow(s)); hand[i] = rig.Add("Hand" + n, "ForeArm" + n, WristAt(s));
            }
            int hem = rig.Bones.Count; for (int i = 0; i < Ring; i++) rig.Add("Hem" + i, "Root", HemAt(i));
            int mid = rig.Bones.Count; for (int i = 0; i < Ring; i++) rig.Add("Mid" + i, "Root", MidAt(i));
            int hair = rig.Bones.Count; for (int c = 0; c < Chains; c++) for (int l = 0; l < Links; l++) rig.Add("Hair" + c + "." + l, l == 0 ? "Head" : "Hair" + c + "." + (l - 1), ChainAt(c, l / (float)Links));

            BoneWeight Torso(float y)
            {
                if (y < 1.38f) return One(hips);
                if (y < 1.55f) return Two(hips, spine, Ease((y - 1.40f) / 0.13f));
                if (y < 1.80f) return Two(spine, chest, Ease((y - 1.58f) / 0.18f));
                return y < 2.08f ? One(chest) : Two(chest, neck, Ease((y - 2.08f) / 0.07f));
            }
            BoneWeight Skirt(Vector3 p)
            {
                if (p.y > 1.30f) return Torso(p.y);
                float a = Mathf.Repeat(Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg / (360f / Ring), Ring); int i = (int)a % Ring, j = (i + 1) % Ring; float t = a - (int)a;
                if (p.y < 0.72f) { float v = Mathf.Clamp01(p.y / 0.72f); return new BoneWeight { boneIndex0 = hem + i, weight0 = (1 - t) * (1 - v), boneIndex1 = hem + j, weight1 = t * (1 - v), boneIndex2 = mid + i, weight2 = (1 - t) * v, boneIndex3 = mid + j, weight3 = t * v }; }
                float h = Ease((p.y - 0.72f) / 0.56f);
                return new BoneWeight { boneIndex0 = mid + i, weight0 = (1 - t) * (1 - h), boneIndex1 = mid + j, weight1 = t * (1 - h), boneIndex2 = hips, weight2 = h };
            }
            BoneWeight HairAt(int c0, int c1, float mix, float t)
            {
                float f = Mathf.Clamp(t * Links - 0.5f, 0, Links - 1.001f); int l = (int)f; f -= l;
                return new BoneWeight { boneIndex0 = hair + c0 * Links + l, weight0 = (1 - mix) * (1 - f), boneIndex1 = hair + c0 * Links + l + 1, weight1 = (1 - mix) * f, boneIndex2 = hair + c1 * Links + l, weight2 = mix * (1 - f), boneIndex3 = hair + c1 * Links + l + 1, weight3 = mix * f };
            }

            // What is sewn on the skirt lies a little higher than the cloth but moves with the weights of the cloth below it.
            // Kneeling lays the cloth almost flat, and then only this height keeps bands and stars above it.
            float Rise(float y) => 0.024f * Ease((1.30f - y) / 0.25f);
            Vector3 Sewn(float deg, float y, float more) => Robe(deg, y, more) + V(0, Rise(y), 0);
            BoneWeight Below(Vector3 p) => Skirt(p - V(0, Rise(p.y - Rise(p.y)), 0));

            // Robe, with a hem of gold and stars that thin out upwards.
            k.Bone = Skirt; k.Use(Ivory); k.As(Matter.Cloth);
            float Up(float v) => v < 0.5f ? Lerp(0.012f, 1.30f, Mathf.Pow(v / 0.5f, 0.95f)) : Lerp(1.30f, 2.160f, (v - 0.5f) / 0.5f);
            k.Sheet(66, 32, (u, v) => Robe(180 - u * 360, Up(v), 0), false, (u, v) => RobeColour(180 - u * 360, Up(v)));
            k.Sheet(30, 1, (u, v) => { Vector3 o = Robe(180 - u * 360, 2.160f, 0), c = V(0, 2.150f, -0.036f); return v < 0.5f ? o : c + (o - c) * 0.80f; }, false, (u, v) => P.Mul(Ivory, 0.75f));       // edge of the neck opening
            k.Use(GoldTrim, 0.7f); k.As(Matter.Cloth); k.Sheet(66, 1, (u, v) => Robe(180 - u * 360, Lerp(0.014f, 0.052f, v), 0.004f), false); k.Sheet(66, 1, (u, v) => Robe(180 - u * 360, Lerp(0.078f, 0.090f, v), 0.004f), false);
            for (int i = 0; i < 46; i++)
            {
                float deg = Hash(i, 3) * 360, y = 0.13f + 0.72f * Mathf.Pow(Hash(i, 4), 1.7f), size = Lerp(0.017f, 0.007f, (y - 0.13f) / 0.72f) * (0.7f + 0.6f * Hash(i, 5));
                Vector3 p = Sewn(deg, y, 0.003f), out1 = (Robe(deg, y, 0.003f) - V(0, y, -0.02f)).normalized; var w = Below(p); k.Bone = q => w;
                k.Use(P.Hex(0xFFE9B0), 0.3f, 0.55f); using (k.At(p, Quaternion.LookRotation(-out1, Vector3.up) * Quaternion.Euler(0, 0, Hash(i, 6) * 40))) k.Plate(Room.Star(4, size, size * 0.32f), 0.002f);
            }
            k.Bone = Skirt;
            // Stole: two bands from the shoulders to the hem, sewn with gold.
            for (int s = -1; s <= 1; s += 2)
            {
                float Mid(float y) => s * Lerp(12.5f, 25f, Ease((y - 1.35f) / 0.70f)) * (y < 0.9f ? Lerp(0.82f, 1, y / 0.9f) : 1);
                float Half(float y) => 0.034f / Mathf.Max(0.05f, At(y, 1)) * Mathf.Rad2Deg * (y < 1.2f ? Lerp(1.35f, 1, y / 1.2f) : 1);
                float H(float v) => Lerp(0.30f, 2.055f, v);
                k.Bone = Below; k.Use(Dusk, 0.1f); k.As(Matter.Cloth); k.Sheet(4, 34, (u, v) => Sewn(Mid(H(v)) - (u - 0.5f) * 2 * Half(H(v)), H(v), 0.0075f), false, (u, v) => P.Mix(P.Hex(0x2C3568), P.Hex(0x4B5CA8), v));
                k.Use(GoldTrim, 0.75f); k.As(Matter.Cloth); for (int e = -1; e <= 1; e += 2) k.Sheet(1, 34, (u, v) => Sewn(Mid(H(v)) + e * Half(H(v)) - (u - 0.5f) * 0.20f * Half(H(v)), H(v), 0.0100f), false);
                for (int i = 0; i < 9; i++)
                {
                    float y = 0.42f + i * 0.115f; Vector3 p = Sewn(Mid(y), y, 0.011f); var w = Below(p); k.Bone = q => w;
                    k.Use(GoldTrim, 0.7f, 0.12f); using (k.At(p, Quaternion.LookRotation(-V(Mathf.Sin(Mid(y) * Mathf.Deg2Rad), 0, Mathf.Cos(Mid(y) * Mathf.Deg2Rad))))) k.Plate(Room.Star(i % 2 == 0 ? 8 : 4, 0.022f, 0.009f), 0.003f);
                    k.Bone = Below;
                }
                k.Use(GoldTrim, 0.5f); for (int i = 0; i < 6; i++) { float y = 0.30f, deg = Mid(y) + (i - 2.5f) * 0.36f * Half(y); k.Tube(0.0045f, 4, Sewn(deg, y, 0.008f), Sewn(deg, y - 0.055f, 0.008f)); }
            }
            k.Bone = Skirt;
            // Belt: a gold cord, twice around, one end hangs down.
            k.Use(GoldTrim, 0.6f);
            for (int r = 0; r < 2; r++) { var path = new Vector3[33]; for (int i = 0; i < 33; i++) path[i] = Robe(i * 11.25f, 1.475f + r * 0.022f + 0.012f * Mathf.Cos(i * 11.25f * Mathf.Deg2Rad), 0.010f); k.Tube(path, t => 0.0105f, 6, null, 1, Vector3.up, false); }
            for (int s = 0; s < 2; s++) { float len = 0.62f - s * 0.10f; var path = new Vector3[9]; for (int i = 0; i < 9; i++) path[i] = Sewn(3 - s * 7 + Mathf.Sin(i * 0.8f + s) * 1.6f, 1.475f - len * i / 8f, 0.020f + 0.004f * i / 8f); k.Bone = Below; k.Tube(path, t => 0.0075f, 5); Vector3 e = path[8]; var w = Below(e); k.Bone = q => w; k.Lump(e, V(0.017f, 0.022f, 0.017f), 1, 0.1f, 2); for (int i = 0; i < 5; i++) k.Tube(0.004f, 0.003f, 4, e + Polar(i * 72, 0.009f), e + Polar(i * 72, 0.015f, -0.062f)); k.Bone = Skirt; }
            k.Bone = q => Torso(1.47f); k.Use(GoldTrim, 0.85f, 0.1f); using (k.At(Robe(0, 1.485f, 0.018f), V(-90, 0, 0))) k.Turn(16, 0.034f, -0.006f, 0.036f, 0.002f, 0.028f, 0.009f, 0.020f, 0.007f, 0, 0.012f);

            // Collar with a small sun.
            k.Bone = q => Torso(q.y - 0.02f); k.Use(GoldTrim, 0.8f);
            k.Sheet(40, 3, (u, v) => { float deg = 180 - u * 360, front = 0.5f + 0.5f * Mathf.Cos(deg * Mathf.Deg2Rad), y = Lerp(2.030f - 0.055f * front * front, 2.138f, v); return Robe(deg, y, 0.009f + 0.004f * Mathf.Sin(v * 3.14f)); }, false, (u, v) => P.Mul(GoldTrim, 0.85f + 0.3f * v));
            using (k.At(Robe(0, 1.965f, 0.014f), V(12, 180, 0))) { k.Use(GoldTrim, 0.8f, 0.1f); k.Plate(Room.Star(12, 0.042f, 0.026f), 0.006f, 0.002f); k.Use(P.Hex(0xFFF1C2), 0.6f, 0.75f); k.Ball(V(0, 0, 0), V(0.016f, 0.016f, 0.008f), 12, 6); }

            Face(k, head, neck, chest, jaw, mouth, eye, lid);
            for (int i = 0; i < 2; i++) Arm(k, i * 2 - 1, chest, upper[i], fore[i], hand[i]);
            HairAll(k, head, HairAt);
            k.Darken(0.55f, false, 90, 0.55f);

            var m = new Model(id, k) { Bones = rig.Bones };
            // Grey glass on the forearms, piece by piece.
            for (int i = 0; i < 2; i++) for (int c = 0; c < CracksPerArm; c++)
                m.Add(new Model("crack." + (i == 0 ? "l." : "r.") + c, Crack(i * 2 - 1, c)) { Under = "ForeArm" + (i == 0 ? "L" : "R") }, -Elbow(i * 2 - 1));
            for (int i = 0; i < 7; i++) { var spot = m.Spot("spot.light." + (i + 1), LightAt(i, 0)); spot.Add(new Model("light." + (i + 1), LightOf(i))); }
            m.After = go => go.AddComponent<Ysmere>().Begin();
            return m;
        }

        public static readonly uint[] GiftColours = { 0xBFF4FF, 0x9BE36A, 0xFF6A5A, 0xFFD37A, 0xDCE6F5, 0xFFC94E, 0xFF8A3A };

        public static Vector3 LightAt(int i, float time)
        {
            float a = i * Mathf.PI * 2 / 7 + time * 0.16f;
            return V(Mathf.Sin(a) * 0.92f, 2.02f + Mathf.Cos(a) * 0.86f + 0.03f * Mathf.Sin(time * 0.9f + i * 2.1f), -0.62f + 0.10f * Mathf.Sin(a * 2 + 1));
        }

        static Kit LightOf(int i)
        {
            var k = new Kit { Bottom = 1, Top = 1 }; Color c = P.Hex(GiftColours[i]);
            k.Keep = 4; k.Use(P.Mix(c, Color.white, 0.6f), 0, 1); k.Ball(default, 0.026f, 10, 6);
            k.Layer = 4; k.Use(c, 0, 0.35f); k.Ball(default, 0.075f, 12, 7); k.Use(c, 0, 0.72f); k.Ball(default, 0.19f, 14, 8);
            return k;
        }

        static Kit Crack(int s, int n)
        {
            // Jagged line of glass that runs along the arm, with flat pieces beside it.
            var k = new Kit { Grain = 0, Bottom = 1, Top = 1 }; Vector3 a = Elbow(s), b = WristAt(s), way = (b - a).normalized; float len = (b - a).magnitude;
            Quaternion turn = Quaternion.LookRotation(way, Vector3.forward);
            float start = 0.97f - 0.085f * n - 0.05f * Hash(n, 40), angle = n * 137.5f + 40 * s; int steps = 6;
            Vector3 On(float t, float deg, float more) { float r = Lerp(0.0505f, 0.0350f, Mathf.Pow(t, 0.8f)) + 0.004f * Mathf.Sin(t * 3.1f) + more; return a + way * (t * len) + turn * V(Mathf.Cos(deg * Mathf.Deg2Rad) * r, Mathf.Sin(deg * Mathf.Deg2Rad) * r, 0); }
            var path = new Vector3[steps]; var t2 = new float[steps]; var d2 = new float[steps];
            for (int i = 0; i < steps; i++) { t2[i] = Mathf.Clamp(start - i * 0.050f, 0.30f, 0.99f); d2[i] = angle + (i % 2 == 0 ? -1 : 1) * (13 + 17 * Hash(i, n, 41)); path[i] = On(t2[i], d2[i], 0.0004f); }
            k.Use(P.Hex(0x6F767E), 0.9f, 0.05f); k.Tube(path, t => 0.0030f * Mathf.Sin(Mathf.PI * Lerp(0.12f, 0.92f, t)), 4);
            for (int i = 0; i + 1 < steps; i++)
            {
                float side = i % 2 == 0 ? 1 : -1, wide = (17 + 16 * Hash(i, n, 42)) * side;
                Color c = P.Mix(P.Fading, P.Hex(0xDCE6EE), Hash(i, n, 43)); k.Use(c, 1, 0.12f);
                Vector3 p0 = On(t2[i], d2[i], 0.0018f), p1 = On(t2[i + 1], d2[i + 1], 0.0018f), p2 = On((t2[i] + t2[i + 1]) * 0.5f, (d2[i] + d2[i + 1]) * 0.5f + wide, 0.0014f), no = Vector3.Cross(p1 - p0, p2 - p0).normalized, mid2 = a + way * (Vector3.Dot(p0 - a, way));
                bool good = Vector3.Dot(no, p0 - mid2) > 0; if (!good) no = -no;
                int v = k.Vert(p0, no, c); k.Vert(p1, no, P.Mul(c, 0.8f)); k.Vert(p2, no, P.Mul(c, 1.15f)); if (good) k.Tri(v, v + 1, v + 2); else k.Tri(v, v + 2, v + 1);
            }
            return k;
        }

        static void Arm(Kit k, int s, int chest, int upper, int fore, int hand)
        {
            Vector3 sh = Shoulder(s), el = Elbow(s), wr = WristAt(s);
            // Sleeve: wide at the elbow, longer below.
            k.Bone = p => { float t = Vector3.Dot(p - sh, el - sh) / (el - sh).sqrMagnitude; return t < 0.35f ? Two(chest, upper, Ease((t + 0.12f) / 0.42f)) : One(upper); };
            Vector3 way = (el - sh).normalized, back = Vector3.Cross(way, V(s, 0, 0)).normalized, side = Vector3.Cross(back, way) * 1;
            Vector3 SleeveAt(float u, float v, float more)
            {
                float a = u * Mathf.PI * 2, t = Lerp(-0.20f, 1.16f, v), droop = Mathf.Clamp01((v - 0.45f) / 0.55f); droop *= droop;
                float r = v < 0.16f ? Lerp(0.030f, 0.094f, Mathf.Sin(v / 0.16f * Mathf.PI * 0.5f)) : Lerp(0.094f, 0.150f, Mathf.Pow((v - 0.16f) / 0.84f, 1.6f));
                r += (0.008f + 0.010f * droop) * Mathf.Sin(a * 6 + v * 3) * Mathf.Clamp01(v * 2) + more;
                Vector3 o = back * Mathf.Cos(a) + side * Mathf.Sin(a);
                return sh + way * (t * (el - sh).magnitude) + o * r + Vector3.down * (0.05f * droop) - Vector3.forward * (0.10f * droop * Mathf.Clamp01(Vector3.Dot(o, -Vector3.forward)));
            }
            bool flip = Vector3.Dot(Vector3.Cross(SleeveAt(0, 0.6f, 0) - SleeveAt(0, 0.5f, 0), SleeveAt(0.05f, 0.6f, 0) - SleeveAt(0, 0.5f, 0)), SleeveAt(0, 0.5f, 0) - (sh + el) * 0.5f) < 0;
            float U(float u) => flip ? 1 - u : u;
            k.Use(Ivory); k.As(Matter.Cloth); k.Sheet(26, 12, (u, v) => SleeveAt(U(u), v, 0), true, (u, v) => P.Mix(P.Mul(P.Mix(Ivory, Dusk, 0.55f * Ease((v - 0.55f) / 0.45f)), 0.9f + 0.12f * Mathf.Sin(U(u) * Mathf.PI * 12 + v * 3)), Ivory, 0.15f));
            k.Use(GoldTrim, 0.7f); k.As(Matter.Cloth); k.Sheet(26, 1, (u, v) => SleeveAt(U(u), Lerp(0.945f, 0.995f, v), 0.004f), false);
            // Forearm.
            k.Bone = p => Two(upper, fore, Ease(Vector3.Dot(p - el, (wr - el).normalized) / 0.05f + 0.5f)); k.Use(SkinC, 0.15f); k.As(Matter.Skin);
            var path = new Vector3[11]; for (int i = 0; i < 11; i++) path[i] = Vector3.LerpUnclamped(el, wr, Lerp(-0.22f, 1.03f, i / 10f));
            k.Tube(path, t => { float q = Mathf.Clamp01(Lerp(-0.22f, 1.03f, t)); return Lerp(0.0505f, 0.0350f, Mathf.Pow(q, 0.8f)) + 0.004f * Mathf.Sin(q * 3.1f); }, 14, t => P.Mix(SkinC, P.Fading, 0.55f * Ease((t - 0.45f) / 0.5f)));
            // Hand: the same clay as the hands of the hero, longer and finer.
            k.Bone = p => One(hand);
            var h = new Hands(Hands.Joints(15, 3.5f, V(-0.070f, -0.030f, 0.030f)));
            Quaternion rest = HandRest(s);
            using (k.At(wr, rest, V(HandSize * 0.88f * s, HandSize * 0.88f, HandSize))) k.Clay(h.Skin, Kit.Lines(-0.092f, 0.060f, 0.0070f), Kit.Lines(-0.075f, 0.030f, 0.0068f), Kit.Lines(-0.040f, 0.210f, 0.0092f), (p, n) => P.Mix(P.Mix(SkinC, P.Hex(0xD9957A), 0.25f * Mathf.Clamp01(p.z / 0.17f)), P.Fading, 0.45f * Ease((0.05f - p.z) / 0.10f)));
            // Bracelet of thin gold rings.
            k.Bone = p => One(fore); k.Use(GoldTrim, 0.85f);
            for (int i = 0; i < 2; i++) using (k.At(Vector3.Lerp(el, wr, 0.975f - i * 0.05f), Quaternion.FromToRotation(Vector3.up, wr - el))) k.Turn(18, 0.034f, -0.005f, 0.0415f, -0.005f, 0.0430f, 0, 0.0415f, 0.005f, 0.034f, 0.005f);
        }

        static void Face(Kit k, int head, int neck, int chest, int jaw, int mouth, int[] eye, int[] lid)
        {
            k.Grain = 0;
            k.Bone = p =>
            {
                if (p.y < 2.10f) return Two(chest, neck, Ease((p.y - 2.05f) / 0.05f));
                float inHead = Ease((p.y - 2.18f + (p.z > 0.02f ? 0.06f : 0)) / 0.09f);
                float low = p.z > 0.02f ? Ease((2.330f - p.y) / 0.012f) * Ease((p.y - 2.24f) / 0.03f) * Ease((p.z - 0.03f) / 0.05f) : 0;          // chin and lower lip follow the jaw
                return new BoneWeight { boneIndex0 = neck, weight0 = 1 - inHead, boneIndex1 = head, weight1 = inHead * (1 - low), boneIndex2 = jaw, weight2 = inHead * low };
            };
            k.Use(SkinC, 0.18f);
            float Y0 = EyeStand;
            k.Clay(Skull, Kit.Lines(-0.215f, 0.215f, x => Mathf.Abs(x) < 0.075f ? 0.0056f : 0.0125f), Kit.Lines(1.985f, 2.62f, y => y > Y0 - 0.145f && y < Y0 + 0.045f ? 0.0056f : 0.0135f), Kit.Lines(-0.17f, 0.158f, z => z > 0.055f ? 0.0058f : 0.0145f), (p, n) =>
            {
                float x = Mathf.Abs(p.x), y = p.y - Y0; Color c = SkinC;
                float cheek = Mathf.Exp(-(Mathf.Pow((x - 0.058f) / 0.026f, 2) + Mathf.Pow((y + 0.046f) / 0.020f, 2))); c = P.Mix(c, P.Hex(0xE8937E), 0.50f * cheek);
                float shadow = Mathf.Exp(-(Mathf.Pow((x - 0.046f) / 0.030f, 2) + Mathf.Pow((y - 0.012f) / 0.014f, 2))); c = P.Mix(c, P.Hex(0x9C6E86), 0.42f * shadow * (p.z > 0.05f ? 1 : 0));
                float nose = Mathf.Exp(-(x * x / 0.0001f + Mathf.Pow((y + 0.052f) / 0.008f, 2))); c = P.Mix(c, P.Hex(0xE0987E), 0.4f * nose);
                float under = Ease((-y - 0.135f) / 0.03f) * (y > -0.30f ? 1 : 0.4f); c = P.Mix(c, P.Mul(P.Mix(SkinC, P.Hex(0xA06A78), 0.5f), 0.85f), 0.60f * under);
                return c;
            });
            // Eyes: ball with iris, two lids, lashes.
            for (int i = 0; i < 2; i++)
            {
                int s = i * 2 - 1; Vector3 at = V(s * Eye.x, Eye.y, Eye.z); int e = eye[i], l = lid[i];
                k.Bone = p => One(e); k.Keep = 100;
                float[] ring = { 0, 11.5f, 11.51f, 20, 29.5f, 29.51f, 33, 33.01f, 50, 80 }; uint[] ink = { 0x15132A, 0x15132A, 0xFFE08A, 0xE7A93E, 0x9A6A2A, 0x3A2A34, 0x3A2A34, 0xFBF6EE, 0xF3ECE8, 0xD8C8C8 };
                k.Use(Color.white, 0.8f, 0.10f); k.Sheet(20, ring.Length - 1, (u, v) => { float r = ring[Mathf.RoundToInt(v * (ring.Length - 1))] * Mathf.Deg2Rad, a = -u * Mathf.PI * 2; return at + V(Mathf.Sin(r) * Mathf.Sin(a) * EyeR, Mathf.Sin(r) * Mathf.Cos(a) * EyeR, Mathf.Cos(r) * EyeR); }, false, (u, v) => { int q = Mathf.RoundToInt(v * (ring.Length - 1)); Color c = P.Hex(ink[q]); return q > 1 && q < 5 ? P.Mul(c, 0.82f + 0.42f * Mathf.Clamp01(-Mathf.Cos(u * Mathf.PI * 2)) + 0.10f * Mathf.Sin(u * 60)) : c; });
                k.Bone = p => One(head); k.Use(Color.white, 0, 1); k.Ball(at + V(-0.0075f, 0.0088f, EyeR * 0.965f), V(0.0036f, 0.0040f, 0.0020f), 8, 5); k.Ball(at + V(0.0070f, -0.0070f, EyeR * 0.955f), V(0.0018f, 0.0018f, 0.0012f), 6, 4);
                void Lid(float edge, float far, float more, Color c, int bone)
                {
                    k.Bone = p => One(bone); k.Use(c, 0.15f); float r = EyeR + more;
                    Vector3 On(float u, float el, float rr) { float a = Lerp(-86, 86, u) * Mathf.Deg2Rad, b = el * Mathf.Deg2Rad; return at + V(Mathf.Sin(a) * rr, Mathf.Cos(a) * Mathf.Sin(b) * rr, Mathf.Cos(a) * Mathf.Cos(b) * rr); }
                    float Edge(float u) => edge + (edge > 0 ? 1 : -1) * 5 * Mathf.Sin((s > 0 ? u : 1 - u) * Mathf.PI) - (edge > 0 ? 4 * (s > 0 ? 1 - u : u) : 0);
                    if (edge > 0) k.Sheet(12, 5, (u, v) => On(1 - u, Lerp(Edge(1 - u), far, v), r), false, (u, v) => P.Mix(P.Mul(c, 0.82f), c, v)); else k.Sheet(12, 4, (u, v) => On(1 - u, Lerp(far, Edge(1 - u), v), r), false, (u, v) => P.Mix(c, P.Hex(0xE3A898), v * 0.6f));
                    if (edge < 0) return;
                    k.Use(P.Hex(0x2A2238), 0.2f); var lash = new Vector3[15]; for (int q = 0; q < 15; q++) { float u = Lerp(0.04f, 0.96f, q / 14f); lash[q] = On(u, Edge(u), r + 0.0016f); }
                    lash[s > 0 ? 14 : 0] += V(s * 0.005f, 0.0045f, -0.001f); k.Tube(lash, t => { float w = s > 0 ? t : 1 - t; return Lerp(0.0010f, 0.0029f, Mathf.Sin(Mathf.Clamp01(w * 0.9f + 0.05f) * Mathf.PI * 0.75f)); }, 5, null, 0.7f);
                }
                Lid(23, 112, 0.0026f, P.Mix(SkinC, P.Hex(0xB07C94), 0.42f), l); Lid(-21, -105, 0.0020f, SkinC, head);
                k.Keep = 1;
                // Eyebrow.
                k.Bone = p => One(head); k.Use(P.Hex(0x565A92)); var brow = new Vector3[8]; for (int q = 0; q < 8; q++) { float t = q / 7f; brow[q] = OnFace(s * Lerp(0.016f, 0.076f, t), Y0 + 0.0425f + 0.0100f * Mathf.Sin(t * 2.7f) + 0.0032f * (1 - t) * (1 - t) - 0.007f * t * t, 0.0004f); }
                k.Tube(brow, t => 0.0010f + 0.0030f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(0.22f + 0.78f * t)) , 5, null, 0.6f);
            }
            // Lips: painted pieces on the clay. Between them the dark of the mouth, closed to a thin line.
            Color rose = P.Hex(0xD2787A); float my = 2.3325f;
            float Line(float x) => my + 0.0016f * Mathf.Cos(x / 0.026f * Mathf.PI) * (1 - Mathf.Abs(x) / 0.030f) + 0.0036f * Mathf.Pow(Mathf.Abs(x) / 0.026f, 2);            // the corners go up a little: calm, almost a smile
            k.Bone = p => One(head); k.Use(rose, 0.3f);
            k.Sheet(12, 3, (u, v) => { float x = Lerp(0.0262f, -0.0262f, u), w = 1 - Mathf.Pow(Mathf.Abs(x) / 0.0262f, 2.2f), up = 0.0104f * w - 0.0024f * Mathf.Exp(-x * x / 0.00002f); return OnFace(x, Line(x) + up * v, 0.0006f + 0.0016f * Mathf.Sin(v * 2.2f) * w); }, false, (u, v) => P.Mix(P.Mul(rose, 0.72f), rose, v));
            k.Bone = p => One(jaw);
            k.Sheet(12, 3, (u, v) => { float x = Lerp(0.0245f, -0.0245f, u), w = 1 - Mathf.Pow(Mathf.Abs(x) / 0.0245f, 2.4f); return OnFace(x, Line(x) - 0.0128f * w * (1 - v), 0.0006f + 0.0022f * Mathf.Sin((1 - v) * 2.6f) * w); }, false, (u, v) => P.Mix(P.Mul(rose, 1.08f), P.Mul(rose, 0.80f), v));
            k.Bone = p => One(mouth); k.Use(P.Hex(0x4A1F2C)); k.Sheet(12, 2, (u, v) => { float x = Lerp(0.0225f, -0.0225f, u), w = 1 - x * x / (0.0225f * 0.0225f); Vector3 p = OnFace(x, Line(x), 0.0022f); p.y += (v - 0.5f) * 0.0075f * w; return p; }, false);
            // Thin band of gold over the forehead with one stone.
            k.Bone = p => One(head); k.Use(GoldTrim, 0.85f); var band = new Vector3[25]; for (int q = 0; q < 25; q++) { float a = (q * 15 - 180) * Mathf.Deg2Rad; band[q] = V(Mathf.Sin(a) * 0.1245f, Y0 + 0.088f - 0.016f * Mathf.Cos(a) * (Mathf.Cos(a) > 0 ? 1 : 0), Mathf.Cos(a) * 0.137f - 0.016f); if (Mathf.Abs(q * 15 - 180) < 70) { Vector3 f = OnFace(band[q].x, band[q].y, 0.0025f); if ((f - band[q]).magnitude < 0.03f) band[q] = f; } }
            k.Tube(band, t => 0.0042f, 6, null, 1, Vector3.up, false);
            using (k.At(OnFace(0, Y0 + 0.0715f, 0.004f), V(-12, 180, 0))) { k.Use(GoldTrim, 0.85f); k.Plate(Room.Star(8, 0.0165f, 0.0095f), 0.004f, 0.001f); k.Use(P.Hex(0xBFF4FF), 0.9f, 0.7f); k.Ball(V(0, 0, 0), V(0.0065f, 0.0085f, 0.0045f), 10, 6); }
            k.Grain = 9;
        }

        static void HairAll(Kit k, int head, Func<int, int, float, float, BoneWeight> weight)
        {
            float g = k.Grain; k.Grain = 14;
            Color Tone(float t, float vary) => P.Mul(t < 0.45f ? P.Mix(HairRoot, HairMid, Ease(t / 0.45f)) : P.Mix(HairMid, HairTip, Ease((t - 0.45f) / 0.55f)), 0.90f + 0.2f * vary);
            // Cap: a shell over the skull, parted in the middle, open at the face.
            k.Bone = p => One(head); k.Use(HairRoot, 0.35f); k.As(Matter.Straw);
            Vector3 c = V(0, EyeStand + 0.050f, -0.020f), r = V(0.137f, 0.157f, 0.153f);
            k.Sheet(44, 14, (u, v) =>
            {
                float deg = 180 - u * 360, front = Mathf.Cos(deg * Mathf.Deg2Rad), far = front > 0 ? Lerp(118, 64, Mathf.Pow(front, 0.55f)) : Lerp(118, 140, -front);
                float phi = far * (1 - v) * Mathf.Deg2Rad, a = deg * Mathf.Deg2Rad, edge = 1 - 0.075f * Mathf.Pow(1 - v, 7);
                float locks = 1 + 0.022f * Mathf.Sin(a * 13) * Mathf.Sin(phi) - 0.045f * Mathf.Exp(-Mathf.Pow(Mathf.Sin(phi) * Mathf.Sin(a) / 0.10f, 2)) * (front > -0.2f ? 1 : 0.3f);
                return c + Vector3.Scale(r, V(Mathf.Sin(phi) * Mathf.Sin(a), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Cos(a))) * (locks * edge);
            }, false, (u, v) => P.Mul(P.Mix(HairRoot, HairMid, 0.35f * (1 - v)), 0.88f + 0.22f * Mathf.Sin((180 - u * 360) * Mathf.Deg2Rad * 13)));

            // Locks from the parting over the forehead to the temples: they cover the edge of the cap and frame the face.
            Vector3 Shell(float deg, float phi, float more) { float a = deg * Mathf.Deg2Rad, b = phi * Mathf.Deg2Rad; return c + Vector3.Scale(r, V(Mathf.Sin(b) * Mathf.Sin(a), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Cos(a))) * (1 + more); }
            for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 5; i++)
            {
                float f = i / 4f, h = Hash(i, s + 3, 71); int seed = i;
                var way = new[] { Shell(s * 6, 8 + 13 * f, 0.004f), Shell(s * (18 + 6 * f), 34 + 12 * f, 0.022f), Shell(s * (33 + 10 * f), 58 + 9 * f, 0.034f), Shell(s * (55 + 9 * f), 78 + 6 * f, 0.040f), Shell(s * (74 + 8 * f), 98 + 5 * f, 0.040f), Shell(s * (84 + 8 * f), 118 + 8 * h, 0.030f), Shell(s * (88 + 10 * f), 134 + 10 * h, 0.060f) };
                k.Use(HairRoot, 0.35f); k.As(Matter.Straw); k.Tube(Kit.Smooth(way, 3), t => 0.0135f * Mathf.Pow(Mathf.Sin(Mathf.PI * (0.10f + 0.86f * t)), 0.55f) + 0.0010f, 6, t => Tone(0.05f + 0.35f * t, Hash(seed, 77)), 0.62f, Vector3.forward);
            }

            void Strand(int c0, float mixTo, float offX, float offZ, float length, float thick, int seed, float from = 0)
            {
                int c1 = c0 >= 7 ? c0 : Mathf.Min(6, c0 + 1); float mix = c0 >= 7 ? 0 : mixTo; const int n = 14; var path = new Vector3[n];
                for (int i = 0; i < n; i++)
                {
                    float t = Lerp(from, length, i / (n - 1f)); Vector3 p = Vector3.Lerp(ChainAt(c0, t), ChainAt(c1, t), mix), over = t > 1 ? (ChainAt(c0, 1) - ChainAt(c0, 0.9f)) * (t - 1) * 10 : default;
                    float swing = Ease(t * 1.4f); p += over + V(offX * swing + 0.030f * swing * Mathf.Sin(t * 7 + seed), 0.012f * swing * Mathf.Sin(t * 9 + seed * 2), offZ + 0.028f * swing * Mathf.Cos(t * 6 + seed * 1.7f)); path[i] = p;
                }
                float vary = Hash(seed, 50); int first = k.Pos.Count; k.Bone = null; int w0 = k.Weights.Count;
                k.Use(HairMid, 0.40f); k.As(Matter.Straw); k.Tube(path, t => thick * (t < 0.18f ? Mathf.Sqrt(Lerp(0.004f, 1, t / 0.18f)) : 1) * Mathf.Pow(Mathf.Clamp01(1.02f - t), 0.42f) * (1 + 0.16f * Mathf.Sin(t * 8 + seed)) + 0.0015f, 7, t => Tone(Lerp(from, length, t), vary), 0.55f, Vector3.forward);
                for (int i = first; i < k.Pos.Count; i++) k.Weights.Add(weight(c0, c1, mix, Lerp(from, length, k.Uv[i].y)));
                // Small lights that swim in the hair.
                for (int q = 0; q < 3; q++)
                {
                    float t = Lerp(0.30f, 0.97f, Hash(seed, q, 51)); int i = Mathf.Min(n - 2, (int)(t * (n - 1))); Vector3 at = Vector3.Lerp(path[i], path[i + 1], t * (n - 1) - i) + V((Hash(seed, q, 52) - 0.5f) * 0.10f, 0, c0 >= 7 ? 0.035f : -0.045f - 0.02f * Hash(seed, q, 53));
                    var w = weight(c0, c1, mix, Lerp(from, length, t)); k.Bone = p => w; float size = 0.0045f + 0.0040f * Hash(seed, q, 54); Color l = q == 0 ? P.Hex(0xFFE9B0) : P.Hex(0xCFF3FF);
                    k.Use(l, 0, 1); k.Lump(at, Vector3.one * size, 0, 0, 1); k.Layer = 4; k.Use(l, 0, 0.45f); k.Ball(at, size * 4.2f, 7, 5); k.Layer = 0;
                }
            }
            // Back: an inner layer that closes the gaps, an outer one with free ends.
            for (int i = 0; i < 6; i++) Strand(i, 0.5f, 0, 0.035f, 0.94f, 0.074f, 30 + i);
            for (int i = 0; i < 7; i++) Strand(i, 0, 0, -0.012f, 1.02f + 0.10f * Hash(i, 56), 0.060f, i);
            for (int i = 0; i < 4; i++) Strand(i < 2 ? 0 : 5, i < 2 ? 0 : 1, (i < 2 ? -1 : 1) * (0.05f + 0.06f * (i % 2)), 0.03f - 0.05f * (i % 2), 0.92f + 0.12f * (i % 2), 0.036f, 20 + i, 0.06f);
            // Beside the face, over the shoulders to the front.
            for (int s = 0; s < 2; s++) { Strand(7 + s, 0, (s * 2 - 1) * 0.004f, 0, 1.0f, 0.036f, 40 + s, -0.0f); Strand(7 + s, 0, (s * 2 - 1) * 0.045f, -0.022f, 1.10f, 0.030f, 44 + s); }
            k.Bone = null; k.Grain = g;
        }
    }

    /// Moves Ysmere. All angles and places are in the space of the model. The methods are called with SendMessage, see ArtGuide.cs.
    internal sealed class Ysmere : MonoBehaviour
    {
        Transform hips, spine, chest, neck, head, jaw, mouth;
        readonly Transform[] eye = new Transform[2], lid = new Transform[2], upper = new Transform[2], fore = new Transform[2], hand = new Transform[2];
        readonly Transform[] hem = new Transform[Goddess.Ring], mid = new Transform[Goddess.Ring], hair = new Transform[Goddess.Chains * Goddess.Links], lights = new Transform[7], cracks = new Transform[Goddess.CracksPerArm * 2];
        readonly Vector3[] hairRest = new Vector3[Goddess.Chains * Goddess.Links];
        float time = 3, kneel, talk, offer, crack = 0.35f, nextBlink = 2, blink = 1;
        Vector3? look; Vector2 gaze;
        int blinks;

        internal void Begin()
        {
            Transform Find(string n) => Search(transform, n);
            hips = Find("Hips"); spine = Find("Spine"); chest = Find("Chest"); neck = Find("Neck"); head = Find("Head"); jaw = Find("Jaw"); mouth = Find("Mouth");
            for (int i = 0; i < 2; i++) { string n = i == 0 ? "L" : "R"; eye[i] = Find("Eye" + n); lid[i] = Find("Lid" + n); upper[i] = Find("UpperArm" + n); fore[i] = Find("ForeArm" + n); hand[i] = Find("Hand" + n); for (int c = 0; c < Goddess.CracksPerArm; c++) cracks[i * Goddess.CracksPerArm + c] = Find("crack." + (i == 0 ? "l." : "r.") + c); }
            for (int i = 0; i < Goddess.Ring; i++) { hem[i] = Find("Hem" + i); mid[i] = Find("Mid" + i); }
            for (int c = 0; c < Goddess.Chains; c++) for (int l = 0; l < Goddess.Links; l++) { int i = c * Goddess.Links + l; hair[i] = Find("Hair" + c + "." + l); hairRest[i] = hair[i].localPosition; }
            for (int i = 0; i < 7; i++) lights[i] = Find("spot.light." + (i + 1));
            Pose(time);
        }

        static Transform Search(Transform t, string name) { if (t.name == name) return t; foreach (Transform c in t) { var f = Search(c, name); if (f != null) return f; } return null; }

        public void SetKneel(float v) { kneel = Mathf.Clamp01(v); Still(); }
        public void SetTalk(float v) { talk = Mathf.Clamp01(v); Still(); }
        public void SetOffer(float v) { offer = Mathf.Clamp01(v); Still(); }
        public void SetCracks(float v) { crack = Mathf.Clamp01(v); Still(); }
        public void LookAtPoint(Vector3 world) { look = world; Still(); }
        void Still() { if (!Application.isPlaying && hips != null) Pose(time); }          // tests in edit mode have no LateUpdate

        void LateUpdate() { if (hips != null) { time += Time.deltaTime; Pose(time); } }

        internal void Pose(float t)
        {
            float breath = Mathf.Sin(t * 1.25f), sway = Mathf.Sin(t * 0.43f);
            // Knee: the body goes down until the eyes have their height, leans a little and bows the head.
            float lean = 7 * kneel + 5 * offer;
            spine.localRotation = Quaternion.Euler(lean * 0.6f + 0.5f * breath, sway * 1.4f, sway * 0.7f);
            chest.localRotation = Quaternion.Euler(lean * 0.4f - 0.8f * breath, sway * 0.8f + talk * 2 * Mathf.Sin(t * 0.9f), 0);
            chest.localScale = V(1, 1, 1 + 0.010f * breath);
            // Head and eyes to the point she looks at.
            Vector2 want = new Vector2(0, 0);
            if (look.HasValue)
            {
                float down = Mathf.Lerp(Goddess.EyeStand, Goddess.EyeKneel, kneel); Vector3 to = transform.InverseTransformPoint(look.Value) - V(0, down, 0.09f);
                if (to.sqrMagnitude > 0.0025f) want = new Vector2(Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -75, 75), Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -32, 38));
            }
            gaze = Application.isPlaying ? Vector2.Lerp(gaze, want, 1 - Mathf.Exp(-Time.deltaTime * 3)) : want;
            Quaternion body = chest.rotation, root = transform.rotation;
            float nod = talk * (1.6f * Mathf.Sin(t * 2.3f) + 1.2f * Mathf.Sin(t * 3.7f + 1));
            Quaternion headTurn = root * Quaternion.Euler(gaze.y * 0.72f + nod + 0.5f * breath, gaze.x * 0.78f, sway * 1.2f + talk * 1.6f * Mathf.Sin(t * 1.3f));
            neck.rotation = Quaternion.Slerp(body, headTurn, 0.45f); head.rotation = headTurn;
            for (int i = 0; i < 2; i++) eye[i].localRotation = Quaternion.Euler(Mathf.Clamp(gaze.y * 0.28f, -9, 9), Mathf.Clamp(gaze.x * 0.22f, -13, 13), 0);
            hips.localPosition = Goddess.Hips; float eyes = transform.InverseTransformPoint((eye[0].position + eye[1].position) * 0.5f).y;
            float drop = eyes - Mathf.Lerp(Goddess.EyeStand, Goddess.EyeKneel, kneel); hips.localPosition = Goddess.Hips + V(0, -drop, -0.06f * kneel);

            // Blink, slowly, every 3 to 6 seconds.
            if (t > nextBlink) { blink = (t - nextBlink) / 0.26f; if (blink >= 1) { blinks++; nextBlink = t + 3 + 3 * Hash(blinks, 9); blink = 1; } }
            float shut = blink < 1 ? Mathf.Sin(blink * Mathf.PI) : 0; float rest = Mathf.Clamp(gaze.y * 0.35f, -6, 12);
            for (int i = 0; i < 2; i++) lid[i].localRotation = Quaternion.Euler(Mathf.Lerp(rest, 47, shut), 0, 0);
            float say = talk * Mathf.Clamp01(0.45f + 0.6f * Mathf.Sin(t * 11.3f) * Mathf.Sin(t * 4.1f + 1) + 0.25f * Mathf.Sin(t * 17));
            jaw.localPosition = Goddess.HeadTo(V(0, 2.37f, 0.02f)) + V(0, -0.0085f * say, -0.002f * say); mouth.localPosition = Goddess.HeadTo(Goddess.Mouth) + V(0, -0.0030f * say, 0); mouth.localScale = V(1 - 0.12f * say, 0.10f + 1.25f * say, 1);

            // Robe: the ring at the knees and the hem. On one knee the cloth lies on the ground and the front knee lifts it.
            for (int i = 0; i < Goddess.Ring; i++)
            {
                float a = i * 360f / Goddess.Ring; Vector3 h = Goddess.HemAt(i), m = Goddess.MidAt(i), o = Polar(a, 1); float front = o.z, right = o.x;
                Vector3 hk = Polar(a, 0.62f + 0.10f * Mathf.Max(0, -front), 0.02f) + V(0, 0, -0.10f), mk = Polar(a, 0.43f, 0.30f) + V(0, 0, -0.06f);
                float knee = Mathf.Max(0, Mathf.Cos((a - 25) * Mathf.Deg2Rad)); knee *= knee; mk += V(0.02f, 0.24f, 0.17f) * knee;
                float w = Mathf.Sin(t * 0.8f + i * 1.9f);
                hem[i].localPosition = Vector3.Lerp(h, hk, kneel) + o * (0.010f * w); mid[i].localPosition = Vector3.Lerp(m + V(0, -drop * 0.25f * (1 - kneel), 0), mk, kneel) + o * (0.006f * w) + V(0.01f * sway, 0, 0) * right;
            }

            for (int i = 0; i < 2; i++) Arm(i, t);

            // Hair: long slow waves that travel from the head to the ends.
            for (int c = 0; c < Goddess.Chains; c++)
                for (int l = 0; l < Goddess.Links; l++)
                {
                    float w = t * 0.72f - l * 0.75f + c * 0.9f, big = l == 0 ? 1.2f : 3.2f + l * 0.9f;
                    var q = Quaternion.Euler(big * Mathf.Sin(w) + (c < 7 ? 1.6f * l : 0), 0, big * 0.9f * Mathf.Sin(w * 0.83f + 1.3f));
                    if (l == 0) q = Quaternion.Slerp(Quaternion.identity, Quaternion.Inverse(head.rotation) * body, 0.82f) * q;          // hangs from the head but does not nod with it
                    int n = c * Goddess.Links + l; hair[n].localRotation = q; hair[n].localPosition = hairRest[n];
                }
            for (int i = 0; i < 7; i++) lights[i].localPosition = Goddess.LightAt(i, t) + V(0, -(Goddess.EyeStand - Goddess.EyeKneel) * 0.72f * kneel, 0);
            for (int i = 0; i < cracks.Length; i++)
            {
                bool on = crack * Goddess.CracksPerArm > i % Goddess.CracksPerArm + 0.05f;
                if (cracks[i].gameObject.activeSelf != on) cracks[i].gameObject.SetActive(on);
            }
        }

        void Arm(int i, float t)
        {
            int s = i * 2 - 1; float phase = t * 1.05f + i * 2.4f;
            // Places of the wrist, seen from the chest: at rest, speaking, offering. Then where the fingers point and where the back of the hand looks.
            Vector3 rest = V(s * 0.345f, 1.325f, 0.075f), restTo = V(s * 0.06f, -0.94f, 0.30f), restBack = V(s * 0.93f, 0.02f, 0.20f);
            Vector3 say = V(s * (0.265f + 0.05f * Mathf.Sin(phase)), 1.60f + 0.07f * Mathf.Sin(phase * 1.3f), 0.315f + 0.03f * Mathf.Cos(phase)), sayTo = V(-s * 0.18f, 0.30f + 0.18f * Mathf.Sin(phase * 1.3f), 0.90f), sayBack = V(s * 0.72f, -0.62f, 0.22f);
            Vector3 give = V(s * 0.285f, 1.62f + 0.012f * Mathf.Sin(t * 1.1f), 0.405f), giveTo = V(s * 0.20f, 0.10f, 0.95f), giveBack = V(s * 0.10f, -0.97f, 0.12f);
            float talking = talk * (i == 1 ? 1 : 0.55f + 0.35f * Mathf.Sin(t * 0.37f));
            Vector3 at = Vector3.Lerp(Vector3.Lerp(rest, say, Ease(talking)), give, offer), to = Vector3.Lerp(Vector3.Lerp(restTo, sayTo, Ease(talking)), giveTo, offer), back = Vector3.Lerp(Vector3.Lerp(restBack, sayBack, Ease(talking)), giveBack, offer);
            if (offer < 0.02f) at += V(0, 0, 0.004f * Mathf.Sin(t * 1.25f));
            // Two bones from the shoulder to the wrist.
            Transform c = chest; Vector3 a = upper[i].position; float size = transform.lossyScale.y;
            Vector3 b = c.TransformPoint(at - Goddess.Chest), d = b - a; float l1 = (Goddess.Elbow(s) - Goddess.Shoulder(s)).magnitude * size, l2 = (Goddess.WristAt(s) - Goddess.Elbow(s)).magnitude * size, far = Mathf.Clamp(d.magnitude, 0.1f * size, (l1 + l2) * 0.999f);
            d = d.normalized * far; float cos = Mathf.Clamp((l1 * l1 + far * far - l2 * l2) / (2 * l1 * far), -1, 1);
            Vector3 pole = c.TransformDirection(V(s * 0.75f, -0.35f, -0.75f)); pole = (pole - d.normalized * Vector3.Dot(pole, d.normalized)).normalized;
            Vector3 elbow = a + d.normalized * (cos * l1) + pole * (Mathf.Sqrt(1 - cos * cos) * l1);
            Vector3 hint = c.TransformDirection(Vector3.forward), hintRest = Vector3.forward;
            upper[i].rotation = Turn(elbow - a, hint) * Quaternion.Inverse(Turn(Goddess.Elbow(s) - Goddess.Shoulder(s), hintRest));
            fore[i].rotation = Turn(a + d - elbow, hint + Vector3.up * 0.9f * Mathf.Max(offer, talking)) * Quaternion.Inverse(Turn(Goddess.WristAt(s) - Goddess.Elbow(s), hintRest));
            hand[i].rotation = Quaternion.LookRotation(c.TransformDirection(to), c.TransformDirection(back)) * Quaternion.Inverse(Goddess.HandRest(s));
        }

        static Quaternion Turn(Vector3 way, Vector3 hint) => Quaternion.LookRotation(way, Vector3.ProjectOnPlane(hint, way));
    }
}
