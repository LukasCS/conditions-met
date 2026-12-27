// Things of the palm that are not one building: a wall, a tunnel, seeds. And a building that shall walk to a place.
// Put it down for the first point, then each pinch sets the next one. With controllers the trigger, with real fingers a pinch.
// It ends with a pinch on the last point, with the palm, with a fist, or after a while without use.
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.Battle
{
    internal sealed class LandTool
    {
        internal enum What { None, Wall, Tunnel, Seeds, Lead }
        const float Unused = 14, Same = 1.6f;     // s, m
        public const float SeedEvery = 3.5f;      // m between two trees

        readonly Field field; readonly Finder finder;
        readonly Label text;
        What what; Side side; BuildingKind wall; int building;
        bool first, pinched; V2 from, at, lastSeed; bool sown; float idle;

        public LandTool(Field field, Finder finder)
        {
            this.field = field; this.finder = finder;
            text = new Label(field.Root, 1, Paint.White); text.Show(false);
        }

        public What Now => what;
        public Side? Hand => what == What.None ? (Side?)null : side;
        public int Done;                          // for tests: how often something was ordered
        /// The hand means a thing of a menu now, not the land.
        public bool Yields { get; private set; }
        /// The first point is set and the next pinch orders something.
        public bool HasStart => what != What.None && !first;

        /// The hand that takes it still pinches: the first point is where it opens.
        public void Begin(What tool, Side by, BuildingKind wallKind = default)
        {
            what = tool; side = by; wall = wallKind; first = true; pinched = true; sown = false; idle = 0; building = 0;
            field.Hand(by).Pulse(0.6f, 0.06f);
        }

        /// The building waits for a place to walk to.
        public void Lead(BuildingView v, Side by)
        {
            what = What.Lead; side = by; building = v.Id; from = v.Pos; first = false; pinched = field.Hand(by).PinchHeld; idle = 0;
            field.Tell(by, "Where to?", Paint.Leaf);
        }

        public void Cancel() { what = What.None; Yields = false; text.Show(false); }

        public void Tick(float dt)
        {
            if (what == What.None) return;
            IHand hand = field.Hand(side);
            idle = hand.PinchHeld ? 0 : idle + dt;
            if (!hand.Tracked) { pinched = false; if (idle > 1) Cancel(); return; }
            if (idle > Unused) { Cancel(); return; }

            Yields = !(first && pinched) && finder.FindItem(hand) != null;
            if (Yields) { text.Show(false); pinched = false; return; }

            bool there = finder.Spot(hand, out V2 p, out _);
            string words = ""; Color32 color = Paint.Gold; bool good = there;
            if (there)
            {
                at = p;
                if (what == What.Wall) at = Rules.Snap(wall, p);
                Show(ref words, ref color, ref good);
            }
            text.Show(there && words != "");
            if (text.Visible)
            {
                Vector3 over = field.S.World.ToWorld(at) + Vector3.up * 3.5f;
                text.Set(words); text.Tint(color); text.T.position = over; text.SetHeight(Label.Size(over, field.Eyes, 0.95f)); text.Face(field.Eyes); text.Plate(field.Air);
            }

            if (what == What.Seeds && there && hand.PinchHeld && sown && (at - lastSeed).Length >= SeedEvery) Plant(false);      // a row, while the fingers stay closed
            if (hand.PinchDown) pinched = true;
            if (!hand.PinchUp) { if (!hand.PinchHeld) pinched = false; return; }
            if (!pinched) return;
            pinched = false;
            if (there) Point(good); else if (first) Cancel();
        }

        /// Over the open palm of the other hand it is put back.
        bool OverPalm()
        {
            IHand hand = field.Hand(side), other = field.Hand(side == Side.Left ? Side.Right : Side.Left);
            return Finder.HasPlace(hand) && Finder.HasPlace(other) && other.Tracked && Vector3.Distance(other.Palm.position, hand.PinchPoint) < 0.12f * field.Scale;
        }

        void Point(bool good)
        {
            if (OverPalm()) { if (first) Cancel(); return; }
            switch (what)
            {
                case What.Seeds: Plant(true); return;
                case What.Lead:
                    field.Order(new Command { Type = CommandType.MoveBuilding, Target = building, Point = at }, side);
                    field.S.Audio.Play("unit.job", field.S.World.ToWorld(at));
                    Done++; Cancel();
                    return;
            }
            if (first) { first = false; from = at; Knock(); return; }
            if ((at - from).Length < Same) { Cancel(); field.S.Audio.Play("ui.drop", field.S.World.ToWorld(at), 0.5f); return; }
            if (what == What.Wall)
            {
                field.Order(new Command { Type = CommandType.BuildWall, Building = wall, Path = new[] { from, at }, Units = field.Units.BuildersFor(at) }, side);
                field.S.Audio.Play("wall.build", field.S.World.ToWorld(at));
                from = at; Done++;
            }
            else
            {
                if (!good) { field.Refuse(side, (at - from).Length < Rules.TunnelMin ? "Too short" : (at - from).Length > Rules.TunnelMax ? "Too long" : "No place here"); return; }
                field.Order(new Command { Type = CommandType.DigTunnel, Path = new[] { from, at }, Point = from, Direction = at }, side);
                Done++; Cancel();
            }
            Knock();
        }

        void Knock() { field.S.Audio.Play("ui.drop", field.S.World.ToWorld(at)); field.Hand(side).Pulse(0.5f, 0.06f); }

        void Plant(bool words)
        {
            if (!Seed.Free(field, at)) { if (words) field.Refuse(side, "No place here"); return; }
            field.Order(new Command { Type = CommandType.PlantTree, Point = at }, side);
            lastSeed = at; sown = true; Done++;
        }

        void Show(ref string words, ref Color32 color, ref bool good)
        {
            float pulse = 0.7f + 0.25f * Mathf.Sin(field.Clock * 6);
            switch (what)
            {
                case What.Seeds:
                    good = Seed.Free(field, at) && field.Sim.Player.Wood >= Rules.SeedWood;
                    color = good ? Paint.Leaf : Paint.Red;
                    words = Rules.SeedWood + " wood";
                    field.Marks.OnGround(at, 1.6f, color.With(pulse), Mark.Ring, 1, 0.8f, 0.5f);
                    field.Marks.OnGround(at, 0.6f, color.With(0.8f), Mark.Spot, 0, 0, 0.7f);
                    return;
                case What.Lead:
                    good = true; color = Paint.Leaf;
                    BuildingView b = field.Buildings.Find(building);
                    if (b == null) { Cancel(); return; }
                    field.Marks.LineOnGround(b.Pos, at, 0.45f, -field.Clock * 3, color.With(0.8f), 0.4f);
                    field.Marks.OnGround(at, b.Size * 0.6f, color.With(pulse), Mark.Ring, 1, 0.9f, 0.5f);
                    words = "Here";
                    return;
            }
            if (first) { field.Marks.OnGround(at, 1.5f, color.With(pulse), Mark.Ring, 1, 0.75f, 0.5f); words = what == What.Wall ? "Wall from here" : "Tunnel from here"; return; }
            float length = (at - from).Length;
            if (what == What.Wall)
            {
                int pieces = Mathf.Max(1, Mathf.RoundToInt(length / Facts.SizeOf(wall)));
                good = field.Lacks(wall) == RefuseReason.None;
                color = good ? Paint.Gold : Paint.Red;
                words = Field.Price(0, pieces * field.Sim.CostOf(wall, ResourceKind.Wood), 0, pieces * field.Sim.CostOf(wall, ResourceKind.Stone));
                float size = Facts.SizeOf(wall);
                for (int i = 0; i <= pieces; i++)
                {
                    V2 q = Rules.Snap(wall, from + (at - from) * (i / (float)pieces));
                    bool free = field.Sim.Map.CanPlace(wall, q, 0);
                    field.Marks.OnGround(q, size * 0.5f, (free ? color : Paint.Red).With(pulse * 0.8f), Mark.Solid, 0, 0, 0.4f);
                }
            }
            else Tunnel(field, from, at, length, out words, out color, out good);
        }

        /// The line of a tunnel before it is dug, with its price.
        internal static void Tunnel(Field field, V2 from, V2 to, float length, out string words, out Color32 color, out bool good)
        {
            int wood = Mathf.CeilToInt(length * Rules.TunnelWoodPerMetre);
            bool fits = length >= Rules.TunnelMin && length <= Rules.TunnelMax, dry = field.Sim.Map.Walkable(from) && field.Sim.Map.Walkable(to);
            good = fits && dry && field.Sim.Player.Wood >= wood;
            color = good ? Paint.Copper : Paint.Red;
            words = length < Rules.TunnelMin ? "Longer" : length > Rules.TunnelMax ? "Too long" : wood + " wood";
            field.Marks.LineOnGround(from, to, 0.7f, field.Clock * -2, color.With(0.9f), 0.5f);
            field.Marks.OnGround(from, 2.2f, color.With(0.9f), Mark.Ring, 1, 0.75f, 0.5f);
            field.Marks.OnGround(to, 2.2f, color.With(0.9f), Mark.Ring, 1, 0.75f, 0.5f);
        }
    }

    internal static class Seed
    {
        /// Grass where a tree has room: no water, no house, no other tree on the same spot.
        public static bool Free(Field field, V2 p)
        {
            if (!field.Sim.Map.Walkable(p) || field.Buildings.At(p, 0.5f) != null) return false;
            IReadOnlyList<NodeState> nodes = field.Sim.Nodes;
            for (int i = 0; i < nodes.Count; i++) if (nodes[i].Amount > 0 && (nodes[i].Pos - p).Length < 1.8f) return false;
            return true;
        }
    }
}
