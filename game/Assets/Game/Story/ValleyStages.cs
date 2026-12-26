using System.Collections;
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using TMPro;
using UnityEngine;

namespace CM.Story
{
    /// S11. White for a moment, and he stands above the same valley, at the same hour.
    internal sealed class AboveStage : ShrineStage
    {
        Touchable star;
        GlowPoints.Point light;

        public AboveStage(Shared shared) : base(StageIds.AboveTheWorld, shared) { }

        protected override void Prepare()
        {
            KeepYaw();
            if (NeedShrine()) { Shrine.Populate(); Shrine.CallSoldiers(); Shrine.SetFading(0.6f); Shrine.Settle(); }
            Shared.Clear(S);
            Shared.NeedVeil(S).Cover(Color.white, 0);
            Shrine.RaiseStones(true);
        }

        Vector3 Hall
        {
            get
            {
                foreach (var b in Shrine.Sim.Buildings) if (b.Kind == BuildingKind.Hall && b.Team == Team.Player) return S.World.ToWorld(b.Pos);
                return S.World.ToWorld(new V2(60, 60));
            }
        }

        protected override IEnumerator Script()
        {
            Shrine.Gaze(() => Eyes);
            yield return She("g.after", 0.2f);
            yield return Over(0.4f, k => Shared.Veil.Cover(Color.white, k));

            // Beside the shrine, looking over it to the village.
            Vector3 stand = S.World.ToWorld(ShrineV2(16, 27));
            stand.y = Hall.y;
            S.Rig.Blink(stand, Look.YawOf(Vector3.Lerp(Shrine.Centre, Hall, 0.42f) - stand), ViewLevel.Command);
            for (int i = 0; i < Shrine.Soldiers.Count; i++) { Shrine.Soldiers[i].Stop(); Shrine.Soldiers[i].At = ShrineSet.At(66 + i % 3 * 9, 8.5f + i / 3 * 2); }
            yield return 0.35f;                         // a real blink takes 0.3 s, all of it in white
            yield return Over(0.4f, k => Shared.Veil.Cover(Color.white, 1 - k));
            // They look up: it is the same world, and he is very big now.
            foreach (var a in Shrine.Soldiers) a.LookAt(Eyes);
            foreach (var a in Shrine.People) if (a.Team == Team.Player) { a.Stop(); a.LookAt(Eyes); }
            S.Audio.Play("unit.hello", Shrine.Soldiers[0].World, 1);
            yield return 1.5f;
            yield return HeartOfTheHall();

            // One light over the village. He takes it, and stands before his people. The view does not go there by itself.
            var holder = new GameObject("Village light");
            holder.transform.SetParent(Root, false);
            holder.transform.position = Hall + Vector3.up * 13;
            light = Shrine.Lights.Add(Shrine.Lights.Go.transform.InverseTransformPoint(holder.transform.position), 5.5f, Look.Gold, 0);
            S.Audio.Play("letters.tick", holder.transform.position, 1);
            star = Hands.Add(new Touchable("above.village", holder, new Bounds(Vector3.zero, Vector3.one * 5)) { ShowsLook = false });
            yield return WaitFor(() => star.WasTouched);
            bool goes = star.WasTouched;
            star.On = false;
            if (goes)
            {
                S.Audio.Play("ui.pick", holder.transform.position, 0.8f);
                Vector3 before = S.World.ToWorld(new V2(Hall.x + 6, Hall.z - 34));     // where the battle likes to begin
                before.y = Hall.y;
                S.Rig.Blink(before, 0, ViewLevel.Command);
            }
            yield return Over(0.6f, k => light.Power = 1 - k);
        }

        /// A red light before the Hall beats three times together with the rings at his wrists: his heart is there.
        IEnumerator HeartOfTheHall()
        {
            Vector3 out_ = Look.Flat(Eyes - Hall), at = Hall + out_ * 8.5f + Vector3.up * 6;
            var red = Shrine.Lights.Add(Shrine.Lights.Go.transform.InverseTransformPoint(at), 9, Look.Rgb("#FF3B30"), 0);
            for (int i = 0; i < 3; i++)
            {
                Shrine.Rings?.Beat();
                S.Audio.Play("room.heart", Eyes, 0.35f);
                S.Hands.Left.Pulse(0.35f, 0.08f); S.Hands.Right.Pulse(0.35f, 0.08f);
                yield return Over(1.0f, k => { float b = Mathf.Exp(-3.2f * k) * Mathf.Min(1, k * 12); red.Power = 0.3f + 0.7f * b; red.Size = 9 + 7 * b; });
            }
            Beside(Over(12, k => red.Power = 0.3f * (1 - k)));
            yield return She("g.heart", 0.6f);
        }

        static V2 ShrineV2(float yaw, float away) { Vector2 p = ShrineSet.At(yaw, away); return new V2(p.x, p.y); }

