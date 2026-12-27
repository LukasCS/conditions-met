// The hands in the running battle, the return after a fall, and the limits of the design (DESIGN.md 17.4).
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CM.App;
using CM.Battle;
using CM.Contracts;
using CM.Core;
using CM.Player;
using CM.World;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;

namespace CM.Tests.PlayTests
{
    public class BattlePlayTests : PlayBase
    {
        V2 Hall => Sim.Buildings.First(b => b.Kind == BuildingKind.Hall).Pos;
        UnitState Unit(int id) => Sim.Units.FirstOrDefault(u => u.Id == id);

        [UnityTest, Timeout(Limit)]
        public IEnumerator LiftAndDropByFakeHand()
        {
            yield return Start(StageIds.Battle);
            yield return Wait(5);
            yield return Do(Bot.Lift(UnitKind.Villager));
            int id = Bot.Held;
            Assert.AreEqual(UnitKind.Villager, Unit(id).Kind);
            yield return Wait(0.6f);
            App.SavePicture("play-lift", 1280, 720);
            int wood = Sim.Player.Wood;
            yield return Do(Bot.DropOnTree());
            yield return Wait(4);
            Assert.AreEqual(Activity.Gather, Unit(id).Activity);
            yield return Do(Bot.Until(() => Sim.Player.Wood > wood, 90, "wood"));
            Assert.IsEmpty(Bad, string.Join("\n", Bad));
        }

        [UnityTest, Timeout(Limit)]
        public IEnumerator PathByFakeHand()
        {
            yield return Start(StageIds.Battle);
            yield return Wait(5);
            yield return Do(Bot.Select(UnitKind.Swordsman));
            int[] who = App.Battle.Selected.ToArray();
            var goal = new V2(Hall.X + 45, Hall.Z - 8);
            yield return Do(Bot.Line(new V2(Hall.X + 12, Hall.Z - 12), new V2(Hall.X + 30, Hall.Z - 16), goal));
            Assert.AreEqual(CommandType.Path, App.Battle.LastCommand.Type);
            CollectionAssert.AreEquivalent(who, App.Battle.LastCommand.Units);
            yield return Wait(4);
            App.SavePicture("play-path", 1280, 720);
            yield return Do(Bot.Until(() => who.All(i => (Unit(i).Pos - goal).Length < 6), 60, "the soldiers arrive"));
            Assert.IsEmpty(Bad, string.Join("\n", Bad));
        }

        [UnityTest, Timeout(Limit)]
        public IEnumerator WindByFakeHand()
        {
            yield return Start(StageIds.Battle);
            yield return Wait(3);
            var at = new V2(Hall.X + 26, Hall.Z - 8);
            var ids = new List<int>();
            for (int i = 0; i < 5; i++) ids.Add(SimDev.Spawn(Sim, UnitKind.Skrit, Team.Enemy, new V2(at.X, at.Z - 2 + i)));
            yield return null; yield return null;
            Dictionary<int, V2> from = ids.ToDictionary(i => i, i => Unit(i).Pos);
            yield return Do(Bot.Wind(at, new V2(1, 0)));
            Assert.AreEqual(CommandType.CastWind, App.Battle.LastCommand.Type);
            yield return Wait(0.3f);
            App.SavePicture("play-wind", 1280, 720);
            yield return Wait(0.4f);
            int flown = ids.Count(i => Unit(i) == null || Unit(i).Pos.X - from[i].X > 3);
            Assert.GreaterOrEqual(flown, 4, "the wind did not push them");
            Assert.Greater(Sim.Player.CooldownLeft[(int)PowerKind.Wind], 0);
            Assert.IsEmpty(Bad, string.Join("\n", Bad));
        }

