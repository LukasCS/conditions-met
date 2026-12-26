using System.Collections.Generic;
using UnityEngine;

namespace CM.Story
{
    /// Small meshes that belong only to the story: rings, letters of light, banners of the races, the compass.
    /// Colours are linear (Look.Lin). Models with an id come from CM.Art.
    internal sealed class Shape
    {
        readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Color> colours = new List<Color>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> triangles = new List<int>();
        public Matrix4x4 At = Matrix4x4.identity;

        int Point(Vector3 p, Vector3 n, Color c, Vector2 uv = default)
        {
            points.Add(At.MultiplyPoint3x4(p));
            normals.Add(At.MultiplyVector(n).normalized);
            colours.Add(c);
            uvs.Add(uv);
            return points.Count - 1;
        }

        public Shape Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color low, Color high)
        {
            Vector3 n = Vector3.Cross(b - a, d - a).normalized;
            int i = Point(a, n, low, new Vector2(0, 0));
            Point(b, n, high, new Vector2(0, 1));
            Point(c, n, high, new Vector2(1, 1));
            Point(d, n, low, new Vector2(1, 0));
            triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            return this;
        }

        /// Upright picture in the XY plane, front to -Z, uv 0..1.
        public Shape Panel(float width, float height, Color low, Color high) => Panel(width, height, low, high, Vector3.zero);
        public Shape Panel(float width, float height, Color low, Color high, Vector3 middle)
        {
            float x = width / 2, y = height / 2;
            return Quad(middle + new Vector3(-x, -y), middle + new Vector3(-x, y), middle + new Vector3(x, y), middle + new Vector3(x, -y), low, high);
        }

