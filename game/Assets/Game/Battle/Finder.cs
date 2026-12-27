// What does a hand mean? Near things at the fingers first, then the things on its ray (DESIGN.md 4.2 and 5.2).
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.Battle
{
    internal struct Meant
    {
        public Item Item; public UnitView Unit; public BuildingView Building; public NodeState Node;
        public bool OnGround; public V2 Point; public bool AtFingers;
        public bool Nothing => Item == null && Unit == null && Building == null && Node == null && !OnGround;
        public bool Enemy => Unit != null && Unit.Team == Team.Enemy || Building != null && Building.Team == Team.Enemy;
        public int Target => Unit != null ? Unit.Id : Building != null ? Building.Id : Node != null ? Node.Id : 0;
    }

    internal sealed class Finder
    {
        public const float SnapFingers = 0.06f, SnapAngle = 3f, FingersOverGround = 0.12f;      // real m, degrees, real m
        const float Farthest = 420;

        readonly Field field;
        public Finder(Field field) { this.field = field; }

        static float Angle(Ray ray, Vector3 p) => Vector3.Angle(ray.direction, p - ray.origin);

        /// The hand of a mouse or a script has no real place, so only its ray counts.
        internal static bool HasPlace(IHand hand) => hand.Source == HandSourceKind.TrackedHand || hand.Source == HandSourceKind.Controller;

        public Item FindItem(IHand hand)
        {
            Item best = null; float most = float.MaxValue;
            Ray ray = hand.Aim;
            List<Item> items = field.Items;
            for (int i = 0; i < items.Count; i++)
            {
                Item it = items[i];
                if (!it.Active) continue;
                float near = Vector3.Distance(hand.PinchPoint, it.At);
                if (near < it.Radius * 1.3f) near *= 0.01f;             // touched: wins against everything on the ray
                else
                {
                    float along = Vector3.Dot(it.At - ray.origin, ray.direction);
                    if (along <= 0) continue;
                    float off = Vector3.Distance(ray.GetPoint(along), it.At);
                    if (off > it.Radius) continue;
                    near = 1 + off;
                }
                if (near < most) { most = near; best = it; }
            }
            return best;
        }

        /// The nearest unit at the fingers, or null.
        UnitView AtFingers(IHand hand, bool own)
        {
            UnitView best = null; float most = SnapFingers * field.Scale;
            IReadOnlyList<UnitView> all = field.Units.All;
            for (int i = 0; i < all.Count; i++)
            {
                UnitView v = all[i];
                if (!v.There || (v.Team == Team.Player) != own) continue;
                Vector3 p = hand.PinchPoint;
                Vector3 on = v.Shown; on.y = Mathf.Clamp(p.y, v.Shown.y, v.Top.y);
                float d = Vector3.Distance(p, on);
                if (d < most) { most = d; best = v; }
            }
            return best;
        }

        UnitView OnRay(Ray ray, float farthest, bool own)
        {
            UnitView best = null; float most = 1;
            IReadOnlyList<UnitView> all = field.Units.All;
            for (int i = 0; i < all.Count; i++)
            {
                UnitView v = all[i];
                if (!v.There || (v.Team == Team.Player) != own) continue;
                Vector3 c = v.Centre;
                if ((c - ray.origin).magnitude > farthest) continue;
                // A big or near thing is hit on its whole body, not only at 3 degrees round its middle.
                float body = Mathf.Atan2(Facts.HeightOf(v.Kind) * 0.5f, (c - ray.origin).magnitude) * Mathf.Rad2Deg;
                float off = Angle(ray, c) / Mathf.Max(SnapAngle, body);
                if (off < most) { most = off; best = v; }
            }
            return best;
        }

        /// The nearest tree, bush or rock of the simulation that is not used up.
        public NodeState NodeNear(V2 p, float metres, ResourceKind only = ResourceKind.None)
        {
            NodeState best = null; float most = metres;
            IReadOnlyList<NodeState> nodes = field.Sim.Nodes;
            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i].Amount <= 0 || only != ResourceKind.None && nodes[i].Kind != only) continue;
                float d = (nodes[i].Pos - p).Length;
                if (d < most) { most = d; best = nodes[i]; }
            }
            return best;
        }

        NodeState NodeOnRay(Ray ray, float farthest)
        {
            NodeState best = null; float most = SnapAngle;
            IReadOnlyList<NodeState> nodes = field.Sim.Nodes;
            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i].Amount <= 0) continue;
                Vector3 c = field.S.World.ToWorld(nodes[i].Pos) + Vector3.up * (nodes[i].Kind == ResourceKind.Wood ? 2.5f : 0.7f);
                if ((c - ray.origin).magnitude > farthest) continue;
                float a = Angle(ray, c);
                if (a < most) { most = a; best = nodes[i]; }
            }
            return best;
        }

        /// The place on the ground that the hand means: right under the fingers when they are close to it, otherwise on the ray.
        public bool Spot(IHand hand, out V2 point, out bool atFingers)
        {
            Vector3 p = hand.PinchPoint;
            V2 below = field.S.World.ToSim(p);
            atFingers = HasPlace(hand) && p.y - field.S.World.ToWorld(below).y < FingersOverGround * field.Scale;
            if (atFingers) { point = below; return Inside(below); }
            bool hit = field.S.World.RayToGround(hand.Aim, out Vector3 at);
            point = field.S.World.ToSim(at);
            return hit && Inside(point) && (at - hand.Aim.origin).magnitude < Farthest;
        }

        static bool Inside(V2 p) => p.X >= 0 && p.Z >= 0 && p.X <= Rules.MapSize && p.Z <= Rules.MapSize;

        /// Everything at once, in the order: items of a menu, own unit, enemy, building, tree or gold, ground.
        /// carrying = the kind of a unit in this hand: then the question is where it would land, and own units do not count.
        public Meant Find(IHand hand, bool carrying = false)
        {
            var m = new Meant();
            if (!carrying && (m.Item = FindItem(hand)) != null) return m;
            bool sky = field.S.Rig.Level == ViewLevel.Sky;
            if (!carrying && !sky && HasPlace(hand) && (m.Unit = AtFingers(hand, true)) != null) { m.AtFingers = true; m.Point = field.S.World.ToSim(m.Unit.Shown); return m; }

            m.OnGround = Spot(hand, out m.Point, out m.AtFingers);
            Ray ray = hand.Aim;
            float ground = m.OnGround && !m.AtFingers ? (field.S.World.ToWorld(m.Point) - ray.origin).magnitude + 3 : Farthest;
            if (m.AtFingers)
            {
                m.Unit = AtFingers(hand, false);
                if (m.Unit == null) m.Building = field.Buildings.At(m.Point);
                if (m.Unit == null && m.Building == null) m.Node = NodeNear(m.Point, Mathf.Max(2.2f, SnapFingers * field.Scale));
                return m;
            }
            if (!carrying && !sky) m.Unit = OnRay(ray, ground, true);
            if (m.Unit == null) m.Unit = OnRay(ray, ground, false);
            BuildingView building = field.Buildings.Hit(ray, ground + 6, out float way);
            if (building != null && (m.Unit == null || way < (m.Unit.Centre - ray.origin).magnitude - building.Size)) { m.Building = building; m.Unit = null; }
            if (m.Unit == null && m.Building == null)
            {
                m.Node = m.OnGround ? NodeNear(m.Point, 1.6f) : null;
                if (m.Node == null) m.Node = NodeOnRay(ray, ground + 4);
            }
            return m;
        }

        /// Where a power works: under the palm as the eyes see it. The hand covers the place it means.
        public bool PowerSpot(IHand hand, out V2 point)
        {
            if (!HasPlace(hand)) return Spot(hand, out point, out _);
            Vector3 palm = hand.Palm.position;
            V2 below = field.S.World.ToSim(palm);
            if (palm.y - field.S.World.ToWorld(below).y < 0.2f * field.Scale) { point = below; return Inside(below); }
            Vector3 way = palm - field.Eyes;
            if (way.y < -0.05f * way.magnitude && field.S.World.RayToGround(new Ray(field.Eyes, way.normalized), out Vector3 at))
            {
                point = field.S.World.ToSim(at);
                if (Inside(point) && (at - field.Eyes).magnitude < Farthest) return true;
            }
            return Spot(hand, out point, out _);
        }
    }
}
