// The hands of the hero: one smooth skin round 26 joints, and the seven looks of the gifts.
// Everything is built as a right hand around its wrist (x = away from the thumb, y = back of the hand, z = to the finger tips), then mirrored.
using System;
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;
using static CM.Art.Num;

namespace CM.Art
{
    internal sealed class Hands
    {
        public enum Look { Plain, Wind, Soil, Cloth, Stone, Metal, Dust, Burnt, Ghost }

        // ---- the joints in the rest pose: flat hand, fingers a little apart ----

        static readonly Vector3 Wrist = V(0.002f, -0.002f, -0.066f);
        static readonly Vector3[] Roots = { V(-0.018f, 0.001f, -0.034f), V(-0.003f, 0.002f, -0.036f), V(0.011f, 0.001f, -0.036f), V(0.024f, -0.002f, -0.034f) };
        static readonly Vector3[] Knuckles = { V(-0.026f, 0.003f, 0.032f), V(-0.003f, 0.006f, 0.036f), V(0.018f, 0.003f, 0.029f), V(0.036f, -0.002f, 0.018f) };
        static readonly Vector3[] Lengths = { V(0.043f, 0.025f, 0.023f), V(0.047f, 0.029f, 0.024f), V(0.043f, 0.027f, 0.024f), V(0.034f, 0.020f, 0.022f) };
        // Thickness at knuckle, middle joint, end joint, tip. Thumb first.
        static readonly float[][] Thick =
        {
            new[] { 0.0142f, 0.0128f, 0.0122f, 0.0102f }, new[] { 0.0108f, 0.0099f, 0.0090f, 0.0080f }, new[] { 0.0110f, 0.0101f, 0.0092f, 0.0082f },
            new[] { 0.0105f, 0.0097f, 0.0088f, 0.0079f }, new[] { 0.0094f, 0.0085f, 0.0077f, 0.0069f }
        };

        /// Joints of the rest pose for a bend of the fingers in degrees. The wrist is at 0,0,0.
        public static Pose[] Joints(float bend, float spread, Vector3 thumbTip)
        {
            var j = new Pose[26];
            j[(int)HandJoint.Wrist] = Pose.identity; j[(int)HandJoint.Palm] = new Pose(-Wrist, Quaternion.identity);
            for (int f = 0; f < 4; f++)
            {
                int first = (int)HandJoint.IndexMetacarpal + f * 5;
                j[first] = new Pose(Roots[f] - Wrist, Quaternion.LookRotation(Knuckles[f] - Roots[f], Vector3.up));
                Quaternion turn = Quaternion.AngleAxis((f - 1) * spread, Vector3.up) * Quaternion.AngleAxis(bend * (0.8f + f * 0.12f), Vector3.right);
                Vector3 at = Knuckles[f] - Wrist;
                for (int i = 0; i < 4; i++)
                {
                    j[first + 1 + i] = new Pose(at, turn);
                    if (i == 3) break;
                    at += turn * Vector3.forward * Lengths[f][i];
                    if (i < 2) turn *= Quaternion.AngleAxis(bend * (i == 0 ? 1.2f : 0.6f), Vector3.right);
                }
            }
            Vector3 root = V(-0.024f, -0.012f, -0.046f) - Wrist, way = thumbTip - Wrist - root;
            Quaternion t = Quaternion.LookRotation(way, Vector3.ProjectOnPlane(V(-0.55f, 0.8f, 0), way));
            int m = (int)HandJoint.ThumbMetacarpal; float scale = way.magnitude / 0.108f;
            j[m] = new Pose(root, t); j[m + 1] = new Pose(root + way.normalized * 0.046f * scale, t); j[m + 2] = new Pose(root + way.normalized * 0.080f * scale, t); j[m + 3] = new Pose(root + way, t);
            return j;
        }

        public static readonly Vector3 ThumbOut = V(-0.086f, -0.012f, 0.028f);

        // ---- the body ----

        readonly Pose[] j;
        readonly Vector3[][] chain = new Vector3[5][];          // knuckle .. tip (without the root in the palm)
        readonly Vector3[] root = new Vector3[5];

        public Hands(Pose[] joints)
        {
            j = joints;
            for (int c = 0; c < 5; c++)
            {
                int first = c == 0 ? (int)HandJoint.ThumbMetacarpal : (int)HandJoint.IndexMetacarpal + (c - 1) * 5, n = c == 0 ? 3 : 4;
                root[c] = j[first].position; chain[c] = new Vector3[n];
                for (int i = 0; i < n; i++) chain[c][i] = j[first + 1 + i].position;
            }
        }

        static int First(int c) => c == 0 ? (int)HandJoint.ThumbMetacarpal : (int)HandJoint.IndexMetacarpal + (c - 1) * 5;
        static float R(int c, int i) => c == 0 ? Thick[0][i + 1] : Thick[c][i];

        float Finger(Vector3 p, int c)
        {
            var q = chain[c]; int n = q.Length; float d = 1;
            for (int i = 0; i + 1 < n; i++)
            {
                Vector3 b = q[i + 1];
                float ra = c == 0 ? Thick[0][i] : Thick[c][i], rb = c == 0 ? Thick[0][i + 1] : Thick[c][i + 1];
                if (i + 2 == n) { rb = Thick[c][3]; b -= (b - q[i]).normalized * rb; }
                d = Sdf.Join(d, Sdf.Rod(p, q[i], b, ra * 0.92f, rb * (i + 2 == n ? 1 : 0.95f)), 0.003f);
                if (i > 0) d = Sdf.Join(d, Sdf.Ball(p, q[i] + j[First(c) + 1 + i].up * (ra * 0.10f), ra * 1.00f), 0.003f);                                              // a joint is thicker than the bone
                if (i + 2 < n) d = Sdf.Join(d, Sdf.Ball(p, Vector3.Lerp(q[i], b, 0.52f) - j[First(c) + 1 + i].up * (ra * 0.22f), ra * 0.84f), 0.005f);                    // soft inside of the finger
                else d = Sdf.Join(d, Sdf.Ball(p, b - (b - q[i]).normalized * (rb * 0.45f) - j[First(c) + 1 + i].up * (rb * 0.16f), rb * 0.98f), 0.004f);                 // finger pad
            }
            return d;
        }

        /// Distance to the skin of the hand.
        public float Skin(Vector3 p)
        {
            float d = Palm(p), fingers = 1;
            for (int c = 0; c < 5; c++) fingers = Mathf.Min(fingers, Finger(p, c));
            return -Sdf.Join(-Sdf.Join(d, fingers, 0.008f), 0.030f + p.z, 0.014f);          // the end of the arm is closed and lies inside the cuff
        }

