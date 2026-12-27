// The music of the game, written as notes. All tunes are our own.
//   hearth   Hearthfolk: C major, lute, flute and strings; in war horns and drums
//   liraen   forest people: D dorian in six, harp, thumb piano, wooden flute, voices; in war logs and quick strings
//   dorrim   mountain people: D minor, slow, a choir of men, stones and the anvil; in war brass and the great drum
//   gorrak   the people on the road: E with the dark second step f, bone flute over a held throat tone; in war skins and rough voices
//   title, goddess, dark: one quiet piece each
// The hero's theme is g c d e: the two tones that sound with "conditions met", and two steps up. It comes back everywhere.
// Peace and war of a people have the same speed, length and chords that fit together. So they can run side by side, and the
// music changes in the middle of a bar without a break (GameMusic.cs).
using System;
using System.Collections.Generic;
using Chord = CM.Audio.Band.Chord;
using Note = CM.Audio.Band.Note;

namespace CM.Audio
{
    public static class Themes
    {
        /// Speed, beats in a bar, bars.
        static readonly Dictionary<string, (float Speed, int Beats, int Bars)> Forms = new Dictionary<string, (float, int, int)>
        {
            { "hearth", (88, 4, 32) }, { "liraen", (156, 6, 40) }, { "dorrim", (69, 4, 24) }, { "gorrak", (100, 4, 40) },
            { "title", (60, 4, 16) }, { "goddess", (56, 4, 16) }, { "dark", (48, 4, 12) }
        };

        public static IEnumerable<string> Names => Forms.Keys;
        /// True for a theme that has a second piece for the war.
        public static bool HasWar(string theme) => theme == "hearth" || theme == "liraen" || theme == "dorrim" || theme == "gorrak";
        public static string PeaceId(string theme) => HasWar(theme) ? "music." + theme + ".peace" : "music." + theme;
        public static string WarId(string theme) => HasWar(theme) ? "music." + theme + ".war" : null;
        public static bool Knows(string theme) => theme != null && Forms.ContainsKey(theme);

        /// Is this a sound id of the music?
        public static bool Is(string id)
        {
            if (id == null || !id.StartsWith("music.", StringComparison.Ordinal)) return false;
            foreach (string t in Forms.Keys) if (id == PeaceId(t) || id == WarId(t)) return true;
            return false;
        }

        public static float Seconds(string theme) { var f = Forms[theme]; return Band.FramesOf(f.Speed, f.Beats, f.Bars) / (float)Band.Rate; }

        /// Computes the whole piece. Takes some seconds: call it in the background.
        public static Pcm Make(string id)
        {
            string theme = id.Split('.')[1];
            var f = Forms[theme];
            var band = new Band(id, f.Speed, f.Beats, f.Bars);
            switch (id)
            {
                case "music.hearth.peace": return HearthPeace(band);
                case "music.hearth.war": return HearthWar(band);
                case "music.liraen.peace": return LiraenPeace(band);
                case "music.liraen.war": return LiraenWar(band);
                case "music.dorrim.peace": return DorrimPeace(band);
                case "music.dorrim.war": return DorrimWar(band);
                case "music.gorrak.peace": return GorrakPeace(band);
                case "music.gorrak.war": return GorrakWar(band);
                case "music.title": return Title(band);
                case "music.goddess": return Goddess(band);
                case "music.dark": return Dark(band);
                default: throw new ArgumentException("no music: " + id);
            }
        }

        // ---------------------------------------------------------------- the players

        static readonly Way
            Pad = new Way { Wave = "strings", Voices = 5, Cents = 9, Attack = 0.55f, Release = 0.9f, Vibrato = 0.0022f },
            Strings = new Way { Wave = "strings", Bright = "strings+", Voices = 4, Cents = 8, Attack = 0.13f, Release = 0.32f, Vibrato = 0.0038f, VibratoAfter = 0.2f },
            Bows = new Way { Wave = "strings+", Voices = 3, Cents = 7, Attack = 0.018f, Release = 0.11f, Sag = 0.5f, Vibrato = 0 },
            Tremble = new Way { Wave = "strings", Bright = "strings+", Voices = 4, Cents = 11, Attack = 0.2f, Release = 0.35f, Shake = 0.55f, ShakeRate = 10.4f },
            Fiddle = new Way { Wave = "fiddle", Voices = 1, Attack = 0.09f, Release = 0.2f, Vibrato = 0.0055f, VibratoAfter = 0.18f, Scoop = 0.012f, Breath = 0.03f, BreathQ = 2 },
            Flute = new Way { Wave = "flute", Bright = "flute+", Voices = 1, Attack = 0.06f, Release = 0.16f, Vibrato = 0.0042f, VibratoAfter = 0.35f, Breath = 0.09f, Scoop = 0.008f },
            WoodFlute = new Way { Wave = "wood", Voices = 1, Attack = 0.08f, Release = 0.24f, Vibrato = 0.006f, VibratoAfter = 0.45f, VibratoRate = 4.4f, Breath = 0.22f, BreathQ = 3, Scoop = 0.016f },
            BoneFlute = new Way { Wave = "bone", Voices = 1, Attack = 0.05f, Release = 0.2f, Vibrato = 0.011f, VibratoAfter = 0.3f, VibratoRate = 4.8f, Breath = 0.26f, BreathQ = 2.4f, Scoop = 0.045f },
            Horn = new Way { Wave = "brass", Bright = "brass+", Voices = 3, Cents = 6, Attack = 0.06f, Release = 0.22f, Sag = 0.2f, Vibrato = 0.0015f, Scoop = 0.02f },
            Low = new Way { Wave = "brass", Bright = "brass+", Voices = 3, Cents = 8, Attack = 0.05f, Release = 0.25f, Sag = 0.25f, Vibrato = 0, Scoop = 0.025f },
            Oh = new Way { Wave = "oh", Voices = 5, Cents = 14, Attack = 0.16f, Release = 0.4f, Vibrato = 0.005f, VibratoAfter = 0.25f, Scoop = 0.012f, Breath = 0.03f, BreathQ = 1.5f },
            Hum = new Way { Wave = "mm", Voices = 5, Cents = 12, Attack = 0.22f, Release = 0.45f, Vibrato = 0.004f, VibratoAfter = 0.3f, Scoop = 0.01f },
            Ah = new Way { Wave = "ah", Voices = 6, Cents = 15, Attack = 0.45f, Release = 0.8f, Vibrato = 0.0055f, VibratoAfter = 0.3f, Breath = 0.03f, BreathQ = 1.5f },
            Oo = new Way { Wave = "oo", Voices = 6, Cents = 13, Attack = 0.6f, Release = 1.0f, Vibrato = 0.005f, VibratoAfter = 0.4f, Breath = 0.04f, BreathQ = 1.5f },
            Hu = new Way { Wave = "throat", Voices = 4, Cents = 22, Attack = 0.018f, Release = 0.13f, Sag = 0.7f, Vibrato = 0, Scoop = 0.09f, Shake = 0.35f, ShakeRate = 27, Breath = 0.1f, BreathQ = 1.2f },
            Throat = new Way { Wave = "throat", Voices = 3, Cents = 8, Attack = 0.7f, Release = 1.0f, Vibrato = 0.002f, Shake = 0.4f, ShakeRate = 23 },
            Glass = new Way { Wave = "glass", Voices = 2, Cents = 5, Attack = 0.4f, Release = 1.3f, Vibrato = 0.0015f, Shake = 0.25f, ShakeRate = 3.1f },
            Sub = new Way { Wave = "sub", Voices = 1, Attack = 0.1f, Release = 0.35f, Vibrato = 0 };

