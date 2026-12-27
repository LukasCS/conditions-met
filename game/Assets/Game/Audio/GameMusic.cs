// Plays the themes. Peace and war of a people run side by side from the same moment, and only their loudness changes,
// so the music turns into war in the middle of a bar and nobody hears a cut.
// The pieces are computed in the background when they are first wanted; then they come in softly.
using System;
using System.Collections.Generic;
using CM.Contracts;
using UnityEngine;

namespace CM.Audio
{
    public sealed class GameMusic
    {
        public const float ComeSeconds = 3, GoSeconds = 2.5f;
        /// War comes quickly. It stays for a while after the last blow, and goes slowly, so a short pause in a fight is no peace.
        public const float WarUpSeconds = 2, WarHoldSeconds = 5, WarDownSeconds = 8;
        /// After two rounds of peace the land is heard alone for a while: a valley takes 15 to 25 minutes.
        public const float RestSeconds = 50;
        public const int RestAfterRounds = 2;
        /// How loud the music stays behind a voice, and behind a short important sound (win, lose, "conditions met").
        public const float BehindVoice = 0.42f, BehindSting = 0.12f;
        const float RestFadeSeconds = 7;

        sealed class Track
        {
            public string Id;
            public Voice Voice;
            public ClipLoader Loader;
            public float Gain;
        }

        sealed class Deck
        {
            public string Theme;
            public Track Peace, War;
            public bool Playing;
            public float Gain, WarNow, Hold, Heard, Rest, RestGain = 1;
            public int LastUse;
        }

        readonly Services services;
        readonly Func<string, Voice> newVoice;
        readonly Action<Voice> muffle;
        readonly Action<Voice> away;
        readonly List<Deck> decks = new List<Deck>();
        readonly HashSet<string> unknown = new HashSet<string>();
        Deck current;
        float war, duck = 1;
        int uses;

        internal GameMusic(Services services, Func<string, Voice> newVoice, Action<Voice> muffle, Action<Voice> away)
        {
            this.services = services; this.newVoice = newVoice; this.muffle = muffle; this.away = away;
        }

        // ---------------------------------------------------------------- what the game asks for

        public void Set(string theme, float war01)
        {
            if (string.IsNullOrEmpty(theme)) { Stop(); return; }
            if (!Themes.Knows(theme)) { if (unknown.Add(theme)) Debug.LogWarning("CM AUDIO unknown music: " + theme); return; }
            war = float.IsNaN(war01) ? 0 : Mathf.Clamp01(war01);
            if (current != null && current.Theme == theme) return;
            current = null;
            foreach (Deck d in decks) if (d.Theme == theme) current = d;
            if (current == null)
            {
                current = new Deck { Theme = theme, Peace = new Track { Id = Themes.PeaceId(theme) }, War = Themes.HasWar(theme) ? new Track { Id = Themes.WarId(theme) } : null };
                decks.Add(current);
            }
            current.LastUse = ++uses;
            if (current.Gain <= 0) { current.WarNow = current.War != null ? war : 0; current.Heard = current.Rest = 0; current.RestGain = 1; }
        }

        public void Stop() { current = null; }

        // ---------------------------------------------------------------- what tests and tools can ask

        /// The theme that is wanted now, or "".
        public string Theme => current == null ? "" : current.Theme;
        public bool Playing => current != null && current.Playing;
        /// 0 = peace .. 1 = war, as it is heard now.
        public float War => current == null ? 0 : current.WarNow;
        public bool Resting => current != null && current.Rest > 0;
        /// Loudness of one piece now, before the volume settings. 0 when it is not loaded.
        public float GainOf(string id) { Track t = Find(id); return t == null ? 0 : t.Gain; }
        public AudioSource SourceOf(string id) => Find(id)?.Voice?.Source;
        public int Loaded => decks.Count;

        Track Find(string id)
        {
            foreach (Deck d in decks) { if (d.Peace.Id == id) return d.Peace; if (d.War != null && d.War.Id == id) return d.War; }
            return null;
        }

        /// Waits until the wanted music is computed. Only for tests: a game never waits for it.
        public void FinishLoading()
        {
            if (current == null) return;
            foreach (Track t in new[] { current.Peace, current.War }) if (t != null) { Want(t); t.Loader.Finish(); }
        }

        internal IEnumerable<Voice> Voices
        {
            get { foreach (Deck d in decks) { if (d.Peace.Voice != null) yield return d.Peace.Voice; if (d.War?.Voice != null) yield return d.War.Voice; } }
        }

        // ---------------------------------------------------------------- every frame