        /// Box with cut edges, a little darker at the bottom.
        public Shape Box(Vector3 middle, Vector3 size, Color colour, float cut = 0.01f)
        {
            Vector3 h = size / 2;
            cut = Mathf.Min(cut, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.8f);
            for (int axis = 0; axis < 3; axis++)
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector3 n = Vector3.zero, u = Vector3.zero, v = Vector3.zero;
                    n[axis] = sign; u[(axis + 1) % 3] = 1; v[(axis + 2) % 3] = 1;
                    float du = h[(axis + 1) % 3] - cut, dv = h[(axis + 2) % 3] - cut;
                    Vector3 m = middle + n * h[axis];
                    Face(m - u * du - v * dv, m + u * du - v * dv, m + u * du + v * dv, m - u * du + v * dv, n, colour, middle.y - h.y, size.y);
                    // the cut edges towards the next axis
                    for (int s2 = -1; s2 <= 1; s2 += 2)
                    {
                        Vector3 m2 = middle + u * s2 * h[(axis + 1) % 3];
                        Vector3 a = m + u * s2 * du - v * dv, b = m + u * s2 * du + v * dv;
                        Vector3 c = m2 + n * (h[axis] - cut) + v * dv, d = m2 + n * (h[axis] - cut) - v * dv;
                        Face(a, b, c, d, (n + u * s2).normalized, colour * 1.15f, middle.y - h.y, size.y);
                    }
                }
            return this;
        }

        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Color colour, float bottom, float height)
        {
            Color Shade(Vector3 p) { var k = colour * Mathf.Lerp(0.62f, 1f, (p.y - bottom) / Mathf.Max(height, 1e-4f)); k.a = colour.a; return k; }
            int i = Point(a, n, Shade(a));
            Point(b, n, Shade(b)); Point(c, n, Shade(c)); Point(d, n, Shade(d));
            bool turned = Vector3.Dot(Vector3.Cross(b - a, c - a), n) < 0;
            triangles.AddRange(turned ? new[] { i, i + 2, i + 1, i, i + 3, i + 2 } : new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }

        /// Round stick from a to b.
        public Shape Rod(Vector3 a, Vector3 b, float radiusA, float radiusB, Color colour, int sides = 12)
        {
            Vector3 along = (b - a).normalized;
            Quaternion q = Quaternion.FromToRotation(Vector3.up, along);
            int first = points.Count;
            for (int s = 0; s <= sides; s++)
            {
                float w = s * Mathf.PI * 2 / sides;
                Vector3 n = q * new Vector3(Mathf.Cos(w), 0, Mathf.Sin(w));
                Point(a + n * radiusA, n, colour * 0.75f); Point(b + n * radiusB, n, colour);
            }
            for (int s = 0; s < sides; s++) { int i = first + s * 2; triangles.AddRange(new[] { i, i + 1, i + 3, i, i + 3, i + 2 }); }
            if (radiusA > 0) Cap(a, -along, radiusA, q, colour * 0.75f, sides);
            if (radiusB > 0) Cap(b, along, radiusB, q, colour, sides);
            return this;
        }

        void Cap(Vector3 middle, Vector3 n, float radius, Quaternion q, Color colour, int sides)
        {
            int m = Point(middle, n, colour);
            for (int s = 0; s <= sides; s++) { float w = s * Mathf.PI * 2 / sides; Point(middle + q * new Vector3(Mathf.Cos(w), 0, Mathf.Sin(w)) * radius, n, colour); }
            bool up = Vector3.Dot(q * Vector3.up, n) > 0;
            for (int s = 1; s <= sides; s++) triangles.AddRange(up ? new[] { m, m + s + 1, m + s } : new[] { m, m + s, m + s + 1 });
        }

        /// Round tube in the XZ plane.
        public Shape Ring(Vector3 middle, float radius, float thick, Color colour, int around = 40, int sides = 8)
        {
            int first = points.Count;
            for (int a = 0; a <= around; a++)
            {
                float w = a * Mathf.PI * 2 / around;
                Vector3 outward = new Vector3(Mathf.Cos(w), 0, Mathf.Sin(w));
                for (int s = 0; s <= sides; s++)
                {
                    float e = s * Mathf.PI * 2 / sides;
                    Vector3 n = outward * Mathf.Cos(e) + Vector3.up * Mathf.Sin(e);
                    Point(middle + outward * radius + n * thick, n, colour);
                }
            }
            for (int a = 0; a < around; a++)
                for (int s = 0; s < sides; s++)
                {
                    int i = first + a * (sides + 1) + s, j = i + sides + 1;
                    triangles.AddRange(new[] { i, i + 1, j + 1, i, j + 1, j });
                }
            return this;
        }

        /// Flat ring or part of one in the XY plane, bright in the middle of the band. For CM/Glow.
        public Shape Arc(float radius, float width, float amount, Color colour, int around = 64)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(around * Mathf.Clamp01(amount))), first = points.Count;
            Color edge = colour; edge.a = 0;
            for (int a = 0; a <= steps; a++)
            {
                float w = Mathf.PI / 2 - Mathf.PI * 2 * Mathf.Clamp01(amount) * a / steps;
                Vector3 d = new Vector3(Mathf.Cos(w), Mathf.Sin(w));
                Point(d * (radius - width), Vector3.back, edge); Point(d * radius, Vector3.back, colour); Point(d * (radius + width), Vector3.back, edge);
            }
            for (int a = 0; a < steps; a++)
                for (int s = 0; s < 2; s++) { int i = first + a * 3 + s; triangles.AddRange(new[] { i, i + 1, i + 4, i, i + 4, i + 3 }); }
            return this;
        }

        /// A strip on the ground through these points, bright in the middle. For CM/Glow.
        public Shape Ribbon(IReadOnlyList<Vector3> way, float width, Color colour)
        {
            Color edge = colour; edge.a = 0;
            int first = points.Count;
            for (int i = 0; i < way.Count; i++)
            {
                Vector3 along = Look.Flat(way[Mathf.Min(i + 1, way.Count - 1)] - way[Mathf.Max(i - 1, 0)]);
                Vector3 side = Vector3.Cross(Vector3.up, along) * width / 2;
                Point(way[i] - side, Vector3.up, edge); Point(way[i], Vector3.up, colour); Point(way[i] + side, Vector3.up, edge);
            }
            for (int i = 0; i + 1 < way.Count; i++)
                for (int s = 0; s < 2; s++) { int k = first + i * 3 + s; triangles.AddRange(new[] { k, k + 3, k + 4, k, k + 4, k + 1 }); }
            return this;
        }

        /// Ball, used from inside by the veil.
        public Shape Ball(float radius, Color colour, int around = 32, int high = 16)
        {
            int first = points.Count;
            for (int y = 0; y <= high; y++)
                for (int x = 0; x <= around; x++)
                {
                    float a = x * Mathf.PI * 2 / around, b = Mathf.PI * y / high;
                    Vector3 n = new Vector3(Mathf.Cos(a) * Mathf.Sin(b), Mathf.Cos(b), Mathf.Sin(a) * Mathf.Sin(b));
                    Point(n * radius, n, colour);
                }
            for (int y = 0; y < high; y++)
                for (int x = 0; x < around; x++) { int i = first + y * (around + 1) + x, j = i + around + 1; triangles.AddRange(new[] { i, i + 1, j + 1, i, j + 1, j }); }
            return this;
        }

        static readonly List<Vector4> noBend = new List<Vector4>();

        /// The shaders of CM.Art read shine, group, grain and "moves in the wind" from channel 3. A mesh without that channel moves
        /// in the wind like a tree top, because a missing channel counts as 0, 0, 0, 1. So every mesh gets zeros. For one mesh at a time.
        public static List<Vector4> NoBend(int count)
        {
            while (noBend.Count < count) noBend.Add(Vector4.zero);
            if (noBend.Count > count) noBend.RemoveRange(count, noBend.Count - count);
            return noBend;
        }

        public Mesh Build(string name = "Story")
        {
            var mesh = new Mesh { name = name, indexFormat = points.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetColors(colours); mesh.SetUVs(0, uvs); mesh.SetUVs(3, NoBend(points.Count)); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public GameObject Make(string name, Transform parent, Material material, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = Build(name);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            if (!shadows) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
            return go;
        }
    }

    /// A ring of light that fills, for "hold to take" and "hold to skip".
    internal sealed class FillRing
    {
        readonly GameObject go;
        readonly MeshFilter filter;
        readonly float radius;
        readonly Color colour;
        float shown = -1;

        public FillRing(Transform parent, float radius, Color colour)
        {
            this.radius = radius; this.colour = colour;
            go = new Shape().Make("Ring", parent, Look.GlowOver, false);
            filter = go.GetComponent<MeshFilter>();
        }

        public Transform Transform => go.transform;

        public void Set(float amount)
        {
            amount = Mathf.Clamp01(amount);
            if (Mathf.Abs(amount - shown) < 0.004f && (amount > 0) == (shown > 0)) return;
            shown = amount;
            go.SetActive(amount > 0);
            if (amount <= 0) return;
            Look.Kill(filter.sharedMesh);
            Color faint = colour; faint.a = 0.18f;
            filter.sharedMesh = new Shape().Arc(radius, radius * 0.1f, 1, faint).Arc(radius, radius * 0.16f, amount, colour).Build("Ring");
        }
    }
}
