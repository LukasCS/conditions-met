// Trees, berry bushes and gold of the rules. Whole trees are joined to one mesh for each 32 m tile. A tree that is being cut
// is an own object: it shakes, falls and leaves a stump. When an anchor brings the old valley back, the trees stand again.
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace CM.World
{
    internal sealed class ResourceNodes
    {
        const float Tile = 32;
        static readonly string[] TreeIds = { "nature.tree.a", "nature.tree.b", "nature.tree.pine" };

        sealed class Part { public Vector3[] Points, Normals; public Color[] Colours; public Vector2[] Uvs; public int[] Triangles; public Material Material; }
        sealed class Joined { public Mesh Mesh; public int[] Triangles; }
        struct Range { public Joined In; public int Start, Count; }

        sealed class View
        {
            public int Id, Amount, Full; public ResourceKind Kind; public Vector3 Pos; public float Yaw, Size; public int Variant;
            public Range[] Ranges = System.Array.Empty<Range>();
            public bool InTile;
            public Transform Single, Stump;
            public float Shake, Fall;            // Fall: seconds since it began, 0 = stands
            public Vector3 FallAxis;
        }

        readonly LandShape land; readonly Store store; readonly IArt art;
        readonly Transform parent;
        readonly List<View> moving = new List<View>();
        View[] views = System.Array.Empty<View>();
        Part[][] parts;
        bool joinable = true;
        static readonly int[] nothing = new int[4096];

        public int Count => views.Length;
        public int JoinedMeshes { get; private set; }

        public ResourceNodes(LandShape land, Store store, IArt art)
        {
            this.land = land; this.store = store; this.art = art;
            parent = store.Group("Resources");
        }

        public void Set(IReadOnlyList<NodeState> nodes)
        {
            bool same = nodes.Count == views.Length;
            for (int i = 0; same && i < views.Length; i++) same = nodes[i].Id == views[i].Id && nodes[i].Kind == views[i].Kind;
            if (!same) Build(nodes);
            for (int i = 0; i < views.Length; i++)
                if (nodes[i].Amount != views[i].Amount) Change(views[i], nodes[i].Amount);
        }

        void Build(IReadOnlyList<NodeState> nodes)
        {
            foreach (var v in views) { if (v.Single != null) Store.Destroy(v.Single.gameObject); if (v.Stump != null) Store.Destroy(v.Stump.gameObject); }
            for (int i = parent.childCount - 1; i >= 0; i--) Store.Destroy(parent.GetChild(i).gameObject);
            moving.Clear(); JoinedMeshes = 0;
            if (parts == null) ReadModels();

            var full = new int[4];
            foreach (var n in nodes) full[(int)n.Kind] = Mathf.Max(full[(int)n.Kind], n.Amount);
            views = new View[nodes.Count];
            var tiles = new Dictionary<(int, int), List<View>>();
            for (int i = 0; i < views.Length; i++)
            {
                var n = nodes[i];
                float y = land.Stand(n.Pos.X, n.Pos.Z);
                var v = views[i] = new View
                {
                    Id = n.Id, Kind = n.Kind, Amount = full[(int)n.Kind], Full = Mathf.Max(1, full[(int)n.Kind]),
                    Pos = new Vector3(n.Pos.X, y - 0.05f, n.Pos.Z), Yaw = Noise.Pick(n.Id, 3) * 360, Size = Mathf.Lerp(0.86f, 1.18f, Noise.Pick(n.Id, 4)),
                    Variant = Noise.Pick(n.Id, 5) < 0.18f + 0.6f * Noise.Step(110, 180, n.Pos.Z) ? 2 : Noise.Pick(n.Id, 6) < 0.55f ? 0 : 1
                };
                if (v.Kind != ResourceKind.Wood || !joinable) { MakeSingle(v); continue; }
                var key = (Mathf.FloorToInt(n.Pos.X / Tile), Mathf.FloorToInt(n.Pos.Z / Tile));
                if (!tiles.TryGetValue(key, out var list)) tiles[key] = list = new List<View>();
                list.Add(v);
            }
            foreach (var list in tiles.Values) Join(list);
        }

        // Takes the meshes of the three tree models apart, so that they can be joined.
        void ReadModels()
        {
            parts = new Part[TreeIds.Length][];
            for (int t = 0; t < TreeIds.Length; t++)
            {
                var model = art.Create(TreeIds[t], null);
                var found = new List<Part>();
                foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
                {
                    var mesh = filter.sharedMesh; var renderer = filter.GetComponent<MeshRenderer>();
                    if (mesh == null || renderer == null) continue;
                    if (!mesh.isReadable) { joinable = false; break; }
                    Matrix4x4 to = filter.transform.localToWorldMatrix;
                    Vector3[] points = mesh.vertices, normals = mesh.normals; Color[] colours = mesh.colors; Vector2[] uvs = mesh.uv;
                    for (int i = 0; i < points.Length; i++)
                    {
                        points[i] = to.MultiplyPoint3x4(points[i]);
                        if (i < normals.Length) normals[i] = to.MultiplyVector(normals[i]).normalized;
                    }
                    if (normals.Length != points.Length) { normals = new Vector3[points.Length]; System.Array.Fill(normals, Vector3.up); }
                    if (colours.Length != points.Length) { colours = new Color[points.Length]; System.Array.Fill(colours, Color.white); }
                    if (uvs.Length != points.Length) uvs = new Vector2[points.Length];
                    for (int s = 0; s < mesh.subMeshCount; s++)
                        found.Add(new Part { Points = points, Normals = normals, Colours = colours, Uvs = uvs, Triangles = mesh.GetTriangles(s),
                            Material = renderer.sharedMaterials[Mathf.Min(s, renderer.sharedMaterials.Length - 1)] });
                }
                parts[t] = found.ToArray();
                Store.Destroy(model);
            }
        }

        void Join(List<View> list)
        {
            var builders = new Dictionary<Material, MeshBuilder>();
            var places = new Dictionary<View, List<(Material, int, int)>>();
            foreach (var v in list)
            {
                places[v] = new List<(Material, int, int)>();
                Matrix4x4 to = Matrix4x4.TRS(v.Pos, Quaternion.Euler(0, v.Yaw, 0), Vector3.one * v.Size);
                foreach (var p in parts[v.Variant])
                {
                    if (!builders.TryGetValue(p.Material, out var m)) builders[p.Material] = m = new MeshBuilder();
                    int first = m.Points.Count, start = m.Triangles.Count;
                    for (int i = 0; i < p.Points.Length; i++) m.Corner(to.MultiplyPoint3x4(p.Points[i]), to.MultiplyVector(p.Normals[i]).normalized, p.Colours[i], p.Uvs[i]);
                    foreach (int t in p.Triangles) m.Triangles.Add(first + t);
                    places[v].Add((p.Material, start, p.Triangles.Length));
                }
            }
            var joined = new Dictionary<Material, Joined>();
            foreach (var pair in builders)
            {
                var j = new Joined { Mesh = pair.Value.ToMesh("Trees"), Triangles = pair.Value.Triangles.ToArray() };
                // 32 bit numbers, so that one tree can be switched off without making the list again
                j.Mesh.SetIndexBufferParams(j.Triangles.Length, IndexFormat.UInt32);
                j.Mesh.SetIndexBufferData(j.Triangles, 0, 0, j.Triangles.Length, Quiet);
                j.Mesh.SetSubMesh(0, new SubMeshDescriptor(0, j.Triangles.Length) { bounds = j.Mesh.bounds, vertexCount = j.Mesh.vertexCount }, Quiet);
                store.Show(j.Mesh, pair.Key, parent, true);
                joined[pair.Key] = j; JoinedMeshes++;
            }
            foreach (var v in list)
            {
                var ranges = new List<Range>();
                foreach (var (material, start, count) in places[v]) ranges.Add(new Range { In = joined[material], Start = start, Count = count });
                v.Ranges = ranges.ToArray(); v.InTile = true;
            }
        }

        const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;

        static void ShowInTile(View v, bool show)
        {
            if (v.InTile == show) return;
            v.InTile = show;
            foreach (var r in v.Ranges)
                for (int done = 0; done < r.Count;)
                {
                    int n = Mathf.Min(r.Count - done, nothing.Length);
                    if (show) r.In.Mesh.SetIndexBufferData(r.In.Triangles, r.Start + done, r.Start + done, n, Quiet);
                    else r.In.Mesh.SetIndexBufferData(nothing, 0, r.Start + done, n, Quiet);
                    done += n;
                }
        }

        void MakeSingle(View v)
        {
            if (v.Single != null) return;
            string id = v.Kind == ResourceKind.Wood ? TreeIds[v.Variant] : v.Kind == ResourceKind.Gold ? "nature.gold" : "nature.bush";
            v.Single = art.Create(id, parent).transform;
            Stand(v);
        }

        static void Stand(View v)
        {
            float size = v.Size;
            if (v.Kind != ResourceKind.Wood) size *= 0.55f + 0.45f * Mathf.Clamp01(v.Amount / (float)v.Full);     // a rock gets smaller, a bush emptier
            v.Single.SetPositionAndRotation(v.Pos, Quaternion.Euler(0, v.Yaw, 0));
            v.Single.localScale = Vector3.one * size;
        }

        void Change(View v, int amount)
        {
            int before = v.Amount;
            v.Amount = amount;
            bool tree = v.Kind == ResourceKind.Wood;
            if (amount <= 0)
            {
                if (tree) MakeSingle(v); else if (v.Single == null) return;
                ShowInTile(v, false);
                float a = Noise.Pick(v.Id, 8) * Mathf.PI * 2;
                v.FallAxis = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                v.Fall = 0.0001f;
                if (!moving.Contains(v)) moving.Add(v);
                return;
            }
            v.Fall = 0;
            if (v.Stump != null) { Store.Destroy(v.Stump.gameObject); v.Stump = null; }
            if (tree && joinable && amount >= v.Full)       // whole again: an anchor was taken
            {
                if (v.Single != null) { Store.Destroy(v.Single.gameObject); v.Single = null; }
                ShowInTile(v, true);
                moving.Remove(v);
                return;
            }
            MakeSingle(v); ShowInTile(v, false); Stand(v);
            if (amount < before) v.Shake = 1;
            if (!moving.Contains(v)) moving.Add(v);
        }

        public void Tick(float dt)
        {
            for (int i = moving.Count - 1; i >= 0; i--)
            {
                var v = moving[i];
                bool done = false;
                if (v.Fall > 0)
                {
                    v.Fall += dt;
                    if (v.Kind == ResourceKind.Wood)
                    {
                        float t = Mathf.Clamp01(v.Fall / 1.5f), angle = 86 * t * t * t;
                        if (v.Fall > 1.5f) angle -= 5 * Mathf.Max(0, 1 - Mathf.Abs(v.Fall - 1.65f) / 0.15f);          // one small bounce
                        float sink = Noise.Step(4, 5.5f, v.Fall) * 1.8f;
                        v.Single.SetPositionAndRotation(v.Pos + Vector3.up * (0.25f * t - sink), Quaternion.AngleAxis(angle, v.FallAxis) * Quaternion.Euler(0, v.Yaw, 0));
                        if (v.Stump == null && v.Fall > 0.1f)
                        {
                            v.Stump = art.Create("nature.stump", parent).transform;
                            v.Stump.SetPositionAndRotation(v.Pos, Quaternion.Euler(0, v.Yaw, 0));
                        }
                        done = v.Fall > 5.5f;
                    }
                    else
                    {
                        v.Single.localScale = Vector3.one * (v.Size * 0.55f * (1 - Noise.Step(0, 0.7f, v.Fall)));
                        done = v.Fall > 0.7f;
                    }
                    if (done) { Store.Destroy(v.Single.gameObject); v.Single = null; }
                }
                else
                {
                    v.Shake -= dt * 2.2f;
                    done = v.Shake <= 0;
                    float swing = v.Kind == ResourceKind.Gold ? 0.6f : 2.6f;
                    v.Single.rotation = Quaternion.Euler(done ? 0 : Mathf.Sin(v.Shake * 26) * v.Shake * swing, v.Yaw, 0);
                }
                if (done) moving.RemoveAt(i);
            }
        }

        /// For tests: is this tree shown as part of a tile, as an own object, or not at all?
        public string ShownAs(int index) => views[index].InTile ? "tile" : views[index].Single != null ? "single" : "gone";
    }
}
