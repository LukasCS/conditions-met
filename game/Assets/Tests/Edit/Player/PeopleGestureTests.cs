// The six gestures of the peoples (DESIGN.md 11.1): cases that must fire and cases that must not.
// Rows of numbers written by hand, not recorded in a headset. The last tests go through controllers, fingers, mouse and script.
using CM.Contracts;
using CM.Player;
using NUnit.Framework;
using UnityEngine;

namespace CM.Tests.PlayerTests
{
    /// One hand that moves in straight pieces over a ground at a height of zero, at 90 frames per second.
    internal sealed class PeopleRow
    {
        const float Dt = 1f / 90;
        public Vector3 At = new Vector3(0.2f, 0.5f, 0.35f), Head = new Vector3(0, 1.6f, 0), Fly;
        public Quaternion Turn = Quaternion.identity;
        public bool Flat, Fist, Pinching, Finger;
        public Vector3 Rub;
        public int Stamps, Pulls, Throws, Meteors, Winds;
        public bool Draws, EverDraws, Sows, EverSows, Banner, EverBanner;
        StampGesture stamp; FingerGesture finger; PullUpGesture pull; ThrowGesture toss; SeedGesture seed; BannerGesture banner;
        MeteorGesture meteor; WindGesture wind; SpeedMeter meter;

        public static PeopleRow With(bool flat = false, bool fist = false, bool pinching = false, bool finger = false) => new PeopleRow().Set(flat, fist, pinching, finger).Hold(0.02f);
        public PeopleRow Set(bool flat = false, bool fist = false, bool pinching = false, bool finger = false) { Flat = flat; Fist = fist; Pinching = pinching; Finger = finger; return this; }
        public PeopleRow From(float height) { At.y = height; meter.Reset(); return this; }
        public PeopleRow Palm(Vector3 way)
        {
            Vector3 fingers = Mathf.Abs(way.normalized.y) > 0.7f ? Vector3.forward : Vector3.up;
            Turn = Quaternion.LookRotation(Vector3.ProjectOnPlane(fingers, way), -way);
            return this;
        }
        public PeopleRow Hold(float seconds) => Go(Vector3.zero, seconds);
        public PeopleRow Go(Vector3 speed, float seconds)
        {
            for (int i = 0, n = Mathf.Max(1, Mathf.RoundToInt(seconds / Dt)); i < n; i++) { At += speed * Dt; Frame(); }
            return this;
        }
        /// Thumb and index finger rub: the offset between the tips goes to and fro.
        public PeopleRow Rubs(float way, float perSecond, float seconds)
        {
            for (int i = 0, n = Mathf.RoundToInt(seconds / Dt); i < n; i++) { Rub = new Vector3(Mathf.Sin(i * Dt * perSecond * Mathf.PI * 2) * way * 0.5f, 0, 0.008f); Frame(); }
            return this;
        }

        void Frame()
        {
            var s = new HandSample { Dt = Dt, Palm = new Pose(At, Turn), Speed = meter.Step(At, Dt), Flat = Flat, Fist = Fist, Pinching = Pinching, Head = Head, Above = At.y };
            bool struck = meteor.Step(s);
            if (struck) Meteors++;
            if (wind.Step(s, out _)) Winds++;
            if (stamp.Step(s, struck)) Stamps++;
            if (pull.Step(s)) Pulls++;
            if (toss.Step(s, Fist || Pinching, out Vector3 v)) { Throws++; Fly = v; }
            Draws = finger.Step(s, Finger); Sows = seed.Step(s, Rub); Banner = banner.Step(s);
            EverDraws |= Draws; EverSows |= Sows; EverBanner |= Banner;
        }
    }

    public class PeopleGestureTests
    {
        static readonly Vector3 F = Vector3.forward, D = Vector3.down, U = Vector3.up, R = Vector3.right;

        // --- stamp (Dorrim) ---

