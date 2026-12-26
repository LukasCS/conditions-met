using CM.Contracts;
using CM.Player;
using NUnit.Framework;
using UnityEngine;

namespace CM.Tests.PlayerTests
{
    internal static class Rigs
    {
        /// A rig as with a headset, but nothing is started and the test sets the head.
        public static PlayerRig Headset(GameSettings settings = null)
        {
            var rig = new GameObject("Rig").AddComponent<PlayerRig>();
            rig.Make(settings ?? new GameSettings(), false);
            rig.Head.localPosition = new Vector3(0, 1.6f, 0);
            return rig;
        }
    }

    public class RigTests
    {
        GameSettings settings;
        PlayerRig rig;

        [SetUp] public void Before() { settings = new GameSettings(); rig = Rigs.Headset(settings); }
        [TearDown] public void After() { Object.DestroyImmediate(rig.gameObject); }

        static void Near(Vector3 a, Vector3 b, float by, string what = "") => Assert.Less(Vector3.Distance(a, b), by, what + " expected " + a + " but was " + b);

        [TestCase(ViewLevel.Near, 20, 15), TestCase(ViewLevel.Command, 30, 33), TestCase(ViewLevel.Sky, 100, 130)]
        public void GiantEyesAreAtTheHeightOfTheLevel(ViewLevel level, float scale, float height)
        {
            foreach (float real in new[] { 1.05f, 1.6f, 1.9f })     // seated, standing, tall
            {
                rig.Head.localPosition = new Vector3(0.8f, real, -0.5f);
                rig.Head.localRotation = Quaternion.Euler(40, 70, 5);
                rig.Blink(new Vector3(120, 3, 60), 25, level);
                Assert.AreEqual(level, rig.Level);
                Assert.AreEqual(scale, rig.Scale);
                Near(new Vector3(120, 3 + height, 60), rig.Head.position, 0.01f);
                Assert.Less(Vector3.Angle(Quaternion.Euler(0, 25, 0) * Vector3.forward, rig.LookFlat), 0.1f);
                Assert.Less(Vector3.Angle(rig.Root.up, Vector3.up), 0.01f, "the horizon is level");
                Assert.AreEqual(0.08f * scale, rig.Camera.nearClipPlane, 0.001f);
                Assert.AreEqual(7000, rig.Camera.farClipPlane);
            }
        }

        [Test]
        public void HumanKeepsHisRealHeightAndStandsOnThePoint()
        {
            rig.Head.localPosition = new Vector3(-0.4f, 1.72f, 0.3f);
            rig.Head.localRotation = Quaternion.Euler(0, -130, 0);
            rig.Blink(new Vector3(5, 2, 7), 180, ViewLevel.Human);
            Near(new Vector3(5, 3.72f, 7), rig.Head.position, 0.001f);
            Assert.Less(Vector3.Angle(Vector3.back, rig.LookFlat), 0.1f);
        }

        [Test]
        public void LookingStraightDownStillGivesAWay()
        {
            rig.Head.localRotation = Quaternion.Euler(0, 40, 0) * Quaternion.Euler(88, 0, 0);
            rig.Blink(Vector3.zero, 10, ViewLevel.Command);
            Assert.Less(Vector3.Angle(Quaternion.Euler(0, 10, 0) * Vector3.forward, rig.LookFlat), 0.5f);
        }

        [Test]
        public void LandHeightMovesTheLand()
        {
            settings.LandHeightOffset = 0.3f;       // land up = eyes nearer to it
            rig.Blink(Vector3.zero, 0, ViewLevel.Command);
            Assert.AreEqual(33 - 0.3f * 30, rig.Head.position.y, 0.01f);
            settings.LandHeightOffset = -0.2f;
            rig.Step(0.01f);
            Assert.AreEqual(33 + 0.2f * 30, rig.Head.position.y, 0.01f);
            settings.LandHeightOffset = 5;
            rig.Step(0.01f);
            Assert.AreEqual(33 - 0.4f * 30, rig.Head.position.y, 0.01f, "at most 0.4 m");
            rig.Blink(Vector3.zero, 0, ViewLevel.Human);
            Assert.AreEqual(1.6f, rig.Head.position.y, 0.001f, "not in the story");
        }

