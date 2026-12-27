// Tests of the sound package. In batchmode the volume is 0, so nothing here is heard.
using System;
using System.Collections.Generic;
using CM.Audio;
using CM.Contracts;
using CM.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CM.Tests.AudioTests
{
    /// Every sound as numbers.
    public class SoundSampleTests
    {
        // the longest each sound may be, in seconds. An id without a row here fails.
        static readonly Dictionary<string, float> Longest = new Dictionary<string, float>
        {
            { "ui.hover", 0.1f }, { "ui.pick", 0.2f }, { "ui.drop", 0.25f }, { "ui.refuse", 0.4f }, { "ui.path", 0.12f },
            { "room.rain", 8 }, { "room.hum", 4 }, { "room.click", 0.12f }, { "room.fridge", 2 }, { "room.can", 1.8f },
            { "room.heart", 0.7f }, { "room.breath", 1.8f }, { "room.fall", 1.3f }, { "letters.tone", 4.5f }, { "letters.tick", 0.12f },
            { "unit.hello", 0.55f }, { "unit.lift", 0.6f }, { "unit.job", 0.45f }, { "unit.fall", 0.8f },
            { "hit.blade", 0.45f }, { "hit.arrow", 0.35f }, { "hit.stone", 0.4f },
            { "work.wood", 0.3f }, { "work.gold", 0.55f }, { "work.food", 0.45f }, { "work.build", 0.55f },
            { "building.done", 1.8f }, { "building.fall", 2.6f }, { "horn.enemy", 3.1f }, { "horn.age", 2.8f },
            { "power.wind", 1.3f }, { "power.heal", 2.6f }, { "power.meteor", 3.3f },
            { "level.up", 4.5f }, { "win", 4.2f }, { "lose", 3.6f }, { "amb.valley", 16 }, { "amb.river", 8 },
            // second build
            { "unit.hello.liraen", 1 }, { "unit.hello.dorrim", 0.6f }, { "unit.hello.gorrak", 0.6f }, { "unit.step.big", 0.6f },
            { "unit.thrown", 1.2f }, { "unit.land", 0.8f }, { "hit.siege", 1.6f }, { "hit.bolt", 0.5f }, { "hit.thorn", 0.35f },
            { "work.stone", 0.45f }, { "work.grow", 1 }, { "work.herd", 1.1f },
            { "building.rise", 2.4f }, { "building.walk", 1.2f }, { "building.settle", 2.2f }, { "building.stamp", 2.6f }, { "wall.build", 0.8f }, { "gate.move", 1.9f },
            { "tree.plant", 1 }, { "tree.wake", 2.5f }, { "tunnel.dig", 0.85f }, { "tunnel.open", 2.5f }, { "tunnel.walk", 1.3f }, { "banner.raise", 1.6f }, { "drum.war", 2.2f },
            { "goal.done", 2.4f }, { "goal.failed", 1.9f }, { "goal.hint", 0.7f }, { "menu.open", 0.45f }, { "menu.save", 1.1f },
            { "weather.rain", 16 }, { "weather.snow", 16 }, { "weather.storm", 16 }, { "weather.thunder", 5.2f },
            { "amb.night", 16 }, { "amb.snow", 16 }, { "amb.forest", 16 }, { "amb.cave", 16 }, { "amb.steppe", 16 }, { "amb.glass", 16 },
            { "music.title", 65 }, { "music.dark", 61 }, { "music.goddess", 69 }, { "music.hearth.peace", 88 }, { "music.hearth.war", 88 },
            { "music.liraen.peace", 93 }, { "music.liraen.war", 93 }, { "music.dorrim.peace", 84 }, { "music.dorrim.war", 84 }, { "music.gorrak.peace", 97 }, { "music.gorrak.war", 97 }
        };

        static IEnumerable<string> AllIds()
        {
            foreach (string id in SoundIds.All) yield return id;
            yield return Synth.Children;
        }

        [Test]
        public void EveryIdExistsAndDoesNotClip()
        {
            foreach (string id in AllIds())
            {
                Pcm p = Made.Of(id);
                Assert.IsNotNull(p, id);
                float peak = 0;
                double sum = 0;
                foreach (float x in p.Samples)
                {
                    Assert.IsFalse(float.IsNaN(x) || float.IsInfinity(x), id);
                    peak = Mathf.Max(peak, Mathf.Abs(x));
                    sum += x;
                }
                Assert.LessOrEqual(peak, 0.96f, id + " clips");
                Assert.GreaterOrEqual(peak, 0.15f, id + " is almost silent");
                Assert.Less(Math.Abs(sum / p.Samples.Length), 0.01, id + " has an offset");
            }
        }

        [Test]
        public void NoSoundIsLongerThanNeeded()
        {
            foreach (string id in SoundIds.All)
            {
                Pcm p = Made.Of(id);
                Assert.IsTrue(Longest.ContainsKey(id), id + " has no length limit in this test");
                Assert.LessOrEqual(p.Seconds, Longest[id] + 0.001f, id);
                if (Synth.IsAmbient(id)) continue;
                Assert.Less(Mathf.Abs(p.Samples[0]), 0.01f, id + " starts with a click");
                Assert.Less(Mathf.Abs(p.Samples[p.Samples.Length - 1]), 0.01f, id + " ends with a click");
                // no silent tail: something is still heard in the last 30 ms
                bool heard = false;
                for (int i = Math.Max(0, p.Samples.Length - p.Rate * 3 / 100); i < p.Samples.Length; i++)
                    heard |= Mathf.Abs(p.Samples[i]) > 0.0005f;
                Assert.IsTrue(heard, id + " ends in silence");
            }
        }

        [Test]
        public void LoopsJoinWithoutAStep()
        {
            foreach (string id in AllIds())
            {
                if (!Synth.IsAmbient(id)) continue;
                Pcm p = Made.Of(id);                                                 // for these ids MakeLoop gives the same
                int c = p.Channels;
                for (int ch = 0; ch < c; ch++)
                {
                    float inside = 0;
                    for (int i = c + ch; i < p.Samples.Length; i += c) inside = Mathf.Max(inside, Mathf.Abs(p.Samples[i] - p.Samples[i - c]));
                    float join = Mathf.Abs(p.Samples[ch] - p.Samples[p.Samples.Length - c + ch]);
                    Assert.LessOrEqual(join, inside, id);
                }
            }
            Assert.AreEqual(1f, Synth.MakeLoop("room.heart").Seconds, 0.01f, "one beat each second");
        }

        [Test]
        public void SameIdSameSamplesAndLevelUpIsTheLettersToneSofter()
        {
            CollectionAssert.AreEqual(Synth.Make("room.can").Samples, Synth.Make("room.can").Samples);
            Pcm tone = Synth.Make("letters.tone"), level = Synth.Make("level.up");
            int n = Math.Min(tone.Samples.Length, level.Samples.Length) / 2;      // the fade at the end differs
            for (int i = 0; i < n; i += 97) Assert.AreEqual(tone.Samples[i] * 0.5f, level.Samples[i], 0.001f);
        }

        [Test]
        public void TheMeteorLandsAfterOnePointTwoSeconds()
        {
            Pcm p = Synth.Make("power.meteor");
            Assert.Greater(Rms(p, 1.2f, 1.45f), 2 * Rms(p, 0.9f, 1.15f));
        }

        static float Rms(Pcm p, float from, float to)
        {
            double s = 0;
            int a = (int)(from * p.Rate), b = (int)(to * p.Rate);
            for (int i = a; i < b; i++) s += p.Samples[i] * p.Samples[i];
            return (float)Math.Sqrt(s / (b - a));
        }
    }

    public abstract class AudioTestBase
    {
        protected Services S;
        protected GameAudio Audio;
        protected FakeRig Rig;
        bool voicesWere;

        [SetUp]
        public void Make()
        {
            voicesWere = VoiceFiles.Enabled;
            S = Fakes.Make();
            Rig = (FakeRig)S.Rig;
            S.Captions = null;
            Audio = (GameAudio)AudioFactory.Create(S);
        }

        [TearDown]
        public void Clean()
        {
            VoiceFiles.Enabled = voicesWere;
            Audio.Dispose();
            Object.DestroyImmediate(Rig.Root.gameObject);
        }

        protected void Run(float seconds)
        {
            for (float t = 0; t < seconds; t += 0.05f) Audio.Tick(0.05f, 0.05f);
        }

        protected static AudioLowPassFilter FilterOf(AudioSource s) => s.GetComponent<AudioLowPassFilter>();
    }

    public class GameAudioTests : AudioTestBase
    {
        [Test]
        public void EveryIdPlaysAndLoops()
        {
            foreach (string id in SoundIds.All)
            {
                if (Themes.Is(id)) continue;                                         // music: GameMusicTests
                Audio.Play(id, Vector3.zero);
                Assert.IsNotNull(Audio.SourceOf(id), id);
                Assert.IsNotNull(Audio.SourceOf(id).clip, id);
                Run(0.1f);
            }
            foreach (string id in new[] { "room.rain", "room.hum", "room.heart", "amb.valley", "amb.river", "power.heal" })
            {
                Audio.SetLoop(id, true);
                Assert.IsTrue(Audio.Looping(id), id);
                Audio.SetLoop(id, false);
                Assert.IsFalse(Audio.Looping(id), id);
            }
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void AnUnknownIdWarnsOnce()
        {
            LogAssert.Expect(LogType.Warning, "CM AUDIO unknown sound id: no.such");
            Audio.Play("no.such", Vector3.zero);
            Audio.Play("no.such", Vector3.zero);
            Audio.SetLoop("no.such", true);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void SoundsComeFromTheirPlaceAndAGiantHearsFar()
        {
            var at = new Vector3(40, 2, 17);
            Audio.Play("hit.blade", at);
            AudioSource s = Audio.SourceOf("hit.blade");
            Assert.AreEqual(at, s.transform.position);
            Assert.AreEqual(1f, s.spatialBlend);
            float small = s.minDistance;
            Rig.Blink(Vector3.zero, 0, ViewLevel.Command);       // 30 times as tall while the sound runs
            Run(0.05f);
            Assert.AreEqual(small * 30, s.minDistance, 0.01f);

            Audio.Play("room.heart", at);
            Assert.AreEqual(0f, Audio.SourceOf("room.heart").spatialBlend, "the heart is inside the hero");
        }

        [Test]
        public void AHundredFightersDoNotDrownTheHeart()
        {
            for (int i = 0; i < 100; i++)
            {
                foreach (string id in new[] { "hit.blade", "hit.arrow", "hit.stone", "work.wood", "work.gold", "work.build", "unit.fall", "unit.job" })
                    Audio.Play(id, Vector3.zero);
                Audio.Tick(0.01f, 0.01f);
            }
            Assert.LessOrEqual(Audio.Playing("hit.blade"), 4);
            Assert.Greater(Audio.Playing("hit.blade"), 0);
            Audio.Play("horn.enemy", Vector3.zero);
            Audio.Play("room.heart", Vector3.zero);
            Audio.Play("letters.tone", Vector3.zero);
            Assert.AreEqual(1, Audio.Playing("horn.enemy"));
            Assert.AreEqual(1, Audio.Playing("room.heart"));
            Assert.AreEqual(1, Audio.Playing("letters.tone"));
            Assert.LessOrEqual(Audio.Root.GetComponentsInChildren<AudioSource>().Length, GameAudio.PoolSize + 1);
        }

        [Test]
        public void UnderWaterTheRainIsMuffledAndTheHeartIsNot()
        {
            Audio.SetLoop("room.rain", true);
            Audio.SetLoop(SoundIds.Muffled, true);
            Run(2);
            Assert.AreEqual(1f, Audio.MuffleAmount, 0.001f);
            AudioLowPassFilter rain = FilterOf(Audio.SourceOf("room.rain"));
            Assert.IsTrue(rain.enabled);
            Assert.Less(rain.cutoffFrequency, 600);
            Audio.Play("room.heart", Vector3.zero);
            Audio.Play("room.can", Vector3.zero);
            Assert.IsFalse(FilterOf(Audio.SourceOf("room.heart")).enabled);
            Assert.IsTrue(FilterOf(Audio.SourceOf("room.can")).enabled, "a sound that starts under water is muffled");
            Audio.SetLoop(SoundIds.Muffled, false);
            Run(2);
            Assert.AreEqual(0f, Audio.MuffleAmount);
            Assert.IsFalse(rain.enabled);
        }

        [Test]
        public void LoopsComeAndGoSlowly()
        {
            Audio.SetLoop("amb.valley", true, 0.8f);
            Run(0.2f);
            float early = Audio.LoopGain("amb.valley");
            Assert.That(early, Is.GreaterThan(0).And.LessThan(0.8f));
            Run(1);
            Assert.AreEqual(0.8f, Audio.LoopGain("amb.valley"), 0.001f);
            Audio.SetLoop("amb.valley", false);
            Run(1);
            Assert.AreEqual(0f, Audio.LoopGain("amb.valley"));
        }

        [Test]
        public void AskingForALoopEveryFrameDoesNotStartItAgain()
        {
            for (int i = 0; i < 30; i++)
            {
                Audio.SetLoop("amb.river", true, 0.6f);
                Audio.SourceOf("amb.river").Pause();       // as when the headset is taken off
                Audio.Tick(0.05f, 0.05f);
            }
            Assert.AreEqual(0.6f, Audio.LoopGain("amb.river"), 0.001f);
        }

        [Test]
        public void SayWithoutAVoiceFileTakesTheReadingTime()
        {
            VoiceFiles.Enabled = false;
            float seconds = Audio.Say("n.sit");
            Assert.AreEqual(0.06f * StoryText.Get("n.sit").Length + 1.2f, seconds, 0.001f);
            Assert.IsNull(Audio.VoiceClip);
            Assert.IsTrue(Audio.Speaking);
            Run(seconds - 0.2f);
            Assert.IsTrue(Audio.Speaking);
            Run(0.4f);
            Assert.IsFalse(Audio.Speaking);
            Assert.IsFalse(((CaptionView)S.Captions).Visible);
        }

        [Test]
        public void SayPlaysTheVoiceFileWhenThereIsOne()
        {
            VoiceFiles.Enabled = true;
            AudioClip file = Resources.Load<AudioClip>("Voice/n.sit");
            if (file == null) Assert.Ignore("no voice files: run pwsh tools/voices.ps1");
            float seconds = Audio.Say("n.sit");
            Assert.AreSame(file, Audio.VoiceClip);
            Assert.AreEqual(file.length + 0.35f, seconds, 0.001f);
        }

        [Test]
        public void EveryVoiceFileBelongsToALineAndDoesNotClip()
        {
            AudioClip[] clips = Resources.LoadAll<AudioClip>("Voice");
            if (clips.Length == 0) Assert.Ignore("no voice files: run pwsh tools/voices.ps1");
            foreach (AudioClip clip in clips)
            {
                Assert.IsTrue(GameText.Has(clip.name), clip.name + " is a voice without a line");
                var data = new float[clip.samples * clip.channels];
                Assert.IsTrue(clip.GetData(data, 0), clip.name);
                float peak = 0;
                foreach (float x in data) peak = Mathf.Max(peak, Mathf.Abs(x));
                Assert.That(peak, Is.InRange(0.3f, 0.99f), clip.name);
                Assert.Less(clip.length, 11, clip.name);
            }
            foreach (string id in StoryText.AllIds)
                if (id != "letters.3" && !id.StartsWith("screen.") && !id.StartsWith("r.") && Resources.Load<AudioClip>("Voice/" + id) == null) Debug.Log("CM AUDIO " + id + " has no voice yet: run pwsh tools/voices.ps1");
        }

        [Test]
        public void BehindTheOwnersLineThereAreOnlyTheChildren()
        {
            VoiceFiles.Enabled = false;
            Audio.SetLoop("amb.valley", true);
            Run(1);
            float seconds = Audio.Say("goddess.owner");
            Run(1);
            Assert.IsTrue(Audio.Looping(Synth.Children));
            Assert.AreEqual(0f, Audio.LoopGain("amb.valley"));
            Assert.Greater(Audio.LoopGain(Synth.Children), 0.9f);
            Run(seconds);
            Assert.IsFalse(Audio.Looping(Synth.Children));
            Run(1);
            Assert.AreEqual(1f, Audio.LoopGain("amb.valley"), 0.001f);
        }

        [Test]
        public void TheEarIsAddedWhenNobodyElseAddsOne()
        {
            int before = Object.FindObjectsByType<AudioListener>().Length;
            Run(0.1f);
            Assert.AreEqual(Math.Max(1, before), Object.FindObjectsByType<AudioListener>().Length);
        }
    }

    public class CaptionTests : AudioTestBase
    {
        CaptionView View => (CaptionView)S.Captions;

        [Test]
        public void TheTextStandsInFrontOfTheEyesAndStaysThere()
        {
            foreach (ViewLevel level in new[] { ViewLevel.Human, ViewLevel.Command, ViewLevel.Sky })
            {
                Rig.Blink(new Vector3(100, 5, 50), 90, level);
                Rig.Head.localRotation = Quaternion.identity;
                View.Show("This is my room.", 5);
                Transform text = View.Label.transform.parent;
                Vector3 to = text.position - Rig.Head.position;
                Assert.AreEqual(CaptionView.Distance * Rig.Scale, to.magnitude, 0.01f * Rig.Scale);
                Assert.Less(to.y, 0, "a little below the eyes");
                Assert.Less(Vector3.Angle(to, Rig.Head.forward), 15);

                Vector3 where = text.position;
                Rig.Head.localRotation = Quaternion.Euler(0, 70, 0);
                Run(0.2f);
                Assert.AreEqual(where, text.position, "it is not stuck to the face");
            }
        }

        [Test]
        public void AfterAChangeOfViewLevelTheTextIsInFrontAgain()
        {
            View.Show("This is my room.", 5);
            Rig.Blink(new Vector3(30, 0, 30), 180, ViewLevel.Command);
            Run(0.1f);
            Assert.AreEqual(CaptionView.Distance * 30, Vector3.Distance(View.Label.transform.parent.position, Rig.Head.position), 0.5f);
        }

        [Test]
        public void LettersAreAtLeastTwoAndAHalfCentimetresAndTheFontHasThemAll()
        {
            View.Show("H", 3);
            var face = View.Label.font.faceInfo;
            float capital = face.capLine / face.pointSize * face.scale * CaptionView.FontSize * 0.1f;
            Assert.GreaterOrEqual(capital, 0.025f);
            foreach (string id in StoryText.AllIds)
                foreach (char c in StoryText.Get(id))
                    Assert.IsTrue(View.Label.font.HasCharacter(c), id + " needs " + c);
        }

        [Test]
        public void YsmereHasHerColourAlsoBetweenTheMissions()
        {
            Assert.AreEqual(CaptionStyle.Goddess, CaptionView.StyleOf("g.wake"));
            Assert.AreEqual(CaptionStyle.Goddess, CaptionView.StyleOf("c.choose"));
            Assert.AreEqual(CaptionStyle.Thought, CaptionView.StyleOf("thought.1"));
            Assert.AreEqual(CaptionStyle.Plain, CaptionView.StyleOf("n.sit"));
        }

        [Test]
        public void ClearEndsTextAndVoice()
        {
            Audio.Say("thought.1");
            Assert.IsTrue(View.Visible);
            View.Clear();
            Assert.IsFalse(View.Visible);
            Assert.IsFalse(Audio.Speaking);
        }

        [Test]
        public void Pictures()
        {
            VoiceFiles.Enabled = false;
            Camera camera = Rig.Camera;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.fieldOfView = 60;
            Rig.Head.localRotation = Quaternion.identity;

            // S6: the thoughts in full black
            camera.backgroundColor = Color.black;
            Audio.Say("thought.1");
            View.ShowFully();
            Assert.Greater(Bright(camera, "captions-dark"), 1500, "the letters are seen in the dark");

            // S8: the owner's line against a bright sky, with a thing in front of it
            camera.backgroundColor = new Color(0.75f, 0.86f, 1f);
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.transform.position = Rig.Head.position + new Vector3(0.25f, -0.35f, 0.9f);
            block.transform.localScale = new Vector3(0.3f, 0.3f, 0.05f);
            Audio.Say("goddess.owner");
            View.ShowFully();
            Bright(camera, "captions-goddess-sky");
            Object.DestroyImmediate(block);

            // S12: a short line at Command level over green ground, the head looking down at the fight
            camera.backgroundColor = new Color(0.55f, 0.7f, 0.45f);
            Rig.Blink(Vector3.zero, 0, ViewLevel.Command);
            Rig.Head.localRotation = Quaternion.Euler(35, 0, 0);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.localScale = Vector3.one * 40;
            View.Show("Not enough wood", 3);
            View.ShowFully();
            Bright(camera, "captions-command");
            Object.DestroyImmediate(ground);
        }

        /// Saves the picture and returns the number of light pixels.
        static int Bright(Camera camera, string name)
        {
            Shots.Save(camera, name);
            Texture2D picture = Shots.Take(camera);
            int n = 0;
            foreach (Color32 p in picture.GetPixels32()) if (p.r > 190 && p.g > 150 && p.b > 90) n++;
            Object.DestroyImmediate(picture);
            return n;
        }
    }

    public class TempVoiceGuardTests
    {
        [Test]
        public void APublicBuildWithTemporaryVoicesIsRefused()
        {
            var temporary = new List<string> { "a.wav" };
            var error = Assert.Throws<BuildFailedException>(() => TempVoiceGuard.Check(temporary, true));
            StringAssert.Contains("PUBLIC BUILD REFUSED", error.Message);
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("testing only"));
            TempVoiceGuard.Check(temporary, false);
            Assert.DoesNotThrow(() => TempVoiceGuard.Check(new List<string>(), true));
        }

        [Test]
        public void TheMarkIsFoundInTemporaryFilesOnly()
        {
            string root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "cm-voice-" + Guid.NewGuid().ToString("N"));
            string folder = System.IO.Path.Combine(root, "Game", "Resources", "Voice");
            System.IO.Directory.CreateDirectory(folder);
            try
            {
                System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "temp.wav"), "RIFF....LIST....INFOICMT" + VoiceFiles.TempMark + " 0123");
                System.IO.File.WriteAllText(System.IO.Path.Combine(folder, "real.wav"), "RIFF....WAVEfmt ");
                var found = TempVoiceGuard.Find(root);
                Assert.AreEqual(1, found.Count);
                StringAssert.EndsWith("temp.wav", found[0]);
            }
            finally { System.IO.Directory.Delete(root, true); }
        }

        [Test]
        public void UnityRunsTheGuardInEveryBuild()
        {
            CollectionAssert.Contains(TypeCache.GetTypesDerivedFrom<IPreprocessBuildWithReport>(), typeof(TempVoiceGuard));
            CollectionAssert.Contains(TypeCache.GetTypesDerivedFrom<IPostprocessBuildWithReport>(), typeof(TempVoiceGuard));
        }
    }
}
