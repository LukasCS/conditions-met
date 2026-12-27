// The land as 20 pieces, 387,072 triangles: 4 pieces of 192 m with 1.33 m cells for the play area and its hills, then four rings of
// 4 long pieces, each ring twice as coarse as the one before, to 3,072 m from the middle. The points are worked out by a few threads.
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace CM.World
{
    internal static class LandMesh
    {
        public const int Pieces = 20;
        public const float Reach = 3072;        // half the width of the land
        const float Middle = LandShape.Area / 2, FirstHalf = 192;
        const int FineCells = 144, RingCells = 48;

        [StructLayout(LayoutKind.Sequential)]
        struct Vertex { public Vector3 Point, Normal; public ushort R, G, B, A; public byte Path, Rock, Floor, Shore; }

        static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Normal),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm16, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm8, 4)
        };

        sealed class Piece
        {
            public int Ring, CellsX, CellsZ; public float X0, Z0, Cell, Half, Next;
            public Vertex[] Vertices; public ushort[] Triangles; public float[] Around, Heights; public Bounds Bounds;
        }

        // The sizes are the same for every land, so the arrays (about 11 MB) are made once and used again.
        static Piece[] kept;

        /// Not more than four threads: the computer belongs to others too.
        public static ParallelOptions Few => new ParallelOptions { MaxDegreeOfParallelism = Mathf.Clamp(System.Environment.ProcessorCount / 4, 1, 4) };

        public static void Build(LandShape land, Store store)
        {
            var pieces = new Piece[Pieces]; int n = 0;
            for (int iz = 0; iz < 2; iz++)
                for (int ix = 0; ix < 2; ix++)
                    pieces[n++] = new Piece { CellsX = FineCells, CellsZ = FineCells, X0 = (ix - 1) * FirstHalf, Z0 = (iz - 1) * FirstHalf, Cell = FirstHalf / FineCells, Half = FirstHalf, Next = 4 };
            float inner = FirstHalf;
            for (int ring = 1; ring <= 4; ring++, inner *= 2)
            {
                float cell = inner / RingCells, half = inner * 2, next = ring == 4 ? 0 : half / RingCells;
                Piece Part(float x0, float z0, int cx, int cz) => new Piece { Ring = ring, CellsX = cx, CellsZ = cz, X0 = x0, Z0 = z0, Cell = cell, Half = half, Next = next };
                // like the blades of a windmill: each piece is three times as long as it is wide
                pieces[n++] = Part(-half, -half, RingCells * 3, RingCells); pieces[n++] = Part(inner, -half, RingCells, RingCells * 3);
                pieces[n++] = Part(-inner, inner, RingCells * 3, RingCells); pieces[n++] = Part(-half, -inner, RingCells, RingCells * 3);
            }
            if (kept != null) for (int i = 0; i < Pieces; i++) { pieces[i].Vertices = kept[i].Vertices; pieces[i].Triangles = kept[i].Triangles; pieces[i].Around = kept[i].Around; pieces[i].Heights = kept[i].Heights; }
            Parallel.ForEach(pieces, Few, p => Work(land, p)); kept = pieces;

            var parent = store.Group("Land"); var material = Material(land, store);
            foreach (var p in pieces)
            {
                var mesh = new Mesh { name = "Land " + p.Ring, hideFlags = HideFlags.DontSave };
                mesh.SetVertexBufferParams(p.Vertices.Length, Layout);
                mesh.SetVertexBufferData(p.Vertices, 0, 0, p.Vertices.Length);
                mesh.SetIndexBufferParams(p.Triangles.Length, IndexFormat.UInt16);
                mesh.SetIndexBufferData(p.Triangles, 0, 0, p.Triangles.Length);
                mesh.subMeshCount = 1;
                mesh.SetSubMesh(0, new SubMeshDescriptor(0, p.Triangles.Length) { bounds = p.Bounds, vertexCount = p.Vertices.Length }, MeshUpdateFlags.DontRecalculateBounds);
                mesh.bounds = p.Bounds;
                store.Show(mesh, material, parent, false);
            }
        }

        static Material Material(LandShape land, Store store)
        {
            var look = land.Climate; var m = store.Material("CM/Terrain");
            var coats = new[] { look.Cover, look.Path, look.Rock, look.Floor, look.Shore };
            for (int i = 0; i < 5; i++)
            {
                Color c = coats[i].Colour; c.a = coats[i].Gloss;
                m.SetColor("_Colour" + i, c);
                m.SetVector("_Info" + i, new Vector4((int)coats[i].Paint, 1 / coats[i].Tile, coats[i].Slope, i == 2 ? 1 : 0));
            }
            m.SetColor("_SnowColour", ClimateLook.Rgb(0xBAC6D9)); m.SetVector("_SnowRule", new Vector4(look.SnowFrom, look.SnowTo, look.SnowFlat, 0));
            m.SetVector("_Water", new Vector4(LandShape.WaterLevel, land.HasRiver || land.HasLake ? 1 : 0, 0, 0));
            return m;
        }

        // X0, Z0 are measured from the middle of the land. Next = cell size of the ring outside this one: border points that this
        // ring does not have are moved onto its points, so there is no gap between two rings.
        static void Work(LandShape land, Piece p)
        {
            float cell = p.Cell;
            int nx = p.CellsX + 1, nz = p.CellsZ + 1, wide = nx + 2;
            var h = p.Around ??= new float[wide * (nz + 2)];
            for (int z = 0; z < nz + 2; z++)
                for (int x = 0; x < wide; x++)
                    h[z * wide + x] = land.Height(Middle + p.X0 + (x - 1) * cell, Middle + p.Z0 + (z - 1) * cell);

            var vertices = p.Vertices ??= new Vertex[nx * nz];
            var heights = p.Heights ??= new float[nx * nz];
            Vector3 low = Vector3.one * 1e9f, high = -low;
            for (int z = 0; z < nz; z++)
                for (int x = 0; x < nx; x++)
                {
                    int k = (z + 1) * wide + x + 1;
                    float px = p.X0 + x * cell, pz = p.Z0 + z * cell, y = h[k];
                    float l = h[k - 1], r = h[k + 1], d = h[k - wide], u = h[k + wide], around = (l + r + d + u) * 0.25f, e = cell;
                    bool edgeX = p.Next > 0 && Mathf.Abs(Mathf.Abs(px) - p.Half) < 0.01f, edgeZ = p.Next > 0 && Mathf.Abs(Mathf.Abs(pz) - p.Half) < 0.01f;
                    if (edgeX || edgeZ)
                    {
                        if (edgeX) pz = Mathf.Floor(pz / p.Next + 0.499f) * p.Next;
                        if (edgeZ) px = Mathf.Floor(px / p.Next + 0.499f) * p.Next;
                        e = p.Next; float wx = Middle + px, wz = Middle + pz;
                        y = land.Height(wx, wz); l = land.Height(wx - e, wz); r = land.Height(wx + e, wz); d = land.Height(wx, wz - e); u = land.Height(wx, wz + e);
                    }
                    var normal = new Vector3(l - r, 2 * e, d - u).normalized;
                    var s = land.Ground(Middle + px, Middle + pz, y, normal.y, (around - h[k]) / (cell * 0.12f), p.Ring == 0);
                    var point = new Vector3(Middle + px, y, Middle + pz);
                    vertices[z * nx + x] = new Vertex { Point = point, Normal = normal, R = Short(s.Tint.r / 4), G = Short(s.Tint.g / 4), B = Short(s.Tint.b / 4), A = 65535, Path = Byte(s.Path), Rock = Byte(s.Rock), Floor = Byte(s.Floor), Shore = Byte(s.Shore) };
                    heights[z * nx + x] = y;
                    low = Vector3.Min(low, point); high = Vector3.Max(high, point);
                }

            var triangles = p.Triangles ??= new ushort[p.CellsX * p.CellsZ * 6];
            int t = 0;
            // small squares of 24 cells, one after the other, so that the graphics card finds neighbouring points in its memory
            const int block = 24;
            for (int bz = 0; bz < p.CellsZ; bz += block)
                for (int bx = 0; bx < p.CellsX; bx += block)
                    for (int z = bz; z < bz + block; z++)
                        for (int x = bx; x < bx + block; x++)
                        {
                            int a = z * nx + x, b = a + 1, c = a + nx, d = c + 1;
                            if (Mathf.Abs(heights[a] - heights[d]) <= Mathf.Abs(heights[b] - heights[c]))      // the diagonal follows crests
                            { Add(triangles, ref t, a, c, d); Add(triangles, ref t, a, d, b); }
                            else { Add(triangles, ref t, a, c, b); Add(triangles, ref t, b, c, d); }
                        }
            p.Bounds.SetMinMax(low, high);
        }

        static void Add(ushort[] list, ref int t, int a, int b, int c) { list[t++] = (ushort)a; list[t++] = (ushort)b; list[t++] = (ushort)c; }
        static ushort Short(float v) => (ushort)(Mathf.Clamp01(v) * 65535);
        static byte Byte(float v) => (byte)(Mathf.Clamp01(v) * 255 + 0.5f);
    }
}
