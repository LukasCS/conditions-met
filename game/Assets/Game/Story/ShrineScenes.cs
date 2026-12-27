using System.Collections;
using CM.Contracts;
using CM.Core;
using TMPro;
using UnityEngine;

namespace CM.Story
{
    /// What the scenes between the missions share: he stands at the shrine at human size, Ysmere is there, the valley lies below in the evening.
    internal abstract class RestingStage : ShrineStage
    {
        protected const float FadeSeconds = 0.8f;
        protected StoneColumn Column;

        protected RestingStage(string id, Shared shared) : base(id, shared) { }

        // A choice is never skipped.
        protected override bool CanSkip => false;
        protected CampaignProgress Progress => S.Flow?.Progress ?? none;
        readonly CampaignProgress none = new CampaignProgress();

        /// day: 0 sunrise, 3 evening. It stays dark: the scene opens the eyes with Open().
        /// first: metres of the first stone above his eyes.
        protected void StandAtShrine(float day, float first = -0.12f)
        {
            StoryStages.Choice = default;
            S.Rig.SetDarkness(1);
            StoryStages.NotInBattle();
            NeedShrine();
            S.Rig.SetDarkness(1);
            S.Rig.Blink(StandAt, ShrineSet.Facing, ViewLevel.Human);
            Shared.Veil?.Cover(Color.black, 0);
            S.Rig.SetVignette(0);
            S.Rig.InputLocked = false;
            // With every mission that he has won the grey line in the north is shorter.
            Shrine.SetFading(Mathf.Lerp(0.6f, 0.15f, Progress.Won.Count / 8f));
            Shrine.SetSunCover(0); Shrine.Kneel(false); Shrine.Offer(false); Shrine.RaiseStones(false); Shrine.Talk(false);
            Shrine.Lights.All.Clear();
            Shrine.Settle();
            Shrine.ShowValley(day <= 1 ? day : 1);
            ValleyPeople.SetDay(S, day, WeatherKind.Clear, 0);
            Shrine.Populate();
            Shrine.Gaze(() => S.Rig.Head.position);
            Column = new StoneColumn(S, Hands, Root, Before(8, 1.12f, first));
        }

        /// A place in front of him: degrees to the right of the middle, metres away, metres above his eyes.
        protected Vector3 Before(float right, float away, float up) => new Vector3(Shrine.Centre.x, Eyes.y + up, Shrine.Centre.z) + Look.Yaw(ShrineSet.Facing + right) * away;

        protected IEnumerator Open() { yield return Over(FadeSeconds, k => S.Rig.SetDarkness(1 - Look.Smooth(k))); }
        protected IEnumerator Close() { yield return Over(FadeSeconds, k => S.Rig.SetDarkness(Look.Smooth(k))); }

        protected void Choose(Wish wish, string missionId = null) => StoryStages.Choice = new SceneChoice { Wish = wish, MissionId = missionId };

        protected void Music(string theme) { if (S.Audio is IGameMusic m) m.SetMusic(theme, 0); }

        protected override void Frame() => Column?.Tick();
        protected override void Leave() { Column = null; Shrine?.Talk(false); }
    }

    /// TITLE. The first scene when there is a save: go on, choose a mission, or begin again. Before the story was seen to its end it is dark here.
    internal sealed class TitleStage : RestingStage
    {
        Vector3 nameAt;
        GlowPoints stars;

        public TitleStage(Shared shared) : base(StageIds.Title, shared) { }

        protected override void Prepare()
        {
            TitleInfo info = StoryStages.Title;
            if (info.StoryDone) { StandAtShrine(0); nameAt = Before(8, 1.5f, 0.13f); }
            else StandInTheDark();
            Music("title");
            // Before the bright sky the name has a dark edge, in the dark it has the gold one of the letters.
            TextMeshPro name = info.StoryDone ? Look.DarkEdge(Look.Text(Root, GameText.Get("t.title"), 0.085f, new Color(1f, 0.86f, 0.50f))) : BigWords.Make(Root, GameText.Get("t.title"), 0.085f);
            name.transform.position = nameAt;
            Look.Face(name.transform, S.Rig.Head.position);
            if (info.CanContinue) Column.Add("title.continue", GameText.Get("t.continue"), info.Where, main: true);
            if (info.StoryDone) Column.Add("title.missions", GameText.Get("t.missions"), main: !info.CanContinue);
            // It starts the story from its first room, so it asks for a longer hand.
            if (info.CanContinue || info.StoryDone) Column.Add("title.begin", GameText.Get("t.new"), GameText.Get("t.new.why"), 1.5f);
            else Column.Add("title.begin", GameText.Get("t.first"), main: true);
            Column.Add("title.settings", GameText.Get("t.settings"));
            Column.Add("title.quit", GameText.Get("t.quit"));
            if (info.Note != "") new Plate(Root, nameAt + Vector3.up * 0.19f, S.Rig.Head.position, 1.0f, 0.10f, 0.024f).Show(info.Note, 1);
        }

