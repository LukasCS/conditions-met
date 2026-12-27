// Sounds of the second build: voices of the peoples, big feet, siege, new work, walking buildings, tunnels, goals and the menu.
using System;

namespace CM.Audio
{
    public static partial class Synth
    {
        static Pcm MakePeoples(string id, Rng r)
        {
            switch (id)
            {
                case "unit.hello.liraen": return HelloLiraen(r);
                case "unit.hello.dorrim": return HelloDorrim(r);
                case "unit.hello.gorrak": return HelloGorrak(r);
                case "unit.step.big": return BigStep(r);
                case "unit.thrown": return Thrown(r);
                case "unit.land": return Land(r);
                case "hit.siege": return Siege(r);
                case "hit.bolt": return Bolt(r);
                case "hit.thorn": return Thorn(r);
                case "work.stone": return StoneWork(r);
                case "work.grow": return Grow(r);
                case "work.herd": return Herd(r);
                case "building.rise": return BuildingRise(r);
                case "building.walk": return BuildingWalk(r);
                case "building.settle": return BuildingSettle(r);
                case "building.stamp": return BuildingStamp(r);
                case "wall.build": return WallBuild(r);
                case "gate.move": return GateMove(r);
                case "tree.plant": return TreePlant(r);
                case "tree.wake": return TreeWake(r);
                case "tunnel.dig": return TunnelDig(r);
                case "tunnel.open": return TunnelOpen(r);
                case "tunnel.walk": return TunnelWalk(r);
                case "banner.raise": return BannerRaise(r);
                case "drum.war": return WarDrum(r);
                case "goal.done": return GoalDone();
                case "goal.failed": return GoalFailed();
                case "goal.hint": return GoalHint(r);
                case "menu.open": return MenuOpen(r);
                case "menu.save": return MenuSave(r);
                default: return null;
            }
        }

        // ---------------------------------------------------------------- the four peoples say hello

        /// Tall and slow, half a voice and half a wooden flute.
        static Pcm HelloLiraen(Rng r)
        {
            var b = new Buf(0.95f);
            b.Voice(r, 0.01f, 0.34f, u => 220 + 26 * u, U, O, 0.7f);
            b.Voice(r, 0.33f, 0.5f, u => 294 - 18 * u * u, O, U, 0.8f);
            b.Tone(0.02f, 0.32f, t => 440 + 30 * t, 0.16f, 0.07f, 0.2f);
            b.Tone(0.34f, 0.5f, t => 587 + 4 * (float)Math.Sin(t * 34), 0.2f, 0.05f, 0.2f);
            b.Sweep(r, 0.01f, 0.85f, Filter.Band, u => 700 + 900 * u, 1.2f, u => 0.16f * (float)Math.Sin(Math.PI * u));
            Creak(b, r, 0.0f, 0.3f, 90, 130, 420, 0.12f);
            b.Reverb(0.16f, 0.62f);
            return b.Done(0.48f, 0.08f);
        }

        /// "Hoh!" from a broad chest, with a stamp of the foot under it.
        static Pcm HelloDorrim(Rng r)
        {
            var b = new Buf(0.62f);
            b.Sweep(r, 0, 0.07f, Filter.Band, u => 900, 0.9f, u => 0.35f * (float)Math.Sin(Math.PI * u));
            b.Voice(r, 0.045f, 0.34f, u => 132 - 30 * u, O, U, 1f);
            b.Voice(r, 0.045f, 0.34f, u => 66.5f - 15 * u, O, O, 0.55f);
            b.Tone(0.05f, 0.2f, t => 62 + 40 * (float)Math.Exp(-t / 0.02), 0.5f, 0.003f, 0.05f);
            b.Saturate(1.5f);
            return b.Done(0.55f, 0.03f);
        }

        /// A rough bark of two sounds that ends in a grin.
        static Pcm HelloGorrak(Rng r)
        {
            var b = new Buf(0.6f);
            b.Voice(r, 0.01f, 0.13f, u => 175 - 20 * u, U, A, 0.9f);
            b.Voice(r, 0.17f, 0.3f, u => 215 - 85 * u, A, E, 1f);
            // the rattle in the throat
            for (int i = 0; i < b.Samples.Length; i++)
            {
                float t = i / (float)Rate;
                b.Samples[i] *= 0.62f + 0.38f * (float)Math.Sin(2 * Math.PI * (31 + 14 * t) * t);
            }
            b.Sweep(r, 0.16f, 0.3f, Filter.Band, u => 1500 - 500 * u, 1.4f, u => 0.14f * (1 - u));
            b.Saturate(2.1f);
            return b.Done(0.52f, 0.03f);
        }

