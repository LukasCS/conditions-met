// Assets/Game/Contracts/AppContracts.cs  (assembly CM.Contracts, references CM.Core)
// More in this folder: Ids.cs (model, sound and stage ids), ExtraContracts.cs (gestures, weather of the valley, HandView).
// Left out by decision of the lead: DeathRule. Return by Death is always on. Fakes for tests: Assets/Tests/Shared.
using System.Collections.Generic;
using CM.Core;
using UnityEngine;

namespace CM.Contracts
{
    public enum Side { Left = 0, Right = 1 }
    public enum HandSourceKind { None, Controller, TrackedHand, Mouse, Script }
    public enum HandMode { Auto, Flat, Script }     // Auto = headset if one starts, otherwise Flat
    public enum PowerPose { None, OpenPalm, Fist, PalmUp }
    /// Same order as the 26 joints of XRHandJointID, without its Invalid entry.
    public enum HandJoint { Wrist, Palm, ThumbMetacarpal, ThumbProximal, ThumbDistal, ThumbTip,
        IndexMetacarpal, IndexProximal, IndexIntermediate, IndexDistal, IndexTip,
        MiddleMetacarpal, MiddleProximal, MiddleIntermediate, MiddleDistal, MiddleTip,
        RingMetacarpal, RingProximal, RingIntermediate, RingDistal, RingTip,
        LittleMetacarpal, LittleProximal, LittleIntermediate, LittleDistal, LittleTip }

    /// All poses are in Unity world space (already scaled with the rig). Speeds are in real metres per second.
    public interface IHand
    {
        Side Side { get; }
        HandSourceKind Source { get; }
        bool Tracked { get; }
        Pose Palm { get; }                       // forward = towards the fingers, up = back of the hand
        Vector3 PinchPoint { get; }
        Ray Aim { get; }
        float Pinch { get; }                     // 0..1
        bool PinchHeld { get; }
        bool PinchDown { get; }                  // true for one frame
        bool PinchUp { get; }
        bool GripHeld { get; }
        bool GripDown { get; }
        bool GripUp { get; }
        PowerPose Pose { get; }
        Vector3 PalmSpeedReal { get; }
        Pose Joint(HandJoint joint);
        void Pulse(float strength, float seconds);   // does nothing without a controller
    }

    public interface IHands
    {
        IHand Left { get; }
        IHand Right { get; }
        Vector2 Turn { get; }                    // x = -1 or 1 for one frame at a snap turn
        Vector2 Move { get; }                    // stick, used only at human scale
        int HeightStep { get; }                  // -1, 0 or 1 for one frame
        bool MenuDown { get; }
        bool SkipHeld { get; }
    }

    public enum ViewLevel { Human = 0, Near = 1, Command = 2, Sky = 3 }

    public interface IPlayerRig
    {
        Transform Root { get; }
        Transform Head { get; }
        Camera Camera { get; }
        float Scale { get; }                     // 1 at human scale, 20 / 30 / 100 as a giant
        ViewLevel Level { get; }
        bool IsFlat { get; }                     // flat-screen developer mode
        bool InputLocked { get; set; }           // locks movement only, never the head
        void Blink(Vector3 groundPoint, float yawDeg, ViewLevel level);   // fade out, move, fade in
        void SetDarkness(float amount);          // 0 = clear, 1 = black
        void SetVignette(float amount);
    }

    public interface IValleyWorld
    {
        void Show(string valleyId, IValleyMap map);
        void Hide();
        Vector3 ToWorld(V2 p);
        V2 ToSim(Vector3 world);
        bool RayToGround(Ray ray, out Vector3 point);
    }

    public interface IArt
    {
        /// Never returns null. Unknown id = a magenta box with the id as its name.
        GameObject Create(string id, Transform parent);
        void SetUnitAnimation(GameObject unit, Activity activity, float phase01, Team team, float hitFlash01);
        IReadOnlyList<string> AllIds { get; }
    }

    public interface IGameAudio
    {
        void Play(string id, Vector3 position, float volume = 1f);
        void SetLoop(string id, bool on, float volume = 1f);
        float Say(string lineId);                // starts voice + caption, returns seconds
        bool Speaking { get; }
    }

    public interface ICaptions { void Show(string text, float seconds); void Clear(); }

    public interface IStage
    {
        string Id { get; }
        void Enter(Services services);
        void Tick(float deltaTime);
        bool Done { get; }
        void Exit();
    }

    [System.Serializable]                        // CM.App keeps it in a file
    public sealed class GameSettings
    {
        public bool Seated = false;
        public bool LeftHanded = false;
        public int SnapDegrees = 30;
        public bool Vignette = true;
        public float LandHeightOffset = 0f;      // real metres, -0.4 .. 0.4
        public bool StorySeen = false;           // skip is offered only when true
        public float Volume = 0.8f;
        // second build: parts of Volume, 0..1
        public float MusicVolume = 0.7f, VoiceVolume = 1f, EffectsVolume = 1f;
        public bool Captions = true;
    }

    /// The hero now. CM.Save keeps it.
    public sealed class RunState
    {
        public GiftKind Gift; public Race Race; public int Life = 1, HeroLevel = 1, HeroXp;
        public string MissionId = "hearth.1";    // the mission that BattleStage plays when it is entered
        /// Not null = BattleStage goes on from here instead of beginning the mission. It takes it and sets it to null.
        public BattleSnapshot Resume;
    }

    /// Filled once by CM.App. Modules read it and never look for each other.
    public sealed class Services
    {
        public IHands Hands; public IPlayerRig Rig; public IValleyWorld World; public IArt Art;
        public IGameAudio Audio; public ICaptions Captions; public GameSettings Settings = new GameSettings();
        public RunState Run = new RunState();
        /// Save, leave, choose a mission. Null in tests of a single package without Fakes.
        public IGameFlow Flow;
    }
}
