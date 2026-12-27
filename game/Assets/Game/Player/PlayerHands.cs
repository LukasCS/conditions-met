// The hands of the player for the whole game: controllers, real hands or the mouse behind one face (DESIGN.md 5).
using System;
using CM.Contracts;
using UnityEngine;

namespace CM.Player
{
    /// What the game can rely on:
    /// - PinchUp = the player let go. If PinchHeld becomes false WITHOUT PinchUp, the hand was lost: put the unit back.
    /// - Grip, then trigger = SweepHeld; PinchHeld stays false then.
    /// - SkipHeld is true only after the player has held it for 1.5 s.
    /// - Poses are read from the rig at the moment of asking, so they are right also after a Blink.
    public sealed class PlayerHands : IHands, IHandGestures, IPeopleHands
    {
        sealed class SideState
        {
            public WindGesture Wind; public MeteorGesture Meteor; public PalmDownGesture Down; public PalmUpGesture Up;
            public SourceChoice Choice;
            public HandFrame FromController = new HandFrame(), FromHand = new HandFrame();
            public bool Threw, Struck, Pressed, Used;
            public Vector3 ThrowWay;            // tracking space
            public float PressedFor;
            // What each people does (PeopleGestures.cs). The points are in world space, taken at the moment of the gesture.
            public StampGesture Stamp; public FingerGesture Finger; public PullUpGesture Pull; public ThrowGesture Toss; public SeedGesture Seed; public BannerGesture Banner;
            public bool Stamped, Pulled, Tossed, Seeds, Drawing, Held;
            public Vector3 StampAt, PullAt, SeedAt, DrawAt, BannerAt, TossWay;

            public void ForgetPeople() { Stamp = default; Finger = default; Pull = default; Toss = default; Seed = default; Banner = default; Seeds = Drawing = Held = false; }
        }

        readonly PlayerRig rig;
        readonly PlayerHand left, right;
        readonly SideState[] sides = { new SideState(), new SideState() };
        readonly HandFrame nothing = new HandFrame();
        readonly Controllers controllers;
        readonly TrackedHands tracked;
        readonly MouseHands mouse;
        readonly Locomotion locomotion;
        readonly WristButtons wrist;
        StickClick stick;
        float menuFor, skipFor;
        bool buildPalm;

        /// Set by the game so that the hands know the real ground: ray to ground point, null = no ground.
        /// Without it the hands use a level plane at the height of the last Blink.
        public Func<Ray, Vector3?> Ground { get => ground; set { ground = value; if (mouse != null) mouse.Ground = value; } }
        Func<Ray, Vector3?> ground;

        internal PlayerHands(PlayerRig rig)
        {
            this.rig = rig;
            left = new PlayerHand(Side.Left, rig);
            right = new PlayerHand(Side.Right, rig);
            locomotion = new Locomotion(rig);
            if (rig.IsFlat) { mouse = new MouseHands(rig); return; }
            controllers = new Controllers();
            tracked = new TrackedHands();
            wrist = new WristButtons(rig);
            left.Rumble = (s, t) => controllers.Rumble(Side.Left, s, t);
            right.Rumble = (s, t) => controllers.Rumble(Side.Right, s, t);
        }

        public IHand Left => left;
        public IHand Right => right;
        public Vector2 Turn { get; private set; }
        public Vector2 Move { get; private set; }
        public int HeightStep { get; private set; }
        public bool MenuDown { get; private set; }
        public bool SkipHeld => skipFor >= HandTuning.SkipHold;
        public bool ClearSelectionDown { get; private set; }
        public bool BuildPalmOpen => buildPalm;
        /// True while the player pulls the land.
        public bool PullingLand => locomotion.Pulling;

        public bool WindThrown(Side side, out Vector3 direction)
        {
            SideState s = sides[(int)side];
            direction = s.Threw ? rig.Offset.rotation * s.ThrowWay : default;
            return s.Threw;
        }
        public bool MeteorStruck(Side side, out Vector3 point) { point = Hand(side).Palm.position; return sides[(int)side].Struck; }
        public bool HealHeld(Side side)
        {
            if (mouse != null) return side == Main && mouse.Heal;
            PlayerHand h = Hand(side);
            return h.Source == HandSourceKind.Controller ? side == Off && h.PinchHeld : h.Tracked && sides[(int)side].Down.Heal;
        }
        public bool SweepHeld(Side side)
        {
            if (mouse != null) return side == Main && mouse.Sweep;
            PlayerHand h = Hand(side);
            return h.Source == HandSourceKind.Controller ? h.Sweeping : h.Tracked && sides[(int)side].Down.Sweep;
        }