        // ---------------------------------------------------------------- ways to play chords and tunes

        /// A tune. "up" moves it by half tones; swell makes long notes a little louder in the middle of a phrase.
        static void Sing(Band b, Way way, List<Note> notes, float amp, float pan, float hall, int up = 0, float tied = 0.96f)
        {
            foreach (Note n in notes)
                b.Hold(way, n.Midi + up, n.At + b.Loose(0.012f), n.Beats * b.Beat * tied, amp * b.Rng.Range(0.9f, 1.05f) * (n.At % b.Steps == 0 ? 1.06f : 0.97f), pan, hall);
        }

        /// Whole chords that lie under everything.
        static void Lay(Band b, Way way, List<Chord> chords, int low, int count, float amp, float hall, float width = 0.5f)
        {
            foreach (Chord c in chords)
            {
                int[] v = Band.Voicing(c, low, count);
                for (int i = 0; i < v.Length; i++)
                    b.Hold(way, v[i], c.At, c.Beats * b.Beat, amp, 0.5f + width * ((v.Length == 1 ? 0.5f : i / (v.Length - 1f)) - 0.5f), hall);
            }
        }

        static void Bass(Band b, Way way, List<Chord> chords, int low, float amp, float hall, float tied = 0.94f)
        {
            // each step goes to the nearest tone of that name, not always to the lowest: a bass that walks
            int before = low + 5;
            foreach (Chord c in chords)
            {
                int m = Band.BassOf(c, low);
                if (m + 12 <= low + 14 && Math.Abs(m + 12 - before) < Math.Abs(m - before)) m += 12;
                b.Hold(way, m, c.At, c.Beats * b.Beat * tied, amp, 0.5f, hall);
                before = m;
            }
        }

        /// A picture of a bar on the tones of the chord: 0 = bass, 1, 2, 3 ... = chord tones upwards, "." = nothing.
        static void Pattern(Band b, List<Chord> chords, string picture, int low, Action<int, float, float> play)
        {
            string[] signs = picture.Split(' ');
            foreach (Chord c in chords)
            {
                int[] v = Band.Voicing(c, low, 8);
                int bass = Band.BassOf(c, low - 12);
                int steps = (int)Math.Round(signs.Length * c.Beats / b.Steps);
                for (int i = 0; i < steps; i++)
                {
                    if (signs[i] == ".") continue;
                    int k = signs[i][0] - '0';
                    play(k == 0 ? bass : v[k - 1], c.At + i * b.Steps / (float)signs.Length, i == 0 ? 1 : i % 2 == 0 ? 0.82f : 0.68f);
                }
            }
        }

        /// The low tone of each chord as a quick figure of the bows: r = ground tone, f = fifth, o = octave.
        static void Drive(Band b, Way way, List<Chord> chords, string figure, int low, float seconds, float amp, float pan, float hall)
        {
            foreach (Chord c in chords)
            {
                int root = Band.BassOf(c, low), steps = (int)Math.Round(figure.Length * c.Beats / b.Steps);
                for (int i = 0; i < steps; i++)
                {
                    if (figure[i] == '.') continue;
                    char s = char.ToLowerInvariant(figure[i]);
                    int m = s == 'r' ? root : s == 'f' ? root + 7 : root + 12;
                    b.Hold(way, m, c.At + i * b.Steps / (float)figure.Length + b.Loose(0.005f), seconds, amp * (char.IsUpper(figure[i]) ? 1 : 0.68f), pan, hall);
                }
            }
        }

        static List<Chord> In(List<Chord> chords, Band b, int fromBar, int bars)
        {
            var part = new List<Chord>();
            foreach (Chord c in chords) if (c.At >= fromBar * b.Steps - 0.01f && c.At < (fromBar + bars) * b.Steps - 0.01f) part.Add(c);
            return part;
        }

        // ---------------------------------------------------------------- Hearthfolk

