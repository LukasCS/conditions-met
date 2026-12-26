// One mesh that is filled again in every frame: marks on the ground, sparks, lines. One draw call, no memory made per frame.
using System.Runtime.InteropServices;
using CM.Contracts;
using CM.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace CM.Battle
{
    internal enum Mark { Solid = 0, Spot = 1, Ring = 2, Line = 3, Footprint = 4, WindCone = 5, Streak = 6, Area = 7 }

    internal sealed class QuadBatch
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Vertex { public Vector3 Position; public Color32 Color; public Vector4 Shape; public Vector2 More; }

        static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 2)
        };
        const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;

        readonly Vertex[] vertices;
        readonly Mesh mesh;
        readonly Material material;
        readonly int capacity;
        int count, shown = -1;

        public readonly GameObject Object;
        /// The world for marks that lie on the ground.
        public IValleyWorld World;
        public int Count => count;

        public QuadBatch(string name, Transform parent, int capacity, int queueOffset, float depthPush)
        {
            this.capacity = capacity;
            vertices = new Vertex[capacity * 4];
            mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            mesh.SetVertexBufferParams(vertices.Length, Layout);
            mesh.SetIndexBufferParams(capacity * 6, IndexFormat.UInt32);
            var indices = new uint[capacity * 6];
            for (uint q = 0; q < capacity; q++)
            {
                uint i = q * 6, v = q * 4;
                indices[i] = v; indices[i + 1] = v + 1; indices[i + 2] = v + 2;
                indices[i + 3] = v; indices[i + 4] = v + 2; indices[i + 5] = v + 3;
            }
            mesh.SetIndexBufferData(indices, 0, 0, indices.Length, Quiet);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20000);
            material = new Material(Resources.Load<Shader>("CMBattleMark")) { hideFlags = HideFlags.DontSave };
            material.SetFloat("_Push", depthPush);
            material.renderQueue = 3000 + queueOffset;
            Object = new GameObject(name);
            Object.transform.SetParent(parent, false);
            Object.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = Object.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        public void Clear() { count = 0; }

        /// Sends the quads to the graphics card. Call it once per frame, after all marks were added.
        public void Send()
        {
            if (count > 0) mesh.SetVertexBufferData(vertices, 0, 0, count * 4, 0, Quiet);
            if (count == shown) return;
            mesh.subMeshCount = 1;
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, count * 6), Quiet);
            shown = count;
        }

        public void Destroy() { Things.Remove(mesh); Things.Remove(material); if (Object != null) Things.Remove(Object); }

        void Put(int index, Vector3 position, float u, float v, Color32 color, Mark mark, float a, float b, float glow)
        {
            ref Vertex x = ref vertices[index];
            x.Position = position; x.Color = color;
            x.Shape = new Vector4(u, v, (int)mark, a);
            x.More = new Vector2(b, glow);
        }

        /// Four corners in order around the quad. uv: (u0,v0) (u1,v0) (u1,v1) (u0,v1).
        public void Quad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Rect uv, Color32 color, Mark mark, float a = 0, float b = 0, float glow = 0)
        {
            if (count >= capacity) return;
            int i = count++ * 4;
            Put(i, p0, uv.xMin, uv.yMin, color, mark, a, b, glow);
            Put(i + 1, p1, uv.xMax, uv.yMin, color, mark, a, b, glow);
            Put(i + 2, p2, uv.xMax, uv.yMax, color, mark, a, b, glow);
            Put(i + 3, p3, uv.xMin, uv.yMax, color, mark, a, b, glow);
        }

        static readonly Rect Full = new Rect(-1, -1, 2, 2);

        /// A flat mark in the air, in the plane of the two axes (their length is the half size).
        public void Plane(Vector3 centre, Vector3 x, Vector3 y, Color32 color, Mark mark, float a = 0, float b = 0, float glow = 0)
            => Quad(centre - x - y, centre + x - y, centre + x + y, centre - x + y, Full, color, mark, a, b, glow);

        Vector3 Ground(float x, float z, float lift)
        {
            Vector3 p = World.ToWorld(new V2(x, z));
            p.y += lift;
            return p;
        }

        /// A round or square mark that follows the ground. Big ones are cut into cells of about 2 m.
        public void OnGround(V2 centre, float radius, Color32 color, Mark mark, float a = 0, float b = 0, float glow = 0, float lift = 0.14f)
        {
            int cells = Mathf.Clamp(Mathf.CeilToInt(radius * 2 / 2.2f), 1, 10);
            float size = 2f / cells;
            for (int j = 0; j < cells; j++)
            for (int i = 0; i < cells; i++)
            {
                float u0 = -1 + i * size, v0 = -1 + j * size, u1 = u0 + size, v1 = v0 + size;
                Quad(Ground(centre.X + u0 * radius, centre.Z + v0 * radius, lift), Ground(centre.X + u1 * radius, centre.Z + v0 * radius, lift),
                    Ground(centre.X + u1 * radius, centre.Z + v1 * radius, lift), Ground(centre.X + u0 * radius, centre.Z + v1 * radius, lift),
                    new Rect(u0, v0, size, size), color, mark, a, b, glow);
            }
        }

        /// One piece of a line on the ground, cut into parts of 2 m.
        public void LineOnGround(V2 from, V2 to, float halfWidth, float startMetres, Color32 color, float glow = 0, float lift = 0.2f)
        {
            V2 way = to - from;
            float length = way.Length;
            if (length < 0.01f) return;
            var side = new V2(way.Z / length * halfWidth, -way.X / length * halfWidth);
            int parts = Mathf.Max(1, Mathf.CeilToInt(length / 2f));
            for (int i = 0; i < parts; i++)
            {
                V2 a = from + way * (i / (float)parts), b = from + way * ((i + 1) / (float)parts);
                float m0 = startMetres + length * i / parts, m1 = startMetres + length * (i + 1) / parts;
                Quad(Ground(a.X - side.X, a.Z - side.Z, lift), Ground(a.X + side.X, a.Z + side.Z, lift),
                    Ground(b.X + side.X, b.Z + side.Z, lift), Ground(b.X - side.X, b.Z - side.Z, lift),
                    Rect.MinMaxRect(-1, m0, 1, m1), color, Mark.Line, 0, 0, glow);
            }
        }

        /// The cone in which wind works.
        public void ConeOnGround(V2 origin, V2 direction, float length, float halfAngleDeg, Color32 color, float glow, float lift = 0.25f)
        {
            const int Rays = 8, Steps = 6;
            float middle = Mathf.Atan2(direction.X, direction.Z);
            for (int r = 0; r < Rays; r++)
            {
                float u0 = -1 + 2f * r / Rays, u1 = -1 + 2f * (r + 1) / Rays;
                float a0 = middle + u0 * halfAngleDeg * Mathf.Deg2Rad, a1 = middle + u1 * halfAngleDeg * Mathf.Deg2Rad;
                float sx0 = Mathf.Sin(a0), cz0 = Mathf.Cos(a0), sx1 = Mathf.Sin(a1), cz1 = Mathf.Cos(a1);
                for (int s = 0; s < Steps; s++)
                {
                    float v0 = s / (float)Steps, v1 = (s + 1) / (float)Steps, d0 = v0 * length, d1 = v1 * length;
                    Quad(Ground(origin.X + sx0 * d0, origin.Z + cz0 * d0, lift), Ground(origin.X + sx1 * d0, origin.Z + cz1 * d0, lift),
                        Ground(origin.X + sx1 * d1, origin.Z + cz1 * d1, lift), Ground(origin.X + sx0 * d1, origin.Z + cz0 * d1, lift),
                        Rect.MinMaxRect(u0, v0, u1, v1), color, Mark.WindCone, 0, 0, glow);
                }
            }
        }
    }

    internal static class Things
    {
        /// Destroy that also works in edit mode tests.
        public static void Remove(Object thing)
        {
            if (thing == null) return;
            if (Application.isPlaying) Object.Destroy(thing); else Object.DestroyImmediate(thing);
        }
    }
}
