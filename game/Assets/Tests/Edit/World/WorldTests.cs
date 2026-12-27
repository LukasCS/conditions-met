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
    public class WorldTests : WorldBase
    {
        MeshRenderer[] Renderers => world.Root.GetComponentsInChildren<MeshRenderer>();
        static int Triangles(MeshRenderer r) { var m = r.GetComponent<MeshFilter>().sharedMesh; int n = 0; for (int i = 0; i < m.subMeshCount; i++) n += (int)m.GetIndexCount(i) / 3; return n; }

        // ---------- rule 4.1: a real world, never a map on a table ----------

        /// Looks from the eyes of every view level in 120 directions. The land must rise above the eyes everywhere, so the
        /// outer edge of the land can never be seen, and what rises are mountains 700 to 2,500 m away.
        [Test]
        public void NoTableRule()
        {
            foreach (var (level, eye) in new[] { ("human", 9.7f), ("near", 15f), ("command", 33f), ("sky", 130f), ("sky, land lowered by 0.4 m", 170f) })
                foreach (var from in new[] { new Vector2(128, 128), new Vector2(4, 4), new Vector2(252, 252), new Vector2(30, 118) })
                    for (int k = 0; k < 120; k++)
                    {
                        float a = k * Mathf.PI / 60, best = float.MinValue;
                        for (float d = 100; d < 2700; d += 25)
                        {
                            float h = world.Land.Height(from.x + Mathf.Cos(a) * d, from.y + Mathf.Sin(a) * d);
                            best = Mathf.Max(best, (h - eye) / d);
                        }
                        Assert.Greater(best, 0.004f, $"{level}: from {from} the land ends in sight in direction {k * 3} degrees");
                    }
        }

        [Test]
        public void MountainsHaveTheRightHeightAndDistance()
        {
            float highest = 0;
            for (int k = 0; k < 360; k++)
            {
                float a = k * Mathf.Deg2Rad, top = 0;
                for (float d = 200; d < 3400; d += 20)
                {
                    float h = world.Land.Height(128 + Mathf.Cos(a) * d, 128 + Mathf.Sin(a) * d);
                    highest = Mathf.Max(highest, h);
                    if (d >= 700 && d <= 2500) top = Mathf.Max(top, h);
                    if (d < 600) Assert.Less(h, 90, $"direction {k}, {d} m: foothills, not mountains");
                }
                Assert.GreaterOrEqual(top, 180, "direction " + k);
            }
            Assert.LessOrEqual(highest, 420.01f);
            Assert.Greater(highest, 330);
        }

        [Test]
        public void LandReachesFarOnEverySide()
        {
            var land = Renderers.Where(r => r.name.StartsWith("Land ")).ToArray();
            Assert.AreEqual(LandMesh.Pieces, land.Length);
            var all = land[0].bounds;
            foreach (var r in land) all.Encapsulate(r.bounds);
            Assert.AreEqual(128 - LandMesh.Reach, all.min.x, 0.1f); Assert.AreEqual(128 + LandMesh.Reach, all.max.x, 0.1f);
            Assert.AreEqual(128 - LandMesh.Reach, all.min.z, 0.1f); Assert.AreEqual(128 + LandMesh.Reach, all.max.z, 0.1f);
        }

        /// The border of the play area has no line that can be seen: no step in the ground, and steep hills, wood or water behind it.
        [Test]
        public void NoEdgeAtTheBorder()
        {
            int closed = 0, points = 0;
            for (float t = 1; t < 256; t += 2)
                foreach (var (p, o) in new[] { (new Vector2(t, 0), Vector2.down), (new Vector2(t, 256), Vector2.up), (new Vector2(0, t), Vector2.left), (new Vector2(256, t), Vector2.right) })
                {
                    float inside = world.Land.Height(p.x - o.x * 0.02f, p.y - o.y * 0.02f), outside = world.Land.Height(p.x + o.x * 0.02f, p.y + o.y * 0.02f);
                    Assert.Less(Mathf.Abs(inside - outside), 0.12f, "a step at " + p);
                    Vector2 far = p + o * 70;
                    bool shut = world.Land.Height(far.x, far.y) - inside > 5 || world.Land.LakeDistance(far.x, far.y) < 0;
                    for (float d = 6; d < 60 && !shut; d += 4) shut = world.Land.Forest(p.x + o.x * d, p.y + o.y * d) > 0.5f;
                    points++; if (shut) closed++;
                }
            Assert.Greater(closed / (float)points, 0.75f, "too much open land at the border");      // open: river, roads, hamlet
        }

        /// Neighbouring pieces have the same points on their common border, also between two rings of different fineness.
        [Test]
        public void NoGapsBetweenPieces()
        {
            var edges = new Dictionary<(int, int), float>();
            var all = new List<(Vector3 p, string name)>();
            foreach (var r in Renderers.Where(r => r.name.StartsWith("Land ")))
            {
                var mesh = r.GetComponent<MeshFilter>().sharedMesh; var b = mesh.bounds;
                foreach (var v in mesh.vertices)
                {
                    if (v.x > b.min.x + 0.01f && v.x < b.max.x - 0.01f && v.z > b.min.z + 0.01f && v.z < b.max.z - 0.01f) continue;
                    all.Add((v, r.name));
                    var key = (Mathf.RoundToInt(v.x * 3), Mathf.RoundToInt(v.z * 3));
                    if (edges.TryGetValue(key, out float y)) Assert.AreEqual(y, v.y, 0.02f, r.name + " at " + v); else edges[key] = v.y;
                }
            }
            // on the border between ring 0 and ring 1 the fine side may have only the points of the coarse side
            var coarse = new HashSet<(int, int)>(all.Where(e => e.name == "Land 1").Select(e => (Mathf.RoundToInt(e.p.x * 3), Mathf.RoundToInt(e.p.z * 3))));
            foreach (var e in all.Where(e => e.name == "Land 0" && (Mathf.Abs(Mathf.Abs(e.p.x - 128) - 192) < 0.01f || Mathf.Abs(Mathf.Abs(e.p.z - 128) - 192) < 0.01f)))
                Assert.IsTrue(coarse.Contains((Mathf.RoundToInt(e.p.x * 3), Mathf.RoundToInt(e.p.z * 3))), "gap at " + e.p);
        }

        // ---------- limits of section 14 ----------

        [Test]
        public void TriangleAndDrawLimits()
        {
            world.SetFading(0);
            int land = Renderers.Where(r => r.name.StartsWith("Land ")).Sum(Triangles);
            Assert.LessOrEqual(land, 400000); Assert.Greater(land, 300000);
            string report = $"CM WORLD land {land}, all {Renderers.Sum(Triangles)} triangles";
            foreach (var g in Renderers.GroupBy(r => r.name.Split(' ')[0]).OrderByDescending(g => g.Sum(Triangles)).Take(14)) report += $"\n  {g.Key}: {g.Count()} x, {g.Sum(Triangles)}";
            int worst = 0, worstDraws = 0;
            foreach (var (eye, pitch, fov) in new[] { (new Vector3(66, 33, 26), 34f, 100f), (new Vector3(128, 130, 20), 38f, 100f), (new Vector3(66, 15, 40), 20f, 100f), (new Vector3(30, 9.7f, 118), 5f, 100f) })
                for (int yaw = 0; yaw < 360; yaw += 45)
                {
                    world.Nodes.Look(eye);          // trees near this eye are finer
                    rig.Head.position = eye; rig.Head.rotation = Quaternion.Euler(pitch, yaw, 0); rig.Camera.fieldOfView = fov; rig.Camera.aspect = 1;
                    var planes = GeometryUtility.CalculateFrustumPlanes(rig.Camera);
                    int seen = 0, draws = 0;
                    foreach (var r in Renderers)
                    {
                        bool view = GeometryUtility.TestPlanesAABB(planes, r.bounds);
                        // things that throw a shadow are drawn again for the shadow, when they are near enough
                        bool shadow = r.shadowCastingMode != ShadowCastingMode.Off && r.bounds.SqrDistance(eye) < 250 * 250;
                        int n = (view ? 1 : 0) + (shadow ? 1 : 0);
                        seen += n * Triangles(r); draws += n;
                    }
                    worst = Mathf.Max(worst, seen); worstDraws = Mathf.Max(worstDraws, draws);
                }
            Debug.Log(report + $"\n  worst view with shadows: {worst} triangles, {worstDraws} draws");
            Assert.LessOrEqual(worst, 850000, "the world leaves too little for people and houses (limit of the game: 1.2 million)");
            Assert.LessOrEqual(worstDraws, 150, "the world leaves too few draw calls (limit of the game: 600)");
        }

        [Test]
        public void TickMakesNoMemoryAndIsQuick()
        {
            world.SetFading(0.5f); Run(5);
            world.SetNodes(sim.Nodes);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 300; i++) { world.SetNodes(sim.Nodes); world.Weather.Tick(0.011f, rig); world.Fading.Tick(0.011f); world.Nodes.Tick(0.011f); }
            double ms = clock.Elapsed.TotalMilliseconds / 300;
            int made = Garbage.Count(() => { for (int i = 0; i < 300; i++) { world.SetNodes(sim.Nodes); world.Weather.Tick(0.011f, rig); world.Fading.Tick(0.011f); world.Nodes.Tick(0.011f); world.Life.Tick(0.011f, rig); } });
            clock.Restart();
            for (int i = 0; i < 300; i++) world.Life.Tick(0.011f, rig);
            Debug.Log($"CM WORLD tick {ms:0.000} ms + life {clock.Elapsed.TotalMilliseconds / 300:0.000} ms, {made} allocations in 300 frames");
            world.SetFading(0);
            Assert.Less(made, 300, "garbage in every frame");
            Assert.Less(ms, 1.5);
        }

        // ---------- places ----------

        [Test]
        public void PlacesAgreeWithTheRules()
        {
            var map = sim.Map;
            for (float x = 1; x < 256; x += 5)
                for (float z = 1; z < 256; z += 5)
                {
                    var p = new V2(x, z);
                    Vector3 w = world.ToWorld(p);
                    Assert.AreEqual(x, w.x); Assert.AreEqual(z, w.z);
                    if (world.Land.OnBridge(x, z, out _)) Assert.GreaterOrEqual(w.y, map.HeightAt(x, z) - 0.25f);
                    else if (map.Walkable(p)) Assert.AreEqual(map.HeightAt(x, z), w.y, 0.45f, "at " + x + ", " + z);       // near the bridge the map has a ramp
                    Assert.AreEqual(x, world.ToSim(w).X); Assert.AreEqual(z, world.ToSim(w).Z);
                    // water is drawn where the rules have deep water
                    if (map.IsWater(p) && !world.Land.OnBridge(x, z, out _)) Assert.Less(w.y, LandShape.WaterLevel, "no water at " + x + ", " + z);
                    if (map.Walkable(p)) Assert.Greater(w.y, LandShape.WaterLevel - 0.75f, "deep water where people walk: " + x + ", " + z);
                }
        }

        [Test]
        public void BridgeIsOverTheRiverAndCarriesPeople()
        {
            Vector3 middle = world.ToWorld(new V2(110, 130));
            Assert.Greater(middle.y, 0.6f);
            Assert.Less(world.Land.Height(110, 130), LandShape.WaterLevel - 0.5f, "no river under the bridge");
            // walking over it there is no jump
            Assert.IsTrue(world.Land.Bridge(out Vector2 at, out Vector2 across, out _));
            float last = world.Land.Stand(at.x - across.x * 14, at.y - across.y * 14);
            for (float u = -14; u < 14; u += 0.25f)
            {
                float h = world.Land.Stand(at.x + across.x * u, at.y + across.y * u);
                Assert.Less(Mathf.Abs(h - last), 0.35f, "a jump at " + u);
                last = h;
            }
        }

        [Test]
        public void RayFindsTheGround()
        {
            for (int i = 0; i < 200; i++)
            {
                var target = new Vector3(4 + 248 * ((i * 0.618f) % 1), 0, 4 + 248 * ((i * 0.381f) % 1));
                target.y = world.Land.Surface(target.x, target.z);
                var eye = new Vector3(128, 45, 100);
                Assert.IsTrue(world.RayToGround(new Ray(eye, (target - eye).normalized), out Vector3 hit));
                // a hill may stand in the way, but then the hit is nearer
                Assert.LessOrEqual(Vector3.Distance(eye, hit), Vector3.Distance(eye, target) + 0.3f);
                Assert.AreEqual(world.Land.Surface(hit.x, hit.z), hit.y, 0.01f);
                if (Vector3.Distance(eye, hit) > Vector3.Distance(eye, target) - 1) Assert.Less(Vector3.Distance(hit, target), 1.2f);
            }
            Assert.IsFalse(world.RayToGround(new Ray(new Vector3(128, 33, 128), Vector3.up), out _));
            Assert.IsTrue(world.RayToGround(new Ray(new Vector3(128, 33, 128), new Vector3(0, 0.02f, 1).normalized), out Vector3 mountain), "a ray must hit the mountains");
            Assert.Greater(mountain.z, 600);
        }

        // ---------- trees ----------

        [Test]
        public void TreesAreJoinedAndFallAndStandAgain()
        {
            var nodes = sim.Nodes.Select(n => new NodeState { Id = n.Id, Kind = n.Kind, Pos = n.Pos, Amount = n.Amount }).ToList();
            world.SetNodes(nodes);
            Assert.AreEqual(nodes.Count, world.Nodes.Count);
            int tree = nodes.FindIndex(n => n.Kind == ResourceKind.Wood), gold = nodes.FindIndex(n => n.Kind == ResourceKind.Gold), full = nodes[tree].Amount, goldFull = nodes[gold].Amount;
            Assert.AreEqual("tile", world.Nodes.ShownAs(tree)); Assert.AreEqual("single", world.Nodes.ShownAs(gold));
            Assert.LessOrEqual(world.Nodes.JoinedMeshes, 60);

            nodes[tree].Amount = full - 10; world.SetNodes(nodes); Run(1);
            Assert.AreEqual("single", world.Nodes.ShownAs(tree), "a tree that is being cut is an own object");
            nodes[tree].Amount = 0; nodes[gold].Amount = 0; world.SetNodes(nodes); Run(0.5f);
            Assert.AreEqual("single", world.Nodes.ShownAs(tree), "it is falling");
            Run(6);
            Assert.AreEqual("gone", world.Nodes.ShownAs(tree)); Assert.AreEqual("gone", world.Nodes.ShownAs(gold));

            // Return by Death: the anchor has the old valley
            nodes[tree].Amount = full; nodes[gold].Amount = goldFull; world.SetNodes(nodes); Run(1);
            Assert.AreEqual("tile", world.Nodes.ShownAs(tree)); Assert.AreEqual("single", world.Nodes.ShownAs(gold));
            world.SetNodes(sim.Nodes);
        }

        // ---------- mood ----------

        [Test]
        public void HoursAreDifferentAndHideRestoresTheScene()
        {
            var sky = RenderSettings.skybox;
            Assert.IsNotNull(sky); Assert.IsTrue(RenderSettings.fog);
            world.SetHour(0); float early = world.Weather.SunDirection.y; Color red = RenderSettings.fogColor; float bright = RenderSettings.sun.intensity;
            world.SetSunCover(1); Assert.Less(RenderSettings.sun.intensity, bright * 0.4f); world.SetSunCover(0);
            world.SetHour(1); Assert.Greater(world.Weather.SunDirection.y, early + 0.3f); Assert.AreNotEqual(red, RenderSettings.fogColor);
            var root = world.Root;
            world.Hide();
            Assert.AreNotSame(sky, RenderSettings.skybox); Assert.IsFalse(root.activeSelf);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            world.Show(sim.Setup.ValleyId, SimFactory.Create(new MatchSetup { Seed = 99 }).Map);     // the same valley in another match
            Assert.AreSame(root, world.Root, "the valley was built twice");
            Assert.Less(clock.Elapsed.TotalSeconds, 0.6); Assert.AreSame(sky, RenderSettings.skybox);
        }

        [Test]
        public void FadingComesAndColourReturns()
        {
            world.SetFading(0); Assert.AreEqual(0, Shader.GetGlobalVector(ShaderNames.Fading).z, 0.001f);
            world.SetFading(0.3f); Run(3); float far = world.Fading.LineZ;
            Assert.Greater(far, 500, "at the shrine the grey line lies across the mountains");
            Assert.Greater(world.Fading.SplintersShown, 0);
            world.SetFading(1); Run(3); Assert.Less(world.Fading.LineZ, 180); Assert.Greater(world.Fading.LineZ, 140);
            Vector3 totem = world.ToWorld(new V2(200, 200));
            Vector4 fade = Shader.GetGlobalVector(ShaderNames.Fading);
            Assert.Greater((totem.z - fade.x) / fade.y, 0.9f, "the ground at the enemy totem is grey");
            world.StartColourWave(totem); Run(5);
            Assert.IsTrue(world.Fading.WaveRuns); Assert.Greater(world.Fading.WaveRadius, 150); float r = Shader.GetGlobalVector(ShaderNames.ColourWave).w; Assert.AreEqual(world.Fading.WaveRadius, r, 0.1f);
            Run(11);
            Assert.IsFalse(world.Fading.WaveRuns); Assert.AreEqual(0, world.Fading.Amount); Assert.AreEqual(0, world.Fading.SplintersShown);
        }

        /// DESIGN.md S13: the colour comes back to the grey ground around the war totem.
        [Test]
        public void TheBurntGroundOfTheCampTurnsGreen()
        {
            Vector3 camp = world.ToWorld(new V2(182, 214));
            rig.Head.position = camp + Vector3.up * 14; rig.Head.rotation = Quaternion.Euler(90, 0, 0); rig.Camera.fieldOfView = 40;
            float Green()
            {
                Texture2D t = Shots.Take(rig.Camera, 64, 64); float g = 0;
                foreach (Color c in t.GetPixels()) g += c.g - (c.r + c.b) / 2;
                Object.DestroyImmediate(t); return g / 4096;
            }
            world.SetFading(0); float war = Green();
            world.SetFading(0.6f); world.StartColourWave(world.ToWorld(new V2(200, 200))); Run(4); float wave = Green(); Run(12); float after = Green();
            world.SetFading(0); float again = Green();
            Debug.Log($"CM ASH green: war {war:0.000}, in the wave {wave:0.000}, after it {after:0.000}, next war {again:0.000}");
            Assert.Less(war, 0.08f, "the camp is burnt"); Assert.Greater(wave, war + 0.08f); Assert.Greater(after, war + 0.08f, "the colour goes away again after the wave");
            Assert.AreEqual(war, again, 0.02f, "a new war starts with burnt ground");
        }

        [Test]
        public void GustMovesAndEnds()
        {
            int before = world.Life.BirdsFlying;
            Vector3 wood = world.ToWorld(new V2(35, 90));
            world.Gust(wood, Vector3.forward, 14); Run(0.5f);
            Vector4 g = Shader.GetGlobalVector(ShaderNames.Gust);
            Assert.AreEqual(14, g.w, 1.5f); Assert.AreEqual(wood.x, g.x, 0.01f);
            Assert.Greater(world.Life.BirdsFlying, before, "birds rise from the wood");
            Run(8);
            Assert.IsFalse(world.Weather.GustActive); Assert.AreEqual(0, Shader.GetGlobalVector(ShaderNames.Gust).w);
        }

        /// Clouds stay in their height, never leave the sky empty, and get thin where the giant looks at the ground.
        [Test]
        public void CloudsKeepOutOfTheEyes()
        {
            rig.Blink(new Vector3(128, 0, 60), 0, ViewLevel.Sky);
            rig.Head.position = new Vector3(128, 130, 40); rig.Head.rotation = Quaternion.Euler(42, 0, 0);
            Run(8);
            for (float t = 0; t < 200; t += 5)
            {
                Run(5, 0.1f);
                int shown = 0;
                for (int i = 0; i < world.Weather.CloudCount; i++)
                {
                    Vector3 c = world.Weather.CloudAt(i);
                    if (c.y > 200) continue;
                    Assert.IsTrue(c.y >= 60 && c.y <= 90, "height " + c.y);
                    if (world.Weather.CloudShown(i) > 0.5f) shown++;
                    Vector3 to = c - rig.Head.position; float along = Vector3.Dot(to, rig.Head.forward);
                    if (along > 0 && Vector3.Cross(to, rig.Head.forward).magnitude / along < 0.2f) Assert.Less(world.Weather.CloudShown(i), 0.35f, "a cloud in the way");
                }
                Assert.Greater(shown, 2);
            }
            rig.Blink(Vector3.zero, 0, ViewLevel.Human);
        }

        [Test]
        public void NothingOfTheHamletStandsInThePlayArea()
        {
            foreach (var t in world.Land.Look.Things) Assert.Greater(LandShape.Outside(t.X, t.Z), 1, t.Id);
            foreach (var r in Renderers.Where(r => r.name == "Splinters"))
                foreach (var v in r.GetComponent<MeshFilter>().sharedMesh.vertices) Assert.Greater(LandShape.Outside(v.x, v.z), 0, "glass in the play area");
        }

        [Test]
        public void OtherMapsWorkToo()
        {
            var other = (ValleyWorld)WorldFactory.Create(services);
            Assert.IsFalse(other.RayToGround(new Ray(Vector3.up, Vector3.down), out _), "nothing is shown yet");
            other.SetFading(0.5f); other.SetHour(0.5f); other.SetNodes(sim.Nodes); other.Gust(Vector3.zero, Vector3.up, 5); other.Hide();
            other.Show("a flat test", new FlatMap());
            Assert.AreEqual(3, other.ToWorld(new V2(100, 100)).y);
            Assert.IsTrue(other.RayToGround(new Ray(new Vector3(60, 50, 60), Vector3.down), out Vector3 p)); Assert.AreEqual(3, p.y, 0.01f);
            Assert.Greater(other.Land.Height(128, 2300), 180);
            var root = other.Root;
            other.Hide(); Object.DestroyImmediate(root);
            world.Hide(); world.Show(sim.Setup.ValleyId, sim.Map);
        }

        sealed class FlatMap : IValleyMap
        {
            public float HeightAt(float x, float z) => 3;
            public bool Walkable(V2 p) => true;
            public bool IsWater(V2 p) => false;
            public bool CanPlace(BuildingKind kind, V2 p, int quarterTurns) => true;
        }
    }
}
