// A short text in the world, turned to the eyes. The size is the height of a capital letter in the units of its parent.
using TMPro;
using UnityEngine;

namespace CM.Battle
{
    internal sealed class Label
    {
        static Material outlined;
        readonly TextMeshPro text;
        string shown = "";

        public readonly Transform T;
        public string Text => shown;

        public Label(Transform parent, float letterHeight, Color32 color, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            text = go.AddComponent<TextMeshPro>();
            T = go.transform;                                     // only now: the text replaces the transform by its own
            if (outlined == null) outlined = Resources.Load<Material>("Fonts & Materials/LiberationSans SDF - Outline");
            if (outlined != null) text.fontSharedMaterial = outlined;
            text.enableAutoSizing = false;
            text.fontSize = 10;                                   // one em = one unit, a capital letter is 0.72 em
            text.fontStyle = FontStyles.Bold;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.alignment = align;
            text.color = color;
            text.rectTransform.sizeDelta = new Vector2(20, 2);
            text.rectTransform.pivot = align == TextAlignmentOptions.Left ? new Vector2(0, 0.5f) : new Vector2(0.5f, 0.5f);
            text.sortingOrder = 5;
            var r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            SetHeight(letterHeight);
        }

        public void SetHeight(float letterHeight) { T.localScale = Vector3.one * (letterHeight / 0.72f); }
        /// Makes text only when it is new.
        public void Set(string value)
        {
            if (value == shown) return;
            shown = value; text.text = value;
            rows = 1; foreach (char c in value) if (c == '\n') rows++;
        }
        int rows = 1;

        /// A dark plate behind centred words, so they can be read on snow, copper and grass.
        public void Plate(QuadBatch air, float alpha = 0.6f)
        {
            if (shown == "") return;
            float s = T.lossyScale.x, wide = (text.preferredWidth * 0.5f + 0.45f) * s, high = (rows * 0.58f + 0.2f) * s;
            air.Plane(T.position + T.forward * (0.12f * s), T.right * wide, T.up * high, Paint.Night.With(alpha), Mark.Solid);
        }
        public void Tint(Color32 color) { if (!text.color.Equals((Color)color)) text.color = color; }
        public void Fade(float alpha) { if (Mathf.Abs(text.alpha - alpha) > 0.01f) text.alpha = alpha; }
        public void Show(bool on) { if (T.gameObject.activeSelf != on) T.gameObject.SetActive(on); }
        /// Half the width of the text in the units of its parent.
        public float HalfWidth => text.preferredWidth * T.localScale.x * 0.5f;
        public bool Visible => T.gameObject.activeSelf;

        /// Upright and readable from the eyes.
        public void Face(Vector3 eyes) => T.rotation = Facing(T.position, eyes);

        /// The way to the right of the head, level. Lines of text follow it: text beside a player who looks down would lean over otherwise.
        public static Vector3 Right = Vector3.right;

        public static Quaternion Facing(Vector3 from, Vector3 eyes)
        {
            Vector3 d = from - eyes, up = Vector3.Cross(d, Right);
            if (d.sqrMagnitude < 1e-6f) return Quaternion.identity;
            return Quaternion.LookRotation(d, up.sqrMagnitude > 0.05f * d.sqrMagnitude ? up : Vector3.up);
        }

        /// The height of letters that are this many degrees high for these eyes.
        public static float Size(Vector3 at, Vector3 eyes, float degrees) => Vector3.Distance(at, eyes) * degrees * Mathf.Deg2Rad;
    }
}
