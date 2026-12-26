using CM.Contracts;
using CM.Player;
using NUnit.Framework;
using UnityEngine;

namespace CM.Tests.PlayerTests
{
    public class HandTests
    {
        const float Dt = 1f / 90;
        PlayerRig rig;

        [SetUp] public void Before() { rig = Rigs.Headset(); }
        [TearDown] public void After() { Object.DestroyImmediate(rig.gameObject); }

        static Pose[] Joints(Side side, HandShape shape) { var j = new Pose[26]; HandPoses.Build(side, shape, Pose.identity, j); return j; }
        static Vector3 P(Pose[] j, HandJoint k) => j[(int)k].position;
        static float Curl(HandShape s, int finger) => HandMath.Curl(Joints(Side.Right, s), finger);

        [Test]
        public void ShapesAreWhatTheirNamesSay([Values] Side side)
        {
            Pose[] pinch = Joints(side, HandShape.Pinch), open = Joints(side, HandShape.Open), fist = Joints(side, HandShape.Fist);
            Assert.Greater(HandMath.PinchStrength(P(pinch, HandJoint.ThumbTip), P(pinch, HandJoint.IndexTip)), 0.95f);
            Assert.Less(HandMath.PinchStrength(P(open, HandJoint.ThumbTip), P(open, HandJoint.IndexTip)), 0.05f);
            for (int f = 0; f < 4; f++)
            {
                Assert.Less(HandMath.Curl(open, f), HandTuning.FlatCurl, "open, finger " + f);
                Assert.Greater(HandMath.Curl(fist, f), 0.8f, "fist, finger " + f);
            }
            Assert.IsFalse(HandMath.IsFist(false, HandMath.Curl(pinch, 0), HandMath.Curl(pinch, 1), HandMath.Curl(pinch, 2), HandMath.Curl(pinch, 3)));
            Assert.IsFalse(HandMath.IsFlat(Curl(HandShape.Rest, 0), Curl(HandShape.Rest, 1), Curl(HandShape.Rest, 2), Curl(HandShape.Rest, 3)), "a resting hand is not an open palm");
            Assert.Less(Curl(HandShape.Point, 0), 0.15f);
            Assert.Greater(Curl(HandShape.Point, 1), 0.7f);
            Assert.Less(Vector3.Distance(HandPoses.PinchPoint(side), P(pinch, HandJoint.IndexTip)), 0.01f);
        }

        [Test]
        public void JointsFollowOpenXr()
        {
            // z of a joint points to the next one, y is the back of the hand; the thumb of a right hand is on the left when the palm looks down.
            foreach (var shape in new[] { HandShape.Rest, HandShape.Open, HandShape.Fist, HandShape.Pinch, HandShape.Point })
            {
                Pose[] r = Joints(Side.Right, shape), l = Joints(Side.Left, shape);
                for (int f = 0; f < 4; f++)
                    for (int i = 0; i < 4; i++)
                    {
                        Pose a = r[(int)HandJoint.IndexMetacarpal + f * 5 + i], b = r[(int)HandJoint.IndexMetacarpal + f * 5 + i + 1];
                        Assert.Less(Vector3.Angle(a.rotation * Vector3.forward, b.position - a.position), 1f);
                    }
                for (int i = (int)HandJoint.ThumbMetacarpal; i < (int)HandJoint.ThumbTip; i++)
                    Assert.Less(Vector3.Angle(r[i].rotation * Vector3.forward, r[i + 1].position - r[i].position), 1f, "thumb " + i);
                Assert.Less(P(r, HandJoint.ThumbProximal).x, 0);
                for (int i = 0; i < 26; i++)
                {
                    Assert.Less(Vector3.Distance(Vector3.Scale(r[i].position, new Vector3(-1, 1, 1)), l[i].position), 1e-5f);
                    Vector3 m = r[i].rotation * Vector3.up; m.x = -m.x;
                    Assert.Less(Vector3.Angle(m, l[i].rotation * Vector3.up), 0.1f);
                }
            }
        }

