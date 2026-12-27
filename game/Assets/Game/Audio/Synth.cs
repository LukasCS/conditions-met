// Every sound of the game is computed here: tones, filtered noise and short envelopes. No sound files, no licences.
// Plain C# without Unity, so it can run on a background thread and be checked outside Unity.
// The same id always gives the same samples.
using System;
using System.Collections.Generic;
using CM.Contracts;

namespace CM.Audio
{
    /// Raw samples, interleaved when there are two channels, all inside -1..1.
    public sealed class Pcm
    {
        public readonly float[] Samples;
        public readonly int Channels, Rate;
        public Pcm(float[] samples, int channels, int rate) { Samples = samples; Channels = channels; Rate = rate; }
        public float Seconds => Samples.Length / (float)(Channels * Rate);
    }

    /// This file: the first build and the tool box. Synth.Peoples.cs: units, work, buildings and specials of the peoples.
    /// Synth.Air.cs: weather and places. Themes.cs: the music.
    public static partial class Synth
    {
        public const int Rate = 44100;          // short sounds
        public const int LoopRate = 32000;      // long ambient loops
        /// Not in SoundIds: the line "Hero, please save our dear people and children" has only this behind it (DESIGN.md S8).
        public const string Children = "amb.children";

        /// The sound of this id, or null for an unknown id. An ambient loop joins its end to its start without a step.
        public static Pcm Make(string id)
        {
            var r = new Rng(id);
            switch (id)
            {
                case "ui.hover": return UiHover();
                case "ui.pick": return UiPick(r);
                case "ui.drop": return UiDrop(r);
                case "ui.refuse": return UiRefuse();
                case "ui.path": return UiPath();
                case "room.rain": return Rain(r);
                case "room.hum": return Hum(r);
                case "room.click": return Click(r);
                case "room.fridge": return Fridge(r);
                case "room.can": return Can(r);
                case "room.heart": return Heart(r);
                case "room.breath": return Breath(r);
                case "room.fall": return BodyFall(r);
                case "letters.tone": return Tone(0.72f);
                case "level.up": return Tone(0.36f);            // the same sound, softer
                case "letters.tick": return Tick(r);
                case "unit.hello": return Hello(r);
                case "unit.lift": return Lift(r);
                case "unit.job": return Job(r);
                case "unit.fall": return UnitFall(r);
                case "hit.blade": return Blade(r);
                case "hit.arrow": return Arrow(r);
                case "hit.stone": return Stone(r);
                case "work.wood": return Wood(r);
                case "work.gold": return Gold(r);
                case "work.food": return Food(r);
                case "work.build": return Hammer(r);
                case "building.done": return BuildingDone(r);
                case "building.fall": return BuildingFall(r);
                case "horn.enemy": return EnemyHorn(r);
                case "horn.age": return AgeHorn(r);
                case "power.wind": return Wind(r);
                case "power.heal": return Heal(r);
                case "power.meteor": return Meteor(r);
                case "win": return Win(r);
                case "lose": return Lose(r);
                case "amb.valley": return Valley(r);
                case "amb.river": return River(r);
                case Children: return ChildrenPlaying(r);
                default:
                {
                    if (Themes.Is(id)) return Themes.Make(id);
                    Pcm second = MakePeoples(id, r) ?? MakeAir(id, r);
                    if (second != null) return second;
                    string other = StandIns.Sound(id);
                    return other == null ? null : Make(other);
                }
            }
        }

        /// True for the ids whose Make result is already a seamless loop.
        public static bool IsAmbient(string id) =>
            id == "room.rain" || id == "room.hum" || id == "amb.valley" || id == "amb.river" || id == Children || IsAir(id) || Themes.Is(id);

        /// The form that SetLoop repeats. A heart gets its pause between two beats, a breath the pause between two breaths.
        public static Pcm MakeLoop(string id)
        {
            Pcm p = Make(id);
            if (p == null || IsAmbient(id)) return p;
            if (id == "room.heart") return Pad(p, 1.0f);
            if (id == "room.breath") return Pad(p, p.Seconds + 0.45f);
            return Join(p, Math.Min(p.Seconds * 0.25f, 0.4f));
        }

        // ---------------------------------------------------------------- hands and orders

        static Pcm UiHover()
        {
            var b = new Buf(0.06f);
            b.Tone(0, 0.055f, t => 880 + 2600 * t, 0.6f, 0.006f, 0.018f);
            return b.Done(0.22f);
        }

        static Pcm UiPick(Rng r)
        {
            var b = new Buf(0.14f);
            b.Tone(0, 0.12f, t => 520 + 1500 * Math.Min(t, 0.07f), 0.8f, 0.004f, 0.035f);
            b.Tone(0.012f, 0.1f, t => 1040 + 2400 * Math.Min(t, 0.06f), 0.3f, 0.004f, 0.025f);
            b.Noise(r, 0, 0.012f, Filter.High, 2500, 0.7f, 0.35f, 0.001f, 0.004f);
            return b.Done(0.5f);
        }

        static Pcm UiDrop(Rng r)
        {
            var b = new Buf(0.2f);
            b.Tone(0, 0.19f, t => 90 + 130 * (float)Math.Exp(-t / 0.03), 1f, 0.003f, 0.045f);
            b.Noise(r, 0, 0.09f, Filter.Low, 900, 0.7f, 0.7f, 0.002f, 0.02f);
            return b.Done(0.55f);
        }

        static Pcm UiRefuse()
        {
            var b = new Buf(0.34f);
            for (int i = 0; i < 2; i++)
            {
                float start = i * 0.14f, f = i == 0 ? 233 : 175;
                b.Tone(start, 0.16f, t => f, 0.7f, 0.008f, 0.07f);
                b.Tone(start, 0.16f, t => f * 3, 0.16f, 0.008f, 0.05f);
                b.Tone(start, 0.16f, t => f * 5, 0.05f, 0.008f, 0.04f);
            }
            return b.Done(0.5f);
        }

