using CM.Contracts;
using CM.Player;
using NUnit.Framework;
using UnityEngine;

namespace CM.Tests.PlayerTests
{
    public class FlatTests
    {
        const float Dt = 0.01f;
        PlayerRig rig;
        PlayerHands hands;
        GameSettings settings;
        GameObject extra;

        [SetUp]
        public void Before()
        {
            settings = new GameSettings();
            rig = (PlayerRig)RigFactory.Create(HandMode.Flat, settings);
            hands = (PlayerHands)HandsFactory.Create(HandMode.Flat, rig);
        }
        [TearDown] public void After() { Object.DestroyImmediate(rig.gameObject); if (extra != null) Object.DestroyImmediate(extra); }

        FlatInput At(float x, float y) => new FlatInput { Present = true, Mouse = new Vector2(rig.Camera.pixelWidth * x, rig.Camera.pixelHeight * y) };
        void Step(FlatInput i, int frames = 1) { for (int n = 0; n < frames; n++) hands.StepMouseAndMove(i, Dt); }

        [Test]
        public void FlatRigSeesTheValleyFromAbove()
        {
            Assert.IsTrue(rig.IsFlat);
            rig.Blink(new Vector3(100, 0, 100), 90, ViewLevel.Command);
            Assert.AreEqual(33, rig.Head.position.y, 0.01f);
            Assert.AreEqual(38, Vector3.Angle(rig.Head.forward, Vector3.right), 0.1f);
            settings.Seated = true;
            rig.Blink(Vector3.zero, 0, ViewLevel.Human);
            Assert.AreEqual(1.18f, rig.Head.position.y, 0.01f);
        }

        [Test]
        public void HandLiesOnTheGroundUnderTheMouse()
        {
            rig.Blink(new Vector3(100, 2, 100), 0, ViewLevel.Command);
            Step(At(0.6f, 0.4f), 3);
            Vector3 p = hands.Right.PinchPoint;
            Assert.AreEqual(2, p.y, 0.05f);
            Assert.Less(Vector3.Distance(rig.Camera.WorldToViewportPoint(p), new Vector3(0.6f, 0.4f, rig.Camera.WorldToViewportPoint(p).z)), 0.01f);
            Assert.Less(Vector3.Angle(hands.Right.Aim.direction, p - rig.Head.position), 0.5f);
            hands.Ground = r => new Vector3(1, 2, 3);
            Step(At(0.5f, 0.5f));
            Assert.Less(Vector3.Distance(hands.Right.PinchPoint, new Vector3(1, 2, 3)), 0.01f);
        }

        [Test]
        public void ButtonsAndKeys()
        {
            rig.Blink(new Vector3(100, 0, 100), 0, ViewLevel.Command);
            FlatInput i = At(0.5f, 0.5f);
            Step(i);
            i.Left = true; Step(i);
            Assert.IsTrue(hands.Right.PinchDown);
            i.Left = false; Step(i);
            Assert.IsTrue(hands.Right.PinchUp);
            i.Shift = i.Left = true; Step(i);
            Assert.IsTrue(hands.SweepHeld(Side.Right));
            Assert.IsFalse(hands.Right.PinchHeld);
            i = At(0.5f, 0.5f); i.TabDown = true; Step(i);
            Assert.IsTrue(hands.BuildPalmOpen);
            Assert.AreEqual(PowerPose.PalmUp, hands.Left.Pose);
            Step(At(0.5f, 0.5f)); Assert.IsTrue(hands.BuildPalmOpen);
            i = At(0.5f, 0.5f); i.EscapeDown = true; Step(i);
            Assert.IsTrue(hands.ClearSelectionDown && !hands.BuildPalmOpen);
            i = At(0.5f, 0.5f); i.Skip = true; Step(i, 100); Assert.IsFalse(hands.SkipHeld); Step(i, 60); Assert.IsTrue(hands.SkipHeld);
        }