        [Test]
        public void ThumbKeepsItsLength()
        {
            for (float t = 0; t <= 1; t += 0.1f)
            {
                Pose[] j = Joints(Side.Right, HandShape.Mix(HandShape.Rest, HandShape.Pinch, t));
                Assert.AreEqual(0.034f, Vector3.Distance(P(j, HandJoint.ThumbProximal), P(j, HandJoint.ThumbDistal)), 0.0005f);
                Vector3 tip = Vector3.Lerp(HandShape.Rest.ThumbTip, HandShape.Pinch.ThumbTip, t);
                Assert.Less(Vector3.Distance(tip, P(j, HandJoint.ThumbTip)), 0.003f);
            }
        }

        [Test]
        public void ControllerGripBecomesAPalm()
        {
            // OpenXR: with a stick held upright in front of the body, the grip z axis points up through the hand and y points to the player.
            Quaternion upright = Quaternion.LookRotation(Vector3.up, Vector3.back);
            Quaternion right = Controllers.PalmFromGrip(Side.Right, upright), left = Controllers.PalmFromGrip(Side.Left, upright);
            Assert.Less(Vector3.Angle(right * Vector3.forward, Vector3.forward), 0.1f, "fingers point away from the player");
            Assert.Less(Vector3.Angle(left * Vector3.forward, Vector3.forward), 0.1f);
            Assert.Less(Vector3.Angle(right * Vector3.down, Vector3.left), 0.1f, "the palms look at each other");
            Assert.Less(Vector3.Angle(left * Vector3.down, Vector3.right), 0.1f);
            Assert.Less(Vector3.Angle(right * Vector3.left, Vector3.up), 0.1f, "thumbs up");
            Assert.Less(Vector3.Angle(left * Vector3.right, Vector3.up), 0.1f);
        }

        // --- held, let go, lost ---

        static HandFrame Frame(float pinch = 0, bool grip = false, HandSourceKind source = HandSourceKind.Controller, bool valid = true)
        {
            var f = new HandFrame { Valid = valid, Source = source, Pinch = pinch, Grip = grip };
            HandPoses.Build(Side.Right, HandShape.Rest, Pose.identity, f.Joints);
            return f;
        }

        [Test]
        public void DownAndUpLastOneFrame()
        {
            var h = new PlayerHand(Side.Right, rig);
            h.Step(Frame(0), Dt, Vector3.up);
            h.Step(Frame(1), Dt, Vector3.up);
            Assert.IsTrue(h.PinchDown && h.PinchHeld);
            h.Step(Frame(1), Dt, Vector3.up);
            Assert.IsTrue(!h.PinchDown && h.PinchHeld);
            h.Step(Frame(0.3f), Dt, Vector3.up);
            Assert.IsTrue(h.PinchUp && !h.PinchHeld);
            h.Step(Frame(0.3f), Dt, Vector3.up);
            Assert.IsFalse(h.PinchUp);
        }

        [Test]
        public void LostHandKeepsTheUnitForAMomentAndNeverDropsIt()
        {
            var h = new PlayerHand(Side.Right, rig);
            h.Step(Frame(0), Dt, Vector3.up);
            h.Step(Frame(1), Dt, Vector3.up);
            bool up = false;
            for (float t = 0; t < 0.33f; t += Dt) { h.Step(Frame(valid: false), Dt, Vector3.up); up |= h.PinchUp; Assert.IsTrue(h.Tracked && h.PinchHeld); }
            for (int i = 0; i < 5; i++) { h.Step(Frame(valid: false), Dt, Vector3.up); up |= h.PinchUp; }
            Assert.IsFalse(h.Tracked || h.PinchHeld || up);
            h.Step(Frame(1), Dt, Vector3.up);
            Assert.IsTrue(h.Tracked && !h.PinchHeld, "a hand that comes back closed takes nothing");
            h.Step(Frame(0), Dt, Vector3.up);
            h.Step(Frame(1), Dt, Vector3.up);
            Assert.IsTrue(h.PinchDown);
        }

        [Test]
        public void ShortLossChangesNothing()
        {
            var h = new PlayerHand(Side.Right, rig);
            h.Step(Frame(0), Dt, Vector3.up); h.Step(Frame(1), Dt, Vector3.up);
            for (int i = 0; i < 10; i++) h.Step(Frame(valid: false), Dt, Vector3.up);
            h.Step(Frame(1), Dt, Vector3.up);
            Assert.IsTrue(h.PinchHeld && !h.PinchDown);
        }

