using System;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CM.Audio
{
    /// One source with its filter, and what it plays.
    internal sealed class Voice
    {
        public AudioSource Source;
        public AudioLowPassFilter Filter;
        public string Id;
        public Profile Profile;
        public float Until, Started;
        public float Asked;            // loudness without the volume settings, which can change while it plays
    }

    /// Computes a long sound in the background and gives it to Unity in small pieces, one for each frame.
    /// The whole piece at once (25 MB) would cost more than the time of one picture in the headset.
    internal sealed class ClipLoader
    {
        const int FramesInStep = 48000;

        readonly string id;
        Task<Pcm> job;
        AudioClip clip;
        float[] part;
        int done;
        bool failed;

        public ClipLoader(string id) { this.id = id; job = SoundBank.Compute(id); }

        /// Null until all of it is there.
        public AudioClip Clip { get; private set; }

        /// Does one small part of the work of this thread. True = it did something.
        public bool Step()
        {
            if (Clip != null || failed || !job.IsCompleted) return false;
            if (job.IsFaulted)
            {
                failed = true;
                Debug.LogError("CM AUDIO " + id + " could not be computed: " + job.Exception.GetBaseException());
                return false;
            }
            Pcm pcm = job.Result;
            int frames = pcm.Samples.Length / pcm.Channels;
            if (clip == null) { clip = AudioClip.Create(id, frames, pcm.Channels, pcm.Rate, false); return true; }
            int now = Math.Min(FramesInStep, frames - done);
            if (part == null || part.Length != now * pcm.Channels) part = new float[now * pcm.Channels];
            Array.Copy(pcm.Samples, done * pcm.Channels, part, 0, part.Length);
            clip.SetData(part, done);
            done += now;
            if (done >= frames) { Clip = clip; part = null; job = null; }     // the samples are in Unity now
            return true;
        }

        /// Waits for the end of the work. Only for tests.
        public void Finish()
        {
            job?.Wait();
            while (Step()) { }
        }

        public void Dispose()
        {
            if (clip == null) return;
            if (Application.isPlaying) Object.Destroy(clip); else Object.DestroyImmediate(clip);
            clip = null; Clip = null; failed = true;
        }
    }
}
