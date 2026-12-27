// "Bring so many people to that place." Used by hearth.2 and liraen.2. No fields: see MissionLogic.
// The goals of such a mission: 0 = so many of them, 1 = the last ones (hidden until 0 is done), 2 = all of them (not needed).
using CM.Core;

namespace CM.Missions
{
    public abstract class ArriveLogic : MissionLogic
    {
        protected const int Saved = 0, Enough = 1;       // host.Numbers: how many are there; the tick at which there were enough of them
        const int WaitForLast = 60;                      // seconds

        protected abstract V2 Place { get; }
        protected abstract float Radius { get; }
        protected abstract bool Counts(UnitState unit);
        /// The hint that is given when enough people are there.
        protected abstract int LastHint { get; }

        /// Returns how many are still on their way. Call it once in a second.
        protected int Arrive(IMissionHost host)
        {
            int alive = 0, need = host.Sim.Mission.Goals[0].Need, all = host.Sim.Mission.Goals[2].Need;
            var units = host.Sim.Units;
            for (int i = units.Count - 1; i >= 0; i--)
            {
                UnitState u = units[i];
                if (u.Team != Team.Player || !Counts(u)) continue;
                if (u.Hp <= 0) { if (host.Sim.Setup.Gift == GiftKind.OathOfRebirth && !u.Reborn && !Tools.Worker(u.Kind)) alive++; continue; }      // he will rise again
                if (u.Activity == Activity.Held || Tools.Distance(u.Pos, Place) > Radius) { alive++; continue; }
                host.Numbers[Saved]++;
                host.Remove(u.Id);                       // goes on over the edge of the valley
            }
            int saved = host.Numbers[Saved];
            host.SetGoal(0, saved);
            host.SetGoal(2, saved, false, saved + alive < all);
            if (saved + alive < need) { host.SetGoal(0, saved, false, true); host.Lose(host.Sim.Heart); return alive; }      // too few are left
            if (saved < need) return alive;
            // The last ones may still come: it is won when nobody is on the way any more, or after a minute.
            if (host.Numbers[Enough] == 0) { host.Numbers[Enough] = host.Sim.Tick; host.ShowGoal(1, true); Tools.HintOnce(host, LastHint); }
            if (alive == 0 || host.Sim.Tick - host.Numbers[Enough] > WaitForLast * Rules.StepsPerSecond) host.SetGoal(1, 1);
            return alive;
        }

        protected void ShowPlace(IMissionHost host) => Tools.ShowPlace(host, host.Sim.Goals[0].Done ? 1 : 0, Place, Radius);
    }
}