        [Test]
        public void StampFiresOnceWhenTheHandStopsAtTheGround()
        {
            Assert.AreEqual(1, PeopleRow.With(flat: true).Palm(D).Hold(0.2f).Go(D * 1.6f, 0.26f).Hold(0.4f).Stamps, "flat hand");
            Assert.AreEqual(1, PeopleRow.With(fist: true).Palm(D).Hold(0.2f).Go(D * 1.0f, 0.42f).Hold(0.4f).Stamps, "fist");
            PeopleRow twice = PeopleRow.With(flat: true).Palm(D).Hold(0.2f).Go(D * 1.6f, 0.26f).Hold(0.3f).Go(U * 0.7f, 0.5f).Hold(0.1f).Go(D * 1.6f, 0.22f).Hold(0.3f);
            Assert.AreEqual(2, twice.Stamps, "a second blow");
            Assert.AreEqual(0, twice.Meteors + twice.Winds);
        }

        [Test]
        public void StampDoesNotFire()
        {
            Assert.AreEqual(0, PeopleRow.With(flat: true).From(1.2f).Palm(D).Hold(0.2f).Go(D * 1.6f, 0.25f).Hold(0.4f).Stamps, "stopped high in the air");
            Assert.AreEqual(0, PeopleRow.With(flat: true).Palm(D).Hold(0.2f).Go(D * 0.5f, 0.8f).Hold(0.4f).Stamps, "laid down slowly");
            Assert.AreEqual(0, PeopleRow.With().Palm(D).Hold(0.2f).Go(D * 1.6f, 0.26f).Hold(0.4f).Stamps, "a relaxed hand");
            Assert.AreEqual(0, PeopleRow.With(pinching: true).Palm(D).Hold(0.2f).Go(D * 1.6f, 0.26f).Hold(0.4f).Stamps, "a held unit is put down");
            Assert.AreEqual(0, PeopleRow.With(flat: true).From(0.1f).Palm(D).Hold(0.2f).Go(R * 1.6f, 0.3f).Hold(0.4f).Stamps, "a sweep over the ground");
            Assert.AreEqual(0, PeopleRow.With(flat: true).From(0.6f).Palm(D).Hold(0.2f).Go(D * 1.6f, 0.2f).Go(R * 1.4f, 0.3f).Hold(0.3f).Stamps, "went on to the side");
            Assert.AreEqual(0, PeopleRow.With(flat: true).From(0.05f).Hold(0.2f).Go(U * 1.6f, 0.3f).Hold(0.3f).Stamps, "upwards");
        }

        [TestCase(1.3f), TestCase(2f), TestCase(3f)]
        public void AMeteorIsNeverAStamp(float speed)
        {
            PeopleRow r = PeopleRow.With(fist: true).From(0.4f).Palm(D).Hold(0.2f).Go(U * 0.5f, 0.2f).Go(D * speed, 0.45f / speed).Hold(0.4f);
            Assert.AreEqual(1, r.Meteors);
            Assert.AreEqual(0, r.Stamps);
        }

        // --- finger (Dorrim) ---

        [Test]
        public void FingerDrawsNearTheGroundAtOnceAndFarAwayAfterAMoment()
        {
            Assert.IsTrue(PeopleRow.With(finger: true).From(0.05f).Hold(0.2f).Draws);
            Assert.IsFalse(PeopleRow.With(finger: true).From(0.6f).Hold(0.3f).EverDraws, "a short gesture into the distance");
            Assert.IsTrue(PeopleRow.With(finger: true).From(0.6f).Hold(0.6f).Draws);
            PeopleRow flicker = PeopleRow.With(finger: true).From(0.05f).Hold(0.2f).Set().Hold(0.06f);
            Assert.IsTrue(flicker.Draws, "the tracking loses the finger for a moment");
            Assert.IsFalse(flicker.Hold(0.2f).Draws, "the hand opened");
        }

        [Test]
        public void FingerDoesNotDraw()
        {
            Assert.IsFalse(PeopleRow.With().From(0.05f).Hold(1).EverDraws, "a relaxed hand");
            Assert.IsFalse(PeopleRow.With(flat: true).From(0.05f).Hold(1).EverDraws, "a flat hand");
            Assert.IsFalse(PeopleRow.With(pinching: true, finger: true).From(0.05f).Hold(1).EverDraws, "something is held");
            Assert.IsFalse(PeopleRow.With(fist: true).From(0.05f).Hold(1).EverDraws);
            Assert.IsFalse(PeopleRow.With(finger: true).From(0.05f).Hold(0.2f).Set(pinching: true).Hold(0.02f).Draws, "a pinch ends the line at once");
        }

