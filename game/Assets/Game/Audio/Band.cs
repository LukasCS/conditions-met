// The players and the hall: turns notes into the samples of one endless piece of music.
// A piece is a ring. A note that is still sounding at the end goes on at the start, and the echo of the last bar lies over the
// first one. So the join cannot be heard, and two pieces of the same length can run side by side (peace and war).
// Plain C# without Unity. Written for speed: it runs in the background while the game runs.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace CM.Audio
{
    /// How a player holds a note.
    internal sealed class Way
    {
        public string Wave;                       // name of the wave table, see Band.Harmonic
        public string Bright;                     // table that is mixed in when the note is loud, or null
        public int Voices = 1;                    // players in unison
        public float Cents;                       // how far they are apart
        public float Attack = 0.05f, Release = 0.2f, Sag;   // Sag 0..1: how much the note loses while it is held
        public float Vibrato = 0.003f, VibratoAfter = 0.3f, VibratoRate = 5.2f;
        public float Scoop;                       // the note is found from below: part of its pitch
        public float Breath, BreathQ = 4;         // noise around the pitch
        public float Shake;                       // loudness trembles: strings that play quick bows, a rough throat
        public float ShakeRate = 11;
    }

    internal sealed class Band
    {
        public const int Rate = 32000;
        const int Size = 2048, Mask = Size - 1, Block = 32;

        public readonly int Bars, Steps;          // steps = beats in a bar
        public readonly float Beat;               // seconds
        public readonly Synth.Rng Rng;
        readonly int frames;
        readonly float[] dry, send;
        readonly float[] note = new float[Rate * 16];
        readonly Dictionary<string, float[]> tables = new Dictionary<string, float[]>(), hits = new Dictionary<string, float[]>();
        static readonly float[] Sine = MakeSine();

        public Band(string seed, float beatsPerMinute, int beatsInBar, int bars)
        {
            Rng = new Synth.Rng(seed);
            Bars = bars; Steps = beatsInBar; Beat = 60f / beatsPerMinute;
            frames = FramesOf(beatsPerMinute, beatsInBar, bars);
            dry = new float[frames * 2];
            send = new float[frames];
        }

        public static int FramesOf(float beatsPerMinute, int beatsInBar, int bars) => (int)Math.Round(60.0 / beatsPerMinute * beatsInBar * bars * Rate);

        static float[] MakeSine()
        {
            var s = new float[Size + 1];
            for (int i = 0; i <= Size; i++) s[i] = (float)Math.Sin(2 * Math.PI * i / Size);
            return s;
        }

        public static float Hertz(float midi) => 440f * (float)Math.Pow(2, (midi - 69) / 12.0);

        // ---------------------------------------------------------------- reading notes and chords

        const string Letters = "c d ef g a b";

        /// "c4" = 60, "f#3", "bb2".
        public static int Midi(string name)
        {
            int n = Letters.IndexOf(name[0]), i = 1;
            if (n < 0 || name[0] == ' ') throw new FormatException("no note: " + name);
            while (i < name.Length && (name[i] == '#' || name[i] == 'b')) { n += name[i] == '#' ? 1 : -1; i++; }
            return n + 12 * (int.Parse(name.Substring(i), CultureInfo.InvariantCulture) + 1);
        }

        public struct Note { public float At, Beats; public int Midi; }

        /// "g4:1 c5:1.5 -:.5 | ..." = names and beats; "-" is a rest; every bar must be full.
        public List<Note> Read(string text, int firstBar = 0)
        {
            var notes = new List<Note>();
            string[] bars = text.Split('|');
            for (int b = 0; b < bars.Length; b++)
            {
                float at = 0;
                foreach (string word in bars[b].Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    int colon = word.IndexOf(':');
                    float beats = float.Parse(word.Substring(colon + 1), CultureInfo.InvariantCulture);
                    if (word[0] != '-') notes.Add(new Note { At = (firstBar + b) * Steps + at, Beats = beats, Midi = Midi(word.Substring(0, colon)) });
                    at += beats;
                }
                if (Math.Abs(at - Steps) > 0.001f) throw new FormatException("bar " + (firstBar + b + 1) + " has " + at + " beats: " + bars[b]);
            }
            return notes;
        }

        /// One chord: the tones as steps above c (0..11), and the bass tone.
        public struct Chord { public int[] Tones; public int Bass; public float At, Beats; }

        /// "C G/B Am F,G" = one word for each bar; a comma divides the bar into equal parts.
        public List<Chord> Chords(string text, int firstBar = 0)
        {
            var list = new List<Chord>();
            string[] words = text.Split(new[] { ' ', '\n', '\r', '|' }, StringSplitOptions.RemoveEmptyEntries);
            for (int b = 0; b < words.Length; b++)
            {
                string[] parts = words[b].Split(',');
                for (int p = 0; p < parts.Length; p++)
                {
                    string name = parts[p];
                    int slash = name.IndexOf('/');
                    string over = slash > 0 ? name.Substring(slash + 1) : null;
                    if (slash > 0) name = name.Substring(0, slash);
                    int i = 1, root = Midi(char.ToLowerInvariant(name[0]) + "0") - 12;
                    while (i < name.Length && (name[i] == '#' || name[i] == 'b')) { root += name[i] == '#' ? 1 : 11; i++; }
                    int[] steps;
                    switch (name.Substring(i))
                    {
                        case "": steps = new[] { 0, 4, 7 }; break;
                        case "m": steps = new[] { 0, 3, 7 }; break;
                        case "m7": steps = new[] { 0, 3, 7, 10 }; break;
                        case "maj7": steps = new[] { 0, 4, 7, 11 }; break;
                        case "7": steps = new[] { 0, 4, 7, 10 }; break;
                        case "sus4": steps = new[] { 0, 5, 7 }; break;
                        case "add9": steps = new[] { 0, 2, 4, 7 }; break;
                        case "5": steps = new[] { 0, 7 }; break;
                        default: throw new FormatException("no chord: " + parts[p]);
                    }
                    var tones = new int[steps.Length];
                    for (int k = 0; k < steps.Length; k++) tones[k] = (root + steps[k]) % 12;
                    float beats = Steps / (float)parts.Length;
                    list.Add(new Chord { Tones = tones, Bass = over == null ? root % 12 : (Midi(over.ToLowerInvariant() + "0") - 12) % 12, At = (firstBar + b) * Steps + p * beats, Beats = beats });
                }
            }
            return list;
        }

        /// The tones of a chord from "low" upwards, "count" of them.
        public static int[] Voicing(Chord c, int low, int count)
        {
            var v = new List<int>();
            for (int m = low; v.Count < count; m++) if (Array.IndexOf(c.Tones, m % 12) >= 0) v.Add(m);
            return v.ToArray();
        }

        /// The bass tone at or above "low".
        public static int BassOf(Chord c, int low) { int m = low; while (m % 12 != c.Bass) m++; return m; }

        // ---------------------------------------------------------------- wave tables

        /// Loudness of the k-th overtone (1 = the tone itself) at this pitch.
        static float Harmonic(string wave, int k, float hz)
        {
            float f = k * hz;
            switch (wave)
            {
                case "strings": return 1f / k / (1 + (f / 1500) * (f / 1500)) * (1 + 0.9f * Hill(f, 480, 160) + 0.6f * Hill(f, 1100, 300));
                case "strings+": return 1f / k / (1 + (f / 3800) * (f / 3800)) * (1 + 0.8f * Hill(f, 480, 160) + 1.1f * Hill(f, 2600, 700));
                case "fiddle": return 1f / k / (1 + (f / 3000) * (f / 3000)) * (0.6f + Hill(f, 460, 130) + 0.9f * Hill(f, 1050, 260) + 1.2f * Hill(f, 2700, 700));
                case "brass": return 1f / k / (1 + (float)Math.Pow(f / 620, 3));
                case "brass+": return (k == 1 ? 0.7f : 1f / (float)Math.Pow(k, 0.75)) / (1 + (float)Math.Pow(f / 1900, 3));
                case "flute": return k == 1 ? 1 : k == 2 ? 0.34f : k == 3 ? 0.13f : k == 4 ? 0.05f : k == 5 ? 0.02f : 0;
                case "flute+": return k == 1 ? 1 : k == 2 ? 0.6f : k == 3 ? 0.34f : k <= 7 ? 0.3f / k : 0;
                case "wood": return k == 1 ? 1 : k == 2 ? 0.08f : k == 3 ? 0.3f : k == 5 ? 0.09f : k == 7 ? 0.03f : 0;
                case "bone": return k == 1 ? 1 : k == 2 ? 0.52f : k == 3 ? 0.42f : k == 4 ? 0.16f : k <= 8 ? 0.35f / k : 0;
                case "glass": return k == 1 ? 1 : k == 2 ? 0.08f : k == 3 ? 0.035f : 0;
                case "sub": return k == 1 ? 1 : k == 2 ? 0.35f : k == 3 ? 0.14f : k == 4 ? 0.05f : 0;
                case "ah": return Mouth(k, f, 760, 1180, 2600, 0.8f);
                case "oh": return Mouth(k, f, 500, 860, 2500, 0.45f);
                case "oo": return Mouth(k, f, 330, 750, 2300, 0.18f);
                case "mm": return 1f / k / (1 + (float)Math.Pow(f / 420, 2.4)) + 0.02f * Hill(f, 1100, 200);
                case "throat": return Mouth(k, f, 420, 1000, 2100, 0.75f) + 0.02f / k;
                default: throw new ArgumentException("no wave: " + wave);
            }
        }

        static float Hill(float f, float middle, float width) { float d = (f - middle) / width; return 1 / (1 + d * d); }

        static float Mouth(int k, float f, float one, float two, float three, float open) =>
            (0.12f + Hill(f, one, 110) + open * Hill(f, two, 140) + open * 0.35f * Hill(f, three, 260)) / (float)Math.Pow(k, 0.7) / (1 + (f / 4200) * (f / 4200));

        float[] Table(string wave, int midi)
        {
            string key = wave + midi;
            if (tables.TryGetValue(key, out float[] t)) return t;
            t = new float[Size + 1];
            float hz = Hertz(midi);
            uint phases = 2463534242u;                                        // fixed, so the wave is the same for each player
            double power = 0;
            for (int k = 1; k <= 64 && k * hz < Rate * 0.42f; k++)
            {
                float a = Harmonic(wave, k, hz);
                phases ^= phases << 13; phases ^= phases >> 17; phases ^= phases << 5;
                if (a < 0.0006f) continue;
                int at = (int)(phases & Mask);
                for (int i = 0; i < Size; i++) t[i] += a * Sine[(at + i * k) & Mask];
                power += a * a * 0.5;
            }
            float even = (float)(0.35 / Math.Sqrt(power));                    // the same loudness for every pitch and wave
            for (int i = 0; i < Size; i++) t[i] *= even;
            t[Size] = t[0];
            tables[key] = t;
            return t;
        }

        // ---------------------------------------------------------------- held notes

        /// A held note. "beats" on the clock of the piece, amp about 0..1, pan 0 left .. 1 right, hall = how much goes into the echo.
        public void Hold(Way way, float midi, float atBeat, float seconds, float amp, float pan, float hall)
        {
            int pitch = (int)Math.Round(midi);
            float[] soft = Table(way.Wave, pitch), bright = way.Bright == null ? null : Table(way.Bright, pitch);
            int count = Math.Min(note.Length, (int)((seconds + way.Release) * Rate));
            Array.Clear(note, 0, count);
            float hz = Hertz(midi), blockSeconds = Block / (float)Rate;
            float each = 1f / (float)Math.Sqrt(way.Voices);

            for (int v = 0; v < way.Voices; v++)
            {
                float apart = way.Voices == 1 ? 0 : (v / (way.Voices - 1f) * 2 - 1) * way.Cents + Rng.Range(-0.2f, 0.2f) * way.Cents;
                float own = hz * (float)Math.Pow(2, apart / 1200), rate = way.VibratoRate * Rng.Range(0.88f, 1.12f), turn = Rng.Next();
                float phase = Rng.Next() * Size, late = way.Voices == 1 ? 0 : Rng.Range(0, 0.02f), shake = Rng.Next();
                float before = 0;
                for (int i = 0; i < count; i += Block)
                {
                    float t = i * (1f / Rate) - late, next = t + blockSeconds;
                    float e = Envelope(way, next, seconds);
                    if (way.Shake > 0) e *= 1 - way.Shake * (0.5f + 0.5f * Wave(next * way.ShakeRate + shake));
                    float swing = way.Vibrato * Math.Min(1, Math.Max(0, t - way.VibratoAfter) * 2.5f) * Wave(t * rate + turn);
                    float scoop = way.Scoop > 0 ? way.Scoop * (float)Math.Exp(-Math.Max(0, t) / 0.045f) : 0;
                    float step = own * (1 + swing - scoop) * Size / Rate;
                    float mix = bright == null ? 0 : Math.Min(1, e * e * amp * 1.6f);
                    float a = before * each, da = (e - before) * each / Block;
                    int end = Math.Min(count, i + Block);
                    for (int j = i; j < end; j++)
                    {
                        int n = (int)phase;
                        float part = phase - n;
                        n &= Mask;
                        float x = soft[n] + (soft[n + 1] - soft[n]) * part;
                        if (mix > 0) x += (bright[n] + (bright[n + 1] - bright[n]) * part - x) * mix;
                        note[j] += x * a;
                        a += da;
                        phase += step;
                    }
                    if (phase > 1e6f) phase -= Size * (float)Math.Floor(phase / Size);
                    before = e;
                }
            }
            if (way.Breath > 0) Blow(way, hz, seconds, count);
            Lay(note, count, atBeat, amp, pan, hall);
        }

        static float Wave(float turns) { turns -= (float)Math.Floor(turns); return Sine[(int)(turns * Size) & Mask]; }

        static float Envelope(Way w, float t, float seconds)
        {
            if (t <= 0) return 0;
            float up = t < w.Attack ? t / w.Attack : 1;
            up = up * up * (3 - 2 * up);
            float held = Math.Min(t, seconds);
            float e = up * (1 - w.Sag * (1 - (float)Math.Exp(-held / 0.6f)));
            if (t > seconds) { float d = Math.Max(0, 1 - (t - seconds) / w.Release); e *= d * d; }
            return e;
        }

        /// The air beside the tone, with a little more at the start.
        void Blow(Way way, float hz, float seconds, int count)
        {
            var one = new Synth.Svf();
            var two = new Synth.Svf();
            float e = 0;
            for (int i = 0; i < count; i++)
            {
                if (i % Block == 0) { float t = i / (float)Rate; e = Envelope(way, t + 0.01f, seconds) * way.Breath * (1 + 2.2f * (float)Math.Exp(-t / 0.03f)); }
                float x = Rng.Next() * 2 - 1;
                note[i] += e * (one.Run(x, hz, way.BreathQ, Rate, Synth.Filter.Band) + 0.35f * two.Run(x, hz * 3.1f, 1.2f, Rate, Synth.Filter.Band));
            }
        }

        // ---------------------------------------------------------------- strings that are plucked, bars and bells that are struck

        /// A plucked string (Karplus and Strong): a short noise that runs round and loses its high tones.
        /// ring = seconds until it is gone, soft 0..1 = how dull the finger is.
        public void Pluck(string kind, int midi, float ring, float soft, float body, float atBeat, float amp, float pan, float hall)
        {
            string key = kind + midi;
            if (!hits.TryGetValue(key, out float[] s))
            {
                float hz = Hertz(midi), period = Rate / hz;
                s = new float[(int)(Math.Min(ring * 1.05f, 3.2f) * Rate)];
                float damp = 0.12f + 0.38f * soft;
                int whole = (int)(period - damp - 0.1f);
                float part = period - damp - whole, pass = (1 - part) / (1 + part);
                float loss = (float)Math.Pow(10, -3.0 * period / (Rate * ring));
                var line = new float[whole];
                var finger = new Synth.Svf();
                float mean = 0;
                for (int i = 0; i < whole; i++) { line[i] = finger.Run(Rng.Next() * 2 - 1, 900 + 6500 * (1 - soft), 0.7f, Rate, Synth.Filter.Low); mean += line[i]; }
                for (int i = 0; i < whole; i++) line[i] -= mean / whole;
                float last = 0, inBefore = 0, outBefore = 0;
                var box = new Synth.Svf();
                float peak = 0;
                for (int i = 0, p = 0; i < s.Length; i++)
                {
                    float y = line[p], low = (y * (1 - damp) + last * damp) * loss;
                    last = y;
                    float o = pass * low + inBefore - pass * outBefore;
                    inBefore = low; outBefore = o;
                    line[p] = o + 1e-20f;
                    if (++p == whole) p = 0;
                    s[i] = y + body * box.Run(y, 210, 1.6f, Rate, Synth.Filter.Band);
                    peak = Math.Max(peak, Math.Abs(s[i]));
                }
                int fade = Math.Min(s.Length, Rate / 10);
                for (int i = 0; i < s.Length; i++) s[i] *= (i < 24 ? i / 24f : 1) * Math.Min(1, (s.Length - i) / (float)fade) / peak;
                hits[key] = s;
            }
            Lay(s, s.Length, atBeat, amp * 0.6f, pan, hall);
        }

        /// Wood, stone, metal: some pure tones that die away, the high ones first.
        public void Strike(string kind, float midi, float atBeat, float amp, float pan, float hall)
        {
            string key = kind + midi.ToString(CultureInfo.InvariantCulture);
            if (!hits.TryGetValue(key, out float[] s))
            {
                float hz = Hertz(midi), ring, knock, knockAt;
                float[] ratio, loud;
                switch (kind)
                {
                    case "kalimba": ratio = new[] { 1, 2.02f, 5.4f, 8.9f }; loud = new[] { 1, 0.12f, 0.2f, 0.06f }; ring = 0.55f; knock = 0.25f; knockAt = 900; break;
                    case "logs": ratio = new[] { 1, 2.71f, 5.15f }; loud = new[] { 1, 0.4f, 0.14f }; ring = 0.13f; knock = 0.5f; knockAt = 1200; break;
                    case "stones": ratio = new[] { 1, 2.76f, 5.4f, 8.93f }; loud = new[] { 1, 0.34f, 0.16f, 0.05f }; ring = 0.42f; knock = 0.3f; knockAt = 2400; break;
                    case "bell": ratio = new[] { 0.5f, 1, 1.19f, 1.5f, 2, 2.74f, 3.76f }; loud = new[] { 0.4f, 1, 0.45f, 0.25f, 0.4f, 0.18f, 0.08f }; ring = 1.5f; knock = 0.05f; knockAt = 3000; break;
                    case "chime": ratio = new[] { 1, 2.76f, 5.4f }; loud = new[] { 1, 0.24f, 0.08f }; ring = 0.95f; knock = 0.02f; knockAt = 4000; break;
                    case "anvil": ratio = new[] { 1, 1.483f, 2.31f, 3.17f, 4.42f, 5.93f }; loud = new[] { 0.6f, 1, 0.8f, 0.6f, 0.4f, 0.22f }; ring = 0.4f; knock = 0.6f; knockAt = 5000; break;
                    default: throw new ArgumentException("no such thing to strike: " + kind);
                }
                s = new float[(int)(Math.Min(ring * 6, 5.5f) * Rate)];
                for (int k = 0; k < ratio.Length; k++)
                {
                    float f = hz * ratio[k];
                    if (f > Rate * 0.44f) continue;
                    // a turning pointer is quicker than a sine for each sample
                    double w = 2 * Math.PI * f / Rate, fall = Math.Exp(-1.0 / (Rate * ring / Math.Pow(ratio[k] / ratio[0], 0.55)));
                    double c = Math.Cos(w) * fall, d = Math.Sin(w) * fall, x = 0, y = loud[k];
                    for (int i = 0; i < s.Length; i++) { s[i] += (float)x; double nx = x * c + y * d; y = y * c - x * d; x = nx; if (y * y + x * x < 1e-12) break; }
                }
                var tick = new Synth.Svf();
                for (int i = 0; i < Rate / 60; i++) s[i] += knock * (float)Math.Exp(-i / (Rate * 0.004)) * tick.Run(Rng.Next() * 2 - 1, knockAt, 1, Rate, Synth.Filter.Band);
                Finish(s);
                hits[key] = s;
            }
            Lay(s, s.Length, atBeat, amp * 0.6f, pan, hall);
        }

        static void Finish(float[] s)
        {
            float peak = 0;
            foreach (float x in s) peak = Math.Max(peak, Math.Abs(x));
            int fade = Math.Min(s.Length, Rate / 20);
            for (int i = 0; i < s.Length; i++) s[i] *= (i < 12 ? i / 12f : 1) * Math.Min(1, (s.Length - i) / (float)fade) / peak;
        }

        // ---------------------------------------------------------------- drums

        /// Each drum has three sounds that differ a little, so a roll does not sound like a machine.
        public void Drum(string kind, float atBeat, float amp, float pan, float hall)
        {
            string key = kind + "#" + Rng.Int(3);
            if (!hits.TryGetValue(key, out float[] s)) { s = MakeDrum(kind); hits[key] = s; }
            Lay(s, s.Length, atBeat, amp, pan, hall);
        }

        float[] MakeDrum(string kind)
        {
            float v = Rng.Range(0.97f, 1.03f);
            Synth.Buf b;
            switch (kind)
            {
                case "great":                                                   // the war drum
                    b = new Synth.Buf(1.4f, Rate);
                    // most of it lies above 80 Hz: the small speakers of a headset play little below that
                    b.Tone(0, 1.2f, t => v * (64 + 70 * (float)Math.Exp(-t / 0.03)), 0.8f, 0.002f, 0.17f);
                    b.Tone(0, 0.7f, t => v * (104 + 50 * (float)Math.Exp(-t / 0.02)), 0.7f, 0.002f, 0.12f);
                    b.Tone(0, 0.4f, t => v * 163, 0.34f, 0.002f, 0.07f);
                    b.Noise(Rng, 0, 0.07f, Synth.Filter.Band, 800, 0.8f, 0.9f, 0.0006f, 0.016f);
                    b.Noise(Rng, 0, 0.3f, Synth.Filter.Low, 420, 0.9f, 0.6f, 0.002f, 0.05f);
                    b.Saturate(1.7f);
                    break;
                case "skin":                                                    // middle drum of the raiders
                    b = new Synth.Buf(0.6f, Rate);
                    b.Tone(0, 0.55f, t => v * (104 + 66 * (float)Math.Exp(-t / 0.018)), 1, 0.0015f, 0.1f);
                    b.Tone(0, 0.3f, t => v * 176, 0.4f, 0.0015f, 0.05f);
                    b.Noise(Rng, 0, 0.05f, Synth.Filter.Band, 1300, 0.8f, 0.7f, 0.0005f, 0.011f);
                    break;
                case "frame":                                                   // frame drum, deep hand
                    b = new Synth.Buf(0.7f, Rate);
                    b.Tone(0, 0.6f, t => v * (88 + 34 * (float)Math.Exp(-t / 0.02)), 1, 0.003f, 0.13f);
                    b.Tone(0, 0.3f, t => v * 187, 0.24f, 0.003f, 0.06f);
                    b.Noise(Rng, 0, 0.06f, Synth.Filter.Low, 1200, 0.7f, 0.3f, 0.001f, 0.014f);
                    break;
                case "finger":                                                  // frame drum, finger on the edge
                    b = new Synth.Buf(0.22f, Rate);
                    b.Tone(0, 0.16f, t => v * 395, 0.55f, 0.001f, 0.026f);
                    b.Tone(0, 0.12f, t => v * 820, 0.3f, 0.001f, 0.015f);
                    b.Noise(Rng, 0, 0.09f, Synth.Filter.Band, 3400, 0.8f, 0.6f, 0.0005f, 0.014f);
                    break;
                case "seeds":                                                   // a shaker
                    b = new Synth.Buf(0.16f, Rate);
                    b.Noise(Rng, 0, 0.13f, Synth.Filter.High, 4800, 0.8f, 1, 0.022f * v, 0.026f);
                    break;
                case "bones":
                    b = new Synth.Buf(0.16f, Rate);
                    for (int i = 0; i < 3; i++) { float at = i * 0.017f, f = v * Rng.Range(1500, 2400); b.Tone(at, 0.05f, t => f, 0.8f - i * 0.2f, 0.0005f, 0.007f); b.Noise(Rng, at, 0.02f, Synth.Filter.Band, 3000, 1.4f, 0.5f, 0.0004f, 0.004f); }
                    break;
                case "tap":                                                     // wood on wood
                    b = new Synth.Buf(0.14f, Rate);
                    b.Tone(0, 0.12f, t => v * 880, 1, 0.0008f, 0.015f);
                    b.Tone(0, 0.08f, t => v * 2130, 0.4f, 0.0006f, 0.008f);
                    b.Noise(Rng, 0, 0.012f, Synth.Filter.Band, 2600, 1, 0.4f, 0.0004f, 0.003f);
                    break;
                case "swell":                                                   // a metal plate that is rubbed louder and louder
                    b = new Synth.Buf(3.2f, Rate);
                    b.Sweep(Rng, 0, 3f, Synth.Filter.Band, u => 1500 + 3000 * u, 0.6f, u => (float)Math.Pow(u, 2.6) * (u > 0.93f ? (1 - u) / 0.07f : 1));
                    break;
                default: throw new ArgumentException("no drum: " + kind);
            }
            Finish(b.Samples);
            return b.Samples;
        }

        /// One bar of a drum as signs: X strong, x normal, o soft, . nothing. It is played in every bar from "firstBar", "bars" times.
        public void Beats(string kind, string bar, int firstBar, int bars, float amp, float pan, float hall)
        {
            string[] different = bar.Split('|');
            for (int b = 0; b < bars; b++)
            {
                string signs = different[b % different.Length].Replace(" ", "");
                for (int i = 0; i < signs.Length; i++)
                {
                    float a = signs[i] == 'X' ? 1 : signs[i] == 'x' ? 0.62f : signs[i] == 'o' ? 0.34f : 0;
                    if (a > 0) Drum(kind, (firstBar + b + i / (float)signs.Length) * Steps + Loose(), amp * a * Rng.Range(0.88f, 1.08f), pan, hall);
                }
            }
        }

        /// Nobody plays exactly on the beat: up to 9 ms, given in beats.
        public float Loose(float seconds = 0.009f) => Rng.Range(-seconds, seconds) / Beat;

        // ---------------------------------------------------------------- the ring and the hall

        void Lay(float[] s, int count, float atBeat, float amp, float pan, float hall)
        {
            long start = (long)(atBeat * Beat * Rate);
            int at = (int)(((start % frames) + frames) % frames);
            float l = amp * (float)Math.Cos(pan * Math.PI / 2), r = amp * (float)Math.Sin(pan * Math.PI / 2), h = amp * hall;
            count = Math.Min(count, s.Length);
            for (int i = 0; i < count; i++)
            {
                float x = s[i];
                dry[at * 2] += x * l;
                dry[at * 2 + 1] += x * r;
                send[at] += x * h;
                if (++at == frames) at = 0;
            }
        }

        static readonly int[] Combs = { 1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617 }, Passes = { 556, 441, 341, 225 };

        /// Puts the echo of a hall around the music, sets the loudness ("level" = root mean square) and rounds the highest points.
        /// size 0..1 = how long the hall answers, dark 0..1 = how fast it loses the high tones.
        public Pcm Done(float level, float size, float dark, float wet)
        {
            const int before = Rate / 45;                                       // the first answer comes after 22 ms
            int warm = Math.Min(frames, Rate * 6);
            float back = 0.7f + 0.27f * size;
            for (int side = 0; side < 2; side++)
            {
                var sum = new float[frames + warm];
                foreach (int c in Combs)
                {
                    var line = new float[(int)((c + side * 23) * (Rate / 44100f))];
                    float low = 0;
                    int from = ((frames - warm - before) % frames + frames) % frames;
                    for (int i = 0, p = 0; i < sum.Length; i++)
                    {
                        float y = line[p];
                        low = y + (low - y) * dark + 1e-18f;
                        line[p] = send[from] + low * back;
                        if (++p == line.Length) p = 0;
                        if (++from == frames) from = 0;
                        sum[i] += y;
                    }
                }
                foreach (int c in Passes)
                {
                    var line = new float[(int)((c + side * 23) * (Rate / 44100f))];
                    for (int i = 0, p = 0; i < sum.Length; i++)
                    {
                        float y = line[p], x = sum[i];
                        line[p] = x + y * 0.5f + 1e-18f;
                        sum[i] = y - x;
                        if (++p == line.Length) p = 0;
                    }
                }
                for (int i = 0; i < frames; i++) dry[i * 2 + side] += sum[warm + i] * wet * 0.12f;

                // nothing below 28 Hz: no speaker of a headset can play it. The first round lets the filter find its state.
                double k = 1 - Math.Exp(-2 * Math.PI * 28 / Rate), rest = 0;
                for (int i = frames - warm; i < frames; i++) rest += (dry[i * 2 + side] - rest) * k;
                for (int i = 0; i < frames; i++) { rest += (dry[i * 2 + side] - rest) * k; dry[i * 2 + side] -= (float)rest; }
            }

            double power = 0;
            foreach (float x in dry) power += x * x;
            float gain = level / (float)Math.Sqrt(power / dry.Length);
            for (int i = 0; i < dry.Length; i++)
            {
                float x = dry[i] * gain, a = Math.Abs(x);
                if (a > 0.5f) x = Math.Sign(x) * (0.5f + 0.44f * (float)Math.Tanh((a - 0.5f) / 0.44f));
                dry[i] = x;
            }
            return new Pcm(dry, 2, Rate);
        }
    }
}
