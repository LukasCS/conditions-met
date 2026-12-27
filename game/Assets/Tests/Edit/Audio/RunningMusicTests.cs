using System.Collections;
using System.Collections.Generic;
using System.Linq;
using CM.Audio;
using CM.Contracts;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace CM.Tests.AudioTests
{
    /// The music in a really running game, at volume 0.
    public class RunningMusicTests
    {
        /// Number of the frame and its time, the slowest first.
        static string Slowest(List<float> ms) => $"{ms.Count} frames, average {ms.Average():0.0} ms, slowest " +
            string.Join(", ", ms.Select((v, i) => (v, i)).OrderByDescending(x => x.v).Take(6).Select(x => $"#{x.i} {x.v:0.0} ms"));

        [UnityTest]
        public IEnumerator PeaceAndWarRunInStepAlsoAfterAPause()
        {
            yield return new EnterPlayMode();
            AudioListener.volume = 0;                                          // before the first source exists
            Services s = Fakes.Make();
            var audio = (GameAudio)AudioFactory.Create(s);
            // the same number of seconds without music first, so that slow frames of the editor are not blamed on the music
            double until = EditorApplication.timeSinceStartup + 6;
            var quiet = new List<float>();
            while (EditorApplication.timeSinceStartup < until) { yield return null; quiet.Add(Time.unscaledDeltaTime * 1000); }
            int collections = System.GC.CollectionCount(0);
            audio.SetMusic("dorrim", 0.5f);
            until = EditorApplication.timeSinceStartup + 60;
            var loading = new List<float>();
            while (!audio.Music.Playing && EditorApplication.timeSinceStartup < until) { yield return null; loading.Add(Time.unscaledDeltaTime * 1000); }
            Debug.Log($"CM AUDIO frames without music: {Slowest(quiet)}");
            Debug.Log($"CM AUDIO frames while music loads: {Slowest(loading)}, {System.GC.CollectionCount(0) - collections} memory collections");
            Assert.IsTrue(audio.Music.Playing, "the music came");
            AudioSource peace = audio.Music.SourceOf("music.dorrim.peace"), war = audio.Music.SourceOf("music.dorrim.war");

            for (int i = 0; i < 2; i++)
            {
                until = EditorApplication.timeSinceStartup + 1.5;
                while (EditorApplication.timeSinceStartup < until) yield return null;
                int a = peace.timeSamples, b = war.timeSamples;
                Debug.Log($"CM AUDIO running: peace at sample {a}, war at {b}, gains {audio.Music.GainOf("music.dorrim.peace"):0.00} {audio.Music.GainOf("music.dorrim.war"):0.00}");
                Assert.IsTrue(peace.isPlaying && war.isPlaying);
                Assert.Greater(a, 16000, "it runs");
                Assert.AreEqual(a, b, 1100, "both are at the same place (one block of the mixer may lie between the two questions)");
                if (i == 1) break;

                AudioListener.pause = true;                                   // the headset is taken off
                yield return null; yield return null;
                int before = peace.timeSamples;
                float gain = audio.Music.GainOf("music.dorrim.peace");
                until = EditorApplication.timeSinceStartup + 0.5;
                while (EditorApplication.timeSinceStartup < until) yield return null;
                Assert.AreEqual(before, peace.timeSamples, 1100, "it waits");
                Assert.AreEqual(gain, audio.Music.GainOf("music.dorrim.peace"));
                AudioListener.pause = false;
            }
            audio.Dispose();
            yield return new ExitPlayMode();
        }
    }
}
