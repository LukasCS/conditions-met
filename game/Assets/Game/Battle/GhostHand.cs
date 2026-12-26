// A see-through hand that shows a gesture (tutorial). It makes its 26 joints from a few numbers and is shown by HandView.
using CM.Contracts;
using UnityEngine;

namespace CM.Battle
{
    internal sealed class GhostHand : IHand
    {
        readonly Pose[] joints = new Pose[26];
        readonly HandView view;
        readonly Transform rig;

        public GhostHand(Side side, Transform rig, IArt art)
        {
            Side = side; this.rig = rig;
            view = HandView.Create(rig);
            view.Show(this, art, ArtIds.GhostHand(side));
            Shape(Pose.identity, 0, 0, 0);
            Tracked = false;
        }

        public HandView View => view;
        public Side Side { get; }
        public HandSourceKind Source => HandSourceKind.Script;
        public bool Tracked { get; set; }
        public Pose Palm => joints[(int)HandJoint.Palm];
        public Vector3 PinchPoint => (joints[(int)HandJoint.ThumbTip].position + joints[(int)HandJoint.IndexTip].position) * 0.5f;
        public Ray Aim => new Ray(PinchPoint, Palm.forward);
        public float Pinch => 0;
        public bool PinchHeld => false;
        public bool PinchDown => false;
        public bool PinchUp => false;
        public bool GripHeld => false;
        public bool GripDown => false;
        public bool GripUp => false;
        PowerPose IHand.Pose => PowerPose.None;
        public Vector3 PalmSpeedReal => Vector3.zero;
        public Pose Joint(HandJoint joint) => joints[(int)joint];
        public void Pulse(float strength, float seconds) { }

        // Resting shape of a hand in real metres: wrist at 0, +Z to the finger tips, +Y back of the hand. x is towards the little finger.
        static readonly float[] Across = { -0.024f, -0.004f, 0.015f, 0.032f }, Knuckle = { 0.092f, 0.094f, 0.087f, 0.078f }, Long = { 0.94f, 1.03f, 0.96f, 0.76f },
            Bones = { 0.040f, 0.025f, 0.021f }, ThumbBones = { 0.042f, 0.032f, 0.027f };

        /// wrist = world pose. pinch, fist: 0..1. spread: a little fan of the fingers.
        public void Shape(Pose wrist, float pinch, float fist, float spread)
        {
            float scale = rig.lossyScale.x, thumbSide = Side == Side.Right ? 1 : -1;     // Across is written for a right hand (thumb at -X)
            void Put(HandJoint j, Vector3 p, Quaternion r)
            {
                p.x *= thumbSide;
                if (thumbSide < 0) r = new Quaternion(r.x, -r.y, -r.z, r.w);
                joints[(int)j] = new Pose(wrist.position + wrist.rotation * p * scale, wrist.rotation * r);
            }
            Put(HandJoint.Wrist, Vector3.zero, Quaternion.identity);
            Put(HandJoint.Palm, new Vector3(0.002f, -0.004f, 0.055f), Quaternion.identity);
            for (int f = 0; f < 4; f++)
            {
                float curl = Mathf.Max(fist * 82, f == 0 ? Mathf.Lerp(6, 48, pinch) : Mathf.Lerp(7 + f * 3, 26 + f * 5, pinch));
                float fan = (f - 1.2f) * (3 + 5 * spread) * (1 - fist);
                var p = new Vector3(Across[f] * 0.7f, 0, 0.022f);
                int first = (int)HandJoint.IndexMetacarpal + f * 5;
                Put((HandJoint)first, p, Quaternion.identity);
                p = new Vector3(Across[f], 0.002f, Knuckle[f]);
                Quaternion r = Quaternion.Euler(curl, fan, 0);
                Put((HandJoint)(first + 1), p, r);
                for (int k = 0; k < 3; k++)
                {
                    p += r * Vector3.forward * (Bones[k] * Long[f]);
                    if (k < 2) r *= Quaternion.Euler(curl * (k == 0 ? 1.05f : 0.7f), 0, 0);
                    Put((HandJoint)(first + 2 + k), p, r);
                }
            }
            {
                float close = Mathf.Max(pinch, fist);
                var p = new Vector3(-0.022f, -0.008f, 0.018f);
                Quaternion r = Quaternion.Euler(Mathf.Lerp(12, 30, close), Mathf.Lerp(-48, -26, close), Mathf.Lerp(20, 60, close));
                Put(HandJoint.ThumbMetacarpal, p, r);
                for (int k = 0; k < 3; k++)
                {
                    p += r * Vector3.forward * ThumbBones[k];
                    r = Quaternion.Slerp(r, Quaternion.Euler(Mathf.Lerp(8, 20, close), Mathf.Lerp(-22, 16, close), Mathf.Lerp(20, 60, close)), 0.6f);
                    Put((HandJoint)((int)HandJoint.ThumbProximal + k), p, r);
                }
            }
        }

        /// Puts the hand so that the point between thumb and index finger is there.
        public void PinchAt(Vector3 point, Quaternion turn, float pinch)
        {
            Shape(new Pose(point, turn), pinch, 0, 0);
            Vector3 off = PinchPoint - point;
            Shape(new Pose(point - off, turn), pinch, 0, 0);
        }

        public void PalmAt(Vector3 point, Quaternion turn, float fist, float spread)
        {
            Shape(new Pose(point, turn), 0, fist, spread);
            Vector3 off = Palm.position - point;
            Shape(new Pose(point - off, turn), 0, fist, spread);
        }

        public void Remove() { if (view != null) Things.Remove(view.gameObject); }
    }
}