        /// A whole war from the first second to the fallen totem in the real game, without a developer key: the simple player of
        /// CM.Core gives the commands, and everything is shown while it happens.
        [UnityTest, Timeout(Limit)]
        public IEnumerator AWholeWarIsWonInTheRealGame()
        {
            yield return Start(StageIds.AboveTheWorld);                 // from the story, so that S13 finds the village of the war
            yield return Do(Bot.Play(StageIds.AboveTheWorld));
            yield return Wait(1);
            ISim war = Sim;
            var player = new SimBot { Every = 1, AgeWith = 12 };         // it thinks once in every picture = about every half second of the war
            App.Battle.Speed = 15;
            int most = 0, frames = 0; float nextShot = 300;
            for (; frames < 9000 && war.Result == MatchResult.Running; frames++)
            {
                player.Think(war);
                yield return null;
                Assert.AreSame(war, Sim);
                most = Mathf.Max(most, war.Units.Count);
                if (war.Time < nextShot) continue;
                App.SavePicture("play-war-" + (int)(nextShot / 60) + "min", 1280, 720);
                nextShot += 300;
            }
            App.Battle.Speed = 1;
            Debug.Log($"CM WAR {war.Result} after {war.Time / 60:0.0} minutes, {frames} pictures, most people at once {most}, level {war.Player.HeroLevel}, age {war.Player.Age}, anchors {string.Join(" ", App.Battle.AnchorNumbers)}");
            Assert.AreEqual(MatchResult.Won, war.Result);
            CollectionAssert.IsSubsetOf(new[] { 1, 3 }, App.Battle.AnchorNumbers.ToArray(), "moments to return to");
            yield return Do(Bot.Until(() => App.StageId == StageIds.End, 30, "the victory"));
            Assert.AreSame(war, Sim, "the village of the war is not shown in the last scene");
            yield return Wait(20);
            App.SavePicture("play-war-won", 1280, 720);
            Assert.IsEmpty(Bad, string.Join("\n", Bad));
        }

        /// To the Banner Age, so that there are two moments to go back to.
        IEnumerator SecondAge()
        {
            SimDev.AddResources(Sim, 3000);
            SimDev.Build(Sim, BuildingKind.Barracks, Team.Player, Bot.FreePlace(BuildingKind.Barracks, new V2(Hall.X - 16, Hall.Z - 14)));
            SimDev.Build(Sim, BuildingKind.Storehouse, Team.Player, Bot.FreePlace(BuildingKind.Storehouse, new V2(Hall.X + 12, Hall.Z - 18)));
            SimDev.Build(Sim, BuildingKind.Farm, Team.Player, Bot.FreePlace(BuildingKind.Farm, new V2(Hall.X - 16, Hall.Z + 4)));
            Sim.Enqueue(new Command { Type = CommandType.AdvanceAge });
            App.Battle.Speed = 4;
            yield return Do(Bot.Until(() => Sim.Player.Age == 2, 60, "the Banner Age"));
            App.Battle.Speed = 1;
            yield return Wait(1);
        }

        /// The Hall falls, the dark comes, he takes one light.
        IEnumerator FallAndTake(int anchor, string shot)
        {
            float then = App.Battle.Anchors[anchor].Time;
            int life = App.Services.Run.Life;
            SimDev.Lose(Sim);
            yield return Do(Bot.Until(() => App.Returning != null, 20, "the dark"));
            yield return Do(Bot.Until(() => CM.Story.StoryStages.TryGetTarget("anchor." + (anchor + 1), out _), 60, "the lights"));
            yield return Wait(1);
            if (shot != "") App.SavePicture(shot, 1280, 720);
            yield return Do(Bot.Touch("anchor." + (anchor + 1), 0.5f));
            yield return Do(Bot.Until(() => App.Returning == null, 30, "the way back"));
            Assert.AreEqual(life + 1, App.Services.Run.Life);
            Assert.AreEqual(MatchResult.Running, Sim.Result);
            Assert.AreEqual(then, Sim.Time, 1.5f, "not the chosen moment");
            Assert.AreEqual(StageIds.Battle, App.StageId);
            yield return Wait(3);
        }

        [UnityTest, Timeout(Limit)]
        public IEnumerator FallReturnsToChosenAnchor()
        {
            yield return Start(StageIds.Battle);
            yield return Wait(2);
            SimDev.GiveXp(Sim, 500);
            yield return SecondAge();
            int level = Sim.Player.HeroLevel;
            Assert.Greater(level, 1);
            Assert.GreaterOrEqual(App.Battle.Anchors.Count, 1);
            Debug.Log("CM ANCHORS " + string.Join(" ", App.Battle.AnchorNumbers));
            int last = App.Battle.Anchors.Count - 1;
            yield return FallAndTake(last, "play-return-first");
            Assert.AreEqual(2, Sim.Player.Age, "the age at the chosen moment");
            Assert.AreEqual(level, Sim.Player.HeroLevel, "the hero keeps his level");
            App.SavePicture("play-second-life", 1280, 720);
            NoMagenta(App.Services.Rig.Camera, "the second life");
            Assert.IsEmpty(Bad, string.Join("\n", Bad));
        }

