using System.Collections;
using CM.Contracts;
using CM.Core;
using TMPro;
using UnityEngine;

namespace CM.Story
{
    /// The white letters with the gold edge, in S7 and when he returns. They come one after another.
    internal sealed class Letters
    {
        public const float Distance = 1.8f, VoiceAfter = 0.9f;     // m, seconds from the sound to the voice that reads
        readonly Services s;
        readonly GameObject root;
        readonly TextMeshPro first, second, third;
        readonly float scale;

        /// Where he looks, but at most so many degrees above or below the level line: in the dark nobody knows that he should look up.
        public static Vector3 Gaze(Transform head, float most)
        {
            float up = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(head.forward.y, -1, 1)) * Mathf.Rad2Deg, -most, most) * Mathf.Deg2Rad;
            return Look.Flat(head.forward) * Mathf.Cos(up) + Vector3.up * Mathf.Sin(up);
        }

        /// Puts them in front of the eyes and leaves them there.
        public Letters(Services services, Transform parent, float upReal = 0, float most = 40)
        {
            s = services;
            scale = s.Rig.Scale;
            root = new GameObject("Letters");
            root.transform.SetParent(parent, false);
            Quaternion turn = Quaternion.LookRotation(Gaze(s.Rig.Head, most));
            root.transform.position = s.Rig.Head.position + turn * new Vector3(0, upReal, Distance) * scale;
            root.transform.rotation = turn;
            root.transform.localScale = Vector3.one * scale;
            first = Line(StoryText.Get("letters.1"), 0.075f, 1.5f, 0.055f);
            second = Line(StoryText.Get("letters.2"), 0.040f, 2.4f, -0.115f);
            third = Line(StoryText.Get("letters.3"), 0.026f, 2.4f, -0.245f);
        }

        TextMeshPro Line(string text, float capital, float width, float y)
        {
            var t = Look.Text(root.transform, text, capital, Color.white, width);
            Look.GoldEdge(t);
            t.transform.localPosition = new Vector3(0, y, 0);
            t.maxVisibleCharacters = 0;
            return t;
        }

        public Transform Place => root.transform;

        /// The sound plays, then the letters of "conditions met" appear one after another.
        public IEnumerator First(float seconds)
        {
            s.Audio.Play("letters.tone", s.Rig.Head.position, 1);
            return Appear(first, seconds, true);
        }

        /// The same tone, softer.
        public IEnumerator Second(float seconds)
        {
            s.Audio.Play("level.up", s.Rig.Head.position, 0.45f);
            return Appear(second, seconds, false);
        }

        /// Only in S7: the game begins. It stays invisible when he returns.
        public IEnumerator Third(float seconds) => Appear(third, seconds, false);

        IEnumerator Appear(TextMeshPro t, float seconds, bool everyTick)
        {
            int count = t.text.Length;
            for (int i = 1; i <= count; i++)
            {
                t.maxVisibleCharacters = i;
                if (t.text[i - 1] != ' ' && (everyTick || i % 3 == 0)) s.Audio.Play("letters.tick", s.Rig.Head.position, everyTick ? 0.5f : 0.25f);
                yield return seconds / count;
            }
        }

        public void SetAlpha(float a) { first.alpha = a; second.alpha = a; third.alpha = a; }

        /// Every letter becomes a small light at its place.
        public void IntoLights(GlowPoints lights)
        {
            foreach (var t in new[] { first, second, third })
            {
                t.ForceMeshUpdate();
                for (int i = 0; i < t.textInfo.characterCount; i++)
                {
                    TMP_CharacterInfo c = t.textInfo.characterInfo[i];
                    if (!c.isVisible) continue;
                    Vector3 world = t.transform.TransformPoint((c.bottomLeft + c.topRight) / 2);
                    lights.Add(lights.Go.transform.InverseTransformPoint(world), t == first ? 0.05f : t == second ? 0.032f : 0.024f, Color.Lerp(Color.white, Look.Gold, 0.35f), 0);
                }
            }
        }

        public void Kill() => Look.Kill(root);
    }
}
