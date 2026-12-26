using System.Collections;
using CM.Contracts;
using UnityEngine;

namespace CM.Story
{
    /// What S1 to S6 share: the room, the seat, the eyes at the height of a man in his chair.
    internal abstract class RoomStage : StoryStage
    {
        const float SeatedEyes = 1.18f, StandingEyes = 1.66f;
        protected RoomSet Room;

        protected RoomStage(string id, Shared shared) : base(id, shared) { }

        protected void NeedRoom(float years)
        {
            bool made = Shared.Room == null;
            Room = Shared.NeedRoom(S);
            Shared.DropStars();
            HideHeroHands(false);
            if (made || !Mathf.Approximately(Room.YearsNow, years)) { Room.SetYears(years); Room.Settle(); }
            if (!made) return;
            // The first scene in the room, or a scene that was started alone: the player is put into the chair in the dark.
            S.Rig.SetDarkness(1);
            Sit(Room.YawTo(Room.ChairFloor, Id == StageIds.Room ? "room.photo" : "room.monitor"));
            if (Id != StageIds.Room) Shared.Clear(S);
            S.Audio.SetLoop("room.rain", true, 0.7f);
        }

        protected void Sit(float yaw)
        {
            PlaceEyes(Room.ChairFloor, yaw, SeatedEyes);
            Room["room.chair"].transform.rotation = Quaternion.Euler(0, yaw, 0);
        }

        protected override void Frame() => TurnChair();

        /// It is a swivel chair: it turns with the man in it, so its back is never between him and the thing he looks at.
        void TurnChair()
        {
            Transform chair = Room["room.chair"].transform;
            Vector3 off = S.Rig.Head.position - chair.position;
            off.y = 0;
            if (off.magnitude > 0.45f) return;
            const float free = 30;
            float to = Mathf.DeltaAngle(chair.eulerAngles.y, Look.YawOf(S.Rig.Head.forward));
            if (Mathf.Abs(to) > free) chair.rotation = Quaternion.Euler(0, chair.eulerAngles.y + (to - Mathf.Sign(to) * free) * (1 - Mathf.Exp(-Dt * 5)), 0);
        }
        protected void Stand(Vector3 floor, float yaw) => PlaceEyes(floor, yaw, StandingEyes);

        /// Human scale keeps the real height of the head, so the floor of the player is moved instead: a standing player also
        /// sits in the chair, and a seated player also stands at the fridge.
        void PlaceEyes(Vector3 floor, float yaw, float eyes)
        {
            float real = (S.Rig.Head.position.y - S.Rig.Root.position.y) / S.Rig.Scale;
            if (real < 0.5f || real > 2.3f) real = S.Settings.Seated ? SeatedEyes : StandingEyes;      // the head is not known yet
            floor.y = Mathf.Clamp(eyes - real, -0.8f, 0.9f);
            S.Rig.Blink(floor, yaw, ViewLevel.Human);
        }

        protected float HeadYaw => Look.YawOf(S.Rig.Head.forward);
        protected bool Faces(string id, float within) =>
            Mathf.Abs(Mathf.DeltaAngle(HeadYaw, Room.YawTo(S.Rig.Head.position, id))) < within;
    }

    /// S1. The room, the photo, the letter, the chair turns.
    internal sealed class RoomStage1 : RoomStage
    {
        Touchable photo, letter, desk;
        Vector3 pullFrom;
        
        bool pulled;

        public RoomStage1(Shared shared) : base(StageIds.Room, shared) { }

        protected override void Prepare()
        {
            Shared.DropRoom();
            Shared.Veil?.Cover(Color.black, 0);
            S.Audio.SetLoop(SoundIds.Muffled, false);
            ReleaseHands();
            NeedRoom(0);
            Room.SetDay(0); Room.Screen.ShowOff();
            S.Rig.InputLocked = true;
            pulled = false;
            // The chair is turned away from the desk, with him in it.
            S.Audio.SetLoop("room.hum", true, 0.6f);
            photo = Hands.Add(new Touchable("room.photo", Room["room.photo"]) { CanTake = true });
            letter = Hands.Add(new Touchable("room.letter", Room["room.letter"]) { CanTake = true, On = false });
            desk = Hands.Add(new Touchable("room.desk", Room["room.desk"]) { On = false });
        }