        public bool StampDown(Side side, out Vector3 point) { SideState s = sides[(int)side]; point = s.StampAt; return s.Stamped; }
        public bool FingerDraws(Side side, out Vector3 point) { SideState s = sides[(int)side]; point = s.DrawAt; return s.Drawing; }
        public bool PulledUp(Side side, out Vector3 point) { SideState s = sides[(int)side]; point = s.PullAt; return s.Pulled; }
        public bool Threw(Side side, out Vector3 velocity) { SideState s = sides[(int)side]; velocity = s.TossWay; return s.Tossed; }
        public bool SeedFalls(Side side, out Vector3 point) { SideState s = sides[(int)side]; point = s.SeedAt; return s.Seeds; }
        public bool BannerHeld(Side side, out Vector3 point) { SideState s = sides[(int)side]; point = s.BannerAt; return s.Held; }

        Side Main => rig.Settings.LeftHanded ? Side.Left : Side.Right;
        Side Off => rig.Settings.LeftHanded ? Side.Right : Side.Left;
        PlayerHand Hand(Side side) => side == Side.Left ? left : right;

        internal void Step(float dt)
        {
            Clear();
            if (mouse != null) StepMouse(FlatInput.Read(), dt);
            else
            {
                Pose head = new Pose(rig.Head.localPosition, rig.Head.localRotation);
                StepHand(left, head, dt);
                StepHand(right, head, dt);
                Shared(dt);
                wrist.Show(Hand(Off), rig);
            }
            locomotion.Step(this, this, dt);
        }

        internal void StepMouse(FlatInput input, float dt)
        {
            Clear();
            SideState m = sides[(int)Main], o = sides[(int)Off];
            Pose head = new Pose(rig.Head.localPosition, rig.Head.localRotation);
            mouse.Step(input, dt, Main, m.FromHand, o.FromHand);
            m.FromHand = Hand(Main).Step(m.FromHand, dt, head.position);
            o.FromHand = Hand(Off).Step(o.FromHand, dt, head.position);
            Hand(Main).Pose = mouse.Pose;
            Hand(Off).Pose = mouse.BuildPalm ? PowerPose.PalmUp : PowerPose.None;
            m.Threw = mouse.Threw; m.Struck = mouse.Struck;
            m.ThrowWay = Quaternion.Inverse(rig.Offset.rotation) * mouse.ThrowWay;
            // Key F: stamp, pull up and throw. Key G held: draw, sow and banner. The battle takes what belongs to its people.
            m.Stamped = m.Pulled = mouse.Act; m.StampAt = m.PullAt = m.DrawAt = m.SeedAt = m.BannerAt = mouse.At;
            m.Tossed = mouse.Tossed; m.TossWay = mouse.TossWay;
            m.Seeds = m.Drawing = m.Held = mouse.Works;
            Turn = new Vector2(input.TurnDown, 0);
            HeightStep = rig.Level == ViewLevel.Human ? 0 : input.Wheel > 0 ? -1 : input.Wheel < 0 ? 1 : 0;    // wheel forward = nearer
            Move = rig.Level == ViewLevel.Human ? input.Keys : Vector2.zero;
            ClearSelectionDown = input.EscapeDown;
            MenuDown = input.MenuDown;
            skipFor = input.Skip ? skipFor + dt : 0;
            buildPalm = mouse.BuildPalm;
        }

        internal void StepMouseAndMove(FlatInput input, float dt) { StepMouse(input, dt); locomotion.Step(this, this, dt); }

        void Clear()
        {
            Turn = Move = Vector2.zero;
            HeightStep = 0;
            MenuDown = ClearSelectionDown = false;
            foreach (var s in sides) s.Threw = s.Struck = s.Stamped = s.Pulled = s.Tossed = false;
        }