        protected override void Frame()
        {
            if (light == null || star == null || !star.On) return;
            light.Power = Mathf.MoveTowards(light.Power, 0.75f + 0.25f * Mathf.Sin(Age * 2.4f), Dt * 1.5f);
            light.Size = star.Hover ? 7.5f : 5.5f;
        }

        protected override bool Skipped()
        {
            if (S.Rig.Level != ViewLevel.Human) return true;
            Vector3 before = S.World.ToWorld(new V2(Hall.x + 6, Hall.z - 34));
            before.y = Hall.y;
            S.Rig.Blink(before, 0, ViewLevel.Command);
            return true;
        }

        protected override void Leave()
        {
            light = null; star = null;
            Shared.Clear(S);
            Shared.InBattle = true;
            S.Settings.StorySeen = true;
            Shrine.LeaveToBattle();
        }
    }

    /// Numbers of a won mission for the stones of the shrine. CM.App fills them, see StoryStages.Result.
    public sealed class MissionNumbers
    {
        public string Name = "VICTORY";
        public float Seconds;
        public int Lives = 1, Level = 1, SoldiersLost, RaidersBeaten, Villagers, Buildings;

        /// What can be read from the end of the battle. Lost and beaten people must be counted while it runs.
        public static MissionNumbers From(ISim sim, RunState run)
        {
            var n = new MissionNumbers { Lives = run.Life, Level = run.HeroLevel };
            if (sim == null) return n;
            n.Seconds = sim.Time; n.Level = Mathf.Max(run.HeroLevel, sim.Player.HeroLevel); n.Lives = Mathf.Max(run.Life, sim.Setup.Life);
            foreach (var u in sim.Units) if (u.Team == Team.Player && u.Kind == UnitKind.Villager) n.Villagers++;
            foreach (var b in sim.Buildings) if (b.Team == Team.Player && b.BuildProgress >= 1) n.Buildings++;
            return n;
        }
    }

    /// S13. The colour comes back, the people look up, Ysmere speaks, and the shrine tells what it took.
    internal sealed class EndStage : ShrineStage
    {
        const float WaveSeconds = 7;
        Touchable rest;
        TextMeshPro restText;
        readonly List<GlowPoints.Point> sparks = new List<GlowPoints.Point>();

        public EndStage(Shared shared) : base(StageIds.End, shared) { }

        protected override void Prepare()
        {
            bool afterBattle = Shared.InBattle && Shared.Shrine != null;
            Shared.InBattle = false;
            if (!afterBattle)
            {
                // Started alone (developer key): the first morning stands for the end.
                bool made = Shared.Shrine == null;
                if (made) S.Rig.SetDarkness(1);
                Shrine = Shared.NeedShrine(S);
                Shrine.SetFading(0.6f); Shrine.RaiseStones(true); Shrine.Settle();
                Shrine.ShowValley(1);
                Shrine.Populate();
            }
            else Shrine = Shared.Shrine;
            Shared.Clear(S);
            S.Rig.InputLocked = false;
            HideHeroHands(false);
            if (S.Rig.Level == ViewLevel.Human)
            {
                Vector3 before = S.World.ToWorld(new V2(74, 88));
                S.Rig.Blink(before, -50, ViewLevel.Command);
            }
        }

        Vector3 Totem
        {
            get
            {
                foreach (var b in Shrine.Sim.Buildings) if (b.Kind == BuildingKind.WarTotem) return S.World.ToWorld(b.Pos);
                return S.World.ToWorld(new V2(200, 200));
            }
        }

        protected override IEnumerator Script()
        {
            S.Audio.SetLoop("amb.valley", true, 0.5f);
            S.Audio.Play("win", Eyes, 0.9f);
            if (S.World is IValleyMood mood) mood.StartColourWave(Totem);
            Beside(GoldenDust());
            foreach (var a in Shrine.People) if (a.Team == Team.Player) { a.Stop(); a.LookAt(Eyes); }
            yield return WaveSeconds;
            Shrine.Gaze(() => Eyes);
            Shrine.Talk(true);
            yield return Say("g.won", 1f);
            Shrine.Talk(false);
            yield return Numbers();
            // The break stone: the evening may end here.
            rest.On = true;
            yield return WaitFor(() => rest.WasTouched, rest, 0.4f, 120);
            S.Audio.Play("ui.pick", Eyes, 0.6f);
            yield return Over(2.2f, k => S.Rig.SetDarkness(Look.Smooth(k)));
            yield return 0.4f;
        }

        IEnumerator GoldenDust()
        {
            var random = new System.Random(9);
            float scale = S.Rig.Scale;
            for (int i = 0; i < 90; i++)
            {
                Vector3 p = Eyes + new Vector3((float)random.NextDouble() * 5 - 2.5f, -1.05f + (float)random.NextDouble() * 1.2f, (float)random.NextDouble() * 5 - 2.5f) * scale;
                sparks.Add(Shrine.Lights.Add(Shrine.Lights.Go.transform.InverseTransformPoint(p), (0.006f + 0.010f * (float)random.NextDouble()) * scale, Look.Gold, 0));
            }
            yield return Over(16, k =>
            {
                for (int i = 0; i < sparks.Count; i++)
                {
                    sparks[i].At += Vector3.up * (0.02f + i % 5 * 0.008f) * scale * Dt;
                    sparks[i].Power = Mathf.Sin(k * Mathf.PI) * (0.5f + 0.4f * Mathf.Sin(Age * 1.4f + i));
                }
            });
            foreach (var p in sparks) Shrine.Lights.All.Remove(p);
        }

