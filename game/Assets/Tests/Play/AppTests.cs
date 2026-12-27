// Settings file, command line, and the flat mode of the developers.
using System.Collections;
using System.IO;
using System.Linq;
using CM.App;
using CM.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CM.Tests.PlayTests
{
    public class AppTests : PlayBase
    {
        static string NewFile() => Path.Combine(Path.GetTempPath(), "cm-settings-" + System.Guid.NewGuid().ToString("N"), "settings.json");

        [Test]
        public void SettingsComeBack()
        {
            string file = NewFile();
            var keep = new SettingsFile(file);
            GameSettings s = keep.Load();
            Assert.AreEqual(30, s.SnapDegrees); Assert.IsFalse(s.StorySeen);
            s.Seated = true; s.LeftHanded = true; s.SnapDegrees = 45; s.LandHeightOffset = -0.2f; s.StorySeen = true; s.Vignette = false; s.Volume = 0.35f;
            keep.Save(s);
            GameSettings t = new SettingsFile(file).Load();
            Assert.AreEqual(JsonUtility.ToJson(s), JsonUtility.ToJson(t));
            Assert.IsFalse(File.Exists(file + ".new"));
            Directory.Delete(Path.GetDirectoryName(file), true);
        }

        [Test]
        public void ABrokenFileGivesNormalSettings()
        {
            string file = NewFile();
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllText(file, "{ \"Volume\": 7, \"LandHeightOffset\": -9, \"SnapDegrees\": 0 }");
            GameSettings s = new SettingsFile(file).Load();
            Assert.AreEqual(1, s.Volume); Assert.AreEqual(-0.4f, s.LandHeightOffset); Assert.AreEqual(30, s.SnapDegrees);
            File.WriteAllText(file, "{ \"Volume\": ");
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("CM SETTINGS"));
            Assert.AreEqual(JsonUtility.ToJson(new GameSettings()), JsonUtility.ToJson(new SettingsFile(file).Load()));
            Directory.Delete(Path.GetDirectoryName(file), true);
        }

        [Test]
        public void CommandLine()
        {
            AppOptions o = AppOptions.From(new[] { "game.exe", "-flat", "-dev", "-quitAfter", "15.5", "-start", "S8" }, false, false);
            Assert.AreEqual(HandMode.Flat, o.Mode); Assert.IsTrue(o.Dev); Assert.AreEqual(15.5f, o.QuitAfter); Assert.AreEqual("S8", o.Start); Assert.AreNotEqual("", o.SettingsFile);
            o = AppOptions.From(new[] { "game.exe" }, false, false);
            Assert.AreEqual(HandMode.Auto, o.Mode); Assert.IsFalse(o.Dev);
            Assert.IsFalse(AppOptions.From(new[] { "game.exe", "-dev" }, false, false).Dev, "no developer keys in the headset");
            o = AppOptions.From(new[] { "game.exe", "-script", "a.txt" }, true, false);
            Assert.AreEqual(HandMode.Script, o.Mode); Assert.AreEqual("", o.SettingsFile, "an automatic run must not change the settings of the player");
        }

        /// The save of the player is only touched by a normal start.
        [Test]
        public void OnlyANormalStartUsesTheRealSave()
        {
            string Save(bool batch, bool editor, params string[] args) => AppOptions.From(args, batch, editor).SaveFile;
            string real = Save(false, false, "game.exe");
            StringAssert.EndsWith("save.bin", real);
            Assert.AreEqual(real, Save(false, false, "game.exe", "-flat"));
            Assert.AreEqual("", Save(true, false, "game.exe")); Assert.AreEqual("", Save(false, false, "game.exe", "-script", "a.txt"));
            Assert.AreEqual("", Save(false, false, "game.exe", "-start", "S8")); Assert.AreEqual("", Save(false, false, "game.exe", "-flat", "-dev"));
            Assert.AreNotEqual(real, Save(false, true, "editor.exe"));
            StringAssert.EndsWith("mine.bin", Save(true, false, "game.exe", "-script", "a.txt", "-save", "mine.bin"));
            Assert.AreEqual("", new AppOptions().SaveFile);
        }

        [UnityTest, Timeout(Limit)]
        public IEnumerator SettingsAreKeptWhilePlaying()
        {
            string file = NewFile();
            yield return Start(StageIds.Room, file);
            App.Services.Settings.LandHeightOffset = 0.15f;
            // The file is written by the clock of the real world, not by the time of the game.
            for (float until = Time.realtimeSinceStartup + 10; Time.realtimeSinceStartup < until && !(File.Exists(file) && File.ReadAllText(file).Contains("0.15"));) yield return null;
            StringAssert.Contains("0.15", File.ReadAllText(file));
            Directory.Delete(Path.GetDirectoryName(file), true);
        }

        [UnityTest, Timeout(Limit)]
        public IEnumerator FlatModeStarts()
        {
            yield return Start(StageIds.Battle, "", HandMode.Flat);
            for (int i = 0; i < 60; i++) yield return null;
            Assert.IsTrue(App.Services.Rig.IsFlat);
            Assert.IsNull(App.Script);
            NoMagenta(App.Services.Rig.Camera, "flat mode");
            Assert.IsEmpty(Bad, string.Join("\n", Bad));
        }
    }
}
