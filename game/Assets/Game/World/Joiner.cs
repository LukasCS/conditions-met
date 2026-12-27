// Joins models of CM.Art to few meshes, with everything their shaders read: colours, wind, material numbers. Fewer objects = fewer draw calls.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CM.World
{
    /// The meshes of one model, taken apart once. Of a mesh with levels of detail the finest one is taken that has not more than "most" triangles.
    internal sealed class ModelParts
    {
        public sealed class Part
        {
            public Material Material; public Vector3[] Points, Normals; public Color[] Colours; public int[] Triangles;
            public readonly List<Vector4>[] Uvs = new List<Vector4>[Joiner.Channels];
        }
        public readonly List<Part> Parts = new List<Part>();
        /// False when a mesh can not be read; then the model is shown as an own object.
        public bool Readable = true;

        public ModelParts(GameObject model, int most = int.MaxValue)
        {
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh; var renderer = filter.GetComponent<MeshRenderer>();
                if (mesh == null || renderer == null) continue;
                if (!mesh.isReadable) { Readable = false; return; }
                Matrix4x4 to = filter.transform.localToWorldMatrix;
                Vector3[] points = mesh.vertices, normals = mesh.normals; Color[] colours = mesh.colors;
                bool lit = normals.Length == points.Length; if (!lit) normals = new Vector3[points.Length];
                if (colours.Length != points.Length) { colours = new Color[points.Length]; System.Array.Fill(colours, Color.white); }
                for (int i = 0; i < points.Length; i++) { points[i] = to.MultiplyPoint3x4(points[i]); normals[i] = lit ? to.MultiplyVector(normals[i]).normalized : Vector3.up; }
                var uvs = new List<Vector4>[Joiner.Channels];
                for (int c = 0; c < uvs.Length; c++) { var list = new List<Vector4>(); mesh.GetUVs(c, list); uvs[c] = list.Count == points.Length ? list : null; }
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    int[] all = mesh.GetIndices(s, false), first = all;
                    if (mesh.lodCount > 1)
                    {
                        int level = 0; while (level + 1 < mesh.lodCount && mesh.GetLod(s, level).indexCount > most * 3L) level++;
                        var finest = mesh.GetLod(s, level); int start = (int)finest.indexStart, count = (int)finest.indexCount;
                        if (start + count <= all.Length && count < all.Length) { first = new int[count]; System.Array.Copy(all, start, first, 0, count); }
                    }
                    Parts.Add(OnlyUsed(points, normals, colours, uvs, first, renderer.sharedMaterials[Mathf.Min(s, renderer.sharedMaterials.Length - 1)]));
                }
            }
        }

        public int Count { get { int n = 0; foreach (var p in Parts) n += p.Triangles.Length / 3; return n; } }

        /// Fewer triangles for a model of which hundreds stand in the land: corners that lie close together become one, in steps, until it fits.
        public void Thin(int most)
        {
            var whole = Parts.ToArray();
            for (float cell = 0.12f; Count > most && cell < 0.9f; cell *= 1.18f) for (int i = 0; i < whole.Length; i++) Parts[i] = Melt(whole[i], cell);
        }

        static Part Melt(Part p, float cell)
        {
            var places = new Dictionary<(int, int, int, int), int>(); var to = new int[p.Points.Length]; var first = new List<int>(); var points = new List<Vector3>(); var normals = new List<Vector3>(); var colours = new List<Color>(); var many = new List<int>();
            for (int i = 0; i < p.Points.Length; i++)
            {
                Vector3 v = p.Points[i]; Vector4 stuff = p.Uvs[0] != null ? p.Uvs[0][i] : Vector4.zero;       // bark and leaves are never mixed
                var key = (Mathf.RoundToInt(v.x / cell), Mathf.RoundToInt(v.y / cell), Mathf.RoundToInt(v.z / cell), Mathf.FloorToInt(stuff.x / 100));
                if (!places.TryGetValue(key, out int k)) { places[key] = k = points.Count; first.Add(i); points.Add(Vector3.zero); normals.Add(Vector3.zero); colours.Add(Color.clear); many.Add(0); }
                to[i] = k; points[k] += v; normals[k] += p.Normals[i]; colours[k] += p.Colours[i]; many[k]++;
            }
            for (int k = 0; k < points.Count; k++) { points[k] /= many[k]; colours[k] /= many[k]; normals[k] = normals[k].sqrMagnitude > 0.0001f ? normals[k].normalized : p.Normals[first[k]]; }
            var triangles = new List<int>(); var seen = new HashSet<(int, int, int)>();
            for (int i = 0; i < p.Triangles.Length; i += 3)
            {
                int a = to[p.Triangles[i]], b = to[p.Triangles[i + 1]], c = to[p.Triangles[i + 2]]; if (a == b || b == c || a == c) continue;
                var key = a < b && a < c ? (a, b, c) : b < c ? (b, c, a) : (c, a, b); if (!seen.Add(key)) continue;
                triangles.Add(a); triangles.Add(b); triangles.Add(c);
            }
            var part = new Part { Material = p.Material, Points = points.ToArray(), Normals = normals.ToArray(), Colours = colours.ToArray(), Triangles = triangles.ToArray() };
            for (int c = 0; c < p.Uvs.Length; c++) if (p.Uvs[c] != null) { part.Uvs[c] = new List<Vector4>(first.Count); foreach (int v in first) part.Uvs[c].Add(p.Uvs[c][v]); }
            return part;
        }

        // Corners of other levels of detail stay out.
        static Part OnlyUsed(Vector3[] points, Vector3[] normals, Color[] colours, List<Vector4>[] uvs, int[] triangles, Material material)
        {
            var now = new int[points.Length]; var used = new List<int>(); var mine = new int[triangles.Length];
            for (int i = 0; i < triangles.Length; i++) { int v = triangles[i]; if (now[v] == 0) { used.Add(v); now[v] = used.Count; } mine[i] = now[v] - 1; }
            var part = new Part { Material = material, Triangles = mine, Points = new Vector3[used.Count], Normals = new Vector3[used.Count], Colours = new Color[used.Count] };
            for (int i = 0; i < used.Count; i++) { part.Points[i] = points[used[i]]; part.Normals[i] = normals[used[i]]; part.Colours[i] = colours[used[i]]; }
            for (int c = 0; c < uvs.Length; c++) if (uvs[c] != null) { var list = part.Uvs[c] = new List<Vector4>(used.Count); foreach (int v in used) list.Add(uvs[c][v]); }
            return part;
        }
    }

    /// A simple turned form with about the same outline as a model, only for its shadow: 60 triangles instead of hundreds.
    internal static class ShadowForm
    {
        const int Slices = 5, Sides = 6;

        public static ModelParts.Part Of(ModelParts model, Material material)
        {
            float low = 1e9f, high = -1e9f; foreach (var p in model.Parts) foreach (var v in p.Points) { low = Mathf.Min(low, v.y); high = Mathf.Max(high, v.y); }
            var wide = new float[Slices + 1]; float step = Mathf.Max(0.01f, high - low) / Slices;
            foreach (var p in model.Parts) foreach (var v in p.Points) { int i = Mathf.Clamp(Mathf.RoundToInt((v.y - low) / step), 0, Slices); wide[i] = Mathf.Max(wide[i], Mathf.Sqrt(v.x * v.x + v.z * v.z)); }
            var points = new Vector3[(Slices + 1) * Sides]; var normals = new Vector3[points.Length]; var colours = new Color[points.Length]; var triangles = new int[Slices * Sides * 6]; int t = 0;
            for (int s = 0; s <= Slices; s++)
                for (int k = 0; k < Sides; k++)
                {
                    float a = k * Mathf.PI * 2 / Sides, r = Mathf.Max(0.05f, wide[s] * 0.84f); int i = s * Sides + k;       // a little inside the model, so that it throws no shadow on itself
                    points[i] = new Vector3(Mathf.Cos(a) * r, low + step * s, Mathf.Sin(a) * r); normals[i] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); colours[i] = Color.white;
                    if (s == Slices) continue;
                    int next = s * Sides + (k + 1) % Sides;
                    triangles[t++] = i; triangles[t++] = i + Sides; triangles[t++] = next; triangles[t++] = next; triangles[t++] = i + Sides; triangles[t++] = next + Sides;
                }
            return new ModelParts.Part { Material = material, Points = points, Normals = normals, Colours = colours, Triangles = triangles };
        }
    }

    /// Collects parts with one material.
    internal sealed class Joiner
    {
        public const int Channels = 6;
        public readonly List<Vector3> Points = new List<Vector3>(), Normals = new List<Vector3>(); public readonly List<Color> Colours = new List<Color>(); public readonly List<int> Triangles = new List<int>();
        readonly List<Vector4>[] uvs = new List<Vector4>[Channels];

        /// change: a last look at place, normal and colour of a corner, for example to put snow on it.
        public void Add(ModelParts.Part p, Matrix4x4 to, float scale = 1, System.Func<Vector3, Vector3, Color, Color> change = null)
        {
            int first = Points.Count;
            for (int i = 0; i < p.Points.Length; i++)
            {
                Vector3 at = to.MultiplyPoint3x4(p.Points[i]), n = to.MultiplyVector(p.Normals[i]).normalized;
                Points.Add(at); Normals.Add(n); Colours.Add(change == null ? p.Colours[i] : change(at, n, p.Colours[i]));
            }
            for (int c = 0; c < Channels; c++)
            {
                if (p.Uvs[c] == null && uvs[c] == null) continue;
                uvs[c] ??= new List<Vector4>();
                while (uvs[c].Count < first) uvs[c].Add(Vector4.zero);
                if (p.Uvs[c] != null) uvs[c].AddRange(p.Uvs[c]); else for (int i = 0; i < p.Points.Length; i++) uvs[c].Add(Vector4.zero);
            }
            foreach (int t in p.Triangles) Triangles.Add(first + t);
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            if (Points.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(Points); mesh.SetNormals(Normals); mesh.SetColors(Colours);
            // a mesh without channel 3 would swing like a tree top (MISTAKES.md 2026-12-25)
            uvs[3] ??= new List<Vector4>();
            for (int c = 0; c < Channels; c++) { if (uvs[c] == null) continue; while (uvs[c].Count < Points.Count) uvs[c].Add(Vector4.zero); mesh.SetUVs(c, uvs[c]); }
            mesh.SetTriangles(Triangles, 0); mesh.RecalculateBounds();
            return mesh;
        }
    }

    /// Many copies of one moving model (sheep, birds) as one mesh. The places are worked out here for each picture; no memory is made.
    internal sealed class Herd
    {
        sealed class Layer { public Vector3[] Points, Normals, NowPoints, NowNormals; public Mesh Mesh; public Transform Shape; }
        readonly List<Layer> layers = new List<Layer>();
        readonly Matrix4x4[] places; bool dirty;
        public int Count => places.Length;
        public bool Works { get; }

        public Herd(ModelParts model, int count, string name, Store store, Transform parent, bool shadow)
        {
            places = new Matrix4x4[count]; Works = model.Readable;
            if (!Works) return;
            var byMaterial = new Dictionary<Material, List<ModelParts.Part>>();
            foreach (var p in model.Parts) { if (!byMaterial.TryGetValue(p.Material, out var list)) byMaterial[p.Material] = list = new List<ModelParts.Part>(); list.Add(p); }
            foreach (var pair in byMaterial)
            {
                var one = new Joiner(); foreach (var p in pair.Value) one.Add(p, Matrix4x4.identity);
                var all = new Joiner(); for (int i = 0; i < count; i++) foreach (var p in pair.Value) all.Add(p, Matrix4x4.identity);
                var layer = new Layer { Points = one.Points.ToArray(), Normals = one.Normals.ToArray(), NowPoints = all.Points.ToArray(), NowNormals = all.Normals.ToArray(), Mesh = all.ToMesh(name) };
                layer.Mesh.MarkDynamic(); layer.Shape = store.Show(layer.Mesh, pair.Key, parent, shadow).transform; layers.Add(layer);
            }
        }

        public void Shadow(bool on) { foreach (var l in layers) l.Shape.GetComponent<MeshRenderer>().shadowCastingMode = on ? ShadowCastingMode.On : ShadowCastingMode.Off; }
        public void Put(int i, in Matrix4x4 place) { places[i] = place; dirty = true; }
        /// Not seen: all its corners lie in one point.
        public void Away(int i) => Put(i, Matrix4x4.Scale(Vector3.zero));

        public void Show()
        {
            if (!dirty || !Works) return;
            dirty = false;
            foreach (var l in layers)
            {
                int n = l.Points.Length; Vector3 low = Vector3.one * 1e9f, high = -low; bool any = false;
                for (int k = 0; k < places.Length; k++)
                {
                    Matrix4x4 m = places[k]; bool there = m.m33 != 0 && (m.m00 != 0 || m.m02 != 0);
                    if (there) { var at = new Vector3(m.m03, m.m13, m.m23); low = Vector3.Min(low, at); high = Vector3.Max(high, at); any = true; }
                    for (int i = 0; i < n; i++) { l.NowPoints[k * n + i] = m.MultiplyPoint3x4(l.Points[i]); l.NowNormals[k * n + i] = m.MultiplyVector(l.Normals[i]); }
                }
                if (l.Shape.gameObject.activeSelf != any) l.Shape.gameObject.SetActive(any);
                if (!any) continue;
                const MeshUpdateFlags quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
                l.Mesh.SetVertices(l.NowPoints, 0, l.NowPoints.Length, quiet); l.Mesh.SetNormals(l.NowNormals, 0, l.NowNormals.Length, quiet);
                l.Mesh.bounds = new Bounds((low + high) / 2, high - low + Vector3.one * 6);
            }
        }
    }
}