        [Test]
        public void BlinkGoesDarkMovesAndComesBack()
        {
            rig.Blink(Vector3.zero, 0, ViewLevel.Human);
            rig.WithTime = true;
            rig.Blink(new Vector3(50, 0, 50), 0, ViewLevel.Command);
            Vector3 before = rig.Head.position;
            for (int i = 0; i < 14; i++) rig.Step(0.01f);
            Near(before, rig.Head.position, 0.001f, "not moved while it can be seen");
            Assert.AreEqual(ViewLevel.Human, rig.Level);
            Assert.IsTrue(rig.Blinking);
            for (int i = 0; i < 2; i++) rig.Step(0.01f);
            Assert.AreEqual(ViewLevel.Command, rig.Level);
            for (int i = 0; i < 16; i++) rig.Step(0.01f);
            Assert.IsFalse(rig.Blinking);
            rig.SetDarkness(1);
            rig.Blink(Vector3.zero, 0, ViewLevel.Near);
            Assert.AreEqual(ViewLevel.Near, rig.Level, "in the dark there is nothing to wait for");
        }

        [Test]
        public void HeadThatIsKnownLaterIsPlacedAgain()
        {
            rig.Head.localPosition = Vector3.zero;
            rig.Blink(new Vector3(100, 0, 100), 0, ViewLevel.Command);
            rig.Head.localPosition = new Vector3(0.5f, 1.2f, 0.5f);
            rig.Watch(true, 0.01f);
            Near(new Vector3(100, 33, 100), rig.Head.position, 0.01f);
            rig.Head.localPosition = new Vector3(0.7f, 1.2f, 0.5f);
            rig.Watch(true, 0.01f);
            Assert.AreEqual(106, rig.Head.position.x, 0.01f, "after that the player may move his head");
        }

        [Test]
        public void HeadsetAwayAfterOneSecond()
        {
            for (int i = 0; i < 9; i++) rig.Watch(false, 0.1f);
            Assert.IsFalse(rig.HeadsetAway);
            rig.Watch(false, 0.11f); rig.Watch(false, 0.1f);
            Assert.IsTrue(rig.HeadsetAway);
            rig.Watch(true, 0.1f);
            Assert.IsFalse(rig.HeadsetAway);
        }

        // --- moving over the land ---

        Locomotion moving;
        ScriptHands hands;

        void Moving(ViewLevel level)
        {
            rig.Blink(new Vector3(128, 0, 128), 0, level);
            moving = new Locomotion(rig);
            hands = new ScriptHands(rig.Offset);
            Real(Side.Left, new Vector3(-0.2f, 1.1f, 0.4f)); Real(Side.Right, new Vector3(0.2f, 1.1f, 0.4f));
        }

        void Real(Side side, Vector3 at)
        {
            hands.Hand(side).Palm = new Pose(rig.Offset.TransformPoint(at), rig.Offset.rotation);
            hands.Hand(side).PinchPoint = rig.Offset.TransformPoint(at);
        }

        void Drag(Side side, Vector3 from, Vector3 to, int frames, float dt = 0.01f)
        {
            for (int i = 1; i <= frames; i++) { Real(side, Vector3.Lerp(from, to, i / (float)frames)); moving.Step(hands, hands, dt); }
        }

        [Test]
        public void GripPullsTheLandOneToOneAndNeverUp()
        {
            Moving(ViewLevel.Command);
            Vector3 a = new Vector3(0.2f, 1.1f, 0.6f), b = new Vector3(0.2f, 1.3f, 0.2f);
            Real(Side.Right, a);
            hands.RightHand.SetGrip(true);
            moving.Step(hands, hands, 0.01f);
            Vector3 grabbed = hands.Right.Palm.position;
            Drag(Side.Right, a, b, 60);
            Near(new Vector3(128, 33, 128 + 0.4f * 30), rig.Head.position, 0.05f);
            Assert.AreEqual(grabbed.z, hands.Right.Palm.position.z, 0.05f, "the hand stays on the same piece of land");
            hands.RightHand.SetGrip(false);
            Drag(Side.Right, b, a, 20);
            Assert.AreEqual(128 + 12, rig.Head.position.z, 0.05f, "without the grip nothing moves");
        }

