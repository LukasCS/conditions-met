// The body of the player: root, head, camera, view levels, blink, darkness (DESIGN.md 4.2, 13).
using System.Collections.Generic;
using CM.Contracts;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;

namespace CM.Player
{
    /// Root = the floor of the real room, scaled. Offset = only for headsets that do not know the floor. Head = the eyes.
    /// The player is scaled, never the world. Nothing here moves the view except Blink and Move, and Move is only called by Locomotion.
    [DefaultExecutionOrder(-120)]
    public sealed class PlayerRig : MonoBehaviour, IPlayerRig
    {
        static readonly float[] Scales = { 1, 20, 30, 100 };
        static readonly float[] EyeHeights = { 0, 15, 33, 130 };    // world metres above the ground point
        internal static float ScaleOf(ViewLevel level) => Scales[(int)level];
        internal static float EyeHeight(ViewLevel level) => EyeHeights[(int)level];
        const float NearPlane = 0.08f;                              // real metres
        const float FlatSeated = 1.18f, FlatStanding = 1.68f;       // eyes in flat mode at human scale
        public const float FlatPitch = 38f;                         // flat mode as a giant looks at the fight like this

        struct Goal { public Vector3 Ground; public float Yaw; public ViewLevel Level; }

        GameSettings settings;
        Veil veil;
        Goal goal, next;
        int phase;                  // 0 = no blink, 1 = going dark, 2 = coming back
        float blink, storyDark, storyClosed, pullClosed, landOffset, away;
        bool placed, seen;
        InputAction headPosition, headRotation;
        readonly List<XRInputSubsystem> inputs = new List<XRInputSubsystem>();
        XRInputSubsystem input;

        public Transform Root => transform;
        public Transform Offset { get; private set; }
        public Transform Head { get; private set; }
        public Camera Camera { get; private set; }
        public float Scale => Scales[(int)Level];
        public ViewLevel Level { get; private set; }
        public bool IsFlat { get; private set; }
        public bool InputLocked { get; set; }
        public GameSettings Settings => settings;

        /// Height of the ground below the giant. It stays the same while the land is pulled, also over hills.
        public float GroundHeight => goal.Ground.y;
        /// True from the call of Blink until the new place is visible. The view moves BlinkOut seconds after the call.
        public bool Blinking => phase != 0;
        /// The headset was taken off or lost for a second. The game should pause.
        public bool HeadsetAway { get; private set; }

        internal bool WithTime = true;      // false in edit mode tests, where no frames pass: a blink is over at once

        internal void Make(GameSettings gameSettings, bool flat)
        {
            WithTime = Application.isPlaying;
            settings = gameSettings;
            IsFlat = flat;
            Offset = new GameObject("Offset").transform;
            Offset.SetParent(transform, false);
            Head = new GameObject("Head").transform;
            Head.SetParent(Offset, false);
            Camera = Head.gameObject.AddComponent<Camera>();
            Camera.tag = "MainCamera";
            Camera.farClipPlane = 7000;
            Camera.fieldOfView = 60;
            Camera.clearFlags = CameraClearFlags.Skybox;
            Camera.backgroundColor = Color.black;
            Camera.allowHDR = false;
            Head.gameObject.AddComponent<AudioListener>();
            veil = new Veil(Head);
            if (!flat) FollowHeadset();
            Place(new Goal { Level = ViewLevel.Human });
            placed = false;     // the first Blink of the story goes at once
        }

        void FollowHeadset()
        {
            // The driver also runs just before drawing, so the picture has the newest head.
            headPosition = new InputAction("HeadPosition", binding: "<XRHMD>/centerEyePosition");
            headRotation = new InputAction("HeadRotation", binding: "<XRHMD>/centerEyeRotation");
            var driver = Head.gameObject.AddComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
            driver.ignoreTrackingState = true;
            driver.positionInput = new InputActionProperty(headPosition);
            driver.rotationInput = new InputActionProperty(headRotation);
            headPosition.Enable();
            headRotation.Enable();
        }

        void OnDestroy()
        {
            if (input != null) input.trackingOriginUpdated -= Recentred;
            headPosition?.Dispose();
            headRotation?.Dispose();
            veil?.Destroy();
            if (!IsFlat) XrStart.End();
        }

        void OnApplicationQuit() { if (!IsFlat) XrStart.End(); }

        void Update()
        {
            float dt = Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Time.unscaledDeltaTime;      // a blink also ends while the game is paused or slow; a play test sets its own length of a frame
            if (!IsFlat) WatchHeadset(dt);
            Step(dt);
        }

        internal void Step(float dt)
        {
            if (phase == 1)
            {
                blink = Mathf.MoveTowards(blink, 1, dt / HandTuning.BlinkOut);
                if (blink >= 1) { Place(next); phase = 2; }
            }
            else if (phase == 2)
            {
                blink = Mathf.MoveTowards(blink, 0, dt / HandTuning.BlinkIn);
                if (blink <= 0) phase = 0;
            }
            if (Level != ViewLevel.Human && !Mathf.Approximately(landOffset, LandOffset))
            {
                transform.position += Vector3.up * ((landOffset - LandOffset) * Scale);
                landOffset = LandOffset;
            }
            veil.Set(Mathf.Max(storyDark, blink), Mathf.Max(storyClosed, pullClosed));
        }

        float LandOffset => Mathf.Clamp(settings.LandHeightOffset, -0.4f, 0.4f);

