// Trees, berry bushes, gold and stone of the rules. Whole trees that stand near each other are joined to one mesh. A tree that is being cut
// is an own object: it shakes, falls and leaves a stump. Each group is there twice: as it was made for the eye near by, with fewer triangles far away. When an anchor brings the old valley back, the trees stand again.
// New nodes (a planted tree, one that got up and walked away) change only themselves: the first build of a valley is the only big one.
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace CM.World
{
    internal sealed class ResourceNodes
    {
        const float Tile = 44;
        const int LooseTrees = 16;          // so many new trees stand alone before they are joined

        const float NearBy = 38, FarAway = 46;      // metres from the eye to a group; two numbers, so that it does not change to and fro
        const int FarTriangles = 240;

        sealed class Joined { public Mesh Mesh; public int[] Triangles; }
        sealed class Group { public Bounds Space; public bool Near; public readonly List<GameObject> Fine = new List<GameObject>(), Thin = new List<GameObject>(); }
        readonly List<Group> groups = new List<Group>(); Vector3 eye;
        struct Range { public Joined In; public int Start, Count; }

        sealed class View
        {
            public int Id, Amount, Full; public ResourceKind Kind; public V2 At; public Vector3 Pos; public float Yaw, Size; public int Variant;
            public Range[] Ranges = System.Array.Empty<Range>();
            public bool InTile, Kept;
            public Transform Single, Stump;
            public float Shake, Fall;            // Fall: seconds since it began, 0 = stands
            public Vector3 FallAxis;
        }

        readonly LandShape land; readonly Store store; readonly IArt art; readonly string[] trees;
        readonly Transform parent;
        readonly List<View> moving = new List<View>(), loose = new List<View>();
        View[] views = System.Array.Empty<View>();
        ModelParts[] models, thin; Material shadow;
        bool joinable = true;
        readonly int[] full = new int[8];
        static readonly int[] nothing = new int[4096];

        public int Count => views.Length;
        public int JoinedMeshes { get; private set; }
        public int Builds { get; private set; }         // how often everything was built, for a test

        public ResourceNodes(LandShape land, Store store, IArt art)
        {
            this.land = land; this.store = store; this.art = art; trees = land.Climate.Resource;
            parent = store.Group("Resources");
        }

        public void Set(IReadOnlyList<NodeState> nodes)
        {
            bool same = nodes.Count == views.Length;
            for (int i = 0; same && i < views.Length; i++) same = Same(nodes[i], views[i]);
            if (!same) Match(nodes);
            for (int i = 0; i < views.Length; i++)
                if (nodes[i].Amount != views[i].Amount) Change(views[i], nodes[i].Amount);
        }

        static bool Same(NodeState n, View v) => n.Id == v.Id && n.Kind == v.Kind && n.Pos.X == v.At.X && n.Pos.Z == v.At.Z;

        // Another list than before: what is new is made, what is no longer there goes, everything else stays as it is.
        void Match(IReadOnlyList<NodeState> nodes)
        {
            if (models == null) ReadModels();
            var old = new Dictionary<int, View>(); foreach (var v in views) { old[v.Id] = v; v.Kept = false; }
            foreach (var n in nodes) if ((int)n.Kind < full.Length) full[(int)n.Kind] = Mathf.Max(full[(int)n.Kind], n.Amount);
            var next = new View[nodes.Count]; var fresh = new List<View>();
            for (int i = 0; i < next.Length; i++)
            {
                if (old.TryGetValue(nodes[i].Id, out var v) && Same(nodes[i], v)) { v.Kept = true; next[i] = v; continue; }
                next[i] = Make(nodes[i]); fresh.Add(next[i]);
            }
            foreach (var v in views) if (!v.Kept) Remove(v);
            views = next;

            if (fresh.Count > LooseTrees * 2)
            {
                Builds++; var tiles = new Dictionary<(int, int), List<View>>();
                foreach (var v in fresh)
                {
                    if (v.Kind != ResourceKind.Wood || !joinable) { MakeSingle(v); continue; }
                    var key = (Mathf.FloorToInt(v.At.X / Tile), Mathf.FloorToInt(v.At.Z / Tile));
                    if (!tiles.TryGetValue(key, out var list)) tiles[key] = list = new List<View>();
                    list.Add(v);
                }
                // a tile with few trees gives them to a neighbour: fewer meshes
                foreach (var key in new List<(int, int)>(tiles.Keys))
                {
                    if (!tiles.TryGetValue(key, out var few) || few.Count >= 12) continue;
                    foreach (var side in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                        if (tiles.TryGetValue((key.Item1 + side.Item1, key.Item2 + side.Item2), out var other)) { other.AddRange(few); tiles.Remove(key); break; }
                }
                foreach (var list in tiles.Values) Join(list);
                return;
            }
            foreach (var v in fresh) { MakeSingle(v); if (v.Kind == ResourceKind.Wood && joinable) loose.Add(v); }
            loose.RemoveAll(v => !System.Array.Exists(views, o => o == v));
            if (loose.Count < LooseTrees) return;
            var join = loose.FindAll(v => v.Amount >= v.Full && v.Fall <= 0 && !moving.Contains(v)); if (join.Count < LooseTrees / 2) return;
            Join(join); foreach (var v in join) { Store.Destroy(v.Single.gameObject); v.Single = null; loose.Remove(v); }
        }

        View Make(NodeState n)
        {
            float y = land.Stand(n.Pos.X, n.Pos.Z); int most = Mathf.Max(1, full[Mathf.Min((int)n.Kind, full.Length - 1)]);
            float pine = trees[2] == "nature.tree.pine" && land.Climate.Pines < 1 ? 0.18f + 0.6f * Noise.Step(110, 180, n.Pos.Z) : 0.3f;
            return new View
            {
                Id = n.Id, Kind = n.Kind, At = n.Pos, Amount = most, Full = most, Pos = new Vector3(n.Pos.X, y - 0.05f, n.Pos.Z), Yaw = Noise.Pick(n.Id, 3) * 360, Size = Mathf.Lerp(0.86f, 1.18f, Noise.Pick(n.Id, 4)),
                Variant = Noise.Pick(n.Id, 5) < pine ? 2 : Noise.Pick(n.Id, 6) < 0.55f ? 0 : 1
            };
        }

        void Remove(View v)
        {
            ShowInTile(v, false); moving.Remove(v); loose.Remove(v);
            if (v.Single != null) Store.Destroy(v.Single.gameObject);
            if (v.Stump != null) Store.Destroy(v.Stump.gameObject);
            v.Single = v.Stump = null;
        }

        void ReadModels()
        {
            models = new ModelParts[trees.Length]; thin = new ModelParts[trees.Length]; shadow = store.Material("CM/Foliage", " roof");
            for (int t = 0; t < trees.Length; t++)
            {
                var model = art.Create(trees[t], null); models[t] = new ModelParts(model, 900); thin[t] = new ModelParts(model, 900); joinable &= models[t].Readable;
                if (models[t].Readable) { thin[t].Thin(FarTriangles); models[t].Parts.Add(ShadowForm.Of(models[t], shadow)); }
                Store.Destroy(model);
            }
        }

        // The colours of the land on a tree of the art package: leaves get the tint of the climate, snow lies on what looks up.
        Color Dress(Vector3 at, Vector3 n, Color c)
        {
            var look = land.Climate;
            if (look.LeafTint != Color.white && c.g > c.r * 1.04f && c.g > c.b * 1.1f) { c.r *= look.LeafTint.r; c.g *= look.LeafTint.g; c.b *= look.LeafTint.b; }
            if (look.Frost > 0)
            {
                float k = look.Frost * Noise.Step(0.05f, 0.55f, n.y + 0.35f * (Noise.At(at.x * 1.7f + at.y, at.z * 1.7f, 1, 7) - 0.5f));
                float a = c.a; c = Color.Lerp(c, new Color(0.49f, 0.57f, 0.69f), k); c.a = a;
            }
            return c;
        }

        void Join(List<View> list)
        {
            var builders = new Dictionary<(Material, bool), Joiner>();        // true = for the eye near by
            var places = new Dictionary<View, List<((Material, bool), int, int)>>();
            bool dress = land.Climate.Frost > 0 || land.Climate.LeafTint != Color.white; System.Func<Vector3, Vector3, Color, Color> change = dress ? Dress : (System.Func<Vector3, Vector3, Color, Color>)null;
            foreach (var v in list)
            {
                places[v] = new List<((Material, bool), int, int)>();
                Matrix4x4 to = Matrix4x4.TRS(v.Pos, Quaternion.Euler(0, v.Yaw, 0), Vector3.one * v.Size);
                foreach (bool near in new[] { true, false })
                    foreach (var p in (near ? models : thin)[v.Variant].Parts)
                    {
                        var key = (p.Material, near); if (!builders.TryGetValue(key, out var m)) builders[key] = m = new Joiner();
                        int start = m.Triangles.Count; m.Add(p, to, v.Size, change); places[v].Add((key, start, p.Triangles.Length));
                    }
            }
            var joined = new Dictionary<(Material, bool), Joined>(); var group = new Group(); bool first = true; groups.Add(group);
            foreach (var pair in builders)
            {
                var j = new Joined { Mesh = pair.Value.ToMesh("Trees"), Triangles = pair.Value.Triangles.ToArray() };
                // 32 bit numbers, so that one tree can be switched off without making the list again
                j.Mesh.SetIndexBufferParams(j.Triangles.Length, IndexFormat.UInt32);
                j.Mesh.SetIndexBufferData(j.Triangles, 0, 0, j.Triangles.Length, Quiet);
                j.Mesh.SetSubMesh(0, new SubMeshDescriptor(0, j.Triangles.Length) { bounds = j.Mesh.bounds, vertexCount = j.Mesh.vertexCount }, Quiet);
                j.Mesh.UploadMeshData(false);       // now, and not in the picture that shows it first
                var shown = store.Show(j.Mesh, pair.Key.Item1, parent, false);
                if (first) group.Space = j.Mesh.bounds; else group.Space.Encapsulate(j.Mesh.bounds); first = false;
                if (pair.Key.Item1 == shadow) { j.Mesh.name = shown.name = "Tree shadows"; shown.shadowCastingMode = ShadowCastingMode.ShadowsOnly; }
                else if (pair.Key.Item2) { JoinedMeshes++; group.Fine.Add(shown.gameObject); shown.gameObject.SetActive(false); }
                else { j.Mesh.name = shown.name = "Trees far"; group.Thin.Add(shown.gameObject); }
                joined[pair.Key] = j;
            }
            foreach (var v in list)
            {
                var ranges = new List<Range>();
                foreach (var (key, start, count) in places[v]) ranges.Add(new Range { In = joined[key], Start = start, Count = count });
                v.Ranges = ranges.ToArray(); v.InTile = true;
            }
            Look(eye);
        }

        /// Shows the full trees near the eye and the simple ones far from it.
        public void Look(Vector3 from)
        {
            eye = from;
            for (int i = 0; i < groups.Count; i++)
            {
                var g = groups[i]; float d = g.Space.SqrDistance(from); bool near = d < (g.Near ? FarAway * FarAway : NearBy * NearBy); if (near == g.Near) continue;
                g.Near = near; for (int k = 0; k < g.Fine.Count; k++) g.Fine[k].SetActive(near); for (int k = 0; k < g.Thin.Count; k++) g.Thin[k].SetActive(!near);
            }
        }

        const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;

        static void ShowInTile(View v, bool show)
        {
            if (v.InTile == show || v.Ranges.Length == 0) return;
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
            string id = v.Kind == ResourceKind.Wood ? trees[v.Variant] : v.Kind == ResourceKind.Gold ? "nature.gold" : v.Kind == ResourceKind.Stone ? "nature.stone" : "nature.bush";
            v.Single = art.Create(id, parent).transform;
            if (v.Kind == ResourceKind.Wood && land.Climate.Frost > 0) ShaderNames.SetLook(v.Single.gameObject, 0, 0, new Color(1.2f, 1.25f, 1.35f));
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
            if (tree && v.Ranges.Length > 0 && amount >= v.Full)       // whole again: an anchor was taken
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
                    float swing = v.Kind == ResourceKind.Gold || v.Kind == ResourceKind.Stone ? 0.6f : 2.6f;
                    v.Single.rotation = Quaternion.Euler(done ? 0 : Mathf.Sin(v.Shake * 26) * v.Shake * swing, v.Yaw, 0);
                }
                if (done) moving.RemoveAt(i);
            }
        }

        /// For tests: groups of trees that show the full model now, and all groups.
        public (int, int) NearGroups { get { int n = 0; foreach (var g in groups) if (g.Near) n++; return (n, groups.Count); } }

        /// For tests: is this tree shown as part of a tile, as an own object, or not at all?
        public string ShownAs(int index) => views[index].InTile ? "tile" : views[index].Single != null ? "single" : "gone";
    }
}