        static Pcm UiPath()
        {
            var b = new Buf(0.09f);
            b.Tone(0, 0.085f, t => 1568, 0.7f, 0.002f, 0.022f);
            b.Tone(0, 0.05f, t => 3136, 0.2f, 0.002f, 0.012f);
            return b.Done(0.28f);
        }

        // ---------------------------------------------------------------- the room

        static Pcm Rain(Rng r)
        {
            const float length = 8, over = 0.8f;
            var channel = new float[2][];
            for (int c = 0; c < 2; c++)
            {
                var b = new Buf(length + over, LoopRate);
                b.Noise(r, 0, length + over, Filter.Band, 2600, 0.45f, 0.55f, 0.01f, 0);     // the hiss
                b.Noise(r, 0, length + over, Filter.Low, 380, 0.7f, 0.45f, 0.01f, 0);        // the weight on the roof
                for (int i = 0; i < 520; i++)                                                // single drops
                {
                    float at = r.Range(0, length + over - 0.05f);
                    b.Noise(r, at, 0.012f, Filter.Band, r.Range(1800, 6500), 4, r.Range(0.1f, 0.9f), 0.0005f, 0.0035f);
                }
                for (int i = 0; i < 26; i++)                                                 // drops on the window glass
                {
                    float at = r.Range(0, length + over - 0.1f), f = r.Range(700, 1600);
                    b.Tone(at, 0.05f, t => f + 2500 * t, r.Range(0.08f, 0.22f), 0.001f, 0.012f);
                }
                channel[c] = b.Samples;
            }
            return SeamlessStereo(channel[0], channel[1], length, over, LoopRate, 0.42f);
        }

        static Pcm Hum(Rng r)
        {
            const float length = 4, over = 0.5f;
            var b = new Buf(length + over, LoopRate);
            // whole numbers of cycles in 4 s, so the join cannot be heard
            b.Tone(0, length + over, t => 100, 0.5f, 0.01f, 0);
            b.Tone(0, length + over, t => 200, 0.22f, 0.01f, 0);
            b.Tone(0, length + over, t => 300.25f, 0.1f, 0.01f, 0);
            b.Tone(0, length + over, t => 1180, 0.012f, 0.01f, 0);
            b.Noise(r, 0, length + over, Filter.Band, 620, 0.6f, 0.55f, 0.01f, 0);           // the fan
            return Seamless(b.Samples, length, over, LoopRate, 0.26f);
        }

        static Pcm Click(Rng r)
        {
            var b = new Buf(0.11f);
            b.Noise(r, 0, 0.01f, Filter.Band, 3400, 1.5f, 1f, 0.0003f, 0.0025f);
            b.Tone(0, 0.03f, t => 1900, 0.3f, 0.0005f, 0.006f);
            b.Noise(r, 0.07f, 0.01f, Filter.Band, 4200, 1.5f, 0.55f, 0.0003f, 0.0025f);      // the button comes back
            return b.Done(0.55f);
        }

        static Pcm Fridge(Rng r)
        {
            var b = new Buf(1.9f);
            b.Tone(0, 0.2f, t => 70 + 60 * (float)Math.Exp(-t / 0.04), 0.9f, 0.004f, 0.06f);  // the seal lets go
            b.Noise(r, 0, 0.22f, Filter.Band, 700, 0.8f, 0.6f, 0.03f, 0.06f);
            b.Noise(r, 0.1f, 0.02f, Filter.High, 2000, 0.7f, 0.4f, 0.0005f, 0.006f);
            b.Glass(0.17f, 2320, 0.07f, 0.06f);                                              // bottles move in the door
            b.Glass(0.23f, 2980, 0.05f, 0.05f);
            b.Swell(0.15f, 1.7f, 100, 0.2f, 0.5f);                                            // the motor
            b.Swell(0.15f, 1.7f, 150, 0.08f, 0.5f);
            return b.Done(0.6f);
        }

        static Pcm Can(Rng r)
        {
            var b = new Buf(1.75f);
            float[] partial = { 1180, 2090, 3420, 5270 };
            float[] when = { 0, 0.23f, 0.37f };
            float[] how = { 1f, 0.5f, 0.28f };
            for (int k = 0; k < when.Length; k++)
            {
                b.Noise(r, when[k], 0.03f, Filter.Band, 2500, 0.8f, how[k] * 0.8f, 0.0005f, 0.007f);
                b.Tone(when[k], 0.09f, t => 190, how[k] * 0.5f, 0.001f, 0.022f);
                for (int i = 0; i < partial.Length; i++)
                {
                    float f = partial[i] * r.Range(0.97f, 1.03f);
                    b.Tone(when[k], 0.22f, t => f, how[k] * 0.4f / (1 + i * 0.5f), 0.001f, 0.045f);
                }
            }
            float next = 0.46f, gap = 0.05f;                                                 // it rolls away, slower and softer
            while (next < 1.6f)
            {
                float soft = 0.3f * (1 - (next - 0.46f) / 1.2f);
                b.Noise(r, next, 0.02f, Filter.Band, r.Range(1400, 2600), 3, soft, 0.001f, 0.006f);
                b.Tone(next, 0.05f, t => 1180, soft * 0.35f, 0.001f, 0.012f);
                next += gap; gap *= 1.07f;
            }
            return b.Done(0.72f);
        }

        /// One beat, "lub-dub". Harmonics above the deep note, so that headset speakers can say it too.
        static Pcm Heart(Rng r)
        {
            var b = new Buf(0.66f);
            Thud(b, r, 0, 1f, 56);
            Thud(b, r, 0.27f, 0.72f, 68);
            b.Saturate(1.8f);
            return b.Done(0.95f);
        }

