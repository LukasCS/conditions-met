using CM.Contracts;

namespace CM.Audio
{
    public static class AudioFactory
    {
        /// Also sets s.Captions. s.Rig may still be null here: the sound finds it later, in its first frame.
        public static IGameAudio Create(Services s) => new GameAudio(s);
    }
}
