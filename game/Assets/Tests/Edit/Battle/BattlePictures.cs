// Pictures of the battle with the real land and the real models, for a person to look at (artifacts/shots/battle-*.png).
// The other packages are reached by name, because this package may only see the contracts.
using System;
using System.Linq;
using System.Reflection;
using CM.Battle;
using CM.Contracts;
using CM.Core;
using NUnit.Framework;
using UnityEngine;

namespace CM.Tests.BattleTests
{
    /// While CM.Art has no hands yet, a hand of small balls stands for them, so the poses can be judged.
    sealed class HandsUntilReady : IArt
    {
        readonly IArt real; Material skin, ghost;
        public HandsUntilReady(IArt real) { this.real = real; }
        public System.Collections.Generic.IReadOnlyList<string> AllIds => real.AllIds;
        public void SetUnitAnimation(GameObject unit, Activity activity, float phase01, Team team, float hitFlash01) => real.SetUnitAnimation(unit, activity, phase01, team, hitFlash01);
        public GameObject Create(string id, Transform parent)
        {
            if (!id.StartsWith("hand.") || real.AllIds.Contains(id)) return real.Create(id, parent);
            var hand = new GameObject(id); hand.transform.SetParent(parent, false);
            if (skin == null) { skin = new Material(Shader.Find("CMFlat") ?? Resources.Load<Shader>("CMFlat")); skin.SetColor("_Color", new Color(0.9f, 0.62f, 0.45f)); ghost = new Material(skin); ghost.SetColor("_Color", new Color(0.7f, 0.9f, 1f)); }
            foreach (HandJoint j in Enum.GetValues(typeof(HandJoint)))
            {
                var joint = new GameObject(j.ToString()); joint.transform.SetParent(hand.transform, false);
                var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                UnityEngine.Object.DestroyImmediate(ball.GetComponent<Collider>());
                ball.transform.SetParent(joint.transform, false);
                ball.transform.localScale = j == HandJoint.Palm ? new Vector3(0.06f, 0.02f, 0.06f) : Vector3.one * (j == HandJoint.Wrist ? 0.035f : 0.018f);
                ball.GetComponent<MeshRenderer>().sharedMaterial = id.EndsWith(".ghost") ? ghost : skin;
            }
            return hand;
        }
    }

    public partial class BattlePictures
    {
        BattleDriver d;
        HandView leftView, rightView;
        GhostHand leftShape, rightShape;
        GameObject sun;

        static object Call(string type, string assembly, params object[] arguments) =>
            Type.GetType(type + ", " + assembly, true).GetMethod("Create", BindingFlags.Public | BindingFlags.Static).Invoke(null, arguments);

        void Begin(GiftKind gift = GiftKind.None, string mission = null)
        {
            Services s = Fakes.Make();
            s.Art = new HandsUntilReady((IArt)Call("CM.Art.ArtFactory", "CM.Art"));
            s.World = (IValleyWorld)Call("CM.World.WorldFactory", "CM.World", s);
            s.Rig.Head.localRotation = Quaternion.Euler(36, 0, 0);
            s.Rig.Camera.clearFlags = CameraClearFlags.Skybox;
            s.Rig.Camera.fieldOfView = 70;
            s.Rig.Camera.allowHDR = false;
            d = new BattleDriver(gift, s, mission == null ? 1 : 2, mission);
            if (UnityEngine.Object.FindObjectsByType<Light>().Length == 0)
            {
                sun = new GameObject("Sun"); var l = sun.AddComponent<Light>(); l.type = LightType.Directional; l.shadows = LightShadows.Soft;
                sun.transform.rotation = Quaternion.Euler(42, -35, 0);
            }
        }

        [TearDown]
        public void End()
        {
            if (d == null) return;
            d.S.World.Hide();
            d.Dispose(); d = null;
            if (sun != null) UnityEngine.Object.DestroyImmediate(sun);
            foreach (HandView v in Resources.FindObjectsOfTypeAll<HandView>()) if (v != null) UnityEngine.Object.DestroyImmediate(v.gameObject);
        }

        /// Hand models do not move by themselves in edit mode.
        void Shot(string name, int width = 1600, int height = 900)
        {
            MethodInfo late = typeof(HandView).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (HandView v in Resources.FindObjectsOfTypeAll<HandView>()) late.Invoke(v, null);
            Shots.Save(d.S.Rig.Camera, "battle-" + name, width, height);
        }

