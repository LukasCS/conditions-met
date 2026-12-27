// Starts the real game with script hands. Every frame is 1/30 s of game time, however long the computer needs for it.
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CM.App;
using CM.Contracts;
using CM.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CM.Tests.PlayTests
{
    public abstract class PlayBase
    {
        protected const int Limit = 420000;
        protected GameApp App;
        protected readonly List<string> Bad = new List<string>();
        protected ScriptRunner Bot => App.Script;
        protected ISim Sim => App.Battle.Sim;

        [SetUp]
        public void Begin()
        {
            Bad.Clear();
            Application.logMessageReceived += Hear;
            Debug.Log("CM TEST " + TestContext.CurrentContext.Test.Name);
        }

        void Hear(string text, string stack, LogType type)
        {
            if (type != LogType.Log && !text.StartsWith("CM SETTINGS")) Bad.Add(type + ": " + text);
        }

        [UnityTearDown]
        public IEnumerator End()
        {
            Application.logMessageReceived -= Hear;
            Time.captureDeltaTime = 0; Time.timeScale = 1; AudioListener.pause = false;
            if (App == null) yield break;                    // no scene was loaded; the scene that is open belongs to the test runner
            App.Battle?.Clear();
            App = null;
            // A new empty scene, so that nothing of this game runs on in the next test.
            Scene old = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty " + Time.frameCount));
            yield return SceneManager.UnloadSceneAsync(old);
        }

        protected IEnumerator Start(string stage = "", string settings = "", HandMode mode = HandMode.Script, string save = "", bool early = false)
        {
            AppOptions.Next = new AppOptions { Mode = mode, Start = stage, SettingsFile = settings, SaveFile = save, Shots = Shots.Folder };
            Time.captureDeltaTime = 1 / 30f;
            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            App = Object.FindAnyObjectByType<GameApp>();
            Assert.IsNotNull(App);
            yield return null; yield return null;
            if (save != "" && !early) yield return Models();
        }

        /// The models are built in the background, in real time, while a test runs much faster than real time.
        protected IEnumerator Models()
        {
            var art = App.Services.Art as IArtReady;
            for (float until = Time.realtimeSinceStartup + 180; art != null && !art.Ready;)
            {
                Assert.Less(Time.realtimeSinceStartup, until, "the models are not ready after 180 s");
                yield return new WaitForSecondsRealtime(0.05f);
            }
        }

        /// Runs one thing of the script player and fails with its words.
        protected IEnumerator Do(IEnumerator what)
        {
            yield return what;
            Assert.IsNull(Bot.Error, Bot.Error);
        }

        protected IEnumerator Wait(float seconds) { yield return Bot.Wait(seconds); }

        protected static void NoMagenta(Camera camera, string where)
        {
            Texture2D shot = Shots.Take(camera, 480, 270);
            int n = shot.GetPixels32().Count(p => p.r > 200 && p.g < 40 && p.b > 200);
            Object.DestroyImmediate(shot);
            Assert.Less(n, 6, "magenta in the picture of " + where);
        }

        protected static void DeleteOldShots(string begin)
        {
            Directory.CreateDirectory(Shots.Folder);
            foreach (string f in Directory.GetFiles(Shots.Folder, begin + "*.png")) File.Delete(f);
        }
    }
}
