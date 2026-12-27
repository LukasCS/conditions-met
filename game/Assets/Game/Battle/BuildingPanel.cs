// Small figures above a building that was touched: pinch one to train it, pinch the banner of the Hall for the next age,
// take the flag and put it down where new people shall meet (DESIGN.md 5.1). Hearthfolk: take the great banner and plant it.
// Liraen and Gorrak: the way for a house that walks, for the whole tribe, and "Settle here" while it is on its way.
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.Battle
{
    internal sealed class BuildingPanel
    {
        const float Tall = 0.066f, Gap = 0.15f, Away = 7f;       // real metres, real metres, real seconds

        enum What { Unit, Age, Rally, Queue, Banner, Walk, Tribe, Settle }
        sealed class Entry { public What What; public UnitKind Unit; public Item Item; public GameObject Model; public Label Name, Price; public float Swell, ModelHeight = 1; }

        readonly Field field; readonly Finder finder; readonly Transform holder;
        readonly List<Entry> entries = new List<Entry>();
        BuildingView building; float open, unused; int madeForAge;
        Side flagSide; bool flagInHand; What flagFor;
        readonly PeopleWork people; GameObject flag; V2 flagAt; bool flagGood;
        readonly GameObject meeting;

        public BuildingPanel(Field field, Finder finder, PeopleWork people)
        {
            this.field = field; this.finder = finder; this.people = people;
            holder = new GameObject("BuildingPanel").transform; holder.SetParent(field.Root, false);
            meeting = Kit.Banner(field.Root, Team3.Rally); meeting.SetActive(false);
        }

        public BuildingView Building => building;
        public bool IsOpen => building != null;
        internal Item ItemOf(string name) { foreach (Entry e in entries) if (e.Name.Text == name) return e.Item; return null; }
        public Side? FlagHand => flagInHand ? flagSide : (Side?)null;

        public void Open(BuildingView b, Side side)
        {
            if (building == b) { unused = 0; return; }
            Close();
            if (!b.Finished) { field.Tell(side, Mathf.RoundToInt(b.Progress * 100) + " % built", Paint.White); return; }
            if (b.Role != BuildingRole.Hall && Facts.Trains(b.Kind).Length == 0 && !Facts.Walks(b.Kind))
            { field.Tell(side, Facts.NameOf(b.Kind), Paint.White); return; }
            building = b; open = 0; unused = 0;
            Make();
        }

        void Make()
        {
            Wipe();
            madeForAge = field.Sim.Player.Age;
            foreach (UnitKind u in Facts.Trains(building.Kind)) Add(What.Unit, u, field.S.Art.Create(ArtIds.Unit(u), holder));
            bool hall = building.Role == BuildingRole.Hall, trains = Facts.Trains(building.Kind).Length > 0;
            if (hall && madeForAge < field.Sim.Mission.LastAge) Add(What.Age, default, Kit.Banner(holder, Team3.Own));
            if (hall && field.Race == Race.Hearthfolk) Add(What.Banner, default, Kit.Banner(holder, Team3.Own));
            if (Facts.Walks(building.Kind))
            {
                Add(What.Walk, default, Kit.Banner(holder, Team3.Way));
                if (hall && Rules.Of(building.Kind).Walk == BuildingWalk.Always) Add(What.Tribe, default, Kit.Banner(holder, Team3.Way));
                Add(What.Settle, default, null);
            }
            if (trains) { Add(What.Rally, default, Kit.Banner(holder, Team3.Rally)); Add(What.Queue, default, null); }
        }

        void Add(What what, UnitKind unit, GameObject model)
        {
            var e = new Entry { What = what, Unit = unit, Model = model, Item = new Item() };
            e.ModelHeight = what == What.Unit ? Facts.HeightOf(unit) : 1;
            e.Name = new Label(holder, 1, Paint.White); e.Price = new Label(holder, 1, Paint.Gold);
            e.Item.Pinched = side => Pinch(e, side);
            entries.Add(e); field.Items.Add(e.Item);
        }

        void Wipe()
        {
            foreach (Entry e in entries)
            {
                field.Items.Remove(e.Item); e.Item.Active = false;
                if (e.Model != null) Things.Remove(e.Model);
                Things.Remove(e.Name.T.gameObject); Things.Remove(e.Price.T.gameObject);
            }
            entries.Clear();
        }

        public void Close() { if (building == null) return; building = null; Wipe(); if (flagInHand) DropFlag(); }

        void Pinch(Entry e, Side side)
        {
            unused = 0;
            switch (e.What)
            {
                case What.Unit: field.Order(new Command { Type = CommandType.Train, Target = building.Id, Unit = e.Unit }, side); e.Swell = 2; break;
                case What.Age: field.Order(new Command { Type = CommandType.AdvanceAge, Target = building.Id }, side); e.Swell = 2; break;
                case What.Queue: field.Order(new Command { Type = CommandType.CancelTrain, Target = building.Id }, side); break;
                case What.Settle: field.Order(new Command { Type = CommandType.SettleBuilding, Target = building.Id }, side); e.Swell = 2; break;
                case What.Banner:
                    if (field.Sim.Player.BannerUp) { people.TakeDown(side); e.Swell = 2; }
                    else TakeFlag(e.What, side);
                    break;
                case What.Rally: case What.Walk: case What.Tribe: TakeFlag(e.What, side); break;
            }
        }

        void TakeFlag(What what, Side side)
        {
            flagInHand = true; flagSide = side; flagGood = false; flagFor = what;
            flag = Kit.Banner(field.Root, what == What.Rally ? Team3.Rally : what == What.Banner ? Team3.Own : Team3.Way);
        }

        void DropFlag() { flagInHand = false; if (flag != null) Things.Remove(flag); flag = null; }

        public void Tick(float dt)
        {
            // Where new people meet: a small flag stands there while the panel is open.
            bool showRally = building != null && !(flagInHand && flagFor == What.Rally) && Facts.Trains(building.Kind).Length > 0 && (building.Rally - building.Pos).Length > 1;
            if (meeting.activeSelf != showRally) meeting.SetActive(showRally);
            if (showRally) { meeting.transform.position = field.S.World.ToWorld(building.Rally); meeting.transform.localScale = Vector3.one * 2.6f; }
            if (building == null) return;
            if (building.Falling || field.Buildings.Find(building.Id) != building) { Close(); return; }
            if (madeForAge != field.Sim.Player.Age) Make();

            bool used = flagInHand;
            foreach (Entry e in entries) used |= e.Item.Hovered;
            unused = used ? 0 : unused + dt;
            if (unused > Away) { Close(); return; }
            open = Mathf.MoveTowards(open, 1, dt * 6);

            Vector3 eyes = field.Eyes;
            // As big for the eyes as at arm's length, also when the building is far away.
            float scale = Mathf.Max(field.Scale, Vector3.Distance(building.Top, eyes) * 0.9f);
            Vector3 middle = building.Top + Vector3.up * (0.045f * scale);
            // Never higher than a little under the eyes, or the figures of a high building would hang in the face.
            middle.y = Mathf.Min(middle.y, eyes.y - 0.3f * field.Scale);
            Vector3 look = middle - eyes; look.y = 0; look = look.sqrMagnitude < 0.01f ? Vector3.forward : look.normalized;
            Vector3 right = Vector3.Cross(Vector3.up, look);
            int shown = 0;
            foreach (Entry e in entries) if (Shown(e)) shown++;
            int n = 0; float gap = Mathf.Min(Gap, 0.78f / Mathf.Max(1, shown));
            foreach (Entry e in entries)
            {
                bool on = Shown(e) && open > 0.5f;
                e.Item.Active = on && !flagInHand;
                e.Name.Show(on); e.Price.Show(on);
                if (e.Model != null && e.Model.activeSelf != on) e.Model.SetActive(on);
                if (!on) continue;
                Vector3 at = middle + right * ((n++ - (shown - 1) * 0.5f) * gap * scale);
                e.Swell = Mathf.MoveTowards(e.Swell, e.Item.Hovered ? 1 : 0, dt * 7);
                float tall = Tall * scale * open * (1 + 0.2f * e.Swell);
                e.Item.At = at + Vector3.up * tall * 0.5f; e.Item.Radius = Tall * scale * 0.62f;
                // Many figures: every second name stands one step higher, so no name covers another.
                Dress(e, at, tall, scale, eyes, look, shown > 4 && n % 2 == 0, dt);
            }
            if (flagInHand) TickFlag();
        }

        bool Shown(Entry e)
        {
            switch (e.What)
            {
                case What.Queue: return building.Queue > 0;
                case What.Settle: return building.Motion == BuildingMotion.Walking || building.Motion == BuildingMotion.Rising;
                default: return true;
            }
        }

        void Dress(Entry e, Vector3 at, float tall, float scale, Vector3 eyes, Vector3 look, bool high, float dt)
        {
            TeamState player = field.Sim.Player;
            float letters = 0.0155f * scale;
            string name = "", price = ""; Color32 priceColor = Paint.Gold; bool grey = false, poor = false;
            float ring = 1; Color32 color = Paint.Gold;
            switch (e.What)
            {
                case What.Unit:
                    name = Facts.NameOf(e.Unit);
                    if (Facts.AgeOf(e.Unit) > player.Age) { price = Facts.NameOfAge(Facts.AgeOf(e.Unit)); grey = true; }
                    else
                    {
                        price = field.Price(e.Unit);
                        poor = !field.Affords(e.Unit);
                        if (!poor && player.Population >= player.PopulationCap) { poor = true; price = "No room"; }
                    }
                    break;
                case What.Age:
                    AgeRule next = Rules.AgeCost(player.Age + 1);
                    name = next.Name;
                    if (player.AgeProgress > 0) { price = Mathf.RoundToInt(player.AgeProgress * 100) + " %"; ring = player.AgeProgress; }
                    else { price = Field.Price(next.Food, 0, next.Gold); poor = player.Food < next.Food || player.Gold < next.Gold; }
                    break;
                case What.Banner: name = "The banner"; price = player.BannerUp ? "take it down" : "plant it"; priceColor = Paint.White; break;
                case What.Walk: name = building.Moves ? "Another way" : "Walk"; price = "show the way"; priceColor = Paint.White; color = Paint.Leaf; break;
                case What.Tribe: name = "All together"; price = "the whole tribe"; priceColor = Paint.White; color = Paint.Leaf; break;
                case What.Settle: name = "Settle"; price = "here"; priceColor = Paint.White; color = Paint.Leaf; break;
                case What.Rally: name = "Meet here"; price = "take it"; priceColor = Paint.White; break;
                case What.Queue:
                    name = building.Queue + (building.Queue == 1 ? " in training" : " waiting"); price = "take one back"; priceColor = Paint.White;
                    ring = building.TrainProgress; color = Paint.Heal;
                    break;
            }
            if (e.Model != null)
            {
                e.Model.transform.position = at;
                e.Model.transform.localScale = Vector3.one * (tall / e.ModelHeight);
                Quaternion turn = Quaternion.LookRotation(-look);
                e.Model.transform.rotation = e.What == What.Unit ? turn * Quaternion.Euler(0, Mathf.Sin(field.Clock * 0.8f + (int)e.Unit) * 25, 0) : Quaternion.LookRotation(look);
                if (e.What == What.Unit) field.S.Art.SetUnitAnimation(e.Model, e.Item.Hovered ? Activity.Walk : Activity.Idle, Mathf.Repeat(field.Clock * 0.6f, 1), Team.Player, 0);
                ShaderNames.SetLook(e.Model, e.Item.Hovered ? 0.6f : 0.15f, grey ? 0.95f : poor ? 0.6f : 0, Color.white);
            }
            Vector3 up = field.S.Rig.Head.up, side = field.S.Rig.Head.right;
            float r = tall * 0.62f;
            Color32 c = grey ? Paint.Grey : poor ? Paint.Red : color;
            field.Air.Plane(at, new Vector3(side.x, 0, side.z).normalized * r, look * r, c.With(0.7f), Mark.Ring, ring, 0.84f, 0.5f);
            if (e.What == What.Settle)
            {
                field.Air.Plane(e.Item.At, side * tall * 0.42f, up * tall * 0.42f, Paint.Leaf.With(0.95f), Mark.Ring, 1, 0.7f, 0.5f);
                field.Air.Plane(e.Item.At, side * tall * 0.16f, up * tall * 0.16f, Paint.Leaf.With(0.95f), Mark.Spot, 0, 0, 0.6f);
            }
            if (e.What == What.Queue)
            {
                field.Air.Plane(e.Item.At, side * tall * 0.42f, up * tall * 0.42f, Paint.Heal.With(0.95f), Mark.Ring, ring, 0.7f, 0.5f);
                field.Air.Plane(e.Item.At, side * tall * 0.2f, up * tall * 0.04f, Paint.White.With(0.9f), Mark.Solid);
            }
            e.Name.SetHeight(letters); e.Price.SetHeight(letters * 0.82f);
            e.Name.Set(name); e.Price.Set(price); e.Price.Tint(poor ? Paint.Red : grey ? Paint.Soft : priceColor);
            bool big = e.Item.Hovered || e.What == What.Queue || entries.Count <= 2;
            float step = high ? letters * 3.6f : 0;
            e.Name.T.position = at + Vector3.up * (tall + letters * 3.1f + step); e.Name.Face(eyes);
            e.Name.Fade(big ? 1 : 0.8f);
            e.Price.T.position = at + Vector3.up * (tall + letters * 1.4f + step); e.Price.Face(eyes);
            e.Name.Plate(field.Air, 0.5f); e.Price.Plate(field.Air, 0.5f);
        }

        void TickFlag()
        {
            IHand hand = field.Hand(flagSide);
            if (!hand.Tracked) { DropFlag(); return; }
            flagGood = finder.Spot(hand, out V2 p, out _) && field.Sim.Map.Walkable(p);
            flag.SetActive(true);
            if (flagGood)
            {
                flagAt = p;
                flag.transform.position = field.S.World.ToWorld(p); flag.transform.localScale = Vector3.one * 3.2f;
                field.Marks.OnGround(p, 1.4f, Paint.Gold.With(0.9f), Mark.Ring, 1, 0.8f, 0.5f);
                if (flagFor == What.Banner) field.Marks.OnGround(p, Rules.BannerRadius, Paint.Gold.With(0.8f), Mark.Ring, 1, 0.955f, 0.6f);
                if (flagFor == What.Walk || flagFor == What.Tribe)
                {
                    field.Marks.OnGround(p, building.Size * 0.6f, Paint.Leaf.With(0.8f), Mark.Ring, 1, 0.9f, 0.5f);
                    field.Marks.LineOnGround(building.Pos, p, 0.45f, -field.Clock * 3, Paint.Leaf.With(0.8f), 0.4f);
                    if (flagFor == What.Tribe) field.Marks.OnGround(building.Pos, Rules.VillageRadius, Paint.Leaf.With(0.5f), Mark.Ring, 1, 0.98f, 0.5f);
                }
            }
            else { flag.transform.position = hand.PinchPoint - Vector3.up * 0.05f * field.Scale; flag.transform.localScale = Vector3.one * 0.07f * field.Scale; }
            if (hand.PinchHeld) return;
            if (flagGood && hand.PinchUp)
            {
                if (flagFor == What.Banner) people.PlantBanner(flagAt, flagSide);
                else if (flagFor == What.Rally) field.Order(new Command { Type = CommandType.SetRally, Target = building.Id, Point = flagAt }, flagSide);
                else field.Order(new Command { Type = CommandType.MoveBuilding, Target = building.Id, Point = flagAt, Count = flagFor == What.Tribe ? 2 : 1 }, flagSide);
                field.S.Audio.Play("ui.drop", flag.transform.position);
            }
            DropFlag();
        }
    }
}
