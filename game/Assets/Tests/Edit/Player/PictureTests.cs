using System.Linq;
using CM.Contracts;
using CM.Player;
using NUnit.Framework;
using UnityEngine;

namespace CM.Tests.PlayerTests
{
    /// Pictures in artifacts/shots: player-*.png. Somebody has to look at them.
    public class PictureTests
    {
        GameObject scene;
        PlayerRig rig;
        readonly System.Collections.Generic.List<Material> materials = new System.Collections.Generic.List<Material>();

        [SetUp]
        public void Before()
        {
            scene = new GameObject("Scene");
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(scene.transform); sun.type = LightType.Directional; sun.transform.rotation = Quaternion.Euler(45, -30, 0); sun.intensity = 1.2f;
            rig = (PlayerRig)RigFactory.Create(HandMode.Flat, new GameSettings());
            rig.Camera.clearFlags = CameraClearFlags.SolidColor;
            rig.Camera.backgroundColor = new Color(0.45f, 0.6f, 0.8f);
        }

        [TearDown]
        public void After()
        {
            Object.DestroyImmediate(scene); Object.DestroyImmediate(rig.gameObject);
            foreach (var m in materials) Object.DestroyImmediate(m);
            materials.Clear();
        }

        GameObject Part(PrimitiveType type, Transform parent, Vector3 at, Quaternion turn, Vector3 size, Color colour)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at; go.transform.localRotation = turn; go.transform.localScale = size;
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.color = colour; m.SetFloat("_Smoothness", 0.1f); materials.Add(m);
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        // Bones as capsules. This shows the joints, not the real hand model, which CM.Art makes.
        void Bones(System.Func<HandJoint, Pose> joint, float scale, Color colour)
        {
            void Bone(HandJoint a, HandJoint b, float thick)
            {
                Vector3 p = joint(a).position, q = joint(b).position;
                Part(PrimitiveType.Capsule, scene.transform, (p + q) / 2, Quaternion.FromToRotation(Vector3.up, q - p), new Vector3(thick * scale, Vector3.Distance(p, q) / 2 + thick * scale * 0.4f, thick * scale), colour);
            }
            for (int f = 0; f < 4; f++)
            {
                int first = (int)HandJoint.IndexMetacarpal + f * 5;
                Bone(HandJoint.Wrist, (HandJoint)first, 0.018f);
                for (int i = 0; i < 4; i++) Bone((HandJoint)(first + i), (HandJoint)(first + i + 1), i == 0 ? 0.020f : 0.015f);
                Pose tip = joint((HandJoint)(first + 4));
                Part(PrimitiveType.Cube, scene.transform, tip.position + tip.rotation * new Vector3(0, 0.0075f, -0.006f) * scale, tip.rotation, new Vector3(0.009f, 0.002f, 0.011f) * scale, Color.red);
            }
            for (int i = (int)HandJoint.ThumbMetacarpal; i < (int)HandJoint.ThumbTip; i++) Bone((HandJoint)i, (HandJoint)(i + 1), 0.018f);
            Bone(HandJoint.Wrist, HandJoint.ThumbMetacarpal, 0.018f);
            Pose thumb = joint(HandJoint.ThumbTip);
            Part(PrimitiveType.Cube, scene.transform, thumb.position + thumb.rotation * new Vector3(0, 0.009f, -0.006f) * scale, thumb.rotation, new Vector3(0.011f, 0.002f, 0.013f) * scale, Color.red);
        }