        const string HearthTune =
            "g4:1 c5:1.5 d5:.5 e5:1 | d5:1.5 c5:.5 b4:1 g4:1 | a4:1 c5:1.5 b4:.5 a4:1 | a4:3 -:1 |" +
            "g4:1 c5:1.5 d5:.5 e5:1 | f5:1.5 e5:.5 d5:1 c5:1 | d5:3 c5:1 | b4:3 -:1";
        const string HearthAnswer =
            "g4:1 c5:1.5 d5:.5 e5:1 | d5:1.5 c5:.5 b4:1 d5:1 | c5:1 e5:1.5 d5:.5 c5:1 | a4:3 c5:1 |" +
            "e5:1.5 d5:.5 c5:1 g4:1 | a4:1 d5:1.5 c5:.5 a4:1 | b4:1 c5:.5 d5:.5 b4:1 g4:1 | c5:3 -:1";
        const string HearthField =
            "e4:2 c4:1 d4:1 | c4:2 a3:2 | g3:1 c4:1 e4:1 g4:1 | d4:3 -:1 | e4:2 c4:1 d4:1 | f4:2 e4:1 c4:1 | d4:1 e4:1 f4:1 a4:1 | g4:3 -:1";
        const string HearthEnd =
            "g4:1 c5:1.5 d5:.5 e5:1 | d5:1.5 c5:.5 b4:1 g4:1 | a4:1 c5:1.5 b4:.5 a4:1 | a4:3 -:1 |" +
            "e5:1.5 f5:.5 g5:1 e5:1 | c5:1 f5:1 d5:1 b4:1 | c5:4 | -:4";

        static Pcm HearthPeace(Band b)
        {
            List<Chord> all = b.Chords(
                "C G/B Am F C/E F Gsus4 G   C G/B Am F C/E Dm G C " +
                "Am F C G Am F Dm G   C G/B Am F C/E F,G C C");
            void Lute(int midi, float at, float loud, float amp, float pan) => b.Pluck("lute", midi, 2.6f, 0.45f, 0.35f, at + b.Loose(), amp * loud * b.Rng.Range(0.85f, 1.05f), pan, 0.3f);

            Pattern(b, In(all, b, 0, 16), "0 2 3 4 3 5 4 3", 52, (m, at, loud) => Lute(m, at, loud, 0.66f, 0.36f));
            Pattern(b, In(all, b, 16, 8), "0 . 3 . 4 . 3 2", 52, (m, at, loud) => Lute(m, at, loud, 0.62f, 0.36f));
            Pattern(b, In(all, b, 24, 7), "0 2 3 4 3 5 4 3", 52, (m, at, loud) => Lute(m, at, loud, 0.66f, 0.36f));
            Pattern(b, In(all, b, 31, 1), "0 . . . 3 . . .", 52, (m, at, loud) => Lute(m, at, loud, 0.6f, 0.36f));

            Sing(b, Flute, b.Read(HearthTune), 0.28f, 0.6f, 0.5f);
            foreach (Note n in b.Read(HearthAnswer, 8))                          // the lute answers, the flute only at the end of the line
                b.Pluck("lute", n.Midi, 2.6f, 0.3f, 0.35f, n.At + b.Loose(), 0.95f, 0.44f, 0.4f);
            Sing(b, Flute, b.Read("-:4 | -:4 | -:4 | -:3 c5:1 | e5:1.5 d5:.5 c5:1 g4:1 | a4:1 d5:1.5 c5:.5 a4:1 | b4:1 c5:.5 d5:.5 b4:1 g4:1 | c5:3 -:1", 8), 0.26f, 0.62f, 0.5f);
            Sing(b, Strings, b.Read(HearthField, 16), 0.34f, 0.55f, 0.5f);
            Sing(b, Flute, b.Read("-:4 | -:4 | -:2 e5:1 g5:1 | d5:3 -:1 | -:4 | -:4 | -:4 | b4:2 d5:2", 16), 0.18f, 0.66f, 0.7f);
            Sing(b, Flute, b.Read(HearthEnd, 24), 0.29f, 0.6f, 0.5f);
            Sing(b, Fiddle, b.Read("e4:4 | d4:4 | c4:4 | c4:4 | g4:2 e4:2 | f4:2 g4:2 | e4:4 | -:4", 24), 0.2f, 0.4f, 0.5f);

            Lay(b, Pad, In(all, b, 4, 27), 52, 3, 0.1f, 0.5f, 0.7f);
            Bass(b, Pad, all, 36, 0.2f, 0.25f);
            b.Beats("frame", "o..... o. | o..... oo", 8, 23, 0.6f, 0.5f, 0.3f);
            b.Beats("finger", "..o...o. | ..o..oo.", 12, 19, 0.45f, 0.64f, 0.35f);
            b.Beats("seeds", "o.oo o.oo o.oo o.oo", 16, 8, 0.24f, 0.7f, 0.2f);
            return b.Done(0.1f, 0.5f, 0.42f, 0.75f);
        }