        static void Thud(Buf b, Rng r, float at, float amp, float f)
        {
            b.Tone(at, 0.3f, t => f + 45 * (float)Math.Exp(-t / 0.025), amp, 0.006f, 0.065f);
            b.Tone(at, 0.2f, t => f * 2.1f, amp * 0.45f, 0.006f, 0.04f);
            b.Tone(at, 0.12f, t => f * 3.3f, amp * 0.2f, 0.004f, 0.025f);
            b.Noise(r, at, 0.14f, Filter.Low, 210, 0.9f, amp * 0.9f, 0.006f, 0.035f);
        }

        static Pcm Breath(Rng r)
        {
            var b = new Buf(1.75f);
            b.Sweep(r, 0.02f, 0.6f, Filter.Band, u => 850 + 750 * u, 1.1f,
                u => (float)(Math.Sin(Math.PI * Math.Pow(u, 0.7)) * (0.8 + 0.2 * Math.Sin(u * 55))));     // in, shaking
            b.Sweep(r, 0.78f, 0.92f, Filter.Band, u => 900 - 480 * u, 0.9f,
                u => (float)(Math.Sin(Math.PI * Math.Pow(u, 0.45)) * (1 - u * 0.5) * (0.85 + 0.15 * Math.Sin(u * 38))));
            return b.Done(0.45f);
        }

        static Pcm BodyFall(Rng r)
        {
            var b = new Buf(1.3f);
            Thud(b, r, 0, 0.6f, 85);                                                         // the knees
            b.Noise(r, 0, 0.12f, Filter.Band, 500, 0.8f, 0.3f, 0.002f, 0.03f);
            b.Sweep(r, 0.14f, 0.34f, Filter.Band, u => 1400 - 700 * u, 0.7f, u => 0.12f * (float)Math.Sin(Math.PI * u));   // cloth
            Thud(b, r, 0.47f, 1f, 52);                                                       // the floor
            b.Noise(r, 0.47f, 0.4f, Filter.Low, 650, 0.8f, 0.7f, 0.003f, 0.09f);
            Thud(b, r, 0.72f, 0.28f, 95);
            b.Saturate(1.3f);
            return b.Done(0.85f);
        }

        // ---------------------------------------------------------------- letters

        /// "One clear, warm tone with a short second tone under it." C5, and G3 under it.
        static Pcm Tone(float peak)
        {
            var b = new Buf(4.4f);
            const float c = 523.25f;
            b.Tone(0, 4.3f, t => c, 0.8f, 0.035f, 1.15f);
            b.Tone(0, 4.3f, t => c + 1.1f, 0.3f, 0.06f, 1.0f);                                // slow beating makes it warm
            b.Tone(0, 3f, t => c * 2, 0.22f, 0.03f, 0.62f);
            b.Tone(0, 1.8f, t => c * 3, 0.07f, 0.02f, 0.3f);
            b.Tone(0, 4.3f, t => c * 0.5f, 0.2f, 0.09f, 1.1f);
            b.Tone(0.2f, 1.2f, t => 196f, 0.55f, 0.04f, 0.3f);                                // the second, short tone
            b.Tone(0.2f, 0.9f, t => 392f, 0.14f, 0.04f, 0.2f);
            b.Reverb(0.28f, 0.74f);
            return b.Done(peak, 0.6f);
        }

        static Pcm Tick(Rng r)
        {
            var b = new Buf(0.1f);
            float f = r.Range(2350, 2450);
            b.Tone(0, 0.095f, t => f, 0.7f, 0.002f, 0.02f);
            b.Tone(0, 0.06f, t => f * 1.5f, 0.25f, 0.002f, 0.012f);
            return b.Done(0.2f);
        }

        // ---------------------------------------------------------------- the small people

        // Vowels as two resonances (Hz).
        static readonly float[] A = { 850, 1300 }, O = { 500, 900 }, E = { 500, 1900 }, I = { 320, 2400 }, U = { 350, 750 }, M = { 280, 1100 };

        static Pcm Hello(Rng r)
        {
            var b = new Buf(0.5f);
            b.Voice(r, 0.01f, 0.13f, u => 300 + 30 * u, I, E, 0.8f);
            b.Voice(r, 0.17f, 0.3f, u => 390 - 60 * u * u + 40 * (float)Math.Sin(u * 3), E, A, 1f);
            return b.Done(0.5f);
        }

        static Pcm Lift(Rng r)
        {
            var b = new Buf(0.55f);
            b.Voice(r, 0.01f, 0.5f, u => 270 + 260 * (float)Math.Sin(u * 2.1), U, A, 1f);
            return b.Done(0.55f);
        }

        static Pcm Job(Rng r)
        {
            var b = new Buf(0.42f);
            b.Voice(r, 0.01f, 0.13f, u => 250, M, M, 0.7f);
            b.Voice(r, 0.19f, 0.2f, u => 300 + 40 * u, M, O, 1f);
            return b.Done(0.42f);
        }

        static Pcm UnitFall(Rng r)
        {
            var b = new Buf(0.75f);
            b.Voice(r, 0.01f, 0.4f, u => 330 - 150 * u, O, U, 1f);
            b.Tone(0.44f, 0.22f, t => 80 + 70 * (float)Math.Exp(-t / 0.03), 0.6f, 0.003f, 0.05f);
            b.Noise(r, 0.44f, 0.2f, Filter.Low, 700, 0.8f, 0.45f, 0.002f, 0.045f);
            return b.Done(0.5f);
        }

        // ---------------------------------------------------------------- fights and work

        static Pcm Blade(Rng r)
        {
            var b = new Buf(0.42f);
            b.Noise(r, 0, 0.05f, Filter.High, 3000, 0.7f, 0.8f, 0.0004f, 0.012f);
            foreach (float p in new[] { 1630f, 2470f, 3810f, 6100f })
            {
                float f = p * r.Range(0.96f, 1.04f);
                b.Tone(0, 0.4f, t => f, 0.3f, 0.0005f, r.Range(0.045f, 0.1f));
            }
            return b.Done(0.6f);
        }

