// The words of a line as text in the world: 1.5 m in front of the player, a little below the eyes, readable over sky,
// grass and black. It stays where it was put and is never stuck to the face (DESIGN.md 13).
using System;
using CM.Contracts;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CM.Audio
{
    public enum CaptionStyle { Plain, Thought, Goddess }

    public sealed class CaptionView : ICaptions, IDisposable
    {
        public const float Distance = 1.5f;          // real metres
        public const float FontSize = 0.55f;         // gives capital letters of about 4 cm
        const float Width = 1.15f, FadeSeconds = 0.25f;

        static readonly int ColorId = Shader.PropertyToID("_Color"), HalfSizeId = Shader.PropertyToID("_HalfSize"),
            FadeId = Shader.PropertyToID("_Fade");

        readonly Services services;
        readonly Transform fallbackParent;
        readonly Action stopVoice;

        GameObject box;
        TextMeshPro text;
        Transform panel;
        Material textMaterial, panelMaterial;
        Mesh panelMesh;
        float age, length;
        ViewLevel placedAt;

        internal CaptionView(Services services, Transform fallbackParent, Action stopVoice)
        {
            this.services = services;
            this.fallbackParent = fallbackParent;
            this.stopVoice = stopVoice;
        }

        public TextMeshPro Label => text;
        public bool Visible => box != null && box.activeSelf;

        public static CaptionStyle StyleOf(string lineId) =>
            lineId.StartsWith("thought.") ? CaptionStyle.Thought :
            lineId.StartsWith("g.") || lineId.StartsWith("goddess.") || lineId.StartsWith("c.") ? CaptionStyle.Goddess : CaptionStyle.Plain;

        public void Show(string words, float seconds) => Show(words, seconds, CaptionStyle.Plain);

        public void Show(string words, float seconds, CaptionStyle style)
        {
            if (box == null) Build();
            if (box == null) return;
            age = 0;
            length = seconds;
            box.SetActive(true);
            text.text = words;
            text.fontStyle = style == CaptionStyle.Thought ? FontStyles.Italic : FontStyles.Normal;
            textMaterial.SetColor(ColorId, style == CaptionStyle.Goddess ? new Color(1f, 0.85f, 0.52f)
                : style == CaptionStyle.Thought ? new Color(0.84f, 0.87f, 0.98f) : new Color(0.99f, 0.97f, 0.93f));
            text.ForceMeshUpdate(true, true);

            Bounds bounds = text.textBounds;
            var half = new Vector2(bounds.extents.x + 0.045f, bounds.extents.y + 0.032f);
            panel.localPosition = new Vector3(bounds.center.x, bounds.center.y, 0.001f);
            panel.localScale = new Vector3(half.x, half.y, 1);
            panelMaterial.SetVector(HalfSizeId, half);
            Place();
            Fade(0);
        }

        /// Ends the line: the text goes away and the voice stops.
        public void Clear()
        {
            if (box != null) box.SetActive(false);
            stopVoice?.Invoke();
        }

        /// Takes the text away and lets the voice go on: the player reads no captions.
        internal void Hide() { if (box != null) box.SetActive(false); }

        internal void Tick(float deltaTime)
        {
            if (!Visible) return;
            age += deltaTime;
            if (age >= length) { box.SetActive(false); return; }
            // after a change of view level the head is somewhere else: put the text in front of it again
            if (services.Rig != null && services.Rig.Level != placedAt) Place();
            Fade(Mathf.Clamp01(Mathf.Min(age / FadeSeconds, (length - age) / FadeSeconds)));
        }

        /// Edit mode tests and pictures: show it fully, without waiting for the fade.
        public void ShowFully() { if (box != null) Fade(1); }

        void Fade(float amount)
        {
            textMaterial.SetFloat(FadeId, amount);
            panelMaterial.SetFloat(FadeId, amount);
        }

        void Place()
        {
            IPlayerRig rig = services.Rig;
            if (rig == null || rig.Root == null || rig.Head == null)
            {
                box.transform.SetParent(fallbackParent, false);
                box.transform.localPosition = new Vector3(0, 1.3f, Distance);
                box.transform.localRotation = Quaternion.identity;
                return;
            }
            // Parented to the rig: it moves with a blink, not with the head. One unit under the rig is one real metre.
            box.transform.SetParent(rig.Root, false);
            box.transform.localScale = Vector3.one;
            placedAt = rig.Level;
            Vector3 eyes = rig.Root.InverseTransformPoint(rig.Head.position);
            Vector3 look = rig.Root.InverseTransformDirection(rig.Head.forward);
            float yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
            float down = -Mathf.Asin(Mathf.Clamp(look.y, -1, 1)) * Mathf.Rad2Deg;       // positive = looking down
            down = Mathf.Clamp(down, -10, 40) + 11;
            Quaternion turn = Quaternion.Euler(down, yaw, 0);
            box.transform.localPosition = eyes + turn * Vector3.forward * Distance;
            box.transform.localRotation = turn;
        }

        void Build()
        {
            Shader shader = Shader.Find("CM/Caption");
            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            if (shader == null || font == null) { Debug.LogError("CM AUDIO captions need the shader CM/Caption and the TextMeshPro files"); return; }

            box = new GameObject("Caption");
            var label = new GameObject("Words");
            label.transform.SetParent(box.transform, false);
            text = label.AddComponent<TextMeshPro>();
            text.font = font;
            textMaterial = new Material(shader) { name = "CM caption words", renderQueue = 4901 };
            textMaterial.mainTexture = font.atlasTexture;
            text.fontSharedMaterial = textMaterial;
            text.extraPadding = true;
            text.richText = false;                          // the lines are shown exactly as written
            text.fontSize = FontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            text.rectTransform.sizeDelta = new Vector2(Width, 0.4f);

            var back = new GameObject("Back");
            back.transform.SetParent(box.transform, false);
            panel = back.transform;
            panelMesh = new Mesh { name = "CM caption back" };
            panelMesh.vertices = new[] { new Vector3(-1, -1), new Vector3(-1, 1), new Vector3(1, 1), new Vector3(1, -1) };
            panelMesh.uv = new[] { new Vector2(-1, -1), new Vector2(-1, 1), new Vector2(1, 1), new Vector2(1, -1) };
            panelMesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            panelMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            back.AddComponent<MeshFilter>().sharedMesh = panelMesh;
            var renderer = back.AddComponent<MeshRenderer>();
            panelMaterial = new Material(shader) { name = "CM caption back", renderQueue = 4900 };
            panelMaterial.SetFloat("_Panel", 1);
            panelMaterial.SetColor(ColorId, new Color(0.07f, 0.06f, 0.14f, 0.62f));
            renderer.sharedMaterial = panelMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        public void Dispose()
        {
            Destroy(box);
            Destroy(textMaterial);
            Destroy(panelMaterial);
            Destroy(panelMesh);
        }

        static void Destroy(Object thing)
        {
            if (thing == null) return;
            if (Application.isPlaying) Object.Destroy(thing);
            else Object.DestroyImmediate(thing);
        }
    }
}