        [Test]
        public void KeysForWhatEachPeopleDoes()
        {
            rig.Blink(new Vector3(100, 0, 100), 0, ViewLevel.Command);
            FlatInput i = At(0.5f, 0.4f);
            Step(i, 3);
            Assert.IsFalse(hands.StampDown(Side.Right, out _) || hands.FingerDraws(Side.Right, out _));
            i.ActDown = true; Step(i);
            Assert.IsTrue(hands.StampDown(Side.Right, out Vector3 p) && hands.PulledUp(Side.Right, out _));
            Assert.AreEqual(0, p.y, 0.05f);
            i.ActDown = false; i.Works = true; Step(i);
            Assert.IsFalse(hands.StampDown(Side.Right, out _));
            Assert.IsTrue(hands.FingerDraws(Side.Right, out _) && hands.SeedFalls(Side.Right, out _) && hands.BannerHeld(Side.Right, out _));
            i.Works = false; i.Left = true; Step(i, 5);
            Assert.IsFalse(hands.FingerDraws(Side.Right, out _));
            i.ActDown = true; Step(i);
            Assert.IsTrue(hands.Threw(Side.Right, out Vector3 fly));
            Assert.IsFalse(hands.StampDown(Side.Right, out _));
            Assert.Greater(fly.y, 0);
            Assert.Greater(new Vector2(fly.x, fly.z).magnitude, 1);
        }

        [Test]
        public void PowersWithTheRightButton()
        {
            rig.Blink(new Vector3(100, 0, 100), 0, ViewLevel.Command);
            FlatInput i = At(0.5f, 0.5f);
            Step(i);
            Vector3 start = hands.Right.PinchPoint;
            i.Right = true; Step(i);
            Assert.IsFalse(hands.WindThrown(Side.Right, out _));
            i = At(0.7f, 0.5f); i.Right = true; Step(i, 3);
            Assert.Less(Vector3.Distance(start, hands.Right.PinchPoint), 0.1f, "the wind starts where the button went down");
            i.Right = false; Step(i);
            Assert.IsTrue(hands.WindThrown(Side.Right, out Vector3 way));
            Assert.Less(Vector3.Angle(way, Vector3.right), 5);
            Step(i);
            Assert.IsFalse(hands.WindThrown(Side.Right, out _), "one frame");

            i = At(0.5f, 0.5f); i.PowerDown = 2; Step(i);
            i.PowerDown = 0; i.Right = true; Step(i);
            Assert.IsTrue(hands.HealHeld(Side.Right));
            i.Right = false; Step(i);
            Assert.IsFalse(hands.HealHeld(Side.Right) || hands.WindThrown(Side.Right, out _));
            i.PowerDown = 3; Step(i); i.PowerDown = 0; i.Right = true; Step(i);
            Assert.IsTrue(hands.MeteorStruck(Side.Right, out _));
            Step(i);
            Assert.IsFalse(hands.MeteorStruck(Side.Right, out _));
        }

        [Test]
        public void KeysAndMouseMoveTheLand()
        {
            rig.Blink(new Vector3(100, 0, 100), 0, ViewLevel.Command);
            FlatInput i = At(0.5f, 0.5f); i.Keys = new Vector2(0, 1); Step(i, 100);
            Assert.AreEqual(124, rig.Head.position.z, 0.5f);
            i = At(0.5f, 0.5f); i.Middle = true; Step(i);
            Vector3 ground = hands.Right.PinchPoint;
            i = At(0.6f, 0.3f); i.Middle = true; Step(i, 3);
            Assert.Less(Vector3.Distance(ground, hands.Right.PinchPoint), 0.5f, "the ground stays under the mouse");
            i = At(0.5f, 0.5f); i.Wheel = 1; Step(i);
            Assert.AreEqual(ViewLevel.Near, rig.Level);
            i.Wheel = -1; Step(i, 2);
            Assert.AreEqual(ViewLevel.Sky, rig.Level);
            Step(At(0.5f, 0.5f));
            i = At(0.5f, 0.5f); i.TurnDown = 1; Step(i);
            Assert.Less(Vector3.Angle(rig.LookFlat, Quaternion.Euler(0, 30, 0) * Vector3.forward), 0.1f);
        }

