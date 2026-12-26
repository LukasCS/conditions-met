using CM.Contracts;
using CM.Core;
using NUnit.Framework;
using UnityEngine;

namespace CM.Tests.WorldTests
{
    /// Pictures for a person to look at: artifacts/shots/world-*.png. A green test here says only that they are not empty.
    public class WorldPictures : WorldBase
    {
        void Look(string name, Vector3 eye, float yaw, float pitch, ViewLevel level, float fov = 80)
        {
            rig.Blink(new Vector3(eye.x, 0, eye.z), 0, level);
            rig.Head.position = eye;
            rig.Head.rotation = Quaternion.Euler(pitch, yaw, 0);
            rig.Camera.fieldOfView = fov;
            Run(2);
            var pixels = Shots.Take(rig.Camera, 320, 180);
            float low = 1, high = 0;
            foreach (var c in pixels.GetPixels32()) { float g = (c.r + c.g + c.b) / 765f; low = Mathf.Min(low, g); high = Mathf.Max(high, g); }
            Object.DestroyImmediate(pixels);
            Shots.Save(rig.Camera, "world-" + name, 1600, 900);
            Assert.Greater(high - low, 0.25f, "the picture " + name + " is empty");
        }

        float Ground(float x, float z) => world.ToWorld(new V2(x, z)).y;

        [Test] public void A_Shrine() { world.SetHour(0); world.SetFading(0.3f); Look("shrine-sunrise", new Vector3(30, Ground(30, 118) + 1.7f, 118), 62, 8, ViewLevel.Human, 75); Look("shrine-north", new Vector3(30, Ground(30, 118) + 1.7f, 118), 8, 2, ViewLevel.Human, 75); world.SetFading(0); world.SetHour(1); }
        [Test] public void B_Command() { Look("command-north", new Vector3(66, 33, 26), 18, 34, ViewLevel.Command); Look("command-level", new Vector3(100, 33, 60), 20, 6, ViewLevel.Command, 90); Look("command-east", new Vector3(110, 33, 110), 118, 24, ViewLevel.Command, 90); Look("command-west", new Vector3(60, 33, 70), 262, 16, ViewLevel.Command, 90); Look("command-south", new Vector3(70, 33, 40), 188, 24, ViewLevel.Command, 90); }
        [Test] public void C_Near() { Look("near-bridge", new Vector3(98, 15, 106), 28, 26, ViewLevel.Near); Look("near-ford", new Vector3(52, 12, 146), 20, 30, ViewLevel.Near); Look("near-forest", new Vector3(56, 13, 70), 300, 24, ViewLevel.Near); Look("human-bridge", new Vector3(96, 2.2f, 118), 45, 2, ViewLevel.Human, 70); }
        [Test] public void D_Sky() { Look("sky", new Vector3(128, 130, 20), 0, 38, ViewLevel.Sky, 90); Look("sky-level", new Vector3(128, 130, 128), 200, 8, ViewLevel.Sky, 90); }
        [Test] public void E_Lake() { Look("lake", new Vector3(230, 33, 60), 128, 14, ViewLevel.Command, 90); }

        [Test]
        public void F_FadingAndColour()
        {
            world.SetFading(1); Run(3);
            Look("fading", new Vector3(150, 33, 130), 25, 26, ViewLevel.Command, 90);
            world.StartColourWave(world.ToWorld(new V2(200, 200))); Run(1.2f);
            Look("wave", new Vector3(150, 33, 130), 25, 26, ViewLevel.Command, 90);
            Run(14);
            Look("wave-after", new Vector3(150, 33, 130), 25, 26, ViewLevel.Command, 90);
        }

        [Test]
        public void G_Gust()
        {
            world.Gust(world.ToWorld(new V2(48, 84)), new Vector3(0.3f, 0, 1), 16); Run(0.5f);
            Vector3 eye = new Vector3(56, 13, 70);
            rig.Head.position = eye; rig.Head.rotation = Quaternion.Euler(24, 330, 0);
            Shots.Save(rig.Camera, "world-gust", 1600, 900);
            Run(3);
        }
    }
}