        void StepHand(PlayerHand hand, Pose head, float dt)
        {
            SideState s = sides[(int)hand.Side];
            HandFrame c = s.FromController, t = s.FromHand;
            c.Valid = controllers.Read(hand.Side, c, dt);
            t.Valid = tracked.Read(hand.Side, t, head, dt);
            bool pressed = c.Valid && (c.Pinch > 0.1f || c.Grip || c.Primary || c.Secondary || c.Stick.sqrMagnitude > 0.1f);
            switch (s.Choice.Step(c.Valid, c.Palm.position, pressed, t.Valid, t.Palm.position, dt))
            {
                case HandSourceKind.Controller: s.FromController = hand.Step(c, dt, head.position); break;
                case HandSourceKind.TrackedHand: s.FromHand = hand.Step(t, dt, head.position); break;
                default: hand.Step(nothing, dt, head.position); break;
            }
            Recognise(hand, s, dt);
        }

        internal void StepFrame(Side side, HandFrame frame, Pose head, float dt)
        {
            PlayerHand hand = Hand(side);
            hand.Step(frame, dt, head.position);
            Recognise(hand, sides[(int)side], dt);
        }

        void Recognise(PlayerHand hand, SideState s, float dt)
        {
            if (!hand.Tracked) { s.Wind = default; s.Meteor = default; s.Down = default; s.Up = default; s.Pressed = false; s.PressedFor = 0; s.ForgetPeople(); return; }
            if (!hand.Fresh) return;        // the old picture of a hand that was just lost says nothing new
            HandFrame f = hand.Frame;
            HandSample sample = hand.Sample;
            if (hand.Source == HandSourceKind.Controller)
            {
                sample.Fist = hand.GripHeld && !hand.Sweeping && !hand.PinchHeld;
                s.Threw = s.Wind.StepReady(sample, f.Secondary, out s.ThrowWay);
                s.Struck = s.Meteor.Step(sample);
                if (f.Secondary) { if (!s.Pressed) { s.PressedFor = 0; s.Used = false; } s.PressedFor += dt; s.Used |= s.Threw; }
                else if (s.Pressed && !s.Used && s.PressedFor < HandTuning.ShortPress) ClearSelectionDown = true;
                s.Pressed = f.Secondary;
                People(hand, s, sample, dt);
                hand.Pose = f.Primary && hand.Side == Off ? PowerPose.PalmUp : f.Secondary || hand.Sweeping ? PowerPose.OpenPalm
                    : sample.Fist ? PowerPose.Fist : PowerPose.None;
                return;
            }
            s.Threw = s.Wind.Step(sample, out s.ThrowWay);
            s.Struck = s.Meteor.Step(sample);
            s.Down.Step(sample);
            if (s.Up.Step(sample) && hand.Side == Main) ClearSelectionDown = true;
            People(hand, s, sample, dt);
            hand.Pose = sample.Flat && sample.PalmUp ? PowerPose.PalmUp : sample.Flat ? PowerPose.OpenPalm : hand.GripHeld ? PowerPose.Fist : PowerPose.None;
        }