        static Pcm HearthWar(Band b)
        {
            List<Chord> all = b.Chords(
                "Am G Am F Am F G G   Am G Am F C/E Dm G C " +
                "Am F C G Am F Dm G   Am G Am F C/E F,G Am G");
            Drive(b, Bows, all, "RrfrRrfrRrfrRfof", 45, 0.13f, 0.34f, 0.36f, 0.22f);
            Drive(b, Bows, all, "R.r.R.r.R.r.R.rr", 33, 0.16f, 0.42f, 0.6f, 0.2f);
            Bass(b, Low, all, 33, 0.24f, 0.3f, 0.8f);
            Lay(b, Tremble, all, 57, 3, 0.1f, 0.4f, 0.8f);

            // the hero's theme, wide and in the horns
            Sing(b, Horn, b.Read("g3:1 c4:2 d4:1 | e4:3 d4:1 | c4:2 a3:2 | a3:4 | g3:1 c4:2 d4:1 | f4:3 e4:1 | d4:4 | b3:3 -:1"), 0.4f, 0.44f, 0.5f);
            Sing(b, Horn, b.Read("g3:1 c4:2 d4:1 | e4:3 d4:1 | c4:2 e4:2 | a4:3 g4:1 | e4:2 c4:2 | d4:2 a3:2 | b3:2 d4:2 | c4:4", 8), 0.42f, 0.44f, 0.5f);
            Sing(b, Strings, b.Read("e5:2 c5:1 d5:1 | c5:2 a4:2 | g4:1 c5:1 e5:1 g5:1 | d5:4 | e5:2 c5:1 d5:1 | f5:2 e5:1 c5:1 | d5:1 e5:1 f5:1 a5:1 | g5:4", 16), 0.36f, 0.6f, 0.5f);
            Sing(b, Low, b.Read("a2:4 | f2:4 | c3:4 | g2:4 | a2:4 | f2:4 | d3:4 | g2:4", 16), 0.3f, 0.4f, 0.4f);
            Sing(b, Horn, b.Read("g3:1 c4:2 d4:1 | e4:3 d4:1 | c4:2 a3:2 | a3:4 | e4:1.5 f4:.5 g4:1 e4:1 | c4:1 f4:1 d4:1 b3:1 | e4:4 | d4:4", 24), 0.44f, 0.44f, 0.5f);
            Sing(b, Strings, b.Read("g4:1 c5:2 d5:1 | e5:3 d5:1 | c5:2 a4:2 | a4:4 | e5:1.5 f5:.5 g5:1 e5:1 | c5:1 f5:1 d5:1 b4:1 | e5:4 | d5:4", 24), 0.3f, 0.6f, 0.5f);

            b.Beats("great", "X.....x. x..x....", 0, 8, 0.62f, 0.5f, 0.35f);
            b.Beats("great", "X.....x. X..x..x. | X.....x. X.x.x.xx", 8, 24, 0.66f, 0.5f, 0.35f);
            b.Beats("skin", "..x.x..x ..x.x.xx", 4, 28, 0.42f, 0.36f, 0.3f);
            b.Beats("tap", "x.oox.oo x.oox.xo", 8, 24, 0.3f, 0.68f, 0.25f);
            foreach (int bar in new[] { 7, 15, 23, 31 }) b.Drum("swell", (bar + 1) * 4 - 3f / b.Beat, 0.34f, 0.55f, 0.4f);
            return b.Done(0.12f, 0.45f, 0.4f, 0.65f);
        }

        // ---------------------------------------------------------------- Liraen

        static List<Chord> LiraenChords(Band b) => b.Chords(
            "Dm Dm C C Am G Dm Dm   Dm Dm C C Am G Dm Dm   Dm F C C Am G Dm Dm   F C G Dm F C Am Am   Dm Dm C C Am G Dm Dm");

        static Pcm LiraenPeace(Band b)
        {
            List<Chord> all = LiraenChords(b);
            Pattern(b, all, "0 2 4 5 4 2", 50, (m, at, loud) => b.Pluck("harp", m, 3f, 0.62f, 0.2f, at + b.Loose(0.014f), 0.68f * loud * b.Rng.Range(0.8f, 1.05f), 0.4f, 0.5f));
            Bass(b, Pad, all, 38, 0.17f, 0.3f);
            Lay(b, Oo, In(all, b, 8, 32), 57, 3, 0.085f, 0.8f, 0.8f);

            // drops of the thumb piano between the leaves: always on tones of d f g a c
            int[] drops = { 74, 77, 79, 81, 84, 86 };
            for (int bar = 0; bar < b.Bars; bar++)
                for (int i = 0; i < 2; i++)
                    if (b.Rng.Next() < (bar < 8 ? 0.8f : 0.5f)) b.Strike("kalimba", drops[b.Rng.Int(drops.Length)], bar * 6 + b.Rng.Int(6) + b.Loose(), b.Rng.Range(0.2f, 0.44f), b.Rng.Range(0.15f, 0.85f), 0.7f);

            Sing(b, WoodFlute, b.Read("a4:2 c5:1 d5:2 c5:1 | a4:5 -:1 | g4:2 a4:1 c5:2 a4:1 | g4:5 -:1 | e4:2 g4:1 a4:3 | b4:2 a4:1 g4:3 | a4:6 | -:6", 8), 0.27f, 0.56f, 0.7f);
            Sing(b, WoodFlute, b.Read("d5:3 f5:2 d5:1 | c5:2 a4:1 c5:3 | e5:3 d5:2 c5:1 | g4:5 -:1 | a4:2 c5:1 e5:2 d5:1 | b4:2 d5:1 g5:3 | f5:2 e5:1 d5:3 | d5:3 -:3", 16), 0.27f, 0.56f, 0.7f);
            Sing(b, Ah, b.Read("a4:6 | g4:6 | b4:3 d5:3 | a4:6 | c5:6 | g4:3 e4:3 | a4:6 | e4:6", 24), 0.2f, 0.5f, 0.9f);
            Sing(b, WoodFlute, b.Read("-:6 | -:3 e5:2 c5:1 | -:6 | -:3 a5:2 f5:1 | -:6 | -:3 g5:2 e5:1 | c5:2 b4:1 a4:3 | -:6", 24), 0.26f, 0.68f, 0.9f);
            Sing(b, WoodFlute, b.Read("a4:2 c5:1 d5:2 c5:1 | a4:5 -:1 | g4:2 a4:1 c5:2 a4:1 | g4:5 -:1 | e4:2 g4:1 a4:3 | b4:2 a4:1 g4:3 | d4:6 | -:6", 32), 0.27f, 0.56f, 0.7f);
            Sing(b, Fiddle, b.Read("f4:6 | f4:6 | e4:6 | e4:6 | c4:6 | d4:6 | f4:6 | -:6", 32), 0.16f, 0.36f, 0.7f);
            b.Beats("frame", "o..o.. | o....o", 16, 24, 0.55f, 0.5f, 0.5f);
            b.Beats("seeds", "o.oo.o", 16, 24, 0.24f, 0.7f, 0.4f);
            return b.Done(0.09f, 0.72f, 0.36f, 0.95f);
        }

