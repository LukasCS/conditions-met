// Recognition of gestures. No Unity objects, no clock: every call gets all it needs, so recorded rows of numbers can test it.
// All values are in tracking space: real metres, y = up.
using CM.Contracts;
using UnityEngine;

namespace CM.Player
{
    /// One hand in one frame.
    public struct HandSample
    {
        public float Dt;
        public Pose Palm;               // forward = towards the fingers, up = back of the hand
        public Vector3 Speed;
        public bool Flat, Fist, Pinching;
        public Vector3 Head;
        public float Above;             // height of the palm over the ground of the valley; only filled when a gesture needs it

        public Vector3 PalmNormal => Palm.rotation * Vector3.down;      // the way the palm looks
        public bool PalmUp => Vector3.Angle(PalmNormal, Vector3.up) <= HandTuning.PalmUpAngle;
        public bool PalmDown => Vector3.Angle(PalmNormal, Vector3.down) <= HandTuning.PalmDownAngle;
        public bool NearHead => (Palm.position - Head).sqrMagnitude < HandTuning.NearHead * HandTuning.NearHead;
    }

    public static class HandMath
    {
        /// 1 = the tips touch, 0 = clearly apart.
        public static float PinchStrength(Vector3 thumbTip, Vector3 indexTip) =>
            Mathf.InverseLerp(HandTuning.PinchZeroDistance, HandTuning.PinchFullDistance, Vector3.Distance(thumbTip, indexTip));

        /// How far a finger (0..3 = index to little) is rolled in: 0 = straight, 1 = the tip is at the palm.
        /// The three bends of the finger added up, so the size of the hand does not matter. A relaxed hand has 0.2 to 0.4.
        public static float Curl(Pose[] joints, int finger)
        {
            int first = (int)HandJoint.IndexMetacarpal + finger * 5;
            float bend = 0;
            Vector3 before = joints[first + 1].position - joints[first].position;
            for (int i = 1; i < 4; i++)
            {
                Vector3 bone = joints[first + i + 1].position - joints[first + i].position;
                bend += Vector3.Angle(before, bone);
                before = bone;
            }
            return Mathf.Clamp01(bend / HandTuning.FullCurl);
        }

        /// Closes at one value and opens at a lower one, so a trembling finger does not click twice.
        public static bool Hold(bool held, float value, float close, float open) => held ? value > open : value >= close;

        public static bool IsFist(bool was, float index, float middle, float ring, float little)
        {
            float others = Mathf.Min(middle, Mathf.Min(ring, little));
            return was ? others > HandTuning.FistOpen && index > HandTuning.FistOpen
                       : others >= HandTuning.FistClose && index >= HandTuning.FistIndexCurl;
        }

        public static bool IsFlat(float index, float middle, float ring, float little) =>
            Mathf.Max(Mathf.Max(index, middle), Mathf.Max(ring, little)) <= HandTuning.FlatCurl;
    }

    /// Speed from positions, a little smoothed. A jump of the tracking gives no speed.
    public struct SpeedMeter
    {
        const float Smooth = 0.02f;
        Vector3 last, speed;
        bool has;

        public Vector3 Step(Vector3 position, float dt)
        {
            if (!has || dt <= 0) { has = true; last = position; return speed; }
            Vector3 now = (position - last) / dt;
            last = position;
            if (now.sqrMagnitude > HandTuning.Jump * HandTuning.Jump) speed = Vector3.zero;
            else speed = Vector3.Lerp(speed, now, 1 - Mathf.Exp(-dt / Smooth));
            return speed;
        }

        public void Reset() { has = false; speed = Vector3.zero; }
    }

    /// Open palm for a moment, then a fast push the way the palm looks.
    public struct WindGesture
    {
        float open, sinceOpen, push;
        Vector3 way;
        bool resting;

        /// True once for each push. Direction = the way of the push, unit length.
        public bool Step(in HandSample s, out Vector3 direction)
        {
            if (s.Flat && !s.Pinching && !s.NearHead)
            {
                // The ready time counts only before the push.
                if (s.Speed.magnitude < HandTuning.WindSpeed) open += s.Dt;
                sinceOpen = 0;
            }
            else if ((sinceOpen += s.Dt) > HandTuning.ReadyMemory || s.Fist || s.Pinching) open = 0;
            return Push(s, open >= HandTuning.WindReady, true, out direction);
        }

        /// With a controller: the button makes the hand ready, and there is no palm to check.
        public bool StepReady(in HandSample s, bool ready, out Vector3 direction) => Push(s, ready, false, out direction);

        bool Push(in HandSample s, bool ready, bool palm, out Vector3 direction)
        {
            direction = default;
            float speed = s.Speed.magnitude;
            if (speed < HandTuning.WindRest) resting = true;
            bool good = ready && resting && speed >= HandTuning.WindSpeed && !s.NearHead
                && Mathf.Abs(Mathf.Asin(Mathf.Clamp(s.Speed.y / Mathf.Max(speed, 0.001f), -1, 1))) * Mathf.Rad2Deg <= HandTuning.WindSteepest
                && (!palm || Vector3.Angle(s.PalmNormal, s.Speed) <= HandTuning.WindPalmAngle);
            if (!good) { push = 0; way = Vector3.zero; return false; }
            push += s.Dt;
            way += s.Speed * s.Dt;
            if (push < HandTuning.WindTime) return false;
            direction = way.normalized;
            push = 0; way = Vector3.zero; open = 0; resting = false;
            return true;
        }
    }

