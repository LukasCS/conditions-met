// The banners that only the battle needs: meeting place of new units, groups seen from the sky. Everything else comes from IArt.
// Vertex colours are linear numbers, as ArtGuide.cs says.
using System.Collections.Generic;
using CM.Contracts;
using UnityEngine;

namespace CM.Battle
{
    internal sealed class Kit
    {
        static Material painted;
        static readonly Dictionary<string, Mesh> Made = new Dictionary<string, Mesh>();
        readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<int> triangles = new List<int>();

        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, float shadeLow, float shadeHigh, float low, float high)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            int i = points.Count;
            foreach (Vector3 p in new[] { a, b, c, d })
            {
                points.Add(p); normals.Add(n);
                float k = Mathf.Lerp(shadeLow, shadeHigh, Mathf.InverseLerp(low, high, p.y));
                colors.Add(new Color(color.r * k, color.g * k, color.b * k, 1));
            }
            triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }

        /// A tube with flat sides from a to b, thick rA and rB. Few sides on purpose, painted darker at the bottom.
        public Kit Tube(Vector3 a, Vector3 b, float rA, float rB, Color32 color, int sides = 7)
        {
            Color c = ((Color)color).linear;
            Vector3 up = (b - a).normalized, x = Vector3.Cross(up, Mathf.Abs(up.y) > 0.9f ? Vector3.right : Vector3.up).normalized, z = Vector3.Cross(x, up);
            float low = Mathf.Min(a.y, b.y) - 0.01f, high = Mathf.Max(a.y, b.y) + 0.01f;
            for (int i = 0; i < sides; i++)
            {
                float t0 = i * Mathf.PI * 2 / sides, t1 = (i + 1) * Mathf.PI * 2 / sides;
                Vector3 d0 = x * Mathf.Cos(t0) + z * Mathf.Sin(t0), d1 = x * Mathf.Cos(t1) + z * Mathf.Sin(t1);
                Face(a + d1 * rA, a + d0 * rA, b + d0 * rB, b + d1 * rB, c, 0.65f, 1.05f, low, high);
                Face(b, b + d1 * rB, b + d0 * rB, b, c, 1.1f, 1.1f, low, high);
                Face(a, a + d0 * rA, a + d1 * rA, a, c, 0.6f, 0.6f, low, high);
            }
            return this;
        }

        /// Cloth with two sides, wide in x, hanging in y, with a soft wave.
        public Kit Cloth(Vector3 corner, float width, float height, Color32 color, float wave = 0.12f, bool point = true)
        {
            const int Nx = 6, Ny = 3;
            Color c = ((Color)color).linear;
            Vector3 P(int i, int j)
            {
                float u = i / (float)Nx, v = j / (float)Ny;
                float cut = point ? height * 0.28f * (1 - Mathf.Abs(u * 2 - 1)) * v : 0;
                return corner + new Vector3(u * width, -v * height - cut, Mathf.Sin(u * 5.2f) * wave * width);
            }
            for (int j = 0; j < Ny; j++)
            for (int i = 0; i < Nx; i++)
            {
                Vector3 a = P(i, j + 1), b = P(i, j), d = P(i + 1, j), e = P(i + 1, j + 1);
                float k = 0.86f + 0.14f * Mathf.Cos(i / (float)Nx * 5.2f);
                Face(a, b, d, e, c * k, 1, 1, 0, 1);
                Face(e, d, b, a, c * (k * 0.85f), 1, 1, 0, 1);
            }
            return this;
        }

        Mesh Build(string name)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetColors(colors); mesh.SetTriangles(triangles, 0);
            // CM/Painted bends a mesh in the wind by TEXCOORD3.w metres; without the channel that would be a whole metre.
            mesh.SetUVs(3, new Vector4[points.Count]);
            mesh.RecalculateBounds();
            return mesh;
        }

        static GameObject Place(string name, Transform parent, System.Func<Kit> make)
        {
            if (!Made.TryGetValue(name, out Mesh mesh) || mesh == null) Made[name] = mesh = make().Build(name);
            if (painted == null) painted = new Material(Shader.Find(ShaderNames.Painted)) { hideFlags = HideFlags.DontSave };
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = painted;
            return go;
        }

        /// Pole and pointed cloth. Height 1. Used for the meeting place of new units and for the banners seen from the sky.
        public static GameObject Banner(Transform parent, Team3 side) => Place("Banner" + side, parent, () =>
        {
            Color32 cloth = side == Team3.Own ? Paint.Red : side == Team3.Rally ? Paint.Gold : side == Team3.Way ? Paint.Leaf : Paint.Enemy;
            return new Kit()
                .Tube(Vector3.zero, new Vector3(0, 1, 0), 0.025f, 0.02f, Paint.Wood, 6)
                .Tube(new Vector3(0, 1, 0), new Vector3(0, 1.07f, 0), 0.045f, 0.004f, Paint.Gold, 6)
                .Tube(new Vector3(-0.04f, 0.95f, 0), new Vector3(0.62f, 0.95f, 0), 0.016f, 0.012f, Paint.Wood, 6)
                .Cloth(new Vector3(0.02f, 0.94f, 0), 0.56f, 0.42f, cloth, 0.05f);
        });
    }

    internal enum Team3 { Own, Enemy, Rally, Way }
}
