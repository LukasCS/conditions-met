// A hand made of numbers: 26 joints for controllers, mouse and script, where no camera sees real fingers.
using CM.Contracts;
using UnityEngine;

namespace CM.Player
{
    /// How far the fingers are bent, and where the tip of the thumb is. Two shapes can be mixed.
    public struct HandShape
    {
        /// Degrees at knuckle, middle and end joint. Index, middle, ring, little finger.
        public Vector3 Index, Middle, Ring, Little;
        /// Tip of the thumb in the space of the palm of a right hand, real metres, and the way its nail looks.
        public Vector3 ThumbTip, ThumbNail;
        /// Degrees between the fingers.
        public float Spread;

        public static readonly HandShape Rest = new HandShape
        {
            Index = new Vector3(18, 24, 12), Middle = new Vector3(24, 30, 15), Ring = new Vector3(28, 34, 17), Little = new Vector3(30, 36, 18),
            ThumbTip = new Vector3(-0.062f, -0.030f, 0.036f), ThumbNail = new Vector3(-0.75f, 0.45f, 0), Spread = 3
        };
        public static readonly HandShape Open = new HandShape
        {
            Index = new Vector3(2, 3, 2), Middle = new Vector3(1, 3, 2), Ring = new Vector3(2, 3, 2), Little = new Vector3(3, 4, 2),
            ThumbTip = new Vector3(-0.088f, -0.010f, 0.026f), ThumbNail = new Vector3(-0.5f, 0.85f, 0), Spread = 7
        };
        public static readonly HandShape Point = new HandShape
        {
            Index = new Vector3(3, 5, 3), Middle = new Vector3(68, 86, 48), Ring = new Vector3(72, 90, 50), Little = new Vector3(74, 90, 50),
            ThumbTip = new Vector3(-0.024f, -0.045f, 0.040f), ThumbNail = new Vector3(-0.5f, -0.85f, 0), Spread = 0
        };
        public static readonly HandShape Fist = new HandShape
        {
            Index = new Vector3(76, 98, 56), Middle = new Vector3(80, 98, 58), Ring = new Vector3(82, 98, 58), Little = new Vector3(82, 96, 58),
            ThumbTip = new Vector3(-0.004f, -0.052f, 0.036f), ThumbNail = new Vector3(-0.25f, -0.95f, 0), Spread = 0
        };
        public static readonly HandShape Pinch = MakePinch();

        static HandShape MakePinch()
        {
            var s = new HandShape
            {
                Index = new Vector3(46, 52, 22), Middle = new Vector3(40, 44, 20), Ring = new Vector3(34, 38, 18), Little = new Vector3(28, 34, 16),
                ThumbNail = new Vector3(-0.55f, -0.8f, 0), Spread = 4
            };
            // The pads of thumb and index finger touch: the thumb tip lies on the inner side of the index tip.
            var joints = new Pose[26];
            HandPoses.Fingers(s, joints);
            Pose tip = joints[(int)HandJoint.IndexTip];
            s.ThumbTip = tip.position + tip.rotation * new Vector3(-0.003f, -0.011f, -0.002f);
            return s;
        }

        public static HandShape Mix(in HandShape a, in HandShape b, float t)
        {
            t = Mathf.Clamp01(t);
            return new HandShape
            {
                Index = Vector3.Lerp(a.Index, b.Index, t), Middle = Vector3.Lerp(a.Middle, b.Middle, t),
                Ring = Vector3.Lerp(a.Ring, b.Ring, t), Little = Vector3.Lerp(a.Little, b.Little, t),
                ThumbTip = Vector3.Lerp(a.ThumbTip, b.ThumbTip, t), ThumbNail = Vector3.Lerp(a.ThumbNail, b.ThumbNail, t),
                Spread = Mathf.Lerp(a.Spread, b.Spread, t)
            };
        }
    }

    public static class HandPoses
    {
        // A right hand of an adult in the space of its palm: x = away from the thumb, y = back of the hand, z = towards the fingers.
        static readonly Vector3 Wrist = new Vector3(0.002f, -0.002f, -0.066f);
        static readonly Vector3 ThumbRoot = new Vector3(-0.024f, -0.012f, -0.046f);
        static readonly Vector3 ThumbBones = new Vector3(0.046f, 0.034f, 0.028f);
        static readonly Vector3[] Roots = { new Vector3(-0.018f, 0.001f, -0.034f), new Vector3(-0.003f, 0.002f, -0.036f), new Vector3(0.011f, 0.001f, -0.036f), new Vector3(0.024f, -0.002f, -0.034f) };
        static readonly Vector3[] Knuckles = { new Vector3(-0.026f, 0.003f, 0.032f), new Vector3(-0.003f, 0.006f, 0.036f), new Vector3(0.018f, 0.003f, 0.029f), new Vector3(0.036f, -0.002f, 0.018f) };
        static readonly Vector3[] Bones = { new Vector3(0.043f, 0.025f, 0.023f), new Vector3(0.047f, 0.029f, 0.024f), new Vector3(0.043f, 0.027f, 0.024f), new Vector3(0.034f, 0.020f, 0.022f) };
        static Vector3? rightPinchPoint;      // found at the first use: HandShape and HandPoses need each other
        static Vector3 RightPinchPoint => rightPinchPoint ??= FindPinchPoint();

