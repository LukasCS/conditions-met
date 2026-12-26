// Rows of numbers go through the same code as real hands: positions in, speed measured, gesture out.
// The rows are written by hand, not recorded in a headset.
using System;
using CM.Contracts;
using CM.Player;
using NUnit.Framework;
using UnityEngine;

namespace CM.Tests.PlayerTests
{
    /// One hand that moves in straight pieces, at 90 frames per second.
    internal sealed class Row
    {
        const float Dt = 1f / 90;
        public Vector3 At = new Vector3(0.2f, 1.1f, 0.35f);
        public Quaternion Turn = Quaternion.identity;
        public bool Flat, Fist, Pinching;
        public Vector3 Head = new Vector3(0, 1.6f, 0);
        public int Winds, Meteors, Clears;
        public Vector3 WindWay;
        public bool Heal, Sweep, EverHeal, EverSweep, PalmOpen, EverPalmOpen;
        WindGesture wind; MeteorGesture meteor; PalmDownGesture down; PalmUpGesture up; SpeedMeter meter;

        public static Row With(bool flat = false, bool fist = false, bool pinching = false) => new Row { Flat = flat, Fist = fist, Pinching = pinching }.Hold(0.02f);

        /// The palm (not the back of the hand) looks this way.
        public Row Palm(Vector3 way)
        {
            Vector3 fingers = Mathf.Abs(way.normalized.y) > 0.7f ? Vector3.forward : Vector3.up;
            Turn = Quaternion.LookRotation(Vector3.ProjectOnPlane(fingers, way), -way);
            return this;
        }

        public Row Set(bool flat = false, bool fist = false, bool pinching = false) { Flat = flat; Fist = fist; Pinching = pinching; return this; }

        public Row Hold(float seconds) => Go(Vector3.zero, seconds);

        public Row Go(Vector3 speed, float seconds)
        {
            for (int i = 0, n = Mathf.Max(1, Mathf.RoundToInt(seconds / Dt)); i < n; i++) { At += speed * Dt; Frame(); }
            return this;
        }

        public Row Jump(Vector3 by) { At += by; Frame(); return this; }

        void Frame()
        {
            var s = new HandSample { Dt = Dt, Palm = new Pose(At, Turn), Speed = meter.Step(At, Dt), Flat = Flat, Fist = Fist, Pinching = Pinching, Head = Head };
            if (wind.Step(s, out Vector3 way)) { Winds++; WindWay = way; }
            if (meteor.Step(s)) Meteors++;
            down.Step(s);
            if (up.Step(s)) Clears++;
            Heal = down.Heal; Sweep = down.Sweep; PalmOpen = up.Open;
            EverHeal |= Heal; EverSweep |= Sweep; EverPalmOpen |= PalmOpen;
        }
    }

    public class GestureTests
    {
        static readonly Vector3 F = Vector3.forward, D = Vector3.down, U = Vector3.up, R = Vector3.right;

        // --- wind ---

        [TestCase(1.4f), TestCase(2.5f), TestCase(4f)]
        public void WindFiresOnceForAPush(float speed)
        {
            Row r = Row.With(flat: true).Palm(F).Hold(0.3f).Go(F * speed, 0.2f).Hold(0.3f);
            Assert.AreEqual(1, r.Winds);
            Assert.Less(Vector3.Angle(r.WindWay, F), 1);
        }

        [Test]
        public void WindGoesTheWayOfThePush()
        {
            Vector3 way = new Vector3(0.6f, -0.5f, 1).normalized;     // a giant pushes forward and down
            Row r = Row.With(flat: true).Palm(new Vector3(0.3f, -0.2f, 1)).Hold(0.3f).Go(way * 2, 0.2f);
            Assert.AreEqual(1, r.Winds);
            Assert.Less(Vector3.Angle(r.WindWay, way), 2);
        }

