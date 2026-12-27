using System.Collections;
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using TMPro;
using UnityEngine;

namespace CM.Story
{
    /// The land of a mission with its houses and people, before the war shows them itself.
    internal sealed class ValleyPeople
    {
        public readonly ISim Sim;
        public readonly List<Actor> People = new List<Actor>();
        readonly GameObject root;

        public ValleyPeople(Services s, ISim sim)
        {
            Sim = sim;
            root = new GameObject("People of the valley");
            foreach (var b in sim.Buildings)
            {
                GameObject go = s.Art.Create(ArtIds.Building(b.Kind, sim.Player.Age), root.transform);
                go.transform.SetPositionAndRotation(s.World.ToWorld(b.Pos), Quaternion.Euler(0, b.QuarterTurns * 90, 0));
                s.Art.SetUnitAnimation(go, Activity.Idle, 0, b.Team, 0);
                if (Rules.Of(b.Kind).Walk == BuildingWalk.Always) OnBeast(s, go.transform, b);
            }
            foreach (var u in sim.Units) People.Add(new Actor(s, root.transform, u.Kind, u.Team, new Vector2(u.Pos.X, u.Pos.Z), u.FacingDeg));
        }

        /// A house of the Gorrak stands on a beast that rests on its belly, as big and as deep as the war shows it (BuildingViews.MakeFeet and Move).
        void OnBeast(Services s, Transform house, BuildingState b)
        {
            Transform beast = s.Art.Create("beast.giant", root.transform).transform;
            beast.SetPositionAndRotation(Vector3.zero, Quaternion.identity); beast.localScale = Vector3.one;
            var box = new Bounds(); bool any = false; Transform back = null;
            foreach (Renderer r in beast.GetComponentsInChildren<Renderer>()) { if (any) box.Encapsulate(r.bounds); else { box = r.bounds; any = true; } }
            foreach (Transform c in beast.GetComponentsInChildren<Transform>()) if (c.name == "back") back = c;
            float scale = Rules.Of(b.Kind).Size * 1.45f / Mathf.Max(0.1f, box.size.z), high = (back != null ? back.position.y : box.max.y * 0.9f) * scale;
            beast.localScale = Vector3.one * scale;
            beast.SetPositionAndRotation(house.position + Vector3.down * (high * 0.52f), house.rotation);
            s.Art.SetUnitAnimation(beast.gameObject, Activity.Idle, Mathf.Repeat(b.Id * 0.3f, 1), b.Team, 0);
            house.position += Vector3.up * (high * 0.48f);
            house.localScale = Vector3.one * 0.72f;
        }

        public void Tick(float deltaTime) { foreach (Actor a in People) a.Tick(deltaTime); }
        public void Kill() { People.Clear(); Look.Kill(root); }

        /// The hour as in ISim.Hour. A world without weather only knows sunrise and morning.
        public static void SetDay(Services s, float hour, WeatherKind weather, float amount)
        {
            if (s.World is IValleyWeather w) { w.SetWeather(weather, amount); w.SetDay(hour); }
            else if (s.World is IValleyMood mood) mood.SetHour(Mathf.Clamp01(hour));
        }

        /// Shows the land of a mission. In the first valley the shrine stands on its hill, elsewhere there is none.
        public static ValleyPeople Show(Services s, Shared shared, MissionData mission)
        {
            var sim = SimFactory.Create(new MatchSetup
            {
                MissionId = mission.Id, Race = mission.Race, Gift = s.Run.Gift, Life = s.Run.Life, HeroLevel = s.Run.HeroLevel, HeroXp = s.Run.HeroXp, WavesWaitForTutorial = false
            });
            shared.DropRoom(); shared.DropStars();
            if (mission.ValleyId == ShrineSet.Valley) StoryStages.StandShrine(s);
            else { StoryStages.DropShrine(); Backdrop.Restore(s); }
            s.World.Show(mission.ValleyId, sim.Map);
            s.Rig.Camera.clearFlags = CameraClearFlags.Skybox;
            (s.World as IValleyMood)?.SetNodes(sim.Nodes);
            // The grey of the shrine must not come along: here it would turn the village itself to glass. The war moves the line from the border on.
            if (ValleyData.MapOf(mission.ValleyId).Data.Climate == Climate.GlassEdge) (s.World as IValleyMood)?.SetFading(0);
            SetDay(s, sim.Hour, sim.Weather, sim.WeatherAmount);
            return new ValleyPeople(s, sim);
        }