        // ---------------------------------------------------------------- feet, throws, new weapons

        static Pcm BigStep(Rng r)
        {
            var b = new Buf(0.75f);
            Thud(b, r, 0, 1f, 46);
            b.Noise(r, 0, 0.3f, Filter.Low, 520, 0.8f, 0.8f, 0.004f, 0.07f);
            for (int i = 0; i < 9; i++) b.Noise(r, r.Range(0.03f, 0.45f), 0.03f, Filter.Band, r.Range(700, 2400), 2, r.Range(0.05f, 0.2f), 0.0005f, 0.007f);
            b.Saturate(1.5f);
            return b.Done(0.7f, 0.04f);
        }

        /// They like it: a whoop that flies away, with the wind behind it.
        static Pcm Thrown(Rng r)
        {
            var b = new Buf(1.2f);
            b.Voice(r, 0.03f, 0.95f, u => 210 + 330 * (float)Math.Sin(Math.PI * Math.Min(1, u * 1.15f)) + 14 * (float)Math.Sin(u * 60), U, I, 0.9f);
            b.Voice(r, 0.09f, 0.8f, u => 178 + 260 * (float)Math.Sin(Math.PI * Math.Min(1, u * 1.1f)), O, E, 0.5f);
            b.Sweep(r, 0, 1.15f, Filter.Band, u => 500 + 2200 * (float)Math.Sin(Math.PI * u), 1.3f, u => 0.5f * (float)Math.Sin(Math.PI * Math.Pow(u, 0.6)));
            return b.Done(0.6f, 0.15f);
        }

        static Pcm Land(Rng r)
        {
            var b = new Buf(0.8f);
            Thud(b, r, 0, 0.9f, 72);
            b.Noise(r, 0, 0.25f, Filter.Low, 900, 0.8f, 0.6f, 0.002f, 0.06f);
            b.Voice(r, 0.05f, 0.17f, u => 190 - 60 * u, U, O, 0.55f);                          // "uff"
            b.Voice(r, 0.36f, 0.12f, u => 240, A, E, 0.3f);                                     // and a short laugh
            b.Voice(r, 0.51f, 0.14f, u => 225 - 30 * u, A, E, 0.26f);
            b.Saturate(1.2f);
            return b.Done(0.65f, 0.03f);
        }

        static Pcm Siege(Rng r)
        {
            var b = new Buf(1.6f);
            b.Tone(0, 0.6f, t => 50 + 90 * (float)Math.Exp(-t / 0.04), 1.1f, 0.002f, 0.13f);
            b.Noise(r, 0, 0.7f, Filter.Low, 1300, 0.8f, 1.1f, 0.001f, 0.13f);
            b.Noise(r, 0, 0.05f, Filter.High, 1800, 0.7f, 0.6f, 0.0005f, 0.012f);
            for (int i = 0; i < 22; i++)
            {
                float at = 0.04f + (float)Math.Pow(r.Next(), 1.6) * 1.2f, a = r.Range(0.15f, 0.55f) * (1 - at / 1.6f), f = r.Range(140, 480);
                b.Noise(r, at, 0.05f, Filter.Band, r.Range(500, 2600), 1.6f, a, 0.0005f, 0.012f);
                b.Tone(at, 0.09f, t => f, a * 0.4f, 0.001f, 0.02f);
            }
            b.Saturate(1.6f);
            return b.Done(0.88f, 0.15f);
        }

        static Pcm Bolt(Rng r)
        {
            var b = new Buf(0.5f);
            b.Tone(0, 0.12f, t => 118 + 240 * (float)Math.Exp(-t / 0.01), 0.8f, 0.0008f, 0.03f);   // the bow of steel
            b.Noise(r, 0, 0.03f, Filter.Band, 1700, 1.2f, 0.7f, 0.0005f, 0.007f);
            b.Sweep(r, 0.02f, 0.13f, Filter.Band, u => 3400 - 1400 * u, 2.2f, u => 0.35f * u);
            b.Tone(0.15f, 0.22f, t => 105 + 110 * (float)Math.Exp(-t / 0.012), 1f, 0.001f, 0.04f); // it goes in deep
            b.Noise(r, 0.15f, 0.07f, Filter.Band, 850, 0.9f, 0.9f, 0.0005f, 0.015f);
            b.Tone(0.155f, 0.3f, t => 268 + 9 * (float)Math.Sin(t * 260), 0.2f, 0.002f, 0.06f);
            return b.Done(0.58f);
        }

