// Weather and the air of the new places. All are loops of 16 s in stereo, except the thunder.
using System;

namespace CM.Audio
{
    public static partial class Synth
    {
        const float AirSeconds = 16, AirOver = 1.5f, AirAll = AirSeconds + AirOver;

        /// True for the loops of this file.
        static bool IsAir(string id)
        {
            switch (id)
            {
                case "weather.rain": case "weather.snow": case "weather.storm":
                case "amb.night": case "amb.snow": case "amb.forest": case "amb.cave": case "amb.steppe": case "amb.glass": return true;
                default: return false;
            }
        }

        static Pcm MakeAir(string id, Rng r)
        {
            switch (id)
            {
                case "weather.rain": return RainOutside(r);
                case "weather.snow": return SnowFall(r);
                case "weather.storm": return Storm(r);
                case "weather.thunder": return Thunder(r);
                case "amb.night": return Night(r);
                case "amb.snow": return SnowLand(r);
                case "amb.forest": return Forest(r);
                case "amb.cave": return Cave(r);
                case "amb.steppe": return Steppe(r);
                case "amb.glass": return GlassLand(r);
                default: return null;
            }
        }

        // ---------------------------------------------------------------- helpers

        /// Two channels that sounds are laid into. A sound that begins late runs into the part that is faded over the start.
        sealed class Air
        {
            public readonly Buf Left = new Buf(AirAll, LoopRate), Right = new Buf(AirAll, LoopRate);

            public void Put(Buf sound, float at, float pan, float amp = 1)
            {
                Mix(Left.Samples, sound.Samples, (int)(at * LoopRate), amp * (float)Math.Cos(pan * Math.PI / 2));
                Mix(Right.Samples, sound.Samples, (int)(at * LoopRate), amp * (float)Math.Sin(pan * Math.PI / 2));
            }

            /// Wind that swells "waves" times in a loop (whole numbers, so it joins) through a filter that moves with it.
            public void Wind(Rng r, Filter kind, float cutoff, float move, float q, float amp, float swell, int waves)
            {
                foreach (Buf b in new[] { Left, Right })
                {
                    float p1 = r.Range(0, 6.28f), p2 = r.Range(0, 6.28f);
                    Func<float, float> wave = u =>
                    {
                        double t = u * AirAll / AirSeconds * 2 * Math.PI;
                        return (float)(0.65 * Math.Sin(p1 + t * waves) + 0.35 * Math.Sin(p2 + t * (waves * 2 + 1)));
                    };
                    b.Sweep(r, 0, AirAll, kind, u => cutoff + move * wave(u), q, u => amp * (1 + swell * wave(u)));
                }
            }

            public Pcm Done(float peak) => SeamlessStereo(Left.Samples, Right.Samples, AirSeconds, AirOver, LoopRate, peak);
        }

        // ---------------------------------------------------------------- weather

        /// Rain on leaves and earth. The rain of the bedroom falls on a roof and a window; this one has no roof.
        static Pcm RainOutside(Rng r)
        {
            var air = new Air();
            air.Wind(r, Filter.Band, 3600, 500, 0.4f, 0.42f, 0.18f, 1);
            air.Wind(r, Filter.Low, 700, 120, 0.7f, 0.22f, 0.2f, 2);
            foreach (Buf b in new[] { air.Left, air.Right })
            {
                for (int i = 0; i < 1100; i++)
                    b.Noise(r, r.Range(0, AirAll - 0.05f), 0.01f, Filter.Band, r.Range(1400, 5200), 3, r.Range(0.08f, 0.55f), 0.0005f, 0.0026f);
                for (int i = 0; i < 70; i++)                                                      // big drops from the leaves into a puddle
                {
                    float f = r.Range(500, 1100);
                    b.Tone(r.Range(0, AirAll - 0.1f), 0.06f, t => f + 5000 * t, r.Range(0.05f, 0.2f), 0.002f, 0.014f);
                }
            }
            return air.Done(0.4f);
        }