        [Test]
        public void HandShapesPicture()
        {
            var shapes = new[] { HandShape.Rest, HandShape.Point, HandShape.Pinch, HandShape.Fist, HandShape.Open };
            rig.Blink(Vector3.zero, 0, ViewLevel.Human);
            rig.Camera.nearClipPlane = 0.02f;
            rig.Camera.fieldOfView = 40;
            Vector3 eye = rig.Head.position;
            for (int i = 0; i < shapes.Length; i++)
                for (int row = 0; row < 3; row++)
                {
                    // Rows: from above, from the side of the thumb, left hand from the palm.
                    Side side = row == 2 ? Side.Left : Side.Right;
                    Quaternion turn = row == 0 ? Quaternion.LookRotation(Vector3.up, Vector3.back) : row == 1 ? Quaternion.LookRotation(Vector3.up, Vector3.right) : Quaternion.LookRotation(Vector3.up, Vector3.forward);
                    var joints = new Pose[26];
                    HandPoses.Build(side, shapes[i], new Pose(eye + new Vector3((i - 2) * 0.25f, (1 - row) * 0.24f - 0.03f, 1.1f), turn), joints);
                    Bones(j => joints[(int)j], 1, side == Side.Right ? new Color(0.9f, 0.7f, 0.55f) : new Color(0.6f, 0.7f, 0.9f));
                }
            Shots.Save(rig.Camera, "player-hand-shapes");
        }

        [Test]
        public void DarknessAndVignette()
        {
            Part(PrimitiveType.Cube, scene.transform, new Vector3(0, -1, 0), Quaternion.identity, new Vector3(600, 1, 600), new Color(0.43f, 0.66f, 0.29f));
            for (int i = 0; i < 40; i++) Part(PrimitiveType.Cube, scene.transform, new Vector3(i * 37 % 90 - 45, 2, 20 + i * 53 % 80), Quaternion.identity, new Vector3(3, 6, 3), new Color(0.5f, 0.3f, 0.2f));
            foreach (ViewLevel level in new[] { ViewLevel.Human, ViewLevel.Command })
            {
                rig.Blink(Vector3.zero, 0, level);
                rig.SetVignette(0); rig.SetDarkness(0);
                Color middle, corner;
                float Light(Texture2D t, float x, float y) { Color c = t.GetPixel((int)(t.width * x), (int)(t.height * y)); return c.r + c.g + c.b; }
                Texture2D clear = Shots.Take(rig.Camera, 640, 360);
                float clearCorner = Light(clear, 0.02f, 0.95f), clearMiddle = Light(clear, 0.5f, 0.5f);
                Assert.Greater(clearCorner, 0.5f);
                rig.SetVignette(HandTuning.VignetteAmount);
                Texture2D pull = Shots.Take(rig.Camera, 640, 360);
                Assert.Less(Light(pull, 0.02f, 0.95f), clearCorner * 0.7f, "the corner is darker");
                Assert.AreEqual(clearMiddle, Light(pull, 0.5f, 0.5f), 0.02f, "the middle is free");
                Shots.Save(rig.Camera, "player-vignette-pull-" + level);
                rig.SetVignette(0.75f);
                Shots.Save(rig.Camera, "player-vignette-story-" + level);
                rig.SetVignette(1);
                Assert.IsTrue(Black(rig.Camera), "closed sight is black");
                rig.SetVignette(0); rig.SetDarkness(1);
                Assert.IsTrue(Black(rig.Camera), "darkness is black");
                rig.SetDarkness(0.5f);
                Texture2D half = Shots.Take(rig.Camera, 640, 360);
                middle = half.GetPixel(320, 180); corner = half.GetPixel(10, 340);
                Assert.Greater(middle.g + corner.g, 0.1f);
                Assert.Less(Light(half, 0.02f, 0.95f), clearCorner * 0.9f);
                foreach (var t in new[] { clear, pull, half }) Object.DestroyImmediate(t);
            }
        }

        static bool Black(Camera camera)
        {
            Texture2D t = Shots.Take(camera, 320, 180);
            bool black = t.GetPixels32().All(p => p.r + p.g + p.b <= 3);
            Object.DestroyImmediate(t);
            return black;
        }