        [Test]
        public void WindFiresAgainForASecondPush()
        {
            Row r = Row.With(flat: true).Palm(F).Hold(0.3f).Go(F * 2, 0.2f).Hold(0.1f).Go(-F * 1.5f, 0.27f).Hold(0.3f).Go(F * 2, 0.2f);
            Assert.AreEqual(2, r.Winds);
        }

        [Test]
        public void WindForgivesAShortLossOfTheOpenPalm()
        {
            Row r = Row.With(flat: true).Palm(F).Hold(0.3f).Go(F * 2, 0.03f).Set(flat: false).Go(F * 2, 0.12f);
            Assert.AreEqual(1, r.Winds);
        }

        [Test]
        public void WindDoesNotFire()
        {
            Assert.AreEqual(0, Row.With(flat: true).Palm(F).Hold(0.3f).Go(F * 0.9f, 0.4f).Winds, "too slow");
            Assert.AreEqual(0, Row.With(flat: true).Palm(F).Hold(0.3f).Go(F * 1.6f, 0.045f).Hold(0.3f).Winds, "too short");
            Assert.AreEqual(0, Row.With(flat: true).Palm(F).Hold(0.05f).Go(F * 2, 0.15f).Winds, "palm was not ready");
            Assert.AreEqual(0, Row.With(flat: true).Palm(F).Hold(0.3f).Go(R * 2, 0.3f).Go(-R * 2, 0.3f).Winds, "waving hello");
            Assert.AreEqual(0, Row.With(flat: true).Palm(F).Hold(0.3f).Go(-F * 2, 0.15f).Winds, "pulled back, back of the hand first");
            Assert.AreEqual(0, Row.With(flat: true).Palm(F).Hold(0.3f).Go((F + R * 1.2f) * 1.5f, 0.2f).Winds, "50 degrees beside the palm");
            Assert.AreEqual(0, Row.With(fist: true).Palm(F).Hold(0.3f).Go(F * 2, 0.3f).Winds, "a punch with the fist");
            Assert.AreEqual(0, Row.With(flat: true, pinching: true).Palm(F).Hold(0.3f).Go(F * 2, 0.3f).Winds, "a held unit is moved fast");
            Assert.AreEqual(0, Row.With().Palm(F).Hold(0.3f).Go(F * 2, 0.3f).Winds, "a relaxed hand");
            Assert.AreEqual(0, Row.With(flat: true).Palm(D).Hold(0.3f).Go(D * 2, 0.2f).Winds, "a pat on the ground");
            Assert.AreEqual(0, Row.With(flat: true).Palm(D).Hold(0.3f).Go(R * 1.8f, 0.4f).Winds, "a sweep over units");
            Assert.AreEqual(0, Row.With(flat: true).Palm(F).Hold(0.3f).Jump(F * 0.4f).Hold(0.3f).Winds, "the tracking jumped");
        }

        [Test]
        public void WindDoesNotFireAtTheHeadset()
        {
            Row r = Row.With(flat: true).Palm(F);
            r.Head = r.At + F * 0.02f;
            r.Hold(0.3f).Go(F * 1.2f, 0.07f);
            Assert.AreEqual(0, r.Winds);
        }

        [Test]
        public void ControllerWindNeedsTheButton()
        {
            Assert.AreEqual(1, Swing(true, 2));
            Assert.AreEqual(0, Swing(false, 2), "without the button");
            Assert.AreEqual(0, Swing(true, 0.8f), "too slow");
        }

        static int Swing(bool button, float speed)
        {
            var wind = new WindGesture(); var meter = new SpeedMeter();
            Vector3 at = Vector3.up; int fired = 0;
            for (int i = 0; i < 60; i++)
            {
                if (i >= 20 && i < 45) at += Vector3.forward * speed / 90;
                var s = new HandSample { Dt = 1f / 90, Palm = new Pose(at, Quaternion.identity), Speed = meter.Step(at, 1f / 90), Head = new Vector3(0, 2, 0) };
                if (wind.StepReady(s, button, out _)) fired++;
            }
            return fired;
        }

