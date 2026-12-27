// Small tools that several missions use. Nothing here remembers anything: what a mission remembers stands in host.Numbers and host.Values.
// Numbers 48 to 63 belong to HintOnce (one for each hint). The missions use 0 to 47.
using System;
using CM.Core;

namespace CM.Missions
{
    static class Tools
    {
        const int FirstHint = 48;

        /// True once in so many seconds.
        public static bool Every(IMissionHost h, float seconds) => h.Sim.Tick % (int)(seconds * Rules.StepsPerSecond) == 0;

        public static float Distance(V2 a, V2 b) => (a - b).Length;

        /// Hints in Begin are lost, because the simulation throws away the events of its first moment. So hints are given from Step.
        public static void HintOnce(IMissionHost h, int index)
        {
            if (h.Numbers[FirstHint + index] != 0) return;
            h.Numbers[FirstHint + index] = 1;
            h.Hint(index);
        }

        /// Shows the place of a goal again and again, until the goal is done.
        public static void ShowPlace(IMissionHost h, int goal, V2 place, float radius)
        {
            if (Every(h, 2) && h.Sim.Goals[goal].Shown && !h.Sim.Goals[goal].Done) h.Sign(MissionSigns.GoalPlace, place, radius);
        }

        public static bool Lives(UnitState u, Team team) => u.Team == team && u.Hp > 0;

        /// The nearest living unit of a side in this radius. Hidden and flying ones and those under the ground do not count.
        public static UnitState Nearest(IMissionHost h, V2 p, Team team, float radius)
        {
            UnitState best = null;
            var units = h.Sim.Units;
            for (int i = 0; i < units.Count; i++)
            {
                UnitState u = units[i];
                if (!Lives(u, team) || u.Hidden || u.Below || u.Height > 0 || u.Activity == Activity.Held) continue;
                float d = Distance(u.Pos, p);
                if (d < radius) { radius = d; best = u; }
            }
            return best;
        }

        public static int Count(IMissionHost h, Team team, Predicate<UnitKind> kind = null)
        {
            int n = 0;
            var units = h.Sim.Units;
            for (int i = 0; i < units.Count; i++) if (Lives(units[i], team) && (kind == null || kind(units[i].Kind))) n++;
            return n;
        }

        /// A group in rows around a place.
        public static void Send(IMissionHost h, UnitKind kind, int count, V2 at, MissionOrder order, V2 to = default)
        {
            int row = (int)Math.Ceiling(Math.Sqrt(count));
            for (int i = 0; i < count; i++)
            {
                int id = h.Spawn(kind, Team.Enemy, at + new V2((i % row - (row - 1) * 0.5f) * 2.2f + h.Random01() - 0.5f, (i / row - (row - 1) * 0.5f) * 2.2f + h.Random01() - 0.5f));
                if (id != 0 && order != MissionOrder.None) h.Order(id, order, to);
            }
        }

        /// Stands or walks and has nobody to fight with.
        public static bool Free(UnitState u) => u.TargetId == 0 && (u.Activity == Activity.Idle || u.Activity == Activity.Walk || u.Activity == Activity.Hide || u.Activity == Activity.Cheer);

        /// The hunters of these kinds go after the nearest person of the player whom they can see, wherever he is.
        public static void Hunt(IMissionHost h, Predicate<UnitKind> hunter)
        {
            var units = h.Sim.Units;
            for (int i = 0; i < units.Count; i++)
            {
                UnitState u = units[i];
                if (!Lives(u, Team.Enemy) || !hunter(u.Kind) || !Free(u)) continue;
                UnitState prey = Nearest(h, u.Pos, Team.Player, 1000);
                h.Order(u.Id, MissionOrder.March, prey != null ? prey.Pos : h.Sim.Heart);
            }
        }

        /// People of nobody (Neutral) who wait at a place come to the player when he has beaten their guards and somebody of his is there.
        /// Returns how many came.
        public static int Join(IMissionHost h, V2 place, float radius)
        {
            if (Nearest(h, place, Team.Player, 9) == null || Nearest(h, place, Team.Enemy, radius + 5) != null) return 0;
            int n = 0;
            var units = h.Sim.Units;
            for (int i = 0; i < units.Count; i++)
                if (Lives(units[i], Team.Neutral) && Distance(units[i].Pos, place) <= radius) { h.GiveTo(units[i].Id, Team.Player); n++; }
            if (n > 0) h.Sign(MissionSigns.Joined, place, n);
            return n;
        }

        public static void Loot(IMissionHost h, V2 at, int food, int wood, int gold)
        {
            TeamState p = h.Sim.Player;
            p.Food += food; p.Wood += wood; p.Gold += gold;
            h.Sign(MissionSigns.Loot, at, food + wood + gold);
        }

        public static bool Worker(UnitKind kind) => Rules.Of(kind).Class == UnitClass.Worker;
    }
}