        /// The hero's own hand in the picture, with the pose of the fake hand.
        GhostHand Shown(FakeHand h, Action<GhostHand> shape)
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;       // HandView.Show uses Destroy, which edit mode does not like
            var g = new GhostHand(h.Side, d.S.Rig.Root, d.S.Art) { Tracked = true };
            g.View.Show(g, d.S.Art, ArtIds.Hand(h.Side, d.S.Run.Gift));
            shape(g);
            return g;
        }

        void Look(V2 at, float back = 32, float yaw = 0)
        {
            Vector3 p = d.World(at) - Quaternion.Euler(0, yaw, 0) * Vector3.forward * back;
            p.y = 0;
            d.S.Rig.Blink(p, yaw, ViewLevel.Command);
            d.Rest(d.Left, -0.25f); d.Rest(d.Right, 0.25f);
        }

        void Fight(V2 at)
        {
            UnitKind[] raiders = { UnitKind.Skrit, UnitKind.GorrakWarrior, UnitKind.Slinger, UnitKind.Skrit, UnitKind.FangRider, UnitKind.GorrakWarrior, UnitKind.Skrit, UnitKind.Troll };
            for (int i = 0; i < raiders.Length; i++) SimDev.Spawn(d.Sim, raiders[i], Team.Enemy, new V2(at.X + 10 + i % 3 * 2.4f, at.Z - 5 + i / 3 * 4));
            UnitKind[] own = { UnitKind.Swordsman, UnitKind.Spearman, UnitKind.Swordsman, UnitKind.Archer, UnitKind.Rider, UnitKind.Swordsman, UnitKind.Archer };
            for (int i = 0; i < own.Length; i++) SimDev.Spawn(d.Sim, own[i], Team.Player, new V2(at.X - 3 - i % 3 * 2.4f, at.Z - 4 + i / 3 * 4));
        }

        [Test]
        public void TutorialPictures()
        {
            Begin(); d.Seconds(9.6f);
            Shot("01-lift");
            UnitState v = d.Sim.Units.Where(u => u.Kind == UnitKind.Villager).OrderBy(u => u.Pos.Z).First();
            d.Point(d.Right, d.World(v.Pos) + Vector3.up); d.Frames(2); d.Down(d.Right); d.Frames(70);
            NodeState tree = d.NearestTree(v.Pos);
            d.Point(d.Right, d.World(tree.Pos) + Vector3.up); d.Right.PinchPoint = d.World(tree.Pos) + new Vector3(-4, 9, -5); d.Frames(40);
            Shot("02-drop-on-tree");
            d.Up(d.Right); d.Frames(2); d.Rest(d.Right, 0.25f);
            Debug.Log("CM BATTLE DROP job " + d.Stage.HandOf(Side.Right).LastJob + ", lifts " + d.Stage.HandOf(Side.Right).Lifts + ", drops on wood " + d.Stage.HandOf(Side.Right).DropsOnWood + ", refusal " + d.Stage.LastRefusal); d.Seconds(1.5f);
            for (int i = 0; i < 20; i++) { d.S.Rig.Root.position += new Vector3(0.45f, 0, 0); d.Frames(1); }
            d.S.Rig.Root.position -= new Vector3(9, 0, 0);
            d.Seconds(2.9f);
            Shot("03-ghost-builds");
            d.Hands.BuildPalmOpen = true; d.Left.Source = HandSourceKind.TrackedHand;
            Vector3 at = d.Eyes + d.S.Rig.Head.rotation * new Vector3(-0.08f, -0.13f, 0.46f) * d.S.Rig.Scale;
            var up = Quaternion.LookRotation(new Vector3(0.45f, 0.1f, 1), Vector3.down);
            d.Left.Palm = new Pose(at, up);
            GhostHand own = Shown(d.Left, g => g.PalmAt(at, up, 0, 0.7f));
            d.Seconds(0.6f);
            Item house = d.Stage.Palm.ItemOf("house");
            d.Right.Aim = new Ray(d.Eyes, (house.At - d.Eyes).normalized); d.Frames(20);
            Shot("04-palm");
            d.Down(d.Right); d.Frames(1); d.Hands.BuildPalmOpen = false; own.Tracked = false;
            V2 place = d.FreePlace(BuildingKind.House);
            d.Point(d.Right, place); d.Frames(30);
            Shot("05-place-house");
            d.Up(d.Right); d.Frames(2); d.Rest(d.Right, 0.25f); d.Seconds(12);
            d.Frames(40);
            Shot("06-building");
            Vector3 s = d.World(d.First(UnitKind.Swordsman).Pos);
            Shot("07-lead");
            d.Sweep(d.Sim.Units.Where(u => u.Kind == UnitKind.Swordsman).Select(u => u.Pos).ToArray());
            d.Point(d.Right, new V2(d.Hall.X + 14, d.Hall.Z - 12)); d.Frames(1); d.Down(d.Right); d.Frames(1);
            for (int i = 0; i < 40; i++) { d.Point(d.Right, new V2(d.Hall.X + 14 + i * 0.7f, d.Hall.Z - 12 + Mathf.Sin(i * 0.12f) * 6)); d.Frames(1); }
            Shot("08-path");
            d.Up(d.Right); d.Frames(2); d.Rest(d.Right, 0.25f); d.Seconds(3.4f);
            Shot("09-straw");
        }