        /// The six gestures of the peoples. Only for a giant: nobody plants trees in the bedroom.
        void People(PlayerHand hand, SideState s, HandSample sample, float dt)
        {
            if (rig.Level == ViewLevel.Human || rig.Blinking) { s.ForgetPeople(); return; }
            HandFrame f = hand.Frame;
            bool controller = hand.Source == HandSourceKind.Controller;
            Vector3 palm = hand.Palm.position, tip = controller ? hand.PinchPoint : hand.Joint(HandJoint.IndexTip).position;

            // A controller that is only carried counts as a flat hand for the stamp, and as a finger with the button B or Y held.
            HandSample stamp = sample;
            if (controller) stamp.Flat = !hand.GripHeld && !hand.PinchHeld && !f.Primary && !f.Secondary && f.Pinch < 0.3f;
            stamp.Above = s.Stamp.Falling ? Above(palm) : 9;
            s.Stamped = s.Stamp.Step(stamp, s.Struck);
            if (s.Stamped) s.StampAt = Below(palm);

            bool finger = controller ? f.Secondary && !hand.GripHeld && f.Pinch < 0.3f && s.PressedFor >= HandTuning.ShortPress && !s.Threw : f.Finger;
            HandSample point = sample;
            point.Above = finger ? Above(tip) : 9;
            s.Drawing = s.Finger.Step(point, finger);
            if (s.Drawing)
            {
                Vector3? drawn = Meant(tip, hand.Aim, HandTuning.FingerNear + 0.05f, point.Above);
                s.Drawing = drawn.HasValue;          // a finger that points to the sky draws nothing
                if (s.Drawing) { s.DrawAt = drawn.Value; s.Used = true; }
            }

            bool pulled = s.Pull.Step(sample);
            if (s.Pull.Began) s.PullAt = Meant(tip, hand.Aim, HandTuning.ReachNear, Above(tip)) ?? Below(tip);
            s.Pulled = pulled;

            s.Tossed = s.Toss.Step(sample, hand.PinchHeld || hand.GripHeld && !hand.Sweeping, out Vector3 way);
            if (s.Tossed) s.TossWay = rig.Offset.rotation * way;

            Vector3? rub = null;
            if (!controller) rub = Quaternion.Inverse(f.Palm.rotation) * (f.Joints[(int)HandJoint.ThumbTip].position - f.Joints[(int)HandJoint.IndexTip].position);
            s.Seeds = s.Seed.Step(sample, rub);
            if (s.Seeds) s.SeedAt = Below(palm);

            s.Held = s.Banner.Step(sample);
            if (s.Held) s.BannerAt = Below(palm);
        }

        /// The ground straight below a point in world space.
        Vector3 Below(Vector3 at)
        {
            Vector3? hit = ground?.Invoke(new Ray(new Vector3(at.x, Mathf.Max(at.y, rig.GroundHeight) + 80, at.z), Vector3.down));
            return hit ?? new Vector3(at.x, rig.GroundHeight, at.z);
        }
        /// Real metres between a point and the ground below it.
        float Above(Vector3 at) => (at.y - Below(at).y) / rig.Scale;

        /// A low hand means the ground below it, a high one the ground it points at. Null = it points at no ground.
        Vector3? Meant(Vector3 at, Ray aim, float near, float above)
        {
            if (above <= near) return Below(at);
            Vector3? hit = null;
            if (ground != null) hit = ground(aim);
            else if (aim.direction.y < -0.02f) hit = aim.GetPoint((rig.GroundHeight - aim.origin.y) / aim.direction.y);
            return hit.HasValue && (hit.Value - aim.origin).magnitude < 12 * rig.Scale ? hit : null;
        }

        // Things that belong to both hands.
        internal void Shared(float dt)
        {
            PlayerHand main = Hand(Main), off = Hand(Off);
            bool bothUp = main.Source == HandSourceKind.TrackedHand && off.Source == HandSourceKind.TrackedHand
                && main.Pose == PowerPose.PalmUp && off.Pose == PowerPose.PalmUp;
            if (!off.Tracked) buildPalm = false;
            else if (off.Source == HandSourceKind.Controller) buildPalm = off.Frame.Primary;
            else buildPalm = sides[(int)Off].Up.Open && !bothUp;

            bool menu = left.Fresh && left.Frame.Menu || right.Fresh && right.Frame.Menu;
            MenuDown = !menu && menuFor > 0 && menuFor <= HandTuning.MenuPress;
            menuFor = menu ? menuFor + dt : 0;
            skipFor = menu || bothUp ? skipFor + dt : 0;

            if (right.Tracked && right.Source == HandSourceKind.Controller)
            {
                Vector2Int click = stick.Step(right.Frame.Stick);
                Turn = new Vector2(click.x, 0);
                HeightStep = click.y;
            }
            if (left.Tracked && left.Source == HandSourceKind.Controller && rig.Level == ViewLevel.Human && left.Frame.Stick.sqrMagnitude > 0.04f)
                Move = left.Frame.Stick;
            if (wrist != null && off.Source == HandSourceKind.TrackedHand && main.Fresh && main.Source == HandSourceKind.TrackedHand && rig.Level != ViewLevel.Human)
            {
                int step = wrist.Touch(off.Frame.Joints[(int)HandJoint.Wrist], main.Frame.Joints[(int)HandJoint.IndexTip].position);
                if (step != 0) HeightStep = step;
            }
        }

