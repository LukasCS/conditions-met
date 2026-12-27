using System.Collections;
using CM.Contracts;
using CM.Core;
using TMPro;
using UnityEngine;

namespace CM.Story
{
    /// S10. Four banners, one for each people. He takes one, and with it the first mission of its campaign.
    /// A people without a mission would stand there too, grey and marked "later" (RaceInfo.Playable).
    internal sealed class RaceStage : ShrineStage
    {
        public const float TakeSeconds = 1.0f;

        sealed class Flag
        {
            public RaceInfo Info;
            public Touchable Touch;
            public Transform Words;
            public TextMeshPro Later;                 // null for a people that can be led now
            public FillRing Ring;
            public float Refused = 9, Up;
            public GameObject Go, Cloth;
        }

        readonly Flag[] flags = new Flag[4];
        Flag taken;
        bool choosing;
        Plate about;                                  // what the people are like, while a hand is at their banner

        public RaceStage(Shared shared) : base(StageIds.Race, shared) { }

        protected override void Prepare()
        {
            KeepYaw();
            if (NeedShrine()) { Shrine.Populate(); Shrine.CallSoldiers(); Shrine.SetFading(0.6f); Shrine.Settle(); }
            Shared.Clear(S);
            S.Rig.InputLocked = false;
            taken = null; choosing = false;
            for (int i = 0; i < flags.Length; i++)
            {
                RaceInfo info = RaceText.All[i];
                float yaw = ShrineSet.Facing + (i - 1.5f) * 25;
                var f = new Flag { Info = info, Go = RaceBanner.Make(info, Root) };
                f.Go.transform.SetPositionAndRotation(Shrine.Centre + Look.Yaw(yaw) * 1.55f, Quaternion.Euler(0, yaw, 0));
                f.Touch = Hands.Add(new Touchable("race." + info.Name.ToLowerInvariant(), f.Go, new Bounds(new Vector3(0, 1.1f, 0), new Vector3(0.46f, 1.1f, 0.12f))) { On = false, Grey = info.Playable ? 0 : 0.72f, Tint = info.Playable ? Color.white : new Color(0.7f, 0.7f, 0.74f) });
                f.Words = new GameObject("Words").transform;
                f.Words.SetParent(Root, false);
                f.Words.position = Shrine.Centre + Look.Yaw(yaw) * 1.5f + Vector3.up * (info.Playable ? 2.00f : 2.05f);
                Look.Face(f.Words, Eyes);
                // Name, kind, campaign, and "later" when nobody can lead them yet.
                Color grey = new Color(0.90f, 0.90f, 0.95f);
                Line(f.Words, info.Name, 0.040f, info.Playable ? new Color(1f, 0.95f, 0.82f) : grey, 0);
                Line(f.Words, info.Kind, 0.023f, info.Playable ? new Color(0.95f, 0.92f, 0.86f) : grey, -0.054f);
                Line(f.Words, info.Campaign, 0.025f, info.Playable ? Look.Gold : grey, -0.099f);
                f.Later = info.Playable ? null : Line(f.Words, RaceText.Later, 0.025f, new Color(0.72f, 0.72f, 0.80f), -0.146f);
                // A dark plate, or the words get lost before the sky and the snow.
                float high = info.Playable ? 0.165f : 0.215f;
                GameObject plate = new Shape().Panel(0.52f, high, new Color(0.012f, 0.010f, 0.030f), new Color(0.022f, 0.018f, 0.055f)).Make("Plate", f.Words, Look.Picture(Color.white), false);
                plate.transform.localPosition = new Vector3(0, 0.038f - high / 2, 0.006f);
                f.Ring = new FillRing(f.Go.transform, 0.16f, Look.Gold.linear);
                f.Ring.Transform.localPosition = new Vector3(0, 1.15f, -0.09f);
                flags[i] = f;
            }
            about = new Plate(Root, Shrine.Centre + Look.Yaw(ShrineSet.Facing) * 1.6f + Vector3.up * 2.28f, Eyes, 1.25f, 0.11f, 0.027f);
        }

        static TextMeshPro Line(Transform parent, string text, float capital, Color colour, float y)
        {
            TextMeshPro t = Look.DarkEdge(Look.Text(parent, text, capital, colour));
            t.transform.localPosition = new Vector3(0, y, 0);
            return t;
        }

        protected override IEnumerator Script()
        {
            foreach (var f in flags) f.Up = 0;
            for (int i = 0; i < flags.Length; i++)
            {
                Flag f = flags[i];
                Beside(Over(0.9f, k => f.Up = Look.Smooth(k)));
                S.Audio.Play("ui.drop", f.Go.transform.position, 0.6f);
                yield return 0.25f;
            }
            yield return 0.9f;
            yield return She("g.race", 0.3f);
            yield return Choose();
        }

        IEnumerator Choose()
        {
            foreach (var f in flags) f.Touch.On = true;
            foreach (var f in flags) if (f.Info.Playable) f.Touch.Hint = 0.3f;
            choosing = true;
            yield return (System.Func<bool>)(() => taken != null);
            choosing = false;
            foreach (var f in flags) { f.Touch.On = false; f.Touch.Hint = 0; }
            S.Run.Race = taken.Info.Race;
            S.Run.MissionId = Peoples.MissionId(taken.Info.Race, 1);
            S.Audio.Play("horn.age", taken.Go.transform.position, 0.8f);
            yield return 1.0f;
            yield return Over(0.9f, k => { foreach (var f in flags) if (f != taken) f.Up = 1 - Look.Smooth(k); });
            yield return 0.6f;
            yield return Over(0.8f, k => taken.Up = 1 - Look.Smooth(k));
        }

        protected override void Frame()
        {
            Flag near = null;
            foreach (var f in flags)
            {
                Vector3 p = f.Go.transform.position;
                p.y = Shrine.Centre.y - 1.95f * (1 - f.Up);
                f.Go.transform.position = p;
                bool words = f.Up > 0.95f;
                if (f.Words.gameObject.activeSelf != words) f.Words.gameObject.SetActive(words);
                f.Refused += Dt;
                if (choosing && f.Touch.Hover) near = f;
                float held = choosing && f.Info.Playable && f.Touch.HeldBy != null ? f.Touch.HeldFor / TakeSeconds : 0;
                f.Ring.Set(held);
                if (choosing && held >= 1) taken = f;
                if (choosing && !f.Info.Playable && (f.Touch.Pressed || f.Touch.Touched) && f.Refused > 0.8f)
                {
                    f.Refused = 0;
                    S.Audio.Play("ui.refuse", p + Vector3.up, 0.7f);
                }
                // "later" gets bigger for a moment, so the refusal has a reason.
                if (f.Later != null) f.Later.transform.localScale = Vector3.one * (1 + 0.45f * Mathf.Max(0, 1 - f.Refused / 0.8f));
            }
            about.Show(near != null ? near.Info.People : "", Dt);
        }

        /// The talk can be skipped, the choice cannot.
        protected override bool Skipped()
        {
            if (choosing || taken != null) return false;
            foreach (var f in flags) f.Up = 1;
            Shrine.Talk(false);
            GoTo(Choose());
            return false;
        }
    }
}
