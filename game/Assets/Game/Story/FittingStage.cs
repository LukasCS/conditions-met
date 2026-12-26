using System.Collections;
using CM.Contracts;
using TMPro;
using UnityEngine;

namespace CM.Story
{
    /// S0. Before the story: seated or standing, main hand, snap turn, start. Four things at one metre, and three small sliders
    /// for people who look for them.
    internal sealed class FittingStage : StoryStage
    {
        Touchable chair, glove, compass, door, voice, vignette, height;
        TextMeshPro chairText, gloveText, compassText, voiceText, vignetteText, heightText;
        Transform needle, doorLeaf, gloveSlot;
        GameObject gloveModel;
        GlowPoints dust;
        bool gloveIsLeft, start;
        float spin, open;

        public FittingStage(Shared shared) : base(StageIds.Fitting, shared) { }

        protected override bool CanSkip => false;

        protected override void Prepare()
        {
            Shared.DropRoom(); Shared.DropShrine(); Shared.DropStars();
            S.World.Hide();
            S.Rig.InputLocked = true;
            S.Rig.SetDarkness(1);
            S.Rig.Blink(Vector3.zero, 0, ViewLevel.Human);
            Backdrop.Inside(S, new Color(0.16f, 0.15f, 0.24f));
            HideHeroHands(false);
            start = false; open = 0;

            Vector3 eyes = S.Rig.Head.position;
            float table = Mathf.Clamp(eyes.y - 0.55f, 0.6f, 1.15f);
            var stand = new Shape();
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = Spot(i, 0);
                stand.Rod(p, p + Vector3.up * (table - 0.05f), 0.055f, 0.045f, Look.Lin("#4B4270"));
                stand.Rod(p + Vector3.up * (table - 0.05f), p + Vector3.up * table, 0.13f, 0.15f, Look.Lin("#6A5C94"), 24);
            }
            stand.Rod(Vector3.down * 0.02f, Vector3.zero, 2.2f, 2.2f, Look.Lin("#241E44"), 48);
            stand.Make("Stands", Root, Look.Painted);
            var lightObject = new GameObject("Light");
            lightObject.transform.SetParent(Root, false);
            lightObject.transform.position = new Vector3(0.3f, eyes.y + 0.9f, 0.1f);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point; light.range = 5; light.intensity = 2.4f; light.color = Look.Warm; light.shadows = LightShadows.Soft;

            chair = Hands.Add(new Touchable("fitting.chair", Small("room.chair", 0, table, 0.3f)));
            var slot = new GameObject("Glove");
            slot.transform.SetParent(Root, false);
            slot.transform.position = Spot(1, table + 0.13f);
            slot.transform.rotation = Quaternion.LookRotation(Vector3.up, Look.Flat(Vector3.zero - Spot(1, 0)));
            gloveSlot = slot.transform;
            glove = Hands.Add(new Touchable("fitting.glove", slot, new Bounds(Vector3.zero, new Vector3(0.13f, 0.06f, 0.24f))) { ShowsLook = false });
            compass = Hands.Add(new Touchable("fitting.compass", Compass(table)));
            door = Hands.Add(new Touchable("fitting.door", Door(table)));

            chairText = Label(0, table); gloveText = Label(1, table); compassText = Label(2, table);
            Label(3, table).text = "Start";
            Vector3 low = new Vector3(0, table - 0.27f, 0.76f);
            voice = Slider("fitting.voice", low + Vector3.left * 0.28f, out voiceText);
            vignette = Slider("fitting.vignette", low, out vignetteText);
            height = Slider("fitting.height", low + Vector3.right * 0.28f, out heightText);

            dust = new GlowPoints(Root);
            var random = new System.Random(3);
            for (int i = 0; i < 40; i++)
                dust.Add(new Vector3((float)random.NextDouble() * 5 - 2.5f, (float)random.NextDouble() * 2.6f, (float)random.NextDouble() * 3.4f + 0.4f), 0.006f + (float)random.NextDouble() * 0.012f, Look.Cool, 0.35f);
            Words();
        }

        static Vector3 Spot(int i, float y) { Vector3 p = Look.Yaw(-48 + i * 32) * 1.0f; p.y = y; return p; }

