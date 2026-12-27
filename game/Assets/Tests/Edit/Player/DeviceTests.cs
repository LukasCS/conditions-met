// The two device readers with made-up devices, and the start of OpenXR with the mock runtime of the OpenXR package.
// No headset, no headset software.
using System;
using System.Collections.Generic;
using System.Linq;
using CM.Contracts;
using CM.Player;
using NUnit.Framework;
using Unity.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Hands.ProviderImplementation;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR.Features.Interactions;

namespace CM.Tests.PlayerTests
{
    public class ControllerTests
    {
        const string Layout = "CMTestTouch";
        XRController left, right;
        PlayerRig rig;
        PlayerHands hands;

        [SetUp]
        public void Before()
        {
            // The layout that the OpenXR package makes for the Quest controllers.
            InputSystem.RegisterLayout(typeof(OculusTouchControllerProfile.OculusTouchController), Layout);
            left = Add(UnityEngine.InputSystem.CommonUsages.LeftHand);
            right = Add(UnityEngine.InputSystem.CommonUsages.RightHand);
            rig = Rigs.Headset();
            hands = new PlayerHands(rig);
        }

        static XRController Add(UnityEngine.InputSystem.Utilities.InternedString usage)
        {
            var c = (XRController)InputSystem.AddDevice(Layout);
            InputSystem.SetDeviceUsage(c, usage);
            Set(c, "isTracked", 1f);
            Write(c, c.GetChildControl<QuaternionControl>("deviceRotation"), Quaternion.LookRotation(Vector3.up, Vector3.back));
            Write(c, c.GetChildControl<QuaternionControl>("pointerRotation"), Quaternion.Euler(20, 0, 0));
            At(c, new Vector3(usage == UnityEngine.InputSystem.CommonUsages.LeftHand ? -0.2f : 0.2f, 1.1f, 0.4f));
            return c;
        }

        static void Set(XRController c, string name, float value) => Write(c, (InputControl<float>)c.GetChildControl(name), value);
        static void Write<T>(XRController c, InputControl<T> control, T value) where T : struct
        {
            using (StateEvent.From(c, out InputEventPtr state)) { control.WriteValueIntoEvent(value, state); InputState.Change(c, state); }
        }
        static void At(XRController c, Vector3 at) { Write(c, c.GetChildControl<Vector3Control>("devicePosition"), at); Write(c, c.GetChildControl<Vector3Control>("pointerPosition"), at); }
        void Step(int frames = 1) { for (int i = 0; i < frames; i++) hands.Step(0.011f); }

        [TearDown]
        public void After()
        {
            hands?.Destroy();
            if (rig != null) UnityEngine.Object.DestroyImmediate(rig.gameObject);
            if (left != null) InputSystem.RemoveDevice(left);
            if (right != null) InputSystem.RemoveDevice(right);
            InputSystem.RemoveLayout(Layout);
        }

        [Test]
        public void ControllersMakeHands()
        {
            Step();
            Assert.IsTrue(hands.Left.Tracked && hands.Right.Tracked);
            Assert.AreEqual(HandSourceKind.Controller, hands.Right.Source);
            Assert.Less(Vector3.Distance(hands.Right.Palm.position, new Vector3(0.2f, 1.1f, 0.4f)), 0.001f);
            Assert.Less(Vector3.Angle(hands.Right.Palm.forward, Vector3.forward), 1);
            Assert.Less(Vector3.Angle(hands.Right.Aim.direction, Quaternion.Euler(20, 0, 0) * Vector3.forward), 0.1f);
            rig.Blink(new Vector3(100, 0, 100), 0, ViewLevel.Command);
            Assert.AreEqual(100 + 0.2f * 30, hands.Right.Palm.position.x, 0.01f, "a giant has giant hands");
            Set(right, "isTracked", 0);
            Step(40);
            Assert.IsFalse(hands.Right.Tracked);
        }