        static Pcm Thorn(Rng r)
        {
            var b = new Buf(0.32f);
            b.Sweep(r, 0, 0.12f, Filter.Band, u => 4200 + 2200 * u, 5, u => 0.6f * (0.25f + u));
            b.Tone(0, 0.12f, t => 1900 + 5200 * t, 0.1f, 0.02f, 0);
            for (int i = 0; i < 3; i++)                                                            // three thorns, one after the other
            {
                float at = 0.115f + i * 0.028f;
                b.Noise(r, at, 0.02f, Filter.Band, 2100 + i * 500, 1.4f, 0.8f - i * 0.18f, 0.0004f, 0.005f);
                b.Tone(at, 0.08f, t => 340 + i * 60, 0.45f, 0.0008f, 0.016f);
            }
            return b.Done(0.45f);
        }

        // ---------------------------------------------------------------- new work

        /// The pick on stone: dry, with a short ring and splinters.
        static Pcm StoneWork(Rng r)
        {
            var b = new Buf(0.42f);
            b.Noise(r, 0, 0.02f, Filter.High, 2200, 0.8f, 1f, 0.0003f, 0.005f);
            b.Noise(r, 0, 0.1f, Filter.Band, 1250, 1.1f, 0.8f, 0.0005f, 0.02f);
            b.Tone(0, 0.16f, t => 415, 0.45f, 0.0008f, 0.028f);
            b.Tone(0, 0.24f, t => 1410, 0.24f, 0.0008f, 0.045f);
            b.Tone(0, 0.14f, t => 2730, 0.12f, 0.0008f, 0.025f);
            for (int i = 0; i < 7; i++) b.Noise(r, r.Range(0.06f, 0.36f), 0.012f, Filter.Band, r.Range(1600, 4200), 3, r.Range(0.08f, 0.28f), 0.0004f, 0.003f);
            return b.Done(0.5f);
        }

        /// Something green comes out of the earth: small creaks that climb, and a drop of light.
        static Pcm Grow(Rng r)
        {
            var b = new Buf(1.0f);
            Creak(b, r, 0, 0.7f, 40, 95, 900, 0.5f);
            b.Sweep(r, 0.02f, 0.75f, Filter.Band, u => 900 + 2400 * u, 1.4f, u => 0.22f * (float)Math.Sin(Math.PI * u));
            float[] notes = { 440, 523.25f, 659.25f, 880 };
            for (int i = 0; i < notes.Length; i++) b.Bell(0.12f + i * 0.13f, notes[i], 0.1f + 0.05f * i, 0.09f);
            return b.Done(0.42f, 0.05f);
        }

        /// A beast of the herd, and the small bell at its neck.
        static Pcm Herd(Rng r)
        {
            var b = new Buf(1.05f);
            b.Voice(r, 0.02f, 0.75f, u => 128 + 26 * (float)Math.Sin(Math.PI * u) + 5 * (float)Math.Sin(u * 90), M, O, 1f);
            b.Voice(r, 0.05f, 0.7f, u => 65 + 12 * (float)Math.Sin(Math.PI * u), M, U, 0.5f);
            b.Sweep(r, 0.6f, 0.35f, Filter.Band, u => 700 - 250 * u, 0.9f, u => 0.18f * (float)Math.Sin(Math.PI * u));
            b.Bell(0.3f, 1174.7f, 0.12f, 0.05f);
            b.Bell(0.42f, 1108.7f, 0.08f, 0.05f);
            return b.Done(0.46f, 0.05f);
        }

        // ---------------------------------------------------------------- buildings that move, walls, trees, tunnels

        /// Wood or root under tension: it sticks and slips, faster or slower ("from" to "to" times in a second).
        static void Creak(Buf b, Rng r, float start, float seconds, float from, float to, float body, float amp)
        {
            float at = 0;
            while (at < seconds)
            {
                float u = at / seconds, rate = from + (to - from) * u, loud = amp * (float)Math.Sin(Math.PI * Math.Pow(u, 0.8)) * r.Range(0.55f, 1f);
                float f = body * (0.85f + 0.4f * u) * r.Range(0.96f, 1.05f);
                b.Tone(start + at, 0.03f, t => f, loud, 0.0008f, 0.006f);
                b.Tone(start + at, 0.02f, t => f * 2.31f, loud * 0.5f, 0.0006f, 0.004f);
                at += r.Range(0.75f, 1.3f) / rate;
            }
        }

