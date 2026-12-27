// The way through the campaigns: which scene comes next, what is kept and when, and where a save goes on (package 26).
// Everything that the menu in the war asks for (IGameFlow) happens after the frame in which it was asked.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CM.Battle;
using CM.Contracts;
using CM.Core;
using CM.Save;
using CM.Story;
using UnityEngine;

namespace CM.App
{
    public sealed class CampaignFlow : IGameFlow
    {
        public const float SaveEvery = 60, FirstSaveAfter = 2;

        readonly GameApp app;
        readonly SaveKeeper keeper;
        readonly Dictionary<Texture2D, Task<byte[]>> pictures = new Dictionary<Texture2D, Task<byte[]>>();
        Action wish;
        SaveGame kept;                          // what stands in the file, or is on its way to it
        string note = "";
        bool settingsFromTitle, winKept;
        float saveIn = FirstSaveAfter;
        string anchorsSeen = "";

        public CampaignFlow(GameApp app, ISaveStore store, bool active) { this.app = app; keeper = new SaveKeeper(store, active); }

        public CampaignProgress Progress { get; private set; } = new CampaignProgress();
        /// The story from the bedroom to the gifts was played to its end, now or before.
        public bool StoryDone { get; private set; }
        public SaveKeeper Keeper => keeper;
        /// Milliseconds that the last automatic save took from the frame.
        public float FrameMilliseconds { get; private set; }

        RunState Run => app.Services.Run;
        BattleStage Battle => app.Battle;
        bool InWar => app.StageId == StageIds.Battle && app.Returning == null && Battle.Sim != null;

        // ---------------------------------------------------------------- the first scene

        /// Reads the save. A damaged file only leads to a sentence on the title.
        public string FirstScene()
        {
            SaveGame save = keeper.Read(out SaveState state);
            if (state == SaveState.None) return StageIds.Fitting;
            Take(save, state);
            return StageIds.Title;
        }

        void Take(SaveGame save, SaveState state)
        {
            kept = save;
            note = state == SaveState.Damaged ? GameText.Get("t.damaged") : state == SaveState.Older ? GameText.Get("t.older") : "";
            if (save == null) return;
            Progress = Copy(save.Progress);
            StoryDone = save.StoryDone;
            Put(save.Run);
        }

        void Put(RunState r)
        {
            Run.Gift = r.Gift; Run.Race = r.Race; Run.HeroXp = Mathf.Max(0, r.HeroXp);
            Run.Life = Mathf.Max(1, r.Life); Run.HeroLevel = Mathf.Max(1, r.HeroLevel);
            Run.MissionId = MissionBook.Has(r.MissionId) ? r.MissionId : "hearth.1";
            Run.Resume = null;
        }

        void NewRun() => Put(new RunState());

        // ---------------------------------------------------------------- from scene to scene

        /// The scene after this one, or null when the game ends.
        public string After(string id)
        {
            switch (id)
            {
                case StageIds.Fitting: if (settingsFromTitle) { settingsFromTitle = false; return StageIds.Title; } return StageIds.Room;
                case StageIds.Race:
                    if (Run.MissionId == "hearth.1") return StageIds.AboveTheWorld;
                    StoryStages.FromStory = true;
                    return StoryStages.Arrive;
                case StageIds.AboveTheWorld: case StoryStages.Arrive: StoryDone = true; return StageIds.Battle;
                case StageIds.Battle: return Run.MissionId == "hearth.1" ? StageIds.End : StoryStages.Won;
                case StageIds.End: case StoryStages.Won: return StageIds.Between;
                case StageIds.Title: case StageIds.Missions: case StageIds.Between: return Chosen(id, StoryStages.Choice);
                default:
                    int i = 0;
                    while (i < StageIds.Story.Count && StageIds.Story[i] != id) i++;
                    return i + 1 < StageIds.Story.Count ? StageIds.Story[i + 1] : StageIds.Between;
            }
        }

        string Chosen(string id, SceneChoice choice)
        {
            switch (choice.Wish)
            {
                case Wish.Continue: return GoOn();
                case Wish.Begin: NewRun(); return StageIds.Fitting;
                case Wish.Missions: return StageIds.Missions;
                case Wish.Play: return Begin(choice.MissionId);
                case Wish.Settings: settingsFromTitle = true; return StageIds.Fitting;
                case Wish.Title: return StageIds.Title;
                case Wish.Quit: return null;
                default: return id == StageIds.Title ? CanContinue ? GoOn() : StageIds.Fitting : id == StageIds.Between ? StageIds.Missions : StageIds.Title;      // only the developer key
            }
        }

