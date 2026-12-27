// Wind, healing and the meteor: the hero fights with his own hands. The gestures come from CM.Player, the effect from the simulation.
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.Battle
{
    internal sealed class Powers
    {
        const float SlowHand = 0.5f, AheadOfCone = 4f, HealAgain = 0.15f;

        sealed class Ready { public V2 Spot, First; public bool Has; public PowerPose Pose; }

        readonly Field field; readonly Finder finder;
        readonly Ready[] ready = { new Ready(), new Ready() };
        float healWait; bool healing; V2 healAt; float healLeft;

        /// The green mark at the wrist was touched: the next still palm heals.
        public bool HealChosen;
        public int WindThrows;                    // for the tutorial
        /// Dorrim. True = the push of this hand belongs to the line it draws. True = the fist puts a building into the ground, no meteor.
        public System.Func<Side, bool> KeepsWind;
        public System.Func<Side, V2, bool> TakesFist;

        public Powers(Field field, Finder finder) { this.field = field; this.finder = finder; }

        bool Can(PowerKind p) => field.Sim.Player.PowerUnlocked[(int)p] && field.Sim.Player.CooldownLeft[(int)p] <= 0;

        public void Tick(float dt, float time, HandWork left, HandWork right)
        {
            if (field.Gestures != null)
            {
                One(Side.Left, left, dt); One(Side.Right, right, dt);
                Heal(dt);
            }
            if (healLeft > 0 && time > 0)
            {
                healLeft -= time;
                field.Effects.Heal(healAt, Rules.HealRadius, time);
                field.Marks.OnGround(healAt, Rules.HealRadius, Paint.Heal.With(0.8f), Mark.Area, 0.7f, 0.8f, 0.6f, 0.22f);
            }
        }

        void One(Side side, HandWork work, float dt)
        {
            IHand hand = field.Hand(side);
            Ready r = ready[(int)side];
            if (!hand.Tracked || work.State == HandWork.Doing.Holding || work.State == HandWork.Doing.Drawing || work.State == HandWork.Doing.Leading || work.TakenByMenu && !work.Digs) { r.Has = false; return; }
            bool flat = hand.Source == HandSourceKind.Mouse;

            // The place is fixed before the push, because a fast hand does not mean the place it flies over.
            if (hand.Pose != r.Pose) { r.Pose = hand.Pose; r.Has = false; }
            bool pose = hand.Pose == PowerPose.OpenPalm || hand.Pose == PowerPose.Fist;
            if (pose && finder.PowerSpot(hand, out V2 now))
            {
                if (!r.Has) { r.Has = true; r.First = now; r.Spot = now; }
                else if (!flat && hand.PalmSpeedReal.magnitude < SlowHand) r.Spot = now;
                if (hand.Pose == PowerPose.OpenPalm && Can(PowerKind.Wind) && !HealChosen && (flat || PalmForward(hand)))
                {
                    V2 way = flat && (now - r.First).Length > 1.5f ? Unit(now - r.First) : Away(hand, r.Spot, flat);
                    field.Marks.ConeOnGround(Tip(r.Spot, way), way, Rules.WindRange, Rules.WindHalfAngle, Paint.Wind.With(0.5f), 0.75f);
                }
                else if (hand.Pose == PowerPose.Fist && Can(PowerKind.Meteor) && !hand.GripHeld)
                    field.Marks.OnGround(r.Spot, Rules.MeteorRadius, Paint.Fire.With(0.55f), Mark.Area, 0.6f, 0.5f, 0.5f, 0.24f);
            }

            if (field.Gestures.WindThrown(side, out Vector3 direction))
            {
                var way = new V2(direction.x, direction.z);
                if (way.Length < 0.05f) way = Away(hand, r.Spot, true);
                way = Unit(way);
                if ((r.Has || finder.PowerSpot(hand, out r.Spot)) && (KeepsWind == null || !KeepsWind(side)))
                {
                    field.Order(new Command { Type = CommandType.CastWind, Point = Tip(r.Spot, way), Direction = way }, side);
                    WindThrows++;
                    hand.Pulse(0.9f, 0.15f);
                }
                r.Has = false;
            }
            if (field.Gestures.MeteorStruck(side, out Vector3 fist))
            {
                if (!r.Has) { if (!finder.PowerSpot(hand, out r.Spot)) r.Spot = field.S.World.ToSim(fist); }
                if (TakesFist == null || !TakesFist(side, r.Spot))
                {
                    field.Order(new Command { Type = CommandType.CastMeteor, Point = r.Spot }, side);
                    hand.Pulse(1f, 0.25f);
                }
                r.Has = false;
            }
        }

        /// The palm looks away from the body, not to the ground: only then the player means wind.
        static bool PalmForward(IHand hand) => Vector3.Dot(hand.Palm.rotation * Vector3.down, Vector3.down) < 0.75f;

        /// The cone begins a little before the place that the hand covers, so the enemies there stand inside it.
        static V2 Tip(V2 spot, V2 way) => spot - way * AheadOfCone;

        static V2 Unit(V2 v) { float l = v.Length; return l < 1e-4f ? new V2(0, 1) : v * (1 / l); }

        V2 Away(IHand hand, V2 spot, bool fromEyes)
        {
            if (!fromEyes && hand.Source == HandSourceKind.TrackedHand)
            {
                Vector3 palm = hand.Palm.rotation * Vector3.down;
                var w = new V2(palm.x, palm.z);
                if (w.Length > 0.3f) return Unit(w);
            }
            V2 d = spot - field.S.World.ToSim(field.Eyes);
            if (d.Length > 0.5f) return Unit(d);
            Vector3 f = field.S.Rig.Head.forward;
            return Unit(new V2(f.x, f.z));
        }

        void Heal(float dt)
        {
            healWait -= dt;
            Side? by = null;
            foreach (Side side in Both)
            {
                if (!field.Gestures.HealHeld(side)) continue;
                HandSourceKind source = field.Hand(side).Source;
                if (HealChosen || source == HandSourceKind.Mouse || source == HandSourceKind.Script) { by = side; break; }
            }
            if (by == null)
            {
                if (!healing) return;
                healing = false; HealChosen = false; healLeft = 0;
                field.Order(new Command { Type = CommandType.CastHeal, Point = healAt, Count = 0 }, field.LastSide);
                return;
            }
            if (!finder.PowerSpot(field.Hand(by.Value), out V2 at)) return;
            if (!healing) { healing = true; healWait = 0; field.Order(new Command { Type = CommandType.CastHeal, Point = at }, by.Value); healAt = at; return; }
            if (healLeft <= 0 || healWait > 0 || (at - healAt).Length < 0.3f) return;
            healWait = HealAgain; healAt = at;
            field.Order(new Command { Type = CommandType.CastHeal, Point = at }, by.Value);
        }
        static readonly Side[] Both = { Side.Left, Side.Right };

        /// The simulation says that a power really worked.
        public void Worked(in SimEvent e)
        {
            Vector3 at = field.S.World.ToWorld(e.Pos);
            switch ((PowerKind)e.A)
            {
                case PowerKind.Wind:
                    float push = e.Value > 0 ? e.Value : field.Sim.Setup.Gift == GiftKind.StormSovereign ? 16 : 8;
                    field.Effects.Wind(e.Pos, e.Pos2, Rules.WindRange, push);
                    field.Mood?.Gust(at, new Vector3(e.Pos2.X, 0, e.Pos2.Z), Rules.WindRange * (push > 10 ? 1.6f : 1));
                    field.S.Audio.Play("power.wind", at);
                    break;
                case PowerKind.Heal:
                    healAt = e.Pos; healLeft = e.Value > 0 ? e.Value : Rules.HealSeconds;
                    field.S.Audio.Play("power.heal", at);
                    break;
                case PowerKind.Meteor: field.Effects.Meteor(e.Pos); break;      // its sound comes with the blow
            }
        }

        public void Clear() { healing = false; HealChosen = false; healLeft = 0; ready[0].Has = ready[1].Has = false; }
    }
}
