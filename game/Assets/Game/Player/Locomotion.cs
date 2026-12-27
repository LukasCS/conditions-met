using CM.Contracts;
using UnityEngine;

namespace CM.Player
{
    /// Moving over the land as a giant: pull, snap turn, view level (DESIGN.md 4.2, 5.1, 13).
    /// At human scale only the snap turn works; the story moves the player with Blink. InputLocked stops all of it.
    internal sealed class Locomotion
    {
        const float LookDistance = 1.3f;                // real metres on the ground, the middle of the fight
        readonly PlayerRig rig;
        readonly Vector3[] last = new Vector3[2];
        readonly float[] pinchedAt = { -9, -9 };
        bool wasLeft, wasRight;
        float angle, vignette, time;

        /// Which hands pull the land now. For tests and for the sound.
        public bool Pulling { get; private set; }

        public Locomotion(PlayerRig rig) { this.rig = rig; }

        public void Step(IHands hands, IHandGestures gestures, float dt)
        {
            time += dt;
            bool free = !rig.InputLocked && !rig.Blinking;
            if (free && hands.Turn.x != 0) Turn(hands.Turn.x > 0 ? 1 : -1, rig.Head.position);
            if (free && hands.HeightStep != 0) ChangeLevel(hands.HeightStep);
            Pull(hands, gestures, dt, free && !rig.Blinking && rig.Level != ViewLevel.Human && !gestures.BuildPalmOpen);
        }

        void Turn(int way, Vector3 around) => rig.SnapTurn(way * Mathf.Max(1, rig.Settings.SnapDegrees), around);

        void ChangeLevel(int step)
        {
            if (rig.Level == ViewLevel.Human) return;
            var level = (ViewLevel)Mathf.Clamp((int)rig.Level + step, (int)ViewLevel.Near, (int)ViewLevel.Sky);
            if (level == rig.Level) return;

            // The place the player looks at stays in front of him, at the same angle below his eyes.
            Vector3 head = rig.Head.position, look = rig.Head.forward, ahead = rig.LookFlat;
            float eyes = head.y - rig.GroundHeight;
            float far = look.y < -0.05f ? new Vector2(look.x, look.z).magnitude / -look.y * eyes : 99999;
            far = Mathf.Clamp(far, 0.4f * rig.Scale, 1.8f * rig.Scale);
            Vector3 spot = head + ahead * far;
            float back = far / Mathf.Max(eyes, 0.01f) * PlayerRig.EyeHeight(level);
            Vector3 stand = spot - ahead * Mathf.Min(back, LookDistance * 1.4f * PlayerRig.ScaleOf(level));
            stand.y = rig.GroundHeight;
            rig.Blink(stand, Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg, level);
        }

        void Pull(IHands hands, IHandGestures gestures, float dt, bool allowed)
        {
            IHand l = hands.Left, r = hands.Right;
            if (l.PinchDown) pinchedAt[0] = time;
            if (r.PinchDown) pinchedAt[1] = time;
            // Two pinches at the same moment pull. A second pinch while the first hand holds a unit does not.
            bool both = l.Tracked && r.Tracked && l.PinchHeld && r.PinchHeld && Bare(l) && Bare(r)
                && Mathf.Abs(pinchedAt[0] - pinchedAt[1]) <= HandTuning.BothHandsTogether;
            bool left = allowed && l.Tracked && (both || Grips(l, gestures)), right = allowed && r.Tracked && (both || Grips(r, gestures));
            Vector3 lp = Real(l, both), rp = Real(r, both);
            Pulling = left || right;

            float speed = 0;
            if (Pulling && left == wasLeft && right == wasRight)
            {
                Vector3 by = left && right ? (lp - last[0] + rp - last[1]) * 0.5f : left ? lp - last[0] : rp - last[1];
                float up = Mathf.Abs(by.y);
                by.y = 0;
                // A blow with the fist (meteor) is no pull.
                bool blow = dt > 0 && up / dt > 0.8f && up > by.magnitude;
                if (!blow && dt > 0 && by.magnitude < HandTuning.PullJump)
                {
                    speed = by.magnitude / dt;
                    rig.Move(-(rig.Offset.rotation * by) * rig.Scale);
                }
                if (left && right)
                {
                    float now = Angle(lp, rp), turned = Mathf.DeltaAngle(angle, now), snap = Mathf.Max(1, rig.Settings.SnapDegrees);
                    if (Mathf.Abs(turned) >= snap)
                    {
                        // The land follows the hands, so the player turns the other way.
                        Turn(turned > 0 ? -1 : 1, rig.Offset.TransformPoint((lp + rp) * 0.5f));
                        angle += Mathf.Sign(turned) * snap;
                    }
                }
            }
            else if (left && right) angle = Angle(lp, rp);
            last[0] = lp; last[1] = rp; wasLeft = left; wasRight = right;

            float wanted = Mathf.InverseLerp(HandTuning.VignetteSpeed, HandTuning.VignetteFullSpeed, speed) * HandTuning.VignetteAmount;
            if (speed > HandTuning.VignetteSpeed) wanted = Mathf.Max(wanted, HandTuning.VignetteAmount * 0.5f);
            vignette = Mathf.MoveTowards(vignette, wanted, dt * HandTuning.VignetteAmount / (wanted > vignette ? 0.08f : 0.35f));
            if (vignette < 0.001f) vignette = 0;
            rig.SetPullVignette(vignette);
        }

        static bool Bare(IHand h) => h.Source == HandSourceKind.TrackedHand || h.Source == HandSourceKind.Script;
        /// A closed hand pulls the land, except when it sows or holds the banner high.
        static bool Grips(IHand h, IHandGestures g) => h.GripHeld && !h.PinchHeld && !g.SweepHeld(h.Side)
            && !(g is IPeopleHands p && (p.SeedFalls(h.Side, out _) || p.BannerHeld(h.Side, out _)));
        Vector3 Real(IHand h, bool pinch) => rig.Offset.InverseTransformPoint(pinch ? h.PinchPoint : h.Palm.position);
        static float Angle(Vector3 l, Vector3 r) => Mathf.Atan2(r.x - l.x, r.z - l.z) * Mathf.Rad2Deg;
    }
}
