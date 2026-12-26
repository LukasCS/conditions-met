// Collects triangles with painted corners and makes one mesh of them. Colours are linear numbers.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CM.World
{
    internal sealed class MeshBuilder
    {
        public readonly List<Vector3> Points = new List<Vector3>(), Normals = new List<Vector3>();
        public readonly List<Color> Colours = new List<Color>();
        public readonly List<Vector2> Uvs = new List<Vector2>();
        public readonly List<int> Triangles = new List<int>();

        public static Color Hex(int rgb) => new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, 1).linear;
        public static Color Times(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);

        public int Corner(Vector3 p, Vector3 n, Color c, Vector2 uv = default)
        {
            Points.Add(p); Normals.Add(n); Colours.Add(c); Uvs.Add(uv);
            return Points.Count - 1;
        }

        public void Triangle(int a, int b, int c) { Triangles.Add(a); Triangles.Add(b); Triangles.Add(c); }

        /// Flat four-cornered face. Corners clockwise when looked at from outside.
        public void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color low, Color high)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            int i = Corner(a, n, low); Corner(b, n, high); Corner(c, n, high); Corner(d, n, low);
            Triangle(i, i + 1, i + 2); Triangle(i, i + 2, i + 3);
        }

        /// Box between two heights with a turned ground plan. Without a bottom.
        public void Block(Vector3 middle, Vector3 right, Vector3 forward, float height, Color low, Color high)
        {
            if (Vector3.Cross(forward, right).y < 0) right = -right;       // else the faces would look inwards
            Vector3 up = Vector3.up * height;
            Vector3 a = middle - right - forward, b = middle - right + forward, c = middle + right + forward, d = middle + right - forward;
            Face(a, a + up, d + up, d, low, high); Face(d, d + up, c + up, c, low, high);
            Face(c, c + up, b + up, b, low, high); Face(b, b + up, a + up, a, low, high);
            Face(a + up, b + up, c + up, d + up, high, high);
        }

        /// A cone without a bottom, lit softly from the side.
        public void Cone(Vector3 foot, float radius, float height, int sides, Color low, Color high, float turn)
        {
            int top = Points.Count;
            for (int i = 0; i < sides; i++)
            {
                float a = turn + i * Mathf.PI * 2 / sides;
                var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Corner(foot + o * radius, (o + Vector3.up * 0.45f).normalized, low);
            }
            int tip = Corner(foot + Vector3.up * height, Vector3.up, high);
            for (int i = 0; i < sides; i++) Triangle(top + (i + 1) % sides, top + i, tip);
        }

        static Vector3[] ball12, ball42; static int[] tri20, tri80;

        /// A round lump: 20 triangles, or 80 when fine. Dark below, light above.
        public void Lump(Vector3 middle, Vector3 size, Color low, Color high, bool fine, float rough, int seed)
        {
            if (ball12 == null) MakeBalls();
            var points = fine ? ball42 : ball12;
            int first = Points.Count;
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 p = points[i];
                float k = 1 + rough * (Noise.Pick(seed, i) - 0.5f) * 2;
                Corner(middle + Vector3.Scale(p * k, size), new Vector3(p.x / size.x, p.y / size.y, p.z / size.z).normalized, Color.Lerp(low, high, p.y * 0.5f + 0.5f));
            }
            var tris = fine ? tri80 : tri20;
            for (int i = 0; i < tris.Length; i++) Triangles.Add(first + tris[i]);
        }

        static void MakeBalls()
        {
            float g = (1 + Mathf.Sqrt(5)) / 2;
            var p = new List<Vector3> { new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0), new Vector3(0, -1, g), new Vector3(0, 1, g),
                new Vector3(0, -1, -g), new Vector3(0, 1, -g), new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1) };
            for (int i = 0; i < 12; i++) p[i] = p[i].normalized;
            var t = new[] { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8, 3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
            for (int i = 0; i < t.Length; i += 3)       // clockwise seen from outside
                if (Vector3.Dot(Vector3.Cross(p[t[i + 1]] - p[t[i]], p[t[i + 2]] - p[t[i]]), p[t[i]]) < 0) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
            ball12 = p.ToArray(); tri20 = t;
            var middle = new Dictionary<int, int>(); var fine = new List<int>();
            int Mid(int a, int b)
            {
                int key = Mathf.Min(a, b) * 100 + Mathf.Max(a, b);
                if (!middle.TryGetValue(key, out int m)) { m = p.Count; p.Add(((p[a] + p[b]) / 2).normalized); middle[key] = m; }
                return m;
            }
            for (int i = 0; i < t.Length; i += 3)
            {
                int a = t[i], b = t[i + 1], c = t[i + 2], ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                fine.AddRange(new[] { a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca });
            }
            ball42 = p.ToArray(); tri80 = fine.ToArray();
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            if (Points.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(Points); mesh.SetNormals(Normals); mesh.SetColors(Colours); mesh.SetUVs(0, Uvs);
            mesh.SetTriangles(Triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    /// Everything that is made for one valley and must be freed with it.
    internal sealed class Store
    {
        readonly List<Object> made = new List<Object>();
        readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        public readonly Transform Root;

        public Store(Transform root) { Root = root; }
        public T Keep<T>(T thing) where T : Object { made.Add(thing); return thing; }

        /// One shared material for each shader and use.
        public Material Material(string shader, string use = "")
        {
            string key = shader + use;
            if (materials.TryGetValue(key, out var m)) return m;
            var s = Shader.Find(shader);
            if (s == null) s = Resources.Load<Shader>(shader.Replace("/", ""));
            m = Keep(new Material(s) { name = key, hideFlags = HideFlags.DontSave });
            materials[key] = m;
            return m;
        }

        public Transform Group(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(Root, false);
            return t;
        }

        public MeshRenderer Show(Mesh mesh, Material material, Transform parent, bool shadow)
        {
            Keep(mesh);
            var go = new GameObject(mesh.name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return r;
        }

        public static void Destroy(Object thing)
        {
            if (thing == null) return;
            if (Application.isPlaying) Object.Destroy(thing); else Object.DestroyImmediate(thing);
        }

        public void Free()
        {
            foreach (var o in made) Destroy(o);
            made.Clear(); materials.Clear();
        }
    }
}