        /// A mission from its beginning, in the first life. The hero keeps his gift, his level and his XP.
        string Begin(string missionId)
        {
            MissionData m = MissionBook.Of(missionId);
            Run.MissionId = m.Id; Run.Race = m.Race; Run.Life = 1; Run.Resume = null;
            return StoryStages.Arrive;
        }

        /// Reads the file again and says where he was.
        string GoOn()
        {
            SaveGame save = keeper.Read(out SaveState state);
            Take(save, state);
            if (save == null) return StageIds.Title;
            if (save.Battle != null) { Run.Resume = save.Battle; return StageIds.Battle; }
            switch (save.StageId)
            {
                case StageIds.Battle: case StoryStages.Arrive: return StoryStages.Arrive;
                case StageIds.End: case StoryStages.Won: case StageIds.Between: case StageIds.Missions: return StageIds.Between;
                default:
                    foreach (string id in StageIds.Story) if (id == save.StageId && id != StageIds.Fitting) return id;
                    return save.StoryDone ? StageIds.Between : StageIds.Room;
            }
        }

        /// The scene is about to begin.
        public void Entering(string id)
        {
            bool story = false;
            foreach (string s in StageIds.Story) if (s == id && id != StageIds.End) story = true;
            // The title and the war have music, the first story has its silence.
            if (story && app.Services.Audio is IGameMusic music) music.StopMusic();

            if (id == StageIds.Title) StoryStages.Title = Title();
            if (id == StageIds.Battle) { winKept = false; saveIn = FirstSaveAfter; anchorsSeen = ""; return; }
            if (id == StageIds.Fitting || id == StageIds.Title || id == StageIds.Missions) return;
            // A new beginning only takes the place of a finished story when he has chosen his people.
            bool early = story && id != StageIds.AboveTheWorld;
            if (early && kept != null && kept.StoryDone) return;
            Keep(Now(id));
        }

        TitleInfo Title()
        {
            var info = new TitleInfo { StoryDone = StoryDone, CanContinue = CanContinue, Note = note };
            note = "";
            if (kept == null) return info;
            string name = GameText.Get(MissionBook.Of(MissionBook.Has(kept.Run.MissionId) ? kept.Run.MissionId : "hearth.1").NameId);
            string life = GameText.Get("t.life").ToLowerInvariant() + " " + kept.Run.Life;
            if (kept.Battle != null)
            {
                float t = kept.Battle.Now.Time;
                info.Where = $"{name}, {Mathf.FloorToInt(t / 60)}:{Mathf.FloorToInt(t % 60):00}, {life}";
            }
            else if (kept.StageId == StageIds.Battle || kept.StageId == StoryStages.Arrive) info.Where = name + ", " + life;
            else if (kept.StoryDone) info.Where = name + ", " + GameText.Get("t.won");
            return info;
        }

        // ---------------------------------------------------------------- keeping

        SaveGame Now(string id, BattleSnapshot war = null)
        {
            var save = new SaveGame { StageId = id, StoryDone = StoryDone, Progress = Copy(Progress), Battle = war };
            save.Run = new RunState { Gift = Run.Gift, Race = Run.Race, Life = Run.Life, HeroLevel = Run.HeroLevel, HeroXp = Run.HeroXp, MissionId = Run.MissionId };
            return save;
        }

        static CampaignProgress Copy(CampaignProgress p)
        {
            var c = new CampaignProgress { LastMission = p.LastMission };
            foreach (MissionRecord m in p.Won) c.Won.Add(new MissionRecord { Id = m.Id, Lives = m.Lives, Seconds = m.Seconds });
            return c;
        }

        void Keep(SaveGame save, Action finish = null)
        {
            if (!keeper.Active) return;
            kept = save;
            keeper.Write(save, finish);
        }