        static void Leaves(Buf b, Rng r, float start, float seconds, float amp)
        {
            b.Sweep(r, start, seconds, Filter.High, u => 2600 + 900 * (float)Math.Sin(u * 9), 0.7f, u => amp * 0.5f * (float)(Math.Sin(Math.PI * u) * (0.6 + 0.4 * Math.Sin(u * 41))));
            int n = (int)(seconds * 60);
            for (int i = 0; i < n; i++)
            {
                float u = r.Next();
                b.Noise(r, start + u * seconds, 0.008f, Filter.High, 3600, 0.8f, amp * r.Range(0.1f, 0.5f) * (float)Math.Sin(Math.PI * u), 0.0004f, 0.002f);
            }
        }

        /// The roots come out of the ground and the house stands up.
        static Pcm BuildingRise(Rng r)
        {
            var b = new Buf(2.4f);
            b.Sweep(r, 0, 2.2f, Filter.Low, u => 180 + 260 * u, 0.9f, u => 0.9f * (float)(Math.Sin(Math.PI * Math.Pow(u, 0.7))));
            Creak(b, r, 0.05f, 1.5f, 14, 46, 210, 0.7f);
            Creak(b, r, 0.5f, 1.6f, 22, 60, 340, 0.45f);
            for (int i = 0; i < 9; i++)                                                            // single roots tear
            {
                float at = r.Range(0.1f, 1.5f), f = r.Range(110, 260);
                b.Tone(at, 0.12f, t => f * (1 - t * 2), 0.5f, 0.001f, 0.025f);
                b.Noise(r, at, 0.05f, Filter.Band, r.Range(500, 1600), 1.4f, 0.5f, 0.0006f, 0.012f);
            }
            Leaves(b, r, 0.7f, 1.6f, 0.25f);
            b.Saturate(1.3f);
            b.HighPass(30);
            return b.Done(0.72f, 0.2f);
        }

        /// One step of a whole house: play it once for each step.
        static Pcm BuildingWalk(Rng r)
        {
            var b = new Buf(1.15f);
            Creak(b, r, 0, 0.42f, 18, 34, 180, 0.45f);
            Thud(b, r, 0.4f, 1f, 42);
            b.Noise(r, 0.4f, 0.4f, Filter.Low, 480, 0.8f, 0.8f, 0.004f, 0.09f);
            Creak(b, r, 0.5f, 0.45f, 30, 16, 230, 0.32f);
            for (int i = 0; i < 7; i++) b.Noise(r, 0.42f + r.Range(0, 0.4f), 0.03f, Filter.Band, r.Range(600, 2000), 2, r.Range(0.05f, 0.18f), 0.0005f, 0.007f);
            b.Saturate(1.4f);
            return b.Done(0.68f, 0.05f);
        }

        /// It sits down, and is at home.
        static Pcm BuildingSettle(Rng r)
        {
            var b = new Buf(2.2f);
            Creak(b, r, 0, 0.4f, 40, 18, 200, 0.4f);
            Thud(b, r, 0.36f, 1f, 45);
            b.Noise(r, 0.36f, 0.5f, Filter.Low, 620, 0.8f, 0.7f, 0.003f, 0.11f);
            Leaves(b, r, 0.4f, 0.9f, 0.2f);
            float[] notes = { 293.66f, 440f, 587.33f };
            for (int i = 0; i < notes.Length; i++) b.Bell(0.6f + i * 0.12f, notes[i], 0.26f, 0.32f);
            b.Reverb(0.16f, 0.7f);
            return b.Done(0.68f, 0.25f);
        }

