// Collects triangles with painted corners and makes one mesh of them. Colours are linear numbers.
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Unity.Mathematics;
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

        // For the shaders of this module (CM/Foliage, CM/Stone, CM/River): four numbers in uv and four in uv1 at every corner.
        public bool Rich, Precise;          // Precise: whole numbers of metres in uv, for water
        public Vector4 Pen, More;
        readonly List<Vector4> pens = new List<Vector4>(), mores = new List<Vector4>();

        /// Empty again, with the settings of another builder. The lists keep their room.
        public MeshBuilder Again(MeshBuilder like)
        {
            Points.Clear(); Normals.Clear(); Colours.Clear(); Uvs.Clear(); Triangles.Clear(); pens.Clear(); mores.Clear(); small = null; smallTriangles = null;
            Rich = like.Rich; Precise = like.Precise; Pen = like.Pen; More = like.More; return this;
        }

        /// Gives the packed corners to another builder, which makes the mesh of them.
        public void HandOver(MeshBuilder to) { to.small = small; to.smallTriangles = smallTriangles; to.smallBounds = smallBounds; small = null; smallTriangles = null; }
        public bool Packed => small != null && small.Length > 0;

        /// A builder for stone: which paint, metres until it repeats, light from inside, glass 0..1.
        public static MeshBuilder Stone(Paint paint, float tile = 5, float glow = 0, float glass = 0) => new MeshBuilder { Rich = true, Pen = new Vector4((int)paint, 1 / tile, glow, glass) };

        public static Color Hex(int rgb) => new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, 1).linear;
        public static Color Times(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);

        public int Corner(Vector3 p, Vector3 n, Color c, Vector2 uv = default)
        {
            Points.Add(p); Normals.Add(n); Colours.Add(c); Uvs.Add(uv);
            if (Rich) { pens.Add(Pen); mores.Add(More); }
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

        /// Before several threads make stones and crowns.
        public static void Ready() { if (ball12 == null) MakeBalls(); }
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

        /// A stone with flat broken faces: 20 or 80 triangles with own corners. Dark at the foot, light above.
        public void Boulder(Vector3 middle, Vector3 size, Quaternion turn, Color colour, bool fine, float rough, int seed)
        {
            if (ball12 == null) MakeBalls();
            var points = fine ? ball42 : ball12; var tris = fine ? tri80 : tri20;
            Vector3 At(int i) { Vector3 p = points[i] * (1 + rough * (Noise.Pick(seed, i) - 0.5f) * 2); p.y = Mathf.Max(p.y, -0.55f); return middle + turn * Vector3.Scale(p, size); }
            for (int i = 0; i < tris.Length; i += 3)
            {
                Vector3 a = At(tris[i]), b = At(tris[i + 1]), c = At(tris[i + 2]), n = Vector3.Cross(b - a, c - a).normalized;
                Color face = Times(colour, 0.90f + 0.20f * Noise.Pick(seed + 7, i));
                Color Low(Vector3 p) { Color k = face; k.a = Mathf.Lerp(0.45f, 1, Mathf.Clamp01((p.y - middle.y) / size.y * 0.8f + 0.6f)); return k; }
                int first = Corner(a, n, Low(a)); Corner(b, n, Low(b)); Corner(c, n, Low(c)); Triangle(first, first + 1, first + 2);
            }
        }

        /// A crystal or a splinter: a column with a point, flat faces.
        public void Prism(Vector3 foot, Vector3 up, float radius, float height, int sides, Color low, Color high, float turn, float pointed = 0.35f)
        {
            Vector3 side = Vector3.Cross(up, Mathf.Abs(up.y) > 0.9f ? Vector3.right : Vector3.up).normalized, other = Vector3.Cross(up, side);
            Vector3 Ring(int i, float r, float h) { float a = turn + i * Mathf.PI * 2 / sides; return foot + (side * Mathf.Cos(a) + other * Mathf.Sin(a)) * r + up * h; }
            Vector3 tip = foot + up * height + side * (radius * 0.35f * Mathf.Sin(turn * 7)); float neck = height * (1 - pointed);
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = Ring(i, radius * 0.85f, 0), b = Ring(i + 1, radius * 0.85f, 0), c = Ring(i + 1, radius, neck), d = Ring(i, radius, neck), n = Vector3.Cross(d - a, c - a).normalized;
                if (Vector3.Dot(n, a - foot) < 0) n = -n;
                Color mid = Color.Lerp(low, high, 0.7f);
                int k = Corner(a, n, low); Corner(b, n, low); Corner(c, n, mid); Corner(d, n, mid); Outwards(k, k + 1, k + 2, n); Outwards(k, k + 2, k + 3, n);
                Vector3 m = Vector3.Cross(tip - d, c - d).normalized; if (Vector3.Dot(m, d - foot) < 0) m = -m;
                k = Corner(d, m, mid); Corner(c, m, mid); Corner(tip, m, high); Outwards(k, k + 1, k + 2, m);
            }
        }

        void Outwards(int a, int b, int c, Vector3 n) { if (Vector3.Dot(Vector3.Cross(Points[b] - Points[a], Points[c] - Points[a]), n) >= 0) Triangle(a, b, c); else Triangle(a, c, b); }

        // 40 bytes for each corner instead of 76: the land has 400,000 of them.
        [StructLayout(LayoutKind.Sequential)]
        struct Small { public Vector3 P; public sbyte Nx, Ny, Nz, Nw; public ushort R, G, B, A; public half4 Pen, More; }
        static readonly VertexAttributeDescriptor[] SmallLayout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm16, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float16, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float16, 4)
        };
        Small[] small; int[] smallTriangles; Bounds smallBounds;

        /// The part of ToMesh that any thread may do. Only for Rich builders.
        public void Pack()
        {
            small = new Small[Points.Count]; smallTriangles = Triangles.ToArray();
            Vector3 low = Vector3.one * 1e9f, high = -low;
            for (int i = 0; i < small.Length; i++)
            {
                Vector3 p = Points[i], n = Normals[i]; Color c = Colours[i];
                low = Vector3.Min(low, p); high = Vector3.Max(high, p);
                small[i] = new Small { P = p, Nx = (sbyte)(n.x * 127), Ny = (sbyte)(n.y * 127), Nz = (sbyte)(n.z * 127), R = Short(c.r), G = Short(c.g), B = Short(c.b), A = Short(c.a), Pen = new half4((float4)pens[i]), More = new half4((float4)mores[i]) };
            }
            smallBounds.SetMinMax(low, high);
        }
        static ushort Short(float v) => (ushort)(Mathf.Clamp01(v) * 65535);

        public Mesh ToMesh(string name)
        {
            if (Rich && !Precise)
            {
                if (small == null) Pack();
                var packed = new Mesh { name = name, hideFlags = HideFlags.DontSave };
                const MeshUpdateFlags quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
                packed.SetVertexBufferParams(small.Length, SmallLayout); packed.SetVertexBufferData(small, 0, 0, small.Length, 0, quiet);
                packed.SetIndexBufferParams(smallTriangles.Length, IndexFormat.UInt32); packed.SetIndexBufferData(smallTriangles, 0, 0, smallTriangles.Length, quiet);
                packed.subMeshCount = 1; packed.SetSubMesh(0, new SubMeshDescriptor(0, smallTriangles.Length) { bounds = smallBounds, vertexCount = small.Length }, quiet);
                packed.bounds = smallBounds; small = null; smallTriangles = null;
                return packed;
            }
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            if (Points.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(Points); mesh.SetNormals(Normals); mesh.SetColors(Colours);
            if (Rich) { mesh.SetUVs(0, pens); mesh.SetUVs(1, mores); } else mesh.SetUVs(0, Uvs);
            mesh.SetTriangles(Triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    /// Many meshes at once: a few threads work the corners out, the main thread hands them to the graphics card.
    internal sealed class Workshop
    {
        sealed class Job { public string Name; public Material Material; public Transform Parent; public bool Shadow; public MeshBuilder Mesh; public System.Action<MeshBuilder> Work; }
        readonly List<Job> jobs = new List<Job>();
        // One builder for each thread; their lists stay for the next mesh and the next land.
        static readonly ConcurrentBag<MeshBuilder> benches = new ConcurrentBag<MeshBuilder>();

        /// mesh gives the settings. It has to be Rich and not Precise.
        public void Add(string name, Material material, Transform parent, bool shadow, MeshBuilder mesh, System.Action<MeshBuilder> work) =>
            jobs.Add(new Job { Name = name, Material = material, Parent = parent, Shadow = shadow, Mesh = mesh, Work = work });

        public void Run(Store store)
        {
            MeshBuilder.Ready();
            Parallel.ForEach(jobs, LandMesh.Few, () => benches.TryTake(out var b) ? b : new MeshBuilder(), (j, state, bench) =>
            {
                j.Work(bench.Again(j.Mesh)); if (bench.Triangles.Count > 0) { bench.Pack(); bench.HandOver(j.Mesh); }
                return bench;
            }, bench => { if (benches.Count < 4) benches.Add(bench); });
            foreach (var j in jobs) if (j.Mesh.Packed) store.Show(j.Mesh.ToMesh(j.Name), j.Material, j.Parent, j.Shadow);
            jobs.Clear();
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
            if (s == null) { Debug.LogError("CM WORLD: no shader " + shader); s = Shader.Find("Universal Render Pipeline/Unlit"); }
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