    /// Fist, lift a little, strike down.
    public struct MeteorGesture
    {
        float closed, lowest, strike;
        bool lifted;

        public bool Step(in HandSample s)
        {
            float y = s.Palm.position.y;
            if (!s.Fist) { closed = 0; lifted = false; strike = 0; return false; }
            if (closed == 0) lowest = y;
            closed += s.Dt;
            lowest = Mathf.Min(lowest, y);
            if (y - lowest >= HandTuning.MeteorLift) lifted = true;
            bool down = Vector3.Angle(s.Speed, Vector3.down) <= HandTuning.MeteorAngle && s.Speed.magnitude >= HandTuning.MeteorSpeed;
            if (!lifted || closed < HandTuning.MeteorReady || !down || s.NearHead) { strike = 0; return false; }
            strike += s.Dt;
            if (strike < HandTuning.MeteorTime) return false;
            lifted = false; lowest = y; strike = 0;       // the next strike needs a new lift
            return true;
        }
    }

    /// Palm down: still = heal, moving = sweep over units.
    public struct PalmDownGesture
    {
        float flat, still, moved;
        public bool Heal { get; private set; }
        public bool Sweep { get; private set; }

        public void Step(in HandSample s)
        {
            if (!s.Flat || !s.PalmDown || s.Pinching || s.NearHead) { this = default; return; }
            float speed = s.Speed.magnitude;
            flat += s.Dt;
            still = speed <= HandTuning.HealStill ? still + s.Dt : 0;
            if (still >= HandTuning.HealTime) Heal = true;
            else if (Heal && speed > HandTuning.HealMoves) Heal = false;
            if (flat >= HandTuning.SweepTime) moved += new Vector2(s.Speed.x, s.Speed.z).magnitude * s.Dt;
            if (moved >= HandTuning.SweepDistance) Sweep = true;
            if (Heal) { Sweep = false; moved = 0; }
        }
    }

    /// Palm up and open: the building palm. Palm up and then closed: clears the selection.
    public struct PalmUpGesture
    {
        float open, away, closing;
        /// The palm is up, open and looks roughly to the face.
        public bool Open { get; private set; }

        /// True for one frame when the open palm was closed.
        public bool Step(in HandSample s)
        {
            bool up = s.PalmUp && !s.NearHead;
            bool faces = Vector3.Angle(s.PalmNormal, s.Head - s.Palm.position) <= HandTuning.BuildPalmFaceAngle;
            if (up && s.Flat && !s.Pinching) { open += s.Dt; closing = 0; }
            else if (open > 0) closing += s.Dt;
            bool closed = up && s.Fist && open >= HandTuning.ClearReady && closing <= HandTuning.ClearTime;
            if (closed || !up || closing > HandTuning.ClearTime) { open = 0; closing = 0; }

            // The building palm forgives a hand that is not quite flat once it is open.
            bool stays = up && !s.Fist && faces && (Open || s.Flat);
            away = stays ? 0 : away + s.Dt;
            if (!Open) Open = stays && open >= HandTuning.BuildPalmTime;
            else if (s.Fist || away > HandTuning.ReadyMemory) Open = false;
            return closed;
        }
    }

    /// A stick as a button with four sides: one click each time it is pushed out.
    public struct StickClick
    {
        bool outside;

        public Vector2Int Step(Vector2 stick)
        {
            float x = Mathf.Abs(stick.x), y = Mathf.Abs(stick.y), most = Mathf.Max(x, y);
            if (outside) { outside = most > HandTuning.StickOff; return default; }
            if (most < HandTuning.StickOn) return default;
            outside = true;
            return x >= y ? new Vector2Int(stick.x > 0 ? 1 : -1, 0) : new Vector2Int(0, stick.y > 0 ? 1 : -1);
        }
    }

    /// Chooses between controllers and real hands while the game runs.
    public struct SourceChoice
    {
        float better;
        Vector3 resting;
        float restingFor;
        public HandSourceKind Now { get; private set; }

        /// The runtime may report hands made from a held controller, so a controller in use wins.
        /// A controller that lies on the desk loses against a hand that is somewhere else.
        public HandSourceKind Step(bool controller, Vector3 controllerAt, bool controllerPressed, bool hand, Vector3 handAt, float dt)
        {
            if (controller && !controllerPressed && (controllerAt - resting).sqrMagnitude < 0.01f * 0.01f) restingFor += dt;
            else { restingFor = 0; resting = controllerAt; }
            bool onDesk = restingFor > 1.5f && hand && (handAt - controllerAt).sqrMagnitude > 0.2f * 0.2f;
            HandSourceKind wanted = controller && !onDesk ? HandSourceKind.Controller : hand ? HandSourceKind.TrackedHand : HandSourceKind.None;
            // Nothing now: change at once. Both possible: wait a little, so it does not flicker.
            bool stillThere = Now == HandSourceKind.Controller ? controller : Now == HandSourceKind.TrackedHand && hand;
            better = wanted != Now ? better + dt : 0;
            if (wanted != Now && (!stillThere || better >= 0.2f)) { Now = wanted; better = 0; }
            return Now;
        }
    }
}
