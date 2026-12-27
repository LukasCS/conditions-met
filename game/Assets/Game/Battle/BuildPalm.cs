// The palm of the off hand carries small buildings. Pinch one with the other hand, hold it over the land, open the fingers (DESIGN.md 5.1).
// It shows what the people of this match can build up to the last age of the mission. Walls, tunnels and seeds go on as a LandTool.
// Dorrim: a building that is taken is paid and made ready in the hand first. Then the fist stamps it into the ground, or the small model
// over the off hand is taken and put down like the buildings of the others.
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

        internal enum Thing { Building, Tunnel, Seeds }
        sealed class Entry { public Thing Thing; public BuildingKind Kind; public float Fit = 1; public Item Item; public GameObject Model; public Vector3 At; public float Swell; }

        readonly Field field; readonly Finder finder;
        readonly List<Entry> entries = new List<Entry>();
        readonly Label name, price, tip;
        readonly Transform holder;
        readonly LandTool tool;
        GameObject ready; BuildingKind readyKind; readonly Item readyItem = new Item(); readonly Label readyText; float readySwell; bool stamping, wasReady;
        const int Columns = 4;
        int madeForAge;
        float open, away;

        GameObject ghost; BuildingKind carried; Side carrySide; float startRoll; int turns; V2 place; bool placed, good;
        string why = "";
        readonly Label whyText;

        public bool Carrying { get; private set; }
        public bool Open => open > 0;
        public bool Slow => Open || Carrying;
        public int Placed;                       // for the tutorial

        public BuildPalm(Field field, Finder finder, LandTool tool)
        {
            this.field = field; this.finder = finder; this.tool = tool;
            holder = new GameObject("BuildPalm").transform;
            holder.SetParent(field.AtRig, false);
            foreach (BuildingKind kind in Facts.Buildable(field.Race, field.Sim.Mission.LastAge)) Add(Thing.Building, kind);
            if (field.Race == Race.Liraen) Add(Thing.Seeds, default);
            if (field.Race == Race.Dorrim) Add(Thing.Tunnel, default);
            readyItem.Pinched = side => { stamping = true; Carry(field.Sim.Player.Prepared, side); };
            field.Items.Add(readyItem);
            readyText = new Label(field.AtRig, 0.0095f, Paint.Copper); readyText.Show(false);
            name = new Label(holder, 0.011f, Paint.White); price = new Label(holder, 0.0085f, Paint.Gold); tip = new Label(holder, 0.0082f, Paint.Soft);
            whyText = new Label(field.Root, 1, Paint.White); whyText.Show(false);
            holder.gameObject.SetActive(false);
        }

        void Add(Thing thing, BuildingKind kind)
        {
            var e = new Entry { Thing = thing, Kind = kind, Item = new Item() };
            e.Item.Pinched = side => Take(e, side);
            entries.Add(e); field.Items.Add(e.Item);
        }

        /// "house", "stonetower", "seeds", "tunnel", "ready" (the building that is ready to be stamped).
        internal Item ItemOf(string name) => name == "ready" ? readyItem : entries.Find(e => string.Equals(e.Thing == Thing.Building ? e.Kind.ToString() : e.Thing.ToString(), name, System.StringComparison.OrdinalIgnoreCase))?.Item;
        internal int Count => entries.Count;

        /// The scale that makes a model one metre wide, whatever its real size is.
        static float FitOf(GameObject go, bool high = false)
        {
            var box = new Bounds(go.transform.position, Vector3.zero);
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>()) box.Encapsulate(r.bounds);
            return Mathf.Max(1e-4f, go.transform.lossyScale.x) / Mathf.Max(0.01f, high ? box.size.y : Mathf.Max(box.size.x, box.size.z));
        }

        void MakeModels(int age)
        {
            madeForAge = age;
            foreach (Entry e in entries)
            {
                if (e.Model != null) Things.Remove(e.Model);
                bool one = e.Thing == Thing.Building;
                e.Model = field.S.Art.Create(one ? ArtIds.Building(e.Kind, Mathf.Max(age, Facts.AgeOf(e.Kind))) : e.Thing == Thing.Seeds ? "prop.seed" : "passage.mouth", holder);
                // Towers are higher than wide: on the palm they must not hide the others.
                e.Fit = one ? Mathf.Min(1 / Facts.SizeOf(e.Kind), 1.5f * FitOf(e.Model, true)) : FitOf(e.Model) * 0.8f;
                e.Model.transform.localScale = Vector3.one * (Small * e.Fit);
                foreach (Renderer r in e.Model.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        public void Tick(float dt)
        {
            IHand off = field.Hand(field.Off);
            bool want = field.Gestures != null && field.Gestures.BuildPalmOpen && !Carrying && !(tool.Hand == field.Main && field.Hand(field.Main).PinchHeld) && field.S.Rig.Level != ViewLevel.Sky;
            away = want ? 0 : away + dt;
            bool show = want || open > 0 && away < KeepOpen && !Carrying;
            open = Mathf.MoveTowards(open, show ? 1 : 0, dt * 6);
            if (holder.gameObject.activeSelf != open > 0) holder.gameObject.SetActive(open > 0);
            foreach (Entry e in entries) e.Item.Active = open > 0.6f;
            if (open > 0) DrawPalm(off, dt);
            if (Carrying) TickCarry(dt);
            if (field.Race == Race.Dorrim) DrawReady(off, dt);
        }

        // ---- Dorrim: the building that is made ready in the hand ----

        void DrawReady(IHand off, float dt)
        {
            TeamState p = field.Sim.Player;
            bool show = p.Preparing && !stamping && field.S.Rig.Level != ViewLevel.Sky;
            bool done = p.PrepareProgress >= 1;
            if (p.Preparing && done && !wasReady)
            {
                field.S.Audio.Play("building.done", field.Hand(field.Off).Palm.position);
                field.Hand(field.Main).Pulse(0.7f, 0.2f); field.Hand(field.Off).Pulse(0.7f, 0.2f);
                field.Tell(field.Main, "Ready. Stamp the ground!", Paint.Copper, 3);
            }
            wasReady = p.Preparing && done;
            readyItem.Active = show && done && !Carrying;
            readyText.Show(show);
            if (ready != null && (!show || readyKind != p.Prepared)) { Things.Remove(ready); ready = null; }
            if (!show) return;
            if (ready == null)
            {
                readyKind = p.Prepared; readySwell = 0;
                ready = field.S.Art.Create(ArtIds.Building(readyKind, Mathf.Max(p.Age, Facts.AgeOf(readyKind))), field.AtRig);
                foreach (Renderer r in ready.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Transform rig = field.AtRig, head = field.S.Rig.Head;
            bool atHand = off.Tracked && off.Source != HandSourceKind.Script && off.Source != HandSourceKind.Mouse;
            Vector3 at = atHand ? off.Palm.position + Vector3.up * ((open > 0 ? 0.13f : 0.075f) * field.Scale) : head.position + (head.forward * 0.55f - head.up * 0.13f - head.right * 0.2f) * field.Scale;
            readySwell = Mathf.MoveTowards(readySwell, readyItem.Hovered ? 1 : 0, dt * 8);
            float size = 0.05f * (0.55f + 0.45f * p.PrepareProgress) * (1 + 0.25f * readySwell);
            ready.transform.localPosition = rig.InverseTransformPoint(at);
            ready.transform.localRotation = Quaternion.Euler(0, field.Clock * (done ? 40 : 15), 0);
            ready.transform.localScale = Vector3.one * (size / Facts.SizeOf(readyKind));
            ShaderNames.SetLook(ready, done ? 0.45f + 0.25f * Mathf.Sin(field.Clock * 5) : 0.1f, done ? 0 : 0.8f * (1 - p.PrepareProgress), done ? Color.white : new Color(0.8f, 0.75f, 0.7f));
            readyItem.At = at + Vector3.up * 0.018f * field.Scale; readyItem.Radius = 0.036f * field.Scale;
            Vector3 x = Vector3.right * 0.036f * field.Scale, z = Vector3.forward * 0.036f * field.Scale;
            field.Air.Plane(at, x, z, Paint.Copper.With(0.25f), Mark.Ring, 1, 0.82f, 0.2f);
            field.Air.Plane(at, x, z, Paint.Copper.With(0.95f), Mark.Ring, p.PrepareProgress, 0.82f, done ? 0.8f : 0.4f);
            readyText.Set(done ? Facts.NameOf(readyKind) : Facts.NameOf(readyKind) + "  " + Mathf.FloorToInt(p.PrepareProgress * 20) * 5 + " %");
            // Over the model: the numbers of the wrist lie under it.
            readyText.T.position = at + Vector3.up * 0.06f * field.Scale + (field.Eyes - at).normalized * 0.04f * field.Scale; readyText.Face(field.Eyes); readyText.Plate(field.Air);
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
            TeamState player = field.Sim.Player;
            for (int i = 0; i < entries.Count; i++)
            {
                Entry e = entries[i];
                int row = i / Columns, column = i % Columns, inRow = Mathf.Min(Columns, entries.Count - row * Columns);
                Vector3 at = palm + right * ((column - (inRow - 1) * 0.5f) * Gap) + look * (row * Gap * 0.95f) + Vector3.up * (row * 0.02f);
                e.Swell = Mathf.MoveTowards(e.Swell, e.Item.Hovered ? 1 : 0, dt * 8);
                float size = Small * e.Fit * open * (1 + 0.28f * e.Swell);
                e.Model.transform.localPosition = at + Vector3.up * (0.006f * e.Swell);
                e.Model.transform.localRotation = Quaternion.LookRotation(look) * Quaternion.Euler(0, 24 + e.Swell * Mathf.Sin(field.Clock * 2) * 10, 0);
                e.Model.transform.localScale = Vector3.one * size;
                e.Item.At = rig.TransformPoint(at + Vector3.up * 0.014f);
                e.Item.Radius = Small * 0.62f * field.Scale;
                bool grey = e.Thing == Thing.Building && Facts.AgeOf(e.Kind) > age;
                bool poor = !grey && !CanPay(e);
                bool made = e.Thing == Thing.Building && player.Preparing && player.Prepared == e.Kind;
                ShaderNames.SetLook(e.Model, e.Item.Hovered ? 0.55f : 0.12f, grey ? 0.95f : poor ? 0.55f : 0, grey ? new Color(0.6f, 0.6f, 0.65f) : Color.white);
                Vector3 disc = rig.TransformPoint(at);
                float r = Small * 0.6f * field.Scale;
                field.Air.Plane(disc, rig.TransformDirection(right) * r, rig.TransformDirection(look) * r, (grey ? Paint.Grey : made ? Paint.Copper : poor ? Paint.Red : e.Thing == Thing.Seeds ? Paint.Leaf : e.Thing == Thing.Tunnel ? Paint.Copper : Paint.Gold).With(0.55f * open), Mark.Ring, 1, 0.86f, 0.5f);
                if (e.Item.Hovered) best = e;
            }
            Vector3 text = palm - look * (Gap * 0.8f) + Vector3.up * 0.004f;
            name.Show(true); price.Show(best != null); tip.Show(best != null);
            name.Set(best == null ? "Take a building" : best.Thing == Thing.Seeds ? "Seeds" : best.Thing == Thing.Tunnel ? "Tunnel" : Facts.NameOf(best.Kind));
            if (best != null)
            {
                bool early = best.Thing == Thing.Building && Facts.AgeOf(best.Kind) > age;
                bool back = best.Thing == Thing.Building && player.Preparing && player.Prepared == best.Kind;
                price.Set(back ? "Take it to give it back" : early ? Facts.NeedsAge(Facts.AgeOf(best.Kind)) : Cost(best));
                price.Tint(early || back ? Paint.Soft : CanPay(best) ? Paint.Gold : Paint.Red);
                tip.Set(best.Thing == Thing.Seeds ? "a tree grows from it" : best.Thing == Thing.Tunnel ? "a way under the ground" : Facts.Is(best.Kind, BuildingRole.Wall) ? "put down its two ends" : Peoples.Of(best.Kind).Gives);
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

        static int LeastTunnel => Mathf.CeilToInt(Rules.TunnelMin * Rules.TunnelWoodPerMetre);
        bool CanPay(Entry e) => e.Thing == Thing.Building ? field.Affords(e.Kind) : field.Sim.Player.Wood >= (e.Thing == Thing.Seeds ? Rules.SeedWood : LeastTunnel);
        string Cost(Entry e) => e.Thing == Thing.Seeds ? Rules.SeedWood + " wood" : e.Thing == Thing.Tunnel ? "from " + LeastTunnel + " wood" : field.Price(e.Kind) + (Facts.Is(e.Kind, BuildingRole.Wall) ? " a piece" : "");

        // ---- the building in the hand ----

        void Take(Entry e, Side side)
        {
            tool.Cancel();
            if (e.Thing != Thing.Building) { tool.Begin(e.Thing == Thing.Seeds ? LandTool.What.Seeds : LandTool.What.Tunnel, side); return; }
            if (Facts.Is(e.Kind, BuildingRole.Wall))
            {
                if (Facts.AgeOf(e.Kind) > field.Sim.Player.Age) field.Refuse(side, Facts.NeedsAge(Facts.AgeOf(e.Kind)));
                else tool.Begin(LandTool.What.Wall, side, e.Kind);
                return;
            }
            stamping = false;
            if (field.Race != Race.Dorrim) { Carry(e.Kind, side); return; }
            TeamState p = field.Sim.Player;
            if (p.Preparing && p.Prepared != e.Kind) { field.Refuse(side, "First the " + Facts.NameOf(p.Prepared).ToLowerInvariant()); return; }
            bool back = p.Preparing;
            field.Order(new Command { Type = CommandType.PrepareBuilding, Building = e.Kind, Count = back ? 0 : 1 }, side);
            field.S.Audio.Play(back ? "ui.drop" : "work.stone", field.Hand(side).PinchPoint);
            field.Hand(side).Pulse(0.6f, 0.08f);
        }

        void Carry(BuildingKind kind, Side side)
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
                bool early = Facts.AgeOf(carried) > field.Sim.Player.Age;
                RefuseReason reason = early ? RefuseReason.NeedsAge
                    : !field.Sim.Map.CanPlace(carried, place, turns) || field.Buildings.Overlaps(place, Facts.SizeOf(carried)) ? RefuseReason.Blocked
                    : stamping ? RefuseReason.None : field.Lacks(carried);
                good = reason == RefuseReason.None;
                why = good ? "" : early ? Facts.NeedsAge(Facts.AgeOf(carried)) : Facts.Say(reason);
                Vector3 at = field.S.World.ToWorld(place);
                ghost.transform.SetPositionAndRotation(at + Vector3.up * 0.15f, Quaternion.Slerp(ghost.transform.rotation, Quaternion.Euler(0, turns * 90, 0), 1 - Mathf.Exp(-dt * 18)));
                float pulse = 0.35f + 0.15f * Mathf.Sin(field.Clock * 6);
                ShaderNames.SetLook(ghost, good ? pulse : 0.1f, good ? 0 : 0.6f, good ? new Color(0.8f, 1.1f, 0.85f) : new Color(1.4f, 0.45f, 0.4f));
                float half = Facts.SizeOf(carried) * 0.5f;
                Square(field, place, half, (good ? Paint.Heal : Paint.Red).With(0.9f));
                if (why != "")
                {
                    whyText.Set(why); whyText.Tint(Paint.Warm);
                    whyText.T.position = at + Vector3.up * (Facts.SizeOf(carried) * 0.9f + 2); whyText.SetHeight(Label.Size(whyText.T.position, field.Eyes, 0.95f)); whyText.Face(field.Eyes);
                }
            }
            if (hand.PinchHeld) return;
            if (placed && hand.PinchUp)
            {
                if (stamping) field.Order(new Command { Type = CommandType.StampBuilding, Point = place, QuarterTurns = turns }, carrySide);
                else field.Order(new Command { Type = CommandType.Build, Building = carried, Point = place, QuarterTurns = turns, Units = field.Units.BuildersFor(place) }, carrySide);
                field.S.Audio.Play("ui.drop", ghost.transform.position);
                hand.Pulse(0.5f, 0.08f);
                Placed++;
            }
            Cancel();
        }
        int wristTurns;

        internal static void Square(Field field, V2 c, float half, Color32 color)
        {
            V2 a = new V2(c.X - half, c.Z - half), b = new V2(c.X + half, c.Z - half), d = new V2(c.X + half, c.Z + half), e = new V2(c.X - half, c.Z + half);
            field.Marks.LineOnGround(a, b, 0.18f, 0, color, 0.5f); field.Marks.LineOnGround(b, d, 0.18f, 0, color, 0.5f);
            field.Marks.LineOnGround(d, e, 0.18f, 0, color, 0.5f); field.Marks.LineOnGround(e, a, 0.18f, 0, color, 0.5f);
        }

        public void Cancel()
        {
            Carrying = false; stamping = false; wristTurns = 0; why = "";
            if (ghost != null) { Things.Remove(ghost); ghost = null; }
            whyText.Show(false);
        }

        /// The hand that carries, or null.
        public Side? Hand => Carrying ? carrySide : (Side?)null;
    }
}