        /// The finished building of the Dorrim is there at once: a blow on the ground that rings in copper.
        static Pcm BuildingStamp(Rng r)
        {
            var b = new Buf(2.6f);
            b.Tone(0, 0.9f, t => 42 + 110 * (float)Math.Exp(-t / 0.05), 1.3f, 0.002f, 0.2f);
            b.Noise(r, 0, 0.8f, Filter.Low, 1000, 0.8f, 1.1f, 0.001f, 0.14f);
            b.Noise(r, 0, 0.05f, Filter.High, 1600, 0.7f, 0.7f, 0.0006f, 0.013f);
            foreach (float p in new[] { 196f, 311f, 523f, 742f, 1130f })
            {
                float f = p * r.Range(0.99f, 1.01f);
                b.Tone(0.02f, 1.9f, t => f, 0.24f, 0.002f, r.Range(0.25f, 0.5f) * (float)Math.Sqrt(300 / p));
            }
            for (int i = 0; i < 16; i++) b.Noise(r, 0.08f + (float)Math.Pow(r.Next(), 1.5) * 1.1f, 0.04f, Filter.Band, r.Range(400, 2200), 1.8f, r.Range(0.06f, 0.28f), 0.0005f, 0.01f);
            b.Saturate(1.5f);
            b.Reverb(0.18f, 0.72f);
            return b.Done(0.88f, 0.3f);
        }

        static Pcm WallBuild(Rng r)
        {
            var b = new Buf(0.75f);
            b.Sweep(r, 0, 0.3f, Filter.Band, u => 520 + 260 * u, 1.1f, u => 0.5f * (float)(Math.Sin(Math.PI * u) * (0.6 + 0.4 * Math.Sin(u * 70))));   // stone slides on stone
            b.Tone(0.31f, 0.2f, t => 118 + 60 * (float)Math.Exp(-t / 0.012), 0.9f, 0.001f, 0.04f);
            b.Noise(r, 0.31f, 0.12f, Filter.Low, 1500, 0.9f, 0.8f, 0.0006f, 0.025f);
            b.Tone(0.31f, 0.1f, t => 540, 0.25f, 0.001f, 0.018f);
            b.Noise(r, 0.52f, 0.02f, Filter.Band, 1700, 1.2f, 0.45f, 0.0005f, 0.006f);             // the hammer sets it right
            b.Tone(0.52f, 0.1f, t => 330, 0.35f, 0.001f, 0.022f);
            return b.Done(0.58f, 0.02f);
        }

        static Pcm GateMove(Rng r)
        {
            var b = new Buf(1.9f);
            for (int i = 0; i < 13; i++)                                                           // the chain
            {
                float at = 0.02f + i * 0.105f + r.Range(-0.012f, 0.012f), f = r.Range(1500, 2300);
                b.Noise(r, at, 0.02f, Filter.Band, 2600, 1.6f, 0.4f, 0.0005f, 0.005f);
                b.Tone(at, 0.07f, t => f, 0.16f, 0.0008f, 0.013f);
            }
            Creak(b, r, 0.05f, 1.3f, 26, 52, 260, 0.5f);
            b.Sweep(r, 0, 1.4f, Filter.Low, u => 260, 0.9f, u => 0.5f * (float)Math.Sin(Math.PI * u));
            Thud(b, r, 1.42f, 0.9f, 70);
            b.Noise(r, 1.42f, 0.2f, Filter.Band, 900, 0.8f, 0.6f, 0.0008f, 0.04f);
            return b.Done(0.62f, 0.05f);
        }

        static Pcm TreePlant(Rng r)
        {
            var b = new Buf(1.0f);
            for (int i = 0; i < 2; i++)                                                            // two pats on soft earth
            {
                float at = i * 0.17f;
                b.Tone(at, 0.12f, t => 95 + 60 * (float)Math.Exp(-t / 0.015), 0.8f - i * 0.2f, 0.002f, 0.03f);
                b.Noise(r, at, 0.12f, Filter.Low, 1100, 0.7f, 0.6f, 0.002f, 0.025f);
            }
            b.Bell(0.34f, 659.25f, 0.3f, 0.12f);
            b.Bell(0.43f, 987.77f, 0.22f, 0.14f);
            return b.Done(0.45f, 0.06f);
        }

        /// A tree opens its eyes: old wood, one deep breath, all its leaves.
        static Pcm TreeWake(Rng r)
        {
            var b = new Buf(2.5f);
            Creak(b, r, 0, 1.0f, 9, 38, 150, 0.8f);
            b.Voice(r, 0.55f, 1.35f, u => 58 + 34 * (float)Math.Sin(Math.PI * u), U, O, 0.75f);
            b.Voice(r, 0.6f, 1.25f, u => 87.5f + 50 * (float)Math.Sin(Math.PI * u), U, A, 0.35f);
            b.Sweep(r, 0.5f, 1.4f, Filter.Band, u => 350 + 500 * (float)Math.Sin(Math.PI * u), 0.9f, u => 0.35f * (float)Math.Sin(Math.PI * u));
            Leaves(b, r, 0.9f, 1.5f, 0.4f);
            Creak(b, r, 1.3f, 0.9f, 44, 20, 260, 0.3f);
            b.Reverb(0.14f, 0.7f);
            b.HighPass(30);
            return b.Done(0.66f, 0.2f);
        }

