using UnityEngine;

namespace CM.Player
{
    /// Darkness and vignette in front of the eyes. Not drawn at all while the sight is clear.
    internal sealed class Veil
    {
        static readonly int Dark = Shader.PropertyToID("_Dark"), Closed = Shader.PropertyToID("_Closed");
        readonly MeshRenderer renderer;
        readonly Material material;
        readonly Mesh mesh;

        public Veil(Transform head)
        {
            var go = new GameObject("Veil");
            go.transform.SetParent(head, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh = Ball(0.4f);
            renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material = new Material(Resources.Load<Shader>("CMVeil")) { name = "Veil" };
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
        }

        public void Set(float dark, float closed)
        {
            renderer.enabled = dark > 0.001f || closed > 0.001f;
            material.SetFloat(Dark, dark);
            material.SetFloat(Closed, closed);
        }

        public void Destroy()
        {
            if (Application.isPlaying) { Object.Destroy(material); Object.Destroy(mesh); }
            else { Object.DestroyImmediate(material); Object.DestroyImmediate(mesh); }
        }

        // The near plane is at 0.08 m, so a ball of 0.4 m is always between it and the world.
        static Mesh Ball(float radius)
        {
            const int Around = 24, Up = 12;
            var points = new Vector3[(Around + 1) * (Up + 1)];
            var triangles = new int[Around * Up * 6];
            for (int y = 0, i = 0, t = 0; y <= Up; y++)
                for (int x = 0; x <= Around; x++, i++)
                {
                    float a = x * Mathf.PI * 2 / Around, b = y * Mathf.PI / Up;
                    points[i] = new Vector3(Mathf.Sin(b) * Mathf.Cos(a), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a)) * radius;
                    if (x == Around || y == Up) continue;
                    triangles[t++] = i; triangles[t++] = i + Around + 1; triangles[t++] = i + 1;
                    triangles[t++] = i + 1; triangles[t++] = i + Around + 1; triangles[t++] = i + Around + 2;
                }
            var mesh = new Mesh { name = "Veil", vertices = points, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
