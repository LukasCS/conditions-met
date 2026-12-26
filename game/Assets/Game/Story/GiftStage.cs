using System.Collections;
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using TMPro;
using UnityEngine;

namespace CM.Story
{
    /// S9. Seven lights on seven stones. Near a hand each becomes a thing, touched it shows what it does, held for 1.5 s it is his.
    internal sealed class GiftStage : ShrineStage
    {
        public const float TakeSeconds = 1.5f;
        static readonly string[] Colours = { "#BFF4FF", "#E8C24A", "#FF6A4A", "#C9B79A", "#FFD27A", "#F2C14E", "#FFA24E" };

        sealed class Slot
        {
            public GiftInfo Info;
            public Touchable Touch;
            public GameObject Holder, Model;
            public GlowPoints.Point Light;
            public Transform Words;
            public TextMeshPro Name, Effect;
            public FillRing Ring;
            public float Grown, Away = 9, Out;       // Out 0..1: the gift goes out
        }

        readonly Slot[] slots = new Slot[7];
        GiftDemos demos;
        Slot taken;
        bool choosing;

        public GiftStage(Shared shared) : base(StageIds.Gifts, shared) { }

        /// The gift that he holds now and how far the ring is, for tests.
        public float Hold { get; private set; }

        protected override void Prepare()
        {
            KeepYaw();
            bool made = NeedShrine();
            S.Rig.InputLocked = false;
            taken = null; choosing = false; Hold = 0;
            if (made) { Shrine.Populate(); Shrine.CallSoldiers(); Shrine.SetFading(0.6f); Shrine.Settle(); }
            Shared.Clear(S);
            Shrine.Lights.All.Clear();
            // Room for the pictures of the gifts: the soldiers stand a little aside.
            for (int i = 0; i < Shrine.Soldiers.Count; i++)
                Shrine.Soldiers[i].Walk(new[] { ShrineSet.At(172 - i % 3 * 6, 13 + i / 3 * 1.9f) });
            demos = new GiftDemos(S, Root);
            for (int i = 0; i < 7; i++)
            {
                var info = GiftText.All[i];
                var holder = new GameObject("Gift " + (i + 1));
                holder.transform.SetParent(Root, false);
                var slot = new Slot { Info = info, Holder = holder };
                slot.Model = S.Art.Create(ArtIds.Gift(info.Kind), holder.transform);
                slot.Model.SetActive(false);
                slot.Touch = Hands.Add(new Touchable("gift." + (i + 1), holder, new Bounds(Vector3.up * 0.13f, new Vector3(0.2f, 0.28f, 0.2f))) { On = false });
                slot.Light = Shrine.Lights.Add(Vector3.zero, 0.11f, Look.Rgb(Colours[i]), 0);
                slot.Words = new GameObject("Words").transform;
                slot.Words.SetParent(Root, false);
                slot.Name = Look.DarkEdge(Look.Text(slot.Words, info.Name, 0.030f, new Color(1f, 0.95f, 0.82f)));
                slot.Effect = Look.Text(slot.Words, info.Effect, 0.0195f, new Color(0.95f, 0.94f, 0.98f), 0.62f, TextAlignmentOptions.Top);
                Look.DarkEdge(slot.Effect);
                slot.Effect.transform.localPosition = new Vector3(0, -0.030f - 0.5f, 0);
                slot.Words.gameObject.SetActive(false);
                slot.Ring = new FillRing(holder.transform, 0.15f, Look.Gold.linear);
                slots[i] = slot;
            }
        }

        protected override IEnumerator Script()
        {
            Shrine.Kneel(false);
            Shrine.Gaze(() => Eyes);
            Shrine.Offer(true);
            Shrine.RaiseStones(true);
            yield return 1.2f;
            Beside(LightsSettle());
            yield return She("g.gift", 0.2f);
            yield return (System.Func<bool>)(() => Shrine.StonesUp);
            yield return Choose();
        }

        /// The seven lights leave their place behind her and settle on the stones.
        IEnumerator LightsSettle()
        {
            for (int i = 0; i < 7; i++) { Beside(OneLight(i)); yield return 0.3f; }
        }

