// What the mission says and shows: its name and goals at the beginning, hints, signs in the land (MissionSigns), weather and hour of the
// simulation, the sound of the land and the music of the people. Nothing here changes the war.
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.Battle
{
    internal sealed class MissionBoard
    {
        const float SoundsEvery = 0.2f, MusicEvery = 0.5f, WarFor = 9f;
        const int Most = 8;

        struct Word { public string Title, Line; public Color32 Color; public float Seconds; }
        struct Sign { public int Number; public V2 Pos; public float Value, Age, Life; }

        readonly Field field; readonly Climate climate;
        readonly Label title, line;
        readonly Queue<Word> words = new Queue<Word>();
        readonly Sign[] signs = new Sign[Most];
        Word now; float left, shownFor; Vector3 at; bool placed;
        float soundWait, musicWait, fight, war; string air = ""; WeatherKind falling; bool rains;
        float glassAt = float.NaN, glassGoal, glassAge = 99;

        public MissionBoard(Field field, Climate climate)
        {
            this.field = field; this.climate = climate;
            title = new Label(field.AtRig, 0.028f, Paint.White); line = new Label(field.AtRig, 0.018f, Paint.Warm);
            title.Show(false); line.Show(false);
        }

        public string Title => left > 0 ? now.Title : "";
        public string Line => left > 0 ? now.Line : "";
        public int Waiting => words.Count;
        public float War => war;
        /// The words of the tutorial stand at the same place: they go first.
        public bool Wait;
        /// Figures stand over a building: the words go up, out of their way.
        public bool High; float raised;
        /// Where everything turns to glass now, or NaN.
        public float Glass => glassAt;

        public void Say(string head, string text, Color32 color, float seconds)
        {
            if (words.Count > 4) words.Dequeue();
            words.Enqueue(new Word { Title = head, Line = text, Color = color, Seconds = seconds });
        }

        /// The name of the mission and what has to be done.
        public void Begin()
        {
            MissionData m = field.Sim.Mission;
            Say(GameText.Get(m.NameId), Wrap(GameText.Get(m.IntroId), 46), Paint.Gold, 7);
            string goals = "";
            for (int i = 0; i < m.Goals.Length; i++) { string g = GoalLine(i); if (g != "" && !m.Goals[i].Optional) goals += (goals == "" ? "" : "\n") + g; }
            if (goals != "") Say("What to do", goals, Paint.Warm, 7);
        }

        /// "Villagers over the pass  12 / 30", or nothing while it is a secret.
        public string GoalLine(int i)
        {
            GoalData g = field.Sim.Mission.Goals[i]; GoalState s = field.Sim.Goals[i];
            if (!s.Shown || g.Secret && !s.Done) return "";
            return GameText.Get(g.TextId) + (g.Need > 1 ? "  " + Mathf.Min(s.Have, g.Need) + " / " + g.Need : "");
        }

        static string Wrap(string text, int most)
        {
            // Rows of about the same length: no single word is left over.
            int rows = Mathf.CeilToInt(text.Length / (float)most);
            if (rows > 1) most = Mathf.Min(most, text.Length / rows + 5);
            var t = new System.Text.StringBuilder(); int row = 0;
            foreach (string word in text.Split(' '))
            {
                if (row > 0 && row + word.Length > most) { t.Append('\n'); row = 0; } else if (row > 0) { t.Append(' '); row++; }
                t.Append(word); row += word.Length;
            }
            return t.ToString();
        }

        // ---- events ----

        public void Hint(int index)
        {
            string[] hints = field.Sim.Mission.Hints;
            if (index < 0 || index >= hints.Length) return;
            Say("", Wrap(GameText.Get(hints[index]), 46), Paint.Warm, 8);
            field.S.Audio.Play("goal.hint", field.Eyes, 0.7f);
        }

        public void Goal(in SimEvent e)
        {
            GoalData g = field.Sim.Mission.Goals[e.A];
            string text = GoalLine(e.A);
            if (text == "" && !g.Secret) return;
            if (e.Value > 0)
            {
                if (g.Secret) return;                              // the end says it
                Say("Done", GameText.Get(g.TextId), Paint.Heal, 5);
                field.S.Audio.Play("goal.done", field.Eyes);
                field.Hand(field.Main).Pulse(0.6f, 0.2f);
            }
            else if (e.Value < 0)
            {
                Say("Not any more", GameText.Get(g.TextId), Paint.Soft, 5);
                field.S.Audio.Play("goal.failed", field.Eyes);
            }
            else if (e.B > 0) field.Tell(field.Main, text, Paint.Gold, 2.2f);
            else if (field.Sim.Time > 1) Say("What to do", text, Paint.Warm, 6);          // a goal that was not known before
        }

        public void Hit() { fight = WarFor; }

        public void MissionSign(in SimEvent e)
        {
            Vector3 p = field.S.World.ToWorld(e.Pos);
            switch (e.A)
            {
                case MissionSigns.GlassLine: glassGoal = e.Pos.Z; glassAge = 0; if (float.IsNaN(glassAt)) glassAt = glassGoal; return;
                case MissionSigns.GoalPlace: Keep(e, 3); return;
                case MissionSigns.Danger:
                    Keep(e, Mathf.Max(4, e.Value));
                    field.S.Audio.Play("horn.enemy", p);
                    field.Hand(Of(p)).Pulse(0.8f, 0.4f);
                    if (e.Value > 0) field.Tell(Of(p), "They come from here", Paint.Enemy, 3);
                    return;
                case MissionSigns.Slide:
                    if (e.Value > 0) { Keep(e, e.Value); field.S.Audio.Play("weather.thunder", p, 0.6f); field.Hand(Of(p)).Pulse(0.8f, 0.5f); return; }
                    field.S.Audio.Play("building.fall", p);
                    field.Effects.Dust(p, MissionSigns.SlideRadius, 90, Paint.Snow);
                    // Snow and rocks come down over the whole place.
                    for (int k = 0; k < 9; k++)
                    {
                        float a = k * 2.4f, r = MissionSigns.SlideRadius * 0.85f * Mathf.Sqrt((k + 0.5f) / 9);
                        Vector3 to = p + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                        field.Effects.Burst(to + Vector3.up * (4 + k % 3 * 3), Paint.Snow, 14, 6, 1.5f, 1.6f, 13, 0);
                        field.Effects.Shoot(to + new Vector3(7, 20 + k % 4 * 4, 9), to, 0, Missile.Boulder);
                    }
                    field.Effects.Fade(e.Pos, MissionSigns.SlideRadius, 9, Paint.Snow.With(0.8f), Mark.Spot);
                    return;
                case MissionSigns.Alarm:
                    field.S.Audio.Play("drum.war", p); field.S.Audio.Play("horn.enemy", p, 0.8f);
                    field.Effects.Fade(e.Pos, 3, 2.5f, Paint.Red.With(0.95f), Mark.Ring, 9, 0.8f);
                    field.Tell(field.Main, "They have seen you", Paint.Red, 3);
                    field.Hand(field.Main).Pulse(1, 0.5f);
                    return;
                case MissionSigns.Joined:
                    int n = Mathf.RoundToInt(e.Value);
                    field.S.Audio.Play(SoundIds.Hello(field.Race), p);
                    field.Effects.Burst(p + Vector3.up * 2, Paint.Gold, 30, 5, 0.22f, 1.4f, 3);
                    field.Effects.Fade(e.Pos, 2, 2, Paint.Gold.With(0.9f), Mark.Ring, 5, 0.7f);
                    Say("", n == 1 ? "One more is with you" : n + " more are with you", Paint.Gold, 5);
                    return;
                case MissionSigns.Loot:
                    field.S.Audio.Play("work.gold", p);
                    field.Effects.Burst(p + Vector3.up * 2, Paint.Gold, 40, 6, 0.25f, 1.5f, 5);
                    field.Tell(field.Main, "+ " + Mathf.RoundToInt(e.Value) + " goods", Paint.Gold, 3);
                    return;
                case MissionSigns.Rooted:
                    field.S.Audio.Play("tree.plant", p);
                    field.Effects.Burst(p + Vector3.up, Paint.Leaf, 40, 5, 0.25f, 1.6f, 4);
                    field.Effects.Fade(e.Pos, 2, 2, Paint.Leaf.With(0.9f), Mark.Ring, 4, 0.7f);
                    return;
                case MissionSigns.Storm:
                    field.S.Audio.Play("weather.thunder", field.Eyes + Vector3.forward * 40, 0.8f);
                    return;
            }
        }

        Side Of(Vector3 p) => Vector3.Dot(p - field.Eyes, field.S.Rig.Head.right) < 0 ? Side.Left : Side.Right;

        /// A sign that lasts. The same one again only becomes young.
        void Keep(in SimEvent e, float life)
        {
            int free = -1;
            for (int i = 0; i < Most; i++)
            {
                if (signs[i].Life > 0 && signs[i].Number == e.A && (signs[i].Pos - e.Pos).Length < 1) { signs[i].Age = 0; signs[i].Life = life; signs[i].Value = e.Value; return; }
                if (free < 0 && signs[i].Life <= 0) free = i;
            }
            if (free >= 0) signs[free] = new Sign { Number = e.A, Pos = e.Pos, Value = e.Value, Life = life };
        }

        // ---- every frame ----

        public void Tick(float dt, float time)
        {
            Speak(dt);
            Signs(dt, time);
            soundWait -= dt;
            if (soundWait <= 0) { soundWait = SoundsEvery; Sky(); Sounds(); }
            fight = Mathf.Max(0, fight - time);
            war = Mathf.MoveTowards(war, fight > 0 ? 1 : 0, dt * 0.4f);
            musicWait -= dt;
            if (musicWait > 0) return;
            musicWait = MusicEvery;
            if (field.S.Audio is IGameMusic music) music.SetMusic(Peoples.Id(field.Race), war);
        }

        /// Weather and hour are the simulation's; the land shows them.
        void Sky()
        {
            if (!(field.S.World is IValleyWeather land)) return;
            land.SetWeather(field.Sim.Weather, field.Sim.WeatherAmount);
            land.SetDay(field.Sim.Hour);
        }

        static string AirOf(Climate c)
        {
            switch (c)
            {
                case Climate.SnowPass: return "amb.snow";
                case Climate.DeepForest: return "amb.forest";
                case Climate.CopperMountain: return "amb.cave";
                case Climate.Steppe: return "amb.steppe";
                case Climate.GlassEdge: return "amb.glass";
                default: return "amb.valley";
            }
        }

        void Sounds()
        {
            string want = field.Sim.Hour > 3.4f && climate != Climate.CopperMountain ? "amb.night" : AirOf(climate);
            if (want != air)
            {
                if (air != "") field.S.Audio.SetLoop(air, false); else if (want != "amb.valley") field.S.Audio.SetLoop("amb.valley", false);      // the scene before left it on
                air = want;
                field.S.Audio.SetLoop(air, true, 0.5f);
            }
            WeatherKind w = field.Sim.WeatherAmount > 0.03f ? field.Sim.Weather : WeatherKind.Clear;
            string sound = LoopOf(w), before = LoopOf(falling);
            if (before != "" && before != sound && rains) { field.S.Audio.SetLoop(before, false); rains = false; }
            falling = w;
            if (sound == "") return;
            rains = true;
            field.S.Audio.SetLoop(sound, true, 0.25f + 0.6f * field.Sim.WeatherAmount);
        }

        static string LoopOf(WeatherKind w) => w == WeatherKind.Rain ? "weather.rain" : w == WeatherKind.Snow ? "weather.snow" : w == WeatherKind.Storm ? "weather.storm" : "";

        /// The last scene keeps the air of the valley, as it always did. Everything else is quiet.
        public void Silence()
        {
            string rain = LoopOf(falling);
            if (rain != "") field.S.Audio.SetLoop(rain, false);
            if (air != "" && air != "amb.valley") field.S.Audio.SetLoop(air, false);
            if (field.S.Audio is IGameMusic music) music.StopMusic();
            rains = false; air = ""; falling = WeatherKind.Clear;
        }

        /// After a return: old words and signs are gone, the glass is where the copy says.
        public void Clear() { words.Clear(); left = 0; title.Show(false); line.Show(false); System.Array.Clear(signs, 0, Most); glassAt = float.NaN; glassAge = 99; fight = war = 0; }

        void Speak(float dt)
        {
            if (left <= 0)
            {
                if (words.Count == 0 || Wait) return;
                now = words.Dequeue(); left = now.Seconds; shownFor = 0; placed = false;
                title.Set(now.Title); line.Set(now.Line); title.Tint(now.Color); line.Tint(now.Title == "" ? Paint.White : Paint.Soft);
            }
            left -= dt; shownFor += dt;
            bool on = left > 0;
            title.Show(on && now.Title != ""); line.Show(on && now.Line != "");
            if (!on) return;
            Transform rig = field.AtRig, head = field.S.Rig.Head;
            Vector3 eyes = rig.InverseTransformPoint(field.Eyes), look = rig.InverseTransformDirection(head.forward); look.y = 0;
            look = look.sqrMagnitude < 0.01f ? Vector3.forward : look.normalized;
            Vector3 want = eyes + look * 1.25f + Vector3.up * (raised - 0.2f);
            float lift = Mathf.MoveTowards(raised, High ? 0.32f : 0, dt * 0.8f) - raised;
            raised += lift; want.y += lift; at.y += lift;
            if (!placed) { placed = true; at = want; }
            if (Vector3.Angle(at - eyes, want - eyes) > 26 || (at - eyes).magnitude > 1.8f) at = Vector3.Lerp(at, want, 1 - Mathf.Exp(-dt * 3));
            Quaternion face = Quaternion.Inverse(rig.rotation) * Label.Facing(rig.TransformPoint(at), field.Eyes);
            int rows = 1; foreach (char c in now.Line) if (c == '\n') rows++;
            float lineHigh = 0.030f * rows, top = now.Title != "" ? 0.046f : 0;
            title.T.localPosition = at + face * Vector3.up * 0.02f; title.T.localRotation = face;
            line.T.localPosition = at - face * Vector3.up * ((now.Title != "" ? 0.026f : 0) + lineHigh * 0.5f - 0.008f); line.T.localRotation = face;
            float a = Mathf.Min(1, Mathf.Min(shownFor * 3, left * 2));
            title.Fade(a); line.Fade(a);
            float wide = Mathf.Max(now.Title != "" ? title.HalfWidth : 0, line.HalfWidth) + 0.035f, high = top + 0.012f, low = (now.Title != "" ? 0.026f : 0) + lineHigh + 0.014f;
            float s = field.Scale;
            Quaternion q = rig.rotation * face;
            Vector3 x = q * Vector3.right * s, y = q * Vector3.up * s, m = rig.TransformPoint(at) + q * Vector3.forward * (0.012f * s) + y * ((high - low) * 0.5f);
            field.Air.Plane(m, x * wide, y * ((high + low) * 0.5f), Paint.Night.With(0.66f * a), Mark.Solid);
            field.Air.Plane(m - y * ((high + low) * 0.5f), x * wide, y * 0.0018f, now.Color.With(0.9f * a), Mark.Solid);
        }

        void Signs(float dt, float time)
        {
            for (int i = 0; i < Most; i++)
            {
                ref Sign s = ref signs[i];
                if (s.Life <= 0) continue;
                s.Age += time;
                if (s.Age >= s.Life) { s.Life = 0; continue; }
                float beat = 0.6f + 0.3f * Mathf.Sin(field.Clock * 5), t = s.Age / s.Life;
                switch (s.Number)
                {
                    case MissionSigns.GoalPlace:
                        float r = Mathf.Max(3, s.Value);
                        field.Marks.OnGround(s.Pos, r, Paint.Gold.With(0.5f + 0.2f * Mathf.Sin(field.Clock * 2.5f)), Mark.Ring, 1, 0.94f, 0.35f, 0.25f);
                        Beam(s.Pos, Paint.Gold, 0.35f);
                        break;
                    case MissionSigns.Danger:
                        field.Marks.OnGround(s.Pos, 5 + 2 * Mathf.Sin(field.Clock * 4), Paint.Enemy.With(beat), Mark.Ring, 1, 0.8f, 0.8f, 0.25f);
                        Beam(s.Pos, Paint.Enemy, 0.5f);
                        break;
                    case MissionSigns.Slide:
                        field.Marks.OnGround(s.Pos, MissionSigns.SlideRadius, Paint.Red.With(Mathf.Min(1, beat + 0.3f)), Mark.Ring, 1, 0.94f, 0.15f, 0.3f);
                        field.Marks.OnGround(s.Pos, MissionSigns.SlideRadius * t, Paint.Red.With(0.55f), Mark.Area, 1, 0.5f, 0.15f, 0.28f);
                        break;
                }
            }
            glassAge += time;
            if (float.IsNaN(glassAt) || glassAge > 3) return;
            glassAt = Mathf.MoveTowards(glassAt, glassGoal, Mathf.Max(0.5f, Mathf.Abs(glassGoal - glassAt)) * time);
            field.Mood?.SetFading(Mathf.Clamp01(1 - glassAt / Rules.MapSize));          // behind the line the land itself is glass
            if (field.S.Rig.Level == ViewLevel.Sky) { field.Marks.LineOnGround(new V2(0, glassAt), new V2(Rules.MapSize, glassAt), 1.4f, 0, Paint.Wind.With(0.8f), 0.8f, 0.4f); return; }
            // A shining edge that creeps on, and splinters of light that rise from it.
            field.Marks.LineOnGround(new V2(0, glassAt), new V2(Rules.MapSize, glassAt), 0.8f, field.Clock, Paint.Wind.With(0.9f), 0.9f, 0.3f);
            field.Marks.LineOnGround(new V2(0, glassAt + 2.2f), new V2(Rules.MapSize, glassAt + 2.2f), 2.6f, 0, Paint.White.With(0.22f), 0.6f, 0.25f);
            if (time <= 0) return;
            V2 eyes = field.S.World.ToSim(field.Eyes);
            for (int k = 0; k < 2; k++)
            {
                float a = field.Clock * 37.7f + k * 2.1f, x = Mathf.Clamp(eyes.X + Mathf.Sin(a) * 70, 1, Rules.MapSize - 1);
                field.Effects.Mote(field.S.World.ToWorld(new V2(x, glassAt + Mathf.Cos(a * 1.7f))) + Vector3.up * 0.3f, Paint.Wind, 0.18f, 2.2f, 1.6f);
            }
        }

        /// A soft pole of light, so a place is found from far away.
        void Beam(V2 at, Color32 color, float alpha)
        {
            Vector3 p = field.S.World.ToWorld(at), side = Vector3.Cross(Vector3.up, p - field.Eyes); side.y = 0;
            side = side.sqrMagnitude < 1e-4f ? Vector3.right : side.normalized;
            field.Air.Plane(p + Vector3.up * 11, side * 0.7f, Vector3.up * 14, color.With(alpha), Mark.Spot, 0, 0, 0.8f);
        }
    }
}
