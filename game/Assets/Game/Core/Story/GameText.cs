namespace CM.Core
{
    /// Every text that is spoken or shown with an id: first the story of the owner (StoryText, never changed), then the new
    /// sentences between the missions (CampaignText, package 26), then names, goals and hints of the missions (MissionText, package 22).
    public static class GameText
    {
        public static bool Has(string id) => id != null && Find(id) != null;
        /// An unknown id gives the id in brackets, so a missing line is visible.
        public static string Get(string id) => Find(id) ?? "[" + id + "]";

        static string Find(string id)
        {
            string story = StoryText.Get(id);
            return story != "[" + id + "]" ? story : CampaignText.Find(id) ?? MissionBook.Text(id);
        }
    }
}