        /// behind = how loud the music may be now because of other sounds, 0..1.
        internal void Tick(float seconds, float behind)
        {
            duck = Mathf.MoveTowards(duck, behind, seconds / (behind < duck ? 0.5f : 1.8f));
            float volume = Mathf.Clamp01(services.Settings.Volume) * Mathf.Clamp01(services.Settings.MusicVolume);

            bool filled = false;
            for (int i = decks.Count - 1; i >= 0; i--)
            {
                Deck d = decks[i];
                bool wanted = d == current;
                if (wanted && !d.Playing && volume > 0)                      // who has switched the music off does not pay for it
                {
                    Want(d.Peace); if (d.War != null) Want(d.War);
                    if (!filled) filled = d.Peace.Loader.Step() || d.War != null && d.War.Loader.Step();
                    if (d.Peace.Loader.Clip != null && (d.War == null || d.War.Loader.Clip != null)) Begin(d);
                }
                if (!d.Playing) continue;

                d.Gain = Mathf.MoveTowards(d.Gain, wanted ? 1 : 0, seconds / (wanted ? ComeSeconds : GoSeconds));
                if (d.Gain <= 0 && !wanted) { End(d); continue; }
                if (wanted) { Fight(d, seconds); Pause(d, seconds); }

                float turn = d.WarNow * Mathf.PI / 2, all = Smooth(d.Gain) * duck;
                Loud(d.Peace, all * (d.War == null ? 1 : Mathf.Cos(turn)) * Smooth(d.RestGain), volume);
                if (d.War != null) Loud(d.War, all * Mathf.Sin(turn), volume);
            }
            Forget();
        }

        static float Smooth(float x) => x * x * (3 - 2 * x);

        void Fight(Deck d, float seconds)
        {
            if (d.War == null) return;
            if (war >= d.WarNow) { d.WarNow = Mathf.MoveTowards(d.WarNow, war, seconds / WarUpSeconds); d.Hold = WarHoldSeconds; }
            else if (d.Hold > 0) d.Hold -= seconds;
            else d.WarNow = Mathf.MoveTowards(d.WarNow, war, seconds / WarDownSeconds);
        }

        void Pause(Deck d, float seconds)
        {
            if (d.War == null) return;
            if (d.WarNow > 0.02f) { d.Heard = 0; d.Rest = 0; }
            else if (d.Rest > 0) { d.Rest -= seconds; if (d.Rest <= 0) d.Heard = 0; }
            else if ((d.Heard += seconds) >= RestAfterRounds * Themes.Seconds(d.Theme)) d.Rest = RestSeconds;
            d.RestGain = Mathf.MoveTowards(d.RestGain, d.Rest > 0 ? 0 : 1, seconds / RestFadeSeconds);
        }

        void Loud(Track t, float gain, float volume)
        {
            t.Gain = gain;
            t.Voice.Source.volume = gain * t.Voice.Profile.Volume * volume;
        }

        // ---------------------------------------------------------------- clips

        void Want(Track t) { if (t.Loader == null) t.Loader = new ClipLoader(t.Id); }

        /// Both pieces start at the same sample.
        void Begin(Deck d)
        {
            double at = AudioSettings.dspTime + 0.1;
            foreach (Track t in new[] { d.Peace, d.War })
            {
                if (t == null) continue;
                if (t.Voice == null)
                {
                    t.Voice = newVoice("music " + t.Id);
                    t.Voice.Id = t.Id;
                    t.Voice.Profile = SoundBank.Get(t.Id);
                    t.Voice.Source.loop = true;
                    t.Voice.Source.spatialBlend = 0;
                    t.Voice.Source.priority = t.Voice.Profile.Priority;
                }
                t.Voice.Source.clip = t.Loader.Clip;
                t.Voice.Source.volume = 0;
                muffle(t.Voice);
                t.Voice.Source.PlayScheduled(at);
            }
            d.Playing = true;
            d.Gain = 0;
            d.WarNow = d.War != null ? war : 0;                              // it may have changed while the piece was computed
        }

        static void End(Deck d)
        {
            d.Playing = false;
            foreach (Track t in new[] { d.Peace, d.War }) if (t != null) { t.Gain = 0; t.Voice.Source.Stop(); }
        }

        /// A piece needs about 25 MB. Kept are the theme of now and the one before it: Return by Death goes to the dark and back.
        void Forget()
        {
            while (decks.Count > 2)
            {
                Deck oldest = null;
                foreach (Deck d in decks) if (d != current && !d.Playing && (oldest == null || d.LastUse < oldest.LastUse)) oldest = d;
                if (oldest == null) return;
                Drop(oldest);
                decks.Remove(oldest);
            }
        }

        void Drop(Deck d)
        {
            foreach (Track t in new[] { d.Peace, d.War })
            {
                if (t == null) continue;
                if (t.Voice != null) away(t.Voice);
                t.Loader?.Dispose();
            }
        }

        internal void Dispose()
        {
            foreach (Deck d in decks) Drop(d);
            decks.Clear();
            current = null;
        }
    }
}
