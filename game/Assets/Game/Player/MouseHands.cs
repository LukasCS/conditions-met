using System;
using System.Collections.Generic;
using CM.Contracts;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CM.Player
{
    /// Keyboard and mouse of one frame. A test fills it by hand.
    internal struct FlatInput
    {
        public bool Present;                    // false = no mouse: the hand stays in the middle of the picture
        public Vector2 Mouse, Delta;            // pixels
        public bool Left, Right, Middle, Shift, Skip;
        public float Wheel;
        public Vector2 Keys;                    // W A S D
        public int TurnDown;                    // Q = -1, E = 1
        public int PowerDown;                   // 1 wind, 2 heal, 3 meteor
        public bool TabDown, EscapeDown, MenuDown;
        public bool ActDown, Works;             // F and G: what the own people does with the hands

        public static FlatInput Read()
        {
            var f = new FlatInput();
            Mouse m = UnityEngine.InputSystem.Mouse.current;
            if (m != null)
            {
                f.Present = true;
                f.Mouse = m.position.ReadValue(); f.Delta = m.delta.ReadValue();
                f.Left = m.leftButton.isPressed; f.Right = m.rightButton.isPressed; f.Middle = m.middleButton.isPressed;
                f.Wheel = m.scroll.ReadValue().y;
            }
            Keyboard k = Keyboard.current;
            if (k != null)
            {
                f.Keys = new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
                f.TurnDown = (k.eKey.wasPressedThisFrame ? 1 : 0) - (k.qKey.wasPressedThisFrame ? 1 : 0);
                f.PowerDown = k.digit1Key.wasPressedThisFrame ? 1 : k.digit2Key.wasPressedThisFrame ? 2 : k.digit3Key.wasPressedThisFrame ? 3 : 0;
                f.TabDown = k.tabKey.wasPressedThisFrame; f.EscapeDown = k.escapeKey.wasPressedThisFrame; f.MenuDown = k.mKey.wasPressedThisFrame;
                f.ActDown = k.fKey.wasPressedThisFrame; f.Works = k.gKey.isPressed;
                f.Shift = k.shiftKey.isPressed; f.Skip = k.spaceKey.isPressed;
            }
            return f;
        }
    }

    /// Flat mode for developers (DESIGN.md 16): the main hand follows the mouse, the other hand rests at the edge of the picture.
    internal sealed class MouseHands
    {
        const float Ahead = 0.6f, Reach = 3f, GroundReach = 60f;        // real metres
        const float WalkSpeed = 0.8f;                                   // real metres per second over the land
        readonly PlayerRig rig;
        readonly List<MeshRenderer> things = new List<MeshRenderer>();
        float thingsIn;
        int power = 1;
        bool wasRight, dragging;
        Vector3 pressedAt, dragGround;
        HandShape shape = HandShape.Rest;

        public Func<Ray, Vector3?> Ground;
        public bool Threw, Struck, Heal, Sweep, BuildPalm;
        public Vector3 ThrowWay;                // world space
        public bool Act, Works, Tossed;         // what the own people does: F stamps, pulls up or throws, G draws, sows or holds the banner
        public Vector3 At, TossWay;             // the ground under the mouse; how fast the held thing flies
        Vector3 before, drift;
        public PowerPose Pose;

        public MouseHands(PlayerRig rig) { this.rig = rig; }

        public void Step(in FlatInput input, float dt, Side main, HandFrame hand, HandFrame off)
        {
            Threw = Struck = Heal = Sweep = false;
            Pose = PowerPose.None;
            bool giant = rig.Level != ViewLevel.Human;
            if (input.PowerDown != 0) power = input.PowerDown;
            if (input.TabDown) BuildPalm = giant && !BuildPalm;
            if (input.EscapeDown || !giant) BuildPalm = false;
            if (!giant && input.Right) rig.Look(input.Delta.x * 0.12f, -input.Delta.y * 0.12f);
            Vector2 at = input.Present ? input.Mouse : new Vector2(rig.Camera.pixelWidth, rig.Camera.pixelHeight) * 0.5f;
            if (giant) MoveLand(input, at, dt);

            Ray ray = Through(at);
            Vector3 point = ray.GetPoint(Ahead * rig.Scale);
            bool near = false;
            if (giant) { if (Hit(ray, out Vector3 g)) point = g; }
            else if (Thing(ray, dt, out float far)) { point = ray.GetPoint(far); near = true; }

            if (giant) Powers(input, ray, ref point);
            else wasRight = false;
            Sweep = giant && input.Shift && input.Left;
            At = point;
            drift = Vector3.Lerp(drift, point - before, 1 - Mathf.Exp(-dt / 0.15f)); before = point;
            Works = giant && input.Works && !input.Left;
            Tossed = giant && input.ActDown && input.Left;
            Act = giant && input.ActDown && !input.Left;
            Vector3 fly = new Vector3(drift.x, 0, drift.z);
            if (Tossed) TossWay = (fly.magnitude > 0.004f * rig.Scale ? fly.normalized : rig.LookFlat) * 2.6f + Vector3.up * 1.2f;

            hand.Valid = true;
            hand.Source = HandSourceKind.Mouse;
            hand.Pinch = input.Left && !Sweep ? 1 : 0;
            hand.Fist = hand.Flat = hand.Grip = false;
            // A held unit hangs a little above the ground, so it can be seen.
            if (giant && hand.Pinch > 0) point += Vector3.up * (0.08f * rig.Scale);

            HandShape wanted = Pose == PowerPose.OpenPalm || Sweep ? HandShape.Open : Pose == PowerPose.Fist || dragging ? HandShape.Fist
                : hand.Pinch > 0 ? HandShape.Pinch : near ? HandShape.Point : HandShape.Rest;
            shape = HandShape.Mix(shape, wanted, 1 - Mathf.Exp(-dt / 0.04f));

            Transform space = rig.Offset;
            Quaternion toSpace = Quaternion.Inverse(space.rotation);
            Vector3 way = toSpace * ray.direction;
            Vector3 flat = new Vector3(way.x, 0, way.z).normalized;
            if (flat == Vector3.zero) flat = toSpace * rig.LookFlat;
            // The hand comes from the player's side and from below the ray, so it does not cover the point.
            Quaternion turn = Quaternion.LookRotation(flat, Vector3.up) * Quaternion.Euler(5, main == Side.Right ? -18 : 18, main == Side.Right ? -10 : 10);
            hand.PinchPoint = space.InverseTransformPoint(point);
            hand.Palm = new Pose(hand.PinchPoint - turn * HandPoses.PinchPoint(main), turn);
            HandPoses.Build(main, shape, hand.Palm, hand.Joints);
            hand.AimFrom = space.InverseTransformPoint(ray.origin);
            hand.AimWay = way;

            RestingHand(main == Side.Right ? Side.Left : Side.Right, giant, off);
        }

        void RestingHand(Side side, bool giant, HandFrame off)
        {
            // Giant: palm up at the lower edge, so the wrist can be read and small buildings stand on the palm.
            float out1 = side == Side.Left ? -1 : 1;
            Vector3 place = giant ? new Vector3(0.30f * out1, BuildPalm ? -0.12f : -0.20f, 0.50f) : new Vector3(0.24f * out1, -0.34f, 0.40f);
            Quaternion head = rig.Head.localRotation;
            Quaternion ahead = Quaternion.Euler(0, head.eulerAngles.y, 0);
            Quaternion turn = ahead * Quaternion.Euler(0, -30 * out1, 0) * (giant ? Quaternion.Euler(-35, 0, 0) * Quaternion.Euler(0, 0, 180) : Quaternion.Euler(20, 0, 0));
            off.Valid = true;
            off.Source = HandSourceKind.Mouse;
            off.Pinch = 0;
            off.Fist = off.Flat = off.Grip = false;
            off.Palm = new Pose(rig.Head.localPosition + head * place, turn);
            HandPoses.Build(side, BuildPalm ? HandShape.Open : HandShape.Rest, off.Palm, off.Joints);
            off.PinchPoint = off.Palm.position + turn * HandPoses.PinchPoint(side);
            off.AimFrom = off.Palm.position;
            off.AimWay = turn * Vector3.forward;
        }

        void Powers(in FlatInput input, Ray ray, ref Vector3 point)
        {
            bool down = input.Right && !wasRight, up = !input.Right && wasRight;
            wasRight = input.Right;
            if (power == 2) { Heal = input.Right; if (Heal) Pose = PowerPose.OpenPalm; return; }
            if (power == 3) { Struck = down; if (input.Right) Pose = PowerPose.Fist; return; }
            if (down) pressedAt = point;
            if (!input.Right && !up) return;
            // Wind: the hand stays where the button went down, the mouse shows the way.
            Pose = PowerPose.OpenPalm;
            Vector3 way = point - pressedAt;
            way.y = 0;
            point = pressedAt;
            if (!up) return;
            Threw = true;
            ThrowWay = way.magnitude > 0.03f * rig.Scale ? way.normalized : rig.LookFlat;
        }

        void MoveLand(in FlatInput input, Vector2 at, float dt)
        {
            bool free = !rig.InputLocked && !rig.Blinking;
            if (free && input.Keys != Vector2.zero)
            {
                Vector3 ahead = rig.LookFlat, right = Vector3.Cross(Vector3.up, ahead);
                rig.Move((ahead * input.Keys.y + right * input.Keys.x).normalized * (WalkSpeed * rig.Scale * dt));
            }
            // The ground under the mouse stays under the mouse.
            Vector3 now = default;
            bool drag = free && input.Middle && Level(Through(at), out now);
            if (drag && !dragging) dragGround = now;
            else if (drag) rig.Move(dragGround - now);
            dragging = drag;
        }

        bool Hit(Ray ray, out Vector3 point)
        {
            if (Ground == null) return Level(ray, out point);
            Vector3? hit = Ground(ray);
            point = hit ?? default;
            return hit.HasValue && Vector3.Distance(ray.origin, point) < GroundReach * rig.Scale;
        }

        bool Level(Ray ray, out Vector3 point)
        {
            point = default;
            if (ray.direction.y > -0.02f) return false;
            float far = (rig.GroundHeight - ray.origin.y) / ray.direction.y;
            if (far <= 0 || far > GroundReach * rig.Scale) return false;
            point = ray.GetPoint(far);
            return true;
        }

        // From the eye, not from the near plane, which is metres away from a giant.
        Ray Through(Vector2 at) => new Ray(rig.Camera.transform.position, rig.Camera.ScreenPointToRay(at).direction);

        // The nearest thing under the mouse, by its box. Good enough for a tool: the room has no colliders.
        bool Thing(Ray ray, float dt, out float far)
        {
            if ((thingsIn -= dt) <= 0)
            {
                thingsIn = 0.5f;
                things.Clear();
                foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
                    if (!r.transform.IsChildOf(rig.transform) && r.GetComponentInParent<HandView>() == null) things.Add(r);
            }
            far = Reach;
            bool found = false;
            foreach (var r in things)
            {
                if (r == null || !r.enabled) continue;
                Transform t = r.transform;
                Bounds box = r.localBounds;
                var local = new Ray(t.InverseTransformPoint(ray.origin), t.InverseTransformVector(ray.direction));
                if (box.Contains(local.origin) || !box.IntersectRay(local, out float d)) continue;
                // Ray made its direction unit length; go back over the world.
                float world = Vector3.Distance(ray.origin, t.TransformPoint(local.GetPoint(d)));
                if (world >= far || world < 0.15f) continue;
                far = world;
                found = true;
            }
            return found;
        }
    }
}
