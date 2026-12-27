// What all parts of the battle share: the services, the simulation, the two moving meshes, and the one way to give an order.
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.Battle
{
    /// A thing that can be taken with the fingers and is not in the simulation: a building on the palm, a figure above a barracks.
    internal sealed class Item
    {
        public Vector3 At; public float Radius; public bool Active, Hovered;
        public Side HoverSide;
        public System.Action<Side> Pinched;
    }

    internal sealed class Field
    {
        public Services S;
        public IHandGestures Gestures;           // null when the hands do not have them
        public IPeopleHands People;              // null when the hands do not have them
        public IValleyMood Mood;                 // null when the world does not have it
        public IArtMotion Motion;                // null when the models can not do it
        public ISim Sim;
        public Transform Root;                   // things in the valley, world metres
        public Transform AtRig;                  // things at the player, real metres
        public QuadBatch Marks, Air;             // on the ground, in the air
        public UnitViews Units; public BuildingViews Buildings; public Effects Effects;
        public readonly List<Item> Items = new List<Item>();
        public readonly List<int> Selected = new List<int>();
        public bool Ordered;                     // the selected group already has an order
        public bool Halted;                      // the menu is open: the war stands still
        public float Clock;                      // real seconds since the start, for things that pulse
        public Vector3 WindNow;

        public Side LastSide = Side.Right;       // the hand that gave the last order: its refusals are shown there
        public Command LastCommand; public RefuseReason LastRefusal;
        public readonly HandNote[] Notes = new HandNote[2];

        public Side Main => S.Settings.LeftHanded ? Side.Left : Side.Right;
        public Side Off => S.Settings.LeftHanded ? Side.Right : Side.Left;
        public float Scale => S.Rig.Scale;
        public Vector3 Eyes => S.Rig.Head.position;
        public Race Race => Sim.Setup.Race;
        public IHand Hand(Side side) => side == Side.Left ? S.Hands.Left : S.Hands.Right;

        /// The only way in which the battle changes the war.
        public void Order(Command command, Side side) { LastSide = side; LastCommand = command; Sim.Enqueue(command); }

        /// Two or three words at the hand.
        public void Tell(Side side, string text, Color32 color, float seconds = 1.6f) => Notes[(int)side].Show(text, color, seconds);

        public void Refuse(Side side, string text)
        {
            Tell(side, text, Paint.Warm);
            S.Audio.Play("ui.refuse", Hand(side).Palm.position);
            Hand(side).Pulse(0.6f, 0.12f);
        }

        public NodeState Node(int id)
        {
            if (id == 0) return null;
            IReadOnlyList<NodeState> nodes = Sim.Nodes;
            for (int i = 0; i < nodes.Count; i++) if (nodes[i].Id == id) return nodes[i];
            return null;
        }

        public ResourceKind KindOfNode(int id) { NodeState n = Node(id); return n == null ? ResourceKind.Food : n.Kind; }

        public bool Affords(UnitKind kind) => Lacks(kind) == RefuseReason.None;
        public bool Affords(BuildingKind kind) => Lacks(kind) == RefuseReason.None;
        public RefuseReason Lacks(UnitKind kind) => Lacks(Sim.CostOf(kind, ResourceKind.Food), Sim.CostOf(kind, ResourceKind.Wood), Sim.CostOf(kind, ResourceKind.Gold), Sim.CostOf(kind, ResourceKind.Stone));
        /// What is missing for it, in the order in which the simulation asks. None = it can be paid.
        public RefuseReason Lacks(BuildingKind kind) => Lacks(Sim.CostOf(kind, ResourceKind.Food), Sim.CostOf(kind, ResourceKind.Wood), Sim.CostOf(kind, ResourceKind.Gold), Sim.CostOf(kind, ResourceKind.Stone));
        RefuseReason Lacks(int food, int wood, int gold, int stone) => Sim.Player.Food < food ? RefuseReason.NotEnoughFood : Sim.Player.Wood < wood ? RefuseReason.NotEnoughWood
            : Sim.Player.Gold < gold ? RefuseReason.NotEnoughGold : Sim.Player.Stone < stone ? RefuseReason.NotEnoughStone : RefuseReason.None;

        public string Price(UnitKind k) => Price(Sim.CostOf(k, ResourceKind.Food), Sim.CostOf(k, ResourceKind.Wood), Sim.CostOf(k, ResourceKind.Gold), Sim.CostOf(k, ResourceKind.Stone));
        public string Price(BuildingKind k) => Price(Sim.CostOf(k, ResourceKind.Food), Sim.CostOf(k, ResourceKind.Wood), Sim.CostOf(k, ResourceKind.Gold), Sim.CostOf(k, ResourceKind.Stone));
        public static string Price(int food, int wood, int gold, int stone = 0)
        {
            string t = "";
            if (food > 0) t += food + " food";
            if (wood > 0) t += (t == "" ? "" : "  ") + wood + " wood";
            if (gold > 0) t += (t == "" ? "" : "  ") + gold + " gold";
            if (stone > 0) t += (t == "" ? "" : "  ") + stone + " stone";
            return t;
        }
    }

    /// The short text at a hand.
    internal sealed class HandNote
    {
        readonly Field field; readonly Side side; readonly Label label;
        float left, full;

        public HandNote(Field field, Side side) { this.field = field; this.side = side; label = new Label(field.AtRig, 0.0125f, Paint.Warm); label.Show(false); }
        public string Text => left > 0 ? label.Text : "";

        public void Show(string text, Color32 color, float seconds) { label.Set(text); label.Tint(color); label.Show(true); left = full = seconds; }

        public void Draw(float dt)
        {
            if (left <= 0) return;
            left -= dt;
            if (left <= 0) { label.Show(false); return; }
            float rise = (1 - left / full) * 0.02f;
            label.T.position = field.Hand(side).Palm.position + Vector3.up * ((0.075f + rise) * field.Scale);
            label.Face(field.Eyes);
            label.Fade(Mathf.Min(1, left * 3));
            label.Plate(field.Air, 0.55f * Mathf.Min(1, left * 3));
        }
    }
}
