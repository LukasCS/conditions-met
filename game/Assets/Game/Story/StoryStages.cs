// The story of the game: S0 to S11 and S13 (DESIGN.md 3), and ReturnScene (8.2).
//
// FOR CM.App
//   StoryStages.Create()    S0 to S11 and S13 in the order of StageIds.Story. Put BattleStage (S12) before S13.
//   StoryStages.Result      set it before S13 begins, for example MissionNumbers.From(battle.Sim, services.Run). null = only lives and level.
//   new ReturnScene(battle.Anchors.Count, services.Run.Life) { Pictures = battle.AnchorPictures, Moments = battle.Anchors, Hall = place of the Hall }
//   Settings.StorySeen      becomes true at the end of S11. Save the settings then.
//   After S9 Run.Gift is set: show the hands with the look of the gift. The shrine and Ysmere stay in the world during S12.
//   S13 fades to dark at its end (after "Rest" or 120 s). StoryStages.Clear() takes everything of the story away.
//   StoryStages.CreateLater()   the scenes between the missions (TITLE, MISSIONS, BETWEEN, ARRIVE, WON). They are not in the fixed order of the story.
//     TITLE, MISSIONS and BETWEEN say in StoryStages.Choice what he wants. Set StoryStages.Title before TITLE.
//     ARRIVE shows the land of Run.MissionId and its name, then comes S12. WON follows S12 in every mission except hearth.1, which has S13.
//   StoryStages.StandShrine()   the shrine on its hill, for a war in the first valley that goes on from a save.
//
// FOR SCRIPT MODE AND TESTS
//   StoryStages.TryGetTarget("room.photo", out point)   a place to touch in the scene that runs now. Ids:
//     S0 fitting.chair .glove .compass .door .voice .vignette .height    S1 room.photo .letter .desk    S2 room.mouse
//     S3 room.play .mouse    S4 room.fridge .handle .can    S9 gift.1 to gift.7    S10 race.hearthfolk .liraen .dorrim .gorrak
//     S11 above.village      S13 end.rest      RETURN anchor.1 to anchor.3
//     TITLE title.continue .missions .begin .settings .quit      MISSIONS campaign.hearth .liraen .dorrim .gorrak, then mission.hearth.1 ..., mission.back
//     BETWEEN between.next .missions .rest      ARRIVE any pinch goes on      WON won.on
//   "Touch" = the tip of the index finger or the pinch point on it. Everything also takes a pinch with the ray on it.
//   Gifts are taken with a pinch of 1.5 s, the banner of a race with 1 s, an anchor with 0.35 s.
//   S8 waits for a line on the ground: pinch with the ray on the grass 5 to 45 m away, move it 2 m or more, open. After 45 s it goes on alone.
using System.Collections.Generic;
using CM.Contracts;
using UnityEngine;

namespace CM.Story
{
    public enum Wish { None, Continue, Begin, Missions, Play, Settings, Title, Quit }

    public struct SceneChoice
    {
        public Wish Wish; public string MissionId;       // MissionId only with Play
        public override string ToString() => Wish == Wish.Play ? "Play " + MissionId : Wish.ToString();
    }

    public sealed class TitleInfo
    {
        /// The story was played to its end before: the title stands in the real valley and the missions can be chosen. Otherwise it is dark, and nothing is given away.
        public bool StoryDone;
        public bool CanContinue;
        public string Where = "";                        // one short line under "Go on"
        public string Note = "";                         // for example that a save could not be read
    }

    public static class StoryStages
    {
        /// Ids of the two scenes that StageIds does not know: the arrival in the land of a mission, and the end of a mission.
        public const string Arrive = "ARRIVE", Won = "WON";

        static Shared shared;
        internal static StoryStage Active;
        internal static ReturnScene Returning;

        public static MissionNumbers Result;