        void StandInTheDark()
        {
            StoryStages.Choice = default;
            Shared.DropRoom(); Shared.DropShrine(); Shared.DropStars();
            S.World.Hide();
            S.Rig.InputLocked = true;
            S.Rig.SetDarkness(1);
            S.Rig.Blink(Vector3.zero, 0, ViewLevel.Human);
            Backdrop.Inside(S, new Color(0.30f, 0.28f, 0.42f));
            HideHeroHands(false);
            Vector3 eyes = S.Rig.Head.position;
            new Shape().Rod(Vector3.down * 0.02f, Vector3.zero, 2.2f, 2.2f, Look.Lin("#241E44"), 48).Make("Floor", Root, Look.Painted);
            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(Root, false);
            light.transform.position = eyes + new Vector3(0.3f, 0.8f, 0.1f);
            light.type = LightType.Point; light.range = 5; light.intensity = 2.2f; light.color = Look.Warm;
            nameAt = eyes + new Vector3(0, 0.14f, 1.5f);
            // Some far lights, like those of the letters. They say nothing about what comes.
            stars = new GlowPoints(Root);
            var random = new System.Random(4);
            float R() => (float)random.NextDouble();
            for (int i = 0; i < 170; i++)
            {
                Vector3 way = Quaternion.Euler(-65 + 85 * R(), R() * 360, 0) * Vector3.forward;
                stars.Add(eyes + way * (5 + 5 * R()), 0.018f + 0.05f * R() * R(), i % 5 == 0 ? Look.Gold : i % 3 == 0 ? Look.Cool : Color.white, 0.35f + 0.4f * R());
            }
            Column = new StoneColumn(S, Hands, Root, eyes + new Vector3(0, -0.12f, 1.12f));
        }

        protected override IEnumerator Script()
        {
            yield return Open();
            yield return Column.Wait();
            switch (Column.Taken.Touch.Id)
            {
                case "title.continue": Choose(Wish.Continue); break;
                case "title.missions": Choose(Wish.Missions); break;
                case "title.settings": Choose(Wish.Settings); break;
                case "title.quit": Choose(Wish.Quit); break;
                default: Choose(Wish.Begin); break;
            }
            yield return Close();
        }

        protected override void Frame() { base.Frame(); stars?.Draw(S.Rig.Head.position); }

        protected override void Leave()
        {
            stars?.Kill(); stars = null;
            if (Shrine != null) base.Leave(); else Column = null;
            Shrine = null;
        }
    }

    /// BETWEEN. The evening after a mission: Ysmere says one sentence about what comes, and he chooses.
    internal sealed class BetweenStage : RestingStage
    {
        MissionData next;
        string line;
        Plate about;

        public BetweenStage(Shared shared) : base(StageIds.Between, shared) { }

        /// The next mission of the campaign that he has just played, or null.
        internal static MissionData NextOf(string missionId)
        {
            if (!MissionBook.Has(missionId)) return null;
            MissionData now = MissionBook.Of(missionId);
            string id = Peoples.MissionId(now.Race, now.Number + 1);
            return MissionBook.Has(id) ? MissionBook.Of(id) : null;
        }

        protected override void Prepare()
        {
            // Ysmere speaks here, and the words to her voice hang 11 degrees below his eyes. The stones stay above them.
            StandAtShrine(3, 0.12f);
            Music("goddess");
            about = null;
            next = NextOf(S.Run.MissionId);
            if (next != null && !Progress.IsOpen(next.Id)) next = null;
            bool all = true;
            foreach (MissionData m in MissionBook.All) if (!Progress.HasWon(m.Id)) all = false;
            line = all ? "c.all" : next != null ? "c.next." + next.Id : "c.road";
            if (next != null) Column.Add("between.next", GameText.Get("t.next") + ": " + GameText.Get(next.NameId), main: true);
            if (next != null) about = new Plate(Root, Before(8, 1.12f, 0.24f), Eyes, 0.80f, 0.10f, 0.0225f);
            Column.Add("between.missions", GameText.Get("t.missions"), main: next == null);
            Column.Add("between.rest", GameText.Get("t.quit"), GameText.Get("t.quit.why"));
        }

        protected override void Frame()
        {
            base.Frame();
            about?.Show(GameText.Get(next.IntroId), Dt);
        }

        protected override IEnumerator Script()
        {
            yield return Open();
            yield return 0.4f;
            if (GameText.Has(line)) Beside(She(line, 0));
            yield return Column.Wait();
            StopBeside();
            switch (Column.Taken.Touch.Id)
            {
                case "between.next": Choose(Wish.Play, next.Id); break;
                case "between.missions": Choose(Wish.Missions); break;
                default: Choose(Wish.Quit); break;
            }
            yield return Close();
        }
    }
}