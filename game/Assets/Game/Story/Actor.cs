using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.Story
{
    /// A person of the valley who plays a part in the story. Not part of any battle: the simulation does not know him.
    internal sealed class Actor
    {
        public readonly GameObject Go;
        public readonly UnitKind Kind;
        public Team Team;
        public Vector2 At;                  // x = east, y = north, world metres
        public float Yaw, Lift;             // Lift = metres above the ground
        public Activity Do = Activity.Idle;
        public float Phase, Speed = 2.6f, Pace = 1;     // Pace 0.65 = under the Chrono Veil
        public float Flash;
        public bool Holds;                  // keeps the phase as it is
        readonly Services s;
        readonly List<Vector2> way = new List<Vector2>();
        float turnTo;

        public Actor(Services services, Transform parent, UnitKind kind, Team team, Vector2 at, float yaw, string id = null)
        {
            s = services; Kind = kind; Team = team; At = at; Yaw = turnTo = yaw;
            Go = s.Art.Create(id ?? ArtIds.Unit(kind), parent);
            Phase = Mathf.Repeat(at.x * 0.37f + at.y * 0.73f, 1);
            Show();
        }

        public bool Walking => way.Count > 0;
        public Vector3 World => Go.transform.position;

        public void Walk(IEnumerable<Vector2> points) { way.Clear(); way.AddRange(points); Holds = false; }
        public void Stop() => way.Clear();
        public void Turn(float yaw) => turnTo = yaw;
        public void LookAt(Vector3 world) => turnTo = Look.YawOf(world - Go.transform.position);

        float RoundSeconds
        {
            get
            {
                switch (Do)
                {
                    case Activity.Gather: case Activity.Build: return 1.2f;
                    case Activity.Attack: return 1.1f;
                    case Activity.Held: return 1f;
                    case Activity.Stunned: return 1.5f;
                    case Activity.Dying: return 0.9f;
                    default: return 2f;
                }
            }
        }

        public void Tick(float deltaTime)
        {
            float dt = deltaTime * Pace;
            Flash = Mathf.MoveTowards(Flash, 0, deltaTime * 4);
            if (way.Count > 0)
            {
                Vector2 d = way[0] - At;
                float step = Speed * dt;
                if (d.magnitude <= step) { At = way[0]; way.RemoveAt(0); if (way.Count == 0) { Do = Activity.Idle; Phase = 0; } }
                else
                {
                    At += d.normalized * step;
                    turnTo = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
                    if (Do != Activity.Carry) Do = Activity.Walk;
                    Phase = Mathf.Repeat(Phase + step / (Kind == UnitKind.Troll ? 4 : Kind == UnitKind.Skrit ? 1.1f : 1.5f), 1);
                }
            }
            else if (!Holds)
            {
                Phase += dt / RoundSeconds;
                Phase = Do == Activity.Dying ? Mathf.Min(1, Phase) : Mathf.Repeat(Phase, 1);
            }
            Yaw = Mathf.MoveTowardsAngle(Yaw, turnTo, 420 * dt);
            Show();
        }

        public void Show()
        {
            Vector3 p = s.World.ToWorld(new V2(At.x, At.y));
            p.y += Lift;
            Go.transform.SetPositionAndRotation(p, Quaternion.Euler(0, Yaw, 0));
            s.Art.SetUnitAnimation(Go, Do, Phase, Team, Flash);
        }

        public void Kill() => Look.Kill(Go);
    }
}