        /// The two arrows on the arm lie where the finger has to touch, also in a gust of wind.
        [Test]
        public void WristArrowsPicture()
        {
            Part(PrimitiveType.Cube, scene.transform, new Vector3(0, -1, 0), Quaternion.identity, new Vector3(900, 1, 900), new Color(0.43f, 0.66f, 0.29f));
            rig.Blink(Vector3.zero, 0, ViewLevel.Command);
            var hand = new PlayerHand(Side.Left, rig);
            var frame = new HandFrame { Valid = true, Source = HandSourceKind.TrackedHand };
            Vector3 head = rig.Head.localPosition, at = head + new Vector3(-0.05f, -0.22f, 0.30f);
            frame.Palm = new Pose(at, Quaternion.Euler(-15, 50, 0));
            HandPoses.Build(Side.Left, HandShape.Rest, frame.Palm, frame.Joints);
            hand.Step(frame, 0.01f, head);
            var arrows = new WristButtons(rig);
            Vector4 gust = Shader.GetGlobalVector(ShaderNames.Gust);
            try
            {
                Pose wrist = frame.Joints[(int)HandJoint.Wrist];
                rig.Head.localRotation = Quaternion.LookRotation(wrist.position + Vector3.forward * 0.03f - head);
                rig.Camera.fieldOfView = 45; rig.Camera.aspect = 16f / 9;
                Bones(hand.Joint, rig.Scale, new Color(0.9f, 0.7f, 0.55f));
                Part(PrimitiveType.Capsule, scene.transform, rig.Offset.TransformPoint(wrist.position - wrist.rotation * Vector3.forward * 0.11f), rig.Offset.rotation * wrist.rotation * Quaternion.Euler(90, 0, 0), new Vector3(0.05f, 0.11f, 0.05f) * rig.Scale, new Color(0.9f, 0.7f, 0.55f));
                arrows.Show(hand, rig);
                Transform root = rig.Offset.Find("WristButtons");
                Assert.IsTrue(root.gameObject.activeSelf);
                // A gust from close by pushes for sure; the normal wind comes and goes.
                Vector3 from = root.position + rig.Offset.rotation * new Vector3(-1, 0, 0);
                Shader.SetGlobalVector(ShaderNames.Gust, new Vector4(from.x, from.y, from.z, 100));
                // Warm light at the place that the finger has to touch, on a dark plate.
                Color At(Texture2D t, string name)
                {
                    Vector3 v = rig.Camera.WorldToViewportPoint(root.Find(name).TransformPoint(new Vector3(0, 0, 0.0045f)));     // the middle of the arrow
                    return t.GetPixel((int)(v.x * t.width), (int)(v.y * t.height));
                }
                Texture2D with = Shots.Take(rig.Camera, 640, 360);
                Shots.Save(rig.Camera, "player-wrist-arrows");
                foreach (string name in new[] { "Higher", "Lower" })
                {
                    Color c = At(with, name);
                    Assert.Greater(c.r, 0.6f, name); Assert.Greater(c.r, c.b + 0.15f, name);
                }
                Object.DestroyImmediate(with);
            }
            finally { Shader.SetGlobalVector(ShaderNames.Gust, gust); arrows.Destroy(); }
        }

        [Test]
        public void FlatViewPicture()
        {
            var hands = (PlayerHands)HandsFactory.Create(HandMode.Flat, rig);
            Part(PrimitiveType.Cube, scene.transform, new Vector3(100, -0.5f, 100), Quaternion.identity, new Vector3(900, 1, 900), new Color(0.43f, 0.66f, 0.29f));
            for (int i = 0; i < 12; i++) Part(PrimitiveType.Capsule, scene.transform, new Vector3(94 + i % 4 * 3, 0.9f, 138 + i / 4 * 3), Quaternion.identity, new Vector3(0.7f, 0.9f, 0.7f), new Color(0.8f, 0.2f, 0.15f));
            rig.Blink(new Vector3(100, 0, 100), 0, ViewLevel.Command);
            var i2 = new FlatInput { Present = true, Mouse = new Vector2(rig.Camera.pixelWidth * 0.56f, rig.Camera.pixelHeight * 0.45f), TabDown = true };
            for (int n = 0; n < 30; n++) { hands.StepMouse(i2, 0.02f); i2.TabDown = false; }
            Bones(hands.Right.Joint, rig.Scale, new Color(0.9f, 0.7f, 0.55f));
            Bones(hands.Left.Joint, rig.Scale, new Color(0.6f, 0.7f, 0.9f));
            Shots.Save(rig.Camera, "player-flat-command");
        }
    }
}