        static Pcm TunnelDig(Rng r)
        {
            var b = new Buf(0.85f);
            b.Sweep(r, 0, 0.36f, Filter.Band, u => 420 + 900 * u, 0.8f, u => 0.8f * (float)Math.Pow(Math.Sin(Math.PI * u), 0.8));
            b.Tone(0, 0.1f, t => 160, 0.5f, 0.001f, 0.02f);
            for (int i = 0; i < 17; i++)                                                           // the earth falls behind
            {
                float at = 0.34f + (float)Math.Pow(r.Next(), 1.3) * 0.42f, f = r.Range(130, 300);
                b.Noise(r, at, 0.03f, Filter.Band, r.Range(400, 1900), 1.6f, r.Range(0.1f, 0.42f), 0.0006f, 0.008f);
                b.Tone(at, 0.05f, t => f, r.Range(0.05f, 0.2f), 0.001f, 0.011f);
            }
            return b.Done(0.55f, 0.03f);
        }

        /// The last wall breaks, and air comes out of the deep.
        static Pcm TunnelOpen(Rng r)
        {
            var b = new Buf(2.5f);
            b.Sweep(r, 0, 1.3f, Filter.Low, u => 620 - 420 * u, 0.9f, u => (float)(Math.Min(1, u * 25) * Math.Pow(1 - u, 1.4)));
            for (int i = 0; i < 20; i++)
            {
                float at = (float)Math.Pow(r.Next(), 1.5) * 1.0f, f = r.Range(100, 260), a = r.Range(0.2f, 0.6f) * (1 - at / 1.4f);
                b.Noise(r, at, 0.07f, Filter.Band, r.Range(300, 1700), 1.4f, a, 0.0008f, 0.018f);
                b.Tone(at, 0.1f, t => f, a * 0.45f, 0.001f, 0.025f);
            }
            b.Sweep(r, 0.5f, 1.8f, Filter.Band, u => 230 + 130 * (float)Math.Sin(Math.PI * u), 3.2f, u => 0.8f * (float)Math.Sin(Math.PI * u));   // the hollow breath
            b.Swell(0.6f, 1.6f, 146.83f, 0.16f, 0.5f);
            b.Swell(0.6f, 1.6f, 220f, 0.1f, 0.6f);
            b.Reverb(0.32f, 0.8f);
            b.HighPass(30);
            return b.Done(0.74f, 0.3f);
        }

        /// Some feet under the ground.
        static Pcm TunnelWalk(Rng r)
        {
            var b = new Buf(1.25f);
            for (int i = 0; i < 4; i++)
            {
                float at = 0.01f + i * 0.21f + r.Range(-0.015f, 0.015f), f = r.Range(120, 170), a = r.Range(0.6f, 1f);
                b.Tone(at, 0.1f, t => f, a, 0.001f, 0.018f);
                b.Noise(r, at, 0.05f, Filter.Band, r.Range(700, 1100), 1f, a * 0.8f, 0.0008f, 0.011f);
            }
            b.Reverb(0.5f, 0.8f);
            b.LowPass(1700);
            b.HighPass(30);
            return b.Done(0.4f, 0.15f);
        }

        /// Cloth in the wind and a short call: G, C.
        static Pcm BannerRaise(Rng r)
        {
            var b = new Buf(1.6f);
            for (int i = 0; i < 4; i++)
            {
                float at = i * 0.12f;
                b.Sweep(r, at, 0.12f, Filter.Band, u => 700 + 1500 * (float)Math.Sin(Math.PI * u), 0.8f, u => 0.55f * (float)Math.Pow(1 - u, 1.5));
                b.Tone(at, 0.05f, t => 130, 0.3f, 0.001f, 0.012f);
            }
            b.Horn(0.18f, 0.2f, 392f, 0.5f, 2000);
            b.Horn(0.42f, 0.7f, 523.25f, 0.6f, 2300);
            b.Horn(0.42f, 0.7f, 392f, 0.3f, 1600);
            b.Reverb(0.2f, 0.7f);
            return b.Done(0.6f, 0.2f);
        }