        [Test]
        public void HeldPicture()
        {
            Begin(); d.Stage.Tutorial.Stop(); d.Seconds(9);
            UnitState v = d.Sim.Units.Where(u => u.Kind == UnitKind.Villager).OrderBy(u => u.Pos.Z).First();
            Transform head = d.S.Rig.Head;
            d.Right.Source = HandSourceKind.TrackedHand;
            Vector3 at = d.World(v.Pos) + new Vector3(0.3f, 2, 0);
            GhostHand own = Shown(d.Right, g => g.PinchAt(at, Quaternion.LookRotation(head.forward * 0.4f - head.right, head.up), 1));
            void Follow() { d.Right.Palm = own.Palm; d.Right.PinchPoint = own.PinchPoint; d.Right.Aim = new Ray(own.PinchPoint, (own.PinchPoint - d.Eyes).normalized); }
            Follow(); d.Frames(2); d.Down(d.Right); d.Frames(10);
            NodeState tree = d.NearestTree(new V2(50, 76));
            // The hand is half an arm away from the eyes and covers a tree.
            Vector3 way = (d.World(tree.Pos) + Vector3.up * 2 - d.Eyes).normalized;
            own.PinchAt(d.Eyes + way * 0.42f * d.S.Rig.Scale, Quaternion.LookRotation(head.forward * 0.4f - head.right, head.up), 1);
            Follow(); d.Frames(25);
            Shot("06b-held");
            Assert.IsNotNull(d.Stage.HandOf(Side.Right).Held, "nobody is in the hand");
            V2 water = new V2(85, 147.5f);
            way = (d.World(water) - d.Eyes).normalized;
            own.PinchAt(d.Eyes + way * 0.42f * d.S.Rig.Scale, Quaternion.LookRotation(head.forward * 0.4f - head.right, head.up), 0);
            Follow(); d.Frames(3); d.Up(d.Right); d.Frames(14);
            Shot("06c-refused");
        }

        [Test]
        public void FightPictures()
        {
            Begin(); d.Stage.Tutorial.Stop();
            V2 at = new V2(d.Hall.X + 26, d.Hall.Z - 8);
            Look(new V2(at.X + 4, at.Z), 30);
            Fight(at); d.Seconds(3.2f);
            d.Sweep(d.Sim.Units.Where(u => u.Kind == UnitKind.Swordsman).Select(u => u.Pos).ToArray());
            d.Rest(d.Right, 0.25f); d.Seconds(0.2f);
            Shot("10-fight");
            UnitState target = d.Sim.Units.First(u => u.Team == Team.Enemy && (u.Pos - at).Length < 40);
            d.Point(d.Right, target.Pos); d.Right.Pose = PowerPose.OpenPalm; d.Frames(8);
            Shot("11-wind-ready");
            d.Hands.Wind = Vector3.right; d.Frames(1); d.Right.Pose = PowerPose.None; d.Frames(12);
            Shot("12-wind");
            SimDev.GiveXp(d.Sim, 130); d.Frames(8);
            d.Point(d.Right, new V2(at.X + 18, at.Z)); d.Right.Pose = PowerPose.Fist; d.Frames(5); d.Hands.Meteor = d.Right.Palm.position; d.Frames(1); d.Right.Pose = PowerPose.None;
            d.Seconds(0.8f);
            Shot("13-meteor-falls");
            d.Seconds(0.72f);
            Shot("14-meteor-hits");
            d.Point(d.Right, new V2(at.X, at.Z)); d.Hands.Heal = true; d.Seconds(1.2f);
            Shot("15-heal");
        }

