// Every line of the story, in the order of the story (docs/STORY_SCRIPT.md). Never correct, shorten or soften these:
//   thought.0, thought.1, thought.2, letters.1, letters.2, goddess.owner, screen.title   the owner's words, letter for letter
//   g.level, g.dying, g.gods, g.failed, g.chosen, g.gift, g.after                        his facts, in the wording he said yes to
// A test compares them character by character. Beginnings of the ids: n. hero, thought. his thoughts, letters. the letters in the dark
// (1 and 2 are also read aloud), g. and goddess. Ysmere, screen. and r. are only shown.
using System.Collections.Generic;

namespace CM.Core
{
    public static class StoryText
    {
        static readonly Dictionary<string, string> Lines = new Dictionary<string, string>
        {
            { "n.photo", "Ten years ago my parents died." },
            { "n.school", "I dropped out of school that same year." },
            { "n.sit", "After that, this room became my whole world. And Everbanner became my life." },
            { "n.years", "Ten years of playing nonstop. Energy drinks, junk food, sleep only when the server was down." },
            { "n.health", "I did not care for my health." },
            { "n.escape", "I was so addicted to gaming. It was my escape." },
            { "n.strongest", "Now every guild in Everbanner knows my name. They call me the strongest Everbanner Gamer." },
            { "screen.title", "the strongest Everbanner Gamer" },
            { "n.update", "And tonight, the biggest update in the history of the game just came out." },
            { "n.drink", "Okay. One more energy drink, and then I play until sunrise." },
            { "n.chest", "Huh? My chest... I can't breathe..." },
            { "thought.0", "is this how everything's going to end" },
            { "thought.1", "damn Im dying and all I can think about is how I would have liked to play the latest Update of Everbanner" },
            { "thought.2", "I guess I will never have a girlfriend or contribute to society, but I dont regret a moment" },
            { "letters.1", "conditions met" },
            { "letters.2", "You have been selected to participate in the Everbanner Update" },
            { "letters.3", "Player Level 1. Loading world: Orrenhal..." },
            { "g.wake", "Welcome, Hero. Do not be afraid. You stand in Orrenhal, the world inside the update." },
            { "g.level", "You are level 1, and you can control troops." },
            { "g.fading", "The Fading swallows our lands, one village at a time." },
            { "g.dying", "This world is dying, and the people here need help." },
            { "g.gods", "We gods cannot interfere directly. So we sent many \"players\" to save it." },
            { "g.failed", "But everyone has failed." },
            { "g.chosen", "And you have been selected, for your crazy skills in the game, to save it." },
            { "goddess.owner", "Hero, please save our dear people and children, The humanity of this world and universe depend in you" },
            { "g.gift", "As a present, please choose your gift." },
            { "g.own", "One power is already yours. I did not give it to you." },
            { "g.return", "When you die here, you will return." },
            { "g.race", "Now choose the people you will lead in Orrenhal." },
            { "g.after", "You control the troops, and you watch from above." },
            { "g.heart", "Your heart beats in the Hall of this village. If the Hall falls, you die." },
            { "r.choose", "Choose the moment." },
            { "g.first", "You died, and you came back. None of the others ever came back." },
            { "r.stone", "Return to an earlier moment" },
            { "g.won", "They will tell their children about this day." },
        };

        static readonly List<string> Ids = new List<string>(Lines.Keys);

        public static IReadOnlyList<string> AllIds => Ids;

        /// The text of a line. An unknown id gives the id in brackets, so a missing line is visible.
        public static string Get(string lineId) => Lines.TryGetValue(lineId, out var t) ? t : "[" + lineId + "]";
    }
}