        [Test]
        public void ChangeOfDeviceLetsNothingFall()
        {
            var h = new PlayerHand(Side.Right, rig);
            h.Step(Frame(0), Dt, Vector3.up); h.Step(Frame(1), Dt, Vector3.up);
            h.Step(Frame(0, source: HandSourceKind.TrackedHand), Dt, Vector3.up);
            Assert.IsFalse(h.PinchHeld || h.PinchUp || h.Tracked);
            h.Step(Frame(0, source: HandSourceKind.TrackedHand), Dt, Vector3.up);
            Assert.AreEqual(HandSourceKind.TrackedHand, h.Source);
        }

        [Test]
        public void GripThenTriggerSweepsAndTriggerAloneHolds()
        {
            var h = new PlayerHand(Side.Right, rig);
            bool pinched = false;
            void Step(float pinch, bool grip) { h.Step(Frame(pinch, grip), Dt, Vector3.up); pinched |= h.PinchDown || h.PinchHeld; }
            Step(0, false); Step(0, true); Step(1, true);
            Assert.IsTrue(h.Sweeping);
            Step(1, false);
            Assert.IsFalse(h.Sweeping);
            Step(1, false); Step(0, false);
            Assert.IsFalse(pinched, "the end of a sweep is no pinch");
            Step(1, false); Step(1, true);
            Assert.IsTrue(h.PinchHeld && !h.Sweeping, "a held unit stays held when the side button is pressed");
        }

        [Test]
        public void SpeedIsRealNotGiant()
        {
            rig.Blink(new Vector3(100, 0, 100), 90, ViewLevel.Command);
            var h = new PlayerHand(Side.Right, rig);
            for (int i = 0; i < 30; i++)
            {
                HandFrame f = Frame();
                f.Palm = new Pose(new Vector3(0, 1, i * Dt * 1.5f), Quaternion.identity);
                h.Step(f, Dt, Vector3.up);
            }
            Assert.AreEqual(1.5f, h.PalmSpeedReal.magnitude, 0.02f);
            Assert.Less(Vector3.Angle(h.PalmSpeedReal, Vector3.right), 1, "turned with the player");
        }

        // --- all together, as real hands ---

        [Test]
        public void RealFingersMakeEveryGesture()
        {
            var hands = new PlayerHands(rig);
            var tracked = new TrackedHands();
            Pose head = new Pose(new Vector3(0, 1.6f, 0), Quaternion.Euler(30, 0, 0));
            HandFrame spare = new HandFrame();
            int winds = 0, meteors = 0; bool pinched = false;
            Vector3 at = new Vector3(0.2f, 1.1f, 0.35f);
            void Run(Side side, HandShape shape, Vector3 palm, Vector3 speed, float seconds)
            {
                Vector3 fingers = Mathf.Abs(palm.y) > 0.7f ? Vector3.forward : Vector3.up;
                for (float t = 0; t < seconds; t += Dt)
                {
                    at += speed * Dt;
                    spare.Valid = true;
                    HandPoses.Build(side, shape, new Pose(at, Quaternion.LookRotation(fingers, -palm)), spare.Joints);
                    tracked.Fill(side, spare, head, null, Dt);
                    hands.StepFrame(side, spare, head, Dt);
                    spare = new HandFrame();
                    hands.Shared(Dt);
                    if (hands.WindThrown(side, out Vector3 way)) { winds++; Assert.Less(Vector3.Angle(way, speed), 5); }
                    if (hands.MeteorStruck(side, out _)) meteors++;
                    pinched |= hands.Right.PinchHeld;
                }
            }
            Run(Side.Right, HandShape.Rest, Vector3.down, Vector3.zero, 0.2f);
            Assert.AreEqual(PowerPose.None, hands.Right.Pose);
            Run(Side.Right, HandShape.Open, Vector3.forward, Vector3.zero, 0.3f);
            Assert.AreEqual(PowerPose.OpenPalm, hands.Right.Pose);
            Run(Side.Right, HandShape.Open, Vector3.forward, Vector3.forward * 2, 0.15f);
            Assert.AreEqual(1, winds);
            Run(Side.Right, HandShape.Fist, Vector3.down, Vector3.zero, 0.2f);
            Assert.AreEqual(PowerPose.Fist, hands.Right.Pose);
            Assert.IsTrue(hands.Right.GripHeld);
            Run(Side.Right, HandShape.Fist, Vector3.down, Vector3.up * 0.6f, 0.2f);
            Run(Side.Right, HandShape.Fist, Vector3.down, Vector3.down * 2, 0.12f);
            Assert.AreEqual(1, meteors);
            Assert.IsFalse(pinched, "a fist is no pinch");
            Run(Side.Right, HandShape.Rest, Vector3.down, Vector3.zero, 0.2f);
            Run(Side.Right, HandShape.Pinch, Vector3.down, Vector3.zero, 0.1f);
            Assert.IsTrue(hands.Right.PinchHeld);
            Assert.IsFalse(hands.Right.GripHeld, "a pinch is no fist");
            Run(Side.Right, HandShape.Open, Vector3.down, Vector3.zero, 0.7f);
            Assert.IsTrue(hands.HealHeld(Side.Right));
            Run(Side.Right, HandShape.Open, Vector3.down, Vector3.left * 0.7f, 0.2f);
            Assert.IsTrue(hands.SweepHeld(Side.Right));
            at = new Vector3(-0.15f, 1.1f, 0.35f);
            Run(Side.Left, HandShape.Open, Vector3.up, Vector3.zero, 0.4f);
            Assert.IsTrue(hands.BuildPalmOpen);
            Assert.IsFalse(hands.SkipHeld);
            Assert.AreEqual(1, winds, "nothing after the push was wind");
            Assert.AreEqual(1, meteors);
        }