        /// Where the war begins: south of the Hall, or of his people, looking north.
        public static void StandAtHome(Services s, ISim sim)
        {
            V2 heart = sim.Heart;
            Vector3 at = s.World.ToWorld(new V2(heart.X + 6, heart.Z - 34));
            at.y = s.World.ToWorld(heart).y;
            s.Rig.Blink(at, 0, ViewLevel.Command);
        }
    }

    /// ARRIVE. He stands as a giant above the land of the mission, and its name stands in the air. A pinch goes on at once.
    internal sealed class ArriveStage : StoryStage
    {
        MissionData mission;
        ValleyPeople valley;
        WristRings rings;
        GlowPoints lights;
        GameObject words;
        bool fromStory, over;
        // Near enough that the smoke of the village never stands before the words.
        internal const float Near = 0.95f, NameSize = Near / 1.5f;

        public ArriveStage(Shared shared) : base(StoryStages.Arrive, shared) { }

        protected override void Prepare()
        {
            mission = MissionBook.Of(S.Run.MissionId);
            fromStory = StoryStages.FromStory && Shared.Shrine != null;
            StoryStages.FromStory = false;
            over = false;
            HideHeroHands(false);
            S.Audio.SetLoop(SoundIds.Muffled, false);
            S.Rig.InputLocked = false;
            if (fromStory) { Shared.NeedVeil(S).Cover(Color.white, 0); return; }
            S.Rig.SetDarkness(1);
            Shared.Veil?.Cover(Color.black, 0);
            Build();
        }

        void Build()
        {
            valley = ValleyPeople.Show(S, Shared, mission);
            ValleyPeople.StandAtHome(S, valley.Sim);
            S.Audio.SetLoop("amb.valley", true, 0.5f);
            if (S.Audio is IGameMusic m) m.SetMusic(Peoples.Id(mission.Race), 0);
            lights = new GlowPoints(Root);
            rings = new WristRings(S, Root) { Shown = mission.HasHall ? 1 : 0 };
        }

        protected override IEnumerator Script()
        {
            if (fromStory)
            {
                // The same words as before the first valley, then white for a moment.
                Shared.Shrine.Gaze(() => S.Rig.Head.position);
                Shared.Shrine.Talk(true);
                yield return Say("g.after", 0.2f);
                Shared.Shrine.Talk(false);
                yield return Over(0.4f, k => Shared.Veil.Cover(Color.white, k));
                Build();
                yield return 0.35f;
                foreach (Actor a in valley.People) if (a.Team == Team.Player) a.LookAt(S.Rig.Head.position);
                Beside(Over(0.6f, k => Shared.Veil.Cover(Color.white, 1 - k)));
            }
            else
            {
                yield return 0.2f;
                foreach (Actor a in valley.People) if (a.Team == Team.Player) a.LookAt(S.Rig.Head.position);
                Beside(Over(0.8f, k => S.Rig.SetDarkness(1 - Look.Smooth(k))));
            }
            S.Audio.Play(SoundIds.Hello(mission.Race), S.World.ToWorld(valley.Sim.Heart), 1);
            Name();
            yield return Until(1.4f);
            if (!mission.HasHall) { float seconds = S.Audio.Say("c.nohall"); yield return Until(seconds + 0.4f); }
            else if (fromStory) yield return HeartOfTheHall();
            yield return Until(3.0f);
            yield return Over(0.5f, k => { if (words != null) words.transform.localScale = Vector3.one * S.Rig.Scale * NameSize * (1 - 0.999f * Look.Smooth(k)); });
        }

        /// Waits, but not when he has pinched.
        IEnumerator Until(float seconds) { for (float t = 0; t < seconds && !over; t += Dt) yield return null; }

