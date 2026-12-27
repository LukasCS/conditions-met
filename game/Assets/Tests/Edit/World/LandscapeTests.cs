using System.Collections.Generic;
using System.Linq;
using CM.Contracts;
using CM.Core;
using CM.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace CM.Tests.WorldTests
{
    /// The other lands (Hearthmere has its own tests in WorldTests). Each land is built once and everything is checked on it.
    public class LandscapeTests
    {
        static int Triangles(MeshRenderer r) { var m = r.GetComponent<MeshFilter>().sharedMesh; int n = 0; for (int i = 0; i < m.subMeshCount; i++) n += (int)m.GetIndexCount(i) / 3; return n; }

        [TestCase("hearth.2"), TestCase("liraen.1"), TestCase("liraen.2"), TestCase("dorrim.1"), TestCase("dorrim.2"), TestCase("gorrak.1")]
        public void LandKeepsTheRules(string mission)
        {
            var world = LandscapePictures.Open(mission, out var services, out var sim); var rig = (FakeRig)services.Rig;
            try
            {
                Assert.AreEqual(ValleyData.MapOf(sim.Setup.ValleyId).Data.Climate, world.Land.Climate.Climate);
                NeverATable(world); PlacesAgree(world, sim); NoStepAtTheBorder(world); StonesStandInTheRock(world, sim); Limits(world, rig, mission);
                Assert.Less(world.BuildSeconds, 6, "building takes too long: " + world.BuildSteps);
            }
            finally { LandscapePictures.Close(world, services); }
        }

        static void NeverATable(ValleyWorld world)
        {
            foreach (float eye in new[] { 33f, 170f })
                foreach (var from in new[] { new Vector2(128, 128), new Vector2(4, 4), new Vector2(252, 252) })
                    for (int k = 0; k < 90; k++)
                    {
                        float a = k * Mathf.PI / 45, best = float.MinValue;
                        for (float d = 60; d < 2700; d += 25) best = Mathf.Max(best, (world.Land.Height(from.x + Mathf.Cos(a) * d, from.y + Mathf.Sin(a) * d) - eye) / d);
                        Assert.Greater(best, 0.004f, $"from {from} at {eye} m the land ends in sight in direction {k * 4}");
                    }
        }

        // Feet stand on the ground of the rules. In a cave the floor is drawn lower; that is the only difference.
        static void PlacesAgree(ValleyWorld world, ISim sim)
        {
            var map = sim.Map;
            for (float x = 1; x < 256; x += 5)
                for (float z = 1; z < 256; z += 5)
                {
                    var p = new V2(x, z); if (!map.Walkable(p)) continue;
                    // The rules have a round bridge, the picture has a straight one. Beside it feet stand on the bank (everybody asks ToWorld).
                    if (world.Land.Data.Crossings.Length > 0 && world.Land.FirstFord == 1 && world.Land.Data.Crossings[0].DistanceTo(x, z) < world.Land.Data.Crossings[0].R + 3) continue;
                    float w = world.ToWorld(p).y;
                    if (world.Land.OnBridge(x, z, out _)) Assert.GreaterOrEqual(w, map.HeightAt(x, z) - 0.25f);
                    else Assert.AreEqual(map.HeightAt(x, z) - world.Land.Sunk(x, z), w, 0.45f, "at " + x + ", " + z);
                    Assert.IsTrue(world.RayToGround(new Ray(new Vector3(x, w + 60, z), Vector3.down), out Vector3 hit)); if (w > LandShape.WaterLevel) Assert.AreEqual(w, hit.y, 0.05f);
                }
        }

        static void NoStepAtTheBorder(ValleyWorld world)
        {
            for (float t = 1; t < 256; t += 2)
                foreach (var (p, o) in new[] { (new Vector2(t, 0), Vector2.down), (new Vector2(t, 256), Vector2.up), (new Vector2(0, t), Vector2.left), (new Vector2(256, t), Vector2.right) })
                    Assert.Less(Mathf.Abs(world.Land.Height(p.x - o.x * 0.02f, p.y - o.y * 0.02f) - world.Land.Height(p.x + o.x * 0.02f, p.y + o.y * 0.02f)), 0.25f, "a step at " + p);
        }

        // What cannot be walked through in the picture must not be free in the rules.
        static void StonesStandInTheRock(ValleyWorld world, ISim sim)
        {
            int free = 0, all = 0;
            foreach (var r in world.Root.GetComponentsInChildren<MeshRenderer>().Where(r => r.name == "Crags" || r.name == "Crystals" || r.name == "Glass blocks" || r.name == "Boulders"))
                foreach (var v in r.GetComponent<MeshFilter>().sharedMesh.vertices)
                {
                    if (LandShape.Outside(v.x, v.z) > 0) continue;
                    all++; if (sim.Map.Walkable(new V2(v.x, v.z)) && v.y > world.ToWorld(new V2(v.x, v.z)).y + 0.9f) free++;
                }
            if (all > 0) Assert.Less(free / (float)all, 0.04f, $"{free} of {all} corners of stones stand where people walk");
            foreach (var t in world.Land.Look.Things) Assert.Greater(LandShape.Outside(t.X, t.Z), 1, t.Id);
        }

        static void Limits(ValleyWorld world, FakeRig rig, string mission)
        {
            var renderers = world.Root.GetComponentsInChildren<MeshRenderer>(); int worst = 0, worstDraws = 0;
            foreach (var (eye, pitch) in new[] { (new Vector3(66, 33, 26), 34f), (new Vector3(128, 130, 20), 38f), (new Vector3(128, 33, 128), 10f) })
            {
                world.Nodes.Look(eye); renderers = world.Root.GetComponentsInChildren<MeshRenderer>();        // trees near this eye are finer
                for (int yaw = 0; yaw < 360; yaw += 45)
                {
                    rig.Head.position = eye; rig.Head.rotation = Quaternion.Euler(pitch, yaw, 0); rig.Camera.fieldOfView = 100; rig.Camera.aspect = 1; var planes = GeometryUtility.CalculateFrustumPlanes(rig.Camera); int seen = 0, draws = 0;
                    foreach (var r in renderers)
                    {
                        int n = (r.shadowCastingMode != ShadowCastingMode.ShadowsOnly && GeometryUtility.TestPlanesAABB(planes, r.bounds) ? 1 : 0) + (r.shadowCastingMode != ShadowCastingMode.Off && r.bounds.SqrDistance(eye) < 250 * 250 ? 1 : 0);
                        seen += n * Triangles(r); draws += n;
                    }
                    worst = Mathf.Max(worst, seen); worstDraws = Mathf.Max(worstDraws, draws);
                }
            }
            string report = $"CM LAND {mission}: built in {world.BuildSeconds:0.00} s ({world.BuildSteps}), {renderers.Sum(Triangles)} triangles in {renderers.Length} meshes, worst view with shadows {worst} triangles, {worstDraws} draws";
            foreach (var g in renderers.GroupBy(r => r.name).OrderByDescending(g => g.Sum(Triangles)).Take(10)) report += $"; {g.Key} {g.Count()} x {g.Sum(Triangles)}";
            Debug.Log(report);
            Assert.LessOrEqual(worst, 900000); Assert.LessOrEqual(worstDraws, 150);
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static System.WeakReference OpenAndClose(string mission, out string steps)
        {
            var world = LandscapePictures.Open(mission, out var services, out _); steps = $"{world.BuildSeconds:0.00} s: {world.BuildSteps}"; var weak = new System.WeakReference(world.Land); LandscapePictures.Close(world, services); return weak;
        }

        /// Eight lands one after the other, as in the campaign: the memory does not grow with each of them.
        [Test]
        public void OldLandsDoNotStayInMemory()
        {
            var old = new List<System.WeakReference>(); var sizes = new List<long>(); string report = "CM MEMORY";
            foreach (string m in new[] { "hearth.1", "hearth.2", "liraen.1", "liraen.2", "dorrim.1", "dorrim.2", "gorrak.1", "hearth.1" })
            {
                old.Add(OpenAndClose(m, out string steps)); System.GC.Collect(); System.GC.WaitForPendingFinalizers(); System.GC.Collect(); sizes.Add(System.GC.GetTotalMemory(true) >> 20); report += $"\n  {m}: {sizes[sizes.Count - 1]} MB stay, built in {steps}";
            }
            int alive = old.Count(w => w.IsAlive); Debug.Log(report + $"\n  {alive} of {old.Count} old lands are still in memory");
            Assert.LessOrEqual(alive, 3, report); Assert.Less(sizes[7] - sizes[1], 120, report);
        }

        // ---------- weather and hours ----------

        [Test]
        public void HoursAndWeatherChangeTheLand()
        {
            var world = LandscapePictures.Open("hearth.2", out var services, out var sim);
            try
            {
                float last = -1; var seen = new List<Color>();
                for (float h = 0; h <= 4.001f; h += 0.05f)
                {
                    world.SetDay(h); Vector3 way = world.Weather.SunDirection; Assert.Greater(way.y, 0.02f, "light from below the ground at hour " + h);
                    if (h > 0) Assert.Less(Mathf.Abs(RenderSettings.sun.intensity - last), 0.16f, "the light jumps at hour " + h); last = RenderSettings.sun.intensity;
                    if (Mathf.Abs(h - Mathf.Round(h)) < 0.01f) seen.Add(RenderSettings.fogColor);
                }
                for (int a = 0; a < seen.Count; a++) for (int b = a + 1; b < seen.Count; b++) Assert.Greater(Mathf.Abs(seen[a].r - seen[b].r) + Mathf.Abs(seen[a].g - seen[b].g) + Mathf.Abs(seen[a].b - seen[b].b), 0.02f, $"hours {a} and {b} look alike");
                Assert.Less(RenderSettings.fogColor.grayscale, 0.35f, "the night is not dark");

                world.SetDay(1); float bright = RenderSettings.sun.intensity, reach = RenderSettings.fogEndDistance;
                void Wait(float s) { for (float t = 0; t < s; t += 0.1f) world.Tick(0.1f); }
                Wait(1); world.SetWeather(WeatherKind.Storm, 1); world.Tick(0.1f); Assert.Greater(RenderSettings.sun.intensity, bright * 0.8f, "weather comes slowly"); Wait(8);
                Assert.AreEqual(WeatherKind.Storm, world.Weather.Kind); Assert.Greater(world.Weather.Snow, 0.9f, "a storm in the snow pass is a storm of snow"); Assert.AreEqual(0, world.Weather.Rain);
                Assert.Less(RenderSettings.sun.intensity, bright * 0.6f); Assert.Less(RenderSettings.fogEndDistance, reach * 0.5f);
                Assert.IsTrue(world.Root.GetComponentsInChildren<MeshRenderer>().Any(r => r.name == "Falling"));
                world.SetWeather(WeatherKind.Clear, 0); Wait(40); Assert.AreEqual(bright, RenderSettings.sun.intensity, 0.02f); Assert.IsFalse(world.Root.GetComponentsInChildren<MeshRenderer>().Any(r => r.name == "Falling"));
                foreach (WeatherKind k in System.Enum.GetValues(typeof(WeatherKind))) { world.SetWeather(k, 1); Wait(5); }
                int made = Garbage.Count(() => { for (int i = 0; i < 100; i++) world.Weather.Tick(0.011f, services.Rig); }); Debug.Log($"CM WORLD storm: {made} allocations in 100 frames"); Assert.Less(made, 100, "weather makes garbage in every frame");
                world.Hide(); world.Show(sim.Setup.ValleyId, sim.Map); Assert.AreEqual(WeatherKind.Clear, world.Weather.Kind, "the weather of the last match came along");
            }
            finally { LandscapePictures.Close(world, services); }
        }

        /// Lightning is soft and rare: at most one flash in seven seconds, and no jump of the light between two pictures.
        [Test]
        public void LightningIsGentle()
        {
            var world = LandscapePictures.Open("hearth.1", out var services, out _);
            try
            {
                world.SetWeather(WeatherKind.Storm, 1); float last = 0, since = 99; int flashes = 0;
                for (float t = 0; t < 90; t += 1 / 72f)
                {
                    world.Weather.Tick(1 / 72f, services.Rig); float f = world.Weather.Flash; since += 1 / 72f;
                    Assert.Less(Mathf.Abs(f - last), 0.12f, "the light jumps");
                    if (last <= 0 && f > 0) { Assert.Greater(since, 6.9f, "two flashes in a row"); since = 0; flashes++; }
                    last = f;
                }
                Assert.Greater(flashes, 3); Assert.Less(flashes, 14);
            }
            finally { LandscapePictures.Close(world, services); }
        }

        // ---------- the line of glass in the long road ----------

        [Test]
        public void TheGlassLineGoesSouth()
        {
            var world = LandscapePictures.Open("gorrak.1", out var services, out _);
            try
            {
                foreach (float z in new[] { 256f, 200f, 120f, 40f })
                {
                    world.SetFading(1 - z / 256); Vector4 f = Shader.GetGlobalVector(ShaderNames.Fading);
                    Assert.AreEqual(z, f.x, 0.6f); Assert.AreEqual(1, f.z, 0.001f); Assert.Greater(world.Fading.SplintersShown, 0);
                }
                foreach (var r in world.Root.GetComponentsInChildren<MeshRenderer>().Where(r => r.name == "Splinters"))
                    foreach (var v in r.GetComponent<MeshFilter>().sharedMesh.vertices) if (LandShape.Outside(v.x, v.z) <= 0) Assert.Less(v.y - world.ToWorld(new V2(v.x, v.z)).y, 1.3f, "glass in the play area that would stop people");
                world.StartColourWave(world.ToWorld(new V2(128, 60))); for (float t = 0; t < 15; t += 0.1f) world.Tick(0.1f);
                Assert.AreEqual(0, world.Fading.SplintersShown); Assert.AreEqual(0, Shader.GetGlobalVector(ShaderNames.Fading).z);
            }
            finally { LandscapePictures.Close(world, services); }
        }

        // ---------- trees near and far ----------

        [Test]
        public void TreesNearTheEyeAreTheFullModel()
        {
            var world = LandscapePictures.Open("liraen.1", out var services, out var sim);
            try
            {
                int Shown(string name) => world.Root.GetComponentsInChildren<MeshRenderer>().Count(r => r.name == name);
                int Real(string name) => world.Root.GetComponentsInChildren<MeshFilter>().Where(f => f.name == name).Sum(f => { var t = f.sharedMesh.triangles; int n = 0; for (int i = 0; i < t.Length; i += 3) if (t[i] != t[i + 1]) n++; return n; });
                var head = ((FakeRig)services.Rig).Head; var node = sim.Nodes.First(n => n.Kind == ResourceKind.Wood);
                head.position = new Vector3(128, 400, 128); world.Tick(0.01f); var (near, all) = world.Nodes.NearGroups;
                Assert.AreEqual(0, near); Assert.Greater(all, 4); Assert.AreEqual(0, Shown("Trees")); Assert.Greater(Shown("Trees far"), 4); int thin = Real("Trees far"), shadows = Real("Tree shadows");
                head.position = world.ToWorld(node.Pos) + Vector3.up * 1.7f; world.Tick(0.01f); (near, all) = world.Nodes.NearGroups;
                Assert.Greater(near, 0); Assert.Less(near, all); Assert.Greater(Shown("Trees"), 0); int fine = Real("Trees"); Assert.Greater(fine, 0);
                Debug.Log($"CM NODES {near} of {all} groups near an eye in the wood; far trees {thin} triangles, fine ones shown {fine}, shadows {shadows}");

                // a tree that is cut goes out of the full mesh, the simple one and the shadow
                var nodes = sim.Nodes.Select(n => new NodeState { Id = n.Id, Kind = n.Kind, Pos = n.Pos, Amount = n.Amount }).ToList(); world.SetNodes(nodes);
                nodes[nodes.FindIndex(n => n.Id == node.Id)] = new NodeState { Id = node.Id, Kind = node.Kind, Pos = node.Pos, Amount = node.Amount - 1 }; world.SetNodes(nodes);
                Assert.Less(Real("Trees"), fine); Assert.Less(Real("Tree shadows"), shadows);
                head.position = new Vector3(128, 400, 128); world.Tick(0.01f); Assert.Less(Real("Trees far"), thin);
            }
            finally { LandscapePictures.Close(world, services); }
        }

        // ---------- trees that are planted or walk away ----------

        /// The cause of single slow pictures in the first build: one new tree built all trees of the valley again.
        [Test]
        public void OneNewTreeDoesNotBuildTheWholeWood()
        {
            var world = LandscapePictures.Open("liraen.1", out var services, out var sim);
            try
            {
                var nodes = sim.Nodes.Select(n => new NodeState { Id = n.Id, Kind = n.Kind, Pos = n.Pos, Amount = n.Amount }).ToList(); world.SetNodes(nodes);
                Assert.AreEqual(1, world.Nodes.Builds); int meshes = world.Nodes.JoinedMeshes, full = nodes.Where(n => n.Kind == ResourceKind.Wood).Max(n => n.Amount), id = nodes.Max(n => n.Id);
                var clock = new System.Diagnostics.Stopwatch(); double worst = 0; System.GC.Collect();      // what 600 tests before left behind is not measured here
                void Set() { clock.Restart(); world.SetNodes(nodes); worst = System.Math.Max(worst, clock.Elapsed.TotalMilliseconds); }
                for (int i = 0; i < 10; i++) { nodes.Add(new NodeState { Id = ++id, Kind = ResourceKind.Wood, Pos = new V2(60 + i * 3, 60), Amount = full }); Set(); Assert.AreEqual("single", world.Nodes.ShownAs(nodes.Count - 1)); }
                int tree = nodes.FindIndex(n => n.Kind == ResourceKind.Wood); nodes.RemoveAt(tree); Set();       // it got up and walked away
                Assert.AreEqual(nodes.Count, world.Nodes.Count); Assert.AreEqual(1, world.Nodes.Builds, "everything was built again"); Assert.AreEqual(meshes, world.Nodes.JoinedMeshes);
                Debug.Log($"CM NODES slowest change of one tree {worst:0.00} ms"); Assert.Less(worst, 6);
                for (int i = 0; i < 10; i++) { nodes.Add(new NodeState { Id = ++id, Kind = ResourceKind.Wood, Pos = new V2(60 + i * 3, 66), Amount = full }); Set(); }
                Assert.AreEqual("tile", world.Nodes.ShownAs(nodes.FindIndex(n => n.Id == id - 19)), "many new trees are joined"); Assert.LessOrEqual(world.Nodes.JoinedMeshes, meshes + 2);
                Debug.Log($"CM NODES slowest change with the joining of 16 new trees {worst:0.00} ms"); Assert.Less(worst, 11);
                world.SetNodes(sim.Nodes); Assert.AreEqual(sim.Nodes.Count, world.Nodes.Count); Assert.AreEqual(1, world.Nodes.Builds, "going back to the anchor");
            }
            finally { LandscapePictures.Close(world, services); }
        }
    }
}