        static Pcm LiraenWar(Band b)
        {
            List<Chord> all = LiraenChords(b);
            Drive(b, Bows, all, "RrrRrrRrrRff", 38, 0.1f, 0.36f, 0.4f, 0.28f);
            Drive(b, Bows, all, "R..o..R..o.f", 50, 0.12f, 0.24f, 0.64f, 0.3f);
            Bass(b, Low, all, 38, 0.2f, 0.35f, 0.85f);
            Lay(b, Tremble, all, 57, 3, 0.1f, 0.5f, 0.8f);

            // logs of the forest: three against two
            foreach (Chord c in all)
            {
                int[] v = Band.Voicing(c, 57, 4);
                for (int i = 0; i < 12; i++)
                {
                    if (i % 3 != 0 && b.Rng.Next() < 0.3f) continue;
                    b.Strike("logs", v[(i * 2 + (int)c.At) % 4], c.At + i * 0.5f + b.Loose(0.005f), i % 3 == 0 ? 0.62f : 0.34f, i % 2 == 0 ? 0.26f : 0.72f, 0.4f);
                }
            }
            b.Beats("great", "X..x.. | X..x.x", 0, 40, 0.58f, 0.5f, 0.45f);
            b.Beats("frame", "x.xx.x x.xxxx", 0, 40, 0.34f, 0.42f, 0.35f);
            b.Beats("tap", "x.ox.o x.oxoo", 8, 32, 0.32f, 0.75f, 0.35f);

            Sing(b, WoodFlute, b.Read("d5:1 c5:1 a4:1 d5:3 | -:6 | c5:1 a4:1 g4:1 c5:3 | -:6 | a4:1 c5:1 e5:1 d5:3 | b4:1 d5:1 g5:3 -:1 | f5:1 e5:1 d5:4 | -:6"), 0.36f, 0.62f, 0.6f);
            Sing(b, Strings, b.Read("a4:2 c5:1 d5:2 c5:1 | a4:6 | g4:2 a4:1 c5:2 a4:1 | g4:6 | e4:2 g4:1 a4:3 | b4:2 a4:1 g4:3 | a4:6 | d5:6", 8), 0.4f, 0.56f, 0.5f);
            Sing(b, Strings, b.Read("d5:3 f5:2 d5:1 | c5:2 a4:1 c5:3 | e5:3 d5:2 c5:1 | g4:6 | a4:2 c5:1 e5:2 d5:1 | b4:2 d5:1 g5:3 | f5:2 e5:1 d5:3 | d5:6", 16), 0.42f, 0.56f, 0.5f);
            Sing(b, Horn, b.Read("d4:6 | c4:6 | g3:3 c4:3 | e4:6 | c4:6 | b3:3 d4:3 | a3:6 | d4:6", 16), 0.26f, 0.4f, 0.5f);
            Sing(b, Ah, b.Read("a4:6 | g4:6 | b4:3 d5:3 | a4:6 | c5:6 | g4:3 e4:3 | a4:6 | e5:6", 24), 0.4f, 0.5f, 0.8f);
            Sing(b, Horn, b.Read("f3:3 a3:3 | g3:6 | d4:6 | d4:3 a3:3 | f4:3 c4:3 | e4:6 | c4:3 a3:3 | a3:6", 24), 0.34f, 0.42f, 0.5f);
            Sing(b, Strings, b.Read("a4:2 c5:1 d5:2 c5:1 | a4:6 | g4:2 a4:1 c5:2 a4:1 | g4:6 | e5:2 g5:1 a5:3 | b4:2 d5:1 g5:3 | f5:2 e5:1 d5:3 | d5:6", 32), 0.42f, 0.56f, 0.5f);
            foreach (int bar in new[] { 7, 23, 39 }) b.Drum("swell", (bar + 1) * 6 - 3f / b.Beat, 0.32f, 0.45f, 0.4f);
            return b.Done(0.115f, 0.6f, 0.38f, 0.75f);
        }

        // ---------------------------------------------------------------- Dorrim

        const string DorrimSong = "d3:2 a3:2 | g3:1 f3:1 d3:2 | f3:2 d3:1 f3:1 | g3:3 e3:1 | d3:2 a3:2 | bb3:1 a3:1 g3:2 | f3:1 d3:1 g3:1 e3:1 | d3:4";
        const string DorrimHigh = "c4:2 a3:2 | g3:2 e3:2 | bb3:2 g3:1 a3:1 | a3:4 | d4:2 bb3:2 | c4:1 a3:1 f3:2 | g3:1 a3:1 bb3:1 g3:1 | a3:4";

        static List<Chord> DorrimChords(Band b) => b.Chords("Dm Dm Bb C Dm Gm Bb,C Dm   F C Gm Dm Bb F Gm A   Dm Dm Bb C Dm Gm Bb,C Dm");

        static Pcm DorrimPeace(Band b)
        {
            List<Chord> all = DorrimChords(b);
            Sing(b, Hum, b.Read(DorrimSong), 0.44f, 0.46f, 0.6f);
            Sing(b, Hum, b.Read("d2:4 | d2:4 | bb1:4 | c2:4 | d2:4 | g2:4 | bb1:2 c2:2 | d2:4"), 0.3f, 0.54f, 0.5f);
            Sing(b, Oh, b.Read(DorrimHigh, 8), 0.44f, 0.46f, 0.7f);
            Sing(b, Hum, b.Read("a3:4 | e3:4 | d3:4 | f3:4 | f3:4 | a3:4 | d3:4 | c#3:4", 8), 0.34f, 0.6f, 0.6f);
            Sing(b, Oh, b.Read(DorrimSong, 16), 0.42f, 0.44f, 0.7f);
            Sing(b, Hum, b.Read("a3:4 | a3:4 | bb3:4 | c4:4 | a3:4 | bb3:4 | bb3:2 c4:2 | a3:4", 16), 0.3f, 0.6f, 0.6f);
            Bass(b, Sub, all, 36, 0.24f, 0.2f);
            Lay(b, Pad, In(all, b, 8, 16), 50, 3, 0.07f, 0.6f, 0.7f);

            // stones that ring, like a slow clock in the deep hall
            Pattern(b, In(all, b, 4, 20), "3 . 5 . 4 . 6 .", 62, (m, at, loud) => b.Strike("stones", m, at + b.Loose(0.012f), 0.42f * loud * b.Rng.Range(0.7f, 1.1f), 0.66f, 0.8f));
            Sing2(b, "stones", b.Read("-:4 | -:3 a5:1 | -:4 | -:2 g5:1 e5:1 | -:4 | -:3 d5:1 | -:4 | f5:1 a5:1 d5:2", 16), 0.5f, 0.32f, 0.8f);
            // somebody works, two halls away
            b.Beats("frame", "o....... o.......", 0, 24, 0.5f, 0.5f, 0.6f);
            foreach (int bar in new[] { 1, 3, 5, 7, 9, 11, 13, 15, 17, 19, 21, 23 })
            {
                b.Strike("anvil", 79, bar * 4 + 1 + b.Loose(), 0.13f, 0.8f, 1.6f);
                if (bar % 4 == 3) b.Strike("anvil", 79, bar * 4 + 2.5f + b.Loose(), 0.1f, 0.8f, 1.6f);
            }
            return b.Done(0.095f, 0.85f, 0.4f, 0.9f);
        }