        void Name()
        {
            float scale = S.Rig.Scale;
            words = new GameObject("Name of the mission");
            words.transform.SetParent(Root, false);
            words.transform.position = Ahead(Near, -0.30f * NameSize);
            words.transform.localScale = Vector3.one * scale * NameSize;
            Look.Face(words.transform, S.Rig.Head.position);
            GameObject back = new Shape().Panel(1.12f, 0.25f, new Color(0.012f, 0.010f, 0.030f), new Color(0.022f, 0.018f, 0.055f)).Make("Back", words.transform, Look.Picture(Color.white), false);
            back.transform.localPosition = new Vector3(0, -0.012f, 0.02f);
            BigWords.Make(words.transform, GameText.Get(mission.NameId), 0.052f).transform.localPosition = new Vector3(0, 0.045f, 0);
            Plate.Line(words.transform, GameText.Get(mission.IntroId), 0.026f, new Color(0.96f, 0.94f, 0.90f), -0.070f, 1.05f);
        }

        /// The red light of S11 before the Hall of this people: his heart is there.
        IEnumerator HeartOfTheHall()
        {
            Vector3 hall = S.World.ToWorld(valley.Sim.Heart), at = hall + Look.Flat(S.Rig.Head.position - hall) * 8.5f + Vector3.up * 6;
            var red = lights.Add(lights.Go.transform.InverseTransformPoint(at), 9, Look.Rgb("#FF3B30"), 0);
            for (int i = 0; i < 3 && !over; i++)
            {
                rings.Beat();
                S.Audio.Play("room.heart", S.Rig.Head.position, 0.35f);
                S.Hands.Left.Pulse(0.35f, 0.08f); S.Hands.Right.Pulse(0.35f, 0.08f);
                yield return Over(1.0f, k => { float b = Mathf.Exp(-3.2f * k) * Mathf.Min(1, k * 12); red.Power = 0.3f + 0.7f * b; red.Size = 9 + 7 * b; });
            }
            if (over) yield break;
            Beside(Over(10, k => red.Power = 0.3f * (1 - k)));
            yield return Until(S.Audio.Say("g.heart") + 0.6f);
        }

        protected override void Frame()
        {
            valley?.Tick(Dt);
            rings?.Tick(Dt);
            lights?.Draw(S.Rig.Head.position);
            if (valley != null && Age > 1.2f && Hands.AnyPress) over = true;
        }

        /// A skip before the new land is there still has to make it.
        protected override bool Skipped()
        {
            StopBeside();
            if (valley == null) Build();
            return true;
        }

        protected override void Leave()
        {
            if (valley == null) Build();
            valley.Kill(); valley = null;
            rings.Kill(); rings = null;
            lights.Kill(); lights = null;
            words = null;
            Shared.Clear(S);
            if (fromStory) S.Settings.StorySeen = true;
        }
    }

    /// The numbers of a won mission on a dark plate, turned to him.
    internal sealed class NumberBoard
    {
        public readonly GameObject Go;
        public readonly List<TextMeshPro> Texts = new List<TextMeshPro>();
        public float Bottom { get; }

        public NumberBoard(Transform parent, MissionNumbers n, GiftKind gift)
        {
            Go = new GameObject("Numbers");
            Go.transform.SetParent(parent, false);
            string time = Mathf.FloorToInt(n.Seconds / 60) + ":" + Mathf.FloorToInt(n.Seconds % 60).ToString("00");
            var rows = new List<string[]> { new[] { "Time", time }, new[] { "Lives", n.Lives.ToString() }, new[] { "Level", n.Level.ToString() } };
            if (gift != GiftKind.None) rows.Add(new[] { "Gift", GiftText.Of(gift).Name });
            if (n.RaidersBeaten > 0) rows.Add(new[] { "Enemies defeated", n.RaidersBeaten.ToString() });
            if (n.SoldiersLost > 0) rows.Add(new[] { "Units lost", n.SoldiersLost.ToString() });
            if (n.Villagers > 0) rows.Add(new[] { "Villagers", n.Villagers.ToString() });
            float high = 0.17f + rows.Count * 0.052f;
            Bottom = 0.25f - high;
            GameObject back = new Shape().Panel(0.92f, high, new Color(0.012f, 0.010f, 0.030f), new Color(0.022f, 0.018f, 0.055f)).Make("Back", Go.transform, Look.Picture(Color.white), false);
            back.transform.localPosition = new Vector3(0, 0.25f - high / 2, 0.02f);
            Put(n.Name, 0.045f, Look.Gold, new Vector3(0, 0.185f, 0), 0, TextAlignmentOptions.Center);
            for (int i = 0; i < rows.Count; i++)
            {
                float y = 0.10f - i * 0.052f;
                Put(rows[i][0], 0.024f, new Color(0.88f, 0.87f, 0.94f), new Vector3(-0.28f, y, 0), 0.5f, TextAlignmentOptions.Right);
                Put(rows[i][1], 0.027f, Color.white, new Vector3(0.33f, y, 0), 0.6f, TextAlignmentOptions.Left);
            }
        }