        static Pcm Arrow(Rng r)
        {
            var b = new Buf(0.32f);
            b.Sweep(r, 0, 0.11f, Filter.Band, u => 2500 + 2500 * u, 2.5f, u => 0.55f * u);      // the flight
            b.Tone(0.11f, 0.18f, t => 150 + 120 * (float)Math.Exp(-t / 0.015), 0.9f, 0.001f, 0.035f);
            b.Noise(r, 0.11f, 0.05f, Filter.Band, 1100, 1f, 0.8f, 0.0005f, 0.011f);
            b.Tone(0.12f, 0.19f, t => 410 + 22 * (float)Math.Sin(t * 190), 0.18f, 0.002f, 0.05f);   // the shaft shivers
            return b.Done(0.5f);
        }

        static Pcm Stone(Rng r)
        {
            var b = new Buf(0.4f);
            b.Noise(r, 0, 0.25f, Filter.Low, 1600, 0.9f, 1f, 0.0005f, 0.04f);
            b.Tone(0, 0.2f, t => 128, 0.6f, 0.001f, 0.045f);
            b.Tone(0, 0.1f, t => 610, 0.3f, 0.001f, 0.018f);
            for (int i = 0; i < 6; i++) b.Noise(r, r.Range(0.05f, 0.3f), 0.02f, Filter.Band, r.Range(900, 2800), 2, r.Range(0.15f, 0.4f), 0.0005f, 0.005f);
            return b.Done(0.65f);
        }

        static Pcm Wood(Rng r)
        {
            var b = new Buf(0.3f);
            b.Noise(r, 0, 0.03f, Filter.Band, 2200, 0.9f, 0.9f, 0.0005f, 0.007f);
            b.Tone(0, 0.28f, t => 182, 0.9f, 0.001f, 0.055f);
            b.Tone(0, 0.18f, t => 428, 0.55f, 0.001f, 0.03f);
            b.Tone(0, 0.1f, t => 915, 0.25f, 0.001f, 0.016f);
            return b.Done(0.6f);
        }

        static Pcm Gold(Rng r)
        {
            var b = new Buf(0.55f);
            b.Noise(r, 0, 0.025f, Filter.High, 2500, 0.7f, 0.9f, 0.0004f, 0.006f);
            b.Tone(0, 0.12f, t => 330, 0.35f, 0.001f, 0.025f);
            b.Tone(0.004f, 0.5f, t => 2217, 0.45f, 0.001f, 0.12f);
            b.Tone(0.004f, 0.4f, t => 3136, 0.28f, 0.001f, 0.08f);
            b.Tone(0.004f, 0.25f, t => 4699, 0.14f, 0.001f, 0.05f);
            return b.Done(0.48f);
        }

        static Pcm Food(Rng r)
        {
            var b = new Buf(0.45f);
            b.Sweep(r, 0, 0.16f, Filter.Band, u => 1800 + 1800 * u, 0.9f, u => (float)Math.Sin(Math.PI * u) * 0.8f);
            b.Sweep(r, 0.18f, 0.24f, Filter.Band, u => 3400 - 1500 * u, 0.9f, u => (float)Math.Sin(Math.PI * u));
            for (int i = 0; i < 24; i++) b.Noise(r, r.Range(0, 0.38f), 0.006f, Filter.High, 3000, 0.7f, r.Range(0.1f, 0.45f), 0.0003f, 0.0016f);
            return b.Done(0.4f);
        }

        static Pcm Hammer(Rng r)
        {
            var b = new Buf(0.52f);
            for (int i = 0; i < 2; i++)
            {
                float at = i * 0.23f, a = i == 0 ? 1f : 0.75f;
                b.Noise(r, at, 0.025f, Filter.Band, 1800, 1f, 0.8f * a, 0.0005f, 0.006f);
                b.Tone(at, 0.2f, t => 250 + i * 18, 0.8f * a, 0.001f, 0.04f);
                b.Tone(at, 0.12f, t => 690, 0.35f * a, 0.001f, 0.022f);
                b.Tone(at, 0.15f, t => 2900, 0.1f * a, 0.001f, 0.035f);
            }
            return b.Done(0.55f);
        }

        static Pcm BuildingDone(Rng r)
        {
            var b = new Buf(1.7f);
            b.Noise(r, 0, 0.03f, Filter.Band, 1500, 1f, 0.6f, 0.0005f, 0.008f);
            b.Tone(0, 0.2f, t => 210, 0.6f, 0.001f, 0.05f);
            float[] notes = { 523.25f, 659.25f, 783.99f };
            for (int i = 0; i < notes.Length; i++) b.Bell(0.08f + i * 0.14f, notes[i], 0.55f, 0.35f);
            b.Reverb(0.18f, 0.7f);
            return b.Done(0.62f, 0.2f);
        }

        static Pcm BuildingFall(Rng r)
        {
            var b = new Buf(2.6f);
            b.Sweep(r, 0, 2.5f, Filter.Low, u => 700 - 500 * u, 0.8f,
                u => (float)(Math.Min(1, u * 18) * Math.Pow(1 - u, 1.6)));                        // the rumble
            for (int i = 0; i < 34; i++)                                                          // stones and beams
            {
                float at = (float)Math.Pow(r.Next(), 1.7) * 1.8f, a = r.Range(0.2f, 0.8f) * (1 - at / 2.4f);
                b.Noise(r, at, 0.12f, Filter.Band, r.Range(250, 1800), 1.2f, a, 0.001f, 0.025f);
                float f = r.Range(90, 320);
                b.Tone(at, 0.15f, t => f, a * 0.5f, 0.001f, 0.035f);
            }
            b.Saturate(1.4f);
            return b.Done(0.85f, 0.3f);
        }

