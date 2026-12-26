using System;
using System.Collections;
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using TMPro;
using UnityEngine;

namespace CM.Story
{
    /// Return by Death (DESIGN.md 8.2): the dark, the sound, "conditions met" with the voice that reads it, and the lights of the moments he can go back to.
    /// CM.App runs it over the battle and then calls BattleStage.ReturnTo(Chosen). The battle stays where it is and is not drawn.
    public sealed class ReturnScene : IStage
    {
        const int Layer = 31;                    // only this layer is drawn in the dark
        const float GoesOnAfter = 45, TakeSeconds = 0.35f;

        sealed class Anchor { public Touchable Touch; public GameObject Holder, Picture; public GlowPoints.Point Light; public TextMeshPro Words; public Material Material; public float Near; }

        readonly int anchorCount, life;
        readonly List<Anchor> anchors = new List<Anchor>();
        readonly List<Texture2D> painted = new List<Texture2D>();
        Services s;
        Transform root;
        Toucher hands;
        Sequence main, voice;
        TextMeshPro choose;                      // "Choose the moment.", the first two times
        float readUntil;
        Veil veil;
        GlowPoints lights;
        Letters letters;
        FillRing ring;
        float dt, age, waited;
        int maskBefore;
        CameraClearFlags clearBefore;
        Color colourBefore;
        bool dark, choosing, wasLocked;

        /// life = number of the life that has just ended, 1 for the first.
        public ReturnScene(int anchorCount, int life) { this.anchorCount = Mathf.Max(1, anchorCount); this.life = life; }

        /// Small pictures of the valley for the lights, in the order of the anchors (BattleStage.AnchorPictures). May be left out.
        public IReadOnlyList<Texture2D> Pictures;
        /// The anchors themselves (BattleStage.Anchors): their time is shown, and a picture is painted when Pictures has none.
        public IReadOnlyList<ISim> Moments;
        /// Place of the Hall. The sight closes around it. Null: around the middle of the sight.
        public Vector3? Hall;

        /// Index of the taken anchor, 0 to anchorCount - 1. Valid when Done.
        public int Chosen { get; private set; }
        public string Id => StageIds.Return;
        public bool Done { get; private set; }
        /// Seconds from the fall to the end without the time that the player needs to choose.
        public float SecondsWithoutChoice => age - waited;

        bool Short => life >= 3;                 // after the third death it goes faster

        public void Enter(Services services)
        {
            s = services;
            Done = false; dark = false; choosing = false; age = waited = 0;
            Chosen = anchorCount - 1;
            root = new GameObject("Return").transform;
            hands = new Toucher(s, root);
            veil = new Veil(s.Rig);
            wasLocked = s.Rig.InputLocked;
            s.Rig.InputLocked = true;
            StoryStages.Returning = this;
            main = new Sequence(Script()); voice = null; choose = null; readUntil = 0;
        }

        internal IReadOnlyList<Touchable> Targets => hands == null ? (IReadOnlyList<Touchable>)Array.Empty<Touchable>() : hands.Things;

        IEnumerator Script()
        {
            float close = Short ? 1.6f : 3f;
            s.Audio.Play("room.heart", s.Rig.Head.position, 1);
            s.Hands.Left.Pulse(1, 0.15f); s.Hands.Right.Pulse(1, 0.15f);
            s.Audio.SetLoop(SoundIds.Muffled, true, 1);
            Vector3 to = Hall.HasValue ? Hall.Value - s.Rig.Head.position : s.Rig.Head.forward;
            yield return Over(close, k => veil.Close(to, k));
            IntoTheDark();
            yield return Short ? 0.6f : 2f;
            s.Audio.SetLoop(SoundIds.Muffled, false);

            letters = new Letters(s, root, 0.16f, MostTilt);
            ahead = Quaternion.LookRotation(Letters.Gaze(s.Rig.Head, MostTilt));
            if (!Short)
            {
                choose = Look.Text(letters.Place, StoryText.Get("r.choose"), 0.034f, new Color(1f, 0.93f, 0.76f));
                choose.transform.localPosition = new Vector3(0, -0.20f, 0);
                choose.alpha = 0;
            }
            Look.Layer(letters.Place.gameObject, Layer);
            voice = new Sequence(ReadAloud());
            yield return letters.First(Short ? 0.6f : 1.2f);
            yield return Short ? 0.2f : 0.7f;

            MakeAnchors();
            yield return Over(Short ? 0.3f : 0.7f, k => { foreach (var a in anchors) a.Light.Power = k; if (choose != null) choose.alpha = k; });
            foreach (var a in anchors) a.Touch.On = true;
            choosing = true;
            Anchor taken = null;
            for (float t = 0; taken == null; t += dt)
            {
                foreach (var a in anchors) if (a.Touch.HeldBy != null && a.Touch.HeldFor >= TakeSeconds) taken = a;
                if (t >= GoesOnAfter) taken = anchors[anchors.Count - 1];      // nobody stays in the dark for ever
                if (taken == null) yield return null;
                waited = t;
            }
            choosing = false;
            Chosen = anchors.IndexOf(taken);
            ring.Set(0);
            foreach (var a in anchors) a.Touch.On = false;
            s.Audio.Play("ui.pick", taken.Holder.transform.position, 0.8f);
            yield return (Func<bool>)(() => age >= readUntil);      // the letters stay until the voice has ended
            // The light comes to him and becomes the morning he goes back to.
            Vector3 from = taken.Holder.transform.position;
            yield return Over(Short ? 0.6f : 1.1f, k =>
            {
                float e = Look.Smooth(k), scale = s.Rig.Scale;
                foreach (var a in anchors)
                    if (a != taken) { a.Light.Power = 1 - k; a.Near = Mathf.Min(a.Near, 1 - k); }
                letters.SetAlpha(1 - k);
                if (choose != null) choose.alpha = 1 - k;
                taken.Holder.transform.position = Vector3.Lerp(from, s.Rig.Head.position, e * 0.75f);
                taken.Light.Size = Mathf.Lerp(0.16f, 0.6f, e * e) * scale;
                taken.Light.Power = Mathf.Sin(Mathf.Lerp(0.5f, 1, k) * Mathf.PI);
            });
            Done = true;
        }