        // --- pull up (Liraen) ---

        [Test]
        public void PullUpFiresOnceForEachClosing()
        {
            PeopleRow r = PeopleRow.With().From(0.1f).Hold(0.1f).Set(fist: true).Hold(0.3f).Go(U * 1.5f, 0.3f).Hold(0.2f);
            Assert.AreEqual(1, r.Pulls);
            Assert.AreEqual(1, r.Go(D * 0.5f, 0.5f).Go(U * 1.5f, 0.3f).Pulls, "still closed");
            Assert.AreEqual(2, r.Set().Hold(0.1f).Set(fist: true).Hold(0.1f).Go(U * 1.5f, 0.2f).Pulls);
        }

        [Test]
        public void PullUpDoesNotFire()
        {
            Assert.AreEqual(0, PeopleRow.With().Hold(0.1f).Set(fist: true).Hold(0.2f).Go(U * 0.5f, 0.5f).Pulls, "the slow lift before a meteor");
            Assert.AreEqual(0, PeopleRow.With().Hold(0.1f).Set(fist: true).Go(R * 0.8f, 0.4f).Go(U * 1.5f, 0.3f).Pulls, "the land was pulled first");
            Assert.AreEqual(0, PeopleRow.With().Hold(0.1f).Set(fist: true).Go((R + U * 0.7f) * 1.4f, 0.4f).Pulls, "sideways");
            Assert.AreEqual(0, PeopleRow.With(flat: true).Hold(0.1f).Go(U * 1.5f, 0.4f).Pulls, "open hand");
            Assert.AreEqual(0, PeopleRow.With(pinching: true).Hold(0.1f).Go(U * 1.5f, 0.4f).Pulls, "a unit is lifted");
            Assert.AreEqual(0, PeopleRow.With().Hold(0.1f).Set(fist: true).Hold(0.2f).Go(U * 1.5f, 0.05f).Hold(0.3f).Pulls, "only a twitch");
            Assert.AreEqual(0, PeopleRow.With().Hold(0.1f).Set(fist: true).Hold(3).Go(U * 1.5f, 0.3f).Pulls, "held for a long time");
        }

        // --- throw (Gorrak) ---

        [Test]
        public void ThrowKeepsTheSpeedOfTheHand()
        {
            Vector3 way = (F + U * 0.5f).normalized * 2.4f;
            PeopleRow r = PeopleRow.With(pinching: true).Hold(0.3f).Go(way, 0.2f).Set().Go(way, 0.05f).Hold(0.3f);
            Assert.AreEqual(1, r.Throws);
            Assert.AreEqual(2.4f, r.Fly.magnitude, 0.1f);
            Assert.Less(Vector3.Angle(r.Fly, way), 3);
            PeopleRow late = PeopleRow.With(fist: true).Hold(0.3f).Go(way, 0.2f).Go(way * 0.2f, 0.05f).Set().Hold(0.3f);
            Assert.AreEqual(1, late.Throws, "fingers open a little late");
            Assert.Greater(late.Fly.magnitude, 1.8f);
        }

        [Test]
        public void ThrowDoesNotFire()
        {
            Assert.AreEqual(0, PeopleRow.With(pinching: true).Hold(0.3f).Go(F * 0.8f, 0.3f).Set().Hold(0.2f).Throws, "too slow");
            Assert.AreEqual(0, PeopleRow.With(pinching: true).Hold(0.3f).Go(F * 2.4f, 0.2f).Hold(0.25f).Set().Hold(0.2f).Throws, "carried fast, then put down");
            Assert.AreEqual(0, PeopleRow.With(pinching: true).Hold(0.3f).Go(D * 1.6f, 0.2f).Set().Hold(0.2f).Throws, "set down with a blow");
            Assert.AreEqual(0, PeopleRow.With().Hold(0.3f).Go(F * 2.4f, 0.2f).Set(pinching: true).Hold(0.02f).Set().Hold(0.2f).Throws, "closed for a moment only");
            Assert.AreEqual(0, PeopleRow.With(flat: true).Hold(0.3f).Go(F * 2.4f, 0.2f).Hold(0.2f).Throws, "nothing in the hand");
        }