        // ---------------------------------------------------------------- horns

        static Pcm EnemyHorn(Rng r)
        {
            var b = new Buf(3.1f);
            b.Horn(0.02f, 1.0f, 98f, 0.8f, 700);
            b.Horn(0.02f, 1.0f, 98.7f, 0.5f, 600);
            b.Horn(1.05f, 1.55f, 92.5f, 0.9f, 800);      // falls a half step: it is not a friend
            b.Horn(1.05f, 1.55f, 138.6f, 0.45f, 800);
            b.Saturate(1.5f);
            b.Reverb(0.25f, 0.76f);
            return b.Done(0.75f, 0.4f);
        }

        static Pcm AgeHorn(Rng r)
        {
            var b = new Buf(2.8f);
            b.Horn(0.02f, 0.26f, 392f, 0.7f, 2400);
            b.Horn(0.3f, 0.26f, 392f, 0.7f, 2400);
            b.Horn(0.58f, 1.6f, 523.25f, 0.8f, 2800);
            b.Horn(0.58f, 1.6f, 659.25f, 0.55f, 2600);
            b.Horn(0.58f, 1.6f, 261.63f, 0.55f, 1800);
            b.Reverb(0.25f, 0.74f);
            return b.Done(0.68f, 0.35f);
        }

        // ---------------------------------------------------------------- the hero's powers

        static Pcm Wind(Rng r)
        {
            var b = new Buf(1.25f);
            Func<float, float> shape = u => (float)(Math.Pow(Math.Sin(Math.PI * Math.Pow(u, 0.5)), 1.5) * (1 - 0.4 * u));
            b.Sweep(r, 0, 1.2f, Filter.Band, u => 260 + 1900 * (float)Math.Sin(Math.PI * Math.Pow(u, 0.6)), 1.6f, shape);
            b.Sweep(r, 0.04f, 1.15f, Filter.Band, u => 900 + 3200 * (float)Math.Sin(Math.PI * u), 4f, u => 0.5f * shape(u));
            b.Sweep(r, 0, 1.0f, Filter.Low, u => 240, 0.7f, u => 0.9f * shape(u));
            return b.Done(0.8f, 0.1f);
        }

        static Pcm Heal(Rng r)
        {
            var b = new Buf(2.6f);
            float[] notes = { 440f, 554.37f, 659.25f, 880f };
            for (int i = 0; i < notes.Length; i++)
            {
                float f = notes[i];
                b.Swell(i * 0.06f, 2.2f, f, 0.3f, 0.5f);
                b.Swell(i * 0.06f, 2.2f, f * 1.004f, 0.18f, 0.6f);
            }
            for (int i = 0; i < 34; i++) b.Bell(r.Range(0.05f, 2.0f), notes[r.Int(notes.Length)] * 4, r.Range(0.04f, 0.14f), 0.07f);
            b.Reverb(0.35f, 0.76f);
            return b.Done(0.55f, 0.4f);
        }

        /// Call it at the strike: the fire comes down for 1.2 s, then it hits (DESIGN.md 6.6).
        static Pcm Meteor(Rng r)
        {
            const float hit = 1.2f;
            var b = new Buf(3.3f);
            b.Tone(0, hit, t => 1500 - 1000 * (t / hit) * (t / hit), 0.12f, 0.5f, 0);
            b.Sweep(r, 0, hit, Filter.Band, u => 2200 - 1700 * u, 1.2f, u => 0.1f + 0.75f * u * u);
            b.Tone(hit, 1.6f, t => 38 + 90 * (float)Math.Exp(-t / 0.12), 1.3f, 0.004f, 0.4f);
            b.Noise(r, hit, 1.7f, Filter.Low, 900, 0.8f, 1.2f, 0.002f, 0.34f);
            b.Noise(r, hit, 0.15f, Filter.High, 1500, 0.7f, 0.7f, 0.001f, 0.035f);
            for (int i = 0; i < 40; i++)                                                      // earth falls back
                b.Noise(r, hit + 0.15f + (float)Math.Pow(r.Next(), 1.4) * 1.5f, 0.04f, Filter.Band, r.Range(400, 2600), 2, r.Range(0.05f, 0.3f), 0.0005f, 0.01f);
            b.Saturate(1.7f);
            return b.Done(0.95f, 0.35f);
        }

        // ---------------------------------------------------------------- the end of a mission

        static Pcm Win(Rng r)
        {
            var b = new Buf(4.2f);
            float[] rise = { 392f, 523.25f, 659.25f, 783.99f };
            for (int i = 0; i < rise.Length; i++) { b.Horn(0.02f + i * 0.2f, 0.24f, rise[i], 0.5f, 2600); b.Bell(0.02f + i * 0.2f, rise[i] * 2, 0.2f, 0.3f); }
            foreach (float f in new[] { 261.63f, 523.25f, 659.25f, 783.99f, 1046.5f }) b.Horn(0.85f, 2.4f, f, 0.34f, 2400);
            b.Bell(0.85f, 1567.98f, 0.3f, 0.9f);
            b.Reverb(0.3f, 0.76f);
            return b.Done(0.72f, 0.7f);
        }

        static Pcm Lose(Rng r)
        {
            var b = new Buf(3.6f);
            float[] down = { 220f, 196f, 174.61f, 164.81f };
            for (int i = 0; i < down.Length; i++)
            {
                float len = i == 3 ? 1.6f : 0.55f;
                b.Horn(0.02f + i * 0.5f, len, down[i], 0.6f, 900);
                b.Horn(0.02f + i * 0.5f, len, down[i] * 0.5f, 0.5f, 500);
            }
            b.Horn(1.52f, 1.6f, 196f * 1.0f, 0.3f, 800);       // the minor third above the last note
            b.Reverb(0.3f, 0.78f);
            return b.Done(0.6f, 0.6f);
        }