        /// The sound comes first, then the voice.
        IEnumerator ReadAloud()
        {
            readUntil = float.MaxValue;
            yield return Short ? Letters.VoiceAfter / 2 : Letters.VoiceAfter;
            readUntil = age + s.Audio.Say("letters.1");
        }

        IEnumerator Over(float seconds, Action<float> set)
        {
            for (float t = 0; t < seconds; t += dt) { set(t / seconds); yield return null; }
            set(1);
        }

        /// The battle is still there. Only the camera does not draw it.
        void IntoTheDark()
        {
            Camera c = s.Rig.Camera;
            maskBefore = c.cullingMask; clearBefore = c.clearFlags; colourBefore = c.backgroundColor;
            c.cullingMask = 1 << Layer; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.black;
            dark = true;
            // Without a headset nobody can lift the head from the valley to the letters. The blink back to the valley sets it again.
            if (s.Rig.IsFlat) s.Rig.Head.localRotation = Quaternion.identity;
            veil.Cover(Color.black, 0);
            foreach (Side side in new[] { Side.Left, Side.Right })
            {
                HandView view = HandView.Of(side);
                if (view != null && view.Model != null) Look.Layer(view.Model, Layer);
            }
        }

        /// He looked down at the Hall when it fell. Letters and lights lie a little below the level line then, and the hands still reach them.
        const float MostTilt = 20;
        Quaternion ahead;

        void MakeAnchors()
        {
            float scale = s.Rig.Scale;
            lights = new GlowPoints(root, true);
            lights.Go.layer = Layer;
            Vector3 eyes = s.Rig.Head.position;
            for (int i = 0; i < anchorCount; i++)
            {
                float yaw = (i - (anchorCount - 1) / 2f) * 24;
                Quaternion way = ahead * Quaternion.Euler(0, yaw, 0);
                var holder = new GameObject("Anchor " + (i + 1));
                holder.transform.SetParent(root, false);
                holder.transform.position = eyes + way * new Vector3(0, -0.24f, 0.82f) * scale;
                holder.transform.rotation = way;
                holder.transform.localScale = Vector3.one * scale;
                var a = new Anchor { Holder = holder };
                Texture picture = Pictures != null && i < Pictures.Count ? Pictures[i] : null;
                if (picture == null && Moments != null && i < Moments.Count) { var t = Story.Pictures.Moment(Moments[i], 128); painted.Add(t); picture = t; }
                if (picture != null)
                {
                    a.Material = Look.Picture(Color.white, picture);
                    a.Picture = Round(holder.transform, a.Material);
                }
                var frame = new Shape().Arc(0.078f, 0.006f, 1, Look.Gold.linear).Make("Frame", holder.transform, Look.GlowOver, false);
                frame.transform.localPosition = Vector3.back * 0.002f;
                a.Light = lights.Add(holder.transform.position, 0.16f * scale, Look.Gold, 0);
                a.Words = Look.Text(holder.transform, Name(i), 0.0165f, new Color(1, 0.95f, 0.84f));
                a.Words.transform.localPosition = new Vector3(0, -0.118f, 0);
                a.Words.lineSpacing = -10;
                a.Touch = hands.Add(new Touchable("anchor." + (i + 1), holder, new Bounds(Vector3.zero, new Vector3(0.17f, 0.17f, 0.08f))) { On = false, ShowsLook = false });
                Look.Layer(holder, Layer);
                anchors.Add(a);
            }
            ring = new FillRing(root, 0.092f, Look.Gold.linear);
            ring.Transform.gameObject.layer = Layer;
            ring.Transform.localScale = Vector3.one * scale;
        }