        /// Falling snow takes the sound away. What is left is soft and near.
        static Pcm SnowFall(Rng r)
        {
            var air = new Air();
            air.Wind(r, Filter.Low, 380, 90, 0.7f, 0.5f, 0.3f, 1);
            air.Wind(r, Filter.Band, 5200, 600, 0.7f, 0.035f, 0.5f, 2);
            foreach (Buf b in new[] { air.Left, air.Right })
                for (int i = 0; i < 260; i++)
                    b.Noise(r, r.Range(0, AirAll - 0.05f), 0.006f, Filter.High, 5000, 0.8f, r.Range(0.01f, 0.06f), 0.001f, 0.0015f);
            return air.Done(0.24f);
        }

        static Pcm Storm(Rng r)
        {
            var air = new Air();
            air.Wind(r, Filter.Low, 520, 260, 0.8f, 0.8f, 0.45f, 2);
            air.Wind(r, Filter.Band, 1150, 650, 5, 0.75f, 0.8f, 3);                              // it howls
            air.Wind(r, Filter.Band, 3200, 900, 0.5f, 0.3f, 0.5f, 2);                              // rain in sheets
            foreach (Buf b in new[] { air.Left, air.Right })
                for (int i = 0; i < 900; i++)
                    b.Noise(r, r.Range(0, AirAll - 0.05f), 0.01f, Filter.Band, r.Range(1200, 4600), 2.5f, r.Range(0.05f, 0.4f), 0.0005f, 0.003f);
            return air.Done(0.55f);
        }

        /// A crack, and then the hills give it back three times. No light comes with it from here: the game shows no flashes.
        static Pcm Thunder(Rng r)
        {
            var b = new Buf(5.2f);
            b.Noise(r, 0, 0.09f, Filter.High, 900, 0.7f, 0.4f, 0.002f, 0.022f);
            for (int i = 0; i < 9; i++) b.Noise(r, r.Range(0, 0.35f), 0.12f, Filter.Band, r.Range(250, 1500), 0.8f, r.Range(0.2f, 0.45f), 0.002f, 0.03f);
            float[] when = { 0.03f, 0.75f, 1.7f, 2.7f }, how = { 1f, 1.05f, 0.8f, 0.5f };
            for (int i = 0; i < when.Length; i++)
            {
                float a = how[i], top = 420 - i * 80;
                b.Sweep(r, when[i], 2.2f, Filter.Low, u => top - (top - 90) * u, 0.8f,
                    u => a * (float)(Math.Min(1, u * 14) * Math.Pow(1 - u, 1.7) * (0.7 + 0.3 * Math.Sin(u * 47 + a * 9))));
            }
            b.Saturate(1.9f);
            b.Reverb(0.25f, 0.82f);
            return b.Done(0.85f, 0.9f);
        }

        // ---------------------------------------------------------------- places

        static Pcm Night(Rng r)
        {
            var air = new Air();
            air.Wind(r, Filter.Low, 320, 110, 0.7f, 0.34f, 0.35f, 1);
            for (int c = 0; c < 5; c++)                                                            // five crickets, each with its own time and place
            {
                float f = r.Range(3700, 4700), pan = r.Range(0.05f, 0.95f), loud = r.Range(0.03f, 0.11f), every = AirSeconds / (13 + c * 2), start = r.Range(0, every);
                var chirp = new Buf(0.2f, LoopRate);
                for (int n = 0; n < 4; n++) chirp.Tone(n * 0.036f, 0.026f, t => f, 1, 0.006f, 0.012f);
                for (float at = start; at < AirAll - 0.2f; at += every) air.Put(chirp, at, pan, loud);
            }
            foreach (float at in new[] { 3.6f, 11.3f })                                            // an owl, far away
            {
                var owl = new Buf(2.2f, LoopRate);
                float[] when = { 0, 0.52f, 0.78f, 1.1f }, how = { 0.7f, 0.5f, 0.55f, 1f };
                for (int n = 0; n < when.Length; n++)
                {
                    float len = n == 3 ? 0.6f : 0.2f;
                    owl.Tone(when[n], len, t => 372 + 16 * (float)Math.Sin(Math.PI * t / len), how[n], 0.05f, len * 0.6f);
                    owl.Noise(r, when[n], len, Filter.Band, 420, 4, how[n] * 0.3f, 0.05f, len * 0.5f);
                }
                owl.Reverb(0.45f, 0.8f);
                air.Put(owl, at, at < 8 ? 0.22f : 0.7f, at < 8 ? 0.15f : 0.09f);
            }
            return air.Done(0.28f);
        }