        // ---------------------------------------------------------------- the valley

        static Pcm Valley(Rng r)
        {
            const float length = 16, over = 1.5f;
            var channel = new float[2][];
            for (int c = 0; c < 2; c++)
            {
                var b = new Buf(length + over, LoopRate);
                float phase = r.Range(0, 6.28f);
                // the air: two slow waves of wind, whole periods in 16 s
                b.Sweep(r, 0, length + over, Filter.Low, u => 420 + 190 * (float)Math.Sin(phase + u * (length + over) / length * 4 * Math.PI), 0.7f,
                    u => 0.5f + 0.22f * (float)Math.Sin(phase * 2 + u * (length + over) / length * 6 * Math.PI));
                b.Noise(r, 0, length + over, Filter.Band, 3200, 0.6f, 0.04f, 0.01f, 0);       // leaves
                channel[c] = b.Samples;
            }
            // birds: the same call on both sides with another loudness, so that each bird sits somewhere
            for (int i = 0; i < 9; i++)
            {
                float at = r.Range(0.2f, length - 1.6f), pan = r.Range(0.1f, 0.9f), far = r.Range(0.35f, 1f);
                float f = r.Range(2300, 4300), sweep = r.Range(-5000, 9000);
                int notes = 2 + r.Int(5);
                float step = r.Range(0.09f, 0.19f);
                var call = new Buf(1.4f, LoopRate);
                for (int n = 0; n < notes; n++)
                {
                    float g = f * r.Range(0.9f, 1.12f);
                    call.Tone(n * step, 0.075f, t => g + sweep * t, 0.3f * far, 0.012f, 0.03f);
                }
                Mix(channel[0], call.Samples, (int)(at * LoopRate), (float)Math.Cos(pan * Math.PI / 2));
                Mix(channel[1], call.Samples, (int)(at * LoopRate), (float)Math.Sin(pan * Math.PI / 2));
            }
            return SeamlessStereo(channel[0], channel[1], length, over, LoopRate, 0.36f);
        }

        static Pcm River(Rng r)
        {
            const float length = 8, over = 0.8f;
            var channel = new float[2][];
            for (int c = 0; c < 2; c++)
            {
                var b = new Buf(length + over, LoopRate);
                b.Noise(r, 0, length + over, Filter.Band, 650, 0.55f, 0.55f, 0.01f, 0);
                b.Noise(r, 0, length + over, Filter.Band, 2400, 0.8f, 0.18f, 0.01f, 0);
                for (int i = 0; i < 300; i++)                                                 // bubbles
                {
                    float at = r.Range(0, length + over - 0.08f), f = r.Range(350, 1300);
                    b.Tone(at, r.Range(0.02f, 0.06f), t => f * (1 + 9 * t), r.Range(0.03f, 0.17f), 0.004f, 0.016f);
                }
                channel[c] = b.Samples;
            }
            return SeamlessStereo(channel[0], channel[1], length, over, LoopRate, 0.34f);
        }

        /// Far voices of children: calls and laughs, seen from the shrine above the village.
        static Pcm ChildrenPlaying(Rng r)
        {
            const float length = 10, over = 1f;
            var b = new Buf(length + over, LoopRate);
            for (int i = 0; i < 13; i++)
            {
                float at = i * (length / 13f) + r.Range(0, 0.35f), f = r.Range(380, 560), far = r.Range(0.3f, 1f);
                if (r.Next() < 0.5f)
                {
                    int has = 3 + r.Int(4);                                                   // ha ha ha, falling
                    for (int n = 0; n < has && at + n * 0.14f < length + over - 0.2f; n++)
                        b.Voice(r, at + n * 0.14f, 0.1f, u => f * 1.25f - n * 22 - 40 * u, A, E, far * (1 - n * 0.1f));
                }
                else if (at < length)
                {
                    b.Voice(r, at, 0.22f, u => f + 70 * u, E, I, far * 0.8f);                    // a call of two notes
                    b.Voice(r, at + 0.25f, 0.4f, u => f * 1.2f - 90 * u, O, A, far);
                }
            }
            b.LowPass(2600);
            b.Reverb(0.35f, 0.75f);
            return Seamless(b.Samples, length, over, LoopRate, 0.2f);
        }

        // ---------------------------------------------------------------- shaping whole sounds

        static void Mix(float[] into, float[] from, int at, float amp)
        {
            for (int i = 0; i < from.Length && at + i < into.Length; i++) into[at + i] += from[i] * amp;
        }

        /// Silence after the sound, so that it repeats once every "seconds".
        static Pcm Pad(Pcm p, float seconds)
        {
            var s = new float[Math.Max(p.Samples.Length, (int)(seconds * p.Rate) * p.Channels)];
            Array.Copy(p.Samples, s, p.Samples.Length);
            return new Pcm(s, p.Channels, p.Rate);
        }

        /// Lays the end of a short sound over its start, so that it can repeat without a step.
        static Pcm Join(Pcm p, float over)
        {
            int n = (int)(over * p.Rate), length = p.Samples.Length - n;
            var s = new float[length];
            Array.Copy(p.Samples, s, length);
            for (int i = 0; i < n; i++)
            {
                double u = i / (double)n * Math.PI / 2;
                s[i] = (float)(s[i] * Math.Sin(u) + p.Samples[length + i] * Math.Cos(u));
            }
            return new Pcm(s, 1, p.Rate);
        }

        /// Cross-fades the part after "length" into the start. Equal power, because the two parts are noise.
        static float[] Loop(float[] raw, float length, float over, int rate)
        {
            int n = (int)(length * rate), m = (int)(over * rate);
            var s = new float[n];
            Array.Copy(raw, s, n);
            for (int i = 0; i < m && n + i < raw.Length; i++)
            {
                double u = i / (double)m * Math.PI / 2;
                s[i] = (float)(raw[i] * Math.Sin(u) + raw[n + i] * Math.Cos(u));
            }
            return s;
        }

