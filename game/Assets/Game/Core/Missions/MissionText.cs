// NEW WORDS, NOT BY THE OWNER: names, goals and hints of the missions, for the owner to judge. OWNER OF THIS FILE: package 22.
// The names of the campaigns are the owner's and stand in Core/Campaigns.cs. Sentences between the missions: Core/Story/CampaignText.cs.
using System.Collections.Generic;

namespace CM.Missions
{
    public static class MissionText
    {
        static readonly Dictionary<string, string> Lines = new Dictionary<string, string>
        {
            { "mission.hearth.1.name", "Hearthmere" },
            { "mission.hearth.1.intro", "Hold the valley. Break the war totem." },
            { "mission.hearth.1.goal.0", "Break the war totem" },

            { "mission.hearth.2.name", "The White Pass" },
            { "mission.hearth.2.intro", "Winter is here. Bring the people over the pass." },
            { "mission.hearth.2.goal.0", "Villagers over the pass" },
            { "mission.hearth.2.goal.2", "All 40 villagers" },
            { "mission.hearth.2.hint.0", "Keep the soldiers in front of the villagers." },
            { "mission.hearth.2.hint.1", "A storm is coming. Stay near a hut, there it is warm." },
            { "mission.hearth.2.hint.2", "Raiders come from behind. Do not wait too long." },
            { "mission.hearth.2.hint.3", "The snow above you moves. Away from here!" },

            { "mission.last", "Wait for the last ones" },
            { "mission.last.hint", "Enough of them are there. The others have one more minute." },

            { "mission.liraen.1.name", "The Walking Wood" },
            { "mission.liraen.1.intro", "The forest can not stay. Lead the trees to new ground." },
            { "mission.liraen.1.goal.0", "Trees in the new grove" },
            { "mission.liraen.1.goal.1", "The Heart tree in the new grove" },
            { "mission.liraen.1.goal.2", "Free the old tree" },
            { "mission.liraen.1.hint.0", "Close your hand around a tree and pull it up." },
            { "mission.liraen.1.hint.1", "It puts down its roots. Bring more of them." },
            { "mission.liraen.1.hint.2", "Raiders hold an old tree in the east. It would help you." },
            { "mission.liraen.1.hint.3", "Now pull up the Heart tree and show it the way." },

            { "mission.liraen.2.name", "The Silent Wood" },
            { "mission.liraen.2.intro", "They are too many. Do not let them see you." },
            { "mission.liraen.2.goal.0", "Bring your people to the east" },
            { "mission.liraen.2.goal.2", "All 14 of them" },
            { "mission.liraen.2.goal.3", "Nobody sees you" },
            { "mission.liraen.2.hint.0", "Under the trees nobody sees you." },
            { "mission.liraen.2.hint.1", "They always walk the same rounds. Watch, then go." },
            { "mission.liraen.2.hint.2", "They have seen somebody. Back under the trees!" },
            { "mission.liraen.2.hint.3", "The sun will rise soon. Then the wood hides nobody." },

            { "mission.dorrim.1.name", "Copperdeep" },
            { "mission.dorrim.1.intro", "Their camp lies under the mountain. There are ways below." },
            { "mission.dorrim.1.goal.0", "Break the totem in the deep hall" },
            { "mission.dorrim.1.goal.1", "Free the miners" },
            { "mission.dorrim.1.hint.0", "Draw a line on the ground with one finger to dig." },
            { "mission.dorrim.1.hint.1", "They come out of the old way in the north. You can go in there too." },
            { "mission.dorrim.1.hint.2", "Now they also use the way in the east." },
            { "mission.dorrim.1.hint.3", "Our miners are held in the far corner of the hall." },

            { "mission.dorrim.2.name", "Three Rings" },
            { "mission.dorrim.2.intro", "Three rings of rock, three gates." },
            { "mission.dorrim.2.goal.0", "Gates broken" },
            { "mission.dorrim.2.goal.1", "Break the totem in the middle" },
            { "mission.dorrim.2.hint.0", "Break the gates, or dig a way under the rock." },
            { "mission.dorrim.2.hint.1", "Each ring has a yard that sends fighters. Break it and they stop." },
            { "mission.dorrim.2.hint.2", "The yard is broken. Fewer of them will come." },

            { "mission.gorrak.1.name", "The Long Road" },
            { "mission.gorrak.1.intro", "Behind us everything turns to glass. Do not stop." },
            { "mission.gorrak.1.goal.0", "Bring the beast hall to the south" },
            { "mission.gorrak.1.goal.1", "Stores taken" },
            { "mission.gorrak.1.hint.0", "Take the beast by its rope and show it the way." },
            { "mission.gorrak.1.hint.1", "The glass is moving. What it reaches breaks." },
            { "mission.gorrak.1.hint.2", "Food, wood and gold. There are more of these stores." },
            { "mission.gorrak.1.hint.3", "A fence closes the road. Break the gate, or throw your warriors over it." },

            { "mission.gorrak.2.name", "The Other Side" },
            { "mission.gorrak.2.intro", "A green valley. Their fires are warm, and our children freeze." },
            { "mission.gorrak.2.goal.0", "Take the Hall of Hearthmere" },
            { "mission.gorrak.2.goal.1", "Let their villagers live" },
            { "mission.gorrak.2.hint.0", "They live behind the river. There are three ways over it." },
            { "mission.gorrak.2.hint.1", "Their villagers run away. Let them go." },
            { "mission.gorrak.2.hint.2", "The barracks is broken. No new swords for them." }
        };

        public static IReadOnlyCollection<string> AllIds => Lines.Keys;
        public static string Find(string id) => id != null && Lines.TryGetValue(id, out string t) ? t : null;
    }
}