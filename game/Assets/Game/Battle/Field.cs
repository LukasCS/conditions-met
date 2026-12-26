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
        public IValleyMood Mood;                 // null when the world does not have it
        public ISim Sim;
        public Transform Root;                   // things in the valley, world metres
        public Transform AtRig;                  // things at the player, real metres
        public QuadBatch Marks, Air;             // on the ground, in the air
        public UnitViews Units; public BuildingViews Buildings; public Effects Effects;
        public readonly List<Item> Items = new List<Item>();
        public readonly List<int> Selected = new List<int>();
        public bool Ordered;                     // the selected group already has an order
        public float Clock;                      // real seconds since the start, for things that pulse
        public Vector3 WindNow;

        public Side LastSide = Side.Right;       // the hand that gave the last order: its refusals are shown there
        public Command LastCommand; public RefuseReason LastRefusal;
        public readonly HandNote[] Notes = new HandNote[2];

        public Side Main => S.Settings.LeftHanded ? Side.Left : Side.Right;
        public Side Off => S.Settings.LeftHanded ? Side.Right : Side.Left;
        public float Scale => S.Rig.Scale;
        public Vector3 Eyes => S.Rig.Head.position;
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

        public bool Affords(UnitKind kind) => Afford(Sim.CostOf(kind, ResourceKind.Food), Sim.CostOf(kind, ResourceKind.Wood), Sim.CostOf(kind, ResourceKind.Gold));
        public bool Affords(BuildingKind kind) => Afford(Sim.CostOf(kind, ResourceKind.Food), Sim.CostOf(kind, ResourceKind.Wood), Sim.CostOf(kind, ResourceKind.Gold));
        bool Afford(int food, int wood, int gold) => Sim.Player.Food >= food && Sim.Player.Wood >= wood && Sim.Player.Gold >= gold;

        public static string Price(int food, int wood, int gold)
        {
            string t = "";
            if (food > 0) t += food + " food";
            if (wood > 0) t += (t == "" ? "" : "  ") + wood + " wood";
            if (gold > 0) t += (t == "" ? "" : "  ") + gold + " gold";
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
        }
    }
}