        static Pcm Seamless(float[] raw, float length, float over, int rate, float peak)
        {
            var s = Loop(raw, length, over, rate);
            Normalize(s, peak);
            return new Pcm(s, 1, rate);
        }

        static Pcm SeamlessStereo(float[] left, float[] right, float length, float over, int rate, float peak)
        {
            var l = Loop(left, length, over, rate);
            var rr = Loop(right, length, over, rate);
            var s = new float[l.Length * 2];
            for (int i = 0; i < l.Length; i++) { s[i * 2] = l[i]; s[i * 2 + 1] = rr[i]; }
            Normalize(s, peak);
            return new Pcm(s, 2, rate);
        }

        static void Normalize(float[] s, float peak)
        {
            float max = 0;
            for (int i = 0; i < s.Length; i++) max = Math.Max(max, Math.Abs(s[i]));
            if (max <= 0) return;
            float k = peak / max;
            for (int i = 0; i < s.Length; i++) s[i] *= k;
        }

        // ---------------------------------------------------------------- the tool box

        internal enum Filter { Low, Band, High }

        /// Fixed random numbers, seeded by the name of the sound.
        internal sealed class Rng
        {
            uint state;
            public Rng(string seed)
            {
                state = 2166136261;
                foreach (char c in seed) state = (state ^ c) * 16777619;
                if (state == 0) state = 1;
            }
            public float Next()
            {
                state ^= state << 13; state ^= state >> 17; state ^= state << 5;
                return (state & 0xFFFFFF) / 16777216f;
            }
            public float Range(float a, float b) => a + (b - a) * Next();
            public int Int(int count) => Math.Min(count - 1, (int)(Next() * count));
        }

        /// State variable filter (topology preserving), safe when the frequency changes every sample.
        internal struct Svf
        {
            float a, b;
            public float Run(float x, float cutoff, float q, int rate, Filter kind)
            {
                float g = (float)Math.Tan(Math.PI * Math.Min(cutoff, rate * 0.45f) / rate), k = 1 / q;
                float a1 = 1 / (1 + g * (g + k));
                float v1 = a1 * (a + g * (x - b)), v2 = b + g * v1;
                a = 2 * v1 - a; b = 2 * v2 - b;
                return kind == Filter.Low ? v2 : kind == Filter.Band ? v1 * k : x - k * v1 - v2;
            }
        }

        /// One channel that parts of a sound are added into.
        internal sealed class Buf
        {
            public readonly float[] Samples;
            readonly int rate;

            public Buf(float seconds, int rate = Rate) { this.rate = rate; Samples = new float[(int)(seconds * rate)]; }

            /// attack in s; decay = time constant in s, 0 = stays. The last 5 ms always fade out.
            float Envelope(float t, float seconds, float attack, float decay)
            {
                float e = t < attack ? t / attack : decay > 0 ? (float)Math.Exp(-(t - attack) / decay) : 1;
                float left = seconds - t;
                return left < 0.005f ? e * left / 0.005f : e;
            }

            public void Tone(float start, float seconds, Func<float, float> frequency, float amp, float attack, float decay)
            {
                int from = (int)(start * rate), n = (int)(seconds * rate);
                double phase = 0;
                for (int i = 0; i < n && from + i < Samples.Length; i++)
                {
                    float t = i / (float)rate;
                    phase += 2 * Math.PI * frequency(t) / rate;
                    Samples[from + i] += amp * Envelope(t, seconds, attack, decay) * (float)Math.Sin(phase);
                }
            }

            public void Noise(Rng r, float start, float seconds, Filter kind, float cutoff, float q, float amp, float attack, float decay)
            {
                int from = (int)(start * rate), n = (int)(seconds * rate);
                var f = new Svf();
                for (int i = 0; i < n && from + i < Samples.Length; i++)
                {
                    float x = f.Run(r.Next() * 2 - 1, cutoff, q, rate, kind);
                    Samples[from + i] += amp * Envelope(i / (float)rate, seconds, attack, decay) * x;
                }
            }

            /// Noise through a filter that moves. cutoff and amp get 0..1, the position in this part.
            public void Sweep(Rng r, float start, float seconds, Filter kind, Func<float, float> cutoff, float q, Func<float, float> amp)
            {
                int from = (int)(start * rate), n = (int)(seconds * rate);
                var f = new Svf();
                float c = 0, a = 0;
                for (int i = 0; i < n && from + i < Samples.Length; i++)
                {
                    if (i % 16 == 0) { c = cutoff(i / (float)n); a = amp(i / (float)n); }
                    float fade = Math.Min(1, Math.Min(i, n - i) / (rate * 0.005f));
                    Samples[from + i] += a * fade * f.Run(r.Next() * 2 - 1, c, q, rate, kind);
                }
            }

            /// A note that comes and goes slowly.
            public void Swell(float start, float seconds, float frequency, float amp, float attack)
            {
                int from = (int)(start * rate), n = (int)(seconds * rate);
                for (int i = 0; i < n && from + i < Samples.Length; i++)
                {
                    float t = i / (float)rate;
                    float e = Math.Min(1, Math.Min(t / attack, (seconds - t) / (seconds * 0.4f)));
                    Samples[from + i] += amp * e * (float)Math.Sin(2 * Math.PI * frequency * t);
                }
            }

            public void Bell(float start, float f, float amp, float decay)
            {
                Tone(start, decay * 5, t => f, amp, 0.004f, decay);
                Tone(start, decay * 3, t => f * 2.76f, amp * 0.22f, 0.003f, decay * 0.4f);
                Tone(start, decay * 2, t => f * 5.4f, amp * 0.08f, 0.002f, decay * 0.2f);
            }

            public void Glass(float start, float f, float amp, float decay) => Tone(start, decay * 4, t => f, amp, 0.001f, decay);