        void Put(string words, float capital, Color colour, Vector3 at, float width, TextAlignmentOptions align)
        {
            TextMeshPro t = Look.Text(Go.transform, words, capital, colour, width, align);
            t.transform.localPosition = at;
            t.alpha = 0;
            Texts.Add(t);
        }
    }

    /// WON. The end of every mission but the first, in the valley as the war has left it: the colour comes back, Ysmere speaks, the numbers.
    internal sealed class WonStage : StoryStage
    {
        const float WaveSeconds = 4;
        ValleyPeople valley;          // only when the scene was started alone
        MissionNumbers numbers;
        StoneColumn column;

        public WonStage(Shared shared) : base(StoryStages.Won, shared) { }

        // Nothing is lost by a skip here: the win is kept already.
        protected override void Prepare()
        {
            numbers = StoryStages.Result;
            StoryStages.Result = null;
            valley = null;
            if (numbers == null)
            {
                // Started alone (developer key): the first moment of the mission stands for its end.
                S.Rig.SetDarkness(1);
                valley = ValleyPeople.Show(S, Shared, MissionBook.Of(S.Run.MissionId));
                ValleyPeople.StandAtHome(S, valley.Sim);
                numbers = MissionNumbers.From(valley.Sim, S.Run);
            }
            Shared.Clear(S);
            HideHeroHands(false);
            S.Rig.InputLocked = false;
            if (S.Audio is IGameMusic m) m.SetMusic(Peoples.Id(MissionBook.Of(S.Run.MissionId).Race), 0);
        }

        protected override IEnumerator Script()
        {
            if (valley != null) S.Audio.Play("win", S.Rig.Head.position, 0.9f);      // the war has already played it at the moment of the victory
            Vector3 from = S.Rig.Head.position + Look.Flat(S.Rig.Head.forward) * 60;
            (S.World as IValleyMood)?.StartColourWave(from);
            yield return 0.6f;
            string line = "c.won." + S.Run.MissionId;
            if (GameText.Has(line)) yield return Say(line, 0.4f);
            else yield return WaveSeconds;

            const float Size = ArriveStage.Near / 1.4f;
            float scale = S.Rig.Scale * Size;
            numbers.Name = GameText.Get(MissionBook.Of(S.Run.MissionId).NameId);
            var board = new NumberBoard(Root, numbers, S.Run.Gift);
            Vector3 at = Ahead(ArriveStage.Near, -0.14f * Size);
            board.Go.transform.position = at;
            Look.Face(board.Go.transform, S.Rig.Head.position);
            S.Audio.Play("ui.drop", at, 0.6f);
            yield return Over(0.5f, k => board.Go.transform.localScale = Vector3.one * scale * Mathf.Lerp(0.05f, 1, Look.Smooth(k)));
            for (int i = 0; i < board.Texts.Count; i++)
            {
                TextMeshPro t = board.Texts[i];
                Beside(Over(0.4f, k => t.alpha = k));
                if (i % 2 == 0) { S.Audio.Play("letters.tick", at, 0.5f); yield return 0.2f; }
            }
            Vector3 below = board.Go.transform.TransformPoint(new Vector3(0, board.Bottom - 0.07f, 0));
            column = new StoneColumn(S, Hands, Root, below, scale);
            column.Add("won.on", GameText.Get("t.onward"), main: true);
            yield return column.Wait();
            yield return Over(1.0f, k => S.Rig.SetDarkness(Look.Smooth(k)));
        }

        protected override void Frame() { valley?.Tick(Dt); column?.Tick(); }

        protected override void Leave() { valley?.Kill(); valley = null; column = null; numbers = null; }
    }
}