        [Test]
        public void VillagePictures()
        {
            Begin(GiftKind.HandsOfPlenty); d.Stage.Tutorial.Stop();
            SimDev.AddResources(d.Sim, 900);
            foreach (BuildingKind k in new[] { BuildingKind.House, BuildingKind.Farm, BuildingKind.Storehouse, BuildingKind.Barracks, BuildingKind.House }) SimDev.Build(d.Sim, k, Team.Player, d.FreePlace(k));
            foreach (UnitState u in d.Sim.Units.Where(u => u.Kind == UnitKind.Villager)) d.Sim.Enqueue(new Command { Type = CommandType.WorkAt, Units = new[] { u.Id }, Target = d.NearestTree(u.Pos).Id });
            d.Seconds(8);
            d.Point(d.Right, d.World(d.Hall) + Vector3.up); d.Frames(1); d.Down(d.Right); d.Frames(1); d.Up(d.Right); d.Seconds(0.6f);
            Item first = d.Stage.Panel.ItemOf("Villager");
            d.Point(d.Right, first.At); d.Down(d.Right); d.Frames(1); d.Up(d.Right); d.Frames(30);
            Shot("20-hall-panel");
            BuildingView hall = d.Stage.Field.Buildings.FindKind(BuildingKind.Hall, Team.Player);
            d.Stage.Panel.Close(); d.Rest(d.Right, 0.25f);
            d.Sim.Enqueue(new Command { Type = CommandType.AdvanceAge }); d.Stage.Speed = 16; d.Seconds(4.5f); d.Stage.Speed = 1; d.Seconds(1);
            Shot("21-banner-age");

            // Wrist of the left hand, turned to the eyes.
            d.Left.Source = HandSourceKind.TrackedHand;
            Transform head = d.S.Rig.Head;
            Vector3 at = head.position + head.rotation * new Vector3(0.02f, -0.02f, 0.36f) * d.S.Rig.Scale;
            Quaternion turn = Quaternion.LookRotation(head.right + head.up * 0.25f, head.forward);
            GhostHand own = Shown(d.Left, g => g.PalmAt(at, turn, 0.15f, 0.2f));
            d.Left.Palm = own.Joint(HandJoint.Wrist);
            d.Seconds(0.6f);
            Shot("22-wrist");
            turn = Quaternion.LookRotation(head.up * 0.7f + head.forward * 0.5f, -head.forward + head.up * 0.4f);
            own.PalmAt(at, turn, 0, 0.4f); d.Left.Palm = own.Palm;
            SimDev.GiveXp(d.Sim, 60);
            d.Point(d.Right, new V2(d.Hall.X + 40, d.Hall.Z)); d.Hands.Wind = Vector3.right; d.Seconds(2.5f);
            Shot("23-back-of-hand");
        }