        // --- seeds (Liraen) ---

        [Test]
        public void SeedsFallFromAHandfulThatIsTurnedOver()
        {
            PeopleRow r = PeopleRow.With(fist: true).Palm(U).Hold(0.3f);
            Assert.IsFalse(r.Sows, "not yet turned");
            Assert.IsTrue(r.Palm(D).Hold(0.1f).Sows);
            Assert.IsTrue(r.Go(R * 0.5f, 0.6f).Sows, "while it moves over the land");
            Assert.IsFalse(r.Set().Hold(0.02f).Sows, "the hand is empty when it opens");
            Assert.IsFalse(r.Set(fist: true).Hold(0.5f).Sows, "a new handful is needed");
        }

        [Test]
        public void SeedsFallFromRubbingFingers()
        {
            Assert.IsTrue(PeopleRow.With(pinching: true).Palm(D).Rubs(0.016f, 2.5f, 1).Sows);
            Assert.IsFalse(PeopleRow.With(pinching: true).Palm(D).Rubs(0.003f, 6, 1).EverSows, "the tracking trembles");
            Assert.IsFalse(PeopleRow.With(pinching: true).Palm(D).Hold(1).EverSows, "a unit is held");
            Assert.IsFalse(PeopleRow.With().Palm(D).Rubs(0.016f, 2.5f, 1).EverSows, "the fingers do not touch");
            Assert.IsFalse(PeopleRow.With(pinching: true).Palm(D).Rubs(0.016f, 2.5f, 1).Hold(0.6f).Sows, "the rubbing ended");
        }

        [Test]
        public void SeedsDoNotFall()
        {
            Assert.IsFalse(PeopleRow.With(fist: true).Palm(D).Hold(1).Go(R, 0.5f).EverSows, "the land is pulled");
            Assert.IsFalse(PeopleRow.With(flat: true).Palm(U).Hold(0.5f).Palm(D).Hold(0.5f).EverSows, "an open palm turned over: he looked at his wrist");
            Assert.IsFalse(PeopleRow.With(fist: true).Palm(U).Hold(0.05f).Palm(D).Hold(0.5f).EverSows, "too short");
            Assert.IsFalse(PeopleRow.With(fist: true).Palm(U).Hold(0.4f).Palm(F).Hold(0.5f).EverSows, "only half turned");
        }

        // --- banner (Hearthfolk) ---

        [Test]
        public void BannerIsHeldHigh()
        {
            PeopleRow r = PeopleRow.With(fist: true).From(1.65f).Hold(0.6f);
            Assert.IsTrue(r.Banner);
            Assert.IsTrue(r.Go(R * 0.4f, 0.5f).Banner, "it is carried");
            Assert.IsFalse(r.Go(D * 0.8f, 0.6f).Banner, "lowered");
            Assert.IsFalse(PeopleRow.With(fist: true).From(1.65f).Hold(0.6f).Set().Hold(0.02f).Banner, "let go");
        }

        [Test]
        public void BannerDoesNotRise()
        {
            Assert.IsFalse(PeopleRow.With(fist: true).From(1.3f).Hold(1).EverBanner, "at the breast");
            Assert.IsFalse(PeopleRow.With(flat: true).From(1.7f).Hold(1).EverBanner, "an open hand waves");
            Assert.IsFalse(PeopleRow.With(fist: true).From(1.7f).Hold(0.2f).EverBanner, "too short");
            PeopleRow strike = PeopleRow.With(fist: true).From(1.2f).Hold(0.2f).Go(U * 1.2f, 0.4f).Hold(0.1f).Go(D * 2, 0.4f);
            Assert.IsFalse(strike.EverBanner, "a meteor from high above");
            Assert.AreEqual(1, strike.Meteors);
        }
    }

