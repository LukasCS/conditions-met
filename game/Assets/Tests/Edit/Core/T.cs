// Small helpers for the rule tests.
using System;
using System.Collections.Generic;
using CM.Core;
using NUnit.Framework;

namespace CM.Tests.CoreTests
{
    internal static class T
    {
        /// An open flat place between the village and the river, far from every tree.
        public static readonly V2 Field = new V2(120, 92);
        public static readonly List<SimEvent> Events = new List<SimEvent>();

        /// Waves never come by themselves within the first 150 s.
        public static ISim Sim(GiftKind gift = GiftKind.None, int level = 1) =>
            SimFactory.Create(new MatchSetup { Gift = gift, HeroLevel = level, HeroXp = Rules.XpForLevel(level) });

        public static void Run(ISim s, float seconds) { int n = (int)Math.Round(seconds * Rules.StepsPerSecond); for (int i = 0; i < n; i++) s.Step(); }

        public static bool RunUntil(ISim s, float seconds, Func<bool> done)
        {
            int n = (int)Math.Round(seconds * Rules.StepsPerSecond);
            for (int i = 0; i < n; i++) { if (done()) return true; s.Step(); }
            return done();
        }

        public static UnitState Unit(ISim s, int id) { foreach (var u in s.Units) if (u.Id == id) return u; return null; }
        public static BuildingState Building(ISim s, int id) { foreach (var b in s.Buildings) if (b.Id == id) return b; return null; }
        public static BuildingState Building(ISim s, BuildingKind kind) { foreach (var b in s.Buildings) if (b.Kind == kind) return b; return null; }
        public static UnitState First(ISim s, UnitKind kind) { foreach (var u in s.Units) if (u.Kind == kind) return u; return null; }
        public static int Count(ISim s, UnitKind kind) { int n = 0; foreach (var u in s.Units) if (u.Kind == kind && u.Hp > 0) n++; return n; }

        public static NodeState Node(ISim s, ResourceKind kind, V2 near)
        {
            NodeState best = null;
            foreach (var n in s.Nodes) if (n.Kind == kind && n.Amount > 0 && (best == null || (n.Pos - near).Length < (best.Pos - near).Length)) best = n;
            return best;
        }

        public static int Spawn(ISim s, UnitKind kind, V2 p) => SimDev.Spawn(s, kind, kind >= UnitKind.Skrit ? Team.Enemy : Team.Player, p);

        public static void Order(ISim s, CommandType type, int unit, int target = 0, V2 point = default) =>
            s.Enqueue(new Command { Type = type, Units = new[] { unit }, Target = target, Point = point });

        public static List<SimEvent> Drain(ISim s) { Events.Clear(); s.DrainEvents(Events); return Events; }

        public static SimEvent Find(ISim s, SimEventType type)
        {
            foreach (var e in Drain(s)) if (e.Type == type) return e;
            Assert.Fail("no event " + type);
            return default;
        }

        /// Runs one step and returns why the command was refused.
        public static RefuseReason Try(ISim s, Command c)
        {
            Drain(s);
            s.Enqueue(c); s.Step();
            foreach (var e in Drain(s)) if (e.Type == SimEventType.Refused && e.A == (int)c.Type) return e.Reason;
            return RefuseReason.None;
        }

        public static void Lift(ISim s, int unit) { Order(s, CommandType.Lift, unit); s.Step(); }

        public static void Drop(ISim s, int unit, V2 p, int target = 0) { Order(s, CommandType.Drop, unit, target, p); s.Step(); }
    }
}