        [Test]
        public void MemoryPictures()
        {
            Begin();
            d.Sim.Enqueue(new Command { Type = CommandType.TutorialDone }); d.Frames(4);
            d.Stage.Speed = 16; for (int i = 0; i < 6000 && !d.Sim.Units.Any(u => u.Team == Team.Enemy && (u.Pos - new V2(106, 118)).Length < 14); i++) d.Frames(1);
            Look(new V2(110, 122), 30, 20); d.Stage.Speed = 1; d.Seconds(0.3f);
            Shot("30-waves");
            SimDev.Lose(d.Sim); d.Frames(3);
            Shot("31-hall-falls");
            d.Stage.ReturnTo(0); d.Frames(3);
            Look(new V2(92, 104), 30, 20); d.Seconds(0.5f);
            Shot("32-footprints");
            d.Stage.Speed = 16; while (d.Sim.Time < d.Stage.Memory.Seen[0].Horn - 2.5f) d.Frames(1);
            d.Stage.Speed = 1;
            Transform head = d.S.Rig.Head;
            foreach (FakeHand h in new[] { d.Left, d.Right })
            {
                h.Source = HandSourceKind.TrackedHand;
                Vector3 at = head.position + head.rotation * new Vector3(h.Side == Side.Left ? -0.17f : 0.17f, -0.1f, 0.45f) * d.S.Rig.Scale;
                GhostHand own = Shown(h, g => g.PalmAt(at, Quaternion.LookRotation(head.forward + head.up * 0.7f, head.up), 0.1f, 0.3f));
                h.Palm = own.Palm; h.PinchPoint = own.PinchPoint;
            }
            d.Seconds(2);
            Shot("33-cold-hand");
            var t = d.Stage.AnchorPictures[0];
            Assert.IsNotNull(t);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(Shots.Folder, "battle-34-anchor.png"), t.EncodeToPNG());
        }

        /// The camera of the anchor picture stands about where the head of the giant is.
        [Test]
        public void NothingOfTheHeroIsInTheAnchorPicture()
        {
            Begin(); d.Stage.Tutorial.Stop();
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            try
            {
                Vector3 hall = d.World(d.Hall);
                ball.transform.SetParent(d.S.Rig.Root, true);
                ball.transform.position = hall + new Vector3(-6, 34, -44) + (new Vector3(4, 0, 12) - new Vector3(-6, 34, -44)).normalized * 6;
                ball.transform.rotation = Quaternion.identity;
                float s = d.S.Rig.Root.lossyScale.x; ball.transform.localScale = Vector3.one * (4 / s);
                var skin = new Material(Shader.Find(ShaderNames.Painted)); skin.SetColor(ShaderNames.Tint, Color.black); ball.GetComponent<MeshRenderer>().sharedMaterial = skin;
                Assert.AreEqual(0, d.Stage.AnchorNumbers[0]);
                Color without = Middle(d.Stage.AnchorPictures[0]);          // made before the ball was there
                d.Sim.Enqueue(new Command { Type = CommandType.TutorialDone }); d.Frames(4);
                Assert.AreEqual(1, d.Stage.AnchorNumbers[0]);
                Color with = Middle(d.Stage.AnchorPictures[0]);
                Assert.IsFalse(ball.GetComponent<MeshRenderer>().forceRenderingOff, "it is drawn again afterwards");
                Assert.Less(Mathf.Abs(without.r - with.r) + Mathf.Abs(without.g - with.g) + Mathf.Abs(without.b - with.b), 0.15f, without + " became " + with);
                Assert.Greater(with.maxColorComponent, 0.2f, "the picture is dark");
            }
            finally { UnityEngine.Object.DestroyImmediate(ball); }
        }

        static Color Middle(Texture2D t)
        {
            Color c = Color.clear; Color[] all = t.GetPixels(96, 96, 64, 64);
            foreach (Color p in all) c += p / all.Length;
            return c;
        }

        [Test]
        public void FrameTimeInTheRealValley()
        {
            Begin(); d.Stage.Tutorial.Stop();
            for (int i = 0; d.Sim.Units.Count < 160; i++)
                SimDev.Spawn(d.Sim, i % 2 == 0 ? UnitKind.Swordsman : UnitKind.Skrit, i % 2 == 0 ? Team.Player : Team.Enemy, new V2(70 + i % 14 * 3, 30 + i / 14 * 3));
            d.Point(d.Right, new V2(90, 45)); d.Point(d.Left, new V2(60, 45));
            d.Frames(60);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 180; i++) d.Stage.Tick(1f / 90);
            double each = clock.Elapsed.TotalMilliseconds / 180;
            Debug.Log("CM BATTLE FRAME real valley, average " + each.ToString("0.00") + " ms, units " + d.Sim.Units.Count);
            Field f = d.Stage.Field;
            void Time(string what, Action a) { a(); var c = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 60; i++) a(); Debug.Log("CM BATTLE REAL " + what + " " + (c.Elapsed.TotalMilliseconds / 60).ToString("0.000") + " ms"); }
            Time("hand", () => d.Stage.HandOf(Side.Right).Tick(0.01f));
            Time("capture", () => f.Units.Capture(d.Sim));
            Time("draw units", () => { f.Marks.Clear(); f.Units.Draw(0.5f, 0.01f, 0.01f); });
            Time("nodes", () => f.Mood.SetNodes(d.Sim.Nodes));
            Time("send", () => f.Marks.Send());
            Shot("41-many");
            Assert.Less(each, 5);
        }

        [Test]
        public void SkyPicture()
        {
            Begin(GiftKind.LegionsCall); d.Stage.Tutorial.Stop();
            Fight(new V2(120, 60)); d.Seconds(1);
            d.S.Rig.Blink(new Vector3(90, 0, -40), 8, ViewLevel.Sky); d.Rest(d.Left, -0.25f); d.Rest(d.Right, 0.25f);
            d.Seconds(2);
            Shot("40-sky");
        }
    }
}
