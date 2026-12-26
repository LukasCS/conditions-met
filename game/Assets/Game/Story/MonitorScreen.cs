using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using TMPro;
using UnityEngine;

namespace CM.Story
{
    /// The picture on the computer in the bedroom: the title, six battles, the rank, the chat, the update and PLAY.
    internal sealed class MonitorScreen
    {
        public const float Width = 0.62f, Height = 0.35f;
        const int Own = 9, Foes = 11;
        static readonly string[] Ranks = { "61,322", "48,210", "9,034", "871", "56", "4", "1" };
        // The players who know him. He is never named.
        static readonly string[] Chat =
        {
            "rank 1 is online", "that valley again. nobody plays it like that", "ten years, and still the best", "how do you even beat him",
            "you dont. nobody does", "he will be first in the update too"
        };

        sealed class Mark { public Transform T; public Vector2 At, Home; public float DiesAt; public bool Foe; }

        readonly Services s;
        readonly GameObject root, back, game, update;
        readonly Material backMaterial, valley;
        readonly Texture2D picture;
        readonly GameObject stateBand;
        readonly TextMeshPro title, under, rank, rankTitle, state, chat, updateTitle, percent, playText;
        readonly GameObject barBack, bar, button, rankBox;
        readonly List<Mark> marks = new List<Mark>();
        readonly Material red, violet, barMaterial, buttonMaterial, dark;
        readonly System.Random random = new System.Random(5);
        float battle = -1, chatFor = -1, power, wantedPower = 0.25f, time;
        int shownRank;
        Color wantedLight = new Color(0.42f, 0.58f, 1f);

        public readonly GameObject Button;
        public Color LightColour { get; private set; } = new Color(0.42f, 0.58f, 1f);
        /// Strength of the light in the room.
        public float Power => power;
        public Vector3 Middle => root.transform.position;
        /// Out of the screen into the room.
        public Vector3 Front => -root.transform.forward;

        public MonitorScreen(Services services, Transform glass, bool realGlass)
        {
            s = services;
            root = new GameObject("Picture");
            root.transform.SetParent(glass, false);
            // The glass looks to +Z, pictures and text look to -Z.
            Vector3 middle = new Vector3(0, 0.3f, 0.05f);
            if (realGlass)
            {
                var mesh = glass.GetComponent<MeshFilter>();
                middle = mesh != null && mesh.sharedMesh != null ? mesh.sharedMesh.bounds.center + Vector3.forward * mesh.sharedMesh.bounds.extents.z : Vector3.zero;
            }
            root.transform.localPosition = middle + Vector3.forward * 0.002f;
            root.transform.localRotation = Quaternion.Euler(0, 180, 0);

            dark = Look.Picture(new Color(0.02f, 0.025f, 0.05f));
            backMaterial = Look.Picture(new Color(0.02f, 0.025f, 0.05f));
            back = new Shape().Panel(Width, Height, new Color(0.5f, 0.5f, 0.6f), Color.white).Make("Back", root.transform, backMaterial, false);
            red = Look.Picture(new Color(1f, 0.78f, 0.32f)); violet = Look.Picture(new Color(0.72f, 0.3f, 0.95f));

            game = Group("Game");
            picture = Pictures.Moment(SimFactory.Create(new MatchSetup()), 288, 216, new Rect(20, 24, 224, 168), false);
            valley = Look.Picture(Color.white, picture);
            Place(new Shape().Panel(0.40f, 0.30f, Color.white, Color.white).Make("Valley", game.transform, valley, false), -0.095f, -0.005f, 1);
            Place(new Shape().Panel(0.18f, 0.30f, Color.white, Color.white).Make("Side", game.transform, dark, false), 0.21f, -0.005f, 1);
            for (int i = 0; i < Own + Foes; i++)
            {
                bool foe = i >= Own;
                var go = new Shape().Panel(0.008f, 0.011f, Color.white, Color.white).Make(foe ? "Foe" : "Soldier", game.transform, foe ? violet : red, false);
                marks.Add(new Mark { T = go.transform, Foe = foe });
            }
            rankBox = Group("Rank", game.transform);
            Words(rankBox.transform, "RANK", 0.0085f, new Color(0.65f, 0.72f, 0.9f), 0.21f, 0.125f);
            rank = Words(rankBox.transform, Ranks[0], 0.020f, Look.Gold, 0.21f, 0.092f);
            // His title, in the words of the owner. Two lines, only when he is the first.
            rankTitle = Words(rankBox.transform, StoryText.Get("screen.title"), 0.0098f, new Color(1f, 0.90f, 0.62f), 0.21f, 0.062f, 0.140f);
            rankTitle.gameObject.SetActive(false);
            chat = Words(game.transform, "", 0.0076f, new Color(0.8f, 0.86f, 0.95f), 0.21f, -0.022f, 0.168f, TextAlignmentOptions.TopLeft);
            stateBand = new Shape().Panel(0.40f, 0.052f, Color.white, Color.white).Make("Band", game.transform, dark, false);
            Place(stateBand, -0.095f, 0.0f, 5);
            state = Words(game.transform, "", 0.026f, Look.Gold, -0.095f, 0.0f);

            title = Words(root.transform, "EVERBANNER", 0.040f, Look.Gold, 0, 0.055f);
            under = Words(root.transform, "click to play", 0.010f, new Color(0.75f, 0.8f, 0.95f), 0, -0.105f);

            update = Group("Update");
            Place(new Shape().Panel(Width, Height, new Color(0.015f, 0.025f, 0.10f), new Color(0.05f, 0.07f, 0.26f)).Make("Night", update.transform, Look.Picture(Color.white), false), 0, 0, 1);
            var rays = new Shape();
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8, w = 0.075f;
                Vector3 m = new Vector3(0, 0.05f), p = m + new Vector3(Mathf.Cos(a - w), Mathf.Sin(a - w)) * 0.5f, q = m + new Vector3(Mathf.Cos(a + w), Mathf.Sin(a + w)) * 0.5f;
                Color gold = new Color(0.55f, 0.36f, 0.08f, 0.55f), none = new Color(0, 0, 0, 0);
                rays.Quad(m, Inside(m, p), Inside(m, q), m, gold, none);
            }
            Place(rays.Make("Rays", update.transform, Look.Glow, false), 0, 0, 2);
            updateTitle = Words(update.transform, "EVERBANNER\n<size=62%>THE UPDATE</size>", 0.036f, new Color(1f, 0.86f, 0.5f), 0, 0.062f);
            barMaterial = Look.Picture(new Color(0.95f, 0.72f, 0.25f));
            barBack = new Shape().Panel(0.36f, 0.014f, Color.white, Color.white).Make("Bar back", update.transform, dark, false);
            Place(barBack, 0, -0.045f, 3);
            bar = new Shape().Panel(0.354f, 0.009f, Color.white, Color.white).Make("Bar", update.transform, barMaterial, false);
            percent = Words(update.transform, "0 %", 0.0095f, new Color(0.9f, 0.88f, 0.75f), 0, -0.068f);
            buttonMaterial = Look.Picture(new Color(0.93f, 0.66f, 0.18f));
            button = new GameObject("Play");
            button.transform.SetParent(update.transform, false);
            Place(button, 0, -0.105f, 4);
            new Shape().Panel(0.17f, 0.056f, new Color(0.6f, 0.45f, 0.3f), Color.white).Make("Face", button.transform, buttonMaterial, false);
            playText = Words(button.transform, "PLAY", 0.024f, new Color(0.10f, 0.08f, 0.22f), 0, 0);
            Button = button;
            ShowOff();
        }