        [UnityTest, Timeout(Limit)]
        public IEnumerator SecondFallAlsoReturns()
        {
            yield return Start(StageIds.Battle);
            yield return Wait(2);
            for (int i = 0; i < 4; i++) yield return FallAndTake(0, i == 1 ? "play-return-second" : "");
            Assert.AreEqual(5, App.Services.Run.Life);
            // The hands still work after four deaths.
            yield return Do(Bot.Lift(UnitKind.Villager));
            yield return Do(Bot.DropOnTree());
            Assert.IsEmpty(Bad, string.Join("\n", Bad));
        }

        [UnityTest, Timeout(Limit)]
        public IEnumerator ReturnAtTheShrineIsNoLoss()
        {
            yield return Start(StageIds.Battle);
            yield return Wait(2);
            Assert.IsTrue(App.Battle.TryGetTarget("shrine", out _), "the shrine cannot be touched");
            yield return Do(Bot.Touch("shrine"));
            yield return Wait(0.3f);
            Assert.IsNull(App.Returning, "one touch must not be enough");
            yield return Do(Bot.Touch("shrine"));
            yield return Do(Bot.Until(() => App.Returning != null, 10, "the dark"));
            yield return Do(Bot.Touch("anchor.1", 0.5f));
            yield return Do(Bot.Until(() => App.Returning == null, 30, "the way back"));
            Assert.AreEqual(2, App.Services.Run.Life);
            Assert.IsEmpty(Bad, string.Join("\n", Bad));
        }