        /// A tune on something that is struck.
        static void Sing2(Band b, string thing, List<Note> notes, float amp, float pan, float hall)
        {
            foreach (Note n in notes) b.Strike(thing, n.Midi, n.At + b.Loose(), amp * b.Rng.Range(0.88f, 1.05f), pan, hall);
        }

        static Pcm DorrimWar(Band b)
        {
            List<Chord> all = DorrimChords(b);
            Drive(b, Bows, all, "R.rrR.rrR.rrRrff", 38, 0.13f, 0.4f, 0.38f, 0.25f);
            Drive(b, Low, all, "R...R...R...R.R.", 26, 0.34f, 0.4f, 0.56f, 0.35f);
            Bass(b, Sub, all, 26, 0.24f, 0.1f);
            Lay(b, Tremble, all, 53, 3, 0.09f, 0.4f, 0.8f);
            Sing(b, Oh, b.Read(DorrimSong), 0.55f, 0.46f, 0.6f);
            Sing(b, Low, b.Read(DorrimSong), 0.3f, 0.56f, 0.5f);
            Sing(b, Horn, b.Read(DorrimHigh, 8), 0.46f, 0.42f, 0.6f);
            Sing(b, Oh, b.Read(DorrimHigh, 8), 0.42f, 0.6f, 0.6f, 12);
            Sing(b, Low, b.Read("f2:4 | c3:4 | g2:4 | d3:4 | bb2:4 | f2:4 | g2:4 | a2:4", 8), 0.34f, 0.5f, 0.4f);
            Sing(b, Oh, b.Read(DorrimSong, 16), 0.55f, 0.46f, 0.6f);
            Sing(b, Horn, b.Read(DorrimSong, 16), 0.38f, 0.4f, 0.6f, 12);
            Sing(b, Strings, b.Read("a4:4 | a4:4 | bb4:4 | c5:4 | d5:4 | d5:4 | f5:2 e5:2 | d5:4", 16), 0.3f, 0.64f, 0.6f);

            b.Beats("great", "X...x...X...x.x. | X...x...X.x.x.xx", 0, 24, 0.68f, 0.5f, 0.4f);
            b.Beats("skin", "..xo..xo..xo..xx", 4, 20, 0.44f, 0.36f, 0.35f);
            for (int bar = 0; bar < b.Bars; bar++)                               // the hammer keeps the time
            {
                b.Strike("anvil", 74, bar * 4 + 1 + b.Loose(0.005f), 0.46f, 0.68f, 0.6f);
                b.Strike("anvil", 74, bar * 4 + 3 + b.Loose(0.005f), 0.52f, 0.68f, 0.6f);
                if (bar % 2 == 1) b.Strike("anvil", 81, bar * 4 + 3.5f + b.Loose(0.005f), 0.34f, 0.72f, 0.6f);
            }
            foreach (int bar in new[] { 7, 15, 23 }) b.Drum("swell", (bar + 1) * 4 - 3f / b.Beat, 0.32f, 0.5f, 0.4f);
            return b.Done(0.125f, 0.72f, 0.42f, 0.7f);
        }

        // ---------------------------------------------------------------- Gorrak

        const string GorrakRoad = "b4:3 a4:.5 g4:.5 | a4:1 g4:1 f4:1 e4:1 | f4:2 a4:1 g4:1 | e4:4 | g4:2 b4:1 d5:1 | c5:1.5 b4:.5 a4:1 f4:1 | g4:1 f4:1 e4:2 | -:4";
        const string GorrakFar = "e5:3 d5:1 | b4:2 d5:1 b4:1 | c5:2 a4:1 c5:1 | b4:4 | e5:2 g5:1 e5:1 | f5:1.5 e5:.5 c5:1 a4:1 | b4:1 a4:1 g4:1 f4:1 | e4:4";

