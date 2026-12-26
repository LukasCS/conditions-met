using System.Collections.Generic;
using UnityEngine;

namespace CM.Story
{
    /// Soft lights that always look at the eye: stars, letters that turn into light, the seven lights, dust.
    internal sealed class GlowPoints
    {
        internal sealed class Point { public Vector3 At, Speed; public Color Colour; public float Size, Power = 1, Age; }

        // Radius and strength of the rings from the middle to the edge: a soft fall, so no corners are seen, also in the dark.
        static readonly Vector2[] Fall = { new Vector2(0.16f, 0.52f), new Vector2(0.34f, 0.23f), new Vector2(0.62f, 0.06f), new Vector2(1, 0) };
        static readonly Vector2[] SmallFall = { new Vector2(0.3f, 0.28f), new Vector2(1, 0) };
        public readonly List<Point> All = new List<Point>();
        public readonly GameObject Go;
        readonly Mesh mesh;
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Color> c = new List<Color>();
        readonly List<int> t = new List<int>();

        /// overVeil: seen also while the veil is closed.
        public GlowPoints(Transform parent, bool overVeil = false)
        {
            Go = new GameObject("Lights");
            Go.transform.SetParent(parent, false);
            mesh = new Mesh { name = "Lights" };
            mesh.MarkDynamic();
            Go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = Go.AddComponent<MeshRenderer>();
            r.sharedMaterial = overVeil ? Look.GlowOver : Look.Glow;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        public Point Add(Vector3 at, float size, Color colour, float power = 1)
        {
            var p = new Point { At = at, Size = size, Colour = colour.linear, Power = power };
            All.Add(p);
            return p;
        }

        /// Places are local to the object. Call it once a frame with the eye in world space.
        public void Draw(Vector3 eye)
        {
            v.Clear(); c.Clear(); t.Clear();
            eye = Go.transform.InverseTransformPoint(eye);
            foreach (var p in All)
            {
                if (p.Power <= 0.002f || p.Size <= 0) continue;
                Quaternion q = Quaternion.LookRotation(p.At == eye ? Vector3.forward : p.At - eye, Vector3.up);
                int first = v.Count;
                bool small = p.Size < (p.At - eye).magnitude * 0.03f;
                Vector2[] fall = small ? SmallFall : Fall;
                int rim = small ? 8 : 18;
                v.Add(p.At); c.Add(Color.Lerp(Alpha(p.Colour, p.Power), new Color(1, 1, 1, p.Power), 0.6f));
                for (int ring = 0; ring < fall.Length; ring++)
                    for (int i = 0; i < rim; i++)
                    {
                        float a = i * Mathf.PI * 2 / rim;
                        v.Add(p.At + q * new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * p.Size * fall[ring].x);
                        c.Add(Alpha(p.Colour, p.Power * fall[ring].y));
                    }
                for (int i = 0; i < rim; i++)
                {
                    int a = first + 1 + i, b = first + 1 + (i + 1) % rim;
                    t.Add(first); t.Add(a); t.Add(b);
                    for (int ring = 1; ring < fall.Length; ring++, a += rim, b += rim)
                    {
                        t.Add(a); t.Add(a + rim); t.Add(b + rim);
                        t.Add(a); t.Add(b + rim); t.Add(b);
                    }
                }
            }
            mesh.Clear();
            if (v.Count == 0) return;
            mesh.SetVertices(v); mesh.SetColors(c); mesh.SetUVs(3, Shape.NoBend(v.Count)); mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
        }

        static Color Alpha(Color colour, float a) { colour.a = a; return colour; }

        public void Kill() { Look.Kill(mesh); Look.Kill(Go); All.Clear(); }
    }
}
