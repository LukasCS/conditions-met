// The menu in the war: settings, save, begin again, leave. The menu button (left controller: the button with three lines; tracked hand: the
// system gesture of the off hand; keyboard: M) opens and closes it. The war stands still meanwhile, looking round and pulling the land go on.
// Lines are stones in front of the player. Point and pinch (trigger), or push one with the finger. Sliders follow the hand while it pinches.
using System;
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using TMPro;
using UnityEngine;

namespace CM.Battle
{
    internal sealed class WarMenu
    {
        const float Wide = 0.24f, High = 0.05f, Row = 0.058f, Column = 0.262f, Letters = 0.0145f;     // real metres
        const float Ahead = 0.62f, Below = 0.13f, SureFor = 4f;
        const float SlideFrom = 0.004f, SlideTo = 0.108f;       // x of a slider on its stone

        sealed class Line
        {
            public string Name; public Func<string> Value; public Action Do; public Func<float> Get; public Action<float> Set;
            public Vector2 At; public GameObject Stone; public float StoneFit = 1, StoneDeep; public Label Text, Right; public float Swell; public bool Hot, Off;
            public bool Slider => Get != null;
        }

        readonly Field field; readonly Transform board;
        readonly Label head, note;
        readonly List<Line> lines = new List<Line>();
        Line held; Side heldBy; Line sure; float sureLeft, noteLeft, grow;
        readonly float[] tipZ = new float[2]; readonly bool[] tipKnown = new bool[2];
        bool settings;

        public WarMenu(Field field)
        {
            this.field = field;
            board = new GameObject("WarMenu").transform; board.SetParent(field.S.Rig.Root, false);     // not AtRig: that is hidden while the menu is open
            head = new Label(board, 0.0165f, Paint.Gold); note = new Label(board, 0.0115f, Paint.Soft);
            board.gameObject.SetActive(false);
        }

        public bool Open { get; private set; }
        /// Set while the tutorial runs: the menu then offers to skip it.
        public Action SkipLessons;
        public string Note => noteLeft > 0 ? note.Text : "";
        public bool InSettings => settings;

        /// The middle of a line in the world, for tests and script mode. "music" is found as "Music".
        internal bool Find(string name, out Vector3 at, float along = 0)
        {
            foreach (Line l in lines) if (string.Equals(l.Name, name, StringComparison.OrdinalIgnoreCase)) { at = board.TransformPoint(new Vector3(l.At.x + along, l.At.y, 0)); return true; }
            at = default; return false;
        }
        internal string ValueOf(string name) { foreach (Line l in lines) if (string.Equals(l.Name, name, StringComparison.OrdinalIgnoreCase)) return l.Value != null ? l.Value() : ""; return null; }

        public void Toggle() { if (Open) Close(); else Show(); }

        void Show()
        {
            Open = true; field.Halted = true; field.AtRig.gameObject.SetActive(false); settings = false; grow = 0; noteLeft = 0; sure = null; held = null;
            Transform rig = field.AtRig;
            Vector3 eyes = rig.InverseTransformPoint(field.Eyes), look = rig.InverseTransformDirection(field.S.Rig.Head.forward); look.y = 0;
            look = look.sqrMagnitude < 0.01f ? Vector3.forward : look.normalized;
            Vector3 at = eyes + look * Ahead + Vector3.down * Below;
            board.localPosition = at; board.localRotation = Quaternion.LookRotation(at - eyes, Vector3.up);
            board.gameObject.SetActive(true);
            Make();
            field.S.Audio.Play("menu.open", field.Eyes, 0.8f);
        }

        public void Close()
        {
            if (!Open) return;
            EndSlide();
            Open = false; field.Halted = false; field.AtRig.gameObject.SetActive(true);
            Wipe();
            board.gameObject.SetActive(false);
            field.S.Audio.Play("ui.drop", field.Eyes, 0.5f);
        }

        public void Destroy() { Open = false; if (board != null) Things.Remove(board.gameObject); }

        // ---- the lines ----

        void Wipe()
        {
            foreach (Line l in lines) { Things.Remove(l.Stone); Things.Remove(l.Text.T.gameObject); Things.Remove(l.Right.T.gameObject); }
            lines.Clear(); held = null; sure = null;
        }

