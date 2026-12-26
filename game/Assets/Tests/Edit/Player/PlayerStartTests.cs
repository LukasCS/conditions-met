// Start test from the foundation (WP0). The package that owns this folder replaces it.
using CM.Contracts;
using CM.Player;
using UnityEngine;
using NUnit.Framework;

namespace CM.Tests.PlayerTests
{
    public class PlayerStartTests
    {
        [Test]
        public void RigChangesLevel()
        {
            IPlayerRig rig = RigFactory.Create(HandMode.Script, new GameSettings());
            rig.Blink(Vector3.zero, 0, ViewLevel.Command);
            Assert.AreEqual(ViewLevel.Command, rig.Level);
            Assert.IsInstanceOf<IHandGestures>(HandsFactory.Create(HandMode.Script, rig));
            Object.DestroyImmediate(rig.Root.gameObject);
        }
    }
}
