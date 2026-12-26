// The story of the game: S0 to S11 and S13 (DESIGN.md 3), and ReturnScene (8.2).
//
// FOR CM.App
//   StoryStages.Create()    S0 to S11 and S13 in the order of StageIds.Story. Put BattleStage (S12) before S13.
//   StoryStages.Result      set it before S13 begins, for example MissionNumbers.From(battle.Sim, services.Run). null = only lives and level.
//   new ReturnScene(battle.Anchors.Count, services.Run.Life) { Pictures = battle.AnchorPictures, Moments = battle.Anchors, Hall = place of the Hall }
//   Settings.StorySeen      becomes true at the end of S11. Save the settings then.
//   After S9 Run.Gift is set: show the hands with the look of the gift. The shrine and Ysmere stay in the world during S12.
//   S13 fades to dark at its end (after "Rest" or 120 s). StoryStages.Clear() takes everything of the story away.
//
// FOR SCRIPT MODE AND TESTS
//   StoryStages.TryGetTarget("room.photo", out point)   a place to touch in the scene that runs now. Ids:
//     S0 fitting.chair .glove .compass .door .voice .vignette .height    S1 room.photo .letter .desk    S2 room.mouse
//     S3 room.play .mouse    S4 room.fridge .handle .can    S9 gift.1 to gift.7    S10 race.hearthfolk .liraen .dorrim .gorrak
//     S11 above.village      S13 end.rest      RETURN anchor.1 to anchor.3
//   "Touch" = the tip of the index finger or the pinch point on it. Everything also takes a pinch with the ray on it.
//   Gifts are taken with a pinch of 1.5 s, the banner of a race with 1 s, an anchor with 0.35 s.
//   S8 waits for a line on the ground: pinch with the ray on the grass 5 to 45 m away, move it 2 m or more, open. After 45 s it goes on alone.
using System.Collections.Generic;
using CM.Contracts;
using UnityEngine;

namespace CM.Story
{
    public static class StoryStages
    {
        static Shared shared;
        internal static StoryStage Active;
        internal static ReturnScene Returning;

        public static MissionNumbers Result;

        public static IReadOnlyList<IStage> Create()
        {
            Active = null; Returning = null; Result = null;
            shared = new Shared();
            return new IStage[]
            {
                new FittingStage(shared), new RoomStage1(shared), new TenYearsStage(shared), new UpdateStage(shared), new DrinkStage(shared), new HeartStage(shared),
                new DarkStage(shared), new LettersStage(shared), new GoddessStage(shared), new GiftStage(shared), new RaceStage(shared), new AboveStage(shared),
                new EndStage(shared)
            };
        }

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
