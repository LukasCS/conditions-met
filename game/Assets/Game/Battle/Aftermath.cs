// After a victory nobody asks the stage any more, but the war is not over for the raiders: they run away until the last one is gone, and
// the village goes back to its work. This small part goes on with the simulation until BattleStage.Clear takes everything away.
// It has no hands, no menus and no sounds: the last scene has its own.
using System.Collections.Generic;
using CM.Core;
using UnityEngine;

namespace CM.Battle
{
    [DefaultExecutionOrder(50)]
    internal sealed class Aftermath : MonoBehaviour
    {
        Field field; float time;
        readonly List<SimEvent> events = new List<SimEvent>(64);

        public static Aftermath On(Field field)
        {
            var a = field.Root.gameObject.AddComponent<Aftermath>();
            a.field = field;
            field.Units.Quiet = true;
            return a;
        }

        /// Asked in every frame: the headset is away and everything stands still.
        public System.Func<bool> Halt;
        public int RaidersLeft { get { int n = 0; if (field != null) foreach (UnitState u in field.Sim.Units) if (u.Team == Team.Enemy) n++; return n; } }

        void Update() => Step(Time.deltaTime);

        /// One picture. Tests without a running game call it themselves.
        public void Step(float dt)
        {
            if (field == null || field.S.Rig.Head == null) return;
            if (Halt != null && Halt()) dt = 0;
            field.Clock += dt;
            time += Mathf.Min(dt, 0.1f);
            while (time >= Rules.StepSeconds)
            {
                time -= Rules.StepSeconds;
                field.Sim.Step();
                events.Clear(); field.Sim.DrainEvents(events);
                field.Units.Capture(field.Sim); field.Buildings.Capture(field.Sim);
            }
            field.Marks.Clear(); field.Air.Clear();
            field.Units.Draw(Mathf.Clamp01(time / Rules.StepSeconds), dt, dt);
            field.Buildings.Draw(Mathf.Clamp01(time / Rules.StepSeconds), dt, dt);
            field.Effects.Draw(dt);
            field.Marks.Clear();                    // no rings under the people any more
            field.Marks.Send(); field.Air.Send();
        }
    }
}