        // --- meteor ---

        [Test]
        public void MeteorFiresOnceForLiftAndStrike()
        {
            Row r = Row.With(fist: true).Palm(D).Hold(0.2f).Go(U * 0.5f, 0.2f).Go(D * 2, 0.15f).Hold(0.3f);
            Assert.AreEqual(1, r.Meteors);
            Assert.AreEqual(0, r.Winds);
        }

        [Test]
        public void MeteorNeedsANewLift()
        {
            Row r = Row.With(fist: true).Hold(0.2f).Go(U * 0.5f, 0.2f).Go(D * 2, 0.1f).Hold(0.2f).Go(D * 2, 0.1f);
            Assert.AreEqual(1, r.Meteors);
            r.Go(U * 0.5f, 0.3f).Go(D * 2, 0.1f);
            Assert.AreEqual(2, r.Meteors);
        }

        [Test]
        public void MeteorDoesNotFire()
        {
            Assert.AreEqual(0, Row.With(fist: true).Hold(0.2f).Go(D * 2, 0.2f).Meteors, "no lift");
            Assert.AreEqual(0, Row.With(fist: true).Hold(0.2f).Go(U * 0.5f, 0.2f).Go(D * 0.8f, 0.3f).Meteors, "the arm goes down slowly");
            Assert.AreEqual(0, Row.With(flat: true).Palm(D).Hold(0.2f).Go(U * 0.5f, 0.2f).Go(D * 2, 0.2f).Meteors, "open hand");
            Assert.AreEqual(0, Row.With(fist: true).Hold(0.2f).Go(U * 0.5f, 0.2f).Go(F * 2, 0.2f).Meteors, "the land is pulled");
            Assert.AreEqual(0, Row.With().Hold(0.2f).Go(U * 0.5f, 0.2f).Set(fist: true).Go(D * 2, 0.1f).Meteors, "closed only on the way down");
        }

        // --- palm down and palm up ---

        [Test]
        public void StillPalmHealsAndMovingPalmSweeps()
        {
            Row heal = Row.With(flat: true).Palm(D).Hold(0.7f);
            Assert.IsTrue(heal.Heal);
            heal.Go(R * 0.8f, 0.2f);
            Assert.IsFalse(heal.Heal, "moved away");
            Row sweep = Row.With(flat: true).Palm(D).Hold(0.2f).Go(R * 0.6f, 0.3f);
            Assert.IsTrue(sweep.Sweep);
            Assert.IsFalse(sweep.EverHeal);
            Assert.IsFalse(sweep.Set().Hold(0.02f).Sweep, "the hand relaxed");
        }

        [Test]
        public void NoHealAndNoSweep()
        {
            Row relaxed = Row.With().Palm(D).Hold(1).Go(R, 0.5f);
            Assert.IsFalse(relaxed.EverHeal || relaxed.EverSweep, "a relaxed hand");
            Row sideways = Row.With(flat: true).Palm(F).Hold(1).Go(R, 0.5f);
            Assert.IsFalse(sideways.EverHeal || sideways.EverSweep, "the palm looks forward");
            Assert.IsFalse(Row.With(flat: true).Palm(D).Hold(0.4f).EverHeal, "too short");
            Assert.IsFalse(Row.With(flat: true, pinching: true).Palm(D).Hold(1).EverHeal, "something is held");
        }

