// Brings a finished model inside its triangle limit (DESIGN.md 12.3). The recipes paint with small bevels and round rods;
// this step takes away the edges that can be seen least, one after the other, until the number is right.
// Edge collapse with error planes. Colours and normals stay with their faces, joints and bone weights stay with their point.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CM.Art
{
    internal static class Slim
    {
        /// care: point -> how important it is there (1 = normal, 3 = an error counts three times, 100 = do not touch).
        public static Model Fit(Model m, int limit, Func<Vector3, float> care = null)
        {
            var kits = new List<Kit>(); Collect(m, kits);
            int all = 0, fixedPart = 0; foreach (var k in kits) { all += k.Triangles; if (Small(k)) fixedPart += k.Triangles; }
            if (all <= limit) return m;
            float share = (limit - fixedPart) / (float)(all - fixedPart);
            foreach (var k in kits) if (!Small(k)) new Work(k, Mathf.FloorToInt(k.Triangles * share), care).Run();
            return m;
        }

        /// Lists of fewer triangles for far away, over the same points. wants = triangles of the whole model, from many to few.
        public static Model Steps(Model m, params int[] wants)
        {
            var kits = new List<Kit>(); Collect(m, kits); int all = 0; foreach (var k in kits) all += k.Triangles;
            foreach (var k in kits)
            {
                k.Far.Clear(); if (k.Triangles < 100) continue;
                var steps = new int[wants.Length]; for (int i = 0; i < steps.Length; i++) steps[i] = Mathf.Max(24, Mathf.FloorToInt(k.Triangles * Mathf.Min(1, wants[i] / (float)all)));
                new Work(k, steps[0], null).RunFar(steps);
            }
            return m;
        }

        // Little parts and lights keep their shape: a ball of light with corners looks broken.
        static bool Small(Kit k) => k.Triangles < 60 || k.Triangles < 700 && k.Tris[4].Count > 0;

        static void Collect(Model m, List<Kit> to) { if (m.Kit != null && m.Kit.Triangles > 0) to.Add(m.Kit); foreach (var c in m.Kids) Collect(c, to); }

        // Sum of squared distances to planes, weighted with the size of the faces.
        struct Planes
        {
            double xx, xy, xz, xw, yy, yz, yw, zz, zw, ww, size;
            public void Add(Vector3 n, float d, double w) { xx += w * n.x * n.x; xy += w * n.x * n.y; xz += w * n.x * n.z; xw += w * n.x * d; yy += w * n.y * n.y; yz += w * n.y * n.z; yw += w * n.y * d; zz += w * n.z * n.z; zw += w * n.z * d; ww += w * (double)d * d; size += w; }
            public void Add(in Planes o) { xx += o.xx; xy += o.xy; xz += o.xz; xw += o.xw; yy += o.yy; yz += o.yz; yw += o.yw; zz += o.zz; zw += o.zw; ww += o.ww; size += o.size; }
            /// Mean squared distance.
            public double At(Vector3 p)
            {
                double x = p.x, y = p.y, z = p.z;
                return size <= 0 ? 0 : Math.Max(0, xx * x * x + yy * y * y + zz * z * z + 2 * (xy * x * y + xz * x * z + yz * y * z + xw * x + yw * y + zw * z) + ww) / size;
            }
        }

        struct Spot : IEquatable<Spot>
        {
            public int X, Y, Z, Part;
            public bool Equals(Spot o) => X == o.X && Y == o.Y && Z == o.Z && Part == o.Part;
            public override bool Equals(object o) => o is Spot s && Equals(s);
            public override int GetHashCode() => unchecked(((X * 73856093 ^ Y * 19349663) + Z * 83492791) * 31 + Part);
        }

        struct Step { public double Cost; public int From, To, Age; }

        sealed class Work
        {
            readonly Kit kit; readonly Func<Vector3, float> care; readonly int target;
            int[] pt, wd, layer;                    // three per triangle: the point and the corner (= vertex with colour and normal); layer < 0 = gone
            Vector3[] place; int[] owner, age; List<int>[] around; Planes[] planes;
            readonly List<Step> heap = new List<Step>();
            int left;
            // The same numbers as in the kit, as plain arrays: this is by far the longest work at the start of the game.
            Vector3[] nor; Color[] col; int[] kind; float[] keeps; int[] mark; int stamp;
            Vector3[] flat; float[] size, shape;           // of each triangle as it is now

            public Work(Kit k, int want, Func<Vector3, float> c) { kit = k; target = want; care = c; }

            public void Run()
            {
                Read(); if (left <= target) return;
                Start(); Reduce(target); Write();
            }

            public void RunFar(int[] steps)
            {
                loose = 0.05f; Read(); Start(); var more = new Dictionary<long, int>();
                foreach (int want in steps) { Reduce(want); kit.Far.Add(Snap(more)); }
            }

            float loose = 0.35f;                    // how far a face may turn; far away more

            void Start()
            {
                for (int t = 0; t < layer.Length; t++) if (layer[t] >= 0 && layer[t] != 3) for (int e = 0; e < 3; e++)
                {
                    int a = pt[t * 3 + e], b = pt[t * 3 + (e + 1) % 3]; Push(a, b); bool twin = false;
                    foreach (int o in around[b]) if (o != t && layer[o] != 3 && (pt[o * 3] == b && pt[o * 3 + 1] == a || pt[o * 3 + 1] == b && pt[o * 3 + 2] == a || pt[o * 3 + 2] == b && pt[o * 3] == a)) { twin = true; break; }
                    if (!twin) Push(b, a);             // otherwise the triangle on the other side does it
                }
            }

            void Reduce(int want)
            {
                while (left > want && heap.Count > 0)
                {
                    Step s = Pop(); if (age[s.From] + age[s.To] != s.Age || age[s.From] < 0 || age[s.To] < 0) continue;
                    double now = Cost(s.From, s.To); if (now < 0) continue;
                    if (now > s.Cost * 1.02 + 1e-14) { Put(new Step { Cost = now, From = s.From, To = s.To, Age = s.Age }); continue; }
                    Collapse(s.From, s.To);
                }
            }

            // The triangles as they are now, as numbers of the points of the kit. A corner that moved away from its point becomes a new point.
            List<int>[] Snap(Dictionary<long, int> more)
            {
                var to = new List<int>[kit.Tris.Length]; for (int l = 0; l < to.Length; l++) to[l] = new List<int>();
                for (int t = 0; t < layer.Length; t++) if (layer[t] >= 0) for (int c = 0; c < 3; c++)
                {
                    int p = pt[t * 3 + c], w = wd[t * 3 + c];
                    if (kit.Pos[w] != place[p] && (kit.Pos[w] - place[p]).sqrMagnitude > 4e-9f)
                    {
                        long key = (long)p << 32 | (uint)w;
                        if (!more.TryGetValue(key, out int id))
                        {
                            more[key] = id = kit.Pos.Count; int o = owner[p]; Vector4 e = kit.Extra[w]; e.w = kit.Extra[o].w;
                            kit.Pos.Add(place[p]); kit.Nor.Add(kit.Nor[w]); kit.Col.Add(kit.Col[w]); kit.Uv.Add(kit.Uv[w]); kit.Extra.Add(e); kit.Tex.Add(kit.Tex[w]); kit.TexN.Add(kit.TexN[w]); kit.Keeps.Add(1);
                            if (kit.Unit) { kit.JointA.Add(kit.JointA[o]); kit.JointB.Add(kit.JointB[o]); } if (kit.Weights.Count > 0) kit.Weights.Add(kit.Weights[o]);
                        }
                        w = id;
                    }
                    to[layer[t]].Add(w);
                }
                return to;
            }

            void Read()
            {
                int n = kit.Triangles; pt = new int[n * 3]; wd = new int[n * 3]; layer = new int[n]; left = n; int at = 0;
                var ids = new Dictionary<Spot, int>(n * 2); var places = new List<Vector3>(); var owners = new List<int>();
                for (int l = 0; l < kit.Tris.Length; l++) for (int i = 0; i < kit.Tris[l].Count; i += 3)
                {
                    layer[at] = l;
                    for (int c = 0; c < 3; c++)
                    {
                        int v = kit.Tris[l][i + c]; Vector3 p = kit.Pos[v]; int part = l; if (kit.Unit) part += (int)(kit.JointB[v].w * 16); if (kit.Weights.Count > 0) part += (kit.Weights[v].boneIndex0 + 1) * 64;
                        var key = new Spot { X = (int)Math.Round(p.x * 5e4), Y = (int)Math.Round(p.y * 5e4), Z = (int)Math.Round(p.z * 5e4), Part = part };
                        if (!ids.TryGetValue(key, out int id)) { id = places.Count; ids[key] = id; places.Add(p); owners.Add(v); }
                        pt[at * 3 + c] = id; wd[at * 3 + c] = v;
                    }
                    if (pt[at * 3] == pt[at * 3 + 1] || pt[at * 3 + 1] == pt[at * 3 + 2] || pt[at * 3] == pt[at * 3 + 2]) { layer[at] = -1; left--; }
                    at++;
                }
                place = places.ToArray(); owner = owners.ToArray(); age = new int[place.Length]; planes = new Planes[place.Length]; around = new List<int>[place.Length]; for (int i = 0; i < around.Length; i++) around[i] = new List<int>(6);
                nor = kit.Nor.ToArray(); col = kit.Col.ToArray(); kind = new int[nor.Length]; for (int i = 0; i < kind.Length; i++) { Vector4 e = kit.Extra[i]; kind[i] = unchecked(e.x.GetHashCode() * 397 ^ e.y.GetHashCode() * 31 ^ (int)kit.Tex[i].w); }
                keeps = new float[place.Length]; for (int i = 0; i < keeps.Length; i++) keeps[i] = Math.Max(kit.Keeps[owner[i]], kit.Unit && loose < 0.1f && col[owner[i]].a < 0.5f ? 5 : 1);      // eyes that shine can be seen from far away
                mark = new int[place.Length]; flat = new Vector3[n]; size = new float[n]; shape = new float[n];
                for (int t = 0; t < n; t++)
                {
                    if (layer[t] < 0) continue; Measure(t); Vector3 no = flat[t]; float d = -Vector3.Dot(no, place[pt[t * 3]]);
                    for (int c = 0; c < 3; c++) { around[pt[t * 3 + c]].Add(t); planes[pt[t * 3 + c]].Add(no, d, size[t]); }
                }
                // Free edges and the edges of thin cloth hold their line.
                for (int t = 0; t < n; t++) if (layer[t] >= 0) for (int e = 0; e < 3; e++)
                {
                    int a = pt[t * 3 + e], b = pt[t * 3 + (e + 1) % 3], other = 0; bool back = false; Vector3 no = flat[t];
                    foreach (int o in around[a]) if (o != t && Has(o, b)) { other++; if (Vector3.Dot(no, flat[o]) < -0.7f) back = true; }
                    if (other == 1 && !back) continue; if (other > 1 && !back) continue;
                    Vector3 way = place[b] - place[a], side = Vector3.Cross(way, no).normalized; double w = way.sqrMagnitude * 2; float k = -Vector3.Dot(side, place[a]); planes[a].Add(side, k, w); planes[b].Add(side, k, w);
                }
            }

            bool Has(int t, int p) => pt[t * 3] == p || pt[t * 3 + 1] == p || pt[t * 3 + 2] == p;

            // Normal, size and shape of a triangle with these corners. Shape: 1 = all sides equal, 0 = a line.
            static void Look(in Vector3 a, in Vector3 b, in Vector3 c, out float nx, out float ny, out float nz, out float size, out float shape)
            {
                float ux = b.x - a.x, uy = b.y - a.y, uz = b.z - a.z, vx = c.x - a.x, vy = c.y - a.y, vz = c.z - a.z, wx = c.x - b.x, wy = c.y - b.y, wz = c.z - b.z;
                nx = uy * vz - uz * vy; ny = uz * vx - ux * vz; nz = ux * vy - uy * vx; float len = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz), sides = ux * ux + uy * uy + uz * uz + vx * vx + vy * vy + vz * vz + wx * wx + wy * wy + wz * wz;
                size = len * 0.5f; shape = sides <= 0 ? 0 : 3.4641f * len / sides; if (len > 1e-12f) { float k = 1 / len; nx *= k; ny *= k; nz *= k; } else nx = ny = nz = 0;
            }

            void Measure(int t) { Look(place[pt[t * 3]], place[pt[t * 3 + 1]], place[pt[t * 3 + 2]], out float x, out float y, out float z, out size[t], out shape[t]); flat[t] = new Vector3(x, y, z); }

            readonly List<int> near = new List<int>();

            // Corners of the triangles that have both ends of an edge: first at u, then at v.
            int[] pair = new int[16]; int pairs;

            void FindPairs(int u, int v)
            {
                pairs = 0; var list = around[u];
                for (int i = 0; i < list.Count; i++)
                {
                    int t = list[i] * 3, cu = pt[t] == u ? 0 : pt[t + 1] == u ? 1 : 2, cv = pt[t] == v ? 0 : pt[t + 1] == v ? 1 : pt[t + 2] == v ? 2 : -1; if (cv < 0) continue;
                    if (pairs * 2 + 2 > pair.Length) Array.Resize(ref pair, pair.Length * 2); pair[pairs * 2] = wd[t + cu]; pair[pairs * 2 + 1] = wd[t + cv]; pairs++;
                }
            }

            // Price of moving the point u onto v. Below 0 = not allowed.
            double Cost(int u, int v)
            {
                double k = Math.Max(keeps[u], keeps[v]); Vector3 to = place[v]; if (care != null) k = Math.Max(kit.Keeps[owner[u]], kit.Keeps[owner[v]]) * Math.Max(care(place[u]), care(to)); if (k >= 100) return -1;
                FindPairs(u, v); if (pairs == 0) return -1;
                // Points next to both ends that are not in a shared triangle: the surface would grow together.
                var mine = around[u]; int here = ++stamp;
                for (int i = 0; i < mine.Count; i++) { int t = mine[i] * 3; if (pt[t] == v || pt[t + 1] == v || pt[t + 2] == v) continue; if (layer[mine[i]] == 3) return -1; mark[pt[t]] = here; mark[pt[t + 1]] = here; mark[pt[t + 2]] = here; }
                for (int i = 0; i < mine.Count; i++) { int t = mine[i] * 3; if (pt[t] != v && pt[t + 1] != v && pt[t + 2] != v) continue; mark[pt[t]] = 0; mark[pt[t + 1]] = 0; mark[pt[t + 2]] = 0; }
                mark[u] = 0; var others = around[v]; for (int i = 0; i < others.Count; i++) { int t = others[i] * 3; if (mark[pt[t]] == here || mark[pt[t + 1]] == here || mark[pt[t + 2]] == here) return -1; }
                double seen = 0;
                for (int i = 0; i < mine.Count; i++)
                {
                    int f = mine[i], t = f * 3, p0 = pt[t], p1 = pt[t + 1], p2 = pt[t + 2]; if (p0 == v || p1 == v || p2 == v) continue;
                    int corner = p0 == u ? 0 : p1 == u ? 1 : 2; Look(corner == 0 ? to : place[p0], corner == 1 ? to : place[p1], corner == 2 ? to : place[p2], out float x, out float y, out float z, out float s1, out float form); Vector3 before = flat[f];
                    if (s1 < 1e-11f || before.x * x + before.y * y + before.z * z < loose) return -1;
                    if (form < 0.04f && form < 0.7f * shape[f]) return -1;
                    int w = wd[t + corner], next = Partner(w);
                    if (next < 0) { seen += s1 * 0.002; continue; }
                    Color a = col[w], b = col[next]; float r = a.r - b.r, g = a.g - b.g, l = a.b - b.b, e = a.a - b.a; double dc = r * r + g * g + l * l + e * e, dn = 0;
                    if (Alike(w, next)) { Vector3 m = nor[w], q = nor[next]; float dx = m.x - q.x, dy = m.y - q.y, dz = m.z - q.z; dn = dx * dx + dy * dy + dz * dz; }
                    seen += s1 * (0.010 * dn + 0.15 * dc);
                }
                double cost = planes[u].At(to) + seen + 1e-5 * (place[u] - to).sqrMagnitude;
                return cost * k * k;
            }

            // The corner at v that belongs to the same face as the corner w at u. FindPairs(u, v) comes first.
            int Partner(int w)
            {
                for (int i = 0; i < pairs; i++) if (pair[i * 2] == w) return pair[i * 2 + 1];
                for (int i = 0; i < pairs; i++) if (Alike(pair[i * 2], w)) return pair[i * 2 + 1];
                return -1;
            }

            bool Alike(int a, int b) { if (kind[a] != kind[b]) return false; Vector3 m = nor[a], n = nor[b]; float d = col[a].a - col[b].a; return m.x * n.x + m.y * n.y + m.z * n.z > 0.78f && d < 0.2f && d > -0.2f; }

            readonly List<(int, int)> change = new List<(int, int)>();

            void Collapse(int u, int v)
            {
                // First find the new corners, then change the triangles.
                change.Clear(); FindPairs(u, v);
                foreach (int t in around[u]) { if (Has(t, v)) continue; int c = pt[t * 3] == u ? 0 : pt[t * 3 + 1] == u ? 1 : 2, w = wd[t * 3 + c], next = Partner(w); if (next >= 0 && Alike(w, next)) change.Add((t * 3 + c, next)); }
                foreach (int t in around[u])
                {
                    if (Has(t, v)) { layer[t] = -1; left--; for (int c = 0; c < 3; c++) if (pt[t * 3 + c] != u) around[pt[t * 3 + c]].Remove(t); continue; }
                    for (int c = 0; c < 3; c++) if (pt[t * 3 + c] == u) pt[t * 3 + c] = v; around[v].Add(t); Measure(t);
                }
                foreach (var (at, w) in change) wd[at] = w;
                planes[v].Add(planes[u]); around[u].Clear(); age[u] = -1; age[v]++;
                near.Clear(); int here = ++stamp; mark[v] = here; foreach (int t in around[v]) for (int c = 0; c < 3; c++) { int q = pt[t * 3 + c]; if (mark[q] != here) { mark[q] = here; near.Add(q); } }
                for (int i = 0; i < near.Count; i++) { Push(near[i], v); Push(v, near[i]); }
            }

            void Push(int a, int b) { double c = Cost(a, b); if (c >= 0) Put(new Step { Cost = c, From = a, To = b, Age = age[a] + age[b] }); }

            void Put(Step s) { int i = heap.Count; heap.Add(s); while (i > 0) { int up = (i - 1) / 2; if (heap[up].Cost <= s.Cost) break; heap[i] = heap[up]; i = up; } heap[i] = s; }

            Step Pop()
            {
                Step top = heap[0], s = heap[heap.Count - 1]; heap.RemoveAt(heap.Count - 1); int n = heap.Count; if (n == 0) return top; int i = 0;
                while (true) { int c = i * 2 + 1; if (c >= n) break; if (c + 1 < n && heap[c + 1].Cost < heap[c].Cost) c++; if (heap[c].Cost >= s.Cost) break; heap[i] = heap[c]; i = c; }
                heap[i] = s; return top;
            }

            void Write()
            {
                var pos = new List<Vector3>(); var nor = new List<Vector3>(); var col = new List<Color>(); var uv = new List<Vector2>(); var ex = new List<Vector4>(); var ja = new List<Vector4>(); var jb = new List<Vector4>(); var bw = new List<BoneWeight>(); var tx = new List<Vector4>(); var tn = new List<Vector3>();
                var ids = new Dictionary<long, int>(left * 2); foreach (var l in kit.Tris) l.Clear();
                for (int t = 0; t < layer.Length; t++)
                {
                    if (layer[t] < 0) continue;
                    for (int c = 0; c < 3; c++)
                    {
                        int p = pt[t * 3 + c], w = wd[t * 3 + c]; long key = (long)p << 32 | (uint)w;
                        if (!ids.TryGetValue(key, out int id))
                        {
                            id = pos.Count; ids[key] = id; int o = owner[p]; Vector4 e = kit.Extra[w]; e.w = kit.Extra[o].w;
                            pos.Add(place[p]); nor.Add(kit.Nor[w]); col.Add(kit.Col[w]); uv.Add(kit.Uv[w]); ex.Add(e); tx.Add(kit.Tex[w]); tn.Add(kit.TexN[w]); if (kit.Unit) { ja.Add(kit.JointA[o]); jb.Add(kit.JointB[o]); } if (kit.Weights.Count > 0) bw.Add(kit.Weights[o]);
                        }
                        kit.Tris[layer[t]].Add(id);
                    }
                }
                Set(kit.Pos, pos); Set(kit.Nor, nor); Set(kit.Col, col); Set(kit.Uv, uv); Set(kit.Extra, ex); Set(kit.Tex, tx); Set(kit.TexN, tn); Set(kit.JointA, ja); Set(kit.JointB, jb); Set(kit.Weights, bw); kit.Keeps.Clear(); foreach (var _ in pos) kit.Keeps.Add(1);
            }

            static void Set<T>(List<T> to, List<T> from) { to.Clear(); to.AddRange(from); }
        }
    }
}
