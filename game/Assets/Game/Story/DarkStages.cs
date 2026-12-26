using System.Collections;
using CM.Contracts;
using UnityEngine;

namespace CM.Story
{
    /// S6. It gets dark while his thoughts are heard. The room is still there, and PLAY is the last light.
    internal sealed class DarkStage : RoomStage
    {
        Vector3 place;
        bool monitor;
        float closed;

        public DarkStage(Shared shared) : base(StageIds.Dark, shared) { }

        protected override void Prepare()
        {
            bool alone = Shared.Room == null;
            NeedRoom(RoomSet.Years);
            Room.Screen.ShowPlayAgain();
            S.Audio.SetLoop(SoundIds.Muffled, true, 1);
            S.Rig.InputLocked = true;
            if (alone) S.Rig.SetDarkness(0);
            Shared.NeedVeil(S).Cover(Color.black, 0);
            closed = 0;
            // The sight closes around the monitor when he looks about there, otherwise around the place he looks at: never dark too early.
            Vector3 eyes = S.Rig.Head.position, gaze = S.Rig.Head.forward;
            monitor = Vector3.Angle(gaze, Room.Screen.Middle - eyes) < 60;
            place = eyes + gaze * 3;
        }

        protected override IEnumerator Script()
        {
            float since = Age;
            Beside(Dim(0, 0.50f, 4));
            yield return 1f;
            yield return Say("thought.0");
            yield return (System.Func<bool>)(() => Age >= since + 4);
            yield return 0.6f;
            Beat(0.5f);
            yield return 0.9f;
            float line = S.Audio.Say("thought.1");
            Beside(Dim(0.50f, 0.80f, line));
            Beside(Over(line, k => S.Audio.SetLoop("room.rain", k < 1, 0.7f * (1 - k))));
            yield return line;
            Beside(Dim(0.80f, 0.90f, 1.5f));
            yield return 0.6f;
            Beat(0.4f);
            yield return 0.9f;
            yield return Say("thought.2");
            yield return 0.5f;
            Beat(0.6f);                                  // the last one
            yield return 0.4f;
            yield return Dim(0.90f, 1, 1);
        }

        IEnumerator Dim(float from, float to, float seconds) => Over(seconds, k => closed = Mathf.Lerp(from, to, k));

        void Beat(float loud) => S.Audio.Play("room.heart", S.Rig.Head.position, loud);

        protected override void Frame()
        {
            base.Frame();
            Shared.Veil.Close((monitor ? Room.Screen.Middle : place) - S.Rig.Head.position, closed);
        }

        protected override void Leave()
        {
            ReleaseHands();
            foreach (string id in new[] { "room.rain", "room.hum", "amb.valley", SoundIds.Muffled }) S.Audio.SetLoop(id, false);
            Shared.DropRoom();
            S.World.Hide();
            Backdrop.Inside(S, Color.black);
            HideHeroHands(true);
            Shared.Clear(S);                             // the world itself is empty and black now
            S.Rig.InputLocked = false;
        }
    }

    /// S7. The sound, "conditions met", the second and the third line, and every letter becomes a light. The game itself reads the first two aloud.
    internal sealed class LettersStage : StoryStage
    {
        Letters letters;

        public LettersStage(Shared shared) : base(StageIds.Letters, shared) { }

        protected override void Prepare()
        {
            Shared.DropRoom(); Shared.DropShrine(); Shared.DropStars();
            S.World.Hide();
            Backdrop.Inside(S, Color.black);
            HideHeroHands(true);
            S.Rig.InputLocked = true;
            Shared.Clear(S);
        }

        protected override IEnumerator Script()
        {
            letters = new Letters(S, Root);
            Beside(ReadAloud("letters.1"));
            yield return letters.First(1.7f);
            yield return 2f;
            yield return (System.Func<bool>)(() => Age >= readUntil);
            Beside(ReadAloud("letters.2"));
            yield return letters.Second(2.2f);
            yield return 2f;
            yield return (System.Func<bool>)(() => Age >= readUntil);
            yield return letters.Third(1.6f);
            yield return 4f;
            yield return IntoStars();
        }

        float readUntil;

        /// The sound comes first, then the voice.
        IEnumerator ReadAloud(string line)
        {
            readUntil = float.MaxValue;
            yield return Letters.VoiceAfter;
            readUntil = Age + S.Audio.Say(line);
        }

        IEnumerator IntoStars()
        {
            var stars = Shared.Stars = new GlowPoints(null, true);
            stars.Go.name = "First stars";
            stars.Go.transform.position = S.Rig.Head.position;
            letters.IntoLights(stars);
            yield return Over(0.9f, k => { letters.SetAlpha(1 - k); foreach (var p in stars.All) p.Power = k; });
            letters.SetAlpha(0);
            // They sink and spread: a sky begins.
            var random = new System.Random(17);
            var from = new Vector3[stars.All.Count];
            var to = new Vector3[stars.All.Count];
            Vector3 ahead = Look.Flat(S.Rig.Head.forward);
            float yaw = Look.YawOf(ahead);
            for (int i = 0; i < from.Length; i++)
            {
                from[i] = stars.All[i].At;
                float side = ((float)random.NextDouble() * 2 - 1) * 75, high = 6 + Mathf.Pow((float)random.NextDouble(), 1.4f) * 50, far = 4.5f + (float)random.NextDouble() * 2;
                to[i] = Quaternion.Euler(-high, yaw + side, 0) * Vector3.forward * far;
            }
            yield return Over(3.4f, k =>
            {
                for (int i = 0; i < from.Length; i++)
                {
                    var p = stars.All[i];
                    float mine = Look.Smooth(Mathf.Clamp01(k * 1.35f - 0.35f * i / from.Length));
                    Vector3 drift = Vector3.down * 0.35f * Mathf.Sin(mine * Mathf.PI);      // first down, then out into the sky
                    p.At = Vector3.Lerp(from[i], to[i], mine * mine) + drift;
                    p.Size = Mathf.Lerp(0.04f, 0.055f, mine);
                }
            });
        }

        protected override bool Skipped() { Shared.DropStars(); return true; }

        protected override void Leave()
        {
            letters?.Kill(); letters = null;
            S.Rig.InputLocked = false;
        }
    }
}