        /// The numbers rise from the seven stones and stand in the air over the shrine, turned to him.
        IEnumerator Numbers()
        {
            MissionNumbers n = StoryStages.Result ?? MissionNumbers.From(null, S.Run);
            float scale = S.Rig.Scale;
            var board = new GameObject("Numbers");
            board.transform.SetParent(Root, false);
            // Over the shrine if it can be read there, otherwise nearer on the same line.
            if (S.Rig.IsFlat) S.Rig.Head.localRotation = Quaternion.Euler(8, 0, 0);     // a player with a headset looks up at them by himself
            Vector3 way = Shrine.Centre - Eyes;
            way.y = 0;
            float far = Mathf.Clamp(way.magnitude / scale, 1.05f, 1.6f);
            Vector3 at = Eyes + (Look.Flat(way) * far + Vector3.down * 0.16f) * scale;
            Vector3 from = Shrine.Centre + Vector3.up * 2;
            board.transform.localScale = Vector3.one * scale;
            string time = Mathf.FloorToInt(n.Seconds / 60) + ":" + Mathf.FloorToInt(n.Seconds % 60).ToString("00");
            var rows = new List<string[]> { new[] { "Time", time }, new[] { "Lives", n.Lives.ToString() }, new[] { "Level", n.Level.ToString() } };
            if (S.Run.Gift != GiftKind.None) rows.Add(new[] { "Gift", GiftText.Of(S.Run.Gift).Name });
            if (n.RaidersBeaten > 0) rows.Add(new[] { "Enemies defeated", n.RaidersBeaten.ToString() });
            if (n.SoldiersLost > 0) rows.Add(new[] { "Units lost", n.SoldiersLost.ToString() });
            if (n.Villagers > 0) rows.Add(new[] { "Villagers", n.Villagers.ToString() });
            var texts = new List<TextMeshPro>();
            var title = Look.Text(board.transform, n.Name, 0.052f, Look.Gold);
            title.transform.localPosition = new Vector3(0, 0.19f, 0);
            texts.Add(title);
            for (int i = 0; i < rows.Count; i++)
            {
                var a = Look.Text(board.transform, rows[i][0], 0.024f, new Color(0.88f, 0.87f, 0.94f), 0.5f, TextAlignmentOptions.Right);
                var b = Look.Text(board.transform, rows[i][1], 0.027f, Color.white, 0.6f, TextAlignmentOptions.Left);
                a.transform.localPosition = new Vector3(-0.28f, 0.10f - i * 0.052f, 0);
                b.transform.localPosition = new Vector3(0.33f, 0.10f - i * 0.052f, 0);
                texts.Add(a); texts.Add(b);
            }
            foreach (var t in texts) { t.alpha = 0; t.outlineWidth = 0; }
            GameObject back = new Shape().Panel(0.92f, 0.62f, new Color(0.012f, 0.010f, 0.030f), new Color(0.022f, 0.018f, 0.055f)).Make("Back", board.transform, Look.Picture(Color.white), false);
            back.transform.localPosition = new Vector3(0, -0.02f, 0.02f);

            GameObject stone = new Shape().Box(Vector3.zero, new Vector3(0.30f, 0.075f, 0.03f), Look.Lin("#D9C49A"), 0.012f).Make("Rest stone", board.transform, Look.Painted, false);
            stone.transform.localPosition = new Vector3(0, -0.40f, 0);
            restText = Look.Text(stone.transform, "Rest", 0.030f, new Color(0.12f, 0.09f, 0.2f));
            restText.transform.localPosition = new Vector3(0, 0, -0.018f);
            rest = Hands.Add(new Touchable("end.rest", stone) { On = false });

            yield return Over(1.6f, k =>
            {
                float e = Look.Smooth(k);
                board.transform.position = Vector3.Lerp(from, at, e);
                board.transform.localScale = Vector3.one * scale * Mathf.Lerp(0.05f, 1, e);
                Look.Face(board.transform, Eyes);
            });
            for (int i = 0; i < texts.Count; i++)
            {
                TextMeshPro t = texts[i];
                Beside(Over(0.5f, k => t.alpha = k));
                if (i % 2 == 1 || i == 0) { S.Audio.Play("letters.tick", at, 0.5f); yield return 0.3f; }
            }
            yield return 0.6f;
        }

        protected override void Leave()
        {
            foreach (var p in sparks) Shrine.Lights.All.Remove(p);
            sparks.Clear();
            StoryStages.Result = null;
        }
    }
}