        static Pcm GorrakPeace(Band b)
        {
            // the held tone of the throat, always there, breathing every two bars
            for (int bar = 0; bar < b.Bars; bar += 2)
            {
                b.Hold(Throat, 40, bar * 4, 7.4f * b.Beat, 0.3f, 0.46f, 0.4f);
                b.Hold(Throat, 47, bar * 4 + 0.5f, 6.6f * b.Beat, 0.13f, 0.58f, 0.5f);
            }
            Sing(b, BoneFlute, b.Read(GorrakRoad), 0.31f, 0.6f, 0.75f);
            // the same road, now a fiddle with one string goes with it
            Sing(b, Fiddle, b.Read(GorrakRoad, 8), 0.33f, 0.42f, 0.55f, -12);
            Sing(b, BoneFlute, b.Read("-:4 | -:4 | -:4 | -:1 b4:1 d5:1 e5:1 | -:4 | -:4 | -:4 | -:1 e5:1 d5:1 b4:1", 8), 0.2f, 0.7f, 1);
            Sing(b, BoneFlute, b.Read(GorrakFar, 16), 0.31f, 0.6f, 0.75f);
            Sing(b, Fiddle, b.Read("b3:4 | g3:4 | a3:4 | e3:4 | c4:4 | a3:4 | g3:2 f3:2 | e3:4", 16), 0.28f, 0.4f, 0.55f);
            // a song for children who can not sleep: they are why these people went south
            foreach (Note n in b.Read("e4:2 g4:1 a4:1 | b4:3 -:1 | a4:2 g4:1 f4:1 | e4:3 -:1 | e4:2 g4:1 a4:1 | b4:2 d5:2 | c5:1 b4:1 a4:1 f4:1 | e4:3 -:1", 24))
                b.Pluck("horsehair", n.Midi, 2.4f, 0.5f, 0.3f, n.At + b.Loose(0.014f), 0.95f, 0.5f, 0.5f);
            foreach (Note n in b.Read("e3:2 b3:2 | g3:2 b3:2 | f3:2 a3:2 | e3:2 b3:2 | c3:2 g3:2 | g3:2 b3:2 | f3:2 a3:2 | e3:2 b3:2", 24))
                b.Pluck("horsehair", n.Midi, 2.4f, 0.5f, 0.3f, n.At + b.Loose(0.014f), 0.62f, 0.42f, 0.4f);
            Sing(b, Hum, b.Read("b3:4 | b3:4 | a3:4 | g3:4 | g3:4 | b3:4 | a3:4 | b3:4", 24), 0.17f, 0.6f, 0.7f);
            Sing(b, BoneFlute, b.Read(GorrakRoad, 32), 0.3f, 0.6f, 0.75f);
            Sing(b, Fiddle, b.Read("e3:4 | e3:4 | f3:4 | e3:4 | g3:4 | f3:4 | e3:4 | b3:4", 32), 0.24f, 0.4f, 0.55f);

            // feet, and things that hang from the packs
            b.Beats("frame", "x..... o. | x..... oo", 0, 24, 0.42f, 0.5f, 0.35f);
            b.Beats("frame", "o....... | o.....o.", 24, 8, 0.3f, 0.5f, 0.35f);
            b.Beats("frame", "x..... o. | x..... oo", 32, 8, 0.42f, 0.5f, 0.35f);
            b.Beats("bones", "...o..o. | ...o..oo", 4, 20, 0.36f, 0.72f, 0.4f);
            b.Beats("bones", "...o..o. | ...o..oo", 32, 8, 0.36f, 0.72f, 0.4f);
            return b.Done(0.09f, 0.6f, 0.45f, 0.75f);
        }

        static Pcm GorrakWar(Band b)
        {
            List<Chord> all = b.Chords("E5 E5 F5 E5 G5 F5 E5 E5   E5 E5 F5 E5 G5 F5 E5 E5   E5 G5 F5 E5 C5 F5 G5,F5 E5   E5 E5 F5 E5 C5 G5 F5 E5   E5 E5 F5 E5 G5 F5 E5 E5");
            Drive(b, Bows, all, "R..R..R.R..R..Rf", 40, 0.12f, 0.42f, 0.4f, 0.22f);         // three, three, two
            Drive(b, Low, all, "R.....R.....R...", 28, 0.3f, 0.42f, 0.56f, 0.3f);
            for (int bar = 0; bar < b.Bars; bar += 2) b.Hold(Throat, 40, bar * 4, 7.6f * b.Beat, 0.24f, 0.5f, 0.3f);

            foreach (Chord c in all)                                                            // "hu! hu!"
            {
                int m = Band.BassOf(c, 40);
                if (c.At < 32 || c.At >= 96 && c.At < 128) { b.Hold(Hu, m + 7, c.At + 3, 0.16f, 0.5f, 0.5f, 0.5f); continue; }
                foreach (float at in new[] { 0f, 1.5f, 3f }) if (at < c.Beats) b.Hold(Hu, m + (at == 3 ? 12 : 7), c.At + at + b.Loose(0.012f), 0.16f, at == 0 ? 0.6f : 0.46f, 0.5f, 0.5f);
            }
            Sing(b, Horn, b.Read("e3:3 -:1 | -:3 e3:1 | f3:3 -:1 | e3:3 -:1 | g3:3 -:1 | f3:3 -:1 | e3:4 | -:2 e3:1 f3:1"), 0.42f, 0.44f, 0.5f);
            Sing(b, Horn, b.Read(GorrakRoad, 8), 0.42f, 0.44f, 0.5f, -12);
            Sing(b, BoneFlute, b.Read(GorrakRoad, 8), 0.24f, 0.66f, 0.6f);
            Sing(b, Horn, b.Read(GorrakFar, 16), 0.44f, 0.44f, 0.5f, -12);
            Sing(b, Strings, b.Read(GorrakFar, 16), 0.3f, 0.6f, 0.5f);
            // the song for the children again, loud and in the low horns: it is still the same reason
            Sing(b, Low, b.Read("e3:2 g3:1 a3:1 | b3:4 | a3:2 g3:1 f3:1 | e3:4 | e3:2 g3:1 a3:1 | b3:2 d4:2 | c4:1 b3:1 a3:1 f3:1 | e3:4", 24), 0.46f, 0.46f, 0.5f);
            Lay(b, Tremble, In(all, b, 24, 8), 52, 3, 0.12f, 0.5f, 0.8f);
            Sing(b, Horn, b.Read(GorrakRoad, 32), 0.44f, 0.44f, 0.5f, -12);
            Sing(b, Strings, b.Read(GorrakRoad, 32), 0.3f, 0.6f, 0.5f);

            b.Beats("great", "X.....X. ....X...", 0, 40, 0.66f, 0.5f, 0.35f);
            b.Beats("skin", "X.oX.oX. XooX.oXx | X.oX.oX. XoxXoxXX", 0, 24, 0.42f, 0.38f, 0.28f);
            b.Beats("skin", "X..X..X. X..X..Xx", 24, 8, 0.4f, 0.38f, 0.28f);
            b.Beats("skin", "X.oX.oX. XooX.oXx | X.oX.oX. XoxXoxXX", 32, 8, 0.44f, 0.38f, 0.28f);
            b.Beats("bones", "..x...x. ..x...x.", 8, 32, 0.42f, 0.72f, 0.3f);
            return b.Done(0.125f, 0.45f, 0.45f, 0.6f);
        }

