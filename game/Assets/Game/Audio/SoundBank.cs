// How each sound is played, and the computed samples (made once, on a worker thread, so no frame waits for them).
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CM.Contracts;

namespace CM.Audio
{
    internal sealed class Profile
    {
        public bool Spatial;          // comes from its position in the world
        public float Volume = 1;
        public float Reach = 1;       // full loudness up to this many real metres (times the size of the player)
        public int Voices = 2;        // at the same time
        public float Gap = 0.05f;     // seconds between two starts
        public float Jitter;          // random change of pitch, so repeated work does not sound like a machine
        public bool Inside;           // in the hero's own head or body: never muffled
        public int Priority = 128;    // Unity: 0 is the most important
    }

    internal static class SoundBank
    {
        static readonly Dictionary<string, Profile> Profiles = MakeProfiles();
        static readonly Dictionary<string, Lazy<Pcm>> Shots = new Dictionary<string, Lazy<Pcm>>();
        static readonly Dictionary<string, Lazy<Pcm>> Loops = new Dictionary<string, Lazy<Pcm>>();

        static SoundBank()
        {
            foreach (string key in Profiles.Keys)
            {
                string id = key;
                Shots[id] = new Lazy<Pcm>(() => Synth.Make(id));
                Loops[id] = new Lazy<Pcm>(() => Synth.MakeLoop(id));
            }
        }

        public static Profile Get(string id) => id != null && Profiles.TryGetValue(id, out var p) ? p : null;
        public static Pcm Shot(string id) => Shots[id].Value;
        public static Pcm Loop(string id) => Synth.IsAmbient(id) ? Shots[id].Value : Loops[id].Value;

        /// Computes everything in the background. A sound that is asked for earlier is computed at once.
        public static Task Prepare() => Task.Run(() => { foreach (var s in Shots.Values) { var unused = s.Value; } });

        static Dictionary<string, Profile> MakeProfiles()
        {
            var all = new Dictionary<string, Profile>();
            foreach (string id in SoundIds.All) all[id] = For(id);
            all[Synth.Children] = new Profile { Priority = 40 };
            return all;
        }

        static Profile For(string id)
        {
            switch (id)
            {
                case "ui.refuse": return new Profile { Spatial = true, Reach = 0.8f, Voices = 1, Gap = 0.3f, Priority = 60 };
                case "room.rain": case "room.hum": case "amb.valley": case "amb.river": return new Profile { Priority = 40 };
                case "room.click": return new Profile { Spatial = true, Reach = 0.8f, Priority = 60 };
                case "room.fridge": case "room.can": return new Profile { Spatial = true, Reach = 1.2f, Priority = 50 };
                case "room.heart": return new Profile { Inside = true, Voices = 2, Gap = 0.15f, Priority = 5 };
                case "room.breath": case "room.fall": return new Profile { Inside = true, Voices = 1, Priority = 8 };
                case "letters.tone": return new Profile { Inside = true, Voices = 1, Gap = 0.5f, Priority = 8 };
                case "letters.tick": return new Profile { Inside = true, Voices = 3, Gap = 0.04f, Jitter = 0.04f, Priority = 90 };
                case "level.up": case "win": case "lose": return new Profile { Voices = 1, Gap = 0.5f, Priority = 15 };
                case "building.done": return new Profile { Spatial = true, Reach = 3, Gap = 0.2f, Priority = 70 };
                case "building.fall": return new Profile { Spatial = true, Reach = 5, Voices = 3, Gap = 0.15f, Priority = 60 };
                case "horn.enemy": case "horn.age": return new Profile { Spatial = true, Reach = 10, Voices = 2, Gap = 1, Priority = 20 };
                case "power.wind": case "power.heal": return new Profile { Spatial = true, Reach = 3, Priority = 30 };
                case "power.meteor": return new Profile { Spatial = true, Reach = 5, Priority = 25 };
            }
            if (id.StartsWith("ui.")) return new Profile { Spatial = true, Reach = 0.8f, Jitter = 0.03f, Priority = 64 };
            if (id.StartsWith("unit.")) return new Profile { Spatial = true, Reach = 1, Voices = 3, Gap = 0.12f, Jitter = 0.14f, Priority = 110 };
            if (id.StartsWith("hit.")) return new Profile { Spatial = true, Reach = 0.9f, Volume = 0.8f, Voices = 4, Gap = 0.05f, Jitter = 0.1f, Priority = 160 };
            if (id.StartsWith("work.")) return new Profile { Spatial = true, Reach = 0.7f, Volume = 0.7f, Voices = 3, Gap = 0.09f, Jitter = 0.08f, Priority = 180 };
            return new Profile();
        }
    }
}
