// What each people does with the hands (DESIGN.md 11.1). The gestures come from CM.Player (IPeopleHands); here they get their meaning.
//   Hearthfolk  a fist held high is the pole of the banner: everybody near it gathers. It can also be planted (panel of the Hall).
//   Liraen      a closed hand turned over lets seeds fall. A closed hand pulled up sharply wakes a tree, or gets a house up on its roots.
//   Dorrim      one finger on the ground draws a tunnel. The fist or flat hand that comes down puts the ready building into the ground.
//   Gorrak      a warrior who is let go while the hand moves quickly flies, and the chosen ones near him jump after him.
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.Battle
{
    internal sealed class PeopleWork
    {
        const float BannerEvery = 0.25f, BannerStep = 1.5f;             // s, m
        const float SeedPause = 0.25f, TreeReach = 4.5f, ThrowReach = 14; // s, m, m
        const float SlowThrow = 1.2f, FarThrow = 3.6f, NearThrow = 9;   // real m/s, real m/s, m
        public const float StampLow = 0.45f;                            // real m over the ground: the ready building shows where it would stand

        readonly Field field; readonly Finder finder; readonly LandTool tool; readonly Passages passages;
        readonly HandWork left, right;
        readonly Label words;

        // banner
        Side? bannerSide; float bannerWait; V2 bannerSent; GameObject pole, inHand;
        // seeds
        float seedWait; V2 lastSeed; bool pouring;
        // tunnel
        Side? digSide; V2 digFrom, digTo; float digLost;
        // stamp
        GameObject ghost; BuildingKind ghostKind; float stampPause; public V2 StampAt; public bool Aiming; public int Turns;

        // For tests: how often each gesture gave an order.
        public int Banners, Seeds, Woken, Tunnels, Stamps, Throws;

        public PeopleWork(Field field, Finder finder, LandTool tool, Passages passages, HandWork left, HandWork right)
        {
            this.field = field; this.finder = finder; this.tool = tool; this.passages = passages; this.left = left; this.right = right;
            words = new Label(field.Root, 1, Paint.White); words.Show(false);
        }

        /// This hand draws, sows or holds the banner: it does nothing else.
        public bool Uses(Side side) => bannerSide == side || digSide == side;
        public bool Digging => digSide != null;
        public bool HoldsBanner => bannerSide != null;

        HandWork WorkOf(Side side) => side == Side.Left ? left : right;
        /// Nothing is in this hand and no menu uses it.
        bool Free(Side side) { HandWork w = WorkOf(side); return field.Hand(side).Tracked && !w.TakenByMenu && (w.State == HandWork.Doing.Nothing || w.State == HandWork.Doing.Busy); }

        static readonly Side[] Both = { Side.Left, Side.Right };

        public void Tick(float dt, float time)
        {
            words.Show(false);
            Race race = field.Race;
            if (race == Race.Hearthfolk) Banner(dt);
            IPeopleHands hands = field.People;
            if (field.Sim.Result != MatchResult.Running) { EndDig(); HideGhost(); return; }
            switch (race)
            {
                case Race.Liraen: if (hands != null) { Sow(hands, dt); Wake(hands); } break;
                case Race.Dorrim: Dig(hands, dt); Stamp(hands, dt); break;
                case Race.Gorrak: Aim(); Fallen(dt); break;
            }
        }

        /// What the hand has begun ends here without an order. A banner in the hand is put down by the next picture.
        public void LetGo() { pouring = false; EndDig(); HideGhost(); words.Show(false); }

        public void Clear()
        {
            bannerSide = null; flown = 0; pouring = false; EndDig(); HideGhost(); words.Show(false);
            if (pole != null) Things.Remove(pole); if (inHand != null) Things.Remove(inHand);
            pole = inHand = null;
        }

        void Say(V2 at, float up, string text, Color32 color)
        {
            Vector3 over = field.S.World.ToWorld(at) + Vector3.up * up;
            words.Show(true); words.Set(text); words.Tint(color); words.T.position = over; words.SetHeight(Label.Size(over, field.Eyes, 0.95f)); words.Face(field.Eyes); words.Plate(field.Air);
        }

        // ---- Hearthfolk: the banner ----

        /// Planted from the panel of the Hall: it stays there until it is taken down.
        public void PlantBanner(V2 at, Side side) => Raise(at, true, side);
        public void TakeDown(Side side) => Raise(field.Sim.Player.Banner, false, side);

        void Raise(V2 at, bool up, Side side)
        {
            field.Order(new Command { Type = CommandType.RaiseBanner, Point = at, Count = up ? 1 : 0 }, side);
            bannerSent = at; bannerWait = BannerEvery; Banners++;
        }

        void Banner(float dt)
        {
            TeamState p = field.Sim.Player;
            bannerWait -= dt;
            Side? now = null; V2 at = default;
            if (field.People != null && field.Sim.Result == MatchResult.Running)
                foreach (Side side in Both)
                    if ((bannerSide == side || bannerSide == null && Free(side)) && field.Hand(side).Tracked && field.People.BannerHeld(side, out Vector3 point)) { now = side; at = field.S.World.ToSim(point); break; }
            if (now != null)
            {
                IHand hand = field.Hand(now.Value);
                if (bannerSide == null) { Raise(at, true, now.Value); hand.Pulse(0.8f, 0.2f); }
                else if (bannerWait <= 0 && (at - bannerSent).Length > BannerStep) Raise(at, true, now.Value);
                if (inHand == null) { inHand = field.S.Art.Create("prop.banner", field.Root); inHand.transform.localScale = Vector3.one * Fit(inHand, 0.34f * field.Scale); }
                Quaternion turn = Quaternion.LookRotation(Vector3.ProjectOnPlane(field.S.Rig.Head.forward, Vector3.up).normalized, Vector3.up) * Quaternion.Euler(0, 0, Mathf.Sin(field.Clock * 2.2f) * 4);
                inHand.transform.SetPositionAndRotation(hand.Palm.position - Vector3.up * 0.1f * field.Scale, turn);
            }
            else if (bannerSide != null)
            {
                Raise(bannerSent, false, bannerSide.Value);
                field.S.Audio.Play("ui.drop", field.Hand(bannerSide.Value).Palm.position, 0.5f);
            }
            bannerSide = now;
            if (now == null && inHand != null) { Things.Remove(inHand); inHand = null; }

            bool stands = p.BannerUp && bannerSide == null;
            if (stands && pole == null) { pole = field.S.Art.Create("prop.banner", field.Root); pole.transform.localScale = Vector3.one * Fit(pole, 6.5f); }
            if (pole != null && pole.activeSelf != stands) pole.SetActive(stands);
            if (stands) pole.transform.position = field.S.World.ToWorld(p.Banner);
            if (!p.BannerUp || field.S.Rig.Level == ViewLevel.Sky) return;
            float breath = 0.55f + 0.2f * Mathf.Sin(field.Clock * 3);
            field.Marks.OnGround(p.Banner, Rules.BannerRadius, Paint.Gold.With(breath), Mark.Ring, 1, 0.955f, 0.6f, 0.24f);
            field.Marks.OnGround(p.Banner, Rules.BannerRadius, Paint.Gold.With(0.22f), Mark.Area, 0.5f, 0.4f, 0.4f, 0.2f);
        }

        /// The scale that makes a model this high.
        static float Fit(GameObject go, float height)
        {
            float top = 0;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, r.bounds.max.y - go.transform.position.y);
            return height / Mathf.Max(0.05f, top / Mathf.Max(1e-4f, go.transform.lossyScale.y));
        }

        // ---- Liraen: seeds and trees ----

        void Sow(IPeopleHands hands, float dt)
        {
            seedWait -= dt;
            bool falls = false;
            foreach (Side side in Both)
            {
                if (!Free(side) || !hands.SeedFalls(side, out Vector3 point)) continue;
                falls = true;
                V2 at = field.S.World.ToSim(point);
                IHand hand = field.Hand(side);
                Vector3 palm = hand.Palm.position;
                float fall = Mathf.Max(1, palm.y - point.y);
                // Seeds are small lights that fall from the hand to the ground.
                field.Effects.Burst(palm - Vector3.up * 0.03f * field.Scale, Paint.Leaf, 1, 0.02f * field.Scale, 0.0055f * field.Scale, Mathf.Sqrt(2 * fall / 14f), 14, 0.7f);
                bool good = Seed.Free(field, at);
                field.Marks.OnGround(at, 1.6f, (good ? Paint.Leaf : Paint.Grey).With(0.8f), Mark.Ring, 1, 0.8f, 0.5f);
                Say(at, 3, Rules.SeedWood + " wood", field.Sim.Player.Wood >= Rules.SeedWood ? Paint.Leaf : Paint.Red);
                if (seedWait > 0 || !good || pouring && (at - lastSeed).Length < LandTool.SeedEvery) continue;
                if (pouring && field.Sim.Player.Wood < Rules.SeedWood) continue;       // said once for each handful
                field.Order(new Command { Type = CommandType.PlantTree, Point = at }, side);
                lastSeed = at; seedWait = SeedPause; pouring = true; Seeds++;
            }
            if (!falls) pouring = false;
        }

        void Wake(IPeopleHands hands)
        {
            foreach (Side side in Both)
            {
                if (!Free(side) || !hands.PulledUp(side, out Vector3 point)) continue;
                V2 at = field.S.World.ToSim(point);
                NodeState tree = finder.NodeNear(at, TreeReach, ResourceKind.Wood);
                BuildingView house = field.Buildings.At(at, 0.5f);
                if (house != null && house.Team == Team.Player && house.Finished && Facts.Walks(house.Kind) && (tree == null || (tree.Pos - at).Length > 1.5f))
                {
                    field.Hand(side).Pulse(1, 0.2f);
                    tool.Lead(house, side);
                    Woken++;
                    continue;
                }
                if (tree == null) continue;                     // a hand that only went up
                field.Order(new Command { Type = CommandType.WakeTree, Target = tree.Id, Point = tree.Pos }, side);
                field.Hand(side).Pulse(1, 0.25f);
                Woken++;
            }
        }

        // ---- Dorrim: tunnels ----

        void Dig(IPeopleHands hands, float dt)
        {
            bool drawn = false; V2 at = default;
            if (hands != null)
                foreach (Side side in Both)
                {
                    if (digSide != null && digSide != side || digSide == null && !Free(side)) continue;
                    if (!field.Hand(side).Tracked || !hands.FingerDraws(side, out Vector3 point)) continue;
                    at = field.S.World.ToSim(point); drawn = true;
                    if (digSide == null) { digSide = side; digFrom = at; field.S.Audio.Play("ui.path", point, 0.6f); field.Hand(side).Pulse(0.3f, 0.04f); }
                    break;
                }
            if (digSide == null) return;
            if (drawn) { digTo = at; digLost = 0; } else digLost += dt;
            // A finger that trembles leaves the ground for a moment: that is not yet the end of the line.
            float length = (digTo - digFrom).Length;
            LandTool.Tunnel(field, digFrom, digTo, length, out string text, out Color32 color, out bool good);
            Say(digTo, 3.5f, text, color);
            if (drawn || digLost < 0.12f) return;
            Side by = digSide.Value;
            EndDig();
            if (length < 3) return;                             // touched the ground only
            if (!good && length < Rules.TunnelMin) { field.Refuse(by, "Too short"); return; }
            if (!good && length > Rules.TunnelMax) { field.Refuse(by, "Too long"); return; }
            field.Order(new Command { Type = CommandType.DigTunnel, Path = new[] { digFrom, digTo }, Point = digFrom, Direction = digTo }, by);
            field.Hand(by).Pulse(0.5f, 0.1f);
            Tunnels++;
        }

        void EndDig() { digSide = null; digLost = 0; }
        public bool Digs(Side side) => digSide == side;

        /// A quick push of the drawing hand: wind when there is no real line yet, otherwise the line goes on.
        public bool KeepsWind(Side side)
        {
            if (digSide != side) return false;
            if ((digTo - digFrom).Length >= Rules.TunnelMin) return true;
            EndDig();
            return false;
        }

        // ---- Dorrim: buildings that are stamped into the ground ----

        bool Ready => field.Race == Race.Dorrim && field.Sim.Player.Preparing && field.Sim.Player.PrepareProgress >= 1;

        void Stamp(IPeopleHands hands, float dt)
        {
            stampPause -= dt;
            Aiming = false;
            if (!Ready || hands == null) { HideGhost(); return; }
            // The lowest free hand shows where it would stand.
            Side? low = null; float most = StampLow * field.Scale;
            foreach (Side side in Both)
            {
                if (!Free(side)) continue;
                IHand hand = field.Hand(side);
                if (Finder.HasPlace(hand))
                {
                    V2 below = field.S.World.ToSim(hand.Palm.position);
                    float high = hand.Palm.position.y - field.S.World.ToWorld(below).y;
                    if (high < most) { most = high; low = side; StampAt = below; }
                }
                if (hands.StampDown(side, out Vector3 point)) { Strike(side, field.S.World.ToSim(point)); return; }
            }
            if (low == null) { HideGhost(); return; }
            Aiming = true;
            Quaternion q = field.Hand(low.Value).Palm.rotation;
            Vector3 way = Vector3.ProjectOnPlane(q * Vector3.forward, Vector3.up);
            if (way.sqrMagnitude > 0.2f) Turns = Mathf.RoundToInt(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg / 90) & 3;
            BuildingKind kind = field.Sim.Player.Prepared;
            V2 place = Rules.Snap(kind, StampAt);
            bool good = field.Sim.Map.CanPlace(kind, place, Turns) && !field.Buildings.Overlaps(place, Facts.SizeOf(kind));
            if (ghost == null || ghostKind != kind)
            {
                HideGhost();
                ghostKind = kind; ghost = field.S.Art.Create(ArtIds.Building(kind, field.Sim.Player.Age), field.Root); ghost.name = "Ghost";
            }
            Vector3 at = field.S.World.ToWorld(place);
            ghost.transform.SetPositionAndRotation(at + Vector3.up * 0.15f, Quaternion.Euler(0, Turns * 90, 0));
            ShaderNames.SetLook(ghost, good ? 0.4f + 0.2f * Mathf.Sin(field.Clock * 7) : 0.1f, good ? 0 : 0.6f, good ? new Color(1.15f, 0.95f, 0.75f) : new Color(1.4f, 0.45f, 0.4f));
            BuildPalm.Square(field, place, Facts.SizeOf(kind) * 0.5f, (good ? Paint.Copper : Paint.Red).With(0.95f));
            // In front of the house, because the hand hangs over it.
            V2 near = field.S.World.ToSim(field.Eyes) - place; near = near.Length < 0.1f ? new V2(0, -1) : near * (1 / near.Length);
            Say(place + near * (Facts.SizeOf(kind) * 0.75f + 1), 1, good ? "Stamp!" : "No place here", good ? Paint.Copper : Paint.Warm);
        }

        void Strike(Side side, V2 point)
        {
            if (stampPause > 0) return;
            stampPause = 0.5f;
            field.Order(new Command { Type = CommandType.StampBuilding, Point = Rules.Snap(field.Sim.Player.Prepared, point), QuarterTurns = Turns }, side);
            field.Hand(side).Pulse(1, 0.25f);
            Stamps++;
            HideGhost();
        }

        /// Asked by Powers before a meteor falls. With a ready building in the hand the fist always means the building.
        public bool TakesFist(Side side, V2 at)
        {
            if (!Ready) return false;
            Strike(side, at);
            return true;
        }

        void HideGhost() { if (ghost != null) Things.Remove(ghost); ghost = null; }

        // ---- Gorrak: thrown warriors ----

        /// Where they would land with this speed of the hand. They fly from where they stand, never farther than the rules allow.
        public static V2 Landing(V2 from, V2 hand, Vector3 speed)
        {
            var flat = new V2(speed.x, speed.z);
            float l = flat.Length;
            if (l < 0.05f) return hand;
            float part = Mathf.InverseLerp(SlowThrow, FarThrow, speed.magnitude);
            V2 to = hand + flat * (Mathf.Lerp(NearThrow, Rules.ThrowMax, part) / l), d = to - from;
            if (d.Length > Rules.ThrowMax) to = from + d * (Rules.ThrowMax / d.Length);
            return new V2(Mathf.Clamp(to.X, 1, Rules.MapSize - 1), Mathf.Clamp(to.Z, 1, Rules.MapSize - 1));
        }

        /// While a warrior hangs at a quick hand, a ring shows where he would land.
        void Aim()
        {
            foreach (Side side in Both)
            {
                HandWork w = WorkOf(side);
                if (w.State != HandWork.Doing.Holding || w.Held == null || Facts.Alone(w.Held.Kind) || Facts.Big(w.Held.Kind)) continue;
                Vector3 speed = field.Hand(side).PalmSpeedReal;
                if (speed.magnitude < SlowThrow) continue;
                V2 to = Landing(w.LiftedAt, field.S.World.ToSim(field.Hand(side).PinchPoint), speed);
                field.Marks.OnGround(to, Rules.ThrowRadius, Paint.Fire.With(0.8f), Mark.Area, 1, 0.8f, 0.5f, 0.25f);
            }
        }

        /// The simulation did not let him fly (tired, no place there): he may not hang in the air, so he is put down where he was.
        void Fallen(float dt)
        {
            if (flown == 0) return;
            flownFor += dt;
            if (flownFor < 0.25f) return;
            int id = flown; flown = 0;
            UnitView v = field.Units.Find(id);
            if (v != null && v.Alive && v.Activity == Activity.Held && !v.Held) field.Order(new Command { Type = CommandType.Drop, Units = new[] { id }, Point = flownFrom }, field.LastSide);
        }
        int flown; float flownFor; V2 flownFrom;

        /// Asked by the hand that holds somebody. True = he flies, the hand has nothing to do with him any more.
        public bool Throw(Side side, UnitView held, V2 liftedAt)
        {
            if (field.Race != Race.Gorrak || field.People == null || held == null || !field.People.Threw(side, out Vector3 speed)) return false;
            if (Facts.Alone(held.Kind) || Facts.Big(held.Kind)) return false;        // beasts and giants are put down, not thrown
            V2 to = Landing(liftedAt, field.S.World.ToSim(field.Hand(side).PinchPoint), speed);
            var ids = new List<int> { held.Id };
            // The chosen ones near him jump after him, the nearest first.
            while (ids.Count < Rules.ThrowMost)
            {
                UnitView best = null; float most = ThrowReach;
                foreach (int id in field.Selected)
                {
                    UnitView v = field.Units.Find(id);
                    if (v == null || !v.There || Facts.Big(v.Kind) || !Facts.Soldier(v.Kind) || ids.Contains(id)) continue;
                    float d = (field.S.World.ToSim(v.Now) - liftedAt).Length;
                    if (d < most) { most = d; best = v; }
                }
                if (best == null) break;
                ids.Add(best.Id);
            }
            field.Order(new Command { Type = CommandType.ThrowUnits, Units = ids.ToArray(), Point = to }, side);
            field.Effects.Fade(to, Rules.ThrowRadius, 1.6f, Paint.Fire.With(0.9f), Mark.Ring, 0, 0.6f);
            field.Hand(side).Pulse(0.9f, 0.12f);
            Throws++;
            flown = held.Id; flownFor = 0; flownFrom = liftedAt;
            return true;
        }
    }
}
