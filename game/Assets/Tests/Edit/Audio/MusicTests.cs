// Tests of the second build of the sound package: the sounds of the peoples, the music and the volume settings.
// The volume is 0 in batchmode, so nothing here is heard. No test can say whether the music is beautiful.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using CM.Audio;
using CM.Contracts;
using CM.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace CM.Tests.AudioTests
{
    /// Every piece is computed once for all tests that look at its samples.
    static class Made
    {
        static readonly Dictionary<string, Pcm> Kept = new Dictionary<string, Pcm>();
        public static Pcm Of(string id)
        {
            if (Kept.TryGetValue(id, out Pcm p)) return p;
            var watch = Stopwatch.StartNew();
            p = Synth.Make(id);
            if (Themes.Is(id)) Debug.Log($"CM AUDIO {id}: {p.Seconds:0.0} s of music computed in {watch.ElapsedMilliseconds} ms");
            return Kept[id] = p;
        }
        public static IEnumerable<string> Music => SoundIds.All.Where(Themes.Is);
    }

    public class MusicSampleTests
    {
        [Test]
        public void EverySoundOfTheSecondBuildIsItsOwn()
        {
            foreach (string id in SoundIds.All)
            {
                string other = StandIns.Sound(id);
                if (other == null) continue;
                Pcm own = Made.Of(id), old = Made.Of(other);
                bool same = own.Samples.Length == old.Samples.Length && own.Samples.Take(2000).SequenceEqual(old.Samples.Take(2000));
                Assert.IsFalse(same, id + " still plays " + other);
            }
        }

        [Test]
        public void EveryThemeOfTheContractIsThereWithTheRightIds()
        {
            foreach (Race race in new[] { Race.Hearthfolk, Race.Liraen, Race.Dorrim, Race.Gorrak })
            {
                string theme = Peoples.Id(race);
                Assert.IsTrue(Themes.Knows(theme) && Themes.HasWar(theme), theme);
                Assert.AreEqual(SoundIds.Music(race, false), Themes.PeaceId(theme));
                Assert.AreEqual(SoundIds.Music(race, true), Themes.WarId(theme));
            }
            foreach (string theme in new[] { "title", "dark", "goddess" }) Assert.IsTrue(Themes.Knows(theme) && !Themes.HasWar(theme), theme);
            CollectionAssert.AreEquivalent(Themes.Names.SelectMany(t => new[] { Themes.PeaceId(t), Themes.WarId(t) }).Where(x => x != null), Made.Music);
        }

        [Test]
        public void PeaceAndWarHaveTheSameLengthToTheSample()
        {
            foreach (string theme in Themes.Names)
            {
                Pcm peace = Made.Of(Themes.PeaceId(theme));
                Assert.AreEqual(Themes.Seconds(theme), peace.Seconds, 0.001f, theme);
                Assert.That(peace.Seconds, Is.InRange(55f, 100f), theme);
                if (!Themes.HasWar(theme)) continue;
                Pcm war = Made.Of(Themes.WarId(theme));
                Assert.AreEqual(peace.Samples.Length, war.Samples.Length, theme);
                Assert.AreEqual(peace.Rate, war.Rate);
            }
        }

        static float Rms(Pcm p, int from, int count)
        {
            double s = 0;
            for (int i = from; i < from + count; i++) s += p.Samples[i] * p.Samples[i];
            return (float)Math.Sqrt(s / count);
        }

        /// The music lies under the sounds of the game, no part of it jumps out, and it never stands still for long.
        [Test]
        public void TheMusicIsEvenAndNeverSilentForLong()
        {
            foreach (string id in Made.Music)
            {
                Pcm p = Made.Of(id);
                float all = Rms(p, 0, p.Samples.Length);
                Assert.That(all, Is.InRange(0.045f, 0.13f), id);
                int four = p.Rate * p.Channels * 4;
                for (int i = 0; i + four <= p.Samples.Length; i += four)
                {
                    float part = Rms(p, i, four);
                    Assert.Greater(part, all * 0.3f, id + " is nearly silent at " + i / (p.Rate * p.Channels) + " s");
                    Assert.Less(part, all * 2.2f, id + " is too loud at " + i / (p.Rate * p.Channels) + " s");
                }
            }
            foreach (string theme in Themes.Names.Where(Themes.HasWar))
                Assert.Greater(Rms(Made.Of(Themes.WarId(theme)), 0, 2000000), Rms(Made.Of(Themes.PeaceId(theme)), 0, 2000000), theme + ": war is louder than peace");
        }

        [Test]
        public void TheSpeakersOfAHeadsetCanPlayTheMusic()
        {
            // small speakers play little below 100 Hz: what is left must still be most of the music
            foreach (string id in Made.Music.Where(x => x != "music.dark"))
            {
                Pcm p = Made.Of(id);
                double low = 0, all = 0, a = 0, b = 0, k = 1 - Math.Exp(-2 * Math.PI * 100 / p.Rate);
                for (int i = 0; i < p.Samples.Length; i += 2)
                {
                    a += (p.Samples[i] - a) * k; b += (a - b) * k;
                    low += b * b; all += p.Samples[i] * p.Samples[i];
                }
                Assert.Less(low / all, 0.5, id);
            }
        }

        // ---- the players are in tune ----

        static double Strength(Pcm p, double hz)
        {
            double re = 0, im = 0;
            int n = Math.Min(p.Samples.Length / 2, p.Rate * 3 / 2);
            for (int i = 0; i < n; i++)
            {
                double w = 0.5 - 0.5 * Math.Cos(2 * Math.PI * i / n), x = p.Samples[i * 2] + p.Samples[i * 2 + 1], t = 2 * Math.PI * hz * i / p.Rate;
                re += x * w * Math.Cos(t); im += x * w * Math.Sin(t);
            }
            return Math.Sqrt(re * re + im * im);
        }

        [TestCase("c3")]
        [TestCase("g4")]
        [TestCase("c5")]
        [TestCase("a5")]
        public void StringsBarsAndHeldTonesAreInTune(string note)
        {
            int midi = Band.Midi(note);
            var players = new Dictionary<string, Action<Band>>
            {
                { "string", b => b.Pluck("lute", midi, 2.6f, 0.45f, 0, 0, 1, 0.5f, 0) },
                { "bar", b => b.Strike("chime", midi, 0, 1, 0.5f, 0) },
                { "held", b => b.Hold(new Way { Wave = "flute", Vibrato = 0 }, midi, 0, 1.8f, 0.5f, 0.5f, 0) }
            };
            foreach (var player in players)
            {
                var band = new Band("tune", 60, 4, 1);
                player.Value(band);
                Pcm p = band.Done(0.1f, 0, 0.5f, 0);
                double hz = Band.Hertz(midi), best = 0, at = 0;
                for (int cents = -60; cents <= 60; cents += 5)
                {
                    double s = Strength(p, hz * Math.Pow(2, cents / 1200.0));
                    if (s > best) { best = s; at = cents; }
                }
                Assert.LessOrEqual(Math.Abs(at), 8, player.Key + " plays " + note + " wrong by " + at + " cents");
            }
        }

        [Test]
        public void NotesAreReadAsTheyAreWritten()
        {
            var b = new Band("read", 60, 4, 4);
            Assert.AreEqual(60, Band.Midi("c4"));
            Assert.AreEqual(46, Band.Midi("bb2"));
            Assert.AreEqual(54, Band.Midi("f#3"));
            var notes = b.Read("g4:1 -:1 c5:2 | e5:4", 2);
            Assert.AreEqual(3, notes.Count);
            Assert.AreEqual(10f, notes[1].At);
            Assert.AreEqual(12f, notes[2].At);
            Assert.Throws<FormatException>(() => b.Read("g4:1 c5:2"), "a bar that is not full is a mistake");
            var chords = b.Chords("Am F,G/B");
            Assert.AreEqual(3, chords.Count);
            CollectionAssert.AreEqual(new[] { 9, 0, 4 }, chords[0].Tones);
            Assert.AreEqual(11, chords[2].Bass);
            Assert.AreEqual(6f, chords[2].At);
        }
    }

    public class GameMusicTests : AudioTestBase
    {
        const string Peace = "music.hearth.peace", War = "music.hearth.war";
        IGameMusic Music => Audio;

        void Start(string theme, float war = 0)
        {
            Music.SetMusic(theme, war);
            Audio.FinishLoading();
            Run(GameMusic.ComeSeconds + 0.3f);
            Assert.IsTrue(Audio.Music.Playing, theme);
        }

        [Test]
        public void MusicComesSoftlyAndAskingEveryFrameChangesNothing()
        {
            Music.SetMusic("title", 0);
            Audio.FinishLoading();
            Run(0.5f);
            float early = Audio.Music.GainOf("music.title");
            Assert.That(early, Is.GreaterThan(0).And.LessThan(0.3f));
            AudioSource source = Audio.Music.SourceOf("music.title");
            Assert.IsTrue(source.loop);
            Assert.AreEqual(0f, source.spatialBlend, "it has no place in the world");
            for (int i = 0; i < 100; i++) { Music.SetMusic("title", 0); Audio.Tick(0.05f, 0.05f); }
            Assert.AreEqual(1f, Audio.Music.GainOf("music.title"), 0.001f);
            Assert.AreSame(source, Audio.Music.SourceOf("music.title"));
            Music.StopMusic();
            Run(1);
            Assert.That(Audio.Music.GainOf("music.title"), Is.GreaterThan(0).And.LessThan(1), "it goes slowly");
            Run(2);
            Assert.AreEqual(0f, Audio.Music.GainOf("music.title"));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void TheGameNeverWaitsForTheMusic()
        {
            Made.Of(Peace);                                                                    // the code is warm, so only the work is measured
            System.GC.Collect();                                                               // what 600 tests before left behind is not measured here
            var watch = Stopwatch.StartNew();
            Music.SetMusic("hearth", 0);
            Audio.Tick(0.011f, 0.011f);
            Assert.Less(watch.ElapsedMilliseconds, 60);
            Assert.IsFalse(Audio.Music.Playing);
            double worst = 0, sum = 0; int frames = 0;
            while (!Audio.Music.Playing && frames < 6000)
            {
                watch.Restart();
                Audio.Tick(0.011f, 0.011f);
                double ms = watch.Elapsed.TotalMilliseconds;
                worst = Math.Max(worst, ms); sum += ms; frames++;
                System.Threading.Thread.Sleep(3);
            }
            Assert.IsTrue(Audio.Music.Playing, "the music came");
            Debug.Log($"CM AUDIO music of hearth came after {frames} frames, average {sum / frames:0.000} ms, worst {worst:0.00} ms in one frame");
        }

        [Test]
        public void WarComesQuicklyStaysAWhileAndGoesSlowly()
        {
            Start("hearth");
            Assert.AreEqual(1f, Audio.Music.GainOf(Peace), 0.001f);
            Assert.AreEqual(0f, Audio.Music.GainOf(War), 0.001f);

            Music.SetMusic("hearth", 1);
            Run(GameMusic.WarUpSeconds / 2);
            float p = Audio.Music.GainOf(Peace), w = Audio.Music.GainOf(War);
            Assert.AreEqual(1f, p * p + w * w, 0.02f, "together they are as loud as before");
            Run(GameMusic.WarUpSeconds);
            Assert.AreEqual(1f, Audio.Music.GainOf(War), 0.001f);
            Assert.AreEqual(0f, Audio.Music.GainOf(Peace), 0.001f);

            Music.SetMusic("hearth", 0);
            Run(GameMusic.WarHoldSeconds - 0.5f);
            Assert.AreEqual(1f, Audio.Music.GainOf(War), 0.001f, "a short pause in the fight is no peace");
            Run(1 + GameMusic.WarDownSeconds / 2);
            Assert.That(Audio.Music.War, Is.InRange(0.3f, 0.6f));
            Run(GameMusic.WarDownSeconds);
            Assert.AreEqual(0f, Audio.Music.GainOf(War), 0.001f);

            // two rounds of peace, then the land alone, then again music; a war ends the rest at once
            Run(Themes.Seconds("hearth") * GameMusic.RestAfterRounds + 9);
            Assert.IsTrue(Audio.Music.Resting);
            Assert.AreEqual(0f, Audio.Music.GainOf(Peace), 0.001f);
            Music.SetMusic("hearth", 1);
            Run(GameMusic.WarUpSeconds + 0.2f);
            Assert.IsFalse(Audio.Music.Resting);
            Assert.AreEqual(1f, Audio.Music.GainOf(War), 0.001f);
            Music.SetMusic("hearth", 0);
            Run(GameMusic.WarHoldSeconds + GameMusic.WarDownSeconds + 1);
            Assert.AreEqual(1f, Audio.Music.GainOf(Peace), 0.001f);
            Run(Themes.Seconds("hearth") * GameMusic.RestAfterRounds + GameMusic.RestSeconds + 9);
            Assert.IsFalse(Audio.Music.Resting);
            Assert.AreEqual(1f, Audio.Music.GainOf(Peace), 0.001f, "after the rest it comes back by itself");
        }

        [Test]
        public void AThemeChangesIntoAnotherAndOldOnesAreForgotten()
        {
            Start("title");
            Music.SetMusic("dark", 0);
            Audio.FinishLoading();
            Run(1);
            Assert.That(Audio.Music.GainOf("music.title"), Is.GreaterThan(0).And.LessThan(1));
            Assert.Greater(Audio.Music.GainOf("music.dark"), 0);
            Run(3);
            Assert.AreEqual(0f, Audio.Music.GainOf("music.title"));
            AudioSource title = Audio.Music.SourceOf("music.title");
            Assert.IsNotNull(title, "the one before is kept: Return by Death goes to the dark and back");
            Music.SetMusic("goddess", 0);
            Audio.FinishLoading();
            Run(4);
            Assert.AreEqual(2, Audio.Music.Loaded);
            Assert.IsNull(Audio.Music.SourceOf("music.title"));
            Assert.IsTrue(title == null, "its source is gone");
            Assert.AreEqual(1f, Audio.Music.GainOf("music.goddess"), 0.001f);
        }

        [Test]
        public void TheMusicStepsBackBehindWordsAndIsSilentBehindTheOwnersLine()
        {
            VoiceFiles.Enabled = false;
            Start("goddess");
            Audio.Say("g.dying");
            Run(1.5f);
            Assert.AreEqual(GameMusic.BehindVoice, Audio.Music.GainOf("music.goddess"), 0.001f);
            float seconds = Audio.Say("goddess.owner");
            Run(1.5f);
            Assert.AreEqual(0f, Audio.Music.GainOf("music.goddess"), "only the children are heard");
            Run(seconds + 3);
            Assert.AreEqual(1f, Audio.Music.GainOf("music.goddess"), 0.001f);

            Audio.Play("letters.tone", Vector3.zero);
            Run(1);
            Assert.AreEqual(GameMusic.BehindSting, Audio.Music.GainOf("music.goddess"), 0.001f);
            Run(6);
            Assert.AreEqual(1f, Audio.Music.GainOf("music.goddess"), 0.001f);
        }

        [Test]
        public void UnderWaterTheMusicIsMuffledToo()
        {
            Start("dark");
            Audio.SetLoop(SoundIds.Muffled, true);
            Run(2);
            Assert.IsTrue(FilterOf(Audio.Music.SourceOf("music.dark")).enabled);
            Music.SetMusic("title", 0);
            Audio.FinishLoading();
            Run(1);
            Assert.IsTrue(FilterOf(Audio.Music.SourceOf("music.title")).enabled, "also music that starts under water");
            Audio.SetLoop(SoundIds.Muffled, false);
            Run(2);
            Assert.IsFalse(FilterOf(Audio.Music.SourceOf("music.title")).enabled);
        }

        [Test]
        public void AnUnknownThemeWarnsOnceAndEmptyMeansSilence()
        {
            LogAssert.Expect(LogType.Warning, "CM AUDIO unknown music: nobody");
            Music.SetMusic("nobody", 0);
            Music.SetMusic("nobody", 0);
            Music.SetMusic("dark", float.NaN);
            Assert.AreEqual("dark", Audio.Music.Theme);
            Music.SetMusic("", 0);
            Assert.AreEqual("", Audio.Music.Theme);
            Music.SetMusic(null, 1);
            Run(0.2f);
            LogAssert.Expect(LogType.Warning, "CM AUDIO unknown sound id: music.title");
            Audio.Play("music.title", Vector3.zero);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void MusicThatIsSwitchedOffIsNotComputedUntilItIsWanted()
        {
            S.Settings.MusicVolume = 0;
            Music.SetMusic("dark", 0);
            Run(1);
            Assert.IsFalse(Audio.Music.Playing);
            S.Settings.MusicVolume = 0.5f;
            Audio.FinishLoading();
            Run(4);
            Assert.IsTrue(Audio.Music.Playing);
            Assert.AreEqual(SoundBank.Get("music.dark").Volume * 0.5f * S.Settings.Volume, Audio.Music.SourceOf("music.dark").volume, 0.001f);
        }
    }

    public class VolumeTests : AudioTestBase
    {
        [Test]
        public void EverySliderChangesItsOwnSoundsAtOnce()
        {
            VoiceFiles.Enabled = true;
            S.Settings.Volume = 1; S.Settings.EffectsVolume = 1; S.Settings.VoiceVolume = 1; S.Settings.MusicVolume = 1;
            Audio.SetMusic("dark", 0);
            Audio.FinishLoading();
            Audio.SetLoop("amb.valley", true, 0.8f);
            Run(4);
            AudioSource voice = Audio.Root.GetComponentsInChildren<AudioSource>(true).First(s => s.name == "voice");
            (float Effect, float Loop, float Music, float Voice) Now()
            {
                Audio.Play("win", Vector3.zero);
                Audio.Tick(0, 0);
                return (Audio.SourceOf("win").volume, Audio.SourceOf("amb.valley").volume, Audio.Music.SourceOf("music.dark").volume, voice.volume);
            }
            var full = Now();
            Assert.AreEqual(1f, full.Effect, 0.001f);
            Assert.AreEqual(0.8f, full.Loop, 0.001f);
            Assert.AreEqual(1f, full.Voice, 0.001f);

            S.Settings.EffectsVolume = 0.5f;
            Audio.Tick(0, 0);
            Assert.AreEqual(0.5f, Audio.SourceOf("win").volume, 0.001f, "also a sound that already runs");
            Assert.AreEqual(0.4f, Audio.SourceOf("amb.valley").volume, 0.001f);
            Assert.AreEqual(1f, voice.volume, 0.001f);
            Assert.AreEqual(full.Music, Audio.Music.SourceOf("music.dark").volume, 0.001f);

            S.Settings.VoiceVolume = 0.25f; S.Settings.MusicVolume = 0.1f;
            Audio.Tick(0, 0);
            Assert.AreEqual(0.25f, voice.volume, 0.001f);
            Assert.AreEqual(full.Music * 0.1f, Audio.Music.SourceOf("music.dark").volume, 0.001f);

            S.Settings.Volume = 0;
            Audio.Tick(0, 0);
            foreach (AudioSource s in Audio.Root.GetComponentsInChildren<AudioSource>(true))
                if (s.isPlaying || s == voice) Assert.AreEqual(0f, s.volume, s.name + ": the whole volume is 0");
        }

        [Test]
        public void WithoutCaptionsTheWordsAreHeardAndALineWithoutAVoiceIsStillShown()
        {
            var view = (CaptionView)S.Captions;
            S.Settings.Captions = false;
            VoiceFiles.Enabled = false;
            Audio.Say("n.sit");
            Assert.IsTrue(view.Visible, "nobody would know the line");
            VoiceFiles.Enabled = true;
            if (Resources.Load<AudioClip>("Voice/n.sit") == null) Assert.Ignore("no voice files: run pwsh tools/voices.ps1");
            Audio.Say("n.sit");
            Assert.IsFalse(view.Visible);
            Assert.IsTrue(Audio.Speaking);
            Assert.IsNotNull(Audio.VoiceClip);
            S.Settings.Captions = true;
            Audio.Say("n.sit");
            Assert.IsTrue(view.Visible);
        }

        [Test]
        public void WeatherAndPlacesAreComputedInTheBackgroundAndComeSlowly()
        {
            foreach (string id in new[] { "weather.rain", "weather.snow", "weather.storm", "amb.night", "amb.snow", "amb.forest", "amb.cave", "amb.steppe", "amb.glass" })
            {
                Audio.SetLoop(id, true, 0.6f);
                Assert.IsTrue(Audio.Looping(id), id);
                Assert.AreEqual(0f, Audio.LoopGain(id), id);
            }
            Audio.FinishLoading();
            Run(1);
            foreach (string id in new[] { "weather.storm", "amb.cave" })
            {
                Assert.AreEqual(0.6f, Audio.LoopGain(id), 0.001f, id);
                Assert.IsNotNull(Audio.SourceOf(id).clip, id);
                Assert.AreEqual(16f, Audio.SourceOf(id).clip.length, 0.01f, id);
            }
            Audio.SetLoop("weather.storm", false);
            Run(1);
            Assert.AreEqual(0f, Audio.LoopGain("weather.storm"));
        }

        [Test]
        public void ALoopThatIsStoppedBeforeItIsReadyStaysSilent()
        {
            Audio.SetLoop("weather.rain", true);
            Audio.SetLoop("weather.rain", false);
            Audio.FinishLoading();
            Run(1);
            Assert.AreEqual(0f, Audio.LoopGain("weather.rain"));
            Audio.SetLoop("weather.rain", true, 0.5f);
            Run(1);
            Assert.AreEqual(0.5f, Audio.LoopGain("weather.rain"), 0.001f);
        }
    }
}