        string Name(int i)
        {
            if (Moments == null || i >= Moments.Count) return "";
            ISim m = Moments[i];
            int minutes = Mathf.FloorToInt(m.Time / 60), seconds = Mathf.FloorToInt(m.Time % 60);
            return minutes + ":" + seconds.ToString("00") + "\n<size=75%>" + (m.Player.Age >= 2 ? "Banner Age" : "Hearth Age") + "</size>";
        }

        static GameObject Round(Transform parent, Material material)
        {
            const int n = 40;
            var v = new Vector3[n + 1]; var uv = new Vector2[n + 1]; var c = new Color[n + 1]; var t = new int[n * 3];
            uv[0] = Vector2.one * 0.5f; c[0] = Color.white;
            for (int i = 0; i < n; i++)
            {
                float w = i * Mathf.PI * 2 / n;
                Vector3 d = new Vector3(Mathf.Cos(w), Mathf.Sin(w));
                v[i + 1] = d * 0.076f; uv[i + 1] = new Vector2(0.5f, 0.5f) + (Vector2)d * 0.5f; c[i + 1] = new Color(0.35f, 0.3f, 0.3f);
                t[i * 3] = 0; t[i * 3 + 1] = (i + 1) % n + 1; t[i * 3 + 2] = i + 1;
            }
            var mesh = new Mesh { name = "Round picture", vertices = v, uv = uv, colors = c, triangles = t };
            mesh.RecalculateBounds();
            var go = new GameObject("Picture");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        public void Tick(float deltaTime)
        {
            if (Done || root == null) return;
            dt = deltaTime; age += dt;
            hands.Tick(dt);
            main.Tick(dt);
            voice?.Tick(dt);
            veil?.Follow();
            if (lights == null) return;
            float hold = 0;
            for (int i = 0; i < anchors.Count; i++)
            {
                Anchor a = anchors[i];
                bool near = choosing && (a.Touch.Hover || a.Touch.HeldBy != null);
                if (choosing)
                {
                    a.Near = Mathf.MoveTowards(a.Near, near ? 1 : 0.55f, dt * 3);
                    a.Light.Power = 0.75f + 0.2f * Mathf.Sin(age * 2 + i * 2);
                    a.Light.Size = 0.16f * s.Rig.Scale;
                    a.Holder.transform.localScale = Vector3.one * s.Rig.Scale * (0.92f + 0.14f * a.Near);
                }
                a.Light.At = lights.Go.transform.InverseTransformPoint(a.Holder.transform.position + a.Holder.transform.forward * 0.02f * s.Rig.Scale);
                if (a.Material != null) a.Material.SetColor("_Color", Color.white * (0.55f + 0.6f * a.Near));
                a.Words.alpha = a.Near;
                if (a.Touch.HeldBy == null) continue;
                hold = a.Touch.HeldFor / TakeSeconds;
                ring.Transform.SetPositionAndRotation(a.Holder.transform.position - a.Holder.transform.forward * 0.01f * s.Rig.Scale, a.Holder.transform.rotation);
            }
            if (choosing) ring.Set(hold);
            lights.Draw(s.Rig.Head.position);
        }

        public void Exit()
        {
            if (root == null) return;
            if (dark)
            {
                Camera c = s.Rig.Camera;
                c.cullingMask = maskBefore; c.clearFlags = clearBefore; c.backgroundColor = colourBefore;
                foreach (Side side in new[] { Side.Left, Side.Right })
                {
                    HandView view = HandView.Of(side);
                    if (view != null && view.Model != null) Look.Layer(view.Model, 0);
                }
            }
            s.Audio.SetLoop(SoundIds.Muffled, false);
            s.Rig.InputLocked = wasLocked;
            letters?.Kill(); lights?.Kill(); veil?.Kill();
            // Dark until CM.App has put him back (BattleStage.ReturnTo blinks in the dark at once), then the morning comes slowly.
            if (dark) Waking.Begin(s.Rig, Short ? 0.6f : 0.9f);
            foreach (var t in painted) Look.Kill(t);
            foreach (var a in anchors) Look.Kill(a.Material);
            painted.Clear(); anchors.Clear();
            letters = null; lights = null; veil = null;
            Look.Kill(root.gameObject);
            root = null; hands = null;
            if (StoryStages.Returning == this) StoryStages.Returning = null;
            // Only she remembers with him. She says it once, after the first death.
            if (life <= 1) s.Audio.Say("g.first");
        }
    }

    /// Opens the eyes after a return. The scene is over by then, so this small object does it alone.
    internal sealed class Waking : MonoBehaviour
    {
        IPlayerRig rig;
        float seconds, age;

        public static void Begin(IPlayerRig rig, float seconds)
        {
            if (!Application.isPlaying) { rig.SetDarkness(0); return; }
            rig.SetDarkness(1);
            var w = new GameObject("Waking").AddComponent<Waking>();
            w.rig = rig; w.seconds = seconds;
        }

        void Update()
        {
            age += Mathf.Min(Time.deltaTime, 0.05f);
            rig.SetDarkness(1 - Look.Smooth(age / seconds));
            if (age >= seconds) Destroy(gameObject);
        }
    }
}
