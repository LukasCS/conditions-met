using System;
using System.IO;
using CM.Contracts;
using CM.Core;
using CM.World;
using NUnit.Framework;
using UnityEngine;

namespace CM.Tests.WorldTests
{
    /// One sheet with nine pictures for each land of the eight missions: artifacts/shots/land-*.png. A person must look at them;
    /// a green test here says only that no picture is empty.
    public class LandscapePictures
    {
        internal struct View { public string Name; public Vector3 At; public float Yaw, Pitch, Fov; public ViewLevel Level; public float Hour; public WeatherKind Weather; public float Amount; public float Fading; }

        internal static ValleyWorld Open(string mission, out Services services, out ISim sim)
        {
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;       // the editor would show plain colours until a shader is ready
            services = Fakes.Make();
            services.Art = SharedArt.Get() ?? services.Art;
            var world = (ValleyWorld)WorldFactory.Create(services); services.World = world;
            sim = SimFactory.Create(new MatchSetup { MissionId = mission });
            world.Show(sim.Setup.ValleyId, sim.Map); world.SetNodes(sim.Nodes);
            return world;
        }

        internal static void Close(ValleyWorld world, Services services)
        {
            world.Hide(); UnityEngine.Object.DestroyImmediate(world.Root); UnityEngine.Object.DestroyImmediate(((FakeRig)services.Rig).Root.gameObject);
        }

        /// People, houses and trees of the simulation as plain models, so that a picture shows the land with life on it.
        static GameObject People(ValleyWorld world, Services services, ISim sim)
        {
            var root = new GameObject("People");
            foreach (var u in sim.Units)
            {
                var go = services.Art.Create(u.Team == Team.Player ? "unit.swordsman" : "unit.gorrak", root.transform); go.transform.SetPositionAndRotation(world.ToWorld(u.Pos), Quaternion.Euler(0, u.Id * 77, 0));
                services.Art.SetUnitAnimation(go, Activity.Idle, u.Id * 0.13f % 1, u.Team, 0);
            }
            if (!sim.Mission.HasHall) return root;
            var hall = services.Art.Create("building.hall.1", root.transform); hall.transform.position = world.ToWorld(ValleyData.MapOf(sim.Setup.ValleyId).Data.Hall);
            return root;
        }

        const int Wide = 800, High = 450;

        internal static void Sheet(string name, ValleyWorld world, Services services, params View[] views)
        {
            var rig = (FakeRig)services.Rig; int columns = 3, rows = (views.Length + 2) / 3;
            var sheet = new Texture2D(columns * Wide, rows * High, TextureFormat.RGB24, false);
            for (int i = 0; i < views.Length; i++)
            {
                var v = views[i];
                rig.Blink(new Vector3(v.At.x, 0, v.At.z), 0, v.Level);
                rig.Head.position = new Vector3(v.At.x, world.ToWorld(new V2(v.At.x, v.At.z)).y + v.At.y, v.At.z); rig.Head.rotation = Quaternion.Euler(v.Pitch, v.Yaw, 0); rig.Camera.fieldOfView = v.Fov; rig.Camera.farClipPlane = 7000;
                rig.Camera.nearClipPlane = v.Level == ViewLevel.Human ? 0.1f : 0.5f;
                world.SetDay(v.Hour); world.SetWeather(v.Weather, v.Amount); world.SetFading(v.Fading);
                for (int k = 0; k < 30; k++) world.Tick(0.4f);
                var pixels = Shots.Take(rig.Camera, Wide, High);
                float low = 1, high = 0; foreach (var c in pixels.GetPixels32()) { float g = (c.r + c.g + c.b) / 765f; low = Mathf.Min(low, g); high = Mathf.Max(high, g); }
                sheet.SetPixels32(i % columns * Wide, (rows - 1 - i / columns) * High, Wide, High, pixels.GetPixels32());
                UnityEngine.Object.DestroyImmediate(pixels);
                Assert.Greater(high - low, v.Weather == WeatherKind.Fog || v.Weather == WeatherKind.Storm || v.Hour > 3.5f ? 0.08f : 0.25f, $"picture {i} of {name} is empty");
            }
            Directory.CreateDirectory(Shots.Folder); string file = Path.Combine(Shots.Folder, name + ".png");
            File.WriteAllBytes(file, sheet.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(sheet); Debug.Log("CM SHOT " + file);
        }

        static View V(float x, float up, float z, float yaw, float pitch, ViewLevel level, float hour = 1, WeatherKind weather = WeatherKind.Clear, float amount = 0, float fading = 0, float fov = 75) =>
            new View { At = new Vector3(x, up, z), Yaw = yaw, Pitch = pitch, Level = level, Hour = hour, Weather = weather, Amount = amount, Fading = fading, Fov = fov };

        [TestCase("hearth.1"), TestCase("hearth.2"), TestCase("liraen.1"), TestCase("liraen.2"), TestCase("dorrim.1"), TestCase("dorrim.2"), TestCase("gorrak.1")]
        public void Land(string mission)
        {
            var world = Open(mission, out var s, out var sim); GameObject people = null;
            try
            {
                people = People(world, s, sim);
                var d = ValleyData.MapOf(sim.Setup.ValleyId).Data; V2 h = d.Hall, t = d.Totem, sh = d.Shrine; const ViewLevel C = ViewLevel.Command, N = ViewLevel.Near, H = ViewLevel.Human, S = ViewLevel.Sky;
                float to = Mathf.Atan2(t.X - h.X, t.Z - h.Z) * Mathf.Rad2Deg; var way = (t - h) * (1 / (t - h).Length);
                Debug.Log($"CM LAND {mission} built in {world.BuildSeconds:0.00} s ({world.BuildSteps}), paint {Painter.Seconds:0.00} s");
                Sheet("land-" + mission, world, s,
                    V(h.X - way.X * 34, 33, h.Z - way.Z * 34, to, 34, C), V(128, 33, 128, to + 60, 14, C, 2), V(h.X, 1.7f, h.Z + 12, to, 2, H),
                    V(t.X - way.X * 46, 33, t.Z - way.Z * 46, to, 36, C), V(d.Forests[1].Area.X, 13, d.Forests[1].Area.Z - 26, 0, 22, N), V(sh.X + 4, 1.7f, sh.Z - 4, to, 4, H, 3),
                    V(128, 130, 20, 0, 36, S), V(128, 33, 60, 0, 24, C, 4), V(128, 33, 60, 0, 24, C, sim.Hour, d.Climate == Climate.SnowPass ? WeatherKind.Storm : d.Climate == Climate.DeepForest ? WeatherKind.Fog : d.Climate == Climate.GlassEdge ? WeatherKind.Ash : WeatherKind.Rain, 0.6f, d.Climate == Climate.GlassEdge ? 0.35f : 0));
            }
            finally { UnityEngine.Object.DestroyImmediate(people); Close(world, s); }
        }
    }
}
