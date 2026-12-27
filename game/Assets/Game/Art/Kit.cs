// Mesh kit: builds a model from rounded boxes, turned shapes, tubes, sheets and lumps, with painted vertex colours.
// Plain data only, no scene objects, so models can be built on worker threads.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CM.Art
{
    /// Colours as linear numbers. P = palette of DESIGN.md 12.2 plus what the models need.
    internal static class P
    {
        public static readonly Color
            Night = Hex(0x2A2350), Wood = Hex(0x7A4A2B), WoodDark = Hex(0x4E2E20), WoodLight = Hex(0xA8703F), Key = Hex(0xFFB45E),
            Fill = Hex(0x5C7CC9), Heal = Hex(0x6BFF8F), Gold = Hex(0xF2C14E), GoldDark = Hex(0xB07A26), Wind = Hex(0xBFF4FF),
            Fire = Hex(0xFF6A2A), Enemy = Hex(0xB23AE0), EnemyDark = Hex(0x5E2A78), Grass = Hex(0x6FA84A), GrassDark = Hex(0x47803C),
            Leaf = Hex(0x5E9A3E), LeafDark = Hex(0x3C6E3A), Pine = Hex(0x2F6350), Rock = Hex(0x8C857C), RockDark = Hex(0x625C5E),
            Fading = Hex(0xA9AFB5), Red = Hex(0xB8322A), RedDark = Hex(0x7C1F25), Cream = Hex(0xEBD9B4), Plaster = Hex(0xE3CDA0),
            Thatch = Hex(0xCFA04E), ThatchDark = Hex(0x9A6C34), Tile = Hex(0xB5482F), Skin = Hex(0xE8A87C), SkinDark = Hex(0xB97550),
            Hair = Hex(0x6B3A20), Leather = Hex(0x8A5630), LeatherDark = Hex(0x58351F), Steel = Hex(0xA9B2C0), SteelDark = Hex(0x646E82),
            White = Hex(0xF4EFE6), Black = Hex(0x1B1720), Bone = Hex(0xE4D6B0), Soil = Hex(0x6A4630);

        public static Color Hex(uint rgb) => new Color(Lin((rgb >> 16 & 255) / 255f), Lin((rgb >> 8 & 255) / 255f), Lin((rgb & 255) / 255f), 1);
        static float Lin(float c) => c <= 0.04045f ? c / 12.92f : (float)Math.Pow((c + 0.055) / 1.055, 2.4);
        public static Color Mix(Color a, Color b, float t) => Color.LerpUnclamped(a, b, t);
        public static Color Mul(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
    }

    internal static class Num
    {
        /// Smooth noise, -1..1. Repeatable, safe on every thread.
        public static float Noise(Vector3 p)
        {
            int x = (int)Math.Floor(p.x), y = (int)Math.Floor(p.y), z = (int)Math.Floor(p.z);
            float fx = Ease(p.x - x), fy = Ease(p.y - y), fz = Ease(p.z - z);
            float a = Lerp(Lerp(Hash(x, y, z), Hash(x + 1, y, z), fx), Lerp(Hash(x, y + 1, z), Hash(x + 1, y + 1, z), fx), fy);
            float b = Lerp(Lerp(Hash(x, y, z + 1), Hash(x + 1, y, z + 1), fx), Lerp(Hash(x, y + 1, z + 1), Hash(x + 1, y + 1, z + 1), fx), fy);
            return Lerp(a, b, fz) * 2 - 1;
        }

        public static float Hash(int x, int y = 0, int z = 0)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177);
                h = (h ^ h >> 13) * 1274126177; h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        public static float Ease(float t) { t = t < 0 ? 0 : t > 1 ? 1 : t; return t * t * (3 - 2 * t); }
        public static float Lerp(float a, float b, float t) => a + (b - a) * t;
        public static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        public static Vector3 Polar(float angleDeg, float r, float y = 0) =>
            new Vector3((float)Math.Sin(angleDeg * Mathf.Deg2Rad) * r, y, (float)Math.Cos(angleDeg * Mathf.Deg2Rad) * r);
    }

    internal sealed partial class Kit
    {
        public readonly List<Vector3> Pos = new List<Vector3>(), Nor = new List<Vector3>();
        public readonly List<Color> Col = new List<Color>();
        public readonly List<Vector2> Uv = new List<Vector2>();
        /// x shine, y colour group of a unit (1 team cloth, 2 skin, 3 hair), z size of the brush strokes per metre, w how far it bends in wind (m)
        public readonly List<Vector4> Extra = new List<Vector4>();
        /// Units only. A: parent joint + height of the hip. B: own joint + body part.
        public readonly List<Vector4> JointA = new List<Vector4>(), JointB = new List<Vector4>();
        public readonly List<BoneWeight> Weights = new List<BoneWeight>();
        /// How important a point is when Slim takes triangles away, 1 = normal.
        public readonly List<float> Keeps = new List<float>();
        public float Keep = 1;
        /// 0 = painted, 1 = glow (additive), 2 = glow with a bright outline (ghost, glass), 3 = glow with bands that run along uv.y, 4 = soft ball of light
        public readonly List<int>[] Tris = { new List<int>(), new List<int>(), new List<int>(), new List<int>(), new List<int>(), new List<int>() };

        // The brush: valid for everything that is built after it is set.
        public Color Paint = Color.white;
        public float Shine, Emit, Grain, Group, Bottom = 0.78f, Top = 1.08f;
        public int Layer;
        public Func<Vector3, float> Bend;                  // point -> metres of movement in wind
        public Vector4 JA, JB;
        public Func<Vector3, BoneWeight> Bone;             // point (model space) -> weights
        public bool Unit;

        Matrix4x4 m = Matrix4x4.identity, mn = Matrix4x4.identity;
        bool flip;
        readonly Stack<Matrix4x4> stack = new Stack<Matrix4x4>();

        public int Triangles => (Tris[0].Count + Tris[1].Count + Tris[2].Count + Tris[3].Count + Tris[4].Count + Tris[5].Count) / 3;

        // ---- brush and place ----

        public Kit Use(Color colour, float shine = 0, float emit = 0) { Paint = colour; Shine = shine; Emit = emit; now = Choose(colour, shine, emit); return this; }

        public readonly struct Scope : IDisposable
        {
            readonly Kit kit;
            public Scope(Kit k) { kit = k; }
            public void Dispose() { kit.Set(kit.stack.Pop()); }
        }

        /// using (k.At(...)) { ... } : everything inside is built in this place.
        public Scope At(Vector3 pos, Vector3 euler = default, Vector3? scale = null) => At(pos, Quaternion.Euler(euler), scale);

        public Scope At(Vector3 pos, Quaternion rot, Vector3? scale = null)
        {
            stack.Push(m);
            Set(m * Matrix4x4.TRS(pos, rot, scale ?? Vector3.one));
            return new Scope(this);
        }

        void Set(Matrix4x4 to)
        {
            m = to; mn = to.inverse.transpose; flip = to.determinant < 0;
            size = new Vector3(Len(to, 0), Len(to, 1), Len(to, 2));
        }

        // ---- single points ----

        public int Vert(Vector3 p, Vector3 n, Color c, Vector2 uv = default)
        {
            Vector3 q = p, qn = n;
            p = m.MultiplyPoint3x4(p);
            n = mn.MultiplyVector(n);
            float len = n.magnitude;
            Pos.Add(p); Nor.Add(len > 1e-6f ? n / len : Vector3.up);
            c.a = 1 - Emit;
            Col.Add(c); Uv.Add(uv); Matters(q, qn);
            Extra.Add(new Vector4(Shine, Group, Grain, Bend == null ? 0 : Bend(p))); Keeps.Add(Keep);
            if (Unit) { JointA.Add(JA); JointB.Add(JB); }
            if (Bone != null) Weights.Add(Bone(p));
            return Pos.Count - 1;
        }

        public void Tri(int a, int b, int c)
        {
            if (a == b || b == c || a == c) return;
            var t = Tris[Layer];
            t.Add(a); if (flip) { t.Add(c); t.Add(b); } else { t.Add(b); t.Add(c); }
        }

        public void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }

        // Three points of a convex body, in any order: turned so that they are seen from outside.
        void TriOut(int a, int b, int c, Vector3 middleWorld)
        {
            Vector3 pa = Pos[a], n = Vector3.Cross(Pos[b] - pa, Pos[c] - pa);
            if (n.sqrMagnitude < 1e-16f) return;
            bool good = Vector3.Dot(n, pa + Pos[b] + Pos[c] - middleWorld * 3) > 0;
            var t = Tris[Layer];
            t.Add(a); t.Add(good ? b : c); t.Add(good ? c : b);
        }

        Color Shade(float t) => P.Mul(Paint, Num.Lerp(Bottom, Top, t));

        // ---- shapes ----

        /// Flat piece of a ring: from radius r0 to r1 and angle a0 to a1 (degrees), top at y1. 5 sides, no bottom.
        public void Sector(float r0, float r1, float a0, float a1, float y0, float y1, int steps = 3, float bevel = 0.03f)
        {
            Piece();
            int f = Pos.Count;
            for (int i = 0; i <= steps; i++)
            {
                float a = Num.Lerp(a0, a1, (float)i / steps);
                Vector3 o = Num.Polar(a, 1);
                Vert(o * (r0 + bevel) + Vector3.up * y1, Vector3.up, Shade(1)); Vert(o * (r1 - bevel) + Vector3.up * y1, Vector3.up, Shade(1));
                Vert(o * r0 + Vector3.up * (y1 - bevel), -o, Shade(0.7f)); Vert(o * r0 + Vector3.up * y0, -o, Shade(0));
                Vert(o * r1 + Vector3.up * (y1 - bevel), o, Shade(0.7f)); Vert(o * r1 + Vector3.up * y0, o, Shade(0));
            }
            for (int i = 0; i < steps; i++)
            {
                int a = f + i * 6, b = a + 6;
                Quad(a, a + 1, b + 1, b); Quad(a + 1, a + 4, b + 4, b + 1); Quad(a + 4, a + 5, b + 5, b + 4); Quad(a + 2, a, b, b + 2); Quad(a + 3, a + 2, b + 2, b + 3);
            }
            for (int e = 0; e < 2; e++)
            {
                Vector3 o = Num.Polar(e == 0 ? a0 : a1, 1), n = e == 0 ? Vector3.Cross(o, Vector3.up) : Vector3.Cross(Vector3.up, o);
                int q = Vert(o * (r0 + bevel) + Vector3.up * y1, n, Shade(0.9f)); Vert(o * (r1 - bevel) + Vector3.up * y1, n, Shade(0.9f)); Vert(o * r1 + Vector3.up * y0, n, Shade(0)); Vert(o * r0 + Vector3.up * y0, n, Shade(0));
                if (e == 0) Quad(q, q + 3, q + 2, q + 1); else Quad(q, q + 1, q + 2, q + 3);
            }
        }

        /// Box with cut edges that look round. bevel 0 = plain box. taper: size of the top against the bottom. 44 triangles, plain 12.
        public void Box(Vector3 centre, Vector3 size, float bevel = 0, float taperX = 1, float taperZ = 1)
        {
            Vector3 h = size * 0.5f;
            float b = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.98f);
            Piece(size.x * this.size.x > 1.25f * Mathf.Max(size.y * this.size.y, size.z * this.size.z) ? 1 : size.z * this.size.z > 1.25f * Mathf.Max(size.x * this.size.x, size.y * this.size.y) ? 2 : 0);
            int first = Pos.Count;
            Vector3 mid = m.MultiplyPoint3x4(centre);
            for (int axis = 0; axis < 3; axis++)
                for (int side = -1; side <= 1; side += 2)
                    for (int c = 0; c < 4; c++)
                    {
                        Vector3 s = default, n = default;
                        s[axis] = side; n[axis] = side;
                        s[(axis + 1) % 3] = (c & 1) == 0 ? -1 : 1;
                        s[(axis + 2) % 3] = (c & 2) == 0 ? -1 : 1;
                        Vector3 p = Vector3.Scale(s, h) - Vector3.Scale(s - n, Vector3.one * b);
                        float t = h.y > 0 ? p.y / h.y * 0.5f + 0.5f : 1;
                        p.x *= Num.Lerp(1, taperX, t); p.z *= Num.Lerp(1, taperZ, t);
                        if (axis != 1) n.y = (axis == 0 ? h.x * (1 - taperX) : h.z * (1 - taperZ)) / size.y;
                        Vert(centre + p, n, Shade(axis == 1 ? (side > 0 ? 1.15f : 0) : t));
                    }
            for (int f = 0; f < 6; f++) { int i = first + f * 4; TriOut(i, i + 1, i + 2, mid); TriOut(i + 1, i + 3, i + 2, mid); }
            if (b <= 0) return;
            int At(int axis, int sx, int sy, int sz)
            {
                int[] s = { sx, sy, sz };
                return first + (axis * 2 + (s[axis] > 0 ? 1 : 0)) * 4 + (s[(axis + 1) % 3] > 0 ? 1 : 0) + (s[(axis + 2) % 3] > 0 ? 2 : 0);
            }
            for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                {
                    Edge(At(0, x, y, -1), At(0, x, y, 1), At(1, x, y, -1), At(1, x, y, 1));
                    Edge(At(1, -1, x, y), At(1, 1, x, y), At(2, -1, x, y), At(2, 1, x, y));
                    Edge(At(0, x, -1, y), At(0, x, 1, y), At(2, x, -1, y), At(2, x, 1, y));
                    for (int z = -1; z <= 1; z += 2) TriOut(At(0, x, y, z), At(1, x, y, z), At(2, x, y, z), mid);
                }
            void Edge(int a0, int a1, int b0, int b1) { TriOut(a0, a1, b0, mid); TriOut(a1, b1, b0, mid); }
        }

        /// Beam from a to b with a square section.
        public void Beam(Vector3 a, Vector3 b, float width, float depth, float bevel = 0, float taper = 1)
        {
            Vector3 d = b - a;
            if (d.sqrMagnitude < 1e-10f) return;
            Vector3 up = Mathf.Abs(d.normalized.y) > 0.98f ? Vector3.forward : Vector3.up;
            // the long side of the box is its Y
            var rot = Quaternion.LookRotation(Vector3.Cross(Vector3.Cross(d, up), d), d);
            using (At((a + b) * 0.5f, rot)) Box(Vector3.zero, new Vector3(width, d.magnitude, depth), bevel, taper, taper);
        }

        /// Turned shape round the Y axis. profile = (radius, height) from the bottom up. Corners sharper than 50 degrees stay sharp.
        public void Turn(Vector2[] profile, int sides, Func<float, Color> colour = null, float fromDeg = 0, float sweepDeg = 360)
        {
            Piece();
            bool closed = sweepDeg >= 359.9f;
            int ring = closed ? sides : sides + 1;
            float y0 = float.MaxValue, y1 = float.MinValue;
            foreach (var q in profile) { y0 = Mathf.Min(y0, q.y); y1 = Mathf.Max(y1, q.y); }
            var seg = new Vector2[profile.Length - 1];
            for (int i = 0; i < seg.Length; i++) { Vector2 d = (profile[i + 1] - profile[i]).normalized; seg[i] = new Vector2(d.y, -d.x); }

            int Ring(int i, Vector2 n)
            {
                int start = Pos.Count;
                float t = y1 > y0 ? (profile[i].y - y0) / (y1 - y0) : 1;
                Color c = colour == null ? Shade(t) : colour(t);
                for (int s = 0; s < ring; s++)
                {
                    float a = (fromDeg + sweepDeg * s / sides) * Mathf.Deg2Rad;
                    float sin = Mathf.Sin(a), cos = Mathf.Cos(a);
                    Vert(new Vector3(sin * profile[i].x, profile[i].y, cos * profile[i].x), new Vector3(sin * n.x, n.y, cos * n.x), c, new Vector2((float)s / sides, t));
                }
                return start;
            }

            int low = -1;
            for (int i = 0; i < seg.Length; i++)
            {
                bool smoothLow = i > 0 && Vector2.Dot(seg[i - 1], seg[i]) > 0.64f;
                bool smoothHigh = i + 1 < seg.Length && Vector2.Dot(seg[i], seg[i + 1]) > 0.64f;
                if (!smoothLow || low < 0) low = Ring(i, seg[i]);
                int high = Ring(i + 1, smoothHigh ? (seg[i] + seg[i + 1]).normalized : seg[i]);
                for (int s = 0; s < sides; s++)
                {
                    int s2 = closed ? (s + 1) % sides : s + 1;
                    if (profile[i].x > 1e-5f) Tri(low + s, low + s2, high + s);
                    if (profile[i + 1].x > 1e-5f) Tri(low + s2, high + s2, high + s);
                }
                low = high;
            }
        }

        public void Turn(int sides, params float[] radiusHeight)
        {
            var p = new Vector2[radiusHeight.Length / 2];
            for (int i = 0; i < p.Length; i++) p[i] = new Vector2(radiusHeight[i * 2], radiusHeight[i * 2 + 1]);
            Turn(p, sides);
        }

        public void Cylinder(Vector3 a, Vector3 b, float ra, float rb, int sides, float bevel = 0)
        {
            Vector3 d = b - a; float len = d.magnitude;
            if (len < 1e-6f) return;
            float keep = Keep; if (len > 8 * Mathf.Max(ra, rb)) Keep = Mathf.Max(Keep, 4);      // a thin pole would become a thread
            using (At(a, Quaternion.FromToRotation(Vector3.up, d)))
                if (bevel > 0) Turn(sides, 0, 0, Mathf.Max(0, ra - bevel), 0, ra, bevel, rb, len - bevel, Mathf.Max(0, rb - bevel), len, 0, len);
                else Turn(sides, 0, 0, ra, 0, rb, len, 0, len);
            Keep = keep;
        }

        public void Ball(Vector3 centre, Vector3 radius, int sides = 10, int rings = 6, float fromT = 0, float toT = 1)
        {
            var p = new Vector2[rings + 1];
            for (int i = 0; i <= rings; i++)
            {
                float a = Mathf.PI * Num.Lerp(fromT, toT, (float)i / rings);
                float r = Mathf.Sin(a);
                p[i] = new Vector2(r < 1e-4f ? 0 : r, -Mathf.Cos(a));
            }
            using (At(centre, Quaternion.identity, radius)) Turn(p, sides);
        }

        public void Ball(Vector3 centre, float radius, int sides = 10, int rings = 6) => Ball(centre, Vector3.one * radius, sides, rings);

        /// Round body along a line of points. radius per point, flat = height of the section against its width.
        public void Tube(Vector3[] path, Func<float, float> radius, int sides, Func<float, Color> colour = null, float flat = 1, Vector3 up = default, bool caps = true)
        {
            int n = path.Length;
            var rings = new int[n]; Piece(); float gone = 0, step = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            Vector3 side = Vector3.zero;
            Vector3 hint = up == default ? Vector3.up : up;
            for (int i = 0; i < n; i++)
            {
                Vector3 dir = (path[Math.Min(i + 1, n - 1)] - path[Math.Max(i - 1, 0)]).normalized;
                if (i == 0 || up != default)
                {
                    side = Vector3.Cross(hint, dir);
                    if (side.sqrMagnitude < 1e-4f) side = Vector3.Cross(Vector3.forward, dir);
                    if (side.sqrMagnitude < 1e-4f) side = Vector3.right;
                }
                side = (side - dir * Vector3.Dot(side, dir)).normalized;
                Vector3 over = Vector3.Cross(dir, side);
                float t = (float)i / (n - 1), r = radius(t);
                Color c = colour == null ? Shade(1) : colour(t);
                rings[i] = Pos.Count; if (i > 0) gone += (path[i] - path[i - 1]).magnitude * step;
                for (int s = 0; s < sides; s++)
                {
                    float a = Mathf.PI * 2 * s / sides;
                    Vector3 o = side * Mathf.Cos(a) + over * (Mathf.Sin(a) * flat);
                    Vector3 no = side * (Mathf.Cos(a) * flat) + over * Mathf.Sin(a);
                    float shade = colour == null ? 1 + 0.10f * Mathf.Sin(a) : 1;
                    On(new Vector3(Mathf.Cos(a) * r * step, gone, Mathf.Sin(a) * r * flat * step), new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)));
                    Vert(path[i] + o * r, no, P.Mul(c, shade), new Vector2((float)s / sides, t));
                }
                Off();
                if (i > 0) for (int s = 0; s < sides; s++) { int s2 = (s + 1) % sides; Quad(rings[i - 1] + s, rings[i - 1] + s2, rings[i] + s2, rings[i] + s); }
            }
            if (!caps) return;
            for (int e = 0; e < 2; e++)
            {
                int i = e == 0 ? 0 : n - 1;
                Vector3 dir = (e == 0 ? path[0] - path[1] : path[n - 1] - path[n - 2]).normalized;
                float r = radius(e);
                if (r < 1e-5f) continue;
                int tip = Vert(path[i] + dir * r * 0.55f * Mathf.Min(1, flat * 1.5f), dir, colour == null ? Shade(1) : colour(e), new Vector2(0.5f, e));
                for (int s = 0; s < sides; s++) { int s2 = (s + 1) % sides; if (e == 0) Tri(tip, rings[i] + s2, rings[i] + s); else Tri(tip, rings[i] + s, rings[i] + s2); }
            }
        }

        /// A round curve through all points, "per" pieces between two of them.
        public static Vector3[] Smooth(Vector3[] p, int per)
        {
            var to = new Vector3[(p.Length - 1) * per + 1];
            for (int i = 0; i < to.Length; i++)
            {
                int a = Mathf.Min(p.Length - 2, i / per); float t = (float)i / per - a; Vector3 b = p[Mathf.Max(0, a - 1)], c = p[a], d = p[a + 1], e = p[Mathf.Min(p.Length - 1, a + 2)];
                to[i] = (c * 2 + (d - b) * t + (b * 2 - c * 5 + d * 4 - e) * (t * t) + (c * 3 - b - d * 3 + e) * (t * t * t)) * 0.5f;
            }
            return to;
        }

        public void Tube(float radius, int sides, params Vector3[] path) => Tube(path, t => radius, sides);
        public void Tube(float r0, float r1, int sides, params Vector3[] path) => Tube(path, t => Num.Lerp(r0, r1, t), sides);

        /// Grid of points f(u, v), u to the right, v up when seen from the front.
        public void Sheet(int nu, int nv, Func<float, float, Vector3> f, bool twoSided = true, Func<float, float, Color> colour = null)
        {
            var p = new Vector3[(nu + 1) * (nv + 1)]; Piece();
            var no = new Vector3[p.Length];
            for (int j = 0; j <= nv; j++) for (int i = 0; i <= nu; i++) p[j * (nu + 1) + i] = f((float)i / nu, (float)j / nv);
            void Add(int a, int b, int c) { Vector3 n = Vector3.Cross(p[b] - p[a], p[c] - p[a]); no[a] += n; no[b] += n; no[c] += n; }
            for (int j = 0; j < nv; j++)
                for (int i = 0; i < nu; i++) { int a = j * (nu + 1) + i, b = a + nu + 1; Add(a, b, b + 1); Add(a, b + 1, a + 1); }
            // How wide and high the cloth is, measured along itself.
            float wide = 0, high = 0; for (int j = 0; j <= nv; j++) for (int i = 0; i < nu; i++) wide += Vector3.Scale(p[j * (nu + 1) + i + 1] - p[j * (nu + 1) + i], size).magnitude; wide /= nv + 1;
            for (int i = 0; i <= nu; i++) for (int j = 0; j < nv; j++) high += Vector3.Scale(p[(j + 1) * (nu + 1) + i] - p[j * (nu + 1) + i], size).magnitude; high /= nu + 1;
            for (int side = 0; side < (twoSided ? 2 : 1); side++)
            {
                int first = Pos.Count;
                for (int j = 0; j <= nv; j++)
                    for (int i = 0; i <= nu; i++)
                    {
                        int q = j * (nu + 1) + i; float u = (float)i / nu, v = (float)j / nv;
                        Color c = colour == null ? Shade(v) : colour(u, v);
                        On(new Vector3(u * wide, v * high, side * 0.37f), Vector3.forward);
                        Vert(p[q], side == 0 ? no[q] : -no[q], side == 0 ? c : P.Mul(c, 0.72f), new Vector2(u, v));
                    }
                Off();
                for (int j = 0; j < nv; j++)
                    for (int i = 0; i < nu; i++)
                    {
                        int a = first + j * (nu + 1) + i, b = a + nu + 1;
                        if (side == 0) Quad(a, b, b + 1, a + 1); else Quad(a, a + 1, b + 1, b);
                    }
            }
        }

        static readonly Vector3[] IcoP = MakeIco();
        static readonly int[] IcoT = { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8, 3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
        static Vector3[] MakeIco()
        {
            float t = (1 + Mathf.Sqrt(5)) / 2;
            var p = new[] { V(-1, t, 0), V(1, t, 0), V(-1, -t, 0), V(1, -t, 0), V(0, -1, t), V(0, 1, t), V(0, -1, -t), V(0, 1, -t), V(t, 0, -1), V(t, 0, 1), V(-t, 0, -1), V(-t, 0, 1) };
            for (int i = 0; i < p.Length; i++) p[i] = p[i].normalized;
            return p;
            static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        }

        /// Lump: a ball with bumps. detail 0 = 20, 1 = 80, 2 = 320 triangles. flat = every face is plain (rocks).
        public void Lump(Vector3 centre, Vector3 radius, int detail, float bumps, int seed, bool flat = false, float frequency = 1.6f, float flatBottom = 1)
        {
            Piece();
            var p = new List<Vector3>(IcoP);
            var t = new List<int>(IcoT);
            for (int d = 0; d < detail; d++)
            {
                var halves = new Dictionary<long, int>();
                var t2 = new List<int>(t.Count * 4);
                int Half(int a, int b)
                {
                    long key = a < b ? ((long)a << 32) + b : ((long)b << 32) + a;
                    if (halves.TryGetValue(key, out int i)) return i;
                    p.Add(((p[a] + p[b]) * 0.5f).normalized); halves[key] = p.Count - 1;
                    return p.Count - 1;
                }
                for (int i = 0; i < t.Count; i += 3)
                {
                    int a = t[i], b = t[i + 1], c = t[i + 2], ab = Half(a, b), bc = Half(b, c), ca = Half(c, a);
                    t2.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                t = t2;
            }
            Vector3 off = new Vector3(seed * 7.13f, seed * 3.77f, seed * 5.31f);
            for (int i = 0; i < p.Count; i++)
            {
                Vector3 q = p[i] * (1 + bumps * Num.Noise(p[i] * frequency + off));
                if (q.y < -flatBottom) q.y = -flatBottom;
                p[i] = q;
            }
            var n = new Vector3[p.Count];
            for (int i = 0; i < t.Count; i += 3)
            {
                Vector3 x = Vector3.Cross(p[t[i + 1]] - p[t[i]], p[t[i + 2]] - p[t[i]]);
                n[t[i]] += x; n[t[i + 1]] += x; n[t[i + 2]] += x;
            }
            // Which way round? The points were made for a right-handed picture; check once.
            bool turn = Vector3.Dot(n[0], p[0]) < 0;
            using (At(centre, Quaternion.identity, radius))
            {
                if (!flat)
                {
                    int first = Pos.Count;
                    for (int i = 0; i < p.Count; i++) Vert(p[i], turn ? -n[i] : n[i], Shade(p[i].y * 0.5f + 0.5f));
                    for (int i = 0; i < t.Count; i += 3) if (turn) Tri(first + t[i], first + t[i + 2], first + t[i + 1]); else Tri(first + t[i], first + t[i + 1], first + t[i + 2]);
                    return;
                }
                for (int i = 0; i < t.Count; i += 3)
                {
                    int ia = t[i], ib = turn ? t[i + 2] : t[i + 1], ic = turn ? t[i + 1] : t[i + 2];
                    Vector3 fn = Vector3.Cross(p[ib] - p[ia], p[ic] - p[ia]).normalized;
                    float vary = 0.94f + 0.12f * Num.Hash(i, seed);
                    int a = Vert(p[ia], Vector3.Lerp(fn, p[ia].normalized, 0.25f), P.Mul(Shade(p[ia].y * 0.5f + 0.5f), vary));
                    int b = Vert(p[ib], Vector3.Lerp(fn, p[ib].normalized, 0.25f), P.Mul(Shade(p[ib].y * 0.5f + 0.5f), vary));
                    int c = Vert(p[ic], Vector3.Lerp(fn, p[ic].normalized, 0.25f), P.Mul(Shade(p[ic].y * 0.5f + 0.5f), vary));
                    Tri(a, b, c);
                }
            }
        }

        /// Flat outline in X and Y with a thickness in Z and cut edges. The outline may have hollows; points in either direction.
        public void Plate(Vector2[] outline, float thick, float bevel = 0, Func<Vector2, Color> colour = null)
        {
            Piece();
            var o = (Vector2[])outline.Clone();
            float area = 0;
            for (int i = 0; i < o.Length; i++) { Vector2 a = o[i], b = o[(i + 1) % o.Length]; area += a.x * b.y - b.x * a.y; }
            if (area > 0) Array.Reverse(o);                 // now clockwise = seen from the front, which is -Z
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var q in o) { lo = Mathf.Min(lo, q.y); hi = Mathf.Max(hi, q.y); }
            int n = o.Length;
            var outN = new Vector2[n]; var inner = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 a = (o[i] - o[(i + n - 1) % n]).normalized, b = (o[(i + 1) % n] - o[i]).normalized;
                Vector2 na = new Vector2(-a.y, a.x), nb = new Vector2(-b.y, b.x);
                Vector2 s = na + nb; s = s.sqrMagnitude < 0.05f ? na : s / Mathf.Max(0.3f, Vector2.Dot(s, na));
                outN[i] = (na + nb).normalized; inner[i] = o[i] - s * bevel;
            }
            Color C(Vector2 q) => colour != null ? colour(q) : Shade(hi > lo ? (q.y - lo) / (hi - lo) : 1);
            var tri = Ears(inner);
            float h = thick * 0.5f;
            for (int face = 0; face < 2; face++)
            {
                float z = face == 0 ? -h : h;
                int first = Pos.Count;
                for (int i = 0; i < n; i++) Vert(new Vector3(inner[i].x, inner[i].y, z), new Vector3(0, 0, z < 0 ? -1 : 1), C(o[i]));
                for (int i = 0; i < tri.Count; i += 3)
                    if (face == 0) Tri(first + tri[i], first + tri[i + 1], first + tri[i + 2]); else Tri(first + tri[i], first + tri[i + 2], first + tri[i + 1]);
                if (bevel <= 0) continue;
                int rim = Pos.Count;
                float zr = face == 0 ? -Mathf.Max(0, h - bevel) : Mathf.Max(0, h - bevel);
                for (int i = 0; i < n; i++) Vert(new Vector3(o[i].x, o[i].y, zr), new Vector3(outN[i].x, outN[i].y, 0), C(o[i]));
                for (int i = 0; i < n; i++) { int j = (i + 1) % n; if (face == 0) Quad(first + i, rim + i, rim + j, first + j); else Quad(first + i, first + j, rim + j, rim + i); }
            }
            if (thick <= bevel * 2 + 1e-6f && bevel > 0) return;
            float zs = bevel > 0 ? h - bevel : h;
            int a0 = Pos.Count;
            for (int i = 0; i < n; i++) { Vert(new Vector3(o[i].x, o[i].y, -zs), outN[i], C(o[i])); Vert(new Vector3(o[i].x, o[i].y, zs), outN[i], C(o[i])); }
            for (int i = 0; i < n; i++) { int j = (i + 1) % n; Quad(a0 + i * 2, a0 + i * 2 + 1, a0 + j * 2 + 1, a0 + j * 2); }
        }

        public static Vector2[] Pts(params float[] xy)
        {
            var p = new Vector2[xy.Length / 2];
            for (int i = 0; i < p.Length; i++) p[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
            return p;
        }

        // Cuts a clockwise outline into triangles, one corner after the other.
        static List<int> Ears(Vector2[] p)
        {
            var left = new List<int>(); for (int i = 0; i < p.Length; i++) left.Add(i);
            var t = new List<int>();
            float Cross(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            int guard = 0;
            while (left.Count > 3 && guard++ < 2000)
            {
                bool cut = false;
                for (int i = 0; i < left.Count && !cut; i++)
                {
                    int a = left[(i + left.Count - 1) % left.Count], b = left[i], c = left[(i + 1) % left.Count];
                    if (Cross(p[a], p[b], p[c]) >= 0) continue;
                    bool free = true;
                    foreach (int q in left)
                        if (q != a && q != b && q != c && Cross(p[a], p[b], p[q]) <= 0 && Cross(p[b], p[c], p[q]) <= 0 && Cross(p[c], p[a], p[q]) <= 0) { free = false; break; }
                    if (!free) continue;
                    t.Add(a); t.Add(b); t.Add(c); left.RemoveAt(i); cut = true;
                }
                if (!cut) left.RemoveAt(0);
            }
            if (left.Count == 3) t.AddRange(left);
            return t;
        }

        // ---- clay: one smooth skin round a distance function ----

        /// f = distance to the surface, below 0 inside. xs, ys, zs = the grid lines: closer lines give finer parts.
        /// flat: every triangle gets its own plain colour and normal, like cut stone.
        public void Clay(Func<Vector3, float> f, float[] xs, float[] ys, float[] zs, Func<Vector3, Vector3, Color> colour = null, bool flat = false)
        {
            Piece();
            int nx = xs.Length, ny = ys.Length, nz = zs.Length;
            var d = new float[nx * ny * nz]; var cellPoint = new int[d.Length];
            int I(int x, int y, int z) => x + nx * (y + ny * z);
            for (int z = 0; z < nz; z++) for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) d[I(x, y, z)] = f(new Vector3(xs[x], ys[y], zs[z]));
            var pts = new List<Vector3>();
            for (int z = 0; z < nz - 1; z++) for (int y = 0; y < ny - 1; y++) for (int x = 0; x < nx - 1; x++)
            {
                Vector3 sum = default; int n = 0;
                void Cut(int x0, int y0, int z0, int x1, int y1, int z1)
                {
                    float a = d[I(x0, y0, z0)], b = d[I(x1, y1, z1)];
                    if (a < 0 == b < 0) return;
                    float t = a / (a - b);
                    sum += Vector3.LerpUnclamped(new Vector3(xs[x0], ys[y0], zs[z0]), new Vector3(xs[x1], ys[y1], zs[z1]), t); n++;
                }
                for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++) { Cut(x, y + i, z + j, x + 1, y + i, z + j); Cut(x + i, y, z + j, x + i, y + 1, z + j); Cut(x + i, y + j, z, x + i, y + j, z + 1); }
                if (n == 0) { cellPoint[I(x, y, z)] = -1; continue; }
                cellPoint[I(x, y, z)] = pts.Count; pts.Add(sum / n);
            }
            var nor = new Vector3[pts.Count];
            for (int i = 0; i < nor.Length; i++)
            {
                const float e = 0.0008f; Vector3 p = pts[i], g = default;
                for (int step = 0; step < 2; step++)
                {
                    g = new Vector3(f(p + Vector3.right * e) - f(p - Vector3.right * e), f(p + Vector3.up * e) - f(p - Vector3.up * e), f(p + Vector3.forward * e) - f(p - Vector3.forward * e)) / (2 * e);
                    float len = g.magnitude; if (len < 0.05f) break;
                    if (step == 0 && !flat) { Vector3 way = g * (-f(p) / (len * len)); p += Vector3.ClampMagnitude(way, 0.004f); }
                }
                pts[i] = p; nor[i] = g.normalized;
            }
            var quads = new List<int>();
            for (int z = 1; z < nz - 1; z++) for (int y = 1; y < ny - 1; y++) for (int x = 1; x < nx - 1; x++)
            {
                float a = d[I(x, y, z)];
                void Face(float b, int p, int q, int r, int s) { if (a < 0 == b < 0) return; if (a < 0) { quads.Add(p); quads.Add(q); quads.Add(r); quads.Add(s); } else { quads.Add(p); quads.Add(s); quads.Add(r); quads.Add(q); } }
                Face(d[I(x + 1, y, z)], cellPoint[I(x, y - 1, z - 1)], cellPoint[I(x, y, z - 1)], cellPoint[I(x, y, z)], cellPoint[I(x, y - 1, z)]);
                Face(d[I(x, y + 1, z)], cellPoint[I(x - 1, y, z - 1)], cellPoint[I(x - 1, y, z)], cellPoint[I(x, y, z)], cellPoint[I(x, y, z - 1)]);
                Face(d[I(x, y, z + 1)], cellPoint[I(x - 1, y - 1, z)], cellPoint[I(x, y - 1, z)], cellPoint[I(x, y, z)], cellPoint[I(x - 1, y, z)]);
            }
            Color C(Vector3 p, Vector3 n) => colour == null ? Paint : colour(p, n);
            if (!flat)
            {
                int first = Pos.Count;
                for (int i = 0; i < pts.Count; i++) Vert(pts[i], nor[i], C(pts[i], nor[i]));
                for (int i = 0; i < quads.Count; i += 4) { int a = quads[i], b = quads[i + 1], c = quads[i + 2], e = quads[i + 3]; if ((pts[a] - pts[c]).sqrMagnitude < (pts[b] - pts[e]).sqrMagnitude) { Tri(first + a, first + b, first + c); Tri(first + a, first + c, first + e); } else { Tri(first + a, first + b, first + e); Tri(first + b, first + c, first + e); } }
                return;
            }
            for (int i = 0; i < quads.Count; i += 4)
            {
                Vector3 a = pts[quads[i]], b = pts[quads[i + 1]], c = pts[quads[i + 2]], e = pts[quads[i + 3]], m2 = (a + b + c + e) * 0.25f, n = Vector3.Cross(c - a, e - b).normalized;
                if (Vector3.Dot(n, nor[quads[i]] + nor[quads[i + 2]]) < 0) n = -n;
                Color k = P.Mul(C(m2, n), 0.93f + 0.14f * Num.Hash((int)(m2.x * 9000), (int)(m2.y * 9000), (int)(m2.z * 9000)));
                int v = Vert(a, n, k); Vert(b, n, k); Vert(c, n, k); Vert(e, n, k); Quad(v, v + 1, v + 2, v + 3);
            }
        }

        /// Grid lines from a to b with this distance.
        public static float[] Lines(float a, float b, float step) { int n = Mathf.Max(2, Mathf.CeilToInt((b - a) / step) + 1); var l = new float[n]; for (int i = 0; i < n; i++) l[i] = Num.Lerp(a, b, (float)i / (n - 1)); return l; }
        /// Grid lines whose distance changes from place to place.
        public static float[] Lines(float a, float b, Func<float, float> step) { var l = new List<float>(); for (float x = a; x < b; x += step(x)) l.Add(x); l.Add(b); return l.ToArray(); }

        /// The other side of the body: left and right change places.
        public Kit MirrorX()
        {
            for (int i = 0; i < Pos.Count; i++) { Vector3 p = Pos[i], n = Nor[i]; Pos[i] = new Vector3(-p.x, p.y, p.z); Nor[i] = new Vector3(-n.x, n.y, n.z); }
            for (int i = 0; i < Tex.Count; i++) { Vector4 q = Tex[i]; Tex[i] = new Vector4(-q.x, q.y, q.z, q.w); Vector3 n = TexN[i]; TexN[i] = new Vector3(-n.x, n.y, n.z); }
            foreach (var t in Tris) for (int i = 0; i < t.Count; i += 3) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
            return this;
        }

        // ---- painting of the finished model ----

        /// Darkens corners and places where parts touch, like painted shade. ground = the floor at y = 0 also makes shade.
        public void Darken(float strength = 1, bool ground = true, int cells = 36, float least = 0.42f)
        {
            if (Pos.Count == 0 || Tris[0].Count == 0) return;
            Vector3 lo = Vector3.one * 1e9f, hi = Vector3.one * -1e9f;
            foreach (int i in Tris[0]) { lo = Vector3.Min(lo, Pos[i]); hi = Vector3.Max(hi, Pos[i]); }
            float cell = Mathf.Max((hi - lo).x, Mathf.Max((hi - lo).y, (hi - lo).z)) / cells;
            if (cell <= 0) return;
            lo -= Vector3.one * cell * 1.01f; hi += Vector3.one * cell * 1.01f;
            int nx = (int)((hi.x - lo.x) / cell) + 1, ny = (int)((hi.y - lo.y) / cell) + 1, nz = (int)((hi.z - lo.z) / cell) + 1;
            var full = new bool[nx * ny * nz];
            var tr = Tris[0];
            for (int i = 0; i < tr.Count; i += 3)
            {
                Vector3 a = Pos[tr[i]], ab = Pos[tr[i + 1]] - a, ac = Pos[tr[i + 2]] - a;
                int n = 1 + (int)(Mathf.Max(ab.magnitude, Mathf.Max(ac.magnitude, (ab - ac).magnitude)) / (cell * 0.7f));
                for (int u = 0; u <= n; u++)
                    for (int v = 0; v <= n - u; v++)
                    {
                        Vector3 q = (a + ab * ((float)u / n) + ac * ((float)v / n) - lo) / cell;
                        full[((int)q.x) + nx * ((int)q.y + ny * (int)q.z)] = true;
                    }
            }
            bool Hit(Vector3 w)
            {
                if (ground && w.y < 0) return true;
                Vector3 q = (w - lo) / cell;
                if (q.x < 0 || q.y < 0 || q.z < 0) return false;
                int x = (int)q.x, y = (int)q.y, z = (int)q.z;
                return x < nx && y < ny && z < nz && full[x + nx * (y + ny * z)];
            }
            var used = new bool[Pos.Count];
            foreach (int i in tr) used[i] = true;
            for (int i = 0; i < Pos.Count; i++)
            {
                if (!used[i] || Col[i].a < 0.5f) continue;
                Vector3 n = Nor[i], s = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized, r = Vector3.Cross(n, s);
                Vector3 from = Pos[i] + n * cell * 1.7f;
                float shut = 0;
                for (int d = 0; d < 9; d++)
                {
                    Vector3 dir = n;
                    if (d > 0) { float a = d * Mathf.PI / 4; dir = (n * 0.75f + s * Mathf.Cos(a) + r * Mathf.Sin(a)).normalized; }
                    for (int k = 0; k < 6; k++)
                        if (Hit(from + dir * (cell * (0.4f + k * 1.3f)))) { shut += 1 - k / 7f; break; }
                }
                float open = 1 - Mathf.Clamp01(shut / 9f * 1.15f) * strength;
                open = least + (1 - least) * open;
                Color c = Col[i];
                Col[i] = new Color(c.r * Num.Lerp(open * open * 0.95f, 1, open), c.g * Num.Lerp(open * open * 0.88f, 1, open), c.b * Num.Lerp(open * open, 1, open), c.a);
            }
        }
    }
}

