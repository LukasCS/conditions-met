using CM.Contracts;
using UnityEngine;

namespace CM.Story
{
    /// A hand without a player: shows a gesture. HandView moves the see-through model with it.
    /// The same bones also open the fingers of the hero in S5.
    internal sealed class GhostHand : IHand
    {
        // Side to side from the palm for the right hand (thumb at -X), then the lengths of the three finger bones, real metres.
        static readonly float[] Across = { -0.028f, -0.007f, 0.013f, 0.031f }, KnuckleAhead = { 0.038f, 0.041f, 0.036f, 0.028f };
        static readonly float[,] Bones = { { 0.042f, 0.026f, 0.022f }, { 0.046f, 0.029f, 0.023f }, { 0.042f, 0.027f, 0.022f }, { 0.033f, 0.020f, 0.020f } };

        readonly Pose[] joints = new Pose[26];

        public GhostHand(Side side) { Side = side; Set(UnityEngine.Pose.identity, 0.2f, 0, 1); }

        public Side Side { get; }
        public HandSourceKind Source => HandSourceKind.Script;
        public bool Tracked { get; set; } = true;
        public Pose Palm { get; private set; }
        public Vector3 PinchPoint { get; private set; }
        public Ray Aim => new Ray(Palm.position, Palm.forward);
        public float Pinch { get; private set; }
        public bool PinchHeld => Pinch > 0.6f;
        public bool PinchDown => false;
        public bool PinchUp => false;
        public bool GripHeld => false;
        public bool GripDown => false;
        public bool GripUp => false;
        public PowerPose Pose => PowerPose.None;
        public Vector3 PalmSpeedReal => Vector3.zero;
        public Pose Joint(HandJoint joint) => joints[(int)joint];
        public void Pulse(float strength, float seconds) { }

        /// curl 0 = open, 1 = fist. pinch 0..1 brings thumb and index finger together.
        public void Set(Pose palm, float curl, float pinch, float scale)
        {
            Palm = palm; Pinch = pinch;
            float mirror = Side == Side.Right ? 1 : -1;
            Pose At(Vector3 p, Quaternion q) => new Pose(palm.position + palm.rotation * (p * scale), palm.rotation * q);

            joints[(int)HandJoint.Palm] = palm;
            joints[(int)HandJoint.Wrist] = At(new Vector3(0, 0, -0.085f), Quaternion.identity);
            Vector3 indexTip = Vector3.zero;
            for (int f = 0; f < 4; f++)
            {
                float c = f == 0 ? Mathf.Lerp(curl, 0.5f, pinch) : Mathf.Lerp(curl, Mathf.Max(curl, 0.35f + f * 0.05f), pinch);
                float x = Across[f] * mirror, spread = Across[f] * mirror * 180 * (1 - c) * 0.9f;
                int j = (int)HandJoint.IndexMetacarpal + f * 5;
                joints[j] = At(new Vector3(x * 0.7f, 0, -0.045f), Quaternion.identity);
                Vector3 p = new Vector3(x, 0, KnuckleAhead[f]);
                float bend = 0;
                for (int b = 0; b < 3; b++)
                {
                    bend += c * (b == 0 ? 72 : b == 1 ? 92 : 55);
                    Quaternion q = Quaternion.Euler(0, spread, 0) * Quaternion.Euler(bend, 0, 0);
                    joints[j + 1 + b] = At(p, q);
                    p += q * Vector3.forward * Bones[f, b];
                    if (b == 2) joints[j + 4] = At(p, q);
                }
                if (f == 0) indexTip = p;
            }
            // The thumb: beside the hand when open, over the fingers in a fist, at the index finger in a pinch.
            Vector3 root = new Vector3(-0.020f * mirror, -0.010f, -0.055f), middle = new Vector3(-0.040f * mirror, -0.020f, -0.022f);
            Vector3 open = new Vector3(-0.078f * mirror, -0.030f, 0.032f), fist = new Vector3(0.002f * mirror, -0.058f, 0.030f);
            Vector3 tip = Vector3.Lerp(Vector3.Lerp(open, fist, curl), indexTip + new Vector3(0, -0.008f, -0.006f), pinch);
            Vector3 bow = new Vector3(-0.012f * mirror, 0, 0) * Mathf.Max(pinch, curl);
            Vector3 second = Vector3.Lerp(middle, tip, 0.45f) + bow, third = Vector3.Lerp(middle, tip, 0.75f) + bow * 0.7f;
            Quaternion Along(Vector3 a, Vector3 b) => Quaternion.LookRotation(b - a, new Vector3(-0.6f * mirror, 0.8f, 0));
            joints[(int)HandJoint.ThumbMetacarpal] = At(root, Along(root, middle));
            joints[(int)HandJoint.ThumbProximal] = At(middle, Along(middle, second));
            joints[(int)HandJoint.ThumbDistal] = At(second, Along(second, third));
            joints[(int)HandJoint.ThumbTip] = At(tip, Along(third, tip));
            PinchPoint = palm.position + palm.rotation * ((indexTip + tip) * 0.5f * scale);
        }

        /// Palm pose that brings the pinch point to a place, for the hand direction q.
        public static Pose PalmForPinch(Vector3 point, Quaternion q, Side side, float scale)
        {
            var probe = new GhostHand(side);
            probe.Set(new Pose(Vector3.zero, q), 0.2f, 1, scale);
            return new Pose(point - probe.PinchPoint, q);
        }
    }
}
