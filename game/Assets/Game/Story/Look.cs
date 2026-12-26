using System.Reflection;
using CM.Contracts;
using TMPro;
using UnityEngine;

namespace CM.Story
{
    /// Materials, colours and text that all scenes share.
    internal static class Look
    {
        /// Drawn over the veil: stars, letters and the lights of the anchors.
        public const int OverVeil = 3950;

        static Material painted, glow, glowOver, outline;

        public static Material Painted => painted != null ? painted : painted = new Material(Shader.Find(ShaderNames.Painted)) { name = "Story painted" };
        public static Material Glow => glow != null ? glow : glow = NewGlow();
        public static Material GlowOver { get { if (glowOver == null) { glowOver = NewGlow(); glowOver.renderQueue = OverVeil; } return glowOver; } }

        static Material line;
        /// For LineRenderer.
        public static Material Line => line != null ? line : line = new Material(Resources.Load<Shader>("CMStoryLine")) { name = "Story line" };

        static Material NewGlow()
        {
            var m = new Material(Shader.Find(ShaderNames.Glow)) { name = "Story glow" };
            m.SetColor("_Color", Color.white);
            return m;
        }

        public static Material Picture(Color colour, Texture texture = null)
        {
            var m = new Material(Resources.Load<Shader>("CMStoryPicture")) { name = "Story picture" };
            m.SetColor("_Color", colour);
            if (texture != null) m.SetTexture("_MainTex", texture);
            return m;
        }

        /// A colour as painters write it, for text, lights and material colours.
        public static Color Rgb(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

        /// The same colour for vertex colours, which the CM shaders read as linear numbers.
        public static Color Lin(string hex) => Rgb(hex).linear;

        public static readonly Color Gold = Rgb("#F2C14E"), Warm = Rgb("#FFB45E"), Cool = Rgb("#5C7CC9"), Night = Rgb("#2A2350"),
            Green = Rgb("#6BFF8F"), Wind = Rgb("#BFF4FF"), Violet = Rgb("#B23AE0"), Fire = Rgb("#FF6A2A"), Glass = Rgb("#A9AFB5");

        /// Text in the world. capital = height of a capital letter in metres of the parent. width 0 = one line. The front looks to -Z.
        public static TextMeshPro Text(Transform parent, string text, float capital, Color colour, float width = 0,
            TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshPro>();
            t.rectTransform.sizeDelta = new Vector2(width > 0 ? width : 20, 1);
            t.textWrappingMode = width > 0 ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.alignment = align;
            t.fontSize = capital / 0.0729f;      // Liberation Sans: a capital letter has 0.729 of the size, size 10 = 1 m
            t.color = colour;
            t.text = text;
            return t;
        }

        static Material darkEdge;

        /// Letters with a dark edge, readable over grass, sky and snow.
        public static TextMeshPro DarkEdge(TextMeshPro t)
        {
            if (darkEdge == null)
            {
                darkEdge = new Material(Resources.Load<Material>("Fonts & Materials/LiberationSans SDF - Outline")) { name = "Story letters outside" };
                darkEdge.EnableKeyword("OUTLINE_ON");
                darkEdge.SetColor("_FaceColor", Color.white);
                darkEdge.SetColor("_OutlineColor", new Color(0.05f, 0.04f, 0.10f, 0.9f));
                darkEdge.SetFloat("_OutlineWidth", 0.22f);
                darkEdge.SetFloat("_FaceDilate", 0.18f);
            }
            t.fontSharedMaterial = darkEdge;
            return t;
        }

        /// White letters with a thin gold edge, drawn over the veil (S7 and the return).
        public static void GoldEdge(TextMeshPro t)
        {
            if (outline == null)
            {
                outline = new Material(Resources.Load<Material>("Fonts & Materials/LiberationSans SDF - Outline")) { name = "Story letters" };
                outline.EnableKeyword("OUTLINE_ON");
                outline.SetColor("_FaceColor", Color.white);
                outline.SetColor("_OutlineColor", Gold);
                outline.SetFloat("_OutlineWidth", 0.14f);
                outline.SetFloat("_FaceDilate", 0.1f);
                outline.renderQueue = OverVeil + 10;
            }
            t.fontSharedMaterial = outline;
        }

        /// Turns a flat thing whose front looks to -Z so that it can be read from the eye.
        public static void Face(Transform t, Vector3 eye, bool upright = true)
        {
            Vector3 away = t.position - eye;
            if (upright) away.y = 0;
            if (away.sqrMagnitude > 1e-6f) t.rotation = Quaternion.LookRotation(away, Vector3.up);
        }

        /// Calls a method of a model of CM.Art, if it has one (see ArtGuide.cs).
        public static void Tell(GameObject go, string method, object value)
        {
            if (go == null) return;
#if UNITY_EDITOR
            if (!Application.isPlaying)      // SendMessage does not work in edit mode tests
            {
                foreach (var b in go.GetComponents<MonoBehaviour>())
                    b.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(b, new[] { value });
                return;
            }
#endif
            go.SendMessage(method, value, SendMessageOptions.DontRequireReceiver);
        }

        public static Transform Find(Transform from, string name)
        {
            if (from.name == name) return from;
            for (int i = 0; i < from.childCount; i++)
            {
                Transform hit = Find(from.GetChild(i), name);
                if (hit != null) return hit;
            }
            return null;
        }

        public static void Kill(Object thing)
        {
            if (thing == null) return;
            if (Application.isPlaying) Object.Destroy(thing); else Object.DestroyImmediate(thing);
        }

        public static void Layer(GameObject go, int layer)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }

        public static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }

        /// 0 before from, 1 after to.
        public static float Part(float now, float from, float to) => Mathf.Clamp01((now - from) / (to - from));

        public static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude < 1e-6f ? Vector3.forward : v.normalized; }
        public static Vector3 Yaw(float degrees) => Quaternion.Euler(0, degrees, 0) * Vector3.forward;
        public static float YawOf(Vector3 direction) => Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
    }
}