        [UnityTest, Timeout(Limit)]
        public IEnumerator NoTableRule()
        {
            yield return Start(StageIds.Battle);
            yield return Wait(2);
            Vector3 head = App.Services.Rig.Head.position;
            // Straight ahead at the height of his eyes there is always land: mountains, not the edge of a board.
            for (int k = 0; k < 72; k++)
            {
                float a = k * 5 * Mathf.Deg2Rad;
                var way = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Assert.IsTrue(App.Services.World.RayToGround(new Ray(head, way), out Vector3 p), $"nothing stands in direction {k * 5}");
                Assert.Greater((p - head).magnitude, 200, "a wall near the player");
            }
            // The land goes on under him to all sides, far over the play area.
            foreach (float d in new[] { 300f, 600f, 1200f })
                for (int k = 0; k < 8; k++)
                {
                    float a = k * Mathf.PI / 4;
                    var from = new Vector3(128 + Mathf.Cos(a) * d, 900, 128 + Mathf.Sin(a) * d);
                    Assert.IsTrue(App.Services.World.RayToGround(new Ray(from, Vector3.down), out _), $"no land {d} m away");
                }
            foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include))
                Assert.IsFalse(go.name.ToLowerInvariant().Contains("table") && !go.name.ToLowerInvariant().Contains("stable"), go.name);
        }

        [UnityTest, Timeout(Limit)]
        public IEnumerator EveryArtIdExists()
        {
            yield return Start(StageIds.Dark);
            foreach (string id in ArtIds.All.Where(i => !i.Contains("unknown")))
            {
                Assert.IsTrue(App.Services.Art.AllIds.Contains(id), id + " has no model");
                GameObject go = App.Services.Art.Create(id, null);
                Assert.IsNotNull(go.GetComponentInChildren<Renderer>(true), id);
                Object.Destroy(go);
            }
            yield return null;
        }

        /// 160 units fight before his eyes.
        IEnumerator BigFight()
        {
            yield return Start(StageIds.Battle);
            App.Battle.Paused = true; yield return Models(); App.Battle.Paused = false;      // numbers from the time of building models mean nothing
            yield return Wait(2);
            V2 h = Hall;
            for (int i = 0; Sim.Units.Count < 160 && i < 400; i++)
                SimDev.Spawn(Sim, i % 2 == 0 ? (i % 6 == 0 ? UnitKind.Archer : UnitKind.Swordsman) : (i % 5 == 0 ? UnitKind.GorrakWarrior : UnitKind.Skrit),
                    i % 2 == 0 ? Team.Player : Team.Enemy, new V2(h.X + 14 + i % 16 * 2, h.Z - 16 + i / 16 * 2));
            yield return Wait(0.5f);
            Assert.GreaterOrEqual(Sim.Units.Count, 150);
        }

        [UnityTest, Timeout(Limit)]
        public IEnumerator TriangleLimits()
        {
            yield return BigFight();
            Camera camera = App.Services.Rig.Camera;
            camera.fieldOfView = 100;                                   // about one eye of a headset
            var target = new RenderTexture(1024, 1024, 24);
            camera.targetTexture = target;
            using (var triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count"))
            using (var calls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"))
            using (var batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count"))
            {
                long most = 0, mostCalls = 0, mostPasses = 0;
                for (int i = 0; i < 20; i++) { yield return null; most = System.Math.Max(most, triangles.LastValue); mostCalls = System.Math.Max(mostCalls, calls.LastValue); mostPasses = System.Math.Max(mostPasses, batches.LastValue); }
                string report = $"CM DRAWN {most} triangles, {mostCalls} draw calls, {mostPasses} set pass calls with {Sim.Units.Count} units";
                // What the parts cost: without the shadows of each group, one after the other.
                foreach (var g in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude).Where(r => r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off)
                    .GroupBy(r => (r.transform.parent != null ? r.transform.parent.name : "") + "/" + r.name.Split(' ', '.')[0]).OrderByDescending(g => g.Count()).Take(14))
                {
                    var old = g.Select(r => (r, r.shadowCastingMode)).ToList();
                    foreach (var o in old) o.r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    long less = 0;
                    for (int i = 0; i < 4; i++) { yield return null; less = triangles.LastValue; }
                    report += $"\n  without the shadow of {g.Key} ({old.Count}): {less}";
                    foreach (var o in old) if (o.r != null) o.r.shadowCastingMode = o.shadowCastingMode;
                }
                Debug.Log(report);
                File.WriteAllText(Path.Combine(Path.GetDirectoryName(Shots.Folder), "play-drawn.txt"), report);
                camera.targetTexture = null; target.Release();
                Assert.Greater(most, 100000, "the counter did not work");
                Assert.LessOrEqual(most, 1200000 * 2, "even both eyes together have more triangles than allowed for them");
                Assert.LessOrEqual(most, 1200000, "limit of the design for one picture");
            }
        }

        [UnityTest, Timeout(Limit)]
        public IEnumerator FrameTimeFlat()
        {
            yield return BigFight();
            Time.captureDeltaTime = 0;
            Camera camera = App.Services.Rig.Camera;
            var target = new RenderTexture(2048, 2048, 24) { antiAliasing = 4 };
            camera.targetTexture = target;
            var one = new Texture2D(1, 1, TextureFormat.RGB24, false);
            for (int i = 0; i < 60; i++) yield return null;
            const int N = 300;
            var ms = new List<float>(N); var scene = new List<float>(N);
            for (int i = 0; i < N; i++)
            {
                var clock = System.Diagnostics.Stopwatch.StartNew();
                yield return null;                                      // one whole frame with its picture
                RenderTexture.active = target;
                one.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);             // wait until the graphics card has finished
                RenderTexture.active = null;
                ms.Add((float)clock.Elapsed.TotalMilliseconds); scene.Add(App.StageMilliseconds);
            }
            camera.targetTexture = null; target.Release(); Object.Destroy(one);
            ms.Sort();
            string report = $"CM FRAME {Sim.Units.Count} units, {N} frames with picture 2048 x 2048: average {ms.Average():0.0} ms, middle {ms[N / 2]:0.0}, 95 % under {ms[N * 95 / 100]:0.0}, worst {ms[N - 1]:0.0}; battle code {scene.Average():0.00} ms";
            Debug.Log(report);
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(Shots.Folder), "play-frame-time.txt"), report);
            App.SavePicture("play-160", 1280, 720);
            Assert.Less(ms.Average(), 20, report);
        }

        [UnityTest, Timeout(Limit)]
        public IEnumerator NoErrorsInLog()
        {
            // All scenes one after the other, also in a wrong order: nothing may break when a scene ends early.
            yield return Start(StageIds.Fitting);
            var order = StageIds.Story.Take(12).Append(StageIds.Battle).Append(StageIds.End).ToList();
            order.AddRange(new[] { StageIds.End, StageIds.Room, StageIds.Battle, StageIds.HeartAttack, StageIds.Race, StageIds.Letters, StageIds.Goddess, StageIds.AboveTheWorld, StageIds.Battle, StageIds.End });
            foreach (string id in order)
            {
                App.GoTo(id);
                yield return Wait(1.5f);
                Assert.IsFalse(Bad.Count > 0, id + ": " + string.Join("\n", Bad));
            }
        }
    }
}