        /// High and cold: thin wind over ice, and sometimes the ice says something.
        static Pcm SnowLand(Rng r)
        {
            var air = new Air();
            air.Wind(r, Filter.Low, 420, 200, 0.7f, 0.45f, 0.4f, 1);
            air.Wind(r, Filter.Band, 1350, 420, 7, 0.32f, 0.8f, 2);                                // whistles round the rocks
            for (int i = 0; i < 5; i++)
            {
                float f = r.Range(500, 1300);
                var ice = new Buf(1.1f, LoopRate);
                ice.Tone(0, 0.5f, t => f * (0.55f + 0.45f * (float)Math.Exp(-t / 0.06)), 1, 0.001f, 0.09f);
                ice.Noise(r, 0, 0.03f, Filter.High, 2500, 0.8f, 0.5f, 0.0005f, 0.006f);
                ice.Reverb(0.5f, 0.82f);
                air.Put(ice, 1 + i * 3 + r.Range(-0.6f, 0.6f), r.Range(0.1f, 0.9f), r.Range(0.16f, 0.34f));
            }
            return air.Done(0.32f);
        }

        /// Deep forest: leaves far above, a woodpecker, slow birds, old wood.
        static Pcm Forest(Rng r)
        {
            var air = new Air();
            air.Wind(r, Filter.Low, 380, 120, 0.7f, 0.3f, 0.3f, 1);
            air.Wind(r, Filter.Band, 2700, 700, 0.5f, 0.13f, 0.6f, 2);
            for (int i = 0; i < 8; i++)
            {
                float f = r.Range(1300, 2500), second = f * (r.Next() < 0.5f ? 0.8409f : 1.3348f);      // calls of two notes
                var bird = new Buf(1.5f, LoopRate);
                bird.Tone(0, 0.22f, t => f + 30 * (float)Math.Sin(t * 70), 0.8f, 0.03f, 0.12f);
                bird.Tone(0.26f, 0.34f, t => second * (1 - 0.06f * t), 1, 0.03f, 0.16f);
                bird.Reverb(0.4f, 0.78f);
                air.Put(bird, 0.4f + i * 1.9f + r.Range(-0.3f, 0.5f), r.Range(0.05f, 0.95f), r.Range(0.05f, 0.16f));
            }
            var peck = new Buf(1.1f, LoopRate);
            for (int n = 0; n < 11; n++)
            {
                float a = 1 - Math.Abs(n - 4) * 0.12f;
                peck.Tone(n * 0.052f, 0.05f, t => 640, a, 0.0006f, 0.009f);
                peck.Noise(r, n * 0.052f, 0.01f, Filter.Band, 1500, 1, a * 0.5f, 0.0005f, 0.003f);
            }
            peck.Reverb(0.45f, 0.8f);
            air.Put(peck, 5.2f, 0.8f, 0.34f);
            air.Put(peck, 12.9f, 0.74f, 0.24f);
            for (int i = 0; i < 3; i++)
            {
                var wood = new Buf(1.4f, LoopRate);
                Creak(wood, r, 0, 1.0f, 10, 24, r.Range(170, 300), 1);
                wood.Reverb(0.3f, 0.75f);
                air.Put(wood, 2.2f + i * 5.1f, r.Range(0.1f, 0.9f), 0.3f);
            }
            return air.Done(0.34f);
        }

