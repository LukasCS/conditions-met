using System.Collections;
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using TMPro;
using UnityEngine;

namespace CM.Story
{
    /// MISSIONS. At the shrine, at human size, with the real valley below. First the banner of a campaign, then one of its standing stones.
    /// There is no map: each mission is a stone, and the land itself is seen when he goes there.
    internal sealed class MissionStage : RestingStage
    {
        const float TakeSeconds = 0.7f, FlagAway = 1.55f, StoneAway = 1.45f, Between = 21;

        sealed class Flag
        {
            public CampaignInfo Campaign;
            public GameObject Go;
            public Touchable Touch;
            public Transform Words;
            public FillRing Ring;
            public float Up, Yaw, Away, HomeYaw, HomeAway;
        }

        sealed class Stone
        {
            public MissionData Mission;              // null = it does not exist yet
            public bool Open;
            public GameObject Go;
            public Touchable Touch;
            public Transform Words;
            public FillRing Ring;
            public float Top;
        }

        readonly List<Flag> flags = new List<Flag>();
        readonly List<Stone> stones = new List<Stone>();
        Flag taken;
        Stone chosen;
        WordStone back;
        Plate about;
        float stonesUp, refused;
        bool choosingFlag, choosingStone, goBack;

        public MissionStage(Shared shared) : base(StageIds.Missions, shared) { }

        protected override void Prepare()
        {
            StandAtShrine(3);
            Music("goddess");
            flags.Clear(); stones.Clear();
            taken = null; chosen = null; stonesUp = 0; refused = 9; choosingFlag = choosingStone = goBack = false;
            for (int i = 0; i < Campaigns.All.Length; i++)
            {
                CampaignInfo c = Campaigns.All[i];
                bool last = c.Id == "everbanner", open = c.Playable.Count > 0;
                RaceInfo info = RaceText.Of(c.Race);
                var f = new Flag { Campaign = c };
                f.Yaw = f.HomeYaw = last ? 0 : (i - 1.5f) * 25;
                f.Away = f.HomeAway = last ? 2.7f : FlagAway;
                f.Go = last ? RaceBanner.Make("Banner everbanner", Root, "#E9E2CF", "#F2C14E", Star) : RaceBanner.Make(info, Root);
                if (last) f.Go.transform.localScale = Vector3.one * 1.28f;
                f.Touch = Hands.Add(new Touchable("campaign." + (last ? c.Id : Peoples.Id(c.Race)), f.Go, new Bounds(new Vector3(0, 1.1f, 0), new Vector3(0.46f, 1.1f, 0.12f)))
                    { On = false, Grey = open ? 0 : 0.6f, Tint = open ? Color.white : new Color(0.75f, 0.75f, 0.8f) });
                f.Words = Words(new Vector3(0, 0, 0), 0.52f, 0.175f);
                Plate.Line(f.Words, c.Name, 0.030f, open ? new Color(1f, 0.95f, 0.82f) : new Color(0.9f, 0.9f, 0.95f), 0.040f);
                Plate.Line(f.Words, last ? "" : info.Name, 0.024f, new Color(0.95f, 0.92f, 0.86f), -0.008f);
                int won = 0;
                foreach (MissionData m in c.Playable) if (Progress.HasWon(m.Id)) won++;
                Plate.Line(f.Words, open ? won + " of " + c.Playable.Count + " " + GameText.Get("t.won") : RaceText.Later, 0.022f, won > 0 ? Look.Gold : new Color(0.78f, 0.78f, 0.86f), -0.054f);
                f.Ring = new FillRing(f.Go.transform, 0.16f, Look.Gold.linear);
                f.Ring.Transform.localPosition = new Vector3(0, 1.15f, -0.09f);
                flags.Add(f);
            }
            back = BackStone(false);
            about = new Plate(Root, Before(0, 1.6f, -0.16f), Eyes, 1.0f, 0.13f, 0.027f);
            Place();
        }

        Transform Words(Vector3 at, float width, float high)
        {
            Transform t = new GameObject("Words").transform;
            t.SetParent(Root, false);
            t.position = at;
            GameObject plate = new Shape().Panel(width, high, new Color(0.012f, 0.010f, 0.030f), new Color(0.022f, 0.018f, 0.055f)).Make("Plate", t, Look.Picture(Color.white), false);
            plate.transform.localPosition = new Vector3(0, 0, 0.006f);
            return t;
        }

        static void Star(Shape c, Color colour)
        {
            c.At = Matrix4x4.Translate(new Vector3(0, 1.16f, -0.040f));
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4, far = i % 2 == 0 ? 0.13f : 0.075f;
                c.Rod(Vector3.zero, new Vector3(Mathf.Sin(a), Mathf.Cos(a)) * far, 0.013f, 0.004f, colour, 6);
            }
            c.At = Matrix4x4.identity;
        }