        protected override IEnumerator Script()
        {
            yield return 0.8f;
            Beside(Over(3.2f, k => S.Rig.SetDarkness(1 - Look.Smooth(k))));
            yield return 2.4f;
            yield return WaitFor(() => photo.WasTouched, photo);
            photo.Hint = 0.12f;
            yield return 2f;                                  // he is silent
            yield return Say("n.photo", 1.6f);
            photo.Hint = 0;

            letter.On = true;
            yield return WaitFor(() => letter.WasTouched, letter);
            letter.Hint = 0.12f;
            yield return 0.8f;
            yield return Say("n.school", 0.8f);
            letter.Hint = 0;

            // The chair can turn now: snap turn, or take the edge of the desk and pull.
            S.Rig.InputLocked = false;
            desk.On = true;
            yield return WaitFor(() => pulled || Faces("room.monitor", 42), desk, 0.35f);
            desk.On = false;
            yield return 0.5f;
            yield return Say("n.sit", 0.8f);
        }

        protected override void Frame()
        {
            if (desk.On && desk.HeldBy != null)
            {
                Vector3 p = desk.HeldBy.PinchPoint;
                if (desk.Pressed) pullFrom = p;
                // A pull of ten centimetres, or just holding on for a moment (a ray from far away pulls by itself).
                if (Vector3.Distance(p, pullFrom) > 0.1f || desk.HeldFor > 0.4f)
                {
                    pulled = true;
                    desk.On = false;
                    Sit(Room.YawTo(Room.ChairFloor, "room.monitor"));
                }
            }
            base.Frame();
        }

        protected override void Leave()
        {
            // Things that he still holds go back to their places.
            foreach (var t in new[] { photo, letter }) { t.Go.transform.localPosition = t.HomeAt; t.Go.transform.localRotation = t.HomeTurn; }
            S.Rig.SetDarkness(0);
            S.Rig.InputLocked = false;
        }
    }

    /// S2. Six clicks, ten years. The player stays, the room changes around him.
    internal sealed class TenYearsStage : RoomStage
    {
        const float YearSeconds = 2.4f, NextClickAfter = 2.0f;      // every change of light takes at least 0.8 s
        Touchable mouse;
        int clicks;
        bool yearsTold;
        float day, dayUntil;

        public TenYearsStage(Shared shared) : base(StageIds.TenYears, shared) { }

        protected override void Prepare()
        {
            NeedRoom(0);
            clicks = 0; day = 0; dayUntil = -1; yearsTold = false;
            S.Audio.SetLoop("room.hum", true, 0.6f);
            mouse = Hands.Add(new Touchable("room.mouse", Room["room.mouse"]));
            // The desk is where the hand looks for the mouse, so a click near it counts as well.
            mouse.Local.Expand(new Vector3(0.06f, 0.05f, 0.06f));
        }

        protected override IEnumerator Script()
        {
            yield return WaitFor(() => mouse.Hover || mouse.WasTouched, mouse);
            Room.Screen.ShowTitle();
            yield return 1.6f;

            Beside(TellTheYears());
            for (clicks = 0; clicks < RoomSet.Years;)
            {
                yield return WaitFor(() => mouse.WasPressed, mouse, 0.4f, clicks == 0 ? GoesOnAfter : 12);      // one early click is kept
                mouse.WasPressed = false;
                mouse.Hint = 0;
                clicks++;
                S.Audio.Play("room.click", mouse.Middle, 1);
                if (mouse.HeldBy != null) mouse.HeldBy.Pulse(0.5f, 0.05f);
                Room.Screen.ShowBattle(clicks);
                Beside(YearGoesBy(Room.YearsNow, clicks));
                yield return NextClickAfter;
            }
            Room.Screen.ShowChat();
            yield return (System.Func<bool>)(() => yearsTold);
            yield return 0.8f;
            yield return Say("n.strongest", 0.5f);
            yield return 3.0f;
        }

        /// The lines run beside the clicks, one after another, however fast he clicks.
        IEnumerator TellTheYears()
        {
            yield return (System.Func<bool>)(() => clicks >= 2);
            yield return Say("n.years", 0.8f);
            yield return (System.Func<bool>)(() => clicks >= 4);
            yield return Say("n.health", 0.8f);
            yield return (System.Func<bool>)(() => clicks >= 5);
            yield return Say("n.escape");
            yearsTold = true;
        }

        /// Night, day, night, and the things grow. A click in the evening turns the light back to day from where it is, without a jump.
        IEnumerator YearGoesBy(float start, float end)
        {
            dayUntil = Age + YearSeconds / 2;
            yield return Over(YearSeconds, k => { if (Mathf.Approximately(clicks, end)) Room.SetYears(Mathf.Lerp(start, end, k)); });
        }

        protected override void Frame()
        {
            day = Mathf.MoveTowards(day, Age < dayUntil ? 1 : 0, Dt / (YearSeconds / 2));
            Room.SetDay(Look.Smooth(day));
            base.Frame();
        }