        [Test]
        public void InTheRoomTheHandTouchesWhatIsUnderTheMouse()
        {
            rig.Blink(Vector3.zero, 0, ViewLevel.Human);
            extra = new GameObject("Room");
            GameObject shell = GameObject.CreatePrimitive(PrimitiveType.Cube); shell.transform.SetParent(extra.transform); shell.transform.localScale = Vector3.one * 5;
            GameObject photo = GameObject.CreatePrimitive(PrimitiveType.Cube); photo.transform.SetParent(extra.transform);
            photo.transform.position = new Vector3(0, 1.68f, 1.2f); photo.transform.localScale = new Vector3(0.2f, 0.2f, 0.02f); photo.transform.rotation = Quaternion.Euler(0, 20, 0);
            Step(At(0.5f, 0.5f));
            Assert.Less(Vector3.Distance(hands.Right.PinchPoint, new Vector3(0, 1.68f, 1.19f)), 0.02f);
            FlatInput i = At(0.5f, 0.5f); i.Right = true; i.Delta = new Vector2(400, 0); Step(i);
            Assert.Less(Vector3.Angle(rig.LookFlat, Quaternion.Euler(0, 48, 0) * Vector3.forward), 0.5f, "looks around");
            Assert.AreEqual(0.6f, Vector3.Distance(rig.Head.position, hands.Right.PinchPoint), 0.01f, "nothing there: at arm's length");
        }

        [Test]
        public void MainHandCanBeTheLeft()
        {
            settings.LeftHanded = true;
            rig.Blink(new Vector3(100, 0, 100), 0, ViewLevel.Command);
            FlatInput i = At(0.5f, 0.5f); Step(i); i.Left = true; Step(i);
            Assert.IsTrue(hands.Left.PinchHeld);
            Assert.IsFalse(hands.Right.PinchHeld);
        }

        // --- the script hands of play tests ---

        [Test]
        public void ScriptEventsAreSeenForExactlyOneFrame()
        {
            var s = (ScriptHands)HandsFactory.Create(HandMode.Script, rig);
            s.StartFrames();
            s.RightHand.SetPinch(true); s.RightHand.SetPinch(false);
            s.RightHand.ThrowWind(Vector3.forward); s.HeightStep = 1; s.MenuDown = true;
            Assert.IsFalse(s.Right.PinchDown || s.WindThrown(Side.Right, out _) || s.MenuDown, "not in the middle of a frame");
            s.BeginFrame();
            Assert.IsTrue(s.Right.PinchDown && s.WindThrown(Side.Right, out _) && s.HeightStep == 1 && s.MenuDown);
            s.BeginFrame();
            Assert.IsTrue(s.Right.PinchUp);
            Assert.IsFalse(s.WindThrown(Side.Right, out _) || s.HeightStep == 1 || s.MenuDown);
            s.BeginFrame();
            Assert.IsFalse(s.Right.PinchUp || s.Right.PinchHeld);
            var free = new ScriptHands();
            free.RightHand.SetPinch(true);
            Assert.IsTrue(free.Right.PinchDown, "without frames at once");
        }

        [Test]
        public void ScriptHandTravelsWithThePlayer()
        {
            var s = (ScriptHands)HandsFactory.Create(HandMode.Script, rig);
            rig.Blink(new Vector3(100, 0, 100), 0, ViewLevel.Command);
            s.RightHand.Place(new Vector3(100, 5, 120), rig.Head.position);
            Assert.Less(Vector3.Distance(s.Right.PinchPoint, new Vector3(100, 5, 120)), 0.01f);
            Pose thumb = s.Right.Joint(HandJoint.ThumbTip);
            Assert.Less(Vector3.Distance(thumb.position, s.Right.PinchPoint), 0.12f * 30);
            rig.Blink(new Vector3(110, 0, 100), 0, ViewLevel.Command);
            Assert.Less(Vector3.Distance(s.Right.PinchPoint, new Vector3(110, 5, 120)), 0.01f);
        }
    }
}