    /// The same through the whole path: joints of real fingers, and the script.
    public class PeopleHandsTests
    {
        const float Dt = 1f / 90;
        PlayerRig rig;
        PlayerHands hands;
        TrackedHands tracked;
        Pose head;
        Vector3 at;
        HandFrame spare;
        int stamps, pulls, throws, meteors, winds;
        Vector3 point, fly;

        [SetUp]
        public void Before()
        {
            rig = Rigs.Headset();
            rig.Blink(new Vector3(100, 3, 100), 0, ViewLevel.Command);
            hands = new PlayerHands(rig);
            tracked = new TrackedHands();
            head = new Pose(new Vector3(0, 1.1f, 0), Quaternion.Euler(30, 0, 0));
            spare = new HandFrame();
            stamps = pulls = throws = meteors = winds = 0;
        }
        [TearDown] public void After() { Object.DestroyImmediate(rig.gameObject); }

        float Ground => (3 - rig.Offset.position.y) / rig.Scale;       // height of the ground in the space of the hands

        void Run(HandShape shape, Vector3 palm, Vector3 speed, float seconds, Vector3? way = null)
        {
            Vector3 fingers = way ?? (Mathf.Abs(palm.y) > 0.7f ? Vector3.forward : Vector3.up);
            for (float t = 0; t < seconds; t += Dt)
            {
                at += speed * Dt;
                spare.Valid = true;
                HandPoses.Build(Side.Right, shape, new Pose(at, Quaternion.LookRotation(fingers, -palm)), spare.Joints);
                tracked.Fill(Side.Right, spare, head, null, Dt);
                HandFrame now = spare; spare = new HandFrame();
                hands.StepFrame(Side.Right, now, head, Dt);
                if (hands.StampDown(Side.Right, out Vector3 p)) { stamps++; point = p; }
                if (hands.PulledUp(Side.Right, out p)) { pulls++; point = p; }
                if (hands.Threw(Side.Right, out p)) { throws++; fly = p; }
                if (hands.MeteorStruck(Side.Right, out _)) meteors++;
                if (hands.WindThrown(Side.Right, out _)) winds++;
            }
        }

        [Test]
        public void RealFingersMakeTheGesturesOfThePeoples()
        {
            Vector3 down = Vector3.down;
            at = new Vector3(0.2f, Ground + 0.55f, 0.35f);
            Run(HandShape.Open, down, Vector3.zero, 0.2f);
            Run(HandShape.Open, down, down * 1.6f, 0.28f);
            Run(HandShape.Open, down, Vector3.zero, 0.2f);
            Assert.AreEqual(1, stamps);
            Assert.AreEqual(3, point.y, 0.01f, "on the ground");
            Assert.AreEqual(100 + 0.2f * 30, point.x, 0.5f);

            at = new Vector3(0.2f, Ground + 0.06f, 0.35f);
            Run(HandShape.Point, down, Vector3.zero, 0.3f);
            Assert.IsTrue(hands.FingerDraws(Side.Right, out Vector3 draw));
            Assert.AreEqual(3, draw.y, 0.01f);
            Run(HandShape.Rest, down, Vector3.zero, 0.3f);
            Assert.IsFalse(hands.FingerDraws(Side.Right, out _));

            Run(HandShape.Fist, down, Vector3.zero, 0.2f);
            float x = hands.Right.Joint(HandJoint.IndexTip).position.x;
            Run(HandShape.Fist, down, Vector3.up * 1.5f, 0.25f);
            Assert.AreEqual(1, pulls);
            Assert.AreEqual(x, point.x, 1f, "where the hand closed");
            Assert.AreEqual(3, point.y, 0.01f);

            Run(HandShape.Rest, down, Vector3.zero, 0.3f);
            throws = 0;
            Run(HandShape.Pinch, down, Vector3.zero, 0.3f);
            Run(HandShape.Pinch, down, new Vector3(0, 0.6f, 2), 0.15f);
            Run(HandShape.Open, down, new Vector3(0, 0.6f, 2), 0.04f);
            Assert.AreEqual(1, throws);
            Assert.AreEqual(2.09f, fly.magnitude, 0.15f);

            at = new Vector3(0.2f, Ground + 0.4f, 0.35f);
            Run(HandShape.Rest, Vector3.up, Vector3.zero, 0.2f);
            Run(HandShape.Fist, Vector3.up, Vector3.zero, 0.3f);
            Assert.IsFalse(hands.SeedFalls(Side.Right, out _));
            Run(HandShape.Fist, down, Vector3.zero, 0.2f);
            Assert.IsTrue(hands.SeedFalls(Side.Right, out Vector3 seed));
            Assert.AreEqual(3, seed.y, 0.01f);

            at = head.position + new Vector3(0.2f, 0.05f, 0.3f);
            Run(HandShape.Fist, Vector3.left, Vector3.zero, 0.7f);
            Assert.IsTrue(hands.BannerHeld(Side.Right, out Vector3 banner));
            Assert.AreEqual(3, banner.y, 0.01f);
            Assert.AreEqual(0, meteors + winds);
        }

