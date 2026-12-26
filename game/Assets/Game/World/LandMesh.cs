// The land as 64 pieces, 387,072 triangles: 16 pieces of 96 m with 1.33 m cells for the play area and its hills,
// then four rings of 12 pieces, each twice as coarse as the one before, to 3,072 m from the middle.
using System.Runtime.InteropServices;
using CM.Contracts;
using UnityEngine;
using UnityEngine.Rendering;

namespace CM.World
{
    internal static class LandMesh
    {
        public const int Pieces = 64;
        public const float Reach = 3072;        // half the width of the land
        const float Middle = LandShape.Area / 2, FirstHalf = 192;
        const int FineCells = 72, RingCells = 48;

        [StructLayout(LayoutKind.Sequential)]
        struct Vertex { public Vector3 Point, Normal; public ushort R, G, B, A; }

        static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Normal),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm16, 4)
        };

        public static void Build(LandShape land, Store store)
        {
            var parent = store.Group("Land");
            var material = store.Material(ShaderNames.Land);
            for (int iz = 0; iz < 4; iz++)
                for (int ix = 0; ix < 4; ix++)
                    Piece(land, store, parent, material, 0, -FirstHalf + ix * 96, -FirstHalf + iz * 96, 96, FineCells, FirstHalf, 4);
            float inner = FirstHalf;
            for (int ring = 1; ring <= 4; ring++, inner *= 2)
                for (int iz = 0; iz < 4; iz++)
                    for (int ix = 0; ix < 4; ix++)
                    {
                        if (ix > 0 && ix < 3 && iz > 0 && iz < 3) continue;
                        Piece(land, store, parent, material, ring, (ix - 2) * inner, (iz - 2) * inner, inner, RingCells, inner * 2, ring == 4 ? 0 : inner * 2 / RingCells);
                    }
        }

        // x0, z0 are measured from the middle of the land. next = cell size of the ring outside this one: border points that this
        // ring does not have are moved onto its points, so there is no gap between two rings.
        static void Piece(LandShape land, Store store, Transform parent, Material material, int ring, float x0, float z0, float size, int cells, float half, float next)
        {
            float cell = size / cells;
            int n = cells + 1, wide = n + 2;
            var h = new float[wide * wide];
            for (int z = 0; z < wide; z++)
                for (int x = 0; x < wide; x++)
                    h[z * wide + x] = land.Height(Middle + x0 + (x - 1) * cell, Middle + z0 + (z - 1) * cell);

            var vertices = new Vertex[n * n];
            var heights = new float[n * n];
            Vector3 low = Vector3.one * 1e9f, high = -low;
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    int k = (z + 1) * wide + x + 1;
                    float px = x0 + x * cell, pz = z0 + z * cell, y = h[k];
                    float l = h[k - 1], r = h[k + 1], d = h[k - wide], u = h[k + wide], around = (l + r + d + u) * 0.25f, e = cell;
                    bool edgeX = next > 0 && Mathf.Abs(Mathf.Abs(px) - half) < 0.01f, edgeZ = next > 0 && Mathf.Abs(Mathf.Abs(pz) - half) < 0.01f;
                    if (edgeX || edgeZ)
                    {
                        if (edgeX) pz = Mathf.Floor(pz / next + 0.499f) * next;
                        if (edgeZ) px = Mathf.Floor(px / next + 0.499f) * next;
                        e = next; float wx = Middle + px, wz = Middle + pz;
                        y = land.Height(wx, wz); l = land.Height(wx - e, wz); r = land.Height(wx + e, wz); d = land.Height(wx, wz - e); u = land.Height(wx, wz + e);
                    }
                    var normal = new Vector3(l - r, 2 * e, d - u).normalized;
                    Color c = land.Colour(Middle + px, Middle + pz, y, normal.y, (around - h[k]) / (cell * 0.12f), ring == 0);
                    var point = new Vector3(Middle + px, y, Middle + pz);
                    vertices[z * n + x] = new Vertex { Point = point, Normal = normal, R = Short(c.r), G = Short(c.g), B = Short(c.b), A = 0 };
                    heights[z * n + x] = y;
                    low = Vector3.Min(low, point); high = Vector3.Max(high, point);
                }

            var triangles = new ushort[cells * cells * 6];
            int t = 0;
            for (int z = 0; z < cells; z++)
                for (int x = 0; x < cells; x++)
                {
                    int a = z * n + x, b = a + 1, c = a + n, d = c + 1;
                    if (Mathf.Abs(heights[a] - heights[d]) <= Mathf.Abs(heights[b] - heights[c]))      // the diagonal follows crests
                    { Add(triangles, ref t, a, c, d); Add(triangles, ref t, a, d, b); }
                    else { Add(triangles, ref t, a, c, b); Add(triangles, ref t, b, c, d); }
                }

            var mesh = new Mesh { name = "Land " + ring, hideFlags = HideFlags.DontSave };
            mesh.SetVertexBufferParams(vertices.Length, Layout);
            mesh.SetVertexBufferData(vertices, 0, 0, vertices.Length);
            mesh.SetIndexBufferParams(triangles.Length, IndexFormat.UInt16);
            mesh.SetIndexBufferData(triangles, 0, 0, triangles.Length);
            mesh.subMeshCount = 1;
            var bounds = new Bounds(); bounds.SetMinMax(low, high);
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, triangles.Length) { bounds = bounds, vertexCount = vertices.Length }, MeshUpdateFlags.DontRecalculateBounds);
            mesh.bounds = bounds;
            store.Show(mesh, material, parent, false);
        }

        static void Add(ushort[] list, ref int t, int a, int b, int c) { list[t++] = (ushort)a; list[t++] = (ushort)b; list[t++] = (ushort)c; }
        static ushort Short(float v) => (ushort)(Mathf.Clamp01(v) * 65535);
    }
}