        protected override void Leave()
        {
            Room.SetYears(RoomSet.Years);
            Room.Settle();
            Room.SetDay(0);
        }
    }

    /// S3. The update is on the screen. PLAY says "Starting", and he gets thirsty.
    internal sealed class UpdateStage : RoomStage
    {
        Touchable play, mouse;

        public UpdateStage(Shared shared) : base(StageIds.Update, shared) { }

        protected override void Prepare()
        {
            NeedRoom(RoomSet.Years);
            S.Audio.SetLoop("room.hum", false);
            S.Audio.SetLoop("room.rain", true, 0.7f);
            Room.Screen.ShowUpdate(0);
            play = Hands.Add(new Touchable("room.play", Room.Screen.Button, new Bounds(Vector3.zero, new Vector3(0.19f, 0.07f, 0.03f))) { On = false, ShowsLook = false });
            mouse = Hands.Add(new Touchable("room.mouse", Room["room.mouse"]) { On = false });
            mouse.Local.Expand(new Vector3(0.06f, 0.05f, 0.06f));
        }

        protected override IEnumerator Script()
        {
            yield return 1.2f;
            Beside(Over(6.5f, k => Room.Screen.ShowUpdate(k)));
            yield return 1.6f;
            yield return Say("n.update");
            yield return (System.Func<bool>)(() => play.Go.activeInHierarchy);
            play.On = mouse.On = true;
            yield return WaitFor(() => play.WasTouched || mouse.WasPressed, mouse, 0.25f);
            play.On = mouse.On = false;
            S.Audio.Play("room.click", play.Middle, 1);
            Beside(Over(5, k => Room.Screen.ShowStarting(0.35f * Look.Smooth(k))));
            yield return 1.4f;
            yield return Say("n.drink", 0.6f);
        }

        protected override void Frame() { base.Frame(); if (play.On) Room.Screen.HoverButton(play.Hover); }

        protected override void Leave() => Room.Screen.ShowStarting(0.35f);
    }

    /// S4. He gets up and takes the last can out of the fridge.
    internal sealed class DrinkStage : RoomStage
    {
        Touchable fridge, handle, can;

        public DrinkStage(Shared shared) : base(StageIds.Drink, shared) { }

        protected override void Prepare()
        {
            NeedRoom(RoomSet.Years);
            S.Audio.SetLoop("room.hum", false);
            Room.Screen.ShowStarting(0.35f);
            S.Rig.InputLocked = false;
            fridge = Hands.Add(new Touchable("room.fridge", Room["room.fridge"]) { Grey = 0.35f, Tint = new Color(0.88f, 0.84f, 0.78f) });
            var grip = new GameObject("Handle");
            grip.transform.SetParent(Room.FridgeDoor != null ? Room.FridgeDoor : Room["room.fridge"].transform, false);
            grip.transform.position = Room.HandlePlace;
            handle = Hands.Add(new Touchable("room.handle", grip, new Bounds(Vector3.zero, new Vector3(0.09f, 0.32f, 0.09f))) { On = false, ShowsLook = false });
            can = Hands.Add(new Touchable("room.can", Room.Can) { On = false });
        }

        bool AtFridge => Vector3.Distance(Vector3.Scale(S.Rig.Head.position, new Vector3(1, 0, 1)), Room.FridgeFloor) < 0.55f;

        protected override IEnumerator Script()
        {
            yield return 0.3f;
            // Getting up is his own step: he takes the fridge with hand or ray, or pushes the stick, and one blink brings him there.
            // A player who really walks there needs no blink. After a while any closing of the hand is enough. The view never moves by itself.
            float since = Age;
            yield return WaitFor(() => AtFridge || fridge.WasPressed || S.Hands.Move.magnitude > 0.6f || Age - since > GoesOnAfter && Hands.AnyPress, fridge, 0.5f, 0);
            fridge.On = false;
            if (!AtFridge) { Stand(Room.FridgeFloor, Look.YawOf(-Room.FridgeFront)); yield return 0.45f; }

            handle.On = true;
            since = Age;
            yield return WaitFor(() => handle.WasPressed || Age - since > MoreLightAfter && Hands.AnyPress, handle, 0.5f, 0);
            handle.On = false;
            S.Audio.Play("room.fridge", Room.HandlePlace, 1);
            Room.SetFridge(1);
            yield return 0.55f;
            can.On = true;
            since = Age;
            yield return WaitFor(() => can.WasPressed || Age - since > MoreLightAfter && Hands.AnyPress, can, 0.5f, 0);
            IHand hand = can.HeldBy ?? MainHand;
            can.On = false;
            hand.Pulse(0.3f, 0.05f);
            S.Audio.Play("ui.pick", Room.Can.transform.position, 0.5f);
            Room.TakeCan(hand);
        }

