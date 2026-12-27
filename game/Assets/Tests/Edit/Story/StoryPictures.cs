// Pictures of the scenes with the real models and the real valley, for a person or a picture-reading agent to look at:
// artifacts/shots/story-*.png. CM.Art and CM.World are found by name, so this package needs no reference to them.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CM.Contracts;
using CM.Core;
using CM.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace CM.Tests.StoryTests
{
    public class StoryPictures
    {
        StoryBot bot;
        IReadOnlyList<IStage> stages;
        HashSet<GameObject> before;
        readonly HandView[] views = new HandView[2];
        readonly List<Light> strange = new List<Light>();
        AmbientMode mode; Color ambient; Material sky; bool fog;

        [SetUp]
        public void Begin()
        {
            before = new HashSet<GameObject>(Roots());
            mode = RenderSettings.ambientMode; ambient = RenderSettings.ambientLight; sky = RenderSettings.skybox; fog = RenderSettings.fog;
            // The empty scene of the editor has a sun of its own. The game has none in the bedroom.
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude)) { l.enabled = false; strange.Add(l); }
            var s = Fakes.Make();
            s.Art = new ArtThatIsThere((IArt)Factory("CM.Art.ArtFactory, CM.Art").Invoke(null, null));
            s.World = (IValleyWorld)Factory("CM.World.WorldFactory, CM.World").Invoke(null, new object[] { s });
            var fake = (FakeHands)s.Hands;
            var posed = new PosedHands();
            s.Hands = posed;
            bot = new StoryBot(s, fake);
            posed.Fill(bot);
            bot.Rig.Camera.fieldOfView = 74;
            foreach (Side side in new[] { Side.Left, Side.Right })
            {
                HandView v = HandView.Create(bot.Rig.Root).AsHero(side);
                v.Show(side == Side.Left ? posed.Left : posed.Right, s.Art, ArtIds.Hand(side, GiftKind.None));
                views[(int)side] = v;
            }
            stages = StoryStages.Create();
        }

        static MethodInfo Factory(string type) => Type.GetType(type, true).GetMethod("Create", BindingFlags.Static | BindingFlags.Public);

        /// While CM.Art is not complete, a missing model is not drawn: its pink cube would cover the picture.
        sealed class ArtThatIsThere : IArt
        {
            readonly IArt art; readonly FakeArt none = new FakeArt(); readonly HashSet<string> told = new HashSet<string>();
            public ArtThatIsThere(IArt art) { this.art = art; }
            public IReadOnlyList<string> AllIds => art.AllIds;
            public GameObject Create(string id, Transform parent)
            {
                if (art.AllIds.Any(x => x == id || x.StartsWith(id + "."))) return art.Create(id, parent);
                if (told.Add(id)) Debug.Log("CM STORY PICTURE without " + id);
                GameObject go = none.Create(id, parent);
                foreach (var r in go.GetComponentsInChildren<Renderer>()) UnityEngine.Object.DestroyImmediate(r);
                return go;
            }
            public void SetUnitAnimation(GameObject unit, Activity activity, float phase01, Team team, float hitFlash01) => art.SetUnitAnimation(unit, activity, phase01, team, hitFlash01);
        }

        /// The hands of the bot, but with fingers and a wrist.
        sealed class PosedHands : IHands
        {
            StoryBot bot;
            public IHand Left { get; private set; }
            public IHand Right { get; private set; }
            public void Fill(StoryBot b) { bot = b; Left = new PosedHand(Side.Left, b); Right = new PosedHand(Side.Right, b); }
            public Vector2 Turn => bot.Hands.Turn; public Vector2 Move => bot.Hands.Move; public int HeightStep => 0;
            public bool MenuDown => false; public bool SkipHeld => bot.Hands.SkipHeld;
        }

        /// The fake hand of the bot with fingers.
        sealed class PosedHand : IHand
        {
            readonly Side side; readonly StoryBot bot; readonly GhostHand bones;
            public static float Curl = 0.35f;
            public PosedHand(Side side, StoryBot bot) { this.side = side; this.bot = bot; bones = new GhostHand(side); }
            FakeHand Now => side == Side.Left ? bot.Hands.LeftHand : bot.Hands.RightHand;
            public Side Side => side;
            public HandSourceKind Source => HandSourceKind.Script;
            public bool Tracked => true;
            public Pose Palm => Now.Palm;
            public Vector3 PinchPoint => Now.PinchPoint;
            public Ray Aim => Now.Aim;
            public float Pinch => Now.PinchHeld ? 1 : 0;
            public bool PinchHeld => Now.PinchHeld; public bool PinchDown => false; public bool PinchUp => false;
            public bool GripHeld => false; public bool GripDown => false; public bool GripUp => false;
            public PowerPose Pose => PowerPose.None;
            public Vector3 PalmSpeedReal => Vector3.zero;
            public Pose Joint(HandJoint joint) { bones.Set(Now.Palm, Curl, Now.PinchHeld ? 1 : 0, bot.Rig.Scale); return bones.Joint(joint); }
            public void Pulse(float strength, float seconds) { Now.Pulse(strength, seconds); }
        }

        [TearDown]
        public void End()
        {
            foreach (var l in strange) if (l != null) l.enabled = true;
            strange.Clear();
            bot.Close();
            foreach (var go in Roots()) if (!before.Contains(go)) UnityEngine.Object.DestroyImmediate(go);
            RenderSettings.ambientMode = mode; RenderSettings.ambientLight = ambient; RenderSettings.skybox = sky; RenderSettings.fog = fog;
        }

        static IEnumerable<GameObject> Roots() => UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
        IStage Stage(string id) => stages.First(x => x.Id == id);

        /// Looks at a place from the eyes of the player and saves the picture. The head is put back afterwards.
        void Shot(string name, Vector3? lookAt = null, float view = 74, bool still = true)
        {
            Transform head = bot.Rig.Head;
            Quaternion turn = head.localRotation;
            if (lookAt.HasValue) head.rotation = Quaternion.LookRotation(lookAt.Value - head.position);
            if (lookAt.HasValue && bot.Rig.Level == ViewLevel.Human && !still) bot.Run(0.7f);     // the chair turns with him
            bot.Rig.Camera.fieldOfView = view;
            // Edit mode has no Update and LateUpdate: models that move by themselves and the hands get their turn here.
            foreach (var b in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude))
            {
                if (b == null || b.GetType().Namespace == null || !b.GetType().Namespace.StartsWith("CM.")) continue;
                foreach (string m in new[] { "Update", "LateUpdate" })
                    b.GetType().GetMethod(m, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null, Type.EmptyTypes, null)?.Invoke(b, null);
            }
            // A whole test is one frame for the editor, and skinned models are bent only once in a frame if this is not set.
            foreach (var k in UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude)) k.forceMatrixRecalculationPerRender = true;
            Shots.Save(bot.Rig.Camera, "story-" + name, 1440, 900);
            head.localRotation = turn;
        }

        [Test]
        public void Room()
        {
            var stage = Stage(StageIds.Fitting);
            bot.Enter(stage); bot.Run(2.5f);
            Shot("S0-fitting", bot.Rig.Head.position + new Vector3(0, -0.35f, 1));
            Shot("S0-sliders", new Vector3(0, bot.Rig.Head.position.y - 0.7f, 0.92f), 30);
            stage.Exit();

            stage = Stage(StageIds.Room);
            bot.Enter(stage);
            Vector3 photo = default;
            bot.Until(() => StoryStages.TryGetTarget("room.photo", out photo) && bot.Age > 7, 20);
            Shot("S1-photo", photo + Vector3.down * 0.1f, still: false);
            Shot("S1-desk", new Vector3(0, 1f, 1.8f), still: false);
            Shot("S1-bed", new Vector3(-1.6f, 0.7f, -0.6f), still: false);
            Shot("S1-door", new Vector3(0.2f, 0.9f, -1.8f), still: false);
            stage.Exit();

            stage = Stage(StageIds.TenYears);
            bot.Enter(stage);
            bot.HandTo(Target("room.mouse")); bot.Tick(); bot.Rest(); bot.Run(1.5f);
            Shot("S2-title", new Vector3(0, 0.95f, 1.8f), still: false);
            bot.Click(); bot.Run(0.75f);
            Shot("S2-first-battle-day", new Vector3(0, 0.95f, 1.8f));
            Shot("S2-first-battle-screen", GameObject.Find("room.monitor").transform.position + Vector3.up * 0.3f, 32);
            for (int i = 1; i < 6; i++) { bot.Click(); bot.Run(2.2f); }
            bot.Run(9);
            Shot("S2-ten-years-later", new Vector3(0, 0.95f, 1.8f), still: false);
            Shot("S2-screen", GameObject.Find("room.monitor").transform.position + Vector3.up * 0.3f, 32);
            Shot("S2-floor", new Vector3(-0.7f, 0.1f, 0.2f), still: false);
            Shot("S2-photo-dust", photo, 50, still: false);
            bot.Until(() => stage.Done, 60); stage.Exit();

            stage = Stage(StageIds.Update);
            bot.Enter(stage); bot.Run(4);
            Shot("S3-bar", new Vector3(0, 0.95f, 1.8f), 40, still: false);
            bot.Run(6);
            Shot("S3-play", new Vector3(0, 0.95f, 1.8f), still: false);
            bot.Take("room.play"); bot.Until(() => stage.Done, 30); stage.Exit();

            stage = Stage(StageIds.Drink);
            bot.Enter(stage); bot.Run(1);
            Shot("S4-from-chair", Target("room.fridge"), still: false);
            bot.Take("room.fridge"); bot.Take("room.handle"); bot.Run(1);
            Shot("S4-fridge-open", Target("room.can"));
            bot.Take("room.can");
            stage.Exit();

            stage = Stage(StageIds.HeartAttack);
            bot.Enter(stage);
            PosedHand.Curl = 0.55f;
            Vector3 low = bot.Rig.Head.position + new Vector3(0.12f, -0.36f, 0.42f);
            bot.Right.Palm = new Pose(low, Quaternion.LookRotation(new Vector3(-0.3f, 0.1f, 1), new Vector3(0.8f, 0.5f, 0)));
            bot.Run(5);
            Shot("S5-can-in-hand", new Vector3(0, 0.95f, 1.6f));
            bot.Until(() => bot.Audio.Played.Contains("room.can"), 10);
            Shot("S5-can-falls", new Vector3(0, 0.75f, 1.6f));
            bot.Until(() => stage.Done, 20);
            Shot("S5-end", new Vector3(0, 0.95f, 1.6f));
            stage.Exit();

            // He looks at the monitor, so the sight closes around it.
            Vector3 screen = GameObject.Find("room.monitor").transform.position + Vector3.up * 0.3f;
            bot.Rig.Head.rotation = Quaternion.LookRotation(screen - bot.Rig.Head.position);
            stage = Stage(StageIds.Dark);
            bot.Enter(stage);
            bot.Until(() => bot.Audio.Said.Contains("thought.0"), 10); bot.Run(1.5f);
            Shot("S6-first-thought", screen);
            bot.Until(() => bot.Audio.Said.Contains("thought.1"), 20); bot.Run(4);
            Shot("S6-second-thought", screen);
            bot.Until(() => bot.Audio.Said.Contains("thought.2"), 20); bot.Run(2);
            Shot("S6-third-thought", screen);
            bot.Until(() => stage.Done, 20);
            PosedHand.Curl = 0.35f;
            stage.Exit();
        }

        static Vector3 Target(string id) { Assert.IsTrue(StoryStages.TryGetTarget(id, out Vector3 p), id); return p; }

        [Test]
        public void Letters()
        {
            var stage = Stage(StageIds.Letters);
            bot.Enter(stage); bot.Run(14f);
            Shot("S7-letters");
            bot.Until(() => stage.Done, 20);
            Shot("S7-stars");
            stage.Exit();
            stage = Stage(StageIds.Goddess);
            bot.Enter(stage); bot.Run(3.2f);
            Shot("S8-first-light");
            bot.Run(5);
            Shot("S8-awake");
        }

        [Test]
        public void Goddess()
        {
            var stage = Stage(StageIds.Goddess);
            bot.Enter(stage);
            Vector3 head = bot.Rig.Head.position;
            foreach (Side side in new[] { Side.Left, Side.Right })
            {
                var h = side == Side.Left ? bot.Hands.LeftHand : bot.Hands.RightHand;
                Vector3 p = head + Look2(118) * 0.42f + Look2(208) * (side == Side.Left ? -0.17f : 0.17f) + Vector3.down * 0.3f;
                h.Palm = new Pose(p, Quaternion.LookRotation(Look2(118) + Vector3.up * 0.3f, Vector3.up - Look2(118) * 0.3f));
            }
            bot.Run(9);
            Shot("S8-ysmere", head + Look2(100) * 3 + Vector3.up * 0.1f);
            Shot("S8-village", head + Look2(150) * 30 + Vector3.down * 8);
            Shot("S8-banners", head + Look2(25) * 6 + Vector3.down * 0.2f);
            Shot("S8-hands", head + Look2(118) * 0.5f + Vector3.down * 0.35f);
            Shot("S8-behind", head + Look2(298) * 6 + Vector3.down * 0.4f);
            bot.Until(() => bot.Audio.Said.Contains("g.level"), 60); bot.Run(8.1f);
            Shot("S8-ghost-hand", head + Look2(128) * 9 + Vector3.down * 4);
            bot.DrawLine(new Vector2(37, 110), new Vector2(46, 117)); bot.Run(2);
            Shot("S8-soldiers-walk", head + Look2(120) * 12 + Vector3.down * 4, 55);
            bot.Until(() => bot.Audio.Played.Count(x => x == "unit.hello") == 2, 30); bot.Run(0.9f);
            Shot("S8-salute", head + Look2(115) * 12 + Vector3.down * 4, 40);
            bot.Until(() => bot.Audio.Said.Contains("g.fading"), 30); bot.Run(1);
            Shot("S8-dying", head + Look2(60) * 30);
            bot.Until(() => bot.Audio.Said.Contains("g.failed"), 60); bot.Run(1);
            Shot("S8-failed", head + Look2(50) * 6);
            bot.Until(() => bot.Audio.Said.Contains("goddess.owner"), 60); bot.Run(2);
            Shot("S8-kneels", head + Look2(97) * 3 + Vector3.down * 0.15f, 60);
        }

        static Vector3 Look2(float yaw) => Quaternion.Euler(0, yaw, 0) * Vector3.forward;

        [Test]
        public void GiftsAndRaces()
        {
            var stage = Stage(StageIds.Gifts);
            bot.Enter(stage);
            Vector3 head = bot.Rig.Head.position, down = head + Look2(118) * 1.3f + Vector3.down * 0.45f;
            bot.Until(() => StoryStages.TryGetTarget("gift.1", out _), 30); bot.Run(1);
            Shot("S9-seven-lights", down, 90);
            float[] at = { 2.0f, 3.6f, 3.4f, 1.6f, 2.8f, 3.6f, 2.4f };
            for (int i = 1; i <= 7; i++)
            {
                Vector3 p = Target("gift." + i);
                bot.HandTo(p); bot.Tick(); bot.Rest(); bot.Run(at[i - 1]);
                Shot("S9-gift-" + i, head + Look2(121) * 14 + Vector3.down * 5.5f, 45);
                if (i == 1 || i == 4 || i == 7) { bot.HandTo(p); bot.Run(0.5f); bot.Rest(); bot.Tick(); Shot("S9-stone-" + i, p, 45); }
                bot.Run(5);
            }
            bot.HandTo(Target("gift.4")); bot.Tick(); bot.Right.PinchHeld = true; bot.Run(1);
            Shot("S9-hold", Target("gift.4"), 45);
            bot.Run(0.6f); bot.Right.PinchHeld = false; bot.Run(1.1f);
            Shot("S9-into-the-hands", down, 80);
            bot.Until(() => stage.Done, 40); stage.Exit();

            stage = Stage(StageIds.Race);
            bot.Enter(stage); bot.Run(7);
            Shot("S10-races", head + Look2(118) * 2 + Vector3.down * 0.2f, 80);
            bot.Take("race.hearthfolk", 1.2f); bot.Until(() => stage.Done, 20); stage.Exit();
        }

        [Test]
        public void AboveAndEnd()
        {
            var stage = Stage(StageIds.AboveTheWorld);
            bot.Enter(stage); bot.Until(() => bot.Rig.Level == ViewLevel.Command, 20); bot.Run(3);
            Vector3 eyes = bot.Rig.Head.position;
            Shot("S11-shrine-and-valley", eyes + bot.Rig.Root.forward * 30 + Vector3.down * 24);
            Shot("S11-shrine-near", new Vector3(30, 9, 118), 30);
            bot.Until(() => bot.Audio.Played.Contains("room.heart"), 20); bot.Run(0.1f);
            Shot("S11-heart", new Vector3(60, 8, 60), 50);
            bot.Until(() => StoryStages.TryGetTarget("above.village", out _), 30); bot.Run(1.5f);
            Shot("S11-light", new Vector3(60, 14, 60));
            bot.Take("above.village"); bot.Until(() => stage.Done, 10); stage.Exit();
            // No battle here: the scene is started alone, with the first morning.
            StoryStages.Clear(bot.S);
            stage = Stage(StageIds.End);
            StoryStages.Result = new MissionNumbers { Seconds = 1031, Lives = 2, Level = 4, RaidersBeaten = 41, SoldiersLost = 9, Villagers = 14, Buildings = 11 };
            bot.S.Run.Gift = GiftKind.DivineBulwark; bot.S.Run.Life = 2;
            bot.Enter(stage); bot.Run(2.5f);
            Shot("S13-wave", bot.Rig.Head.position + bot.Rig.Root.forward * 30 + Vector3.down * 20);
            bot.Until(() => StoryStages.TryGetTarget("end.rest", out _), 60); bot.Run(1);
            Shot("S13-numbers", Target("end.rest") + Vector3.up * 11);
        }

        /// The scenes between the missions.
        [Test]
        public void Between()
        {
            var later = StoryStages.CreateLater();
            IStage Later(string id) => later.First(x => x.Id == id);
            Vector3 Front(float up) => bot.Rig.Head.position + Look2(121) * 2 + Vector3.up * up;
            CampaignProgress p = bot.S.Flow.Progress;
            bot.S.Run.Gift = GiftKind.StormSovereign;

            StoryStages.Title = new TitleInfo { CanContinue = true };
            var stage = Later(StageIds.Title);
            bot.Enter(stage); bot.Run(2);
            Shot("T-title-dark", bot.Rig.Head.position + new Vector3(0, -0.15f, 1.5f));
            stage.Exit();
            StoryStages.Title = new TitleInfo { StoryDone = true, CanContinue = true, Where = "The Walking Wood, 12:31, life 2", Note = GameText.Get("t.older") };
            bot.Enter(stage); bot.Run(2);
            Shot("T-title", Front(-0.1f));
            stage.Exit();

            p.AddWin("hearth.1", 2, 900); p.AddWin("liraen.1", 1, 900);
            stage = Later(StageIds.Missions);
            bot.Enter(stage); bot.Run(3);
            Shot("T-campaigns", bot.Rig.Head.position + Look2(118) * 2 + Vector3.down * 0.15f, 80);
            bot.Take("campaign.hearth", 0.9f); bot.Run(2.5f);
            bot.HandTo(Target("mission.hearth.2")); bot.Run(0.6f);
            Shot("T-missions", bot.Rig.Head.position + Look2(118) * 2 + Vector3.down * 0.5f, 90);
            Shot("T-mission-near", Target("mission.hearth.2"), 45);
            bot.Rest(); stage.Exit();

            stage = Later(StageIds.Between);
            bot.S.Run.MissionId = "hearth.1";
            bot.Enter(stage); bot.Run(3);
            Shot("T-between", Front(-0.1f));
            stage.Exit();

            stage = Later(StoryStages.Arrive);
            foreach (MissionData m in MissionBook.All)
            {
                bot.S.Run.MissionId = m.Id;
                bot.Enter(stage); bot.Run(2.5f);
                Shot("T-arrive-" + m.Id, bot.Rig.Head.position + bot.Rig.Root.forward * 30 + Vector3.down * 15);
                stage.Exit();
            }
            stage = Later(StoryStages.Won);
            bot.S.Run.MissionId = "gorrak.1"; bot.S.Run.Life = 2;
            StoryStages.Result = null;
            bot.Enter(stage); bot.Until(() => StoryStages.TryGetTarget("won.on", out _), 40); bot.Run(1);
            Shot("T-won", bot.Rig.Head.position + bot.Rig.Root.forward * 30 + Vector3.down * 5);
            stage.Exit();
        }

        [Test]
        public void ReturnByDeath()
        {
            ISim sim = SimFactory.Create(new MatchSetup());
            var moments = new List<ISim>();
            for (int i = 0; i < 3; i++) { for (int k = 0; k < 1500; k++) sim.Step(); moments.Add(sim.Copy()); }
            bot.S.World.Show("hearthmere", sim.Map);
            (bot.S.World as IValleyMood)?.SetNodes(sim.Nodes);
            bot.Rig.Blink(new Vector3(66, 0, 26), 0, ViewLevel.Command);
            bot.Rig.Head.localRotation = Quaternion.Euler(34, 0, 0);
            var scene = new ReturnScene(3, 1) { Moments = moments, Hall = new Vector3(60, 3, 60) };
            bot.Enter(scene); bot.Run(1.7f);
            Shot("R-sight-closes");
            Vector3 p = default;
            bot.Until(() => StoryStages.TryGetTarget("anchor.2", out p), 30); bot.Run(0.6f);
            bot.HandTo(p); bot.Tick(); bot.Run(0.5f);
            Shot("R-anchors", bot.Rig.Head.position + bot.Rig.Root.forward * 30 + Vector3.down * 2);
            scene.Exit();
        }
    }
}