        // ---------------------------------------------------------------- the quiet ones

        /// Before the game: the hero's theme, one tone after the other, as if somebody remembered it.
        static Pcm Title(Band b)
        {
            List<Chord> all = b.Chords("C Am F G   C Em F G   Am F C/E G   F Gsus4,G C C");
            Lay(b, Pad, all, 55, 3, 0.12f, 0.7f, 0.8f);
            Bass(b, Pad, all, 36, 0.2f, 0.4f);
            Pattern(b, In(all, b, 0, 14), "0 . 2 . 3 . 4 .", 55, (m, at, loud) => b.Pluck("harp", m, 3f, 0.7f, 0.2f, at + b.Loose(0.015f), 0.68f * loud, 0.4f, 0.6f));
            foreach (Note n in b.Read("g4:1 c5:3 | -:1 d5:1 e5:2 | c5:2 a4:2 | b4:3 -:1 | g4:1 c5:3 | -:1 d5:1 g5:2 | a5:1 g5:1 e5:1 c5:1 | d5:3 -:1 |" +
                                      "e5:1 d5:1 c5:2 | a4:1 c5:1 f5:2 | e5:2 g4:2 | b4:3 g4:1 | a4:1 c5:1 e5:1 f5:1 | d5:2 b4:2 | c5:4 | -:4"))
                b.Strike("chime", n.Midi, n.At + b.Loose(0.015f), 0.4f, 0.58f, 0.9f);
            Sing(b, Strings, b.Read("-:4 | -:4 | -:4 | -:4 | e4:4 | g4:4 | a4:4 | g4:4 | e4:4 | f4:4 | g4:4 | d4:4 | f4:4 | g4:4 | e4:4 | -:4"), 0.22f, 0.44f, 0.7f);
            Sing(b, Oo, b.Read("-:4 | -:4 | -:4 | -:4 | -:4 | -:4 | -:4 | -:4 | c5:4 | a4:4 | g4:4 | b4:4 | c5:4 | d5:2 b4:2 | g4:4 | -:4"), 0.24f, 0.56f, 0.9f);
            return b.Done(0.08f, 0.8f, 0.36f, 0.95f);
        }

        /// For Ysmere: the hero's theme comes down from above, e d c g. High voices, rims of glass, no drum.
        static Pcm Goddess(Band b)
        {
            List<Chord> all = b.Chords("Fmaj7 G Em Am   Fmaj7 G C C   Dm Em Fmaj7 G   F G C C");
            Lay(b, Oo, all, 57, 4, 0.12f, 0.9f, 0.9f);
            Bass(b, Pad, all, 41, 0.12f, 0.5f);
            Lay(b, Glass, all, 72, 2, 0.055f, 1, 0.9f);
            Sing(b, Ah, b.Read("-:4 | -:4 | e5:2 d5:2 | c5:4 | a4:2 c5:2 | b4:2 d5:2 | c5:4 | g4:4 | f4:2 a4:2 | g4:2 b4:2 | e5:2 d5:2 | d5:2 b4:2 | c5:2 a4:2 | d5:2 b4:2 | c5:4 | -:4"), 0.22f, 0.5f, 1);
            Sing(b, Glass, b.Read("e5:1 d5:1 c5:2 | -:4 | -:4 | e5:1 d5:1 c5:2 | -:4 | -:4 | -:1 e5:1 d5:1 g5:1 | -:4 | -:4 | -:4 | e5:1 d5:1 c5:2 | -:4 | -:4 | -:4 | e5:1 d5:1 c5:1 g4:1 | c5:4"), 0.2f, 0.62f, 1, 12);
            foreach (var hit in new[] { (0f, 77), (12f, 76), (24f, 79), (32f, 74), (44f, 79), (56f, 84) }) b.Strike("bell", hit.Item2, hit.Item1, 0.2f, 0.4f, 1.2f);
            return b.Done(0.07f, 0.95f, 0.32f, 1.05f);
        }

        /// The dark between two lives: almost nothing. A deep tone that breathes, and far away the two tones c and g.
        static Pcm Dark(Band b)
        {
            for (int bar = 0; bar < b.Bars; bar += 2)
            {
                b.Hold(Deep, 36, bar * 4, 6.2f * b.Beat, 0.5f, 0.5f, 0.3f);
                b.Hold(DeepPad, bar % 4 == 0 ? 43 : 48, bar * 4 + 2, 4.8f * b.Beat, 0.2f, bar % 4 == 0 ? 0.36f : 0.64f, 0.9f);
            }
            b.Hold(DeepPad, 51, 17, 6f * b.Beat, 0.1f, 0.6f, 1.2f);
            b.Hold(DeepPad, 53, 25, 6f * b.Beat, 0.09f, 0.4f, 1.2f);
            b.Hold(DeepPad, 52, 33, 7f * b.Beat, 0.12f, 0.5f, 1.2f);         // at the end the third is a bright one
            b.Strike("bell", 72, 6, 0.09f, 0.62f, 1.6f);
            b.Strike("bell", 67, 22, 0.07f, 0.36f, 1.6f);
            b.Strike("bell", 72, 38, 0.08f, 0.55f, 1.6f);
            return b.Done(0.05f, 1f, 0.55f, 1f);
        }

        static readonly Way
            Deep = new Way { Wave = "sub", Voices = 2, Cents = 4, Attack = 2.6f, Release = 2.8f, Vibrato = 0 },
            DeepPad = new Way { Wave = "strings", Voices = 5, Cents = 10, Attack = 2.4f, Release = 2.8f, Vibrato = 0.002f };
    }
}