        protected override bool Skipped()
        {
            // Skipping is also asking to be there.
            if (!AtFridge) Stand(Room.FridgeFloor, Look.YawOf(-Room.FridgeFront));
            Room.SetFridge(1, true);
            Room.TakeCan(MainHand);
            return true;
        }

        protected override void Leave() => ShaderNames.SetLook(fridge.Go, 0, fridge.Grey, fridge.Tint);
    }

    /// S5. The heart attack. The view is never moved, tilted or shaken: only light, sound and the own hand.
    internal sealed class HeartStage : RoomStage
    {
        // seconds and loudness. The first one is much too loud, then nothing, then they come back uneven.
        static readonly Vector2[] Beats =
        {
            new Vector2(2.0f, 1f), new Vector2(4.0f, 0.75f), new Vector2(4.9f, 0.8f), new Vector2(5.4f, 0.7f), new Vector2(6.7f, 0.85f), new Vector2(7.2f, 0.7f),
            new Vector2(8.7f, 0.9f), new Vector2(9.2f, 0.7f)
        };
        bool down;                                       // he lies on the floor: no beat and no breath after that
        Side canSide;
        float open;
        readonly GhostHand openHand = new GhostHand(Side.Right), openLeft = new GhostHand(Side.Left);

        public HeartStage(Shared shared) : base(StageIds.HeartAttack, shared) { }

        protected override void Prepare()
        {
            NeedRoom(RoomSet.Years);
            if (!Room.CanTaken) { Room.SetFridge(1, true); Room.TakeCan(MainHand); }
            canSide = Room.CanSide;
            open = 0; down = false;
            S.Rig.InputLocked = true;
            Shared.NeedVeil(S).Cover(Color.black, 0);
        }

        protected override IEnumerator Script()
        {
            Beside(Heart());
            Beside(Water());
            yield return 2.7f;
            yield return Say("n.chest");
            Beside(Breath());
            Room.Screen.ShowPlayAgain();                 // the monitor still shows PLAY
            HandView view = HandView.Of(canSide);
            if (view != null) view.Change = OpenFingers;
            Beside(Over(1.1f, k => open = Look.Smooth(k)));
            yield return 0.55f;
            Hand(canSide).Pulse(0.2f, 0.1f);
            Room.DropCan();
            yield return 1.75f;
            S.Audio.Play("room.fall", S.Rig.Root.position, 0.55f);                                  // the knees
            yield return 1.3f;
            down = true;
            S.Audio.Play("room.fall", S.Rig.Root.position + Look.Flat(S.Rig.Head.forward) * 0.5f, 1);   // the floor
            yield return 1.2f;                           // the room can still be seen: it gets dark while he thinks, in S6
        }

        IEnumerator Heart()
        {
            float at = 0;
            foreach (Vector2 b in Beats)
            {
                yield return b.x - at;
                at = b.x;
                if (down) yield break;
                S.Audio.Play("room.heart", S.Rig.Head.position, b.y);
                Hand(canSide).Pulse(b.y, 0.12f);
            }
        }

        IEnumerator Breath()
        {
            for (float gap = 1.3f, loud = 0.9f; loud > 0.25f && !down; gap *= 0.86f, loud -= 0.13f)
            {
                S.Audio.Play("room.breath", S.Rig.Head.position, loud);
                yield return gap;
            }
        }

        IEnumerator Water()
        {
            yield return 3.8f;
            yield return Over(5, k => S.Audio.SetLoop(SoundIds.Muffled, true, k));
        }

        Pose OpenFingers(HandJoint joint, Pose now)
        {
            GhostHand hand = canSide == Side.Left ? openLeft : openHand;
            hand.Set(Hand(canSide).Palm, 0.06f, 0, S.Rig.Scale);
            if (joint == HandJoint.Wrist || joint == HandJoint.Palm) return now;
            Pose to = hand.Joint(joint);
            return new Pose(Vector3.Lerp(now.position, to.position, open), Quaternion.Slerp(now.rotation, to.rotation, open));
        }

        protected override bool Skipped()
        {
            Room.Screen.ShowPlayAgain();
            Room.DropCan();
            open = 1;
            return true;
        }

        /// The room, the rain and the open hand stay for S6.
        protected override void Leave()
        {
            S.Audio.SetLoop(SoundIds.Muffled, true, 1);
            S.Rig.InputLocked = false;
        }
    }
}