        [Test]
        public void ButtonsOfTheTable()
        {
            rig.Blink(new Vector3(100, 0, 100), 0, ViewLevel.Command);
            Step();
            Set(right, "trigger", 1); Step();
            Assert.IsTrue(hands.Right.PinchDown);
            Set(right, "trigger", 0); Step();
            Assert.IsTrue(hands.Right.PinchUp);
            Set(right, "grip", 1); Step();
            Assert.IsTrue(hands.Right.GripDown);
            Set(right, "trigger", 1); Step();
            Assert.IsTrue(hands.SweepHeld(Side.Right));
            Assert.IsFalse(hands.Right.PinchHeld);
            Set(right, "trigger", 0); Set(right, "grip", 0); Step();

            Set(left, "trigger", 1); Step();
            Assert.IsTrue(hands.HealHeld(Side.Left));
            Assert.IsFalse(hands.HealHeld(Side.Right));
            Set(left, "trigger", 0);
            Set(left, "primaryButton", 1); Step();
            Assert.IsTrue(hands.BuildPalmOpen);
            Set(left, "primaryButton", 0); Set(right, "primaryButton", 1); Step();
            Assert.IsFalse(hands.BuildPalmOpen, "only the other hand");
            Set(right, "primaryButton", 0);

            Set(right, "secondaryButton", 1); Step(5);
            Assert.AreEqual(PowerPose.OpenPalm, hands.Right.Pose);
            Set(right, "secondaryButton", 0); Step();
            Assert.IsTrue(hands.ClearSelectionDown, "short press");
            Set(right, "secondaryButton", 1); Step(40); Set(right, "secondaryButton", 0); Step();
            Assert.IsFalse(hands.ClearSelectionDown, "long press");

            Set(left, "menu", 1); Step(10); Set(left, "menu", 0); Step();
            Assert.IsTrue(hands.MenuDown);
            Set(left, "menu", 1); Step(120);
            Assert.IsFalse(hands.SkipHeld);
            Step(30);
            Assert.IsTrue(hands.SkipHeld);
            Set(left, "menu", 0); Step();
            Assert.IsFalse(hands.SkipHeld || hands.MenuDown);
        }

        [Test]
        public void SticksTurnAndChangeTheLevel()
        {
            rig.Blink(new Vector3(100, 0, 100), 0, ViewLevel.Command);
            var stick = right.GetChildControl<Vector2Control>("thumbstick");
            Write(right, stick, new Vector2(1, 0)); Step();
            Assert.AreEqual(1, hands.Turn.x);
            Assert.Less(Vector3.Angle(rig.LookFlat, Quaternion.Euler(0, 30, 0) * Vector3.forward), 0.1f);
            Step(5);
            Assert.AreEqual(0, hands.Turn.x);
            Write(right, stick, Vector2.zero); Step();
            Write(right, stick, new Vector2(0, 1)); Step();
            Assert.AreEqual(ViewLevel.Sky, rig.Level);
            var other = left.GetChildControl<Vector2Control>("thumbstick");
            Write(left, other, new Vector2(0, 1)); Step();
            Assert.AreEqual(Vector2.zero, hands.Move, "only at human scale");
            rig.Blink(Vector3.zero, 0, ViewLevel.Human); Step();
            Assert.AreEqual(1, hands.Move.y, 0.01f);
        }

        [Test]
        public void SwingWithTheButtonThrowsWindAndDoesNotClear()
        {
            Step();
            int winds = 0; bool cleared = false; Vector3 way = default;
            void Frame() { Step(); if (hands.WindThrown(Side.Right, out Vector3 w)) { winds++; way = w; } cleared |= hands.ClearSelectionDown; }
            Set(right, "secondaryButton", 1);
            for (int i = 0; i < 5; i++) Frame();
            for (int i = 0; i < 14; i++) { At(right, new Vector3(0.2f, 1.1f, 0.4f + i * 0.022f)); Frame(); }
            Set(right, "secondaryButton", 0); Frame();
            Assert.AreEqual(1, winds);
            Assert.Less(Vector3.Angle(way, Vector3.forward), 1);
            Assert.IsFalse(cleared);
        }

