using CM.Contracts;
using UnityEngine;

namespace CM.Player
{
    /// What a device says about one hand in this frame. Tracking space: real metres, before the scale of the rig.
    internal sealed class HandFrame
    {
        public bool Valid;
        public HandSourceKind Source;
        public Pose Palm = Pose.identity;
        public readonly Pose[] Joints = new Pose[26];
        public Vector3 PinchPoint, AimFrom, AimWay = Vector3.forward;
        public float Pinch;
        public bool Fist, Flat;             // seen fingers
        public bool Finger;                 // seen fingers: the index finger alone is stretched
        public bool Grip;                   // side button of a controller
        public bool Primary, Secondary;     // X A and Y B
        public bool Menu;
        public Vector2 Stick;
    }

    /// One hand of the player as the game sees it. Turns device frames into held, down and up, and keeps a lost hand for a moment.
    internal sealed class PlayerHand : IHand
    {
        readonly PlayerRig rig;
        SpeedMeter meter;
        enum Use { Free, Pinch, Sweep, Spent }  // what the closed fingers or the trigger are doing. Spent = nothing until let go
        Use use;
        float lost = 99;
        bool arriving = true;
        Vector3 speed;

        public HandFrame Frame = new HandFrame();
        public HandSample Sample;
        public System.Action<float, float> Rumble;

        public PlayerHand(Side side, PlayerRig rig) { Side = side; this.rig = rig; }

        public Side Side { get; }
        public HandSourceKind Source { get; private set; }
        public bool Tracked { get; private set; }
        /// False while an old pose is shown because the tracking has just lost the hand.
        public bool Fresh { get; private set; }
        public float Pinch { get; private set; }
        public bool PinchHeld { get; private set; }
        public bool PinchDown { get; private set; }
        public bool PinchUp { get; private set; }
        public bool GripHeld { get; private set; }
        public bool GripDown { get; private set; }
        public bool GripUp { get; private set; }
        public bool Sweeping { get; private set; }      // grip and then trigger
        public PowerPose Pose { get; set; }

        Transform Space => rig.Offset;
        public Pose Palm => World(Frame.Palm);
        public Vector3 PinchPoint => Space.TransformPoint(Frame.PinchPoint);
        public Ray Aim => new Ray(Space.TransformPoint(Frame.AimFrom), Space.rotation * Frame.AimWay);
        public Vector3 PalmSpeedReal => Space.rotation * speed;
        public Pose Joint(HandJoint joint) => World(Frame.Joints[(int)joint]);
        public void Pulse(float strength, float seconds) { if (Source == HandSourceKind.Controller) Rumble?.Invoke(Mathf.Clamp01(strength), seconds); }
        Pose World(in Pose p) => new Pose(Space.TransformPoint(p.position), Space.rotation * p.rotation);

        /// Gives back the frame that the source fills next.
        public HandFrame Step(HandFrame now, float dt, Vector3 head)
        {
            PinchDown = PinchUp = GripDown = GripUp = false;
            HandFrame free = now;
            Fresh = now.Valid;
            bool changed = now.Valid && Tracked && now.Source != Source;
            if (!now.Valid || changed)
            {
                lost += dt;
                speed = Vector3.zero;
                meter.Reset();
                // Lost for good, or another device: nothing is held any more, and there is NO PinchUp.
                // So the battle can tell a let go (PinchUp) from a loss (PinchHeld false without PinchUp) and puts the unit back.
                if (lost > HandTuning.LostHand || changed)
                {
                    Tracked = PinchHeld = GripHeld = Sweeping = false;
                    Pinch = 0; Pose = PowerPose.None; Source = HandSourceKind.None;
                    lost = 99; use = Use.Free; arriving = true;
                }
            }
            else
            {
                free = Frame;
                Frame = now;
                lost = 0;
                Tracked = true;
                Source = now.Source;
                speed = meter.Step(now.Palm.position, dt);

                bool grip = now.Grip || now.Fist;
                bool closed = HandMath.Hold(use != Use.Free, now.Pinch, HandTuning.PinchClose, HandTuning.PinchOpen);
                if (!closed) use = Use.Free;
                else if (arriving) use = Use.Spent;                             // came into sight already closed
                else if (use == Use.Free) use = now.Grip ? Use.Sweep : Use.Pinch;   // side button first, then trigger: sweep over units
                else if (use == Use.Sweep && !now.Grip) use = Use.Spent;
                arriving = false;

                bool pinch = use == Use.Pinch;
                if (pinch && now.Fist) grip = false;
                Sweeping = use == Use.Sweep;
                PinchDown = pinch && !PinchHeld; PinchUp = !pinch && PinchHeld; PinchHeld = pinch;
                GripDown = grip && !GripHeld; GripUp = !grip && GripHeld; GripHeld = grip;
                Pinch = now.Pinch;
            }
            Sample = new HandSample
            {
                Dt = dt, Palm = Frame.Palm, Speed = speed, Head = head,
                Flat = Fresh && Frame.Flat, Fist = Fresh && GripHeld, Pinching = PinchHeld || Fresh && Frame.Pinch >= HandTuning.PinchClose
            };
            return free;
        }
    }
}