        GameObject Small(string id, int i, float y, float size)
        {
            GameObject go = S.Art.Create(id, Root);
            var probe = new Touchable("", go);
            go.transform.localScale = Vector3.one * (size / Mathf.Max(0.01f, probe.Local.size.y));
            go.transform.position = Spot(i, y);
            go.transform.rotation = Quaternion.Euler(0, Look.YawOf(-Spot(i, 0)) + 25, 0);
            return go;
        }

        GameObject Compass(float table)
        {
            Color brass = Look.Lin("#B08A45"), face = Look.Lin("#E7DCC0");
            GameObject go = new Shape().Rod(Vector3.zero, Vector3.up * 0.035f, 0.10f, 0.10f, brass, 32).Rod(Vector3.up * 0.035f, Vector3.up * 0.037f, 0.088f, 0.088f, face, 32)
                .Ring(Vector3.up * 0.037f, 0.094f, 0.007f, brass * 1.2f).Make("Compass", Root, Look.Painted);
            go.transform.position = Spot(2, table);
            go.transform.rotation = Quaternion.Euler(0, Look.YawOf(Spot(2, 0)), 0);
            var ticks = new Shape();
            for (int i = 0; i < 12; i++) ticks.Box(Look.Yaw(i * 30) * 0.076f + Vector3.up * 0.0385f, new Vector3(0.004f, 0.002f, 0.004f), Look.Lin("#5A4630"), 0);
            ticks.Make("Ticks", go.transform, Look.Painted, false);
            needle = new Shape().Rod(new Vector3(0, 0.043f, 0), new Vector3(0, 0.043f, 0.07f), 0.008f, 0, Look.Lin("#B4322E"), 6)
                .Rod(new Vector3(0, 0.043f, 0), new Vector3(0, 0.043f, -0.06f), 0.008f, 0, Look.Lin("#3A3550"), 6).Make("Needle", go.transform, Look.Painted, false).transform;
            return go;
        }

        GameObject Door(float table)
        {
            Color wood = Look.Lin("#7A4A2B"), frame = Look.Lin("#59351F");
            GameObject go = new Shape().Box(new Vector3(-0.095f, 0.16f, 0), new Vector3(0.03f, 0.32f, 0.04f), frame).Box(new Vector3(0.095f, 0.16f, 0), new Vector3(0.03f, 0.32f, 0.04f), frame)
                .Box(new Vector3(0, 0.325f, 0), new Vector3(0.22f, 0.03f, 0.04f), frame).Make("Door", Root, Look.Painted);
            go.transform.position = Spot(3, table);
            go.transform.rotation = Quaternion.LookRotation(Look.Flat(Spot(3, 0)));
            new Shape().Panel(0.16f, 0.30f, new Color(1, 0.62f, 0.26f, 0.9f), new Color(1, 0.8f, 0.5f, 0.9f), new Vector3(0, 0.155f, 0.012f)).Make("Beyond", go.transform, Look.Glow, false);
            GameObject leaf = new Shape().Box(new Vector3(0.08f, 0.155f, 0), new Vector3(0.156f, 0.30f, 0.018f), wood)
                .Box(new Vector3(0.08f, 0.225f, -0.011f), new Vector3(0.10f, 0.10f, 0.006f), wood * 1.25f).Box(new Vector3(0.08f, 0.09f, -0.011f), new Vector3(0.10f, 0.11f, 0.006f), wood * 1.25f)
                .Rod(new Vector3(0.138f, 0.155f, -0.008f), new Vector3(0.138f, 0.155f, -0.026f), 0.008f, 0.010f, Look.Lin("#D9B45A"), 10).Make("Leaf", go.transform, Look.Painted);
            leaf.transform.localPosition = new Vector3(-0.08f, 0, 0);
            doorLeaf = leaf.transform;
            return go;
        }

        TextMeshPro Label(int i, float table)
        {
            var t = Look.Text(Root, "", 0.026f, new Color(0.96f, 0.93f, 0.86f), 0.42f);
            t.transform.position = Spot(i, table + 0.44f);
            Look.Face(t.transform, S.Rig.Head.position);
            return t;
        }

        Touchable Slider(string id, Vector3 at, out TextMeshPro text)
        {
            GameObject go = new Shape().Box(Vector3.zero, new Vector3(0.24f, 0.055f, 0.02f), Look.Lin("#3A3262")).Make(id, Root, Look.Painted, false);
            go.transform.position = at;
            go.transform.rotation = Quaternion.LookRotation(at - S.Rig.Head.position);
            text = Look.Text(go.transform, "", 0.016f, new Color(0.85f, 0.84f, 0.92f));
            text.transform.localPosition = new Vector3(0, 0, -0.013f);
            return Hands.Add(new Touchable(id, go));
        }