        [Test]
        public void NothingPulls()
        {
            Vector3 a = new Vector3(0.2f, 1.1f, 0.6f), b = new Vector3(0.2f, 1.1f, 0.3f);
            void Stays(string why) { Vector3 p = rig.Head.position; Real(Side.Right, a); moving.Step(hands, hands, 0.01f); Drag(Side.Right, a, b, 30); Near(p, rig.Head.position, 0.001f, why); }
            Moving(ViewLevel.Human); hands.RightHand.SetGrip(true); Stays("human scale");
            Moving(ViewLevel.Command); hands.RightHand.SetGrip(true); rig.InputLocked = true; Stays("locked"); rig.InputLocked = false;
            hands.RightHand.Sweep = true; Stays("sweep"); hands.RightHand.Sweep = false;
            hands.BuildPalmOpen = true; Stays("building palm"); hands.BuildPalmOpen = false;
            hands.RightHand.SetGrip(false); hands.RightHand.SetPinch(true); Stays("one pinch");
        }

        [Test]
        public void ABlowWithTheFistDoesNotPull()
        {
            Moving(ViewLevel.Command);
            hands.RightHand.SetGrip(true);
            Vector3 a = new Vector3(0.2f, 1.3f, 0.4f);
            Real(Side.Right, a); moving.Step(hands, hands, 0.01f);
            Drag(Side.Right, a, a + new Vector3(0, -0.3f, 0.08f), 15);
            Near(new Vector3(128, 33, 128), rig.Head.position, 0.01f);
        }

        [Test]
        public void AJumpOfTheTrackingDoesNotPullAndTheHandGoesOnAfterIt()
        {
            Moving(ViewLevel.Command);
            hands.RightHand.SetGrip(true);
            Vector3 a = new Vector3(0.2f, 1.1f, 0.6f), jumped = a + Vector3.back * 0.2f;
            Real(Side.Right, a); moving.Step(hands, hands, 0.01f);
            Real(Side.Right, jumped); moving.Step(hands, hands, 0.01f);
            Near(new Vector3(128, 33, 128), rig.Head.position, 0.01f);
            Drag(Side.Right, jumped, jumped + Vector3.back * 0.1f, 20);
            Near(new Vector3(128, 33, 128 + 3), rig.Head.position, 0.05f);
        }

        /// A very quick frame makes the speed of a slow hand look high. Only the way counts.
        [Test]
        public void ShortFramesPullToo()
        {
            Moving(ViewLevel.Command);
            hands.RightHand.SetGrip(true);
            Vector3 a = new Vector3(0.2f, 1.1f, 0.6f);
            Real(Side.Right, a); moving.Step(hands, hands, 0.0005f);
            for (int i = 1; i <= 10; i++) { Real(Side.Right, a + Vector3.back * 0.01f * i); moving.Step(hands, hands, 0.0005f); }
            Near(new Vector3(128, 33, 128 + 3), rig.Head.position, 0.05f);
        }

        [Test]
        public void PlayerStaysNearTheValley()
        {
            Moving(ViewLevel.Sky);
            hands.RightHand.SetGrip(true);
            for (int i = 0; i < 20; i++) { Real(Side.Right, new Vector3(0.2f, 1, 0.6f)); hands.RightHand.SetGrip(false); moving.Step(hands, hands, 0.01f); hands.RightHand.SetGrip(true); moving.Step(hands, hands, 0.01f); Drag(Side.Right, new Vector3(0.2f, 1, 0.6f), new Vector3(0.2f, 1, 0.1f), 10); }
            Assert.AreEqual(256 + HandTuning.LandMargin, rig.Head.position.z, 0.1f);
        }

        [Test]
        public void SnapTurnKeepsTheEyesInPlace()
        {
            rig.Head.localPosition = new Vector3(0.5f, 1.5f, 0.2f);
            Moving(ViewLevel.Near);
            Vector3 head = rig.Head.position;
            hands.Turn = new Vector2(1, 0);
            moving.Step(hands, hands, 0.01f);
            Near(head, rig.Head.position, 0.01f);
            Assert.Less(Vector3.Angle(Quaternion.Euler(0, 30, 0) * Vector3.forward, rig.LookFlat), 0.1f);
            settings.SnapDegrees = 45; hands.Turn = new Vector2(-1, 0);
            moving.Step(hands, hands, 0.01f);
            Assert.Less(Vector3.Angle(Quaternion.Euler(0, -15, 0) * Vector3.forward, rig.LookFlat), 0.1f);
        }