        [Test]
        public void AStoryHandMakesNoneOfThem()
        {
            rig.Blink(Vector3.zero, 0, ViewLevel.Human);
            at = new Vector3(0.2f, 0.06f, 0.35f);
            Run(HandShape.Point, Vector3.down, Vector3.zero, 0.8f);
            Assert.IsFalse(hands.FingerDraws(Side.Right, out _));
            at = new Vector3(0.2f, 1.3f, 0.35f);
            Run(HandShape.Fist, Vector3.down, Vector3.zero, 0.8f);
            Assert.IsFalse(hands.BannerHeld(Side.Right, out _));
        }

        [Test]
        public void AFarHandMeansThePlaceItPointsAt()
        {
            hands.Ground = r => { if (r.direction.y > -0.01f) return null; return r.GetPoint((3 - r.origin.y) / r.direction.y); };
            at = new Vector3(0.2f, Ground + 0.25f, 0.35f);
            Run(HandShape.Point, new Vector3(0, -0.9f, -0.44f), Vector3.zero, 0.8f, new Vector3(0, -0.44f, 0.9f));
            Assert.IsTrue(hands.FingerDraws(Side.Right, out Vector3 far));
            Vector3 straight = hands.Right.Joint(HandJoint.IndexTip).position;
            Assert.Greater(new Vector2(far.x - straight.x, far.z - straight.z).magnitude, 8, "farther away than the finger");
            Assert.AreEqual(3, far.y, 0.01f);
            at = new Vector3(0.2f, Ground + 1.2f, 0.35f);
            Run(HandShape.Point, new Vector3(0, -0.5f, 0.86f), Vector3.zero, 0.8f, new Vector3(0, 0.86f, 0.5f));
            Assert.IsFalse(hands.FingerDraws(Side.Right, out _), "a finger that points to the sky draws nothing");
        }

        [Test]
        public void TheScriptMakesEachOfThemForItsTime()
        {
            var script = new ScriptHands();
            script.StartFrames();
            script.RightHand.Stamp(Vector3.one); script.RightHand.PullUp(Vector3.up); script.RightHand.Throw(Vector3.forward);
            Assert.IsFalse(script.StampDown(Side.Right, out _), "not before the next frame");
            script.BeginFrame();
            Assert.IsTrue(script.StampDown(Side.Right, out Vector3 p) && p == Vector3.one);
            Assert.IsTrue(script.PulledUp(Side.Right, out p) && p == Vector3.up);
            Assert.IsTrue(script.Threw(Side.Right, out p) && p == Vector3.forward);
            Assert.IsFalse(script.StampDown(Side.Left, out _));
            script.BeginFrame();
            Assert.IsFalse(script.StampDown(Side.Right, out _) || script.PulledUp(Side.Right, out _) || script.Threw(Side.Right, out _), "one frame only");
            script.LeftHand.Seeds = Vector3.one;
            Assert.IsTrue(script.SeedFalls(Side.Left, out p) && p == Vector3.one);
            script.LeftHand.Seeds = null;
            Assert.IsFalse(script.SeedFalls(Side.Left, out _));
        }
    }
}