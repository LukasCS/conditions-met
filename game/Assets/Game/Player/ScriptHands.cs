using System.Collections.Generic;
using CM.Contracts;
using UnityEngine;

namespace CM.Player
{
    /// Hands that a script or a play test moves.
    /// Made by HandsFactory in a running game: every change of a button and every one-frame event (Turn, HeightStep, MenuDown,
    /// ClearSelectionDown, ThrowWind, StrikeMeteor) becomes visible at the start of the next frame, for exactly one frame, to all
    /// scripts. So it does not matter when in a frame the test calls. SetPinch(true) and SetPinch(false) in one frame are a full click
    /// over two frames. Without frames (new ScriptHands() in an edit mode test) everything is visible at once.
    public sealed class ScriptHands : IHands, IHandGestures, IPeopleHands
    {
        public readonly ScriptHand LeftHand, RightHand;
        Vector2 turn, nextTurn;
        int heightStep, nextHeightStep;
        bool menuDown, nextMenuDown, clearDown, nextClearDown, frames;

        public ScriptHands() : this(null) { }
        /// space = the tracking space of the rig: the hands stay with the player when he moves.
        public ScriptHands(Transform space) { LeftHand = new ScriptHand(Side.Left, space); RightHand = new ScriptHand(Side.Right, space); }

        public IHand Left => LeftHand;
        public IHand Right => RightHand;
        public Vector2 Turn { get => turn; set { if (frames) nextTurn = value; else turn = value; } }
        public Vector2 Move { get; set; }
        public int HeightStep { get => heightStep; set { if (frames) nextHeightStep = value; else heightStep = value; } }
        public bool MenuDown { get => menuDown; set { if (frames) nextMenuDown = value; else menuDown = value; } }
        public bool SkipHeld { get; set; }
        public bool ClearSelectionDown { get => clearDown; set { if (frames) nextClearDown = value; else clearDown = value; } }
        public bool BuildPalmOpen { get; set; }

        public ScriptHand Hand(Side side) => side == Side.Left ? LeftHand : RightHand;
        public bool WindThrown(Side side, out Vector3 direction) => Hand(side).WindFrame(out direction);
        public bool MeteorStruck(Side side, out Vector3 point) => Hand(side).MeteorFrame(out point);
        public bool HealHeld(Side side) => Hand(side).Heal;
        public bool SweepHeld(Side side) => Hand(side).Sweep;

        public bool StampDown(Side side, out Vector3 point) => Hand(side).Now(ScriptHand.StampEvent, out point);
        public bool PulledUp(Side side, out Vector3 point) => Hand(side).Now(ScriptHand.PullEvent, out point);
        public bool Threw(Side side, out Vector3 velocity) => Hand(side).Now(ScriptHand.ThrowEvent, out velocity);
        public bool FingerDraws(Side side, out Vector3 point) { point = Hand(side).Finger ?? default; return Hand(side).Finger.HasValue; }
        public bool SeedFalls(Side side, out Vector3 point) { point = Hand(side).Seeds ?? default; return Hand(side).Seeds.HasValue; }
        public bool BannerHeld(Side side, out Vector3 point) { point = Hand(side).Banner ?? default; return Hand(side).Banner.HasValue; }

        internal void StartFrames() { frames = LeftHand.Frames = RightHand.Frames = true; }

        internal void BeginFrame()
        {
            turn = nextTurn; nextTurn = default;
            heightStep = nextHeightStep; nextHeightStep = 0;
            menuDown = nextMenuDown; nextMenuDown = false;
            clearDown = nextClearDown; nextClearDown = false;
            LeftHand.BeginFrame();
            RightHand.BeginFrame();
        }
    }

    public sealed class ScriptHand : IHand
    {
        readonly Transform space;
        readonly Pose[] joints = new Pose[26];
        readonly Queue<bool> pinches = new Queue<bool>(), grips = new Queue<bool>();
        internal bool Frames;
        bool pinchChanged, gripChanged, wind, meteor, nextWind, nextMeteor;
        int pinchFrame = -1, gripFrame = -1, windFrame = -1, meteorFrame = -1;
        Vector3 windDirection, meteorPoint, pinchPoint, aimFrom, aimWay = Vector3.forward;
        Pose palm = UnityEngine.Pose.identity;
        Pose built;
        int builtShape = -1;

        internal ScriptHand(Side side, Transform space) { Side = side; this.space = space; Source = HandSourceKind.Script; Tracked = true; }

        public Side Side { get; }
        public HandSourceKind Source { get; set; }
        public bool Tracked { get; set; }
        /// World space. Kept in the space of the player, so the hand travels with him.
        public Pose Palm
        {
            get => space == null ? palm : new Pose(space.TransformPoint(palm.position), space.rotation * palm.rotation);
            set => palm = space == null ? value : new Pose(space.InverseTransformPoint(value.position), Quaternion.Inverse(space.rotation) * value.rotation);
        }
        public Vector3 PinchPoint { get => World(pinchPoint); set => pinchPoint = Local(value); }
        public Ray Aim
        {
            get => new Ray(World(aimFrom), space == null ? aimWay : space.rotation * aimWay);
            set { aimFrom = Local(value.origin); aimWay = space == null ? value.direction : Quaternion.Inverse(space.rotation) * value.direction; }
        }
        Vector3 World(Vector3 p) => space == null ? p : space.TransformPoint(p);
        Vector3 Local(Vector3 p) => space == null ? p : space.InverseTransformPoint(p);

