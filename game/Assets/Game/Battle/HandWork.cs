// What one hand does with the valley: point, lift, drop, sweep over soldiers, draw a way. Each result is a Command.
// CM.Player keeps a lost hand for 0.35 s before it says so, therefore the battle itself waits only a moment more.
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.Battle
{
    internal sealed class HandWork
    {
        internal enum Doing { Nothing, Holding, Drawing, Sweeping, Busy, Leading }

        public const float LostSeconds = 0.05f, PointEvery = 2f, SweepRadius = 0.1f, TwoHands = 0.35f;     // real s, world m, real m, real s
        const float ClosedWay = 5f, ShortWay = 3f;

        readonly Field field; readonly Finder finder; readonly Side side;
        readonly List<V2> way = new List<V2>(Rules.MaxPath);
        readonly Label dropText;
        Meant hover;
        UnitView held; V2 liftedAt; float holdAge, lost, pathAge, lastPinch = -10; bool refusedNow;
        V2 wayEnd; bool wayValid;
        string lastDrop = "";

        public Doing State { get; private set; }
        public UnitView Held => held;
        public V2 LiftedAt => liftedAt;
        /// Asked while somebody hangs at the hand: true = he was thrown (Gorrak).
        public System.Func<Side, UnitView, V2, bool> Throws;
        public Passages Passages;
        public IReadOnlyList<V2> Way => way;
        public HandWork Other;
        /// Set by the building palm and the panels while they use this hand.
        public bool TakenByMenu;
        /// The finger of this hand draws a tunnel. A quick push may still become wind.
        public bool Digs;
        /// While healing is chosen a flat palm heals and does not select.
        public bool NoSweep;
        // For the tutorial: what was done, counted.
        public int Lifts, DropsOnWood, Sweeps, Ways;
        public string LastJob = "";

        public HandWork(Field field, Finder finder, Side side)
        {
            this.field = field; this.finder = finder; this.side = side;
            dropText = new Label(field.Root, 1, Paint.White); dropText.Show(false);
        }

        IHand Hand => field.Hand(side);
        bool Sweep => !NoSweep && field.Gestures != null && field.Gestures.SweepHeld(side);
        public float PinchedAt => lastPinch;

        // ---- pointing ----

        void SetHover(in Meant m)
        {
            bool same = m.Item == hover.Item && m.Unit == hover.Unit && m.Building == hover.Building && m.Node == hover.Node;
            if (!same)
            {
                if (hover.Unit != null && Other.hover.Unit != hover.Unit) field.Units.SetHover(hover.Unit, false);
                if (hover.Building != null && Other.hover.Building != hover.Building) field.Buildings.SetHover(hover.Building, false);
                if (hover.Item != null) hover.Item.Hovered = Other.hover.Item == hover.Item;
                if (m.Item != null) { m.Item.Hovered = true; m.Item.HoverSide = side; }
                else if (m.Unit != null) field.Units.SetHover(m.Unit, true);
                else if (m.Building != null && (m.Building.Team == Team.Player || State == Doing.Holding || field.Selected.Count > 0)) field.Buildings.SetHover(m.Building, true);
                if (m.Item != null || m.Unit != null || m.Building != null && m.Building.Hovered)
                {
                    field.S.Audio.Play("ui.hover", Hand.PinchPoint, 0.35f);
                    Hand.Pulse(0.15f, 0.02f);
                }
            }
            hover = m;
        }

        // ---- every frame ----

        public void Tick(float dt)
        {
            IHand hand = Hand;
            if (!hand.Tracked)
            {
                lost += dt;
                if (lost > LostSeconds) PutBack();
                SetHover(default);
                dropText.Show(false);
                return;
            }
            lost = 0;
            if (hand.PinchDown) lastPinch = field.Clock;

            if (TakenByMenu) { if (State == Doing.Nothing) SetHover(default); return; }
            switch (State)
            {
                case Doing.Holding: TickHolding(hand, dt); return;
                case Doing.Drawing: TickDrawing(hand, dt); return;
                case Doing.Sweeping: TickSweeping(hand); return;
                case Doing.Leading: TickLeading(hand); return;
            }

            if (Sweep) { Begin(Doing.Sweeping); SetHover(default); TickSweeping(hand); return; }
            Meant m = finder.Find(hand);
            SetHover(m);
            if (hand.PinchDown) Pinch(hand, m);
        }

        void Begin(Doing what) { State = what; }

        void Pinch(IHand hand, in Meant m)
        {
            if (m.Item != null)
            {
                field.S.Audio.Play("ui.pick", hand.PinchPoint, 0.6f);
                hand.Pulse(0.4f, 0.05f);
                m.Item.Pinched?.Invoke(side);
                return;
            }
            if (m.Unit != null && m.Unit.Team == Team.Player) { Lift(hand, m.Unit); return; }
            if (m.Building != null && m.Building.Team == Team.Player && !m.Building.Falling)
            {
                field.S.Audio.Play("ui.pick", hand.PinchPoint, 0.6f);
                if (m.Building.Role == BuildingRole.Gate && m.Building.Finished) field.Order(new Command { Type = CommandType.ToggleGate, Target = m.Building.Id }, side);
                else if (m.Building.Finished && Facts.Walks(m.Building.Kind)) { led = m.Building; State = Doing.Leading; }
                else OpenBuilding?.Invoke(m.Building, side);
                return;
            }
            if (field.Selected.Count > 0 && (m.OnGround || m.Enemy)) StartWay(m);
            else if (m.OnGround) CloseMenus?.Invoke();
        }

        public System.Action<BuildingView, Side> OpenBuilding;
        public System.Action CloseMenus;

        // ---- lifting and dropping ----

        void Lift(IHand hand, UnitView v)
        {
            held = v; holdAge = 0; refusedNow = false;
            liftedAt = field.S.World.ToSim(v.Now);
            field.Order(new Command { Type = CommandType.Lift, Units = new[] { v.Id } }, side);
            field.Units.Hold(v, side, hand.PinchPoint);
            field.S.Audio.Play("ui.pick", hand.PinchPoint);
            field.S.Audio.Play("unit.lift", v.Shown);
            hand.Pulse(0.7f, 0.08f);
            State = Doing.Holding;
            Lifts++;
            lastDrop = "";
        }

        /// The simulation said no to this lift or this unit fell.
        public void Refused(CommandType type, int unit) { if (type == CommandType.Lift && held != null && held.Id == unit) refusedNow = true; }

        void TickHolding(IHand hand, float dt)
        {
            holdAge += dt;
            bool gone = !held.Alive || refusedNow || holdAge > 0.3f && held.Activity != Activity.Held;
            if (gone) { field.Units.LetGo(held); End(); return; }
            field.Units.Hold(held, side, hand.PinchPoint);
            if (Throws != null && Throws(side, held, liftedAt)) { field.Units.LetGo(held, null, 0.7f); End(); return; }

            Meant m = finder.Find(hand, true);
            SetHover(m);
            Job(held, m, out V2 at, out int target, out string text, out Color32 color, out bool good, out PassageState way);
            bool some = !m.Nothing;
            if (some)
            {
                float size = m.Building != null ? m.Building.Size * 0.72f : m.Unit != null ? Facts.FootRing(m.Unit.Kind) * 1.3f : 1.5f;
                field.Marks.OnGround(at, size, color.With(0.95f), Mark.Ring, 1, 0.8f, 0.5f, 0.2f);
                field.Marks.OnGround(at, size * 0.8f, color.With(0.35f), Mark.Spot, 0, 0, 0.6f, 0.18f);
                if (!m.AtFingers) FallLine(hand.PinchPoint, field.S.World.ToWorld(at), color);
                if (text != lastDrop) { lastDrop = text; if (text != "") { field.S.Audio.Play("ui.hover", hand.PinchPoint, 0.4f); hand.Pulse(0.2f, 0.03f); } }
            }
            ShowDropText(some ? text : "", at, m, color);

            if (hand.PinchHeld) return;
            if (!hand.PinchUp) { PutBack(); return; }          // the hand was lost, nobody opened it
            // Open fingers: down it goes. Without a place under the hand it goes back to where it was.
            if (!some) { at = liftedAt; target = 0; way = null; }
            field.Order(new Command { Type = CommandType.Drop, Units = new[] { held.Id }, Point = at, Target = target }, side);
            if (way != null) field.Order(new Command { Type = CommandType.UsePassage, Units = new[] { held.Id }, Target = way.Id, Point = at }, side);
            field.Units.LetGo(held, target == 0 && m.Building == null ? field.S.World.ToWorld(at) : (Vector3?)null);
            field.S.Audio.Play("ui.drop", field.S.World.ToWorld(at));
            if (some && good && target != 0) { field.S.Audio.Play("unit.job", field.S.World.ToWorld(at)); if (m.Node != null && m.Node.Kind == ResourceKind.Wood) DropsOnWood++; }
            LastJob = text;
            hand.Pulse(0.4f, 0.06f);
            End();
        }

        /// What this unit would do here.
        void Job(UnitView unit, in Meant m, out V2 at, out int target, out string text, out Color32 color, out bool good, out PassageState way)
        {
            at = m.Point; target = 0; text = ""; color = Paint.Gold; good = true; way = null;
            bool villager = Facts.Worker(unit.Kind);
            if (m.Enemy)
            {
                target = m.Target; text = villager ? "Fight" : "Attack"; color = Paint.Red;
                at = m.Unit != null ? field.S.World.ToSim(m.Unit.Now) : m.Building.Pos;
                return;
            }
            if (m.Building != null)
            {
                BuildingView b = m.Building;
                at = b.Pos; target = b.Id;
                bool drop = Rules.Of(b.Kind).DropPoint;
                if (villager && !b.Finished) text = "Build";
                else if (villager && b.Hp < b.MaxHp - 0.5f) text = "Repair";
                else if (villager && b.Role == BuildingRole.Farm && Facts.RaceOf(b.Kind) != Race.Dorrim) text = b.Kind == BuildingKind.Farm ? "Farm" : Facts.NameOf(b.Kind);
                else if (villager && drop && unit.CarryAmount > 0) text = "Bring home";
                else { text = "Not here"; color = Paint.Grey; good = false; }
                return;
            }
            if (m.OnGround && (way = Passages?.At(m.Point)) != null)
            {
                if (way.Progress < 1) { way = null; text = "Not dug yet"; color = Paint.Grey; good = false; return; }
                Passages.Hovered = way.Id;
                at = (way.A - m.Point).Length < (way.B - m.Point).Length ? way.A : way.B; text = "Through"; color = Paint.Copper;
                return;
            }
            if (m.Node != null)
            {
                at = m.Node.Pos;
                if (villager)
                {
                    target = m.Node.Id; color = Paint.Of(m.Node.Kind);
                    text = Facts.NameOf(m.Node.Kind);
                }
                else if (m.OnGround) at = m.Point;
                return;
            }
            if (m.OnGround && field.Sim.Map.IsWater(m.Point)) { text = "Water"; color = Paint.Grey; good = false; }
        }

        void ShowDropText(string text, V2 at, in Meant m, Color32 color)
        {
            dropText.Show(text != "");
            if (text == "") return;
            dropText.Set(text); dropText.Tint(color);
            float up = m.Building != null ? m.Building.Height + 1.5f : m.Node != null && m.Node.Kind == ResourceKind.Wood ? 7 : 3.4f;
            dropText.T.position = field.S.World.ToWorld(at) + Vector3.up * up;
            dropText.SetHeight(Label.Size(dropText.T.position, field.Eyes, 0.95f)); dropText.Face(field.Eyes);
        }

        void FallLine(Vector3 from, Vector3 to, Color32 color)
        {
            Vector3 d = to - from, look = Vector3.Cross(d, from - field.Eyes).normalized * (0.0016f * field.Scale);
            field.Air.Plane((from + to) * 0.5f, look, d * 0.5f, color.With(0.5f), Mark.Solid, 0, 0, 0.7f);
        }

        void End()
        {
            State = Doing.Nothing; held = null; led = null; way.Clear();
            dropText.Show(false);
        }

        /// A lost hand, or the scene ends: a held unit goes back to its old place, a line is forgotten.
        public void PutBack()
        {
            if (State == Doing.Holding && held != null)
            {
                field.Order(new Command { Type = CommandType.Drop, Units = new[] { held.Id }, Point = liftedAt }, side);
                field.Units.LetGo(held);
            }
            End();
        }

        /// After a return the old things are gone: forget without an order.
        public void Forget() { if (held != null) held.Held = false; SetHover(default); End(); TakenByMenu = false; }

        // ---- sweeping over people ----

        float sweepEnd = -10;
        void TickSweeping(IHand hand)
        {
            if (!Sweep) { State = Doing.Nothing; sweepEnd = field.Clock; sweepOpen = false; return; }
            float radius = SweepRadius * field.Scale;
            if (!finder.PowerSpot(hand, out V2 at)) return;
            if (!sweepOpen)
            {
                // A new sweep begins a new group with the first unit it touches, unless it follows at once: then it adds.
                sweepOpen = true;
                fresh = Other.State != Doing.Sweeping && (field.Ordered || field.Clock - Mathf.Max(sweepEnd, Other.sweepEnd) > 1.5f);
            }
            field.Marks.OnGround(at, radius, Paint.Gold.With(0.8f), Mark.Area, 0.8f, 0.6f, 0.4f, 0.22f);
            IReadOnlyList<UnitView> all = field.Units.All;
            for (int i = 0; i < all.Count; i++)
            {
                UnitView v = all[i];
                if (v.Selected || !v.There || v.Team != Team.Player || Facts.Alone(v.Kind)) continue;
                if ((field.S.World.ToSim(v.Now) - at).Length > radius + 0.4f) continue;
                Add(v);
            }
        }
        bool sweepOpen, fresh;

        void Add(UnitView v)
        {
            if (fresh) { ClearSelection(false); fresh = false; }
            field.Ordered = false;
            bool soldier = Facts.Soldier(v.Kind), haveSoldiers = false;
            for (int i = 0; i < field.Selected.Count; i++) { UnitView o = field.Units.Find(field.Selected[i]); if (o != null && Facts.Soldier(o.Kind)) haveSoldiers = true; }
            if (!soldier && haveSoldiers) return;                      // soldiers and villagers are never in one group
            if (soldier && !haveSoldiers) ClearSelection(false);
            v.Selected = true; field.Selected.Add(v.Id);
            Sweeps++;
            field.S.Audio.Play(field.Selected.Count == 1 ? SoundIds.Hello(Facts.RaceOf(v.Kind)) : "ui.hover", v.Shown, 0.7f);
            Hand.Pulse(0.25f, 0.03f);
        }

        public void ClearSelection(bool sound)
        {
            if (sound && field.Selected.Count > 0) field.S.Audio.Play("ui.drop", Hand.PinchPoint, 0.4f);
            for (int i = 0; i < field.Selected.Count; i++) { UnitView v = field.Units.Find(field.Selected[i]); if (v != null) v.Selected = false; }
            field.Selected.Clear();
        }

        // ---- drawing a way ----

        void StartWay(in Meant m)
        {
            way.Clear();
            State = Doing.Drawing; pathAge = 0;
            V2 first = m.Unit != null ? field.S.World.ToSim(m.Unit.Now) : m.Building != null ? m.Building.Pos : m.Point;
            way.Add(first); wayEnd = first; wayValid = true;
            field.S.Audio.Play("ui.path", Hand.PinchPoint, 0.6f);
            Hand.Pulse(0.3f, 0.04f);
        }

        void TickDrawing(IHand hand, float dt)
        {
            pathAge += dt;
            // Both hands pinch the land at the same time: that pulls the land, it is no way.
            bool pull = field.Hand(Other.side).PinchHeld && (Other.State == Doing.Nothing || Other.State == Doing.Drawing) && Mathf.Abs(Other.lastPinch - lastPinch) < TwoHands;
            if (pull || Sweep) { End(); return; }

            Meant m = finder.Find(hand, true);
            SetHover(m);
            if (m.Enemy) { wayEnd = m.Unit != null ? field.S.World.ToSim(m.Unit.Now) : m.Building.Pos; wayValid = true; }
            else if (m.OnGround) { wayEnd = m.Point; wayValid = true; }
            float step = PointEvery;
            V2 last = way[way.Count - 1];
            if (wayValid && way.Count < Rules.MaxPath - 1 && (wayEnd - last).Length >= step)
            {
                // A fast hand jumps over several metres in one frame: the points between are filled in.
                V2 d = wayEnd - last; float length = d.Length;
                int n = Mathf.Min((int)(length / step), Rules.MaxPath - 1 - way.Count);
                for (int i = 1; i <= n; i++) way.Add(last + d * (i * step / length));
                if (way.Count >= Rules.MaxPath - 1) Thin();
                field.S.Audio.Play("ui.path", hand.PinchPoint, 0.25f);
            }
            float total = Length();
            PassageState mouth = m.Enemy || !m.OnGround ? null : Passages?.At(m.Point);
            if (mouth != null && mouth.Progress < 1) mouth = null;
            BuildingView door = mouth == null && !m.Enemy && field.Race == Race.Dorrim && m.Building != null && m.Building.Finished && total > ShortWay ? m.Building : null;
            if (mouth != null) Passages.Hovered = mouth.Id;
            bool loop = !m.Enemy && total > 16 && (wayEnd - way[0]).Length < ClosedWay;
            DrawWay(m.Enemy ? Paint.Red : mouth != null || door != null ? Paint.Copper : loop ? Paint.Heal : Paint.Gold, loop);

            if (hand.PinchHeld) return;
            if (!hand.PinchUp) { End(); return; }
            if (mouth != null || door != null) Through(mouth != null ? mouth.Id : door.Id); else Send(m, total, loop);
            End();
        }

        /// Into the tunnel, or to a building of the Dorrim: all of them are joined below.
        void Through(int target)
        {
            if (field.Selected.Count == 0) return;
            field.Order(new Command { Type = CommandType.UsePassage, Units = field.Selected.ToArray(), Target = target, Point = wayEnd }, side);
            field.Ordered = true; Ways++;
            field.S.Audio.Play("unit.job", field.S.World.ToWorld(wayEnd));
            field.Effects.Fade(wayEnd, 1.6f, 0.7f, Paint.Copper.With(0.95f), Mark.Ring, 3, 0.5f);
            Hand.Pulse(0.5f, 0.08f);
        }

        // ---- a building that can walk is shown its way ----

        BuildingView led;
        void TickLeading(IHand hand)
        {
            if (led == null || led.Falling) { End(); return; }
            Meant m = finder.Find(hand, true);
            bool far = m.OnGround && (m.Point - led.Pos).Length > led.Size * 0.8f;
            if (far)
            {
                field.Marks.LineOnGround(led.Pos, m.Point, Mathf.Clamp(0.014f * field.Scale, 0.35f, 1.4f), -field.Clock * 3, Paint.Leaf.With(0.9f), 0.4f);
                field.Marks.OnGround(m.Point, led.Size * 0.6f, Paint.Leaf.With(0.7f + 0.2f * Mathf.Sin(field.Clock * 6)), Mark.Ring, 1, 0.9f, 0.5f);
            }
            if (hand.PinchHeld) return;
            BuildingView b = led;
            bool opened = hand.PinchUp;
            End();
            if (!opened) return;
            if (!far) { OpenBuilding?.Invoke(b, side); return; }
            field.Order(new Command { Type = CommandType.MoveBuilding, Target = b.Id, Point = m.Point }, side);
            field.S.Audio.Play("unit.job", field.S.World.ToWorld(m.Point));
            hand.Pulse(0.5f, 0.08f);
        }

        /// The line is full: every second point goes, so a long way still fits into 32 points.
        void Thin() { for (int i = way.Count - 2; i > 0; i -= 2) way.RemoveAt(i); }

        float Length()
        {
            float l = 0;
            for (int i = 1; i < way.Count; i++) l += (way[i] - way[i - 1]).Length;
            return l + (wayEnd - way[way.Count - 1]).Length;
        }

        void DrawWay(Color32 color, bool loop)
        {
            float at = 0, wide = Mathf.Clamp(0.014f * field.Scale, 0.35f, 1.4f);
            for (int i = 1; i <= way.Count; i++)
            {
                V2 a = way[i - 1], b = i < way.Count ? way[i] : wayEnd;
                field.Marks.LineOnGround(a, b, wide, at, color.With(0.9f), 0.35f);
                at += (b - a).Length;
            }
            field.Marks.OnGround(way[0], wide * 2.2f, color.With(0.9f), Mark.Ring, 1, 0.7f, 0.4f, 0.24f);
            field.Marks.OnGround(wayEnd, wide * 2.8f, color.With(0.9f), Mark.Ring, 1, 0.6f, 0.4f, 0.24f);
            if (loop) field.Marks.OnGround(way[0], wide * 4f, color.With(0.8f), Mark.Area, 1, 1, 0.5f, 0.24f);
        }

        void Send(in Meant m, float total, bool loop)
        {
            int[] units = field.Selected.ToArray();
            if (units.Length == 0) return;
            var c = new Command { Units = units, Point = wayEnd };
            int target = m.Enemy ? m.Target : m.Node != null && total < ShortWay ? m.Node.Id : 0;
            if (total < ShortWay) c.Type = target != 0 ? CommandType.WorkAt : AllVillagers() ? CommandType.Move : CommandType.AttackMove;
            else
            {
                c.Type = CommandType.Path; c.Loop = loop;
                bool close = (wayEnd - way[way.Count - 1]).Length < 0.5f;
                c.Path = new V2[way.Count + (close ? 0 : 1)];
                for (int i = 0; i < way.Count; i++) c.Path[i] = way[i];
                if (!close) c.Path[way.Count] = wayEnd;
            }
            c.Target = target;
            field.Order(c, side);
            field.Ordered = true;
            Ways++;
            field.S.Audio.Play("unit.job", field.S.World.ToWorld(wayEnd));
            field.Effects.Fade(wayEnd, 1.2f, 0.7f, (target != 0 ? Paint.Red : Paint.Gold).With(0.95f), Mark.Ring, 3, 0.5f);
            Hand.Pulse(0.5f, 0.08f);
        }

        bool AllVillagers()
        {
            for (int i = 0; i < field.Selected.Count; i++) { UnitView v = field.Units.Find(field.Selected[i]); if (v != null && Facts.Soldier(v.Kind)) return false; }
            return true;
        }
    }
}