        [Test]
        public void TwoHandsTurnTheLandInSteps()
        {
            Moving(ViewLevel.Command);
            hands.LeftHand.SetPinch(true); hands.RightHand.SetPinch(true);
            moving.Step(hands, hands, 0.01f);
            Assert.IsTrue(moving.Pulling);
            int turns = 0; Vector3 look = rig.LookFlat;
            for (int i = 1; i <= 70; i++)       // like a steering wheel to the right, 35 degrees
            {
                float a = i * 0.5f * Mathf.Deg2Rad; Vector3 arm = new Vector3(Mathf.Cos(a), 0, -Mathf.Sin(a)) * 0.2f, mid = new Vector3(0, 1.1f, 0.4f);
                Real(Side.Right, mid + arm); Real(Side.Left, mid - arm);
                moving.Step(hands, hands, 0.01f);
                if (Vector3.Angle(look, rig.LookFlat) > 1) { turns++; look = rig.LookFlat; }
            }
            Assert.AreEqual(1, turns);
            Assert.Less(Vector3.Angle(Quaternion.Euler(0, -30, 0) * Vector3.forward, rig.LookFlat), 0.5f, "the land turns with the hands, so the player turns against them");
        }

        [Test]
        public void SecondPinchWhileCarryingDoesNotPull()
        {
            Moving(ViewLevel.Command);
            hands.RightHand.SetPinch(true);
            for (int i = 0; i < 60; i++) moving.Step(hands, hands, 0.01f);
            // In edit mode the frame number stands still, so PinchDown of the right hand is still true. Take a hand that is only held.
            var held = new FakeHands(); held.RightHand.Source = held.LeftHand.Source = HandSourceKind.TrackedHand;
            held.RightHand.PinchHeld = true; held.RightHand.PinchDown = true; moving.Step(held, held, 0.01f); held.RightHand.PinchDown = false;
            for (int i = 0; i < 60; i++) moving.Step(held, held, 0.01f);
            held.LeftHand.PinchHeld = held.LeftHand.PinchDown = true; moving.Step(held, held, 0.01f);
            Assert.IsFalse(moving.Pulling);
        }

        [Test]
        public void LevelsStepAndKeepTheSpotInView()
        {
            Moving(ViewLevel.Command);
            rig.Head.localRotation = Quaternion.Euler(40, 0, 0);
            float eyes = rig.Head.position.y;
            Vector3 spot = rig.Head.position + rig.Head.forward * (eyes / Mathf.Sin(40 * Mathf.Deg2Rad));
            hands.HeightStep = -1; moving.Step(hands, hands, 0.01f);
            Assert.AreEqual(ViewLevel.Near, rig.Level);
            Vector3 to = spot - rig.Head.position;
            Assert.Less(Vector3.Angle(to, rig.Head.forward), 1, "still looks at the same place");
            hands.HeightStep = -1; moving.Step(hands, hands, 0.01f);
            Assert.AreEqual(ViewLevel.Near, rig.Level, "never down to human scale");
            hands.HeightStep = 1;
            for (int i = 0; i < 5; i++) moving.Step(hands, hands, 0.01f);
            Assert.AreEqual(ViewLevel.Sky, rig.Level);
            Moving(ViewLevel.Human); hands.HeightStep = 1; moving.Step(hands, hands, 0.01f);
            Assert.AreEqual(ViewLevel.Human, rig.Level);
        }

        [Test]
        public void MovingMakesNoMemoryAndIsQuick()
        {
            Moving(ViewLevel.Command);
            var all = new PlayerHands(rig);
            var head = new Pose(new Vector3(0, 1.6f, 0), Quaternion.identity);
            var frame = new HandFrame { Valid = true };
            var tracked = new TrackedHands();
            void Frame()
            {
                foreach (Side side in both)
                {
                    frame.Valid = true;
                    HandPoses.Build(side, HandShape.Rest, new Pose(new Vector3(0.2f, 1, 0.4f), Quaternion.identity), frame.Joints);
                    tracked.Fill(side, frame, head, null, 0.011f);
                    all.StepFrame(side, frame, head, 0.011f);
                }
                all.Shared(0.011f);
                moving.Step(all, all, 0.011f);
                for (int i = 0; i < 26; i++) all.Right.Joint((HandJoint)i);
                rig.Step(0.011f);
            }
            for (int i = 0; i < 50; i++) Frame();
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 1000; i++) Frame();
            double ms = clock.Elapsed.TotalMilliseconds / 1000;
            long bytes = System.GC.GetAllocatedBytesForCurrentThread() - before;
            Debug.Log($"CM HANDS {ms:0.000} ms and {bytes / 1000f} bytes per frame");
            Assert.Less(ms, 0.7);
            Assert.Less(bytes / 1000, 16);
        }
        static readonly Side[] both = { Side.Left, Side.Right };
    }
}
