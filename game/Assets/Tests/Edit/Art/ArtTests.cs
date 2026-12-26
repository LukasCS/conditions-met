// What the other packages may rely on: ids, triangle limits, child names, hands, unit animation, shaders.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CM.Art;
using CM.Contracts;
using CM.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace CM.Tests.ArtTests
{
    public class ArtTests
    {
        static ArtStore Store => (ArtStore)Studio.Art;
        static readonly List<GameObject> made = new List<GameObject>();
        static GameObject Make(string id) { var go = Studio.Art.Create(id, null); made.Add(go); return go; }

        [TearDown] public void Clean() { foreach (var go in made) if (go != null) Object.DestroyImmediate(go); made.Clear(); }

        static Transform Deep(Transform t, string name) { if (t.name == name) return t; foreach (Transform c in t) { var f = Deep(c, name); if (f != null) return f; } return null; }

        static int Triangles(GameObject go)
        {
            int n = 0; foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { Mesh m = r is SkinnedMeshRenderer s ? s.sharedMesh : r.GetComponent<MeshFilter>() ? r.GetComponent<MeshFilter>().sharedMesh : null; if (m != null) for (int i = 0; i < m.subMeshCount; i++) n += (int)(m.GetIndexCount(i) / 3); }
            return n;
        }

        // ---- ids and sizes ----

        [Test]
        public void EveryContractIdHasItsOwnModel()
        {
            foreach (string id in ArtIds.All)
            {
                Assert.IsNotNull(Store.Find(id), id + " would be a magenta box");
                var go = Make(id); Assert.AreEqual(id, go.name); Assert.Greater(Triangles(go), 0, id);
            }
        }

        [Test]
        public void EveryModelIsSound()
        {
            var bad = new List<string>();
            foreach (string id in Store.AllIds)
            {
                var go = Make(id);
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    if (r is ParticleSystemRenderer || r.GetComponent<TMPro.TMP_Text>()) continue;
                    Mesh m = r is SkinnedMeshRenderer s ? s.sharedMesh : r.TryGetComponent(out MeshFilter f) ? f.sharedMesh : null; if (m == null) { bad.Add(id + ": " + r.name + " has no mesh"); continue; }
                    if (!m.isReadable) bad.Add(id + ": mesh can not be read");
                    if (r.sharedMaterials.Length != m.subMeshCount || r.sharedMaterials.Any(x => x == null || !x.shader.name.StartsWith("CM/"))) bad.Add(id + ": " + r.name + " materials");
                    var pos = m.vertices; var nor = m.normals; var col = m.colors;
                    if (col.Length != pos.Length) bad.Add(id + ": " + r.name + " has no colours");
                    for (int i = 0; i < pos.Length; i++)
                    {
                        if (!(pos[i].sqrMagnitude < 1e6f)) { bad.Add(id + ": " + r.name + " broken point " + i); break; }
                        if (!(Mathf.Abs(nor[i].magnitude - 1) < 0.02f)) { bad.Add(id + ": " + r.name + " broken normal " + i + " " + nor[i]); break; }
                    }
                }
                Object.DestroyImmediate(go);
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        static int Limit(string id)
        {
            if (id == "unit.avatar" || id == "unit.troll") return 2000;
            if (id.StartsWith("unit.") || id == "prop.straw") return 900;
            if (id.StartsWith("building.") || id == "prop.mill") return 2500;
            if (id.StartsWith("nature.")) return 400;
            if (id == "goddess.ysmere") return 25000;
            if (id.StartsWith("hand.")) return 6000;
            if (id == "shrine.floor") return 6000;                       // not in the table of the design: one piece, seen from close by
            return 3000;                                                 // shrine, gifts, props
        }

        [Test]
        public void TriangleLimitsOfTheDesign()
        {
            var lines = new List<string>(); var over = new List<string>(); int room = 0;
            foreach (string id in Store.AllIds)
            {
                int n = Store.Find(id).Triangles; bool inRoom = id.StartsWith("room."); if (inRoom) room += n * (id == "room.can" ? 13 : id == "room.pizzabox" ? 6 : 1);
                lines.Add(id + " " + n); if (!inRoom && n > Limit(id)) over.Add(id + " has " + n + ", allowed " + Limit(id));
            }
            lines.Add("whole room with 13 cans and 6 boxes " + room); if (room > 60000) over.Add("the room has " + room);
            File.WriteAllLines(Path.Combine(Path.GetDirectoryName(Shots.Folder.TrimEnd('/', '\\')), "art-triangles.txt"), lines);
            Assert.IsEmpty(over, string.Join("\n", over));
        }

        [Test]
        public void ModelsAreBuiltFastEnough()
        {
            var clock = System.Diagnostics.Stopwatch.StartNew(); var store = (ArtStore)ArtFactory.Create(); long back = clock.ElapsedMilliseconds;
            Assert.IsTrue(store.Warm.Wait(60000)); long all = clock.ElapsedMilliseconds;
            var slow = new List<string>(); foreach (string id in store.AllIds) Assert.IsNotNull(store.Find(id), id);
            Debug.Log($"CM ART: Create returned after {back} ms, all {store.AllIds.Count} models were ready after {all} ms");
            Assert.Less(back, 1000, "Create must not wait for the models"); Assert.Less(all, 30000);
        }

        // ---- names ----

        [Test]
        public void PromisedPartsExist()
        {
            var want = new Dictionary<string, string[]>
            {
                ["room.window"] = new[] { "view", "rain" }, ["room.monitor"] = new[] { "screen" }, ["room.fridge"] = new[] { "door", "handle", "inside", "spot.room.can" }, ["room.lamp"] = new[] { "bulb" },
                ["room.calendar"] = Enumerable.Range(1, 10).Select(i => "page." + i).ToArray(), ["shrine.stone"] = new[] { "spot.gift" }, ["prop.mill"] = new[] { "sails" }, ["building.hall.1"] = new[] { "heart" }, ["building.hall.2"] = new[] { "heart" },
                ["goddess.ysmere"] = Enumerable.Range(1, 7).SelectMany(i => new[] { "spot.light." + i, "light." + i }).ToArray(),
                ["room.shell"] = new[] { "bed", "desk", "chair", "monitor", "mouse", "keyboard", "lamp", "shelf", "window", "photo", "letter", "calendar", "fridge", "can.1", "can.12", "pizzabox.1", "pizzabox.6" }.Select(n => "spot.room." + n).ToArray()
            };
            foreach (var w in want) { var go = Make(w.Key); foreach (string n in w.Value) Assert.IsNotNull(Deep(go.transform, n), w.Key + " needs " + n); }
        }

        [Test]
        public void SizesOfTheShrine()
        {
            Assert.AreEqual(1.09f, Make("shrine.stone").transform.Find("spot.gift").localPosition.y, 0.03f);
            for (int i = 1; i <= 7; i++)
            {
                var b = Bounds(Make("gift." + i), true); Assert.That(b.min.y, Is.InRange(-0.012f, 0.02f), "gift " + i + " stands on its place"); Assert.That(b.max.y, Is.InRange(0.15f, 0.30f), "gift " + i); Assert.Less(Mathf.Max(b.size.x, b.size.z), 0.27f, "gift " + i);
            }
            var floor = Bounds(Make("shrine.floor"), true); Assert.That(floor.max.y, Is.InRange(0.30f, 0.45f), "the highest point is the place to stand on");
            for (int i = 1; i <= 7; i++) Assert.That(Bounds(Make("shrine.banner." + i), true).max.y, Is.InRange(2.2f, 3.4f));
            Assert.AreNotEqual(Triangles(Make("shrine.banner")), 0);
        }

        static Bounds Bounds(GameObject go, bool solidOnly)
        {
            Bounds b = default; bool first = true;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) { if (solidOnly && !r.sharedMaterials.Any(m => m.shader.name == ShaderNames.Painted)) continue; if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
            return b;
        }

        // ---- hands ----

        [Test]
        public void HandsHaveThe26JointsAndFollowThem()
        {
            foreach (string id in Store.AllIds.Where(i => i.StartsWith("hand.")))
            {
                var go = Make(id); var joints = Enum.GetNames(typeof(HandJoint)); Assert.AreEqual(26, joints.Length);
                foreach (string j in joints) { Transform t = go.transform.Find(j); Assert.IsNotNull(t, id + " " + j); Assert.AreSame(go.transform, t.parent); }
                var skin = go.GetComponentInChildren<SkinnedMeshRenderer>(); Assert.IsNotNull(skin, id);
                var before = new Mesh(); skin.BakeMesh(before); Vector3 step = new Vector3(0, 0.05f, 0.02f);
                foreach (string j in joints) if (j.StartsWith("Index") && j != "IndexMetacarpal") go.transform.Find(j).position += step;
                var after = new Mesh(); skin.BakeMesh(after); Vector3[] a = before.vertices, b = after.vertices; int moved = 0, still = 0;
                for (int i = 0; i < a.Length; i++) { float d = (a[i] - b[i]).magnitude; if (Mathf.Abs(d - step.magnitude) < 0.002f) moved++; else if (d < 0.0005f) still++; }
                Assert.Greater(moved, 40, id + ": the first finger does not follow"); Assert.Greater(still, a.Length / 3, id + ": the rest of the hand must stay");
                Object.DestroyImmediate(before); Object.DestroyImmediate(after);
            }
        }

        [Test]
        public void LeftAndRightHandAreMirrored()
        {
            Transform l = Make(ArtIds.HandLeft).transform, r = Make(ArtIds.HandRight).transform;
            foreach (string j in Enum.GetNames(typeof(HandJoint))) { Vector3 a = l.Find(j).localPosition, b = r.Find(j).localPosition; Assert.Less((new Vector3(-a.x, a.y, a.z) - b).magnitude, 0.001f, j); }
            Assert.Greater(l.Find("ThumbTip").localPosition.x, l.Find("LittleTip").localPosition.x, "thumb of the left hand is on the right when the back of the hand looks up");
        }

        // ---- units ----

        [Test]
        public void UnitAnimationWritesTheAgreedBits()
        {
            var go = Make("unit.villager"); var r = go.GetComponent<MeshRenderer>(); uint first = r.GetShaderUserValue(), variant = first >> 18 & 63;
            Studio.Art.SetUnitAnimation(go, Activity.Gather, 0.5f, Team.Enemy, 1); uint v = r.GetShaderUserValue();
            Assert.AreEqual(128, v & 255); Assert.AreEqual((uint)Activity.Gather, v >> 8 & 15); Assert.AreEqual((uint)Team.Enemy, v >> 12 & 3); Assert.AreEqual(15, v >> 14 & 15); Assert.AreEqual(variant, v >> 18 & 63, "the look must stay");
            Studio.Art.SetUnitAnimation(go, Activity.Dying, 1, Team.Player, 0); Assert.AreEqual(255, r.GetShaderUserValue() & 255, "lies at the end");
            Studio.Art.SetUnitAnimation(go, Activity.Walk, 1, Team.Player, 0); Assert.AreEqual(0, r.GetShaderUserValue() & 255, "runs round");
            Studio.Art.SetUnitAnimation(null, Activity.Walk, 0, Team.Player, 0); Studio.Art.SetUnitAnimation(Make("nature.rock"), Activity.Walk, 0, Team.Player, 0);
            Assert.AreNotEqual(Make("unit.villager").GetComponent<MeshRenderer>().GetShaderUserValue() >> 18 & 63, variant, "the next one looks a little different");
        }

        static int Different(Color32[] a, Color32[] b) { int n = 0; for (int i = 0; i < a.Length; i++) if (Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b) > 40) n++; return n; }
        static Color32[] Picture(Studio s) { var t = Shots.Take(s.Camera, 320, 240); var p = t.GetPixels32(); Object.DestroyImmediate(t); return p; }

        [Test]
        public void EveryActivityAndTeamCanBeSeen()
        {
            using (var s = new Studio())
            {
                s.Ground(new Color32(0x86, 0xB2, 0x4C, 255));
                foreach (string id in ArtIds.All.Where(i => i.StartsWith("unit.")).Append("nature.sheep"))
                {
                    var go = s.Put(id, Vector3.zero, 145); var b = go.GetComponent<MeshRenderer>().bounds; float h = go.GetComponent<MeshFilter>().sharedMesh.vertices.Max(v => v.y);
                    s.Look(new Vector3(0, h * 0.8f, -h * 3.1f), new Vector3(0, h * 0.5f, 0), 32);
                    Studio.Art.SetUnitAnimation(go, Activity.Idle, 0, Team.Player, 0); var idle = Picture(s);
                    foreach (Activity a in id == "nature.sheep" ? new[] { Activity.Walk, Activity.Dying } : new[] { Activity.Walk, Activity.Attack, Activity.Dying, Activity.Held })
                    { Studio.Art.SetUnitAnimation(go, a, a == Activity.Dying ? 1 : a == Activity.Attack ? 0.45f : 0.25f, Team.Player, 0); Assert.Greater(Different(idle, Picture(s)), 60, id + " " + a); }
                    Studio.Art.SetUnitAnimation(go, Activity.Idle, 0, Team.Player, 1); Assert.Greater(Different(idle, Picture(s)), 200, id + " flash");
                    if (id != "nature.sheep" && !Recipes.IsEnemy(id)) { Studio.Art.SetUnitAnimation(go, Activity.Idle, 0, Team.Enemy, 0); Assert.Greater(Different(idle, Picture(s)), 40, id + " colours of the side"); }
                    Object.DestroyImmediate(go);
                }
            }
        }

        [Test]
        public void SetLookChangesEveryKindOfModel()
        {
            using (var s = new Studio())
                foreach (string id in new[] { "building.house.1", "unit.swordsman", "room.can", "gift.1", "goddess.ysmere", "hand.left" })
                {
                    var go = s.Put(id, Vector3.zero, 180); Bounds b = default; foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (b.size == Vector3.zero) b = r.bounds; else b.Encapsulate(r.bounds); }
                    s.Look(b.center + new Vector3(0, b.size.y * 0.3f, -b.size.magnitude * 1.3f), b.center, 40); var plain = Picture(s);
                    ShaderNames.SetLook(go, 1, 0, Color.white); Assert.Greater(Different(plain, Picture(s)), 100, id + " glow");
                    ShaderNames.SetLook(go, 0, 1, Color.white); Assert.Greater(Different(plain, Picture(s)), 60, id + " grey");
                    ShaderNames.SetLook(go, 0, 0, Color.white); Assert.Less(Different(plain, Picture(s)), 60, id + " back again"); Object.DestroyImmediate(go);
                }
        }

        // ---- goddess ----

        [Test]
        public void GoddessObeysAndHerEyesHaveTheRightHeight()
        {
            var go = Make("goddess.ysmere"); float Eyes() => (Deep(go.transform, "EyeL").position.y + Deep(go.transform, "EyeR").position.y) / 2;
            Assert.AreEqual(2.42f, Eyes(), 0.02f); ArtSheets.Tell(go, "SetKneel", 1f); Assert.AreEqual(1.45f, Eyes(), 0.02f); ArtSheets.Tell(go, "SetKneel", (object)0f);
            Vector3 hand = Deep(go.transform, "HandL").position; ArtSheets.Tell(go, "SetOffer", 1f); Assert.Greater((Deep(go.transform, "HandL").position - hand).magnitude, 0.2f); ArtSheets.Tell(go, "SetOffer", (object)0f);
            int On() { int n = 0; foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("crack.") && t.gameObject.activeSelf) n++; return n; }
            ArtSheets.Tell(go, "SetCracks", (object)0f); int none = On(); ArtSheets.Tell(go, "SetCracks", 1f); Assert.Less(none, 3); Assert.AreEqual(18, On());
            ArtSheets.Tell(go, "LookAtPoint", new Vector3(3, 1.6f, 3)); Assert.Greater(Deep(go.transform, "Head").forward.x, 0.3f); ArtSheets.Tell(go, "SetTalk", 1f);
        }

        // ---- shaders ----

        static readonly string[] Shaders = { ShaderNames.Painted, ShaderNames.Unit, ShaderNames.Land, ShaderNames.Water, ShaderNames.Glow, ShaderNames.Sky };

        [Test]
        public void ShadersHaveTheStereoParts()
        {
            string folder = Path.Combine(Application.dataPath, "Game/Art/Resources"); string common = File.ReadAllText(Path.Combine(folder, "CMCommon.hlsl")), pose = File.ReadAllText(Path.Combine(folder, "CMUnitPose.hlsl"));
            foreach (string file in Directory.GetFiles(folder, "*.*").Where(f => f.EndsWith(".shader") || f.EndsWith(".hlsl")))
            {
                string text = File.ReadAllText(file), name = Path.GetFileName(file); Assert.IsFalse(text.Contains("UNITY_INITIALIZE_OUTPUT("), name + ": the macro is not known in URP"); if (!file.EndsWith(".shader")) continue;
                string all = text + common + pose; foreach (string m in new[] { "UNITY_VERTEX_INPUT_INSTANCE_ID", "UNITY_VERTEX_OUTPUT_STEREO", "UNITY_SETUP_INSTANCE_ID", "UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO", "(Varyings)0" }) Assert.IsTrue(all.Contains(m), name + " " + m);
                Assert.IsTrue(text.Contains("multi_compile_instancing"), name); Assert.IsTrue(text.Contains("UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX"), name + ": the picture part does not know the eye");
            }
            Assert.IsFalse(File.ReadAllText(Path.Combine(folder, "CMSky.shader")).Contains("\"LightMode\""), "URP does not draw a sky with a LightMode");
        }

        [Test]
        public void ShadersCompileForBothEyes()
        {
            var bad = new List<string>();
            foreach (string name in Shaders)
            {
                Shader shader = Shader.Find(name); Assert.IsNotNull(shader, name); Assert.IsFalse(ShaderUtil.ShaderHasError(shader), name);
                var sub = ShaderUtil.GetShaderData(shader).GetSubshader(0);
                for (int p = 0; p < sub.PassCount; p++) foreach (ShaderType type in new[] { ShaderType.Vertex, ShaderType.Fragment })
                {
                    var info = sub.GetPass(p).CompileVariant(type, new[] { "STEREO_INSTANCING_ON", "INSTANCING_ON" }, ShaderCompilerPlatform.D3D, BuildTarget.StandaloneWindows64);
                    if (!info.Success || info.ShaderData == null || info.ShaderData.Length == 0) bad.Add(name + " pass " + p + " " + type + ": " + string.Join("; ", info.Messages.Select(m => m.message)));
                }
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [Test]
        public void NothingIsMagentaAndTheSkyIsDrawn()
        {
            using (var s = new Studio())
            {
                s.Look(Vector3.up, new Vector3(0, 1.3f, 1), 60); var sky = Picture(s); Assert.Greater(sky.Select(c => c.r << 16 | c.g << 8 | c.b).Distinct().Count(), 20, "the sky is one plain colour, so it is not drawn");
                int x = 0; foreach (string id in Store.AllIds) { s.Put(id, new Vector3(x % 14 * 14 - 91, 0, x / 14 * 14)); x++; }
                s.Look(new Vector3(0, 70, -70), new Vector3(0, 0, 45), 60); var t = Shots.Take(s.Camera, 1600, 1000);
                try { foreach (Color32 c in t.GetPixels32()) Assert.IsFalse(c.r > 225 && c.g < 30 && c.b > 225, "magenta"); } finally { Object.DestroyImmediate(t); }
            }
        }
    }
}