        [Test]
        public void ControllersMakeTheGesturesOfThePeoples()
        {
            rig.Blink(new Vector3(100, 3, 100), 0, ViewLevel.Command);
            Step();
            float ground = (3 - rig.Offset.position.y) / rig.Scale;
            Vector3 at = new Vector3(0.2f, ground + 0.55f, 0.4f);
            int stamps = 0, pulls = 0, throws = 0, winds = 0, meteors = 0; bool clears = false; Vector3 point = default, fly = default;
            void Go(Vector3 speed, int frames)
            {
                for (int i = 0; i < frames; i++)
                {
                    at += speed * 0.011f; At(right, at); Step();
                    if (hands.StampDown(Side.Right, out Vector3 p)) { stamps++; point = p; }
                    if (hands.PulledUp(Side.Right, out p)) { pulls++; point = p; }
                    if (hands.Threw(Side.Right, out p)) { throws++; fly = p; }
                    if (hands.WindThrown(Side.Right, out _)) winds++;
                    if (hands.MeteorStruck(Side.Right, out _)) meteors++;
                    clears |= hands.ClearSelectionDown;
                }
            }
            Go(Vector3.zero, 20); Go(Vector3.down * 1.6f, 25); Go(Vector3.zero, 20);
            Assert.AreEqual(1, stamps, "the carried controller comes down on the ground");
            Assert.AreEqual(3, point.y, 0.01f);

            Set(right, "secondaryButton", 1); Go(Vector3.zero, 15);
            Assert.IsFalse(hands.FingerDraws(Side.Right, out _), "a short press clears the selection");
            Go(Vector3.zero, 60);
            Assert.IsTrue(hands.FingerDraws(Side.Right, out _));
            Set(right, "secondaryButton", 0); Go(Vector3.zero, 20);
            Assert.IsFalse(hands.FingerDraws(Side.Right, out _) || clears);

            Set(right, "grip", 1); Go(Vector3.zero, 10); Go(Vector3.up * 1.5f, 20); Set(right, "grip", 0); Go(Vector3.zero, 20);
            Assert.AreEqual(1, pulls);

            throws = 0;
            Set(right, "trigger", 1); Go(Vector3.zero, 30); Go(new Vector3(0, 0.8f, 2), 15); Set(right, "trigger", 0); Go(new Vector3(0, 0.8f, 2), 2); Go(Vector3.zero, 10);
            Assert.AreEqual(1, throws);
            Assert.AreEqual(2.15f, fly.magnitude, 0.2f);

            // Palm up with the side button, then turned over. The land stays where it is.
            Quaternion over = Quaternion.LookRotation(Vector3.up, Vector3.back), under = over;
            for (int i = 0; i < 4; i++)
            {
                Quaternion turn = Quaternion.AngleAxis(90 * i, Vector3.forward) * over;
                if (Vector3.Angle(Controllers.PalmFromGrip(Side.Right, turn) * Vector3.down, Vector3.up) < 5) under = turn;
            }
            Assert.AreNotEqual(over, under);
            Write(right, right.GetChildControl<QuaternionControl>("deviceRotation"), under); Go(Vector3.zero, 5);
            Set(right, "grip", 1); Go(Vector3.zero, 20);
            Assert.IsFalse(hands.SeedFalls(Side.Right, out _));
            Write(right, right.GetChildControl<QuaternionControl>("deviceRotation"), Quaternion.AngleAxis(180, Vector3.forward) * under); Go(Vector3.zero, 3);
            Assert.IsTrue(hands.SeedFalls(Side.Right, out _));
            Vector3 stood = rig.Root.position;
            Go(Vector3.right * 0.5f, 30);
            Assert.Less(Vector3.Distance(stood, rig.Root.position), 0.01f, "the hand sows and does not pull the land");
            Set(right, "grip", 0); Go(Vector3.zero, 3);
            Assert.IsFalse(hands.SeedFalls(Side.Right, out _));

            at = rig.Head.localPosition + new Vector3(0.2f, 0.05f, 0.3f);
            Set(right, "grip", 1); Go(Vector3.zero, 60);
            Assert.IsTrue(hands.BannerHeld(Side.Right, out Vector3 banner));
            Assert.AreEqual(3, banner.y, 0.01f);
            Set(right, "grip", 0); Go(Vector3.zero, 3);
            Assert.IsFalse(hands.BannerHeld(Side.Right, out _));
            Assert.AreEqual(0, winds + meteors);
        }