        [Test]
        public void BothPalmsUpSkip()
        {
            var hands = new PlayerHands(rig);
            var tracked = new TrackedHands();
            Pose head = new Pose(new Vector3(0, 1.6f, 0), Quaternion.identity);
            float held = 0;
            for (; held < 3 && !hands.SkipHeld; held += Dt)
            {
                foreach (Side side in new[] { Side.Left, Side.Right })
                {
                    var f = new HandFrame { Valid = true };
                    HandPoses.Build(side, HandShape.Open, new Pose(new Vector3(side == Side.Left ? -0.2f : 0.2f, 1.1f, 0.35f), Quaternion.LookRotation(Vector3.forward, Vector3.down)), f.Joints);
                    tracked.Fill(side, f, head, null, Dt);
                    hands.StepFrame(side, f, head, Dt);
                }
                hands.Shared(Dt);
                Assert.IsFalse(hands.BuildPalmOpen, "not while both palms are up");
            }
            Assert.AreEqual(1.5f, held, 0.05f);
        }

        [Test]
        public void RayStaysStillWhileTheFingersClose()
        {
            var head = new Pose(new Vector3(0, 1.6f, 0), Quaternion.Euler(35, 0, 0));
            var palm = new Pose(new Vector3(0.2f, 1.2f, 0.4f), Quaternion.Euler(20, 0, 0));
            var tracked = new TrackedHands();
            Vector3 first = Vector3.zero;
            for (float t = 0; t <= 1; t += 0.05f)
            {
                var f = new HandFrame();
                HandPoses.Build(Side.Right, HandShape.Mix(HandShape.Rest, HandShape.Pinch, t), palm, f.Joints);
                tracked.Fill(Side.Right, f, head, null, Dt);
                if (t == 0) first = f.AimWay;
                Assert.Less(Vector3.Angle(first, f.AimWay), 0.5f);
            }
            Assert.Greater(Vector3.Dot(first, Vector3.forward), 0.7f);
            Assert.Less(first.y, 0.2f);
        }

        [Test]
        public void WristButtonsClickOnce()
        {
            var b = new WristButtons(rig);
            var wrist = new Pose(new Vector3(-0.1f, 1.2f, 0.3f), Quaternion.Euler(0, 40, 0));
            Vector3 up = wrist.position + wrist.rotation * new Vector3(0, 0.03f, -0.045f), down = wrist.position + wrist.rotation * new Vector3(0, 0.03f, -0.085f);
            Assert.AreEqual(0, b.Touch(wrist, up + Vector3.up * 0.1f));
            Assert.AreEqual(1, b.Touch(wrist, up));
            Assert.AreEqual(0, b.Touch(wrist, up));
            Assert.AreEqual(0, b.Touch(wrist, down), "slid over without letting go");
            Assert.AreEqual(0, b.Touch(wrist, up + Vector3.up * 0.1f));
            Assert.AreEqual(-1, b.Touch(wrist, down));
            b.Destroy();
        }
    }
}
