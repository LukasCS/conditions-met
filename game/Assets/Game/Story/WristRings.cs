using CM.Contracts;
using TMPro;
using UnityEngine;

namespace CM.Story
{
    /// A thin ring of light at each wrist with his level (S8 to S11). In the battle CM.Battle shows its own wrist.
    internal sealed class WristRings
    {
        readonly Services s;
        readonly GameObject[] rings = new GameObject[2];
        readonly TextMeshPro[] numbers = new TextMeshPro[2];
        readonly Material material;
        float beat;

        public float Shown = 1;         // 0..1

        public WristRings(Services services, Transform parent)
        {
            s = services;
            material = new Material(Look.Glow);
            for (int i = 0; i < 2; i++)
            {
                Color gold = Look.Gold.linear;
                rings[i] = new Shape().Ring(Vector3.zero, 0.040f, 0.0014f, gold).Ring(Vector3.zero, 0.040f, 0.0042f, new Color(gold.r, gold.g, gold.b, 0.22f)).Make("Wrist ring", parent, material, false);
                numbers[i] = Look.Text(rings[i].transform, "1", 0.017f, new Color(1, 0.93f, 0.75f));
            }
        }

        /// One beat, in the rhythm of the heart from the bedroom.
        public void Beat() => beat = 1;

        public void Tick(float deltaTime)
        {
            beat = Mathf.MoveTowards(beat, 0, deltaTime * 2.4f);
            float scale = s.Rig.Scale;
            for (int i = 0; i < 2; i++)
            {
                IHand hand = i == 0 ? s.Hands.Left : s.Hands.Right;
                bool on = hand.Tracked && Shown > 0.01f;
                if (rings[i].activeSelf != on) rings[i].SetActive(on);
                if (!on) continue;
                Pose wrist = hand.Joint(HandJoint.Wrist);
                Transform t = rings[i].transform;
                // The ring lies around the forearm: its axis is the direction of the hand.
                t.SetPositionAndRotation(wrist.position - wrist.forward * 0.022f * scale, wrist.rotation * Quaternion.Euler(90, 0, 0));
                t.localScale = Vector3.one * scale * (1 + 0.14f * beat);
                Transform n = numbers[i].transform;
                n.position = wrist.position + (wrist.up * 0.057f - wrist.forward * 0.022f) * scale;
                n.rotation = Quaternion.LookRotation(-wrist.up, wrist.forward);
                numbers[i].text = s.Run.HeroLevel.ToString();
                numbers[i].alpha = Shown;
            }
            material.SetColor("_Color", Color.white * (Shown * (1.1f + 2.2f * beat)));
        }

        public void Kill() { foreach (var r in rings) Look.Kill(r); Look.Kill(material); }
    }
}