        // Without the fingers.
        float Palm(Vector3 p)
        {
            Vector3 q = p + Wrist;                              // space of the palm
            float d = Sdf.Rod(q, V(-0.009f, -0.002f, -0.120f), V(-0.008f, -0.002f, -0.050f), 0.0195f, 0.0175f);
            d = Sdf.Join(d, Sdf.Rod(q, V(0.013f, -0.002f, -0.120f), V(0.013f, -0.002f, -0.050f), 0.0185f, 0.0165f), 0.014f);
            for (int f = 0; f < 4; f++) d = Sdf.Join(d, Sdf.Rod(q, Roots[f] + V(0, -0.003f, -0.006f), Knuckles[f] + V(0, -0.0035f, -0.002f), 0.0142f, 0.0126f), 0.013f);
            for (int f = 0; f < 4; f++)
            {
                d = Sdf.Join(d, Sdf.Rod(q, Vector3.Lerp(Roots[f], Knuckles[f], 0.12f) + V(0, 0.0088f, 0), Knuckles[f] + V(0, 0.0068f, -0.006f), 0.0018f, 0.0026f), 0.006f);          // the strings under the skin
                d = Sdf.Join(d, Sdf.Egg(q, Knuckles[f] + V(0, 0.0036f, -0.0010f), V(0.0082f, 0.0084f, 0.0092f)), 0.005f);
            }
            d = Sdf.Join(d, Sdf.Rod(p, root[0] + V(0.004f, 0, 0), chain[0][0], 0.0175f, Thick[0][0]), 0.016f);       // ball of the thumb
            d = Sdf.Join(d, Sdf.Egg(q, V(0.026f, -0.0105f, -0.022f), V(0.015f, 0.013f, 0.032f)), 0.012f);
            return Sdf.Cut(d, Sdf.Egg(q, V(0.004f, -0.034f, 0.000f), V(0.018f, 0.018f, 0.026f)), 0.012f);                  // hollow of the hand
        }

        /// Which finger is near, and how far along: 0..1 = knuckle to middle joint, 1..2 and so on. Below 0 = in the palm.
        public int Near(Vector3 p, out float along)
        {
            int best = 1; float bestD = 9; along = -1;
            for (int c = 0; c < 5; c++)
                for (int i = -1; i + 1 < chain[c].Length; i++)
                {
                    Vector3 a = i < 0 ? root[c] : chain[c][i], b = chain[c][i + 1], d = b - a;
                    float t = Vector3.Dot(p - a, d) / d.sqrMagnitude, u = Mathf.Clamp01(t), dist = (p - a - d * u).magnitude - (c == 0 ? 0.004f : 0);
                    if (dist < bestD - 1e-6f) { bestD = dist; best = c; along = i + (i + 2 == chain[c].Length ? Mathf.Max(0, t) : u); }
                }
            return best;
        }

