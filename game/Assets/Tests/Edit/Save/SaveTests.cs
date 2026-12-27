// The save file. Every test uses its own folder and never the real save. OWNER: package 26.
using System;
using System.IO;
using CM.Contracts;
using CM.Core;
using CM.Save;
using NUnit.Framework;
using UnityEngine;

namespace CM.Tests.SaveTests
{
    public class SaveTests
    {
        string folder, file;

        [SetUp] public void Begin() { folder = Path.Combine(Path.GetTempPath(), "cm-save-test-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(folder); file = Path.Combine(folder, "save.bin"); }
        [TearDown] public void End() { Directory.Delete(folder, true); }

        static ISim Match(int steps)
        {
            var s = SimFactory.Create(new MatchSetup { Gift = GiftKind.LegionsCall, WavesWaitForTutorial = false });
            for (int i = 0; i < steps; i++) s.Step();
            return s;
        }

        static SaveGame InTheWar()
        {
            var war = new BattleSnapshot { Now = Match(6000), EnemiesBeaten = 5, UnitsLost = 2 };
            war.Moments.Add(new BattleMoment { Sim = Match(0), Number = 0 });
            war.Moments.Add(new BattleMoment { Sim = Match(2000), Number = 1, Picture = new byte[] { 1, 2, 3 } });
            war.Moments.Add(new BattleMoment { Sim = Match(4000), Number = 3, Picture = new byte[0] });
            var save = new SaveGame { StageId = StageIds.Battle, StoryDone = true, Battle = war, Run = new RunState { Gift = GiftKind.LegionsCall, Life = 4, HeroLevel = 3, HeroXp = 120 } };
            save.Progress.AddWin("hearth.1", 4, 900);
            return save;
        }

        [Test]
        public void EverythingComesBack()
        {
            SaveGame a = InTheWar();
            var store = new SaveStore(file);
            Assert.IsFalse(store.Exists);
            Assert.IsTrue(store.Write(a));
            SaveGame b = new SaveStore(file).Read(out SaveState state);
            Assert.AreEqual(SaveState.Good, state);
            Assert.AreEqual((a.StageId, true, GiftKind.LegionsCall, 4, 3, 120, "hearth.1"), (b.StageId, b.StoryDone, b.Run.Gift, b.Run.Life, b.Run.HeroLevel, b.Run.HeroXp, b.Run.MissionId));
            Assert.IsTrue(b.Progress.HasWon("hearth.1")); Assert.AreEqual(4, b.Progress.Won[0].Lives); Assert.AreEqual(900, b.Progress.Won[0].Seconds);
            Assert.AreEqual((5, 2, 3), (b.Battle.EnemiesBeaten, b.Battle.UnitsLost, b.Battle.Moments.Count));
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(a.Battle.Moments[i].Number, b.Battle.Moments[i].Number); Assert.AreEqual(a.Battle.Moments[i].Picture, b.Battle.Moments[i].Picture);
                Assert.AreEqual(a.Battle.Moments[i].Sim.StateHash(), b.Battle.Moments[i].Sim.StateHash());
            }
            for (int i = 0; i < 2000; i++) { a.Battle.Now.Step(); b.Battle.Now.Step(); }
            Assert.AreEqual(a.Battle.Now.StateHash(), b.Battle.Now.StateHash(), "it goes on in another way");
            Debug.Log("CM SAVE in the middle of a war: " + new FileInfo(file).Length / 1024 + " KB");
        }

        [Test]
        public void DamagedFilesNeverThrow()
        {
            var store = new SaveStore(file);
            var small = new SaveGame { StageId = StageIds.Gifts };
            Assert.IsTrue(store.Write(small));
            byte[] good = File.ReadAllBytes(file);
            var random = new System.Random(5);
            for (int i = 0; i < 300; i++)
            {
                byte[] bad = (byte[])good.Clone();
                if (i % 3 == 0) Array.Resize(ref bad, random.Next(bad.Length)); else bad[i < 60 ? i % bad.Length : random.Next(bad.Length)] ^= (byte)(1 + random.Next(255));
                File.WriteAllBytes(file, bad);
                Assert.IsNull(new SaveStore(file).Read(out SaveState state), "damage " + i); Assert.AreEqual(SaveState.Damaged, state);
            }
            // the save of before is used
            File.WriteAllBytes(file, good); small.StageId = StageIds.Race; Assert.IsTrue(store.Write(small));
            File.WriteAllBytes(file, new byte[] { 1, 2, 3 });
            Assert.AreEqual(StageIds.Gifts, store.Read(out SaveState now).StageId); Assert.AreEqual(SaveState.Good, now);
            store.Delete(); Assert.IsFalse(store.Exists); Assert.IsNull(store.Read(out now)); Assert.AreEqual(SaveState.None, now);
        }

        /// The next save must not push the damaged file over the good one of before.
        [Test]
        public void ADamagedFileIsPutAside()
        {
            var store = new SaveStore(file);
            store.Write(new SaveGame { StageId = "one" }); store.Write(new SaveGame { StageId = "two" });
            var broken = new byte[] { 7, 7, 7 };
            File.WriteAllBytes(file, broken);
            Assert.AreEqual("one", store.Read(out SaveState state).StageId); Assert.AreEqual(SaveState.Good, state);
            CollectionAssert.AreEqual(broken, File.ReadAllBytes(file + ".damaged"));
            Assert.IsTrue(store.Write(new SaveGame { StageId = "three" }));
            Assert.AreEqual("three", store.Read(out _).StageId);
            File.WriteAllBytes(file, broken);
            Assert.AreEqual("one", store.Read(out _).StageId, "the good save of before was lost");
        }

        /// The war goes on while the copy of it is written. Neither may disturb the other.
        [Test]
        public void WritingBesideARunningWar()
        {
            ISim war = Match(3000), alone = Match(3000), moment = Match(1000);
            ulong[] before = { (ulong)moment.StateHash() };
            var store = new SaveStore(file);
            for (int round = 0; round < 10; round++)
            {
                var shot = new BattleSnapshot { Now = war.Copy() };
                shot.Moments.Add(new BattleMoment { Sim = moment, Number = 1 });
                var now = shot.Now.StateHash();
                var task = System.Threading.Tasks.Task.Run(() => store.Write(new SaveGame { StageId = StageIds.Battle, Battle = shot }));
                for (int i = 0; i < 200; i++) { war.Step(); alone.Step(); if (i % 40 == 0) moment.Copy().Step(); }
                Assert.IsTrue(task.Result);
                SaveGame read = store.Read(out SaveState state);
                Assert.AreEqual(SaveState.Good, state); Assert.AreEqual(now, read.Battle.Now.StateHash()); Assert.AreEqual(before[0], (ulong)read.Battle.Moments[0].Sim.StateHash());
            }
            Assert.AreEqual(alone.StateHash(), war.StateHash());
        }

        [Test]
        public void WhatCanNotBeWrittenKeepsTheOldOne()
        {
            var store = new SaveStore(file);
            Assert.IsTrue(store.Write(new SaveGame { StageId = "a" }));
            using (File.Open(file + ".new", FileMode.Create, FileAccess.Write, FileShare.None)) Assert.IsFalse(store.Write(new SaveGame { StageId = "b" }));
            Assert.AreEqual("a", store.Read(out _).StageId);
            Assert.IsFalse(new SaveStore("").Write(new SaveGame()), "an automatic run keeps nothing");
        }
    }
}