        /// The same as BattleStage.Snapshot, but the picture of a moment is packed only once, and in the background,
        /// so that a save takes no time from the frame. finish puts the packed pictures into it.
        BattleSnapshot War(ISim now, out Action finish)
        {
            var packed = new List<Task<byte[]>>();
            var war = new BattleSnapshot { Now = now, EnemiesBeaten = Battle.EnemiesBeaten, UnitsLost = Battle.UnitsLost };
            var still = new List<Texture2D>();
            for (int i = 0; i < Battle.Anchors.Count; i++)
            {
                Texture2D t = Battle.AnchorPictures[i];
                Task<byte[]> png = null;
                if (t != null)
                {
                    if (!pictures.TryGetValue(t, out png)) pictures[t] = png = Pack(t);
                    still.Add(t);
                }
                packed.Add(png);
                war.Moments.Add(new BattleMoment { Sim = Battle.Anchors[i], Number = Battle.AnchorNumbers[i] });
            }
            if (pictures.Count > still.Count)
                foreach (Texture2D old in new List<Texture2D>(pictures.Keys)) if (!still.Contains(old)) pictures.Remove(old);
            finish = () => { for (int i = 0; i < packed.Count; i++) war.Moments[i].Picture = packed[i]?.Result; };
            return war;
        }

        static Task<byte[]> Pack(Texture2D t)
        {
            byte[] raw = t.GetRawTextureData();
            var format = t.graphicsFormat; uint width = (uint)t.width, height = (uint)t.height;
            return Task.Run(() => ImageConversion.EncodeArrayToPNG(raw, format, width, height));
        }

        /// Every frame of the war.
        public void WarGoesOn(float seconds)
        {
            if (!InWar) return;
            if (Battle.Sim.Result == MatchResult.Won) { if (!winKept) Won(); return; }
            if (!CanSave) return;
            saveIn -= seconds;
            string anchors = string.Join(",", Battle.AnchorNumbers);
            if (anchors != anchorsSeen && anchorsSeen != "") saveIn = Mathf.Min(saveIn, 0.5f);       // a new moment to return to
            anchorsSeen = anchors;
            if (saveIn <= 0) SaveSoon();
        }

        /// The win counts from the moment of the victory, not from the end of the scene after it.
        void Won()
        {
            winKept = true;
            Progress.AddWin(Run.MissionId, Battle.Sim.Setup.Life, Battle.Sim.Time);
            StoryDone = true;
            Keep(Now(StoryStages.Won));
            Debug.Log("CM WON " + Run.MissionId + " in life " + Battle.Sim.Setup.Life);
        }

        /// In the background, for example when the headset is taken off.
        public void SaveSoon()
        {
            if (!keeper.Active || !InWar || !CanSave) return;
            saveIn = SaveEvery;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            Keep(Now(StageIds.Battle, War(Battle.Sim.Copy(), out Action finish)), finish);
            FrameMilliseconds = (float)watch.Elapsed.TotalMilliseconds;
        }

        /// He has died. That is kept at once: closing the game does not take a death back.
        public void Fell()
        {
            if (!keeper.Active || Battle.Anchors.Count == 0) return;
            ISim dead = Battle.Sim, next = Battle.Anchors[Battle.Anchors.Count - 1].Copy();
            next.KeepHero(dead.Player.HeroLevel, dead.Player.HeroXp, dead.Setup.Life + 1);
            SaveGame save = Now(StageIds.Battle, War(next, out Action finish));
            save.Run.Life = dead.Setup.Life + 1;
            Keep(save, finish);
            saveIn = FirstSaveAfter;
        }

        /// The program closes.
        public void Quit()
        {
            SaveSoon();
            keeper.Flush();
        }

        // ---------------------------------------------------------------- IGameFlow

        /// Does what was asked for in this frame. False = nothing was.
        public bool DoWish()
        {
            if (wish == null) return false;
            Action now = wish;
            wish = null;
            now();
            return true;
        }

        public bool CanSave => keeper.Active && InWar && Battle.Sim.Result == MatchResult.Running && !Battle.LifeEnded;

        public bool Save()
        {
            if (!CanSave) return false;
            saveIn = SaveEvery;
            SaveGame save = Now(StageIds.Battle, War(Battle.Sim.Copy(), out Action finish));
            if (!keeper.WriteNow(save, finish)) return false;
            kept = save;
            return true;
        }

        public void Leave() => wish = () => { SaveSoon(); app.GoTo(StageIds.Title); };
        public void Restart() => wish = () => { Run.Resume = null; app.GoTo(StoryStages.Arrive); };
        public void Play(string missionId) => wish = () => app.GoTo(Begin(missionId));
        public bool CanContinue => kept != null;
        public void Continue() => wish = () => app.GoTo(GoOn());
        public void SettingsChanged() => app.KeepSettings();
    }
}