        IEnumerator OneLight(int i)
        {
            Transform hers = Shrine.HerLight(i + 1);
            Vector3 from = hers != null ? hers.position : Shrine.Ysmere.transform.position + Vector3.up * 2.3f + Look.Yaw(ShrineSet.YsmereYaw + 90) * ((i - 3) * 0.3f);
            if (hers != null) hers.gameObject.SetActive(false);
            yield return Over(1.9f, k =>
            {
                float e = Look.Smooth(k);
                Vector3 to = Rest(i);
                slots[i].Light.At = Shrine.Lights.Go.transform.InverseTransformPoint(Vector3.Lerp(from, to, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 0.5f);
                slots[i].Light.Power = Mathf.Min(1, k * 6);
            });
            S.Audio.Play("letters.tick", Rest(i), 0.6f);
        }

        Vector3 Rest(int i) => Shrine.GiftPlace(i) + Vector3.up * 0.13f;

        IEnumerator Choose()
        {
            choosing = true;
            foreach (var s in slots) s.Touch.On = true;
            yield return (System.Func<bool>)(() => taken != null);
            choosing = false;
            foreach (var s in slots) { s.Touch.On = false; s.Touch.Hint = 0; }
            demos.Stop();
            GiftKind kind = taken.Info.Kind;
            int number = (int)kind - 1;
            S.Audio.Play("level.up", Rest(number), 1);
            S.Hands.Left.Pulse(0.7f, 0.2f); S.Hands.Right.Pulse(0.7f, 0.2f);
            yield return IntoTheHands(number);
            S.Run.Gift = kind;                       // CM.App gives his hands the look of the gift
            yield return 0.8f;
            // The other six go out, one by one.
            for (int i = 0; i < 7; i++)
            {
                if (i == number) continue;
                S.Audio.Play("letters.tick", Rest(i), 0.4f);
                Beside(GoOut(slots[i]));
                yield return 0.42f;
            }
            Shrine.Offer(false);
            yield return 1.0f;
            yield return She("g.own", 0.7f);
            yield return She("g.return", 0.4f);
            for (int i = 0; i < 2; i++)
            {
                Shrine.Rings?.Beat();
                S.Audio.Play("room.heart", Eyes, 0.45f);
                S.Hands.Left.Pulse(0.6f, 0.1f); S.Hands.Right.Pulse(0.6f, 0.1f);
                yield return i == 0 ? 0.75f : 1.8f;
            }
        }

        IEnumerator GoOut(Slot s)
        {
            float power = s.Light.Power;
            yield return Over(0.9f, k => { s.Out = k; s.Light.Power = power * (1 - k); });
        }

        IEnumerator IntoTheHands(int number)
        {
            var sparks = new List<GlowPoints.Point>();
            var random = new System.Random(23);
            var spread = new Vector3[60];
            for (int i = 0; i < spread.Length; i++)
            {
                spread[i] = new Vector3((float)random.NextDouble() - 0.5f, (float)random.NextDouble() - 0.5f, (float)random.NextDouble() - 0.5f);
                sparks.Add(Shrine.Lights.Add(Vector3.zero, 0.022f + 0.02f * (float)random.NextDouble(), Look.Rgb(Colours[number]), 0));
            }
            Beside(GoOut(slots[number]));
            yield return Over(1.7f, k =>
            {
                for (int i = 0; i < sparks.Count; i++)
                {
                    float mine = Mathf.Clamp01(k * 1.6f - 0.6f * i / sparks.Count);
                    Vector3 to = Hand(i % 2 == 0 ? Side.Left : Side.Right).Palm.position, from = Rest(number) + spread[i] * 0.16f;
                    Vector3 p = Vector3.Lerp(from, to, Look.Smooth(mine)) + spread[i] * 0.55f * Mathf.Sin(mine * Mathf.PI);
                    sparks[i].At = Shrine.Lights.Go.transform.InverseTransformPoint(p);
                    sparks[i].Power = Mathf.Sin(mine * Mathf.PI);
                }
            });
            foreach (var p in sparks) Shrine.Lights.All.Remove(p);
        }

        protected override void Frame()
        {
            Hold = 0;
            for (int i = 0; i < 7; i++)
            {
                Slot s = slots[i];
                Touchable t = s.Touch;
                s.Holder.transform.SetPositionAndRotation(Shrine.GiftPlace(i), Quaternion.Euler(0, Look.YawOf(Eyes - Shrine.GiftPlace(i)), 0));
                bool near = choosing && (t.Hover || t.Near < 0.16f || t.HeldBy != null);
                s.Away = near ? 0 : s.Away + Dt;
                bool grown = s.Out <= 0 && s.Away < 1.6f;
                s.Grown = Mathf.MoveTowards(s.Grown, grown ? 1 : 0, Dt / 0.3f);
                float size = Look.Smooth(s.Grown) * (1 - s.Out);
                if (s.Model.activeSelf != size > 0.01f) s.Model.SetActive(size > 0.01f);
                s.Model.transform.localScale = Vector3.one * Mathf.Max(0.01f, size);
                if (choosing)
                {
                    s.Light.At = Shrine.Lights.Go.transform.InverseTransformPoint(Rest(i) + Vector3.up * Mathf.Sin(Age * 1.3f + i) * 0.012f);
                    s.Light.Power = Mathf.Lerp(0.85f + 0.15f * Mathf.Sin(Age * 2 + i * 2), 0.22f, s.Grown);
                }
                bool words = near && s.Out <= 0 || s.Words.gameObject.activeSelf && s.Away < 0.5f && s.Out <= 0 && choosing;
                // Only the words of the last touched gift are shown, so they never lie on each other.
                if (words) foreach (var o in slots) if (o != s && o.Away <= s.Away && System.Array.IndexOf(slots, o) < i && o.Words.gameObject.activeSelf) words = false;
                if (s.Words.gameObject.activeSelf != words) s.Words.gameObject.SetActive(words);
                if (words)
                {
                    s.Words.position = s.Holder.transform.position + Vector3.up * 0.47f;
                    Look.Face(s.Words, Eyes);
                }
                if (choosing && (t.Touched || t.Pressed)) demos.Play(s.Info.Kind);
                float held = t.HeldBy != null ? t.HeldFor / TakeSeconds : 0;
                Hold = Mathf.Max(Hold, held);
                s.Ring.Transform.position = Rest(i);
                Look.Face(s.Ring.Transform, Eyes, false);
                s.Ring.Set(choosing ? held : 0);
                if (choosing && held >= 1) taken = s;
            }
            demos.Tick(Dt);
        }

        /// The talk can be skipped, the choice cannot.
        protected override bool Skipped()
        {
            if (taken != null) { S.Run.Gift = taken.Info.Kind; return true; }
            if (choosing) return false;
            Shrine.Kneel(false); Shrine.Offer(true); Shrine.RaiseStones(true); Shrine.Talk(false);
            Shrine.Settle();
            for (int i = 0; i < 7; i++) { Transform hers = Shrine.HerLight(i + 1); if (hers != null) hers.gameObject.SetActive(false); }
            GoTo(Choose());
            return false;
        }

        protected override void Leave()
        {
            demos.Stop();
            Shrine.Lights.All.Clear();
            Shrine.Offer(false); Shrine.Talk(false); Shrine.RaiseStones(false);
        }
    }
}