        /// Under the mountain: drops with a long echo, and air that moves far away.
        static Pcm Cave(Rng r)
        {
            var air = new Air();
            air.Wind(r, Filter.Low, 190, 60, 0.9f, 0.34f, 0.3f, 1);
            air.Wind(r, Filter.Band, 260, 50, 6, 0.16f, 0.6f, 1);
            for (int i = 0; i < 15; i++)
            {
                float f = r.Range(650, 1700), a = r.Range(0.06f, 0.24f);
                var drop = new Buf(2.4f, LoopRate);
                drop.Tone(0, 0.07f, t => f * (1 + 6 * t), 1, 0.0015f, 0.013f);
                drop.Tone(0.008f, 0.05f, t => f * 2.4f, 0.3f, 0.001f, 0.007f);
                drop.Reverb(0.7f, 0.87f);
                air.Put(drop, i * 1.05f + r.Range(0, 0.8f), r.Range(0.05f, 0.95f), a);
            }
            for (int i = 0; i < 2; i++)                                                            // small stones, somewhere
            {
                var stone = new Buf(2.4f, LoopRate);
                for (int n = 0; n < 5; n++) stone.Noise(r, n * r.Range(0.07f, 0.16f), 0.03f, Filter.Band, r.Range(700, 1800), 2.5f, 1 - n * 0.17f, 0.0006f, 0.007f);
                stone.Reverb(0.6f, 0.86f);
                air.Put(stone, 4 + i * 7.3f, i == 0 ? 0.2f : 0.85f, 0.14f);
            }
            return air.Done(0.32f);
        }

        /// The open road: wind through dry grass, one lark high up, nothing in the way.
        static Pcm Steppe(Rng r)
        {
            var air = new Air();
            air.Wind(r, Filter.Low, 560, 260, 0.7f, 0.42f, 0.5f, 1);
            air.Wind(r, Filter.Band, 4300, 1100, 0.7f, 0.12f, 0.8f, 3);                            // grass
            foreach (Buf b in new[] { air.Left, air.Right })
                for (int i = 0; i < 300; i++)
                    b.Noise(r, r.Range(0, AirAll - 0.05f), 0.007f, Filter.High, 4200, 0.8f, r.Range(0.01f, 0.07f), 0.0005f, 0.002f);
            foreach (float start in new[] { 1.8f, 9.6f })
            {
                var lark = new Buf(3.6f, LoopRate);
                float at = 0;
                while (at < 2.9f)
                {
                    float f = r.Range(2900, 4600), sweep = r.Range(-9000, 9000), len = r.Range(0.04f, 0.09f);
                    lark.Tone(at, len, t => f + sweep * t, r.Range(0.5f, 1f) * (float)Math.Sin(Math.PI * (0.1f + at / 3.4f)), 0.008f, 0.04f);
                    at += len + r.Range(0.015f, 0.05f);
                }
                lark.Reverb(0.25f, 0.7f);
                air.Put(lark, start, start < 5 ? 0.3f : 0.62f, start < 5 ? 0.26f : 0.17f);
            }
            return air.Done(0.34f);
        }

        /// Where everything has turned to glass: no birds, only the wind that plays on the edges.
        static Pcm GlassLand(Rng r)
        {
            var air = new Air();
            air.Wind(r, Filter.Low, 300, 90, 0.7f, 0.3f, 0.3f, 1);
            float[] notes = { 440f, 659.25f, 739.99f, 987.77f, 1318.5f, 1479.98f };
            for (int i = 0; i < 9; i++)                                                            // rims that sing, one after another
            {
                float f = notes[r.Int(notes.Length)] * r.Range(0.997f, 1.003f), beat = r.Range(0.6f, 1.6f);
                var ring = new Buf(5f, LoopRate);
                ring.Swell(0, 5, f, 1, 1.9f);
                ring.Swell(0, 5, f + beat, 0.7f, 2.2f);
                ring.Swell(0.2f, 4.5f, f * 2.01f, 0.12f, 1.8f);
                // Late rings end in the part that is laid over the start.
                air.Put(ring, Math.Min(i * 1.45f, AirAll - 5f), r.Range(0.05f, 0.95f), r.Range(0.05f, 0.12f));
            }
            for (int i = 0; i < 7; i++)
            {
                float f = r.Range(2100, 4200);
                var chime = new Buf(1.8f, LoopRate);
                chime.Bell(0, f, 1, 0.22f);
                chime.Reverb(0.45f, 0.82f);
                air.Put(chime, 0.8f + i * 2.1f + r.Range(-0.5f, 0.5f), r.Range(0.05f, 0.95f), r.Range(0.02f, 0.06f));
            }
            return air.Done(0.28f);
        }
    }
}
