// Assets/Game/Contracts/SecondContracts.cs
// What the packages of the second build need from each other. Who makes and who uses each part: docs/CONTRACTS_2.md.
// As in ExtraContracts.cs, the objects in Services implement the small interfaces:   if (services.Hands is IPeopleHands h) ...
// A package that is not ready yet simply lacks the interface, and the caller goes on without it. Only the lead changes this file.
using System;
using System.Collections.Generic;
using CM.Core;
using UnityEngine;

namespace CM.Contracts
{
    // ---------------------------------------------------------------- hands: CM.Player makes it, CM.Battle uses it

    /// What the hands of each people do (DESIGN 11.1). Every one works with tracked hands AND with Touch controllers, mouse and script.
    /// Points are in world space. "For one frame" = true exactly once for each gesture. CM.Battle decides whether it means anything now.
    public interface IPeopleHands
    {
        /// Dorrim, one frame: the fist or flat hand comes down quickly and stops at the ground. Never together with MeteorStruck.
        bool StampDown(Side side, out Vector3 point);
        /// Dorrim, while it lasts: the index finger alone is stretched and draws on the ground (controller: trigger and grip not held, B or Y held).
        bool FingerDraws(Side side, out Vector3 point);
        /// Liraen, one frame: the closed hand was pulled up sharply. Point = where the hand was closed (the foot of the tree).
        bool PulledUp(Side side, out Vector3 point);
        /// Gorrak, one frame: the closed hand was opened while it moved quickly. Velocity in real metres per second.
        bool Threw(Side side, out Vector3 velocity);
        /// Liraen, while it lasts: the hand is turned over or rubs its fingers, seeds fall. Point = straight below the hand on the ground.
        bool SeedFalls(Side side, out Vector3 point);
        /// Hearthfolk, while it lasts: the closed hand is held high like a pole. Point = below the hand on the ground.
        bool BannerHeld(Side side, out Vector3 point);
    }

    // ---------------------------------------------------------------- landscape: CM.World makes it, CM.Battle uses it

    public interface IValleyWeather
    {
        void SetWeather(WeatherKind kind, float amount01);
        /// The hour as in ISim.Hour: 0 sunrise, 1 morning, 2 midday, 3 evening, 4 night. IValleyMood.SetHour(0..1) stays for the story.
        void SetDay(float hour);
    }

    // ---------------------------------------------------------------- models: CM.Art makes it, CM.Battle uses it

    public interface IArtMotion
    {
        /// A building that rises, walks or settles. Phase 0..1: progress of Rising and Settling, step of Walking.
        void SetBuildingMotion(GameObject building, BuildingMotion motion, float phase01);
        /// An open gate. 0 = closed, 1 = open.
        void SetGate(GameObject gate, float open01);
    }

    /// The same object as IArt. The models are built in the background in the first seconds of the program.
    public interface IArtReady
    {
        /// True when every model is built. A war that begins earlier has slow pictures.
        bool Ready { get; }
    }

    // ---------------------------------------------------------------- music: CM.Audio makes it, CM.Battle and CM.Story use it

    public interface IGameMusic
    {
        /// Theme = "hearth", "liraen", "dorrim", "gorrak" (Peoples.Id), "title", "dark" or "goddess". War 0 = peace, 1 = fight; it fades by itself.
        void SetMusic(string theme, float war01);
        void StopMusic();
    }

    // ---------------------------------------------------------------- the game as a whole: CM.App makes it, CM.Battle and CM.Story use it

    /// What the menu in the war and the scenes between the missions can ask for. The change of scene happens after this frame.
    public interface IGameFlow
    {
        CampaignProgress Progress { get; }
        /// False while nothing can be saved, for example in the dark between two lives.
        bool CanSave { get; }
        /// Saves now. False = it did not work; the old save is still there.
        bool Save();
        /// Menu "Leave": saves, ends the war and goes to the title.
        void Leave();
        /// Begins the present mission again, in the same life.
        void Restart();
        void Play(string missionId);
        /// True when a usable save exists.
        bool CanContinue { get; }
        /// Goes on where the save was made, also in the middle of a valley.
        void Continue();
        /// After a change in Services.Settings by the menu: volume, seated ... are used and kept.
        void SettingsChanged();
    }

    [Serializable]
    public sealed class MissionRecord { public string Id = ""; public int Lives; public float Seconds; }

    /// How far the player is in the campaigns. Lists instead of a dictionary, so that JsonUtility can write it too.
    [Serializable]
    public sealed class CampaignProgress
    {
        public List<MissionRecord> Won = new List<MissionRecord>();
        public string LastMission = "";

        public bool HasWon(string missionId) { foreach (var m in Won) if (m.Id == missionId) return true; return false; }

        /// The first mission of every people is open. The next one opens when the one before is won.
        public bool IsOpen(string missionId)
        {
            if (!MissionBook.Has(missionId)) return false;
            MissionData m = MissionBook.Of(missionId);
            return m.Number <= 1 || HasWon(Peoples.MissionId(m.Race, m.Number - 1));
        }

        public void AddWin(string missionId, int lives, float seconds)
        {
            LastMission = missionId;
            foreach (var m in Won) if (m.Id == missionId) { m.Lives = Math.Min(m.Lives, lives); m.Seconds = Math.Min(m.Seconds, seconds); return; }
            Won.Add(new MissionRecord { Id = missionId, Lives = lives, Seconds = seconds });
        }
    }

    // ---------------------------------------------------------------- saving: CM.Battle makes the snapshot, CM.Save writes it, CM.App decides when

    /// A moment to return to. Number: 0 = start of the valley, 1 to 3 = the anchors.
    public sealed class BattleMoment { public ISim Sim; public int Number; public byte[] Picture; }      // Picture: PNG or null

    /// A war that was left. BattleStage.Snapshot() makes it, RunState.Resume gives it back. The simulations in it are copies.
    public sealed class BattleSnapshot
    {
        public ISim Now;
        public readonly List<BattleMoment> Moments = new List<BattleMoment>(3);
        public int EnemiesBeaten, UnitsLost;
    }

    /// Everything that a save file holds. Settings have their own file (settings.json), because they also exist without a save.
    public sealed class SaveGame
    {
        public string StageId = "";              // the scene where he was. "S12" with a Battle = in the middle of a valley
        public bool StoryDone;                   // the story from the bedroom to the gifts was played to its end
        public RunState Run = new RunState();    // Run.Resume is not written: Battle is
        public CampaignProgress Progress = new CampaignProgress();
        public BattleSnapshot Battle;            // null = not in a war
    }

    public enum SaveState { None = 0, Good = 1, Older = 2, Damaged = 3 }     // Older: the war in it is of an older version and is left out

    public interface ISaveStore
    {
        /// Never throws. False = could not be written; the file of before is still there.
        bool Write(SaveGame save);
        /// Never throws. Tries the file and then the one before it. Null = nothing usable.
        SaveGame Read(out SaveState state);
        bool Exists { get; }
        void Delete();
    }
}