        /// Three blows on a great skin.
        static Pcm WarDrum(Rng r)
        {
            var b = new Buf(2.2f);
            float[] when = { 0, 0.42f, 0.63f }, how = { 1f, 0.6f, 0.95f };
            for (int i = 0; i < when.Length; i++)
            {
                float a = how[i];
                b.Tone(when[i], 0.9f, t => 57 + 58 * (float)Math.Exp(-t / 0.03), a, 0.002f, 0.2f);
                b.Tone(when[i], 0.5f, t => 91 + 40 * (float)Math.Exp(-t / 0.02), a * 0.5f, 0.002f, 0.1f);
                b.Noise(r, when[i], 0.08f, Filter.Band, 650, 0.8f, a * 0.55f, 0.0006f, 0.016f);
                b.Noise(r, when[i], 0.3f, Filter.Low, 260, 0.9f, a * 0.5f, 0.002f, 0.07f);
            }
            b.Saturate(1.4f);
            b.Reverb(0.22f, 0.78f);
            return b.Done(0.8f, 0.25f);
        }

        // ---------------------------------------------------------------- goals and the menu

        static Pcm GoalDone()
        {
            var b = new Buf(2.4f);
            float[] notes = { 392f, 523.25f, 659.25f };                                            // the first notes of the hero's theme
            for (int i = 0; i < notes.Length; i++)
            {
                b.Bell(i * 0.15f, notes[i], 0.5f, i == 2 ? 0.5f : 0.3f);
                float f = notes[i];
                b.Tone(i * 0.15f, 1.2f, t => f * 0.5f, 0.18f, 0.02f, 0.3f);
            }
            b.Bell(0.3f, 1318.5f, 0.14f, 0.35f);
            b.Reverb(0.22f, 0.74f);
            return b.Done(0.5f, 0.3f);
        }

        static Pcm GoalFailed()
        {
            var b = new Buf(1.9f);
            float[] notes = { 311.13f, 293.66f, 196f };
            for (int i = 0; i < notes.Length; i++)
            {
                float f = notes[i], at = i * 0.24f, long1 = i == 2 ? 0.45f : 0.16f;
                b.Tone(at, long1 * 3, t => f, 0.6f, 0.012f, long1);
                b.Tone(at, long1 * 2, t => f * 2, 0.14f, 0.012f, long1 * 0.6f);
                b.Tone(at, long1 * 2, t => f * 3, 0.07f, 0.012f, long1 * 0.4f);
            }
            b.Reverb(0.2f, 0.7f);
            return b.Done(0.45f, 0.2f);
        }

        static Pcm GoalHint(Rng r)
        {
            var b = new Buf(0.7f);
            b.Bell(0, 783.99f, 0.4f, 0.08f);
            b.Bell(0.11f, 1046.5f, 0.4f, 0.11f);
            b.Noise(r, 0, 0.006f, Filter.Band, 2600, 1, 0.12f, 0.0005f, 0.002f);
            return b.Done(0.3f, 0.05f);
        }

        /// A flat stone turns over.
        static Pcm MenuOpen(Rng r)
        {
            var b = new Buf(0.42f);
            b.Sweep(r, 0, 0.16f, Filter.Band, u => 900 + 700 * u, 1.2f, u => 0.5f * (float)Math.Sin(Math.PI * u));
            b.Tone(0.15f, 0.22f, t => 392, 0.5f, 0.002f, 0.045f);
            b.Tone(0.15f, 0.12f, t => 1012, 0.18f, 0.001f, 0.022f);
            b.Noise(r, 0.15f, 0.02f, Filter.Band, 1500, 1.1f, 0.4f, 0.0005f, 0.005f);
            return b.Done(0.4f, 0.02f);
        }

        /// A seal is pressed, and a small light stays: it is kept.
        static Pcm MenuSave(Rng r)
        {
            var b = new Buf(1.1f);
            b.Tone(0, 0.12f, t => 170 + 70 * (float)Math.Exp(-t / 0.01), 0.7f, 0.001f, 0.025f);
            b.Noise(r, 0, 0.03f, Filter.Band, 1300, 1, 0.5f, 0.0005f, 0.007f);
            b.Bell(0.12f, 523.25f, 0.3f, 0.16f);
            b.Bell(0.2f, 783.99f, 0.26f, 0.2f);
            return b.Done(0.4f, 0.1f);
        }
    }
}