        [Test]
        public void ReadingMakesNoMemory()
        {
            Step(50);
            long before = GC.GetAllocatedBytesForCurrentThread();
            Step(500);
            Assert.Less((GC.GetAllocatedBytesForCurrentThread() - before) / 500, 64);
        }
    }

    /// A hand tracking device made of numbers, through the real XR Hands package.
    public class TrackedHandTests
    {
        const string Id = "CM-Test-Hands";
        static bool seen;
        static HandShape shape;
        static Vector3 at;

        class Provider : XRHandSubsystemProvider
        {
            readonly Pose[] joints = new Pose[26];
            public override void Start() { }
            public override void Stop() { }
            public override void Destroy() { }
            public override void GetHandLayout(NativeArray<bool> layout) { for (int i = 0; i < layout.Length; i++) layout[i] = true; }
            public override XRHandSubsystem.UpdateSuccessFlags TryUpdateHands(XRHandSubsystem.UpdateType type, ref Pose leftRoot, NativeArray<XRHandJoint> left, ref Pose rightRoot, NativeArray<XRHandJoint> right)
            {
                if (!seen) return XRHandSubsystem.UpdateSuccessFlags.None;
                Fill(Side.Left, Handedness.Left, left); Fill(Side.Right, Handedness.Right, right);
                return XRHandSubsystem.UpdateSuccessFlags.All;
            }
            void Fill(Side side, Handedness hand, NativeArray<XRHandJoint> to)
            {
                HandPoses.Build(side, shape, new Pose(Vector3.Scale(at, new Vector3(side == Side.Left ? -1 : 1, 1, 1)), Quaternion.identity), joints);
                for (int i = 0; i < 26; i++)
                {
                    // By name, so a wrong order of HandJoint is found.
                    var id = (XRHandJointID)Enum.Parse(typeof(XRHandJointID), ((HandJoint)i).ToString());
                    to[id.ToIndex()] = XRHandProviderUtility.CreateJoint(hand, XRHandJointTrackingState.Pose, id, joints[i]);
                }
            }
        }

        [Test]
        public void HandsComeThroughXrHands()
        {
            XRHandSubsystemDescriptor.Register(new XRHandSubsystemDescriptor.Cinfo { id = Id, providerType = typeof(Provider) });
            var all = new List<XRHandSubsystemDescriptor>();
            SubsystemManager.GetSubsystemDescriptors(all);
            XRHandSubsystem system = all.First(d => d.id == Id).Create();
            PlayerRig rig = Rigs.Headset();
            var hands = new PlayerHands(rig);
            try
            {
                system.Start();
                void Step(int frames) { for (int i = 0; i < frames; i++) { system.TryUpdateHands(XRHandSubsystem.UpdateType.Dynamic); hands.Step(0.011f); } }
                seen = true; shape = HandShape.Rest; at = new Vector3(0.2f, 1.1f, 0.4f);
                Step(5);
                Assert.AreEqual(HandSourceKind.TrackedHand, hands.Right.Source);
                Assert.IsTrue(hands.Left.Tracked);
                Assert.Less(Vector3.Distance(hands.Right.Palm.position, at), 0.001f);
                var want = new Pose[26];
                HandPoses.Build(Side.Right, shape, new Pose(at, Quaternion.identity), want);
                for (int i = 0; i < 26; i++) Assert.Less(Vector3.Distance(want[i].position, hands.Right.Joint((HandJoint)i).position), 0.001f, ((HandJoint)i).ToString());
                Assert.IsFalse(hands.Right.PinchHeld);
                shape = HandShape.Pinch; Step(1);
                Assert.IsTrue(hands.Right.PinchDown && hands.Left.PinchDown);
                shape = HandShape.Fist; Step(30);
                Assert.IsTrue(hands.Right.GripHeld);
                seen = false; Step(20);
                Assert.IsTrue(hands.Right.Tracked, "kept for 0.35 s");
                Step(20);
                Assert.IsFalse(hands.Right.Tracked);
            }
            finally
            {
                hands.Destroy();
                system.Destroy();
                UnityEngine.Object.DestroyImmediate(rig.gameObject);
            }
        }
    }

    public class OpenXrTests
    {
        [Test]
        public void HandJointsHaveTheOrderOfXrHands()
        {
            foreach (HandJoint j in Enum.GetValues(typeof(HandJoint))) Assert.AreEqual(j.ToString(), ((XRHandJointID)((int)j + 1)).ToString());
        }