        static Vector3 Inside(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            float k = Mathf.Min(1, Mathf.Min((Width / 2 - Mathf.Abs(from.x)) / Mathf.Max(1e-4f, Mathf.Abs(d.x)), ((d.y > 0 ? Height / 2 - from.y : Height / 2 + from.y)) / Mathf.Max(1e-4f, Mathf.Abs(d.y))));
            return from + d * k;
        }

        GameObject Group(string name, Transform parent = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : root.transform, false);
            return go;
        }

        void State(string words) { state.text = words; stateBand.SetActive(words != ""); }

        static void Place(GameObject go, float x, float y, int layer) => go.transform.localPosition = new Vector3(x, y, -0.0012f * layer);

        TextMeshPro Words(Transform parent, string text, float capital, Color colour, float x, float y, float width = 0, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var t = Look.Text(parent, text, capital, colour, width, align);
            t.transform.localPosition = new Vector3(x, y, -0.0065f);
            if (width > 0) t.rectTransform.sizeDelta = new Vector2(width, 0.1f);
            return t;
        }

        // ---------------------------------------------------------------- what is shown

        void Only(bool titleOn, bool gameOn, bool updateOn)
        {
            title.gameObject.SetActive(titleOn); under.gameObject.SetActive(titleOn);
            game.SetActive(gameOn); update.SetActive(updateOn);
        }

        public void ShowOff()
        {
            Only(false, false, false);
            back.SetActive(true);
            backMaterial.SetColor("_Color", new Color(0.03f, 0.04f, 0.075f));
            wantedPower = 0.3f; wantedLight = new Color(0.42f, 0.55f, 1f);
        }

        public void ShowTitle()
        {
            Only(true, true, false);
            rankBox.SetActive(false); chat.text = ""; State("");
            valley.SetColor("_Color", new Color(0.30f, 0.32f, 0.42f));
            foreach (var m in marks) m.T.gameObject.SetActive(false);
            backMaterial.SetColor("_Color", new Color(0.04f, 0.05f, 0.11f));
            wantedPower = 0.95f; wantedLight = new Color(0.5f, 0.66f, 1f);
        }

        /// One battle after a click: about 1.4 s. n = 1..6.
        public void ShowBattle(int n)
        {
            Only(false, true, false);
            rankBox.SetActive(true);
            shownRank = n;
            rank.text = Ranks[n - 1];
            rankTitle.gameObject.SetActive(false);
            State("");
            valley.SetColor("_Color", Color.white);
            battle = 0;
            for (int i = 0; i < marks.Count; i++)
            {
                Mark m = marks[i];
                int k = m.Foe ? i - Own : i;
                float jitter = (float)random.NextDouble();
                m.Home = m.Foe ? new Vector2(0.045f + k % 4 * 0.016f + jitter * 0.008f, 0.085f - k / 4 * 0.022f - n % 3 * 0.03f) : new Vector2(-0.235f + k % 3 * 0.016f, -0.06f - k / 3 * 0.022f + jitter * 0.008f + n % 2 * 0.03f);
                m.DiesAt = m.Foe ? 0.55f + 0.7f * k / Foes : 9;
                m.At = m.Home;
                m.T.gameObject.SetActive(true);
            }
            wantedPower = 1.05f; wantedLight = new Color(0.62f, 0.8f, 0.95f);
        }

        public bool BattleOver => battle < 0;

        /// Short lines of players who know him, one after another.
        public void ShowChat() { chatFor = 0; }

        /// The big update. progress 0..1 of the bar; at 1 the button is there.
        public void ShowUpdate(float progress)
        {
            Only(false, false, true);
            barBack.SetActive(progress < 1); bar.SetActive(progress < 1); percent.gameObject.SetActive(progress < 1);
            button.SetActive(progress >= 1);
            Bar(progress);
            wantedPower = 1.1f; wantedLight = new Color(0.95f, 0.78f, 0.55f);
        }

        /// He pressed PLAY. It says "Starting" and does not start.
        public void ShowStarting(float progress)
        {
            ShowUpdate(0);
            Bar(progress);
            percent.text = "Starting";
        }

        /// PLAY waits on the screen while he dies.
        public void ShowPlayAgain() => ShowUpdate(1);

        void Bar(float progress)
        {
            progress = Mathf.Clamp01(progress);
            bar.transform.localScale = new Vector3(Mathf.Max(0.001f, progress), 1, 1);
            bar.transform.localPosition = new Vector3(-0.177f * (1 - progress), -0.045f, -0.0048f);
            percent.text = Mathf.RoundToInt(progress * 100) + " %";
        }

        public void HoverButton(bool hover) => buttonMaterial.SetColor("_Color", hover ? new Color(1f, 0.85f, 0.42f) : new Color(0.93f, 0.66f, 0.18f));

        /// A light that changes at once would be a flash, so the light of the screen always moves slowly.
        public void Tick(float deltaTime)
        {
            time += deltaTime;
            power = Mathf.MoveTowards(power, wantedPower, deltaTime / 0.9f);
            Color c = LightColour;
            for (int i = 0; i < 3; i++) c[i] = Mathf.MoveTowards(c[i], wantedLight[i], deltaTime / 0.9f);
            LightColour = c;
            if (title.gameObject.activeSelf) under.alpha = 0.65f + 0.35f * Mathf.Sin(time * 2);

            if (chatFor >= 0)
            {
                chatFor += deltaTime;
                int lines = Mathf.Min(Chat.Length, 1 + (int)(chatFor / 1.1f));
                chat.text = string.Join("\n", Chat, 0, lines);
                if (lines == Chat.Length) chatFor = -1;
            }
            if (battle < 0) return;
            battle += deltaTime;
            Vector2 goal = new Vector2(0.01f, 0.03f);
            for (int i = 0; i < marks.Count; i++)
            {
                Mark m = marks[i];
                float go = Look.Smooth(battle / 1.0f);
                // He leads them in two lines against the foes, and round their side.
                int k = m.Foe ? i - Own : i;
                Vector2 line = new Vector2(-0.030f + k / 5 * -0.017f + (k % 5 - 2) * 0.007f, 0.045f - (k % 5 - 2) * 0.019f);
                Vector2 to = m.Foe ? Vector2.Lerp(m.Home, goal, 0.45f) : line;
                m.At = Vector2.Lerp(m.Home, to, go);
                m.T.localPosition = new Vector3(m.At.x, m.At.y + Mathf.Abs(Mathf.Sin(battle * 14 + i)) * 0.003f, -0.004f);
                if (battle > m.DiesAt && m.T.gameObject.activeSelf) m.T.gameObject.SetActive(false);
            }
            if (battle < 1.4f) return;
            battle = -1;
            State("VICTORY");
            rank.text = Ranks[Mathf.Clamp(shownRank, 0, Ranks.Length - 1)];
            rankTitle.gameObject.SetActive(rank.text == "1");
        }

        public void Kill() { Look.Kill(picture); }
    }
}