        Line Add(string name, int column, int row, int columns, int rows)
        {
            var l = new Line { Name = name, At = new Vector2((column - (columns - 1) * 0.5f) * Column, ((rows - 1) * 0.5f - row) * Row - 0.012f) };
            l.Stone = field.S.Art.Create("menu.stone", board);
            Renderer[] parts = l.Stone.GetComponentsInChildren<Renderer>();
            l.Stone.transform.localRotation = Quaternion.identity;
            // Whatever the model is, it becomes as wide as a line.
            var filter = l.Stone.GetComponentInChildren<MeshFilter>();
            // Its front lies behind the words, however deep it is.
            if (filter != null && filter.sharedMesh != null) { Bounds b = filter.sharedMesh.bounds; l.StoneFit = Wide / Mathf.Max(0.01f, b.size.x); l.StoneDeep = -b.min.z * l.StoneFit * 1.03f; }
            foreach (Renderer r in parts) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
            l.Text = new Label(board, Letters, Paint.White, TextAlignmentOptions.Left);
            l.Right = new Label(board, Letters * 0.92f, Paint.Warm);
            lines.Add(l);
            return l;
        }

        void Button(string name, int row, int rows, Action what) { Line l = Add(name, 0, row, 1, rows); l.Do = what; }

        void Make()
        {
            Wipe(); noteLeft = 0;
            if (settings) { Settings(); return; }
            IGameFlow flow = field.S.Flow;
            int rows = 2 + (flow != null ? 3 : 0) + (SkipLessons != null ? 1 : 0), row = 0;
            Button("Go on", row++, rows, Close);
            Button("Settings", row++, rows, () => { settings = true; Make(); });
            if (SkipLessons != null) Button("Skip the lessons", row++, rows, () => { Action skip = SkipLessons; Close(); skip(); });
            if (flow != null)
            {
                Button("Save", row++, rows, () =>
                {
                    bool good = flow.CanSave && flow.Save();
                    Tell(good ? "Saved" : "It could not be saved", good ? Paint.Heal : Paint.Warm);
                    field.S.Audio.Play(good ? "menu.save" : "ui.refuse", field.Eyes, 0.8f);
                });
                Button("Begin again", row++, rows, () => Sure("Begin again", "This battle is lost. Once more", () => { Close(); flow.Restart(); }));
                Button("Leave", row, rows, () => Sure("Leave", "Saved first. Once more to leave", () => { Close(); flow.Leave(); }));
            }
        }

        void Settings()
        {
            GameSettings g = field.S.Settings;
            const int Rows = 6;
            Slide("Sound", 0, 0, () => g.Volume, v => g.Volume = v);
            Slide("Music", 0, 1, () => g.MusicVolume, v => g.MusicVolume = v);
            Slide("Voices", 0, 2, () => g.VoiceVolume, v => g.VoiceVolume = v);
            Slide("Effects", 0, 3, () => g.EffectsVolume, v => g.EffectsVolume = v);
            Slide("Land height", 0, 4, () => Mathf.InverseLerp(-0.4f, 0.4f, g.LandHeightOffset), v => g.LandHeightOffset = Mathf.Round(Mathf.Lerp(-0.4f, 0.4f, v) * 50) / 50,
                () => (g.LandHeightOffset > 0 ? "+" : "") + Mathf.RoundToInt(g.LandHeightOffset * 100) + " cm");
            Switch("Words to voices", 1, 0, () => g.Captions, v => g.Captions = v);
            Switch("Seated", 1, 1, () => g.Seated, v => g.Seated = v);
            Switch("Left-handed", 1, 2, () => g.LeftHanded, v => g.LeftHanded = v);
            Switch("Dark edges", 1, 3, () => g.Vignette, v => g.Vignette = v);
            Line turn = Add("Turn by", 1, 4, 2, Rows);
            turn.Value = () => g.SnapDegrees + "\u00b0";
            turn.Do = () => { g.SnapDegrees = g.SnapDegrees < 30 ? 30 : g.SnapDegrees < 45 ? 45 : g.SnapDegrees < 60 ? 60 : 15; Changed(); };
            Line back = Add("Back", 0, 5, 1, Rows);
            back.Do = () => { settings = false; Make(); };

            void Slide(string name, int column, int row, Func<float> get, Action<float> set, Func<string> value = null)
            {
                Line l = Add(name, column, row, 2, Rows);
                l.Get = get; l.Set = set; l.Value = value ?? (() => Mathf.RoundToInt(get() * 100) + " %");
            }
            void Switch(string name, int column, int row, Func<bool> get, Action<bool> set)
            {
                Line l = Add(name, column, row, 2, Rows);
                l.Value = () => get() ? "yes" : "no";
                l.Do = () => { set(!get()); Changed(); };
            }
        }