        /// Where thumb and index finger meet, in the space of the palm. It does not move while the trigger is pulled.
        public static Vector3 PinchPoint(Side side) => side == Side.Right ? RightPinchPoint : Mirror(RightPinchPoint);

        static Vector3 FindPinchPoint()
        {
            var joints = new Pose[26];
            Build(Side.Right, HandShape.Pinch, Pose.identity, joints);
            return (joints[(int)HandJoint.IndexTip].position + joints[(int)HandJoint.ThumbTip].position) * 0.5f;
        }

        /// Fills all 26 joints for this palm. No memory is made.
        public static void Build(Side side, in HandShape shape, Pose palm, Pose[] joints)
        {
            joints[(int)HandJoint.Wrist] = new Pose(Wrist, Quaternion.identity);
            joints[(int)HandJoint.Palm] = Pose.identity;
            Fingers(shape, joints);
            Thumb(shape, joints);
            for (int i = 0; i < joints.Length; i++)
            {
                Pose p = joints[i];
                if (side == Side.Left) p = new Pose(Mirror(p.position), new Quaternion(p.rotation.x, -p.rotation.y, -p.rotation.z, p.rotation.w));
                joints[i] = new Pose(palm.position + palm.rotation * p.position, palm.rotation * p.rotation);
            }
        }

        static Vector3 Mirror(Vector3 v) => new Vector3(-v.x, v.y, v.z);

        internal static void Fingers(in HandShape shape, Pose[] joints)
        {
            for (int f = 0; f < 4; f++)
            {
                Vector3 bend = f == 0 ? shape.Index : f == 1 ? shape.Middle : f == 2 ? shape.Ring : shape.Little;
                int first = (int)HandJoint.IndexMetacarpal + f * 5;
                joints[first] = new Pose(Roots[f], Quaternion.LookRotation(Knuckles[f] - Roots[f], Vector3.up));
                Quaternion turn = Quaternion.AngleAxis((f - 1) * shape.Spread, Vector3.up) * Quaternion.AngleAxis(bend.x, Vector3.right);
                Vector3 at = Knuckles[f];
                joints[first + 1] = new Pose(at, turn);
                at += turn * Vector3.forward * Bones[f].x;
                turn *= Quaternion.AngleAxis(bend.y, Vector3.right);
                joints[first + 2] = new Pose(at, turn);
                at += turn * Vector3.forward * Bones[f].y;
                turn *= Quaternion.AngleAxis(bend.z, Vector3.right);
                joints[first + 3] = new Pose(at, turn);
                joints[first + 4] = new Pose(at + turn * Vector3.forward * Bones[f].z, turn);
            }
        }

        // Three bones from the root of the thumb to its tip: both joints bend by the same share until the length fits.
        static void Thumb(in HandShape shape, Pose[] joints)
        {
            Vector3 way = shape.ThumbTip - ThumbRoot;
            float wanted = way.magnitude, low = 0, high = 100;
            for (int i = 0; i < 14; i++)
            {
                float half = (low + high) * 0.5f;
                if (Chain(half).magnitude > wanted) low = half; else high = half;
            }
            float bend = (low + high) * 0.5f;
            Vector3 chain = Chain(bend);
            // The chain bends in its own y-z plane, away from the nail.
            Quaternion straight = Quaternion.LookRotation(chain, Vector3.up);
            Vector3 nail = Vector3.ProjectOnPlane(shape.ThumbNail, way);
            if (nail.sqrMagnitude < 1e-6f) nail = Vector3.up;
            Quaternion turn = Quaternion.LookRotation(way, nail) * Quaternion.Inverse(straight);
            Vector3 at = ThumbRoot;
            joints[(int)HandJoint.ThumbMetacarpal] = new Pose(at, turn);
            at += turn * Vector3.forward * ThumbBones.x;
            turn *= Quaternion.AngleAxis(bend * 0.6f, Vector3.right);
            joints[(int)HandJoint.ThumbProximal] = new Pose(at, turn);
            at += turn * Vector3.forward * ThumbBones.y;
            turn *= Quaternion.AngleAxis(bend, Vector3.right);
            joints[(int)HandJoint.ThumbDistal] = new Pose(at, turn);
            joints[(int)HandJoint.ThumbTip] = new Pose(at + turn * Vector3.forward * ThumbBones.z, turn);
        }

        static Vector3 Chain(float bend)
        {
            Quaternion a = Quaternion.AngleAxis(bend * 0.6f, Vector3.right), b = a * Quaternion.AngleAxis(bend, Vector3.right);
            return Vector3.forward * ThumbBones.x + a * Vector3.forward * ThumbBones.y + b * Vector3.forward * ThumbBones.z;
        }
    }
}
