// What the hands of each people do (DESIGN.md 11.1): stamp, draw with a finger, pull up, throw, sow, hold a banner.
// Same rules as Gestures.cs: no Unity objects, no clock, tracking space (real metres, y = up). All numbers: HandTuning.cs.
using CM.Contracts;
using UnityEngine;

namespace CM.Player
{
    /// Dorrim. The fist or the flat hand comes down quickly and stops at the ground.
    /// The fist that strikes as fast as a meteor is a meteor (MeteorGesture) and no stamp.
    public struct StampGesture
    {
        float ready, fall, after;
        bool spoiled;
        /// The hand is on its way down: now the height over the ground is needed.
        public bool Falling => fall > 0;

        public bool Step(in HandSample s, bool struck)
        {
            float speed = s.Speed.magnitude;
            if (!s.Fist && !s.Flat || s.Pinching || s.NearHead) { this = default; return false; }
            if (struck) spoiled = true;
            bool down = speed >= HandTuning.StampSpeed && Vector3.Angle(s.Speed, Vector3.down) <= HandTuning.StampAngle;
            if (down)
            {
                if (ready >= HandTuning.StampReady || fall > 0) fall += s.Dt;
                after = 0;
                return false;
            }
            if (fall <= 0)
            {
                ready += s.Dt;
                if (speed < HandTuning.StampStop) spoiled = false;
                return false;
            }
            after += s.Dt;
            bool stopped = speed <= HandTuning.StampStop;
            if (!stopped && after <= HandTuning.StampBrake) return false;
            bool good = stopped && !spoiled && fall >= HandTuning.StampTime && s.Above <= HandTuning.StampNear;
            this = default;
            return good;
        }
    }

    /// Dorrim. The index finger alone is stretched. Near the ground it draws at once; far away it draws where it points, after a moment,
    /// so that a player who only shows something to a friend digs no tunnel.
    public struct FingerGesture
    {
        float held, away;
        public bool On { get; private set; }

        public bool Step(in HandSample s, bool finger)
        {
            if (finger && !s.Pinching && !s.Fist && !s.NearHead)
            {
                held += s.Dt; away = 0;
                if (held >= (s.Above <= HandTuning.FingerNear ? HandTuning.FingerTime : HandTuning.FingerFarTime)) On = true;
            }
            else if ((away += s.Dt) > HandTuning.FingerMemory || s.Pinching || s.Fist) { On = false; held = 0; }
            return On;
        }
    }

    /// Liraen. The hand closes around a tree and goes up sharply. Pulling the land, or lifting the fist slowly for a meteor, is no pull.
    public struct PullUpGesture
    {
        float closed, up;
        bool done;
        Vector3 from;
        /// Where the hand closed.
        public Vector3 From => from;
        /// True for the frame in which the hand closed.
        public bool Began { get; private set; }

        public bool Step(in HandSample s)
        {
            Began = false;
            if (!s.Fist) { closed = up = 0; done = false; return false; }
            if (closed == 0) { from = s.Palm.position; Began = true; }
            closed += s.Dt;
            if (done) return false;
            Vector3 way = s.Palm.position - from;
            if (new Vector2(way.x, way.z).magnitude > HandTuning.PullAside || closed > HandTuning.PullWithin || s.NearHead) { done = true; return false; }
            bool sharp = s.Speed.magnitude >= HandTuning.PullSpeed && Vector3.Angle(s.Speed, Vector3.up) <= HandTuning.PullAngle;
            up = sharp ? up + s.Dt : 0;
            if (up < HandTuning.PullTime || way.y < HandTuning.PullRise) return false;
            done = true;
            return true;
        }
    }

    /// Gorrak. The closed hand opens while it moves quickly. The fastest moment shortly before the opening counts, because fingers open late.
    public struct ThrowGesture
    {
        float closed, old;
        Vector3 best;

        public bool Step(in HandSample s, bool holds, out Vector3 velocity)
        {
            velocity = default;
            float speed = s.Speed.magnitude;
            if (speed >= best.magnitude) { best = s.Speed; old = 0; }
            else if ((old += s.Dt) > HandTuning.ThrowMemory) { best = s.Speed; old = 0; }
            if (holds) { closed += s.Dt; return false; }
            bool good = closed >= HandTuning.ThrowHeld && best.magnitude >= HandTuning.ThrowSpeed && !s.NearHead && Vector3.Angle(best, Vector3.down) > HandTuning.ThrowDown;
            closed = 0;
            if (good) velocity = best;
            return good;
        }
    }

    /// Liraen. Two ways to let seeds fall: a closed hand with the palm up (a handful) is turned over, or thumb and index finger rub each other.
    public struct SeedGesture
    {
        float full, rubbed;
        bool pouring;
        int strokes;
        Vector3 anchor;
        /// The handful is turned over. The hand then does not pull the land.
        public bool Pouring => pouring;
        public bool Rubbing => strokes >= HandTuning.RubStrokes;

        /// rub = from the tip of the index finger to the tip of the thumb, in the space of the palm; null = unknown (controller).
        public bool Step(in HandSample s, Vector3? rub)
        {
            if (!s.Fist || s.NearHead) { full = 0; pouring = false; }
            else if (s.PalmUp) { full += s.Dt; pouring = false; }
            else if (full >= HandTuning.SeedFull && Vector3.Angle(s.PalmNormal, Vector3.down) <= HandTuning.SeedOver) pouring = true;
            else if (pouring && Vector3.Angle(s.PalmNormal, Vector3.down) > HandTuning.SeedOver + 15) { pouring = false; full = 0; }

            if (!rub.HasValue || !s.Pinching || s.Fist) strokes = 0;
            else
            {
                if (strokes == 0 && rubbed == 0) anchor = rub.Value;
                rubbed += s.Dt;
                if ((rub.Value - anchor).magnitude >= HandTuning.RubStroke) { anchor = rub.Value; strokes++; rubbed = 0.0001f; }
                else if (rubbed > HandTuning.RubPause) { strokes = 0; rubbed = 0; }
            }
            if (strokes == 0 && (!rub.HasValue || !s.Pinching)) rubbed = 0;
            return pouring || Rubbing;
        }
    }

    /// Hearthfolk. The closed hand is held as high as the eyes or higher, like the pole of a banner.
    public struct BannerGesture
    {
        float high, low;
        public bool On { get; private set; }

        public bool Step(in HandSample s)
        {
            float over = s.Palm.position.y - s.Head.y;
            if (!s.Fist || s.Pinching) { this = default; return false; }
            high = over >= HandTuning.BannerOver && s.Speed.magnitude <= HandTuning.BannerSpeed ? high + s.Dt : On ? high : 0;
            if (high >= HandTuning.BannerTime) On = true;
            low = over < HandTuning.BannerUnder ? low + s.Dt : 0;
            if (low > HandTuning.ReadyMemory) { On = false; high = 0; }
            return On;
        }
    }
}