        void Changed() => field.S.Flow?.SettingsChanged();
        void Tell(string text, Color32 color) { note.Set(text); note.Tint(color); noteLeft = 4; }

        /// Two touches for what cannot be taken back.
        void Sure(string name, string warning, Action what)
        {
            Line l = lines.Find(x => x.Name == name);
            if (sure == l && sureLeft > 0) { what(); return; }
            sure = l; sureLeft = SureFor; Tell(warning, Paint.Warm);
            field.S.Audio.Play("ui.refuse", field.Eyes, 0.5f);
        }

        // ---- every frame ----

        public void Tick(float dt)
        {
            if (!Open) return;
            grow = Mathf.MoveTowards(grow, 1, dt * 7);
            sureLeft -= dt; noteLeft -= dt;
            if (sureLeft <= 0) sure = null;
            foreach (Line l in lines) l.Hot = false;
            Hand(field.Main); if (Open) Hand(field.Off);
            if (Open) Draw(dt);
        }

        Line At(Vector2 p, float play = 0)
        {
            foreach (Line l in lines) if (Mathf.Abs(p.x - l.At.x) < Wide * 0.5f + play && Mathf.Abs(p.y - l.At.y) < Row * 0.5f) return l;
            return null;
        }

        void Hand(Side side)
        {
            IHand hand = field.Hand(side);
            if (!hand.Tracked) { if (held != null && heldBy == side) EndSlide(); tipKnown[(int)side] = false; return; }
            Ray ray = hand.Aim;
            Vector3 from = board.InverseTransformPoint(ray.origin), way = board.InverseTransformDirection(ray.direction);
            bool hits = way.z > 0.02f && from.z < 0;
            Vector2 p = hits ? (Vector2)(from + way * (-from.z / way.z)) : default;
            Line meant = hits ? At(p) : null;
            bool push = false;
            if (Finder.HasPlace(hand))
            {
                // Close to the stones the fingers count, not the ray.
                Vector3 tip = board.InverseTransformPoint(hand.Source == HandSourceKind.TrackedHand ? hand.Joint(HandJoint.IndexTip).position : hand.PinchPoint);
                if (Mathf.Abs(tip.z) < 0.05f) { Line near = At(tip, 0.01f); if (near != null) { meant = near; p = tip; hits = true; } }
                if (hand.Source == HandSourceKind.TrackedHand)
                {
                    push = tipKnown[(int)side] && tipZ[(int)side] < -0.004f && tip.z >= -0.004f && meant != null;
                    tipZ[(int)side] = tip.z; tipKnown[(int)side] = true;
                }
            }
            if (held != null && heldBy == side)
            {
                if (hits) held.Set(Mathf.Clamp01(Mathf.InverseLerp(SlideFrom, SlideTo, p.x - held.At.x)));
                held.Hot = true;
                if (!hand.PinchHeld) EndSlide();
                return;
            }
            if (hits && (meant != null || Mathf.Abs(p.x) < 0.4f && Mathf.Abs(p.y) < 0.3f))
            {
                Vector3 dot = board.TransformPoint(new Vector3(p.x, p.y, -0.012f));
                float r = 0.005f * field.Scale;
                field.Air.Plane(dot, board.right * r, board.up * r, Paint.Gold.With(0.95f), Mark.Spot, 0, 0, 0.9f);
            }
            if (meant == null) return;
            meant.Hot = true;
            if (!hand.PinchDown && !push) return;
            hand.Pulse(0.4f, 0.05f);
            field.S.Audio.Play("ui.pick", board.position, 0.6f);
            if (!meant.Slider) { meant.Swell = 1.6f; meant.Do(); return; }
            meant.Set(Mathf.Clamp01(Mathf.InverseLerp(SlideFrom, SlideTo, p.x - meant.At.x)));
            if (push) Changed(); else { held = meant; heldBy = side; }
        }

        void EndSlide() { if (held == null) return; held = null; Changed(); field.S.Audio.Play("ui.drop", field.Eyes, 0.6f); }

