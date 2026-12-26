// Start test from the foundation (WP0). The package that owns this folder replaces it.
using CM.Art;
using CM.Contracts;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CM.Tests.ArtTests
{
    public class ArtStartTests
    {
        [Test]
        public void EveryIdMakesAnObject()
        {
            IArt art = ArtFactory.Create();
            foreach (string id in ArtIds.All)
            {
                CollectionAssert.Contains(art.AllIds, id);
                GameObject go = art.Create(id, null);
                Assert.IsNotNull(go, id);
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void EveryShaderDraws()
        {
            string[] names = { ShaderNames.Painted, ShaderNames.Unit, ShaderNames.Land, ShaderNames.Water, ShaderNames.Glow };
            var root = new GameObject("ShaderTest");
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.SetParent(root.transform);
            camera.transform.position = new Vector3(0, 2, -8);
            camera.transform.rotation = Quaternion.Euler(12, 0, 0);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(root.transform);
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(45, 30, 0);
            var skyBefore = RenderSettings.skybox;
            RenderSettings.skybox = new Material(Shader.Find(ShaderNames.Sky));
            try
            {
                Color[] colours = null;
                for (int i = 0; i < names.Length; i++)
                {
                    Shader shader = Shader.Find(names[i]);
                    Assert.IsNotNull(shader, names[i]);
                    Assert.IsFalse(ShaderUtil.ShaderHasError(shader), names[i]);
                    var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    ball.transform.SetParent(root.transform);
                    ball.transform.position = new Vector3((i - 2) * 1.6f, 0.5f, 0);
                    var mesh = Object.Instantiate(ball.GetComponent<MeshFilter>().sharedMesh);
                    colours = new Color[mesh.vertexCount];
                    for (int c = 0; c < colours.Length; c++) colours[c] = new Color(0.9f, 0.3f, 0.2f, 1);
                    mesh.colors = colours;
                    ball.GetComponent<MeshFilter>().sharedMesh = mesh;
                    ball.GetComponent<MeshRenderer>().sharedMaterial = new Material(shader);
                }
                Assert.IsFalse(ShaderUtil.ShaderHasError(Shader.Find(ShaderNames.Sky)));
                Shots.Save(camera, "stub-shaders");
                Texture2D picture = Shots.Take(camera, 640, 360);
                foreach (Color32 p in picture.GetPixels32()) Assert.IsFalse(p.r > 240 && p.g < 10 && p.b > 240, "magenta: a shader does not work");
                Color sky = picture.GetPixel(5, 355);
                Color plain = camera.backgroundColor;
                Assert.Greater(Mathf.Abs(sky.r - plain.r) + Mathf.Abs(sky.g - plain.g) + Mathf.Abs(sky.b - plain.b), 0.1f, "the sky is not drawn");
                Object.DestroyImmediate(picture);
            }
            finally { RenderSettings.skybox = skyBefore; Object.DestroyImmediate(root); }
        }
    }
}