/// Distance functions for Kit.Clay.
namespace CM.Art
{
    internal static class Sdf
    {
        public static float Ball(Vector3 p, Vector3 c, float r) => (p - c).magnitude - r;
        public static float Egg(Vector3 p, Vector3 c, Vector3 r)
        {
            p -= c;
            float a = new Vector3(p.x / r.x, p.y / r.y, p.z / r.z).magnitude, b = new Vector3(p.x / (r.x * r.x), p.y / (r.y * r.y), p.z / (r.z * r.z)).magnitude;
            return b < 1e-6f ? -Mathf.Min(r.x, Mathf.Min(r.y, r.z)) : a * (a - 1) / b;
        }
        /// Round rod from a to b whose thickness changes from ra to rb.
        public static float Rod(Vector3 p, Vector3 a, Vector3 b, float ra, float rb)
        {
            Vector3 d = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, d) / d.sqrMagnitude);
            return (p - a - d * t).magnitude - Num.Lerp(ra, rb, t);
        }
        /// Box with round edges, in the space of a turned place.
        public static float Box(Vector3 p, Vector3 c, Quaternion turn, Vector3 half, float round)
        {
            p = Quaternion.Inverse(turn) * (p - c);
            Vector3 q = new Vector3(Mathf.Abs(p.x) - half.x + round, Mathf.Abs(p.y) - half.y + round, Mathf.Abs(p.z) - half.z + round);
            return Vector3.Max(q, Vector3.zero).magnitude + Mathf.Min(0, Mathf.Max(q.x, Mathf.Max(q.y, q.z))) - round;
        }
        /// Union with a soft edge of size k.
        public static float Join(float a, float b, float k) { float h = Mathf.Max(0, k - Mathf.Abs(a - b)) / k; return Mathf.Min(a, b) - h * h * k * 0.25f; }
        /// b is cut out of a.
        public static float Cut(float a, float b, float k) => -Join(-a, b, k);
    }
}
