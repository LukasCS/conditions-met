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

        struct Step { public double Cost; public int From, To, Age; }

        sealed class Work
        {
            readonly Kit kit; readonly Func<Vector3, float> care; readonly int target;
            int[] pt, wd, layer;                    // three per triangle: the point and the corner (= vertex with colour and normal); layer < 0 = gone
            Vector3[] place; int[] owner, age; List<int>[] around; Planes[] planes;
            readonly List<Step> heap = new List<Step>();
            int left;

            public Work(Kit k, int want, Func<Vector3, float> c) { kit = k; target = want; care = c; }

            public void Run()
            {
                Read(); if (left <= target) return;
                for (int t = 0; t < layer.Length; t++) if (layer[t] != 3) for (int e = 0; e < 3; e++) { int a = pt[t * 3 + e], b = pt[t * 3 + (e + 1) % 3]; Push(a, b); Push(b, a); }
                while (left > target && heap.Count > 0)
                {
                    Step s = Pop(); if (age[s.From] + age[s.To] != s.Age || age[s.From] < 0 || age[s.To] < 0) continue;
                    double now = Cost(s.From, s.To); if (now < 0) continue;
                    if (now > s.Cost * 1.02 + 1e-14) { Put(new Step { Cost = now, From = s.From, To = s.To, Age = s.Age }); continue; }
                    Collapse(s.From, s.To);
                }
                Write();
            }

            void Read()
            {
                int n = kit.Triangles; pt = new int[n * 3]; wd = new int[n * 3]; layer = new int[n]; left = n; int at = 0;
                var ids = new Dictionary<(int, int, int, int, int), int>(); var places = new List<Vector3>(); var owners = new List<int>();
                for (int l = 0; l < kit.Tris.Length; l++) for (int i = 0; i < kit.Tris[l].Count; i += 3)
                {
                    layer[at] = l;
                    for (int c = 0; c < 3; c++)
                    {
                        int v = kit.Tris[l][i + c]; Vector3 p = kit.Pos[v]; int part = l; if (kit.Unit) part += (int)(kit.JointB[v].w * 16); if (kit.Weights.Count > 0) part += (kit.Weights[v].boneIndex0 + 1) * 64;
                        var key = ((int)Math.Round(p.x * 5e4), (int)Math.Round(p.y * 5e4), (int)Math.Round(p.z * 5e4), part, 0);
                        if (!ids.TryGetValue(key, out int id)) { id = places.Count; ids[key] = id; places.Add(p); owners.Add(v); }
                        pt[at * 3 + c] = id; wd[at * 3 + c] = v;
                    }
                    if (pt[at * 3] == pt[at * 3 + 1] || pt[at * 3 + 1] == pt[at * 3 + 2] || pt[at * 3] == pt[at * 3 + 2]) { layer[at] = -1; left--; }
                    at++;
                }
                place = places.ToArray(); owner = owners.ToArray(); age = new int[place.Length]; planes = new Planes[place.Length]; around = new List<int>[place.Length]; for (int i = 0; i < around.Length; i++) around[i] = new List<int>(6);
                for (int t = 0; t < n; t++)
                {
                    if (layer[t] < 0) continue; Vector3 no = Normal(t, -1, default, out float size); float d = -Vector3.Dot(no, place[pt[t * 3]]);
                    for (int c = 0; c < 3; c++) { around[pt[t * 3 + c]].Add(t); planes[pt[t * 3 + c]].Add(no, d, size); }
                }
                // Free edges and the edges of thin cloth hold their line.
                for (int t = 0; t < n; t++) if (layer[t] >= 0) for (int e = 0; e < 3; e++)
                {
                    int a = pt[t * 3 + e], b = pt[t * 3 + (e + 1) % 3], other = 0; bool back = false; Vector3 no = Normal(t, -1, default, out float size);
                    foreach (int o in around[a]) if (o != t && Has(o, b)) { other++; if (Vector3.Dot(no, Normal(o, -1, default, out _)) < -0.7f) back = true; }
                    if (other == 1 && !back) continue; if (other > 1 && !back) continue;
                    Vector3 way = place[b] - place[a], side = Vector3.Cross(way, no).normalized; double w = way.sqrMagnitude * 2; float k = -Vector3.Dot(side, place[a]); planes[a].Add(side, k, w); planes[b].Add(side, k, w);
                }
            }

            bool Has(int t, int p) => pt[t * 3] == p || pt[t * 3 + 1] == p || pt[t * 3 + 2] == p;

            // Normal and size of a triangle; the point 'moved' is thought to be at 'to'.
            Vector3 Normal(int t, int moved, Vector3 to, out float size)
            {
                Vector3 a = pt[t * 3] == moved ? to : place[pt[t * 3]], b = pt[t * 3 + 1] == moved ? to : place[pt[t * 3 + 1]], c = pt[t * 3 + 2] == moved ? to : place[pt[t * 3 + 2]];
                Vector3 n = Vector3.Cross(b - a, c - a); float len = n.magnitude; size = len * 0.5f; return len > 1e-12f ? n / len : Vector3.zero;
            }

            static float Shape(Vector3 a, Vector3 b, Vector3 c) { float s = (a - b).sqrMagnitude + (b - c).sqrMagnitude + (c - a).sqrMagnitude; return s <= 0 ? 0 : 3.4641f * Vector3.Cross(b - a, c - a).magnitude / s; }

            static float Far(Color a, Color b) { float r = a.r - b.r, g = a.g - b.g, l = a.b - b.b, e = a.a - b.a; return Mathf.Sqrt(r * r + g * g + l * l + e * e); }

            readonly List<int> near = new List<int>();

            // Price of moving the point u onto v. Below 0 = not allowed.
            double Cost(int u, int v)
            {
                int shared = 0; near.Clear(); Vector3 to = place[v]; float rest = 0;
                foreach (int t in around[u]) if (Has(t, v)) shared++; else for (int c = 0; c < 3; c++) { int q = pt[t * 3 + c]; if (q != u && !near.Contains(q)) near.Add(q); }
                if (shared == 0) return -1;
                // Points next to both ends that are not in a shared triangle: the surface would grow together.
                int common = 0; foreach (int t in around[u]) if (Has(t, v)) for (int c = 0; c < 3; c++) { int q = pt[t * 3 + c]; if (q != u && q != v) near.Remove(q); }
                foreach (int q in near) foreach (int t in around[v]) if (Has(t, q)) { common++; break; }
                if (common > 0) return -1;
                double seen = 0;
                foreach (int t in around[u])
                {
                    if (Has(t, v)) continue; if (layer[t] == 3) return -1;
                    Vector3 before = Normal(t, -1, default, out float s0), after = Normal(t, u, to, out float s1);
                    if (s1 < 1e-11f || Vector3.Dot(before, after) < 0.35f) return -1;
                    Vector3 a = pt[t * 3] == u ? to : place[pt[t * 3]], b = pt[t * 3 + 1] == u ? to : place[pt[t * 3 + 1]], c = pt[t * 3 + 2] == u ? to : place[pt[t * 3 + 2]];
                    float shape = Shape(a, b, c); if (shape < 0.04f && shape < 0.7f * Shape(place[pt[t * 3]], place[pt[t * 3 + 1]], place[pt[t * 3 + 2]])) return -1;
                    int corner = pt[t * 3] == u ? 0 : pt[t * 3 + 1] == u ? 1 : 2, w = wd[t * 3 + corner], next = Partner(u, v, w); rest += s1;
                    if (next < 0) { seen += s1 * 0.002; continue; }
                    float dn = (kit.Nor[w] - kit.Nor[next]).magnitude, dc = Far(kit.Col[w], kit.Col[next]); if (!Alike(w, next)) dn = 0;
                    seen += s1 * (0.010 * dn * dn + 0.15 * dc * dc);
                }
                double cost = planes[u].At(to) + seen + 1e-5 * (place[u] - to).sqrMagnitude;
                double k = Math.Max(kit.Keeps[owner[u]], kit.Keeps[owner[v]]); if (care != null) k *= Math.Max(care(place[u]), care(to));
                return k >= 100 ? -1 : cost * k * k;
            }

            // The corner at v that belongs to the same face as the corner w at u.
            int Partner(int u, int v, int w)
            {
                foreach (int t in around[u]) { int cu = -1, cv = -1; for (int c = 0; c < 3; c++) { if (pt[t * 3 + c] == u) cu = c; else if (pt[t * 3 + c] == v) cv = c; } if (cv >= 0 && wd[t * 3 + cu] == w) return wd[t * 3 + cv]; }
                foreach (int t in around[u]) { int cu = -1, cv = -1; for (int c = 0; c < 3; c++) { if (pt[t * 3 + c] == u) cu = c; else if (pt[t * 3 + c] == v) cv = c; } if (cv >= 0 && Alike(wd[t * 3 + cu], w)) return wd[t * 3 + cv]; }
                return -1;
            }

            bool Alike(int a, int b) => Vector3.Dot(kit.Nor[a], kit.Nor[b]) > 0.78f && kit.Extra[a].x == kit.Extra[b].x && kit.Extra[a].y == kit.Extra[b].y && Mathf.Abs(kit.Col[a].a - kit.Col[b].a) < 0.2f;

            readonly List<(int, int)> change = new List<(int, int)>();

            void Collapse(int u, int v)
            {
                // First find the new corners, then change the triangles.
                change.Clear();
                foreach (int t in around[u]) { if (Has(t, v)) continue; int c = pt[t * 3] == u ? 0 : pt[t * 3 + 1] == u ? 1 : 2, w = wd[t * 3 + c], next = Partner(u, v, w); if (next >= 0 && Alike(w, next)) change.Add((t * 3 + c, next)); }
                foreach (int t in around[u])
                {
                    if (Has(t, v)) { layer[t] = -1; left--; for (int c = 0; c < 3; c++) if (pt[t * 3 + c] != u) around[pt[t * 3 + c]].Remove(t); continue; }
                    for (int c = 0; c < 3; c++) if (pt[t * 3 + c] == u) pt[t * 3 + c] = v; around[v].Add(t);
                }
                foreach (var (at, w) in change) wd[at] = w;
                planes[v].Add(planes[u]); around[u].Clear(); age[u] = -1; age[v]++;
                near.Clear(); foreach (int t in around[v]) for (int c = 0; c < 3; c++) { int q = pt[t * 3 + c]; if (q != v && !near.Contains(q)) near.Add(q); }
                foreach (int q in near.ToArray()) { Push(q, v); Push(v, q); }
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
                var pos = new List<Vector3>(); var nor = new List<Vector3>(); var col = new List<Color>(); var uv = new List<Vector2>(); var ex = new List<Vector4>(); var ja = new List<Vector4>(); var jb = new List<Vector4>(); var bw = new List<BoneWeight>();
                var ids = new Dictionary<long, int>(); foreach (var l in kit.Tris) l.Clear();
                for (int t = 0; t < layer.Length; t++)
                {
                    if (layer[t] < 0) continue;
                    for (int c = 0; c < 3; c++)
                    {
                        int p = pt[t * 3 + c], w = wd[t * 3 + c]; long key = (long)p << 32 | (uint)w;
                        if (!ids.TryGetValue(key, out int id))
                        {
                            id = pos.Count; ids[key] = id; int o = owner[p]; Vector4 e = kit.Extra[w]; e.w = kit.Extra[o].w;
                            pos.Add(place[p]); nor.Add(kit.Nor[w]); col.Add(kit.Col[w]); uv.Add(kit.Uv[w]); ex.Add(e); if (kit.Unit) { ja.Add(kit.JointA[o]); jb.Add(kit.JointB[o]); } if (kit.Weights.Count > 0) bw.Add(kit.Weights[o]);
                        }
                        kit.Tris[layer[t]].Add(id);
                    }
                }
                Set(kit.Pos, pos); Set(kit.Nor, nor); Set(kit.Col, col); Set(kit.Uv, uv); Set(kit.Extra, ex); Set(kit.JointA, ja); Set(kit.JointB, jb); Set(kit.Weights, bw); kit.Keeps.Clear(); foreach (var _ in pos) kit.Keeps.Add(1);
            }

            static void Set<T>(List<T> to, List<T> from) { to.Clear(); to.AddRange(from); }
        }
    }
}
