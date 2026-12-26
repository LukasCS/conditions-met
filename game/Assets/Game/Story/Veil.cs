using CM.Contracts;
using UnityEngine;

namespace CM.Story
{
    /// A ball around the head that is always at the head. The camera itself is never moved.
    internal sealed class Veil
    {
        const float Radius = 0.45f, Soft = 0.55f;
        static readonly int ColourId = Shader.PropertyToID("_Color"), DirectionId = Shader.PropertyToID("_Direction"),
            OpenId = Shader.PropertyToID("_Open"), SoftId = Shader.PropertyToID("_Soft");
        readonly IPlayerRig rig;
        readonly GameObject go;
        readonly Material material;

        public Veil(IPlayerRig rig, int layer = 0)
        {
            this.rig = rig;
            material = new Material(Resources.Load<Shader>("CMStoryVeil")) { name = "Veil" };
            go = new Shape().Ball(Radius, Color.white).Make("Veil", null, material, false);
            go.layer = layer;
            Cover(Color.black, 0);
        }

        /// Everything in one colour. 0 = nothing, 1 = nothing else is seen.
        public void Cover(Color colour, float amount)
        {
            colour.a = amount;
            Set(colour, Vector3.forward, 0);
        }

        /// The sight closes from the outside towards this direction. 0 = open, 1 = closed.
        public void Close(Vector3 direction, float amount)
        {
            amount = Mathf.Clamp01(amount);
            // Most of the wide outer part goes fast, the last small circle slowly.
            float open = Mathf.Lerp(1.9f, -0.02f, Mathf.Pow(amount, 0.72f));
            Set(new Color(0, 0, 0, amount <= 0 ? 0 : 1), direction.normalized, open);
            material.SetFloat(SoftId, Mathf.Lerp(Soft, 0.16f, amount));
        }

        void Set(Color colour, Vector3 direction, float open)
        {
            material.SetColor(ColourId, colour);
            material.SetVector(DirectionId, direction);
            material.SetFloat(OpenId, open);
            material.SetFloat(SoftId, Soft);
            go.SetActive(colour.a > 0.001f);
            Follow();
        }

        public void Follow()
        {
            if (go == null) return;
            go.transform.position = rig.Head.position;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * rig.Scale;
        }

        public void Kill() { Look.Kill(go.GetComponent<MeshFilter>().sharedMesh); Look.Kill(material); Look.Kill(go); }
    }
}
