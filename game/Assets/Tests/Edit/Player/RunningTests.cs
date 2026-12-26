using System.Collections;
using CM.Contracts;
using CM.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CM.Tests.PlayerTests
{
    /// The same objects in a really running game: frames, order of scripts, time.
    public class RunningTests
    {
        /// Sees the hands as any other script of the game does, in its own Update.
        sealed class Watcher : MonoBehaviour
        {
            public IHands Hands;
            public int Downs, Ups, Winds, Steps;
            void Update()
            {
                if (Hands.Right.PinchDown) Downs++;
                if (Hands.Right.PinchUp) Ups++;
                if (((IHandGestures)Hands).WindThrown(Side.Right, out _)) Winds++;
                Steps += Hands.HeightStep;
            }
        }

        [UnityTest]
        public IEnumerator ScriptHandsAndBlinkInARunningGame()
        {
            yield return new EnterPlayMode();
            // The empty scene of the test runner has a camera with ears. The scene of the game (Main.unity) has none: the rig brings them.
            foreach (AudioListener ears in Object.FindObjectsByType<AudioListener>()) Object.DestroyImmediate(ears.gameObject);
            var settings = new GameSettings();
            var rig = (PlayerRig)RigFactory.Create(HandMode.Script, settings);
            var hands = (ScriptHands)HandsFactory.Create(HandMode.Script, rig);
            var watcher = new GameObject("Watcher").AddComponent<Watcher>();
            watcher.Hands = hands;
            rig.Blink(new Vector3(100, 0, 100), 0, ViewLevel.Command);
            Assert.AreEqual(33, rig.Head.position.y, 0.01f, "the first place is taken at once");
            Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>().Length);
            yield return null;

            for (int i = 0; i < 3; i++)
            {
                hands.RightHand.SetPinch(true); yield return null; yield return null;
                hands.RightHand.SetPinch(false); yield return null; yield return null;
            }
            hands.RightHand.ThrowWind(Vector3.forward);
            yield return null; yield return null; yield return null;
            Assert.AreEqual(3, watcher.Downs);
            Assert.AreEqual(3, watcher.Ups);
            Assert.AreEqual(1, watcher.Winds);

            // A real pull with the grip, over frames.
            hands.RightHand.Place(rig.Head.position + new Vector3(5, -10, 15), rig.Head.position);
            yield return null;
            hands.RightHand.SetGrip(true); yield return null; yield return null;
            Vector3 before = rig.Head.position;
            for (int i = 0; i < 10; i++)
            {
                Pose p = hands.RightHand.Palm;
                hands.RightHand.Palm = new Pose(p.position + Vector3.back * 0.3f, p.rotation);
                yield return null;
            }
            yield return null;
            hands.RightHand.SetGrip(false); yield return null;
            Assert.AreEqual(before.z + 3, rig.Head.position.z, 0.05f);

            // Level change by one click. It is dark in the middle and takes about 0.3 s, also while the game stands still.
            Time.timeScale = 0;
            hands.HeightStep = 1;
            float start = Time.realtimeSinceStartup;
            yield return null; yield return null;
            Assert.IsTrue(rig.Blinking);
            Assert.AreEqual(ViewLevel.Command, rig.Level);
            while (rig.Blinking && Time.realtimeSinceStartup - start < 3) yield return null;
            Assert.AreEqual(ViewLevel.Sky, rig.Level);
            Assert.AreEqual(1, watcher.Steps);
            Assert.That(Time.realtimeSinceStartup - start, Is.InRange(0.2f, 1f));
            Time.timeScale = 1;
            Object.Destroy(rig.gameObject); Object.Destroy(watcher.gameObject);
            yield return null;

            // The mouse hand, with whatever mouse this computer has or has not.
            var flat = (PlayerRig)RigFactory.Create(HandMode.Flat, settings);
            IHands mouse = HandsFactory.Create(HandMode.Flat, flat);
            flat.Blink(new Vector3(100, 0, 100), 0, ViewLevel.Near);
            yield return null; yield return null;
            Assert.IsTrue(mouse.Left.Tracked && mouse.Right.Tracked);
            Assert.AreEqual(HandSourceKind.Mouse, mouse.Right.Source);
            Object.Destroy(flat.gameObject);
            yield return null;
            LogAssert.NoUnexpectedReceived();
            yield return new ExitPlayMode();
        }
    }
}
