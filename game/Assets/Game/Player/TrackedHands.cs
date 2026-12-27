using System.Collections.Generic;
using CM.Contracts;
using UnityEngine;
using UnityEngine.XR.Hands;

namespace CM.Player
{
    /// Real hands through XR Hands.
    internal sealed class TrackedHands
    {
        readonly List<XRHandSubsystem> found = new List<XRHandSubsystem>();
        readonly bool[] fist = new bool[2];
        readonly Vector3[] way = new Vector3[2];
        XRHandSubsystem hands;
        float searchIn;

        /// Fills the frame. False = this hand is not seen.
        public bool Read(Side side, HandFrame f, Pose head, float dt)
        {
            if (!Find(side, dt) || !hands.TryGetHand(side == Side.Left ? Handedness.Left : Handedness.Right, out XRHand hand) || !hand.isTracked) { Forget(side); return false; }
            for (int i = 0; i < 26; i++)
            {
                // HandJoint has the order of XRHandJointID without its first entry, Invalid.
                if (hand.GetJoint((XRHandJointID)(i + 1)).TryGetPose(out Pose p)) f.Joints[i] = p;
                else if (i == (int)HandJoint.Wrist || i == (int)HandJoint.Palm) { Forget(side); return false; }
            }
            bool aimed = hands.TryGetAimState(hand.handedness, out XRHandAimState aim) && (aim.reserved0 & 3) == 3 && aim.TryGetAimPose(out _);
            Pose aimPose = default;
            if (aimed) aim.TryGetAimPose(out aimPose);
            f.Menu = (aim.reserved0 & 256) != 0;                    // XR_HAND_TRACKING_AIM_MENU_PRESSED_BIT_FB
            bool system = (aim.reserved0 & 64) != 0;                // the gesture that belongs to the headset menu
            Fill(side, f, head, aimed ? aimPose : (Pose?)null, dt);
            if (system) f.Pinch = 0;
            return true;
        }

        bool Find(Side side, float dt)
        {
            if (hands != null && hands.running) return true;
            hands = null;
            if (side == Side.Left && (searchIn -= dt) > 0) return false;
            searchIn = 0.5f;
            SubsystemManager.GetSubsystems(found);
            foreach (var h in found) if (h.running) { hands = h; return true; }
            return false;
        }

        void Forget(Side side) { fist[(int)side] = false; way[(int)side] = Vector3.zero; }

        /// Everything that follows from the 26 joints.
        internal void Fill(Side side, HandFrame f, Pose head, Pose? aim, float dt)
        {
            Pose[] j = f.Joints;
            f.Source = HandSourceKind.TrackedHand;
            f.Palm = j[(int)HandJoint.Palm];
            float index = HandMath.Curl(j, 0), middle = HandMath.Curl(j, 1), ring = HandMath.Curl(j, 2), little = HandMath.Curl(j, 3);
            f.Fist = fist[(int)side] = HandMath.IsFist(fist[(int)side], index, middle, ring, little);
            f.Flat = HandMath.IsFlat(index, middle, ring, little);
            f.Finger = !f.Fist && index <= HandTuning.FingerCurl && Mathf.Min(middle, Mathf.Min(ring, little)) >= HandTuning.FingerOthers;
            Vector3 thumbTip = j[(int)HandJoint.ThumbTip].position, indexTip = j[(int)HandJoint.IndexTip].position;
            f.Pinch = f.Fist ? 0 : HandMath.PinchStrength(thumbTip, indexTip);
            f.PinchPoint = (thumbTip + indexTip) * 0.5f;
            f.Grip = f.Primary = f.Secondary = false;
            f.Stick = default;

            Vector3 knuckle = j[(int)HandJoint.IndexProximal].position;
            Vector3 wanted;
            if (aim.HasValue) { f.AimFrom = aim.Value.position; wanted = aim.Value.rotation * Vector3.forward; }
            else { f.AimFrom = knuckle; wanted = AimWay(side, head, j[(int)HandJoint.Wrist].position, knuckle); }
            f.AimWay = way[(int)side] = Steady(way[(int)side], wanted, dt);
        }

        /// The knuckle of the index finger hardly moves in a pinch, the finger itself does. So the ray goes from the shoulder
        /// through the knuckle, and the wrist can turn it a little. Used when the headset gives no aim of its own.
        internal static Vector3 AimWay(Side side, Pose head, Vector3 wrist, Vector3 knuckle)
        {
            Vector3 ahead = Vector3.ProjectOnPlane(head.rotation * Vector3.forward, Vector3.up);
            if (ahead.sqrMagnitude < 0.01f) ahead = Vector3.ProjectOnPlane(head.rotation * Vector3.up, Vector3.up);
            Vector3 right = Vector3.Cross(Vector3.up, ahead.normalized);
            Vector3 shoulder = head.position + Vector3.down * 0.2f + right * (side == Side.Right ? 0.16f : -0.16f);
            return ((knuckle - shoulder).normalized * 0.6f + (knuckle - wrist).normalized * 0.4f).normalized;
        }

        /// Still hands get a calm ray, fast hands a quick one.
        internal static Vector3 Steady(Vector3 before, Vector3 wanted, float dt)
        {
            if (before == Vector3.zero || dt <= 0) return wanted;
            float speed = Vector3.Angle(before, wanted) / dt;       // degrees per second
            float cutoff = 1.5f + 0.12f * speed;
            return Vector3.Slerp(before, wanted, 1 - Mathf.Exp(-dt * 2 * Mathf.PI * cutoff));
        }
    }
}
