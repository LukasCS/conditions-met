using CM.Contracts;
using UnityEngine;

namespace CM.Story
{
    /// A see-through hand that shows a gesture near the player: point at the ground, pinch, draw a line.
    internal sealed class Teacher
    {
        const float Round = 4.2f;
        readonly Services s;
        readonly GhostHand hand;
        readonly HandView view;
        readonly GameObject root;
        float time;

        public Teacher(Services services, Transform parent)
        {
            s = services;
            Side side = s.Settings.LeftHanded ? Side.Left : Side.Right;
            hand = new GhostHand(side);
            root = new GameObject("Ghost hand");
            root.transform.SetParent(parent, false);
            view = HandView.Create(root.transform);
            view.Show(hand, s.Art, ArtIds.GhostHand(side));
        }

        /// Where the ghost hand points at now, 0..1 along the line that it draws, or -1 while it does not draw.
        public float Drawing { get; private set; } = -1;

        /// The hand moves so that its ray goes from a to b on the ground.
        public void DrawLine(Vector3 a, Vector3 b, float deltaTime)
        {
            time = Mathf.Repeat(time + deltaTime, Round);
            float scale = s.Rig.Scale;
            Vector3 eyes = s.Rig.Head.position;
            float along = Look.Smooth(Look.Part(time, 1.1f, 3.1f));
            float pinch = Look.Part(time, 0.7f, 1.0f) - Look.Part(time, 3.2f, 3.5f);
            Drawing = time > 1.0f && time < 3.4f ? along : -1;
            Vector3 target = Vector3.Lerp(a, b, along);
            Vector3 to = Look.Flat((a + b) / 2 - eyes), right = Vector3.Cross(Vector3.up, to);
            float away = s.Settings.LeftHanded ? -0.12f : 0.12f;
            Vector3 at = eyes + (to * 0.60f + right * (away * 0.4f + (along - 0.5f) * 0.20f) - Vector3.up * 0.19f) * scale;
            hand.Set(new Pose(at, Quaternion.LookRotation((target - at).normalized, Vector3.up)), 0.35f, pinch, scale);
            hand.Tracked = time > 0.15f && time < Round - 0.35f;
        }

        public void Show(bool on)
        {
            if (root.activeSelf == on) return;
            root.SetActive(on);
            time = 0; Drawing = -1;
        }

        public void Kill() => Look.Kill(root);
    }
}
