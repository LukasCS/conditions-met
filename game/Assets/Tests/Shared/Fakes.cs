// Fake services for the edit mode tests of one package. They need no other package.
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.Tests
{
    public static class Fakes
    {
        /// All services filled. Call Object.DestroyImmediate(((FakeRig)s.Rig).Root.gameObject) at the end of the test.
        public static Services Make() => new Services
        {
            Hands = new FakeHands(), Rig = new FakeRig(), World = new FakeWorld(), Art = new FakeArt(), Audio = new FakeAudio(), Captions = new FakeCaptions(), Flow = new FakeFlow()
        };
    }

    public sealed class FakeHand : IHand
    {
        public FakeHand(Side side) { Side = side; }
        public Side Side { get; }
        public HandSourceKind Source { get; set; } = HandSourceKind.Script;
        public bool Tracked { get; set; } = true;
        public Pose Palm { get; set; } = UnityEngine.Pose.identity;
        public Vector3 PinchPoint { get; set; }
        public Ray Aim { get; set; }
        public float Pinch { get; set; }
        public bool PinchHeld { get; set; }
        public bool PinchDown { get; set; }
        public bool PinchUp { get; set; }
        public bool GripHeld { get; set; }
        public bool GripDown { get; set; }
        public bool GripUp { get; set; }
        public PowerPose Pose { get; set; }
        public Vector3 PalmSpeedReal { get; set; }
        public int Pulses;
        public Pose Joint(HandJoint joint) => Palm;
        public void Pulse(float strength, float seconds) { Pulses++; }
    }

    /// Values stay until the test changes them. Nothing is reset after a frame.
    public sealed class FakeHands : IHands, IHandGestures, IPeopleHands
    {
        public readonly FakeHand LeftHand = new FakeHand(Side.Left), RightHand = new FakeHand(Side.Right);
        public IHand Left => LeftHand;
        public IHand Right => RightHand;
        public Vector2 Turn { get; set; }
        public Vector2 Move { get; set; }
        public int HeightStep { get; set; }
        public bool MenuDown { get; set; }
        public bool SkipHeld { get; set; }

        public Side GestureSide = Side.Right;
        public Vector3? Wind, Meteor;
        public bool Heal, Sweep;
        public bool ClearSelectionDown { get; set; }
        public bool BuildPalmOpen { get; set; }
        public bool WindThrown(Side side, out Vector3 direction) { direction = Wind ?? default; return side == GestureSide && Wind.HasValue; }
        public bool MeteorStruck(Side side, out Vector3 point) { point = Meteor ?? default; return side == GestureSide && Meteor.HasValue; }
        public bool HealHeld(Side side) => side == GestureSide && Heal;
        public bool SweepHeld(Side side) => side == GestureSide && Sweep;

        public Vector3? Stamp, Finger, Pull, Throw, Seed, Banner;
        bool Point(Side side, Vector3? value, out Vector3 point) { point = value ?? default; return side == GestureSide && value.HasValue; }
        public bool StampDown(Side side, out Vector3 point) => Point(side, Stamp, out point);
        public bool FingerDraws(Side side, out Vector3 point) => Point(side, Finger, out point);
        public bool PulledUp(Side side, out Vector3 point) => Point(side, Pull, out point);
        public bool Threw(Side side, out Vector3 velocity) => Point(side, Throw, out velocity);
        public bool SeedFalls(Side side, out Vector3 point) => Point(side, Seed, out point);
        public bool BannerHeld(Side side, out Vector3 point) => Point(side, Banner, out point);
    }

    public sealed class FakeRig : IPlayerRig
    {
        static readonly float[] Scales = { 1, 20, 30, 100 }, EyeHeights = { 1.7f, 15, 33, 130 };

        public FakeRig()
        {
            Root = new GameObject("FakeRig").transform;
            Head = new GameObject("Head").transform;
            Head.SetParent(Root, false);
            Camera = Head.gameObject.AddComponent<Camera>();
            Camera.farClipPlane = 7000;
            Blink(Vector3.zero, 0, ViewLevel.Human);
            Blinks = 0;
        }

        public int Blinks;
        public float Darkness, Vignette;
        public Transform Root { get; }
        public Transform Head { get; }
        public Camera Camera { get; }
        public float Scale => Scales[(int)Level];
        public ViewLevel Level { get; private set; }
        public bool IsFlat { get; set; } = true;
        public bool InputLocked { get; set; }

        public void Blink(Vector3 groundPoint, float yawDeg, ViewLevel level)
        {
            Blinks++;
            Level = level;
            Root.SetPositionAndRotation(groundPoint, Quaternion.Euler(0, yawDeg, 0));
            Root.localScale = Vector3.one * Scale;
            Head.localPosition = Vector3.up * (EyeHeights[(int)level] / Scale);
            Camera.nearClipPlane = 0.08f * Scale;
        }

        public void SetDarkness(float amount) { Darkness = amount; }
        public void SetVignette(float amount) { Vignette = amount; }
    }

    /// Uses the heights of the shown map and draws nothing.
    public sealed class FakeWorld : IValleyWorld, IValleyMood, IValleyWeather
    {
        public string Shown = "";
        public IValleyMap Map;
        public int NodeCalls, Gusts, ColourWaves;
        public float Hour, SunCover, Fading;

        public void Show(string valleyId, IValleyMap map) { Shown = valleyId; Map = map; }
        public void Hide() { Shown = ""; }
        public Vector3 ToWorld(V2 p) => new Vector3(p.X, Map == null ? 0 : Map.HeightAt(p.X, p.Z), p.Z);
        public V2 ToSim(Vector3 world) => new V2(world.x, world.z);

        public bool RayToGround(Ray ray, out Vector3 point)
        {
            point = default;
            for (float t = 0; t < 1000; t += 0.25f)
            {
                Vector3 p = ray.GetPoint(t);
                float ground = Map == null ? 0 : Map.HeightAt(p.x, p.z);
                if (p.y > ground) continue;
                point = new Vector3(p.x, ground, p.z);
                return true;
            }
            return false;
        }

        public void SetNodes(IReadOnlyList<NodeState> nodes) { NodeCalls++; }
        public void SetHour(float hour01) { Hour = hour01; }
        public void SetSunCover(float amount01) { SunCover = amount01; }
        public void SetFading(float amount01) { Fading = amount01; }
        public void StartColourWave(Vector3 from) { ColourWaves++; }
        public void Gust(Vector3 origin, Vector3 direction, float radius) { Gusts++; }
        public WeatherKind Weather; public float WeatherAmount, Day;
        public void SetWeather(WeatherKind kind, float amount01) { Weather = kind; WeatherAmount = amount01; }
        public void SetDay(float hour) { Day = hour; }
    }

    /// Every model is a cube with the id as its name. Hands get their 26 joint objects.
    public sealed class FakeArt : IArt
    {
        public readonly List<string> Created = new List<string>();
        public readonly Dictionary<GameObject, float> Flash = new Dictionary<GameObject, float>();      // the last flash of a hit of each model
        public IReadOnlyList<string> AllIds => ArtIds.All;

        public GameObject Create(string id, Transform parent)
        {
            Created.Add(id);
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = id;
            go.transform.SetParent(parent, false);
            if (id.StartsWith("hand."))
                foreach (string joint in System.Enum.GetNames(typeof(HandJoint))) new GameObject(joint).transform.SetParent(go.transform, false);
            return go;
        }

        public void SetUnitAnimation(GameObject unit, Activity activity, float phase01, Team team, float hitFlash01) { Flash[unit] = hitFlash01; }
    }

    /// Speaking stays false, so a test does not wait. Say returns the time that DESIGN.md 12.4 gives for a line without a voice file.
    public sealed class FakeAudio : IGameAudio, IGameMusic
    {
        public readonly List<string> Played = new List<string>(), Said = new List<string>();
        public readonly Dictionary<string, float> Loops = new Dictionary<string, float>();
        public bool Speaking { get; set; }
        public void Play(string id, Vector3 position, float volume = 1f) { Played.Add(id); }
        public void SetLoop(string id, bool on, float volume = 1f) { if (on) Loops[id] = volume; else Loops.Remove(id); }
        public float Say(string lineId) { Said.Add(lineId); return 0.06f * GameText.Get(lineId).Length + 1.2f; }
        public string Music = ""; public float War;
        public void SetMusic(string theme, float war01) { Music = theme; War = war01; }
        public void StopMusic() { Music = ""; }
    }

    /// Keeps a save in memory. The real one is CM.Save.SaveStore; a test gives it a file of its own, never the one of the player.
    public sealed class FakeSaveStore : ISaveStore
    {
        public SaveGame Kept; public SaveState State = SaveState.Good; public bool Full;
        public bool Write(SaveGame save) { if (Full) return false; Kept = save; State = SaveState.Good; return true; }
        public SaveGame Read(out SaveState state) { state = Kept == null ? SaveState.None : State; return state == SaveState.Damaged ? null : Kept; }
        public bool Exists => Kept != null;
        public void Delete() { Kept = null; }
    }

    /// Remembers what was asked for and does nothing.
    public sealed class FakeFlow : IGameFlow
    {
        public readonly List<string> Calls = new List<string>();
        public CampaignProgress Progress { get; } = new CampaignProgress();
        public bool CanSave { get; set; } = true;
        public bool CanContinue { get; set; }
        public bool Save() { Calls.Add("save"); return CanSave; }
        public void Leave() { Calls.Add("leave"); }
        public void Restart() { Calls.Add("restart"); }
        public void Play(string missionId) { Calls.Add("play " + missionId); }
        public void Continue() { Calls.Add("continue"); }
        public void SettingsChanged() { Calls.Add("settings"); }
    }

    public sealed class FakeCaptions : ICaptions
    {
        public readonly List<string> Shown = new List<string>();
        public void Show(string text, float seconds) { Shown.Add(text); }
        public void Clear() { }
    }
}