        // ---------------------------------------------------------------- the stones of one campaign

        void MakeStones(CampaignInfo campaign)
        {
            foreach (Stone s in stones) { Hands.Remove(s.Touch); Look.Kill(s.Go); Look.Kill(s.Words.gameObject); }
            stones.Clear();
            IReadOnlyList<MissionData> there = campaign.Playable;
            for (int i = 0; i < campaign.Missions; i++)
            {
                var s = new Stone { Mission = i < there.Count ? there[i] : null };
                s.Open = s.Mission != null && Progress.IsOpen(s.Mission.Id);
                bool won = s.Mission != null && Progress.HasWon(s.Mission.Id);
                string id = s.Mission != null ? "mission." + s.Mission.Id : "mission.later." + (i + 1);
                s.Go = S.Art.Create("campaign.stone", Root);
                // The model may be a tall stone or a small tablet: it gets one height, and its foot stands on the floor of the shrine.
                var probe = new Touchable("", s.Go);
                float size = 0.80f / Mathf.Max(0.05f, probe.Local.size.y);
                s.Go.transform.localScale = Vector3.one * size;
                s.Top = 0.80f; foot = -probe.Local.min.y * size;
                float yaw = (i - (campaign.Missions - 1) / 2f) * Between;
                s.Go.transform.SetPositionAndRotation(Shrine.Centre + Look.Yaw(ShrineSet.Facing + yaw) * StoneAway, Quaternion.Euler(0, ShrineSet.Facing + yaw + 180, 0));
                s.Touch = Hands.Add(new Touchable(id, s.Go, Tall(probe.Local, size)) { On = false, Grey = s.Open ? 0 : 0.55f, Hint = s.Open && !won ? 0.3f : 0, Tint = s.Open ? Color.white : new Color(0.7f, 0.7f, 0.76f) });
                s.Words = Words(s.Go.transform.position, 0.50f, 0.165f);
                Plate.Line(s.Words, (i + 1).ToString(), 0.026f, s.Open ? Look.Gold : new Color(0.75f, 0.75f, 0.82f), 0.050f);
                Plate.Line(s.Words, s.Mission != null ? GameText.Get(s.Mission.NameId) : "...", 0.0265f, s.Open ? new Color(1f, 0.95f, 0.82f) : new Color(0.85f, 0.85f, 0.92f), 0.006f);
                string state = s.Mission == null ? RaceText.Later : won ? GameText.Get("t.won") + ", " + Record(s.Mission.Id) : GameText.Get(s.Open ? "t.open" : "t.locked");
                Plate.Line(s.Words, state, 0.021f, won ? Look.Gold : new Color(0.80f, 0.80f, 0.88f), -0.044f);
                s.Ring = new FillRing(s.Words, 0.075f, Look.Gold.linear);
                s.Ring.Transform.localPosition = new Vector3(0, -0.17f, -0.01f);
                stones.Add(s);
            }
        }

        float foot;

        /// The words above the stone can be pointed at too.
        static Bounds Tall(Bounds b, float size)
        {
            b.Encapsulate(new Vector3(b.center.x, b.max.y + 0.32f / size, b.center.z));
            return b;
        }

        string Record(string id)
        {
            foreach (MissionRecord r in Progress.Won) if (r.Id == id) return GameText.Get("t.life").ToLowerInvariant() + " " + r.Lives;
            return "";
        }

        // ---------------------------------------------------------------- the scene