        void Words()
        {
            GameSettings g = S.Settings;
            chairText.text = (g.Seated ? "Seated" : "Standing") + "\n<size=60%>touch to change</size>";
            string with = MainHand.Source == HandSourceKind.TrackedHand ? "real hands" : MainHand.Source == HandSourceKind.Controller ? "controllers" : "no headset";
            gloveText.text = (g.LeftHanded ? "Left hand" : "Right hand") + "\n<size=60%>" + with + "</size>";
            compassText.text = "Turn " + g.SnapDegrees + "\u00b0\n<size=60%>touch to change</size>";
            voiceText.text = "Voice " + Mathf.RoundToInt(g.Volume * 100) + " %";
            vignetteText.text = g.Vignette ? "Soft edge on" : "Soft edge off";
            heightText.text = "Land " + (g.LandHeightOffset > 0 ? "+" : "") + Mathf.RoundToInt(g.LandHeightOffset * 100) + " cm";
            if (gloveModel != null && gloveIsLeft == g.LeftHanded) return;
            gloveIsLeft = g.LeftHanded;
            if (gloveModel != null) Look.Kill(gloveModel);
            // The model stands in its rest pose: finger tips up, back of the hand to the player.
            gloveModel = S.Art.Create(gloveIsLeft ? ArtIds.HandLeft : ArtIds.HandRight, gloveSlot);
            gloveModel.transform.localPosition = Vector3.zero;
            var hand = new GhostHand(gloveIsLeft ? Side.Left : Side.Right);
            hand.Set(new Pose(gloveSlot.position, gloveSlot.rotation), 0.12f, 0, 1);
            HandPlacer.Pose(gloveModel, hand);
        }

        protected override IEnumerator Script()
        {
            yield return Over(1.2f, k => S.Rig.SetDarkness(1 - Look.Smooth(k)));
            door.Hint = 0.35f;
            while (!start) yield return null;
            S.Audio.Play("ui.drop", door.Middle, 0.8f);
            chair.On = glove.On = compass.On = door.On = voice.On = vignette.On = height.On = false;
            yield return Over(1.0f, k => open = k);
            yield return Over(1.4f, k => S.Rig.SetDarkness(Look.Smooth(k)));
        }

        protected override void Frame()
        {
            GameSettings g = S.Settings;
            bool changed = false;
            if (chair.Touched) { g.Seated = !g.Seated; changed = true; }
            if (glove.Touched) { g.LeftHanded = !g.LeftHanded; changed = true; }
            if (compass.Touched) { g.SnapDegrees = g.SnapDegrees == 30 ? 45 : 30; changed = true; }
            if (voice.Touched) { g.Volume = g.Volume >= 0.99f ? 0.2f : Mathf.Min(1, g.Volume + 0.2f); changed = true; }
            if (vignette.Touched) { g.Vignette = !g.Vignette; changed = true; }
            if (height.Touched) { g.LandHeightOffset = g.LandHeightOffset >= 0.39f ? -0.4f : Mathf.Round((g.LandHeightOffset + 0.1f) * 10) / 10; changed = true; }
            if (door.Touched) start = true;
            if (changed) S.Audio.Play("ui.pick", MainHand.PinchPoint, 0.6f);
            Words();
            spin = Mathf.Lerp(spin, g.SnapDegrees, Dt * 6);
            needle.localRotation = Quaternion.Euler(0, spin + Mathf.Sin(Age * 1.7f) * 2, 0);
            doorLeaf.localRotation = Quaternion.Euler(0, -100 * Look.Smooth(open), 0);
            for (int i = 0; i < dust.All.Count; i++)
            {
                var p = dust.All[i];
                p.At += new Vector3(Mathf.Sin(Age * 0.3f + i) * 0.01f, 0.012f, 0) * Dt;
                if (p.At.y > 2.8f) p.At.y = 0;
                p.Power = 0.18f + 0.15f * Mathf.Sin(Age + i * 1.7f);
            }
            dust.Draw(S.Rig.Head.position);
        }
    }
}
