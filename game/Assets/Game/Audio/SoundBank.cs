// How each sound is played, and the computed samples (made once, on a worker thread, so no frame waits for them).
using System;
using System.Collections.Generic;
using System.Threading;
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
        public bool Music;            // goes with the music volume, not with the effects
        public bool Late;             // long: computed in the background when it is first wanted, never waited for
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

        /// Computes the short sounds and the loops of the story in the background. A sound that is asked for earlier is computed at once.
        public static Task Prepare() => Task.Run(() => { foreach (var s in Shots) if (!Profiles[s.Key].Late) { var unused = s.Value.Value; } });

        static readonly object Turn = new object();

        /// A long sound, computed in the background and not kept here: the caller has it. One at a time and with low priority,
        /// because the game needs the processor more.
        public static Task<Pcm> Compute(string id) => Task.Run(() =>
        {
            Thread me = Thread.CurrentThread;
            ThreadPriority before = me.Priority;
            try
            {
                me.Priority = ThreadPriority.BelowNormal;
                lock (Turn) return Synth.MakeLoop(id);
            }
            finally { me.Priority = before; }
        });

        static Dictionary<string, Profile> MakeProfiles()
        {
            var all = new Dictionary<string, Profile>();
            foreach (string id in SoundIds.All) all[id] = For(id);
            all[Synth.Children] = new Profile { Priority = 40 };
            return all;
        }

        /// The pieces are computed with their own loudness (Band.Done). This is the place of the music under the sounds of the game.
        static float MusicLoudness(string id) => id == "music.dark" ? 0.9f : 0.75f;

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

                // second build
                case "unit.step.big": return new Profile { Spatial = true, Reach = 2, Voices = 3, Gap = 0.14f, Jitter = 0.08f, Volume = 0.8f, Priority = 120 };
                case "unit.thrown": case "unit.land": return new Profile { Spatial = true, Reach = 2.5f, Voices = 3, Gap = 0.08f, Jitter = 0.12f, Priority = 75 };
                case "hit.siege": return new Profile { Spatial = true, Reach = 3, Voices = 3, Gap = 0.12f, Jitter = 0.08f, Priority = 80 };
                case "building.rise": case "building.settle": return new Profile { Spatial = true, Reach = 4, Voices = 2, Gap = 0.3f, Jitter = 0.04f, Priority = 65 };
                case "building.walk": return new Profile { Spatial = true, Reach = 3, Voices = 3, Gap = 0.18f, Jitter = 0.08f, Volume = 0.8f, Priority = 100 };
                case "building.stamp": return new Profile { Spatial = true, Reach = 5, Voices = 2, Gap = 0.2f, Priority = 35 };
                case "wall.build": return new Profile { Spatial = true, Reach = 1.5f, Voices = 2, Gap = 0.12f, Jitter = 0.08f, Priority = 130 };
                case "gate.move": return new Profile { Spatial = true, Reach = 3, Voices = 2, Gap = 0.3f, Priority = 70 };
                case "tree.plant": return new Profile { Spatial = true, Reach = 1.5f, Voices = 3, Gap = 0.06f, Jitter = 0.06f, Priority = 60 };
                case "tree.wake": return new Profile { Spatial = true, Reach = 4, Voices = 2, Gap = 0.25f, Jitter = 0.06f, Priority = 45 };
                case "tunnel.dig": return new Profile { Spatial = true, Reach = 1.5f, Voices = 2, Gap = 0.16f, Jitter = 0.1f, Priority = 90 };
                case "tunnel.open": return new Profile { Spatial = true, Reach = 4, Voices = 2, Gap = 0.2f, Priority = 45 };
                case "tunnel.walk": return new Profile { Spatial = true, Reach = 1.5f, Voices = 2, Gap = 0.5f, Jitter = 0.06f, Volume = 0.8f, Priority = 140 };
                case "banner.raise": return new Profile { Spatial = true, Reach = 4, Voices = 1, Gap = 0.4f, Priority = 40 };
                case "drum.war": return new Profile { Spatial = true, Reach = 10, Voices = 2, Gap = 0.5f, Priority = 30 };
                case "goal.done": case "goal.failed": return new Profile { Voices = 1, Gap = 0.5f, Priority = 15 };
                case "goal.hint": case "menu.open": case "menu.save": return new Profile { Voices = 1, Gap = 0.2f, Priority = 20 };
                case "weather.thunder": return new Profile { Spatial = true, Reach = 25, Voices = 2, Gap = 1, Jitter = 0.12f, Priority = 50 };
            }
            if (Themes.Is(id)) return new Profile { Music = true, Late = true, Volume = MusicLoudness(id), Priority = 12 };
            if (Synth.IsAmbient(id)) return new Profile { Late = true, Priority = 40 };
            if (id.StartsWith("ui.")) return new Profile { Spatial = true, Reach = 0.8f, Jitter = 0.03f, Priority = 64 };
            if (id.StartsWith("unit.")) return new Profile { Spatial = true, Reach = 1, Voices = 3, Gap = 0.12f, Jitter = 0.14f, Priority = 110 };
            if (id.StartsWith("hit.")) return new Profile { Spatial = true, Reach = 0.9f, Volume = 0.8f, Voices = 4, Gap = 0.05f, Jitter = 0.1f, Priority = 160 };
            if (id.StartsWith("work.")) return new Profile { Spatial = true, Reach = 0.7f, Volume = 0.7f, Voices = 3, Gap = 0.09f, Jitter = 0.08f, Priority = 180 };
            return new Profile();
        }
    }
}