        protected override IEnumerator Script()
        {
            foreach (Flag f in flags) f.Up = 1;
            yield return Open();
            Beside(She("c.choose", 0));
            while (true)
            {
                taken = null;
                foreach (Flag f in flags) f.Touch.On = true;
                back.Touch.On = true;
                choosingFlag = true; goBack = false;
                yield return (System.Func<bool>)(() => taken != null || goBack);
                choosingFlag = false;
                foreach (Flag f in flags) f.Touch.On = false;
                back.Touch.On = false;
                if (goBack) { Choose(Wish.Title); break; }

                S.Audio.Play("ui.pick", taken.Go.transform.position + Vector3.up, 0.8f);
                Flag mine = taken;
                MakeStones(mine.Campaign);
                yield return Over(0.8f, k =>
                {
                    float e = Look.Smooth(k);
                    foreach (Flag f in flags) if (f != mine) f.Up = 1 - e;
                    mine.Yaw = Mathf.Lerp(mine.HomeYaw, 0, e); mine.Away = Mathf.Lerp(mine.HomeAway, 2.5f, e);
                });
                S.Audio.Play("ui.drop", Shrine.Centre + Look.Yaw(ShrineSet.Facing), 0.6f);
                yield return Over(0.8f, k => stonesUp = Look.Smooth(k));
                foreach (Stone s in stones) s.Touch.On = true;
                back = Again(back, true);
                back.Touch.On = true;
                choosingStone = true; chosen = null; goBack = false;
                yield return (System.Func<bool>)(() => chosen != null || goBack);
                choosingStone = false;
                foreach (Stone s in stones) s.Touch.On = false;
                back.Touch.On = false;
                if (chosen != null)
                {
                    S.Audio.Play("horn.age", chosen.Go.transform.position, 0.8f);
                    Choose(Wish.Play, chosen.Mission.Id);
                    yield return 0.5f;
                    break;
                }
                yield return Over(0.6f, k => stonesUp = 1 - Look.Smooth(k));
                yield return Over(0.6f, k =>
                {
                    float e = Look.Smooth(k);
                    foreach (Flag f in flags) if (f != mine) f.Up = e;
                    mine.Yaw = Mathf.Lerp(0, mine.HomeYaw, e); mine.Away = Mathf.Lerp(2.5f, mine.HomeAway, e);
                });
                back = Again(back, false);
            }
            yield return Close();
        }

        /// A taken word stone stays taken, so the next choice gets a new one.
        WordStone Again(WordStone old, bool low)
        {
            Hands.Remove(old.Touch); Look.Kill(old.Go);
            return BackStone(low);
        }

        /// Before the banners it hangs where he sees it at once. Before the stones it hangs lower, so that it covers none of their words.
        WordStone BackStone(bool low) => new WordStone(Hands, Root, "mission.back", GameText.Get("t.back"), "", low ? Before(0, 0.62f, -0.60f) : Before(0, 0.95f, -0.56f), Eyes, 0.35f, false, low ? 0.62f : 0.8f);

        void Place()
        {
            foreach (Flag f in flags)
            {
                Vector3 way = Look.Yaw(ShrineSet.Facing + f.Yaw), at = Shrine.Centre + way * f.Away;
                float tall = f.Go.transform.localScale.y;
                at.y = Shrine.Centre.y - 1.95f * tall * (1 - f.Up);
                f.Go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, ShrineSet.Facing + f.Yaw, 0));
                bool words = f.Up > 0.95f && (taken == null || taken == f);
                if (f.Words.gameObject.activeSelf != words) f.Words.gameObject.SetActive(words);
                f.Words.position = Shrine.Centre + way * (f.Away - 0.05f) + Vector3.up * (1.95f * tall + 0.05f * (f.Away - FlagAway));
                f.Words.localScale = Vector3.one * (f.Away / FlagAway);        // as easy to read as the near ones
                Look.Face(f.Words, Eyes);
            }
            foreach (Stone s in stones)
            {
                Vector3 p = s.Go.transform.position;
                p.y = Shrine.Centre.y + foot - (s.Top + 0.1f) * (1 - stonesUp);
                s.Go.transform.position = p;
                bool words = stonesUp > 0.95f;
                if (s.Words.gameObject.activeSelf != words) s.Words.gameObject.SetActive(words);
                s.Words.position = new Vector3(p.x, Shrine.Centre.y + s.Top + 0.17f, p.z) - Look.Flat(p - Eyes) * 0.03f;
                Look.Face(s.Words, Eyes);
            }
        }

        protected override void Frame()
        {
            base.Frame();
            Place();
            back.Tick();
            if (back.Taken) goBack = true;
            refused += Dt;
            string words = "";
            foreach (Flag f in flags)
            {
                bool open = f.Campaign.Playable.Count > 0;
                float held = choosingFlag && open && f.Touch.HeldBy != null ? f.Touch.HeldFor / TakeSeconds : 0;
                f.Ring.Set(held);
                if (held >= 1) taken = f;
                if (choosingFlag && !open && f.Touch.Pressed) Refuse(f.Touch);
            }
            foreach (Stone s in stones)
            {
                float held = choosingStone && s.Open && s.Touch.HeldBy != null ? s.Touch.HeldFor / TakeSeconds : 0;
                s.Ring.Set(held);
                if (held >= 1) chosen = s;
                if (!choosingStone) continue;
                if (!s.Open && s.Touch.Pressed) Refuse(s.Touch);
                if (s.Touch.Hover) words = s.Open ? GameText.Get(s.Mission.IntroId) : GameText.Get(s.Mission != null ? "t.locked.why" : "t.later.why");
            }
            about.Show(words, Dt);
        }

        void Refuse(Touchable t)
        {
            if (refused < 0.5f) return;
            refused = 0;
            S.Audio.Play("ui.refuse", t.Middle, 0.7f);
        }
    }
}