            /// A brass horn: a saw with vibrato behind a filter that opens with the breath.
            public void Horn(float start, float seconds, float frequency, float amp, float brightness)
            {
                int from = (int)(start * rate), n = (int)((seconds + 0.18f) * rate);
                double phase = 0;
                var f = new Svf();
                for (int i = 0; i < n && from + i < Samples.Length; i++)
                {
                    float t = i / (float)rate;
                    float e = t < 0.07f ? t / 0.07f : t > seconds ? Math.Max(0, 1 - (t - seconds) / 0.18f) : 1;
                    float vibrato = 1 + 0.006f * (float)Math.Sin(2 * Math.PI * 5.2 * t) * Math.Min(1, t * 2);
                    float scoop = 1 - 0.035f * (float)Math.Exp(-t / 0.035f);      // the lips find the note
                    float step = frequency * vibrato * scoop / rate;
                    phase += step;
                    phase -= Math.Floor(phase);
                    float saw = (float)(2 * phase - 1) - PolyBlep((float)phase, step);
                    Samples[from + i] += amp * e * f.Run(saw, 180 + brightness * e * (0.75f + 0.25f * (float)Math.Exp(-t / 0.5f)), 0.9f, rate, Filter.Low);
                }
            }

            static float PolyBlep(float t, float dt)
            {
                if (t < dt) { t /= dt; return t + t - t * t - 1; }
                if (t > 1 - dt) { t = (t - 1) / dt; return t * t + t + t + 1; }
                return 0;
            }

            /// A small voice: a buzz with two resonances that move from one vowel to another.
            public void Voice(Rng r, float start, float seconds, Func<float, float> pitch, float[] from, float[] to, float amp)
            {
                int first = (int)(start * rate), n = (int)(seconds * rate);
                double phase = 0;
                var one = new Svf();
                var two = new Svf();
                float hz = 0;
                for (int i = 0; i < n && first + i < Samples.Length; i++)
                {
                    float u = i / (float)n, t = i / (float)rate;
                    if (i % 16 == 0) hz = pitch(u) * (1 + 0.012f * (float)Math.Sin(2 * Math.PI * 7 * t));
                    float step = hz / rate;
                    phase += step;
                    phase -= Math.Floor(phase);
                    float source = (float)(2 * phase - 1) - PolyBlep((float)phase, step) + (r.Next() - 0.5f) * 0.12f;
                    float x = one.Run(source, from[0] + (to[0] - from[0]) * u, 5, rate, Filter.Band)
                            + 0.6f * two.Run(source, from[1] + (to[1] - from[1]) * u, 7, rate, Filter.Band);
                    float e = Math.Min(1, Math.Min(t / 0.02f, (seconds - t) / Math.Min(0.07f, seconds * 0.45f)));
                    Samples[first + i] += amp * e * x;
                }
            }

            public void LowPass(float cutoff)
            {
                var f = new Svf();
                for (int i = 0; i < Samples.Length; i++) Samples[i] = f.Run(Samples[i], cutoff, 0.7f, rate, Filter.Low);
            }

            /// Takes away what is too deep to be heard, and any offset.
            public void HighPass(float cutoff)
            {
                var f = new Svf();
                for (int i = 0; i < Samples.Length; i++) Samples[i] = f.Run(Samples[i], cutoff, 0.7f, rate, Filter.High);
            }

            /// Soft limit: louder body without a higher peak.
            public void Saturate(float drive)
            {
                float max = 0;
                foreach (float x in Samples) max = Math.Max(max, Math.Abs(x));
                if (max <= 0) return;
                for (int i = 0; i < Samples.Length; i++) Samples[i] = (float)Math.Tanh(Samples[i] / max * drive);
            }

            /// Four combs and two all-passes (Schroeder): a stone hall in the distance.
            public void Reverb(float wet, float feedback)
            {
                var sum = new float[Samples.Length];
                foreach (float seconds in new[] { 0.0297f, 0.0371f, 0.0411f, 0.0437f })
                {
                    var line = new float[(int)(seconds * rate)];
                    float damp = 0;
                    for (int i = 0, p = 0; i < Samples.Length; i++, p = (p + 1) % line.Length)
                    {
                        float y = line[p];
                        damp += 0.55f * (y - damp);
                        line[p] = Samples[i] + damp * feedback;
                        sum[i] += y * 0.25f;
                    }
                }
                foreach (float seconds in new[] { 0.005f, 0.0017f })
                {
                    var line = new float[(int)(seconds * rate)];
                    for (int i = 0, p = 0; i < sum.Length; i++, p = (p + 1) % line.Length)
                    {
                        float y = line[p], x = sum[i] + y * 0.6f;
                        line[p] = x;
                        sum[i] = y - x * 0.6f;
                    }
                }
                for (int i = 0; i < Samples.Length; i++) Samples[i] = Samples[i] * (1 - wet * 0.5f) + sum[i] * wet;
            }

            /// Sets the loudest point to "peak", fades the last part and cuts the silence at the end.
            public Pcm Done(float peak, float fade = 0.008f)
            {
                Normalize(Samples, peak);
                int last = Samples.Length;
                while (last > 1 && Math.Abs(Samples[last - 1]) < 0.001f) last--;
                int length = Math.Min(Samples.Length, last + rate / 200);
                var s = new float[length];
                Array.Copy(Samples, s, length);
                int f = Math.Min(length, (int)(fade * rate));
                for (int i = 0; i < f; i++) s[length - 1 - i] *= i / (float)f;
                // a slow fade can leave a long tail that nobody hears: cut it too
                last = s.Length;
                while (last > 1 && Math.Abs(s[last - 1]) < 0.001f) last--;
                if (s.Length - last > rate / 50) Array.Resize(ref s, last + rate / 200);
                return new Pcm(s, 1, rate);
            }
        }
    }
}