        [Test]
        public void PalmUpOpensTheBuildingPalmAndClosingClears()
        {
            Row r = Row.With(flat: true).Palm(U).Hold(0.1f);
            Assert.IsFalse(r.PalmOpen, "too early");
            Assert.IsTrue(r.Hold(0.3f).PalmOpen);
            Assert.AreEqual(1, r.Set(fist: true).Hold(0.3f).Clears);
            Assert.IsFalse(r.PalmOpen);

            Assert.AreEqual(0, Row.With(flat: true).Palm(D).Hold(0.4f).Set(fist: true).Hold(0.2f).Clears, "palm down");
            Assert.AreEqual(0, Row.With(fist: true).Palm(U).Hold(0.5f).Clears, "was never open");
            Assert.AreEqual(0, Row.With(flat: true).Palm(U).Hold(0.4f).Set().Hold(0.8f).Set(fist: true).Hold(0.1f).Clears, "closed much later");
            Assert.IsFalse(Row.With(flat: true).Palm(D).Hold(1).EverPalmOpen);
        }

        // --- pinch, fist, sticks, choice of device ---

        [Test]
        public void PinchHasTwoLimits()
        {
            float[] row = { 0.2f, 0.6f, 0.74f, 0.76f, 0.7f, 0.5f, 0.46f, 0.44f, 0.6f, 0.74f, 0.8f };
            bool[] held = { false, false, false, true, true, true, true, false, false, false, true };
            bool now = false;
            for (int i = 0; i < row.Length; i++)
            {
                now = HandMath.Hold(now, row[i], HandTuning.PinchClose, HandTuning.PinchOpen);
                Assert.AreEqual(held[i], now, "frame " + i);
            }
        }

        [Test]
        public void FistIsNotAPinchWithClosedFingers()
        {
            Assert.IsTrue(HandMath.IsFist(false, 0.9f, 0.9f, 0.9f, 0.85f));
            Assert.IsFalse(HandMath.IsFist(false, 0.5f, 0.95f, 0.95f, 0.9f), "pinch with three rolled fingers");
            Assert.IsFalse(HandMath.IsFist(false, 0.05f, 0.95f, 0.95f, 0.9f), "pointing");
            Assert.IsFalse(HandMath.IsFist(false, 0.9f, 0.9f, 0.4f, 0.9f), "one finger open");
            Assert.IsTrue(HandMath.IsFist(true, 0.6f, 0.6f, 0.6f, 0.6f), "a fist stays until it really opens");
            Assert.IsFalse(HandMath.IsFist(true, 0.4f, 0.6f, 0.6f, 0.6f));
        }

        [Test]
        public void StickClicksOnce()
        {
            var stick = new StickClick();
            int clicks = 0;
            foreach (float x in new[] { 0, 0.4f, 0.75f, 1, 1, 0.6f, 0.75f, 0.2f, 0.9f }) clicks += stick.Step(new Vector2(x, 0.1f)).x;
            Assert.AreEqual(2, clicks);
            Assert.AreEqual(new Vector2Int(0, -1), new StickClick().Step(new Vector2(0.3f, -0.9f)));
        }

        [Test]
        public void DevicesChangeWhilePlaying()
        {
            var c = new SourceChoice();
            HandSourceKind Run(bool controller, bool pressed, Vector3 controllerAt, bool hand, Vector3 handAt, float seconds)
            {
                for (float t = 0; t < seconds; t += 0.01f) c.Step(controller, controllerAt, pressed, hand, handAt, 0.01f);
                return c.Now;
            }
            Vector3 desk = new Vector3(0.5f, 0.7f, 0.4f), lap = new Vector3(0, 1, 0.3f);
            Assert.AreEqual(HandSourceKind.Controller, Run(true, false, lap, false, default, 0.05f));
            Assert.AreEqual(HandSourceKind.Controller, Run(true, false, lap, true, lap, 3), "hands made from a held controller");
            Assert.AreEqual(HandSourceKind.TrackedHand, Run(true, false, desk, true, lap, 3), "the controller lies on the desk");
            Assert.AreEqual(HandSourceKind.Controller, Run(true, true, desk, true, desk, 0.5f), "it is used again");
            Assert.AreEqual(HandSourceKind.TrackedHand, Run(false, false, default, true, lap, 0.02f), "the controller is gone");
            Assert.AreEqual(HandSourceKind.None, Run(false, false, default, false, default, 0.02f));
        }
    }
}