        void Draw(float dt)
        {
            float s = field.Scale, open = Mathf.SmoothStep(0, 1, grow);
            board.localScale = Vector3.one * (0.8f + 0.2f * open);
            Vector3 x = board.right * s, y = board.up * s;
            float top = 0, wide = settings ? Column * 0.5f + Wide * 0.5f : Wide * 0.5f;
            foreach (Line l in lines) top = Mathf.Max(top, l.At.y);
            top += Row * 0.5f;
            // A dark plate behind everything: the land must not shine through the words.
            Vector3 plate = board.TransformPoint(new Vector3(0, -0.003f, 0.03f));
            field.Air.Plane(plate, x * (wide + 0.028f), y * (top + 0.054f), Paint.Night.With(0.86f * open), Mark.Solid);
            field.Air.Plane(board.TransformPoint(new Vector3(0, top + 0.008f, 0.02f)), x * wide, y * 0.0009f, Paint.Gold.With(0.9f * open), Mark.Solid);
            head.Set(settings ? "Settings" : "The war stands still"); head.T.localPosition = new Vector3(0, top + 0.026f, 0);
            note.Show(noteLeft > 0); note.T.localPosition = new Vector3(0, -top - 0.03f, 0);
            foreach (Line l in lines)
            {
                l.Swell = Mathf.MoveTowards(l.Swell, l.Hot ? 1 : 0, dt * 9);
                float near = -0.008f * Mathf.Min(1, l.Swell);
                l.Stone.transform.localPosition = new Vector3(l.At.x, l.At.y, 0.006f + l.StoneDeep + near);
                l.Stone.transform.localScale = Vector3.one * (l.StoneFit * (1 + 0.03f * l.Swell));
                ShaderNames.SetLook(l.Stone, 0.05f + 0.4f * Mathf.Min(1, l.Swell), 0.2f, l == sure ? new Color(1.25f, 0.75f, 0.55f) : Color.white);
                Vector3 middle = board.TransformPoint(new Vector3(l.At.x, l.At.y, 0.002f + near));
                field.Air.Plane(middle, x * Wide * 0.5f, y * High * 0.5f, Paint.Night.With((l.Hot ? 0.35f : 0.55f) * open), Mark.Solid);
                if (l.Hot) field.Air.Plane(middle - y * High * 0.5f, x * Wide * 0.5f, y * 0.0011f, Paint.Gold, Mark.Solid);
                bool two = l.Value != null;
                l.Text.Set(l.Name); l.Text.Tint(l == sure ? Paint.Warm : Paint.White);
                l.Text.T.localPosition = new Vector3(l.At.x - Wide * 0.5f + (two ? 0.017f : 0.024f), l.At.y, -0.004f + near);
                l.Text.SetHeight(two ? Letters * 0.8f : Letters);
                l.Right.Show(two);
                if (!two) continue;
                l.Right.Set(l.Value());
                if (!l.Slider) { l.Right.T.localPosition = new Vector3(l.At.x + 0.083f, l.At.y, -0.004f + near); continue; }
                // A bar with a round handle, the number above it.
                float v = l.Get(), a = l.At.x + SlideFrom, b = l.At.x + SlideTo, full = SlideTo - SlideFrom;
                l.Right.SetHeight(Letters * 0.62f); l.Right.T.localPosition = new Vector3((a + b) * 0.5f, l.At.y + 0.013f, -0.004f + near);
                Vector3 bar = board.TransformPoint(new Vector3((a + b) * 0.5f, l.At.y - 0.007f, -0.003f + near));
                field.Air.Plane(bar, x * full * 0.5f, y * 0.0024f, Paint.Grey.With(0.45f), Mark.Solid);
                field.Air.Plane(board.TransformPoint(new Vector3(a + full * v * 0.5f, l.At.y - 0.007f, -0.004f + near)), x * full * v * 0.5f, y * 0.0024f, Paint.Gold.With(0.95f), Mark.Solid);
                float r = l == held ? 0.0085f : 0.0068f;
                field.Air.Plane(board.TransformPoint(new Vector3(a + full * v, l.At.y - 0.007f, -0.006f + near)), x * r, y * r, Paint.Gold, Mark.Ring, 1, 0, 0.5f);
            }
        }
    }
}
