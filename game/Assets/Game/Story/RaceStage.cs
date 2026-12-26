using System.Collections;
using CM.Contracts;
using CM.Core;
using TMPro;
using UnityEngine;

namespace CM.Story
{
    /// S10. Four banners. One people can be led now, the other three are there and marked "later".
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
                var f = new Flag { Info = info, Go = Make(info) };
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
        }

        static TextMeshPro Line(Transform parent, string text, float capital, Color colour, float y)
        {
            TextMeshPro t = Look.DarkEdge(Look.Text(parent, text, capital, colour));
            t.transform.localPosition = new Vector3(0, y, 0);
            return t;
        }

        GameObject Make(RaceInfo info)
        {
            Color wood = Look.Lin("#6B4428"), cloth = Look.Lin(info.ClothHex), sign = Look.Lin(info.SignHex);
            GameObject go = new Shape().Rod(Vector3.zero, Vector3.up * 1.72f, 0.022f, 0.018f, wood).Rod(new Vector3(-0.25f, 1.62f, 0), new Vector3(0.25f, 1.62f, 0), 0.014f, 0.014f, wood)
                .Rod(Vector3.up * 1.72f, Vector3.up * 1.82f, 0.03f, 0, sign, 8).Rod(Vector3.zero, Vector3.up * 0.05f, 0.11f, 0.09f, Look.Lin("#8C857C"), 14).Make("Race " + info.Name, Root, Look.Painted);
            // Cloth in soft folds, two tails at the end, front and back.
            var c = new Shape();
            const int Across = 10, Down = 14;
            Vector3 P(float u, float v)
            {
                float tail = v * (0.9f + 0.10f * Mathf.Abs(u) * 2);
                return new Vector3(u * 0.44f, 1.60f - tail * 0.92f, -0.018f + Mathf.Sin(u * 11 + v * 3) * 0.012f * (0.3f + v));
            }
            for (int y = 0; y < Down; y++)
                for (int x = 0; x < Across; x++)
                {
                    float u0 = x / (float)Across - 0.5f, u1 = (x + 1f) / Across - 0.5f, v0 = y / (float)Down, v1 = (y + 1f) / Down;
                    bool edge = x == 0 || x == Across - 1 || y == 0;
                    Color low = (edge ? sign * 0.8f : cloth) * Mathf.Lerp(0.95f, 0.62f, v1), high = (edge ? sign * 0.8f : cloth) * Mathf.Lerp(0.95f, 0.62f, v0);
                    low.a = high.a = 1;
                    c.Quad(P(u0, v1), P(u0, v0), P(u1, v0), P(u1, v1), low, high);
                    c.Quad(P(u1, v1) + Vector3.forward * 0.002f, P(u1, v0) + Vector3.forward * 0.002f, P(u0, v0) + Vector3.forward * 0.002f, P(u0, v1) + Vector3.forward * 0.002f, low, high);
                }
            Sign(c, info.Race, sign);
            c.Make("Cloth", go.transform, Look.Painted);
            return go;
        }

        /// A simple sign for each people: a hearth, a tree, a mountain, a horned mask.
        static void Sign(Shape c, Race race, Color colour)
        {
            c.At = Matrix4x4.Translate(new Vector3(0, 1.16f, -0.040f));
            void Bar(float x0, float y0, float x1, float y1, float w) => c.Rod(new Vector3(x0, y0) * 0.01f, new Vector3(x1, y1) * 0.01f, w * 0.01f, w * 0.01f, colour, 6);
            switch (race)
            {
                case Race.Hearthfolk:
                    Bar(-11, -10, -11, 2, 1.2f); Bar(11, -10, 11, 2, 1.2f); Bar(-13, 1, 0, 13, 1.2f); Bar(13, 1, 0, 13, 1.2f); Bar(-11, -10, 11, -10, 1.2f);
                    Bar(0, -8, -4, -2, 1.1f); Bar(0, -8, 4, -2, 1.1f); Bar(-4, -2, 0, 5, 1.1f); Bar(4, -2, 0, 5, 1.1f);
                    break;
                case Race.Liraen:
                    Bar(0, -12, 0, 12, 1.2f);
                    for (int i = 0; i < 3; i++) { Bar(0, -5 + i * 5, -10 + i * 2, 3 + i * 4.5f, 1); Bar(0, -5 + i * 5, 10 - i * 2, 3 + i * 4.5f, 1); }
                    break;
                case Race.Dorrim:
                    Bar(-13, -9, -3, 10, 1.3f); Bar(-3, 10, 3, 0, 1.3f); Bar(3, 0, 6, 5, 1.3f); Bar(6, 5, 13, -9, 1.3f); Bar(-13, -9, 13, -9, 1.3f);
                    break;
                default:
                    Bar(-7, 4, -5, -9, 1.3f); Bar(7, 4, 5, -9, 1.3f); Bar(-5, -9, 5, -9, 1.3f); Bar(-7, 4, 7, 4, 1.3f); Bar(-7, 4, -13, 13, 1.2f); Bar(7, 4, 13, 13, 1.2f);
                    Bar(-4, -1, -2, -2, 1.1f); Bar(4, -1, 2, -2, 1.1f);
                    break;
            }
            c.At = Matrix4x4.identity;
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
            foreach (var f in flags) f.Touch.On = true;
            flags[0].Touch.Hint = 0.3f;
            choosing = true;
            yield return (System.Func<bool>)(() => taken != null);
            choosing = false;
            foreach (var f in flags) { f.Touch.On = false; f.Touch.Hint = 0; }
            S.Run.Race = taken.Info.Race;
            S.Audio.Play("horn.age", taken.Go.transform.position, 0.8f);
            yield return 1.0f;
            yield return Over(0.9f, k => { foreach (var f in flags) if (f != taken) f.Up = 1 - Look.Smooth(k); });
            yield return 0.6f;
            yield return Over(0.8f, k => taken.Up = 1 - Look.Smooth(k));
        }

        protected override void Frame()
        {
            foreach (var f in flags)
            {
                Vector3 p = f.Go.transform.position;
                p.y = Shrine.Centre.y - 1.95f * (1 - f.Up);
                f.Go.transform.position = p;
                bool words = f.Up > 0.95f;
                if (f.Words.gameObject.activeSelf != words) f.Words.gameObject.SetActive(words);
                f.Refused += Dt;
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
        }

        /// Skipping takes the only people that can be led now. With more than one, the choice must be made.
        protected override bool Skipped()
        {
            int free = 0;
            foreach (var r in RaceText.All) if (r.Playable) { free++; S.Run.Race = r.Race; }
            return free == 1;
        }
    }
}
