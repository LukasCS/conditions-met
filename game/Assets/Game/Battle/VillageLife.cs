// Things that exist because they live there (DESIGN.md 4.1, rule 6): children who run to the giant and look up, and sheep that can be lifted.
// They are pictures only. The simulation does not know them, so they never change the war.
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.Battle
{
    internal sealed class VillageLife
    {
        sealed class Being
        {
            public GameObject Go; public V2 At, Goal; public float Wait, Facing, Phase, Fly = 1, Hang; public bool Child, Held; public Side By; public Vector3 From, Shown; public Item Item;
        }

        readonly Field field; readonly List<Being> all = new List<Being>();
        uint seed = 88172645;

        public VillageLife(Field field) { this.field = field; }
        float Rnd() { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return (seed & 0xFFFF) / 65536f; }

        public void Make(V2 village)
        {
            if (field.Race != Race.Hearthfolk) return;          // the other peoples have no sheep, and their children stay at home
            for (int i = 0; i < 3; i++) Add(true, new V2(village.X + 9 + i * 1.6f, village.Z - 7 + i));
            for (int i = 0; i < 6; i++) Add(false, new V2(village.X - 14 - i % 3 * 3.1f, village.Z + 3 + i / 3 * 4f + i % 2));
        }

        void Add(bool child, V2 at)
        {
            if (!Free(at)) return;
            var b = new Being { Child = child, At = at, Goal = at, Wait = Rnd() * 4, Facing = Rnd() * 360, Phase = Rnd() };
            b.Go = field.S.Art.Create(child ? "unit.child" : "nature.sheep", field.Root);
            if (!child)
            {
                b.Item = new Item { Radius = 1.3f };
                b.Item.Pinched = side => { if (b.Held) return; b.Held = true; b.By = side; b.Hang = 0; b.From = b.Shown; field.S.Audio.Play("unit.lift", b.Shown, 0.6f); };
                field.Items.Add(b.Item);
            }
            all.Add(b);
        }

        bool Free(V2 p) => p.X > 4 && p.Z > 4 && field.Sim.Map.Walkable(p) && field.Buildings.At(p, 0.6f) == null;

        /// The hand that holds a sheep must not do other things.
        public bool Holds(Side side) { foreach (Being b in all) if (b.Held && b.By == side) return true; return false; }

        public void Tick(float dt)
        {
            bool sky = field.S.Rig.Level == ViewLevel.Sky;
            BuildingView hall = field.Buildings.FindRole(BuildingRole.Hall, Team.Player);
            bool danger = false;
            if (hall != null) foreach (UnitView v in field.Units.All) if (v.Team == Team.Enemy && v.Alive && (field.S.World.ToSim(v.Now) - hall.Pos).Length < 45) { danger = true; break; }
            foreach (Being b in all)
            {
                bool show = !sky && !(danger && b.Child);          // the children are inside while raiders are near
                if (b.Go.activeSelf != show) b.Go.SetActive(show);
                if (b.Item != null) { b.Item.Active = show && !b.Held; b.Item.Radius = Mathf.Max(1.2f, 0.035f * field.Scale); b.Item.At = b.Shown + Vector3.up * 0.6f; }
                if (!show) continue;
                Live(b, dt);
            }
        }

        void Live(Being b, float dt)
        {
            Activity activity = Activity.Idle;
            if (b.Held)
            {
                IHand hand = field.Hand(b.By);
                b.Hang += dt;
                Vector3 hang = hand.PinchPoint - Vector3.up * 1.1f;
                b.Shown = Vector3.Lerp(b.From, hang, Mathf.SmoothStep(0, 1, b.Hang / 0.2f));
                Set(b, Activity.Held, Mathf.Repeat(b.Hang, 1), Quaternion.Euler(Mathf.Sin(b.Hang * 6) * 8, b.Facing, Mathf.Sin(b.Hang * 9) * 10));
                if (hand.PinchHeld && hand.Tracked) return;
                b.Held = false; b.Fly = 0; b.From = b.Shown;
                V2 p = field.S.World.ToSim(b.Shown);
                if (field.S.World.RayToGround(hand.Aim, out Vector3 at) && (hand.Source == HandSourceKind.Mouse || hand.Source == HandSourceKind.Script || b.Shown.y - field.S.World.ToWorld(p).y > 5)) p = field.S.World.ToSim(at);
                if (Free(p)) b.At = p;
                b.Goal = b.At; b.Wait = 2;
                field.S.Audio.Play("ui.drop", field.S.World.ToWorld(b.At), 0.6f);
                return;
            }
            b.Wait -= dt;
            V2 d = b.Goal - b.At; float left = d.Length;
            if (left > 0.15f)
            {
                float speed = b.Child ? 2.6f : 0.7f;
                b.At += d * Mathf.Min(1, speed * dt / left);
                b.Facing = Mathf.MoveTowardsAngle(b.Facing, Mathf.Atan2(d.X, d.Z) * Mathf.Rad2Deg, dt * 260);
                b.Phase = Mathf.Repeat(b.Phase + speed * dt / (b.Child ? 1.1f : 1.0f), 1);
                activity = Activity.Walk;
            }
            else
            {
                b.Phase = Mathf.Repeat(b.Phase + dt * 0.5f, 1);
                if (b.Child)       // they stop and look up at the hero
                {
                    Vector3 up = field.Eyes - b.Shown;
                    b.Facing = Mathf.MoveTowardsAngle(b.Facing, Mathf.Atan2(up.x, up.z) * Mathf.Rad2Deg, dt * 200);
                }
                if (b.Wait <= 0)
                {
                    float reach = b.Child ? 9 : 4;
                    var goal = new V2(b.At.X + (Rnd() - 0.5f) * 2 * reach, b.At.Z + (Rnd() - 0.5f) * 2 * reach);
                    if (Free(goal) && Free((goal + b.At) * 0.5f)) b.Goal = goal;
                    b.Wait = b.Child ? 2 + Rnd() * 5 : 4 + Rnd() * 9;
                }
            }
            Vector3 ground = field.S.World.ToWorld(b.At);
            if (b.Fly < 1) { b.Fly = Mathf.Min(1, b.Fly + dt * 3.4f); ground = Vector3.Lerp(b.From, ground, b.Fly * b.Fly); activity = Activity.Held; }
            b.Shown = ground;
            Set(b, activity, b.Phase, Quaternion.Euler(0, b.Facing, 0));
        }

        void Set(Being b, Activity activity, float phase, Quaternion turn)
        {
            b.Go.transform.SetPositionAndRotation(b.Shown, turn);
            field.S.Art.SetUnitAnimation(b.Go, activity, phase, Team.Player, 0);
        }
    }
}
