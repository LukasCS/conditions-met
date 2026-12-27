using System;
using System.Collections;
using System.Collections.Generic;
using CM.Contracts;
using TMPro;
using UnityEngine;

namespace CM.Story
{
    /// One or two lines of text on a dark plate in the air. Readable before sky, snow and grass.
    internal sealed class Plate
    {
        static readonly Color Low = new Color(0.012f, 0.010f, 0.030f), High = new Color(0.022f, 0.018f, 0.055f);
        public readonly GameObject Go;
        readonly TextMeshPro text;
        readonly Material back;
        float shown, scale;
        string next = "";

        public Plate(Transform parent, Vector3 at, Vector3 eyes, float width, float high, float capital, float scale = 1)
        {
            this.scale = scale;
            Go = new GameObject("Plate of words");
            Go.transform.SetParent(parent, false);
            Go.transform.position = at;
            Go.transform.localScale = Vector3.one * scale;
            Look.Face(Go.transform, eyes);
            back = Look.Picture(Color.white);
            new Shape().Panel(width, high, Low, High).Make("Back", Go.transform, back, false).transform.localPosition = new Vector3(0, 0, 0.006f);
            text = Look.DarkEdge(Look.Text(Go.transform, "", capital, new Color(0.97f, 0.95f, 0.90f), width * 0.94f));
            text.lineSpacing = -8;
            Go.SetActive(false);
        }

        /// Call it every frame. An empty text lets the plate go.
        public void Show(string words, float deltaTime)
        {
            if (words != next && words != "") { next = words; text.text = words; }
            shown = Mathf.MoveTowards(shown, words == "" ? 0 : 1, deltaTime * 5);
            bool on = shown > 0.02f;
            if (Go.activeSelf != on) Go.SetActive(on);
            if (on) Go.transform.localScale = Vector3.one * scale * Mathf.Lerp(0.85f, 1, Look.Smooth(shown));
            text.alpha = shown;
        }

        public static TextMeshPro Line(Transform parent, string words, float capital, Color colour, float y, float width = 0)
        {
            TextMeshPro t = Look.DarkEdge(Look.Text(parent, words, capital, colour, width));
            t.transform.localPosition = new Vector3(0, y, 0);
            return t;
        }
    }

    /// A stone with words, standing in the air at arm's length. A pinch or the trigger, held for a moment, takes it. While he holds, a line of light fills.
    internal sealed class WordStone
    {
        public const float Width = 0.50f, High = 0.088f;
        public readonly Touchable Touch;
        public readonly GameObject Go;
        readonly float seconds;
        readonly Transform line;

        public WordStone(Toucher hands, Transform parent, string id, string words, string under, Vector3 at, Vector3 eyes, float seconds, bool main, float scale = 1)
        {
            this.seconds = seconds;
            Go = new Shape().Box(Vector3.zero, new Vector3(Width, High, 0.03f), Look.Lin(main ? "#4A3A86" : "#352D5E"), 0.012f)
                .Box(new Vector3(0, -High / 2 + 0.010f, -0.0155f), new Vector3(Width * 0.9f, 0.005f, 0.003f), Look.Lin("#6C5EA6"), 0).Make("Stone " + id, parent, Look.Painted, false);
            Go.transform.position = at;
            Go.transform.localScale = Vector3.one * scale;
            Go.transform.rotation = Quaternion.LookRotation(at - eyes);
            bool two = !string.IsNullOrEmpty(under);
            var big = Look.Text(Go.transform, words, 0.0265f, main ? new Color(1f, 0.88f, 0.55f) : new Color(0.96f, 0.94f, 0.90f));
            big.transform.localPosition = new Vector3(0, two ? 0.017f : 0.004f, -0.0175f);
            if (two) Look.Text(Go.transform, under, 0.0165f, new Color(0.86f, 0.85f, 0.94f)).transform.localPosition = new Vector3(0, -0.017f, -0.0175f);
            line = new Shape().Panel(Width * 0.9f, 0.007f, Look.Gold, Look.Gold, new Vector3(Width * 0.45f, 0)).Make("Line", Go.transform, Look.Picture(Color.white), false).transform;
            line.localPosition = new Vector3(-Width * 0.45f, -High / 2 + 0.010f, -0.0185f);
            line.gameObject.SetActive(false);
            Touch = hands.Add(new Touchable(id, Go, new Bounds(Vector3.zero, new Vector3(Width, High, 0.05f))) { On = false, Hint = main ? 0.25f : 0 });
        }

        public bool Taken { get; private set; }

        public void Tick()
        {
            float held = Taken ? 1 : Touch.HeldBy != null ? Mathf.Clamp01(Touch.HeldFor / seconds) : 0;
            if (line.gameObject.activeSelf != held > 0) line.gameObject.SetActive(held > 0);
            if (held > 0) line.localScale = new Vector3(Mathf.Max(0.01f, held), 1, 1);
            if (held >= 1) Taken = true;
        }
    }

    /// Some word stones below each other, straight before him. The scene waits until one is taken.
    internal sealed class StoneColumn
    {
        readonly Services s;
        readonly Toucher hands;
        readonly Transform parent;
        readonly Vector3 top;
        readonly float scale;
        readonly List<WordStone> stones = new List<WordStone>();

        /// top = the place of the first stone.
        public StoneColumn(Services s, Toucher hands, Transform parent, Vector3 top, float scale = 1) { this.s = s; this.hands = hands; this.parent = parent; this.top = top; this.scale = scale; }

        public WordStone Add(string id, string words, string under = "", float seconds = 0.45f, bool main = false)
        {
            var stone = new WordStone(hands, parent, id, words, under, top + Vector3.down * (stones.Count * 0.106f * scale), s.Rig.Head.position, seconds, main, scale);
            stones.Add(stone);
            return stone;
        }

        public WordStone Taken { get { foreach (var x in stones) if (x.Taken) return x; return null; } }

        public void On(bool on) { foreach (var x in stones) x.Touch.On = on; }
        public void Tick() { foreach (var x in stones) x.Tick(); }

        public IEnumerator Wait()
        {
            On(true);
            yield return (Func<bool>)(() => Taken != null);
            On(false);
            s.Audio.Play("ui.pick", Taken.Touch.Middle, 0.8f);
        }
    }

    /// Letters with a gold edge: the name of the game and the names of the missions.
    internal static class BigWords
    {
        public static TextMeshPro Make(Transform parent, string words, float capital, float width = 0)
        {
            TextMeshPro t = Look.Text(parent, words, capital, Color.white, width);
            Look.GoldEdge(t);
            return t;
        }
    }
}