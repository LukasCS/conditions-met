// NEW SENTENCES, NOT BY THE OWNER. They stand between the missions and are for the owner to judge. Few and short.
// OWNER OF THIS FILE: package 26. This is the only place for new sentences of the story. Ids begin with "c." (Ysmere speaks) or "t." (only shown).
// The story from the bedroom to the gifts stands in StoryText.cs and is never changed.
using System.Collections.Generic;

namespace CM.Core
{
    public static class CampaignText
    {
        static readonly Dictionary<string, string> Lines = new Dictionary<string, string>
        {
            // ---------- Ysmere, at the shrine and above the land ----------
            { "c.choose", "Where will you lead us now, Hero?" },
            { "c.nohall", "There is no Hall here. Your heart walks with your people." },

            // after a mission: c.won.<mission>. hearth.1 has the line of the first story (g.won)
            { "c.won.hearth.2", "They are over the pass. The children already ask where home is." },
            { "c.won.liraen.1", "The trees have new ground. Tonight the forest sleeps." },
            { "c.won.liraen.2", "An army passed, and it never saw you." },
            { "c.won.dorrim.1", "The mountain is yours again, above and below." },
            { "c.won.dorrim.2", "Three gates, and none of them held you." },
            { "c.won.gorrak.1", "The glass is behind you. Let the beast rest." },
            { "c.won.gorrak.2", "Their children are warm tonight. So that is why they came." },

            // at the shrine, before the second mission: c.next.<mission>
            { "c.next.hearth.2", "Winter is early this year. Your people must cross the White Pass." },
            { "c.next.liraen.2", "An army walks through the wood, and it is stronger than you." },
            { "c.next.dorrim.2", "Their last camp lies behind three rings of rock." },
            { "c.next.gorrak.2", "In the south lies a green valley. You know its name." },

            { "c.road", "This road ends here for now. Other peoples are waiting for you." },
            { "c.all", "You kept every promise, Hero. The Fading is slower now, but it has not stopped." },

            // ---------- only shown ----------
            { "t.title", "Conditions Met" },
            { "t.continue", "Go on" },
            { "t.missions", "Choose a mission" },
            { "t.new", "Begin again" },
            { "t.first", "Begin" },
            { "t.new.why", "from the first room, hold longer" },
            { "t.settings", "Settings" },
            { "t.quit", "Leave the game" },
            { "t.leave", "Leave" },
            { "t.save", "Save" },
            { "t.saved", "Saved" },
            { "t.back", "Back" },
            { "t.quit.why", "everything is saved" },
            { "t.next", "Next" },
            { "t.onward", "Go on" },
            { "t.life", "Life" },
            { "t.won", "won" },
            { "t.open", "open" },
            { "t.locked", "not open yet" },
            { "t.locked.why", "Win the mission before it first." },
            { "t.later.why", "This mission does not exist yet." },
            { "t.damaged", "The save could not be read. The file was kept." },
            { "t.older", "The save is from an older version. The mission starts from its beginning." }
        };

        public static IReadOnlyCollection<string> AllIds => Lines.Keys;
        /// Null = unknown. Use GameText.Get.
        public static string Find(string id) => id != null && Lines.TryGetValue(id, out string t) ? t : null;
    }
}