        public BoneWeight Weights(Vector3 p)
        {
            Span<float> w = stackalloc float[26];
            int c = Near(p, out float along), first = First(c), n = chain[c].Length;
            // Soft change at every joint, 9 mm to each side.
            float Turn(int joint)
            {
                Vector3 before = joint == 0 ? root[c] : chain[c][joint - 1], at = chain[c][joint], after = chain[c][Mathf.Min(joint + 1, n - 1)];
                Vector3 way = ((at - before).normalized + (after - at).normalized).normalized;
                float half = joint == 0 ? 0.012f : 0.008f;
                return Ease(Vector3.Dot(p - at, way) / (2 * half) + 0.5f);
            }
            float inFinger = Turn(0);
            if (along < -0.55f) inFinger = 0;
            if (inFinger > 0)
            {
                float left = inFinger;
                for (int i = 1; i < n - 1; i++) { float t = Turn(i); w[first + i] += left * (1 - t); left *= t; }
                w[first + n - 1] += left;                       // last bone; the tip itself carries nothing
            }
            float palm = 1 - inFinger;
            if (palm > 0)
            {
                float sum = 0; Span<float> m = stackalloc float[5];
                for (int f = 0; f < 5; f++)
                {
                    Vector3 a = root[f], b = chain[f][0], d = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, d) / d.sqrMagnitude), dist = (p - a - d * t).magnitude;
                    m[f] = 1 / (dist * dist * dist * dist + 1e-9f); sum += m[f];
                }
                float arm = Ease((0.022f - p.z) / 0.030f);
                for (int f = 0; f < 5; f++) w[First(f)] += palm * (1 - arm) * m[f] / sum;
                w[(int)HandJoint.Wrist] += palm * arm;
            }
            return Pack(w);
        }

        internal static BoneWeight Pack(Span<float> w)
        {
            var b = new BoneWeight(); float total = 0;
            Span<int> id = stackalloc int[4]; Span<float> v = stackalloc float[4];
            for (int k = 0; k < 4; k++)
            {
                int best = 0; for (int i = 1; i < w.Length; i++) if (w[i] > w[best]) best = i;
                id[k] = best; v[k] = Mathf.Max(0, w[best]); w[best] = -1; total += v[k];
            }
            b.boneIndex0 = id[0]; b.boneIndex1 = id[1]; b.boneIndex2 = id[2]; b.boneIndex3 = id[3];
            b.weight0 = v[0] / total; b.weight1 = v[1] / total; b.weight2 = v[2] / total; b.weight3 = v[3] / total;
            return b;
        }

        /// Point on the back of the hand above this place (space of the wrist).
        Vector3 Back(float x, float z) { float y = 0.05f; for (int i = 0; i < 24; i++) y -= Skin(V(x, y, z)) * 0.9f; return V(x, y, z); }
        Quaternion OnSkin(Vector3 p, float turn = 0)
        {
            const float e = 0.002f; Vector3 n = V(Skin(p + V(e, 0, 0)) - Skin(p - V(e, 0, 0)), Skin(p + V(0, e, 0)) - Skin(p - V(0, e, 0)), Skin(p + V(0, 0, e)) - Skin(p - V(0, 0, e))).normalized;
            return Quaternion.FromToRotation(Vector3.up, n) * Quaternion.Euler(0, turn, 0);
        }

        static readonly float[] Xs = Kit.Lines(-0.106f, 0.066f, 0.0037f), Ys = Kit.Lines(-0.050f, 0.032f, 0.0036f), Zs = Kit.Lines(-0.040f, 0.210f, 0.0044f);

        // A strip round the palm that lies on the skin. n = its direction across, deg 0 = back of the hand. more = height at the middle.
        void Wrap(Kit k, Vector3 centre, Vector3 n, float half, float more, Func<float, Color> colour, float from = -180, float to = 180, bool twoSided = false, float flare = 0)
        {
            n = n.normalized; Vector3 up = Vector3.ProjectOnPlane(Vector3.up, n).normalized, side = Vector3.Cross(up, n); int nu = Mathf.CeilToInt((to - from) / 13);
            var hit = new Vector3[(nu + 1) * 5];
            for (int v = 0; v < 5; v++) for (int u = 0; u <= nu; u++)
            {
                float a = Lerp(to, from, (float)u / nu) * Mathf.Deg2Rad, across = (v - 2) * 0.5f, e = 1 - Mathf.Pow(Mathf.Abs(across), 4); Vector3 o = up * Mathf.Cos(a) - side * Mathf.Sin(a), c = centre + n * (half * across); float r = 0.075f;
                for (int i = 0; i < 40; i++) r -= Palm(c + o * r) * 0.8f;
                hit[v * (nu + 1) + u] = c + o * (r + (flare > 0 ? more + flare * (v / 4f) : Lerp(-0.0006f, more, e)));
            }
            k.Sheet(nu, 4, (u, v) => hit[Mathf.RoundToInt(v * 4) * (nu + 1) + Mathf.RoundToInt(u * nu)], twoSided, (u, v) => colour(v));
        }

        // ---- the whole model ----

        public static Model Make(string id, Side side, Look look)
        {
            var h = new Hands(Joints(3, 6.5f, ThumbOut));
            var k = new Kit { Grain = 60 };
            k.Bone = h.Weights;
            var m = new Model(id, k) { Bones = new List<Bone>() };
            for (int i = 0; i < 26; i++) m.Bones.Add(new Bone { Name = ((HandJoint)i).ToString(), Pos = h.j[i].position, Rot = h.j[i].rotation });
            switch (look)
            {
                case Look.Plain: h.Flesh(k, h.SkinColour); h.Nails(k, NailPink); h.Creases(k); Sleeve(k); break;
                case Look.Wind: h.Wind(k); break;
                case Look.Soil: h.Soil(k); break;
                case Look.Cloth: h.Cloth(k); break;
                case Look.Stone: h.Stone(k); break;
                case Look.Metal: h.Metal(k); break;
                case Look.Dust: h.Dust(k, m); break;
                case Look.Burnt: h.Burnt(k, m); break;
                case Look.Ghost: k.Layer = 2; k.Use(Color.white); k.Clay(h.Skin, Xs, Ys, Zs); break;
            }
            if (look != Look.Ghost) k.Darken(0.75f, false, 46, 0.5f);
            if (side == Side.Left)
            {
                k.MirrorX();
                foreach (var b in m.Bones) { b.Pos.x = -b.Pos.x; b.Rot = new Quaternion(b.Rot.x, -b.Rot.y, -b.Rot.z, b.Rot.w); }
            }
            return m;
        }

        void Flesh(Kit k, Func<Vector3, Color> colour, float shine = 0.22f) { k.Use(P.Skin, shine); k.Clay(Skin, Xs, Ys, Zs, (p, n) => colour(p)); }

        Color SkinColour(Vector3 p)
        {
            Color c = P.Hex(0xE9AE88);
            Near(p, out float a);
            int n = 0; float joint = 0;
            for (int i = 0; i < 5; i++) { foreach (var q in chain[i]) { joint = Mathf.Max(joint, 1 - (p - q).magnitude / 0.017f); n++; } }
            c = P.Mix(c, P.Hex(0xDD8A6C), Mathf.Clamp01(joint) * 0.55f);                 // knuckles and tips are redder
            if (p.y < -0.004f) c = P.Mix(c, P.Hex(0xF3C3A2), Ease(-p.y / 0.016f) * 0.6f);      // inside is lighter
            return P.Mul(c, 1 + 0.05f * Noise(p * 90));
        }

        // Plain band that hides the end of the arm.
        static void Cuff(Kit k, Color cloth, Color edge)
        {
            using (k.At(V(0, 0, 0.000f), Quaternion.Euler(-90, 0, 0), V(1.18f, 1, 0.92f)))
            { k.Use(edge); k.Turn(18, 0.0245f, 0, 0.0285f, 0.0005f, 0.0290f, 0.003f, 0.0282f, 0.0055f); k.Use(cloth); k.Turn(18, 0.0278f, 0.005f, 0.0284f, 0.020f, 0.0296f, 0.036f); Closed(k, 0.0293f, 0.0355f, cloth); }
        }

        static readonly Color NailPink = P.Hex(0xEBA892);

        /// Fine lines of the skin: over the joints of the fingers, and the three long lines of the palm.
        void Creases(Kit k)
        {
            Color line = P.Hex(0xC98263); float keep = k.Keep; k.Keep = 9; k.Use(line, 0.12f); k.As(Matter.Skin);
            void Line(Vector3[] at, Vector3 way, float width)
            {
                // Each point is pushed down along "way" until it lies on the skin.
                int n = at.Length - 1; var on = new Vector3[at.Length]; for (int i = 0; i <= n; i++) { Vector3 q = at[i] - way * 0.03f; for (int s = 0; s < 30; s++) q += way * (Skin(q) * 0.85f); on[i] = q - way * 0.00036f; }
                k.Sheet(n, 1, (u, v) => { int i = Mathf.RoundToInt(u * n); Vector3 along = (on[Mathf.Min(n, i + 1)] - on[Mathf.Max(0, i - 1)]).normalized; return on[i] + Vector3.Cross(way, along) * ((v - 0.5f) * width * Mathf.Sin(Mathf.PI * (0.08f + 0.84f * u))); }, true);
            }
            for (int c = 0; c < 5; c++)
                for (int i = 1; i + 1 < chain[c].Length; i++)
                {
                    Pose p = j[First(c) + 1 + i]; float r = c == 0 ? Thick[0][i] : Thick[c][i];
                    for (int s = -1; s <= 1; s++) { var at = new Vector3[6]; for (int n = 0; n < 6; n++) { float a = (n / 5f - 0.5f) * (s == 0 ? 1.7f : 1.3f); at[n] = p.position + p.right * (Mathf.Sin(a) * r) + p.forward * (s * r * 0.24f + (s == 0 ? 0 : s * 0.0007f * Mathf.Cos(a * 2))); } Line(at, -p.up, 0.0008f); }
                    { var at = new Vector3[6]; for (int n = 0; n < 6; n++) at[n] = p.position + p.right * (Mathf.Sin((n / 5f - 0.5f) * 1.9f) * r); Line(at, p.up, 0.0009f); }
                }
            Vector3[] Palmar(params float[] xz) { var at = new Vector3[xz.Length / 2]; for (int i = 0; i < at.Length; i++) at[i] = V(xz[i * 2], 0, xz[i * 2 + 1]) - Wrist; return at; }
            Line(Palmar(-0.031f, 0.012f, -0.022f, 0.008f, -0.013f, 0.000f, -0.007f, -0.012f, -0.004f, -0.026f, -0.005f, -0.040f), Vector3.up, 0.0013f);
            Line(Palmar(-0.031f, 0.014f, -0.020f, 0.012f, -0.008f, 0.007f, 0.006f, 0.000f, 0.018f, -0.008f, 0.028f, -0.018f), Vector3.up, 0.0012f);
            Line(Palmar(0.043f, 0.004f, 0.032f, 0.006f, 0.020f, 0.012f, 0.008f, 0.018f, -0.004f, 0.022f, -0.012f, 0.029f), Vector3.up, 0.0012f);
            k.Keep = keep;
        }

        /// The end of a sleeve: runs on up the arm, becomes narrow and is closed like a sack. No cut edge, no hole.
        static void Closed(Kit k, float radius, float from, Color cloth, float length = 0.055f)
        {
            k.Use(cloth, 0.05f); k.As(Matter.Cloth);
            k.Sheet(22, 9, (u, v) =>
            {
                float a = u * Mathf.PI * 2, s = v * 1.02f, r = radius * (1 + 0.10f * Mathf.Sin(Mathf.Min(1, s) * 2.4f)) * Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Min(1, s), 5))) * (1 + 0.030f * Mathf.Sin(a * 3 + s * 9) * Mathf.Sin(Mathf.PI * Mathf.Min(1, s)));
                return V(Mathf.Cos(a) * r, from + length * Mathf.Min(1, s), Mathf.Sin(a) * r);
            }, true, (u, v) => P.Mul(cloth, 1 - 0.35f * v * v));
        }

        void Nails(Kit k, Color colour)
        {
            k.Use(colour, 0.75f);
            for (int c = 0; c < 5; c++)
            {
                Pose tip = j[First(c) + chain[c].Length]; float r = Thick[c][3];
                using (k.At(tip.position, tip.rotation))
                    k.Sheet(6, 8, (u, v) =>
                    {
                        float a = (u - 0.5f) * (c == 0 ? 1.45f : 1.95f) * (1 - 0.35f * Mathf.Pow(Mathf.Abs(v * 2 - 1), 3)), rr = r * (c == 0 ? 1.24f : 1.15f);
                        return V(Mathf.Sin(a) * rr, Mathf.Cos(a) * rr - r * 0.06f - r * 0.32f * v * v, Lerp(-r * 1.95f, -r * 0.02f, v));
                    }, false, (u, v) => v > 0.9f ? P.Mix(colour, P.White, 0.55f) : v < 0.1f ? P.Mix(colour, P.White, 0.28f) : P.Mul(colour, 1.02f - 0.10f * Mathf.Abs(u * 2 - 1)));
            }
        }

        // Cuff of the grey hooded jacket that he wore in his room.
        static void Sleeve(Kit k)
        {
            Color c = P.Hex(0x4A5070), rib = P.Hex(0x3C4160); const float end = 0.150f;
            using (k.At(V(0, 0, 0.004f), Quaternion.Euler(-90, 0, 0), V(1.18f, 1, 0.92f)))
            {
                k.Use(rib); k.As(Matter.Cloth);         // knitted band: every second row of stitches lies deeper
                k.Sheet(52, 6, (u, v) => { int i = Mathf.RoundToInt(u * 52) % 52; float a = i / 52f * Mathf.PI * 2, r = (v < 0.01f ? 0.0262f : v < 0.2f ? 0.0302f : v < 0.36f ? 0.0312f : 0.0312f - 0.0009f * Mathf.Sin((v - 0.36f) * 4)) - (i % 2 == 0 && v > 0.01f ? 0.0013f : 0); return V(Mathf.Cos(a) * r, v < 0.01f ? 0.0025f : 0.028f * (v - 0.16f) / 0.84f, Mathf.Sin(a) * r); }, true, (u, v) => P.Mul(rib, Mathf.RoundToInt(u * 52) % 2 == 0 ? 0.70f : 1.10f));
                k.Use(c); k.As(Matter.Cloth);           // the sleeve: full over the band, folds, closed at the end
                k.Sheet(30, 26, (u, v) =>
                {
                    float a = u * Mathf.PI * 2, y = 0.0255f + (end - 0.0255f) * v, s = (y - 0.0255f) / 0.02f, r = Lerp(0.0296f, 0.0375f, Ease(Mathf.Clamp01(s))) + 0.0035f * v;
                    r += Mathf.Clamp01(s) * (0.0013f * Mathf.Sin(y * 230 + 1.6f * Mathf.Sin(a * 2 + 0.6f)) * (1 - v) + 0.0011f * Mathf.Sin(a * 3 + y * 60));
                    r *= Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Clamp01((v - 0.62f) / 0.38f), 2.6f)));
                    return V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                }, true, (u, v) => P.Mul(c, (1 + 0.10f * Mathf.Sin((0.0255f + (end - 0.0255f) * v) * 230 + 1.6f * Mathf.Sin(u * Mathf.PI * 4 + 0.6f))) * (1 - 0.30f * Mathf.Clamp01(v * 2 - 1))));
            }
        }

        // Ring round a finger bone or the wrist, part of the way t0..t1 of bone i. Thickness beyond the skin.
        void Band(Kit k, int c, int i, float t0, float t1, float more, int sides = 10, float round = 0.0012f)
        {
            Vector3 a = chain[c][i], b = chain[c][i + 1]; float len = (b - a).magnitude, r0 = Lerp(c == 0 ? Thick[0][i] : Thick[c][i], Thick[c][Mathf.Min(3, i + 1)], t0) + more, r1 = Lerp(c == 0 ? Thick[0][i] : Thick[c][i], Thick[c][Mathf.Min(3, i + 1)], t1) + more;
            Vector3 way = (b - a) / len;
            using (k.At(a + way * len * t0, Quaternion.LookRotation(Vector3.Cross(Vector3.right, way), way)))
            { float l = len * (t1 - t0); k.Turn(sides, r0 - more - 0.001f, 0, r0 - round * 0.3f, 0, r0, round, r1, l - round, r1 - round * 0.3f, l, r1 - more - 0.001f, l); }
        }

        // ---- 1 Storm Sovereign: ribbons of wind ----

        void Wind(Kit k)
        {
            Flesh(k, p => { Near(p, out float a); return P.Mix(SkinColour(p), P.Hex(0xBFE6F2), 0.18f + 0.62f * Ease((a + 0.3f) / 2.8f)); }, 0.35f); Nails(k, P.Wind); Cuff(k, P.Hex(0x3E5F8C), P.Hex(0xDDF6FF));
            void Ribbon(Vector3[] line, Func<float, float> radius, float turns, float start, float width, Vector3 side)
            {
                const int n = 26;
                for (int pass = 0; pass < 2; pass++)
                {
                    k.Layer = pass == 0 ? 3 : 0; k.Use(pass == 0 ? P.Wind : P.Hex(0xE6FBFF), 0, pass == 0 ? 0.1f : 0.75f);
                    k.Sheet(n, 1, (u, v) =>
                    {
                        float s = u * (line.Length - 1); int i = Mathf.Min(line.Length - 2, (int)s); Vector3 c = Vector3.Lerp(line[i], line[i + 1], s - i), way = (line[line.Length - 1] - line[0]).normalized;
                        Vector3 x = Vector3.ProjectOnPlane(side, way).normalized, y = Vector3.Cross(way, x); float a = (start + turns * u) * Mathf.PI * 2, w = width * (pass == 0 ? 1 : 0.22f) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 0.96f + 0.02f)), r = radius(u) + (pass == 0 ? 0 : 0.0004f);
                        return c + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * r + way * ((v - 0.5f) * w);
                    }, pass == 1, null);
                    for (int i = k.Uv.Count - (n + 1) * 2 * (pass + 1); i < k.Uv.Count; i++) k.Uv[i] = new Vector2(k.Uv[i].y, k.Uv[i].x);     // the bands run along the ribbon
                }
                k.Layer = 0;
            }
            for (int c = 0; c < 5; c++) { int cc = c; Ribbon(chain[c], u => Lerp(Thick[cc][0], Thick[cc][3], u) + 0.0035f + 0.003f * Mathf.Sin(u * 9 + cc), 2.4f, c * 0.23f, 0.0085f, Vector3.right); }
            for (int i = 0; i < 3; i++) Ribbon(new[] { V(0.002f, 0, -0.045f + i * 0.012f), V(0.002f, 0, 0.012f + i * 0.012f) }, u => 0.034f + 0.007f * Mathf.Sin(u * 7 + 2), 1.4f, i * 0.33f, 0.013f, Vector3.right);
        }

        // ---- 2 Hands of Plenty: warm soil and green shoots ----

        void Soil(Kit k)
        {
            Flesh(k, p =>
            {
                Near(p, out float a); float n = Noise(p * 70) * 0.5f + Noise(p * 170 + V(3, 1, 2)) * 0.5f;
                Color soil = P.Mix(P.Hex(0x7A4E30), P.Hex(0x4C2F22), 0.5f + n * 0.8f);
                float moss = Ease((p.y - 0.006f + 0.010f * Noise(p * 60 + V(9, 0, 0))) / 0.012f) * (a < 0.6f ? 1 : 0.35f);
                return P.Mix(soil, P.Hex(0x6E9A3C), moss * 0.62f);
            }, 0.05f);
            Nails(k, P.Hex(0xB98A5A));
            void Shoot(Vector3 at, Quaternion turn, float size, int seed)
            {
                using (k.At(at, turn, Vector3.one * size))
                {
                    k.Use(P.Hex(0x9CCB4E)); Vector3 top = V(0.0015f, 0.0125f, 0.002f); k.Tube(0.0011f, 0.0007f, 4, V(0, -0.001f, 0), V(-0.0008f, 0.006f, 0), top);
                    for (int s = -1; s <= 1; s += 2) using (k.At(top, V(-25, seed * 57 + (s > 0 ? 0 : 175), 0)))
                    { k.Use(s > 0 ? P.Hex(0x86C24A) : P.Hex(0x6BAF3E), 0.2f); k.Sheet(2, 3, (u, v) => { float w = Mathf.Sin(Mathf.PI * Mathf.Clamp01(v * 0.86f + 0.07f)) * 0.0042f; return V((u - 0.5f) * 2 * w, 0.004f * v - Mathf.Abs(u - 0.5f) * -0.003f + 0.002f * Mathf.Sin(v * 3), v * 0.0125f); }); }
                }
            }
            for (int c = 1; c < 5; c++) { Vector3 q = Back(chain[c][0].x, chain[c][0].z - 0.002f); Shoot(q, OnSkin(q, c * 70), 1.15f + 0.25f * (c % 2), c); }
            for (int c = 0; c < 5; c++) { Vector3 q = Back(chain[c][1].x * 0.7f + chain[c][0].x * 0.3f, chain[c][1].z * 0.7f + chain[c][0].z * 0.3f); Shoot(q, OnSkin(q, c * 130), 0.75f, c + 9); }
            float[] xz = { -0.014f, 0.045f, 0.012f, 0.052f, 0.026f, 0.030f, -0.004f, 0.024f, 0.010f, 0.010f, -0.022f, 0.020f };
            for (int i = 0; i < xz.Length; i += 2) { Vector3 q = Back(xz[i], xz[i + 1]); Shoot(q, OnSkin(q, i * 77), 0.9f + 0.5f * Hash(i, 5), i + 20); }
            { Vector3 q = Back(0.004f, 0.062f); using (k.At(q, OnSkin(q, 30))) { k.Use(P.Hex(0x7FB848)); k.Tube(0.001f, 4, default, V(0, 0.010f, 0)); k.Use(P.Hex(0xF6E27A)); for (int i = 0; i < 6; i++) using (k.At(V(0, 0.0105f, 0) + Polar(i * 60, 0.0032f), V(0, i * 60, 0))) k.Ball(default, V(0.0017f, 0.0010f, 0.0030f), 5, 3); k.Use(P.Hex(0xE08A3A)); k.Ball(V(0, 0.0112f, 0), 0.0019f, 6, 4); } }     // one flower
            Bracelet(k, P.Hex(0x7A8A3A), P.Hex(0xE3C04E));
        }

        // Plaited ring at the wrist, hides the end of the arm.
        void Bracelet(Kit k, Color a, Color b)
        {
            using (k.At(V(0, 0, -0.006f), Quaternion.Euler(-90, 0, 0), V(1.18f, 1, 0.92f)))
            {
                for (int i = 0; i < 2; i++) { var path = new Vector3[25]; for (int s = 0; s <= 24; s++) path[s] = Polar(s * 15, 0.0285f + 0.0022f * Mathf.Sin(s * Mathf.PI / 2 + i * Mathf.PI), 0.004f + 0.0045f * Mathf.Cos(s * Mathf.PI / 2 + i * Mathf.PI)); k.Use(i == 0 ? a : b); k.Tube(path, t => 0.0042f, 5, null, 1, Vector3.up, false); }
                k.Use(P.Mul(a, 0.6f)); k.Turn(14, 0.024f, 0.004f, 0.029f, 0.006f, 0.030f, 0.030f); Closed(k, 0.0297f, 0.0295f, P.Mul(a, 0.6f), 0.045f);
            }
        }

        // ---- 3 Legion's Call: red cloth and twelve marks ----

        void Cloth(Kit k)
        {
            Flesh(k, SkinColour); Nails(k, NailPink); Creases(k);
            Color red = P.Hex(0xB0302A), dark = P.Hex(0x86222A);
            void Strip(float z, float tilt, float half, float more, Color c) { k.Use(c, 0.08f); Wrap(k, V(0.004f, 0, z), Quaternion.Euler(0, tilt, 0) * Vector3.forward, half, more, v => P.Mul(c, 1.05f - 0.42f * Mathf.Pow(Mathf.Abs(v * 2 - 1), 3))); }
            Strip(0.0560f, 11, 0.0105f, 0.0022f, red); Strip(0.0290f, -15, 0.0100f, 0.0032f, dark);
            for (int c = 0; c < 5; c++) { k.Use(c % 2 == 0 ? red : dark, 0.08f); Band(k, c, 0, c == 0 ? 0.30f : 0.36f, 0.58f, 0.0016f); k.Use(c % 2 == 0 ? dark : red, 0.08f); Band(k, c, 0, 0.56f, 0.82f, 0.0022f); }
            // Wrap round the wrist with a loose end.
            using (k.At(V(0, 0, 0.004f), Quaternion.Euler(-90, 0, 0), V(1.18f, 1, 0.92f)))
                for (int i = 0; i < 4; i++) { k.Use(i % 2 == 0 ? red : dark, 0.08f); k.Turn(16, 0.024f, i * 0.0115f - 0.001f, 0.0272f + 0.001f * (i % 2), i * 0.0115f, 0.0280f + 0.001f * (i % 2), i * 0.0115f + 0.006f, 0.0272f, i * 0.0115f + 0.013f, 0.024f, i * 0.0115f + 0.0135f); if (i == 3) Closed(k, 0.0262f, 0.044f, P.Mul(dark, 0.75f)); }
            k.Use(red); k.Sheet(3, 8, (u, v) => V(0.030f + 0.012f * v + 0.003f * Mathf.Sin(v * 7), 0.004f - 0.030f * v * v + (u - 0.5f) * 0.004f, -0.008f + (u - 0.5f) * 0.013f - 0.014f * v));
            // Twelve marks of gold thread: eight swords, four bows.
            for (int i = 0; i < 12; i++)
            {
                bool bow = i >= 8; int col = i % 4, row = i / 4; float x = -0.0175f + col * 0.0135f + (row == 1 ? 0 : 0), z = row == 0 ? 0.0602f : row == 1 ? 0.0520f : 0.0290f;
                Vector3 n = Quaternion.Euler(0, row < 2 ? 11 : -15, 0) * Vector3.forward; z -= (x - 0.004f) * n.x / n.z;
                Vector3 q = Back(x, z); q.y += row < 2 ? 0.0024f : 0.0034f;
                using (k.At(q, OnSkin(V(x, q.y, z), row < 2 ? 11 : -15))) { k.Use(P.Gold, 0.8f, 0.25f); if (bow) k.Tube(new[] { V(-0.0030f, 0, -0.0035f), V(0.0015f, 0.0002f, -0.0015f), V(0.0015f, 0.0002f, 0.0015f), V(-0.0030f, 0, 0.0035f) }, t => 0.0008f, 4); else { k.Box(default, V(0.0014f, 0.0010f, 0.0068f)); k.Box(V(0, 0, -0.0016f), V(0.0042f, 0.0010f, 0.0013f)); } }
            }
        }

        // ---- 4 Divine Bulwark: cut stone, light in the joints ----

        void Stone(Kit k)
        {
            Color light = P.Hex(0xFFD37A), stone = P.Hex(0x9C978F);
            k.Use(light, 0, 1); k.Clay(p => Skin(p) + (p.z < 0.085f ? 0.0058f : 0.0040f), Kit.Lines(-0.102f, 0.066f, 0.0062f), Kit.Lines(-0.050f, 0.032f, 0.0058f), Kit.Lines(-0.052f, 0.186f, 0.0085f), (p, n) => P.Mix(light, P.Hex(0xFF9A3A), 0.35f + 0.3f * Noise(p * 60)));
            int seed = 0;
            Color Cut() { seed++; return P.Mul(P.Mix(stone, seed % 3 == 0 ? P.Hex(0x7F8496) : P.Hex(0xB7AC98), Hash(seed, 8) * 0.55f), 0.94f + 0.12f * Hash(seed, 9)); }
            for (int c = 0; c < 5; c++)
                for (int i = 0; i + 1 < chain[c].Length; i++)
                {
                    Vector3 a = chain[c][i], b = chain[c][i + 1], way = (b - a).normalized; int own = First(c) + 1 + i;
                    float ra = c == 0 ? Thick[0][i] : Thick[c][i], rb = i + 2 == chain[c].Length ? Thick[c][3] : c == 0 ? Thick[0][i + 1] : Thick[c][i + 1];
                    bool tip = i + 2 == chain[c].Length; Vector3 from = a + way * 0.0022f, to = b + way * (tip ? 0.0008f : -0.0022f);
                    k.Bone = q => new BoneWeight { boneIndex0 = own, weight0 = 1 };          // stone does not bend
                    k.Use(Cut(), 0.1f); using (k.At((from + to) * 0.5f, Quaternion.LookRotation(-(j[own].rotation * Vector3.up), way))) k.Box(default, V(ra * 2.06f, (to - from).magnitude, ra * 1.98f), tip ? 0.0040f : 0.0026f, rb / ra, rb / ra);
                }
            void Slab(float y, float thick, params float[] xz)
            {
                float mx = 0, mz = 0; for (int i = 0; i < xz.Length; i += 2) { mx += xz[i]; mz += xz[i + 1]; }
                mx /= xz.Length / 2; mz /= xz.Length / 2; var at = V(mx, 0, mz) - Wrist; var w = Weights(at); k.Bone = q => w;
                k.Use(Cut(), 0.1f); using (k.At(V(0, y, 0) - Wrist, Quaternion.Euler(90, 0, 0))) k.Plate(Kit.Pts(xz), thick, 0.0028f);
            }
            for (int s = 0; s < 2; s++)
            {
                float y = s == 0 ? 0.0085f : -0.0115f, t = 0.0135f;
                Slab(y, t, -0.040f, 0.024f, -0.040f, -0.006f, -0.017f, -0.002f, -0.0150f, 0.027f);
                Slab(y + 0.001f, t, -0.0125f, 0.028f, -0.0145f, -0.002f, 0.0070f, -0.006f, 0.0075f, 0.028f);
                Slab(y, t, 0.0100f, 0.0265f, 0.0095f, -0.006f, 0.0260f, -0.010f, 0.0270f, 0.018f);
                Slab(y - 0.001f, t, 0.0295f, 0.0125f, 0.0285f, -0.010f, 0.0420f, -0.014f, 0.0480f, 0.008f);
                Slab(y, t, -0.032f, -0.009f, -0.026f, -0.047f, 0.0015f, -0.050f, 0.0005f, -0.007f, -0.016f, -0.0045f);
                Slab(y, t, 0.0030f, -0.0075f, 0.0040f, -0.050f, 0.030f, -0.045f, 0.040f, -0.0165f, 0.026f, -0.0128f);
            }
            {   // ball of the thumb
                Vector3 a = root[0], b = chain[0][0], way = (b - a).normalized; k.Bone = q => new BoneWeight { boneIndex0 = First(0), weight0 = 1 };
                k.Use(Cut(), 0.1f); using (k.At(Vector3.Lerp(a, b, 0.62f), Quaternion.LookRotation(-(j[First(0)].rotation * Vector3.up), way))) k.Box(default, V(0.030f, 0.032f, 0.028f), 0.004f, 0.92f, 0.95f);
            }
            k.Bone = Weights;
            using (k.At(V(0, 0, 0.008f), Quaternion.Euler(-90, 0, 0), V(1.18f, 1, 0.92f))) { for (int i = 0; i < 8; i++) { k.Use(Cut(), 0.1f); k.Sector(0.018f, 0.0325f, i * 45 + 1.5f, i * 45 + 43.5f, -0.0235f + 0.024f, 0.0215f, 2, 0.002f); } k.Use(P.Mul(stone, 0.7f)); k.Turn(12, 0, 0.0015f, 0.030f, 0.0015f, 0.030f, 0.001f); k.Use(P.Hex(0x3A3844)); Closed(k, 0.0280f, 0.0205f, P.Hex(0x3A3844), 0.070f); }
        }

        // ---- 5 Avatar of War: plate metal ----

        void Metal(Kit k)
        {
            Color steel = P.Hex(0xB4BCC9), gold = P.Hex(0xE2B24A);
            Flesh(k, p => P.Mul(P.Hex(0x4A3430), 1 + 0.12f * Noise(p * 110)), 0.1f);
            void Shell(int c, int i, float t0, float t1, float more, Color colour)
            {
                Vector3 a = chain[c][i], b = chain[c][i + 1]; float len = (b - a).magnitude; Vector3 way = (b - a) / len, up = j[First(c) + 1 + i].rotation * Vector3.up;
                float ra = (c == 0 ? Thick[0][i] : Thick[c][i]) + more, rb = (c == 0 ? Thick[0][i + 1] : Thick[c][i + 1]) + more;
                using (k.At(a, Quaternion.LookRotation(up, way)))
                { k.Use(colour, 0.95f); float y0 = len * t0, y1 = len * t1, r0 = Lerp(ra, rb, t0), r1 = Lerp(ra, rb, t1); k.Turn(new[] { new Vector2(r0 - more, y0), new Vector2(r0 + 0.0008f, y0), new Vector2(r0 + 0.0008f, y0 + 0.002f), new Vector2(r0, y0 + 0.003f), new Vector2(r1, y1 - 0.001f), new Vector2(r1 - more, y1) }, 8, t => P.Mul(colour, 0.8f + 0.3f * t), -112, 224); }
            }
            for (int c = 0; c < 5; c++)
            {
                int n = chain[c].Length - 1;
                for (int i = 0; i < n; i++) { Shell(c, i, i == 0 ? 0.20f : 0.12f, i == n - 1 ? 0.94f : 0.62f, 0.0028f, steel); if (i < n - 1) Shell(c, i, 0.58f, 0.98f, 0.0038f, i == 0 ? gold : P.Mul(steel, 0.85f)); }
                // Finger end: a cap of steel, and a dome on every knuckle.
                Pose tip = j[First(c) + n + 1]; k.Use(steel, 0.95f); using (k.At(tip.position, tip.rotation)) k.Ball(V(0, 0.0008f, -Thick[c][3] * 0.95f), V(Thick[c][3] + 0.0022f, Thick[c][3] + 0.0022f, Thick[c][3] * 1.15f), 9, 5, 0, 1);
                if (c == 0) continue;
                Vector3 q = Back(chain[c][0].x, chain[c][0].z); k.Use(gold, 0.95f); using (k.At(q - Vector3.up * 0.0015f, OnSkin(q))) k.Turn(10, 0.0092f, -0.002f, 0.0088f, 0.0015f, 0.0060f, 0.0045f, 0, 0.0072f);
            }
            // Plate on the back of the hand in three layers, each with a thick front edge.
            void Back3(float z, float half, float more, Color c, float wide)
            {
                k.Use(c, 0.95f); Vector3 at = V(0.004f, -0.004f, z); Wrap(k, at, Vector3.forward, half, more, v => P.Mul(c, 0.78f + 0.30f * v), -wide, wide, true, 0.0016f);
                k.Use(gold, 0.95f); Wrap(k, at + Vector3.forward * half, Vector3.forward, 0.0013f, more + 0.0030f, v => gold, -wide, wide);
            }
            Back3(0.0720f, 0.0125f, 0.0020f, steel, 88); Back3(0.0500f, 0.0130f, 0.0030f, P.Mul(steel, 0.90f), 92); Back3(0.0265f, 0.0140f, 0.0040f, steel, 96);
            { Vector3 q = Back(0.004f, 0.055f); q.y += 0.0038f; using (k.At(q, OnSkin(V(0.004f, q.y, 0.055f)))) { k.Use(P.Hex(0xFF5A3A), 0.9f, 0.7f); k.Ball(default, V(0.0060f, 0.0035f, 0.0075f), 8, 4); k.Use(gold, 0.95f); var ring = new Vector3[13]; for (int i = 0; i < 13; i++) ring[i] = V(Mathf.Cos(i * 0.5236f) * 0.0068f, 0, Mathf.Sin(i * 0.5236f) * 0.0084f); k.Tube(ring, t => 0.0013f, 5, null, 1, Vector3.up, false); } }
            using (k.At(V(0, 0, 0.012f), Quaternion.Euler(-90, 0, 0), V(1.16f, 1, 0.94f)))
            {
                k.Use(gold, 0.95f); k.Turn(18, 0.026f, 0, 0.0305f, 0, 0.0315f, 0.003f, 0.0305f, 0.006f); k.Use(steel, 0.95f); k.Turn(18, 0.0300f, 0.005f, 0.0315f, 0.020f, 0.0375f, 0.045f, 0.0440f, 0.066f);
                k.Use(gold, 0.95f); k.Turn(18, 0.0435f, 0.064f, 0.0462f, 0.065f, 0.0462f, 0.069f, 0.0420f, 0.071f); k.Use(P.Hex(0x3A2A28)); k.Turn(18, 0.0425f, 0.0705f, 0.034f, 0.062f); Closed(k, 0.0345f, 0.060f, P.Hex(0x4E3834), 0.055f); k.Use(P.Mul(steel, 0.7f), 0.9f); for (int i = 0; i < 6; i++) k.Ball(Polar(i * 60 + 30, 0.0365f, 0.040f), 0.0024f, 6, 4);
            }
        }

        // ---- 6 Chrono Veil: slow golden dust ----

        void Dust(Kit k, Model m)
        {
            Color gold = P.Hex(0xF3C65A);
            k.Use(P.Skin, 0.5f);
            k.Clay(Skin, Xs, Ys, Zs, (p, n) =>
            {
                Near(p, out float a); float t = Ease((a + 0.2f + 0.5f * Noise(p * 75)) / 2.3f);
                k.Emit = t * 0.42f; return P.Mix(SkinColour(p), P.Mix(gold, P.Hex(0xFFF0B8), 0.4f * t), t * 0.92f);
            });
            Nails(k, P.Hex(0xFFE9A0));
            // Grains that hang around the fingers, and the ones that stay behind when the hand moves.
            for (int i = 0; i < 46; i++)
            {
                int c = i % 5; float t = Hash(i, 61) * (chain[c].Length - 1.001f); int s = (int)t; Vector3 at = Vector3.Lerp(chain[c][s], chain[c][s + 1], t - s), o = V(Hash(i, 62) - 0.5f, Hash(i, 63) - 0.35f, Hash(i, 64) - 0.5f).normalized * (0.011f + 0.012f * Hash(i, 65));
                float size = 0.0009f + 0.0016f * Hash(i, 66); k.Layer = 0; k.Use(gold, 0, 0.8f); k.Lump(at + o, Vector3.one * size, 0, 0.3f, i);
                if (i % 2 == 0) { k.Layer = 4; k.Use(gold, 0, 0.55f); k.Ball(at + o, size * 4, 6, 4); }
            }
            k.Layer = 0;
            using (k.At(V(0, 0, 0.004f), Quaternion.Euler(-90, 0, 0), V(1.18f, 1, 0.92f))) { k.Use(gold, 0.9f); k.Turn(18, 0.0255f, 0, 0.0285f, 0.0005f, 0.0290f, 0.004f, 0.0285f, 0.0075f, 0.0255f, 0.008f); k.Turn(18, 0.0255f, 0.016f, 0.0290f, 0.0165f, 0.0295f, 0.020f, 0.0290f, 0.0235f, 0.0255f, 0.024f); k.Use(P.Hex(0x3E3A5E)); k.Turn(18, 0.0268f, 0.006f, 0.0272f, 0.018f, 0.0290f, 0.041f); Closed(k, 0.0288f, 0.0405f, P.Hex(0x3E3A5E)); k.Use(P.Hex(0xFFF3C8), 0, 0.8f); for (int i = 0; i < 12; i++) k.Ball(Polar(i * 30, 0.0276f, 0.012f), 0.0013f, 5, 3); }
            m.After = go => DustTrail(go);
        }

        static void DustTrail(GameObject go)
        {
            var o = new GameObject("dust"); o.transform.SetParent(go.transform.Find(HandJoint.MiddleProximal.ToString()), false); o.transform.localPosition = V(0, 0, 0.02f);
            var ps = o.AddComponent<ParticleSystem>(); ps.Stop();
            var main = ps.main; main.simulationSpace = ParticleSystemSimulationSpace.World; main.scalingMode = ParticleSystemScalingMode.Hierarchy; main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 3.2f); main.startSpeed = 0.006f; main.startSize = new ParticleSystem.MinMaxCurve(0.0010f, 0.0030f); main.maxParticles = 160; main.startColor = new Color(1, 0.80f, 0.36f, 1); main.gravityModifier = 0; main.playOnAwake = true;
            var e = ps.emission; e.rateOverTime = 14; e.rateOverDistance = 60;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = V(0.085f, 0.02f, 0.10f);
            var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 0), new Keyframe(0.15f, 1), new Keyframe(1, 0)));
            var r = o.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = Grain; r.sharedMaterial = go.GetComponent<SkinnedMeshRenderer>().sharedMaterials[0]; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }

        static Mesh grain;
        static Mesh Grain
        {
            get
            {
                if (grain != null) return grain;
                var k = new Kit(); k.Use(Color.white, 0, 1); k.Lump(default, Vector3.one, 0, 0.2f, 3);
                grain = new Mesh { name = "grain", hideFlags = HideFlags.DontSave }; grain.SetVertices(k.Pos); grain.SetNormals(k.Nor); grain.SetColors(k.Col); grain.SetTriangles(k.Tris[0], 0);
                return grain;
            }
        }

        // ---- 7 Oath of Rebirth: burnt finger tips, a small flame ----

        void Burnt(Kit k, Model m)
        {
            k.Use(P.Skin, 0.15f);
            k.Clay(Skin, Xs, Ys, Zs, (p, n) =>
            {
                int c = Near(p, out float a); float end = chain[c].Length - 1, t = Ease((a - end + 2.1f + 0.7f * Noise(p * 80)) / 1.3f);          // black at the tips, soot to the knuckles
                float ember = Mathf.Clamp01(1 - Mathf.Abs(Noise(p * 130 + V(1, 7, 3))) * 5.5f) * Ease((t - 0.25f) * 2.2f);
                k.Emit = ember * 0.9f;
                return P.Mix(P.Mix(SkinColour(p), P.Hex(0x2B2226), t * 0.96f), P.Hex(0xFF7A2A), ember);
            });
            Nails(k, P.Hex(0x3A2C2C));
            using (k.At(V(0, 0, 0.002f), Quaternion.Euler(-90, 0, 0), V(1.18f, 1, 0.92f)))
            { k.Use(P.Hex(0xE8DEC8)); for (int i = 0; i < 3; i++) k.Turn(16, 0.024f, i * 0.0125f - 0.001f, 0.0280f - 0.0006f * (i % 2), i * 0.0125f, 0.0288f, i * 0.0125f + 0.007f, 0.0275f, i * 0.0125f + 0.014f, 0.024f, i * 0.0125f + 0.0152f); Closed(k, 0.0268f, 0.036f, P.Hex(0xC9BCA4), 0.050f); k.Use(P.Red); k.Turn(16, 0.0289f, 0.0085f, 0.0297f, 0.0105f, 0.0297f, 0.0140f, 0.0289f, 0.016f); }
            m.Add(new Model("flame", Fire.Flame(0.030f, 0.0075f)) { Under = HandJoint.IndexTip.ToString(), After = go => Fire.Burn(go, 1, false) }, V(0, 0, -0.004f));
        }
    }

    /// Flames of the gifts, candles and fires.
    internal static class Fire
    {
        /// Burns to +Y. Three shells and a soft light around them.
        public static Kit Flame(float high, float wide)
        {
            var k = new Kit { Bottom = 1, Top = 1 };
            for (int i = 0; i < 3; i++)
            {
                float s = 1 - i * 0.27f; Color low = P.Hex(new uint[] { 0xFF6A2A, 0xFFA53A, 0xFFF0B8 }[i]), top = P.Hex(new uint[] { 0xE0401E, 0xFF7A2A, 0xFFC860 }[i]);
                k.Layer = i == 0 ? 3 : 0; k.Use(low, 0, i == 0 ? 0.25f : 1);
                var q = new Vector2[8]; for (int n = 0; n < 8; n++) { float t = n / 7f; q[n] = new Vector2(wide * s * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.62f)), 0.9f) + 1e-6f, high * s * t + high * 0.03f * i); }
                q[0].x = q[7].x = 0; k.Turn(q, 8, t => P.Mix(low, top, t * t));
            }
            k.Layer = 4; k.Use(P.Hex(0xFF8A3A), 0, 0.72f); k.Ball(V(0, high * 0.42f, 0), V(high * 0.9f, high * 0.9f, high * 0.9f), 10, 7);
            return k;
        }

        /// The flame leans, stretches and always burns upward. dies: it goes out and lights itself again every five seconds.
        public static void Burn(GameObject go, float size, bool dies)
        {
            Transform t = go.transform; Transform world = t;
            Mover.On(go, time =>
            {
                float n = Noise(V(time * 5.5f, size * 3.1f, 0)), n2 = Noise(V(time * 3.7f, 8, 1)), on = 1;
                if (dies) { float c = Mathf.Repeat(time, 5.2f); on = c < 3.6f ? 1 : c < 4.0f ? 1 - (c - 3.6f) / 0.4f : c < 4.7f ? 0.001f : Mathf.Min(1.25f, (c - 4.7f) / 0.28f); }
                world.localScale = V(size * (1 - 0.10f * n) * on, size * (1 + 0.20f * n) * on, size * (1 - 0.10f * n) * on);
                world.rotation = Quaternion.Euler(n2 * 9, 0, n * 9);
            });
        }
    }
}