        /// groundPoint = the ground under the eyes. yawDeg = where the player looks afterwards, wherever he stands and
        /// looks in his real room. Human: real height above the point. Giant: the fixed eye height of the level.
        public void Blink(Vector3 groundPoint, float yawDeg, ViewLevel level)
        {
            var g = new Goal { Ground = groundPoint, Yaw = yawDeg, Level = level };
            bool unseen = storyDark >= 1 || blink >= 1;
            if (!placed || unseen || !WithTime) { Place(g); placed = true; if (phase == 1) phase = 2; return; }
            next = g;
            phase = 1;
        }

        void Place(in Goal g)
        {
            goal = g;
            Level = g.Level;
            bool giant = g.Level != ViewLevel.Human;
            if (IsFlat)
            {
                Offset.localPosition = Vector3.zero;
                Head.localPosition = Vector3.up * (giant ? EyeHeights[(int)g.Level] / Scale : settings.Seated ? FlatSeated : FlatStanding);
                Head.localRotation = Quaternion.Euler(giant ? FlatPitch : 0, 0, 0);
            }
            Vector3 head = Offset.localPosition + Offset.localRotation * Head.localPosition;
            Quaternion turn = Quaternion.Euler(0, g.Yaw - HeadYaw, 0);
            Vector3 at = g.Ground - turn * new Vector3(head.x, 0, head.z) * Scale;
            landOffset = giant ? LandOffset : 0;
            if (giant) at.y = g.Ground.y + EyeHeights[(int)g.Level] - (head.y + landOffset) * Scale;
            transform.SetPositionAndRotation(at, turn);
            transform.localScale = Vector3.one * Scale;
            Camera.nearClipPlane = NearPlane * Scale;
        }

        // Yaw of the head inside the root, also when the player looks steeply down.
        float HeadYaw
        {
            get
            {
                Vector3 f = Head.localRotation * Vector3.forward, u = Head.localRotation * Vector3.up;
                Vector3 flat = Mathf.Abs(f.y) < 0.9f ? f : u * -Mathf.Sign(f.y);
                return Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
            }
        }

        /// Way the player looks, world space, level with the ground.
        public Vector3 LookFlat => Quaternion.Euler(0, transform.eulerAngles.y + HeadYaw, 0) * Vector3.forward;

        /// Slides over the land. Only x and z, never the height.
        internal void Move(Vector3 by)
        {
            by.y = 0;
            Vector3 head = Head.position;
            const float min = -HandTuning.LandMargin, max = 256 + HandTuning.LandMargin;
            by.x = Mathf.Clamp(head.x + by.x, Mathf.Min(min, head.x), Mathf.Max(max, head.x)) - head.x;
            by.z = Mathf.Clamp(head.z + by.z, Mathf.Min(min, head.z), Mathf.Max(max, head.z)) - head.z;
            transform.position += by;
            goal.Ground += by;
        }

        /// A turn at once, without moving pictures in between.
        internal void SnapTurn(float degrees, Vector3 around)
        {
            Vector3 before = Head.position;
            transform.RotateAround(around, Vector3.up, degrees);
            goal.Yaw += degrees;
            goal.Ground += Head.position - before;
        }

        /// Flat mode, human scale: look around with the mouse.
        internal void Look(float yaw, float pitch)
        {
            if (!IsFlat || Level != ViewLevel.Human) return;
            Vector3 e = Head.localEulerAngles;
            Head.localRotation = Quaternion.Euler(Mathf.Clamp(Mathf.DeltaAngle(0, e.x) + pitch, -80, 80), e.y + yaw, 0);
        }

        public void SetDarkness(float amount) { storyDark = Mathf.Clamp01(amount); veil.Set(Mathf.Max(storyDark, blink), Mathf.Max(storyClosed, pullClosed)); }
        /// 0 = free sight, about 0.35 = the ring while pulling the land, 1 = closed completely.
        public void SetVignette(float amount) { storyClosed = Mathf.Clamp01(amount); veil.Set(Mathf.Max(storyDark, blink), Mathf.Max(storyClosed, pullClosed)); }
        internal void SetPullVignette(float amount) { pullClosed = settings.Vignette ? amount : 0; }

        internal void WatchHeadset(float dt)
        {
            if (input == null || !input.running)
            {
                SubsystemManager.GetSubsystems(inputs);
                foreach (var i in inputs)
                {
                    if (!i.running) continue;
                    if (input != null) input.trackingOriginUpdated -= Recentred;
                    input = i;
                    // Without a known floor the head starts at 0: then the eyes get a normal height.
                    if (!i.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor) && i.GetTrackingOriginMode() != TrackingOriginModeFlags.Floor)
                        Offset.localPosition = Vector3.up * (settings.Seated ? FlatSeated : FlatStanding);
                    i.trackingOriginUpdated += Recentred;
                    break;
                }
            }
            var device = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            bool there = device.isValid
                && (!device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out bool tracked) || tracked)
                && (!device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.userPresence, out bool worn) || worn);
            Watch(there, dt);
        }

        internal void Watch(bool there, float dt)
        {
            away = there ? 0 : away + dt;
            HeadsetAway = away >= HandTuning.AwayTime;
            // The first place was made before the head was known, or while the headset lay on the desk.
            if (there && !seen && Head.localPosition != Vector3.zero) { seen = true; Place(phase == 1 ? next : goal); }
        }

        // The player pressed the button that sets the middle anew: he stays where the story or the battle has put him.
        void Recentred(XRInputSubsystem _) { seen = false; }

        internal void ShowNotice(string text)
        {
            Debug.Log("CM " + text);
            var n = gameObject.AddComponent<Notice>();
            n.Text = text;
            Destroy(n, 10);
        }

        sealed class Notice : MonoBehaviour
        {
            public string Text;
            void OnGUI() => GUI.Label(new Rect(16, 12, 900, 30), Text);
        }
    }
}