        public static IReadOnlyList<IStage> Create()
        {
            Active = null; Returning = null; Result = null; FromStory = false;
            shared = new Shared();
            return new IStage[]
            {
                new FittingStage(shared), new RoomStage1(shared), new TenYearsStage(shared), new UpdateStage(shared), new DrinkStage(shared), new HeartStage(shared),
                new DarkStage(shared), new LettersStage(shared), new GoddessStage(shared), new GiftStage(shared), new RaceStage(shared), new AboveStage(shared),
                new EndStage(shared)
            };
        }

        /// What he has chosen in TITLE, MISSIONS or BETWEEN. Valid when that scene is Done.
        public static SceneChoice Choice { get; internal set; }
        /// What the title shows. CM.App sets it before the scene begins.
        public static TitleInfo Title = new TitleInfo();
        /// S10 has just ended: ARRIVE also says what S11 says to those who lead the Hearthfolk.
        public static bool FromStory;

        /// The scenes between the missions. Call Create first.
        public static IReadOnlyList<IStage> CreateLater()
        {
            Choice = default; Title = new TitleInfo(); FromStory = false;
            return new IStage[] { new TitleStage(shared), new MissionStage(shared), new BetweenStage(shared), new ArriveStage(shared), new WonStage(shared) };
        }

        /// The shrine stands on its hill during a war in the first valley, and S13 finds the village as the war left it.
        public static void StandShrine(Services s)
        {
            if (shared.Shrine == null) { shared.NeedShrine(s).SetFading(0.6f); }
            shared.Shrine.LeaveToBattle();
            shared.InBattle = true;
        }

        /// The war shows its land itself. Here only what belongs to the story is made right. fromSave = it goes on from a save.
        public static void BeforeBattle(Services s, string valleyId, bool fromSave)
        {
            if (valleyId == ShrineSet.Valley && !fromSave) return;
            shared.DropRoom(); shared.DropStars();
            shared.Veil?.Cover(Color.black, 0);
            StoryStage.ReleaseHands();
            foreach (Side side in new[] { Side.Left, Side.Right }) if (HandView.Of(side) != null) HandView.Of(side).Hidden = false;
            s.Rig.InputLocked = false;
            if (valleyId == ShrineSet.Valley) StandShrine(s);
            else { DropShrine(); Backdrop.Restore(s); }
            s.Rig.Camera.clearFlags = CameraClearFlags.Skybox;
        }

        /// True while the shrine of the story stands in the valley of the present war.
        public static bool ShrineStands => shared != null && shared.InBattle && shared.Shrine != null;
        /// The shrine belongs to one valley only.
        public static void DropShrine() { shared.DropShrine(); shared.InBattle = false; }
        public static void NotInBattle() { shared.InBattle = false; }

        /// Takes the room, the shrine and the lights away, for a new start.
        public static void Clear(Services s)
        {
            if (shared == null) return;
            shared.DropRoom(); shared.DropShrine(); shared.DropStars();
            shared.Veil?.Kill(); shared.Veil = null;
            shared.InBattle = false;
            StoryStage.ReleaseHands();
            Backdrop.Restore(s);
            foreach (string id in new[] { "room.rain", "room.hum", "amb.valley", SoundIds.Muffled }) s.Audio.SetLoop(id, false);
        }

        /// The middle of a thing that can be touched now.
        public static bool TryGetTarget(string id, out Vector3 point)
        {
            foreach (var t in Now())
            {
                if (t.Id != id || !t.On) continue;
                point = t.Middle;
                return true;
            }
            point = default;
            return false;
        }

        /// Ids of all things that can be touched now.
        public static List<string> Targets()
        {
            var ids = new List<string>();
            foreach (var t in Now()) if (t.On) ids.Add(t.Id);
            return ids;
        }

        static IReadOnlyList<Touchable> Now() => Returning != null ? Returning.Targets : Active != null ? Active.Targets : System.Array.Empty<Touchable>();
    }
}