        internal void Destroy() { controllers?.Destroy(); wrist?.Destroy(); }
    }

    /// Two small lights on the back of the forearm for real hands: higher and lower. The other index finger touches them.
    internal sealed class WristButtons
    {
        // In the space of the wrist joint: on the back of the arm, behind the hand.
        static readonly Vector3 Up = new Vector3(0, 0.030f, -0.045f), Down = new Vector3(0, 0.030f, -0.085f);
        readonly Transform root;
        readonly Mesh mesh, plate;
        readonly Material material, dark;
        bool touched;

        public WristButtons(PlayerRig rig)
        {
            root = new GameObject("WristButtons").transform;
            root.SetParent(rig.Offset, false);
            mesh = Arrow();
            plate = Plate();
            material = new Material(Shader.Find(ShaderNames.Glow));
            material.SetColor("_Color", new Color(1f, 0.71f, 0.37f));
            dark = new Material(Shader.Find(ShaderNames.Painted));      // light alone cannot be seen on a bright sleeve or skin
            foreach (int way in new[] { 1, -1 })
            {
                var go = new GameObject(way > 0 ? "Higher" : "Lower");
                go.transform.SetParent(root, false);
                go.transform.localPosition = way > 0 ? Up : Down;
                go.transform.localRotation = Quaternion.Euler(0, way > 0 ? 0 : 180, 0);
                Draw(go, mesh, material);
                var back = new GameObject("Plate");
                back.transform.SetParent(go.transform, false);
                back.transform.localPosition = Vector3.down * 0.0015f;
                Draw(back, plate, dark);
            }
            root.gameObject.SetActive(false);
        }

        static void Draw(GameObject go, Mesh mesh, Material material)
        {
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void Show(PlayerHand off, PlayerRig rig)
        {
            Pose w = off.Frame.Joints[(int)HandJoint.Wrist];
            bool show = off.Tracked && off.Source == HandSourceKind.TrackedHand && rig.Level != ViewLevel.Human
                && Vector3.Angle(w.rotation * Vector3.up, rig.Head.localPosition - w.position) < 70;
            if (root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
            if (!show) return;
            root.localPosition = w.position;
            root.localRotation = w.rotation;
        }

        public int Touch(Pose wrist, Vector3 finger)
        {
            float up = Vector3.Distance(finger, wrist.position + wrist.rotation * Up), down = Vector3.Distance(finger, wrist.position + wrist.rotation * Down);
            float near = Mathf.Min(up, down);
            if (touched) { touched = near < HandTuning.WristButtonFree; return 0; }
            if (near > HandTuning.WristButtonTouch) return 0;
            touched = true;
            return up <= down ? 1 : -1;
        }

        public void Destroy()
        {
            foreach (var o in new UnityEngine.Object[] { mesh, plate, material, dark })
                if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o);
        }

        static Mesh Plate()
        {
            const int n = 24;
            var points = new Vector3[n + 1]; var colors = new Color[n + 1]; var triangles = new int[n * 3];
            for (int i = 0; i <= n; i++)
            {
                float a = i * Mathf.PI * 2 / n;
                points[i] = i == n ? Vector3.zero : new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 0.0185f;
                colors[i] = new Color(0.016f, 0.012f, 0.045f);
                if (i < n) { triangles[i * 3] = n; triangles[i * 3 + 1] = i; triangles[i * 3 + 2] = (i + 1) % n; }
            }
            var m = new Mesh { name = "Plate", vertices = points, colors = colors, triangles = triangles };
            m.SetUVs(3, new Vector4[n + 1]);
            m.RecalculateNormals();
            return m;
        }

        static Mesh Arrow()
        {
            var m = new Mesh { name = "Arrow" };
            m.vertices = new[] { new Vector3(-0.012f, 0, -0.008f), new Vector3(0, 0, 0.012f), new Vector3(0.012f, 0, -0.008f), new Vector3(0, 0, -0.003f) };
            var white = Color.white;
            m.colors = new[] { white, white, white, white };
            // The fourth number of this channel says how far the shader moves a point in the wind: not at all.
            m.SetUVs(3, new Vector4[4]);
            m.triangles = new[] { 0, 1, 3, 3, 1, 2 };
            m.RecalculateNormals();
            return m;
        }
    }
}
