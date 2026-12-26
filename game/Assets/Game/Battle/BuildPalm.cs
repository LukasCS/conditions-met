// The palm of the off hand carries small buildings. Pinch one with the other hand, hold it over the land, open the fingers (DESIGN.md 5.1).
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CM.Battle
{
    internal sealed class BuildPalm
    {
        public const float SlowTime = 0.4f;      // while the palm is open or a building is in the hand
        const float Small = 0.042f, Gap = 0.058f, TurnDegrees = 40, KeepOpen = 0.35f;

        sealed class Entry { public BuildingKind Kind; public Item Item; public GameObject Model; public Vector3 At; public float Swell; }

        readonly Field field; readonly Finder finder;
        readonly List<Entry> entries = new List<Entry>();
        readonly Label name, price, tip;
        readonly Transform holder;
        int madeForAge;
        float open, away;

        GameObject ghost; BuildingKind carried; Side carrySide; float startRoll; int turns; V2 place; bool placed, good;
        string why = "";
        readonly Label whyText;

        public bool Carrying { get; private set; }
        public bool Open => open > 0;
        public bool Slow => Open || Carrying;
        public int Placed;                       // for the tutorial

        public BuildPalm(Field field, Finder finder)
        {
            this.field = field; this.finder = finder;
            holder = new GameObject("BuildPalm").transform;
            holder.SetParent(field.AtRig, false);
            foreach (BuildingKind kind in Facts.Buildable)
            {
                var e = new Entry { Kind = kind, Item = new Item() };
                e.Item.Pinched = side => Take(e.Kind, side);
                entries.Add(e); field.Items.Add(e.Item);
            }
            name = new Label(holder, 0.011f, Paint.White); price = new Label(holder, 0.0085f, Paint.Gold); tip = new Label(holder, 0.0082f, Paint.Soft);
            whyText = new Label(field.Root, 1, Paint.White); whyText.Show(false);
            holder.gameObject.SetActive(false);
        }

        internal Item ItemOf(string kind) => entries.Find(e => string.Equals(e.Kind.ToString(), kind, System.StringComparison.OrdinalIgnoreCase))?.Item;

        void MakeModels(int age)
        {
            madeForAge = age;
            foreach (Entry e in entries)
            {
                if (e.Model != null) Things.Remove(e.Model);
                e.Model = field.S.Art.Create(ArtIds.Building(e.Kind, age), holder);
                e.Model.transform.localScale = Vector3.one * (Small / Facts.SizeOf(e.Kind));
                foreach (Renderer r in e.Model.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        public void Tick(float dt)
        {
            IHand off = field.Hand(field.Off);
            bool want = field.Gestures != null && field.Gestures.BuildPalmOpen && !Carrying && field.S.Rig.Level != ViewLevel.Sky;
            away = want ? 0 : away + dt;
            bool show = want || open > 0 && away < KeepOpen && !Carrying;
            open = Mathf.MoveTowards(open, show ? 1 : 0, dt * 6);
            if (holder.gameObject.activeSelf != open > 0) holder.gameObject.SetActive(open > 0);
            foreach (Entry e in entries) e.Item.Active = open > 0.6f;
            if (open > 0) DrawPalm(off, dt);
            if (Carrying) TickCarry(dt);
        }

        void DrawPalm(IHand off, float dt)
        {
            int age = field.Sim.Player.Age;
            if (madeForAge != age) MakeModels(age);
            Transform rig = field.AtRig;
            Vector3 eyes = rig.InverseTransformPoint(field.Eyes), palm;
            bool atHand = off.Tracked && off.Source != HandSourceKind.Script;
            if (atHand) palm = rig.InverseTransformPoint(off.Palm.position) + Vector3.up * 0.045f;
            else
            {
                // Without a second hand the buildings stand in the lower part of the view.
                Transform head = field.S.Rig.Head;
                palm = rig.InverseTransformPoint(head.position + (head.forward * 0.52f - head.up * 0.10f) * field.Scale);
            }
            Vector3 look = palm - eyes; look.y = 0;
            look = look.sqrMagnitude < 1e-6f ? Vector3.forward : look.normalized;
            Vector3 right = Vector3.Cross(Vector3.up, look);

            Entry best = null;
            for (int i = 0; i < entries.Count; i++)
            {
                Entry e = entries[i];
                int row = i < 4 ? 0 : 1, column = i < 4 ? i : i - 4, inRow = row == 0 ? 4 : 3;
                Vector3 at = palm + right * ((column - (inRow - 1) * 0.5f) * Gap) + look * (row * Gap * 0.95f) + Vector3.up * (row * 0.02f);
                e.Swell = Mathf.MoveTowards(e.Swell, e.Item.Hovered ? 1 : 0, dt * 8);
                float size = Small / Facts.SizeOf(e.Kind) * open * (1 + 0.28f * e.Swell);
                e.Model.transform.localPosition = at + Vector3.up * (0.006f * e.Swell);
                e.Model.transform.localRotation = Quaternion.LookRotation(look) * Quaternion.Euler(0, 24 + e.Swell * Mathf.Sin(field.Clock * 2) * 10, 0);
                e.Model.transform.localScale = Vector3.one * size;
                e.Item.At = rig.TransformPoint(at + Vector3.up * 0.014f);
                e.Item.Radius = Small * 0.62f * field.Scale;
                bool grey = Facts.AgeOf(e.Kind) > age;
                bool poor = !grey && !field.Affords(e.Kind);
                ShaderNames.SetLook(e.Model, e.Item.Hovered ? 0.55f : 0.12f, grey ? 0.95f : poor ? 0.55f : 0, grey ? new Color(0.6f, 0.6f, 0.65f) : Color.white);
                Vector3 disc = rig.TransformPoint(at);
                float r = Small * 0.6f * field.Scale;
                field.Air.Plane(disc, rig.TransformDirection(right) * r, rig.TransformDirection(look) * r, (grey ? Paint.Grey : poor ? Paint.Red : Paint.Gold).With(0.55f * open), Mark.Ring, 1, 0.86f, 0.5f);
                if (e.Item.Hovered) best = e;
            }
            Vector3 text = palm - look * (Gap * 0.8f) + Vector3.up * 0.004f;
            name.Show(true); price.Show(best != null); tip.Show(best != null);
            name.Set(best == null ? "Take a building" : Facts.NameOf(best.Kind));
            if (best != null)
            {
                bool early = Facts.AgeOf(best.Kind) > age;
                price.Set(early ? "Needs Banner Age" : Cost(best.Kind));
                price.Tint(early ? Paint.Soft : field.Affords(best.Kind) ? Paint.Gold : Paint.Red);
                tip.Set(What(best.Kind));
            }
            Quaternion face = Quaternion.Inverse(rig.rotation) * Label.Facing(rig.TransformPoint(text), field.Eyes);
            name.T.localPosition = text; name.T.localRotation = face;
            price.T.localPosition = text + face * Vector3.down * 0.017f; price.T.localRotation = face;
            tip.T.localPosition = text + face * Vector3.down * 0.031f; tip.T.localRotation = face;
            // A dark plate, so the words are read over the hand and the grass.
            float wide = best == null ? name.HalfWidth : Mathf.Max(name.HalfWidth, Mathf.Max(price.HalfWidth, tip.HalfWidth)), low = best == null ? 0.011f : 0.040f;
            Vector3 px = name.T.right * field.Scale, py = name.T.up * field.Scale;
            field.Air.Plane(name.T.position + name.T.forward * (0.003f * field.Scale) + py * ((0.011f - low) * 0.5f), px * (wide + 0.008f), py * ((0.011f + low) * 0.5f), Paint.Night.With(0.72f * open), Mark.Solid);
        }

        string Cost(BuildingKind k) => Field.Price(field.Sim.CostOf(k, ResourceKind.Food), field.Sim.CostOf(k, ResourceKind.Wood), field.Sim.CostOf(k, ResourceKind.Gold));

        static string What(BuildingKind kind)
        {
            switch (kind)
            {
                case BuildingKind.House: return "room for 5 more people";
                case BuildingKind.Storehouse: return "a shorter way for wood, gold and food";
                case BuildingKind.Farm: return "food without end, one villager";
                case BuildingKind.Barracks: return "swordsmen, later spearmen";
                case BuildingKind.ArcheryRange: return "archers";
                case BuildingKind.Stable: return "riders";
                case BuildingKind.Watchtower: return "shoots at raiders";
                default: return "";
            }
        }

        // ---- the building in the hand ----

        public void Take(BuildingKind kind, Side side)
        {
            carried = kind; carrySide = side; Carrying = true; turns = 0; placed = false;
            startRoll = Roll(field.Hand(side));
            if (ghost != null) Things.Remove(ghost);
            ghost = field.S.Art.Create(ArtIds.Building(kind, field.Sim.Player.Age), field.Root);
            ghost.name = "Ghost";
            field.Hand(side).Pulse(0.6f, 0.06f);
        }

        /// The turn of the wrist round the way the fingers point.
        static float Roll(IHand hand)
        {
            Vector3 f = hand.Palm.rotation * Vector3.forward, up = hand.Palm.rotation * Vector3.up;
            Vector3 flat = Vector3.ProjectOnPlane(Vector3.up, f);
            return flat.sqrMagnitude < 0.02f ? 0 : Vector3.SignedAngle(flat, up, f);
        }

        void TickCarry(float dt)
        {
            IHand hand = field.Hand(carrySide);
            if (!hand.Tracked) { away += dt; if (away > HandWork.LostSeconds) Cancel(); return; }
            if (hand.Source == HandSourceKind.Mouse || field.S.Rig.IsFlat && hand.Source != HandSourceKind.Script)
            {
                if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) turns = (turns + 1) & 3;
            }
            else
            {
                // One quarter for each 40 degrees of the wrist, with a little play so it does not tremble.
                float roll = Mathf.DeltaAngle(startRoll, Roll(hand)) / TurnDegrees;
                if (Mathf.Abs(roll - wristTurns) > 0.65f) { int now = Mathf.RoundToInt(roll); turns = (turns - (now - wristTurns)) & 3; wristTurns = now; hand.Pulse(0.3f, 0.03f); }
            }

            placed = finder.Spot(hand, out V2 p, out _);
            // Over the open palm of the other hand it is put back.
            IHand off = field.Hand(carrySide == Side.Left ? Side.Right : Side.Left);
            bool back = hand.Source != HandSourceKind.Mouse && hand.Source != HandSourceKind.Script && off.Tracked && Vector3.Distance(off.Palm.position, hand.PinchPoint) < 0.12f * field.Scale;
            if (back) placed = false;
            ghost.SetActive(placed);
            whyText.Show(placed && why != "");
            if (placed)
            {
                place = Rules.Snap(carried, p);
                RefuseReason reason = Facts.AgeOf(carried) > field.Sim.Player.Age ? RefuseReason.NeedsAge
                    : !field.Sim.Map.CanPlace(carried, place, turns) ? RefuseReason.Blocked
                    : field.Sim.Player.Wood < field.Sim.CostOf(carried, ResourceKind.Wood) ? RefuseReason.NotEnoughWood
                    : field.Sim.Player.Gold < field.Sim.CostOf(carried, ResourceKind.Gold) ? RefuseReason.NotEnoughGold : RefuseReason.None;
                good = reason == RefuseReason.None;
                why = good ? "" : Facts.Say(reason);
                Vector3 at = field.S.World.ToWorld(place);
                ghost.transform.SetPositionAndRotation(at + Vector3.up * 0.15f, Quaternion.Slerp(ghost.transform.rotation, Quaternion.Euler(0, turns * 90, 0), 1 - Mathf.Exp(-dt * 18)));
                float pulse = 0.35f + 0.15f * Mathf.Sin(field.Clock * 6);
                ShaderNames.SetLook(ghost, good ? pulse : 0.1f, good ? 0 : 0.6f, good ? new Color(0.8f, 1.1f, 0.85f) : new Color(1.4f, 0.45f, 0.4f));
                float half = Facts.SizeOf(carried) * 0.5f;
                Square(place, half, (good ? Paint.Heal : Paint.Red).With(0.9f));
                if (why != "")
                {
                    whyText.Set(why); whyText.Tint(Paint.Warm);
                    whyText.T.position = at + Vector3.up * (Facts.SizeOf(carried) * 0.9f + 2); whyText.SetHeight(Label.Size(whyText.T.position, field.Eyes, 0.95f)); whyText.Face(field.Eyes);
                }
            }
            if (hand.PinchHeld) return;
            if (placed && hand.PinchUp)
            {
                field.Order(new Command { Type = CommandType.Build, Building = carried, Point = place, QuarterTurns = turns, Units = Builders() }, carrySide);
                field.S.Audio.Play("ui.drop", ghost.transform.position);
                hand.Pulse(0.5f, 0.08f);
                Placed++;
            }
            Cancel();
        }
        int wristTurns;

        void Square(V2 c, float half, Color32 color)
        {
            V2 a = new V2(c.X - half, c.Z - half), b = new V2(c.X + half, c.Z - half), d = new V2(c.X + half, c.Z + half), e = new V2(c.X - half, c.Z + half);
            field.Marks.LineOnGround(a, b, 0.18f, 0, color, 0.5f); field.Marks.LineOnGround(b, d, 0.18f, 0, color, 0.5f);
            field.Marks.LineOnGround(d, e, 0.18f, 0, color, 0.5f); field.Marks.LineOnGround(e, a, 0.18f, 0, color, 0.5f);
        }

        /// The selected villagers. Without them the two nearest, those without work first.
        int[] Builders()
        {
            var ids = new List<int>();
            foreach (int id in field.Selected) { UnitView v = field.Units.Find(id); if (v != null && v.Alive && v.Kind == UnitKind.Villager) ids.Add(id); }
            if (ids.Count > 0) return ids.ToArray();
            for (int n = 0; n < 2; n++)
            {
                UnitView best = null; float most = float.MaxValue;
                foreach (UnitView v in field.Units.All)
                {
                    if (!v.Alive || v.Held || v.Team != Team.Player || v.Kind != UnitKind.Villager || ids.Contains(v.Id)) continue;
                    float d = (field.S.World.ToSim(v.Now) - place).Length + (v.Activity == Activity.Idle ? 0 : v.Activity == Activity.Build ? 200 : 60);
                    if (d < most) { most = d; best = v; }
                }
                if (best != null) ids.Add(best.Id);
            }
            return ids.ToArray();
        }

        public void Cancel()
        {
            Carrying = false; wristTurns = 0; why = "";
            if (ghost != null) { Things.Remove(ghost); ghost = null; }
            whyText.Show(false);
        }

        /// The hand that carries, or null.
        public Side? Hand => Carrying ? carrySide : (Side?)null;
    }
}