        [Test]
        public void FlatAndScriptNeverStartOpenXr()
        {
            Assume.That(Application.isBatchMode);
            foreach (HandMode mode in new[] { HandMode.Flat, HandMode.Script, HandMode.Auto })      // Auto in batchmode is flat
            {
                IPlayerRig rig = RigFactory.Create(mode, new GameSettings());
                Assert.IsTrue(rig.IsFlat);
                Assert.IsNotNull(HandsFactory.Create(mode, rig));
                UnityEngine.Object.DestroyImmediate(rig.Root.gameObject);
            }
            Assert.IsTrue(XRGeneralSettings.Instance == null || XRGeneralSettings.Instance.Manager.activeLoader == null);
        }

        /// Starts and stops OpenXR through our code, with the mock runtime of the OpenXR package instead of a headset.
        /// Three safeguards against starting the headset software of this computer: only in the copy of the project, only when
        /// the package says that it will load the mock library, and XR_RUNTIME_JSON names a file that does not exist.
        [Test]
        public void XrStartsAndStopsWithTheMockRuntime()
        {
            if (!Application.isBatchMode || !Application.dataPath.Replace('\\', '/').Contains("/artifacts/iso/")) Assert.Ignore("only with unity.ps1 -Module Player");
            const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            Type Find(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).FirstOrDefault(t => t != null);
            Type mock = System.Reflection.Assembly.Load("Unity.XR.OpenXR.TestTooling").GetType("UnityEngine.XR.OpenXR.TestTooling.MockOpenXREnvironment");
            Type libraries = Find("UnityEditor.XR.OpenXR.Features.OpenXRChooseRuntimeLibraries");
            Assert.IsNotNull(mock); Assert.IsNotNull(libraries);
            string before = Environment.GetEnvironmentVariable("XR_RUNTIME_JSON");
            Environment.SetEnvironmentVariable("XR_RUNTIME_JSON", "C:/no-headset-in-tests.json");
            var environment = (IDisposable)mock.GetMethod("CreateEnvironment", any).Invoke(null, null);
            try
            {
                mock.GetMethod("PrepareBeforeTest", any).Invoke(environment, null);
                string library = (string)libraries.GetMethod("DefineEditorLoaderLibraryPath", any).Invoke(null, null);
                StringAssert.Contains("MockRuntime", library);

                Assert.IsTrue(XrStart.Begin(), XrStart.Problem);
                Assert.IsNotNull(XRGeneralSettings.Instance.Manager.activeLoader);
                Assert.IsTrue(XrStart.Begin(), "a second call changes nothing");
                var displays = new List<UnityEngine.XR.XRDisplaySubsystem>();
                SubsystemManager.GetSubsystems(displays);
                Assert.AreEqual(1, displays.Count);
                PlayerRig rig = Rigs.Headset();
                var hands = new PlayerHands(rig);
                for (int i = 0; i < 5; i++) { rig.WatchHeadset(0.01f); hands.Step(0.01f); }
                hands.Destroy();
                UnityEngine.Object.DestroyImmediate(rig.gameObject);
                XrStart.End();
                Assert.IsNull(XRGeneralSettings.Instance.Manager.activeLoader);
            }
            finally
            {
                XrStart.End();
                environment.Dispose();
                Environment.SetEnvironmentVariable("XR_RUNTIME_JSON", before);
            }
        }

        [Test]
        public void NoLoaderMeansFlatWithAReason()
        {
            var none = ScriptableObject.CreateInstance<XRGeneralSettings>();
            var real = XRGeneralSettings.Instance;
            try
            {
                XRGeneralSettings.Instance = none;
                Assert.IsFalse(XrStart.Begin());
                Assert.IsNotEmpty(XrStart.Problem);
                none.Manager = ScriptableObject.CreateInstance<XRManagerSettings>();        // no loader could start
                Assert.IsFalse(XrStart.Begin());
                Assert.AreEqual("No headset was found", XrStart.Problem);
            }
            finally { XRGeneralSettings.Instance = real; UnityEngine.Object.DestroyImmediate(none); }
        }
    }
}
