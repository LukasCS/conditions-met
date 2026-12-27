// Contact sheets: pictures of all models, saved in artifacts/shots/art-*.png. A person or a picture-reading agent looks at them.
using System.Collections.Generic;
using CM.Art;
using CM.Contracts;
using CM.Core;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace CM.Tests.ArtTests
{
    /// A small stage with sun, sky and ground. Everything is removed at the end.
    internal sealed class Studio : System.IDisposable
    {
        public static readonly IArt Art = ArtFactory.Create();
        public readonly Transform Root = new GameObject("Studio").transform;
        public readonly Camera Camera;
        public readonly Light Sun;
        readonly Material sky;
        readonly Material skyBefore = RenderSettings.skybox;
        readonly AmbientMode modeBefore = RenderSettings.ambientMode;
        readonly Color a = RenderSettings.ambientSkyColor, b = RenderSettings.ambientEquatorColor, c = RenderSettings.ambientGroundColor;

        readonly List<Light> others = new List<Light>();

        public Studio(bool night = false)
        {
            // The empty scene of the editor has its own sun.
            foreach (var l in Object.FindObjectsByType<Light>()) if (l.enabled) { l.enabled = false; others.Add(l); }
            Camera = new GameObject("Camera").AddComponent<Camera>();
            Camera.transform.SetParent(Root);
            Camera.nearClipPlane = 0.02f; Camera.farClipPlane = 2000;
            Sun = new GameObject("Sun").AddComponent<Light>();
            Sun.transform.SetParent(Root);
            Sun.type = LightType.Directional; Sun.shadows = LightShadows.Soft;
            Sun.transform.rotation = Quaternion.Euler(44, 32, 0);
            Sun.color = night ? new Color(0.35f, 0.42f, 0.7f) : new Color(1f, 0.86f, 0.66f); Sun.intensity = night ? 0.15f : 1.35f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            float k = night ? 0.16f : 1;
            RenderSettings.ambientSkyColor = new Color(0.50f, 0.60f, 0.82f) * k; RenderSettings.ambientEquatorColor = new Color(0.44f, 0.46f, 0.56f) * k; RenderSettings.ambientGroundColor = new Color(0.34f, 0.30f, 0.32f) * k;
            sky = new Material(Shader.Find(ShaderNames.Sky));
            sky.SetVector("_SunDirection", -Sun.transform.forward);
            if (night) { sky.SetColor("_TopColor", new Color(0.02f, 0.02f, 0.06f)); sky.SetColor("_HorizonColor", new Color(0.05f, 0.05f, 0.1f)); sky.SetColor("_GroundColor", new Color(0.02f, 0.02f, 0.03f)); sky.SetFloat("_Stars", 1); }
            RenderSettings.skybox = sky;
            Shader.SetGlobalVector(ShaderNames.Wind, new Vector4(1, 0, 0.3f, 0.5f));
            Shader.SetGlobalVector(ShaderNames.Gust, Vector4.zero); Shader.SetGlobalVector(ShaderNames.Fading, Vector4.zero); Shader.SetGlobalVector(ShaderNames.ColourWave, Vector4.zero);
        }

        public void Ground(Color colour, float size = 400)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Plane);
            go.transform.SetParent(Root); go.transform.localScale = Vector3.one * size / 10; go.transform.localPosition = Vector3.down * 0.002f;
            var mesh = Object.Instantiate(go.GetComponent<MeshFilter>().sharedMesh);
            var colours = new Color[mesh.vertexCount]; for (int i = 0; i < colours.Length; i++) { colours[i] = colour.linear; colours[i].a = 0; }
            mesh.colors = colours;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find(ShaderNames.Land));
        }

        public GameObject Put(string id, Vector3 at, float yaw = 0)
        {
            var go = Art.Create(id, Root);
            go.transform.localPosition = at; go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            return go;
        }

        public void Label(string text, Vector3 at, float size, float pitch = 0)
        {
            var t = new GameObject("Label").AddComponent<TextMeshPro>();
            t.transform.SetParent(Root); t.transform.position = at; t.transform.rotation = Quaternion.Euler(pitch, 0, 0);
            t.rectTransform.sizeDelta = new Vector2(40, 2) * size; t.fontSize = size * 10; t.alignment = TextAlignmentOptions.Center; t.color = new Color(0.12f, 0.08f, 0.15f); t.text = text;
        }

        public void Look(Vector3 from, Vector3 at, float fov = 30)
        {
            Camera.transform.position = from; Camera.transform.rotation = Quaternion.LookRotation(at - from); Camera.fieldOfView = fov;
        }

        public void Dispose()
        {
            RenderSettings.skybox = skyBefore; RenderSettings.ambientMode = modeBefore;
            RenderSettings.ambientSkyColor = a; RenderSettings.ambientEquatorColor = b; RenderSettings.ambientGroundColor = c;
            Object.DestroyImmediate(Root.gameObject); Object.DestroyImmediate(sky);
            foreach (var l in others) if (l != null) l.enabled = true;
        }
    }

    public class ArtSheets
    {
        static readonly Color Meadow = new Color32(0x7F, 0xA8, 0x58, 255);

        static void Units(string name, string[] ids, float gap, float height, int columns, System.Action<GameObject, int> pose = null, float yaw = 155, float pitchHeight = 0.42f)
        {
            using (var s = new Studio())
            {
                s.Ground(Meadow);
                int rows = (ids.Length + columns - 1) / columns;
                for (int i = 0; i < ids.Length; i++)
                {
                    int row = i / columns, col = i % columns, inRow = Mathf.Min(columns, ids.Length - row * columns);
                    var at = new Vector3((col - (inRow - 1) * 0.5f) * gap, 0, -row * gap * 1.25f);
                    var go = s.Put(ids[i], at, yaw);
                    pose?.Invoke(go, i);
                    if (pose == null) s.Label(ids[i], at + new Vector3(0, gap * 0.05f, -gap * 0.44f), gap * 0.075f, 70);
                }
                float wide = columns * gap;
                Vector3 mid = new Vector3(0, height * 0.42f, -(rows - 1) * gap * 0.62f);
                float deep = rows * gap * 1.25f, away = Mathf.Max(wide, deep * 1.5f) * 1.5f;
                s.Look(mid + new Vector3(0, away * pitchHeight, -away), mid, 22);
                Shots.Save(s.Camera, name, 1920, 1080);
            }
        }

        [Test] public void Sheet_Units() => Units("art-units", new[] { "unit.villager", "unit.swordsman", "unit.spearman", "unit.archer", "unit.rider", "unit.skrit", "unit.slinger", "unit.gorrak", "unit.fangrider", "unit.child" }, 2.1f, 2, 5);

        [Test] public void Sheet_BigUnits() => Units("art-units-big", new[] { "unit.avatar", "unit.troll", "prop.straw" }, 3.8f, 4, 3);

        [Test] public void Sheet_UnitsFromBehind() => Units("art-units-back", new[] { "unit.villager", "unit.swordsman", "unit.spearman", "unit.archer", "unit.rider", "unit.skrit", "unit.slinger", "unit.gorrak", "unit.fangrider", "unit.avatar" }, 2.3f, 2, 5, null, 25);

        static readonly string[] Houses = { "hall", "house", "storehouse", "farm", "barracks", "range", "stable", "tower" };

        [Test] public void Sheet_Buildings1() => Units("art-buildings-1", System.Array.ConvertAll(Houses, h => "building." + h + ".1"), 13.5f, 6, 4, null, 24, 0.55f);
        [Test] public void Sheet_Buildings2() => Units("art-buildings-2", System.Array.ConvertAll(Houses, h => "building." + h + ".2"), 13.5f, 6, 4, null, 24, 0.55f);
        [Test] public void Sheet_BuildingsMore() => Units("art-buildings-more", new[] { "building.totem.1", "building.hut.1", "building.site.10", "building.rubble.10" }, 11, 5, 4, null, 24, 0.5f);
        [Test] public void Sheet_BuildingsBack() => Units("art-buildings-back", System.Array.ConvertAll(Houses, h => "building." + h + ".1"), 13.5f, 6, 4, null, 205, 0.55f);
        [Test] public void Sheet_Nature() => Units("art-nature", new[] { "nature.tree.a", "nature.tree.b", "nature.tree.pine", "nature.bush", "nature.gold", "nature.rock", "nature.sheep", "nature.bird", "nature.stump", "nature.log", "nature.grass", "nature.flowers", "nature.reed" }, 4.2f, 4, 5, null, 160, 0.4f);

        // ---- the second version ----

        static string[] People(Race race) { var ids = new List<string>(); foreach (var u in Peoples.Units) if (u.Race == race) ids.Add(u.ArtId); return ids.ToArray(); }
        static string[] Built(Race race, int age) { var ids = new List<string>(); foreach (var b in Peoples.Buildings) if (b.Race == race && !b.ArtId.Contains("wall")) ids.Add(b.ArtId + "." + age); return ids.ToArray(); }

        [Test]
        public void Sheet_Peoples()
        {
            foreach (Race race in new[] { Race.Hearthfolk, Race.Liraen, Race.Dorrim, Race.Gorrak })
            {
                string name = race.ToString().ToLowerInvariant(); var ids = People(race); Units("art-people-" + name, ids, 3.4f, 2.6f, 5, null, 155);
                for (int age = 1; age <= 3; age += 2) Units("art-town-" + name + "-" + age, Built(race, age), 14.5f, 6, 5, null, 24, 0.55f);
            }
        }

        /// Upper row: the model of the first version. Lower row: the same id now.
        [Test]
        public void Sheet_BeforeAndAfter()
        {
            void Pair(string name, string[] ids, float gap, float height, float yaw, float pitch) { var all = new List<string>(); foreach (string i in ids) all.Add("first." + i); all.AddRange(ids); Units(name, all.ToArray(), gap, height, ids.Length, null, yaw, pitch); }
            Pair("art-compare-units", new[] { "unit.villager", "unit.swordsman", "unit.spearman", "unit.archer", "unit.slinger", "unit.gorrak" }, 2.1f, 2, 155, 0.34f);
            Pair("art-compare-big", new[] { "unit.rider", "unit.avatar", "unit.fangrider", "unit.troll" }, 3.8f, 3, 145, 0.34f);
            Pair("art-compare-buildings", new[] { "building.hall.1", "building.house.1", "building.barracks.2", "building.tower.2" }, 14, 6, 24, 0.42f);
            Pair("art-compare-nature", new[] { "nature.tree.a", "nature.tree.b", "nature.tree.pine", "nature.bush", "nature.gold", "nature.rock", "nature.sheep" }, 4.4f, 4, 200, 0.36f);
        }

        [Test] public void Sheet_NatureOfTheLands() => Units("art-nature-lands", new[] { "nature.tree.snow", "nature.tree.giant", "nature.tree.dead", "nature.tree.glass", "nature.bush.dry", "nature.stone", "nature.crystal", "nature.glass.a", "nature.glass.b", "nature.fern", "nature.mushroom", "nature.seedling" }, 5.2f, 5, 6, null, 200, 0.36f);
        [Test] public void Sheet_PropsMore() => Units("art-props-more", new[] { "prop.bones", "prop.tent", "prop.glasshouse", "passage.mouth", "prop.minecart", "prop.lantern", "prop.smoke", "prop.smoke.dark", "prop.banner", "beast.giant" }, 8, 4, 5, null, 160, 0.36f);

        [Test]
        public void Sheet_Living()
        {
            // Buildings that walk (Liraen) and roll (Gorrak), gates half open, and both sides next to each other.
            string[] ids = { "building.hearttree.1", "building.hearttree.1", "building.hearttree.1", "building.barracks.1", "building.barracks.1", "building.gate.1", "building.gate.1", "building.gate.1" };
            Units("art-living", ids, 14, 6, 4, (go, i) =>
            {
                var m = (IArtMotion)Studio.Art; Studio.Art.SetUnitAnimation(go, Activity.Idle, 0, i == 4 || i == 2 ? Team.Enemy : Team.Player, 0);
                if (i < 3) m.SetBuildingMotion(go, i == 0 ? BuildingMotion.Fixed : i == 1 ? BuildingMotion.Walking : BuildingMotion.Rising, i == 1 ? 0.25f : 0.5f); if (i > 4) m.SetGate(go, (i - 5) * 0.5f);
            }, 24, 0.5f);
        }

        [Test]
        public void Sheet_Poses()
        {
            // One row for each unit, one column for each moment.
            string[] who = { "unit.villager", "unit.swordsman", "unit.spearman", "unit.archer", "unit.slinger", "unit.gorrak" };
            var ids = new List<string>(); var acts = new List<(Activity, float)>();
            (Activity, float)[] moments = { (Activity.Walk, 0.25f), (Activity.Walk, 0.0f), (Activity.Attack, 0.36f), (Activity.Attack, 0.52f), (Activity.Held, 0.2f), (Activity.Stunned, 0.3f), (Activity.Dying, 0.35f), (Activity.Dying, 1f) };
            foreach (string w in who) foreach (var m in moments) { ids.Add(w); acts.Add(m); }
            for (int i = 0; i < 8; i++) { ids.Add("unit.villager"); acts.Add(i < 2 ? (Activity.Carry, i * 0.25f) : i < 5 ? (Activity.Gather, new[] { 0.1f, 0.42f, 0.5f }[i - 2]) : (Activity.Build, new[] { 0.1f, 0.42f, 0.5f }[i - 5])); }
            Units("art-poses", ids.ToArray(), 2.2f, 2, 8, (go, i) => Studio.Art.SetUnitAnimation(go, acts[i].Item1, acts[i].Item2, ArtIdsEnemy(ids[i]) ? Team.Enemy : Team.Player, 0), 125, 0.62f);
        }

        [Test]
        public void Sheet_PosesRiders()
        {
            string[] who = { "unit.rider", "unit.fangrider", "unit.troll", "unit.avatar" };
            var ids = new List<string>(); var acts = new List<(Activity, float)>();
            (Activity, float)[] moments = { (Activity.Walk, 0.25f), (Activity.Walk, 0.7f), (Activity.Attack, 0.36f), (Activity.Attack, 0.52f), (Activity.Held, 0.2f), (Activity.Dying, 1f) };
            foreach (string w in who) foreach (var m in moments) { ids.Add(w); acts.Add(m); }
            Units("art-poses-big", ids.ToArray(), 4.4f, 3, 6, (go, i) => Studio.Art.SetUnitAnimation(go, acts[i].Item1, acts[i].Item2, ArtIdsEnemy(ids[i]) ? Team.Enemy : Team.Player, i % 6 == 4 ? 1 : 0), 125, 0.62f);
        }

        // ---- the room ----

        static readonly string[] RoomIds = { "bed", "desk", "chair", "monitor", "mouse", "keyboard", "lamp", "shelf", "window", "photo", "letter", "calendar", "fridge" };

        static Transform Deep(Transform t, string name) { if (t.name == name) return t; foreach (Transform c in t) { var f = Deep(c, name); if (f != null) return f; } return null; }

        static void Lamp(Transform at, Vector3 move, Color c, float power, float range, bool shadows)
        {
            var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(at, false); l.transform.position += move;
            l.type = LightType.Point; l.color = c; l.intensity = power; l.range = range; l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        }

        [Test]
        public void Sheet_Room()
        {
            using (var s = new Studio(true))
            {
                s.Sun.gameObject.SetActive(false);
                RenderSettings.ambientSkyColor = new Color(0.11f, 0.11f, 0.19f); RenderSettings.ambientEquatorColor = new Color(0.10f, 0.095f, 0.16f); RenderSettings.ambientGroundColor = new Color(0.07f, 0.06f, 0.09f);
                var shell = s.Put("room.shell", Vector3.zero);
                var things = new Dictionary<string, Transform>();
                foreach (string id in RoomIds) { var spot = shell.transform.Find("spot.room." + id); Assert.IsNotNull(spot, id); things[id] = Studio.Art.Create("room." + id, spot).transform; }
                Lamp(Deep(things["lamp"], "bulb"), Vector3.zero, new Color(1, 0.68f, 0.36f), 1.5f, 4.2f, true);
                Lamp(things["monitor"].Find("screen"), new Vector3(0, 0, -0.3f), new Color(0.45f, 0.62f, 1f), 0.5f, 3.4f, false);
                Lamp(things["window"], new Vector3(0, 0, -0.35f), new Color(0.5f, 0.6f, 0.9f), 0.25f, 3.6f, false);
                Vector3 eyes = things["chair"].position + new Vector3(0, 1.18f, 0.05f);
                s.Look(eyes, things["monitor"].position + new Vector3(-0.12f, 0.2f, 0), 75); Shots.Save(s.Camera, "art-room-seat", 1600, 1000);
                s.Look(eyes, things["shelf"].position + new Vector3(0, 0.95f, 0), 75); Shots.Save(s.Camera, "art-room-shelf", 1600, 1000);
                s.Look(new Vector3(1.3f, 1.75f, 1.2f), new Vector3(-0.5f, 0.6f, -0.9f), 85); Shots.Save(s.Camera, "art-room-back", 1600, 1000);
                for (int i = 1; i <= 6; i++) Studio.Art.Create("room.pizzabox", shell.transform.Find("spot.room.pizzabox." + i));
                for (int i = 1; i <= 12; i++) Studio.Art.Create("room.can", shell.transform.Find("spot.room.can." + i));
                Transform fridge = things["fridge"]; fridge.Find("door").localRotation = Quaternion.Euler(0, 105, 0); fridge.Find("inside").gameObject.SetActive(true);
                Studio.Art.Create("room.can", fridge.Find("spot.room.can")); Lamp(fridge, new Vector3(0, 0.8f, 0.45f), new Color(0.8f, 0.93f, 1f), 1.2f, 3, false);
                s.Look(new Vector3(0.1f, 1.45f, 0.3f), fridge.position + new Vector3(0, 0.5f, 0), 70); Shots.Save(s.Camera, "art-room-fridge", 1600, 1000);
                s.Look(new Vector3(-1.35f, 2.2f, -1.55f), new Vector3(0.45f, 0.55f, 0.9f), 80); Shots.Save(s.Camera, "art-room-old", 1600, 1000);
            }
        }

        [Test]
        public void Sheet_RoomThings()
        {
            using (var s = new Studio())
            {
                s.Ground(new Color32(0x8A, 0x7A, 0x70, 255));
                string[] big = { "bed", "desk", "chair", "shelf", "fridge", "window" }, small = { "monitor", "keyboard", "mouse", "lamp", "photo", "letter", "calendar", "can", "pizzabox" };
                for (int i = 0; i < big.Length; i++) s.Put("room." + big[i], new Vector3((i - 2.5f) * 1.6f, big[i] == "window" ? 0.9f : 0, 0), big[i] == "bed" ? 200 : 155);
                s.Look(new Vector3(0, 2.6f, -8.5f), new Vector3(0, 0.7f, 0), 40); Shots.Save(s.Camera, "art-room-big", 1920, 800);
                foreach (Transform c in s.Root) if (c.name.StartsWith("room.")) c.gameObject.SetActive(false);
                float[] x = { -0.75f, -0.75f, -0.38f, -0.18f, 0.05f, 0.05f, 0.38f, 0.66f, 0.72f }, z = { 0, -0.35f, -0.35f, 0, 0, -0.36f, 0, 0.05f, -0.30f };
                for (int i = 0; i < small.Length; i++) s.Put("room." + small[i], new Vector3(x[i], small[i] == "calendar" ? 0.2f : 0, z[i]), 165);
                s.Look(new Vector3(0, 0.95f, -1.75f), new Vector3(0, 0.12f, -0.12f), 40); Shots.Save(s.Camera, "art-room-small", 1920, 1000);
            }
        }

        // ---- hands ----

        static readonly string[] HandLooks = { "", ".gift1", ".gift2", ".gift3", ".gift4", ".gift5", ".gift6", ".gift7", ".ghost" };

        /// Bends the fingers of a hand model: thumb, index .. little, in degrees for each joint.
        static void Bend(GameObject hand, float thumb, float index, float others)
        {
            // The joints lie side by side under the root, as the tracking gives them, so the chain is made here.
            string[] names = { "Thumb", "Index", "Middle", "Ring", "Little" };
            for (int f = 0; f < 5; f++)
            {
                string[] parts = f == 0 ? new[] { "Metacarpal", "Proximal", "Distal", "Tip" } : new[] { "Proximal", "Intermediate", "Distal", "Tip" };
                float bend = f == 0 ? thumb : f == 1 ? index : others;
                for (int i = 0; i < 3; i++)
                {
                    Transform at = hand.transform.Find(names[f] + parts[i]); Quaternion turn = Quaternion.AngleAxis(bend * (i == 1 ? 1.2f : 0.8f), at.right);
                    Vector3 pivot = at.position;
                    for (int n = i; n < 4; n++) { Transform t = hand.transform.Find(names[f] + parts[n]); t.SetPositionAndRotation(pivot + turn * (t.position - pivot), turn * t.rotation); }
                }
            }
        }

        [Test]
        public void Sheet_Hands()
        {
            using (var s = new Studio())
            {
                s.Ground(new Color32(0x6A, 0x6A, 0x78, 255));
                for (int i = 0; i < HandLooks.Length; i++)
                    for (int row = 0; row < 3; row++)
                    {
                        var go = s.Put((row == 1 ? "hand.left" : "hand.right") + HandLooks[i], new Vector3((i - 4) * 0.235f, 1, 0.30f - row * 0.31f), 0);
                        go.transform.localRotation = row == 1 ? Quaternion.Euler(0, 10, 180) : Quaternion.Euler(0, -8, 0);
                        if (row == 1) Bend(go, 12, 22, 24); if (row == 2) Bend(go, 14, 6, 74);
                    }
                s.Look(new Vector3(0, 2.75f, -1.35f), new Vector3(0, 1, 0.02f), 43); Shots.Save(s.Camera, "art-hands", 1920, 1000);
            }
        }

        [Test]
        public void Sheet_HandsNear()
        {
            for (int page = 0; page < 3; page++)
                using (var s = new Studio())
                {
                    s.Ground(new Color32(0x6A, 0x6A, 0x78, 255));
                    for (int i = 0; i < 3; i++)
                    {
                        var go = s.Put("hand.right" + HandLooks[page * 3 + i], new Vector3((i - 1) * 0.20f, 1, 0), 0); go.transform.localRotation = Quaternion.Euler(-18, -6, 4); Bend(go, 8, 10, 14);
                        foreach (var p in go.GetComponentsInChildren<ParticleSystem>()) { p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); p.useAutoRandomSeed = false; p.Simulate(3, true, true); }
                    }
                    s.Look(new Vector3(0, 1.45f, -0.33f), new Vector3(0, 1.0f, 0.055f), 32); Shots.Save(s.Camera, "art-hands-" + (page + 1), 1800, 900);
                }
        }

        // ---- the goddess ----

        internal static void Tell(GameObject go, string method, object value)
        {
            foreach (var b in go.GetComponents<MonoBehaviour>()) b.GetType().GetMethod(method, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)?.Invoke(b, new[] { value });
        }

        [Test]
        public void Sheet_Goddess()
        {
            using (var s = new Studio())
            {
                s.Ground(Meadow);
                float[] yaw = { 180, 215, 180, 150, 0 };
                for (int i = 0; i < 5; i++)
                {
                    var y = s.Put("goddess.ysmere", new Vector3((i - 2) * 2.1f, 0, 0), yaw[i]);
                    Tell(y, "LookAtPoint", new Vector3((i - 2) * 2.1f + (i == 1 ? -2 : 0), i == 3 ? 1.45f : 1.7f, i == 4 ? 6 : -6));
                    if (i == 1) Tell(y, "SetTalk", 1f); if (i == 2) { Tell(y, "SetOffer", 1f); Tell(y, "SetCracks", 0.8f); } if (i == 3) Tell(y, "SetKneel", 1f);
                }
                s.Look(new Vector3(0, 2.1f, -13.5f), new Vector3(0, 1.35f, 0), 27); Shots.Save(s.Camera, "art-goddess", 1920, 700);
                s.Look(new Vector3(-4.2f, 2.40f, -1.55f), new Vector3(-4.2f, 2.40f, 0), 26); Shots.Save(s.Camera, "art-goddess-face", 1200, 1000);
                // The same with a fine shadow grid: tells whether a line on the skin belongs to the model or to the shadow settings.
                var pipe = GraphicsSettings.currentRenderPipeline; var far = pipe.GetType().GetProperty("shadowDistance"); object was = far.GetValue(pipe); try { far.SetValue(pipe, 12f); Shots.Save(s.Camera, "art-goddess-face-fine-shadow", 1200, 1000); } finally { far.SetValue(pipe, was); }
                s.Look(new Vector3(-3.2f, 2.3f, -2.3f), new Vector3(-2.1f, 2.15f, 0), 34); Shots.Save(s.Camera, "art-goddess-talk", 1200, 1000);
                s.Look(new Vector3(0, 1.75f, -3.0f), new Vector3(0, 1.75f, 0), 45); Shots.Save(s.Camera, "art-goddess-offer", 1200, 1000);
                s.Look(new Vector3(2.1f, 1.6f, -3.2f), new Vector3(2.1f, 0.95f, 0), 45); Shots.Save(s.Camera, "art-goddess-kneel", 1200, 1000);
            }
        }

        // ---- shrine, gifts, props ----

        internal static void Moment(GameObject go, float seconds) { foreach (var m in go.GetComponentsInChildren<Mover>()) m.Do(seconds); }

        [Test]
        public void Sheet_Shrine()
        {
            using (var s = new Studio())
            {
                s.Ground(Meadow);
                s.Put("shrine.floor", Vector3.zero); s.Put("shrine.arch", new Vector3(0, 0.36f, 3.3f), 180);
                for (int i = 0; i < 7; i++)
                {
                    float a = (i - 3) * 27 * Mathf.Deg2Rad; var at = new Vector3(Mathf.Sin(a) * 1.6f, 0.36f, Mathf.Cos(a) * 1.6f - 0.6f);
                    var stone = s.Put("shrine.stone", at, a * Mathf.Rad2Deg + 180); var gift = Studio.Art.Create("gift." + (i + 1), stone.transform.Find("spot.gift")); Moment(gift, 4.9f);
                    s.Put("shrine.banner", new Vector3((i - 3) * 1.9f, 0, 5.6f + (i % 2) * 0.8f), 180 + i * 37 % 30 - 15);
                }
                s.Look(new Vector3(0, 3.6f, -8.5f), new Vector3(0, 1.35f, 1.5f), 42); Shots.Save(s.Camera, "art-shrine", 1920, 1080);
                s.Look(new Vector3(0, 1.95f, -1.6f), new Vector3(0, 1.3f, 1.0f), 80); Shots.Save(s.Camera, "art-shrine-stones", 1920, 1080);
            }
        }

        [Test]
        public void Sheet_Banners()
        {
            using (var s = new Studio())
            {
                s.Ground(Meadow);
                for (int i = 0; i < 7; i++) s.Put("shrine.banner." + (i + 1), new Vector3((i - 3) * 1.35f, 0, 0), 180);
                s.Look(new Vector3(0, 1.7f, -8.5f), new Vector3(0, 1.45f, 0), 32); Shots.Save(s.Camera, "art-banners", 1920, 760);
            }
        }

        [Test]
        public void Sheet_Gifts()
        {
            using (var s = new Studio())
            {
                s.Ground(new Color32(0x6E, 0x72, 0x78, 255));
                for (int i = 0; i < 7; i++) Moment(s.Put("gift." + (i + 1), new Vector3((i % 4 - (i < 4 ? 1.5f : 1)) * 0.30f, i < 4 ? 0.36f : 0, 0), 180 + 14), i == 0 ? 5.42f : 2.2f);
                s.Look(new Vector3(0, 0.62f, -1.75f), new Vector3(0, 0.30f, 0), 27); Shots.Save(s.Camera, "art-gifts", 1920, 1200);
            }
        }

        [Test]
        public void Sheet_Props()
        {
            Units("art-props", new[] { "prop.mill", "prop.washing", "prop.fence", "prop.cart", "prop.well", "prop.campfire" }, 8, 6, 3, null, 22, 0.45f);
            using (var s = new Studio())
            {
                s.Ground(Meadow);
                s.Put("prop.arrow", new Vector3(-1.6f, 0.5f, 0), 70); s.Put("prop.slingstone", new Vector3(-0.8f, 0.5f, 0), 70); s.Put("prop.meteor", new Vector3(1.2f, 1.1f, 0), 110);
                s.Look(new Vector3(0, 1.4f, -6), new Vector3(0, 0.8f, 0), 40); Shots.Save(s.Camera, "art-flying", 1400, 700);
            }
        }

        [Test]
        public void Sheet_Shaders()
        {
            // Land, water, the Fading, the wave of colour and wind, with houses, people and trees in one picture.
            for (int k = 0; k < 3; k++)
                using (var s = new Studio())
                {
                    s.Ground(Meadow, 300);
                    var river = new GameObject("River", typeof(MeshFilter), typeof(MeshRenderer)); river.transform.SetParent(s.Root); var m = new Mesh(); const int n = 40; var p = new Vector3[(n + 1) * 2]; var uv = new Vector2[p.Length]; var no = new Vector3[p.Length]; var c = new Color[p.Length]; var t = new int[n * 6];
                    for (int i = 0; i <= n; i++) { float z = i * 2 - 25, x = 7 + 3 * Mathf.Sin(z * 0.12f); for (int e = 0; e < 2; e++) { p[i * 2 + e] = new Vector3(x + (e == 0 ? -3 : 3), 0.15f, z); uv[i * 2 + e] = new Vector2(e, z); no[i * 2 + e] = Vector3.up; c[i * 2 + e] = Color.white; } if (i < n) { int a = i * 6, v = i * 2; t[a] = v; t[a + 1] = v + 2; t[a + 2] = v + 1; t[a + 3] = v + 1; t[a + 4] = v + 2; t[a + 5] = v + 3; } }
                    m.vertices = p; m.uv = uv; m.normals = no; m.colors = c; m.triangles = t; river.GetComponent<MeshFilter>().sharedMesh = m; river.GetComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find(ShaderNames.Water));
                    s.Put("building.hall.2", new Vector3(-9, 0, 9), 20); s.Put("building.house.2", new Vector3(-3, 0, 16), -30);
                    for (int i = 0; i < 26; i++) { float x = -22 + i * 1.9f; if (x > 1 && x < 14) x += 14; s.Put(new[] { "nature.tree.a", "nature.tree.pine", "nature.tree.b" }[i % 3], new Vector3(x, 0, 24 + i * 7 % 9), i * 50); }
                    for (int i = 0; i < 5; i++) s.Put("unit.swordsman", new Vector3(-4 + i * 1.5f, 0, 1.5f), 150);
                    s.Put("nature.cloud", new Vector3(-8, 16, 40));
                    if (k > 0) Shader.SetGlobalVector(ShaderNames.Fading, new Vector4(4, 12, 1, 0)); if (k == 2) Shader.SetGlobalVector(ShaderNames.ColourWave, new Vector4(-9, 0, 9, 13));
                    s.Look(new Vector3(0, 8, -17), new Vector3(0, 2.2f, 8), 48); Shots.Save(s.Camera, "art-shaders-" + (k + 1), 1600, 900);
                }
            Shader.SetGlobalVector(ShaderNames.Fading, Vector4.zero); Shader.SetGlobalVector(ShaderNames.ColourWave, Vector4.zero);
        }

        static bool ArtIdsEnemy(string id) => id == "unit.slinger" || id == "unit.gorrak" || id == "unit.fangrider" || id == "unit.troll" || id == "unit.skrit";
    }
}
