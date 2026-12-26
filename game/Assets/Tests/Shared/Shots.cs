using System;
using System.IO;
using UnityEngine;

namespace CM.Tests
{
    /// Pictures without a window, saved in artifacts/shots/. Works in edit mode and play mode tests (Unity runs without -nographics).
    public static class Shots
    {
        /// tools/unity.ps1 sets CM_ARTIFACTS, because a module test runs in a copy of the project.
        public static string Folder
        {
            get
            {
                string root = Environment.GetEnvironmentVariable("CM_ARTIFACTS");
                if (string.IsNullOrEmpty(root)) root = Path.GetFullPath(Path.Combine(Application.dataPath, "../../artifacts"));
                return Path.Combine(root, "shots");
            }
        }

        public static string Save(Camera camera, string name, int width = 1280, int height = 720)
        {
            var pixels = Take(camera, width, height);
            Directory.CreateDirectory(Folder);
            string file = Path.Combine(Folder, name + ".png");
            File.WriteAllBytes(file, pixels.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(pixels);
            Debug.Log("CM SHOT " + file);
            return file;
        }

        /// The caller destroys the texture.
        public static Texture2D Take(Camera camera, int width = 1280, int height = 720)
        {
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            var before = camera.targetTexture;
            var active = RenderTexture.active;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
            pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            pixels.Apply();
            RenderTexture.active = active;
            camera.targetTexture = before;
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
            return pixels;
        }
    }
}
