using CM.Contracts;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.InputSystem.XR;

namespace CM.Player
{
    /// The two controllers through the Input System. Reads by control name, so every OpenXR controller with these controls works.
    internal sealed class Controllers
    {
        sealed class Device
        {
            public XRController From;
            public ButtonControl Tracked, Primary, Secondary, Menu, IndexTouch;
            public AxisControl Trigger, Grip;
            public Vector3Control Position, AimPosition;
            public QuaternionControl Rotation, AimRotation;
            public Vector2Control Pad;
            public HandShape Shape = HandShape.Rest;
            public bool Squeezed;
        }

        readonly Device[] devices = { new Device(), new Device() };
        bool dirty = true;

        public Controllers() { InputSystem.onDeviceChange += Changed; }
        public void Destroy() { InputSystem.onDeviceChange -= Changed; }
        void Changed(InputDevice device, InputDeviceChange change) { if (device is XRController) dirty = true; }

        void Find()
        {
            dirty = false;
            for (int s = 0; s < 2; s++)
            {
                XRController best = null;
                foreach (var d in InputSystem.devices)
                {
                    // The hand interaction profile is also an XRController, but it has no trigger: real hands come from XR Hands.
                    if (d is XRController c && c.enabled && c.TryGetChildControl<AxisControl>("trigger") != null
                        && c.usages.Contains(s == 0 ? UnityEngine.InputSystem.CommonUsages.LeftHand : UnityEngine.InputSystem.CommonUsages.RightHand)
                        && (best == null || c.lastUpdateTime > best.lastUpdateTime)) best = c;
                }
                Device to = devices[s];
                if (best == to.From) continue;
                to.From = best;
                if (best == null) continue;
                to.Tracked = best.TryGetChildControl<ButtonControl>("isTracked");
                to.Primary = best.TryGetChildControl<ButtonControl>("primaryButton");
                to.Secondary = best.TryGetChildControl<ButtonControl>("secondaryButton");
                to.Menu = best.TryGetChildControl<ButtonControl>("menu") ?? best.TryGetChildControl<ButtonControl>("menuButton");
                to.IndexTouch = best.TryGetChildControl<ButtonControl>("triggerTouched");
                to.Trigger = best.TryGetChildControl<AxisControl>("trigger");
                to.Grip = best.TryGetChildControl<AxisControl>("grip");
                to.Position = best.TryGetChildControl<Vector3Control>("devicePosition");
                to.Rotation = best.TryGetChildControl<QuaternionControl>("deviceRotation");
                to.AimPosition = best.TryGetChildControl<Vector3Control>("pointerPosition");
                to.AimRotation = best.TryGetChildControl<QuaternionControl>("pointerRotation");
                to.Pad = best.TryGetChildControl<Vector2Control>("thumbstick");
            }
        }

        public bool Read(Side side, HandFrame f, float dt)
        {
            if (dirty) Find();
            Device d = devices[(int)side];
            if (d.From == null || !d.From.added || d.Tracked == null || !d.Tracked.isPressed || d.Position == null || d.Rotation == null) return false;
            Quaternion grip = d.Rotation.ReadValue();
            if (grip.x == 0 && grip.y == 0 && grip.z == 0 && grip.w == 0) return false;

            f.Source = HandSourceKind.Controller;
            f.Palm = new Pose(d.Position.ReadValue(), PalmFromGrip(side, grip));
            f.Pinch = d.Trigger.ReadValue();
            float squeeze = d.Grip == null ? 0 : d.Grip.ReadValue();
            f.Grip = d.Squeezed = HandMath.Hold(d.Squeezed, squeeze, 0.6f, 0.35f);
            f.Primary = d.Primary != null && d.Primary.isPressed;
            f.Secondary = d.Secondary != null && d.Secondary.isPressed;
            f.Menu = d.Menu != null && d.Menu.isPressed;
            f.Stick = d.Pad == null ? default : d.Pad.ReadValue();
            f.Fist = f.Flat = f.Finger = false;

            // The shown hand: open for wind and the building palm, flat for the sweep, fist for the land, pinch with the trigger.
            HandShape wanted;
            if (f.Secondary || f.Primary) wanted = HandShape.Open;
            else if (f.Grip && f.Pinch > 0.5f) wanted = HandShape.Open;
            else if (squeeze > 0.1f) wanted = HandShape.Mix(HandShape.Rest, HandShape.Fist, squeeze);
            else if (f.Pinch > 0.02f) wanted = HandShape.Mix(HandShape.Rest, HandShape.Pinch, f.Pinch);
            else wanted = d.IndexTouch != null && !d.IndexTouch.isPressed ? HandShape.Point : HandShape.Rest;
            d.Shape = HandShape.Mix(d.Shape, wanted, 1 - Mathf.Exp(-dt / 0.04f));
            HandPoses.Build(side, d.Shape, f.Palm, f.Joints);
            f.PinchPoint = f.Palm.position + f.Palm.rotation * HandPoses.PinchPoint(side);

            Quaternion aim = d.AimRotation == null ? grip : d.AimRotation.ReadValue();
            if (d.AimPosition == null || aim.x == 0 && aim.y == 0 && aim.z == 0 && aim.w == 0) { f.AimFrom = f.Palm.position; f.AimWay = grip * Vector3.forward; }
            else { f.AimFrom = d.AimPosition.ReadValue(); f.AimWay = aim * Vector3.forward; }
            return true;
        }

        /// OpenXR grip pose: z runs through the closed hand from the little finger to the thumb, x to the right.
        /// So the open fingers point along -y, and the back of the hand is +x (right hand) or -x (left hand).
        internal static Quaternion PalmFromGrip(Side side, Quaternion grip) =>
            grip * Quaternion.LookRotation(Vector3.down, side == Side.Right ? Vector3.right : Vector3.left);

        public void Rumble(Side side, float strength, float seconds)
        {
            if (devices[(int)side].From is XRControllerWithRumble r) r.SendImpulse(strength, seconds);
        }
    }
}
