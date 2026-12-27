// The start of the game: settings, services, the order of the scenes, and what happens when the Hall falls (DESIGN.md 8, 15.5).
using System;
using System.Collections.Generic;
using CM.Art;
using CM.Audio;
using CM.Battle;
using CM.Contracts;
using CM.Core;
using CM.Player;
using CM.Save;
using CM.Story;
using CM.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CM.App
{
    public sealed class GameApp : MonoBehaviour
    {
        readonly List<IStage> stages = new List<IStage>();
        readonly List<string> visited = new List<string>();
        int index = -1;
        GiftKind shownGift;
        SettingsFile settings;
        PlayerRig rig;
        bool paused, goesOnAnyway;
        float opening;                           // the eyes open again after the dark of the title
        bool ModelsReady => !(Services.Art is IArtReady art) || art.Ready;

        public Services Services { get; private set; }
        public AppOptions Options { get; private set; }
        public BattleStage Battle { get; private set; }
        /// Campaigns, progress and saving.
        public CampaignFlow Flow { get; private set; }
        /// The dark between two lives, or null.
        public ReturnScene Returning { get; private set; }
        public ScriptRunner Script { get; private set; }
        public string StageId => index >= 0 && index < stages.Count ? stages[index].Id : "";
        public IReadOnlyList<string> Visited => visited;
        /// The last scene is over.
        public bool Ended => stages.Count > 0 && index >= stages.Count;
        /// Milliseconds that the scene needed in this frame, without drawing.
        public float StageMilliseconds { get; private set; }
        readonly System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch();

        void Start()
        {
            Options = AppOptions.Take();
            if (Application.isBatchMode) AudioListener.volume = 0;       // an automatic run is never heard
            settings = new SettingsFile(Options.SettingsFile);

            Services = new Services { Settings = settings.Load() };
            Services.Art = ArtFactory.Create();
            Services.Audio = AudioFactory.Create(Services);
            Services.Rig = RigFactory.Create(Options.Mode, Services.Settings);
            Services.Hands = HandsFactory.Create(Options.Mode, Services.Rig);
            Services.World = WorldFactory.Create(Services);
            rig = Services.Rig as PlayerRig;
            if (Services.Hands is PlayerHands hands) hands.Ground = ray => Services.World.RayToGround(ray, out Vector3 p) ? p : (Vector3?)null;
            foreach (Side side in new[] { Side.Left, Side.Right }) HandView.Create(Services.Rig.Root).AsHero(side);
            ShowHands();

            Battle = new BattleStage(SimFactory.Create);
            foreach (IStage s in StoryStages.Create())
            {
                if (s.Id == StageIds.End) stages.Add(Battle);
                stages.Add(s);
            }
            stages.AddRange(StoryStages.CreateLater());
            Services.Flow = Flow = new CampaignFlow(this, new SaveStore(Options.SaveFile), Options.SaveFile != "");
            if (Options.Dev) gameObject.AddComponent<DevKeys>().App = this;
            else if (Options.Mode == HandMode.Flat && !Application.isBatchMode) gameObject.AddComponent<DevKeys>().OnlyLook(this);

            string begin = Options.Start != "" ? Options.Start : Flow.FirstScene();
            int first = stages.FindIndex(s => s.Id == begin);
            EnterStage(Mathf.Max(0, first));
            if (Options.Mode == HandMode.Script) Script = new ScriptRunner(this);
            if (Options.Script != "") StartCoroutine(Script.RunFile(Options.Script));
        }

        void ShowHands()
        {
            shownGift = Services.Run.Gift;
            HandView.Of(Side.Left).Show(Services.Hands.Left, Services.Art, ArtIds.Hand(Side.Left, shownGift));
            HandView.Of(Side.Right).Show(Services.Hands.Right, Services.Art, ArtIds.Hand(Side.Right, shownGift));
        }

        // ---------------------------------------------------------------- scenes

        /// Leaves this scene and enters another one. Every scene makes its own world complete, so any order works.
        public void GoTo(string id)
        {
            int to = stages.FindIndex(s => s.Id == id);
            if (to < 0) throw new ArgumentException("There is no scene " + id);
            if (Returning != null) { Returning.Exit(); Returning = null; }
            LeaveStage();
            EnterStage(to);
        }

        /// The scene that follows (CampaignFlow.After).
        public void Next()
        {
            LeaveStage();
            string next = Flow.After(StageId);
            EnterStage(next == null ? stages.Count : stages.FindIndex(s => s.Id == next));
        }

        void LeaveStage()
        {
            if (index < 0 || index >= stages.Count) return;
            stages[index].Exit();
            if (stages[index] == Battle)
            {
                MissionNumbers n = MissionNumbers.From(Battle.Sim, Services.Run);
                n.RaidersBeaten = Battle.EnemiesBeaten; n.SoldiersLost = Mathf.Max(0, Battle.UnitsLost);
                StoryStages.Result = n;
            }
            settings.Save(Services.Settings);
        }

        void EnterStage(int to)
        {
            index = to;
            if (Ended) { End(); return; }
            // The people of the war stay for the scene of its victory: S13 needs the shrine of the story there too.
            bool victory = StageId == StoryStages.Won || StageId == StageIds.End && StoryStages.ShrineStands;
            if (stages[to] != Battle && !victory) Battle.Clear();
            if (stages[to] != Battle && !victory && StageId != StageIds.End) StoryStages.NotInBattle();
            visited.Add(StageId);
            Debug.Log("CM STAGE " + StageId);
            Flow.Entering(StageId);
            opening = 0;
            if (stages[to] == Battle)
            {
                BattleSnapshot resume = Services.Run.Resume;
                StoryStages.BeforeBattle(Services, resume != null ? resume.Now.Setup.ValleyId : MissionBook.Of(Services.Run.MissionId).ValleyId, resume != null);
                if (resume != null) { Services.Rig.SetDarkness(1); opening = OpenSeconds; }
            }
            stages[index].Enter(Services);
        }
        const float OpenSeconds = 0.8f;

        /// He leaves the game: it is dark, everything is put away, and the program closes.
        void End()
        {
            Debug.Log("CM GAME ENDED");
            Flow.Quit();
            Battle.Clear();
            StoryStages.Clear(Services);
            Services.World.Hide();
            Services.Rig.SetDarkness(1);
            if (Options.QuitAtEnd) Application.Quit(0);
        }

        // ---------------------------------------------------------------- every frame

        /// The shadow of the sun has two parts. Standing on the ground the near part is small and sharp. A giant has nothing near him:
        /// there the first part takes the whole fight, so that nobody is drawn into both.
        void FitShadows(bool back = false)
        {
            int level = back ? -1 : (int)Services.Rig.Level;
            if (level == shadowLevel || !(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset pipeline)) return;
            if (shadowLevel < 0) splitBefore = pipeline.cascade2Split;
            shadowLevel = level;
            pipeline.cascade2Split = level < 0 ? splitBefore : level == 0 ? 0.16f : level == 3 ? 0.9f : 0.55f;
        }
        int shadowLevel = -1; float splitBefore;

        void Update()
        {
            if (Options.QuitAfter > 0 && Time.realtimeSinceStartup > Options.QuitAfter) { Debug.Log("CM QUIT at " + StageId); Options.QuitAfter = 0; Application.Quit(0); }
            if (index < 0 || Ended) return;
            Pause(rig != null && rig.HeadsetAway);
            if (paused) return;
            settings.Tick(Services.Settings, Time.unscaledDeltaTime);
            FitShadows();
            if (Services.Run.Gift != shownGift) ShowHands();
            if (Flow.DoWish()) return;
            if (Returning != null) { GoBack(); return; }
            // Going on at once after the start of the program: it stays dark until the models are built, so that the first pictures of the war are not slow.
            if (opening > 0 && !ModelsReady) { Services.Rig.SetDarkness(1); return; }
            if (opening > 0) { opening = Mathf.Max(0, opening - Time.deltaTime); Services.Rig.SetDarkness(opening / OpenSeconds); }

            watch.Restart();
            stages[index].Tick(Time.deltaTime);
            StageMilliseconds = (float)watch.Elapsed.TotalMilliseconds;
            if (stages[index] == Battle && Battle.LifeEnded) { Fall(); return; }
            Flow.WarGoesOn(Time.unscaledDeltaTime);
            if (stages[index].Done) Next();
        }

        /// The headset was taken off: the war, the story and the sounds wait. Should the headset not know that it is worn, a pinch goes on.
        void Pause(bool away)
        {
            if (!away) goesOnAnyway = false;
            else if (Services.Hands.Left.PinchDown || Services.Hands.Right.PinchDown) goesOnAnyway = true;
            bool now = away && !goesOnAnyway;
            if (now == paused) return;
            paused = now;
            Debug.Log(paused ? "CM PAUSED, the headset is off" : "CM GOES ON");
            Time.timeScale = paused ? 0 : 1;
            AudioListener.pause = paused;
            Battle.Paused = paused;
            if (paused) Flow.SaveSoon();
        }

        /// The Hall has fallen, or he asked for it at the shrine: the dark, the sound, "conditions met", and the earlier moments.
        void Fall()
        {
            V2 hall = Battle.Sim.Heart;
            Debug.Log("CM STAGE " + StageIds.Return + " after life " + Services.Run.Life);
            Flow.Fell();
            Returning = new ReturnScene(Battle.Anchors.Count, Services.Run.Life)
            {
                Pictures = Battle.AnchorPictures, Moments = Battle.Anchors, Hall = Services.World.ToWorld(hall) + Vector3.up * 4
            };
            Returning.Enter(Services);
        }

        void GoBack()
        {
            Returning.Tick(Time.deltaTime);
            if (!Returning.Done) return;
            Returning.Exit();                       // it is dark until he is back
            Battle.ReturnTo(Returning.Chosen);
            Returning = null;
            Debug.Log("CM LIFE " + Services.Run.Life);
        }

        public void KeepSettings() => settings.Save(Services.Settings);

        void OnApplicationQuit()
        {
            if (Services == null) return;
            settings.Save(Services.Settings);
            if (!Ended) Flow?.Quit();
        }

        void OnDestroy() { if (Services?.Rig != null) FitShadows(true); if (paused) { Time.timeScale = 1; AudioListener.pause = false; } }

        // ---------------------------------------------------------------- pictures

        /// Saves what the player sees now.
        public string SavePicture(string name, int width = 1600, int height = 900)
        {
            string folder = Options.ShotsFolder, file = System.IO.Path.Combine(folder, name + ".png");
            System.IO.Directory.CreateDirectory(folder);
            Camera camera = Services.Rig.Camera;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            RenderTexture before = camera.targetTexture, active = RenderTexture.active;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
            pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            pixels.Apply();
            RenderTexture.active = active;
            camera.targetTexture = before;
            target.Release();
            Destroy(target);
            System.IO.File.WriteAllBytes(file, pixels.EncodeToPNG());
            Destroy(pixels);
            Debug.Log("CM SHOT " + file);
            return file;
        }
    }
}
