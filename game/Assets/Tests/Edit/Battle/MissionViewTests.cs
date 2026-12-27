// Every mission can be entered and shown, and a war that was left goes on. OWNER: package 25.
using System.Linq;
using CM.Battle;
using CM.Contracts;
using CM.Core;
using NUnit.Framework;

namespace CM.Tests.BattleTests
{
    public class MissionViewTests
    {
        static readonly string[] Ids = { "hearth.1", "hearth.2", "liraen.1", "liraen.2", "dorrim.1", "dorrim.2", "gorrak.1", "gorrak.2" };

        static Services For(string id)
        {
            Services s = Fakes.Make();
            s.Run.MissionId = id; s.Run.Race = MissionBook.Of(id).Race;
            return s;
        }

        [TestCaseSource(nameof(Ids))]
        public void MissionIsShownAndGoesOnAfterASave(string id)
        {
            ISim now;
            BattleSnapshot shot;
            using (var d = new BattleDriver(GiftKind.None, For(id)))
            {
                Assert.AreEqual(id, d.Sim.Setup.MissionId);
                d.Seconds(4);
                Assert.Greater(d.Sim.Tick, 40, "the war stands still");
                Assert.IsTrue(d.Sim.Units.Any(u => u.Team == Team.Player));
                shot = d.Stage.Snapshot();
                Assert.IsNotNull(shot); Assert.AreEqual(1, shot.Moments.Count);
                now = d.Sim.Copy();
                Assert.AreEqual(now.StateHash(), shot.Now.StateHash());
                d.Seconds(1);
                Assert.AreEqual(now.StateHash(), shot.Now.StateHash(), "the snapshot moves with the war");
            }
            Services again = For(id);
            again.Run.Resume = shot;
            using (var d = new BattleDriver(GiftKind.None, again))
            {
                Assert.IsNull(again.Run.Resume, "it would be used twice");
                Assert.AreEqual(1, d.Stage.Anchors.Count);
                Assert.GreaterOrEqual(d.Sim.Tick, now.Tick);
                d.Seconds(2);
                Assert.Greater(d.Sim.Tick, now.Tick);
            }
        }
    }
}