        public float Pinch => PinchHeld ? 1 : 0;
        public bool PinchHeld { get; private set; }
        public bool PinchDown => PinchHeld && PinchNow;
        public bool PinchUp => !PinchHeld && PinchNow;
        public bool GripHeld { get; private set; }
        public bool GripDown => GripHeld && GripNow;
        public bool GripUp => !GripHeld && GripNow;
        bool PinchNow => Frames ? pinchChanged : pinchFrame == Time.frameCount;
        bool GripNow => Frames ? gripChanged : gripFrame == Time.frameCount;
        public PowerPose Pose { get; set; }
        public Vector3 PalmSpeedReal { get; set; }
        public bool Heal { get; set; }
        public bool Sweep { get; set; }
        /// Pulses that the game sent to this hand.
        public int Pulses { get; private set; }

        /// Puts the fingertips on a world point. The ray starts at the hand and goes on through the point, away from `from`.
        public void Place(Vector3 point, Vector3 from)
        {
            Vector3 way = (point - from).normalized;
            float scale = space == null ? 1 : space.lossyScale.x;
            Quaternion turn = Quaternion.LookRotation(way == Vector3.zero ? Vector3.forward : way, Mathf.Abs(way.y) > 0.99f ? Vector3.forward : Vector3.up);
            Palm = new Pose(point - turn * HandPoses.PinchPoint(Side) * scale, turn);
            PinchPoint = point;
            Aim = new Ray(point, way == Vector3.zero ? Vector3.forward : way);
        }

        /// Leaves the hand where it is and points the ray from it at a world point.
        public void PointAt(Vector3 target) { Vector3 from = PinchPoint; Aim = new Ray(from, (target - from).normalized); }

        public void SetPinch(bool held)
        {
            if (Frames) { if (held != Last(pinches, PinchHeld)) pinches.Enqueue(held); return; }
            if (held != PinchHeld) { PinchHeld = held; pinchFrame = Time.frameCount; }
        }

        public void SetGrip(bool held)
        {
            if (Frames) { if (held != Last(grips, GripHeld)) grips.Enqueue(held); return; }
            if (held != GripHeld) { GripHeld = held; gripFrame = Time.frameCount; }
        }

        // The queue always changes between true and false, so its last entry follows from its length.
        static bool Last(Queue<bool> queue, bool now) => queue.Count % 2 == 0 ? now : !now;

        public void ThrowWind(Vector3 direction) { windDirection = direction.normalized; nextWind = true; windFrame = Time.frameCount; }
        public void StrikeMeteor(Vector3 point) { meteorPoint = point; nextMeteor = true; meteorFrame = Time.frameCount; }

        // The gestures of the peoples. One frame: Stamp, PullUp, Throw. While the value is not null: Finger, Seeds, Banner.
        internal const int StampEvent = 0, PullEvent = 1, ThrowEvent = 2;
        readonly Vector3[] eventAt = new Vector3[3];
        readonly bool[] eventNow = new bool[3], eventNext = new bool[3];
        readonly int[] eventFrame = { -1, -1, -1 };
        void Tell(int what, Vector3 value) { eventAt[what] = value; eventNext[what] = true; eventFrame[what] = Time.frameCount; }
        internal bool Now(int what, out Vector3 value) { value = eventAt[what]; return Frames ? eventNow[what] : eventFrame[what] == Time.frameCount; }
        public void Stamp(Vector3 point) => Tell(StampEvent, point);
        public void PullUp(Vector3 point) => Tell(PullEvent, point);
        /// Real metres per second, in the directions of the world. The hand must still let go: SetPinch(false) in the same frame.
        public void Throw(Vector3 velocity) => Tell(ThrowEvent, velocity);
        public Vector3? Finger, Seeds, Banner;

        public bool WindFrame(out Vector3 direction) { direction = windDirection; return Frames ? wind : windFrame == Time.frameCount; }
        public bool MeteorFrame(out Vector3 point) { point = meteorPoint; return Frames ? meteor : meteorFrame == Time.frameCount; }

        internal void BeginFrame()
        {
            pinchChanged = pinches.Count > 0;
            if (pinchChanged) PinchHeld = pinches.Dequeue();
            gripChanged = grips.Count > 0;
            if (gripChanged) GripHeld = grips.Dequeue();
            wind = nextWind; nextWind = false;
            meteor = nextMeteor; nextMeteor = false;
            for (int i = 0; i < 3; i++) { eventNow[i] = eventNext[i]; eventNext[i] = false; }
        }

        public Pose Joint(HandJoint joint)
        {
            int shape = PinchHeld ? 1 : GripHeld || Pose == PowerPose.Fist ? 2 : Pose == PowerPose.OpenPalm || Pose == PowerPose.PalmUp || Sweep || Heal ? 3 : 0;
            if (shape != builtShape || built.position != palm.position || built.rotation != palm.rotation)
            {
                HandPoses.Build(Side, shape == 1 ? HandShape.Pinch : shape == 2 ? HandShape.Fist : shape == 3 ? HandShape.Open : HandShape.Rest, palm, joints);
                built = palm; builtShape = shape;
            }
            Pose p = joints[(int)joint];
            return space == null ? p : new Pose(space.TransformPoint(p.position), space.rotation * p.rotation);
        }

        public void Pulse(float strength, float seconds) { Pulses++; }
    }
}
