using UnityEngine;

namespace CM.Audio
{
    /// Gives the sound its frame time.
    public sealed class AudioRunner : MonoBehaviour
    {
        public GameAudio Audio;

        void Update()
        {
            if (Audio != null && !AudioListener.pause) Audio.Tick(Time.deltaTime, Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Time.unscaledDeltaTime);
        }
    }
}
