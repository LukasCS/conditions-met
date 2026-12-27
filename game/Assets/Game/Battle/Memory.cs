// Return by Death: what only the hero remembers (DESIGN.md 8.3). Grey footprints of the raiders of the last life, a faint glow where the
// Hall was hurt first, and a cold hand on the side from which a wave comes that he has already seen.
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.Battle
{
    internal sealed class Memory
    {
        public const float ColdBefore = 3f, ColdFor = 9f;      // the hand grows cold a little before the horn
        const int MostPrints = 1500;
        const float Cell = 3f, Every = 0.5f;

        struct Print { public V2 At; public float Turn; public bool Left; }
        public struct Wave { public int Number; public float Horn; public V2 From; }

        readonly Field field;
        readonly List<Print> now = new List<Print>(), last = new List<Print>();
        readonly HashSet<int> cells = new HashSet<int>();
        readonly List<Wave> seen = new List<Wave>();
        QuadBatch drawn;
        float wait;
        V2? hurtNow, hurtLast;
        float hallHp = -1;
        float cold; Side coldSide; float coldPulse;

        public Memory(Field field) { this.field = field; }

        public int PrintsShown => last.Count;
        public IReadOnlyList<Wave> Seen => seen;
        public float Cold => cold;
        public Side ColdSide => coldSide;
        public V2? HallBroke => hurtLast;

        /// Call it after every step of the simulation.
        public void Watch(ISim sim)
        {
            wait -= Rules.StepSeconds;
            BuildingView hall = field.Buildings.FindRole(BuildingRole.Hall, Team.Player);
            if (hall != null)
            {
                if (hurtNow == null && hallHp >= 0 && hall.Hp < hallHp - 0.01f) hurtNow = Attacker(hall) ?? hall.Pos;
                hallHp = hall.Hp;
            }
            if (wait > 0) return;
            wait = Every;
            IReadOnlyList<UnitState> units = sim.Units;
            for (int i = 0; i < units.Count && now.Count < MostPrints; i++)
            {
                UnitState u = units[i];
                if (u.Team != Team.Enemy || u.Activity != Activity.Walk) continue;
                int turn = Mathf.RoundToInt(Mathf.Repeat(u.FacingDeg, 360) / 90) & 3;
                int cell = ((int)(u.Pos.X / Cell) * 512 + (int)(u.Pos.Z / Cell)) * 4 + turn;
                if (!cells.Add(cell)) continue;
                now.Add(new Print { At = u.Pos, Turn = u.FacingDeg, Left = (now.Count & 1) == 0 });
            }
        }

        V2? Attacker(BuildingView hall)
        {
            V2? best = null; float most = 30;
            foreach (UnitView v in field.Units.All)
            {
                if (v.Team != Team.Enemy || !v.Alive) continue;
                float d = (field.S.World.ToSim(v.Now) - hall.Pos).Length;
                if (d < most) { most = d; best = field.S.World.ToSim(v.Now); }
            }
            return best;
        }

        public void WaveSeen(int number, float horn, V2 from)
        {
            for (int i = 0; i < seen.Count; i++)
            {
                if (Mathf.Abs(seen[i].Horn - horn) > 1) continue;
                seen[i] = new Wave { Number = number, Horn = horn, From = from };
                return;
            }
            seen.Add(new Wave { Number = number, Horn = horn, From = from });
        }

        /// The hero died: what he saw in this life becomes memory.
        public void NextLife()
        {
            if (now.Count > 0) { last.Clear(); last.AddRange(now); }
            now.Clear(); cells.Clear();
            foreach (Wave w in seen) known.Add(Key(w));
            if (hurtNow != null) hurtLast = hurtNow;
            hurtNow = null; hallHp = -1; cold = 0; wait = 0;
            DrawPrints();
        }

        void DrawPrints()
        {
            if (drawn == null) drawn = new QuadBatch("Footprints", field.Root, MostPrints * 2, -20, -1) { World = field.S.World };
            drawn.Clear();
            foreach (Print p in last)
            {
                float a = p.Turn * Mathf.Deg2Rad;
                Vector3 f = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)), r = new Vector3(f.z, 0, -f.x);
                for (int k = 0; k < 2; k++)
                {
                    Vector3 at = field.S.World.ToWorld(p.At) + r * ((k == 0) == p.Left ? 0.42f : -0.42f) + f * (k * 1.1f);
                    at.y = field.S.World.ToWorld(new V2(at.x, at.z)).y + 0.16f;
                    drawn.Plane(at, r * 0.42f, f * 0.72f, Paint.Grey.With(0.52f), Mark.Footprint);
                }
            }
            drawn.Send();
        }

        public void Tick(float dt)
        {
            if (hurtLast != null && field.S.Rig.Level != ViewLevel.Sky)
            {
                float a = 0.22f + 0.1f * Mathf.Sin(field.Clock * 1.7f);
                field.Marks.OnGround(hurtLast.Value, 3.2f, Paint.Cold.With(a), Mark.Spot, 0, 0, 0.8f, 0.2f);
                field.Marks.OnGround(hurtLast.Value, 2.2f, Paint.Cold.With(a), Mark.Ring, 1, 0.9f, 0.8f, 0.2f);
            }

            float want = 0; float time = field.Sim.Time;
            for (int i = 0; i < seen.Count && field.Sim.Setup.Life > 1; i++)
            {
                float t = time - (seen[i].Horn - ColdBefore);
                if (t < 0 || t > ColdFor || !known.Contains(Key(seen[i]))) continue;
                want = 1;
                Vector3 way = field.S.World.ToWorld(seen[i].From) - field.Eyes;
                coldSide = Vector3.Dot(way, field.S.Rig.Head.right) < 0 ? Side.Left : Side.Right;
            }
            cold = Mathf.MoveTowards(cold, want, dt * 0.8f);
            if (cold <= 0) return;
            IHand hand = field.Hand(coldSide);
            coldPulse -= dt;
            if (coldPulse <= 0 && want > 0) { coldPulse = 1.1f; hand.Pulse(0.35f, 0.12f); }
            if (!hand.Tracked) return;
            float s = field.Scale;
            Transform head = field.S.Rig.Head;
            Vector3 c = hand.Palm.position;
            field.Air.Plane(c, head.right * 0.11f * s, head.up * 0.11f * s, Paint.Cold.With(0.6f * cold), Mark.Spot, 0, 0, 1);
            for (int k = 0; k < 7; k++)            // slow, falling, cold breath round the fingers
            {
                float a = field.Clock * 0.7f + k * 0.9f, fall = Mathf.Repeat(field.Clock * 0.35f + k * 0.143f, 1);
                Vector3 p = c + new Vector3(Mathf.Sin(a) * 0.05f, 0.03f - fall * 0.09f, Mathf.Cos(a * 1.3f) * 0.05f) * s;
                field.Air.Plane(p, head.right * 0.006f * s, head.up * 0.006f * s, Paint.White.With(cold * (1 - fall)), Mark.Spot, 0, 0, 1);
            }
        }

        // Only waves of an earlier life are memory; a wave of this life becomes memory with the next one.
        readonly HashSet<int> known = new HashSet<int>();
        static int Key(in Wave w) => Mathf.RoundToInt(w.Horn);

        public void Destroy() { drawn?.Destroy(); drawn = null; }
    }
}
